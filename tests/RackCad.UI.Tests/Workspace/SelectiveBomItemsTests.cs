#nullable enable
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using RackCad.Application.BomItems;
using RackCad.Application.Persistence;
using RackCad.Application.ProjectVariables;
using RackCad.Application.Systems.Selective;
using RackCad.Application.Systems.Shared;
using RackCad.Application.VentanaRackCad;
using RackCad.UI.VentanaRackCad;
using Xunit;
using static RackCad.UI.Tests.SelectiveWindowFixtures;

namespace RackCad.UI.Tests
{
    /// <summary>
    /// I-77 (ID23, ADR-0063): the tab «Partidas del BOM» of the Selectivo of the window. Its items are part of the draft of the editor: they
    /// make it «Modificado», a wrong one stops its write, and they go with the rack to the drawing, to a copy and to the library.
    /// </summary>
    public sealed class SelectiveBomItemsTests : IDisposable
    {
        private static readonly RackViewAddress[] Front = { RackViewAddress.Fondo(0) };

        private static readonly IReadOnlyList<BomPiece> Pieces = BomPieces.Of(UiSupport.LoadCatalogSafe());

        private static readonly BomPiece Spacer = Pieces.First(piece => piece.Category == SelectiveBomBuilder.Separador);

        private readonly string _folder = Path.Combine(Path.GetTempPath(), "RackCadI77_" + Guid.NewGuid().ToString("N"));

        public SelectiveBomItemsTests() => Directory.CreateDirectory(_folder);

