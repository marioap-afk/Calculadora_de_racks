using System;
using System.Collections.Generic;
using System.Linq;
using RackCad.Application.RackFrames;

namespace RackCad.Application.Catalogs.Validation
{
    /// <summary>
    /// Reviews a loaded <see cref="RackCatalog"/> (plus the raw <c>secciones.csv</c> rows) and returns a
    /// single diagnostic with severities across the five I-19 categories:
    /// <list type="number">
    ///   <item>duplicate ids (within a catalog and within the unified secciones sheet),</item>
    ///   <item>invalid references/relations (dangling FKs; repeated relationship keys that shadow a row),</item>
    ///   <item>missing blocks or views (blank block name; a referenced view that does not exist),</item>
    ///   <item>rows discarded by an unknown/blank "rol",</item>
    ///   <item>— when a library manifest is supplied — mismatches against <c>blocks-library.dwg</c>.</item>
    /// </list>
    /// PURE: it reads the catalog and reports. It NEVER edits a CSV/JSON and NEVER reads or writes any DWG.
    /// </summary>
    public static class CatalogValidator
    {
        /// <summary>
        /// Validate an already-loaded catalog. Supply <paramref name="rawSecciones"/> (the rows before the
        /// role split) to detect rows discarded by an unknown rol — without them that check is skipped, since
        /// the split has already dropped them. Supply <paramref name="libraryManifest"/> to fold the
        /// blocks-library.dwg comparison into the same report.
        /// </summary>
        /// <param name="rejectedRows">Rows the provider did not load because of their "construccion"; each one is an
        /// error. Without them that check is skipped, exactly like <paramref name="rawSecciones"/>.</param>
        /// <param name="formedTemplates">Templates of the formed cabecera, checked for structural pieces.</param>
        /// <param name="structuralTemplates">Templates of the structural bolted cabecera, checked piece by piece.</param>
        public static CatalogValidationReport Validate(
            RackCatalog catalog,
            IReadOnlyList<SeccionCatalogEntry> rawSecciones = null,
            CatalogBlockManifest libraryManifest = null,
            IReadOnlyList<CatalogRejectedRow> rejectedRows = null,
            IReadOnlyList<RackFrameTemplate> formedTemplates = null,
            IReadOnlyList<StructuralHeaderTemplate> structuralTemplates = null)
        {
            var report = new CatalogValidationReport();

            if (catalog == null)
            {
                report.Add(new CatalogValidationIssue(
                    CatalogValidationSeverity.Error,
                    CatalogValidationCategory.InvalidReference,
                    "NULL_CATALOG",
                    "El catálogo es nulo; no hay nada que validar."));
                return report;
            }

            var pieceIds = BuildPieceIdSet(catalog);
            var viewIds = ToIdSet(catalog.Views);
            var mensulaIds = ToIdSet(catalog.Mensulas);
            var connectionPointIds = ToIdSet(catalog.ConnectionPoints);

            ValidateDuplicateIds(catalog, rawSecciones, report);
            ValidateReferences(catalog, pieceIds, mensulaIds, connectionPointIds, report);
            ValidateBlocksAndViews(catalog, pieceIds, viewIds, report);
            ValidateDiscardedRows(rawSecciones, report);
            ValidateRejectedRows(rejectedRows, report);
            ValidateStructuralTemplates(catalog, structuralTemplates, report);
            ValidateFormedTemplates(catalog, formedTemplates, report);

            if (libraryManifest != null)
            {
                report.AddRange(CatalogBlockManifest.BuildExpected(catalog).Compare(libraryManifest));
            }

            return report;
        }

        /// <summary>
        /// Validate straight from a provider: loads the catalog AND the raw secciones rows so the
        /// discarded-row check is active. This is the entry point a command or the UI would call.
        /// </summary>
        public static CatalogValidationReport Validate(
            JsonRackCatalogProvider provider,
            CatalogBlockManifest libraryManifest = null)
        {
            if (provider == null)
            {
                throw new ArgumentNullException(nameof(provider));
            }

            return Validate(
                provider.Load(),
                provider.LoadSeccionRows(),
                libraryManifest,
                provider.LoadRejectedRows(),
                LoadFormedTemplates(provider.DirectoryPath),
                LoadStructuralTemplates(provider.DirectoryPath));
        }

