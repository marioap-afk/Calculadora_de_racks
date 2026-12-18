using RackCad.Application.Expressions;
using RackCad.Application.Persistence;
using RackCad.Application.ProjectVariables;
using Xunit;

namespace RackCad.Tests
{
    /// <summary>
    /// I-74 Lote 02 (Proposal V3 §4.4; P-L02-02) — la inspeccion de un vinculo juzga su efectivo con el dominio de SU descriptor.
    ///
    /// <para>
    /// Los dos sitios que aplicaban <c>&gt; 0</c> a todo vinculo (la referencia directa y la formula) pasan a leer el dominio: una
    /// holgura cuyo efectivo da 0 deja de ser <c>RepairableDomain</c> y es sana con efectivo 0. El registro historico admite cualquier
    /// valor finito, asi que una variable que vale 0 o -1 es un caso real. Para el peralte nada cambia, y una variable que vale 0 sigue
    /// siendo un operando valido de una formula que da mas que cero.
    /// </para>
    /// </summary>
    public class BindingInspectionDomainTests
    {
        private const string IdX = G8ContractTestSupport.IdA;

        private static UsableProjectVariablesRegistry RegistroConX(double x)
        {
            var documento = G9ContractTestSupport.Registry(G9ContractTestSupport.Literal(IdX, "X", x));
            var acreditacion = UsableProjectVariablesRegistry.Accredit(ProjectVariablesReadResult.Readable(documento));
            Assert.True(acreditacion.IsUsable, acreditacion.Error);
            return acreditacion.Registry;
        }

        private static BoundExpression X => BoundExpression.Reference(SymbolId.ProjectVariable(IdX));

        private static SelectivePropertyValueDocument Formula(BoundBinaryOperator operador, double numero)
            => SelectivePropertyValueDocument.FromExpression(BoundExpression.Binary(operador, X, BoundExpression.Number(numero)));

        private static BindingInspection Inspeccionar(string token, SelectivePropertyValueDocument fuente, double x)
            => LinkedPropertyInspection.InspectBinding(token, fuente, SelectiveLinkedProperties.All, RegistroConX(x));

        [Theory]
        [InlineData(ProjectPropertyIds.SelectivePalletToleranceToken)]
        [InlineData(ProjectPropertyIds.SelectiveVerticalClearanceToken)]
        public void UnaHolguraCuyaFormulaDaCeroEsSanaConEfectivoCero(string holgura)
        {
            // =X-3 con X = 3: el sitio de la formula (BindingInspection.cs:441).
            var inspeccion = Inspeccionar(holgura, Formula(BoundBinaryOperator.Subtract, 3.0), 3.0);

            Assert.Equal(BindingInspectionOutcome.Healthy, inspeccion.Outcome);
            Assert.Equal(0.0, inspeccion.EffectiveValue);
        }

        [Theory]
        [InlineData(ProjectPropertyIds.SelectivePalletToleranceToken)]
        [InlineData(ProjectPropertyIds.SelectiveVerticalClearanceToken)]
        public void UnaHolguraVinculadaAUnaVariableHistoricaQueValeCeroEsSana(string holgura)
        {
            // =X con X historica = 0: el sitio de la referencia directa (BindingInspection.cs:324).
            var inspeccion = Inspeccionar(holgura, SelectivePropertyValueDocument.ToProjectVariable(IdX), 0.0);

            Assert.Equal(BindingInspectionOutcome.Healthy, inspeccion.Outcome);
            Assert.Equal(0.0, inspeccion.EffectiveValue);
        }

        [Theory]
        [InlineData(ProjectPropertyIds.SelectivePalletToleranceToken)]
        [InlineData(ProjectPropertyIds.SelectiveVerticalClearanceToken)]
        public void UnaHolguraVinculadaAUnaVariableHistoricaNegativaEsRepairableDomain(string holgura)
        {
            var inspeccion = Inspeccionar(holgura, SelectivePropertyValueDocument.ToProjectVariable(IdX), -1.0);

            Assert.Equal(BindingInspectionOutcome.RepairableDomain, inspeccion.Outcome);
            Assert.True(inspeccion.IsRepairable);
        }

        [Theory]
        [InlineData("=X", 0.0)]
        [InlineData("=X", -1.0)]
        [InlineData("=X-3", 3.0)]
        public void ElPeralteVinculadoAUnValorCeroONegativoEsRepairableDomain(string fuente, double x)
        {
            var documento = fuente == "=X"
                ? SelectivePropertyValueDocument.ToProjectVariable(IdX)
                : Formula(BoundBinaryOperator.Subtract, 3.0);

            var inspeccion = Inspeccionar(ProjectPropertyIds.SelectivePostPeralteToken, documento, x);

            Assert.Equal(BindingInspectionOutcome.RepairableDomain, inspeccion.Outcome);
        }

        [Fact]
        public void ElPeralteConXMasTresYXCeroEsSanoPorqueXEsSoloUnOperando()
        {
            var inspeccion = Inspeccionar(ProjectPropertyIds.SelectivePostPeralteToken, Formula(BoundBinaryOperator.Add, 3.0), 0.0);

            Assert.Equal(BindingInspectionOutcome.Healthy, inspeccion.Outcome);
            Assert.Equal(3.0, inspeccion.EffectiveValue);
        }
    }
}
