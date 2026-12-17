using RackCad.Application.Expressions;
using RackCad.Application.Systems.Selective;
using RackCad.Domain.Systems.Selective;

namespace RackCad.Application.ProjectVariables
{
    /// <summary>
    /// The domain a linkable property declares for the value that governs it (I-74 Lote 02, Proposal V3 §2; ADR-0043 D2). It is DATA of
    /// its descriptor, not a rule: the judgement is <see cref="LinkedPropertyDomains.Accepts"/>, a pure function.
    /// </summary>
    public enum LinkedPropertyDomain
    {
        /// <summary>A finite number greater than zero (the post peralte).</summary>
        Positive,

        /// <summary>A finite number greater than or equal to zero (the two holguras, like their literal).</summary>
        NonNegative,

        /// <summary>An even whole number of inches above eight (the two measures of the desviador).</summary>
        EvenIntegerAbove8,

        /// <summary>Yes (1) or no (0): a yes/no of the rack, governed by a variable Sí/No (I-74 Lote 06, ADR-0058).</summary>
        YesNo,

        /// <summary>
        /// One option of a list (I-74 Lote 07, ADR-0059): a choice of the rack, governed by a variable of its list. The value is the number
        /// its option travels with inside RackCad (<see cref="ChoiceCodes"/>); whether the option is offered in that rack is judged where
        /// the rack is (<c>SelectiveChoiceOffers</c>).
        /// </summary>
        Choice,

        // I-74 Lote 08 (ADR-0060): the domains of a number with no unit, said with no inches.

        /// <summary>A number with no unit greater than zero (the text scale).</summary>
        PositiveNumber,

        /// <summary>A whole number greater than or equal to one (the fronts, the levels, the pallets per level, the parrillas per level).</summary>
        WholeAtLeast1,

        /// <summary>A whole number of fondos, from 1 to <see cref="SelectiveRackDefaults.MaxDepthCount"/>, as its field.</summary>
        FondoCount,

        // I-74 Lote 15 (ADR-0064): the two domains the structure of the Dinámico asks for.

        /// <summary>A whole number greater than or equal to two (the positions of fondo of a front of a Dinámico, as its field).</summary>
        WholeAtLeast2,

        /// <summary>A weight in kilograms, greater than or equal to zero (the weight of the pallet): a number, said with its «kg».</summary>
        Weight,

        // I-74 Lote 16: the bed of a Dinámico.

        /// <summary>A whole number of inches greater than or equal to one (the pitch of the rollers, which hang on the troqueles).</summary>
        WholeInches,

        /// <summary>A number with no unit of length greater than or equal to zero (the slope of the bed, in inches per foot).</summary>
        NonNegativeNumber,

        /// <summary>A whole number greater than or equal to zero (the connection punches above the base of a Cantilever, I-74 Lote 20).</summary>
        WholeAtLeast0,
    }

    /// <summary>
    /// The one judgement of a linked value against the domain its descriptor declares (I-74 Lote 02, Proposal V3 §§2, 4.4; L-02).
    /// </summary>
    public static class LinkedPropertyDomains
    {
        /// <summary>
        /// True when <paramref name="value"/> is admissible for a property of <paramref name="domain"/>: always finite, and greater than
        /// zero for <see cref="LinkedPropertyDomain.Positive"/>, greater than or equal to zero (negative zero included) for
        /// <see cref="LinkedPropertyDomain.NonNegative"/> or what the desviador itself accepts for
        /// <see cref="LinkedPropertyDomain.EvenIntegerAbove8"/>. A domain this version does not know admits nothing.
        /// </summary>
        public static bool Accepts(LinkedPropertyDomain domain, double value)
        {
            if (double.IsNaN(value) || double.IsInfinity(value))
            {
                return false;
            }

            return domain switch
            {
                LinkedPropertyDomain.Positive => value > 0.0,
                LinkedPropertyDomain.NonNegative => value >= 0.0,
                LinkedPropertyDomain.EvenIntegerAbove8 => SelectiveDesviadorPlan.IsValidEvenAbove8(value),
                LinkedPropertyDomain.YesNo => value == VariableTypes.Yes || value == VariableTypes.No,
                LinkedPropertyDomain.Choice => ChoiceCodes.TryText(value, out _),
                LinkedPropertyDomain.PositiveNumber => value > 0.0,
                // The bounds are those of the whole number it is: 0.9999999999999999 is 1, and the page shows 1.
                LinkedPropertyDomain.WholeAtLeast1 => IsWhole(value) && System.Math.Round(value) >= 1.0,
                LinkedPropertyDomain.WholeAtLeast2 => IsWhole(value) && System.Math.Round(value) >= 2.0,
                LinkedPropertyDomain.Weight => value >= 0.0,
                LinkedPropertyDomain.WholeInches => IsWhole(value) && System.Math.Round(value) >= 1.0,
                LinkedPropertyDomain.NonNegativeNumber => value >= 0.0,
                LinkedPropertyDomain.WholeAtLeast0 => IsWhole(value) && System.Math.Round(value) >= 0.0,
                LinkedPropertyDomain.FondoCount => IsWhole(value) && System.Math.Round(value) >= 1.0 && System.Math.Round(value) <= SelectiveRackDefaults.MaxDepthCount,
                _ => false,
            };
        }

