using System.Collections.Generic;
using RackCad.Application.Expressions;

namespace RackCad.Application.ProjectVariables
{
    /// <summary>
    /// WHAT a project variable's value is. ID22A supports exactly one — <see cref="Length"/>, in inches,
    /// coherent with ADR-0005 and introducing no conversion.
    ///
    /// <para>
    /// Having a single case today does NOT make the discriminator redundant, and dropping it would be the
    /// expensive kind of mistake. Two reasons, both already identified: the clearest candidate after the pilot
    /// is a non-numeric one (<c>DimensionStyle</c>, a drawing-level string), and a future formula cannot
    /// evaluate <c>a + b</c> without knowing whether it adds lengths or concatenates text. The type is a
    /// PRECONDITION of formulas, even though formulas add no types.
    /// </para>
    /// <para>
    /// There is no zero member on purpose: <c>default(VariableType)</c> is not a valid type, and
    /// <see cref="ProjectVariable.Create"/> rejects it rather than letting an undeclared value travel.
    /// </para>
    /// </summary>
    public enum VariableType
    {
        /// <summary>
        /// A number (I-74 Lote 26, ADR-0080): «Número» in the window, the type of every number the page creates. Where a measure follows it,
        /// it is in inches; where a count or a scale does, it has no unit. Before the Lote 26 it was the length, in inches.
        /// </summary>
        Length = 1,

        /// <summary>
        /// Yes or no (I-74 Lote 06, ADR-0058): «Sí/No» in the window. Its value is stored as the number 1 or 0, where a length keeps its
        /// own, and the type says how to read it. Its formula is a condition, and it is one in the formulas of the others (I-74 Lote 22,
        /// ADR-0067); it only governs a yes/no.
        /// </summary>
        Boolean = 2,

        /// <summary>
        /// A number with no unit (I-74 Lote 08, ADR-0060). Since the Lote 26 (ADR-0080) it is the same as <see cref="Length"/> for whoever
        /// uses RackCad: «Número» too, and any number takes either. The page creates no more of them; the ones a drawing has keep this
        /// type, so a version from before the Lote 26 still reads them as it did. As a property type it says the property has no unit (a
        /// count, a scale), where <see cref="Length"/> says it is in inches.
        /// </summary>
        Number = 3,

        // I-74 Lote 07 (ADR-0059): one type for each list. Its value is one option of that list, stored as its TEXT (the id of the catalog or
        // the name of the option) and carried inside RackCad by its number (ChoiceCodes). It has no formula, never enters the formula of a
        // length and only governs a choice of its own list: being a type of its own is what keeps a post away from a variable of largueros.

        /// <summary>A larguero of the catalog (its id).</summary>
        ChoiceBeam = 10,

        /// <summary>A post of a formed cabecera of the catalog (its id).</summary>
        ChoicePost = 11,

        /// <summary>A level of dimensions: «Ninguna», «Mínimo», «Estándar» or «Detallado» (the name of the level).</summary>
        ChoiceDimensions = 12,

        /// <summary>A variant of the tope in the safety catalog (its id).</summary>
        ChoiceTopeVariant = 13,

        /// <summary>A variant of the parrilla in the safety catalog (its id).</summary>
        ChoiceParrillaVariant = 14,

        /// <summary>A variant of the bota in the safety catalog (its id).</summary>
        ChoiceBotaVariant = 15,

        /// <summary>A variant of the protector lateral in the safety catalog (its id).</summary>
        ChoiceLateralVariant = 16,

        /// <summary>A variant of the desviador in the safety catalog (its id).</summary>
        ChoiceDesviadorVariant = 17,

        /// <summary>A roller of the beds in the catalog (its id): the bed of a Dinámico (I-74 Lote 16, ADR-0064 Q-4).</summary>
        ChoiceRoller = 18,

        /// <summary>A side of a safety piece, or «Automático» (<see cref="SafetySides"/>): the list «Lado de seguridad» (I-74 Lote 16).</summary>
        ChoiceSide = 19,

        /// <summary>The beds of a cell of a Push Back of two ways (<see cref="PushBackBeds"/>): the list «Camas» (I-74 Lote 17).</summary>
        ChoiceBeds = 20,

        /// <summary>Where the tope of a Selectivo goes (<see cref="TopePositions"/>): the list «Dónde va el tope» (I-74 Lote 18).</summary>
        ChoiceTopeWhere = 21,

        /// <summary>The post of a gap the tope goes against (<see cref="TopePositions"/>): the list «Contra qué fondo» (I-74 Lote 18).</summary>
        ChoiceTopeAgainst = 22,

