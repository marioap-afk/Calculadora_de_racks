using System;
using System.Collections.Generic;
using System.Linq;
using Autodesk.AutoCAD.ApplicationServices;
using Autodesk.AutoCAD.Colors;
using Autodesk.AutoCAD.DatabaseServices;
using Autodesk.AutoCAD.Geometry;
using RackCad.Application.Persistence;
using RackCad.Application.StructuralSections;
using RackCad.Application.Systems.SteelBeams;
using RackCad.Application.VentanaRackCad;
using RackCad.Plugin.Systems.Shared;

namespace RackCad.Plugin.Drawing.SteelBeams
{
    /// <summary>
    /// I-88 (ADR-0085 §5 and §7): the drawing half of a write of the page «Viga». It carries out the plan of <see cref="SteelBeamDoorRules"/>: every view of every beam of the plan
    /// redrawn in its own block (its references keep their place, and its envelope its custom properties), the new views inserted, and the register of the templates, all in ONE
    /// transaction, so one «U» undoes it, and one regen. It computes no geometry: the lines come from <see cref="SteelBeamViews"/>, and no block of the library is needed.
    /// </summary>
    internal static class SteelBeamWriter
    {
        private const string HiddenLayer = "RACKCAD_VIGA_OCULTAS";
        private const string HiddenLinetype = "RACKCAD_OCULTA";

        /// <summary>
        /// Writes the plan; <paramref name="blocks"/> are the definitions of the views of <see cref="SteelBeamDrawing.Views"/>, in the same order. What throws comes BEFORE the commit
        /// and leaves the drawing as it was; after it only the regen may fail, and what it returns says so (null when there is nothing to say).
        /// </summary>
        internal static string Write(Document document, string rackId, SteelBeamWritePlan plan, IReadOnlyList<(ObjectId BlockId, RackEmbedDocument Embed)> blocks, Point3d point, double angle,
            StructuralSectionCatalog catalog, bool regen = true)
        {
            var database = document.Database;
            using (document.LockDocument())
            {
                using (var transaction = database.TransactionManager.StartTransaction())
                {
                    var layers = new Dictionary<(SteelBeamShapeKind Kind, bool IsHidden), ObjectId>();
                    var blockTable = (BlockTable)transaction.GetObject(database.BlockTableId, OpenMode.ForRead);
                    foreach (var rack in plan.Racks)
                    {
                        var parts = rack.Redraws ? SteelBeamParts.Of(rack.Beam, catalog) : null;
                        foreach (var (index, kind) in rack.Views)
                        {
                            var (blockId, embed) = blocks[index];
                            var definition = (BlockTableRecord)transaction.GetObject(blockId, OpenMode.ForWrite);
                            if (rack.Redraws)
                            {
                                foreach (var entityId in definition.Cast<ObjectId>().ToArray()) transaction.GetObject(entityId, OpenMode.ForWrite).Erase();
                                Append(database, transaction, definition, SteelBeamViews.Build(parts, kind), layers);
                                Repaint(transaction, definition);
                            }

                            RackBlockData.Write(transaction, blockId, SteelBeamDesign.PayloadOf(rack.DesignJson, embed.Id, rack.Beam.Name, kind, embed));
                            if (!string.Equals(embed.Name?.Trim(), rack.Beam.Name, StringComparison.Ordinal)) definition.Name = SteelBeamBlockNames.Free(rack.Beam.Name, kind, name => blockTable.Has(name));
                        }
                    }

                    if (plan.Insert.Count > 0)
                    {
                        var parts = SteelBeamParts.Of(plan.Beam, catalog);
                        var joined = plan.Racks.Where(rack => string.Equals(rack.RackId, rackId, StringComparison.OrdinalIgnoreCase)).SelectMany(rack => rack.Views).Select(view => blocks[view.Index].Embed).FirstOrDefault();
                        blockTable.UpgradeOpen();
                        foreach (var placed in SteelBeamViews.Arrange(plan.Insert.Select(kind => SteelBeamViews.Build(parts, kind))))
                        {
                            var definition = new BlockTableRecord { Name = SteelBeamBlockNames.Free(plan.Beam.Name, placed.View.Kind, name => blockTable.Has(name)), Origin = Point3d.Origin };
                            var definitionId = blockTable.Add(definition);
                            transaction.AddNewlyCreatedDBObject(definition, true);
                            Append(database, transaction, definition, placed.View, layers);
                            RackBlockData.Write(transaction, definitionId, SteelBeamDesign.PayloadOf(plan.DesignJson, rackId, plan.Beam.Name, placed.View.Kind, joined));
                            Place(database, transaction, definitionId, point + new Vector3d(placed.OffsetX, placed.OffsetY, 0.0).RotateBy(angle, Vector3d.ZAxis), angle);
                        }
                    }

                    if (plan.RegisterJson != null) DrawingTemplatesData.Write(document, plan.RegisterJson); // its transaction nests in this one
                    transaction.Commit();
                }

                if (!regen) return null; // it is part of a larger write, which does it once
                try
                {
                    SystemBlockWriter.ApplyRegen(document, regen: true);
                    return null;
                }
                catch (System.Exception ex)
                {
                    return "AutoCAD no regeneró el dibujo (" + ex.Message + "): usa REGEN para verlo.";
                }
            }
        }

