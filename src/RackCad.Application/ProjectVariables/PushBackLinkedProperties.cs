using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using RackCad.Application.Catalogs;
using RackCad.Application.RackFrames;
using RackCad.Application.Systems.Dynamic;
using RackCad.Application.Systems.PushBack;
using RackCad.Application.Systems.Selective;
using RackCad.Application.Systems.Shared;
using RackCad.Application.VentanaRackCad;
using RackCad.Domain.RackFrames;
using RackCad.Domain.Systems.Dynamic;
using RackCad.Domain.Systems.PushBack;
using RackCad.Domain.Systems.Selective;
using RackCad.Domain.Systems.Shared;

namespace RackCad.Application.ProjectVariables
{
    /// <summary>
    /// What a linkable field of a Push Back declares (I-74 Lote 17, ADR-0064 §1): how its value is read from the draft of the rack and put there,
    /// as its field of the window does by hand. A Push Back is read through its draft also when it comes from the drawing, because only the draft
    /// tells its two sides apart (<see cref="LinkedRackDesign"/>).
    /// </summary>
    internal sealed record PushBackField(
        PropertyId Property, VariableType Type, LinkedPropertyDomain Domain, SelectivePlaceKind? Kind, SelectiveLinkedText Text,
        Func<PushBackDraftEditor, SelectivePlace, double> Read, Action<PushBackDraftEditor, SelectivePlace, double> Put)
    {
        /// <summary>What adds and takes elements goes first: see <see cref="PushBackLinkedProperties.Order"/>.</summary>
        internal int PutOrder { get; init; } = PushBackLinkedProperties.Order.Measure;

        /// <summary>The number of the empty field; null for a field that is never empty.</summary>
        internal double? Automatic { get; init; }

        /// <summary>Why the number of the draft does not go with the rest of the rack; null when it does.</summary>
        internal Func<PushBackDraftEditor, SelectivePlace, string> Misfit { get; init; }

        /// <summary>Why the field never takes that value, whatever the rack is; null when it takes it.</summary>
        internal Func<RackCatalog, double, string> Refuses { get; init; }

        /// <summary>The field is only in a rack of two ways.</summary>
        internal bool TwoWay { get; init; }

        /// <summary>Whether the rack has the piece the field is about, and why not when it has none («el rack no tiene desviadores»).</summary>
        internal Func<PushBackDraftEditor, SelectivePlace, bool> Has { get; init; }

        internal string Missing { get; init; }

        /// <summary>Two numbers the rack does not tell apart, where it writes less digits than the variable gives.</summary>
        internal Func<double, double, bool> Equal { get; init; }
    }

    /// <summary>One linkable property of a Push Back, in its place (I-74 Lote 17).</summary>
    internal sealed class PushBackLinkedProperty : DraftLinkedProperty
    {
        internal PushBackLinkedProperty(PushBackField field)
            : this(field, field.Property, field.Text, null)
        {
        }

        private PushBackLinkedProperty(PushBackField field, PropertyId property, SelectiveLinkedText text, SelectivePlace? place)
            : base(property, field.Type, field.Domain, text)
        {
            Of = field;
            Place = place;
        }

        internal PushBackField Of { get; }

        internal override int PutOrder => Of.PutOrder;

        internal override bool EmptyIsAutomatic => Of.Automatic.HasValue;

        internal override double AutomaticValue => Of.Automatic ?? 0.0;

        internal override SelectivePlace? Place { get; }

        internal override SelectivePlaceKind? ElementKind => Of.Kind;

        internal override double ReadDraft(LinkedDraftEditor draft) => Of.Read((PushBackDraftEditor)draft, Place ?? default);

        internal override void Put(LinkedDraftEditor draft, double value) => Of.Put((PushBackDraftEditor)draft, Place ?? default, value);

        internal override string Refuses(double value, RackCatalog catalog) => Of.Refuses?.Invoke(catalog, value);

        internal override string Misfit(LinkedDraftEditor draft) => Of.Misfit?.Invoke((PushBackDraftEditor)draft, Place ?? default);

        internal override bool Judges => Of.Misfit != null;

        internal override bool Same(double now, double value) => Of.Equal?.Invoke(now, value) ?? base.Same(now, value);

        /// <summary>This row in <paramref name="place"/>, with the identity and the texts of that element.</summary>
        internal PushBackLinkedProperty In(SelectivePlace place) => new PushBackLinkedProperty(Of, place.Of(Of.Property), TextAt(place), place);
    }

