using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json;
using System.Text.Json.Nodes;
using RackCad.Application.Bom;
using RackCad.Application.Catalogs;
using RackCad.Application.ComputedParameters;
using RackCad.Application.Drawing;
using RackCad.Application.Geometry;
using RackCad.Application.Persistence;
using RackCad.Application.ProjectVariables;
using RackCad.Application.RackFrames;
using RackCad.Application.Systems.Dynamic;
using RackCad.Application.Systems.Selective;
using RackCad.Application.Systems.Shared;
using RackCad.Application.VentanaRackCad;
using RackCad.Domain.RackFrames;
using RackCad.Domain.Systems.Dynamic;
using RackCad.Domain.Systems.PushBack;
using RackCad.Domain.Systems.Selective;
using RackCad.Domain.Systems.Shared;
using Xunit;
using Outcome = RackCad.Application.Systems.Shared.RackAuthoredComparisonOutcome;

namespace RackCad.Tests
{
    /// <summary>
    /// I-72 A-13 — travesaños on the UPPER hole of the lattice plate: a horizontal of a structural bolted cabecera keeps
    /// its travesaño between the lower holes of its two plates, with its «Lado», and may carry another between the upper
    /// holes, with a side of its own («Troquel de arriba»: none, A, B or both). One to four pieces per horizontal.
    /// The obligations are A13-INV-01 to A13-INV-07: the resolved member, the two views, the BOM, the persistence (the
    /// datum is written only when present), the closed vocabulary of AUTH-13, the rules of the editor on the draft, and
    /// the travesaño that shares the side of a hole with a diagonal.
    /// </summary>
    public class StructuralUpperTravesanoTests
    {
        private const string Lateral = "LATERAL";
        private const string Planta = "PLANTA";
        private const string Longitud = "LONGITUD";
        private const string Member = "UpperMountingFace";

        private static readonly string Post = StructuralHeaderFixtures.Post;
        private static readonly string Angle = StructuralHeaderFixtures.Angle;
        private static readonly string PlateM = StructuralHeaderFixtures.PlateM;
        private static readonly string BasePlate = StructuralHeaderFixtures.WeldedBasePlate;

        private static RackCatalog Catalog => StructuralHeaderFixtures.Catalog;

        private static IReadOnlyList<StructuralHeaderTemplate> Templates => StructuralHeaderTemplateProvider.FromBaseDirectory().Load();

        private static Point2D Row(RackCatalog catalog, string piece, string point, string view)
        {
            var row = catalog.ConnectionLayout.Single(entry =>
                entry.PieceId == piece && entry.ConnectionPointId == point && entry.View == view);
            return new Point2D(row.LocalX, row.LocalY);
        }

        /// <summary>The reference frame of the Proposal with «Troquel de arriba» written on the horizontals named (0-based).</summary>
        private static RackFrameConfiguration Reference(FrameSide? upper, params int[] horizontals)
        {
            var configuration = StructuralHeaderFixtures.Reference();
            foreach (var index in horizontals)
            {
                configuration.Horizontals[index].UpperMountingFace = upper;
            }

            return configuration;
        }

        /// <summary>The reference frame with the same two sides on its five horizontals.</summary>
        private static RackFrameConfiguration Everywhere(FrameSide lower, FrameSide? upper)
        {
            var configuration = StructuralHeaderFixtures.Reference();
            foreach (var horizontal in configuration.Horizontals)
            {
                horizontal.MountingFace = lower;
                horizontal.UpperMountingFace = upper;
            }

            return configuration;
        }

        private static StructuralCabeceraModel Model(RackFrameConfiguration configuration, RackCatalog catalog = null)
        {
            var resolution = new StructuralCabeceraResolver().Resolve(configuration, catalog ?? Catalog);
            Assert.True(resolution.IsResolved, string.Join(" | ", resolution.Reasons));
            Assert.Empty(resolution.Reasons);
            return resolution.Model;
        }

        private static void Near(double expected, double actual) => Assert.Equal(expected, actual, 9);

        private static StructuralLatticePlate PlateAt(StructuralCabeceraModel model, PostSide side, double elevation)
            => model.Plates.Single(plate => plate.Side == side && Math.Abs(plate.Elevation - elevation) < 1e-9);

        private static List<StructuralMember> Travesanos(StructuralCabeceraModel model, string horizontalId = null)
            => model.Members
                .Where(member => member.Kind == StructuralMemberKind.Travesano && (horizontalId == null || member.SourceId == horizontalId))
                .ToList();

        private static List<HeaderBlockInstance> Drawn(IEnumerable<HeaderBlockInstance> view)
            => view.Where(instance => instance.Role == HeaderBlockRole.Horizontal || instance.Role == HeaderBlockRole.Diagonal).ToList();

        private static string[] Lines(BillOfMaterials bom)
            => bom.Lines.Select(line => FormattableString.Invariant($"{line.Category}|{line.ProfileId}|{line.Length:0.##}|{line.Quantity}")).ToArray();

        public static IEnumerable<object[]> Sides()
            => new[] { FrameSide.Front, FrameSide.Back, FrameSide.Both }.Select(side => new object[] { side });

        // ---- A13-INV-01: the member --------------------------------------------------------------------------

        [Theory]
        [MemberData(nameof(Sides))]
        public void AnUpperTravesanoGoesFromTheSecondHoleOfTheLeftPlateToTheSecondHoleOfTheRightPlate(FrameSide side)
        {
            var catalog = Catalog;
            var allowance = catalog.StructuralTrussProfiles.Single(entry => entry.Id == Angle).SobranteExtremo.Value;
            // «Arriba» is a fact of the catalog: the second hole of the plate M is above the first one.
            Assert.True(Row(catalog, PlateM, "TROQUEL_CELOSIA_2", Lateral).Y > Row(catalog, PlateM, "TROQUEL_CELOSIA_1", Lateral).Y);

            var model = Model(Reference(side, 1), catalog);

            Assert.Equal(6, Travesanos(model).Count);
            var own = Travesanos(model, "H2");
            Assert.Equal(new[] { false, true }, own.Select(member => member.AtUpperHole));
            var lower = own[0];
            var upper = own[1];

            // The travesaño of the lower holes is the one of always, with its own side.
            Assert.Equal(PlateAt(model, PostSide.Left, 52.0).FirstHole, lower.Start);
            Assert.Equal(PlateAt(model, PostSide.Right, 52.0).FirstHole, lower.End);
            Assert.Equal(FrameSide.Front, lower.Face);

            Assert.Equal(PlateAt(model, PostSide.Left, 52.0).SecondHole, upper.Start);
            Assert.Equal(PlateAt(model, PostSide.Right, 52.0).SecondHole, upper.End);
            Assert.True(upper.Start.Y > lower.Start.Y);
            Assert.Equal(side, upper.Face);
            Assert.Equal(Angle, upper.PieceId);
            Assert.Equal("H2", upper.SourceId);
            Near(upper.End.X - upper.Start.X, upper.HoleDistance);
            Near(lower.HoleDistance, upper.HoleDistance);
            Near(upper.HoleDistance + 2.0 * allowance, upper.CutLength);
            Assert.Equal(32.632, upper.HoleDistance, 3);
            Assert.Equal(34.132, upper.CutLength, 3);
            Assert.Equal(side == FrameSide.Both ? 2 : 1, upper.PhysicalCount);
        }

