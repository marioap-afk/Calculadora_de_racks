using System.Collections.Generic;
using System.Linq;
using System.Text.Json;
using RackCad.Application.Bom;
using RackCad.Application.Expressions;
using RackCad.Application.Persistence;
using RackCad.Application.ProjectVariables;
using RackCad.Application.Systems.Selective;
using RackCad.Domain.Systems.Selective;
using Xunit;

namespace RackCad.Tests
{
    /// <summary>
    /// I-74 Lote 03 (Proposal V3 §13; P-L03-01, P-L03-12) — la BATERIA por catalogo: cada ruta del nucleo, una vez por fila.
    ///
    /// <para>
    /// Recorre las filas de produccion y dos sinteticas (una de rack y una de familia), cada una con su contexto. Las sinteticas son la
    /// medida del lote: una fila mas no pide ni una linea fuera del catalogo. Los datos viven en <see cref="LinkedPropertyContractCases"/>; la
    /// ruta de Variables, en la otra mitad de esta clase.
    /// </para>
    /// </summary>
    public partial class LinkedPropertyContractTests
    {
        [Fact]
        public void LA_BATERIA_RECORRE_EXACTAMENTE_ESTAS_FILAS()
        {
            // Las medidas son las de la batería; los sí/no (I-74 Lote 06), los suyos, con su dominio y su tipo.
            Assert.Equal(
                LinkedPropertyContractCases.CatalogTokens,
                SelectiveLinkedProperties.All.Ordered().Select(row => row.PropertyId.Value));
            Assert.Equal(LinkedPropertyContractCases.CatalogElementRows, SelectiveLinkedProperties.All.OfElements().Select(row => row.PropertyId.Value)
                .OrderBy(token => token, System.StringComparer.Ordinal));
            Assert.Equal(SelectiveLinkedProperties.All.Count, LinkedPropertyContractCases.CatalogTokens.Count + LinkedPropertyContractCases.CatalogElementRows.Count);
            Assert.All(LinkedPropertyContractCases.YesNoTokens.Concat(LinkedPropertyContractCases.YesNoElementRows), token =>
            {
                Assert.True(SelectiveLinkedProperties.All.TryGetRow(PropertyId.Parse(token), out var row));
                Assert.Equal(LinkedPropertyDomain.YesNo, row.Domain);
                Assert.Equal(VariableType.Boolean, row.VariableType);
            });
            Assert.All(LinkedPropertyContractCases.ProductionTokens.Concat(LinkedPropertyContractCases.ElementRows), token =>
            {
                Assert.True(SelectiveLinkedProperties.All.TryGetRow(PropertyId.Parse(token), out var row));
                Assert.NotEqual(LinkedPropertyDomain.YesNo, row.Domain);
                Assert.Equal(VariableType.Length, row.VariableType);
            });
            Assert.All(LinkedPropertyContractCases.SyntheticTokens, token => Assert.False(SelectiveLinkedProperties.IsKnown(PropertyId.Parse(token))));
            Assert.All(LinkedPropertyContractCases.ProductionTokens.Concat(LinkedPropertyContractCases.ElementTokens).Concat(LinkedPropertyContractCases.SyntheticTokens), token =>
            {
                var caso = LinkedPropertyContractCases.Of(token);
                Assert.True(caso.Context.Properties.TryGetDescriptor(caso.Property, out var row));
                Assert.Equal(caso.Domain, row.Domain);
                Assert.Equal(caso.Familia, (row.Target as SelectiveLinkedTarget.Family)?.Type);
                Assert.Equal(caso.Property != caso.Row, row.Place.HasValue);
            });
        }

        [Theory]
        [MemberData(nameof(LinkedPropertyContractCases.All), MemberType = typeof(LinkedPropertyContractCases))]
        public void RESOLVER_APLICA_LA_VARIABLE_SOLO_A_SU_PROPIEDAD(string token)
        {
            var caso = LinkedPropertyContractCases.Of(token);

            var resuelto = Nucleo.Resolver(caso.Linked(), caso.Valid, caso.Context);

            Assert.True(resuelto.IsSuccess, resuelto.Error);
            Assert.Equal(caso.Valid, caso.Effective(resuelto.Design));

            // El resto del diseno, igual que el del mismo rack sin vinculo: se le devuelve el literal y no queda ninguna diferencia.
            caso.Put(resuelto.Design, caso.Frozen);
            Assert.Equal(Nucleo.Json(caso.Unlinked(caso.Frozen).ToDomain()), Nucleo.Json(resuelto.Design));
        }

        [Theory]
        [MemberData(nameof(LinkedPropertyContractCases.All), MemberType = typeof(LinkedPropertyContractCases))]
        public void RESOLVER_APLICA_LA_FORMULA(string token)
        {
            var caso = LinkedPropertyContractCases.Of(token);
            var doble = SelectivePropertyValueDocument.FromExpression(BoundExpression.Binary(
                BoundBinaryOperator.Multiply, BoundExpression.Reference(SymbolId.ProjectVariable(PostPeralteCommitFixture.X)), BoundExpression.Number(2.0)));

            var resuelto = Nucleo.Resolver(caso.Linked(doble), caso.Valid, caso.Context);

            Assert.True(resuelto.IsSuccess, resuelto.Error);
            Assert.Equal(caso.Valid * 2.0, caso.Effective(resuelto.Design));
        }

