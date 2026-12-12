using System;
using System.Collections.Generic;
using RackCad.Application.Persistence;
using RackCad.Domain.Systems.Selective;

namespace RackCad.Application.ProjectVariables
{
    /// <summary>How the texts name a linkable property (I-74 Lote 03, Proposal V3 §2.1), and its order in an enumeration.</summary>
    internal sealed record SelectiveLinkedText(string Title, string WithArticle, string Possessive, string Indefinite, bool Feminine, int Order);

    /// <summary>
    /// What makes a property an input of the fit of the «medios frentes»: its order among them, how the refusal of a draft names it beside
    /// its value (null: its form with article) and the cause it gives.
    /// </summary>
    internal sealed record SelectiveLinkedFit(int Order, string DraftName, string Cause);

    /// <summary>
    /// The field of the window that edits a linkable property: its key, its short label (null: its title), its unit, its hint and its
    /// order. Public because RackCad.UI does not see the internals of Application.
    /// </summary>
    public sealed record SelectiveLinkedField(PropertyId Property, string Key, string ShortLabel, string Unit, string Hint, int Order);

    /// <summary>
    /// Where the value of a linkable property lives: a field of the rack, or a field of the safety selection that governs a family. It is
    /// a CLOSED union of those two cases (I-74 Lote 03, Proposal V3 §2.1), and its accessors are as mechanical as the row that declares
    /// them: <see cref="SelectiveLinkedValues"/> finds the selection and calls them.
    /// </summary>
    internal abstract record SelectiveLinkedTarget
    {
        private SelectiveLinkedTarget()
        {
        }

        /// <summary>One field of the whole rack.</summary>
        internal sealed record Rack(
            Func<SelectivePalletDesignDocument, double> ReadAuthored,
            Action<SelectivePalletDesignDocument, double> WriteAuthored,
            Func<SelectivePalletDesign, double> ReadEffective,
            Action<SelectivePalletDesign, double> WriteEffective) : SelectiveLinkedTarget;

        /// <summary>
        /// One field of the selection of a safety family: its type in the catalogue, how the texts name its piece, and the value that
        /// governs when the stored one is a sentinel (<c>Fallback</c>). The authored value is nullable because its DTO is.
        /// </summary>
        internal sealed record Family(
            string Type,
            string Noun,
            string Plural,
            bool Feminine,
            double Fallback,
            Func<SafetySelectionDocument, double?> ReadAuthored,
            Action<SafetySelectionDocument, double?> WriteAuthored,
            Func<SelectiveSafetySelection, double> ReadEffective,
            Action<SelectiveSafetySelection, double> WriteEffective) : SelectiveLinkedTarget;
    }

    /// <summary>
    /// What a Selective property must declare to be bindable (I-48 G4A, Proposal V8 R-02/V6-R02).
    ///
    /// <para>
    /// It is deliberately NOT a bag of behaviour. It declares DATA: identity, the type it EXPECTS of a variable, its
    /// domain, where its value lives and how the texts and the window name it (I-74 Lote 03), and nothing else: no WPF,
    /// no AutoCAD, no parsing, no formula, no arbitrary business callback. A descriptor that accepted a general
    /// delegate would BE the service locator the design says it is not.
    /// </para>
    /// <para>
    /// The four accessors are MECHANICAL: each moves exactly one value. They decide nothing — not whether a
    /// reference exists, not which <see cref="VariableId"/> wins, not compatibility, not repair, not
    /// Link/Unlink and not any fallback. Every one of those decisions belongs to the kernel, and that split is
    /// what keeps this type from becoming a bag of behaviour (I-48 G4B).
    /// </para>
    /// </summary>
    internal sealed class SelectiveLinkedPropertyDescriptor
    {
        /// <summary>A descriptor whose domain is <see cref="LinkedPropertyDomain.Positive"/>, the one every descriptor had before.</summary>
        internal SelectiveLinkedPropertyDescriptor(
            PropertyId propertyId,
            VariableType variableType,
            Func<SelectivePalletDesignDocument, double> readAuthored,
            Action<SelectivePalletDesignDocument, double> writeAuthored,
            Func<SelectivePalletDesign, double> readEffective,
            Action<SelectivePalletDesign, double> writeEffective)
            : this(propertyId, variableType, LinkedPropertyDomain.Positive, readAuthored, writeAuthored, readEffective, writeEffective)
        {
        }

