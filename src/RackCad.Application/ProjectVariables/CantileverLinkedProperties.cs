using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using RackCad.Application.Catalogs;
using RackCad.Application.StructuralSections;
using RackCad.Application.Systems.Cantilever;
using RackCad.Application.VentanaRackCad;
using RackCad.Domain.Systems.Cantilever;

namespace RackCad.Application.ProjectVariables
{
    /// <summary>
    /// What a linkable field of a Cantilever declares (I-74 Lote 20, ADR-0064 §1): how its value is read from the design of the line and put in
    /// the draft of its editor, as its field of the window does by hand.
    /// </summary>
    internal sealed record CantileverField(
        PropertyId Property, VariableType Type, LinkedPropertyDomain Domain, SelectivePlaceKind? Kind, SelectiveLinkedText Text,
        Func<CantileverLineDesign, SelectivePlace, double> Read, Action<CantileverDraftEditor, SelectivePlace, double> Put)
    {
        /// <summary>What adds and takes elements goes first: see <see cref="CantileverLinkedProperties.Order"/>.</summary>
        internal int PutOrder { get; init; } = CantileverLinkedProperties.Order.Measure;

        /// <summary>The number of the empty field; null for a field that is never empty.</summary>
        internal double? Automatic { get; init; }

        /// <summary>Why the value of the draft does not go with the rest of the line; null when it does.</summary>
        internal Func<CantileverDraftEditor, SelectivePlace, string> Misfit { get; init; }

        /// <summary>Why the field never takes that value, whatever the line is; null when it takes it.</summary>
        internal Func<double, string> Refuses { get; init; }

        /// <summary>Whether the line has the piece the field is about, knowing which fields a variable gives, and why not when it has none.</summary>
        internal Func<CantileverLineDesign, SelectivePlace, Func<PropertyId, bool>, bool> Has { get; init; }

        internal string Missing { get; init; }

        /// <summary>The field of an arm it is, of the default arm or of the arm of a cell; null for a field of the line.</summary>
        internal CantileverArmField? Arm { get; init; }
    }

    /// <summary>One linkable property of a Cantilever, in its place (I-74 Lote 20).</summary>
    internal sealed class CantileverLinkedProperty : DraftLinkedProperty
    {
        internal CantileverLinkedProperty(CantileverField field)
            : this(field, field.Property, field.Text, null)
        {
        }

        private CantileverLinkedProperty(CantileverField field, PropertyId property, SelectiveLinkedText text, SelectivePlace? place)
            : base(property, field.Type, field.Domain, text)
        {
            Of = field;
            Place = place;
        }

        internal CantileverField Of { get; }

        internal override int PutOrder => Of.PutOrder;

        internal override bool EmptyIsAutomatic => Of.Automatic.HasValue;

        internal override double AutomaticValue => Of.Automatic ?? 0.0;

        /// <summary>The plates of a Cantilever go to the sixteenth: its editor writes four decimals.</summary>
        internal override string NumberFormat => "0.####";

        internal override SelectivePlace? Place { get; }

        internal override SelectivePlaceKind? ElementKind => Of.Kind;

        internal double Read(CantileverLineDesign design) => Of.Read(design, Place ?? default);

        internal override double ReadDraft(LinkedDraftEditor draft) => Read(((CantileverDraftEditor)draft).Design);

        internal override void Put(LinkedDraftEditor draft, double value) => Of.Put((CantileverDraftEditor)draft, Place ?? default, value);

        internal override string Refuses(double value, RackCatalog catalog) => Of.Refuses?.Invoke(value);

        internal override string Misfit(LinkedDraftEditor draft) => Of.Misfit?.Invoke((CantileverDraftEditor)draft, Place ?? default);

        internal override bool Judges => Of.Misfit != null;

        internal override bool Same(double now, double value)
            => base.Same(now, value) || (Of.Property.Equals(CantileverLinkedProperties.TopClearFactor) && now == CantileverLinkedProperties.FactorOf(value));

        /// <summary>This row in <paramref name="place"/>, with the identity and the texts of that element.</summary>
        internal CantileverLinkedProperty In(SelectivePlace place) => new CantileverLinkedProperty(Of, place.Of(Of.Property), TextAt(place), place);
    }

