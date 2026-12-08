using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using RackCad.Application.Bom;
using RackCad.Application.Catalogs;
using RackCad.Application.Drawing;
using RackCad.Application.Geometry;
using RackCad.Application.RackFrames;
using RackCad.Application.Systems.Dynamic;
using RackCad.Application.Systems.PushBack;
using RackCad.Application.VentanaRackCad;
using RackCad.Domain.RackFrames;
using RackCad.Domain.Systems.Dynamic;
using RackCad.Domain.Systems.PushBack;
using RackCad.Domain.Systems.Shared;
using Xunit;

namespace RackCad.Tests
{
    /// <summary>
    /// I-72 A-16 — the poste tope on the REAR TOPE of a Push Back of structural cabeceras. The Owner tested the poste tope of A-15
    /// on the Selectivo and asked for the same here: «Funciona bien, falta agregarlo al pushback» (decisions §46).
    /// <para>
    /// The point <c>TROQUEL_ESTRUCTURAL</c> of the poste tope goes on the <c>TROQUEL</c> of the CPS post, in the lateral, the rear
    /// frontal and the planta, at the height of the tope of a formed Push Back on the grid of 4 in of the CPS. A side with no type
    /// takes the poste tope. The values below are WRITTEN OUT from <c>assets/catalogs/connection-layout.csv</c> (the Owner's in
    /// A-15): these tests do not ask the product where the points are.
    /// </para>
    /// </summary>
    public class StructuralPushBackPosteTopeTests
    {
        private const string Poste = "POSTE_3_1_5_8_TOPE";
        private const string Larguero = PushBackRearTopeBuilder.TopePieceId;
        private const string HighBeam = PushBackDefaults.HighEndBeamCatalogId;
        private const double Tolerance = 1e-4;

        // The TROQUEL_ESTRUCTURAL of the poste tope, by view, from the origin of the block.
        private static readonly Point2D LateralPoint = new Point2D(0.875, 0.4346);
        private static readonly Point2D PlantaPoint = new Point2D(0.875, -0.6875);
        private static readonly Point2D FrontalPoint = new Point2D(-0.75, 0.4346);

        // The TROQUEL of the CPS: Y 0.875 in the elevations, then every 4 in; X 0 in the lateral and the planta; X 0.75 (channel of
        // 3 in) or 1.25 (channel of 4 in) in the frontal; Y 0.75 or 1.25 in the planta.
        private const double TroquelY = 0.875;
        private const double Pitch = 4.0;

        private static double FrontalTroquelX(double peralte) => peralte > 3.0 ? 1.25 : 0.75;

        private static double PlantaTroquelY(double peralte) => peralte > 3.0 ? 1.25 : 0.75;

        /// <summary>The flange of the channel: how far before the boundary a reinforced derived post starts (FIN_PATIN, A-14).</summary>
        private static double Flange(double peralte) => peralte > 3.0 ? 1.584 : 1.41;

        private static RackCatalog Catalog => JsonRackCatalogProvider.FromBaseDirectory().Load();

        private static double R(double value) => Math.Round(value, 4);

        // ------------------------------------------------------------------ the racks

        private const int LadderLevels = 6;

        /// <summary>
        /// The ladder of A-14: one front of EIGHT fondos, one bed per level from three to eight fondos deep. The bed of four ends on
        /// the reinforced derived post; the other five on a post of a cabecera.
        /// </summary>
        private static PushBackSystem Ladder(FrameConstruction construction, double peralte = 0.0, string piece = null)
        {
            var catalog = Catalog;
            var state = new PushBackEditorState();
            var inputs = state.LoadNew();
            inputs.Pallet = new PalletSpecification(42.0, 48.0, 60.0, 1000.0, "kg");
            inputs.PalletsDeep = 8;
            inputs.HeaderConstruction = construction;
            inputs.DerivedPostReinforced = true;
            if (peralte > 0.0)
            {
                inputs.PostPeralte = peralte;
            }

            state.RearTopePieceId = piece;
            state.SetFrontCount(1);
            state.Structure.Fronts[0].LoadLevels = LadderLevels;
            state.Structure.Fronts[0].PalletsDeep = 8;
            state.AdjustLevels(0, 0);
            for (var level = 0; level < LadderLevels; level++)
            {
                state.ToggleCell(0, level, false);
                state.ApplyPalletsDeep(level + 3, DynamicRackCellScope.Cell);
            }

            var computation = new PushBackEditorDesignAssembler(catalog).Build(state, inputs);
            Assert.True(computation.IsValid, computation.Error);
            var system = computation.System;
            Assert.Equal(construction, system.Structure.HeaderConstruction);
            if (construction == FrameConstruction.StructuralBolted)
            {
                Assert.Equal(
                    peralte > 3.0 ? StructuralHeaderFixtures.FourInchPost : StructuralHeaderFixtures.Post,
                    DynamicFrontGeometry.PostId(system.Structure, catalog));
            }

            return system;
        }

