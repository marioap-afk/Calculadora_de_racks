#nullable enable
using System.Linq;
using System.Windows;
using System.Windows.Media;
using RackCad.Application.Persistence;
using RackCad.Application.ProjectVariables;
using RackCad.Application.Systems.Dynamic;
using RackCad.Application.Systems.Shared;
using RackCad.Application.VentanaRackCad;
using RackCad.Domain.Systems.Shared;
using RackCad.UI.VentanaRackCad;
using Xunit;
using static RackCad.UI.Tests.DynamicLinkFieldsTests;
using static RackCad.UI.Tests.SelectiveWindowFixtures;

namespace RackCad.UI.Tests
{
    /// <summary>
    /// I-74 Lote 15 (ADR-0064): the Dinámicos of the window and the variables of the drawing. A new one waits for them and is born linkable; one
    /// of the drawing opens with the numbers its variables give now, or does not open and says why; and what is written in «Variables» reaches
    /// the ones that are not in the drawing yet. Generic sample racks, no data of a client.
    /// </summary>
    public sealed class DynamicLinksWindowTests
    {
        private static readonly RackViewAddress Planta = RackViewAddress.Whole(DimensionViewKind.Planta);

        private static DynamicEditorViewModel Active(DraftRig rig)
        {
            Assert.True(rig.Window.NewDynamicEditor != null, "«Nuevo» no muestra un Dinámico. " + rig.Window.ActionMessage);
            return rig.Window.NewDynamicEditor!;
        }

        private static DynamicEditorViewModel New(DraftRig rig, ProjectVariablesReadResult? register = null)
        {
            rig.Window.StartNewDynamic();
            rig.Door.AnswerTheRead(register ?? Register());
            return Active(rig);
        }

        /// <summary>The design of the drawing with those fields linked.</summary>
        private static string Stored(params (string Key, string Text)[] links)
        {
            var vm = new DynamicEditorViewModel(Draft(), "DIN-1", _ => { }, linked: LinkedPropertyOptions.ForDynamic(Register(), out _));
            foreach (var (key, text) in links) Enter(Element(vm, key), text);
            return Json(vm.Draft);
        }

        /// <summary>«Editar aquí» of DIN-1, answered with that design and that register.</summary>
        private static DynamicEditorViewModel? Open(DraftRig rig, string json, ProjectVariablesReadResult register)
        {
            rig.Window.OpenRack("DIN-1");
            rig.Window.EditDynamicHere();
            rig.Door.AnswerTheDynamicOpening(json, register);
            return rig.Window.ActiveDynamicEditor;
        }

        // ------------------------------------------------------------------ a new one

        [Fact]
        public void ANewDinamicoWaitsForTheVariablesAndIsBornLinkable()
        {
            var rig = new DraftRig();
            var asked = rig.Window.OpenAsNewDraft(RackCadDraftSeed.Defaults(RackSystemKind.PalletFlow));
            Assert.Equal((false, true, 0), (asked.Opened, asked.IsWaiting, rig.Window.Drafts.Count));

            rig.Door.AnswerTheRead(Register());
            var vm = Active(rig);
            Assert.False(vm.IsDirty);
            Enter(Element(vm, "fronts"), "=N");
            Assert.Equal(3, vm.Draft.Matrix.Count);

            vm.InsertWith(Planta);
            var write = Assert.Single(rig.Door.DynamicWrites);
            Assert.True(write.NewRack);
            Assert.Equal(new[] { "dynamic.fronts" }, write.Design.ValueLinks.Keys.ToArray());
        }

        [Fact]
        public void WithoutVariablesItIsBornWithNumbersSaysWhyAndOpensAgain()
        {
            var rig = new DraftRig();
            var vm = New(rig, ProjectVariablesReadResult.Unreadable("registro ilegible"));
            Assert.DoesNotContain(vm.Essentials, field => field is SelectiveElementFieldItem);
            Assert.Contains("registro ilegible", vm.Message);
            Assert.EndsWith(" Para vincularlos, pulsa «Volver a abrir».", vm.Message);
            Assert.True(rig.Window.Drafts[0].CanReopen);

            Write(vm.Essentials.Single(field => field.Key == "weight"), "1200");
            rig.Window.ReopenDraft(rig.Window.Drafts[0]);
            rig.Door.AnswerTheRead(ProjectVariablesReadResult.Unreadable("sigue ilegible"));
            Assert.Contains("sigue ilegible", rig.Window.ActionMessage);
            Assert.True(rig.Window.Drafts[0].CanReopen);

            rig.Window.ReopenDraft(rig.Window.Drafts[0]);
            rig.Door.AnswerTheRead(Register());
            Assert.Same(vm, Active(rig));
            Assert.Equal("Las variables se volvieron a leer.", vm.Message);
            Assert.False(rig.Window.Drafts[0].CanReopen);
            Enter(Element(vm, "depth"), "=X");
            Assert.Equal(1200.0, vm.Draft.Matrix.Fronts[0].Cells[0].PalletWeight);
        }

