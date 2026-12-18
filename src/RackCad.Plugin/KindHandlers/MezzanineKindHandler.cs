using System;
using Autodesk.AutoCAD.ApplicationServices;
using Autodesk.AutoCAD.DatabaseServices;
using RackCad.Application.Bom;
using RackCad.Application.Catalogs;
using RackCad.Application.Persistence;
using RackCad.Application.ProjectVariables;
using RackCad.Application.Systems.Mezzanine;
using RackCad.Application.VentanaRackCad;

namespace RackCad.Plugin.KindHandlers
{
    /// <summary>
    /// I-78 (Lote 4, ADR-0075): the mezzanine, a rack of the drawing. A thin façade over the pure Application parts, as the picking tower:
    /// its design is read by <see cref="MezzanineDesign"/>, its BOM is <see cref="MezzanineBom"/> and an independent copy renames the floor
    /// inside. RACKEDITAR does not open it: it says how (the page «Mezzanine», «Traer del dibujo…»), which already reopens and updates it.
    /// </summary>
    internal sealed class MezzanineKindHandler : IRackKindHandler
    {
        public string Kind => RackEmbedDocument.KindMezzanine;

        /// <summary>The label of the BOM, and the prefix of the automatic names («Mezzanine 1»).</summary>
        public string BomLabel => "Mezzanine";

        public void Edit(Document document, ObjectId blockId, RackEmbedDocument embed)
        {
            document.Editor.WriteMessage("\nRackCad: " + MezzanineDoorRules.NoEditText(embed?.Name));
        }

        /// <summary>The BOM of the floor; a design that cannot be read, or a floor the rules refuse, is an unreadable payload.</summary>
        public BomBuildResult BuildBom(RackEmbedDocument embed, RackCatalog catalog, ProjectVariablesDocument projectVariables)
        {
            try
            {
                var floor = MezzanineDesign.Read(embed?.Design).MezzanineFloor;
                return BomBuildResult.Success(MezzanineBom.Build(floor));
            }
            catch (Exception ex) when (ex is InvalidOperationException || ex is ArgumentException)
            {
                return BomBuildResult.UnreadablePayload(embed?.Id, embed?.Name, ex.Message);
            }
        }

        /// <summary>A mezzanine has no diagnostics of its own beyond the rules of its floor, which a design that is read already passed.</summary>
        public string OutputBlockedReason(RackEmbedDocument embed, RackCatalog catalog) => null;

        /// <summary>The copy carries its own name inside the floor too (I-47 G14: a design that cannot be renamed fails the copy).</summary>
        public RestampResult RestampDesign(string designJson, string newId, string copyName)
        {
            try
            {
                return RestampResult.Success(MezzanineDesign.Renamed(designJson, copyName));
            }
            catch (Exception ex) when (ex is InvalidOperationException || ex is ArgumentException)
            {
                return RestampResult.Failure("No se pudo copiar el mezzanine: " + ex.Message);
            }
        }
    }
}
