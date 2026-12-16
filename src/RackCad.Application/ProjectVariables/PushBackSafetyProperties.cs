using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using RackCad.Application.Catalogs;
using RackCad.Application.Systems.Dynamic;
using RackCad.Application.Systems.Selective;
using RackCad.Application.VentanaRackCad;
using RackCad.Domain.RackFrames;
using RackCad.Domain.Systems.PushBack;
using RackCad.Domain.Systems.Selective;

namespace RackCad.Application.ProjectVariables
{
    /// <summary>
    /// The linkable fields of the safety of a Push Back (I-74 Lote 17, ADR-0064): the botas and the defense of each side, the protector lateral and
    /// the desviador of the rack, read and written as its window does by hand (<see cref="PushBackSafetyEdit"/>). A variable changes the variant, the
    /// side or the measure of a family chosen by hand; it never puts one in the rack nor takes it away. The defense has one variant in the catalog,
    /// so it has no list.
    /// </summary>
    public static class PushBackSafetyProperties
    {
        public static readonly PropertyId BotaVariant = PropertyId.Parse("pushback.side.botaVariante");
        public static readonly PropertyId BotaGeneral = PropertyId.Parse("pushback.side.botaLado");
        public static readonly PropertyId BotaPost = PropertyId.Parse("pushback.sidePost.botaLado");
        public static readonly PropertyId Defense = PropertyId.Parse("pushback.sidePost.defensa");
        public static readonly PropertyId DefenseRear = PropertyId.Parse("pushback.safetyPost.defensaPosterior");
        public static readonly PropertyId LateralVariant = PropertyId.Parse("pushback.safety.lateralVariante");
        public static readonly PropertyId LateralPost = PropertyId.Parse("pushback.safetyPost.lateralLado");
        public static readonly PropertyId DesviadorVariant = PropertyId.Parse("pushback.safety.desviadorVariante");
        public static readonly PropertyId DesviadorLength = PropertyId.Parse("pushback.safety.desviadorLongitud");
        public static readonly PropertyId DesviadorFirst = PropertyId.Parse("pushback.safety.desviadorPrimerNivel");
        public static readonly PropertyId DesviadorLevel = PropertyId.Parse("pushback.safetyPostLevel.desviador");

        /// <summary>The number of the empty length of a defense, the automatic one: 0 is a post with no defense at that end.</summary>
        private const double AutomaticDefense = -1.0;

        private const string NoBotas = "ese lado no lleva botas";
        private const string NoDefense = "el rack no tiene defensas de montacargas";
        private const string NoLateral = "el rack no tiene protector lateral";
        private const string NoDesviador = "el rack no tiene desviadores";

        /// <summary>The safety family of a field; null for a field that is not of the safety.</summary>
        public static string FamilyOf(PropertyId measure)
        {
            var field = SelectivePlace.BaseOf(measure);
            return new[] { BotaVariant, BotaGeneral, BotaPost }.Contains(field) ? SelectiveSafetyDefaults.BotaType
                : new[] { Defense, DefenseRear }.Contains(field) ? SelectiveSafetyDefaults.DefensaType
                : new[] { LateralVariant, LateralPost }.Contains(field) ? SelectiveSafetyDefaults.LateralType
                : new[] { DesviadorVariant, DesviadorLength, DesviadorFirst, DesviadorLevel }.Contains(field) ? SelectiveSafetyDefaults.DesviadorType : null;
        }

