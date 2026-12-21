using System;
using System.Collections.Generic;
using System.Linq;
using RackCad.Application.Catalogs;
using RackCad.Application.Systems.Selective;
using RackCad.Domain.Systems.Mezzanine;
using RackCad.Domain.Systems.Selective;

namespace RackCad.Application.Systems.Mezzanine
{
    /// <summary>A larguero an entrepaño rests on: the face of a line, at the cell and the floor of its field.</summary>
    public readonly record struct MezzaninePanelSupport(int Line, MezzanineFace Face);

    /// <summary>
    /// The entrepaños of one floor in one cell, between two largueros that look at each other: in an aisle (<see cref="InAisle"/>, <see cref="Index"/> is the
    /// aisle) or inside a rack (<see cref="Index"/> is the line). Across, from the upper face of the first line, as <see cref="MezzanineAssembly.LineYs"/>: in the
    /// cut with the LATERAL points of the largueros, in the plan with their PLANTA points. Along, the middle of each entrepaño, as
    /// <see cref="MezzanineAssembly.PostXs"/>.
    /// </summary>
    public sealed record MezzaninePanelField(int Floor, int Cell, bool InAisle, int Index, MezzaninePanelSupport Left, MezzaninePanelSupport Right)
    {
        /// <summary>Where its origin goes in the cut: on the rest point of the larguero at its left.</summary>
        public double Start { get; init; }

        /// <summary>From one rest point to the other in the cut: the LONGITUD of the piece, the one the BOM counts.</summary>
        public double Length { get; init; }

        /// <summary>The same in the plan, with the PLANTA points of the largueros.</summary>
        public double PlanStart { get; init; }

        public double PlanLength { get; init; }

        /// <summary>The height its origin goes at in the cut: the top of the larguero (its LATERAL INICIO_PERFIL).</summary>
        public double Top { get; init; }

        /// <summary>The middle of each entrepaño along the cell.</summary>
        public IReadOnlyList<double> Along { get; init; } = Array.Empty<double>();

        public bool RestsOn(MezzaninePanelSupport support) => Left == support || Right == support;
    }

    /// <summary>
    /// I-78 (Lote 5): the entrepaños of the floors of a mezzanine, the only place that answers where they go; the views and the BOM read them from here. They
    /// hold the floor where the cargadores held it before: inside the racks and in the aisles that are not held by IPR beams, as many in each front as the page
    /// says. Each one hangs from the two largueros at its ends (the Owner's rule, 2026-12-20): its origin, where its hook meets the start of its C, goes on the
    /// height of the top of the larguero (INICIO_PERFIL) and on the rest point of the larguero that looks at it (APOYO_ESCALON, or APOYO_ANGULO on the other
    /// side of a larguero with an angle); LONGITUD goes from one rest point to the other. The catalog says which way each rest point looks, so a larguero with
    /// none toward a floor (a tube) holds no entrepaño there. Where a larguero holds entrepaños at both its sides, the hooks of the two sides would meet over it,
    /// so the ones of one side go a quarter of their spacing to the left and the others a quarter to the right; with not as many at one side as at the other, the
    /// second side goes to the place nearest to that where none meets the first, and the page says it where there is none.
    /// </summary>
    public static class MezzaninePanels
    {
        public const string PanelId = "ENTREPANO_DE_LAMINA_CALIBRE_14";
        public const string OriginPoint = "ORIGEN_ENTREPANO";
        public const string StepRest = "APOYO_ESCALON";
        public const string AngleRest = "APOYO_ANGULO";

        /// <summary>The width of the entrepaño when the catalog does not say it.</summary>
        public const double DefaultWidth = 3.0;

        private const string Lateral = SelectiveLateralBuilder.LateralView;
        private const string Plan = "PLANTA";
        private static readonly string[] Rests = { StepRest, AngleRest };

        /// <summary>The entrepaño of the catalog; null when it has none, and then no floor has entrepaños.</summary>
        public static ProfileCatalogEntry PieceOf(RackCatalog catalog) => catalog?.FloorPanelProfiles.FindProfile(PanelId);

