using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json;
using RackCad.Application.Bom;
using RackCad.Application.Drawing;
using RackCad.Application.Systems.Mezzanine;
using RackCad.Application.Systems.Selective;
using RackCad.Domain.Systems.Mezzanine;
using RackCad.Domain.Systems.Selective;
using Xunit;

namespace RackCad.Tests
{
    /// <summary>
    /// I-78 (Lote 5, ADR-0077): a mezzanine put together from the engine of the Selectivo: where its lines and its posts stand, the views and the BOM,
    /// with the catalog of the repository. The posts of every line stay in step whatever larguero each front has, and the BOM counts what the views draw.
    /// </summary>
    public class MezzanineViewsTests
    {
        private static MezzanineRack Example() => MezzanineTestKit.Example();

        private static MezzanineAssembly Assembly(MezzanineRack rack) => new MezzanineAssembly(rack, MezzanineTestKit.Catalog);

        private static MezzanineViewKey Key(MezzanineViewKind kind, int number) => new MezzanineViewKey(kind, number);

        private static IReadOnlyList<HeaderBlockInstance> Pieces(MezzanineRack rack, MezzanineViewKey key) => MezzanineViews.Build(Assembly(rack), key).Plan.Flatten().Instances;

        private static int Count(IEnumerable<HeaderBlockInstance> pieces, HeaderBlockRole role) => pieces.Count(piece => piece.Role == role);

        // ------------------------------------------------------------------ the assembly

        [Theory]
        [InlineData(MezzanineBeam.Step)]
        [InlineData(MezzanineBeam.Inverted)]
        [InlineData(MezzanineBeam.WithAngle)]
        [InlineData(MezzanineBeam.Tube)]
        [InlineData(MezzanineBeam.None)]
        public void ThePostsOfALineStayInStepWhateverItsLargueros(MezzanineBeam beam)
        {
            var rack = MezzanineEditing.WithCellLength(Example(), new[] { 2 }, 60);
            foreach (var floor in Enumerable.Range(0, 3))
                foreach (var face in new[] { MezzanineFace.Up, MezzanineFace.Down })
                    rack = MezzanineEditing.WithBeam(rack, new[] { (1, 1), (1, 2) }, floor, face, beam);
            rack = MezzanineEditing.WithFronts(rack, new[] { (1, 1), (1, 2) }, "co"); // a front with nothing but those largueros

            var assembly = Assembly(rack);
            var system = assembly.SystemOf(1, 0, rack.CellCount - 1, MezzanineParts.All);
            var posts = SelectivePostGeometry.Compute(system, MezzanineTestKit.Catalog).PostXs;
            Assert.Equal(assembly.PostXs.Count, posts.Count);
            for (var post = 0; post < posts.Count; post++) Assert.Equal(assembly.PostXs[post], posts[post], 6);
        }

        [Fact]
        public void TheLinesStandOneAfterTheOther()
        {
            var assembly = Assembly(Example());
            Assert.Equal(new[] { 0, 44.4, 115.48 }, assembly.LineYs.Take(3).Select(y => Math.Round(y, 6)).ToArray()); // the post with its reinforcement (6) and the aisle (38.4), then a rack (32.68)
            Assert.Equal(6 + 5 * (38.4 + 32.68), assembly.Width, 6);
            Assert.Equal(12 * 96 + 3, assembly.Length, 6);
            Assert.Equal(340, assembly.CabeceraAt(1, 0).Height);
            Assert.Throws<ArgumentException>(() => Assembly(Example() with { Aisles = Array.Empty<MezzanineAisle>() }));
        }

        [Fact]
        public void TwoFacesWithDifferentLarguerosAreTwoLevels()
        {
            // The passage of the last line: an angle before it, where there is floor, and a step after it.
            var system = Assembly(Example()).SystemOf(5, 4, 4, MezzanineParts.FloorAt(0));
            Assert.Equal(new[] { SelectiveBeamSides.Front, SelectiveBeamSides.Back }, system.Bays[0].Levels.Select(level => level.BeamSides).ToArray());
            Assert.Equal(new[] { MezzanineCatalog.AngleBeamId, MezzanineCatalog.StepBeamId }, system.Bays[0].Levels.Select(level => level.BeamId).ToArray());
        }

        [Fact]
        public void ACabeceraTakesTheOtherFrameWhereTheLineSays()
        {
            var rack = MezzanineTestKit.Line(Example(), 1, line => line with { OtherPosts = new[] { 1 } });
            var assembly = Assembly(rack);
            Assert.Equal(("Cabecera reforzada", "Cabecera 340"), (assembly.CabeceraAt(1, 0).Name, assembly.CabeceraAt(1, 1).Name));
            Assert.Equal(216, assembly.CabeceraAt(1, 0).LeftPost.ReinforcementHeight);
            Assert.False(assembly.CabeceraAt(1, 1).LeftPost.HasReinforcement);
            Assert.Same(assembly.CabeceraAt(1, 1), assembly.CabeceraAt(2, 5));
        }

