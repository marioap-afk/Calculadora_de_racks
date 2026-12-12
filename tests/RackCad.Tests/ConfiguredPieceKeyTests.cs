using RackCad.Application.Drawing;
using RackCad.Application.Geometry;
using Xunit;

namespace RackCad.Tests
{
    /// <summary>I-76: which dynamic pieces «Actualizar todo» may draw as a copy of one it already configured: same block, same values.</summary>
    public class ConfiguredPieceKeyTests
    {
        private static HeaderBlockInstance Piece(string block, params (string Name, double Value)[] parameters)
        {
            var piece = new HeaderBlockInstance { Role = HeaderBlockRole.Beam, PieceId = "P", BlockName = block, View = "lateral" };
            foreach (var (name, value) in parameters) piece.DynamicParameters[name] = value;
            return piece;
        }

        [Fact]
        public void WhereAPieceGoesIsNotPartOfItsConfiguration()
        {
            var first = Piece("TRAVESANO", ("LONGITUD", 45.601));
            var second = Piece("TRAVESANO", ("LONGITUD", 45.601));
            second.Insertion = new Point2D(31, 7);
            second.ConnectionAnchor = new Point2D(30, 6);
            second.RotationRadians = 2.2;
            second.MirroredX = true;
            second.MirroredY = true;
            second.Role = HeaderBlockRole.Separator;
            second.PieceId = "OTRA";

            Assert.NotNull(ConfiguredPieceKey.Of(first));
            Assert.Equal(ConfiguredPieceKey.Of(first), ConfiguredPieceKey.Of(second));
        }

        [Fact]
        public void AnotherBlockValueOrParameterIsAnotherConfiguration()
        {
            var key = ConfiguredPieceKey.Of(Piece("LARGUERO", ("LONGITUD", 96), ("PERALTE", 4)));

            Assert.NotEqual(key, ConfiguredPieceKey.Of(Piece("LARGUERO_2", ("LONGITUD", 96), ("PERALTE", 4))));
            Assert.NotEqual(key, ConfiguredPieceKey.Of(Piece("LARGUERO", ("LONGITUD", 96), ("PERALTE", 5))));
            Assert.NotEqual(key, ConfiguredPieceKey.Of(Piece("LARGUERO", ("LONGITUD", 96 + 1e-13), ("PERALTE", 4)))); // only equal values
            Assert.NotEqual(key, ConfiguredPieceKey.Of(Piece("LARGUERO", ("LONGITUD", 4), ("PERALTE", 96))));
            Assert.NotEqual(key, ConfiguredPieceKey.Of(Piece("LARGUERO", ("LONGITUD", 96))));
        }

        // The drawer finds the blocks and their parameters without case, and the order in which a builder sets them says nothing.
        [Fact]
        public void TheOrderAndTheCaseOfTheParametersDoNotMatter()
        {
            Assert.Equal(
                ConfiguredPieceKey.Of(Piece("Larguero", ("LONGITUD", 96), ("Peralte", 4))),
                ConfiguredPieceKey.Of(Piece("LARGUERO", ("PERALTE", 4), ("longitud", 96))));
        }

        [Fact]
        public void APieceWithNothingToConfigureHasNoKey()
        {
            Assert.Null(ConfiguredPieceKey.Of(null));
            Assert.Null(ConfiguredPieceKey.Of(Piece("PLACA")));
            Assert.Null(ConfiguredPieceKey.Of(Piece(" ", ("LONGITUD", 1))));
        }
    }
}
