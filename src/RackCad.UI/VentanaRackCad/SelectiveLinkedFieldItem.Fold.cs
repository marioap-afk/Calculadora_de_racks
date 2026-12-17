using System;

namespace RackCad.UI.VentanaRackCad
{
    /// <summary>
    /// The field of the variable of a list or of a yes/no is shown only where it is used (I-74 Lote 23, ADR-0068). A list offers «Variable…» as its
    /// last option, and choosing it shows the field under the list; a box, or a field with no list by its side, has a small button «Variable…».
    /// Opening it changes nothing in the rack: it keeps its value until a variable is confirmed. It stays in sight while a variable or a formula
    /// governs the value, or while something is being written in it; with nothing confirmed, «Cancelar», Escape or another option of the list take it
    /// away again. A field of a number is always in sight: there the variable is written in its own box.
    /// </summary>
    public sealed partial class SelectiveLinkedFieldItem
    {
        /// <summary>The option of a list, and the button of a box, that show the field.</summary>
        public const string OpenText = "Variable…";

        private bool _opened;
        private bool _focusAsked; // asked for while its control was not made yet: the control takes the focus when it is
        private Place _place;
        private bool _listTakesItAway;
        private Action _tellTheList;

        /// <summary>The field was asked for: the view gives it the focus.</summary>
        internal event EventHandler Opened;

        // While a value by hand is written in place of the variable: what gives the variable back, for a window that asks before writing.
        [ThreadStatic]
        private static Action _givesBack;

        /// <summary>
        /// A window that does not write the value by hand now, and asks first (the regeneration of a cabecera), takes this while it is written: invoked
        /// when the question is answered «no», it gives the variable back. Null outside a value by hand that took a variable away.
        /// </summary>
        internal static Action TakeGiveBack()
        {
            var givesBack = _givesBack;
            _givesBack = null;
            return givesBack;
        }

        // Where the view draws it: with its own name, under the control that has its name, or under a list with the option «Variable…».
        private enum Place
        {
            OnItsOwn,
            UnderItsControl,
            UnderAList,
        }

        private bool Folds => _place != Place.OnItsOwn || IsYesNo || IsChoice;

        /// <summary>The field is in sight.</summary>
        public bool IsOpen => !Folds || _opened || IsLinked || VariesLinked || IsPending;

        /// <summary>Something of it is in sight: the field, or its button.</summary>
        public bool InSight => IsOpen || OffersOpen;

        /// <summary>
        /// The button «Variable…» is in sight in its place. Under a list there is none, the list has the option; but a list that cannot be changed
        /// now, where a variable can still be given, has no other way to ask for it.
        /// </summary>
        public bool OffersOpen => !IsOpen && (_place != Place.UnderAList || (!_listTakesItAway && !IsReadOnly));

        /// <summary>Some of its elements follow a variable, and not all of them the same one.</summary>
        internal bool VariesLinked => _session.Committed.VariesLinked;

        private bool AsksForAVariable => Folds && IsOpen && !IsLinked && !VariesLinked;

        /// <summary>Its label is said: not when it is under the control that has it, or by its side with no other name than «Variable Sí/No».</summary>
        public bool ShowsLabel => _place == Place.OnItsOwn && !IsGenericLabel;

        private bool IsGenericLabel => Folds && (Label == SelectiveEditorViewModel.YesNoLinkLabel || Label == SelectiveEditorViewModel.ChoiceLinkLabel);

        /// <summary>What the button «Variable…» is of, when nothing by its side says it: «Larguero a piso», and not «Larguero a piso: variable Sí/No».</summary>
        public string FoldedLabel => !ShowsLabel ? string.Empty : Label.IndexOf(": variable", StringComparison.OrdinalIgnoreCase) is var at and > 0 ? Label.Substring(0, at) : Label;

        /// <summary>How a screen reader calls the button: «Variable de Numerar frentes».</summary>
        public string OpenName => "Variable de " + NamedLabel;

        /// <summary>«Cancelar la variable de Numerar frentes».</summary>
        public string CancelName => "Cancelar la variable de " + NamedLabel;

        /// <summary>Nothing is written in it yet: the view starts it with «=».</summary>
        internal bool StartsWithEquals => AsksForAVariable && !IsReadOnly && !IsPending;

        /// <summary>What the button does, or why it cannot now.</summary>
        public string OpenToolTip => IsReadOnly ? _readOnlyReason
            : IsYesNo ? "Que lo decida una variable Sí/No, o una condición." : "Que lo decida una variable del dibujo.";