        [Fact]
        public void AnEditedCabeceraKeepsWhatItSaysAtTheMeasuresOfItsPlace()
        {
            var recipe = MezzanineFrames.Build(Example().Frames[1], 300, 40, 3, MezzanineTestKit.Catalog);
            var rack = MezzanineEditing.WithFrame(Example(), "c1", frame => frame with { Recipe = recipe });
            var cabecera = Assembly(rack).CabeceraAt(1, 0);
            Assert.Equal((340.0, 32.68), (cabecera.Height, cabecera.Depth));
            Assert.True(cabecera.LeftPost.HasReinforcement);
            Assert.Equal((300.0, 40.0), (recipe.Height, recipe.Depth)); // its recipe is not touched
        }

        // ------------------------------------------------------------------ the views

        [Fact]
        public void EveryViewOfTheExampleIsBuilt()
        {
            var rack = Example();
            var keys = new List<MezzanineViewKey>(MezzanineViews.DefaultKeys(rack));
            Assert.Equal(new[] { Key(MezzanineViewKind.Plan, 0), Key(MezzanineViewKind.Plan, 1), Key(MezzanineViewKind.Plan, 2), Key(MezzanineViewKind.Plan, 3), Key(MezzanineViewKind.Section, 1) }, keys.ToArray());
            foreach (var line in rack.Lines) keys.AddRange(MezzanineViews.KindsOf(line.Kind).Select(kind => Key(kind, line.Id)));
            Assert.Equal(5 + 1 + 5 * 4, keys.Count);

            var assembly = Assembly(rack);
            var views = keys.Select(key => MezzanineViews.Build(assembly, key)).ToList();
            Assert.All(views, view => Assert.True(view.Plan.Flatten().Instances.Count > 0 && view.MaxX > view.MinX && view.MaxY > view.MinY));
            Assert.Equal(views.Count, views.Select(view => view.BlockSuffix).Distinct().Count());
            Assert.Equal(views.Count, views.Select(view => view.Caption).Distinct().Count());
            foreach (var view in views)
                foreach (var piece in view.Plan.Flatten().Instances)
                {
                    Assert.InRange(piece.Insertion.X, view.MinX, view.MaxX);
                    Assert.InRange(piece.Insertion.Y, view.MinY, view.MaxY);
                }

        }

        // With a stair drawn where the aisle starts, not where the mezzanine does.
        [Fact]
        public void AStairOfAnAisleIsAtItsEnds()
        {
            foreach (var (side, aisle) in new[] { (MezzanineSide.Left, 2), (MezzanineSide.Left, 5), (MezzanineSide.Right, 5) })
            {
                var rack = MezzanineEditing.WithSpan(Example(), 5, 2, 8);
                rack = rack with { Accesses = new[] { rack.Accesses[0] with { Side = side, At = aisle } } };
                var assembly = Assembly(rack);
                var box = MezzanineViews.Build(assembly, Key(MezzanineViewKind.Plan, 1)).Shapes.First(shape => shape.Kind == MezzanineShapeKind.Access);
                if (side == MezzanineSide.Left) Assert.Equal(assembly.PostXs[aisle == 5 ? 2 : 0] - 30, Math.Max(box.X1, box.X2), 6);
                else Assert.Equal(assembly.PostXs[10] + rack.PostPeralte / 2 + 12, Math.Min(box.X1, box.X2), 6);
            }
        }

