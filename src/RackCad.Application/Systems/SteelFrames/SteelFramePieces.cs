using System;
using System.Collections.Generic;
using System.Linq;
using RackCad.Application.StructuralSections;
using RackCad.Application.Systems.SteelBeams;
using RackCad.Application.Systems.SteelColumns;
using RackCad.Domain.Systems.SteelBeams;
using RackCad.Domain.Systems.SteelColumns;

namespace RackCad.Application.Systems.SteelFrames
{
    /// <summary>A line of what a piece has, and how many there are.</summary>
    public sealed record SteelFrameLine(string Text, int Count)
    {
        /// <summary>«Placa de extremo…», «Atiesador…, 4 piezas».</summary>
        public string Said => Count > 1 ? Text + ", " + Count + " piezas" : Text;
    }

    /// <summary>What a proposal puts on a piece, and what it takes from it.</summary>
    public sealed record SteelFrameChange(IReadOnlyList<SteelFrameLine> Added, IReadOnlyList<SteelFrameLine> Removed)
    {
        /// <summary>The same pieces in another place.</summary>
        public IReadOnlyList<SteelFrameLine> Moved { get; init; } = Array.Empty<SteelFrameLine>();

        public bool IsEmpty => Added.Count == 0 && Removed.Count == 0 && Moved.Count == 0;
    }

    /// <summary>I-88 (ADR-0087, D-82): what the pieces of a frame have, in the words of their BOM, and what a proposal changes of them.</summary>
    public static class SteelFramePieces
    {
        private static string Inches(double value) => SteelBeamNumbers.Inches(Math.Round(value * 16) / 16);

        private static string Holes(int count, double diameter) => count + (count == 1 ? " barreno Ø " : " barrenos Ø ") + SteelBeamNumbers.Inches(diameter);

        private static IReadOnlyList<SteelFrameLine> Lines(IEnumerable<string> texts) => texts.GroupBy(text => text).Select(same => new SteelFrameLine(same.Key, same.Count())).ToArray();

        private static string TextOf((string Category, string Description, double Length) piece) => piece.Description + (piece.Length > 0 ? ", de " + Inches(piece.Length) : string.Empty);

        // ------------------------------------------------------------------ a column

        /// <summary>What a column has for its beams: its plates, its angles and its stiffeners, and the holes of its section; not its base.</summary>
        public static IReadOnlyList<SteelFrameLine> OfColumn(SteelFramePlacedSide side) => Lines(ColumnTexts(side));

        private static IEnumerable<string> ColumnTexts(SteelFramePlacedSide side)
        {
            var parts = side.OwnParts;
            var content = parts.Column.Content;
            var bare = parts.Column with { Content = content with { Base = null, Gussets = content.Gussets.Where(gusset => gusset.IsAtTop).ToArray() } };
            foreach (var piece in SteelColumnBom.PiecesOf(side.PartsOf(bare))) yield return TextOf(piece);
            foreach (var arrival in parts.Arrivals.Where(one => one.Holes.Count > 0))
            {
                var (first, last) = (arrival.Top - arrival.Holes.Max(hole => hole.Y), arrival.Top - arrival.Holes.Min(hole => hole.Y));
                var gage = arrival.Holes.Max(hole => hole.Across) - arrival.Holes.Min(hole => hole.Across);
                yield return SteelColumnSection.Capital(Holes(arrival.Holes.Count, arrival.Holes[0].Width)) + " en su " + arrival.Room.Name + (gage > 1e-6 ? ", gramil " + Inches(gage) : string.Empty)
                    + (first < -1e-6 ? ", desde " + Inches(-first) + " arriba de la viga hasta " + Inches(last) + " abajo de su borde de arriba"
                        : (last > first + 1e-6 ? ", de " + Inches(first) + " a " + Inches(last) : ", a " + Inches(first)) + " abajo del borde de arriba de la viga");
            }

            foreach (var group in parts.GroupHoles.GroupBy(hole => hole.Group))
            {
                var one = content.HoleGroups[group.Key];
                yield return SteelColumnSection.Capital(Holes(group.Count(), one.Diameter)) + " en su " + group.First().Hole.Room.Name + ", a " + Inches(one.At) + (one.From == SteelColumnFrom.Bottom ? " de abajo" : " de arriba");
            }
        }

        /// <summary>What a column has at its bottom, in a few words.</summary>
        public static string BottomOf(SteelFramePlacedSide side)
        {
            var (parts, content) = (side.OwnParts, side.Side.Column);
            if (content.Base is not { } plate) return "Nada: va soldada a otra pieza";
            return "Placa base de " + SteelColumnBom.TextOf(plate.Thickness, plate.Width, plate.Depth) + ", para " + Many(parts.Anchors.Count, "ancla", "anclas") + " de " + SteelBeamNumbers.Inches(plate.AnchorDiameter)
                + Gussets(parts, isAtTop: false);
        }

        /// <summary>And at its top.</summary>
        public static string TopOf(SteelFramePlacedSide side)
        {
            var (parts, content) = (side.OwnParts, side.Side.Column);
            if (content.Cap is not { } cap) return "Nada: el perfil termina así";
            return "Tapa de " + SteelColumnBom.TextOf(cap.Thickness, cap.Width, cap.Depth) + (cap.Holes != null ? ", con " + Many(parts.CapHoles.Count, "barreno", "barrenos") : string.Empty) + Gussets(parts, isAtTop: true);
        }

