using System;
using System.Collections.Generic;
using System.Linq;
using RackCad.Domain.RackFrames;
using RackCad.Domain.Systems.PickTower;

namespace RackCad.Application.Systems.PickTower
{
    /// <summary>One cell of the matrix: a front (1-based), a level (0 = the floor) and a side.</summary>
    public readonly record struct PickTowerCellKey(int Front, int Level, PickTowerSide Side);

    /// <summary>What the list «Qué lleva» offers for a cell.</summary>
    public enum PickTowerLoad
    {
        Nothing,
        PushBack,
        Dynamic,

        /// <summary>«Dinámico de lado a lado» (it was «Cama corrida» until Lote 13): a Dinámico bed from face to face; it takes the two sides.</summary>
        Through,

        Floor,
    }

    /// <summary>
    /// I-79 (Lote 7, ADR-0076): the changes the page makes to a tower, each one a new tower: fronts, levels, what the cells carry, and
    /// «Avanzado», the depth of each header and separator. Pure: the page only says which one.
    /// </summary>
    public static class PickTowerEditing
    {
        /// <summary>The room a new level leaves over the last one when there is no other to copy it from (inches).</summary>
        public const double LevelStep = 80;

        // ------------------------------------------------------------------ the fronts

        /// <summary>
        /// The tower with another number of fronts. The new ones come from <paramref name="spare"/> (the fronts taken away before, in their
        /// order) and then are like the last one that carries pallets. The heights of <paramref name="spareHeights"/> come back with their lines.
        /// </summary>
        public static PickTowerRack WithFrontCount(PickTowerRack rack, int count, IReadOnlyList<PickTowerFront> spare = null, IReadOnlyList<PickTowerHeaderHeight> spareHeights = null)
        {
            var fronts = (rack.Fronts ?? Array.Empty<PickTowerFront>()).Take(Math.Max(0, count)).ToList();
            var model = (rack.Fronts ?? Array.Empty<PickTowerFront>()).LastOrDefault(front => front.Use == PickTowerFrontUse.Loaded)
                        ?? new PickTowerFront(PickTowerFrontUse.Loaded, null, EmptyCells(rack.LevelCount));
            for (var i = 0; fronts.Count < count; i++) fronts.Add(spare != null && i < spare.Count ? Sized(spare[i], rack.LevelCount) : model);
            var changed = rack with { Fronts = fronts };
            foreach (var own in spareHeights ?? Array.Empty<PickTowerHeaderHeight>())
                if (changed.HeaderHeights.All(one => one.Header != own.Header)) changed = WithHeaderHeight(changed, new[] { own.Header }, own.Height);
            return WithoutLostHeights(changed);
        }

        /// <summary>The same with no front to bring back: what a variable does.</summary>
        internal static PickTowerRack WithFrontsTo(PickTowerRack rack, int count) => WithFrontCount(rack, count);

        public static PickTowerRack WithUse(PickTowerRack rack, IEnumerable<int> fronts, PickTowerFrontUse use) =>
            OnFronts(rack, fronts, front => front with { Use = use });

        /// <summary>The width of some fronts; null: the one of the tower.</summary>
        public static PickTowerRack WithWidth(PickTowerRack rack, IEnumerable<int> fronts, double? width) =>
            OnFronts(rack, fronts, front => front with { Width = width });

        private static PickTowerRack OnFronts(PickTowerRack rack, IEnumerable<int> fronts, Func<PickTowerFront, PickTowerFront> change)
        {
            var chosen = new HashSet<int>(fronts);
            return rack with { Fronts = rack.Fronts.Select((front, i) => chosen.Contains(i + 1) ? change(front) : front).ToList() };
        }

        // ------------------------------------------------------------------ the levels

        /// <summary>A level on top, as far from the last one as that one is from the one below, with the same beds.</summary>
        public static PickTowerRack WithLevelAdded(PickTowerRack rack)
        {
            var levels = (rack.Levels ?? Array.Empty<double>()).ToList();
            var top = rack.LevelCount - 1;
            levels.Add(levels.Count == 0 ? Math.Max(LevelStep, rack.TunnelTop) : levels[levels.Count - 1] + (levels.Count == 1 ? LevelStep : levels[levels.Count - 1] - levels[levels.Count - 2]));
            return rack with
            {
                Levels = levels,
                Fronts = rack.Fronts.Select(front => front with { Cells = Sized(front, top + 1).Cells.Append(top == 0 ? PickTowerCell.Empty : front.At(top)).ToList() }).ToList(),
            };
        }

