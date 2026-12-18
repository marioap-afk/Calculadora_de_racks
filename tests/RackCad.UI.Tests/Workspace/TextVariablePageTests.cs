#nullable enable
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using RackCad.Application.CustomProperties;
using RackCad.Application.Persistence;
using RackCad.Application.ProjectVariables;
using RackCad.Application.VentanaRackCad;
using RackCad.Application.Workspace;
using RackCad.UI.VentanaRackCad;
using Xunit;

namespace RackCad.UI.Tests
{
    /// <summary>
    /// I-74 Lote 19 (ADR-0065): the variables of text in the page «Variables», and the list «Variable» of the custom properties, of the project
    /// and of a rack. No test of this class opens a window.
    /// </summary>
    public class TextVariablePageTests
    {
        private const string Client = "8a1d4e77-2c93-4b60-8f15-6e0b93a7c221";
        private const string Place = "11111111-2222-3333-4444-555555555555";
        private const string Gone = "33333333-4444-5555-6666-777777777777";
        private const string P1 = "6f1c2a3b-0000-4000-8000-000000000001";
        private const string P2 = "6f1c2a3b-0000-4000-8000-000000000002";

        // ------------------------------------------------------------------ the pieces

        private static string Text(string id, string name, string text)
            => "{\"VariableId\":\"" + id + "\",\"Name\":\"" + name + "\",\"Type\":\"Text\",\"Definition\":{\"Kind\":\"choice\",\"Text\":\"" + text + "\"}}";

        private static ProjectVariablesReadResult Register(string client = "Acme", bool withPlace = true)
            => new ProjectVariablesStore().Deserialize("{\"SchemaVersion\":\"1.0\",\"Variables\":[" + Text(Client, "CLIENTE", client)
                                                       + (withPlace ? "," + Text(Place, "UBICACION", "Nave 3") : string.Empty) + "]}");

        private static PropertyTexts Texts(string client = "Acme", bool withPlace = true) => ProjectVariableTexts.Of(Register(client, withPlace));

        private static string Collection(params (string Id, string Name, string Value, string? Variable)[] entries)
            => "{\"SchemaVersion\":\"1.1\",\"Entries\":[" + string.Join(",", entries.Select(e => "{\"Id\":\"" + e.Id + "\",\"Name\":\"" + e.Name + "\",\"Value\":\"" + e.Value
                + "\"" + (e.Variable == null ? string.Empty : ",\"VariableId\":\"" + e.Variable + "\"") + "}")) + "]}";

        private static ProjectVariableScanEntry Rack(string properties)
            => ProjectVariableScanProjection.Project("D1", new RackEmbedStore().Deserialize(
                "{\"SchemaVersion\":\"1.0\",\"Kind\":\"cama\",\"View\":\"lateral\",\"Section\":-1,\"Id\":\"a1a1a1a1-1111-4111-8111-aaaaaaaaaaaa\",\"Name\":\"Cama 1\",\"Design\":\"{}\",\"CustomProperties\":"
                + properties + "}"), 1);

        private static VariablesPageViewModel Page(string? project = null, string? rack = null)
        {
            var page = new VariablesPageViewModel(new SessionId(7));
            Assert.True(page.Load(new VariablesDoorRead(1, true, Register(), rack == null ? Array.Empty<ProjectVariableScanEntry>() : new[] { Rack(rack) },
                new CustomPropertiesStore().Read(project == null ? CustomPropertiesPayload.Absent() : CustomPropertiesPayload.Present(project)), null)));
            return page;
        }

        private static RackPropertiesRead Read(PropertyTexts texts, params (string Id, string Name, string Value, string? Variable)[] entries)
            => new(true, false, null, entries.Select(e => new CustomPropertyDraftEntry(e.Id, e.Name, e.Value) { VariableId = e.Variable }).ToList(),
                Array.Empty<RackPropertiesViewSummary>(), 3, "fp-1") { Texts = texts };