    /// <summary>
    /// The catalogue of the linkable properties of a Push Back (I-74 Lote 17, ADR-0064 §1): every field of its window but the type of cabecera and
    /// the unit of the weight. A field of a side, of a front, of a cell or of a post has one link for each of them, also in each side (Q-2); the
    /// ones of the safety are in <see cref="PushBackSafetyProperties"/>.
    /// </summary>
    public static class PushBackLinkedProperties
    {
        public static readonly PropertyId TwoWay = PropertyId.Parse("pushback.twoWay");
        public static readonly PropertyId Fronts = PropertyId.Parse("pushback.fronts");
        public static readonly PropertyId PalletDepth = PropertyId.Parse("pushback.palletDepth");
        public static readonly PropertyId Tolerance = PropertyId.Parse("pushback.tolerance");
        public static readonly PropertyId Gap = PropertyId.Parse("pushback.gap");
        public static readonly PropertyId CentralSeparator = PropertyId.Parse("pushback.centralSeparator");
        public static readonly PropertyId HeaderType = PropertyId.Parse("pushback.headerType"); // I-74 Lote 18
        public static readonly PropertyId Post = PropertyId.Parse("pushback.post");
        public static readonly PropertyId PostPeralte = PropertyId.Parse("pushback.postPeralte");
        public static readonly PropertyId TextScale = PropertyId.Parse("pushback.textScale");
        public static readonly PropertyId NumberFronts = PropertyId.Parse("pushback.numberFronts");
        public static readonly PropertyId NumberLevels = PropertyId.Parse("pushback.numberLevels");
        public static readonly PropertyId DrawRackName = PropertyId.Parse("pushback.drawRackName");
        public static readonly PropertyId Dimensions = PropertyId.Parse("pushback.dimensions");
        public static readonly PropertyId DimensionsFrontal = PropertyId.Parse("pushback.dimensionsFrontal");
        public static readonly PropertyId DimensionsLateral = PropertyId.Parse("pushback.dimensionsLateral");
        public static readonly PropertyId DimensionsPlanta = PropertyId.Parse("pushback.dimensionsPlanta");
        public static readonly PropertyId ManualHeight = PropertyId.Parse("pushback.manualHeight");
        public static readonly PropertyId DerivedHeight = PropertyId.Parse("pushback.derivedHeight");
        public static readonly PropertyId Reinforced = PropertyId.Parse("pushback.reinforced");
        public static readonly PropertyId Reinforcement = PropertyId.Parse("pushback.reinforcement");
        public static readonly PropertyId SeparatorCount = PropertyId.Parse("pushback.separatorCount");
        public static readonly PropertyId SeparatorSpacing = PropertyId.Parse("pushback.separatorSpacing");

        public static readonly PropertyId Structure = PropertyId.Parse("pushback.side.structure");
        public static readonly PropertyId TopeVariant = PropertyId.Parse("pushback.side.topeVariante");
        public static readonly PropertyId TopeSaque = PropertyId.Parse("pushback.side.topeSaque");

        public static readonly PropertyId Lanes = PropertyId.Parse("pushback.front.lanes");
        public static readonly PropertyId Levels = PropertyId.Parse("pushback.front.levels");
        public static readonly PropertyId PalletsDeep = PropertyId.Parse("pushback.front.palletsDeep");
        public static readonly PropertyId DepthStart = PropertyId.Parse("pushback.front.depthStart");
        public static readonly PropertyId FirstLevel = PropertyId.Parse("pushback.front.firstLevel");
        public static readonly PropertyId Blank = PropertyId.Parse("pushback.front.blank");

        public static readonly PropertyId PalletFront = PropertyId.Parse("pushback.cell.palletFront");
        public static readonly PropertyId PalletHeight = PropertyId.Parse("pushback.cell.palletHeight");
        public static readonly PropertyId PalletWeight = PropertyId.Parse("pushback.cell.palletWeight");
        public static readonly PropertyId Clear = PropertyId.Parse("pushback.cell.clear");
        public static readonly PropertyId CellFondo = PropertyId.Parse("pushback.cell.fondo");
        public static readonly PropertyId DrawPallet = PropertyId.Parse("pushback.cell.drawPallet");
        public static readonly PropertyId RearTope = PropertyId.Parse("pushback.cell.tope");
        public static readonly PropertyId InOutBeam = PropertyId.Parse("pushback.cell.inOutBeam");
        public static readonly PropertyId InOutPeralte = PropertyId.Parse("pushback.cell.inOutPeralte");
        public static readonly PropertyId IntermediateBeam = PropertyId.Parse("pushback.cell.intermediateBeam");
        public static readonly PropertyId IntermediatePeralte = PropertyId.Parse("pushback.cell.intermediatePeralte");
        public static readonly PropertyId RearPeralte = PropertyId.Parse("pushback.cell.rearPeralte");
        public static readonly PropertyId BeamLength = PropertyId.Parse("pushback.cell.beamLength");

        // Of a cell of the rack, the same one for its two sides.
        public static readonly PropertyId Beds = PropertyId.Parse("pushback.rackCell.beds");
        public static readonly PropertyId RunFondo = PropertyId.Parse("pushback.rackCell.runFondo");

        /// <summary>The start of every identity of this catalogue.</summary>
        internal const string Prefix = "pushback.";

        /// <summary>
        /// The order the values are put in: the type of cabecera, which brings its post (Lote 18); whether there is a side B, then the fronts, then what each front is made of, then the pieces, and then
        /// the measures of what there is (a peralte goes after its larguero).
        /// </summary>
        internal static class Order
        {
            internal const int HeaderType = -1;
            internal const int TwoWay = 0;
            internal const int Fronts = 1;
            internal const int Shape = 2;
            internal const int Piece = 3;
            internal const int Measure = 4;
        }

        // After every row of the Dinámico in a list that has them all.
        private const int FirstOrder = 2000;

        /// <summary>The number of the empty field of an optional measure: none of them can be 0.</summary>
        private const double Empty = 0.0;

