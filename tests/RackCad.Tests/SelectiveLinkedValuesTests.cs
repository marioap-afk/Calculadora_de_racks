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
    /// I-74 Lote 03 (Proposal V3 §2.2; P-L03-04, P-L03-06, P-L03-07) — el lector y el escritor del valor de una fila.
    ///
    /// <para>
    /// Que seleccion gobierna lo decide el LECTOR con los productos, nunca la fila. Un literal lo gobierna la primera de la familia, como
    /// siempre; un vinculo exige ademas que sea la unica, y si no lo es falla cerrado: ni elige, ni crea una seleccion, ni calla.
    /// </para>
    /// </summary>
    public class SelectiveLinkedValuesTests
    {
        private const string Bota = SelectiveLinkedFamilyFixture.Bota;
        private const string Tope = SelectiveLinkedFamilyFixture.Tope;
        private const string OtroTope = SelectiveLinkedFamilyFixture.OtroTope;
        private const string Desviador = SelectiveLinkedFamilyFixture.Desviador;
        private const string Desconocida = SelectiveLinkedFamilyFixture.Desconocida;

        [Theory]
        [InlineData("una", Bota + "," + Tope, true, (int)SelectiveLinkedTargetState.Present, 1, Tope)]
        [InlineData("ninguna", Bota + "," + Desviador, true, (int)SelectiveLinkedTargetState.Absent, -1, null)]
        [InlineData("dos", Bota + "," + Tope + "," + OtroTope, true, (int)SelectiveLinkedTargetState.Undetermined, 1, Tope)]
        [InlineData("una desconocida antes", Desconocida + "," + Tope, true, (int)SelectiveLinkedTargetState.Undetermined, 1, Tope)]
        [InlineData("una desconocida después", Bota + "," + Tope + "," + Desconocida, true, (int)SelectiveLinkedTargetState.Present, 1, Tope)]
        [InlineData("una desconocida y ninguna", Bota + "," + Desconocida, true, (int)SelectiveLinkedTargetState.Undetermined, -1, null)]
        [InlineData("un catálogo sin piezas", Tope, false, (int)SelectiveLinkedTargetState.NoProducts, -1, null)]
        public void LOS_CUATRO_DESTINOS(string caso, string ids, bool conProductos, int estado, int indice, string elementId)
        {
            var fila = SelectiveLinkedFamilyFixture.Saque;
            var contexto = SelectiveLinkedFamilyFixture.Context(fila, conProductos ? SelectiveLinkedFamilyFixture.Catalog : new RackCatalog());

            // Los ids se comparan sin distinguir mayusculas y se devuelven como estan guardados.
            var guardados = ids.Split(',').Select(id => caso == "una" ? id.ToLowerInvariant() : id).ToArray();
            var rack = SelectiveLinkedFamilyFixture.Rack(guardados);

            var destino = SelectiveLinkedValues.Locate(fila, rack, contexto);

            Assert.Equal((SelectiveLinkedTargetState)estado, destino.State);
            Assert.Equal(indice, destino.Index);
            Assert.Equal(elementId, destino.ElementId, ignoreCase: caso == "una");
            Assert.True(destino.ElementId == null || guardados.Contains(destino.ElementId));
            Assert.Equal(destino.State == SelectiveLinkedTargetState.Present, destino.Problem == null);
            Assert.Equal(destino, SelectiveLinkedValues.Locate(fila, rack.ToDomain(), contexto));
        }

        [Fact]
        public void UNA_FILA_DE_RACK_SIEMPRE_ESTA_PRESENTE()
        {
            Assert.True(SelectiveLinkedProperties.All.TryGetDescriptor(ProjectPropertyIds.SelectivePostPeralte, out var fila));
            var contextos = new[]
            {
                SelectiveLinkedContext.WithoutProducts,
                SelectiveLinkedContext.Of(new RackCatalog()),
                SelectiveLinkedContext.Of(SelectiveLinkedFamilyFixture.Catalog),
            };

            Assert.All(contextos, contexto =>
            {
                var rack = SelectiveLinkedFamilyFixture.Rack(Desconocida, Tope, OtroTope);
                rack.PostPeralte = -5.0; // fuera de su dominio: una fila de rack no tiene centinela, su valor es el campo

                Assert.Equal(new SelectiveLinkedLocation(SelectiveLinkedTargetState.Present, -1, null, null), SelectiveLinkedValues.Locate(fila, rack, contexto));
                Assert.Equal(-5.0, SelectiveLinkedValues.Raw(fila, rack, contexto));
                Assert.Equal(-5.0, SelectiveLinkedValues.Value(fila, rack, contexto));

                Assert.True(SelectiveLinkedValues.TryWrite(fila, rack, 3.5, contexto, out var problema));
                Assert.Null(problema);
                Assert.Equal(3.5, SelectiveLinkedValues.Value(fila, rack.ToDomain(), contexto));
            });
        }

        [Theory]
        [InlineData(null, 18.0)]
        [InlineData(0.0, 18.0)]
        [InlineData(-1.0, 18.0)]
        [InlineData(10.5, 18.0)]
        [InlineData(10.0, 10.0)]
        public void EL_CRUDO_ADMITIDO_GOBIERNA_Y_EL_CENTINELA_DA_EL_RESPALDO(double? crudo, double gobierna)
        {
            var fila = SelectiveLinkedFamilyFixture.Longitud;
            var contexto = SelectiveLinkedFamilyFixture.Context(fila);
            var rack = SelectiveLinkedFamilyFixture.Rack(Desviador);
            rack.SafetySelections[0].DesviadorLongitud = crudo;

            Assert.Equal(gobierna, SelectiveLinkedValues.Value(fila, rack, contexto));
            Assert.Equal(gobierna, SelectiveLinkedValues.Value(fila, rack.ToDomain(), contexto));
            Assert.Equal(crudo, SelectiveLinkedValues.Raw(fila, rack, contexto));

            // Congelado detras de un vinculo se guarda CRUDO (§3). Solo el campo vacio pasa al respaldo, que dibuja lo mismo.
            SelectiveLinkedFamilyFixture.Link(rack, fila, PostPeralteCommitFixture.X);
            var editado = rack.ToDomain();
            editado.SafetySelections[0].DesviadorLongitud = 24.0;
            Assert.Equal(crudo ?? gobierna, rack.WithDesign(editado, null, null, contexto).SafetySelections[0].DesviadorLongitud);
        }

        [Fact]
        public void CON_DOS_DE_LA_FAMILIA_UN_LITERAL_LO_GOBIERNA_LA_PRIMERA_Y_EL_RESTO_DEL_JSON_NO_CAMBIA()
        {
            var fila = SelectiveLinkedFamilyFixture.Saque;
            var contexto = SelectiveLinkedFamilyFixture.Context(fila);
            var rack = SelectiveLinkedFamilyFixture.Rack(Bota, Tope, OtroTope);
            rack.SafetySelections[0].TopeSaque = 9.0;
            rack.SafetySelections[1].TopeSaque = 4.0;
            rack.SafetySelections[2].TopeSaque = 5.0;
            var antes = SelectiveLinkedFamilyFixture.Json(rack);

            Assert.Equal(4.0, SelectiveLinkedValues.Raw(fila, rack, contexto));
            Assert.Equal(4.0, SelectiveLinkedValues.Value(fila, rack, contexto));
            Assert.Equal(4.0, SelectiveLinkedValues.Value(fila, rack.ToDomain(), contexto));
            Assert.Equal(antes, SelectiveLinkedFamilyFixture.Json(rack));

            // El texto dice cuantos hay: «dos», y desde tres, el numero.
            rack.SafetySelections.Add(new SafetySelectionDocument { ElementId = Tope, Quantity = 1 });
            Assert.Equal(
                "El rack guarda 3 topes y no se puede saber a cuál corresponde el vínculo",
                SelectiveLinkedValues.Locate(fila, rack, contexto).Problem);
        }

        [Theory]
        [InlineData(Tope, OtroTope)]
        [InlineData(Tope, Tope)]
        public void CON_DOS_DE_LA_FAMILIA_UN_VINCULO_FALLA_CERRADO(string primero, string segundo)
        {
            var fila = SelectiveLinkedFamilyFixture.Saque;
            var rack = SelectiveLinkedFamilyFixture.Rack(primero, segundo);
            SelectiveLinkedFamilyFixture.Link(rack, fila, PostPeralteCommitFixture.X);

            var resuelto = new SelectiveEffectiveDesignResolver().Resolve(
                rack, PostPeralteCommitFixture.Registry(6.0), SelectiveLinkedFamilyFixture.Context(fila));

            Assert.Equal(SelectiveEffectiveOutcome.UnusableTarget, resuelto.Outcome);
            Assert.Null(resuelto.Design);
            Assert.Equal(fila.PropertyId, resuelto.PropertyId);
            Assert.Equal(PostPeralteCommitFixture.X, resuelto.VariableId);
            Assert.EndsWith("El rack guarda dos topes y no se puede saber a cuál corresponde el vínculo.", resuelto.Error);
        }

        [Theory]
        [InlineData("una entrada nula")]
        [InlineData("un ElementId en blanco")]
        [InlineData("otra familia")]
        public void DOCUMENTO_Y_DISENO_ELIGEN_LA_MISMA_SELECCION(string delante)
        {
            var fila = SelectiveLinkedFamilyFixture.Saque;
            var contexto = SelectiveLinkedFamilyFixture.Context(fila);
            var rack = SelectiveLinkedFamilyFixture.Rack(Tope);
            rack.SafetySelections[0].TopeSaque = 4.0;
            rack.SafetySelections.Insert(0, delante switch
            {
                "una entrada nula" => null,
                "un ElementId en blanco" => new SafetySelectionDocument { ElementId = "  ", TopeSaque = 9.0 },
                _ => new SafetySelectionDocument { ElementId = Bota, TopeSaque = 9.0 },
            });
            var diseno = rack.ToDomain(); // se salta la nula y la que no tiene ElementId

            Assert.Equal(Tope, SelectiveLinkedValues.Locate(fila, rack, contexto).ElementId);
            Assert.Equal(Tope, SelectiveLinkedValues.Locate(fila, diseno, contexto).ElementId);
            Assert.Equal(4.0, SelectiveLinkedValues.Value(fila, rack, contexto));
            Assert.Equal(4.0, SelectiveLinkedValues.Value(fila, diseno, contexto));
        }

        [Theory]
        [InlineData("ninguna", Bota, true, "El vínculo de «Saque del tope» no tiene a qué aplicarse: el rack no tiene ningún tope")]
        [InlineData("dos", Tope + "," + OtroTope, true, "El rack guarda dos topes y no se puede saber a cuál corresponde el vínculo")]
        [InlineData("sin productos", Tope, false,
            "El catálogo de productos no trae ninguna pieza de seguridad. Puede que no se haya podido leer")]
        public void ESCRIBIR_SIN_DESTINO_PRESENTE_SE_RECHAZA_Y_EL_DOCUMENTO_QUEDA_IGUAL(string caso, string ids, bool conProductos, string texto)
        {
            var fila = SelectiveLinkedFamilyFixture.Saque;
            var contexto = SelectiveLinkedFamilyFixture.Context(fila, conProductos ? SelectiveLinkedFamilyFixture.Catalog : null);
            var rack = SelectiveLinkedFamilyFixture.Rack(ids.Split(','));
            var diseno = rack.ToDomain();
            var antes = SelectiveLinkedFamilyFixture.Json(rack);
            var antesDelDiseno = SelectiveLinkedFamilyFixture.Json(SelectivePalletDesignDocument.From(diseno, rack.Id, rack.Name));

            Assert.False(SelectiveLinkedValues.TryWrite(fila, rack, 7.0, contexto, out var problema), caso);
            Assert.Equal(texto, problema);
            Assert.Equal(antes, SelectiveLinkedFamilyFixture.Json(rack));

            Assert.False(SelectiveLinkedValues.TryWrite(fila, diseno, 7.0, contexto, out var problemaDelDiseno), caso);
            Assert.Equal(texto, problemaDelDiseno);
            Assert.Equal(antesDelDiseno, SelectiveLinkedFamilyFixture.Json(SelectivePalletDesignDocument.From(diseno, rack.Id, rack.Name)));
        }
    }

    /// <summary>
    /// Dos filas de familia que el catalogo de produccion no tiene en G1 (el saque del tope y la longitud del desviador), sus racks y sus
    /// contextos, para las pruebas del lector y de la inspeccion. Solo construye.
    /// </summary>
    internal static class SelectiveLinkedFamilyFixture
    {
        internal const string Bota = "PROTECTOR_BOTA_C_4";
        internal const string Tope = "LARGUERO_ESCALON_TOPE_DE_3";
        internal const string OtroTope = "POSTE_3_1_5_8_TOPE";
        internal const string Desviador = "DESVIADOR_A_3";

        /// <summary>Una pieza que el catalogo ya no trae.</summary>
        internal const string Desconocida = "PIEZA_QUE_SALIO_DEL_CATALOGO";

        internal const string SaqueToken = "selective.safety.topeSaque";

        internal static RackCatalog Catalog => LinkedPropertyContractCases.Catalog;

        internal static SelectiveLinkedPropertyDescriptor Saque { get; } = new SelectiveLinkedPropertyDescriptor(
            PropertyId.Parse(SaqueToken), VariableType.Length, LinkedPropertyDomain.Positive,
            new SelectiveLinkedTarget.Family(
                SelectiveSafetyDefaults.TopeType, "tope", "topes", false, SelectiveSafetyDefaults.TopeSaque,
                selection => selection.TopeSaque, (selection, value) => selection.TopeSaque = value,
                selection => selection.TopeSaque, (selection, value) => selection.TopeSaque = value),
            new SelectiveLinkedText("Saque del tope", "el saque del tope", "su saque del tope", "un saque del tope", false, 3));

        internal static SelectiveLinkedPropertyDescriptor Longitud { get; } = new SelectiveLinkedPropertyDescriptor(
            PropertyId.Parse("selective.safety.desviadorLongitud"), VariableType.Length, LinkedPropertyDomain.EvenIntegerAbove8,
            new SelectiveLinkedTarget.Family(
                SelectiveSafetyDefaults.DesviadorType, "desviador", "desviadores", false, SelectiveSafetyDefaults.DesviadorLongitud,
                selection => selection.DesviadorLongitud, (selection, value) => selection.DesviadorLongitud = value,
                selection => selection.DesviadorLongitud, (selection, value) => selection.DesviadorLongitud = value));

        /// <summary>El contexto de una sola fila, con los productos reales.</summary>
        internal static SelectiveLinkedContext Context(SelectiveLinkedPropertyDescriptor fila) => Context(fila, Catalog);

        internal static SelectiveLinkedContext Context(SelectiveLinkedPropertyDescriptor fila, RackCatalog productos)
        {
            Assert.True(LinkedPropertyDescriptorSet.TryCreate(new[] { fila }, out var filas, out var error), error);
            return new SelectiveLinkedContext(filas, productos);
        }

        /// <summary>Un rack con una seleccion de seguridad por cada <paramref name="ids"/>, en ese orden.</summary>
        internal static SelectivePalletDesignDocument Rack(params string[] ids)
        {
            var rack = G9ContractTestSupport.Design();
            rack.SafetySelections = ids.Select(id => new SafetySelectionDocument { ElementId = id, Quantity = 1 }).ToList();
            return rack;
        }

        /// <summary>Vincula <paramref name="fila"/> a <paramref name="variableId"/> en <paramref name="rack"/>.</summary>
        internal static void Link(SelectivePalletDesignDocument rack, SelectiveLinkedPropertyDescriptor fila, string variableId)
        {
            rack.PropertyValues = new Dictionary<string, SelectivePropertyValueDocument>
            {
                [fila.PropertyId.Value] = SelectivePropertyValueDocument.ToProjectVariable(variableId),
            };
            rack.SchemaVersion = SelectivePalletDesignDocument.PromotedSchemaVersion;
        }

        internal static string Json(SelectivePalletDesignDocument document) => new SelectivePalletDesignStore().Serialize(document);
    }
}