        private static RackPropertiesTabViewModel Tab(RackPropertiesRead read)
        {
            var tab = new RackPropertiesTabViewModel();
            tab.Load(read);
            return tab;
        }

        private static void Define(VariablesPageViewModel page, string text)
        {
            page.InspectorDefinition = text;
            page.CommitInspectorDefinition();
        }

        // ------------------------------------------------------------------ the page «Variables»

        [Fact]
        public void ANewTextIsWrittenAsItIsAndNeverAsAFormula()
        {
            var page = Page();
            page.NewTextVariable();
            page.InspectorName = "OBRA";
            page.CommitInspectorName();
            Assert.Equal("Texto", page.InspectorTypeText);
            Assert.Equal("Texto", page.InspectorDefinitionLabel);
            Assert.True(page.InspectorIsWritten); // it is written in the box
            Assert.Equal(string.Empty, page.InspectorUnit);
            Assert.Equal("Escribe el texto de la variable.", page.InspectorDefinitionError);

            Define(page, "=CLIENTE y socios");
            Assert.Equal(string.Empty, page.InspectorDefinitionError);
            Assert.Equal("=CLIENTE y socios", page.InspectorValueText);
            Assert.Equal("=CLIENTE y socios", page.Selected.DefinitionShown);
            Assert.Equal(new[] { "Nueva: «OBRA» = «=CLIENTE y socios»." }, page.Changes);
            Assert.True(page.CanUpdate, page.UpdateBlockedText);

            // The name of the other changes: a text does not follow it.
            page.Select(page.Rows.Single(row => row.Name == "CLIENTE"));
            page.InspectorName = "EMPRESA";
            page.CommitInspectorName();
            Assert.Equal("=CLIENTE y socios", page.Rows.Single(row => row.Name == "OBRA").DefinitionShown);
            Assert.Equal("Valor o fórmula", new VariablesPageViewModel(new SessionId(7)).InspectorDefinitionLabel);
        }

        [Fact]
        public void ThePageSaysWhoFollowsATextAndWhatChanges()
        {
            var page = Page(Collection((P1, "Cliente", "Acme", Client)), Collection((P1, "Empresa", "Acme", Client)));
            page.Select(page.Rows.Single(row => row.Name == "CLIENTE"));

            Assert.Equal("Cama 1 · propiedad «Empresa»", Assert.Single(page.Consumers).Text);
            Assert.Equal("En «Propiedades del proyecto»: «Cliente».", page.ProjectUseText);
            Assert.False(page.CanDelete);
            Assert.True(page.CanUnlink);
            Assert.Equal("La siguen propiedades de Cama 1 y el proyecto, así que «Eliminar» no se ofrece. «Desvincular todos y eliminar…» las desvincula conservando su texto.", page.DeleteWhy);

            Define(page, "Beta");
            Assert.Equal(new[] { "«CLIENTE»: «Acme» → «Beta». No redibuja ningún rack; cambian las propiedades de Cama 1 y el proyecto." }, page.Changes);
            Assert.Equal("No se redibuja ningún rack.", page.RedrawText);
            Assert.Equal("Beta (antes Acme)", page.Selected.ValueText);
            Assert.Equal("Beta", page.Properties[0].Value); // the property of the project says the text of the draft
            Assert.Null(page.BuildWrite(2).ProjectProperties); // and the door writes it, without a change of its own

            Define(page, "Acme");
            Assert.False(page.IsDirty);
            page.AskUnlink();
            Assert.Equal("Las propiedades que la siguen dejan de seguirla y conservan su texto de ahora, «Acme»: Cama 1 («Empresa»), el proyecto («Cliente»). "
                         + "Después se elimina la variable. Va al borrador: el dibujo no cambia hasta «Actualizar».", page.UnlinkText);
            page.ConfirmUnlink();
            Assert.True(page.CanUpdate, page.UpdateBlockedText);
            Assert.Equal(new[] { "Desvincular todos y eliminar «CLIENTE»: Cama 1 y el proyecto dejan de seguirla y conservan «Acme»." }, page.Changes);
        }

