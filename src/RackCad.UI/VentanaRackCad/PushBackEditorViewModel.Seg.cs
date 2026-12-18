using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using RackCad.Application.Catalogs;
using RackCad.Application.ProjectVariables;
using RackCad.Application.Systems.Selective;
using RackCad.Application.VentanaRackCad;
using RackCad.Domain.Systems.PushBack;
using RackCad.Domain.Systems.Selective;

namespace RackCad.UI.VentanaRackCad
{
    /// <summary>
    /// T5 pb, PB-S03 (SG-09: Push Back adopts the design of the fourth batch): the safety of a Push Back is edited in «Extremos y seguridad»
    /// without the classic dialog. The table «Seguridad por poste» and the inspector of each family are the shared
    /// <see cref="RackCadSafetyPanelViewModel"/>, with the words of Push Back («Entrada/Salida / Posterior», SG-02) and its authority by side
    /// (I-42). Every write goes to a copy of the safety of the draft (<see cref="PushBackSafetyCopy"/>), as the classic dialog writes it
    /// (<see cref="PushBackSafetyEdit"/>), and the draft takes the copy and is recomposed; a refusal writes nothing.
    /// </summary>
    public sealed partial class PushBackEditorViewModel : IPushBackSafetyPanelHost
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

        // Every recomposition: the rows of the table are counted again as the BOM of Push Back counts them.
        private void RebuildSafetyPanel()
        {
            _safetyRows = _draft.System == null ? Array.Empty<RackCadSafetyRow>() : _draft.SafetyRows();
            _links.DropGone(SafetyKey); // I-74 Lote 17: a family or a post that left takes its fields, also the ones the inspector does not show now
            _safetyPanel?.Refresh();
        }

        RackCadSafetySystem IRackCadSafetyPanelHost.SafetySystem => RackCadSafetySystem.PushBack;

        RackCatalog IRackCadSafetyPanelHost.SafetyCatalog => _draft.Catalog;

        bool IRackCadSafetyPanelHost.CanEditSafetyPanel => CanEdit && _draft.System != null;

        string IRackCadSafetyPanelHost.SafetyBlockedText => WritingText;

        int IRackCadSafetyPanelHost.SafetyFondoCount => 1;

        int IRackCadSafetyPanelHost.SafetyPostCount => _draft.SafetyPostCount;

        IReadOnlyList<SelectiveSafetySelection> IRackCadSafetyPanelHost.CopySafetyForPanel() => _draft.CopySafety().Safety;

        IReadOnlyList<RackCadSafetyRow> IRackCadSafetyPanelHost.SafetyRows() => _safetyRows;

        IReadOnlyList<SelectiveParrillaPlan.Cell> IRackCadSafetyPanelHost.SafetyParrillaPlan => Array.Empty<SelectiveParrillaPlan.Cell>();

        SelectiveDesviadorPlan.ClearanceIssue IRackCadSafetyPanelHost.SafetyDesviadorClearance => null;

        string IRackCadSafetyPanelHost.WriteSafety(Func<List<SelectiveSafetySelection>, string> edit, string notice)
            => ((IPushBackSafetyPanelHost)this).WritePushBackSafety(copy => edit(copy.Safety), notice);

        // Push Back has no family of the cells in the panel: its rear tope has its own card (and «T» in «Matriz»).
        (int On, int Total, int Pieces) IRackCadSafetyPanelHost.CellFamily(string type) => (0, 0, 0);

        string IRackCadSafetyPanelHost.SetCellFamilyEverywhere(string type, bool on) => null;

        void IRackCadSafetyPanelHost.ShowMatrix() => SelectedTab = MatrixTabIndex;

        bool IPushBackSafetyPanelHost.SafetyTwoSided => _draft.IsTwoSided;

        PushBackSafetyCopy IPushBackSafetyPanelHost.CopyPushBackSafety() => _draft.CopySafety();

        IReadOnlyList<int> IPushBackSafetyPanelHost.SafetyDesviadorLevels => _draft.DesviadorLevelsPerPost();

        IReadOnlyList<SelectiveSafetySelection> IPushBackSafetyPanelHost.ResolvedSafety()
            => _draft.System?.Structure?.SafetySelections?.Where(s => s != null).ToList() ?? new List<SelectiveSafetySelection>();

