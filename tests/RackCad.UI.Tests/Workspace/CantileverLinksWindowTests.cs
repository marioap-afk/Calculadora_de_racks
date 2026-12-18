#nullable enable
using System;
using System.IO;
using System.Linq;
using System.Windows;
using System.Windows.Media;
using RackCad.Application.Persistence;
using RackCad.Application.ProjectVariables;
using RackCad.Application.Systems.Cantilever;
using RackCad.Application.Systems.Shared;
using RackCad.Application.VentanaRackCad;
using RackCad.Domain.Systems.Cantilever;
using RackCad.Domain.Systems.Shared;
using RackCad.UI.VentanaRackCad;
using Xunit;
using static RackCad.UI.Tests.CantileverLinkFieldsTests;
using static RackCad.UI.Tests.SelectiveWindowFixtures;

namespace RackCad.UI.Tests
{
    /// <summary>
    /// I-74 Lote 20 (ADR-0064): a Cantilever with variables in the window, with the same boundaries the other systems have: a new line and a design
    /// of the library wait for the variables, «Duplicar» and a line of the drawing open with the values they give now, «Volver a abrir» and
    /// «Variables» reach it, and the library keeps its formulas.
    /// </summary>
    public sealed class CantileverLinksWindowTests : IDisposable
    {
        private static readonly RackViewAddress Planta = RackViewAddress.Whole(DimensionViewKind.Planta);

        private readonly string _folder = Path.Combine(Path.GetTempPath(), "RackCadL20_" + Guid.NewGuid().ToString("N"));

        public CantileverLinksWindowTests() => Directory.CreateDirectory(_folder);

        public void Dispose()
        {
            try { Directory.Delete(_folder, true); }
            catch (IOException) { }
            catch (UnauthorizedAccessException) { }
        }

        private static CantileverEditorViewModel Active(DraftRig rig)
        {
            Assert.True(rig.Window.NewCantileverEditor != null, "«Nuevo» no muestra un Cantilever. " + rig.Window.ActionMessage);
            return rig.Window.NewCantileverEditor!;
        }

        /// <summary>A new line with «Lo esencial» filled by hand, so it resolves.</summary>
        private static CantileverEditorViewModel New(DraftRig rig, ProjectVariablesReadResult? register = null)
        {
            rig.Window.StartNewCantilever();
            rig.Door.AnswerTheRead(register ?? Register());
            var vm = Active(rig);
            Write(Plain(vm, "StationCount"), "3");
            Write(Plain(vm, "Spacing"), "96");
            Write(Plain(vm, "LevelCount"), "3");
            Write(Plain(vm, "ClearHeight"), "24");
            foreach (var (key, id) in new[] { ("ess.col", ColumnW), ("ess.arm", ArmHss) }) Pick(vm, key, id);
            Write(Plain(vm, "ess.baseLen"), "48");
            Write(Plain(vm, "ess.cut"), "36");
            Assert.False(vm.HasMissing, string.Join(" | ", vm.MissingItems.Select(item => item.Message)));
            return vm;
        }

        /// <summary>The design of the drawing with those fields linked.</summary>
        private static string Stored(params (string Key, string Text)[] links)
        {
            var vm = CantileverLinkFieldsTests.Editor();
            foreach (var (key, text) in links) Enter(Element(vm, key), text);
            return Json(vm.Draft);
        }

        /// <summary>«Editar aquí» of CAN-1, answered with that design and that register.</summary>
        private static CantileverEditorViewModel? Open(DraftRig rig, string json, ProjectVariablesReadResult register)
        {
            rig.Window.OpenRack("CAN-1");
            rig.Window.EditCantileverHere();
            rig.Door.AnswerTheCantileverOpening(json, register);
            return rig.Window.ActiveCantileverEditor;
        }

        // ------------------------------------------------------------------ a new one, and a copy

        [Fact]
        public void ANewLineWaitsForTheVariablesAndIsBornLinkable()
        {
            var rig = new DraftRig();
            var asked = rig.Window.OpenAsNewDraft(RackCadDraftSeed.Defaults(RackSystemKind.Cantilever));
            Assert.Equal((false, true, 0), (asked.Opened, asked.IsWaiting, rig.Window.Drafts.Count));
            rig.Door.AnswerTheRead(Register());
            Assert.False(Active(rig).IsDirty);
            rig.Window.DiscardDraft(rig.Window.Drafts[0]);

            var vm = New(rig);
            Enter(Element(vm, "StationCount"), "=N");
            vm.InsertWith(Planta);
            var write = Assert.Single(rig.Door.CantileverWrites);
            Assert.True(write.NewRack);
            Assert.Equal(4, write.Design.StationCount);
            Assert.Equal(new[] { "cantilever.stations" }, write.Design.ValueLinks.Keys.ToArray());
        }

