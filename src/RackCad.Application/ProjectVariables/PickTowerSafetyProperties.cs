using System;
using System.Collections.Generic;
using System.Linq;
using RackCad.Application.Catalogs;
using RackCad.Application.Systems.PickTower;
using RackCad.Application.Systems.Selective;
using RackCad.Application.VentanaRackCad;
using RackCad.Domain.RackFrames;
using RackCad.Domain.Systems.PickTower;
using RackCad.Domain.Systems.Selective;

namespace RackCad.Application.ProjectVariables
{
    /// <summary>
    /// Where a linkable field of the safety of a picking tower lives (I-79 Lote 10): the selection of its family, read and edited as the page does by
    /// hand. A tower is never changed in place, so <see cref="Put"/> works on a copy of its safety. A field of a family the tower does not have is not
    /// there, and <see cref="Missing"/> says so; <see cref="Refusal"/> says why a value is not one the field takes.
    /// </summary>
    internal sealed record PickTowerSafetyField(
        string Type, string Missing, Func<SelectiveSafetySelection, PickTowerRack, SelectivePlace, double> Read,
        Action<SelectiveSafetySelection, PickTowerRack, SelectivePlace, double> Put, Func<RackCatalog, double, string> Refusal = null)
    {
        internal SelectiveSafetySelection Of(PickTowerRack rack, RackCatalog catalog) => Of(rack.Safety, catalog);

        private SelectiveSafetySelection Of(IEnumerable<SelectiveSafetySelection> safety, RackCatalog catalog)
            => SelectiveSafetyFamilies.SelectedOfType(safety, catalog?.SafetyElements, Type);

        /// <summary>The tower with that value; the same one when it has not the family.</summary>
        internal PickTowerRack PutIn(PickTowerRack rack, SelectivePlace at, double value, RackCatalog catalog)
        {
            if (Of(rack, catalog) == null) return rack;
            var copies = rack.Safety.Where(selection => selection != null).Select(selection => selection.DeepCopy()).ToList();
            Put(Of(copies, catalog), rack, at, value);
            return rack with { Safety = copies };
        }
    }

    /// <summary>
    /// The linkable fields of the safety of a picking tower (I-79 Lote 10, after I-74 Lote 16): the ones of a Dinámico, whose exit is side A and whose
    /// entrance is side B, with the rules of the tower (<see cref="PickTowerSafetyRules"/>). A post is a line of posts, and a level counts from the
    /// floor. The guide and the defense have one variant in the catalog, so they have no list.
    /// </summary>
    public static class PickTowerSafetyProperties
    {
        public static readonly PropertyId BotaVariant = PropertyId.Parse("picktower.safety.botaVariante");
        public static readonly PropertyId BotaSide = PropertyId.Parse("picktower.safety.botaLado");
        public static readonly PropertyId BotaPost = PropertyId.Parse("picktower.safetyPost.botaLado");
        public static readonly PropertyId LateralVariant = PropertyId.Parse("picktower.safety.lateralVariante");
        public static readonly PropertyId LateralPost = PropertyId.Parse("picktower.safetyPost.lateralLado");
        public static readonly PropertyId DesviadorVariant = PropertyId.Parse("picktower.safety.desviadorVariante");
        public static readonly PropertyId DesviadorSide = PropertyId.Parse("picktower.safety.desviadorLado");
        public static readonly PropertyId DesviadorLength = PropertyId.Parse("picktower.safety.desviadorLongitud");
        public static readonly PropertyId DesviadorFirst = PropertyId.Parse("picktower.safety.desviadorPrimerNivel");

        /// <summary>The deflector of a level at a line of posts; its place is <see cref="SelectivePlace.TowerPostLevel"/>.</summary>
        public static readonly PropertyId DesviadorLevel = PropertyId.Parse("picktower.safetyPostLevel.desviador");

        /// <summary>The defense of a line of posts at side A; its place is <see cref="SelectivePlace.Post"/>.</summary>
        public static readonly PropertyId DefenseA = PropertyId.Parse("picktower.safetyPost.defensaA");
        public static readonly PropertyId DefenseB = PropertyId.Parse("picktower.safetyPost.defensaB");

        /// <summary>The entrance guide of a front and a level; its place is <see cref="SelectivePlace.TowerBed"/>.</summary>
        public static readonly PropertyId Guide = PropertyId.Parse("picktower.cell.guia");

        /// <summary>The number of the empty length of a defense, the automatic one: 0 is a post with no defense at that side.</summary>
        private const double AutomaticDefense = -1.0;

