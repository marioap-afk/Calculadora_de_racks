using System;

namespace RackCad.UI.VentanaRackCad
{
    /// <summary>
    /// One cell of the table of a frente or level template (I-74 Lote 24, ADR-0070): a number, whose box takes a number or «=» and a variable or a
    /// formula when the variables of the drawing were read, or a list, with «Variable…» as its last option. The line under its row says the rest of
    /// it: its variable, the value in force, «Desvincular» and its error. In a level, a value the row «Todos» gives is gray; in «Todos», a column
    /// whose levels differ says «varía». Refreshed in place, as the row: the box or the list that is being written is never replaced.
    /// </summary>
    public sealed class TemplateCellItem : ObservableObject
    {
        private DynamicFieldItem _field;
        private SelectiveLinkedFieldItem _linked;
        private bool _varies;
        private bool _isMuted;

        internal TemplateCellItem(string column, DynamicFieldItem field, bool varies, bool muted)
        {
            Column = column;
            _field = field ?? throw new ArgumentNullException(nameof(field));
            _linked = LinkedOf(field);
            _varies = varies;
            _isMuted = muted;
        }

        internal TemplateCellItem(string column, SelectiveChoiceItem list, bool varies, bool muted)
        {
            Column = column;
            List = list ?? throw new ArgumentNullException(nameof(list));
            _varies = varies;
            _isMuted = muted;
        }

        /// <summary>The name of its column, as the line under the row says it: «Alto».</summary>
        public string Column { get; }

        /// <summary>The number of the cell, linkable or not; null in a list.</summary>
        public DynamicFieldItem Field => _field;

        /// <summary>The number of the cell when no variable can be written in it (the variables of the drawing were not read); null otherwise.</summary>
        public DynamicFieldItem Plain => _field is SelectiveElementFieldItem ? null : _field;

        /// <summary>The field of the number that a variable or a formula can govern; null when it cannot, and in a list.</summary>
        public SelectiveLinkedFieldItem Linked => _linked;

        /// <summary>The list of the cell; null in a number.</summary>
        public SelectiveChoiceItem List { get; }

        public bool IsNumber => List == null;

        /// <summary>The row «Todos», where its levels differ: the cell says «varía» while nothing is written or chosen in it.</summary>
        public bool Varies { get => _varies; private set => SetProperty(ref _varies, value); }

        /// <summary>A level whose value is the one the row «Todos» gives: gray, and the line under «Todos» says its variable.</summary>
        public bool IsMuted { get => _isMuted; private set => SetProperty(ref _isMuted, value); }

        /// <summary>The first thing to say of the number: why what was written was not taken; empty when there is none.</summary>
        internal string Error => _field?.Error ?? List?.Error ?? string.Empty;

        // The same column in the build of now. A box that is being written is the same item (its field lives as long as the draft); one that the
        // variables read again made another one is put in its place.
        internal void Refresh(TemplateCellItem next)
        {
            if (List != null) List.Refresh(next.List);
            else if (ReferenceEquals(_field, next._field)) RaiseLinked();
            else if (_field.GetType() == typeof(DynamicFieldItem) && next._field.GetType() == typeof(DynamicFieldItem)) _field.Refresh(next._field);
            else
            {
                _field = next._field;
                OnPropertyChanged(nameof(Field));
                OnPropertyChanged(nameof(Plain));
                RaiseLinked();
            }

            Varies = next._varies;
            IsMuted = next._isMuted;
        }

        // A field of other elements (a level that came or went) is another linked field of the same item.
        private void RaiseLinked()
        {
            var linked = LinkedOf(_field);
            if (ReferenceEquals(linked, _linked)) return;
            _linked = linked;
            OnPropertyChanged(nameof(Linked));
        }

        private static SelectiveLinkedFieldItem LinkedOf(DynamicFieldItem field) => (field as SelectiveElementFieldItem)?.Linked;
    }
}
