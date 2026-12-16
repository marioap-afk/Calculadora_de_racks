using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using RackCad.Application.Catalogs;
using RackCad.Application.Persistence;
using RackCad.Application.ProjectVariables;
using RackCad.Application.VentanaRackCad;
using RackCad.Application.Workspace;
using RackCad.Domain.Systems.Selective;
using Xunit;
using static RackCad.Tests.PostPeralteCommitFixture;

namespace RackCad.Tests
{
    /// <summary>
    /// I-74 Lote 03 (P-L03-01, P-L03-34): la parte de la batería por catálogo que va por las órdenes de variables. Cada fila, también las dos
    /// sintéticas, se propaga, se elimina, se desvincula y se repara por el mismo camino, con el contexto de la decisión.
    /// <para>
    /// Delante del elemento de la fila hay siempre otra pieza de otra familia: lo que se escribe tiene que ir a la selección que gobierna, y
    /// no a la primera que haya.
    /// </para>
    /// </summary>
    public partial class LinkedPropertyContractTests
    {
        /// <summary>El rack del caso con una bota delante, <paramref name="literal"/> en la propiedad y, si se da, su vínculo.</summary>
        private static SelectivePalletDesignDocument RackDeVariables(LinkedPropertyContractCase one, double literal, string variable = null)
        {
            var design = one.Design(literal);
            design.SafetySelections.Insert(0, RackCadSafetyEdit.Fresh(
                SelectiveSafetyDefaults.BotaType, "PROTECTOR_BOTA_C_4", RackCadSafetySystem.Selective, design.Bays.Count + 1));
            return variable == null ? Rack(design, RackA) : Rack(design, RackA, (one.Token, variable));
        }

        private static IReadOnlyList<ProjectVariableScanEntry> Dibujo(SelectivePalletDesignDocument rack) => new[] { View(rack) };

        private static VariablesDoorWrite OrdenDeVariables(LinkedPropertyContractCase one, ProjectVariablesDocument registro,
            IReadOnlyList<ProjectVariableScanEntry> dibujo, IReadOnlyList<ProjectVariableDraftRow> filas, params string[] reparar)
        {
            var lote = new ProjectVariablesBatchRequest(filas, reparar);
            var vista = ProjectVariablesBatch.Plan(Read(registro), dibujo, lote, one.Context);
            Assert.True(vista.IsSuccess, one.Token + ": " + string.Join(" | ", vista.Errors.Select(error => error.Text)));
            return new VariablesDoorWrite(1, new SessionId(1), VariablesDoorRules.RegistryFingerprint(Read(registro)), lote, null, null,
                vista.Plan.PlanReadSet.RepairDecisionObservations);
        }

        /// <summary>Planea la orden y la lleva hasta el commit con el mismo contexto; devuelve lo que se escribiría en el rack.</summary>
        private static RackMutation Escrito(LinkedPropertyContractCase one, ProjectVariablesDocument registro,
            IReadOnlyList<ProjectVariableScanEntry> dibujo, IReadOnlyList<ProjectVariableDraftRow> filas, params string[] reparar)
        {
            var plan = VariablesDoorRules.PlanWrite(
                Read(registro), dibujo, null, OrdenDeVariables(one, registro, dibujo, filas, reparar), one.Context);
            Assert.True(plan.CanWrite, one.Token + ": " + plan.Reason);
            var commit = RegistryCommit.PrepareWith(plan.Variables, Read(registro), dibujo, one.Context);
            Assert.False(commit.IsBlocked, one.Token + ": " + commit.Error);
            return Assert.Single(plan.Variables.RackMutations);
        }

        /// <summary>El documento entero salvo el mapa de vínculos y la versión del esquema, que se promueve con el primer vínculo.</summary>
        private static string SinVinculos(SelectivePalletDesignDocument document)
        {
            var copy = ProjectVariableCloning.Clone(document);
            copy.PropertyValues = null;
            copy.SchemaVersion = SelectivePalletDesignDocument.PromotedSchemaVersion;
            return new SelectivePalletDesignStore().Serialize(copy);
        }

        private static string Pulgadas(double value) => value.ToString(CultureInfo.InvariantCulture);

        [Theory]
        [MemberData(nameof(LinkedPropertyContractCases.All), MemberType = typeof(LinkedPropertyContractCases))]
        public void PROPAGAR_DESDE_VARIABLES_ESCRIBE_EL_EFECTIVO_NUEVO(string token)
        {
            var one = LinkedPropertyContractCases.Of(token);
            var drawn = RackDeVariables(one, one.Frozen, X);

            var rack = Escrito(one, Registry(one.Valid), Dibujo(drawn),
                new[] { new ProjectVariableDraftRow(X, false, "Peralte", Pulgadas(one.OtherValid)) });

            Assert.Equal(one.OtherValid, one.Effective(rack.EffectiveOutput));
            Assert.Equal(one.Frozen, one.Literal(rack.AuthoredOutput));
            Assert.Equal(X, rack.AuthoredOutput.PropertyValues[token].VariableId);
            Assert.Equal(SinVinculos(drawn), SinVinculos(rack.AuthoredOutput));
        }

