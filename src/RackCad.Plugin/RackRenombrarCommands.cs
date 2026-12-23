using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using Autodesk.AutoCAD.ApplicationServices;
using Autodesk.AutoCAD.DatabaseServices;
using Autodesk.AutoCAD.EditorInput;
using Autodesk.AutoCAD.Geometry;
using Autodesk.AutoCAD.Runtime;
using RackCad.Application.Diagnostics;
using RackCad.Application.Renaming;
using RackCad.Plugin.Renaming;
using RackCad.Plugin.VentanaRackCad;
using RackCad.UI;
using AcApplication = Autodesk.AutoCAD.ApplicationServices.Application;

namespace RackCad.Plugin
{
    /// <summary>
    /// RACKRENOMBRAR: names many racks in sequence, in the order they are picked or along a direction (I-81, the ID80 of the Excel). It picks, shows
    /// the window and goes back to the drawing to pick again when the window asks; what each rack is called, and whether it may be, is decided in
    /// Application. Nothing is written until the user applies the plan the window shows.
    /// </summary>
    public sealed class RackRenombrarCommands
    {
        [CommandMethod("RACKRENOMBRAR", CommandFlags.Modal | CommandFlags.UsePickSet)]
        public void RackRenombrar()
        {
            try
            {
                var document = AcApplication.DocumentManager.MdiActiveDocument;
                if (document == null) return;

                var batch = new RackRenameBatch();
                var ucs = document.Editor.CurrentUserCoordinateSystem;
                if (!Pick(document, batch, isAddition: false, useImplied: true, ref ucs)) return;

                RackRenameOutcome applied = null;
                while (true)
                {
                    var window = new RackRenameWindow(batch, plan => applied = RackRenameExecutor.Apply(document, plan, ucs));
                    AcApplication.ShowModalWindow(window);
                    if (window.Asked == RackRenameAsked.Nothing) break;
                    if (window.Asked == RackRenameAsked.Locate)
                    {
                        Locate(document, batch, window.LocatedRackId, ucs);
                        continue;
                    }

                    Pick(document, batch, isAddition: window.Asked == RackRenameAsked.Add, useImplied: false, ref ucs);
                }

                if (applied?.Kind == RackRenameOutcomeKind.Written) ShowWritten(document, applied);
            }
            catch (System.Exception ex)
            {
                RackCommandSupport.Report(ex);
            }
        }

        /// <summary>Picks, reads once and gives it to the table. False when the user cancelled: then nothing changed.</summary>
        private static bool Pick(Document document, RackRenameBatch batch, bool isAddition, bool useImplied, ref Matrix3d ucs)
        {
            var before = isAddition ? batch.Selection : RackRenameSelection.Empty;
            var turns = new RackRenameTurns(before.NextTurn);
            if (!TryPick(document.Editor, turns, useImplied, out var picked)) return false;
            ucs = document.Editor.CurrentUserCoordinateSystem;
            var (selection, reading) = RackRenameExecutor.ReadSelection(document, picked, turns, before, ucs);
            batch.Show(selection, reading, RackCadRackDoorPort.UnwrittenOf(document, reading.WrittenIds), isAddition);
            return true;
        }

        /// <summary>
        /// «Localizar en el dibujo» (H200): the drawing shows that rack until the user goes back, and the table opens again as it was, on that line.
        /// Nothing is read into the table nor written: the batch keeps its selection, its options, its filters and the work the window has not written.
        /// </summary>
        private static void Locate(Document document, RackRenameBatch batch, string rackId, Matrix3d ucs)
        {
            string failure;
            try
            {
                var name = batch.Items.FirstOrDefault(item => string.Equals(item.Row.RackId, rackId, StringComparison.OrdinalIgnoreCase))?.Row.CurrentName;
                failure = RackRenameLocator.Locate(document, batch.Selection, rackId, name, ucs);
            }
            catch (System.Exception ex)
            {
                RackLog.Exception("RACKRENOMBRAR, localizar", ex);
                failure = "No se pudo localizar el rack en el dibujo. El detalle está en el registro de RackCad.";
            }

            batch.Located(rackId, failure);
        }

        // The set AutoCAD gives at the end has no order: the order is in what it says while the user picks (I-81 §2.5).
        private static bool TryPick(Editor editor, RackRenameTurns turns, bool useImplied, out IReadOnlyList<ObjectId> picked)
        {
            var implied = useImplied ? editor.SelectImplied() : null;
            editor.SetImpliedSelection(Array.Empty<ObjectId>());
            if (implied?.Status == PromptStatus.OK && implied.Value.Count > 0)
            {
                picked = implied.Value.GetObjectIds();
                return true;
            }

            void Added(object sender, SelectionAddedEventArgs e)
                => turns.Added(KeysOf(e.AddedObjects), isClick: e.AddedObjects.Count == 1 && e.AddedObjects[0]?.SelectionMethod == SelectionMethod.PickPoint);
            void Removed(object sender, SelectionRemovedEventArgs e) => turns.Removed(KeysOf(e.RemovedObjects));

            PromptSelectionResult result;
            editor.SelectionAdded += Added;
            editor.SelectionRemoved += Removed;
            try
            {
                result = editor.GetSelection(new PromptSelectionOptions { MessageForAdding = "\nSelecciona los racks que quieres renombrar, en orden: " });
            }
            finally
            {
                editor.SelectionAdded -= Added;
                editor.SelectionRemoved -= Removed;
            }

            picked = result.Status == PromptStatus.OK ? result.Value.GetObjectIds() : Array.Empty<ObjectId>();
            return result.Status != PromptStatus.Cancel;
        }

        private static IReadOnlyList<string> KeysOf(SelectionSet set)
            => set == null ? Array.Empty<string>() : set.Cast<SelectedObject>().Where(one => one != null).Select(one => RackRenameDrawing.KeyOf(one.ObjectId)).ToList();

        // The drawing already has the names: a failure here is said and undoes nothing (I-81 §2.8).
        private static void ShowWritten(Document document, RackRenameOutcome applied)
        {
            var names = applied.Plan.NewNames;
            document.Editor.WriteMessage("\nRackCad: " + (names.Count == 1 ? "un rack renombrado." : names.Count.ToString(CultureInfo.InvariantCulture) + " racks renombrados."));
            try
            {
                RackCadRackDoorPort.SayRenamed(document, names);
                if (applied.NeedsRegen) document.Editor.Regen(); // confirming has already drawn the views whose label changed
            }
            catch (System.Exception ex)
            {
                RackLog.Exception("RACKRENOMBRAR, después de escribir", ex);
                document.Editor.WriteMessage("\nRackCad: los nombres se escribieron, pero la pantalla no se pudo poner al día. Usa REGEN.");
            }
        }
    }
}
