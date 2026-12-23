using System;
using System.Collections.Generic;
using System.Text;
using Autodesk.AutoCAD.ApplicationServices;
using Autodesk.AutoCAD.DatabaseServices;
using RackCad.Application.Diagnostics;
using RackCad.Application.Persistence;
using RackCad.Application.ProjectVariables;
using RackCad.Application.VentanaRackCad;
using RackCad.Domain.RackFrames;
using RackCad.Domain.Systems.Selective;

namespace RackCad.Plugin
{
    /// <summary>
    /// I-76: the ONLY code that touches the drawing to store the register of its templates («Plantillas»): one entry of the Named Objects
    /// Dictionary, one <see cref="Xrecord"/>, the JSON chunked into strings of up to 255 characters, as the register of project variables.
    /// What cannot be read is reported as unreadable, never as «no templates», so it is never written over.
    /// </summary>
    internal static class DrawingTemplatesData
    {
        /// <summary>The entry of the Named Objects Dictionary that holds the templates of the drawing.</summary>
        public const string DictKey = "RACKCAD_PLANTILLAS";

        private const int ChunkSize = 255;

        /// <summary>The templates of the drawing. Never throws. Must be called inside an open transaction.</summary>
        public static DrawingTemplatesRegister Read(Transaction transaction, Database database)
        {
            try
            {
                var dictionary = (DBDictionary)transaction.GetObject(database.NamedObjectsDictionaryId, OpenMode.ForRead);
                if (!dictionary.Contains(DictKey)) return DrawingTemplatesRegister.Empty;
                if (!(transaction.GetObject(dictionary.GetAt(DictKey), OpenMode.ForRead) is Xrecord xrecord) || xrecord.Data == null)
                    return DrawingTemplatesRegister.Unreadable("la entrada «" + DictKey + "» no tiene datos de RackCad.");

                var text = new StringBuilder();
                foreach (TypedValue value in xrecord.Data)
                {
                    if (value.TypeCode == (int)DxfCode.Text) text.Append(value.Value as string);
                }

                return DrawingTemplatesRegister.Parse(text.ToString());
            }
            catch (System.Exception ex)
            {
                RackLog.Exception("Leer las plantillas del dibujo", ex);
                return DrawingTemplatesRegister.Unreadable(ex.Message);
            }
        }

        /// <summary>
        /// Writes the register, the text of <see cref="DrawingTemplatesRegister.With"/>. Its transaction nests in the one that is open, if
        /// any (the one of the racks that change with the template), so it is confirmed or discarded with it.
        /// </summary>
        public static void Write(Document document, string json)
        {
            if (string.IsNullOrEmpty(json)) throw new ArgumentException("No hay plantillas que guardar.", nameof(json));
            using (document.LockDocument())
            using (var transaction = document.Database.TransactionManager.StartTransaction())
            {
                Write(transaction, document.Database, json);
                transaction.Commit();
            }
        }

        /// <summary>
        /// After a Selectivo is written: its templates that the register lacks join it (<see cref="DrawingTemplatesRules.Adopt"/>), in the same
        /// command, so the same «U» undoes it, and inside the transaction that is open, if any. The rack is already written: what fails here
        /// is said and never undoes it.
        /// </summary>
        public static void Adopt(Document document, params SelectivePalletDesignDocument[] nowAndBefore)
        {
            if (!Array.Exists(nowAndBefore, DrawingTemplatesRules.CarriesTemplates)) return;
            AdoptInto(document, register => DrawingTemplatesRules.Adopt(register, nowAndBefore));
        }

        /// <summary>
        /// <see cref="Adopt"/> after a Dinámico or a Push Back is written or inserted: the template it has now and the one it had before
        /// (<see cref="DrawingTemplatesRules.AdoptTemplates"/>).
        /// </summary>
        public static void AdoptTemplates(Document document, params DrawingCabeceraTemplate[] nowAndBefore)
        {
            if (nowAndBefore == null || !Array.Exists(nowAndBefore, t => t != null)) return;
            AdoptInto(document, register => DrawingTemplatesRules.AdoptTemplates(register, nowAndBefore));
        }

        private static void AdoptInto(Document document, Func<DrawingTemplatesRegister, string> adopt)
        {
            try
            {
                using (document.LockDocument())
                using (var transaction = document.Database.TransactionManager.StartTransaction())
                {
                    var json = adopt(Read(transaction, document.Database));
                    if (json != null) Write(transaction, document.Database, json);
                    transaction.Commit();
                }
            }
            catch (System.Exception ex)
            {
                RackLog.Exception("Guardar en el dibujo las plantillas de un rack", ex);
                document.Editor.WriteMessage("\nRackCad: el rack se escribio, pero sus plantillas nuevas no se guardaron en el dibujo: " + ex.Message);
            }
        }