        [Fact]
        public void WithoutTheDatumTheResolvedModelIsTheOneOfBefore()
        {
            var model = Model(StructuralHeaderFixtures.Reference());

            Assert.All(model.Members, member => Assert.False(member.AtUpperHole));
            Assert.Equal(new[] { "H1", "H2", "H3", "H4", "H5", "P1", "P2" }, model.Members.Select(member => member.SourceId));
            Assert.Equal(7, Drawn(model.Lateral).Count);
            Assert.Equal(2, Drawn(model.Planta).Count);
        }

        [Fact]
        public void TheUpperTravesanoFollowsTheOneOfItsHorizontalAndTheDiagonalsStayLast()
        {
            var model = Model(Reference(FrameSide.Back, 0, 3));

            Assert.Equal(
                new[] { "H1", "H1+", "H2", "H3", "H4", "H4+", "H5", "P1", "P2" },
                model.Members.Select(member => member.SourceId + (member.AtUpperHole ? "+" : string.Empty)));
            Assert.All(model.Members.Where(member => member.Kind == StructuralMemberKind.Diagonal), member => Assert.False(member.AtUpperHole));
        }

        [Theory]
        [InlineData(FrameSide.Front, null, 1)]
        [InlineData(FrameSide.Back, null, 1)]
        [InlineData(FrameSide.Both, null, 2)]
        [InlineData(FrameSide.Front, FrameSide.Front, 2)]
        [InlineData(FrameSide.Front, FrameSide.Back, 2)]
        [InlineData(FrameSide.Both, FrameSide.Front, 3)]
        [InlineData(FrameSide.Back, FrameSide.Both, 3)]
        [InlineData(FrameSide.Both, FrameSide.Both, 4)]
        public void AHorizontalCarriesFromOneToFourTravesanosAndTheTwoFieldsAreFree(FrameSide lower, FrameSide? upper, int pieces)
        {
            var model = Model(Everywhere(lower, upper));

            foreach (var id in new[] { "H1", "H2", "H3", "H4", "H5" })
            {
                var own = Travesanos(model, id);
                Assert.Equal(upper.HasValue ? 2 : 1, own.Count);
                Assert.Equal(lower, own[0].Face);
                if (upper.HasValue)
                {
                    Assert.Equal(upper.Value, own[1].Face);
                }

                Assert.Equal(pieces, own.Sum(member => member.PhysicalCount));
            }
        }

        [Fact]
        public void TheUpperTravesanoIsOfTheProfileOfItsHorizontal()
        {
            var configuration = Reference(FrameSide.Front, 1);
            configuration.Horizontals[1].ProfileId = StructuralHeaderFixtures.TwoInchAngle;

            var model = Model(configuration);

            Assert.All(Travesanos(model, "H2"), member => Assert.Equal(StructuralHeaderFixtures.TwoInchAngle, member.PieceId));
            Assert.All(Travesanos(model, "H1"), member => Assert.Equal(Angle, member.PieceId));
        }

        [Fact]
        public void OnAReinforcedPostTheUpperTravesanoStartsAtTheUpperHoleOfThePlateOnTheReinforcement()
        {
            var configuration = Reference(FrameSide.Front, 0, 2);
            configuration.LeftPost.HasReinforcement = true;
            configuration.LeftPost.ReinforcementCatalogId = Post;
            configuration.LeftPost.ReinforcementHeight = 60.0;

            var model = Model(configuration);

            // H1 (8 in) sits on the reinforcement; H3 (96 in) on the web of the post. Each upper travesaño is as long as its lower one.
            Assert.True(PlateAt(model, PostSide.Left, 8.0).OnReinforcement);
            Assert.False(PlateAt(model, PostSide.Left, 96.0).OnReinforcement);
            foreach (var (id, elevation) in new[] { ("H1", 8.0), ("H3", 96.0) })
            {
                var own = Travesanos(model, id);
                Assert.Equal(PlateAt(model, PostSide.Left, elevation).SecondHole, own[1].Start);
                Assert.Equal(PlateAt(model, PostSide.Right, elevation).SecondHole, own[1].End);
                Near(own[0].HoleDistance, own[1].HoleDistance);
            }

            Assert.True(Travesanos(model, "H1")[1].HoleDistance < Travesanos(model, "H3")[1].HoleDistance);
        }

        // ---- A13-INV-02: the two views -----------------------------------------------------------------------

        [Theory]
        [MemberData(nameof(Sides))]
        public void TheLateralDrawsOneMoreInstanceAtTheUpperHoleWithTheBlockAndTheInsertionRuleOfTheLowerOne(FrameSide side)
        {
            var before = Model(StructuralHeaderFixtures.Reference());
            var model = Model(Reference(side, 1));

            // One instance more, whatever its side: sides A and B overlap in this view.
            Assert.Equal(5, before.Lateral.Count(instance => instance.Role == HeaderBlockRole.Horizontal));
            Assert.Equal(6, model.Lateral.Count(instance => instance.Role == HeaderBlockRole.Horizontal));
            Assert.Equal(before.Lateral.Count + 1, model.Lateral.Count);

            var drawn = Drawn(model.Lateral);
            Assert.Equal(model.Members.Count, drawn.Count);
            foreach (var (instance, member) in drawn.Zip(model.Members))
            {
                Assert.Equal(member.Start, instance.ConnectionAnchor);
                Near(member.HoleDistance, instance.DynamicParameters[Longitud]);
            }

            var lower = drawn[1];
            var upper = drawn[2];
            Assert.True(model.Members[2].AtUpperHole);
            Assert.Equal(HeaderBlockRole.Horizontal, upper.Role);
            Assert.Equal(PlateAt(model, PostSide.Left, 52.0).SecondHole, upper.ConnectionAnchor);
            Assert.Equal(lower.BlockName, upper.BlockName);
            Assert.Equal(lower.PieceId, upper.PieceId);
            Assert.Equal(Lateral, upper.View);
            Near(0.0, upper.RotationRadians);
            Assert.Equal(lower.MirroredX, upper.MirroredX);
            Assert.Equal(lower.MirroredY, upper.MirroredY);
            // Same insertion rule: the block sits as far from its hole as the one of the lower travesaño.
            Near(lower.Insertion.X - lower.ConnectionAnchor.X, upper.Insertion.X - upper.ConnectionAnchor.X);
            Near(lower.Insertion.Y - lower.ConnectionAnchor.Y, upper.Insertion.Y - upper.ConnectionAnchor.Y);
            Near(lower.DynamicParameters[Longitud], upper.DynamicParameters[Longitud]);
        }

