using System;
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
    /// I-79 (Lote 1): turns the lateral schematic of a tower into ONE block definition: a polyline per curve and a text per text of the
    /// schematic, the very object the page previewed; it computes no geometry. Structure (floor, posts, beam, beds, pallets) on layer 0
    /// «por bloque», as the section of «Perfil estructural», so the reference decides colour, linetype and lineweight; the arrows, the
    /// dimension lines and the texts on <c>RACKCAD_ANOTACIONES</c> (decision D-08). No rack data: it is a loose block.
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
                if (curve.Role == PickTowerSchematicRole.Arrow || curve.Role == PickTowerSchematicRole.Dimension)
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

        private static string SuggestName(PickTowerSchematic schematic)
        {
            var name = schematic.Section?.Name;
            if (string.IsNullOrWhiteSpace(name)) name = "TORRE";
            return Sanitize(BlockNamePrefix + name.Trim());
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

    /// <summary>I-79 (Lote 1): what an insertion did: placed or not, its block, its failure, whether the failure came after the commit.</summary>
    internal sealed class PickTowerInsertOutcome
    {
        private PickTowerInsertOutcome(bool success, bool placed, string blockName, string errorMessage)
        {
            Success = success;
            Placed = placed;
            BlockName = blockName;
            ErrorMessage = errorMessage;
        }

        /// <summary>False only when something failed; a cancelled point is a SUCCESS that placed nothing.</summary>
        public bool Success { get; }

        public bool Placed { get; }

        public string BlockName { get; }

        public string ErrorMessage { get; }

        internal static PickTowerInsertOutcome Inserted(string blockName) => new PickTowerInsertOutcome(true, true, blockName, null);

        internal static PickTowerInsertOutcome Cancelled() => new PickTowerInsertOutcome(true, false, null, null);

        internal static PickTowerInsertOutcome Failure(string message) => new PickTowerInsertOutcome(false, false, null, message);

        /// <summary>The block WAS committed and what failed came after (the regen): placed, but not a success.</summary>
        internal static PickTowerInsertOutcome FailedAfterCommit(string blockName, string message) => new PickTowerInsertOutcome(false, true, blockName, message);
    }

    /// <summary>
    /// I-79 (Lote 1): asks the insertion point FIRST (a cancelled point creates nothing) and then draws the schematic there: definition and
    /// reference in ONE transaction, so one «U» undoes it, and one regen; the model is the insertion of «Perfil estructural».
    /// </summary>
    internal static class PickTowerInsertService
    {
        internal static PickTowerInsertOutcome Insert(Document document, PickTowerSchematic schematic)
        {
            var point = document.Editor.GetPoint(new PromptPointOptions("\nPunto de insercion de la torre (esquina izquierda, al nivel de piso): ") { AllowNone = false });
            if (point.Status != PromptStatus.OK) return PickTowerInsertOutcome.Cancelled();

            string blockName = null;
            var committed = false;
            try
            {
                using (document.LockDocument())
                {
                    using (var transaction = document.Database.TransactionManager.StartTransaction())
                    {
                        var definitionId = PickTowerMaterializer.CreateBlockDefinition(document.Database, transaction, schematic, out blockName);
                        PickTowerMaterializer.InsertReference(document.Database, transaction, definitionId, point.Value);
                        transaction.Commit();
                        committed = true;
                    }

                    SystemBlockWriter.ApplyRegen(document, regen: true);
                }

                return PickTowerInsertOutcome.Inserted(blockName);
            }
            catch (System.Exception ex)
            {
                // Before the commit nothing reached the drawing; after it (the regen failed) the tower IS in the drawing.
                return committed ? PickTowerInsertOutcome.FailedAfterCommit(blockName, ex.Message) : PickTowerInsertOutcome.Failure(ex.Message);
            }
        }
    }
}
