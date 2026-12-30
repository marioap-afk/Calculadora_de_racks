using System;
using System.Collections.Generic;
using RackCad.Application.Systems.Shared;
using RackCad.Application.VentanaRackCad;

namespace RackCad.UI.VentanaRackCad
{
    /// <summary>
    /// «Insertar vista…» and the new Selectivo of the Selectivo editor (entrega 2, part P3), as the second delivery of Dinámico did them
    /// (<see cref="DynamicEditorViewModel"/>, step 4; decision 10 of the prototype): the views are chosen in the panel of the editor (T4 ins,
    /// DG-01; before, the dialog of «Insertar varias…» of the classic editor), and the window writes the draft in the views that exist and
    /// then inserts the chosen ones
    /// (RACKSELECTIVOINSERTAR). A new Selectivo made in the window («Selectivo en esta ventana» of «Nuevo») has its identity but is not in
    /// the drawing: the same button, «Insertar en el dibujo…», inserts it (RACKSELECTIVONUEVO), and until then «Actualizar» is not
    /// offered. Once AutoCAD placed it, the same editor is the one of the rack of the drawing.
    /// </summary>
    public sealed partial class SelectiveEditorViewModel
    {
        private const string NewRackUpdateText = "Un rack nuevo se escribe en el dibujo con «Insertar en el dibujo…».";

        // What the window says when it opens a new Selectivo here (the approved draft).
        internal const string NewRackOpenedText = "Selectivo nuevo en esta ventana, con los valores por defecto del editor clásico. Todavía no está en el dibujo.";

        private bool _isNewRack;
        private bool _placedHere; // I-74: AutoCAD placed this new rack from this editor (its peralte stays literal, Proposal V5 §4)
        private Action<SelectiveEditorViewModel, IReadOnlyList<RackViewAddress>> _insertViews;
        private Action<SelectiveEditorViewModel, IReadOnlyList<RackViewAddress>> _insertNew;

        /// <summary>
        /// The editor of a new Selectivo made in the window: <paramref name="rackId"/> is the identity the window gave it, and it is not in
        /// the drawing until «Insertar en el dibujo…» places it. <paramref name="update"/> is what «Actualizar» does once it is.
        /// <paramref name="dimensionStyles"/> are the styles of its drawing the window knows (M-3 of the review of the entrega 2: those of the
        /// last Selectivo read from it); null = none, and «Estilo de cota» offers «(Automático)» only. <paramref name="linked"/> only gives options.
        /// </summary>
        public static SelectiveEditorViewModel ForNewRack(SelectiveDraftEditor editor, string rackId, Action<SelectiveEditorViewModel> update = null,
            IReadOnlyList<string> dimensionStyles = null, SelectiveDesignRead linked = null)
        {
            var created = new SelectiveEditorViewModel(editor, rackId, update, dimensionStyles: dimensionStyles, linked: linked) { _isNewRack = true };
            created.Rebuild(); // I-74: the fields of a new rack (its peralte says when it can be linked)
            if (!created.IsLoadFailed) created.Say(NewRackOpenedText, error: false);
            created.RaiseNewRack();
            return created;
        }

        /// <summary>A new Selectivo of the window that is not in the drawing yet («Insertar en el dibujo…» places it).</summary>
        public bool IsNewRack => _isNewRack;

        /// <summary>What «Insertar vista…» does with the views chosen: the window first writes the draft in the views that exist, then inserts them.</summary>
        public Action<SelectiveEditorViewModel, IReadOnlyList<RackViewAddress>> InsertViewsAction
        {
            get => _insertViews;
            set
            {
                _insertViews = value;
                RaiseState();
            }
        }

        /// <summary>What «Insertar en el dibujo…» of a new Selectivo does with the views chosen: the window inserts the rack with them.</summary>
        public Action<SelectiveEditorViewModel, IReadOnlyList<RackViewAddress>> InsertNewAction
        {
            get => _insertNew;
            set
            {
                _insertNew = value;
                RaiseState();
            }
        }

        /// <summary>«Insertar vista…» for a rack of the drawing; «Insertar en el dibujo…» for a new one.</summary>
        public string InsertViewLabel => _isNewRack ? "Insertar en el dibujo…" : "Insertar vista…";

        /// <summary>The name of the button for UI Automation, which follows its label.</summary>
        public string InsertViewAccessibleText => _isNewRack ? "Insertar el rack nuevo en el dibujo" : "Insertar vistas del rack";

        /// <summary>What the button does (the text of Dinámico; for a new rack, the note of the approved draft, without the name it will take).</summary>
        public string InsertViewToolTip => _isNewRack
            ? "Inserta el rack nuevo en el dibujo, con una identidad nueva, con las vistas que elijas."
            : "Escribe el borrador en las vistas del dibujo y después inserta las vistas que elijas, enlazadas al rack.";

        /// <summary>The views can be inserted now (the panel enables «Insertar N vistas» with this and at least one view marked).</summary>
        public bool CanInsertView => string.IsNullOrEmpty(InsertViewBlockedText);

