using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Numerics;
using Autodesk.AutoCAD.ApplicationServices;
using Autodesk.AutoCAD.DatabaseServices;
using Autodesk.AutoCAD.Geometry;
using RackCad.Application.Persistence;
using RackCad.Application.Renaming;
using RackCad.Plugin.Systems.Shared;

namespace RackCad.Plugin.Renaming
{
    /// <summary>
    /// The drawing of RACKRENOMBRAR inside the transaction of its caller (I-81 §1). It only reads and writes what it is told: which racks, which
    /// names and whether anything is written at all is decided in Application. The block table is gone over once per instance.
    /// </summary>
    internal sealed class RackRenameDrawing : IRackRenameDrawing
    {
        private readonly Document _document;
        private readonly Database _database;
        private readonly Transaction _transaction;
        private readonly IReadOnlyList<string> _referenceKeys;
        private readonly Dictionary<ObjectId, string> _lockedLayers = new Dictionary<ObjectId, string>();
        private readonly List<string> _blockNames = new List<string>();
        private readonly Dictionary<(ObjectId, double, double, double, double, double, double, double), Extents3d> _boxes
            = new Dictionary<(ObjectId, double, double, double, double, double, double, double), Extents3d>();
        private readonly CoordinateSystem3d _ucs;
        private IReadOnlyList<RackPayloadScan> _definitions;
        private IReadOnlyList<RackRenamePicked> _picked;

        /// <param name="referenceKeys">The references that were picked: the drawing says what each one draws now, and where.</param>
        /// <param name="ucs">The UCS that was active when they were picked (I-81 §2.5), so «from left to right» means the same when the plan is applied.</param>
        public RackRenameDrawing(Document document, Transaction transaction, IReadOnlyList<string> referenceKeys, Matrix3d ucs)
        {
            _ucs = ucs.CoordinateSystem3d;
            _document = document ?? throw new ArgumentNullException(nameof(document));
            _database = document.Database;
            _transaction = transaction ?? throw new ArgumentNullException(nameof(transaction));
            _referenceKeys = referenceKeys ?? throw new ArgumentNullException(nameof(referenceKeys));
        }

        public static string KeyOf(ObjectId id) => id.Handle.ToString();

        private IReadOnlyList<RackPayloadScan> Definitions => _definitions ??= RackBlockFinder.ScanPayloads(_transaction, _database, _blockNames);

        public RackRenameSnapshot Read(IReadOnlyCollection<string> rackIds)
        {
            var wanted = new HashSet<string>(rackIds, StringComparer.OrdinalIgnoreCase);
            var definitions = Definitions
                .OrderBy(definition => definition.DefinitionId.Handle.Value)
                .Select(definition =>
                {
                    var embed = RackRenameEnvelope.Read(definition.Payload);
                    return embed?.Id != null && wanted.Contains(embed.Id)
                        ? Detailed(definition.DefinitionId, definition.BlockName, embed, definition.HoldsOtherData)
                        : new RackRenameDefinition(KeyOf(definition.DefinitionId), definition.BlockName, embed, 0, null, Array.Empty<RackRenameText>());
                })
                .ToList();
            return new RackRenameSnapshot(
                _document.UnmanagedObject.ToInt64().ToString(CultureInfo.InvariantCulture), definitions, _blockNames, ProjectVariablesRegistry.Read(_transaction, _database),
                Picked);
        }

        /// <summary>What was picked and is in the drawing, each thing with its view and its place (I-81 §2.5).</summary>
        public IReadOnlyList<RackRenamePicked> Picked => _picked ??= ReadPicked();

