using System;
using System.Linq;

namespace RackCad.UI.VentanaRackCad
{
    /// <summary>The option «Variable…» of a list, and the field it shows under it (I-74 Lote 23, ADR-0068).</summary>
    public sealed partial class SelectiveChoiceItem
    {
        private ListVariable _variable;
        private bool _blank;

        /// <summary>The field of the variable of the list, which the view draws under it; null when the list has none.</summary>
        public SelectiveLinkedFieldItem Variable => _variable?.Field;

        /// <summary>The option the draft has, also while the list says «Variable…».</summary>
        internal string ValueInForce => _selectedValue;

        // What the list shows: «Variable…» while its field is in sight, and nothing for a moment while its options change.
        private string Shown => _blank ? null : _variable?.Shows == true ? ListVariable.Value : _selectedValue;

        /// <summary>
        /// The list gets «Variable…», for the variable of <paramref name="field"/>. With elements that follow one and elements that do not, it is not
        /// changed by hand. <paramref name="keeps"/> says why an option is not written while a variable governs.
        /// </summary>
        internal SelectiveChoiceItem WithVariable(SelectiveLinkedFieldItem field, Func<string, string> keeps = null)
        {
            if (field == null) return this;
            _options = _options.Where(option => option.Value != ListVariable.Value)
                .Append(new SelectiveChoiceOption(ListVariable.Value, SelectiveLinkedFieldItem.OpenText)).ToList();
            if (field.VariesLinked)
            {
                _isReadOnly = true;
                _hint = ListVariable.VariesText;
            }

            Follow(new ListVariable(field, keeps));
            return this;
        }

        /// <summary>The same for the field of the variable of some elements; with none (nothing to link now, or no variables read) the list stays as it is.</summary>
        internal SelectiveChoiceItem WithVariable(DynamicFieldItem field, Func<string, string> keeps = null)
            => WithVariable((field as SelectiveElementFieldItem)?.Linked, keeps);

        private void Follow(ListVariable variable)
        {
            var other = !ReferenceEquals(_variable?.Field, variable?.Field);
            _variable = variable;
            variable?.Field.UnderAList(ShowsAnother, !_isReadOnly);
            if (other) OnPropertyChanged(nameof(Variable));
        }

        private void ShowsAnother()
        {
            if (!_refreshing) OnPropertyChanged(nameof(SelectedValue));
        }

        // An option by hand, as Commit writes it: the list holds it while it is written, and gives it back when it is refused.
        private string Write(string option)
        {
            if (_commit == null) return null;
            var before = _selectedValue;
            _selectedValue = option;
            var refusal = _commit(option);
            if (refusal != null && string.Equals(_selectedValue, option, StringComparison.Ordinal)) _selectedValue = before;
            return refusal;
        }

        // The options of a list with a variable: the field is shown, or it goes away and the option is written by hand.
        private void ChooseWithVariable(string value)
        {
            if (_committing || _isReadOnly) return;
            string error;
            _committing = true;
            try
            {
                error = _variable.Choose(value, () => _shownValue, Write);
            }
            finally
            {
                _committing = false;
            }

            Error = error ?? string.Empty;

            // As in Commit: the control that pushed the option does not select what it is told inside its own change.
            var again = _showAgain || !string.Equals(Shown, value, StringComparison.Ordinal);
            _showAgain = false;
            OnPropertyChanged(nameof(SelectedValue));
            if (again) ShowAgainLater();
        }
    }
}