        // What is at the end of an aisle goes in the plan of its floor, at the post where the aisle ends, across it and with its name.
        [Fact]
        public void WhatThereIsAtTheEndOfAnAisleIsInThePlanOfItsFloor()
        {
            var rack = MezzanineTestKit.Ends(MezzanineTestKit.Ends(Example(), 1, MezzanineEnd.Wall, MezzanineEnd.Door), 4, MezzanineEnd.Elevator, MezzanineEnd.Other);
            rack = MezzanineEditing.WithAisleEnds(rack, new[] { 3 }, MezzanineSide.Right, new[] { 1 }, MezzanineEnd.Mezzanine);
            var assembly = Assembly(rack);
            (List<MezzanineShape> Shapes, string Names, MezzanineView View) Of(int floor)
            {
                var view = MezzanineViews.Build(assembly, Key(MezzanineViewKind.Plan, floor));
                var names = view.Plan.Flatten().Instances.Select(piece => piece.Text).Where(text => MezzanineCatalog.Ends.Any(end => MezzanineCatalog.LabelOf(end) == text));
                return (view.Shapes.Where(shape => shape.Kind == MezzanineShapeKind.AisleEnd).ToList(), string.Join(", ", names.OrderBy(name => name, StringComparer.Ordinal)), view);
            }

            Assert.Equal((string.Empty, "Elevador, Pared, Puerta", "Elevador, Otro mezzanine, Pared, Puerta", "Elevador, Pared, Puerta"), (Of(0).Names, Of(1).Names, Of(2).Names, Of(3).Names));
            Assert.Equal(new[] { 0, 3, 4, 3 }, Enumerable.Range(0, 4).Select(floor => Of(floor).Shapes.Count).ToArray());

            var (shapes, _, plan) = Of(2);
            var half = rack.PostPeralte / 2;
            void Is(MezzanineShape shape, double face, int outward, int aisle, double depth, double inset = 0)
            {
                Assert.Equal((Math.Round(face, 4), Math.Round(face + outward * depth, 4)), (Math.Round(shape.X1, 4), Math.Round(shape.X2, 4)));
                Assert.Equal((Math.Round(inset - assembly.LineYs[aisle], 4), Math.Round(rack.Aisles[aisle].Width - 2 * inset, 4)), (Math.Round(shape.Y1, 4), Math.Round(shape.Y2 - shape.Y1, 4)));
            }

            Is(shapes[0], assembly.PostXs[0] - half, -1, 1, 6); // the wall
            Is(shapes[1], assembly.PostXs[12] + half, 1, 1, 3); // the door
            Is(shapes[2], assembly.PostXs[12] + half, 1, 3, 96, 3); // the other mezzanine, with its name inside
            Is(shapes[3], assembly.PostXs[1] - half, -1, 4, 60, 3); // the elevator: D starts at cell 2
            Assert.All(shapes, shape => Assert.True(Math.Min(shape.X1, shape.X2) > plan.MinX && Math.Max(shape.X1, shape.X2) < plan.MaxX));

            // A stair that arrives there is what is drawn, only at its floors.
            var stair = MezzanineTestKit.Ends(Example(), 2, MezzanineEnd.Wall, MezzanineEnd.Railing);
            Assert.Equal((0, 1), (Ends(stair, 1), Ends(stair, 2)));
            static int Ends(MezzanineRack one, int floor) => MezzanineViews.Build(Assembly(one), Key(MezzanineViewKind.Plan, floor)).Shapes.Count(shape => shape.Kind == MezzanineShapeKind.AisleEnd);

            // With posts only, what there is there is the same.
            Assert.Equal(3, Ends(MezzanineTestKit.PostsOnly(rack), 1));
        }

        [Theory]
        [InlineData(false)]
        [InlineData(true)]
        public void TheViewsAreLaidOutAsASheet(bool tall)
        {
            var rack = MezzanineEditing.WithSpan(Example(), 5, 0, 0); // a line with no views leaves no room
            if (tall) rack = rack with { Frames = rack.Frames.Select(frame => frame.Id == "c1" ? frame with { AutoHeight = false, Height = 600 } : frame).ToArray() }; // higher than the floors ask
            var assembly = Assembly(rack);
            var keys = MezzanineViews.DefaultKeys(rack).Concat(new[] { 3, 5 }.Select(cut => Key(MezzanineViewKind.Section, cut)))
                .Concat(rack.Lines.SelectMany(line => MezzanineViews.KindsOf(line.Kind).Select(kind => Key(kind, line.Id)))).Where(key => MezzanineViews.Has(rack, key)).ToList();
            var placed = MezzanineViews.Arrange(keys.Select(key => MezzanineViews.Build(assembly, key)));
            Assert.Equal(keys, placed.Select(one => one.View.Key).ToList());
            Assert.Equal((0, 0), (placed[0].OffsetX, placed[0].OffsetY));

            double Left(MezzaninePlacedView one) => one.OffsetX + one.View.MinX;
            double Right(MezzaninePlacedView one) => one.OffsetX + one.View.MaxX;
            double Bottom(MezzaninePlacedView one) => one.OffsetY + one.View.MinY;
            double Top(MezzaninePlacedView one) => one.OffsetY + one.View.MaxY;
            foreach (var one in placed)
                foreach (var other in placed.Where(other => !ReferenceEquals(other, one)))
                    Assert.True(Right(one) + MezzanineViews.Gap <= Left(other) + 1e-6 || Right(other) + MezzanineViews.Gap <= Left(one) + 1e-6
                        || Top(one) + MezzanineViews.Gap <= Bottom(other) + 1e-6 || Top(other) + MezzanineViews.Gap <= Bottom(one) + 1e-6, one.View.Caption + " / " + other.View.Caption);

            // What is drawn is inside the box of its view.
            foreach (var one in placed.Where(one => one.View.Key.Kind != MezzanineViewKind.Plan && one.View.Key.Kind != MezzanineViewKind.LinePlan))
                Assert.All(one.View.Plan.Flatten().Instances.Where(piece => piece.Role == HeaderBlockRole.Post),
                    piece => Assert.InRange(piece.Insertion.Y + piece.DynamicParameters[SelectiveRackDefaults.LengthParam], 0, one.View.MaxY));

            var plans = placed.Where(one => one.View.Key.Kind == MezzanineViewKind.Plan).ToList();
            var cuts = placed.Where(one => one.View.Key.Kind == MezzanineViewKind.Section).ToList();
            var lines = placed.Where(one => one.View.Key.IsOfLine).ToList();
            Assert.All(plans, one => Assert.Equal(0, one.OffsetY)); // one row, with one ground
            Assert.Single(cuts.Select(one => Math.Round(one.OffsetX, 6)).Distinct()); // one column
            Assert.True(cuts.Concat(lines).Max(Top) < plans.Min(Bottom) && cuts.Max(Right) < lines.Min(Left));
            foreach (var kind in lines.GroupBy(one => one.View.Key.Kind)) Assert.Single(kind.Select(one => Math.Round(one.OffsetX, 6)).Distinct());
            foreach (var line in lines.GroupBy(one => one.View.Key.Number)) Assert.Single(line.Select(one => Math.Round(one.OffsetY, 6)).Distinct());

            // One alone, whatever it is, is at the point; and nothing is nothing.
            foreach (var one in placed) Assert.Equal((0, 0), (MezzanineViews.Arrange(new[] { one.View })[0].OffsetX, MezzanineViews.Arrange(new[] { one.View })[0].OffsetY));
            Assert.Empty(MezzanineViews.Arrange(Array.Empty<MezzanineView>()));
            Assert.Empty(MezzanineViews.Arrange(null));
        }