        /// <summary>The type of the cabeceras of a rack (<see cref="HeaderTypes"/>): the list «Tipo de cabecera» (I-74 Lote 18).</summary>
        ChoiceHeaderType = 23,

        /// <summary>A dimension style of the drawing, or «(Automático)» (<see cref="DrawingDimensionStyles"/>): the list «Estilo de cota» (I-74 Lote 18).</summary>
        ChoiceDimensionStyle = 24,

        /// <summary>
        /// A text (I-74 Lote 19, ADR-0065): «Texto» in the window. It is written by hand, it has no formula, it never enters one, and only a
        /// custom property is linked to it. The register stores its text as the option of a list is stored.
        /// </summary>
        Text = 25,

        // I-74 Lote 20: the lists of a Cantilever.

        /// <summary>A structural profile of the catalogue of sections (its id), of any family: each piece says which ones it takes (<see cref="StructuralProfiles"/>).</summary>
        ChoiceProfile = 26,

        /// <summary>The side the arms of a Cantilever of one face go on (<see cref="CantileverChoices.Sides"/>).</summary>
        ChoiceArmSide = 27,

        /// <summary>How the body of an arm is made (<see cref="CantileverChoices.Bodies"/>).</summary>
        ChoiceArmBody = 28,

        /// <summary>What closes the end of an arm (<see cref="CantileverChoices.Ends"/>).</summary>
        ChoiceArmEnd = 29,

        /// <summary>What a brace of a Cantilever is made of (<see cref="CantileverChoices.Braces"/>).</summary>
        ChoiceBraceKind = 30,

        /// <summary>The type of a loose cama (<see cref="CamaBedTypes"/>): the list «Tipo de cama» (I-74 Lote 20).</summary>
        ChoiceBedType = 31,

        /// <summary>The template of a loose cabecera (<see cref="CabeceraTemplateOptions"/>): the list «Plantilla de cabecera suelta» (I-74 Lote 20).</summary>
        ChoiceCabeceraTemplate = 32,

        /// <summary>The base plate of a loose cabecera: the list «Placa base», with the ones of a formed cabecera and of a structural one (I-74 Lote 20).</summary>
        ChoiceBasePlate = 33,

        /// <summary>The sides of a cell of a Selectivo that carry a larguero (<see cref="SelectiveBeamSidesOptions"/>): the list «Lados del larguero» (I-78).</summary>
        ChoiceBeamSides = 34,
    }

    /// <summary>Which <see cref="VariableType"/> values this build can actually resolve.</summary>
    public static class VariableTypes
    {
        /// <summary>
        /// The closed table of supported types. It is the ONE place a second type would be added, and both
        /// members below derive from it so they can never disagree about what "supported" means.
        /// </summary>
        private static readonly VariableType[] Supported =
        {
            VariableType.Length, VariableType.Boolean, VariableType.Number,
            VariableType.ChoiceBeam, VariableType.ChoicePost, VariableType.ChoiceDimensions, VariableType.ChoiceTopeVariant,
            VariableType.ChoiceParrillaVariant, VariableType.ChoiceBotaVariant, VariableType.ChoiceLateralVariant, VariableType.ChoiceDesviadorVariant,
            VariableType.ChoiceRoller, VariableType.ChoiceSide, VariableType.ChoiceBeds,
            VariableType.ChoiceTopeWhere, VariableType.ChoiceTopeAgainst, VariableType.ChoiceHeaderType, VariableType.ChoiceDimensionStyle,
            VariableType.Text,
            VariableType.ChoiceProfile, VariableType.ChoiceArmSide, VariableType.ChoiceArmBody, VariableType.ChoiceArmEnd, VariableType.ChoiceBraceKind,
            VariableType.ChoiceBedType, VariableType.ChoiceCabeceraTemplate, VariableType.ChoiceBasePlate,
            VariableType.ChoiceBeamSides,
        };

        /// <summary>The types of a list, in the order the window offers them (I-74 Lote 07, ADR-0059).</summary>
        public static readonly IReadOnlyList<VariableType> Choices = new[]
        {
            VariableType.ChoiceBeam, VariableType.ChoicePost, VariableType.ChoiceDimensions, VariableType.ChoiceTopeVariant,
            VariableType.ChoiceParrillaVariant, VariableType.ChoiceBotaVariant, VariableType.ChoiceLateralVariant, VariableType.ChoiceDesviadorVariant,
            VariableType.ChoiceRoller, VariableType.ChoiceSide, VariableType.ChoiceBeds,
            VariableType.ChoiceTopeWhere, VariableType.ChoiceTopeAgainst, VariableType.ChoiceHeaderType, VariableType.ChoiceDimensionStyle,
            VariableType.ChoiceProfile, VariableType.ChoiceArmSide, VariableType.ChoiceArmBody, VariableType.ChoiceArmEnd, VariableType.ChoiceBraceKind,
            VariableType.ChoiceBedType, VariableType.ChoiceCabeceraTemplate, VariableType.ChoiceBasePlate,
            VariableType.ChoiceBeamSides,
        };

