using System;
using System.Collections.Generic;
using System.Linq;
using RackCad.Application.Catalogs;
using RackCad.Application.Persistence;
using RackCad.Application.ProjectVariables;
using RackCad.Application.Systems.Selective;
using RackCad.Domain.Systems.Selective;
using Xunit;

namespace RackCad.Tests
{
    /// <summary>
    /// I-74 Lote 03 (Proposal V3 §5; P-L03-05, P-L03-08, P-L03-09) — el destino de un vinculo de familia que no se puede usar.
    ///
    /// <para>
    /// Es UN diagnostico con cuatro textos, distinto de «fuera del dominio» y de «la fuente esta rota», y se mira ANTES que la fuente: sin
    /// destino el rack no se puede reparar, y ofrecerlo seria ofrecer un remedio que no puede salir bien. Un rack sin vinculos de familia no
    /// nota si hay productos.
    /// </para>
    /// </summary>
    public class BindingInspectionTargetTests
    {
        private const string X = PostPeralteCommitFixture.X;
        private const string Missing = PostPeralteCommitFixture.Missing;

        private const string TextoAusente = "El vínculo de «Saque del tope» no tiene a qué aplicarse: el rack no tiene ningún tope";

        private const string TextoDesconocida =
            "El catálogo de productos no conoce la pieza «" + SelectiveLinkedFamilyFixture.Desconocida + "»: devuélvela al catálogo para abrir este rack";

        private const string TextoDos = "El rack guarda dos topes y no se puede saber a cuál corresponde el vínculo";

        private const string TextoSinProductos = "El catálogo de productos no trae ninguna pieza de seguridad. Puede que no se haya podido leer";

        private static SelectiveLinkedPropertyDescriptor Fila => SelectiveLinkedFamilyFixture.Saque;

        private static UsableProjectVariablesRegistry Registro(double x)
        {
            var acreditacion = UsableProjectVariablesRegistry.Accredit(ProjectVariablesReadResult.Readable(PostPeralteCommitFixture.Registry(x)));
            Assert.True(acreditacion.IsUsable, acreditacion.Error);
            return acreditacion.Registry;
        }

        private static SelectivePalletDesignDocument Vinculado(string variableId, params string[] ids)
        {
            var rack = SelectiveLinkedFamilyFixture.Rack(ids);
            SelectiveLinkedFamilyFixture.Link(rack, Fila, variableId);
            return rack;
        }

        private static BindingInspection Inspeccionar(SelectivePalletDesignDocument rack, double x, SelectiveLinkedContext contexto)
            => Assert.Single(SelectiveLinkedPropertyKernel.InspectBindings(rack, contexto, Registro(x)));

        private static string Detalle(string texto) => "propiedad '" + SelectiveLinkedFamilyFixture.SaqueToken + "': " + texto + ".";

        /// <summary>Un caso por cada texto de §5: las piezas del rack, si hay productos y lo que dice.</summary>
        public static TheoryData<string, bool, string> Destinos => new TheoryData<string, bool, string>
        {
            { SelectiveLinkedFamilyFixture.Bota, true, TextoAusente },
            { SelectiveLinkedFamilyFixture.Desconocida + "," + SelectiveLinkedFamilyFixture.Tope, true, TextoDesconocida },
            { SelectiveLinkedFamilyFixture.Tope + "," + SelectiveLinkedFamilyFixture.OtroTope, true, TextoDos },
            { SelectiveLinkedFamilyFixture.Tope, false, TextoSinProductos },
        };

        [Theory]
        [MemberData(nameof(Destinos))]
        public void LosCuatroDestinosNoUtilizablesSonUnDiagnosticoConCuatroTextos(string ids, bool conProductos, string texto)
        {
            var contexto = SelectiveLinkedFamilyFixture.Context(Fila, conProductos ? SelectiveLinkedFamilyFixture.Catalog : null);

            var inspeccion = Inspeccionar(Vinculado(X, ids.Split(',')), 6.0, contexto);

            Assert.Equal(BindingInspectionOutcome.FatalUnusableTarget, inspeccion.Outcome);
            Assert.Equal(Detalle(texto), inspeccion.Detail);
            Assert.True(inspeccion.IsFatal);
            Assert.False(inspeccion.IsRepairable);
        }

