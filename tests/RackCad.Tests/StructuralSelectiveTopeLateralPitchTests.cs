using System;
using System.Collections.Generic;
using System.Linq;
using RackCad.Application.Catalogs;
using RackCad.Application.Drawing;
using RackCad.Application.Systems.Selective;
using RackCad.Domain.RackFrames;
using RackCad.Domain.Systems.Selective;
using Xunit;

namespace RackCad.Tests
{
    /// <summary>
    /// H119 (I-72 ID74) — the 8 in rise of the poste tope in the LATERAL of a Selectivo of structural cabeceras lands on the
    /// 4 in grid of the CPS, not on the 2 in grid of the formed post.
    /// <para>
    /// The sabotage S6 of A-15 (evidence §66: «El lateral usa el paso de 2 in del formado») made no test fail: every larguero the
    /// resolver places on a structural rack is already on a troquel of the CPS, so 8 in over it is a troquel too and a pitch of 2
    /// or of 4 in gives the same height. Here one larguero sits 1 in over a troquel, so that 8 in over it falls between two
    /// troqueles: 1 in over one of them and 3 in under the next. The tope has to go on the nearest troquel of the CPS, 7 in over
    /// that larguero; with the pitch of the formed post it went 9 in over it, 2 in away from any troquel.
    /// </para>
    /// <para>
    /// The troquel of the CPS and the point of the poste tope are WRITTEN OUT below, from <c>assets/catalogs/connection-layout.csv</c>
    /// and from the message of the Owner (decisions §45): the expected height does not ask the product.
    /// </para>
    /// </summary>
    public class StructuralSelectiveTopeLateralPitchTests
    {
        private const string Round = "LARGUERO_ESCALON_TROQUEL_REDONDO";
        private const string PostTope = TestCatalogIds.Safety.Stops.Post;

        // The TROQUEL of the CPS in the LATERAL (connection-layout.csv): Y 0.875 on the CPS of 3 in and on the one of 4 in, and its
        // punch grid every 4 in from there.
        private const double CpsTroquelY = 0.875;
        private const double CpsPitch = 4.0;

        // The LATERAL Y of TROQUEL_ESTRUCTURAL of the poste tope, from the Owner (decisions §45).
        private const double TopePointY = 0.4346;

        // The rise of the tope over its larguero (SelectiveSafetyPlacement.TopeYOffset), written out.
        private const double Rise = 8.0;

        // How far over a troquel the larguero of this case sits: 8 in over it falls 1 in over a troquel, nearer to it than to the
        // next one (3 in), so the nearest troquel is one and only one.
        private const double OffGrid = 1.0;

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

        /// <summary>One fondo of two fronts of two largueros, structural, with the poste tope in every cell.</summary>
        private static SelectiveRackSystem Rack(RackCatalog catalog, double peralte)
        {
            var design = new SelectivePalletDesign
            {
                PostId = peralte > 3.0 ? StructuralHeaderFixtures.FourInchPost : StructuralHeaderFixtures.Post,
                PostPeralte = peralte, PalletTolerance = 4.0, VerticalClearance = 6.0, PalletDepth = 48.0, DepthCount = 1,
                HeaderConstruction = FrameConstruction.StructuralBolted
            };
            design.Bays.Add(Bay());
            design.Bays.Add(Bay());
            design.SafetySelections.Add(new SelectiveSafetySelection
            {
                ElementId = PostTope, Quantity = 1, Side = SafetySide.Both, TopeShared = true, TopeFondo = -1, TopeFrontal = true
            });

            var system = new SelectiveGeometryResolver().Resolve(design, catalog);
            Assert.Equal(FrameConstruction.StructuralBolted, system.HeaderConstruction);
            Assert.Null(SelectiveStructuralBeams.BlockReason(system, catalog));
            Assert.True(SelectiveTopePlan.Fits(system, catalog, PostTope));
            return system;
        }

        private static double StepsFromTroquel(double y) => (y - CpsTroquelY) / CpsPitch;

        private static bool OnTheGrid(double y) => Math.Abs(StepsFromTroquel(y) - Math.Round(StepsFromTroquel(y))) < 1e-6;

        /// <summary>The troquel of the CPS nearest to <paramref name="y"/>, from the written-out grid.</summary>
        private static double NearestCpsTroquel(double y) => CpsTroquelY + Math.Round(StepsFromTroquel(y)) * CpsPitch;

        [Theory]
        [InlineData(3.0)]
        [InlineData(4.0)]
        public void ARiseThatFallsBetweenTwoTroquelesOfTheCpsTakesTheNearestOneNotAHoleOfTheFormedPost(double peralte)
        {
            var catalog = Catalog;
            var system = Rack(catalog, peralte);

            // The resolver puts every larguero on a troquel of the CPS: this is why S6 went unseen.
            var levels = system.Bays.SelectMany(bay => bay.Levels).ToList();
            Assert.NotEmpty(levels);
            Assert.All(levels, level => Assert.True(OnTheGrid(level.Y), "larguero Y " + level.Y + " is not on a troquel of the CPS"));

            // The top larguero of every front, 1 in over its troquel. 8 in over it, the nearest troquel of the CPS is 7 in over it.
            var moved = new HashSet<double>();
            foreach (var bay in system.Bays)
            {
                var top = bay.Levels[bay.Levels.Count - 1];
                top.Y += OffGrid;
                moved.Add(Math.Round(top.Y, 4));
            }

            Assert.Single(moved);
            var y0 = moved.Single();
            var expected = NearestCpsTroquel(y0 + Rise);
            Assert.False(OnTheGrid(y0 + Rise)); // the rise alone crosses off the grid: the snap has to choose
            Assert.Equal(7.0, expected - y0, 6);
            Assert.True(Math.Abs(expected - (y0 + Rise)) < CpsPitch / 2.0); // nearer than half a pitch: one troquel only

            var seen = 0;
            foreach (var corte in new SelectiveLateralBuilder().Cortes(system, catalog))
            {
                var topes = corte.Largueros
                    .Where(item => item.Role == HeaderBlockRole.Tope && Math.Abs(item.ConnectionAnchor.Y - y0) <= Rise + CpsPitch)
                    .ToList();
                Assert.NotEmpty(topes); // the corte stops the moved larguero
                foreach (var tope in topes)
                {
                    seen++;
                    Assert.Equal(PostTope, tope.PieceId);

                    // The point of the tope is on that troquel, and the block hangs from it by the point of the Owner.
                    Assert.True(OnTheGrid(tope.ConnectionAnchor.Y), "tope Y " + tope.ConnectionAnchor.Y + " is not on a troquel of the CPS");
                    Assert.Equal(expected, tope.ConnectionAnchor.Y, 4);
                    Assert.Equal(expected - TopePointY, tope.Insertion.Y, 4);
                }
            }

            Assert.True(seen > 0);
        }
    }
}
