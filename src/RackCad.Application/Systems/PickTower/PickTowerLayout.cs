using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using RackCad.Application.Systems.Dynamic;
using RackCad.Domain.Systems.Dynamic;
using RackCad.Domain.Systems.PickTower;

namespace RackCad.Application.Systems.PickTower
{
    /// <summary>Where a header or a separator of the tower is.</summary>
    public enum PickTowerZone
    {
        /// <summary>On the floor of side A, unless a tunnel across passes there.</summary>
        SideA,

        /// <summary>On the floor of side B, unless a tunnel across passes there.</summary>
        SideB,

        /// <summary>Over the central tunnel: always on its beam.</summary>
        Tunnel,

        /// <summary>The separator that joins the two sides of a tower with no central tunnel.</summary>
        Middle,
    }

    /// <summary>One header or separator of the tower, from side A to side B.</summary>
    public sealed record PickTowerModule(int Index, bool IsHeader, double Depth, double Calculated, bool IsOwn, PickTowerZone Zone, double Start)
    {
        public double End => Start + Depth;
    }

    /// <summary>From where to where a header, a separator or a post goes in a line of posts, from the floor.</summary>
    public readonly record struct PickTowerSpan(double Base, double Top)
    {
        public double Height => Top - Base;

        /// <summary>It stands on a tunnel beam.</summary>
        public bool IsRaised => Base > 0;

        public bool Has(double elevation) => elevation >= Base - 1e-6 && elevation <= Top + 1e-6;
    }

    /// <summary>One post of a line: where it is, the module it belongs to (a loose one, to the separator after it) and how it stands.</summary>
    public readonly record struct PickTowerPost(double Position, PickTowerModule Module, PickTowerSpan Span, bool IsLoose, bool IsRight);

    /// <summary>
    /// I-79 (Lote 11): one line of posts as it stands: from where to where each module goes, in the order of <see cref="PickTowerLayout.Modules"/>. Two
    /// lines with the same <see cref="Key"/> are the same.
    /// </summary>
    public sealed record PickTowerPostLine(int Line, IReadOnlyList<PickTowerSpan> Spans, double Top, string Key);

    /// <summary>What a bed of the tower takes: how many modules from its face, its length, what its pallets need, the room there is and whether they fit.</summary>
    public readonly record struct PickTowerReach(int Modules, double Length, double Needed, double Room, bool Fits);

    /// <summary>
    /// Where what is over a tunnel starts and the free height that is left under its beam. <see cref="LoweredBy"/> is the level whose beams
    /// brought it down, by <see cref="Drop"/> inches; null when the free height is the one written.
    /// </summary>
    public readonly record struct PickTowerStand(double Base, double Clear, int? LoweredBy, double Drop);

    /// <summary>
    /// What a bed (or the pallets of the floor) takes along the tower and the elevation at each end of it. A Push Back is lowest at its face;
    /// a Dinámico is highest at the face it is loaded at. They rise the slope of every bed of RackCad.
    /// </summary>
    internal readonly record struct PickTowerStretch(double From, double To, double AtFrom, double AtTo)
    {
        private const double Least = 1e-6;

        public double Top => Math.Max(AtFrom, AtTo);

        public static PickTowerStretch Of(PickTowerLayout layout, int level, PickTowerSide side, PickTowerBedKind kind, double length)
        {
            var from = side == PickTowerSide.A ? 0 : layout.TotalDepth - length;
            if (kind == PickTowerBedKind.Floor) return new PickTowerStretch(from, from + length, 0, 0);
            var low = layout.ElevationOf(level);
            var high = low + DynamicHeaderHeightCalculator.CalculateSlope(length);
            var highAtFrom = (side == PickTowerSide.A) == (kind == PickTowerBedKind.Dynamic);
            return new PickTowerStretch(from, from + length, highAtFrom ? high : low, highAtFrom ? low : high);
        }

        /// <summary>The loads of a cell that fit in it.</summary>
        public static IEnumerable<PickTowerStretch> At(PickTowerRack rack, PickTowerLayout layout, int front, int level)
        {
            var through = PickTowerLayout.EffectiveThrough(rack, front, level);
            if (through != null)
            {
                if (layout.ReachOf(front, level, through).Fits)
                    yield return Of(layout, level, through.LoadedAtB ? PickTowerSide.B : PickTowerSide.A, PickTowerBedKind.Dynamic, layout.TotalDepth);
                yield break;
            }

            foreach (var side in new[] { PickTowerSide.A, PickTowerSide.B })
            {
                var bed = PickTowerLayout.EffectiveBed(rack, front, level, side);
                if (bed.IsEmpty || (bed.Kind == PickTowerBedKind.Floor && level > 0)) continue;
                var reach = layout.ReachOf(front, level, side, bed);
                if (reach.Fits) yield return Of(layout, level, side, bed.Kind, reach.Length);
            }
        }

        /// <summary>The least height between this one and one below it, where both are; null when no post has both.</summary>
        public double? RoomOver(PickTowerStretch below)
        {
            var from = Math.Max(From, below.From);
            var to = Math.Min(To, below.To);
            return to - from < Least ? null : Math.Min(ElevationAt(from) - below.ElevationAt(from), ElevationAt(to) - below.ElevationAt(to));
        }

        public double ElevationAt(double x) => AtFrom + (AtTo - AtFrom) * (x - From) / (To - From);
    }

