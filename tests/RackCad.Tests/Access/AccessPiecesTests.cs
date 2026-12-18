using System.Linq;
using RackCad.Application.Systems.Shared.Access;
using Xunit;

namespace RackCad.Tests
{
    /// <summary>
    /// I-78 Lote 2 (ADR-0072): the shared pieces of access and edge (barandal, escalera, escala marina, piso por paneles, puerta de tarima)
    /// that the mezzanine uses and the picking tower (I-79) reuses. Pure: measures, pieces and the rules of the norm.
    /// </summary>
    public class AccessPiecesTests
    {
        // ------------------------------------------------------------------ barandal

        [Fact]
        public void Guardrail_AStraightRunHasAPostAtEachEndAndNoSpanLongerThanTheSpacing()
        {
            var run = GuardrailLayout.Lay(240, null, 72);

            Assert.Single(run.Segments);
            Assert.Equal(new[] { 0.0, 60.0, 120.0, 180.0, 240.0 }, run.Posts);
            Assert.Equal(240, run.RailLength);
            Assert.Equal(4, run.Spans);
        }

        [Fact]
        public void Guardrail_AGapSplitsTheRunAndEachPieceEndsInAPost()
        {
            var run = GuardrailLayout.Lay(240, new[] { new GuardrailGap(100, 36) }, 72);

            Assert.Equal(new[] { new GuardrailSegment(0, 100), new GuardrailSegment(136, 240) }, run.Segments);
            Assert.Equal(new[] { 0.0, 50.0, 100.0, 136.0, 188.0, 240.0 }, run.Posts);
            Assert.Equal(204, run.RailLength);
            Assert.Equal(4, run.Spans);
        }

        [Fact]
        public void Guardrail_GapsThatOverlapCountAsOne_AndAGapPastTheEndIsClipped()
        {
            var run = GuardrailLayout.Lay(200, new[] { new GuardrailGap(150, 80), new GuardrailGap(0, 30), new GuardrailGap(20, 30) }, 72);

            Assert.Equal(new[] { new GuardrailSegment(50, 150) }, run.Segments);
            Assert.Equal(100, run.RailLength);

            var none = GuardrailLayout.Lay(100, new[] { new GuardrailGap(-10, 200) }, 72);
            Assert.Empty(none.Segments);
            Assert.Empty(none.Posts);
            Assert.Equal(0, none.Spans);
        }

        [Fact]
        public void Guardrail_TheSpacingMustBePositive_AndPast96InchesIsSaid()
        {
            Assert.True(Assert.Single(GuardrailLayout.Check(0)).IsError);
            Assert.False(Assert.Single(GuardrailLayout.Check(120)).IsError);
            Assert.Empty(GuardrailLayout.Check(72));
        }

        // ------------------------------------------------------------------ escalera

        [Fact]
        public void Stair_OneFlightUnder12Feet_EveryRiserTheSame()
        {
            var stair = StairDesign.Lay(StairSpec.Default(120));

            Assert.Equal(18, stair.Risers);
            Assert.Equal(120.0 / 18, stair.Riser, 6);
            var flight = Assert.Single(stair.Flights);
            Assert.Equal(17, flight.Treads);
            Assert.Equal(17 * 11, stair.TotalRun, 6);
            Assert.Equal(0, stair.Landings);
            Assert.Equal(2, stair.Stringers);
            Assert.InRange(stair.AngleDegrees, 31.0, 31.5);
        }

        [Fact]
        public void Stair_PastTwelveFeetGetsALandingAndTheFirstFlightTakesTheExtraRiser()
        {
            var stair = StairDesign.Lay(StairSpec.Default(160));

            Assert.Equal(23, stair.Risers);
            Assert.Equal(new[] { 12, 11 }, stair.Flights.Select(f => f.Risers));
            Assert.Equal(1, stair.Landings);
            Assert.Equal(36, stair.LandingDepth);
            Assert.Equal(21 * 11 + 36, stair.TotalRun, 6);
            Assert.Equal(4, stair.Stringers);
        }

