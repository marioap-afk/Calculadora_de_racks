using System;
using System.Text;
using Autodesk.AutoCAD.DatabaseServices;

namespace RackCad.Plugin.Systems.Shared
{
    /// <summary>
    /// Reads/writes a rack's serialized design (JSON, incl. its Id + Name) on a block reference's extension
    /// dictionary, as an <see cref="Xrecord"/> whose data is the JSON chunked into ≤255-char strings. This is
    /// what lets a drawn rack be reopened and edited. AutoCAD-only; the JSON is produced by
    /// <c>SelectivePalletDesignStore</c>. Must be called inside an open write/read transaction.
    /// </summary>
    internal static class RackBlockData
    {
        /// <summary>Key under the entity's extension dictionary that holds the rack payload.</summary>
        public const string DictKey = "RACKCAD_SELECTIVE";

        private const int ChunkSize = 255;

        public static void Write(Transaction transaction, ObjectId entityId, string json) => WriteUnder(transaction, entityId, json, DictKey);

        /// <summary>
        /// I-78 Lote 3: the same Xrecord under another key of the extension dictionary, so a design that is not a rack (the mezzanine keeps
        /// its own under <c>RACKCAD_MEZZANINE</c>) is never read as a rack.
        /// </summary>
        public static void WriteUnder(Transaction transaction, ObjectId entityId, string json, string key)
        {
            if (transaction == null || entityId.IsNull || string.IsNullOrEmpty(json) || string.IsNullOrEmpty(key))
            {
                return;
            }

            var entity = (DBObject)transaction.GetObject(entityId, OpenMode.ForWrite);
            if (entity.ExtensionDictionary.IsNull)
            {
                entity.CreateExtensionDictionary();
            }

            var dictionary = (DBDictionary)transaction.GetObject(entity.ExtensionDictionary, OpenMode.ForWrite);

            var buffer = new ResultBuffer();
            for (var i = 0; i < json.Length; i += ChunkSize)
            {
                buffer.Add(new TypedValue((int)DxfCode.Text, json.Substring(i, Math.Min(ChunkSize, json.Length - i))));
            }

            if (dictionary.Contains(key))
            {
                var existing = (Xrecord)transaction.GetObject(dictionary.GetAt(key), OpenMode.ForWrite);
                existing.Data = buffer;
            }
            else
            {
                var xrecord = new Xrecord { Data = buffer };
                dictionary.SetAt(key, xrecord);
                transaction.AddNewlyCreatedDBObject(xrecord, true);
            }
        }

        /// <summary>
        /// I-78 Lote 4 (ADR-0075): takes the Xrecord under <paramref name="key"/> away, when there is one: the design a mezzanine of the Lote 3
        /// kept under its own key, once its update gave it the envelope of a rack (one design per block, never two that disagree).
        /// </summary>
        public static void RemoveUnder(Transaction transaction, ObjectId entityId, string key)
        {
            if (transaction == null || entityId.IsNull || string.IsNullOrEmpty(key))
            {
                return;
            }

            var entity = (DBObject)transaction.GetObject(entityId, OpenMode.ForRead);
            if (entity.ExtensionDictionary.IsNull)
            {
                return;
            }

            var dictionary = (DBDictionary)transaction.GetObject(entity.ExtensionDictionary, OpenMode.ForRead);
            if (!dictionary.Contains(key))
            {
                return;
            }

            var xrecordId = dictionary.GetAt(key);
            if (!dictionary.IsWriteEnabled) dictionary.UpgradeOpen(); // Write may have opened it for write in this same transaction
            dictionary.Remove(key);
            transaction.GetObject(xrecordId, OpenMode.ForWrite).Erase();
        }

        public static string Read(Transaction transaction, ObjectId entityId) => ReadUnder(transaction, entityId, DictKey);

        /// <summary>I-78 Lote 3: the text under <paramref name="key"/>; null when there is none.</summary>
        public static string ReadUnder(Transaction transaction, ObjectId entityId, string key)
        {
            if (transaction == null || entityId.IsNull || string.IsNullOrEmpty(key))
            {
                return null;
            }

            var entity = (DBObject)transaction.GetObject(entityId, OpenMode.ForRead);
            if (entity.ExtensionDictionary.IsNull)
            {
                return null;
            }

            var dictionary = (DBDictionary)transaction.GetObject(entity.ExtensionDictionary, OpenMode.ForRead);
            if (!dictionary.Contains(key))
            {
                return null;
            }

            var xrecord = (Xrecord)transaction.GetObject(dictionary.GetAt(key), OpenMode.ForRead);
            if (xrecord?.Data == null)
            {
                return null;
            }

            var builder = new StringBuilder();
            foreach (TypedValue value in xrecord.Data)
            {
                if (value.TypeCode == (int)DxfCode.Text)
                {
                    builder.Append(value.Value as string);
                }
            }

            return builder.Length == 0 ? null : builder.ToString();
        }
    }
}
