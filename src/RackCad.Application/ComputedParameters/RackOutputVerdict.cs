using System;
using RackCad.Application.Bom;
using RackCad.Application.Catalogs;
using RackCad.Application.Persistence;
using RackCad.Application.ProjectVariables;
using RackCad.Application.RackFrames;
using RackCad.Application.Systems.Dynamic;
using RackCad.Application.Systems.PushBack;
using RackCad.Application.Systems.Selective;
using RackCad.Application.Systems.Shared;
using RackCad.Domain.RackFrames;
using RackCad.Domain.Systems.Selective;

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
    /// La autoridad UNICA de la puerta de salida (I-63 D-27, E6; ADR-0053 decision 6; ADR-0054 decision 4): es la
    /// unica composicion de <c>PushBackResolver</c> y <see cref="RackBomOutputGate"/>, y de la lectura de los demas
    /// kinds, para decidir si un rack puede cotizarse. La consumen la poblacion de I-63 (<see cref="Evaluate"/>) y
    /// los handlers de los cuatro kinds (<see cref="HandlerBlockedReason"/>).
    /// </summary>
    public static class RackOutputVerdict
    {
        /// <summary>
        /// <c>RackOutputVerdict(kindToken, designJson, CatalogInput)</c>. Push Back y la cabecera suelta leen el diseno.
        /// Un Selectivo o un Dinamico solo se leen en la linea estructural (ADR-0054); por debajo son <c>Allow</c> sin
        /// leer nada, y cualquier otro kind tambien. Una excepcion del <i>store</i> es «ilegible» (D-26); una del
        /// resolver o de la puerta es <c>ResolveFailed</c>. Al producir el rack, solo un
        /// <see cref="RackOutputBlockedException"/> es un <c>Deny</c>.
        /// </summary>
        public static RackOutputDecision Evaluate(string kindToken, string designJson, RackCatalogInput catalog)
            => Evaluate(kindToken, designJson, catalog, null);

        /// <summary>
        /// The same, with the register of the drawing (I-74 Lote 07, re-revisión, B): a Selectivo on the structural line is judged as it is
        /// drawn, with its links resolved against <paramref name="projectVariables"/>, so a larguero its variable governs is judged by what
        /// the variable says and not by the literal kept from before the link. Without the register, or when a link does not resolve, it is
        /// judged by its literals, as before; the BOM of the rack says then why it cannot. A Dinámico and a Push Back, the same (Lotes 15 and 17, ADR-0064).
        /// </summary>
        public static RackOutputDecision Evaluate(string kindToken, string designJson, RackCatalogInput catalog, ProjectVariablesDocument projectVariables)
        {
            if (catalog == null)
            {
                throw new ArgumentNullException(nameof(catalog));
            }

            if (string.Equals(kindToken, RackEmbedDocument.KindCabecera, StringComparison.Ordinal))
            {
                return EvaluateCabecera(designJson, catalog, projectVariables);
            }

            var selective = string.Equals(kindToken, RackEmbedDocument.KindSelective, StringComparison.Ordinal);
            var dynamic = string.Equals(kindToken, RackEmbedDocument.KindDynamic, StringComparison.Ordinal);
            if (!selective && !dynamic && !string.Equals(kindToken, RackEmbedDocument.KindPushBack, StringComparison.Ordinal))
            {
                return RackOutputDecision.Allow;
            }

            // ADR-0054: a rack carries structural cabeceras only on its structural LINE, and the line is one field of
            // the stored design. Below it the answer of D-27 stands: a Selectivo and a Dinámico are Allow, read or not.
            var structural = StructuralRack.IsOnStructuralLine(designJson);
            if (selective || dynamic)
            {
                return structural ? EvaluateStructural(selective, designJson, catalog, projectVariables) : RackOutputDecision.Allow;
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
                var system = new PushBackResolver(catalog.Catalog).Resolve(
                    AsDrawn(project.PushBackDesign, projectVariables, (design, variables) => PushBackEffectiveDesign.ResolveDocument(design, variables, catalog.Catalog).Design));
                var reason = RackBomOutputGate.For(system).Reason;
                if (reason != null) return RackOutputDecision.Deny(reason);
                return structural ? Produce(() => PushBackBomBuilder.Build(system, catalog.Catalog))
                    : RackOutputDecision.Allow;
            }
            catch (Exception)
            {
                return RackOutputDecision.Undetermined(RackOutputUndeterminedReason.ResolveFailed);
            }
        }

        /// <summary>A Selectivo or a Dinámico on the structural line: it is produced, and what blocks it is its reason.</summary>
        private static RackOutputDecision EvaluateStructural(bool selective, string json, RackCatalogInput catalog, ProjectVariablesDocument projectVariables)
        {
            if (!catalog.IsLoaded)
            {
                return RackOutputDecision.Undetermined(RackOutputUndeterminedReason.CatalogUnavailable);
            }

            if (selective)
            {
                SelectivePalletDesignDocument document;
                SelectivePalletDesign design;
                try
                {
                    document = new SelectivePalletDesignStore().Deserialize(json);
                    design = document.ToDomain();
                }
                catch (Exception)
                {
                    return RackOutputDecision.Undetermined(RackOutputUndeterminedReason.DesignUnreadable);
                }

                // I-74 §5.1, sitio 2: un estructural con la entrada del peralte no se produce; su motivo lo bloquea.
                var refusal = SelectiveFormedOnlyBinding.Refusal(document);
                if (refusal != null)
                {
                    return RackOutputDecision.Deny(refusal);
                }

                // I-74 Lote 07 (re-revisión, B): with the register, the design as drawn.
                if (projectVariables != null && document.PropertyValues is { Count: > 0 })
                {
                    try
                    {
                        var resolution = new SelectiveEffectiveDesignResolver().Resolve(document, projectVariables, SelectiveLinkedContext.Of(catalog.Catalog));
                        if (resolution.IsSuccess) design = resolution.Design;
                    }
                    catch (Exception)
                    {
                        // Judged by its literals, as without the register.
                    }
                }

                return Produce(() => SelectiveBomBuilder.Build(
                    new SelectiveGeometryResolver().Resolve(design, catalog.Catalog), catalog.Catalog));
            }

            RackProject project;
            try
            {
                project = new RackProjectStore().Deserialize(json);
            }
            catch (Exception)
            {
                return RackOutputDecision.Undetermined(RackOutputUndeterminedReason.DesignUnreadable);
            }

            if (project?.DynamicDesign == null)
            {
                return RackOutputDecision.Undetermined(RackOutputUndeterminedReason.DesignUnreadable);
            }

            var drawn = AsDrawn(project.DynamicDesign, projectVariables, (design, variables) => DynamicEffectiveDesign.ResolveDocument(design, variables, catalog.Catalog).Design);
            return Produce(() => SystemBomBuilder.Build(
                new DynamicRackSystemResolver(catalog.Catalog).Resolve(drawn).System, catalog.Catalog));
        }

        /// <summary>
        /// I-74 Lote 15: with the register, the design as drawn; without it, or when a link gives no value, it is judged by the stored numbers.
        /// </summary>
        private static TDesign AsDrawn<TDesign>(TDesign stored, ProjectVariablesDocument projectVariables, Func<TDesign, ProjectVariablesDocument, TDesign> resolve)
            where TDesign : class
        {
            if (projectVariables == null) return stored;
            try
            {
                return resolve(stored, projectVariables) ?? stored;
            }
            catch (Exception)
            {
                return stored;
            }
        }

        /// <summary>
        /// Produces the bill of the rack, which is what this gate guards. Only a
        /// <see cref="RackOutputBlockedException"/> is a reason: any other failure is Undetermined, never a Deny that
        /// shows the text of an unrelated exception as if it were a rule.
        /// </summary>
        internal static RackOutputDecision Produce(Func<BillOfMaterials> build)
        {
            try
            {
                build();
                return RackOutputDecision.Allow;
            }
            catch (RackOutputBlockedException ex)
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
        /// o ilegible— sigue en <c>Allow</c> sin leer mas, como antes. Con vinculos (I-74 Lote 20) se juzga como se dibuja: una variable puede dar
        /// el tipo.
        /// </summary>
        private static RackOutputDecision EvaluateCabecera(string designJson, RackCatalogInput catalog, ProjectVariablesDocument projectVariables)
        {
            if (!LooseCabecera.TryRead(designJson, out var header)) return RackOutputDecision.Allow;
            if (catalog.IsLoaded && header.ValueLinks.Count > 0)
                header = AsDrawn(header, projectVariables, (design, variables) => CabeceraEffectiveDesign.ResolveDocument(design, variables, catalog.Catalog).Design);
            if (header.Construction != FrameConstruction.StructuralBolted) return RackOutputDecision.Allow;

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
            => HandlerBlockedReason(kindToken, designJson, catalog, null);

        /// <summary>The same, with the register of the drawing (I-74 Lote 07, re-revisión, B): a Selectivo is judged as it is drawn.</summary>
        public static string HandlerBlockedReason(string kindToken, string designJson, RackCatalog catalog, ProjectVariablesDocument projectVariables)
        {
            var decision = Evaluate(kindToken, designJson, RackCatalogInput.Loaded(catalog ?? new RackCatalog()), projectVariables);
            return decision.Kind == RackOutputVerdictKind.Deny ? decision.DenyReason : null;
        }
    }
}
