using System;
using System.Collections.Generic;
using System.Linq;
using RackCad.Domain.Systems.PickTower;

namespace RackCad.Application.Systems.PickTower
{
    /// <summary>I-79 (Lote 3): what a piece of the structure of the tower is. Appended values only: the order is the one of the list of pieces.</summary>
    public enum PickTowerPieceKind
    {
        PickHeader,
        EdgePost,
        TunnelBeam,
        BeamHeader,
        Separator,
    }

    /// <summary>
    /// I-79 (Lote 3): one piece of the structure as the lateral draws it: what it is, its size in the lateral (<see cref="Width"/> along the depth
    /// of the tower, <see cref="Height"/> up) and the lower left corner of its box in the lateral. Its block is <see cref="BlockName"/>: the drawing
    /// or the library may have it; when neither has it the Plugin creates it with the provisional geometry of
    /// <see cref="PickTowerProvisionalBlocks"/> (decision D-18). The size is in the name, so a piece of another size is another block.
    /// </summary>
    public sealed record PickTowerPiece(PickTowerPieceKind Kind, double Width, double Height, PickTowerPoint Corner)
    {
        public string BlockName => PickTowerProvisionalBlocks.NameOf(Kind, Width, Height);
    }

    /// <summary>
    /// I-79 (Lote 3): the headers of one block of lanes in a line of headers: how many, and the length of the separator after each one (the last
    /// one meets the post at the edge of the tunnel).
    /// </summary>
    public sealed record PickTowerBlockFrames(int Headers, double Separator)
    {
        public static PickTowerBlockFrames None { get; } = new PickTowerBlockFrames(0, 0);
    }

    /// <summary>
    /// I-79 (Lote 3): one row of the list of pieces of the tower: the piece and its size as the quotes write them, how many go in a line of
    /// headers, the lines of the tower and the total.
    /// </summary>
    public sealed record PickTowerPieceCount(PickTowerPieceKind Kind, string Name, string Size, int PerLine, int Lines)
    {
        public long Total => (long)PerLine * Lines;
    }

