using System;
using System.Collections.Generic;
using System.Linq;
using RackCad.Application.Catalogs;
using RackCad.Application.Drawing;
using RackCad.Application.Geometry;
using RackCad.Application.RackFrames;
using RackCad.Application.Systems.Dynamic;
using RackCad.Application.Systems.Selective;
using RackCad.Domain.Systems.PickTower;
using RackCad.Domain.Systems.Selective;

namespace RackCad.Application.Systems.PickTower
{
    /// <summary>
    /// One safety piece of a tower: its family, on which line of posts (0 is before front 1), at which face, and for a deflector its level (0 = the
    /// floor) and how high it starts. <see cref="Length"/> is the one drawn; 0 when the block has none. <see cref="LooksAfter"/>: the guard is
    /// turned to the fronts after its line.
    /// </summary>
    public sealed record PickTowerSafetyPiece(string Family, string ElementId, int Line, PickTowerSide Side, int Level, double Elevation, double Length, bool LooksAfter = false);

    /// <summary>
    /// I-79 (Lote 9, ADR-0081): the botas, lateral guards, deflectors and forklift defenses of a tower, each piece once: the cut, the two faces, the
    /// plans and the BOM read this list, so they cannot disagree. Each piece goes where the engine of the Dinámico puts its own, at the two faces.
    /// The entrance guides are not here: they belong to their bed, and the engine of the Dinámico draws and counts them with it.
    /// </summary>
    internal sealed class PickTowerSafetyPlan
    {
        private const string LateralView = DynamicSafetyLateralBuilder.View;
        private const string FrontalView = SelectiveRackDefaults.View;
        private const string PlantaView = "PLANTA";

        private static readonly PickTowerSide[] Sides = { PickTowerSide.A, PickTowerSide.B };

        private readonly PickTowerPlans _plans;
        private readonly PickTowerRack _rack;
        private readonly RackCatalog _catalog;
        private IReadOnlyList<PickTowerSafetyPiece> _pieces;
        private (string PlateId, Point2D Troquel)? _post;

        public PickTowerSafetyPlan(PickTowerPlans plans)
        {
            _plans = plans;
            _rack = plans.Rack;
            _catalog = plans.Catalog;
            Guide = Of(SelectiveSafetyDefaults.GuiaType);
        }

        /// <summary>Placed when a view or the BOM asks: the beds they go under ask this plan for their guides first.</summary>
        public IReadOnlyList<PickTowerSafetyPiece> Pieces => _pieces ??= _rack.Safety?.Count > 0 ? Place().ToList() : Array.Empty<PickTowerSafetyPiece>();

        // The base plate of the posts, and where a beam hooks on them seen from the front.
        private (string PlateId, Point2D Troquel) Post
        {
            get
            {
                if (_post.HasValue) return _post.Value;
                var frame = _plans.Frame(_rack.Height);
                var postId = DynamicFrontGeometry.PostId(frame, _catalog);
                var entry = _catalog.ConnectionLayout.FindConnectionLayout(postId, HeaderConstructionRules.For(_rack.Construction).PostBeamPoint, FrontalView);
                var troquel = SelectivePostGeometry.Resolve(entry,
                    new Dictionary<string, double> { [SelectiveRackDefaults.PeralteParam] = DynamicFrontGeometry.PostPeralte(frame, _catalog, postId) });
                _post = (DynamicFrontGeometry.PlateId(frame, _catalog), troquel);
                return _post.Value;
            }
        }

        /// <summary>The entrance guide chosen, or null.</summary>
        public SelectiveSafetySelection Guide { get; }

        public bool IsGuided(int front, int level) => Guide != null && Guide.GuiaEntradaAt(front - 1, level);

        public SelectiveSafetySelection Of(string family) => SelectiveSafetyFamilies.SelectedOfType(_rack.Safety, _catalog.SafetyElements, family);

        // ------------------------------------------------------------------ which pieces

