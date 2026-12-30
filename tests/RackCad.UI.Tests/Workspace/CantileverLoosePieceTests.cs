#nullable enable
using System;
using System.Collections.Generic;
using System.Linq;
using RackCad.Application.Catalogs;
using RackCad.Application.Persistence;
using RackCad.Application.StructuralSections;
using RackCad.Application.Systems.Cantilever;
using RackCad.Application.VentanaRackCad;
using RackCad.Application.Workspace;
using RackCad.Domain.Systems.Cantilever;
using RackCad.UI.Editor;
using RackCad.UI.VentanaRackCad;
using RackCad.UI.Workspace;
using Xunit;

namespace RackCad.UI.Tests
{
    /// <summary>
    /// I-95 (G4): «Insertar pieza suelta…» of the Cantilever editor of the window: the four components with the views of the classic configurators,
    /// through a numbered door, and nothing of the line changes.
    /// </summary>
    public class CantileverLoosePieceTests
    {
        private static readonly StructuralSectionCatalog Catalogue = new CsvStructuralSectionCatalogProvider(CatalogDirectory.Resolve()).Load();

        private static CantileverDraftEditor Line()
        {
            var draft = new CantileverDraftEditor(Catalogue);
            Assert.Null(draft.Write(CantileverLineField.StationCount, "3"));
            Assert.Null(draft.Write(CantileverLineField.Spacing, "96"));
            Assert.Null(draft.Write(CantileverLineField.LevelCount, "3"));
            Assert.Null(draft.Write(CantileverLineField.ClearHeight, "24"));
            Assert.Null(draft.Write(CantileverLineField.ColumnSection, "AISC-W-W10X33"));
            Assert.Null(draft.Write(CantileverLineField.BaseSection, "AISC-W-W12X26"));
            Assert.Null(draft.Write(CantileverLineField.BaseLength, "48"));
            Assert.Null(draft.WriteArm(null, CantileverArmField.Section, "AISC-HSS-RECT-HSS4X4X_250"));
            Assert.Null(draft.WriteArm(null, CantileverArmField.CutLength, "36"));
            Assert.True(draft.IsResolved);
            return draft;
        }

        private static string Json(CantileverDraftEditor draft) => new RackProjectStore().Serialize(RackProject.ForCantilever(draft.Design));

        [Theory]
        [InlineData(CantileverDraftEditor.ComponentColumn, CantileverViewKind.Frontal, 3)]
        [InlineData(CantileverDraftEditor.ComponentSeparator, CantileverViewKind.Frontal, 2)]
        [InlineData(CantileverDraftEditor.ComponentBrace, CantileverViewKind.Frontal, 1)]
        public void EachComponentHasTheViewsOfItsClassicConfigurator(string component, CantileverViewKind first, int views)
        {
            var draft = Line();
            var before = Json(draft);
            var piece = CantileverLoosePieces.Build(draft, component, 120);
            Assert.Null(piece.Error);
            Assert.Equal(views, piece.Views.Count);
            Assert.Equal(first, piece.Views[0].View);
            Assert.All(piece.Views, view => Assert.False(view.IsEmpty));
            Assert.False(string.IsNullOrWhiteSpace(piece.Designation));
            Assert.Equal(before, Json(draft));
        }

        [Fact]
        public void AnArmIsDrawnFirstInItsLateralAndTheOneOfACellIsItsOwn()
        {
            var draft = Line();
            var arm = CantileverLoosePieces.Build(draft, CantileverDraftEditor.ComponentArm, 96);
            Assert.Null(arm.Error);
            Assert.Equal(CantileverViewKind.Lateral, arm.Views[0].View);
            Assert.Equal(arm.Views.Count, arm.Views.Select(v => v.Signature()).Distinct().Count());

            var cell = draft.Matrix.Cells[0];
            Assert.Null(draft.WriteArm(new[] { cell }, CantileverArmField.CutLength, "60"));
            // The signature has no measures: the drawing is compared by its box.
            var ofTheCell = CantileverLoosePieces.Build(draft, CantileverDraftEditor.ComponentArm, 96, cell).Views[0];
            Assert.True(ofTheCell.Bounds.Width > arm.Views[0].Bounds.Width + 20.0, ofTheCell.Bounds.Width + " / " + arm.Views[0].Bounds.Width);
            Assert.Equal(arm.Views[0].Bounds.Width, CantileverLoosePieces.Build(draft, CantileverDraftEditor.ComponentArm, 96).Views[0].Bounds.Width, 6);
        }

        [Fact]
        public void TheColumnHasTheHeightAskedAndALineWithNothingChosenSaysWhy()
        {
            var draft = Line();
            var low = CantileverLoosePieces.Build(draft, CantileverDraftEditor.ComponentColumn, 100).Views[0].Bounds.Height;
            var high = CantileverLoosePieces.Build(draft, CantileverDraftEditor.ComponentColumn, 140).Views[0].Bounds.Height;
            Assert.Equal(40.0, high - low, 6);

            var empty = new CantileverDraftEditor(Catalogue);
            foreach (var component in new[] { CantileverDraftEditor.ComponentColumn, CantileverDraftEditor.ComponentArm, CantileverDraftEditor.ComponentSeparator, CantileverDraftEditor.ComponentBrace })
            {
                var piece = CantileverLoosePieces.Build(empty, component, 96);
                Assert.False(string.IsNullOrWhiteSpace(piece.Error));
                Assert.Empty(piece.Views);
            }
        }

