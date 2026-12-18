using System;
using System.Collections.Generic;
using System.Linq;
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
            Assert.Equal(new[] { 0, 41.4, 112.48 }, assembly.LineYs.Take(3).Select(y => Math.Round(y, 6)).ToArray()); // the post (3) and the aisle (38.4), then a rack (32.68)
            Assert.Equal(3 + 5 * (38.4 + 32.68), assembly.Width, 6);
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

            // Laid out from left to right, none over another.
            var placed = MezzanineViews.Arrange(views);
            for (var i = 1; i < placed.Count; i++)
                Assert.Equal(MezzanineViews.Gap, placed[i].OffsetX + placed[i].View.MinX - (placed[i - 1].OffsetX + placed[i - 1].View.MaxX), 6);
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

            // 13 posts of the line of posts and two per cabecera: 13, 13, 13, 12 and 11 of them.
            Assert.Equal(13 + 2 * (13 + 13 + 13 + 12 + 11), posts.Count);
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

        [Fact]
        public void TheSideOfALineOfPostsIsOnePost()
        {
            var rack = Example();
            var assembly = Assembly(rack);
            var cut = Pieces(rack, Key(MezzanineViewKind.Section, 3)); // cell 3: every line has a front
            Assert.Equal(1 + 2 * 5, cut.Count(piece => piece.Role == HeaderBlockRole.BasePlate));
            Assert.Equal(new[] { 0.0, 3, 0 }, cut.Where(piece => piece.Role == HeaderBlockRole.Post && piece.Insertion.X < 10).Select(piece => piece.Insertion.X).ToArray()); // the post, its reinforcement and its railing
            Assert.Equal(3, cut.Count(piece => piece.Role == HeaderBlockRole.Beam && piece.Insertion.X < 10)); // one larguero per floor
            Assert.DoesNotContain(cut, piece => piece.Insertion.X > 4 && piece.Insertion.X < assembly.LineYs[1] - 3 && piece.Role != HeaderBlockRole.Dimension && piece.Role != HeaderBlockRole.Annotation);
        }

        // The depth of a line of posts (3 in) has no dimension of its own: its text would lie over the one of the aisle.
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
            var rack = Example();
            int Beams(MezzanineViewKind kind) => Count(Pieces(rack, Key(kind, 6)), HeaderBlockRole.Beam);
            var levels = rack.Lines[5].Cells.Count(cell => cell == "m2");
            Assert.Equal(2 * levels, Beams(MezzanineViewKind.FrontUp) - Beams(MezzanineViewKind.FrontDown)); // Floors 1 and 2
            Assert.Equal(11, Count(Pieces(rack, Key(MezzanineViewKind.FrontUp, 6)), HeaderBlockRole.Post));
        }

        [Fact]
        public void TwoRacksBackToBackShareSeparators()
        {
            var rack = MezzanineEditing.WithAisle(Example(), 2, aisle => aisle with { Use = MezzanineAisleUse.Separator, Width = 8 });
            Assert.Equal(13, Count(Pieces(rack, Key(MezzanineViewKind.Plan, 1)), HeaderBlockRole.Separator));
            Assert.Equal(3, Count(Pieces(rack, Key(MezzanineViewKind.Section, 1)), HeaderBlockRole.Separator));
            var bom = MezzanineBom.Build(rack, MezzanineTestKit.Catalog);
            Assert.Equal(39, bom.Components.Where(one => one.Category == SelectiveBomBuilder.Separador).Sum(one => one.Quantity));

            // As many as are drawn: cabeceras that hold fewer are counted with fewer.
            var low = Example() with
            {
                SeparatorsPerFrame = 60,
                Floors = new[] { new MezzanineFloor(60, 4.5, MezzanineDeck.Chipboard) },
                Types = rack.Types.Select(type => type with { Sections = new IReadOnlyList<MezzanineLevel>[] { Array.Empty<MezzanineLevel>(), Array.Empty<MezzanineLevel>() }, Inside = new[] { MezzanineInside.Yes } }).ToArray(),
                Accesses = Array.Empty<MezzanineAccess>(),
                Aisles = rack.Aisles.Select(aisle => aisle with { Floors = aisle.Floors.Select(_ => (IReadOnlyList<bool>)new[] { true }).ToArray() }).ToArray(),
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
            var rack = Example();
            var bom = MezzanineBom.Build(rack, MezzanineTestKit.Catalog);
            int Sum(string category) => bom.Components.Where(one => one.Category == category).Sum(one => one.Quantity);

            Assert.Equal(13 + 13 + 13 + 12 + 11, Sum(BomBuilder.Cabecera));
            Assert.Equal(13, Sum(MezzanineBom.SinglePost));

            // Two per level (21 in Módulo 1, 12 in Módulo 2) and two parrillas per level.
            var levels = rack.Lines.SelectMany(line => line.Cells).Sum(cell => cell == "m1" ? 21 : cell == "m2" ? 12 : 0);
            var views = Enumerable.Range(1, 3).Sum(floor => Count(Pieces(rack, Key(MezzanineViewKind.Plan, floor)), HeaderBlockRole.Beam)); // the largueros of the floors, as drawn
            Assert.Equal(2 * levels + views, Sum(SelectiveBomBuilder.Beam));
            Assert.Equal(2 * levels, bom.Components.Where(one => one.Category.Contains("arrilla") || one.Description.Contains("arrilla")).Sum(one => one.Quantity));

            // The floor: four cargadores per front with floor, in the aisles and inside the racks.
            var cells = Enumerable.Range(0, 3).Sum(floor => Enumerable.Range(0, 12).Sum(cell =>
                Enumerable.Range(1, 5).Count(aisle => MezzanineRules.HasFloor(rack, aisle, cell, floor)) + Enumerable.Range(0, 6).Count(line => MezzanineRules.HasInside(MezzanineRules.TypeAt(rack, line, cell), floor))));
            Assert.Equal(4 * cells, bom.Components.Where(one => one.ProfileId == MezzanineBom.JoistId).Sum(one => one.Quantity));
            Assert.Equal(3, bom.Components.Count(one => one.Description.StartsWith("Cubierta del Piso", StringComparison.Ordinal)));
            Assert.Equal(new[] { "Escalera de 40\" de ancho, sube 117.04\"", "Puerta de tarima de 60\" de ancho, Piso 2" }, bom.Components.Where(one => one.Category == MezzanineBom.Access).Select(one => one.Description).ToArray());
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
