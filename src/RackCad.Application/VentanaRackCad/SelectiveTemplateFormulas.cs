using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text.RegularExpressions;
using RackCad.Application.Expressions;
using RackCad.Application.Persistence;
using RackCad.Application.ProjectVariables;

namespace RackCad.Application.VentanaRackCad
{
    /// <summary>What a template keeps of its links: the formula of each one, by token, and the links it could not name.</summary>
    public sealed record SelectiveTemplateCapture(Dictionary<string, string> Formulas, IReadOnlyList<PropertyId> Unnamed);

    /// <summary>
    /// How a template opens in a drawing: the carrier with the links that apply here and its read, or none (<see cref="Document"/> null: it
    /// opens with its numbers), and what the window says about it.
    /// </summary>
    public sealed record SelectiveTemplatePlan(SelectivePalletDesignDocument Document, SelectiveDesignRead Read, string Notice);

    /// <summary>
    /// The links of a template of the library (I-74 Lote 05, ADR-0057). On save, each linked measure is written as its formula is typed, with
    /// the names of its variables; on open, each formula is typed again in the drawing where the template opens, with the same rules as by
    /// hand. A formula that does not hold there leaves the measure with the number of the template, and the window says which and why; a
    /// rule of the rack that the values of the drawing would break opens it with all its numbers, and says why (CD-L03-25).
    /// </summary>
    public static class SelectiveTemplateFormulas
    {
        /// <summary>
        /// The formulas of the links of <paramref name="finals"/>, written with the names <paramref name="optionsOf"/> offers for each measure
        /// (the same names the boxes of the editor show). A link one of whose variables has no name there is in <see cref="SelectiveTemplateCapture.Unnamed"/>.
        /// </summary>
        public static SelectiveTemplateCapture Capture(IReadOnlyDictionary<PropertyId, LinkedPropertyEditState> finals,
            Func<PropertyId, LinkedPropertyOptionsResult> optionsOf)
        {
            var formulas = new SortedDictionary<string, string>(StringComparer.Ordinal);
            var unnamed = new List<PropertyId>();
            foreach (var pair in finals ?? new Dictionary<PropertyId, LinkedPropertyEditState>())
            {
                var state = pair.Value;
                if (state == null || state.IsAbsent || state.IsVaried || state.Source.Kind == LinkedPropertySourceKind.Literal) continue;

                var expression = state.IsReference
                    ? BoundExpression.Reference(SymbolId.ProjectVariable(state.Source.VariableId.Value))
                    : state.Source.Expression;
                var symbols = optionsOf?.Invoke(SelectivePlace.BaseOf(pair.Key))?.AuthoringContext?.ExpressionContext.Symbols;
                var named = expression == null || symbols == null ? null : Named(expression, symbols);
                if (named == null)
                {
                    unnamed.Add(pair.Key);
                    continue;
                }

                formulas[pair.Key.Value] = "=" + ExpressionFormatter.Format(expression, named);
            }

            return new SelectiveTemplateCapture(formulas.Count == 0 ? null : new Dictionary<string, string>(formulas, StringComparer.Ordinal),
                SelectiveLinkedPropertyLabels.Ordered(unnamed).ToList());
        }

        // The variables the formula reads, alone: so a name another variable of this drawing shares is written bare, as it is typed, and never
        // with the identity that tells the two apart here (it does not exist in another drawing). Null when one has no name, or two of them
        // share one (the formula could not say which is which anywhere).
        private static SymbolTable Named(BoundExpression expression, SymbolTable symbols)
        {
            var entries = new List<SymbolEntry>();
            foreach (var symbol in BoundExpressionDependencies.DirectDependencies(expression))
            {
                if (!symbols.TryGet(symbol, out var entry) || string.IsNullOrWhiteSpace(entry.DisplayName)) return null;
                entries.Add(entry);
            }

            return entries.Select(entry => entry.DisplayName).Distinct(StringComparer.OrdinalIgnoreCase).Count() == entries.Count
                ? SymbolTable.Create(entries)
                : null;
        }

