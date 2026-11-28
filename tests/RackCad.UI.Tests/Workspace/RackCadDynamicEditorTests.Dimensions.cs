#nullable enable
using System;
using System.Linq;
using System.Windows.Automation;
using System.Windows.Controls;
using RackCad.Application.Persistence;
using RackCad.Application.Systems.Shared;
using RackCad.Application.VentanaRackCad;
using RackCad.Domain.Systems.Dynamic;
using RackCad.Domain.Systems.Shared;
using RackCad.UI.VentanaRackCad;
using Xunit;

namespace RackCad.UI.Tests
{
    // I-71 (Freeze delta T-01..T-03, T-06..T-08): «Cotas» and «Mostrar cotas en» of the Dinámico in the RackCad window, driven through the
    // real controls of DynamicEditorView (Rack › «Poste y anotaciones»), as the Owner uses them: the boxes and the list write the draft, the
    // draft goes to AutoCAD with «Insertar en el dibujo…», «Actualizar» and «Insertar vista…», and a value that cannot be written leaves it as
    // it was. The reference is the pattern of the Selectivo (ADR-0035; DimensionViewPolicy.FromEditor against what the draft loaded).
    public partial class RackCadDynamicEditorTests
    {
        private const string CotasFrontal = "Mostrar cotas en la frontal";
        private const string CotasLateral = "Mostrar cotas en la lateral";
        private const string CotasPlanta = "Mostrar cotas en la planta";

        private static readonly RackViewAddress CotasExit = RackViewAddress.FlowEnd(RackFlowEnd.Exit);
        private static readonly RackViewAddress CotasEntrance = RackViewAddress.FlowEnd(RackFlowEnd.Entrance);
        private static readonly RackViewAddress CotasPlantaView = RackViewAddress.Whole(DimensionViewKind.Planta);

        // The editor shown on its tab «Rack» with «Poste y anotaciones» unfolded (it opens folded: that is checked first).
        private static DynamicEditorView CotasView(DynamicEditorViewModel vm)
        {
            var view = new DynamicEditorView(vm);
            vm.SelectedTab = 0;
            Lay(view);
            Assert.False(view.PostExpander.IsExpanded, "«Poste y anotaciones» abre plegado");
            view.PostExpander.IsExpanded = true;
            Lay(view);
            return view;
        }

        private static CheckBox CotasBox(DynamicEditorView view, string accessibleName)
        {
            var boxes = Descendants<CheckBox>(view.PostExpander).Where(b => AutomationProperties.GetName(b) == accessibleName).ToList();
            Assert.True(boxes.Count == 1, "«" + accessibleName + "»: " + boxes.Count + " casillas en «Poste y anotaciones»");
            return boxes[0];
        }

        private static ComboBox CotasList(DynamicEditorView view)
        {
            var lists = Descendants<ComboBox>(view.PostExpander).Where(c => AutomationProperties.GetName(c) == "Cotas").ToList();
            Assert.True(lists.Count == 1, "«Cotas»: " + lists.Count + " listas en «Poste y anotaciones»");
            return lists[0];
        }

        private static (bool? F, bool? L, bool? P) CotasShown(DynamicEditorView view)
            => (CotasBox(view, CotasFrontal).IsChecked, CotasBox(view, CotasLateral).IsChecked, CotasBox(view, CotasPlanta).IsChecked);

        // A user's click on a box, through its binding; then the view is laid out again.
        private static void CotasSet(DynamicEditorView view, string accessibleName, bool value)
        {
            CotasBox(view, accessibleName).IsChecked = value;
            Lay(view);
        }

        private static void CotasChoose(DynamicEditorView view, string value)
        {
            CotasList(view).SelectedValue = value;
            Lay(view);
        }

        private static int? CotasStored(DimensionViewVisibility? value) => value.HasValue ? (int)value.Value : (int?)null;

        // An editor over a design of the drawing that already has this detail, policy and style (as RACKDINAMICOABRIR reads it).
        private static DynamicEditorViewModel CotasEditor(DimensionDetail detail, int? policy, string? style = null, Action<DynamicEditorViewModel>? update = null)
        {
            var design = new RackProjectStore().Deserialize(FullJson())!.DynamicDesign;
            design.Dimensions = detail;
            design.DimensionViews = policy.HasValue ? (DimensionViewVisibility)policy.Value : (DimensionViewVisibility?)null;
            design.DimensionStyle = style;
            var draft = new DynamicDraftEditor(UiSupport.LoadCatalogSafe());
            draft.LoadFrom(new RackProjectStore().Deserialize(Json(design))!.DynamicDesign, "DIN 1");
            return new DynamicEditorViewModel(draft, "DIN-1", update ?? (_ => { }));
        }

