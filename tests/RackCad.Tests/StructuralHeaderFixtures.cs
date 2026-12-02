using System.Globalization;
using RackCad.Application.Catalogs;
using RackCad.Domain.RackFrames;

namespace RackCad.Tests
{
    /// <summary>
    /// I-72 — the initial case of the structural bolted cabecera, built by hand so the tests that use it do not depend
    /// on the factory they may be testing: CPS 3" channel posts, welded base plates, «placa M» lattice plates and the
    /// 1-1/2" angle. The default is the reference frame of the frozen Proposal (132 × 42 in, plates at 8, 52, 96, 110
    /// and 126 in): travesaños on side A, diagonals on side B, no diagonal in the two closing panels.
    /// </summary>
    internal static class StructuralHeaderFixtures
    {
        internal const string Post = "POSTE_CPS_3_X_5.21_TROQUEL_REDONDO";
        internal const string Angle = "CELOSIA_ANGULO_1.5_X_1.5_3_16";
        internal const string FourInchPost = "POSTE_CPS_4_X_6.7_TROQUEL_REDONDO";
        internal const string TwoInchAngle = "CELOSIA_ANGULO_2_X_2_1_8";
        internal const string PlateM = "PLACA_CELOSIA_M";
        internal const string WeldedBasePlate = "PLACA_BASE_DE_CABECERA_SOLDADA_DE_PLACA_CALIBRE_3_8";

        internal const string DiagonalStartPoint = "TROQUEL_CELOSIA_2";
        internal const string DiagonalEndPoint = "TROQUEL_CELOSIA_1";

        internal static RackCatalog Catalog => JsonRackCatalogProvider.FromBaseDirectory().Load();

        internal static readonly double[] ReferenceElevations = { 8.0, 52.0, 96.0, 110.0, 126.0 };

        internal static RackFrameConfiguration Reference() => Build(132.0, 42.0, 3, ReferenceElevations);

        /// <param name="arrayCount">How many of the leading elevations belong to the regular array; the panels among
        /// them carry the diagonal, the closing panels above them do not.</param>
        internal static RackFrameConfiguration Build(double height, double depth, int arrayCount, params double[] elevations)
        {
            var configuration = new RackFrameConfiguration
            {
                Name = "Cabecera 1",
                Units = "in",
                Height = height,
                Depth = depth,
                Construction = FrameConstruction.StructuralBolted,
                CelosiaStartElevation = elevations.Length > 0 ? elevations[0] : 8.0,
                LeftPost = new PostAssembly { Side = PostSide.Left, PostCatalogId = Post, LatticePlateCatalogId = PlateM },
                RightPost = new PostAssembly { Side = PostSide.Right, PostCatalogId = Post, LatticePlateCatalogId = PlateM },
                LeftBasePlate = new BasePlatePlacement { PostSide = PostSide.Left, PlateCatalogId = WeldedBasePlate, ConnectionPointId = "MONTAJE_POSTE" },
                RightBasePlate = new BasePlatePlacement { PostSide = PostSide.Right, PlateCatalogId = WeldedBasePlate, ConnectionPointId = "MONTAJE_POSTE" }
            };

            for (var index = 0; index < elevations.Length; index++)
            {
                configuration.Horizontals.Add(new FrameHorizontal
                {
                    Id = "H" + (index + 1).ToString(CultureInfo.InvariantCulture),
                    Number = index + 1,
                    Elevation = elevations[index],
                    ProfileId = Angle,
                    Quantity = 1,
                    MountingFace = FrameSide.Front,
                    State = FrameComponentState.Standard,
                    IsStandard = true
                });
            }

            for (var index = 0; index < elevations.Length - 1; index++)
            {
                configuration.BracingPanels.Add(new BracingPanel
                {
                    PanelId = "P" + (index + 1).ToString(CultureInfo.InvariantCulture),
                    Number = index + 1,
                    LowerHorizontalId = "H" + (index + 1).ToString(CultureInfo.InvariantCulture),
                    UpperHorizontalId = "H" + (index + 2).ToString(CultureInfo.InvariantCulture),
                    Arrangement = index < arrayCount - 1 ? BracingPattern.SingleDiagonal : BracingPattern.NoBracing,
                    MountingFace = FrameSide.Back,
                    DiagonalProfileId = Angle,
                    DiagonalDirection = DiagonalDirection.AutoAlternating,
                    StartConnectionPointId = DiagonalStartPoint,
                    EndConnectionPointId = DiagonalEndPoint,
                    IsStandard = true
                });
            }

            return configuration;
        }
    }
}
