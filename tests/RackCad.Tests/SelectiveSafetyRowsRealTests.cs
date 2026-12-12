using System.Linq;
using System.Text.Json;
using RackCad.Application.Bom;
using RackCad.Application.Catalogs;
using RackCad.Application.Persistence;
using RackCad.Application.ProjectVariables;
using RackCad.Application.Systems.Selective;
using RackCad.Application.VentanaRackCad;
using RackCad.Domain.Systems.Selective;
using Xunit;
using static RackCad.Tests.PostPeralteCommitFixture;

namespace RackCad.Tests
{
    /// <summary>
    /// I-74 Lote 03 (P-L03-02, 04 y 13; Proposal V3 §§2.1 y 4.4; mapa de G3, §4.4): las tres filas de seguridad del catálogo de producción,
    /// con lo que se decidió de cada una escrito a mano, lo que mueve cada una y el desviador fuera de dominio.
    /// </summary>
    public class SelectiveSafetyRowsRealTests
    {
        private const string SaqueToken = "selective.safety.topeSaque";
        private const string LongitudToken = "selective.safety.desviadorLongitud";
        private const string PrimerNivelToken = "selective.safety.desviadorPrimerNivel";

        private static RackCatalog Catalogo => LinkedPropertyContractCases.Catalog;

        private static SelectiveLinkedContext Contexto => SelectiveLinkedContext.Of(Catalogo);

        /// <summary>Un rack nuevo del catálogo real con un tope y un desviador.</summary>
        private static SelectivePalletDesign Diseno(double longitud = 18.0, double primerNivel = 18.0)
        {
            var draft = SelectiveDraftEditor.CreateNew(Catalogo);
            Assert.True(draft.Design != null, draft.LastError);
            var postes = draft.Design.Bays.Count + 1;
            var tope = RackCadSafetyEdit.Fresh(SelectiveSafetyDefaults.TopeType, SelectiveLinkedFamilyFixture.Tope, RackCadSafetySystem.Selective, postes);
            var desviador = RackCadSafetyEdit.Fresh(SelectiveSafetyDefaults.DesviadorType, SelectiveLinkedFamilyFixture.Desviador, RackCadSafetySystem.Selective, postes);
            desviador.DesviadorLongitud = longitud;
            desviador.DesviadorPrimerNivelAltura = primerNivel;
            draft.Design.SafetySelections.Add(tope);
            draft.Design.SafetySelections.Add(desviador);
            return draft.Design;
        }

        private static SelectiveDesviadorPlan.Result Desviadores(SelectivePalletDesign design)
            => SelectiveDesviadorPlan.Build(new SelectiveGeometryResolver().Resolve(design, Catalogo), Catalogo);

        // ------------------------------------------------------------------ P-L03-02

        [Theory]
        [InlineData(SaqueToken, LinkedPropertyDomain.Positive, SelectiveSafetyDefaults.TopeType, "tope", "topes", SelectiveSafetyDefaults.TopeSaque,
            "Saque del tope", "el saque del tope", "su saque del tope", "un saque del tope", false,
            "saque", "Saque", "Cuánto sobresale el bloque. Mayor que cero.", 3)]
        [InlineData(LongitudToken, LinkedPropertyDomain.EvenIntegerAbove8, SelectiveSafetyDefaults.DesviadorType, "desviador", "desviadores",
            SelectiveSafetyDefaults.DesviadorLongitud,
            "Longitud del desviador", "la longitud del desviador", "su longitud del desviador", "una longitud del desviador", true,
            "length", "Longitud", "Entero par mayor de 8.", 4)]
        [InlineData(PrimerNivelToken, LinkedPropertyDomain.EvenIntegerAbove8, SelectiveSafetyDefaults.DesviadorType, "desviador", "desviadores",
            SelectiveSafetyDefaults.DesviadorPrimerNivelAltura,
            "Primer nivel del desviador", "el primer nivel del desviador", "su primer nivel del desviador", "un primer nivel del desviador", false,
            "first", "Primer nivel sobre el primer troquel", "Entero par mayor de 8. N1 existe aunque no haya larguero a piso.", 5)]
        public void LAS_TRES_FILAS_DECLARAN_LO_DECIDIDO(string token, LinkedPropertyDomain domain, string type, string noun, string plural, double fallback,
            string title, string withArticle, string possessive, string indefinite, bool feminine, string key, string label, string hint, int order)
        {
            var property = PropertyId.Parse(token);
            Assert.True(SelectiveLinkedProperties.All.TryGetDescriptor(property, out var fila), "El catálogo no tiene la fila '" + token + "'.");

            Assert.Equal((VariableType.Length, domain), (fila.VariableType, fila.Domain));
            var familia = Assert.IsType<SelectiveLinkedTarget.Family>(fila.Target);
            Assert.Equal((type, noun, plural, false, fallback), (familia.Type, familia.Noun, familia.Plural, familia.Feminine, familia.Fallback));
            Assert.Equal(new SelectiveLinkedText(title, withArticle, possessive, indefinite, feminine, order), fila.Text);
            Assert.Equal(new SelectiveLinkedField(property, key, label, "in", hint, order), fila.Field);
            Assert.Null(fila.Fit); // ninguna entra en el encaje de los medios frentes
        }

        // ------------------------------------------------------------------ P-L03-13

