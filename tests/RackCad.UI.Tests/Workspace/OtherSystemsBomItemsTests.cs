#nullable enable
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using RackCad.Application.BomItems;
using RackCad.Application.Persistence;
using RackCad.Application.ProjectVariables;
using RackCad.Application.Systems.Selective;
using RackCad.Application.Systems.Shared;
using RackCad.Application.VentanaRackCad;
using RackCad.Domain.Systems.Shared;
using RackCad.UI.VentanaRackCad;
using Xunit;

namespace RackCad.UI.Tests
{
    /// <summary>
    /// I-77-L02 (ADR-0063): the tab «Partidas del BOM» in the Dinámico, the Push Back and the Cantilever of the window, with what the one of the
    /// Selectivo does: its items are part of the draft, a wrong one stops its write, and they go with the rack to the drawing, to a copy, to the
    /// library and to the BOM of the draft. Generic sample racks, no data of a client.
    /// </summary>
    public sealed class OtherSystemsBomItemsTests : IDisposable
    {
        private const string Dinamico = "Dinámico";
        private const string PushBack = "Push Back";
        private const string Cantilever = "Cantilever";

        private static readonly IReadOnlyList<BomPiece> Pieces = BomPieces.Of(UiSupport.LoadCatalogSafe());

        private static readonly BomPiece Spacer = Pieces.First(piece => piece.Category == SelectiveBomBuilder.Separador);

        private static readonly RackViewAddress Planta = RackViewAddress.Whole(DimensionViewKind.Planta);

        private readonly string _folder = Path.Combine(Path.GetTempPath(), "RackCadI77L02_" + Guid.NewGuid().ToString("N"));

        public OtherSystemsBomItemsTests() => Directory.CreateDirectory(_folder);

        public void Dispose()
        {
            try { Directory.Delete(_folder, true); }
            catch (IOException) { }
            catch (UnauthorizedAccessException) { }
        }

        public static TheoryData<string> Systems => new() { Dinamico, PushBack, Cantilever };

        // ------------------------------------------------------------------ the three systems, with the same gestures

        /// <summary>What the tests do with a system: each line is the one gesture the three have with another name.</summary>
        private sealed class Rig
        {
            private readonly string _system;

            public Rig(string system, string? library = null)
            {
                _system = system;
                Window = new DraftRig(library: library);
            }

            public DraftRig Window { get; }

            public string RackId => _system == Dinamico ? "DIN-1" : _system == PushBack ? "PB-1" : "CAN-1";

            /// <summary>X is a length and N a number, in the three registers.</summary>
            public ProjectVariablesReadResult Register(double n = 3.0)
                => _system == Dinamico ? DynamicLinkFieldsTests.Register(n: n) : _system == PushBack ? PushBackLinkFieldsTests.Register(n: n) : CantileverLinkFieldsTests.Register(n: n);

            public static RackProject Project(string system)
                => system == Dinamico ? RackProject.ForDynamic(DynamicLinkFieldsTests.Draft().Design)
                    : system == PushBack ? RackProject.ForPushBack(PushBackLinkFieldsTests.Draft().Design)
                    : RackProject.ForCantilever(CantileverLinkFieldsTests.Draft().Design);

            public dynamic? Active => _system == Dinamico ? Window.Window.NewDynamicEditor : _system == PushBack ? Window.Window.NewPushBackEditor : Window.Window.NewCantileverEditor;

            /// <summary>A design of the library as a new rack: every system resolves, as the Cantilever of the defaults does not.</summary>
            public dynamic New(IReadOnlyList<BomItemDocument>? items = null, ProjectVariablesReadResult? register = null)
            {
                var opening = Window.Window.OpenAsNewDraft(RackCadDraftSeed.FromProject(Project(_system).WithBomItems(items), "de la biblioteca"));
                Assert.True(opening.IsWaiting, opening.Reason);
                Window.Door.AnswerTheRead(register ?? Register());
                Assert.True((object?)Active != null, Window.Window.ActionMessage);
                return Active!;
            }

