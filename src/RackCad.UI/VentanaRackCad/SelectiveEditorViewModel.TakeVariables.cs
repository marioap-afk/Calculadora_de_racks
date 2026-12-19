using System.Linq;
using RackCad.Application.Persistence;
using RackCad.Application.ProjectVariables;
using RackCad.Application.Systems.Selective;
using RackCad.Application.VentanaRackCad;

namespace RackCad.UI.VentanaRackCad
{
    /// <summary>
    /// I-74 Lote 25: the variables of the drawing were read again (the page «Variables» wrote them, or read them again), so the Selectivo open in
    /// the window offers the ones of now, as a Dinámico and a Push Back do since the Lotes 15 and 17. Before, its fields kept the options of the
    /// moment it opened: a variable made after that did not come up with «=», and «=NAME» was refused as a variable that does not exist, until
    /// the rack was closed and opened again (the Owner saw it in «Peralte del poste»).
    /// </summary>
    public sealed partial class SelectiveEditorViewModel
    {
        /// <summary>
        /// The fields offer the variables of <paramref name="registry"/>, and a text that was not confirmed stays. A field that opened literal (the
        /// variables could not be read then) stays literal, as it says; the values of the draft do not change: only what a field can choose. A
        /// field whose link would lose the value it gives (its variable is gone) keeps the options it has, so unlinking it leaves the number it
        /// shows (CD-L03-O1): it takes the new ones when it is unlinked and the rack opened again, as before.
        /// </summary>
        internal void TakeVariables(ProjectVariablesReadResult registry)
        {
            if (registry == null || _loadError != null) return;
            var context = _editor.LinkedContext.WithDimensionStyles(_drawingStyles);
            foreach (var pair in _linkedItems) pair.Value.TakeOptionsKeepingTheValue(LinkedPropertyOptions.ForProperty(pair.Key, registry, context));

            foreach (var measure in _elementOptions.Keys.ToList())
            {
                if (LinkedPropertyOptions.ForProperty(measure, registry, context) is { IsUsable: true } options) _elementOptions[measure] = options;
            }

            foreach (var item in _elementItems.Values)
            {
                if (item.Elements.Count > 0 && _elementOptions.TryGetValue(SelectivePlace.BaseOf(item.Elements[0]), out var options)) item.Linked.TakeOptionsKeepingTheValue(options);
            }

            Rebuild();
        }
    }
}
