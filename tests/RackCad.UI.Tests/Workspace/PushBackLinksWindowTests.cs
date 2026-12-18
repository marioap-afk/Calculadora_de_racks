#nullable enable
using System;
using System.IO;
using System.Linq;
using System.Windows;
using System.Windows.Media;
using RackCad.Application.Persistence;
using RackCad.Application.ProjectVariables;
using RackCad.Application.Systems.Shared;
using RackCad.Application.VentanaRackCad;
using RackCad.Domain.Systems.PushBack;
using RackCad.Domain.Systems.Shared;
using RackCad.UI.VentanaRackCad;
using Xunit;
using static RackCad.UI.Tests.PushBackLinkFieldsTests;
using static RackCad.UI.Tests.SelectiveWindowFixtures;

namespace RackCad.UI.Tests
{
    /// <summary>
    /// I-74 Lote 17 (ADR-0064): a Push Back with variables in the window, with the same boundaries a Selectivo and a Dinámico have: a new rack and
    /// a design of the library wait for the variables, «Duplicar» and a rack of the drawing open with the values they give now, «Volver a abrir»
    /// and «Variables» reach it, and the library keeps its formulas.
    /// </summary>
    public sealed class PushBackLinksWindowTests : IDisposable
    {
        private static readonly RackViewAddress Planta = RackViewAddress.Whole(DimensionViewKind.Planta);

        private readonly string _folder = Path.Combine(Path.GetTempPath(), "RackCadL17_" + Guid.NewGuid().ToString("N"));

        public PushBackLinksWindowTests() => Directory.CreateDirectory(_folder);

        public void Dispose()
        {
            try { Directory.Delete(_folder, true); }
            catch (IOException) { }
            catch (UnauthorizedAccessException) { }
        }

        private static PushBackEditorViewModel Active(DraftRig rig)
        {
            Assert.True(rig.Window.NewPushBackEditor != null, "«Nuevo» no muestra un Push Back. " + rig.Window.ActionMessage);
            return rig.Window.NewPushBackEditor!;
        }

        private static PushBackEditorViewModel New(DraftRig rig, ProjectVariablesReadResult? register = null)
        {
            rig.Window.StartNewPushBack();
            rig.Door.AnswerTheRead(register ?? Register());
            return Active(rig);
        }

        /// <summary>The design of the drawing with those fields linked.</summary>
        private static string Stored(bool twoWay, params (string Key, string Text)[] links)
        {
            var vm = PushBackLinkFieldsTests.Editor(twoWay);
            foreach (var (key, text) in links) Enter(Element(vm, key), text);
            return Json(vm.Draft);
        }

        /// <summary>«Editar aquí» of PB-1, answered with that design and that register.</summary>
        private static PushBackEditorViewModel? Open(DraftRig rig, string json, ProjectVariablesReadResult register)
        {
            rig.Window.OpenRack("PB-1");
            rig.Window.EditPushBackHere();
            rig.Door.AnswerThePushBackOpening(json, register);
            return rig.Window.ActivePushBackEditor;
        }

        // ------------------------------------------------------------------ a new one, and a copy

        [Fact]
        public void ANewPushBackWaitsForTheVariablesAndIsBornLinkable()
        {
            var rig = new DraftRig();
            var asked = rig.Window.OpenAsNewDraft(RackCadDraftSeed.Defaults(RackSystemKind.PushBack));
            Assert.Equal((false, true, 0), (asked.Opened, asked.IsWaiting, rig.Window.Drafts.Count));

            rig.Door.AnswerTheRead(Register());
            var vm = Active(rig);
            Assert.False(vm.IsDirty);
            Enter(Element(vm, "fronts"), "=N");
            Assert.Equal(3, vm.Draft.SlotCount);

            vm.InsertWith(Planta);
            var write = Assert.Single(rig.Door.PushBackWrites);
            Assert.True(write.NewRack);
            Assert.Equal(new[] { "pushback.fronts" }, write.Design.ValueLinks.Keys.ToArray());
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

            Write(Plain(vm, "weight"), "1200");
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
            Assert.Equal(1200.0, vm.Draft.Side(PushBackSide.A).Structure.Fronts[0].Cells[0].PalletWeight);
        }

