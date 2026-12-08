using System;
using System.Collections.Generic;
using System.Linq;
using RackCad.Application.Catalogs;
using RackCad.Application.Drawing;
using RackCad.Application.Systems.Selective;
using RackCad.Application.VentanaRackCad;
using RackCad.Domain.RackFrames;
using RackCad.Domain.Systems.Selective;
using Xunit;

namespace RackCad.Tests
{
    /// <summary>
    /// I-72 A-15 — the poste tope of the formed rack on a Selectivo of STRUCTURAL cabeceras (decisions §45).
    /// <para>
    /// The Owner: the poste tope also goes on a structural cabecera, the larguero tope does not. Its block keeps the origin it
    /// has for the formed post, and the Owner gave the point of the tope that goes into the TROQUEL of the CPS post, in its three
    /// views: <c>TROQUEL_ESTRUCTURAL</c>. That point lands on the TROQUEL of the CPS (the one the larguero hangs from), about 8 in
    /// over the larguero on the 4 in grid of the CPS, mirrored with the tope. The formed rack does not change.
    /// </para>
    /// <para>
    /// The point of the tope and the troquel of the CPS are WRITTEN OUT below, from the message of the Owner and from
    /// <c>assets/catalogs/connection-layout.csv</c>: these tests do not ask the product where they are.
    /// </para>
    /// </summary>
    public class StructuralSelectivePosteTopeTests
    {
        private const string FormedPost = TestCatalogIds.Profiles.Posts.Standard;
        private const string Round = "LARGUERO_ESCALON_TROQUEL_REDONDO";
        private const string BeamTope = TestCatalogIds.Safety.Stops.Beam;
        private const string PostTope = TestCatalogIds.Safety.Stops.Post;
        private const string TopeType = SelectiveSafetyDefaults.TopeType;
        private const string Point = "TROQUEL_ESTRUCTURAL";
        private const string Lateral = "LATERAL";
        private const string Planta = "PLANTA";
        private const string Frontal = "FRONTAL";

        // The point of the poste tope, from the message of the Owner (decisions §45).
        private static readonly (string View, double X, double Y)[] OwnerPoint =
        {
            (Lateral, 0.8750, 0.4346), (Planta, 0.8750, -0.6875), (Frontal, -0.7500, 0.4346)
        };

        private static (double X, double Y) TopePoint(string view)
        {
            var row = OwnerPoint.Single(candidate => candidate.View == view);
            return (row.X, row.Y);
        }

        // The TROQUEL of the CPS, from connection-layout.csv: LATERAL (0, 0.875) on both; PLANTA Y and FRONTAL X 0.75 on the CPS of
        // 3 in and 1.25 on the one of 4 in. Its punch grid goes every 4 in from that 0.875.
        private const double CpsTroquelY = 0.875;
        private const double CpsPitch = 4.0;

        private static double CpsHook(double peralte) => peralte > 3.0 ? 1.25 : 0.75;

        private static RackCatalog Catalog => JsonRackCatalogProvider.FromBaseDirectory().Load();

        private static SelectiveBayDesign Bay()
        {
            var bay = new SelectiveBayDesign { FloorBeam = true };
            for (var level = 0; level < 2; level++)
            {
                bay.Levels.Add(new SelectiveCell
                {
                    Pallet = new Tarima { Frente = 40.0, Alto = 45.0 }, PalletCount = 2, BeamId = Round, BeamPeralte = 4.0
                });
            }

            return bay;
        }

