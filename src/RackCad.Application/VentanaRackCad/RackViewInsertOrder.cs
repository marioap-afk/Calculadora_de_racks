using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using RackCad.Application.Systems.Shared;
using RackCad.Application.Views.Placement;

namespace RackCad.Application.VentanaRackCad
{
    /// <summary>
    /// What «Insertar N vistas» of the panel hands to its editor (I-90, V11): the views chosen, in their order, and how AutoCAD places them
    /// (<see cref="Placement"/>). It is the list the editors and the window already pass along (an <see cref="IReadOnlyList{T}"/> of
    /// addresses), so no signature between the panel and the window changes; the window reads the mode with <see cref="PlacementOf"/> and
    /// writes it, explicitly, in the request of the door. A list that is not an order (the classic editor, a test) is placed by hand, as
    /// before.
    /// </summary>
    public sealed class RackViewInsertOrder : IReadOnlyList<RackViewAddress>
    {
        private readonly IReadOnlyList<RackViewAddress> _views;

        public RackViewInsertOrder(IEnumerable<RackViewAddress> views, RackViewPlacementMode placement)
        {
            _views = (views ?? throw new ArgumentNullException(nameof(views))).ToList();
            Placement = placement;
        }

        /// <summary>How AutoCAD places the views: by hand, a point each (the default), or the first by hand and the rest in a row.</summary>
        public RackViewPlacementMode Placement { get; }

        public int Count => _views.Count;

        public RackViewAddress this[int index] => _views[index];

        public IEnumerator<RackViewAddress> GetEnumerator() => _views.GetEnumerator();

        IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();

        /// <summary>
        /// The mode of the views the window got: <see cref="RackViewPlacementMode.Automatic"/> only for an order of the panel that asked it
        /// with two views or more (with one there is one point either way); every other list, and null, is <see cref="RackViewPlacementMode.Manual"/>.
        /// </summary>
        public static RackViewPlacementMode PlacementOf(IReadOnlyList<RackViewAddress> views)
            => views is RackViewInsertOrder order && order.Placement == RackViewPlacementMode.Automatic && order.Count >= 2
                ? RackViewPlacementMode.Automatic
                : RackViewPlacementMode.Manual;
    }
}
