using System;
using System.Collections.Generic;
using System.Linq;
using RackCad.Application.CustomProperties;
using RackCad.Application.Persistence;
using RackCad.Application.ProjectVariables;
using RackCad.Application.Systems.Selective;
using RackCad.Application.Workspace;
using RackCad.Domain.Systems.Selective;

namespace RackCad.Application.VentanaRackCad
{
    /// <summary>A read of the page «Variables» (cuarta tanda, va): its number and the drawing it is for.</summary>
    public sealed record VariablesDoorRequest(long RequestId, SessionId Session);

    /// <summary>
    /// What RACKVARIABLESLEER read for the page «Variables»: the register, the sweep of the racks that RACKVARIABLES reads (in one
    /// transaction, without an undo mark) and the custom properties of the project. Plain values: the page projects them purely.
    /// </summary>
    public sealed record VariablesDoorRead(
        long RequestId,
        bool Read,
        ProjectVariablesReadResult Registry,
        IReadOnlyList<ProjectVariableScanEntry> Entries,
        CustomPropertiesReadResult ProjectProperties,
        string Reason)
    {
        /// <summary>The dimension styles of the drawing, for the list «Estilo de cota» (I-74 Lote 18); null when they were not read.</summary>
        public IReadOnlyList<string> DimensionStyles { get; init; }

        public static VariablesDoorRead Refused(long requestId, string reason)
            => new VariablesDoorRead(requestId, false, null, Array.Empty<ProjectVariableScanEntry>(), null, reason);

        /// <summary>The workspace RACKVARIABLES shows, from this same read.</summary>
        public ProjectVariablesWorkspace Workspace() => Workspace(SelectiveLinkedContext.WithoutProducts);

        /// <summary>The same, with the context of the decision (I-74 Lote 03, Proposal V3 §2.3).</summary>
        public ProjectVariablesWorkspace Workspace(SelectiveLinkedContext context)
            => ProjectVariablesWorkspace.Build(Registry, Entries ?? Array.Empty<ProjectVariableScanEntry>(), context);
    }

    /// <summary>
    /// What a change of the variables leaves to check in a rack without refusing it (I-74 Lote 03, Proposal V3 §8.3). With no
    /// <see cref="RackId"/> it is for the whole batch.
    /// </summary>
    public sealed record VariablesRackNotice(string RackId, string Text, string Name = null);

    /// <summary>
    /// «Actualizar» of the page «Variables» (VA-02): the whole draft, and what it was read over. <see cref="ProjectProperties"/> is the
    /// draft of the custom properties of the project (VA-06), or null when it does not change them. <see cref="ConfirmedRepairs"/> are the
    /// repairs the user confirmed, each with its source and its cause (I-74 Lote 03, Proposal V3 §8.2); null is the same as none.
    /// </summary>
    public sealed record VariablesDoorWrite(
        long RequestId,
        SessionId Session,
        string RegistryFingerprint,
        ProjectVariablesBatchRequest Batch,
        string PropertiesFingerprint,
        IReadOnlyList<CustomPropertyDraftEntry> ProjectProperties,
        IReadOnlyList<RepairDecisionObservation> ConfirmedRepairs = null);

    /// <summary>The answer of RACKVARIABLESAPLICAR: whether it wrote, what to tell, the racks it redrew and what each one leaves to check.</summary>
    public sealed record VariablesDoorWritten(long RequestId, bool Written, string Message, IReadOnlyList<string> RedrawnRackIds = null, int ViewsRedrawn = 0,
        string PropertiesError = null, IReadOnlyList<VariablesRackNotice> Notices = null, bool RegistryWritten = false);

    /// <summary>
    /// The door of the page «Variables» to the drawing (cuarta tanda, va). The same rules as the door of a rack: a number per request,
    /// the drawing it was made for, «Dejar de esperar» (<see cref="IRackCadRackDoorPort.Abandon"/>) and <see cref="IRackCadRackDoorPort.RequestStarted"/>
    /// when the write command took it. A window gets it only when its door to the racks also implements it.
    /// </summary>
    public interface IRackCadVariablesDoorPort : IRackCadRackDoorPort
    {
        RackCadClassicResult RequestVariables(VariablesDoorRequest request);

        RackCadClassicResult RequestVariablesUpdate(VariablesDoorWrite write);

        event Action<VariablesDoorRead> VariablesRead;

        event Action<VariablesDoorWritten> VariablesWritten;
    }

    /// <summary>What RACKVARIABLESAPLICAR may write, decided purely on the fresh read: the plan of the variables and the project collection.</summary>
    public sealed record VariablesWritePlan(
        bool CanWrite,
        MutationPlan Variables,
        CustomPropertiesDocument ProjectProperties,
        IReadOnlyList<string> RedrawnRackIds,
        string Reason,
        IReadOnlyList<VariablesRackNotice> Notices = null)
    {
        public static VariablesWritePlan Refused(string reason)
            => new VariablesWritePlan(false, MutationPlan.Empty, null, Array.Empty<string>(), reason);

        /// <summary>Whether the plan writes the register, and not only racks or properties.</summary>
        public bool ChangesRegistry => Variables.RegistryMutation.Kind != RegistryMutationKind.None;
    }