        [Fact]
        public void ACopyKeepsTheLinksOfItsTwoSidesWithTheValuesOfNow()
        {
            var rig = new DraftRig();
            var original = New(rig);
            Enter(Element(original, "kTwoWay"), "=SI");
            original.IsSideB = true;
            original.ClickCell(0, 0, control: false, shift: false);
            Enter(Element(original, "cClear"), "=X/10");
            Enter(Element(original, "depth"), "=X");

            rig.Window.DuplicateDraft(rig.Window.Drafts[0]);
            rig.Door.AnswerTheRead(Register(x: 60.0));

            var copy = Active(rig);
            Assert.NotSame(original, copy);
            Assert.Equal(new[] { "pushback.cell.clear@2.1.1", "pushback.palletDepth", "pushback.twoWay" }, Linked(copy));
            Assert.Equal((60.0, true), (copy.Draft.State.Pallet.Depth, copy.IsDirty));
            Assert.Equal((6.0, 6.0), (copy.Draft.Side(PushBackSide.A).Structure.Fronts[0].Cells[0].ClearHeight, copy.Draft.Side(PushBackSide.B).Structure.Fronts[0].Cells[0].ClearHeight));
            Assert.Equal(60.0, original.Draft.State.Pallet.Depth); // the original took them too: it is not in the drawing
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
            Assert.Equal(50.0, original.Draft.State.Pallet.Depth);
            Assert.StartsWith("Una variable de este rack ya no da su valor: ", original.Message);
        }

        // ------------------------------------------------------------------ a rack of the drawing

        [Fact]
        public void ARackOpensWithTheNumbersItsVariablesGiveNow()
        {
            var rig = new DraftRig();
            var stored = Stored(true, ("depth", "=X"), ("levels", "=N"));

            var same = Open(rig, stored, Register())!;
            Assert.Equal(("Limpio", "=X"), (same.StatusText, Element(same, "depth").Text));
            same.RequestClose();

            var now = Open(rig, stored, Register(x: 52.0, n: 4.0))!;
            Assert.NotSame(same, now);
            Assert.True(now.IsDirty);
            Assert.Equal((52.0, 4), (now.Draft.State.Pallet.Depth, now.Draft.Side(PushBackSide.B).Structure.Fronts[1].LoadLevels));
            Assert.Contains("cambiaron: el borrador ya los tiene.", now.Message);

            now.RequestWrite();
            var write = rig.Door.PushBackWrites.Single();
            Assert.Equal((52.0, 5), (write.Design.Structure.Pallet.Depth, write.Design.ValueLinks.Count));
            rig.Door.AnswerThePushBackWrite(true, "AutoCAD redibujó 1 vista del rack con el borrador.");
            Assert.Equal("Limpio", now.StatusText);
        }

        [Theory]
        [InlineData("absent")]
        [InlineData("unreadable")]
        public void ARackWhoseVariableGivesNothingIsNotOpenedAndItIsSaid(string how)
        {
            var rig = new DraftRig();
            var vm = Open(rig, Stored(false, ("depth", "=X")), how == "absent" ? ProjectVariablesReadResult.Absent() : ProjectVariablesReadResult.Unreadable("registro ilegible"));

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
            var vm = Open(rig, Json(Draft(twoWay: true)), Register())!;
            Enter(Element(vm, "first"), "=X/5");
            vm.RequestWrite();
            Assert.Equal(4, rig.Door.PushBackWrites.Single().Design.ValueLinks.Count);

            rig.Door.AnswerThePushBackWrite(false, "El valor de lo que gobierna el alto cambió.");
            Assert.Equal(("El valor de lo que gobierna el alto cambió.", true, true), (vm.Message, vm.MessageIsError, vm.IsDirty));
            Assert.False(vm.OffersReopen); // it is a rack of the drawing: it is closed and opened again
        }

        // ------------------------------------------------------------------ the insertion and «Variables»

