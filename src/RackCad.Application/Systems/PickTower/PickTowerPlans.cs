using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using RackCad.Application.Catalogs;
using RackCad.Application.Drawing;
using RackCad.Application.Geometry;
using RackCad.Application.RackFrames;
using RackCad.Application.StructuralSections;
using RackCad.Application.Systems.Dynamic;
using RackCad.Application.Systems.FlowBed;
using RackCad.Application.Systems.PushBack;
using RackCad.Application.Systems.Selective;
using RackCad.Application.Systems.Shared;
using RackCad.Application.VentanaRackCad;
using RackCad.Domain.RackFrames;
using RackCad.Domain.Systems.Dynamic;
using RackCad.Domain.Systems.FlowBed;
using RackCad.Domain.Systems.PickTower;
using RackCad.Domain.Systems.PushBack;
using RackCad.Domain.Systems.Selective;
using RackCad.Domain.Systems.Shared;

namespace RackCad.Application.Systems.PickTower
{
    /// <summary>
    /// A bed of the tower as the engines of RackCad build it: its kind, the side it is loaded at, how many modules it takes from that side (all
    /// of them when it crosses the tower), the elevation of its lower end, its pallets, the width of its front and its entrance guides.
    /// </summary>
    internal readonly record struct PickTowerBedKey(PickTowerBedKind Kind, PickTowerSide LoadedAt, int Modules, double Elevation, int Pallets, double Width, bool Guided = false);

    /// <summary>
    /// I-79 (Lote 7, ADR-0076): the views of a tower made of the pieces RackCad already has. It computes no geometry of a header, a separator, a
    /// beam or a bed: it asks the engines of Dinámico and Push Back for them and only decides WHERE they go. What stands on a tunnel beam comes
    /// from the same engine with the headers cut to the height that is left, raised to the top of the beam. One instance is for one tower and
    /// keeps what it built, so the window, the drawing and the BOM read the same.
    /// </summary>
    public sealed class PickTowerPlans
    {
        /// <summary>A position of the engine against one of the tower (inches).</summary>
        private const double Near = 1.0;

        private readonly RackCatalog _catalog;
        private readonly Dictionary<double, DynamicRackSystem> _frames = new Dictionary<double, DynamicRackSystem>();
        private readonly Dictionary<double, DynamicRackSystem> _wholes = new Dictionary<double, DynamicRackSystem>();
        private readonly Dictionary<PickTowerBedKey, Bed> _beds = new Dictionary<PickTowerBedKey, Bed>();
        private readonly Dictionary<string, HeaderRunPlan> _cuts = new Dictionary<string, HeaderRunPlan>(StringComparer.Ordinal);
        private IReadOnlyList<double> _lines;
        private PickTowerSafetyPlan _safety;
        private PickTowerFloorPlan _floors;
        private PickTowerSteelPlan _steel;
        private readonly StructuralSectionCatalog _sections;
        private IReadOnlyList<PickTowerIssue> _issues;

        public PickTowerPlans(PickTowerRack rack, RackCatalog catalog)
            : this(rack, catalog, null)
        {
        }

        /// <summary>The same with the catalog of structural sections the steel of the tunnels takes (Lote 16); without it, it is read when the steel is on.</summary>
        public PickTowerPlans(PickTowerRack rack, RackCatalog catalog, StructuralSectionCatalog sections)
        {
            Rack = rack ?? throw new ArgumentNullException(nameof(rack));
            _catalog = catalog ?? throw new ArgumentNullException(nameof(catalog));
            _sections = sections;
            Layout = PickTowerLayout.Of(rack);
        }

        public PickTowerRack Rack { get; }

        public PickTowerLayout Layout { get; }

        internal RackCatalog Catalog => _catalog;

        /// <summary>The safety pieces of the tower.</summary>
        internal PickTowerSafetyPlan Safety => _safety ??= new PickTowerSafetyPlan(this);

        /// <summary>The floors of the aisles (Lote 11).</summary>
        internal PickTowerFloorPlan Floors => _floors ??= new PickTowerFloorPlan(this);

        /// <summary>The steel of the tunnels (Lote 16): the frames and beams of I-88 in their places; none with it off.</summary>
        internal PickTowerSteelPlan Steel => _steel ??= SteelPlan();

