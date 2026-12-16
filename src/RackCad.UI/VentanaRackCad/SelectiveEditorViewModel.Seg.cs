using System;
using System.Collections.Generic;
using System.Linq;
using RackCad.Application.Catalogs;
using RackCad.Application.ProjectVariables;
using RackCad.Application.Systems.Selective;
using RackCad.Application.VentanaRackCad;
using RackCad.Domain.Systems.Selective;

namespace RackCad.UI.VentanaRackCad
{
    /// <summary>
    /// T4 seg (I-64, cuarta tanda, part «seg»; the prototype «seguridad», SG-01 to SG-08): the safety of a Selectivo is edited in «Extremos y
    /// seguridad» without the classic dialog. The table «Seguridad por poste» and the inspector of each family are the shared
    /// <see cref="RackCadSafetyPanelViewModel"/>; this is what the Selectivo gives it. What reads the BOM is counted, as the rest of the tab,
    /// once per recomposition and only while the tab is shown (P1-04): the panel is refreshed from <c>RaiseSafetyTab</c>.
    /// </summary>
    public sealed partial class SelectiveEditorViewModel : IRackCadSafetyPanelHost
    {
        private RackCadSafetyPanelViewModel _safetyPanel;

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

        /// <summary>The head of a card (T or P): the inspector shows that family.</summary>
        public void PickSafetyFamily(string type) => SafetyPanel.Pick(type);

        // Called by the safety tab when it is shown or the draft changed while it is shown; a panel not asked for yet is built when read.
        private void RefreshSafetyPanel() => _safetyPanel?.Refresh();

        RackCadSafetySystem IRackCadSafetyPanelHost.SafetySystem => RackCadSafetySystem.Selective;

        RackCatalog IRackCadSafetyPanelHost.SafetyCatalog => _editor.Catalog;

        bool IRackCadSafetyPanelHost.CanEditSafetyPanel => CanEdit && _editor.System != null;

        string IRackCadSafetyPanelHost.SafetyBlockedText => BlockedEditText;

        int IRackCadSafetyPanelHost.SafetyFondoCount => _editor.FondoCount;

        // The posts of the classic dialog: those of the fondo with the most fronts (RackSelectiveWindow.Safety_Click).
        int IRackCadSafetyPanelHost.SafetyPostCount => Enumerable.Range(0, _editor.FondoCount).Select(_editor.FrontCount).DefaultIfEmpty(0).Max() + 1;

        IReadOnlyList<SelectiveSafetySelection> IRackCadSafetyPanelHost.CopySafetyForPanel() => _editor.CopySafety();

        IReadOnlyList<RackCadSafetyRow> IRackCadSafetyPanelHost.SafetyRows()
        {
            RefreshSafetyCounts();
            return _safetyCounts.Rows;
        }

        IReadOnlyList<SelectiveParrillaPlan.Cell> IRackCadSafetyPanelHost.SafetyParrillaPlan
        {
            get
            {
                RefreshSafetyCounts();
                return _safetyCounts.ParrillaPlan;
            }
        }

        SelectiveDesviadorPlan.ClearanceIssue IRackCadSafetyPanelHost.SafetyDesviadorClearance
        {
            get
            {
                RefreshSafetyCounts();
                return _safetyCounts.DesviadorClearance;
            }
        }

        string IRackCadSafetyPanelHost.WriteSafety(Func<List<SelectiveSafetySelection>, string> edit, string notice)
        {
            var error = Apply(() =>
            {
                var copy = _editor.CopySafety().ToList();
                var refusal = edit(copy);
                if (refusal != null) return SelectiveDraftEdit.Refuse(refusal);
                _editor.ReplaceSafety(copy);
                return Done;
            });
            if (error == null && !string.IsNullOrWhiteSpace(notice)) SayChange(notice);
            OnSafetyChanged();
            return error;
        }

        // I-74 Lote 03 (Proposal V3 §4.3): the linkable fields of a family, the same instances in every refresh. Their state is not touched here:
        // the panel is also refreshed while the control commits, before the draft has the state (ReturnFamilyFields gives it back).
        // «el vínculo del tope de F2 · larguero 2 a «TOPE»», as the question of removing a family names the link of one of its fields.
        IReadOnlyList<string> IRackCadSafetyPanelHost.SafetyLinkLosses(string type)
            => _editor.LinkedBoxesOf(type).Select(box =>
            {
                var by = box.State.IsExpression ? "una fórmula"
                    : VariableNameOf(box.Property, box.State.Source.VariableId) is { } name ? "«" + name + "»"
                    : "una variable de proyecto";
                return "el vínculo " + (box.WithArticle.StartsWith("el ", StringComparison.Ordinal) ? "d" : "de ") + box.WithArticle + " a " + by;
            }).ToList();

        // ------------------------------------------------------------------ the fields by post a variable can govern (I-74 Lote 18)

        // The key of a field of the panel: «s:», its family and its post.
        private const string SafetyKey = "s:";

        bool IRackCadSafetyPanelHost.LinksSafetyByPost(string type)
            => _elementOptions.ContainsKey(SelectiveSafetyProperties.BotaPost)
               && (SelectiveSafetyDefaults.IsType(type, SelectiveSafetyDefaults.BotaType) || SelectiveSafetyDefaults.IsType(type, SelectiveSafetyDefaults.LateralType)
                   || SelectiveSafetyDefaults.IsType(type, SelectiveSafetyDefaults.DesviadorType));