        string IPushBackSafetyPanelHost.WritePushBackSafety(Func<PushBackSafetyCopy, string> edit, string notice)
        {
            if (!CanEdit)
            {
                Say(WritingText, error: true);
                return WritingText;
            }

            var copy = _draft.CopySafety();
            string refusal;
            try
            {
                refusal = edit(copy);
            }
            catch (InvalidOperationException ex)
            {
                refusal = ex.Message;
            }

            if (refusal != null) return refusal;
            var linked = _draft.LinkedElements.ToList();
            var error = Apply(() => _draft.ReplaceSafety(copy), null);
            if (error != null) return error;

            // I-74 Lote 17: a piece taken away by hand takes its variables, and nothing asked before in the botas of a side («Ninguno»).
            var left = linked.Except(_draft.LinkedElements).Select(element => "«" + SelectiveLinkedPropertyLabels.Title(element) + "»").OrderBy(text => text, StringComparer.CurrentCulture).ToList();
            var leaving = left.Count == 0 ? null : (left.Count == 1 ? "Se fue el vínculo de " : "Se fueron los vínculos de ") + string.Join(", ", left) + ".";
            if (!string.IsNullOrWhiteSpace(notice) || leaving != null) Say(Join(notice, leaving), error: false);
            return null;
        }

        // ------------------------------------------------------------------ the fields a variable can govern (I-74 Lote 17, ADR-0064)

        // The key of a field: «s:» + its family, and the key of the one by hand it goes with, when there is one.
        private const string SafetyKey = "s:";

        // A link of the side guard of a post takes the rack out of the rule of the ends, as its list does, and that is said with the same words.
        private string SayingTheRule(Func<string> write)
        {
            bool ByRule() => RackCadSafetyEdit.Selected(_draft.State.SafetySelections, _draft.Catalog, SelectiveSafetyDefaults.LateralType) is { } lateral
                             && PushBackSafetyEdit.LateralFollowsRule(lateral);
            var rule = ByRule();
            var error = write();
            if (error == null && rule && !ByRule()) Say(Join(Message, RackCadSafetyPanelViewModel.LateralByPostText), error: false);
            return error;
        }

        // The sides of the rack that keep links, and how a field says of which one it is.
        private IEnumerable<PushBackSide> LinkedSides() => _draft.Sides().Where(HoldsLinks);

        private string OfSide(PushBackSide side) => IsTwoSided ? " · lado " + SideLetter(side) : string.Empty;

        IReadOnlyList<SelectiveLinkedFieldItem> IRackCadSafetyPanelHost.SafetyLinkedFields(string type)
            => SelectiveSafetyDefaults.IsType(type, SelectiveSafetyDefaults.BotaType)
                ? Linked(LinkedSides().SelectMany(side => new (PropertyId, string, string, string, string, SelectivePlace?)[]
                {
                    (PushBackSafetyProperties.BotaVariant, "bota:" + (side == PushBackSide.A ? "variant" : "typeB"), "Tipo de protector" + OfSide(side) + ": variable de lista",
                        null, null, SelectivePlace.Side((int)side)),
                    (PushBackSafetyProperties.BotaGeneral, "bota:general" + SideLetter(side), "Ubicación general" + OfSide(side) + ": variable de lista",
                        null, "«Automático» es el pasillo de este lado.", SelectivePlace.Side((int)side)),
                }).ToArray())
                : SelectiveSafetyDefaults.IsType(type, SelectiveSafetyDefaults.LateralType) ? Linked(
                    (PushBackSafetyProperties.LateralVariant, "lateral:variant", "Variante: variable de lista", null, null, null))
                : SelectiveSafetyDefaults.IsType(type, SelectiveSafetyDefaults.DesviadorType) ? Linked(
                    (PushBackSafetyProperties.DesviadorVariant, "desviador:variant", "Variante: variable de lista", null, null, null),
                    (PushBackSafetyProperties.DesviadorLength, "desviador:length", "Longitud", "in", "Entero par mayor de 8.", null),
                    (PushBackSafetyProperties.DesviadorFirst, "desviador:first", "Primer nivel sobre el primer troquel", "in",
                        "Entero par mayor de 8. N1 existe aunque no haya larguero a piso.", null))
                : Array.Empty<SelectiveLinkedFieldItem>();

        // Only while the rack has the piece: with «Ninguno», the posts have nothing to give to a variable.
        bool IRackCadSafetyPanelHost.LinksSafetyByPost(string type)
            => _links.Offers(PushBackSafetyProperties.BotaPost)
               && (SelectiveSafetyDefaults.IsType(type, SelectiveSafetyDefaults.BotaType)
                       ? _draft.ElementsOf(PushBackSafetyProperties.BotaVariant, LinkedSides().Select(side => SelectivePlace.Side((int)side))).Count > 0
                   : SelectiveSafetyDefaults.IsType(type, SelectiveSafetyDefaults.DefensaType)
                       ? _draft.ElementsOf(PushBackSafetyProperties.Defense, new[] { SelectivePlace.SidePost(0, 0) }).Count > 0
                   : SelectiveSafetyDefaults.IsType(type, SelectiveSafetyDefaults.LateralType) ? _draft.ValueOf(PushBackSafetyProperties.LateralVariant).HasValue
                   : SelectiveSafetyDefaults.IsType(type, SelectiveSafetyDefaults.DesviadorType) && _draft.ValueOf(PushBackSafetyProperties.DesviadorVariant).HasValue);

