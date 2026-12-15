using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json;
using RackCad.Application.Persistence;
using RackCad.Application.ProjectVariables;
using RackCad.Application.Systems.Selective;
using RackCad.Domain.Systems.Selective;
using Xunit;
using static RackCad.Tests.PostPeralteCommitFixture;
using Familia = RackCad.Tests.SelectiveLinkedFamilyFixture;

namespace RackCad.Tests
{
    /// <summary>
    /// I-74 Lote 03 G3 (Proposal V3 §§3, 6.1, 7; P-L03-13, 27, 33, 39) — el reconciliador ante una fila de familia: quitar el elemento se
    /// lleva su vínculo en una sola operación, ninguna de las dos mitades entra suelta, y escribir sin tocar no cambia lo guardado.
    /// </summary>
    public class SelectiveLinkedRetirementTests
    {
        private static readonly SelectiveLinkedPropertyDescriptor Saque = Familia.Saque;
        private static readonly SelectiveLinkedPropertyDescriptor Longitud = Familia.Longitud;

        private const string Remite = " Para quitarlo, edita el rack en la ventana RackCad.";

        /// <summary>Un rack guardado con una bota y un tope de 4 in, con datos que esta versión no conoce; X vale 6 y, si se pide, gobierna el saque.</summary>
        private static SelectivePalletDesignDocument ConTope(bool vinculado)
        {
            var leido = Familia.Rack(Familia.Bota, Familia.Tope);
            leido.SafetySelections[1].TopeSaque = 4.0;
            var rack = SelectivePalletDesignDocument.From(leido.ToDomain(), leido.Id, leido.Name); // como lo deja cualquier escritura
            rack.ExtensionData = Desconocido("raíz");
            if (vinculado) Familia.Link(rack, Saque, X);
            return rack;
        }

        private static SelectivePalletDesign SinTope(SelectivePalletDesignDocument rack)
        {
            var design = rack.ToDomain();
            design.SafetySelections.RemoveAt(1);
            return design;
        }

        private static Dictionary<string, JsonElement> Desconocido(string valor)
            => new Dictionary<string, JsonElement> { ["deUnaVersionPosterior"] = JsonSerializer.SerializeToElement(valor) };

        private static Dictionary<PropertyId, LinkedPropertyEditState> Final(LinkedPropertyEditState estado)
            => new Dictionary<PropertyId, LinkedPropertyEditState> { [Saque.PropertyId] = estado };

        private static LinkedPropertyReconciliation Reconciliar(SelectivePalletDesignDocument rack, SelectivePalletDesign editado,
            IReadOnlyDictionary<PropertyId, LinkedPropertyEditState> finales, SelectiveLinkedPropertyDescriptor fila, double x = 6.0)
            => LinkedPropertyReconciler.Reconcile(rack, editado, finales, Read(Registry(x)), null, null, Familia.Context(fila));

        /// <summary>Abre el rack y lo escribe sin tocar nada, como la ventana: con los estados y el diseño de la apertura.</summary>
        private static LinkedPropertyReconciliation EscritoSinTocar(SelectivePalletDesignDocument rack, SelectiveLinkedPropertyDescriptor fila, double x)
        {
            var abierto = SelectiveEditorOpen.Resolve(rack, Read(Registry(x)), Familia.Context(fila));
            Assert.True(abierto.IsOpen, abierto.Error);
            return Reconciliar(rack, abierto.Design, abierto.LinkedPropertyStates, fila, x);
        }

        // ------------------------------------------------------------------ la retirada

        [Theory]
        [InlineData(true)]
        [InlineData(false)] // quitar un tope que nunca se vinculó: «ausente» no hace nada (CD-L03-112)
        public void QUITAR_EL_ELEMENTO_CON_FINAL_AUSENTE_ENTRA_ENTERO(bool vinculado)
        {
            var rack = ConTope(vinculado);
            var editado = SinTope(rack);

            var hecho = Reconciliar(rack, editado, Final(LinkedPropertyEditState.Absent), Saque);

            Assert.True(hecho.IsSuccess, hecho.Error);
            Assert.False(hecho.Authored.HasBindingEntry(Saque.PropertyId));
            Assert.Equal(Familia.Bota, Assert.Single(hecho.Effective.SafetySelections).ElementId);

            // Lo demás, byte a byte: lo que daría el diseño editado sobre la misma línea, con lo que el rack traía sin conocer.
            var esperado = SelectivePalletDesignDocument.From(editado, rack.Id, rack.Name);
            (esperado.SchemaVersion, esperado.ExtensionData, esperado.PropertyValues) = (rack.SchemaVersion, rack.ExtensionData, hecho.Authored.PropertyValues);
            Assert.Equal(Familia.Json(esperado), Familia.Json(hecho.Authored));
        }

