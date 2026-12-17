using Autodesk.AutoCAD.ApplicationServices;
using Autodesk.AutoCAD.DatabaseServices;
using RackCad.Application.Bom;
using RackCad.Application.BomItems;
using RackCad.Application.Catalogs;
using RackCad.Application.ComputedParameters;
using RackCad.Application.Persistence;
using RackCad.Application.Systems.Dynamic;
using RackCad.Application.Systems.Shared;

namespace RackCad.Plugin.KindHandlers
{
    /// <summary>Dynamic (modular) rack system. Façade over the existing dynamic edit entry point and BOM pipeline;
    /// the bodies are moved verbatim from the former RACKEDITAR / RACKBOMTOTAL switches. The dynamic design carries
    /// no display identity of its own, so an independent copy's restamp is a no-op (the envelope name is enough).</summary>
    internal sealed class DynamicKindHandler : IRackKindHandler
    {
        public string Kind => RackEmbedDocument.KindDynamic;

        public string BomLabel => "Dinámico";

        public void Edit(Document document, ObjectId blockId, RackEmbedDocument embed)
        {
            // I-72 A-7 (ADR-0054): el editor clasico no conoce la cabecera estructural y la guardaria como formada.
            // I-74 Lote 15 (ADR-0064): ni los campos gobernados por variables, que perderia al guardar.
            var notice = StructuralRack.ClassicEditNotice(Kind, embed?.Design) ?? DynamicEffectiveDesign.ClassicEditNotice(embed?.Design);
            if (notice != null)
            {
                document.Editor.WriteMessage("\nRackCad: " + notice);
                return;
            }

            RackDinamicoCommands.EditDynamic(document, blockId, embed);
        }

        /// <summary>
        /// El diseno con lo que dan sus variables (I-74 Lote 15, ADR-0064) y de ahi el sistema y su BOM. Un vinculo que no
        /// da valor aborta con el campo y el motivo, como en el Selectivo (I-47 G13): nunca se cotiza el numero de antes.
        /// </summary>
        public BomBuildResult BuildBom(
            RackEmbedDocument embed, RackCatalog catalog, ProjectVariablesDocument projectVariables)
        {
            var project = new RackProjectStore().Deserialize(embed.Design);
            var system = project?.DynamicSystem;
            if (project?.DynamicDesign != null)
            {
                var resolution = DynamicEffectiveDesign.ResolveDocument(project.DynamicDesign, projectVariables, catalog);
                if (!resolution.IsSuccess)
                {
                    return BomBuildResult.BrokenProjectVariableReference(
                        embed.Id, embed.Name, resolution.FailedProperty, resolution.FailedVariable, resolution.Error);
                }

                system = new DynamicRackSystemResolver(catalog).Resolve(resolution.Design).System;
            }

            return system == null
                ? BomBuildResult.UnreadablePayload(embed.Id, embed.Name, "El diseno embebido no se pudo interpretar.")
                : RackBomItems.Build(embed.Id, embed.Name, RackItemSource.Of(system, catalog), catalog, project.BomItems, // I-77-L02 (ADR-0063): y sus partidas calculadas
                    projectVariables == null ? ProjectVariablesReadResult.Absent() : ProjectVariablesReadResult.Readable(projectVariables));
        }

        /// <summary>
        /// La puerta de salida es una sola y la compone <see cref="RackOutputVerdict"/> (I-72 A-7, ADR-0054). Por debajo de la
        /// linea estructural un dinamico sigue sin diagnosticos bloqueantes propios (I-42/H11).
        /// </summary>
        public string OutputBlockedReason(RackEmbedDocument embed, RackCatalog catalog)
            => RackOutputVerdict.HandlerBlockedReason(Kind, embed?.Design, catalog);

        /// <summary>I-74 Lote 15: with the register, the gate judges the Dinámico as it is drawn.</summary>
        public string OutputBlockedReason(RackEmbedDocument embed, RackCatalog catalog, ProjectVariablesDocument projectVariables)
            => RackOutputVerdict.HandlerBlockedReason(Kind, embed?.Design, catalog, projectVariables);

        public RestampResult RestampDesign(string designJson, string newId, string copyName) => RestampResult.Success(designJson);
    }
}
