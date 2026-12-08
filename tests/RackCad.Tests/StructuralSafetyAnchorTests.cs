using System;
using System.Collections.Generic;
using System.Linq;
using RackCad.Application.Catalogs;
using RackCad.Application.Drawing;
using RackCad.Application.Geometry;
using RackCad.Application.RackFrames;
using RackCad.Application.Systems.Dynamic;
using RackCad.Application.Systems.PushBack;
using RackCad.Application.Systems.Selective;
using RackCad.Domain.RackFrames;
using RackCad.Domain.Systems.Dynamic;
using RackCad.Domain.Systems.PushBack;
using RackCad.Domain.Systems.Selective;
using RackCad.Domain.Systems.Shared;
using Xunit;

namespace RackCad.Tests
{
    /// <summary>
    /// I-72 — R-4 of the independent review of the branch (decisions §36; the Owner: «Sí, mismo troquel»): the guía de entrada and the
    /// desviador go on the troquel of the post where the larguero hooks, in a rack of structural cabeceras as in a formed one. They
    /// named the hook of the formed post, which a channel does not have, and stayed on the origin of the post (Dinámico and Push Back)
    /// or measured their first row from the hook of the formed post (Selectivo). The formed racks are the control: nothing moves in them.
    /// </summary>
    public class StructuralSafetyAnchorTests
    {
        private const string FormedPost = TestCatalogIds.Profiles.Posts.Standard;
        private const string Round = "LARGUERO_ESCALON_TROQUEL_REDONDO";
        private const string Guide = "GUIA_ENTRADA";
        private const string Deviator = TestCatalogIds.Safety.Deviators.A3;
        private const string Frontal = "FRONTAL";
        private const string Planta = "PLANTA";
        private const double FirstHeight = 18.0;

        private static RackCatalog Catalog => JsonRackCatalogProvider.FromBaseDirectory().Load();

        private static double R(double value) => Math.Round(value, 4);

        // ------------------------------------------------------------------ the racks

        private static DynamicRackDesign Structure(FrameConstruction construction, double peralte, bool guide)
        {
            var design = new DynamicRackDesign
            {
                Pallet = new PalletSpecification(42.0, 48.0, 60.0, 1000.0, "kg"),
                PalletsDeep = 4,
                LoadLevels = 3,
                FirstLevelHeight = 6.0,
                BeamDepth = 4.0,
                HeaderConstruction = construction
            };
            if (peralte > 0.0) design.PostPeralte = peralte;

            design.SafetySelections.Add(new SelectiveSafetySelection
            {
                ElementId = Deviator, Quantity = 1, Side = SafetySide.Both, DesviadorLongitud = 18.0, DesviadorPrimerNivelAltura = FirstHeight
            });
            if (guide) design.SafetySelections.Add(new SelectiveSafetySelection { ElementId = Guide, Quantity = 1 });
            return design;
        }

        /// <summary>
        /// The hook of the larguero on a post, WRITTEN OUT from assets/catalogs/connection-layout.csv: these tests do not ask the
        /// product where it is. Formed post: −0.75 + 0.5 × peralte along the front (0.75 in with 3 in, 1.25 in with 4 in), the first
        /// troquel 0.6053 in up. Channel: 0.75 in (CPS of 3 in) or 1.25 in (CPS of 4 in), the first troquel 0.875 in up. In the planta
        /// the same distance runs along the front, which is the Y of that view.
        /// </summary>
        private static Point2D Written(bool structural, double peralte, string view)
        {
            Assert.Contains(peralte, new[] { 3.0, 4.0 });
            var along = peralte > 3.0 ? 1.25 : 0.75;
            return view == Planta ? new Point2D(0.0, along) : new Point2D(along, structural ? 0.875 : 0.6053);
        }

        /// <summary>The catalog still says what <see cref="Written"/> says: if a row of the catalog moves, this is the line that tells.</summary>
        private static Point2D Checked(RackCatalog catalog, string postId, bool structural, double peralte, string view)
        {
            var written = Written(structural, peralte, view);
            var entry = catalog.ConnectionLayout.FindConnectionLayout(postId, structural ? "TROQUEL" : "TROQUEL_LARGUERO", view);
            Assert.NotNull(entry);
            var ofCatalog = SelectivePostGeometry.Resolve(entry, new Dictionary<string, double> { [SelectiveRackDefaults.PeralteParam] = peralte });
            Assert.Equal(R(written.X), R(ofCatalog.X));
            Assert.Equal(R(written.Y), R(ofCatalog.Y));
            return written;
        }

