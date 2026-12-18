using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Globalization;
using RackCad.Application.Expressions;

namespace RackCad.Application.ProjectVariables
{
    /// <summary>
    /// One variable a property may be bound to, as a surface should PRESENT it (I-48 G4C, Proposal V2 R-06).
    ///
    /// <para>
    /// Three data with three different jobs, and mixing them up is the whole risk:
    /// <see cref="VariableId"/> is IDENTITY and the only thing a selection carries;
    /// <see cref="Name"/> is a label a person reads and text FILTERS against; <see cref="LiteralValue"/> carries
    /// the effective numeric value under its historical API name. Nothing here ever supports reverse lookup name → id.
    /// </para>
    /// <para>
    /// <see cref="Disambiguator"/> is MANDATORY and not decoration. Duplicate names are allowed, and two
    /// homonyms can even hold the same value, so neither the name nor the name plus the value is enough for a
    /// person to tell the options apart. Without a visible fragment of the identity, a list of two
    /// "Holgura General = 10" entries asks the user to pick blind.
    /// </para>
    /// <para>
    /// An option that comes out of an accreditation (<see cref="LinkedPropertyOptions.ForProperty"/>) carries the domain of the
    /// accredited property (I-74 Lote 02, Proposal V3 §§4.4, 9), and the authoring and the session built over it apply that domain. One
    /// built with the public constructor has no accreditation and carries none: it keeps the behaviour it always had.
    /// </para>
    /// </summary>
    public sealed class LinkedPropertyOption
    {
        public LinkedPropertyOption(VariableId variableId, string name, VariableType variableType, double literalValue)
            : this(variableId, name, variableType, literalValue, accreditedDomain: null)
        {
        }

        /// <summary>An option of an accreditation, with the domain of its property (see <see cref="AccreditedDomain"/>).</summary>
        internal LinkedPropertyOption(
            VariableId variableId,
            string name,
            VariableType variableType,
            double literalValue,
            LinkedPropertyDomain? accreditedDomain)
        {
            if (variableId.IsEmpty)
            {
                throw new ArgumentException("Una opcion necesita un VariableId.", nameof(variableId));
            }

            VariableId = variableId;
            Name = name;
            VariableType = variableType;
            LiteralValue = literalValue;
            AccreditedDomain = accreditedDomain;
        }

        /// <summary>The authority. A selection travels by this and by nothing else.</summary>
        public VariableId VariableId { get; }

        /// <summary>The label. NOT unique, and never identity.</summary>
        public string Name { get; }

        public VariableType VariableType { get; }

        /// <summary>The evaluated value offered for binding; the property name is retained for API compatibility.</summary>
        public double LiteralValue { get; }

        /// <summary>
        /// A short, stable fragment of the identity, so two homonyms are distinguishable on screen. It is a
        /// PREFIX of the id: an abbreviation of the authority rather than a second name.
        /// </summary>
        public string Disambiguator
        {
            get
            {
                var value = VariableId.Value ?? string.Empty;
                return value.Length <= 8 ? value : value.Substring(0, 8);
            }
        }

        /// <summary>What a list shows: the name, the value, and the identity fragment that tells homonyms apart.</summary>
        public string DisplayText
            => (string.IsNullOrWhiteSpace(Name) ? "(sin nombre)" : Name)
               + " = " + (VariableType == VariableType.Boolean && VariableTypes.YesNoText(LiteralValue) is { } yesNo
                   ? yesNo
                   : VariableTypes.IsChoice(VariableType) && ChoiceCodes.TextOf(LiteralValue) is { } option
                   ? option
                   : LiteralValue.ToString("0.###", CultureInfo.InvariantCulture))
               + "  [" + Disambiguator + "]";

        public override string ToString() => DisplayText;

        /// <summary>
        /// The domain of the property this option was accredited for, or null when it was not built by an accreditation (the public
        /// constructor). It is not presentation: a list never shows nor filters by it.
        /// </summary>
        internal LinkedPropertyDomain? AccreditedDomain { get; }

        /// <summary>
        /// The domain the options of one accreditation carry, or null when <paramref name="options"/> does not come from an
        /// accreditation. The list of an accreditation carries it even when it is empty (AR-L02-22); otherwise every option of one
        /// accreditation carries the same, so the first one that carries it answers.
        /// </summary>
        internal static LinkedPropertyDomain? AccreditedDomainOf(IEnumerable<LinkedPropertyOption> options)
        {
            if (options == null)
            {
                return null;
            }

            if (options is AccreditedLinkedPropertyOptions accredited)
            {
                return accredited.Domain;
            }

            foreach (var option in options)
            {
                if (option?.AccreditedDomain != null)
                {
                    return option.AccreditedDomain;
                }
            }

            return null;
        }
    }