        /// <summary>The tower without a level (1-based, the floor stays).</summary>
        public static PickTowerRack WithLevelRemoved(PickTowerRack rack, int level)
        {
            if (level < 1 || level >= rack.LevelCount) return rack;
            var count = rack.LevelCount;
            return rack with
            {
                Levels = rack.Levels.Where((_, i) => i != level - 1).ToList(),
                Fronts = rack.Fronts.Select(front => front with { Cells = Sized(front, count).Cells.Where((_, i) => i != level).ToList() }).ToList(),
                Safety = PickTowerSafetyRules.WithLevelRemoved(rack.Safety, level),
                Floors = rack.Floors with
                {
                    Elevations = rack.Floors.Elevations.Where((_, i) => i != level - 1).ToList(),
                    Without = rack.Floors.Without.Where(cell => cell.Level != level).Select(cell => cell.Level > level ? cell with { Level = cell.Level - 1 } : cell).ToList(),
                },
            };
        }

        public static PickTowerRack WithLevel(PickTowerRack rack, int level, double elevation) =>
            rack with { Levels = rack.Levels.Select((old, i) => i == level - 1 ? elevation : old).ToList() };

        private static PickTowerFront Sized(PickTowerFront front, int count) =>
            front with { Cells = Enumerable.Range(0, count).Select(front.At).ToList() };

        private static IReadOnlyList<PickTowerCell> EmptyCells(int count) => Enumerable.Repeat(PickTowerCell.Empty, count).ToList();

        // ------------------------------------------------------------------ the cells

        /// <summary>What a cell carries, as the list says it.</summary>
        public static PickTowerLoad LoadOf(PickTowerRack rack, PickTowerCellKey key)
        {
            var cell = rack.FrontAt(key.Front)?.At(key.Level) ?? PickTowerCell.Empty;
            if (cell.Through != null) return PickTowerLoad.Through;
            return cell.On(key.Side).Kind switch
            {
                PickTowerBedKind.PushBack => PickTowerLoad.PushBack,
                PickTowerBedKind.Dynamic => PickTowerLoad.Dynamic,
                PickTowerBedKind.Floor => PickTowerLoad.Floor,
                _ => PickTowerLoad.Nothing,
            };
        }

        public static int PalletsOf(PickTowerRack rack, PickTowerCellKey key)
        {
            var cell = rack.FrontAt(key.Front)?.At(key.Level) ?? PickTowerCell.Empty;
            return cell.Through?.Pallets ?? cell.On(key.Side).Pallets;
        }

        /// <summary>Whether a level can carry it: pallets with no bed only on the floor; a bed that crosses the tower, only over it.</summary>
        public static bool Goes(PickTowerLoad load, int level) => load switch
        {
            PickTowerLoad.Floor => level == 0,
            PickTowerLoad.Through => level > 0,
            _ => true,
        };

        /// <summary>
        /// The tower with the same load in some cells, each with the pallets that fit; the cells whose level cannot carry it stay as they were.
        /// A cell that stops crossing the tower takes the new load on its two sides.
        /// </summary>
        public static PickTowerRack WithLoad(PickTowerRack rack, IEnumerable<PickTowerCellKey> cells, PickTowerLoad load)
        {
            var layout = PickTowerLayout.Of(rack);
            return OnCells(rack, cells.Where(key => Goes(load, key.Level)), (cell, key) =>
            {
                if (LoadOf(rack, key) == load) return cell;
                if (load == PickTowerLoad.Through) return PickTowerCell.Crossing(Fitting(rack, layout, key, load), loadedAtB: false);
                PickTowerBed Bed(PickTowerSide side) => load == PickTowerLoad.Nothing
                    ? PickTowerBed.Empty
                    : new PickTowerBed(KindOf(load), Fitting(rack, layout, key with { Side = side }, load));
                // Through is asked on the cell of the old tower: with the two sides chosen, the second one finds the first already changed.
                var crossed = rack.FrontAt(key.Front).At(key.Level).Through != null;
                return crossed ? cell.With(PickTowerSide.A, Bed(PickTowerSide.A)).With(PickTowerSide.B, Bed(PickTowerSide.B)) : cell.With(key.Side, Bed(key.Side));
            });
        }

