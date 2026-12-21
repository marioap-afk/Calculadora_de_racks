using System.Globalization;

namespace RackCad.Application.Bom
{
    /// <summary>
    /// I-79 Lote 14 (decisions §18): the parts of the BOM of a picking tower, so the client sees how many pieces each system takes. As the Owner
    /// said, the headers and the separators are the structure; a Push Back and a Dinámico are told by their pallets deep, and the floors of the
    /// aisles are the «Paso de gato». In the total of a drawing, a rack of another system is one part: its system.
    /// </summary>
    public static class BomParts
    {
        /// <summary>The headers, the separators and the loose posts, with their base plates.</summary>
        public const string Structure = "Estructura";

        /// <summary>The floors of the aisles: their largueros, their entrepaños and their covers.</summary>
        public const string Walkway = "Paso de gato";

        /// <summary>The botas, the lateral guards, the deflectors, the defenses and the entrance guides: what the page «Seguridad» puts.</summary>
        public const string Safety = "Seguridad";

        /// <summary>A calculated item (I-77) of a piece the rack does not draw: it is of no part.</summary>
        public const string Others = "Otras partidas";

        /// <summary>The beds of Push Back of that many pallets deep, with their largueros.</summary>
        public static string PushBack(int pallets) => "Push Back de " + pallets.ToString(CultureInfo.InvariantCulture) + " de fondo";

        /// <summary>The beds of Dinámico of that many pallets deep, with their largueros; also the ones from side to side.</summary>
        public static string Dynamic(int pallets) => "Dinámico de " + pallets.ToString(CultureInfo.InvariantCulture) + " de fondo";
    }
}