        // As LateralHeaderDrawer does with every redefined block: its references recompute their graphics and extents, and the no-op assignment makes U and REDO repaint them.
        private static void Repaint(Transaction transaction, BlockTableRecord definition)
        {
            foreach (ObjectId referenceId in definition.GetBlockReferenceIds(directOnly: true, forceValidity: true))
            {
                var reference = (BlockReference)transaction.GetObject(referenceId, OpenMode.ForWrite);
                reference.Position = reference.Position;
                reference.RecordGraphicsModified(true);
            }
        }

        private static void Append(Database database, Transaction transaction, BlockTableRecord definition, SteelBeamView view, IDictionary<(SteelBeamShapeKind, bool), ObjectId> layers)
        {
            foreach (var shape in view.Shapes)
            {
                Entity entity;
                if (shape.IsCircle) entity = new Circle(new Point3d(shape.Points[0].X, shape.Points[0].Y, 0.0), Vector3d.ZAxis, shape.Radius);
                else if (shape.Points.Count == 2) entity = new Line(new Point3d(shape.Points[0].X, shape.Points[0].Y, 0.0), new Point3d(shape.Points[1].X, shape.Points[1].Y, 0.0));
                else
                {
                    var outline = new Polyline(shape.Points.Count);
                    for (var at = 0; at < shape.Points.Count; at++) outline.AddVertexAt(at, new Point2d(shape.Points[at].X, shape.Points[at].Y), 0, 0, 0);
                    outline.Closed = shape.IsClosed;
                    entity = outline;
                }

                if (!layers.TryGetValue((shape.Kind, shape.IsHidden), out var layer)) layers[(shape.Kind, shape.IsHidden)] = layer = LayerOf(database, transaction, shape.Kind, shape.IsHidden);
                entity.LayerId = layer;
                entity.ColorIndex = 256;
                entity.Linetype = "ByLayer";
                entity.LineWeight = LineWeight.ByLayer;
                definition.AppendEntity(entity);
                transaction.AddNewlyCreatedDBObject(entity, true);
            }
        }

        // Each kind of piece on its own layer, which decides how it looks; what is not seen, on one of its own, dashed.
        private static ObjectId LayerOf(Database database, Transaction transaction, SteelBeamShapeKind kind, bool isHidden)
        {
            if (isHidden) return HiddenLayerOf(database, transaction);
            var (name, color) = kind switch
            {
                SteelBeamShapeKind.Plate => ("RACKCAD_VIGA_PLACAS", (short)30),
                SteelBeamShapeKind.Hole => ("RACKCAD_VIGA_BARRENOS", (short)1),
                SteelBeamShapeKind.Stiffener => ("RACKCAD_VIGA_ATIESADORES", (short)3),
                SteelBeamShapeKind.Gusset => ("RACKCAD_VIGA_CARTABONES", (short)6),
                _ => ("RACKCAD_VIGA_PERFIL", (short)4),
            };
            return LayerHelper.EnsureLayer(database, transaction, name, color);
        }

        // The linetype is made here and not loaded: acad.lin may not be at hand. One the drawing already has, as its user left it, stays.
        private static ObjectId HiddenLayerOf(Database database, Transaction transaction)
        {
            var layers = (LayerTable)transaction.GetObject(database.LayerTableId, OpenMode.ForRead);
            if (layers.Has(HiddenLayer)) return layers[HiddenLayer];

            var linetypes = (LinetypeTable)transaction.GetObject(database.LinetypeTableId, OpenMode.ForRead);
            ObjectId linetype;
            if (linetypes.Has(HiddenLinetype)) linetype = linetypes[HiddenLinetype];
            else
            {
                linetypes.UpgradeOpen();
                var record = new LinetypeTableRecord { Name = HiddenLinetype, AsciiDescription = "Lo que no se ve __ __ __ __", PatternLength = 1.125, NumDashes = 2 };
                record.SetDashLengthAt(0, 0.75);
                record.SetDashLengthAt(1, -0.375);
                linetype = linetypes.Add(record);
                transaction.AddNewlyCreatedDBObject(record, true);
            }

            layers.UpgradeOpen();
            var layer = new LayerTableRecord { Name = HiddenLayer, Color = Color.FromColorIndex(ColorMethod.ByAci, 8), LinetypeObjectId = linetype };
            var id = layers.Add(layer);
            transaction.AddNewlyCreatedDBObject(layer, true);
            return id;
        }

        private static void Place(Database database, Transaction transaction, ObjectId definitionId, Point3d insertion, double angle)
        {
            var modelSpace = (BlockTableRecord)transaction.GetObject(SymbolUtilityServices.GetBlockModelSpaceId(database), OpenMode.ForWrite);
            var reference = new BlockReference(insertion, definitionId) { Rotation = angle };
            modelSpace.AppendEntity(reference);
            transaction.AddNewlyCreatedDBObject(reference, true);
        }
    }
}
