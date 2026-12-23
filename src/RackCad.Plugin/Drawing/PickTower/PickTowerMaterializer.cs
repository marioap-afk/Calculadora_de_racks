using System;
using System.Collections.Generic;
using System.Linq;
using Autodesk.AutoCAD.ApplicationServices;
using Autodesk.AutoCAD.DatabaseServices;
using Autodesk.AutoCAD.EditorInput;
using Autodesk.AutoCAD.Geometry;
using RackCad.Application.Drawing;
using RackCad.Application.Persistence;
using RackCad.Application.Systems.PickTower;
using RackCad.Application.VentanaRackCad;
using RackCad.Domain.Systems.Shared;
using RackCad.Plugin.Drawing.StructuralSections;
using RackCad.Plugin.Systems.Shared;

namespace RackCad.Plugin.Drawing.PickTower
{
    /// <summary>
    /// I-79 (Lote 7, ADR-0076): turns one view of a tower into ONE block, with the drawer every other rack uses
    /// (<see cref="LateralHeaderDrawer"/>): the blocks of the library, the texts and the dimensions come from the plan of the view; only the
    /// lines of a table are added here. It computes no geometry.
    /// </summary>
    internal static class PickTowerMaterializer
    {
        /// <summary>The names of the blocks of every view, free in the drawing and sharing one number (review of Lote 2).</summary>
        internal static IReadOnlyList<string> ReserveNames(Database database, Transaction transaction, string towerName, IEnumerable<PickTowerView> views)
        {
            var blockTable = (BlockTable)transaction.GetObject(database.BlockTableId, OpenMode.ForRead);
            return PickTowerBlockNames.Reserve(views.Select(view => PickTowerBlockNames.Suggest(towerName, view)).ToArray(), blockTable.Has);
        }

        internal static LateralHeaderBlockResult CreateBlock(Database database, Transaction transaction, PickTowerView view, string blockName)
        {
            var result = new LateralHeaderDrawer().CreateSystemBlock(database, transaction, view.Plan, blockName);
            AppendLines(database, transaction, result.DefinitionId, view);
            return result;
        }

        /// <summary>
        /// Lote 5 (decision D-38): redefines the block of a view IN PLACE: every reference keeps its place and changes on the regen. The nested
        /// blocks the new view no longer uses come back in <paramref name="stale"/>, to be purged after the commit.
        /// </summary>
        internal static LateralHeaderDrawOutcome RedefineBlock(Database database, Transaction transaction, ObjectId blockId, PickTowerView view,
            out IReadOnlyCollection<ObjectId> stale)
        {
            var outcome = new LateralHeaderDrawer().RedefineSystemBlock(database, transaction, blockId, view.Plan, out stale);
            AppendLines(database, transaction, blockId, view);
            return outcome;
        }

        /// <summary>
        /// Lote 5 (D-38): a view the new tower lacks (the plan of a level gone): every reference of its block and the block itself are erased,
        /// so the drawing keeps no view of the tower with the old design (the views of a rack are found by the data of their blocks). It returns
        /// the blocks that view nested, to be purged after the commit with the ones the other views no longer use.
        /// </summary>
        internal static IReadOnlyCollection<ObjectId> EraseView(Transaction transaction, ObjectId blockId)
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
            {
                var reference = (BlockReference)transaction.GetObject(referenceId, OpenMode.ForWrite);
                reference.Erase();
            }

            definition.Erase();
            return nested;
        }

        /// <summary>The layers of the floors of the aisles (Lote 11), with the colors the mezzanine gives to the same pieces.</summary>
        internal const string DeckLayer = "RACKCAD_TORRE_PISO";

        /// <summary>Lote 16 (ADR-0088): the layers of the steel of the tunnels, what is seen and what is not, dashed as the pages of I-88 draw it.</summary>
        internal const string SteelLayer = "RACKCAD_TORRE_ACERO";

        internal const string SteelHiddenLayer = "RACKCAD_TORRE_ACERO_OCULTAS";

