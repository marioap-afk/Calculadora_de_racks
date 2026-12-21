#nullable enable
using System;
using System.Collections.Generic;
using System.Linq;
using RackCad.Application.Performance;

namespace RackCad.Application.VentanaRackCad
{
    /// <summary>One block definition with no references as the page «Rendimiento» lists it: a candidate (no reason) or a protected one.</summary>
    public sealed record RackCadPerformanceRow(string Handle, string Name, int Entities, string? Reason);

    /// <summary>
    /// An analysis that reached the page «Rendimiento» of the RackCad window (I-82): which analysis of which drawing, its lines, the rows of the
    /// definitions with no references and, after «Aligerar», what it did and the lines of before. Plain values the command already computed:
    /// the page shows them, it computes nothing.
    /// </summary>
    public sealed record RackCadPerformanceShown(
        long AnalysisId,
        string DrawingName,
        IReadOnlyList<string> Lines,
        IReadOnlyList<RackCadPerformanceRow> Candidates,
        IReadOnlyList<RackCadPerformanceRow> Protected,
        string? Outcome,
        bool OutcomeFailed,
        IReadOnlyList<string>? BeforeLines,
        DateTime ShownAt)
    {
        /// <summary>The rows and lines of an analysis, as the page shows them.</summary>
        public static RackCadPerformanceShown Of(long analysisId, DrawingPerformanceReport report, string? outcome = null, bool failed = false,
            DrawingPerformanceReport? before = null)
        {
            if (report == null) throw new ArgumentNullException(nameof(report));
            return new RackCadPerformanceShown(
                analysisId,
                report.Facts.File.DrawingName,
                DrawingPerformanceText.Lines(report),
                report.Candidates.Select(c => new RackCadPerformanceRow(c.Handle, c.Name, c.EntityCount, null)).ToList(),
                report.Protected.Select(p => new RackCadPerformanceRow(p.Block.Handle, p.Block.Name, p.Block.EntityCount, p.Reason)).ToList(),
                outcome,
                failed,
                before == null ? null : DrawingPerformanceText.Lines(before),
                report.Facts.ReadAt);
        }
    }

    /// <summary>«Borrar las elegidas» of the page: the analysis the choice was made on, and the choice.</summary>
    public sealed record RackCadLightenRequest(long AnalysisId, IReadOnlyList<DrawingLightenChoice> Choices);

    /// <summary>
    /// The door of the RackCad window to «Rendimiento» (I-82). The host hands the command to AutoCAD only when there is an active document and
    /// no command is in progress; the command answers through <see cref="PerformanceShown"/>. A host that does not implement it leaves the
    /// buttons of the page without effect, and the page says so.
    /// </summary>
    public interface IRackCadPerformancePort : IRackCadRackDoorPort
    {
        event Action<RackCadPerformanceShown> PerformanceShown;

        /// <summary>«Analizar»: hands RACKRENDIMIENTO to AutoCAD.</summary>
        RackCadClassicResult Analyze();

        /// <summary>«Borrar las elegidas»: keeps the request for the active drawing and hands RACKALIGERAR to AutoCAD.</summary>
        RackCadClassicResult Lighten(RackCadLightenRequest request);
    }

    /// <summary>The two commands of «Rendimiento», and what they say when the request is not for them.</summary>
    public static class RackCadPerformanceCommands
    {
        /// <summary>«Analizar»: reads the drawing, changes nothing, and shows the result in the page.</summary>
        public const string Analyze = "RACKRENDIMIENTO";

        /// <summary>«Aligerar»: with a request of the page, checks it again and erases in one transaction; typed by hand, analyses and asks once.</summary>
        public const string Lighten = "RACKALIGERAR";

        public const string ChooseText = "Elige en la página «Rendimiento» de la ventana RackCad qué definiciones borrar, confirma y pulsa «Borrar las elegidas»; o responde «Todas» en la línea de órdenes.";

        public const string NothingToEraseText = "No hay ninguna definición que se pueda borrar sin duda: no se borró nada.";

        public const string KeptText = "No se borró nada.";

        public const string AllKeyword = "Todas";

        public const string NoneKeyword = "Ninguna";

        /// <summary>The one question of RACKALIGERAR typed by hand. Its default, «Ninguna», erases nothing.</summary>
        public static string TypedQuestion(int count)
            => (count == 1 ? "¿Borrar la definición listada?" : "¿Borrar las " + count.ToString(System.Globalization.CultureInfo.InvariantCulture) + " definiciones listadas?")
               + " Un solo U lo deshace y el dibujo no se guarda [Todas/Ninguna] <Ninguna>: ";

        /// <summary>The candidates as RACKALIGERAR lists them before its question: every one, by name, with its content.</summary>
        public static IReadOnlyList<string> CandidateLines(DrawingPerformanceReport report)
        {
            if (report == null) throw new ArgumentNullException(nameof(report));
            return report.Candidates
                .Select(c => "Se puede borrar: " + c.Name + " (" + c.EntityCount.ToString(System.Globalization.CultureInfo.InvariantCulture) + (c.EntityCount == 1 ? " entidad dentro)." : " entidades dentro)."))
                .ToList();
        }

        /// <summary>Why the page cannot ask for this cleanup; null when it can.</summary>
        public static string? RefusalOf(RackCadLightenRequest? request)
        {
            if (request == null || request.AnalysisId <= 0) return "Antes hay que analizar el dibujo.";
            if (request.Choices == null || request.Choices.Count == 0) return DrawingLightenRules.NothingChosenText;
            return null;
        }

        /// <summary>
        /// What RACKALIGERAR says when the kept request cannot be used: it is for another drawing, or it was made on an analysis that is not
        /// the last one of this drawing. Null: the request may be checked against the drawing.
        /// </summary>
        public static string? RefusalWhenRun(bool sameDrawing, bool sameAnalysis)
        {
            if (!sameDrawing) return "La limpieza se pidió para otro dibujo: no se borró nada. Vuelve a analizar este.";
            if (!sameAnalysis) return "Hubo otro análisis después del que elegiste: no se borró nada. Elige otra vez sobre el último.";
            return null;
        }
    }
}
