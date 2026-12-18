using System;
using System.Collections.Generic;
using System.Linq;
using Autodesk.AutoCAD.ApplicationServices;
using Autodesk.AutoCAD.DatabaseServices;
using Autodesk.AutoCAD.EditorInput;
using Autodesk.AutoCAD.Geometry;
using RackCad.Application.Systems.PickTower;
using RackCad.Application.VentanaRackCad;
using RackCad.Domain.Systems.Shared;
using RackCad.Plugin.Drawing.StructuralSections;
using RackCad.Plugin.Systems.Shared;

namespace RackCad.Plugin.Drawing.PickTower
{
    /// <summary>
    /// I-79 (Lote 1): turns one view of a tower into ONE block definition: a polyline per curve and a text per text of the schematic, the
    /// very object the page previewed; it computes no geometry. Structure (floor, posts, beam, beds, pallets, outlines) on layer 0 «por
    /// bloque», as the section of «Perfil estructural», so the reference decides colour, linetype and lineweight; the arrows, the dimension
    /// lines, the lines of the table (Lote 2) and the texts on <c>RACKCAD_ANOTACIONES</c> (decision D-08). Since Lote 4 (ADR-0073) the insertion
    /// writes the envelope of the tower on each definition (<see cref="PickTowerInsertService"/>); this class draws, it stores nothing.
    /// The name of the block comes from <see cref="PickTowerBlockNames"/>: the one of the tower plus the suffix of its view, and one number
    /// shared by every view of the insertion when a name is taken.
    /// </summary>
    internal static class PickTowerMaterializer
    {
        /// <summary>The names of the blocks of every view of the sheet, free in the drawing and sharing one number (review of Lote 2).</summary>
        internal static IReadOnlyList<string> ReserveNames(Database database, Transaction transaction, PickTowerSheet sheet)
        {
            var blockTable = (BlockTable)transaction.GetObject(database.BlockTableId, OpenMode.ForRead);
            var suggested = sheet.ViewsOrEmpty.Select(view => PickTowerBlockNames.Suggest(view.Schematic)).ToArray();
            return PickTowerBlockNames.Reserve(suggested, blockTable.Has);
        }

        internal static ObjectId CreateBlockDefinition(Database database, Transaction transaction, PickTowerSchematic schematic, string blockName)
        {
            if (schematic == null) throw new ArgumentNullException(nameof(schematic));
            if (string.IsNullOrWhiteSpace(blockName)) throw new ArgumentException("Falta el nombre del bloque.", nameof(blockName));

            var blockTable = (BlockTable)transaction.GetObject(database.BlockTableId, OpenMode.ForWrite);
            var definition = new BlockTableRecord { Name = blockName, Origin = Point3d.Origin };
            var definitionId = blockTable.Add(definition);
            transaction.AddNewlyCreatedDBObject(definition, true);
            DrawInto(database, transaction, blockTable, definition, schematic);
            return definitionId;
        }

        /// <summary>
        /// Lote 5 (decision D-38): redefines the block of a view IN PLACE with a new schematic: its entities are erased and the view is drawn
        /// again inside the caller's transaction, so every reference keeps its place and changes on the regen. The blocks of the pieces it
        /// referenced stay in the drawing (never redefined, D-18). Each reference recomputes its graphics and extents: a view that grew is
        /// selectable over its new part (the defect the header drawer and Cantilever document).
        /// </summary>
        internal static void RedefineBlock(Database database, Transaction transaction, ObjectId blockId, PickTowerSchematic schematic)
        {
            if (schematic == null) throw new ArgumentNullException(nameof(schematic));

            var blockTable = (BlockTable)transaction.GetObject(database.BlockTableId, OpenMode.ForWrite);
            var definition = (BlockTableRecord)transaction.GetObject(blockId, OpenMode.ForWrite);
            foreach (ObjectId entityId in definition)
            {
                var entity = (Entity)transaction.GetObject(entityId, OpenMode.ForWrite);
                entity.Erase();
            }

            DrawInto(database, transaction, blockTable, definition, schematic);

            foreach (ObjectId referenceId in definition.GetBlockReferenceIds(directOnly: true, forceValidity: true))
            {
                var reference = (BlockReference)transaction.GetObject(referenceId, OpenMode.ForWrite);
                // Opening for write records no undo; this no-op assignment does, so U and REDO repaint every reference of the redefined
                // block (F4-S2-03, review of Lote 5).
                reference.Position = reference.Position;
                reference.RecordGraphicsModified(true);
            }
        }

