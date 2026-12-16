using Autodesk.AutoCAD.ApplicationServices;
using Autodesk.AutoCAD.DatabaseServices;
using RackCad.Application.Bom;
using RackCad.Application.BomItems;
using RackCad.Application.Catalogs;
using RackCad.Application.ComputedParameters;
using RackCad.Application.Diagnostics;
using RackCad.Application.Persistence;
using RackCad.Application.ProjectVariables;
using RackCad.Application.Systems.Selective;
using RackCad.Application.Systems.Shared;

namespace RackCad.Plugin.KindHandlers
{
    /// <summary>Selective pallet rack. Façade over the existing selective edit entry point, BOM pipeline and design
    /// store; the bodies are moved verbatim from the former RACKEDITAR / RACKBOMTOTAL / restamp switches.</summary>
    internal sealed class SelectiveKindHandler : IRackKindHandler
    {
        public string Kind => RackEmbedDocument.KindSelective;

        public string BomLabel => "Selectivo";

        public void Edit(Document document, ObjectId blockId, RackEmbedDocument embed)
        {
            // I-72 A-7 (ADR-0054): el editor clasico no conoce la cabecera estructural y la guardaria como formada.
            var notice = StructuralRack.ClassicEditNotice(Kind, embed?.Design);
            if (notice != null)
            {
                document.Editor.WriteMessage("\nRackCad: " + notice);
                return;
            }

            RackSelectivoCommands.EditSelective(document, blockId, embed);
        }

        /// <summary>
        /// authored + registro -> EFECTIVO -> geometria -> BOM (I-47 G13).
        ///
        /// <para>
        /// El paso nuevo es el del medio, y es el que faltaba: antes esto llamaba a <c>ToDomain()</c>, que es
        /// exactamente el caso SIN vinculo, asi que un rack vinculado se DIBUJABA con la variable y se COTIZABA
        /// con su literal congelado. Dos numeros para una misma propiedad, y nada fallando.
        /// </para>
        /// <para>
        /// El resolver corre aqui y UNA sola vez. No corre en el comando: si el total resolviera por su cuenta
        /// habria dos sitios que convierten un vinculo en un numero, que es la duplicacion que
        /// <see cref="SelectiveEffectiveDesignResolver"/> existe para impedir.
        /// </para>
        /// </summary>
        public BomBuildResult BuildBom(
            RackEmbedDocument embed, RackCatalog catalog, ProjectVariablesDocument projectVariables)
        {
            SelectivePalletDesignDocument authored;

            try
            {
                authored = new SelectivePalletDesignStore().Deserialize(embed.Design);
            }
            catch (System.Exception ex)
            {
                // El store SEÑALA lanzando; aqui se convierte en el estado tipado que le corresponde.
                RackLog.Exception("Leer el diseno selectivo para el BOM", ex);
                return BomBuildResult.UnreadablePayload(embed.Id, embed.Name, ex.Message);
            }

            if (authored == null)
            {
                return BomBuildResult.UnreadablePayload(
                    embed.Id, embed.Name, "El diseno embebido no se pudo interpretar.");
            }

            var resolution = new SelectiveEffectiveDesignResolver().Resolve(authored, projectVariables, SelectiveLinkedContext.Of(catalog));

            if (!resolution.IsSuccess)
            {
                // El diseno se lee perfectamente: lo que falta es la VARIABLE. Degradarlo a payload ilegible
                // le quitaria al usuario la unica informacion que lleva a una reparacion.
                return BomBuildResult.BrokenProjectVariableReference(
                    embed.Id, embed.Name, resolution.PropertyId.Value, resolution.VariableId, resolution.Error);
            }

            var system = new SelectiveGeometryResolver().Resolve(resolution.Design, catalog);
            // I-77 (ADR-0063): what it draws, and the calculated items of the rack with the variables of this same reading.
            return RackBomItems.Build(embed.Id, embed.Name, system, catalog, authored.BomItems,
                projectVariables == null ? ProjectVariablesReadResult.Absent() : ProjectVariablesReadResult.Readable(projectVariables));
        }

        /// <summary>
        /// La puerta de salida es una sola y la compone <see cref="RackOutputVerdict"/> (I-72 A-7, ADR-0054). Por debajo de la
        /// linea estructural un selectivo sigue sin diagnosticos bloqueantes propios (I-42/H11).
        /// </summary>
        public string OutputBlockedReason(RackEmbedDocument embed, RackCatalog catalog)
            => RackOutputVerdict.HandlerBlockedReason(Kind, embed?.Design, catalog);

        /// <summary>I-74 Lote 07 (re-revisión, B): with the register, the gate judges the Selectivo as it is drawn.</summary>
        public string OutputBlockedReason(RackEmbedDocument embed, RackCatalog catalog, ProjectVariablesDocument projectVariables)
            => RackOutputVerdict.HandlerBlockedReason(Kind, embed?.Design, catalog, projectVariables);

        /// <summary>
        /// I-47 G14 — la transformacion entera vive en Application, donde se puede demostrar que el vinculo, el
        /// literal congelado, la version y los campos desconocidos sobreviven a la copia.
        /// </summary>
        public RestampResult RestampDesign(string designJson, string newId, string copyName)
            => SelectiveAuthoredRestamp.Restamp(designJson, newId, copyName);
    }
}