        /// <summary>The hook of the larguero on the post of a Dinámico or of a Push Back: the channel of its peralte, or the formed post of 3 in.</summary>
        private static Point2D Hook(RackCatalog catalog, DynamicRackSystem structure, string view)
        {
            var structural = structure.HeaderConstruction == FrameConstruction.StructuralBolted;
            var postId = DynamicFrontGeometry.PostId(structure, catalog);
            var peralte = DynamicFrontGeometry.PostPeralte(structure, catalog, postId);
            if (structural)
            {
                Assert.Equal(peralte > 3.0 ? StructuralHeaderFixtures.FourInchPost : StructuralHeaderFixtures.Post, postId);
            }
            else
            {
                Assert.Equal(3.0, peralte);
            }

            return Checked(catalog, postId, structural, peralte, view);
        }

        private static List<HeaderBlockInstance> Of(IEnumerable<HeaderBlockInstance> instances, string pieceId)
            => instances.Where(item => item.Role == HeaderBlockRole.Safety && item.PieceId == pieceId).ToList();

        private static double Nearest(IEnumerable<double> values, double to) => values.OrderBy(value => Math.Abs(value - to)).First();

        // ------------------------------------------------------------------ the guía de entrada of a Dinámico, in the planta

        [Theory]
        [InlineData(FrameConstruction.Formed, 0.0)]
        [InlineData(FrameConstruction.StructuralBolted, 0.0)] // the channel of 3 in
        [InlineData(FrameConstruction.StructuralBolted, 4.0)] // the channel of 4 in
        public void ThePlantaOfADinamicoPutsTheGuiaDeEntradaOnTheLineOfTheLargueros(FrameConstruction construction, double peralte)
        {
            var catalog = Catalog;
            var structure = new DynamicRackSystemResolver(catalog).Resolve(Structure(construction, peralte, guide: true)).System;
            Assert.Equal(construction, structure.HeaderConstruction);

            var layout = DynamicFrontGeometry.Compute(structure, catalog);
            var hook = Hook(catalog, structure, Planta);
            Assert.True(hook.Y > 0.0);

            var planta = new DynamicSystemPlantaBuilder().Build(structure, catalog);
            var guides = Of(planta, Guide);
            Assert.NotEmpty(guides);

            // Each guía is at the troquel of ITS post, towards the front it guides: after the first post, before the last one.
            Assert.Equal(2, layout.PostPositions.Count);
            Assert.Equal(
                new[] { R(layout.PostPositions[0] + hook.Y), R(layout.PostPositions[1] - hook.Y) },
                guides.Select(guide => R(guide.ConnectionAnchor.Y)).Distinct().OrderBy(y => y).ToArray());

            // And that troquel is the one of the largueros: the guía of the first post is on their line.
            var beams = planta.Where(item => item.Role == HeaderBlockRole.Beam).ToList();
            Assert.NotEmpty(beams);
            Assert.Contains(guides, guide => R(guide.ConnectionAnchor.Y) == R(beams[0].ConnectionAnchor.Y));
        }

        [Theory]
        [InlineData(FrameConstruction.Formed, 0.0)]
        [InlineData(FrameConstruction.StructuralBolted, 0.0)]
        [InlineData(FrameConstruction.StructuralBolted, 4.0)]
        public void TheFrontalOfADinamicoKeepsTheGuiaDeEntradaOnTheTroquelAndEightInchesOverItsLarguero(FrameConstruction construction, double peralte)
        {
            // Not a correction: the frontal already asked the layout of the front, which asks the authority. It is fixed here so the
            // planta and the frontal cannot part again.
            var catalog = Catalog;
            var structure = new DynamicRackSystemResolver(catalog).Resolve(Structure(construction, peralte, guide: true)).System;
            var layout = DynamicFrontGeometry.Compute(structure, catalog);
            var hook = Hook(catalog, structure, Frontal);

            var frontal = new DynamicSystemFrontalBuilder().Build(structure, catalog, DynamicRackEnd.Entrance);
            var guides = Of(frontal, Guide);
            Assert.NotEmpty(guides);
            var beams = frontal.Where(item => item.Role == HeaderBlockRole.Beam).Select(item => R(item.ConnectionAnchor.Y)).ToList();
            Assert.All(guides, guide =>
            {
                var post = Nearest(layout.PostPositions, guide.ConnectionAnchor.X);
                Assert.Equal(R(hook.X), R(Math.Abs(guide.ConnectionAnchor.X - post)));
                Assert.Contains(R(guide.ConnectionAnchor.Y - DynamicEntranceGuidePlan.HeightAboveEntranceBeam), beams);
            });
        }