        /// <summary>
        /// Lote 5 (D-38): a view the new section lacks (the plan of a level gone): every reference of its block and the block itself are erased,
        /// so the drawing keeps no view of the tower with the old design (the views of a rack are found by the data of their blocks).
        /// </summary>
        internal static void EraseView(Transaction transaction, ObjectId blockId)
        {
            var definition = (BlockTableRecord)transaction.GetObject(blockId, OpenMode.ForWrite);
            foreach (ObjectId referenceId in definition.GetBlockReferenceIds(directOnly: true, forceValidity: true))
            {
                var reference = (BlockReference)transaction.GetObject(referenceId, OpenMode.ForWrite);
                reference.Erase();
            }

            definition.Erase();
        }

        // The curves, the texts and the pieces of a view, inside its definition (a new one, or one whose entities were just erased).
        private static void DrawInto(Database database, Transaction transaction, BlockTable blockTable, BlockTableRecord definition, PickTowerSchematic schematic)
        {
            var annotationLayerId = LayerHelper.EnsureLayer(database, transaction, StructuralSectionMaterializer.AnnotationLayer, 2); // yellow

            foreach (var curve in schematic.Curves) AppendCurve(definition, transaction, curve, annotationLayerId);

            foreach (var text in schematic.Texts)
            {
                var anchor = new Point3d(text.Position.X, text.Position.Y, 0.0);
                var label = new DBText
                {
                    Height = text.Height > 0 ? text.Height : PickTowerSchematicBuilder.TextHeight,
                    TextString = text.Text ?? string.Empty,
                    LayerId = annotationLayerId,
                    ColorIndex = 256,
                    Linetype = "ByLayer",
                    HorizontalMode = text.Align == PickTowerTextAlign.Left ? TextHorizontalMode.TextLeft
                        : text.Align == PickTowerTextAlign.Right ? TextHorizontalMode.TextRight
                        : TextHorizontalMode.TextCenter,
                    VerticalMode = TextVerticalMode.TextVerticalMid,
                    Position = anchor,
                    AlignmentPoint = anchor,
                };
                definition.AppendEntity(label);
                transaction.AddNewlyCreatedDBObject(label, true);
                label.AdjustAlignment(database); // the drawn position follows the alignment modes
            }

            // Lote 3 (decision D-18): each piece of the structure, a reference to the block of its name at its corner: the block of the drawing
            // or of the library when there is one, else the provisional one, created once. On layer 0 «por bloque», as the structure. A mirrored
            // piece (the right block, D-23) goes at the lower RIGHT corner of its box with an X scale of -1, as the lateral of the headers does.
            foreach (var piece in schematic.PiecesOrEmpty)
            {
                var pieceId = EnsurePieceDefinition(transaction, blockTable, piece);
                var reference = new BlockReference(new Point3d(piece.Mirrored ? piece.Corner.X + piece.Width : piece.Corner.X, piece.Corner.Y, 0.0), pieceId)
                {
                    ScaleFactors = piece.Mirrored ? new Scale3d(-1.0, 1.0, 1.0) : new Scale3d(1.0),
                    Layer = "0",
                    ColorIndex = 0,
                    Linetype = "ByBlock",
                    LineWeight = LineWeight.ByBlock,
                };
                definition.AppendEntity(reference);
                transaction.AddNewlyCreatedDBObject(reference, true);
            }
        }

        /// <summary>
        /// Lote 3 (decision D-18): the block of a piece. A block of that name that the drawing has (drawn by the Owner, imported from the library
        /// or created by an earlier insertion) is used as it is and NEVER redefined; when there is none, it is created with the provisional
        /// geometry of <see cref="PickTowerProvisionalBlocks"/>, on layer 0 «por bloque».
        /// </summary>
        internal static ObjectId EnsurePieceDefinition(Transaction transaction, BlockTable blockTable, PickTowerPiece piece)
        {
            var name = piece.BlockName;
            if (blockTable.Has(name))
            {
                var existing = blockTable[name];
                if (!existing.IsErased) return existing;
            }

            var definition = new BlockTableRecord { Name = name, Origin = Point3d.Origin };
            var definitionId = blockTable.Add(definition);
            transaction.AddNewlyCreatedDBObject(definition, true);
            foreach (var curve in PickTowerProvisionalBlocks.CurvesOf(piece.Kind, piece.Width, piece.Height))
                AppendCurve(definition, transaction, curve, ObjectId.Null);
            return definitionId;
        }