        [Theory]
        [MemberData(nameof(LinkedPropertyContractCases.All), MemberType = typeof(LinkedPropertyContractCases))]
        public void ELIMINAR_LA_VARIABLE_DEJA_EL_VALOR_DE_AHORA_EN_LA_SELECCION_QUE_GOBIERNA(string token)
        {
            var one = LinkedPropertyContractCases.Of(token);
            var dibujo = Dibujo(RackDeVariables(one, one.Frozen, X));

            var rack = Escrito(one, Registry(one.Valid), dibujo,
                new[] { new ProjectVariableDraftRow(X, false, "Peralte", null, ProjectVariableDraftRemoval.UnlinkAllAndDelete) });

            Assert.False(rack.AuthoredOutput.HasPropertyValues);
            Assert.Equal(one.Valid, one.Literal(rack.AuthoredOutput));
            Assert.Equal(one.Valid, one.Effective(rack.EffectiveOutput));
            Assert.Equal(SinVinculos(RackDeVariables(one, one.Valid)), SinVinculos(rack.AuthoredOutput));

            // La misma operación sola, la de la ventana clásica.
            var sola = ProjectVariableMutationPreflight.UnlinkAllAndDelete(Registry(one.Valid), VariableId.Parse(X), dibujo, one.Context);
            Assert.True(sola.IsSuccess, sola.Error);
            Assert.Equal(SinVinculos(rack.AuthoredOutput), SinVinculos(Assert.Single(sola.Plan.RackMutations).AuthoredOutput));
        }

        [Theory]
        [MemberData(nameof(LinkedPropertyContractCases.All), MemberType = typeof(LinkedPropertyContractCases))]
        public void DESVINCULAR_ESCRIBE_EN_LA_SELECCION_QUE_GOBIERNA(string token)
        {
            var one = LinkedPropertyContractCases.Of(token);
            var dibujo = Dibujo(RackDeVariables(one, one.Frozen, X));

            var plan = ProjectVariableMutationPreflight.Unlink(Registry(one.Valid), RackA, one.Property, dibujo, one.Context);

            Assert.True(plan.IsSuccess, token + ": " + plan.Error);
            var rack = Assert.Single(plan.Plan.RackMutations);
            Assert.False(rack.AuthoredOutput.HasPropertyValues);
            Assert.Equal(one.Valid, one.Literal(rack.AuthoredOutput));
            Assert.Equal(one.Valid, one.Effective(rack.EffectiveOutput));
            Assert.Equal(SinVinculos(RackDeVariables(one, one.Valid)), SinVinculos(rack.AuthoredOutput));
        }

        [Theory]
        [MemberData(nameof(LinkedPropertyContractCases.All), MemberType = typeof(LinkedPropertyContractCases))]
        public void REPARAR_DEJA_GOBERNAR_EL_LITERAL_CONGELADO(string token)
        {
            var one = LinkedPropertyContractCases.Of(token);
            var drawn = RackDeVariables(one, one.Frozen, Missing);

            var rack = Escrito(one, Registry(one.Valid), Dibujo(drawn), Array.Empty<ProjectVariableDraftRow>(), RackA);

            Assert.False(rack.AuthoredOutput.HasPropertyValues);
            Assert.Equal(one.Frozen, one.Literal(rack.AuthoredOutput));
            Assert.Equal(one.Frozen, one.Effective(rack.EffectiveOutput));
            Assert.Equal(SinVinculos(drawn), SinVinculos(rack.AuthoredOutput));
        }

        [Theory]
        [InlineData("sin productos", "El catálogo de productos no trae ninguna pieza de seguridad. Puede que no se haya podido leer")]
        [InlineData("sin la fila", "una propiedad que esta version no conoce")]
        public void SIN_PRODUCTOS_O_SIN_LA_FILA_LA_PAGINA_LISTA_EL_RACK_BLOQUEADO_CON_SU_CAUSA(string falta, string causa)
        {
            var one = LinkedPropertyContractCases.Of(LinkedPropertyContractCases.ParrillaFrenteToken);
            var context = falta == "sin productos"
                ? new SelectiveLinkedContext(one.Context.Properties, new RackCatalog())
                : SelectiveLinkedContext.Of(LinkedPropertyContractCases.Catalog);

            // El vínculo está roto: sin su causa, la página ofrecería repararlo.
            var page = ProjectVariablesWorkspace.Build(Read(Registry(one.Valid)), Dibujo(RackDeVariables(one, one.Frozen, Missing)), context);

            var row = Assert.Single(page.BrokenBindings);
            Assert.Equal((RackA, one.Token), (row.RackId, row.PropertyId));
            Assert.False(row.RackCanRepair);
            Assert.Null(row.RepairBatch);
            Assert.Contains(causa, row.Detail);
            Assert.Contains(causa, row.RackBlockingReason);
        }
    }
}
