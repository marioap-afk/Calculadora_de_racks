using System;
using System.Collections.Generic;
using System.Linq;
using RackCad.Application.Catalogs;
using RackCad.Application.Systems.Selective;
using RackCad.Application.VentanaRackCad;
using RackCad.Domain.Systems.Selective;

namespace RackCad.Application.ProjectVariables
{
    /// <summary>
    /// One linkable field of a frente or level template of the drawing (I-74 Lote 21, ADR-0066): how its value is read from the template and put in
    /// its draft. A field of a level has one link for each level (<see cref="SelectivePlaceKind.TemplateLevel"/>).
    /// </summary>
    internal sealed class SystemTemplateLinkedProperty : DraftLinkedProperty
    {
        internal SystemTemplateLinkedProperty(
            PropertyId property, VariableType type, LinkedPropertyDomain domain, bool ofLevel, SelectiveLinkedText text,
            Func<DrawingSystemTemplate, int, double> read, Action<SystemTemplateDraftEditor, int, double> put, SelectivePlace? place = null)
            : base(property, type, domain, text)
        {
            OfLevel = ofLevel;
            ReadAt = read;
            PutAt = put;
            Place = place;
        }

        /// <summary>The field is of a level; the others are of the frente, and a level template does not have them.</summary>
        internal bool OfLevel { get; }

        private Func<DrawingSystemTemplate, int, double> ReadAt { get; }

        private Action<SystemTemplateDraftEditor, int, double> PutAt { get; }

        internal bool Optional { get; init; }

        internal Func<SystemTemplateDraftEditor, int, string> Judge { private get; init; }

        /// <summary>The number of levels first, then the largueros (each one brings its peralte), and then the measures.</summary>
        internal int Order { private get; init; } = Measures;

        internal const int Beam = 1;
        internal const int BackBeam = 2;
        internal const int Measures = 3;

        internal int Level => Place?.A ?? 0;

        internal override int PutOrder => Order;

        internal override bool EmptyIsAutomatic => Optional;

        // As the fields of a Selectivo, which are the ones the template gives (ADR-0056): what loses its link keeps its number.
        internal override bool UnlinksToAutomatic => false;

        internal override SelectivePlace? Place { get; }

        internal override SelectivePlaceKind? ElementKind => OfLevel ? SelectivePlaceKind.TemplateLevel : null;

        internal double Read(DrawingSystemTemplate template) => ReadAt(template, Level);

        internal override double ReadDraft(LinkedDraftEditor draft) => Read(((SystemTemplateDraftEditor)draft).Template);

        internal override void Put(LinkedDraftEditor draft, double value) => PutAt((SystemTemplateDraftEditor)draft, Level, value);

        internal override string Refuses(double value, RackCatalog catalog)
            => VariableType == VariableType.ChoiceBeam && SelectiveChoiceOffers.Refusal(VariableType, catalog, default, value) is { } refused ? refused + "." : null;

        internal override string Misfit(LinkedDraftEditor draft) => Judge?.Invoke((SystemTemplateDraftEditor)draft, Level);

        internal override bool Judges => Judge != null;

        internal SystemTemplateLinkedProperty In(SelectivePlace place)
            => new SystemTemplateLinkedProperty(place.Of(PropertyId), VariableType, Domain, OfLevel, TextAt(place), ReadAt, PutAt, place)
            {
                Optional = Optional,
                Judge = Judge,
                Order = Order,
            };
    }

    /// <summary>
    /// The catalogue of the linkable fields of a frente or level template (I-74 Lote 21, ADR-0066): everything the template gives to a Selectivo, with
    /// the types, the domains and the rules the same field has in a cell of the rack. The parrilla and the tope are a Sí/No; «Cada rack» is neither,
    /// so a level that leaves them to the rack has no number until a variable gives it one.
    /// </summary>
    public static class SystemTemplateLinkedProperties
    {
        public static readonly PropertyId FloorBeam = PropertyId.Parse("template.frente.floorBeam");
        public static readonly PropertyId FloorBeamRise = PropertyId.Parse("template.frente.floorBeamRise");
        public static readonly PropertyId Levels = PropertyId.Parse("template.frente.levels");
        public static readonly PropertyId PalletFront = PropertyId.Parse("template.level.palletFront");
        public static readonly PropertyId PalletHeight = PropertyId.Parse("template.level.palletHeight");
        public static readonly PropertyId PalletCount = PropertyId.Parse("template.level.palletCount");
        public static readonly PropertyId Beam = PropertyId.Parse("template.level.beam");
        public static readonly PropertyId BackBeam = PropertyId.Parse("template.level.backBeam");
        public static readonly PropertyId BeamPeralte = PropertyId.Parse("template.level.beamPeralte");
        public static readonly PropertyId BeamLength = PropertyId.Parse("template.level.beamLength");
        public static readonly PropertyId Clear = PropertyId.Parse("template.level.clear");
        public static readonly PropertyId Parrilla = PropertyId.Parse("template.level.parrilla");
        public static readonly PropertyId Tope = PropertyId.Parse("template.level.tope");