        /// <summary>Two fronts of two largueros in every fondo, with a tope chosen in every cell and «en la frontal» on.</summary>
        private static SelectiveRackSystem Rack(
            RackCatalog catalog, FrameConstruction construction, int fondos, bool shared, string topeId, double peralte = 3.0)
        {
            var design = new SelectivePalletDesign
            {
                PostId = construction != FrameConstruction.StructuralBolted ? FormedPost
                    : peralte > 3.0 ? StructuralHeaderFixtures.FourInchPost : StructuralHeaderFixtures.Post,
                PostPeralte = peralte, PalletTolerance = 4.0, VerticalClearance = 6.0, PalletDepth = 48.0, DepthCount = fondos,
                HeaderConstruction = construction
            };
            design.Bays.Add(Bay());
            design.Bays.Add(Bay());
            for (var fondo = 1; fondo < fondos; fondo++)
            {
                design.SeparatorLengths.Add(8.0);
                design.ExtraFondoBays.Add(new List<SelectiveBayDesign> { Bay(), Bay() });
            }

            design.SafetySelections.Add(new SelectiveSafetySelection
            {
                ElementId = topeId, Quantity = 1, Side = SafetySide.Both, TopeShared = shared, TopeFondo = -1, TopeFrontal = true
            });

            var system = new SelectiveGeometryResolver().Resolve(design, catalog);
            Assert.Equal(construction, system.HeaderConstruction);
            Assert.Null(SelectiveStructuralBeams.BlockReason(system, catalog));
            if (construction == FrameConstruction.StructuralBolted)
            {
                Assert.Equal(peralte > 3.0 ? StructuralHeaderFixtures.FourInchPost : StructuralHeaderFixtures.Post, system.StructuralPostId);
            }

            return system;
        }

        private static IEnumerable<HeaderBlockInstance> Topes(IEnumerable<HeaderBlockInstance> view) => view.Where(item => item.Role == HeaderBlockRole.Tope);

        private static IReadOnlyList<SelectiveCorte> Cortes(SelectiveRackSystem system, RackCatalog catalog) => new SelectiveLateralBuilder().Cortes(system, catalog);

        private static IReadOnlyList<IReadOnlyList<HeaderBlockInstance>> Frontals(SelectiveRackSystem system, RackCatalog catalog)
            => Enumerable.Range(0, SelectiveDepthLayout.Count(system))
                .Select(fondo => (IReadOnlyList<HeaderBlockInstance>)new SelectiveFrontalBuilder().Build(SelectiveDepthLayout.FondoSystemView(system, fondo), catalog).ToList())
                .ToList();

        private static (int Lateral, int Frontal, int Planta, int Bom) Count(SelectiveRackSystem system, RackCatalog catalog)
            => (Cortes(system, catalog).Sum(corte => Topes(corte.Largueros).Count()),
                Frontals(system, catalog).Sum(view => Topes(view).Count()),
                Topes(new SelectivePlantaBuilder().Build(system, catalog)).Count(),
                SelectiveBomBuilder.Build(system, catalog).Components
                    .Where(component => component.Category == SelectiveBomBuilder.Tope).Sum(component => component.Quantity));

        private static double R(double value) => Math.Round(value, 4);

        private static void OnTheGrid(double y)
        {
            var steps = (y - CpsTroquelY) / CpsPitch;
            Assert.True(Math.Abs(steps - Math.Round(steps)) < 1e-6, "Y " + y + " is not on the 4 in grid of the CPS from 0.875.");
        }

        // ---- A15-INV-01: the point of the catalog -----------------------------------------------------------------------

        [Fact]
        public void TheCatalogGivesThePosteTopeThePointOfTheOwnerInItsThreeViewsAndTheLargueroTopeNone()
        {
            var catalog = Catalog;
            Assert.Contains(catalog.ConnectionPoints, point => point.Id == Point);
            foreach (var (view, x, y) in OwnerPoint)
            {
                var row = catalog.ConnectionLayout.FindConnectionLayout(PostTope, Point, view);
                Assert.True(row != null, "connection-layout.csv has no row " + PostTope + "," + Point + "," + view);
                Assert.Equal(x, row.LocalX, 4);
                Assert.Equal(y, row.LocalY, 4);
                Assert.Equal(0.0, row.LocalXPorParam);
                Assert.Equal(0.0, row.LocalYPorParam);
                Assert.Null(catalog.ConnectionLayout.FindConnectionLayout(BeamTope, Point, view));
            }
        }