        internal SelectiveLinkedPropertyDescriptor(
            PropertyId propertyId,
            VariableType variableType,
            LinkedPropertyDomain domain,
            Func<SelectivePalletDesignDocument, double> readAuthored,
            Action<SelectivePalletDesignDocument, double> writeAuthored,
            Func<SelectivePalletDesign, double> readEffective,
            Action<SelectivePalletDesign, double> writeEffective)
            : this(propertyId, variableType, domain, new SelectiveLinkedTarget.Rack(
                readAuthored ?? throw new ArgumentNullException(nameof(readAuthored)),
                writeAuthored ?? throw new ArgumentNullException(nameof(writeAuthored)),
                readEffective ?? throw new ArgumentNullException(nameof(readEffective)),
                writeEffective ?? throw new ArgumentNullException(nameof(writeEffective))))
        {
        }

        /// <summary>The whole row (I-74 Lote 03, Proposal V3 §2.1). The metadata are optional: a set built for a test may do without them.</summary>
        internal SelectiveLinkedPropertyDescriptor(
            PropertyId propertyId,
            VariableType variableType,
            LinkedPropertyDomain domain,
            SelectiveLinkedTarget target,
            SelectiveLinkedText text = null,
            SelectiveLinkedField field = null,
            SelectiveLinkedFit fit = null)
        {
            if (propertyId.IsEmpty)
            {
                throw new ArgumentException(
                    "Un descriptor de propiedad vinculable necesita un PropertyId.", nameof(propertyId));
            }

            PropertyId = propertyId;
            VariableType = variableType;
            Domain = domain;
            Target = target ?? throw new ArgumentNullException(nameof(target));
            Text = text;
            Field = field;
            Fit = fit;
        }

        /// <summary>The persisted identity of the property. Compared Ordinal, like <see cref="ProjectVariables.PropertyId"/>.</summary>
        internal PropertyId PropertyId { get; }

        /// <summary>The type this property REQUIRES of the variable that governs it.</summary>
        internal VariableType VariableType { get; }

        /// <summary>
        /// The domain of the value that governs this property (I-74 Lote 02, Proposal V3 §2; ADR-0043 D2). DATA, like the type: the
        /// judgement is <see cref="LinkedPropertyDomains.Accepts"/>, not this descriptor.
        /// </summary>
        internal LinkedPropertyDomain Domain { get; }

        /// <summary>Where the value lives.</summary>
        internal SelectiveLinkedTarget Target { get; }

        /// <summary>How the texts name the property; null when the row does not declare it.</summary>
        internal SelectiveLinkedText Text { get; }

        /// <summary>The field of the window that edits it; null when the row does not declare it.</summary>
        internal SelectiveLinkedField Field { get; }

        /// <summary>Its part in the fit of the «medios frentes»; null when its value does not enter it.</summary>
        internal SelectiveLinkedFit Fit { get; }

        // The four accessors below are those of a row of the RACK. A family has no such shortcut: its selection has to be found first.
        private SelectiveLinkedTarget.Rack RackTarget => (SelectiveLinkedTarget.Rack)Target;

        /// <summary>The stored literal, verbatim. While a binding exists this is the FROZEN value.</summary>
        internal double ReadAuthored(SelectivePalletDesignDocument authored) => RackTarget.ReadAuthored(authored);

        /// <summary>Writes the stored literal. Freezing and materialising decide WHEN; this only moves the value.</summary>
        internal void WriteAuthored(SelectivePalletDesignDocument authored, double value) => RackTarget.WriteAuthored(authored, value);

        /// <summary>The effective field of the domain design this property governs.</summary>
        internal double ReadEffective(SelectivePalletDesign design) => RackTarget.ReadEffective(design);

        /// <summary>Writes the effective field. The resolver decides WHAT; this only puts it in the right place.</summary>
        internal void WriteEffective(SelectivePalletDesign design, double value) => RackTarget.WriteEffective(design, value);
    }

