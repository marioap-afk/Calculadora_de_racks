using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using RackCad.Application.Bom;
using RackCad.Application.Catalogs;
using RackCad.Application.Drawing;
using RackCad.Application.Geometry;
using RackCad.Application.RackFrames;
using RackCad.Application.Systems.Dynamic;
using RackCad.Application.Systems.Larguero;
using RackCad.Application.Systems.Mezzanine;
using RackCad.Application.Systems.Selective;
using RackCad.Application.Systems.Shared;
using RackCad.Domain.Systems.Dynamic;
using RackCad.Domain.Systems.PickTower;
using RackCad.Domain.Systems.Selective;

namespace RackCad.Application.Systems.PickTower
{
    /// <summary>
    /// One larguero of the floor of an aisle, or one rail of its railing: it goes from one line of its front to the other at a post, which is at
    /// <see cref="Position"/> from side A. The one at the right post of a header looks the other way.
    /// </summary>
    public sealed record PickTowerFloorBeam(int Front, int Level, double Position, bool IsRight, double Elevation, string BeamId, double Length, double Peralte, bool IsRail);

    /// <summary>
    /// A floor without a break: from the first of its largueros to the last one, its cover from <see cref="Under"/> to <see cref="Walked"/>.
    /// <see cref="Posts"/> are the places of its largueros.
    /// </summary>
    public sealed record PickTowerFloorStretch(int Front, int Level, IReadOnlyList<double> Posts, double Elevation, double Under, double Walked)
    {
        public double From => Posts[0];

        public double To => Posts[Posts.Count - 1];
    }

    /// <summary>
    /// I-79 (Lote 12): the entrepaños of a floor between two of its largueros, the one at <see cref="From"/> and the one at <see cref="To"/>, hung as
    /// the mezzanine hangs them (<see cref="MezzaninePanels"/>): their origin on the rest point of the first one that looks at the second, at the
    /// height of the top of the two (<see cref="Top"/>), and their LONGITUD from one rest point to the other. <see cref="Start"/> and
    /// <see cref="Length"/> are those of the cut, <see cref="PlanStart"/> and <see cref="PlanLength"/> those of the plan, and <see cref="Along"/> the
    /// middle of each one along its front. Seen from a face they are on the larguero of that face, as in the mezzanine (<c>MezzaninePanels.FrontTop</c>):
    /// <see cref="TopAtFrom"/> and <see cref="TopAtTo"/> are the tops of the larguero of each end, seen from the front.
    /// </summary>
    public sealed record PickTowerFloorPanels(int Front, int Level, double From, double To, double Elevation, double Start, double Length, double PlanStart,
        double PlanLength, double Top, IReadOnlyList<double> Along, double TopAtFrom, double TopAtTo);

    /// <summary>The words of the floors of the aisles.</summary>
    public static class PickTowerFloorText
    {
        /// <summary>The name of a cover, the one of the mezzanine.</summary>
        public static string NameOf(PickTowerDeck deck) => deck switch
        {
            PickTowerDeck.Chipboard => "Aglomerado 38 mm",
            PickTowerDeck.Sheet => "Lámina antiderrapante",
            PickTowerDeck.Grating => "Rejilla",
            PickTowerDeck.Mdf => "MDF",
            PickTowerDeck.Resindek => "Resindek",
            PickTowerDeck.SteelDeck => "Losacero",
            _ => "Sin cubierta",
        };
    }

    /// <summary>
    /// I-79 (Lote 11, ADR-0082): the floors of the aisles of a tower, once for the views, the page and the BOM. Its largueros are the blocks RackCad
    /// already has, hung where the Selectivo hangs its own; which one goes where is the rule of the mezzanine: with floor at both sides of the post,
    /// the escalón with an angle; at the ends of the floor, the escalón. Lote 12: the floor rests on the entrepaños of the mezzanine, hung from
    /// the rest points of those largueros (<see cref="PickTowerFloorPanels"/>), and the cover goes on them. The cover has no block: it is lines in
    /// the views and a piece in the BOM, with the names of the mezzanine.
    /// </summary>
    internal sealed class PickTowerFloorPlan
    {
        /// <summary>The thickness of the cover, as in the mezzanine (inches).</summary>
        internal const double DeckThickness = 1.5;

        /// <summary>The least room between what is walked on and the hole of the lowest rail, as in the mezzanine (inches).</summary>
        private const double UnderLowestRail = 1.0625;

        internal const double RailPeralte = 3;

        private const double Tolerance = 1e-6;

        private const string LateralView = DynamicRackDefaults.IntermediateBeamView;
        private const string FrontalView = SelectiveRackDefaults.View;
        private const string PlantaView = "PLANTA";

