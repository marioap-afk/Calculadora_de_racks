using System;
using System.Collections.Generic;
using System.Linq;
using RackCad.Application.Catalogs;
using RackCad.Application.Systems.PickTower;
using RackCad.Application.Systems.Selective;
using RackCad.Application.VentanaRackCad;
using RackCad.Domain.Systems.PickTower;
using RackCad.Domain.Systems.Selective;

namespace RackCad.UI.VentanaRackCad
{
    /// <summary>
    /// I-79 (Lote 9, ADR-0081): «Extremos y seguridad» of the page «Torre de picking», as in the other editors: the table by post and the inspector of
    /// each family are the shared <see cref="RackCadSafetyPanelViewModel"/>, with «Lado A / Lado B»; the guide of the entrance goes by front and level,
    /// chosen in «Matriz». The table counts the pieces of the plans the previews draw, and is made only while its tab is seen.
    /// </summary>
    public sealed partial class PickTowerPageViewModel : IPickTowerSafetyPanelHost
    {
        public const string EndsText =
            "Los montacargas trabajan en los dos lados de la torre: cada uno tiene sus botas, sus desviadores y sus defensas. Donde pasa un túnel transversal los "
            + "postes no bajan al piso, y ahí no hay botas, protector lateral ni defensa. Lo que coloca cada familia, contado como el BOM:";

        private RackCadSafetyPanelViewModel _safetyPanel;
        private PickTowerSafetyTable _safetyTable;
        private (PickTowerRack Rack, SelectiveSafetySelection Guide) _guide;

        /// <summary>The editable table by post and the inspector of the families («Variante y medidas»).</summary>
        public RackCadSafetyPanelViewModel SafetyPanel
        {
            get
            {
                if (_safetyPanel == null)
                {
                    _safetyPanel = new RackCadSafetyPanelViewModel(this) { SayAction = SayOfAChange };
                    _safetyPanel.Refresh();
                }

                return _safetyPanel;
            }
        }

        // What the table counts, of the tower the previews show; it is made when somebody asks.
        private PickTowerSafetyTable SafetyTable
        {
            get
            {
                if (_safetyTable != null) return _safetyTable;
                try
                {
                    return _safetyTable = PickTowerSafetyTable.Of(Plans);
                }
                catch (Exception ex)
                {
                    SetPreviewProblem("No se pudo contar la seguridad: " + ex.Message);
                    return _safetyTable = PickTowerSafetyTable.Empty;
                }
            }
        }

        /// <summary>What each family puts at each side, as the BOM counts it.</summary>
        public IReadOnlyList<string> ExtremeLines => SafetyTable.Lines;

        // From every change of the tower: the table is made again, and shown if its tab is seen.
        private void StaleSafety()
        {
            _safetyTable = null;
            ShowSafety();
        }

        private void ShowSafety()
        {
            if (_selectedTab != SafetyTabIndex) return;
            SafetyPanel.Refresh();
            OnPropertyChanged(nameof(ExtremeLines));
            RaiseGuide();
        }

        // What a change says is taken away by the next one.
        private void SayOfAChange(string text, bool failed)
        {
            SetStatus(text, failed);
            _statusIsOfAChange = true;
        }

        // ------------------------------------------------------------------ the guide of the entrance, by front and level

        /// <summary>The entrance guide of the tower, or null.</summary>
        private SelectiveSafetySelection Guide
        {
            get
            {
                if (!ReferenceEquals(_guide.Rack, Draft))
                    _guide = (Draft, Draft.Safety.Count == 0 ? null : RackCadSafetyEdit.Selected(Draft.Safety, PreviewCatalog, SelectiveSafetyDefaults.GuiaType));
                return _guide.Guide;
            }
        }

        private bool HasGuideAt(PickTowerCellKey key) =>
            Guide != null && PickTowerSafetyRules.TakesGuides(Draft, key.Front, key.Level, key.Side) && Guide.GuiaEntradaAt(key.Front - 1, key.Level);

