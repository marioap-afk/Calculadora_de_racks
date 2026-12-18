using System;
using System.Linq;
using RackCad.Application.Systems.Mezzanine;
using RackCad.Application.Systems.Shared.Access;
using RackCad.Application.VentanaRackCad;
using RackCad.Application.Workspace;
using RackCad.Domain.Systems.Mezzanine;
using Xunit;

namespace RackCad.Tests
{
    /// <summary>
    /// I-78 Lote 2: the page «Mezzanine» without its window: the rules of a floor, its layout (panels, structure, barandal and accesses), its
    /// list of pieces, its plan and the rules of its door. The example of the page (480" x 240" at 120", own structure, a stair at the front
    /// and a pallet gate at the right) is checked by hand.
    /// </summary>
    public class MezzanineTests
    {
        private static MezzanineFloor Example() => MezzanineExample.Create();

        private static MezzanineFloor With(params MezzanineAccess[] accesses) => Example() with { Accesses = accesses };

        // ------------------------------------------------------------------ reglas

        [Fact]
        public void Rules_TheExampleHasNothingToSay()
        {
            Assert.Empty(MezzanineRules.Check(Example()));
            Assert.True(MezzanineRules.IsValid(Example()));
        }

        [Fact]
        public void Rules_AnAccessThatDoesNotFitItsSideIsAnErrorOfItsRow()
        {
            var floor = With(new MezzanineAccess(MezzanineAccessType.Stair, MezzanineSide.Front, 24, 36),
                             new MezzanineAccess(MezzanineAccessType.PalletGate, MezzanineSide.Right, 200, 60));

            var issue = Assert.Single(MezzanineRules.Check(floor), i => i.IsError);
            Assert.Equal(2, issue.Row);
            Assert.Contains("no cabe en el lado Derecha", issue.Text);
            Assert.Null(MezzanineLayoutBuilder.Build(floor));
            Assert.Null(MezzanineDrawing.Of(floor));
        }

        [Fact]
        public void Rules_TwoAccessesThatOverlapOnTheSameSideAreAnError_OnDifferentSidesTheyAreNot()
        {
            var overlap = With(new MezzanineAccess(MezzanineAccessType.Stair, MezzanineSide.Front, 24, 36),
                               new MezzanineAccess(MezzanineAccessType.PalletGate, MezzanineSide.Front, 50, 60));
            var issue = Assert.Single(MezzanineRules.Check(overlap), i => i.IsError);
            Assert.Equal(2, issue.Row);
            Assert.Contains("se encima con Escalera 1", issue.Text);

            var touching = With(new MezzanineAccess(MezzanineAccessType.Stair, MezzanineSide.Front, 24, 36),
                                new MezzanineAccess(MezzanineAccessType.PalletGate, MezzanineSide.Front, 60, 60));
            Assert.True(MezzanineRules.IsValid(touching));

            var otherSide = With(new MezzanineAccess(MezzanineAccessType.Stair, MezzanineSide.Front, 24, 36),
                                 new MezzanineAccess(MezzanineAccessType.PalletGate, MezzanineSide.Back, 24, 60));
            Assert.True(MezzanineRules.IsValid(otherSide));
        }

        [Fact]
        public void Rules_AWidthOfZeroIsOneErrorNotTwo_AndANegativePositionIsAnError()
        {
            var zero = With(new MezzanineAccess(MezzanineAccessType.Stair, MezzanineSide.Front, 24, 0));
            Assert.Single(MezzanineRules.Check(zero), i => i.IsError);

            var negative = With(new MezzanineAccess(MezzanineAccessType.Stair, MezzanineSide.Front, -1, 36));
            Assert.Contains(MezzanineRules.Check(negative), i => i.IsError && i.Text.Contains("negativa"));
        }

