using System;
using System.Collections.Generic;
using System.Linq;
using System.Globalization;
using RackCad.Application.Catalogs;
using RackCad.Application.Systems.Dynamic;
using RackCad.Application.Systems.Shared;
using RackCad.Application.VentanaRackCad;
using RackCad.Domain.Systems.Dynamic;
using RackCad.Domain.Systems.Selective;
using RackCad.Domain.Systems.Shared;

namespace RackCad.Application.ProjectVariables
{
    /// <summary>
    /// One linkable property of a Dinámico (I-74 Lote 15, ADR-0064 §1): what every row declares and how its value is read from the design and
    /// put in the draft. Both are mechanical: they move one value. A value is put through the draft, and not in the design, because the pallet and
    /// the positions of a Dinámico rebuild its modules: <see cref="DynamicDraftEditor"/> is the one piece that knows how.
    /// </summary>
    internal sealed class DynamicLinkedProperty : DraftLinkedProperty
    {
        internal DynamicLinkedProperty(
            PropertyId propertyId, VariableType variableType, LinkedPropertyDomain domain, SelectivePlaceKind? elementKind, bool isCount,
            Func<DynamicRackDesign, SelectivePlace, double> read, Func<DynamicDraftEditor, SelectivePlace, double> readDraft,
            Action<DynamicDraftEditor, SelectivePlace, double> put, SelectiveLinkedText text, SelectivePlace? place = null,
            double? automatic = null, Func<DynamicDraftEditor, SelectivePlace, string> judge = null)
            : base(propertyId, variableType, domain, text)
        {
            Automatic = automatic;
            Judge = judge;
            ElementKind = elementKind;
            IsCount = isCount;
            ReadAt = read ?? throw new ArgumentNullException(nameof(read));
            ReadDraftAt = readDraft ?? throw new ArgumentNullException(nameof(readDraft));
            PutAt = put ?? throw new ArgumentNullException(nameof(put));
            Place = place;
        }

        /// <summary>A field of the safety (I-74 Lote 16): it lives in the selection of its family.</summary>
        internal DynamicLinkedProperty(
            PropertyId propertyId, VariableType variableType, LinkedPropertyDomain domain, SelectivePlaceKind? elementKind, SelectiveLinkedText text,
            DynamicSafetyField safety, SelectivePlace? place, double? automatic)
            : base(propertyId, variableType, domain, text)
        {
            Safety = safety ?? throw new ArgumentNullException(nameof(safety));
            ElementKind = elementKind;
            Place = place;
            Automatic = automatic;
        }

        /// <summary>Where the field of the safety lives; null for any other field.</summary>
        internal DynamicSafetyField Safety { get; }

        private Func<DynamicRackDesign, SelectivePlace, double> ReadAt { get; }

        private Func<DynamicDraftEditor, SelectivePlace, double> ReadDraftAt { get; }

        private Action<DynamicDraftEditor, SelectivePlace, double> PutAt { get; }

        private double? Automatic { get; }

        private Func<DynamicDraftEditor, SelectivePlace, string> Judge { get; }

        private bool IsCount { get; }

        // The type of cabecera brings its post, so it goes before everything (Lote 18); then the fronts, then the counts of each front that stays, and
        // then the measures of what there is.
        internal override int PutOrder => PropertyId == DynamicLinkedProperties.HeaderType ? -1 : !IsCount ? 2 : Place.HasValue ? 1 : 0;

        // 48 in from a formula in millimeters is 48.00000000000001, and the rack would not write it: it is the depth it has, or it would look changed for ever.
        internal override bool Same(double now, double value)
            => PropertyId == DynamicLinkedProperties.PalletDepth ? Math.Abs(now - value) < DynamicEditorDesignAssembler.SameDepth : base.Same(now, value);

        /// <summary>The field may be left empty, and then it is computed (I-74 Lote 16): none of «Lo esencial».</summary>
        internal override bool EmptyIsAutomatic => Automatic.HasValue;