    /// <summary>
    /// I-79 (Lote 7, ADR-0076): the row of headers and separators of a tower, computed once for the window, the rules, the views and the BOM.
    /// The calculated depths come from the fields of the tower; the ones written in «Avanzado» replace them one by one.
    /// </summary>
    public sealed class PickTowerLayout
    {
        /// <summary>Less than this besides the two headers over the tunnel leaves no room for them: the tunnel is crossed by two separators.</summary>
        internal const double SeparatorsOverTunnel = 60;

        /// <summary>A pallet may hang this much past the last post of its bed (inches).</summary>
        public const double ReachTolerance = 2;

        /// <summary>How much lower than its bed the connector of the end beam goes (inches).</summary>
        private const double UnderEnd = 1;

        /// <summary>How much lower than its bed an intermediate beam hangs: the engines of Dinámico and Push Back place it there.</summary>
        private const double UnderMiddle = 5.7;

        /// <summary>What stands on a tunnel comes down only when a beam would be left this much under its base: a connector is taller.</summary>
        private const double BeamTolerance = 1;

        private readonly PickTowerRack _rack;
        private readonly Dictionary<int, PickTowerPostLine> _lines = new Dictionary<int, PickTowerPostLine>();
        private readonly Dictionary<PickTowerHeaderKey, double> _heights = new Dictionary<PickTowerHeaderKey, double>();
        private (PickTowerStand Central, PickTowerStand Across)? _stands;
        private int[] _cutLines;

        private PickTowerLayout(PickTowerRack rack, IReadOnlyList<PickTowerModule> modules)
        {
            _rack = rack;
            Modules = modules;
            TotalDepth = modules.Count == 0 ? 0 : modules[modules.Count - 1].End;
            TunnelWidth = modules.Where(m => m.Zone == PickTowerZone.Tunnel).Sum(m => m.Depth);
            foreach (var own in rack.HeaderHeights ?? Array.Empty<PickTowerHeaderHeight>())
                if (own != null) _heights[own.Header] = own.Height;
        }

        public IReadOnlyList<PickTowerModule> Modules { get; }

        public double TotalDepth { get; }

        /// <summary>The real width of the central tunnel: the sum of what stands over it; 0 without a tunnel.</summary>
        public double TunnelWidth { get; }