        [Fact]
        public void ANewRackThatWasRefusedByItsVariablesTakesTheOnesOfNowWhenItOpensAgain()
        {
            var rig = new DraftRig();
            var vm = New(rig);
            Enter(Element(vm, "depth"), "=X");
            vm.InsertWith(Planta);
            rig.Door.AnswerThePushBackWrite(false, "cambió. Pulsa «Volver a abrir» para seguir con los de ahora.", stale: true);
            Assert.True(vm.OffersReopen);
            Assert.True(rig.Window.Drafts[0].CanReopen);

            rig.Window.ReopenDraft(rig.Window.Drafts[0]);
            rig.Door.AnswerTheRead(Register(x: 46.0));
            Assert.Equal((46.0, false), (vm.Draft.State.Pallet.Depth, rig.Window.Drafts[0].CanReopen));
            Assert.EndsWith("cambió: el borrador ya los tiene.", vm.Message);
            vm.InsertWith(Planta);
            Assert.Equal(46.0, rig.Door.PushBackWrites.Last().Design.Structure.Pallet.Depth);

            // Placed, it is a rack of the drawing: nothing to open again.
            rig.Door.AnswerThePushBackWrite(true, "Insertado.");
            Assert.False(vm.OffersReopen);
        }

        [Fact]
        public void WhatIsWrittenInVariablesReachesTheNewRackAndMarksTheOneOfTheDrawing()
        {
            var rig = new DraftRig();
            var fromDrawing = Open(rig, Stored(false, ("depth", "=X")), Register())!;
            var draft = New(rig);
            Enter(Element(draft, "depth"), "=X");

            rig.Window.ShowPage(RackCadWindowPage.Variables);
            rig.Door.AnswerTheRead(Register());
            var page = rig.Window.VariablesPage!;
            page.Select(page.Rows.Single(row => row.Name == "X"));
            page.InspectorDefinition = "54";
            page.CommitInspectorDefinition();
            page.RequestWrite();
            rig.Door.AnswerTheVariablesWrite(register: true, "PB-1");
            rig.Door.AnswerTheRead(Register(x: 54.0));

            Assert.True(fromDrawing.DrawingChange.IsChanged);
            Assert.Equal(50.0, fromDrawing.Draft.State.Pallet.Depth); // what there was before, until it is read again
            Assert.Equal(54.0, draft.Draft.State.Pallet.Depth);
            Assert.False(draft.OffersReopen);
        }

        /// <summary>The window says which open editors have work the write of «Variables» would lose: one of Push Back is one of them.</summary>
        [Fact]
        public void AnEditorWithChangesStopsTheWriteOfVariablesThatWouldRedrawItsRack()
        {
            var rig = new DraftRig();
            var stored = Stored(false, ("depth", "=X"));
            var vm = Open(rig, stored, Register())!;
            var view = ProjectVariableScanProjection.Project("2A", new RackEmbedDocument
            {
                Kind = RackEmbedDocument.KindPushBack, Id = "PB-1", Name = "PB 1", View = RackEmbedDocument.ViewPlanta, Section = -1, Design = stored,
            }, 1);

            rig.Window.ShowPage(RackCadWindowPage.Variables);
            rig.Door.AnswerWith(new(rig.Door.Reads.Last().RequestId, true, Register(), new[] { view }, new CustomPropertiesStore().Read(CustomPropertiesPayload.Absent()), null));
            var page = rig.Window.VariablesPage!;
            page.Select(page.Rows.Single(row => row.Name == "X"));
            page.InspectorDefinition = "54";
            page.CommitInspectorDefinition();
            Assert.Empty(page.Conflicts);
            Assert.True(page.CanUpdate, page.UpdateBlockedText);

            Element(vm, "weight").Type("1200"); // not confirmed: it is work too
            Assert.Equal("PB 1 tiene cambios sin escribir", Assert.Single(page.Conflicts).Title);
            Assert.False(page.CanUpdate);
            Element(vm, "weight").Cancel();
            Assert.Empty(page.Conflicts);
        }

        // ------------------------------------------------------------------ the library (ADR-0057)

        private string Saved => Path.Combine(_folder, "Nave L17" + RackProjectStore.FileExtension);

        // «Nave L17»: of two ways by SI, the depth by X, the levels of its two sides by a formula of N and the beds of a cell by their list.
        private void Save(DraftRig rig)
        {
            var editor = New(rig);
            editor.Name = "Nave L17";
            Enter(Element(editor, "kTwoWay"), "=SI");
            Enter(Element(editor, "depth"), "=X");
            Enter(Element(editor, "levels"), "=N - 1");
            editor.ClickCell(0, 0, control: false, shift: false);
            Enter(Element(editor, "cBedsLink"), "=CAMAS");
            editor.SaveToLibrary();
            rig.Window.Library.Save();
            Assert.True(File.Exists(Saved), rig.Window.ActionMessage);
        }

