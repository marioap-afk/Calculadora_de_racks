using System;
using System.Linq;
using RackCad.Application.Expressions;
using RackCad.Application.Persistence;
using RackCad.Application.ProjectVariables;
using RackCad.Application.VentanaRackCad;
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
    /// <para>
    /// I-74 Lote 03 (Proposal V3 §4.4; P-L03-11, P-L03-12, P-L03-14) — un tercer dominio, entero par mayor de 8, que se juzga igual venga
    /// de donde venga el valor; un dominio que esta version no conoce no admite nada; y un solo texto por dominio.
    /// </para>
    /// </summary>
    public class LinkedPropertyDomainTests
    {
        [Fact]
        public void EL_PERALTE_DECLARA_POSITIVE_Y_LAS_DOS_HOLGURAS_NONNEGATIVE()
        {
            var declarados = SelectiveLinkedProperties.All.Ordered()
                .ToDictionary(descriptor => descriptor.PropertyId, descriptor => descriptor.Domain);

            // Los descriptores del catalogo son los de la bateria, y solo ellos, cada uno con el dominio de su caso (I-74 Lote 03, Proposal V3 §13.2).
            // Los sí/no (I-74 Lote 06) declaran el suyo, YesNo, y las elecciones (Lote 07) el suyo, Choice: no son casos de la batería.
            Assert.Equal(LinkedPropertyContractCases.CatalogTokens, declarados.Keys.Select(id => id.Value).OrderBy(token => token, StringComparer.Ordinal));
            Assert.All(declarados, par => Assert.Equal(
                LinkedPropertyContractCases.YesNoTokens.Contains(par.Key.Value) ? LinkedPropertyDomain.YesNo
                : LinkedPropertyContractCases.ChoiceTokens.Contains(par.Key.Value) ? LinkedPropertyDomain.Choice
                // I-74 Lote 08: los números sin unidad declaran el suyo; tampoco son casos de la batería.
                : par.Key.Value == "selective.fondos" ? LinkedPropertyDomain.FondoCount
                : par.Key.Value == "selective.textScale" ? LinkedPropertyDomain.PositiveNumber
                : par.Key.Value == "selective.safety.parrillaCantidad" ? LinkedPropertyDomain.WholeAtLeast1
                : LinkedPropertyContractCases.Of(par.Key.Value).Domain,
                par.Value));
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

        [Theory]
        [InlineData(0.0, false)]
        [InlineData(8.0, false)]
        [InlineData(10.0, true)]
        [InlineData(18.0, true)]
        [InlineData(9.0, false)]
        [InlineData(10.5, false)]
        [InlineData(10.0000005, true)]
        [InlineData(9.9999995, true)]
        [InlineData(10.000002, false)]
        [InlineData(9.999998, false)]
        [InlineData(double.NaN, false)]
        [InlineData(double.PositiveInfinity, false)]
        [InlineData(double.NegativeInfinity, false)]
        [InlineData(-10.0, false)]
        public void ENTERO_PAR_MAYOR_DE_8(double valor, bool admitido)
            => Assert.Equal(admitido, LinkedPropertyDomains.Accepts(LinkedPropertyDomain.EvenIntegerAbove8, valor));

        [Fact]
        public void UN_DOMINIO_DESCONOCIDO_NO_ADMITE_NADA_Y_UNA_PROPIEDAD_SIN_FILA_NO_TIENE_DOMINIO()
        {
            Assert.False(LinkedPropertyDomains.Accepts((LinkedPropertyDomain)99, 5.0));
            Assert.Equal(LinkedPropertyDomain.Positive, LinkedPropertyDomains.Of(ProjectPropertyIds.SelectivePostPeralte));
            Assert.Null(LinkedPropertyDomains.Of(PropertyId.Parse("selective.noEsUnaFila")));
        }

        // ================================================================ el tercer dominio, por las cuatro rutas

        private const string X = PostPeralteCommitFixture.X;

        /// <summary>Una fila que exige un entero par mayor de 8; produccion no tiene ninguna en G1.</summary>
        private static readonly SelectiveLinkedPropertyDescriptor FilaPar = new SelectiveLinkedPropertyDescriptor(
            PropertyId.Parse("selective.unEnteroPar"), VariableType.Length, LinkedPropertyDomain.EvenIntegerAbove8,
            authored => authored.PalletDepth, (authored, value) => authored.PalletDepth = value,
            design => design.PalletDepth, (design, value) => design.PalletDepth = value);

        private static UsableProjectVariablesRegistry Registro(double x)
        {
            var acreditacion = UsableProjectVariablesRegistry.Accredit(ProjectVariablesReadResult.Readable(PostPeralteCommitFixture.Registry(x)));
            Assert.True(acreditacion.IsUsable, acreditacion.Error);
            return acreditacion.Registry;
        }

        private static LinkedPropertyEditSession Sesion(SelectiveLinkedPropertyDescriptor fila, double x)
        {
            var contexto = LinkedPropertyAuthoringContext.For(fila, Registro(x));
            return new LinkedPropertyEditSession(LinkedPropertyEditState.Literal(10.0), contexto.DirectSelectionOptions(), contexto);
        }

        private static BindingInspection Guardado(SelectivePropertyValueDocument fuente, double x)
        {
            Assert.True(LinkedPropertyDescriptorSet.TryCreate(new[] { FilaPar }, out var filas, out var error), error);
            return LinkedPropertyInspection.InspectBinding(FilaPar.PropertyId.Value, fuente, filas, Registro(x));
        }

        private static SelectivePropertyValueDocument XMas(double numero)
            => SelectivePropertyValueDocument.FromExpression(BoundExpression.Binary(
                BoundBinaryOperator.Add, BoundExpression.Reference(SymbolId.ProjectVariable(X)), BoundExpression.Number(numero)));

        [Theory]
        [InlineData(19.0, "=19", false)]
        [InlineData(10.5, "=10.5", false)]
        [InlineData(8.0, "=8", false)]
        [InlineData(12.0, "=12", true)]
        public void EL_MISMO_DOMINIO_EN_LITERAL_REFERENCIA_FORMULA_Y_VINCULO_PERSISTIDO(double valor, string literal, bool admitido)
        {
            var autoria = new LinkedPropertyExpressionAuthoring(LinkedPropertyAuthoringContext.For(FilaPar, Registro(valor)));

            Assert.Equal(admitido, autoria.Run(literal).Succeeded);
            Assert.Equal(admitido, autoria.Run("=Peralte+0").Succeeded);
            Assert.Equal(admitido, Sesion(FilaPar, valor).TrySelect(VariableId.Parse(X), out _));
            Assert.Equal(
                admitido ? BindingInspectionOutcome.Healthy : BindingInspectionOutcome.RepairableDomain,
                Guardado(SelectivePropertyValueDocument.ToProjectVariable(X), valor).Outcome);
        }

        [Fact]
        public void UN_OPERANDO_FUERA_DEL_DOMINIO_SIGUE_VALIDO_Y_NADA_SE_REDONDEA()
        {
            // =X+10 con X = 2, que sola no seria admisible.
            var entero = Guardado(XMas(10.0), 2.0);
            Assert.Equal(BindingInspectionOutcome.Healthy, entero.Outcome);
            Assert.Equal(12.0, entero.EffectiveValue);

            // 18.0000005 entra por la tolerancia y entra tal cual.
            var casi = Guardado(SelectivePropertyValueDocument.ToProjectVariable(X), 18.0000005);
            Assert.Equal(BindingInspectionOutcome.Healthy, casi.Outcome);
            Assert.Equal(18.0000005, casi.EffectiveValue);
        }

        [Fact]
        public void UN_SOLO_TEXTO_POR_DOMINIO()
        {
            Assert.False(Sesion(FilaPar, -2.0).TrySelect(VariableId.Parse(X), out var error));
            Assert.Equal("La variable «Peralte» vale -2: el valor de esta propiedad debe ser un entero par mayor de 8.", error);

            Assert.Equal("debe ser un número mayor que cero.", LinkedPropertyDomains.Requirement(LinkedPropertyDomain.Positive));
            Assert.Equal("debe ser un número mayor o igual que cero.", LinkedPropertyDomains.Requirement(LinkedPropertyDomain.NonNegative));
            Assert.Equal("debe ser un entero par mayor de 8.", LinkedPropertyDomains.Requirement(LinkedPropertyDomain.EvenIntegerAbove8));
            Assert.Equal("no se puede comprobar en esta versión.", LinkedPropertyDomains.Requirement(null));
            Assert.Equal("no se puede comprobar en esta versión.", LinkedPropertyDomains.Requirement((LinkedPropertyDomain)99));
        }

        [Theory]
        [InlineData(ProjectPropertyIds.SelectivePostPeralteToken, 0.0,
            "La variable «Peralte» vale 0: el valor de esta propiedad debe ser un número mayor que cero.",
            "El peralte de poste debe ser un número mayor que cero.")]
        [InlineData(ProjectPropertyIds.SelectiveVerticalClearanceToken, -1.0,
            "La variable «Peralte» vale -1: el valor de esta propiedad debe ser un número mayor o igual que cero.",
            "Holgura vertical: debe ser un número mayor o igual que cero.")]
        public void LOS_TEXTOS_DE_LOS_DOS_DOMINIOS_DE_HOY_NO_CAMBIAN(string token, double valor, string deLaSesion, string delBorrador)
        {
            Assert.True(SelectiveLinkedProperties.All.TryGetDescriptor(PropertyId.Parse(token), out var fila));

            Assert.False(Sesion(fila, valor).TrySelect(VariableId.Parse(X), out var error));
            Assert.Equal(deLaSesion, error);

            var borrador = SelectiveDraftEditor.CreateNew(LinkedPropertyContractCases.Catalog);
            Assert.Equal(delBorrador, borrador.AdmitLinked(fila.PropertyId, LinkedPropertyEditState.Literal(valor), valor));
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