        [Theory]
        [MemberData(nameof(Sides))]
        public void InPlantaAnUpperTravesanoOnASideThatAlreadyHasThatSpanAddsNoInstance(FrameSide side)
        {
            // The reference frame: travesaños on side A and diagonals on side B, all with the span between the two plates.
            var before = Drawn(Model(StructuralHeaderFixtures.Reference()).Planta);
            var after = Drawn(Model(Reference(side, 1)).Planta);

            Assert.Equal(2, before.Count);
            Assert.Equal(2, after.Count);
            Assert.Equal(before.Select(instance => instance.ConnectionAnchor), after.Select(instance => instance.ConnectionAnchor));
            Assert.Equal(before.Select(instance => instance.Insertion), after.Select(instance => instance.Insertion));
            Assert.Equal(before.Select(instance => instance.DynamicParameters[Longitud]), after.Select(instance => instance.DynamicParameters[Longitud]));
            // On side B the span was drawn for the diagonals; with a travesaño there it is drawn as a travesaño (Proposal §3.7).
            Assert.Equal(HeaderBlockRole.Diagonal, before[1].Role);
            Assert.Equal(side == FrameSide.Front ? HeaderBlockRole.Diagonal : HeaderBlockRole.Horizontal, after[1].Role);
        }

        [Theory]
        [InlineData(FrameSide.Front, 1)]
        [InlineData(FrameSide.Back, 2)]
        [InlineData(FrameSide.Both, 2)]
        public void InPlantaAnUpperTravesanoAddsAnInstanceOnlyOnTheSideThatHadNoneWithThatSpan(FrameSide side, int expected)
        {
            var catalog = Catalog;
            var thickness = catalog.LatticePlates.Single(plate => plate.Id == PlateM).Thickness;

            // No diagonal at all: only side A carries pieces, the five travesaños of the lower holes.
            RackFrameConfiguration Plain() => StructuralHeaderFixtures.Build(132.0, 42.0, 1, StructuralHeaderFixtures.ReferenceElevations);
            var plain = Plain();
            var configuration = Plain();
            configuration.Horizontals[1].UpperMountingFace = side;

            var before = Drawn(Model(plain, catalog).Planta);
            var after = Drawn(Model(configuration, catalog).Planta);

            var only = Assert.Single(before);
            Assert.False(only.MirroredY);
            Assert.Equal(expected, after.Count);
            Assert.Equal(only.Insertion, after[0].Insertion);
            if (expected == 2)
            {
                var added = after[1];
                Assert.Equal(HeaderBlockRole.Horizontal, added.Role);
                Assert.Equal(Planta, added.View);
                Assert.True(added.MirroredY);
                Near(-thickness / 2.0, added.ConnectionAnchor.Y);
                Near(only.ConnectionAnchor.X, added.ConnectionAnchor.X);
                Near(only.DynamicParameters[Longitud], added.DynamicParameters[Longitud]);
                Assert.Equal(only.BlockName, added.BlockName);
            }
        }

        // ---- A13-INV-03: the BOM -----------------------------------------------------------------------------

        [Theory]
        [InlineData(FrameSide.Front, null, 5)]
        [InlineData(FrameSide.Both, null, 10)]
        [InlineData(FrameSide.Front, FrameSide.Front, 10)]
        [InlineData(FrameSide.Front, FrameSide.Back, 10)]
        [InlineData(FrameSide.Back, FrameSide.Both, 15)]
        [InlineData(FrameSide.Both, FrameSide.Back, 15)]
        [InlineData(FrameSide.Both, FrameSide.Both, 20)]
        public void TheBomCountsOnePiecePerSideAndPerHoleUsed(FrameSide lower, FrameSide? upper, int travesanos)
        {
            var catalog = Catalog;
            var model = Model(Everywhere(lower, upper), catalog);

            var bom = StructuralCabeceraBom.Build(model, catalog);

            // Everything else is the bill of the reference frame; the travesaños share one cut length, so they are one line.
            Assert.Equal(
                new[]
                {
                    BomBuilder.Post + "|" + Post + "|132|2",
                    BomBuilder.BasePlate + "|" + BasePlate + "|0|2",
                    StructuralCabeceraBom.LatticePlate + "|" + PlateM + "|0|10",
                    BomBuilder.Horizontal + "|" + Angle + "|34.13|" + travesanos,
                    BomBuilder.Diagonal + "|" + Angle + "|53.12|2"
                },
                Lines(bom));
            // The drawing does not count sides: one instance per hole used.
            Assert.Equal(upper.HasValue ? 10 : 5, model.Lateral.Count(instance => instance.Role == HeaderBlockRole.Horizontal));
        }

        [Fact]
        public void OneHorizontalWithItsTwoFieldsOnBothSidesIsFourTravesanos()
        {
            var catalog = Catalog;
            var configuration = Reference(FrameSide.Both, 2);
            configuration.Horizontals[2].MountingFace = FrameSide.Both;

            var model = Model(configuration, catalog);

            Assert.Equal(4, Travesanos(model, "H3").Sum(member => member.PhysicalCount));
            // The four others keep their one piece: 4 + 4.
            Assert.Equal(8, StructuralCabeceraBom.Build(model, catalog).Lines.Single(line => line.Category == BomBuilder.Horizontal).Quantity);
            // And the lateral draws two of them on that plate: one per hole.
            var plate = PlateAt(model, PostSide.Left, 96.0);
            Assert.Equal(
                new[] { plate.FirstHole, plate.SecondHole },
                model.Lateral.Where(instance => instance.Role == HeaderBlockRole.Horizontal
                    && instance.ConnectionAnchor.Y >= plate.FirstHole.Y - 1e-9 && instance.ConnectionAnchor.Y <= plate.SecondHole.Y + 1e-9)
                    .Select(instance => instance.ConnectionAnchor));
        }

        // ---- A13-INV-04: the persistence ---------------------------------------------------------------------

        private static RackFrameConfiguration Formed()
        {
            var configuration = new RackFrameConfigurationFactory(Catalog)
                .Build(RackFrameTemplateCatalog.Default, TestCatalogIds.Profiles.Posts.Standard, 132.0, 42.0);
            configuration.Name = "Cabecera 2";
            return configuration;
        }

        private static readonly string[] HorizontalMembersOfBefore =
            { "Id", "Number", "Elevation", "ProfileId", "Quantity", "MountingFace", "State", "Notes", "IsStandard" };

        private static string[] MembersOf(JsonNode horizontal) => horizontal.AsObject().Select(pair => pair.Key).ToArray();

