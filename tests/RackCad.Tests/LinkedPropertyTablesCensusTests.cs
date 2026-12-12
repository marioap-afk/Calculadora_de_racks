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

        private static PropertyId[] Catalogo()
            => SelectiveLinkedProperties.All.Ordered().Select(descriptor => descriptor.PropertyId).ToArray();

        [Fact]
        public void CADA_FILA_DECLARA_SU_TEXTO_SU_CAMPO_Y_SU_DESTINO()
        {
            var filas = SelectiveLinkedProperties.All.Ordered();

            Assert.All(filas, fila =>
            {
                Assert.True(fila.Text != null, fila.PropertyId + " no declara su texto");
                Assert.All(
                    new[] { fila.Text.Title, fila.Text.WithArticle, fila.Text.Possessive, fila.Text.Indefinite },
                    forma => Assert.False(string.IsNullOrWhiteSpace(forma)));

                Assert.True(fila.Field != null, fila.PropertyId + " no declara su campo");
                Assert.Equal(fila.PropertyId, fila.Field.Property);
                Assert.False(string.IsNullOrWhiteSpace(fila.Field.Key));
                Assert.False(string.IsNullOrWhiteSpace(fila.Field.Unit));

                Assert.IsType<SelectiveLinkedTarget.Rack>(fila.Target); // las tres de hoy; la primera de familia es de G3
                Assert.True(fila.Fit == null || !string.IsNullOrWhiteSpace(fila.Fit.Cause));
            });

            // Dos filas con el mismo orden o la misma clave se listarian al azar o chocarian en la ventana.
            Assert.Equal(Enumerable.Range(0, filas.Count), filas.Select(fila => fila.Text.Order).OrderBy(orden => orden));
            Assert.Equal(Enumerable.Range(0, filas.Count), filas.Select(fila => fila.Field.Order).OrderBy(orden => orden));
            Assert.Equal(filas.Count, filas.Select(fila => fila.Field.Key).Distinct().Count());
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
                SelectiveLinkedPropertyLabels.Fields);
            Assert.All(SelectiveLinkedProperties.All.Ordered(), fila => Assert.Contains(fila.Field, SelectiveLinkedPropertyLabels.Fields));
        }

        [Fact]
        public void LAS_ETIQUETAS_Y_LOS_INPUTS_SON_LOS_DE_LAS_FILAS()
        {
            var filas = SelectiveLinkedProperties.All.Ordered();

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
            Assert.Equal(filas.OrderBy(fila => fila.Text.Order).Select(fila => fila.PropertyId), SelectiveLinkedPropertyLabels.Known);

            Assert.Equal(
                filas.Where(fila => fila.Fit != null).OrderBy(fila => fila.Fit.Order).Select(fila => fila.PropertyId),
                SelectiveSplitFitGuard.Inputs);
            Assert.Equal(new[] { Peralte, Horizontal }, SelectiveSplitFitGuard.Inputs);
        }

        [Fact]
        public void VALUEOF_Y_PUTVALUE_CUBREN_EL_CATALOGO_Y_SOLO_TOCAN_SU_PROPIEDAD()
        {
            var catalog = JsonRackCatalogProvider.FromBaseDirectory().Load();
            var valores = new[] { (Id: Vertical, Valor: 5.25), (Id: Horizontal, Valor: 2.5), (Id: Peralte, Valor: 3.5) };

            foreach (var descriptor in SelectiveLinkedProperties.All.Ordered())
            {
                var borrador = SelectiveDraftEditor.CreateNew(catalog);
                var antes = Catalogo().ToDictionary(id => id, id => borrador.ValueOf(id));
                var nuevo = valores.Single(par => par.Id == descriptor.PropertyId).Valor;

                borrador.PutValue(descriptor.PropertyId, nuevo);
                Assert.True(borrador.Recompose(), borrador.LastError);

                Assert.Equal(nuevo, borrador.ValueOf(descriptor.PropertyId));
                Assert.Equal(descriptor.ReadEffective(borrador.Design), borrador.ValueOf(descriptor.PropertyId));
                foreach (var otra in Catalogo().Where(id => id != descriptor.PropertyId))
                {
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

            // El orden de enumeracion vigente: vertical, horizontal, peralte; despues cualquier otra.
            Assert.Equal(new[] { Vertical, Horizontal, Peralte }, SelectiveLinkedPropertyLabels.Known.ToArray());
            var otra = PropertyId.Parse("selective.otraCosa");
            Assert.Equal(
                new[] { Vertical, Horizontal, Peralte, otra },
                SelectiveLinkedPropertyLabels.Ordered(new[] { otra, Peralte, Horizontal, Vertical }).ToArray());
        }
    }
}