    /// <summary>
    /// The catalogue of the linkable properties of a Cantilever (I-74 Lote 20, ADR-0064 §1): every field of its window but the tramos of the
    /// advanced sequence, which are divided and joined in the middle, so their position is not an identity (ADR-0056). The arm has its fields twice:
    /// the ones of the default arm, of the whole line, and the ones of the arm of each cell of the matrix, each with its own link.
    /// </summary>
    public static class CantileverLinkedProperties
    {
        public static readonly PropertyId Stations = PropertyId.Parse("cantilever.stations");
        public static readonly PropertyId Spacing = PropertyId.Parse("cantilever.spacing");
        public static readonly PropertyId Levels = PropertyId.Parse("cantilever.levels");
        public static readonly PropertyId DoubleFace = PropertyId.Parse("cantilever.doubleFace");
        public static readonly PropertyId Side = PropertyId.Parse("cantilever.side");
        public static readonly PropertyId ManualHeight = PropertyId.Parse("cantilever.manualHeight");
        public static readonly PropertyId FirstPunch = PropertyId.Parse("cantilever.firstPunch");
        public static readonly PropertyId Clear = PropertyId.Parse("cantilever.clear");
        public static readonly PropertyId TopClearFactor = PropertyId.Parse("cantilever.topClearFactor");
        public static readonly PropertyId PlantaArms = PropertyId.Parse("cantilever.plantaArms");
        public static readonly PropertyId PlantaBraces = PropertyId.Parse("cantilever.plantaBraces");

        public static readonly PropertyId ColumnSection = PropertyId.Parse("cantilever.columnSection");
        public static readonly PropertyId ColumnBottomPlate = PropertyId.Parse("cantilever.columnBottomPlate");
        public static readonly PropertyId BaseFollows = PropertyId.Parse("cantilever.baseFollows");
        public static readonly PropertyId BaseSection = PropertyId.Parse("cantilever.baseSection");
        public static readonly PropertyId BaseLength = PropertyId.Parse("cantilever.baseLength");
        public static readonly PropertyId BaseFrontPlate = PropertyId.Parse("cantilever.baseFrontPlate");
        public static readonly PropertyId BaseRearPlate = PropertyId.Parse("cantilever.baseRearPlate");
        public static readonly PropertyId BaseGusset = PropertyId.Parse("cantilever.baseGusset");
        public static readonly PropertyId PunchDiameter = PropertyId.Parse("cantilever.punchDiameter");
        public static readonly PropertyId PunchEndOffset = PropertyId.Parse("cantilever.punchEndOffset");
        public static readonly PropertyId ConnectionPitch = PropertyId.Parse("cantilever.connectionPitch");
        public static readonly PropertyId ConnectionAboveBase = PropertyId.Parse("cantilever.connectionAboveBase");
        public static readonly PropertyId RearPlateEndOffset = PropertyId.Parse("cantilever.rearPlateEndOffset");
        public static readonly PropertyId ColumnPitch = PropertyId.Parse("cantilever.columnPitch");
        public static readonly PropertyId BottomPlatePitch = PropertyId.Parse("cantilever.bottomPlatePitch");

        public static readonly PropertyId SeparatorSection = PropertyId.Parse("cantilever.separatorSection");
        public static readonly PropertyId BraceKind = PropertyId.Parse("cantilever.braceKind");
        public static readonly PropertyId BraceDiameter = PropertyId.Parse("cantilever.braceDiameter");
        public static readonly PropertyId BraceSection = PropertyId.Parse("cantilever.braceSection");
        public static readonly PropertyId PanelCount = PropertyId.Parse("cantilever.panelCount");
        public static readonly PropertyId PanelHeight = PropertyId.Parse("cantilever.panelHeight");
        public static readonly PropertyId CentralGap = PropertyId.Parse("cantilever.centralGap");

        /// <summary>The order in which the values are put, by what each one rebuilds.</summary>
        internal static class Order
        {
            /// <summary>The stations, the levels and the faces: they add and take the arms of the rest.</summary>
            internal const int Shape = 0;

            /// <summary>The pieces: a profile proposes the punches of its arm, and the column takes the base with it.</summary>
            internal const int Piece = 1;

            /// <summary>What goes over what a piece proposed.</summary>
            internal const int Measure = 2;

            /// <summary>The arms of the cells go after the default one, which they follow.</summary>
            internal const int OfCell = 3;
        }

        /// <summary>The number of an empty field: the line computes it.</summary>
        internal const double Empty = 0.0;

        private const int FirstOrder = 3000;

        private static readonly IReadOnlyList<CantileverLinkedProperty> Rows = LineRows()
            .Concat(ArmRows(null, FirstOrder + 50))
            .Concat(ArmRows(SelectivePlaceKind.ArmCell, FirstOrder + 70))
            .Select(field => new CantileverLinkedProperty(field)).ToList();