        /// <summary>The formed templates of the folder, or null when it ships none: the hardcoded fallback list is
        /// product code, not catalog data, so there is nothing of the folder to validate.</summary>
        private static IReadOnlyList<RackFrameTemplate> LoadFormedTemplates(string directory)
        {
            try
            {
                return System.IO.File.Exists(System.IO.Path.Combine(directory, RackFrameTemplateProvider.TemplatesFile))
                    ? new RackFrameTemplateProvider(directory).Load()
                    : null;
            }
            catch (InvalidOperationException)
            {
                // A malformed templates file is reported where it is read (the editor); it is not a piece finding.
                return null;
            }
        }

        private static IReadOnlyList<StructuralHeaderTemplate> LoadStructuralTemplates(string directory)
        {
            try
            {
                return new StructuralHeaderTemplateProvider(directory).Load();
            }
            catch (InvalidOperationException)
            {
                return null;
            }
        }

        /// <summary>Validate the catalog folder at <paramref name="directory"/>.</summary>
        public static CatalogValidationReport ValidateDirectory(
            string directory,
            CatalogBlockManifest libraryManifest = null) =>
            Validate(new JsonRackCatalogProvider(directory), libraryManifest);

        // ---- Category 1: duplicate ids ------------------------------------------------------------------

        private static void ValidateDuplicateIds(
            RackCatalog catalog,
            IReadOnlyList<SeccionCatalogEntry> rawSecciones,
            CatalogValidationReport report)
        {
            // Independent catalogs: an id must be unique within each. base-plates.csv is ONE sheet split in two lists
            // by "construccion", so both lists share one id namespace.
            CheckListDuplicates("Placas base", Both(catalog.BasePlates, catalog.StructuralBasePlates), report);
            CheckListDuplicates("Placas de celosía", catalog.LatticePlates, report);
            CheckListDuplicates("Ménsulas", catalog.Mensulas, report);
            CheckListDuplicates("Cama de rodamiento", catalog.FlowBedProfiles, report);
            CheckListDuplicates("Seguridad", catalog.SafetyElements, report);
            CheckListDuplicates("Puntos de conexión", catalog.ConnectionPoints, report);
            CheckListDuplicates("Vistas", catalog.Views, report);

            if (rawSecciones != null && rawSecciones.Count > 0)
            {
                // secciones.csv is ONE sheet = ONE id namespace: any repeat (same or cross rol) is a duplicate.
                CheckSeccionDuplicates(rawSecciones, report);
            }
            else
            {
                // No raw rows (legacy split files or a bare catalog): fall back to per-list checks.
                CheckListDuplicates("Postes", Both(catalog.PostProfiles, catalog.StructuralPostProfiles), report);
                CheckListDuplicates("Celosías", Both(catalog.TrussProfiles, catalog.StructuralTrussProfiles), report);
                CheckListDuplicates("Separadores", catalog.SpacerProfiles, report);
                CheckListDuplicates("Largueros", catalog.BeamProfiles, report);
            }
        }

        private static void CheckListDuplicates<TEntry>(
            string listLabel,
            IEnumerable<TEntry> entries,
            CatalogValidationReport report)
            where TEntry : CatalogEntryBase
        {
            if (entries == null)
            {
                return;
            }

            foreach (var group in entries
                .Where(entry => entry != null && !string.IsNullOrWhiteSpace(entry.Id))
                .GroupBy(entry => entry.Id.Trim(), StringComparer.OrdinalIgnoreCase))
            {
                var count = group.Count();
                if (count > 1)
                {
                    report.Add(new CatalogValidationIssue(
                        CatalogValidationSeverity.Error,
                        CatalogValidationCategory.DuplicateId,
                        "DUPLICATE_ID",
                        "El id aparece " + count + " veces en " + listLabel + "; los lookups sólo ven la primera fila.",
                        group.Key));
                }
            }
        }

        private static void CheckSeccionDuplicates(
            IReadOnlyList<SeccionCatalogEntry> rows,
            CatalogValidationReport report)
        {
            foreach (var group in rows
                .Where(row => row != null && !string.IsNullOrWhiteSpace(row.Id))
                .GroupBy(row => row.Id.Trim(), StringComparer.OrdinalIgnoreCase))
            {
                var count = group.Count();
                if (count > 1)
                {
                    var roles = string.Join(", ", group
                        .Select(row => string.IsNullOrWhiteSpace(row.Rol) ? "(sin rol)" : row.Rol.Trim())
                        .Distinct(StringComparer.OrdinalIgnoreCase));

                    report.Add(new CatalogValidationIssue(
                        CatalogValidationSeverity.Error,
                        CatalogValidationCategory.DuplicateId,
                        "DUPLICATE_SECCION_ID",
                        "El id se repite " + count + " veces en secciones.csv (roles: " + roles
                            + "); es una sola hoja con un solo espacio de ids.",
                        group.Key));
                }
            }
        }

