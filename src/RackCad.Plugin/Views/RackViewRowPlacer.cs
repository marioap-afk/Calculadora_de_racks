using System.Collections.Generic;
using Autodesk.AutoCAD.ApplicationServices;
using Autodesk.AutoCAD.DatabaseServices;
using Autodesk.AutoCAD.EditorInput;
using Autodesk.AutoCAD.Geometry;
using RackCad.Application.Diagnostics;
using RackCad.Application.Views.Placement;
using RackCad.Plugin.Drawing;

namespace RackCad.Plugin.Views
{
    /// <summary>
    /// I-90 (V11): the automatic placement of the views of ONE insertion of the RackCad window. The command that takes the request of the
    /// door makes one (<see cref="For"/>) with the mode the panel chose and hands it, as an argument, down to the placement of every view of
    /// its batch; nothing global keeps it, and a null placer is the jig of before. The rule is <see cref="RackViewRowLayout"/>; this class
    /// only measures and appends:
    /// <list type="bullet">
    /// <item>The first view goes with the jig, as always (OK, Esc and Enter mean what they meant). Then the row learns its point and the
    /// boxes of the RackCad views of model space, each measured from its block.</item>
    /// <item>Every next view is measured from its block definition (the geometry AutoCAD bounds, as it will draw it) and appended at the
    /// point of the row, in its own transaction, as the jig appends it: the same definition, scale 1, no rotation, in model space.</item>
    /// <item>A view AutoCAD cannot bound with certainty is never guessed: its point is asked with the jig, and so are the rest.</item>
    /// </list>
    /// The definition, its payload (identity, metadata) and the requirements are made by the same materializer before, so association,
    /// persistence and BOM are those of the jig.
    /// </summary>
    internal sealed class RackViewRowPlacer
    {
        private readonly RackViewRowLayout _row = new RackViewRowLayout();
        private bool _toldStopped;

        private RackViewRowPlacer()
        {
        }

        /// <summary>The placer of an automatic insertion; null for the manual one (the jig of before).</summary>
        internal static RackViewRowPlacer For(RackViewPlacementMode mode) => mode == RackViewPlacementMode.Automatic ? new RackViewRowPlacer() : null;

        /// <summary>The rule behind this placer (for its messages and the tests of the Plugin source).</summary>
        internal RackViewRowLayout Row => _row;

        /// <summary>
        /// Places one reference of <paramref name="definitionId"/>: with the jig when it is the first view (or the row stopped), else at the
        /// point of the row. The answer is the one of the jig (OK with the reference, Cancel, None).
        /// </summary>
        internal BlockPlacement.JigPlacementResult Place(Document document, ObjectId definitionId, string prompt)
        {
            if (!_row.HasStart)
            {
                var first = BlockPlacement.PlaceDefinitionWithStatus(document, definitionId, prompt);
                if (first.Status == PromptStatus.OK) Start(document, first.ReferenceId);
                return first;
            }

            var local = Measure(document, definitionId);
            var step = _row.Next(local);
            if (!step.CanPlace) return ByHand(document, definitionId, prompt, step.Reason);

            var id = BlockPlacement.AppendReference(document, definitionId, new Point3d(step.X, step.Y, step.Z));
            _row.Placed(step.X, step.Y, local);
            return new BlockPlacement.JigPlacementResult(PromptStatus.OK, id);
        }

        // The row cannot place this view: its point is asked with the jig, and the row stops (it does not know where that view ends).
        private BlockPlacement.JigPlacementResult ByHand(Document document, ObjectId definitionId, string prompt, string reason)
        {
            if (!_toldStopped)
            {
                document.Editor.WriteMessage("\nRackCad: colocacion automatica detenida (" + reason + "); indica el punto de esta vista y de las siguientes.");
                _toldStopped = true;
            }

            var manual = BlockPlacement.PlaceDefinitionWithStatus(document, definitionId, prompt);
            if (manual.Status == PromptStatus.OK) _row.Placed(0.0, 0.0, null);
            return manual;
        }

        private void Start(Document document, ObjectId referenceId)
        {
            Point3d at;
            ObjectId definitionId;
            using (document.LockDocument())
            using (var transaction = document.Database.TransactionManager.StartTransaction())
            {
                var reference = (BlockReference)transaction.GetObject(referenceId, OpenMode.ForRead);
                at = reference.Position;
                definitionId = reference.BlockTableRecord;
                transaction.Commit();
            }

            _row.Start(at.X, at.Y, at.Z, Measure(document, definitionId), Obstacles(document, referenceId));
        }