        private readonly PickTowerPlans _plans;
        private readonly PickTowerRack _rack;
        private readonly PickTowerFloors _floors;
        private readonly RackCatalog _catalog;
        private readonly List<PickTowerFloorBeam> _beams = new List<PickTowerFloorBeam>();
        private readonly List<PickTowerFloorStretch> _stretches = new List<PickTowerFloorStretch>();
        private readonly List<PickTowerFloorPanels> _panels = new List<PickTowerFloorPanels>();
        private readonly List<PickTowerIssue> _issues = new List<PickTowerIssue>();

        public PickTowerFloorPlan(PickTowerPlans plans)
        {
            _plans = plans;
            _rack = plans.Rack;
            _floors = plans.Rack.Floors;
            _catalog = plans.Catalog;
            if (!Cells().Any()) return;

            var frame = plans.Frame(_rack.Height);
            PostId = DynamicFrontGeometry.PostId(frame, _catalog);
            Troquel = RackTroqueles.OfPost(_catalog, PostId);
            if (_rack.DerivedPostReinforced) _primaryMate = DynamicDerivedPostGeometry.PrimaryMate(frame, _catalog, PostId);
            var rules = HeaderConstructionRules.For(_rack.Construction);
            var peralte = new Dictionary<string, double> { [SelectiveRackDefaults.PeralteParam] = DynamicFrontGeometry.PostPeralte(frame, _catalog, PostId) };
            _hole = SelectivePostGeometry.Resolve(_catalog.ConnectionLayout.FindConnectionLayout(PostId, rules.PostBeamPoint, FrontalView), peralte);
            _holeInPlan = SelectivePostGeometry.Resolve(_catalog.ConnectionLayout.FindConnectionLayout(PostId, rules.PostBeamPoint, PlantaView), peralte);

            Edge = Choice(_floors.EdgeBeamId, RackLargueroShape.Escalon);
            Inner = Choice(_floors.InnerBeamId, RackLargueroShape.EscalonConAngulo);
            _panel = _floors.Joists > 0 ? MezzaninePanels.PieceOf(_catalog) : null;
            if (_floors.Joists > 0 && _panel == null)
                Say("Piso de los pasillos: el catálogo no tiene el entrepaño del piso («" + MezzaninePanels.PanelId + "», rol ENTREPANO): los pisos se dibujan y se cuentan sin él.",
                    isError: false);
            Place();
        }

        /// <summary>The entrepaño of the catalog, when the floors take some and the catalog has it.</summary>
        private readonly ProfileCatalogEntry _panel;

        private readonly Point2D _hole;
        private readonly Point2D _holeInPlan;

        // I-79 Lote 15: how far before its place the primary profile of a reinforced derived post starts; none when the posts are not reinforced.
        private readonly Point2D? _primaryMate;

        /// <summary>
        /// The posts of a line where the largueros of a floor hang: a reinforced derived post holds them on its primary profile, as it holds the
        /// intermediate largueros of the Dinámico (I-72, decisions §38), and not on the place between its two profiles.
        /// </summary>
        private List<PickTowerPost> PostsOf(int line) => _plans.Layout.PostsOf(line)
            .Select(post => post.IsLoose && _primaryMate is { } mate ? post with { Position = DynamicDerivedPostGeometry.Resolve(post.Position, true, mate).PrimaryOrigin.X } : post)
            .ToList();

        /// <summary>The post of the tower, and its troquel.</summary>
        public string PostId { get; }

        public RackTroquel Troquel { get; }

        /// <summary>The larguero at the ends of a floor, which is the one of its railing too; null when no larguero of the catalog goes on the post.</summary>
        public BeamProfileCatalogEntry Edge { get; }

        /// <summary>The one with floor at both sides.</summary>
        public BeamProfileCatalogEntry Inner { get; }

        public IReadOnlyList<PickTowerFloorBeam> Beams => _beams;

        public IReadOnlyList<PickTowerFloorStretch> Stretches => _stretches;

        /// <summary>The entrepaños of every floor, from each larguero to the next one.</summary>
        public IReadOnlyList<PickTowerFloorPanels> Panels => _panels;

        /// <summary>What is wrong in the floors, or is worth saying, that only the catalog and the place of each piece tell.</summary>
        public IReadOnlyList<PickTowerIssue> Issues => _issues;

        // Every level of every aisle with a floor.
        private IEnumerable<(int Front, int Level)> Cells() =>
            from front in Enumerable.Range(1, _rack.Fronts.Count)
            from level in Enumerable.Range(1, Math.Max(0, _rack.LevelCount - 1))
            where _rack.HasFloorAt(front, level)
            select (front, level);

        // ------------------------------------------------------------------ which larguero

