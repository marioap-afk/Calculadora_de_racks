using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using Autodesk.AutoCAD.ApplicationServices;
using Autodesk.AutoCAD.DatabaseServices;
using Autodesk.AutoCAD.EditorInput;
using Autodesk.AutoCAD.Geometry;
using Autodesk.AutoCAD.Runtime;
using RackCad.Application.Diagnostics;
using RackCad.Application.Layout;
using RackCad.Application.Persistence;
using RackCad.Plugin.KindHandlers;
using RackCad.Plugin.Systems.Shared;
using RackCad.UI;
using AcApplication = Autodesk.AutoCAD.ApplicationServices.Application;

namespace RackCad.Plugin
{
    /// <summary>
    /// RACKLAYOUT / RACKRELLENAR: array or auto-fill a rack's PLANTA view into a warehouse grid, with their classic windows. T6 rl (AL-S14): their
    /// shortcuts RLY and RR open the page «Almacén» of the RackCad window instead (<c>RackLayoutCommands.Ventana.cs</c>).
    /// </summary>
    public sealed partial class RackLayoutCommands
    {
        private const string LayoutLabelLayer = "RACKCAD_LAYOUT";

        /// <summary>
        /// Replicate a selected rack's top-down (planta) view into a warehouse grid: rows along the depth (separated by
        /// the pick aisle) × columns along the run, with per-cell labels (A1, B2…). Linked copies share one block
        /// definition (edit one = edit all; the BOM counts them as copies); independent copies each get their own GUID.
        /// </summary>
        [CommandMethod("RACKLAYOUT")]
        public void RackLayout()
        {
            try
            {
                var document = AcApplication.DocumentManager.MdiActiveDocument;
                if (document == null)
                {
                    return;
                }

                var editor = document.Editor;

                // I-05: RACKLAYOUT passes through the units guard BEFORE its functional prompts (before the first pick),
                // warning once if the drawing is not in inches.
                RackUnitsGuard.WarnIfNotInches(document);

                if (!RackCommandSupport.PickRackBlock(document, "\nSelecciona el rack a replicar en la rejilla: ", out var embed, out _, out var pickedId))
                {
                    return;
                }

                if (embed == null || string.IsNullOrWhiteSpace(embed.Id))
                {
                    editor.WriteMessage("\nRackCad: ese bloque no tiene datos de rack.");
                    return;
                }

                // Refuse an unrecognized kind UP FRONT — before finding/measuring the planta or opening the layout
                // window — for BOTH linked and independent copies. RACKLAYOUT only lays out rack types we know how to
                // handle; independent copies also re-stamp identity per cell, which an unknown kind cannot do safely.
                // Case-insensitive, matching the restamp; the five embedded kinds always resolve.
                if (!KindHandlerDispatch.TryResolveIgnoreCase(editor, embed.Kind, out _))
                {
                    return;
                }

                if (SaysItIsAMezzanine(editor, embed)) return; // I-78 L05
                if (SaysItIsASteelBeam(editor, embed) || SaysItIsASteelColumn(editor, embed) || SaysItIsASteelFrame(editor, embed)) return; // I-88

                // The warehouse layout is a top-down arrangement, so it works on the rack's PLANTA view (found by GUID —
                // the user may have clicked any view of the rack).
                var plantaBlocks = RackCommandSupport.FindRackBlocks(document, embed.Id).Where(IsPlantaViewBlock).ToList();
                if (plantaBlocks.Count == 0)
                {
                    editor.WriteMessage("\nRackCad: el rack no tiene vista en planta. Dibújala primero (RACKEDITAR) y reintenta.");
                    return;
                }

                if (!ReadPlantaSeed(document, plantaBlocks, pickedId, out var seed, out var problem))
                {
                    editor.WriteMessage("\nRackCad: " + problem);
                    return;
                }

                var window = new RackWarehouseLayoutWindow(embed.Name, seed.FootprintX, seed.FootprintY);
                AcApplication.ShowModalWindow(window);
                if (window.Result == null)
                {
                    return; // cancelled
                }

                var choice = window.Result;
                if (choice.Independent && new RackEmbedStore().Deserialize(seed.Payload) == null)
                {
                    editor.WriteMessage("\nRackCad: la planta no tiene datos de rack embebidos; usa copias enlazadas.");
                    return;
                }

                var plan = WarehouseGridPlanner.Plan(
                    seed.FootprintX, seed.FootprintY,
                    choice.Rows, choice.Cols,
                    choice.AisleBetweenRows, choice.AisleBetweenCols,
                    seed.OriginX, seed.OriginY,
                    choice.BackToBack ? RowPairing.BackToBack : RowPairing.Single,
                    choice.BackGap);

                // Optional fit check: does the grid stay inside a building of the given size (its corner at the seed)?
                if (choice.BuildingWidth > 0.0 && choice.BuildingDepth > 0.0 && !ConfirmFits(editor, plan, seed, choice))
                {
                    return; // doesn't fit and the user declined to place it anyway
                }

                var placed = PlaceGrid(document, plan, seed, embed, choice.Independent);

                editor.WriteMessage(string.Format(CultureInfo.InvariantCulture,
                    "\nRackCad: layout colocado — {0} racks nuevos ({1} filas × {2} columnas, {3}{4}).",
                    placed, choice.Rows, choice.Cols,
                    choice.Independent ? "independientes" : "enlazados",
                    choice.BackToBack && choice.Rows > 1 ? ", espalda-con-espalda" : string.Empty));
            }
            catch (System.Exception ex)
            {
                RackCommandSupport.Report(ex);
            }
        }