        private const int FirstOrder = 6000;

        private static readonly IReadOnlyList<SystemTemplateLinkedProperty> Rows = new[]
        {
            new SystemTemplateLinkedProperty(Levels, VariableType.Number, LinkedPropertyDomain.WholeAtLeast1, false, Noun("Niveles", "número de niveles", false, 0),
                (template, _) => template.Levels.Count, (draft, _, value) => draft.PutLevelCount((int)Math.Round(value)))
            {
                Order = 0,
            },
            new SystemTemplateLinkedProperty(FloorBeam, VariableType.Boolean, LinkedPropertyDomain.YesNo, false, Noun("Larguero a piso", "larguero a piso", false, 1),
                (template, _) => YesNo(template.FloorBeam), (draft, _, value) => draft.Template.FloorBeam = value == VariableTypes.Yes),
            new SystemTemplateLinkedProperty(FloorBeamRise, VariableType.Length, LinkedPropertyDomain.NonNegative, false,
                Noun("Elevación del larguero a piso", "elevación del larguero a piso", true, 2),
                (template, _) => template.FloorBeamRise, (draft, _, value) => draft.Template.FloorBeamRise = value),
            OfLevel(PalletFront, "Ancho de tarima", "ancho de tarima", 3, VariableType.Length, LinkedPropertyDomain.Positive,
                level => level.Pallet?.Frente ?? double.NaN, (level, value) => level.Pallet.Frente = value),
            OfLevel(PalletHeight, "Alto de tarima", "alto de tarima", 4, VariableType.Length, LinkedPropertyDomain.Positive,
                level => level.Pallet?.Alto ?? double.NaN, (level, value) => level.Pallet.Alto = value),
            OfLevel(PalletCount, "Tarimas por nivel", "número de tarimas por nivel", 5, VariableType.Number, LinkedPropertyDomain.WholeAtLeast1,
                level => level.PalletCount, (level, value) => level.PalletCount = (int)Math.Round(value)),
            new SystemTemplateLinkedProperty(Beam, VariableType.ChoiceBeam, LinkedPropertyDomain.Choice, true, Noun("Larguero", "larguero", false, 6),
                (template, level) => Code(At(template, level)?.BeamId), (draft, level, value) => draft.PutBeam(level, ChoiceCodes.TextOf(value)))
            {
                Order = SystemTemplateLinkedProperty.Beam,
                Judge = (draft, level) => draft.BackBeamRefusal(level),
            },
            new SystemTemplateLinkedProperty(BackBeam, VariableType.ChoiceBeam, LinkedPropertyDomain.Choice, true, Noun("Larguero trasero", "larguero trasero", false, 7),
                (template, level) => At(template, level) is { } cell ? Code(SelectiveBackBeam.OrFront(cell.BackBeamId, cell.BeamId)) : double.NaN,
                (draft, level, value) => draft.PutBackBeam(level, ChoiceCodes.TextOf(value)))
            {
                Order = SystemTemplateLinkedProperty.BackBeam,
                Judge = (draft, level) => draft.BackBeamRefusal(level),
            },
            new SystemTemplateLinkedProperty(BeamPeralte, VariableType.Length, LinkedPropertyDomain.Positive, true, Noun("Peralte del larguero", "peralte del larguero", false, 8),
                (template, level) => At(template, level)?.BeamPeralte ?? double.NaN, (draft, level, value) => draft.Template.Levels[level].BeamPeralte = value)
            {
                Judge = (draft, level) => draft.PeralteRefusal(level) ?? draft.BackBeamRefusal(level),
            },
            OfLevel(BeamLength, "Largo de larguero", "largo de larguero", 9, VariableType.Length, LinkedPropertyDomain.Positive,
                level => level.BeamLengthOverride ?? 0.0, (level, value) => level.BeamLengthOverride = OrEmpty(value), optional: true),
            OfLevel(Clear, "Claro debajo", "claro debajo del larguero", 10, VariableType.Length, LinkedPropertyDomain.Positive,
                level => level.ClearOverride ?? 0.0, (level, value) => level.ClearOverride = OrEmpty(value), optional: true),
            Safety(Parrilla, "Parrilla", "parrilla", true, 11, entry => entry.Parrilla, (entry, value) => entry.Parrilla = value),
            Safety(Tope, "Tope", "tope", false, 12, entry => entry.Tope, (entry, value) => entry.Tope = value),
        };

