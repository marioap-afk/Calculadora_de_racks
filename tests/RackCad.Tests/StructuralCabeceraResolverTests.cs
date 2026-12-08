using System;
using System.Collections.Generic;
using System.Linq;
using RackCad.Application.Bom;
using RackCad.Application.Catalogs;
using RackCad.Application.Drawing;
using RackCad.Application.Geometry;
using RackCad.Application.RackFrames;
using RackCad.Domain.RackFrames;
using Xunit;

namespace RackCad.Tests
{
    /// <summary>
    /// I-72 (Proposal §3 and §6, A-4) — the resolver of the structural bolted cabecera: lattice plates, holes, members
    /// and lengths in LATERAL (INV-05, INV-06a, INV-07, INV-08), the reinforced post (INV-19), the PLANTA (INV-20,
    /// INV-26), the dynamic parameters (INV-21), what it refuses (INV-09, INV-10) and its BOM. Every expected value is
    /// computed from the catalog rows; the four numbers of the Proposal's reference frame are checked as well.
    /// </summary>
    public class StructuralCabeceraResolverTests
    {
        private const string Lateral = "LATERAL";
        private const string Planta = "PLANTA";
        private const string Longitud = "LONGITUD";
        private const double Depth = 42.0;

        private static readonly string Post = StructuralHeaderFixtures.Post;
        private static readonly string Angle = StructuralHeaderFixtures.Angle;
        private static readonly string PlateM = StructuralHeaderFixtures.PlateM;
        private static readonly string BasePlate = StructuralHeaderFixtures.WeldedBasePlate;

        private static RackCatalog Catalog => StructuralHeaderFixtures.Catalog;

        private static Point2D Row(RackCatalog catalog, string piece, string point, string view)
        {
            var row = catalog.ConnectionLayout.Single(entry =>
                entry.PieceId == piece && entry.ConnectionPointId == point && entry.View == view);
            return new Point2D(row.LocalX, row.LocalY);
        }

        private static StructuralCabeceraModel Model(RackFrameConfiguration configuration, RackCatalog catalog = null)
        {
            var resolution = new StructuralCabeceraResolver().Resolve(configuration, catalog ?? Catalog);
            Assert.True(resolution.IsResolved, string.Join(" | ", resolution.Reasons));
            Assert.Empty(resolution.Reasons);
            return resolution.Model;
        }

        private static IReadOnlyList<string> Reasons(RackFrameConfiguration configuration, RackCatalog catalog = null)
        {
            var resolution = new StructuralCabeceraResolver().Resolve(configuration, catalog ?? Catalog);
            Assert.False(resolution.IsResolved);
            // No partial result: without a model there is nothing to draw in ANY view.
            Assert.Null(resolution.Model);
            Assert.NotEmpty(resolution.Reasons);
            return resolution.Reasons;
        }

        private static void Near(double expected, double actual) => Assert.Equal(expected, actual, 9);

        private static StructuralLatticePlate PlateAt(StructuralCabeceraModel model, PostSide side, double elevation)
            => model.Plates.Single(plate => plate.Side == side && Math.Abs(plate.Elevation - elevation) < 1e-9);

        // ---- INV-05: the reference frame, in LATERAL -----------------------------------------------------------

        [Fact]
        public void EveryLatticePlateSitsOnTheWebEndOfItsPostAtTheElevationOfItsHorizontal()
        {
            var catalog = Catalog;
            var web = Row(catalog, Post, "FIN_ALMA", Lateral);
            var first = Row(catalog, PlateM, "TROQUEL_CELOSIA_1", Lateral);
            var second = Row(catalog, PlateM, "TROQUEL_CELOSIA_2", Lateral);

            var model = Model(StructuralHeaderFixtures.Reference(), catalog);

            Assert.Equal(10, model.Plates.Count);
            foreach (var elevation in StructuralHeaderFixtures.ReferenceElevations)
            {
                var left = PlateAt(model, PostSide.Left, elevation);
                Near(web.X, left.Origin.X);
                Near(elevation, left.Origin.Y); // the elevation as written: no snap to a troquel
                Near(web.X + first.X, left.FirstHole.X);
                Near(elevation + first.Y, left.FirstHole.Y);
                Near(web.X + second.X, left.SecondHole.X);
                Near(elevation + second.Y, left.SecondHole.Y);

                var right = PlateAt(model, PostSide.Right, elevation);
                Near(Depth - web.X, right.Origin.X);
                Near(Depth - web.X - first.X, right.FirstHole.X);
                Near(elevation + first.Y, right.FirstHole.Y);
                Near(Depth - web.X - second.X, right.SecondHole.X);
                Near(elevation + second.Y, right.SecondHole.Y);
                Assert.False(left.OnReinforcement || right.OnReinforcement);
            }
        }