        /// <summary>The names of the blocks of the pieces of every view of the sheet, once each.</summary>
        internal static IReadOnlyList<string> PieceBlockNames(PickTowerSheet sheet) =>
            PieceBlockNames(sheet.ViewsOrEmpty.Select(view => view.Schematic));

        /// <summary>Lote 5: the same, for the views «Actualizar» redraws.</summary>
        internal static IReadOnlyList<string> PieceBlockNames(IEnumerable<PickTowerSchematic> views) =>
            views.Where(view => view != null).SelectMany(view => view.PiecesOrEmpty).Select(piece => piece.BlockName).Distinct(StringComparer.OrdinalIgnoreCase).ToList();

        // One polyline of a curve: the structure on layer 0 «por bloque», so the reference decides how it looks; the annotation on its layer.
        private static void AppendCurve(BlockTableRecord definition, Transaction transaction, PickTowerCurve curve, ObjectId annotationLayerId)
        {
            var polyline = new Polyline(curve.Points.Count);
            for (var i = 0; i < curve.Points.Count; i++)
                polyline.AddVertexAt(i, new Point2d(curve.Points[i].X, curve.Points[i].Y), 0.0, 0.0, 0.0);
            polyline.Closed = curve.IsClosed;
            if (IsAnnotation(curve.Role) && !annotationLayerId.IsNull)
            {
                // The annotation layer decides how they look, whatever the current color or linetype of the drawing.
                polyline.LayerId = annotationLayerId;
                polyline.ColorIndex = 256;
                polyline.Linetype = "ByLayer";
                polyline.LineWeight = LineWeight.ByLayer;
            }
            else
            {
                // Layer 0 set explicitly: a new entity is born on the current layer.
                polyline.Layer = "0";
                polyline.ColorIndex = 0;
                polyline.Linetype = "ByBlock";
                polyline.LineWeight = LineWeight.ByBlock;
            }

            definition.AppendEntity(polyline);
            transaction.AddNewlyCreatedDBObject(polyline, true);
        }

        internal static ObjectId InsertReference(Database database, Transaction transaction, ObjectId definitionId, Point3d insertion)
        {
            var modelSpace = (BlockTableRecord)transaction.GetObject(SymbolUtilityServices.GetBlockModelSpaceId(database), OpenMode.ForWrite);
            var reference = new BlockReference(insertion, definitionId);
            modelSpace.AppendEntity(reference);
            transaction.AddNewlyCreatedDBObject(reference, true);
            return reference.ObjectId;
        }

        /// <summary>The arrows, the dimension lines and the lines of the table are annotation; the rest is structure.</summary>
        internal static bool IsAnnotation(PickTowerSchematicRole role) =>
            role == PickTowerSchematicRole.Arrow || role == PickTowerSchematicRole.Dimension || role == PickTowerSchematicRole.Table;
    }

    /// <summary>I-79 (Lote 1): what an insertion did: placed or not, its blocks (one per view), its failure, whether the failure came after the commit.</summary>
    internal sealed class PickTowerInsertOutcome
    {
        private PickTowerInsertOutcome(bool success, bool placed, IReadOnlyList<string> blockNames, string errorMessage, int libraryBlocks = 0,
            string rackName = null)
        {
            RackName = rackName;
            LibraryBlocks = libraryBlocks;
            Success = success;
            Placed = placed;
            BlockNames = blockNames ?? Array.Empty<string>();
            ErrorMessage = errorMessage;
        }

        /// <summary>False only when something failed; a cancelled point is a SUCCESS that placed nothing.</summary>
        public bool Success { get; }

        public bool Placed { get; }

        public IReadOnlyList<string> BlockNames { get; }

        public string ErrorMessage { get; }

        /// <summary>Lote 3: the blocks of pieces the library copied into the drawing before a failure that left no view.</summary>
        public int LibraryBlocks { get; }

        /// <summary>Lote 4: the name the tower was saved with, once the views reached the drawing; null otherwise.</summary>
        public string RackName { get; }