        [Fact]
        public void Stair_NoFlightClimbsMoreThan12Feet_EvenWithTheExtraRiser()
        {
            // Review of I-78 L02: 287" at 7" is 41 risers; in two flights the first one climbed 147".
            foreach (var rise in new[] { 144.0, 145, 200, 285, 287, 288, 289, 430, 600 })
            {
                var stair = StairDesign.Lay(StairSpec.Default(rise));
                Assert.All(stair.Flights, f => Assert.True(f.Rise <= AccessStandards.StairMaxFlightRise + 1e-9, rise + ": " + f.Rise));
                Assert.Equal(stair.Risers, stair.Flights.Sum(f => f.Risers));
                Assert.True(stair.Flights.Max(f => f.Risers) - stair.Flights.Min(f => f.Risers) <= 1, rise.ToString());
            }

            Assert.Equal(new[] { 14, 14, 13 }, StairDesign.Lay(StairSpec.Default(287)).Flights.Select(f => f.Risers));
        }

        [Fact]
        public void Stair_ATreadUnder11InchesIsSaid_Under9AndAHalfStopsIt()
        {
            Assert.Empty(StairDesign.CheckSteps(7, 11));
            var ibc = Assert.Single(StairDesign.CheckSteps(7, 10));
            Assert.False(ibc.IsError);
            Assert.Contains("IBC", ibc.Text);
            Assert.True(Assert.Single(StairDesign.CheckSteps(7, 9)).IsError);
        }

        [Fact]
        public void Stair_TheLandingIsAsDeepAsTheStairIsWide_Between36And48()
        {
            Assert.Equal(44, StairDesign.Lay(StairSpec.Default(160, 44)).LandingDepth);
            Assert.Equal(48, StairDesign.Lay(StairSpec.Default(160, 60)).LandingDepth);
        }

        [Fact]
        public void Stair_WhatTheNormForbidsStopsIt_AndWhatTheIbcAsksIsSaid()
        {
            Assert.Null(StairDesign.Lay(new StairSpec(0, 36, 7, 11)));

            Assert.Contains(StairDesign.Check(new StairSpec(120, 36, 10, 11)), i => i.IsError && i.Text.Contains("OSHA"));
            Assert.Contains(StairDesign.Check(new StairSpec(120, 36, 7, 9)), i => i.IsError && i.Text.StartsWith("Huella"));
            Assert.Contains(StairDesign.Check(new StairSpec(120, 20, 7, 11)), i => i.IsError);
            Assert.Contains(StairDesign.Check(new StairSpec(120, 30, 7, 11)), i => !i.IsError && i.Text.Contains("IBC"));
            Assert.Contains(StairDesign.Check(new StairSpec(120, 36, 8, 11)), i => !i.IsError && i.Text.Contains("IBC"));
            Assert.Empty(StairDesign.Check(StairSpec.Default(120)));
        }

        // ------------------------------------------------------------------ escala marina

        [Fact]
        public void Ladder_RungsEveryFootAndACageFromTwoMetres()
        {
            var ladder = FixedLadderDesign.Lay(120);

            Assert.Equal(10, ladder.Rungs);
            Assert.Equal(12, ladder.RungSpacing, 6);
            Assert.Equal(162, ladder.RailLength, 6);
            Assert.True(ladder.HasCage);
            Assert.Equal(3, ladder.Hoops);

            var low = FixedLadderDesign.Lay(60);
            Assert.False(low.HasCage);
            Assert.Equal(0, low.Hoops);
            Assert.Equal(0, low.CageHeight);
        }

        [Fact]
        public void Ladder_NarrowerThanSixteenInchesStopsIt_AndPast24FeetTheFallArrestIsSaid()
        {
            Assert.Contains(FixedLadderDesign.Check(120, 14), i => i.IsError);
            Assert.Contains(FixedLadderDesign.Check(300, 18), i => !i.IsError && i.Text.Contains("anticaídas"));
            Assert.Empty(FixedLadderDesign.Check(120, 18));
        }