        /// <summary>Lote 16: how many rigid frames, loose beams and separators the steel of the tunnels has; none without it, or while it cannot be placed.</summary>
        public (int Frames, int Beams, int Ties) SteelCounts
        {
            get
            {
                var elements = Steel.Issues.Any(issue => issue.IsError) ? Array.Empty<PickTowerSteelElement>() : Steel.Elements;
                return (elements.Count(one => one.Kind == PickTowerSteelKind.Junction ? one.Kept != null : one.Frame != null),
                    elements.Count(one => one.Kind == PickTowerSteelKind.EdgeBeam || one.Kind == PickTowerSteelKind.Junction && one.Kept == null),
                    elements.Count(one => one.Kind is PickTowerSteelKind.CentralTie or PickTowerSteelKind.CrossTie));
            }
        }

        /// <summary>Lote 16: the free width between the columns of the frames of the central tunnel; null without them, or while the steel has errors.</summary>
        public double? SteelCentralFree => Steel.Issues.Any(issue => issue.IsError) ? null : Steel.CentralFree;

        /// <summary>The same along the tower, for each tunnel across with frames (by its index).</summary>
        public IReadOnlyDictionary<int, double> SteelCrossFree => Steel.Issues.Any(issue => issue.IsError) ? new Dictionary<int, double>() : Steel.CrossFree;

        private PickTowerSteelPlan SteelPlan()
        {
            if (!PickTowerSteelPlan.IsOn(Rack) || _sections != null) return new PickTowerSteelPlan(this, _sections, null);
            var load = StructuralSectionCatalogSource.TryLoad();
            return new PickTowerSteelPlan(this, load.Catalog, load.Detail);
        }

        /// <summary>The square meters someone walks on in the aisles; 0 with no floors.</summary>
        public double FloorArea => Floors.Area;

        /// <summary>What is wrong in the tower, or is worth saying, that only the catalog tells: its post, its template and its floors (Lote 11).</summary>
        public IReadOnlyList<PickTowerIssue> Issues => _issues ??= Refusals().Select(text => new PickTowerIssue(PickTowerIssueSeverity.Error, null, text))
            .Concat(Floors.Issues).Concat(Steel.Issues).Concat(PitchNotice()).Concat(HiddenSafety()).ToList();

        // A template is tried when it is chosen; a height written after it, or one a variable gives, may be one it does not go in.
        private IEnumerable<string> Refusals() => new[] { PickTowerPosts.Refusal(Rack, _catalog), PickTowerCabeceraTemplate.Misfit(Rack, _catalog) }.Where(text => text != null);

        // The beds are the ones of the Dinámico and the Push Back, which hang from a post by the pitch of its construction. Until they read its troquel, the
        // ones of a formed post with round holes are said (ADR-0082).
        private IEnumerable<PickTowerIssue> PitchNotice()
        {
            var post = PickTowerPosts.Of(Rack, _catalog);
            var pitch = RackTroqueles.PitchOf(RackTroqueles.OfPost(_catalog, post?.Id));
            var ofBeds = HeaderConstructionRules.For(Rack.Construction).PostPitch;
            if (post == null || Math.Abs(pitch - ofBeds) < 1e-9 || !Enumerable.Range(1, Rack.Fronts.Count).Any(front => Enumerable.Range(0, Rack.LevelCount).Any(level => BedsAt(front, level).Any())))
                yield break;
            yield return new PickTowerIssue(PickTowerIssueSeverity.Warning, null, "Poste: los troqueles de «" + post.Label + "» van cada " + PickTowerNumbers.Inches(pitch)
                + ", y las camas todavía se cuelgan cada " + PickTowerNumbers.Inches(ofBeds) + ": revisa la altura de sus largueros antes de fabricar. Los pisos de los pasillos sí siguen el troquel.");
        }

        // A cut that turned to show a height of its own may have been the only one with some safety piece.
        private IEnumerable<PickTowerIssue> HiddenSafety()
        {
            var away = Layout.LinesTurnedAway.ToList();
            if (away.Count == 0) yield break;
            static PickTowerSafetyPiece Alike(PickTowerSafetyPiece piece) => piece with { Line = 0, LooksAfter = false };
            var shown = Layout.CutLinesShown.ToHashSet();
            var seen = Safety.Pieces.Where(piece => shown.Contains(piece.Line)).Select(Alike).ToHashSet();
            var lines = Safety.Pieces.Where(piece => away.Contains(piece.Line) && !seen.Contains(Alike(piece))).Select(piece => piece.Line).Distinct().OrderBy(line => line).ToList();
            if (lines.Count > 0)
                yield return new PickTowerIssue(PickTowerIssueSeverity.Warning, null, "Avanzado: para enseñar las alturas propias, ningún corte muestra la seguridad de " + PickTowerRules.LinesText(lines)
                    + ". La planta y el BOM sí la llevan.");
        }

        /// <summary>Stops a view or a count of a tower that cannot be made with the pieces of the catalog, with its reason.</summary>
        internal void Require()
        {
            if (Issues.FirstOrDefault(issue => issue.IsError) is { } found) throw new RackOutputBlockedException(found.Text);
        }

