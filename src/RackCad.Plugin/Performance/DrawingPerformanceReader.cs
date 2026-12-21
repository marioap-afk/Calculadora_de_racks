using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Autodesk.AutoCAD.ApplicationServices;
using Autodesk.AutoCAD.DatabaseServices;
using Autodesk.AutoCAD.Runtime;
using RackCad.Application.Catalogs;
using RackCad.Application.Catalogs.Validation;
using RackCad.Application.Diagnostics;
using RackCad.Application.Performance;
using RackCad.Plugin.Drawing;
using AcApplication = Autodesk.AutoCAD.ApplicationServices.Application;

namespace RackCad.Plugin.Performance
{
    /// <summary>
    /// Reads what «Analizar» shows of a drawing (I-82). READ ONLY: every object is opened for read, the transaction is aborted, and
    /// <see cref="Database.Purge(ObjectIdCollection)"/> only filters a collection (it erases nothing). What may be erased is decided in
    /// <see cref="DrawingPerformanceAnalyzer"/>; this class only gathers the facts.
    /// </summary>
    internal static class DrawingPerformanceReader
    {
        // The entities a definition may hold and still be offered: the plain geometry and text of AutoCAD. Anything else (proxies, custom
        // objects of other applications, tables, multileaders, images…) makes its definition «contains objects RackCad does not know».
        private static readonly Type[] KnownEntities =
        {
            typeof(Curve), typeof(DBText), typeof(MText), typeof(Hatch), typeof(BlockReference), typeof(Dimension),
            typeof(Solid), typeof(Face), typeof(DBPoint), typeof(Region), typeof(Solid3d),
        };

        // Kinds that derive from a known one but carry more than geometry: a table (a BlockReference with its own *T block and its style), a
        // multi-insert of a block, and a proxy.
        private static readonly RXClass[] Excluded =
        {
            RXObject.GetClass(typeof(Table)), RXObject.GetClass(typeof(MInsertBlock)), RXObject.GetClass(typeof(ProxyEntity)),
        };

        internal static DrawingPerformanceReport Analyze(Document document) => DrawingPerformanceAnalyzer.Analyze(Read(document));

        internal static DrawingPerformanceFacts Read(Document document)
        {
            if (document == null) throw new ArgumentNullException(nameof(document));
            var database = document.Database;
            var (libraryNames, libraryState) = LibraryNames();
            var known = KnownEntities.Select(RXObject.GetClass).ToList();
            var referenceClass = RXObject.GetClass(typeof(BlockReference));

            var spaces = new List<DrawingSpaceFact>();
            var blocks = new List<BlockDefinitionFact>();
            var tables = new List<DrawingTableFact>();
            var texts = new List<string>();

            using (var transaction = database.TransactionManager.StartTransaction())
            {
                var blockTable = (BlockTable)transaction.GetObject(database.BlockTableId, OpenMode.ForRead);
                var all = new List<(ObjectId Id, BlockTableRecord Record)>();
                foreach (ObjectId id in blockTable)
                {
                    if (id.IsNull || id.IsErased) continue;
                    all.Add((id, (BlockTableRecord)transaction.GetObject(id, OpenMode.ForRead)));
                }

                var purgeable = PurgeableOf(database, all.Where(b => !b.Record.IsLayout).Select(b => b.Id));

                foreach (var (id, record) in all)
                {
                    int entities = 0, references = 0;
                    foreach (ObjectId child in record)
                    {
                        if (child.IsNull || child.IsErased) continue;
                        entities++;
                        if (child.ObjectClass.IsDerivedFrom(referenceClass)) references++;
                    }

                    if (record.IsLayout)
                    {
                        spaces.Add(new DrawingSpaceFact(SpaceName(transaction, record), IsModel(record), entities, references));
                        CollectReferenceData(transaction, record, referenceClass, texts);
                        continue;
                    }

                    CollectRackCadData(transaction, record, texts);
                    var isPurgeable = purgeable.Contains(id);
                    var fact = new BlockDefinitionFact(
                        record.Handle.ToString(),
                        record.Name,
                        IsLayout: false,
                        IsAnonymous: record.IsAnonymous,
                        IsDynamic: record.IsDynamicBlock,
                        IsXref: record.IsFromExternalReference || record.IsFromOverlayReference,
                        IsDependent: record.IsDependent,
                        HasAttributeDefinitions: record.HasAttributeDefinitions,
                        HasExtensionDictionary: !record.ExtensionDictionary.IsNull,
                        HasXData: HasXData(record),
                        IsPurgeable: isPurgeable,
                        ReferenceCount: isPurgeable ? ReferencesOf(record) : 0,
                        EntityCount: entities,
                        NestedReferenceCount: references);

                    // Only an unused definition is opened entity by entity: it is the only one the rules could offer.
                    if (isPurgeable) fact = WithContent(transaction, record, fact, known);
                    blocks.Add(fact);
                }

                tables.Add(TableOf(database, transaction, "Capas", database.LayerTableId));
                tables.Add(TableOf(database, transaction, "Tipos de línea", database.LinetypeTableId));
                tables.Add(TableOf(database, transaction, "Estilos de texto", database.TextStyleTableId));
                tables.Add(TableOf(database, transaction, "Estilos de cota", database.DimStyleTableId));
                tables.Add(TableOf(database, transaction, "Aplicaciones registradas (RegApps)", database.RegAppTableId));

                CollectNamedObjects(transaction, database, texts);
                transaction.Abort(); // read only: nothing to commit
            }

            var mentioned = DrawingPerformanceAnalyzer.NamesMentioned(blocks.Where(DrawingPerformanceAnalyzer.IsUnused).Select(b => b.Name), texts);
            return new DrawingPerformanceFacts(FileOf(document), spaces.OrderBy(s => s.IsModel ? 0 : 1).ToList(), blocks, tables,
                libraryNames, libraryState, mentioned, DateTime.Now);
        }

