using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text;
using RackCad.Application.Catalogs;
using RackCad.Application.Systems.Dynamic;
using RackCad.Application.Systems.Selective;
using RackCad.Domain.Systems.PickTower;
using RackCad.Domain.Systems.Selective;

namespace RackCad.Application.Systems.PickTower
{
    /// <summary>
    /// I-79 (Lote 9, ADR-0081): who carries each safety element of a tower. The data is the one of a Dinámico, whose exit is side A and whose
    /// entrance is side B; what differs is the tower: forklifts load it at its two faces, so each face has its own protection; a side whose post
    /// stands on the beam of a tunnel across has nothing on the floor; and its ends are the lines of posts with a front on one side only. Pure: it
    /// asks no catalog.
    /// </summary>
    public static class PickTowerSafetyRules
    {
        /// <summary>The safety of a new tower: the one of a new Dinámico.</summary>
        public static IReadOnlyList<SelectiveSafetySelection> Defaults(RackCatalog catalog) => DynamicSafetyDefaults.BuildForDynamic(catalog);

        /// <summary>A line of posts with the tower on one side only: the first one, the last one and the ones beside a blank front.</summary>
        public static bool IsEnd(PickTowerRack rack, int line) => HasRack(rack, line) != HasRack(rack, line + 1);

        private static bool HasRack(PickTowerRack rack, int front) => rack?.FrontAt(front) is PickTowerFront at && at.Use != PickTowerFrontUse.Blank;

        /// <summary>Whether the post at a face of a line of posts stands on the floor: only there is there a bota, a lateral guard or a defense.</summary>
        public static bool StandsOnFloor(PickTowerRack rack, int line, PickTowerSide side) =>
            PickTowerLayout.LineExists(rack, line) && !PickTowerLayout.IsLineRaised(rack, line, side);

        /// <summary>The same side in the words of the shared safety: side A is its left, or exit; side B is its right, or entrance.</summary>
        public static bool IsOn(SafetySide side, PickTowerSide face) => side == SafetySide.Both || side == (face == PickTowerSide.A ? SafetySide.Left : SafetySide.Right);

        // ------------------------------------------------------------------ the lateral guard

        /// <summary>No line chosen: the guards follow the rule of the ends, on their two faces.</summary>
        public static bool GuardFollowsRule(SelectiveSafetySelection guard) =>
            guard != null && guard.Side == SafetySide.None && !guard.PostSides.Any(post => post != null);

        /// <summary>The faces of a line that ask for a lateral guard; the one that stands on a tunnel does not get it.</summary>
        public static SafetySide GuardAt(SelectiveSafetySelection guard, PickTowerRack rack, int line) =>
            PickTowerLayout.LineExists(rack, line) ? GuardOf(guard, rack, line) : SafetySide.None;

        /// <summary>What a line was given, also where no post stands now: a front left blank beside it is no change of its guard (Lote 10).</summary>
        internal static SafetySide GuardOf(SelectiveSafetySelection guard, PickTowerRack rack, int line) =>
            guard == null ? SafetySide.None : !GuardFollowsRule(guard) ? guard.SideForPost(line) : IsEnd(rack, line) ? SafetySide.Both : SafetySide.None;

        /// <summary>
        /// The guard of one line, chosen by hand. Under the rule of the ends, the rule is first written line by line, so only the line touched
        /// changes; returns true then, and the page says it (as in a Dinámico, SG-04).
        /// </summary>
        public static bool SetGuard(SelectiveSafetySelection guard, PickTowerRack rack, int line, SafetySide side)
        {
            if (guard == null || line < 0) return false;
            var leftTheRule = GuardFollowsRule(guard);
            if (leftTheRule)
                foreach (var end in Enumerable.Range(0, (rack.Fronts?.Count ?? 0) + 1).Where(end => GuardAt(guard, rack, end) != SafetySide.None).ToList())
                    guard.PostSides.Add(new SafetyPostSide { PostIndex = end, Side = SafetySide.Both });
            foreach (var entry in guard.PostSides.Where(post => post != null && post.PostIndex == line).ToList()) guard.PostSides.Remove(entry);
            guard.PostSides.Add(new SafetyPostSide { PostIndex = line, Side = side });
            return leftTheRule;
        }

