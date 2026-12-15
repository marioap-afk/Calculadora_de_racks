using System.Linq;
using RackCad.Application.Expressions;
using RackCad.Application.Persistence;
using RackCad.Application.ProjectVariables;
using Xunit;

namespace RackCad.Tests
{
    /// <summary>
    /// I-74 Lote 02 (Proposal V3 §4.4; P-L02-03) — la AUTORIA de expresiones evalua con el dominio del descriptor.
    ///
    /// <para>
    /// La autoria se construye de dos maneras: con el contexto de autoria de una acreditacion o con sus opciones. Las dos salen de
    /// <c>LinkedPropertyOptions.ForProperty</c>, y las dos aplican el mismo dominio en sus dos sitios (<c>Run</c> y <c>TryEvaluate</c>).
    /// Una autoria sin acreditacion (las opciones del constructor publico de cuatro argumentos, como las del clasico sin proyeccion de
    /// variables) sigue exigiendo mayor que cero (V3 §11, I-07).
    /// </para>
    /// </summary>
    public class LinkedPropertyExpressionAuthoringTests
    {
        private const string IdX = G8ContractTestSupport.IdA;

        private static ProjectVariablesReadResult RegistroConX(double x)
            => ProjectVariablesReadResult.Readable(G9ContractTestSupport.Registry(G9ContractTestSupport.Literal(IdX, "X", x)));

        private static LinkedPropertyOptionsResult Acreditacion(string token, double x)
        {
            var acreditacion = LinkedPropertyOptions.ForProperty(PropertyId.Parse(token), RegistroConX(x));
            Assert.True(acreditacion.IsUsable, acreditacion.Error);
            return acreditacion;
        }

        private static LinkedPropertyExpressionAuthoring PorContexto(string token, double x)
            => new LinkedPropertyExpressionAuthoring(Acreditacion(token, x).AuthoringContext);

        private static LinkedPropertyExpressionAuthoring PorOpciones(string token, double x)
            => new LinkedPropertyExpressionAuthoring(Acreditacion(token, x).Options);

        private static void AfirmarResultado(LinkedPropertyAuthoringResult resultado, bool admitido, double valor)
        {
            if (admitido)
            {
                Assert.True(resultado.Succeeded, "Se esperaba exito y la autoria dio " +
                    string.Join(", ", resultado.Diagnostics.Select(diagnostico => diagnostico.Code)));
                Assert.Equal(valor, resultado.Value);
            }
            else
            {
                Assert.False(resultado.Succeeded, "Se esperaba el rechazo por dominio y la autoria dio " + resultado.Value);
                Assert.Equal(LinkedPropertyEditDiagnosticCode.Domain, Assert.Single(resultado.Diagnostics).Code);
            }
        }

        [Theory]
        [InlineData(ProjectPropertyIds.SelectivePalletToleranceToken, "=X-3", 3.0, true, 0.0)]
        [InlineData(ProjectPropertyIds.SelectiveVerticalClearanceToken, "=X-3", 3.0, true, 0.0)]
        [InlineData(ProjectPropertyIds.SelectivePalletToleranceToken, "=X", 0.0, true, 0.0)]
        [InlineData(ProjectPropertyIds.SelectiveVerticalClearanceToken, "=X", -1.0, false, 0.0)]
        [InlineData(ProjectPropertyIds.SelectivePostPeralteToken, "=X", 0.0, false, 0.0)]
        [InlineData(ProjectPropertyIds.SelectivePostPeralteToken, "=X-3", 3.0, false, 0.0)]
        [InlineData(ProjectPropertyIds.SelectivePostPeralteToken, "=X+3", 0.0, true, 3.0)]
        public void LA_AUTORIA_POR_CONTEXTO_EVALUA_CON_EL_DOMINIO_DEL_DESCRIPTOR(
            string token, string texto, double x, bool admitido, double valor)
        {
            AfirmarResultado(PorContexto(token, x).Run(texto), admitido, valor);
        }

        [Theory]
        [InlineData(ProjectPropertyIds.SelectivePalletToleranceToken, "=X-3", 3.0, true, 0.0)]
        [InlineData(ProjectPropertyIds.SelectiveVerticalClearanceToken, "=X-3", 3.0, true, 0.0)]
        [InlineData(ProjectPropertyIds.SelectivePalletToleranceToken, "=X", 0.0, true, 0.0)]
        [InlineData(ProjectPropertyIds.SelectiveVerticalClearanceToken, "=X", -1.0, false, 0.0)]
        [InlineData(ProjectPropertyIds.SelectivePostPeralteToken, "=X", 0.0, false, 0.0)]
        [InlineData(ProjectPropertyIds.SelectivePostPeralteToken, "=X-3", 3.0, false, 0.0)]
        [InlineData(ProjectPropertyIds.SelectivePostPeralteToken, "=X+3", 0.0, true, 3.0)]
        public void LA_AUTORIA_POR_OPCIONES_EVALUA_CON_EL_MISMO_DOMINIO(
            string token, string texto, double x, bool admitido, double valor)
        {
            AfirmarResultado(PorOpciones(token, x).Run(texto), admitido, valor);
        }