        [Fact]
        public void FueraDelDominioYFuenteRotaSonOtrosDiagnosticos()
        {
            var contexto = SelectiveLinkedFamilyFixture.Context(Fila);

            var fueraDelDominio = Inspeccionar(Vinculado(X, SelectiveLinkedFamilyFixture.Tope), -1.0, contexto);
            Assert.Equal(BindingInspectionOutcome.RepairableDomain, fueraDelDominio.Outcome);
            Assert.Equal(Detalle("el valor queda fuera de dominio: debe ser un número mayor que cero"), fueraDelDominio.Detail);

            var fuenteRota = Inspeccionar(Vinculado(Missing, SelectiveLinkedFamilyFixture.Tope), 6.0, contexto);
            Assert.Equal(BindingInspectionOutcome.RepairableMissingTarget, fuenteRota.Outcome);
            Assert.Equal(
                Detalle("la variable de proyecto '" + Missing + "' no existe en este dibujo. No hay valor efectivo que aplicar"), fuenteRota.Detail);
        }

        [Theory]
        [MemberData(nameof(Destinos))]
        public void NingunDestinoNoUtilizableSeOfreceParaReparar(string ids, bool conProductos, string texto)
        {
            // La fuente tambien esta rota y, sola, seria reparable: el destino se mira antes.
            var contexto = SelectiveLinkedFamilyFixture.Context(Fila, conProductos ? SelectiveLinkedFamilyFixture.Catalog : null);

            var veredicto = SelectiveLinkedPropertyKernel.Assess(Vinculado(Missing, ids.Split(',')), contexto, Registro(6.0));

            Assert.Equal(RackRepairability.Blocked, veredicto.Outcome);
            Assert.False(veredicto.CanRepair);
            Assert.Empty(veredicto.Missing);
            Assert.Equal(Detalle(texto), veredicto.BlockingReason);
        }

        [Fact]
        public void UnCatalogoVacioYUnoSinEseTipoDanTextosDistintos()
        {
            var rack = Vinculado(X, SelectiveLinkedFamilyFixture.Bota);
            var sinTopes = new RackCatalog
            {
                SafetyElements = SelectiveLinkedFamilyFixture.Catalog.SafetyElements
                    .Where(pieza => !SelectiveSafetyDefaults.IsType(pieza.Type, SelectiveSafetyDefaults.TopeType)).ToList(),
            };

            Assert.Equal(Detalle(TextoSinProductos), Inspeccionar(rack, 6.0, SelectiveLinkedFamilyFixture.Context(Fila, new RackCatalog())).Detail);
            Assert.Equal(Detalle(TextoAusente), Inspeccionar(rack, 6.0, SelectiveLinkedFamilyFixture.Context(Fila, sinTopes)).Detail);

            // Y el nombre de la pieza sale de la fila, con su genero.
            var parrilla = LinkedPropertyContractCases.Of(LinkedPropertyContractCases.ParrillaFrenteToken).Linked();
            parrilla.SafetySelections.Clear();
            Assert.EndsWith(
                "no tiene a qué aplicarse: el rack no tiene ninguna parrilla.",
                Inspeccionar(parrilla, 20.0, LinkedPropertyContractCases.ParrillaFrenteContext).Detail);
        }