        public static PickTowerLayout Of(PickTowerRack rack)
        {
            if (rack == null) throw new ArgumentNullException(nameof(rack));
            var plan = new List<(bool Header, double Depth, PickTowerZone Zone)>();
            void Side(int headers, PickTowerZone zone)
            {
                for (var i = 0; i < Math.Max(0, headers); i++)
                {
                    if (i > 0) plan.Add((false, rack.SeparatorDepth, zone));
                    plan.Add((true, rack.HeaderDepth, zone));
                }
            }

            Side(rack.HeadersA, PickTowerZone.SideA);
            if (!rack.HasTunnel) plan.Add((false, rack.SeparatorDepth, PickTowerZone.Middle));
            else if (rack.TunnelWidth > 2 * rack.UpperHeaderDepth + SeparatorsOverTunnel)
            {
                // Two headers on the beam, and a post between them where their inner separators meet.
                var gap = (rack.TunnelWidth - 2 * rack.UpperHeaderDepth) / 4;
                plan.Add((false, gap, PickTowerZone.Tunnel));
                plan.Add((true, rack.UpperHeaderDepth, PickTowerZone.Tunnel));
                plan.Add((false, gap, PickTowerZone.Tunnel));
                plan.Add((false, gap, PickTowerZone.Tunnel));
                plan.Add((true, rack.UpperHeaderDepth, PickTowerZone.Tunnel));
                plan.Add((false, gap, PickTowerZone.Tunnel));
            }
            else
            {
                plan.Add((false, rack.TunnelWidth / 2, PickTowerZone.Tunnel));
                plan.Add((false, rack.TunnelWidth / 2, PickTowerZone.Tunnel));
            }

            Side(rack.HeadersB, PickTowerZone.SideB);

            var own = new Dictionary<int, double>();
            foreach (var depth in rack.ModuleDepths ?? Array.Empty<PickTowerModuleDepth>())
                if (depth != null) own[depth.Index] = depth.Depth;

            var modules = new List<PickTowerModule>(plan.Count);
            var x = 0.0;
            for (var i = 0; i < plan.Count; i++)
            {
                var isOwn = own.TryGetValue(i, out var written);
                var depth = isOwn ? written : plan[i].Depth;
                modules.Add(new PickTowerModule(i, plan[i].Header, depth, plan[i].Depth, isOwn, plan[i].Zone, x));
                x += depth;
            }

            return new PickTowerLayout(rack, modules);
        }

        // ------------------------------------------------------------------ what stands on a tunnel

        /// <summary>Where what is over the central tunnel starts.</summary>
        public PickTowerStand Central => (_stands ??= Stands()).Central;

        /// <summary>Where what is over a tunnel across starts.</summary>
        public PickTowerStand Across => (_stands ??= Stands()).Across;

        /// <summary>
        /// Whether some line of posts stands over a tunnel across. One of a single front has none: its two lines go down to the floor.
        /// </summary>
        public bool HasLinesAcross => Enumerable.Range(0, (_rack.Fronts?.Count ?? 0) + 1)
            .Any(line => IsLineRaised(_rack, line, PickTowerSide.A) || IsLineRaised(_rack, line, PickTowerSide.B));

        /// <summary>The elevation a module starts at: 0 on the floor, or that of the tunnel it is over.</summary>
        public double BaseOf(PickTowerZone zone, bool raisedA, bool raisedB) =>
            !IsRaised(zone, raisedA, raisedB) ? 0 : zone == PickTowerZone.Tunnel ? Central.Base : Across.Base;

        // The posts over a tunnel hold the beams of the beds of the fronts beside them. They stand on the tunnel beam, right over its free height; a level
        // lower than that brings them down to its lowest beam, and the tunnel beam with them.
        private (PickTowerStand, PickTowerStand) Stands()
        {
            var central = (Elevation: double.PositiveInfinity, Level: 0);
            var across = central;
            for (var front = 1; front <= (_rack.Fronts?.Count ?? 0); front++)
            {
                var raisedA = IsLineRaised(_rack, front - 1, PickTowerSide.A) || IsLineRaised(_rack, front, PickTowerSide.A);
                var raisedB = IsLineRaised(_rack, front - 1, PickTowerSide.B) || IsLineRaised(_rack, front, PickTowerSide.B);
                for (var level = 1; level < _rack.LevelCount; level++)
                    if (!IsUnderTunnel(level))
                        foreach (var load in PickTowerStretch.At(_rack, this, front, level))
                            foreach (var (post, module) in Posts())
                            {
                                var zone = module.Zone;
                                if (!IsRaised(zone, raisedA, raisedB) || post < load.From - ReachTolerance || post > load.To + ReachTolerance) continue;
                                var isEnd = Math.Min(Math.Abs(post - load.From), Math.Abs(post - load.To)) <= ReachTolerance;
                                var beam = load.ElevationAt(post) - (isEnd ? UnderEnd : UnderMiddle);
                                if (zone == PickTowerZone.Tunnel && beam < central.Elevation) central = (beam, level);
                                else if (zone != PickTowerZone.Tunnel && beam < across.Elevation) across = (beam, level);
                            }
            }

            return (Stand(_rack.TunnelTop, _rack.TunnelBeam, central), Stand(_rack.CrossTunnelTop, _rack.CrossTunnelBeam, across));

            static PickTowerStand Stand(double top, double beam, (double Elevation, int Level) lowest) => lowest.Elevation < top - BeamTolerance
                ? new PickTowerStand(lowest.Elevation, lowest.Elevation - beam, lowest.Level, top - lowest.Elevation)
                : new PickTowerStand(top, top - beam, null, 0);
        }

