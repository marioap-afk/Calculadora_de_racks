using System.Collections.Generic;
using Autodesk.AutoCAD.Runtime;
using RackCad.Application.Diagnostics;
using RackCad.Application.ProjectVariables;
using RackCad.Application.VentanaRackCad;
using AcApplication = Autodesk.AutoCAD.ApplicationServices.Application;

namespace RackCad.Plugin.VentanaRackCad
{
    /// <summary>
    /// The two commands of the page «Variables» of the RackCad window (I-64 A-14, cuarta tanda, va). The page starts them; each takes the
    /// request that waits in the door (<see cref="RackCadRackDoorPort"/>) and answers with its number; without a request, or for another
    /// drawing, it does nothing.
    /// <list type="bullet">
    /// <item><b>RACKVARIABLESLEER</b> only reads (no undo marker, no history): the register and the sweep of the racks, as RACKVARIABLES reads
    /// them in one transaction (<see cref="RackSelectivoCommands.ReadProjectVariables"/>), and the custom properties of the project.</item>
    /// <item><b>RACKVARIABLESAPLICAR</b> reads all of it AGAIN, plans the whole draft purely (<see cref="VariablesDoorRules.PlanWrite"/>: the
    /// register and the project collection must be the ones the page read) and writes it: the register and every rack that changes in ONE
    /// execution of <see cref="ProjectVariableMutationExecutor"/>, then the project collection. It is one command, so one «U» undoes it all
    /// (VA-02).</item>
    /// </list>
    /// </summary>
    public sealed class RackCadVariablesDoorCommands
    {
        private const string OtherDrawingText = "La orden corrió en otro dibujo que el de la página: no se hizo nada. Vuelve a ese dibujo e inténtalo de nuevo.";

        [CommandMethod("RACKVARIABLESLEER", CommandFlags.NoUndoMarker | CommandFlags.NoHistory)]
        public void ReadVariables()
        {
            var door = RackCadRackDoorPort.Current;
            var document = AcApplication.DocumentManager.MdiActiveDocument;
            if (document == null) return;

            var pending = RackCadRackDoorPort.TakePendingVariablesRead();
            if (pending == null)
            {
                document.Editor.WriteMessage("\nRACKVARIABLESLEER la usa la ventana RackCad: no hay ninguna lectura pendiente.");
                return;
            }

            try
            {
                if (pending.Document != RackCadRackDoorPort.KeyOf(document))
                {
                    door?.AnswerVariablesRead(VariablesDoorRead.Refused(pending.RequestId, OtherDrawingText));
                    return;
                }

                var registry = RackSelectivoCommands.ReadProjectVariables(document, out var entries);
                var properties = CustomPropertiesExecutor.ReadProject(document).Collection;
                var (register, linked) = DrawingTemplatesData.LinkedTemplates(document); // I-74 Lote 21: the templates that follow a variable use it too
                door?.AnswerVariablesRead(new VariablesDoorRead(pending.RequestId, true, registry, entries, properties, null)
                {
                    DimensionStyles = RackCommandSupport.ReadDimensionStyleNames(document), // I-74 Lote 18: the list «Estilo de cota»
                    Templates = linked,
                    TemplateRegister = register,
                });
            }
            catch (System.Exception ex)
            {
                RackLog.Exception("RackCadVariablesDoorCommands.ReadVariables", ex);
                door?.AnswerVariablesRead(VariablesDoorRead.Refused(pending.RequestId, "No se pudieron leer las variables: " + ex.Message));
            }
        }

        // I-74 Lote 21 (ADR-0066): a template of the drawing follows what the draft changes. The variables, the templates and the racks that use them
        // are one operation, all or none, with the composition of «Actualizar todo» and only the page «Variables» in it.
        private static VariablesDoorWritten WriteWithTemplates(Autodesk.AutoCAD.ApplicationServices.Document document, long requestId, VariablesDoorWrite write)
        {
            using (var units = new RackCadUpdateAllUnits(document, requestId, "Variables"))
            {
                return VariablesDoorRules.AnswerOfRun(requestId, UpdateAllRun.Execute(new UpdateAllWrite(requestId, write.Session,
                    new[] { new UpdateAllItem(UpdateAllSystem.Variables, null, "Variables", Variables: write) }), units));
            }
        }

