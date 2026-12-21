#nullable enable
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using RackCad.Application.CustomProperties;
using RackCad.Application.Persistence;
using RackCad.Application.ProjectVariables;
using RackCad.Application.Systems.Selective;
using RackCad.Application.VentanaRackCad;
using RackCad.Application.Workspace;
using RackCad.UI.VentanaRackCad;
using Xunit;
using static RackCad.UI.Tests.SelectiveWindowFixtures;

namespace RackCad.UI.Tests
{
    /// <summary>
    /// I-84 (ID26): «Exportar…» and «Importar…» of the page «Variables». The export writes the drawing as it was read; the import shows its
    /// preview, changes nothing until «Agregar al borrador», then adds NEW rows to the draft, which «Actualizar» writes in its one request (one
    /// «U») and «Descartar» removes. The rules are Application's (<see cref="ProjectVariablesLibrary"/>); this checks the page says and does them.
    /// </summary>
    public class VariablesLibraryPageTests
    {
        private static readonly SessionId Session = new(7);
        private static readonly ProjectVariablesStore VariablesStore = new();

        private sealed class Files : IVariablesLibraryFiles
        {
            public string? SavePath { get; set; } = @"C:\cliente\Variables.json";

            public string? OpenPath { get; set; } = @"C:\cliente\Bodega.json";

            public string OpenText { get; set; } = string.Empty;

            public Dictionary<string, string> Written { get; } = new();

            public int Asked { get; private set; }

            public string? AskSavePath(string suggestedName)
            {
                Asked++;
                return SavePath;
            }

            public string? AskOpenPath()
            {
                Asked++;
                return OpenPath;
            }

            public void WriteText(string path, string text) => Written[path] = text;

            public string ReadText(string path) => OpenText;
        }

        /// <summary>The drawing of the page: «Holgura estándar» (10) and the Selectivo A that uses it.</summary>
        private static VariablesDoorRead ReadOf(ProjectVariablesReadResult? registry = null)
        {
            var authored = Store.Deserialize(Authored(Structure(), bound: true));
            var entries = new List<ProjectVariableScanEntry> { ProjectVariableScanEntry.Selective("D1", RackId, authored, 1) };
            return new VariablesDoorRead(1, true, registry ?? Register(10.0), entries, new CustomPropertiesStore().Read(CustomPropertiesPayload.Absent()), null);
        }

        private static (VariablesPageViewModel Page, Files Files) Page(ProjectVariablesReadResult? registry = null)
        {
            var page = new VariablesPageViewModel(Session);
            Assert.True(page.Load(ReadOf(registry)));
            var files = new Files();
            page.LibraryFiles = files;
            return (page, files);
        }

        /// <summary>A library of a client: the variables of a drawing written by «Actualizar» over <paramref name="over"/>, exported whole.</summary>
        private static string LibraryOf(ProjectVariablesReadResult over, params (string Key, string Name, string Text, VariableType Type)[] rows)
        {
            var existing = over.Document?.ToProjectVariables() ?? Array.Empty<ProjectVariable>();
            var keyed = existing.Select(v => (v.Id.Value, v.Name)).Concat(rows.Select(r => (r.Key, r.Name))).ToList();
            var draft = existing.Select(v => new ProjectVariableDraftRow(v.Id.Value, false, v.Name, null, Type: v.Type))
                .Concat(rows.Select(r => new ProjectVariableDraftRow(r.Key, true, r.Name, ProjectVariableFormulaText.Encode(r.Text, keyed), Type: r.Type))).ToList();
            var plan = ProjectVariablesBatch.Plan(over, Array.Empty<ProjectVariableScanEntry>(), new ProjectVariablesBatchRequest(draft, Array.Empty<string>()));
            Assert.True(plan.IsSuccess, string.Join(" | ", plan.Errors.Select(e => e.Text)));
            var written = VariablesStore.Deserialize(VariablesStore.Serialize(plan.Plan.RegistryMutation.Replacement)).Document.ToProjectVariables();
            return ProjectVariablesLibrary.Export(written, written.Select(v => v.Id).ToList()).Json;
        }

        /// <summary>The client's library: «Holgura estándar» = <paramref name="holgura"/>, «Alta» = Holgura estándar + 2 and a text «Cliente».</summary>
        private static string Client(double holgura = 10.0)
            => LibraryOf(ProjectVariablesReadResult.Absent(),
                ("h", "Holgura estándar", holgura.ToString(System.Globalization.CultureInfo.InvariantCulture), VariableType.Length),
                ("a", "Alta", "=Holgura estándar + 2", VariableType.Length),
                ("c", "Cliente", "Bodega norte", VariableType.Text));