        [Fact]
        public void ATravesanoGoesFromTheFirstHoleOfTheLeftPlateToTheFirstHoleOfTheRightPlate()
        {
            var model = Model(StructuralHeaderFixtures.Reference());
            var travesanos = model.Members.Where(member => member.Kind == StructuralMemberKind.Travesano).ToList();

            Assert.Equal(5, travesanos.Count);
            foreach (var (member, elevation) in travesanos.Zip(StructuralHeaderFixtures.ReferenceElevations))
            {
                Assert.Equal(PlateAt(model, PostSide.Left, elevation).FirstHole, member.Start);
                Assert.Equal(PlateAt(model, PostSide.Right, elevation).FirstHole, member.End);
                Assert.Equal(Angle, member.PieceId);
                Assert.Equal(FrameSide.Front, member.Face);
            }
        }

        [Fact]
        public void ADiagonalLeavesTheSecondHoleOfItsStartPostAndEndsOnTheFirstHoleOfTheOppositePostOneLevelUp()
        {
            var model = Model(StructuralHeaderFixtures.Reference());
            var diagonals = model.Members.Where(member => member.Kind == StructuralMemberKind.Diagonal).ToList();

            // The two closing panels (96-110 and 110-126) carry none.
            Assert.Equal(new[] { "P1", "P2" }, diagonals.Select(member => member.SourceId));

            Assert.Equal(PlateAt(model, PostSide.Right, 8.0).SecondHole, diagonals[0].Start);
            Assert.Equal(PlateAt(model, PostSide.Left, 52.0).FirstHole, diagonals[0].End);
            Assert.Equal(PlateAt(model, PostSide.Left, 52.0).SecondHole, diagonals[1].Start);
            Assert.Equal(PlateAt(model, PostSide.Right, 96.0).FirstHole, diagonals[1].End);
            Assert.All(diagonals, member => Assert.Equal(FrameSide.Back, member.Face));
        }

        [Fact]
        public void TheReferenceFrameGivesTheFourLengthsOfTheProposal()
        {
            var model = Model(StructuralHeaderFixtures.Reference());
            var travesano = model.Members.First(member => member.Kind == StructuralMemberKind.Travesano);
            var diagonal = model.Members.First(member => member.Kind == StructuralMemberKind.Diagonal);

            Assert.Equal(32.632, travesano.HoleDistance, 3);
            Assert.Equal(34.132, travesano.CutLength, 3);
            Assert.Equal(51.622, diagonal.HoleDistance, 3);
            Assert.Equal(53.122, diagonal.CutLength, 3);
        }

        [Fact]
        public void TheLateralDrawsPostsBasePlatesLatticePlatesAndMembersWhereTheModelSaysTheyAre()
        {
            var catalog = Catalog;
            var model = Model(StructuralHeaderFixtures.Reference(), catalog);
            var mount = Row(catalog, BasePlate, "MONTAJE_POSTE", Lateral);
            var hole = Row(catalog, Angle, "CELOSIA", Lateral);

            Assert.All(model.Lateral, instance => Assert.Equal(Lateral, instance.View));
            Assert.All(model.Lateral, instance => Assert.False(string.IsNullOrWhiteSpace(instance.BlockName)));
            Assert.Equal(
                new[] { HeaderBlockRole.BasePlate, HeaderBlockRole.Post, HeaderBlockRole.BasePlate, HeaderBlockRole.Post },
                model.Lateral.Take(4).Select(instance => instance.Role));

            var posts = model.Lateral.Where(instance => instance.Role == HeaderBlockRole.Post).ToList();
            Assert.Equal(new[] { 0.0, Depth }, posts.Select(instance => instance.Insertion.X));
            Assert.Equal(new[] { false, true }, posts.Select(instance => instance.MirroredX));
            Assert.All(posts, instance => Assert.Equal(132.0, instance.DynamicParameters[Longitud]));

            var basePlates = model.Lateral.Where(instance => instance.Role == HeaderBlockRole.BasePlate).ToList();
            Near(0.0 - mount.X, basePlates[0].Insertion.X);
            Near(Depth + mount.X, basePlates[1].Insertion.X);
            Assert.All(basePlates, instance => Near(-mount.Y, instance.Insertion.Y));
            Assert.Equal(new[] { false, true }, basePlates.Select(instance => instance.MirroredX));

            var plates = model.Lateral.Where(instance => instance.Role == HeaderBlockRole.LatticePlate).ToList();
            Assert.Equal(model.Plates.Select(plate => plate.Origin), plates.Select(instance => instance.Insertion));
            Assert.Equal(model.Plates.Select(plate => plate.Side == PostSide.Right), plates.Select(instance => instance.MirroredX));

            var members = model.Lateral.Where(instance => instance.Role == HeaderBlockRole.Horizontal || instance.Role == HeaderBlockRole.Diagonal).ToList();
            Assert.Equal(model.Members.Count, members.Count);
            foreach (var (instance, member) in members.Zip(model.Members))
            {
                Assert.Equal(member.Start, instance.ConnectionAnchor);
                Near(Math.Atan2(member.End.Y - member.Start.Y, member.End.X - member.Start.X), instance.RotationRadians);
                // The member's hole is its origin in the shipped block, so the insertion is the start hole itself.
                Assert.Equal(new Point2D(0.0, 0.0), hole);
                Assert.Equal(member.Start, instance.Insertion);
            }
        }