        private static readonly IReadOnlyList<PushBackLinkedProperty> Rows = new[]
        {
            YesNoOfRack(TwoWay, draft => draft.HasSideB, (draft, value) => draft.PutTwoWay(value), "Rack de dos sentidos", "ser un rack de dos sentidos", 0)
                with { PutOrder = Order.TwoWay },
            OfRack(Fronts, VariableType.Number, LinkedPropertyDomain.WholeAtLeast1, draft => draft.SlotCount, (draft, value) => draft.PutFrontCount(Count(value)),
                "Frentes", "número de frentes", false, 1) with { PutOrder = Order.Fronts },
            OfFront(Blank, VariableType.Boolean, LinkedPropertyDomain.YesNo, front => YesNo(!front.IsActive),
                (draft, at, value) => FrontOf(draft, at).IsActive = !Is(value), Box("Frente en blanco", "dejar el frente en blanco", 2)),
            OfFront(Lanes, VariableType.Number, LinkedPropertyDomain.WholeAtLeast1, front => front.PalletCount,
                (draft, at, value) => FrontOf(draft, at).PalletCount = Count(value), Noun("Carriles por frente", "número de carriles", false, 3)),
            OfFront(Levels, VariableType.Number, LinkedPropertyDomain.WholeAtLeast1, front => front.LoadLevels,
                (draft, at, value) => draft.PutLevels(SideOf(at), at.B, Count(value)), Noun("Niveles", "número de niveles", false, 4)),
            OfFront(PalletsDeep, VariableType.Number, LinkedPropertyDomain.WholeAtLeast2, front => front.PalletsDeep,
                (draft, at, value) => FrontOf(draft, at).PalletsDeep = Count(value), Noun("Posiciones de fondo", "número de posiciones de fondo", false, 5)),
            OfRack(PalletDepth, VariableType.Length, LinkedPropertyDomain.Positive, draft => draft.State.Pallet.Depth,
                (draft, value) =>
                {
                    var pallet = draft.State.Pallet;
                    draft.State.Pallet = new PalletSpecification(pallet.Front, value, pallet.Height, pallet.Weight, pallet.WeightUnit);
                },
                "Profundidad de tarima", "profundidad de tarima", true, 6)
                // A depth the assembly does not tell from the one it has is not written, so it is not another one either (revisión independiente).
                with { Equal = (now, value) => Math.Abs(now - value) < DynamicEditorDesignAssembler.SameDepth },
            OfCell(PalletFront, LinkedPropertyDomain.Positive, cell => cell.PalletFront, (cell, value) => cell.PalletFront = value, "Ancho de tarima", "ancho de tarima", 7),
            OfCell(PalletHeight, LinkedPropertyDomain.Positive, cell => cell.PalletHeight, (cell, value) => cell.PalletHeight = value, "Alto de tarima", "alto de tarima", 8),
            // Without its unit: the weight of a Push Back is in kg or in lb, as its rack says.
            OfCell(PalletWeight, LinkedPropertyDomain.NonNegativeNumber, cell => cell.PalletWeight, (cell, value) => cell.PalletWeight = value,
                "Peso de tarima", "peso de tarima", 9, VariableType.Number),
            OfFront(FirstLevel, VariableType.Length, LinkedPropertyDomain.NonNegative, front => front.FirstLevelHeight,
                (draft, at, value) => FrontOf(draft, at).FirstLevelHeight = value, Noun("Alto del 1er nivel", "alto del 1er nivel", false, 10)) with { PutOrder = Order.Measure },
            OfCell(Clear, LinkedPropertyDomain.NonNegative, cell => cell.ClearHeight, (cell, value) => cell.ClearHeight = value,
                "Claro sobre la tarima", "claro sobre la tarima", 11),
            OfRack(Tolerance, VariableType.Length, LinkedPropertyDomain.Positive, draft => draft.State.PalletTolerance, (draft, value) => draft.State.PalletTolerance = value,
                "Tolerancia", "tolerancia", true, 12),
            OfRack(Gap, VariableType.Length, LinkedPropertyDomain.NonNegative, draft => draft.Composite.Gap, (draft, value) => draft.Composite.SetGap(value),
                "Hueco entre lados", "hueco entre lados", false, 13) with { TwoWay = true },
            YesNoOfRack(CentralSeparator, draft => draft.Composite.CentralSeparator, (draft, value) => draft.Composite.SetCentralSeparator(value),
                "Separador central", "llevar separador central", 14)
                with
                {
                    TwoWay = true,
                    Misfit = (draft, at) => draft.Composite.CentralSeparatorWithoutGap ? "necesita un hueco entre lados mayor que cero: sin él no hay dónde colocarlo." : null,
                },
            OfRack(Post, VariableType.ChoicePost, LinkedPropertyDomain.Choice, draft => CodeOf(draft.State.PostCatalogId),
                (draft, value) => draft.State.PostCatalogId = ChoiceCodes.TextOf(value) ?? draft.State.PostCatalogId, "Poste", "poste", false, 15)
                with { PutOrder = Order.Piece, Misfit = (draft, at) => PostMisfit(draft) },
            OfRack(PostPeralte, VariableType.Length, LinkedPropertyDomain.NonNegative, draft => draft.State.PostPeralte, (draft, value) => draft.State.PostPeralte = value,
                "Peralte de poste", "peralte de poste", false, 16),
            OfRack(TextScale, VariableType.Number, LinkedPropertyDomain.PositiveNumber, draft => draft.State.AnnotationScale, (draft, value) => draft.State.AnnotationScale = value,
                "Escala de texto", "escala de texto", true, 17),
            YesNoOfRack(NumberFronts, draft => draft.State.NumberFronts, (draft, value) => draft.State.NumberFronts = value, "Numerar frentes", "numerar los frentes", 18),
            YesNoOfRack(NumberLevels, draft => draft.State.NumberLevels, (draft, value) => draft.State.NumberLevels = value, "Numerar niveles", "numerar los niveles", 19),
            YesNoOfRack(DrawRackName, draft => draft.State.DrawRackName, (draft, value) => draft.State.DrawRackName = value,
                "Dibujar el nombre del rack", "dibujar el nombre del rack", 20),
            OfRack(Dimensions, VariableType.ChoiceDimensions, LinkedPropertyDomain.Choice, draft => ChoiceCodes.Of(draft.State.Dimensions.ToString()),
                (draft, value) => draft.State.Dimensions = SelectiveChoiceOffers.DimensionsOf(ChoiceCodes.TextOf(value)) ?? draft.State.Dimensions, "Cotas", "detalle de cotas", false, 21),
            DimensionView(DimensionsFrontal, state => state.DimensionsFrontal, (state, value) => state.DimensionsFrontal = value, "Cotas en la frontal", "mostrar cotas en la frontal", 22),
            DimensionView(DimensionsLateral, state => state.DimensionsLateral, (state, value) => state.DimensionsLateral = value, "Cotas en la lateral", "mostrar cotas en la lateral", 23),
            DimensionView(DimensionsPlanta, state => state.DimensionsPlanta, (state, value) => state.DimensionsPlanta = value, "Cotas en la planta", "mostrar cotas en la planta", 24),
            OfRack(ManualHeight, VariableType.Length, LinkedPropertyDomain.Positive, draft => draft.State.Advanced.ManualHeaderHeightOverride ?? Empty,
                (draft, value) => draft.State.Advanced.ManualHeaderHeightOverride = OrEmpty(value), "Altura manual de cabecera", "altura manual de cabecera", true, 25)
                with { Automatic = Empty },
            OfRack(DerivedHeight, VariableType.Length, LinkedPropertyDomain.Positive, draft => draft.State.Advanced.DerivedPostHeight ?? Empty,
                (draft, value) => draft.State.Advanced.DerivedPostHeight = OrEmpty(value), "Altura del poste derivado", "altura del poste derivado", true, 26) with { Automatic = Empty },
            YesNoOfRack(Reinforced, draft => draft.State.Advanced.DerivedPostReinforced, (draft, value) => draft.State.Advanced.DerivedPostReinforced = value,
                "Reforzar poste derivado", "reforzar el poste derivado", 27),
            OfRack(Reinforcement, VariableType.Length, LinkedPropertyDomain.Positive, draft => draft.State.Advanced.DerivedPostReinforcementHeight ?? Empty,
                (draft, value) => draft.State.Advanced.DerivedPostReinforcementHeight = OrEmpty(value), "Altura del refuerzo", "altura del refuerzo", true, 28) with { Automatic = Empty },
            OfRack(SeparatorCount, VariableType.Number, LinkedPropertyDomain.WholeAtLeast1, draft => draft.State.Advanced.SeparatorCountOverride ?? Empty,
                (draft, value) => draft.State.Advanced.SeparatorCountOverride = CountOrEmpty(value), "Cantidad de separadores", "cantidad de separadores", true, 29) with { Automatic = Empty },
            OfRack(SeparatorSpacing, VariableType.Length, LinkedPropertyDomain.Positive, draft => draft.State.Advanced.SeparatorSpacingOverride ?? Empty,
                (draft, value) => draft.State.Advanced.SeparatorSpacingOverride = OrEmpty(value), "Separación de separadores", "separación de separadores", true, 30) with { Automatic = Empty },

            OfSide(Structure, VariableType.Number, LinkedPropertyDomain.WholeAtLeast2, (draft, side) => draft.Composite.StructureOverride(side) ?? Empty,
                (draft, side, value) => draft.Composite.SetStructureOverride(side, CountOrEmpty(value)), Noun("Ajuste manual de la estructura", "ajuste manual de la estructura", false, 31))
                with { Automatic = Empty, TwoWay = true },
            // A variable changes the tope of a side and never puts one or takes it away: a side with «(ninguno)» has no variant.
            OfSide(TopeVariant, VariableType.ChoiceTopeVariant, LinkedPropertyDomain.Choice, (draft, side) => CodeOf(draft.TopePieceIdAt(side)),
                (draft, side, value) => draft.Side(side).RearTopePieceId = ChoiceCodes.TextOf(value) ?? draft.Side(side).RearTopePieceId,
                new SelectiveLinkedText("Tipo de tope", "el tipo de tope", "su tipo de tope", "un tipo de tope", false, FirstOrder + 32))
                with
                {
                    PutOrder = Order.Piece,
                    Has = (draft, at) => !PushBackDefenseSides.IsNone(draft.TopePieceIdAt(SideOf(at))),
                    Missing = "ese lado no lleva tope posterior",
                    Refuses = (catalog, value) => Sentence(SelectiveChoiceOffers.Refusal(VariableType.ChoiceTopeVariant, catalog, FrameConstruction.Formed, value)),
                    Misfit = (draft, at) => draft.TopeAvailableAt(SideOf(at)) ? null : "no va en los postes de una cabecera estructural.",
                },
            OfSide(TopeSaque, VariableType.Length, LinkedPropertyDomain.Positive, (draft, side) => draft.Side(side).RearTopeSaque,
                (draft, side, value) => draft.Side(side).RearTopeSaque = value, Noun("Saque del tope", "saque del tope", false, 33)),

            OfFront(DepthStart, VariableType.Number, LinkedPropertyDomain.WholeAtLeast1, front => front.DepthStartPosition,
                (draft, at, value) => FrontOf(draft, at).DepthStartPosition = Count(value), Noun("Empieza en la posición", "inicio en fondo", false, 34)),

            OfRackCell(Beds, VariableType.ChoiceBeds, LinkedPropertyDomain.Choice, (draft, at) => PushBackBeds.Code(draft.StoredBedsAt(at.A, at.B)),
                (draft, at, value) => draft.SetBeds(new[] { (at.A, at.B) }, PushBackBeds.Of(value) ?? draft.StoredBedsAt(at.A, at.B)),
                new SelectiveLinkedText("Camas de la celda", "las camas de la celda", "sus camas", "las camas", true, FirstOrder + 35))
                with { PutOrder = Order.Piece, Refuses = (catalog, value) => Sentence(SelectiveChoiceOffers.Refusal(VariableType.ChoiceBeds, catalog, FrameConstruction.Formed, value)) },
            OfRackCell(RunFondo, VariableType.Number, LinkedPropertyDomain.WholeAtLeast2, (draft, at) => draft.Composite.CorridaDepthAt(at.A, at.B) ?? Empty,
                (draft, at, value) => draft.Composite.SetCorridaDepth(at.A, at.B, CountOrEmpty(value)),
                Noun("Posiciones de fondo de la cama corrida", "número de posiciones de fondo de la cama corrida", false, 36)) with { Automatic = Empty },

            OfPushCell(CellFondo, VariableType.Number, LinkedPropertyDomain.WholeAtLeast2, cell => cell.PalletsDeepOverride ?? Empty,
                (cell, value) => cell.PalletsDeepOverride = CountOrEmpty(value), Noun("Posiciones de fondo de la celda", "número de posiciones de fondo de la celda", false, 37))
                with { Automatic = Empty },
            OfPushCell(DrawPallet, VariableType.Boolean, LinkedPropertyDomain.YesNo, cell => YesNo(cell.DrawPallet), (cell, value) => cell.DrawPallet = Is(value),
                Box("Dibujar tarima", "dibujar tarima", 38)),
            OfPushCell(RearTope, VariableType.Boolean, LinkedPropertyDomain.YesNo, cell => YesNo(cell.RearTopeEnabled), (cell, value) => cell.RearTopeEnabled = Is(value),
                Box("Tope posterior", "llevar tope posterior", 39)),
            Beam(InOutBeam, cell => cell.InOutBeamCatalogId, (cell, id) => cell.InOutBeamCatalogId = id, cell => cell.InOutBeamDepth, (cell, value) => cell.InOutBeamDepth = value,
                DynamicRackDefaults.DefaultBeamDepth, DynamicRackLevelGeometry.CompatibleInOutBeams, "Larguero IN/OUT", "larguero IN/OUT", 40),
            OfCell(InOutPeralte, LinkedPropertyDomain.Positive, cell => cell.InOutBeamDepth, (cell, value) => cell.InOutBeamDepth = value, "Peralte IN/OUT", "peralte IN/OUT", 41)
                with { Misfit = (draft, at) => PeralteMisfit(AllowedOf(draft, CellOf(draft, at).InOutBeamCatalogId, DynamicRackDefaults.DefaultBeamDepth), CellOf(draft, at).InOutBeamDepth) },
            Beam(IntermediateBeam, cell => cell.IntermediateBeamCatalogId, (cell, id) => cell.IntermediateBeamCatalogId = id, cell => cell.IntermediateBeamDepth,
                (cell, value) => cell.IntermediateBeamDepth = value, DynamicRackDefaults.DefaultIntermediateBeamDepth, DynamicRackLevelGeometry.CompatibleIntermediateBeams,
                "Larguero intermedio", "larguero intermedio", 42),
            OfCell(IntermediatePeralte, LinkedPropertyDomain.Positive, cell => cell.IntermediateBeamDepth, (cell, value) => cell.IntermediateBeamDepth = value,
                "Peralte intermedio", "peralte intermedio", 43)
                with
                {
                    Misfit = (draft, at) => PeralteMisfit(AllowedOf(draft, CellOf(draft, at).IntermediateBeamCatalogId, DynamicRackDefaults.DefaultIntermediateBeamDepth),
                        CellOf(draft, at).IntermediateBeamDepth),
                },
            OfPushCell(RearPeralte, VariableType.Length, LinkedPropertyDomain.Positive, cell => cell.HighEndBeamPeralte, (cell, value) => cell.HighEndBeamPeralte = value,
                Noun("Peralte posterior", "peralte posterior", false, 44))
                with { Misfit = (draft, at) => PeralteMisfit(draft.AllowedRearPeraltes(), PushCellOf(draft, at).HighEndBeamPeralte) },
            OfCell(BeamLength, LinkedPropertyDomain.Positive, cell => cell.BeamLengthOverride ?? Empty, (cell, value) => cell.BeamLengthOverride = OrEmpty(value),
                "Largo manual", "largo manual", 45) with { Automatic = Empty },
            // I-74 Lote 18: with another type the rack takes the post of a new one of that type; the template, when there is one, gives its own.
            OfRack(HeaderType, VariableType.ChoiceHeaderType, LinkedPropertyDomain.Choice, draft => HeaderTypes.Of(draft.State.HeaderConstruction),
                (draft, value) => draft.PutHeaderType(value), "Tipo de cabecera", "tipo de cabecera", false, 46)
                with
                {
                    PutOrder = Order.HeaderType,
                    Refuses = (catalog, value) => Sentence(SelectiveChoiceOffers.Refusal(VariableType.ChoiceHeaderType, catalog, FrameConstruction.Formed, value)),
                    Misfit = (draft, at) => HeaderTypes.Misfit(draft.State.CabeceraTemplate, draft.State.HeaderConstruction),
                },
        }.Concat(PushBackSafetyProperties.Fields(FirstOrder + 47)).Select(field => new PushBackLinkedProperty(field)).ToList();

