using System.Linq;
using RackCad.Application.Catalogs;
using RackCad.Application.ProjectVariables;
using RackCad.Application.VentanaRackCad;
using Xunit;

namespace RackCad.Tests
{
    /// <summary>
    /// I-74 Lote 02 (Proposal V3 §§2, 4.5; P-L02-18, P-L02-19) — los censos de las tablas nuevas contra el catalogo cerrado.
    ///
    /// <para>
    /// El catalogo no gana entradas (L-01). Lo que se censa es que cada tabla nueva lo cubre EXACTAMENTE: la de etiquetas, el par
    /// <c>ValueOf</c>/<c>PutValue</c> del borrador, y que <c>SelectiveSplitFitGuard.Inputs</c> es un subconjunto suyo con el peralte y la
    /// tolerancia, en ese orden. La tabla de etiquetas es la unica: titulo, forma con articulo, forma posesiva y orden de enumeracion.
    /// </para>
    /// <para>
    /// I-74 Lote 03 (Proposal V3 §2.1; P-L03-02) — esas tablas ya no se escriben aparte: cada dato es de su FILA del catalogo, y las
    /// etiquetas, los campos de la ventana y los <c>Inputs</c> se derivan de ella con el contenido y el orden de siempre.
    /// </para>
    /// </summary>
    public class LinkedPropertyTablesCensusTests
    {
        private static readonly PropertyId Vertical = ProjectPropertyIds.SelectiveVerticalClearance;
        private static readonly PropertyId Horizontal = ProjectPropertyIds.SelectivePalletTolerance;
        private static readonly PropertyId Peralte = ProjectPropertyIds.SelectivePostPeralte;

        // El catalogo entero: las filas del rack y de sus familias, y las de un elemento (I-74 Lote 04, ADR-0056).
        private static readonly System.Collections.Generic.IReadOnlyList<SelectiveLinkedPropertyDescriptor> Filas =
            SelectiveLinkedProperties.All.Ordered().Concat(SelectiveLinkedProperties.All.OfElements()).ToList();

        [Fact]
        public void CADA_FILA_DECLARA_SU_TEXTO_SU_CAMPO_Y_SU_DESTINO()
        {
            var filas = Filas;

            Assert.All(filas, fila =>
            {
                Assert.True(fila.Text != null, fila.PropertyId + " no declara su texto");
                Assert.All(
                    new[] { fila.Text.Title, fila.Text.WithArticle, fila.Text.Possessive, fila.Text.Indefinite },
                    forma => Assert.False(string.IsNullOrWhiteSpace(forma)));

                // La de un elemento no declara campo: la ventana le da el que ya tenia su medida. También la de un elemento de una familia
                // (I-74 Lote 09, ADR-0062): el tope y la parrilla de una casilla tienen el suyo junto a su casilla.
                Assert.True((fila.Field == null) == (fila.Target is SelectiveLinkedTarget.Place or SelectiveLinkedTarget.FamilyPlace),
                    fila.PropertyId + " no declara su campo");
                if (fila.Field != null)
                {
                    Assert.Equal(fila.PropertyId, fila.Field.Property);
                    Assert.False(string.IsNullOrWhiteSpace(fila.Field.Key));
                    // Un sí/no (I-74 Lote 06, ADR-0058), una elección (Lote 07, ADR-0059) y un número (Lote 08, ADR-0060) no tienen unidad; una
                    // medida, sí.
                    Assert.Equal(LinkedPropertyDomains.InWords(fila.Domain) || LinkedPropertyDomains.IsUnitless(fila.Domain), string.IsNullOrWhiteSpace(fila.Field.Unit));
                }

                // Vive en el rack o en una familia de seguridad, que dice su tipo, sus nombres y un respaldo que su dominio admite.
                if (fila.Target is SelectiveLinkedTarget.Family familia)
                {
                    Assert.All(new[] { familia.Type, familia.Noun, familia.Plural }, nombre => Assert.False(string.IsNullOrWhiteSpace(nombre)));
                    // La variante (I-74 Lote 07) no tiene respaldo: una familia que está trae siempre la suya.
                    Assert.True(
                        LinkedPropertyDomains.Accepts(fila.Domain, familia.Fallback) || (familia.EmptyIsAutomatic && familia.Fallback == 0.0)
                        || (fila.Domain == LinkedPropertyDomain.Choice && familia.Fallback == 0.0),
                        fila.PropertyId + " tiene un respaldo fuera de su dominio");
                }
                else if (fila.Target is SelectiveLinkedTarget.Place lugar)
                {
                    Assert.True(System.Enum.IsDefined(lugar.Kind));
                }
                else if (fila.Target is SelectiveLinkedTarget.FamilyPlace elemento)
                {
                    Assert.All(new[] { elemento.Type, elemento.Noun, elemento.Plural }, nombre => Assert.False(string.IsNullOrWhiteSpace(nombre)));
                    Assert.True(System.Enum.IsDefined(elemento.Kind));
                    Assert.Null(elemento.At); // la fila del catálogo no es de ninguna casilla
                }
                else
                {
                    Assert.IsType<SelectiveLinkedTarget.Rack>(fila.Target);
                }

                Assert.True(fila.Fit == null || !string.IsNullOrWhiteSpace(fila.Fit.Cause));
            });

            // Dos filas con el mismo orden o la misma clave se listarian al azar o chocarian en la ventana.
            Assert.Equal(Enumerable.Range(0, filas.Count), filas.Select(fila => fila.Text.Order).OrderBy(orden => orden));
            var campos = filas.Where(fila => fila.Field != null).Select(fila => fila.Field).ToList();
            Assert.Equal(Enumerable.Range(0, campos.Count), campos.Select(campo => campo.Order).OrderBy(orden => orden));
            Assert.Equal(campos.Count, campos.Select(campo => campo.Key).Distinct().Count());
        }

