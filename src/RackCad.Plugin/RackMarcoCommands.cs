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
using RackCad.Application.StructuralSections;
using RackCad.Application.Systems.SteelBeams;
using RackCad.Application.Systems.SteelColumns;
using RackCad.Application.Systems.SteelFrames;
using RackCad.Application.VentanaRackCad;
using RackCad.Domain.Systems.Shared;
using RackCad.Plugin.Drawing.SteelFrames;
using RackCad.Plugin.Systems.Shared;
using RackCad.Plugin.VentanaRackCad;
using AcApplication = Autodesk.AutoCAD.ApplicationServices.Application;

namespace RackCad.Plugin
{
    /// <summary>
    /// I-88 (ADR-0087): the commands of the page «Marco rígido» of the RackCad window. <b>RACKMARCO</b> opens the page. <b>RACKMARCOABRIR</b> reads a frame of the drawing for the page, or only
    /// its templates. <b>RACKMARCOAPLICAR</b> redraws one in its place, or a template with every frame that follows it, and <b>RACKMARCOINSERTAR</b> inserts views, of a new frame or
    /// of the one opened. The three take the request that waits in the door (<see cref="RackCadRackDoorPort"/>) and answer it; without one, or for another drawing, they do
    /// nothing.
    /// </summary>
    public sealed class RackMarcoCommands
    {
        [CommandMethod("RACKMARCO", RackCadWindowShortcuts.WindowFlags)]
        public void RackMarco()
        {
            try
            {
                var document = AcApplication.DocumentManager.MdiActiveDocument;
                if (document != null) RackCadWindowShortcuts.Open(document, new RackCadShortcutAsk(RackCadShortcutTarget.SteelFrame, null, null));
            }
            catch (System.Exception ex)
            {
                RackCommandSupport.Report(ex);
            }
        }

        /// <summary>«Editar aquí» of a frame, RACKEDITAR on one (inside its command) and the templates of the page. It only reads.</summary>
        [CommandMethod("RACKMARCOABRIR", CommandFlags.NoUndoMarker | CommandFlags.NoHistory)]
        public void ReadFrame()
        {
            var document = AcApplication.DocumentManager.MdiActiveDocument;
            if (document == null) return;
            var door = RackCadRackDoorPort.Current;
            var pending = RackCadRackDoorPort.TakePendingSteelFrameRead();
            if (pending == null)
            {
                document.Editor.WriteMessage("\nRackCad: " + SteelFrameDoorTexts.NothingWaiting);
                return;
            }

            SteelFrameRead read;
            try
            {
                read = pending.Document == RackCadRackDoorPort.KeyOf(document)
                    ? SteelFrameDoorRules.AnswerForOpen(pending.RequestId, pending.RackId, DrawingOf(document, out _))
                    : SteelFrameRead.Refused(pending.RequestId, pending.RackId, null, SteelFrameDoorTexts.OtherDrawing);
            }
            catch (System.Exception ex)
            {
                RackLog.Exception("RackMarcoCommands.ReadFrame", ex);
                read = SteelFrameRead.Refused(pending.RequestId, pending.RackId, null, ex.Message);
            }

            door?.AnswerSteelFrameRead(read);
        }

        [CommandMethod("RACKMARCOINSERTAR")]
        public void InsertFrame() => Write(inserts: true);

        [CommandMethod("RACKMARCOAPLICAR")]
        public void UpdateFrame() => Write(inserts: false);

        // Every view of a frame that is placed in the drawing, with its block, and the register of the templates, in one short read. A definition with no reference is a view that was
        // erased: it is not of the drawing.
        private static SteelFrameDrawing DrawingOf(Document document, out IReadOnlyList<(ObjectId BlockId, RackEmbedDocument Embed)> blocks)
        {
            using (document.LockDocument())
            using (var transaction = document.Database.TransactionManager.StartTransaction())
            {
                blocks = RackBlockFinder.ScanEnvelopes(transaction, document.Database, includeReferenceCount: true)
                    .Where(envelope => envelope.DirectReferenceCount > 0 && !string.IsNullOrWhiteSpace(envelope.Embed?.Id)).Select(envelope => (envelope.DefinitionId, envelope.Embed)).ToList();
                var register = DrawingTemplatesData.Read(transaction, document.Database);
                transaction.Commit();
                return new SteelFrameDrawing(blocks.Select(block => block.Embed).ToList(), register);
            }
        }