        // A chosen one is never changed for another: one that does not go on the post is said, and the tower is not produced.
        private BeamProfileCatalogEntry Choice(string chosen, RackLargueroShape shape)
        {
            if (!string.IsNullOrWhiteSpace(chosen))
            {
                var beam = _catalog.BeamProfiles.FirstOrDefault(one => string.Equals(one?.Id?.Trim(), chosen.Trim(), StringComparison.OrdinalIgnoreCase));
                if (beam != null && RackTroqueles.Goes(_catalog, beam.Id, Troquel)) return beam;
                Say((beam == null ? "Piso de los pasillos: el larguero «" + chosen + "» no está en el catálogo." : "Piso de los pasillos: el larguero «" + beam.Label + "» no va en "
                    + RackTroqueles.NameOf(Troquel) + ", que es el del poste.") + " Elige otro, o «Automático».", isError: true);
                return null;
            }

            var found = RackTroqueles.Automatic(_catalog, Troquel, shape);
            if (found == null) Say("Piso de los pasillos: el catálogo no tiene largueros de " + RackTroqueles.NameOf(Troquel) + " para este poste.", isError: true);
            return found;
        }

        private void Say(string text, bool isError)
        {
            if (_issues.All(issue => issue.Text != text)) _issues.Add(new PickTowerIssue(isError ? PickTowerIssueSeverity.Error : PickTowerIssueSeverity.Warning, null, text));
        }

        /// <summary>The peralte a larguero is made with: the one asked for, or the nearest it has.</summary>
        internal static double PeralteOf(BeamProfileCatalogEntry beam, double wanted)
        {
            var made = PeralteList.Parse(beam?.Peraltes);
            return made.Count == 0 ? wanted : made.OrderBy(one => Math.Abs(one - wanted)).First();
        }

        // ------------------------------------------------------------------ where

        /// <summary>The hole nearest to an elevation: every post of an aisle hangs the larguero at the same height, counted from the floor.</summary>
        private double Hole(double elevation)
        {
            var pitch = RackTroqueles.PitchOf(Troquel);
            return _hole.Y + Math.Max(0, Math.Round((elevation - _hole.Y) / pitch, MidpointRounding.AwayFromZero)) * pitch;
        }

        private double RiseOf(BeamProfileCatalogEntry beam) => SelectivePostGeometry.BeamProfileStartY(_catalog, beam.Id, 0, FrontalView);