        private static string Gussets(SteelColumnParts parts, bool isAtTop) =>
            parts.Gussets.Count(one => parts.Column.Content.Gussets[one.Group].IsAtTop == isAtTop) is var count && count > 0 ? " y " + Many(count, "cartabón", "cartabones") : string.Empty;

        private static string Many(int count, string one, string many) => count + " " + (count == 1 ? one : many);

        // ------------------------------------------------------------------ a beam

        /// <summary>What the beam has at a tip.</summary>
        public static IReadOnlyList<SteelFrameLine> OfBeam(SteelFrameParts parts, bool isRight, StructuralSectionCatalog catalog)
        {
            var (beam, end) = (parts.Beam, SteelFrameEnds.Take(parts.Beam, isRight, parts.SideAt(isRight).IsOver));
            var alone = SteelBeamParts.Of(beam.Beam with { Content = beam.Beam.Content with { Left = end.End, Right = SteelBeamEnd.Nothing, Gussets = end.Gussets, HoleGroups = end.Holes, Stiffeners = end.Stiffeners } }, catalog);
            return Lines(BeamTexts(alone));
        }

        private static IEnumerable<string> BeamTexts(SteelBeamParts beam)
        {
            foreach (var piece in SteelBeamBom.PiecesOf(beam)) yield return TextOf(piece);
            foreach (var group in beam.Beam.Content.HoleGroups)
            {
                var (rows, columns) = (group.Rows, group.Columns);
                var where = group.Place switch { SteelBeamHolePlace.Web => "su alma", SteelBeamHolePlace.TopFlange => "su " + beam.Section.FlangeName(true), SteelBeamHolePlace.BottomFlange => "su " + beam.Section.FlangeName(false), _ => "sus dos patines" };
                yield return SteelColumnSection.Capital(Holes(rows * columns * group.Count * (group.Place == SteelBeamHolePlace.BothFlanges ? 2 : 1), group.Diameter)) + " en " + where
                    + (rows > 1 ? (group.Place == SteelBeamHolePlace.Web ? ", cada " : ", gramil ") + Inches(group.RowSpacing) : string.Empty) + (columns > 1 ? ", " + columns + " a lo largo cada " + Inches(group.ColumnSpacing) : string.Empty)
                    + (group.Place == SteelBeamHolePlace.Web && group.Top is double top ? ", el primero a " + Inches(top) + " de arriba" : string.Empty)
                    + ", a " + Inches(Math.Abs(group.At)) + (group.From == SteelBeamFrom.Center ? " del centro" : " de la punta");
            }
        }

        // ------------------------------------------------------------------ what changes

        /// <summary>What a piece may be from where it was and be said, and drawn, as one that did not move: some beams are three hundredths thicker than others.</summary>
        internal const double Still = 1.0 / 16;

        /// <summary>What a column has in the frame after that it did not have before, and the other way around.</summary>
        public static SteelFrameChange ColumnChange(SteelFramePlacedSide before, SteelFramePlacedSide after)
        {
            var change = Change(ColumnTexts(before), ColumnTexts(after));
            // The stiffeners go where the beam pushes: they are the ones that may stay and change of height.
            var had = before.OwnParts.Stiffeners.Select(one => one.Y).ToList();
            bool Stays(double at)
            {
                var same = had.FindIndex(one => Math.Abs(one - at) <= Still);
                if (same >= 0) had.RemoveAt(same);
                return same >= 0;
            }

            var moved = after.OwnParts.Stiffeners.Count(one => !Stays(one.Y));
            var others = change.Added.Where(line => line.Text.StartsWith(SteelColumnBom.Stiffener, StringComparison.Ordinal)).Sum(line => line.Count);
            return moved > others ? change with { Moved = new[] { new SteelFrameLine(Many(moved - others, "atiesador cambia", "atiesadores cambian") + " de altura", 1) } } : change;
        }

        /// <summary>The same of the beam; with <paramref name="isEach"/> both of its tips changed in the same way, and it is said of one.</summary>
        public static SteelFrameChange BeamChange(SteelFrameParts before, SteelFrameParts after, bool isEach = false)
        {
            var change = Change(BeamTexts(before.Beam), BeamTexts(after.Beam));
            IReadOnlyList<SteelFrameLine> Half(IReadOnlyList<SteelFrameLine> lines) => lines.Select(line => line with { Count = line.Count / 2 }).ToArray();
            return isEach && change.Added.Concat(change.Removed).All(line => line.Count % 2 == 0) ? new SteelFrameChange(Half(change.Added), Half(change.Removed)) : change;
        }

        private static SteelFrameChange Change(IEnumerable<string> before, IEnumerable<string> after)
        {
            var (one, other) = (before.ToList(), after.ToList());
            foreach (var text in one.ToArray())
                if (other.Remove(text)) one.Remove(text);
            return new SteelFrameChange(Lines(other), Lines(one));
        }
    }
}
