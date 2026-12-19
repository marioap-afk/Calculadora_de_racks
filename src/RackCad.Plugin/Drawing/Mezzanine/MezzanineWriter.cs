using System;
using System.Collections.Generic;
using System.Linq;
using Autodesk.AutoCAD.ApplicationServices;
using Autodesk.AutoCAD.DatabaseServices;
using Autodesk.AutoCAD.Geometry;
using RackCad.Application.Drawing;
using RackCad.Application.Persistence;
using RackCad.Application.Systems.Mezzanine;
using RackCad.Application.VentanaRackCad;
using RackCad.Plugin.Systems.Shared;

namespace RackCad.Plugin.Drawing.Mezzanine
{
    /// <summary>
    /// I-78 (Lote 5, ADR-0077): the drawing half of a write of the page «Mezzanine». It carries out the plan of <see cref="MezzanineDoorRules"/>: each view of the
    /// drawing redrawn in its own block (its references keep their place and its envelope its custom properties), the ones the mezzanine no longer has erased,
    /// and the new ones inserted at the point and to its right. The blocks of the pieces come in first, outside the transaction, as in every insertion; everything
    /// else in ONE transaction, so one «U» undoes it, and one regen. It computes no geometry: the pieces, the texts, the dimensions and the shapes come from
    /// <see cref="MezzanineViews"/>.
    /// </summary>
    internal static class MezzanineWriter
    {
        /// <summary>The blocks of pieces the library copied into the drawing in this write, for the answer of one that failed; the command starts it at 0.</summary>
        internal static int Imported { get; set; }

        /// <summary>
        /// Writes the plan. What throws comes BEFORE the commit and leaves the drawing as it was (the blocks of pieces the library copied aside); after it only the
        /// regen may fail. What it returns is to be said: that, and the blocks the library lacks.
        /// </summary>
        internal static string[] Write(Document document, string rackId, MezzanineWritePlan plan, IReadOnlyList<(ObjectId BlockId, RackEmbedDocument Embed)> blocks, Point3d point)
        {
            var catalog = LateralHeaderDrawService.LoadCatalog();
            var assembly = new MezzanineAssembly(plan.Rack, catalog);
            var views = plan.Views.Where(update => !update.Erases).Select(update => update.Key.Value).Concat(plan.Insert).Distinct()
                .ToDictionary(key => key, key => MezzanineViews.Build(assembly, key));
            var placed = MezzanineViews.Arrange(plan.Insert.Select(key => views[key]));
            var stale = new HashSet<ObjectId>();
            var outcomes = new List<LateralHeaderDrawOutcome>();
            var database = document.Database;

            using (document.LockDocument())
            {
                Imported = BlockLibraryImporter.EnsureForPlan(database, new HeaderRunPlan(
                    views.Values.SelectMany(view => view.Plan.Headers).ToList(), views.Values.SelectMany(view => view.Plan.LooseInstances).ToList()));

                // A piece equal to one of another view is a copy of it: the dynamic blocks are evaluated once, not thousands of times.
                using (RackUpdateAllScope.ReusePieces())
                using (var transaction = database.TransactionManager.StartTransaction())
                {
                    var blockTable = (BlockTable)transaction.GetObject(database.BlockTableId, OpenMode.ForRead);
                    foreach (var update in plan.Views)
                    {
                        var (blockId, embed) = blocks[update.Index];
                        if (update.Erases)
                        {
                            stale.UnionWith(Erase(transaction, blockId));
                            continue;
                        }

                        var key = update.Key.Value;
                        outcomes.Add(new LateralHeaderDrawer().RedefineSystemBlock(database, transaction, blockId, views[key].Plan, out var old));
                        stale.UnionWith(old);
                        AppendShapes(database, transaction, blockId, views[key]);
                        RackBlockData.Write(transaction, blockId, MezzanineDesign.PayloadOf(plan.DesignJson, rackId, plan.Name, key, embed));
                        if (!string.Equals(embed.Name?.Trim(), plan.Name, StringComparison.Ordinal)) Rename(transaction, blockTable, blockId, MezzanineBlockNames.Suggest(plan.Name, views[key]));
                    }

                    var names = MezzanineBlockNames.Reserve(placed.Select(one => MezzanineBlockNames.Suggest(plan.Name, one.View)).ToArray(), blockTable.Has);
                    var joined = blocks.Count > 0 ? blocks[0].Embed : null; // a new view of a mezzanine takes its custom properties
                    for (var i = 0; i < placed.Count; i++)
                    {
                        var view = placed[i].View;
                        var block = new LateralHeaderDrawer().CreateSystemBlock(database, transaction, view.Plan, names[i]);
                        outcomes.Add(block.Outcome);
                        AppendShapes(database, transaction, block.DefinitionId, view);
                        RackBlockData.Write(transaction, block.DefinitionId, MezzanineDesign.PayloadOf(plan.DesignJson, rackId, plan.Name, view.Key, joined));
                        Place(database, transaction, block.DefinitionId, point + new Vector3d(placed[i].OffsetX, placed[i].OffsetY, 0.0));
                    }

                    transaction.Commit();
                }

                SystemBlockWriter.PurgeAfterCommit(database, stale);
                var missing = outcomes.SelectMany(outcome => LateralHeaderDrawService.DescribeMissing(catalog, outcome) ?? Array.Empty<string>())
                    .Distinct(StringComparer.OrdinalIgnoreCase).ToList();
                var lacks = missing.Count == 0 ? null : "Faltan bloques en la biblioteca y sus piezas no se dibujaron: " + string.Join(", ", missing) + ".";
                try
                {
                    SystemBlockWriter.ApplyRegen(document, regen: true);
                    return new[] { lacks };
                }
                catch (System.Exception ex)
                {
                    return new[] { lacks, "AutoCAD no regeneró el dibujo (" + ex.Message + "): usa REGEN para verlo." };
                }
            }
        }

