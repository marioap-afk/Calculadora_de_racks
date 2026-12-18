using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using RackCad.Application.Catalogs;
using RackCad.Application.Systems.PickTower;
using RackCad.Application.VentanaRackCad;
using RackCad.Domain.Systems.PickTower;

namespace RackCad.Application.ProjectVariables
{
    /// <summary>One linkable property of a picking tower, in its place (I-79 Lote 8, ADR-0078): how its value is read from the tower and put in it.</summary>
    internal sealed class PickTowerLinkedProperty : DraftLinkedProperty
    {
        private readonly Func<PickTowerRack, SelectivePlace, double> _read;
        private readonly Func<PickTowerRack, SelectivePlace, double, PickTowerRack> _put;
        private readonly Func<PickTowerRack, SelectivePlace, bool> _has;
        private readonly double? _automatic;
        private readonly int? _most;
        private readonly Func<PickTowerRack, string> _misfit;

        internal PickTowerLinkedProperty(
            PropertyId property, VariableType type, LinkedPropertyDomain domain, SelectivePlaceKind? kind, int putOrder, SelectiveLinkedText text,
            Func<PickTowerRack, SelectivePlace, double> read, Func<PickTowerRack, SelectivePlace, double, PickTowerRack> put,
            Func<PickTowerRack, SelectivePlace, bool> has = null, double? automatic = null, int? most = null, Func<PickTowerRack, string> misfit = null)
            : base(property, type, domain, text)
        {
            ElementKind = kind;
            PutOrder = putOrder;
            _read = read;
            _put = put;
            _has = has;
            _automatic = automatic;
            _most = most;
            _misfit = misfit;
        }

        private PickTowerLinkedProperty(PickTowerLinkedProperty of, SelectivePlace place)
            : base(place.Of(of.PropertyId), of.VariableType, of.Domain, of.TextAt(place))
        {
            (ElementKind, PutOrder, _read, _put, _has, _automatic, _most, _misfit) = (of.ElementKind, of.PutOrder, of._read, of._put, of._has, of._automatic, of._most, of._misfit);
            Place = place;
        }

        internal override int PutOrder { get; }

        internal override SelectivePlace? Place { get; }

        internal override SelectivePlaceKind? ElementKind { get; }

        internal override bool EmptyIsAutomatic => _automatic.HasValue;

        internal override double AutomaticValue => _automatic ?? 0.0;

        internal double Read(PickTowerRack rack) => _read(rack, Place ?? default);

        internal PickTowerRack PutIn(PickTowerRack rack, double value) => _put(rack, Place ?? default, value);

        /// <summary>True when the tower has the element of this row: its front, its level, or the bed whose pallets it is about.</summary>
        internal bool IsIn(PickTowerRack rack) => _has?.Invoke(rack, Place ?? default) ?? true;

        internal string MissingIn(PickTowerRack rack)
            => Place is not { } at ? "la torre no tiene ese campo"
                : ElementKind is SelectivePlaceKind.TowerCell or SelectivePlaceKind.TowerBed ? "la torre no lleva esa cama en " + at.Name : at.Missing;

        internal override double ReadDraft(LinkedDraftEditor draft) => Read(((PickTowerDraftEditor)draft).Rack);

        internal override void Put(LinkedDraftEditor draft, double value) => ((PickTowerDraftEditor)draft).Put(rack => PutIn(rack, value));

        internal override string Refuses(double value, RackCatalog catalog)
            => _most is { } most && value > most ? "como máximo " + most.ToString(CultureInfo.InvariantCulture) + "."
                : VariableType == VariableType.ChoiceHeaderType && HeaderTypes.Of(value) == null ? "elige una opción de la lista «" + VariableTypes.ListName(VariableType) + "»." : null;

        internal override string Misfit(LinkedDraftEditor draft) => _misfit?.Invoke(((PickTowerDraftEditor)draft).Rack);

        internal override bool Judges => _misfit != null;

        /// <summary>This row in <paramref name="place"/>, with the identity and the texts of that element.</summary>
        internal PickTowerLinkedProperty In(SelectivePlace place) => new PickTowerLinkedProperty(this, place);
    }