        // Two cuts said to be equal are equal, piece by piece, whatever is changed in the mezzanine; and in these, two said to be different are different.
        [Fact]
        public void TheEqualCutsAreFound()
        {
            Assert.Equal(new[] { "1", "2", "3", "4, 7 a 9, 11", "5, 10", "6", "12" }, MezzanineViews.CutsOf(Example()).Select(cells => MezzanineRules.CellsText(cells)).ToArray());
            var example = Example();
            foreach (var rack in new[]
                     {
                         example,
                         MezzanineTestKit.PostsOnly(example),
                         MezzanineEditing.WithCellLength(example, new[] { 7 }, 60),
                         MezzanineEditing.WithBeam(example, new[] { (2, 7) }, 1, MezzanineFace.Down, MezzanineBeam.Tube),
                         MezzanineEditing.WithAisleFloor(example, new[] { (3, 8) }, 2, false),
                         MezzanineEditing.WithAisleFloor(example, new[] { (0, 3), (6, 3) }, 1, true),
                         MezzanineEditing.WithAisle(example, 2, aisle => aisle with { Use = MezzanineAisleUse.Separator, Width = 8 }),
                         MezzanineTestKit.Ends(example, 3, MezzanineEnd.Other, MezzanineEnd.Other),
                         MezzanineTestKit.Ends(MezzanineTestKit.Ends(example, 1, MezzanineEnd.Wall, MezzanineEnd.Door), 2, MezzanineEnd.Mezzanine, MezzanineEnd.Elevator),
                         MezzanineTestKit.Line(example, 3, line => line with { OtherPosts = new[] { 8 }, RailRight = false }),
                         MezzanineEditing.WithSpan(example, 1, 0, 4),
                         example with { Railing = example.Railing with { LongFaces = false, Separator = MezzanineSeparator.Structural } },
                         example with { Railing = example.Railing with { Ends = false } },
                     })
            {
                var assembly = Assembly(rack);
                string Drawn(int cell)
                {
                    var view = MezzanineViews.Build(assembly, Key(MezzanineViewKind.Section, cell + 1));
                    return string.Join("|", view.Plan.Flatten().Instances.Where(piece => piece.Role != HeaderBlockRole.Annotation)
                        .Select(piece => string.Join(",", piece.Role, piece.BlockName, Math.Round(piece.Insertion.X, 4), Math.Round(piece.Insertion.Y, 4), Math.Round(piece.RotationRadians, 4), piece.MirroredX, piece.MirroredY,
                            string.Join(";", piece.DynamicParameters.OrderBy(one => one.Key, StringComparer.Ordinal).Select(one => one.Key + "=" + Math.Round(one.Value, 4)))))
                        .Concat(view.Shapes.Select(shape => JsonSerializer.Serialize(shape))).OrderBy(text => text, StringComparer.Ordinal));
                }

                var drawn = Enumerable.Range(0, rack.CellCount).GroupBy(Drawn).Select(cells => MezzanineRules.CellsText(cells.ToList())).OrderBy(text => text, StringComparer.Ordinal).ToArray();
                Assert.Equal(drawn, MezzanineViews.CutsOf(rack).Select(cells => MezzanineRules.CellsText(cells)).OrderBy(text => text, StringComparer.Ordinal).ToArray());
            }
        }