        // The mezzanine has another name: its blocks take it, as those of any other rack (RackBlockRenamer). One whose name is taken keeps the one it has.
        private static void Rename(Transaction transaction, BlockTable blockTable, ObjectId blockId, string name)
        {
            if (blockTable.Has(name)) return;
            ((BlockTableRecord)transaction.GetObject(blockId, OpenMode.ForWrite)).Name = name;
        }

        // A view the mezzanine no longer has: every reference of its block and the block itself are erased, so the drawing keeps no view with the old design. It
        // returns what that view nested, to be purged after the commit.
        private static IReadOnlyCollection<ObjectId> Erase(Transaction transaction, ObjectId blockId)
        {
            var definition = (BlockTableRecord)transaction.GetObject(blockId, OpenMode.ForWrite);
            var nested = new HashSet<ObjectId>();
            foreach (ObjectId childId in definition)
            {
                var child = transaction.GetObject(childId, OpenMode.ForRead);
                if (child is BlockReference piece && !piece.BlockTableRecord.IsNull) nested.Add(piece.BlockTableRecord);
                else if (child is Dimension dimension && !dimension.DimBlockId.IsNull) nested.Add(dimension.DimBlockId);
            }

            foreach (ObjectId referenceId in definition.GetBlockReferenceIds(directOnly: true, forceValidity: true))
                ((BlockReference)transaction.GetObject(referenceId, OpenMode.ForWrite)).Erase();
            definition.Erase();
            return nested;
        }

        // The pieces with no block in the library, each kind on its own layer, which decides how they look.
        private static void AppendShapes(Database database, Transaction transaction, ObjectId definitionId, MezzanineView view)
        {
            if (view.Shapes.Count == 0) return;
            var definition = (BlockTableRecord)transaction.GetObject(definitionId, OpenMode.ForWrite);
            var layers = view.Shapes.Select(shape => shape.Kind).Distinct().ToDictionary(kind => kind, kind =>
            {
                var (name, color) = LayerOf(kind);
                return LayerHelper.EnsureLayer(database, transaction, name, color);
            });
            foreach (var shape in view.Shapes)
            {
                Entity entity;
                if (shape.IsArea)
                {
                    var outline = new Polyline(4);
                    outline.AddVertexAt(0, new Point2d(shape.X1, shape.Y1), 0, 0, 0);
                    outline.AddVertexAt(1, new Point2d(shape.X2, shape.Y1), 0, 0, 0);
                    outline.AddVertexAt(2, new Point2d(shape.X2, shape.Y2), 0, 0, 0);
                    outline.AddVertexAt(3, new Point2d(shape.X1, shape.Y2), 0, 0, 0);
                    outline.Closed = true;
                    entity = outline;
                }
                else entity = new Line(new Point3d(shape.X1, shape.Y1, 0.0), new Point3d(shape.X2, shape.Y2, 0.0));

                entity.LayerId = layers[shape.Kind];
                entity.ColorIndex = 256;
                entity.Linetype = "ByLayer";
                entity.LineWeight = LineWeight.ByLayer;
                definition.AppendEntity(entity);
                transaction.AddNewlyCreatedDBObject(entity, true);
            }
        }

        private static (string Name, short Color) LayerOf(MezzanineShapeKind kind) => kind switch
        {
            MezzanineShapeKind.Floor => ("RACKCAD_MEZZANINE_PISO", 4),
            MezzanineShapeKind.NextFloor => ("RACKCAD_MEZZANINE_OTRA_ESTRUCTURA", 8),
            MezzanineShapeKind.Joist => ("RACKCAD_MEZZANINE_CARGADORES", 9),
            MezzanineShapeKind.AisleBeam => ("RACKCAD_MEZZANINE_VIGAS", 30),
            MezzanineShapeKind.Access => ("RACKCAD_MEZZANINE_ACCESOS", 6),
            MezzanineShapeKind.AisleEnd => ("RACKCAD_MEZZANINE_FINAL_DE_PASILLO", 140),
            MezzanineShapeKind.Shelf => ("RACKCAD_MEZZANINE_ENTREPANOS", 33),
            MezzanineShapeKind.Net => ("RACKCAD_MEZZANINE_RED", 3),
            _ => ("RACKCAD_MEZZANINE_BARANDAL", 40),
        };

        private static void Place(Database database, Transaction transaction, ObjectId definitionId, Point3d insertion)
        {
            var modelSpace = (BlockTableRecord)transaction.GetObject(SymbolUtilityServices.GetBlockModelSpaceId(database), OpenMode.ForWrite);
            var reference = new BlockReference(insertion, definitionId);
            modelSpace.AppendEntity(reference);
            transaction.AddNewlyCreatedDBObject(reference, true);
        }
    }
}
