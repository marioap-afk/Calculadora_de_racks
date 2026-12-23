#nullable enable
using System;
using System.Collections.Generic;
using System.Linq;
using RackCad.Application.CustomProperties;
using RackCad.Application.Persistence;
using RackCad.Application.ProjectVariables;
using RackCad.Application.VentanaRackCad;
using RackCad.Application.Workspace;
using RackCad.UI.VentanaRackCad;
using Xunit;
using static RackCad.UI.Tests.SelectiveWindowFixtures;

namespace RackCad.UI.Tests
{
    /// <summary>
    /// H213 (Hallazgos de Cambios): in the page «Variables», a variable marked to be removed, another one with its name imported from the
    /// library, and «No eliminar» left two variables with one name in the draft, and nobody said it: «Actualizar» only said «Hay 2 valores no
    /// válidos.». The page says the clash before «No eliminar» and when it brings the variable back, keeps both as they are (no rename, no
    /// overwrite, no choice made for the user, every reference by its identity), and says how to end it; the user ends it.
    /// </summary>
    public class VariablesRecoverTwinTests
    {
        private const string Holgura = "Holgura estándar";
        private static readonly SessionId Session = new(7);
        private static readonly ProjectVariablesStore VariablesStore = new();

        /// <summary>The drawing: «Holgura estándar» (10), used by the Selectivo A when <paramref name="bound"/>.</summary>
        private static VariablesDoorRead ReadOf(bool bound)
        {
            var authored = Store.Deserialize(Authored(Structure(), bound: bound));
            var entries = new List<ProjectVariableScanEntry> { ProjectVariableScanEntry.Selective("D1", RackId, authored, 1) };
            return new VariablesDoorRead(1, true, Register(10.0), entries, new CustomPropertiesStore().Read(CustomPropertiesPayload.Absent()), null);
        }

        private static VariablesPageViewModel Page(bool bound)
        {
            var page = new VariablesPageViewModel(Session);
            Assert.True(page.Load(ReadOf(bound)));
            return page;
        }

        /// <summary>The library of a client: «Holgura estándar» = 12 and «Alta» = Holgura estándar + 2, written as «Actualizar» writes them.</summary>
        private static string Client()
        {
            var keyed = new List<(string, string)> { ("h", Holgura), ("a", "Alta") };
            var draft = new List<ProjectVariableDraftRow>
            {
                new("h", true, Holgura, "12", Type: VariableType.Length),
                new("a", true, "Alta", ProjectVariableFormulaText.Encode("=Holgura estándar + 2", keyed), Type: VariableType.Length),
            };
            var plan = ProjectVariablesBatch.Plan(ProjectVariablesReadResult.Absent(), Array.Empty<ProjectVariableScanEntry>(),
                new ProjectVariablesBatchRequest(draft, Array.Empty<string>()));
            Assert.True(plan.IsSuccess, string.Join(" | ", plan.Errors.Select(e => e.Text)));
            var written = VariablesStore.Deserialize(VariablesStore.Serialize(plan.Plan.RegistryMutation.Replacement)).Document.ToProjectVariables();
            return ProjectVariablesLibrary.Export(written, written.Select(v => v.Id).ToList()).Json;
        }

        private static void Name(VariablesPageViewModel page, string text)
        {
            page.InspectorName = text;
            page.CommitInspectorName();
        }

        private static void Define(VariablesPageViewModel page, string text)
        {
            page.InspectorDefinition = text;
            page.CommitInspectorDefinition();
        }

        // The removed variable of the drawing, its twin imported from the library and «Alta», which uses the twin.
        private static (VariablesPageViewModel Page, VariableRowItem Drawing, VariableRowItem Imported, VariableRowItem Alta) RemovedThenImported(bool bound)
        {
            var page = Page(bound);
            var drawing = page.Rows.Single();
            page.Select(drawing);
            if (bound)
            {
                page.AskUnlink();
                page.ConfirmUnlink();
            }
            else
            {
                page.Delete();
            }

            Assert.True(drawing.IsRemoved);
            page.PreviewImport(Client(), "Cliente.json");
            page.ConfirmImport();
            Assert.Equal(3, page.Rows.Count);
            var imported = page.Rows.Single(r => r.IsNew && r.Name == Holgura);
            var alta = page.Rows.Single(r => r.Name == "Alta");
            return (page, drawing, imported, alta);
        }

        private const string TwinWords = "«Holgura estándar» (nueva, 12)";

        private const string HowToEnd = "cambia el nombre de una o elimina una antes de «Actualizar».";

        // ------------------------------------------------------------------ the reproduction of H213