        [Fact]
        public void TheDatumIsNotWrittenWhenThereIsNoUpperTravesano()
        {
            var structural = StructuralHeaderFixtures.Reference();
            var formed = Formed();
            var bareFormed = new RackFrameProjectStore().Serialize(formed);
            var wrappedFormed = new RackProjectStore().Serialize(RackProject.ForSelective(formed));
            // A formed cabecera never writes it, even if the object in memory carried one.
            formed.Horizontals[0].UpperMountingFace = FrameSide.Both;

            var documents = new[]
            {
                new RackFrameProjectStore().Serialize(structural),
                new RackProjectStore().Serialize(RackProject.ForSelective(structural)),
                bareFormed,
                wrappedFormed,
                new RackFrameProjectStore().Serialize(formed),
                new RackProjectStore().Serialize(RackProject.ForSelective(formed))
            };

            Assert.All(documents, json => Assert.DoesNotContain(Member, json));
            // The horizontals of a document without the datum have exactly the members they had before A-13, in their order.
            foreach (var json in new[] { documents[0], documents[2], documents[4] })
            {
                var horizontals = JsonNode.Parse(json)["Horizontals"].AsArray();
                Assert.NotEmpty(horizontals);
                Assert.All(horizontals, horizontal => Assert.Equal(HorizontalMembersOfBefore, MembersOf(horizontal)));
            }

            Assert.Equal(documents[2], documents[4]);
            Assert.Equal(documents[3], documents[5]);
        }

        [Theory]
        [MemberData(nameof(Sides))]
        public void WithTheDatumTheCabeceraSurvivesItsOwnFileTheLooseEntryAndTheCopyInMemory(FrameSide side)
        {
            var configuration = Reference(side, 1);
            configuration.Horizontals[3].UpperMountingFace = FrameSide.Back;
            var expected = new FrameSide?[] { null, side, null, FrameSide.Back, null };

            // Its own file.
            var bare = new RackFrameProjectStore();
            var json = bare.Serialize(configuration);
            var horizontals = JsonNode.Parse(json)["Horizontals"].AsArray();
            Assert.Equal(HorizontalMembersOfBefore, MembersOf(horizontals[0]));
            Assert.Equal(
                new[] { "Id", "Number", "Elevation", "ProfileId", "Quantity", "MountingFace", Member, "State", "Notes", "IsStandard" },
                MembersOf(horizontals[1]));
            Assert.Equal(side.ToString(), horizontals[1][Member].GetValue<string>());
            var read = bare.DeserializeLoose(json);
            Assert.Equal(expected, read.Horizontals.Select(horizontal => horizontal.UpperMountingFace));
            Assert.Equal(json, bare.Serialize(read));

            // The loose-cabecera entry of the project.
            var project = new RackProjectStore();
            var wrapped = project.Serialize(RackProject.ForSelective(configuration));
            var loose = project.DeserializeLooseCabecera(wrapped);
            Assert.Equal(expected, loose.Header.Horizontals.Select(horizontal => horizontal.UpperMountingFace));
            Assert.Equal(wrapped, project.Serialize(loose));

            // The copy every editor shares.
            var copy = bare.DeepCopy(configuration);
            Assert.NotSame(configuration, copy);
            Assert.Equal(expected, copy.Horizontals.Select(horizontal => horizontal.UpperMountingFace));
            Assert.Equal(json, bare.Serialize(copy));

            // And the drawing of what was read is the drawing of what was written.
            Assert.Equal(Travesanos(Model(configuration)).Count, Travesanos(Model(read)).Count);
            Assert.Equal(7, Travesanos(Model(read)).Count);
        }

        private static SelectivePalletDesign StructuralRack(RackFrameConfiguration cabeceraOfTheSecondPost)
        {
            var design = StructuralSystemSchemaTests.Selective(StructuralSystemSchemaTests.Structural.RackDefault);
            design.PostCabeceras.Add(null);
            design.PostCabeceras.Add(cabeceraOfTheSecondPost);
            return design;
        }

        private static string RackJson(RackFrameConfiguration cabeceraOfTheSecondPost)
            => new SelectivePalletDesignStore().Serialize(
                SelectivePalletDesignDocument.From(StructuralRack(cabeceraOfTheSecondPost), I58F1Fixtures.Outer, "Selectivo 1"));

        [Fact]
        public void InsideAStructuralRackTheDatumSurvivesTheSaveOfTheRack()
        {
            var store = new SelectivePalletDesignStore();
            var json = RackJson(Reference(FrameSide.Both, 1));
            Assert.Contains(Member, json);

            var design = store.Deserialize(json).ToDomain();

            Assert.Equal(FrameConstruction.StructuralBolted, design.HeaderConstruction);
            Assert.Null(design.PostCabeceras[0]);
            var cabecera = design.PostCabeceras[1];
            Assert.Equal(FrameConstruction.StructuralBolted, cabecera.Construction);
            Assert.Equal(new FrameSide?[] { null, FrameSide.Both, null, null, null }, cabecera.Horizontals.Select(horizontal => horizontal.UpperMountingFace));
            Assert.Equal(json, store.Serialize(SelectivePalletDesignDocument.From(design, I58F1Fixtures.Outer, "Selectivo 1")));

            // Without the datum the same rack does not write the member at all.
            Assert.DoesNotContain(Member, RackJson(StructuralHeaderFixtures.Reference()));
        }

        [Theory]
        [InlineData(false)]
        [InlineData(true)]
        public void InsideAStructuralDinamicoOrPushBackTheDatumSurvivesTheSaveOfTheRack(bool pushBack)
        {
            var store = new RackProjectStore();

            // The cabecera of a line of a structural rack, as the two systems store it: the same document of a cabecera.
            string Json(FrameSide? upper)
            {
                if (pushBack)
                {
                    var design = new PushBackDesign
                    {
                        Structure = new DynamicRackDesign
                        {
                            Pallet = new PalletSpecification(42.0, 48.0, 60.0, 1000.0, "kg"),
                            PalletsDeep = 4,
                            LoadLevels = 3,
                            FirstLevelHeight = 6.0,
                            BeamDepth = 4.0,
                            HeaderConstruction = FrameConstruction.StructuralBolted
                        }
                    };
                    design.Structure.HeaderLineOverrides.Add(new DynamicHeaderLineOverride { PostIndex = 0, ModuleId = "M1", Header = Reference(upper, 1) });
                    return store.Serialize(RackProject.ForPushBack(design));
                }

                var catalog = JsonRackCatalogProvider.FromBaseDirectory().Load();
                var dynamic = DynamicFrontGeometryTests.Design();
                dynamic.PalletsDeep = 3;
                dynamic.HeaderConstruction = FrameConstruction.StructuralBolted;
                var resolver = new DynamicRackSystemResolver(catalog);
                var system = resolver.Resolve(dynamic).System;
                dynamic = resolver.Snapshot(system, dynamic.LoadLevels, dynamic.FirstLevelHeight, dynamic.BeamDepth, catalog.Defaults.Post);
                var module = dynamic.Modules.First(item => item.IsHeader);
                var header = Reference(upper, 1);
                header.Depth = module.Length;
                dynamic.HeaderLineOverrides.Add(new DynamicHeaderLineOverride { PostIndex = 0, ModuleId = module.ModuleId, Header = header });
                return store.Serialize(RackProject.ForDynamic(dynamic));
            }

            RackFrameConfiguration HeaderOf(RackProject project)
                => (pushBack ? project.PushBackDesign.Structure : project.DynamicDesign).HeaderLineOverrides.Single().Header;

            foreach (var side in new[] { FrameSide.Front, FrameSide.Back, FrameSide.Both })
            {
                var json = Json(side);
                Assert.Contains(Member, json);

                var read = store.Deserialize(json);

                var cabecera = HeaderOf(read);
                Assert.Equal(FrameConstruction.StructuralBolted, cabecera.Construction);
                Assert.Equal(new FrameSide?[] { null, side, null, null, null }, cabecera.Horizontals.Select(horizontal => horizontal.UpperMountingFace));

                // And the next save of the rack writes the same cabecera. Only the cabecera is compared: a Push Back made by hand
                // gets the data of its fronts on its first reads, which is not of this datum.
                var saved = store.Serialize(read);
                Assert.Contains(Member, saved);
                var cabeceras = new RackFrameProjectStore();
                Assert.Equal(cabeceras.Serialize(cabecera), cabeceras.Serialize(HeaderOf(store.Deserialize(saved))));
            }

            // Without the datum the same rack does not write the member at all.
            Assert.DoesNotContain(Member, Json(null));
        }

