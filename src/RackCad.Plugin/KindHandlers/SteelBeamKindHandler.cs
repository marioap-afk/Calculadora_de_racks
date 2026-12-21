using System;
using Autodesk.AutoCAD.ApplicationServices;
using Autodesk.AutoCAD.DatabaseServices;
using RackCad.Application.Bom;
using RackCad.Application.Catalogs;
using RackCad.Application.Persistence;
using RackCad.Application.ProjectVariables;
using RackCad.Application.Systems.SteelBeams;
using RackCad.Application.VentanaRackCad;

namespace RackCad.Plugin.KindHandlers
{
    /// <summary>
    /// I-88 (ADR-0085): the loose steel beam, a rack of the drawing. A thin façade over the pure Application parts: its design is read by <see cref="SteelBeamDesign"/>, its BOM is
    /// <see cref="SteelBeamBom"/> and an independent copy renames the beam inside. RACKEDITAR opens it in the page «Viga» of the window.
    /// </summary>
    internal sealed class SteelBeamKindHandler : IRackKindHandler
    {
        public string Kind => RackEmbedDocument.KindSteelBeam;

        /// <summary>The label of the BOM, and the prefix of the automatic names («Viga 1»).</summary>
        public string BomLabel => "Viga";

        /// <summary>RACKEDITAR opens the window in the beam, as it does with a mezzanine; its read runs inside this command.</summary>
        public void Edit(Document document, ObjectId blockId, RackEmbedDocument embed)
        {
            RackCadWindowShortcuts.Open(document, new RackCadShortcutAsk(RackCadShortcutTarget.SteelBeamRack, embed?.Id, null));
        }

        /// <summary>The BOM of the beam; a design that cannot be read, one with errors or a catalog of sections that does not validate are an unreadable payload.</summary>
        public BomBuildResult BuildBom(RackEmbedDocument embed, RackCatalog catalog, ProjectVariablesDocument projectVariables)
        {
            if (!StructuralSectionCatalogAccess.TryLoad(null, out var sections)) return BomBuildResult.UnreadablePayload(embed?.Id, embed?.Name, "El catálogo de secciones estructurales no se pudo leer.");
            try
            {
                return BomBuildResult.Success(SteelBeamBom.Build(SteelBeamDesign.Read(embed?.Design).SteelBeam, sections));
            }
            catch (Exception ex) when (ex is InvalidOperationException || ex is ArgumentException)
            {
                return BomBuildResult.UnreadablePayload(embed?.Id, embed?.Name, ex.Message);
            }
        }

        /// <summary>A beam has no diagnostics of its own beyond its rules.</summary>
        public string OutputBlockedReason(RackEmbedDocument embed, RackCatalog catalog) => null;

        /// <summary>The copy carries its own name inside the beam too, and follows the same template (I-47 G14: a design that cannot be renamed fails the copy).</summary>
        public RestampResult RestampDesign(string designJson, string newId, string copyName)
        {
            try
            {
                return RestampResult.Success(SteelBeamDesign.Renamed(designJson, copyName));
            }
            catch (Exception ex) when (ex is InvalidOperationException || ex is ArgumentException)
            {
                return RestampResult.Failure("No se pudo copiar la viga: " + ex.Message);
            }
        }
    }
}