        // ------------------------------------------------------------------ the structure

        /// <summary>The headers of one line of posts, of the given height, as the Dinámico resolves them.</summary>
        internal DynamicRackSystem Frame(double height) => _frames.TryGetValue(height, out var known)
            ? known
            : _frames[height] = Resolve(WithHeaders(Design(height, false, DynamicRackDefaults.DefaultFirstLevelHeight, Rack.PalletDepth,
                new[] { Front(1, Layout.Modules.Count, Rack.FrontWidth, true) }), height));

        /// <summary>Every line of posts of the tower, with the height given to all of its headers.</summary>
        private DynamicRackSystem Whole(double height) => _wholes.TryGetValue(height, out var known)
            ? known
            : _wholes[height] = Resolve(WithHeaders(Design(height, false, DynamicRackDefaults.DefaultFirstLevelHeight, Rack.PalletDepth,
                Rack.Fronts.Select(front => Front(1, Layout.Modules.Count, Rack.WidthOf(front), true)).ToArray()), height));

        // The headers are the ones of the template of the tower, when it has one, at the height they have there.
        private DynamicRackDesign WithHeaders(DynamicRackDesign design, double height)
        {
            design.CabeceraTemplate = PickTowerCabeceraTemplate.At(Rack, height);
            return design;
        }

        /// <summary>Where each line of posts is along the tower, line 0 first.</summary>
        public IReadOnlyList<double> Lines => _lines ??= DynamicFrontGeometry.Compute(Whole(Rack.Height), _catalog).PostPositions;

        /// <summary>The lateral of a line of posts: its headers, separators and loose posts, each where it stands and as high as it goes.</summary>
        internal HeaderRunPlan Cut(int line)
        {
            var posts = Layout.LineOf(line);
            if (_cuts.TryGetValue(posts.Key, out var known)) return known;
            var groups = new List<HeaderGroup>();
            var loose = new List<HeaderBlockInstance>();
            // One engine per height: what it draws of the other modules is of another one.
            foreach (var span in posts.Spans.Distinct())
            {
                var plan = new DynamicSystemLateralBuilder().Build(Frame(span.Height), _catalog, 0);
                foreach (var group in plan.Headers)
                {
                    if (!group.Instances.Any(IsFramePiece) || group.Instances.Any(IsContent)) continue;
                    var kept = group.Placements.Where(p => HeaderAt(p) is PickTowerModule module && posts.Spans[module.Index] == span)
                        .Select(p => new HeaderPlacement(p.InsertionX, p.Mirrored, p.InsertionY + span.Base)).ToList();
                    if (kept.Count > 0) groups.Add(new HeaderGroup(NameOf(group.Name, span), group.Instances, kept));
                }

                foreach (var instance in plan.LooseInstances)
                    if (IsFramePiece(instance) && posts.Spans[ModuleOf(instance).Index] == span) loose.Add(Moved(instance, 0, span.Base));
            }

            return _cuts[posts.Key] = new HeaderRunPlan(groups, loose);
        }

        // The block of a header says what is not usual in it: that it stands on a tunnel, and its height when it is its own.
        private string NameOf(string name, PickTowerSpan span) => name + (span.IsRaised ? " VIGA" : string.Empty)
            + (span.Top == Rack.Height ? string.Empty : " H" + Math.Round(span.Height).ToString(CultureInfo.InvariantCulture));

        // The header a placement of the engine is: a mirrored one hangs from its far end.
        private PickTowerModule HeaderAt(HeaderPlacement placement) => Layout.Modules.FirstOrDefault(module =>
            module.IsHeader && Math.Abs((placement.Mirrored ? module.End : module.Start) - placement.InsertionX) < Near);

        // A separator belongs to the module its middle is in; a loose post, to the separators it is between, which go from the same place to the same one.
        private PickTowerModule ModuleOf(HeaderBlockInstance instance)
        {
            if (instance.Role != HeaderBlockRole.Separator) return Layout.Modules.OrderBy(m => Math.Abs(m.Start - instance.Insertion.X)).First();
            var middle = instance.Insertion.X + (instance.MirroredX ? -0.5 : 0.5) * Parameter(instance, SelectiveRackDefaults.LengthParam);
            return Layout.Modules.LastOrDefault(m => m.Start <= middle) ?? Layout.Modules[0];
        }

        // ------------------------------------------------------------------ the beds

        /// <summary>What the tower draws and counts of one bed: its pieces in each view, in the coordinates of the tower, and its BOM.</summary>
        internal sealed class Bed
        {
            /// <summary>The pieces in the lateral.</summary>
            public IReadOnlyList<HeaderBlockInstance> Lateral { get; init; }