        private IEnumerable<PickTowerSafetyPiece> Place()
        {
            var boot = Of(SelectiveSafetyDefaults.BotaType);
            var guard = Of(SelectiveSafetyDefaults.LateralType);
            var deflector = Of(SelectiveSafetyDefaults.DesviadorType);
            var defense = Of(SelectiveSafetyDefaults.DefensaType);
            for (var line = 0; line <= _rack.Fronts.Count; line++)
            {
                if (!PickTowerLayout.LineExists(_rack, line)) continue;
                var boots = boot?.BootFacesAt(line);
                var guards = PickTowerSafetyRules.GuardAt(guard, _rack, line);
                foreach (var side in Sides)
                {
                    if (PickTowerSafetyRules.StandsOnFloor(_rack, line, side))
                    {
                        // The guard covers the headers of its side, up to the tunnel, and stands for the bota of its face (as in a Dinámico).
                        if (PickTowerSafetyRules.IsOn(guards, side))
                            yield return new PickTowerSafetyPiece(SelectiveSafetyDefaults.LateralType, guard.ElementId, line, side, -1, 0, DepthOf(side),
                                PickTowerSafetyRules.GuardLooksAfter(_rack, line));
                        else if (side == PickTowerSide.A ? boots?.Near == true : boots?.Far == true)
                            yield return new PickTowerSafetyPiece(SelectiveSafetyDefaults.BotaType, boot.ElementId, line, side, -1, 0, 0);
                        var length = PickTowerSafetyRules.DefenseAt(defense, _rack, line, side);
                        if (length > 0) yield return new PickTowerSafetyPiece(SelectiveSafetyDefaults.DefensaType, defense.ElementId, line, side, -1, 0, length);
                    }

                    if (deflector == null || !PickTowerSafetyRules.IsOn(deflector.SideForPost(line), side)) continue;
                    for (var level = 0; level < _rack.LevelCount; level++)
                        if (deflector.DesviadorAt(line, level) && DeflectorAt(deflector, line, level, side) is double elevation)
                            yield return new PickTowerSafetyPiece(SelectiveSafetyDefaults.DesviadorType, deflector.ElementId, line, side, level, elevation, LengthOf(deflector));
                }
            }
        }

        private double DepthOf(PickTowerSide side)
        {
            var zone = side == PickTowerSide.A ? PickTowerZone.SideA : PickTowerZone.SideB;
            return _plans.Layout.Modules.Where(module => module.Zone == zone).Sum(module => module.Depth);
        }

        private static double LengthOf(SelectiveSafetySelection deflector) => SelectiveDesviadorPlan.IsValidEvenAbove8(deflector.DesviadorLongitud)
            ? deflector.DesviadorLongitud
            : SelectiveSafetyDefaults.DesviadorLongitud;

        /// <summary>Where the deflector of a level can go on a face of a line of posts: null where nothing is loaded beside it, or its post is not there.</summary>
        internal double? DeflectorAt(SelectiveSafetySelection deflector, int line, int level, PickTowerSide side)
        {
            var fronts = new[] { line, line + 1 }.Where(front => PickTowerSafetyRules.IsWorkedAt(_rack, front, level, side)).ToList();
            if (fronts.Count == 0) return null;
            if (level == 0)
                return !PickTowerSafetyRules.StandsOnFloor(_rack, line, side) ? null
                    : Post.Troquel.Y + (SelectiveDesviadorPlan.IsValidEvenAbove8(deflector.DesviadorPrimerNivelAltura)
                        ? deflector.DesviadorPrimerNivelAltura
                        : SelectiveSafetyDefaults.DesviadorPrimerNivelAltura);
            // Under the lowest beam of the two fronts that share the post.
            var beams = fronts.SelectMany(front => _plans.BedsAt(front, level))
                .SelectMany(key => side == PickTowerSide.A ? _plans.BedOf(key).FaceA : _plans.BedOf(key).FaceB)
                .Where(piece => piece.Role == HeaderBlockRole.Beam).Select(piece => piece.Insertion.Y).ToList();
            if (beams.Count == 0) return null;
            var elevation = beams.Min() - SelectiveDesviadorPlan.BeamYOffset;
            return PickTowerLayout.IsLineRaised(_rack, line, side) && elevation < _plans.Layout.Across.Base ? null : elevation;
        }

        // ------------------------------------------------------------------ where each view puts them

        /// <summary>The pieces of a line of posts in the lateral.</summary>
        public IReadOnlyList<HeaderBlockInstance> Lateral(int line)
        {
            var pieces = Pieces.Where(piece => piece.Line == line).ToList();
            if (pieces.Count == 0) return Array.Empty<HeaderBlockInstance>();
            var cut = _plans.Cut(PickTowerLayout.IsLineRaised(_rack, line, PickTowerSide.A), PickTowerLayout.IsLineRaised(_rack, line, PickTowerSide.B)).Flatten().Instances;
            return Drawn(pieces, LateralView, piece =>
            {
                var face = FaceAt(piece.Side);
                if (piece.Family == SelectiveSafetyDefaults.DesviadorType) return (new Point2D(face, piece.Elevation), IsB(piece), false);
                var plate = Nearest(cut, HeaderBlockRole.BasePlate, face)?.Insertion ?? new Point2D(face, 0);
                if (piece.Family != SelectiveSafetyDefaults.DefensaType) return (plate, IsB(piece), false);
                var post = Nearest(cut, HeaderBlockRole.Post, face)?.ConnectionAnchor ?? new Point2D(face, 0);
                var offset = CatalogLookup.Local(_catalog, piece.ElementId, DynamicForkliftDefensePlan.PostOriginPoint, LateralView);
                return (new Point2D(post.X + (IsB(piece) ? -offset.X : offset.X), plate.Y + offset.Y), IsB(piece), false);
            });
        }