        /// <summary>A design of the library has its numbers, without links, and can be linked here.</summary>
        [Fact]
        public void ADesignOfTheLibraryWaitsToo()
        {
            var rig = new DraftRig();
            var opening = rig.Window.OpenAsNewDraft(RackCadDraftSeed.FromProject(RackProject.ForDynamic(Draft().Design), "de la biblioteca"));
            Assert.True(opening.IsWaiting, opening.Reason);
            rig.Door.AnswerTheRead(Register());

            var vm = Active(rig);
            Assert.Equal((2, 0), (vm.Draft.Matrix.Count, vm.Draft.Design.ValueLinks.Count));
            Assert.False(Element(vm, "depth").IsLinked);
        }

        // ------------------------------------------------------------------ a copy

        [Fact]
        public void ACopyKeepsTheLinksWithTheValuesOfNow()
        {
            var rig = new DraftRig();
            var original = New(rig);
            Enter(Element(original, "depth"), "=X");

            rig.Window.DuplicateDraft(rig.Window.Drafts[0]);
            rig.Door.AnswerTheRead(Register(x: 52.0));

            var copy = Active(rig);
            Assert.NotSame(original, copy);
            Assert.Equal((52.0, "=X", true), (copy.Draft.PalletDepth, Element(copy, "depth").Text, copy.IsDirty));
            Assert.Contains("El valor de lo que gobierna la profundidad de tarima cambió", copy.Message);
            Assert.Equal(52.0, original.Draft.PalletDepth); // the original took them too: it is not in the drawing
        }

        [Fact]
        public void ThereIsNoCopyWhenAVariableGivesNothing()
        {
            var rig = new DraftRig();
            var original = New(rig);
            Enter(Element(original, "depth"), "=X");

            rig.Window.DuplicateDraft(rig.Window.Drafts[0]);
            rig.Door.AnswerTheRead(ProjectVariablesReadResult.Absent());

            Assert.Single(rig.Window.Drafts);
            Assert.StartsWith("No se pudo copiar el diseño: ", rig.Window.ActionMessage);
            Assert.True(rig.Window.ActionFailed);
            Assert.Equal(50.0, original.Draft.PalletDepth);
            Assert.True(original.MessageIsError);
            Assert.StartsWith("Una variable de este rack ya no da su valor: ", original.Message);
        }

        // ------------------------------------------------------------------ a rack of the drawing

        [Fact]
        public void ARackOpensWithTheNumbersItsVariablesGiveNow()
        {
            var rig = new DraftRig();
            var stored = Stored(("depth", "=X"), ("levels", "=N"));

            var same = Open(rig, stored, Register())!;
            Assert.Equal(("Limpio", "=X"), (same.StatusText, Element(same, "depth").Text));
            same.RequestClose();

            var now = Open(rig, stored, Register(x: 52.0, n: 4.0))!;
            Assert.NotSame(same, now);
            Assert.True(now.IsDirty);
            Assert.Equal((52.0, 4), (now.Draft.PalletDepth, now.Draft.Matrix.Fronts[1].LoadLevels));
            Assert.Contains("cambiaron: el borrador ya los tiene.", now.Message);

            now.RequestWrite();
            Assert.Equal((52.0, 3), (rig.Door.DynamicWrites.Single().Design.Pallet.Depth, rig.Door.DynamicWrites.Single().Design.ValueLinks.Count));
            rig.Door.AnswerTheDynamicWrite(true, "AutoCAD redibujó 1 vista del rack con el borrador.");
            Assert.Equal("Limpio", now.StatusText);
        }

        [Theory]
        [InlineData("absent")]
        [InlineData("unreadable")]
        public void ARackWhoseVariableGivesNothingIsNotOpenedAndItIsSaid(string how)
        {
            var rig = new DraftRig();
            var vm = Open(rig, Stored(("depth", "=X")), how == "absent" ? ProjectVariablesReadResult.Absent() : ProjectVariablesReadResult.Unreadable("registro ilegible"));

            Assert.Null(vm);
            Assert.True(rig.Window.ActionFailed);
            Assert.StartsWith("No se pudo abrir el rack: ", rig.Window.ActionMessage);
            Assert.EndsWith(" Repáralo en «Variables».", rig.Window.ActionMessage);
        }