        internal override double AutomaticValue => Automatic ?? 0.0;

        internal override SelectivePlace? Place { get; }

        internal override SelectivePlaceKind? ElementKind { get; }

        /// <summary>
        /// The number of the design. The catalog says which selection is of which family of the safety: with none, a field of the safety has no
        /// number to give.
        /// </summary>
        internal double Read(DynamicRackDesign design, RackCatalog catalog = null)
            => Safety == null ? ReadAt(design, Place ?? default) : ReadSafety(design.SafetySelections, catalog, design.Fronts.Count);

        /// <summary>The number of the draft.</summary>
        internal override double ReadDraft(LinkedDraftEditor editor)
        {
            var draft = (DynamicDraftEditor)editor;
            return Safety == null ? ReadDraftAt(draft, Place ?? default) : ReadSafety(draft.SafetySelections, draft.Catalog, draft.Matrix.Count);
        }

        private double ReadSafety(IEnumerable<SelectiveSafetySelection> safety, RackCatalog catalog, int fronts)
            => Safety.Of(safety, catalog) is { } selection ? Safety.Read(selection, Place ?? default, fronts + 1) : double.NaN;

        /// <summary>Puts the number in the draft, which is not recomposed.</summary>
        internal override void Put(LinkedDraftEditor editor, double value)
        {
            var draft = (DynamicDraftEditor)editor;
            if (Safety == null) PutAt(draft, Place ?? default, value);
            else if (Safety.Of(draft.SafetySelections, draft.Catalog) is { } selection) Safety.Put(selection, Place ?? default, draft.Matrix.Count + 1, value);
        }

        /// <summary>
        /// Why this field never takes that value («el lado general no puede ser «Automático»…»), or null: asked before it is put, because a
        /// variant of another family would take the piece out of the rack.
        /// </summary>
        internal override string Refuses(double value, RackCatalog catalog)
            => PropertyId != DynamicLinkedProperties.HeaderType ? Safety?.Refusal?.Invoke(catalog, value)
                : SelectiveChoiceOffers.Refusal(VariableType.ChoiceHeaderType, catalog, default, value) is { } refused ? refused + "." : null;

        /// <summary>
        /// Why the number this field has in the draft does not go with the rest of the rack («debe ser uno del catálogo: 3, 4 y 5 in.»), or null:
        /// what its field refuses by hand beyond its domain (I-74 Lote 16). Asked of a value written there and of every link.
        /// </summary>
        internal override string Misfit(LinkedDraftEditor draft) => Judge?.Invoke((DynamicDraftEditor)draft, Place ?? default);

        internal override bool Judges => Judge != null;

        /// <summary>This row in <paramref name="place"/>, with the identity and the texts of that element.</summary>
        internal DynamicLinkedProperty In(SelectivePlace place)
            => Safety != null
                ? new DynamicLinkedProperty(place.Of(PropertyId), VariableType, Domain, ElementKind, TextAt(place), Safety, place, Automatic)
                : new DynamicLinkedProperty(place.Of(PropertyId), VariableType, Domain, ElementKind, IsCount, ReadAt, ReadDraftAt, PutAt, TextAt(place), place, Automatic, Judge);
    }

    /// <summary>
    /// The catalogue of the linkable properties of a Dinámico (I-74, ADR-0064 §1): the eleven fields of «Lo esencial» (Lote 15) and those of
    /// the post, the annotations, the cells, the fronts, the bed, «Avanzado» and the safety (Lote 16). A field of an element has one link for each element
    /// (<see cref="SelectivePlace"/>, ADR-0056), and the field of the page governs all of them.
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

        // I-74 Lote 18: the type of every cabecera of the rack.
        public static readonly PropertyId HeaderType = PropertyId.Parse("dynamic.headerType");

