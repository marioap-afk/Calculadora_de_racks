using System.Collections.Generic;
using RackCad.Application.BomItems;
using RackCad.Application.CustomProperties;
using RackCad.Application.Persistence;
using RackCad.Application.ProjectVariables;
using RackCad.Application.VentanaRackCad;

namespace RackCad.UI.VentanaRackCad
{
    /// <summary>
    /// I-79 (Lote 9, ADR-0080): «Partidas del BOM» (I-77, ADR-0063) and «Propiedades» (I-64 A-14) of the page «Torre de picking», the last two tabs, as in
    /// the editors of the other systems: drafts beside the tower, which make the page «Modificado», and that «Descartar» drops. The items go in the
    /// document of the tower with every write; the properties, after the redraw of «Actualizar» or after the insertion of a new tower.
    /// </summary>
    public sealed partial class PickTowerPageViewModel
    {
        public const int ItemsTabIndex = 4;

        public const int PropertiesTabIndex = 5;

        private RackBomItemsTabViewModel _itemsTab;
        private RackPropertiesTabViewModel _propertiesTab;

        public RackBomItemsTabViewModel ItemsTab
        {
            get
            {
                if (_itemsTab != null) return _itemsTab;
                _itemsTab = new RackBomItemsTabViewModel(
                    variables => (RackBomItems.ContextOf(_openedRackId ?? string.Empty, RackEmbedDocument.KindPickTower, () => RackItemSource.Of(_shown, PreviewCatalog), variables,
                        out var error), error), BomPieces.Of(PreviewCatalog), () => IsNewTower);
                if (IsNewTower) _itemsTab.Load(null, _variables); // made when it is first looked at: the variables may have been read before
                _itemsTab.Changed += RaiseHead;
                return _itemsTab;
            }
        }

        public RackPropertiesTabViewModel PropertiesTab
        {
            get
            {
                if (_propertiesTab != null) return _propertiesTab;
                _propertiesTab = new RackPropertiesTabViewModel();
                _propertiesTab.Load(NewProperties());
                _propertiesTab.Changed += RaiseHead;
                return _propertiesTab;
            }
        }

        private bool TabsDirty => _itemsTab?.IsDirty == true || _propertiesTab?.IsDirty == true;

        // Every view carries the items with the tower: a wrong one stops any write.
        private string ItemsRefusal => _itemsTab?.HasProblems == true ? _itemsTab.BlockedText : null;

        // The properties go with «Actualizar» and with the insertion of a new tower; «Insertar vista…» writes none.
        private string PropertiesRefusal => _propertiesTab?.HasProblems == true ? _propertiesTab.BlockedText : null;

        /// <summary>What a write puts in the items of the tower; null when it leaves them as they are.</summary>
        internal RackBomItemsWrite ItemsWrite() => _itemsTab?.BuildWrite(IsNewTower, over: DrawingChange.IsChanged);

        /// <summary>What a write puts in the properties of the tower; null when the tab writes nothing.</summary>
        internal RackPropertiesWrite PropertiesWrite() => _propertiesTab?.BuildWrite();

        // A tower that is not in the drawing starts with none of them, and with the variables of text of the drawing the page last read.
        private void NewTabs()
        {
            _itemsTab?.Load(null, _variables);
            _propertiesTab?.Load(NewProperties());
        }

        private RackPropertiesRead NewProperties() => RackPropertiesRules.ForNewRack() with { Texts = _variables == null ? PropertyTexts.Unknown : ProjectVariableTexts.Of(_variables) };

        // A tower of the drawing opened, with what the read brought.
        private void LoadTabs(PickTowerDesignRead read)
        {
            ItemsTab.Load(read.BomItems, read.Variables);
            PropertiesTab.Load(read.Properties);
        }

        // «Descartar» of a tower of the drawing.
        private void ResetTabs()
        {
            _itemsTab?.Reset();
            _propertiesTab?.Reset();
        }

        // «Copiar como nueva»: the copy keeps the rows of both, as rows of its own that are not in the drawing.
        private void CopyTabs()
        {
            _itemsTab?.Take(_itemsTab.Photo(), _variables);
            if (_propertiesTab == null) return;
            var rows = _propertiesTab.CopiedRows();
            _propertiesTab.Load(NewProperties());
            _propertiesTab.TakeRows(rows);
        }

        // The variables of the drawing were read: the formulas are counted with them, and the properties offer the ones of text.
        private void TabsTakeVariables(ProjectVariablesReadResult registry)
        {
            _itemsTab?.TakeVariables(registry);
            var texts = ProjectVariableTexts.Of(registry);
            if (texts.IsKnown) _propertiesTab?.TakeTexts(texts);
        }

        // While a request waits nothing is written in them: what it answers is what they go on from.
        private void LockTabs()
        {
            _itemsTab?.Lock(_request.HasValue);
            _propertiesTab?.Lock(_request.HasValue);
        }
    }
}