        // The posts of the rack; the intermediate ones of a medio frente are chosen by hand in the table, as the Owner decided (decision 9).
        IReadOnlyList<SelectiveLinkedFieldItem> IRackCadSafetyPanelHost.SafetyPostLinkedFields(string type, int post)
        {
            var at = SelectivePlace.Post(post);
            if (SelectiveSafetyDefaults.IsType(type, SelectiveSafetyDefaults.BotaType))
                return PostField(SelectiveSafetyProperties.BotaPost, "bota:" + at.Name, "Botas en " + at.Name, "«Automático» es el lado general.", at);
            if (SelectiveSafetyDefaults.IsType(type, SelectiveSafetyDefaults.LateralType))
                return PostField(SelectiveSafetyProperties.LateralPost, "lateral:" + at.Name, "Protector lateral en " + at.Name, string.Empty, at);
            var levels = _editor.DesviadorLevelsPerPost();
            return Enumerable.Range(0, post < levels.Count ? levels[post] : 0).Select(level => SelectivePlace.PostLevel(post, level))
                .SelectMany(level => PostField(SelectiveSafetyProperties.DesviadorLevel, "desviador:" + level.Name, "Desviador en " + level.Name, string.Empty, level)).ToList();
        }

        // The field as the linkable one of the editor; none when the variables were not read or the rack has not the piece.
        private IReadOnlyList<SelectiveLinkedFieldItem> PostField(PropertyId measure, string key, string label, string hint, SelectivePlace at)
            => Linkable(new DynamicFieldItem(SafetyKey + key, label, string.Empty, string.Empty, hint, _ => null, !CanEdit), measure, new[] { at }) is SelectiveElementFieldItem { Linked: { } linked }
                ? new[] { linked }
                : Array.Empty<SelectiveLinkedFieldItem>();

        // The words of a side in its field: those of the table (SG-02), and what «Automático» is there.
        private string SideLabel(PropertyId property, string text)
        {
            var measure = SelectivePlace.BaseOf(property);
            return SafetySides.Of(text) is not { } side ? (measure == SelectiveSafetyProperties.BotaPost ? "Automático (el lado general)" : "Automático")
                : measure == SelectiveSafetyProperties.LateralPost ? RackCadSafetyWords.SideGuard(RackCadSafetySystem.Selective, side)
                : measure == SelectiveSafetyProperties.DesviadorSide ? RackCadSafetyWords.DeflectorSide(RackCadSafetySystem.Selective, side, _editor.FondoCount)
                : RackCadSafetyWords.Side(RackCadSafetySystem.Selective, side);
        }

        // The name of a variable among those an element of that measure is offered; null when it is not one of them.
        private string VariableNameOf(PropertyId element, VariableId variable)
        {
            if (!_elementOptions.TryGetValue(SelectivePlace.BaseOf(element), out var options)) return null;
            var name = options.Options?.FirstOrDefault(option => option.VariableId.Equals(variable))?.Name
                       ?? options.AuthoringContext?.Symbols.FirstOrDefault(symbol => symbol.VariableId.Equals(variable))?.Name;
            return string.IsNullOrWhiteSpace(name) ? null : name.Trim();
        }

        IReadOnlyList<SelectiveLinkedFieldItem> IRackCadSafetyPanelHost.SafetyLinkedFields(string type)
        {
            var items = new List<SelectiveLinkedFieldItem>();
            foreach (var field in _editor.FamilyFields(type))
            {
                if (!_linkedItems.TryGetValue(field.Property, out var item) || !_editor.CanLink(field.Property)) continue; // no options, or no one piece to follow: the literal field stays
                item.Refresh(null, _editor.EffectiveOf(field.Property) ?? 0.0, field.Hint, !CanEdit ? BlockedEditText : null);
                items.Add(item);
            }

            return items;
        }

        // After every write: a field of a family whose state changed (its element came or went) starts again on what the draft holds, so the
        // live text of an element that is not in the rack stops no write. The others keep theirs.
        private void ReturnFamilyFields()
        {
            var changed = false;
            foreach (var field in FamilyFields)
            {
                if (!_linkedItems.TryGetValue(field.Property, out var item) || Equals(item.Session.Committed, LinkedState(field.Property))) continue;
                item.Reset(LinkedState(field.Property));
                changed = true;
            }

            if (changed) LinkedChanged();
        }

        (int On, int Total, int Pieces) IRackCadSafetyPanelHost.CellFamily(string type)
        {
            var (on, total) = SelectiveSafetyView.CellsOn(_editor, type);
            RefreshSafetyCounts();
            var pieces = string.Equals(type, SelectiveSafetyDefaults.TopeType, StringComparison.Ordinal) ? _safetyCounts.Topes : _safetyCounts.Parrillas;
            return (on, total, pieces);
        }

        string IRackCadSafetyPanelHost.SafetyTopePendingNotice => SelectiveSafetyView.TopePendingNotice(_editor);

        bool IRackCadSafetyPanelHost.SafetyVariantOffered(string type, string elementId)
            => !string.Equals(type, SelectiveSafetyDefaults.TopeType, StringComparison.Ordinal) || SelectiveTopePlan.Fits(_editor?.System, _editor?.Catalog, elementId);

        string IRackCadSafetyPanelHost.SetCellFamilyEverywhere(string type, bool on) => SetFamilyEverywhere(type, on);

        void IRackCadSafetyPanelHost.ShowMatrix() => SelectedTab = 1;
    }
}