        private static readonly IReadOnlyDictionary<PropertyId, CantileverLinkedProperty> ById = Rows.ToDictionary(row => row.PropertyId);

        /// <summary>The fields of the catalogue, in the order of the page; the one of an element with no place.</summary>
        public static IReadOnlyList<PropertyId> All { get; } = Rows.Select(row => row.PropertyId).ToList().AsReadOnly();

        /// <summary>The rows, in the order of the page.</summary>
        internal static IReadOnlyList<CantileverLinkedProperty> Catalogue => Rows;

        /// <summary>The measure of a field of the arm: of the default one, or of the arm of a cell, which needs its place.</summary>
        public static PropertyId ArmOf(CantileverArmField field, bool ofCell)
            => PropertyId.Parse((ofCell ? "cantilever.arm." : "cantilever.defaultArm.") + (field switch
            {
                CantileverArmField.Section => "section",
                CantileverArmField.Arrangement => "body",
                CantileverArmField.CutLength => "cutLength",
                CantileverArmField.Slope => "slope",
                CantileverArmField.PlateThickness => "plateThickness",
                CantileverArmField.VerticalPunches => "punches",
                CantileverArmField.VerticalMargin => "punchMargin",
                CantileverArmField.EndPlate => "end",
                CantileverArmField.EndPlateThickness => "endThickness",
                CantileverArmField.ExtraStopHeight => "stopHeight",
                _ => throw new ArgumentOutOfRangeException(nameof(field), field, "El campo no tiene regla."),
            }));

        /// <summary>The row of a property with no place.</summary>
        internal static bool TryGetRow(PropertyId property, out CantileverLinkedProperty row)
        {
            row = null;
            return !property.IsEmpty && ById.TryGetValue(property, out row);
        }

        /// <summary>
        /// The row of <paramref name="property"/> in its place: the field of the arm of a cell needs its place, and the one of the line has none.
        /// Only the canonical form is known (<see cref="SelectivePlace.TryRead"/>).
        /// </summary>
        internal static bool TryGet(PropertyId property, out CantileverLinkedProperty row)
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

        /// <summary>True when the line has the element of that row now: the arm of the cell, and the piece its field is about.</summary>
        internal static bool Exists(CantileverLineDesign design, CantileverLinkedProperty row, Func<PropertyId, bool> linked = null)
            => HasPlace(design, row) && (row.Of.Has?.Invoke(design, row.Place ?? default, linked ?? (element => design.ValueLinks.ContainsKey(element.Value))) ?? true);

        /// <summary>The end plate of the default arm, or of the arm of that cell.</summary>
        internal static PropertyId EndPlateOf(CantileverLineCell? cell)
            => cell is { } at ? PlaceOf(at).Of(ArmOf(CantileverArmField.EndPlate, ofCell: true)) : ArmOf(CantileverArmField.EndPlate, ofCell: false);

        private static PropertyId StopHeightOf(CantileverLineCell? cell)
            => cell is { } at ? PlaceOf(at).Of(ArmOf(CantileverArmField.ExtraStopHeight, ofCell: true)) : ArmOf(CantileverArmField.ExtraStopHeight, ofCell: false);

        /// <summary>
        /// A design of the library opens without links, so in its file an arm with no stop has no height of one: the height that waited for the
        /// variable of its end plate goes with the formulas, as «=3», and it waits again when they are typed (<see cref="WaitingStop"/>).
        /// <paramref name="line"/> is the line of the file, and nobody else's.
        /// </summary>
        internal static Dictionary<string, string> LeaveWaitingStops(CantileverLineDesign line, Dictionary<string, string> formulas)
        {
            void Leave(CantileverArmTemplateDesign arm, CantileverLineCell? cell)
            {
                if (arm?.EndPlate is not { } end || end.Mode == CantileverArmEndPlateMode.Stop || end.ExtraStopHeight == 0.0) return;
                if (formulas != null && formulas.ContainsKey(EndPlateOf(cell).Value))
                    formulas.TryAdd(StopHeightOf(cell).Value, "=" + end.ExtraStopHeight.ToString("R", CultureInfo.InvariantCulture));
                end.ExtraStopHeight = 0.0;
            }

            if (line == null) return formulas;
            Leave(line.DefaultArmTemplate, null);
            foreach (var own in line.ArmCellOverrides ?? new List<CantileverArmCellOverride>())
                Leave(own.Arm, new CantileverLineCell(own.StationIndex, own.LevelIndex, own.Side));
            return formulas;
        }