        private IReadOnlyList<RackRenamePicked> ReadPicked()
        {
            var payloads = Definitions.ToDictionary(definition => definition.DefinitionId, definition => definition.Payload);
            var modelSpace = SymbolUtilityServices.GetBlockModelSpaceId(_database);
            var known = new Dictionary<ObjectId, (RackEmbedDocument Embed, Point3d Centre)>();
            return _referenceKeys.Select(IdOf).Where(id => !id.IsNull).Select(id => PickedOf((Entity)_transaction.GetObject(id, OpenMode.ForRead))).ToList();

            RackRenamePicked PickedOf(Entity entity)
            {
                var key = KeyOf(entity.ObjectId);
                if (entity.OwnerId != modelSpace) return new RackRenamePicked(key, RackRenamePickedKind.PaperSpace);
                if (!(entity is BlockReference reference)) return new RackRenamePicked(key, RackRenamePickedKind.NotARack);
                var definition = (BlockTableRecord)_transaction.GetObject(reference.BlockTableRecord, OpenMode.ForRead);
                if (definition.IsFromExternalReference || definition.IsDependent) return new RackRenamePicked(key, RackRenamePickedKind.External);
                if (!payloads.TryGetValue(definition.ObjectId, out var payload)) return new RackRenamePicked(key, RackRenamePickedKind.NotARack);
                if (!known.TryGetValue(definition.ObjectId, out var rack)) known[definition.ObjectId] = rack = (RackRenameEnvelope.Read(payload), CentreOf(definition));
                if (string.IsNullOrWhiteSpace(rack.Embed?.Id)) return new RackRenamePicked(key, RackRenamePickedKind.WithoutIdentity);

                var centre = rack.Centre.TransformBy(reference.BlockTransform);
                return new RackRenamePicked(
                    key, RackRenamePickedKind.Rack, rack.Embed.Id, RackRenameEnvelope.ViewOf(rack.Embed), Along(_ucs.Xaxis), Along(_ucs.Yaxis), entity.Handle.Value,
                    KeyOf(definition.ObjectId));

                BigInteger Along(Vector3d axis) => RackRenameOrdering.Along((centre.X, centre.Y, centre.Z), (axis.X, axis.Y, axis.Z));
            }
        }

        public RackRenameDefinition ReadBack(string definitionKey)
        {
            var id = IdOf(definitionKey);
            return !id.IsNull && RackBlockData.TryReadEntry(_transaction, id, out var payload, out var holdsOtherData)
                ? Detailed(id, ((BlockTableRecord)_transaction.GetObject(id, OpenMode.ForRead)).Name, RackRenameEnvelope.Read(payload), holdsOtherData)
                : null;
        }

        public void WriteEnvelope(string definitionKey, RackEmbedDocument embed)
            => RackBlockData.Write(_transaction, IdOf(definitionKey), new RackEmbedStore().Serialize(embed));

        public void WriteLabel(string textKey, string text)
        {
            var label = (DBText)_transaction.GetObject(IdOf(textKey), OpenMode.ForWrite);
            label.TextString = text;
            label.AdjustAlignment(_database); // a centred text keeps its point; where it starts depends on how long it is
        }

        public void RenameBlock(string definitionKey, string name)
            => ((BlockTableRecord)_transaction.GetObject(IdOf(definitionKey), OpenMode.ForWrite)).Name = name;

        public bool RefreshReferences(string definitionKey)
        {
            var isShown = true;
            foreach (var reference in ReferencesOf((BlockTableRecord)_transaction.GetObject(IdOf(definitionKey), OpenMode.ForRead), OpenMode.ForWrite))
            {
                // Opening for write records no undo; this assignment does, so U and REDO repaint the reference as well (LateralHeaderDrawer).
                reference.Position = reference.Position;
                reference.RecordGraphicsModified(true);
                isShown &= ((BlockTableRecord)_transaction.GetObject(reference.OwnerId, OpenMode.ForRead)).IsLayout;
            }

            return isShown;
        }

