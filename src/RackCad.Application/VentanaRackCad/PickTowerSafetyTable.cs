using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using RackCad.Application.Systems.PickTower;
using RackCad.Domain.Systems.PickTower;
using RackCad.Domain.Systems.Selective;

namespace RackCad.Application.VentanaRackCad
{
    /// <summary>
    /// The rows of the editable «Seguridad por poste» of a picking tower (I-79, Lote 9, ADR-0081), one per line of posts that exists, and what each
    /// family puts at each side: both count the very pieces the views draw and the BOM counts (<c>PickTowerPlans.Safety</c>) and the guides of the beds.
    /// </summary>
    public sealed record PickTowerSafetyTable(IReadOnlyList<RackCadSafetyRow> Rows, IReadOnlyList<string> Lines)
    {
        public static readonly PickTowerSafetyTable Empty = new PickTowerSafetyTable(Array.Empty<RackCadSafetyRow>(), Array.Empty<string>());

        public static PickTowerSafetyTable Of(PickTowerPlans plans)
        {
            if (plans == null) return Empty;
            var rack = plans.Rack;
            var at = plans.Safety.Pieces.ToLookup(piece => piece.Line);
            var guides = GuidesByLine(rack, plans.Safety.IsGuided);
            var rows = new List<RackCadSafetyRow>();
            for (var line = 0; line <= rack.Fronts.Count; line++)
            {
                if (!PickTowerLayout.LineExists(rack, line)) continue;
                var pieces = at[line].ToList();
                var isEnd = PickTowerSafetyRules.IsEnd(rack, line);
                var levels = Enumerable.Range(0, rack.LevelCount).Any(level => PickTowerSafetyRules.TakesDeflector(rack, line, level)) ? rack.LevelCount : 0;
                rows.Add(new RackCadSafetyRow
                {
                    Post = "P" + (line + 1).ToString(CultureInfo.InvariantCulture),
                    Kind = isEnd ? "extremo" : "intermedio",
                    FramePost = line,
                    IsEndPost = isEnd,
                    Boots = Count(pieces, SelectiveSafetyDefaults.BotaType),
                    BootNear = Count(pieces, SelectiveSafetyDefaults.BotaType, PickTowerSide.A) > 0,
                    BootFar = Count(pieces, SelectiveSafetyDefaults.BotaType, PickTowerSide.B) > 0,
                    SideGuards = Count(pieces, SelectiveSafetyDefaults.LateralType),
                    DeflectorKey = levels > 0 ? line : null,
                    DeflectorWriteKey = levels > 0 ? line : null,
                    DeflectorLevels = levels,
                    Deflectors = Count(pieces, SelectiveSafetyDefaults.DesviadorType),
                    DefenseExit = Count(pieces, SelectiveSafetyDefaults.DefensaType, PickTowerSide.A) > 0,
                    DefenseEntrance = Count(pieces, SelectiveSafetyDefaults.DefensaType, PickTowerSide.B) > 0,
                    Guides = guides[line],
                });
            }

            var all = plans.Safety.Pieces;
            var lines = new (string Family, string Name)[]
                {
                    (SelectiveSafetyDefaults.BotaType, "Botas"), (SelectiveSafetyDefaults.LateralType, "Protector lateral"),
                    (SelectiveSafetyDefaults.DesviadorType, "Desviadores"), (SelectiveSafetyDefaults.DefensaType, "Defensas de montacargas"),
                }
                .Where(family => plans.Safety.Of(family.Family) != null)
                .Select(family => family.Name + ": " + PickTowerNumbers.Count(Count(all, family.Family, PickTowerSide.A)) + " en el lado A y "
                                  + PickTowerNumbers.Count(Count(all, family.Family, PickTowerSide.B)) + " en el lado B.").ToList();
            if (plans.Safety.Guide != null) lines.Add("Guía de entrada: " + PickTowerNumbers.Count(guides.Sum()) + ", una pareja por cama.");
            return new PickTowerSafetyTable(rows, lines);
        }

        /// <summary>The beds that can have a pair of entrance guides: the front, the level and the side they are loaded at.</summary>
        public static IReadOnlyList<PickTowerCellKey> GuideBeds(PickTowerRack rack) =>
            (from front in Enumerable.Range(1, rack.Fronts.Count)
             from level in Enumerable.Range(0, rack.LevelCount)
             from side in new[] { PickTowerSide.A, PickTowerSide.B }
             where PickTowerSafetyRules.TakesGuides(rack, front, level, side)
             select new PickTowerCellKey(front, level, side)).ToList();

        // A pair is one guide at each of the two posts of its front.
        private static int[] GuidesByLine(PickTowerRack rack, Func<int, int, bool> isGuided)
        {
            var guides = new int[rack.Fronts.Count + 1];
            foreach (var bed in GuideBeds(rack).Where(bed => isGuided(bed.Front, bed.Level)))
            {
                guides[bed.Front - 1]++;
                guides[bed.Front]++;
            }

            return guides;
        }

        private static int Count(IEnumerable<PickTowerSafetyPiece> pieces, string family, PickTowerSide? side = null) =>
            pieces.Count(piece => piece.Family == family && (!side.HasValue || piece.Side == side.Value));
    }
}