            /// <summary>Its pallets in the lateral, from its lower end.</summary>
            public IReadOnlyList<HeaderBlockInstance> Pallets { get; init; }

            /// <summary>Its end beams seen from side A and from side B, from the line of posts before its front; empty where it does not reach.</summary>
            public IReadOnlyList<HeaderBlockInstance> FaceA { get; init; }

            public IReadOnlyList<HeaderBlockInstance> FaceB { get; init; }

            /// <summary>Its beams in the plan, from the line of posts before its front.</summary>
            public IReadOnlyList<HeaderBlockInstance> Plan { get; init; }

            /// <summary>The engine that counts it.</summary>
            public DynamicRackSystem Dynamic { get; init; }

            public PushBackSystem PushBack { get; init; }
        }

        /// <summary>Every bed of a front on a level, in the order A, B or the one that crosses; pallets on the floor are not beds.</summary>
        internal IEnumerable<PickTowerBedKey> BedsAt(int front, int level)
        {
            var width = Rack.WidthOf(Rack.FrontAt(front));
            var elevation = Layout.ElevationOf(level);
            var through = PickTowerLayout.EffectiveThrough(Rack, front, level);
            if (through != null)
            {
                yield return new PickTowerBedKey(PickTowerBedKind.Dynamic, through.LoadedAtB ? PickTowerSide.B : PickTowerSide.A, Layout.Modules.Count, elevation, through.Pallets, width,
                    Safety.IsGuided(front, level));
                yield break;
            }

            foreach (var side in new[] { PickTowerSide.A, PickTowerSide.B })
            {
                var bed = PickTowerLayout.EffectiveBed(Rack, front, level, side);
                if (bed.Kind != PickTowerBedKind.PushBack && bed.Kind != PickTowerBedKind.Dynamic) continue;
                yield return new PickTowerBedKey(bed.Kind, side, Layout.ReachOf(front, level, side, bed).Modules, elevation, bed.Pallets, width,
                    bed.Kind == PickTowerBedKind.Dynamic && Safety.IsGuided(front, level));
            }
        }

        internal Bed BedOf(PickTowerBedKey key) => _beds.TryGetValue(key, out var known)
            ? known
            : _beds[key] = key.Kind == PickTowerBedKind.PushBack ? BuildPushBack(key) : BuildDynamic(key);

        // A Push Back starts at the face it is loaded at, so the engine reads the row from there and side B is drawn mirrored.
        private Bed BuildPushBack(PickTowerBedKey key)
        {
            var reversed = key.LoadedAt == PickTowerSide.B;
            var design = new PushBackDesign { Structure = BedDesign(key, reversed, 1) };
            foreach (var front in design.Structure.Fronts) design.Fronts.Add(new PushBackFrontConfig { DefaultPalletsDeep = front.PalletsDeep });
            var system = new PushBackResolver(_catalog).Resolve(design);
            var front0 = system.Structure.Fronts[0];
            var axis = PushBackFlowBedGeometry.Resolve(system, _catalog, front0).Select(a => (PushBackFlowBedAxis?)a).FirstOrDefault();
            var pallets = axis.HasValue
                ? Pallets(key, axis.Value, PushBackCellDepth.BedLength(system, front0, 1))
                : Array.Empty<HeaderBlockInstance>();
            var plan = new PushBackSystemFrontalBuilder();
            var near = Content(plan.BuildPlan(system, _catalog, PushBackFrontalEnd.EntradaSalida));
            var far = key.Modules == Layout.Modules.Count
                ? Content(plan.BuildPlan(system, _catalog, PushBackFrontalEnd.Posterior))
                : Array.Empty<HeaderBlockInstance>();
            return new Bed
            {
                Lateral = Turned(Content(new PushBackSystemLateralBuilder().Build(system, _catalog, 0)), reversed),
                Pallets = Turned(pallets, reversed),
                FaceA = reversed ? far : near,
                FaceB = reversed ? near : far,
                Plan = Turned(Content(new PushBackSystemPlantaBuilder().BuildPlan(system, _catalog)), reversed),
                PushBack = system,
            };
        }

