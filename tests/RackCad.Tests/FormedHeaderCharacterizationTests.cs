using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using RackCad.Application.Bom;
using RackCad.Application.Catalogs;
using RackCad.Application.Drawing;
using RackCad.Application.RackFrames;
using RackCad.Domain.RackFrames;
using Xunit;

namespace RackCad.Tests
{
    /// <summary>
    /// I-72 INV-01 — the FORMED cabecera does not change.
    ///
    /// I-72 adds a second construction (structural bolted) next to the formed one. The formed builders must keep
    /// producing exactly what they produce today: same lateral instances, same planta instances, same members and
    /// same BOM. These pins were captured on <c>93554bb7</c>, whose product code and shipped catalogs are those of
    /// <c>main</c> (<c>a0e12832</c>), BEFORE any I-72 product change.
    ///
    /// Each pin is the SHA-256 of a detailed signature: every block instance in production order (view, role, piece,
    /// block, insertion, anchor, rotation, mirrors and dynamic parameters), the layout totals, every physical member
    /// and every BOM line and component. A change in a coordinate, a length, a quantity, a face, an order or a
    /// description moves the pin.
    ///
    /// They are NOT re-pinned for convenience. A pin that moves is a formed cabecera that changed.
    /// </summary>
    public class FormedHeaderCharacterizationTests
    {
        private const string Post = TestCatalogIds.Profiles.Posts.Standard;

        private static RackCatalog ShippedCatalog => JsonRackCatalogProvider.FromBaseDirectory().Load();

        // ---- Corpus -------------------------------------------------------------------------------------------

        private sealed class Scenario
        {
            public Scenario(string name, Func<RackCatalog> catalog, Func<RackCatalog, RackFrameConfiguration> configuration)
            {
                Name = name;
                Catalog = catalog;
                Configuration = configuration;
            }

            public string Name { get; }
            public Func<RackCatalog> Catalog { get; }
            public Func<RackCatalog, RackFrameConfiguration> Configuration { get; }
        }

        private static RackFrameConfiguration FromTemplate(RackCatalog catalog, string templateId, double height, double depth)
        {
            var template = RackFrameTemplateCatalog.FindById(templateId)
                ?? throw new InvalidOperationException("Missing template " + templateId);
            return new RackFrameConfigurationFactory(catalog).Build(template, Post, height, depth);
        }

        private static RackFrameConfiguration Standard(RackCatalog catalog, double height)
            => FromTemplate(catalog, "STD-3P", height, 42.0);

        private static RackFrameConfiguration With(RackFrameConfiguration configuration, Action<RackFrameConfiguration> change)
        {
            change(configuration);
            return configuration;
        }

        private static void Reinforce(PostAssembly post, string catalogId, double height)
        {
            post.HasReinforcement = true;
            post.ReinforcementCatalogId = catalogId;
            post.ReinforcementHeight = height;
        }

        private static void Arrange(RackFrameConfiguration configuration, BracingPattern arrangement)
        {
            foreach (var panel in configuration.BracingPanels.Where(panel => panel.Arrangement != BracingPattern.NoBracing))
            {
                panel.Arrangement = arrangement;
            }
        }

        private static void Face(RackFrameConfiguration configuration, FrameSide face)
        {
            foreach (var horizontal in configuration.Horizontals)
            {
                horizontal.MountingFace = face;
            }

            foreach (var panel in configuration.BracingPanels)
            {
                panel.MountingFace = face;
            }
        }