    /// <summary>
    /// The options of one accreditation, as <see cref="LinkedPropertyOptionsResult.Options"/> holds them (I-74 Lote 02, AR-L02-22).
    ///
    /// <para>
    /// A usable accreditation may offer no option at all (the register has no compatible variable), and it is still the projection
    /// of the accredited property: this list carries the domain of that property even when it is empty, so the authoring and the
    /// session built over these options alone apply it. A list a caller builds is not one of these and carries no domain.
    /// </para>
    /// </summary>
    internal sealed class AccreditedLinkedPropertyOptions : ReadOnlyCollection<LinkedPropertyOption>
    {
        internal AccreditedLinkedPropertyOptions(IList<LinkedPropertyOption> options, LinkedPropertyDomain domain)
            : base(options)
        {
            Domain = domain;
        }

        /// <summary>The domain of the accredited property; not presentation.</summary>
        internal LinkedPropertyDomain Domain { get; }
    }

    /// <summary>
    /// The options one linked property may be bound to, from an ACCREDITED register (I-48 G4C).
    ///
    /// <para>
    /// It reads the same accredited authority a resolution reads, so the list a user picks from and the value
    /// the drawing takes can never come from two different readings of the register. Before G4C this walked
    /// the raw document and parsed the persisted type with <c>Enum.TryParse</c> — which also accepts the
    /// numeric form and comma lists, so it offered entries the store's own grammar rejects.
    /// </para>
    /// <para>
    /// Compatibility is decided HERE, against the descriptor's <see cref="VariableType"/>, and never in a
    /// surface. A variable of a type the property cannot take is not offered at all: offering it would invite a
    /// binding that resolves to a number meaning something else.
    /// </para>
    /// </summary>
    public static class LinkedPropertyOptions
    {
        /// <summary>
        /// The compatible options for one property, ordered by identity so the list is reproducible. INTERNAL:
        /// it takes the accredited authority, which no surface may hold.
        /// </summary>
        internal static IReadOnlyList<LinkedPropertyOption> For(
            LinkedPropertyRow descriptor, UsableProjectVariablesRegistry registry)
        {
            if (descriptor == null)
            {
                throw new ArgumentNullException(nameof(descriptor));
            }

            if (registry == null)
            {
                throw new ArgumentNullException(nameof(registry));
            }

            return LinkedPropertyAuthoringContext.For(descriptor, registry).DirectSelectionOptions();
        }

        /// <summary>
        /// PRODUCTION entry point: accredits the read, then projects. A register that is not usable offers NO
        /// options and says why — it never degrades to an empty list, because "no variables" and "the register
        /// cannot be read" are different answers and only one of them invites creating the first variable.
        /// </summary>
        public static LinkedPropertyOptionsResult ForProperty(
            PropertyId propertyId, Persistence.ProjectVariablesReadResult read, SelectiveLinkedContext context)
        {
            // The measure of an element is asked with no place: every element has the same options (I-74 Lote 04, ADR-0056).
            if (!context.Properties.TryGetRow(propertyId, out var descriptor))
            {
                return LinkedPropertyOptionsResult.Failed(
                    "La propiedad '" + propertyId + "' no es vinculable en esta version.");
            }

            var accreditation = UsableProjectVariablesRegistry.Accredit(read);

            if (!accreditation.IsUsable)
            {
                return LinkedPropertyOptionsResult.Failed(accreditation.Error);
            }

            var authoring = LinkedPropertyAuthoringContext.For(descriptor, accreditation.Registry);
            return LinkedPropertyOptionsResult.Usable(authoring.DirectSelectionOptions(), authoring);
        }

        public static LinkedPropertyOptionsResult ForProperty(PropertyId propertyId, Persistence.ProjectVariablesReadResult read)
            => ForProperty(propertyId, read, SelectiveLinkedContext.WithoutProducts);

        /// <summary>
        /// The options of every linkable field of a Dinámico (I-74 Lote 15, ADR-0064), from one accreditation of the read; the one of an element
        /// with no place, because every element has the same. A register that is not usable gives none, and <paramref name="error"/> says why.
        /// </summary>
        public static IReadOnlyDictionary<PropertyId, LinkedPropertyOptionsResult> ForDynamic(Persistence.ProjectVariablesReadResult read, out string error)
            => ForRows(DynamicLinkedProperties.Catalogue, read, out error);