        // A Dinámico starts at its exit. Loaded at A it leaves at its inner end (or at B when it crosses): the engine reads the row from B, so
        // its exit is on the left for it, and what it draws is mirrored back.
        private Bed BuildDynamic(PickTowerBedKey key)
        {
            var reversed = key.LoadedAt == PickTowerSide.A;
            var design = BedDesign(key, reversed, Layout.Modules.Count - key.Modules + 1);
            var front = design.Fronts[0];
            front.BrakeEveryRollers = BrakeEvery(key.Pallets, design, front);
            if (key.Guided) design.SafetySelections.Add(new SelectiveSafetySelection { ElementId = Safety.Guide.ElementId, Quantity = 1, Side = SafetySide.None });
            var system = Resolve(design);
            var front0 = system.Fronts[0];
            var axis = DynamicFlowBedGeometry.Resolve(system, _catalog, front0)
                .Select(a => (PushBackFlowBedAxis?)new PushBackFlowBedAxis(a.LevelNumber, a.ExitMate, a.EntranceMate, a.RailLocalMate, a.AngleRadians)).FirstOrDefault();
            var pallets = axis.HasValue
                ? Pallets(key, axis.Value, DynamicFlowBedGeometry.ResolveBedLength(system, front0))
                : Array.Empty<HeaderBlockInstance>();
            var builder = new DynamicSystemFrontalBuilder();
            var load = Content(builder.Build(system, _catalog, DynamicRackEnd.Entrance));
            var exit = key.Modules == Layout.Modules.Count ? Content(builder.Build(system, _catalog, DynamicRackEnd.Exit)) : Array.Empty<HeaderBlockInstance>();
            return new Bed
            {
                Lateral = Turned(Content(new DynamicSystemLateralBuilder().Build(system, _catalog, 0)), reversed),
                Pallets = Turned(pallets, reversed),
                FaceA = reversed ? load : exit,
                FaceB = reversed ? exit : load,
                Plan = Turned(Content(new DynamicSystemPlantaBuilder().BuildPlan(system, _catalog)), reversed),
                Dynamic = system,
            };
        }

        // The pallets stand on the rollers of the bed, shared along its rail, as Push Back places its own (I-41).
        private IReadOnlyList<HeaderBlockInstance> Pallets(PickTowerBedKey key, PushBackFlowBedAxis axis, double length)
        {
            var block = _catalog.Blocks.FindBlock(SelectiveRackDefaults.PalletPieceId, DynamicRackDefaults.IntermediateBeamView)?.BlockName;
            if (string.IsNullOrWhiteSpace(block) || key.Pallets < 1 || length <= 0) return Array.Empty<HeaderBlockInstance>();
            var depth = Math.Min(Rack.PalletDepth, length / key.Pallets);
            var row = new List<HeaderBlockInstance>();
            SelectiveTarimaPlacement.AppendRow(row, block, DynamicRackDefaults.IntermediateBeamView, 0, length, PushBackTarimaPlacement.SupportLocalY(_catalog), depth,
                Rack.PalletHeight, key.Pallets);
            foreach (var pallet in row)
            {
                var at = PushBackTarimaPlacement.ToWorld(axis, pallet.Insertion);
                pallet.Insertion = at;
                pallet.ConnectionAnchor = at;
                pallet.RotationRadians = axis.RotationRadians;
            }

            return row;
        }

        /// <summary>
        /// «Freno cada N rodillos» of a Dinámico bed: one brake less than its pallets, the rule of the beds of RackCad, or the nearest the rollers
        /// allow without passing it.
        /// </summary>
        private int? BrakeEvery(int pallets, DynamicRackDesign design, DynamicRackFrontDesign front)
        {
            if (pallets < 2) return null;
            var start = (front.DepthStartPosition ?? 1) - 1;
            var length = design.Modules.Skip(start).Take(front.PalletsDeep ?? 0).Sum(m => m.Length) - DynamicRackDefaults.FlowBedLengthClearance;
            if (length <= 0) return null;
            var builder = new FlowBedLateralBuilder();
            for (var every = 1; every <= 200; every++)
            {
                var brakes = builder.Build(new FlowBedConfiguration
                {
                    BedType = FlowBedType.Dynamic,
                    LaneDepth = length,
                    PalletDepth = Rack.PalletDepth,
                    RollerId = FlowBedDefaults.RollerId,
                    BrakeEveryRollers = every,
                }, _catalog).Count(piece => piece.Role == HeaderBlockRole.Brake);
                if (brakes <= pallets - 1) return every;
            }

            return null;
        }

        private DynamicRackDesign BedDesign(PickTowerBedKey key, bool reversed, int start)
        {
            var total = Layout.Modules.Count;
            var modules = reversed ? Layout.Modules.Reverse().ToList() : Layout.Modules.ToList();
            var length = modules.Skip(start - 1).Take(key.Modules).Sum(m => m.Depth);
            var fronts = new List<DynamicRackFrontDesign> { Front(start, key.Modules, key.Width, true) };
            // The whole row is there, so the bed finds its posts; the second front only says so and carries nothing.
            if (key.Modules < total) fronts.Add(Front(1, total, key.Width, false));
            // The engine takes the slope from «pallets» of this depth: one per module, so that they add up to the bed.
            var depth = Math.Max(1, (length - 2 * DynamicRackDefaults.HeaderEndAllowance) / key.Modules);
            return Design(Rack.Height, reversed, key.Elevation, depth, fronts);
        }