        private static HashSet<ObjectId> PurgeableOf(Database database, IEnumerable<ObjectId> ids)
        {
            var collection = new ObjectIdCollection();
            foreach (var id in ids) collection.Add(id);
            if (collection.Count > 0) database.Purge(collection); // filters the collection down to what nothing references; erases nothing
            var result = new HashSet<ObjectId>();
            foreach (ObjectId id in collection) result.Add(id);
            return result;
        }

        // The references that point to the definition itself. The anonymous representations of a dynamic block are not references (a dynamic
        // block is protected anyway).
        private static int ReferencesOf(BlockTableRecord record) => record.GetBlockReferenceIds(true, true).Count;

        private static BlockDefinitionFact WithContent(Transaction transaction, BlockTableRecord record, BlockDefinitionFact fact, IReadOnlyList<RXClass> known)
        {
            int unknown = 0, withData = 0;
            foreach (ObjectId child in record)
            {
                if (child.IsNull || child.IsErased) continue;
                var cls = child.ObjectClass;
                if (!known.Any(k => cls.IsDerivedFrom(k)) || Excluded.Any(e => cls.IsDerivedFrom(e)))
                {
                    unknown++;
                    continue;
                }

                var entity = transaction.GetObject(child, OpenMode.ForRead);
                if (!entity.ExtensionDictionary.IsNull || HasXData(entity)) withData++;
            }

            return fact with { UnknownEntityCount = unknown, EntitiesWithData = withData };
        }

        private static bool HasXData(DBObject dbObject)
        {
            using (var xdata = dbObject.XData) return xdata != null;
        }

        private static bool IsModel(BlockTableRecord record)
            => string.Equals(record.Name, BlockTableRecord.ModelSpace, StringComparison.OrdinalIgnoreCase);

        private static string SpaceName(Transaction transaction, BlockTableRecord record)
        {
            if (IsModel(record)) return "Modelo";
            try
            {
                return record.LayoutId.IsNull ? record.Name : ((Layout)transaction.GetObject(record.LayoutId, OpenMode.ForRead)).LayoutName;
            }
            catch (Autodesk.AutoCAD.Runtime.Exception)
            {
                return record.Name;
            }
        }

        private static DrawingTableFact TableOf(Database database, Transaction transaction, string label, ObjectId tableId)
        {
            var table = (SymbolTable)transaction.GetObject(tableId, OpenMode.ForRead);
            var ids = new ObjectIdCollection();
            foreach (ObjectId id in table)
            {
                if (!id.IsNull && !id.IsErased) ids.Add(id);
            }

            var total = ids.Count;
            if (total > 0) database.Purge(ids);
            return new DrawingTableFact(label, total, ids.Count);
        }

        // ------------------------------------------------------------------ the texts of RackCad's data, to protect the names they mention

        private static bool IsRackCadKey(string key) => key != null && key.StartsWith("RACK", StringComparison.OrdinalIgnoreCase);

        private static void CollectNamedObjects(Transaction transaction, Database database, List<string> texts)
        {
            var root = (DBDictionary)transaction.GetObject(database.NamedObjectsDictionaryId, OpenMode.ForRead);
            foreach (DBDictionaryEntry entry in root)
            {
                if (IsRackCadKey(entry.Key)) CollectStrings(transaction, entry.Value, texts, 0);
            }
        }