        // I-88: a loose beam is copied, not arranged.
        private static bool SaysItIsASteelBeam(Editor editor, RackEmbedDocument embed)
        {
            if (!RackCad.Application.VentanaRackCad.SteelBeamDoorRules.IsBeam(embed)) return false;
            editor.WriteMessage("\nRackCad: " + RackCad.Application.VentanaRackCad.SteelBeamDoorTexts.NoWarehouse);
            return true;
        }

        // Nor a loose column.
        private static bool SaysItIsASteelColumn(Editor editor, RackEmbedDocument embed)
        {
            if (!RackCad.Application.VentanaRackCad.SteelColumnDoorRules.IsColumn(embed)) return false;
            editor.WriteMessage("\nRackCad: " + RackCad.Application.VentanaRackCad.SteelColumnDoorTexts.NoWarehouse);
            return true;
        }

        // Nor a rigid frame.
        private static bool SaysItIsASteelFrame(Editor editor, RackEmbedDocument embed)
        {
            if (!RackCad.Application.VentanaRackCad.SteelFrameDoorRules.IsFrame(embed)) return false;
            editor.WriteMessage("\nRackCad: " + RackCad.Application.VentanaRackCad.SteelFrameDoorTexts.NoWarehouse);
            return true;
        }

        private static bool IsMezzanine(RackEmbedDocument embed) => string.Equals(embed?.Kind, RackEmbedDocument.KindMezzanine, StringComparison.OrdinalIgnoreCase);

        // I-78 L05: a mezzanine is already the arrangement of its racks: said, not «draw its planta first».
        private static bool SaysItIsAMezzanine(Editor editor, RackEmbedDocument embed)
        {
            if (!IsMezzanine(embed)) return false;
            editor.WriteMessage("\nRackCad: " + RackCad.Application.VentanaRackCad.MezzanineDoorRules.NoWarehouseText);
            return true;
        }

        private static bool IsPlantaViewBlock((ObjectId BlockId, RackEmbedDocument Embed) block) => RackCommandSupport.IsPlantaView(block.Embed);

        /// <summary>Bounds fit check against a building envelope whose near corner is anchored at the seed rack's own
        /// corner (so the grid fills from there). If the grid doesn't fit, list the violations and ask whether to place
        /// it anyway. Returns true to proceed (fits, or the user confirmed), false to abort.</summary>
        private static bool ConfirmFits(Editor editor, WarehouseGridPlan plan, PlantaSeed seed, RackWarehouseLayoutWindow.LayoutResult choice)
        {
            var site = new WarehouseSite(
                choice.BuildingWidth, choice.BuildingDepth,
                originX: seed.OriginX + seed.OffsetX, originY: seed.OriginY + seed.OffsetY);

            var fit = WarehouseFitChecker.Check(plan, seed.FootprintX, seed.FootprintY, site, seed.OffsetX, seed.OffsetY);
            if (fit.Fits)
            {
                return true;
            }

            editor.WriteMessage("\nRackCad: la rejilla NO cabe en el edificio indicado:");
            foreach (var violation in fit.Violations)
            {
                editor.WriteMessage("\n  · " + violation.Message);
            }

            var options = new PromptKeywordOptions("\n¿Colocar la rejilla de todos modos?");
            options.Keywords.Add("Si");
            options.Keywords.Add("No");
            options.Keywords.Default = "No";
            options.AllowNone = true;
            var result = editor.GetKeywords(options);
            return result.Status == PromptStatus.OK && string.Equals(result.StringResult, "Si", StringComparison.OrdinalIgnoreCase);
        }