    /// <summary>The pure rules of the door of «Variables» (cuarta tanda, va), with their tests in Core.</summary>
    public static class VariablesDoorRules
    {
        /// <summary>
        /// A refusal of the drawing to a write of the page, as the page says it: «No se escribió nada» once, at the start when the reason does
        /// not already say it (smoke of I-74 Lote 04, OV-07: the reasons of the commit end with it, and the command added it again in front).
        /// </summary>
        public static string NothingWritten(string error)
        {
            var reason = string.IsNullOrWhiteSpace(error) ? "no había nada que aplicar." : error.Trim();
            return reason.IndexOf("no se escribió nada", StringComparison.OrdinalIgnoreCase) >= 0 ? reason : "No se escribió nada: " + reason;
        }

        public const string ChangedSinceRead =
            " cambió en el dibujo desde que se leyó la página (otra orden o un «U»): no se escribió nada. Descarta el borrador y vuelve a leer la página.";

        /// <summary>What the page read of the register, to compare with what the command reads again: its outcome and its persisted shape.</summary>
        public static string RegistryFingerprint(ProjectVariablesReadResult registry)
            => registry == null ? "none" : registry.Outcome + ":" + (ProjectVariableCloning.Canonical(registry.Document) ?? string.Empty);

        /// <summary>The same, for the custom properties of the project.</summary>
        public static string PropertiesFingerprint(CustomPropertiesReadResult properties) => CustomPropertiesBatch.Fingerprint(properties);

        /// <summary>
        /// Plans «Actualizar» of the page on the read of NOW: the register and the project collection must be the ones the page read, the
        /// batch must pass on the fresh sweep, and the project draft must apply. All or nothing: any refusal writes nothing.
        /// </summary>
        public static VariablesWritePlan PlanWrite(
            ProjectVariablesReadResult registry,
            IReadOnlyList<ProjectVariableScanEntry> entries,
            CustomPropertiesReadResult projectProperties,
            VariablesDoorWrite write)
            => PlanWrite(registry, entries, projectProperties, write, SelectiveLinkedContext.WithoutProducts);

        /// <summary>
        /// The same plan, with the context of the decision (I-74 Lote 03, Proposal V3 §8.2): the repairs must be the ones the user confirmed,
        /// and the plan brings what each rack leaves to check.
        /// </summary>
        public static VariablesWritePlan PlanWrite(
            ProjectVariablesReadResult registry, IReadOnlyList<ProjectVariableScanEntry> entries, CustomPropertiesReadResult projectProperties,
            VariablesDoorWrite write, SelectiveLinkedContext context)
        {
            if (write == null) return VariablesWritePlan.Refused("No hay un borrador que escribir.");
            if (!string.Equals(RegistryFingerprint(registry), write.RegistryFingerprint, StringComparison.Ordinal))
                return VariablesWritePlan.Refused("El registro de variables" + ChangedSinceRead);

            CustomPropertiesDocument properties = null;
            if (write.ProjectProperties != null)
            {
                if (!string.Equals(PropertiesFingerprint(projectProperties), write.PropertiesFingerprint, StringComparison.Ordinal))
                    return VariablesWritePlan.Refused("Las propiedades del proyecto" + ChangedSinceRead.Replace("cambió", "cambiaron"));
                var applied = CustomPropertiesBatch.Apply(projectProperties, write.ProjectProperties);
                if (!applied.Succeeded) return VariablesWritePlan.Refused("Propiedades del proyecto: " + applied.Error + " No se escribió nada.");
                properties = applied.Document;
            }

            var batch = ProjectVariablesBatch.Plan(registry, entries, write.Batch, context);
            if (!batch.IsSuccess)
                return VariablesWritePlan.Refused(batch.Errors[0].Text + " No se escribió nada.");

            // The repairs are the ones the user confirmed, with their sources and their causes, or nothing is written (I-74 Lote 03,
            // Proposal V3 §8.2). Both lists come in the order of their rack and their property.
            var confirmed = write.ConfirmedRepairs ?? Array.Empty<RepairDecisionObservation>();
            var planned = batch.Plan.PlanReadSet.RepairDecisionObservations;
            if (planned.Count != confirmed.Count || planned.Where((decision, i) => !decision.IsSameDecision(confirmed[i])).Any())
                return VariablesWritePlan.Refused("Los vínculos por reparar" + ChangedSinceRead.Replace("cambió", "cambiaron"));
            if (batch.Plan.IsEmpty && properties == null) return VariablesWritePlan.Refused("El borrador no cambia nada del dibujo.");
            return new VariablesWritePlan(true, batch.Plan, properties, batch.RedrawnRackIds, null, NoticesOf(batch.Plan, registry, context));
        }

