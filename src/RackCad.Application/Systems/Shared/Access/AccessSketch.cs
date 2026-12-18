using System;
using System.Collections.Generic;
using System.Linq;

namespace RackCad.Application.Systems.Shared.Access
{
    /// <summary>
    /// I-78 Lote 2: what a line of a sketch of accesses is. The edge of the floor, the structure, the barandal and the accesses go to layer
    /// 0 «por bloque»; the joints of the panels are thin lines of the same layer; the texts, the arrows and the dimension lines are annotation.
    /// </summary>
    public enum AccessSketchRole
    {
        Outline,
        Structure,
        Joint,
        Guardrail,
        Access,
        Arrow,
        Dimension,
    }

    /// <summary>I-78 Lote 2: where a text of a sketch hangs from its point.</summary>
    public enum AccessTextAlign
    {
        Left,
        Center,
        Right,
    }

    /// <summary>I-78 Lote 2: a point of a sketch, in inches.</summary>
    public readonly record struct AccessPoint(double X, double Y)
    {
        public AccessPoint Plus(double dx, double dy) => new AccessPoint(X + dx, Y + dy);
    }

    /// <summary>I-78 Lote 2: one polyline of a sketch.</summary>
    public sealed record AccessCurve(AccessSketchRole Role, IReadOnlyList<AccessPoint> Points, bool IsClosed)
    {
        public static AccessCurve Line(AccessSketchRole role, AccessPoint from, AccessPoint to) => new AccessCurve(role, new[] { from, to }, false);

        /// <summary>A closed rectangle from two opposite corners.</summary>
        public static AccessCurve Box(AccessSketchRole role, double x0, double y0, double x1, double y1) =>
            new AccessCurve(role, new[] { new AccessPoint(x0, y0), new AccessPoint(x1, y0), new AccessPoint(x1, y1), new AccessPoint(x0, y1) }, true);
    }

    /// <summary>I-78 Lote 2: one text of a sketch; <see cref="Position"/> is its alignment point, centered vertically.</summary>
    public sealed record AccessText(AccessPoint Position, double Height, string Text, AccessTextAlign Align, double RotationDegrees = 0);

    /// <summary>
    /// I-78 Lote 2: a block a sketch places, by the name of the catalogue (<c>pieza_VISTA</c>, as <c>PARRILLA_GENERICA_PLANTA</c>), with the
    /// geometry that stands in for it while nobody has drawn it. A drawing that already has a block of that name keeps its own: the
    /// provisional geometry only defines it when it is missing, so the Owner draws it once and every insertion takes it, with no code.
    /// </summary>
    public sealed record AccessBlockDefinition(string Name, string Description, IReadOnlyList<AccessCurve> ProvisionalCurves);

    /// <summary>I-78 Lote 2: a reference to a block of a sketch: where its origin goes, its rotation and its scale along its own X and Y.</summary>
    public sealed record AccessBlockPlacement(string BlockName, AccessPoint Insertion, double RotationDegrees = 0, double ScaleX = 1, double ScaleY = 1)
    {
        /// <summary>A point of the block's own geometry where this placement puts it.</summary>
        public AccessPoint Place(AccessPoint local)
        {
            var radians = RotationDegrees * Math.PI / 180.0;
            var x = local.X * ScaleX;
            var y = local.Y * ScaleY;
            return new AccessPoint(Insertion.X + x * Math.Cos(radians) - y * Math.Sin(radians), Insertion.Y + x * Math.Sin(radians) + y * Math.Cos(radians));
        }
    }

    /// <summary>
    /// I-78 Lote 2 (ADR-0072): a plan of accesses as a sketch: the polylines, the texts and the blocks a page previews and AutoCAD inserts,
    /// the very same object. A block placed here is defined by <see cref="Definitions"/> when the drawing does not have it yet.
    /// </summary>
    public sealed record AccessSketch(
        string Title,
        IReadOnlyList<AccessCurve> Curves,
        IReadOnlyList<AccessText> Texts,
        IReadOnlyList<AccessBlockPlacement> Blocks,
        IReadOnlyList<AccessBlockDefinition> Definitions)
    {
        /// <summary>The definition of a block placed by the sketch, by its name; null when the sketch does not carry it.</summary>
        public AccessBlockDefinition DefinitionOf(string name) =>
            Definitions.FirstOrDefault(d => string.Equals(d.Name, name, StringComparison.OrdinalIgnoreCase));

        /// <summary>Every curve the sketch shows: its own and those of its blocks where they are placed (with their provisional geometry).</summary>
        public IEnumerable<AccessCurve> AllCurves()
        {
            foreach (var curve in Curves) yield return curve;
            foreach (var placement in Blocks)
            {
                var definition = DefinitionOf(placement.BlockName);
                if (definition == null) continue;
                foreach (var curve in definition.ProvisionalCurves)
                    yield return curve with { Points = curve.Points.Select(placement.Place).ToList() };
            }
        }

        /// <summary>The box that holds every curve, block and text (a text's width estimated from its length): min X, min Y, max X, max Y.</summary>
        public (double MinX, double MinY, double MaxX, double MaxY) Bounds()
        {
            double minX = double.MaxValue, minY = double.MaxValue, maxX = double.MinValue, maxY = double.MinValue;
            void Take(double x, double y)
            {
                minX = Math.Min(minX, x);
                minY = Math.Min(minY, y);
                maxX = Math.Max(maxX, x);
                maxY = Math.Max(maxY, y);
            }

            foreach (var curve in AllCurves())
                foreach (var point in curve.Points) Take(point.X, point.Y);

            foreach (var text in Texts)
            {
                var width = text.Height * 0.8 * (text.Text?.Length ?? 0);
                var left = text.Align == AccessTextAlign.Left ? text.Position.X
                    : text.Align == AccessTextAlign.Right ? text.Position.X - width
                    : text.Position.X - width / 2;
                Take(left, text.Position.Y - text.Height / 2);
                Take(left + width, text.Position.Y + text.Height / 2);
            }

            return minX == double.MaxValue ? (0, 0, 0, 0) : (minX, minY, maxX, maxY);
        }
    }
}