        /// <summary>
        /// Why a save refuses when some link cannot be named: its formula would be saved without the names that let it hold in another drawing
        /// (I-74 Lote 05). It does not happen with a read the editor shows; null when every link is named.
        /// </summary>
        public static string UnnamedRefusal(IReadOnlyList<PropertyId> unnamed)
            => unnamed == null || unnamed.Count == 0 ? null
                : RackDoorRules.Enumerate(SelectiveLinkedPropertyLabels.Grouped(unnamed, NameOf).Select(Quoted))
                  + (unnamed.Count == 1 ? " lee" : " leen")
                  + " una variable que no se puede nombrar sin dudas: hay otra con el mismo nombre, o el editor no la conoce. Si es lo primero,"
                  + " cambia el nombre de una de las dos en «Variables»; si no, cierra el editor, ábrelo otra vez y vuelve a guardar.";

        /// <summary>
        /// How <paramref name="template"/> opens as a new rack with that identity, with the variables of the drawing; null when it carries no
        /// formulas (it opens as any design). Nothing is written.
        /// </summary>
        public static SelectiveTemplatePlan Plan(SelectivePalletDesignDocument template, string rackId, string name, ProjectVariablesReadResult registry,
            SelectiveLinkedContext context)
        {
            if (template == null || !template.HasTemplateFormulas) return null;

            var accreditation = UsableProjectVariablesRegistry.Accredit(registry);
            if (!accreditation.IsUsable) return new SelectiveTemplatePlan(null, null, NumbersText(null) + " " + AgainText);

            var design = template.ToDomain();
            if (design == null) return new SelectiveTemplatePlan(null, null, NumbersText(null));

            var (finals, notices) = Typed(template.TemplateFormulas, accreditation.Registry, property =>
                context.Properties.TryGetDescriptor(property, out var row) && SelectiveLinkedValues.Value(row, design, context) is double value ? (row, value) : null);
            if (finals.Count == 0) return new SelectiveTemplatePlan(null, null, Join(notices));

            SelectiveCopyPlan copy;
            try
            {
                var photo = new SelectiveDraftSnapshot(null, name, design, RackDoorRules.ResolveCopy(design, context.Products), finals,
                    Products: context.Products);
                copy = SelectiveDoorInsertion.PlanCopy(photo, rackId, name, registry, context, offerUnlink: false);
            }
            catch (Exception ex)
            {
                return new SelectiveTemplatePlan(null, null, NumbersText(ex.Message));
            }

            if (!copy.CanCopy || copy.Read == null) return new SelectiveTemplatePlan(null, null, NumbersText(copy.Reason));
            notices.Add(copy.Notice);
            return new SelectiveTemplatePlan(copy.Document, copy.Read, Join(notices));
        }

        /// <summary>
        /// The formulas of a template typed again in this drawing, with the same rules as by hand (ADR-0057 §3), for any system: the links that
        /// hold, over the number the template has, and what is said of the others. <paramref name="at"/> gives the row and the number of a field;
        /// null when the rack does not have it, and then there is nothing to link.
        /// </summary>
        internal static (Dictionary<PropertyId, LinkedPropertyEditState> Finals, List<string> Notices) Typed(
            IReadOnlyDictionary<string, string> formulas, UsableProjectVariablesRegistry registry, Func<PropertyId, (LinkedPropertyRow Row, double Value)?> at)
        {
            var finals = new Dictionary<PropertyId, LinkedPropertyEditState>();
            var missing = new List<(PropertyId Property, string Why)>();
            foreach (var pair in formulas.OrderBy(pair => pair.Key, StringComparer.Ordinal))
            {
                if (string.IsNullOrWhiteSpace(pair.Value) || !PropertyId.TryParse(pair.Key, out var property) || at(property) is not var (row, value)) continue;

                // A formula the template saved: the rule of the Lote 26 that a count has no unit does not drop it (ADR-0080).
                var authored = new LinkedPropertyExpressionAuthoring(LinkedPropertyAuthoringContext.For(row, registry), judgesUnits: false).Run(pair.Value);
                if (!authored.Succeeded)
                {
                    missing.Add((property, WhyText(pair.Value, authored.Diagnostics, row.Domain, value, NamesAnotherType(pair.Value, row.VariableType, registry))));
                    continue;
                }

                switch (authored.Shape.Kind)
                {
                    case CanonicalShapeKind.DirectReference:
                        finals[property] = LinkedPropertyEditState.Reference(value, VariableId.Parse(authored.Shape.Reference.Key));
                        break;
                    case CanonicalShapeKind.Expression:
                        finals[property] = LinkedPropertyEditState.Expression(value, authored.Expression);
                        break;
                }
            }

            // Several elements that stay the same way are one («Ancho de tarima (8 celdas)»), as the notices of a copy (ADR-0056).
            var notices = (from item in missing
                           group item.Property by item.Why into same
                           let titles = SelectiveLinkedPropertyLabels.Grouped(SelectiveLinkedPropertyLabels.Ordered(same), NameOf).Select(Quoted).ToList()
                           select RackDoorRules.Enumerate(titles) + (titles.Count == 1 ? " queda con " : " quedan con ") + same.Key).ToList();
            return (finals, notices);
        }