        /// <summary>A Push Back of two sides whose beds meet («encontradas»): each side has its high end, with the other hand.</summary>
        private static PushBackSystem TwoSided(FrameConstruction construction)
        {
            var catalog = Catalog;
            var state = new PushBackCompositeEditorState();
            state.SideA.LoadNew();
            state.SetSlotCount(1);
            state.SetSideBPresent(true);
            state.SetSlotPresent(PushBackSide.B, 0, true);
            foreach (var side in new[] { PushBackSide.A, PushBackSide.B })
            {
                var matrix = state.Of(side).Structure;
                for (var index = 0; index < matrix.Count; index++)
                {
                    matrix.Fronts[index].PalletsDeep = 4;
                    state.Of(side).AdjustLevels(index, 2 - matrix.Fronts[index].LoadLevels);
                }
            }

            state.SetDefaults(PushBackCellTopology.Encontradas, PushBackRunDirection.AToB);
            var inputs = PushBackEditorInputs.NewDesign();
            inputs.Pallet = new PalletSpecification(42.0, 48.0, 60.0, 1000.0, "kg");
            inputs.PalletsDeep = 4;
            inputs.HeaderConstruction = construction;

            var system = new PushBackCompositeEditorAssembler(catalog).Build(state, inputs, catalog).System;
            Assert.NotNull(system);
            Assert.True(system.IsComposite);
            Assert.Equal(construction, system.Structure.HeaderConstruction);
            return system;
        }

        // ------------------------------------------------------------------ the views

        private static IReadOnlyList<HeaderBlockInstance> Lateral(PushBackSystem system, RackCatalog catalog)
            => new PushBackSystemLateralBuilder().Build(system, catalog).Flatten().Instances;

        /// <summary>The lateral cut at <paramref name="postIndex"/>: there each bed ends where it ends (the unsectioned lateral
        /// puts every high end at the end of the rack).</summary>
        private static IReadOnlyList<HeaderBlockInstance> Cut(PushBackSystem system, RackCatalog catalog, int postIndex)
            => new PushBackSystemLateralBuilder().Build(system, catalog, postIndex).Flatten().Instances;

        private static IReadOnlyList<HeaderBlockInstance> Frontal(PushBackSystem system, RackCatalog catalog)
            => new PushBackSystemFrontalBuilder().BuildPlan(system, catalog, PushBackFrontalEnd.Posterior).Flatten().Instances;

        private static IReadOnlyList<HeaderBlockInstance> Planta(PushBackSystem system, RackCatalog catalog)
            => new PushBackSystemPlantaBuilder().BuildPlan(system, catalog).Flatten().Instances;

        private static List<HeaderBlockInstance> Topes(IEnumerable<HeaderBlockInstance> view)
            => view.Where(item => item.Role == HeaderBlockRole.Tope).ToList();

        private static List<HeaderBlockInstance> Salidas(IEnumerable<HeaderBlockInstance> view)
            => view.Where(item => item.Role == HeaderBlockRole.Beam && item.PieceId == HighBeam).ToList();

        private static List<HeaderBlockInstance> Posts(IEnumerable<HeaderBlockInstance> view)
            => view.Where(item => item.Role == HeaderBlockRole.Post).ToList();

        private static int Topes(BillOfMaterials bom, string pieceId)
            => bom.Components
                .Where(component => component.Category == PushBackBomBuilder.RearTope && component.ProfileId == pieceId)
                .Sum(component => component.Quantity);

        private static int AllTopes(BillOfMaterials bom)
            => bom.Components.Where(component => component.Category == PushBackBomBuilder.RearTope).Sum(component => component.Quantity);

        /// <summary>
        /// The tope is the poste tope and its point, reflected with the instance, is its anchor. The anchor itself is checked against
        /// the post and the larguero by each test: this alone would only repeat the product.
        /// </summary>
        private static void EntersByItsPoint(HeaderBlockInstance tope, Point2D point)
        {
            Assert.Equal(Poste, tope.PieceId);
            Assert.Equal(R(tope.ConnectionAnchor.X), R(tope.Insertion.X + (tope.MirroredX ? -point.X : point.X)));
            Assert.Equal(R(tope.ConnectionAnchor.Y), R(tope.Insertion.Y + point.Y));
        }

