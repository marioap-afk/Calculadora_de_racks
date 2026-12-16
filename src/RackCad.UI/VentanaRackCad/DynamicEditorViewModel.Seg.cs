using System;
using System.Collections.Generic;
using System.Linq;
using RackCad.Application.Catalogs;
using RackCad.Application.ProjectVariables;
using RackCad.Application.Systems.Dynamic;
using RackCad.Application.Systems.Selective;
using RackCad.Application.VentanaRackCad;
using RackCad.Domain.Systems.Selective;

namespace RackCad.UI.VentanaRackCad
{
    /// <summary>
    /// T4 seg (I-64, cuarta tanda, part «seg»; the prototype «seguridad», SG-01 to SG-07): the safety of a Dinámico is edited in «Extremos y
    /// seguridad» without the classic dialog. The table «Seguridad por poste» and the inspector of each family are the shared
    /// <see cref="RackCadSafetyPanelViewModel"/>; this is what the Dinámico gives it, with its own words for the sides («Salida / Entrada»,
    /// SG-02). The table is rebuilt with the summary every recomposition counts already (<c>RebuildSafety</c>).
    /// </summary>
    public sealed partial class DynamicEditorViewModel : IRackCadSafetyPanelHost
    {
        private RackCadSafetyPanelViewModel _safetyPanel;
        private IReadOnlyList<RackCadSafetyRow> _safetyRows = Array.Empty<RackCadSafetyRow>();

        /// <summary>The editable table by post and the inspector of the families («Variante y medidas»).</summary>
        public RackCadSafetyPanelViewModel SafetyPanel
        {
            get
            {
                if (_safetyPanel == null)
                {
                    _safetyPanel = new RackCadSafetyPanelViewModel(this) { SayAction = Say };
                    _safetyPanel.Refresh();
                }

                return _safetyPanel;
            }
        }

        /// <summary>The head of the card of the guide: the inspector shows its family.</summary>
        public void PickSafetyFamily(string type) => SafetyPanel.Pick(type);

        // A recomposition counted the safety post by post: the rows of the table come from that same summary.
        private void RebuildSafetyPanel(IReadOnlyList<DynamicPostSafetyRow> summary)
        {
            _safetyRows = _editor.System == null || _editor.Catalog == null
                ? Array.Empty<RackCadSafetyRow>()
                : DynamicSafetyRows.Build(_editor.System, _editor.Catalog, summary);
            DropGoneSafety();
            _safetyPanel?.Refresh();
        }

        private void RefreshSafetyPanel() => _safetyPanel?.Refresh();

        RackCadSafetySystem IRackCadSafetyPanelHost.SafetySystem => RackCadSafetySystem.Dynamic;

        RackCatalog IRackCadSafetyPanelHost.SafetyCatalog => _editor.Catalog;

        bool IRackCadSafetyPanelHost.CanEditSafetyPanel => CanEdit && _editor.System != null;

        string IRackCadSafetyPanelHost.SafetyBlockedText => WritingText;

        int IRackCadSafetyPanelHost.SafetyFondoCount => 1;

        int IRackCadSafetyPanelHost.SafetyPostCount => _safetyRows.Count > 0 ? _safetyRows.Count : _editor.SafetyPostCount;

        IReadOnlyList<SelectiveSafetySelection> IRackCadSafetyPanelHost.CopySafetyForPanel() => _editor.CopySafety();

        IReadOnlyList<RackCadSafetyRow> IRackCadSafetyPanelHost.SafetyRows() => _safetyRows;

        IReadOnlyList<SelectiveParrillaPlan.Cell> IRackCadSafetyPanelHost.SafetyParrillaPlan => Array.Empty<SelectiveParrillaPlan.Cell>();

        SelectiveDesviadorPlan.ClearanceIssue IRackCadSafetyPanelHost.SafetyDesviadorClearance => null;