        // ---- Category 2: invalid references / relations -------------------------------------------------

        private static void ValidateReferences(
            RackCatalog catalog,
            HashSet<string> pieceIds,
            HashSet<string> mensulaIds,
            HashSet<string> connectionPointIds,
            CatalogValidationReport report)
        {
            foreach (var beam in catalog.BeamProfiles ?? Enumerable.Empty<BeamProfileCatalogEntry>())
            {
                if (beam != null && !string.IsNullOrWhiteSpace(beam.Mensula) && !mensulaIds.Contains(beam.Mensula.Trim()))
                {
                    report.Add(new CatalogValidationIssue(
                        CatalogValidationSeverity.Error,
                        CatalogValidationCategory.InvalidReference,
                        "INVALID_MENSULA_REF",
                        "El larguero apunta a una ménsula '" + beam.Mensula.Trim() + "' que no existe.",
                        Display(beam.Id)));
                }
            }

            foreach (var row in catalog.ConnectionLayout ?? Enumerable.Empty<ConnectionLayoutEntry>())
            {
                if (row == null)
                {
                    continue;
                }

                // A connection-layout row keys the mate solver on PieceId + ConnectionPointId + View; any of the
                // three blank makes the row unusable (it can never match a lookup). Report each empty field.
                CheckLayoutFieldPresent(report, row, "PieceId", row.PieceId);
                CheckLayoutFieldPresent(report, row, "ConnectionPointId", row.ConnectionPointId);
                CheckLayoutFieldPresent(report, row, "View", row.View);

                if (!string.IsNullOrWhiteSpace(row.ConnectionPointId) && !connectionPointIds.Contains(row.ConnectionPointId.Trim()))
                {
                    report.Add(new CatalogValidationIssue(
                        CatalogValidationSeverity.Error,
                        CatalogValidationCategory.InvalidReference,
                        "INVALID_CONNECTION_POINT_REF",
                        "La colocación referencia un punto de conexión '" + row.ConnectionPointId.Trim() + "' inexistente.",
                        LayoutKey(row)));
                }

                if (!string.IsNullOrWhiteSpace(row.PieceId) && !pieceIds.Contains(row.PieceId.Trim()))
                {
                    report.Add(new CatalogValidationIssue(
                        CatalogValidationSeverity.Error,
                        CatalogValidationCategory.InvalidReference,
                        "INVALID_LAYOUT_PIECE_REF",
                        "La colocación referencia una pieza '" + row.PieceId.Trim() + "' que no existe en ningún catálogo.",
                        LayoutKey(row)));
                }
            }

            CheckLayoutKeyDuplicates(catalog, report);
            CheckBlockKeyDuplicates(catalog, report);
        }

        private static void CheckLayoutFieldPresent(
            CatalogValidationReport report,
            ConnectionLayoutEntry row,
            string fieldName,
            string value)
        {
            if (string.IsNullOrWhiteSpace(value))
            {
                report.Add(new CatalogValidationIssue(
                    CatalogValidationSeverity.Error,
                    CatalogValidationCategory.InvalidReference,
                    "EMPTY_LAYOUT_FIELD",
                    "La colocación tiene el campo obligatorio '" + fieldName + "' vacío; la fila nunca casa con un lookup.",
                    LayoutKey(row)));
            }
        }

        private static void CheckLayoutKeyDuplicates(RackCatalog catalog, CatalogValidationReport report)
        {
            foreach (var group in (catalog.ConnectionLayout ?? Enumerable.Empty<ConnectionLayoutEntry>())
                .Where(row => row != null
                    && !string.IsNullOrWhiteSpace(row.PieceId)
                    && !string.IsNullOrWhiteSpace(row.ConnectionPointId))
                .GroupBy(row => Key(row.PieceId, row.ConnectionPointId, row.View)))
            {
                if (group.Count() > 1)
                {
                    var first = group.First();
                    report.Add(new CatalogValidationIssue(
                        CatalogValidationSeverity.Warning,
                        CatalogValidationCategory.InvalidReference,
                        "DUPLICATE_LAYOUT_KEY",
                        "La combinación pieza+punto+vista tiene " + group.Count()
                            + " filas; FindConnectionLayout sólo usa la primera.",
                        LayoutKey(first)));
                }
            }
        }