        /// <summary>Whether the guard of a line looks to the fronts after it: that side has no beds and the other one does.</summary>
        internal static bool GuardLooksAfter(PickTowerRack rack, int line)
        {
            bool IsLoaded(int front) => rack?.FrontAt(front)?.Use == PickTowerFrontUse.Loaded;
            return IsLoaded(line) && !IsLoaded(line + 1);
        }

        // ------------------------------------------------------------------ the forklift defense

        /// <summary>The length a defense has when none is written: the one of an edge post at the ends, the one of an intermediate post between.</summary>
        public static double AutomaticDefense(PickTowerRack rack, int line) =>
            IsEnd(rack, line) ? DynamicForkliftDefensePlan.EdgeLength : DynamicForkliftDefensePlan.IntermediateLength;

        /// <summary>The length of the defense of a face of a line of posts; 0: none.</summary>
        public static double DefenseAt(SelectiveSafetySelection defense, PickTowerRack rack, int line, PickTowerSide side)
        {
            if (defense == null || !PickTowerLayout.LineExists(rack, line)) return 0;
            var own = defense.DefensaPosts.FirstOrDefault(post => post != null && post.PostIndex == line);
            return own == null || (side == PickTowerSide.A ? own.ExitAuto : own.EntranceAuto)
                ? AutomaticDefense(rack, line)
                : Math.Max(0, side == PickTowerSide.A ? own.ExitLength : own.EntranceLength);
        }

        // ------------------------------------------------------------------ the deflectors and the guides

        /// <summary>Whether a forklift loads or unloads a front at a face of a level.</summary>
        public static bool IsWorkedAt(PickTowerRack rack, int front, int level, PickTowerSide side) =>
            PickTowerLayout.EffectiveThrough(rack, front, level) != null || !PickTowerLayout.EffectiveBed(rack, front, level, side).IsEmpty;

        /// <summary>Whether a post can have a deflector in a level, at a face or at both: a front beside it is worked there and, on the floor, the post is on it.</summary>
        public static bool TakesDeflector(PickTowerRack rack, int line, int level) =>
            new[] { PickTowerSide.A, PickTowerSide.B }.Any(side => (level > 0 || StandsOnFloor(rack, line, side))
                                                                  && (IsWorkedAt(rack, line, level, side) || IsWorkedAt(rack, line + 1, level, side)));

        /// <summary>A level where the room is short: «Piso», «N1»…</summary>
        public static string LevelText(int level) => level == 0 ? "Piso" : "N" + level.ToString(CultureInfo.InvariantCulture);

        /// <summary>Whether a cell has a Dinámico bed, the one that takes a pair of entrance guides; the cell of a bed that crosses the tower counts once.</summary>
        public static bool TakesGuides(PickTowerRack rack, int front, int level, PickTowerSide side) =>
            PickTowerLayout.EffectiveThrough(rack, front, level) is PickTowerThroughBed through
                ? side == (through.LoadedAtB ? PickTowerSide.B : PickTowerSide.A)
                : PickTowerLayout.EffectiveBed(rack, front, level, side).Kind == PickTowerBedKind.Dynamic;

        /// <summary>Puts the entrance guide in some cells, or takes it out of them: their front, 1 for the first one, and their level.</summary>
        public static void SetGuide(SelectiveSafetySelection guide, IReadOnlyCollection<(int Front, int Level)> cells, bool on)
        {
            var off = guide.GuiaEntradaOffCells;
            foreach (var (front, level) in cells)
            {
                foreach (var cell in off.Where(cell => cell != null && cell.Frente == front - 1 && cell.Level == level).ToList()) off.Remove(cell);
                if (!on) off.Add(new SelectiveGridCell { Frente = front - 1, Level = level });
            }
        }