        [Fact]
        public void OnlyTheViewsOfWhatThereIsExist()
        {
            var rack = MezzanineEditing.WithSpan(Example(), 5, 0, 0);
            Assert.Equal(new[] { true, false, false, true, false }, new[] { Key(MezzanineViewKind.Plan, 3), Key(MezzanineViewKind.Plan, 4), Key(MezzanineViewKind.Section, 0), Key(MezzanineViewKind.Section, 12), Key(MezzanineViewKind.Section, 13) }
                .Select(key => MezzanineViews.Has(rack, key)).ToArray());
            Assert.False(MezzanineViews.Has(rack, Key(MezzanineViewKind.Lateral, 1))); // a line of posts has only its front
            Assert.True(MezzanineViews.Has(rack, Key(MezzanineViewKind.Lateral, 2)));
            Assert.False(MezzanineViews.Has(rack, Key(MezzanineViewKind.FrontUp, 6))); // no fronts left
            Assert.False(MezzanineViews.Has(rack, Key(MezzanineViewKind.FrontUp, 99)));
            Assert.Throws<ArgumentOutOfRangeException>(() => MezzanineViews.Build(Assembly(rack), Key(MezzanineViewKind.FrontUp, 99)));
        }

        [Fact]
        public void ThePlanHasEveryPostInItsPlace()
        {
            var rack = Example();
            var assembly = Assembly(rack);
            var posts = Pieces(rack, Key(MezzanineViewKind.Plan, 1)).Where(piece => piece.Role == HeaderBlockRole.Post).ToList();

            // 13 posts of the line of posts with their reinforcement, and two per cabecera: 13, 13, 13, 12 and 11 of them.
            Assert.Equal(2 * 13 + 2 * (13 + 13 + 13 + 12 + 11), posts.Count);
            foreach (var line in Enumerable.Range(0, rack.Lines.Count))
                foreach (var post in Enumerable.Range(0, rack.CellCount + 1).Where(post => MezzanineRules.HasPost(rack, line, post)))
                {
                    var faces = rack.Lines[line].Kind == MezzanineLineKind.Posts ? new[] { assembly.LineYs[line] } : new[] { assembly.LineYs[line], assembly.LineYs[line] + assembly.DepthOf(line) };
                    foreach (var y in faces)
                        Assert.Contains(posts, piece => Math.Abs(piece.Insertion.Y + y) < 3.01 && piece.Insertion.X > assembly.PostXs[post] - 3.01 && piece.Insertion.X < assembly.PostXs[post] + 3.01);
                }
        }

        [Fact]
        public void EachPlanShowsTheLarguerosOfItsHeight()
        {
            var rack = Example();
            int Beams(int number) => Count(Pieces(rack, Key(MezzanineViewKind.Plan, number)), HeaderBlockRole.Beam);

            // One per face with larguero: the post line has 12; each of A to E two per front, but the passages and columns of the ground have none.
            var fronts = new[] { 12, 12, 12, 11, 10 }.Sum();
            var passages = 2 * 5 + 1; // two per line and the column of E
            Assert.Equal(2 * (fronts - passages), Beams(0));

            // Floor 1: the last line has no floor after it, so that face only has the ones of its passages and its column; and two fronts with levels
            // give to an aisle with no floor: the first of C and the first of D.
            var without = rack.Lines[5].Cells.Count(cell => cell == "m2") + 2;
            Assert.Equal(12 + 2 * fronts - without, Beams(1));
            Assert.Equal(12 + 2 * fronts, Beams(3)); // over the last floor there are no levels: floor inside every rack
        }

        [Fact]
        public void EqualCabecerasOfDifferentLinesAreOneBlock()
        {
            var view = MezzanineViews.Build(Assembly(Example()), Key(MezzanineViewKind.Plan, 1));
            var cabeceras = view.Plan.Headers.Where(group => group.Instances.Any(piece => piece.Role == HeaderBlockRole.Post)).ToList();
            Assert.InRange(cabeceras.Count, 1, 4); // the racks and the line of posts, whatever their number of fronts
            Assert.True(cabeceras.Sum(group => group.Placements.Count) > 60);
        }

        [Fact]
        public void TheFloorIsDrawnWhereThereIsFloor()
        {
            var rack = MezzanineEditing.WithAisle(MezzanineEditing.WithAisleFloor(Example(), new[] { (2, 3) }, 0, false), 3, aisle => aisle with { Support = MezzanineAisleSupport.Beam });
            rack = MezzanineEditing.WithAisleFloor(rack, Enumerable.Range(0, 12).Select(cell => (6, cell)).ToArray(), 0, true);
            var shapes = MezzanineViews.Build(Assembly(rack), Key(MezzanineViewKind.Plan, 1)).Shapes;

            // Aisles 1 to 5 in runs (the second one in two, without cell 4), and the passages inside the racks: two per line, with the column of E next to one.
            Assert.Equal(1 + 2 + 1 + 1 + 1 + 10, shapes.Count(shape => shape.Kind == MezzanineShapeKind.Floor));
            Assert.Equal(1, shapes.Count(shape => shape.Kind == MezzanineShapeKind.NextFloor));
            Assert.Equal(13, shapes.Count(shape => shape.Kind == MezzanineShapeKind.AisleBeam));
            Assert.DoesNotContain(MezzanineViews.Build(Assembly(rack), Key(MezzanineViewKind.Plan, 0)).Shapes, shape => shape.Kind == MezzanineShapeKind.Floor);
            Assert.Contains(MezzanineViews.Build(Assembly(rack), Key(MezzanineViewKind.Plan, 0)).Shapes, shape => shape.Kind == MezzanineShapeKind.Access); // the stair leaves from the ground
        }

