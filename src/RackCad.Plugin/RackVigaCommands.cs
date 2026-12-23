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
using RackCad.Application.VentanaRackCad;
using RackCad.Domain.Systems.Shared;
using RackCad.Plugin.Drawing.SteelBeams;
using RackCad.Plugin.Systems.Shared;
using RackCad.Plugin.VentanaRackCad;
using AcApplication = Autodesk.AutoCAD.ApplicationServices.Application;

namespace RackCad.Plugin
{
    /// <summary>
    /// I-88 (ADR-0085): the commands of the page «Viga» of the RackCad window. <b>RACKVIGA</b> opens the page. <b>RACKVIGAABRIR</b> reads a beam of the drawing for the page, or only
    /// its templates. <b>RACKVIGAAPLICAR</b> redraws one in its place, or a template with every beam that follows it, and <b>RACKVIGAINSERTAR</b> inserts views, of a new beam or
    /// of the one opened. The three take the request that waits in the door (<see cref="RackCadRackDoorPort"/>) and answer it; without one, or for another drawing, they do
    /// nothing.
    /// </summary>
    public sealed class RackVigaCommands
    {
        [CommandMethod("RACKVIGA", RackCadWindowShortcuts.WindowFlags)]
        public void RackViga()
        {
            try
            {
                var document = AcApplication.DocumentManager.MdiActiveDocument;
                if (document != null) RackCadWindowShortcuts.Open(document, new RackCadShortcutAsk(RackCadShortcutTarget.SteelBeam, null, null));
            }
            catch (System.Exception ex)
            {
                RackCommandSupport.Report(ex);
            }
        }

        /// <summary>«Editar aquí» of a beam, RACKEDITAR on one (inside its command) and the templates of the page. It only reads.</summary>
        [CommandMethod("RACKVIGAABRIR", CommandFlags.NoUndoMarker | CommandFlags.NoHistory)]
        public void ReadBeam()
        {
            var document = AcApplication.DocumentManager.MdiActiveDocument;
            if (document == null) return;
            var door = RackCadRackDoorPort.Current;
            var pending = RackCadRackDoorPort.TakePendingSteelBeamRead();
            if (pending == null)
            {
                document.Editor.WriteMessage("\nRackCad: " + SteelBeamDoorTexts.NothingWaiting);
                return;
            }

            SteelBeamRead read;
            try
            {
                read = pending.Document == RackCadRackDoorPort.KeyOf(document)
                    ? SteelBeamDoorRules.AnswerForOpen(pending.RequestId, pending.RackId, DrawingOf(document, out _))
                    : SteelBeamRead.Refused(pending.RequestId, pending.RackId, null, SteelBeamDoorTexts.OtherDrawing);
            }
            catch (System.Exception ex)
            {
                RackLog.Exception("RackVigaCommands.ReadBeam", ex);
                read = SteelBeamRead.Refused(pending.RequestId, pending.RackId, null, ex.Message);
            }

            door?.AnswerSteelBeamRead(read);
        }

        [CommandMethod("RACKVIGAINSERTAR")]
        public void InsertBeam() => Write(inserts: true);

        [CommandMethod("RACKVIGAAPLICAR")]
        public void UpdateBeam() => Write(inserts: false);

        // Every view of a beam that is placed in the drawing, with its block, and the register of the templates, in one short read. A definition with no reference is a view that was
        // erased: it is not of the drawing.
        private static SteelBeamDrawing DrawingOf(Document document, out IReadOnlyList<(ObjectId BlockId, RackEmbedDocument Embed)> blocks)
        {
            using (document.LockDocument())
            using (var transaction = document.Database.TransactionManager.StartTransaction())
            {
                blocks = RackBlockFinder.ScanEnvelopes(transaction, document.Database, includeReferenceCount: true)
                    .Where(envelope => envelope.DirectReferenceCount > 0 && !string.IsNullOrWhiteSpace(envelope.Embed?.Id)).Select(envelope => (envelope.DefinitionId, envelope.Embed)).ToList();
                var register = DrawingTemplatesData.Read(transaction, document.Database);
                transaction.Commit();
                return new SteelBeamDrawing(blocks.Select(block => block.Embed).ToList(), register);
            }
        }

