using System;
using System.Collections.Generic;
using System.Linq;
using RackCad.Application.Catalogs;
using RackCad.Application.Geometry;
using RackCad.Application.RackFrames;
using RackCad.Application.Systems.Selective;
using RackCad.Application.Systems.Shared;
using RackCad.Domain.RackFrames;
using RackCad.Domain.Systems.Dynamic;
using RackCad.Domain.Systems.Mezzanine;
using RackCad.Domain.Systems.Selective;

namespace RackCad.Application.Systems.Mezzanine
{
    /// <summary>Which largueros of a line a run carries: all of them, only the ones of the load levels, only the ones of the floors or of one floor, or only the rails.</summary>
    public static class MezzanineParts
    {
        public static readonly Func<MezzanineStackRow, bool> All = _ => true;
        public static readonly Func<MezzanineStackRow, bool> Loads = row => !row.IsFloor && !row.IsRail;
        public static readonly Func<MezzanineStackRow, bool> Floors = row => row.IsFloor;
        public static readonly Func<MezzanineStackRow, bool> Rails = row => row.IsRail;

        public static Func<MezzanineStackRow, bool> LoadsOf(int section) => row => !row.IsFloor && !row.IsRail && row.Section == section;

        public static Func<MezzanineStackRow, bool> FloorAt(int floor) => row => row.IsFloor && row.Section == floor;
    }

    /// <summary>
    /// I-78 (Lote 5, ADR-0077): puts the mezzanine together. It says where each line and each post stands, and turns every run of consecutive fronts
    /// of a line into a RESOLVED Selectivo (<see cref="SelectiveRackSystem"/>): from there on the engine of the Selectivo draws and counts it. It
    /// resolves nothing of a Selectivo: the mezzanine already says the height of every larguero, so the rules that stack pallets have no part here.
    ///
    /// <para>The plan of the mezzanine is read with the cells from left to right (X) and the lines from top to bottom, so a line with a larger
    /// number is lower: its front face, the one the cabeceras have at X = 0 in the Selectivo, is the upper one.</para>
    /// </summary>
    public sealed class MezzanineAssembly
    {
        /// <summary>How thick the cover of a floor is.</summary>
        public const double DeckThickness = MezzanineRules.DeckThickness;

        private readonly Dictionary<(MezzanineFrame Frame, double Depth), RackFrameConfiguration> cabeceras = new();
        private readonly string gratingId;
        private readonly double beamStartX;

        public MezzanineAssembly(MezzanineRack rack, RackCatalog catalog)
        {
            Rack = rack ?? throw new ArgumentNullException(nameof(rack));
            Catalog = catalog ?? throw new ArgumentNullException(nameof(catalog));
            if (MezzanineRules.StructureProblem(rack) is string problem) throw new ArgumentException(problem, nameof(rack));

            Grid = MezzanineGrid.Of(rack, catalog);
            Height = MezzanineRules.AutomaticHeight(rack, Grid);
            Tallest = Enumerable.Range(0, rack.Lines.Count).SelectMany(line => Enumerable.Range(0, rack.CellCount + 1).Where(post => MezzanineRules.HasPost(rack, line, post))
                .Select(post => MezzanineRules.HeightOf(MezzanineRules.FrameAt(rack, line, post), Height))).Append(Height).Max();

            var posts = new double[rack.CellCount + 1];
            for (var cell = 0; cell < rack.CellCount; cell++) posts[cell + 1] = posts[cell] + LengthOf(cell) + Grid.PostGap;
            PostXs = posts;

            var lines = new double[rack.Lines.Count];
            var at = 0.0;
            for (var line = 0; line < lines.Length; line++)
            {
                if (line > 0) at += rack.Aisles[line].Width;
                lines[line] = at;
                at += DepthOf(line);
            }

            LineYs = lines;
            Width = at;
            gratingId = catalog.SafetyElements?.FirstOrDefault(element => SelectiveSafetyDefaults.IsType(element?.Type, SelectiveSafetyPlacement.ParrillaType))?.Id;
            beamStartX = SelectivePostGeometry.Resolve(
                catalog.ConnectionLayout.FindConnectionLayout(MezzanineCatalog.StepBeamId, SelectiveRackDefaults.BeamProfileStartPoint, SelectiveRackDefaults.View),
                new Dictionary<string, double>()).X;
        }

        public MezzanineRack Rack { get; }

        public RackCatalog Catalog { get; }

        public MezzanineGrid Grid { get; }

        /// <summary>How high the cabeceras of automatic height are.</summary>
        public double Height { get; }