        // ---- T-01 / E-01 / T-07 (new rack): the controls, their defaults, and «Insertar en el dibujo…»

        [Fact]
        public void ANewDinamicoOffersCotasAndTheThreeBoxesFoldedInPostAndAnnotationsAndInsertsWithTheChoice()
        {
            StaTestRunner.Run(() =>
            {
                var rig = new Rig(new ModalPortDouble());
                rig.Window.StartNewDynamic();
                var editor = rig.Window.NewDynamicEditor!;
                var view = CotasView(editor);

                var list = CotasList(view);
                Assert.Equal(new[] { "Ninguna", "Mínimo", "Estándar", "Detallado" },
                    list.Items.Cast<SelectiveChoiceOption>().Select(o => o.Label).ToArray());
                Assert.Equal("None", list.SelectedValue);
                Assert.True(list.IsEnabled);
                Assert.Contains(Descendants<TextBlock>(view.PostExpander), t => t.Text == "Mostrar cotas en:");
                foreach (var name in new[] { CotasFrontal, CotasLateral, CotasPlanta })
                {
                    var box = CotasBox(view, name);
                    Assert.True(box.IsChecked == true, name);
                    Assert.True(box.IsEnabled, name);
                    Assert.IsType<WrapPanel>(System.Windows.Media.VisualTreeHelper.GetParent(box));
                }

                Assert.Equal(new[] { "Frontal", "Lateral", "Planta" },
                    new[] { CotasFrontal, CotasLateral, CotasPlanta }.Select(n => (string)CotasBox(view, n).Content).ToArray());
                Assert.Equal(DimensionDetail.None, editor.Draft.Annotations.Dimensions);
                Assert.Null(editor.Draft.Annotations.DimensionViews);

                // OV-1: «Estándar» and only Frontal.
                CotasChoose(view, "Standard");
                CotasSet(view, CotasLateral, false);
                CotasSet(view, CotasPlanta, false);
                Assert.Equal((true, false, false), ((bool)CotasShown(view).F!, (bool)CotasShown(view).L!, (bool)CotasShown(view).P!));
                Assert.Equal(DimensionDetail.Standard, editor.Draft.Design!.Dimensions);
                Assert.Equal(1, CotasStored(editor.Draft.Design.DimensionViews));
                // E-10: only the draft changed; nothing went to AutoCAD.
                Assert.True(editor.IsDirty);
                Assert.Empty(rig.Door.Writes);

                editor.InsertWith(CotasExit, CotasEntrance, CotasPlantaView);
                var write = Assert.Single(rig.Door.Writes);
                Assert.True(write.NewRack);
                Assert.Equal(DimensionDetail.Standard, write.Design.Dimensions);
                Assert.Equal(1, CotasStored(write.Design.DimensionViews));
                Assert.Equal(1, CotasStored(write.System.DimensionViews));
                Assert.Equal(DimensionDetail.Standard, write.System.Dimensions);

                // AR-16: once inserted (MarkInserted), the reference is still what the new draft read (no policy): the three boxes again are null.
                rig.Door.Written(new RackDesignWritten(write.RequestId, write.RackId, true, "AutoCAD insertó el rack nuevo «Dinámico 1» con 3 vistas.", "Dinámico 1"));
                Assert.False(editor.IsNewRack);
                Lay(view);
                CotasSet(view, CotasLateral, true);
                CotasSet(view, CotasPlanta, true);
                Assert.Null(editor.Draft.Design!.DimensionViews);
                Assert.True(editor.IsDirty, "lo insertado tenía 1");
            });
        }

        // ---- T-02 / T-07 (drawing rack): one box at a time, through «Actualizar» and «Insertar vista…»

