using System;
using System.Collections.Generic;
using System.Linq;
using RackCad.Application.Catalogs;
using RackCad.Application.Persistence;
using RackCad.Application.ProjectVariables;
using RackCad.Application.Systems.Selective;
using RackCad.Application.VentanaRackCad;

namespace RackCad.UI.VentanaRackCad
{
    /// <summary>What the editor of a system answers to its linkable fields (I-74 Lote 17): <see cref="DraftLinkFields"/>.</summary>
    internal interface IDraftLinkHost
    {
        LinkedDraftEditor LinkDraft { get; }

        RackCatalog LinkCatalog { get; }

        bool CanEditLinks { get; }

        /// <summary>Why nothing can be edited now: AutoCAD is writing the rack.</summary>
        string LinkWaitText { get; }

        /// <summary>The rack is not in the drawing: «Volver a abrir» reads the variables again for it.</summary>
        bool IsDraftOfNewRack { get; }

        void OfferReopen();

        /// <summary>Runs a change of the draft made through a linkable field; null, or why it was not done.</summary>
        string WriteLink(Action change);

        /// <summary>The text or the state of a field changed: «Modificado» and the reasons of the boundaries follow it.</summary>
        void LinkChanged();

        /// <summary>The field shown beside a box or a list is another one.</summary>
        void LinkPlaced(string name);

        /// <summary>How this system calls the sides of its pieces («Salida», «Entrada/Salida»).</summary>
        string SideLabel(PropertyId measure, string text);

        // ------------------------------------------------------------------ what the window asks of it

        /// <summary>The draft offers «Volver a abrir».</summary>
        bool OffersReopen { get; }

        /// <summary>Why «Volver a abrir» has to wait; null when it can.</summary>
        string ReopenBlockedText();

        /// <summary>The variables of its drawing were read again.</summary>
        void TakeVariables(ProjectVariablesReadResult registry);

        string Message { get; }

        bool MessageIsError { get; }

        void Say(string text, bool error);
    }

    /// <summary>
    /// The fields of a Dinámico or a Push Back that a project variable or a formula can govern (I-74 Lotes 15 to 17, ADR-0064). Each builder of
    /// the editor gives its field as always and says which elements it writes (<see cref="Linkable"/>); when the variables of the drawing were
    /// read, the field is the linkable one over those elements, all at once, with the same item and the same control as the Selectivo. A box stays as
    /// it is, with the field of its variable beside it (<see cref="LinkBeside"/>): while a variable governs it, it shows what the variable says and
    /// is not changed by hand. A list has «Variable…» as its last option, which shows the field under it (<see cref="WithVariable"/>; Lote 23).
    /// </summary>
    internal sealed class DraftLinkFields
    {
        private const string Varies = "Varía";

        private readonly IDraftLinkHost _host;
        private readonly Dictionary<PropertyId, LinkedPropertyOptionsResult> _options = new Dictionary<PropertyId, LinkedPropertyOptionsResult>();
        private readonly Dictionary<string, SelectiveElementFieldItem> _items = new Dictionary<string, SelectiveElementFieldItem>(StringComparer.Ordinal);
        private readonly Dictionary<PropertyId, DynamicFieldItem> _beside = new Dictionary<PropertyId, DynamicFieldItem>();
        private readonly List<string> _dropped = new List<string>();

        internal DraftLinkFields(IDraftLinkHost host)
        {
            _host = host ?? throw new ArgumentNullException(nameof(host));
        }

        private LinkedDraftEditor Draft => _host.LinkDraft;