        [Fact]
        public void Rules_WhatTheyOnlySay()
        {
            var floor = Example() with
            {
                Elevation = 70,
                GuardrailLeft = false,
                Accesses = new[]
                {
                    new MezzanineAccess(MezzanineAccessType.PalletGate, MezzanineSide.Right, 90, 40),
                    new MezzanineAccess(MezzanineAccessType.Opening, MezzanineSide.Back, 0, 48),
                },
            };

            var issues = MezzanineRules.Check(floor);
            Assert.DoesNotContain(issues, i => i.IsError);
            Assert.Contains(issues, i => i.Text.Contains("menos de 2.00 m libres"));
            Assert.Contains(issues, i => i.Row == 1 && i.Text.Contains("no pasa una tarima"));
            Assert.Contains(issues, i => i.Row == 2 && i.Text.Contains("queda abierto"));
            Assert.Contains(issues, i => i.Text.Contains("ni escala marina"));
            Assert.Contains(issues, i => i.Text.Contains("El lado Izquierda no lleva barandal"));
        }

        [Fact]
        public void Rules_TheStepsFollowTheNorm_PastOshaIsAnError_PastTheIbcIsOnlySaid()
        {
            var steep = Example() with { StairMaxRiser = 10 };
            Assert.Contains(MezzanineRules.Check(steep), i => i.IsError && i.Text.Contains("OSHA 1910.25"));

            var ibc = Example() with { StairMaxRiser = 8 };
            Assert.True(MezzanineRules.IsValid(ibc));
            Assert.Contains(MezzanineRules.Check(ibc), i => !i.IsError && i.Text.Contains("IBC"));

            // Without a stair the steps are not asked.
            var noStair = Example() with { StairMaxRiser = 0, Accesses = new[] { new MezzanineAccess(MezzanineAccessType.Ladder, MezzanineSide.Left, 0, 18) } };
            Assert.True(MezzanineRules.IsValid(noStair));
        }

        [Fact]
        public void Rules_OwnStructureNeedsItsSpans_OnRacksDoesNot()
        {
            var noSpan = Example() with { ColumnSpanX = 0 };
            Assert.Contains(MezzanineRules.Check(noSpan), i => i.IsError && i.Text.Contains("a lo largo"));

            var onRacks = Example() with { Support = MezzanineSupport.OnRacks, ColumnSpanX = 0, ColumnSpanY = 0, JoistSpacing = 0 };
            Assert.True(MezzanineRules.IsValid(onRacks));

            var long_ = Example() with { ColumnSpanX = 480 };
            Assert.Contains(MezzanineRules.Check(long_), i => !i.IsError && i.Text.Contains("no dimensiona"));
        }

        [Fact]
        public void Rules_AMeasureOrACountPastTheLimitIsAnError_SoATypoNeverHangsAutoCad()
        {
            Assert.Contains(MezzanineRules.Check(Example() with { Length = 4800000 }), i => i.IsError && i.Text.Contains("no acepta más de 20000\""));
            Assert.Contains(MezzanineRules.Check(Example() with { PostSpacing = 0.01 }), i => i.IsError && i.Text.Contains("postes de barandal"));
            Assert.Contains(MezzanineRules.Check(Example() with { PanelLength = 1, PanelWidth = 1 }), i => i.IsError && i.Text.Contains("paneles"));
            Assert.Contains(MezzanineRules.Check(Example() with { ColumnSpanX = 1, ColumnSpanY = 1 }), i => i.IsError && i.Text.Contains("columnas"));
            Assert.Contains(MezzanineRules.Check(Example() with { JoistSpacing = 0.05 }), i => i.IsError && i.Text.Contains("vigas secundarias"));
            Assert.Contains(MezzanineRules.Check(Example() with { StairMaxRiser = 0.01 }), i => i.IsError && i.Text.Contains("peraltes"));

            // The largest floor the page takes still lays out at once.
            var big = Example() with { Length = 20000, Width = 20000, PanelLength = 400, PanelWidth = 400, ColumnSpanX = 400, ColumnSpanY = 400, JoistSpacing = 400, PostSpacing = 72 };
            Assert.True(MezzanineRules.IsValid(big));
            Assert.Equal(51 * 51, MezzanineLayoutBuilder.Build(big).Structure.Columns);
        }