            public dynamic Open(IReadOnlyList<BomItemDocument>? items = null)
            {
                var json = new RackProjectStore().Serialize(Project(_system).WithBomItems(items));
                Window.Window.OpenRack(RackId);
                if (_system == Dinamico)
                {
                    Window.Window.EditDynamicHere();
                    Window.Door.AnswerTheDynamicOpening(json, Register());
                }
                else if (_system == PushBack)
                {
                    Window.Window.EditPushBackHere();
                    Window.Door.AnswerThePushBackOpening(json, Register());
                }
                else
                {
                    Window.Window.EditCantileverHere();
                    Window.Door.AnswerTheCantileverOpening(json, Register());
                }

                object? editor = _system == Dinamico ? Window.Window.ActiveDynamicEditor : _system == PushBack ? Window.Window.ActivePushBackEditor : Window.Window.ActiveCantileverEditor;
                Assert.True(editor != null, Window.Window.ActionMessage);
                return editor!;
            }

            public IReadOnlyList<RackBomItemsWrite?> Writes
                => _system == Dinamico ? Window.Door.DynamicWrites.Select(write => write.BomItems).ToList()
                    : _system == PushBack ? Window.Door.PushBackWrites.Select(write => write.BomItems).ToList()
                    : Window.Door.CantileverWrites.Select(write => write.BomItems).ToList();

            public void Answer(bool written)
            {
                if (_system == Dinamico) Window.Door.AnswerTheDynamicWrite(written, "Respuesta.");
                else if (_system == PushBack) Window.Door.AnswerThePushBackWrite(written, "Respuesta.");
                else Window.Door.AnswerTheCantileverWrite(written, "Respuesta.");
            }

            /// <summary>The measure that says 2 in the Dinámico and the Push Back of the tests, and the columns of the line.</summary>
            public (string Formula, string Quantity) Measure => _system == Cantilever ? ("=Rack.Columnas", "3") : ("=Rack.Frentes", "2");
        }

        private static BomItemRowItem Add(dynamic editor, string formula, string? piece = null)
        {
            RackBomItemsTabViewModel tab = editor.ItemsTab;
            tab.AddItem();
            var row = tab.Items.Last();
            row.PieceId = piece ?? Spacer.Id;
            row.Formula = formula;
            tab.CommitItems();
            return row;
        }

        private static (string, string)[] Rows(dynamic editor) => ((RackBomItemsTabViewModel)editor.ItemsTab).Items.Select(row => (row.Formula, row.Quantity)).ToArray();

        private static void Insert(dynamic editor)
        {
            switch ((object)editor)
            {
                case DynamicEditorViewModel dynamic: dynamic.InsertWith(Planta); break;
                case PushBackEditorViewModel pushBack: pushBack.InsertWith(Planta); break;
                case CantileverEditorViewModel cantilever: cantilever.InsertWith(Planta); break;
            }
        }

        private static (bool Dirty, bool CanUpdate) State(dynamic editor) => ((bool)editor.IsDirty, (bool)editor.CanUpdate);

        // ------------------------------------------------------------------ the draft

        [Theory]
        [MemberData(nameof(Systems))]
        public void TheItemsArePartOfTheDraftOfTheEditor(string system)
        {
            var rig = new Rig(system);
            var editor = rig.Open();
            Assert.False((bool)editor.IsDirty);
            Assert.Null((object?)editor.ItemsWrite());

            var row = Add(editor, rig.Measure.Formula);
            Assert.Equal(rig.Measure.Quantity, row.Quantity);
            Assert.Equal((true, true), State(editor));
            RackBomItemsWrite write = editor.ItemsWrite();
            Assert.Equal((0, 1), (write.Opened.Count, write.Items.Count));

            editor.Discard();
            Assert.Equal((false, 0), ((bool)editor.IsDirty, ((RackBomItemsTabViewModel)editor.ItemsTab).Items.Count));
        }