        // ------------------------------------------------------------------ the desviador of a Dinámico and of a Push Back

        /// <summary>The frontal cuts of the rack that show desviadores, each with the structure it was built on.</summary>
        private static List<IReadOnlyList<HeaderBlockInstance>> FrontalCuts(
            RackCatalog catalog, bool pushBack, FrameConstruction construction, double peralte, out DynamicRackSystem structure)
        {
            var design = Structure(construction, peralte, guide: false);
            var cuts = new List<IReadOnlyList<HeaderBlockInstance>>();
            if (pushBack)
            {
                var system = new PushBackResolver(catalog).Resolve(new PushBackDesign { Structure = design });
                structure = system.Structure;
                cuts.Add(new PushBackSystemFrontalBuilder().BuildPlan(system, catalog, PushBackFrontalEnd.EntradaSalida).Flatten().Instances);
            }
            else
            {
                structure = new DynamicRackSystemResolver(catalog).Resolve(design).System;
                cuts.Add(new DynamicSystemFrontalBuilder().Build(structure, catalog, DynamicRackEnd.Exit));
                cuts.Add(new DynamicSystemFrontalBuilder().Build(structure, catalog, DynamicRackEnd.Entrance));
            }

            Assert.Equal(construction, structure.HeaderConstruction);
            return cuts;
        }

        [Theory]
        [InlineData(false, FrameConstruction.Formed, 0.0)]
        [InlineData(false, FrameConstruction.StructuralBolted, 0.0)]
        [InlineData(false, FrameConstruction.StructuralBolted, 4.0)]
        [InlineData(true, FrameConstruction.Formed, 0.0)]
        [InlineData(true, FrameConstruction.StructuralBolted, 0.0)]
        [InlineData(true, FrameConstruction.StructuralBolted, 4.0)]
        public void TheFrontalPutsTheDesviadoresOnTheTroquelOfTheLarguero(bool pushBack, FrameConstruction construction, double peralte)
        {
            var catalog = Catalog;
            var cuts = FrontalCuts(catalog, pushBack, construction, peralte, out var structure);
            var layout = DynamicFrontGeometry.Compute(structure, catalog);
            var hook = Hook(catalog, structure, Frontal);
            Assert.True(hook.X > 0.0);

            var desviadores = cuts.SelectMany(cut => Of(cut, Deviator)).ToList();
            Assert.NotEmpty(desviadores);

            // The X of the larguero on that post (the frontal hangs it at PostPositions + TroquelPositions).
            Assert.All(desviadores, desviador =>
            {
                var post = Nearest(layout.PostPositions, desviador.ConnectionAnchor.X);
                Assert.Equal(R(hook.X), R(desviador.ConnectionAnchor.X - post));
                Assert.Equal(R(layout.TroquelPositions[0]), R(desviador.ConnectionAnchor.X - post));
            });
        }

        [Theory]
        [InlineData(false, FrameConstruction.Formed, 0.0)]
        [InlineData(false, FrameConstruction.StructuralBolted, 0.0)]
        [InlineData(false, FrameConstruction.StructuralBolted, 4.0)]
        [InlineData(true, FrameConstruction.Formed, 0.0)]
        [InlineData(true, FrameConstruction.StructuralBolted, 0.0)]
        [InlineData(true, FrameConstruction.StructuralBolted, 4.0)]
        public void TheFrontalMeasuresTheFirstRowOfDesviadoresFromTheFirstTroquelOfThePost(bool pushBack, FrameConstruction construction, double peralte)
        {
            var catalog = Catalog;
            var cuts = FrontalCuts(catalog, pushBack, construction, peralte, out var structure);
            var hook = Hook(catalog, structure, Frontal);
            Assert.True(hook.Y > 0.0);

            Assert.Contains(cuts, cut => Of(cut, Deviator).Count > 0);
            foreach (var cut in cuts)
            {
                var desviadores = Of(cut, Deviator);
                if (desviadores.Count == 0) continue;

                // The first row measures from the first troquel of the post: the rule of always, with the troquel this post has.
                Assert.Equal(R(hook.Y + FirstHeight), R(desviadores.Min(desviador => desviador.ConnectionAnchor.Y)));
            }
        }

