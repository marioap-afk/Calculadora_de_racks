using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text;
using Autodesk.AutoCAD.ApplicationServices;
using Autodesk.AutoCAD.DatabaseServices;
using Autodesk.AutoCAD.EditorInput;
using Autodesk.AutoCAD.Geometry;
using RackCad.Application.Systems.Mezzanine;
using RackCad.Application.Systems.Shared.Access;
using RackCad.Plugin.Drawing.StructuralSections;
using RackCad.Plugin.Systems.Shared;

namespace RackCad.Plugin.Drawing.Mezzanine
{
    /// <summary>
    /// I-78 (Lote 2): turns the plan of a mezzanine floor into ONE block definition: a polyline per curve, a text per text and a nested
    /// reference per block of the plan, the very object the page previewed; it computes no geometry. Edge, joints, structure, barandal and
    /// accesses on layer 0 «por bloque», as the section of «Perfil estructural», so the reference decides colour, linetype and lineweight; the
    /// arrows, the dimension lines and the texts on <c>RACKCAD_ANOTACIONES</c> (decision D-08). The blocks of the plan (posts, gates, ladders,
    /// columns) keep the name the catalog would give them: the insertion first brings the ones the drawing lacks from the block library, as
    /// every system does; a block the drawing has (its own or the library's) is used as it is, and only one that neither has is defined from
    /// its provisional geometry (ADR-0072), so the Owner draws it once and no code changes. No rack data: it is a loose block.
    /// </summary>
    internal static class MezzanineMaterializer
    {
        public const string BlockNamePrefix = "RACKCAD_MEZZANINE_";

        /// <summary>
        /// The definition of the plan; <paramref name="provisionalBlocks"/> is how many blocks of the plan the drawing lacked and were defined
        /// from their provisional geometry.
        /// </summary>
        internal static ObjectId CreateBlockDefinition(Database database, Transaction transaction, AccessSketch plan, out string blockName, out int provisionalBlocks)
        {
            if (plan == null) throw new ArgumentNullException(nameof(plan));

            var blockTable = (BlockTable)transaction.GetObject(database.BlockTableId, OpenMode.ForWrite);
            var annotationLayerId = LayerHelper.EnsureLayer(database, transaction, StructuralSectionMaterializer.AnnotationLayer, 2); // yellow

            // The blocks of the plan first: the drawing's own, or the provisional one where it has none.
            provisionalBlocks = 0;
            var nested = new Dictionary<string, ObjectId>(StringComparer.OrdinalIgnoreCase);
            foreach (var definition in plan.Definitions)
            {
                if (blockTable.Has(definition.Name))
                {
                    nested[definition.Name] = blockTable[definition.Name];
                    continue;
                }

                var record = new BlockTableRecord { Name = definition.Name, Origin = Point3d.Origin, Comments = definition.Description ?? string.Empty };
                nested[definition.Name] = blockTable.Add(record);
                transaction.AddNewlyCreatedDBObject(record, true);
                foreach (var curve in definition.ProvisionalCurves) Append(record, transaction, curve, annotationLayerId);
                provisionalBlocks++;
            }

            blockName = UniqueBlockName(blockTable, SuggestName(plan));
            var outer = new BlockTableRecord { Name = blockName, Origin = Point3d.Origin };
            var outerId = blockTable.Add(outer);
            transaction.AddNewlyCreatedDBObject(outer, true);

            foreach (var curve in plan.Curves) Append(outer, transaction, curve, annotationLayerId);

            foreach (var placement in plan.Blocks)
            {
                if (!nested.TryGetValue(placement.BlockName, out var id)) continue; // a placement without its definition is never drawn half
                var reference = new BlockReference(new Point3d(placement.Insertion.X, placement.Insertion.Y, 0.0), id)
                {
                    Rotation = placement.RotationDegrees * Math.PI / 180.0,
                    ScaleFactors = new Scale3d(placement.ScaleX, placement.ScaleY, 1.0),
                };
                // Layer 0 «por bloque», as the curves: the outer reference decides how it looks.
                reference.Layer = "0";
                reference.ColorIndex = 0;
                reference.Linetype = "ByBlock";
                reference.LineWeight = LineWeight.ByBlock;
                outer.AppendEntity(reference);
                transaction.AddNewlyCreatedDBObject(reference, true);
            }

            foreach (var text in plan.Texts)
            {
                var anchor = new Point3d(text.Position.X, text.Position.Y, 0.0);
                var label = new DBText
                {
                    Height = text.Height > 0 ? text.Height : 6.0,
                    TextString = text.Text ?? string.Empty,
                    Rotation = text.RotationDegrees * Math.PI / 180.0,
                    LayerId = annotationLayerId,
                    ColorIndex = 256,
                    Linetype = "ByLayer",
                    HorizontalMode = text.Align == AccessTextAlign.Left ? TextHorizontalMode.TextLeft
                        : text.Align == AccessTextAlign.Right ? TextHorizontalMode.TextRight
                        : TextHorizontalMode.TextCenter,
                    VerticalMode = TextVerticalMode.TextVerticalMid,
                    Position = anchor,
                    AlignmentPoint = anchor,
                };
                outer.AppendEntity(label);
                transaction.AddNewlyCreatedDBObject(label, true);
                label.AdjustAlignment(database); // the drawn position follows the alignment modes
            }

            return outerId;
        }

