using System;
using System.Collections.Generic;
using RackCad.Application.Persistence;
using RackCad.Application.Systems.Selective;
using RackCad.Application.VentanaRackCad;
using RackCad.Domain.Systems.Selective;

namespace RackCad.Application.ProjectVariables
{
    /// <summary>
    /// The fields of the safety of a Selectivo that a variable governs since I-74 Lote 18: the sides of the botas, of the protector lateral and of
    /// the desviador, the levels of the desviador at each post, and where the tope goes. Each one is read and written as the window does by hand
    /// (<see cref="RackCadSafetyEdit"/>, <see cref="SelectiveTopePosition"/>); the document goes through the selection it describes.
    /// </summary>
    public static class SelectiveSafetyProperties
    {
        public static readonly PropertyId BotaSide = PropertyId.Parse("selective.safety.botaLado");
        public static readonly PropertyId BotaPost = PropertyId.Parse("selective.safetyPost.botaLado");
        public static readonly PropertyId LateralPost = PropertyId.Parse("selective.safetyPost.lateralLado");
        public static readonly PropertyId DesviadorSide = PropertyId.Parse("selective.safety.desviadorLado");
        public static readonly PropertyId DesviadorLevel = PropertyId.Parse("selective.safetyPostLevel.desviador");
        public static readonly PropertyId TopeWhere = PropertyId.Parse("selective.safety.topeDonde");
        public static readonly PropertyId TopeAgainst = PropertyId.Parse("selective.safety.topeContra");

        /// <summary>The side of the botas or of the protector lateral, general or of a post: «Ninguno» in all of them leaves the family with nothing to draw.</summary>
        internal static bool IsOfSide(PropertyId property)
            => property == BotaSide || SelectivePlace.BaseOf(property) is var measure && (measure == BotaPost || measure == LateralPost);

        /// <summary>The two of the tope: they ask how many fondos the rack has, so they go after the counts of the structure.</summary>
        internal static bool IsOfTope(PropertyId property) => property == TopeWhere || property == TopeAgainst;

        internal static IEnumerable<SelectiveLinkedPropertyDescriptor> Rows() => new[]
        {
            OfFamily(BotaSide, VariableType.ChoiceSide, SelectiveSafetyDefaults.BotaType, "bota", "botas", true,
                (bota, fondos) => SafetySides.Code(RackCadSafetyEdit.BootGeneral(bota)),
                (bota, fondos, value) => RackCadSafetyEdit.SetBootGeneral(bota, SafetySides.Of(value) ?? SafetySide.None),
                Noun("Lado general de las botas", "lado general de las botas", 51), "bota:side", "Lado general: variable de lista", 28,
                (bota, fondos, value) => SafetySides.Refusal(value, automatic: "el lado general no puede ser «Automático»: es el que toman los postes que van en automático")),
            OfPost(BotaPost, SelectiveSafetyDefaults.BotaType, "bota", "botas", true,
                (bota, post) => SafetySides.Code(RackCadSafetyEdit.BootOwn(bota, post)),
                (bota, post, value) => RackCadSafetyEdit.SetBootPost(bota, post, SafetySides.Of(value)),
                Noun("Lado de las botas", "lado de las botas", 52),
                (bota, fondos, value) => SafetySides.Refusal(value)),
            OfPost(LateralPost, SelectiveSafetyDefaults.LateralType, "protector lateral", "protectores laterales", false,
                (lateral, post) => SafetySides.Code(RackCadSafetyEdit.LateralAt(lateral, post, 0, RackCadSafetySystem.Selective)),
                (lateral, post, value) => RackCadSafetyEdit.SetLateralPost(lateral, post, SafetySides.Of(value) ?? SafetySide.None, 0, RackCadSafetySystem.Selective),
                Noun("Lado del protector lateral", "lado del protector lateral", 53),
                (lateral, fondos, value) => SafetySides.Refusal(value, automatic: "el protector lateral de un poste no tiene lado «Automático»")),
            OfFamily(DesviadorSide, VariableType.ChoiceSide, SelectiveSafetyDefaults.DesviadorType, "desviador", "desviadores", false,
                (desviador, fondos) => SafetySides.Code(desviador.Side),
                (desviador, fondos, value) => desviador.Side = SafetySides.Of(value) ?? SafetySide.Both,
                Noun("Lado del desviador", "lado del desviador", 54), "desviador:side", "Lado: variable de lista", 29,
                (desviador, fondos, value) => SafetySides.Refusal(value, automatic: "el desviador no tiene lado «Automático»",
                    none: "el desviador no puede ir en «Ninguno»: para no llevarlo, apaga sus niveles")),

            // Sí when the desviador does not have that level off. Its place is the post; the column of the grid is found where the rack is known
            // (SelectiveDesviadorColumns), so the mark goes and comes as the ones of the tope and the parrilla.
            SelectiveLinkedProperties.SafetyCellOfFamily(DesviadorLevel, SelectiveSafetyDefaults.DesviadorType, "desviador", "desviadores", false, "Desviador", 55,
                document => document.DesviadorOffCells, (document, cells) => document.DesviadorOffCells = cells, selection => selection.DesviadorOffCells,
                SelectivePlaceKind.PostLevel),

            OfFamily(TopeWhere, VariableType.ChoiceTopeWhere, SelectiveSafetyDefaults.TopeType, "tope", "topes", false,
                TopePositions.Where, TopePositions.PutWhere,
                new SelectiveLinkedText("Dónde va el tope", "«Dónde va el tope»", "su «Dónde va el tope»", "«Dónde va el tope»", false, 56),
                "tope:donde", "Dónde va el tope: variable de lista", 30,
                (tope, fondos, value) => TopePositions.WhereRefusal(fondos, value)),
            OfFamily(TopeAgainst, VariableType.ChoiceTopeAgainst, SelectiveSafetyDefaults.TopeType, "tope", "topes", false,
                TopePositions.Against, TopePositions.PutAgainst,
                new SelectiveLinkedText("Contra qué fondo", "«Contra qué fondo»", "su «Contra qué fondo»", "«Contra qué fondo»", false, 57),
                "tope:contra", "Contra qué fondo: variable de lista", 31, TopePositions.AgainstRefusal),
        };

