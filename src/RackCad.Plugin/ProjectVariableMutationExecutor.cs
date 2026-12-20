using System;
using System.Collections.Generic;
using System.Linq;
using Autodesk.AutoCAD.ApplicationServices;
using Autodesk.AutoCAD.DatabaseServices;
using RackCad.Application.Catalogs;
using RackCad.Application.Diagnostics;
using RackCad.Application.Drawing;
using RackCad.Application.Persistence;
using RackCad.Application.ProjectVariables;
using RackCad.Application.Systems.Selective;
using RackCad.Application.Systems.Shared;
using RackCad.Application.VentanaRackCad;
using RackCad.Plugin.Drawing;
using RackCad.Plugin.Systems.Selective;
using RackCad.Plugin.Systems.Shared;

namespace RackCad.Plugin
{
    /// <summary>How an execution ended.</summary>
    internal enum MutationExecutionOutcome
    {
        Applied = 1,

        /// <summary>The plan was empty. A blocked operation reaches here and writes nothing, by design.</summary>
        NothingToDo = 2,

        /// <summary>Nothing was written. Not "part of it": nothing.</summary>
        Aborted = 3,
    }

    /// <summary>What the execution did, in terms a caller can report to the user.</summary>
    internal sealed class MutationExecutionResult
    {
        private MutationExecutionResult(
            MutationExecutionOutcome outcome, int racksTouched, int viewsRedrawn, bool registryWritten, string error)
        {
            Outcome = outcome;
            RacksTouched = racksTouched;
            ViewsRedrawn = viewsRedrawn;
            RegistryWritten = registryWritten;
            Error = error;
        }

        internal MutationExecutionOutcome Outcome { get; }

        internal int RacksTouched { get; }

        internal int ViewsRedrawn { get; }

        internal bool RegistryWritten { get; }

        /// <summary>Null unless the execution was aborted.</summary>
        internal string Error { get; }

        internal bool IsApplied => Outcome == MutationExecutionOutcome.Applied;

        internal static MutationExecutionResult Applied(int racksTouched, int viewsRedrawn, bool registryWritten)
            => new MutationExecutionResult(
                MutationExecutionOutcome.Applied, racksTouched, viewsRedrawn, registryWritten, null);

        internal static MutationExecutionResult NothingToDo()
            => new MutationExecutionResult(MutationExecutionOutcome.NothingToDo, 0, 0, false, null);

        internal static MutationExecutionResult Aborted(string error)
            => new MutationExecutionResult(MutationExecutionOutcome.Aborted, 0, 0, false, error);
    }

    /// <summary>
    /// Writes a <see cref="MutationPlan"/> to the drawing — the register and every affected rack — as ONE unit.
    ///
    /// <para>
    /// It is a service and not a user surface: the operations that build plans, and the way a user reaches
    /// them, belong to later gates. Keeping the writing separate from the deciding is what makes the promise
    /// checkable, because this file is allowed to contain no decision at all.
    /// </para>
    /// <para>
    /// <b>It never replans.</b> The plan already said what must change and against which views; recomputing
    /// the effective design, the scope or the preflight here would mean the thing executed is no longer the
    /// thing that was approved — and "zero mutation on failure" would stop being provable.
    /// </para>
    /// <para>The shape is PREPARE / MUTATE / POST, and the split is not stylistic:</para>
    /// <list type="bullet">
    /// <item><b>PREPARE</b> resolves the geometry and imports the block definitions the plans need. Importing
    /// mutates the database on its own account, so it cannot happen inside a transaction that is supposed to
    /// be one atomic unit over many racks.</item>
    /// <item><b>MUTATE</b> opens ONE transaction for the register and every view of every rack, and confirms
    /// it once. A per-block transaction would leave a half-propagated drawing on the first failure.</item>
    /// <item><b>POST</b> purges what the redefinitions orphaned, gives each redrawn frontal the name «Actualizar» gives it (a
    /// count of fondos changes it; best effort, outside the atomic unit, as in the editor), and regenerates ONCE — and only if
    /// something was actually redrawn: an operation that touches only the register draws nothing.</item>
    /// </list>
    /// <para>
    /// The envelope is composed PER SIBLING. Every view of a rack carries the same design JSON — that is what
    /// makes them one rack — but each keeps its OWN envelope, with the unknown fields and the schema version
    /// that block was written with (I-11). Composing one envelope and copying it to every view would destroy
    /// exactly what the composer exists to preserve.
    /// </para>
    /// <para>
    /// Physical validation is NOT closed by this file: no suite loads the Plugin (ADR-0003) and the CI has no
    /// AutoCAD. What is fixed here in source guards is ownership and order; that the drawing ends up right is
    /// owned by G16.
    /// </para>
    /// </summary>
    internal static partial class ProjectVariableMutationExecutor
    {
        /// <summary>How one prepared view is written. Each facade owns its own caller-owned primitive (G9.1).</summary>
        private delegate LateralHeaderDrawOutcome ViewWriter(
            Database database,
            Transaction transaction,
            PreparedViewRedraw prepared,
            out IReadOnlyCollection<ObjectId> staleDefinitions);