        // ---- which tope goes on a CPS ------------------------------------------------------------------------------------

        [Fact]
        public void OnAStructuralRackOnlyThePosteTopeFitsAndOnAFormedOneEveryVariant()
        {
            var catalog = Catalog;
            var structural = Rack(catalog, FrameConstruction.StructuralBolted, fondos: 1, shared: true, PostTope);
            var formed = Rack(catalog, FrameConstruction.Formed, fondos: 1, shared: true, PostTope);

            Assert.Equal(new[] { PostTope }, SelectiveTopePlan.Variants(structural, catalog).Select(variant => variant.Id));
            Assert.True(SelectiveTopePlan.Fits(structural, catalog, PostTope));
            Assert.False(SelectiveTopePlan.Fits(structural, catalog, BeamTope));
            Assert.True(SelectiveTopePlan.Available(structural, catalog));
            Assert.Equal(
                new[] { BeamTope, PostTope }.OrderBy(id => id, StringComparer.Ordinal),
                SelectiveTopePlan.Variants(formed, catalog).Select(variant => variant.Id).OrderBy(id => id, StringComparer.Ordinal));
            Assert.True(SelectiveTopePlan.Fits(formed, catalog, BeamTope));

            // The view of one fondo, which is what the frontal draws, answers as its rack.
            Assert.True(SelectiveTopePlan.Available(SelectiveDepthLayout.FondoSystemView(structural, 0), catalog));
        }

        // ---- A15-INV-02..04: where it goes, and what the BOM counts ------------------------------------------------------

        [Theory]
        [InlineData(1, true, 3.0)]
        [InlineData(1, true, 4.0)]
        [InlineData(2, false, 3.0)]
        [InlineData(2, false, 4.0)]
        [InlineData(3, false, 3.0)]
        public void TheLateralPutsThePointOfThePosteTopeOnTheTroquelOfTheCps(int fondos, bool shared, double peralte)
        {
            var catalog = Catalog;
            var system = Rack(catalog, FrameConstruction.StructuralBolted, fondos, shared, PostTope, peralte);
            var largueroYs = SelectiveTopePlan.Build(system, catalog).SelectMany(spot => spot.Cells).SelectMany(cell => cell.LargueroYs).Distinct().ToList();
            var (px, py) = TopePoint(Lateral);
            var seen = 0;

            foreach (var corte in Cortes(system, catalog))
            {
                // The posts of the corte: the ones of the cabecera of the first fondo (its front at 0, its back at its depth) and the
                // ones the corte adds for the other fondos.
                var posts = corte.Largueros.Where(item => item.Role == HeaderBlockRole.Post).Select(item => R(item.Insertion.X)).ToHashSet();
                posts.Add(0.0);
                posts.Add(R(SelectiveDepthLayout.CabeceraDepthOfFondo(system, 0)));
                foreach (var tope in Topes(corte.Largueros))
                {
                    seen++;
                    Assert.Equal(PostTope, tope.PieceId);

                    // The point of the tope, mirrored with it, is the anchor: the block is NOT inserted by its origin.
                    var anchor = tope.ConnectionAnchor;
                    Assert.Equal(R(anchor.X), R(tope.Insertion.X + (tope.MirroredX ? -px : px)));
                    Assert.Equal(R(anchor.Y), R(tope.Insertion.Y + py));
                    Assert.NotEqual(R(anchor.X), R(tope.Insertion.X));

                    // On the TROQUEL of a CPS of that corte (X 0 of the post in the lateral), on its grid, about 8 in over a larguero.
                    Assert.Contains(R(anchor.X), posts);
                    OnTheGrid(anchor.Y);
                    Assert.Contains(largueroYs, y0 => anchor.Y - y0 >= 6.0 - 1e-6 && anchor.Y - y0 <= 10.0 + 1e-6);
                }
            }

            Assert.True(seen > 0);
        }