        // ---- INV-06a: direction --------------------------------------------------------------------------------

        [Fact]
        public void AnExplicitDirectionMovesTheStartOfTheDiagonalToTheOtherPost()
        {
            var configuration = StructuralHeaderFixtures.Reference();
            configuration.BracingPanels[0].DiagonalDirection = DiagonalDirection.UpRight;

            var model = Model(configuration);
            var first = model.Members.First(member => member.Kind == StructuralMemberKind.Diagonal);

            Assert.Equal(PlateAt(model, PostSide.Left, 8.0).SecondHole, first.Start);
            Assert.Equal(PlateAt(model, PostSide.Right, 52.0).FirstHole, first.End);
        }

        // ---- INV-07: one model for the drawing and for the BOM -------------------------------------------------

        [Fact]
        public void TheBlockIsStretchedBetweenHolesAndTheBomCountsTheCutLengthOfTheSameMember()
        {
            var catalog = Catalog;
            var allowance = catalog.StructuralTrussProfiles.Single(entry => entry.Id == Angle).SobranteExtremo.Value;
            var model = Model(StructuralHeaderFixtures.Reference(), catalog);
            var drawn = model.Lateral.Where(instance => instance.Role == HeaderBlockRole.Horizontal || instance.Role == HeaderBlockRole.Diagonal).ToList();
            var bom = StructuralCabeceraBom.Build(model, catalog);

            Assert.Equal(0.75, allowance);
            foreach (var (instance, member) in drawn.Zip(model.Members))
            {
                Near(member.HoleDistance, instance.DynamicParameters[Longitud]);
                Near(member.HoleDistance + 2.0 * allowance, member.CutLength);
                Assert.Contains(bom.Lines, line => line.ProfileId == Angle && line.Length == Math.Round(member.CutLength, 2));
            }

            // Drawing and BOM agree: the BOM length is the drawn LONGITUD plus the allowance at both ends.
            var horizontal = bom.Lines.Single(line => line.Category == BomBuilder.Horizontal);
            Assert.Equal(horizontal.Length - 2.0 * allowance, drawn.First(instance => instance.Role == HeaderBlockRole.Horizontal).DynamicParameters[Longitud], 2);
        }

        [Fact]
        public void TheBomOfTheReferenceFrameCountsEveryPhysicalPiece()
        {
            var catalog = Catalog;
            var bom = StructuralCabeceraBom.Build(Model(StructuralHeaderFixtures.Reference(), catalog), catalog);

            Assert.Equal(
                new[]
                {
                    BomBuilder.Post + "|" + Post + "|132|2",
                    BomBuilder.BasePlate + "|" + BasePlate + "|0|2",
                    StructuralCabeceraBom.LatticePlate + "|" + PlateM + "|0|10",
                    BomBuilder.Horizontal + "|" + Angle + "|34.13|5",
                    BomBuilder.Diagonal + "|" + Angle + "|53.12|2"
                },
                bom.Lines.Select(line => FormattableString.Invariant($"{line.Category}|{line.ProfileId}|{line.Length:0.##}|{line.Quantity}")));
            Assert.All(bom.Lines, line => Assert.False(string.IsNullOrWhiteSpace(line.Description)));
        }

        // ---- INV-08: sides -------------------------------------------------------------------------------------

        [Theory]
        [InlineData(FrameSide.Front, 5)]
        [InlineData(FrameSide.Back, 5)]
        [InlineData(FrameSide.Both, 10)]
        public void ASideChangesWhatTheBomCountsButNotWhatTheLateralDraws(FrameSide face, int expectedTravesanos)
        {
            var catalog = Catalog;
            var configuration = StructuralHeaderFixtures.Reference();
            foreach (var horizontal in configuration.Horizontals)
            {
                horizontal.MountingFace = face;
            }

            var model = Model(configuration, catalog);
            var bom = StructuralCabeceraBom.Build(model, catalog);

            Assert.Equal(expectedTravesanos, bom.Lines.Single(line => line.Category == BomBuilder.Horizontal).Quantity);
            Assert.Equal(5, model.Lateral.Count(instance => instance.Role == HeaderBlockRole.Horizontal));
            Assert.Equal(2, bom.Lines.Single(line => line.Category == BomBuilder.Diagonal).Quantity);
        }