        [Theory]
        [InlineData(nameof(SelectiveEffectiveDesignResolver.Resolve))]
        [InlineData(nameof(SelectiveEffectiveDesignResolver.ResolveAccredited))]
        [InlineData(nameof(SelectiveEffectiveDesignResolver.ResolveAgainst))]
        public void SinProductosUnVinculoDeFamiliaNoResuelveYDiceLaCausa(string forma)
        {
            var rack = Vinculado(X, SelectiveLinkedFamilyFixture.Tope);
            var contexto = SelectiveLinkedFamilyFixture.Context(Fila, null);
            var documento = PostPeralteCommitFixture.Registry(6.0);
            var resolver = new SelectiveEffectiveDesignResolver();

            var resuelto = forma switch
            {
                nameof(SelectiveEffectiveDesignResolver.Resolve) => resolver.Resolve(rack, documento, contexto),
                nameof(SelectiveEffectiveDesignResolver.ResolveAccredited)
                    => resolver.ResolveAccredited(rack, ProjectVariablesReadResult.Readable(documento), contexto),
                _ => resolver.ResolveAgainst(rack, Registro(6.0), contexto),
            };

            Assert.Equal(SelectiveEffectiveOutcome.UnusableTarget, resuelto.Outcome);
            Assert.Null(resuelto.Design);
            Assert.EndsWith(Detalle(TextoSinProductos), resuelto.Error);
        }

        [Theory]
        [MemberData(nameof(LinkedPropertyContractCases.ProductionRackRows), MemberType = typeof(LinkedPropertyContractCases))]
        public void UnRackSinVinculosDeFamiliaResuelveIgualConYSinProductos(string token)
        {
            // Con dos topes y una pieza que el catalogo no conoce: sin un vinculo de familia, nada de eso importa.
            var caso = LinkedPropertyContractCases.Of(token);
            var rack = caso.Linked();
            foreach (var id in new[] { SelectiveLinkedFamilyFixture.Desconocida, SelectiveLinkedFamilyFixture.Tope, SelectiveLinkedFamilyFixture.OtroTope })
            {
                rack.SafetySelections.Add(new SafetySelectionDocument { ElementId = id, Quantity = 1 });
            }

            var disenos = new[] { null, new RackCatalog(), LinkedPropertyContractCases.Catalog }.Select(productos =>
            {
                var resuelto = new SelectiveEffectiveDesignResolver().Resolve(
                    rack, PostPeralteCommitFixture.Registry(caso.Valid), SelectiveLinkedContext.Of(productos));
                Assert.True(resuelto.IsSuccess, resuelto.Error);
                Assert.Equal(caso.Valid, caso.Effective(resuelto.Design));
                return System.Text.Json.JsonSerializer.Serialize(resuelto.Design);
            }).ToList();

            Assert.Single(disenos.Distinct());
        }

        [Fact]
        public void LosValoresDeLosDosEnumsNoSeMueven()
        {
            Assert.Equal(
                new Dictionary<string, int>
                {
                    ["Healthy"] = 1,
                    ["RepairableMissingTarget"] = 2,
                    ["FatalIncompatibleTarget"] = 3,
                    ["FatalUnknownProperty"] = 4,
                    ["FatalMalformedReference"] = 5,
                    ["RepairableIntrinsic"] = 6,
                    ["RepairableUpstream"] = 7,
                    ["RepairableDomain"] = 8,
                    ["FatalUnusableTarget"] = 9,
                },
                Enum.GetValues<BindingInspectionOutcome>().ToDictionary(valor => valor.ToString(), valor => (int)valor));
            Assert.Equal(
                new Dictionary<string, int>
                {
                    ["Success"] = 1,
                    ["BrokenProjectVariableReference"] = 2,
                    ["UnknownPropertyId"] = 3,
                    ["UnknownReferenceKind"] = 4,
                    ["MalformedReference"] = 5,
                    ["IncompatibleHeaderConstruction"] = 6,
                    ["UnusableTarget"] = 7,
                },
                Enum.GetValues<SelectiveEffectiveOutcome>().ToDictionary(valor => valor.ToString(), valor => (int)valor));
        }
    }
}