        // Every post of a line, at the ends of the modules, with the module it belongs to; between two separators it is a loose one.
        private IEnumerable<(double Position, PickTowerModule Module)> Posts()
        {
            for (var i = 0; i <= Modules.Count; i++)
            {
                var before = i > 0 ? Modules[i - 1] : null;
                var after = i < Modules.Count ? Modules[i] : null;
                var module = after == null || before?.IsHeader == true ? before : after;
                if (module != null) yield return (after?.Start ?? TotalDepth, module);
            }
        }

        // ------------------------------------------------------------------ how high each header goes (Lote 11)

        /// <summary>Which header of a line a module is; null for a separator.</summary>
        public PickTowerHeaderKey? KeyOf(int line, PickTowerModule module)
        {
            if (module?.IsHeader != true) return null;
            var zone = module.Zone switch { PickTowerZone.SideB => PickTowerHeaderZone.B, PickTowerZone.Tunnel => PickTowerHeaderZone.Tunnel, _ => PickTowerHeaderZone.A };
            var number = Modules.Count(one => one.IsHeader && one.Zone == module.Zone
                && (zone == PickTowerHeaderZone.B ? one.Index >= module.Index : one.Index <= module.Index));
            return new PickTowerHeaderKey(line, zone, number);
        }

        /// <summary>The module a header is; null when the tower has no such header, or no such line.</summary>
        public PickTowerModule HeaderOf(PickTowerHeaderKey key) =>
            key.Line < 0 || key.Line > (_rack.Fronts?.Count ?? 0) ? null : Modules.FirstOrDefault(module => module.IsHeader && KeyOf(key.Line, module) == key);

        /// <summary>The height written for a header of a line; null when it has the one of the tower.</summary>
        public double? OwnHeight(int line, PickTowerModule module) =>
            _heights.Count > 0 && KeyOf(line, module) is { } key && _heights.TryGetValue(key, out var own) ? own : null;

        /// <summary>
        /// A line of posts as it stands. A separator goes as high as the lower of the two headers it joins, and the post between two separators, as high
        /// as them.
        /// </summary>
        public PickTowerPostLine LineOf(int line)
        {
            if (_lines.TryGetValue(line, out var known)) return known;
            var raisedA = IsLineRaised(_rack, line, PickTowerSide.A);
            var raisedB = IsLineRaised(_rack, line, PickTowerSide.B);
            double TopOf(PickTowerModule module) => OwnHeight(line, module) ?? _rack.Height;
            var spans = Modules.Select(module =>
            {
                var top = module.IsHeader ? TopOf(module)
                    : new[] { Modules.LastOrDefault(one => one.IsHeader && one.Index < module.Index), Modules.FirstOrDefault(one => one.IsHeader && one.Index > module.Index) }
                        .Where(header => header != null).Select(TopOf).DefaultIfEmpty(_rack.Height).Min();
                return new PickTowerSpan(BaseOf(module.Zone, raisedA, raisedB) - (module.Zone == PickTowerZone.Tunnel ? DropAt(line) : 0), top);
            }).ToList();
            var key = string.Join("|", spans.Select(span => Text(span.Base) + ":" + Text(span.Top)));
            return _lines[line] = new PickTowerPostLine(line, spans, spans.Select(span => span.Top).DefaultIfEmpty(_rack.Height).Max(), key);

            static string Text(double value) => Math.Round(value, 4).ToString(CultureInfo.InvariantCulture);
        }