        [Theory]
        [InlineData(false, FrameConstruction.Formed, 0.0)]
        [InlineData(false, FrameConstruction.StructuralBolted, 0.0)]
        [InlineData(false, FrameConstruction.StructuralBolted, 4.0)]
        [InlineData(true, FrameConstruction.Formed, 0.0)]
        [InlineData(true, FrameConstruction.StructuralBolted, 0.0)]
        [InlineData(true, FrameConstruction.StructuralBolted, 4.0)]
        public void TheUpperRowsOfDesviadoresStaySixInchesUnderTheirLarguero(bool pushBack, FrameConstruction construction, double peralte)
        {
            // Not a correction (decisions §36): the rule of the upper rows is not touched. On a channel, whose troqueles are every
            // 4 in, a row 6 in under a larguero is between two of them; which height holds there is a datum of the Owner.
            var catalog = Catalog;
            var cuts = FrontalCuts(catalog, pushBack, construction, peralte, out _);
            var upper = 0;
            foreach (var cut in cuts)
            {
                var desviadores = Of(cut, Deviator);
                if (desviadores.Count == 0) continue;

                var first = desviadores.Min(desviador => desviador.ConnectionAnchor.Y);
                var beams = cut.Where(item => item.Role == HeaderBlockRole.Beam).Select(item => R(item.ConnectionAnchor.Y)).ToList();
                foreach (var desviador in desviadores.Where(item => item.ConnectionAnchor.Y > first + 1e-6))
                {
                    Assert.Contains(R(desviador.ConnectionAnchor.Y + SelectiveDesviadorPlan.BeamYOffset), beams);
                    upper++;
                }
            }

            Assert.True(upper > 0);
        }

        [Theory]
        [InlineData(false, FrameConstruction.Formed, 0.0)]
        [InlineData(false, FrameConstruction.StructuralBolted, 0.0)]
        [InlineData(false, FrameConstruction.StructuralBolted, 4.0)]
        [InlineData(true, FrameConstruction.Formed, 0.0)]
        [InlineData(true, FrameConstruction.StructuralBolted, 0.0)]
        [InlineData(true, FrameConstruction.StructuralBolted, 4.0)]
        public void TheLateralMeasuresTheFirstRowOfDesviadoresFromTheTroquelOfThePost(bool pushBack, FrameConstruction construction, double peralte)
        {
            var catalog = Catalog;
            var design = Structure(construction, peralte, guide: false);

            DynamicRackSystem structure;
            IReadOnlyList<HeaderBlockInstance> lateral;
            if (pushBack)
            {
                var system = new PushBackResolver(catalog).Resolve(new PushBackDesign { Structure = design });
                structure = system.Structure;
                lateral = new PushBackSystemLateralBuilder().Build(system, catalog).Flatten().Instances;

                // The desviador of a bed (the one a composite rack draws) reads the same troquel.
                var ofBed = PushBackDiverterPlan.Lateral(system, catalog, structure.Fronts[0]);
                Assert.NotEmpty(ofBed);
                Assert.Equal(R(Hook(catalog, structure, Frontal).Y + FirstHeight), R(ofBed.Min(desviador => desviador.ConnectionAnchor.Y)));
            }
            else
            {
                structure = new DynamicRackSystemResolver(catalog).Resolve(design).System;
                lateral = new DynamicSystemLateralBuilder().Build(structure, catalog).Flatten().Instances;
            }

            Assert.Equal(construction, structure.HeaderConstruction);
            var hook = Hook(catalog, structure, Frontal);
            Assert.True(hook.Y > 0.0);

            var desviadores = Of(lateral, Deviator);
            Assert.NotEmpty(desviadores);
            Assert.Equal(R(hook.Y + FirstHeight), R(desviadores.Min(desviador => desviador.ConnectionAnchor.Y)));
        }