        private static readonly IReadOnlyList<Scenario> Corpus = new List<Scenario>
        {
            // The standard template at several heights: no closing, one closing and two closings.
            new Scenario("estandar-96", () => ShippedCatalog, catalog => Standard(catalog, 96.0)),
            new Scenario("estandar-132", () => ShippedCatalog, catalog => Standard(catalog, 132.0)),
            new Scenario("estandar-180", () => ShippedCatalog, catalog => Standard(catalog, 180.0)),
            new Scenario("estandar-240", () => ShippedCatalog, catalog => Standard(catalog, 240.0)),
            new Scenario("compacta-96x36", () => ShippedCatalog, catalog => FromTemplate(catalog, "COMPACT-2P", 96.0, 36.0)),
            new Scenario("alta-x-180", () => ShippedCatalog, catalog => FromTemplate(catalog, "TALL-4P", 180.0, 42.0)),

            // Reinforcement on one side, on both (different heights) and taller than the post.
            new Scenario("refuerzo-izquierdo", () => ShippedCatalog, catalog => With(Standard(catalog, 132.0), configuration =>
                Reinforce(configuration.LeftPost, Post, 60.0))),
            new Scenario("refuerzo-ambos", () => ShippedCatalog, catalog => With(Standard(catalog, 180.0), configuration =>
            {
                Reinforce(configuration.LeftPost, Post, 60.0);
                Reinforce(configuration.RightPost, Post, 96.0);
            })),
            new Scenario("refuerzo-mas-alto-que-el-poste", () => ShippedCatalog, catalog => With(Standard(catalog, 132.0), configuration =>
                Reinforce(configuration.RightPost, Post, 200.0))),

            // Quantity 2 (double horizontal) at the bottom and in the middle.
            new Scenario("cantidad-2", () => ShippedCatalog, catalog => With(Standard(catalog, 132.0), configuration =>
            {
                configuration.Horizontals[0].Quantity = 2;
                configuration.Horizontals[2].Quantity = 2;
            })),

            // Arrangements.
            new Scenario("diagonal-doble", () => ShippedCatalog, catalog => With(Standard(catalog, 132.0), configuration =>
                Arrange(configuration, BracingPattern.DoubleDiagonal))),
            new Scenario("celosia-x", () => ShippedCatalog, catalog => With(Standard(catalog, 132.0), configuration =>
                Arrange(configuration, BracingPattern.XBracing))),
            new Scenario("celosia-k", () => ShippedCatalog, catalog => With(Standard(catalog, 132.0), configuration =>
                Arrange(configuration, BracingPattern.KBracing))),
            new Scenario("direcciones-y-sin-celosia", () => ShippedCatalog, catalog => With(Standard(catalog, 180.0), configuration =>
            {
                configuration.BracingPanels[0].DiagonalDirection = DiagonalDirection.UpLeft;
                configuration.BracingPanels[1].Arrangement = BracingPattern.NoBracing;
                configuration.BracingPanels[2].DiagonalDirection = DiagonalDirection.UpRight;
                configuration.BracingPanels[3].Arrangement = BracingPattern.Custom;
            })),

            // Mounting faces.
            new Scenario("cara-posterior", () => ShippedCatalog, catalog => With(Standard(catalog, 132.0), configuration =>
                Face(configuration, FrameSide.Back))),
            new Scenario("cara-ambas", () => ShippedCatalog, catalog => With(Standard(catalog, 132.0), configuration =>
                Face(configuration, FrameSide.Both))),

            // Design peraltes: the post peralte drives the planta; a plate override drives both views.
            new Scenario("peraltes", () => ShippedCatalog, catalog => With(Standard(catalog, 132.0), configuration =>
            {
                configuration.PostPeralte = 4.0;
                configuration.LeftBasePlate.PeralteOverride = 6.5;
            })),

            // Advanced celosía parameters with a double horizontal and a double diagonal that consume them.
            new Scenario("celosia-avanzada", () => ShippedCatalog, catalog => With(Standard(catalog, 132.0), configuration =>
            {
                configuration.DiagonalStartOffsetTroqueles = 3;
                configuration.DiagonalEndOffsetTroqueles = 1;
                configuration.DiagonalDoubleSpacingTroqueles = 2;
                configuration.HorizontalDoubleOffsetTroqueles = 2;
                configuration.Horizontals[1].Quantity = 2;
                configuration.BracingPanels[1].Arrangement = BracingPattern.DoubleDiagonal;
            })),

            // Elevations off the troquel grid: the lateral snaps them, the members do not.
            new Scenario("fuera-de-reticula", () => ShippedCatalog, catalog => With(Standard(catalog, 132.0), configuration =>
            {
                configuration.Horizontals[0].Elevation = 5.3;
                configuration.Horizontals[1].Elevation = 47.1;
                configuration.Horizontals[2].Elevation = 91.9;
            })),

            // A different post and plate on each side, with a third post as the right reinforcement.
            new Scenario("lados-distintos", TwoSidedCatalog, _ => TwoSidedConfiguration())
        };

