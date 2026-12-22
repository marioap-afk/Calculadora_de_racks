using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using RackCad.Application.Systems.Mezzanine;

namespace RackCad.UI.VentanaRackCad
{
    /// <summary>
    /// I-90: «Insertar vista…» of the page «Mezzanine» made the same as the panel of the other systems (audit of parity A), keeping its plan by floor,
    /// its cuts and its one point: the views the mezzanine of the drawing already has (V10), «Solo las que faltan», and the summary before inserting (V02).
    /// The views of the drawing are known by the words of their envelopes, read when the mezzanine opened and after each write; the command checks them
    /// again on the drawing as it is when it runs (<c>MezzanineDoorRules.PlanUpdate</c>).
    /// </summary>
    public sealed partial class MezzaninePageViewModel
    {
        private HashSet<MezzanineViewKey> _drawn; // null: not known (a new mezzanine, or one let go)
        private bool _onlyMissing;

        /// <summary>The page knows which views the mezzanine opened has in the drawing.</summary>
        public bool KnowsDrawn => IsEditing && _drawn != null;

        /// <summary>«Solo las que faltan» can be used: a mezzanine of the drawing whose views the page knows.</summary>
        public bool CanOnlyMissing => KnowsDrawn;

        /// <summary>«Solo las que faltan en el dibujo». Off by default: a view that exists is placed again, as before.</summary>
        public bool OnlyMissing
        {
            get => _onlyMissing && KnowsDrawn;
            set
            {
                var on = value && KnowsDrawn;
                if (on == _onlyMissing)
                {
                    OnPropertyChanged(nameof(OnlyMissing)); // a box ticked while it cannot be goes back (review)
                    return;
                }
                _onlyMissing = on;
                _viewsShape = null;
                ViewsChanged();
                OnPropertyChanged(nameof(OnlyMissing));
            }
        }

        public string OnlyMissingLabel => "Solo las que faltan en el dibujo";

        /// <summary>What the page knows of the drawing, under the views.</summary>
        public string DrawnText
        {
            get
            {
                if (!IsEditing) return string.Empty;
                if (_drawn == null) return "La página no sabe qué vistas de este mezzanine hay en el dibujo: una vista que ya existe se coloca otra vez.";
                var shown = ViewGroups.SelectMany(group => group.Views).Count(view => view.IsDrawn);
                return "Según la última lectura del dibujo hay " + Counted(_drawn.Count, "vista", "vistas") + " de este mezzanine"
                       + (shown > 0 ? "; aquí llevan «ya en el dibujo»" : string.Empty)
                       + (_onlyMissing ? ". Con «Solo las que faltan» no se marcan ni se colocan otra vez." : ". Si marcas una, se coloca otra vez, salvo con «Solo las que faltan».");
            }
        }

        /// <summary>What «Insertar en el dibujo» will do, before it is pressed: how many views, by kind, with one point; and which ones the drawing has.</summary>
        public string ViewsSummary
        {
            get
            {
                var chosen = ChosenViews;
                if (chosen.Count == 0)
                    return OnlyMissing && NothingMissing
                        ? "Todas las vistas del mezzanine ya están en el dibujo: no falta ninguna."
                        : string.Empty;

                var plans = chosen.Count(key => key.Kind == MezzanineViewKind.Plan);
                var cuts = chosen.Count(key => key.Kind == MezzanineViewKind.Section);
                var lines = chosen.Count - plans - cuts;
                var parts = new List<string>();
                if (plans > 0) parts.Add(Counted(plans, "planta de piso", "plantas de piso"));
                if (cuts > 0) parts.Add(Counted(cuts, "corte", "cortes"));
                if (lines > 0) parts.Add(Counted(lines, "vista de línea", "vistas de línea"));
                var text = "Se insertarán " + Counted(chosen.Count, "vista", "vistas") + ": " + RackViewInsertPanelViewModel.JoinY(parts)
                           + ", con un solo punto y acomodadas por AutoCAD.";
                var again = chosen.Count(IsDrawn);
                if (again > 0) text += " " + (again == 1 ? "Una ya está en el dibujo y se colocará otra vez." : again.ToString(CultureInfo.InvariantCulture) + " ya están en el dibujo y se colocarán otra vez.");
                if (IsEditing) text += " Las vistas que ya hay se vuelven a dibujar en su lugar.";
                return text;
            }
        }

        public bool HasViewsSummary => !string.IsNullOrEmpty(ViewsSummary);

        // Every view the list offers is drawn, and so is the cut of every cell: the list shows only the cut of the cell seen and the ones marked (review).
        private bool NothingMissing =>
            ViewGroups.SelectMany(group => group.Views).All(view => view.IsDrawn)
            && Enumerable.Range(1, _rack?.CellCount ?? 0).Select(cell => new MezzanineViewKey(MezzanineViewKind.Section, cell))
                .Where(key => MezzanineViews.Has(_rack, key)).All(IsDrawn);

        private bool IsDrawn(MezzanineViewKey key) => IsEditing && _drawn != null && _drawn.Contains(key);

        private bool IsHeldBack(MezzanineViewKey key) => _onlyMissing && IsDrawn(key);

        // What the drawing has, after a read or a write (null: not known); «Solo las que faltan» turns off when it is not known.
        private void TakeDrawn(IReadOnlyList<MezzanineViewKey> drawn)
        {
            _drawn = drawn == null ? null : new HashSet<MezzanineViewKey>(drawn);
            if (_drawn == null) _onlyMissing = false;
            _viewsShape = null;
            ViewsChanged();
            OnPropertyChanged(nameof(OnlyMissing));
        }

        private string DrawnShape => "|" + (_onlyMissing ? "m" : "-") + (_drawn == null ? "?" : string.Join(",", _drawn.OrderBy(key => key.Kind).ThenBy(key => key.Number)));

        private void RaiseViews()
        {
            OnPropertyChanged(nameof(KnowsDrawn));
            OnPropertyChanged(nameof(CanOnlyMissing));
            OnPropertyChanged(nameof(DrawnText));
            OnPropertyChanged(nameof(ViewsSummary));
            OnPropertyChanged(nameof(HasViewsSummary));
        }

        private static string Counted(int count, string one, string many) => count.ToString(CultureInfo.InvariantCulture) + " " + (count == 1 ? one : many);
    }
}