        [Theory]
        [InlineData(ProjectPropertyIds.SelectivePalletToleranceToken, true)]
        [InlineData(ProjectPropertyIds.SelectiveVerticalClearanceToken, true)]
        [InlineData(ProjectPropertyIds.SelectivePostPeralteToken, false)]
        public void IGUAL_CERO_ES_UN_LITERAL_CERO_ADMITIDO_EN_UNA_HOLGURA_Y_RECHAZADO_EN_EL_PERALTE(string token, bool admitido)
        {
            var resultado = PorContexto(token, 5.0).Run("=0");

            AfirmarResultado(resultado, admitido, 0.0);
            if (admitido)
            {
                // =0 no vincula nada: la autoria lo clasifica como un literal.
                Assert.Equal(CanonicalShapeKind.Literal, resultado.Shape.Kind);
                Assert.Equal(0.0, resultado.Shape.LiteralValue);
            }
        }

        [Theory]
        [InlineData(ProjectPropertyIds.SelectivePalletToleranceToken, 0.0, true)]
        [InlineData(ProjectPropertyIds.SelectiveVerticalClearanceToken, 0.0, true)]
        [InlineData(ProjectPropertyIds.SelectivePalletToleranceToken, -1.0, false)]
        [InlineData(ProjectPropertyIds.SelectivePostPeralteToken, 0.0, false)]
        public void TRYEVALUATE_APLICA_EL_DOMINIO_DEL_DESCRIPTOR(string token, double x, bool admitido)
        {
            // El segundo sitio (LinkedPropertyExpressionAuthoring.cs:175): evaluar una expresion ya comprometida, =X.
            var expresion = BoundExpression.Reference(SymbolId.ProjectVariable(IdX));

            var evaluada = PorContexto(token, x).TryEvaluate(expresion, out var valor);

            Assert.Equal(admitido, evaluada);
            if (admitido)
            {
                Assert.Equal(x, valor);
            }
        }

        [Fact]
        public void SIN_ACREDITACION_LA_AUTORIA_SIGUE_EXIGIENDO_MAYOR_QUE_CERO()
        {
            // Las opciones del constructor publico no traen acreditacion: la autoria se comporta como hoy.
            var autoria = new LinkedPropertyExpressionAuthoring(new[]
            {
                new LinkedPropertyOption(VariableId.Parse(IdX), "X", VariableType.Length, 3.0),
            });

            AfirmarResultado(autoria.Run("=0"), false, 0.0);
            AfirmarResultado(autoria.Run("=X-3"), false, 0.0);
        }

        // ---------------------------------------------------------------- AR-L02-22: una acreditacion sin opciones
        //
        // Una acreditacion utilizable puede no ofrecer ninguna opcion (el registro no tiene variables). Sigue siendo la proyeccion de
        // la propiedad acreditada: la autoria construida solo con sus opciones aplica el mismo dominio que la construida con su
        // contexto, aunque la lista este vacia, en sus dos sitios (Run y TryEvaluate).

        private static LinkedPropertyOptionsResult AcreditacionSinOpciones(string token)
        {
            var acreditacion = LinkedPropertyOptions.ForProperty(
                PropertyId.Parse(token), ProjectVariablesReadResult.Readable(G9ContractTestSupport.Registry()));
            Assert.True(acreditacion.IsUsable, acreditacion.Error);
            Assert.Empty(acreditacion.Options);
            return acreditacion;
        }

        [Theory]
        [InlineData(ProjectPropertyIds.SelectivePalletToleranceToken, true)]
        [InlineData(ProjectPropertyIds.SelectiveVerticalClearanceToken, true)]
        [InlineData(ProjectPropertyIds.SelectivePostPeralteToken, false)]
        public void CON_EL_REGISTRO_VACIO_LA_AUTORIA_POR_CONTEXTO_JUZGA_IGUAL_CERO_CON_EL_DOMINIO_DEL_DESCRIPTOR(string token, bool admitido)
        {
            var autoria = new LinkedPropertyExpressionAuthoring(AcreditacionSinOpciones(token).AuthoringContext);

            AfirmarResultado(autoria.Run("=0"), admitido, 0.0);
            Assert.Equal(admitido, autoria.TryEvaluate(BoundExpression.Number(0.0), out _));
        }

        [Theory]
        [InlineData(ProjectPropertyIds.SelectivePalletToleranceToken, true)]
        [InlineData(ProjectPropertyIds.SelectiveVerticalClearanceToken, true)]
        [InlineData(ProjectPropertyIds.SelectivePostPeralteToken, false)]
        public void CON_EL_REGISTRO_VACIO_LA_AUTORIA_POR_OPCIONES_CONSERVA_EL_DOMINIO_DEL_DESCRIPTOR(string token, bool admitido)
        {
            var autoria = new LinkedPropertyExpressionAuthoring(AcreditacionSinOpciones(token).Options);

            AfirmarResultado(autoria.Run("=0"), admitido, 0.0);
            Assert.Equal(admitido, autoria.TryEvaluate(BoundExpression.Number(0.0), out _));
        }

        [Fact]
        public void SIN_ACREDITACION_Y_SIN_OPCIONES_LA_AUTORIA_SIGUE_EXIGIENDO_MAYOR_QUE_CERO()
        {
            // Una lista vacia que no sale de una acreditacion no trae dominio: la autoria se comporta como hoy.
            var autoria = new LinkedPropertyExpressionAuthoring(new LinkedPropertyOption[0]);

            AfirmarResultado(autoria.Run("=0"), false, 0.0);
            Assert.False(autoria.TryEvaluate(BoundExpression.Number(0.0), out _));
        }
    }
}
