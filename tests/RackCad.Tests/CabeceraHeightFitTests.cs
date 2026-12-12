using System;
using System.Linq;
using RackCad.Application.Catalogs;
using RackCad.Application.Persistence;
using RackCad.Application.RackFrames;
using RackCad.Application.Systems.Shared;
using RackCad.Domain.RackFrames;
using Xunit;

namespace RackCad.Tests
{
    /// <summary>
    /// I-76: the same cabecera at another height (a template whose height is the one of each post). A standard recipe ends being the standard
    /// cabecera of that height, and what the user changed from the floor up stays.
    /// </summary>
    public class CabeceraHeightFitTests
    {
        private const string PostId = TestCatalogIds.Profiles.Posts.Standard;

        private static readonly RackCatalog Catalog = JsonRackCatalogProvider.FromBaseDirectory().Load();

        private static RackFrameConfiguration Standard(double height)
            => new RackFrameConfigurationFactory(Catalog).Build(RackFrameTemplateCatalog.FindStandardOrDefault(), PostId, height, 36.0);

        private static RackFrameConfiguration Structural(double height)
        {
            var factory = new RackFrameConfigurationFactory(Catalog);
            Assert.True(factory.TryBuildStructural(Catalog.StructuralHeaderTemplates.First(), height, 36.0, out var frame, out var reason), reason);
            return frame;
        }

        private static string Json(RackFrameConfiguration cabecera) => new RackFrameProjectStore().Serialize(cabecera);

        [Theory]
        [InlineData(96.0)]
        [InlineData(144.0)]
        [InlineData(146.0)]
        [InlineData(184.0)]
        [InlineData(200.0)]
        [InlineData(240.0)]
        [InlineData(340.0)]
        public void AStandardRecipeFittedToAHeightIsTheStandardCabeceraOfThatHeight(double height)
        {
            foreach (var from in new[] { 96.0, 120.0, 180.0, 240.0, 300.0 })
                Assert.Equal(Json(Standard(height)), Json(CabeceraHeightFit.At(Standard(from), height, Catalog)));
        }

        [Theory]
        [InlineData(96.0)]
        [InlineData(150.0)]
        [InlineData(240.0)]
        [InlineData(331.0)]
        public void AStructuralStandardRecipeToo(double height)
        {
            foreach (var from in new[] { 120.0, 200.0, 288.0 })
                Assert.Equal(Json(Structural(height)), Json(CabeceraHeightFit.At(Structural(from), height, Catalog)));
        }

        [Fact]
        public void TheRecipeIsNeverTouched_AndTheSameHeightIsACopy()
        {
            var recipe = Standard(240.0);
            var before = Json(recipe);

            var same = CabeceraHeightFit.At(recipe, 240.0, Catalog);
            CabeceraHeightFit.At(recipe, 300.0, Catalog);

            Assert.Equal(before, Json(recipe));
            Assert.NotSame(recipe, same);
            Assert.Equal(before, Json(same));
        }

        [Fact]
        public void WhatTheUserChangedFromTheFloorUpStays()
        {
            var recipe = Standard(240.0);
            recipe.BracingPanels[0].Arrangement = BracingPattern.NoBracing;
            recipe.Horizontals[1].Quantity = 2;
            recipe.Horizontals[1].Notes = "doble";

            var taller = CabeceraHeightFit.At(recipe, 340.0, Catalog);
            var shorter = CabeceraHeightFit.At(recipe, 144.0, Catalog);

            foreach (var fitted in new[] { taller, shorter })
            {
                Assert.Equal(BracingPattern.NoBracing, fitted.BracingPanels[0].Arrangement);
                Assert.Equal(2, fitted.Horizontals[1].Quantity);
                Assert.Equal("doble", fitted.Horizontals[1].Notes);
                Assert.Equal(Standard(fitted.Height).Horizontals.Select(h => h.Elevation), fitted.Horizontals.Select(h => h.Elevation));
            }
        }

        [Fact]
        public void APanelThatIsAddedTakesTheValuesOfTheLastWholeOne_NotOfTheClosing()
        {
            var recipe = Standard(240.0);
            foreach (var panel in recipe.BracingPanels.Where(p => p.Arrangement != BracingPattern.NoBracing)) panel.Arrangement = BracingPattern.XBracing;

            var taller = CabeceraHeightFit.At(recipe, 340.0, Catalog);
            var standard = Standard(340.0);

            Assert.Equal(standard.BracingPanels.Count, taller.BracingPanels.Count);
            for (var i = 0; i < standard.BracingPanels.Count; i++)
            {
                var expected = standard.BracingPanels[i].Arrangement == BracingPattern.NoBracing ? BracingPattern.NoBracing : BracingPattern.XBracing;
                Assert.Equal(expected, taller.BracingPanels[i].Arrangement);
            }
        }

        [Fact]
        public void AReinforcementAsTallAsThePostFollowsIt_AShorterOneKeepsItsHeight()
        {
            var recipe = Standard(240.0);
            recipe.LeftPost.HasReinforcement = true;
            recipe.LeftPost.ReinforcementCatalogId = PostId;
            recipe.LeftPost.ReinforcementHeight = 240.0;
            recipe.RightPost.HasReinforcement = true;
            recipe.RightPost.ReinforcementCatalogId = PostId;
            recipe.RightPost.ReinforcementHeight = 96.0;

            var taller = CabeceraHeightFit.At(recipe, 300.0, Catalog);
            var shorter = CabeceraHeightFit.At(recipe, 90.0, Catalog);

            Assert.Equal((300.0, 96.0), (taller.LeftPost.ReinforcementHeight, taller.RightPost.ReinforcementHeight));
            Assert.Equal((90.0, 90.0), (shorter.LeftPost.ReinforcementHeight, shorter.RightPost.ReinforcementHeight));
        }

        [Fact]
        public void AStructuralRecipeThatDoesNotFitSaysWhy()
        {
            var error = Assert.ThrowsAny<RackOutputBlockedException>(() => CabeceraHeightFit.At(Structural(200.0), 6.0, Catalog));

            Assert.Contains("no cabe en el poste", error.Message);
        }

        [Theory]
        [InlineData(240.0)]
        [InlineData(252.0)]
        [InlineData(260.0)]
        [InlineData(340.0)]
        public void TheDoubledTopStaysAtTheTop_AndOnlyThere(double from)
        {
            var recipe = Standard(from);
            recipe.Horizontals[recipe.Horizontals.Count - 1].Quantity = 2;

            foreach (var height in new[] { 120.0, 144.0, 200.0, 240.0, 252.0, 260.0, 264.0, 300.0, 340.0 })
            {
                var fitted = CabeceraHeightFit.At(recipe, height, Catalog);

                Assert.Equal(Standard(height).Horizontals.Select(h => h.Elevation), fitted.Horizontals.Select(h => h.Elevation));
                Assert.Equal(2, fitted.Horizontals[fitted.Horizontals.Count - 1].Quantity);
                Assert.All(fitted.Horizontals.Take(fitted.Horizontals.Count - 1), h => Assert.Equal(1, h.Quantity));
            }
        }
    }
}