        private static void CheckBlockKeyDuplicates(RackCatalog catalog, CatalogValidationReport report)
        {
            foreach (var group in (catalog.Blocks ?? Enumerable.Empty<BlockCatalogEntry>())
                .Where(block => block != null
                    && !string.IsNullOrWhiteSpace(block.PieceId)
                    && !string.IsNullOrWhiteSpace(block.View))
                .GroupBy(block => Key(block.PieceId, block.View)))
            {
                if (group.Count() > 1)
                {
                    var first = group.First();
                    report.Add(new CatalogValidationIssue(
                        CatalogValidationSeverity.Warning,
                        CatalogValidationCategory.InvalidReference,
                        "DUPLICATE_BLOCK_KEY",
                        "La combinación pieza+vista tiene " + group.Count()
                            + " bloques; FindBlock sólo usa el primero.",
                        first.PieceId.Trim() + " @ " + first.View.Trim()));
                }
            }
        }

        // ---- Category 3: missing blocks or views --------------------------------------------------------

        private static void ValidateBlocksAndViews(
            RackCatalog catalog,
            HashSet<string> pieceIds,
            HashSet<string> viewIds,
            CatalogValidationReport report)
        {
            foreach (var block in catalog.Blocks ?? Enumerable.Empty<BlockCatalogEntry>())
            {
                if (block == null)
                {
                    continue;
                }

                var where = BlockKey(block);

                if (string.IsNullOrWhiteSpace(block.BlockName))
                {
                    report.Add(new CatalogValidationIssue(
                        CatalogValidationSeverity.Error,
                        CatalogValidationCategory.MissingBlockOrView,
                        "MISSING_BLOCK_NAME",
                        "La fila de bloque no tiene nombre de bloque; no se puede insertar nada.",
                        where));
                }

                if (string.IsNullOrWhiteSpace(block.View))
                {
                    report.Add(new CatalogValidationIssue(
                        CatalogValidationSeverity.Error,
                        CatalogValidationCategory.MissingBlockOrView,
                        "MISSING_BLOCK_VIEW",
                        "La fila de bloque no declara vista.",
                        where));
                }
                else if (!viewIds.Contains(block.View.Trim()))
                {
                    report.Add(new CatalogValidationIssue(
                        CatalogValidationSeverity.Error,
                        CatalogValidationCategory.MissingBlockOrView,
                        "MISSING_BLOCK_VIEW",
                        "La fila de bloque usa una vista '" + block.View.Trim() + "' que no existe en views.",
                        where));
                }

                // A block whose piece is in no catalog is a WARNING, not an error: generic library-only
                // blocks (e.g. TARIMA_GENERICA) legitimately have no commercial catalog row.
                var piece = (block.PieceId ?? string.Empty).Trim();
                if (piece.Length == 0 || !pieceIds.Contains(piece))
                {
                    report.Add(new CatalogValidationIssue(
                        CatalogValidationSeverity.Warning,
                        CatalogValidationCategory.InvalidReference,
                        "UNRESOLVED_BLOCK_PIECE",
                        "El bloque referencia la pieza '" + (piece.Length == 0 ? "(vacía)" : piece)
                            + "', que no está en ningún catálogo de piezas.",
                        where));
                }
            }

            foreach (var row in catalog.ConnectionLayout ?? Enumerable.Empty<ConnectionLayoutEntry>())
            {
                if (row != null && !string.IsNullOrWhiteSpace(row.View) && !viewIds.Contains(row.View.Trim()))
                {
                    report.Add(new CatalogValidationIssue(
                        CatalogValidationSeverity.Error,
                        CatalogValidationCategory.MissingBlockOrView,
                        "MISSING_LAYOUT_VIEW",
                        "La colocación usa una vista '" + row.View.Trim() + "' que no existe en views.",
                        LayoutKey(row)));
                }
            }
        }

        // ---- Category 4: rows discarded by rol ----------------------------------------------------------

        private static void ValidateDiscardedRows(
            IReadOnlyList<SeccionCatalogEntry> rawSecciones,
            CatalogValidationReport report)
        {
            if (rawSecciones == null)
            {
                return;
            }

            foreach (var row in rawSecciones)
            {
                if (row == null)
                {
                    continue;
                }

                if (SeccionRoles.Classify(row.Rol) == SeccionRole.Unknown)
                {
                    var rol = string.IsNullOrWhiteSpace(row.Rol) ? "(vacío)" : row.Rol.Trim();
                    report.Add(new CatalogValidationIssue(
                        CatalogValidationSeverity.Warning,
                        CatalogValidationCategory.DiscardedRow,
                        "DISCARDED_SECCION_ROW",
                        "La fila de secciones.csv se descarta al cargar porque su rol '" + rol
                            + "' no se reconoce (POSTE / CELOSIA / LARGUERO / SEPARADOR).",
                        Display(row.Id)));
                }
            }
        }