        [Fact]
        public void AFormedCabeceraDoesNotReadTheDatum()
        {
            var store = new RackFrameProjectStore();
            var written = store.Serialize(Formed());
            var clean = store.Serialize(store.Deserialize(written));
            var node = JsonNode.Parse(written).AsObject();
            node["Horizontals"][0][Member] = "Both";
            var tampered = node.ToJsonString();
            Assert.Contains(Member, tampered);

            foreach (var read in new[] { store.Deserialize(tampered), store.DeserializeLoose(tampered) })
            {
                Assert.Equal(FrameConstruction.Formed, read.Construction);
                Assert.All(read.Horizontals, horizontal => Assert.Null(horizontal.UpperMountingFace));
                Assert.Equal(clean, store.Serialize(read));
            }
        }

        // ---- A13-INV-05: the closed vocabulary of AUTH-13 ----------------------------------------------------

        private static string CabeceraJson(FrameSide? upper)
            => new RackProjectStore().Serialize(RackProject.ForSelective(Reference(upper, 1)));

        private static string Edit(string json, Action<JsonObject> change)
        {
            var root = JsonNode.Parse(json).AsObject();
            change(root);
            return root.ToJsonString(new JsonSerializerOptions { WriteIndented = true });
        }

        private static RackAuthoredComparisonResult<RackFrameConfiguration> CompareCabeceras(params string[] designs)
        {
            var siblings = designs
                .Select((design, index) => I58F1Fixtures.Sibling(RackEmbedDocument.KindCabecera, design, "handle-" + (char)('A' + index)))
                .ToArray();
            return RackAuthoredComparatorPorts.Cabecera().Compare(
                I58F1Oracles.ProductInput(I58F1Fixtures.Input(siblings), RackEmbedDocument.KindCabecera));
        }

        [Theory]
        [MemberData(nameof(Sides))]
        public void TwoEqualViewsWithTheDatumGiveOneValueThatKeepsIt(FrameSide side)
        {
            var result = CompareCabeceras(CabeceraJson(side), CabeceraJson(side));

            Assert.Equal(Outcome.Single, result.Outcome);
            Assert.Equal(FrameConstruction.StructuralBolted, result.Authored.Construction);
            Assert.Equal(new FrameSide?[] { null, side, null, null, null }, result.Authored.Horizontals.Select(horizontal => horizontal.UpperMountingFace));
        }

        [Theory]
        [InlineData(null, FrameSide.Front)]
        [InlineData(FrameSide.Front, null)]
        [InlineData(FrameSide.Front, FrameSide.Back)]
        [InlineData(FrameSide.Both, FrameSide.Front)]
        public void TwoViewsThatDifferOnlyInTheDatumAreDivergent(FrameSide? one, FrameSide? other)
        {
            var result = CompareCabeceras(CabeceraJson(one), CabeceraJson(other));

            Assert.Equal(Outcome.Divergent, result.Outcome);
            Assert.Null(result.Authored);
        }

        [Fact]
        public void TheClosedReaderTakesTheDatumAsANullableSideAndNothingElse()
        {
            var written = CabeceraJson(FrameSide.Both);
            string With(JsonNode value) => Edit(written, root => root["StructuralHeader"]["Horizontals"][1][Member] = value);

            // A null is the absence of the datum; a number is the side it names; anything else is not a side.
            var asNull = With(null);
            var asNumber = With(JsonValue.Create(1));
            var unknown = With(JsonValue.Create("Arriba"));
            var outOfRange = With(JsonValue.Create(7));
            var asObject = With(new JsonObject());

            Assert.Equal(Outcome.Single, CompareCabeceras(written, written).Outcome);
            var none = CompareCabeceras(asNull, asNull);
            Assert.Equal(Outcome.Single, none.Outcome);
            Assert.All(none.Authored.Horizontals, horizontal => Assert.Null(horizontal.UpperMountingFace));
            var back = CompareCabeceras(asNumber, asNumber);
            Assert.Equal(Outcome.Single, back.Outcome);
            Assert.Equal(FrameSide.Back, back.Authored.Horizontals[1].UpperMountingFace);

            foreach (var refused in new[] { unknown, outOfRange, asObject })
            {
                var result = CompareCabeceras(refused, refused);
                Assert.Equal(Outcome.Unreadable, result.Outcome);
                Assert.Null(result.Authored);
            }
        }

        private static ProjectVariableScanEntry RackEntry(string source, string design) => ProjectVariableScanProjection.Project(
            source,
            new RackEmbedDocument { Id = I58F1Fixtures.Outer, Kind = RackEmbedDocument.KindSelective, Name = "Selectivo 1", View = "frontal", Section = -1, Design = design },
            0);

        [Fact]
        public void TheViewsOfAStructuralRackAreComparedWithTheDatumOfTheCabeceraOfAPost()
        {
            var with = RackJson(Reference(FrameSide.Front, 1));
            var without = RackJson(StructuralHeaderFixtures.Reference());
            var other = RackJson(Reference(FrameSide.Back, 1));
            Assert.True(RackEntry("handle-A", with).AuthoredReadable);

            RackAuthoredComparisonResult<SelectivePalletDesignDocument> Compare(string one, string two)
                => RackAuthoredComparatorPorts.Selective().Compare(new SelectiveAuthoredComparisonInput(
                    I58F1Fixtures.Outer, new[] { RackEntry("handle-A", one), RackEntry("handle-B", two) }));

            var same = Compare(with, with);
            Assert.Equal(Outcome.Single, same.Outcome);
            Assert.Equal(FrameSide.Front, same.Authored.PostCabeceras[1].Horizontals[1].UpperMountingFace);
            Assert.Equal(Outcome.Divergent, Compare(with, without).Outcome);
            Assert.Equal(Outcome.Divergent, Compare(with, other).Outcome);
        }

