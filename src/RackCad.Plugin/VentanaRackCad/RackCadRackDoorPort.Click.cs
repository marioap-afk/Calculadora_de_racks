using System;
using RackCad.Application.Diagnostics;
using RackCad.Application.VentanaRackCad;
using AcApplication = Autodesk.AutoCAD.ApplicationServices.Application;
using AcDocument = Autodesk.AutoCAD.ApplicationServices.Document;

namespace RackCad.Plugin.VentanaRackCad
{
    /// <summary>
    /// I-95 (G5): the read of the editor a click in the drawing opens. The window asks for it as always; the door keeps the request
    /// (<see cref="CollectInlineReads"/>) and runs the method of its read command at the next Idle with the drawing at rest, so no command starts
    /// and the selection of the user stays. This file holds no AutoCAD transaction and no lock: the read takes its own, as in its command.
    /// </summary>
    public sealed partial class RackCadRackDoorPort : IRackCadClickPort
    {
        public void ReadWithoutCommand(Action ask, Action answered)
        {
            if (ask == null) throw new ArgumentNullException(nameof(ask));
            var document = AcApplication.DocumentManager.MdiActiveDocument;
            if (document == null || _inlineReads != null || !IsAtRest(document))
            {
                ask(); // the door answers why not, as to any request
                return;
            }

            var reads = CollectInlineReads(document, ask);
            if (reads.Count == 0) return;

            EventHandler onIdle = null;
            onIdle = (_, _) =>
            {
                try
                {
                    // A command that started meanwhile ends first. In another drawing the read answers that it is not the one of the rack.
                    var active = AcApplication.DocumentManager.MdiActiveDocument;
                    if (active == null || !IsAtRest(active)) return;
                    AcApplication.Idle -= onIdle;
                    foreach (var read in reads) RackCadWindowShortcuts.RunReadWithoutCommand(read);
                    Raise(() => answered?.Invoke());
                }
                catch (System.Exception ex)
                {
                    AcApplication.Idle -= onIdle;
                    RackLog.Exception("RackCadRackDoorPort.ReadWithoutCommand", ex);
                }
            };
            AcApplication.Idle += onIdle;
        }

        private static bool IsAtRest(AcDocument document) => string.IsNullOrEmpty(document.CommandInProgress) && document.Editor.IsQuiescent;
    }
}
