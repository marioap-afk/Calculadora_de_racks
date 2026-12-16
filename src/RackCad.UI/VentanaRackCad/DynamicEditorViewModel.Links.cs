using System;
using System.Collections.Generic;
using System.Linq;
using RackCad.Application.Persistence;
using RackCad.Application.ProjectVariables;
using RackCad.Application.Systems.Dynamic;
using RackCad.Application.Systems.Selective;
using RackCad.Application.VentanaRackCad;
using RackCad.Domain.Systems.Dynamic;

namespace RackCad.UI.VentanaRackCad
{
    /// <summary>
    /// The fields of a Dinámico that a project variable or a formula can govern (I-74 Lotes 15 and 16, ADR-0064): the measures of «Lo esencial»,
    /// of the inspector of «Matriz», of the bed and of «Avanzado»; its boxes and its lists are in the part «Boxes». Each builder gives its field as always and says which elements it writes
    /// (<see cref="Linkable"/>); when the variables of the drawing were read, the field is the linkable one over those elements, all at once, with
    /// the same item and the same control as the Selectivo.
    /// </summary>
    public sealed partial class DynamicEditorViewModel
    {
        private readonly Dictionary<PropertyId, LinkedPropertyOptionsResult> _linkOptions = new Dictionary<PropertyId, LinkedPropertyOptionsResult>();
        private readonly Dictionary<string, SelectiveElementFieldItem> _linkItems = new Dictionary<string, SelectiveElementFieldItem>(StringComparer.Ordinal);
        private readonly List<string> _droppedFields = new List<string>();
        private bool _offersReopen;

        // The linkable field in the place of «field», which writes «measure» in those elements, or in the rack when there are none; «field» itself
        // when the variables were not read, or when there is no element. «byHand» is what a number typed in «Frentes» does: the new ones copy
        // the selected front, as always, and not the last one, as with a variable. Not «offered»: something else gives the value now.
        private DynamicFieldItem Linkable(DynamicFieldItem field, PropertyId measure, IEnumerable<SelectivePlace> places = null, Action<int> byHand = null, bool offered = true)
        {
            if (!_linkOptions.TryGetValue(measure, out var options)) return field;
            var asked = places?.ToList() ?? new List<SelectivePlace>();
            var elements = places != null ? _editor.ElementsOf(measure, asked) : _editor.ValueOf(measure).HasValue ? new[] { measure } : Array.Empty<PropertyId>();
            if (elements.Count == 0 || !offered)
            {
                if (_linkItems.Remove(field.Key, out var gone) && gone.Linked?.IsPending == true) Drop(gone.Linked.NamedLabel, gone.Error);
                return field;
            }

            if (!_linkItems.TryGetValue(field.Key, out var item)) _linkItems[field.Key] = item = new SelectiveElementFieldItem(field);
            var (refusal, written) = (item.Error, item.Linked?.NamedLabel);
            var dropped = item.Take(asked, elements, () => new SelectiveLinkedFieldItem(
                elements.Count == 1 ? elements[0] : measure, field.Key, field.Unit, _editor.StateOf(elements), options,
                (candidate, effective) => _editor.RefusalOf(elements, candidate, effective),
                (state, effective) => CanEdit && Equals(_editor.StateOf(elements), state) ? null : SayingTheRule(() => Apply(() =>
                {
                    if (byHand == null || state.IsReference || state.IsExpression)
                    {
                        _editor.SetSource(elements, state, effective);
                        return;
                    }

                    _editor.Unlink(elements);
                    byHand((int)Math.Round(effective));
                }, null)),
                LinkChanged, field.Label, UnknownTextOf(measure), () => Apply(() => _editor.Unlink(elements), null), OptionLabelOf(measure)));
            if (dropped) Drop(written, refusal);

            // That it varies with links is said by the line of its source.
            var now = _editor.StateOf(elements);
            item.Linked.Refresh(now, _editor.ValueOf(elements[0]) is double value && double.IsFinite(value) ? value : 0.0, now.VariesLinked ? string.Empty : now.IsVaried ? Varies : field.Hint,
                !CanEdit ? WritingText : !field.IsReadOnly ? null : string.IsNullOrWhiteSpace(field.Hint) ? "No se puede cambiar aquí." : field.Hint,
                canUnlink: CanEdit);
            return item;
        }

        private void Drop(string field, string refusal)
            => _droppedFields.Add("Se descartó lo escrito sin confirmar en «" + field + "»" + (refusal.Length == 0 ? "." : ": " + refusal));

        private static IEnumerable<SelectivePlace> PlacesOf(IEnumerable<(int Front, int Level)> cells)
            => cells.Select(cell => SelectivePlace.DynamicCell(cell.Front, cell.Level));

        private IEnumerable<SelectivePlace> PlacesOf(IEnumerable<DynamicEditorFront> fronts)
            => fronts.Select(front => SelectivePlace.DynamicFront(IndexOf(front)));

        /// <summary>The options of a field from the last read, for the names a design of the library writes its formulas with (ADR-0057).</summary>
        internal LinkedPropertyOptionsResult LinkedOptionsOf(PropertyId measure) => _linkOptions.TryGetValue(measure, out var options) ? options : null;

