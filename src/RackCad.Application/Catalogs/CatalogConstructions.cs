using System;
using System.Collections.Generic;
using RackCad.Domain.RackFrames;

namespace RackCad.Application.Catalogs
{
    /// <summary>Where a <c>secciones.csv</c> row ends up once its "rol" and its "construccion" are both read.</summary>
    public enum SeccionDestination
    {
        /// <summary>Not loaded: unknown rol (tolerated, reported as a warning) or a rejected construccion (an error).</summary>
        Dropped = 0,
        Posts,
        Truss,
        Beams,
        Spacers,
        StructuralPosts,
        StructuralTruss,
        StructuralSpacers,

        /// <summary>I-78: the entrepaños of a mezzanine floor (formed only).</summary>
        FloorPanels
    }

    /// <summary>A catalog row the provider did NOT load because of its "construccion", for the validator to report.</summary>
    public sealed class CatalogRejectedRow
    {
        public CatalogRejectedRow(string file, string id, string code, string message)
        {
            File = file;
            Id = id;
            Code = code;
            Message = message;
        }

        /// <summary>The catalog file the row lives in, e.g. <c>secciones.csv</c>.</summary>
        public string File { get; }
        public string Id { get; }

        /// <summary><see cref="CatalogConstructions.UnknownConstruccionCode"/> or
        /// <see cref="CatalogConstructions.ConstruccionNotAllowedCode"/>.</summary>
        public string Code { get; }
        public string Message { get; }
    }

    /// <summary>
    /// Single source of truth for the "construccion" column of <c>secciones.csv</c> and <c>base-plates.csv</c>
    /// (ADR-0053). BOTH the provider (which routes a row into a typed list) and the validator (which reports the rows
    /// that were not loaded) go through here, so "what loads" and "what is reported" cannot drift — the same contract
    /// <see cref="SeccionRoles"/> gives the rol.
    ///
    /// The value never changes the rol. Blank or FORMADA is the formed cabecera (every row before I-72); ESTRUCTURAL
    /// is the structural bolted one. Any other value, or ESTRUCTURAL on a rol that has no structural list, does NOT
    /// load: a typo must not quietly publish a structural piece into a selector of the formed systems.
    /// </summary>
    public static class CatalogConstructions
    {
        public const string FormedValue = "FORMADA";
        public const string StructuralValue = "ESTRUCTURAL";

        public const string UnknownConstruccionCode = "UNKNOWN_CONSTRUCCION";
        public const string ConstruccionNotAllowedCode = "CONSTRUCCION_NOT_ALLOWED_FOR_ROL";

        /// <summary>Classify a raw "construccion" cell (trimmed, case-insensitive). False = an unknown value.</summary>
        public static bool TryClassify(string construccion, out FrameConstruction construction)
        {
            var normalized = (construccion ?? string.Empty).Trim().ToUpperInvariant();

            if (normalized.Length == 0 || normalized == FormedValue)
            {
                construction = FrameConstruction.Formed;
                return true;
            }

            if (normalized == StructuralValue)
            {
                construction = FrameConstruction.StructuralBolted;
                return true;
            }

            construction = FrameConstruction.Formed;
            return false;
        }

        /// <summary>
        /// Route one unified row. <paramref name="rejection"/> is set only when the row is dropped BECAUSE of its
        /// construccion; a row dropped by an unknown rol keeps its historical treatment (no rejection here).
        /// </summary>
        public static SeccionDestination Route(SeccionCatalogEntry row, out CatalogRejectedRow rejection)
        {
            rejection = null;

            if (row == null)
            {
                return SeccionDestination.Dropped;
            }

            var role = SeccionRoles.Classify(row.Rol);
            if (role == SeccionRole.Unknown)
            {
                return SeccionDestination.Dropped;
            }

            if (!TryClassify(row.Construccion, out var construction))
            {
                rejection = Unknown("secciones.csv", row.Id, row.Construccion);
                return SeccionDestination.Dropped;
            }

            if (construction == FrameConstruction.Formed)
            {
                switch (role)
                {
                    case SeccionRole.Post: return SeccionDestination.Posts;
                    case SeccionRole.Truss: return SeccionDestination.Truss;
                    case SeccionRole.Beam: return SeccionDestination.Beams;
                    case SeccionRole.FloorPanel: return SeccionDestination.FloorPanels;
                    default: return SeccionDestination.Spacers;
                }
            }

            switch (role)
            {
                case SeccionRole.Post: return SeccionDestination.StructuralPosts;
                case SeccionRole.Truss: return SeccionDestination.StructuralTruss;
                case SeccionRole.Spacer: return SeccionDestination.StructuralSpacers;
                default:
                    rejection = new CatalogRejectedRow(
                        "secciones.csv",
                        row.Id,
                        ConstruccionNotAllowedCode,
                        "La fila tiene construccion ESTRUCTURAL y rol '" + (row.Rol ?? string.Empty).Trim()
                            + "', que no tiene lista estructural (solo POSTE, CELOSIA y SEPARADOR); no se carga.");
                    return SeccionDestination.Dropped;
            }
        }

        /// <summary>
        /// Route one base plate: true = structural list, false = the formed list, null = not loaded (unknown
        /// construccion, with its <paramref name="rejection"/>).
        /// </summary>
        public static bool? RouteBasePlate(BasePlateCatalogEntry plate, out CatalogRejectedRow rejection)
        {
            rejection = null;

            if (plate == null)
            {
                return null;
            }

            if (!TryClassify(plate.Construccion, out var construction))
            {
                rejection = Unknown("base-plates.csv", plate.Id, plate.Construccion);
                return null;
            }

            return construction == FrameConstruction.StructuralBolted;
        }

        /// <summary>The rows of both files that their construccion keeps out of the catalog, in file order.</summary>
        public static IReadOnlyList<CatalogRejectedRow> Rejected(
            IEnumerable<SeccionCatalogEntry> secciones, IEnumerable<BasePlateCatalogEntry> basePlates)
        {
            var rejected = new List<CatalogRejectedRow>();

            foreach (var row in secciones ?? Array.Empty<SeccionCatalogEntry>())
            {
                Route(row, out var rejection);
                if (rejection != null)
                {
                    rejected.Add(rejection);
                }
            }

            foreach (var plate in basePlates ?? Array.Empty<BasePlateCatalogEntry>())
            {
                RouteBasePlate(plate, out var rejection);
                if (rejection != null)
                {
                    rejected.Add(rejection);
                }
            }

            return rejected;
        }

        private static CatalogRejectedRow Unknown(string file, string id, string value)
            => new CatalogRejectedRow(
                file,
                id,
                UnknownConstruccionCode,
                "La fila tiene una construccion '" + (value ?? string.Empty).Trim()
                    + "' que no se reconoce (vacía, FORMADA o ESTRUCTURAL); no se carga.");
    }
}