        /// <summary>The height that waits for the stop of its arm, when that is what the file of the library says of it; null for any other formula.</summary>
        internal static double? WaitingStop(PropertyId property, string formula)
            => (property == ArmOf(CantileverArmField.ExtraStopHeight, ofCell: false)
                    || SelectivePlace.BaseOf(property) == ArmOf(CantileverArmField.ExtraStopHeight, ofCell: true))
                && formula?.StartsWith('=') == true && double.TryParse(formula.AsSpan(1), NumberStyles.Float, CultureInfo.InvariantCulture, out var value) && value >= 0.0
                    && double.IsFinite(value) ? value : null;

        /// <summary>Why the line has not that element: «el rack no tiene E5 · N1 +Y».</summary>
        internal static string MissingText(CantileverLineDesign design, CantileverLinkedProperty row)
            => HasPlace(design, row) ? row.Of.Missing ?? "el rack no tiene ese campo" : row.Place.Value.Missing;

        private static bool HasPlace(CantileverLineDesign design, CantileverLinkedProperty row)
            => row.Place is not { } at || new CantileverLineArmMatrix(design).IsActive(CellOf(at));

        internal static CantileverLineCell CellOf(SelectivePlace at)
            => new CantileverLineCell(at.A, at.B, at.C == 0 ? CantileverArmSide.PositiveY : CantileverArmSide.NegativeY);

        /// <summary>The place of a cell of the matrix.</summary>
        public static SelectivePlace PlaceOf(CantileverLineCell cell)
            => SelectivePlace.ArmCell(cell.StationIndex, cell.LevelIndex, cell.Side == CantileverArmSide.PositiveY ? 0 : 1);

        // ------------------------------------------------------------------ the rows of the line