        public void Dispose()
        {
            try
            {
                Directory.Delete(_folder, true);
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
            {
            }
        }

        private static SelectiveEditorViewModel Editor(params BomItemDocument[] items)
        {
            var editor = SelectiveEditor();
            editor.LoadItems(items, Holguras());
            return editor;
        }

        private static BomItemRowItem Add(SelectiveEditorViewModel editor, string formula, string? piece = null, string length = "")
        {
            var tab = editor.ItemsTab;
            tab.AddItem();
            var row = tab.Items.Last();
            row.PieceId = piece ?? Spacer.Id;
            row.Formula = formula;
            row.Length = length;
            tab.CommitItems();
            return row;
        }

        // ------------------------------------------------------------------ the draft

        [Fact]
        public void TheItemsArePartOfTheDraftOfTheEditor()
        {
            var editor = Editor();
            var tab = editor.ItemsTab;
            Assert.Equal((false, true, "Partidas del BOM", "0 de 50"), (editor.IsDirty, tab.HasNoItems, tab.TabHeader, tab.ItemsCount));
            Assert.Null(editor.ItemsWrite());

            var row = Add(editor, "=Rack.Frentes * 2", length: "48");
            Assert.Equal("4", row.Quantity);
            Assert.True(editor.IsDirty);
            Assert.True(editor.CanUpdate, editor.UpdateBlockedText);
            var write = editor.ItemsWrite()!;
            Assert.Empty(write.Opened);
            var item = Assert.Single(write.Items);
            Assert.Equal((Spacer.Id, (double?)48.0, true), (item.PieceId, item.Length, item.Quantity.HasValue));
            Assert.True(BomItemDocument.Same(write.Items, editor.Draft.BomItems));

            editor.Discard();
            Assert.Equal((false, true), (editor.IsDirty, tab.HasNoItems));
            Assert.Null(editor.Draft.BomItems);
        }

        [Fact]
        public void RemovingAnItemOfTheDrawingIsAChangeToo()
        {
            var made = Editor();
            Add(made, "=3");
            var editor = Editor(made.ItemsWrite()!.Items.ToArray());
            Assert.Equal((false, "=3"), (editor.IsDirty, editor.ItemsTab.Items[0].Formula));

            editor.ItemsTab.RemoveItem(editor.ItemsTab.Items[0]);
            Assert.True(editor.IsDirty);
            Assert.Equal((1, 0), (editor.ItemsWrite()!.Opened.Count, editor.ItemsWrite()!.Items.Count));
        }

        /// <summary>I-77-L02 — «Escribir encima» escribe también las partidas: el dibujo puede no tener ya las que se abrieron.</summary>
        [Fact]
        public void OverADrawingThatChangedTheItemsAreWrittenToo()
        {
            var made = Editor();
            Add(made, "=3");
            var editor = Editor(made.ItemsWrite()!.Items.ToArray());
            Assert.Null(editor.ItemsWrite());
            editor.DrawingChange.MarkChanged(() => { });
            Assert.Equal((true, 1), (editor.ItemsWrite()!.Over, editor.ItemsWrite()!.Items.Count));
            editor.DrawingChange.Clear();
            Assert.Null(editor.ItemsWrite());
        }

        [Fact]
        public void AWrongItemStopsTheWriteAndSaysWhere()
        {
            var editor = Editor();
            var row = Add(editor, "=NADA * 2", piece: "");
            Assert.Equal("Elige la pieza.", row.PieceError);
            Assert.NotEqual(string.Empty, row.FormulaError);
            Assert.Equal("—", row.Quantity);
            Assert.Equal((true, false, "Partidas del BOM (con problemas)"), (editor.IsDirty, editor.CanUpdate, editor.ItemsTab.TabHeader));
            Assert.Equal("Partidas del BOM: hay 1 partida que corregir.", editor.UpdateBlockedText);

            row.PieceId = Spacer.Id; // choosing counts at once, without leaving the box
            Assert.Equal(string.Empty, row.PieceError);
            row.Formula = "=2";
            editor.ItemsTab.CommitItems();
            Assert.True(editor.CanUpdate, editor.UpdateBlockedText);
            Assert.Equal("2", row.Quantity);
        }

        /// <summary>A right formula that gives no count with the rack as it is says so and does not stop the write: the BOM will say it too.</summary>
        [Fact]
        public void AnItemWithoutACountIsSaidAndStopsNothing()
        {
            var editor = Editor();
            var row = Add(editor, "=Rack.Frentes - 9");
            Assert.Equal(("—", "Su fórmula da un número negativo (-7)."), (row.Quantity, row.Notice));
            Assert.True(editor.CanUpdate, editor.UpdateBlockedText);
        }

        [Fact]
        public void WithoutTheVariablesTheItemsAreOnlyShown()
        {
            var editor = SelectiveEditor();
            editor.ItemsTab.AddItem();
            Assert.Empty(editor.ItemsTab.Items);
            editor.SelectedTab = SelectiveEditorViewModel.ItemsTabIndex;
            Assert.Equal((false, RackBomItemsTabViewModel.NotReadText), (editor.ItemsTab.CanAddItem, editor.ItemsTab.ReadOnlyText));
            editor.LoadItems(null, ProjectVariablesReadResult.Unreadable("dañado"));
            Assert.False(editor.ItemsTab.CanAddItem);
            Assert.NotEqual(string.Empty, editor.ItemsTab.ReadOnlyText);
            Assert.False(editor.IsDirty);
            Assert.True(editor.CanUpdate || !editor.IsDirty); // an unread register stops nothing else of the rack
        }

        /// <summary>The measures and the counts are the ones of the draft when the tab is looked at.</summary>
        [Fact]
        public void TheMeasuresFollowTheDraft()
        {
            var editor = Editor();
            var row = Add(editor, "=Rack.Fondos");
            Assert.Equal("1", row.Quantity);
            editor.SelectedTab = 0;
            Assert.Null(editor.Draft.SetFondoCount(2).Error);
            Assert.True(editor.Draft.Recompose(), editor.Draft.LastError);
            editor.SelectedTab = SelectiveEditorViewModel.ItemsTabIndex;
            Assert.Equal("2", row.Quantity);
            Assert.Equal("2", editor.ItemsTab.Measures.Single(measure => measure.Written == "Rack.Fondos").Value);
            Assert.Equal(5, SelectiveEditorViewModel.PropertiesTabIndex);
        }

        [Fact]
        public void TheVariablesReadAgainKeepWhatIsTyped()
        {
            var editor = Editor();
            Add(editor, "=A * 2");
            Add(editor, "=A", length: "largo");
            editor.ItemsTab.TakeVariables(Holguras(a: 5.0, nameA: "MODULO"));
            Assert.Equal(("=MODULO * 2", "10"), (editor.ItemsTab.Items[0].Formula, editor.ItemsTab.Items[0].Quantity));
            Assert.Equal(("largo", true), (editor.ItemsTab.Items[1].Length, editor.ItemsTab.HasProblems)); // never an empty length by itself

            editor.ItemsTab.Items[0].Length = "48"; // still being written: the box has not been left
            editor.ItemsTab.TakeVariables(Holguras(a: 6.0));
            Assert.Equal(("=A * 2", "48"), (editor.ItemsTab.Items[0].Formula, editor.ItemsTab.Items[0].Length));
        }

        /// <summary>A variable of another name is the same formula: nothing to write.</summary>
        [Fact]
        public void ARenamedVariableDoesNotModifyTheRack()
        {
            var made = Editor();
            Add(made, "=A * 2");
            var editor = Editor(made.ItemsWrite()!.Items.ToArray());
            editor.ItemsTab.TakeVariables(Holguras(nameA: "MODULO"));
            Assert.Equal((false, "=MODULO * 2"), (editor.IsDirty, editor.ItemsTab.Items[0].Formula));
        }

        [Fact]
        public void APieceThatLeftTheCatalogueIsStillShown()
        {
            var made = Editor();
            Add(made, "=2");
            var item = made.ItemsWrite()!.Items[0];
            item.PieceId = "PIEZA_VIEJA";
            var editor = Editor(item);
            Assert.Contains(editor.ItemsTab.Pieces, piece => piece.Id == "PIEZA_VIEJA");
            Assert.Equal("La pieza «PIEZA_VIEJA» no está en el catálogo.", editor.ItemsTab.Items[0].Notice);
            Assert.False(editor.ItemsTab.HasProblems); // nobody changed it: it does not stop the rest of the rack
        }

        [Fact]
        public void FiftyItemsAreTheMost()
        {
            var editor = Editor();
            for (var i = 0; i < 51; i++) editor.ItemsTab.AddItem();
            Assert.Equal((50, false, "50 de 50"), (editor.ItemsTab.Items.Count, editor.ItemsTab.CanAddItem, editor.ItemsTab.ItemsCount));
        }

        [Fact]
        public void TheViewShowsTheItemsAndTheMeasures() => StaTestRunner.Run(() =>
        {
            var editor = Editor();
            Add(editor, "=Rack.Frentes");
            editor.SelectedTab = SelectiveEditorViewModel.ItemsTabIndex;
            var view = new RackBomItemsTabView { DataContext = editor.ItemsTab };
            view.Measure(new Size(700, 1200));
            view.Arrange(new Rect(0, 0, 700, 1200));
            view.UpdateLayout();
            Assert.Equal(Spacer.Id, Assert.Single(Of<ComboBox>(view)).SelectedValue);
            Assert.Contains(Of<TextBox>(view), box => box.Text == "=Rack.Frentes");
            Assert.Contains(Of<TextBlock>(view), text => text.Text == "Rack.PosicionesTarima");
            Assert.False(editor.ItemsTab.HasProblems); // the list of the view did not lose the piece

            editor.ItemsTab.TakeVariables(Holguras(a: 9.0));
            view.UpdateLayout();
            Assert.Equal(Spacer.Id, editor.ItemsTab.Items[0].PieceId);
            Assert.Equal(Spacer.Id, Assert.Single(Of<ComboBox>(view)).SelectedValue);
        });

        // ------------------------------------------------------------------ the custom piece (I-77-L03, ADR-0069)

        /// <summary>
        /// The list of pieces starts with the custom one: chosen, its description is asked for and the box takes the focus; written, the item
        /// has the description and no piece; opened again, it says the same and changes nothing.
        /// </summary>
        [Fact]
        public void ACustomPieceIsWrittenWithItsDescription()
        {
            var editor = Editor();
            var tab = editor.ItemsTab;
            Assert.Same(BomPieces.CustomOption, tab.Pieces[0]);
            Assert.Equal("Personalizada · escribe la descripción…", tab.Pieces[0].Shown);
            tab.AddItem();
            var row = tab.Items.Last();
            Assert.False(row.IsCustom);
            row.PieceId = BomPieces.CustomId;
            Assert.Equal((true, true, false), (row.IsCustom, row.TakeFocusAsked(), row.TakeFocusAsked()));
            Assert.Equal("Escribe la descripción de la pieza.", row.PieceError);

            row.Description = "  Tope  especial ";
            row.Formula = "=Rack.Frentes";
            tab.CommitItems();
            Assert.Equal((string.Empty, "2"), (row.PieceError, row.Quantity));
            Assert.True(editor.CanUpdate, editor.UpdateBlockedText);
            var item = Assert.Single(editor.ItemsWrite()!.Items);
            Assert.Equal(((string?)null, "Tope especial", true), (item.PieceId, item.Description, item.IsCustom));

            var opened = Editor(item);
            var again = Assert.Single(opened.ItemsTab.Items);
            Assert.Equal((BomPieces.CustomId, "Tope especial", false), (again.PieceId, again.Description, opened.IsDirty));
            Assert.False(again.TakeFocusAsked()); // opening it asks for nothing

            // Another piece makes it one of the catalogue; the description stays in its box, and coming back keeps it.
            again.PieceId = Spacer.Id;
            var catalogued = Assert.Single(opened.ItemsWrite()!.Items);
            Assert.Equal((Spacer.Id, (string?)null), (catalogued.PieceId, catalogued.Description));
            again.PieceId = BomPieces.CustomId;
            Assert.False(again.TakeFocusAsked()); // it has its description already
            Assert.False(opened.IsDirty);
        }

        /// <summary>A copy of the draft takes a custom piece that is still without its description as it is.</summary>
        [Fact]
        public void ACopyKeepsACustomPieceWithoutItsDescription()
        {
            var rig = new DraftRig();
            var editor = rig.New();
            editor.ItemsTab.AddItem();
            editor.ItemsTab.Items[0].PieceId = BomPieces.CustomId;
            editor.ItemsTab.Items[0].Formula = "=2";
            editor.ItemsTab.CommitItems();
            var copy = rig.Duplicate(rig.Window.Drafts.Last(), Holguras());
            var row = Assert.Single(copy.ItemsTab.Items);
            Assert.Equal((BomPieces.CustomId, string.Empty, "Escribe la descripción de la pieza."), (row.PieceId, row.Description, row.PieceError));
            Assert.True(copy.ItemsTab.HasProblems);
        }

        /// <summary>The box of the description is shown only under a custom piece.</summary>
        [Fact]
        public void TheViewShowsTheDescriptionOnlyUnderACustomPiece() => StaTestRunner.Run(() =>
        {
            var editor = Editor();
            Add(editor, "=1");
            Add(editor, "=Rack.Frentes", BomPieces.CustomId);
            editor.ItemsTab.Items[1].Description = "Tope especial";
            editor.ItemsTab.CommitItems();
            var view = new RackBomItemsTabView { DataContext = editor.ItemsTab };
            view.Measure(new Size(700, 1200));
            view.Arrange(new Rect(0, 0, 700, 1200));
            view.UpdateLayout();
            Assert.Equal(new object[] { Spacer.Id, BomPieces.CustomId }, Of<ComboBox>(view).Select(list => list.SelectedValue));
            Visibility Shown(int number)
                => ((FrameworkElement)Of<TextBox>(view).Single(box => System.Windows.Automation.AutomationProperties.GetName(box) == "Descripción de la partida " + number).Parent).Visibility;
            Assert.Equal((Visibility.Collapsed, Visibility.Visible), (Shown(1), Shown(2)));
            Assert.Contains(Of<TextBox>(view), box => box.Text == "Tope especial");
            Assert.False(editor.ItemsTab.HasProblems);

            editor.ItemsTab.Items[0].PieceId = BomPieces.CustomId;
            view.UpdateLayout();
            Assert.Equal(Visibility.Visible, Shown(1));
        });

        private static IEnumerable<T> Of<T>(DependencyObject root) where T : DependencyObject
        {
            for (var i = 0; i < VisualTreeHelper.GetChildrenCount(root); i++)
            {
                var child = VisualTreeHelper.GetChild(root, i);
                if (child is T found) yield return found;
                foreach (var deeper in Of<T>(child)) yield return deeper;
            }
        }

        // ------------------------------------------------------------------ the window

        /// <summary>A new rack goes to the drawing with its items, and the same editor goes on changing them.</summary>
        [Fact]
        public void ANewRackIsInsertedWithItsItemsAndGoesOn()
        {
            var rig = new DraftRig();
            var editor = rig.New();
            Add(editor, "=Rack.Frentes * A");
            editor.InsertWith(Front);
            var drawn = RackCadLinkedInsertionTests.Place(rig);

            Assert.True(drawn != null, editor.Message);
            Assert.Equal((false, false), (editor.IsNewRack, editor.IsDirty));
            Assert.Equal("=Rack.Frentes * A", Assert.Single(editor.ItemsTab.Items).Formula);
            Assert.Single(Store.Deserialize(drawn!)!.BomItems);

            Add(editor, "=1");
            editor.RequestWrite();
            var updated = RackCadLinkedInsertionTests.Apply(rig, drawn!);
            Assert.Equal(2, Store.Deserialize(updated)!.BomItems.Count);
            Assert.False(editor.IsDirty);
            Assert.Null(editor.ItemsWrite());
        }

        [Fact]
        public void ADraftWithAWrongItemIsNotInserted()
        {
            var rig = new DraftRig();
            var editor = rig.New();
            Add(editor, "=NADA");
            Assert.Equal("Partidas del BOM: hay 1 partida que corregir.", editor.InsertViewBlockedText);
            editor.InsertWith(Front);
            Assert.Empty(rig.Door.Writes);
        }

        [Fact]
        public void ACopyTakesTheItemsOfItsOriginal()
        {
            var rig = new DraftRig();
            var editor = rig.New();
            Add(editor, "=A");
            Add(editor, "=NADA"); // also one to be corrected, as it was typed
            var copy = rig.Duplicate(rig.Window.Drafts.Last(), Holguras(a: 7.0));
            Assert.NotSame(editor, copy);
            Assert.Equal(new[] { ("=A", "7"), ("=NADA", "—") }, copy.ItemsTab.Items.Select(row => (row.Formula, row.Quantity)));
            Assert.True(copy.ItemsTab.HasProblems);
            Assert.Equal(2, editor.ItemsTab.Items.Count);
        }

        /// <summary>The independent review of I-77 (M3): a copy has the items as they were typed, also a length that is not a number.</summary>
        [Fact]
        public void ACopyKeepsAWrongLengthAsItWasTyped()
        {
            var rig = new DraftRig();
            Add(rig.New(), "=A", length: "1,200");
            var copy = rig.Duplicate(rig.Window.Drafts.Last(), Holguras(a: 7.0));
            var row = Assert.Single(copy.ItemsTab.Items);
            Assert.Equal(("1,200", "=A", "Escribe la longitud sin coma de millares, en pulgadas."), (row.Length, row.Formula, row.LengthError));
        }

        /// <summary>M4 of the review: «Descartar» of a copy, or of a draft that was opened again, goes back to what its original opened with.</summary>
        [Fact]
        public void DiscardGoesBackToTheItemsTheRackOpenedWith()
        {
            var rig = new DraftRig();
            var document = SelectivePalletDesignDocument.From(Structure(), null, "Plantilla");
            document.BomItems = new List<BomItemDocument> { new() { Id = "1", PieceId = Spacer.Id, Formula = "=A * 2" } };
            var editor = rig.Template(document);
            Add(editor, "=1");

            var copy = rig.Duplicate(rig.Window.Drafts.Last());
            Assert.Equal((2, true), (copy.ItemsTab.Items.Count, copy.ItemsTab.IsDirty));
            copy.Discard();
            Assert.Equal(("=A * 2", "6"), (Assert.Single(copy.ItemsTab.Items).Formula, copy.ItemsTab.Items[0].Quantity));
            Assert.False(copy.ItemsTab.IsDirty);

            rig.Reopen(rig.Window.Drafts.First(), Holguras(a: 5.0));
            var opened = rig.Window.Drafts.Count;
            rig.Window.OpenDraft(rig.Window.Drafts.First());
            var again = rig.Active();
            Assert.Equal(new[] { ("=A * 2", "10"), ("=1", "1") }, again.ItemsTab.Items.Select(row => (row.Formula, row.Quantity)));
            again.Discard();
            Assert.Equal("10", Assert.Single(again.ItemsTab.Items).Quantity);
            Assert.Equal(opened, rig.Window.Drafts.Count);
        }

        /// <summary>M1 and m1 of the review: an item of the library that the drawing cannot count is said and stops the insertion, not the total later.</summary>
        [Fact]
        public void ADesignWithAPieceThatIsNotInTheCatalogueIsNotInserted()
        {
            var rig = new DraftRig();
            var document = SelectivePalletDesignDocument.From(Structure(), null, "Plantilla");
            document.BomItems = new List<BomItemDocument> { new() { Id = "1", PieceId = "PIEZA_VIEJA", Formula = "=2" }, new() { Id = "2", Formula = "=2" } };
            var editor = rig.Template(document);
            Assert.Contains("Las partidas «PIEZA_VIEJA», «sin pieza» del BOM necesitan revisión: corrígelas en «Partidas del BOM»", editor.Message);
            Assert.StartsWith("La pieza «PIEZA_VIEJA» no está en el catálogo", editor.ItemsTab.Items[0].PieceError);
            Assert.Equal("Elige la pieza.", editor.ItemsTab.Items[1].PieceError);
            Assert.Equal("Partidas del BOM: hay 2 partidas que corregir.", editor.InsertViewBlockedText);
            editor.InsertWith(Front);
            Assert.Empty(rig.Door.Writes);
        }

        /// <summary>M5 of the review: with the variables unread nothing can be corrected, so «Volver a abrir» is not stopped by the items.</summary>
        [Fact]
        public void ADesignOpenedWithoutTheVariablesOpensAgain()
        {
            var rig = new DraftRig();
            var document = SelectivePalletDesignDocument.From(Structure(), null, "Plantilla");
            document.BomItems = new List<BomItemDocument> { new() { Id = "1", PieceId = Spacer.Id, Length = 48.0, Formula = "=A * 2" } };
            var editor = rig.Template(document, ProjectVariablesReadResult.Unreadable("dañado"));
            Assert.False(editor.ItemsTab.CanAddItem);
            rig.Reopen(rig.Window.Drafts.Last(), Holguras(a: 5.0));
            var row = Assert.Single(rig.Active().ItemsTab.Items);
            Assert.Equal(("=A * 2", "10", "48"), (row.Formula, row.Quantity, row.Length));
            Assert.Equal(string.Empty, rig.Active().InsertViewBlockedText);
        }

        /// <summary>m1 of the review: the variable that is gone leaves the formula of a new rack as it was written, to be corrected.</summary>
        [Fact]
        public void AVariableThatIsGoneLeavesTheFormulaWritten()
        {
            var rig = new DraftRig();
            Add(rig.New(), "=A * 2");
            rig.Reopen(rig.Window.Drafts.Last(), Variables(Length(VarB, "B", 4.0)));
            var tab = rig.Active().ItemsTab;
            Assert.Equal(("=A * 2", true), (Assert.Single(tab.Items).Formula, tab.HasProblems));
        }

        [Fact]
        public void TheLibraryKeepsTheFormulasAndAnotherDrawingTypesThem()
        {
            var rig = new DraftRig(library: _folder);
            var editor = rig.New();
            editor.Name = "Nave I77";
            Add(editor, "=A * 2", length: "48");
            editor.SaveToLibrary();
            rig.Window.Library.Save();
            var file = Path.Combine(_folder, "Nave I77" + RackProjectStore.FileExtension);
            Assert.True(File.Exists(file), rig.Window.ActionMessage);
            var saved = Assert.Single(new RackProjectStore().Load(file).SelectiveRack.BomItems);
            Assert.Equal(("=A * 2", false), (saved.Formula, saved.Quantity.HasValue));

            rig.Window.Library.OpenSelected();
            rig.Door.AnswerTheRead(Holguras(a: 10.0));
            var opened = rig.Active();
            Assert.Equal(("=A * 2", "20", "48"), (opened.ItemsTab.Items[0].Formula, opened.ItemsTab.Items[0].Quantity, opened.ItemsTab.Items[0].Length));
            Assert.False(opened.ItemsTab.IsDirty);
            Assert.Single(opened.ItemsWrite()!.Items); // a new rack writes them all

            rig.Window.Library.OpenSelected();
            rig.Door.AnswerTheRead(Holguras(nameA: "Otra"));
            var without = rig.Active();
            Assert.Contains("del BOM necesita revisión", without.Message);
            Assert.Equal(("=A * 2", true), (without.ItemsTab.Items[0].Formula, without.ItemsTab.HasProblems));
        }

        [Theory]
        [InlineData("", null, "")]
        [InlineData("=NADA", null, "")]
        [InlineData("=2", "", "")]
        [InlineData("=2", null, "largo")]
        public void AWrongItemIsNotSavedInTheLibrary(string formula, string? piece, string length)
        {
            var rig = new DraftRig(library: _folder);
            var editor = rig.New();
            editor.Name = "Nave mal";
            Add(editor, formula, piece, length);
            editor.SaveToLibrary();
            rig.Window.Library.Save();
            Assert.Empty(Directory.GetFiles(_folder));
            Assert.Contains("partidas del BOM que corregir", rig.Window.ActionMessage + editor.Message);
        }

        /// <summary>The BOM of the draft has its items; one without a count leaves no BOM and says which.</summary>
        [Fact]
        public void TheBomOfTheDraftCountsTheItems()
        {
            var rig = new DraftRig();
            var editor = rig.Edit(Store.Serialize(SelectivePalletDesignDocument.From(Structure(), RackId, "Selectivo A")), Holguras(), SelectiveLinkedContext.Of(UiSupport.LoadCatalogSafe()));
            var host = (IRackBomPageHost)rig.Window;
            Assert.Null(host.DraftBomOf(DraftRig.Session, editor.RackId)); // clean: its BOM is the one of the drawing
            var row = Add(editor, "=A * 2");
            var bom = host.DraftBomOf(DraftRig.Session, editor.RackId);
            Assert.Equal(6, Assert.Single(bom!.Components, component => component.Calculated > 0).Quantity);
            Assert.Null(host.DraftBomProblem(DraftRig.Session, editor.RackId));

            row.Formula = "=A - 100";
            editor.ItemsTab.CommitItems();
            Assert.Null(host.DraftBomOf(DraftRig.Session, editor.RackId));
            Assert.Contains("la partida «" + Spacer.Label + "»: su fórmula da un número negativo", host.DraftBomProblem(DraftRig.Session, editor.RackId));
        }
    }
}