        private void Place()
        {
            if (Edge == null || Inner == null) return;
            foreach (var (beam, wanted) in new[] { (Edge, _floors.BeamPeralte), (Inner, _floors.BeamPeralte) }.Distinct())
                if (Math.Abs(PeralteOf(beam, wanted) - wanted) > Tolerance)
                    this.Say("Piso de los pasillos: el larguero «" + beam.Label + "» no se hace con peralte " + PickTowerNumbers.Inches(wanted) + ": va con "
                        + PickTowerNumbers.Inches(PeralteOf(beam, wanted)) + ".", isError: false);

            var apart = RiseOf(Inner) - RiseOf(Edge);
            if (Math.Abs(apart) > Tolerance)
                this.Say("Piso de los pasillos: el larguero de en medio queda " + PickTowerNumbers.Inches(Math.Abs(apart)) + (apart > 0 ? " más arriba" : " más abajo")
                    + " que el de las orillas, y la cubierta no se apoya en los dos. Elige dos que queden a la misma altura, o «Automático».", isError: false);

            var tooShort = new List<(int Front, int Level, double Needed, double Top)>();
            var none = new List<(int Front, int Level, bool InTunnel)>();
            var under = new List<(int Front, int Level, int Next)>();
            var over = new List<(int Front, int Level, int Below)>();
            foreach (var cells in Cells().GroupBy(cell => cell.Front))
            {
                var posts = PostsOf(cells.Key - 1);
                var after = PostsOf(cells.Key);
                var floors = cells.OrderBy(cell => cell.Level).Select(cell => Placed(cells.Key, cell.Level, posts, after)).ToList();
                for (var n = 0; n < floors.Count; n++)
                {
                    var floor = floors[n];
                    // Two floors drawn at some post: the larguero of this one needs its place over the cover of the one below.
                    if (floors.Take(n).LastOrDefault(one => one.Stands.Zip(floor.Stands, (a, b) => a && b).Any(both => both)) is { } below && floor.Under - Deepest < below.Walked - Tolerance)
                        over.Add((floor.Front, floor.Level, below.Level));
                    // A railing ends at the header or at the floor over it, where there is one.
                    (double Room, int? Next) RoomAt(int post) => floors.Skip(n + 1).FirstOrDefault(one => one.Stands[post]) is { } next
                        && next.Under - PeralteOf(Edge, _floors.BeamPeralte) is var bottom && bottom < TopAt(posts, after, post) ? (bottom, next.Level) : (TopAt(posts, after, post), null);

                    var any = false;
                    for (var first = 0; first < posts.Count; first++)
                    {
                        if (!floor.Stands[first]) continue;
                        var last = first;
                        while (last + 1 < posts.Count && floor.Stands[last + 1]) last++;
                        if (last > first)
                        {
                            any = true;
                            Stretch(floor, posts, first, last, RoomAt, tooShort, under);
                        }

                        first = last;
                    }

                    if (!any) none.Add((floor.Front, floor.Level, floor.InTunnel));
                }
            }

            foreach (var group in over.GroupBy(one => (one.Level, one.Below)))
                Say(group.Key.Level, group.Select(one => one.Front), "el piso del pasillo se encima con el del " + PickTowerRules.LevelName(group.Key.Below).ToLowerInvariant()
                    + ". Súbelo, o quítale el piso a uno de los dos.", isError: true);
            foreach (var group in none.GroupBy(one => (one.Level, one.InTunnel)))
                Say(group.Key.Level, group.Select(one => one.Front), group.Key.InTunnel ? "el piso del pasillo queda dentro de un túnel, y no se dibuja. Súbelo, o quítaselo en «Matriz»."
                    : "ningún poste llega al piso del pasillo, y no se dibuja. Sube las cabeceras de sus líneas en «Avanzado», o quítale el piso en «Matriz».");
            foreach (var group in tooShort.GroupBy(one => one.Level))
                Say(group.Key, group.Select(one => one.Front), "el barandal del pasillo necesita cabeceras de " + PickTowerNumbers.Inches(group.Max(one => one.Needed)) + " y llegan a " + PickTowerNumbers.Inches(group.Min(one => one.Top))
                    + ": se dibujan solo los travesaños que caben. Súbelas en «Avanzado».");
            foreach (var group in under.Where(one => !over.Contains((one.Front, one.Next, one.Level))).GroupBy(one => (one.Level, one.Next)))
                Say(group.Key.Level, group.Select(one => one.Front), "el barandal del pasillo llega al piso del " + PickTowerRules.LevelName(group.Key.Next).ToLowerInvariant()
                    + ": se dibujan solo los travesaños que caben. Baja su altura, o separa los dos pisos.");
            // One for each larguero, and not one for each level: on a post of round troquel, until the catalog has its larguero with an angle, every
            // tower has them. When its fields are not the same at every level, each level says its own.
            foreach (var group in _unheld.GroupBy(one => one.Beam))
            {
                var places = group.GroupBy(one => (one.Level, one.Front)).Select(place => (place.Key.Level, place.Key.Front, Pairs: PairsText(place.Select(one => one.Post)))).ToList();
                var why = group.Key.Id == Inner.Id && InnerIsInstead
                    ? "porque el catálogo todavía no tiene el " + RackTroqueles.NameOf(RackLargueroShape.EscalonConAngulo) + " de " + RackTroqueles.NameOf(Troquel) + ", y el «" + group.Key.Label
                      + "», que va en su lugar, no tiene dónde apoyarlos de ese lado"
                    : "porque el larguero «" + group.Key.Label + "» no tiene dónde apoyarlos de ese lado";
                string Text(string pairs) => "entre los postes " + pairs + " (contados desde el lado A) no van entrepaños, " + why + ". Ahí la cubierta no tiene en qué apoyarse, y el BOM no los cuenta.";
                if (places.Select(place => place.Pairs).Distinct().Count() == 1) this.Say("Piso de los pasillos: " + Text(places[0].Pairs), isError: false);
                else foreach (var level in places.GroupBy(place => (place.Level, place.Pairs)).OrderBy(one => one.Key.Level)) Say(level.Key.Level, level.Select(place => place.Front), Text(level.Key.Pairs));
            }
            foreach (var group in _met.GroupBy(one => one.Level))
                Say(group.Key, group.Select(one => one.Front), "los entrepaños de los dos lados de un larguero con ángulo se enciman. Pon menos por frente.");
            foreach (var group in _crowded.GroupBy(one => one.Level))
                Say(group.Key, group.Select(one => one.Front), "no caben tantos entrepaños por frente, y se enciman unos con otros. Pon menos.");

            void Say(int level, IEnumerable<int> fronts, string text, bool isError = false) => _issues.Add(new PickTowerIssue(isError ? PickTowerIssueSeverity.Error : PickTowerIssueSeverity.Warning, level,
                PickTowerRules.FrontsText(fronts.Distinct().ToList()) + ", " + PickTowerRules.LevelName(level).ToLowerInvariant() + ": " + text));
        }

        // The floor of a level of an aisle: where its largueros hang, what they hold and the posts they go on.
        private sealed record FloorOf(int Front, int Level, double Elevation, double Under, double Walked, bool[] Stands, bool InTunnel);

        // The larguero of the floor that goes down the most.
        private double Deepest => Math.Max(PeralteOf(Edge, _floors.BeamPeralte), PeralteOf(Inner, _floors.BeamPeralte));

        private static double TopAt(IReadOnlyList<PickTowerPost> before, IReadOnlyList<PickTowerPost> after, int post) => Math.Min(before[post].Span.Top, after[post].Span.Top);