    /// <summary>
    /// A descriptor set whose <see cref="PropertyId"/> keys are proven unique before anything is inspected.
    ///
    /// <para>
    /// Uniqueness is a PRECONDITION, not a lookup policy: with a duplicated key the lookup would have to pick,
    /// and picking would be first-wins or last-wins — exactly the arbitrary resolution this initiative removes
    /// one level up for <see cref="VariableId"/>. Comparison is Ordinal and case-sensitive: no normalization,
    /// no case folding, no aliases (ADR-0034 §2, and the asymmetry documented in <see cref="PropertyId"/>).
    /// </para>
    /// <para>
    /// The same invariant governs the closed production catalogue and any synthetic set a kernel test builds.
    /// Accepting a set as a parameter is a pure-function seam, not runtime extensibility: production always
    /// passes <see cref="SelectiveLinkedProperties.All"/>.
    /// </para>
    /// </summary>
    internal sealed class LinkedPropertyDescriptorSet
    {
        private readonly Dictionary<PropertyId, SelectiveLinkedPropertyDescriptor> _byProperty;

        private LinkedPropertyDescriptorSet(Dictionary<PropertyId, SelectiveLinkedPropertyDescriptor> byProperty)
        {
            _byProperty = byProperty;
        }

        internal int Count => _byProperty.Count;

        /// <summary>
        /// Builds the set, or explains why it is not a valid configuration. Returns false — it does not throw —
        /// so a caller can report the reason instead of crashing, and so an invalid synthetic fixture fails
        /// loudly in the test that built it.
        /// </summary>
        internal static bool TryCreate(
            IEnumerable<SelectiveLinkedPropertyDescriptor> descriptors,
            out LinkedPropertyDescriptorSet set,
            out string error)
        {
            set = null;
            error = null;

            if (descriptors == null)
            {
                error = "No se entrego un conjunto de descriptores de propiedad vinculable.";
                return false;
            }

            var byProperty = new Dictionary<PropertyId, SelectiveLinkedPropertyDescriptor>();

            foreach (var descriptor in descriptors)
            {
                if (descriptor == null)
                {
                    error = "El conjunto de descriptores contiene una entrada vacia.";
                    return false;
                }

                if (byProperty.ContainsKey(descriptor.PropertyId))
                {
                    error = "El conjunto de descriptores declara dos veces la propiedad '" +
                            descriptor.PropertyId + "'. Un PropertyId duplicado no es configuracion valida.";
                    return false;
                }

                byProperty.Add(descriptor.PropertyId, descriptor);
            }

            set = new LinkedPropertyDescriptorSet(byProperty);
            return true;
        }

        /// <summary>The descriptor for a property, when this set knows it. A miss is what makes a token UNKNOWN.</summary>
        internal bool TryGetDescriptor(PropertyId propertyId, out SelectiveLinkedPropertyDescriptor descriptor)
            => _byProperty.TryGetValue(propertyId, out descriptor);

        internal bool Contains(PropertyId propertyId) => _byProperty.ContainsKey(propertyId);

        /// <summary>
        /// The descriptors, ordered Ordinal by <see cref="PropertyId"/>. Deterministic on purpose: anything a
        /// caller derives from the catalogue — a scan, a diagnostic, a plan — must not depend on the
        /// enumeration order of a Dictionary.
        /// </summary>
        internal IReadOnlyList<SelectiveLinkedPropertyDescriptor> Ordered()
        {
            var ordered = new List<SelectiveLinkedPropertyDescriptor>(_byProperty.Values);
            ordered.Sort(static (left, right) =>
                string.Compare(left.PropertyId.Value, right.PropertyId.Value, StringComparison.Ordinal));
            return ordered;
        }
    }

    /// <summary>
    /// The CLOSED, static catalogue of Selective properties this build can bind.
    ///
    /// <para>
    /// Closed and static is the whole guarantee: no dependency injection, no service lookup, no runtime
    /// registration, no configuration or CSV, no reflection discovery, no mutable registry. Passing a
    /// descriptor — or this set — as a value to a pure helper is not any of those; asking a container for one
    /// would be.
    /// </para>
    /// <para>
    /// It held exactly ONE property until the proof gate, deliberately: the guard that keeps a property from
    /// being resolved, materialised or frozen incorrectly is the catalogue itself, so it is the LAST thing
    /// that grows. I-48 G4E adds the second, and the size of that change — one entry — is the measurement the
    /// initiative exists to produce.
    /// </para>
    /// </summary>
    internal static class SelectiveLinkedProperties
    {
        private static readonly LinkedPropertyDescriptorSet Catalogue = BuildCatalogue();