        private static LibraryImportItem Item(VariablesPageViewModel page, string name) => page.ImportEntries.Single(e => e.Name == name);

        // ------------------------------------------------------------------ export

        [Fact]
        public void ExportWritesTheChosenVariablesOfTheDrawingToTheFileTheUserChose()
        {
            var (page, files) = Page();
            Assert.True(page.CanExport);
            page.BeginExport();

            Assert.True(page.IsExporting);
            var entry = Assert.Single(page.ExportEntries);
            Assert.Equal("Holgura estándar", entry.Name);
            Assert.Equal("Exportar «Holgura estándar»", entry.AutomationName);
            Assert.True(page.CanSaveExport);

            page.SaveExport();

            var text = Assert.Single(files.Written).Value;
            var library = ProjectVariablesLibrary.Read(text, SelectiveLinkedContext.WithoutProducts);
            Assert.True(library.IsReadable, library.Error);
            Assert.Equal("Holgura estándar", Assert.Single(library.Variables).Name);
            Assert.False(page.IsExporting);
            Assert.Equal("Exportadas 1 variable a «Variables.json».", page.Message);
            Assert.False(page.IsDirty); // exporting does not touch the draft
        }

        [Fact]
        public void ExportWithNothingChosenOrACancelledDialogWritesNothing()
        {
            var (page, files) = Page();
            page.BeginExport();
            page.ExportEntries[0].IsChosen = false;
            Assert.False(page.CanSaveExport);
            page.SaveExport();
            Assert.Equal(0, files.Asked);

            page.ExportEntries[0].IsChosen = true;
            files.SavePath = null;
            page.SaveExport();
            Assert.Empty(files.Written);
            Assert.True(page.IsExporting); // the list stays, to save again

            page.CancelLibrary();
            Assert.False(page.IsExporting);
            Assert.Empty(page.ExportEntries);
        }

        [Fact]
        public void ExportSaysTheDraftDoesNotGoInTheFile()
        {
            var (page, files) = Page();
            page.InspectorDefinition = "12";
            page.CommitInspectorDefinition();
            page.BeginExport();
            Assert.Equal("Se exporta lo que tiene el dibujo, sin el borrador sin escribir. Lo que usa una fórmula elegida va también.", page.ExportNote);
            page.SaveExport();

            var variable = Assert.Single(ProjectVariablesLibrary.Read(files.Written.Values.Single(), SelectiveLinkedContext.WithoutProducts).Variables);
            Assert.Equal(10.0, variable.Definition.LiteralValue); // the drawing's, not the draft's 12
            Assert.EndsWith("El borrador sin escribir no va en el archivo.", page.Message, StringComparison.Ordinal);
            Assert.True(page.IsDirty); // the draft stays
        }

        // ------------------------------------------------------------------ import

        [Fact]
        public void ThePreviewSaysWhatIsAddedAndWhatIsLeftOutAndTheDraftDoesNotChangeUntilConfirmed()
        {
            var (page, files) = Page();
            files.OpenText = Client();

            page.BeginImport();

            Assert.True(page.IsImporting);
            Assert.Equal("Importar variables de «Bodega.json»", page.ImportTitle);
            Assert.Equal("Ya está en el dibujo con el mismo valor: se omite.", Item(page, "Holgura estándar").Text);
            Assert.Equal("Se agrega.", Item(page, "Alta").Text);
            Assert.Equal("=Holgura estándar + 2", Item(page, "Alta").DefinitionShown);
            Assert.Equal("2 se agregan; 1 ya está igual y se omite.", page.ImportSummary);
            Assert.True(page.CanConfirmImport);
            Assert.Single(page.Rows);   // nothing in the draft yet
            Assert.False(page.IsDirty);

            page.ConfirmImport();

            Assert.False(page.IsImporting);
            Assert.Equal(new[] { "Holgura estándar", "Alta", "Cliente" }, page.Rows.Select(r => r.Name));
            Assert.All(page.Rows.Skip(1), r => Assert.Equal("Nueva", r.Tag));
            Assert.Equal("Alta", page.Selected!.Name);
            Assert.Equal("12", page.InspectorValueText); // it follows the variable of the drawing
            Assert.True(page.CanUpdate, page.UpdateBlockedText);
            Assert.Equal("Se agregaron 2 variables de «Bodega.json» al borrador. El dibujo no cambia hasta «Actualizar»; «Descartar» descarta todo el borrador, también estas.", page.Message);

            // «Actualizar» is ONE request with the whole draft: the new formula points to the variable of the drawing by its identity.
            var write = page.BuildWrite(5)!;
            var alta = write.Batch.Rows.Single(r => r.Name == "Alta");
            Assert.True(alta.IsNew);
            Assert.Equal("={§" + VarId + "§} + 2", alta.DefinitionText);
            Assert.Equal(VariableType.Text, write.Batch.Rows.Single(r => r.Name == "Cliente").Type);

            page.Discard();
            Assert.Equal(new[] { "Holgura estándar" }, page.Rows.Select(r => r.Name));
            Assert.False(page.IsDirty);
        }

