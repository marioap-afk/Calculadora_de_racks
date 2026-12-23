using System.Collections.Generic;
using RackCad.Application.Bom;
using RackCad.Application.BomItems;
using RackCad.Application.Workspace;

namespace RackCad.UI.VentanaRackCad
{
    /// <summary>The calculated items of the BOM of every system that has them (I-77, ADR-0063; the Dinámico, the Push Back and the Cantilever, I-77-L02).</summary>
    public sealed partial class RackCadWindowViewModel
    {
        // The tab «Partidas del BOM» of an editor; null in a cama and in a cabecera, which have none.
        private static RackBomItemsTabViewModel ItemsTabOf(object editor)
            => editor switch
            {
                SelectiveEditorViewModel selective => selective.ItemsTab,
                DynamicEditorViewModel dynamic => dynamic.ItemsTab,
                PushBackEditorViewModel pushBack => pushBack.ItemsTab,
                CantileverEditorViewModel cantilever => cantilever.ItemsTab,
                _ => null,
            };

        // The items of a new draft: those of the draft it is a copy of, or those of the design of the library, typed in this drawing. What it
        // returns is said when the draft opens; null when there is nothing to say.
        private static string LoadDraftItems(object editor, RackCadDraftSeed seed)
        {
            var tab = ItemsTabOf(editor);
            if (seed.Edit == null) return tab.LoadFromLibrary(seed.Project?.BomItems, seed.Variables?.Registry);
            tab.Take(seed.Items, seed.Variables?.Registry);
            return null;
        }

        // The items of a design that goes to the library, with the names of their variables (ADR-0063 §1); not while one has to be corrected.
        private static (List<BomItemDocument> Items, string Error) LibraryItemsOf(RackBomItemsTabViewModel tab)
        {
            if (tab.HasProblems) return (null, "hay partidas del BOM que corregir: revísalas en «Partidas del BOM».");
            var items = BomItemsDraft.ForLibrary(tab.Draft(), tab.Context, out var error);
            return (items, error);
        }

        // The BOM of the draft of a rack with changes not written, with its items; null when there is no such draft, or it has nothing to count.
        private BomBuildResult UnwrittenBomOf(SessionId session, string rackId)
        {
            if (string.IsNullOrWhiteSpace(rackId)) return null;
            if (_pushBackDrafts.TryGetValue((session, rackId), out var entry) && !entry.Editor.IsNewRack && entry.Editor.IsDirty)
            {
                // The gate of the output (I-42, as OutputBlockedReason of the BOM of the drawing): a blocked draft, or one that cannot be
                // recomposed, has no BOM to count (review of 24adfee7, point 2).
                return entry.Editor.Draft.IsOutputBlocked || !string.IsNullOrWhiteSpace(entry.Editor.Draft.LastError) ? null : entry.Editor.DraftBom();
            }

            if (UnwrittenSelective(session, rackId) is { } selective) return DraftBomOf(selective);
            if (HasUnwrittenMezzanine(session, rackId)) return Mezzanine.DraftBom(); // I-78 L05: it has no items
            if (HasUnwrittenSteelBeam(session, rackId)) return SteelBeam.DraftBom(); // I-88: neither has it
            if (HasUnwrittenSteelColumn(session, rackId)) return SteelColumn.DraftBom(); // I-88
            if (HasUnwrittenSteelFrame(session, rackId)) return SteelFrame.DraftBom(); // I-88
            if (_dynamicDrafts.TryGetValue((session, rackId), out var dynamic) && !dynamic.Editor.IsNewRack && dynamic.Editor.IsDirty) return dynamic.Editor.DraftBom();
            return _cantileverDrafts.TryGetValue((session, rackId), out var cantilever) && !cantilever.Editor.IsNewRack && cantilever.Editor.IsDirty
                ? cantilever.Editor.DraftBom() : null;
        }
    }
}
