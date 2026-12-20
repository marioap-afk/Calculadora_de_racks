using System;
using System.Collections.Generic;
using System.Linq;
using RackCad.Application.RackFrames;
using RackCad.Domain.Systems.Selective;

namespace RackCad.Application.Catalogs
{
    /// <summary>The troquel of a post, which is the one the ménsula of its largueros hooks on.</summary>
    public enum RackTroquel
    {
        /// <summary>The catalog does not tell it, or it goes on none of the two (a ménsula of infinite adjustment).</summary>
        Unknown = 0,

        GotaDeAgua = 1,

        Redondo = 2,
    }

    /// <summary>What the profile of a larguero is, by the words of its id.</summary>
    public enum RackLargueroShape
    {
        Other = 0,
        Escalon = 1,
        EscalonInvertido = 2,
        EscalonConAngulo = 3,
        EscalonInvertidoConAngulo = 4,
        Tubo = 5,
    }

    /// <summary>
    /// I-79 (Lote 11, ADR-0082): which largueros go on which post. It is read from the catalog and from nowhere else, so a post or a larguero added to
    /// its files is offered and chosen by itself:
    /// <list type="bullet">
    /// <item>A post says it in the column <c>perforacion</c> of <c>secciones.csv</c> («REDONDO» or «GOTA DE AGUA»). Empty, it is redondo in a post of a
    /// structural cabecera and in one whose id says so, and gota de agua in any other.</item>
    /// <item>A larguero says it with its ménsula: the column <c>type</c> of <c>mensulas.csv</c> («Troquel redondo», «3 Remaches»).</item>
    /// </list>
    /// </summary>
    public static class RackTroqueles
    {
        /// <summary>The column of <c>secciones.csv</c> with the troquel of a post.</summary>
        public const string Column = "perforacion";

        /// <summary>The troquel of a post of the catalog, formed or structural.</summary>
        public static RackTroquel OfPost(RackCatalog catalog, string postId)
        {
            if (string.IsNullOrWhiteSpace(postId)) return RackTroquel.Unknown;
            var structural = catalog?.StructuralPostProfiles.FindProfile(postId.Trim());
            var post = structural ?? catalog?.PostProfiles.FindProfile(postId.Trim());
            if (post == null) return RackTroquel.Unknown;
            var written = post.Properties?.FirstOrDefault(pair => string.Equals(pair.Key, Column, StringComparison.OrdinalIgnoreCase)).Value;
            return Of(written) is var said && said != RackTroquel.Unknown ? said
                : structural != null || Of(post.Id) == RackTroquel.Redondo ? RackTroquel.Redondo : RackTroquel.GotaDeAgua;
        }

        /// <summary>The troquel a larguero hooks on, by its ménsula.</summary>
        public static RackTroquel OfBeam(RackCatalog catalog, string beamId) => OfBeam(catalog, Beam(catalog, beamId));

        private static RackTroquel OfBeam(RackCatalog catalog, BeamProfileCatalogEntry beam)
        {
            var id = beam?.Mensula?.Trim();
            if (string.IsNullOrEmpty(id)) return RackTroquel.Unknown;
            if (Same(id, StructuralCabeceraIds.RoundBeamBracket)) return RackTroquel.Redondo;
            var mensula = catalog?.Mensulas?.FirstOrDefault(one => Same(one?.Id?.Trim(), id));
            return Of(mensula?.Type) is var said && said != RackTroquel.Unknown ? said : Of(id);
        }

        /// <summary>How far apart its holes are (inches): where a larguero can be hung.</summary>
        public static double PitchOf(RackTroquel troquel) => troquel == RackTroquel.Redondo ? HeaderConstructionRules.StructuralBolted.PostPitch : SelectiveRackDefaults.TroquelPaso;

        public static bool Goes(RackCatalog catalog, string beamId, RackTroquel troquel) => troquel != RackTroquel.Unknown && OfBeam(catalog, beamId) == troquel;

        /// <summary>The largueros that go on a troquel, in the order of the catalog: the escalones and the tubes, not the ones of the bed of a Dinámico.</summary>
        public static IReadOnlyList<BeamProfileCatalogEntry> BeamsFor(RackCatalog catalog, RackTroquel troquel) =>
            (catalog?.BeamProfiles ?? Array.Empty<BeamProfileCatalogEntry>())
            .Where(beam => beam != null && ShapeOf(beam.Id) != RackLargueroShape.Other && troquel != RackTroquel.Unknown && OfBeam(catalog, beam) == troquel).ToList();

        /// <summary>The first larguero of a shape that goes on a troquel; null when the catalog has none yet.</summary>
        public static BeamProfileCatalogEntry BeamFor(RackCatalog catalog, RackTroquel troquel, RackLargueroShape shape) =>
            BeamsFor(catalog, troquel).FirstOrDefault(beam => ShapeOf(beam.Id) == shape);

        /// <summary>
        /// The larguero a rack takes by itself: the one of that shape or, while the catalog has none for that troquel, the escalón, and then the first one;
        /// null when it has none at all.
        /// </summary>
        public static BeamProfileCatalogEntry Automatic(RackCatalog catalog, RackTroquel troquel, RackLargueroShape shape) =>
            BeamFor(catalog, troquel, shape) ?? BeamFor(catalog, troquel, RackLargueroShape.Escalon) ?? BeamsFor(catalog, troquel).FirstOrDefault();

        public static RackLargueroShape ShapeOf(string beamId)
        {
            var id = beamId ?? string.Empty;
            bool Says(string word) => id.IndexOf(word, StringComparison.OrdinalIgnoreCase) >= 0;
            if (Says("TUBO")) return RackLargueroShape.Tubo;
            if (!Says("ESCALON") || Says("TOPE")) return RackLargueroShape.Other;
            return Says("ANGULO") ? Says("INVERTIDO") ? RackLargueroShape.EscalonInvertidoConAngulo : RackLargueroShape.EscalonConAngulo
                : Says("INVERTIDO") ? RackLargueroShape.EscalonInvertido : RackLargueroShape.Escalon;
        }

        public static string NameOf(RackTroquel troquel) => troquel switch
        {
            RackTroquel.Redondo => "troquel redondo",
            RackTroquel.GotaDeAgua => "troquel gota de agua",
            _ => "un troquel que el catálogo no dice",
        };

        public static string NameOf(RackLargueroShape shape) => shape switch
        {
            RackLargueroShape.Escalon => "larguero escalón",
            RackLargueroShape.EscalonInvertido => "larguero escalón invertido",
            RackLargueroShape.EscalonConAngulo => "larguero escalón con ángulo",
            RackLargueroShape.EscalonInvertidoConAngulo => "larguero escalón invertido con ángulo",
            RackLargueroShape.Tubo => "larguero tubo",
            _ => "larguero",
        };

        // The words of the two troqueles in an id, in the type of a ménsula or in the column of a post.
        private static RackTroquel Of(string text)
        {
            bool Says(string word) => (text ?? string.Empty).IndexOf(word, StringComparison.OrdinalIgnoreCase) >= 0;
            return Says("REDONDO") ? RackTroquel.Redondo : Says("GOTA") || Says("REMACHES") ? RackTroquel.GotaDeAgua : RackTroquel.Unknown;
        }

        private static BeamProfileCatalogEntry Beam(RackCatalog catalog, string beamId) =>
            catalog?.BeamProfiles?.FirstOrDefault(beam => Same(beam?.Id?.Trim(), beamId?.Trim()));

        private static bool Same(string one, string other) => one != null && string.Equals(one, other, StringComparison.OrdinalIgnoreCase);
    }
}
