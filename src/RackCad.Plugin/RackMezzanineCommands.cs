using System;
using System.Collections.Generic;
using System.Linq;
using Autodesk.AutoCAD.ApplicationServices;
using Autodesk.AutoCAD.DatabaseServices;
using Autodesk.AutoCAD.EditorInput;
using Autodesk.AutoCAD.Geometry;
using Autodesk.AutoCAD.Runtime;
using RackCad.Application.Diagnostics;
using RackCad.Application.Persistence;
using RackCad.Application.Systems.Mezzanine;
using RackCad.Application.VentanaRackCad;
using RackCad.Domain.Systems.Shared;
using RackCad.Plugin.Drawing;
using RackCad.Plugin.Drawing.Mezzanine;
using RackCad.Plugin.Systems.Shared;
using RackCad.Plugin.VentanaRackCad;
using AcApplication = Autodesk.AutoCAD.ApplicationServices.Application;

namespace RackCad.Plugin
{
    /// <summary>
    /// I-78 (Lote 5, ADR-0077): the commands of the page «Mezzanine» of the RackCad window. <b>RACKMEZZANINE</b> opens the page. <b>RACKMEZZANINEABRIR</b> reads a
    /// mezzanine of the drawing for the page, or only the levels that a front can take from it. <b>RACKMEZZANINEAPLICAR</b> redraws one in its place and
    /// <b>RACKMEZZANINEINSERTAR</b> inserts views, of a new one or of the one opened. The three take the request that waits in the door
    /// (<see cref="RackCadRackDoorPort"/>) and answer it; without one, or for another drawing, they do nothing.
    /// </summary>
    public sealed class RackMezzanineCommands
    {
        [CommandMethod("RACKMEZZANINE", RackCadWindowShortcuts.WindowFlags)]
        public void RackMezzanine()
        {
            try
            {
                var document = AcApplication.DocumentManager.MdiActiveDocument;
                if (document != null) RackCadWindowShortcuts.Open(document, new RackCadShortcutAsk(RackCadShortcutTarget.Mezzanine, null, null));
            }
            catch (System.Exception ex)
            {
                RackCommandSupport.Report(ex);
            }
        }

        /// <summary>«Editar aquí» of a mezzanine, RACKEDITAR on one (inside its command) and «Leer el dibujo» of its levels. It only reads.</summary>
        [CommandMethod("RACKMEZZANINEABRIR", CommandFlags.NoUndoMarker | CommandFlags.NoHistory)]
        public void ReadMezzanine()
        {
            var document = AcApplication.DocumentManager.MdiActiveDocument;
            if (document == null) return;
            var door = RackCadRackDoorPort.Current;
            var pending = RackCadRackDoorPort.TakePendingMezzanineRead();
            if (pending == null)
            {
                document.Editor.WriteMessage("\nRackCad: " + MezzanineDoorRules.NothingWaitingText);
                return;
            }

            MezzanineDesignRead read;
            try
            {
                if (pending.Document != RackCadRackDoorPort.KeyOf(document))
                {
                    read = MezzanineDesignRead.Refused(pending.RequestId, pending.RackId, null, MezzanineDoorRules.OtherDrawingText);
                }
                else
                {
                    var racks = RacksOf(document, out var variables, out var templates);
                    var sources = MezzanineSources.OfDrawing(racks, variables, templates, LateralHeaderDrawService.LoadCatalog());
                    read = string.IsNullOrWhiteSpace(pending.RackId)
                        ? new MezzanineDesignRead(pending.RequestId, null, false, null, null, null, sources)
                        : MezzanineDoorRules.AnswerForOpen(pending.RequestId, pending.RackId,
                            racks.Where(rack => string.Equals(rack.Id, pending.RackId, StringComparison.OrdinalIgnoreCase)).ToList(), sources);
                }
            }
            catch (System.Exception ex)
            {
                RackLog.Exception("RackMezzanineCommands.ReadMezzanine", ex);
                read = MezzanineDesignRead.Refused(pending.RequestId, pending.RackId, null, ex.Message);
            }

            door?.AnswerMezzanineRead(read);
        }