        [Theory]
        [MemberData(nameof(Systems))]
        public void AWrongItemStopsTheWriteAndEveryViewAndSaysWhere(string system)
        {
            const string why = "Partidas del BOM: hay 1 partida que corregir.";
            var rig = new Rig(system);
            var editor = rig.Open();
            Add(editor, "=NADA");
            Assert.Equal((true, false), State(editor));
            Assert.Equal((why, why), ((string)editor.UpdateBlockedText, (string)editor.InsertViewBlockedText));
            editor.RequestWrite();
            Assert.Empty(rig.Writes);

            var fresh = new Rig(system);
            var draft = fresh.New();
            Add(draft, "=NADA");
            Assert.Equal(why, (string)draft.InsertViewBlockedText);
            Insert(draft);
            Assert.Empty(fresh.Writes);
        }

        /// <summary>The tab is the fifth one, and its quantities are the ones of the draft when it is looked at.</summary>
        [Theory]
        [MemberData(nameof(Systems))]
        public void TheMeasuresFollowTheDraft(string system)
        {
            var rig = new Rig(system);
            var editor = rig.Open();
            var row = Add(editor, rig.Measure.Formula);
            editor.SelectedTab = 0;
            switch ((object)editor)
            {
                case DynamicEditorViewModel dynamic: SelectiveWindowFixtures.Write(dynamic.Essentials.Single(field => field.Key == "fronts"), "5"); break;
                case PushBackEditorViewModel pushBack: SelectiveWindowFixtures.Write(pushBack.Essentials.Single(field => field.Key == "fronts"), "5"); break;
                case CantileverEditorViewModel cantilever: SelectiveWindowFixtures.Write(CantileverLinkFieldsTests.Plain(cantilever, "StationCount"), "5"); break;
            }

            editor.SelectedTab = 4;
            Assert.Equal("5", row.Quantity);
        }

        // ------------------------------------------------------------------ the drawing

        /// <summary>A new rack goes to the drawing with its items, and the same editor goes on changing them.</summary>
        [Theory]
        [MemberData(nameof(Systems))]
        public void ANewRackIsInsertedWithItsItemsAndGoesOn(string system)
        {
            var rig = new Rig(system);
            var editor = rig.New();
            Add(editor, "=N * 2");
            Insert(editor);
            var first = Assert.Single(rig.Writes)!;
            Assert.Null(first.Opened);
            Assert.Single(first.Items);
            rig.Answer(written: true);
            Assert.Equal((false, false), ((bool)editor.IsNewRack, (bool)editor.IsDirty));
            Assert.Equal(new[] { ("=N * 2", "6") }, Rows(editor));

            Add(editor, "=1");
            editor.RequestWrite();
            Assert.Equal((1, 2), (rig.Writes.Last()!.Opened.Count, rig.Writes.Last()!.Items.Count));
            rig.Answer(written: false);
            Assert.True((bool)editor.IsDirty); // refused: it is still not written
            editor.RequestWrite();
            rig.Answer(written: true);
            Assert.False((bool)editor.IsDirty);
            editor.Discard();
            Assert.Equal(2, Rows(editor).Length); // what was written last is what «Descartar» goes back to
        }

        [Theory]
        [MemberData(nameof(Systems))]
        public void ARackOfTheDrawingOpensWithItsItemsAndAWriteOfAnotherThingLeavesThem(string system)
        {
            var made = new Rig(system).Open();
            Add(made, "=N + 1");
            RackBomItemsWrite items = made.ItemsWrite();

            var rig = new Rig(system);
            var editor = rig.Open(items.Items);
            Assert.Equal(new[] { ("=N + 1", "4") }, Rows(editor));
            Assert.False((bool)editor.IsDirty);
            Assert.Null((object?)editor.ItemsWrite());

            RackBomItemsTabViewModel tab = editor.ItemsTab;
            tab.RemoveItem(tab.Items[0]);
            Assert.True((bool)editor.IsDirty);
            editor.RequestWrite();
            Assert.Equal((1, 0), (rig.Writes.Last()!.Opened.Count, rig.Writes.Last()!.Items.Count));
        }