        [Fact]
        public void WithoutVariablesItIsBornWithNumbersSaysWhyAndOpensAgain()
        {
            var rig = new DraftRig();
            rig.Window.StartNewCantilever();
            rig.Door.AnswerTheRead(ProjectVariablesReadResult.Unreadable("registro ilegible"));
            var vm = Active(rig);
            Assert.DoesNotContain(All(vm), field => field is SelectiveElementFieldItem);
            Assert.Contains("registro ilegible", vm.Message);
            Assert.EndsWith(" Para vincularlos, pulsa «Volver a abrir».", vm.Message);
            Assert.True(rig.Window.Drafts[0].CanReopen);

            Write(Plain(vm, "Spacing"), "90");
            rig.Window.ReopenDraft(rig.Window.Drafts[0]);
            rig.Door.AnswerTheRead(Register());
            Assert.Same(vm, Active(rig));
            Assert.Equal("Las variables se volvieron a leer.", vm.Message);
            Assert.False(rig.Window.Drafts[0].CanReopen);
            Enter(Element(vm, "StationCount"), "=N");
            Assert.Equal(90.0, vm.Draft.Design.ColumnCentreSpacing);
        }

        [Fact]
        public void ACopyKeepsItsLinksWithTheValuesOfNow()
        {
            var rig = new DraftRig();
            var original = New(rig);
            Enter(Element(original, "Spacing"), "=X");
            Enter(Element(original, "ess.arm.link"), "=BRAZO");
            original.ClickCell(new CantileverLineCell(1, 1, CantileverArmSide.PositiveY), control: false, shift: false);
            Enter(Element(original, "insp.cut"), "=X * 0.4");

            rig.Window.DuplicateDraft(rig.Window.Drafts[0]);
            rig.Door.AnswerTheRead(Register(x: 110.0));

            var copy = Active(rig);
            Assert.NotSame(original, copy);
            Assert.Equal(new[] { "cantilever.arm.cutLength@2.2.1", "cantilever.defaultArm.section", "cantilever.spacing" }, Linked(copy));
            Assert.Equal((110.0, true, "=X"), (copy.Draft.Design.ColumnCentreSpacing, copy.IsDirty, Element(copy, "Spacing").Text));
            Assert.Equal("Variable de proyecto «X»", Element(copy, "Spacing").SourceText);
            Assert.Equal(44.0, copy.Draft.ValueOf(PropertyId.Parse("cantilever.arm.cutLength@2.2.1")));
            Assert.Equal(110.0, original.Draft.Design.ColumnCentreSpacing); // the original took them too: it is not in the drawing
        }

        [Fact]
        public void ThereIsNoCopyWhenAVariableGivesNothing()
        {
            var rig = new DraftRig();
            var original = New(rig);
            Enter(Element(original, "Spacing"), "=X");

            rig.Window.DuplicateDraft(rig.Window.Drafts[0]);
            rig.Door.AnswerTheRead(ProjectVariablesReadResult.Absent());

            Assert.Single(rig.Window.Drafts);
            Assert.StartsWith("No se pudo copiar el diseño: ", rig.Window.ActionMessage);
            Assert.True(rig.Window.ActionFailed);
            Assert.Equal(100.0, original.Draft.Design.ColumnCentreSpacing);
            Assert.StartsWith("Una variable de esta línea ya no da su valor: ", original.Message);
        }

        // ------------------------------------------------------------------ a line of the drawing

        [Fact]
        public void ALineOpensWithTheNumbersItsVariablesGiveNow()
        {
            var rig = new DraftRig();
            var stored = Stored(("Spacing", "=X"), ("StationCount", "=N"), ("ess.arm.link", "=BRAZO"));

            var same = Open(rig, stored, Register())!;
            Assert.Equal(("Limpio", "=X"), (same.StatusText, Element(same, "Spacing").Text));
            same.RequestClose();

            var now = Open(rig, stored, Register(x: 104.0, n: 5.0))!;
            Assert.NotSame(same, now);
            Assert.True(now.IsDirty);
            Assert.Equal((104.0, 5), (now.Draft.Design.ColumnCentreSpacing, now.Draft.Design.StationCount));
            Assert.Contains("cambiaron: el borrador ya los tiene.", now.Message);

            now.RequestWrite();
            var write = rig.Door.CantileverWrites.Single();
            Assert.Equal((104.0, 3), (write.Design.ColumnCentreSpacing, write.Design.ValueLinks.Count));
            rig.Door.AnswerTheCantileverWrite(true, "AutoCAD redibujó 1 vista del rack con el borrador.");
            Assert.Equal("Limpio", now.StatusText);
            Assert.Equal(3, Linked(now).Length);
        }