        [Theory]
        [InlineData(1, true, 3.0)]
        [InlineData(1, true, 4.0)]
        [InlineData(2, false, 3.0)]
        [InlineData(2, false, 4.0)]
        public void ThePlantaAndTheFrontalPutThePointOfThePosteTopeOnTheTroquelOfTheCps(int fondos, bool shared, double peralte)
        {
            var catalog = Catalog;
            var system = Rack(catalog, FrameConstruction.StructuralBolted, fondos, shared, PostTope, peralte);
            var hook = CpsHook(peralte);

            // PLANTA: the CPS troquel is at X 0 of the post and «hook» along the frente.
            var planta = new SelectivePlantaBuilder().Build(system, catalog).ToList();
            var plantaPosts = planta.Where(item => item.Role == HeaderBlockRole.Post).Select(item => (R(item.Insertion.X), R(item.Insertion.Y))).ToHashSet();
            var (ppx, ppy) = TopePoint(Planta);
            var plantaTopes = Topes(planta).ToList();
            Assert.NotEmpty(plantaTopes);
            foreach (var tope in plantaTopes)
            {
                var anchor = tope.ConnectionAnchor;
                Assert.Equal(R(anchor.X), R(tope.Insertion.X + (tope.MirroredX ? -ppx : ppx)));
                Assert.Equal(R(anchor.Y), R(tope.Insertion.Y + ppy));
                Assert.Contains((R(anchor.X), R(anchor.Y - hook)), plantaPosts);
            }

            // FRONTAL: the CPS troquel is «hook» from the post and 0.875 up, every 4 in; the frontal does not mirror the tope.
            var (fpx, fpy) = TopePoint(Frontal);
            var frontalTopes = 0;
            foreach (var view in Frontals(system, catalog))
            {
                var posts = view.Where(item => item.Role == HeaderBlockRole.Post).Select(item => R(item.Insertion.X)).ToHashSet();
                foreach (var tope in Topes(view))
                {
                    frontalTopes++;
                    var anchor = tope.ConnectionAnchor;
                    Assert.False(tope.MirroredX);
                    Assert.Equal(R(anchor.X), R(tope.Insertion.X + fpx));
                    Assert.Equal(R(anchor.Y), R(tope.Insertion.Y + fpy));
                    Assert.Contains(R(anchor.X - hook), posts);
                    OnTheGrid(anchor.Y);
                }
            }

            Assert.True(frontalTopes > 0);
        }

        [Theory]
        [InlineData(1, true)]
        [InlineData(2, false)]
        [InlineData(3, false)]
        public void AStructuralRackWithThePosteTopeDrawsAndCountsTheTopesOfTheFormedOne(int fondos, bool shared)
        {
            var catalog = Catalog;
            var structural = Count(Rack(catalog, FrameConstruction.StructuralBolted, fondos, shared, PostTope), catalog);
            var formed = Count(Rack(catalog, FrameConstruction.Formed, fondos, shared, PostTope), catalog);

            Assert.True(structural.Lateral > 0 && structural.Frontal > 0 && structural.Planta > 0 && structural.Bom > 0);
            Assert.Equal(formed, structural);
        }

        // ---- A15-INV-05: a variant that does not fit ---------------------------------------------------------------------

        [Theory]
        [InlineData(1, true)]
        [InlineData(2, false)]
        public void WithTheLargueroTopeAStructuralRackPlacesNoneAndKeepsIt(int fondos, bool shared)
        {
            var catalog = Catalog;
            var system = Rack(catalog, FrameConstruction.StructuralBolted, fondos, shared, BeamTope);

            Assert.False(SelectiveTopePlan.Available(system, catalog));
            Assert.Equal((0, 0, 0, 0), Count(system, catalog));
            Assert.Equal(BeamTope, SelectiveSafetyFamilies.SelectedOfType(system.SafetySelections, catalog.SafetyElements, TopeType).ElementId);
            Assert.NotEqual((0, 0, 0, 0), Count(Rack(catalog, FrameConstruction.Formed, fondos, shared, BeamTope), catalog));
        }

