using Autodesk.AutoCAD.ApplicationServices;
using Autodesk.AutoCAD.DatabaseServices;
using RackCad.Application.Bom;
using RackCad.Application.BomItems;
using RackCad.Application.Catalogs;
using RackCad.Application.ComputedParameters;
using RackCad.Application.Persistence;
using RackCad.Application.Systems.Dynamic;
using RackCad.Application.Systems.PushBack;
using RackCad.Application.Systems.Shared;
using RackCad.Domain.Systems.PushBack;

namespace RackCad.Plugin.KindHandlers
{
    /// <summary>Push Back (I-18) rack system. Thin façade like the other handlers: <see cref="Edit"/> forwards to the single
    /// Push Back edit entry point, <see cref="BuildBom"/> resolves the embedded design with the PUSH BACK resolver + BOM
    /// builder (never the dynamic ones, even though Push Back composes the dynamic structure). The Push Back design carries
    /// no display identity of its own — the GUID and name live in the envelope — so an independent copy's restamp is a
    /// no-op: <see cref="RackEnvelopeRestamp"/> re-stamps the envelope, the inner JSON stays byte-for-byte intact.</summary>
    internal sealed class PushBackKindHandler : IRackKindHandler
    {
        public string Kind => RackEmbedDocument.KindPushBack;

        public string BomLabel => "Push Back";

        public void Edit(Document document, ObjectId blockId, RackEmbedDocument embed)
        {
            // I-72 A-7 (ADR-0054): el editor clasico no conoce la cabecera estructural y la guardaria como formada.
            // I-74 Lote 17 (ADR-0064): ni los campos gobernados por variables, que perderia al guardar.
            var notice = StructuralRack.ClassicEditNotice(Kind, embed?.Design) ?? DynamicEffectiveDesign.ClassicEditNotice(embed?.Design);
            if (notice != null)
            {
                document.Editor.WriteMessage("\nRackCad: " + notice);
                return;
            }

            RackPushBackCommands.EditPushBack(document, blockId, embed);
        }

        /// <summary>
        /// El diseno con lo que dan sus variables (I-74 Lote 17, ADR-0064) y de ahi el sistema y su BOM. Un vinculo que no da
        /// valor aborta con el campo y el motivo, como en el Selectivo (I-47 G13): nunca se cotiza el numero de antes.
        /// </summary>
        public BomBuildResult BuildBom(
            RackEmbedDocument embed, RackCatalog catalog, ProjectVariablesDocument projectVariables)
        {
            var project = new RackProjectStore().Deserialize(embed.Design);
            if (project?.PushBackDesign == null)
            {
                return BomBuildResult.UnreadablePayload(embed.Id, embed.Name, "El diseno embebido no se pudo interpretar.");
            }

            var resolution = PushBackEffectiveDesign.ResolveDocument(project.PushBackDesign, projectVariables, catalog);
            return resolution.IsSuccess
                ? RackBomItems.Build(embed.Id, embed.Name, RackItemSource.Of(new PushBackResolver(catalog).Resolve(resolution.Design), catalog), catalog, // I-77-L02 (ADR-0063)
                    project.BomItems, projectVariables == null ? ProjectVariablesReadResult.Absent() : ProjectVariablesReadResult.Readable(projectVariables))
                : BomBuildResult.BrokenProjectVariableReference(
                    embed.Id, embed.Name, resolution.FailedProperty, resolution.FailedVariable, resolution.Error);
        }

        /// <summary>
        /// I-42 (A1C/H11) — el motivo por el que este Push Back no puede cotizarse, si lo hay. Lo decide
        /// <see cref="RackBomOutputGate"/> sobre los MISMOS diagnosticos que bloquean los botones del editor.
        ///
        /// <para>
        /// I-63 D-27 — la composicion de la puerta vive en UN solo sitio, <see cref="RackOutputVerdict"/>, que
        /// resuelve el diseno con el resolver de Push Back y toma <c>RackBomOutputGate.For(system).Reason</c>.
        /// Este metodo ya no compone nada: delega en la via del handler de esa funcion, que normaliza el catalogo
        /// nulo a un catalogo vacio y conserva el <i>fail-open</i> (ilegible o indeterminado: <c>null</c>).
        /// </para>
        /// </summary>
        public string OutputBlockedReason(RackEmbedDocument embed, RackCatalog catalog)
            => RackOutputVerdict.HandlerBlockedReason(Kind, embed?.Design, catalog);

        /// <summary>I-74 Lote 17: with the register, the gate judges the Push Back as it is drawn.</summary>
        public string OutputBlockedReason(RackEmbedDocument embed, RackCatalog catalog, ProjectVariablesDocument projectVariables)
            => RackOutputVerdict.HandlerBlockedReason(Kind, embed?.Design, catalog, projectVariables);

        public RestampResult RestampDesign(string designJson, string newId, string copyName) => RestampResult.Success(designJson);
    }
}