        /// <summary>A troquel of the CPS in an elevation: 0.875 in from the origin of the post, then every 4 in.</summary>
        private static bool OnTheGrid(double y) => Math.Abs(Math.IEEERemainder(y - TroquelY, Pitch)) < Tolerance;

        /// <summary>
        /// The height of the tope of a formed Push Back over its larguero: the rise of the Selectivo, 8 in snapped to a troquel (at
        /// most half a step of 4 in away), plus 4 in (PB-VAL-03).
        /// </summary>
        private static void RisesAsAFormedTope(double topeY, double largueroY)
            => Assert.InRange(topeY - largueroY, 8.0 - Pitch / 2.0 + 4.0 - Tolerance, 8.0 + Pitch / 2.0 + 4.0 + Tolerance);

        // ------------------------------------------------------------------ A16-INV-01: the piece

        [Fact]
        public void AStructuralSideWithNoTypeTakesThePosteTopeAndAFormedOneTheLargueroTope()
        {
            var catalog = Catalog;
            var structural = HeaderConstructionRules.StructuralBolted;
            var formed = HeaderConstructionRules.Formed;

            Assert.Equal(Poste, PushBackRearTopeBuilder.ResolvePieceId(catalog, new PushBackRearTopeConfig(), structural));
            Assert.Equal(Larguero, PushBackRearTopeBuilder.ResolvePieceId(catalog, new PushBackRearTopeConfig(), formed));
            Assert.Equal(Larguero, PushBackRearTopeBuilder.ResolvePieceId(catalog, new PushBackRearTopeConfig()));

            // A type chosen by hand that the catalog has is kept, in both; an unknown one falls back to the default of the type.
            Assert.Equal(Larguero, PushBackRearTopeBuilder.ResolvePieceId(catalog, new PushBackRearTopeConfig { PieceId = Larguero }, structural));
            Assert.Equal(Poste, PushBackRearTopeBuilder.ResolvePieceId(catalog, new PushBackRearTopeConfig { PieceId = Poste }, formed));
            Assert.Equal(Poste, PushBackRearTopeBuilder.ResolvePieceId(catalog, new PushBackRearTopeConfig { PieceId = "NO_EXISTE" }, structural));
            Assert.Equal(Larguero, PushBackRearTopeBuilder.ResolvePieceId(catalog, new PushBackRearTopeConfig { PieceId = "NO_EXISTE" }, formed));

            // A catalog with no piece for the CPS: the larguero tope, which then is not placed.
            Assert.Equal(Larguero, PushBackRearTopeBuilder.DefaultPieceId(new RackCatalog(), structural));
            Assert.False(structural.TopeFits(new RackCatalog(), Larguero));
        }

        // ------------------------------------------------------------------ A16-INV-02: the lateral

        [Theory]
        [InlineData(3.0)]
        [InlineData(4.0)]
        public void InTheLateralThePosteTopeEntersTheTroquelOfThePostItsLargueroDeSalidaHangsFrom(double peralte)
        {
            var catalog = Catalog;
            var system = Ladder(FrameConstruction.StructuralBolted, peralte);
            var cut = Cut(system, catalog, 0);
            var topes = Topes(cut);
            var salidas = Salidas(cut);

            Assert.Equal(LadderLevels, topes.Count);
            Assert.Equal(LadderLevels, salidas.Count);
            foreach (var tope in topes)
            {
                EntersByItsPoint(tope, LateralPoint);

                // The TROQUEL of the CPS is at X 0 of the channel in this view, where the larguero de salida hangs: the line of it.
                var salida = Assert.Single(salidas, beam => Math.Abs(beam.ConnectionAnchor.X - tope.ConnectionAnchor.X) < Tolerance);
                Assert.True(OnTheGrid(tope.ConnectionAnchor.Y), "Y " + tope.ConnectionAnchor.Y + " is not a troquel of the CPS");
                RisesAsAFormedTope(tope.ConnectionAnchor.Y, salida.Insertion.Y);

                // The hand of the tope is the contrary of its larguero's, as in a formed rack.
                Assert.NotEqual(salida.MirroredX, tope.MirroredX);
            }

            // The bed of four fondos ends on the reinforced derived post: its tope goes on the origin of the primary channel (A-14).
            var boundary = Assert.Single(system.Structure.GetDerivedPostOffsets());
            Assert.Contains(topes, tope => Math.Abs(tope.ConnectionAnchor.X - (boundary - Flange(peralte))) < Tolerance);
            Assert.DoesNotContain(topes, tope => Math.Abs(tope.ConnectionAnchor.X - boundary) < Tolerance);
        }