        [Theory]
        [InlineData(false, FrameConstruction.Formed, 0.0)]
        [InlineData(false, FrameConstruction.StructuralBolted, 0.0)]
        [InlineData(false, FrameConstruction.StructuralBolted, 4.0)]
        [InlineData(true, FrameConstruction.Formed, 0.0)]
        [InlineData(true, FrameConstruction.StructuralBolted, 0.0)]
        [InlineData(true, FrameConstruction.StructuralBolted, 4.0)]
        public void ThePlantaKeepsTheDesviadoresOnTheOriginOfTheirPost(bool pushBack, FrameConstruction construction, double peralte)
        {
            // Not a correction (decisions §36): the block of the planta goes origin to origin with the post. It is its contract, and
            // the hook of the larguero does not move it.
            var catalog = Catalog;
            var design = Structure(construction, peralte, guide: false);

            DynamicRackSystem structure;
            IReadOnlyList<HeaderBlockInstance> planta;
            if (pushBack)
            {
                var system = new PushBackResolver(catalog).Resolve(new PushBackDesign { Structure = design });
                structure = system.Structure;
                planta = new PushBackSystemPlantaBuilder().Build(system, catalog);
            }
            else
            {
                structure = new DynamicRackSystemResolver(catalog).Resolve(design).System;
                planta = new DynamicSystemPlantaBuilder().Build(structure, catalog);
            }

            Assert.Equal(construction, structure.HeaderConstruction);
            Assert.True(Hook(catalog, structure, Planta).Y > 0.0);

            var posts = DynamicFrontGeometry.Compute(structure, catalog).PostPositions.Select(R).ToList();
            var desviadores = Of(planta, Deviator);
            Assert.NotEmpty(desviadores);
            Assert.All(desviadores, desviador => Assert.Contains(R(desviador.ConnectionAnchor.Y), posts));
        }

        [Theory]
        [InlineData(FrameConstruction.Formed)]
        [InlineData(FrameConstruction.StructuralBolted)]
        public void TheLateralOfACompositePushBackMeasuresTheFirstRowFromTheTroquelOfThePost(FrameConstruction construction)
        {
            var catalog = Catalog;
            var design = new PushBackDesign
            {
                Structure = Structure(construction, 0.0, guide: false),
                SideB = new PushBackSideDesign { IsPresent = true, LoadLevels = 3, FirstLevelHeight = 6.0 },
                Composite = new PushBackCompositeDesign { Gap = 0.0, CentralSeparator = false, DefaultTopology = PushBackCellTopology.Encontradas }
            };
            design.Structure.Fronts.Add(new DynamicRackFrontDesign { PalletCount = 1, LoadLevels = 3, PalletsDeep = 4, DepthStartPosition = 1 });
            design.Fronts.Add(new PushBackFrontConfig { DefaultPalletsDeep = 4 });
            design.SideB.Fronts.Add(new DynamicRackFrontDesign { PalletCount = 1, LoadLevels = 3, PalletsDeep = 4, DepthStartPosition = 1 });
            design.SideB.FrontConfigs.Add(new PushBackFrontConfig { DefaultPalletsDeep = 4 });

            var system = new PushBackResolver(catalog).Resolve(design);
            Assert.True(system.IsComposite);
            Assert.Equal(construction, system.Structure.HeaderConstruction);

            var hook = Hook(catalog, system.Structure, Frontal);
            var desviadores = Of(new PushBackSystemLateralBuilder().Build(system, catalog).Flatten().Instances, Deviator);
            Assert.NotEmpty(desviadores);
            Assert.Equal(R(hook.Y + FirstHeight), R(desviadores.Min(desviador => desviador.ConnectionAnchor.Y)));
        }

        // ------------------------------------------------------------------ the desviador of a Selectivo

        private static SelectivePalletDesign Selective(FrameConstruction construction, double peralte)
        {
            var design = new SelectivePalletDesign
            {
                PostId = FormedPost, PostPeralte = peralte, PalletTolerance = 4.0, VerticalClearance = 6.0, PalletDepth = 48.0, DepthCount = 1,
                HeaderConstruction = construction
            };

            for (var front = 0; front < 2; front++)
            {
                design.Bays.Add(BayOf(front));
            }

            design.SafetySelections.Add(new SelectiveSafetySelection
            {
                ElementId = Deviator, Quantity = 1, Side = SafetySide.Both, DesviadorLongitud = 18.0, DesviadorPrimerNivelAltura = FirstHeight
            });
            return design;
        }

        private static SelectiveBayDesign BayOf(int front)
        {
            var bay = new SelectiveBayDesign { FloorBeam = true };
            if (front == 1)
            {
                // A «medio frente»: its intermediate post is a column of the desviador too.
                bay.Segments.Add(new SelectiveSegment { Length = 30.0, Loaded = true });
                bay.Segments.Add(new SelectiveSegment { Length = 0.0, Loaded = true });
            }

            for (var level = 0; level < 3; level++)
            {
                bay.Levels.Add(new SelectiveCell { Pallet = new Tarima { Frente = 40.0, Alto = 44.0 }, PalletCount = 2, BeamId = Round, BeamPeralte = 4.0 });
            }

            return bay;
        }