        [Fact]
        public void AVariableThatOnlyTheProjectFollowsIsUnlinkedToo()
        {
            var page = Page(Collection((P1, "Cliente", "Acme", Client)));
            page.Select(page.Rows.Single(row => row.Name == "CLIENTE"));
            Assert.Equal("Ningún rack la usa todavía en sus propiedades.", page.NoConsumersText);
            Assert.True(page.ShowUnlink);
            Assert.False(page.CanDelete);

            page.Properties[0].VariableChoice = string.Empty; // the property lets it go in the draft
            Assert.True(page.CanDelete, page.DeleteWhy);
            page.Delete();
            Assert.True(page.CanUpdate, page.UpdateBlockedText);
        }

        [Fact]
        public void APropertyOfTheProjectFollowsAVariableFromItsList()
        {
            var page = Page(Collection((P1, "Lugar", "a mano", null)));
            Assert.Equal(new[] { "(ninguna)", "CLIENTE", "UBICACION" }, page.PropertyVariables.Select(option => option.Label));
            Assert.True(page.ShowsPropertyVariables);
            var row = page.Properties[0];
            Assert.Equal(string.Empty, row.VariableChoice);

            row.VariableChoice = Place;
            Assert.True(row.IsLinked);
            Assert.Equal("Nave 3", row.Value);
            Assert.Equal("Modificada", row.Tag);
            var written = Assert.Single(page.BuildWrite(2).ProjectProperties);
            Assert.Equal(Place, written.VariableId);

            row.VariableChoice = null!; // a list that is being read again: never a choice
            Assert.True(row.IsLinked);
            row.VariableChoice = string.Empty;
            Assert.False(row.IsLinked);
            Assert.Equal("Nave 3", row.Value); // it keeps the text

            page.Discard();
            Assert.Equal("a mano", page.Properties[0].Value);
            Assert.False(page.Properties[0].IsLinked);
        }

        [Fact]
        public void ADrawingWithoutTextVariablesShowsNoList()
        {
            var tab = Tab(Read(PropertyTexts.Known(Array.Empty<TextVariable>()), (P1, "Cliente", "x", null)));

            Assert.False(tab.ShowsPropertyVariables);
            Assert.Empty(tab.PropertyVariables);
        }

        // ------------------------------------------------------------------ the tab «Propiedades» of a rack

        [Fact]
        public void APropertyOfARackFollowsAVariableAndGoesWithTheDraftOfItsEditor()
        {
            var tab = Tab(Read(Texts(), (P1, "Cliente", "a mano", null)));
            var changes = 0;
            tab.Changed += () => changes++;

            tab.Properties[0].VariableChoice = Client;
            Assert.Equal(1, changes);
            Assert.True(tab.IsDirty);
            Assert.Equal("Acme", tab.Properties[0].Value);
            Assert.Equal(Client, Assert.Single(tab.BuildWrite().Entries).VariableId);

            tab.AddProperty();
            tab.Properties[1].Name = "Lugar";
            tab.Properties[1].VariableChoice = Place;
            Assert.Equal(new[] { Client, Place }, tab.CopiedRows().Select(row => row.VariableId)); // «Duplicar» copies the links
            Assert.All(tab.CopiedRows(), row => Assert.Null(row.Id));

            tab.Reset();
            Assert.False(tab.IsDirty);
            Assert.Equal("a mano", tab.Properties[0].Value);
        }

        [Fact]
        public void TheTabTakesTheTextsOfNowWithoutBecomingModified()
        {
            var tab = Tab(Read(Texts(), (P1, "Cliente", "Acme", Client), (P2, "Nota", "a", null)));
            Assert.False(tab.IsDirty);
            var options = tab.PropertyVariables;
            tab.TakeTexts(Texts());
            Assert.Same(options, tab.PropertyVariables); // the same list while the variables are the same

            tab.TakeTexts(Texts("Beta", withPlace: false));
            Assert.Equal("Beta", tab.Properties[0].Value);
            Assert.False(tab.IsDirty);
            Assert.Equal(new[] { "(ninguna)", "CLIENTE" }, tab.PropertyVariables.Select(option => option.Label));

            tab.Properties[1].Value = "b";
            tab.CommitProperties();
            tab.Reset(); // «Descartar» goes back to the drawing of now, not to the texts of then
            Assert.Equal("Beta", tab.Properties[0].Value);
            Assert.False(tab.IsDirty);

            tab.TakeTexts(PropertyTexts.Unknown); // a register that was not read changes nothing
            Assert.Equal("Beta", tab.Properties[0].Value);
        }