        /// <summary>
        /// The linkable field in the place of <paramref name="field"/>, which writes <paramref name="measure"/> in those elements, or in the rack
        /// when there are none; <paramref name="field"/> itself when the variables were not read, or when there is no element.
        /// <paramref name="byHand"/> is what a number typed in it does where it is not the same as what a variable does: the new fronts copy the
        /// selected one, as always, and not the last one. Not <paramref name="offered"/>: something else gives the value now.
        /// </summary>
        internal DynamicFieldItem Linkable(
            DynamicFieldItem field, PropertyId measure, IEnumerable<SelectivePlace> places = null, Action<double> byHand = null, bool offered = true)
        {
            if (!_options.TryGetValue(measure, out var options)) return field;
            var asked = places?.ToList() ?? new List<SelectivePlace>();
            var elements = places != null ? Draft.ElementsOf(measure, asked) : Draft.ValueOf(measure).HasValue ? new[] { measure } : Array.Empty<PropertyId>();
            if (elements.Count == 0 || !offered)
            {
                if (_items.Remove(field.Key, out var gone) && gone.Linked?.IsPending == true) Drop(gone.Linked.NamedLabel, gone.Error);
                return field;
            }

            if (!_items.TryGetValue(field.Key, out var item)) _items[field.Key] = item = new SelectiveElementFieldItem(field);
            var (refusal, written) = (item.Error, item.Linked?.NamedLabel);
            var dropped = item.Take(asked, elements, () => new SelectiveLinkedFieldItem(
                elements.Count == 1 ? elements[0] : measure, field.Key, field.Unit, Draft.StateOf(elements), options,
                (candidate, effective) => Draft.RefusalOf(elements, candidate, effective),
                (state, effective) => _host.CanEditLinks && Equals(Draft.StateOf(elements), state) ? null : _host.WriteLink(() =>
                {
                    if (byHand == null || state.IsReference || state.IsExpression)
                    {
                        Draft.SetSource(elements, state, effective);
                        return;
                    }

                    Draft.Unlink(elements);
                    byHand(effective);
                }),
                _host.LinkChanged, field.Label, UnknownTextOf(measure), () => _host.WriteLink(() => Draft.Unlink(elements)), OptionLabelOf(measure))
            {
                KeepsRefusedText = true,
            });
            if (dropped) Drop(written, refusal);
            item.Rename(field.Label); // the same elements, called otherwise when the rack comes to have a side B or stops having it
            item.Linked.Rename(field.Label);

            // That it varies with links is said by the line of its source.
            var now = Draft.StateOf(elements);
            item.Linked.Refresh(now, Draft.ValueOf(elements[0]) is double value && double.IsFinite(value) ? value : 0.0,
                now.VariesLinked ? string.Empty : now.IsVaried ? Varies : field.Hint,
                !_host.CanEditLinks ? _host.LinkWaitText : !field.IsReadOnly ? null : string.IsNullOrWhiteSpace(field.Hint) ? "No se puede cambiar aquí." : field.Hint,
                canUnlink: _host.CanEditLinks);
            return item;
        }

        // ------------------------------------------------------------------ the field beside a box, or under a list

        /// <summary>The field of the variable of a box; null when the read carried no variables, or the rack has no such thing.</summary>
        internal DynamicFieldItem Beside(PropertyId property) => _beside.TryGetValue(property, out var item) ? item : null;

        /// <summary>The box of the rack can be changed by hand: no variable governs it.</summary>
        internal bool ByHand(PropertyId property) => _host.CanEditLinks && !Draft.IsLinked(property);

        /// <summary>
        /// The field of the variable of a box or a list; null when there is nothing to link. <paramref name="locked"/> says what decides it now,
        /// when it is not a variable and cannot be one, and <paramref name="hint"/> what there is to know of it.
        /// </summary>
        internal DynamicFieldItem LinkBeside(string key, string label, PropertyId property, IEnumerable<SelectivePlace> places = null, string locked = null, string hint = null,
            string unit = null, bool offered = true)
            => Linkable(new DynamicFieldItem(key, label, unit ?? string.Empty, string.Empty, locked ?? hint ?? string.Empty, null, locked != null || !_host.CanEditLinks),
                property, places, offered: offered) as SelectiveElementFieldItem;

        internal void PlaceBeside(PropertyId property, DynamicFieldItem item, string name)
        {
            if (ReferenceEquals(Beside(property), item)) return;
            _beside[property] = item;
            _host.LinkPlaced(name);
        }

        /// <summary>
        /// A list with «Variable…», of the rack or of those elements (I-74 Lote 23, ADR-0068). With no field (the variables were not read) what a
        /// variable gives is only read.
        /// </summary>
        internal SelectiveChoiceItem WithVariable(SelectiveChoiceItem list, string key, PropertyId property, IReadOnlyCollection<SelectivePlace> places = null, string locked = null,
            string unit = null, Func<string, string> keeps = null)
        {
            var label = VariableTypes.IsChoice(LinkedDraftEditor.VariableTypeOf(property)) ? SelectiveEditorViewModel.ChoiceLinkLabel : list.Label;
            if (LinkBeside(key, label, property, places, locked, unit: unit) is { } variable) return list.WithVariable(variable, keeps);
            if (places == null ? Draft.IsLinked(property) : places.Count > 0 && places.All(place => Draft.IsLinked(place.Of(property))))
                list.SetGoverned(SelectiveEditorViewModel.GovernedListText);
            return list;
        }

        // ------------------------------------------------------------------ what was written and is not confirmed

        /// <summary>The text of a linkable field is not confirmed: «Modificado», and no write of the editor runs.</summary>
        internal bool Pending => _items.Values.Any(item => item.Linked?.IsPending == true);

        /// <summary>«&lt;Título&gt;: » + why of a linkable field with a live text: what every write boundary says while it is live; null when there is none.</summary>
        internal string PendingText => _items.Values.FirstOrDefault(item => item.Linked?.IsPending == true)?.Linked.PendingText;

        private void Drop(string field, string refusal)
            => _dropped.Add("Se descartó lo escrito sin confirmar en «" + field + "»" + (refusal.Length == 0 ? "." : ": " + refusal));