        [CommandMethod("RACKVARIABLESAPLICAR")]
        public void WriteVariables()
        {
            var door = RackCadRackDoorPort.Current;
            var document = AcApplication.DocumentManager.MdiActiveDocument;
            if (document == null) return;

            var pending = RackCadRackDoorPort.TakePendingVariablesWrite();
            if (pending == null)
            {
                document.Editor.WriteMessage("\nRACKVARIABLESAPLICAR la usa la ventana RackCad: no hay ningún borrador pendiente de escribir.");
                return;
            }

            door?.Started(pending.RequestId);

            try
            {
                if (pending.Document != RackCadRackDoorPort.KeyOf(document))
                {
                    door?.AnswerVariablesWrite(new VariablesDoorWritten(pending.RequestId, false, OtherDrawingText));
                    return;
                }

                var write = pending.Write;
                var registry = RackSelectivoCommands.ReadProjectVariables(document, out var entries);
                var properties = CustomPropertiesExecutor.ReadProject(document).Collection;
                var products = RackCatalogLoader.Load();
                var templates = DrawingTemplatesData.ReadDrawing(document);
                var plan = VariablesDoorRules.PlanWrite(registry, entries, properties, write, templates.Register, templates.Racks, RackCommandSupport.LinkedContext(document, products));
                if (!plan.CanWrite)
                {
                    door?.AnswerVariablesWrite(new VariablesDoorWritten(pending.RequestId, false, plan.Reason));
                    return;
                }

                if (plan.FollowsTemplates)
                {
                    var followed = WriteWithTemplates(document, pending.RequestId, write);
                    document.Editor.WriteMessage("\nRackCad: " + followed.Message);
                    door?.AnswerVariablesWrite(followed);
                    return;
                }

                var variablesWritten = false;
                var views = 0;
                if (!plan.Variables.IsEmpty)
                {
                    var execution = ProjectVariableMutationExecutor.Execute(document, plan.Variables, products, templatesPlanned: true);
                    if (!execution.IsApplied)
                    {
                        door?.AnswerVariablesWrite(new VariablesDoorWritten(pending.RequestId, false,
                            VariablesDoorRules.NothingWritten(execution.Error)));
                        return;
                    }

                    variablesWritten = true;
                    views = execution.ViewsRedrawn;
                }

                // The second transaction (VA-S7), with its own try: the register and the racks may be confirmed already, and a failure
                // here is said apart from them, never as «No se pudo escribir» (correction 2 of the review).
                string propertiesError = null;
                if (plan.ProjectProperties != null)
                {
                    try
                    {
                        var projectWrite = CustomPropertiesExecutor.ExecuteProjectDraft(
                            document, VariablesDoorRules.PropertiesFingerprint(properties), plan.ProjectEntries, plan.Texts);
                        if (!projectWrite.IsWritten) propertiesError = string.IsNullOrWhiteSpace(projectWrite.Error) ? "no se pudieron escribir." : projectWrite.Error;
                    }
                    catch (System.Exception ex)
                    {
                        RackLog.Exception("RackCadVariablesDoorCommands.WriteVariables (propiedades del proyecto)", ex);
                        propertiesError = ex.Message;
                    }
                }

                var answer = VariablesDoorRules.AnswerForWrite(pending.RequestId, variablesWritten,
                    variablesWritten ? plan.RedrawnRackIds : new List<string>(), views, plan.ProjectProperties != null && propertiesError == null,
                    propertiesError, plan.Notices, variablesWritten && plan.ChangesRegistry, plan.Variables.PropertyMutations);
                document.Editor.WriteMessage("\nRackCad: " + answer.Message);
                door?.AnswerVariablesWrite(answer);
            }
            catch (System.Exception ex)
            {
                RackCommandSupport.Report(ex);
                door?.AnswerVariablesWrite(new VariablesDoorWritten(pending.RequestId, false, "No se pudo escribir: " + ex.Message));
            }
        }
    }
}