        private static void Write(bool inserts)
        {
            var document = AcApplication.DocumentManager.MdiActiveDocument;
            if (document == null) return;
            var door = RackCadRackDoorPort.Current;
            var pending = RackCadRackDoorPort.TakePendingSteelFrameWrite(inserts);
            if (pending == null)
            {
                document.Editor.WriteMessage("\nRackCad: " + SteelFrameDoorTexts.NothingWaiting);
                return;
            }

            // From here what runs is the write of the window, never a foreign change of the drawing.
            door?.Started(pending.Request.RequestId);
            SteelFrameWritten answer;
            try
            {
                answer = pending.Document == RackCadRackDoorPort.KeyOf(document) ? Written(document, pending.Request) : SteelFrameDoorTexts.Refused(pending.Request, SteelFrameDoorTexts.OtherDrawing);
            }
            catch (System.Exception ex)
            {
                // Before the commit: nothing changed. The answer says it once; only the log keeps the exception.
                RackLog.Exception("RackMarcoCommands.Write", ex);
                var locked = ex is Autodesk.AutoCAD.Runtime.Exception autocad && autocad.ErrorStatus == ErrorStatus.OnLockedLayer;
                answer = SteelFrameDoorTexts.Failed(pending.Request, locked ? SteelFrameDoorTexts.LockedLayer : ex.Message);
            }

            door?.AnswerSteelFrameWrite(answer);
            try
            {
                document.Editor.WriteMessage("\nRackCad: " + answer.Message);
            }
            catch (System.Exception ex)
            {
                RackLog.Exception("RackMarcoCommands.Write (línea de órdenes)", ex);
            }
        }

        // The checks are made on the drawing as it is NOW, and before asking a point: a cancelled point, or a refusal, writes nothing.
        private static SteelFrameWritten Written(Document document, SteelFrameWriteRequest request)
        {
            var load = StructuralSectionCatalogSource.TryLoad();
            if (!load.Loaded) return SteelFrameDoorTexts.Refused(request, load.PageText);
            if (SteelFrameDoorRules.RefusalOf(request, load.Catalog) is string refusal) return SteelFrameDoorTexts.Refused(request, refusal);

            var units = RackUnitsGuard.WarnIfNotInches(document) ? SteelFrameDoorTexts.Units : null; // I-05: the frame is in inches and nothing converts it
            var (point, angle) = (Point3d.Origin, 0.0);
            var insert = request.Frame == null ? 0 : SteelFrameDoorRules.ViewsOf(request).Count;
            if (insert > 0 && request.IsNew && request.ByTwoPoints)
            {
                var mode = request.Frame.SpanMode;
                if (!Ask(document, new PromptPointOptions(SteelFrameDoorTexts.FirstPointPrompt(mode)), out var first, out var firstWorld)) return SteelFrameDoorTexts.Cancelled(request);
                if (!Ask(document, new PromptPointOptions(SteelFrameDoorTexts.SecondPointPrompt(mode)) { BasePoint = first, UseBasePoint = true }, out _, out var secondWorld)) return SteelFrameDoorTexts.Cancelled(request);
                var (x, y, turned, frame) = SteelFrameDoorRules.Between(request.Frame, load.Catalog, firstWorld.X, firstWorld.Y, secondWorld.X, secondWorld.Y);
                (point, angle) = (new Point3d(x, y, firstWorld.Z), turned);
                request = request with { Frame = frame };
            }
            else if (insert > 0 && !Ask(document, new PromptPointOptions(SteelFrameDoorTexts.PointPrompt(SteelFrameDoorRules.ViewsOf(request))), out _, out point)) return SteelFrameDoorTexts.Cancelled(request);

            var plan = SteelFrameDoorRules.PlanWrite(request, request.IsNew && request.Frame != null ? RackNewRackName.Resolve(document, RackSystemKind.SteelFrame, request.Frame.Name?.Trim()) : null,
                DrawingOf(document, out var blocks), load.Catalog);
            if (!plan.CanWrite) return SteelFrameDoorTexts.Refused(request, plan.Reason);

            var rackId = request.Frame == null ? null : request.IsNew ? Guid.NewGuid().ToString() : request.RackId.Trim();
            var note = SteelFrameWriter.Write(document, rackId, plan, blocks, point, angle, load.Catalog);
            var (templates, columns, beams) = TemplatesNow(document);
            return SteelFrameDoorTexts.Done(request, rackId, plan, templates, units, note) with { Columns = columns, Beams = beams };
        }

        // The drawing is already written: a read that fails here does not make the answer say that it was not.
        private static (IReadOnlyList<SteelFrameTemplateEntry> Frames, IReadOnlyList<SteelColumnTemplateEntry> Columns, IReadOnlyList<SteelBeamTemplateEntry> Beams) TemplatesNow(Document document)
        {
            try
            {
                var drawing = DrawingOf(document, out _);
                return (SteelFrameDoorRules.TemplatesOf(drawing), SteelFrameDoorRules.ColumnsOf(drawing), SteelFrameDoorRules.BeamsOf(drawing));
            }
            catch (System.Exception ex)
            {
                RackLog.Exception("RackMarcoCommands.TemplatesNow", ex);
                return (null, null, null);
            }
        }

        // A point, as it was picked, in the UCS, and in the world, where the blocks go.
        private static bool Ask(Document document, PromptPointOptions options, out Point3d picked, out Point3d world)
        {
            options.AllowNone = false;
            var answer = document.Editor.GetPoint(options);
            picked = answer.Value;
            world = answer.Status == PromptStatus.OK ? picked.TransformBy(document.Editor.CurrentUserCoordinateSystem) : Point3d.Origin;
            return answer.Status == PromptStatus.OK;
        }
    }
}