        /// <summary>That the rack has its value until a variable is confirmed, while there is none; empty otherwise.</summary>
        public string WaitingText
        {
            get
            {
                if (!AsksForAVariable) return string.Empty;
                var value = _place == Place.UnderAList && IsYesNo ? string.Empty : EffectiveText; // a list does not call its two options «Sí» and «No»
                var keeps = _session.Committed.IsVaried ? "Cada uno sigue con su valor hasta que confirmes una variable."
                    : value.Length == 0 ? "Sigue como está hasta que confirmes una variable."
                    : "Sigue en «" + value + "» hasta que confirmes una variable.";
                return IsChoice && Options.Count == 0 ? keeps + " El dibujo aún no tiene ninguna de la lista «" + ListName + "»: se crean en «Variables»." : keeps;
            }
        }

        /// <summary>«Cancelar»: the field goes away with nothing written. Under a list it is not needed: another option does it.</summary>
        public bool ShowsCancel => AsksForAVariable && (_place != Place.UnderAList || !_listTakesItAway);

        /// <summary>
        /// «Desvincular» is in sight while there is a variable to take away, also under a list that another option takes it away from: it is the button
        /// of always, and it keeps the value without looking for it in the list.
        /// </summary>
        public bool ShowsUnlink => CanUnlink;

        /// <summary>What governs it, in its own line. Where the field is in sight only with a variable, its text already says which one.</summary>
        public string SourceLine => Folds && !VariesLinked ? string.Empty : SourceText;

        /// <summary>The field goes under a box or a list of profiles, which says what it is of.</summary>
        internal SelectiveLinkedFieldItem UnderItsControl() => In(Place.UnderItsControl);

        /// <summary>The field is drawn with its own name.</summary>
        internal SelectiveLinkedFieldItem OnItsOwn() => In(Place.OnItsOwn);

        private SelectiveLinkedFieldItem In(Place place)
        {
            _tellTheList = null;
            _listTakesItAway = false;
            if (_place == place) return this;
            _place = place;
            RaiseFold();
            return this;
        }

        /// <summary>The field goes under a list, which shows it and takes it away; <paramref name="tell"/> is told when one of both changes.</summary>
        internal void UnderAList(Action tell, bool listIsEnabled)
        {
            _place = Place.UnderAList;
            _listTakesItAway = listIsEnabled;
            _tellTheList = tell;
            RaiseFold();
        }

        /// <summary>Shows the field, or says why it cannot be written now.</summary>
        internal string Open()
        {
            if (IsOpen) return null;
            if (IsReadOnly) return _readOnlyReason;
            _opened = true;
            _focusAsked = true;
            RaiseFold();
            Opened?.Invoke(this, EventArgs.Empty);
            return null;
        }

        /// <summary>The field was asked for and nobody gave it the focus yet: true once.</summary>
        internal bool TakeFocusAsked()
        {
            var asked = _focusAsked && IsOpen;
            _focusAsked = false;
            return asked;
        }

        /// <summary>Takes the field away: what was written and not confirmed goes with it. One with a variable stays.</summary>
        internal void Close()
        {
            _session.Cancel();
            CancelledInTheControl();
        }

        /// <summary>The focus left with only the «=» the field wrote when it was shown: nothing was asked, and nothing stays pending.</summary>
        internal void DropBareEquals()
        {
            if (!Folds || !IsPending || Text.Trim() != "=") return;
            _session.Cancel();
            SetError(string.Empty);
            RaiseText();
            _changed();
        }

        /// <summary>
        /// An option chosen by hand where a variable governs: the variable goes and the option is written as always. When the rack does not take it,
        /// the variable comes back, and the reason is of the list.
        /// </summary>
        internal string ReplaceByHand(Func<string> write)
        {
            var (state, effective) = (_session.Committed, _effective);
            if (!Unlink()) return _error.Length > 0 ? _error : "No se pudo quitar la variable.";
            void GiveBack()
            {
                if (IsLinked) return; // another variable was confirmed meanwhile: it stays
                if (_write(state, effective) == null && !Equals(_session.Committed, state)) Reopen(state, keepText: false);
            }

            string refused;
            _givesBack = GiveBack;
            try
            {
                refused = write();
            }
            finally
            {
                _givesBack = null;
            }

            if (refused is not { Length: > 0 }) return null;
            GiveBack();
            return refused;
        }

        private void RaiseFold()
        {
            foreach (var name in new[]
                     {
                         nameof(IsOpen), nameof(OffersOpen), nameof(InSight), nameof(ShowsLabel), nameof(FoldedLabel), nameof(OpenToolTip), nameof(WaitingText), nameof(ShowsCancel),
                         nameof(ShowsUnlink), nameof(SourceLine),
                     })
                OnPropertyChanged(name);
            _tellTheList?.Invoke();
        }
    }
}