        /// <summary>
        /// Lote 16 (ADR-0088): how much lower than the others what stands over the central tunnel starts in a line, with the steel on: its beam arrives at the web of
        /// the transfer frame of a tunnel across, under its top flange, and the headers over it go that much lower and are that much taller, so the levels stay
        /// where they are. 0 in the other lines, and with the steel off.
        /// </summary>
        public double DropAt(int line)
        {
            if (_rack.Steel is not { IsOn: true } steel || !_rack.HasTunnel || _rack.CrossTunnels == null) return 0;
            var drop = 0.0;
            for (var i = 0; i < _rack.CrossTunnels.Count; i++)
                if (_rack.CrossTunnels[i] is { } tunnel && IsLineRaised(_rack, line, tunnel.Side) && line >= tunnel.From && line + 1 <= tunnel.To
                    && steel.CrossAt(i) is { Joint: PickTowerTransferJoint.Web } cross)
                    drop = Math.Max(drop, Math.Max(0, cross.Drop));
            return drop;
        }

        /// <summary>Every post of a line, from side A to side B.</summary>
        public IEnumerable<PickTowerPost> PostsOf(int line)
        {
            var spans = LineOf(line).Spans;
            foreach (var (position, module) in Posts())
                yield return new PickTowerPost(position, module, spans[module.Index], !module.IsHeader, module.IsHeader && Math.Abs(position - module.End) < Math.Abs(position - module.Start));
        }

        /// <summary>
        /// The line of posts the cut of a front shows: the one inside its tunnel across when there is one, else the one before it. A cut draws one of the two
        /// lines of its front, so the last line of the tower is in none; it goes in when it has a height no other cut shows (Lote 11).
        /// </summary>
        public int CutLineOf(int front) => (_cutLines ??= CutLines())[front - 1];

        /// <summary>The lines of posts with other heights than every cut shows: each cut had to draw the other line of its front.</summary>
        public IEnumerable<int> LinesInNoCut
        {
            get
            {
                var shown = new HashSet<string>(CutFronts.Select(front => TopsOf(CutLineOf(front))), StringComparer.Ordinal);
                return _heights.Count == 0 ? Array.Empty<int>() : Lines.Select(line => line.Line).Where(line => !shown.Contains(TopsOf(line))).ToList();
            }
        }

        // How high the modules of a line go, whatever they stand on.
        private string TopsOf(int line) => string.Join("|", LineOf(line).Spans.Select(span => Math.Round(span.Top, 4).ToString(CultureInfo.InvariantCulture)));

        private IEnumerable<int> CutFronts => Enumerable.Range(1, _rack.Fronts?.Count ?? 0).Where(front => _rack.FrontAt(front).Use != PickTowerFrontUse.Blank);

        private int[] CutLines()
        {
            var lines = Enumerable.Range(1, _rack.Fronts?.Count ?? 0).Select(front => UsualCutLine(_rack, front)).ToArray();
            if (_heights.Count == 0) return lines;
            var fronts = CutFronts.ToList();
            var whole = Lines.ToDictionary(line => line.Line, line => line.Key + PickTowerSafetyRules.LineSignature(_rack, this, line.Line));
            // First the cuts that can turn and lose nothing; then the ones that lose only the safety of their line, which the plan shows too.
            foreach (Func<int, string> lookOf in new Func<int, string>[] { line => whole[line], line => LineOf(line).Key })
                foreach (var front in fronts)
                    if (TopsOf(Other(front)) is var tops && fronts.All(one => TopsOf(lines[one - 1]) != tops)) Turn(front, new HashSet<int>(), lookOf);
            return lines;

            int Other(int front) => lines[front - 1] == front ? front - 1 : front;

            // The cut of a front shows its other line when the one it showed is in another cut, or goes in one that can turn too.
            bool Turn(int front, ISet<int> asked, Func<int, string> lookOf)
            {
                if (!asked.Add(front)) return false;
                var mine = lookOf(lines[front - 1]);
                if (!fronts.Any(one => one != front && lookOf(lines[one - 1]) == mine) && !fronts.Any(one => one != front && lookOf(Other(one)) == mine && Turn(one, asked, lookOf))) return false;
                lines[front - 1] = Other(front);
                return true;
            }
        }