        // A clear as wide as a floor asks for no larguero, so the plan has none either.
        [Fact]
        public void ThePlanHasALineOfRailingOnlyWhereThereAreLargueros()
        {
            int Lines(MezzanineRack one, int plan) => MezzanineViews.Build(Assembly(one), Key(MezzanineViewKind.Plan, plan)).Shapes.Count(shape => shape.Kind == MezzanineShapeKind.Railing && Math.Abs(shape.Y1 - shape.Y2) < 0.01);
            foreach (var floor in new[] { MezzanineRails.Ground, 1 })
            {
                Assert.True(Lines(Example(), floor + 1) > 0);
                Assert.Equal(0, Lines(MezzanineEditing.WithRailLevel(Example(), floor, one => one with { BeamsBy = MezzanineRailBeams.Bracing, Clear = 120 }), floor + 1));
            }
        }

        // The beam of an aisle goes from post to post: 3 in more where the single post has no reinforcement.
        [Fact]
        public void TheBeamsOfAnAisleReachThePostAndItsReinforcement()
        {
            var rack = MezzanineEditing.WithAisle(Example(), 1, aisle => aisle with { Support = MezzanineAisleSupport.Beam });
            rack = rack with { Posts = new[] { rack.Posts[0], rack.Posts[0] with { Id = "otro", Name = "Otro", WholeReinforcement = false, Reinforcement = 150 } } };
            rack = MezzanineEditing.WithLine(rack, 0, line => line with { OtherPosts = new[] { 12, 13 }, OtherFrameId = "otro" });
            var beams = MezzanineBom.Build(rack, MezzanineTestKit.Catalog).Components.Where(one => one.ProfileId == MezzanineBom.AisleBeamId).Select(one => (one.Quantity, one.Length)).OrderBy(one => one.Length).ToArray();
            Assert.Equal(new[] { (39 - 4, 38.4), (4, 41.4) }, beams); // at the Floors 2 and 3 those two posts are alone
            double[] Drawn(MezzanineViewKind kind, int number) => MezzanineViews.Build(Assembly(rack), Key(kind, number)).Shapes.Where(shape => shape.Kind == MezzanineShapeKind.AisleBeam)
                .Select(shape => Math.Round(kind == MezzanineViewKind.Plan ? Math.Abs(shape.Y1 - shape.Y2) : Math.Abs(shape.X1 - shape.X2), 2)).OrderBy(length => length).ToArray();
            Assert.Equal((13, 0), (Drawn(MezzanineViewKind.Plan, 1).Count(length => length == 38.4), Drawn(MezzanineViewKind.Plan, 1).Count(length => length == 41.4)));
            Assert.Equal((11, 2), (Drawn(MezzanineViewKind.Plan, 2).Count(length => length == 38.4), Drawn(MezzanineViewKind.Plan, 2).Count(length => length == 41.4)));
            Assert.Equal(new[] { 38.4, 41.4, 41.4 }, Drawn(MezzanineViewKind.Section, 12));
        }

        [Fact]
        public void TheSideOfALineOfPostsIsOnePost()
        {
            var rack = Example();
            var assembly = Assembly(rack);
            var cut = Pieces(rack, Key(MezzanineViewKind.Section, 3)); // cell 3: every line has a front
            Assert.Equal(1 + 2 * 5, cut.Count(piece => piece.Role == HeaderBlockRole.BasePlate));
            Assert.Equal(new[] { 0.0, 3, 0 }, cut.Where(piece => piece.Role == HeaderBlockRole.Post && piece.Insertion.X < 10).Select(piece => piece.Insertion.X).ToArray()); // the post, its reinforcement and its railing
            Assert.Equal(3 * 4 + 2, cut.Count(piece => piece.Role == HeaderBlockRole.Beam && piece.Insertion.X < 10)); // one larguero per floor, the three of its railing, and the two under Floor 1
            Assert.DoesNotContain(cut, piece => piece.Insertion.X > 4 && piece.Insertion.X < assembly.LineYs[1] - 3 && piece.Role != HeaderBlockRole.Dimension && piece.Role != HeaderBlockRole.Annotation);
        }