        [Fact]
        public void AConflictIsRenamedByDefaultAndTheUserCanUseTheOneOfTheDrawingWithoutReplacingIt()
        {
            var (page, files) = Page();
            files.OpenText = Client(holgura: 12.0);
            page.BeginImport();

            var holgura = Item(page, "Holgura estándar");
            Assert.Equal(LibraryImportStatus.Conflict, holgura.Status);
            Assert.Equal("Agregar con otro nombre", holgura.Choice!.Label);
            Assert.Equal(new[] { "Agregar con otro nombre", "Usar la del dibujo", "No importarla" }, holgura.Choices.Select(c => c.Label));
            Assert.Equal("Qué hacer con «Holgura estándar»", holgura.ChoiceAutomationName);
            Assert.Equal("El dibujo tiene «Holgura estándar» con otro valor, que no se cambia. Se agrega como «Holgura estándar 2».", holgura.Text);
            var list = holgura.Choices;

            holgura.Choice = holgura.Choices.Single(c => c.Choice == LibraryConflictChoice.UseExisting);

            Assert.Same(list, holgura.Choices); // the list of its ComboBox is never replaced by its own choice
            Assert.Equal("2 se agregan; 1 usa la del dibujo.", page.ImportSummary);
            page.ConfirmImport();
            Assert.Equal(new[] { "Holgura estándar", "Alta", "Cliente" }, page.Rows.Select(r => r.Name));
            Assert.Equal("12", page.InspectorValueText); // 10 of the drawing + 2
            Assert.Equal("10", page.Rows[0].ValueText);  // the drawing's is not replaced
        }

        [Fact]
        public void RenamedTheDependentFollowsTheVariableOfTheLibrary()
        {
            var (page, files) = Page();
            files.OpenText = Client(holgura: 12.0);
            page.BeginImport();
            page.ConfirmImport();

            Assert.Equal(new[] { "Holgura estándar", "Holgura estándar 2", "Alta", "Cliente" }, page.Rows.Select(r => r.Name));
            page.Select(page.Rows.Single(r => r.Name == "Alta"));
            Assert.Equal("14", page.InspectorValueText);
            Assert.Equal("={Holgura estándar 2} + 2", page.InspectorDefinition); // a name that ends in a number goes between braces
            Assert.Equal("10", page.Rows[0].ValueText);
        }

        [Fact]
        public void AVariableOfTheDraftNotYetWrittenIsNeverReplaced()
        {
            var (page, files) = Page();
            page.NewVariable();
            page.InspectorName = "Alta";
            page.CommitInspectorName();
            page.InspectorDefinition = "50";
            page.CommitInspectorDefinition();
            files.OpenText = Client();

            page.BeginImport();

            Assert.Equal(LibraryImportStatus.Conflict, Item(page, "Alta").Status);
            page.ConfirmImport();
            Assert.Equal("50", page.Rows.Single(r => r.Name == "Alta").KeyForm);
            Assert.Contains(page.Rows, r => r.Name == "Alta 2");
        }

        [Fact]
        public void ThePreviewFollowsTheDraftWhileItIsOpen()
        {
            var (page, files) = Page();
            files.OpenText = Client();
            page.BeginImport();
            Assert.Equal(LibraryImportStatus.New, Item(page, "Alta").Status);

            // With the preview open the user writes a variable «Alta» in the draft: the preview says it at once, before «Agregar al borrador».
            page.NewVariable();
            page.InspectorName = "Alta";
            page.CommitInspectorName();

            Assert.True(page.IsImporting);
            Assert.Equal(LibraryImportStatus.Conflict, Item(page, "Alta").Status);
            Assert.Equal("Alta 2", Item(page, "Alta").FinalName);
        }

