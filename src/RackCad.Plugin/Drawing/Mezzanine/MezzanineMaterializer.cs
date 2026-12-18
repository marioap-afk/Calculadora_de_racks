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
using RackCad.Application.VentanaRackCad;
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
        /// <remarks>
        /// I-78 Lote 3 (ADR-0074): <paramref name="payload"/> is the design of the floor (<c>MezzanineFloorCodec</c>); the definition keeps it
        /// under <c>RACKCAD_MEZZANINE</c>, so the page opens it again and updates it in place. Null keeps nothing.
        /// </remarks>
        internal static ObjectId CreateBlockDefinition(Database database, Transaction transaction, AccessSketch plan, string payload, out string blockName,
            out int provisionalBlocks)
        {
            if (plan == null) throw new ArgumentNullException(nameof(plan));

            var blockTable = (BlockTable)transaction.GetObject(database.BlockTableId, OpenMode.ForWrite);
            var annotationLayerId = LayerHelper.EnsureLayer(database, transaction, StructuralSectionMaterializer.AnnotationLayer, 2); // yellow
            var nested = NestedBlocks(blockTable, transaction, plan, annotationLayerId, out provisionalBlocks);

            blockName = UniqueBlockName(blockTable, SuggestName(plan));
            var outer = new BlockTableRecord { Name = blockName, Origin = Point3d.Origin };
            var outerId = blockTable.Add(outer);
            transaction.AddNewlyCreatedDBObject(outer, true);

            Fill(database, transaction, outer, plan, annotationLayerId, nested);
            if (!string.IsNullOrEmpty(payload)) RackBlockData.WriteUnder(transaction, outerId, payload, MezzanineDoorRules.PayloadKey);
            return outerId;
        }

        /// <summary>
        /// I-78 Lote 3: the design a definition keeps; null when it keeps none (it is not a mezzanine of RackCad and is never touched).
        /// </summary>
        internal static string PayloadOf(Transaction transaction, ObjectId definitionId) =>
            RackBlockData.ReadUnder(transaction, definitionId, MezzanineDoorRules.PayloadKey);

        /// <summary>
        /// I-78 Lote 3: redraws, in place, a definition that keeps a mezzanine: its own entities (lines, nested references and texts) go and
        /// the plan is drawn again in it, with the new design; the blocks it nests (posts, gates, columns, the user's or the provisional ones)
        /// are never opened. Every reference of it is told its graphics changed, and its position is set again so «U» and «REDO» refresh
        /// (the measure of I-64 F4). Returns how many references it has. The caller checks <see cref="PayloadOf"/> first.
        /// </summary>
        internal static int Redefine(Database database, Transaction transaction, ObjectId definitionId, AccessSketch plan, string payload,
            out int provisionalBlocks)
        {
            if (plan == null) throw new ArgumentNullException(nameof(plan));
            if (PayloadOf(transaction, definitionId) == null) throw new InvalidOperationException("El bloque no guarda un mezzanine de RackCad.");

            var blockTable = (BlockTable)transaction.GetObject(database.BlockTableId, OpenMode.ForWrite);
            var annotationLayerId = LayerHelper.EnsureLayer(database, transaction, StructuralSectionMaterializer.AnnotationLayer, 2); // yellow
            var nested = NestedBlocks(blockTable, transaction, plan, annotationLayerId, out provisionalBlocks);

            var outer = (BlockTableRecord)transaction.GetObject(definitionId, OpenMode.ForWrite);
            foreach (ObjectId id in outer)
            {
                // Its own entities only; a layer the user locked does not stop the redraw of the block (the insertion draws there too).
                var entity = (Entity)transaction.GetObject(id, OpenMode.ForWrite, false, true);
                entity.Erase();
            }

            Fill(database, transaction, outer, plan, annotationLayerId, nested);
            RackBlockData.WriteUnder(transaction, definitionId, payload, MezzanineDoorRules.PayloadKey);

            var references = 0;
            foreach (ObjectId id in outer.GetBlockReferenceIds(true, false))
            {
                if (id.IsErased) continue;
                // A copy on a layer the user locked is refreshed too (only its graphics: nothing of it changes).
                var reference = (BlockReference)transaction.GetObject(id, OpenMode.ForWrite, false, true);
                reference.Position = reference.Position; // leaves an Undo record of the reference, so «U» refreshes it
                reference.RecordGraphicsModified(true);
                references++;
            }

            return references;
        }

        // The blocks of the plan: the drawing's own, or the provisional one where it has none (only those are created, never redefined).
        private static Dictionary<string, ObjectId> NestedBlocks(BlockTable blockTable, Transaction transaction, AccessSketch plan, ObjectId annotationLayerId,
            out int provisionalBlocks)
        {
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

            return nested;
        }

        // The plan inside the outer definition: its lines, its nested blocks and its texts.
        private static void Fill(Database database, Transaction transaction, BlockTableRecord outer, AccessSketch plan, ObjectId annotationLayerId,
            IReadOnlyDictionary<string, ObjectId> nested)
        {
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
        internal static MezzanineInsertOutcome Insert(Document document, AccessSketch plan, string payload)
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
                        var definitionId = MezzanineMaterializer.CreateBlockDefinition(document.Database, transaction, plan, payload, out blockName, out provisional);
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

    /// <summary>I-78 Lote 3: what «Traer del dibujo…» found: nothing picked, a block that keeps no mezzanine, or the design of one.</summary>
    internal sealed class MezzanineOpenOutcome
    {
        private MezzanineOpenOutcome(bool picked, string blockName, string payload, string errorMessage)
        {
            Picked = picked;
            BlockName = blockName;
            Payload = payload;
            ErrorMessage = errorMessage;
        }

        public bool Picked { get; }

        public string BlockName { get; }

        /// <summary>The design the definition keeps; null when it keeps none.</summary>
        public string Payload { get; }

        public string ErrorMessage { get; }

        internal static MezzanineOpenOutcome Cancelled() => new MezzanineOpenOutcome(false, null, null, null);

        internal static MezzanineOpenOutcome Found(string blockName, string payload) => new MezzanineOpenOutcome(true, blockName, payload, null);

        internal static MezzanineOpenOutcome Failure(string message) => new MezzanineOpenOutcome(true, null, null, message);
    }

    /// <summary>
    /// I-78 Lote 3: «Traer del dibujo…»: asks to pick a block reference and reads, without writing anything, the design its definition keeps
    /// (ADR-0074). Nothing in the drawing changes.
    /// </summary>
    internal static class MezzanineOpenService
    {
        internal static MezzanineOpenOutcome Open(Document document)
        {
            var options = new PromptEntityOptions("\nElige el mezzanine de RackCad: ");
            options.SetRejectMessage("\nElige un bloque de mezzanine.");
            options.AddAllowedClass(typeof(BlockReference), true);
            var pick = document.Editor.GetEntity(options);
            if (pick.Status != PromptStatus.OK) return MezzanineOpenOutcome.Cancelled();

            try
            {
                using (var transaction = document.Database.TransactionManager.StartOpenCloseTransaction())
                {
                    var reference = (BlockReference)transaction.GetObject(pick.ObjectId, OpenMode.ForRead);
                    var definition = (BlockTableRecord)transaction.GetObject(reference.BlockTableRecord, OpenMode.ForRead);
                    var payload = MezzanineMaterializer.PayloadOf(transaction, definition.ObjectId);
                    transaction.Commit();
                    return MezzanineOpenOutcome.Found(definition.Name, payload);
                }
            }
            catch (System.Exception ex)
            {
                return MezzanineOpenOutcome.Failure(ex.Message);
            }
        }
    }

    /// <summary>I-78 Lote 3: what «Actualizar en el dibujo» did: refused before anything, redrawn (with its references), or failed.</summary>
    internal sealed class MezzanineUpdateOutcome
    {
        private MezzanineUpdateOutcome(bool success, bool updated, string errorMessage, int references, int provisionalBlocks)
        {
            Success = success;
            Updated = updated;
            ErrorMessage = errorMessage;
            References = references;
            ProvisionalBlocks = provisionalBlocks;
        }

        public bool Success { get; }

        /// <summary>The definition WAS redrawn and committed.</summary>
        public bool Updated { get; }

        public string ErrorMessage { get; }

        public int References { get; }

        public int ProvisionalBlocks { get; }

        internal static MezzanineUpdateOutcome Done(int references, int provisionalBlocks) => new MezzanineUpdateOutcome(true, true, null, references, provisionalBlocks);

        /// <summary>Refused or failed BEFORE the commit: the drawing did not change.</summary>
        internal static MezzanineUpdateOutcome Failure(string message) => new MezzanineUpdateOutcome(false, false, message, 0, 0);

        /// <summary>Committed, and what failed came after (the regen).</summary>
        internal static MezzanineUpdateOutcome FailedAfterCommit(string message, int references) => new MezzanineUpdateOutcome(false, true, message, references, 0);
    }

    /// <summary>
    /// I-78 Lote 3: «Actualizar en el dibujo»: redraws, in place, the block the page is tied to, only when the drawing still has it and it
    /// keeps a mezzanine (checked BEFORE anything is imported or opened for writing); the missing blocks of the plan from the library first;
    /// the redraw in ONE transaction, so one «U» undoes it, and one regen.
    /// </summary>
    internal static class MezzanineUpdateService
    {
        internal static MezzanineUpdateOutcome Update(Document document, AccessSketch plan, string payload, string blockName, Guid design)
        {
            var committed = false;
            var references = 0;
            try
            {
                using (document.LockDocument())
                {
                    using (var check = document.Database.TransactionManager.StartOpenCloseTransaction())
                    {
                        var blockTable = (BlockTable)check.GetObject(document.Database.BlockTableId, OpenMode.ForRead);
                        if (string.IsNullOrWhiteSpace(blockName) || !blockTable.Has(blockName) || blockTable[blockName].IsErased)
                            return MezzanineUpdateOutcome.Failure(MezzanineDoorRules.TargetGoneText(blockName));
                        var kept = MezzanineMaterializer.PayloadOf(check, blockTable[blockName]);
                        if (kept == null) return MezzanineUpdateOutcome.Failure(MezzanineDoorRules.TargetNotMezzanineText(blockName));
                        if (MezzanineFloorCodec.Read(kept, out var keptDesign, out _) == null)
                            return MezzanineUpdateOutcome.Failure(MezzanineDoorRules.TargetUnreadableText(blockName));
                        // Only the block of the design the page brought or inserted: another floor that took its name is never touched.
                        if (design == Guid.Empty || keptDesign != design)
                            return MezzanineUpdateOutcome.Failure(MezzanineDoorRules.TargetIsAnotherText(blockName));
                        check.Commit();
                    }

                    BlockLibraryImporter.EnsureBlocks(document.Database, plan.Definitions.Select(d => d.Name));

                    int provisional;
                    using (var transaction = document.Database.TransactionManager.StartTransaction())
                    {
                        var blockTable = (BlockTable)transaction.GetObject(document.Database.BlockTableId, OpenMode.ForRead);
                        references = MezzanineMaterializer.Redefine(document.Database, transaction, blockTable[blockName], plan, payload, out provisional);
                        transaction.Commit();
                        committed = true;
                    }

                    SystemBlockWriter.ApplyRegen(document, regen: true);
                    return MezzanineUpdateOutcome.Done(references, provisional);
                }
            }
            catch (System.Exception ex)
            {
                return committed ? MezzanineUpdateOutcome.FailedAfterCommit(ex.Message, references) : MezzanineUpdateOutcome.Failure(ex.Message);
            }
        }
    }
}