        /// <summary>The pieces of a face, seen from the front.</summary>
        public IReadOnlyList<HeaderBlockInstance> Frontal(PickTowerSide side)
        {
            var plate = CatalogLookup.Local(_catalog, Post.PlateId, SelectiveRackDefaults.PlateMatePoint, FrontalView);
            return Drawn(Pieces.Where(piece => piece.Side == side).ToList(), FrontalView, piece =>
            {
                var post = _plans.Lines[piece.Line];
                if (piece.Family == SelectiveSafetyDefaults.DesviadorType) return (new Point2D(post + Post.Troquel.X, piece.Elevation), false, false);
                if (piece.Family == SelectiveSafetyDefaults.LateralType) return (new Point2D(post - plate.X, -plate.Y), piece.LooksAfter, false);
                if (piece.Family == SelectiveSafetyDefaults.BotaType) return (new Point2D(post - plate.X, -plate.Y), IsB(piece), false);
                var offset = CatalogLookup.Local(_catalog, piece.ElementId, DynamicForkliftDefensePlan.PostOriginPoint, FrontalView);
                return (new Point2D(post + (IsB(piece) ? -offset.X : offset.X), offset.Y - plate.Y), IsB(piece), false);
            });
        }

        /// <summary>The pieces of the plan of a level: on the floor, what stands there too.</summary>
        public IReadOnlyList<HeaderBlockInstance> Plan(int level)
        {
            var plate = CatalogLookup.Local(_catalog, Post.PlateId, SelectiveRackDefaults.PlateMatePoint, PlantaView);
            return Drawn(Pieces.Where(piece => piece.Level == level || (level == 0 && piece.Level < 0)).ToList(), PlantaView, piece =>
            {
                var post = _plans.Lines[piece.Line];
                var face = FaceAt(piece.Side);
                if (piece.Family == SelectiveSafetyDefaults.DesviadorType) return (new Point2D(face, post), IsB(piece), false);
                var offset = piece.Family == SelectiveSafetyDefaults.DefensaType
                    ? CatalogLookup.Local(_catalog, piece.ElementId, DynamicForkliftDefensePlan.PostOriginPoint, PlantaView)
                    : new Point2D(-plate.X, -plate.Y);
                return (new Point2D(face + (IsB(piece) ? -offset.X : offset.X), post + offset.Y), IsB(piece), piece.LooksAfter);
            });
        }

        private double FaceAt(PickTowerSide side) => side == PickTowerSide.A ? 0 : _plans.Layout.TotalDepth;

        private static bool IsB(PickTowerSafetyPiece piece) => piece.Side == PickTowerSide.B;

        private static HeaderBlockInstance Nearest(IReadOnlyList<HeaderBlockInstance> cut, HeaderBlockRole role, double face) =>
            cut.Where(piece => piece.Role == role && Math.Abs(piece.ConnectionAnchor.X - face) <= 1e-4).OrderBy(piece => piece.ConnectionAnchor.Y).FirstOrDefault();

        private IReadOnlyList<HeaderBlockInstance> Drawn(IReadOnlyList<PickTowerSafetyPiece> pieces, string view,
            Func<PickTowerSafetyPiece, (Point2D At, bool MirroredX, bool MirroredY)> place)
        {
            var drawn = new List<HeaderBlockInstance>();
            foreach (var piece in pieces)
            {
                var block = CatalogLookup.Block(_catalog, piece.ElementId, view);
                if (string.IsNullOrWhiteSpace(block)) continue;
                var (at, mirroredX, mirroredY) = place(piece);
                var instance = new HeaderBlockInstance
                {
                    Role = HeaderBlockRole.Safety,
                    PieceId = piece.ElementId,
                    BlockName = block,
                    View = view,
                    Insertion = at,
                    ConnectionAnchor = at,
                    MirroredX = mirroredX,
                    MirroredY = mirroredY,
                };
                if (piece.Length > 0) instance.DynamicParameters[SelectiveRackDefaults.LengthParam] = piece.Length;
                drawn.Add(instance);
            }

            return drawn;
        }
    }
}