        // A whole number, and one an int holds: a count is written in an int. A formula that gives one through a division of lengths can land a
        // hair away from it (1219.2 mm / 24 in = 2.0000000000000004); within a millionth it is that whole number, the one the page shows and
        // the one the writers put (they round).
        private static bool IsWhole(double value)
            => !double.IsNaN(value) && System.Math.Abs(value - System.Math.Round(value)) < WholeTolerance && value <= int.MaxValue;

        private const double WholeTolerance = 1e-6;

        /// <summary>True for the domains of a whole number: the value is written rounded, so it is compared as the whole number it is.</summary>
        internal static bool IsWholeNumber(LinkedPropertyDomain domain)
            => domain is LinkedPropertyDomain.WholeAtLeast1 or LinkedPropertyDomain.WholeAtLeast2 or LinkedPropertyDomain.FondoCount
                or LinkedPropertyDomain.WholeInches or LinkedPropertyDomain.WholeAtLeast0;

        /// <summary>True for the domains of a number with no unit (I-74 Lote 08, ADR-0060): their value is said with no inches.</summary>
        public static bool IsUnitless(LinkedPropertyDomain? domain)
            => domain is LinkedPropertyDomain.PositiveNumber or LinkedPropertyDomain.WholeAtLeast1 or LinkedPropertyDomain.FondoCount
                or LinkedPropertyDomain.WholeAtLeast2 or LinkedPropertyDomain.Weight or LinkedPropertyDomain.NonNegativeNumber
                or LinkedPropertyDomain.WholeAtLeast0;

        /// <summary>The unit a text says after a number of <paramref name="domain"/>, with its space: « in», « kg» or nothing.</summary>
        public static string UnitText(LinkedPropertyDomain? domain)
            => domain == LinkedPropertyDomain.Weight ? " kg" : IsUnitless(domain) ? string.Empty : " in";

        /// <summary>The domain the production catalogues declare for <paramref name="propertyId"/>; null for a property that is in none.</summary>
        public static LinkedPropertyDomain? Of(PropertyId propertyId) => LinkedPropertyCatalogues.MeasureOf(propertyId)?.Domain;

        /// <summary>
        /// A value of a property of <paramref name="domain"/> as the texts say it: «Sí» or «No» for a yes/no, and the number with its inches
        /// for a measure («42 in», «3.5 in»). Every text that names the value of a linked property goes through here (I-74 Lote 06).
        /// </summary>
        // An option of «Cotas» or of the sides is kept by its name (Minimal) and said by its label (Mínimo), as its list shows it (verificación
        // de la re-revisión de I-74 Lote 07). The options of the catalog are said by their text: their label needs the catalog.
        public static string Text(LinkedPropertyDomain? domain, double value)
            => domain == LinkedPropertyDomain.YesNo && VariableTypes.YesNoText(value) is { } yesNo ? yesNo
                : domain == LinkedPropertyDomain.Choice && ChoiceCodes.TextOf(value) is { } option ? SelectiveChoiceOffers.FixedLabel(option) ?? option
                : value.ToString("0.###", System.Globalization.CultureInfo.InvariantCulture) + UnitText(domain);

        /// <summary>True when a value of <paramref name="domain"/> is said in words and not in inches: a yes/no or an option of a list.</summary>
        public static bool InWords(LinkedPropertyDomain? domain) => domain is LinkedPropertyDomain.YesNo or LinkedPropertyDomain.Choice;

        /// <summary>
        /// What a formula of a property of <paramref name="domain"/> has to give (I-74 Lote 22, ADR-0067 §5): a condition for a yes/no, a number for
        /// the measures and the counts, and null for a choice, which takes no formula.
        /// </summary>
        internal static ExpressionResultKind? ResultKindOf(LinkedPropertyDomain domain)
            => domain == LinkedPropertyDomain.Choice ? (ExpressionResultKind?)null
                : domain == LinkedPropertyDomain.YesNo ? ExpressionResultKind.Condition
                : ExpressionResultKind.Number;

        /// <summary>What <paramref name="domain"/> asks of a value: the fragment every text that refuses one ends with (I-74 Lote 03, Proposal V3 §4.4).</summary>
        public static string Requirement(LinkedPropertyDomain? domain)
            => domain switch
            {
                LinkedPropertyDomain.Positive => "debe ser un número mayor que cero.",
                LinkedPropertyDomain.NonNegative => "debe ser un número mayor o igual que cero.",
                LinkedPropertyDomain.EvenIntegerAbove8 => "debe ser un entero par mayor de 8.",
                LinkedPropertyDomain.YesNo => "debe ser Sí o No.",
                LinkedPropertyDomain.Choice => "debe ser una opción de su lista.",
                LinkedPropertyDomain.PositiveNumber => "debe ser un número mayor que cero.",
                LinkedPropertyDomain.WholeAtLeast1 => "debe ser un entero mayor o igual que 1.",
                LinkedPropertyDomain.WholeAtLeast2 => "debe ser un entero mayor o igual que 2.",
                LinkedPropertyDomain.Weight => "debe ser un número mayor o igual que cero.",
                LinkedPropertyDomain.WholeInches => "debe ser un número entero de pulgadas, mayor que cero.",
                LinkedPropertyDomain.NonNegativeNumber => "debe ser un número mayor o igual que cero.",
                LinkedPropertyDomain.WholeAtLeast0 => "debe ser un entero mayor o igual que 0.",
                LinkedPropertyDomain.FondoCount => "debe ser un entero de 1 a " + SelectiveRackDefaults.MaxDepthCount.ToString(System.Globalization.CultureInfo.InvariantCulture) + ".",
                _ => "no se puede comprobar en esta versión.",
            };
    }
}