        // I-74 Lote 16: the rest of the window; the ones of the safety are in DynamicSafetyProperties.
        public static readonly PropertyId Post = PropertyId.Parse("dynamic.post");
        public static readonly PropertyId ManualHeight = PropertyId.Parse("dynamic.manualHeight");
        public static readonly PropertyId SeparatorCount = PropertyId.Parse("dynamic.separatorCount");
        public static readonly PropertyId SeparatorSpacing = PropertyId.Parse("dynamic.separatorSpacing");
        public static readonly PropertyId Reinforced = PropertyId.Parse("dynamic.reinforced");
        public static readonly PropertyId Reinforcement = PropertyId.Parse("dynamic.reinforcement");
        public static readonly PropertyId TextScale = PropertyId.Parse("dynamic.textScale");
        public static readonly PropertyId NumberFronts = PropertyId.Parse("dynamic.numberFronts");
        public static readonly PropertyId NumberLevels = PropertyId.Parse("dynamic.numberLevels");
        public static readonly PropertyId DrawRackName = PropertyId.Parse("dynamic.drawRackName");
        public static readonly PropertyId Dimensions = PropertyId.Parse("dynamic.dimensions");
        public static readonly PropertyId DimensionsFrontal = PropertyId.Parse("dynamic.dimensionsFrontal");
        public static readonly PropertyId DimensionsLateral = PropertyId.Parse("dynamic.dimensionsLateral");
        public static readonly PropertyId DimensionsPlanta = PropertyId.Parse("dynamic.dimensionsPlanta");
        public static readonly PropertyId DepthStart = PropertyId.Parse("dynamic.front.depthStart");
        public static readonly PropertyId BeamLength = PropertyId.Parse("dynamic.front.beamLength");
        public static readonly PropertyId Blank = PropertyId.Parse("dynamic.front.blank");
        public static readonly PropertyId Roller = PropertyId.Parse("dynamic.front.roller");
        public static readonly PropertyId RollerPitch = PropertyId.Parse("dynamic.front.rollerPitch");
        public static readonly PropertyId Brakes = PropertyId.Parse("dynamic.front.brakes");
        public static readonly PropertyId Slope = PropertyId.Parse("dynamic.front.slope");
        public static readonly PropertyId InOutPeralte = PropertyId.Parse("dynamic.cell.inOutPeralte");
        public static readonly PropertyId IntermediatePeralte = PropertyId.Parse("dynamic.cell.intermediatePeralte");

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