        // ---- Construccion (ADR-0053): rows not loaded, and templates --------------------------------------

        private static void ValidateRejectedRows(
            IReadOnlyList<CatalogRejectedRow> rejectedRows,
            CatalogValidationReport report)
        {
            foreach (var row in rejectedRows ?? Array.Empty<CatalogRejectedRow>())
            {
                if (row == null)
                {
                    continue;
                }

                // An ERROR, unlike a row dropped by an unknown rol: a wrong construccion is how a structural piece
                // would end up offered by a selector of the formed systems, or silently missing from its own.
                report.Add(new CatalogValidationIssue(
                    CatalogValidationSeverity.Error,
                    CatalogValidationCategory.DiscardedRow,
                    row.Code,
                    row.Message,
                    Display(row.File) + ": " + Display(row.Id)));
            }
        }

        private static void ValidateStructuralTemplates(
            RackCatalog catalog,
            IReadOnlyList<StructuralHeaderTemplate> templates,
            CatalogValidationReport report)
        {
            var posts = ToIdSet(catalog.StructuralPostProfiles);
            var truss = ToIdSet(catalog.StructuralTrussProfiles);
            var plates = ToIdSet(catalog.StructuralBasePlates);
            var latticePlates = ToIdSet(catalog.LatticePlates);
            var formedPosts = ToIdSet(catalog.PostProfiles);
            var formedTruss = ToIdSet(catalog.TrussProfiles);
            var formedPlates = ToIdSet(catalog.BasePlates);
            var none = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

            foreach (var template in templates ?? Array.Empty<StructuralHeaderTemplate>())
            {
                if (template == null)
                {
                    continue;
                }

                // No fallback to defaults.json here: each of the five pieces must be a piece of ITS structural list.
                CheckStructuralTemplatePiece(report, template, nameof(template.Post), template.Post, posts, formedPosts);
                CheckStructuralTemplatePiece(report, template, nameof(template.BasePlate), template.BasePlate, plates, formedPlates);
                CheckStructuralTemplatePiece(report, template, nameof(template.LatticePlate), template.LatticePlate, latticePlates, none);
                CheckStructuralTemplatePiece(report, template, nameof(template.HorizontalProfile), template.HorizontalProfile, truss, formedTruss);
                CheckStructuralTemplatePiece(report, template, nameof(template.DiagonalProfile), template.DiagonalProfile, truss, formedTruss);
            }
        }

        private static void CheckStructuralTemplatePiece(
            CatalogValidationReport report,
            StructuralHeaderTemplate template,
            string field,
            string pieceId,
            HashSet<string> allowed,
            HashSet<string> formed)
        {
            var where = StructuralHeaderTemplateProvider.TemplatesFile + ": " + Display(template.Id) + " / " + field;

            if (string.IsNullOrWhiteSpace(pieceId))
            {
                report.Add(new CatalogValidationIssue(
                    CatalogValidationSeverity.Error,
                    CatalogValidationCategory.InvalidReference,
                    "STRUCTURAL_TEMPLATE_EMPTY_PIECE",
                    "La plantilla estructural no nombra la pieza; no hay valor por defecto que la supla.",
                    where));
                return;
            }

            var id = pieceId.Trim();
            if (allowed.Contains(id))
            {
                return;
            }

            if (formed.Contains(id))
            {
                report.Add(new CatalogValidationIssue(
                    CatalogValidationSeverity.Error,
                    CatalogValidationCategory.InvalidReference,
                    "STRUCTURAL_TEMPLATE_FORMED_PIECE",
                    "La plantilla estructural usa '" + id + "', que es una pieza de la cabecera formada.",
                    where));
                return;
            }

            report.Add(new CatalogValidationIssue(
                CatalogValidationSeverity.Error,
                CatalogValidationCategory.InvalidReference,
                "STRUCTURAL_TEMPLATE_UNKNOWN_PIECE",
                "La plantilla estructural usa '" + id + "', que no existe en el catálogo de esa pieza.",
                where));
        }