        [Fact]
        public void Rules_APositionThatIsNotANumberIsAnError()
        {
            var floor = With(new MezzanineAccess(MezzanineAccessType.Stair, MezzanineSide.Front, double.NaN, 36));
            Assert.Contains(MezzanineRules.Check(floor), i => i.IsError && i.Row == 1);
        }

        [Fact]
        public void Rules_AColumnInsideAnOpeningIsSaid_OnRacksThereIsNone()
        {
            var floor = With(new MezzanineAccess(MezzanineAccessType.Stair, MezzanineSide.Front, 24, 36),
                             new MezzanineAccess(MezzanineAccessType.PalletGate, MezzanineSide.Front, 210, 60));
            var issue = Assert.Single(MezzanineRules.Check(floor), i => i.Text.Contains("columna"));
            Assert.False(issue.IsError);
            Assert.Equal(2, issue.Row);
            Assert.Contains("la columna a 240\" desde la izquierda", issue.Text);

            Assert.DoesNotContain(MezzanineRules.Check(floor with { Support = MezzanineSupport.OnRacks }), i => i.Text.Contains("columna"));
        }

        [Fact]
        public void Rules_TwoGatesThatMeetInACornerAreAnError()
        {
            var corner = With(new MezzanineAccess(MezzanineAccessType.Stair, MezzanineSide.Back, 24, 36),
                              new MezzanineAccess(MezzanineAccessType.PalletGate, MezzanineSide.Front, 420, 60),
                              new MezzanineAccess(MezzanineAccessType.PalletGate, MezzanineSide.Right, 0, 60));
            var issue = Assert.Single(MezzanineRules.Check(corner), i => i.IsError);
            Assert.Equal(3, issue.Row);
            Assert.Contains("se encima con Puerta de tarima 2", issue.Text);

            var apart = corner with { Accesses = new[] { corner.Accesses[0], corner.Accesses[1], corner.Accesses[2] with { Offset = 60 } } };
            Assert.True(MezzanineRules.IsValid(apart));
        }

        [Fact]
        public void Rules_TheOpeningOfALadderInTheBarandalIsSaid()
        {
            var floor = With(new MezzanineAccess(MezzanineAccessType.Ladder, MezzanineSide.Left, 100, 18));
            Assert.Contains(MezzanineRules.Check(floor), i => !i.IsError && i.Row == 1 && i.Text.Contains("1910.29(b)(13)"));
            Assert.DoesNotContain(MezzanineRules.Check(floor with { GuardrailLeft = false }), i => i.Text.Contains("1910.29(b)(13)"));
        }

        // ------------------------------------------------------------------ acomodo

        [Fact]
        public void Layout_TheExample_PanelsAndStructure()
        {
            var layout = MezzanineLayoutBuilder.Build(Example());

            Assert.Equal(25, layout.Deck.Panels);
            Assert.Equal(0, layout.Deck.CutPanels);
            Assert.Equal(new[] { 0.0, 240.0, 480.0 }, layout.Structure.ColumnXs);
            Assert.Equal(new[] { 0.0, 240.0 }, layout.Structure.ColumnYs);
            Assert.Equal(6, layout.Structure.Columns);
            Assert.Equal(4, layout.Structure.MainBeams);
            Assert.Equal(240, layout.Structure.MainBeamLength);
            Assert.Equal(11, layout.Structure.Joists);
            Assert.Equal(48, layout.Structure.JoistSpacing);
        }