        /// <summary>The text of a linkable field is not confirmed: «Modificado», and no write of the editor runs.</summary>
        private bool LinkPending => _linkItems.Values.Any(item => item.Linked?.IsPending == true);

        // «<Título>: » + why of a linkable field with a live text: what every write boundary says while it is live; null when there is none.
        private string LinkPendingText => _linkItems.Values.FirstOrDefault(item => item.Linked?.IsPending == true)?.Linked.PendingText;

        // The text or the state of a linkable field changed: «Modificado» and the reasons of the boundaries follow it.
        private void LinkChanged()
        {
            RefreshDirty();
            RaiseState();
        }

        // «Descartar»: every field shows what the draft holds again, with no text of before.
        private void ResetLinks()
        {
            foreach (var item in _linkItems.Values) item.Linked?.Reset(_editor.StateOf(item.Elements));
        }

        // What was written and not confirmed in a field that is of other elements now; empty when nothing was dropped.
        private string TakeDropped()
        {
            var text = string.Join(" ", _droppedFields);
            _droppedFields.Clear();
            return text;
        }

        private static string Join(params string[] texts) => string.Join(" ", texts.Where(text => !string.IsNullOrWhiteSpace(text)));

        // ------------------------------------------------------------------ the variables of the drawing

        private void SetLinkOptions(IReadOnlyDictionary<PropertyId, LinkedPropertyOptionsResult> options)
        {
            foreach (var pair in options ?? new Dictionary<PropertyId, LinkedPropertyOptionsResult>())
            {
                if (pair.Value?.IsUsable == true) _linkOptions[pair.Key] = pair.Value;
            }

            // A link that was just made is named by the variable of the list.
            _editor.VariableName = variable => _linkOptions.Values.SelectMany(result => result.Options).FirstOrDefault(option => option.VariableId.Equals(variable))?.Name;
        }

        /// <summary>
        /// The variables of the drawing were read again: the fields offer the ones of now, and a text that was not confirmed stays. A draft that is
        /// not in the drawing as it is (a new rack, or one with changes) takes the values they give now; an editor with no changes shows the
        /// drawing, and if that changed the window already says it.
        /// </summary>
        internal void TakeVariables(ProjectVariablesReadResult registry)
        {
            var options = LinkedPropertyOptions.ForDynamic(registry, out var unreadable);
            if (unreadable != null || !CanEdit) return;
            SetLinkOptions(options);
            foreach (var item in _linkItems.Values)
            {
                if (item.Elements.Count > 0 && _linkOptions.TryGetValue(SelectivePlace.BaseOf(item.Elements[0]), out var now)) item.Linked?.TakeOptions(now);
            }

            SetOffersReopen(false);
            if ((_isNewRack || _dirty) && _editor.Design != null && _editor.LinkedElements.Count > 0)
            {
                var values = DynamicEffectiveDesign.Resolve(_editor.Design, registry, _editor.Catalog);
                if (!values.IsSuccess)
                {
                    Say("Una variable de este rack ya no da su valor: " + values.Error + " Cambia el valor en su campo, o elige otra variable.", error: true);
                }
                else if (TakeValues(values))
                {
                    return;
                }
            }

            Rebuild();
            UpdateDirty();
        }

        /// <summary>
        /// The draft takes the values its variables give now, as an edit over what it was opened with: «Descartar» goes back to that. False when
        /// they are the ones it has.
        /// </summary>
        internal bool TakeValues(EffectiveDesignResult<DynamicRackDesign> values)
        {
            if (values?.IsSuccess != true || !values.Changed) return false;
            var selection = CaptureSelection();
            _editor.LoadFrom(values.Design, _editor.Name, values.Variables);
            RestoreSelection(selection);
            Rebuild();
            UpdateDirty();
            Say(Join(RackDoorRules.ValuesTaken(values), TakeDropped()), error: false);
            return true;
        }

        // ------------------------------------------------------------------ «Volver a abrir»

        /// <summary>«Volver a abrir» makes sense for this draft: it was offered, and the rack is not in the drawing.</summary>
        public bool OffersReopen => _offersReopen && _isNewRack;

        /// <summary>Offers «Volver a abrir», which reads the variables again, until they are read.</summary>
        internal void OfferReopen() => SetOffersReopen(true);

        private void SetOffersReopen(bool value)
        {
            if (_offersReopen == value) return;
            _offersReopen = value;
            OnPropertyChanged(nameof(OffersReopen));
        }

        /// <summary>Why «Volver a abrir» has to wait; null when it can.</summary>
        internal string ReopenBlockedText() => CanEdit ? null : WritingText;

        /// <summary>AutoCAD did not write the draft: the reason, and its way out when its variables changed.</summary>
        internal void WriteRefused(RackDesignWritten written)
        {
            if (written.StaleDraft) OfferReopen();
            Say(written.Message, error: true);
        }

        // What a new rack says of a variable its read did not bring, and its way out; null in a rack of the drawing, which says the one of always.
        private string UnknownVariableText()
        {
            if (!_isNewRack) return null;
            OfferReopen();
            return "No está entre las variables que había al abrir este borrador. Si la acabas de crear, pulsa «Volver a abrir» y después Enter. Si no, elige una de la lista.";
        }
    }
}