        // The cells chosen with a bed that can have it, at any of the two sides: the guide is of the front and the level, as in a Dinámico.
        private List<(int Front, int Level)> GuideCells(IEnumerable<PickTowerCellKey> cells) =>
            cells.Select(key => (key.Front, key.Level)).Distinct()
                .Where(cell => PickTowerSafetyRules.TakesGuides(Draft, cell.Front, cell.Level, PickTowerSide.A) || PickTowerSafetyRules.TakesGuides(Draft, cell.Front, cell.Level, PickTowerSide.B))
                .ToList();

        public bool CanEditGuide => Guide != null;

        /// <summary>The cells chosen have the guide, or not; null when some do.</summary>
        public bool? ChosenGuide
        {
            get
            {
                var cells = GuideCells(_chosen);
                var with = Guide == null ? 0 : cells.Count(cell => Guide.GuiaEntradaAt(cell.Front - 1, cell.Level));
                return with == 0 ? false : with == cells.Count ? true : (bool?)null;
            }
            set
            {
                var shown = ChosenGuide;
                var put = shown.HasValue ? value == true : true; // with a mixed choice, a click puts it in all of them
                var cells = GuideCells(_chosen);
                if (Guide == null || cells.Count == 0 || put == shown) OnPropertyChanged();
                else WriteGuide(guide => SetGuide(guide, cells, put));
            }
        }

        public bool CanEditChosenGuide => Guide != null && GuideCells(_chosen).Count > 0;

        public string ChosenGuideLabel => ChosenGuide.HasValue ? "Guía de entrada" : "Guía de entrada (varía; marcar la pone en todas)";

        public string ChosenGuideNote =>
            Guide == null ? "La torre no lleva guía de entrada: para añadirla, elige su variante en «Extremos y seguridad»."
            : GuideCells(_chosen).Count == 0 ? "La llevan las camas dinámicas y las corridas, en el lado por donde se cargan."
            : _sideMode != PickTowerSideMode.Both && GuideCells(_chosen).Any(cell => PickTowerSafetyRules.TakesGuides(Draft, cell.Front, cell.Level, PickTowerSide.A)
                                                                                    && PickTowerSafetyRules.TakesGuides(Draft, cell.Front, cell.Level, PickTowerSide.B))
                ? "Es del frente y el nivel: vale para los dos lados." : string.Empty;

        /// <summary>Where the guide is: in all the beds that can have it, in some, in none; or that the tower has none.</summary>
        public string GuideSummary
        {
            get
            {
                if (Guide == null) return "Esta torre no lleva guía de entrada. Para añadirla, elige su variante en «Variante y medidas».";
                var beds = PickTowerSafetyTable.GuideBeds(Draft);
                if (beds.Count == 0) return "Ninguna cama la lleva: la llevan las dinámicas y las corridas.";
                var with = beds.Count(HasGuideAt);
                return with == beds.Count ? "Guía de entrada en todas las camas que la llevan (" + PickTowerNumbers.Count(with) + ")."
                    : with == 0 ? "Guía de entrada en ninguna cama."
                    : "Guía de entrada en " + PickTowerNumbers.Count(with) + " de " + PickTowerNumbers.Count(beds.Count) + " camas.";
            }
        }

        public void GuideEverywhere() => WriteGuide(guide => guide.GuiaEntradaOffCells.Clear());

        public void GuideNowhere() => WriteGuide(guide =>
            SetGuide(guide, Enumerable.Range(1, MatrixFronts).SelectMany(front => Enumerable.Range(0, MatrixLevels).Select(level => (front, level))).ToList(), on: false));

        /// <summary>The head of the card of the guide: the inspector shows its family.</summary>
        public void PickGuide() => SafetyPanel.Pick(SelectiveSafetyDefaults.GuiaType);

        private static void SetGuide(SelectiveSafetySelection guide, IReadOnlyCollection<(int Front, int Level)> cells, bool on)
        {
            var gone = new HashSet<(int, int)>(cells.Select(cell => (cell.Front - 1, cell.Level)));
            foreach (var cell in guide.GuiaEntradaOffCells.Where(cell => cell != null && gone.Contains((cell.Frente, cell.Level))).ToList()) guide.GuiaEntradaOffCells.Remove(cell);
            if (on) return;
            foreach (var (front, level) in cells) guide.GuiaEntradaOffCells.Add(new SelectiveGridCell { Frente = front - 1, Level = level });
        }

