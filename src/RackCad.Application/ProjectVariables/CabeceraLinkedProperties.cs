using System;
using System.Collections.Generic;
using System.Linq;
using RackCad.Application.Catalogs;
using RackCad.Application.RackFrames;
using RackCad.Application.Systems.Selective;
using RackCad.Application.VentanaRackCad;
using RackCad.Domain.RackFrames;

namespace RackCad.Application.ProjectVariables
{
    /// <summary>
    /// The list «Plantilla de cabecera suelta» (I-74 Lote 20): the templates RackCad ships, the formed ones and the structural ones. The own ones of a
    /// user are of their computer, and a variable is of the drawing: they are chosen by hand.
    /// </summary>
    public static class CabeceraTemplateOptions
    {
        private static readonly Lazy<(IReadOnlyList<ChoiceOption> Formed, IReadOnlyList<ChoiceOption> Structural)> Shipped =
            new Lazy<(IReadOnlyList<ChoiceOption>, IReadOnlyList<ChoiceOption>)>(Read);

        public static IReadOnlyList<ChoiceOption> Options => Shipped.Value.Formed.Concat(Shipped.Value.Structural).ToList();

        /// <summary>The type of the cabecera that template gives; null for a template RackCad does not ship.</summary>
        internal static FrameConstruction? ConstructionOf(string id)
            => Has(Shipped.Value.Formed, id) ? FrameConstruction.Formed : Has(Shipped.Value.Structural, id) ? FrameConstruction.StructuralBolted : null;

        /// <summary>The name of a template; its id when RackCad does not ship it.</summary>
        internal static string Label(string id) => Options.FirstOrDefault(option => ChoiceCodes.Same(option.Text, id))?.Label ?? id;

        private static bool Has(IReadOnlyList<ChoiceOption> options, string id) => options.Any(option => ChoiceCodes.Same(option.Text, id));

        private static (IReadOnlyList<ChoiceOption>, IReadOnlyList<ChoiceOption>) Read()
        {
            var formed = HeaderTemplateLibrary.Shipped().Where(t => !string.IsNullOrWhiteSpace(t.Id)).Select(t => new ChoiceOption(t.Id.Trim(), t.Name ?? t.Id)).ToList();
            try
            {
                var structural = StructuralHeaderTemplateProvider.FromBaseDirectory().Load().Where(t => !string.IsNullOrWhiteSpace(t?.Id))
                    .Select(t => new ChoiceOption(t.Id.Trim(), t.Name ?? t.Id)).ToList();
                return (formed, structural);
            }
            catch (Exception ex) when (ex is InvalidOperationException || ex is System.IO.IOException || ex is UnauthorizedAccessException)
            {
                return (formed, Array.Empty<ChoiceOption>()); // its editor says why when that type is chosen
            }
        }
    }

    /// <summary>One linkable property of a loose cabecera (I-74 Lote 20, ADR-0064 §1): how its value is read from the frame and put in the draft of its editor.</summary>
    internal sealed class CabeceraLinkedProperty : DraftLinkedProperty
    {
        internal CabeceraLinkedProperty(
            PropertyId property, VariableType type, LinkedPropertyDomain domain, SelectiveLinkedText text,
            Func<RackFrameConfiguration, double> read, Func<CabeceraDraftEditor, double, CabeceraEdit> put)
            : base(property, type, domain, text)
        {
            Read = read;
            PutIn = put;
        }

        /// <summary>The number of the frame; not a number when its two posts differ.</summary>
        internal Func<RackFrameConfiguration, double> Read { get; }

        private Func<CabeceraDraftEditor, double, CabeceraEdit> PutIn { get; }

        internal bool Optional { private get; init; }

        internal Func<CabeceraDraftEditor, string> Judge { private get; init; }

        /// <summary>Why this field is not of a structural cabecera; null when it is of both types.</summary>
        internal string OnlyFormed { get; init; }

        /// <summary>The order of what the rest depends on: the type, its template, the height, and then the post.</summary>
        internal int Order { private get; init; } = Pieces;

        /// <summary>The order of the pieces, which a frame that is generated again takes after.</summary>
        internal const int Post = 3;
        internal const int Pieces = 4;

        internal override int PutOrder => Order;