        private static SelectiveLinkedPropertyDescriptor OfFamily(
            PropertyId property, VariableType type, string family, string noun, string plural, bool feminine,
            Func<SelectiveSafetySelection, int, double> read, Action<SelectiveSafetySelection, int, double> write,
            SelectiveLinkedText text, string key, string label, int order, Func<SelectiveSafetySelection, int, double, string> refuses)
            => new SelectiveLinkedPropertyDescriptor(property, type, LinkedPropertyDomain.Choice,
                new SelectiveLinkedTarget.Family(family, noun, plural, feminine, 0.0,
                    (authored, fondos) => read(authored.ToDomain(), fondos),
                    (authored, fondos, value) => Edit(authored, value, selection => read(selection, fondos), (selection, given) => write(selection, fondos, given)),
                    read,
                    (selection, fondos, value) => Edit(selection, value, given => read(given, fondos), (given, number) => write(given, fondos, number))),
                text, new SelectiveLinkedField(property, key, label, null, null, order)) { Refuses = refuses };

        private static SelectiveLinkedPropertyDescriptor OfPost(
            PropertyId property, string family, string noun, string plural, bool feminine,
            Func<SelectiveSafetySelection, int, double> read, Action<SelectiveSafetySelection, int, double> write,
            SelectiveLinkedText text, Func<SelectiveSafetySelection, int, double, string> refuses)
            => new SelectiveLinkedPropertyDescriptor(property, VariableType.ChoiceSide, LinkedPropertyDomain.Choice,
                new SelectiveLinkedTarget.FamilyPlace(family, noun, plural, feminine, SelectivePlaceKind.Post,
                    (authored, at) => read(authored.ToDomain(), at.A),
                    (authored, at, value) => Edit(authored, value, selection => read(selection, at.A), (selection, given) => write(selection, at.A, given)),
                    (selection, at) => read(selection, at.A),
                    (selection, at, value) => Edit(selection, value, given => read(given, at.A), (given, number) => write(given, at.A, number))),
                text) { Refuses = refuses };

        private static SelectiveLinkedText Noun(string title, string noun, int order)
            => new SelectiveLinkedText(title, "el " + noun, "su " + noun, "un " + noun, false, order);

        // A value the field already has touches nothing, so what the rack stores keeps its form.
        private static void Edit(
            SelectiveSafetySelection selection, double value, Func<SelectiveSafetySelection, double> read, Action<SelectiveSafetySelection, double> write)
        {
            if (read(selection) != value) write(selection, value);
        }

        // The same in the document, through the selection it describes: it takes back the fields these rows write and no other.
        private static void Edit(
            SafetySelectionDocument document, double? value, Func<SelectiveSafetySelection, double> read, Action<SelectiveSafetySelection, double> write)
        {
            var selection = document.ToDomain();
            if (value is not double given || read(selection) == given) return;
            write(selection, given);
            var after = SafetySelectionDocument.From(selection);
            document.Side = after.Side;
            document.PostSides = after.PostSides;
            document.BotaPlacement = after.BotaPlacement;
            document.BotaPosts = after.BotaPosts;
            document.TopeShared = after.TopeShared;
            document.TopeFondo = after.TopeFondo;
            document.TopeFace = after.TopeFace;
        }
    }
}