        [Fact]
        public void TheImportThatTakesTheNameOfARemovedVariableWarnsInItsPreview()
        {
            var page = Page(bound: false);
            page.Select(page.Rows.Single());
            page.Delete();
            page.PreviewImport(Client(), "Cliente.json");

            var entry = page.ImportEntries.Single(e => e.Name == Holgura);
            Assert.Equal(LibraryImportStatus.New, entry.Status); // the rule of the library is not changed: it is added, with its name
            Assert.Equal(Holgura, entry.FinalName);
            Assert.Equal("En el borrador, «Holgura estándar» se va a eliminar: si pulsas «No eliminar», su nombre se repetirá con esta.", entry.Warning);
            Assert.Equal(string.Empty, page.ImportEntries.Single(e => e.Name == "Alta").Warning);

            // Not removed any more: the library sees the variable of the drawing again, and the warning goes.
            page.CancelLibrary();
            page.UndoDelete();
            page.PreviewImport(Client(), "Cliente.json");
            entry = page.ImportEntries.Single(e => e.Name == Holgura);
            Assert.Equal(LibraryImportStatus.Conflict, entry.Status);
            Assert.Equal(string.Empty, entry.Warning);
        }

        [Theory]
        [InlineData(false)]
        [InlineData(true)]
        public void TheRemovedVariableSaysBeforeNoEliminarThatItsNameWouldRepeat(bool bound)
        {
            var (page, drawing, _, _) = RemovedThenImported(bound);
            page.Select(drawing);

            var removed = bound ? "Se eliminará al actualizar. Antes, Selectivo A deja de seguirla y conserva 10." : "Se eliminará al actualizar.";
            Assert.Equal(removed + " Si pulsas «No eliminar», su nombre se repetirá con " + TwinWords + ": se conservan las dos y, para escribir, "
                         + HowToEnd, page.RemovedText);
            Assert.True(page.CanUpdate, page.UpdateBlockedText); // removed, the draft is right
        }

        [Theory]
        [InlineData(false)]
        [InlineData(true)]
        public void NoEliminarKeepsBothAsTheyAreSaysTheClashAndActualizarSaysWhichName(bool bound)
        {
            var (page, drawing, imported, alta) = RemovedThenImported(bound);
            var altaForm = alta.KeyForm;
            page.Select(drawing);
            page.UndoDelete();

            // Both stay: their names, their definitions and their keys; nothing renamed, replaced or chosen.
            Assert.False(drawing.IsRemoved);
            Assert.Equal(Holgura, drawing.Name);
            Assert.Equal(Holgura, imported.Name);
            Assert.Equal("10", drawing.KeyForm);
            Assert.Equal("12", imported.KeyForm);
            Assert.Equal(altaForm, alta.KeyForm); // «Alta» still follows the imported one, by its key
            Assert.Contains(imported.Key, alta.KeyForm, StringComparison.Ordinal);
            Assert.Equal(3, page.Rows.Count);
            if (bound) Assert.NotEmpty(page.Consumers); // the rack still uses the one of the drawing

            Assert.True(page.MessageIsError);
            Assert.Equal("«Holgura estándar» ya no se eliminará, y su nombre se repite con " + TwinWords
                         + ". Se conservan las dos, con su valor y lo que las usa: " + HowToEnd, page.Message);
            Assert.Equal("Ya hay otra variable con este nombre.", page.InspectorNameError);
            Assert.False(page.CanUpdate);
            Assert.Equal("El nombre «Holgura estándar» está repetido: " + HowToEnd, page.UpdateBlockedText);
        }

        // ------------------------------------------------------------------ the ways out

        [Fact]
        public void RenamingTheImportedOneEndsTheClashAndKeepsEveryReference()
        {
            var (page, drawing, imported, alta) = RemovedThenImported(bound: true);
            page.Select(drawing);
            page.UndoDelete();

            page.Select(imported);
            Name(page, "Holgura cliente");

            Assert.True(page.CanUpdate, page.UpdateBlockedText);
            Assert.Equal(string.Empty, page.InspectorNameError);
            Assert.Equal(string.Empty, page.Message); // the clash is over: its message goes
            Assert.Equal("=Holgura cliente + 2", alta.DefinitionShown);
            Assert.Contains("Nueva: «Holgura cliente» = 12.", page.Changes);
            Assert.DoesNotContain(page.Changes, c => c.Contains("eliminar", StringComparison.OrdinalIgnoreCase));
            page.Select(drawing);
            Assert.NotEmpty(page.Consumers);
        }

        [Fact]
        public void RenamingTheOneOfTheDrawingEndsTheClashToo()
        {
            var (page, drawing, imported, _) = RemovedThenImported(bound: false);
            page.Select(drawing);
            page.UndoDelete();
            Name(page, "Holgura anterior");

            Assert.True(page.CanUpdate, page.UpdateBlockedText);
            Assert.Contains("Renombrar «Holgura estándar» a «Holgura anterior». No redibuja ningún rack.", page.Changes);
            Assert.Equal(Holgura, imported.Name);
        }

        [Fact]
        public void RemovingTheRecoveredOneAgainLeavesTheImportAsItWas()
        {
            var (page, drawing, _, _) = RemovedThenImported(bound: false);
            page.Select(drawing);
            page.UndoDelete();
            page.Delete();

            Assert.True(drawing.IsRemoved);
            Assert.True(page.CanUpdate, page.UpdateBlockedText);
            Assert.Contains("Eliminar «Holgura estándar».", page.Changes);
        }

