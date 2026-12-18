using System;
using System.Collections.Generic;
using System.Linq;
using RackCad.Application.Catalogs;
using RackCad.Application.Systems.Dynamic;
using RackCad.Application.Systems.Selective;
using RackCad.Application.VentanaRackCad;
using RackCad.Domain.RackFrames;
using RackCad.Domain.Systems.Selective;

namespace RackCad.Application.ProjectVariables
{
    /// <summary>
    /// Where a linkable field of the safety of a Dinámico lives (I-74 Lote 16, ADR-0064): the selection of its family, read and edited as the
    /// window does by hand (<see cref="RackCadSafetyEdit"/>). The posts of the rack are its fronts and one more. A field of a family the rack
    /// does not have is not there, and <see cref="Missing"/> says so; <see cref="Refusal"/> says why a value is not one the field takes.
    /// </summary>
    internal sealed record DynamicSafetyField(
        string Type, string Missing, Func<SelectiveSafetySelection, SelectivePlace, int, double> Read, Action<SelectiveSafetySelection, SelectivePlace, int, double> Put,
        Func<RackCatalog, double, string> Refusal = null)
    {
        internal SelectiveSafetySelection Of(IEnumerable<SelectiveSafetySelection> safety, RackCatalog catalog)
            => SelectiveSafetyFamilies.SelectedOfType(safety, catalog?.SafetyElements, Type);
    }

    /// <summary>
    /// The linkable fields of the safety of a Dinámico (I-74 Lote 16): the variant of the families with more than one, the sides of the botas, of
    /// the protector lateral and of the desviador, the measures and the levels of the desviador, the defense of each post and the guide of each
    /// cell. The guide and the defense have one variant in the catalog, so they have no list.
    /// </summary>
    public static class DynamicSafetyProperties
    {
        public static readonly PropertyId BotaVariant = PropertyId.Parse("dynamic.safety.botaVariante");
        public static readonly PropertyId BotaSide = PropertyId.Parse("dynamic.safety.botaLado");
        public static readonly PropertyId BotaPost = PropertyId.Parse("dynamic.safetyPost.botaLado");
        public static readonly PropertyId LateralVariant = PropertyId.Parse("dynamic.safety.lateralVariante");
        public static readonly PropertyId LateralPost = PropertyId.Parse("dynamic.safetyPost.lateralLado");
        public static readonly PropertyId DesviadorVariant = PropertyId.Parse("dynamic.safety.desviadorVariante");
        public static readonly PropertyId DesviadorSide = PropertyId.Parse("dynamic.safety.desviadorLado");
        public static readonly PropertyId DesviadorLength = PropertyId.Parse("dynamic.safety.desviadorLongitud");
        public static readonly PropertyId DesviadorFirst = PropertyId.Parse("dynamic.safety.desviadorPrimerNivel");
        public static readonly PropertyId DesviadorLevel = PropertyId.Parse("dynamic.safetyPostLevel.desviador");
        public static readonly PropertyId DefenseExit = PropertyId.Parse("dynamic.safetyPost.defensaSalida");
        public static readonly PropertyId DefenseEntrance = PropertyId.Parse("dynamic.safetyPost.defensaEntrada");
        public static readonly PropertyId Guide = PropertyId.Parse("dynamic.cell.guia");

        /// <summary>The number of the empty length of a defense, the automatic one: 0 is a post with no defense at that end.</summary>
        private const double AutomaticDefense = -1.0;

        /// <summary>The safety family of a field; null for a field that is not of the safety.</summary>
        public static string FamilyOf(PropertyId measure) => DynamicLinkedProperties.TryGetRow(SelectivePlace.BaseOf(measure), out var row) ? row.Safety?.Type : null;

