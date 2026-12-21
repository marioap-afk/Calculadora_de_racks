using System;
using Autodesk.AutoCAD.ApplicationServices;
using Autodesk.AutoCAD.Runtime;
using RackCad.Application.Diagnostics;
using RackCad.Application.Performance;
using RackCad.Application.VentanaRackCad;
using RackCad.Plugin.Performance;
using RackCad.Plugin.VentanaRackCad;
using AcApplication = Autodesk.AutoCAD.ApplicationServices.Application;

namespace RackCad.Plugin
{
    /// <summary>
    /// «Rendimiento» of the drawing (I-82, ID85 and the first delivery of ID82). RACKRENDIMIENTO analyses and changes nothing; RACKALIGERAR, with
    /// the choice the user confirmed in the page «Rendimiento» of the RackCad window, checks it again against the drawing and erases those block
    /// definitions with no references in ONE transaction (one «U»). Typed by hand, RACKALIGERAR only analyses and says where to choose. Neither
    /// saves the drawing, nor runs PURGE, AUDIT or OVERKILL, nor changes a setting.
    /// </summary>
    public sealed class RackAligerarCommands
    {
        [CommandMethod("RACKRENDIMIENTO", CommandFlags.Modal | CommandFlags.NoUndoMarker)]
        public void Analyze()
        {
            try
            {
                var document = AcApplication.DocumentManager.MdiActiveDocument;
                if (document == null) return;
                ShowWindow();
                var report = DrawingPerformanceReader.Analyze(document);
                Write(document, report);
                RackCadRackDoorPort.SayPerformance(RackCadPerformanceShown.Of(RackCadRackDoorPort.NextAnalysis(document), report));
            }
            catch (System.Exception ex)
            {
                RackCommandSupport.Report(ex);
            }
        }

        [CommandMethod("RACKALIGERAR", CommandFlags.Modal)]
        public void Lighten()
        {
            try
            {
                var document = AcApplication.DocumentManager.MdiActiveDocument;
                if (document == null) return;
                var pending = RackCadRackDoorPort.TakePendingLighten();
                if (pending == null)
                {
                    ShowWindow();
                    var report = DrawingPerformanceReader.Analyze(document);
                    Write(document, report);
                    document.Editor.WriteMessage("\nRackCad: " + RackCadPerformanceCommands.ChooseText);
                    RackCadRackDoorPort.SayPerformance(RackCadPerformanceShown.Of(
                        RackCadRackDoorPort.NextAnalysis(document), report, RackCadPerformanceCommands.ChooseText));
                    return;
                }

                var refusal = RackCadPerformanceCommands.RefusalWhenRun(
                    pending.Document == RackCadRackDoorPort.KeyOf(document),
                    RackCadRackDoorPort.IsLastAnalysis(document, pending.Request.AnalysisId));
                if (refusal != null)
                {
                    Refuse(document, refusal);
                    return;
                }

                var outcome = DrawingLightenExecutor.Apply(document, pending.Request.Choices);
                document.Editor.WriteMessage("\nRackCad: " + outcome.Message);
                var shownReport = outcome.After ?? outcome.Before ?? DrawingPerformanceReader.Analyze(document);
                RackCadRackDoorPort.SayPerformance(RackCadPerformanceShown.Of(
                    RackCadRackDoorPort.NextAnalysis(document),
                    shownReport,
                    outcome.Message,
                    failed: outcome.Kind != DrawingLightenOutcomeKind.Written,
                    before: outcome.Kind == DrawingLightenOutcomeKind.Written ? outcome.Before : null));
            }
            catch (System.Exception ex)
            {
                RackCommandSupport.Report(ex);
            }
        }

        // Nothing was erased: the page gets a fresh analysis with the reason, so the user chooses again on the drawing as it is.
        private static void Refuse(Document document, string refusal)
        {
            document.Editor.WriteMessage("\nRackCad: " + refusal);
            var report = DrawingPerformanceReader.Analyze(document);
            RackCadRackDoorPort.SayPerformance(RackCadPerformanceShown.Of(RackCadRackDoorPort.NextAnalysis(document), report, refusal, failed: true));
        }

        private static void Write(Document document, DrawingPerformanceReport report)
        {
            var editor = document.Editor;
            editor.WriteMessage("\nRackCad, rendimiento del dibujo:");
            foreach (var line in DrawingPerformanceText.Lines(report)) editor.WriteMessage("\n  " + line);
        }

        // The page shows the result: the window opens if it was closed, as RACKVARIABLES does. A failure here is only logged: the command
        // line already has the analysis.
        private static void ShowWindow()
        {
            try
            {
                Workspace.WorkspacePanelCommand.ShowRackCadWindow();
            }
            catch (System.Exception ex)
            {
                RackLog.Exception("Rendimiento: abrir la ventana RackCad", ex);
            }
        }
    }
}