        /// <summary>The same pallets deep in some cells; the empty ones stay empty.</summary>
        public static PickTowerRack WithPallets(PickTowerRack rack, IEnumerable<PickTowerCellKey> cells, int pallets) =>
            OnCells(rack, cells, (cell, key) => cell.Through != null
                ? cell with { Through = cell.Through with { Pallets = pallets } }
                : cell.On(key.Side).IsEmpty ? cell : cell.With(key.Side, cell.On(key.Side) with { Pallets = pallets }));

        /// <summary>The face the beds that cross the tower are loaded at.</summary>
        public static PickTowerRack WithDirection(PickTowerRack rack, IEnumerable<PickTowerCellKey> cells, bool loadedAtB) =>
            OnCells(rack, cells, (cell, _) => cell.Through == null ? cell : cell with { Through = cell.Through with { LoadedAtB = loadedAtB } });

        private static PickTowerRack OnCells(PickTowerRack rack, IEnumerable<PickTowerCellKey> cells, Func<PickTowerCell, PickTowerCellKey, PickTowerCell> change)
        {
            var byFront = cells.Distinct().Where(key => rack.FrontAt(key.Front) != null && key.Level >= 0 && key.Level < rack.LevelCount).ToLookup(key => key.Front);
            if (byFront.Count == 0) return rack;
            return rack with
            {
                Fronts = rack.Fronts.Select((front, i) =>
                {
                    if (!byFront.Contains(i + 1)) return front;
                    var changed = Sized(front, rack.LevelCount).Cells.ToArray();
                    foreach (var key in byFront[i + 1]) changed[key.Level] = change(changed[key.Level], key);
                    return front with { Cells = changed };
                }).ToList(),
            };
        }

        private static PickTowerBedKind KindOf(PickTowerLoad load) => load switch
        {
            PickTowerLoad.PushBack => PickTowerBedKind.PushBack,
            PickTowerLoad.Dynamic => PickTowerBedKind.Dynamic,
            PickTowerLoad.Floor => PickTowerBedKind.Floor,
            _ => PickTowerBedKind.None,
        };

        /// <summary>The pallets that fit in a cell: the whole tower for a bed that crosses it; up to its middle, or to the tunnel, for the one of a side.</summary>
        public static int Fitting(PickTowerRack rack, PickTowerLayout layout, PickTowerCellKey key, PickTowerLoad load)
        {
            if (!(rack.PalletDepth > 0)) return 1;
            int Most(double room) => (int)Math.Max(1, Math.Min(PickTowerRules.MaxPallets, Math.Floor((room + PickTowerLayout.ReachTolerance) / rack.PalletDepth)));
            if (load == PickTowerLoad.Through) return Most(layout.TotalDepth);
            var half = layout.TotalDepth / 2;
            var kind = KindOf(load);
            for (var pallets = Most(half); pallets > 1; pallets--)
            {
                var reach = layout.ReachOf(key.Front, key.Level, key.Side, new PickTowerBed(kind, pallets));
                if (reach.Fits && reach.Length <= half + PickTowerLayout.ReachTolerance) return pallets;
            }

            return 1;
        }

        // ------------------------------------------------------------------ the headers, the tunnel and «Avanzado»

        /// <summary>
        /// The tower with other headers, separators or tunnel. The depths written in «Avanzado» stay with their module: those of side A are
        /// counted from its face, those of side B from its own, those over the tunnel inside it; the ones whose module is gone, or that
        /// <paramref name="drop"/> names, go.
        /// </summary>
        public static PickTowerRack WithStructure(PickTowerRack rack, Func<PickTowerRack, PickTowerRack> change, Func<PickTowerModule, bool> drop = null)
        {
            var old = PickTowerLayout.Of(rack).Modules;
            var changed = change(rack with { ModuleDepths = Array.Empty<PickTowerModuleDepth>() });
            var now = PickTowerLayout.Of(changed).Modules;
            var kept = new List<PickTowerModuleDepth>();
            foreach (var module in old.Where(module => module.IsOwn && drop?.Invoke(module) != true))
            {
                var place = Place(old, module);
                var there = now.FirstOrDefault(candidate => candidate.Zone == module.Zone && candidate.IsHeader == module.IsHeader && Place(now, candidate) == place);
                // Over the tunnel the modules are one set: with another number of them, none is the one it was.
                if (there == null || (module.Zone == PickTowerZone.Tunnel && Count(old, module.Zone) != Count(now, module.Zone))) continue;
                kept.Add(new PickTowerModuleDepth(there.Index, module.Depth));
            }

            return WithoutLostHeights(changed with { ModuleDepths = kept.OrderBy(depth => depth.Index).ToList() });
        }