        [Fact]
        public void APropertyWithAnotherTextThanItsVariableSaysItAndActualizarWritesIt()
        {
            // A rack brought from another drawing, or written by an older version.
            var tab = Tab(Read(Texts("Beta"), (P1, "Cliente", "Acme", Client)));

            Assert.True(tab.IsDirty);
            Assert.Equal("Beta", tab.Properties[0].Value);
            Assert.EndsWith(RackPropertiesTabViewModel.BehindNote, tab.PropertiesNote);
            Assert.NotNull(tab.BuildWrite());
        }

        /// <summary>
        /// Revisión independiente del Lote 19, hallazgo 3: a property of the project behind its variable is nobody's draft. The page reads the
        /// drawing again and has nothing to discard; «Actualizar» still writes it.
        /// </summary>
        [Fact]
        public void APropertyOfTheProjectBehindItsVariableIsNotADraft()
        {
            var page = Page(Collection((P1, "Cliente", "Viejo", Client), (P2, "Nota", "a", null)));
            Assert.Equal("Acme", page.Properties[0].Value);
            Assert.True(page.IsDirty);
            Assert.False(page.HasDraft);
            Assert.True(page.CanUpdate, page.UpdateBlockedText);
            Assert.True(page.CanRead);
            Assert.False(page.CanDiscard);
            Assert.NotNull(page.BuildWrite(1).ProjectProperties);

            // The drawing changed: the page reads it.
            Assert.True(page.Load(new VariablesDoorRead(2, true, Register("Beta"), Array.Empty<ProjectVariableScanEntry>(),
                new CustomPropertiesStore().Read(CustomPropertiesPayload.Present(Collection((P1, "Cliente", "Viejo", Client), (P2, "Nota", "b", null)))), null)));
            Assert.Equal(new[] { "Beta", "b" }, page.Properties.Select(row => row.Value));

            // What the user writes is a draft: it is discarded, and a read does not take it.
            page.Properties[1].Value = "c";
            page.CommitProperties();
            Assert.True(page.HasDraft);
            Assert.False(page.CanRead);
            Assert.True(page.CanDiscard);
            page.Discard();
            Assert.False(page.HasDraft);
            Assert.Equal(new[] { "Beta", "b" }, page.Properties.Select(row => row.Value));
        }

        [Fact]
        public void APropertyWhoseVariableIsNotThereKeepsItsTextAndSaysIt()
        {
            var tab = Tab(Read(Texts(), (P1, "Cliente", "Acme Norte", Gone)));

            Assert.False(tab.IsDirty);
            Assert.Equal("Acme Norte", tab.Properties[0].Value);
            Assert.Equal(PropertyVariableList.MissingNote, tab.Properties[0].VariableNote);
            Assert.Equal(PropertyVariableList.MissingLabel, tab.PropertyVariables.Last().Label);
            Assert.Equal(Gone, tab.Properties[0].VariableChoice);

            // Without the variables read it is not said that it is missing.
            var blind = Tab(Read(PropertyTexts.Unknown, (P1, "Cliente", "Acme", Client)));
            Assert.Equal(string.Empty, blind.Properties[0].VariableNote);
            Assert.Equal(PropertyVariableList.NotReadLabel, blind.PropertyVariables.Last().Label);
        }

        // ------------------------------------------------------------------ the table (WPF, STA, laid out without a window)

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
            view.Measure(new Size(900, 700));
            view.Arrange(new Rect(0, 0, 900, 700));
            view.UpdateLayout();
        }

