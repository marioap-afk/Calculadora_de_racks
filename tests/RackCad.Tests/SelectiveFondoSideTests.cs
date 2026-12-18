using System.Collections.Generic;
using System.Linq;
using RackCad.Application.Catalogs;
using RackCad.Application.Drawing;
using RackCad.Application.Persistence;
using RackCad.Application.Systems.Selective;
using RackCad.Application.Systems.Shared;
using RackCad.Application.VentanaRackCad;
using RackCad.Application.Views.Policy;
using RackCad.Domain.RackFrames;
using RackCad.Domain.Systems.Selective;
using RackCad.Domain.Systems.Shared;
using Xunit;

namespace RackCad.Tests
{
    /// <summary>
    /// I-78 (ADR-0071): a fondo of a Selectivo has a frontal per side. The left one is the frontal every drawing had, with its bytes and its
    /// name; the right one shows the back face of the cabeceras, so a level with its larguero on one side only can be seen from both.
    /// </summary>
    public class SelectiveFondoSideTests
    {
        private const string Front = TestCatalogIds.Profiles.Beams.SelectiveThreeRivet;
        private const string Back = "LARGUERO_ESCALON_CON_ANGULO_3_REMACHES";
        private const string Round = "LARGUERO_ESCALON_TROQUEL_REDONDO"; // the larguero that bolts to a structural post
        private static readonly RackViewAddress Left0 = RackViewAddress.Fondo(0);
        private static readonly RackViewAddress Right0 = RackViewAddress.Fondo(0, RackFondoSide.Right);

        private static RackCatalog Catalog => JsonRackCatalogProvider.FromBaseDirectory().Load();

        // 2 frentes × 3 cells per fondo: N1 is the pallet on the floor; N3 carries «sides» and N2 both.
        private static SelectiveRackSystem Rack(SelectiveBeamSides sides, int fondos = 1, string backBeamId = null, bool structural = false)
        {
            var design = new SelectivePalletDesign
            {
                PostId = structural ? StructuralHeaderFixtures.Post : TestCatalogIds.Profiles.Posts.Standard,
                HeaderConstruction = structural ? FrameConstruction.StructuralBolted : FrameConstruction.Formed,
                PostPeralte = 3.0, PalletTolerance = 4.0, VerticalClearance = 6.0, PalletDepth = 48.0, DepthCount = fondos
            };
            for (var b = 0; b < 2; b++)
            {
                var bay = new SelectiveBayDesign();
                for (var l = 0; l < 3; l++)
                    bay.Levels.Add(new SelectiveCell
                    {
                        Pallet = new Tarima { Frente = 40, Alto = 60 }, PalletCount = 2, BeamId = structural ? Round : Front, BackBeamId = backBeamId, BeamPeralte = 4.0,
                        BeamSides = l == 2 ? sides : SelectiveBeamSides.Both
                    });
                design.Bays.Add(bay);
            }

            return new SelectiveGeometryResolver().Resolve(design, Catalog);
        }

        private static IReadOnlyList<HeaderBlockInstance> Frontal(SelectiveRackSystem system, RackViewAddress address)
            => new SelectiveFrontalBuilder().Build(SelectiveDepthLayout.FondoSystemView(system, address.Variant), Catalog);

        private static List<HeaderBlockInstance> Of(IEnumerable<HeaderBlockInstance> instances, HeaderBlockRole role) => instances.Where(i => i.Role == role).ToList();

        private static string[] Shape(IEnumerable<HeaderBlockInstance> instances) => instances
            .Select(i => i.Role + "|" + i.PieceId + "|" + i.BlockName + "|" + i.Insertion.X.ToString("0.####") + "|" + i.Insertion.Y.ToString("0.####") + "|"
                + string.Join(",", i.DynamicParameters.OrderBy(p => p.Key).Select(p => p.Key + "=" + p.Value.ToString("0.####")))).ToArray();

        // ------------------------------------------------------------------ what each side shows

        [Theory]
        [InlineData(SelectiveBeamSides.Front, 4, 2)]
        [InlineData(SelectiveBeamSides.Back, 2, 4)]
        [InlineData(SelectiveBeamSides.Both, 4, 4)]
        public void EachSide_ShowsTheLarguerosOfItsPosts(SelectiveBeamSides sides, int left, int right)
        {
            var system = Rack(sides);

            Assert.Equal(left, Of(Frontal(system, Left0), HeaderBlockRole.Beam).Count);
            Assert.Equal(right, Of(Frontal(system, Right0), HeaderBlockRole.Beam).Count);
            // The posts stand where they stood: the right side is a cut of the rack, not a mirror.
            Assert.Equal(Shape(Of(Frontal(system, Left0), HeaderBlockRole.Post)), Shape(Of(Frontal(system, Right0), HeaderBlockRole.Post)));
        }

