#nullable enable
using System.Collections.Generic;
using System.Linq;
using RackCad.UI.VentanaRackCad;

namespace RackCad.UI.Tests
{
    /// <summary>
    /// I-74 Lote 23 (ADR-0068): the field of the variable of a list or of a box is under it («Variable…» of the list, or its button), and no
    /// longer one more field beside it. The tests find it there, by its key.
    /// </summary>
    internal static class ListVariables
    {
        internal static SelectiveLinkedFieldItem? Of(object? item) => item switch
        {
            SelectiveChoiceItem list => list.Variable,
            CabeceraCheckItem box => box.Variable,
            CamaChoiceItem list => list.Variable,
            CantileverChoiceItem list => list.Variable,
            CantileverSectionPickerItem picker => picker.Variable,
            RackCadSafetyCheckField box => box.Variable,
            _ => null,
        };

        internal static IEnumerable<SelectiveLinkedFieldItem> Under(IEnumerable<object?> items)
            => items.Select(Of).Where(variable => variable != null).Select(variable => variable!);

        internal static SelectiveLinkedFieldItem? Find(IEnumerable<object?> items, string key) => Under(items).SingleOrDefault(variable => variable.Key == key);

        internal static string[] Keys(IEnumerable<object?> items) => Under(items).Select(variable => variable.Key).ToArray();
    }
}
