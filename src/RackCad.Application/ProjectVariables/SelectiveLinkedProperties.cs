using System;
using System.Collections.Generic;
using System.Linq;
using RackCad.Application.Persistence;
using RackCad.Application.Systems.Selective;
using RackCad.Application.Systems.Shared;
using RackCad.Domain.RackFrames;
using RackCad.Domain.Systems.Selective;
using RackCad.Domain.Systems.Shared;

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
    /// Where the value of a linkable property lives: a field of the rack, a field of the safety selection that governs a family, a field
    /// of one element of the rack, or a field of one element of a family. It is a CLOSED union of those four cases (I-74 Lote 03, Proposal
    /// V3 §2.1; Lote 04, ADR-0056; Lote 09, ADR-0062), and its accessors are as mechanical as the row that declares them:
    /// <see cref="SelectiveLinkedValues"/> finds the element and calls them.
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
        /// governs when the stored one is a sentinel (<c>Fallback</c>). The authored value is nullable because its DTO is. With
        /// <c>EmptyIsAutomatic</c> an empty field is a choice of the user (the measure is computed), and it is written 0.
        /// </summary>
        internal sealed record Family(
            string Type,
            string Noun,
            string Plural,
            bool Feminine,
            double Fallback,
            Func<SafetySelectionDocument, int, double?> ReadAuthored,
            Action<SafetySelectionDocument, int, double?> WriteAuthored,
            Func<SelectiveSafetySelection, int, double> ReadEffective,
            Action<SelectiveSafetySelection, int, double> WriteEffective,
            bool EmptyIsAutomatic = false) : SelectiveLinkedTarget
        {
            /// <summary>A field that does not ask how many fondos the rack has (the second number of the accessors, I-74 Lote 18).</summary>
            internal Family(
                string Type, string Noun, string Plural, bool Feminine, double Fallback,
                Func<SafetySelectionDocument, double?> readAuthored, Action<SafetySelectionDocument, double?> writeAuthored,
                Func<SelectiveSafetySelection, double> readEffective, Action<SelectiveSafetySelection, double> writeEffective,
                bool EmptyIsAutomatic = false)
                : this(Type, Noun, Plural, Feminine, Fallback,
                    (authored, fondos) => readAuthored(authored), (authored, fondos, value) => writeAuthored(authored, value),
                    (selection, fondos) => readEffective(selection), (selection, fondos, value) => writeEffective(selection, value), EmptyIsAutomatic)
            {
            }
        }

        /// <summary>
        /// One field of one element (I-74 Lote 04, ADR-0056). The row of the catalogue has no <c>At</c>: it says the kind of element its
        /// measure lives in, and each element has its own link, whose identity carries the place. With <c>EmptyIsAutomatic</c> null is a
        /// choice of the user (the measure is computed); a number never means it.
        /// </summary>
        internal sealed record Place(
            SelectivePlaceKind Kind,
            bool EmptyIsAutomatic,
            Func<SelectivePalletDesignDocument, SelectivePlace, double?> ReadAuthored,
            Action<SelectivePalletDesignDocument, SelectivePlace, double?> WriteAuthored,
            Func<SelectivePalletDesign, SelectivePlace, double?> ReadEffective,
            Action<SelectivePalletDesign, SelectivePlace, double?> WriteEffective,
            SelectivePlace? At = null) : SelectiveLinkedTarget
        {
            internal static Place OfCell(bool emptyIsAutomatic,
                Func<SelectiveCellDocument, double?> readAuthored, Action<SelectiveCellDocument, double?> writeAuthored,
                Func<SelectiveCell, double?> readEffective, Action<SelectiveCell, double?> writeEffective)
                => new Place(SelectivePlaceKind.Cell, emptyIsAutomatic,
                    (authored, at) => readAuthored(SelectivePlaces.Cell(authored, at)), (authored, at, value) => writeAuthored(SelectivePlaces.Cell(authored, at), value),
                    (design, at) => readEffective(SelectivePlaces.Cell(design, at)), (design, at, value) => writeEffective(SelectivePlaces.Cell(design, at), value));
        }

        /// <summary>
        /// One field of one element of a family (I-74 Lote 09, ADR-0062 §2): the selection that governs is found first, with the rules of
        /// <see cref="Family"/>, and then the element, of the kind the row says. Like <see cref="Place"/>, the row of the catalogue has no
        /// <c>At</c>: each element has its own link, whose identity carries the place.
        /// </summary>
        internal sealed record FamilyPlace(
            string Type,
            string Noun,
            string Plural,
            bool Feminine,
            SelectivePlaceKind Kind,
            Func<SafetySelectionDocument, SelectivePlace, double> ReadAuthored,
            Action<SafetySelectionDocument, SelectivePlace, double> WriteAuthored,
            Func<SelectiveSafetySelection, SelectivePlace, double> ReadEffective,
            Action<SelectiveSafetySelection, SelectivePlace, double> WriteEffective,
            SelectivePlace? At = null) : SelectiveLinkedTarget;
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
    internal sealed class SelectiveLinkedPropertyDescriptor : LinkedPropertyRow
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
            : base(propertyId, variableType, domain, text, field)
        {
            Target = target ?? throw new ArgumentNullException(nameof(target));
            Fit = fit;
        }

        /// <summary>Where the value lives.</summary>
        internal SelectiveLinkedTarget Target { get; }

        /// <summary>Its part in the fit of the «medios frentes»; null when its value does not enter it.</summary>
        internal SelectiveLinkedFit Fit { get; }

        /// <summary>
        /// Why the field does not take an option of its list from a variable, in a selection of a rack with that many fondos (I-74 Lote 18); null
        /// when it does. A row with none is judged by its list alone (<see cref="SelectiveChoiceOffers.Refusal"/>). It is asked of the value of
        /// a link and not of what the rack already had, which goes back as it was.
        /// </summary>
        internal Func<SelectiveSafetySelection, int, double, string> Refuses { get; init; }

        /// <inheritdoc />
        internal override bool EmptyIsAutomatic
            => Target is SelectiveLinkedTarget.Place { EmptyIsAutomatic: true } or SelectiveLinkedTarget.Family { EmptyIsAutomatic: true };

        /// <inheritdoc />
        internal override SelectivePlace? Place => Target switch
        {
            SelectiveLinkedTarget.Place place => place.At,
            SelectiveLinkedTarget.FamilyPlace element => element.At, // I-74 Lote 09 (ADR-0062): an element of a family is an element too
            _ => null,
        };

        /// <inheritdoc />
        internal override SelectivePlaceKind? ElementKind => Target switch
        {
            SelectiveLinkedTarget.Place place => place.Kind,
            SelectiveLinkedTarget.FamilyPlace element => element.Kind,
            _ => null,
        };

        /// <summary>This row for one element (I-74 Lote 04, ADR-0056): the same data, with its identity, its place and its name.</summary>
        internal SelectiveLinkedPropertyDescriptor AtPlace(SelectivePlace place)
        {
            SelectiveLinkedTarget target = Target switch
            {
                SelectiveLinkedTarget.Place element => element with { At = place },
                SelectiveLinkedTarget.FamilyPlace element => element with { At = place },
                _ => throw new InvalidOperationException("La fila '" + PropertyId + "' no es de un elemento."),
            };
            return new SelectiveLinkedPropertyDescriptor(place.Of(PropertyId), VariableType, Domain, target, TextAt(place), Field, Fit) { Refuses = Refuses };
        }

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

        /// <summary>How many rows the set has, those of an element included.</summary>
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

        /// <summary>
        /// The descriptor for a property, when this set knows it. A miss is what makes a token UNKNOWN. The measure of an element is only
        /// known with its place, in its canonical form (I-74 Lote 04, ADR-0056): its row alone governs nothing.
        /// </summary>
        internal bool TryGetDescriptor(PropertyId propertyId, out SelectiveLinkedPropertyDescriptor descriptor)
        {
            descriptor = null;
            if (propertyId.IsEmpty) return false;
            if (_byProperty.TryGetValue(propertyId, out var row))
            {
                if (IsOfAnElement(row)) return false;
                descriptor = row;
                return true;
            }

            if (!TryGetRow(propertyId, out row) || row.ElementKind is not { } kind
                || !SelectivePlace.TryRead(propertyId, kind, out var place)) return false;
            descriptor = row.AtPlace(place);
            return true;
        }

        /// <summary>The row of the catalogue a property comes from: itself, or the one of its measure when it has a place.</summary>
        internal bool TryGetRow(PropertyId propertyId, out SelectiveLinkedPropertyDescriptor row)
        {
            row = null;
            return !propertyId.IsEmpty && _byProperty.TryGetValue(SelectivePlace.BaseOf(propertyId), out row);
        }

        internal bool Contains(PropertyId propertyId) => TryGetDescriptor(propertyId, out _);

        /// <summary>The rows whose measure lives in an element, in the order of their texts: each one gives a link to every element of its kind.</summary>
        internal IReadOnlyList<SelectiveLinkedPropertyDescriptor> OfElements()
            => _byProperty.Values.Where(IsOfAnElement).OrderBy(row => row.Text?.Order ?? int.MaxValue)
                .ThenBy(row => row.PropertyId.Value, StringComparer.Ordinal).ToList();

        /// <summary>
        /// The rows one rack has to be asked about: those of <see cref="Ordered"/>, then one for each element that <paramref name="tokens"/>
        /// name, ordered Ordinal. A token this set does not know is not here: who reads the bindings refuses it.
        /// </summary>
        internal IReadOnlyList<SelectiveLinkedPropertyDescriptor> RowsFor(IEnumerable<string> tokens)
        {
            var rows = new List<SelectiveLinkedPropertyDescriptor>(Ordered());
            foreach (var token in (tokens ?? Enumerable.Empty<string>()).Distinct(StringComparer.Ordinal).OrderBy(token => token, StringComparer.Ordinal))
            {
                if (PropertyId.TryParse(token, out var property) && TryGetDescriptor(property, out var row) && row.Place.HasValue) rows.Add(row);
            }

            return rows;
        }

        /// <summary>The rows of a rack whose bindings are those of <paramref name="authored"/>.</summary>
        internal IReadOnlyList<SelectiveLinkedPropertyDescriptor> RowsFor(params SelectivePalletDesignDocument[] authored)
            => RowsFor(authored.Where(document => document?.PropertyValues != null).SelectMany(document => document.PropertyValues.Keys));

        private static bool IsOfAnElement(SelectiveLinkedPropertyDescriptor row) => row.ElementKind.HasValue;

        /// <summary>
        /// The descriptors of the whole rack and of its families, ordered Ordinal by <see cref="PropertyId"/>: the ones every rack has.
        /// Deterministic on purpose: anything a caller derives from the catalogue — a scan, a diagnostic, a plan — must not depend on the
        /// enumeration order of a Dictionary. The measures of an element are asked by rack (<see cref="RowsFor(IEnumerable{string})"/>).
        /// </summary>
        internal IReadOnlyList<SelectiveLinkedPropertyDescriptor> Ordered()
        {
            var ordered = _byProperty.Values.Where(row => !IsOfAnElement(row)).ToList();
            ordered.Sort(static (left, right) =>
                string.Compare(left.PropertyId.Value, right.PropertyId.Value, StringComparison.Ordinal));
            return ordered;
        }
    }

    /// <summary>The measures that live in an element of the rack (I-74 Lote 04, ADR-0056): their identity with no place.</summary>
    public static class SelectiveElementMeasures
    {
        public static readonly PropertyId PalletFront = PropertyId.Parse("selective.cell.palletFront");
        public static readonly PropertyId PalletHeight = PropertyId.Parse("selective.cell.palletHeight");
        public static readonly PropertyId BeamLength = PropertyId.Parse("selective.cell.beamLength");

        /// <summary>I-74 Lote 13: the peralte of the larguero of a cell, one its larguero (and its back one) admit in the catalog.</summary>
        public static readonly PropertyId BeamPeralte = PropertyId.Parse("selective.cell.beamPeralte");
        public static readonly PropertyId Clear = PropertyId.Parse("selective.cell.clear");
        public static readonly PropertyId PalletDepth = PropertyId.Parse("selective.fondo.palletDepth");
        public static readonly PropertyId CabeceraDepth = PropertyId.Parse("selective.fondo.cabeceraDepth");
        public static readonly PropertyId Separator = PropertyId.Parse("selective.fondo.separator");
        public static readonly PropertyId FloorBeamRise = PropertyId.Parse("selective.front.floorBeamRise");
        public static readonly PropertyId HeaderHeight = PropertyId.Parse("selective.front.headerHeight");
        public static readonly PropertyId OwnPostPeralte = PropertyId.Parse("selective.post.peralte");

        /// <summary>«Larguero a piso en N1» of a front of a fondo: a yes/no (I-74 Lote 06, ADR-0058).</summary>
        public static readonly PropertyId FloorBeam = PropertyId.Parse("selective.front.floorBeam");

        /// <summary>
        /// I-74 Lote 09 (ADR-0062): the tope and the parrilla of a box of the grid of the safety (a front and a larguero, in every fondo), Sí
        /// when the box is not off.
        /// </summary>
        public static readonly PropertyId TopeCell = PropertyId.Parse("selective.safetyCell.tope");
        public static readonly PropertyId ParrillaCell = PropertyId.Parse("selective.safetyCell.parrilla");

        /// <summary>«Tarimas por nivel» of a cell: a whole number, governed by a variable of number (I-74 Lote 08, ADR-0060).</summary>
        public static readonly PropertyId PalletCount = PropertyId.Parse("selective.cell.palletCount");

        /// <summary>
        /// I-74 Lote 10: the length of a tramo of the «medio frente» (a length) and whether it carries largueros (a yes/no). The calculated
        /// tramo has no length of its own (it is what is left of the front): its length is not written.
        /// </summary>
        public static readonly PropertyId SegmentLength = PropertyId.Parse("selective.segment.length");
        public static readonly PropertyId SegmentLoaded = PropertyId.Parse("selective.segment.loaded");

        /// <summary>I-74 Lote 11: how much the front post of a post line rises above its cabecera, as a railing (I-75); 0 = none.</summary>
        public static readonly PropertyId RailingFront = PropertyId.Parse("selective.post.railingFront");

        /// <summary>I-74 Lote 11: the same for the back post (the last fondo).</summary>
        public static readonly PropertyId RailingBack = PropertyId.Parse("selective.post.railingBack");
    }

    /// <summary>The numbers with no unit that a variable of number can govern (I-74 Lote 08, ADR-0060), but for those of a cell.</summary>
    public static class SelectiveNumberProperties
    {
        /// <summary>«Escala de texto» of the rack (1 = text of 6 in).</summary>
        public static readonly PropertyId TextScale = PropertyId.Parse("selective.textScale");

        /// <summary>«Cantidad por nivel» of the parrilla: empty is «las que quepan», by hand only.</summary>
        public static readonly PropertyId ParrillaCount = PropertyId.Parse("selective.safety.parrillaCantidad");
    }

    /// <summary>
    /// The counts of the structure of the rack (I-74 Lote 08, ADR-0060 §§4-5): how many fondos, how many fronts a fondo has and how many levels
    /// a front has. A count IS the structure: it has no number of its own behind a link, and its accessors only read it. A variable changes
    /// it as typing the number in its field does (<c>SelectiveStructureCounts</c>): what grows copies, what shrinks leaves with its links.
    /// </summary>
    public static class SelectiveCountProperties
    {
        /// <summary>«Fondos» of the rack, 1 to 4.</summary>
        public static readonly PropertyId Fondos = PropertyId.Parse("selective.fondos");

        /// <summary>«Frentes» of a fondo.</summary>
        public static readonly PropertyId FondoFronts = PropertyId.Parse("selective.fondo.fronts");

        /// <summary>«Niveles» of a front of a fondo.</summary>
        public static readonly PropertyId FrontLevels = PropertyId.Parse("selective.front.levels");

        /// <summary>
        /// Whether <paramref name="property"/>, or the measure of its element, is a count of the structure, or the type of its cabeceras (Lote 18),
        /// which is put in the same way: the post, its peralte and the largueros a new rack of that type has go with it.
        /// </summary>
        public static bool IsCount(PropertyId property)
        {
            var measure = SelectivePlace.BaseOf(property);
            return measure == Fondos || measure == FondoFronts || measure == FrontLevels || measure == SelectiveChoiceProperties.HeaderType;
        }
    }

    /// <summary>The choices of a list that a variable of that list can govern (I-74 Lote 07, ADR-0059).</summary>
    public static class SelectiveChoiceProperties
    {
        /// <summary>The larguero of a cell, by its id in the catalog.</summary>
        public static readonly PropertyId Beam = PropertyId.Parse("selective.cell.beam");

        /// <summary>I-74 Lote 12: the back larguero of a cell (I-75), by its id in the catalog; the list «Larguero» too.</summary>
        public static readonly PropertyId BackBeam = PropertyId.Parse("selective.cell.backBeam");

        /// <summary>I-78: the sides of a cell that carry a larguero (<see cref="SelectiveBeamSidesOptions"/>): the list «Lados del larguero».</summary>
        public static readonly PropertyId BeamSides = PropertyId.Parse("selective.cell.beamSides");

        /// <summary>The post of the rack, by its id in the catalog (only a formed cabecera links it).</summary>
        public static readonly PropertyId Post = PropertyId.Parse("selective.postProfile");

        /// <summary>«Cotas»: the level of dimensions of the rack.</summary>
        public static readonly PropertyId Dimensions = PropertyId.Parse("selective.dimensions");

        /// <summary>I-74 Lote 18: the type of every cabecera of the rack (<see cref="HeaderTypes"/>), which is of its structure.</summary>
        public static readonly PropertyId HeaderType = PropertyId.Parse("selective.headerType");

        /// <summary>I-74 Lote 18: the dimension style of the rack (<see cref="DrawingDimensionStyles"/>).</summary>
        public static readonly PropertyId DimensionStyle = PropertyId.Parse("selective.dimensionStyle");

        public static readonly PropertyId TopeVariant = PropertyId.Parse("selective.safety.topeVariante");
        public static readonly PropertyId ParrillaVariant = PropertyId.Parse("selective.safety.parrillaVariante");
        public static readonly PropertyId BotaVariant = PropertyId.Parse("selective.safety.botaVariante");
        public static readonly PropertyId LateralVariant = PropertyId.Parse("selective.safety.lateralVariante");
        public static readonly PropertyId DesviadorVariant = PropertyId.Parse("selective.safety.desviadorVariante");

        /// <summary>The variants of the five families, in the order of the window.</summary>
        public static IReadOnlyList<PropertyId> Variants { get; } = new[] { TopeVariant, ParrillaVariant, BotaVariant, LateralVariant, DesviadorVariant };

        /// <summary>The choices of the whole rack: they have a state in every rack, as its measures and its yes/no.</summary>
        public static IReadOnlyList<PropertyId> OfTheRack { get; } = new[] { HeaderType, Post, Dimensions, DimensionStyle };

        /// <summary>The number an option travels with (<see cref="ChoiceCodes"/>); null for an empty one.</summary>
        public static double? Of(string text) => ChoiceCodes.OfOrNull(text);
    }

    /// <summary>The yes/no of the whole rack and of the safety families that a variable Sí/No can govern (I-74 Lote 06, ADR-0058).</summary>
    public static class SelectiveYesNoProperties
    {
        public static readonly PropertyId DrawBasePlate = PropertyId.Parse("selective.drawBasePlate");
        public static readonly PropertyId NumberFronts = PropertyId.Parse("selective.numberFronts");
        public static readonly PropertyId NumberLevels = PropertyId.Parse("selective.numberLevels");
        public static readonly PropertyId DrawRackName = PropertyId.Parse("selective.drawRackName");
        public static readonly PropertyId DrawPallets = PropertyId.Parse("selective.drawPallets");
        public static readonly PropertyId TopeFrontal = PropertyId.Parse("selective.safety.topeFrontal");
        public static readonly PropertyId ParrillaFrontal = PropertyId.Parse("selective.safety.parrillaFrontal");
        public static readonly PropertyId ParrillaLateral = PropertyId.Parse("selective.safety.parrillaLateral");

        /// <summary>I-74 Lote 09 (ADR-0062): each box of «Mostrar cotas en», a yes/no of the rack.</summary>
        public static readonly PropertyId DimensionsFrontal = PropertyId.Parse("selective.dimensionsFrontal");
        public static readonly PropertyId DimensionsLateral = PropertyId.Parse("selective.dimensionsLateral");
        public static readonly PropertyId DimensionsPlanta = PropertyId.Parse("selective.dimensionsPlanta");

        /// <summary>The three boxes of «Mostrar cotas en», with the type of view each one says.</summary>
        public static IReadOnlyList<(PropertyId Property, DimensionViewKind Kind)> DimensionViews { get; } = new[]
        {
            (DimensionsFrontal, DimensionViewKind.Frontal),
            (DimensionsLateral, DimensionViewKind.Lateral),
            (DimensionsPlanta, DimensionViewKind.Planta),
        };

        /// <summary>The yes/no of the whole rack, in the order of the window: the five of the Lote 06 and the three views (Lote 09).</summary>
        public static IReadOnlyList<PropertyId> OfTheRack { get; } = new[]
        {
            DrawBasePlate, NumberFronts, NumberLevels, DrawRackName, DrawPallets, DimensionsFrontal, DimensionsLateral, DimensionsPlanta,
        };

        /// <summary>The number of a yes/no.</summary>
        public static double Of(bool value) => value ? VariableTypes.Yes : VariableTypes.No;

        /// <summary>The yes/no of a number: anything that is not 0 is «Sí», as a stored one is only ever 1 or 0.</summary>
        public static bool Is(double value) => value != VariableTypes.No;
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
        /// <summary>The width of the parrilla, named because it has a rule of its own (<c>SelectiveParrillaPlan.WidthRefusal</c>).</summary>
        internal static readonly PropertyId ParrillaWidth = PropertyId.Parse("selective.safety.parrillaAncho");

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

                // I-74 Lote 04 (ADR-0056). The width of the parrilla: empty is the width of the pallet, so its fallback is «automatic».
                new SelectiveLinkedPropertyDescriptor(
                    ParrillaWidth,
                    VariableType.Length,
                    LinkedPropertyDomain.Positive,
                    new SelectiveLinkedTarget.Family(
                        SelectiveSafetyDefaults.ParrillaType, "parrilla", "parrillas", true, 0.0,
                        authored => authored.ParrillaFrente,
                        (authored, value) => authored.ParrillaFrente = value,
                        selection => selection.ParrillaFrente,
                        (selection, value) => selection.ParrillaFrente = value,
                        EmptyIsAutomatic: true),
                    new SelectiveLinkedText("Ancho de la parrilla", "el ancho de la parrilla", "su ancho de parrilla", "un ancho de parrilla", false, 6),
                    new SelectiveLinkedField(ParrillaWidth, "width", "Ancho de cada parrilla", "in", "Vacío = el ancho de la tarima.", 6)),

                // The measures of a cell.
                OfElement(SelectiveElementMeasures.PalletFront, false,
                    SelectiveLinkedTarget.Place.OfCell(false,
                        cell => cell.Frente, (cell, value) => cell.Frente = value.Value,
                        cell => cell.Pallet.Frente, (cell, value) => cell.Pallet.Frente = value.Value),
                    "Ancho de tarima", "ancho de tarima", 7,
                    new SelectiveLinkedFit(2, null, "porque el largo del larguero depende del ancho de la tarima")),
                OfElement(SelectiveElementMeasures.PalletHeight, false,
                    SelectiveLinkedTarget.Place.OfCell(false,
                        cell => cell.Alto, (cell, value) => cell.Alto = value.Value,
                        cell => cell.Pallet.Alto, (cell, value) => cell.Pallet.Alto = value.Value),
                    "Alto de tarima", "alto de tarima", 8),
                OfElement(SelectiveElementMeasures.BeamLength, false,
                    SelectiveLinkedTarget.Place.OfCell(true,
                        cell => cell.BeamLengthOverride, (cell, value) => cell.BeamLengthOverride = value,
                        cell => cell.BeamLengthOverride, (cell, value) => cell.BeamLengthOverride = value),
                    "Largo de larguero", "largo de larguero", 9,
                    new SelectiveLinkedFit(3, null, "porque los tramos se reparten el largo del larguero")),
                // I-74 Lote 13: the peralte of the larguero of a cell. Whether its larguero and its back one admit it is judged once every value
                // is in (SelectiveLinkedValues.PeralteRefusal): a variable of the larguero written before it takes the first one it admits.
                OfElement(SelectiveElementMeasures.BeamPeralte, false,
                    SelectiveLinkedTarget.Place.OfCell(false,
                        cell => cell.BeamPeralte, (cell, value) => cell.BeamPeralte = value.Value,
                        cell => cell.BeamPeralte, (cell, value) => cell.BeamPeralte = value.Value),
                    "Peralte del larguero", "peralte del larguero", 50),
                OfElement(SelectiveElementMeasures.Clear, false,
                    SelectiveLinkedTarget.Place.OfCell(true,
                        cell => cell.ClearOverride, (cell, value) => cell.ClearOverride = value,
                        cell => cell.ClearOverride, (cell, value) => cell.ClearOverride = value),
                    "Claro debajo", "claro debajo del larguero", 10),

                // The measures of a fondo. The first one has a field of its own in the document, and an extra one with none takes that one.
                OfElement(SelectiveElementMeasures.PalletDepth, true,
                    new SelectiveLinkedTarget.Place(SelectivePlaceKind.Fondo, false,
                        (authored, at) => SelectivePlaces.Depth(authored.PalletDepth, authored.ExtraFondoDepths, at.A),
                        (authored, at, value) =>
                        {
                            if (at.A == 0) authored.PalletDepth = value.Value;
                            else SelectivePlaces.Put(authored.ExtraFondoDepths ??= new List<double>(), at.A - 1, value.Value, SelectivePlaces.Zero);
                        },
                        (design, at) => SelectivePlaces.Depth(design.PalletDepth, design.ExtraFondoDepths, at.A),
                        (design, at, value) =>
                        {
                            if (at.A == 0) design.PalletDepth = value.Value;
                            else SelectivePlaces.Put(design.ExtraFondoDepths, at.A - 1, value.Value, SelectivePlaces.Zero);
                        }),
                    "Profundidad de tarima", "profundidad de tarima", 11),
                OfElement(SelectiveElementMeasures.CabeceraDepth, true,
                    new SelectiveLinkedTarget.Place(SelectivePlaceKind.Fondo, true,
                        (authored, at) => SelectivePlaces.At(authored.CabeceraFondoOverrides, at.A),
                        (authored, at, value) => SelectivePlaces.Put(
                            authored.CabeceraFondoOverrides ??= new List<double>(), at.A, value ?? 0.0, SelectivePlaces.Zero),
                        (design, at) => SelectivePlaces.At(design.CabeceraFondoOverrides, at.A),
                        (design, at, value) => SelectivePlaces.Put(design.CabeceraFondoOverrides, at.A, value ?? 0.0, SelectivePlaces.Zero)),
                    "Profundidad de cabecera", "profundidad de cabecera", 12),
                OfElement(SelectiveElementMeasures.Separator, true,
                    new SelectiveLinkedTarget.Place(SelectivePlaceKind.Separator, false,
                        (authored, at) => SelectiveDepthLayout.Separator(authored.SeparatorLengths, at.A),
                        (authored, at, value) =>
                        {
                            var all = authored.SeparatorLengths ??= new List<double>();
                            SelectivePlaces.Put(all, at.A, value.Value, gap => SelectiveDepthLayout.Separator(all, gap));
                        },
                        (design, at) => SelectiveDepthLayout.Separator(design.SeparatorLengths, at.A),
                        (design, at, value) => SelectivePlaces.Put(
                            design.SeparatorLengths, at.A, value.Value, gap => SelectiveDepthLayout.Separator(design.SeparatorLengths, gap))),
                    "Separación", "separación", 13),

                // The measures of a front of a fondo. A front with no rise of its own takes the one of the rack (documents of before ID14).
                OfElement(SelectiveElementMeasures.FloorBeamRise, true,
                    new SelectiveLinkedTarget.Place(SelectivePlaceKind.Front, false,
                        (authored, at) => SelectivePlaces.Bay(authored, at).FloorBeamRiseOverride ?? authored.FloorBeamRise,
                        (authored, at, value) => SelectivePlaces.Bay(authored, at).FloorBeamRiseOverride = value,
                        (design, at) => SelectivePlaces.Bay(design, at).FloorBeamRiseOverride ?? design.FloorBeamRise,
                        (design, at, value) => SelectivePlaces.Bay(design, at).FloorBeamRiseOverride = value),
                    "Elevación del larguero a piso", "elevación del larguero a piso", 14, domain: LinkedPropertyDomain.NonNegative),
                OfElement(SelectiveElementMeasures.HeaderHeight, true,
                    new SelectiveLinkedTarget.Place(SelectivePlaceKind.Front, true,
                        (authored, at) => SelectivePlaces.Bay(authored, at).HeightOverride,
                        (authored, at, value) => SelectivePlaces.Bay(authored, at).HeightOverride = value,
                        (design, at) => SelectivePlaces.Bay(design, at).HeightOverride,
                        (design, at, value) => SelectivePlaces.Bay(design, at).HeightOverride = value),
                    "Altura manual de cabecera", "altura manual de cabecera", 15),

                // The own peralte of a post, the same post in every fondo.
                OfElement(SelectiveElementMeasures.OwnPostPeralte, false,
                    new SelectiveLinkedTarget.Place(SelectivePlaceKind.Post, true,
                        (authored, at) => SelectivePlaces.At(authored.PostPeraltes, at.A),
                        (authored, at, value) => SelectivePlaces.Put(authored.PostPeraltes ??= new List<double>(), at.A, value ?? 0.0, SelectivePlaces.Zero),
                        (design, at) => SelectivePlaces.At(design.PostPeraltes, at.A),
                        (design, at, value) => SelectivePlaces.Put(design.PostPeraltes, at.A, value ?? 0.0, SelectivePlaces.Zero)),
                    "Peralte propio", "peralte propio", 16,
                    new SelectiveLinkedFit(4, null, "porque cada poste intermedio ocupa más con más peralte")),

                // I-74 Lote 06 (ADR-0058). The yes/no: governed only by a variable Sí/No, 1 or 0 where the measures keep a number. Each
                // accessor still moves exactly one value; the bool of the document or of the design is read as 1 or 0.
                YesNoOfRack(SelectiveYesNoProperties.DrawBasePlate, "basePlate", "Dibujar placa base", "dibujar la placa base", 17, 10,
                    authored => authored.DrawBasePlate ?? true, (authored, value) => authored.DrawBasePlate = value,
                    design => design.DrawBasePlate, (design, value) => design.DrawBasePlate = value),
                YesNoOfRack(SelectiveYesNoProperties.NumberFronts, "numberFronts", "Numerar frentes", "numerar los frentes", 18, 11,
                    authored => authored.NumberFronts, (authored, value) => authored.NumberFronts = value,
                    design => design.NumberFronts, (design, value) => design.NumberFronts = value),
                YesNoOfRack(SelectiveYesNoProperties.NumberLevels, "numberLevels", "Numerar niveles", "numerar los niveles", 19, 12,
                    authored => authored.NumberLevels, (authored, value) => authored.NumberLevels = value,
                    design => design.NumberLevels, (design, value) => design.NumberLevels = value),
                YesNoOfRack(SelectiveYesNoProperties.DrawRackName, "rackName", "Colocar nombre de rack", "colocar el nombre del rack", 20, 13,
                    authored => authored.DrawRackName, (authored, value) => authored.DrawRackName = value,
                    design => design.DrawRackName, (design, value) => design.DrawRackName = value),
                YesNoOfRack(SelectiveYesNoProperties.DrawPallets, "pallets", "Mostrar tarimas", "mostrar las tarimas", 21, 14,
                    authored => authored.DrawPallets, (authored, value) => authored.DrawPallets = value,
                    design => design.DrawPallets, (design, value) => design.DrawPallets = value),

                // I-74 Lote 09 (ADR-0062 §6): each box of «Mostrar cotas en» puts only the mark of its view, and a rack with no policy (every
                // view) keeps none while its box says Sí.
                DimensionViewOfRack(SelectiveYesNoProperties.DimensionsFrontal, DimensionViewKind.Frontal, "dimensionsFrontal",
                    "Cotas en la frontal", "mostrar cotas en la frontal", 40, 25),
                DimensionViewOfRack(SelectiveYesNoProperties.DimensionsLateral, DimensionViewKind.Lateral, "dimensionsLateral",
                    "Cotas en la lateral", "mostrar cotas en la lateral", 41, 26),
                DimensionViewOfRack(SelectiveYesNoProperties.DimensionsPlanta, DimensionViewKind.Planta, "dimensionsPlanta",
                    "Cotas en la planta", "mostrar cotas en la planta", 42, 27),

                // The tope draws in the frontal only when asked (false by default); the parrilla, in both views unless asked not to.
                YesNoOfFamily(SelectiveYesNoProperties.TopeFrontal, SelectiveSafetyDefaults.TopeType, "tope", "topes", false, false,
                    "topeFrontal", "Dibujar también en la frontal", "Tope en la frontal", "dibujar el tope en la frontal", 22, 7,
                    authored => authored.TopeFrontal, (authored, value) => authored.TopeFrontal = value,
                    selection => selection.TopeFrontal, (selection, value) => selection.TopeFrontal = value),
                YesNoOfFamily(SelectiveYesNoProperties.ParrillaFrontal, SelectiveSafetyDefaults.ParrillaType, "parrilla", "parrillas", true, true,
                    "parrillaFrontal", "Dibujar en la frontal", "Parrilla en la frontal", "dibujar la parrilla en la frontal", 23, 8,
                    authored => authored.ParrillaFrontal, (authored, value) => authored.ParrillaFrontal = value,
                    selection => selection.ParrillaFrontal, (selection, value) => selection.ParrillaFrontal = value),
                YesNoOfFamily(SelectiveYesNoProperties.ParrillaLateral, SelectiveSafetyDefaults.ParrillaType, "parrilla", "parrillas", true, true,
                    "parrillaLateral", "Dibujar en la lateral", "Parrilla en la lateral", "dibujar la parrilla en la lateral", 24, 9,
                    authored => authored.ParrillaLateral, (authored, value) => authored.ParrillaLateral = value,
                    selection => selection.ParrillaLateral, (selection, value) => selection.ParrillaLateral = value),

                // «Larguero a piso en N1» of each front of a fondo.
                new SelectiveLinkedPropertyDescriptor(SelectiveElementMeasures.FloorBeam, VariableType.Boolean, LinkedPropertyDomain.YesNo,
                    new SelectiveLinkedTarget.Place(SelectivePlaceKind.Front, false,
                        (authored, at) => SelectiveYesNoProperties.Of(SelectivePlaces.Bay(authored, at).FloorBeam),
                        (authored, at, value) => SelectivePlaces.Bay(authored, at).FloorBeam = SelectiveYesNoProperties.Is(value.Value),
                        (design, at) => SelectiveYesNoProperties.Of(SelectivePlaces.Bay(design, at).FloorBeam),
                        (design, at, value) => SelectivePlaces.Bay(design, at).FloorBeam = SelectiveYesNoProperties.Is(value.Value)),
                    new SelectiveLinkedText("Larguero a piso", "el larguero a piso", "su larguero a piso", "un larguero a piso", false, 25)),

                // I-74 Lote 07 (ADR-0059). The choices: governed only by a variable of their own list, the number of the option where the
                // measures keep a number. Each accessor still moves exactly one value, the text of the option; whether a rack takes it is
                // judged before it is written (SelectiveChoiceOffers), and the peralte a larguero takes is settled there too.
                new SelectiveLinkedPropertyDescriptor(SelectiveChoiceProperties.Beam, VariableType.ChoiceBeam, LinkedPropertyDomain.Choice,
                    SelectiveLinkedTarget.Place.OfCell(false,
                        cell => ChoiceCodes.OfOrNull(cell.BeamId), (cell, value) => cell.BeamId = ChoiceCodes.TextOf(value) ?? cell.BeamId,
                        cell => ChoiceCodes.OfOrNull(cell.BeamId), (cell, value) => cell.BeamId = ChoiceCodes.TextOf(value) ?? cell.BeamId),
                    new SelectiveLinkedText("Larguero", "el larguero", "su larguero", "un larguero", false, 26)),
                // I-74 Lote 12: the back larguero of a cell (I-75), by a variable of the same list. It reads the one the cell names, the front
                // one when it has none; the front one itself is kept as none of its own, as the list does by hand. Whether it holds with the
                // front larguero of its cell is judged once every value is in (SelectiveLinkedValues.BackBeamRefusal).
                new SelectiveLinkedPropertyDescriptor(SelectiveChoiceProperties.BackBeam, VariableType.ChoiceBeam, LinkedPropertyDomain.Choice,
                    SelectiveLinkedTarget.Place.OfCell(false,
                        cell => ChoiceCodes.OfOrNull(SelectiveBackBeam.OrFront(cell.BackBeamId, cell.BeamId)),
                        (cell, value) => cell.BackBeamId = SelectiveBackBeam.Own(ChoiceCodes.TextOf(value) ?? cell.BackBeamId, cell.BeamId),
                        cell => ChoiceCodes.OfOrNull(SelectiveBackBeam.OrFront(cell.BackBeamId, cell.BeamId)),
                        (cell, value) => cell.BackBeamId = SelectiveBackBeam.Own(ChoiceCodes.TextOf(value) ?? cell.BackBeamId, cell.BeamId)),
                    new SelectiveLinkedText("Larguero trasero", "el larguero trasero", "su larguero trasero", "un larguero trasero", false, 49)),
                // I-78: the sides of a cell that carry a larguero, by a variable of its own list. Both is stored as nothing, as by hand.
                new SelectiveLinkedPropertyDescriptor(SelectiveChoiceProperties.BeamSides, VariableType.ChoiceBeamSides, LinkedPropertyDomain.Choice,
                    SelectiveLinkedTarget.Place.OfCell(false,
                        cell => SelectiveBeamSidesOptions.Code(SelectiveBeamSidesRules.FromStored(cell.BeamSides)),
                        (cell, value) => cell.BeamSides = SelectiveBeamSidesRules.ToStored(SelectiveBeamSidesOptions.Of(value ?? 0.0) ?? SelectiveBeamSidesRules.FromStored(cell.BeamSides)),
                        cell => SelectiveBeamSidesOptions.Code(cell.BeamSides),
                        (cell, value) => cell.BeamSides = SelectiveBeamSidesOptions.Of(value ?? 0.0) ?? cell.BeamSides),
                    new SelectiveLinkedText("Lados del larguero", "el lado del larguero", "el lado de su larguero", "un lado del larguero", false, 60)),
                new SelectiveLinkedPropertyDescriptor(SelectiveChoiceProperties.Post, VariableType.ChoicePost, LinkedPropertyDomain.Choice,
                    new SelectiveLinkedTarget.Rack(
                        authored => ChoiceCodes.OfOrNull(authored.PostId) ?? 0.0,
                        (authored, value) => authored.PostId = ChoiceCodes.TextOf(value) ?? authored.PostId,
                        design => ChoiceCodes.OfOrNull(design.PostId) ?? 0.0,
                        (design, value) => design.PostId = ChoiceCodes.TextOf(value) ?? design.PostId),
                    new SelectiveLinkedText("Poste", "el poste", "su poste", "un poste", false, 27),
                    new SelectiveLinkedField(SelectiveChoiceProperties.Post, "post", "Poste", null, null, 15)),
                new SelectiveLinkedPropertyDescriptor(SelectiveChoiceProperties.Dimensions, VariableType.ChoiceDimensions, LinkedPropertyDomain.Choice,
                    new SelectiveLinkedTarget.Rack(
                        authored => ChoiceCodes.Of(SelectiveChoiceOffers.DimensionsText(authored.Dimensions)),
                        (authored, value) => authored.Dimensions = SelectiveChoiceOffers.DimensionsOf(ChoiceCodes.TextOf(value)) is { } detail ? (int)detail : authored.Dimensions,
                        design => ChoiceCodes.Of(design.Dimensions.ToString()),
                        (design, value) => design.Dimensions = SelectiveChoiceOffers.DimensionsOf(ChoiceCodes.TextOf(value)) ?? design.Dimensions),
                    new SelectiveLinkedText("Cotas", "las cotas", "sus cotas", "unas cotas", true, 28),
                    new SelectiveLinkedField(SelectiveChoiceProperties.Dimensions, "dimensions", "Cotas", null, null, 16)),
                // I-74 Lote 18: the dimension style, a rack with none being «(Automático)». The one whose style the drawing lacks is judged where
                // the styles are known (DrawingDimensionStyles), never here.
                new SelectiveLinkedPropertyDescriptor(SelectiveChoiceProperties.DimensionStyle, VariableType.ChoiceDimensionStyle, LinkedPropertyDomain.Choice,
                    new SelectiveLinkedTarget.Rack(
                        authored => DrawingDimensionStyles.Code(authored.DimensionStyle), (authored, value) => authored.DimensionStyle = DrawingDimensionStyles.Of(value),
                        design => DrawingDimensionStyles.Code(design.DimensionStyle), (design, value) => design.DimensionStyle = DrawingDimensionStyles.Of(value)),
                    new SelectiveLinkedText("Estilo de cota", "el estilo de cota", "su estilo de cota", "un estilo de cota", false, 59),
                    new SelectiveLinkedField(SelectiveChoiceProperties.DimensionStyle, "dimStyle", "Estilo de cota", null, null, 33)),
                ChoiceOfFamily(SelectiveChoiceProperties.TopeVariant, VariableType.ChoiceTopeVariant, SelectiveSafetyDefaults.TopeType,
                    "tope", "topes", false, "topeVariante", "Variante del tope", 29, 17),
                ChoiceOfFamily(SelectiveChoiceProperties.ParrillaVariant, VariableType.ChoiceParrillaVariant, SelectiveSafetyDefaults.ParrillaType,
                    "parrilla", "parrillas", true, "parrillaVariante", "Variante de la parrilla", 30, 18),
                ChoiceOfFamily(SelectiveChoiceProperties.BotaVariant, VariableType.ChoiceBotaVariant, SelectiveSafetyDefaults.BotaType,
                    "bota", "botas", true, "botaVariante", "Variante de la bota", 31, 19),
                ChoiceOfFamily(SelectiveChoiceProperties.LateralVariant, VariableType.ChoiceLateralVariant, SelectiveSafetyDefaults.LateralType,
                    "protector lateral", "protectores laterales", false, "lateralVariante", "Variante del protector lateral", 32, 20),
                ChoiceOfFamily(SelectiveChoiceProperties.DesviadorVariant, VariableType.ChoiceDesviadorVariant, SelectiveSafetyDefaults.DesviadorType,
                    "desviador", "desviadores", false, "desviadorVariante", "Variante del desviador", 33, 21),

                // I-74 Lote 08 (ADR-0060). The numbers with no unit: governed by a variable of number, said with no inches. Each accessor
                // still moves exactly one value; a whole number is written in its int once its domain admitted it.
                new SelectiveLinkedPropertyDescriptor(SelectiveNumberProperties.TextScale, VariableType.Number, LinkedPropertyDomain.PositiveNumber,
                    new SelectiveLinkedTarget.Rack(
                        authored => authored.AnnotationScale is > 0.0 and var scale ? scale : 1.0, // an empty one is drawn as 1, as ToDomain reads it
                        (authored, value) => authored.AnnotationScale = value,
                        design => design.AnnotationScale,
                        (design, value) => design.AnnotationScale = value),
                    new SelectiveLinkedText("Escala de texto", "la escala de texto", "su escala de texto", "una escala de texto", true, 34),
                    new SelectiveLinkedField(SelectiveNumberProperties.TextScale, "scale", "Escala de texto", null, "1 = texto de 6 in.", 22)),
                new SelectiveLinkedPropertyDescriptor(SelectiveElementMeasures.PalletCount, VariableType.Number, LinkedPropertyDomain.WholeAtLeast1,
                    SelectiveLinkedTarget.Place.OfCell(false,
                        cell => cell.PalletCount, (cell, value) => cell.PalletCount = Whole(value.Value),
                        cell => cell.PalletCount, (cell, value) => cell.PalletCount = Whole(value.Value)),
                    new SelectiveLinkedText("Tarimas por nivel", "la cantidad de tarimas por nivel", "su cantidad de tarimas por nivel",
                        "una cantidad de tarimas por nivel", true, 35),
                    null,
                    // It enters the length of the larguero, as the width of the pallet.
                    new SelectiveLinkedFit(5, null, "porque el largo del larguero depende de las tarimas por nivel")),
                new SelectiveLinkedPropertyDescriptor(SelectiveNumberProperties.ParrillaCount, VariableType.Number, LinkedPropertyDomain.WholeAtLeast1,
                    new SelectiveLinkedTarget.Family(
                        SelectiveSafetyDefaults.ParrillaType, "parrilla", "parrillas", true, 0.0,
                        authored => authored.ParrillaCantidad,
                        (authored, value) => authored.ParrillaCantidad = value is > 0.0 ? Whole(value.Value) : null,
                        selection => selection.ParrillaCantidad,
                        (selection, value) => selection.ParrillaCantidad = Whole(value),
                        EmptyIsAutomatic: true),
                    new SelectiveLinkedText("Cantidad de parrillas por nivel", "la cantidad de parrillas por nivel", "su cantidad de parrillas por nivel",
                        "una cantidad de parrillas por nivel", true, 36),
                    new SelectiveLinkedField(SelectiveNumberProperties.ParrillaCount, "count", "Cantidad por nivel", null, "Vacía = las que quepan.", 23)),

                // I-74 Lote 09 (ADR-0062 §§1-3): the tope and the parrilla of each box of the grid of the safety, where the family keeps them.
                SafetyCellOfFamily(SelectiveElementMeasures.TopeCell, SelectiveSafetyDefaults.TopeType, "tope", "topes", false, "Tope", 43,
                    document => document.TopeOffCells, (document, cells) => document.TopeOffCells = cells, selection => selection.TopeOffCells),
                SafetyCellOfFamily(SelectiveElementMeasures.ParrillaCell, SelectiveSafetyDefaults.ParrillaType, "parrilla", "parrillas", true, "Parrilla", 44,
                    document => document.ParrillaOffCells, (document, cells) => document.ParrillaOffCells = cells, selection => selection.ParrillaOffCells),

                // I-74 Lote 10: the tramos of the «medio frente», each one in its fondo. The length enters the fit of the medios frentes; it is
                // not written in the calculated tramo, whose length is what is left of the front (writing one would change which tramo it is).
                OfElement(SelectiveElementMeasures.SegmentLength, true,
                    new SelectiveLinkedTarget.Place(SelectivePlaceKind.Segment, false,
                        (authored, at) => SelectivePlaces.Segment(authored, at)?.Length,
                        (authored, at, value) =>
                        {
                            if (SelectivePlaces.Bay(authored, at)?.Segments is { } segments && at.C != SelectivePlaces.Calculated(segments)) segments[at.C].Length = value.Value;
                        },
                        (design, at) => SelectivePlaces.Segment(design, at)?.Length,
                        (design, at, value) =>
                        {
                            if (SelectivePlaces.Bay(design, at)?.Segments is { } segments && at.C != SelectiveMedioFrente.CalculatedIndex(segments)) segments[at.C].Length = value.Value;
                        }),
                    "Longitud", "longitud", 45,
                    new SelectiveLinkedFit(6, null, "porque los tramos se reparten el frente")),
                new SelectiveLinkedPropertyDescriptor(SelectiveElementMeasures.SegmentLoaded, VariableType.Boolean, LinkedPropertyDomain.YesNo,
                    new SelectiveLinkedTarget.Place(SelectivePlaceKind.Segment, false,
                        (authored, at) => SelectivePlaces.Segment(authored, at) is { } segment ? SelectiveYesNoProperties.Of(segment.Loaded) : null,
                        (authored, at, value) => SelectivePlaces.Segment(authored, at).Loaded = SelectiveYesNoProperties.Is(value.Value),
                        (design, at) => SelectivePlaces.Segment(design, at) is { } segment ? SelectiveYesNoProperties.Of(segment.Loaded) : null,
                        (design, at, value) => SelectivePlaces.Segment(design, at).Loaded = SelectiveYesNoProperties.Is(value.Value)),
                    new SelectiveLinkedText("Con largueros", "«Con largueros» del tramo", "su «Con largueros»", "«Con largueros»", false, 46)),

                // I-74 Lote 11: the railing of the front and the back post of a post line (I-75), 0 = none. Its place is there only in a rack of
                // formed cabeceras and where the fondo reaches, the rules of the field: a structural rack has no railing to link.
                OfElement(SelectiveElementMeasures.RailingFront, false,
                    new SelectiveLinkedTarget.Place(SelectivePlaceKind.FrontPost, false,
                        (authored, at) => SelectivePlaces.At(authored.PostFrontExtensions, at.A) ?? 0.0,
                        (authored, at, value) => SelectivePlaces.Put(authored.PostFrontExtensions ??= new List<double>(), at.A, value ?? 0.0, SelectivePlaces.Zero),
                        (design, at) => SelectivePlaces.At(design.PostFrontExtensions, at.A) ?? 0.0,
                        (design, at, value) => SelectivePlaces.Put(design.PostFrontExtensions, at.A, value ?? 0.0, SelectivePlaces.Zero)),
                    "Barandal adelante", "barandal de adelante", 47, domain: LinkedPropertyDomain.NonNegative),
                OfElement(SelectiveElementMeasures.RailingBack, false,
                    new SelectiveLinkedTarget.Place(SelectivePlaceKind.BackPost, false,
                        (authored, at) => SelectivePlaces.At(authored.PostBackExtensions, at.A) ?? 0.0,
                        (authored, at, value) => SelectivePlaces.Put(authored.PostBackExtensions ??= new List<double>(), at.A, value ?? 0.0, SelectivePlaces.Zero),
                        (design, at) => SelectivePlaces.At(design.PostBackExtensions, at.A) ?? 0.0,
                        (design, at, value) => SelectivePlaces.Put(design.PostBackExtensions, at.A, value ?? 0.0, SelectivePlaces.Zero)),
                    "Barandal atrás", "barandal de atrás", 48, domain: LinkedPropertyDomain.NonNegative),

                // I-74 Lote 18: the type of the cabeceras, read and not written, as the counts below.
                new SelectiveLinkedPropertyDescriptor(SelectiveChoiceProperties.HeaderType, VariableType.ChoiceHeaderType, LinkedPropertyDomain.Choice,
                    new SelectiveLinkedTarget.Rack(
                        authored => HeaderTypes.Of(authored.HeaderConstruction ?? FrameConstruction.Formed), (authored, value) => { },
                        design => HeaderTypes.Of(design.HeaderConstruction), (design, value) => { }),
                    new SelectiveLinkedText("Tipo de cabecera", "el tipo de cabecera", "su tipo de cabecera", "un tipo de cabecera", false, 58),
                    new SelectiveLinkedField(SelectiveChoiceProperties.HeaderType, "headerConstruction", "Tipo de cabecera", null, null, 32)),

                // The counts of the structure (ADR-0060 §§4-5). Their accessors read the structure and write nothing: the count is the structure,
                // and a different one is put by SelectiveStructureCounts, as typing it in the field does. A count equal to the structure is done.
                new SelectiveLinkedPropertyDescriptor(SelectiveCountProperties.Fondos, VariableType.Number, LinkedPropertyDomain.FondoCount,
                    new SelectiveLinkedTarget.Rack(
                        authored => Math.Max(1, authored.DepthCount ?? 1), (authored, value) => { },
                        design => Math.Max(1, design.DepthCount), (design, value) => { }),
                    new SelectiveLinkedText("Fondos", "el número de fondos", "su número de fondos", "un número de fondos", false, 37),
                    new SelectiveLinkedField(SelectiveCountProperties.Fondos, "fondos", "Fondos", null, "1 = sencillo; de 2 a 4, doble profundidad.", 24)),
                new SelectiveLinkedPropertyDescriptor(SelectiveCountProperties.FondoFronts, VariableType.Number, LinkedPropertyDomain.WholeAtLeast1,
                    new SelectiveLinkedTarget.Place(SelectivePlaceKind.Fondo, false,
                        (authored, at) => SelectivePlaces.FrontCount(authored, at.A), (authored, at, value) => { },
                        (design, at) => SelectivePlaces.FrontCount(design, at.A), (design, at, value) => { }),
                    new SelectiveLinkedText("Frentes", "el número de frentes", "su número de frentes", "un número de frentes", false, 38)),
                new SelectiveLinkedPropertyDescriptor(SelectiveCountProperties.FrontLevels, VariableType.Number, LinkedPropertyDomain.WholeAtLeast1,
                    new SelectiveLinkedTarget.Place(SelectivePlaceKind.Front, false,
                        (authored, at) => SelectivePlaces.Bay(authored, at)?.Levels?.Count ?? 0, (authored, at, value) => { },
                        (design, at) => SelectivePlaces.Bay(design, at)?.Levels?.Count ?? 0, (design, at, value) => { }),
                    new SelectiveLinkedText("Niveles", "el número de niveles", "su número de niveles", "un número de niveles", false, 39)),
            };

            if (!TryCreate(descriptors.Concat(SelectiveSafetyProperties.Rows()), out var set, out var error))
            {
                // Unreachable with a literal, unique table. Reaching it means the catalogue itself is
                // malformed, which is an invariant violation and not something to resolve silently.
                throw new InvalidOperationException(
                    "El catalogo de propiedades vinculables del Selectivo es invalido: " + error);
            }

            return set;
        }

        // A row of the measure of an element: «la profundidad de tarima», «el ancho de tarima». Its place is added to these texts.
        private static SelectiveLinkedPropertyDescriptor OfElement(
            PropertyId property, bool feminine, SelectiveLinkedTarget.Place target, string title, string noun, int order, SelectiveLinkedFit fit = null,
            LinkedPropertyDomain domain = LinkedPropertyDomain.Positive)
            => new SelectiveLinkedPropertyDescriptor(property, VariableType.Length, domain, target,
                new SelectiveLinkedText(title, (feminine ? "la " : "el ") + noun, "su " + noun, (feminine ? "una " : "un ") + noun, feminine, order), null, fit);

        // A yes/no of the whole rack (ADR-0058): its texts say what it does («mostrar las tarimas»), and its field has no unit.
        private static SelectiveLinkedPropertyDescriptor YesNoOfRack(
            PropertyId property, string key, string title, string action, int textOrder, int fieldOrder,
            Func<SelectivePalletDesignDocument, bool> readAuthored, Action<SelectivePalletDesignDocument, bool> writeAuthored,
            Func<SelectivePalletDesign, bool> readEffective, Action<SelectivePalletDesign, bool> writeEffective)
            => new SelectiveLinkedPropertyDescriptor(property, VariableType.Boolean, LinkedPropertyDomain.YesNo,
                new SelectiveLinkedTarget.Rack(
                    authored => SelectiveYesNoProperties.Of(readAuthored(authored)),
                    (authored, value) => writeAuthored(authored, SelectiveYesNoProperties.Is(value)),
                    design => SelectiveYesNoProperties.Of(readEffective(design)),
                    (design, value) => writeEffective(design, SelectiveYesNoProperties.Is(value))),
                new SelectiveLinkedText(title, "«" + title + "»", "su «" + action + "»", "«" + title + "»", false, textOrder),
                new SelectiveLinkedField(property, key, title, null, null, fieldOrder));

        // The tope or the parrilla of a box of the grid of the safety (ADR-0062 §3): Sí when the family does not keep the box off. A write
        // that says what the box already is touches nothing, so the list keeps its order.
        internal static SelectiveLinkedPropertyDescriptor SafetyCellOfFamily(
            PropertyId property, string type, string noun, string plural, bool feminine, string title, int textOrder,
            Func<SafetySelectionDocument, List<GridCellDocument>> cellsOf, Action<SafetySelectionDocument, List<GridCellDocument>> putCells,
            Func<SelectiveSafetySelection, IList<SelectiveGridCell>> offCellsOf, SelectivePlaceKind kind = SelectivePlaceKind.SafetyCell)
        {
            static bool Is(int frente, int level, SelectivePlace at) => frente == at.A && level == at.B;
            bool OnAuthored(SafetySelectionDocument authored, SelectivePlace at)
                => !(cellsOf(authored)?.Any(cell => cell != null && Is(cell.Frente, cell.Level, at)) ?? false);
            bool OnEffective(SelectiveSafetySelection selection, SelectivePlace at)
                => !offCellsOf(selection).Any(cell => cell != null && Is(cell.Frente, cell.Level, at));
            return new SelectiveLinkedPropertyDescriptor(property, VariableType.Boolean, LinkedPropertyDomain.YesNo,
                new SelectiveLinkedTarget.FamilyPlace(type, noun, plural, feminine, kind,
                    (authored, at) => SelectiveYesNoProperties.Of(OnAuthored(authored, at)),
                    (authored, at, value) =>
                    {
                        var on = SelectiveYesNoProperties.Is(value);
                        if (OnAuthored(authored, at) == on) return;
                        var cells = cellsOf(authored) ?? new List<GridCellDocument>();
                        cells.RemoveAll(cell => cell != null && Is(cell.Frente, cell.Level, at));
                        if (!on) cells.Add(new GridCellDocument { Frente = at.A, Level = at.B });
                        putCells(authored, cells);
                    },
                    (selection, at) => SelectiveYesNoProperties.Of(OnEffective(selection, at)),
                    (selection, at, value) =>
                    {
                        var on = SelectiveYesNoProperties.Is(value);
                        if (OnEffective(selection, at) == on) return;
                        var cells = offCellsOf(selection);
                        foreach (var cell in cells.Where(cell => cell != null && Is(cell.Frente, cell.Level, at)).ToList()) cells.Remove(cell);
                        if (!on) cells.Add(new SelectiveGridCell { Frente = at.A, Level = at.B });
                    }),
                new SelectiveLinkedText(title, (feminine ? "la " : "el ") + noun, "su " + noun, (feminine ? "una " : "un ") + noun, feminine, textOrder));
        }

        // A box of «Mostrar cotas en» (ADR-0062 §6): the document keeps the int of the policy, the design its flags.
        private static SelectiveLinkedPropertyDescriptor DimensionViewOfRack(
            PropertyId property, DimensionViewKind kind, string key, string title, string action, int textOrder, int fieldOrder)
            => YesNoOfRack(property, key, title, action, textOrder, fieldOrder,
                authored => DimensionViewPolicy.Shows((DimensionViewVisibility?)authored.DimensionViews, kind),
                (authored, value) => authored.DimensionViews = (int?)DimensionViewPolicy.With((DimensionViewVisibility?)authored.DimensionViews, kind, value),
                design => DimensionViewPolicy.Shows(design.DimensionViews, kind),
                (design, value) => design.DimensionViews = DimensionViewPolicy.With(design.DimensionViews, kind, value));

        // A yes/no of a safety family. An empty field (a document of before the toggle) is its fallback, as the drawing reads it.
        private static SelectiveLinkedPropertyDescriptor YesNoOfFamily(
            PropertyId property, string type, string noun, string plural, bool feminine, bool fallback,
            string key, string shortLabel, string title, string action, int textOrder, int fieldOrder,
            Func<SafetySelectionDocument, bool?> readAuthored, Action<SafetySelectionDocument, bool?> writeAuthored,
            Func<SelectiveSafetySelection, bool> readEffective, Action<SelectiveSafetySelection, bool> writeEffective)
            => new SelectiveLinkedPropertyDescriptor(property, VariableType.Boolean, LinkedPropertyDomain.YesNo,
                new SelectiveLinkedTarget.Family(type, noun, plural, feminine, SelectiveYesNoProperties.Of(fallback),
                    authored => readAuthored(authored) is { } value ? SelectiveYesNoProperties.Of(value) : null,
                    (authored, value) => writeAuthored(authored, value is { } number ? SelectiveYesNoProperties.Is(number) : null),
                    selection => SelectiveYesNoProperties.Of(readEffective(selection)),
                    (selection, value) => writeEffective(selection, SelectiveYesNoProperties.Is(value))),
                new SelectiveLinkedText(title, "«" + title + "»", "su «" + action + "»", "«" + title + "»", false, textOrder),
                new SelectiveLinkedField(property, key, shortLabel, null, null, fieldOrder));

        // The variant of a safety family (ADR-0059): its piece in the catalog. A family the rack does not have has no field, and a variable
        // never takes one out: its list has no «Sin variante».
        private static SelectiveLinkedPropertyDescriptor ChoiceOfFamily(
            PropertyId property, VariableType type, string family, string noun, string plural, bool feminine, string key, string title,
            int textOrder, int fieldOrder)
            => new SelectiveLinkedPropertyDescriptor(property, type, LinkedPropertyDomain.Choice,
                new SelectiveLinkedTarget.Family(family, noun, plural, feminine, 0.0,
                    authored => ChoiceCodes.OfOrNull(authored.ElementId),
                    (authored, value) => authored.ElementId = ChoiceCodes.TextOf(value) ?? authored.ElementId,
                    selection => ChoiceCodes.OfOrNull(selection.ElementId) ?? 0.0,
                    (selection, value) => selection.ElementId = ChoiceCodes.TextOf(value) ?? selection.ElementId),
                new SelectiveLinkedText(title, "«" + title + "»", "su variante", "una variante", true, textOrder),
                new SelectiveLinkedField(property, key, "Variante", null, null, fieldOrder));

        // A whole number its domain already admitted, in the int that holds it.
        private static int Whole(double value) => (int)Math.Round(value);

        private static bool TryCreate(
            IEnumerable<SelectiveLinkedPropertyDescriptor> descriptors,
            out LinkedPropertyDescriptorSet set,
            out string error)
            => LinkedPropertyDescriptorSet.TryCreate(descriptors, out set, out error);
    }
}
