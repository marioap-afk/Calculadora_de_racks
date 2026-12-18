using System;
using System.Collections.Generic;
using System.Linq;
using RackCad.Application.CustomProperties;

namespace RackCad.UI.VentanaRackCad
{
    /// <summary>One entry of the list «Variable» of a custom property (I-74 Lote 19, ADR-0065); an empty id is «(ninguna)».</summary>
    public sealed record PropertyVariableOption(string VariableId, string Label);

    /// <summary>
    /// The list «Variable» of a table of custom properties (I-74 Lote 19, ADR-0065): «(ninguna)», the text variables of the drawing and, after
    /// them, the ones a property follows and the drawing does not have any more, so the list shows what the property holds.
    ///
    /// <para>
    /// The list is built only when the variables are read, and it is the same instance until then: a ComboBox whose list is replaced from its
    /// own commit closes AutoCAD.
    /// </para>
    /// </summary>
    internal sealed class PropertyVariableList
    {
        internal const string NoneLabel = "(ninguna)";

        internal const string MissingLabel = "(ya no está en el dibujo)";

        internal const string NotReadLabel = "(variable de texto sin leer)";

        internal const string MissingNote = "Su variable ya no está en el dibujo: la propiedad conserva su texto. Elige otra o «(ninguna)».";

        private static readonly IReadOnlyList<PropertyVariableOption> Empty = Array.Empty<PropertyVariableOption>();

        public PropertyTexts Texts { get; private set; } = PropertyTexts.Unknown;

        public IReadOnlyList<PropertyVariableOption> Options { get; private set; } = Empty;

        /// <summary>The list is shown only when there is something to choose, or a property that already follows a variable.</summary>
        public bool IsShown => Options.Count > 1;

        /// <summary>The variables were read (null: the same ones), or the rows are others: true when the list is another one.</summary>
        public bool Take(PropertyTexts texts, IEnumerable<CustomPropertyRowItem> rows)
        {
            if (texts != null && texts.IsKnown) Texts = texts;
            var options = new List<PropertyVariableOption> { new PropertyVariableOption(string.Empty, NoneLabel) };
            options.AddRange(Texts.Variables.Select(variable => new PropertyVariableOption(variable.VariableId, variable.Name)));
            foreach (var row in rows.Where(row => row.IsLinked))
                if (!options.Any(option => CustomPropertiesBatch.SameVariable(option.VariableId, row.VariableId)))
                    options.Add(new PropertyVariableOption(row.VariableId, Texts.IsKnown ? MissingLabel : NotReadLabel));
            if (options.Count == 1) options.Clear();
            if (options.SequenceEqual(Options)) return false;
            Options = options;
            return true;
        }

        /// <summary>Puts in each row that follows a variable the text of the variable, or says that the drawing does not have it any more.</summary>
        public void Describe(IEnumerable<CustomPropertyRowItem> rows)
        {
            foreach (var row in rows)
            {
                var text = row.IsLinked ? Texts.TextOf(row.VariableId) : null;
                if (text != null) row.Value = text;
                row.VariableNote = row.IsLinked && text == null && Texts.IsKnown ? MissingNote : string.Empty;
            }
        }

        /// <summary>The option of a row, with the spelling of its id in the list; empty for «(ninguna)».</summary>
        public string KeyOf(string variableId)
            => Options.FirstOrDefault(option => CustomPropertiesBatch.SameVariable(option.VariableId, variableId))?.VariableId ?? string.Empty;
    }
}