        [Fact]
        public void ADiagonalOnBothSidesIsTwoPieces()
        {
            var catalog = Catalog;
            var configuration = StructuralHeaderFixtures.Reference();
            configuration.BracingPanels[0].MountingFace = FrameSide.Both;

            var model = Model(configuration, catalog);

            Assert.Equal(3, StructuralCabeceraBom.Build(model, catalog).Lines.Single(line => line.Category == BomBuilder.Diagonal).Quantity);
            Assert.Equal(2, model.Lateral.Count(instance => instance.Role == HeaderBlockRole.Diagonal));
        }

        // ---- INV-09: a missing row is a failure, never the origin ----------------------------------------------

        private static RackCatalog With(RackCatalog source, Action<RackCatalog> change)
        {
            var copy = new RackCatalog
            {
                PostProfiles = source.PostProfiles,
                TrussProfiles = source.TrussProfiles,
                BasePlates = source.BasePlates,
                StructuralPostProfiles = source.StructuralPostProfiles,
                StructuralTrussProfiles = source.StructuralTrussProfiles,
                StructuralBasePlates = source.StructuralBasePlates,
                LatticePlates = source.LatticePlates,
                ConnectionPoints = source.ConnectionPoints,
                ConnectionLayout = source.ConnectionLayout.ToList(),
                Views = source.Views,
                Blocks = source.Blocks.ToList(),
                Defaults = source.Defaults
            };
            change(copy);
            return copy;
        }

        private static RackCatalog WithoutRow(string piece, string point, string view)
            => With(Catalog, catalog => catalog.ConnectionLayout = catalog.ConnectionLayout
                .Where(row => !(row.PieceId == piece && row.ConnectionPointId == point && row.View == view)).ToList());

        private static RackCatalog WithoutBlock(string piece, string view)
            => With(Catalog, catalog => catalog.Blocks = catalog.Blocks
                .Where(block => !(block.PieceId == piece && block.View == view)).ToList());

        public static IEnumerable<object[]> RequiredRows()
        {
            foreach (var view in new[] { Lateral, Planta })
            {
                yield return new object[] { StructuralHeaderFixtures.Post, "FIN_ALMA", view };
                yield return new object[] { StructuralHeaderFixtures.Angle, "CELOSIA", view };
                yield return new object[] { StructuralHeaderFixtures.WeldedBasePlate, "MONTAJE_POSTE", view };
            }

            yield return new object[] { StructuralHeaderFixtures.PlateM, "TROQUEL_CELOSIA_1", Lateral };
            yield return new object[] { StructuralHeaderFixtures.PlateM, "TROQUEL_CELOSIA_2", Lateral };
            yield return new object[] { StructuralHeaderFixtures.PlateM, "TROQUEL_CELOSIA", Planta };
        }

        [Theory]
        [MemberData(nameof(RequiredRows))]
        public void AMissingConnectionRowFailsWithItsReasonAndDrawsNothingInAnyView(string piece, string point, string view)
        {
            var reasons = Reasons(StructuralHeaderFixtures.Reference(), WithoutRow(piece, point, view));

            Assert.Contains(reasons, reason => reason.Contains(point) && reason.Contains(piece) && reason.Contains(view));
        }

        public static IEnumerable<object[]> RequiredBlocks()
        {
            foreach (var piece in new[] { StructuralHeaderFixtures.Post, StructuralHeaderFixtures.Angle, StructuralHeaderFixtures.PlateM, StructuralHeaderFixtures.WeldedBasePlate })
            {
                yield return new object[] { piece, Lateral };
                yield return new object[] { piece, Planta };
            }
        }

        [Theory]
        [MemberData(nameof(RequiredBlocks))]
        public void AMissingBlockFailsWithItsReasonAndDrawsNothingInAnyView(string piece, string view)
        {
            var reasons = Reasons(StructuralHeaderFixtures.Reference(), WithoutBlock(piece, view));

            Assert.Contains(reasons, reason => reason.Contains("bloque") && reason.Contains(piece) && reason.Contains(view));
        }

        [Fact]
        public void ARowDeclaredAtTheOriginIsNotAMissingRow()
        {
            var catalog = Catalog;

            // The shipped rows of the base plate mount in the planta and of the member hole ARE (0, 0), and the frame resolves.
            // I-72 A-17: the lateral row of the welded plate is (0, 0.375) now (decisions §47); its planta row still is (0, 0).
            Assert.Equal(new Point2D(0.0, 0.0), Row(catalog, BasePlate, "MONTAJE_POSTE", Planta));
            Assert.Equal(new Point2D(0.0, 0.0), Row(catalog, Angle, "CELOSIA", Planta));
            Assert.NotNull(Model(StructuralHeaderFixtures.Reference(), catalog));
        }