        public static double WidthOf(RackCatalog catalog) => PieceOf(catalog) is { Width: > 0 } piece ? piece.Width : DefaultWidth;

        /// <summary>How thick its sheet is: the cover of the floor rests on it, that much over the top of the largueros.</summary>
        public static double ThicknessOf(RackCatalog catalog) => PieceOf(catalog) is { Thickness: > 0 } piece ? piece.Thickness : 0.0;

        /// <summary>The entrepaños of every floor, floor by floor, cell by cell and across.</summary>
        public static IReadOnlyList<MezzaninePanelField> Of(MezzanineAssembly assembly) => Collect(assembly, null);

        /// <summary>
        /// What the entrepaños ask to look at: a larguero with nowhere to rest them, a larguero where those of its two sides meet, and a field with more than fit
        /// in its cell side by side.
        /// </summary>
        public static IReadOnlyList<string> NoticesOf(MezzanineAssembly assembly)
        {
            var notices = new List<string>();
            var rack = assembly.Rack;
            if (PieceOf(assembly.Catalog) == null)
            {
                if (rack.FloorCount > 0) notices.Add("El catálogo no tiene el entrepaño del piso («" + PanelId + "», rol ENTREPANO): los pisos se dibujan y se cuentan sin él.");
                return notices;
            }

            string Cells<T>(IEnumerable<T> group, Func<T, int> cell) => MezzanineRules.CellsText(group.Select(cell).Distinct().OrderBy(one => one).ToList());
            var unheld = new List<(int Floor, int Cell, MezzaninePanelSupport Support, MezzanineBeam Beam)>();
            var fields = Collect(assembly, unheld);
            foreach (var group in unheld.GroupBy(one => (one.Floor, one.Support, one.Beam)).OrderBy(group => group.Key.Floor).ThenBy(group => group.Key.Support.Line).ThenBy(group => group.Key.Support.Face))
                notices.Add("Piso " + (group.Key.Floor + 1) + ", " + NameOf(rack, group.Key.Support) + ", celda " + Cells(group, one => one.Cell)
                    + (group.Key.Beam == MezzanineBeam.None ? ": no lleva larguero, y ahí no se ponen entrepaños."
                        : ": su larguero «" + MezzanineCatalog.LabelOf(group.Key.Beam) + "» no tiene dónde apoyar los entrepaños de ese lado, y ahí no se ponen."));

            // Over a larguero with an angle, where the two sides meet wherever they go; as many at each side, they only clear each other with fewer.
            var width = WidthOf(assembly.Catalog);
            var met = new List<(int Floor, MezzaninePanelSupport Support, int Cell, bool AsMany)>();
            foreach (var cell in fields.GroupBy(field => (field.Floor, field.Cell)))
                foreach (var shared in cell.SelectMany(field => new[] { (Support: field.Left, Field: field), (Support: field.Right, Field: field) }).GroupBy(one => one.Support).Where(one => one.Count() > 1))
                {
                    var sides = shared.Select(one => one.Field).ToList();
                    if (Clearance(sides[0].Along, sides[1].Along) < width - 1e-6) met.Add((cell.Key.Floor, shared.Key, cell.Key.Cell, sides[0].Along.Count == sides[1].Along.Count));
                }

            foreach (var group in met.GroupBy(one => (one.Floor, one.Support)).OrderBy(group => group.Key.Floor).ThenBy(group => group.Key.Support.Line).ThenBy(group => group.Key.Support.Face))
                notices.Add("Piso " + (group.Key.Floor + 1) + ", " + NameOf(rack, group.Key.Support) + ", celda " + Cells(group, one => one.Cell)
                    + ": los entrepaños de los dos lados de su larguero se enciman. "
                    + (group.All(one => one.AsMany) ? "Pon menos de los dos lados." : "Pon el mismo número de los dos lados, o menos."));

            // More than fit side by side in their cell: each one is as wide as the piece.
            var crowded = fields.Where(field => field.Along.Count > 1 && field.Along[1] - field.Along[0] < width - 1e-6).ToList();
            foreach (var group in crowded.GroupBy(field => (field.Floor, field.InAisle, field.Index)).OrderBy(group => group.Key.Floor).ThenBy(group => group.Key.Index).ThenBy(group => group.Key.InAisle))
                notices.Add("Piso " + (group.Key.Floor + 1) + ", " + (group.Key.InAisle ? "pasillo entre " + rack.Lines[group.Key.Index - 1].Name + " y " + rack.Lines[group.Key.Index].Name : "dentro de la línea " + rack.Lines[group.Key.Index].Name)
                    + ", celda " + Cells(group, field => field.Cell) + ": no caben tantos entrepaños, y se enciman unos con otros. Pon menos.");
            return notices;
        }