        [Fact]
        public void Layout_TheExample_TheBarandalLeavesTheAccessesOpenAndCountsEachCornerPostOnce()
        {
            var layout = MezzanineLayoutBuilder.Build(Example());

            var front = layout.Guardrails.Single(g => g.Side == MezzanineSide.Front);
            Assert.Equal(new[] { new GuardrailSegment(0, 22), new GuardrailSegment(58, 476) }, front.Run.Segments);
            Assert.Equal(new AccessPoint(2, 2), front.Line.At(0));
            Assert.Equal(new AccessPoint(24, 2), front.Line.At(22));

            var right = layout.Guardrails.Single(g => g.Side == MezzanineSide.Right);
            Assert.Equal(new[] { new GuardrailSegment(0, 88), new GuardrailSegment(148, 236) }, right.Run.Segments);
            Assert.Equal(new AccessPoint(478, 90), right.Line.At(88));

            Assert.Equal(1328, layout.GuardrailLength, 6);
            Assert.Equal(22, layout.GuardrailSpans);
            Assert.Equal(24, layout.Posts.Count);
            Assert.Contains(new AccessPoint(478, 238), layout.Posts);
        }

        [Fact]
        public void Layout_TheStairOfTheExample()
        {
            var stair = MezzanineLayoutBuilder.Build(Example()).Of(MezzanineAccessType.Stair).Single().Stair;

            Assert.Equal(18, stair.Risers);
            Assert.Equal(120.0 / 18, stair.Riser, 9);
            Assert.Equal(17, stair.Treads);
            Assert.Equal(187, stair.TotalRun, 9);
            Assert.Equal(0, stair.Landings);
        }

        [Fact]
        public void Layout_OnRacksHasNoStructure()
        {
            var layout = MezzanineLayoutBuilder.Build(Example() with { Support = MezzanineSupport.OnRacks });
            Assert.Null(layout.Structure);
        }

        // ------------------------------------------------------------------ lista de piezas

        [Fact]
        public void Takeoff_TheExampleCountsWhatTheLayoutHas()
        {
            var lines = MezzanineTakeoff.Of(MezzanineLayoutBuilder.Build(Example()));
            string Quantity(string group, string item) => lines.Single(l => l.Group == group && l.Item.StartsWith(item, StringComparison.Ordinal)).Quantity;

            Assert.Equal("74.32 m² (800 ft²)", Quantity(MezzanineTakeoff.FloorGroup, "Área"));
            Assert.Equal("25", Quantity(MezzanineTakeoff.FloorGroup, "Paneles"));
            Assert.Equal("6", Quantity(MezzanineTakeoff.StructureGroup, "Columnas"));
            Assert.Equal("24", Quantity(MezzanineTakeoff.StructureGroup, "Anclas"));
            Assert.Equal("4", Quantity(MezzanineTakeoff.StructureGroup, "Vigas principales"));
            Assert.Equal("11", Quantity(MezzanineTakeoff.StructureGroup, "Vigas secundarias"));
            Assert.Equal("24", Quantity(MezzanineTakeoff.GuardrailGroup, "Postes"));
            Assert.Equal("22", Quantity(MezzanineTakeoff.GuardrailGroup, "Tramos"));
            Assert.Equal("1328\" (33.73 m)", Quantity(MezzanineTakeoff.GuardrailGroup, "Largo"));
            Assert.Equal("18 de 6.67\"", Quantity(MezzanineTakeoff.StairGroup + " 1", "Peraltes"));
            Assert.Equal("17", Quantity(MezzanineTakeoff.StairGroup + " 1", "Huellas"));
            Assert.Equal("1", Quantity(MezzanineTakeoff.GateGroup, "Puertas"));
            Assert.Contains("derecha a 90\" desde el frente", lines.Single(l => l.Group == MezzanineTakeoff.GateGroup).Note);
        }