        [Fact]
        public void AMissingEndAllowanceIsNotZero()
        {
            var catalog = With(Catalog, copy => copy.StructuralTrussProfiles = copy.StructuralTrussProfiles
                .Select(profile => new ProfileCatalogEntry { Id = profile.Id, Description = profile.Description, SobranteExtremo = null }).ToList());

            Assert.Contains(Reasons(StructuralHeaderFixtures.Reference(), catalog), reason => reason.Contains("sobrante"));
        }

        [Theory]
        [InlineData(0.0, 0.1875)]
        [InlineData(5.0, 0.0)]
        public void ALatticePlateWithoutItsHeightOrItsThicknessFails(double height, double thickness)
        {
            var catalog = With(Catalog, copy => copy.LatticePlates = copy.LatticePlates
                .Select(plate => new LatticePlateCatalogEntry { Id = plate.Id, Description = plate.Description, Width = plate.Width, Height = height, Thickness = thickness }).ToList());

            Assert.Contains(Reasons(StructuralHeaderFixtures.Reference(), catalog), reason => reason.Contains("alto") && reason.Contains("espesor"));
        }

        [Theory]
        [InlineData("Post")]
        [InlineData("BasePlate")]
        [InlineData("LatticePlate")]
        [InlineData("Truss")]
        public void APieceThatIsNotInItsStructuralListFails(string piece)
        {
            var configuration = StructuralHeaderFixtures.Reference();
            switch (piece)
            {
                case "Post": configuration.RightPost.PostCatalogId = TestCatalogIds.Profiles.Posts.Standard; break;
                case "BasePlate": configuration.LeftBasePlate.PlateCatalogId = TestCatalogIds.BasePlates.Standard; break;
                case "LatticePlate": configuration.LeftPost.LatticePlateCatalogId = null; break;
                default: configuration.Horizontals[1].ProfileId = TestCatalogIds.Profiles.Truss.Standard; break;
            }

            Assert.Contains(Reasons(configuration), reason => reason.Contains("catálogo"));
        }

        // ---- INV-10: what a structural cabecera does not support -----------------------------------------------

        [Fact]
        public void AQuantityOtherThanOneDoesNotResolve()
        {
            var configuration = StructuralHeaderFixtures.Reference();
            configuration.Horizontals[0].Quantity = 2;

            Assert.Contains(Reasons(configuration), reason => reason.Contains("cantidad"));
        }

        [Theory]
        [InlineData(BracingPattern.DoubleDiagonal)]
        [InlineData(BracingPattern.XBracing)]
        [InlineData(BracingPattern.KBracing)]
        [InlineData(BracingPattern.Custom)]
        public void AnArrangementOtherThanNoneOrSingleDoesNotResolve(BracingPattern arrangement)
        {
            var configuration = StructuralHeaderFixtures.Reference();
            configuration.BracingPanels[1].Arrangement = arrangement;

            Assert.Contains(Reasons(configuration), reason => reason.Contains("Diagonal simple"));
        }

        [Fact]
        public void TwoOverlappingPlatesDoNotResolve()
        {
            var configuration = StructuralHeaderFixtures.Reference();
            configuration.Horizontals[1].Elevation = 12.0; // 4 in above the first one; the plate is 5 in tall

            Assert.Contains(Reasons(configuration), reason => reason.Contains("encimadas"));
        }

        [Fact]
        public void TwoPlatesThatJustTouchDoResolve()
        {
            var configuration = StructuralHeaderFixtures.Reference();
            configuration.Horizontals[1].Elevation = 13.0;

            Assert.NotNull(Model(configuration));
        }

        [Fact]
        public void APlateAboveThePostTopDoesNotResolveAndOneFlushWithItDoes()
        {
            var above = StructuralHeaderFixtures.Reference();
            above.Horizontals[4].Elevation = 127.5;
            Assert.Contains(Reasons(above), reason => reason.Contains("tope"));

            var flush = StructuralHeaderFixtures.Reference();
            flush.Horizontals[4].Elevation = 127.0;
            Assert.NotNull(Model(flush));
        }

        [Theory]
        [InlineData("TROQUEL_CELOSIA", "CELOSIA")]
        [InlineData("TROQUEL_CELOSIA_1", "TROQUEL_CELOSIA_2")]
        [InlineData(null, null)]
        public void APanelThatNamesOtherConnectionPointsDoesNotResolve(string start, string end)
        {
            var configuration = StructuralHeaderFixtures.Reference();
            configuration.BracingPanels[3].StartConnectionPointId = start;
            configuration.BracingPanels[3].EndConnectionPointId = end;

            Assert.Contains(Reasons(configuration), reason => reason.Contains("puntos de conexión"));
        }

        [Fact]
        public void AFormedCabeceraIsNotResolvedByTheStructuralResolver()
        {
            var formed = new RackFrameConfigurationFactory(Catalog)
                .Build(RackFrameTemplateCatalog.Default, TestCatalogIds.Profiles.Posts.Standard, 132.0, 42.0);

            Assert.Contains(Reasons(formed), reason => reason.Contains("no es estructural"));
        }