        /// <summary>The shipped catalog has one post and one base plate, so per-side pieces need their own catalog.</summary>
        private static RackCatalog TwoSidedCatalog() => new RackCatalog
        {
            PostProfiles = new List<ProfileCatalogEntry>
            {
                new ProfileCatalogEntry { Id = "PO_A", Description = "Poste A", Width = 3.0 },
                new ProfileCatalogEntry { Id = "PO_B", Description = "Poste B", Width = 4.0 },
                new ProfileCatalogEntry { Id = "PO_C", Description = "Poste C", Width = 3.5 }
            },
            TrussProfiles = new List<ProfileCatalogEntry>
            {
                new ProfileCatalogEntry { Id = "TR", Description = "Travesano" }
            },
            BasePlates = new List<BasePlateCatalogEntry>
            {
                new BasePlateCatalogEntry { Id = "PL_A", Description = "Placa A", PeralteBase = 1.0, PeraltePorPeraltePoste = 1.0 },
                new BasePlateCatalogEntry { Id = "PL_B", Description = "Placa B", PeralteBase = 6.0, PeraltePorPeraltePoste = 0.0 }
            },
            ConnectionLayout = new List<ConnectionLayoutEntry>
            {
                Point("PL_A", "MONTAJE_POSTE", "LATERAL", 0.25, 0.5),
                Point("PL_B", "MONTAJE_POSTE", "LATERAL", 0.75, 0.375),
                Point("PO_A", "TROQUEL_CELOSIA", "LATERAL", 2.0, 4.0),
                Point("PO_B", "TROQUEL_CELOSIA", "LATERAL", 2.5, 3.0),
                Point("PO_C", "TROQUEL_CELOSIA", "LATERAL", 1.75, 4.0),
                Point("PO_A", "FIN_POSTE", "LATERAL", 3.0, 0.0),
                Point("PO_B", "FIN_POSTE", "LATERAL", 3.25, 0.0),
                Point("TR", "CELOSIA", "LATERAL", 0.75, 0.5),
                Point("PL_A", "MONTAJE_POSTE", "PLANTA", 0.5, 1.0),
                Point("PL_B", "MONTAJE_POSTE", "PLANTA", 0.625, 1.25),
                Point("PO_A", "TROQUEL_CELOSIA", "PLANTA", 2.0, 1.5),
                Point("TR", "CELOSIA", "PLANTA", 0.75, 0.25)
            },
            Blocks = new List<BlockCatalogEntry>
            {
                Block("PO_A", "LATERAL"), Block("PO_B", "LATERAL"), Block("PO_C", "LATERAL"),
                Block("PL_A", "LATERAL"), Block("PL_B", "LATERAL"), Block("TR", "LATERAL"),
                Block("PO_A", "PLANTA"), Block("PO_B", "PLANTA"), Block("PL_A", "PLANTA"),
                Block("PL_B", "PLANTA"), Block("TR", "PLANTA")
            }
        };

        private static ConnectionLayoutEntry Point(string piece, string point, string view, double x, double y)
            => new ConnectionLayoutEntry { PieceId = piece, ConnectionPointId = point, View = view, LocalX = x, LocalY = y };

        private static BlockCatalogEntry Block(string piece, string view)
            => new BlockCatalogEntry { PieceId = piece, View = view, BlockName = piece + "_" + view };