        /// <summary>How high the highest cabecera or post of a line is, without its railing: never under <see cref="Height"/>.</summary>
        public double Tallest { get; }

        /// <summary>Where the middle of each post of a line stands along the cells: one more than the cells, the same in every line.</summary>
        public IReadOnlyList<double> PostXs { get; }

        /// <summary>How far down the upper face of each line is, from the one of the first line.</summary>
        public IReadOnlyList<double> LineYs { get; }

        /// <summary>The left side of the first post: each one has its middle at its place.</summary>
        public double Left => -Rack.PostPeralte / 2;

        /// <summary>The right side of the last post.</summary>
        public double Right => PostXs[PostXs.Count - 1] + Rack.PostPeralte / 2;

        /// <summary>From one side of the mezzanine to the other, with its posts.</summary>
        public double Length => Right - Left;

        /// <summary>From the upper face of the first line to the lower one of the last.</summary>
        public double Width { get; }

        /// <summary>The length of the larguero of a cell.</summary>
        public double LengthOf(int cell) => Rack.CellLengths[cell] ?? Rack.BeamLength;

        /// <summary>How deep a line is: its cabeceras, or the post of a line of posts.</summary>
        public double DepthOf(int line) => Rack.Lines[line].Kind == MezzanineLineKind.Posts ? MezzanineRules.PostDepth : Rack.Lines[line].Depth;

        public double FloorY(int floor) => MezzanineRules.FloorY(Rack, Grid, floor);

        /// <summary>How far a stair rises: from what is walked on at the floor it starts at (0 is the ground) to what is walked on at the one it arrives at.</summary>
        public double RiseOf(MezzanineAccess access)
        {
            double Walked(int floor) => floor == 0 ? 0.0 : MezzanineRules.WalkedY(Rack, Grid, floor - 1);
            return Walked(access.To) - Walked(access.From);
        }

        /// <summary>The heights of the separators of the two cabeceras back to back at a post: as many as each cabecera has, or the ones its height takes.</summary>
        public IReadOnlyList<double> SeparatorLevels(int aisle, int post)
        {
            if (Rack.SeparatorsPerFrame <= 0) return Array.Empty<double>();
            var (before, after) = (MezzanineRules.FrameAt(Rack, aisle - 1, post), MezzanineRules.FrameAt(Rack, aisle, post));
            var hole = CatalogLookup.Local(Catalog, before.PostId, DynamicRackDefaults.SeparatorPostPoint, SelectiveLateralBuilder.LateralView);
            return SeparatorLevelCalculator.Levels(Math.Min(MezzanineRules.HeightOf(before, Height), MezzanineRules.HeightOf(after, Height)), hole.Y, Grid.Pitch, Rack.SeparatorsPerFrame);
        }

        /// <summary>
        /// Where a separator starts across an aisle, from the first line, and its length. The formed one goes from the hole of a post to the one of the other, its length
        /// being what is between the faces that look at each other; the structural one goes from face to face.
        /// </summary>
        public (double Start, double Length) SeparatorAcross(MezzanineSeparator separator, int aisle, int post) =>
            (LineYs[aisle - 1] + DepthOf(aisle - 1) - (separator == MezzanineSeparator.Structural ? 0.0 : SeparatorHole(aisle - 1, post)), Rack.Aisles[aisle].Width);

        /// <summary>
        /// The same between the two posts of a cabecera, from the front of its line: the pieces are the ones across an aisle, so their length is measured alike. The formed
        /// one takes half of the width of its posts: inside, the half that the ones across the aisles leave.
        /// </summary>
        public (double Start, double Length) SeparatorInside(MezzanineSeparator separator, int line, int post)
        {
            var (start, beyond) = separator == MezzanineSeparator.Structural ? (MezzanineRules.PostDepth, 0.0) : (SeparatorHole(line, post), SeparatorHole(line, post));
            return (start, DepthOf(line) - 2 * start - 2 * beyond);
        }

        // How far the hole that takes a separator is from the outer face of its post.
        private double SeparatorHole(int line, int post) =>
            CatalogLookup.Local(Catalog, MezzanineRules.FrameAt(Rack, line, post).PostId, DynamicRackDefaults.SeparatorPostPoint, SelectiveLateralBuilder.LateralView).X;

        /// <summary>The height of what a larguero at <paramref name="y"/> carries.</summary>
        public double SurfaceOver(double y) => y + Grid.BeamRise;

