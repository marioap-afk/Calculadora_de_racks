using System;

namespace RackCad.UI.VentanaRackCad
{
    /// <summary>
    /// T6 st (I-64, sexta tanda; O-5 of the smoke of the fifth, M-16 of Dinámico; the Owner on 2026-11-27: «Avisar y ofrecer releer»): what
    /// an editor of the window says when a command that is not of the window ran in its drawing after the editor read it and changed it (a
    /// «U», a RACKEDITAR, an ERASE…; not a ZOOM: the Owner, «Afinarlo»). The window marks it (<see cref="MarkChanged"/>); the editor shows the
    /// notice and «Volver a leer del dibujo», which is the read
    /// of «Editar aquí» with the gesture of the user. Nothing is read on its own: no order leaves the window without a gesture.
    ///
    /// With changes not written, the notice says that «Actualizar» writes the draft over what the drawing has, and «Actualizar» asks first,
    /// inline (<see cref="IsConfirmingUpdate"/>): «Escribir encima» writes, «Cancelar» does not. A reread (a new editor) or a write of the
    /// editor that AutoCAD did (<see cref="Clear"/>) removes the mark. One object per editor; the six editors share it.
    ///
    /// I-95 (G7) adds two more reasons for the same notice. The views of the rack do not carry the same design (<see cref="MarkViewsDiffer"/>): the
    /// editor shows the one of the view that was clicked, the others stay, and only «Actualizar», which always asks first, makes them equal. And
    /// the rack is drawn with a value that is no longer in force (<see cref="OfferTheValueInForce"/>, <see cref="MarkOldValue"/>). In both the draft
    /// can be written without a change of its own (<see cref="OwesWrite"/>).
    ///
    /// And two reasons about what a write takes away or rewrites, which always ask first: a Push Back that keeps half of a side B it does not use
    /// (<see cref="MarkUnusedHalf"/>), and a rack that RACKPROYECTAR does not take until it is written again (<see cref="MarkOwesRewrite"/>).
    /// </summary>
    public sealed class RackEditorDrawingChange : ObservableObject
    {
        internal const string ChangedText = "El dibujo cambió desde que se leyó (corrió una orden en AutoCAD).";

        internal const string CleanText = ChangedText + " Lo que muestra el editor puede no ser lo que hay ahora en el dibujo: pulsa «Volver a leer del dibujo».";

        internal const string DirtyText = ChangedText + " Tienes cambios sin escribir: «Actualizar» escribirá el borrador encima de lo que hay en el dibujo. "
                                          + "«Volver a leer del dibujo» descarta tus cambios y lee lo que hay ahora.";

        internal const string ConfirmUpdateText = "¿Escribir el borrador encima de lo que hay ahora en el dibujo? Si la orden que corrió cambió este rack, ese cambio se pierde.";

        internal const string InsertCleanText = "El dibujo cambió desde que se leyó: pulsa «Volver a leer del dibujo» antes de insertar vistas.";

        internal const string InsertDirtyText = "El dibujo cambió desde que se leyó: escribe antes el borrador con «Actualizar», o vuelve a leer del dibujo, para insertar vistas.";

        internal const string MayDifferAgainText = "Si deshiciste el «Actualizar» que igualó sus vistas, haz clic en la vista que quieras ver.";

        internal const string ViewsDifferText = "Las vistas de este rack no tienen el mismo diseño. El editor muestra el de la vista que elegiste; las otras siguen como están. "
                                                + "«Actualizar» escribe este diseño en todas, y antes pregunta. Para ver otro, haz clic en su vista.";

        internal const string ConfirmViewsDifferText = "¿Escribir este diseño en todas las vistas del rack? Las que tienen otro diseño lo pierden; un «U» en AutoCAD lo deshace.";

        internal const string InsertViewsDifferText = "Las vistas de este rack no tienen el mismo diseño: iguálalas con «Actualizar» antes de insertar otra.";

        internal const string ReadValueInForceText = "Una variable cambió mientras se colocaba el rack: está dibujado con el valor anterior. «Volver a leer del dibujo» lo abre con el vigente.";

        internal const string OldValueText = "El rack sigue dibujado con el valor anterior de una variable; el editor ya muestra el vigente. Pulsa «Actualizar» para redibujarlo.";

        internal const string UnusedHalfText = "Este Push Back guarda la mitad de un lado B que no usa. Verlo no cambia nada; «Actualizar» con un solo sentido la quita del dibujo, y antes pregunta. "
                                               + "Para conservarla, marca «Rack de dos sentidos (lado B)» y deja al menos un frente en el lado B.";

        internal const string ConfirmUnusedHalfText = "¿Quitar del dibujo la mitad del lado B que este rack guarda sin usar? Un «U» en AutoCAD la devuelve.";