        [Fact]
        public void EachBoxWritesOnlyItsKindAndActualizarAndInsertarVistaSendThePolicyInDesignAndSystem()
        {
            StaTestRunner.Run(() =>
            {
                var rig = new Rig(new ModalPortDouble());
                var editor = rig.OpenEditor();
                var view = CotasView(editor);
                Assert.Equal((true, true, true), ((bool)CotasShown(view).F!, (bool)CotasShown(view).L!, (bool)CotasShown(view).P!));

                // OV-2: «Estándar», only Lateral, «Actualizar».
                CotasChoose(view, "Standard");
                CotasSet(view, CotasFrontal, false);
                CotasSet(view, CotasPlanta, false);
                Assert.Equal(2, CotasStored(editor.Draft.Annotations.DimensionViews));
                // E-10: «Modificado», and the drawing is not written until «Actualizar».
                Assert.Equal("Modificado", editor.StatusText);
                Assert.Empty(rig.Door.Writes);
                editor.RequestWrite();
                var update = rig.Door.Writes.Last();
                Assert.False(update.Inserts);
                Assert.Equal(2, CotasStored(update.Design.DimensionViews));
                Assert.Equal(2, CotasStored(update.System.DimensionViews));
                Assert.Equal(DimensionDetail.Standard, update.Design.Dimensions);
                rig.Door.AnswerLastWrite(true, "AutoCAD redibujó 2 vistas del rack con el borrador.");
                Lay(view);
                Assert.False(editor.IsDirty);
                Assert.Equal((false, true, false), ((bool)CotasShown(view).F!, (bool)CotasShown(view).L!, (bool)CotasShown(view).P!));

                // Only Planta, then Frontal and Planta: each box is its own bit.
                CotasSet(view, CotasLateral, false);
                CotasSet(view, CotasPlanta, true);
                Assert.Equal(4, CotasStored(editor.Draft.Design!.DimensionViews));
                CotasSet(view, CotasFrontal, true);
                Assert.Equal(5, CotasStored(editor.Draft.Design!.DimensionViews));

                // «Insertar vista…»: the views that exist are written with the draft and the new one is placed with it.
                editor.InsertWith(CotasPlantaView);
                var insert = rig.Door.Writes.Last();
                Assert.True(insert.Inserts);
                Assert.Equal(5, CotasStored(insert.Design.DimensionViews));
                Assert.Equal(5, CotasStored(insert.System.DimensionViews));
                rig.Door.AnswerLastWrite(true, "AutoCAD redibujó 2 vistas del rack con el borrador e insertó 1 vista nueva.");

                // None at all: a present 0 (the boxes keep what they show; «Ninguna» is another control).
                Lay(view);
                CotasSet(view, CotasFrontal, false);
                CotasSet(view, CotasPlanta, false);
                Assert.Equal(0, CotasStored(editor.Draft.Design!.DimensionViews));
                Assert.Equal((false, false, false), ((bool)CotasShown(view).F!, (bool)CotasShown(view).L!, (bool)CotasShown(view).P!));
            });
        }

        // ---- T-03 / E-03 / E-05 / E-06: the legacy null, a change of detail only, and back to the boxes it opened with

        [Fact]
        public void ALegacyRackKeepsNullWhenOnlyTheDetailChangesAndBackToTheOpenedBoxesIsClean()
        {
            StaTestRunner.Run(() =>
            {
                var writes = 0;
                var editor = CotasEditor(DimensionDetail.None, null, "ESTILO I71", _ => writes++);
                var view = CotasView(editor);
                Assert.Equal((true, true, true), ((bool)CotasShown(view).F!, (bool)CotasShown(view).L!, (bool)CotasShown(view).P!));
                Assert.Equal("Limpio", editor.StatusText);

                CotasChoose(view, "Detailed");
                Assert.Equal(DimensionDetail.Detailed, editor.Draft.Design!.Dimensions);
                Assert.Null(editor.Draft.Design.DimensionViews);
                Assert.Equal("ESTILO I71", editor.Draft.Design.DimensionStyle);
                editor.RequestWrite();
                Assert.Equal(1, writes);

                CotasSet(view, CotasFrontal, false);
                Assert.Equal(6, CotasStored(editor.Draft.Design!.DimensionViews));
                CotasSet(view, CotasFrontal, true);
                Assert.Null(editor.Draft.Design!.DimensionViews);

                // Back to the detail it opened with: nothing differs from the drawing.
                CotasChoose(view, "None");
                Assert.Equal("Limpio", editor.StatusText);
                Assert.Equal("ESTILO I71", editor.Draft.Design!.DimensionStyle);
            });
        }

        // ---- E-04: a present value shows its known bits; an edit keeps the others, and back is the loaded value

        [Fact]
        public void APresentValueShowsItsKnownBitsAndAnEditKeepsTheUnknownOnes()
        {
            StaTestRunner.Run(() =>
            {
                var editor = CotasEditor(DimensionDetail.Standard, 13);
                var view = CotasView(editor);
                Assert.Equal((true, false, true), ((bool)CotasShown(view).F!, (bool)CotasShown(view).L!, (bool)CotasShown(view).P!));
                Assert.Equal("Standard", CotasList(view).SelectedValue);
                Assert.Equal(13, CotasStored(editor.Draft.Design!.DimensionViews));

                CotasSet(view, CotasLateral, true);
                Assert.Equal(15, CotasStored(editor.Draft.Design!.DimensionViews));
                CotasSet(view, CotasLateral, false);
                Assert.Equal(13, CotasStored(editor.Draft.Design!.DimensionViews));
                Assert.Equal("Limpio", editor.StatusText);

                var negative = CotasView(CotasEditor(DimensionDetail.Standard, -8));
                Assert.Equal((false, false, false), ((bool)CotasShown(negative).F!, (bool)CotasShown(negative).L!, (bool)CotasShown(negative).P!));
            });
        }

