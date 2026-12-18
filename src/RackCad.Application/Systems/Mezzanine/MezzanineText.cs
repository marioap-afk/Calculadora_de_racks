using System.Collections.Generic;
using RackCad.Domain.Systems.Mezzanine;

namespace RackCad.Application.Systems.Mezzanine
{
    /// <summary>I-78 Lote 2: the words of a mezzanine, as the page, its list of pieces and its drawing say them.</summary>
    public static class MezzanineText
    {
        public static string Side(MezzanineSide side) => side switch
        {
            MezzanineSide.Front => "Frente",
            MezzanineSide.Right => "Derecha",
            MezzanineSide.Back => "Fondo",
            _ => "Izquierda",
        };

        /// <summary>Where the position of an access on that side is measured from.</summary>
        public static string OffsetFrom(MezzanineSide side) =>
            side == MezzanineSide.Front || side == MezzanineSide.Back ? "desde la izquierda" : "desde el frente";

        public static string Access(MezzanineAccessType type) => type switch
        {
            MezzanineAccessType.Stair => "Escalera",
            MezzanineAccessType.PalletGate => "Puerta de tarima",
            MezzanineAccessType.Ladder => "Escala marina",
            _ => "Hueco",
        };

        public static string Deck(MezzanineDeckType deck) => deck switch
        {
            MezzanineDeckType.Grating => "Rejilla",
            MezzanineDeckType.SteelDeckBoard => "Lámina con tablero",
            _ => "Tablero",
        };

        public static string Support(MezzanineSupport support) =>
            support == MezzanineSupport.Structural ? "Estructura propia" : "Sobre racks";

        /// <summary>The sides in the order of the page.</summary>
        public static IReadOnlyList<MezzanineSide> Sides { get; } = new[] { MezzanineSide.Front, MezzanineSide.Right, MezzanineSide.Back, MezzanineSide.Left };
    }
}
