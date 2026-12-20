using System;
using System.Collections.Generic;
using Autodesk.AutoCAD.ApplicationServices;
using Autodesk.AutoCAD.DatabaseServices;
using RackCad.Application.Renaming;
using RackCad.Plugin.Drawing;
using RackCad.Plugin.KindHandlers;
using RackCad.Plugin.VentanaRackCad;

namespace RackCad.Plugin.Renaming
{
    /// <summary>
    /// The two moments in which RACKRENOMBRAR opens the drawing (I-81 §2.8): to read a selection, writing nothing, and to apply a plan that was
    /// approved, in ONE transaction that is confirmed only when everything was written and read back. Anything else leaves the drawing as it was.
    /// </summary>
    internal static class RackRenameExecutor
    {
        /// <param name="before">What was already in the table, for «Agregar…».</param>
        internal static (RackRenameSelection Selection, RackRenameReading Reading) ReadSelection(
            Document document, IReadOnlyList<ObjectId> picked, RackRenameTurns turns, RackRenameSelection before)
        {
            var read = Reader();
            return InDocumentTransaction.Run(document, transaction =>
            {
                var drawing = new RackRenameDrawing(document, transaction, Array.Empty<string>());
                var selection = before.With(RackRenameSelection.Of(drawing.Picked(picked), turns));
                return (selection, read(drawing.Read(selection.RackIds, selection.ReferenceKeys), selection.RackIds));
            });
        }

        /// <param name="wrap">Only for the technical validation: what goes between the plan and the drawing, to make a write fail inside AutoCAD.</param>
        internal static RackRenameOutcome Apply(
            Document document, RackRenamePlan approved, IReadOnlyList<string> referenceKeys, Func<IRackRenameDrawing, IRackRenameDrawing> wrap = null)
        {
            var read = Reader();
            using (document.LockDocument())
            using (var transaction = document.Database.TransactionManager.StartTransaction())
            {
                IRackRenameDrawing drawing = new RackRenameDrawing(document, transaction, referenceKeys);
                var outcome = RackRenameRun.Apply(wrap == null ? drawing : wrap(drawing), approved, rackIds => RackCadRackDoorPort.UnwrittenOf(document, rackIds), read);
                if (outcome.Kind == RackRenameOutcomeKind.Written) transaction.Commit();
                return outcome;
            }
        }

        private static Func<RackRenameSnapshot, IReadOnlyCollection<string>, RackRenameReading> Reader()
        {
            var catalog = LateralHeaderDrawService.LoadCatalog();
            return (snapshot, rackIds) => RackRenameReading.Of(
                snapshot, rackIds, catalog, kind => KindHandlerRegistry.Default.TryGetIgnoreCase(kind, out var handler) ? handler.BomLabel : null);
        }
    }
}
