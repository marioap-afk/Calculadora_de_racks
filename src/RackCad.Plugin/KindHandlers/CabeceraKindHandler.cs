using Autodesk.AutoCAD.ApplicationServices;
using Autodesk.AutoCAD.DatabaseServices;
using RackCad.Application.Bom;
using RackCad.Application.Catalogs;
using RackCad.Application.ComputedParameters;
using RackCad.Application.Persistence;
using RackCad.Application.ProjectVariables;
using RackCad.Application.RackFrames;
using RackCad.Application.Systems.Dynamic;

namespace RackCad.Plugin.KindHandlers
{
    /// <summary>Cabecera (frame) rack. Façade over the existing cabecera edit entry point, header BOM builder and
    /// project store; the bodies are moved verbatim from the former RACKEDITAR / RACKBOMTOTAL / restamp switches.</summary>
    internal sealed class CabeceraKindHandler : IRackKindHandler
    {
        public string Kind => RackEmbedDocument.KindCabecera;

        public string BomLabel => "Cabecera";

        /// <summary>
        /// I-72 (ADR-0053) — una cabecera estructural atornillada se edita solo en la ventana RackCad: RACKEDITAR avisa
        /// y no abre el editor clasico. Una formada, o un diseno que no se puede leer, sigue al clasico como antes.
        /// </summary>
        public void Edit(Document document, ObjectId blockId, RackEmbedDocument embed)
        {
            // I-74 Lote 20 (ADR-0064): y con campos gobernados por variables tampoco: el clasico no los conoce y los perderia al guardar.
            var notice = LooseCabecera.ClassicEditNotice(embed?.Design) ?? DynamicEffectiveDesign.ClassicEditNotice(embed?.Design, Kind);
            if (notice != null)
            {
                document.Editor.WriteMessage("\nRackCad: " + notice);
                return;
            }

            RackCabeceraCommands.EditCabecera(document, blockId, embed);
        }

        /// <summary>
        /// El diseno con lo que dan sus variables (I-74 Lote 20, ADR-0064) y de ahi el BOM. Un vinculo que no da valor aborta con el campo y el
        /// motivo, como en el Selectivo (I-47 G13): nunca se cotiza el numero de antes.
        /// </summary>
        public BomBuildResult BuildBom(
            RackEmbedDocument embed, RackCatalog catalog, ProjectVariablesDocument projectVariables)
        {
            var header = LooseCabecera.Read(embed.Design)?.Header;
            if (header == null)
            {
                return BomBuildResult.UnreadablePayload(embed.Id, embed.Name, "El diseno embebido no se pudo interpretar.");
            }

            var resolution = CabeceraEffectiveDesign.ResolveDocument(header, projectVariables, catalog);
            if (!resolution.IsSuccess)
            {
                return BomBuildResult.BrokenProjectVariableReference(
                    embed.Id, embed.Name, resolution.FailedProperty, resolution.FailedVariable, resolution.Error);
            }

            // I-72 (ADR-0053) — una cabecera formada se cuenta como antes y una estructural desde su modelo resuelto.
            var bom = LooseCabecera.BuildBom(resolution.Design, catalog, out var error);

            return bom == null
                ? BomBuildResult.UnreadablePayload(embed.Id, embed.Name, error ?? "El diseno embebido no se pudo interpretar.")
                : BomBuildResult.Success(bom);
        }

        /// <summary>
        /// I-72 (ADR-0053) — delega en la puerta de salida unica y no compone nada: una cabecera estructural que no
        /// resuelve se bloquea con su motivo; una formada no se filtra, como antes (I-42/H11).
        /// </summary>
        public string OutputBlockedReason(RackEmbedDocument embed, RackCatalog catalog)
            => RackOutputVerdict.HandlerBlockedReason(Kind, embed?.Design, catalog);

        /// <summary>I-74 Lote 20: con el registro, la puerta juzga la cabecera como se dibuja.</summary>
        public string OutputBlockedReason(RackEmbedDocument embed, RackCatalog catalog, ProjectVariablesDocument projectVariables)
            => RackOutputVerdict.HandlerBlockedReason(Kind, embed?.Design, catalog, projectVariables);

        public RestampResult RestampDesign(string designJson, string newId, string copyName)
        {
            // I-72 (ADR-0053): por la entrada de cabecera suelta, que conserva la construccion del duplicado.
            // I-47 G14: fallar es un valor, no un JSON original devuelto como si nada hubiera pasado.
            var restamped = LooseCabecera.Restamp(designJson, copyName, out var error);
            return restamped == null ? RestampResult.Failure(error) : RestampResult.Success(restamped);
        }
    }
}
