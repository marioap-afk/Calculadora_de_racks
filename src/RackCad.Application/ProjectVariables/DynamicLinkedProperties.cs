using System;
using System.Collections.Generic;
using System.Linq;
using RackCad.Application.Systems.Dynamic;
using RackCad.Application.VentanaRackCad;
using RackCad.Domain.Systems.Dynamic;

namespace RackCad.Application.ProjectVariables
{
    /// <summary>
    /// One linkable property of a Dinámico (I-74 Lote 15, ADR-0064 §1): what every row declares and how its value is read from the design and
    /// put in the draft. Both are mechanical: they move one value. A value is put through the draft, and not in the design, because the pallet and
    /// the positions of a Dinámico rebuild its modules: <see cref="DynamicDraftEditor"/> is the one piece that knows how.
    /// </summary>
    internal sealed class DynamicLinkedProperty : LinkedPropertyRow
    {
        internal DynamicLinkedProperty(
            PropertyId propertyId, VariableType variableType, LinkedPropertyDomain domain, SelectivePlaceKind? elementKind, bool isCount,
            Func<DynamicRackDesign, SelectivePlace, double> read, Func<DynamicDraftEditor, SelectivePlace, double> readDraft,
            Action<DynamicDraftEditor, SelectivePlace, double> put, SelectiveLinkedText text, SelectivePlace? place = null)
            : base(propertyId, variableType, domain, text, null)
        {
            ElementKind = elementKind;
            IsCount = isCount;
            ReadAt = read ?? throw new ArgumentNullException(nameof(read));
            ReadDraftAt = readDraft ?? throw new ArgumentNullException(nameof(readDraft));
            PutAt = put ?? throw new ArgumentNullException(nameof(put));
            Place = place;
        }

        private Func<DynamicRackDesign, SelectivePlace, double> ReadAt { get; }

        private Func<DynamicDraftEditor, SelectivePlace, double> ReadDraftAt { get; }

        private Action<DynamicDraftEditor, SelectivePlace, double> PutAt { get; }

        /// <summary>A count of the structure: it is put before the measures, because it adds and takes the elements they are of.</summary>
        internal bool IsCount { get; }

        /// <summary>No field of «Lo esencial» of a Dinámico may be left empty.</summary>
        internal override bool EmptyIsAutomatic => false;

        /// <summary>The fields of the Dinámico always took «96,5», and they still do.</summary>
        internal override bool ReadsDecimalComma => true;

        internal override SelectivePlace? Place { get; }

        internal override SelectivePlaceKind? ElementKind { get; }

        /// <summary>The number of the design.</summary>
        internal double Read(DynamicRackDesign design) => ReadAt(design, Place ?? default);

        /// <summary>The number of the draft.</summary>
        internal double ReadDraft(DynamicDraftEditor draft) => ReadDraftAt(draft, Place ?? default);

        /// <summary>Puts the number in the draft, which is not recomposed.</summary>
        internal void Put(DynamicDraftEditor draft, double value) => PutAt(draft, Place ?? default, value);

        /// <summary>This row in <paramref name="place"/>, with the identity and the texts of that element.</summary>
        internal DynamicLinkedProperty In(SelectivePlace place)
            => new DynamicLinkedProperty(place.Of(PropertyId), VariableType, Domain, ElementKind, IsCount, ReadAt, ReadDraftAt, PutAt, TextAt(place), place);
    }

    /// <summary>
    /// The catalogue of the linkable properties of a Dinámico (I-74 Lote 15, ADR-0064 §1): «Lo esencial», its eleven fields. A field of an
    /// element has one link for each element (<see cref="SelectivePlace"/>, ADR-0056), and the field of the page governs all of them.
    /// </summary>
    public static class DynamicLinkedProperties
    {
        public static readonly PropertyId PalletDepth = PropertyId.Parse("dynamic.palletDepth");
        public static readonly PropertyId PostPeralte = PropertyId.Parse("dynamic.postPeralte");
        public static readonly PropertyId Fronts = PropertyId.Parse("dynamic.fronts");
        public static readonly PropertyId Lanes = PropertyId.Parse("dynamic.front.lanes");
        public static readonly PropertyId Levels = PropertyId.Parse("dynamic.front.levels");
        public static readonly PropertyId PalletsDeep = PropertyId.Parse("dynamic.front.palletsDeep");
        public static readonly PropertyId FirstLevel = PropertyId.Parse("dynamic.front.firstLevel");
        public static readonly PropertyId PalletFront = PropertyId.Parse("dynamic.cell.palletFront");
        public static readonly PropertyId PalletHeight = PropertyId.Parse("dynamic.cell.palletHeight");
        public static readonly PropertyId PalletWeight = PropertyId.Parse("dynamic.cell.palletWeight");
        public static readonly PropertyId Clear = PropertyId.Parse("dynamic.cell.clear");

        /// <summary>The start of every identity of this catalogue.</summary>
        internal const string Prefix = "dynamic.";