        private static PushBackEditorViewModel OpenSaved(DraftRig rig, ProjectVariablesReadResult register)
        {
            rig.Window.Library.OpenSelected();
            rig.Door.AnswerTheRead(register);
            Assert.False(rig.Window.ActionFailed, rig.Window.ActionMessage);
            return Active(rig);
        }

        [Fact]
        public void TheLibraryKeepsTheNumbersAndTheFormulasAndOpensThemWithTheOnesOfTheDrawing()
        {
            var rig = new DraftRig(library: _folder);
            Save(rig);
            var project = new RackProjectStore().Load(Saved);
            var tokens = new[] { "pushback.front.levels@1.1", "pushback.front.levels@2.1", "pushback.palletDepth", "pushback.rackCell.beds@1.1", "pushback.twoWay" };
            Assert.Equal(tokens, project.TemplateFormulas!.Keys.OrderBy(token => token, StringComparer.Ordinal).ToArray());
            Assert.Equal("=N - 1", project.TemplateFormulas!["pushback.front.levels@2.1"]);
            Assert.Equal((50.0, 2, 0), (project.PushBackDesign.Structure.Pallet.Depth, project.PushBackDesign.Structure.Fronts[0].LoadLevels, project.PushBackDesign.ValueLinks.Count));
            Assert.DoesNotContain("PropertyValues", File.ReadAllText(Saved)); // an earlier version opens its numbers
            Assert.DoesNotContain("TemplateFormulas", new RackProjectStore().Serialize(project)); // and nothing of it goes to a drawing

            var opened = OpenSaved(rig, Register(x: 60.0, n: 5.0));
            Assert.Equal(tokens, Linked(opened));
            Assert.Equal((60.0, 4), (opened.Draft.State.Pallet.Depth, opened.Draft.Side(PushBackSide.B).Structure.Fronts[0].LoadLevels));
            Assert.Equal((PushBackCellBeds.SoloA, true), (opened.Draft.BedsAt(0, 0), opened.IsDirty));
            opened.Discard(); // back to the numbers of the file
            if (opened.IsDirty) opened.Discard();
            Assert.Empty(Linked(opened));
            Assert.Equal((50.0, true), (opened.Draft.State.Pallet.Depth, opened.IsTwoSided));
        }

        [Fact]
        public void AVariableThatTheDrawingDoesNotHaveLeavesTheNumberOfTheFileAndSaysSo()
        {
            var rig = new DraftRig(library: _folder);
            Save(rig);
            var opened = OpenSaved(rig, Variables(Length("7b2e1d4f-3c5a-4f9b-8d2e-1a4c6e8b2e0a", "X", 46.0)));
            Assert.Equal(new[] { "pushback.palletDepth" }, Linked(opened));
            Assert.Equal((46.0, 2, true), (opened.Draft.State.Pallet.Depth, opened.Draft.Side(PushBackSide.A).Structure.Fronts[0].LoadLevels, opened.IsTwoSided));
            Assert.Contains("su fórmula «=N - 1» nombra una variable que no existe en este dibujo.", opened.Message);
            Assert.Contains("«Rack de dos sentidos»", opened.Message);

            var unread = new DraftRig(library: _folder);
            unread.Window.Library.Read();
            unread.Window.Library.SelectPath(Saved);
            var numbers = OpenSaved(unread, ProjectVariablesReadResult.Unreadable("no se pudo leer."));
            Assert.Empty(Linked(numbers));
            Assert.Contains(SelectiveTemplateFormulas.AgainText, numbers.Message);
        }

        // ------------------------------------------------------------------ the view

        [Fact]
        public void TheViewDrawsTheControlOfTheLinkableFields()
        {
            StaTestRunner.Run(() =>
            {
                int Controls(bool linkable)
                {
                    var view = new PushBackEditorView(PushBackLinkFieldsTests.Editor(twoWay: true, linkable: linkable));
                    view.Measure(new Size(1400, 1000));
                    view.Arrange(new Rect(0, 0, 1400, 1000));
                    view.UpdateLayout();
                    return Count(view);
                }

                Assert.Equal(0, Controls(linkable: false));
                // The tab that shows: the rest are made when their tab is seen; the field of a list, when «Variable…» is chosen in it (I-74 Lote 23).
                Assert.InRange(Controls(linkable: true), 5, 40);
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
