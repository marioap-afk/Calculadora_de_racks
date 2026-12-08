using System;
using System.Collections.Generic;
using RackCad.Application.Bom;
using RackCad.Application.Catalogs;
using RackCad.Application.Persistence;
using RackCad.Domain.RackFrames;

namespace RackCad.Application.RackFrames
{
    /// <summary>
    /// What can be done with a LOOSE cabecera — the «Cabecera N» that stands on its own in the drawing — whatever its
    /// construction (ADR-0053). The cabecera kind handler of the Plugin calls these for its BOM and its re-stamp, and
    /// the project population reader reads through the same entry, so "the handler accepts it" and "the population
    /// counts it" are one fact and cannot drift.
    ///
    /// Each function chooses the rule by <see cref="RackFrameConfiguration.Construction"/> BEFORE reaching a builder
    /// of the formed cabecera: those builders do not dispatch and refuse a structural one.
    /// </summary>
    public static class LooseCabecera
    {
        /// <summary>
        /// Reads a loose-cabecera design through the loose-cabecera entry: a formed cabecera or a structural bolted
        /// one. Throws <see cref="InvalidOperationException"/> with its reason when the design cannot be read.
        /// </summary>
        public static RackProject Read(string designJson) => new RackProjectStore().DeserializeLooseCabecera(designJson);

        /// <summary>True when <see cref="Read"/> yields a cabecera; false, never an exception, otherwise.</summary>
        public static bool TryRead(string designJson, out RackFrameConfiguration header)
        {
            header = null;

            try
            {
                header = Read(designJson)?.Header;
            }
            catch (Exception)
            {
                return false;
            }

            return header != null;
        }

        /// <summary>
        /// The bill of materials of a loose cabecera. A formed one is counted by <see cref="BomBuilder.Build"/>, exactly
        /// as before; a structural one is resolved and counted from its resolved model. Returns null, with the reasons
        /// in <paramref name="error"/>, when a structural cabecera does not resolve: there is no partial bill.
        /// </summary>
        public static BillOfMaterials BuildBom(RackFrameConfiguration header, RackCatalog catalog, out string error)
        {
            error = null;

            if (header == null)
            {
                return null;
            }

            if (header.Construction != FrameConstruction.StructuralBolted)
            {
                return BomBuilder.Build(header, catalog);
            }

            var resolution = Resolve(header, catalog);
            if (!resolution.IsResolved)
            {
                error = Reason(resolution.Reasons);
                return null;
            }

            return StructuralCabeceraBom.Build(resolution.Model, catalog);
        }

        /// <summary>Resolves a structural bolted cabecera; the single call every loose-cabecera consumer goes through.</summary>
        public static StructuralCabeceraResolution Resolve(RackFrameConfiguration header, RackCatalog catalog)
            => new StructuralCabeceraResolver().Resolve(header, catalog);

        /// <summary>The reasons of an unresolved cabecera as ONE message, for a command line or a blocked output.</summary>
        public static string Reason(IReadOnlyList<string> reasons)
            => reasons == null || reasons.Count == 0
                ? "La cabecera estructural no se pudo resolver."
                : "La cabecera estructural no se puede resolver: " + string.Join(" ", reasons);

        /// <summary>What RACKEDITAR says instead of opening the classic editor on a structural bolted cabecera.</summary>
        public const string ClassicEditNoticeText =
            "Esta cabecera es estructural atornillada: se edita en la ventana RackCad (comando RACKCAD), no en el editor clásico.";

        /// <summary>
        /// The notice RACKEDITAR gives INSTEAD of opening the classic editor: a structural bolted cabecera is edited
        /// only in the RackCad window (ADR-0053; the classic editor is Legacy, ADR-0052). Null for anything else — a
        /// formed cabecera goes on to the classic editor exactly as before, and so does a design that cannot be read,
        /// so the classic path reports its own failure as it always did.
        /// </summary>
        public static string ClassicEditNotice(string designJson)
        {
            return TryRead(designJson, out var header) && header.Construction == FrameConstruction.StructuralBolted
                ? ClassicEditNoticeText
                : null;
        }

        /// <summary>
        /// Re-stamps the design of a duplicated cabecera with the name of the copy. It keeps the construction: a
        /// structural cabecera goes back out in its own slot. Returns null, with <paramref name="error"/>, when the
        /// design cannot be read; a design that carries no cabecera comes back untouched.
        /// </summary>
        public static string Restamp(string designJson, string copyName, out string error)
        {
            error = null;
            var store = new RackProjectStore();
            RackProject project;

            try
            {
                project = store.DeserializeLooseCabecera(designJson);
            }
            catch (Exception ex)
            {
                error = ex.Message;
                return null;
            }

            if (project?.Header == null)
            {
                return designJson;
            }

            project.Header.Name = copyName;
            return store.Serialize(project);
        }
    }
}