        internal static PickTowerInsertOutcome Inserted(IReadOnlyList<string> blockNames, string rackName) =>
            new PickTowerInsertOutcome(true, true, blockNames, null, 0, rackName);

        internal static PickTowerInsertOutcome Cancelled() => new PickTowerInsertOutcome(true, false, null, null);

        internal static PickTowerInsertOutcome Failure(string message, int libraryBlocks = 0) => new PickTowerInsertOutcome(false, false, null, message, libraryBlocks);

        /// <summary>The block WAS committed and what failed came after (the regen): placed, but not a success.</summary>
        internal static PickTowerInsertOutcome FailedAfterCommit(IReadOnlyList<string> blockNames, string message, string rackName) =>
            new PickTowerInsertOutcome(false, true, blockNames, message, 0, rackName);
    }

    /// <summary>
    /// I-79 (Lote 1): asks the insertion point FIRST (a cancelled point creates nothing) and then draws there every view of the sheet (Lote 2),
    /// each one its definition and its reference, the first at the point and the next ones to its right as the sheet says: all in ONE
    /// transaction, so one «U» undoes them all, and one regen; the model is the insertion of «Perfil estructural». Lote 4 (ADR-0073): the tower
    /// is a rack: its name (the one of the page, or the automatic «Torre N», decision D-27) is resolved before the lock, the sheet is laid out
    /// again with it, and every definition gets the envelope of the tower (one new identity for the insertion) in the same transaction.
    /// </summary>
    internal static class PickTowerInsertService
    {
        internal static PickTowerInsertOutcome Insert(Document document, PickTowerSheet sheet)
        {
            var point = document.Editor.GetPoint(new PromptPointOptions(PickTowerDoorRules.PointPromptOf(sheet)) { AllowNone = false });
            if (point.Status != PromptStatus.OK) return PickTowerInsertOutcome.Cancelled();

            var blockNames = new List<string>();
            var committed = false;
            var imported = 0;
            string rackName = null;
            try
            {
                // Lote 4 (D-27): the name of the rack, read from the envelopes of the drawing (a read of its own); the views are laid out again
                // with it, so their titles and blocks say it. Before the lock and the import: a failure here leaves the drawing as it was.
                rackName = RackNewRackName.Resolve(document, RackSystemKind.PickTower, sheet.Section.Name?.Trim());
                sheet = PickTowerSheetBuilder.Named(sheet, rackName);
                var rackId = Guid.NewGuid().ToString();
                var designJson = PickTowerDesign.JsonOf(sheet.Section);

                using (document.LockDocument())
                {
                    // Lote 3: the blocks of the pieces that the drawing lacks and the library has come in first, outside the transaction, as
                    // every import of RackCad; the ones neither has are created provisional inside it. Best effort: a library missing or
                    // locked leaves them to the provisional ones.
                    imported = BlockLibraryImporter.EnsureBlocks(document.Database, PickTowerMaterializer.PieceBlockNames(sheet));

                    using (var transaction = document.Database.TransactionManager.StartTransaction())
                    {
                        var views = sheet.ViewsOrEmpty;
                        var names = PickTowerMaterializer.ReserveNames(document.Database, transaction, sheet);
                        for (var i = 0; i < views.Count; i++)
                        {
                            var definitionId = PickTowerMaterializer.CreateBlockDefinition(document.Database, transaction, views[i].Schematic, names[i]);
                            RackBlockData.Write(transaction, definitionId, PickTowerDesign.PayloadOf(designJson, rackId, rackName, views[i].Schematic));
                            PickTowerMaterializer.InsertReference(document.Database, transaction, definitionId, point.Value + new Vector3d(views[i].OffsetX, 0.0, 0.0));
                            blockNames.Add(names[i]);
                        }

                        transaction.Commit();
                        committed = true;
                    }

                    SystemBlockWriter.ApplyRegen(document, regen: true);
                }

                return PickTowerInsertOutcome.Inserted(blockNames, rackName);
            }
            catch (System.Exception ex)
            {
                // Before the commit no view reached the drawing, only the blocks the library had copied (review of Lote 3: the answer says so);
                // after it (the regen failed) the tower IS in the drawing.
                return committed ? PickTowerInsertOutcome.FailedAfterCommit(blockNames, ex.Message, rackName) : PickTowerInsertOutcome.Failure(ex.Message, imported);
            }
        }
    }
}