        // ---- T-06 / E-07 / E-08 / E-09: «Descartar», the write in progress, and a recomposition that is refused

        [Fact]
        public void DiscardTheWriteInProgressAndARefusedRecompositionLeaveTheDetailAndThePolicyAsTheyWere()
        {
            StaTestRunner.Run(() =>
            {
                // «Descartar»: back to what was read.
                var editor = CotasEditor(DimensionDetail.Standard, null);
                var view = CotasView(editor);
                CotasSet(view, CotasPlanta, false);
                CotasChoose(view, "Minimal");
                Assert.True(editor.IsDirty);
                editor.Discard();
                Lay(view);
                Assert.Null(editor.Draft.Annotations.DimensionViews);
                Assert.Equal(DimensionDetail.Standard, editor.Draft.Annotations.Dimensions);
                Assert.Equal((true, true, true), ((bool)CotasShown(view).F!, (bool)CotasShown(view).L!, (bool)CotasShown(view).P!));
                Assert.Equal("Standard", CotasList(view).SelectedValue);

                // A recomposition that cannot run (the post peralte was left invalid): the change is undone, also the policy and the detail.
                var design = editor.Draft.Design;
                editor.Draft.PostPeralte = 0.0;
                CotasSet(view, CotasFrontal, false);
                Assert.Null(editor.Draft.Annotations.DimensionViews);
                Assert.Same(design, editor.Draft.Design);
                Assert.True(editor.MessageIsError, editor.Message);
                Assert.True(CotasBox(view, CotasFrontal).IsChecked == true, "la casilla vuelve a lo vigente");
                CotasChoose(view, "Detailed");
                Assert.Equal(DimensionDetail.Standard, editor.Draft.Annotations.Dimensions);
                Assert.Same(design, editor.Draft.Design);
                Assert.Equal("Standard", CotasList(view).SelectedValue); // AR-15: the list shows the draft again
            });
        }

        [Fact]
        public void WhileAutoCADWritesTheControlsAreDisabledAndChangeNothing()
        {
            StaTestRunner.Run(() =>
            {
                var rig = new Rig(new ModalPortDouble());
                var editor = rig.OpenEditor();
                var view = CotasView(editor);
                CotasChoose(view, "Standard");
                editor.RequestWrite();
                Assert.True(editor.IsWriting);
                Lay(view);

                Assert.False(CotasList(view).IsEnabled);
                Assert.False(CotasBox(view, CotasFrontal).IsEnabled);
                Assert.False(CotasBox(view, CotasLateral).IsEnabled);
                Assert.False(CotasBox(view, CotasPlanta).IsEnabled);
                CotasSet(view, CotasLateral, false);
                CotasChoose(view, "Detailed");
                Assert.Null(editor.Draft.Annotations.DimensionViews);
                Assert.Equal(DimensionDetail.Standard, editor.Draft.Annotations.Dimensions);
                Assert.True(CotasBox(view, CotasLateral).IsChecked == true, "la casilla vuelve a lo vigente");

                rig.Door.AnswerLastWrite(true, "AutoCAD redibujó 2 vistas del rack con el borrador.");
                Lay(view);
                Assert.True(CotasBox(view, CotasLateral).IsEnabled);
                Assert.True(CotasList(view).IsEnabled);
                Assert.Equal("Standard", CotasList(view).SelectedValue); // AR-15: once AutoCAD answered, the list shows the draft
                Assert.Equal(DimensionDetail.Standard, editor.Draft.Annotations.Dimensions);
            });
        }

        // ---- T-06 / E-05 (AR-02): «loaded» is what the draft read last (opening, «Descartar», a copy of «Duplicar»), never what it wrote

