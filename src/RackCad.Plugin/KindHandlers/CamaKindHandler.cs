using Autodesk.AutoCAD.ApplicationServices;
using Autodesk.AutoCAD.DatabaseServices;
using RackCad.Application.Bom;
using RackCad.Application.Catalogs;
using RackCad.Application.Persistence;
using RackCad.Application.ProjectVariables;
using RackCad.Application.Systems.Dynamic;
using RackCad.Application.Systems.FlowBed;
using RackCad.Domain.Systems.FlowBed;

namespace RackCad.Plugin.KindHandlers
{
    /// <summary>Cama de rodamiento (flow bed) rack. Façade over the existing cama edit entry point and BOM pipeline;
    /// the bodies are moved verbatim from the former RACKEDITAR / RACKBOMTOTAL switches. The cama design carries no
    /// display identity of its own, so an independent copy's restamp is a no-op (the envelope name is enough).</summary>
    internal sealed class CamaKindHandler : IRackKindHandler
    {
        public string Kind => RackEmbedDocument.KindCama;

        public string BomLabel => "Cama";

        public void Edit(Document document, ObjectId blockId, RackEmbedDocument embed)
        {
            // I-74 Lote 20 (ADR-0064): el editor clasico no conoce los campos gobernados por variables y los perderia al guardar.
            if (DynamicEffectiveDesign.ClassicEditNotice(embed?.Design, Kind) is { } notice)
            {
                document.Editor.WriteMessage("\nRackCad: " + notice);
                return;
            }

            RackCamaCommands.EditCama(document, blockId, embed);
        }

        /// <summary>
        /// El diseno con lo que dan sus variables (I-74 Lote 20, ADR-0064) y de ahi el BOM. Un vinculo que no da valor aborta con el campo y el
        /// motivo, como en el Selectivo (I-47 G13): nunca se cotiza el numero de antes.
        /// </summary>
        public BomBuildResult BuildBom(
            RackEmbedDocument embed, RackCatalog catalog, ProjectVariablesDocument projectVariables)
        {
            var config = new FlowBedConfigurationStore().Deserialize(embed.Design);
            if (config == null)
            {
                return BomBuildResult.UnreadablePayload(embed.Id, embed.Name, "El diseno embebido no se pudo interpretar.");
            }

            var resolution = CamaEffectiveDesign.ResolveDocument(config, projectVariables, catalog);
            return resolution.IsSuccess
                ? BomBuildResult.Success(Build(resolution.Design, catalog))
                : BomBuildResult.BrokenProjectVariableReference(
                    embed.Id, embed.Name, resolution.FailedProperty, resolution.FailedVariable, resolution.Error);
        }

        private static BillOfMaterials Build(FlowBedConfiguration config, RackCatalog catalog)
        {
            var instances = new FlowBedLateralBuilder().Build(config, catalog);
            return FlowBedBomBuilder.Build(instances, catalog);
        }

        /// <summary>La cama no publica diagnosticos bloqueantes propios: su salida no se filtra aqui (I-42/H11).</summary>
        public string OutputBlockedReason(RackEmbedDocument embed, RackCatalog catalog) => null;

        public RestampResult RestampDesign(string designJson, string newId, string copyName) => RestampResult.Success(designJson);
    }
}