        internal override bool EmptyIsAutomatic => Optional;

        internal override double AutomaticValue => CabeceraLinkedProperties.Empty;

        internal override SelectivePlace? Place => null;

        internal override SelectivePlaceKind? ElementKind => null;

        internal override double ReadDraft(LinkedDraftEditor draft) => Read(((CabeceraDraftEditor)draft).Configuration);

        internal override void Put(LinkedDraftEditor draft, double value)
        {
            var cabecera = (CabeceraDraftEditor)draft;
            cabecera.TakePut(this, value, PutIn(cabecera, value));
        }

        internal override string Refuses(double value, RackCatalog catalog)
            => VariableType is VariableType.ChoiceHeaderType or VariableType.ChoiceCabeceraTemplate
               && SelectiveChoiceOffers.Refusal(VariableType, catalog, default, value) is { } refused ? refused + "." : null;

        internal override string Misfit(LinkedDraftEditor draft) => Judge?.Invoke((CabeceraDraftEditor)draft);

        internal override bool Judges => Judge != null;

        /// <summary>The height of a cabecera is told apart by hundredths of an inch, as its editor does.</summary>
        internal override bool Same(double now, double value)
            => PropertyId.Equals(CabeceraLinkedProperties.Height) ? CabeceraDraftEditor.SameHeight(now, value) : base.Same(now, value);
    }

    /// <summary>
    /// The catalogue of the linkable properties of a loose cabecera (I-74 Lote 20, ADR-0064 §1). There is one link per measure: one of the posts and
    /// plates is of both, and when they differ they have no common value until a variable gives it. The panels, the horizontals and the general clear
    /// are the frame itself, and they are edited by hand.
    /// </summary>
    public static class CabeceraLinkedProperties
    {
        public static readonly PropertyId Type = PropertyId.Parse("cabecera.type");
        public static readonly PropertyId Template = PropertyId.Parse("cabecera.template");
        public static readonly PropertyId Post = PropertyId.Parse("cabecera.post");
        public static readonly PropertyId Height = PropertyId.Parse("cabecera.height");
        public static readonly PropertyId Depth = PropertyId.Parse("cabecera.depth");
        public static readonly PropertyId PostPeralte = PropertyId.Parse("cabecera.postPeralte");
        public static readonly PropertyId Reinforced = PropertyId.Parse("cabecera.reinforced");
        public static readonly PropertyId ReinforcementPost = PropertyId.Parse("cabecera.reinforcementPost");
        public static readonly PropertyId ReinforcementHeight = PropertyId.Parse("cabecera.reinforcementHeight");
        public static readonly PropertyId Plate = PropertyId.Parse("cabecera.plate");
        public static readonly PropertyId PlatePeralte = PropertyId.Parse("cabecera.platePeralte");
        public static readonly PropertyId CelosiaStart = PropertyId.Parse("cabecera.celosiaStart");
        public static readonly PropertyId DiagonalStart = PropertyId.Parse("cabecera.diagonalStart");
        public static readonly PropertyId DiagonalEnd = PropertyId.Parse("cabecera.diagonalEnd");

        /// <summary>The number of an empty field: the peralte of the profile, the plate that follows the post.</summary>
        internal const double Empty = 0.0;

        private const int FirstOrder = 5000;

        private static readonly PostSide[] Both = { PostSide.Left, PostSide.Right };