        private static IEnumerable<CantileverField> LineRows() => new[]
        {
            OfLine(Stations, VariableType.Number, LinkedPropertyDomain.WholeAtLeast2, d => d.StationCount, (d, v) => d.StationCount = Count(v),
                "Estaciones (columnas)", "cantidad de estaciones", true, 0) with { PutOrder = Order.Shape },
            OfLine(Spacing, VariableType.Length, LinkedPropertyDomain.Positive, d => d.ColumnCentreSpacing, (d, v) => d.ColumnCentreSpacing = v,
                "Separación entre centros", "separación entre centros", true, 1),
            OfLine(Levels, VariableType.Number, LinkedPropertyDomain.WholeAtLeast1, d => Topology(d).LevelCount, (d, v) => Topology(d).LevelCount = Count(v),
                "Niveles", "cantidad de niveles", true, 2) with { PutOrder = Order.Shape },
            YesNoOfLine(DoubleFace, d => Topology(d).FaceMode == CantileverStationFaceMode.Double,
                (d, v) => Topology(d).FaceMode = v ? CantileverStationFaceMode.Double : CantileverStationFaceMode.Single,
                "Doble cara", 3) with { PutOrder = Order.Shape },
            Choice(Side, VariableType.ChoiceArmSide, d => Topology(d).SingleSide.ToString(),
                (d, v) => Topology(d).SingleSide = Value<CantileverArmSide>(v) ?? Topology(d).SingleSide,
                "Lado de los brazos", "lado de los brazos", 4) with { PutOrder = Order.Shape },
            OfLine(ManualHeight, VariableType.Length, LinkedPropertyDomain.Positive,
                d => Height(d).Mode == CantileverStationColumnHeightMode.Manual ? Height(d).ManualHeight ?? Empty : Empty,
                (d, v) =>
                {
                    // Empty is «Automática», and the height there was stays, as by hand.
                    Height(d).Mode = v == Empty ? CantileverStationColumnHeightMode.Automatic : CantileverStationColumnHeightMode.Manual;
                    if (v != Empty) Height(d).ManualHeight = v;
                },
                "Altura manual", "altura manual de columna", true, 5) with { Automatic = Empty },
            Profile(ColumnSection, d => ColumnBase(d).ColumnSectionId, (draft, id) => draft.PutColumnSection(id), draft => draft.ColumnFamilies,
                "La columna", "Sección de columna", "sección de columna", 6),
            OfLine(BaseLength, VariableType.Length, LinkedPropertyDomain.Positive, d => Base(d).Length, (d, v) => Base(d).Length = v,
                "Longitud de base", "longitud de base", true, 7),
            OfLine(FirstPunch, VariableType.Number, LinkedPropertyDomain.WholeAtLeast1, d => Topology(d).FirstLevelPunchIndex + 1,
                (d, v) => Topology(d).FirstLevelPunchIndex = Count(v) - 1,
                "Troquel del primer nivel", "troquel del primer nivel", false, 8),
            OfLine(Clear, VariableType.Length, LinkedPropertyDomain.NonNegative, d => Topology(d).RequestedClearHeight, (d, v) => Topology(d).RequestedClearHeight = v,
                "Claro solicitado entre niveles", "claro entre niveles", false, 9),
            OfLine(TopClearFactor, VariableType.Number, LinkedPropertyDomain.PositiveNumber, d => Topology(d).TopClearFactor, (d, v) => Topology(d).TopClearFactor = FactorOf(v),
                "Factor de claro superior", "factor de claro superior", false, 10) with
            {
                Refuses = v => FactorOf(v) < CantileverStationDefaults.TopClearFactor - 1e-9 ? "no puede ser menor que 1/3 (0.3333)." : null,
            },
            YesNoOfLine(PlantaArms, d => d.PlantaVisibility?.ShowArms ?? false, (d, v) => (d.PlantaVisibility ??= new CantileverPlantaVisibilityDesign()).ShowArms = v,
                "Brazos en la planta", 11),
            YesNoOfLine(PlantaBraces, d => d.PlantaVisibility?.ShowBraces ?? false, (d, v) => (d.PlantaVisibility ??= new CantileverPlantaVisibilityDesign()).ShowBraces = v,
                "Tensores en la planta", 12),

            Thickness(ColumnBottomPlate, d => ColumnBase(d).ColumnBottomPlate?.Thickness, (d, v) => (ColumnBase(d).ColumnBottomPlate ??= new CantileverPlateDesign()).Thickness = v,
                "Espesor de placa inferior", "espesor de la placa inferior", 13),
            YesNoOfLine(BaseFollows, d => ColumnBase(d).BaseFollowsColumn, null, "La base sigue a la columna", 14) with
            {
                PutOrder = Order.Piece,
                Put = (draft, at, value) => draft.PutBaseFollows(Is(value)),
            },
            Profile(BaseSection, d => Base(d).SectionId, (draft, id) => draft.PutBaseSection(id), draft => draft.ColumnFamilies,
                "La base", "Sección de base", "sección de base", 15),
            Thickness(BaseFrontPlate, d => Base(d).FrontPlate?.Thickness, (d, v) => (Base(d).FrontPlate ??= new CantileverPlateDesign()).Thickness = v,
                "Placa frontal de la base", "espesor de la placa frontal", 16),
            Thickness(BaseRearPlate, d => Base(d).RearPlate?.Thickness, (d, v) => (Base(d).RearPlate ??= new CantileverPlateDesign()).Thickness = v,
                "Placa posterior de la base", "espesor de la placa posterior", 17),
            Thickness(BaseGusset, d => Base(d).Gusset?.Thickness, (d, v) => (Base(d).Gusset ??= new CantileverGussetDesign()).Thickness = v,
                "Cartabón de la base", "espesor del cartabón", 18),
            Punch(PunchDiameter, LinkedPropertyDomain.Positive, p => p.Diameter, (p, v) => p.Diameter = v, "Diámetro del troquel", "diámetro del troquel", 19),
            Punch(PunchEndOffset, LinkedPropertyDomain.NonNegative, p => p.HorizontalEndOffset, (p, v) => p.HorizontalEndOffset = v,
                "Margen horizontal a extremo", "margen horizontal a extremo", 20),
            Punch(ConnectionPitch, LinkedPropertyDomain.Positive, p => p.ConnectionPitch, (p, v) => p.ConnectionPitch = v, "Paso de conexión", "paso de conexión", 21),
            Punch(ConnectionAboveBase, LinkedPropertyDomain.WholeAtLeast0, p => p.ConnectionPunchesAboveBase, (p, v) => p.ConnectionPunchesAboveBase = Count(v),
                "Troqueles de conexión sobre la base", "número de troqueles de conexión sobre la base", 22) with { Type = VariableType.Number },
            Punch(RearPlateEndOffset, LinkedPropertyDomain.NonNegative, p => p.RearPlateVerticalEndOffset, (p, v) => p.RearPlateVerticalEndOffset = v,
                "Margen vertical de placa posterior", "margen vertical de la placa posterior", 23),
            Punch(ColumnPitch, LinkedPropertyDomain.Positive, p => p.RegularColumnPitch, (p, v) => p.RegularColumnPitch = v,
                "Paso regular de columna", "paso regular de columna", 24),
            Punch(BottomPlatePitch, LinkedPropertyDomain.Positive, p => p.ColumnBottomPlatePitch, (p, v) => p.ColumnBottomPlatePitch = v,
                "Paso de placa inferior", "paso de la placa inferior", 25),

            Profile(SeparatorSection, d => Bracing(d).SeparatorSectionId, (draft, id) => Bracing(draft.Design).SeparatorSectionId = id,
                draft => CantileverDraftEditor.SeparatorFamilies, "El separador", "Sección del separador", "sección del separador", 26),
            Choice(BraceKind, VariableType.ChoiceBraceKind, d => Bracing(d).BraceKind.ToString(),
                (d, v) => Bracing(d).BraceKind = Value<CantileverBraceBodyKind>(v) ?? Bracing(d).BraceKind,
                "Tipo de tensor", "tipo de tensor", 27),
            Thickness(BraceDiameter, d => Bracing(d).ColdRolled?.Diameter, (d, v) => (Bracing(d).ColdRolled ??= new CantileverColdRolledBraceDesign()).Diameter = v,
                "Diámetro de la varilla", "diámetro de la varilla", 28),
            Profile(BraceSection, d => Bracing(d).BraceSectionId, (draft, id) => Bracing(draft.Design).BraceSectionId = id,
                draft => CantileverDraftEditor.BraceFamilies, "El tensor", "Sección del tensor estructural", "sección del tensor", 29),
            OfLine(PanelCount, VariableType.Number, LinkedPropertyDomain.WholeAtLeast1,
                d => Bracing(d).PanelCountMode == CantileverBracedPanelCountMode.Manual ? Bracing(d).ManualPanelCount ?? Empty : Empty,
                (d, v) =>
                {
                    Bracing(d).PanelCountMode = v == Empty ? CantileverBracedPanelCountMode.Automatic : CantileverBracedPanelCountMode.Manual;
                    if (v != Empty) Bracing(d).ManualPanelCount = Count(v);
                },
                "Cantidad manual de paneles", "cantidad manual de paneles", true, 30) with { Automatic = Empty },
            OfLine(PanelHeight, VariableType.Length, LinkedPropertyDomain.Positive, d => Bracing(d).BracedPanelHeight, (d, v) => Bracing(d).BracedPanelHeight = v,
                "Altura de panel", "altura de panel", true, 31),
            OfLine(CentralGap, VariableType.Length, LinkedPropertyDomain.Positive, d => Bracing(d).CentralEmptySpaceHeight, (d, v) => Bracing(d).CentralEmptySpaceHeight = v,
                "Altura de espacio central", "altura de espacio central", true, 32),
        };