        [Fact]
        public void LOS_CAMPOS_DE_LA_VENTANA_SALEN_DE_LAS_FILAS()
        {
            Assert.Equal(
                new[]
                {
                    new SelectiveLinkedField(Horizontal, "tolerance", null, "in", "A los lados de cada tarima.", 0),
                    new SelectiveLinkedField(Vertical, "clearance", null, "in", "Sobre cada tarima.", 1),
                    new SelectiveLinkedField(Peralte, "peralte", null, "in", null, 2),
                },
                SelectiveLinkedPropertyLabels.Fields.Take(3)); // las de «Rack»; detras, las demas filas en su orden
            Assert.Equal(
                SelectiveLinkedProperties.All.Ordered().Select(fila => fila.Field).OrderBy(campo => campo.Order), SelectiveLinkedPropertyLabels.Fields);
            Assert.All(SelectiveLinkedProperties.All.Ordered(), fila => Assert.Contains(fila.Field, SelectiveLinkedPropertyLabels.Fields));
        }

        [Fact]
        public void LAS_ETIQUETAS_Y_LOS_INPUTS_SON_LOS_DE_LAS_FILAS()
        {
            var filas = Filas;

            Assert.All(filas, fila =>
            {
                var id = fila.PropertyId;
                Assert.True(SelectiveLinkedPropertyLabels.IsKnown(id));
                Assert.Equal(fila.Text?.Title, SelectiveLinkedPropertyLabels.Title(id));
                Assert.Equal(fila.Text?.WithArticle, SelectiveLinkedPropertyLabels.WithArticle(id));
                Assert.Equal(fila.Text?.Possessive, SelectiveLinkedPropertyLabels.Possessive(id));
                Assert.Equal(fila.Text?.Indefinite, SelectiveLinkedPropertyLabels.Indefinite(id));
                Assert.Equal(fila.Text?.Feminine, SelectiveLinkedPropertyLabels.IsFeminine(id));
                Assert.Equal(fila.Text?.Order, SelectiveLinkedPropertyLabels.Order(id));
            });
            // I-74 Lotes 15 y 17 (ADR-0064): después de las del Selectivo, las del catálogo de Dinámico y las del de Push Back, en el orden de su página.
            Assert.Equal(filas.OrderBy(fila => fila.Text.Order).Select(fila => fila.PropertyId).Concat(DynamicLinkedProperties.All).Concat(PushBackLinkedProperties.All)
                    .Concat(CantileverLinkedProperties.All).Concat(CamaLinkedProperties.All).Concat(CabeceraLinkedProperties.All)
                    .Concat(SystemTemplateLinkedProperties.Catalogue.Select(fila => fila.PropertyId)) // I-74 Lote 21: y las de las plantillas de frente y nivel
                    .Concat(PickTowerLinkedProperties.All), // I-79 Lote 8
                SelectiveLinkedPropertyLabels.Known);

            Assert.Equal(
                new[]
                {
                    Peralte, Horizontal, SelectiveElementMeasures.PalletFront, SelectiveElementMeasures.BeamLength, SelectiveElementMeasures.OwnPostPeralte,
                    SelectiveElementMeasures.PalletCount, // I-74 Lote 08: más tarimas alargan el larguero
                    SelectiveElementMeasures.SegmentLength, // I-74 Lote 10: los tramos se reparten el frente
                },
                filas.Where(fila => fila.Fit != null).OrderBy(fila => fila.Fit.Order).Select(fila => fila.PropertyId));
            Assert.Equal(new[] { Peralte, Horizontal }, SelectiveSplitFitGuard.Inputs); // las del rack entero; las de un elemento, con su lugar
            Assert.All(LinkedPropertyContractCases.ElementTokens, token =>
                Assert.Equal(filas.Single(fila => token.StartsWith(fila.PropertyId.Value + "@", System.StringComparison.Ordinal)).Fit != null, SelectiveSplitFitGuard.Enters(token)));
        }