        // ------------------------------------------------------------------ what changes with the tower

        /// <summary>The safety without a level (1-based, the floor is 0): the boxes written for the ones over it go down with them.</summary>
        internal static IReadOnlyList<SelectiveSafetySelection> WithLevelRemoved(IReadOnlyList<SelectiveSafetySelection> safety, int level)
        {
            if (safety == null || safety.Count == 0) return safety;
            var copies = safety.Where(selection => selection != null).Select(selection => selection.DeepCopy()).ToList();
            foreach (var cells in copies.SelectMany(selection => new[] { selection.DesviadorOffCells, selection.GuiaEntradaOffCells }))
            {
                var kept = cells.Where(cell => cell != null && cell.Level != level)
                    .Select(cell => new SelectiveGridCell { Frente = cell.Frente, Level = cell.Level > level ? cell.Level - 1 : cell.Level }).ToList();
                cells.Clear();
                foreach (var cell in kept) cells.Add(cell);
            }

            return copies;
        }

        /// <summary>What the safety draws in the cut of a front, in a text: two fronts with the same text have the same cut. Empty without safety.</summary>
        internal static string CutSignature(PickTowerRack rack, PickTowerLayout layout, int front, int line)
        {
            if (rack.Safety == null || rack.Safety.Count == 0) return string.Empty;
            var text = new StringBuilder(LineSignature(rack, layout, line));
            foreach (var selection in rack.Safety.Where(selection => selection != null))
                for (var level = 0; level < rack.LevelCount; level++) text.Append(selection.GuiaEntradaAt(front - 1, level) ? '1' : '0');
            return text.ToString();
        }

        /// <summary>The part of it that a line of posts has, whichever of its two fronts the cut is of.</summary>
        internal static string LineSignature(PickTowerRack rack, PickTowerLayout layout, int line)
        {
            if (rack.Safety == null || rack.Safety.Count == 0) return string.Empty;
            var text = new StringBuilder("|S").Append(IsEnd(rack, line) ? 'E' : 'I');
            foreach (var selection in rack.Safety.Where(selection => selection != null))
            {
                var boots = selection.BootFacesAt(line);
                var own = selection.DefensaPosts.FirstOrDefault(post => post != null && post.PostIndex == line);
                text.Append(';').Append(selection.ElementId).Append(boots.Near ? '1' : '0').Append(boots.Far ? '1' : '0').Append((int)selection.SideForPost(line));
                if (own != null) text.Append('d').Append(own.ExitAuto ? "a" : Number(own.ExitLength)).Append('/').Append(own.EntranceAuto ? "a" : Number(own.EntranceLength));
                for (var level = 0; level < rack.LevelCount; level++) text.Append(selection.DesviadorAt(line, level) ? '1' : '0');
            }

            for (var level = 0; level < rack.LevelCount; level++)
                foreach (var side in new[] { PickTowerSide.A, PickTowerSide.B })
                    text.Append(LowestEndAt(rack, layout, line, level, side) is double end ? ";" + Number(end) : ";-");
            return text.ToString();

            static string Number(double value) => Math.Round(value, 2).ToString(CultureInfo.InvariantCulture);
        }

        // The end at that face of the lowest load of the two fronts of a line, which is the one its deflector goes under.
        private static double? LowestEndAt(PickTowerRack rack, PickTowerLayout layout, int line, int level, PickTowerSide side)
        {
            double? lowest = null;
            foreach (var front in new[] { line, line + 1 }.Where(front => IsWorkedAt(rack, front, level, side)))
                foreach (var load in PickTowerStretch.At(rack, layout, front, level))
                {
                    var end = side == PickTowerSide.A ? (load.From < PickTowerLayout.ReachTolerance ? load.AtFrom : (double?)null)
                        : load.To > layout.TotalDepth - PickTowerLayout.ReachTolerance ? load.AtTo : null;
                    if (end.HasValue && !(end.Value >= lowest)) lowest = end;
                }

            return lowest;
        }
    }
}