        // ------------------------------------------------------------------ the engine

        private DynamicRackDesign Design(double height, bool reversed, double elevation, double palletDepth, IReadOnlyList<DynamicRackFrontDesign> fronts)
        {
            var structural = HeaderConstructionRules.For(Rack.Construction).IsStructural;
            var total = Layout.Modules.Count;
            var design = new DynamicRackDesign
            {
                Pallet = new PalletSpecification(Rack.PalletFront, palletDepth, Rack.PalletHeight, 0),
                PalletsDeep = total,
                LoadLevels = 1,
                FirstLevelHeight = elevation,
                HeaderConstruction = Rack.Construction,
                HeaderPostCatalogId = RackCabeceraTemplateChoice.PostOf(PickTowerCabeceraTemplate.Of(Rack), PickTowerPosts.ChosenOf(Rack, _catalog)?.Id),
                PostPeralte = structural ? PickTowerPosts.ChosenOf(Rack, _catalog)?.Width ?? PickTowerPosts.StructuralWidth : PickTowerCabeceraTemplate.PeralteOf(Rack) ?? 0,
                ManualHeaderHeightOverride = height,
                DerivedPostReinforced = Rack.DerivedPostReinforced, // Lote 15: the rule of the Dinámico and the Push Back
                AllowsNonNestedDepthRanges = true,
            };
            foreach (var front in fronts)
            {
                front.FirstLevelHeight = elevation;
                design.Fronts.Add(front);
            }

            for (var i = 0; i < total; i++)
            {
                var module = Layout.Modules[reversed ? total - 1 - i : i];
                design.Modules.Add(new DynamicRackModuleDesign
                {
                    ModuleId = "M" + (i + 1),
                    Kind = !module.IsHeader ? DynamicRackModuleKind.Separator
                        : i == 0 ? DynamicRackModuleKind.HeaderStart
                        : i == total - 1 ? DynamicRackModuleKind.HeaderEnd
                        : DynamicRackModuleKind.HeaderIntermediate,
                    Length = module.Depth,
                    IsCalculated = false,
                    IsManualOverride = true,
                });
            }

            return design;
        }

        private static DynamicRackFrontDesign Front(int start, int modules, double width, bool active) => new DynamicRackFrontDesign
        {
            PalletCount = 1,
            LoadLevels = 1,
            DepthStartPosition = start,
            PalletsDeep = modules,
            BeamLengthOverride = width,
            IsActive = active,
        };

        private DynamicRackSystem Resolve(DynamicRackDesign design) => new DynamicRackSystemResolver(_catalog).Resolve(design).System;

        // ------------------------------------------------------------------ the pieces

        /// <summary>A piece of a header, a separator or a loose post: what stands, whatever it carries.</summary>
        internal static bool IsFramePiece(HeaderBlockInstance instance) => instance != null
            && (instance.Role == HeaderBlockRole.Post || instance.Role == HeaderBlockRole.BasePlate || instance.Role == HeaderBlockRole.Horizontal
                || instance.Role == HeaderBlockRole.Diagonal || instance.Role == HeaderBlockRole.ClosingHorizontal || instance.Role == HeaderBlockRole.LatticePlate
                || instance.Role == HeaderBlockRole.Separator);

        /// <summary>A piece of a bed: its beams, its stops, its rail, its rollers, its brakes and its entrance guides.</summary>
        internal static bool IsContent(HeaderBlockInstance instance) => instance != null
            && (instance.Role == HeaderBlockRole.Beam || instance.Role == HeaderBlockRole.Tope || instance.Role == HeaderBlockRole.Rail
                || instance.Role == HeaderBlockRole.Roller || instance.Role == HeaderBlockRole.Stop || instance.Role == HeaderBlockRole.Brake
                || instance.Role == HeaderBlockRole.Safety);

        private static IReadOnlyList<HeaderBlockInstance> Content(HeaderRunPlan plan) => Content(plan.Flatten().Instances);

        private static IReadOnlyList<HeaderBlockInstance> Content(IEnumerable<HeaderBlockInstance> instances) => instances.Where(IsContent).ToList();

        private IReadOnlyList<HeaderBlockInstance> Turned(IReadOnlyList<HeaderBlockInstance> instances, bool reversed) =>
            reversed ? PushBackMirror.Instances(instances, Layout.TotalDepth) : instances;

