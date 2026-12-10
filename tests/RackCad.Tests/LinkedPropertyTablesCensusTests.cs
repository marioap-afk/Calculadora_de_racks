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
    /// </summary>
    public class LinkedPropertyTablesCensusTests
    {
        private static readonly PropertyId Vertical = ProjectPropertyIds.SelectiveVerticalClearance;
        private static readonly PropertyId Horizontal = ProjectPropertyIds.SelectivePalletTolerance;
        private static readonly PropertyId Peralte = ProjectPropertyIds.SelectivePostPeralte;

        private static PropertyId[] Catalogo()
            => SelectiveLinkedProperties.All.Ordered().Select(descriptor => descriptor.PropertyId).ToArray();

        [Fact]
        public void LAS_ETIQUETAS_CUBREN_EXACTAMENTE_EL_CATALOGO()
        {
            var catalogo = Catalogo();

            Assert.Equal(
                catalogo.OrderBy(id => id.Value, System.StringComparer.Ordinal),
                SelectiveLinkedPropertyLabels.Known.OrderBy(id => id.Value, System.StringComparer.Ordinal));
            Assert.All(catalogo, id =>
            {
                Assert.True(SelectiveLinkedPropertyLabels.IsKnown(id));
                Assert.False(string.IsNullOrWhiteSpace(SelectiveLinkedPropertyLabels.Title(id)));
                Assert.False(string.IsNullOrWhiteSpace(SelectiveLinkedPropertyLabels.WithArticle(id)));
                Assert.False(string.IsNullOrWhiteSpace(SelectiveLinkedPropertyLabels.Possessive(id)));
            });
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
        public void INPUTS_ESTA_EN_EL_CATALOGO_Y_ES_EL_PERALTE_Y_LA_TOLERANCIA()
        {
            var catalogo = Catalogo();

            Assert.All(SelectiveSplitFitGuard.Inputs, input => Assert.Contains(input, catalogo));
            Assert.Equal(new[] { Peralte, Horizontal }, SelectiveSplitFitGuard.Inputs.ToArray());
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