        // The height of a header the tower has no more goes with it, and so does its variable: left behind, it would come back as a number nobody wrote. The
        // ones of a line with no posts because its fronts are blank stay, as what its cells carry does.
        private static PickTowerRack WithoutLostHeights(PickTowerRack rack)
        {
            if (!(rack.HeaderHeights?.Count > 0)) return rack;
            var layout = PickTowerLayout.Of(rack);
            var kept = rack.HeaderHeights.Where(own => layout.HeaderOf(own.Header) != null).ToList();
            return kept.Count == rack.HeaderHeights.Count ? rack : rack with { HeaderHeights = kept };
        }

        /// <summary>The place of a module in its zone, from the face of its side.</summary>
        public static int Place(IReadOnlyList<PickTowerModule> modules, PickTowerModule module) =>
            module.Zone == PickTowerZone.SideB ? modules.Count - 1 - module.Index : module.Index - modules.First(m => m.Zone == module.Zone).Index;

        private static int Count(IReadOnlyList<PickTowerModule> modules, PickTowerZone zone) => modules.Count(module => module.Zone == zone);

        /// <summary>The tower with a central tunnel or without one. A measure of the tunnels it never had is the one of the example.</summary>
        public static PickTowerRack WithTunnel(PickTowerRack rack, bool has) => WithStructure(rack, old => Measured(old) with { HasTunnel = has });

        private static PickTowerRack Measured(PickTowerRack rack)
        {
            var example = PickTowerExample.Create();
            double Or(double value, double usual) => value > 0 ? value : usual;
            return rack with
            {
                TunnelWidth = Or(rack.TunnelWidth, example.TunnelWidth),
                TunnelClear = Or(rack.TunnelClear, example.TunnelClear),
                UpperHeaderDepth = Or(rack.UpperHeaderDepth, example.UpperHeaderDepth),
                TunnelBeam = rack.TunnelClear > 0 ? rack.TunnelBeam : example.TunnelBeam,
                CrossTunnelBeam = rack.TunnelClear > 0 ? rack.CrossTunnelBeam : example.CrossTunnelBeam,
            };
        }

        /// <summary>The width of the central tunnel as it is: the one written, unless «Avanzado» changed a depth over it.</summary>
        public static double TunnelWidthOf(PickTowerRack rack)
        {
            if (!rack.HasTunnel) return rack.TunnelWidth;
            var width = PickTowerLayout.Of(rack).TunnelWidth;
            return Math.Abs(width - rack.TunnelWidth) < 1e-6 ? rack.TunnelWidth : width;
        }

        /// <summary>The width of the central tunnel: it takes the depths written over it away.</summary>
        public static PickTowerRack WithTunnelWidth(PickTowerRack rack, double width) =>
            WithStructure(rack, old => old with { TunnelWidth = width }, module => module.Zone == PickTowerZone.Tunnel);

        /// <summary>The depth of the headers over the tunnel: its width stays as it is now.</summary>
        public static PickTowerRack WithUpperHeaderDepth(PickTowerRack rack, double depth)
        {
            var width = TunnelWidthOf(rack);
            return WithStructure(rack, old => old with { UpperHeaderDepth = depth, TunnelWidth = width },
                module => module.Zone == PickTowerZone.Tunnel);
        }

        public static PickTowerRack WithHeaderDepth(PickTowerRack rack, double depth) =>
            WithStructure(rack, old => old with { HeaderDepth = depth }, module => module.Zone != PickTowerZone.Tunnel && module.IsHeader);

        public static PickTowerRack WithSeparatorDepth(PickTowerRack rack, double depth) =>
            WithStructure(rack, old => old with { SeparatorDepth = depth }, module => module.Zone != PickTowerZone.Tunnel && !module.IsHeader);

        /// <summary>
        /// The same depths when a variable gives them (review of Lote 8): what «Avanzado» changed by hand stays, because the variable may move
        /// from another page, where nobody sees it go. A number typed in the page still takes it away. Only the width of the tunnel does with a
        /// variable too, when it is another: it is the sum of what stands over it.
        /// </summary>
        internal static PickTowerRack WithLinkedHeaderDepth(PickTowerRack rack, double depth) => WithStructure(rack, old => old with { HeaderDepth = depth });

