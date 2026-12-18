using System;
using Autodesk.AutoCAD.ApplicationServices;
using Autodesk.AutoCAD.DatabaseServices;
using RackCad.Application.Bom;
using RackCad.Application.Catalogs;
using RackCad.Application.Persistence;
using RackCad.Application.ProjectVariables;
using RackCad.Application.Systems.PickTower;
using RackCad.Application.VentanaRackCad;

namespace RackCad.Plugin.KindHandlers
{
    /// <summary>
    /// I-79 (Lote 4, ADR-0073): the picking tower, a rack of the drawing. A thin façade over the pure Application parts: its design is read by
    /// <see cref="PickTowerDesign"/>, its BOM is <see cref="PickTowerBom"/> (decision D-28) and an independent copy renames the section inside.
    /// Lote 5 (D-37): RACKEDITAR opens the tower in the page «Torre de picking» of the window.
    /// </summary>
    internal sealed class PickTowerKindHandler : IRackKindHandler
    {
        public string Kind => RackEmbedDocument.KindPickTower;

        /// <summary>The label of the BOM, and the prefix of the automatic names («Torre 1»).</summary>
        public string BomLabel => "Torre";

        /// <summary>Lote 5 (D-37): RACKEDITAR opens the window in the tower, as RACKPROPIEDADES opens a rack; its read runs inside this command.</summary>
        public void Edit(Document document, ObjectId blockId, RackEmbedDocument embed)
        {
            RackCadWindowShortcuts.Open(document, new RackCadShortcutAsk(RackCadShortcutTarget.PickTowerRack, embed?.Id, null));
        }

        /// <summary>The BOM of the structure and the beds of the tower; a design that cannot be read, or a section the rules refuse, is an unreadable payload.</summary>
        public BomBuildResult BuildBom(RackEmbedDocument embed, RackCatalog catalog, ProjectVariablesDocument projectVariables)
        {
            try
            {
                var section = PickTowerDesign.Read(embed?.Design).PickTowerSection;
                return BomBuildResult.Success(PickTowerBom.Build(section, catalog)); // Lote 6: the beds with their pieces
            }
            catch (Exception ex) when (ex is InvalidOperationException || ex is ArgumentException)
            {
                return BomBuildResult.UnreadablePayload(embed?.Id, embed?.Name, ex.Message);
            }
        }

        /// <summary>A tower has no diagnostics of its own beyond the rules of its section, which a design that is read already passed.</summary>
        public string OutputBlockedReason(RackEmbedDocument embed, RackCatalog catalog) => null;

        /// <summary>The copy carries its own name inside the section too (I-47 G14: a design that cannot be renamed fails the copy).</summary>
        public RestampResult RestampDesign(string designJson, string newId, string copyName)
        {
            try
            {
                return RestampResult.Success(PickTowerDesign.Renamed(designJson, copyName));
            }
            catch (Exception ex) when (ex is InvalidOperationException || ex is ArgumentException)
            {
                return RestampResult.Failure("No se pudo copiar la torre de picking: " + ex.Message);
            }
        }
    }
}
