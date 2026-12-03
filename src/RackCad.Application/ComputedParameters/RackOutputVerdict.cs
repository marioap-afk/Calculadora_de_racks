using System;
using RackCad.Application.Bom;
using RackCad.Application.Catalogs;
using RackCad.Application.Persistence;
using RackCad.Application.RackFrames;
using RackCad.Application.Systems.Dynamic;
using RackCad.Application.Systems.PushBack;
using RackCad.Application.Systems.Selective;
using RackCad.Domain.RackFrames;

namespace RackCad.Application.ComputedParameters
{
    /// <summary>Resultado de la puerta de salida (I-63 D-27).</summary>
    public enum RackOutputVerdictKind
    {
        Allow = 1,
        Deny = 2,
        Undetermined = 3,
    }

    /// <summary>Razones cerradas de un veredicto <c>Undetermined</c> (D-27).</summary>
    public enum RackOutputUndeterminedReason
    {
        DesignUnreadable = 1,
        CatalogUnavailable = 2,
        ResolveFailed = 3,
    }

    /// <summary><c>Allow | Deny(motivo) | Undetermined(razon)</c>. El motivo del <c>Deny</c> lo redacta <see cref="RackBomOutputGate"/>.</summary>
    public sealed class RackOutputDecision
    {
        private RackOutputDecision(
            RackOutputVerdictKind kind, string denyReason, RackOutputUndeterminedReason? undeterminedReason)
        {
            Kind = kind;
            DenyReason = denyReason;
            UndeterminedReason = undeterminedReason;
        }

        public RackOutputVerdictKind Kind { get; }

        /// <summary>El motivo de bloqueo. Solo con <see cref="RackOutputVerdictKind.Deny"/>.</summary>
        public string DenyReason { get; }

        /// <summary>La razon de indeterminacion. Solo con <see cref="RackOutputVerdictKind.Undetermined"/>.</summary>
        public RackOutputUndeterminedReason? UndeterminedReason { get; }

        public static RackOutputDecision Allow { get; } = new RackOutputDecision(RackOutputVerdictKind.Allow, null, null);

        public static RackOutputDecision Deny(string reason)
        {
            if (string.IsNullOrWhiteSpace(reason))
            {
                throw new ArgumentException("Un Deny lleva su motivo.", nameof(reason));
            }

            return new RackOutputDecision(RackOutputVerdictKind.Deny, reason, null);
        }

        public static RackOutputDecision Undetermined(RackOutputUndeterminedReason reason)
            => new RackOutputDecision(RackOutputVerdictKind.Undetermined, null, reason);

        public override string ToString()
            => Kind == RackOutputVerdictKind.Deny ? "Deny(" + DenyReason + ")"
                : Kind == RackOutputVerdictKind.Undetermined ? "Undetermined(" + UndeterminedReason + ")"
                : Kind.ToString();
    }

    /// <summary>
    /// La autoridad UNICA de la puerta de salida (I-63 D-27, E6): es la unica composicion de
    /// <c>PushBackResolver</c> y <see cref="RackBomOutputGate"/> para decidir si un rack puede cotizarse. La consumen
    /// la poblacion de I-63 (<see cref="Evaluate"/>) y el handler de Push Back (<see cref="HandlerBlockedReason"/>).
    /// </summary>
    public static class RackOutputVerdict
    {
        /// <summary>
        /// <c>RackOutputVerdict(kindToken, designJson, CatalogInput)</c>. Solo Push Back lee el diseno; los demas kinds
        /// son <c>Allow</c> sin leer nada. Una excepcion del <i>store</i> es «ilegible» (D-26); una del resolver o de
        /// la puerta es <c>ResolveFailed</c>.
        /// </summary>
        public static RackOutputDecision Evaluate(string kindToken, string designJson, RackCatalogInput catalog)
        {
            if (catalog == null)
            {
                throw new ArgumentNullException(nameof(catalog));
            }

            if (string.Equals(kindToken, RackEmbedDocument.KindCabecera, StringComparison.Ordinal))
            {
                return EvaluateCabecera(designJson, catalog);
            }

            var embeddedCabeceras = designJson?.IndexOf("\"CabeceraVersion\"", StringComparison.OrdinalIgnoreCase) >= 0;
            if (kindToken == RackEmbedDocument.KindSelective || kindToken == RackEmbedDocument.KindDynamic)
            {
                return embeddedCabeceras ? EvaluateEmbedded(kindToken, designJson, catalog) : RackOutputDecision.Allow;
            }
            if (!string.Equals(kindToken, RackEmbedDocument.KindPushBack, StringComparison.Ordinal))
            {
                return RackOutputDecision.Allow;
            }

            RackProject project;
            try
            {
                project = new RackProjectStore().Deserialize(designJson);
            }
            catch (Exception)
            {
                return RackOutputDecision.Undetermined(RackOutputUndeterminedReason.DesignUnreadable);
            }

            if (project?.PushBackDesign == null)
            {
                return RackOutputDecision.Undetermined(RackOutputUndeterminedReason.DesignUnreadable);
            }

            if (!catalog.IsLoaded)
            {
                return RackOutputDecision.Undetermined(RackOutputUndeterminedReason.CatalogUnavailable);
            }

            try
            {
                var system = new PushBackResolver(catalog.Catalog).Resolve(project.PushBackDesign);
                var reason = RackBomOutputGate.For(system).Reason;
                if (reason != null) return RackOutputDecision.Deny(reason);
                return embeddedCabeceras ? ValidateEmbeddedBom(() => PushBackBomBuilder.Build(system, catalog.Catalog))
                    : RackOutputDecision.Allow;
            }
            catch (Exception)
            {
                return RackOutputDecision.Undetermined(RackOutputUndeterminedReason.ResolveFailed);
            }
        }