        // ---- A13-INV-06: the rules of the editor, on the draft -------------------------------------------------

        private static RackFrameConfiguration Generated(double height = 132.0)
        {
            Assert.True(new RackFrameConfigurationFactory(Catalog).TryBuildStructural(Templates[0], height, 42.0, out var built, out var reason), reason);
            built.Name = "Cabecera 1";
            return built;
        }

        private static CabeceraDraftEditor Editor(RackFrameConfiguration opened = null, CabeceraDraftContext context = null)
            => new CabeceraDraftEditor(opened ?? Generated(), Catalog, RackFrameTemplateCatalog.All, context ?? CabeceraDraftContext.Standalone, Templates);

        private static List<string> Changes(CabeceraDraftEditor editor) => editor.Changes().Select(change => change.Line).ToList();

        private static FrameSide?[] Uppers(CabeceraDraftEditor editor) => editor.Horizontals.Select(horizontal => horizontal.UpperMountingFace).ToArray();

        [Fact]
        public void TheTemplateGivesNoUpperTravesano()
        {
            var editor = Editor();

            Assert.All(editor.Horizontals, horizontal => Assert.Null(horizontal.UpperMountingFace));
            Assert.DoesNotContain(Member, editor.Json);
            Assert.Empty(editor.Changes());
        }

        [Fact]
        public void TroquelDeArribaIsWrittenOnHorizontalsFreeOfLadoAndIsAChangeAgainstTheStandard()
        {
            var editor = Editor();

            Assert.True(editor.SetHorizontalUpperFace(new[] { 0, 1 }, FrameSide.Both).Applied);
            Assert.True(editor.SetHorizontalUpperFace(new[] { 2 }, FrameSide.Front).Applied);
            Assert.True(editor.SetHorizontalFace(new[] { 2 }, FrameSide.Back).Applied);

            Assert.Equal(new FrameSide?[] { FrameSide.Both, FrameSide.Both, FrameSide.Front, null, null }, Uppers(editor));
            // «Lado» and «Troquel de arriba» do not write on each other.
            Assert.Equal(
                new[] { FrameSide.Front, FrameSide.Front, FrameSide.Back, FrameSide.Front, FrameSide.Front },
                editor.Horizontals.Select(horizontal => horizontal.MountingFace));
            Assert.True(editor.HorizontalDiffers(0));
            Assert.True(editor.HorizontalDiffers(1));
            Assert.False(editor.HorizontalDiffers(3));
            var changes = Changes(editor);
            Assert.Contains("H1: troquel de arriba ninguno → ambos lados", changes);
            Assert.Contains("H2: troquel de arriba ninguno → ambos lados", changes);
            Assert.Contains("H3: troquel de arriba ninguno → lado A", changes);
            Assert.Contains("H3: lado A → lado B", changes);
            Assert.DoesNotContain(changes, line => line.StartsWith("H4:", StringComparison.Ordinal));

            // It is drawn and counted as written, with nothing to say in «Comprobación».
            Assert.Empty(editor.Notices());
            Assert.Null(editor.OutputBlockedReason);
            var resolution = LooseCabecera.Resolve(editor.Snapshot(), Catalog);
            Assert.True(resolution.IsResolved, string.Join(" | ", resolution.Reasons));
            Assert.Equal(8, Travesanos(resolution.Model).Count);
            Assert.Equal(2 + 2 + 1, Travesanos(resolution.Model).Where(member => member.AtUpperHole).Sum(member => member.PhysicalCount));

            // «Ninguno» takes it away, and a horizontal like the standard one stops being a change.
            Assert.True(editor.SetHorizontalUpperFace(new[] { 0 }, null).Applied);
            Assert.Null(editor.Horizontals[0].UpperMountingFace);
            Assert.False(editor.HorizontalDiffers(0));
            Assert.DoesNotContain(Changes(editor), line => line.StartsWith("H1:", StringComparison.Ordinal));

            // «Restaurar estándar…» of «Horizontales» takes the rest away.
            Assert.True(editor.Restore(new[] { CabeceraChangeCategory.Horizontals }).Applied);
            Assert.All(editor.Horizontals, horizontal => Assert.Null(horizontal.UpperMountingFace));
            Assert.Empty(editor.Changes());
            Assert.DoesNotContain(Member, editor.Json);
        }

        [Fact]
        public void TroquelDeArribaIsNotWrittenOnAFormedCabecera()
        {
            var formed = new RackFrameConfigurationFactory(Catalog)
                .Build(RackFrameTemplateCatalog.FindStandardOrDefault(), TestCatalogIds.Profiles.Posts.Standard, 132.0, 42.0);
            var editor = Editor(formed);
            var before = editor.Json;

            foreach (var side in new FrameSide?[] { FrameSide.Front, FrameSide.Back, FrameSide.Both, null })
            {
                var result = editor.SetHorizontalUpperFace(new[] { 0 }, side);
                Assert.False(result.Applied);
                Assert.Contains("troquel de arriba", result.Error);
            }

            Assert.Equal(before, editor.Json);
            Assert.All(editor.Horizontals, horizontal => Assert.Null(horizontal.UpperMountingFace));
        }

        [Fact]
        public void TroquelDeArribaNeedsAHorizontalAndChangesNothingWithoutOne()
        {
            var editor = Editor();
            var before = editor.Json;

            Assert.False(editor.SetHorizontalUpperFace(Array.Empty<int>(), FrameSide.Both).Applied);
            Assert.False(editor.SetHorizontalUpperFace(new[] { 9 }, FrameSide.Both).Applied);
            Assert.Equal(before, editor.Json);
        }

        [Fact]
        public void DuplicarArribaCopiesTheDatumLikeItCopiesLado()
        {
            var editor = Editor();
            Assert.True(editor.SetHorizontalUpperFace(new[] { 0 }, FrameSide.Both).Applied);
            Assert.True(editor.SetHorizontalFace(new[] { 0 }, FrameSide.Back).Applied);
            // H2 (52 in) leaves its place, so the copy of H1, one clear higher, fits there.
            Assert.True(editor.DeleteHorizontals(new[] { 1 }).Applied);
            Assert.Equal(new[] { 8.0, 96.0, 110.0, 126.0 }, editor.Horizontals.Select(horizontal => horizontal.Elevation));

            var result = editor.DuplicateAbove(0);

            Assert.True(result.Applied, result.Error);
            Assert.Equal(new[] { 8.0, 52.0, 96.0, 110.0, 126.0 }, editor.Horizontals.Select(horizontal => horizontal.Elevation));
            Assert.Equal(new FrameSide?[] { FrameSide.Both, FrameSide.Both, null, null, null }, Uppers(editor));
            Assert.Equal(FrameSide.Back, editor.Horizontals[1].MountingFace);
            Assert.Null(editor.OutputBlockedReason);
        }