        [Fact]
        public void VALUEOF_Y_PUTVALUE_CUBREN_EL_CATALOGO_Y_SOLO_TOCAN_SU_PROPIEDAD()
        {
            var catalog = JsonRackCatalogProvider.FromBaseDirectory().Load();
            var valores = new[] { (Id: Vertical, Valor: 5.25), (Id: Horizontal, Valor: 2.5), (Id: Peralte, Valor: 3.5) };
            var deRack = SelectiveLinkedProperties.All.Ordered().Where(fila => fila.Target is SelectiveLinkedTarget.Rack).ToArray(); // las que ValueOf lleva

            foreach (var descriptor in deRack)
            {
                var borrador = SelectiveDraftEditor.CreateNew(catalog);
                var antes = deRack.ToDictionary(fila => fila.PropertyId, fila => borrador.ValueOf(fila.PropertyId));
                // Un sí/no (I-74 Lote 06) pasa al contrario del que trae el rack nuevo; una elección (Lote 07), a otra opción de su lista
                // cuando el catálogo tiene otra.
                var nuevo = descriptor.Domain == LinkedPropertyDomain.YesNo
                    ? 1.0 - antes[descriptor.PropertyId]
                    : descriptor.Domain == LinkedPropertyDomain.Choice
                        ? SelectiveChoiceOffers.OptionsIn(descriptor.VariableType, SelectiveLinkedContext.Of(catalog).WithDimensionStyles(new[] { "Standard" })).Select(option => ChoiceCodes.Of(option.Text))
                            .OrderBy(code => code == antes[descriptor.PropertyId] ? 1 : 0).First()
                    // Un número sin unidad (Lote 08): uno más que el del rack nuevo; los fondos, 2.
                    : LinkedPropertyDomains.IsUnitless(descriptor.Domain) ? antes[descriptor.PropertyId] + 1.0
                    : valores.Single(par => par.Id == descriptor.PropertyId).Valor;

                borrador.PutValue(descriptor.PropertyId, nuevo);
                Assert.True(borrador.Recompose(), borrador.LastError);

                Assert.Equal(nuevo, borrador.ValueOf(descriptor.PropertyId));
                Assert.Equal(descriptor.ReadEffective(borrador.Design), borrador.ValueOf(descriptor.PropertyId));
                foreach (var otra in antes.Keys.Where(id => id != descriptor.PropertyId))
                {
                    // El tipo de cabecera (I-74 Lote 18) trae su poste y el peralte de ese poste: es de la estructura.
                    if (descriptor.PropertyId == SelectiveChoiceProperties.HeaderType && (otra == SelectiveChoiceProperties.Post || otra == Peralte)) continue;
                    Assert.Equal(antes[otra], borrador.ValueOf(otra));
                }
            }
        }

        [Fact]
        public void LA_TABLA_DA_TITULO_ARTICULO_Y_POSESIVO_Y_EL_ORDEN_DE_ENUMERACION()
        {
            Assert.Equal("Holgura vertical", SelectiveLinkedPropertyLabels.Title(Vertical));
            Assert.Equal("la holgura vertical", SelectiveLinkedPropertyLabels.WithArticle(Vertical));
            Assert.Equal("su holgura vertical", SelectiveLinkedPropertyLabels.Possessive(Vertical));

            Assert.Equal("Holgura horizontal", SelectiveLinkedPropertyLabels.Title(Horizontal));
            Assert.Equal("la holgura horizontal", SelectiveLinkedPropertyLabels.WithArticle(Horizontal));
            Assert.Equal("su holgura horizontal", SelectiveLinkedPropertyLabels.Possessive(Horizontal));

            Assert.Equal("Peralte del poste", SelectiveLinkedPropertyLabels.Title(Peralte));
            Assert.Equal("el peralte del poste", SelectiveLinkedPropertyLabels.WithArticle(Peralte));
            Assert.Equal("su peralte", SelectiveLinkedPropertyLabels.Possessive(Peralte));

            // El orden de enumeracion vigente: vertical, horizontal, peralte, las demas filas de la bateria y, despues, cualquier otra.
            var conocidas = SelectiveLinkedPropertyLabels.Known.ToArray();
            Assert.Equal(new[] { Vertical, Horizontal, Peralte }, conocidas.Take(3));
            Assert.Equal(
                LinkedPropertyContractCases.CatalogTokens.Concat(LinkedPropertyContractCases.CatalogElementRows)
                    .Concat(DynamicLinkedProperties.All.Concat(PushBackLinkedProperties.All).Concat(CantileverLinkedProperties.All).Concat(CamaLinkedProperties.All).Concat(CabeceraLinkedProperties.All).Concat(PickTowerLinkedProperties.All).Concat(SystemTemplateLinkedProperties.Catalogue.Select(fila => fila.PropertyId)).Select(id => id.Value)).OrderBy(token => token, System.StringComparer.Ordinal),
                conocidas.Select(id => id.Value).OrderBy(token => token, System.StringComparer.Ordinal));
            var otra = PropertyId.Parse("selective.otraCosa");
            Assert.Equal(conocidas.Append(otra), SelectiveLinkedPropertyLabels.Ordered(conocidas.Reverse().Prepend(otra)).ToArray());
        }
    }
}