        private RackRenameDefinition Detailed(ObjectId id, string name, RackEmbedDocument embed, bool holdsOtherData)
        {
            var record = (BlockTableRecord)_transaction.GetObject(id, OpenMode.ForRead);
            var references = ReferencesOf(record, OpenMode.ForRead).ToList();
            var texts = new List<RackRenameText>();
            foreach (var entity in EntitiesOf(record))
            {
                if (entity is DBText text && !(entity is AttributeDefinition))
                    texts.Add(new RackRenameText(KeyOf(text.ObjectId), text.TextString, text.Height, LockedLayerOf(text)));
            }

            return new RackRenameDefinition(KeyOf(id), name, embed, references.Count, references.Select(LockedLayerOf).FirstOrDefault(layer => layer != null), texts, holdsOtherData);
        }

        // The centre of the pieces of the definition, in its own coordinates. Its texts and its dimensions only count when there is nothing else.
        private Point3d CentreOf(BlockTableRecord definition)
        {
            var entities = EntitiesOf(definition).ToList();
            var box = BoxOf(entities.Where(entity => !(entity is DBText || entity is MText || entity is Dimension))) ?? BoxOf(entities);
            return box is { } found ? found.MinPoint + (found.MaxPoint - found.MinPoint) / 2.0 : Point3d.Origin;
        }

        private Extents3d? BoxOf(IEnumerable<Entity> entities)
        {
            Extents3d? box = null;
            foreach (var entity in entities)
            {
                if (!(BoxOf(entity) is { } own)) continue;
                if (box is { } known) own.AddExtents(known);
                box = own;
            }

            return box;
        }

        // AutoCAD goes through a block every time its box is asked for, and the racks of a drawing repeat a few pieces thousands of times. A piece with
        // the same block, turn, scale and normal has the same box somewhere else.
        private Extents3d? BoxOf(Entity entity)
        {
            if (entity.GetType() != typeof(BlockReference)) return ExtentsOf(entity); // an array or a table of blocks is more than its block
            var piece = (BlockReference)entity;
            if (piece.AttributeCollection.Count > 0) return ExtentsOf(piece);
            var at = piece.Position.GetAsVector();
            var key = (piece.BlockTableRecord, piece.Rotation, piece.ScaleFactors.X, piece.ScaleFactors.Y, piece.ScaleFactors.Z, piece.Normal.X, piece.Normal.Y, piece.Normal.Z);
            if (_boxes.TryGetValue(key, out var own)) return new Extents3d(own.MinPoint + at, own.MaxPoint + at);
            var box = ExtentsOf(piece);
            if (box is { } found) _boxes[key] = new Extents3d(found.MinPoint - at, found.MaxPoint - at); // one that has none is asked again: it says nothing of the others
            return box;
        }

        private static Extents3d? ExtentsOf(Entity entity)
        {
            try
            {
                return entity.GeometricExtents;
            }
            catch (Autodesk.AutoCAD.Runtime.Exception)
            {
                return null; // an entity with nothing to draw has no extents, and says so by throwing
            }
        }

        private IEnumerable<Entity> EntitiesOf(BlockTableRecord record)
        {
            foreach (ObjectId id in record)
            {
                if (_transaction.GetObject(id, OpenMode.ForRead) is Entity entity) yield return entity;
            }
        }

        private IEnumerable<BlockReference> ReferencesOf(BlockTableRecord record, OpenMode mode)
        {
            foreach (ObjectId id in record.GetBlockReferenceIds(directOnly: true, forceValidity: false))
            {
                if (!id.IsErased) yield return (BlockReference)_transaction.GetObject(id, mode);
            }
        }

        private string LockedLayerOf(Entity entity)
        {
            if (_lockedLayers.TryGetValue(entity.LayerId, out var name)) return name;
            var layer = (LayerTableRecord)_transaction.GetObject(entity.LayerId, OpenMode.ForRead);
            return _lockedLayers[entity.LayerId] = layer.IsLocked ? layer.Name : null;
        }

        // Null when that object is not in the drawing any more.
        private ObjectId IdOf(string key)
            => _database.TryGetObjectId(new Handle(long.Parse(key, NumberStyles.HexNumber, CultureInfo.InvariantCulture)), out var id) && !id.IsErased ? id : ObjectId.Null;
    }
}