        /// <summary>The production authority. Every productive entry point passes THIS set and no other.</summary>
        internal static LinkedPropertyDescriptorSet All => Catalogue;

        /// <summary>True when the production catalogue declares <paramref name="propertyId"/> as bindable.</summary>
        internal static bool IsKnown(PropertyId propertyId) => Catalogue.Contains(propertyId);

        private static LinkedPropertyDescriptorSet BuildCatalogue()
        {
            var topeSaque = PropertyId.Parse("selective.safety.topeSaque");
            var desviadorLongitud = PropertyId.Parse("selective.safety.desviadorLongitud");
            var desviadorPrimerNivel = PropertyId.Parse("selective.safety.desviadorPrimerNivel");

            var descriptors = new[]
            {
                // Mechanical, one field each. A reviewer must be able to SEE that these move a value and
                // decide nothing: no existence check, no compatibility, no fallback, no repair.
                new SelectiveLinkedPropertyDescriptor(
                    ProjectPropertyIds.SelectiveVerticalClearance,
                    VariableType.Length,
                    LinkedPropertyDomain.NonNegative, // the domain of its literal in the window (I-74 Lote 02, V3 §4.4)
                    new SelectiveLinkedTarget.Rack(
                        authored => authored.VerticalClearance,
                        (authored, value) => authored.VerticalClearance = value,
                        design => design.VerticalClearance,
                        (design, value) => design.VerticalClearance = value),
                    new SelectiveLinkedText("Holgura vertical", "la holgura vertical", "su holgura vertical", "una holgura vertical", true, 0),
                    new SelectiveLinkedField(ProjectPropertyIds.SelectiveVerticalClearance, "clearance", null, "in", "Sobre cada tarima.", 1)),

                // I-48 G4E. The SECOND real property, and the point of the whole initiative: activating it is a
                // catalogue entry, not an architecture change. Same shape as the first, four accessors, zero
                // special cases anywhere downstream.
                //
                // It is a length like the clearance, so no second VariableType appears here either. And its
                // persisted field does not move: the rack keeps its own literal, and a binding is an OPTIONAL
                // entry in PropertyValues that only exists once a user creates it.
                new SelectiveLinkedPropertyDescriptor(
                    ProjectPropertyIds.SelectivePalletTolerance,
                    VariableType.Length,
                    LinkedPropertyDomain.NonNegative, // the domain of its literal in the window (I-74 Lote 02, V3 §4.4)
                    new SelectiveLinkedTarget.Rack(
                        authored => authored.PalletTolerance,
                        (authored, value) => authored.PalletTolerance = value,
                        design => design.PalletTolerance,
                        (design, value) => design.PalletTolerance = value),
                    new SelectiveLinkedText("Holgura horizontal", "la holgura horizontal", "su holgura horizontal", "una holgura horizontal", true, 1),
                    new SelectiveLinkedField(ProjectPropertyIds.SelectivePalletTolerance, "tolerance", null, "in", "A los lados de cada tarima.", 0),
                    // It enters the length of the larguero, so a smaller one leaves less room for the tramos.
                    new SelectiveLinkedFit(1, null, "porque el largo del larguero depende de la holgura horizontal")),

                // I-74. The THIRD property: the general peralte of the post of a Selectivo. Mechanical like the other two; the
                // rule that only a formed rack admits the binding is not here (SelectiveFormedOnlyBinding): a descriptor decides nothing.
                new SelectiveLinkedPropertyDescriptor(
                    ProjectPropertyIds.SelectivePostPeralte,
                    VariableType.Length,
                    LinkedPropertyDomain.Positive,
                    new SelectiveLinkedTarget.Rack(
                        authored => authored.PostPeralte,
                        (authored, value) => authored.PostPeralte = value,
                        design => design.PostPeralte,
                        (design, value) => design.PostPeralte = value),
                    new SelectiveLinkedText("Peralte del poste", "el peralte del poste", "su peralte", "un peralte", false, 2),
                    new SelectiveLinkedField(ProjectPropertyIds.SelectivePostPeralte, "peralte", null, "in", null, 2),
                    // A larger one makes every intermediate post take more of its front; «el peralte de <v> in» is the text of the Lote 01.
                    new SelectiveLinkedFit(0, "el peralte", "porque cada poste intermedio ocupa más con más peralte")),

                // I-74 Lote 03 (Proposal V3 §2.1). The first rows of a safety family: the saque of the tope and the two measures of the
                // desviador. Each one takes, by its key, the place of the literal field of its panel, with its label, its domain and its note.
                new SelectiveLinkedPropertyDescriptor(
                    topeSaque,
                    VariableType.Length,
                    LinkedPropertyDomain.Positive,
                    new SelectiveLinkedTarget.Family(
                        SelectiveSafetyDefaults.TopeType, "tope", "topes", false, SelectiveSafetyDefaults.TopeSaque,
                        authored => authored.TopeSaque,
                        (authored, value) => authored.TopeSaque = value,
                        selection => selection.TopeSaque,
                        (selection, value) => selection.TopeSaque = value),
                    new SelectiveLinkedText("Saque del tope", "el saque del tope", "su saque del tope", "un saque del tope", false, 3),
                    new SelectiveLinkedField(topeSaque, "saque", "Saque", "in", "Cuánto sobresale el bloque. Mayor que cero.", 3)),

                new SelectiveLinkedPropertyDescriptor(
                    desviadorLongitud,
                    VariableType.Length,
                    LinkedPropertyDomain.EvenIntegerAbove8,
                    new SelectiveLinkedTarget.Family(
                        SelectiveSafetyDefaults.DesviadorType, "desviador", "desviadores", false, SelectiveSafetyDefaults.DesviadorLongitud,
                        authored => authored.DesviadorLongitud,
                        (authored, value) => authored.DesviadorLongitud = value,
                        selection => selection.DesviadorLongitud,
                        (selection, value) => selection.DesviadorLongitud = value),
                    new SelectiveLinkedText(
                        "Longitud del desviador", "la longitud del desviador", "su longitud del desviador", "una longitud del desviador", true, 4),
                    new SelectiveLinkedField(desviadorLongitud, "length", "Longitud", "in", "Entero par mayor de 8.", 4)),

                new SelectiveLinkedPropertyDescriptor(
                    desviadorPrimerNivel,
                    VariableType.Length,
                    LinkedPropertyDomain.EvenIntegerAbove8,
                    new SelectiveLinkedTarget.Family(
                        SelectiveSafetyDefaults.DesviadorType, "desviador", "desviadores", false, SelectiveSafetyDefaults.DesviadorPrimerNivelAltura,
                        authored => authored.DesviadorPrimerNivelAltura,
                        (authored, value) => authored.DesviadorPrimerNivelAltura = value,
                        selection => selection.DesviadorPrimerNivelAltura,
                        (selection, value) => selection.DesviadorPrimerNivelAltura = value),
                    new SelectiveLinkedText(
                        "Primer nivel del desviador", "el primer nivel del desviador", "su primer nivel del desviador", "un primer nivel del desviador", false, 5),
                    new SelectiveLinkedField(
                        desviadorPrimerNivel, "first", "Primer nivel sobre el primer troquel", "in",
                        "Entero par mayor de 8. N1 existe aunque no haya larguero a piso.", 5)),
            };

            if (!TryCreate(descriptors, out var set, out var error))
            {
                // Unreachable with a literal, unique table. Reaching it means the catalogue itself is
                // malformed, which is an invariant violation and not something to resolve silently.
                throw new InvalidOperationException(
                    "El catalogo de propiedades vinculables del Selectivo es invalido: " + error);
            }

            return set;
        }

        private static bool TryCreate(
            IEnumerable<SelectiveLinkedPropertyDescriptor> descriptors,
            out LinkedPropertyDescriptorSet set,
            out string error)
            => LinkedPropertyDescriptorSet.TryCreate(descriptors, out set, out error);
    }
}