        /// <summary>The hook of the larguero on the posts of a Selectivo: the channel of its peralte, or its formed post.</summary>
        private static Point2D SelectiveHook(RackCatalog catalog, SelectiveRackSystem system, double peralte)
        {
            var structural = system.HeaderConstruction == FrameConstruction.StructuralBolted;
            var postId = system.PostId;
            if (structural)
            {
                postId = peralte > 3.0 ? StructuralHeaderFixtures.FourInchPost : StructuralHeaderFixtures.Post;
                Assert.Equal(postId, system.StructuralPostId);
            }

            return Checked(catalog, postId, structural, peralte, Frontal);
        }

        /// <summary>
        /// The frontal of a Selectivo of three posts of frame and a «medio frente» in its second front. The desviador of each post of
        /// frame is <paramref name="hooks"/> from the origin of its post; the largueros hang from those same points; the desviador of
        /// the intermediate post is where the larguero of its tramo hangs; and the first row of every post is at
        /// <paramref name="firstRow"/>.
        /// </summary>
        private static void AssertTheDesviadoresAreOnTheHookOfEachPost(
            RackCatalog catalog, SelectiveRackSystem system, double[] hooks, double firstRow)
        {
            var layout = SelectivePostGeometry.Compute(system, catalog);
            Assert.Equal(3, layout.PostXs.Count);

            var frontal = new SelectiveFrontalBuilder().Build(system, catalog);
            var desviadores = Of(frontal, Deviator);
            var columns = desviadores.Select(desviador => R(desviador.ConnectionAnchor.X)).Distinct().OrderBy(x => x).ToList();
            Assert.Equal(4, columns.Count);
            Assert.Equal(R(layout.PostXs[0] + hooks[0]), columns[0]);
            Assert.Equal(R(layout.PostXs[1] + hooks[1]), columns[1]);
            Assert.Equal(R(layout.PostXs[2] + hooks[2]), columns[3]);

            // Where a larguero starts: the two fronts and the second tramo of the «medio frente».
            var beamHooks = frontal.Where(item => item.Role == HeaderBlockRole.Beam)
                .Select(item => R(item.ConnectionAnchor.X)).Distinct().OrderBy(x => x).ToList();
            Assert.Equal(new[] { columns[0], columns[1], columns[2] }, beamHooks);

            Assert.All(columns, column => Assert.Equal(
                R(firstRow),
                R(desviadores.Where(desviador => R(desviador.ConnectionAnchor.X) == column).Min(desviador => desviador.ConnectionAnchor.Y))));
        }

        private static void AssertTheFirstRowOfEachCorte(RackCatalog catalog, SelectiveRackSystem system, double firstRow)
        {
            var cortes = new SelectiveLateralBuilder().Cortes(system, catalog);
            Assert.Equal(3, cortes.Count);
            Assert.All(cortes, corte =>
            {
                var desviadores = Of(corte.Largueros, Deviator);
                Assert.NotEmpty(desviadores);
                Assert.Equal(R(firstRow), R(desviadores.Min(desviador => desviador.ConnectionAnchor.Y)));
            });
        }

        [Theory]
        [InlineData(FrameConstruction.Formed, 3.0)]
        [InlineData(FrameConstruction.StructuralBolted, 3.0)] // the channel of 3 in
        [InlineData(FrameConstruction.StructuralBolted, 4.0)] // the channel of 4 in
        public void TheFirstRowOfDesviadoresOfASelectivoMeasuresFromTheTroquelOfThePostTheRackDraws(FrameConstruction construction, double peralte)
        {
            var catalog = Catalog;
            var system = new SelectiveGeometryResolver().Resolve(Selective(construction, peralte), catalog);
            Assert.Equal(construction, system.HeaderConstruction);
            var hook = SelectiveHook(catalog, system, peralte);
            Assert.True(hook.Y > 0.0);

            // Every post, the intermediate one of the «medio frente» included.
            var plan = SelectiveDesviadorPlan.Build(system, catalog);
            var firstRow = plan.Spots.Where(spot => spot.Level == 0).ToList();
            Assert.Equal(4 * 2, firstRow.Count); // three posts of frame and one intermediate, on the two faces
            Assert.All(firstRow, spot => Assert.Equal(R(hook.Y + FirstHeight), R(spot.Y)));

            // The frontal draws the plan.
            var desviadores = Of(new SelectiveFrontalBuilder().Build(system, catalog), Deviator);
            Assert.NotEmpty(desviadores);
            Assert.Equal(R(hook.Y + FirstHeight), R(desviadores.Min(desviador => desviador.ConnectionAnchor.Y)));

            // And so does the corte of each post of frame.
            AssertTheFirstRowOfEachCorte(catalog, system, hook.Y + FirstHeight);
        }