        private static readonly IReadOnlyDictionary<PropertyId, PushBackLinkedProperty> ById = Rows.ToDictionary(row => row.PropertyId);

        /// <summary>The fields of the catalogue, in the order of the page; the one of an element with no place.</summary>
        public static IReadOnlyList<PropertyId> All { get; } = Rows.Select(row => row.PropertyId).ToList().AsReadOnly();

        /// <summary>The rows, in the order of the page.</summary>
        internal static IReadOnlyList<PushBackLinkedProperty> Catalogue => Rows;

        /// <summary>The row of a property with no place.</summary>
        internal static bool TryGetRow(PropertyId property, out PushBackLinkedProperty row)
        {
            row = null;
            return !property.IsEmpty && ById.TryGetValue(property, out row);
        }

        /// <summary>
        /// The row of <paramref name="property"/> in its place: the field of an element needs its place, and the one of the rack has none. Only
        /// the canonical form is known (<see cref="SelectivePlace.TryRead"/>).
        /// </summary>
        internal static bool TryGet(PropertyId property, out PushBackLinkedProperty row)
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

        // ------------------------------------------------------------------ which elements a rack has

        /// <summary>Whether the draft has the element of that row: its place, and the piece it is about.</summary>
        internal static bool Has(PushBackDraftEditor draft, PushBackLinkedProperty row)
            => (!row.Of.TwoWay || draft.IsTwoSided)
               && HasPlace(row.Place, draft.IsTwoSided, side => draft.Side(side).Structure.Count, draft.LevelsAt)
               && row.Of.Has?.Invoke(draft, row.Place ?? default) != false;