        [Fact]
        public void ADecisionComesBackWhenItsConflictComesBack()
        {
            // The draft has «Alta» = Holgura estándar + 2, as the library; the library's «Holgura estándar» is 12, the drawing's 10.
            var (page, files) = Page();
            page.NewVariable();
            page.InspectorName = "Alta";
            page.CommitInspectorName();
            page.InspectorDefinition = "=Holgura estándar + 2";
            page.CommitInspectorDefinition();
            files.OpenText = Client(holgura: 12.0);
            page.BeginImport();
            var holgura = Item(page, "Holgura estándar");
            var alta = Item(page, "Alta");
            Assert.Equal(LibraryImportStatus.Conflict, alta.Status); // it would use the renamed «Holgura estándar 2»

            alta.Choice = alta.Choices.Single(c => c.Choice == LibraryConflictChoice.UseExisting);
            holgura.Choice = holgura.Choices.Single(c => c.Choice == LibraryConflictChoice.UseExisting);
            Assert.Equal(LibraryImportStatus.Same, alta.Status); // now it is the draft's

            holgura.Choice = holgura.Choices.Single(c => c.Choice == LibraryConflictChoice.Rename);
            Assert.Equal(LibraryImportStatus.Conflict, alta.Status);
            Assert.Equal(LibraryConflictChoice.UseExisting, alta.Choice!.Choice); // what the user chose comes back
        }

        [Fact]
        public void APartialChoiceTakesWhatItsFormulaUsesAndSaysWhy()
        {
            var (page, files) = Page(ProjectVariablesReadResult.Absent());
            files.OpenText = Client();
            page.BeginImport();

            Item(page, "Holgura estándar").IsChosen = false;
            Item(page, "Cliente").IsChosen = false;

            Assert.True(Item(page, "Holgura estándar").IsDependency);
            Assert.Equal("Se agrega. La usa «Alta».", Item(page, "Holgura estándar").Text);
            Assert.Equal("No se importa.", Item(page, "Cliente").Text);
            Assert.Equal("2 se agregan.", page.ImportSummary);

            page.ConfirmImport();
            Assert.Equal(new[] { "Holgura estándar", "Alta" }, page.Rows.Select(r => r.Name));
        }

        [Fact]
        public void LeavingOutWhatAnImportedFormulaUsesStopsTheImport()
        {
            var (page, files) = Page();
            files.OpenText = Client(holgura: 12.0);
            page.BeginImport();
            var holgura = Item(page, "Holgura estándar");

            holgura.Choice = holgura.Choices.Single(c => c.Choice == LibraryConflictChoice.Skip);

            Assert.False(page.CanConfirmImport);
            Assert.Equal("«Alta» usa «Holgura estándar», que no se importa: agrégala con otro nombre o usa la del dibujo.", page.ImportErrors);
            page.ConfirmImport();
            Assert.Single(page.Rows);
            Assert.True(page.MessageIsError);
        }

        [Theory]
        [InlineData("{\"format\":\"rackcad-variables\",\"formatVersion\":\"9.0\",\"variables\":{}}",
            "No se importó nada de «Bodega.json»: La biblioteca es de una versión más nueva de RackCad (9.0): actualiza RackCad para importarla.")]
        [InlineData("no es json", "No se importó nada de «Bodega.json»: El archivo no es una biblioteca de variables de RackCad: no es un JSON válido.")]
        public void AFileThatIsNotALibraryIsRefusedWholeAndTheDraftDoesNotChange(string text, string message)
        {
            var (page, files) = Page();
            files.OpenText = text;

            page.BeginImport();

            Assert.False(page.IsImporting);
            Assert.Equal(message, page.Message);
            Assert.True(page.MessageIsError);
            Assert.Single(page.Rows);
            Assert.False(page.IsDirty);
        }

        [Fact]
        public void CancellingTheDialogOrThePreviewChangesNothing()
        {
            var (page, files) = Page();
            files.OpenPath = null;
            page.BeginImport();
            Assert.False(page.IsImporting);

            files.OpenPath = @"C:\cliente\Bodega.json";
            files.OpenText = Client();
            page.BeginImport();
            page.CancelLibrary();

            Assert.False(page.IsImporting);
            Assert.Empty(page.ImportEntries);
            Assert.Single(page.Rows);
            Assert.False(page.IsDirty);
        }

        [Fact]
        public void ANewReadClosesThePreview()
        {
            var (page, files) = Page();
            files.OpenText = Client();
            page.BeginImport();
            Assert.True(page.IsImporting);

            Assert.True(page.Load(ReadOf()));

            Assert.False(page.IsImporting);
            Assert.Empty(page.ImportEntries);
        }