    /// <summary>
    /// The catalogue of the linkable properties of a picking tower (I-79 Lote 8, ADR-0078, after ADR-0064): every number of its page, the type of
    /// its headers, its central tunnel and its pallets in the drawing. Not the depths of «Avanzado», as in the Dinámico and the Push Back, nor the
    /// fronts of a tunnel across, which may leave from the middle, nor what a cell or a front is.
    /// </summary>
    public static class PickTowerLinkedProperties
    {
        public static readonly PropertyId Fronts = PropertyId.Parse("picktower.fronts");
        public static readonly PropertyId FrontWidth = PropertyId.Parse("picktower.frontWidth");
        public static readonly PropertyId PalletFront = PropertyId.Parse("picktower.palletFront");
        public static readonly PropertyId PalletDepth = PropertyId.Parse("picktower.palletDepth");
        public static readonly PropertyId PalletHeight = PropertyId.Parse("picktower.palletHeight");
        public static readonly PropertyId DrawPallets = PropertyId.Parse("picktower.drawPallets");
        public static readonly PropertyId HeaderType = PropertyId.Parse("picktower.headerType");
        public static readonly PropertyId HeadersA = PropertyId.Parse("picktower.headersA");
        public static readonly PropertyId HeadersB = PropertyId.Parse("picktower.headersB");
        public static readonly PropertyId HeaderDepth = PropertyId.Parse("picktower.headerDepth");
        public static readonly PropertyId SeparatorDepth = PropertyId.Parse("picktower.separatorDepth");
        public static readonly PropertyId Height = PropertyId.Parse("picktower.height");
        public static readonly PropertyId HasTunnel = PropertyId.Parse("picktower.hasTunnel");
        public static readonly PropertyId TunnelWidth = PropertyId.Parse("picktower.tunnelWidth");
        public static readonly PropertyId TunnelClear = PropertyId.Parse("picktower.tunnelClear");
        public static readonly PropertyId TunnelBeam = PropertyId.Parse("picktower.tunnelBeam");
        public static readonly PropertyId CrossTunnelBeam = PropertyId.Parse("picktower.crossTunnelBeam");
        public static readonly PropertyId UpperHeaderDepth = PropertyId.Parse("picktower.upperHeaderDepth");

        /// <summary>The elevation of a level; its place is <see cref="SelectivePlace.TowerLevel"/>.</summary>
        public static readonly PropertyId Elevation = PropertyId.Parse("picktower.level.elevation");

        /// <summary>The beam length of a front; its place is <see cref="SelectivePlace.DynamicFront"/>.</summary>
        public static readonly PropertyId OwnWidth = PropertyId.Parse("picktower.front.width");

        /// <summary>The pallets deep of a side of a cell; its place is <see cref="SelectivePlace.TowerCell"/>.</summary>
        public static readonly PropertyId Pallets = PropertyId.Parse("picktower.cell.pallets");

        /// <summary>The pallets of a bed that crosses the tower; its place is <see cref="SelectivePlace.TowerBed"/>.</summary>
        public static readonly PropertyId ThroughPallets = PropertyId.Parse("picktower.through.pallets");

        /// <summary>The number of an empty field: the height the levels ask for, the width of the tower.</summary>
        internal const double Empty = 0.0;

        private const int FirstOrder = 7000;

        // First what adds and takes elements, then the depths, and then what is measured over them.
        private const int Shape = 0;
        private const int Depth = 1;
        private const int Measure = 2;