        private static readonly IReadOnlyList<CabeceraLinkedProperty> Rows = new[]
        {
            new CabeceraLinkedProperty(Type, VariableType.ChoiceHeaderType, LinkedPropertyDomain.Choice, Noun("Tipo de cabecera", "tipo de cabecera", false, 0),
                frame => HeaderTypes.Of(frame.Construction), (draft, value) => draft.TakeConstruction(HeaderTypes.Of(value) ?? draft.Construction))
            {
                Order = 0,
            },
            new CabeceraLinkedProperty(Template, VariableType.ChoiceCabeceraTemplate, LinkedPropertyDomain.Choice, Noun("Plantilla", "plantilla de la cabecera", true, 1),
                frame => Code(CabeceraDraftEditor.BaselineTemplateOf(frame)), (draft, value) => draft.TakeTemplate(ChoiceCodes.TextOf(value)))
            {
                Order = 1,
            },
            new CabeceraLinkedProperty(Post, VariableType.ChoicePost, LinkedPropertyDomain.Choice, Noun("Poste", "poste", false, 2),
                frame => OfPosts(frame, post => Code(post.PostCatalogId)), (draft, value) => draft.SetPostProfile(ChoiceCodes.TextOf(value)))
            {
                Order = CabeceraLinkedProperty.Post,
                OnlyFormed = "su poste se elige a mano, porque de él sale el peralte",
                Judge = draft => Formed(draft, VariableType.ChoicePost, Post),
            },
            new CabeceraLinkedProperty(Height, VariableType.Length, LinkedPropertyDomain.Positive, Noun("Alto", "alto de la cabecera", false, 3),
                CabeceraDraftEditor.HeightOf, (draft, value) => draft.TakeHeight(value))
            {
                Order = 2,
            },
            new CabeceraLinkedProperty(Depth, VariableType.Length, LinkedPropertyDomain.Positive, Noun("Profundidad", "profundidad de la cabecera", true, 4),
                frame => frame.Depth, (draft, value) => draft.SetDepth(value)),
            new CabeceraLinkedProperty(PostPeralte, VariableType.Length, LinkedPropertyDomain.Positive, Noun("Peralte del poste", "peralte del poste", false, 5),
                frame => frame.PostPeralte > 0.0 ? frame.PostPeralte : Empty, (draft, value) => draft.SetPostPeralte(OrEmpty(value)))
            {
                Optional = true,
                OnlyFormed = "el peralte lo da el poste elegido",
            },
            new CabeceraLinkedProperty(Reinforced, VariableType.Boolean, LinkedPropertyDomain.YesNo, Noun("Poste reforzado", "refuerzo del poste", false, 6),
                frame => OfPosts(frame, post => post.HasReinforcement ? VariableTypes.Yes : VariableTypes.No),
                (draft, value) => draft.SetSideReinforced(Both, value == VariableTypes.Yes)),
            new CabeceraLinkedProperty(ReinforcementPost, VariableType.ChoicePost, LinkedPropertyDomain.Choice, Noun("Tipo de refuerzo", "tipo de refuerzo", false, 7),
                frame => OfPosts(frame, post => Code(post.ReinforcementCatalogId)), (draft, value) => draft.SetSideReinforcementType(Both, ChoiceCodes.TextOf(value)))
            {
                OnlyFormed = "su refuerzo es un poste estructural, y se elige a mano",
                Judge = draft => Formed(draft, VariableType.ChoicePost, ReinforcementPost),
            },
            new CabeceraLinkedProperty(ReinforcementHeight, VariableType.Length, LinkedPropertyDomain.NonNegative, Noun("Altura del refuerzo", "altura del refuerzo", true, 8),
                frame => OfPosts(frame, post => post.ReinforcementHeight), (draft, value) => draft.SetSideReinforcementHeight(Both, value)),
            new CabeceraLinkedProperty(Plate, VariableType.ChoiceBasePlate, LinkedPropertyDomain.Choice, Noun("Placa base", "placa base", true, 9),
                frame => OfPlates(frame, plate => Code(plate.PlateCatalogId)), (draft, value) => draft.SetSidePlate(Both, ChoiceCodes.TextOf(value)))
            {
                Judge = draft => SelectiveChoiceOffers.Refusal(
                    VariableType.ChoiceBasePlate, draft.Catalog, draft.Construction, OfPlates(draft.Configuration, plate => Code(plate.PlateCatalogId))) is { } refused ? refused + "." : null,
            },
            new CabeceraLinkedProperty(PlatePeralte, VariableType.Length, LinkedPropertyDomain.Positive, Noun("Peralte de la placa", "peralte de la placa", false, 10),
                frame => OfPlates(frame, plate => plate.PeralteOverride ?? Empty), (draft, value) => draft.SetSidePlatePeralte(Both, OrEmpty(value)))
            {
                Optional = true,
                OnlyFormed = "el peralte de su placa base sale del poste",
            },
            Troqueles(CelosiaStart, LinkedPropertyDomain.WholeAtLeast1, "Inicio de la celosía (troquel)", "inicio de la celosía", false, 11,
                frame => frame.CelosiaStartTroquel, (draft, value) => draft.SetCelosiaStart(value)),
            Troqueles(DiagonalStart, LinkedPropertyDomain.WholeAtLeast0, "Separación de la diagonal abajo (troqueles)", "separación de la diagonal abajo", true, 12,
                frame => frame.DiagonalStartOffsetTroqueles, (draft, value) => draft.SetDiagonalStartOffset(value)),
            Troqueles(DiagonalEnd, LinkedPropertyDomain.WholeAtLeast0, "Separación de la diagonal arriba (troqueles)", "separación de la diagonal arriba", true, 13,
                frame => frame.DiagonalEndOffsetTroqueles, (draft, value) => draft.SetDiagonalEndOffset(value)),
        };