        internal const string InsertUnusedHalfText = "Este Push Back guarda la mitad de un lado B que no usa: decide antes con «Actualizar» si se quita, o activa el lado B.";

        private readonly Func<bool> _isDirty;
        private readonly Func<bool> _isWriting;
        private readonly Action _write;
        private readonly Action _stateChanged;
        private Action _reread;
        private bool _changed;
        private bool _confirming;
        private bool _viewsDiffer;
        private bool _mayDiffer; // I-95: this editor made its views equal, and a command (a «U») changed the drawing after it
        private string _valueText; // I-95: about a value that changed while the rack was placed; null when none
        private bool _owesValue;
        private Func<bool> _losesHalf; // I-95: whether a write of the draft as it is now leaves out the half of the side B; null when the rack keeps none
        private string _rewriteText; // I-95: why the rack must be written again although nothing changed; null when it must not
        private string _rewriteQuestion;

        /// <param name="isDirty">Whether the draft has changes not written.</param>
        /// <param name="isWriting">Whether AutoCAD is writing the draft (nothing is offered meanwhile).</param>
        /// <param name="write">The write of «Actualizar», with its checks, for «Escribir encima».</param>
        /// <param name="stateChanged">The editor raises its state (what «Insertar vista…» can do follows the mark).</param>
        internal RackEditorDrawingChange(Func<bool> isDirty, Func<bool> isWriting, Action write, Action stateChanged)
        {
            _isDirty = isDirty ?? throw new ArgumentNullException(nameof(isDirty));
            _isWriting = isWriting ?? throw new ArgumentNullException(nameof(isWriting));
            _write = write ?? throw new ArgumentNullException(nameof(write));
            _stateChanged = stateChanged;
        }

        /// <summary>A command that is not of the window ran in the drawing since the editor read it (or last wrote it).</summary>
        public bool IsChanged => _changed;

        /// <summary>I-95: the views of the rack differ and the editor shows one of them.</summary>
        public bool ViewsDiffer => _viewsDiffer;

        /// <summary>I-95: there is something to say (the panel shows).</summary>
        public bool HasNotice => _changed || _viewsDiffer || _valueText != null || LosesTheUnusedHalf || _rewriteText != null;

        /// <summary>I-95: a write of the draft as it is now takes the unused half of the side B out of the drawing.</summary>
        internal bool LosesTheUnusedHalf => _losesHalf?.Invoke() == true;

        /// <summary>I-95: the drawing does not have what the editor shows, so «Actualizar» writes it also without changes.</summary>
        internal bool OwesWrite => _viewsDiffer || _owesValue || LosesTheUnusedHalf || _rewriteText != null;

        /// <summary>I-95: «Insertar vista…» waits.</summary>
        internal bool BlocksInsert => _changed || _viewsDiffer || LosesTheUnusedHalf;

        internal bool IsDirty => _isDirty();

        internal bool IsWriting => _isWriting();

        /// <summary>The notice: with changes not written, what «Actualizar» and «Volver a leer del dibujo» do; empty without the mark.</summary>
        public string Text => Joined(
            _changed ? (_isDirty() ? DirtyText : CleanText) : null,
            _viewsDiffer ? ViewsDifferText : _changed ? (_mayDiffer ? MayDifferAgainText : null) : _valueText,
            LosesTheUnusedHalf ? UnusedHalfText : null,
            _rewriteText);

        private static string Joined(params string[] parts) => string.Join(" ", Array.FindAll(parts, part => !string.IsNullOrEmpty(part)));

        /// <summary>«Volver a leer del dibujo» is on: the mark, the read of the window, and AutoCAD is not writing the draft.</summary>
        public bool CanReread => HasNotice && _reread != null && !_isWriting();

        /// <summary>«Actualizar» of a draft with changes over a drawing that changed asks first, inline.</summary>
        public bool IsConfirmingUpdate => _confirming;

        /// <summary>The question names everything the write takes away.</summary>
        public string ConfirmText
        {
            get
            {
                var text = Joined(
                    _viewsDiffer ? ConfirmViewsDifferText : _changed && _isDirty() ? ConfirmUpdateText : null,
                    LosesTheUnusedHalf ? ConfirmUnusedHalfText : null,
                    _rewriteQuestion);
                return text.Length > 0 ? text : ConfirmUpdateText;
            }
        }

        /// <summary>Why «Insertar vista…» waits while the mark is on (it writes the draft in the views first); empty without the mark.</summary>
        internal string InsertBlockedText => _viewsDiffer ? InsertViewsDifferText : _changed ? (_isDirty() ? InsertDirtyText : InsertCleanText)
            : LosesTheUnusedHalf ? InsertUnusedHalfText : string.Empty;