        [Fact]
        public void Takeoff_OnRacksSaysSoAndCountsNoColumns_ALadderCountsItsCage()
        {
            var floor = Example() with
            {
                Support = MezzanineSupport.OnRacks,
                Accesses = new[] { new MezzanineAccess(MezzanineAccessType.Ladder, MezzanineSide.Left, 100, 18) },
            };
            var lines = MezzanineTakeoff.Of(MezzanineLayoutBuilder.Build(floor));

            Assert.Equal("sobre racks", lines.Single(l => l.Group == MezzanineTakeoff.StructureGroup).Quantity);
            Assert.DoesNotContain(lines, l => l.Item == "Columnas");
            Assert.Equal("10", lines.Single(l => l.Group == MezzanineTakeoff.LadderGroup + " 1" && l.Item == "Peldaños").Quantity);
            Assert.Equal("3 aros", lines.Single(l => l.Group == MezzanineTakeoff.LadderGroup + " 1" && l.Item == "Jaula").Quantity);
        }

        // ------------------------------------------------------------------ planta

        [Fact]
        public void Plan_TheExample_PostsColumnsAndGateAreBlocks_OnlyTheUsedOnesAreDefined()
        {
            var plan = MezzanineDrawing.Of(Example()).Plan;

            Assert.Equal(24, plan.Blocks.Count(b => b.BlockName == AccessBlocks.GuardrailPost));
            Assert.Equal(6, plan.Blocks.Count(b => b.BlockName == MezzaninePlan.ColumnBlock));
            var gate = Assert.Single(plan.Blocks, b => b.BlockName == AccessBlocks.PalletGate);
            Assert.Equal(new AccessPoint(480, 90), gate.Insertion);
            Assert.Equal(90, gate.RotationDegrees);
            Assert.Equal(1, gate.ScaleX, 9);

            Assert.Equal(new[] { AccessBlocks.GuardrailPost, AccessBlocks.PalletGate, MezzaninePlan.ColumnBlock },
                plan.Definitions.Select(d => d.Name).ToArray());
            Assert.Contains(plan.Texts, t => t.Text == "MEZZANINE 1");
            Assert.Contains(plan.Texts, t => t.Text.StartsWith("NPT +120\"", StringComparison.Ordinal));
        }

        [Fact]
        public void Plan_TheGateGoesInsideTheEdgeOnEverySide_TheLadderOutside()
        {
            foreach (var side in MezzanineText.Sides)
            {
                var offset = 100.0;
                var floor = Example() with
                {
                    Accesses = new[]
                    {
                        new MezzanineAccess(MezzanineAccessType.PalletGate, side, offset, 60),
                        new MezzanineAccess(MezzanineAccessType.Ladder, side, 10, 18),
                    },
                };
                var plan = MezzanineDrawing.Of(floor).Plan;
                var gate = plan.Blocks.Single(b => b.BlockName == AccessBlocks.PalletGate);
                var ladder = plan.Blocks.Single(b => b.BlockName == AccessBlocks.Ladder);

                // Every point of the gate is on or inside the floor, and the gate covers its opening along the edge.
                var gatePoints = plan.DefinitionOf(AccessBlocks.PalletGate).ProvisionalCurves.SelectMany(c => c.Points).Select(gate.Place).ToList();
                Assert.All(gatePoints, p => Assert.True(p.X >= -1e-9 && p.X <= 480 + 1e-9 && p.Y >= -1e-9 && p.Y <= 240 + 1e-9, side + ": " + p));
                var along = side == MezzanineSide.Front || side == MezzanineSide.Back ? gatePoints.Select(p => p.X) : gatePoints.Select(p => p.Y);
                Assert.Equal(offset, along.Min(), 6);
                Assert.Equal(offset + 60, along.Max(), 6);

                // The rails of the ladder stand outside the edge.
                var ladderPoints = plan.DefinitionOf(AccessBlocks.Ladder).ProvisionalCurves.SelectMany(c => c.Points).Select(ladder.Place).ToList();
                Assert.Contains(ladderPoints, p => p.X < 0 || p.X > 480 || p.Y < 0 || p.Y > 240);
                Assert.All(ladderPoints, p => Assert.False(p.X > 1e-9 && p.X < 480 - 1e-9 && p.Y > 1e-9 && p.Y < 240 - 1e-9, side + ": " + p));
            }
        }