        [Theory]
        [InlineData(FrameConstruction.Formed, 3.0)]
        [InlineData(FrameConstruction.StructuralBolted, 3.0)]
        [InlineData(FrameConstruction.StructuralBolted, 4.0)]
        public void TheFrontalOfASelectivoPutsEachDesviadorWhereTheLargueroHooksOnItsPost(FrameConstruction construction, double peralte)
        {
            var catalog = Catalog;
            var system = new SelectiveGeometryResolver().Resolve(Selective(construction, peralte), catalog);
            var hook = SelectiveHook(catalog, system, peralte);
            Assert.True(hook.X > 0.0);

            var layout = SelectivePostGeometry.Compute(system, catalog);
            var frontal = new SelectiveFrontalBuilder().Build(system, catalog);
            var desviadores = Of(frontal, Deviator);
            Assert.NotEmpty(desviadores);

            // Where a larguero starts, the desviador of that post is on the same X: the two fronts and the second tramo of the «medio frente».
            var beamHooks = frontal.Where(item => item.Role == HeaderBlockRole.Beam).Select(item => R(item.ConnectionAnchor.X)).Distinct().ToList();
            Assert.Equal(3, beamHooks.Count);
            Assert.All(beamHooks, x => Assert.Contains(desviadores, desviador => R(desviador.ConnectionAnchor.X) == x));

            // And the last post, where no larguero starts, has its own at its troquel.
            var columns = desviadores.Select(desviador => R(desviador.ConnectionAnchor.X)).Distinct().OrderBy(x => x).ToList();
            Assert.Equal(4, columns.Count);
            Assert.Equal(R(layout.PostXs[2] + layout.TroquelXs[2]), columns[3]);
            Assert.Equal(R(hook.X), R(layout.TroquelXs[2]));

            AssertTheDesviadoresAreOnTheHookOfEachPost(catalog, system, new[] { hook.X, hook.X, hook.X }, hook.Y + FirstHeight);
        }

        [Fact]
        public void TheDesviadorOfASelectivoFollowsTheLargueroOntoACustomCabeceraOfAnotherChannel()
        {
            // The rack is of the channel of 3 in; the cabecera of its second post is a custom one of the channel of 4 in. The larguero
            // of that post hangs from the hook of the channel of 4 in, 1.25 in from the origin of the post. The desviador named the
            // formed post the rack keeps, with the peralte of the run, and stayed at 0.75 in: half an inch from the larguero.
            var catalog = Catalog;
            var design = Selective(FrameConstruction.StructuralBolted, 3.0);
            design.PostCabeceras.Add(null);
            design.PostCabeceras.Add(SystemCabecera.BuildStructural(catalog, StructuralHeaderFixtures.FourInchPost, 200.0, 42.0));

            var system = new SelectiveGeometryResolver().Resolve(design, catalog);
            Assert.Equal(FrameConstruction.StructuralBolted, system.HeaderConstruction);
            Assert.Equal(StructuralHeaderFixtures.Post, system.StructuralPostId);
            Assert.Equal(StructuralHeaderFixtures.FourInchPost, system.PostCabeceras[1]?.LeftPost?.PostCatalogId);

            AssertTheDesviadoresAreOnTheHookOfEachPost(
                catalog, system, new[] { 0.75, 1.25, 0.75 }, Written(structural: true, 4.0, Frontal).Y + FirstHeight);
        }

        [Fact]
        public void TheDesviadorOfASelectivoFollowsTheLargueroOnAPostWhosePeralteNoChannelHas()
        {
            // The second post asks for a peralte of 3.5 in. No channel has it, and the post is the channel of the rack, of 3 in: its
            // larguero hangs 0.75 in from the origin of the post. The desviador slid with the 3.5 in on the formula of the formed post
            // and stayed at 1 in: a quarter of an inch from the larguero.
            var catalog = Catalog;
            var design = Selective(FrameConstruction.StructuralBolted, 3.0);
            design.PostPeraltes.Add(3.0);
            design.PostPeraltes.Add(3.5);
            design.PostPeraltes.Add(3.0);

            var system = new SelectiveGeometryResolver().Resolve(design, catalog);
            Assert.Equal(FrameConstruction.StructuralBolted, system.HeaderConstruction);
            Assert.Equal(3.5, system.PostPeraltes[1]);

            AssertTheDesviadoresAreOnTheHookOfEachPost(
                catalog, system, new[] { 0.75, 0.75, 0.75 }, Written(structural: true, 3.0, Frontal).Y + FirstHeight);
        }