        /// <summary>The same for the linkable fields of a Push Back (I-74 Lote 17).</summary>
        public static IReadOnlyDictionary<PropertyId, LinkedPropertyOptionsResult> ForPushBack(Persistence.ProjectVariablesReadResult read, out string error)
            => ForRows(PushBackLinkedProperties.Catalogue, read, out error);

        /// <summary>The same for the linkable fields of a Cantilever (I-74 Lote 20).</summary>
        public static IReadOnlyDictionary<PropertyId, LinkedPropertyOptionsResult> ForCantilever(Persistence.ProjectVariablesReadResult read, out string error)
            => ForRows(CantileverLinkedProperties.Catalogue, read, out error);

        /// <summary>The same for the linkable fields of a loose cama (I-74 Lote 20).</summary>
        public static IReadOnlyDictionary<PropertyId, LinkedPropertyOptionsResult> ForCama(Persistence.ProjectVariablesReadResult read, out string error)
            => ForRows(CamaLinkedProperties.Catalogue, read, out error);

        /// <summary>The same for a loose cabecera (I-74 Lote 20).</summary>
        public static IReadOnlyDictionary<PropertyId, LinkedPropertyOptionsResult> ForCabecera(Persistence.ProjectVariablesReadResult read, out string error)
            => ForRows(CabeceraLinkedProperties.Catalogue, read, out error);

        /// <summary>The same for a picking tower (I-79 Lote 8).</summary>
        public static IReadOnlyDictionary<PropertyId, LinkedPropertyOptionsResult> ForPickTower(Persistence.ProjectVariablesReadResult read, out string error)
            => ForRows(PickTowerLinkedProperties.Catalogue, read, out error);

        /// <summary>The same for a frente or level template of the drawing (I-74 Lote 21).</summary>
        public static IReadOnlyDictionary<PropertyId, LinkedPropertyOptionsResult> ForSystemTemplate(Persistence.ProjectVariablesReadResult read, out string error)
            => ForRows(SystemTemplateLinkedProperties.Catalogue, read, out error);

        private static IReadOnlyDictionary<PropertyId, LinkedPropertyOptionsResult> ForRows(
            IEnumerable<DraftLinkedProperty> rows, Persistence.ProjectVariablesReadResult read, out string error)
        {
            var options = new Dictionary<PropertyId, LinkedPropertyOptionsResult>();
            var accreditation = read == null ? null : UsableProjectVariablesRegistry.Accredit(read);
            error = accreditation == null ? "Las variables de este dibujo no se consultaron." : accreditation.IsUsable ? null : accreditation.Error;
            if (error != null) return options;
            foreach (var row in rows)
            {
                var authoring = LinkedPropertyAuthoringContext.For(row, accreditation.Registry);
                options[row.PropertyId] = LinkedPropertyOptionsResult.Usable(authoring.DirectSelectionOptions(), authoring);
            }

            return options;
        }
    }

    /// <summary>The options, or the visible reason there are none.</summary>
    public sealed class LinkedPropertyOptionsResult
    {
        private LinkedPropertyOptionsResult(
            bool isUsable,
            IReadOnlyList<LinkedPropertyOption> options,
            LinkedPropertyAuthoringContext authoringContext,
            string error)
        {
            IsUsable = isUsable;
            Options = options;
            AuthoringContext = authoringContext;
            Error = error;
        }

        public bool IsUsable { get; }

        public IReadOnlyList<LinkedPropertyOption> Options { get; }

        /// <summary>
        /// Every compatible expression symbol from the same accredited snapshot, including failed symbols. This is
        /// deliberately distinct from <see cref="Options"/>, whose entries are healthy direct-reference choices.
        /// </summary>
        public LinkedPropertyAuthoringContext AuthoringContext { get; }

        /// <summary>
        /// The domain of the accredited property (I-74 Lote 02, Proposal V3 §2), from its authoring context;
        /// <see cref="LinkedPropertyDomain.Positive"/> when there is none, the behaviour of a session without accreditation.
        /// </summary>
        public LinkedPropertyDomain Domain => AuthoringContext?.Domain ?? LinkedPropertyDomain.Positive;

        public string Error { get; }

        internal static LinkedPropertyOptionsResult Usable(
            IReadOnlyList<LinkedPropertyOption> options,
            LinkedPropertyAuthoringContext authoringContext)
            => new LinkedPropertyOptionsResult(true, options, authoringContext, null);

        internal static LinkedPropertyOptionsResult Failed(string error)
            => new LinkedPropertyOptionsResult(false, new LinkedPropertyOption[0], null, error);
    }
}