        [Fact]
        public void TheRightSide_ShowsTheBackLargueroOfItsLevels()
        {
            var system = Rack(SelectiveBeamSides.Both, backBeamId: Back);

            Assert.All(Of(Frontal(system, Left0), HeaderBlockRole.Beam), beam => Assert.Equal(Front, beam.PieceId));
            Assert.All(Of(Frontal(system, Right0), HeaderBlockRole.Beam), beam => Assert.Equal(Back, beam.PieceId));
        }

        [Fact]
        public void TheLeftSide_IsTheFrontalOfAlways_AndBothAreEqualWithNothingOfOneSide()
        {
            var system = Rack(SelectiveBeamSides.Both, fondos: 2);
            for (var fondo = 0; fondo < 2; fondo++)
            {
                var always = Shape(new SelectiveFrontalBuilder().Build(SelectiveDepthLayout.FondoSystemView(system, fondo), Catalog));
                Assert.NotEmpty(always);
                Assert.Equal(always, Shape(Frontal(system, RackViewAddress.Fondo(fondo))));
                Assert.Equal(always, Shape(Frontal(system, RackViewAddress.Fondo(fondo, RackFondoSide.Right))));
            }
        }

        [Fact]
        public void TheRightSide_TakesTheBackPlateOfTheCabecera_AndTheBomDoesNotChange()
        {
            var system = Rack(SelectiveBeamSides.Front);
            var before = Shape(new SelectiveFrontalBuilder().BuildBackFace(SelectiveDepthLayout.FondoSystemView(system, 0), Catalog));
            system.PostCabeceras.Clear();
            system.PostCabeceras.Add(new RackFrameConfiguration
            {
                Height = system.Height,
                LeftBasePlate = new BasePlatePlacement { PostSide = PostSide.Left, PlateCatalogId = TestCatalogIds.BasePlates.Standard, PeralteOverride = 6.0 },
                RightBasePlate = new BasePlatePlacement { PostSide = PostSide.Right, PlateCatalogId = TestCatalogIds.BasePlates.Standard, PeralteOverride = 9.0 }
            });

            double Peralte(RackViewAddress address)
                => Of(Frontal(system, address), HeaderBlockRole.BasePlate).OrderBy(p => p.Insertion.X).First().DynamicParameters[SelectiveRackDefaults.PeralteParam];
            Assert.Equal(6.0, Peralte(Left0));
            Assert.Equal(9.0, Peralte(Right0));

            // What the BOM counts the back largueros from is not the drawing of the right side: it keeps its largueros.
            var counted = new SelectiveFrontalBuilder().BuildBackFace(SelectiveDepthLayout.FondoSystemView(system, 0), Catalog);
            Assert.Equal(before.Where(s => s.StartsWith("Beam", System.StringComparison.Ordinal)),
                Shape(counted).Where(s => s.StartsWith("Beam", System.StringComparison.Ordinal)));
        }

        [Fact]
        public void AStructuralRack_HasBothSides()
        {
            var system = Rack(SelectiveBeamSides.Both, structural: true);
            Assert.Equal(FrameConstruction.StructuralBolted, system.HeaderConstruction);
            Assert.Equal(Of(Frontal(system, Left0), HeaderBlockRole.Post).Count, Of(Frontal(system, Right0), HeaderBlockRole.Post).Count);
            Assert.NotEmpty(Of(Frontal(system, Right0), HeaderBlockRole.BasePlate));
        }

        [Fact]
        public void TheNameDrawnOverTheRightSide_SaysIt()
        {
            var system = Rack(SelectiveBeamSides.Front);
            system.DrawRackName = true;
            system.Name = "Fila 1";

            Assert.Contains(Frontal(system, Left0), i => i.Text == "Fila 1");
            Assert.Contains(Frontal(system, Right0), i => i.Text == "Fila 1 - lado derecho");
        }

        // RACKDUPLICAR copies the drawing of each view and renames the text it draws, without drawing it again: the one of the right side too.
        [Fact]
        public void TheCopyOfARack_TakesItsNameOverBothSides_AndNoOtherText()
        {
            var system = Rack(SelectiveBeamSides.Front);
            system.DrawRackName = true;
            system.Name = "Fila 1";
            string Drawn(RackViewAddress address) => Frontal(system, address).Single(i => i.Text?.StartsWith("Fila 1", System.StringComparison.Ordinal) == true).Text;

            Assert.Equal("Fila 2", RackViewBaseName.RenamedDrawnName(Drawn(Left0), "Fila 1", "Fila 2"));
            Assert.Equal("Fila 2 - lado derecho", RackViewBaseName.RenamedDrawnName(Drawn(Right0), "Fila 1", "Fila 2"));
            Assert.Null(RackViewBaseName.RenamedDrawnName("Fila 10", "Fila 1", "Fila 2"));
            Assert.Null(RackViewBaseName.RenamedDrawnName("1", "Fila 1", "Fila 2"));
        }

