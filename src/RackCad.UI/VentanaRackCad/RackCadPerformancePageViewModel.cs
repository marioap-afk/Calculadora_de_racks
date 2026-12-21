using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Globalization;
using System.Linq;
using RackCad.Application.Performance;
using RackCad.Application.VentanaRackCad;

namespace RackCad.UI.VentanaRackCad
{
    /// <summary>One definition the page offers for erasing, with the box the user ticks. Nothing is ticked at first.</summary>
    public sealed class RackCadPerformanceChoiceItem : ObservableObject
    {
        private readonly Action _changed;
        private bool _isChosen;

        public RackCadPerformanceChoiceItem(RackCadPerformanceRow row, Action changed)
        {
            Row = row ?? throw new ArgumentNullException(nameof(row));
            _changed = changed;
        }

        public RackCadPerformanceRow Row { get; }

        public string Name => Row.Name;

        public string Detail => Row.Entities == 1 ? "1 entidad dentro" : Row.Entities.ToString(CultureInfo.InvariantCulture) + " entidades dentro";

        public bool IsChosen
        {
            get => _isChosen;
            set
            {
                if (SetProperty(ref _isChosen, value)) _changed?.Invoke();
            }
        }
    }

    /// <summary>
    /// The page «Rendimiento» of the RackCad window (I-82, ID85 and the first delivery of ID82). «Analizar» and «Aligerar…» hand their command to
    /// AutoCAD; the page shows what the command answered: the analysis, the definitions with no references that may be erased and the ones that
    /// are kept with their reason, and after a cleanup the numbers of before and after. Choosing and confirming happen here; erasing happens in
    /// the command, which checks the choice again against the drawing. Nothing of this page writes the drawing by itself.
    /// </summary>
    public sealed class RackCadPerformancePageViewModel : ObservableObject
    {
        public const string NoDoorText = "«Rendimiento» no está disponible aquí.";
        public const string IntroText = "Analiza el dibujo sin cambiarlo y, si quieres, borra las definiciones de bloque que nada usa y que RackCad puede borrar sin duda. No se guarda el dibujo ni se cambia ninguna preferencia.";

        private readonly Func<RackCadClassicResult> _analyze;
        private readonly Func<RackCadLightenRequest, RackCadClassicResult> _lighten;
        private readonly Func<RackCadClassicResult, string> _refusalText;
        private readonly Action<string, bool> _say;

        private RackCadPerformanceShown _shown;
        private bool _isChoosing;
        private bool _confirmed;

        /// <param name="analyze">Hands «Analizar» to AutoCAD; null when the host has no door for it.</param>
        /// <param name="lighten">Hands «Borrar las elegidas» to AutoCAD; null when the host has no door for it.</param>
        public RackCadPerformancePageViewModel(
            Func<RackCadClassicResult> analyze,
            Func<RackCadLightenRequest, RackCadClassicResult> lighten,
            Func<RackCadClassicResult, string> refusalText,
            Action<string, bool> say)
        {
            _analyze = analyze;
            _lighten = lighten;
            _refusalText = refusalText ?? (r => r?.Reason ?? string.Empty);
            _say = say ?? ((_, _) => { });
        }

        public string Intro => IntroText;

        public IReadOnlyList<string> Limits => DrawingPerformanceText.Limits;

        public bool HasAnalysis => _shown != null;

        public bool HasNoAnalysis => _shown == null;

        public string NoAnalysisText => "Todavía no hay análisis de este dibujo. Pulsa «Analizar».";

        public string Title => _shown == null ? string.Empty
            : (_shown.BeforeLines != null ? "Después de aligerar · " : string.Empty) + _shown.DrawingName + " · " + _shown.ShownAt.ToString("HH:mm:ss", CultureInfo.InvariantCulture);

        public IReadOnlyList<string> Lines => _shown?.Lines ?? Array.Empty<string>();

        public IReadOnlyList<string> BeforeLines => _shown?.BeforeLines ?? Array.Empty<string>();

        public bool HasBefore => _shown?.BeforeLines != null;

        public string OutcomeText => _shown?.Outcome ?? string.Empty;

        public bool HasOutcome => !string.IsNullOrEmpty(_shown?.Outcome);

        public bool OutcomeFailed => _shown?.OutcomeFailed == true;

        public ObservableCollection<RackCadPerformanceChoiceItem> Candidates { get; } = new ObservableCollection<RackCadPerformanceChoiceItem>();

        public IReadOnlyList<RackCadPerformanceRow> Protected => _shown?.Protected ?? Array.Empty<RackCadPerformanceRow>();

        public bool HasProtected => Protected.Count > 0;

        /// <summary>The part «Aligerar» of the page: shown after «Aligerar…», or when RACKALIGERAR was typed with nothing chosen.</summary>
        public bool IsChoosing
        {
            get => _isChoosing && HasAnalysis;
            private set
            {
                _isChoosing = value;
                RaiseChoice();
            }
        }

        public bool HasCandidates => Candidates.Count > 0;

        public bool HasNoCandidates => HasAnalysis && Candidates.Count == 0;

        public string NoCandidatesText => "No hay ninguna definición que RackCad pueda borrar sin duda. Las que no se usan y se protegen están abajo, con su motivo.";

        public int ChosenCount => Candidates.Count(c => c.IsChosen);

        public string ChosenText => ChosenCount.ToString(CultureInfo.InvariantCulture) + " de " + Candidates.Count.ToString(CultureInfo.InvariantCulture) + " elegidas";

        public string ConfirmText => ChosenCount == 1
            ? "Entiendo que se borrará 1 definición de bloque de este dibujo. Un solo U lo deshace y el dibujo no se guarda."
            : "Entiendo que se borrarán " + ChosenCount.ToString(CultureInfo.InvariantCulture) + " definiciones de bloque de este dibujo. Un solo U lo deshace y el dibujo no se guarda.";