        // ------------------------------------------------------------------ the window

        private sealed class PieceDoor : IRackCadCantileverDoorPort, IRackCadCantileverPieceDoorPort
        {
            public List<CantileverPieceInsertRequest> Pieces { get; } = new();

            public List<long> Abandoned { get; } = new();

            public event Action<RackDesignRead>? DesignRead { add { } remove { } }

            public event Action<RackDesignWritten>? DesignWritten { add { } remove { } }

            public event Action<CantileverDesignRead>? CantileverRead { add { } remove { } }

            public event Action<long>? RequestStarted;

            public event Action<CantileverPieceInserted>? CantileverPieceInserted;

            public RackCadClassicResult RequestDesign(RackDoorRequest request) => RackCadClassicResult.Started();

            public RackCadClassicResult RequestDynamicUpdate(RackDoorWrite write) => RackCadClassicResult.Started();

            public RackCadClassicResult RequestCantileverDesign(RackDoorRequest request) => RackCadClassicResult.Started();

            public RackCadClassicResult RequestCantileverUpdate(CantileverDoorWrite write) => RackCadClassicResult.Started();

            public RackCadClassicResult RequestCantileverPiece(CantileverPieceInsertRequest request)
            {
                Pieces.Add(request);
                return RackCadClassicResult.Started();
            }

            public void Abandon(long requestId) => Abandoned.Add(requestId);

            public void Start(long id) => RequestStarted?.Invoke(id);

            public void Answer(CantileverPieceInsertRequest request, string? failure) => CantileverPieceInserted?.Invoke(CantileverPieceDoorRules.Answer(request, failure));
        }

        private static (RackCadWindowViewModel Window, PieceDoor Door, CantileverEditorViewModel Editor) Open()
        {
            var door = new PieceDoor();
            var host = new WorkspacePortDouble { Snapshot = WorkspacePanelFixtures.Ready(session: 7) };
            var panel = new WorkspacePanelViewModel(host, _ => { }, new WorkspaceNavigationPortDouble(), new WorkspaceBrowserSummaryPortDouble(), new WorkspacePilotEditPortDouble());
            var window = new RackCadWindowViewModel(panel, null, null, door, UiSupport.LoadCatalogSafe);
            window.Refresh();
            window.StartNewCantilever();
            var editor = window.NewCantileverEditor;
            Assert.True(editor != null, window.ActionMessage);
            Assert.True(editor!.TakeDesignAsEdit(Line().Design));
            return (window, door, editor);
        }

        [Fact]
        public void ThePieceGoesThroughTheDoorAndTheDraftStaysAsItWas()
        {
            var (window, door, editor) = Open();
            var before = Json(editor.Draft);
            Assert.True(editor.CanInsertPiece, editor.PieceBlockedText);

            var height = Assert.IsType<DynamicFieldItem>(Assert.Single(editor.LoosePieceItems));
            height.Text = "150";
            height.Commit();
            Assert.Equal(string.Empty, height.Error);
            editor.InsertPiece();

            var request = Assert.Single(door.Pieces);
            Assert.Equal(CantileverComponentKind.ColumnBase, request.Piece.Component);
            Assert.Equal(CantileverLoosePieces.Build(editor.Draft, CantileverDraftEditor.ComponentColumn, 150).Views[0].Signature(), request.Piece.Views[0].Signature());
            Assert.False(editor.CanInsertPiece); // one request at a time
            Assert.False(editor.IsWriting);

            door.Start(request.RequestId);
            door.Answer(request, null);
            Assert.True(editor.CanInsertPiece, editor.PieceBlockedText);
            Assert.False(editor.MessageIsError);
            Assert.Contains("pieza suelta", editor.Message, StringComparison.Ordinal);
            Assert.Equal(before, Json(editor.Draft));

            foreach (var component in new[] { CantileverDraftEditor.ComponentArm, CantileverDraftEditor.ComponentSeparator, CantileverDraftEditor.ComponentBrace })
            {
                editor.SelectComponent(component);
                Assert.Empty(editor.LoosePieceItems);
                editor.InsertPiece();
                door.Answer(door.Pieces.Last(), "se canceló el punto de inserción.");
                Assert.True(editor.MessageIsError);
                Assert.Contains("El dibujo no cambió", editor.Message, StringComparison.Ordinal);
            }

            Assert.Equal(new[] { CantileverComponentKind.ColumnBase, CantileverComponentKind.Arm, CantileverComponentKind.Separator, CantileverComponentKind.Brace },
                door.Pieces.Select(p => p.Piece.Component).ToArray());
        }

        [Fact]
        public void StopWaitingTellsTheDoorAndALateAnswerIsIgnored()
        {
            var (window, door, editor) = Open();
            editor.InsertPiece();
            window.StopWaiting();
            Assert.Equal(door.Pieces[0].RequestId, Assert.Single(door.Abandoned));
            var said = editor.Message;
            door.Answer(door.Pieces[0], null);
            Assert.Equal(said, editor.Message);
            Assert.True(editor.CanInsertPiece, editor.PieceBlockedText);
        }
    }
}