        private const string Botas = "la torre no tiene botas";
        private const string Lateral = "la torre no tiene protector lateral";
        private const string Desviador = "la torre no tiene desviadores";

        /// <summary>The safety family of a field; null for a field that is not of the safety.</summary>
        public static string FamilyOf(PropertyId measure)
            => PickTowerLinkedProperties.TryGetRow(SelectivePlace.BaseOf(measure), out var row) ? row.Safety?.Type : null;

        internal static IEnumerable<PickTowerLinkedProperty> Rows(int order) => new[]
        {
            Variant(BotaVariant, VariableType.ChoiceBotaVariant, Botas, "Variante de la bota", order),
            Field(BotaSide, VariableType.ChoiceSide, LinkedPropertyDomain.Choice, null, Noun("Lado general de las botas", "lado general de las botas", false, order + 1),
                new PickTowerSafetyField(SelectiveSafetyDefaults.BotaType, Botas,
                    (bota, rack, at) => SafetySides.Code(RackCadSafetyEdit.BootGeneral(bota)),
                    (bota, rack, at, value) => RackCadSafetyEdit.SetBootGeneral(bota, SafetySides.Of(value) ?? SafetySide.None),
                    (catalog, value) => SafetySides.Refusal(value, automatic: "el lado general no puede ser «Automático»: es el que toman los postes que van en automático."))),
            Field(BotaPost, VariableType.ChoiceSide, LinkedPropertyDomain.Choice, SelectivePlaceKind.Post, Noun("Lado de las botas", "lado de las botas", false, order + 2),
                new PickTowerSafetyField(SelectiveSafetyDefaults.BotaType, Botas,
                    (bota, rack, at) => SafetySides.Code(RackCadSafetyEdit.BootOwn(bota, at.A)),
                    (bota, rack, at, value) => RackCadSafetyEdit.SetBootPost(bota, at.A, SafetySides.Of(value)),
                    (catalog, value) => SafetySides.Refusal(value))),
            Variant(LateralVariant, VariableType.ChoiceLateralVariant, Lateral, "Variante del protector lateral", order + 3),
            Field(LateralPost, VariableType.ChoiceSide, LinkedPropertyDomain.Choice, SelectivePlaceKind.Post,
                Noun("Lado del protector lateral", "lado del protector lateral", false, order + 4),
                new PickTowerSafetyField(SelectiveSafetyDefaults.LateralType, Lateral,
                    (lateral, rack, at) => SafetySides.Code(PickTowerSafetyRules.GuardOf(lateral, rack, at.A)),
                    (lateral, rack, at, value) => PickTowerSafetyRules.SetGuard(lateral, rack, at.A, SafetySides.Of(value) ?? SafetySide.None),
                    (catalog, value) => SafetySides.Refusal(value, automatic: "un poste no puede ir en «Automático»: la regla de los extremos es de todos los postes a la vez."))),
            Variant(DesviadorVariant, VariableType.ChoiceDesviadorVariant, Desviador, "Variante del desviador", order + 5),
            Field(DesviadorSide, VariableType.ChoiceSide, LinkedPropertyDomain.Choice, null, Noun("Lado del desviador", "lado del desviador", false, order + 6),
                new PickTowerSafetyField(SelectiveSafetyDefaults.DesviadorType, Desviador,
                    (desviador, rack, at) => SafetySides.Code(desviador.Side is SafetySide.Left or SafetySide.Right ? desviador.Side : SafetySide.Both),
                    (desviador, rack, at, value) => desviador.Side = SafetySides.Of(value) ?? SafetySide.Both,
                    (catalog, value) => SafetySides.Refusal(value, automatic: "el desviador no tiene lado «Automático».",
                        none: "el desviador no puede ir en «Ninguno»: para no llevarlo, apaga sus niveles."))),
            Field(DesviadorLength, VariableType.Length, LinkedPropertyDomain.EvenIntegerAbove8, null, Noun("Longitud del desviador", "longitud del desviador", true, order + 7),
                new PickTowerSafetyField(SelectiveSafetyDefaults.DesviadorType, Desviador,
                    (desviador, rack, at) => SelectiveDesviadorPlan.Build(null, null, desviador).Longitud,
                    (desviador, rack, at, value) => desviador.DesviadorLongitud = value)),
            Field(DesviadorFirst, VariableType.Length, LinkedPropertyDomain.EvenIntegerAbove8, null, Noun("Primer nivel del desviador", "primer nivel del desviador", false, order + 8),
                new PickTowerSafetyField(SelectiveSafetyDefaults.DesviadorType, Desviador,
                    (desviador, rack, at) => SelectiveDesviadorPlan.Build(null, null, desviador).FirstLevelHeight,
                    (desviador, rack, at, value) => desviador.DesviadorPrimerNivelAltura = value)),
            Field(DesviadorLevel, VariableType.Boolean, LinkedPropertyDomain.YesNo, SelectivePlaceKind.TowerPostLevel, Box("Desviador", "llevar desviador", order + 9),
                new PickTowerSafetyField(SelectiveSafetyDefaults.DesviadorType, Desviador,
                    (desviador, rack, at) => SelectiveYesNoProperties.Of(RackCadSafetyEdit.DesviadorOn(desviador, at.A, at.B)),
                    (desviador, rack, at, value) => RackCadSafetyEdit.SetDesviador(desviador, at.A, at.B, SelectiveYesNoProperties.Is(value)))),
            Defense(DefenseA, RackCadDefenseEnd.Exit, "Defensa en el lado A", "longitud de la defensa en el lado A", order + 10),
            Defense(DefenseB, RackCadDefenseEnd.Entrance, "Defensa en el lado B", "longitud de la defensa en el lado B", order + 11),
            Field(Guide, VariableType.Boolean, LinkedPropertyDomain.YesNo, SelectivePlaceKind.TowerBed, Box("Guía de entrada", "llevar guía de entrada", order + 12),
                new PickTowerSafetyField(SelectiveSafetyDefaults.GuiaType, "la torre no tiene guía de entrada",
                    (guide, rack, at) => SelectiveYesNoProperties.Of(guide.GuiaEntradaAt(at.A, at.B)),
                    (guide, rack, at, value) => PickTowerSafetyRules.SetGuide(guide, new[] { (at.A + 1, at.B) }, SelectiveYesNoProperties.Is(value)))),
        };