        [Fact]
        public void QUITARLO_JUNTO_A_UNA_PIEZA_QUE_EL_CATALOGO_NO_CONOCE_TAMBIEN_ENTRA()
        {
            // Detrás del tope no estorba al vínculo, y al quitarlo el vínculo se va con él: no hay a quién pasárselo.
            var rack = ConTope(vinculado: true);
            rack.SafetySelections.Add(new SafetySelectionDocument { ElementId = Familia.Desconocida, Quantity = 1 });

            var hecho = Reconciliar(rack, SinTope(rack), Final(LinkedPropertyEditState.Absent), Saque);

            Assert.True(hecho.IsSuccess, hecho.Error);
            Assert.False(hecho.Authored.HasBindingEntry(Saque.PropertyId));
            Assert.Equal(new[] { Familia.Bota, Familia.Desconocida }, hecho.Authored.SafetySelections.Select(pieza => pieza.ElementId));
        }

        [Theory]
        [InlineData("vinculado")]
        [InlineData("literal")] // el que perdería el vínculo sin decirlo
        [InlineData("sin declarar")]
        public void JUNTO_A_ESA_PIEZA_SOLO_LO_RETIRA_UN_FINAL_AUSENTE(string final)
        {
            var rack = ConTope(vinculado: true);
            rack.SafetySelections.Add(new SafetySelectionDocument { ElementId = Familia.Desconocida, Quantity = 1 });
            var antes = Familia.Json(rack);

            var hecho = Reconciliar(rack, SinTope(rack), final switch
            {
                "vinculado" => Final(LinkedPropertyEditState.Reference(4.0, VariableId.Parse(X))),
                "literal" => Final(LinkedPropertyEditState.Literal(4.0)),
                _ => new Dictionary<PropertyId, LinkedPropertyEditState>(),
            }, Saque);

            Assert.Equal(final == "sin declarar" ? LinkedPropertyReconcileOutcome.IncompatibleUndeclaredEdit : LinkedPropertyReconcileOutcome.InvalidFinalState, hecho.Outcome);
            Assert.Null(hecho.Authored);
            Assert.Null(hecho.Effective);
            Assert.Contains(final == "sin declarar" ? Remite : "no conoce la pieza «" + Familia.Desconocida + "»", hecho.Error);
            Assert.Equal(antes, Familia.Json(rack));
        }

        [Fact]
        public void AUSENTE_CON_EL_ELEMENTO_PUESTO_SE_RECHAZA()
        {
            Assert.All(new[] { true, false }, vinculado =>
            {
                var rack = ConTope(vinculado);
                var antes = Familia.Json(rack);

                var hecho = Reconciliar(rack, rack.ToDomain(), Final(LinkedPropertyEditState.Absent), Saque);

                Assert.Equal(LinkedPropertyReconcileOutcome.InvalidFinalState, hecho.Outcome);
                Assert.Null(hecho.Authored);
                Assert.Null(hecho.Effective);
                Assert.Contains("tope", hecho.Error);
                Assert.Equal(antes, Familia.Json(rack));
            });
        }

        [Fact]
        public void QUITARLO_SIN_DECLARARLO_AUSENTE_SE_RECHAZA()
        {
            var finales = new[] { LinkedPropertyEditState.Reference(4.0, VariableId.Parse(X)), LinkedPropertyEditState.Literal(4.0) };
            Assert.All(finales, final =>
            {
                var rack = ConTope(vinculado: true);
                var antes = Familia.Json(rack);

                var hecho = Reconciliar(rack, SinTope(rack), Final(final), Saque);

                Assert.Equal(LinkedPropertyReconcileOutcome.InvalidFinalState, hecho.Outcome);
                Assert.Null(hecho.Authored);
                Assert.Equal("El vínculo de «Saque del tope» no tiene a qué aplicarse: el rack no tiene ningún tope.", hecho.Error);
                Assert.Equal(antes, Familia.Json(rack));
            });
        }

