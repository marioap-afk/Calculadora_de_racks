using System;
using Autodesk.AutoCAD.ApplicationServices;
using Autodesk.AutoCAD.DatabaseServices;
using RackCad.Application.Bom;
using RackCad.Application.Catalogs;
using RackCad.Application.Persistence;
using RackCad.Application.ProjectVariables;
using RackCad.Application.Systems.SteelFrames;
using RackCad.Application.VentanaRackCad;

namespace RackCad.Plugin.KindHandlers
{
    /// <summary>
    /// I-88 (ADR-0087): the rigid frame, a rack of the drawing. A thin façade over the pure Application parts: its design is read by <see cref="SteelFrameDesign"/>, its BOM is
    /// <see cref="SteelFrameBom"/> and an independent copy renames the frame inside. RACKEDITAR opens it in the page «Marco rígido» of the window.
    /// </summary>
    internal sealed class SteelFrameKindHandler : IRackKindHandler
    {
        public string Kind => RackEmbedDocument.KindSteelFrame;

        /// <summary>The label of the BOM, and the prefix of the automatic names («Marco 1»).</summary>
        public string BomLabel => "Marco";

        /// <summary>RACKEDITAR opens the window in the frame, as it does with a mezzanine; its read runs inside this command.</summary>
        public void Edit(Document document, ObjectId blockId, RackEmbedDocument embed)
        {
            RackCadWindowShortcuts.Open(document, new RackCadShortcutAsk(RackCadShortcutTarget.SteelFrameRack, embed?.Id, null));
        }

        /// <summary>The BOM of the frame; a design that cannot be read, one with errors or a catalog of sections that does not validate are an unreadable payload.</summary>
        public BomBuildResult BuildBom(RackEmbedDocument embed, RackCatalog catalog, ProjectVariablesDocument projectVariables)
        {
            if (!StructuralSectionCatalogAccess.TryLoad(null, out var sections)) return BomBuildResult.UnreadablePayload(embed?.Id, embed?.Name, "El catálogo de secciones estructurales no se pudo leer.");
            try
            {
                return BomBuildResult.Success(SteelFrameBom.Build(SteelFrameDesign.Read(embed?.Design).SteelFrame, sections));
            }
            catch (Exception ex) when (ex is InvalidOperationException || ex is ArgumentException)
            {
                return BomBuildResult.UnreadablePayload(embed?.Id, embed?.Name, ex.Message);
            }
        }

        /// <summary>A frame has no diagnostics of its own beyond its rules.</summary>
        public string OutputBlockedReason(RackEmbedDocument embed, RackCatalog catalog) => null;

        /// <summary>The copy carries its own name inside the frame too, and follows the same template (I-47 G14: a design that cannot be renamed fails the copy).</summary>
        public RestampResult RestampDesign(string designJson, string newId, string copyName)
        {
            try
            {
                return RestampResult.Success(SteelFrameDesign.Renamed(designJson, copyName));
            }
            catch (Exception ex) when (ex is InvalidOperationException || ex is ArgumentException)
            {
                return RestampResult.Failure("No se pudo copiar el marco: " + ex.Message);
            }
        }
    }
}