        [Fact]
        public void TheBoxesCompareWithWhatTheDraftReadAndAWriteDoesNotChangeThatButADiscardAfterItDoes()
        {
            StaTestRunner.Run(() =>
            {
                var rig = new Rig(new ModalPortDouble());
                var editor = rig.OpenEditor(); // legacy: no policy
                var view = CotasView(editor);

                // (i) Lateral off (5), «Actualizar» written; Lateral on again: the value of the opening (null), not 7.
                CotasSet(view, CotasLateral, false);
                Assert.Equal(5, CotasStored(editor.Draft.Design!.DimensionViews));
                editor.RequestWrite();
                Assert.Equal(5, CotasStored(rig.Door.Writes.Last().Design.DimensionViews));
                rig.Door.AnswerLastWrite(true, "AutoCAD redibujó 2 vistas del rack con el borrador.");
                Lay(view);
                CotasSet(view, CotasLateral, true);
                Assert.Null(editor.Draft.Design!.DimensionViews);
                Assert.True(editor.IsDirty, "lo escrito tenía 5");

                // (ii) «Descartar» reads what was written (5), so from then on the three boxes on are 7, not null.
                editor.Discard();
                Lay(view);
                Assert.Equal(5, CotasStored(editor.Draft.Annotations.DimensionViews));
                Assert.Equal((true, false, true), ((bool)CotasShown(view).F!, (bool)CotasShown(view).L!, (bool)CotasShown(view).P!));
                CotasSet(view, CotasLateral, true);
                Assert.Equal(7, CotasStored(editor.Draft.Design!.DimensionViews));
            });
        }

        [Fact]
        public void ACopyOfDuplicarComparesWithTheCopiedDesignAndItsDiscardGoesBackToTheBaseOfTheOriginal()
        {
            StaTestRunner.Run(() =>
            {
                var rig = new Rig(new ModalPortDouble());
                rig.Window.StartNewDynamic();
                var original = rig.Window.NewDynamicEditor!;
                var view = CotasView(original);
                CotasSet(view, CotasPlanta, false);
                Assert.Equal(3, CotasStored(original.Draft.Design!.DimensionViews));

                // (iii) The copy reads the copied design (3): the three boxes on are 7 there, not null.
                var copied = rig.Window.DuplicateDraft(rig.Window.ActiveDraft!);
                Assert.True(copied.Opened, copied.Reason);
                var copy = rig.Window.NewDynamicEditor!;
                Assert.NotSame(original, copy);
                var copyView = CotasView(copy);
                Assert.Equal((true, true, false), ((bool)CotasShown(copyView).F!, (bool)CotasShown(copyView).L!, (bool)CotasShown(copyView).P!));
                CotasSet(copyView, CotasPlanta, true);
                Assert.Equal(7, CotasStored(copy.Draft.Design!.DimensionViews));

                // Its «Descartar» goes back to the base of the original (a new Dinámico: no policy), and so do the boxes.
                copy.Discard();
                Lay(copyView);
                Assert.Null(copy.Draft.Annotations.DimensionViews);
                Assert.Equal((true, true, true), ((bool)CotasShown(copyView).F!, (bool)CotasShown(copyView).L!, (bool)CotasShown(copyView).P!));
                Assert.Equal(3, CotasStored(original.Draft.Design!.DimensionViews));
            });
        }

        // ---- T-08 (window): what was written opens again with the same choice, level and style

        [Fact]
        public void WhatWasWrittenOpensAgainWithTheSameBoxesLevelAndStyle()
        {
            StaTestRunner.Run(() =>
            {
                string? written = null;
                var editor = CotasEditor(DimensionDetail.None, null, "ESTILO I71", vm => written = Json(vm.Draft.SnapshotForWrite()!.Design));
                var view = CotasView(editor);
                CotasChoose(view, "Standard");
                CotasSet(view, CotasFrontal, false);
                CotasSet(view, CotasPlanta, false);
                editor.RequestWrite();
                Assert.NotNull(written);

                var draft = new DynamicDraftEditor(UiSupport.LoadCatalogSafe());
                draft.LoadFrom(new RackProjectStore().Deserialize(written!)!.DynamicDesign, "DIN 1");
                var reopened = CotasView(new DynamicEditorViewModel(draft, "DIN-1", _ => { }));
                Assert.Equal((false, true, false), ((bool)CotasShown(reopened).F!, (bool)CotasShown(reopened).L!, (bool)CotasShown(reopened).P!));
                Assert.Equal("Standard", CotasList(reopened).SelectedValue);
                Assert.Equal(2, CotasStored(draft.Design!.DimensionViews));
                Assert.Equal("ESTILO I71", draft.Design.DimensionStyle);

                // OV-3: «Ninguna» wins and the boxes stay.
                CotasChoose(reopened, "None");
                Assert.Equal(DimensionDetail.None, draft.Design!.Dimensions);
                Assert.Equal(2, CotasStored(draft.Design.DimensionViews));
                Assert.Equal((false, true, false), ((bool)CotasShown(reopened).F!, (bool)CotasShown(reopened).L!, (bool)CotasShown(reopened).P!));
            });
        }
    }
}