        private string WriteGuide(Action<SelectiveSafetySelection> change)
        {
            if (Guide == null) return null;
            return WriteSafety(copy =>
            {
                change(RackCadSafetyEdit.Selected(copy, PreviewCatalog, SelectiveSafetyDefaults.GuiaType));
                return null;
            }, null);
        }

        private void RaiseGuide()
        {
            foreach (var name in new[] { nameof(CanEditGuide), nameof(ChosenGuide), nameof(CanEditChosenGuide), nameof(ChosenGuideLabel), nameof(ChosenGuideNote), nameof(GuideSummary) })
                OnPropertyChanged(name);
        }

        // ------------------------------------------------------------------ what the shared table and inspector ask

        // The tower takes a copy of its safety with the change; a refusal leaves it as it was.
        private string WriteSafety(Func<List<SelectiveSafetySelection>, string> edit, string notice)
        {
            var copy = Draft.Safety.Where(selection => selection != null).Select(selection => selection.DeepCopy()).ToList();
            if ((edit(copy) ?? Edit(rack => rack with { Safety = copy })) is { } refusal) return refusal;
            Changed();
            if (!string.IsNullOrWhiteSpace(notice)) SayOfAChange(notice, failed: false);
            return null;
        }

        string IRackCadSafetyPanelHost.WriteSafety(Func<List<SelectiveSafetySelection>, string> edit, string notice) => WriteSafety(edit, notice);

        PickTowerRack IPickTowerSafetyPanelHost.SafetyTower => Draft;

        RackCadSafetySystem IRackCadSafetyPanelHost.SafetySystem => RackCadSafetySystem.PickTower;

        RackCatalog IRackCadSafetyPanelHost.SafetyCatalog => PreviewCatalog;

        // With something that cannot be drawn there is nothing to count: the band under the head says what to correct.
        bool IRackCadSafetyPanelHost.CanEditSafetyPanel => _shown != null;

        string IRackCadSafetyPanelHost.SafetyBlockedText => FixFirstUpdateText;

        int IRackCadSafetyPanelHost.SafetyFondoCount => 1;

        int IRackCadSafetyPanelHost.SafetyPostCount => MatrixFronts + 1;

        IReadOnlyList<SelectiveSafetySelection> IRackCadSafetyPanelHost.CopySafetyForPanel() =>
            Draft.Safety.Where(selection => selection != null).Select(selection => selection.DeepCopy()).ToList();

        IReadOnlyList<RackCadSafetyRow> IRackCadSafetyPanelHost.SafetyRows() => SafetyTable.Rows;

        (int On, int Total, int Pieces) IRackCadSafetyPanelHost.CellFamily(string type)
        {
            if (!SelectiveSafetyDefaults.IsType(type, SelectiveSafetyDefaults.GuiaType)) return (0, 0, 0);
            var beds = PickTowerSafetyTable.GuideBeds(Draft);
            var with = beds.Count(HasGuideAt);
            return (with, beds.Count, 2 * with);
        }

        string IRackCadSafetyPanelHost.SetCellFamilyEverywhere(string type, bool on)
        {
            if (!SelectiveSafetyDefaults.IsType(type, SelectiveSafetyDefaults.GuiaType)) return null;
            if (on) GuideEverywhere();
            else GuideNowhere();
            return null;
        }

        void IRackCadSafetyPanelHost.ShowMatrix() => SelectedTab = MatrixTabIndex;

        IReadOnlyList<SelectiveParrillaPlan.Cell> IRackCadSafetyPanelHost.SafetyParrillaPlan => Array.Empty<SelectiveParrillaPlan.Cell>();

        SelectiveDesviadorPlan.ClearanceIssue IRackCadSafetyPanelHost.SafetyDesviadorClearance => null;
    }
}