        /// <summary>The seed rack read from the drawing: its planta definition, insertion origin, footprint span, and
        /// the (origin → bbox-min) offset used to centre the labels.</summary>
        private struct PlantaSeed
        {
            public ObjectId DefinitionId;
            public string Payload;
            public double OriginX;
            public double OriginY;
            public double OriginZ; // the elevation of the original, which every copy and its label keep
            public ObjectId LayerId; // the layer of the original, which every copy keeps (as RACKDUPLICAR); the labels have their own
            public double FootprintX;
            public double FootprintY;
            public double OffsetX; // bbox-min − origin (constant across identical copies)
            public double OffsetY;
            public double Rotation;   // the seed's own transform, copied onto every cell so a rotated/mirrored
            public Scale3d Scale;     // seed produces a matching grid (footprint AABB stays correct for 0/90/180/270°)
        }

        /// <summary>The planta the copies are made from: the one that was clicked, or the only one there is (<see cref="WarehouseOriginal"/>).</summary>
        private static bool ReadPlantaSeed(
            Document document, List<(ObjectId BlockId, RackEmbedDocument Embed)> plantaBlocks, ObjectId pickedId, out PlantaSeed seed, out string problem)
        {
            seed = default;
            problem = "la vista en planta no tiene copias insertadas, o no se pudo medir su tamaño.";
            try
            {
                using (document.LockDocument())
                using (var transaction = document.Database.TransactionManager.StartTransaction())
                {
                    var references = PlantaReferences(transaction, document.Database, plantaBlocks);
                    var chosen = WarehouseOriginal.Choose(references.Select(planta => planta.ObjectId).ToList(), pickedId);
                    if (chosen < 0)
                    {
                        if (references.Count > 0) problem = WarehouseOriginal.SeveralText(references.Count);
                        transaction.Commit();
                        return false;
                    }

                    var reference = references[chosen];
                    seed = SeedOf(transaction, reference); // T5 al: the measure, extracted with the same body (the window measures the same way)

                    transaction.Commit();
                }
            }
            catch (System.Exception ex)
            {
                RackLog.Exception("Leer rack semilla para RACKLAYOUT", ex);
                return false;
            }

            return seed.FootprintX > 0.0 && seed.FootprintY > 0.0;
        }

        /// <summary>Every reference in the model space of those plantas.</summary>
        private static List<BlockReference> PlantaReferences(
            Transaction transaction, Database database, IEnumerable<(ObjectId BlockId, RackEmbedDocument Embed)> plantaBlocks)
        {
            var modelSpaceId = SymbolUtilityServices.GetBlockModelSpaceId(database);
            var references = new List<BlockReference>();
            foreach (var planta in plantaBlocks)
            {
                var record = (BlockTableRecord)transaction.GetObject(planta.BlockId, OpenMode.ForRead);
                foreach (ObjectId referenceId in record.GetBlockReferenceIds(directOnly: true, forceValidity: false))
                {
                    if (referenceId.IsErased) continue;
                    if (transaction.GetObject(referenceId, OpenMode.ForRead) is BlockReference reference && reference.OwnerId == modelSpaceId)
                        references.Add(reference);
                }
            }

            return references;
        }

        /// <summary>
        /// T5 al: the measure of a planta reference as the seed of a layout (extracted from <see cref="ReadPlantaSeed"/> without changing its
        /// body; RACKALMACENLEER and RACKALMACENCOLOCAR of the window use it too). Its footprint is the bounding box of the reference.
        /// </summary>
        private static PlantaSeed SeedOf(Transaction transaction, BlockReference reference)
        {
            var seed = default(PlantaSeed);
            var extents = reference.GeometricExtents; // throws on degenerate geometry → caught below
            seed.DefinitionId = reference.BlockTableRecord;
            seed.Payload = RackBlockData.Read(transaction, seed.DefinitionId);
            seed.OriginX = reference.Position.X;
            seed.OriginY = reference.Position.Y;
            seed.OriginZ = reference.Position.Z;
            seed.LayerId = reference.LayerId;
            seed.FootprintX = extents.MaxPoint.X - extents.MinPoint.X;
            seed.FootprintY = extents.MaxPoint.Y - extents.MinPoint.Y;
            seed.OffsetX = extents.MinPoint.X - reference.Position.X;
            seed.OffsetY = extents.MinPoint.Y - reference.Position.Y;
            seed.Rotation = reference.Rotation;
            seed.Scale = reference.ScaleFactors;
            return seed;
        }

