using System.Collections.Generic;

namespace RackCad.StructuralSections.Visor
{
    public enum PieceFamily
    {
        W = 0,
        Channel = 1,
        Angle = 2,
        HssRectangular = 3
    }

    public enum PieceDetail
    {
        Tabulated = 0,
        Simplified = 1
    }

    /// <summary>Where the piece is placed. The axes are the ones of the piece, written in the world.</summary>
    public sealed class PiecePlacement
    {
        public static readonly PiecePlacement World = new PiecePlacement(
            new WorldPoint(0, 0, 0), new WorldPoint(1, 0, 0), new WorldPoint(0, 1, 0), new WorldPoint(0, 0, 1));

        public PiecePlacement(WorldPoint origin, WorldPoint axisX, WorldPoint axisY, WorldPoint axisZ)
        {
            Origin = origin;
            AxisX = axisX;
            AxisY = axisY;
            AxisZ = axisZ;
        }

        public WorldPoint Origin { get; }

        public WorldPoint AxisX { get; }

        public WorldPoint AxisY { get; }

        public WorldPoint AxisZ { get; }
    }

    /// <summary>The numbers of an invented piece, in inches. Only the measures its family uses are filled in.</summary>
    public sealed record PieceSpec
    {
        public string Key { get; init; }

        /// <summary>What the page calls it.</summary>
        public string Title { get; init; }

        public PieceFamily Family { get; init; }

        public string Designation { get; init; }

        public PieceDetail Detail { get; init; }

        /// <summary>Overall depth (W, channel, tube) or long leg (angle).</summary>
        public double Height { get; init; }

        /// <summary>Flange width (W, channel), overall width (tube) or short leg (angle).</summary>
        public double Width { get; init; }

        /// <summary>Web (W, channel), nominal wall (tube) or leg thickness (angle).</summary>
        public double Thickness { get; init; }

        public double? FlangeThickness { get; init; }

        public double? KDesign { get; init; }

        public double? FlatHeight { get; init; }

        public double? FlatWidth { get; init; }

        public double? DesignWall { get; init; }

        public double? CentroidX { get; init; }

        public double? CentroidY { get; init; }

        public double Length { get; init; }

        public bool Mirrored { get; init; }

        public double RotationDegrees { get; init; }

        public PiecePlacement Placement { get; init; } = PiecePlacement.World;
    }

    /// <summary>The pieces fixed by the design of I-93, §2 and §6. All of them are invented: no weight, no catalogue and no client data.</summary>
    public static class Pieces
    {
        private static readonly PieceSpec Angle = new PieceSpec
        {
            Family = PieceFamily.Angle, Designation = "L_6X4", Detail = PieceDetail.Simplified,
            Height = 6, Width = 4, Thickness = 0.5, KDesign = 1, CentroidX = 1, CentroidY = 2, Length = 12
        };

        private static readonly PieceSpec Tube = new PieceSpec
        {
            Family = PieceFamily.HssRectangular, Designation = "HSS_8X4", Detail = PieceDetail.Tabulated,
            Height = 8, Width = 4, FlatHeight = 6, FlatWidth = 2, Thickness = 0.5, DesignWall = 0.465, Length = 24
        };

        /// <summary>The six pieces with a table, in order: case N is element N − 1.</summary>
        public static IReadOnlyList<PieceSpec> Cases { get; } = new[]
        {
            new PieceSpec
            {
                Key = "CASO-1", Title = "Caso 1 · Perfil W", Family = PieceFamily.W, Designation = "W_10X6", Detail = PieceDetail.Tabulated,
                Height = 10, Width = 6, Thickness = 0.5, FlangeThickness = 0.75, KDesign = 1.25, Length = 24
            },
            new PieceSpec
            {
                Key = "CASO-2", Title = "Caso 2 · Canal", Family = PieceFamily.Channel, Designation = "C_8X3", Detail = PieceDetail.Tabulated,
                Height = 8, Width = 3, Thickness = 0.25, FlangeThickness = 0.5, KDesign = 1, CentroidX = 0.9, Length = 18
            },
            Angle with { Key = "CASO-3", Title = "Caso 3 · Ángulo" },
            Tube with { Key = "CASO-4", Title = "Caso 4 · Tubo" },
            Angle with { Key = "CASO-5", Title = "Caso 5 · Ángulo espejado y girado", Mirrored = true, RotationDegrees = 90 },
            Angle with
            {
                Key = "CASO-6", Title = "Caso 6 · Ángulo colocado", Mirrored = true, RotationDegrees = 90,
                Placement = new PiecePlacement(
                    new WorldPoint(8, 16, 32), new WorldPoint(0, 1, 0), new WorldPoint(0, 0, 1), new WorldPoint(1, 0, 0))
            }
        };

        /// <summary>The tube of case 4 with its nominal wall set to 0.465. It exists to be compared with a table that is not its own.</summary>
        public static PieceSpec Control { get; } =
            Tube with { Key = "CONTROL-1", Title = "Control · Tubo de pared 0.465", Designation = "HSS_8X4_CONTROL", Thickness = 0.465 };

        /// <summary>Sharp 4 × 4 tube, only for tests: two of its corners coincide in the isometric and are 6.9282 in apart in 3D.</summary>
        public static PieceSpec SharpTube { get; } = new PieceSpec
        {
            Key = "TUBO-VIVO", Family = PieceFamily.HssRectangular, Designation = "HSS_4X4_VIVO", Detail = PieceDetail.Simplified,
            Height = 4, Width = 4, Thickness = 0.5, Length = 4
        };
    }
}