        [Fact]
        public void ATopeDrawnInMirrorReflectsItsPointAndStaysOnTheTroquel()
        {
            var catalog = Catalog;
            var system = TwoSided(FrameConstruction.StructuralBolted);
            var cut = Lateral(system, catalog);
            var topes = Topes(cut);
            var salidas = Salidas(cut);

            Assert.Contains(topes, tope => tope.MirroredX);
            Assert.Contains(topes, tope => !tope.MirroredX);
            foreach (var tope in topes)
            {
                EntersByItsPoint(tope, LateralPoint);
                Assert.True(OnTheGrid(tope.ConnectionAnchor.Y), "Y " + tope.ConnectionAnchor.Y + " is not a troquel of the CPS");
                Assert.Contains(salidas, beam => Math.Abs(beam.ConnectionAnchor.X - tope.ConnectionAnchor.X) < Tolerance);
            }
        }

        // ------------------------------------------------------------------ A16-INV-03: the rear frontal and the planta

        [Theory]
        [InlineData(3.0)]
        [InlineData(4.0)]
        public void InTheRearFrontalThePosteTopeEntersTheTroquelOfAPost(double peralte)
        {
            var catalog = Catalog;
            var view = Frontal(Ladder(FrameConstruction.StructuralBolted, peralte), catalog);
            var topes = Topes(view);
            var posts = Posts(view);
            var salidas = Salidas(view);

            Assert.NotEmpty(topes);
            foreach (var tope in topes)
            {
                EntersByItsPoint(tope, FrontalPoint);
                Assert.False(tope.MirroredX);   // the rear tope goes without mirror in the frontal (Owner 2026-07-24)
                Assert.Contains(posts, post => Math.Abs(
                    post.Insertion.X + (post.MirroredX ? -FrontalTroquelX(peralte) : FrontalTroquelX(peralte)) - tope.ConnectionAnchor.X) < Tolerance);
                Assert.True(OnTheGrid(tope.ConnectionAnchor.Y), "Y " + tope.ConnectionAnchor.Y + " is not a troquel of the CPS");
                Assert.Contains(salidas, beam =>
                {
                    var rise = tope.ConnectionAnchor.Y - beam.Insertion.Y;
                    return rise >= 10.0 - Tolerance && rise <= 14.0 + Tolerance;
                });
            }
        }

        [Theory]
        [InlineData(3.0)]
        [InlineData(4.0)]
        public void InThePlantaThePosteTopeEntersTheTroquelOfAPostOnTheLineOfItsLargueroDeSalida(double peralte)
        {
            var catalog = Catalog;
            var view = Planta(Ladder(FrameConstruction.StructuralBolted, peralte), catalog);
            var topes = Topes(view);
            var posts = Posts(view);
            var salidas = Salidas(view);

            Assert.NotEmpty(topes);
            foreach (var tope in topes)
            {
                EntersByItsPoint(tope, PlantaPoint);

                // The depth is the larguero de salida's (I-42 4B); the transverse line, the TROQUEL of a post in this view.
                Assert.Contains(salidas, beam => Math.Abs(beam.Insertion.X - tope.ConnectionAnchor.X) < Tolerance);
                Assert.Contains(posts, post => Math.Abs(post.Insertion.Y + PlantaTroquelY(peralte) - tope.ConnectionAnchor.Y) < Tolerance);
            }
        }

        // ------------------------------------------------------------------ A16-INV-04: the BOM and the views agree with a formed rack

        [Theory]
        [InlineData(false)]
        [InlineData(true)]
        public void TheStructuralRackDrawsAndCountsTheTopesOfTheFormedOneWithThePosteTope(bool twoSided)
        {
            var catalog = Catalog;
            var formed = twoSided ? TwoSided(FrameConstruction.Formed) : Ladder(FrameConstruction.Formed);
            var structural = twoSided ? TwoSided(FrameConstruction.StructuralBolted) : Ladder(FrameConstruction.StructuralBolted);

            Assert.Equal(Topes(Lateral(formed, catalog)).Count, Topes(Lateral(structural, catalog)).Count);
            Assert.Equal(Topes(Frontal(formed, catalog)).Count, Topes(Frontal(structural, catalog)).Count);
            Assert.Equal(Topes(Planta(formed, catalog)).Count, Topes(Planta(structural, catalog)).Count);
            Assert.NotEmpty(Topes(Lateral(structural, catalog)));

            var formedBom = PushBackBomBuilder.Build(formed, catalog);
            var structuralBom = PushBackBomBuilder.Build(structural, catalog);
            Assert.True(AllTopes(formedBom) > 0);
            Assert.Equal(AllTopes(formedBom), Topes(formedBom, Larguero));
            Assert.Equal(AllTopes(formedBom), Topes(structuralBom, Poste));
            Assert.Equal(AllTopes(formedBom), AllTopes(structuralBom));
        }