        [Fact]
        public void TheRecalculationOfThePanelsKeepsTheDatumOfEachHorizontal()
        {
            var editor = Editor();
            Assert.True(editor.SetHorizontalUpperFace(new[] { 0 }, FrameSide.Front).Applied);
            Assert.True(editor.SetHorizontalUpperFace(new[] { 1 }, FrameSide.Both).Applied);

            var preview = editor.PreviewPanelLayout(40.0, null, out var layout);
            Assert.True(preview.Applied, preview.Error);
            var applied = editor.ApplyPanelLayout(layout);

            Assert.True(applied.Applied, applied.Error);
            // The horizontals moved (H2 went from 52 to 48 in) and each one kept what it carried.
            Assert.Equal(48.0, editor.Horizontals[1].Elevation);
            Assert.Equal(FrameSide.Front, editor.Horizontals[0].UpperMountingFace);
            Assert.Equal(FrameSide.Both, editor.Horizontals[1].UpperMountingFace);
            Assert.All(editor.Horizontals.Skip(2), horizontal => Assert.Null(horizontal.UpperMountingFace));
        }

        [Theory]
        [InlineData("alto")]
        [InlineData("inicio de la celosía")]
        [InlineData("tipo")]
        public void RegeneratingTakesTheDatumAwayAndTheLossesSayItFirst(string write)
        {
            var editor = Editor();
            Assert.True(editor.SetHorizontalUpperFace(new[] { 1 }, FrameSide.Both).Applied);
            const string line = "H2: troquel de arriba ninguno → ambos lados";

            IReadOnlyList<CabeceraChange> losses;
            CabeceraEdit result;
            switch (write)
            {
                case "alto":
                    losses = editor.RegenerationLossesForHeight(176.0);
                    result = editor.SetHeight(176.0);
                    break;
                case "inicio de la celosía":
                    losses = editor.RegenerationLossesForCelosiaStart(10.0);
                    result = editor.SetCelosiaStartElevation(10.0);
                    break;
                default:
                    losses = editor.RegenerationLossesForConstruction(FrameConstruction.Formed);
                    result = editor.SetConstruction(FrameConstruction.Formed);
                    break;
            }

            Assert.Contains(line, losses.Select(loss => loss.Line));
            Assert.True(result.Applied, result.Error);
            Assert.All(editor.Horizontals, horizontal => Assert.Null(horizontal.UpperMountingFace));
            Assert.DoesNotContain(Member, editor.Json);
        }

        [Fact]
        public void CantidadDistintaDeUnoSigueRechazadaYDiceDondeSePonenMasTravesanos()
        {
            var editor = Editor();
            Assert.True(editor.SetHorizontalUpperFace(new[] { 0 }, FrameSide.Both).Applied);
            var before = editor.Json;

            var result = editor.SetHorizontalQuantity(new[] { 0 }, 2);

            Assert.False(result.Applied);
            Assert.Contains("«Lado»", result.Error);
            Assert.Contains("«Troquel de arriba»", result.Error);
            Assert.Equal(before, editor.Json);
            Assert.All(editor.Horizontals, horizontal => Assert.Equal(1, horizontal.Quantity));

            // And the resolver still refuses a document that brings one.
            var configuration = Reference(FrameSide.Both, 0);
            configuration.Horizontals[0].Quantity = 2;
            var resolution = new StructuralCabeceraResolver().Resolve(configuration, Catalog);
            Assert.False(resolution.IsResolved);
            Assert.Contains(resolution.Reasons, reason => reason.Contains("cantidad distinta de 1"));
        }

        [Fact]
        public void InsideAStructuralRackTheCabeceraOfAPostTakesTheDatumToo()
        {
            var inside = new CabeceraDraftContext(true, LockedDepth: 42.0, DepthOrigin: "El fondo del rack.",
                RackConstruction: FrameConstruction.StructuralBolted);
            var editor = Editor(context: inside);

            Assert.True(editor.SetHorizontalUpperFace(new[] { 1 }, FrameSide.Front).Applied);

            Assert.Equal(FrameSide.Front, editor.Snapshot().Horizontals[1].UpperMountingFace);
            Assert.Contains("H2: troquel de arriba ninguno → lado A", Changes(editor));
            Assert.Null(editor.OutputBlockedReason);
        }

        // ---- The other operations of «Alzado» with the datum present: nothing the amendment names, the rule of «Lado» ----

        private static Dictionary<double, FrameSide?> UppersByElevation(CabeceraDraftEditor editor)
            => editor.Horizontals.ToDictionary(horizontal => horizontal.Elevation, horizontal => horizontal.UpperMountingFace);

        /// <summary>Every horizontal that was there keeps what it carried; a horizontal that was not there carries none.</summary>
        private static void KeptAndTheNewOnesWithout(Dictionary<double, FrameSide?> before, CabeceraDraftEditor editor, int added, int removed)
        {
            var after = UppersByElevation(editor);
            Assert.Equal(before.Count + added - removed, after.Count);
            Assert.Equal(added, after.Keys.Count(elevation => !before.ContainsKey(elevation)));
            Assert.Equal(removed, before.Keys.Count(elevation => !after.ContainsKey(elevation)));
            foreach (var pair in after)
            {
                Assert.Equal(before.TryGetValue(pair.Key, out var carried) ? carried : null, pair.Value);
            }
        }

        private static CabeceraDraftEditor WithAnUpperTravesanoOnEveryHorizontal()
        {
            var editor = Editor();
            Assert.Equal(new[] { 8.0, 52.0, 96.0, 110.0, 126.0 }, editor.Horizontals.Select(horizontal => horizontal.Elevation));
            Assert.True(editor.SetHorizontalUpperFace(new[] { 0, 3 }, FrameSide.Front).Applied);
            Assert.True(editor.SetHorizontalUpperFace(new[] { 1, 4 }, FrameSide.Back).Applied);
            Assert.True(editor.SetHorizontalUpperFace(new[] { 2 }, FrameSide.Both).Applied);
            return editor;
        }

        [Fact]
        public void EliminarTakesTheUpperTravesanoOfThatHorizontalAndLeavesTheOthers()
        {
            var editor = WithAnUpperTravesanoOnEveryHorizontal();
            var before = UppersByElevation(editor);

            var result = editor.DeleteHorizontals(new[] { 1 });

            Assert.True(result.Applied, result.Error);
            KeptAndTheNewOnesWithout(before, editor, added: 0, removed: 1);
            Assert.Equal(new FrameSide?[] { FrameSide.Front, FrameSide.Both, FrameSide.Front, FrameSide.Back }, Uppers(editor));
        }