        // Every view of the drawing with an envelope, its variables and its templates, in one short read.
        private static IReadOnlyList<RackEmbedDocument> RacksOf(Document document, out ProjectVariablesDocument variables, out DrawingTemplatesRegister templates)
        {
            using (document.LockDocument())
            using (var transaction = document.Database.TransactionManager.StartTransaction())
            {
                var racks = RackBlockFinder.ScanEnvelopes(transaction, document.Database, includeReferenceCount: false)
                    .Select(envelope => envelope.Embed).Where(embed => embed != null).ToList();
                variables = ProjectVariablesRegistry.Read(transaction, document.Database).Document;
                templates = DrawingTemplatesData.Read(transaction, document.Database);
                transaction.Commit();
                return racks;
            }
        }

        [CommandMethod("RACKMEZZANINEINSERTAR")]
        public void InsertMezzanine() => Write(inserts: true);

        [CommandMethod("RACKMEZZANINEAPLICAR")]
        public void UpdateMezzanine() => Write(inserts: false);

        private static void Write(bool inserts)
        {
            var document = AcApplication.DocumentManager.MdiActiveDocument;
            if (document == null) return;
            var door = RackCadRackDoorPort.Current;
            var pending = RackCadRackDoorPort.TakePendingMezzanineWrite(inserts);
            if (pending == null)
            {
                document.Editor.WriteMessage("\nRackCad: " + MezzanineDoorRules.NothingWaitingText);
                return;
            }

            // From here what runs is the write of the window, never a foreign change of the drawing.
            door?.Started(pending.Request.RequestId);
            MezzanineWriter.Imported = 0;
            MezzanineWritten answer;
            try
            {
                answer = pending.Document == RackCadRackDoorPort.KeyOf(document)
                    ? Written(document, pending.Request)
                    : MezzanineDoorRules.Refused(pending.Request, MezzanineDoorRules.OtherDrawingText);
            }
            catch (System.Exception ex)
            {
                // Before the commit: nothing of the mezzanine changed. The answer says it once; only the log keeps the exception.
                RackLog.Exception("RackMezzanineCommands.Write", ex);
                var locked = ex is Autodesk.AutoCAD.Runtime.Exception autocad && autocad.ErrorStatus == ErrorStatus.OnLockedLayer;
                answer = MezzanineDoorRules.Failed(pending.Request, locked ? MezzanineDoorRules.LockedLayerText : ex.Message, MezzanineWriter.Imported);
            }

            door?.AnswerMezzanineWrite(answer);
            try
            {
                document.Editor.WriteMessage("\nRackCad: " + answer.Message);
            }
            catch (System.Exception ex)
            {
                RackLog.Exception("RackMezzanineCommands.Write (línea de órdenes)", ex);
            }
        }

        // The checks are made on the drawing as it is NOW, and before asking the point: a cancelled point, or a refusal, writes nothing.
        private static MezzanineWritten Written(Document document, MezzanineWriteRequest request)
        {
            var catalog = LateralHeaderDrawService.LoadCatalog();
            var blocks = request.IsNew ? new List<(ObjectId BlockId, RackEmbedDocument Embed)>() : RackCommandSupport.FindRackBlocks(document, request.RackId);
            var plan = request.IsNew
                ? MezzanineDoorRules.PlanNew(request, RackNewRackName.Resolve(document, RackSystemKind.Mezzanine, request.Rack.Name?.Trim()), catalog)
                : MezzanineDoorRules.PlanUpdate(request, blocks.Select(block => block.Embed).ToList(), catalog);
            if (!plan.CanWrite) return MezzanineDoorRules.Refused(request, plan.Reason);

            // I-05: the mezzanine is in inches and nothing converts it.
            var units = RackUnitsGuard.WarnIfNotInches(document) ? MezzanineDoorRules.UnitsText : null;
            var point = Point3d.Origin;
            if (plan.Insert.Count > 0)
            {
                var answer = document.Editor.GetPoint(new PromptPointOptions(MezzanineDoorRules.PointPromptOf(plan.Insert)) { AllowNone = false });
                if (answer.Status != PromptStatus.OK) return MezzanineDoorRules.Cancelled(request);
                point = answer.Value.TransformBy(document.Editor.CurrentUserCoordinateSystem); // the point is asked in the UCS and the blocks go in the world
            }

            var rackId = request.IsNew ? Guid.NewGuid().ToString() : blocks[0].Embed.Id;
            var notes = MezzanineWriter.Write(document, rackId, plan, blocks, point);
            return MezzanineDoorRules.Done(request, rackId, plan, notes.Append(units).ToArray());
        }
    }
}