        private const string HiddenLinetype = "RACKCAD_OCULTA";

        // The lines of a view: the ones of a table on the layer of its texts, and the cover of a floor on its own (Lote 12: its entrepaños are blocks), and the steel of
        // the tunnels on its two (Lote 16). The layer decides how they look.
        private static void AppendLines(Database database, Transaction transaction, ObjectId definitionId, PickTowerView view)
        {
            if (view.Lines.Count == 0) return;
            var layers = view.Lines.Select(line => line.Kind).Distinct().ToDictionary(kind => kind, kind => kind switch
            {
                PickTowerLineKind.Deck => LayerHelper.EnsureLayer(database, transaction, DeckLayer, 4), // cyan
                PickTowerLineKind.Steel => LayerHelper.EnsureLayer(database, transaction, SteelLayer, 5), // blue
                PickTowerLineKind.SteelHidden => HiddenLayerOf(database, transaction),
                _ => LayerHelper.EnsureLayer(database, transaction, StructuralSectionMaterializer.AnnotationLayer, 2), // yellow
            });
            var definition = (BlockTableRecord)transaction.GetObject(definitionId, OpenMode.ForWrite);
            foreach (var line in view.Lines)
            {
                var entity = new Line(new Point3d(line.X1, line.Y1, 0.0), new Point3d(line.X2, line.Y2, 0.0))
                {
                    LayerId = layers[line.Kind],
                    ColorIndex = 256,
                    Linetype = "ByLayer",
                    LineWeight = LineWeight.ByLayer,
                };
                definition.AppendEntity(entity);
                transaction.AddNewlyCreatedDBObject(entity, true);
            }
        }

        // Lote 16: as the writers of I-88 make it. The linetype is made here and not loaded: acad.lin may not be at hand. One the drawing already has, as its user left it, stays.
        private static ObjectId HiddenLayerOf(Database database, Transaction transaction)
        {
            var layers = (LayerTable)transaction.GetObject(database.LayerTableId, OpenMode.ForRead);
            if (layers.Has(SteelHiddenLayer)) return layers[SteelHiddenLayer];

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
            var layer = new LayerTableRecord { Name = SteelHiddenLayer, Color = Autodesk.AutoCAD.Colors.Color.FromColorIndex(Autodesk.AutoCAD.Colors.ColorMethod.ByAci, 8), LinetypeObjectId = linetype };
            var id = layers.Add(layer);
            transaction.AddNewlyCreatedDBObject(layer, true);
            return id;
        }

        internal static ObjectId InsertReference(Database database, Transaction transaction, ObjectId definitionId, Point3d insertion)
        {
            var modelSpace = (BlockTableRecord)transaction.GetObject(SymbolUtilityServices.GetBlockModelSpaceId(database), OpenMode.ForWrite);
            var reference = new BlockReference(insertion, definitionId);
            modelSpace.AppendEntity(reference);
            transaction.AddNewlyCreatedDBObject(reference, true);
            return reference.ObjectId;
        }

        /// <summary>The blocks of every view come into the drawing from the library in one import.</summary>
        internal static int EnsureBlocks(Database database, IEnumerable<PickTowerView> views) =>
            BlockLibraryImporter.EnsureForPlan(database, new HeaderRunPlan(
                views.SelectMany(view => view.Plan.Headers).ToList(), views.SelectMany(view => view.Plan.LooseInstances).ToList()));