        private static IEnumerable<T> Descendants<T>(DependencyObject root) where T : DependencyObject
        {
            for (var i = 0; i < System.Windows.Media.VisualTreeHelper.GetChildrenCount(root); i++)
            {
                var child = System.Windows.Media.VisualTreeHelper.GetChild(root, i);
                if (child is T match) yield return match;
                foreach (var nested in Descendants<T>(child)) yield return nested;
            }
        }

        [Fact]
        public void TheListOfTheTableFollowsTheRowAndSurvivesANewRead()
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
                    var tab = Tab(Read(Texts(), (P1, "Cliente", "Acme", Client), (P2, "Nota", "a", null)));
                    var view = new CustomPropertiesTableView { DataContext = tab };
                    Lay(view);
                    var lists = Descendants<ComboBox>(view).ToList();
                    Assert.Equal(new[] { "Variable de la propiedad 1", "Variable de la propiedad 2" }, lists.Select(AutomationProperties.GetName));
                    Assert.Equal("CLIENTE", ((PropertyVariableOption)lists[0].SelectedItem).Label);
                    Assert.Equal("(ninguna)", ((PropertyVariableOption)lists[1].SelectedItem).Label);
                    var values = Descendants<TextBox>(view).Where(box => AutomationProperties.GetName(box).StartsWith("Valor", StringComparison.Ordinal)).ToList();
                    Assert.Equal(new[] { true, false }, values.Select(box => box.IsReadOnly));

                    // The user chooses in the list of the second property.
                    lists[1].SelectedItem = tab.PropertyVariables.Single(option => option.Label == "UBICACION");
                    Assert.Equal("Nave 3", values[1].Text);
                    Assert.True(values[1].IsReadOnly);
                    Assert.True(tab.IsDirty);

                    // The variables are read again with another text and another name: the lists are replaced and each one keeps its variable.
                    tab.TakeTexts(ProjectVariableTexts.Of(new ProjectVariablesStore().Deserialize("{\"SchemaVersion\":\"1.0\",\"Variables\":["
                        + Text(Client, "EMPRESA", "Beta") + "," + Text(Place, "UBICACION", "Nave 4") + "]}")));
                    Lay(view);
                    Assert.Equal(new[] { "EMPRESA", "UBICACION" }, lists.Select(list => ((PropertyVariableOption)list.SelectedItem).Label));
                    Assert.Equal(new[] { "Beta", "Nave 4" }, values.Select(box => box.Text));
                    Assert.Equal(new[] { Client, Place }, tab.Properties.Select(row => row.VariableId));

                    lists[0].SelectedIndex = 0;
                    Assert.False(values[0].IsReadOnly);
                    Assert.Equal("Beta", values[0].Text);

                    // Without a variable in the drawing nor a property that follows one, the list is not shown.
                    var plain = new CustomPropertiesTableView { DataContext = Tab(Read(PropertyTexts.Known(Array.Empty<TextVariable>()), (P1, "Zona", "A", null))) };
                    Lay(plain);
                    Assert.DoesNotContain(Descendants<ComboBox>(plain), list => list.IsVisible);
                    Assert.Empty(errors.Messages);
                }
                finally
                {
                    source.Listeners.Remove(errors);
                    source.Switch.Level = level;
                }
            });
        }

        [Fact]
        public void ThePageOffersTheNewTextAndItsLabelWithNoBindingError()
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
                    var page = Page(Collection((P1, "Cliente", "Acme", Client)));
                    var view = new VariablesPageView(page);
                    Lay(view);
                    view.NewTextVariableButton.RaiseEvent(new RoutedEventArgs(System.Windows.Controls.Primitives.ButtonBase.ClickEvent));
                    Lay(view);
                    Assert.Equal(VariableType.Text, page.Selected.Type);
                    Assert.Equal("Texto", view.DefinitionLabel.Text);
                    Assert.Equal("Texto de la variable", AutomationProperties.GetName(view.DefinitionBox));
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