        // ------------------------------------------------------------------ piso por paneles

        [Fact]
        public void Deck_PanelsFromACorner_TheLastColumnAndRowCut()
        {
            var deck = DeckPanelDesign.Lay(240, 120, 96, 48);

            Assert.Equal(new[] { 96.0, 192.0 }, deck.JointsX);
            Assert.Equal(new[] { 48.0, 96.0 }, deck.JointsY);
            Assert.Equal(9, deck.Panels);
            Assert.Equal(4, deck.WholePanels);
            Assert.Equal(5, deck.CutPanels);
            Assert.Equal(240 * 120, deck.Area);
        }

        [Fact]
        public void Deck_AFloorThatFitsThePanelsHasNoCut()
        {
            var deck = DeckPanelDesign.Lay(192, 96, 96, 48);

            Assert.Equal(4, deck.Panels);
            Assert.Equal(0, deck.CutPanels);
            Assert.Null(DeckPanelDesign.Lay(192, 96, 0, 48));
            Assert.Equal(2, DeckPanelDesign.Check(0, -1).Count());
        }

        // ------------------------------------------------------------------ números, bloques y el esquema

        [Theory]
        [InlineData("36 5/16", 36.3125)]
        [InlineData("196,5", 196.5)]
        [InlineData("42\"", 42)]
        [InlineData("96 in", 96)]
        [InlineData("-5/16", -0.3125)]
        public void Numbers_ReadInchesAsTheOtherPagesDo(string text, double expected)
        {
            Assert.True(AccessNumbers.TryParseLength(text, out var value));
            Assert.Equal(expected, value, 6);
        }

        [Fact]
        public void Numbers_SayMetresAndSquareMetres()
        {
            Assert.Equal("1.00 m", AccessNumbers.Metres(39.37007874));
            Assert.Equal("1.00 m²", AccessNumbers.SquareMetres(1550.0031));
            Assert.Equal("100 ft²", AccessNumbers.SquareFeet(14400));
            Assert.False(AccessNumbers.TryParseLength("", out _));
            Assert.False(AccessNumbers.TryParseLength("abc", out _));
        }

        [Fact]
        public void Blocks_HaveTheNamesOfTheCatalogueInPlanAndAProvisionalGeometry()
        {
            Assert.Equal(AccessBlocks.All.Count, AccessBlocks.All.Select(b => b.Name).Distinct().Count());
            Assert.All(AccessBlocks.All, b =>
            {
                Assert.EndsWith("_PLANTA", b.Name);
                Assert.NotEmpty(b.ProvisionalCurves);
                Assert.False(string.IsNullOrWhiteSpace(b.Description));
            });
            Assert.Same(AccessBlocks.Of(AccessBlocks.PalletGate), AccessBlocks.Of("puerta_tarima_planta"));
        }

        [Fact]
        public void Sketch_APlacementTurnsAndScalesItsBlock_AndTheBoundsHoldIt()
        {
            var placement = new AccessBlockPlacement(AccessBlocks.PalletGate, new AccessPoint(100, 0), 90, 2, 1);
            var at = placement.Place(new AccessPoint(10, 0));
            Assert.Equal(100, at.X, 6);
            Assert.Equal(20, at.Y, 6);

            var sketch = new AccessSketch("t", new[] { AccessCurve.Box(AccessSketchRole.Outline, 0, 0, 50, 50) }, new AccessText[0],
                new[] { new AccessBlockPlacement(AccessBlocks.GuardrailPost, new AccessPoint(200, 300)) }, AccessBlocks.All);
            var bounds = sketch.Bounds();
            Assert.Equal((0.0, 0.0, 201.0, 301.0), bounds);
            Assert.Equal(2, sketch.AllCurves().Count());
        }
    }
}