        /// <summary>
        /// Why the views cannot be inserted now; empty when they can. The rules of Dinámico, and the two of «Actualizar» of a Selectivo: a rack
        /// read only (it could not be recomposed when it was opened, S-08) and tramos written in the inspector and not applied (S-21), which
        /// the write would not carry. With no changes it still runs: the views that exist are redrawn as they are. T4 ins (DG-05): the panel
        /// opens anyway and says it next to «Insertar N vistas», with another request of the window that waits for AutoCAD (dolor 9).
        /// </summary>
        public string InsertViewBlockedText
        {
            get
            {
                var action = _isNewRack ? _insertNew : _insertViews;
                if (action == null || string.IsNullOrWhiteSpace(RackId))
                    return _isNewRack ? "Aquí no se puede insertar el rack nuevo." : "Aquí no se pueden insertar vistas del rack.";
                if (_loadError != null) return LoadFailedText;
                if (_writing) return WritingText;
                var drawing = OtherDrawingBlockedText;
                if (!string.IsNullOrEmpty(drawing)) return drawing;
                var other = OtherRequestBlockedText;
                return !string.IsNullOrEmpty(other) ? other : DraftBlockedText;
            }
        }

        // Why the draft as it is cannot go to the drawing, nor to a copy of itself (I-74 Lote 03); empty when it can.
        private string DraftBlockedText
        {
            get
            {
                var blocked = DesignBlockedText;
                if (blocked.Length > 0) return blocked;
                if (ItemsBlockWrite) return ItemsTab.BlockedText; // I-77: every view carries the items with the design
                return _isNewRack && PropertiesBlockUpdate ? PropertiesTab.BlockedText : string.Empty; // T6 pr: «Insertar en el dibujo…» writes them (VA-S9)
            }
        }

        // The same without what is written in its tabs, which a copy takes as it is.
        private string DesignBlockedText
        {
            get
            {
                if (LinkedPending) return LinkedPendingText; // I-74: the text of a linkable field is not confirmed (Proposal V5 §4; Lote 02, V3 §4.1)
                if (_segmentsPending) return PendingSegmentsText;
                if (_drawingChange?.BlocksInsert == true) return _drawingChange.InsertBlockedText; // T6 st: it would write the draft over the drawing
                if (_editor.Design == null) return "No hay un borrador válido que escribir.";
                if (!string.IsNullOrEmpty(_editor.LastError)) return _editor.LastError;
                return _editor.OutputBlockReason ?? string.Empty;
            }
        }

        /// <summary>
        /// «Insertar vista…»: the views to insert, chosen in the panel of the editor (T4 ins, DG-01: <see cref="InsertPanel"/>) as in «Insertar
        /// varias…» of the classic editor (a frontal per fondo, a lateral per post with a cut, the plan); AutoCAD first writes the draft in the
        /// views that exist (also with no change: they are redrawn as they are) and then places the new ones, linked to the rack. For a new
        /// Selectivo, «Insertar en el dibujo…» inserts it with them. The button only opens the panel; «Insertar N vistas» writes.
        /// </summary>
        public void InsertView()
        {
            if (!CanOpenInsertPanel)
            {
                Say(InsertPanelBlockedText, error: true);
                return;
            }

            // The options read the cuts of the system, which impose on its custom cabeceras (ARQ-43-10); the system of the draft shares no
            // object with its design, so choosing (or cancelling) changes nothing of what is written (I-1 of the review of the entrega 2).
            OpenInsertPanel();
        }

        /// <summary>
        /// AutoCAD placed the new Selectivo: from now on it is a rack of the drawing, written with «Actualizar» and «Insertar vista…», and
        /// «Nuevo» shows the systems again. I-74 (Proposal V5 §6.3): only with the confirmed read of the first insertion
        /// (<paramref name="confirmed"/>, <see cref="RackDesignWritten.Confirmed"/>) the name the drawing gave it (the automatic one of
        /// I-60) becomes its name when the draft had none, and the baseline, the target of «Descartar» and the observation of the next write
        /// are renewed together. Without it nothing of that changes: the draft stays «Modificado» and says to open it again, and the next
        /// write has no observation (the door refuses it with that same text). <paramref name="name"/> is the name of the answer, used only
        /// when the confirmation has none. <paramref name="staleText"/>: what to say when it was placed with an older value (I-74 Lote 03).
        /// </summary>
        public void MarkInserted(string name = null, SelectiveDesignRead confirmed = null, string staleText = null)
        {
            if (!_isNewRack) return;
            _isNewRack = false;
            _placedHere = true;
            if (Confirms(confirmed))
            {
                var given = string.IsNullOrWhiteSpace(confirmed.Name) ? name : confirmed.Name;
                if (!string.IsNullOrWhiteSpace(given) && string.IsNullOrWhiteSpace(_editor.Name))
                {
                    _editor.Name = given.Trim();
                    OnPropertyChanged(nameof(Name));
                }

                Renew(confirmed);
            }
            else
            {
                _unconfirmed = true;
                Say(staleText ?? UnconfirmedPlacementText, error: true);
                UpdateDirty();
                Rebuild(); // the peralte says how to link it now
            }

            RaiseNewRack();
        }

        /// <summary>What the editor says when AutoCAD placed the new rack and the placement could not be confirmed (I-74, Proposal V5 §6.3).</summary>
        internal const string UnconfirmedPlacementText =
            "AutoCAD colocó el rack, pero no se pudo confirmar cómo quedó; ciérralo y vuelve a abrirlo antes de seguir.";

        private void RaiseNewRack()
        {
            OnPropertyChanged(nameof(IsNewRack));
            OnPropertyChanged(nameof(OffersReopen));
            OnPropertyChanged(nameof(InsertViewLabel));
            OnPropertyChanged(nameof(InsertViewAccessibleText));
            OnPropertyChanged(nameof(InsertViewToolTip));
            RaiseState();
        }
    }
}
