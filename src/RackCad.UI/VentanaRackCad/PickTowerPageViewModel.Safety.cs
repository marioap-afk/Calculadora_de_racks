using System;
using System.Collections.Generic;
using System.Linq;
using RackCad.Application.Catalogs;
using RackCad.Application.ProjectVariables;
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
            _links.DropGone(SafetyKey); // Lote 10: a family, a post or a level that left takes its fields, also the ones the inspector does not show now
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
            cells.Select(key => (key.Front, key.Level)).Distinct().Where(TakesGuide).ToList();

        private bool TakesGuide((int Front, int Level) cell) =>
            PickTowerSafetyRules.TakesGuides(Draft, cell.Front, cell.Level, PickTowerSide.A) || PickTowerSafetyRules.TakesGuides(Draft, cell.Front, cell.Level, PickTowerSide.B);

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
                else WriteGuide(guide => PickTowerSafetyRules.SetGuide(guide, cells, put));
            }
        }

        /// <summary>Not while a variable gives the guide of every cell chosen (Lote 10).</summary>
        public bool CanEditChosenGuide => Guide != null && GuideCells(_chosen).Any(cell => !IsGuideLinked(cell));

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
            PickTowerSafetyRules.SetGuide(guide, Enumerable.Range(1, MatrixFronts).SelectMany(front => Enumerable.Range(0, MatrixLevels).Select(level => (front, level))).ToList(), on: false));

        /// <summary>The head of the card of the guide: the inspector shows its family.</summary>
        public void PickGuide() => SafetyPanel.Pick(SelectiveSafetyDefaults.GuiaType);

        // A guide that a variable gives is not changed round it: it is said, and its box shows it again (Lote 10).
        private void WriteGuide(Action<SelectiveSafetySelection> change)
        {
            if (Guide == null) return;
            if (WriteSafety(copy =>
                {
                    change(RackCadSafetyEdit.Selected(copy, PreviewCatalog, SelectiveSafetyDefaults.GuiaType));
                    return null;
                }, null) is { } refusal)
                Refused(refusal);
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

        // ------------------------------------------------------------------ the fields a variable can govern (Lote 10), as in a Dinámico

        private const string SafetyKey = "s:";
        private const string DeflectorKey = "desviador:P";

        private bool GuardsFollowRule
            => Draft.Safety.Count > 0 && PickTowerSafetyRules.GuardFollowsRule(RackCadSafetyEdit.Selected(Draft.Safety, PreviewCatalog, SelectiveSafetyDefaults.LateralType));

        IReadOnlyList<SelectiveLinkedFieldItem> IRackCadSafetyPanelHost.SafetyLinkedFields(string type)
            => SelectiveSafetyDefaults.IsType(type, SelectiveSafetyDefaults.BotaType) ? Linked(
                    (PickTowerSafetyProperties.BotaVariant, "bota:variante", "Variante", null, null, null),
                    (PickTowerSafetyProperties.BotaSide, "bota:side", "Lado general: variable de lista", null, null, null))
                : SelectiveSafetyDefaults.IsType(type, SelectiveSafetyDefaults.LateralType) ? Linked(
                    (PickTowerSafetyProperties.LateralVariant, "lateral:variante", "Variante", null, null, null))
                : SelectiveSafetyDefaults.IsType(type, SelectiveSafetyDefaults.DesviadorType) ? Linked(
                    (PickTowerSafetyProperties.DesviadorVariant, "desviador:variante", "Variante", null, null, null),
                    (PickTowerSafetyProperties.DesviadorSide, "desviador:side", "Lado: variable de lista", null, null, null),
                    (PickTowerSafetyProperties.DesviadorLength, "desviador:length", "Longitud", "in", "Entero par mayor de 8.", null),
                    (PickTowerSafetyProperties.DesviadorFirst, "desviador:first", "Primer nivel sobre el primer troquel", "in", "Entero par mayor de 8. Es el del piso.", null))
                : Array.Empty<SelectiveLinkedFieldItem>();

        bool IRackCadSafetyPanelHost.LinksSafetyByPost(string type)
            => _links.Offers(PickTowerSafetyProperties.BotaPost)
               && RackCadSafetyEdit.FamiliesOf(RackCadSafetySystem.PickTower).Any(family => SelectiveSafetyDefaults.IsType(family, type))
               && !SelectiveSafetyDefaults.IsType(type, SelectiveSafetyDefaults.GuiaType);

        // Only what the post has: nothing stands on the floor over a tunnel across, and no deflector goes where nothing is loaded. One with a link stays
        // in sight, so that it can be unlinked.
        IReadOnlyList<SelectiveLinkedFieldItem> IRackCadSafetyPanelHost.SafetyPostLinkedFields(string type, int post)
        {
            var name = "P" + (post + 1).ToString(System.Globalization.CultureInfo.InvariantCulture);
            var at = SelectivePlace.Post(post);
            bool Stands(PickTowerSide side) => PickTowerSafetyRules.StandsOnFloor(Draft, post, side);
            bool Shows(PropertyId measure, SelectivePlace place, bool has) => has || _editor.IsLinked(place.Of(measure));

            var fields = new List<(PropertyId Measure, string Key, string Label, string Unit, string Hint, SelectivePlace? At)>();
            void Add(PropertyId measure, SelectivePlace place, bool has, string key, string label, string unit = null, string hint = null)
            {
                if (Shows(measure, place, has)) fields.Add((measure, key, label, unit, hint, place));
            }

            if (SelectiveSafetyDefaults.IsType(type, SelectiveSafetyDefaults.BotaType))
                Add(PickTowerSafetyProperties.BotaPost, at, Stands(PickTowerSide.A) || Stands(PickTowerSide.B), "bota:" + name, "Botas en " + name, hint: "«Automático» es el lado general.");
            else if (SelectiveSafetyDefaults.IsType(type, SelectiveSafetyDefaults.LateralType))
                Add(PickTowerSafetyProperties.LateralPost, at, Stands(PickTowerSide.A) || Stands(PickTowerSide.B), "lateral:" + name, "Protector lateral en " + name);
            else if (SelectiveSafetyDefaults.IsType(type, SelectiveSafetyDefaults.DefensaType))
            {
                const string Hint = "Vacía = automática; 0 = sin defensa.";
                Add(PickTowerSafetyProperties.DefenseA, at, Stands(PickTowerSide.A), "defensa:" + name + ".A", "Defensa en el lado A de " + name, "in", Hint);
                Add(PickTowerSafetyProperties.DefenseB, at, Stands(PickTowerSide.B), "defensa:" + name + ".B", "Defensa en el lado B de " + name, "in", Hint);
            }
            else if (SelectiveSafetyDefaults.IsType(type, SelectiveSafetyDefaults.DesviadorType))
            {
                for (var level = 0; level < Draft.LevelCount; level++)
                {
                    var place = SelectivePlace.TowerPostLevel(post, level);
                    Add(PickTowerSafetyProperties.DesviadorLevel, place, PickTowerSafetyRules.TakesDeflector(Draft, post, level), "desviador:" + place.Name, "Desviador en " + place.Name);
                }
            }

            return Linked(fields.ToArray());
        }

        // «el vínculo de «Lado de las botas de P2»», as the question of removing a family says what goes with it.
        IReadOnlyList<string> IRackCadSafetyPanelHost.SafetyLinkLosses(string type)
            => _editor.LinkedElements
                .Where(element => SelectivePlace.BaseOf(element) != element && SelectiveSafetyDefaults.IsType(PickTowerSafetyProperties.FamilyOf(element), type))
                .Select(element => "el vínculo de «" + SelectiveLinkedPropertyLabels.Title(element) + "»").OrderBy(text => text, StringComparer.CurrentCulture).ToList();

        // Each field as the linkable one of the page; none when the variables were not read or the tower has not the piece.
        private IReadOnlyList<SelectiveLinkedFieldItem> Linked(params (PropertyId Measure, string Key, string Label, string Unit, string Hint, SelectivePlace? At)[] fields)
            => fields.Select(field => _links.Linkable(new DynamicFieldItem(SafetyKey + field.Key, field.Label, field.Unit ?? string.Empty, string.Empty, field.Hint ?? string.Empty, null),
                    field.Measure, field.At is { } at ? new[] { at } : null) as SelectiveElementFieldItem)
                .Where(item => item?.Linked != null).Select(item => item.Linked).ToList();
    }
}