        internal static IReadOnlyList<CabeceraLinkedProperty> Catalogue => Rows;

        /// <summary>Every linkable property of a cabecera, in the order of its fields.</summary>
        public static IReadOnlyList<PropertyId> All { get; } = Rows.Select(row => row.PropertyId).ToList();

        internal static bool TryGet(PropertyId property, out CabeceraLinkedProperty row)
        {
            row = property.IsEmpty ? null : Rows.FirstOrDefault(candidate => candidate.PropertyId.Equals(property));
            return row != null;
        }

        /// <summary>Whether a cabecera of that type has the field.</summary>
        public static bool IsOf(FrameConstruction construction, PropertyId property)
            => TryGet(property, out var row) && (row.OnlyFormed == null || construction != FrameConstruction.StructuralBolted);

        /// <summary>
        /// Why a cabecera of that type does not take the links it has: a structural one gives by itself what some of the formed one are
        /// (<see cref="SelectiveFormedOnlyBinding"/>, the rule of the racks). Null when it takes them all.
        /// </summary>
        internal static string StructuralRefusal(FrameConstruction construction, Func<PropertyId, bool> linked)
            => construction != FrameConstruction.StructuralBolted ? null
                : Rows.FirstOrDefault(row => row.OnlyFormed != null && linked(row.PropertyId)) is { } first
                    ? first.Text.Title + ": " + (first.Text.Feminine ? "está vinculada" : "está vinculado") + " y la cabecera es estructural: en ella " + first.OnlyFormed + ". Desvincula ese campo."
                    : null;

        private static CabeceraLinkedProperty Troqueles(PropertyId property, LinkedPropertyDomain domain, string title, string noun, bool feminine, int order,
            Func<RackFrameConfiguration, double> read, Func<CabeceraDraftEditor, int, CabeceraEdit> put)
            => new CabeceraLinkedProperty(property, VariableType.Number, domain, Noun(title, noun, feminine, order), read, (draft, value) => put(draft, (int)Math.Round(value)))
            {
                OnlyFormed = "la celosía no va por troqueles",
            };

        private static double Code(string text) => ChoiceCodes.OfOrNull(text) ?? double.NaN;

        private static double? OrEmpty(double value) => value == Empty ? null : value;

        private static double OfPosts(RackFrameConfiguration frame, Func<PostAssembly, double> read) => Common(frame.LeftPost, frame.RightPost, read);

        private static double OfPlates(RackFrameConfiguration frame, Func<BasePlatePlacement, double> read) => Common(frame.LeftBasePlate, frame.RightBasePlate, read);

        private static double Common<T>(T left, T right, Func<T, double> read)
            where T : class
            => left != null && right != null && read(left) is var value && value.Equals(read(right)) ? value : double.NaN;

        // A structural one does not have these fields, and says it otherwise (StructuralRefusal).
        private static string Formed(CabeceraDraftEditor draft, VariableType type, PropertyId property)
            => !draft.IsStructural && TryGet(property, out var row) && SelectiveChoiceOffers.Refusal(type, draft.Catalog, FrameConstruction.Formed, row.Read(draft.Configuration)) is { } refused
                ? refused + "." : null;

        private static SelectiveLinkedText Noun(string title, string noun, bool feminine, int order)
            => new SelectiveLinkedText(title, (feminine ? "la " : "el ") + noun, "su " + noun, (feminine ? "una " : "un ") + noun, feminine, FirstOrder + order);
    }
}