        // After every row of the Selectivo in a list that has both.
        private const int FirstOrder = 1000;

        private static readonly IReadOnlyList<DynamicLinkedProperty> Rows = new[]
        {
            OfRack(Fronts, VariableType.Number, LinkedPropertyDomain.WholeAtLeast1, true,
                design => design.Fronts.Count, draft => draft.Matrix.Count, (draft, value) => draft.PutFrontCount(Count(value)),
                "Frentes", "número de frentes", false, 0),
            OfFront(Lanes, VariableType.Number, LinkedPropertyDomain.WholeAtLeast1, true,
                (front, design) => front.PalletCount, front => front.PalletCount, (draft, at, value) => draft.Matrix.Fronts[at.A].PalletCount = Count(value),
                "Carriles por frente", "número de carriles", false, 1),
            OfFront(Levels, VariableType.Number, LinkedPropertyDomain.WholeAtLeast1, true,
                (front, design) => front.LoadLevels ?? design.LoadLevels, front => front.LoadLevels, (draft, at, value) => draft.PutLevels(at.A, Count(value)),
                "Niveles", "número de niveles", false, 2),
            OfFront(PalletsDeep, VariableType.Number, LinkedPropertyDomain.WholeAtLeast2, true,
                (front, design) => front.PalletsDeep ?? design.PalletsDeep, front => front.PalletsDeep,
                (draft, at, value) => draft.Matrix.Fronts[at.A].PalletsDeep = Count(value),
                "Posiciones de fondo", "número de posiciones de fondo", false, 3),
            OfRack(PalletDepth, VariableType.Length, LinkedPropertyDomain.Positive, false,
                design => design.Pallet?.Depth ?? 0.0, draft => draft.PalletDepth, (draft, value) => draft.PalletDepth = value,
                "Profundidad de tarima", "profundidad de tarima", true, 4),
            OfCell(PalletFront, VariableType.Length, LinkedPropertyDomain.Positive,
                (level, design) => level.PalletFront ?? design.Pallet?.Front, cell => cell.PalletFront, (cell, value) => cell.PalletFront = value,
                "Ancho de tarima", "ancho de tarima", 5),
            OfCell(PalletHeight, VariableType.Length, LinkedPropertyDomain.Positive,
                (level, design) => level.PalletHeight ?? design.Pallet?.Height, cell => cell.PalletHeight, (cell, value) => cell.PalletHeight = value,
                "Alto de tarima", "alto de tarima", 6),
            OfCell(PalletWeight, VariableType.Number, LinkedPropertyDomain.Weight,
                (level, design) => level.PalletWeight ?? design.Pallet?.Weight, cell => cell.PalletWeight, (cell, value) => cell.PalletWeight = value,
                "Peso de tarima", "peso de tarima", 7),
            OfCell(Clear, VariableType.Length, LinkedPropertyDomain.NonNegative,
                (level, design) => level.ClearHeight ?? DynamicRackDefaults.DefaultClearHeight, cell => cell.ClearHeight, (cell, value) => cell.ClearHeight = value,
                "Claro libre", "claro libre", 8),
            OfFront(FirstLevel, VariableType.Length, LinkedPropertyDomain.NonNegative, false,
                (front, design) => front.FirstLevelHeight ?? design.FirstLevelHeight, front => front.FirstLevelHeight,
                (draft, at, value) => draft.Matrix.Fronts[at.A].FirstLevelHeight = value,
                "Inicio del 1er larguero", "inicio del 1er larguero", false, 9),
            OfRack(PostPeralte, VariableType.Length, LinkedPropertyDomain.Positive, false,
                design => design.PostPeralte, draft => draft.PostPeralte, (draft, value) => draft.PostPeralte = value,
                "Peralte del poste", "peralte del poste", false, 10),
        };

        private static readonly IReadOnlyDictionary<PropertyId, DynamicLinkedProperty> ById = Rows.ToDictionary(row => row.PropertyId);

        /// <summary>The fields of the catalogue, in the order of the page; the one of an element with no place.</summary>
        public static IReadOnlyList<PropertyId> All { get; } = Rows.Select(row => row.PropertyId).ToList().AsReadOnly();

        /// <summary>The rows, in the order of the page.</summary>
        internal static IReadOnlyList<DynamicLinkedProperty> Catalogue => Rows;

        /// <summary>The row of a property with no place.</summary>
        internal static bool TryGetRow(PropertyId property, out DynamicLinkedProperty row)
        {
            row = null;
            return !property.IsEmpty && ById.TryGetValue(property, out row);
        }