        /// <summary><see cref="Adopt"/> for a rack that was just inserted; nothing when it is not in the drawing (the insertion was cancelled).</summary>
        public static void AdoptInserted(Document document, string rackId)
        {
            var blocks = RackCommandSupport.FindRackBlocks(document, rackId);
            if (blocks.Count > 0 && blocks[0].Embed?.Design != null) Adopt(document, new SelectivePalletDesignStore().Deserialize(blocks[0].Embed.Design));
        }

        private static void Write(Transaction transaction, Database database, string json)
        {
            var buffer = new ResultBuffer();
            for (var i = 0; i < json.Length; i += ChunkSize)
                buffer.Add(new TypedValue((int)DxfCode.Text, json.Substring(i, Math.Min(ChunkSize, json.Length - i))));

            var dictionary = (DBDictionary)transaction.GetObject(database.NamedObjectsDictionaryId, OpenMode.ForRead);
            if (dictionary.Contains(DictKey))
            {
                ((Xrecord)transaction.GetObject(dictionary.GetAt(DictKey), OpenMode.ForWrite)).Data = buffer;
                return;
            }

            dictionary.UpgradeOpen();
            var xrecord = new Xrecord { Data = buffer };
            dictionary.SetAt(DictKey, xrecord);
            transaction.AddNewlyCreatedDBObject(xrecord, true);
        }

        /// <summary>What the rules of the templates need of the drawing, read in one transaction: the register, every Selectivo once and the project variables.</summary>
        internal sealed record DrawingRead(DrawingTemplatesRegister Register, IReadOnlyList<TemplateRackSource> Racks, ProjectVariablesReadResult Variables);

        /// <summary>The templates the editor of a rack offers.</summary>
        public static IReadOnlyList<DrawingCabeceraTemplate> Offered(Document document)
        {
            var read = ReadDrawing(document);
            return DrawingTemplatesRules.Offered(read.Register, read.Racks, read.Variables);
        }

        /// <summary>I-76: the frente and level templates the editor of a Selectivo offers.</summary>
        public static IReadOnlyList<DrawingSystemTemplate> OfferedSystems(Document document)
        {
            var read = ReadDrawing(document);
            return DrawingTemplatesRules.OfferedSystems(read.Register, read.Racks, read.Variables);
        }

        /// <summary>The templates of the drawing, and the ones that follow variables with the racks that use them (I-74 Lote 21): what the page «Variables» lists.</summary>
        public static (DrawingTemplatesRegister Register, IReadOnlyList<LinkedTemplateUse> Linked) LinkedTemplates(Document document)
        {
            var read = ReadDrawing(document);
            return (read.Register, read.Register.Links.Count == 0 ? Array.Empty<LinkedTemplateUse>()
                : DrawingTemplatesRules.LinkedTemplates(read.Register, read.Racks, read.Variables, RackCatalogLoader.Load()));
        }

        public static DrawingRead ReadDrawing(Document document)
        {
            using (document.LockDocument())
            using (var transaction = document.Database.TransactionManager.StartTransaction())
            {
                var register = Read(transaction, document.Database);
                var variables = ProjectVariablesRegistry.Read(transaction, document.Database);
                var racks = new List<TemplateRackSource>();
                var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
                foreach (var envelope in RackBlockFinder.ScanEnvelopes(transaction, document.Database, includeReferenceCount: true))
                {
                    // A rack that was erased stays in the table of blocks until a PURGE: only a view that is placed makes it a rack of the
                    // drawing. The views of a rack carry one design (the write checks it again before it touches them): the first one is read.
                    var embed = envelope.Embed;
                    if (envelope.DirectReferenceCount == 0) continue;
                    if (embed == null || string.IsNullOrEmpty(embed.Id)) continue;
                    var rack = new TemplateRackSource(embed.Id, embed.Name, embed.Design, embed.Kind);
                    if (rack.RackKind == null && rack.Kind != RackEmbedDocument.KindMezzanine && rack.Kind != RackEmbedDocument.KindSteelBeam && rack.Kind != RackEmbedDocument.KindSteelColumn && rack.Kind != RackEmbedDocument.KindSteelFrame) continue; // I-76: a Selectivo, a Dinámico, a Push Back or a picking tower; I-78 L05: a mezzanine only says which ones it takes; I-88: so does a beam
                    if (seen.Add(embed.Id)) racks.Add(rack);
                }

                transaction.Commit();
                return new DrawingRead(register, racks, variables);
            }
        }
    }
}