        [Theory]
        [InlineData("absent")]
        [InlineData("unreadable")]
        public void ALineWhoseVariableGivesNothingIsNotOpenedAndItIsSaid(string how)
        {
            var rig = new DraftRig();
            var vm = Open(rig, Stored(("Spacing", "=X")), how == "absent" ? ProjectVariablesReadResult.Absent() : ProjectVariablesReadResult.Unreadable("registro ilegible"));

            Assert.Null(vm);
            Assert.True(rig.Window.ActionFailed);
            Assert.StartsWith("No se pudo abrir la línea: ", rig.Window.ActionMessage);
            Assert.EndsWith(" Repáralo en «Variables».", rig.Window.ActionMessage);
        }

        /// <summary>A line with no links opens whatever the variables are: its fields take only numbers when they cannot be read.</summary>
        [Fact]
        public void ALineWithNoVariablesAlwaysOpens()
        {
            var rig = new DraftRig();
            var vm = Open(rig, Json(Draft()), ProjectVariablesReadResult.Unreadable("registro ilegible"))!;
            Assert.DoesNotContain(All(vm), field => field is SelectiveElementFieldItem);
            Assert.Equal("Limpio", vm.StatusText);
        }

        // ------------------------------------------------------------------ the insertion and «Variables»

        [Fact]
        public void ANewLineThatWasRefusedByItsVariablesTakesTheOnesOfNowWhenItOpensAgain()
        {
            var rig = new DraftRig();
            var vm = New(rig);
            Enter(Element(vm, "Spacing"), "=X");
            vm.InsertWith(Planta);
            rig.Door.AnswerTheCantileverWrite(false, "cambió. Pulsa «Volver a abrir» para seguir con los de ahora.", stale: true);
            Assert.True(vm.OffersReopen);
            Assert.True(rig.Window.Drafts[0].CanReopen);

            rig.Window.ReopenDraft(rig.Window.Drafts[0]);
            rig.Door.AnswerTheRead(Register(x: 92.0));
            Assert.Equal((92.0, false), (vm.Draft.Design.ColumnCentreSpacing, rig.Window.Drafts[0].CanReopen));
            Assert.EndsWith("cambió: el borrador ya los tiene.", vm.Message);
            vm.InsertWith(Planta);
            Assert.Equal(92.0, rig.Door.CantileverWrites.Last().Design.ColumnCentreSpacing);

            // Placed, it is a line of the drawing: nothing to open again.
            rig.Door.AnswerTheCantileverWrite(true, "Insertado.");
            Assert.False(vm.OffersReopen);
        }

        [Fact]
        public void WhatIsWrittenInVariablesReachesTheNewLineAndMarksTheOneOfTheDrawing()
        {
            var rig = new DraftRig();
            var fromDrawing = Open(rig, Stored(("Spacing", "=X")), Register())!;
            var draft = New(rig);
            Enter(Element(draft, "Spacing"), "=X");

            rig.Window.ShowPage(RackCadWindowPage.Variables);
            rig.Door.AnswerTheRead(Register());
            var page = rig.Window.VariablesPage!;
            page.Select(page.Rows.Single(row => row.Name == "X"));
            page.InspectorDefinition = "108";
            page.CommitInspectorDefinition();
            page.RequestWrite();
            rig.Door.AnswerTheVariablesWrite(register: true, "CAN-1");
            rig.Door.AnswerTheRead(Register(x: 108.0));

            Assert.True(fromDrawing.DrawingChange.IsChanged);
            Assert.Equal(100.0, fromDrawing.Draft.Design.ColumnCentreSpacing); // what there was before, until it is read again
            Assert.Equal(108.0, draft.Draft.Design.ColumnCentreSpacing);
            Assert.False(draft.OffersReopen);
        }