        // «línea A, cara de arriba»; a line of posts has one larguero only.
        private static string NameOf(MezzanineRack rack, MezzaninePanelSupport support) =>
            "línea " + rack.Lines[support.Line].Name + (rack.Lines[support.Line].Kind == MezzanineLineKind.Posts ? string.Empty : support.Face == MezzanineFace.Up ? ", cara de arriba" : ", cara de abajo");

        /// <summary>The height the origin of an entrepaño goes at in a front: the one of the top of the larguero it rests on, seen from the front.</summary>
        public static double FrontTop(MezzanineAssembly assembly, MezzaninePanelSupport support, int cell, int floor)
        {
            var (beam, peralte) = BeamOf(assembly.Rack, support, cell, floor);
            return assembly.FloorY(floor) + Resolve(assembly.Catalog.ConnectionLayout.FindConnectionLayout(MezzanineCatalog.IdOf(beam), SelectiveRackDefaults.BeamProfileStartPoint, SelectiveRackDefaults.View), peralte).Y;
        }

        /// <summary>The largueros a line has: those of the two faces of a rack, the only one of a line of posts.</summary>
        public static IEnumerable<MezzaninePanelSupport> SupportsOf(MezzanineRack rack, int line) => MezzanineRules.FacesOf(rack.Lines[line].Kind).Select(face => new MezzaninePanelSupport(line, face));

        // Each field that has floor and two lines to hold it; the ones whose largueros have nowhere to rest them go to unheld.
        private static IReadOnlyList<MezzaninePanelField> Collect(MezzanineAssembly assembly, List<(int Floor, int Cell, MezzaninePanelSupport Support, MezzanineBeam Beam)> unheld)
        {
            var fields = new List<MezzaninePanelField>();
            var (rack, catalog) = (assembly.Rack, assembly.Catalog);
            if (PieceOf(catalog) == null) return fields;
            var width = WidthOf(catalog);
            var slots = SlotsOf(rack);
            for (var floor = 0; floor < rack.FloorCount; floor++)
                for (var cell = 0; cell < rack.CellCount; cell++)
                    foreach (var (inAisle, index, left, right, joists) in Candidates(rack, cell, floor))
                    {
                        var count = MezzanineRules.JoistsIn(joists, assembly.PostXs[cell + 1] - assembly.PostXs[cell]);
                        if (count <= 0) continue;
                        var (from, to) = (Rest(assembly, left, cell, floor, Lateral, +1), Rest(assembly, right, cell, floor, Lateral, -1));
                        if (from == null || to == null || to.Value.X <= from.Value.X)
                        {
                            if (from == null) unheld?.Add((floor, cell, left, BeamOf(rack, left, cell, floor).Beam));
                            if (to == null) unheld?.Add((floor, cell, right, BeamOf(rack, right, cell, floor).Beam));
                            continue;
                        }

                        var (planFrom, planTo) = (Rest(assembly, left, cell, floor, Plan, +1), Rest(assembly, right, cell, floor, Plan, -1));
                        var hasPlan = planFrom != null && planTo != null && planTo.Value.X > planFrom.Value.X;
                        var shared = IsShared(assembly, left, cell, floor) || IsShared(assembly, right, cell, floor);
                        var place = !shared ? 0.5 : slots[(inAisle, index)] % 2 == 0 ? 0.25 : 0.75;
                        var (middle, length) = ((assembly.PostXs[cell] + assembly.PostXs[cell + 1]) / 2, assembly.LengthOf(cell));
                        var room = Math.Max(0.0, length - width);
                        List<double> Spread(double at) => Enumerable.Range(0, count).Select(one => middle - room / 2 + room * (one + at) / count).ToList();

                        // The ones at the other side of a larguero with an angle are already placed: where these meet them, they go to the place nearest
                        // to their turn where none does; and where there is none, as far from them as they can.
                        var before = fields.LastOrDefault(one => one.Floor == floor && one.Cell == cell && one.Right == left);
                        if (before != null && IsShared(assembly, left, cell, floor) && Clearance(Spread(place), before.Along) < width - 1e-6)
                        {
                            var turn = place;
                            place = Enumerable.Range(20, 61).Select(step => step / 100.0).Select(at => (At: at, Gap: Clearance(Spread(at), before.Along)))
                                .OrderByDescending(one => one.Gap >= width - 1e-6).ThenBy(one => one.Gap >= width - 1e-6 ? Math.Abs(one.At - turn) : -one.Gap).First().At;
                        }

                        fields.Add(new MezzaninePanelField(floor, cell, inAisle, index, left, right)
                        {
                            Start = from.Value.X,
                            Length = to.Value.X - from.Value.X,
                            PlanStart = hasPlan ? planFrom.Value.X : from.Value.X,
                            PlanLength = hasPlan ? planTo.Value.X - planFrom.Value.X : to.Value.X - from.Value.X,
                            Top = assembly.FloorY(floor) + Math.Max(from.Value.Y, to.Value.Y),
                            Along = Spread(place),
                        });
                    }

            return fields;
        }