        /// <summary>A rack with no links opens whatever the variables are: its fields take only numbers when they cannot be read.</summary>
        [Fact]
        public void ARackWithNoVariablesAlwaysOpens()
        {
            var rig = new DraftRig();
            var vm = Open(rig, Json(Draft()), ProjectVariablesReadResult.Unreadable("registro ilegible"))!;
            Assert.DoesNotContain(vm.Essentials, field => field is SelectiveElementFieldItem);
            Assert.Equal("Limpio", vm.StatusText);
        }

        [Fact]
        public void TheLinksOfARackAreWrittenAndTheRefusalOfAutoCadIsSaid()
        {
            var rig = new DraftRig();
            var vm = Open(rig, Json(Draft()), Register())!;
            Enter(Element(vm, "clear"), "=X/10");
            vm.RequestWrite();
            Assert.Equal(5, rig.Door.DynamicWrites.Single().Design.ValueLinks.Count);

            rig.Door.AnswerTheDynamicWrite(false, "El valor de lo que gobierna el claro libre cambió.");
            Assert.Equal(("El valor de lo que gobierna el claro libre cambió.", true, true), (vm.Message, vm.MessageIsError, vm.IsDirty));
            Assert.False(vm.OffersReopen); // it is a rack of the drawing: it is closed and opened again
        }

        // ------------------------------------------------------------------ the insertion, «Variables» and the rest of the window

        [Fact]
        public void ANewRackThatWasRefusedByItsVariablesTakesTheOnesOfNowWhenItOpensAgain()
        {
            var rig = new DraftRig();
            var vm = New(rig);
            Enter(Element(vm, "depth"), "=X");
            vm.InsertWith(Planta);
            rig.Door.AnswerTheDynamicWrite(false, "cambió. Pulsa «Volver a abrir» para seguir con los de ahora.", stale: true);
            Assert.True(vm.OffersReopen);
            Assert.True(rig.Window.Drafts[0].CanReopen);

            rig.Window.ReopenDraft(rig.Window.Drafts[0]);
            rig.Door.AnswerTheRead(Register(x: 46.0));

            Assert.Equal((46.0, false), (vm.Draft.PalletDepth, rig.Window.Drafts[0].CanReopen));
            Assert.Equal("El valor de lo que gobierna la profundidad de tarima cambió: el borrador ya los tiene.", vm.Message);
            vm.InsertWith(Planta);
            Assert.Equal(46.0, rig.Door.DynamicWrites.Last().Design.Pallet.Depth);

            // Placed, it is a rack of the drawing: nothing to open again.
            rig.Door.AnswerTheDynamicWrite(true, "Insertado.");
            Assert.False(vm.OffersReopen);
        }

        [Fact]
        public void WhatIsWrittenInVariablesReachesTheNewRackAndMarksTheOneOfTheDrawing()
        {
            var rig = new DraftRig();
            var fromDrawing = Open(rig, Stored(("depth", "=X")), Register())!;
            var draft = New(rig);
            Enter(Element(draft, "depth"), "=X");

            rig.Window.ShowPage(RackCadWindowPage.Variables);
            rig.Door.AnswerTheRead(Register());
            var page = rig.Window.VariablesPage!;
            page.Select(page.Rows.Single(row => row.Name == "X"));
            page.InspectorDefinition = "54";
            page.CommitInspectorDefinition();
            page.RequestWrite();
            rig.Door.AnswerTheVariablesWrite(register: true, "DIN-1");
            rig.Door.AnswerTheRead(Register(x: 54.0));

            Assert.True(fromDrawing.DrawingChange.IsChanged);
            Assert.Equal(48.0 + 2.0, fromDrawing.Draft.PalletDepth); // what there was before, until it is read again
            Assert.Equal(54.0, draft.Draft.PalletDepth);
            Assert.False(draft.OffersReopen);
        }