        // ------------------------------------------------------------------ A16-INV-06: the formed rack does not change

        [Fact]
        public void AFormedRackKeepsItsLargueroTopesByTheirOrigin()
        {
            var catalog = Catalog;
            var system = Ladder(FrameConstruction.Formed);
            var topes = Topes(Lateral(system, catalog)).Concat(Topes(Frontal(system, catalog))).Concat(Topes(Planta(system, catalog))).ToList();

            Assert.NotEmpty(topes);
            Assert.All(topes, tope =>
            {
                Assert.Equal(Larguero, tope.PieceId);
                Assert.Equal(R(tope.ConnectionAnchor.X), R(tope.Insertion.X));
                Assert.Equal(R(tope.ConnectionAnchor.Y), R(tope.Insertion.Y));
            });
        }

        // ------------------------------------------------------------------ A16-INV-05: the words of the window

        [Fact]
        public void TheWindowNamesTheVariantThatDoesNotGoAndTheOnesThatDo()
        {
            Assert.Equal(
                "La variante «Larguero» no va en una cabecera estructural: este rack no dibuja ni cuenta tope posterior. Elige «Poste».",
                PushBackDraftEditor.TopeNotFitText("Larguero", new[] { "Poste" }));
            Assert.Equal(
                "Lado B: la variante «Larguero» no va en una cabecera estructural: ese lado no dibuja ni cuenta tope posterior. "
                + "Elige «Poste» o «Otro».",
                PushBackDraftEditor.TopeNotFitText("Larguero", new[] { "Poste", "Otro" }, "B"));
            Assert.Equal(
                "La variante «Larguero» no va en una cabecera estructural: este rack no dibuja ni cuenta tope posterior. "
                + "El catálogo no tiene un tope para el poste estructural.",
                PushBackDraftEditor.TopeNotFitText("Larguero", Array.Empty<string>()));
        }

        // ------------------------------------------------------------------ A16-INV-07: one rule

        [Fact]
        public void WhichTopeFitsAndByWhichPointItEntersIsAskedToTheRulesOfTheCabeceraType()
        {
            var files = Directory.EnumerateFiles(Path.Combine(Application(), "Systems", "PushBack"), "*.cs", SearchOption.AllDirectories)
                .Select(file => (Name: Path.GetFileName(file), Code: Code(file)))
                .ToList();

            // Whether a piece goes on the posts: the builder of the rear tope alone, through the rules.
            Assert.Equal(
                new[] { "PushBackRearTopeBuilder.cs" },
                files.Where(file => file.Code.Contains("TopeFits(", StringComparison.Ordinal)).Select(file => file.Name));

            // Where it goes by its point: the three views, through the rules.
            Assert.Equal(
                new[] { "PushBackRearTopeBuilder.cs", "PushBackSystemFrontalBuilder.cs", "PushBackSystemPlantaBuilder.cs" },
                files.Where(file => file.Code.Contains(".TopeInsertion(", StringComparison.Ordinal)).Select(file => file.Name)
                    .OrderBy(name => name, StringComparer.Ordinal));

            // Nobody names the point of the piece or of the CPS on its own.
            Assert.Empty(files.Where(file => file.Code.Contains("TROQUEL_ESTRUCTURAL", StringComparison.Ordinal)
                                             || file.Code.Contains("TopeTroquel", StringComparison.Ordinal)
                                             || file.Code.Contains("StructuralCabeceraIds", StringComparison.Ordinal))
                .Select(file => file.Name));
        }

        private static string Application()
        {
            var directory = new DirectoryInfo(AppContext.BaseDirectory);
            while (directory != null && !File.Exists(Path.Combine(directory.FullName, "RackCad.sln")))
            {
                directory = directory.Parent;
            }

            Assert.NotNull(directory);
            return Path.Combine(directory.FullName, "src", "RackCad.Application");
        }

        private static string Code(string file)
            => Regex.Replace(
                Regex.Replace(File.ReadAllText(file), @"/\*.*?\*/", string.Empty, RegexOptions.Singleline), @"//[^\r\n]*", string.Empty);
    }
}
