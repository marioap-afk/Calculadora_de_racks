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
    /// the escalón with an angle; at the ends of the floor, the escalón. The joists and the cover
    /// have no block: they are lines in the views and pieces in the BOM, with the names of the mezzanine.
    /// </summary>
    internal sealed class PickTowerFloorPlan
    {
        /// <summary>The height of a joist and the thickness of the cover over it, as in the mezzanine (inches).</summary>
        internal const double JoistHeight = 1.5;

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
            var rules = HeaderConstructionRules.For(_rack.Construction);
            var peralte = new Dictionary<string, double> { [SelectiveRackDefaults.PeralteParam] = DynamicFrontGeometry.PostPeralte(frame, _catalog, PostId) };
            _hole = SelectivePostGeometry.Resolve(_catalog.ConnectionLayout.FindConnectionLayout(PostId, rules.PostBeamPoint, FrontalView), peralte);
            _holeInPlan = SelectivePostGeometry.Resolve(_catalog.ConnectionLayout.FindConnectionLayout(PostId, rules.PostBeamPoint, PlantaView), peralte);

            Edge = Choice(_floors.EdgeBeamId, RackLargueroShape.Escalon);
            Inner = Choice(_floors.InnerBeamId, RackLargueroShape.EscalonConAngulo);
            Place();
        }

        private readonly Point2D _hole;
        private readonly Point2D _holeInPlan;

        /// <summary>The post of the tower, and its troquel.</summary>
        public string PostId { get; }

        public RackTroquel Troquel { get; }

        /// <summary>The larguero at the ends of a floor, which is the one of its railing too; null when no larguero of the catalog goes on the post.</summary>
        public BeamProfileCatalogEntry Edge { get; }

        /// <summary>The one with floor at both sides.</summary>
        public BeamProfileCatalogEntry Inner { get; }

        public IReadOnlyList<PickTowerFloorBeam> Beams => _beams;

        public IReadOnlyList<PickTowerFloorStretch> Stretches => _stretches;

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
                var posts = _plans.Layout.PostsOf(cells.Key - 1).ToList();
                var after = _plans.Layout.PostsOf(cells.Key).ToList();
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
            var under = elevation + Math.Max(RiseOf(Edge), RiseOf(Inner));

            // As the beds do, a floor with something under the free height of the tunnels stays out of the tunnel across of its front, also of one so narrow
            // that its two lines of posts go down to the ground.
            bool InTunnel(PickTowerZone zone) => under - Deepest < _rack.TunnelClear - Tolerance
                && ((zone == PickTowerZone.SideA && _rack.TunnelAt(PickTowerSide.A, front) != null) || (zone == PickTowerZone.SideB && _rack.TunnelAt(PickTowerSide.B, front) != null));
            var inTunnel = before.Select(post => InTunnel(post.Module.Zone)).ToArray();
            var stands = Enumerable.Range(0, before.Count).Select(post => !inTunnel[post] && elevation >= Math.Max(before[post].Span.Base, after[post].Span.Base) - Tolerance
                && under <= TopAt(before, after, post) + Tolerance).ToArray();
            return new FloorOf(front, level, elevation, under, under + (_floors.Deck == PickTowerDeck.None ? 0 : DeckThickness), stands, inTunnel.Any(one => one));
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

            _stretches.Add(new PickTowerFloorStretch(front, level, posts.Skip(first).Take(last - first + 1).Select(post => post.Position).ToList(), elevation, floor.Under, floor.Walked));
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

        // ------------------------------------------------------------------ the views

        /// <summary>The largueros and the rails of a front in the cut.</summary>
        public IEnumerable<HeaderBlockInstance> Lateral(int front) =>
            _beams.Where(beam => beam.Front == front).Select(beam => Block(beam, LateralView, new Point2D(beam.Position, beam.Elevation), beam.IsRight, hasLength: false));

        /// <summary>The ones at a face, seen from the front.</summary>
        public IEnumerable<HeaderBlockInstance> Frontal(PickTowerSide side) =>
            _beams.Where(beam => Math.Abs(beam.Position - FaceAt(side)) < Tolerance)
                .Select(beam => Block(beam, FrontalView, new Point2D(_plans.Lines[beam.Front - 1] + _hole.X, beam.Elevation), false, hasLength: true));

        /// <summary>The largueros of a level from above; a rail is over the larguero of its post.</summary>
        public IEnumerable<HeaderBlockInstance> Plan(int level) =>
            _beams.Where(beam => beam.Level == level && !beam.IsRail).Select(beam => Block(beam, PlantaView,
                new Point2D(beam.Position + (beam.IsRight ? -_holeInPlan.X : _holeInPlan.X), _plans.Lines[beam.Front - 1] + _holeInPlan.Y), beam.IsRight, hasLength: true));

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

        /// <summary>The cover and the joists of a front in the cut.</summary>
        public IEnumerable<PickTowerLine> LateralLines(int front) => _stretches.Where(one => one.Front == front).SelectMany(one =>
            Deck(one.From, one.Under, one.To, one.Walked).Concat(_floors.Joists > 0 ? Box(PickTowerLineKind.Joist, one.From, one.Under - JoistHeight, one.To, one.Under) : None));

        /// <summary>The cover of the floors that reach a face.</summary>
        public IEnumerable<PickTowerLine> FrontalLines(PickTowerSide side) => _stretches
            .Where(one => Math.Abs((side == PickTowerSide.A ? one.From : one.To) - FaceAt(side)) < Tolerance)
            .SelectMany(one => Deck(_plans.Lines[one.Front - 1] + _hole.X, one.Under, _plans.Lines[one.Front] - _hole.X, one.Walked));

        /// <summary>The cover and the joists of a level from above.</summary>
        public IEnumerable<PickTowerLine> PlanLines(int level)
        {
            foreach (var one in _stretches.Where(one => one.Level == level))
            {
                var (from, to) = (_plans.Lines[one.Front - 1], _plans.Lines[one.Front]);
                foreach (var line in Deck(one.From, from + _hole.X, one.To, to - _hole.X)) yield return line;
                for (var joist = 0; joist < _floors.Joists; joist++)
                {
                    var y = from + (to - from) * (joist + 0.5) / _floors.Joists;
                    yield return new PickTowerLine(one.From, y, one.To, y, PickTowerLineKind.Joist);
                }
            }
        }

        private static readonly IEnumerable<PickTowerLine> None = Array.Empty<PickTowerLine>();

        private IEnumerable<PickTowerLine> Deck(double x1, double y1, double x2, double y2) =>
            _floors.Deck == PickTowerDeck.None ? None : Box(PickTowerLineKind.Deck, x1, y1, x2, y2);

        private static IEnumerable<PickTowerLine> Box(PickTowerLineKind kind, double x1, double y1, double x2, double y2) => new[]
        {
            new PickTowerLine(x1, y1, x2, y1, kind), new PickTowerLine(x2, y1, x2, y2, kind), new PickTowerLine(x2, y2, x1, y2, kind), new PickTowerLine(x1, y2, x1, y1, kind),
        };

        // ------------------------------------------------------------------ the BOM

        /// <summary>The category of the joists and the covers, the one of the mezzanine.</summary>
        internal const string Floor = "Piso";

        internal const string JoistId = "CARGADOR_LAMINA_CAL_14";

        private const double SquareInchInMeters = 0.00064516;

        /// <summary>Its largueros, the ones of the railings too, its joists from larguero to larguero and the square meters of each level.</summary>
        public IEnumerable<BomComponent> Components()
        {
            foreach (var group in _beams.GroupBy(beam => (beam.BeamId, Length: Math.Round(beam.Length, 4), beam.Peralte)))
                yield return LargueroBomBuilder.Component(_catalog, group.Key.BeamId, group.Key.Length, group.Key.Peralte, null, group.Count());
            if (_floors.Joists > 0)
                foreach (var group in _stretches.SelectMany(one => one.Posts.Zip(one.Posts.Skip(1), (from, to) => Math.Round(to - from, 4))).GroupBy(length => length))
                    yield return Piece(JoistId, "Cargador de lámina cal. 14", group.Key, group.Count() * _floors.Joists);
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
