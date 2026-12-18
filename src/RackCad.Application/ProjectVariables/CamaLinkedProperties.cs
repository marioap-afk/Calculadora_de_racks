using System;
using System.Collections.Generic;
using System.Linq;
using RackCad.Application.Catalogs;
using RackCad.Application.VentanaRackCad;
using RackCad.Domain.RackFrames;
using RackCad.Domain.Systems.FlowBed;

namespace RackCad.Application.ProjectVariables
{
    /// <summary>The types of a loose cama (I-74 Lote 20): the list «Tipo de cama». The text of an option is the name of its value in the design.</summary>
    public static class CamaBedTypes
    {
        public static IReadOnlyList<ChoiceOption> Options { get; } = new[]
        {
            new ChoiceOption(nameof(FlowBedType.Dynamic), "Dinámica"),
            new ChoiceOption(nameof(FlowBedType.Pushback), "Pushback"),
        };

        public static string Label(FlowBedType type) => Options.First(option => option.Text == type.ToString()).Label;

        /// <summary>The type of an option; null for a number that is not one.</summary>
        internal static FlowBedType? Of(double value)
            => ChoiceCodes.TextOf(value) is { } text && Options.FirstOrDefault(option => ChoiceCodes.Same(option.Text, text)) is { } found
                ? Enum.Parse<FlowBedType>(found.Text) : null;
    }

    /// <summary>One linkable property of a loose cama (I-74 Lote 20, ADR-0064 §1): how its value is read from the bed and put in the draft of its editor.</summary>
    internal sealed class CamaLinkedProperty : DraftLinkedProperty
    {
        internal CamaLinkedProperty(
            PropertyId property, VariableType type, LinkedPropertyDomain domain, SelectiveLinkedText text,
            Func<FlowBedConfiguration, double> read, Action<CamaDraftEditor, double> put)
            : base(property, type, domain, text)
        {
            Read = read;
            PutIn = put;
        }

        internal Func<FlowBedConfiguration, double> Read { get; }

        private Action<CamaDraftEditor, double> PutIn { get; }

        internal bool Optional { private get; init; }

        internal Func<CamaDraftEditor, string> Judge { private get; init; }

        /// <summary>The type goes first: a Pushback with no pallet that becomes Dinámica takes one.</summary>
        internal override int PutOrder => PropertyId.Equals(CamaLinkedProperties.Type) ? 0 : 1;

        internal override bool EmptyIsAutomatic => Optional;

        internal override double AutomaticValue => CamaLinkedProperties.Empty;

        internal override SelectivePlace? Place => null;

        internal override SelectivePlaceKind? ElementKind => null;

        internal override double ReadDraft(LinkedDraftEditor draft) => Read(((CamaDraftEditor)draft).Bed);

        internal override void Put(LinkedDraftEditor draft, double value) => PutIn((CamaDraftEditor)draft, value);

        internal override string Refuses(double value, RackCatalog catalog)
            => VariableType == VariableType.ChoiceBedType && CamaBedTypes.Of(value) == null
                ? "elige una opción de la lista «" + VariableTypes.ListName(VariableType) + "»." : null;

        internal override string Misfit(LinkedDraftEditor draft) => Judge?.Invoke((CamaDraftEditor)draft);

        internal override bool Judges => Judge != null;
    }

    /// <summary>
    /// The catalogue of the linkable properties of a loose cama (I-74 Lote 20, ADR-0064 §1): its six fields. The pallet and the brakes do not apply
    /// to a Pushback, which keeps their value (its editor, question 8 of the prototype) and so keeps their link.
    /// </summary>
    public static class CamaLinkedProperties
    {
        public static readonly PropertyId Type = PropertyId.Parse("cama.type");
        public static readonly PropertyId Roller = PropertyId.Parse("cama.roller");
        public static readonly PropertyId Length = PropertyId.Parse("cama.length");
        public static readonly PropertyId PalletDepth = PropertyId.Parse("cama.palletDepth");
        public static readonly PropertyId RollerPitch = PropertyId.Parse("cama.rollerPitch");
        public static readonly PropertyId Brakes = PropertyId.Parse("cama.brakes");