        private static void Write(bool inserts)
        {
            var document = AcApplication.DocumentManager.MdiActiveDocument;
            if (document == null) return;
            var door = RackCadRackDoorPort.Current;
            var pending = RackCadRackDoorPort.TakePendingSteelBeamWrite(inserts);
            if (pending == null)
            {
                document.Editor.WriteMessage("\nRackCad: " + SteelBeamDoorTexts.NothingWaiting);
                return;
            }

            // From here what runs is the write of the window, never a foreign change of the drawing.
            door?.Started(pending.Request.RequestId);
            SteelBeamWritten answer;
            try
            {
                answer = pending.Document == RackCadRackDoorPort.KeyOf(document) ? Written(document, pending.Request) : SteelBeamDoorTexts.Refused(pending.Request, SteelBeamDoorTexts.OtherDrawing);
            }
            catch (System.Exception ex)
            {
                // Before the commit: nothing changed. The answer says it once; only the log keeps the exception.
                RackLog.Exception("RackVigaCommands.Write", ex);
                var locked = ex is Autodesk.AutoCAD.Runtime.Exception autocad && autocad.ErrorStatus == ErrorStatus.OnLockedLayer;
                answer = SteelBeamDoorTexts.Failed(pending.Request, locked ? SteelBeamDoorTexts.LockedLayer : ex.Message);
            }

            door?.AnswerSteelBeamWrite(answer);
            try
            {
                document.Editor.WriteMessage("\nRackCad: " + answer.Message);
            }
            catch (System.Exception ex)
            {
                RackLog.Exception("RackVigaCommands.Write (línea de órdenes)", ex);
            }
        }

        // The checks are made on the drawing as it is NOW, and before asking a point: a cancelled point, or a refusal, writes nothing.
        private static SteelBeamWritten Written(Document document, SteelBeamWriteRequest request)
        {
            var load = StructuralSectionCatalogSource.TryLoad();
            if (!load.Loaded) return SteelBeamDoorTexts.Refused(request, load.PageText);
            if (SteelBeamDoorRules.RefusalOf(request, load.Catalog) is string refusal) return SteelBeamDoorTexts.Refused(request, refusal);

            var units = RackUnitsGuard.WarnIfNotInches(document) ? SteelBeamDoorTexts.Units : null; // I-05: the beam is in inches and nothing converts it
            var (point, angle) = (Point3d.Origin, 0.0);
            var insert = request.Beam == null ? 0 : SteelBeamDoorRules.ViewsOf(request).Count;
            if (insert > 0 && request.IsNew && request.ByTwoPoints)
            {
                if (!Ask(document, new PromptPointOptions(SteelBeamDoorTexts.FirstPointPrompt), out var first, out var firstWorld)) return SteelBeamDoorTexts.Cancelled(request);
                if (!Ask(document, new PromptPointOptions(SteelBeamDoorTexts.SecondPointPrompt) { BasePoint = first, UseBasePoint = true }, out _, out var secondWorld)) return SteelBeamDoorTexts.Cancelled(request);
                var (x, y, turned, length) = SteelBeamDoorRules.Between(firstWorld.X, firstWorld.Y, secondWorld.X, secondWorld.Y);
                (point, angle) = (new Point3d(x, y, firstWorld.Z), turned);
                request = request with { Beam = request.Beam with { Length = length } };
            }
            else if (insert > 0 && !Ask(document, new PromptPointOptions(SteelBeamDoorTexts.PointPrompt(SteelBeamDoorRules.ViewsOf(request))), out _, out point)) return SteelBeamDoorTexts.Cancelled(request);

            var plan = SteelBeamDoorRules.PlanWrite(request, request.IsNew && request.Beam != null ? RackNewRackName.Resolve(document, RackSystemKind.SteelBeam, request.Beam.Name?.Trim()) : null,
                DrawingOf(document, out var blocks), load.Catalog);
            if (!plan.CanWrite) return SteelBeamDoorTexts.Refused(request, plan.Reason);

            var rackId = request.Beam == null ? null : request.IsNew ? Guid.NewGuid().ToString() : request.RackId.Trim();
            var note = SteelBeamWriter.Write(document, rackId, plan, blocks, point, angle, load.Catalog);
            return SteelBeamDoorTexts.Done(request, rackId, plan, TemplatesNow(document), units, note);
        }

        // The drawing is already written: a read that fails here does not make the answer say that it was not.
        private static IReadOnlyList<SteelBeamTemplateEntry> TemplatesNow(Document document)
        {
            try
            {
                return SteelBeamDoorRules.TemplatesOf(DrawingOf(document, out _));
            }
            catch (System.Exception ex)
            {
                RackLog.Exception("RackVigaCommands.TemplatesNow", ex);
                return null;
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