        [Fact]
        public void TheRightSide_IsSeenOneCabeceraBehindTheLeftOne()
        {
            var system = Rack(SelectiveBeamSides.Both, fondos: 2);
            var left = SelectiveViewFrameAdapter.Resolve(system, Catalog, RackViewAddress.Fondo(1)).Frame;
            var right = SelectiveViewFrameAdapter.Resolve(system, Catalog, RackViewAddress.Fondo(1, RackFondoSide.Right)).Frame;

            Assert.Equal(SelectiveDepthLayout.CabeceraDepthOfFondo(system, 1), right.PhysicalOrigin.Depth - left.PhysicalOrigin.Depth, 6);
            Assert.Equal((left.KMin, left.KMax, left.PhysicalOrigin.Run), (right.KMin, right.KMax, right.PhysicalOrigin.Run));
        }

        // ------------------------------------------------------------------ what the drawing keeps written

        [Fact]
        public void TheLeftSide_KeepsItsWrittenView_AndTheRightOneHasItsOwn()
        {
            var left = RackViewCodec.Encode(RackSystemKind.SelectiveRack, RackViewAddress.Fondo(1));
            var right = RackViewCodec.Encode(RackSystemKind.SelectiveRack, RackViewAddress.Fondo(1, RackFondoSide.Right));

            Assert.Equal(("selective", "frontal", 1), (left.Kind, left.View, left.Section));
            Assert.Equal(("selective", "frontal-derecha", 1), (right.Kind, right.View, right.Section));
            foreach (var syntax in new[] { left, right })
            {
                var read = RackViewCodec.Decode(syntax.Kind, syntax.View, syntax.Section);
                Assert.Equal(RackViewSyntaxDisposition.Canonical, read.Disposition);
                Assert.Equal(syntax.View, RackViewCodec.Encode(RackSystemKind.SelectiveRack, read.Address).View);
            }

            Assert.Equal(RackViewAddress.Fondo(0, RackFondoSide.Right), RackViewCodec.Decode("selective", "frontal-derecha", -1).Address);
            Assert.Equal(RackViewAddress.Fondo(2), RackViewCodec.Decode("selective", "otra", 2).Address); // an unknown view is still the left one
        }

        [Fact]
        public void TheTwoSides_AreTwoViews_OfOneFondo()
        {
            Assert.NotEqual(Left0, Right0);
            Assert.Equal(Right0, RackViewAddress.Fondo(0, RackFondoSide.Right));
            Assert.Equal(("Frontal/Fondo(0)", "Frontal/Fondo(0,Right)"), (Left0.ToString(), Right0.ToString()));

            var facts = new SelectiveViewAvailabilityFacts(1, new[] { 0 });
            RackViewAvailabilityStatus Status(RackViewAddress address)
            {
                var syntax = RackViewCodec.Encode(RackSystemKind.SelectiveRack, address);
                return RackViewAvailability.Evaluate(RackViewCodec.Decode(syntax.Kind, syntax.View, syntax.Section), facts).Status;
            }

            Assert.Equal(RackViewAvailabilityStatus.Available, Status(Right0));
            Assert.Equal(RackViewAvailabilityStatus.VariantNotPresent, Status(RackViewAddress.Fondo(1, RackFondoSide.Right))); // its fondo left
            Assert.True(RackViewExposure.IsExposed(RackSystemKind.SelectiveRack, Right0, RackViewProductOperation.Batch));
        }

        [Fact]
        public void TheRightSide_HasItsOwnName_AndTheLeftOneKeepsTheOneOfAlways()
        {
            Assert.Equal("S", RackViewBaseName.LinkedSelectiveFrontal("S", 0, 1));
            Assert.Equal("S - lado derecho", RackViewBaseName.LinkedSelectiveFrontal("S", 0, 1, RackFondoSide.Right));
            Assert.Equal("S - frente F2 - lado derecho", RackViewBaseName.LinkedSelectiveFrontal("S", 1, 2, RackFondoSide.Right));
            Assert.Null(RackViewBaseName.LinkedSelectiveFrontal(null, 1, 2, RackFondoSide.Right));

            var system = Rack(SelectiveBeamSides.Both);
            Assert.Equal(RackViewBaseName.SelectiveFrontal(system, null) + " - lado derecho", RackViewProductNames.Selective(system, Right0, null, null));
        }

        [Fact]
        public void TheListOfRacks_CountsTheRightSideAsOneMoreFrontal()
        {
            RackEmbedDocument Embed(string view, int section) => new RackEmbedDocument { Id = "id-1", Kind = RackEmbedDocument.KindSelective, View = view, Section = section, Name = "A" };
            var entry = Assert.Single(RackListBuilder.Build(new[] { Embed("frontal", 0), Embed("frontal-derecha", 0), Embed("planta", -1) }));
            Assert.Equal("frontal ×2, planta", entry.ViewsLabel);
        }

        [Fact]
        public void TheDoor_InsertsTheTwoSides_InTheOrderChosen()
        {
            var chosen = new[] { Right0, RackViewAddress.Fondo(1, RackFondoSide.Right), Left0, Right0 };
            Assert.Equal(new[] { Right0, Left0 }, SelectiveDoorInsertion.DrawableViews(chosen, Rack(SelectiveBeamSides.Front), Catalog));
        }
    }
}