        IReadOnlyList<SelectiveLinkedFieldItem> IRackCadSafetyPanelHost.SafetyPostLinkedFields(string type, int post)
        {
            var name = "P" + (post + 1).ToString(CultureInfo.InvariantCulture);
            string Of(PushBackSide side) => IsTwoSided ? " del lado " + SideLetter(side) : string.Empty;
            if (SelectiveSafetyDefaults.IsType(type, SelectiveSafetyDefaults.BotaType))
                return Linked(LinkedSides().Select(side => ((PropertyId, string, string, string, string, SelectivePlace?))(PushBackSafetyProperties.BotaPost,
                    "bota:" + SideLetter(side) + "." + name, "Botas" + Of(side) + " en " + name, null, "«Automático» es la ubicación general.", SelectivePlace.SidePost((int)side, post))).ToArray());
            if (SelectiveSafetyDefaults.IsType(type, SelectiveSafetyDefaults.LateralType))
                return Linked((PushBackSafetyProperties.LateralPost, "lateral:" + name, "Protector lateral en " + name, null, null, SelectivePlace.Post(post)));
            if (SelectiveSafetyDefaults.IsType(type, SelectiveSafetyDefaults.DefensaType))
            {
                const string Hint = "Vacía = automática; 0 = sin defensa.";
                var copy = _draft.CopySafety();

                // A side whose aisle does not reach that post has no defense there, as its cell of the table says.
                return IsTwoSided
                    ? Linked(LinkedSides().Select(side => (Side: side, At: SelectivePlace.SidePost((int)side, post)))
                        .Where(end => copy.HasFace(end.Side, post) || _draft.IsLinked(end.At.Of(PushBackSafetyProperties.Defense)))
                        .Select(end => ((PropertyId, string, string, string, string, SelectivePlace?))(PushBackSafetyProperties.Defense,
                            "defensa:" + SideLetter(end.Side) + "." + name, "Defensa" + Of(end.Side) + " en " + name, "in", Hint, end.At)).ToArray())
                    : Linked(
                        (PushBackSafetyProperties.Defense, "defensa:" + name + ".S", "Defensa en Entrada/Salida en " + name, "in", Hint, SelectivePlace.SidePost(0, post)),
                        (PushBackSafetyProperties.DefenseRear, "defensa:" + name + ".E", "Defensa en Posterior en " + name, "in", Hint, SelectivePlace.Post(post)));
            }

            var levels = _draft.DesviadorLevelsPerPost();
            return Linked(Enumerable.Range(0, post < levels.Count ? levels[post] : 0).Select(level => (
                PushBackSafetyProperties.DesviadorLevel, "desviador:" + SelectivePlace.PostLevel(post, level).Name, "Desviador en " + SelectivePlace.PostLevel(post, level).Name,
                (string)null, (string)null, (SelectivePlace?)SelectivePlace.PostLevel(post, level))).ToArray());
        }

        // «el vínculo de «Lado del protector lateral de P2»», as the question of removing a family says what goes with it.
        IReadOnlyList<string> IRackCadSafetyPanelHost.SafetyLinkLosses(string type)
            => _draft.LinkedElements
                .Where(element => SelectivePlace.BaseOf(element) != element && SelectiveSafetyDefaults.IsType(PushBackSafetyProperties.FamilyOf(element), type))
                .Select(element => "el vínculo de «" + SelectiveLinkedPropertyLabels.Title(element) + "»").OrderBy(text => text, StringComparer.CurrentCulture).ToList();

        // Each field as the linkable one of the editor; none when the variables were not read or the rack has not the piece.
        private IReadOnlyList<SelectiveLinkedFieldItem> Linked(params (PropertyId Measure, string Key, string Label, string Unit, string Hint, SelectivePlace? At)[] fields)
            => fields.Select(field => Linkable(new DynamicFieldItem(SafetyKey + field.Key, field.Label, field.Unit ?? string.Empty, string.Empty, field.Hint ?? string.Empty, null, !CanEdit),
                    field.Measure, field.At is { } at ? new[] { at } : null) as SelectiveElementFieldItem)
                .Where(item => item?.Linked != null).Select(item => item.Linked).ToList();
    }
}