        private static RackFrameConfiguration TwoSidedConfiguration()
        {
            var configuration = new RackFrameConfiguration
            {
                Height = 144.0,
                Depth = 48.0,
                LeftPost = new PostAssembly { Side = PostSide.Left, PostCatalogId = "PO_A" },
                RightPost = new PostAssembly { Side = PostSide.Right, PostCatalogId = "PO_B" },
                LeftBasePlate = new BasePlatePlacement { PostSide = PostSide.Left, PlateCatalogId = "PL_A" },
                RightBasePlate = new BasePlatePlacement { PostSide = PostSide.Right, PlateCatalogId = "PL_B" }
            };
            Reinforce(configuration.RightPost, "PO_C", 72.0);

            var elevations = new[] { 4.0, 48.0, 92.0, 136.0 };
            for (var index = 0; index < elevations.Length; index++)
            {
                configuration.Horizontals.Add(new FrameHorizontal
                {
                    Id = "H" + (index + 1).ToString(CultureInfo.InvariantCulture),
                    Number = index + 1,
                    Elevation = elevations[index],
                    ProfileId = "TR",
                    Quantity = index == 0 ? 2 : 1,
                    MountingFace = index % 2 == 0 ? FrameSide.Front : FrameSide.Back
                });
            }

            var arrangements = new[] { BracingPattern.SingleDiagonal, BracingPattern.XBracing, BracingPattern.DoubleDiagonal };
            for (var index = 0; index < arrangements.Length; index++)
            {
                configuration.BracingPanels.Add(new BracingPanel
                {
                    PanelId = "P" + (index + 1).ToString(CultureInfo.InvariantCulture),
                    Number = index + 1,
                    LowerHorizontalId = "H" + (index + 1).ToString(CultureInfo.InvariantCulture),
                    UpperHorizontalId = "H" + (index + 2).ToString(CultureInfo.InvariantCulture),
                    Arrangement = arrangements[index],
                    MountingFace = index == 1 ? FrameSide.Both : FrameSide.Front,
                    DiagonalProfileId = "TR"
                });
            }

            return configuration;
        }

        // ---- Signature ----------------------------------------------------------------------------------------

        /// <summary>Invariant, fixed-precision number. "-0" is folded into "0": a sign on a rounded zero is noise.</summary>
        private static string N(double value, string format = "0.####")
        {
            var text = value.ToString(format, CultureInfo.InvariantCulture);
            return text == "-0" ? "0" : text;
        }

        /// <summary>A catalog text can span lines, and its line ending depends on the checkout; fold it.</summary>
        private static string T(string text)
            => (text ?? string.Empty).Replace("\r\n", "\n").Replace('\r', '\n');

        private static string Parameters(HeaderBlockInstance instance)
            => string.Join(",", instance.DynamicParameters
                .OrderBy(parameter => parameter.Key, StringComparer.Ordinal)
                .Select(parameter => parameter.Key + "=" + N(parameter.Value)));

        private static string Row(HeaderBlockInstance i)
            => string.Join("|",
                i.View, i.Role.ToString(), i.PieceId, i.BlockName,
                N(i.Insertion.X), N(i.Insertion.Y), N(i.ConnectionAnchor.X), N(i.ConnectionAnchor.Y),
                N(i.RotationRadians, "0.######"), i.MirroredX ? "1" : "0", i.MirroredY ? "1" : "0", Parameters(i));

        private static string End(FrameMemberEnd end)
            => end == null
                ? "-"
                : string.Join(",", end.Role.ToString(), end.PostSide.ToString(), N(end.HorizontalPositionRatio), N(end.Elevation), end.ConnectionPointId);

        private static string Row(FrameMember m)
            => string.Join("|",
                m.MemberType.ToString(), m.ProfileId, m.CatalogId, m.Quantity.ToString(CultureInfo.InvariantCulture),
                m.MountingFace.ToString(), m.Origin.ToString(), m.IsStandard ? "1" : "0", m.SourcePanelId,
                m.SourcePanelIndex.ToString(CultureInfo.InvariantCulture), N(m.Length), N(m.Angle, "0.######"), End(m.Start), End(m.End));

        private static string Row(BomLine line)
            => string.Join("|", line.Category, line.ProfileId, N(line.Length), line.Quantity.ToString(CultureInfo.InvariantCulture), T(line.Description));

        private static string Lateral(RackFrameConfiguration configuration, RackCatalog catalog)
        {
            var parameters = LateralHeaderParametersFactory.FromConfiguration(configuration);
            var layout = new LateralHeaderLayoutBuilder().Build(configuration, parameters, catalog);
            var text = new StringBuilder();
            foreach (var instance in layout.Instances)
            {
                text.Append(Row(instance)).Append('\n');
            }

            text.Append("totals|").Append(N(layout.HorizontalLength)).Append('|')
                .Append(layout.HorizontalCount.ToString(CultureInfo.InvariantCulture)).Append('|')
                .Append(layout.DiagonalCount.ToString(CultureInfo.InvariantCulture)).Append('|')
                .Append(N(layout.ClosingGap)).Append('\n');
            return text.ToString();
        }

        private static string Planta(RackFrameConfiguration configuration, RackCatalog catalog)
        {
            var text = new StringBuilder();
            foreach (var instance in new PlantaHeaderLayoutBuilder().Build(configuration, catalog))
            {
                text.Append(Row(instance)).Append('\n');
            }

            return text.ToString();
        }