        private static readonly IReadOnlyList<PickTowerLinkedProperty> Rows = new[]
        {
            Whole(Fronts, PickTowerRules.MaxFronts, rack => rack.Fronts.Count, PickTowerEditing.WithFrontsTo, "Frentes", "número de frentes", 0),
            Length(FrontWidth, rack => rack.FrontWidth, (rack, value) => rack with { FrontWidth = value }, "Largo de larguero", "largo de larguero", false, 1),
            Length(PalletFront, rack => rack.PalletFront, (rack, value) => rack with { PalletFront = value }, "Frente de tarima", "frente de tarima", false, 2),
            Length(PalletDepth, rack => rack.PalletDepth, (rack, value) => rack with { PalletDepth = value }, "Fondo de tarima", "fondo de tarima", false, 3),
            Length(PalletHeight, rack => rack.PalletHeight, (rack, value) => rack with { PalletHeight = value }, "Alto de tarima", "alto de tarima", false, 4),
            YesNo(DrawPallets, rack => rack.DrawPallets, (rack, value) => rack with { DrawPallets = value }, "Mostrar tarimas", "mostrar las tarimas", 5),
            new PickTowerLinkedProperty(HeaderType, VariableType.ChoiceHeaderType, LinkedPropertyDomain.Choice, null, Shape, Noun("Tipo de cabecera", "tipo de cabecera", false, 6),
                (rack, _) => HeaderTypes.Of(rack.Construction), (rack, _, value) => rack with { Construction = HeaderTypes.Of(value) ?? rack.Construction },
                misfit: rack => HeaderTypes.Misfit(rack.CabeceraTemplate, rack.Construction)),
            Whole(HeadersA, PickTowerRules.MaxHeaders, rack => rack.HeadersA, (rack, count) => PickTowerEditing.WithStructure(rack, old => old with { HeadersA = count }),
                "Cabeceras del lado A", "número de cabeceras del lado A", 7),
            Whole(HeadersB, PickTowerRules.MaxHeaders, rack => rack.HeadersB, (rack, count) => PickTowerEditing.WithStructure(rack, old => old with { HeadersB = count }),
                "Cabeceras del lado B", "número de cabeceras del lado B", 8),
            Length(HeaderDepth, rack => rack.HeaderDepth, PickTowerEditing.WithLinkedHeaderDepth, "Fondo de cabecera", "fondo de cabecera", false, 9, Depth),
            Length(SeparatorDepth, rack => rack.SeparatorDepth, PickTowerEditing.WithLinkedSeparatorDepth, "Separador", "separador", false, 10, Depth),
            new PickTowerLinkedProperty(Height, VariableType.Length, LinkedPropertyDomain.Positive, null, Measure, Noun("Altura de las cabeceras", "altura de las cabeceras", true, 11),
                (rack, _) => rack.IsHeightCalculated ? Empty : rack.Height, (rack, _, value) => PickTowerHeights.With(rack, value == Empty ? null : value), automatic: Empty,
                misfit: rack => rack.IsHeightCalculated ? null : PickTowerHeights.TemplateText(rack)),
            YesNo(HasTunnel, rack => rack.HasTunnel, PickTowerEditing.WithTunnel, "Túnel central", "llevar túnel central", 12, Shape),
            Length(TunnelWidth, PickTowerEditing.TunnelWidthOf, PickTowerEditing.WithLinkedTunnelWidth, "Ancho del túnel", "ancho del túnel", false, 13),
            Length(TunnelClear, rack => rack.TunnelClear, (rack, value) => rack with { TunnelClear = value }, "Alto libre del túnel", "alto libre del túnel", false, 14),
            Beam(TunnelBeam, rack => rack.TunnelBeam, (rack, value) => rack with { TunnelBeam = value }, "Viga del túnel central", "alto de la viga del túnel central", 15),
            Beam(CrossTunnelBeam, rack => rack.CrossTunnelBeam, (rack, value) => rack with { CrossTunnelBeam = value }, "Viga de los túneles transversales",
                "alto de la viga de los túneles transversales", 16),
            Length(UpperHeaderDepth, rack => rack.UpperHeaderDepth, PickTowerEditing.WithLinkedUpperHeaderDepth, "Fondo de cabecera arriba del túnel", "fondo de cabecera arriba del túnel",
                false, 17, Depth),
            new PickTowerLinkedProperty(Elevation, VariableType.Length, LinkedPropertyDomain.Positive, SelectivePlaceKind.TowerLevel, Measure,
                Noun("Elevación", "elevación", true, 18), (rack, at) => rack.Levels[at.A], (rack, at, value) => PickTowerEditing.WithLevel(rack, at.A + 1, value),
                (rack, at) => at.A < rack.Levels.Count),
            new PickTowerLinkedProperty(OwnWidth, VariableType.Length, LinkedPropertyDomain.Positive, SelectivePlaceKind.DynamicFront, Measure,
                Noun("Largo de larguero", "largo de larguero", false, 19), (rack, at) => rack.Fronts[at.A].Width ?? Empty,
                (rack, at, value) => PickTowerEditing.WithWidth(rack, new[] { at.A + 1 }, value == Empty ? null : value), (rack, at) => at.A < rack.Fronts.Count, automatic: Empty),
            new PickTowerLinkedProperty(Pallets, VariableType.Number, LinkedPropertyDomain.WholeAtLeast1, SelectivePlaceKind.TowerCell, Measure,
                Noun("Tarimas de fondo", "número de tarimas de fondo", false, 20), (rack, at) => PickTowerEditing.PalletsOf(rack, KeyOf(at)),
                (rack, at, value) => PickTowerEditing.WithPallets(rack, new[] { KeyOf(at) }, (int)Math.Round(value)),
                (rack, at) => PickTowerEditing.LoadOf(rack, KeyOf(at)) is not (PickTowerLoad.Nothing or PickTowerLoad.Through), most: PickTowerRules.MaxPallets),
            new PickTowerLinkedProperty(ThroughPallets, VariableType.Number, LinkedPropertyDomain.WholeAtLeast1, SelectivePlaceKind.TowerBed, Measure,
                Noun("Tarimas de la cama corrida", "número de tarimas de la cama corrida", false, 21), (rack, at) => PickTowerEditing.PalletsOf(rack, KeyOf(at)),
                (rack, at, value) => PickTowerEditing.WithPallets(rack, new[] { KeyOf(at) }, (int)Math.Round(value)),
                (rack, at) => PickTowerEditing.LoadOf(rack, KeyOf(at)) == PickTowerLoad.Through, most: PickTowerRules.MaxPallets),
        };