        [Fact]
        public void DescartarDropsTheImportAndTheRemovalTogether()
        {
            var (page, drawing, _, _) = RemovedThenImported(bound: false);
            page.Select(drawing);
            page.UndoDelete();
            page.Discard();

            Assert.False(page.IsDirty);
            Assert.Equal(Holgura, page.Rows.Single().Name);
            Assert.False(page.Rows.Single().IsRemoved);
        }

        // ------------------------------------------------------------------ the cases that were right stay as they were

        [Fact]
        public void NoEliminarWithNoOtherVariableOfItsNameSaysNothingNew()
        {
            var page = Page(bound: false);
            page.Select(page.Rows.Single());
            page.Delete();
            Assert.Equal("Se eliminará al actualizar.", page.RemovedText);

            page.UndoDelete();
            Assert.False(page.IsDirty);
            Assert.Equal(string.Empty, page.Message);
        }

        [Fact]
        public void ANewVariableNamedLikeTheRemovedOneWithOtherCaseAndSpacesIsATwinAsTheBatchSaysAndARenamedOneIsNot()
        {
            var page = Page(bound: false);
            var drawing = page.Rows.Single();
            page.Select(drawing);
            page.Delete();
            page.NewVariable();
            var other = page.Selected!;
            Name(page, "  holgura ESTÁNDAR ");
            page.InspectorDefinition = "4";
            page.CommitInspectorDefinition();

            page.Select(drawing);
            Assert.Equal("Se eliminará al actualizar. Si pulsas «No eliminar», su nombre se repetirá con «holgura ESTÁNDAR» (nueva, 4): se conservan las dos y, "
                         + "para escribir, " + HowToEnd, page.RemovedText);

            page.Select(other);
            Name(page, "Holgura nueva");
            page.Select(drawing);
            Assert.Equal("Se eliminará al actualizar.", page.RemovedText);
            page.UndoDelete();
            Assert.Equal(string.Empty, page.Message);
            Assert.True(page.CanUpdate, page.UpdateBlockedText);
        }

        [Fact]
        public void TheMessageOfNoEliminarStaysWhileItsClashLastsAndGoesWhenItEndsAlsoWithAnotherNameRepeated()
        {
            var (page, drawing, imported, alta) = RemovedThenImported(bound: false);
            page.Select(drawing);
            page.UndoDelete();
            var said = page.Message;

            page.Select(alta); // an edit that does not end it
            page.InspectorDefinition = "=Holgura estándar + 3";
            page.CommitInspectorDefinition();
            Assert.Equal(said, page.Message);

            page.NewVariable(); // another clash, of other names
            Name(page, "Otra");
            Define(page, "1");
            page.NewVariable();
            Name(page, "otra");
            Define(page, "2");
            Assert.Equal(said, page.Message);
            // «Alta» was written naming «Holgura estándar» while two have that name: the page does not choose one for it (Encode leaves the
            // name as written), so «Alta» has its own reason, counted apart.
            Assert.Equal("Los nombres «Holgura estándar» y «Otra» están repetidos: " + HowToEnd + " Hay además 1 valor no válido.", page.UpdateBlockedText);

            page.Select(imported);
            Name(page, "Holgura cliente");
            Assert.Equal(string.Empty, page.Message); // its clash is over, though «Otra» still repeats
            Assert.Equal("El nombre «Otra» está repetido: " + HowToEnd, page.UpdateBlockedText); // and «Alta» names the one left with its name
            Assert.Equal("=Holgura estándar + 3", alta.DefinitionShown);
        }

        [Fact]
        public void NamesWithBracesAreNotRepeatsAsTheBatchSays()
        {
            var page = Page(bound: false);
            page.NewVariable();
            Name(page, "{a}");
            Define(page, "1");
            page.NewVariable();
            Name(page, "{a}");
            Define(page, "2");

            Assert.Equal("Hay 2 valores no válidos.", page.UpdateBlockedText);
            Assert.Equal("El nombre no puede llevar llaves «{ }».", page.InspectorNameError);
        }

        [Fact]
        public void ARepeatedNameTypedByTheUserIsNamedByActualizarToo()
        {
            var page = Page(bound: false);
            page.NewVariable();
            Name(page, "Alta");
            page.InspectorDefinition = "3";
            page.CommitInspectorDefinition();
            page.NewVariable();
            Name(page, "alta");
            page.InspectorDefinition = "4";
            page.CommitInspectorDefinition();

            Assert.Equal("El nombre «Alta» está repetido: " + HowToEnd, page.UpdateBlockedText);

            page.InspectorDefinition = "4,5"; // another problem besides
            page.CommitInspectorDefinition();
            Assert.Equal("El nombre «Alta» está repetido: " + HowToEnd + " Hay además 1 valor no válido.", page.UpdateBlockedText);
        }
    }
}