        // ------------------------------------------------------------------ the rows of an arm

        private static IEnumerable<CantileverField> ArmRows(SelectivePlaceKind? kind, int order)
        {
            var byDefault = kind == null;

            CantileverField Of(
                CantileverArmField field, VariableType type, LinkedPropertyDomain domain, Func<CantileverArmTemplateDesign, double> read,
                string title, string noun, bool feminine, int put)
                => new CantileverField(ArmOf(field, !byDefault), type, domain, kind,
                    Noun(title + (byDefault ? " por omisión" : string.Empty), noun + (byDefault ? " por omisión" : string.Empty), feminine, order + (int)field),
                    (design, place) => read(ArmAt(design, kind, place)),
                    (draft, place, value) => draft.PutArm(byDefault ? null : CellOf(place), field, value))
                {
                    Arm = field,
                    PutOrder = byDefault ? put : Order.OfCell + put,
                };

            yield return Of(CantileverArmField.Section, VariableType.ChoiceProfile, LinkedPropertyDomain.Choice, arm => CodeOf(arm.Body?.SectionId),
                "Sección del brazo", "sección del brazo", true, Order.Piece) with
            {
                Misfit = (draft, place) => draft.ArmSectionMisfit(ArmAt(draft.Design, kind, place)),
            };
            yield return Of(CantileverArmField.Arrangement, VariableType.ChoiceArmBody, LinkedPropertyDomain.Choice,
                arm => CodeOf((arm.Body?.Arrangement ?? CantileverArmBodyArrangement.Single).ToString()),
                "Arreglo del brazo", "arreglo del brazo", false, Order.Piece) with
            {
                Misfit = (draft, place) => draft.ArmBodyMisfit(ArmAt(draft.Design, kind, place)),
                Refuses = value => NotAnOption(VariableType.ChoiceArmBody, value),
            };
            yield return Of(CantileverArmField.CutLength, VariableType.Length, LinkedPropertyDomain.Positive, arm => arm.Body?.CutLength ?? 0.0,
                "Longitud de corte del brazo", "longitud de corte del brazo", true, Order.Measure);
            yield return Of(CantileverArmField.Slope, VariableType.Number, LinkedPropertyDomain.NonNegativeNumber, arm => arm.Body?.SlopeRisePer12 ?? 0.0,
                "Pendiente del brazo", "pendiente del brazo", true, Order.Measure);
            yield return Of(CantileverArmField.PlateThickness, VariableType.Length, LinkedPropertyDomain.Positive, arm => arm.MountingPlate?.Thickness ?? 0.0,
                "Placa de montaje del brazo", "espesor de la placa de montaje del brazo", false, Order.Measure);
            yield return Of(CantileverArmField.VerticalPunches, VariableType.Number, LinkedPropertyDomain.WholeAtLeast2, arm => arm.MountingPlate?.VerticalPunchCount ?? 0,
                "Troqueles verticales del brazo", "número de troqueles verticales del brazo", false, Order.Measure);
            yield return Of(CantileverArmField.VerticalMargin, VariableType.Length, LinkedPropertyDomain.NonNegative,
                arm => arm.MountingPlate?.VerticalEndOffset ?? CantileverDefaults.ArmMountingPlateVerticalEndOffset,
                "Margen vertical del brazo", "margen vertical del brazo", false, Order.Measure);
            yield return Of(CantileverArmField.EndPlate, VariableType.ChoiceArmEnd, LinkedPropertyDomain.Choice,
                arm => CodeOf((arm.EndPlate?.Mode ?? CantileverArmEndPlateMode.None).ToString()),
                "Placa de extremo del brazo", "placa de extremo del brazo", true, Order.Piece) with
            {
                Refuses = value => NotAnOption(VariableType.ChoiceArmEnd, value),
            };
            yield return Of(CantileverArmField.EndPlateThickness, VariableType.Length, LinkedPropertyDomain.Positive, arm => arm.EndPlate?.Thickness ?? 0.0,
                "Espesor de la placa de extremo del brazo", "espesor de la placa de extremo del brazo", false, Order.Measure);
            yield return Of(CantileverArmField.ExtraStopHeight, VariableType.Length, LinkedPropertyDomain.NonNegative, arm => arm.EndPlate?.ExtraStopHeight ?? 0.0,
                "Altura extra de tope del brazo", "altura extra de tope del brazo", true, Order.Measure) with
            {
                // With an end plate of a variable the height waits for the stop: it is written before, and it stays when the stop goes.
                Has = (design, place, linked) => ArmAt(design, kind, place).EndPlate?.Mode == CantileverArmEndPlateMode.Stop
                    || linked(EndPlateOf(kind == null ? null : CellOf(place))),
                Missing = "su placa de extremo no es «Placa con tope»",
            };
        }