        /// <summary>True when <paramref name="type"/> is the type of a list (ADR-0059).</summary>
        public static bool IsChoice(VariableType type)
        {
            foreach (var choice in Choices)
            {
                if (choice == type) return true;
            }

            return false;
        }

        /// <summary>
        /// True for the types whose value is a text: the option of a list or a text (I-74 Lote 19, ADR-0065). The register stores the text,
        /// and inside RackCad it travels by its number (<see cref="ChoiceCodes"/>).
        /// </summary>
        public static bool StoresText(VariableType type) => type == VariableType.Text || IsChoice(type);

        /// <summary>
        /// True for the two types whose value is a number to compute with: a length and a number (I-74 Lote 08, ADR-0060). In a formula they
        /// are combined.
        /// </summary>
        public static bool IsNumeric(VariableType type) => type == VariableType.Length || type == VariableType.Number;

        /// <summary>
        /// What a variable of <paramref name="type"/> holds, and is worth in a formula (I-74 Lote 22, ADR-0067 §3): a number, a condition for a
        /// Sí/No, or null for a list and a text, which have no formula and enter none.
        /// </summary>
        public static ExpressionResultKind? ResultKindOf(VariableType type)
            => IsNumeric(type) ? ExpressionResultKind.Number
                : type == VariableType.Boolean ? ExpressionResultKind.Condition
                : (ExpressionResultKind?)null;

        /// <summary>
        /// Whether a variable of <paramref name="variable"/> may enter a FORMULA of a property that asks for <paramref name="property"/>: its
        /// own type, or, for a length, a number and a yes/no, any of the three (ADR-0060 §1; with conditions, ADR-0067 §5). A direct reference
        /// asks for the same type.
        /// </summary>
        public static bool EntersFormulaOf(VariableType property, VariableType variable)
            => property == variable || (ResultKindOf(property).HasValue && ResultKindOf(variable).HasValue);

        /// <summary>
        /// Whether the name alone of a variable of <paramref name="variable"/> may govern a property that asks for <paramref name="property"/>
        /// (I-74 Lote 26, ADR-0080): its own type, and a number any number, a length or a number. A measure takes it in inches and a count or
        /// a scale with no unit.
        /// </summary>
        public static bool Takes(VariableType property, VariableType variable)
            => property == variable || (IsNumeric(property) && IsNumeric(variable));

        /// <summary>The name of the list of <paramref name="type"/> («Larguero», «Variante de tope»…); null for a type that is not a list.</summary>
        public static string ListName(VariableType type)
            => type switch
            {
                VariableType.ChoiceBeam => "Larguero",
                VariableType.ChoicePost => "Poste",
                VariableType.ChoiceDimensions => "Cotas",
                VariableType.ChoiceTopeVariant => "Variante de tope",
                VariableType.ChoiceParrillaVariant => "Variante de parrilla",
                VariableType.ChoiceBotaVariant => "Variante de bota",
                VariableType.ChoiceLateralVariant => "Variante de protector lateral",
                VariableType.ChoiceDesviadorVariant => "Variante de desviador",
                VariableType.ChoiceRoller => "Rodillo",
                VariableType.ChoiceSide => "Lado de seguridad",
                VariableType.ChoiceBeds => "Camas de la celda",
                VariableType.ChoiceTopeWhere => "Dónde va el tope",
                VariableType.ChoiceTopeAgainst => "Contra qué fondo",
                VariableType.ChoiceHeaderType => "Tipo de cabecera",
                VariableType.ChoiceDimensionStyle => "Estilo de cota",
                VariableType.ChoiceProfile => "Perfil estructural",
                VariableType.ChoiceArmSide => "Lado de los brazos",
                VariableType.ChoiceArmBody => "Arreglo del brazo",
                VariableType.ChoiceArmEnd => "Placa de extremo",
                VariableType.ChoiceBraceKind => "Tipo de tensor",
                VariableType.ChoiceBedType => "Tipo de cama",
                VariableType.ChoiceCabeceraTemplate => "Plantilla de cabecera suelta",
                VariableType.ChoiceBasePlate => "Placa base",
                VariableType.ChoiceBeamSides => "Lados del larguero",
                _ => null,
            };

        /// <summary>The value of «Sí» of a <see cref="VariableType.Boolean"/> (ADR-0058).</summary>
        public const double Yes = 1.0;