        /// <summary>The window says which open editors have work the write of «Variables» would lose: one of Cantilever is one of them.</summary>
        [Fact]
        public void AnEditorWithChangesStopsTheWriteOfVariablesThatWouldRedrawItsLine()
        {
            var rig = new DraftRig();
            var stored = Stored(("Spacing", "=X"));
            var vm = Open(rig, stored, Register())!;
            var view = ProjectVariableScanProjection.Project("2A", new RackEmbedDocument
            {
                Kind = RackEmbedDocument.KindCantilever, Id = "CAN-1", Name = "CAN 1", View = RackEmbedDocument.ViewPlanta, Section = -1, Design = stored,
            }, 1);

            rig.Window.ShowPage(RackCadWindowPage.Variables);
            rig.Door.AnswerWith(new(rig.Door.Reads.Last().RequestId, true, Register(), new[] { view }, new CustomPropertiesStore().Read(CustomPropertiesPayload.Absent()), null));
            var page = rig.Window.VariablesPage!;
            page.Select(page.Rows.Single(row => row.Name == "X"));
            page.InspectorDefinition = "108";
            page.CommitInspectorDefinition();
            Assert.Empty(page.Conflicts);
            Assert.True(page.CanUpdate, page.UpdateBlockedText);

            Element(vm, "ess.baseLen").Type("50"); // not confirmed: it is work too
            Assert.Equal("CAN 1 tiene cambios sin escribir", Assert.Single(page.Conflicts).Title);
            Assert.False(page.CanUpdate);
            Element(vm, "ess.baseLen").Cancel();
            Assert.Empty(page.Conflicts);
        }

        // ------------------------------------------------------------------ the library (ADR-0057)

        private string Saved => Path.Combine(_folder, "Nave L20" + RackProjectStore.FileExtension);

        // «Nave L20»: the spacing by X, the stations by a formula of N, the profile of the arm by its list and the cut of one cell by X.
        private void Save(DraftRig rig)
        {
            var editor = New(rig);
            editor.Name = "Nave L20";
            Enter(Element(editor, "Spacing"), "=X");
            Enter(Element(editor, "StationCount"), "=N - 1");
            Enter(Element(editor, "ess.arm.link"), "=BRAZO");
            editor.ClickCell(new CantileverLineCell(0, 0, CantileverArmSide.PositiveY), control: false, shift: false);
            Enter(Element(editor, "insp.cut"), "=X * 0.4");
            editor.SaveToLibrary();
            rig.Window.Library.Save();
            Assert.True(File.Exists(Saved), rig.Window.ActionMessage);
        }

        private static CantileverEditorViewModel OpenSaved(DraftRig rig, ProjectVariablesReadResult register)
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
            var tokens = new[] { "cantilever.arm.cutLength@1.1.1", "cantilever.defaultArm.section", "cantilever.spacing", "cantilever.stations" };
            Assert.Equal(tokens, project.TemplateFormulas!.Keys.OrderBy(token => token, StringComparer.Ordinal).ToArray());
            Assert.Equal("=N - 1", project.TemplateFormulas!["cantilever.stations"]);
            Assert.Equal((100.0, 3, 0), (project.CantileverLineDesign.ColumnCentreSpacing, project.CantileverLineDesign.StationCount, project.CantileverLineDesign.ValueLinks.Count));
            Assert.DoesNotContain("PropertyValues", File.ReadAllText(Saved)); // an earlier version opens its numbers
            Assert.DoesNotContain("TemplateFormulas", new RackProjectStore().Serialize(project)); // and nothing of it goes to a drawing

            var opened = OpenSaved(rig, Register(x: 110.0, n: 5.0));
            Assert.Equal(tokens, Linked(opened));
            Assert.Equal((110.0, 4, true), (opened.Draft.Design.ColumnCentreSpacing, opened.Draft.Design.StationCount, opened.IsDirty));
            opened.Discard(); // back to the numbers of the file
            if (opened.IsDirty) opened.Discard();
            Assert.Empty(Linked(opened));
            Assert.Equal(100.0, opened.Draft.Design.ColumnCentreSpacing);
        }

        [Fact]
        public void AVariableThatTheDrawingDoesNotHaveLeavesTheNumberOfTheFileAndSaysSo()
        {
            var rig = new DraftRig(library: _folder);
            Save(rig);
            var opened = OpenSaved(rig, Variables(Length("7b2e1d4f-3c5a-4f9b-8d2e-1a4c6e8b2e0a", "X", 92.0)));
            Assert.Equal(new[] { "cantilever.arm.cutLength@1.1.1", "cantilever.spacing" }, Linked(opened));
            Assert.Equal((92.0, 3), (opened.Draft.Design.ColumnCentreSpacing, opened.Draft.Design.StationCount));
            Assert.Contains("su fórmula «=N - 1» nombra una variable que no existe en este dibujo.", opened.Message);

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
                    var view = new CantileverEditorView(CantileverLinkFieldsTests.Editor(linkable: linkable));
                    view.Measure(new Size(1400, 1000));
                    view.Arrange(new Rect(0, 0, 1400, 1000));
                    view.UpdateLayout();
                    return Count(view);
                }

                Assert.Equal(0, Controls(linkable: false));
                // The section (its button «Variable…»), the cut and the slope: the body is a choice, whose field comes with its option «Variable…»
                // (I-74 Lote 23); the rest are made when their tab or group is opened.
                Assert.Equal(3, Controls(linkable: true));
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
