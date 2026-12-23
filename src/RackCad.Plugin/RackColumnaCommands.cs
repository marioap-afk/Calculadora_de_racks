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
using RackCad.Application.Systems.SteelColumns;
using RackCad.Application.VentanaRackCad;
using RackCad.Domain.Systems.Shared;
using RackCad.Domain.Systems.SteelBeams;
using RackCad.Plugin.Drawing.SteelColumns;
using RackCad.Plugin.Systems.Shared;
using RackCad.Plugin.VentanaRackCad;
using AcApplication = Autodesk.AutoCAD.ApplicationServices.Application;

namespace RackCad.Plugin
{
    /// <summary>
    /// I-88 (ADR-0086): the commands of the page «Columna» of the RackCad window. <b>RACKCOLUMNA</b> opens the page. <b>RACKCOLUMNAABRIR</b> reads a column of the drawing for the page, or only
    /// its templates. <b>RACKCOLUMNAAPLICAR</b> redraws one in its place, or a template with every column that follows it, and <b>RACKCOLUMNAINSERTAR</b> inserts views, of a new column or
    /// of the one opened. The three take the request that waits in the door (<see cref="RackCadRackDoorPort"/>) and answer it; without one, or for another drawing, they do
    /// nothing.
    /// </summary>
    public sealed class RackColumnaCommands
    {
        [CommandMethod("RACKCOLUMNA", RackCadWindowShortcuts.WindowFlags)]
        public void RackColumna()
        {
            try
            {
                var document = AcApplication.DocumentManager.MdiActiveDocument;
                if (document != null) RackCadWindowShortcuts.Open(document, new RackCadShortcutAsk(RackCadShortcutTarget.SteelColumn, null, null));
            }
            catch (System.Exception ex)
            {
                RackCommandSupport.Report(ex);
            }
        }

        /// <summary>«Editar aquí» of a column, RACKEDITAR on one (inside its command) and the templates of the page. It only reads.</summary>
        [CommandMethod("RACKCOLUMNAABRIR", CommandFlags.NoUndoMarker | CommandFlags.NoHistory)]
        public void ReadColumn()
        {
            var document = AcApplication.DocumentManager.MdiActiveDocument;
            if (document == null) return;
            var door = RackCadRackDoorPort.Current;
            var pending = RackCadRackDoorPort.TakePendingSteelColumnRead();
            if (pending == null)
            {
                document.Editor.WriteMessage("\nRackCad: " + SteelColumnDoorTexts.NothingWaiting);
                return;
            }

            SteelColumnRead read;
            try
            {
                read = pending.Document == RackCadRackDoorPort.KeyOf(document)
                    ? SteelColumnDoorRules.AnswerForOpen(pending.RequestId, pending.RackId, DrawingOf(document, out _))
                    : SteelColumnRead.Refused(pending.RequestId, pending.RackId, null, SteelColumnDoorTexts.OtherDrawing);
            }
            catch (System.Exception ex)
            {
                RackLog.Exception("RackColumnaCommands.ReadColumn", ex);
                read = SteelColumnRead.Refused(pending.RequestId, pending.RackId, null, ex.Message);
            }

            door?.AnswerSteelColumnRead(read);
        }

        [CommandMethod("RACKCOLUMNAINSERTAR")]
        public void InsertColumn() => Write(inserts: true);

        [CommandMethod("RACKCOLUMNAAPLICAR")]
        public void UpdateColumn() => Write(inserts: false);

        // Every view of a column that is placed in the drawing, with its block, and the register of the templates, in one short read. A definition with no reference is a view that was
        // erased: it is not of the drawing.
        private static SteelColumnDrawing DrawingOf(Document document, out IReadOnlyList<(ObjectId BlockId, RackEmbedDocument Embed)> blocks)
        {
            using (document.LockDocument())
            using (var transaction = document.Database.TransactionManager.StartTransaction())
            {
                blocks = RackBlockFinder.ScanEnvelopes(transaction, document.Database, includeReferenceCount: true)
                    .Where(envelope => envelope.DirectReferenceCount > 0 && !string.IsNullOrWhiteSpace(envelope.Embed?.Id)).Select(envelope => (envelope.DefinitionId, envelope.Embed)).ToList();
                var register = DrawingTemplatesData.Read(transaction, document.Database);
                transaction.Commit();
                return new SteelColumnDrawing(blocks.Select(block => block.Embed).ToList(), register);
            }
        }

