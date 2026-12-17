using System;
using System.Collections.Generic;
using RackCad.Application.BomItems;
using RackCad.Application.Persistence;

namespace RackCad.UI.VentanaRackCad
{
    /// <summary>The calculated items of the BOM in the Selectivo editor (I-77, ADR-0063): a draft of the editor, beside its design.</summary>
    public sealed partial class SelectiveEditorViewModel
    {
        /// <summary>The index of the tab «Partidas del BOM», before «Propiedades».</summary>
        public const int ItemsTabIndex = 4;

        private RackBomItemsTabViewModel _itemsTab;

        public RackBomItemsTabViewModel ItemsTab
        {
            get
            {
                if (_itemsTab != null) return _itemsTab;
                _itemsTab = new RackBomItemsTabViewModel(
                    variables => (RackBomItems.ContextOf(RackId, _editor.ResolveCopy, _editor.Catalog, variables, out var error), error), BomPieces.Of(_editor.Catalog),
                    () => _isNewRack);
                _itemsTab.Changed += OnItemsTabChanged;
                return _itemsTab;
            }
        }

        private bool ItemsDirty => _itemsTab != null && _itemsTab.IsDirty;

        private bool ItemsBlockWrite => _itemsTab != null && _itemsTab.HasProblems;

        /// <summary>The items of the rack (or those a new one is born with) and the variables of the drawing they were read with.</summary>
        public void LoadItems(IReadOnlyList<BomItemDocument> items, ProjectVariablesReadResult variables) => ItemsTab.Load(items, variables);

        /// <summary>The items of the draft this one is a copy of, as items of its own.</summary>
        internal void TakeItems(BomItemsPhoto items, ProjectVariablesReadResult variables) => ItemsTab.Take(items, variables);

        /// <summary>What a write of the editor puts in the items of the rack; null when it leaves them as they are.</summary>
        public RackBomItemsWrite ItemsWrite() => _itemsTab?.BuildWrite(_isNewRack, over: _drawingChange?.IsChanged == true);

        private void OnItemsTabChanged()
        {
            _editor.SetBomItems(_itemsTab.Draft());
            RefreshDirty();
            OnPropertyChanged(nameof(CanUpdate));
            OnPropertyChanged(nameof(UpdateBlockedText));
            if (_isNewRack) RaiseState(); // a wrong item stops «Insertar en el dibujo…» of a new rack too
        }
    }
}