        internal static double Parameter(HeaderBlockInstance instance, string name) => instance.DynamicParameters.TryGetValue(name, out var value) ? value : 0;

        internal static HeaderBlockInstance Moved(HeaderBlockInstance source, double dx, double dy)
        {
            if (dx == 0 && dy == 0) return source;
            var moved = new HeaderBlockInstance
            {
                Role = source.Role,
                PieceId = source.PieceId,
                BlockName = source.BlockName,
                View = source.View,
                Insertion = new Point2D(source.Insertion.X + dx, source.Insertion.Y + dy),
                ConnectionAnchor = new Point2D(source.ConnectionAnchor.X + dx, source.ConnectionAnchor.Y + dy),
                RotationRadians = source.RotationRadians,
                MirroredX = source.MirroredX,
                MirroredY = source.MirroredY,
                Text = source.Text,
                TextHeight = source.TextHeight,
                DimensionOffset = source.DimensionOffset,
                DimensionStyleName = source.DimensionStyleName,
            };
            foreach (var pair in source.DynamicParameters) moved.DynamicParameters[pair.Key] = pair.Value;
            return moved;
        }

        // ------------------------------------------------------------------ the views

        /// <summary>The cut of a front, 1-based: its line of posts, its beds and its pallets.</summary>
        public HeaderRunPlan Section(int front)
        {
            var line = Layout.CutLineOf(front);
            var blank = Rack.FrontAt(front)?.Use == PickTowerFrontUse.Blank;
            var cut = blank && !PickTowerLayout.LineExists(Rack, line)
                ? new HeaderRunPlan(Array.Empty<HeaderGroup>(), Array.Empty<HeaderBlockInstance>())
                : Cut(line);
            var groups = cut.Headers.ToList();
            var loose = cut.LooseInstances.ToList();
            if (loose.Count > 0 || groups.Count > 0) loose.AddRange(Safety.Lateral(line));
            loose.AddRange(Floors.Lateral(front));
            for (var level = 0; level < Rack.LevelCount; level++)
            {
                foreach (var key in BedsAt(front, level))
                {
                    var bed = BedOf(key);
                    groups.Add(Nested("TORRE CAMA", bed.Lateral));
                    if (Rack.DrawPallets) loose.AddRange(bed.Pallets);
                }

                if (Rack.DrawPallets) loose.AddRange(FloorPallets(front, level));
            }

            return new HeaderRunPlan(groups.Where(g => g.Instances.Count > 0).ToList(), loose);
        }

        private IEnumerable<HeaderBlockInstance> FloorPallets(int front, int level)
        {
            var block = _catalog.Blocks.FindBlock(SelectiveRackDefaults.PalletPieceId, DynamicRackDefaults.IntermediateBeamView)?.BlockName;
            if (string.IsNullOrWhiteSpace(block)) return Array.Empty<HeaderBlockInstance>();
            var pallets = new List<HeaderBlockInstance>();
            foreach (var side in new[] { PickTowerSide.A, PickTowerSide.B })
            {
                var bed = PickTowerLayout.EffectiveBed(Rack, front, level, side);
                if (bed.Kind != PickTowerBedKind.Floor) continue;
                var length = Math.Max(0, bed.Pallets) * Rack.PalletDepth;
                SelectiveTarimaPlacement.AppendRow(pallets, block, DynamicRackDefaults.IntermediateBeamView, side == PickTowerSide.A ? 0 : Layout.TotalDepth - length, length, 0,
                    Rack.PalletDepth, Rack.PalletHeight, bed.Pallets);
            }

            return pallets;
        }