        private static CantileverArmTemplateDesign ArmAt(CantileverLineDesign design, SelectivePlaceKind? kind, SelectivePlace at)
        {
            if (kind == null) return design.DefaultArmTemplate ?? new CantileverArmTemplateDesign();
            var cell = CellOf(at);
            return design.EffectiveArm(cell.StationIndex, cell.LevelIndex, cell.Side) ?? new CantileverArmTemplateDesign();
        }

        // ------------------------------------------------------------------ the values

        // A count is judged whole within a millionth (LinkedPropertyDomains): it is written rounded.
        internal static int Count(double value) => (int)Math.Round(value);

        private static double YesNo(bool value) => value ? VariableTypes.Yes : VariableTypes.No;

        private static bool Is(double value) => value == VariableTypes.Yes;

        private static double CodeOf(string id) => ChoiceCodes.OfOrNull(id) ?? 0.0;

        private static T? Value<T>(double value)
            where T : struct, Enum
            => CantileverChoices.ValueOf<T>(value);

        // What the field shows for 1/3 («0.3333») is 1/3, stored exact: the rule of its editor.
        internal static double FactorOf(double value)
            => CantileverDraftEditor.Num(value) == CantileverDraftEditor.Num(CantileverStationDefaults.TopClearFactor) ? CantileverStationDefaults.TopClearFactor : value;

        internal static CantileverLineStationTopologyDesign Topology(CantileverLineDesign d) => d.StationTopology ??= new CantileverLineStationTopologyDesign();

