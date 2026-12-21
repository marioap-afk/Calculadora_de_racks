using System;
using System.Collections.Generic;
using System.Linq;
using RackCad.Application.Catalogs;
using RackCad.Application.RackFrames;
using RackCad.Domain.RackFrames;
using RackCad.Domain.Systems.Dynamic;
using RackCad.Domain.Systems.Mezzanine;

namespace RackCad.Application.Systems.Mezzanine
{
    /// <summary>I-78 (Lote 5): which piece of the catalog each larguero of the mezzanine is, and how the options of its lists are called.</summary>
    public static class MezzanineCatalog
    {
        public const string StepBeamId = "LARGUERO_ESCALON_CAL14_3_REMACHES";
        public const string InvertedBeamId = "LARGUERO_ESCALON_INVERTIDO_CAL14_3_REMACHES";
        public const string AngleBeamId = "LARGUERO_ESCALON_CON_ANGULO_3_REMACHES";
        public const string TubeBeamId = "LARGUERO_TUBO_1_9_3_REMACHES";

        /// <summary>The only peralte of the tube.</summary>
        public const double TubePeralte = 1.9;

        /// <summary>The peraltes of every other larguero.</summary>
        public static IReadOnlyList<double> Peraltes { get; } = new[] { 3.0, 3.5, 4.0, 4.5, 5.0, 5.5, 6.0 };

        public static IReadOnlyList<MezzanineBeam> Beams { get; } =
            new[] { MezzanineBeam.Step, MezzanineBeam.Inverted, MezzanineBeam.WithAngle, MezzanineBeam.Tube, MezzanineBeam.None };

        public static IReadOnlyList<MezzanineSurface> Surfaces { get; } =
            new[] { MezzanineSurface.Grating, MezzanineSurface.Sheet, MezzanineSurface.Mdf, MezzanineSurface.None };

        public static IReadOnlyList<MezzanineDeck> Decks { get; } =
            new[] { MezzanineDeck.Chipboard, MezzanineDeck.Mdf, MezzanineDeck.Resindek, MezzanineDeck.Grating, MezzanineDeck.SteelDeck, MezzanineDeck.Sheet };

        /// <summary>The id of the larguero; null for «Ninguno».</summary>
        public static string IdOf(MezzanineBeam beam) => beam switch
        {
            MezzanineBeam.Step => StepBeamId,
            MezzanineBeam.Inverted => InvertedBeamId,
            MezzanineBeam.WithAngle => AngleBeamId,
            MezzanineBeam.Tube => TubeBeamId,
            _ => null,
        };

        public static IReadOnlyList<MezzanineSeparator> Separators { get; } = new[] { MezzanineSeparator.Formed, MezzanineSeparator.Structural };

        /// <summary>The id of a separator.</summary>
        public static string IdOf(MezzanineSeparator separator) => separator == MezzanineSeparator.Structural ? StructuralCabeceraIds.Separator : DynamicRackDefaults.SeparatorCatalogId;

        /// <summary>The larguero an id of the catalog is for the mezzanine; a larguero it has no name for counts as a plain escalón.</summary>
        public static MezzanineBeam BeamOf(string id)
        {
            bool Is(string known) => string.Equals(id?.Trim(), known, StringComparison.OrdinalIgnoreCase);
            return Is(InvertedBeamId) ? MezzanineBeam.Inverted : Is(AngleBeamId) ? MezzanineBeam.WithAngle : Is(TubeBeamId) ? MezzanineBeam.Tube : MezzanineBeam.Step;
        }

        /// <summary>The peralte the block takes: the tube has one.</summary>
        public static double PeralteOf(MezzanineBeam beam, double peralte) => beam == MezzanineBeam.Tube ? TubePeralte : peralte;

        public static string LabelOf(MezzanineBeam beam) => beam switch
        {
            MezzanineBeam.Step => "Escalón",
            MezzanineBeam.Inverted => "Escalón invertido",
            MezzanineBeam.WithAngle => "Escalón con ángulo",
            MezzanineBeam.Tube => "Tubo 1.9\"",
            _ => "Ninguno",
        };

        public static string LabelOf(MezzanineSeparator separator) => separator == MezzanineSeparator.Structural ? "Estructural" : "Formado";

        public static IReadOnlyList<MezzanineEnd> Ends { get; } =
            new[] { MezzanineEnd.Railing, MezzanineEnd.Entrance, MezzanineEnd.Door, MezzanineEnd.Elevator, MezzanineEnd.Mezzanine, MezzanineEnd.Wall, MezzanineEnd.Other };

        public static string LabelOf(MezzanineEnd end) => end switch
        {
            MezzanineEnd.Railing => "Barandal",
            MezzanineEnd.Entrance => "Entrada",
            MezzanineEnd.Door => "Puerta",
            MezzanineEnd.Elevator => "Elevador",
            MezzanineEnd.Mezzanine => "Otro mezzanine",
            MezzanineEnd.Wall => "Pared",
            _ => "Otro, sin barandal",
        };

        public static IReadOnlyList<MezzanineRailBeams> RailBeams { get; } = new[] { MezzanineRailBeams.Railing, MezzanineRailBeams.Bracing, MezzanineRailBeams.None };

        public static string LabelOf(MezzanineRailBeams beams) => beams switch
        {
            MezzanineRailBeams.Railing => "Como barandal",
            MezzanineRailBeams.Bracing => "Para dar estabilidad",
            _ => "No lleva",
        };

        public static string LabelOf(MezzanineRailingKind kind) => kind == MezzanineRailingKind.Rails ? "Separadores y largueros" : "Solo los postes";

        public static string LabelOf(MezzanineSurface surface) => surface switch
        {
            MezzanineSurface.Grating => "Parrilla",
            MezzanineSurface.Sheet => "Entrepaño de lámina",
            MezzanineSurface.Mdf => "MDF 15 mm",
            _ => "Nada",
        };

        public static string LabelOf(MezzanineDeck deck) => deck switch
        {
            MezzanineDeck.Chipboard => "Aglomerado 38 mm",
            MezzanineDeck.Sheet => "Lámina antiderrapante",
            MezzanineDeck.Mdf => "MDF",
            MezzanineDeck.Resindek => "Resindek",
            MezzanineDeck.SteelDeck => "Losacero",
            _ => "Rejilla",
        };

        /// <summary>The formed posts of the catalog: the only ones with largueros of floor.</summary>
        public static IReadOnlyList<ProfileCatalogEntry> PostsOf(RackCatalog catalog) =>
            catalog == null ? Array.Empty<ProfileCatalogEntry>() : RackHeaderPosts.For(catalog, FrameConstruction.Formed);

        /// <summary>The plates of a formed cabecera.</summary>
        public static IReadOnlyList<BasePlateCatalogEntry> PlatesOf(RackCatalog catalog) =>
            (catalog?.BasePlates ?? Enumerable.Empty<BasePlateCatalogEntry>()).Where(plate => plate != null && !IsStructural(plate.Construccion)).ToList();

        private static bool IsStructural(string construction) => string.Equals(construction?.Trim(), "ESTRUCTURAL", StringComparison.OrdinalIgnoreCase);
    }
}