        [Fact]
        public void CombinarTakesTheHorizontalBetweenWithItsUpperTravesanoAndLeavesTheOthers()
        {
            var editor = WithAnUpperTravesanoOnEveryHorizontal();
            var before = UppersByElevation(editor);

            var result = editor.CombineWithAbove(0);

            Assert.True(result.Applied, result.Error);
            KeptAndTheNewOnesWithout(before, editor, added: 0, removed: 1);
            Assert.DoesNotContain(52.0, editor.Horizontals.Select(horizontal => horizontal.Elevation));
            Assert.Equal(new FrameSide?[] { FrameSide.Front, FrameSide.Both, FrameSide.Front, FrameSide.Back }, Uppers(editor));
        }

        [Fact]
        public void DividirEnDosGivesAHorizontalWithoutUpperTravesanoAndLeavesTheOthers()
        {
            var editor = WithAnUpperTravesanoOnEveryHorizontal();
            var before = UppersByElevation(editor);

            var result = editor.SplitPanel(0);

            Assert.True(result.Applied, result.Error);
            KeptAndTheNewOnesWithout(before, editor, added: 1, removed: 0);
            Assert.InRange(editor.Horizontals[1].Elevation, 9.0, 51.0);
            Assert.Equal(new FrameSide?[] { FrameSide.Front, null, FrameSide.Back, FrameSide.Both, FrameSide.Front, FrameSide.Back }, Uppers(editor));
        }

        [Fact]
        public void AgregarPanelArribaGivesAHorizontalWithoutUpperTravesanoAndLeavesTheOthers()
        {
            var editor = WithAnUpperTravesanoOnEveryHorizontal();
            // The top horizontal leaves its place, so a new one fits under the top of the post.
            Assert.True(editor.DeleteHorizontals(new[] { 4 }).Applied);
            var before = UppersByElevation(editor);

            var result = editor.AddPanelOnTop(16.0);

            Assert.True(result.Applied, result.Error);
            KeptAndTheNewOnesWithout(before, editor, added: 1, removed: 0);
            Assert.Equal(126.0, editor.Horizontals[4].Elevation);
            Assert.Equal(new FrameSide?[] { FrameSide.Front, FrameSide.Back, FrameSide.Both, FrameSide.Front, null }, Uppers(editor));
        }

        // ---- A13-INV-07: the same side of the same hole as a diagonal ------------------------------------------

        [Fact]
        public void AnUpperTravesanoAndADiagonalOnTheSameSideOfTheSameHoleResolveWithNoReasonAndNoNotice()
        {
            var catalog = Catalog;
            // The diagonals of the reference frame are on side B and start at the upper hole of the RIGHT plate of H1 (P1) and of the
            // LEFT plate of H2 (P2). An upper travesaño on side B of those two horizontals shares that side of that hole with them.
            var configuration = Reference(FrameSide.Back, 0, 1);

            var resolution = new StructuralCabeceraResolver().Resolve(configuration, catalog);

            Assert.True(resolution.IsResolved, string.Join(" | ", resolution.Reasons));
            Assert.Empty(resolution.Reasons);
            var model = resolution.Model;
            var diagonals = model.Members.Where(member => member.Kind == StructuralMemberKind.Diagonal).ToList();
            var first = Travesanos(model, "H1").Single(member => member.AtUpperHole);
            var second = Travesanos(model, "H2").Single(member => member.AtUpperHole);
            Assert.Equal(first.End, diagonals[0].Start);
            Assert.Equal(first.Face, diagonals[0].Face);
            Assert.Equal(second.Start, diagonals[1].Start);
            Assert.Equal(second.Face, diagonals[1].Face);

            // Both are drawn and both are counted.
            Assert.Equal(7, model.Lateral.Count(instance => instance.Role == HeaderBlockRole.Horizontal));
            Assert.Equal(2, model.Lateral.Count(instance => instance.Role == HeaderBlockRole.Diagonal));
            var bom = StructuralCabeceraBom.Build(model, catalog);
            Assert.Equal(7, bom.Lines.Single(line => line.Category == BomBuilder.Horizontal).Quantity);
            Assert.Equal(2, bom.Lines.Single(line => line.Category == BomBuilder.Diagonal).Quantity);

            // And the editor has nothing to say about it.
            var editor = Editor();
            Assert.True(editor.SetHorizontalUpperFace(new[] { 0, 1 }, FrameSide.Back).Applied);
            Assert.All(editor.Panels.Take(2), panel => Assert.Equal(FrameSide.Back, panel.MountingFace));
            Assert.Empty(editor.Notices());
            Assert.Null(editor.OutputBlockedReason);
        }

        // ---- The cabecera of a post of a structural rack (the step A-13 adds to OV-12) -------------------------

        [Fact]
        public void TheLateralOfASystemDrawsItAndItsSummaryStillCountsHorizontals()
        {
            var catalog = Catalog;
            var standard = SystemCabecera.BuildStructural(catalog, Post, 132.0, 42.0);
            var custom = SystemCabecera.BuildStructural(catalog, Post, 132.0, 42.0);
            custom.Horizontals[1].UpperMountingFace = FrameSide.Front;
            var builder = new LateralHeaderLayoutBuilder();

            var before = builder.BuildForSystem(standard, LateralHeaderParametersFactory.FromConfiguration(standard), catalog);
            var after = builder.BuildForSystem(custom, LateralHeaderParametersFactory.FromConfiguration(custom), catalog);

            Assert.Equal(before.Instances.Count + 1, after.Instances.Count);
            Assert.Equal(
                before.Instances.Count(instance => instance.Role == HeaderBlockRole.Horizontal) + 1,
                after.Instances.Count(instance => instance.Role == HeaderBlockRole.Horizontal));
            Assert.Equal(standard.Horizontals.Count, before.HorizontalCount);
            Assert.Equal(before.HorizontalCount, after.HorizontalCount);
            Assert.Equal(before.DiagonalCount, after.DiagonalCount);
            Near(before.HorizontalLength, after.HorizontalLength);
        }

        [Fact]
        public void TheBomOfAStructuralRackCountsOneTravesanoMoreForTheCabeceraOfThatPost()
        {
            var catalog = Catalog;
            int TravesanosOf(RackFrameConfiguration cabeceraOfTheSecondPost)
            {
                var system = new SelectiveGeometryResolver().Resolve(StructuralRack(cabeceraOfTheSecondPost), catalog);
                Assert.Equal(FrameConstruction.StructuralBolted, system.HeaderConstruction);
                return SelectiveBomBuilder.Build(system, catalog).Lines
                    .Where(line => line.Category == BomBuilder.Horizontal)
                    .Sum(line => line.Quantity);
            }

            RackFrameConfiguration Custom(FrameSide? upper)
            {
                var cabecera = SystemCabecera.BuildStructural(catalog, Post, 200.0, 42.0);
                cabecera.Horizontals[1].UpperMountingFace = upper;
                return cabecera;
            }

            var without = TravesanosOf(Custom(null));

            Assert.True(without > 0);
            Assert.Equal(without + 1, TravesanosOf(Custom(FrameSide.Front)));
            Assert.Equal(without + 2, TravesanosOf(Custom(FrameSide.Both)));
        }
    }
}