        private FloorOf Placed(int front, int level, IReadOnlyList<PickTowerPost> before, IReadOnlyList<PickTowerPost> after)
        {
            var elevation = Hole(_floors.ElevationAt(level) ?? _plans.Layout.ElevationOf(level));
            var under = elevation + Math.Max(RiseOf(Edge), RiseOf(Inner)); // the top of the largueros; the entrepaños and the cover go over it

            // As the beds do, a floor with something under the free height of the tunnels stays out of the tunnel across of its front, also of one so narrow
            // that its two lines of posts go down to the ground.
            bool InTunnel(PickTowerZone zone) => under - Deepest < _rack.TunnelClear - Tolerance
                && ((zone == PickTowerZone.SideA && _rack.TunnelAt(PickTowerSide.A, front) != null) || (zone == PickTowerZone.SideB && _rack.TunnelAt(PickTowerSide.B, front) != null));
            var inTunnel = before.Select(post => InTunnel(post.Module.Zone)).ToArray();
            var stands = Enumerable.Range(0, before.Count).Select(post => !inTunnel[post] && elevation >= Math.Max(before[post].Span.Base, after[post].Span.Base) - Tolerance
                && under <= TopAt(before, after, post) + Tolerance).ToArray();
            return new FloorOf(front, level, elevation, under, under + PanelRise + (_floors.Deck == PickTowerDeck.None ? 0 : DeckThickness), stands, inTunnel.Any(one => one));
        }

        private void Stretch(FloorOf floor, IReadOnlyList<PickTowerPost> posts, int first, int last, Func<int, (double Room, int? Next)> roomAt,
            ICollection<(int, int, double, double)> tooShort, ICollection<(int, int, int)> under)
        {
            var (front, level, elevation) = (floor.Front, floor.Level, floor.Elevation);
            var opening = _plans.Lines[front] - _plans.Lines[front - 1];
            double LengthOf(BeamProfileCatalogEntry beam) => opening - 2 * (_hole.X + CatalogLookup.Local(_catalog, beam.Id, SelectiveRackDefaults.BeamProfileStartPoint, FrontalView).X);
            for (var i = first; i <= last; i++)
            {
                // A larguero looks to the inside of its header, as in the Selectivo. The two posts of a header are as high, so a floor begins at a left one and
                // ends at a right one: the larguero of each end always looks to the floor.
                var beam = i > first && i < last ? Inner : Edge;
                _beams.Add(new PickTowerFloorBeam(front, level, posts[i].Position, posts[i].IsRight, elevation, beam.Id, LengthOf(beam), PeralteOf(beam, _floors.BeamPeralte), false));
            }

            _stretches.Add(new PickTowerFloorStretch(front, level, posts.Skip(first).Take(last - first + 1).Select(post => post.Position).ToList(), elevation, floor.Under + PanelRise,
                floor.Walked));
            Hang(floor, posts, first, last, LengthOf);
            var rails = Rails(floor.Walked);
            if (rails.Count == 0) return;
            foreach (var i in new[] { first, last })
            {
                var (room, next) = roomAt(i);
                foreach (var rail in rails.Where(rail => rail + RiseOf(Edge) <= room + Tolerance))
                    _beams.Add(new PickTowerFloorBeam(front, level, posts[i].Position, posts[i].IsRight, rail, Edge.Id, LengthOf(Edge), PeralteOf(Edge, RailPeralte), true));
                var needed = rails[rails.Count - 1] + RiseOf(Edge);
                if (needed <= room + Tolerance) continue;
                if (next.HasValue) under.Add((front, level, next.Value));
                else tooShort.Add((front, level, needed, room));
            }
        }

        // The rule of the mezzanine: the highest rail has its upper edge as near as the holes allow to the height asked for, the lowest one goes in the
        // first hole that clears the floor, and the others are shared out between them.
        private IReadOnlyList<double> Rails(double walked)
        {
            if (_floors.Rails <= 0) return Array.Empty<double>();
            var pitch = RackTroqueles.PitchOf(Troquel);
            double NotUnder(double elevation) => _hole.Y + Math.Max(0, Math.Ceiling((elevation - _hole.Y) / pitch - Tolerance)) * pitch;
            var lowest = NotUnder(walked + UnderLowestRail);
            var highest = Math.Max(lowest, Hole(walked + _floors.RailHeight - RiseOf(Edge)));
            if (_floors.Rails == 1) return new[] { highest };
            return Enumerable.Range(0, _floors.Rails).Select(rail => Hole(lowest + (highest - lowest) * rail / (_floors.Rails - 1))).Distinct().OrderBy(rail => rail).ToList();
        }

        // ------------------------------------------------------------------ the entrepaños

        private static readonly string[] Rests = { MezzaninePanels.StepRest, MezzaninePanels.AngleRest };

        private readonly List<(int Level, int Front, int Post, BeamProfileCatalogEntry Beam)> _unheld = new List<(int, int, int, BeamProfileCatalogEntry)>();