        // The fields of a cell at a floor, across: the aisle before each line, then the inside of the line if it is a rack. An aisle held by IPR beams, or
        // with one line only at its sides, has none: the page already says that floor has support on one side.
        private static IEnumerable<(bool InAisle, int Index, MezzaninePanelSupport Left, MezzaninePanelSupport Right, MezzanineJoists Joists)> Candidates(MezzanineRack rack, int cell, int floor)
        {
            for (var aisle = 0; aisle <= rack.Lines.Count; aisle++)
            {
                var one = rack.Aisles[aisle];
                if (!MezzanineRules.IsEdge(rack, aisle) && one.Use == MezzanineAisleUse.Aisle && one.Support == MezzanineAisleSupport.Joists
                    && MezzanineRules.HasFloor(rack, aisle, cell, floor) && MezzanineRules.Has(rack, aisle - 1, cell) && MezzanineRules.Has(rack, aisle, cell))
                    yield return (true, aisle, BackOf(rack, aisle - 1), new MezzaninePanelSupport(aisle, MezzanineFace.Up), one.Joists);

                if (aisle < rack.Lines.Count && rack.Lines[aisle].Kind == MezzanineLineKind.Rack && MezzanineRules.HasInside(MezzanineRules.TypeAt(rack, aisle, cell), floor))
                    yield return (false, aisle, new MezzaninePanelSupport(aisle, MezzanineFace.Up), new MezzaninePanelSupport(aisle, MezzanineFace.Down), rack.InsideJoists);
            }
        }

        // The larguero of a line toward the next one: the back face of a rack, the only larguero of a line of posts.
        private static MezzaninePanelSupport BackOf(MezzanineRack rack, int line) =>
            new MezzaninePanelSupport(line, rack.Lines[line].Kind == MezzanineLineKind.Rack ? MezzanineFace.Down : MezzanineFace.Up);

        // How near the ones of one side come to the ones of the other, along the cell.
        private static double Clearance(IReadOnlyList<double> one, IReadOnlyList<double> other) =>
            one.Count == 0 || other.Count == 0 ? double.PositiveInfinity : one.Min(a => other.Min(b => Math.Abs(a - b)));