        private static int PlaceGrid(Document document, WarehouseGridPlan plan, PlantaSeed seed, RackEmbedDocument embed, bool independent, bool regen = true) // T5 al: regen
        {
            var database = document.Database;
            var placed = 0;
            var textHeight = Math.Max(Math.Min(seed.FootprintX, seed.FootprintY) * 0.15, 3.0);

            using (document.LockDocument())
            using (var transaction = database.TransactionManager.StartTransaction())
            {
                var modelSpace = (BlockTableRecord)transaction.GetObject(
                    SymbolUtilityServices.GetBlockModelSpaceId(database), OpenMode.ForWrite);
                var labelLayer = LayerHelper.EnsureLayer(database, transaction, LayoutLabelLayer, 4); // cyan

                foreach (var cell in plan.Cells)
                {
                    if (!cell.IsSeed) // the seed rack already exists; only the OTHER cells get a new reference
                    {
                        var definitionId = seed.DefinitionId;
                        if (independent)
                        {
                            var copyName = ComposeCopyName(embed.Name, cell.Label);
                            // I-47 G14: mismo contrato que RACKDUPLICAR. Al lanzar sin commit, el lote entero se
                            // deshace: ninguna celda queda colocada con la identidad de otro rack dentro.
                            var restamped = RackEnvelopeRestamp.RestampEnvelope(seed.Payload, copyName);

                            if (!restamped.IsSuccess)
                            {
                                throw new InvalidOperationException(restamped.Error);
                            }

                            definitionId = RackCloner.CloneDefinition(database, transaction, seed.DefinitionId, copyName, restamped.DesignJson, embed.Name, copyName);
                        }

                        // Every copy keeps the seed's orientation/mirror. NOTE (back-to-back v1): the paired row is placed
                        // at the correct spacing (shared flue) but is NOT flipped to face the opposite aisle — a real
                        // back-to-back mirrors the pair. In planta that facing is usually cosmetic; a true mirror (a 180°
                        // turn + bbox-shift accounting) is a future refinement.
                        var reference = new BlockReference(ToPoint3d(WarehousePlacementPoints.OfGrid(cell, seed.OriginZ)), definitionId)
                        {
                            Rotation = seed.Rotation,
                            ScaleFactors = seed.Scale,
                            LayerId = seed.LayerId
                        };
                        modelSpace.AppendEntity(reference);
                        transaction.AddNewlyCreatedDBObject(reference, true);
                        placed++;
                    }

                    AppendLabel(modelSpace, transaction, labelLayer, cell, seed, textHeight); // label every cell, seed too
                }

                transaction.Commit();
            }

            if (regen) document.Editor.Regen(); // T5 al: the window regenerates after it knows the placement was committed
            return placed;
        }

        /// <summary>A cell's label, a DBText centred on the rack's footprint, on the layout layer (togglable apart).</summary>
        private static void AppendLabel(BlockTableRecord modelSpace, Transaction transaction, ObjectId layerId, WarehouseCell cell, PlantaSeed seed, double textHeight)
        {
            var center = ToPoint3d(WarehousePlacementPoints.OfLabel(
                cell.X + seed.OffsetX, cell.Y + seed.OffsetY, seed.FootprintX, seed.FootprintY, seed.OriginZ));

            var label = new DBText
            {
                Height = textHeight,
                TextString = cell.Label,
                LayerId = layerId,
                HorizontalMode = TextHorizontalMode.TextCenter,
                VerticalMode = TextVerticalMode.TextVerticalMid,
                Position = center,
                AlignmentPoint = center
            };

            modelSpace.AppendEntity(label);
            transaction.AddNewlyCreatedDBObject(label, true);
            label.AdjustAlignment(modelSpace.Database);
        }

        private static Point3d ToPoint3d(WarehousePoint point) => new Point3d(point.X, point.Y, point.Z);

        /// <summary>The per-cell client name: the rack's base name plus the cell label, e.g. "Rack A" → "Rack A B3".</summary>
        private static string ComposeCopyName(string baseName, string label)
            => (string.IsNullOrWhiteSpace(baseName) ? "Rack" : baseName.Trim()) + " " + label;
    }
}