            // I-74 Lote 16. The post of the cabeceras: only on a formed rack (SelectiveFormedOnlyBinding), and the one of its template when it gives one.
            OfRack(Post, VariableType.ChoicePost, LinkedPropertyDomain.Choice, false,
                design => ChoiceCodes.OfOrNull(design.HeaderPostCatalogId) ?? 0.0, draft => ChoiceCodes.OfOrNull(draft.PostCatalogId) ?? 0.0,
                (draft, value) => draft.PostCatalogId = ChoiceCodes.TextOf(value) ?? draft.PostCatalogId,
                "Poste", "poste", false, 11, judge: (draft, at) => PostMisfit(draft)),
            OfRack(ManualHeight, VariableType.Length, LinkedPropertyDomain.Positive, false,
                design => design.ManualHeaderHeightOverride ?? Empty, draft => draft.ManualHeaderHeight ?? Empty, (draft, value) => draft.ManualHeaderHeight = OrEmpty(value),
                "Altura manual de cabecera", "altura manual de cabecera", true, 12, automatic: Empty),
            OfRack(SeparatorCount, VariableType.Number, LinkedPropertyDomain.WholeAtLeast1, false,
                design => design.SeparatorCountOverride ?? Empty, draft => draft.SeparatorCountOverride ?? Empty,
                (draft, value) => draft.SeparatorCountOverride = value == Empty ? null : Count(value),
                "Cantidad de separadores", "cantidad de separadores", true, 13, automatic: Empty),
            OfRack(SeparatorSpacing, VariableType.Length, LinkedPropertyDomain.Positive, false,
                design => design.SeparatorSpacingOverride ?? Empty, draft => draft.SeparatorSpacingOverride ?? Empty, (draft, value) => draft.SeparatorSpacingOverride = OrEmpty(value),
                "Separación de separadores", "separación de separadores", true, 14, automatic: Empty),
            YesNoOfRack(Reinforced, design => design.DerivedPostReinforced, draft => draft.DerivedPostReinforced, (draft, value) => draft.DerivedPostReinforced = value,
                "Reforzar el poste derivado", "reforzar el poste derivado", 15),
            OfRack(Reinforcement, VariableType.Length, LinkedPropertyDomain.Positive, false,
                design => design.DerivedPostReinforcementHeight ?? Empty, draft => draft.DerivedPostReinforcementHeight ?? Empty,
                (draft, value) => draft.DerivedPostReinforcementHeight = OrEmpty(value),
                "Longitud del refuerzo", "longitud del refuerzo", true, 16, automatic: Empty),
            OfRack(TextScale, VariableType.Number, LinkedPropertyDomain.PositiveNumber, false,
                design => design.AnnotationScale, draft => draft.Annotations.AnnotationScale, (draft, value) => draft.Annotations.AnnotationScale = value,
                "Escala de texto", "escala de texto", true, 17),
            YesNoOfRack(NumberFronts, design => design.NumberFronts, draft => draft.Annotations.NumberFronts, (draft, value) => draft.Annotations.NumberFronts = value,
                "Numerar frentes", "numerar los frentes", 18),
            YesNoOfRack(NumberLevels, design => design.NumberLevels, draft => draft.Annotations.NumberLevels, (draft, value) => draft.Annotations.NumberLevels = value,
                "Numerar niveles", "numerar los niveles", 19),
            YesNoOfRack(DrawRackName, design => design.DrawRackName, draft => draft.Annotations.DrawRackName, (draft, value) => draft.Annotations.DrawRackName = value,
                "Colocar nombre de rack", "colocar el nombre del rack", 20),
            OfRack(Dimensions, VariableType.ChoiceDimensions, LinkedPropertyDomain.Choice, false,
                design => ChoiceCodes.Of(SelectiveChoiceOffers.DimensionsText((int)design.Dimensions)), draft => ChoiceCodes.Of(draft.Annotations.Dimensions.ToString()),
                (draft, value) => draft.Annotations.Dimensions = SelectiveChoiceOffers.DimensionsOf(ChoiceCodes.TextOf(value)) ?? draft.Annotations.Dimensions,
                "Detalle de cotas", "detalle de cotas", false, 21),
            DimensionViewOfRack(DimensionsFrontal, DimensionViewKind.Frontal, "Cotas en la frontal", "mostrar cotas en la frontal", 22),
            DimensionViewOfRack(DimensionsLateral, DimensionViewKind.Lateral, "Cotas en la lateral", "mostrar cotas en la lateral", 23),
            DimensionViewOfRack(DimensionsPlanta, DimensionViewKind.Planta, "Cotas en la planta", "mostrar cotas en la planta", 24),