        string IRackCadSafetyPanelHost.WriteSafety(Func<List<SelectiveSafetySelection>, string> edit, string notice)
        {
            if (!CanEdit)
            {
                Say(WritingText, error: true);
                return WritingText;
            }

            var copy = _editor.CopySafety().ToList();
            var refusal = edit(copy);
            if (refusal != null) return refusal;
            var error = Apply(() => _editor.ReplaceSafety(copy), null);
            if (error == null && !string.IsNullOrWhiteSpace(notice)) Say(notice, error: false);
            return error;
        }

        // The guide of the entrance: the active cells with it, the active cells, and the pieces the BOM counts (a pair per cell).
        (int On, int Total, int Pieces) IRackCadSafetyPanelHost.CellFamily(string type)
        {
            if (!SelectiveSafetyDefaults.IsType(type, SelectiveSafetyDefaults.GuiaType)) return (0, 0, 0);
            var cells = ActiveCells().ToList();
            var guides = new HashSet<(int, int)>(_editor.GuideCells);
            return (cells.Count(guides.Contains), cells.Count, _safetyRows.Sum(r => r.Guides));
        }

        string IRackCadSafetyPanelHost.SetCellFamilyEverywhere(string type, bool on)
        {
            if (!SelectiveSafetyDefaults.IsType(type, SelectiveSafetyDefaults.GuiaType)) return null;
            if (on) GuideEverywhere();
            else GuideNowhere();
            return MessageIsError ? Message : null;
        }

        void IRackCadSafetyPanelHost.ShowMatrix() => SelectedTab = 1;

        // ------------------------------------------------------------------ the fields a variable can govern (I-74 Lote 16, ADR-0064)

        // A link of the side guard of a post takes the rack out of the rule of the ends, as its box does, and that is said with the same words.
        private string SayingTheRule(Func<string> write)
        {
            bool ByRule() => RackCadSafetyEdit.Selected(_editor.SafetySelections, _editor.Catalog, SelectiveSafetyDefaults.LateralType) is { } lateral
                             && RackCadSafetyEdit.LateralFollowsRule(lateral, RackCadSafetySystem.Dynamic);
            var rule = ByRule();
            var error = write();
            if (error == null && rule && !ByRule()) Say(Join(Message, RackCadSafetyPanelViewModel.LateralByPostText), error: false);
            return error;
        }

        // The key of a field: «s:» + its family, and the key of the one by hand it goes with, when there is one.
        private const string SafetyKey = "s:";

        IReadOnlyList<SelectiveLinkedFieldItem> IRackCadSafetyPanelHost.SafetyLinkedFields(string type)
            => SelectiveSafetyDefaults.IsType(type, SelectiveSafetyDefaults.BotaType) ? Linked(
                    (DynamicSafetyProperties.BotaVariant, "bota:variante", "Variante", null, null, null),
                    (DynamicSafetyProperties.BotaSide, "bota:side", "Lado general: variable de lista", null, null, null))
                : SelectiveSafetyDefaults.IsType(type, SelectiveSafetyDefaults.LateralType) ? Linked(
                    (DynamicSafetyProperties.LateralVariant, "lateral:variante", "Variante", null, null, null))
                : SelectiveSafetyDefaults.IsType(type, SelectiveSafetyDefaults.DesviadorType) ? Linked(
                    (DynamicSafetyProperties.DesviadorVariant, "desviador:variante", "Variante", null, null, null),
                    (DynamicSafetyProperties.DesviadorSide, "desviador:side", "Lado: variable de lista", null, null, null),
                    (DynamicSafetyProperties.DesviadorLength, "desviador:length", "Longitud", "in", "Entero par mayor de 8.", null),
                    (DynamicSafetyProperties.DesviadorFirst, "desviador:first", "Primer nivel sobre el primer troquel", "in",
                        "Entero par mayor de 8. N1 existe aunque no haya larguero a piso.", null))
                : Array.Empty<SelectiveLinkedFieldItem>();