        [Fact]
        public void ABlockedRegisterExportsAndImportsNothing()
        {
            var page = new VariablesPageViewModel(Session);
            Assert.True(page.Load(ReadOf(ProjectVariablesReadResult.Unreadable("dañado"))));
            page.LibraryFiles = new Files { OpenText = Client() };

            Assert.False(page.CanExport);
            Assert.False(page.CanImport);
            page.BeginImport();
            Assert.False(page.IsImporting);
        }

        // ------------------------------------------------------------------ the view

        private sealed class BindingErrors : TraceListener
        {
            public List<string> Messages { get; } = new();

            public override void Write(string? message)
            {
            }

            public override void WriteLine(string? message)
            {
                if (message != null) Messages.Add(message);
            }
        }

        private static void Lay(FrameworkElement view)
        {
            view.Measure(new Size(1200, 900));
            view.Arrange(new Rect(0, 0, 1200, 900));
            view.UpdateLayout();
        }

        private static IEnumerable<T> Descendants<T>(DependencyObject root) where T : DependencyObject
        {
            var count = System.Windows.Media.VisualTreeHelper.GetChildrenCount(root);
            for (var i = 0; i < count; i++)
            {
                var child = System.Windows.Media.VisualTreeHelper.GetChild(root, i);
                if (child is T match) yield return match;
                foreach (var nested in Descendants<T>(child)) yield return nested;
            }
        }

        private static void Click(Button button) => button.RaiseEvent(new RoutedEventArgs(System.Windows.Controls.Primitives.ButtonBase.ClickEvent));

        private static string Name(DependencyObject element) => System.Windows.Automation.AutomationProperties.GetName(element);

        [Fact]
        public void TheButtonsAndBothListsAreInThePageWithNamesAndNoBindingError()
        {
            StaTestRunner.Run(() =>
            {
                var errors = new BindingErrors();
                PresentationTraceSources.Refresh();
                var source = PresentationTraceSources.DataBindingSource;
                var level = source.Switch.Level;
                source.Listeners.Add(errors);
                source.Switch.Level = SourceLevels.Error;
                try
                {
                    var (page, files) = Page();
                    files.OpenText = Client(holgura: 12.0);
                    var view = new VariablesPageView(page);
                    Lay(view);
                    Assert.Equal(Visibility.Collapsed, view.ExportPanel.Visibility);
                    Assert.Equal(Visibility.Collapsed, view.ImportPanel.Visibility);
                    Assert.Equal("Exportar variables a un archivo", Name(view.ExportVariablesButton));
                    Assert.Equal("Importar variables de un archivo", Name(view.ImportVariablesButton));

                    Click(view.ExportVariablesButton);
                    Lay(view);
                    Assert.Equal(Visibility.Visible, view.ExportPanel.Visibility);
                    Assert.Equal("Exportar «Holgura estándar»", Name(Descendants<CheckBox>(view.ExportRows).Single()));
                    Click(view.ExportSaveButton);
                    Lay(view);
                    Assert.Single(files.Written);
                    Assert.Equal(Visibility.Collapsed, view.ExportPanel.Visibility);

                    Click(view.ImportVariablesButton);
                    Lay(view);
                    Assert.Equal(Visibility.Visible, view.ImportPanel.Visibility);
                    Assert.Equal(new[] { "Importar «Holgura estándar»", "Importar «Alta»", "Importar «Cliente»" },
                        Descendants<CheckBox>(view.ImportRows).Select(Name));
                    var box = Descendants<ComboBox>(view.ImportRows).Single(c => c.Visibility == Visibility.Visible);
                    Assert.Equal("Qué hacer con «Holgura estándar»", Name(box));
                    Assert.Equal("Agregar con otro nombre", ((LibraryChoiceOption)box.SelectedItem).Label);
                    box.SelectedIndex = 1; // «Usar la del dibujo»
                    Lay(view);
                    Assert.Equal("2 se agregan; 1 usa la del dibujo.", view.ImportSummaryText.Text);

                    Click(view.ImportConfirmButton);
                    Lay(view);
                    Assert.Equal(Visibility.Collapsed, view.ImportPanel.Visibility);
                    Assert.Equal(3, page.Rows.Count);
                    Assert.Empty(errors.Messages);
                }
                finally
                {
                    source.Listeners.Remove(errors);
                    source.Switch.Level = level;
                }
            });
        }
    }
}
