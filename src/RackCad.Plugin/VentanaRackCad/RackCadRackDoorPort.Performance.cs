using System;
using RackCad.Application.VentanaRackCad;
using AcDocument = Autodesk.AutoCAD.ApplicationServices.Document;

namespace RackCad.Plugin.VentanaRackCad
{
    /// <summary>
    /// «Rendimiento» and the RackCad window (I-82): the buttons of the page hand RACKRENDIMIENTO and RACKALIGERAR to AutoCAD, and the commands
    /// answer with what they read or did. This file holds no AutoCAD transaction and no lock.
    /// </summary>
    public sealed partial class RackCadRackDoorPort : IRackCadPerformancePort
    {
        /// <summary>A cleanup of the page that waits for RACKALIGERAR: the request and the drawing it is for.</summary>
        internal sealed record PendingLighten(RackCadLightenRequest Request, long Document, DateTime KeptAt);

        private static PendingLighten _pendingLighten;

        // The last analysis the commands made, and of which drawing: a request made on an older one is not used.
        private static long _lastAnalysisId;
        private static long _lastAnalysisDocument;

        public event Action<RackCadPerformanceShown> PerformanceShown;

        public RackCadClassicResult Analyze() => Send(RackCadPerformanceCommands.Analyze + " ", _ => { }, () => { });

        public RackCadClassicResult Lighten(RackCadLightenRequest request)
        {
            var refusal = RackCadPerformanceCommands.RefusalOf(request);
            if (refusal != null) return RackCadClassicResult.Without(RackCadClassicStatus.Failed, refusal);
            return Send(
                RackCadPerformanceCommands.Lighten + " ",
                document => _pendingLighten = new PendingLighten(request, KeyOf(document), DateTime.UtcNow),
                () => _pendingLighten = null);
        }

        // AutoCAD runs the command it was handed at once; a request it never ran (Esc, another command first) must not be used by a RACKALIGERAR
        // typed much later, which would erase without the user confirming again (review of the candidate, point 3).
        private static readonly TimeSpan PendingLife = TimeSpan.FromSeconds(30);

        /// <summary>The cleanup that waits, taken once by its command; null when there is none, or when it waited too long.</summary>
        internal static PendingLighten TakePendingLighten()
        {
            var pending = _pendingLighten;
            _pendingLighten = null;
            return pending != null && DateTime.UtcNow - pending.KeptAt <= PendingLife ? pending : null;
        }

        /// <summary>A new number for an analysis of that drawing, which becomes its last one.</summary>
        internal static long NextAnalysis(AcDocument document)
        {
            _lastAnalysisId++;
            _lastAnalysisDocument = KeyOf(document);
            return _lastAnalysisId;
        }

        /// <summary>True when that number is the last analysis, and of that drawing.</summary>
        internal static bool IsLastAnalysis(AcDocument document, long analysisId)
            => analysisId > 0 && analysisId == _lastAnalysisId && _lastAnalysisDocument == KeyOf(document);

        /// <summary>Takes an analysis, or the result of a cleanup, to the page; nothing happens without a window.</summary>
        internal static void SayPerformance(RackCadPerformanceShown shown)
        {
            var door = Current;
            if (door != null && shown != null) Raise(() => door.PerformanceShown?.Invoke(shown));
        }
    }
}