        internal static IEnumerable<PushBackField> Fields(int order) => new[]
        {
            new PushBackField(BotaVariant, VariableType.ChoiceBotaVariant, LinkedPropertyDomain.Choice, SelectivePlaceKind.Side, List("Tipo de bota", "tipo de bota", order),
                (draft, at) => PushBackLinkedProperties.CodeOf(Boots(draft, at).PieceId),
                (draft, at, value) => WriteSafety(draft, copy => PushBackSafetyEdit.SetBootPiece(copy, draft.Catalog, Side(at), ChoiceCodes.TextOf(value))))
            {
                PutOrder = PushBackLinkedProperties.Order.Piece,
                Has = HasBoots,
                Missing = NoBotas,
                Refuses = Variant(VariableType.ChoiceBotaVariant),
            },
            new PushBackField(BotaGeneral, VariableType.ChoiceSide, LinkedPropertyDomain.Choice, SelectivePlaceKind.Side,
                PushBackLinkedProperties.Noun("Ubicación general de las botas", "ubicación general de las botas", true, order + 1),
                (draft, at) => Boots(draft, at) is var boots && boots.Explicit ? SafetySides.Code(BootPlacements.To(boots.Placement)) : SafetySides.Code(null),
                (draft, at, value) => WriteSafety(draft, copy => PushBackSafetyEdit.WriteBoots(copy, draft.Catalog, Side(at), boots =>
                {
                    // «Automático» is the side with no choice of its own: the aisle of that side, as in a rack nobody touched.
                    var side = SafetySides.Of(value);
                    boots.Explicit = side.HasValue;
                    if (side.HasValue) boots.Placement = BootPlacements.From(side.Value);
                })))
            {
                Has = HasBoots,
                Missing = NoBotas,
                Refuses = (catalog, value) => SafetySides.Refusal(value),
            },
            new PushBackField(BotaPost, VariableType.ChoiceSide, LinkedPropertyDomain.Choice, SelectivePlaceKind.SidePost,
                PushBackLinkedProperties.Noun("Ubicación de las botas", "ubicación de las botas", true, order + 2),
                (draft, at) => SafetySides.Code(Boots(draft, at).OwnAt(at.B) is { } own ? BootPlacements.To(own) : null),
                (draft, at, value) => WriteSafety(draft, copy => PushBackSafetyEdit.SetBootPost(copy, draft.Catalog, Side(at), at.B,
                    SafetySides.Of(value) is { } side ? BootPlacements.From(side) : null)))
            {
                Has = HasBoots,
                Missing = NoBotas,
                Refuses = (catalog, value) => SafetySides.Refusal(value),
            },
            Length(Defense, SelectivePlaceKind.SidePost, "Defensa de montacargas", "longitud de la defensa de montacargas", order + 3,
                at => Side(at), at => at.B, at => Side(at) == PushBackSide.B),
            // The rear end is an end of its own only in a rack of one way: in one of two, it is the aisle of side B.
            Length(DefenseRear, SelectivePlaceKind.Post, "Defensa de montacargas en posterior", "longitud de la defensa de montacargas en posterior", order + 4,
                at => PushBackSide.A, at => at.A, at => true) with { Has = (draft, at) => !draft.IsTwoSided && HasDefense(draft), Missing = "el rack no tiene defensa en el extremo posterior" },
            OfFamily(SelectiveSafetyDefaults.LateralType, LateralVariant, VariableType.ChoiceLateralVariant, LinkedPropertyDomain.Choice, null,
                List("Variante del protector lateral", "variante del protector lateral", order + 5, true), NoLateral,
                (draft, lateral, at) => PushBackLinkedProperties.CodeOf(lateral.ElementId),
                (draft, at, value) => PutVariant(draft, SelectiveSafetyDefaults.LateralType, value))
                with { PutOrder = PushBackLinkedProperties.Order.Piece, Refuses = Variant(VariableType.ChoiceLateralVariant) },
            OfFamily(SelectiveSafetyDefaults.LateralType, LateralPost, VariableType.ChoiceSide, LinkedPropertyDomain.Choice, SelectivePlaceKind.Post,
                PushBackLinkedProperties.Noun("Lado del protector lateral", "lado del protector lateral", false, order + 6), NoLateral,
                (draft, lateral, at) => SafetySides.Code(DynamicLateralGuardPlan.SideAt(lateral, at.A, draft.SafetyPostCount)),
                (draft, at, value) => PushBackSafetyEdit.SetLateralPost(draft.State.SafetySelections, draft.Catalog, at.A, SafetySides.Of(value) ?? SafetySide.None, draft.SafetyPostCount))
                with
                {
                    Refuses = (catalog, value) => SafetySides.Refusal(value,
                        automatic: "un poste no puede ir en «Automático»: la regla de los extremos es de todos los postes a la vez."),
                },
            OfFamily(SelectiveSafetyDefaults.DesviadorType, DesviadorVariant, VariableType.ChoiceDesviadorVariant, LinkedPropertyDomain.Choice, null,
                List("Variante del desviador", "variante del desviador", order + 7, true), NoDesviador,
                (draft, desviador, at) => PushBackLinkedProperties.CodeOf(desviador.ElementId),
                (draft, at, value) => PutVariant(draft, SelectiveSafetyDefaults.DesviadorType, value))
                with { PutOrder = PushBackLinkedProperties.Order.Piece, Refuses = Variant(VariableType.ChoiceDesviadorVariant) },
            OfFamily(SelectiveSafetyDefaults.DesviadorType, DesviadorLength, VariableType.Length, LinkedPropertyDomain.EvenIntegerAbove8, null,
                PushBackLinkedProperties.Noun("Longitud del desviador", "longitud del desviador", true, order + 8), NoDesviador,
                (draft, desviador, at) => SelectiveDesviadorPlan.Build(null, null, desviador).Longitud,
                (draft, at, value) => PutMeasure(draft, desviador => desviador.DesviadorLongitud = value)),
            OfFamily(SelectiveSafetyDefaults.DesviadorType, DesviadorFirst, VariableType.Length, LinkedPropertyDomain.EvenIntegerAbove8, null,
                PushBackLinkedProperties.Noun("Primer nivel del desviador", "primer nivel del desviador", false, order + 9), NoDesviador,
                (draft, desviador, at) => SelectiveDesviadorPlan.Build(null, null, desviador).FirstLevelHeight,
                (draft, at, value) => PutMeasure(draft, desviador => desviador.DesviadorPrimerNivelAltura = value)),
            OfFamily(SelectiveSafetyDefaults.DesviadorType, DesviadorLevel, VariableType.Boolean, LinkedPropertyDomain.YesNo, SelectivePlaceKind.PostLevel,
                PushBackLinkedProperties.Box("Desviador", "llevar desviador", order + 10), NoDesviador,
                (draft, desviador, at) => PushBackLinkedProperties.YesNo(RackCadSafetyEdit.DesviadorOn(desviador, at.A, at.B)),
                (draft, at, value) => PushBackSafetyEdit.SetDesviador(draft.State.SafetySelections, draft.Catalog, draft.LinkedDesviadorLevels(), at.A, at.B, PushBackLinkedProperties.Is(value))),
        };