        // The depth of a line of posts (6 in) has no dimension of its own: its text would lie over the one of the aisle.
        [Theory]
        [InlineData(MezzanineViewKind.Plan, 0)]
        [InlineData(MezzanineViewKind.Plan, 1)]
        [InlineData(MezzanineViewKind.Section, 3)]
        public void TheAislesAndTheDepthsOfTheRacksAreMeasured(MezzanineViewKind kind, int number)
        {
            var across = Pieces(Example(), Key(kind, number)).Where(piece => piece.Role == HeaderBlockRole.Dimension)
                .Select(piece => kind == MezzanineViewKind.Plan ? Math.Abs(piece.ConnectionAnchor.Y - piece.Insertion.Y) : Math.Abs(piece.ConnectionAnchor.X - piece.Insertion.X))
                .Where(size => size > 0.001).Select(size => Math.Round(size, 2)).ToList();
            Assert.Equal((5, 5, 11), (across.Count(size => size == 32.68), across.Count(size => size == 38.4), across.Count)); // and the total
        }

        [Fact]
        public void TheFrontOfALineShowsTheFaceAsked()
        {
            // Line E has no floor after it: from below its fronts with levels have no larguero of floor at Floor 1.
            var rack = MezzanineTestKit.PostsOnly(Example());
            int Beams(MezzanineViewKind kind) => Count(Pieces(rack, Key(kind, 6)), HeaderBlockRole.Beam);
            var levels = rack.Lines[5].Cells.Count(cell => cell == "m2");
            Assert.Equal(2 * levels, Beams(MezzanineViewKind.FrontUp) - Beams(MezzanineViewKind.FrontDown)); // Floors 1 and 2
            Assert.Equal(11, Count(Pieces(rack, Key(MezzanineViewKind.FrontUp, 6)), HeaderBlockRole.Post));
        }

        [Fact]
        public void TwoRacksBackToBackShareSeparators()
        {
            var rack = MezzanineTestKit.PostsOnly(MezzanineEditing.WithAisle(Example(), 2, aisle => aisle with { Use = MezzanineAisleUse.Separator, Width = 8 })) with { Accesses = Array.Empty<MezzanineAccess>() };
            Assert.Equal(13, Count(Pieces(rack, Key(MezzanineViewKind.Plan, 1)), HeaderBlockRole.Separator));
            Assert.Equal(3, Count(Pieces(rack, Key(MezzanineViewKind.Section, 1)), HeaderBlockRole.Separator));
            var bom = MezzanineBom.Build(rack, MezzanineTestKit.Catalog);
            Assert.Equal(39, bom.Components.Where(one => one.Category == SelectiveBomBuilder.Separador).Sum(one => one.Quantity));

            // As many as are drawn: cabeceras that hold fewer are counted with fewer.
            var low = MezzanineTestKit.PostsOnly(Example()) with
            {
                SeparatorsPerFrame = 60,
                Railing = rack.Railing with { Levels = MezzanineRails.LevelsFor(1) },
                Floors = new[] { new MezzanineFloor(60, 4.5, MezzanineDeck.Chipboard) },
                Types = rack.Types.Select(type => type with { Sections = new IReadOnlyList<MezzanineLevel>[] { Array.Empty<MezzanineLevel>(), Array.Empty<MezzanineLevel>() }, Inside = new[] { MezzanineInside.Yes } }).ToArray(),
                Accesses = Array.Empty<MezzanineAccess>(),
                Aisles = rack.Aisles.Select(aisle => aisle with { Floors = aisle.Floors.Select(_ => (IReadOnlyList<bool>)new[] { true }).ToArray(), Left = aisle.Left.Take(1).ToArray(), Right = aisle.Right.Take(1).ToArray() }).ToArray(),
            };
            var drawn = Count(Pieces(low, Key(MezzanineViewKind.Section, 1)), HeaderBlockRole.Separator);
            Assert.InRange(drawn, 1, 59);
            Assert.Equal(13 * drawn, MezzanineBom.Build(low, MezzanineTestKit.Catalog).Components.Where(one => one.Category == SelectiveBomBuilder.Separador).Sum(one => one.Quantity));
        }

        [Fact]
        public void ShelvesWithNoBlockAndTheNetAreDrawn()
        {
            int Shapes(MezzanineRack one, MezzanineViewKind kind, int number, MezzanineShapeKind shape) => MezzanineViews.Build(Assembly(one), Key(kind, number)).Shapes.Count(it => it.Kind == shape);
            var rack = MezzanineEditing.WithLevel(MezzanineEditing.WithLevel(Example(), "m1", 0, 2, level => level with { Surface = MezzanineSurface.Mdf }), "m1", 1, 0, level => level with { Surface = MezzanineSurface.Sheet }) with { Net = true };
            var fronts = rack.Lines.Sum(line => line.Cells.Count(cell => cell == "m1"));
            var line = rack.Lines[1].Cells.Count(cell => cell == "m1");
            foreach (var (kind, number, shelves, nets) in new[]
                     {
                         (MezzanineViewKind.Plan, 0, fronts, 1), (MezzanineViewKind.Plan, 1, 0, 1), (MezzanineViewKind.LinePlan, 2, line, 0), (MezzanineViewKind.FrontUp, 2, 2 * line, 0),
                         (MezzanineViewKind.Lateral, 2, 2, 0), (MezzanineViewKind.Section, 1, 4, 2), (MezzanineViewKind.Section, 5, 0, 2),
                     })
            {
                Assert.Equal((kind, number, shelves, nets), (kind, number, Shapes(rack, kind, number, MezzanineShapeKind.Shelf), Shapes(rack, kind, number, MezzanineShapeKind.Net)));
                Assert.Equal((0, 0), (Shapes(Example(), kind, number, MezzanineShapeKind.Shelf), Shapes(Example(), kind, number, MezzanineShapeKind.Net)));
            }
        }