        /// <summary>Whether the larguero in between is the escalón because the catalog has no larguero with an angle for the troquel of the post.</summary>
        private bool InnerIsInstead => string.IsNullOrWhiteSpace(_floors.InnerBeamId) && RackTroqueles.BeamFor(_catalog, Troquel, RackLargueroShape.EscalonConAngulo) == null;

        // «2-3», «2-3, 4-5 y 6-7»: the posts of each field, counted from 1.
        private static string PairsText(IEnumerable<int> fields)
        {
            var pairs = fields.Distinct().OrderBy(one => one).Select(one => (one + 1).ToString(CultureInfo.InvariantCulture) + "-" + (one + 2).ToString(CultureInfo.InvariantCulture)).ToList();
            return pairs.Count == 1 ? pairs[0] : string.Join(", ", pairs.Take(pairs.Count - 1)) + " y " + pairs[^1];
        }
        private readonly List<(int Level, int Front)> _met = new List<(int, int)>();
        private readonly List<(int Level, int Front)> _crowded = new List<(int, int)>();

        /// <summary>What the cover rises over the top of the largueros: the sheet of the entrepaños, when there are some.</summary>
        private double PanelRise => _panel == null ? 0 : MezzaninePanels.ThicknessOf(_catalog);

        // Between each two largueros of a stretch, as many as the page says in each front, shared out in its length less the width of one. Over a
        // larguero with rest points at both its sides, the hooks of the two sides would meet: the ones of one side go a quarter of their spacing to
        // one end and the ones of the other side a quarter to the other end, as in the mezzanine.
        private void Hang(FloorOf floor, IReadOnlyList<PickTowerPost> posts, int first, int last, Func<BeamProfileCatalogEntry, double> lengthOf)
        {
            if (_panel == null) return;
            BeamProfileCatalogEntry BeamAt(int i) => i > first && i < last ? Inner : Edge;
            var (count, width) = (_floors.Joists, MezzaninePanels.WidthOf(_catalog));
            var middle = (_plans.Lines[floor.Front - 1] + _plans.Lines[floor.Front]) / 2;
            PickTowerFloorPanels before = null;
            for (var i = first; i < last; i++)
            {
                var (left, right) = ((BeamAt(i), posts[i]), (BeamAt(i + 1), posts[i + 1]));
                var (start, end) = (Rest(left, LateralView, +1), Rest(right, LateralView, -1));
                if (start == null || end == null || end.Value.X <= start.Value.X)
                {
                    if (start == null) _unheld.Add((floor.Level, floor.Front, i, left.Item1));
                    if (end == null) _unheld.Add((floor.Level, floor.Front, i, right.Item1));
                    before = null;
                    continue;
                }

                var (planStart, planEnd) = (Rest(left, PlantaView, +1), Rest(right, PlantaView, -1));
                var hasPlan = planStart != null && planEnd != null && planEnd.Value.X > planStart.Value.X;
                var place = !IsShared(left) && !IsShared(right) ? 0.5 : (i - first) % 2 == 0 ? 0.25 : 0.75;
                var room = Math.Max(0.0, Math.Min(lengthOf(left.Item1), lengthOf(right.Item1)) - width);
                var along = Enumerable.Range(0, count).Select(one => middle - room / 2 + room * (one + place) / count).ToList();
                var panels = new PickTowerFloorPanels(floor.Front, floor.Level, posts[i].Position, posts[i + 1].Position, floor.Elevation, start.Value.X, end.Value.X - start.Value.X,
                    hasPlan ? planStart.Value.X : start.Value.X, hasPlan ? planEnd.Value.X - planStart.Value.X : end.Value.X - start.Value.X,
                    floor.Elevation + Math.Max(start.Value.Y, end.Value.Y), along, floor.Elevation + RiseOf(left.Item1), floor.Elevation + RiseOf(right.Item1));
                _panels.Add(panels);
                if (along.Count > 1 && along[1] - along[0] < width - Tolerance) _crowded.Add((floor.Level, floor.Front));
                if (before != null && IsShared(left) && Clearance(before.Along, along) < width - Tolerance) _met.Add((floor.Level, floor.Front));
                before = panels;
            }
        }

        // Whether a larguero has rest points toward both its sides: the entrepaños of the two sides hang from its top.
        private bool IsShared((BeamProfileCatalogEntry Beam, PickTowerPost Post) at) => Rest(at, LateralView, +1) != null && Rest(at, LateralView, -1) != null;

        // How near the ones of one side come to the ones of the other, along the front.
        private static double Clearance(IReadOnlyList<double> one, IReadOnlyList<double> other) =>
            one.Count == 0 || other.Count == 0 ? double.PositiveInfinity : one.Min(a => other.Min(b => Math.Abs(a - b)));