        internal static IReadOnlyList<SystemTemplateLinkedProperty> Catalogue => Rows;

        /// <summary>The fields of the frente, in the order of the page.</summary>
        public static IReadOnlyList<PropertyId> OfFrente { get; } = Rows.Where(row => !row.OfLevel).Select(row => row.PropertyId).ToList();

        /// <summary>The fields of a level with no level yet, in the order of the page; <see cref="At(PropertyId, int)"/> gives the one of each.</summary>
        public static IReadOnlyList<PropertyId> OfLevels { get; } = Rows.Where(row => row.OfLevel).Select(row => row.PropertyId).ToList();

        /// <summary>The field of the level <paramref name="level"/> (zero-based).</summary>
        public static PropertyId At(PropertyId measure, int level) => SelectivePlace.TemplateLevel(level).Of(measure);

        internal static bool TryGet(PropertyId property, out SystemTemplateLinkedProperty row)
        {
            row = null;
            if (!TryGetRow(property.IsEmpty ? property : SelectivePlace.BaseOf(property), out var measure)) return false;
            if (!measure.OfLevel) row = measure.PropertyId.Equals(property) ? measure : null;
            else if (SelectivePlace.TryRead(property, SelectivePlaceKind.TemplateLevel, out var place)) row = measure.In(place);
            return row != null;
        }

        internal static bool TryGetRow(PropertyId property, out SystemTemplateLinkedProperty row)
        {
            row = property.IsEmpty ? null : Rows.FirstOrDefault(candidate => candidate.PropertyId.Equals(property));
            return row != null;
        }

        /// <summary>Whether the template has the field: the ones of the frente are not of a level template, and a level has to be there.</summary>
        internal static bool Has(DrawingSystemTemplate template, SystemTemplateLinkedProperty row)
            => template != null && (row.OfLevel ? row.Place.HasValue && row.Level < template.Levels.Count : template.Kind == DrawingSystemTemplateKind.Frente);

        /// <summary>The same links without the ones of a level the template has not.</summary>
        internal static TemplateLinks WithoutMissingLevels(DrawingSystemTemplate template, TemplateLinks links)
            => links.Without(links.Properties.Where(property => TryGet(property, out var row) && row.OfLevel && !Has(template, row)));

        private static SystemTemplateLinkedProperty OfLevel(PropertyId property, string title, string noun, int order, VariableType type, LinkedPropertyDomain domain,
            Func<SelectiveCell, double> read, Action<SelectiveCell, double> put, bool optional = false)
            => new SystemTemplateLinkedProperty(property, type, domain, true, Noun(title, noun, false, order),
                (template, level) => At(template, level) is { } cell ? read(cell) : double.NaN, (draft, level, value) => put(draft.Template.Levels[level], value))
            {
                Optional = optional,
            };

        private static SystemTemplateLinkedProperty Safety(PropertyId property, string title, string noun, bool feminine, int order,
            Func<DrawingSystemTemplateSafety, bool?> read, Action<DrawingSystemTemplateSafety, bool?> put)
            => new SystemTemplateLinkedProperty(property, VariableType.Boolean, LinkedPropertyDomain.YesNo, true, Noun(title, noun, feminine, order),
                (template, level) => read(SelectiveSystemTemplates.SafetyAt(template, level)) is bool says ? YesNo(says) : double.NaN,
                (draft, level, value) =>
                {
                    var says = SelectiveSystemTemplates.SafetyAt(draft.Template, level);
                    put(says, value == VariableTypes.Yes);
                    SelectiveSystemTemplates.SetSafety(draft.Template, level, says.Parrilla, says.Tope);
                });

        private static SelectiveCell At(DrawingSystemTemplate template, int level) => level < template.Levels.Count ? template.Levels[level] : null;

        private static double YesNo(bool value) => value ? VariableTypes.Yes : VariableTypes.No;

        private static double Code(string text) => ChoiceCodes.OfOrNull(text) ?? double.NaN;

        private static double? OrEmpty(double value) => value == 0.0 ? null : value;

        private static SelectiveLinkedText Noun(string title, string noun, bool feminine, int order)
            => new SelectiveLinkedText(title, (feminine ? "la " : "el ") + noun, "su " + noun, (feminine ? "una " : "un ") + noun, feminine, FirstOrder + order);
    }
}