        [Fact]
        public void TheDesviadoresOfAFormedSelectivoKeepTheHookOfThePeralteOfEachPost()
        {
            // Not a correction: a formed rack does not change (decisions §36). Posts of 3, 4 and 3 in: the hook slides with the peralte
            // of EACH post, and the intermediate post of the «medio frente» takes the one of the left post of its front.
            var catalog = Catalog;
            var design = Selective(FrameConstruction.Formed, 3.0);
            design.PostPeraltes.Add(3.0);
            design.PostPeraltes.Add(4.0);
            design.PostPeraltes.Add(3.0);

            var system = new SelectiveGeometryResolver().Resolve(design, catalog);
            Assert.Equal(new[] { 3.0, 4.0, 3.0 }, system.PostPeraltes.ToArray());

            AssertTheDesviadoresAreOnTheHookOfEachPost(
                catalog, system, new[] { 0.75, 1.25, 0.75 }, Written(structural: false, 3.0, Frontal).Y + FirstHeight);
        }

        [Theory]
        [InlineData(3.0)]
        [InlineData(4.0)]
        public void EachFondoOfAStructuralSelectivoHasItsDesviadoresOnTheHookOfTheLarguero(double peralte)
        {
            // The frontal is drawn one fondo at a time, from the view of that fondo: the hook is the one of the channel in each.
            var catalog = Catalog;
            var design = Selective(FrameConstruction.StructuralBolted, peralte);
            design.DepthCount = 2;
            design.SeparatorLengths.Add(8.0);
            design.ExtraFondoBays.Add(new List<SelectiveBayDesign> { BayOf(0), BayOf(1) });

            var system = new SelectiveGeometryResolver().Resolve(design, catalog);
            Assert.Equal(2, SelectiveDepthLayout.Offsets(system).Count);
            var hook = SelectiveHook(catalog, system, peralte);

            for (var fondo = 0; fondo < 2; fondo++)
            {
                AssertTheDesviadoresAreOnTheHookOfEachPost(
                    catalog, SelectiveDepthLayout.FondoSystemView(system, fondo), new[] { hook.X, hook.X, hook.X }, hook.Y + FirstHeight);
            }

            AssertTheFirstRowOfEachCorte(catalog, system, hook.Y + FirstHeight);
        }

        [Theory]
        [InlineData(FrameConstruction.Formed, 3.0)]
        [InlineData(FrameConstruction.StructuralBolted, 3.0)]
        [InlineData(FrameConstruction.StructuralBolted, 4.0)]
        public void ThePlantaOfASelectivoKeepsTheDesviadoresOnTheOriginOfTheirPost(FrameConstruction construction, double peralte)
        {
            // Not a correction (decisions §36): the block of the planta goes origin to origin with the post.
            var catalog = Catalog;
            var system = new SelectiveGeometryResolver().Resolve(Selective(construction, peralte), catalog);
            Assert.True(SelectiveHook(catalog, system, peralte).X > 0.0);

            var layout = SelectivePostGeometry.Compute(system, catalog);
            var desviadores = Of(new SelectivePlantaBuilder().Build(system, catalog), Deviator);
            Assert.NotEmpty(desviadores);

            // Along the run, which is the Y of the planta: the three posts of frame and the intermediate one, none moved by the hook.
            var rows = desviadores.Select(desviador => R(desviador.ConnectionAnchor.Y)).Distinct().OrderBy(y => y).ToList();
            Assert.Equal(4, rows.Count);
            Assert.Equal(R(layout.PostXs[0]), rows[0]);
            Assert.Equal(R(layout.PostXs[1]), rows[1]);
            Assert.Equal(R(layout.PostXs[2]), rows[3]);
            Assert.True(rows[2] > rows[1] && rows[2] < rows[3]);

            // The intermediate one is on the origin of its post too: a hook away from where the larguero of its tramo hangs.
            var tramo = new SelectiveFrontalBuilder().Build(system, catalog)
                .Where(item => item.Role == HeaderBlockRole.Beam).Select(item => R(item.ConnectionAnchor.X)).Distinct().OrderBy(x => x).Last();
            Assert.Equal(R(tramo - layout.TroquelXs[1]), rows[2]);
        }
    }
}
