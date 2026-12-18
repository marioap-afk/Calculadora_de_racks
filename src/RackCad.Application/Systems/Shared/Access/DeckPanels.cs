using System;
using System.Collections.Generic;

namespace RackCad.Application.Systems.Shared.Access
{
    /// <summary>
    /// I-78 Lote 2: a rectangular floor covered with panels laid in a grid from one corner: the panel length along X, its width along Y. The
    /// last column and the last row are cut to fit; a panel with any side cut is a cut panel. Where the joints go is what the drawing uses.
    /// All in inches.
    /// </summary>
    public sealed record DeckPanelLayout(
        double Length,
        double Width,
        double PanelLength,
        double PanelWidth,
        IReadOnlyList<double> JointsX,
        IReadOnlyList<double> JointsY)
    {
        /// <summary>Columns of panels along X and rows along Y.</summary>
        public int Columns => JointsX.Count + 1;

        public int Rows => JointsY.Count + 1;

        /// <summary>Every panel, whole or cut.</summary>
        public int Panels => Columns * Rows;

        /// <summary>The panels with no side cut.</summary>
        public int WholePanels => WholeAlong(Length, PanelLength) * WholeAlong(Width, PanelWidth);

        public int CutPanels => Panels - WholePanels;

        /// <summary>The area of the floor, in square inches.</summary>
        public double Area => Length * Width;

        private static int WholeAlong(double total, double panel) => (int)Math.Floor(total / panel + 1e-9);
    }

    /// <summary>I-78 Lote 2 (ADR-0072): lays out the panels of a rectangular floor. Pure.</summary>
    public static class DeckPanelDesign
    {
        /// <summary>The panels of a floor of <paramref name="length"/> × <paramref name="width"/>; null when a measure is not positive.</summary>
        public static DeckPanelLayout Lay(double length, double width, double panelLength, double panelWidth)
        {
            if (!(length > 0) || !(width > 0) || !(panelLength > 0) || !(panelWidth > 0)) return null;
            return new DeckPanelLayout(length, width, panelLength, panelWidth, Joints(length, panelLength), Joints(width, panelWidth));
        }

        /// <summary>The rules of the panels: a size that is not a positive number stops the floor.</summary>
        public static IEnumerable<AccessIssue> Check(double panelLength, double panelWidth)
        {
            if (!(panelLength > 0)) yield return AccessIssue.Error("Largo del panel: escribe una medida mayor que cero.");
            if (!(panelWidth > 0)) yield return AccessIssue.Error("Ancho del panel: escribe una medida mayor que cero.");
        }

        // A joint every panel from the start, but none at the far edge (nor less than a millimetre before it).
        private static IReadOnlyList<double> Joints(double total, double panel)
        {
            var joints = new List<double>();
            for (var i = 1; panel * i < total - AccessStandards.Tolerance; i++) joints.Add(panel * i);
            return joints;
        }
    }
}