        /// <summary>
        /// The row of <paramref name="property"/> in its place: the field of an element needs its place, and the one of the rack has none. Only
        /// the canonical form is known (<see cref="SelectivePlace.TryRead"/>).
        /// </summary>
        internal static bool TryGet(PropertyId property, out DynamicLinkedProperty row)
        {
            row = null;
            if (property.IsEmpty || !ById.TryGetValue(SelectivePlace.BaseOf(property), out var measure)) return false;
            if (measure.ElementKind is not { } kind)
            {
                if (!measure.PropertyId.Equals(property)) return false;
                row = measure;
                return true;
            }

            if (!SelectivePlace.TryRead(property, kind, out var place)) return false;
            row = measure.In(place);
            return true;
        }

        /// <summary>True when the design has the element of <paramref name="row"/>: always for a field of the rack.</summary>
        internal static bool Exists(DynamicRackDesign design, DynamicLinkedProperty row)
            => row.Place is not { } place
               || (place.A < design.Fronts.Count && design.Fronts[place.A] != null
                   && (place.Kind != SelectivePlaceKind.DynamicCell || place.B < LevelsOf(design, place.A)));

        internal static int LevelsOf(DynamicRackDesign design, int front) => design.Fronts[front].LoadLevels ?? design.LoadLevels;

        // A count is judged whole within a millionth (LinkedPropertyDomains): it is written rounded.
        private static int Count(double value) => (int)Math.Round(value);

        private static DynamicLinkedProperty Of(
            PropertyId property, VariableType type, LinkedPropertyDomain domain, SelectivePlaceKind? kind, bool isCount,
            Func<DynamicRackDesign, SelectivePlace, double> read, Func<DynamicDraftEditor, SelectivePlace, double> readDraft,
            Action<DynamicDraftEditor, SelectivePlace, double> put, string title, string noun, bool feminine, int order)
            => new DynamicLinkedProperty(property, type, domain, kind, isCount, read, readDraft, put,
                new SelectiveLinkedText(title, (feminine ? "la " : "el ") + noun, "su " + noun, (feminine ? "una " : "un ") + noun, feminine, FirstOrder + order));

        private static DynamicLinkedProperty OfRack(
            PropertyId property, VariableType type, LinkedPropertyDomain domain, bool isCount,
            Func<DynamicRackDesign, double> read, Func<DynamicDraftEditor, double> readDraft, Action<DynamicDraftEditor, double> put,
            string title, string noun, bool feminine, int order)
            => Of(property, type, domain, null, isCount, (design, at) => read(design), (draft, at) => readDraft(draft), (draft, at, value) => put(draft, value),
                title, noun, feminine, order);

        private static DynamicLinkedProperty OfFront(
            PropertyId property, VariableType type, LinkedPropertyDomain domain, bool isCount,
            Func<DynamicRackFrontDesign, DynamicRackDesign, double> read, Func<DynamicEditorFront, double> readDraft,
            Action<DynamicDraftEditor, SelectivePlace, double> put, string title, string noun, bool feminine, int order)
            => Of(property, type, domain, SelectivePlaceKind.DynamicFront, isCount,
                (design, at) => read(design.Fronts[at.A], design), (draft, at) => readDraft(draft.Matrix.Fronts[at.A]), put, title, noun, feminine, order);

        private static DynamicLinkedProperty OfCell(
            PropertyId property, VariableType type, LinkedPropertyDomain domain,
            Func<DynamicRackLevelDesign, DynamicRackDesign, double?> read, Func<DynamicEditorCell, double> readDraft, Action<DynamicEditorCell, double> put,
            string title, string noun, int order)
            => Of(property, type, domain, SelectivePlaceKind.DynamicCell, false,
                (design, at) =>
                {
                    var levels = design.Fronts[at.A].Levels;
                    return read(at.B < levels.Count && levels[at.B] != null ? levels[at.B] : new DynamicRackLevelDesign(), design) ?? 0.0;
                },
                (draft, at) => readDraft(CellOf(draft, at)), (draft, at, value) => put(CellOf(draft, at), value), title, noun, false, order);

        private static DynamicEditorCell CellOf(DynamicDraftEditor draft, SelectivePlace at)
        {
            var front = draft.Matrix.Fronts[at.A];
            front.EnsureCellCount(front.LoadLevels);
            return front.Cells[at.B];
        }
    }

    /// <summary>The rows of every system (ADR-0064 §1): what the names, the options and the domain of a property ask, whatever its rack.</summary>
    internal static class LinkedPropertyCatalogues
    {
        /// <summary>The row of a property with no place; null when no catalogue has it.</summary>
        internal static LinkedPropertyRow MeasureOf(PropertyId property)
            => SelectiveLinkedProperties.All.TryGetRow(property, out var selective) ? selective
                : DynamicLinkedProperties.TryGetRow(property, out var dynamic) ? dynamic : null;

        /// <summary>The row of a property in its place; null when no catalogue has it.</summary>
        internal static LinkedPropertyRow Find(PropertyId property)
            => SelectiveLinkedProperties.All.TryGetDescriptor(property, out var selective) ? selective
                : DynamicLinkedProperties.TryGet(property, out var dynamic) ? dynamic : null;
    }
}