        /// <summary>The lines of posts that had a cut and lost it to show the height of another one.</summary>
        internal IEnumerable<int> LinesTurnedAway =>
            _heights.Count == 0 ? Array.Empty<int>() : CutFronts.Select(front => UsualCutLine(_rack, front)).Distinct().Except(CutFronts.Select(CutLineOf));

        /// <summary>The lines the cuts show.</summary>
        internal IEnumerable<int> CutLinesShown => CutFronts.Select(CutLineOf).Distinct();

        /// <summary>The lines of posts the tower has, with how they stand.</summary>
        public IEnumerable<PickTowerPostLine> Lines =>
            Enumerable.Range(0, (_rack.Fronts?.Count ?? 0) + 1).Where(line => LineExists(_rack, line)).Select(LineOf);

        /// <summary>The top of the highest header of the tower.</summary>
        public double Highest => Lines.Select(line => line.Top).DefaultIfEmpty(_rack.Height).Max();

        /// <summary>Whether a module stands on a tunnel beam where side A, side B or both are over a tunnel across.</summary>
        public static bool IsRaised(PickTowerZone zone, bool raisedA, bool raisedB) => zone switch
        {
            PickTowerZone.Tunnel => true,
            PickTowerZone.SideA => raisedA,
            PickTowerZone.SideB => raisedB,
            _ => raisedA || raisedB,
        };

        /// <summary>The end of the first <paramref name="count"/> modules from the face of a side, as a distance to that face.</summary>
        public double DepthFrom(PickTowerSide side, int count)
        {
            var sum = 0.0;
            for (var i = 0; i < count && i < Modules.Count; i++) sum += Modules[side == PickTowerSide.A ? i : Modules.Count - 1 - i].Depth;
            return sum;
        }

        /// <summary>How many modules from the face of a side stand on the floor, in a front whose sides are or are not over a tunnel across.</summary>
        public int FloorModules(PickTowerSide side, bool raisedA, bool raisedB)
        {
            var count = 0;
            while (count < Modules.Count && !IsRaised(Modules[side == PickTowerSide.A ? count : Modules.Count - 1 - count].Zone, raisedA, raisedB)) count++;
            return count;
        }

        /// <summary>Whether the beds of a level have to stay out of the tunnels: the floor, and a level lower than their free height.</summary>
        public bool IsUnderTunnel(int level) => level <= 0 || ElevationOf(level) < _rack.TunnelClear - 1e-6;

        /// <summary>The elevation of the lower end of the beds of a level; on the floor, that of the lowest bed of a Dinámico.</summary>
        public double ElevationOf(int level) => level <= 0 || _rack.Levels == null || level > _rack.Levels.Count
            ? DynamicRackDefaults.DefaultFirstLevelHeight
            : _rack.Levels[level - 1];

        /// <summary>
        /// The reach of the bed of a side in a front: from its face to the first post where its pallets fit. Under a tunnel the bed stops at the
        /// last post that stands on the floor. Pallets on the floor need no post.
        /// </summary>
        public PickTowerReach ReachOf(int front, int level, PickTowerSide side, PickTowerBed bed)
        {
            bed ??= PickTowerBed.Empty;
            var needed = Math.Max(0, bed.Pallets) * _rack.PalletDepth;
            var limit = IsUnderTunnel(level) ? FloorModulesAt(front, side) : Modules.Count;
            var room = DepthFrom(side, limit);
            if (bed.IsEmpty) return new PickTowerReach(0, 0, 0, room, true);
            if (bed.Kind == PickTowerBedKind.Floor) return new PickTowerReach(0, needed, needed, room, needed <= room + ReachTolerance);

            for (var count = 2; count <= limit; count++)
            {
                var length = DepthFrom(side, count);
                if (length >= needed - ReachTolerance) return new PickTowerReach(count, length, needed, room, true);
            }

            return new PickTowerReach(limit, room, needed, room, false);
        }