        /// <summary>
        /// «Escribir encima»: a «U» took the items away from the drawing, and what was changed later is another thing. The draft replaces the drawing,
        /// as the question says, so its items go too; without the mark they would stay out and the editor would show them as written.
        /// </summary>
        [Theory]
        [MemberData(nameof(Systems))]
        public void OverADrawingThatChangedTheItemsAreWrittenToo(string system)
        {
            var rig = new Rig(system);
            var editor = rig.Open();
            Add(editor, "=N");
            editor.RequestWrite();
            rig.Answer(written: true);
            RackEditorDrawingChange change = editor.DrawingChange;
            change.MarkChanged(() => { });
            editor.Name = "Otro";
            editor.RequestWrite();
            Assert.True(change.IsConfirmingUpdate);
            Assert.Single(rig.Writes);

            change.ConfirmUpdate();
            var write = rig.Writes.Last()!;
            Assert.Equal((2, true, 1), (rig.Writes.Count, write.Over, write.Items.Count));
            var undone = Rig.Project(system);
            Assert.Null(RackDoorRules.ItemsRefusal(undone, write, rig.Register(), UiSupport.LoadCatalogSafe()));
            Assert.True(BomItemDocument.Same(write.Items, undone.BomItems));
            rig.Answer(written: true);
            Assert.Equal((false, false), ((bool)editor.IsDirty, change.IsChanged));

            editor.Name = "Otro más";
            editor.RequestWrite();
            Assert.Null(rig.Writes.Last()); // the mark is gone: what is as it was written is not written again
        }

        // ------------------------------------------------------------------ a copy, the variables and the library

        [Theory]
        [MemberData(nameof(Systems))]
        public void ACopyTakesTheItemsOfItsOriginalAndTheVariablesOfNowCount(string system)
        {
            var rig = new Rig(system);
            var original = rig.New();
            Add(original, "=N");
            Add(original, "=NADA"); // also one to be corrected, as it was typed
            rig.Window.Window.DuplicateDraft(rig.Window.Window.Drafts.Last());
            rig.Window.Door.AnswerTheRead(rig.Register(n: 7.0));

            Assert.NotSame((object)original, (object)rig.Active!);
            Assert.Equal(new[] { ("=N", "7"), ("=NADA", "—") }, Rows(rig.Active));
            Assert.Equal(new[] { ("=N", "7"), ("=NADA", "—") }, Rows(original)); // it is not in the drawing: it takes them too
        }

        /// <summary>«Volver a abrir» of a draft that was born without the variables: its formulas are typed then.</summary>
        [Theory]
        [MemberData(nameof(Systems))]
        public void ADesignOpenedWithoutTheVariablesOpensAgain(string system)
        {
            var rig = new Rig(system);
            var editor = rig.New(new[] { new BomItemDocument { Id = "1", PieceId = Spacer.Id, Formula = "=N * 2" } }, ProjectVariablesReadResult.Unreadable("dañado"));
            Assert.False(((RackBomItemsTabViewModel)editor.ItemsTab).CanAddItem);
            rig.Window.Window.ReopenDraft(rig.Window.Window.Drafts.Last());
            rig.Window.Door.AnswerTheRead(rig.Register(n: 5.0));
            Assert.Equal(new[] { ("=N * 2", "10") }, Rows(rig.Active));
            Assert.Equal(string.Empty, (string)rig.Active!.InsertViewBlockedText);
        }