        internal static PickTowerRack WithLinkedSeparatorDepth(PickTowerRack rack, double depth) => WithStructure(rack, old => old with { SeparatorDepth = depth });

        internal static PickTowerRack WithLinkedUpperHeaderDepth(PickTowerRack rack, double depth) => WithStructure(rack, old => old with { UpperHeaderDepth = depth });

        internal static PickTowerRack WithLinkedTunnelWidth(PickTowerRack rack, double width) =>
            Math.Abs(TunnelWidthOf(rack) - width) < 1e-6 ? rack : WithTunnelWidth(rack, width);

        /// <summary>
        /// «Avanzado»: the depth of one header or separator, and of the one in front of it on the other side when <paramref name="both"/>; null
        /// takes what was written away and the calculated depth comes back.
        /// </summary>
        public static PickTowerRack WithModuleDepth(PickTowerRack rack, int index, double? depth, bool both)
        {
            var modules = PickTowerLayout.Of(rack).Modules;
            if (index < 0 || index >= modules.Count) return rack;
            var own = new Dictionary<int, double>();
            foreach (var written in rack.ModuleDepths ?? Array.Empty<PickTowerModuleDepth>()) own[written.Index] = written.Depth;
            foreach (var at in both && MirrorOf(modules, index) is int other ? new[] { index, other } : new[] { index })
            {
                // The calculated depth written by hand is the calculated one: nothing to keep.
                if (depth.HasValue && Math.Abs(depth.Value - modules[at].Calculated) > 1e-9) own[at] = depth.Value;
                else own.Remove(at);
            }

            return rack with { ModuleDepths = own.OrderBy(written => written.Key).Select(written => new PickTowerModuleDepth(written.Key, written.Value)).ToList() };
        }

        /// <summary>
        /// «Avanzado» (Lote 11): how high some headers of some lines go; null gives them the height of the tower again. One written stays its own even when
        /// it is the same number: the height of the tower may change.
        /// </summary>
        public static PickTowerRack WithHeaderHeight(PickTowerRack rack, IEnumerable<PickTowerHeaderKey> headers, double? height)
        {
            var own = new Dictionary<PickTowerHeaderKey, double>();
            foreach (var written in rack.HeaderHeights ?? Array.Empty<PickTowerHeaderHeight>()) own[written.Header] = written.Height;
            foreach (var header in headers)
                if (height.HasValue) own[header] = height.Value;
                else own.Remove(header);
            return rack with
            {
                HeaderHeights = own.OrderBy(one => one.Key.Line).ThenBy(one => one.Key.Zone).ThenBy(one => one.Key.Number)
                    .Select(one => new PickTowerHeaderHeight(one.Key, one.Value)).ToList(),
            };
        }

        // ------------------------------------------------------------------ the post and the floors of the aisles (Lote 11)

        /// <summary>
        /// The tower with another type of header. The post chosen was of the other type, so it goes back to the one of this one; the largueros chosen for
        /// the floors stay, and whoever changes the tower by hand takes away the ones that do not go (<see cref="PickTowerPosts.WithBeamsThatGo"/>).
        /// </summary>
        public static PickTowerRack WithConstruction(PickTowerRack rack, FrameConstruction construction) =>
            construction == rack.Construction ? rack : WithPost(rack with { Construction = construction }, null);

        /// <summary>The post of every header; null for the one of its type.</summary>
        public static PickTowerRack WithPost(PickTowerRack rack, string postId) => rack with { PostId = string.IsNullOrWhiteSpace(postId) ? null : postId.Trim() };

        public static PickTowerRack WithFloors(PickTowerRack rack, Func<PickTowerFloors, PickTowerFloors> change) => rack with { Floors = change(rack.Floors) };

        /// <summary>Some levels of some aisles with a floor, or without it.</summary>
        public static PickTowerRack WithFloorAt(PickTowerRack rack, IEnumerable<PickTowerFloorCell> cells, bool has)
        {
            var without = new HashSet<PickTowerFloorCell>(rack.Floors.Without);
            foreach (var cell in cells)
                if (has) without.Remove(cell);
                else without.Add(cell);
            return WithFloors(rack, floors => floors with { Without = without.OrderBy(cell => cell.Front).ThenBy(cell => cell.Level).ToList() });
        }