        private static RackOutputDecision EvaluateEmbedded(string kindToken, string json, RackCatalogInput catalog)
        {
            if (!catalog.IsLoaded)
            {
                return RackOutputDecision.Undetermined(RackOutputUndeterminedReason.CatalogUnavailable);
            }

            if (kindToken == RackEmbedDocument.KindSelective)
            {
                SelectivePalletDesignDocument document;
                try
                {
                    document = new SelectivePalletDesignStore().Deserialize(json);
                }
                catch (InvalidOperationException)
                {
                    return RackOutputDecision.Undetermined(RackOutputUndeterminedReason.DesignUnreadable);
                }
                return ValidateEmbeddedBom(() => SelectiveBomBuilder.Build(
                    new SelectiveGeometryResolver().Resolve(document.ToDomain(), catalog.Catalog), catalog.Catalog));
            }

            RackProject project;
            try
            {
                project = new RackProjectStore().Deserialize(json);
            }
            catch (InvalidOperationException)
            {
                return RackOutputDecision.Undetermined(RackOutputUndeterminedReason.DesignUnreadable);
            }
            if (project?.DynamicDesign == null)
            {
                return RackOutputDecision.Undetermined(RackOutputUndeterminedReason.DesignUnreadable);
            }
            return ValidateEmbeddedBom(() => SystemBomBuilder.Build(
                new DynamicRackSystemResolver(catalog.Catalog).Resolve(project.DynamicDesign).System, catalog.Catalog));
        }

        private static RackOutputDecision ValidateEmbeddedBom(Func<BillOfMaterials> build)
        {
            try
            {
                build();
                return RackOutputDecision.Allow;
            }
            catch (InvalidOperationException ex)
            {
                return RackOutputDecision.Deny(ex.Message);
            }
            catch (Exception)
            {
                return RackOutputDecision.Undetermined(RackOutputUndeterminedReason.ResolveFailed);
            }
        }

        /// <summary>
        /// La rama de <c>cabecera</c> (I-72, ADR-0053, que extiende D-27). Sigue siendo ESTA la unica composicion de la
        /// puerta: el handler de cabecera delega aqui y no compone nada. Solo cambia el resultado de un diseno que se
        /// lee como cabecera ESTRUCTURAL: se resuelve, y sin motivos es <c>Allow</c>, con motivos <c>Deny</c> con el
        /// motivo, y sin catalogo o con una excepcion <c>Undetermined</c>. Cualquier otro diseno de cabecera —formada
        /// o ilegible— sigue en <c>Allow</c> sin leer mas, como antes.
        /// </summary>
        private static RackOutputDecision EvaluateCabecera(string designJson, RackCatalogInput catalog)
        {
            if (!LooseCabecera.TryRead(designJson, out var header) || header.Construction != FrameConstruction.StructuralBolted)
            {
                return RackOutputDecision.Allow;
            }

            if (!catalog.IsLoaded)
            {
                return RackOutputDecision.Undetermined(RackOutputUndeterminedReason.CatalogUnavailable);
            }

            try
            {
                var resolution = LooseCabecera.Resolve(header, catalog.Catalog);
                return resolution.IsResolved
                    ? RackOutputDecision.Allow
                    : RackOutputDecision.Deny(LooseCabecera.Reason(resolution.Reasons));
            }
            catch (Exception)
            {
                return RackOutputDecision.Undetermined(RackOutputUndeterminedReason.ResolveFailed);
            }
        }

        /// <summary>
        /// La via del handler (D-27): normaliza <c>catalog == null</c> a un catalogo VACIO cargado, como hacia
        /// <c>PushBackResolver</c> con <c>catalog ?? new RackCatalog()</c>, y corresponde <c>Deny(m) → m</c>,
        /// <c>Allow → null</c> y <c>Undetermined → null</c> (<i>fail-open</i>). Nunca produce <c>LoadFailed</c>.
        /// </summary>
        public static string HandlerBlockedReason(string kindToken, string designJson, RackCatalog catalog)
        {
            var decision = Evaluate(kindToken, designJson, RackCatalogInput.Loaded(catalog ?? new RackCatalog()));
            return decision.Kind == RackOutputVerdictKind.Deny ? decision.DenyReason : null;
        }
    }
}
