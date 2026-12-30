using System;
using System.Collections.Generic;
using RackCad.Application.Persistence;
using RackCad.Application.RackFrames;
using RackCad.Application.Systems.Mezzanine;
using RackCad.Application.Systems.SteelBeams;
using RackCad.Application.Systems.SteelColumns;
using RackCad.Application.Systems.SteelFrames;

namespace RackCad.Application.Renaming
{
    /// <summary>
    /// The copy of the logical name that some designs keep inside (I-81 §2.7): the Selectivo in its root, the cabecera in its frame, the
    /// Cantiléver in its line, and the mezzanine, the beam, the column and the frame in their own part (I-78 Lote 5, I-88). Dinámico, Push Back and the cama keep none.
    ///
    /// <para>Here is where the name is and what counts as one; <see cref="RackDesignText"/> changes that text and leaves the rest of the JSON as it is.</para>
    /// </summary>
    public static class RackDesignName
    {
        private const string NameMember = "Name";

        /// <summary>Whether a rack of that kind has decided where its name is; a kind that is not here cannot be renamed yet.</summary>
        public static bool Knows(string kind) => PathsOf(kind) != null;

        /// <summary>Whether the designs of that kind keep a copy of the name inside, also when this one lacks it.</summary>
        internal static bool KeepsACopy(string kind) => PathsOf(kind)?.Count > 0;

        /// <summary>The name the design keeps inside, or null when its kind keeps none or it has none. Throws what its store throws when it cannot be read.</summary>
        public static string Read(string kind, string designJson)
        {
            if (Is(kind, RackEmbedDocument.KindSelective)) return new SelectivePalletDesignStore().Deserialize(designJson).Name;
            if (Is(kind, RackEmbedDocument.KindCabecera)) return LooseCabecera.Read(designJson)?.Header?.Name;
            if (Is(kind, RackEmbedDocument.KindCantilever)) return new RackProjectStore().Deserialize(designJson)?.CantileverLineDesign?.Name;
            if (Is(kind, RackEmbedDocument.KindMezzanine)) return MezzanineDesign.Read(designJson).Mezzanine.Name;
            if (Is(kind, RackEmbedDocument.KindSteelBeam)) return SteelBeamDesign.Read(designJson).SteelBeam.Name;
            if (Is(kind, RackEmbedDocument.KindSteelColumn)) return SteelColumnDesign.Read(designJson).SteelColumn.Name;
            if (Is(kind, RackEmbedDocument.KindSteelFrame)) return SteelFrameDesign.Read(designJson).SteelFrame.Name;
            return null;
        }

        /// <summary>
        /// The same design with that name inside; the same text when its kind keeps none. Throws when it cannot be done without touching something
        /// else: there is nowhere to write it, or it is said twice and nobody can tell which one its store reads.
        /// </summary>
        public static string Write(string kind, string designJson, string name)
        {
            if (string.IsNullOrWhiteSpace(name)) throw new ArgumentException("Un rack no se puede quedar sin nombre.", nameof(name));
            var paths = PathsOf(kind) ?? throw new InvalidOperationException("Esta versión no sabe dónde guarda su nombre un rack de tipo «" + kind + "».");
            if (paths.Count == 0) return designJson;

            if (ReferenceEquals(paths, CabeceraPaths) && !RackDesignText.HasMember(designJson, "kind")) paths = LooseCabeceraPaths;
            var written = RackDesignText.Replace(designJson, paths, name);
            if (written == null) throw new InvalidOperationException("El diseño no tiene el lugar donde guarda su nombre.");

            // Read back by its own store: what is going to be written has to be read as that name.
            if (!string.Equals(Read(kind, written)?.Trim(), name.Trim(), StringComparison.Ordinal))
                throw new InvalidOperationException("El nombre nuevo no se puede leer de vuelta en el diseño.");
            return written;
        }

        /// <summary>Where the name of a design of that kind is, from its root; empty when it keeps none and null when the kind is not known.</summary>
        private static IReadOnlyList<string[]> PathsOf(string kind)
        {
            if (Is(kind, RackEmbedDocument.KindSelective)) return new[] { new[] { NameMember } };
            if (Is(kind, RackEmbedDocument.KindCantilever)) return new[] { new[] { "Cantilever", "Line", NameMember } };
            if (Is(kind, RackEmbedDocument.KindCabecera)) return CabeceraPaths;
            if (Is(kind, RackEmbedDocument.KindMezzanine)) return new[] { new[] { "Mezzanine", NameMember } };
            if (Is(kind, RackEmbedDocument.KindSteelBeam)) return new[] { new[] { "SteelBeam", NameMember } };
            if (Is(kind, RackEmbedDocument.KindSteelColumn)) return new[] { new[] { "SteelColumn", NameMember } };
            if (Is(kind, RackEmbedDocument.KindSteelFrame)) return new[] { new[] { "SteelFrame", NameMember } };
            return Is(kind, RackEmbedDocument.KindDynamic) || Is(kind, RackEmbedDocument.KindPushBack) || Is(kind, RackEmbedDocument.KindCama)
                ? Array.Empty<string[]>()
                : null;
        }

        // A cabecera is inside a project, in one of its two places; one from before the projects is the root itself, and says so by having no kind.
        private static readonly string[][] CabeceraPaths = { new[] { "Header", NameMember }, new[] { "StructuralHeader", NameMember } };
        private static readonly string[][] LooseCabeceraPaths = { new[] { NameMember } };

        private static bool Is(string kind, string expected) => string.Equals(kind, expected, StringComparison.OrdinalIgnoreCase);
    }
}