        /// <summary>Where the largueros of the floor of a level (1-based) are hung; null: at the elevation of its beds.</summary>
        public static PickTowerRack WithFloorElevation(PickTowerRack rack, int level, double? elevation)
        {
            var all = Enumerable.Range(1, Math.Max(rack.LevelCount - 1, rack.Floors.Elevations.Count)).Select(one => one == level ? elevation : rack.Floors.ElevationAt(one)).ToList();
            while (all.Count > 0 && all[all.Count - 1] == null) all.RemoveAt(all.Count - 1);
            return WithFloors(rack, floors => floors with { Elevations = all });
        }

        /// <summary>The module at the same place of the other side; null when that side has none there, or it is the middle one.</summary>
        public static int? MirrorOf(IReadOnlyList<PickTowerModule> modules, int index)
        {
            var module = modules[index];
            int other;
            if (module.Zone == PickTowerZone.Tunnel)
            {
                var first = modules.First(m => m.Zone == PickTowerZone.Tunnel).Index;
                other = 2 * first + Count(modules, PickTowerZone.Tunnel) - 1 - index;
            }
            else other = modules.Count - 1 - index;

            if (other == index || other < 0 || other >= modules.Count || modules[other].IsHeader != module.IsHeader) return null;
            var expected = module.Zone switch { PickTowerZone.SideA => PickTowerZone.SideB, PickTowerZone.SideB => PickTowerZone.SideA, _ => module.Zone };
            return modules[other].Zone == expected ? other : null;
        }

        // ------------------------------------------------------------------ the tunnels across

        /// <summary>A tunnel across of five fronts in the first room there is on side B, or where the last one is.</summary>
        public static PickTowerRack WithTunnelAcrossAdded(PickTowerRack rack)
        {
            var fronts = Math.Max(1, rack.Fronts?.Count ?? 0);
            var length = Math.Min(5, fronts);
            var from = Enumerable.Range(1, fronts - length + 1)
                .FirstOrDefault(start => Enumerable.Range(start, length).All(front => rack.TunnelAt(PickTowerSide.B, front) == null), 1);
            return Measured(rack) with { CrossTunnels = (rack.CrossTunnels ?? Array.Empty<PickTowerCrossTunnel>()).Append(new PickTowerCrossTunnel(PickTowerSide.B, from, from + length - 1)).ToList() };
        }

        public static PickTowerRack WithTunnelAcross(PickTowerRack rack, int index, PickTowerCrossTunnel tunnel) =>
            rack with { CrossTunnels = rack.CrossTunnels.Select((old, i) => i == index ? tunnel : old).ToList() };

        // Lote 16: the steel of that tunnel goes with it, so each of the others keeps the one it had, its own or the one it took from the last; the last one stays, for a
        // tunnel added later.
        public static PickTowerRack WithTunnelAcrossRemoved(PickTowerRack rack, int index) =>
            rack with
            {
                CrossTunnels = rack.CrossTunnels.Where((_, i) => i != index).ToList(),
                Steel = WithoutCross(rack.Steel, rack.CrossTunnels.Count, index),
            };

        private static PickTowerSteel WithoutCross(PickTowerSteel steel, int tunnels, int index)
        {
            if (steel?.Cross == null || steel.Cross.Count == 0) return steel;
            var all = Enumerable.Range(0, Math.Max(tunnels, steel.Cross.Count)).Select(steel.CrossAt).ToList();
            if (all.Count > 1 && index >= 0 && index < all.Count) all.RemoveAt(index);
            return steel with { Cross = all.ToArray() };
        }

        /// <summary>Lote 16 (ADR-0088): the steel of the tunnels changed.</summary>
        public static PickTowerRack WithSteel(PickTowerRack rack, Func<PickTowerSteel, PickTowerSteel> change) => rack with { Steel = change(rack.Steel ?? PickTowerSteel.Off) ?? PickTowerSteel.Off };

        /// <summary>The steel of the tunnel across <paramref name="index"/> changed; the ones before it that had none take the one they showed.</summary>
        public static PickTowerRack WithCrossSteel(PickTowerRack rack, int index, Func<PickTowerCrossSteel, PickTowerCrossSteel> change) => WithSteel(rack, steel =>
        {
            var cross = Enumerable.Range(0, Math.Max(index + 1, steel.Cross?.Count ?? 0)).Select(steel.CrossAt).ToArray();
            cross[index] = change(cross[index]) ?? new PickTowerCrossSteel();
            return steel with { Cross = cross };
        });
    }
}
