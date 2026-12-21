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
    /// I-78 (Lote 5, ADR-0077): the modular mezzanine, a rack of the drawing. A thin façade over the pure Application parts: its design is read by
    /// <see cref="MezzanineDesign"/>, its BOM is <see cref="MezzanineBom"/> and an independent copy renames the mezzanine inside. RACKEDITAR opens it in the
    /// page «Mezzanine» of the window.
    /// </summary>
    internal sealed class MezzanineKindHandler : IRackKindHandler
    {
        public string Kind => RackEmbedDocument.KindMezzanine;

        /// <summary>The label of the BOM, and the prefix of the automatic names («Mezzanine 1»).</summary>
        public string BomLabel => "Mezzanine";

        /// <summary>RACKEDITAR opens the window in the mezzanine, as RACKPROPIEDADES opens a rack; its read runs inside this command.</summary>
        public void Edit(Document document, ObjectId blockId, RackEmbedDocument embed)
        {
            RackCadWindowShortcuts.Open(document, new RackCadShortcutAsk(RackCadShortcutTarget.MezzanineRack, embed?.Id, null));
        }

        /// <summary>The BOM of the mezzanine; a design that cannot be read, or one with errors, is an unreadable payload.</summary>
        public BomBuildResult BuildBom(RackEmbedDocument embed, RackCatalog catalog, ProjectVariablesDocument projectVariables)
        {
            try
            {
                return BomBuildResult.Success(MezzanineBom.Build(MezzanineDesign.Read(embed?.Design).Mezzanine, catalog));
            }
            catch (Exception ex) when (ex is InvalidOperationException || ex is ArgumentException)
            {
                return BomBuildResult.UnreadablePayload(embed?.Id, embed?.Name, ex.Message);
            }
        }

        /// <summary>A mezzanine has no diagnostics of its own beyond its rules.</summary>
        public string OutputBlockedReason(RackEmbedDocument embed, RackCatalog catalog) => null;

        /// <summary>The copy carries its own name inside the mezzanine too (I-47 G14: a design that cannot be renamed fails the copy).</summary>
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