        // Each field gets a number across, one after the other; two that share a larguero are always next to each other, so one is even and the other odd.
        private static Dictionary<(bool InAisle, int Index), int> SlotsOf(MezzanineRack rack)
        {
            var slots = new Dictionary<(bool, int), int>();
            for (var aisle = 0; aisle <= rack.Lines.Count; aisle++)
            {
                slots[(true, aisle)] = slots.Count;
                if (aisle < rack.Lines.Count && rack.Lines[aisle].Kind == MezzanineLineKind.Rack) slots[(false, aisle)] = slots.Count;
            }

            return slots;
        }

        private static (MezzanineBeam Beam, double Peralte) BeamOf(MezzanineRack rack, MezzaninePanelSupport support, int cell, int floor)
        {
            var beam = MezzanineRules.BeamAt(rack, support.Line, cell, floor, support.Face);
            return (beam, MezzanineCatalog.PeralteOf(beam, rack.Floors[floor].BeamPeralte));
        }

        // Whether the larguero has rest points toward both its sides: the entrepaños of the two sides hang from its top.
        private static bool IsShared(MezzanineAssembly assembly, MezzaninePanelSupport support, int cell, int floor) =>
            Rest(assembly, support, cell, floor, Lateral, +1) != null && Rest(assembly, support, cell, floor, Lateral, -1) != null;

        /// <summary>
        /// Where the rest point of a larguero that looks that way (+1: toward the next lines) is in a view, across from the upper face of the first line, with the
        /// height of the top of the larguero in the cut; null when it has none. The LATERAL points say which way each one looks, from the start of the profile.
        /// </summary>
        private static (double X, double Y)? Rest(MezzanineAssembly assembly, MezzaninePanelSupport support, int cell, int floor, string view, int toward)
        {
            var (rack, layout) = (assembly.Rack, assembly.Catalog.ConnectionLayout);
            var (beam, peralte) = BeamOf(rack, support, cell, floor);
            var id = MezzanineCatalog.IdOf(beam);
            var start = id == null ? null : layout.FindConnectionLayout(id, SelectiveRackDefaults.BeamProfileStartPoint, Lateral);
            if (start == null) return null;

            // The larguero of the upper face hangs from its outer side toward the next lines; the one of the lower face is its mirror.
            var back = support.Face == MezzanineFace.Down;
            var outer = assembly.LineYs[support.Line] + (back ? assembly.DepthOf(support.Line) : 0.0);
            var origin = view == Plan ? outer + (back ? -1 : 1) * PlanTroquel(assembly, support.Line, cell) : outer;
            var top = Resolve(start, peralte);
            foreach (var name in Rests)
            {
                var lateral = layout.FindConnectionLayout(id, name, Lateral);
                if (lateral == null || Math.Sign(Resolve(lateral, peralte).X - top.X) * (back ? -1 : 1) != toward) continue;
                var point = view == Lateral ? lateral : layout.FindConnectionLayout(id, name, view);
                if (point == null) return null;
                return (origin + (back ? -1 : 1) * Resolve(point, peralte).X, top.Y);
            }

            return null;
        }

        // Where the plan of the Selectivo puts its largueros: on the troquel of the post, as SelectivePlantaBuilder does.
        private static double PlanTroquel(MezzanineAssembly assembly, int line, int cell)
        {
            var post = MezzanineRules.FrameAt(assembly.Rack, line, cell).PostId;
            return SelectivePostGeometry.Resolve(assembly.Catalog.ConnectionLayout.FindConnectionLayout(post, SelectiveRackDefaults.PostBeamPoint, Plan),
                new Dictionary<string, double> { [SelectiveRackDefaults.PeralteParam] = assembly.Rack.PostPeralte }).X;
        }

        private static (double X, double Y) Resolve(ConnectionLayoutEntry entry, double peralte)
        {
            if (entry == null) return (0.0, 0.0);
            var point = SelectivePostGeometry.Resolve(entry, new Dictionary<string, double> { [SelectiveRackDefaults.PeralteParam] = peralte });
            return (point.X, point.Y);
        }
    }
}