        /// <summary>
        /// The reference of the plan at the point the user gave: <paramref name="insertion"/> is in the current UCS, as the editor returns it,
        /// and the plan lies on the UCS, its X along the X of the UCS (in the WCS, the usual case, the matrix is the identity).
        /// </summary>
        internal static ObjectId InsertReference(Database database, Transaction transaction, ObjectId definitionId, Point3d insertion, Matrix3d ucs)
        {
            var modelSpace = (BlockTableRecord)transaction.GetObject(SymbolUtilityServices.GetBlockModelSpaceId(database), OpenMode.ForWrite);
            var reference = new BlockReference(Point3d.Origin, definitionId);
            reference.TransformBy(ucs);
            reference.Position = insertion.TransformBy(ucs);
            modelSpace.AppendEntity(reference);
            transaction.AddNewlyCreatedDBObject(reference, true);
            return reference.ObjectId;
        }

        private static void Append(BlockTableRecord owner, Transaction transaction, AccessCurve curve, ObjectId annotationLayerId)
        {
            if (curve?.Points == null || curve.Points.Count < 2) return;
            var polyline = new Polyline(curve.Points.Count);
            for (var i = 0; i < curve.Points.Count; i++)
                polyline.AddVertexAt(i, new Point2d(curve.Points[i].X, curve.Points[i].Y), 0.0, 0.0, 0.0);
            polyline.Closed = curve.IsClosed;
            if (curve.Role == AccessSketchRole.Arrow || curve.Role == AccessSketchRole.Dimension)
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

            owner.AppendEntity(polyline);
            transaction.AddNewlyCreatedDBObject(polyline, true);
        }

        private static string SuggestName(AccessSketch plan)
        {
            var name = plan.Title;
            if (string.IsNullOrWhiteSpace(name)) name = "PISO";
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

            throw new InvalidOperationException("No hay un nombre de bloque libre para el mezzanine.");
        }
    }

    /// <summary>I-78 (Lote 2): what an insertion did: placed or not, its block, how many provisional blocks, its failure, whether it came after the commit.</summary>
    internal sealed class MezzanineInsertOutcome
    {
        private MezzanineInsertOutcome(bool success, bool placed, string blockName, string errorMessage, int provisionalBlocks)
        {
            Success = success;
            Placed = placed;
            BlockName = blockName;
            ErrorMessage = errorMessage;
            ProvisionalBlocks = provisionalBlocks;
        }

        /// <summary>False only when something failed; a cancelled point is a SUCCESS that placed nothing.</summary>
        public bool Success { get; }

        public bool Placed { get; }

        public string BlockName { get; }

        public string ErrorMessage { get; }

        /// <summary>How many blocks of the plan the drawing lacked and were defined from their provisional geometry.</summary>
        public int ProvisionalBlocks { get; }

        internal static MezzanineInsertOutcome Inserted(string blockName, int provisionalBlocks) => new MezzanineInsertOutcome(true, true, blockName, null, provisionalBlocks);

        internal static MezzanineInsertOutcome Cancelled() => new MezzanineInsertOutcome(true, false, null, null, 0);

        internal static MezzanineInsertOutcome Failure(string message) => new MezzanineInsertOutcome(false, false, null, message, 0);

        /// <summary>The block WAS committed and what failed came after (the regen): placed, but not a success.</summary>
        internal static MezzanineInsertOutcome FailedAfterCommit(string blockName, string message) => new MezzanineInsertOutcome(false, true, blockName, message, 0);
    }

    /// <summary>
    /// I-78 (Lote 2): asks the insertion point FIRST (a cancelled point creates nothing) and then draws the plan there: the missing blocks of
    /// the plan, its definition and its reference in ONE transaction, so one «U» undoes it, and one regen; the model is the insertion of
    /// «Perfil estructural» and of «Torre de picking».
    /// </summary>
    internal static class MezzanineInsertService
    {
        internal static MezzanineInsertOutcome Insert(Document document, AccessSketch plan)
        {
            var point = document.Editor.GetPoint(new PromptPointOptions("\nPunto de insercion del mezzanine (esquina del frente a la izquierda): ") { AllowNone = false });
            if (point.Status != PromptStatus.OK) return MezzanineInsertOutcome.Cancelled();
            var ucs = document.Editor.CurrentUserCoordinateSystem;

            string blockName = null;
            var provisional = 0;
            var committed = false;
            try
            {
                using (document.LockDocument())
                {
                    // The blocks of the plan the drawing lacks come from the block library first, as the blocks of every system do (review
                    // of I-78 L02): a provisional one is defined only for what neither has, so a block of the library is never shadowed.
                    BlockLibraryImporter.EnsureBlocks(document.Database, plan.Definitions.Select(d => d.Name));

                    using (var transaction = document.Database.TransactionManager.StartTransaction())
                    {
                        var definitionId = MezzanineMaterializer.CreateBlockDefinition(document.Database, transaction, plan, out blockName, out provisional);
                        MezzanineMaterializer.InsertReference(document.Database, transaction, definitionId, point.Value, ucs);
                        transaction.Commit();
                        committed = true;
                    }

                    SystemBlockWriter.ApplyRegen(document, regen: true);
                }

                return MezzanineInsertOutcome.Inserted(blockName, provisional);
            }
            catch (System.Exception ex)
            {
                // Before the commit nothing reached the drawing; after it (the regen failed) the mezzanine IS in the drawing.
                return committed ? MezzanineInsertOutcome.FailedAfterCommit(blockName, ex.Message) : MezzanineInsertOutcome.Failure(ex.Message);
            }
        }
    }
}