        private static PushBackSide Side(SelectivePlace at) => PushBackLinkedProperties.SideOf(at);

        // The name of a list has no «automático»: the field is the list itself.
        private static SelectiveLinkedText List(string title, string noun, int order, bool feminine = false) => PushBackLinkedProperties.Noun(title, noun, feminine, order);

        private static Func<RackCatalog, double, string> Variant(VariableType type)
            => (catalog, value) => PushBackLinkedProperties.Sentence(SelectiveChoiceOffers.Refusal(type, catalog, FrameConstruction.Formed, value));

        // ------------------------------------------------------------------ the botas and the defense, by side

        private static PushBackBootSideDraft Boots(PushBackDraftEditor draft, SelectivePlace at) => PushBackSafetyEdit.BootSide(draft.LinkedSafety(), draft.Catalog, Side(at));

        private static bool HasBoots(PushBackDraftEditor draft, SelectivePlace at) => !Boots(draft, at).IsNone;

        private static bool HasDefense(PushBackDraftEditor draft) => PushBackSafetyEdit.DefenseHoldsPosts(draft.LinkedSafety(), draft.Catalog);

        private static void WriteSafety(PushBackDraftEditor draft, Action<PushBackSafetyCopy> gesture)
        {
            var copy = draft.LinkedSafety();
            gesture(copy);
            draft.ReplaceSafety(copy);
        }

        // 0 takes the defense of that end away, as its box does, and the empty field is the automatic length.
        private static PushBackField Length(
            PropertyId property, SelectivePlaceKind kind, string title, string noun, int order, Func<SelectivePlace, PushBackSide> side, Func<SelectivePlace, int> post,
            Func<SelectivePlace, bool> farEnd)
            => new PushBackField(property, VariableType.Length, LinkedPropertyDomain.NonNegative, kind, PushBackLinkedProperties.Noun(title, noun, true, order),
                (draft, at) =>
                {
                    var record = PushBackSafetyEdit.DefenseSide(draft.LinkedSafety(), draft.Catalog, side(at)).Posts.FirstOrDefault(own => own.PostIndex == post(at));
                    return record == null || (farEnd(at) ? record.EntranceAuto : record.ExitAuto) ? AutomaticDefense : farEnd(at) ? record.EntranceLength : record.ExitLength;
                },
                (draft, at, value) => WriteSafety(draft, copy =>
                {
                    if (value == 0.0) PushBackSafetyEdit.SetDefenseOn(copy, draft.Catalog, side(at), post(at), farEnd(at), false);
                    else PushBackSafetyEdit.SetDefenseLength(copy, draft.Catalog, side(at), post(at), farEnd(at), value == AutomaticDefense ? null : AsWritten(value));
                }))
            {
                Automatic = AutomaticDefense,
                Has = (draft, at) => HasDefense(draft),
                Missing = NoDefense,
                Equal = (now, value) => now == AsWritten(value),
            };

        // The grid of the defense writes its lengths with two decimals, the ones of the other posts too: a link gives the number that stays there.
        private static double AsWritten(double value)
            => value <= 0.0 ? value : double.Parse(value.ToString("0.##", CultureInfo.InvariantCulture), CultureInfo.InvariantCulture);

        // ------------------------------------------------------------------ the protector lateral and the desviador, of the rack

        private static PushBackField OfFamily(
            string family, PropertyId property, VariableType type, LinkedPropertyDomain domain, SelectivePlaceKind? kind, SelectiveLinkedText text, string missing,
            Func<PushBackDraftEditor, SelectiveSafetySelection, SelectivePlace, double> read, Action<PushBackDraftEditor, SelectivePlace, double> put)
        {
            SelectiveSafetySelection Of(PushBackDraftEditor draft) => PushBackSafetyEdit.Of(draft.State.SafetySelections, draft.Catalog, family);
            return new PushBackField(property, type, domain, kind, text, (draft, at) => Of(draft) is { } selection ? read(draft, selection, at) : double.NaN, put)
            {
                Has = (draft, at) => Of(draft) != null,
                Missing = missing,
            };
        }

        private static void PutVariant(PushBackDraftEditor draft, string family, double value)
            => PushBackSafetyEdit.SetVariant(draft.State.SafetySelections, draft.Catalog, family, ChoiceCodes.TextOf(value), draft.SafetyPostCount, draft.LinkedDesviadorLevels());

        private static void PutMeasure(PushBackDraftEditor draft, Action<SelectiveSafetySelection> measure)
            => PushBackSafetyEdit.SetDesviadorMeasure(draft.State.SafetySelections, draft.Catalog, draft.LinkedDesviadorLevels(), measure);
    }
}