        /// <summary>Whether a design has the place of that row, read on the design alone: its pieces are not judged without the catalog.</summary>
        internal static bool HasPlace(PushBackDesign design, PushBackLinkedProperty row)
        {
            IList<DynamicRackFrontDesign> FrontsOf(PushBackSide side) => side == PushBackSide.B ? design.SideB?.Fronts : design.Structure?.Fronts;
            int LevelsOf(PushBackSide side, int front)
                => FrontsOf(side) is { } fronts && front >= 0 && front < fronts.Count
                    ? Math.Max(1, fronts[front]?.LoadLevels ?? (side == PushBackSide.B ? design.SideB.LoadLevels : design.Structure.LoadLevels)) : 0;
            return (!row.Of.TwoWay || design.IsComposite) && HasPlace(row.Place, design.IsComposite, side => FrontsOf(side)?.Count ?? 0, LevelsOf);
        }

        /// <summary>
        /// Whether a rack of those sides has that place. A front in blank keeps its levels, and so do their links: it is the same front when it
        /// comes back. A post is of the rack, and its levels are the ones of the highest front beside it, in either side.
        /// </summary>
        private static bool HasPlace(SelectivePlace? place, bool twoWay, Func<PushBackSide, int> frontsOf, Func<PushBackSide, int, int> levelsOf)
        {
            if (place is not { } at) return true;
            if (SelectivePlace.IsSided(at.Kind) && at.A > 0 && !twoWay) return false;
            var sides = twoWay ? new[] { PushBackSide.A, PushBackSide.B } : new[] { PushBackSide.A };
            int Fronts() => sides.Max(frontsOf);
            int Levels(int front) => sides.Max(side => levelsOf(side, front));
            return at.Kind switch
            {
                SelectivePlaceKind.Side => true,
                SelectivePlaceKind.SideFront => at.B < frontsOf(SideOf(at)),
                SelectivePlaceKind.SideCell => at.C < levelsOf(SideOf(at), at.B),
                SelectivePlaceKind.SidePost => at.B <= Fronts(),
                SelectivePlaceKind.Post => at.A <= Fronts(),
                SelectivePlaceKind.PostLevel => at.A <= Fronts() && at.B < Math.Max(Levels(at.A - 1), Levels(at.A)),
                _ => at.B < Levels(at.A),
            };
        }