        // ------------------------------------------------------------------ the BOM

        [Fact]
        public void TheBomCountsEveryPartOfTheExample()
        {
            var rack = MezzanineTestKit.PostsOnly(Example()); // the rails have their own count: MezzanineRailsTests
            var bom = MezzanineBom.Build(rack, MezzanineTestKit.Catalog);
            int Sum(string category) => bom.Components.Where(one => one.Category == category).Sum(one => one.Quantity);

            Assert.Equal(13 + 13 + 13 + 12 + 11, Sum(BomBuilder.Cabecera));
            Assert.Equal(13, Sum(MezzanineBom.SinglePost));

            // Two per level (21 in Módulo 1, 12 in Módulo 2) and two parrillas per level.
            var levels = rack.Lines.SelectMany(line => line.Cells).Sum(cell => cell == "m1" ? 21 : cell == "m2" ? 12 : 0);
            var views = Enumerable.Range(1, 3).Sum(floor => Count(Pieces(rack, Key(MezzanineViewKind.Plan, floor)), HeaderBlockRole.Beam)); // the largueros of the floors, as drawn
            Assert.Equal(2 * levels + views, Sum(SelectiveBomBuilder.Beam));
            Assert.Equal(2 * levels, bom.Components.Where(one => one.Category.Contains("arrilla") || one.Description.Contains("arrilla")).Sum(one => one.Quantity));

            // The floor: four entrepaños per front with floor, in the aisles and inside the racks.
            var cells = Enumerable.Range(0, 3).Sum(floor => Enumerable.Range(0, 12).Sum(cell =>
                Enumerable.Range(1, 5).Count(aisle => MezzanineRules.HasFloor(rack, aisle, cell, floor)) + Enumerable.Range(0, 6).Count(line => MezzanineRules.HasInside(MezzanineRules.TypeAt(rack, line, cell), floor))));
            Assert.Equal(4 * cells, bom.Components.Where(one => one.ProfileId == MezzaninePanels.PanelId).Sum(one => one.Quantity));
            Assert.Equal(3, bom.Components.Count(one => one.Description.StartsWith("Cubierta del Piso", StringComparison.Ordinal)));
            Assert.Equal(new[] { "Escalera de 40\" de ancho, sube 117.12\"", "Puerta de tarima de 60\" de ancho, Piso 2" }, bom.Components.Where(one => one.Category == MezzanineBom.Access).Select(one => one.Description).ToArray());
        }

        [Fact]
        public void TheGroupsOfThePageAddUpToTheBom()
        {
            var rack = MezzanineEditing.WithLevel(Example(), "m1", 0, 2, level => level with { Surface = MezzanineSurface.Mdf }) with { Net = true };
            var assembly = Assembly(rack);
            var entries = MezzanineBom.EntriesOf(assembly);
            var bom = MezzanineBom.Build(assembly);
            Assert.Equal(bom.Components.Sum(one => one.Quantity), entries.Sum(entry => entry.Component.Quantity));
            Assert.Equal(Enum.GetValues<MezzanineBomGroup>(), entries.Select(entry => entry.Group).Distinct().ToArray());
            Assert.Equal(bom.Components.Count, bom.Components.Select(one => (one.Category, one.ProfileId, one.Description, one.Length)).Distinct().Count());
            Assert.Contains(entries, entry => entry.Group == MezzanineBomGroup.LoadBeams && entry.Component.Description == "MDF 15 mm");
            Assert.Contains(entries, entry => entry.Component.ProfileId == "RED_NYLON");
        }

        [Fact]
        public void ThePostsThatRiseAreCountedWithTheirCabecera()
        {
            var rack = Example();
            var bom = MezzanineBom.Build(rack, MezzanineTestKit.Catalog);
            var rising = bom.Components.Where(one => one.Description.Contains("barandal")).Sum(one => one.Quantity);
            Assert.Equal(Enumerable.Range(0, rack.Lines.Count).Sum(line => Enumerable.Range(0, 13).Count(post => MezzanineRules.FacesOf(rack.Lines[line].Kind).Any(face => MezzanineRules.HasRailing(rack, line, post, face)))), rising);
            Assert.True(MezzanineBom.RailingPosts(rack) >= rising);
        }

        [Fact]
        public void AMezzanineWithErrorsIsNotCounted() => Assert.Throws<ArgumentException>(() =>
            MezzanineBom.Build(MezzanineEditing.WithFloor(Example(), 1, floor => floor with { Height = 50 }), MezzanineTestKit.Catalog));
    }
}
