using System.Collections.Generic;
using RackCad.Application.BomItems;
using RackCad.Application.Persistence;

namespace RackCad.UI.VentanaRackCad
{
    /// <summary>The calculated items of the BOM in the Dinámico editor (I-77-L02, ADR-0063), as in the one of Selectivo: a draft of the editor, beside its design.</summary>
    public sealed partial class DynamicEditorViewModel
    {
        /// <summary>The index of the tab «Partidas del BOM», before «Propiedades».</summary>
        public const int ItemsTabIndex = 4;

        private RackBomItemsTabViewModel _itemsTab;

        public RackBomItemsTabViewModel ItemsTab
        {
            get
            {
                if (_itemsTab != null) return _itemsTab;
                _itemsTab = new RackBomItemsTabViewModel(variables => (RackBomItems.ContextOf(RackId, RackEmbedDocument.KindDynamic, ItemsSource, variables, out var error), error),
                    BomPieces.Of(_editor.Catalog), () => _isNewRack);
                _itemsTab.Changed += OnItemsTabChanged;
                return _itemsTab;
            }
        }

        // What its formulas read: the system of the draft, a copy.
        private RackItemSource ItemsSource() => RackItemSource.Of(_editor.SnapshotForWrite()?.System, _editor.Catalog);

        private bool ItemsDirty => _itemsTab != null && _itemsTab.IsDirty;

        private bool ItemsBlockWrite => _itemsTab != null && _itemsTab.HasProblems;

        /// <summary>The items of the rack and the variables of the drawing they were read with.</summary>
        public void LoadItems(IReadOnlyList<BomItemDocument> items, ProjectVariablesReadResult variables) => ItemsTab.Load(items, variables);

        /// <summary>What a write of the editor puts in the items of the rack; null when it leaves them as they are.</summary>
        public RackBomItemsWrite ItemsWrite() => _itemsTab?.BuildWrite(_isNewRack, over: _drawingChange?.IsChanged == true);

        /// <summary>The BOM of the draft with its items, as the one of the drawing will be; null when it has nothing to count.</summary>
        internal RackCad.Application.Bom.BomBuildResult DraftBom()
            => ItemsSource() is { CanBeCounted: true } rack ? RackBomItems.Build(RackId, Name, rack, _editor.Catalog, ItemsTab.Draft(), ItemsTab.Variables) : null;

        private void OnItemsTabChanged()
        {
            RefreshDirty();
            OnPropertyChanged(nameof(CanUpdate));
            OnPropertyChanged(nameof(UpdateBlockedText));
            RaiseState(); // every view carries the items, so a wrong one stops «Insertar vista…» too
        }
    }
}