        /// <summary>Why a rack has not that element: «el rack no tiene F3 del lado B», «el rack no es de dos sentidos», «el rack no tiene desviadores».</summary>
        internal static string MissingText(PushBackDesign design, PushBackLinkedProperty row)
            => row.Of.TwoWay && !design.IsComposite ? "el rack no es de dos sentidos"
                : HasPlace(design, row) ? row.Of.Missing ?? "el rack no tiene ese campo" : row.Place.Value.Missing;

        internal static PushBackSide SideOf(SelectivePlace at) => at.A > 0 ? PushBackSide.B : PushBackSide.A;

        // ------------------------------------------------------------------ the values

        // A count is judged whole within a millionth (LinkedPropertyDomains): it is written rounded.
        private static int Count(double value) => (int)Math.Round(value);

        private static int? CountOrEmpty(double value) => value == Empty ? null : Count(value);

        private static double? OrEmpty(double value) => value == Empty ? null : value;

        internal static double YesNo(bool value) => SelectiveYesNoProperties.Of(value);

        internal static bool Is(double value) => SelectiveYesNoProperties.Is(value);

        internal static double CodeOf(string id) => ChoiceCodes.OfOrNull(id) ?? 0.0;

        internal static string Sentence(string refusal) => refusal == null ? null : refusal.TrimEnd('.') + ".";