        /// <summary>The reach of a bed that crosses the tower: all of it, or nothing when a tunnel is in its way.</summary>
        public PickTowerReach ReachOf(int front, int level, PickTowerThroughBed bed)
        {
            var needed = Math.Max(0, bed?.Pallets ?? 0) * _rack.PalletDepth;
            var free = !IsUnderTunnel(level) || FloorModulesAt(front, PickTowerSide.A) == Modules.Count;
            var room = free ? TotalDepth : 0;
            return new PickTowerReach(free ? Modules.Count : 0, room, needed, room, free && needed <= room + ReachTolerance);
        }

        private int FloorModulesAt(int front, PickTowerSide side) =>
            FloorModules(side, _rack.TunnelAt(PickTowerSide.A, front) != null, _rack.TunnelAt(PickTowerSide.B, front) != null);

        /// <summary>Whether the cell of a side on a level is taken by a tunnel across: what it has written stays, and is not drawn or counted.</summary>
        public static bool IsTunnelCell(PickTowerRack rack, int front, int level, PickTowerSide side) => level <= 0 && rack?.TunnelAt(side, front) != null;

        /// <summary>The bed of a side of a cell as the tower draws and counts it: nothing in an aisle, in a blank front or in a tunnel across.</summary>
        public static PickTowerBed EffectiveBed(PickTowerRack rack, int front, int level, PickTowerSide side)
        {
            var at = rack?.FrontAt(front);
            if (at == null || at.Use != PickTowerFrontUse.Loaded || IsTunnelCell(rack, front, level, side)) return PickTowerBed.Empty;
            var cell = at.At(level);
            return cell.Through != null ? PickTowerBed.Empty : cell.On(side);
        }

        /// <summary>The bed that crosses the tower in a cell, as the tower draws and counts it, or null.</summary>
        public static PickTowerThroughBed EffectiveThrough(PickTowerRack rack, int front, int level)
        {
            var at = rack?.FrontAt(front);
            return at == null || at.Use != PickTowerFrontUse.Loaded ? null : at.At(level).Through;
        }

        /// <summary>Whether a line of posts exists: the one between two blank fronts, or at the end of a blank one, does not. Line 0 is before front 1.</summary>
        public static bool LineExists(PickTowerRack rack, int line)
        {
            var before = rack?.FrontAt(line);
            var after = rack?.FrontAt(line + 1);
            return (before != null && before.Use != PickTowerFrontUse.Blank) || (after != null && after.Use != PickTowerFrontUse.Blank);
        }

        /// <summary>
        /// Whether a side of a line of posts stands on the beam of a tunnel across: only the lines inside it, between two of its fronts. The
        /// lines at its ends go down to the floor, because they carry the beam; so do the ones beside a blank front, where the tower ends.
        /// </summary>
        public static bool IsLineRaised(PickTowerRack rack, int line, PickTowerSide side)
        {
            bool Stands(int front) => rack?.FrontAt(front) is PickTowerFront at && at.Use != PickTowerFrontUse.Blank;
            foreach (var tunnel in rack?.CrossTunnels ?? Array.Empty<PickTowerCrossTunnel>())
                if (tunnel != null && tunnel.Side == side && line >= tunnel.From && line + 1 <= tunnel.To) return Stands(line) && Stands(line + 1);
            return false;
        }

        // The line the cut of a front shows when no header has a height of its own: the one inside its tunnel across when there is one, else the one before it.
        private static int UsualCutLine(PickTowerRack rack, int front)
        {
            int Raised(int line) => (IsLineRaised(rack, line, PickTowerSide.A) ? 1 : 0) + (IsLineRaised(rack, line, PickTowerSide.B) ? 1 : 0);
            return LineExists(rack, front) && Raised(front) > Raised(front - 1) ? front : front - 1;
        }
    }
}