        [Fact]
        public void Plan_AStairIsDrawnOutsideTheEdge_ATallOneWithALanding()
        {
            var floor = Example() with { Elevation = 200 };
            var drawing = MezzanineDrawing.Of(floor);
            var stair = drawing.Layout.Of(MezzanineAccessType.Stair).Single().Stair;
            Assert.Equal(2, stair.Flights.Count);
            Assert.Equal(1, stair.Landings);

            var stairCurves = drawing.Plan.Curves.Where(c => c.Role == AccessSketchRole.Access).ToList();
            Assert.NotEmpty(stairCurves);
            Assert.All(stairCurves.SelectMany(c => c.Points), p => Assert.True(p.Y <= 1e-9 && p.X >= 24 - 1e-9 && p.X <= 60 + 1e-9, p.ToString()));
            Assert.Equal(-stair.TotalRun, stairCurves.SelectMany(c => c.Points).Min(p => p.Y), 6);
            Assert.Contains(drawing.Plan.Texts, t => t.Text == "SUBE");

            // The overall length is dimensioned beyond the stair.
            Assert.True(drawing.Plan.Bounds().MinY < -stair.TotalRun - MezzaninePlan.DimensionGap + 1);
        }

        [Fact]
        public void Plan_AStairGoesOutsideItsEdgeOnEverySide_AndItsNotesStayClearOfTheDimensions()
        {
            foreach (var side in MezzanineText.Sides)
            {
                var floor = With(new MezzanineAccess(MezzanineAccessType.Stair, side, 24, 36));
                var drawing = MezzanineDrawing.Of(floor);
                var stair = drawing.Layout.Accesses.Single().Stair;
                var points = drawing.Plan.Curves.Where(c => c.Role == AccessSketchRole.Access).SelectMany(c => c.Points).ToList();

                // Outward from its edge, as far as its run, and within its opening along the edge.
                double Out(AccessPoint p) => side switch
                {
                    MezzanineSide.Front => -p.Y,
                    MezzanineSide.Back => p.Y - 240,
                    MezzanineSide.Left => -p.X,
                    _ => p.X - 480,
                };
                double Along(AccessPoint p) => side == MezzanineSide.Front || side == MezzanineSide.Back ? p.X : p.Y;
                Assert.All(points, p => Assert.True(Out(p) >= -1e-9 && Along(p) >= 24 - 1e-9 && Along(p) <= 60 + 1e-9, side + ": " + p));
                Assert.Equal(stair.TotalRun, points.Max(Out), 6);

                // The notes of the stair lie beyond its foot and short of the overall dimensions.
                var dimensions = drawing.Plan.Curves.Where(c => c.Role == AccessSketchRole.Dimension).SelectMany(c => c.Points).ToList();
                var lengthLine = dimensions.Min(p => p.Y);
                var widthLine = dimensions.Min(p => p.X);
                foreach (var note in drawing.Plan.Texts.Where(t => t.Text == "SUBE" || t.Text.Contains(" P x ")))
                {
                    var width = note.Height * 0.8 * note.Text.Length;
                    var left = note.Align == AccessTextAlign.Left ? note.Position.X : note.Align == AccessTextAlign.Right ? note.Position.X - width : note.Position.X - width / 2;
                    Assert.True(note.Position.Y - note.Height / 2 > lengthLine, side + ": " + note.Text + " crosses the length");
                    Assert.True(left > widthLine, side + ": " + note.Text + " crosses the width");
                    Assert.True(Out(note.Position) > stair.TotalRun - 1e-9, side + ": " + note.Text + " is not beyond the foot of the stair");
                }
            }
        }

        [Fact]
        public void Plan_OnRacksHasNoColumns()
        {
            var plan = MezzanineDrawing.Of(Example() with { Support = MezzanineSupport.OnRacks }).Plan;
            Assert.DoesNotContain(plan.Blocks, b => b.BlockName == MezzaninePlan.ColumnBlock);
            Assert.DoesNotContain(plan.Definitions, d => d.Name == MezzaninePlan.ColumnBlock);
        }