        // ---- INV-19: the reinforced post ----------------------------------------------------------------------

        private static RackFrameConfiguration Reinforced(double leftHeight, double rightHeight = 0.0)
        {
            var configuration = StructuralHeaderFixtures.Reference();
            configuration.LeftPost.HasReinforcement = leftHeight != 0.0;
            configuration.LeftPost.ReinforcementHeight = leftHeight;
            configuration.RightPost.HasReinforcement = rightHeight != 0.0;
            configuration.RightPost.ReinforcementHeight = rightHeight;
            return configuration;
        }

        [Fact]
        public void TheReinforcementIsASecondChannelMirroredAgainstItsPostWithTheFlangesMeeting()
        {
            var catalog = Catalog;
            var flange = Row(catalog, Post, "FIN_PATIN", Lateral);

            var model = Model(Reinforced(60.0), catalog);
            var posts = model.Lateral.Where(instance => instance.Role == HeaderBlockRole.Post).ToList();

            Assert.Equal(3, posts.Count);
            var reinforcement = posts[2];
            Assert.Equal(Post, reinforcement.PieceId); // by default the reinforcement is the post itself
            Near(2.0 * flange.X, reinforcement.Insertion.X);
            Near(0.0, reinforcement.Insertion.Y);
            Assert.True(reinforcement.MirroredX);      // the left post is not mirrored, so its reinforcement is
            Assert.Equal(60.0, reinforcement.DynamicParameters[Longitud]);

            Assert.Equal("POSTE_CPS_3_X_5.21_TROQUEL_REDONDO", model.Posts[0].ReinforcementId);
            Assert.Equal(60.0, model.Posts[0].ReinforcementHeight);
            Assert.Null(model.Posts[1].ReinforcementId);
        }

        [Fact]
        public void InsideTheReinforcedZoneThePlateSitsOnTheFlatFaceAndAboveItOnTheWeb()
        {
            var catalog = Catalog;
            var flange = Row(catalog, Post, "FIN_PATIN", Lateral);
            var web = Row(catalog, Post, "FIN_ALMA", Lateral);
            var hole = Row(catalog, PlateM, "TROQUEL_CELOSIA_1", Lateral);

            var model = Model(Reinforced(60.0), catalog);

            foreach (var elevation in new[] { 8.0, 52.0 }) // 52 + 5 = 57 <= 60: still entirely covered
            {
                var plate = PlateAt(model, PostSide.Left, elevation);
                Assert.True(plate.OnReinforcement);
                Near(2.0 * flange.X, plate.Origin.X);
                Near(2.0 * flange.X + hole.X, plate.FirstHole.X);
            }

            foreach (var elevation in new[] { 96.0, 110.0, 126.0 })
            {
                var plate = PlateAt(model, PostSide.Left, elevation);
                Assert.False(plate.OnReinforcement);
                Near(web.X, plate.Origin.X);
            }

            // The right post is not reinforced: none of its plates moves.
            Assert.All(model.Plates.Where(plate => plate.Side == PostSide.Right), plate => Assert.False(plate.OnReinforcement));
            // The reference of the Proposal: the hole 7.32 in from the outer face of the 3 in post.
            Assert.Equal(7.32, PlateAt(model, PostSide.Left, 8.0).FirstHole.X, 9);
        }

        [Fact]
        public void TheMembersOfAReinforcedLevelAreShorterAndTheBomCountsThemApart()
        {
            var catalog = Catalog;
            var model = Model(Reinforced(60.0), catalog);
            var travesanos = model.Members.Where(member => member.Kind == StructuralMemberKind.Travesano).ToList();

            Assert.Equal(29.996, travesanos[0].HoleDistance, 3); // 37.316 - 7.32
            Assert.Equal(29.996, travesanos[1].HoleDistance, 3);
            Assert.Equal(32.632, travesanos[2].HoleDistance, 3);

            var bom = StructuralCabeceraBom.Build(model, catalog);
            var reinforcement = bom.Lines.Single(line => line.Category == BomBuilder.Reinforcement);
            Assert.Equal(Post, reinforcement.ProfileId);
            Assert.Equal(60.0, reinforcement.Length);
            Assert.Equal(1, reinforcement.Quantity);
            Assert.Equal(new[] { 2, 3 }, bom.Lines.Where(line => line.Category == BomBuilder.Horizontal).OrderBy(line => line.Length).Select(line => line.Quantity));
        }

        [Fact]
        public void APlateThatStraddlesTheEndOfTheReinforcementIsRefusedWithTheWordsOfTheOwner()
        {
            // The plate at 52 in runs to 57 in; a reinforcement that ends at 55 in cuts it in two.
            var reasons = Reasons(Reinforced(55.0));

            Assert.Contains(reasons, reason => reason.Contains("modifica la altura del refuerzo o el claro entre placas M"));
            Assert.Equal("modifica la altura del refuerzo o el claro entre placas M", StructuralCabeceraResolver.StraddlingPlateAdvice);
        }