        [Theory]
        [InlineData(LongitudToken)]
        [InlineData(PrimerNivelToken)]
        public void UN_DESVIADOR_VINCULADO_A_10_5_ES_UN_DIAGNOSTICO_Y_NO_DIBUJA_18(string token)
        {
            var dibujado = Rack(Diseno(), RackA, (token, X));

            var resuelto = new SelectiveEffectiveDesignResolver().Resolve(dibujado, Registry(10.5), Contexto);

            Assert.Equal(SelectiveEffectiveOutcome.BrokenProjectVariableReference, resuelto.Outcome);
            Assert.Null(resuelto.Design); // sin diseño no hay dibujo ni despiece, tampoco con el respaldo
            Assert.EndsWith("propiedad '" + token + "': el valor queda fuera de dominio: debe ser un entero par mayor de 8.", resuelto.Error);

            var abierto = SelectiveEditorOpen.Resolve(dibujado, Read(Registry(10.5)), Contexto);
            Assert.False(abierto.IsOpen);
            Assert.Null(abierto.Design);
            Assert.Equal(resuelto.Error, abierto.Error);
        }

        [Fact]
        public void EL_LITERAL_HEREDADO_10_5_DIBUJA_18_Y_SE_CONSERVA()
        {
            var dibujado = Rack(Diseno(longitud: 10.5, primerNivel: 10.5), RackA);
            var abierto = SelectiveEditorOpen.Resolve(dibujado, Read(Registry(1.0)), Contexto);
            Assert.True(abierto.IsOpen, abierto.Error);

            var borrador = new SelectiveDraftEditor(Contexto);
            Assert.True(borrador.LoadFrom(abierto.Design, abierto.LinkedPropertyStates, dibujado.Name), borrador.LastError);

            // Se dibuja lo mismo que con 18 y 18.
            var plan = Desviadores(borrador.Design);
            Assert.Equal((18.0, 18.0), (plan.Longitud, plan.FirstLevelHeight));
            Assert.Equal(Desviadores(Diseno()).Spots.Select(spot => (spot.PostIndex, spot.Level, spot.Y)), plan.Spots.Select(spot => (spot.PostIndex, spot.Level, spot.Y)));

            // Y escribir sin tocar nada conserva el 10.5.
            var escrito = LinkedPropertyReconciler.Reconcile(dibujado, borrador.Design, borrador.LinkedPropertyFinalStates, Read(Registry(1.0)), RackA, dibujado.Name, Contexto);
            Assert.True(escrito.IsSuccess, escrito.Error);
            var desviador = escrito.Authored.SafetySelections.Single(selection => selection.ElementId == SelectiveLinkedFamilyFixture.Desviador);
            Assert.Equal((10.5, 10.5), (desviador.DesviadorLongitud, desviador.DesviadorPrimerNivelAltura));
        }

        // ------------------------------------------------------------------ P-L03-04

        /// <summary>El saque y el primer nivel solo mueven el dibujo; la longitud, también el despiece. Ninguna toca a las otras dos.</summary>
        [Fact]
        public void LAS_TRES_MUEVEN_LO_QUE_DICEN()
        {
            var dibujado = Rack(Diseno(), RackA, (SaqueToken, X), (LongitudToken, Y), (PrimerNivelToken, H));

            (double Saque, double Longitud, double Altura, double[] N1, double[] Otros, string Despiece) Con(double saque, double longitud, double primerNivel)
            {
                var resuelto = new SelectiveEffectiveDesignResolver().Resolve(dibujado, Registry(saque, longitud, primerNivel), Contexto);
                Assert.True(resuelto.IsSuccess, resuelto.Error);
                var system = new SelectiveGeometryResolver().Resolve(resuelto.Design, Catalogo);
                var tope = SelectiveSafetyFamilies.SelectedOfType(system.SafetySelections, Catalogo.SafetyElements, SelectiveSafetyDefaults.TopeType);
                var plan = SelectiveDesviadorPlan.Build(system, Catalogo);
                return (SelectiveTopePlacement.Saque(tope), plan.Longitud, plan.FirstLevelHeight,
                    plan.Spots.Where(spot => spot.Level == 0).Select(spot => spot.Y).ToArray(),
                    plan.Spots.Where(spot => spot.Level > 0).Select(spot => spot.Y).ToArray(),
                    JsonSerializer.Serialize(SelectiveBomBuilder.Build(system, Catalogo).Components));
            }

            var antes = Con(6.0, 20.0, 22.0);
            Assert.Equal((6.0, 20.0, 22.0), (antes.Saque, antes.Longitud, antes.Altura));
            Assert.NotEmpty(antes.N1);
            Assert.NotEmpty(antes.Otros);

            var saque = Con(8.0, 20.0, 22.0);
            Assert.Equal((8.0, 20.0, 22.0), (saque.Saque, saque.Longitud, saque.Altura));
            Assert.Equal(antes.N1.Concat(antes.Otros), saque.N1.Concat(saque.Otros));
            Assert.Equal(antes.Despiece, saque.Despiece);

            var longitud = Con(6.0, 24.0, 22.0);
            Assert.Equal((6.0, 24.0, 22.0), (longitud.Saque, longitud.Longitud, longitud.Altura));
            Assert.Equal(antes.N1.Concat(antes.Otros), longitud.N1.Concat(longitud.Otros));
            Assert.NotEqual(antes.Despiece, longitud.Despiece);

            var primerNivel = Con(6.0, 20.0, 26.0);
            Assert.Equal((6.0, 20.0, 26.0), (primerNivel.Saque, primerNivel.Longitud, primerNivel.Altura));
            Assert.Equal(antes.N1.Select(y => y + 4.0), primerNivel.N1); // N1 sube lo mismo; los demás niveles siguen en su larguero
            Assert.Equal(antes.Otros, primerNivel.Otros);
            Assert.Equal(antes.Despiece, primerNivel.Despiece);
        }
    }
}