        private static void ValidateFormedTemplates(
            RackCatalog catalog,
            IReadOnlyList<RackFrameTemplate> templates,
            CatalogValidationReport report)
        {
            var structural = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            AddIds(structural, catalog.StructuralPostProfiles);
            AddIds(structural, catalog.StructuralTrussProfiles);
            AddIds(structural, catalog.StructuralBasePlates);
            AddIds(structural, catalog.LatticePlates);

            foreach (var template in templates ?? Array.Empty<RackFrameTemplate>())
            {
                if (template == null)
                {
                    continue;
                }

                // Only the structural ids are checked: an empty or unknown id in a formed template keeps its
                // historical fallback to defaults.json and is not a finding.
                CheckFormedTemplatePiece(report, template, nameof(template.Post), template.Post, structural);
                CheckFormedTemplatePiece(report, template, nameof(template.BasePlate), template.BasePlate, structural);
                CheckFormedTemplatePiece(report, template, nameof(template.DiagonalProfile), template.DiagonalProfile, structural);

                foreach (var profile in (template.Horizontals ?? Array.Empty<TemplateHorizontal>())
                    .Where(horizontal => horizontal != null && !string.IsNullOrWhiteSpace(horizontal.Profile))
                    .Select(horizontal => horizontal.Profile.Trim())
                    .Distinct(StringComparer.OrdinalIgnoreCase))
                {
                    CheckFormedTemplatePiece(report, template, nameof(template.Horizontals), profile, structural);
                }
            }
        }

        private static void CheckFormedTemplatePiece(
            CatalogValidationReport report,
            RackFrameTemplate template,
            string field,
            string pieceId,
            HashSet<string> structural)
        {
            if (string.IsNullOrWhiteSpace(pieceId) || !structural.Contains(pieceId.Trim()))
            {
                return;
            }

            report.Add(new CatalogValidationIssue(
                CatalogValidationSeverity.Error,
                CatalogValidationCategory.InvalidReference,
                "FORMED_TEMPLATE_STRUCTURAL_PIECE",
                "La plantilla de cabecera formada usa '" + pieceId.Trim() + "', que es una pieza de la cabecera estructural.",
                RackFrameTemplateProvider.TemplatesFile + ": " + Display(template.Id) + " / " + field));
        }

        // ---- Helpers ------------------------------------------------------------------------------------

        private static HashSet<string> BuildPieceIdSet(RackCatalog catalog)
        {
            var ids = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            AddIds(ids, catalog.PostProfiles);
            AddIds(ids, catalog.TrussProfiles);
            AddIds(ids, catalog.SpacerProfiles);
            AddIds(ids, catalog.BeamProfiles);
            AddIds(ids, catalog.BasePlates);
            AddIds(ids, catalog.Mensulas);
            AddIds(ids, catalog.FlowBedProfiles);
            AddIds(ids, catalog.SafetyElements);
            // Structural bolted cabecera (ADR-0053): its pieces are catalog pieces like any other.
            AddIds(ids, catalog.StructuralPostProfiles);
            AddIds(ids, catalog.StructuralTrussProfiles);
            AddIds(ids, catalog.StructuralBasePlates);
            AddIds(ids, catalog.LatticePlates);
            return ids;
        }

        private static IEnumerable<TEntry> Both<TEntry>(IEnumerable<TEntry> first, IEnumerable<TEntry> second)
            => (first ?? Enumerable.Empty<TEntry>()).Concat(second ?? Enumerable.Empty<TEntry>());

        private static HashSet<string> ToIdSet<TEntry>(IEnumerable<TEntry> entries) where TEntry : CatalogEntryBase
        {
            var ids = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            AddIds(ids, entries);
            return ids;
        }

        private static void AddIds<TEntry>(HashSet<string> ids, IEnumerable<TEntry> entries)
            where TEntry : CatalogEntryBase
        {
            if (entries == null)
            {
                return;
            }

            foreach (var entry in entries)
            {
                if (entry != null && !string.IsNullOrWhiteSpace(entry.Id))
                {
                    ids.Add(entry.Id.Trim());
                }
            }
        }

        private static string Key(params string[] parts) =>
            string.Join("|", parts.Select(part => (part ?? string.Empty).Trim().ToUpperInvariant()));

        private static string LayoutKey(ConnectionLayoutEntry row) =>
            Display(row.PieceId) + " / " + Display(row.ConnectionPointId) + " / " + Display(row.View);

        private static string BlockKey(BlockCatalogEntry block) =>
            Display(block.PieceId) + " @ " + Display(block.View);

        private static string Display(string value) =>
            string.IsNullOrWhiteSpace(value) ? "(vacío)" : value.Trim();
    }
}