        /// <summary>
        /// Where the rest point of a larguero that looks that way (+1: toward side B) is in a view, from side A, with the height of the top of the larguero
        /// over where it hangs; null when it has none. The LATERAL points say which way each one looks, from the start of its profile; the one of a right
        /// post is mirrored, as its block.
        /// </summary>
        private (double X, double Y)? Rest((BeamProfileCatalogEntry Beam, PickTowerPost Post) at, string view, int toward)
        {
            var (beam, post) = at;
            var layout = _catalog.ConnectionLayout;
            var peralte = new Dictionary<string, double> { [SelectiveRackDefaults.PeralteParam] = PeralteOf(beam, _floors.BeamPeralte) };
            var start = layout.FindConnectionLayout(beam.Id, SelectiveRackDefaults.BeamProfileStartPoint, LateralView);
            if (start == null) return null;
            var sign = post.IsRight ? -1 : 1;
            var top = SelectivePostGeometry.Resolve(start, peralte);
            foreach (var name in Rests)
            {
                var lateral = layout.FindConnectionLayout(beam.Id, name, LateralView);
                if (lateral == null || Math.Sign(SelectivePostGeometry.Resolve(lateral, peralte).X - top.X) * sign != toward) continue;
                var point = view == LateralView ? lateral : layout.FindConnectionLayout(beam.Id, name, view);
                if (point == null) return null;
                var origin = view == PlantaView ? post.Position + sign * _holeInPlan.X : post.Position;
                return (origin + sign * SelectivePostGeometry.Resolve(point, peralte).X, top.Y);
            }

            return null;
        }

        // ------------------------------------------------------------------ the views

        /// <summary>The largueros and the rails of a front in the cut, and its entrepaños: they are one behind the other, and one of each two largueros is seen.</summary>
        public IEnumerable<HeaderBlockInstance> Lateral(int front) =>
            _beams.Where(beam => beam.Front == front).Select(beam => Block(beam, LateralView, new Point2D(beam.Position, beam.Elevation), beam.IsRight, hasLength: false))
                .Concat(_panels.Where(one => one.Front == front).SelectMany(one => PanelBlocks(LateralView, one.Length, new[] { new Point2D(one.Start, one.Top) })));

        /// <summary>The ones at a face, seen from the front, and the entrepaños that rest on its larguero, seen from their end.</summary>
        public IEnumerable<HeaderBlockInstance> Frontal(PickTowerSide side) =>
            _beams.Where(beam => Math.Abs(beam.Position - FaceAt(side)) < Tolerance)
                .Select(beam => Block(beam, FrontalView, new Point2D(_plans.Lines[beam.Front - 1] + _hole.X, beam.Elevation), false, hasLength: true))
                .Concat(_panels.Where(one => Math.Abs((side == PickTowerSide.A ? one.From : one.To) - FaceAt(side)) < Tolerance)
                    .SelectMany(one => PanelBlocks(FrontalView, 0, one.Along.Select(x => new Point2D(x, side == PickTowerSide.A ? one.TopAtFrom : one.TopAtTo)))));

        /// <summary>The largueros of a level from above, and its entrepaños; a rail is over the larguero of its post.</summary>
        public IEnumerable<HeaderBlockInstance> Plan(int level) =>
            _beams.Where(beam => beam.Level == level && !beam.IsRail).Select(beam => Block(beam, PlantaView,
                new Point2D(beam.Position + (beam.IsRight ? -_holeInPlan.X : _holeInPlan.X), _plans.Lines[beam.Front - 1] + _holeInPlan.Y), beam.IsRight, hasLength: true))
                .Concat(_panels.Where(one => one.Level == level).SelectMany(one => PanelBlocks(PlantaView, one.PlanLength, one.Along.Select(y => new Point2D(one.PlanStart, y)))));

        // Entrepaños that are equal, each with its origin on a place; none where the catalog has no block for the view.
        private IEnumerable<HeaderBlockInstance> PanelBlocks(string view, double length, IEnumerable<Point2D> places)
        {
            var block = _catalog.Blocks.FindBlock(MezzaninePanels.PanelId, view)?.BlockName;
            if (string.IsNullOrWhiteSpace(block)) yield break;
            var origin = CatalogLookup.Local(_catalog, MezzaninePanels.PanelId, MezzaninePanels.OriginPoint, view);
            foreach (var place in places)
            {
                var piece = new HeaderBlockInstance
                {
                    Role = HeaderBlockRole.FloorPanel,
                    PieceId = MezzaninePanels.PanelId,
                    BlockName = block,
                    View = view,
                    Insertion = new Point2D(place.X - origin.X, place.Y - origin.Y),
                    ConnectionAnchor = place,
                };
                if (length > 0) piece.DynamicParameters[SelectiveRackDefaults.LengthParam] = Math.Round(length, 4);
                yield return piece;
            }
        }