        private static void CollectRackCadData(Transaction transaction, DBObject owner, List<string> texts)
        {
            if (owner.ExtensionDictionary.IsNull) return;
            var dictionary = transaction.GetObject(owner.ExtensionDictionary, OpenMode.ForRead) as DBDictionary;
            if (dictionary == null) return;
            foreach (DBDictionaryEntry entry in dictionary)
            {
                if (IsRackCadKey(entry.Key)) CollectStrings(transaction, entry.Value, texts, 0);
            }
        }

        // The references placed in a space carry the identity and, for some systems, the design of their rack.
        private static void CollectReferenceData(Transaction transaction, BlockTableRecord space, RXClass referenceClass, List<string> texts)
        {
            foreach (ObjectId child in space)
            {
                if (child.IsNull || child.IsErased || !child.ObjectClass.IsDerivedFrom(referenceClass)) continue;
                CollectRackCadData(transaction, transaction.GetObject(child, OpenMode.ForRead), texts);
            }
        }

        // RackCad writes a JSON in pieces of 255 characters, all in one Xrecord: the pieces of an Xrecord are joined, so a name cut between two
        // pieces is still found. The texts of a dictionary are also joined in order, for data split between its Xrecords.
        private static void CollectStrings(Transaction transaction, ObjectId id, List<string> texts, int depth)
        {
            var joined = TextOf(transaction, id, texts, depth);
            if (joined.Length > 0) texts.Add(joined);
        }

        private static string TextOf(Transaction transaction, ObjectId id, List<string> texts, int depth)
        {
            if (id.IsNull || id.IsErased || depth > 16) return string.Empty;
            var dbObject = transaction.GetObject(id, OpenMode.ForRead);
            if (dbObject is Xrecord xrecord)
            {
                using (var data = xrecord.Data)
                {
                    if (data == null) return string.Empty;
                    return string.Concat(data.AsArray().Select(value => value.Value as string ?? string.Empty));
                }
            }

            if (dbObject is DBDictionary dictionary)
            {
                var parts = new List<string>();
                foreach (DBDictionaryEntry entry in dictionary)
                {
                    var part = TextOf(transaction, entry.Value, texts, depth + 1);
                    if (part.Length == 0) continue;
                    parts.Add(part);
                    texts.Add(part);
                }

                return parts.Count > 1 ? string.Concat(parts) : string.Empty;
            }

            return string.Empty;
        }

        // ------------------------------------------------------------------ the file and the names of the library

        private static DrawingFileFact FileOf(Document document)
        {
            string path = null;
            long? bytes = null;
            try
            {
                if (document.IsNamedDrawing && File.Exists(document.Name))
                {
                    path = document.Name;
                    bytes = new FileInfo(path).Length;
                }
            }
            catch (System.Exception ex)
            {
                RackLog.Exception("Rendimiento: tamaño del archivo", ex);
            }

            var modified = false;
            try
            {
                modified = Convert.ToInt32(AcApplication.GetSystemVariable("DBMOD")) != 0;
            }
            catch (System.Exception ex)
            {
                RackLog.Exception("Rendimiento: DBMOD", ex);
            }

            return new DrawingFileFact(Path.GetFileName(document.Name), path, bytes, modified, document.IsReadOnly);
        }

        private static (IReadOnlyCollection<string> Names, LibraryNamesState State) LibraryNames()
        {
            var names = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            var catalog = RackCatalogLoader.Load();
            if (catalog == null || catalog.Blocks.Count == 0) return (names, LibraryNamesState.CatalogUnknown);
            foreach (var entry in CatalogBlockManifest.BuildExpected(catalog).Blocks)
            {
                if (!string.IsNullOrWhiteSpace(entry.BlockName)) names.Add(entry.BlockName);
            }

            try
            {
                var path = BlockLibraryLocator.ResolvePath();
                if (string.IsNullOrWhiteSpace(path) || !File.Exists(path)) return (names, LibraryNamesState.LibraryUnreadable);
                var library = BlockLibraryDatabaseCache.Acquire(path);
                if (library == null) return (names, LibraryNamesState.LibraryUnreadable);
                using (var transaction = library.TransactionManager.StartTransaction())
                {
                    var table = (BlockTable)transaction.GetObject(library.BlockTableId, OpenMode.ForRead);
                    foreach (ObjectId id in table)
                    {
                        if (id.IsNull || id.IsErased) continue;
                        var record = (BlockTableRecord)transaction.GetObject(id, OpenMode.ForRead);
                        if (!record.IsLayout) names.Add(record.Name);
                    }

                    transaction.Abort();
                }

                return (names, LibraryNamesState.Known);
            }
            catch (System.Exception ex)
            {
                RackLog.Exception("Rendimiento: leer la biblioteca de bloques", ex);
                return (names, LibraryNamesState.LibraryUnreadable);
            }
        }
    }
}