        /// <summary>The value of «No» of a <see cref="VariableType.Boolean"/> (ADR-0058).</summary>
        public const double No = 0.0;

        /// <summary>What the window calls the type: «Número» (a length and a number, I-74 Lote 26), «Sí/No», «Texto» or «Lista: …».</summary>
        public static string Name(VariableType type)
            => type == VariableType.Boolean ? "Sí/No" : type == VariableType.Text ? "Texto" : ListName(type) is { } list ? "Lista: " + list : "Número";

        /// <summary>
        /// True when <paramref name="value"/> is one a variable of <paramref name="type"/> may hold. A number may be 0 (decision 10 of the Owner,
        /// I-74 Lote 18: no railing, no defense, a clearance of 0), a length and a number alike (I-74 Lote 26, ADR-0080; before it a number was
        /// greater than zero, ADR-0060 §1); whether the field it governs takes a 0 is what its domain judges (<see cref="LinkedPropertyDomains.Accepts"/>).
        /// </summary>
        public static bool Admits(VariableType type, double value)
            => !double.IsNaN(value) && !double.IsInfinity(value)
               && (type == VariableType.Boolean ? value == Yes || value == No : StoresText(type) ? ChoiceCodes.TryText(value, out _)
                   : value >= 0.0);

        /// <summary>What <see cref="Admits"/> asks of a number, as its texts say it (I-74 Lote 26: the same for a length and a number).</summary>
        internal static string Bound(VariableType type) => "mayor o igual que cero";

        /// <summary>«Sí» or «No» for 1 or 0; null for any other number.</summary>
        public static string YesNoText(double value) => value == Yes ? "Sí" : value == No ? "No" : null;

        /// <summary>
        /// Reads «Sí» or «No» as they are written by hand (with or without the accent, any case; «Si», «SI», «no»), and also «Verdadero» and
        /// «Falso». Anything else is not a yes/no: a number is not either, so 1 or 0 written by hand never passes for one.
        /// </summary>
        public static bool TryParseYesNo(string text, out double value)
        {
            var word = (text ?? string.Empty).Trim().ToLowerInvariant();
            value = word is "sí" or "si" or "verdadero" ? Yes : No;
            return word is "sí" or "si" or "verdadero" or "no" or "falso";
        }

        /// <summary>True when <paramref name="type"/> is a type ID22A declares. A value outside the enum is never supported.</summary>
        public static bool IsSupported(VariableType type)
        {
            foreach (var candidate in Supported)
            {
                if (candidate == type)
                {
                    return true;
                }
            }

            return false;
        }

        /// <summary>
        /// THE single mapping from a persisted type token to a supported <see cref="VariableType"/> (I-48 G4A,
        /// Proposal V8 R-04/V7-R04).
        ///
        /// <para>
        /// One table, several consumers, and that is the point. The store composes it with its other checks to
        /// decide whether a document is readable; the registry accreditation consumes it MECHANICALLY on a
        /// document the store already accredited. Keeping a second copy — a switch here and a string compare
        /// there — is how two builds of the same token start disagreeing about what a variable is.
        /// </para>
        /// <para>
        /// Sharing the mapping does NOT make its consumers authorities of readability: that verdict stays with
        /// the store. And after a readable verdict, a failure of this same conversion is an invariant
        /// violation to report, never a silent reinterpretation of the document.
        /// </para>
        /// <para>
        /// <b>It is a NAME comparison, not a parse, and that is deliberate</b> (I-48 G4A.1). The accepted
        /// language is exactly the one the register spoke before this mapping was centralised: the declared
        /// name of a supported type, compared case-insensitively, and nothing else. Delegating to
        /// <c>Enum.TryParse</c> looked equivalent and is not — it also accepts the enum's NUMERIC form
        /// (<c>"1"</c>), trims surrounding whitespace and parses comma-separated lists, so a document this
        /// build's predecessor rejected would suddenly load. Centralising a policy must not widen it: the
        /// token is a persistence contract, and widening it silently changes which drawings are readable.
        /// </para>
        /// <para>
        /// Case-insensitive is the historical rule and stays: the token is written by a serializer, not
        /// authored by hand — the same reason <see cref="VariableId"/> compares OrdinalIgnoreCase and
        /// <see cref="PropertyId"/> does not.
        /// </para>
        /// </summary>
        public static bool TryParseToken(string token, out VariableType type)
        {
            type = default;

            if (token == null)
            {
                return false;
            }

            foreach (var candidate in Supported)
            {
                if (string.Equals(token, candidate.ToString(), System.StringComparison.OrdinalIgnoreCase))
                {
                    type = candidate;
                    return true;
                }
            }

            return false;
        }
    }
}