        [Fact]
        public void UN_EDITOR_QUE_NO_DECLARA_LA_FILA_NO_PUEDE_QUITAR_SU_ELEMENTO()
        {
            var rack = ConTope(vinculado: true);
            var antes = Familia.Json(rack);

            var hecho = Reconciliar(rack, SinTope(rack), new Dictionary<PropertyId, LinkedPropertyEditState>(), Saque);

            Assert.False(hecho.IsSuccess);
            Assert.Null(hecho.Authored);
            Assert.Equal("El rack del dibujo tiene vinculado el saque del tope y el diseño editado ya no tiene ningún tope." + Remite, hecho.Error);
            Assert.Equal(antes, Familia.Json(rack));

            // Sin vínculo que perder, lo quita como siempre.
            var suelto = ConTope(vinculado: false);
            Assert.True(Reconciliar(suelto, SinTope(suelto), new Dictionary<PropertyId, LinkedPropertyEditState>(), Saque).IsSuccess);
        }

        // ------------------------------------------------------------------ escribir sin tocar

        [Theory]
        [InlineData(null)]
        [InlineData(10.5)]
        [InlineData(24.0)]
        public void ESCRIBIR_SIN_TOCAR_CONSERVA_EL_CONGELADO(double? congelado)
        {
            var rack = Familia.Rack(Familia.Desviador);
            rack.SafetySelections[0].DesviadorLongitud = congelado;
            Familia.Link(rack, Longitud, X);

            var hecho = EscritoSinTocar(rack, Longitud, x: 12.0);

            Assert.True(hecho.IsSuccess, hecho.Error);
            Assert.Equal(12.0, hecho.Effective.SafetySelections.Single().DesviadorLongitud);
            Assert.Equal(X, hecho.Authored.PropertyValues[Longitud.PropertyId.Value].VariableId);
            Assert.Equal(congelado, hecho.Authored.SafetySelections.Single().DesviadorLongitud);

            // Y la segunda vez, los mismos bytes.
            Assert.Equal(Familia.Json(hecho.Authored), Familia.Json(EscritoSinTocar(hecho.Authored, Longitud, x: 12.0).Authored));
        }

        [Fact]
        public void UN_LITERAL_HEREDADO_FUERA_DEL_DOMINIO_SE_CONSERVA()
        {
            var rack = Familia.Rack(Familia.Desviador);
            rack.SafetySelections[0].DesviadorLongitud = 10.5;

            var hecho = EscritoSinTocar(rack, Longitud, x: 12.0);

            Assert.True(hecho.IsSuccess, hecho.Error);
            Assert.Equal(18.0, SelectiveLinkedValues.Value(Longitud, hecho.Effective, Familia.Context(Longitud))); // lo que dibuja
            Assert.Equal(10.5, hecho.Authored.SafetySelections.Single().DesviadorLongitud);
        }

        [Fact]
        public void SIN_VINCULO_EL_VACIO_SE_NORMALIZA_COMO_HOY()
        {
            var rack = Familia.Rack(Familia.Desviador);
            rack.SafetySelections[0].DesviadorLongitud = null;

            var hecho = EscritoSinTocar(rack, Longitud, x: 12.0);

            Assert.True(hecho.IsSuccess, hecho.Error);
            Assert.Equal(18.0, hecho.Authored.SafetySelections.Single().DesviadorLongitud);
        }

        [Fact]
        public void LOS_DATOS_DESCONOCIDOS_DE_LA_ENTRADA_Y_LOS_DEMAS_DE_LA_PIEZA_SE_CONSERVAN()
        {
            var rack = ConTope(vinculado: true);
            rack.PropertyValues[Saque.PropertyId.Value].ExtensionData = Desconocido("entrada");
            rack.SafetySelections[1].TopeFondo = 0;
            rack.SafetySelections[1].TopeOffCells = new List<GridCellDocument> { new GridCellDocument { Frente = 0, Level = 0 } };
            var antes = Familia.Json(rack);

            var hecho = EscritoSinTocar(rack, Saque, x: 6.0);

            Assert.True(hecho.IsSuccess, hecho.Error);
            Assert.Equal(antes, Familia.Json(hecho.Authored));
            Assert.Equal("entrada", hecho.Authored.PropertyValues[Saque.PropertyId.Value].ExtensionData["deUnaVersionPosterior"].GetString());
        }
    }
}