        /// <summary>One view, ready to be written, and the facade that writes it.</summary>
        private sealed class PreparedDestination
        {
            internal PreparedDestination(PreparedViewRedraw prepared, ViewWriter write)
            {
                Prepared = prepared;
                Write = write;
            }

            internal PreparedViewRedraw Prepared { get; }

            internal ViewWriter Write { get; }
        }

        internal static MutationExecutionResult Execute(Document document, MutationPlan plan)
        {
            var catalog = RackCatalogLoader.Load();
            return Execute(document, plan, catalog);
        }

        /// <summary>The same with the products the plan was made with: the order loads them once (I-74 Lote 03, Proposal V3 §2.3).</summary>
        internal static MutationExecutionResult Execute(Document document, MutationPlan plan, RackCatalog catalog) => Execute(document, plan, catalog, false);

        /// <summary>
        /// The same for the caller that planned the templates of the drawing with these variables, writes the ones that follow them and says the rest
        /// (<paramref name="templatesPlanned"/>, I-74 Lote 21, ADR-0066). Any other caller would leave them behind, so a plan that moves one of them
        /// writes nothing.
        /// </summary>
        internal static MutationExecutionResult Execute(Document document, MutationPlan plan, RackCatalog catalog, bool templatesPlanned)
        {
            if (document == null)
            {
                return MutationExecutionResult.Aborted("No hay un dibujo activo en AutoCAD.");
            }

            if (plan == null || plan.IsEmpty)
            {
                return MutationExecutionResult.NothingToDo();
            }

            var database = document.Database;
            var prepared = new List<PreparedDestination>();
            var erasing = new List<ObjectId>(); // I-74 Lote 08: the views of what a count of the structure takes away
            var renaming = new List<(ObjectId BlockId, string Name)>(); // I-74 Lote 08: each frontal, with the name «Actualizar» gives it

            try
            {
                using (document.LockDocument())
                {
                    // ==================================================== PREPARE
                    foreach (var rack in plan.RackMutations)
                    {
                        var views = RackCommandSupport.FindRackBlocks(document, rack.RackId);
                        var present = new List<string>();

                        foreach (var found in views)
                        {
                            // The handle is the definition's physical name. It is read straight off the id, so
                            // naming the views costs no transaction of its own.
                            present.Add(found.BlockId.Handle.ToString());
                        }

                        // The drawing may have moved since the plan was built. Whether the difference is
                        // executable is a pure question, and it is answered before anything is written.
                        var binding = MutationDestinationBinding.Bind(rack.RackId, rack.Destinations, present);

                        if (!binding.IsBound)
                        {
                            return MutationExecutionResult.Aborted(binding.Error);
                        }

                        var name = rack.AuthoredOutput == null ? null : rack.AuthoredOutput.Name;
                        var system = new SelectiveGeometryResolver().Resolve(rack.EffectiveOutput, catalog);
                        system.Name = name;

                        // ONE serialization per rack: the design JSON is identical across the views, and only
                        // the envelope differs. Serializing per view would also promote the sticky schema once
                        // per view — the same work, done N times, on N copies of the same document.
                        var designJson = new SelectivePalletDesignStore().Serialize(rack.AuthoredOutput);

                        var fondoCount = SelectiveDepthLayout.Count(system);
                        IReadOnlyList<SelectiveCorte> cortes = null;
                        var orphans = new List<ObjectId>();

                        foreach (var view in views)
                        {
                            var embed = view.Embed;
                            var decoded = RackCommandSupport.DecodeView(embed);
                            var isLateral = decoded.HasAddress
                                ? decoded.Address.Kind == DimensionViewKind.Lateral
                                : embed != null
                                  && RackViewCodec.TryDecodeViewKind(embed.View, out var tokenKind)
                                  && tokenKind == DimensionViewKind.Lateral;
                            var isPlanta = decoded.HasAddress && decoded.Address.Kind == DimensionViewKind.Planta;

                            // A legacy frontal block with Section = -1 draws fondo 0 (same reading as the editor).
                            // I-78: with the side of the fondo it shows, as the editor reads it.
                            var shown = decoded.HasAddress && decoded.Address.Variant.Kind == RackViewVariantKind.Fondo
                                ? decoded.Address
                                : RackViewAddress.Fondo(0);
                            var fondo = shown.Variant.Index;
                            SelectiveCorte corte = null;

                            if (isLateral)
                            {
                                cortes = cortes ?? new SelectiveLateralBuilder().Cortes(system, catalog);
                                var availability = RackViewAvailability.Evaluate(
                                    decoded,
                                    new SelectiveViewAvailabilityFacts(
                                        fondoCount, System.Linq.Enumerable.Select(cortes, item => item.PostIndex)));
                                corte = availability.Status == RackViewAvailabilityStatus.Available
                                    ? FindCorte(cortes, decoded.Address.Variant.Index)
                                    : null;

                                if (corte == null)
                                {
                                    // I-74 Lote 08 (ADR-0060 §4): a count of the structure took its post away. As «Actualizar»
                                    // does, the view leaves with it, erased in the same transaction as the rest (MUTATE): a
                                    // view that cannot be drawn is never left with the old value.
                                    orphans.Add(view.BlockId);
                                    continue;
                                }
                            }
                            else if (!isPlanta && RackViewAvailability.Evaluate(
                                         decoded,
                                         new SelectiveViewAvailabilityFacts(fondoCount, Array.Empty<int>())).Status
                                     == RackViewAvailabilityStatus.VariantNotPresent)
                            {
                                orphans.Add(view.BlockId); // its fondo left (I-74 Lote 08): erased in MUTATE, as above
                                continue;
                            }

                            var payload = new RackEmbedStore().Serialize(
                                RackEmbedComposer.Compose(
                                    view.Embed,
                                    RackEmbedDocument.KindSelective,
                                    rack.RackId,
                                    name,
                                    isLateral
                                        ? RackEmbedDocument.ViewLateral
                                        : isPlanta ? RackEmbedDocument.ViewPlanta
                                        : RackViewCodec.Encode(RackCad.Domain.Systems.Shared.RackSystemKind.SelectiveRack, shown).View,
                                    isPlanta ? -1 : isLateral ? embed.Section : fondo,
                                    designJson));

                            if (isLateral)
                            {
                                var lateral = new LateralHeaderDrawService();
                                prepared.Add(new PreparedDestination(
                                    lateral.PrepareCorteRedraw(
                                        database, view.BlockId, corte.Cabecera, payload, corte.Largueros, catalog),
                                    lateral.RedrawInTransaction));
                            }
                            else if (isPlanta)
                            {
                                var planta = new SelectivePlantaDrawService();
                                prepared.Add(new PreparedDestination(
                                    planta.PrepareRedraw(database, view.BlockId, system, payload, catalog),
                                    planta.RedrawInTransaction));
                            }
                            else
                            {
                                var frontal = new SelectiveFrontalDrawService();
                                var fondoView = SelectiveDepthLayout.FondoSystemView(system, shown.Variant);
                                fondoView.Name = name;
                                prepared.Add(new PreparedDestination(
                                    frontal.PrepareRedraw(database, view.BlockId, fondoView, payload, catalog),
                                    frontal.RedrawInTransaction));

                                // I-74 Lote 08 (smoke of 19cba596): the name of a frontal carries «frente F{n}» only when the rack has more
                                // than one fondo, so a count of fondos changes it. The same name, by the same rule, as «Actualizar».
                                renaming.Add((view.BlockId, RackViewBaseName.LinkedSelectiveFrontal(name, fondo, fondoCount, shown.Variant.FondoSide)));
                            }
                        }

                        if (orphans.Count > 0 && orphans.Count == views.Count)
                        {
                            // Erasing every view of the rack would erase the rack: as «Actualizar», it is kept, and
                            // nothing of the plan is written.
                            return MutationExecutionResult.Aborted(OnlyOrphans(rack.RackId, name));
                        }

                        erasing.AddRange(orphans);
                    }

                    foreach (var rack in plan.LinkedMutations)
                    {
                        var refusal = rack.Output.Cantilever != null ? PrepareCantilever(document, rack, prepared, erasing)
                            : rack.Output.Cama != null ? PrepareCama(document, rack, prepared)
                            : rack.Output.Cabecera != null ? PrepareCabecera(document, rack, catalog, prepared)
                            : rack.Output.Dynamic != null ? PrepareDynamic(document, rack, catalog, prepared, erasing)
                            : rack.Output.PickTower != null ? PreparePickTower(document, rack, catalog, prepared, erasing)
                            : PreparePushBack(document, rack, catalog, prepared, erasing, renaming);
                        if (refusal != null)
                        {
                            return MutationExecutionResult.Aborted(refusal);
                        }
                    }

                    // ==================================================== MUTATE
                    var stale = new List<ObjectId>();
                    var registryWritten = false;
                    var swept = new Dictionary<string, ObjectId>(StringComparer.Ordinal);

                    // A picking tower draws a dozen views with hundreds of equal pieces: each is configured once, as in its «Actualizar» (I-79, Lote 10).
                    using (plan.LinkedMutations.Any(rack => rack.Output?.PickTower != null) ? RackUpdateAllScope.ReusePieces() : null)
                    using (var transaction = database.TransactionManager.StartTransaction())
                    {
                        // Application decides whether the commit needs the re-read: a register change, semantic reads, or a rack
                        // whose peralte is linked (I-74, Proposal V5 §8). The executor only asks.
                        if (RegistryCommit.RequiresReread(plan))
                        {
                            var lastRead = ProjectVariablesRegistry.Read(transaction, database);
                            var currentEntries = new List<ProjectVariableScanEntry>();
                            foreach (var envelope in RackBlockFinder.ScanEnvelopes(
                                         transaction, database, includeReferenceCount: true))
                            {
                                swept[envelope.DefinitionId.Handle.ToString()] = envelope.DefinitionId;
                                currentEntries.Add(ProjectVariableScanProjection.Project(
                                    envelope.DefinitionId.Handle.ToString(), envelope.Embed, envelope.DirectReferenceCount, envelope.IsDependent));
                            }

                            // The re-read is a DIFFERENT document from the one the plan was decided against, so
                            // it gets its own accreditation. Application owns that order — the raw result never
                            // becomes the thing a change is applied to. It gets the product catalog PREPARE used
                            // to draw: the guard of the «medios frentes» measures the racks in scope with it.
                            var commit = RegistryCommit.Prepare(plan, lastRead, currentEntries, catalog);

                            if (commit.IsBlocked)
                            {
                                // Before the register and before the first view: leaving without confirming
                                // unwinds the transaction, and nothing of the plan is written.
                                return MutationExecutionResult.Aborted(commit.Error);
                            }

                            if (!templatesPlanned && plan.RegistryMutation.Kind != RegistryMutationKind.None
                                && DrawingTemplatesRules.LeftBehind(DrawingTemplatesData.Read(transaction, database), lastRead,
                                    ProjectVariablesReadResult.Readable(commit.Changed), catalog) is { } behind)
                            {
                                return MutationExecutionResult.Aborted(behind);
                            }

                            if (plan.RegistryMutation.Kind != RegistryMutationKind.None &&
                                !ProjectVariablesRegistry.TryWrite(
                                    transaction, database, lastRead, commit.Changed, out var registryError))
                            {
                                // Leaving without confirming: the transaction unwinds and the drawing is
                                // untouched — including every view that was already redefined in it.
                                return MutationExecutionResult.Aborted(registryError);
                            }

                            registryWritten = plan.RegistryMutation.Kind != RegistryMutationKind.None;
                        }

                        foreach (var destination in prepared)
                        {
                            destination.Write(
                                database, transaction, destination.Prepared, out var staleDefinitions);

                            if (staleDefinitions != null)
                            {
                                stale.AddRange(staleDefinitions);
                            }
                        }

                        foreach (var orphan in erasing)
                        {
                            EraseView(transaction, orphan, stale);
                        }

                        WriteProperties(transaction, plan, swept);
                        transaction.Commit();
                    }

                    // ==================================================== POST
                    SystemBlockWriter.PurgeAfterCommit(database, stale);

                    // As «Actualizar», after its redraw: a scope of its own for each name, which never fails the operation (a name
                    // that is taken, or a rename that fails, leaves the old one). Inside the same command, so one «U» undoes it too.
                    foreach (var (blockId, desired) in renaming)
                    {
                        RackBlockRenamer.SyncName(document, blockId, desired);
                    }

                    SystemBlockWriter.ApplyRegen(document, prepared.Count > 0 || erasing.Count > 0);

                    return MutationExecutionResult.Applied(
                        plan.RackCount, prepared.Count, registryWritten);
                }
            }
            catch (System.Exception ex)
            {
                RackLog.Exception("Ejecutar mutacion de variables de proyecto", ex);
                return MutationExecutionResult.Aborted(ex.Message);
            }
        }