        private HeaderBlockInstance Block(PickTowerFloorBeam beam, string view, Point2D at, bool mirrored, bool hasLength)
        {
            var instance = new HeaderBlockInstance
            {
                Role = HeaderBlockRole.Beam,
                PieceId = beam.BeamId,
                BlockName = CatalogLookup.Block(_catalog, beam.BeamId, view),
                View = view,
                Insertion = at,
                ConnectionAnchor = at,
                MirroredX = mirrored,
            };
            if (hasLength) instance.DynamicParameters[SelectiveRackDefaults.LengthParam] = beam.Length;
            instance.DynamicParameters[SelectiveRackDefaults.PeralteParam] = beam.Peralte;
            return instance;
        }

        private double FaceAt(PickTowerSide side) => side == PickTowerSide.A ? 0 : _plans.Layout.TotalDepth;

        /// <summary>The cover of a front in the cut.</summary>
        public IEnumerable<PickTowerLine> LateralLines(int front) => _stretches.Where(one => one.Front == front).SelectMany(one => Deck(one.From, one.Under, one.To, one.Walked));

        /// <summary>The cover of the floors that reach a face.</summary>
        public IEnumerable<PickTowerLine> FrontalLines(PickTowerSide side) => _stretches
            .Where(one => Math.Abs((side == PickTowerSide.A ? one.From : one.To) - FaceAt(side)) < Tolerance)
            .SelectMany(one => Deck(_plans.Lines[one.Front - 1] + _hole.X, one.Under, _plans.Lines[one.Front] - _hole.X, one.Walked));

        /// <summary>The cover of a level from above.</summary>
        public IEnumerable<PickTowerLine> PlanLines(int level) => _stretches.Where(one => one.Level == level)
            .SelectMany(one => Deck(one.From, _plans.Lines[one.Front - 1] + _hole.X, one.To, _plans.Lines[one.Front] - _hole.X));

        private static readonly IEnumerable<PickTowerLine> None = Array.Empty<PickTowerLine>();

        private IEnumerable<PickTowerLine> Deck(double x1, double y1, double x2, double y2) =>
            _floors.Deck == PickTowerDeck.None ? None : Box(PickTowerLineKind.Deck, x1, y1, x2, y2);

        private static IEnumerable<PickTowerLine> Box(PickTowerLineKind kind, double x1, double y1, double x2, double y2) => new[]
        {
            new PickTowerLine(x1, y1, x2, y1, kind), new PickTowerLine(x2, y1, x2, y2, kind), new PickTowerLine(x2, y2, x1, y2, kind), new PickTowerLine(x1, y2, x1, y1, kind),
        };

        // ------------------------------------------------------------------ the BOM

        /// <summary>The category of the entrepaños and the covers, the one of the mezzanine.</summary>
        internal const string Floor = "Piso";

        private const double SquareInchInMeters = 0.00064516;

        /// <summary>Its largueros, the ones of the railings too, its entrepaños by their LONGITUD, as the mezzanine counts them, and the square meters of each level.</summary>
        public IEnumerable<BomComponent> Components()
        {
            foreach (var group in _beams.GroupBy(beam => (beam.BeamId, Length: Math.Round(beam.Length, 4), beam.Peralte)))
                yield return LargueroBomBuilder.Component(_catalog, group.Key.BeamId, group.Key.Length, group.Key.Peralte, null, group.Count());
            var panel = _panels.Count == 0 ? null : _catalog.DescribeId(MezzaninePanels.PanelId);
            foreach (var same in _panels.GroupBy(one => Math.Round(one.Length, 2)))
                yield return Piece(MezzaninePanels.PanelId, panel, same.Key, same.Sum(one => one.Along.Count));
            if (_floors.Deck == PickTowerDeck.None) yield break;
            foreach (var level in _stretches.GroupBy(one => one.Level).OrderBy(group => group.Key))
            {
                var area = level.Sum(SquareMeters);
                var number = level.Key.ToString(CultureInfo.InvariantCulture);
                yield return Piece("CUBIERTA_PISO_" + number, "Cubierta del Piso " + number + ", " + PickTowerFloorText.NameOf(_floors.Deck) + " (m²)", 0,
                    Math.Max(1, (int)Math.Round(area, MidpointRounding.AwayFromZero)));
            }
        }

        // What is walked on: from its first larguero to the last one, between the posts of its two lines.
        private double SquareMeters(PickTowerFloorStretch one) =>
            (one.To - one.From) * (_plans.Lines[one.Front] - _plans.Lines[one.Front - 1] - 2 * _hole.X) * SquareInchInMeters;

        /// <summary>The square meters of all the floors of the tower.</summary>
        public double Area => _stretches.Sum(SquareMeters);

        private static BomComponent Piece(string id, string description, double length, int quantity) => new BomComponent
        {
            Category = Floor,
            ProfileId = id,
            Description = description,
            Length = length,
            Quantity = quantity,
            Pieces = new[] { new BomLine { Category = Floor, ProfileId = id, Description = description, Length = length, Quantity = 1 } },
        };
    }
}