        private static void Write(bool inserts)
        {
            var document = AcApplication.DocumentManager.MdiActiveDocument;
            if (document == null) return;
            var door = RackCadRackDoorPort.Current;
            var pending = RackCadRackDoorPort.TakePendingSteelColumnWrite(inserts);
            if (pending == null)
            {
                document.Editor.WriteMessage("\nRackCad: " + SteelColumnDoorTexts.NothingWaiting);
                return;
            }

            // From here what runs is the write of the window, never a foreign change of the drawing.
            door?.Started(pending.Request.RequestId);
            SteelColumnWritten answer;
            try
            {
                answer = pending.Document == RackCadRackDoorPort.KeyOf(document) ? Written(document, pending.Request) : SteelColumnDoorTexts.Refused(pending.Request, SteelColumnDoorTexts.OtherDrawing);
            }
            catch (System.Exception ex)
            {
                // Before the commit: nothing changed. The answer says it once; only the log keeps the exception.
                RackLog.Exception("RackColumnaCommands.Write", ex);
                var locked = ex is Autodesk.AutoCAD.Runtime.Exception autocad && autocad.ErrorStatus == ErrorStatus.OnLockedLayer;
                answer = SteelColumnDoorTexts.Failed(pending.Request, locked ? SteelColumnDoorTexts.LockedLayer : ex.Message);
            }

            door?.AnswerSteelColumnWrite(answer);
            try
            {
                document.Editor.WriteMessage("\nRackCad: " + answer.Message);
            }
            catch (System.Exception ex)
            {
                RackLog.Exception("RackColumnaCommands.Write (línea de órdenes)", ex);
            }
        }

        // The checks are made on the drawing as it is NOW, and before asking a point: a cancelled point, or a refusal, writes nothing.
        private static SteelColumnWritten Written(Document document, SteelColumnWriteRequest request)
        {
            var load = StructuralSectionCatalogSource.TryLoad();
            if (!load.Loaded) return SteelColumnDoorTexts.Refused(request, load.PageText);
            if (SteelColumnDoorRules.RefusalOf(request, load.Catalog) is string refusal) return SteelColumnDoorTexts.Refused(request, refusal);

            var units = RackUnitsGuard.WarnIfNotInches(document) ? SteelColumnDoorTexts.Units : null; // I-05: the column is in inches and nothing converts it
            var point = Point3d.Origin;
            if (request.Column != null && SteelColumnDoorRules.ViewsOf(request).Count > 0 && !Ask(document, SteelColumnDoorTexts.PointPrompt(SteelColumnDoorRules.ViewsOf(request)), out point)) return SteelColumnDoorTexts.Cancelled(request);

            var plan = SteelColumnDoorRules.PlanWrite(request, request.IsNew && request.Column != null ? RackNewRackName.Resolve(document, RackSystemKind.SteelColumn, request.Column.Name?.Trim()) : null,
                DrawingOf(document, out var blocks), load.Catalog);
            if (!plan.CanWrite) return SteelColumnDoorTexts.Refused(request, plan.Reason);

            var rackId = request.Column == null ? null : request.IsNew ? Guid.NewGuid().ToString() : request.RackId.Trim();
            var note = SteelColumnWriter.Write(document, rackId, plan, blocks, point, load.Catalog);
            var (templates, beams) = TemplatesNow(document);
            return SteelColumnDoorTexts.Done(request, rackId, plan, templates, units, note) with { Beams = beams };
        }

        // The drawing is already written: a read that fails here does not make the answer say that it was not.
        private static (IReadOnlyList<SteelColumnTemplateEntry> Columns, IReadOnlyList<SteelBeamTemplate> Beams) TemplatesNow(Document document)
        {
            try
            {
                var drawing = DrawingOf(document, out _);
                return (SteelColumnDoorRules.TemplatesOf(drawing), SteelColumnDoorRules.BeamsOf(drawing));
            }
            catch (System.Exception ex)
            {
                RackLog.Exception("RackColumnaCommands.TemplatesNow", ex);
                return (null, null);
            }
        }

        // A point in the world, where the blocks go, from the one that was picked in the UCS.
        private static bool Ask(Document document, string prompt, out Point3d world)
        {
            var answer = document.Editor.GetPoint(new PromptPointOptions(prompt) { AllowNone = false });
            world = answer.Status == PromptStatus.OK ? answer.Value.TransformBy(document.Editor.CurrentUserCoordinateSystem) : Point3d.Origin;
            return answer.Status == PromptStatus.OK;
        }
    }
}