        /// <summary>The cabecera a line has at a post. A line of posts gives a whole cabecera too, whose front post is the one it has.</summary>
        public RackFrameConfiguration CabeceraAt(int line, int post)
        {
            var frame = MezzanineRules.FrameAt(Rack, line, post);
            var depth = Rack.Lines[line].Kind == MezzanineLineKind.Posts ? Rack.Depth : Rack.Lines[line].Depth;
            var key = (frame, depth);
            if (!cabeceras.TryGetValue(key, out var built))
                cabeceras[key] = built = MezzanineFrames.Build(frame, MezzanineRules.HeightOf(frame, Height), depth, Rack.PostPeralte, Catalog);
            return built;
        }

        /// <summary>
        /// The run of a line from a cell to another (every one with a front) as a resolved Selectivo, with the largueros <paramref name="keep"/> says. Its
        /// first post is the one at <c>PostXs[first]</c>.
        /// </summary>
        public SelectiveRackSystem SystemOf(int line, int first, int last, Func<MezzanineStackRow, bool> keep)
        {
            var one = Rack.Lines[line];
            var single = one.Kind == MezzanineLineKind.Posts;
            var depth = single ? Rack.Depth : one.Depth;
            var system = new SelectiveRackSystem
            {
                Name = one.Name,
                Height = Height,
                PostId = MezzanineRules.FrameAt(Rack, line, first).PostId,
                PostPeralte = Rack.PostPeralte,
                HeaderConstruction = FrameConstruction.Formed,
                PalletDepth = depth,
                DepthCount = 1,
            };
            system.FondoDepths.Add(depth);
            system.FondoCabeceraOverrides.Add(depth); // the depth of the line is the one of its cabeceras, not of a pallet

            var off = new List<SelectiveGridCell>();
            var gratings = false;
            for (var cell = first; cell <= last; cell++)
            {
                var bay = BayOf(line, cell, keep, cell - first, off, ref gratings);
                system.Bays.Add(bay);
            }

            system.FondoBays.Add(system.Bays.ToList());
            for (var post = first; post <= last + 1; post++)
            {
                system.PostPeraltes.Add(Rack.PostPeralte);
                system.PostCabeceras.Add(CabeceraAt(line, post));
                system.PostFrontExtensions.Add(MezzanineRules.HasRailing(Rack, line, post, MezzanineFace.Up) ? Rack.Railing.Rise : 0.0);
                system.PostBackExtensions.Add(MezzanineRules.HasRailing(Rack, line, post, MezzanineFace.Down) ? Rack.Railing.Rise : 0.0);
            }

            if (gratings && gratingId != null)
            {
                var selection = new SelectiveSafetySelection { ElementId = gratingId, Quantity = 1, ParrillaFrente = Rack.Grating.Front, ParrillaCantidad = Rack.Grating.PerLevel };
                foreach (var cell in off) selection.ParrillaOffCells.Add(cell);
                system.SafetySelections.Add(selection);
            }

            return system;
        }

        // The rails of a front along its line, each at the face it closes.
        private IEnumerable<(MezzanineStackRow Row, MezzanineFace Face)> RailsOf(int line, int cell)
        {
            for (var floor = 0; floor < Rack.FloorCount; floor++)
                foreach (var face in MezzanineRules.FacesOf(Rack.Lines[line].Kind))
                    if (MezzanineRails.IsAlong(Rack, line, cell, floor, face))
                        foreach (var y in MezzanineRails.BeamYs(Rack, Grid, floor))
                            yield return (new MezzanineStackRow(false, floor, -1, y, 0.0, true) { IsRail = true }, face);
        }