        /// <summary>The pieces that have no block in the drawing nor in the library, said once each; null when none is missing.</summary>
        internal static string MissingText(RackCad.Application.Catalogs.RackCatalog catalog, IEnumerable<LateralHeaderDrawOutcome> outcomes)
        {
            var names = outcomes.SelectMany(outcome => LateralHeaderDrawService.DescribeMissing(catalog, outcome) ?? Array.Empty<string>())
                .Distinct(StringComparer.OrdinalIgnoreCase).ToList();
            return names.Count == 0 ? null : "Faltan bloques en la biblioteca y sus piezas no se dibujaron: " + string.Join(", ", names) + ".";
        }
    }

    /// <summary>I-79 (Lote 1): what an insertion did: placed or not, its blocks (one per view), its failure, whether the failure came after the commit.</summary>
    internal sealed class PickTowerInsertOutcome
    {
        private PickTowerInsertOutcome(bool success, bool placed, IReadOnlyList<string> blockNames, string errorMessage, int libraryBlocks = 0,
            string rackName = null, string missing = null, string rackId = null, int erased = 0)
        {
            RackName = rackName;
            RackId = rackId;
            LibraryBlocks = libraryBlocks;
            Success = success;
            Placed = placed;
            BlockNames = blockNames ?? Array.Empty<string>();
            ErrorMessage = errorMessage;
            Missing = missing;
            Erased = erased;
        }

        /// <summary>False only when something failed; a cancelled point is a SUCCESS that placed nothing.</summary>
        public bool Success { get; }

        public bool Placed { get; }

        public IReadOnlyList<string> BlockNames { get; }

        public string ErrorMessage { get; }

        /// <summary>The blocks of pieces the library copied into the drawing before a failure that left no view.</summary>
        public int LibraryBlocks { get; }

        /// <summary>Lote 4: the name the tower was saved with, once the views reached the drawing; null otherwise.</summary>
        public string RackName { get; }

        /// <summary>Lote 7: what the drawing lacks because the library has no block for it; null when nothing is missing.</summary>
        public string Missing { get; }

        /// <summary>Lote 8: the views the tower had in the drawing and «Insertar vista…» erased, of a level or a front it no longer has.</summary>
        public int Erased { get; }

        /// <summary>Lote 8: the identity of the tower of those views; null when nothing reached the drawing.</summary>
        public string RackId { get; }

        internal static PickTowerInsertOutcome Inserted(IReadOnlyList<string> blockNames, string rackId, string rackName, string missing, int erased) =>
            new PickTowerInsertOutcome(true, true, blockNames, null, 0, rackName, missing, rackId, erased);

        internal static PickTowerInsertOutcome Cancelled() => new PickTowerInsertOutcome(true, false, null, null);

        internal static PickTowerInsertOutcome Failure(string message, int libraryBlocks = 0) => new PickTowerInsertOutcome(false, false, null, message, libraryBlocks);

        /// <summary>The block WAS committed and what failed came after (the regen): placed, but not a success.</summary>
        internal static PickTowerInsertOutcome FailedAfterCommit(IReadOnlyList<string> blockNames, string message, string rackId, string rackName) =>
            new PickTowerInsertOutcome(false, true, blockNames, message, 0, rackName, null, rackId);
    }

    /// <summary>
    /// I-79 (Lote 1): asks the insertion point FIRST (a cancelled point creates nothing) and then draws there every view chosen, each one its
    /// definition and its reference, the first at the point and the next ones to its right: all in ONE transaction, so one «U» undoes them all,
    /// and one regen. Lote 4 (ADR-0073): the tower is a rack: its name (the one of the page, or the automatic «Torre N», decision D-27) is
    /// resolved before the lock, the views are built with it, and every definition gets the envelope of the tower (one new identity for the
    /// insertion) in the same transaction. Lote 8 (D-72): «Insertar vista…» of a tower of the drawing writes the tower in the views it has and
    /// adds the ones chosen, with its identity and its name, in that same transaction.
    /// </summary>
    internal static class PickTowerInsertService
    {
        /// <param name="plan">What its views get (<see cref="PickTowerEditRules.PlanUpdate(string, PickTowerRack, IReadOnlyList{RackEmbedDocument})"/>); null for a new tower.</param>
        /// <param name="blocks">The views of <paramref name="plan"/> in the drawing.</param>
        internal static PickTowerInsertOutcome Insert(Document document, PickTowerInsertRequest request, PickTowerUpdatePlan plan = null,
            IReadOnlyList<(ObjectId BlockId, RackEmbedDocument Embed)> blocks = null)
        {
            var keys = PickTowerDoorRules.KeysOf(request, plan?.Shown);
            var point = document.Editor.GetPoint(new PromptPointOptions(PickTowerDoorRules.PointPromptOf(keys)) { AllowNone = false });
            if (point.Status != PromptStatus.OK) return PickTowerInsertOutcome.Cancelled();

            var blockNames = new List<string>();
            var committed = false;
            var imported = 0;
            string rackName = null;
            var rackId = plan == null ? Guid.NewGuid().ToString() : request.RackId.Trim();
            try
            {
                // Lote 4 (D-27): the name of the rack, read from the envelopes of the drawing (a read of its own), so the titles and the blocks
                // say it. Before the lock and the import: a failure here leaves the drawing as it was.
                rackName = plan?.Name ?? RackNewRackName.Resolve(document, RackSystemKind.PickTower, request.Rack.Name?.Trim());
                var rack = plan?.Rack ?? request.Rack with { Name = rackName };
                var designJson = plan?.DesignJson ?? PickTowerDesign.JsonOf(rack, items: request.BomItems?.Items);
                var catalog = LateralHeaderDrawService.LoadCatalog();
                var plans = new PickTowerPlans(rack, catalog);
                var placed = PickTowerViews.Arrange(keys.Select(key => PickTowerViews.Build(plans, key)));
                var views = placed.Select(one => one.View).ToList();
                var redrawn = plan == null ? null : PickTowerUpdateService.Build(plan, catalog);
                var outcomes = new List<LateralHeaderDrawOutcome>();
                var stale = new HashSet<ObjectId>();

                using (document.LockDocument())
                {
                    // The blocks the drawing lacks and the library has come in first, outside the transaction, as every import of RackCad.
                    imported = PickTowerMaterializer.EnsureBlocks(document.Database, redrawn == null ? views : views.Concat(redrawn.Values));

                    // A piece equal to one of another view is a copy of it: the dynamic blocks are evaluated once, not hundreds of times.
                    using (RackUpdateAllScope.ReusePieces())
                    using (var transaction = document.Database.TransactionManager.StartTransaction())
                    {
                        if (plan != null) PickTowerUpdateService.WriteViews(document.Database, transaction, rackId, plan, blocks, redrawn, stale, outcomes);
                        var names = PickTowerMaterializer.ReserveNames(document.Database, transaction, rackName, views);
                        for (var i = 0; i < placed.Count; i++)
                        {
                            var block = PickTowerMaterializer.CreateBlock(document.Database, transaction, views[i], names[i]);
                            RackBlockData.Write(transaction, block.DefinitionId, PickTowerDesign.PayloadOf(designJson, rackId, rackName, views[i].Key, blocks?[0].Embed));
                            PickTowerMaterializer.InsertReference(document.Database, transaction, block.DefinitionId, point.Value + new Vector3d(placed[i].OffsetX, 0.0, 0.0));
                            blockNames.Add(block.BlockName);
                            outcomes.Add(block.Outcome);
                        }

                        transaction.Commit();
                        committed = true;
                    }

                    if (stale.Count > 0) SystemBlockWriter.PurgeAfterCommit(document.Database, stale);
                    SystemBlockWriter.ApplyRegen(document, regen: true);
                }

                return PickTowerInsertOutcome.Inserted(blockNames, rackId, rackName, PickTowerMaterializer.MissingText(catalog, outcomes), plan?.Erased ?? 0);
            }
            catch (System.Exception ex)
            {
                // Before the commit no view reached the drawing, only the blocks the library had copied (review of Lote 3: the answer says so);
                // after it (the regen failed) the tower IS in the drawing.
                return committed ? PickTowerInsertOutcome.FailedAfterCommit(blockNames, ex.Message, rackId, rackName) : PickTowerInsertOutcome.Failure(ex.Message, imported);
            }
        }
    }
}