        internal static IEnumerable<DynamicLinkedProperty> Rows(int order) => new[]
        {
            Variant(BotaVariant, VariableType.ChoiceBotaVariant, Botas, "Variante de la bota", order),
            Field(BotaSide, VariableType.ChoiceSide, LinkedPropertyDomain.Choice, null, Noun("Lado general de las botas", "lado general de las botas", false, order + 1),
                new DynamicSafetyField(SelectiveSafetyDefaults.BotaType, Botas,
                    (bota, at, posts) => SafetySides.Code(RackCadSafetyEdit.BootGeneral(bota)),
                    (bota, at, posts, value) => RackCadSafetyEdit.SetBootGeneral(bota, SafetySides.Of(value) ?? SafetySide.None),
                    (catalog, value) => SafetySides.Refusal(value, automatic: "el lado general no puede ser «Automático»: es el que toman los postes que van en automático."))),
            Field(BotaPost, VariableType.ChoiceSide, LinkedPropertyDomain.Choice, SelectivePlaceKind.Post, Noun("Lado de las botas", "lado de las botas", false, order + 2),
                new DynamicSafetyField(SelectiveSafetyDefaults.BotaType, Botas,
                    (bota, at, posts) => SafetySides.Code(RackCadSafetyEdit.BootOwn(bota, at.A)),
                    (bota, at, posts, value) => RackCadSafetyEdit.SetBootPost(bota, at.A, SafetySides.Of(value)),
                    (catalog, value) => SafetySides.Refusal(value))),
            Variant(LateralVariant, VariableType.ChoiceLateralVariant, Lateral, "Variante del protector lateral", order + 3),
            Field(LateralPost, VariableType.ChoiceSide, LinkedPropertyDomain.Choice, SelectivePlaceKind.Post,
                Noun("Lado del protector lateral", "lado del protector lateral", false, order + 4),
                new DynamicSafetyField(SelectiveSafetyDefaults.LateralType, Lateral,
                    (lateral, at, posts) => SafetySides.Code(RackCadSafetyEdit.LateralAt(lateral, at.A, posts, RackCadSafetySystem.Dynamic)),
                    (lateral, at, posts, value) => RackCadSafetyEdit.SetLateralPost(lateral, at.A, SafetySides.Of(value) ?? SafetySide.None, posts, RackCadSafetySystem.Dynamic),
                    (catalog, value) => SafetySides.Refusal(value, automatic: "un poste no puede ir en «Automático»: la regla de los extremos es de todos los postes a la vez."))),
            Variant(DesviadorVariant, VariableType.ChoiceDesviadorVariant, Desviador, "Variante del desviador", order + 5),
            Field(DesviadorSide, VariableType.ChoiceSide, LinkedPropertyDomain.Choice, null, Noun("Lado del desviador", "lado del desviador", false, order + 6),
                new DynamicSafetyField(SelectiveSafetyDefaults.DesviadorType, Desviador,
                    (desviador, at, posts) => SafetySides.Code(desviador.Side is SafetySide.Left or SafetySide.Right ? desviador.Side : SafetySide.Both),
                    (desviador, at, posts, value) => ByPost(desviador, posts).Side = SafetySides.Of(value) ?? SafetySide.Both,
                    (catalog, value) => SafetySides.Refusal(value, automatic: "el desviador no tiene lado «Automático».",
                        none: "el desviador no puede ir en «Ninguno»: para no llevarlo, apaga sus niveles."))),
            Field(DesviadorLength, VariableType.Length, LinkedPropertyDomain.EvenIntegerAbove8, null, Noun("Longitud del desviador", "longitud del desviador", true, order + 7),
                new DynamicSafetyField(SelectiveSafetyDefaults.DesviadorType, Desviador,
                    (desviador, at, posts) => SelectiveDesviadorPlan.Build(null, null, desviador).Longitud,
                    (desviador, at, posts, value) => ByPost(desviador, posts).DesviadorLongitud = value)),
            Field(DesviadorFirst, VariableType.Length, LinkedPropertyDomain.EvenIntegerAbove8, null,
                Noun("Primer nivel del desviador", "primer nivel del desviador", false, order + 8),
                new DynamicSafetyField(SelectiveSafetyDefaults.DesviadorType, Desviador,
                    (desviador, at, posts) => SelectiveDesviadorPlan.Build(null, null, desviador).FirstLevelHeight,
                    (desviador, at, posts, value) => ByPost(desviador, posts).DesviadorPrimerNivelAltura = value)),
            Field(DesviadorLevel, VariableType.Boolean, LinkedPropertyDomain.YesNo, SelectivePlaceKind.PostLevel, Box("Desviador", "llevar desviador", order + 9),
                new DynamicSafetyField(SelectiveSafetyDefaults.DesviadorType, Desviador,
                    (desviador, at, posts) => SelectiveYesNoProperties.Of(RackCadSafetyEdit.DesviadorOn(desviador, SelectiveDesviadorPlan.CellKey(desviador, at.A, posts - 1), at.B)),
                    (desviador, at, posts, value) => RackCadSafetyEdit.SetDesviador(ByPost(desviador, posts), at.A, at.B, SelectiveYesNoProperties.Is(value)))),
            Defense(DefenseExit, RackCadDefenseEnd.Exit, "Defensa en salida", "longitud de la defensa en salida", order + 10),
            Defense(DefenseEntrance, RackCadDefenseEnd.Entrance, "Defensa en entrada", "longitud de la defensa en entrada", order + 11),
            Field(Guide, VariableType.Boolean, LinkedPropertyDomain.YesNo, SelectivePlaceKind.DynamicCell, Box("Guía de entrada", "llevar guía de entrada", order + 12),
                new DynamicSafetyField(SelectiveSafetyDefaults.GuiaType, "el rack no tiene guía de entrada",
                    (guide, at, posts) => SelectiveYesNoProperties.Of(guide.GuiaEntradaAt(at.A, at.B)),
                    (guide, at, posts, value) => PutCell(guide.GuiaEntradaOffCells, at, SelectiveYesNoProperties.Is(value)))),
        };

        private const string Botas = "el rack no tiene botas";
        private const string Lateral = "el rack no tiene protector lateral";
        private const string Desviador = "el rack no tiene desviadores";