        /// <summary>
        /// The box of a block definition relative to the insertion point of a reference of it (scale 1, no rotation): the union of the bounds
        /// of every entity a reference shows, moved by the base point of the block. Null when AutoCAD cannot bound one of them (it is never
        /// guessed) or the block shows nothing measurable.
        /// </summary>
        internal static RackViewBox? Measure(Document document, ObjectId definitionId)
        {
            try
            {
                using (document.LockDocument())
                using (var transaction = document.Database.TransactionManager.StartTransaction())
                {
                    var box = MeasureIn(transaction, definitionId, new Dictionary<ObjectId, RackViewBox?>());
                    transaction.Commit();
                    return box;
                }
            }
            catch (System.Exception ex)
            {
                RackLog.Exception("RackViewRowPlacer.Measure", ex);
                return null;
            }
        }

        private static RackViewBox? MeasureIn(Transaction transaction, ObjectId definitionId, IDictionary<ObjectId, RackViewBox?> measured)
        {
            if (measured.TryGetValue(definitionId, out var known)) return known;
            var record = (BlockTableRecord)transaction.GetObject(definitionId, OpenMode.ForRead);
            RackViewBox? box = null;
            var shown = 0;
            foreach (ObjectId id in record)
            {
                if (!(transaction.GetObject(id, OpenMode.ForRead) is Entity entity) || !entity.Visible) continue;
                if (entity is AttributeDefinition attribute && !attribute.Constant) continue; // a reference does not show it
                shown++;
                var bounds = entity.Bounds;
                if (!bounds.HasValue) return Remember(measured, definitionId, null);
                var one = new RackViewBox(bounds.Value.MinPoint.X, bounds.Value.MinPoint.Y, bounds.Value.MaxPoint.X, bounds.Value.MaxPoint.Y);
                if (!one.IsValid) return Remember(measured, definitionId, null);
                box = box.HasValue ? box.Value.Union(one) : one;
            }

            if (shown == 0 || !box.HasValue) return Remember(measured, definitionId, null);
            return Remember(measured, definitionId, box.Value.Offset(-record.Origin.X, -record.Origin.Y));
        }

        private static RackViewBox? Remember(IDictionary<ObjectId, RackViewBox?> measured, ObjectId id, RackViewBox? box)
        {
            measured[id] = box;
            return box;
        }

        /// <summary>
        /// The boxes of the references of model space of every RackCad view of the drawing (blocks that carry a RackCad envelope), in the
        /// world, each one measured from its block and taken through the transform of its reference (its corners, so a rotated or scaled one
        /// is held whole). The one just placed is the start of the row and is left out. One that cannot be measured is left out: its block
        /// bounds nothing AutoCAD can tell. Null when the drawing could not be read: the row then stops instead of covering a view.
        /// </summary>
        private static IReadOnlyList<RackViewBox> Obstacles(Document document, ObjectId placedId)
        {
            var boxes = new List<RackViewBox>();
            try
            {
                using (document.LockDocument())
                using (var transaction = document.Database.TransactionManager.StartTransaction())
                {
                    var modelSpace = SymbolUtilityServices.GetBlockModelSpaceId(document.Database);
                    var measured = new Dictionary<ObjectId, RackViewBox?>();
                    foreach (var envelope in RackBlockFinder.ScanEnvelopes(transaction, document.Database, includeReferenceCount: false))
                    {
                        if (envelope.Embed == null) continue;
                        var local = MeasureIn(transaction, envelope.DefinitionId, measured);
                        if (!local.HasValue) continue;
                        var record = (BlockTableRecord)transaction.GetObject(envelope.DefinitionId, OpenMode.ForRead);
                        foreach (ObjectId referenceId in record.GetBlockReferenceIds(directOnly: true, forceValidity: false))
                        {
                            if (referenceId == placedId) continue;
                            if (!(transaction.GetObject(referenceId, OpenMode.ForRead) is BlockReference reference) || reference.OwnerId != modelSpace) continue;
                            boxes.Add(InWorld(local.Value, record.Origin, reference.BlockTransform));
                        }
                    }

                    transaction.Commit();
                }
            }
            catch (System.Exception ex)
            {
                RackLog.Exception("RackViewRowPlacer.Obstacles", ex);
                return null;
            }

            return boxes;
        }

        // A box relative to the insertion point, taken to the world through the transform of the reference (which maps the base point of
        // the block to its position).
        private static RackViewBox InWorld(RackViewBox local, Point3d origin, Matrix3d transform)
        {
            RackViewBox? world = null;
            foreach (var corner in new[]
                     {
                         new Point3d(local.MinX + origin.X, local.MinY + origin.Y, origin.Z), new Point3d(local.MaxX + origin.X, local.MinY + origin.Y, origin.Z),
                         new Point3d(local.MinX + origin.X, local.MaxY + origin.Y, origin.Z), new Point3d(local.MaxX + origin.X, local.MaxY + origin.Y, origin.Z),
                     })
            {
                var p = corner.TransformBy(transform);
                var one = new RackViewBox(p.X, p.Y, p.X, p.Y);
                world = world.HasValue ? world.Value.Union(one) : one;
            }

            return world.Value;
        }
    }
}