        // ------------------------------------------------------------------ what the rest of the rack asks of a value

        private static string PostMisfit(PushBackDraftEditor draft)
        {
            var state = draft.State;
            if (SelectiveChoiceOffers.Refusal(VariableType.ChoicePost, draft.Catalog, state.HeaderConstruction, ChoiceCodes.OfOrNull(state.PostCatalogId)) is { } refused)
                return refused + ".";
            var template = state.CabeceraTemplate;
            return RackCabeceraTemplateChoice.GivesPost(template) && !ChoiceCodes.Same(RackCabeceraTemplateChoice.PostOf(template, null), state.PostCatalogId)
                ? "lo da la plantilla de cabecera «" + template.Name + "». Desvincula el poste, o elige «Calculadas» en «Plantilla de cabecera»."
                : null;
        }

        private static IReadOnlyList<double> AllowedOf(PushBackDraftEditor draft, string beam, double fallback)
            => DynamicRackLevelGeometry.AllowedPeraltes(draft.Catalog, beam) is { Count: > 0 } allowed ? allowed : new[] { fallback };

        private static string PeralteMisfit(IReadOnlyList<double> allowed, double peralte)
            => allowed.Any(value => Math.Abs(value - peralte) < 1e-6) ? null
                : "debe ser uno del catálogo: " + string.Join(", ", allowed.Select(value => value.ToString("0.###", CultureInfo.InvariantCulture))) + " in.";

        /// <summary>The peralte a cell keeps with a new larguero: its own when the larguero admits it, else the first one it admits, as its list by hand.</summary>
        public static double KeptPeralte(RackCatalog catalog, string beam, double peralte, double fallback)
        {
            var allowed = DynamicRackLevelGeometry.AllowedPeraltes(catalog, beam) is { Count: > 0 } of ? of : new[] { fallback };
            return allowed.Any(value => Math.Abs(value - peralte) < 1e-6) ? peralte : allowed[0];
        }

        // ------------------------------------------------------------------ the rows

        internal static SelectiveLinkedText Noun(string title, string noun, bool feminine, int order)
            => new SelectiveLinkedText(title, (feminine ? "la " : "el ") + noun, "su " + noun, (feminine ? "una " : "un ") + noun, feminine, order < FirstOrder ? FirstOrder + order : order);

        // A yes/no is named by its words, as in the Selectivo.
        internal static SelectiveLinkedText Box(string title, string action, int order)
            => new SelectiveLinkedText(title, "«" + title + "»", "su «" + action + "»", "«" + title + "»", false, order < FirstOrder ? FirstOrder + order : order);

        private static PushBackField OfRack(
            PropertyId property, VariableType type, LinkedPropertyDomain domain, Func<PushBackDraftEditor, double> read, Action<PushBackDraftEditor, double> put,
            string title, string noun, bool feminine, int order)
            => new PushBackField(property, type, domain, null, Noun(title, noun, feminine, order), (draft, at) => read(draft), (draft, at, value) => put(draft, value));

        private static PushBackField YesNoOfRack(
            PropertyId property, Func<PushBackDraftEditor, bool> read, Action<PushBackDraftEditor, bool> put, string title, string action, int order)
            => new PushBackField(property, VariableType.Boolean, LinkedPropertyDomain.YesNo, null, Box(title, action, order),
                (draft, at) => YesNo(read(draft)), (draft, at, value) => put(draft, Is(value)));

        // Each box of «Mostrar cotas en» puts only its view, and says that the policy of the document was changed, as by hand.
        private static PushBackField DimensionView(
            PropertyId property, Func<PushBackEditableState, bool> read, Action<PushBackEditableState, bool> put, string title, string action, int order)
            => YesNoOfRack(property, draft => read(draft.State), (draft, value) =>
            {
                if (read(draft.State) == value) return;
                put(draft.State, value);
                draft.State.DimensionViewsTouched = true;
            }, title, action, order);

        private static PushBackField OfSide(
            PropertyId property, VariableType type, LinkedPropertyDomain domain, Func<PushBackDraftEditor, PushBackSide, double> read,
            Action<PushBackDraftEditor, PushBackSide, double> put, SelectiveLinkedText text)
            => new PushBackField(property, type, domain, SelectivePlaceKind.Side, text, (draft, at) => read(draft, SideOf(at)), (draft, at, value) => put(draft, SideOf(at), value));