        [Fact]
        public void TheWindowSaysTheLargueroTopeDoesNotGoOnAStructuralCabeceraAndWhichOneDoes()
        {
            Assert.Equal(
                "La variante «Larguero tope de 3» no va en una cabecera estructural: este rack no dibuja ni cuenta topes. Elige «Poste tope de 3 x 1 5/8».",
                SelectiveSafetyView.TopeNotFitText("Larguero tope de 3", new[] { "Poste tope de 3 x 1 5/8" }));
            Assert.Equal(
                "La variante «X» no va en una cabecera estructural: este rack no dibuja ni cuenta topes. El catálogo no tiene un tope para el poste estructural.",
                SelectiveSafetyView.TopeNotFitText("X", Array.Empty<string>()));
        }

        [Fact]
        public void TheDraftOfAStructuralSelectivoDrawsThePosteTopeAndSaysTheLargueroTopeDoesNotFit()
        {
            var catalog = Catalog;
            var editor = SelectiveDraftEditor.CreateNew(catalog);
            var safety = editor.CopySafety().ToList();
            RackCadSafetyEdit.SetVariant(safety, catalog, TopeType, BeamTope, RackCadSafetySystem.Selective, editor.FrontCount(0) + 1);
            editor.ReplaceSafety(safety);
            editor.HeaderConstruction = FrameConstruction.StructuralBolted;
            editor.PostId = StructuralHeaderFixtures.Post;
            Assert.True(editor.Recompose(), editor.LastError);

            Assert.False(SelectiveSafetyView.TopeAvailable(editor));
            Assert.Equal(
                "La variante «Larguero tope de 3» no va en una cabecera estructural: este rack no dibuja ni cuenta topes. Elige «Poste tope de 3 x 1 5/8».",
                SelectiveSafetyView.TopePendingNotice(editor));
            Assert.Equal(0, SelectiveSafetyView.Count(editor).Topes);

            // The poste tope: the same cells, drawn and counted, and nothing to say.
            safety = editor.CopySafety().ToList();
            RackCadSafetyEdit.SetVariant(safety, catalog, TopeType, PostTope, RackCadSafetySystem.Selective, editor.FrontCount(0) + 1);
            editor.ReplaceSafety(safety);
            Assert.True(editor.Recompose(), editor.LastError);

            Assert.True(SelectiveSafetyView.TopeAvailable(editor));
            Assert.Equal(string.Empty, SelectiveSafetyView.TopePendingNotice(editor));
            Assert.True(SelectiveSafetyView.Count(editor).Topes > 0);
        }

        // ---- A15-INV-06: the formed rack goes by the origin, as always ----------------------------------------------------

        [Theory]
        [InlineData(1, true, BeamTope)]
        [InlineData(1, true, PostTope)]
        [InlineData(2, false, PostTope)]
        public void TheFormedRackStillPutsTheOriginOfTheTopeOnTheTroquelTope(int fondos, bool shared, string topeId)
        {
            var catalog = Catalog;
            var system = Rack(catalog, FrameConstruction.Formed, fondos, shared, topeId);
            var all = Cortes(system, catalog).SelectMany(corte => Topes(corte.Largueros))
                .Concat(Topes(new SelectivePlantaBuilder().Build(system, catalog)))
                .Concat(Frontals(system, catalog).SelectMany(Topes))
                .ToList();

            Assert.NotEmpty(all);
            Assert.All(all, tope => Assert.Equal((R(tope.Insertion.X), R(tope.Insertion.Y)), (R(tope.ConnectionAnchor.X), R(tope.ConnectionAnchor.Y))));
        }
    }
}