            OfFront(DepthStart, VariableType.Number, LinkedPropertyDomain.WholeAtLeast1, false,
                (front, design) => front.DepthStartPosition ?? 1, front => front.DepthStartPosition,
                (draft, at, value) => draft.Matrix.Fronts[at.A].DepthStartPosition = Count(value),
                "Inicio en fondo", "inicio en fondo", false, 25),
            // A value of the whole front, kept in each of its levels (decision 3 of the Owner on the prototype): levels that differ have no number here.
            OfFront(BeamLength, VariableType.Length, LinkedPropertyDomain.Positive, false,
                (front, design) => Shared(Enumerable.Range(0, Math.Max(1, front.LoadLevels ?? design.LoadLevels))
                    .Select(level => DynamicRackLevelGeometry.ManualBeamLength(level < front.Levels.Count ? front.Levels[level] : null, front))),
                front => Shared(CellsOf(front).Select(cell => cell.BeamLengthOverride)),
                (draft, at, value) =>
                {
                    foreach (var cell in CellsOf(draft.Matrix.Fronts[at.A])) cell.BeamLengthOverride = OrEmpty(value);
                },
                "Largo manual IN/OUT", "largo manual IN/OUT", false, 26, automatic: Empty),
            Of(Blank, VariableType.Boolean, LinkedPropertyDomain.YesNo, SelectivePlaceKind.DynamicFront, false,
                (design, at) => SelectiveYesNoProperties.Of(!design.Fronts[at.A].IsActive), (draft, at) => SelectiveYesNoProperties.Of(!draft.Matrix.Fronts[at.A].IsActive),
                (draft, at, value) => draft.Matrix.Fronts[at.A].IsActive = !SelectiveYesNoProperties.Is(value), YesNoText("Frente en blanco", "dejar el frente en blanco", 27)),
            OfFront(Roller, VariableType.ChoiceRoller, LinkedPropertyDomain.Choice, false,
                (front, design) => ChoiceCodes.Of(DynamicBedRules.RollerOf(front.RollerId)), front => ChoiceCodes.Of(DynamicBedRules.RollerOf(front.RollerId)),
                (draft, at, value) => draft.Matrix.Fronts[at.A].RollerId = DynamicBedRules.OwnRoller(ChoiceCodes.TextOf(value)),
                "Rodillo", "rodillo", false, 28, judge: (draft, at) => RollerMisfit(draft, draft.Matrix.Fronts[at.A])),
            OfFront(RollerPitch, VariableType.Length, LinkedPropertyDomain.WholeInches, false,
                (front, design) => front.RollerPitch ?? Empty, front => front.RollerPitch ?? Empty,
                (draft, at, value) => draft.Matrix.Fronts[at.A].RollerPitch = value == Empty ? null : Count(value),
                "Paso de rodillos", "paso de rodillos", false, 29, automatic: Empty, judge: (draft, at) => PitchMisfit(draft, draft.Matrix.Fronts[at.A])),
            OfFront(Brakes, VariableType.Number, LinkedPropertyDomain.WholeAtLeast1, false,
                (front, design) => front.BrakeEveryRollers ?? Empty, front => front.BrakeEveryRollers ?? Empty,
                (draft, at, value) => draft.Matrix.Fronts[at.A].BrakeEveryRollers = value == Empty ? null : Count(value),
                "Rodillos por freno", "número de rodillos por freno", false, 30, automatic: Empty),
            // A bed with no slope is a bed: the empty field is another number.
            OfFront(Slope, VariableType.Number, LinkedPropertyDomain.NonNegativeNumber, false,
                (front, design) => front.SlopePerFoot ?? NoSlope, front => front.SlopePerFoot ?? NoSlope,
                (draft, at, value) => draft.Matrix.Fronts[at.A].SlopePerFoot = value == NoSlope ? null : value,
                "Pendiente de la cama", "pendiente de la cama", true, 31, automatic: NoSlope),
            OfCell(InOutPeralte, VariableType.Length, LinkedPropertyDomain.Positive,
                (level, design) => level.InOutBeamDepth ?? design.BeamDepth, cell => cell.InOutBeamDepth, (cell, value) => cell.InOutBeamDepth = value,
                "Peralte IN/OUT", "peralte IN/OUT", 32,
                judge: (draft, at) => PeralteMisfit(draft, CellOf(draft, at).InOutBeamCatalogId, DynamicRackDefaults.DefaultBeamDepth, CellOf(draft, at).InOutBeamDepth)),
            OfCell(IntermediatePeralte, VariableType.Length, LinkedPropertyDomain.Positive,
                (level, design) => level.IntermediateBeamDepth, cell => cell.IntermediateBeamDepth, (cell, value) => cell.IntermediateBeamDepth = value,
                "Peralte intermedio", "peralte intermedio", 33,
                judge: (draft, at) => PeralteMisfit(draft, CellOf(draft, at).IntermediateBeamCatalogId, DynamicRackDefaults.DefaultIntermediateBeamDepth, CellOf(draft, at).IntermediateBeamDepth)),
            // I-74 Lote 18: with another type the rack takes the post of a new one of that type; the template, when there is one, gives its own.
            OfRack(HeaderType, VariableType.ChoiceHeaderType, LinkedPropertyDomain.Choice, false,
                design => HeaderTypes.Of(design.HeaderConstruction), draft => HeaderTypes.Of(draft.HeaderConstruction), (draft, value) => draft.PutHeaderType(value),
                "Tipo de cabecera", "tipo de cabecera", false, 34, judge: (draft, at) => HeaderTypes.Misfit(draft.CabeceraTemplate, draft.HeaderConstruction)),
        }.Concat(DynamicSafetyProperties.Rows(FirstOrder + 35)).ToList();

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

        /// <summary>
        /// True when the design has the element of <paramref name="row"/>: always for a field of the rack, but one of a family of the safety
        /// needs its piece, which only the catalog tells (with none, it is not judged).
        /// </summary>
        internal static bool Exists(DynamicRackDesign design, DynamicLinkedProperty row, RackCatalog catalog = null)
            => HasPlace(row.Place, design.Fronts.Count, front => design.Fronts[front] == null ? 0 : LevelsOf(design, front))
               && (row.Safety == null || catalog == null || row.Safety.Of(design.SafetySelections, catalog) != null);

        /// <summary>
        /// Whether a rack of those fronts has that place. The levels of a post are the ones of its highest front, also when that front is in
        /// blank: its cells are kept, and so are their links.
        /// </summary>
        internal static bool HasPlace(SelectivePlace? place, int fronts, Func<int, int> levelsOf)
        {
            if (place is not { } at) return true;
            int Levels(int front) => front >= 0 && front < fronts ? levelsOf(front) : 0;
            return at.Kind switch
            {
                SelectivePlaceKind.Post => at.A <= fronts,
                SelectivePlaceKind.PostLevel => at.A <= fronts && at.B < Math.Max(Levels(at.A - 1), Levels(at.A)),
                SelectivePlaceKind.DynamicCell => at.B < Levels(at.A),
                _ => at.A < fronts,
            };
        }

        /// <summary>Why the design has not that element: «el rack no tiene F3», «el rack no tiene botas».</summary>
        internal static string MissingText(DynamicRackDesign design, DynamicLinkedProperty row)
            => row.Safety == null || !Exists(design, row) ? row.Place.Value.Missing : row.Safety.Missing;

        internal static int LevelsOf(DynamicRackDesign design, int front) => design.Fronts[front].LoadLevels ?? design.LoadLevels;

        // A count is judged whole within a millionth (LinkedPropertyDomains): it is written rounded.
        private static int Count(double value) => (int)Math.Round(value);

        // ------------------------------------------------------------------ the optional fields (I-74 Lote 16)

        /// <summary>The number of the empty field of an optional measure: no measure of them can be 0.</summary>
        private const double Empty = 0.0;

        /// <summary>The one of the slope, where 0 is a bed with no slope.</summary>
        private const double NoSlope = -1.0;

        private static double? OrEmpty(double value) => value == Empty ? null : value;

        // The number the levels of a front share; none (NaN) when they differ.
        private static double Shared(IEnumerable<double?> values)
        {
            var distinct = values.Select(value => value ?? Empty).Distinct().ToList();
            return distinct.Count == 1 ? distinct[0] : double.NaN;
        }

        // ------------------------------------------------------------------ what the rest of the rack asks of a value (I-74 Lote 16)

        private static string PostMisfit(DynamicDraftEditor draft)
        {
            if (SelectiveChoiceOffers.Refusal(VariableType.ChoicePost, draft.Catalog, draft.HeaderConstruction, ChoiceCodes.OfOrNull(draft.PostCatalogId)) is { } refused)
                return refused + ".";
            var template = draft.CabeceraTemplate;
            return RackCabeceraTemplateChoice.GivesPost(template) && !ChoiceCodes.Same(RackCabeceraTemplateChoice.PostOf(template, null), draft.PostCatalogId)
                ? "lo da la plantilla de cabecera «" + template.Name + "». Desvincula el poste, o elige «Calculadas» en «Plantilla de cabecera»."
                : null;
        }

        private static string RollerMisfit(DynamicDraftEditor draft, DynamicEditorFront front)
        {
            if (SelectiveChoiceOffers.Refusal(VariableType.ChoiceRoller, draft.Catalog, draft.HeaderConstruction, ChoiceCodes.Of(DynamicBedRules.RollerOf(front.RollerId))) is { } refused)
                return refused + ".";
            var minimum = DynamicBedRules.MinimumPitch(front.RollerId, draft.Catalog);
            return front.RollerPitch < minimum
                ? "su paso de rodillos (" + Number(front.RollerPitch.Value) + " in) es menor que el mínimo de ese rodillo (" + Number(minimum) + " in): cambia antes el paso."
                : null;
        }

        private static string PitchMisfit(DynamicDraftEditor draft, DynamicEditorFront front)
        {
            var minimum = DynamicBedRules.MinimumPitch(front.RollerId, draft.Catalog);
            return front.RollerPitch < minimum ? "no puede ser menor que su rodillo: mínimo " + Number(minimum) + " in." : null;
        }

        private static string PeralteMisfit(DynamicDraftEditor draft, string beam, double fallback, double peralte)
        {
            var allowed = DynamicRackLevelGeometry.AllowedPeraltes(draft.Catalog, beam);
            if (allowed.Count == 0) allowed = new[] { fallback };
            return allowed.Any(value => Math.Abs(value - peralte) < 1e-6) ? null : "debe ser uno del catálogo: " + string.Join(", ", allowed.Select(Number)) + " in.";
        }

        private static string Number(double value) => value.ToString("0.###", CultureInfo.InvariantCulture);

        private static DynamicLinkedProperty Of(
            PropertyId property, VariableType type, LinkedPropertyDomain domain, SelectivePlaceKind? kind, bool isCount,
            Func<DynamicRackDesign, SelectivePlace, double> read, Func<DynamicDraftEditor, SelectivePlace, double> readDraft,
            Action<DynamicDraftEditor, SelectivePlace, double> put, SelectiveLinkedText text, double? automatic = null,
            Func<DynamicDraftEditor, SelectivePlace, string> judge = null)
            => new DynamicLinkedProperty(property, type, domain, kind, isCount, read, readDraft, put, text, null, automatic, judge);

        private static SelectiveLinkedText Text(string title, string noun, bool feminine, int order)
            => new SelectiveLinkedText(title, (feminine ? "la " : "el ") + noun, "su " + noun, (feminine ? "una " : "un ") + noun, feminine, FirstOrder + order);

        // A yes/no is named by its words, as in the Selectivo.
        private static SelectiveLinkedText YesNoText(string title, string action, int order)
            => new SelectiveLinkedText(title, "«" + title + "»", "su «" + action + "»", "«" + title + "»", false, FirstOrder + order);

        private static DynamicLinkedProperty YesNoOfRack(
            PropertyId property, Func<DynamicRackDesign, bool> read, Func<DynamicDraftEditor, bool> readDraft, Action<DynamicDraftEditor, bool> put,
            string title, string action, int order)
            => Of(property, VariableType.Boolean, LinkedPropertyDomain.YesNo, null, false, (design, at) => SelectiveYesNoProperties.Of(read(design)),
                (draft, at) => SelectiveYesNoProperties.Of(readDraft(draft)), (draft, at, value) => put(draft, SelectiveYesNoProperties.Is(value)), YesNoText(title, action, order));

        // Each box of «Mostrar cotas en» puts only the mark of its view (ADR-0062 §6).
        private static DynamicLinkedProperty DimensionViewOfRack(PropertyId property, DimensionViewKind kind, string title, string action, int order)
            => YesNoOfRack(property, design => DimensionViewPolicy.Shows(design.DimensionViews, kind), draft => DimensionViewPolicy.Shows(draft.Annotations.DimensionViews, kind),
                (draft, value) => draft.Annotations.DimensionViews = DimensionViewPolicy.With(draft.Annotations.DimensionViews, kind, value), title, action, order);

        private static DynamicLinkedProperty OfRack(
            PropertyId property, VariableType type, LinkedPropertyDomain domain, bool isCount,
            Func<DynamicRackDesign, double> read, Func<DynamicDraftEditor, double> readDraft, Action<DynamicDraftEditor, double> put,
            string title, string noun, bool feminine, int order, double? automatic = null, Func<DynamicDraftEditor, SelectivePlace, string> judge = null)
            => Of(property, type, domain, null, isCount, (design, at) => read(design), (draft, at) => readDraft(draft), (draft, at, value) => put(draft, value),
                Text(title, noun, feminine, order), automatic, judge);

        private static DynamicLinkedProperty OfFront(
            PropertyId property, VariableType type, LinkedPropertyDomain domain, bool isCount,
            Func<DynamicRackFrontDesign, DynamicRackDesign, double> read, Func<DynamicEditorFront, double> readDraft,
            Action<DynamicDraftEditor, SelectivePlace, double> put, string title, string noun, bool feminine, int order,
            double? automatic = null, Func<DynamicDraftEditor, SelectivePlace, string> judge = null)
            => Of(property, type, domain, SelectivePlaceKind.DynamicFront, isCount,
                (design, at) => read(design.Fronts[at.A], design), (draft, at) => readDraft(draft.Matrix.Fronts[at.A]), put, Text(title, noun, feminine, order), automatic, judge);

        private static DynamicLinkedProperty OfCell(
            PropertyId property, VariableType type, LinkedPropertyDomain domain,
            Func<DynamicRackLevelDesign, DynamicRackDesign, double?> read, Func<DynamicEditorCell, double> readDraft, Action<DynamicEditorCell, double> put,
            string title, string noun, int order, Func<DynamicDraftEditor, SelectivePlace, string> judge = null)
            => Of(property, type, domain, SelectivePlaceKind.DynamicCell, false,
                (design, at) =>
                {
                    var levels = design.Fronts[at.A].Levels;
                    return read(at.B < levels.Count && levels[at.B] != null ? levels[at.B] : new DynamicRackLevelDesign(), design) ?? 0.0;
                },
                (draft, at) => readDraft(CellOf(draft, at)), (draft, at, value) => put(CellOf(draft, at), value), Text(title, noun, false, order), judge: judge);

        private static IEnumerable<DynamicEditorCell> CellsOf(DynamicEditorFront front)
        {
            front.EnsureCellCount(front.LoadLevels);
            return front.Cells.Take(Math.Max(1, front.LoadLevels));
        }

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
                : DraftLinkedProperties.TryGetRow(property, out var draft) ? draft : null;

        /// <summary>The row of a property in its place; null when no catalogue has it.</summary>
        internal static LinkedPropertyRow Find(PropertyId property)
            => SelectiveLinkedProperties.All.TryGetDescriptor(property, out var selective) ? selective
                : DraftLinkedProperties.TryGet(property, out var draft) ? draft : null;
    }
}