        private static readonly IReadOnlyDictionary<PropertyId, PickTowerLinkedProperty> ById = Rows.ToDictionary(row => row.PropertyId);

        /// <summary>The fields of the catalogue, in the order of the page; the one of an element with no place.</summary>
        public static IReadOnlyList<PropertyId> All { get; } = Rows.Select(row => row.PropertyId).ToList().AsReadOnly();

        internal static IReadOnlyList<PickTowerLinkedProperty> Catalogue => Rows;

        /// <summary>The place of what a cell carries, and the measure it has there: its side, or the bed that crosses the tower.</summary>
        public static (PropertyId Measure, SelectivePlace Place) PalletsAt(PickTowerRack rack, PickTowerCellKey key)
            => PickTowerEditing.LoadOf(rack, key) == PickTowerLoad.Through
                ? (ThroughPallets, SelectivePlace.TowerBed(key.Front, key.Level))
                : (Pallets, SelectivePlace.TowerCell(key.Front, key.Level, (int)key.Side));

        /// <summary>The row of a property with no place.</summary>
        internal static bool TryGetRow(PropertyId property, out PickTowerLinkedProperty row)
        {
            row = null;
            return !property.IsEmpty && ById.TryGetValue(property, out row);
        }

        /// <summary>The row of <paramref name="property"/> in its place; only the canonical form is known (<see cref="SelectivePlace.TryRead"/>).</summary>
        internal static bool TryGet(PropertyId property, out PickTowerLinkedProperty row)
        {
            row = null;
            if (property.IsEmpty || !ById.TryGetValue(SelectivePlace.BaseOf(property), out var measure)) return false;
            if (measure.ElementKind is { } kind)
            {
                if (!SelectivePlace.TryRead(property, kind, out var place)) return false;
                row = measure.In(place);
                return true;
            }

            if (!measure.PropertyId.Equals(property)) return false;
            row = measure;
            return true;
        }

        private static PickTowerCellKey KeyOf(SelectivePlace at) => new PickTowerCellKey(at.A + 1, at.B, at.C == 0 ? PickTowerSide.A : PickTowerSide.B);

        // ------------------------------------------------------------------ the rows

        private static PickTowerLinkedProperty Length(
            PropertyId property, Func<PickTowerRack, double> read, Func<PickTowerRack, double, PickTowerRack> put, string title, string noun, bool feminine, int order,
            int putOrder = Measure)
            => new PickTowerLinkedProperty(property, VariableType.Length, LinkedPropertyDomain.Positive, null, putOrder, Noun(title, noun, feminine, order),
                (rack, _) => read(rack), (rack, _, value) => put(rack, value));

        // A tunnel may have no beam of its own: the posts stand right over its free height.
        private static PickTowerLinkedProperty Beam(
            PropertyId property, Func<PickTowerRack, double> read, Func<PickTowerRack, double, PickTowerRack> put, string title, string noun, int order)
            => new PickTowerLinkedProperty(property, VariableType.Length, LinkedPropertyDomain.NonNegative, null, Measure, Noun(title, noun, false, order),
                (rack, _) => read(rack), (rack, _, value) => put(rack, value));

        private static PickTowerLinkedProperty Whole(
            PropertyId property, int most, Func<PickTowerRack, int> read, Func<PickTowerRack, int, PickTowerRack> put, string title, string noun, int order)
            => new PickTowerLinkedProperty(property, VariableType.Number, LinkedPropertyDomain.WholeAtLeast1, null, Shape, Noun(title, noun, false, order),
                (rack, _) => read(rack), (rack, _, value) => put(rack, (int)Math.Round(value)), most: most);

        private static PickTowerLinkedProperty YesNo(
            PropertyId property, Func<PickTowerRack, bool> read, Func<PickTowerRack, bool, PickTowerRack> put, string title, string action, int order, int putOrder = Measure)
            => new PickTowerLinkedProperty(property, VariableType.Boolean, LinkedPropertyDomain.YesNo, null, putOrder,
                new SelectiveLinkedText(title, "«" + title + "»", "su «" + action + "»", "«" + title + "»", false, FirstOrder + order),
                (rack, _) => SelectiveYesNoProperties.Of(read(rack)), (rack, _, value) => put(rack, SelectiveYesNoProperties.Is(value)));

        private static SelectiveLinkedText Noun(string title, string noun, bool feminine, int order)
            => new SelectiveLinkedText(title, (feminine ? "la " : "el ") + noun, "su " + noun, (feminine ? "una " : "un ") + noun, feminine, FirstOrder + order);
    }
}
