using System;
using System.Collections.Generic;
using System.Linq;
using RackCad.Application.ProjectVariables;
using RackCad.Application.Systems.Selective;
using RackCad.Application.VentanaRackCad;

namespace RackCad.UI.VentanaRackCad
{
    /// <summary>
    /// The fields of the fondos, the fronts, the cells and the posts that can be linked (I-74 Lote 04, ADR-0056). Each builder gives its field
    /// as always and says which elements it writes (<see cref="Linkable"/>); when the read carried the options of that measure, the field is the
    /// linkable one over those elements, all at once. It is the same item, by its key, while the window draws it.
    /// </summary>
    public sealed partial class SelectiveEditorViewModel
    {
        private readonly Dictionary<PropertyId, LinkedPropertyOptionsResult> _elementOptions = new Dictionary<PropertyId, LinkedPropertyOptionsResult>();
        private readonly Dictionary<string, SelectiveElementFieldItem> _elementItems = new Dictionary<string, SelectiveElementFieldItem>();
        private readonly HashSet<string> _elementsDrawn = new HashSet<string>();
        private readonly List<string> _droppedFields = new List<string>();

        private IEnumerable<int> AllFondos => Enumerable.Range(0, _editor.FondoCount);

        // «known»: only the measures that had options when the editor opened. A field keeps the kind it opened with, as the ones of «Lo esencial»:
        // a draft opened without variables (they could not be read) stays so after it is inserted.
        private void TakeElementOptions(SelectiveDesignRead read, bool known = false)
        {
            foreach (var measure in _editor.ElementMeasures)
            {
                if ((!known || _elementOptions.ContainsKey(measure)) && OptionsOf(read, measure) is { IsUsable: true } options) _elementOptions[measure] = options;
            }
        }

        // The linkable field in the place of «field», which writes «measure» in those elements; «field» itself with no options or no element.
        // «whole»: a field of the whole rack, where the elements a shorter fondo does not have are nothing to say.
        private DynamicFieldItem Linkable(DynamicFieldItem field, PropertyId measure, IEnumerable<SelectivePlace> places, bool whole = false)
        {
            var asked = places.ToList();
            var elements = _editor.ElementsOf(measure, asked);
            if (elements.Count == 0 || !_elementOptions.TryGetValue(measure, out var options)) return field;

            _elementsDrawn.Add(field.Key);
            if (!_elementItems.TryGetValue(field.Key, out var item)) _elementItems[field.Key] = item = new SelectiveElementFieldItem(field);
            var omitted = whole ? 0 : asked.Count - elements.Count;
            var refusal = item.Error;
            var dropped = item.Take(asked, elements, () => new SelectiveLinkedFieldItem(
                elements.Count == 1 ? elements[0] : measure, field.Key, field.Unit, _editor.StateOf(elements), options,
                (candidate, effective) => _editor.AdmitLinked(elements, candidate, effective),
                (state, effective) => Equals(_editor.StateOf(elements), state) ? null
                    : WriteLinked(() => _editor.SetLinkedSource(elements, state, effective), omitted, ReducesOf(measure)),
                LinkedChanged, field.Label, UnknownTextOf(measure),
                () => WriteLinked(() => _editor.Unlink(elements)), OptionLabelOf(measure)));
            if (dropped) _droppedFields.Add("Se descartó lo escrito sin confirmar en «" + (item.Linked?.NamedLabel ?? field.Label) + "»" + (refusal.Length == 0 ? "." : ": " + refusal));

            // That it varies with links is said by the line of its source.
            var now = _editor.StateOf(elements);
            item.Linked.Refresh(now, _editor.EffectiveOf(elements[0]) ?? 0.0, now.VariesLinked ? string.Empty : now.IsVaried ? Varies : field.Hint,
                !field.IsReadOnly ? null : !CanEdit ? BlockedEditText : string.IsNullOrWhiteSpace(field.Hint) ? "No se puede cambiar aquí." : field.Hint,
                canUnlink: CanEdit);
            return item;
        }

        // The elements the window draws no more (a fondo or a post that left) are forgotten, with what was written in their fields.
        private void ForgetElementsNotDrawn()
        {
            foreach (var key in _elementItems.Keys.Where(key => !_elementsDrawn.Contains(key) && !key.StartsWith(SafetyKey, StringComparison.Ordinal)).ToList()) _elementItems.Remove(key);

            // I-74 Lote 18: the fields of the posts in «Extremos y seguridad» are drawn by its panel, one post at a time: they leave with their
            // family, their post or their level, and what was written in one is said.
            foreach (var key in _elementItems.Keys.Where(key => key.StartsWith(SafetyKey, StringComparison.Ordinal)).ToList())
            {
                var item = _elementItems[key];
                if (item.Elements.All(element => _editor.EffectiveOf(element).HasValue)) continue;
                _elementItems.Remove(key);
                if (item.Linked?.IsPending == true)
                    _droppedFields.Add("Se descartó lo escrito sin confirmar en «" + item.Linked.NamedLabel + "»" + (item.Error.Length == 0 ? "." : ": " + item.Error));
            }
        }

        private static IEnumerable<SelectivePlace> CellPlaces(IEnumerable<SelectiveMatrixPosition> cells, IEnumerable<int> fondos)
            => fondos.SelectMany(fondo => cells.Select(at => SelectivePlace.Cell(fondo, at.FrontIndex, at.LevelIndex)));

        private static IEnumerable<SelectivePlace> FrontPlaces(IEnumerable<int> fronts, IEnumerable<int> fondos)
            => fondos.SelectMany(fondo => fronts.Select(front => SelectivePlace.Front(fondo, front)));

        /// <summary>
        /// The options this editor offers for <paramref name="measure"/> (a property, or the measure of an element), from its last read; null when
        /// its field is literal. I-74 Lote 05 (ADR-0057): the names a template of the library writes its formulas with.
        /// </summary>
        internal LinkedPropertyOptionsResult LinkedOptionsOf(PropertyId measure)
            => _linkedItems.TryGetValue(measure, out var item) ? item.OptionsResult
                : _elementOptions.TryGetValue(measure, out var options) ? options : null;

        // Every linkable field starts again on what the draft holds («Descartar», a confirmed write), with the options of that read.
        private void ResetLinked(SelectiveDesignRead confirmed = null)
        {
            foreach (var pair in _linkedItems) pair.Value.Reset(LinkedState(pair.Key), OptionsOf(confirmed, pair.Key));
            TakeElementOptions(confirmed, known: true);
            foreach (var item in _elementItems.Values)
            {
                item.Linked.Reset(_editor.StateOf(item.Elements), OptionsOf(confirmed, SelectivePlace.BaseOf(item.Elements[0])));
            }
        }
    }
}
