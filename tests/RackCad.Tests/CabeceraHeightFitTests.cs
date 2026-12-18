using System;
using System.Linq;
using RackCad.Application.Catalogs;
using RackCad.Application.Persistence;
using RackCad.Application.RackFrames;
using RackCad.Application.Systems.Shared;
using RackCad.Application.VentanaRackCad;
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

        // ------------------------------------------------------------------ a recipe with no whole panel

        /// <summary>A standard so low that it only has closings is the standard of every height too: with its diagonals, or its X.</summary>
        [Theory]
        [InlineData("STD-3P")]
        [InlineData("COMPACT-2P")]
        [InlineData("TALL-4P")]
        public void ALowStandardWithOnlyClosingsIsTheStandardCabeceraOfEveryHeight(string template)
        {
            RackFrameConfiguration Of(double height)
                => new RackFrameConfigurationFactory(Catalog).Build(HeaderTemplateLibrary.Shipped().Single(t => t.Id == template), PostId, height, 36.0);

            foreach (var from in new[] { 24.0, 36.0, 44.0, 48.0, 50.0 })
            {
                Assert.All(Of(from).BracingPanels, panel => Assert.Equal(BracingPattern.NoBracing, panel.Arrangement));
                for (var height = 20.0; height <= 340.0; height += 10.0) Assert.Equal(Json(Of(height)), Json(CabeceraHeightFit.At(Of(from), height, Catalog)));
            }
        }

        [Fact]
        public void ALowStructuralStandardToo()
        {
            foreach (var from in new[] { 36.0, 48.0, 54.0 })
            {
                Assert.All(Structural(from).BracingPanels, panel => Assert.Equal(BracingPattern.NoBracing, panel.Arrangement));
                for (var height = 30.0; height <= 340.0; height += 10.0) Assert.Equal(Json(Structural(height)), Json(CabeceraHeightFit.At(Structural(from), height, Catalog)));
            }
        }

        /// <summary>Only the celosía comes from the standard: the rest of what is added is like the first panel and the first travesaño of the recipe.</summary>
        [Fact]
        public void WhatALowRecipeHasByHandIsWhatItsPanelsAre()
        {
            var recipe = Standard(48.0);
            recipe.StandardBaselineId = "TEMPLATE-DEL-USUARIO"; // not one of RackCad: a diagonal, as almost every one
            recipe.Horizontals[0].MountingFace = FrameSide.Back;
            recipe.BracingPanels[0].MountingFace = FrameSide.Back;
            recipe.BracingPanels[0].DiagonalDirection = DiagonalDirection.UpLeft;

            var taller = CabeceraHeightFit.At(recipe, 240.0, Catalog);

            Assert.Equal("/////-", Celosia(taller));
            Assert.Equal(Elevations(Standard(240.0)), Elevations(taller));
            Assert.All(taller.Horizontals.Take(6), horizontal => Assert.Equal(FrameSide.Back, horizontal.MountingFace));
            Assert.All(taller.BracingPanels.Take(5), panel => Assert.Equal((FrameSide.Back, DiagonalDirection.UpLeft), (panel.MountingFace, panel.DiagonalDirection)));
        }

        /// <summary>A low recipe with a panel split by hand still has no whole one: the panel that was split stays, and the added ones have their celosía.</summary>
        [Fact]
        public void ALowRecipeWithASplitPanelGrowsWithItsCelosia()
        {
            var draft = new CabeceraDraftEditor(Standard(50.0), Catalog, HeaderTemplateLibrary.Shipped(), null);
            Assert.True(draft.SplitPanel(0).Applied);
            var recipe = draft.Snapshot();
            Assert.Equal(new[] { 4.0, 14.0, 24.0, 46.0 }, Elevations(recipe));
            Assert.Equal("---", Celosia(recipe));

            var taller = CabeceraHeightFit.At(recipe, 240.0, Catalog);

            Assert.Equal(new[] { 4.0, 14.0, 58.0, 102.0, 146.0, 190.0, 234.0, 236.0 }, Elevations(taller));
            Assert.Equal("-/////-", Celosia(taller));
        }

        /// <summary>The celosía the user gave the first panel, or took away from the only whole one, is the one of the panels that are added, as it always has.</summary>
        [Fact]
        public void TheCelosiaByHandOfALowRecipeStaysAsItWas()
        {
            var braced = Standard(48.0);
            braced.BracingPanels[0].Arrangement = BracingPattern.XBracing;
            Assert.Equal("XXXXX-", Celosia(CabeceraHeightFit.At(braced, 240.0, Catalog)));

            var bare = Standard(60.0);
            Assert.Equal("/-", Celosia(bare));
            bare.BracingPanels[0].Arrangement = BracingPattern.NoBracing;
            Assert.Equal("------", Celosia(CabeceraHeightFit.At(bare, 240.0, Catalog)));
        }

        // ------------------------------------------------------------------ the panels at a short clear

        /// <summary>A cabecera whose panels with celosía the user put at another clear, in its editor.</summary>
        private static RackFrameConfiguration WithClear(RackFrameConfiguration cabecera, double clear, Action<CabeceraDraftEditor> and = null)
        {
            var draft = new CabeceraDraftEditor(cabecera, Catalog, HeaderTemplateLibrary.Shipped(), null);
            var whole = cabecera.BracingPanels.Select((panel, i) => (panel, i)).Where(p => p.panel.Arrangement != BracingPattern.NoBracing).Select(p => p.i).ToArray();
            Assert.True(draft.SetPanelClear(whole, clear).Applied);
            and?.Invoke(draft);
            return draft.Snapshot();
        }

        private static double[] Elevations(RackFrameConfiguration cabecera) => cabecera.Horizontals.Select(h => h.Elevation).ToArray();

        private static double[] Clears(RackFrameConfiguration cabecera)
            => Enumerable.Range(1, cabecera.Horizontals.Count - 1).Select(i => Math.Round(cabecera.Horizontals[i].Elevation - cabecera.Horizontals[i - 1].Elevation, 4)).ToArray();

        private static string Celosia(RackFrameConfiguration cabecera)
            => string.Concat(cabecera.BracingPanels.Select(p => p.Arrangement == BracingPattern.NoBracing ? '-' : p.Arrangement == BracingPattern.XBracing ? 'X' : '/'));

        [Fact]
        public void WithTheirPanelsAtAShortClear_TheClosingsAreNotTakenForAWholePanel()
        {
            var formed = WithClear(Standard(136.0), 40.0);
            var structural = WithClear(Structural(144.0), 36.0);
            Assert.Equal((128.0, "//--"), (formed.Height, Celosia(formed)));
            Assert.Equal(new[] { 4.0, 44.0, 84.0, 104.0, 124.0 }, Elevations(formed));
            Assert.Equal(new[] { 8.0, 44.0, 80.0, 100.0, 122.0 }, Elevations(structural));

            var (tallFormed, tallStructural) = (CabeceraHeightFit.At(formed, 288.0, Catalog), CabeceraHeightFit.At(structural, 288.0, Catalog));

            Assert.Equal(new[] { 4.0, 44.0, 84.0, 124.0, 164.0, 204.0, 244.0, 284.0 }, Elevations(tallFormed));
            Assert.Equal("///////", Celosia(tallFormed));
            Assert.Equal(new[] { 8.0, 44.0, 80.0, 116.0, 152.0, 188.0, 224.0, 260.0, 282.0 }, Elevations(tallStructural));
            Assert.Equal("///////-", Celosia(tallStructural));
        }

        /// <summary>
        /// Two closings as tall as a panel, and one closing taller than it (the clears under 24 in): in every height, what has no celosía over the
        /// last panel of the template is less than a panel, and the panels that are added are like it.
        /// </summary>
        [Theory]
        [InlineData(false, 136.0, 40.0)]
        [InlineData(false, 136.0, 34.0)]
        [InlineData(false, 136.0, 20.0)]
        [InlineData(false, 120.0, 22.0)]
        [InlineData(false, 120.0, 16.0)]
        [InlineData(false, 240.0, 12.0)]
        [InlineData(true, 144.0, 36.0)]
        [InlineData(true, 144.0, 28.0)]
        [InlineData(true, 132.0, 20.0)]
        public void WhereAWholePanelFits_ItHasTheClearAndTheCelosiaOfTheOthers(bool structural, double start, double clear)
        {
            var recipe = WithClear(structural ? Structural(start) : Standard(start), clear, draft => draft.SetPanelArrangement(new[] { 1 }, BracingPattern.XBracing));
            var whole = recipe.BracingPanels.Count(p => p.Arrangement != BracingPattern.NoBracing);
            for (var height = recipe.Height + 1.0; height <= 396.0; height += 7.0)
            {
                var fitted = CabeceraHeightFit.At(recipe, height, Catalog);

                var like = Celosia(recipe)[whole - 1];
                var added = Celosia(fitted).Skip(whole).TakeWhile(panel => panel == like).Count();
                Assert.Equal(Elevations(recipe).Take(whole + 1), Elevations(fitted).Take(whole + 1));
                Assert.Equal(Celosia(recipe).Substring(0, whole), Celosia(fitted).Substring(0, whole));
                Assert.All(Clears(fitted).Skip(whole).Take(added), each => Assert.Equal(clear, each));
                Assert.All(Celosia(fitted).Skip(whole + added), panel => Assert.Equal('-', panel));
                Assert.True(Clears(fitted).Skip(whole + added).Sum() < clear, height + ": " + string.Join(" ", Elevations(fitted)) + " " + Celosia(fitted));
            }
        }

        /// <summary>Two equal closings are not the clear of a recipe whose panels have another one each: the panels that are added take the general one.</summary>
        [Fact]
        public void TwoEqualClosingsAreNotTheClearOfTheRecipe()
        {
            var recipe = WithClear(Standard(136.0), 40.0, draft => draft.SetPanelClear(new[] { 1 }, 36.0));
            Assert.Equal(new[] { 4.0, 44.0, 80.0, 100.0, 120.0 }, Elevations(recipe));

            var taller = CabeceraHeightFit.At(recipe, 240.0, Catalog);

            Assert.Equal(new[] { 4.0, 44.0, 80.0, 124.0, 168.0, 212.0, 236.0 }, Elevations(taller));
            Assert.Equal("/////-", Celosia(taller));
        }

        /// <summary>The templates already saved: where no whole panel fits over the last one, the top is the one they have always given.</summary>
        [Theory]
        [InlineData(96.0, new[] { 4.0, 44.0, 84.0, 92.0 }, "//-")]
        [InlineData(120.0, new[] { 4.0, 44.0, 84.0, 104.0, 116.0 }, "//--")]
        [InlineData(127.0, new[] { 4.0, 44.0, 84.0, 104.0, 123.0 }, "//--")]
        [InlineData(128.0, new[] { 4.0, 44.0, 84.0, 104.0, 124.0 }, "//--")]
        public void WhereNoWholePanelFits_TheTopStaysAsItWas(double height, double[] elevations, string celosia)
        {
            var fitted = CabeceraHeightFit.At(WithClear(Standard(136.0), 40.0), height, Catalog);

            Assert.Equal(elevations, Elevations(fitted));
            Assert.Equal(celosia, Celosia(fitted));
        }

        /// <summary>The user took the celosía of the last whole panel away: those that are added are like it, whatever their clear and their closings.</summary>
        [Theory]
        [InlineData(false, 184.0, 44.0, "///-", new[] { 180.0, 224.0, 268.0 })]
        [InlineData(false, 184.0, 36.0, "///-", new[] { 148.0, 184.0, 220.0, 256.0 })]
        [InlineData(false, 108.0, 28.0, "/--", new[] { 60.0, 88.0, 116.0, 144.0 })]
        [InlineData(false, 128.0, 40.0, "/---", new[] { 84.0, 124.0, 164.0, 204.0 })]
        [InlineData(true, 156.0, 24.0, "//--", new[] { 80.0, 104.0, 128.0, 152.0 })]
        public void AWholePanelWithoutCelosiaByHandIsNotAClosing(bool structural, double start, double clear, string celosia, double[] above)
        {
            var recipe = WithClear(structural ? Structural(start) : Standard(start), clear,
                draft => draft.SetPanelArrangement(new[] { celosia.IndexOf('-') }, BracingPattern.NoBracing));
            Assert.Equal(celosia, Celosia(recipe));

            var taller = CabeceraHeightFit.At(recipe, 340.0, Catalog);

            var whole = celosia.IndexOf('-') + 1;
            Assert.Equal(above, Elevations(taller).Skip(whole).Take(above.Length));
            Assert.Equal(celosia.Substring(0, whole - 1), Celosia(taller).TrimEnd('-'));
        }

        /// <summary>A closing the user gave celosía to says what the panels above are like, as it always has.</summary>
        [Fact]
        public void AClosingWithCelosiaByHandStaysAsItWas()
        {
            var braced = WithClear(Standard(136.0), 40.0, draft => draft.SetPanelArrangement(new[] { 2 }, BracingPattern.XBracing));
            var taller = CabeceraHeightFit.At(braced, 240.0, Catalog);
            Assert.Equal(new[] { 4.0, 44.0, 84.0, 104.0, 144.0, 184.0, 224.0, 236.0 }, Elevations(taller));
            Assert.Equal("//XXXX-", Celosia(taller));
        }
    }
}