    /// <summary>
    /// I-79 (Lote 3, decisions D-17 to D-22): the structure of a line of headers of the tower, as the drawings reviewed build it, and the list of
    /// its pieces. Each block of lanes: from its outer face towards the tunnel, pick headers with a separator after each one, and a post at the
    /// edge of the tunnel. Over the tunnel: its beam from edge to edge and, on the beam, headers with a separator before, between and after them.
    /// A separator goes just under every level that crosses it: in the blocks every level, over the tunnel the levels above the beam. The number
    /// of headers is the one whose separator is closest to the one of the drawings (47" in the blocks, 39" over the tunnel), never under 12". The
    /// headers and the posts are as tall as the posts of Lote 1; the headers over the beam, from the top of the beam to that height. Every line of
    /// headers is the same, and the tower has one more line than fronts.
    /// </summary>
    public sealed record PickTowerStructure(
        PickTowerSection Section,
        double Height,
        PickTowerBlockFrames Left,
        PickTowerBlockFrames Right,
        int BeamHeaders,
        double BeamSeparator,
        IReadOnlyList<PickTowerPiece> Pieces,
        IReadOnlyList<PickTowerPieceCount> Counts)
    {
        /// <summary>The width of the post at each edge of the tunnel (inches): the channel CPS 4 of the drawings.</summary>
        public const double EdgePostWidth = 4;

        /// <summary>The separator of the drawings in the blocks (inches).</summary>
        public const double BlockSeparatorTarget = 47;

        /// <summary>The separator of the drawings over the tunnel (inches).</summary>
        public const double BeamSeparatorTarget = 39;

        /// <summary>The shortest separator (inches): headers closer than that are not built.</summary>
        public const double MinimumSeparator = 12;

        /// <summary>The height a separator takes in the lateral (inches): a channel of 2".</summary>
        public const double SeparatorHeight = 2;

        /// <summary>The most headers one block or the tunnel takes: far above any tower, it keeps the count finite.</summary>
        public const int MaxHeaders = 200;

        private const double Tolerance = 1e-9;

        /// <summary>The lines of headers of the tower: one more than its fronts.</summary>
        public int Lines => Section.Fronts + 1;

        /// <summary>The structure of a valid section (no error of <see cref="PickTowerRules"/>).</summary>
        public static PickTowerStructure Of(PickTowerSection section)
        {
            if (section == null) throw new ArgumentNullException(nameof(section));
            if (!PickTowerRules.IsValid(section)) throw new ArgumentException("El corte tiene errores: no se calcula la estructura.", nameof(section));

            var height = PickTowerSchematicBuilder.PostHeight(section);
            var levels = section.LevelsOrEmpty;
            var every = levels.Select(level => level.Elevation).ToList();
            var above = levels.Where(level => !PickTowerRules.IsUnderTunnelBeam(section, level)).Select(level => level.Elevation).ToList();

            var left = FramesOf(section.LeftBlockDepth, section.HeaderDepth);
            var right = FramesOf(section.RightBlockDepth, section.HeaderDepth);
            var pieces = new List<PickTowerPiece>();
            AddBlock(pieces, section, left, height, every, fromLeft: true);
            AddBlock(pieces, section, right, height, every, fromLeft: false);
            AddEdgePosts(pieces, section, height);

            if (section.TunnelBeamDepth > 0)
                pieces.Add(new PickTowerPiece(PickTowerPieceKind.TunnelBeam, section.TunnelWidth, section.TunnelBeamDepth,
                    new PickTowerPoint(section.LeftBlockDepth, section.TunnelClearHeight)));

            var (beamHeaders, beamSeparator) = BeamFramesOf(section);
            if (beamHeaders > 0)
            {
                var beamHeaderHeight = height - section.TunnelTop;
                var x = section.LeftBlockDepth;
                for (var j = 0; j <= beamHeaders; j++)
                {
                    foreach (var elevation in above) pieces.Add(Separator(beamSeparator, x, elevation));
                    x += beamSeparator;
                    if (j == beamHeaders) break;
                    pieces.Add(new PickTowerPiece(PickTowerPieceKind.BeamHeader, section.BeamHeaderDepth, beamHeaderHeight, new PickTowerPoint(x, section.TunnelTop)));
                    x += section.BeamHeaderDepth;
                }
            }

            return new PickTowerStructure(section, height, left, right, beamHeaders, beamSeparator, pieces, CountsOf(section, pieces));
        }

        /// <summary>
        /// The headers of a block <paramref name="depth"/> deep, with headers <paramref name="headerDepth"/> deep and the post at the edge of the
        /// tunnel: the number whose separator is closest to 47" without going under 12"; none when not even one fits.
        /// </summary>
        public static PickTowerBlockFrames FramesOf(double depth, double headerDepth)
        {
            var (count, separator) = Spread(depth - EdgePostWidth, headerDepth, BlockSeparatorTarget, outerGaps: false);
            return count == 0 ? PickTowerBlockFrames.None : new PickTowerBlockFrames(count, separator);
        }

        /// <summary>
        /// The headers over the beam of a section and their separator: none when the tunnel has no beam, when no level goes above the beam, when
        /// the posts end at the beam, or when not even one header with a separator of 12" at each side fits over the tunnel.
        /// </summary>
        public static (int Headers, double Separator) BeamFramesOf(PickTowerSection section)
        {
            if (section == null || !(section.TunnelBeamDepth > 0)) return (0, 0);
            var levels = section.LevelsOrEmpty;
            if (!levels.Any(level => level != null && !PickTowerRules.IsUnderTunnelBeam(section, level))) return (0, 0);
            if (!(PickTowerSchematicBuilder.PostHeight(section) - section.TunnelTop > Tolerance)) return (0, 0);
            return Spread(section.TunnelWidth, section.BeamHeaderDepth, BeamSeparatorTarget, outerGaps: true);
        }

        // n headers of width w in a room, with n separators after them (a block: the last one meets the post) or n + 1 around them (over the
        // tunnel); the n whose separator is closest to the target, never under the minimum. The first n that comes closest wins a tie.
        private static (int Count, double Separator) Spread(double room, double width, double target, bool outerGaps)
        {
            var best = (Count: 0, Separator: 0.0);
            if (!(room > 0) || !(width > 0) || double.IsInfinity(room) || double.IsInfinity(width)) return best;
            var bestMiss = double.MaxValue;
            for (var n = 1; n <= MaxHeaders && n * width < room; n++)
            {
                var gaps = outerGaps ? n + 1 : n;
                var separator = (room - n * width) / gaps;
                if (separator < MinimumSeparator - Tolerance) break;
                var miss = Math.Abs(separator - target);
                if (miss < bestMiss - Tolerance)
                {
                    bestMiss = miss;
                    best = (n, separator);
                }
            }

            return best;
        }

        // A block: from its outer face towards the tunnel, header, separator, header, separator… up to the post at the edge of the tunnel.
        private static void AddBlock(List<PickTowerPiece> pieces, PickTowerSection section, PickTowerBlockFrames frames, double height,
            IReadOnlyList<double> levels, bool fromLeft)
        {
            var header = section.HeaderDepth;
            var separator = frames.Separator;
            double CornerOf(double distance, double width) => fromLeft ? distance : section.TotalDepth - distance - width;

            var at = 0.0;
            for (var i = 0; i < frames.Headers; i++)
            {
                pieces.Add(new PickTowerPiece(PickTowerPieceKind.PickHeader, header, height, new PickTowerPoint(CornerOf(at, header), 0)));
                at += header;
                foreach (var elevation in levels) pieces.Add(Separator(separator, CornerOf(at, separator), elevation));
                at += separator;
            }
        }

        // The posts at the two edges of the tunnel, inside their blocks; a block shallower than a post gets a post as wide as the block, and a side
        // with no block gets its post inside the tunnel, at the face of the tower, as the posts of Lote 1.
        private static void AddEdgePosts(List<PickTowerPiece> pieces, PickTowerSection section, double height)
        {
            var left = section.LeftBlockDepth;
            var tunnel = section.TunnelWidth;
            var right = section.RightBlockDepth;
            var leftWidth = Math.Min(EdgePostWidth, left > 0 ? left : tunnel);
            pieces.Add(new PickTowerPiece(PickTowerPieceKind.EdgePost, leftWidth, height, new PickTowerPoint(left > 0 ? left - leftWidth : 0, 0)));
            var rightWidth = Math.Min(EdgePostWidth, right > 0 ? right : tunnel);
            pieces.Add(new PickTowerPiece(PickTowerPieceKind.EdgePost, rightWidth, height,
                new PickTowerPoint(right > 0 ? left + tunnel : section.TotalDepth - rightWidth, 0)));
        }

        // A separator just under a level: its top at the elevation of the level.
        private static PickTowerPiece Separator(double length, double x, double elevation) =>
            new PickTowerPiece(PickTowerPieceKind.Separator, length, SeparatorHeight, new PickTowerPoint(x, elevation - SeparatorHeight));

        private static IReadOnlyList<PickTowerPieceCount> CountsOf(PickTowerSection section, IReadOnlyList<PickTowerPiece> pieces) =>
            pieces
                .GroupBy(piece => piece.BlockName, StringComparer.Ordinal)
                .Select(group => group.First())
                .OrderBy(piece => piece.Kind)
                .ThenBy(piece => piece.Width)
                .ThenBy(piece => piece.Height)
                .Select(piece => new PickTowerPieceCount(piece.Kind, NameOf(piece.Kind), SizeOf(piece),
                    pieces.Count(p => string.Equals(p.BlockName, piece.BlockName, StringComparison.Ordinal)), section.Fronts + 1))
                .ToList();

        /// <summary>The name of a piece in the list of pieces.</summary>
        public static string NameOf(PickTowerPieceKind kind) => kind switch
        {
            PickTowerPieceKind.PickHeader => "Cabecera para pickeo",
            PickTowerPieceKind.EdgePost => "Poste de orilla del túnel",
            PickTowerPieceKind.TunnelBeam => "Viga del túnel",
            PickTowerPieceKind.BeamHeader => "Cabecera sobre viga",
            _ => "Separador de cabecera",
        };

        /// <summary>
        /// The size of a piece as the quotes write it: a header, depth × height (50" × 305"); a post, its height; the beam, depth × length; a
        /// separator, its length.
        /// </summary>
        public static string SizeOf(PickTowerPiece piece) => piece.Kind switch
        {
            PickTowerPieceKind.PickHeader or PickTowerPieceKind.BeamHeader => PickTowerNumbers.Inches(piece.Width) + " × " + PickTowerNumbers.Inches(piece.Height),
            PickTowerPieceKind.EdgePost => PickTowerNumbers.Inches(piece.Height),
            PickTowerPieceKind.TunnelBeam => PickTowerNumbers.Inches(piece.Height) + " × " + PickTowerNumbers.Inches(piece.Width),
            _ => PickTowerNumbers.Inches(piece.Width),
        };
    }
}
