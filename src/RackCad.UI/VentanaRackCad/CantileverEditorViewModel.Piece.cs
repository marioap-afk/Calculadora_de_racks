using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Globalization;
using System.Linq;
using RackCad.Application.Systems.Cantilever;
using RackCad.Application.VentanaRackCad;
using RackCad.UI.Editor;

namespace RackCad.UI.VentanaRackCad
{
    /// <summary>
    /// I-95 (G4, CT5-08): «Insertar pieza suelta…» of the tab «Componentes»: the component on screen, as the draft has it, drawn alone in the
    /// drawing. It is not a line and keeps no design. What is chosen here (the height of a loose column, whose arm) is not of the line: it
    /// does not touch the draft.
    /// </summary>
    public sealed partial class CantileverEditorViewModel
    {
        private const string DefaultArm = "default";

        private Action<CantileverEditorViewModel, CantileverComponentInsertionRequest> _insertPiece;
        private double? _pieceHeight;
        private CantileverLineCell? _pieceCell;

        /// <summary>The window: it hands the piece to AutoCAD.</summary>
        internal Action<CantileverEditorViewModel, CantileverComponentInsertionRequest> InsertPieceAction
        {
            get => _insertPiece;
            set { _insertPiece = value; RaisePiece(); }
        }

        /// <summary>The height of a loose column, or whose arm it is when some cell has its own.</summary>
        public ObservableCollection<object> LoosePieceItems { get; } = new();

        public bool CanInsertPiece => PieceBlockedText.Length == 0;

        public string PieceBlockedText
        {
            get
            {
                if (_insertPiece == null) return "Aquí no se puede escribir el dibujo.";
                if (_writing) return WritingText;
                var other = OtherRequestBlockedText;
                if (other.Length > 0) return other;
                var drawing = OtherDrawingBlockedText;
                if (drawing.Length > 0) return drawing;
                if (LinkPendingText is { } pending) return pending;
                return ComponentResolves ? string.Empty : "Falta algo para que esta pieza se resuelva: míralo en «Diagnóstico».";
            }
        }

        public string PieceNote => "Dibuja solo esta pieza, tal como está en el borrador. No es una línea: no sale en la lista ni se puede editar después.";

        /// <summary>«Insertar pieza suelta…»: AutoCAD asks for the point.</summary>
        public void InsertPiece()
        {
            if (!CanInsertPiece)
            {
                Say(PieceBlockedText, error: true);
                return;
            }

            var piece = CantileverLoosePieces.Build(_draft, _component, PieceHeight, _pieceCell);
            if (piece.Error != null)
            {
                Say("No se puede insertar la pieza: " + piece.Error, error: true);
                return;
            }

            _insertPiece(this, new CantileverComponentInsertionRequest(KindOf(_component), piece.Views, piece.Designation));
        }

        private double PieceHeight => _pieceHeight ?? (_draft.IsResolved ? _draft.Computation.Line.ColumnHeight : CantileverLoosePieces.DefaultColumnHeight);

        private static CantileverComponentKind KindOf(string component)
        {
            switch (component)
            {
                case CantileverDraftEditor.ComponentArm: return CantileverComponentKind.Arm;
                case CantileverDraftEditor.ComponentSeparator: return CantileverComponentKind.Separator;
                case CantileverDraftEditor.ComponentBrace: return CantileverComponentKind.Brace;
                default: return CantileverComponentKind.ColumnBase;
            }
        }

        private void SyncPiece()
        {
            var matrix = _draft.Matrix;
            var own = matrix.Cells.Where(matrix.HasOverride).ToList();
            if (_pieceCell.HasValue && !own.Contains(_pieceCell.Value)) _pieceCell = null;
            var items = new List<object>();
            if (_component == CantileverDraftEditor.ComponentColumn)
            {
                items.Add(new DynamicFieldItem("piece.height", "Altura de la pieza", "in", CantileverDraftEditor.Num(PieceHeight),
                    "Vacía, la de la línea. Solo para la pieza suelta.", WritePieceHeight));
            }
            else if (_component == CantileverDraftEditor.ComponentArm && own.Count > 0)
            {
                var options = new List<(string Value, string Label)> { (DefaultArm, "El de por omisión") };
                options.AddRange(own.Select((cell, i) => (i.ToString(CultureInfo.InvariantCulture), CantileverDraftEditor.CellTitle(cell))));
                items.Add(new CantileverChoiceItem("piece.arm:" + string.Join("|", own.Select(CantileverDraftEditor.CellTitle)), "Brazo de la pieza", options,
                    _pieceCell.HasValue ? own.IndexOf(_pieceCell.Value).ToString(CultureInfo.InvariantCulture) : DefaultArm, null, value =>
                    {
                        _pieceCell = value == DefaultArm ? null : own[int.Parse(value, CultureInfo.InvariantCulture)];
                        SyncPiece();
                        return null;
                    }));
            }

            Sync(LoosePieceItems, items);
        }

        private string WritePieceHeight(string text)
        {
            if (string.IsNullOrWhiteSpace(text)) _pieceHeight = null;
            else if (LocalizedNumber(text) is { } height) _pieceHeight = height;
            else return "Escribe una altura mayor que cero.";
            SyncPiece();
            return null;
        }

        private static double? LocalizedNumber(string text)
            => double.TryParse(text.Trim().Replace(',', '.'), NumberStyles.Float, CultureInfo.InvariantCulture, out var value) && value > 0.0 && double.IsFinite(value) ? value : null;

        private void RaisePiece()
        {
            OnPropertyChanged(nameof(CanInsertPiece));
            OnPropertyChanged(nameof(PieceBlockedText));
        }
    }
}