        /// <summary>The front view of a side: its posts, the end beams that reach it and the first pallet of each bed.</summary>
        public HeaderRunPlan Face(PickTowerSide side)
        {
            var pieces = new List<HeaderBlockInstance>();
            var end = side == PickTowerSide.A ? DynamicRackEnd.Exit : DynamicRackEnd.Entrance;
            // From where to where the header of this side goes in each line of posts: it starts on the floor, or on the beam of a tunnel across.
            var spans = Layout.Lines.ToDictionary(line => line.Line, line => line.Spans[side == PickTowerSide.A ? 0 : line.Spans.Count - 1]);
            foreach (var span in spans.Values.Distinct())
                foreach (var instance in new DynamicSystemFrontalBuilder().Build(Whole(span.Height), _catalog, end).Where(IsFramePiece))
                    if (spans.TryGetValue(LineAt(instance.ConnectionAnchor.X), out var own) && own == span) pieces.Add(Moved(instance, 0, span.Base));

            pieces.AddRange(Safety.Frontal(side));
            pieces.AddRange(Floors.Frontal(side));
            var block = _catalog.Blocks.FindBlock(SelectiveRackDefaults.PalletPieceId, PushBackTarimaPlacement.FrontalView)?.BlockName;
            for (var front = 1; front <= Rack.Fronts.Count; front++)
            {
                var at = Lines[front - 1];
                var opening = Lines[front] - at;
                for (var level = 0; level < Rack.LevelCount; level++)
                {
                    foreach (var key in BedsAt(front, level))
                    {
                        var bed = BedOf(key);
                        var seen = side == PickTowerSide.A ? bed.FaceA : bed.FaceB;
                        pieces.AddRange(seen.Select(instance => Moved(instance, at, 0)));
                        if (seen.Count > 0 && bed.Pallets.Count > 0) AddPallet(bed.Pallets.OrderBy(p => side == PickTowerSide.A ? p.Insertion.X : -p.Insertion.X).First().Insertion.Y);
                    }

                    if (PickTowerLayout.EffectiveBed(Rack, front, level, side).Kind == PickTowerBedKind.Floor) AddPallet(0);
                }

                void AddPallet(double bottom)
                {
                    if (Rack.DrawPallets && !string.IsNullOrWhiteSpace(block))
                        SelectiveTarimaPlacement.AppendRow(pieces, block, PushBackTarimaPlacement.FrontalView, at, opening, bottom, Rack.PalletFront, Rack.PalletHeight, 1);
                }
            }

            return HeaderInstanceGrouper.Group(pieces, "TORRE_FRENTE");
        }

        /// <summary>
        /// The plan of a level: the headers that stand there and the beams of its beds. The floor, and a level lower than the free height of the
        /// tunnels, leave out what stands on a tunnel beam; a level, the headers that do not go up to it.
        /// </summary>
        public HeaderRunPlan PlanOf(int level)
        {
            var groups = new List<HeaderGroup>();
            var pieces = new List<HeaderBlockInstance>();
            var whole = new DynamicSystemPlantaBuilder().BuildPlan(Whole(Rack.Height), _catalog);
            var under = Layout.IsUnderTunnel(level);
            var elevation = level == 0 ? 0 : Layout.ElevationOf(level);
            // A floor of an aisle may be lower than the beds of its level, and the posts it hangs from are there.
            double Needed(int line) => Floors.Stretches.Where(one => one.Level == level && (one.Front == line || one.Front == line + 1))
                .Select(one => one.Elevation).Append(elevation).Min();
            bool Stands(int line, PickTowerModule module) => PickTowerLayout.LineExists(Rack, line)
                && Layout.LineOf(line).Spans[module.Index] is var span && span.Top > Needed(line) && (!under || !span.IsRaised);
            foreach (var group in whole.Headers)
            {
                if (group.Instances.Any(i => i.Role == HeaderBlockRole.Post) && group.Placements.All(p => HeaderAt(p) != null) && group.Instances.All(IsFramePiece)
                    && group.Instances.Count > 1)
                {
                    var kept = group.Placements.Where(p => Stands(LineAt(p.InsertionY), HeaderAt(p))).ToList();
                    if (kept.Count > 0) groups.Add(new HeaderGroup(group.Name, group.Instances, kept));
                    continue;
                }

                pieces.AddRange(new HeaderRunPlan(new[] { group }, null).Flatten().Instances.Where(IsFramePiece).Where(Keeps));
            }

            pieces.AddRange(whole.LooseInstances.Where(IsFramePiece).Where(Keeps));
            for (var front = 1; front <= Rack.Fronts.Count; front++)
                foreach (var key in BedsAt(front, level))
                    pieces.AddRange(BedOf(key).Plan.Select(instance => Moved(instance, 0, Lines[front - 1])));

            pieces.AddRange(Safety.Plan(level));
            pieces.AddRange(Floors.Plan(level));
            var loose = HeaderInstanceGrouper.Group(pieces, "TORRE_PLANTA");
            return new HeaderRunPlan(groups.Concat(loose.Headers).ToList(), loose.LooseInstances);

            bool Keeps(HeaderBlockInstance instance) => Stands(LineAt(instance.ConnectionAnchor.Y), ModuleOf(instance));
        }

        private int LineAt(double position)
        {
            var best = 0;
            for (var i = 1; i < Lines.Count; i++)
                if (Math.Abs(Lines[i] - position) < Math.Abs(Lines[best] - position)) best = i;
            return best;
        }

        private static HeaderGroup Nested(string name, IReadOnlyList<HeaderBlockInstance> instances) =>
            new HeaderGroup(name, instances, new[] { new HeaderPlacement(0, mirrored: false) });
    }
}