        [Theory]
        [MemberData(nameof(LinkedPropertyContractCases.All), MemberType = typeof(LinkedPropertyContractCases))]
        public void UN_VALOR_FUERA_DEL_DOMINIO_FALLA_CON_SU_TEXTO_Y_NO_APLICA_NADA(string token)
        {
            var caso = LinkedPropertyContractCases.Of(token);

            var resuelto = Nucleo.Resolver(caso.Linked(), caso.OutOfDomain, caso.Context);

            Assert.False(resuelto.IsSuccess);
            Assert.Null(resuelto.Design);
            Assert.Equal(SelectiveEffectiveOutcome.BrokenProjectVariableReference, resuelto.Outcome);
            Assert.EndsWith(
                ", propiedad '" + token + "': el valor queda fuera de dominio: " + LinkedPropertyDomains.Requirement(caso.Domain), resuelto.Error);
        }

        [Theory]
        [MemberData(nameof(LinkedPropertyContractCases.All), MemberType = typeof(LinkedPropertyContractCases))]
        public void CONGELAR_CONSERVA_EL_LITERAL_DETRAS_DEL_VINCULO(string token)
        {
            var caso = LinkedPropertyContractCases.Of(token);
            var leido = caso.Linked();

            // El diseno que devuelve un editor trae el EFECTIVO en la propiedad vinculada, no el literal.
            var siguiente = leido.WithDesign(caso.Design(caso.Valid), null, null, caso.Context);

            Assert.Equal(caso.Frozen, caso.Literal(siguiente));
            Assert.True(siguiente.HasBindingEntry(caso.Property));
            Assert.Equal(caso.Frozen, caso.Literal(leido));
        }

        [Theory]
        [MemberData(nameof(LinkedPropertyContractCases.All), MemberType = typeof(LinkedPropertyContractCases))]
        public void IDA_Y_VUELTA_CONSERVA_FUENTE_LITERAL_Y_DATOS_DESCONOCIDOS(string token)
        {
            var caso = LinkedPropertyContractCases.Of(token);
            var store = new SelectivePalletDesignStore();
            var documento = caso.Linked();
            documento.ExtensionData = Nucleo.Desconocidos("raiz");
            documento.PropertyValues[token].ExtensionData = Nucleo.Desconocidos("entrada");
            var texto = store.Serialize(documento);

            var leido = store.Deserialize(texto);

            Assert.Equal(texto, store.Serialize(leido));
            Assert.Equal(PostPeralteCommitFixture.X, leido.PropertyValues[token].VariableId);
            Assert.Equal("entrada", leido.PropertyValues[token].ExtensionData["Futuro"].GetString());
            Assert.Equal("raiz", leido.ExtensionData["Futuro"].GetString());
            Assert.Equal(caso.Frozen, caso.Literal(leido));

            // Y lo leido sigue siendo el mismo rack para el resolutor.
            var resuelto = Nucleo.Resolver(leido, caso.Valid, caso.Context);
            Assert.True(resuelto.IsSuccess, resuelto.Error);
            Assert.Equal(caso.Valid, caso.Effective(resuelto.Design));
        }

        [Theory]
        [MemberData(nameof(LinkedPropertyContractCases.All), MemberType = typeof(LinkedPropertyContractCases))]
        public void EL_BOM_RECIBE_EL_EFECTIVO_DE_LA_FILA(string token)
        {
            var caso = LinkedPropertyContractCases.Of(token);

            // Los tres pasos de SelectiveKindHandler.BuildBom: resolver con el contexto, geometria y despiece.
            var resuelto = Nucleo.Resolver(caso.Linked(), caso.Valid, caso.Context);
            Assert.True(resuelto.IsSuccess, resuelto.Error);

            Assert.Equal(Nucleo.Despiece(caso.Unlinked(caso.Valid).ToDomain()), Nucleo.Despiece(resuelto.Design));
            var conElCongelado = Nucleo.Despiece(caso.Unlinked(caso.Frozen).ToDomain());
            if (caso.EntraEnElDespiece) Assert.NotEqual(conElCongelado, Nucleo.Despiece(resuelto.Design));
            else Assert.Equal(conElCongelado, Nucleo.Despiece(resuelto.Design)); // solo mueve el dibujo
        }

        [Theory]
        [MemberData(nameof(LinkedPropertyContractCases.Synthetic), MemberType = typeof(LinkedPropertyContractCases))]
        public void SIN_LA_FILA_EL_TOKEN_SE_RECHAZA(string token)
        {
            var caso = LinkedPropertyContractCases.Of(token);

            var resuelto = Nucleo.Resolver(caso.Linked(), caso.Valid, SelectiveLinkedContext.Of(LinkedPropertyContractCases.Catalog));

            Assert.Equal(SelectiveEffectiveOutcome.UnknownPropertyId, resuelto.Outcome);
            Assert.Null(resuelto.Design);
        }

        /// <summary>Las ayudas de esta mitad, aparte para no chocar con las de la otra.</summary>
        private static class Nucleo
        {
            internal static SelectiveEffectiveResolution Resolver(SelectivePalletDesignDocument authored, double x, SelectiveLinkedContext context)
                => new SelectiveEffectiveDesignResolver().Resolve(authored, PostPeralteCommitFixture.Registry(x), context);

            internal static string Json(SelectivePalletDesign design) => JsonSerializer.Serialize(design);

            internal static Dictionary<string, JsonElement> Desconocidos(string valor)
                => new Dictionary<string, JsonElement> { ["Futuro"] = JsonSerializer.SerializeToElement(valor) };

            internal static string Despiece(SelectivePalletDesign design)
            {
                var catalog = LinkedPropertyContractCases.Catalog;
                return JsonSerializer.Serialize(SelectiveBomBuilder.Build(new SelectiveGeometryResolver().Resolve(design, catalog), catalog).Components);
            }
        }
    }
}
