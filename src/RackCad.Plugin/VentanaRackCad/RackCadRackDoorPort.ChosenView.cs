using System;
using System.Collections.Generic;
using Autodesk.AutoCAD.DatabaseServices;
using RackCad.Application.Persistence;
using RackCad.Application.VentanaRackCad;

namespace RackCad.Plugin.VentanaRackCad
{
    /// <summary>
    /// I-95 (G7): the view the user clicked, for a rack whose views do not carry the same design (<see cref="RackChosenViews"/>). The commands read and
    /// write from the first block they found; when the rule admits the chosen view, it goes first and the rest of the command is the one of always.
    /// «Insertar vista…» never carries a chosen view, so it keeps refusing such a rack.
    /// </summary>
    public sealed partial class RackCadRackDoorPort : IRackCadChosenViewPort
    {
        private static RackChosenView _chosenView;

        public event Action<RackViewsDiffer> ViewsDiffer;

        public void ChooseView(RackChosenView view) => _chosenView = view;

        /// <summary>
        /// The views of the rack do not coincide: true when the request was made for one of them, which is then <c>blocks[0]</c>; false with the reason
        /// in <paramref name="siblings"/>. A read tells the window that the others differ.
        /// </summary>
        internal static bool TakesTheChosenView(long requestId, string rackId, ref RackSiblingDesignsVerdict siblings, List<(ObjectId BlockId, RackEmbedDocument Embed)> blocks)
        {
            var chosen = _chosenView?.RequestId == requestId ? _chosenView : null;
            _chosenView = null;
            var views = new List<RackSiblingView>(blocks.Count);
            foreach (var (blockId, embed) in blocks) views.Add(new RackSiblingView(blockId.Handle.ToString(), embed));

            var (index, refusal) = RackChosenViews.Decide(siblings, views, chosen);
            if (index < 0)
            {
                siblings = siblings with { Reason = refusal };
                return false;
            }

            var first = blocks[index];
            blocks.RemoveAt(index);
            blocks.Insert(0, first);
            if (chosen.Stamp == null)
                Raise(() => Current?.ViewsDiffer?.Invoke(new RackViewsDiffer(requestId, rackId, chosen.View, RackChosenViews.StampOf(first.Embed))));
            return true;
        }
    }
}