        /// <summary>How the links of a template that opened with its numbers come back: «Volver a abrir» does not bring them.</summary>
        public const string AgainText = "Para traer sus vínculos, ábrela otra vez de la biblioteca cuando se puedan leer las variables.";

        /// <summary>The template opened with all its numbers and none of its links, and why.</summary>
        public static string NumbersText(string why)
            => "La plantilla se abrió con sus números, sin sus vínculos" + (string.IsNullOrWhiteSpace(why) ? "." : ": " + why.Trim().TrimEnd('.') + ".");

        // «3 in: su fórmula «=CLA» nombra una variable que no existe en este dibujo.»; a yes/no keeps «Sí» or «No» (I-74 Lote 06).
        // A name the field does not know may be there with a type no formula of it reads (a text, a list): «no existe» would send to create it again.
        // Followed by a parenthesis it is a function, not that name (ADR-0067 §2).
        private static bool NamesAnotherType(string formula, VariableType type, UsableProjectVariablesRegistry registry)
            => registry.Targets().Any(target => !string.IsNullOrWhiteSpace(target.Name) && !VariableTypes.EntersFormulaOf(type, target.VariableType)
                && Regex.IsMatch(formula ?? string.Empty, @"(?<!\w)" + Regex.Escape(target.Name.Trim()) + @"(?!\w|\s*\()", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant));

        private static string WhyText(string formula, IReadOnlyList<LinkedPropertyEditDiagnostic> diagnostics, LinkedPropertyDomain domain, double value, bool otherType)
        {
            var head = LinkedPropertyDomains.Text(domain, value) + ": su fórmula «" + (formula ?? string.Empty).Trim() + "»";
            switch (diagnostics?.FirstOrDefault()?.Code)
            {
                case LinkedPropertyEditDiagnosticCode.OnlyAVariable:
                    return head + " no es solo el nombre de una variable de su lista."; // I-74 Lote 07
                case LinkedPropertyEditDiagnosticCode.OtherResultKind: // I-74 Lote 22 (ADR-0067 §5)
                    return head + (domain == LinkedPropertyDomain.YesNo
                        ? " da un número en este dibujo, y ahí va una condición."
                        : " da Sí o No en este dibujo, y ahí va un número.");
                case LinkedPropertyEditDiagnosticCode.Condition:
                    return head + " mezcla en este dibujo números y condiciones, o no está bien escrita.";
                case LinkedPropertyEditDiagnosticCode.OtherType: // I-74 Lote 08 (ADR-0060 §2)
                    return head + " nombra una variable de otro tipo en este dibujo.";
                case LinkedPropertyEditDiagnosticCode.NoUnit: // I-74 Lote 26 (ADR-0080)
                    return head + " escribe una unidad, y es una cantidad sin unidad.";
                case LinkedPropertyEditDiagnosticCode.UnknownSymbol:
                    return head + (otherType ? " nombra una variable de otro tipo en este dibujo." : " nombra una variable que no existe en este dibujo.");
                case LinkedPropertyEditDiagnosticCode.AmbiguousName:
                    return head + " nombra una variable que en este dibujo tiene más de una con ese nombre.";
                case LinkedPropertyEditDiagnosticCode.DependencyFailed:
                    return head + " depende de una variable que en este dibujo no tiene un valor válido.";
                case LinkedPropertyEditDiagnosticCode.Domain:
                case LinkedPropertyEditDiagnosticCode.Evaluation:
                    return head + " no da un valor válido con las variables de este dibujo.";
                default:
                    return head + " no es válida en este dibujo.";
            }
        }

        internal static string Join(IEnumerable<string> notices)
        {
            var text = string.Join(" ", notices.Where(notice => !string.IsNullOrWhiteSpace(notice)).Select(notice => notice.Trim()));
            return text.Length == 0 ? null : text;
        }

        private static string NameOf(PropertyId property) => SelectiveLinkedPropertyLabels.Title(property) ?? property.ToString();
        private static string Quoted(string title) => "«" + title + "»";
        private static string Num(double value) => value.ToString("0.######", CultureInfo.InvariantCulture);
    }
}