        [Fact]
        public void AnEditorWithChangesStopsTheWriteOfVariablesThatWouldRedrawItsRack()
        {
            var rig = new DraftRig();
            const string rack = "2f0c6c1e-8a5b-4d43-9a51-3d0f5b7c9e11";
            var stored = Stored(("depth", "=X"));
            var view = ProjectVariableScanProjection.Project("2A", new RackEmbedDocument
            {
                Kind = RackEmbedDocument.KindDynamic, Id = rack, Name = "DIN 1", View = RackEmbedDocument.ViewPlanta, Section = -1, Design = stored,
            }, 1);
            VariablesDoorRead Read(double x) => new(rig.Door.Reads.Last().RequestId, true, Register(x: x), new[] { view },
                new CustomPropertiesStore().Read(CustomPropertiesPayload.Absent()), null);

            var vm = new DynamicEditorViewModel(Draft(), rack, _ => { }, linked: LinkedPropertyOptions.ForDynamic(Register(), out _));
            var page = new VariablesPageViewModel(DraftRig.Session, racks => racks.Where(id => id == rack && vm.IsDirty).Select(id => (id, "DIN 1")).ToList(),
                () => UiSupport.LoadCatalogSafe());
            rig.Window.ShowPage(RackCadWindowPage.Variables);
            Assert.True(page.Load(Read(50.0)), page.Message);
            page.Select(page.Rows.Single(row => row.Name == "X"));
            page.InspectorDefinition = "54";
            page.CommitInspectorDefinition();
            Assert.Empty(page.Conflicts);
            Assert.True(page.CanUpdate, page.UpdateBlockedText);

            Element(vm, "weight").Type("1200"); // not confirmed: it is work too
            page.RefreshConflicts();
            Assert.Equal("DIN 1 tiene cambios sin escribir", Assert.Single(page.Conflicts).Title);
            Assert.False(page.CanUpdate);
        }

        /// <summary>
        /// Found in the smoke of the single guide (case 18): «se redibujó un rack sin nombre» for every system but the Selectivo, whose design is
        /// the only one the read of the variables carries apart. And when no value is wrong and it is a rack that does not admit them, the page
        /// said «Hay 1 valor no válido.», with no field to look at.
        /// </summary>
        [Fact]
        public void TheVariablesPageNamesARackThatIsNotASelectivoAndSaysWhichOneDoesNotAdmitTheDraft()
        {
            const string rack = "2f0c6c1e-8a5b-4d43-9a51-3d0f5b7c9e11";
            var view = ProjectVariableScanProjection.Project("2A", new RackEmbedDocument
            {
                Kind = RackEmbedDocument.KindDynamic, Id = rack, Name = "DIN 1", View = RackEmbedDocument.ViewPlanta, Section = -1, Design = Stored(("depth", "=X")),
            }, 1);
            var page = new VariablesPageViewModel(DraftRig.Session, products: () => UiSupport.LoadCatalogSafe());
            Assert.True(page.Load(new VariablesDoorRead(1, true, Register(x: 50.0), new[] { view },
                new CustomPropertiesStore().Read(CustomPropertiesPayload.Absent()), null)), page.Message);

            void X(string text)
            {
                page.Select(page.Rows.Single(row => row.Name == "X"));
                page.InspectorDefinition = text;
                page.CommitInspectorDefinition();
            }

            X("0");
            Assert.Equal("DIN 1 no admite este borrador: pulsa «Comprobar» para leer el motivo.", page.UpdateBlockedText);
            Assert.False(page.CanUpdate);
            page.Check();
            Assert.Contains("DIN 1 no se podría redibujar con este borrador: ", page.Message);

            X("54");
            Assert.Equal("Se redibujan todas las vistas de DIN 1, en la misma orden y con un solo «U».", page.RedrawText);
            Assert.True(page.CanUpdate, page.UpdateBlockedText);
            page.EndWriting(new VariablesDoorWritten(1, true, null, new[] { rack }, 1, Notices: new[] { new VariablesRackNotice(rack, "Cambia su estructura.") }));
            Assert.Contains("; se redibujó DIN 1. ", page.Message);
            Assert.Contains("DIN 1: Cambia su estructura.", page.Message);
        }

        // ------------------------------------------------------------------ the view

        [Fact]
        public void TheViewDrawsTheControlOfTheLinkableFields()
        {
            StaTestRunner.Run(() =>
            {
                int Controls(bool linkable)
                {
                    var vm = new DynamicEditorViewModel(Draft(), "DIN-1", _ => { }, linked: linkable ? LinkedPropertyOptions.ForDynamic(Register(), out _) : null);
                    var view = new DynamicEditorView(vm);
                    view.Measure(new Size(1400, 1000));
                    view.Arrange(new Rect(0, 0, 1400, 1000));
                    view.UpdateLayout();
                    return Count(view);
                }

                Assert.Equal(0, Controls(linkable: false));
                Assert.InRange(Controls(linkable: true), 8, 19); // the tab that shows: the rest are made when their tab is seen
            });
        }

        private static int Count(DependencyObject parent)
        {
            var total = parent is SelectiveLinkedFieldControl ? 1 : 0;
            for (var i = 0; i < VisualTreeHelper.GetChildrenCount(parent); i++) total += Count(VisualTreeHelper.GetChild(parent, i));
            return total;
        }
    }
}