        // ------------------------------------------------------------------ puerta

        [Fact]
        public void Door_RefusesNothingAMismatchAndErrors_TakesTheDrawingOfThePage()
        {
            var session = new SessionId(1);
            var drawing = MezzanineDrawing.Of(Example());

            Assert.Equal(MezzanineDoorRules.NothingToInsertText, MezzanineDoorRules.RefusalOf(null));
            Assert.Equal(MezzanineDoorRules.NothingToInsertText, MezzanineDoorRules.RefusalOf(new MezzanineInsertRequest(1, session, null)));
            Assert.Null(MezzanineDoorRules.RefusalOf(new MezzanineInsertRequest(1, session, drawing)));

            var other = MezzanineDrawing.Of(Example());
            var mixed = drawing with { Layout = other.Layout };
            Assert.Equal(MezzanineDoorRules.MismatchText, MezzanineDoorRules.RefusalOf(new MezzanineInsertRequest(2, session, mixed)));

            var bad = drawing with { Floor = drawing.Floor with { Length = 0 } };
            bad = bad with { Layout = bad.Layout with { Floor = bad.Floor } };
            Assert.Equal(MezzanineDoorRules.ErrorsText, MezzanineDoorRules.RefusalOf(new MezzanineInsertRequest(3, session, bad)));
        }

        [Fact]
        public void Door_TheAnswersSayWhatHappened()
        {
            var inserted = MezzanineDoorRules.Inserted(5, "MEZZANINE_1", "r", false, provisionalBlocks: 2);
            Assert.True(inserted.Inserted);
            Assert.False(inserted.Failed);
            Assert.Contains("2 bloques se dibujaron con geometría provisional", inserted.Message);
            Assert.Contains("Un «U» lo deshace", inserted.Message);
            Assert.DoesNotContain("provisional", MezzanineDoorRules.Inserted(5, "M", "r", false).Message);

            Assert.False(MezzanineDoorRules.Cancelled(5, "r", false).Inserted);
            Assert.True(MezzanineDoorRules.Failed(5, "x", "r", false).Failed);
            Assert.Contains("El dibujo no cambió", MezzanineDoorRules.Failed(5, "x", "r", false).Message);
            var late = MezzanineDoorRules.DrawnButFailed(5, "M", "regen.", "r", false);
            Assert.True(late.Inserted && late.Failed);

            var drawing = MezzanineDrawing.Of(Example());
            Assert.Equal("RackCad: mezzanine insertado como bloque 'M'. 480\" x 240\" a 120\".",
                MezzanineDoorRules.ReportOf(drawing, "M", true, null));
            // I-78 Lote 4: with the name the mezzanine was saved with.
            Assert.Equal("RackCad: mezzanine 'Mezzanine 2' insertado como bloque 'M'. 480\" x 240\" a 120\".",
                MezzanineDoorRules.ReportOf(drawing, "M", true, null, " Mezzanine 2 "));
            Assert.StartsWith("RackCad: insercion cancelada", MezzanineDoorRules.ReportOf(drawing, null, false, null));
            Assert.StartsWith("RackCad: no se pudo dibujar el mezzanine.", MezzanineDoorRules.ReportOf(drawing, null, false, "boom"));
        }

        [Fact]
        public void Door_TheCommandsAreTheOnesTheWindowKnows()
        {
            Assert.Equal("RACKMEZZANINE ", RackCadClassicCommands.TextOf(RackCadClassicAction.Mezzanine));
            Assert.Contains(MezzanineDoorRules.OpenCommand, RackCadHelpCommands.Runnable);
            Assert.DoesNotContain(MezzanineDoorRules.InsertCommand, RackCadHelpCommands.Runnable);
        }
    }
}