        /// <summary>The express confirmation. Changing the choice clears it: it confirms what is chosen now.</summary>
        public bool Confirmed
        {
            get => _confirmed;
            set
            {
                if (SetProperty(ref _confirmed, value)) RaiseErase();
            }
        }

        public bool CanErase => EraseBlockedReason == null;

        /// <summary>Why «Borrar las elegidas» is off; null when it is on.</summary>
        public string EraseBlockedReason
        {
            get
            {
                if (_lighten == null) return NoDoorText;
                if (!HasAnalysis) return "Antes hay que analizar el dibujo.";
                if (ChosenCount == 0) return "Elige al menos una definición.";
                if (!_confirmed) return "Marca la confirmación.";
                return null;
            }
        }

        public string EraseBlockedText => EraseBlockedReason ?? string.Empty;

        // ------------------------------------------------------------------ the gestures

        /// <summary>«Analizar»: the analysis alone, without the part «Aligerar».</summary>
        public void Analyze()
        {
            IsChoosing = false;
            Send();
        }

        /// <summary>«Aligerar…»: a fresh analysis, and the part «Aligerar» to choose on it.</summary>
        public void StartLighten()
        {
            IsChoosing = true;
            Send();
        }

        /// <summary>A gesture of the page failed: it is said, never thrown to AutoCAD.</summary>
        public void ReportFailure(Exception exception) => _say("No se pudo: " + (exception?.Message ?? "sin detalle."), true);

        public void ChooseAll() => SetAll(true);

        public void ChooseNone() => SetAll(false);

        /// <summary>«Borrar las elegidas»: the request of this analysis, handed to AutoCAD. The command checks it again before erasing.</summary>
        public void Erase()
        {
            var blocked = EraseBlockedReason;
            if (blocked != null)
            {
                _say(blocked, true);
                return;
            }

            var request = new RackCadLightenRequest(
                _shown.AnalysisId,
                Candidates.Where(c => c.IsChosen).Select(c => new DrawingLightenChoice(c.Row.Handle, c.Row.Name)).ToList());
            var result = Call(() => _lighten(request));
            if (result.IsStarted)
                _say("Se pidió a AutoCAD borrar " + (request.Choices.Count == 1 ? "la definición elegida" : "las " + request.Choices.Count.ToString(CultureInfo.InvariantCulture) + " definiciones elegidas")
                    + ", después de comprobarlas otra vez en el dibujo. El resultado sale aquí.", false);
            else _say(_refusalText(result), true);
        }

        /// <summary>What a command answered: the page shows it, with nothing chosen.</summary>
        public void Show(RackCadPerformanceShown shown)
        {
            if (shown == null) return;
            _shown = shown;
            _confirmed = false;
            Candidates.Clear();
            foreach (var row in shown.Candidates) Candidates.Add(new RackCadPerformanceChoiceItem(row, OnChoiceChanged));

            // A typed RACKALIGERAR, or a cleanup that was refused, asks to choose; a cleanup that was written shows before and after.
            if (shown.BeforeLines != null) _isChoosing = false;
            else if (string.Equals(shown.Outcome, RackCadPerformanceCommands.ChooseText, StringComparison.Ordinal) || shown.OutcomeFailed) _isChoosing = true;

            OnPropertyChanged(nameof(HasAnalysis));
            OnPropertyChanged(nameof(HasNoAnalysis));
            OnPropertyChanged(nameof(Title));
            OnPropertyChanged(nameof(Lines));
            OnPropertyChanged(nameof(BeforeLines));
            OnPropertyChanged(nameof(HasBefore));
            OnPropertyChanged(nameof(OutcomeText));
            OnPropertyChanged(nameof(HasOutcome));
            OnPropertyChanged(nameof(OutcomeFailed));
            OnPropertyChanged(nameof(Protected));
            OnPropertyChanged(nameof(HasProtected));
            OnPropertyChanged(nameof(Confirmed));
            RaiseChoice();
        }

        private void Send()
        {
            if (_analyze == null)
            {
                _say(NoDoorText, true);
                return;
            }

            var result = Call(_analyze);
            if (result.IsStarted) _say("Se pidió a AutoCAD analizar el dibujo. El resultado sale aquí; el dibujo no cambia.", false);
            else _say(_refusalText(result), true);
        }

        private static RackCadClassicResult Call(Func<RackCadClassicResult> call)
        {
            try
            {
                return call() ?? RackCadClassicResult.Without(RackCadClassicStatus.Failed, "sin respuesta.");
            }
            catch (Exception ex)
            {
                return RackCadClassicResult.Without(RackCadClassicStatus.Failed, ex.Message);
            }
        }

        private void SetAll(bool chosen)
        {
            foreach (var item in Candidates) item.IsChosen = chosen;
        }

        private void OnChoiceChanged()
        {
            _confirmed = false;
            OnPropertyChanged(nameof(Confirmed));
            RaiseChoice();
        }

        private void RaiseChoice()
        {
            OnPropertyChanged(nameof(IsChoosing));
            OnPropertyChanged(nameof(HasCandidates));
            OnPropertyChanged(nameof(HasNoCandidates));
            OnPropertyChanged(nameof(ChosenCount));
            OnPropertyChanged(nameof(ChosenText));
            OnPropertyChanged(nameof(ConfirmText));
            RaiseErase();
        }

        private void RaiseErase()
        {
            OnPropertyChanged(nameof(CanErase));
            OnPropertyChanged(nameof(EraseBlockedReason));
            OnPropertyChanged(nameof(EraseBlockedText));
        }
    }
}
