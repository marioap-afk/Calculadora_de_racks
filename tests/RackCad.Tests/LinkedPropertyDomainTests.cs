using System;
using System.Linq;
using RackCad.Application.ProjectVariables;
using Xunit;

namespace RackCad.Tests
{
    /// <summary>
    /// I-74 Lote 02 (Proposal V3 §§2, 4.4; P-L02-01) — el DOMINIO de cada propiedad vinculable es un dato de su descriptor.
    ///
    /// <para>
    /// El descriptor no gana reglas: declara <c>Positive</c> o <c>NonNegative</c>, y el juicio es una funcion pura,
    /// <see cref="LinkedPropertyDomains.Accepts"/> = finito y (<c>&gt; 0</c> o <c>&gt;= 0</c>). El dominio de cada descriptor es el de su
    /// literal en la ventana: el peralte, mayor que cero; las dos holguras, mayor o igual que cero (L-02).
    /// </para>
    /// </summary>
    public class LinkedPropertyDomainTests
    {
        [Fact]
        public void EL_PERALTE_DECLARA_POSITIVE_Y_LAS_DOS_HOLGURAS_NONNEGATIVE()
        {
            var declarados = SelectiveLinkedProperties.All.Ordered()
                .ToDictionary(descriptor => descriptor.PropertyId, descriptor => descriptor.Domain);

            // Los tres descriptores del catalogo, y solo ellos.
            Assert.Equal(3, declarados.Count);
            Assert.Equal(LinkedPropertyDomain.Positive, declarados[ProjectPropertyIds.SelectivePostPeralte]);
            Assert.Equal(LinkedPropertyDomain.NonNegative, declarados[ProjectPropertyIds.SelectivePalletTolerance]);
            Assert.Equal(LinkedPropertyDomain.NonNegative, declarados[ProjectPropertyIds.SelectiveVerticalClearance]);
        }

        [Theory]
        [InlineData(LinkedPropertyDomain.Positive, "0", false)]
        [InlineData(LinkedPropertyDomain.Positive, "-0", false)]
        [InlineData(LinkedPropertyDomain.Positive, "-1", false)]
        [InlineData(LinkedPropertyDomain.Positive, "NaN", false)]
        [InlineData(LinkedPropertyDomain.Positive, "+inf", false)]
        [InlineData(LinkedPropertyDomain.Positive, "-inf", false)]
        [InlineData(LinkedPropertyDomain.Positive, "0.5", true)]
        [InlineData(LinkedPropertyDomain.NonNegative, "0", true)]
        [InlineData(LinkedPropertyDomain.NonNegative, "-0", true)]
        [InlineData(LinkedPropertyDomain.NonNegative, "-1", false)]
        [InlineData(LinkedPropertyDomain.NonNegative, "NaN", false)]
        [InlineData(LinkedPropertyDomain.NonNegative, "+inf", false)]
        [InlineData(LinkedPropertyDomain.NonNegative, "-inf", false)]
        [InlineData(LinkedPropertyDomain.NonNegative, "0.5", true)]
        public void ACCEPTS_DECIDE_CERO_MENOS_CERO_NEGATIVO_NAN_E_INFINITOS_SEGUN_EL_DOMINIO(
            LinkedPropertyDomain dominio, string caso, bool admitido)
        {
            var valor = Valor(caso);

            Assert.Equal(admitido, LinkedPropertyDomains.Accepts(dominio, valor));
        }

        /// <summary>Cada caso por su nombre, para que el menos cero sea de verdad el cero negativo.</summary>
        private static double Valor(string caso)
        {
            switch (caso)
            {
                case "0": return 0.0;
                case "-0":
                    var menosCero = BitConverter.Int64BitsToDouble(unchecked((long)0x8000000000000000UL));
                    Assert.True(double.IsNegative(menosCero) && menosCero == 0.0);
                    return menosCero;
                case "-1": return -1.0;
                case "NaN": return double.NaN;
                case "+inf": return double.PositiveInfinity;
                case "-inf": return double.NegativeInfinity;
                case "0.5": return 0.5;
                default: throw new ArgumentOutOfRangeException(nameof(caso), caso, null);
            }
        }
    }
}