        private static PushBackField OfFront(
            PropertyId property, VariableType type, LinkedPropertyDomain domain, Func<DynamicEditorFront, double> read,
            Action<PushBackDraftEditor, SelectivePlace, double> put, SelectiveLinkedText text)
            => new PushBackField(property, type, domain, SelectivePlaceKind.SideFront, text, (draft, at) => read(FrontOf(draft, at)), put) { PutOrder = Order.Shape };

        private static PushBackField OfRackCell(
            PropertyId property, VariableType type, LinkedPropertyDomain domain, Func<PushBackDraftEditor, SelectivePlace, double> read,
            Action<PushBackDraftEditor, SelectivePlace, double> put, SelectiveLinkedText text)
            => new PushBackField(property, type, domain, SelectivePlaceKind.DynamicCell, text, read, put) { TwoWay = true };

        private static PushBackField OfCell(
            PropertyId property, LinkedPropertyDomain domain, Func<DynamicEditorCell, double> read, Action<DynamicEditorCell, double> put,
            string title, string noun, int order, VariableType type = VariableType.Length)
            => new PushBackField(property, type, domain, SelectivePlaceKind.SideCell, Noun(title, noun, false, order),
                (draft, at) => read(CellOf(draft, at)), (draft, at, value) => put(CellOf(draft, at), value));

        private static PushBackField OfPushCell(
            PropertyId property, VariableType type, LinkedPropertyDomain domain, Func<PushBackEditorCell, double> read, Action<PushBackEditorCell, double> put, SelectiveLinkedText text)
            => new PushBackField(property, type, domain, SelectivePlaceKind.SideCell, text,
                (draft, at) => read(PushCellOf(draft, at)), (draft, at, value) => put(PushCellOf(draft, at), value));

        // A larguero of the cell, of the ones that go there. Its peralte follows it as by hand, unless it is governed too: then it is put after.
        private static PushBackField Beam(
            PropertyId property, Func<DynamicEditorCell, string> read, Action<DynamicEditorCell, string> put, Func<DynamicEditorCell, double> peralte,
            Action<DynamicEditorCell, double> putPeralte, double fallback, Func<RackCatalog, IReadOnlyList<BeamProfileCatalogEntry>> compatible, string title, string noun, int order)
            => new PushBackField(property, VariableType.ChoiceBeam, LinkedPropertyDomain.Choice, SelectivePlaceKind.SideCell, Noun(title, noun, false, order),
                (draft, at) => CodeOf(read(CellOf(draft, at))),
                (draft, at, value) =>
                {
                    var cell = CellOf(draft, at);
                    if (ChoiceCodes.TextOf(value) is not { } beam || ChoiceCodes.Same(beam, read(cell))) return;
                    put(cell, beam);
                    putPeralte(cell, KeptPeralte(draft.Catalog, beam, peralte(cell), fallback));
                })
            {
                PutOrder = Order.Piece,
                Refuses = (catalog, value) =>
                    Sentence(SelectiveChoiceOffers.Refusal(VariableType.ChoiceBeam, catalog, FrameConstruction.Formed, value))
                    ?? (compatible(catalog).Any(beam => ChoiceCodes.Same(beam?.Id, ChoiceCodes.TextOf(value))) ? null
                        : "«" + ChoiceCodes.TextOf(value) + "» no va ahí. Van: " + string.Join(", ", compatible(catalog).Select(beam => "«" + beam.Label + "»")) + "."),
            };

        private static DynamicEditorFront FrontOf(PushBackDraftEditor draft, SelectivePlace at) => draft.Side(SideOf(at)).Structure.Fronts[at.B];

        private static DynamicEditorCell CellOf(PushBackDraftEditor draft, SelectivePlace at)
        {
            var front = FrontOf(draft, at);
            front.EnsureCellCount(front.LoadLevels);
            return front.Cells[at.C];
        }

        private static PushBackEditorCell PushCellOf(PushBackDraftEditor draft, SelectivePlace at) => draft.Side(SideOf(at)).Cell(at.B, at.C);
    }

    /// <summary>
    /// The options of the list «Camas de la celda» (I-74 Lote 17), with the names the window already gives them: the topology of a cell of a rack
    /// of two ways and the direction of its run, in one choice.
    /// </summary>
    public static class PushBackBeds
    {
        private static readonly (PushBackCellBeds Beds, string Label)[] All =
        {
            (PushBackCellBeds.Encontradas, "Encontradas (dos camas)"),
            (PushBackCellBeds.SoloA, "Solo A"),
            (PushBackCellBeds.SoloB, "Solo B"),
            (PushBackCellBeds.CorridaAToB, "Corrida A → B"),
            (PushBackCellBeds.CorridaBToA, "Corrida B → A"),
        };

        public static IReadOnlyList<ChoiceOption> Options { get; } = All.Select(beds => new ChoiceOption(beds.Beds.ToString(), beds.Label)).ToList();

        internal static double Code(PushBackCellBeds beds) => ChoiceCodes.Of(beds.ToString());

        /// <summary>The beds of an option; null for a text that is not one.</summary>
        internal static PushBackCellBeds? Of(double value)
        {
            var text = ChoiceCodes.TextOf(value);
            foreach (var (beds, _) in All) if (ChoiceCodes.Same(beds.ToString(), text)) return beds;
            return null;
        }
    }
}
