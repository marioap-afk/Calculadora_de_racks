using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using Autodesk.AutoCAD.ApplicationServices;
using Autodesk.AutoCAD.DatabaseServices;
using Autodesk.AutoCAD.Runtime;
using RackCad.Application.VentanaRackCad;
using RackCad.Plugin.Systems.Shared;
using RackCad.Plugin.VentanaRackCad;
using AcApplication = Autodesk.AutoCAD.ApplicationServices.Application;

namespace RackCad.Plugin
{
    /// <summary>
    /// I-95: <b>RACKIDENTIDADRECUPERAR</b> gives an identity to the block of an old version the user chose in the RackCad window
    /// (<see cref="RackIdentityRecovery"/> decides). One transaction, one «U», one definition; no geometry is touched. Without a request, or for a
    /// request of another drawing, it writes nothing.
    /// </summary>
    public sealed class RackIdentidadCommands
    {
        [CommandMethod("RACKIDENTIDADRECUPERAR")]
        public void RackIdentidadRecuperar()
        {
            var door = RackCadRackDoorPort.Current;
            var document = AcApplication.DocumentManager.MdiActiveDocument;
            if (document == null) return;

            var pending = RackCadRackDoorPort.TakePendingIdentity();
            if (pending == null)
            {
                document.Editor.WriteMessage("\nRACKIDENTIDADRECUPERAR la usa la ventana RackCad: selecciona un bloque sin identidad y pulsa «Recuperar».");
                return;
            }

            var request = pending.Request;
            door?.Started(request.RequestId);
            if (pending.Document != RackCadRackDoorPort.KeyOf(document))
            {
                door?.AnswerIdentity(new RackIdentityAnswer(request.RequestId, null, false, RackIdentityRecovery.OtherDrawingText));
                return;
            }

            RackIdentityAnswer answer;
            try
            {
                var plan = Recover(document, request);
                answer = new RackIdentityAnswer(request.RequestId, plan.RackId, plan.NeedsConfirmation, plan.Text);
            }
            catch (System.Exception ex)
            {
                RackCommandSupport.Report(ex);
                answer = new RackIdentityAnswer(request.RequestId, null, false, "No se pudo recuperar la identidad: " + ex.Message + " No se escribió nada.");
            }

            door?.AnswerIdentity(answer);
        }

        // The drawing is read again here: what was selected may have changed since the click.
        private static RackIdentityPlan Recover(Document document, RackIdentityRequest request)
        {
            using (document.LockDocument())
            using (var transaction = document.Database.TransactionManager.StartTransaction())
            {
                var scans = RackBlockFinder.ScanPayloads(transaction, document.Database, new List<string>());
                var plan = RackIdentityRecovery.Decide(request.View,
                    scans.Select(scan => new RackIdentityDefinition(scan.DefinitionId.Handle.ToString(), scan.Payload, scan.HoldsOtherData)).ToList(), request.Confirmed,
                    anonymous: IsAnonymous(transaction, document.Database, request.View));
                if (!plan.Writes) return plan;

                var chosen = scans.First(scan => string.Equals(scan.DefinitionId.Handle.ToString(), request.View, System.StringComparison.OrdinalIgnoreCase));
                RackBlockData.Write(transaction, chosen.DefinitionId, plan.Payload);
                transaction.Commit();
                return plan;
            }
        }

        // The scan leaves the anonymous definitions out, as every other of RackCad: this only tells that from a block that is no longer there.
        private static bool IsAnonymous(Transaction transaction, Database database, string view)
            => long.TryParse(view, NumberStyles.HexNumber, CultureInfo.InvariantCulture, out var handle)
               && database.TryGetObjectId(new Handle(handle), out var id) && !id.IsNull && !id.IsErased
               && transaction.GetObject(id, OpenMode.ForRead) is BlockTableRecord { IsAnonymous: true, IsLayout: false, IsFromExternalReference: false, IsDependent: false };
    }
}