        /// <summary>
        /// What each rack of the plan leaves to check (I-74 Lote 03, Proposal V3 §8.3); it never refuses the write. Both sides are resolved
        /// again from their documents, never from what the plan carries to draw: the rows that name the posts impose the depth of the fondo
        /// on the cabeceras of the system they get (ARQ-43-10), so they get one of their own.
        /// </summary>
        private static IReadOnlyList<VariablesRackNotice> NoticesOf(MutationPlan plan, ProjectVariablesReadResult registry, SelectiveLinkedContext context)
        {
            var read = UsableProjectVariablesRegistry.Accredit(registry);
            var written = plan.RegistryMutation.Kind == RegistryMutationKind.None
                ? read.Registry
                : UsableProjectVariablesRegistry.Accredit(ProjectVariablesReadResult.Readable(plan.RegistryMutation.ApplyTo(read.Document))).Registry;
            var notices = new List<VariablesRackNotice>();
            foreach (var rack in plan.RackMutations)
            {
                SelectivePalletDesign Candidate() => new SelectiveEffectiveDesignResolver().ResolveAgainst(rack.AuthoredOutput, written, context).Design;
                SelectiveRackSystem SystemOf(SelectivePalletDesign design) => new SelectiveGeometryResolver().Resolve(design, context.Products);

                string PostOf(int key) => SelectiveSafetyRows.Build(SystemOf(Candidate()), context.Products).FirstOrDefault(row => row.DeflectorKey == key)?.Post;

                var text = SelectiveChangeReview.UnverifiedText;
                try
                {
                    var previous = RegistryCommit.PreviousOf(rack.Destinations[0].Authored, read.Registry, context, out _, out _);
                    var candidate = Candidate();
                    if (previous != null && RegistryCommit.SameEffectives(previous, candidate, context)) continue;
                    if (!context.HasProducts || !SelectiveSplitFitGuard.HasCatalog(context.Products))
                        return new[] { new VariablesRackNotice(null, SelectiveChangeReview.UnverifiedText) };
                    if (previous != null)
                        text = SelectiveChangeReview.Of(new SelectiveChangeState(previous, SystemOf(previous)),
                            new SelectiveChangeState(candidate, SystemOf(candidate), DeflectorPost: PostOf), context).NoticeText();
                }
                catch (Exception)
                {
                    // The plan is already decided, and a piece the catalogue lacks stops a measure with whatever the builder of that piece
                    // throws: the rack keeps the text of what could not be checked and the write goes on.
                }

                if (text != null) notices.Add(new VariablesRackNotice(rack.RackId, text, rack.AuthoredOutput.Name));
            }

            // I-74 Lote 15 (ADR-0064): the Dinámicos, with the change of their structure and what rebuilding them left to say.
            foreach (var rack in plan.LinkedMutations)
            {
                var text = string.Join(" ", new[] { rack.Before.StructureNotice(rack.Output), rack.Report }.Where(part => part != null));
                if (text.Length > 0) notices.Add(new VariablesRackNotice(rack.RackId, text, rack.Name));
            }

            return notices;
        }

        /// <summary>The notices of the racks as one text, each as the page says it; null when there is none.</summary>
        public static string WarningOf(IReadOnlyList<VariablesRackNotice> notices)
            => notices is not { Count: > 0 } ? null : string.Join(" ", notices.Select(notice => notice.RackId == null ? notice.Text
                : (string.IsNullOrWhiteSpace(notice.Name) ? "un rack sin nombre" : notice.Name.Trim()) + ": " + notice.Text));

        /// <summary>The answer to a write: the racks it redrew, by number, and that one «U» undoes it all.</summary>
        public static VariablesDoorWritten AnswerForWrite(long requestId, bool variablesWritten, IReadOnlyList<string> redrawnRacks, int viewsRedrawn,
            bool propertiesWritten, string propertiesError, IReadOnlyList<VariablesRackNotice> notices = null, bool registryWritten = false)
        {
            var racks = redrawnRacks ?? Array.Empty<string>();
            var written = variablesWritten ? notices : null; // of what was not written there is nothing to check
            if (propertiesError != null)
            {
                return new VariablesDoorWritten(requestId, variablesWritten, variablesWritten
                    ? "AutoCAD escribió las variables, pero no las propiedades del proyecto: " + propertiesError + " Las propiedades siguen sin escribir."
                    : "No se escribió nada: " + propertiesError, variablesWritten ? racks : Array.Empty<string>(), viewsRedrawn, propertiesError, written, registryWritten);
            }

            return new VariablesDoorWritten(requestId, variablesWritten || propertiesWritten,
                "AutoCAD escribió el borrador de «Variables»" + (racks.Count == 0
                    ? " sin redibujar ningún rack"
                    : " y redibujó " + racks.Count + (racks.Count == 1 ? " rack" : " racks") + " (" + viewsRedrawn + (viewsRedrawn == 1 ? " vista" : " vistas") + ")")
                + ". Un «U» en AutoCAD lo deshace todo.", racks, viewsRedrawn, Notices: written, RegistryWritten: registryWritten);
        }
    }
}