        /// <summary>The number of an empty field: the pitch of the roller, a brake by the pallet.</summary>
        internal const double Empty = 0.0;

        private const int FirstOrder = 4000;

        private static readonly IReadOnlyList<CamaLinkedProperty> Rows = new[]
        {
            new CamaLinkedProperty(Type, VariableType.ChoiceBedType, LinkedPropertyDomain.Choice, Noun("Tipo de cama", "tipo de cama", false, 0),
                bed => ChoiceCodes.Of(bed.BedType.ToString()), (draft, value) => draft.PutBedType(CamaBedTypes.Of(value) ?? draft.BedType)),
            new CamaLinkedProperty(Roller, VariableType.ChoiceRoller, LinkedPropertyDomain.Choice, Noun("Rodillo", "rodillo", false, 1),
                bed => ChoiceCodes.Of(string.IsNullOrWhiteSpace(bed.RollerId) ? FlowBedDefaults.RollerId : bed.RollerId),
                (draft, value) => draft.PutRoller(ChoiceCodes.TextOf(value)))
            {
                Judge = RollerMisfit,
            },
            new CamaLinkedProperty(Length, VariableType.Length, LinkedPropertyDomain.Positive, Noun("Profundidad de la cama", "profundidad de la cama", true, 2),
                bed => bed.LaneDepth, (draft, value) => draft.Bed.LaneDepth = value),
            new CamaLinkedProperty(PalletDepth, VariableType.Length, LinkedPropertyDomain.Positive, Noun("Profundidad de tarima", "profundidad de tarima", true, 3),
                bed => bed.PalletDepth, (draft, value) => draft.PutPalletDepth(value)),
            new CamaLinkedProperty(RollerPitch, VariableType.Length, LinkedPropertyDomain.WholeInches, Noun("Paso de rodillos", "paso de rodillos", false, 4),
                bed => bed.RollerPitchOverride ?? Empty, (draft, value) => draft.Bed.RollerPitchOverride = value == Empty ? null : Math.Round(value))
            {
                Optional = true,
                Judge = PitchMisfit,
            },
            new CamaLinkedProperty(Brakes, VariableType.Number, LinkedPropertyDomain.WholeAtLeast1, Noun("Freno cada N rodillos", "freno cada N rodillos", false, 5),
                bed => bed.BrakeEveryRollers ?? Empty, (draft, value) => draft.Bed.BrakeEveryRollers = value == Empty ? null : (int)Math.Round(value))
            {
                Optional = true,
            },
        };

        internal static IReadOnlyList<CamaLinkedProperty> Catalogue => Rows;

        /// <summary>Every linkable property of a cama, in the order of its fields.</summary>
        public static IReadOnlyList<PropertyId> All { get; } = Rows.Select(row => row.PropertyId).ToList();

        internal static bool TryGet(PropertyId property, out CamaLinkedProperty row)
        {
            row = property.IsEmpty ? null : Rows.FirstOrDefault(candidate => candidate.PropertyId.Equals(property));
            return row != null;
        }

        private static string RollerMisfit(CamaDraftEditor draft)
        {
            if (SelectiveChoiceOffers.Refusal(VariableType.ChoiceRoller, draft.Catalog, FrameConstruction.Formed, ChoiceCodes.OfOrNull(draft.RollerId)) is { } refused)
                return refused + ".";
            return draft.RollerPitch is double pitch && pitch < draft.MinimumPitch - 1e-9
                ? "el paso de rodillos (" + CamaDraftRules.Num(pitch) + " in) es menor que el mínimo de ese rodillo (" + CamaDraftRules.Num(draft.MinimumPitch) + " in): cambia antes el paso."
                : null;
        }

        private static string PitchMisfit(CamaDraftEditor draft)
            => draft.RollerPitch is double pitch && pitch < draft.MinimumPitch - 1e-9
                ? "no puede ser menor que su rodillo: mínimo " + CamaDraftRules.Num(draft.MinimumPitch) + " in." : null;

        private static SelectiveLinkedText Noun(string title, string noun, bool feminine, int order)
            => new SelectiveLinkedText(title, (feminine ? "la " : "el ") + noun, "su " + noun, (feminine ? "una " : "un ") + noun, feminine, FirstOrder + order);
    }
}