        /// <summary>
        /// The custom properties that follow a text variable (I-74 Lote 19, ADR-0065): only the data of each view, inside the transaction of the
        /// plan and after its redraws, over the envelope the view holds then. The commit already checked that they are the ones the plan was
        /// made from. A view this plan erased has nothing to write.
        /// </summary>
        private static void WriteProperties(Transaction transaction, MutationPlan plan, IReadOnlyDictionary<string, ObjectId> swept)
        {
            foreach (var rack in plan.PropertyMutations)
            {
                foreach (var view in rack.Views)
                {
                    var definitionId = swept[view.DefinitionId];
                    if (definitionId.IsErased) continue;
                    var envelope = new RackEmbedStore().Deserialize(RackBlockData.Read(transaction, definitionId));
                    RackBlockData.Write(transaction, definitionId, RackPropertyLinks.Payload(envelope, view));
                }
            }
        }

        private static SelectiveCorte FindCorte(IReadOnlyList<SelectiveCorte> cortes, int postIndex)
        {
            foreach (var corte in cortes)
            {
                if (corte != null && corte.PostIndex == postIndex)
                {
                    return corte;
                }
            }

            return null;
        }

        /// <summary>
        /// Erases a view whose fondo or post the new structure no longer has (I-74 Lote 08, ADR-0060 §4), inside the transaction of the
        /// plan: its references and then its definition, as <see cref="RackCommandSupport.EraseViewBlocks"/> does for «Actualizar». The
        /// definitions it nests go to <paramref name="stale"/>, purged after the commit if nothing else uses them.
        /// </summary>
        private static void EraseView(Transaction transaction, ObjectId definitionId, List<ObjectId> stale)
        {
            if (definitionId.IsNull || definitionId.IsErased ||
                !(transaction.GetObject(definitionId, OpenMode.ForRead) is BlockTableRecord definition) || definition.IsLayout)
            {
                return;
            }

            foreach (ObjectId childId in definition)
            {
                if (transaction.GetObject(childId, OpenMode.ForRead) is BlockReference nested && !nested.BlockTableRecord.IsNull)
                {
                    stale.Add(nested.BlockTableRecord);
                }
            }

            foreach (ObjectId referenceId in definition.GetBlockReferenceIds(directOnly: true, forceValidity: true))
            {
                if (transaction.GetObject(referenceId, OpenMode.ForWrite) is BlockReference reference)
                {
                    reference.Erase();
                }
            }

            definition.UpgradeOpen();
            definition.Erase();
        }

        private static string OnlyOrphans(string rackId, string name)
            => "El rack " + (string.IsNullOrWhiteSpace(name) ? rackId : "«" + name.Trim() + "»") +
               " solo tiene vistas de lo que este cambio de variables le quita, y borrarlas lo borraría del dibujo. " +
               "Inserta antes otra vista del rack (por ejemplo la planta) y vuelve a aplicarlo. La operación se cancela sin tocar nada.";
    }
}
