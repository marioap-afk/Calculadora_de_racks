using System;
using System.Linq;
using Autodesk.AutoCAD.ApplicationServices;
using Autodesk.AutoCAD.EditorInput;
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
    /// definitions with no references in ONE transaction (one «U»). Typed by hand, RACKALIGERAR analyses, lists what may be erased and asks once on the command line; its default erases nothing. Neither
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
                    TypedByHand(document);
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

                Finish(document, DrawingLightenExecutor.Apply(document, pending.Request.Choices));
            }
            catch (System.Exception ex)
            {
                RackCommandSupport.Report(ex);
            }
        }

        // RACKALIGERAR typed by hand: the analysis, the list of what may be erased, and ONE question on the command line whose default erases
        // nothing. Only «Todas», typed, erases them, by the same executor (checked again inside its transaction). The page can choose fewer.
        private static void TypedByHand(Document document)
        {
            ShowWindow();
            var editor = document.Editor;
            var report = DrawingPerformanceReader.Analyze(document);
            Write(document, report);
            RackCadRackDoorPort.SayPerformance(RackCadPerformanceShown.Of(
                RackCadRackDoorPort.NextAnalysis(document), report, RackCadPerformanceCommands.ChooseText));
            if (report.Candidates.Count == 0)
            {
                editor.WriteMessage("\nRackCad: " + RackCadPerformanceCommands.NothingToEraseText);
                return;
            }

            foreach (var line in RackCadPerformanceCommands.CandidateLines(report)) editor.WriteMessage("\n  " + line);
            var options = new PromptKeywordOptions("\n" + RackCadPerformanceCommands.TypedQuestion(report.Candidates.Count)) { AllowNone = true };
            options.Keywords.Add(RackCadPerformanceCommands.AllKeyword);
            options.Keywords.Add(RackCadPerformanceCommands.NoneKeyword);
            options.Keywords.Default = RackCadPerformanceCommands.NoneKeyword;
            var answer = editor.GetKeywords(options);
            if (answer.Status != PromptStatus.OK || !string.Equals(answer.StringResult, RackCadPerformanceCommands.AllKeyword, StringComparison.Ordinal))
            {
                editor.WriteMessage("\nRackCad: " + RackCadPerformanceCommands.KeptText);
                return;
            }

            var choices = report.Candidates.Select(c => new DrawingLightenChoice(c.Handle, c.Name)).ToList();
            Finish(document, DrawingLightenExecutor.Apply(document, choices));
        }

        // What the cleanup did, on the command line and in the page: after a written one, the analysis of before and of after.
        private static void Finish(Document document, DrawingLightenOutcome outcome)
        {
            document.Editor.WriteMessage("\nRackCad: " + outcome.Message);
            var shownReport = outcome.After ?? outcome.Before ?? DrawingPerformanceReader.Analyze(document);
            if (outcome.After != null) Write(document, outcome.After);
            RackCadRackDoorPort.SayPerformance(RackCadPerformanceShown.Of(
                RackCadRackDoorPort.NextAnalysis(document),
                shownReport,
                outcome.Message,
                failed: outcome.Kind != DrawingLightenOutcomeKind.Written,
                before: outcome.Kind == DrawingLightenOutcomeKind.Written ? outcome.Before : null));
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