        internal static CantileverStationColumnHeightDesign Height(CantileverLineDesign d) => Topology(d).ColumnHeight ??= new CantileverStationColumnHeightDesign();

        internal static CantileverStationColumnBaseTemplateDesign ColumnBase(CantileverLineDesign d)
            => Topology(d).ColumnBaseTemplate ??= new CantileverStationColumnBaseTemplateDesign();

        internal static CantileverBaseDesign Base(CantileverLineDesign d) => ColumnBase(d).Base ??= new CantileverBaseDesign();

        internal static CantileverPunchParameters Punches(CantileverLineDesign d)
            => (ColumnBase(d).Connection ??= new CantileverColumnBaseConnectionDesign()).Punches ??= new CantileverPunchParameters();

        internal static CantileverBracingDesign Bracing(CantileverLineDesign d) => d.Bracing ??= new CantileverBracingDesign();

        // ------------------------------------------------------------------ the shapes of the rows

        private static SelectiveLinkedText Noun(string title, string noun, bool feminine, int order)
            => new SelectiveLinkedText(title, (feminine ? "la " : "el ") + noun, "su " + noun, (feminine ? "una " : "un ") + noun, feminine,
                order < FirstOrder ? FirstOrder + order : order);

        private static CantileverField OfLine(
            PropertyId property, VariableType type, LinkedPropertyDomain domain, Func<CantileverLineDesign, double> read, Action<CantileverLineDesign, double> put,
            string title, string noun, bool feminine, int order)
            => new CantileverField(property, type, domain, null, Noun(title, noun, feminine, order),
                (design, at) => read(design), (draft, at, value) => put(draft.Design, value));

        // A yes/no is named by its words, as in the other systems.
        private static CantileverField YesNoOfLine(
            PropertyId property, Func<CantileverLineDesign, bool> read, Action<CantileverLineDesign, bool> put, string title, int order)
            => new CantileverField(property, VariableType.Boolean, LinkedPropertyDomain.YesNo, null,
                new SelectiveLinkedText(title, "«" + title + "»", "su «" + title + "»", "«" + title + "»", false, FirstOrder + order),
                (design, at) => YesNo(read(design)), (draft, at, value) => put(draft.Design, Is(value)));

        private static CantileverField Choice(
            PropertyId property, VariableType type, Func<CantileverLineDesign, string> read, Action<CantileverLineDesign, double> put, string title, string noun, int order)
            => new CantileverField(property, type, LinkedPropertyDomain.Choice, null, Noun(title, noun, false, order),
                (design, at) => CodeOf(read(design)), (draft, at, value) => put(draft.Design, value))
            {
                PutOrder = Order.Piece,
                Refuses = value => NotAnOption(type, value),
            };

        private static string NotAnOption(VariableType type, double value)
            => ChoiceCodes.TextOf(value) is { } text && CantileverChoices.Of(type).Any(option => ChoiceCodes.Same(option.Text, text)) ? null
                : "elige una opción de la lista «" + VariableTypes.ListName(type) + "».";

        // A profile: the one of its id in the catalogue, of a family its piece takes.
        private static CantileverField Profile(
            PropertyId property, Func<CantileverLineDesign, string> read, Action<CantileverDraftEditor, string> put,
            Func<CantileverDraftEditor, IReadOnlyList<StructuralSectionFamily>> families, string piece, string title, string noun, int order)
            => new CantileverField(property, VariableType.ChoiceProfile, LinkedPropertyDomain.Choice, null, Noun(title, noun, true, order),
                (design, at) => CodeOf(read(design)), (draft, at, value) => put(draft, draft.SectionOf(value)))
            {
                PutOrder = Order.Piece,
                Misfit = (draft, at) => draft.SectionMisfit(read(draft.Design), families(draft), piece),
            };

        private static CantileverField Thickness(
            PropertyId property, Func<CantileverLineDesign, double?> read, Action<CantileverLineDesign, double> put, string title, string noun, int order)
            => OfLine(property, VariableType.Length, LinkedPropertyDomain.Positive, d => read(d) ?? 0.0, put, title, noun, false, order);

        private static CantileverField Punch(
            PropertyId property, LinkedPropertyDomain domain, Func<CantileverPunchParameters, double> read, Action<CantileverPunchParameters, double> put,
            string title, string noun, int order)
            => OfLine(property, VariableType.Length, domain, d => read(Punches(d)), (d, v) => put(Punches(d), v), title, noun, false, order);
    }
}
