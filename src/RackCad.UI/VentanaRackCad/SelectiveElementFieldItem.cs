using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Linq;
using RackCad.Application.ProjectVariables;

namespace RackCad.UI.VentanaRackCad
{
    /// <summary>
    /// A field of the elements of a Selectivo that a project variable or a formula can govern (I-74 Lote 04, ADR-0056): the field of always,
    /// with its key and its label, over one <see cref="SelectiveLinkedFieldItem"/> for the elements it writes now. Other elements (another
    /// selection, another fondo of the view) are another field: its session starts again on what they have. The fields of a Dinámico are it too
    /// (Lote 15, ADR-0064), and the ones of its whole rack, whose element is the rack.
    /// </summary>
    public sealed class SelectiveElementFieldItem : DynamicFieldItem
    {
        private IReadOnlyList<SelectivePlace> _asked = Array.Empty<SelectivePlace>();
        private SelectiveLinkedFieldItem _linked;

        internal SelectiveElementFieldItem(DynamicFieldItem field)
            : base(field.Key, field.Label, field.Unit, string.Empty, string.Empty, null)
        {
        }

        /// <summary>The linkable field of the elements, the one the view draws.</summary>
        public SelectiveLinkedFieldItem Linked => _linked;

        /// <summary>The elements it writes.</summary>
        internal IReadOnlyList<PropertyId> Elements { get; private set; } = Array.Empty<PropertyId>();

        public override string Text
        {
            get => _linked?.Text ?? string.Empty;
            set
            {
                if (!string.Equals(Text, value ?? string.Empty, StringComparison.Ordinal)) _linked?.Type(value);
            }
        }

        public override string Hint => _linked?.Hint ?? string.Empty;

        public override string Error => _linked?.Error ?? string.Empty;

        public override bool IsReadOnly => _linked?.IsReadOnly != false;

        /// <summary>Enter: what was written goes to the draft, or the field says why not; the text it showed changes nothing.</summary>
        public override void Commit()
        {
            if (_linked?.IsPending != true) return;
            if (string.Equals(_linked.Text.Trim(), _linked.CommittedText.Trim(), StringComparison.Ordinal)) _linked.Cancel();
            else _linked.CommitByEnter();
        }

        /// <summary>
        /// Takes the elements of now; true when a text not confirmed was dropped, because it was for others. The caller refreshes
        /// <see cref="Linked"/> after it.
        /// </summary>
        internal bool Take(IReadOnlyList<SelectivePlace> asked, IReadOnlyList<PropertyId> elements, Func<SelectiveLinkedFieldItem> open)
        {
            if (_linked != null && _asked.SequenceEqual(asked) && Elements.SequenceEqual(elements)) return false;
            var dropped = _linked?.IsPending == true;
            if (_linked != null) _linked.PropertyChanged -= OnLinkedChanged;
            _asked = asked;
            Elements = elements;
            _linked = open();
            _linked.PropertyChanged += OnLinkedChanged;
            foreach (var name in new[] { nameof(Linked), nameof(Text), nameof(Hint), nameof(Error), nameof(IsReadOnly) }) OnPropertyChanged(name);
            return dropped;
        }

        private void OnLinkedChanged(object sender, PropertyChangedEventArgs args)
        {
            if (args.PropertyName is nameof(Text) or nameof(Hint) or nameof(Error) or nameof(IsReadOnly)) OnPropertyChanged(args.PropertyName);
        }
    }
}