        /// <summary>
        /// The fields whose key starts with <paramref name="prefix"/> and whose elements left the rack go with them, also the ones nothing shows now; and
        /// those <paramref name="offered"/> says are in the rack and cannot be written now (I-79 Lote 10).
        /// </summary>
        internal void DropGone(string prefix, Func<PropertyId, bool> offered = null)
        {
            foreach (var key in _items.Keys.Where(key => key.StartsWith(prefix, StringComparison.Ordinal)).ToList())
            {
                if (_items[key] is not { } item || item.Elements.All(element => Draft.ValueOf(element).HasValue && offered?.Invoke(element) != false)) continue;
                _items.Remove(key);
                if (item.Linked?.IsPending == true) Drop(item.Linked.NamedLabel, item.Error);
            }
        }

        /// <summary>
        /// The fields whose key <paramref name="which"/> takes go, and what was written in them and not confirmed is said: their elements are others now,
        /// as the cells of the levels above a level that leaves a template (I-74 Lote 24).
        /// </summary>
        internal void DropWhere(Func<string, bool> which)
        {
            foreach (var key in _items.Keys.Where(which).ToList())
            {
                var item = _items[key];
                _items.Remove(key);
                if (item?.Linked?.IsPending == true) Drop(item.Linked.NamedLabel, item.Error);
            }
        }

        /// <summary>What was written and not confirmed in the field of <paramref name="measure"/> goes: it does not apply to the rack of now, and it could not be confirmed.</summary>
        internal void Forget(PropertyId measure)
        {
            foreach (var item in _items.Values)
            {
                if (item.Linked?.IsPending != true || item.Elements.Count == 0 || !SelectivePlace.BaseOf(item.Elements[0]).Equals(measure)) continue;
                Drop(item.Linked.NamedLabel, item.Error);
                item.Linked.Reset(Draft.StateOf(item.Elements));
            }
        }

        /// <summary>What was written and not confirmed in a field that is of other elements now; empty when nothing was dropped.</summary>
        internal string TakeDropped()
        {
            var text = string.Join(" ", _dropped);
            _dropped.Clear();
            return text;
        }

        /// <summary>«Descartar»: every field shows what the draft holds again, with no text of before.</summary>
        internal void Reset()
        {
            foreach (var item in _items.Values) item.Linked?.Reset(Draft.StateOf(item.Elements));
        }

        internal static string Join(params string[] texts) => string.Join(" ", texts.Where(text => !string.IsNullOrWhiteSpace(text)));

        // ------------------------------------------------------------------ the variables of the drawing

        /// <summary>The variables of the drawing were read with this measure: its field can be linked.</summary>
        internal bool Offers(PropertyId measure) => _options.ContainsKey(measure);

        /// <summary>The options of a field from the last read, for the names a design of the library writes its formulas with (ADR-0057).</summary>
        internal LinkedPropertyOptionsResult OptionsOf(PropertyId measure) => _options.TryGetValue(measure, out var options) ? options : null;

        /// <summary>The fields offer the variables of this read, and a text that was not confirmed stays.</summary>
        internal void SetOptions(IReadOnlyDictionary<PropertyId, LinkedPropertyOptionsResult> options)
        {
            foreach (var pair in options ?? new Dictionary<PropertyId, LinkedPropertyOptionsResult>())
            {
                if (pair.Value?.IsUsable == true) _options[pair.Key] = pair.Value;
            }

            // A link that was just made is named by the variable of the list.
            Draft.VariableName = variable => _options.Values.SelectMany(result => result.Options).FirstOrDefault(option => option.VariableId.Equals(variable))?.Name;
            foreach (var item in _items.Values)
            {
                if (item.Elements.Count > 0 && _options.TryGetValue(SelectivePlace.BaseOf(item.Elements[0]), out var now)) item.Linked?.TakeOptions(now);
            }
        }

        // What a new rack says of a variable its read did not bring, and its way out; null in a rack of the drawing, which says the one of always.
        private Func<string> UnknownTextOf(PropertyId measure)
        {
            var type = LinkedDraftEditor.VariableTypeOf(measure);
            return () =>
            {
                if (!_host.IsDraftOfNewRack) return null;
                _host.OfferReopen();
                return type == VariableType.Boolean ? SelectiveEditorViewModel.UnknownYesNoText
                    : VariableTypes.IsChoice(type) ? SelectiveEditorViewModel.UnknownChoiceText
                    : "No está entre las variables que había al abrir este borrador. Si la acabas de crear, pulsa «Volver a abrir» y después Enter. Si no, elige una de la lista.";
            };
        }

        private Func<string, string> OptionLabelOf(PropertyId measure)
        {
            var type = LinkedDraftEditor.VariableTypeOf(measure);
            if (type == VariableType.ChoiceSide) return text => _host.SideLabel(measure, text); // the words of this system
            return VariableTypes.IsChoice(type) ? text => SelectiveChoiceOffers.Label(type, text, _host.LinkCatalog) : null;
        }
    }
}