        private SelectiveBay BayOf(int line, int cell, Func<MezzanineStackRow, bool> keep, int front, ICollection<SelectiveGridCell> off, ref bool gratings)
        {
            var single = Rack.Lines[line].Kind == MezzanineLineKind.Posts;
            var type = MezzanineRules.TypeAt(Rack, line, cell);
            var bay = new SelectiveBay { Height = Height, BeamLength = LengthOf(cell) };
            foreach (var (row, face) in MezzanineRules.StackOf(Rack, Grid, type).Select(row => (Row: row, Face: MezzanineFace.Up)).Concat(RailsOf(line, cell)).OrderBy(one => one.Row.Y))
            {
                if (!keep(row)) continue;
                if (row.IsRail) Add(Rack.Railing.Beam, Rack.Railing.BeamPeralte, row.Y, face == MezzanineFace.Up ? SelectiveBeamSides.Front : SelectiveBeamSides.Back, false);
                else if (row.IsFloor)
                {
                    var peralte = Rack.Floors[row.Section].BeamPeralte;
                    var up = MezzanineRules.BeamAt(Rack, line, cell, row.Section, MezzanineFace.Up);
                    var down = single ? MezzanineBeam.None : MezzanineRules.BeamAt(Rack, line, cell, row.Section, MezzanineFace.Down);
                    if (up == down) Add(up, peralte, row.Y, SelectiveBeamSides.Both, false);
                    else
                    {
                        // Each face its own level: two largueros at one height may not even have the same peralte.
                        Add(up, peralte, row.Y, SelectiveBeamSides.Front, false);
                        Add(down, peralte, row.Y, SelectiveBeamSides.Back, false);
                    }
                }
                else
                {
                    var level = type.Sections[row.Section][row.Index];
                    Add(level.Beam, level.BeamPeralte, row.Y, SelectiveBeamSides.Both, level.Surface == MezzanineSurface.Grating);
                    if (level.Beam != MezzanineBeam.None && level.Surface == MezzanineSurface.Grating) gratings = true;
                }
            }

            if (bay.Levels.Count > 0) bay.GoverningBeamId = bay.Levels[0].BeamId;

            // A front with no larguero still keeps its place: without a larguero nothing says how far its mensula juts out, so the length does.
            else bay.BeamLength += 2.0 * beamStartX;
            return bay;

            void Add(MezzanineBeam beam, double peralte, double y, SelectiveBeamSides sides, bool grating)
            {
                if (beam == MezzanineBeam.None) return;
                if (!grating) off.Add(new SelectiveGridCell { Frente = front, Level = bay.Levels.Count });
                bay.Levels.Add(new SelectiveLevel
                {
                    Y = y,
                    BeamId = MezzanineCatalog.IdOf(beam),
                    BeamSides = sides,
                    BeamPeralte = MezzanineCatalog.PeralteOf(beam, peralte),
                    PalletFrente = Rack.Grating.Front,
                    PalletCount = Math.Max(1, Rack.Grating.PerLevel),
                });
            }
        }
    }

    /// <summary>I-78 (Lote 5): the cabecera a <see cref="MezzanineFrame"/> is, at its height and depth.</summary>
    public static class MezzanineFrames
    {
        /// <summary>
        /// A new cabecera each time: the calculated one (the standard template with the post, the plate, the reinforcement and the clear of the
        /// panel the frame says), or a copy of the one edited in its editor, taken to the height, the depth and the peralte asked.
        /// </summary>
        public static RackFrameConfiguration Build(MezzanineFrame frame, double height, double depth, double peralte, RackCatalog catalog)
        {
            if (frame == null) throw new ArgumentNullException(nameof(frame));
            RackFrameConfiguration cabecera;
            if (frame.Recipe != null)
            {
                var recipe = new DrawingCabeceraTemplate { Id = frame.Id, Name = frame.Name, EachPostHeight = true, Cabecera = frame.Recipe };
                cabecera = DrawingCabeceraTemplates.ForPlace(recipe, depth, peralte, height, null, catalog);
            }
            else
            {
                var standard = RackFrameTemplateCatalog.FindStandardOrDefault();
                var template = new RackFrameTemplate
                {
                    Id = standard.Id,
                    Name = standard.Name,
                    DefaultHeight = standard.DefaultHeight,
                    DefaultDepth = standard.DefaultDepth,
                    Horizontals = standard.Horizontals,
                    DefaultArrangement = standard.DefaultArrangement,
                    DiagonalProfile = standard.DiagonalProfile,
                    BraceStartConnectionPoint = standard.BraceStartConnectionPoint,
                    BraceEndConnectionPoint = standard.BraceEndConnectionPoint,
                    BasePlate = string.IsNullOrWhiteSpace(frame.PlateId) ? standard.BasePlate : frame.PlateId,
                    Post = standard.Post,
                };
                cabecera = new RackFrameConfigurationFactory(catalog).Build(template, frame.PostId, height, depth, frame.PanelClear > 0.0 ? frame.PanelClear : (double?)null);
                cabecera.PostPeralte = peralte;
                var reinforcement = MezzanineRules.ReinforcementOf(frame, height);
                foreach (var post in new[] { cabecera.LeftPost, cabecera.RightPost })
                {
                    post.HasReinforcement = reinforcement > 0.0;
                    post.ReinforcementCatalogId = reinforcement > 0.0 ? post.PostCatalogId : null;
                    post.ReinforcementHeight = reinforcement;
                }
            }

            cabecera.Name = frame.Name;
            new BracingPanelMemberBuilder().RefreshPhysicalModel(cabecera);
            return cabecera;
        }
    }
}