        [Fact]
        public void AReinforcementWithoutHeightIsNoReinforcementAndATallerOneStopsAtThePostTop()
        {
            var catalog = Catalog;

            var none = StructuralHeaderFixtures.Reference();
            none.LeftPost.HasReinforcement = true;
            none.LeftPost.ReinforcementHeight = 0.0;
            var withoutHeight = Model(none, catalog);
            Assert.Equal(2, withoutHeight.Lateral.Count(instance => instance.Role == HeaderBlockRole.Post));
            Assert.DoesNotContain(StructuralCabeceraBom.Build(withoutHeight, catalog).Lines, line => line.Category == BomBuilder.Reinforcement);

            var taller = Model(Reinforced(200.0, 200.0), catalog);
            Assert.All(taller.Plates, plate => Assert.True(plate.OnReinforcement));
            Assert.All(taller.Posts, post => Assert.Equal(132.0, post.ReinforcementHeight));
            Assert.Equal(2, StructuralCabeceraBom.Build(taller, catalog).Lines.Single(line => line.Category == BomBuilder.Reinforcement).Quantity);
            Assert.Equal(132.0, StructuralCabeceraBom.Build(taller, catalog).Lines.Single(line => line.Category == BomBuilder.Reinforcement).Length);
        }

        [Theory]
        [InlineData("LATERAL")]
        [InlineData("PLANTA")]
        public void TheFlangeEndIsRequiredOnlyWhenThereIsAReinforcement(string view)
        {
            var catalog = WithoutRow(Post, "FIN_PATIN", view);

            Assert.NotNull(Model(StructuralHeaderFixtures.Reference(), catalog));
            Assert.Contains(Reasons(Reinforced(60.0), catalog), reason => reason.Contains("FIN_PATIN") && reason.Contains(view));
        }

        // ---- INV-20 and INV-26: the PLANTA --------------------------------------------------------------------

        private static List<HeaderBlockInstance> PlantaMembers(StructuralCabeceraModel model)
            => model.Planta.Where(instance => instance.Role == HeaderBlockRole.Horizontal || instance.Role == HeaderBlockRole.Diagonal).ToList();

        [Fact]
        public void ThePlantaDrawsOneMemberPerSideAndSpanWithItsProjectedLength()
        {
            var catalog = Catalog;
            var thickness = catalog.LatticePlates.Single().Thickness;
            var model = Model(StructuralHeaderFixtures.Reference(), catalog);

            Assert.All(model.Planta, instance => Assert.Equal(Planta, instance.View));
            Assert.Equal(2, model.Planta.Count(instance => instance.Role == HeaderBlockRole.Post));
            Assert.Equal(2, model.Planta.Count(instance => instance.Role == HeaderBlockRole.BasePlate));
            Assert.Equal(2, model.Planta.Count(instance => instance.Role == HeaderBlockRole.LatticePlate));
            Assert.All(
                model.Planta.Where(instance => instance.Role != HeaderBlockRole.Horizontal && instance.Role != HeaderBlockRole.Diagonal),
                instance => Assert.Empty(instance.DynamicParameters));

            var members = PlantaMembers(model);
            Assert.Equal(2, members.Count);

            // Side A (+Y): the five travesaños share one span and collapse into one instance, not mirrored.
            var sideA = members[0];
            Assert.Equal(HeaderBlockRole.Horizontal, sideA.Role);
            Assert.False(sideA.MirroredY);
            Near(thickness / 2.0, sideA.ConnectionAnchor.Y);
            Near(4.684, sideA.ConnectionAnchor.X);
            Assert.Equal(32.632, sideA.DynamicParameters[Longitud], 3);

            // Side B (-Y): the two diagonals share that span too, and are drawn by their PROJECTION, mirrored in Y.
            var sideB = members[1];
            Assert.Equal(HeaderBlockRole.Diagonal, sideB.Role);
            Assert.True(sideB.MirroredY);
            Near(-thickness / 2.0, sideB.ConnectionAnchor.Y);
            Assert.Equal(32.632, sideB.DynamicParameters[Longitud], 3);
        }

        [Fact]
        public void ATravesanoAndADiagonalOnTheSameSideWithTheSameSpanAreOneInstance()
        {
            var configuration = StructuralHeaderFixtures.Reference();
            foreach (var panel in configuration.BracingPanels)
            {
                panel.MountingFace = FrameSide.Front;
            }

            var members = PlantaMembers(Model(configuration));

            var only = Assert.Single(members);
            Assert.Equal(HeaderBlockRole.Horizontal, only.Role);
            Assert.False(only.MirroredY);
        }

