using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;
using Autodesk.AutoCAD.ApplicationServices;
using Autodesk.AutoCAD.DatabaseServices;
using Autodesk.AutoCAD.EditorInput;
using Autodesk.AutoCAD.Geometry;
using RackCad.Application.Systems.PickTower;
using RackCad.Plugin.Drawing.StructuralSections;
using RackCad.Plugin.Systems.Shared;

namespace RackCad.Plugin.Drawing.PickTower
{
    /// <summary>
    /// I-79 (Lote 1): turns one view of a tower into ONE block definition: a polyline per curve and a text per text of the schematic, the
    /// very object the page previewed; it computes no geometry. Structure (floor, posts, beam, beds, pallets, outlines) on layer 0 «por
    /// bloque», as the section of «Perfil estructural», so the reference decides colour, linetype and lineweight; the arrows, the dimension
    /// lines, the lines of the table (Lote 2) and the texts on <c>RACKCAD_ANOTACIONES</c> (decision D-08). No rack data: it is a loose block.
    /// The name of the block is the one of the tower plus the suffix of its view (<see cref="PickTowerSchematic.BlockSuffix"/>).
    /// </summary>
    internal static class PickTowerMaterializer
    {
        public const string BlockNamePrefix = "RACKCAD_TORRE_";

        internal static ObjectId CreateBlockDefinition(Database database, Transaction transaction, PickTowerSchematic schematic, out string blockName)
        {
            if (schematic == null) throw new ArgumentNullException(nameof(schematic));

            var blockTable = (BlockTable)transaction.GetObject(database.BlockTableId, OpenMode.ForWrite);
            blockName = UniqueBlockName(blockTable, SuggestName(schematic));
            var annotationLayerId = LayerHelper.EnsureLayer(database, transaction, StructuralSectionMaterializer.AnnotationLayer, 2); // yellow

            var definition = new BlockTableRecord { Name = blockName, Origin = Point3d.Origin };
            var definitionId = blockTable.Add(definition);
            transaction.AddNewlyCreatedDBObject(definition, true);

            foreach (var curve in schematic.Curves)
            {
                var polyline = new Polyline(curve.Points.Count);
                for (var i = 0; i < curve.Points.Count; i++)
                    polyline.AddVertexAt(i, new Point2d(curve.Points[i].X, curve.Points[i].Y), 0.0, 0.0, 0.0);
                polyline.Closed = curve.IsClosed;
                if (IsAnnotation(curve.Role))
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

            return definitionId;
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

        // The name of the tower, cut so the suffix of the view always fits, then the suffix: the lateral keeps the name of Lote 1.
        private static string SuggestName(PickTowerSchematic schematic)
        {
            var name = schematic.Section?.Name;
            if (string.IsNullOrWhiteSpace(name)) name = "TORRE";
            var head = Sanitize(BlockNamePrefix + name.Trim());
            if (head.Length > 180) head = head.Substring(0, 180);
            return head + Sanitize(schematic.BlockSuffix ?? string.Empty);
        }

        // Letters (accents folded), digits, «_» and «-»; anything else becomes «_».
        private static string Sanitize(string name)
        {
            var folded = name.Normalize(NormalizationForm.FormD);
            var builder = new StringBuilder(folded.Length);
            foreach (var ch in folded)
            {
                if (CharUnicodeInfo.GetUnicodeCategory(ch) == UnicodeCategory.NonSpacingMark) continue;
                builder.Append((ch >= 'A' && ch <= 'Z') || (ch >= 'a' && ch <= 'z') || (ch >= '0' && ch <= '9') || ch == '_' || ch == '-' ? ch : '_');
            }

            var result = builder.ToString();
            return result.Length > 200 ? result.Substring(0, 200) : result;
        }

        private static string UniqueBlockName(BlockTable blockTable, string baseName)
        {
            if (!blockTable.Has(baseName)) return baseName;
            for (var suffix = 2; suffix < int.MaxValue; suffix++)
            {
                var candidate = baseName + "_" + suffix.ToString(CultureInfo.InvariantCulture);
                if (!blockTable.Has(candidate)) return candidate;
            }

            throw new InvalidOperationException("No hay un nombre de bloque libre para la torre.");
        }
    }

    /// <summary>I-79 (Lote 1): what an insertion did: placed or not, its blocks (one per view), its failure, whether the failure came after the commit.</summary>
    internal sealed class PickTowerInsertOutcome
    {
        private PickTowerInsertOutcome(bool success, bool placed, IReadOnlyList<string> blockNames, string errorMessage)
        {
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

        internal static PickTowerInsertOutcome Inserted(IReadOnlyList<string> blockNames) => new PickTowerInsertOutcome(true, true, blockNames, null);

        internal static PickTowerInsertOutcome Cancelled() => new PickTowerInsertOutcome(true, false, null, null);

        internal static PickTowerInsertOutcome Failure(string message) => new PickTowerInsertOutcome(false, false, null, message);

        /// <summary>The block WAS committed and what failed came after (the regen): placed, but not a success.</summary>
        internal static PickTowerInsertOutcome FailedAfterCommit(IReadOnlyList<string> blockNames, string message) => new PickTowerInsertOutcome(false, true, blockNames, message);
    }

    /// <summary>
    /// I-79 (Lote 1): asks the insertion point FIRST (a cancelled point creates nothing) and then draws there every view of the sheet (Lote 2),
    /// each one its definition and its reference, the first at the point and the next ones to its right as the sheet says: all in ONE
    /// transaction, so one «U» undoes them all, and one regen; the model is the insertion of «Perfil estructural».
    /// </summary>
    internal static class PickTowerInsertService
    {
        internal static PickTowerInsertOutcome Insert(Document document, PickTowerSheet sheet)
        {
            var point = document.Editor.GetPoint(new PromptPointOptions("\nPunto de insercion de la torre (esquina izquierda, al nivel de piso): ") { AllowNone = false });
            if (point.Status != PromptStatus.OK) return PickTowerInsertOutcome.Cancelled();

            var blockNames = new List<string>();
            var committed = false;
            try
            {
                using (document.LockDocument())
                {
                    using (var transaction = document.Database.TransactionManager.StartTransaction())
                    {
                        foreach (var view in sheet.ViewsOrEmpty)
                        {
                            var definitionId = PickTowerMaterializer.CreateBlockDefinition(document.Database, transaction, view.Schematic, out var blockName);
                            PickTowerMaterializer.InsertReference(document.Database, transaction, definitionId, point.Value + new Vector3d(view.OffsetX, 0.0, 0.0));
                            blockNames.Add(blockName);
                        }

                        transaction.Commit();
                        committed = true;
                    }

                    SystemBlockWriter.ApplyRegen(document, regen: true);
                }

                return PickTowerInsertOutcome.Inserted(blockNames);
            }
            catch (System.Exception ex)
            {
                // Before the commit nothing reached the drawing; after it (the regen failed) the tower IS in the drawing.
                return committed ? PickTowerInsertOutcome.FailedAfterCommit(blockNames, ex.Message) : PickTowerInsertOutcome.Failure(ex.Message);
            }
        }
    }
}