        /// <summary>«Volver a leer del dibujo»: the read of «Editar aquí», asked by the gesture of the user.</summary>
        public void Reread()
        {
            if (!CanReread) return;
            SetConfirming(false);
            _reread();
        }

        /// <summary>«Escribir encima» of the question: the write of «Actualizar».</summary>
        public void ConfirmUpdate()
        {
            if (!_confirming) return;
            SetConfirming(false);
            _write();
        }

        /// <summary>«Cancelar» of the question: nothing is written, the notice stays.</summary>
        public void CancelUpdate() => SetConfirming(false);

        /// <summary>«Actualizar» asks first when the drawing changed and the draft has changes: true when it asked (nothing is written yet).</summary>
        internal bool AsksBeforeWrite()
        {
            if (!AsksFirst) return false;
            SetConfirming(true);
            return true;
        }

        // Over other designs «Actualizar» always asks; over a drawing that changed, when the draft has changes.
        // I-95: and always when the write takes something out of the drawing that nobody asked to take.
        internal bool AsksFirst => _viewsDiffer || (_changed && _isDirty()) || LosesTheUnusedHalf || _rewriteText != null;

        /// <summary>I-95: the window opened the design of one view and the others have another one.</summary>
        internal void MarkViewsDiffer(Action reread)
        {
            _viewsDiffer = true;
            Offer(reread);
        }

        /// <summary>I-95: a rack just placed with a value that changed meanwhile: the reread opens it with the one in force.</summary>
        internal void OfferTheValueInForce(Action reread)
        {
            _valueText = ReadValueInForceText;
            Offer(reread);
        }

        /// <summary>I-95: that reread: the editor shows the value in force and the drawing still has the old one.</summary>
        internal void MarkOldValue(Action reread)
        {
            _valueText = OldValueText;
            _owesValue = true;
            Offer(reread);
        }

        /// <summary>
        /// I-95: the rack keeps half of a side B it does not use. <paramref name="loses"/> is asked every time: with the side B in use again the
        /// draft carries that half, and there is nothing to say or to ask.
        /// </summary>
        internal void MarkUnusedHalf(Func<bool> loses, Action reread)
        {
            _losesHalf = loses;
            Offer(reread);
        }

        /// <summary>I-95: the rack must be written again although nothing changed (RACKPROYECTAR does not take it as it is).</summary>
        internal void MarkOwesRewrite(string text, string question, Action reread)
        {
            _rewriteText = text;
            _rewriteQuestion = question;
            Offer(reread);
        }

        private void Offer(Action reread)
        {
            _reread = reread;
            Raise();
            _stateChanged?.Invoke();
        }

        /// <summary>The window marks the editor, with the read that «Volver a leer del dibujo» asks for.</summary>
        /// <param name="mayDiffer">I-95: the views of the rack may not carry the same design any more: a click in one of them reads it.</param>
        internal void MarkChanged(Action reread, bool mayDiffer = false)
        {
            _reread = reread;
            _mayDiffer |= mayDiffer;
            var was = _changed;
            _changed = true;
            Raise();
            if (!was) _stateChanged?.Invoke();
        }

        /// <summary>AutoCAD wrote the draft of the editor: what was written is the drawing now.</summary>
        internal void Clear()
        {
            var said = HasNotice || _confirming;
            _losesHalf = null; // also when it says nothing now: what was written is what the drawing has
            if (!said) return;
            _changed = false;
            _mayDiffer = false;
            _rewriteText = null;
            _rewriteQuestion = null;
            _viewsDiffer = false;
            _valueText = null;
            _owesValue = false;
            _confirming = false;
            Raise();
            _stateChanged?.Invoke();
        }

        /// <summary>The editor changed (its changes, or AutoCAD writes it): the texts follow, and a question that no longer applies goes away.</summary>
        internal void Refresh()
        {
            if (_confirming && (!AsksFirst || _isWriting())) _confirming = false;
            Raise();
        }

        private void SetConfirming(bool value)
        {
            if (_confirming == value) return;
            _confirming = value;
            OnPropertyChanged(nameof(IsConfirmingUpdate));
        }

        private void Raise()
        {
            OnPropertyChanged(nameof(IsChanged));
            OnPropertyChanged(nameof(ViewsDiffer));
            OnPropertyChanged(nameof(HasNotice));
            OnPropertyChanged(nameof(ConfirmText));
            OnPropertyChanged(nameof(Text));
            OnPropertyChanged(nameof(CanReread));
            OnPropertyChanged(nameof(IsConfirmingUpdate));
        }
    }
}