        [Fact]
        public void BothSidesDrawTheSameSpanOnEachFaceOfThePlate()
        {
            var configuration = StructuralHeaderFixtures.Reference();
            foreach (var horizontal in configuration.Horizontals)
            {
                horizontal.MountingFace = FrameSide.Both;
            }

            var members = PlantaMembers(Model(configuration));

            Assert.Equal(new[] { false, true }, members.Select(instance => instance.MirroredY));
            Assert.All(members, instance => Assert.Equal(HeaderBlockRole.Horizontal, instance.Role));
        }

        [Fact]
        public void APartialReinforcementGivesThePlantaASecondSpanAndASecondPlatePosition()
        {
            var catalog = Catalog;
            var flange = Row(catalog, Post, "FIN_PATIN", Planta);
            var model = Model(Reinforced(60.0), catalog);

            // Side A: the two reinforced levels (from 7.32) and the three plain ones (from 4.684).
            var sideA = PlantaMembers(model).Where(instance => !instance.MirroredY).ToList();
            Assert.Equal(new[] { 4.684, 7.32 }, sideA.Select(instance => Math.Round(instance.ConnectionAnchor.X, 3)));
            Assert.Equal(new[] { 32.632, 29.996 }, sideA.Select(instance => Math.Round(instance.DynamicParameters[Longitud], 3)));

            // Side B: both diagonals have one end on a reinforced plate, so they share the shorter span.
            var sideB = Assert.Single(PlantaMembers(model).Where(instance => instance.MirroredY));
            Assert.Equal(29.996, sideB.DynamicParameters[Longitud], 3);

            // The left post shows two lattice plates (on the web and on the flat face) and its reinforcement.
            var leftPlates = model.Planta.Where(instance => instance.Role == HeaderBlockRole.LatticePlate && !instance.MirroredX).ToList();
            Assert.Equal(new[] { 0.184, 2.82 }, leftPlates.Select(instance => Math.Round(instance.Insertion.X, 3)));
            var reinforcement = model.Planta.Where(instance => instance.Role == HeaderBlockRole.Post).ElementAt(1);
            Near(2.0 * flange.X, reinforcement.Insertion.X);
            Assert.True(reinforcement.MirroredX);
        }

        [Fact]
        public void APlantaHoleThatDoesNotShareTheXOfTheLateralHolesIsAFailure()
        {
            var catalog = With(Catalog, copy => copy.ConnectionLayout = copy.ConnectionLayout
                .Select(row => row.PieceId == PlateM && row.ConnectionPointId == "TROQUEL_CELOSIA" && row.View == Planta
                    ? new ConnectionLayoutEntry { PieceId = row.PieceId, ConnectionPointId = row.ConnectionPointId, View = row.View, LocalX = 4.0, LocalY = row.LocalY }
                    : row)
                .ToList());

            Assert.Contains(Reasons(StructuralHeaderFixtures.Reference(), catalog), reason => reason.Contains("PLANTA") && reason.Contains("TROQUEL_CELOSIA"));
        }

        // ---- INV-21: dynamic parameters ------------------------------------------------------------------------

        [Fact]
        public void EveryInstanceCarriesExactlyTheParametersTheManifestDeclaresForItsPieceAndView()
        {
            var catalog = Catalog;
            var model = Model(Reinforced(60.0), catalog);

            foreach (var instance in model.Lateral.Concat(model.Planta))
            {
                var expected = CatalogBlockParameters.ExpectedParameters(catalog, instance.PieceId, instance.View);
                // The case with 3 in posts keeps the block default for the optional base plate grip.
                if (instance.Role == HeaderBlockRole.BasePlate && instance.View == Planta) expected.Clear();
                Assert.True(
                    expected.SetEquals(instance.DynamicParameters.Keys),
                    instance.PieceId + " @ " + instance.View + ": lleva [" + string.Join(",", instance.DynamicParameters.Keys) + "], el manifiesto declara [" + string.Join(",", expected) + "]");
            }

            Assert.Equal(new[] { Longitud }, CatalogBlockParameters.ExpectedParameters(catalog, Post, Lateral));
            Assert.Empty(CatalogBlockParameters.ExpectedParameters(catalog, Post, Planta));
            Assert.Equal(new[] { Longitud }, CatalogBlockParameters.ExpectedParameters(catalog, Angle, Lateral));
            Assert.Equal(new[] { Longitud }, CatalogBlockParameters.ExpectedParameters(catalog, Angle, Planta));
            foreach (var view in new[] { Lateral, Planta, "FRONTAL" })
            {
                Assert.Empty(CatalogBlockParameters.ExpectedParameters(catalog, PlateM, view));
                if (view != Lateral) Assert.Equal(new[] { "PERALTE" }, CatalogBlockParameters.ExpectedParameters(catalog, BasePlate, view));
                else Assert.Empty(CatalogBlockParameters.ExpectedParameters(catalog, BasePlate, view));
            }
        }
    }
}