        [Theory]
        [MemberData(nameof(Systems))]
        public void TheLibraryKeepsTheFormulasAndAnotherDrawingTypesThem(string system)
        {
            var rig = new Rig(system, _folder);
            var editor = rig.New();
            editor.Name = "Diseño I77";
            var wrong = Add(editor, "=NADA");
            editor.SaveToLibrary();
            rig.Window.Window.Library.Save();
            Assert.Empty(Directory.GetFiles(_folder));
            Assert.Contains("partidas del BOM que corregir", rig.Window.Window.ActionMessage + (string)editor.Message);

            wrong.Formula = "=N * 2";
            ((RackBomItemsTabViewModel)editor.ItemsTab).CommitItems();
            editor.SaveToLibrary();
            rig.Window.Window.Library.Save();
            var file = Assert.Single(Directory.GetFiles(_folder));
            var saved = Assert.Single(new RackProjectStore().Load(file).BomItems);
            Assert.Equal(("=N * 2", false), (saved.Formula, saved.Quantity.HasValue));

            rig.Window.Window.Library.OpenSelected();
            rig.Window.Door.AnswerTheRead(rig.Register(n: 10.0));
            Assert.NotSame((object)editor, (object)rig.Active!);
            Assert.Equal(new[] { ("=N * 2", "20") }, Rows(rig.Active));
            RackBomItemsWrite written = rig.Active!.ItemsWrite();
            Assert.Single(written.Items); // a new rack writes them all

            rig.Window.Window.Library.OpenSelected();
            rig.Window.Door.AnswerTheRead(ProjectVariablesReadResult.Absent());
            Assert.Contains("del BOM necesita revisión", (string)rig.Active!.Message);
            Assert.True(((RackBomItemsTabViewModel)rig.Active!.ItemsTab).HasProblems);
        }

        // ------------------------------------------------------------------ the BOM of the draft

        [Theory]
        [MemberData(nameof(Systems))]
        public void TheBomOfTheDraftCountsTheItems(string system)
        {
            var rig = new Rig(system);
            var editor = rig.Open();
            var host = (IRackBomPageHost)rig.Window.Window;
            Assert.Null(host.DraftBomOf(DraftRig.Session, rig.RackId)); // clean: its BOM is the one of the drawing
            var row = Add(editor, "=N * 2");
            var bom = host.DraftBomOf(DraftRig.Session, rig.RackId);
            Assert.Equal(6, Assert.Single(bom!.Components, component => component.Calculated > 0).Quantity);
            Assert.True(bom.Components.Count > 1); // and what the rack draws
            Assert.Null(host.DraftBomProblem(DraftRig.Session, rig.RackId));

            row.Formula = "=N - 100";
            ((RackBomItemsTabViewModel)editor.ItemsTab).CommitItems();
            Assert.Null(host.DraftBomOf(DraftRig.Session, rig.RackId));
            Assert.Contains("la partida «" + Spacer.Label + "»: su fórmula da un número negativo", host.DraftBomProblem(DraftRig.Session, rig.RackId));
        }

        // ------------------------------------------------------------------ the view

        [Theory]
        [MemberData(nameof(Systems))]
        public void TheEditorHasTheTabBeforePropiedades(string system) => StaTestRunner.Run(() =>
        {
            var editor = new Rig(system).Open();
            Add(editor, "=N");
            editor.SelectedTab = 4;
            FrameworkElement view = (object)editor switch
            {
                DynamicEditorViewModel dynamic => new DynamicEditorView(dynamic),
                PushBackEditorViewModel pushBack => new PushBackEditorView(pushBack),
                _ => new CantileverEditorView((CantileverEditorViewModel)(object)editor),
            };
            view.Measure(new Size(1400, 1000));
            view.Arrange(new Rect(0, 0, 1400, 1000));
            view.UpdateLayout();
            TabControl tabs = ((dynamic)view).Tabs;
            Assert.Equal(new[] { "Partidas del BOM", "Propiedades" }, tabs.Items.OfType<TabItem>().Skip(4).Select(tab => tab.Header?.ToString()));
            Assert.Equal(4, tabs.SelectedIndex);
            Assert.False(((RackBomItemsTabViewModel)editor.ItemsTab).HasProblems); // its list did not lose the piece
        });
    }
}
