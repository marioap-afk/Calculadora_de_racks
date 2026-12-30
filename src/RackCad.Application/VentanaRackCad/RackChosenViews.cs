using System;
using System.Collections.Generic;
using System.Linq;
using RackCad.Application.Persistence;

namespace RackCad.Application.VentanaRackCad
{
    /// <summary>
    /// The view of a rack that a request of the window is about (I-95, G7): the block definition the user clicked, by its handle. A write carries also
    /// the <paramref name="Stamp"/> of that view when its editor opened, so a view that changed since is never the base of a write.
    /// </summary>
    public sealed record RackChosenView(long RequestId, string View, string Stamp = null);

    /// <summary>The read of that request opened the design of <paramref name="View"/>, and the other views of the rack do not have the same one.</summary>
    public sealed record RackViewsDiffer(long RequestId, string RackId, string View, string Stamp);

    /// <summary>
    /// I-95 (G7): the door of a rack whose views do not carry the same design. The window says which view a request is about BEFORE it asks for the read
    /// or the write of that number; without it the door refuses such a rack, as it always did. Reading changes nothing in the drawing.
    /// </summary>
    public interface IRackCadChosenViewPort
    {
        void ChooseView(RackChosenView view);

        /// <summary>Before the answer of a read that opened one view of a rack whose views differ.</summary>
        event Action<RackViewsDiffer> ViewsDiffer;
    }

    /// <summary>Which view of a rack is the base of a request when <see cref="RackSiblingDesigns"/> says that its views do not coincide. Pure.</summary>
    public static class RackChosenViews
    {
        public const string GoneText = "La vista elegida ya no es de este rack: haz clic en el dibujo en la vista que quieras conservar.";

        public const string ChangedText = "La vista desde la que se abrió el editor cambió en el dibujo: no se escribió nada. Pulsa «Volver a leer del dibujo».";

        public const string KindsText = "Las vistas de este rack son de sistemas distintos: no se abre ni se escribe.";

        /// <summary>The index of the chosen view in <paramref name="views"/>, or -1 with the reason.</summary>
        public static (int Index, string Refusal) Decide(RackSiblingDesignsVerdict verdict, IReadOnlyList<RackSiblingView> views, RackChosenView chosen)
        {
            if (verdict == null) throw new ArgumentNullException(nameof(verdict));
            if (verdict.Coincide) return (0, null);
            if (views == null || string.IsNullOrWhiteSpace(chosen?.View)) return (-1, verdict.Reason);

            // A write goes to every view, so one of another system is never written over.
            if (views.Select(view => (view?.Envelope?.Kind ?? string.Empty).Trim()).Distinct(StringComparer.OrdinalIgnoreCase).Count() != 1) return (-1, KindsText);
            for (var i = 0; i < views.Count; i++)
            {
                if (!string.Equals(views[i].SourceIdentity, chosen.View, StringComparison.OrdinalIgnoreCase)) continue;
                return chosen.Stamp != null && !string.Equals(chosen.Stamp, StampOf(views[i].Envelope), StringComparison.Ordinal) ? (-1, ChangedText) : (i, null);
            }

            return (-1, GoneText);
        }

        /// <summary>What a view holds of the rack: its name and its design, as they are stored.</summary>
        public static string StampOf(RackEmbedDocument envelope) => (envelope?.Name ?? string.Empty) + "\n" + (envelope?.Design ?? string.Empty);
    }
}