        bool IRackCadSafetyPanelHost.LinksSafetyByPost(string type)
            => _linkOptions.ContainsKey(DynamicSafetyProperties.BotaPost)
               && RackCadSafetyEdit.FamiliesOf(RackCadSafetySystem.Dynamic).Any(family => SelectiveSafetyDefaults.IsType(family, type))
               && !SelectiveSafetyDefaults.IsType(type, SelectiveSafetyDefaults.GuiaType);

        IReadOnlyList<SelectiveLinkedFieldItem> IRackCadSafetyPanelHost.SafetyPostLinkedFields(string type, int post)
        {
            var name = "P" + (post + 1).ToString(System.Globalization.CultureInfo.InvariantCulture);
            var at = SelectivePlace.Post(post);
            if (SelectiveSafetyDefaults.IsType(type, SelectiveSafetyDefaults.BotaType))
                return Linked((DynamicSafetyProperties.BotaPost, "bota:" + name, "Botas en " + name, null, "«Automático» es el lado general.", at));
            if (SelectiveSafetyDefaults.IsType(type, SelectiveSafetyDefaults.LateralType))
                return Linked((DynamicSafetyProperties.LateralPost, "lateral:" + name, "Protector lateral en " + name, null, null, at));
            if (SelectiveSafetyDefaults.IsType(type, SelectiveSafetyDefaults.DefensaType))
            {
                const string Hint = "Vacía = automática; 0 = sin defensa.";
                return Linked((DynamicSafetyProperties.DefenseExit, "defensa:" + name + ".S", "Defensa en salida en " + name, "in", Hint, at),
                    (DynamicSafetyProperties.DefenseEntrance, "defensa:" + name + ".E", "Defensa en entrada en " + name, "in", Hint, at));
            }

            var levels = _editor.DeflectorLevelsPerPost();
            return Linked(Enumerable.Range(0, post < levels.Count ? levels[post] : 0).Select(level => (
                DynamicSafetyProperties.DesviadorLevel, "desviador:" + SelectivePlace.PostLevel(post, level).Name, "Desviador en " + SelectivePlace.PostLevel(post, level).Name,
                (string)null, (string)null, (SelectivePlace?)SelectivePlace.PostLevel(post, level))).ToArray());
        }

        // «el vínculo de «Lado de las botas de P2»», as the question of removing a family says what goes with it.
        IReadOnlyList<string> IRackCadSafetyPanelHost.SafetyLinkLosses(string type)
            => _editor.LinkedElements
                .Where(element => SelectivePlace.BaseOf(element) != element && SelectiveSafetyDefaults.IsType(DynamicSafetyProperties.FamilyOf(element), type))
                .Select(element => "el vínculo de «" + SelectiveLinkedPropertyLabels.Title(element) + "»").OrderBy(text => text, StringComparer.CurrentCulture).ToList();

        // Each field as the linkable one of the editor; none when the variables were not read or the rack has not the piece.
        private IReadOnlyList<SelectiveLinkedFieldItem> Linked(params (PropertyId Measure, string Key, string Label, string Unit, string Hint, SelectivePlace? At)[] fields)
            => fields.Select(field => Linkable(new DynamicFieldItem(SafetyKey + field.Key, field.Label, field.Unit ?? string.Empty, string.Empty, field.Hint ?? string.Empty, null, !CanEdit),
                    field.Measure, field.At is { } at ? new[] { at } : null) as SelectiveElementFieldItem)
                .Where(item => item?.Linked != null).Select(item => item.Linked).ToList();

        // A family, a post or a level that left takes its fields, also the ones the inspector does not show now.
        private void DropGoneSafety()
        {
            foreach (var key in _linkItems.Keys.Where(key => key.StartsWith(SafetyKey, StringComparison.Ordinal)).ToList())
            {
                if (_linkItems[key] is not { } item || item.Elements.All(element => _editor.ValueOf(element).HasValue)) continue;
                _linkItems.Remove(key);
                if (item.Linked?.IsPending == true) Drop(item.Linked.NamedLabel, item.Error);
            }
        }
    }
}