        private static DynamicLinkedProperty Variant(PropertyId property, VariableType type, string missing, string title, int order)
            => Field(property, type, LinkedPropertyDomain.Choice, null, new SelectiveLinkedText(title, "«" + title + "»", "su variante", "una variante", true, order),
                new DynamicSafetyField(SelectiveChoiceOffers.FamilyOf(type), missing,
                    (selection, at, posts) => ChoiceCodes.OfOrNull(selection.ElementId) ?? 0.0,
                    (selection, at, posts, value) => selection.ElementId = ChoiceCodes.TextOf(value) ?? selection.ElementId,
                    (catalog, value) => SelectiveChoiceOffers.Refusal(type, catalog, FrameConstruction.Formed, value) is { } refused ? refused + "." : null));

        // 0 takes the defense of that end away, as its box does, and the empty field is the automatic length.
        private static DynamicLinkedProperty Defense(PropertyId property, RackCadDefenseEnd end, string title, string noun, int order)
            => Field(property, VariableType.Length, LinkedPropertyDomain.NonNegative, SelectivePlaceKind.Post, Noun(title, noun, true, order),
                new DynamicSafetyField(SelectiveSafetyDefaults.DefensaType, "el rack no tiene defensas de montacargas",
                    (defense, at, posts) => RackCadSafetyEdit.DefenseAt(defense, at.A, end, posts) is { } state && state.On ? state.OwnLength ?? AutomaticDefense : 0.0,
                    (defense, at, posts, value) =>
                    {
                        if (value == 0.0) RackCadSafetyEdit.SetDefenseOn(defense, at.A, end, false);
                        else RackCadSafetyEdit.SetDefenseLength(defense, at.A, end, value == AutomaticDefense ? null : value);
                    }),
                AutomaticDefense);

        private static DynamicLinkedProperty Field(
            PropertyId property, VariableType type, LinkedPropertyDomain domain, SelectivePlaceKind? kind, SelectiveLinkedText text, DynamicSafetyField safety,
            double? automatic = null)
            => new DynamicLinkedProperty(property, type, domain, kind, text, safety, null, automatic);

        private static SelectiveLinkedText Noun(string title, string noun, bool feminine, int order)
            => new SelectiveLinkedText(title, (feminine ? "la " : "el ") + noun, "su " + noun, (feminine ? "una " : "un ") + noun, feminine, order);

        private static SelectiveLinkedText Box(string title, string action, int order)
            => new SelectiveLinkedText(title, "«" + title + "»", "su «" + action + "»", "«" + title + "»", false, order);

        // An edit of the desviador passes it first to the reading by post, keeping what it draws, as the window by hand (decision of 2026-11-26).
        private static SelectiveSafetySelection ByPost(SelectiveSafetySelection desviador, int posts)
        {
            RackCadSafetyEdit.DesviadorToPosts(desviador, posts);
            return desviador;
        }

        private static void PutCell(IList<SelectiveGridCell> off, SelectivePlace at, bool on)
        {
            var existing = off.Where(cell => cell != null && cell.Frente == at.A && cell.Level == at.B).ToList();
            if (on) foreach (var cell in existing) off.Remove(cell);
            else if (existing.Count == 0) off.Add(new SelectiveGridCell { Frente = at.A, Level = at.B });
        }
    }

    /// <summary>
    /// The options of the list «Lado de seguridad» (I-74 Lote 16; decision 5 of the Owner): one list for the botas, the protector lateral and the
    /// desviador of every system, with «Automático» as one more option. The ordinals of <see cref="SafetySide"/> are the same everywhere and only
    /// the words change by system, so the list says them together and each field says its own.
    /// </summary>
    public static class SafetySides
    {
        public const string Automatic = "SideAuto";

        private static readonly (string Text, SafetySide? Side, string Label)[] All =
        {
            (Automatic, null, "Automático"),
            ("SideNone", SafetySide.None, "Ninguno"),
            ("SideLeft", SafetySide.Left, "Izquierda o salida"),
            ("SideRight", SafetySide.Right, "Derecha, entrada o posterior"),
            ("SideBoth", SafetySide.Both, "Ambos lados"),
        };

        public static IReadOnlyList<ChoiceOption> Options { get; } = All.Select(side => new ChoiceOption(side.Text, side.Label)).ToList();

        /// <summary>The number the option of a side travels with; null is «Automático».</summary>
        internal static double Code(SafetySide? side) => ChoiceCodes.Of(All.First(option => option.Side == side).Text);

        /// <summary>The side of an option; null for «Automático», and for a text that is not one (judge it first: <see cref="Refusal"/>).</summary>
        public static SafetySide? Of(string text) => All.FirstOrDefault(option => ChoiceCodes.Same(option.Text, text)).Side;

        internal static SafetySide? Of(double value) => Of(ChoiceCodes.TextOf(value));

        /// <summary>
        /// Why a field does not take that option: it is not a side, or it is «Automático» or «Ninguno» and the field says why it does not have
        /// them; null when it takes it.
        /// </summary>
        internal static string Refusal(double value, string automatic = null, string none = null)
        {
            var text = ChoiceCodes.TextOf(value);
            if (!All.Any(option => ChoiceCodes.Same(option.Text, text))) return "no es una opción de la lista «" + VariableTypes.ListName(VariableType.ChoiceSide) + "».";
            return Of(text) is not { } side ? automatic : side == SafetySide.None ? none : null;
        }
    }
}
