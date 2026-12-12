using System.Linq;
using RackCad.Application.Catalogs;
using RackCad.Application.ComputedParameters;
using RackCad.Application.Persistence;
using RackCad.Application.ProjectVariables;
using RackCad.Application.Systems.Selective;
using RackCad.Application.VentanaRackCad;
using RackCad.Application.Workspace;
using RackCad.Domain.Systems.Selective;
using Xunit;
using Fixture = RackCad.Tests.PostPeralteCommitFixture;

namespace RackCad.Tests
{
    /// <summary>
    /// I-74 Lote 03 G2 (P-L03-01, 08 y 09; Proposal V3 §§2.3 y 5): cada ruta decide con las filas y los productos del contexto que recibe. Un
    /// vinculo de familia sin productos falla en todas; un rack sin ninguno da lo mismo con y sin ellos.
    /// </summary>
    public class SelectiveLinkedContextRoutesTests
    {
        private const string Parrilla = LinkedPropertyContractCases.ParrillaFrenteToken;
        private const string SinPiezas = "El catálogo de productos no trae ninguna pieza de seguridad. Puede que no se haya podido leer";

        private static readonly SelectivePalletDesignStore Store = new SelectivePalletDesignStore();

        private static SelectiveLinkedContext Con => LinkedPropertyContractCases.ParrillaFrenteContext;

        /// <summary>Las mismas filas, con un catalogo que no trae ninguna pieza de seguridad.</summary>
        private static SelectiveLinkedContext Sin
            => new SelectiveLinkedContext(Con.Properties, new RackCatalog { PostProfiles = Con.Products.PostProfiles, BeamProfiles = Con.Products.BeamProfiles });

        private static ProjectVariablesDocument Registro(double x) => Fixture.Registry(x);

        private static ProjectVariablesReadResult Leido(double x) => Fixture.Read(Registro(x));

        /// <summary>
        /// Lo que da la ruta con <paramref name="contexto"/> (nulo si no da nada) y lo que dice. La escritura lleva lo que la ventana observo al
        /// abrir con los productos.
        /// </summary>
        private static (string Da, string Dice) Pasa(string ruta, SelectivePalletDesignDocument rack, string propiedad, double x, SelectiveLinkedContext contexto)
        {
            var json = Store.Serialize(rack);
            var vistas = new[] { Fixture.View(rack) };
            string Documentos(SelectivePalletDesignDocument guardado, SelectivePalletDesign efectivo)
                => Store.Serialize(guardado) + Store.Serialize(SelectivePalletDesignDocument.From(efectivo, null, null));

            switch (ruta)
            {
                case "abrir":
                {
                    var leido = RackDoorRules.AnswerForSelectiveOpen(1, rack.Id, RackEmbedDocument.KindSelective, json, Leido(x), contexto);
                    return (leido.Opens ? leido.EffectiveDesignJson : null, leido.Reason);
                }
                case "reconciliar":
                {
                    var abierto = SelectiveEditorOpen.Resolve(rack, Leido(x), Con);
                    var hecho = LinkedPropertyReconciler.Reconcile(rack, abierto.Design ?? rack.ToDomain(), abierto.LinkedPropertyStates, Leido(x), rack.Id, rack.Name, contexto);
                    return (hecho.IsSuccess ? Documentos(hecho.Authored, hecho.Effective) : null, hecho.Error);
                }
                case "observar":
                {
                    var abierto = SelectiveEditorOpen.Resolve(rack, Leido(x), contexto);
                    var vinculado = PropertyId.Parse(propiedad);
                    return (SelectiveOpeningObservation.Observe(abierto, contexto)?.TryGet(vinculado, out var visto) == true ? visto.ToString() : null, abierto.Error);
                }
                case "exportar":
                {
                    var hecho = SelectiveLibraryExport.Materialize(rack, Registro(x), contexto);
                    return (hecho.Document == null ? null : Store.Serialize(hecho.Document), hecho.Error);
                }
                case "confirmar":
                {
                    var sobre = new RackEmbedDocument { Kind = RackEmbedDocument.KindSelective, View = RackEmbedDocument.ViewFrontal, Section = -1, Id = rack.Id, Name = rack.Name, Design = json };
                    return (RackDoorRules.ConfirmSelectiveWrite(1, rack.Id, json, true, new[] { new RackSiblingView("D1", sobre) }, Leido(x), contexto)?.EffectiveDesignJson, null);
                }
                case "vincular":
                {
                    var hecho = SelectiveBindingIntentPreflight.Run(SelectiveBindingIntent.Link(rack.Id, propiedad, VariableId.Parse(Fixture.X)), Registro(x), vistas, contexto);
                    return (hecho.IsSuccess ? Documentos(hecho.Plan.RackMutations.Single().AuthoredOutput, hecho.Plan.RackMutations.Single().EffectiveOutput) : null, hecho.Error);
                }
                case "escribir":
                {
                    var abierto = SelectiveEditorOpen.Resolve(rack, Leido(x), Con);
                    var escritura = new SelectiveDoorWrite(1, new SessionId(7), rack.Id, rack.Name, abierto.Design ?? rack.ToDomain(), null,
                        abierto.LinkedPropertyStates, Opening: SelectiveOpeningObservation.Observe(abierto, Con));
                    var plan = RackDoorRules.PlanSelectiveApply(RackEmbedDocument.KindSelective, json, Leido(x), escritura, contexto);
                    return (plan.CanWrite ? Store.Serialize(plan.Saved) : null, plan.Reason);
                }
                default:
                {
                    var juicio = RecoveryAssessment.Assess(Registro(x), vistas, rack.Id, propiedad, contexto);
                    return (juicio.SourceClassification == "Healthy" ? "Healthy" : null, string.Join(" ", juicio.BlockingReasonData));
                }
            }
        }