        private static PickTowerLinkedProperty Variant(PropertyId property, VariableType type, string missing, string title, int order)
            => Field(property, type, LinkedPropertyDomain.Choice, null, new SelectiveLinkedText(title, "«" + title + "»", "su variante", "una variante", true, order),
                new PickTowerSafetyField(SelectiveChoiceOffers.FamilyOf(type), missing,
                    (selection, rack, at) => ChoiceCodes.OfOrNull(selection.ElementId) ?? 0.0,
                    (selection, rack, at, value) => selection.ElementId = ChoiceCodes.TextOf(value) ?? selection.ElementId,
                    (catalog, value) => SelectiveChoiceOffers.Refusal(type, catalog, FrameConstruction.Formed, value) is { } refused ? refused + "." : null));

        // 0 takes the defense of that side away, as its box does, and the empty field is the automatic length.
        private static PickTowerLinkedProperty Defense(PropertyId property, RackCadDefenseEnd end, string title, string noun, int order)
            => Field(property, VariableType.Length, LinkedPropertyDomain.NonNegative, SelectivePlaceKind.Post, Noun(title, noun, true, order),
                new PickTowerSafetyField(SelectiveSafetyDefaults.DefensaType, "la torre no tiene defensas de montacargas",
                    (defense, rack, at) => RackCadSafetyEdit.DefenseAt(defense, at.A, end, rack.Fronts.Count + 1) is { On: true } state ? state.OwnLength ?? AutomaticDefense : 0.0,
                    (defense, rack, at, value) =>
                    {
                        if (value == 0.0) RackCadSafetyEdit.SetDefenseOn(defense, at.A, end, false);
                        else RackCadSafetyEdit.SetDefenseLength(defense, at.A, end, value == AutomaticDefense ? null : value);
                    }),
                AutomaticDefense);

        private static PickTowerLinkedProperty Field(
            PropertyId property, VariableType type, LinkedPropertyDomain domain, SelectivePlaceKind? kind, SelectiveLinkedText text, PickTowerSafetyField safety,
            double? automatic = null)
            => new PickTowerLinkedProperty(property, type, domain, kind, text, safety, automatic);

        private static SelectiveLinkedText Noun(string title, string noun, bool feminine, int order)
            => new SelectiveLinkedText(title, (feminine ? "la " : "el ") + noun, "su " + noun, (feminine ? "una " : "un ") + noun, feminine, order);

        private static SelectiveLinkedText Box(string title, string action, int order)
            => new SelectiveLinkedText(title, "«" + title + "»", "su «" + action + "»", "«" + title + "»", false, order);
    }
}
