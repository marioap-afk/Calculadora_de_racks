using System;
using System.Globalization;
using System.Linq;
using RackCad.Application.Catalogs;
using RackCad.Domain.Systems.Selective;

namespace RackCad.Application.Systems.Selective
{
    /// <summary>
    /// I-75: the one rule of the BACK larguero of a cell (the one on the back posts). It shares the level's troquel, length and peralte
    /// with the front one, so the catalog must allow that peralte for it, and it must start its profile where the front one does (the posts
    /// are spaced by the front larguero's ménsula). The draft editor refuses a back larguero that breaks it; the resolver draws the front
    /// one instead of a back one that breaks it however it got there (a classic edit that changed the front larguero, an old file).
    /// </summary>
    public static class SelectiveBackBeam
    {
        /// <summary>
        /// Why <paramref name="backBeamId"/> cannot be the back larguero of a cell whose front one is <paramref name="frontBeamId"/> with
        /// <paramref name="peralte"/>; null when it can, or when the cell has none of its own (blank).
        /// </summary>
        public static string Refusal(RackCatalog catalog, string backBeamId, string frontBeamId, double peralte)
        {
            if (string.IsNullOrWhiteSpace(backBeamId) || catalog == null) return null;
            var back = backBeamId.Trim();
            var raw = catalog.BeamProfiles?.FirstOrDefault(b => string.Equals(b?.Id?.Trim(), back, StringComparison.OrdinalIgnoreCase))?.Peraltes;
            var allowed = PeralteList.Parse(raw);
            if (allowed.Count == 0) return "El larguero trasero «" + back + "» no tiene peraltes en el catálogo.";
            if (!allowed.Any(p => Shown(p) == Shown(peralte)))
                return "El larguero trasero «" + back + "» no admite un peralte de " + Shown(peralte) + " in en el catálogo.";
            return Shown(ProfileStartX(catalog, back)) == Shown(ProfileStartX(catalog, frontBeamId?.Trim()))
                ? null
                : "El larguero trasero «" + back + "» no tiene la ménsula del delantero: los postes no le quedan a la distancia.";
        }

        /// <summary>Whether <paramref name="backBeamId"/> has the ménsula of <paramref name="frontBeamId"/> (I-74 Lote 13). Without a catalog, yes.</summary>
        public static bool HasFrontMensula(RackCatalog catalog, string backBeamId, string frontBeamId)
            => catalog == null || Shown(ProfileStartX(catalog, backBeamId?.Trim())) == Shown(ProfileStartX(catalog, frontBeamId?.Trim()));

        /// <summary>
        /// The back larguero a cell draws: its own one when it names one that holds with the front one, else the front one. Without a
        /// catalog nothing can be checked and its own one stands.
        /// </summary>
        public static string Effective(RackCatalog catalog, string backBeamId, string frontBeamId, double peralte)
        {
            if (string.IsNullOrWhiteSpace(backBeamId)) return frontBeamId;
            var back = backBeamId.Trim();
            if (string.Equals(back, frontBeamId?.Trim(), StringComparison.OrdinalIgnoreCase)) return frontBeamId;
            return Refusal(catalog, back, frontBeamId, peralte) == null ? back : frontBeamId;
        }

        /// <summary>
        /// I-74 Lote 12: the back larguero a cell keeps of its own for <paramref name="beamId"/>: none when it is blank or the front one
        /// itself, as the list does by hand («igual que el delantero»).
        /// </summary>
        public static string Own(string beamId, string frontBeamId)
            => string.IsNullOrWhiteSpace(beamId) || string.Equals(beamId.Trim(), frontBeamId?.Trim(), StringComparison.OrdinalIgnoreCase)
                ? null
                : beamId.Trim();

        /// <summary>I-74 Lote 12: the back larguero a cell names: its own one, or the front one when it has none.</summary>
        public static string OrFront(string backBeamId, string frontBeamId)
            => string.IsNullOrWhiteSpace(backBeamId) ? frontBeamId : backBeamId.Trim();

        private static double ProfileStartX(RackCatalog catalog, string beamId)
            => catalog.ConnectionLayout?.FindConnectionLayout(beamId, SelectiveRackDefaults.BeamProfileStartPoint, SelectiveRackDefaults.View)?.LocalX ?? 0.0;

        private static string Shown(double value) => value.ToString("0.###", CultureInfo.InvariantCulture);
    }
}
