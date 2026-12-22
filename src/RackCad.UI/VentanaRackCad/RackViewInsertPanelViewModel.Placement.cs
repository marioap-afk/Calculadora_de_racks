using System.Globalization;
using RackCad.Application.Views.Placement;

namespace RackCad.UI.VentanaRackCad
{
    /// <summary>
    /// I-90 (V11 of the audit of parity A): «Colocación» of the panel «Insertar vista…», the same for Selectivo, Dinámico, Push Back (one and
    /// two ways), Cantilever and Cabecera. «Manual» is the behaviour of before and the default each time the panel opens: AutoCAD asks the
    /// point of every view. «Automática» asks the point of the first view only and puts the others in a row to its right, in the order of
    /// placement (<see cref="RackViewRowLayout"/>). The choice is the panel's own: nothing global keeps it, and it travels with the views of
    /// «Insertar N vistas» (<see cref="RackCad.Application.VentanaRackCad.RackViewInsertOrder"/>). With fewer than two views there is one
    /// point either way, so the choice is off and the views go by hand.
    /// </summary>
    public sealed partial class RackViewInsertPanelViewModel
    {
        private bool _automatic;

        /// <summary>«Automática» is chosen (it is used only with two views or more: <see cref="EffectivePlacement"/>).</summary>
        public bool IsAutomaticPlacement
        {
            get => _automatic;
            set
            {
                if (value == _automatic) return;
                _automatic = value;
                RaiseTexts();
            }
        }

        /// <summary>«Manual» is chosen: the other side of <see cref="IsAutomaticPlacement"/> (two radio buttons).</summary>
        public bool IsManualPlacement
        {
            get => !_automatic;
            set
            {
                if (value) IsAutomaticPlacement = false;
            }
        }

        /// <summary>The choice can be made: two views or more are to be inserted.</summary>
        public bool CanChoosePlacement => _choice.InsertCount >= 2;

        /// <summary>How AutoCAD will place the views of «Insertar N vistas».</summary>
        public RackViewPlacementMode EffectivePlacement => _automatic && CanChoosePlacement ? RackViewPlacementMode.Automatic : RackViewPlacementMode.Manual;

        public string PlacementTitle => "Colocación";

        public string ManualPlacementLabel => "Manual: AutoCAD pide el punto de cada vista";

        public string AutomaticPlacementLabel => "Automática: solo el primer punto; las demás en fila a su derecha";

        /// <summary>What the chosen placement does, or why it cannot be chosen now.</summary>
        public string PlacementHelp
        {
            get
            {
                if (!CanChoosePlacement) return "Con una sola vista AutoCAD pide un solo punto: se coloca a mano.";
                if (!_automatic) return "AutoCAD pide el punto de cada vista, una tras otra, en el orden de colocación.";
                return "AutoCAD pide el punto de la primera vista; cada una de las demás va a su derecha, en el orden de colocación, a "
                       + Gap + " del borde de la anterior, con su base en la misma línea y sin acercarse a menos de esa distancia a otra vista del "
                       + "dibujo. Se mide cada vista como la dibuja AutoCAD; si no puede medir una, te pide su punto y las siguientes también.";
            }
        }

        // What «Insertar N vistas» does with the points, in the summary.
        private string PlacementSummaryPart => EffectivePlacement == RackViewPlacementMode.Automatic
            ? "la primera en el punto que indiques y las demás en fila a su derecha, en el orden de colocación"
            : "una por punto, en el orden de colocación";

        // What a cancellation leaves with the automatic placement: only the first point is asked (V11). Truthful for the one case in which
        // AutoCAD asks again (a view it cannot measure).
        private string AutomaticCancelNote => _context.IsNewRack
            ? "Colocación automática: si cancelas el primer punto en AutoCAD, el rack nuevo no se inserta y sigue aquí. Las demás vistas no piden punto; solo si AutoCAD no puede medir una te pide su punto, y si cancelas ahí el rack nuevo queda en el dibujo con las vistas ya colocadas."
            : "Colocación automática: si cancelas el primer punto en AutoCAD, las vistas que ya existían quedan escritas y no se coloca ninguna nueva. Las demás vistas no piden punto; solo si AutoCAD no puede medir una te pide su punto, y si cancelas ahí las ya colocadas se quedan en el dibujo, enlazadas al rack.";

        private static string Gap => RackViewRowLayout.Gap.ToString("0.##", CultureInfo.InvariantCulture) + " in ("
                                      + (RackViewRowLayout.Gap / 12.0).ToString("0.##", CultureInfo.InvariantCulture) + " ft)";

        private void RaisePlacement()
        {
            OnPropertyChanged(nameof(IsAutomaticPlacement));
            OnPropertyChanged(nameof(IsManualPlacement));
            OnPropertyChanged(nameof(CanChoosePlacement));
            OnPropertyChanged(nameof(EffectivePlacement));
            OnPropertyChanged(nameof(PlacementHelp));
            OnPropertyChanged(nameof(Lead));
        }
    }
}