        private static string Signature(Scenario scenario)
        {
            var catalog = scenario.Catalog();
            var configuration = scenario.Configuration(catalog);
            var text = new StringBuilder();

            text.Append("[lateral]\n").Append(Lateral(configuration, catalog));
            text.Append("[planta]\n").Append(Planta(configuration, catalog));

            new BracingPanelMemberBuilder().RefreshPhysicalModel(configuration);

            text.Append("[members]\n");
            foreach (var member in configuration.Members)
            {
                text.Append(Row(member)).Append('\n');
            }

            text.Append("[bom]\n");
            foreach (var line in BomBuilder.Build(configuration, catalog).Lines)
            {
                text.Append(Row(line)).Append('\n');
            }

            text.Append("[components]\n");
            foreach (var component in BomBuilder.Components(new[] { configuration }, catalog))
            {
                text.Append(string.Join("|", component.Category, component.ProfileId, N(component.Length),
                    component.Quantity.ToString(CultureInfo.InvariantCulture), T(component.Description),
                    component.Pieces.Count.ToString(CultureInfo.InvariantCulture))).Append('\n');
            }

            return text.ToString();
        }

        private static string Sha(string content)
            => Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(content)));

        // ---- Pins ---------------------------------------------------------------------------------------------

        // Captured on 93554bb7 (product code and shipped catalogs of main a0e12832). Do NOT regenerate: I-72 must
        // leave every one of them where it is.
        private static readonly IReadOnlyDictionary<string, string> Expected = new Dictionary<string, string>(StringComparer.Ordinal)
        {
            ["alta-x-180"] = "59A882EB61EEC955E10FA01B0460D2A54C503B5B135910B7B9F969F75A6F1388",
            ["cantidad-2"] = "C05F1B8EA4D061511751C735561A3CA4D9F3A991C50AC17DF0FAE034ED316ED7",
            ["cara-ambas"] = "2BAFF0E0661375A92DC63BCC22276A84A9B179F484404E6F687F19C2491959FE",
            ["cara-posterior"] = "3BBDA6898D6785481F6A166355D3BDB210CC5A6DAB092513BA2262A6A6B86BCC",
            ["celosia-avanzada"] = "6BCB49A905B3F33EDB613F16326D6A8F208AA3B2DB92E3C41F71EFD7D63C6AD4",
            // I-76: re-pinned because the Owner decided the shape of the K on 2026-12-13 («A: al centro del poste»): the lateral drew one
            // diagonal and the BOM counted four half diagonals to the center; both are now the two diagonals of BracingDiagonalGeometry.KBracing.
            ["celosia-k"] = "BB98FE1D8772375184E95B78EF856DA3F4B1BC849A06C0817735588EF900D47F",
            ["celosia-x"] = "07A52EB29ED1361983E9256C0BE8759E932C37935CE4AC2DFF25A195C39FA7E7",
            ["compacta-96x36"] = "15DF2A406D37B64066C84BD75AD3A701C8F0949C814916E8F369F3CC542BCEB1",
            ["diagonal-doble"] = "3BE4C506A2CC5975D28733C7CD7AB97CD3C91596043793A69BC331F46E099B0C",
            ["direcciones-y-sin-celosia"] = "04F620852070334C13C08B047A2C55355536B9A9C4392362624C70A6DB735E9C",
            ["estandar-132"] = "CCD77E487D006D8BA0E4774B4018F73D94A35A00875F58230D7CB345CCA0E0F4",
            ["estandar-180"] = "4D893CE3AE7DD5E436B8FFBC18347B4139D0941C37C35AF9FC307B188F60F844",
            ["estandar-240"] = "E91973D709FE73910054C53C61A6BA51011CEE92668E6E9EFFAB31CE209D0121",
            ["estandar-96"] = "D4193872C8F3536756A2BB99DD044D98AC8F39AC2B3D3DE8FEAE9EF1292082E7",
            ["fuera-de-reticula"] = "63A2D2B2ABBA3E8D2A2BF16426BF7567A1161281CF9EA267B15D12CFFCAF822B",
            ["lados-distintos"] = "6D942726CCBDA43047F1F5D81A4EF6D3B9010FE1AC3B124E30731A6AC6C0CB62",
            ["peraltes"] = "45E17E09568171B14D6EB8D78496A513C0181EA38EB12731AC0ADEC517821D59",
            ["refuerzo-ambos"] = "A27A1F623912FD9256A10ABDD47690BD900994E7491F26A66F1E3A71038DB537",
            ["refuerzo-izquierdo"] = "90665055D4C339FB4E5FB1BF592EC8571FD030041FCF2982C670D3F106413B52",
            ["refuerzo-mas-alto-que-el-poste"] = "EFD75645BA3C0ACBAEDF003B73DBBCB2D6F77FC8A442159C1AE8C962231239E5"
        };

        public static IEnumerable<object[]> ScenarioNames() => Corpus.Select(scenario => new object[] { scenario.Name });

        [Theory]
        [MemberData(nameof(ScenarioNames))]
        public void TheFormedCabeceraKeepsItsLateralPlantaMembersAndBom(string name)
        {
            var scenario = Corpus.Single(candidate => candidate.Name == name);
            var signature = Signature(scenario);
            var actual = Sha(signature);

            Assert.True(Expected.TryGetValue(name, out var expected), "No pin for scenario " + name + ": " + actual);
            Assert.True(expected == actual, name + " moved.\nexpected " + expected + "\nactual   " + actual + "\n" + signature);
        }

        [Fact]
        public void EveryScenarioHasAPinAndEveryPinHasAScenario()
        {
            Assert.Equal(
                Corpus.Select(scenario => scenario.Name).OrderBy(name => name, StringComparer.Ordinal),
                Expected.Keys.OrderBy(name => name, StringComparer.Ordinal));
            Assert.Equal(20, Corpus.Count);
        }

        /// <summary>
        /// The corpus must actually exercise what INV-01 names; a scenario that silently degraded to the plain
        /// standard frame would keep a pin green while covering nothing.
        /// </summary>
        [Fact]
        public void TheCorpusExercisesReinforcementsQuantitiesArrangementsFacesAndPerSidePieces()
        {
            var built = Corpus.Select(scenario =>
            {
                var catalog = scenario.Catalog();
                return scenario.Configuration(catalog);
            }).ToList();

            Assert.Contains(built, c => c.LeftPost.HasReinforcement && !c.RightPost.HasReinforcement);
            Assert.Contains(built, c => c.LeftPost.HasReinforcement && c.RightPost.HasReinforcement);
            Assert.Contains(built, c => c.Horizontals.Any(h => h.Quantity == 2));
            foreach (var arrangement in new[] { BracingPattern.NoBracing, BracingPattern.SingleDiagonal, BracingPattern.DoubleDiagonal, BracingPattern.XBracing, BracingPattern.KBracing, BracingPattern.Custom })
            {
                Assert.Contains(built, c => c.BracingPanels.Any(p => p.Arrangement == arrangement));
            }

            foreach (var face in new[] { FrameSide.Front, FrameSide.Back, FrameSide.Both })
            {
                Assert.Contains(built, c => c.BracingPanels.Any(p => p.MountingFace == face));
                Assert.Contains(built, c => c.Horizontals.Any(h => h.MountingFace == face));
            }

            Assert.Contains(built, c => c.LeftPost.PostCatalogId != c.RightPost.PostCatalogId
                && c.LeftBasePlate.PlateCatalogId != c.RightBasePlate.PlateCatalogId);
            Assert.True(built.Select(c => c.Height).Distinct().Count() >= 4);
        }

        /// <summary>Regenerating the physical model does not change what the two views draw.</summary>
        [Theory]
        [MemberData(nameof(ScenarioNames))]
        public void RefreshingThePhysicalModelDoesNotChangeTheViews(string name)
        {
            var scenario = Corpus.Single(candidate => candidate.Name == name);
            var catalog = scenario.Catalog();
            var configuration = scenario.Configuration(catalog);

            var lateralBefore = Lateral(configuration, catalog);
            var plantaBefore = Planta(configuration, catalog);
            new BracingPanelMemberBuilder().RefreshPhysicalModel(configuration);

            Assert.Equal(lateralBefore, Lateral(configuration, catalog));
            Assert.Equal(plantaBefore, Planta(configuration, catalog));
        }
    }
}