        [Theory]
        [InlineData("abrir")]
        [InlineData("reconciliar")]
        [InlineData("observar")]
        [InlineData("exportar")]
        [InlineData("confirmar")]
        [InlineData("vincular")]
        [InlineData("escribir")]
        [InlineData("recuperar")]
        public void SIN_PRODUCTOS_UN_VINCULO_DE_FAMILIA_FALLA_EN_CADA_RUTA(string ruta)
        {
            var caso = LinkedPropertyContractCases.Of(Parrilla);
            var rack = caso.Linked();

            var con = Pasa(ruta, rack, Parrilla, caso.Valid, Con);
            Assert.True(con.Da != null, "Con productos: " + (con.Dice ?? "nada"));

            var sin = Pasa(ruta, rack, Parrilla, caso.Valid, Sin);
            Assert.Null(sin.Da);
            if (ruta != "confirmar") Assert.Contains(SinPiezas, sin.Dice); // la confirmacion no dice por que
        }

        [Fact]
        public void LAS_METRICAS_SIN_PRODUCTOS_DAN_CATALOGO_NO_DISPONIBLE()
        {
            var caso = LinkedPropertyContractCases.Of(Parrilla);

            var resultado = new RackMetricResolutionSide().Resolve(caso.Linked(), Leido(caso.Valid), RackCatalogInput.LoadFailed());

            Assert.Equal(RackMetricResolutionOutcome.CatalogUnavailable, resultado.Outcome);
        }

        [Theory]
        [InlineData("abrir")]
        [InlineData("reconciliar")]
        [InlineData("observar")]
        [InlineData("exportar")]
        [InlineData("confirmar")]
        [InlineData("vincular")]
        [InlineData("escribir")]
        [InlineData("recuperar")]
        public void SIN_ENTRADAS_DE_FAMILIA_DA_LO_MISMO_CON_Y_SIN_PRODUCTOS(string ruta)
        {
            // La parrilla esta puesta, sin vinculo; el peralte si lo tiene.
            var rack = Fixture.Rack(LinkedPropertyContractCases.Of(Parrilla).Design(45.0), Fixture.RackA, (Fixture.PeralteToken, Fixture.X));

            var con = Pasa(ruta, rack, Fixture.PeralteToken, 3.5, Con);

            Assert.True(con.Da != null, con.Dice);
            Assert.Equal(con, Pasa(ruta, rack, Fixture.PeralteToken, 3.5, Sin));
        }

        /// <summary>Quitar el vinculo escribe en la pieza que gobierna, y sin productos no se sabe cual es: no se quita en silencio.</summary>
        [Fact]
        public void SIN_PRODUCTOS_TAMPOCO_SE_QUITA_UN_VINCULO_DE_FAMILIA()
        {
            var caso = LinkedPropertyContractCases.Of(Parrilla);
            var rack = caso.Linked();
            var abierto = SelectiveEditorOpen.Resolve(rack, Leido(caso.Valid), Con);
            var finales = abierto.LinkedPropertyStates.ToDictionary(par => par.Key, par => par.Value);
            finales[PropertyId.Parse(Parrilla)] = LinkedPropertyEditState.Literal(caso.Valid);
            LinkedPropertyReconciliation Quita(SelectiveLinkedContext contexto)
                => LinkedPropertyReconciler.Reconcile(rack, abierto.Design, finales, Leido(caso.Valid), rack.Id, rack.Name, contexto);

            var con = Quita(Con);
            Assert.True(con.IsSuccess, con.Error);
            Assert.False(con.Authored.HasBindingEntry(PropertyId.Parse(Parrilla)));

            var sin = Quita(Sin);
            Assert.False(sin.IsSuccess);
            Assert.Contains(SinPiezas, sin.Error);
        }

        [Fact]
        public void EL_CATALOGO_DEL_CONTEXTO_DECIDE_QUE_OPCIONES_HAY()
        {
            var fondo = PropertyId.Parse(LinkedPropertyContractCases.PalletDepthToken);

            var conLaFila = LinkedPropertyOptions.ForProperty(fondo, Leido(42.0), LinkedPropertyContractCases.PalletDepthContext);
            Assert.True(conLaFila.IsUsable, conLaFila.Error);
            Assert.Equal(Fixture.X, Assert.Single(conLaFila.Options).VariableId.Value);

            var sinLaFila = LinkedPropertyOptions.ForProperty(fondo, Leido(42.0), Con);
            Assert.False(sinLaFila.IsUsable);
            Assert.Contains("no es vinculable", sinLaFila.Error);

            // La lectura de la puerta las trae para cada fila del contexto, y solo para ellas.
            var rack = LinkedPropertyContractCases.Of(LinkedPropertyContractCases.PalletDepthToken).Linked();
            var leido = RackDoorRules.AnswerForSelectiveOpen(1, rack.Id, RackEmbedDocument.KindSelective, Store.Serialize(rack), Leido(42.0),
                LinkedPropertyContractCases.PalletDepthContext);
            Assert.Equal(LinkedPropertyContractCases.PalletDepthContext.Properties.Ordered().Select(fila => fila.PropertyId), leido.LinkedOptions.Keys);
        }
    }
}
