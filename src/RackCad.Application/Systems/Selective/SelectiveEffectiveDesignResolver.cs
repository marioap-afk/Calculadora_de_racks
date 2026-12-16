using System;
using System.Collections.Generic;
using System.Linq;
using RackCad.Application.Expressions;
using RackCad.Application.Persistence;
using RackCad.Application.ProjectVariables;
using RackCad.Domain.Systems.Selective;

namespace RackCad.Application.Systems.Selective
{
    /// <summary>
    /// THE single point where a project-variable reference becomes a number (I-47 D-04-bis, C4-4).
    ///
    /// <para>
    /// Before this existed, the BOM re-resolved the design on its own from the AUTHORED document, with no
    /// access to the register — so a bound rack would be DRAWN with the variable and QUOTED with the frozen
    /// literal, two numbers for one property and nothing failing. The repository convention already covers
    /// this case: when the drawing, the BOM and the UI have to agree on a number, the rule lives in ONE
    /// function of Application. This is that function.
    /// </para>
    /// <para>
    /// It is PURE: two documents and the context of the decision in, one domain design out. No AutoCAD, no I/O: the
    /// products are a value somebody else loaded, and only say which safety selection a linked value applies to
    /// (I-74 Lote 03). That is what makes the whole semantics of binding, breakage and precedence verifiable in the Core suite.
    /// </para>
    /// <para>
    /// The property that makes it work is that NOBODY ELSE resolves. Geometry, BOM and preview receive a
    /// design that is already effective and cannot tell whether a value came from a literal or a variable —
    /// so they cannot disagree. The entry point moves; it does not get duplicated. <c>ToDomain()</c> keeps
    /// existing and is, exactly, the unbound case.
    /// </para>
    /// </summary>
    public sealed class SelectiveEffectiveDesignResolver
    {
        /// <summary>
        /// Resolves against a register document. Kept as the productive facade so existing call sites read the
        /// same, but it no longer resolves anything itself: a null document is the legacy "this drawing has no
        /// register" case (C-1) and is mapped EXPLICITLY, here and only here, to an ABSENT read — the one input
        /// for which an empty register is the right answer.
        /// </summary>
        public SelectiveEffectiveResolution Resolve(
            SelectivePalletDesignDocument authored,
            ProjectVariablesDocument projectVariables)
            => Resolve(authored, projectVariables, SelectiveLinkedContext.WithoutProducts);

        /// <summary>The same, with the context of the decision (I-74 Lote 03, Proposal V3 §2.3).</summary>
        public SelectiveEffectiveResolution Resolve(
            SelectivePalletDesignDocument authored,
            ProjectVariablesDocument projectVariables,
            SelectiveLinkedContext context)
            => ResolveAccredited(
                authored,
                projectVariables == null
                    ? ProjectVariablesReadResult.Absent()
                    : ProjectVariablesReadResult.Readable(projectVariables),
                context);

        /// <summary>
        /// Resolves against a READ, so the accreditation belongs to THAT read. An unreadable register, an
        /// incompatible major and an ambiguous identity all fail here, before a single field is written.
        /// </summary>
        public SelectiveEffectiveResolution ResolveAccredited(
            SelectivePalletDesignDocument authored, ProjectVariablesReadResult read)
            => ResolveAccredited(authored, read, SelectiveLinkedContext.WithoutProducts);

        /// <summary>The same, with the context of the decision (I-74 Lote 03, Proposal V3 §2.3).</summary>
        public SelectiveEffectiveResolution ResolveAccredited(
            SelectivePalletDesignDocument authored, ProjectVariablesReadResult read, SelectiveLinkedContext context)
        {
            if (authored == null)
            {
                throw new ArgumentNullException(nameof(authored));
            }

            var accreditation = UsableProjectVariablesRegistry.Accredit(read);

            return accreditation.IsUsable
                ? ResolveAgainst(authored, accreditation.Registry, context)
                : SelectiveEffectiveResolution.Failure(
                    SelectiveEffectiveOutcome.BrokenProjectVariableReference,
                    default,
                    Describe(authored) + ": " + accreditation.Error,
                    null);
        }

        /// <summary>
        /// THE resolution, now GENERIC (I-48 G4B).
        ///
        /// <para>
        /// Before this gate every binding wrote into the same local and the result landed on one hardcoded
        /// field, so no <c>PropertyId</c> could ever resolve anywhere else — what made that safe was the guard
        /// that admitted a single property, not the loop. Now each HEALTHY binding writes through ITS OWN
        /// descriptor, which is what lets two properties resolve independently.
        /// </para>
        /// <para>
        /// Two properties it must have, and both are verifiable: the outcome does NOT depend on the enumeration
        /// order of the persisted map, and resolving one property does NOT touch another's field.
        /// </para>
        /// <para>
        /// Nothing degrades. Missing target, unknown property, malformed reference and incompatible type all
        /// ABORT: there is no fall back to the stored literal, because a literal frozen when the binding was
        /// created is not the value in force.
        /// </para>
        /// <para>
        /// Fields are written only AFTER every binding is proven resolvable. Writing as the scan went would
        /// leave a half-applied design behind on the first failure.
        /// </para>
        /// </summary>
        internal SelectiveEffectiveResolution ResolveAgainst(
            SelectivePalletDesignDocument authored, UsableProjectVariablesRegistry registry)
            => ResolveAgainst(authored, registry, SelectiveLinkedContext.WithoutProducts);

        /// <summary>
        /// The same resolution over an EXPLICIT descriptor set and no products. Pure-function seam, not runtime extensibility
        /// (V4-R02/V4-R04): it is internal, it is never populated from configuration, and only tests call it.
        ///
        /// <para>
        /// It exists because genericity is not observable through a catalogue of one. With a single registered
        /// property, "each binding writes through its own descriptor" and "every binding writes the vertical
        /// clearance" produce identical results — the field-level hardcode the reviews found would pass every
        /// test. Two synthetic properties over REAL fields separate the two, without registering a second
        /// productive property.
        /// </para>
        /// </summary>
        internal SelectiveEffectiveResolution ResolveWith(
            SelectivePalletDesignDocument authored,
            UsableProjectVariablesRegistry registry,
            LinkedPropertyDescriptorSet descriptors)
            => ResolveAgainst(authored, registry, new SelectiveLinkedContext(descriptors, null));

        /// <summary>The same, with the context of the decision (I-74 Lote 03, Proposal V3 §2.3): its rows and its products.</summary>
        internal SelectiveEffectiveResolution ResolveAgainst(
            SelectivePalletDesignDocument authored, UsableProjectVariablesRegistry registry, SelectiveLinkedContext context)
        {
            if (authored == null)
            {
                throw new ArgumentNullException(nameof(authored));
            }

            if (registry == null)
            {
                throw new ArgumentNullException(nameof(registry));
            }

            if (context == null)
            {
                throw new ArgumentNullException(nameof(context));
            }

            var rack = Describe(authored);

            // I-74 §5.1, sitio 1. La lectura primero: un diseño ilegible (mezcla de tipos, estructural por debajo
            // de su linea) sigue siendo ilegible. Despues, la aplicabilidad, sobre el documento ENTRANTE y antes de
            // inspeccionar ningun vinculo: un estructural con la entrada del peralte es incompatible tenga el
            // vinculo sano, roto o de clase desconocida. El registro ya se acredito antes de llegar aqui.
            var design = authored.ToDomain();
            RegistryEvaluation evaluation = null;

            // I-74 Lote 18: the type of the cabeceras a variable gives goes first, with the post and the largueros of that type, so every other
            // link is judged against the rack it will be in. What does not go on it is refused, and no link leaves in silence.
            var typed = authored.HasBindingEntry(SelectiveChoiceProperties.HeaderType);
            if (typed && context.Properties.TryGetDescriptor(SelectiveChoiceProperties.HeaderType, out var typeRow))
            {
                evaluation = RegistryEvaluation.Evaluate(ProjectVariablesExpressionAdapter.From(registry));
                var token = SelectiveChoiceProperties.HeaderType.Value;
                var type = LinkedPropertyInspection.InspectBinding(token, authored.PropertyValues[token], authored, context, registry, evaluation);
                if (!type.IsHealthy || HeaderTypes.Of(type.EffectiveValue ?? 0.0) is not { } construction)
                {
                    return SelectiveEffectiveResolution.Failure(OutcomeOf(type), type.PropertyId, rack + ", " + type.Detail, type.RawVariableId);
                }

                if (construction != design.HeaderConstruction)
                {
                    if (TypeRefusal(authored, construction, context) is { } unfit)
                    {
                        return SelectiveEffectiveResolution.Failure(
                            SelectiveEffectiveOutcome.IncompatibleHeaderConstruction, SelectiveChoiceProperties.HeaderType, rack + ": " + unfit, type.RawVariableId);
                    }

                    design = RackCad.Application.VentanaRackCad.SelectiveStructureCounts.Apply(
                        design, new[] { (typeRow, type.EffectiveValue.Value) }, context, authored.Name, out var problem);
                    if (design == null)
                    {
                        return SelectiveEffectiveResolution.Failure(SelectiveEffectiveOutcome.UnusableTarget, SelectiveChoiceProperties.HeaderType,
                            rack + ": " + problem.TrimEnd().TrimEnd('.') + ".");
                    }

                    authored = RackCad.Application.VentanaRackCad.SelectiveStructureCounts.Follow(authored, design, context);
                }
            }

            var refusal = SelectiveFormedOnlyBinding.Refusal(authored);
            if (refusal != null)
            {
                return SelectiveEffectiveResolution.Failure(
                    SelectiveEffectiveOutcome.IncompatibleHeaderConstruction,
                    ProjectPropertyIds.SelectivePostPeralte,
                    rack + ": " + refusal,
                    PersistedVariableId(authored, ProjectPropertyIds.SelectivePostPeralteToken));
            }

            evaluation ??= RegistryEvaluation.Evaluate(ProjectVariablesExpressionAdapter.From(registry));
            var effectiveValues = new List<(SelectiveLinkedPropertyDescriptor Descriptor, double Value)>();
            var tokens = authored.PropertyValues == null
                ? new List<string>()
                : authored.PropertyValues.Keys.OrderBy(token => token, StringComparer.Ordinal).ToList();

            foreach (var token in tokens)
            {
                if (!PropertyId.TryParse(token, out var propertyId) ||
                    !context.Properties.TryGetDescriptor(propertyId, out var descriptor))
                {
                    return SelectiveEffectiveResolution.Failure(
                        SelectiveEffectiveOutcome.UnknownPropertyId,
                        propertyId,
                        rack + ": la propiedad '" + (token ?? "<null>") + "' no es conocida.");
                }

                var source = authored.PropertyValues[token];
                var inspection = LinkedPropertyInspection.InspectBinding(
                    token, source, authored, context, registry, evaluation);
                if (!inspection.IsHealthy || !inspection.EffectiveValue.HasValue)
                {
                    return SelectiveEffectiveResolution.Failure(
                        OutcomeOf(inspection),
                        inspection.PropertyId,
                        rack + ", " + inspection.Detail,
                        inspection.RawVariableId,
                        SelectiveLinkedPropertyLabels.WithArticle(propertyId) is not { } field ? null
                            : inspection.Outcome == BindingInspectionOutcome.RepairableDomain ? field + " " + LinkedPropertyDomains.Requirement(descriptor.Domain)
                            : inspection.Words != null ? field + ": " + inspection.Words : null);
                }

                effectiveValues.Add((descriptor, inspection.EffectiveValue.Value));
            }

            // I-74 Lote 08 (ADR-0060 §4): the counts of the structure go last, as typed in their fields, once every other value is in.
            var counts = effectiveValues.Where(effective => SelectiveCountProperties.IsCount(effective.Descriptor.PropertyId)).ToList();
            // I-74 Lote 09 (ADR-0062): a box of the grid of the safety goes after the larguero a piso of its front. When a variable took its
            // larguero away, the box is not there: nothing to put, and the document written leaves its link out (SelectiveStructureCounts.Follow).
            foreach (var effective in effectiveValues.Where(effective => !SelectiveCountProperties.IsCount(effective.Descriptor.PropertyId) && !GoesLast(effective.Descriptor))
                         .OrderBy(effective => effective.Descriptor.Target is SelectiveLinkedTarget.FamilyPlace ? 1 : 0))
            {
                if (effective.Descriptor.Target is SelectiveLinkedTarget.FamilyPlace { At: { } box } && !SelectivePlaces.Exists(design, box)) continue;
                // The inspection found the target in the document and the design carries the same selections: only an option its field does not
                // take (I-74 Lote 18) is refused here, and never in silence.
                if (Put(effective.Descriptor, design, effective.Value, context) is { } problem)
                {
                    return SelectiveEffectiveResolution.Failure(
                        SelectiveEffectiveOutcome.UnusableTarget, effective.Descriptor.PropertyId, rack + ": " + problem + ".");
                }
            }

            // I-74 Lote 12: a back larguero a variable gives holds with the front one of its cell, as the list does by hand; judged with every
            // value in. Its front one is never linked too (the window does not link both): the larguero of a variable (Lote 07) with a back
            // one of the cell's own still draws the front one when they do not hold, as before.
            var linked = new HashSet<PropertyId>(effectiveValues.Select(effective => effective.Descriptor.PropertyId));
            foreach (var effective in effectiveValues.Where(effective => SelectivePlace.BaseOf(effective.Descriptor.PropertyId) == SelectiveChoiceProperties.BackBeam))
            {
                if ((SelectiveLinkedValues.BothLinkedRefusal(effective.Descriptor, linked.Contains)
                     ?? SelectiveLinkedValues.BackBeamRefusal(effective.Descriptor, design, context)) is { } backBeam)
                {
                    return SelectiveEffectiveResolution.Failure(
                        SelectiveEffectiveOutcome.UnusableTarget, effective.Descriptor.PropertyId, rack + ": " + backBeam + ".");
                }
            }

            // I-74 Lote 13: a peralte of a variable goes with the larguero of its cell (written before it) and with its back one.
            foreach (var effective in effectiveValues)
            {
                if (SelectiveLinkedValues.PeralteRefusal(effective.Descriptor, design, context) is { } peralte)
                {
                    return SelectiveEffectiveResolution.Failure(
                        SelectiveEffectiveOutcome.UnusableTarget, effective.Descriptor.PropertyId, rack + ": " + peralte + ".");
                }
            }

            if (counts.Count > 0)
            {
                design = RackCad.Application.VentanaRackCad.SelectiveStructureCounts.Apply(design, counts, context, authored.Name, out var problem);
                if (design == null)
                {
                    return SelectiveEffectiveResolution.Failure(
                        SelectiveEffectiveOutcome.UnusableTarget, counts[0].Descriptor.PropertyId, rack + ": " + problem.TrimEnd().TrimEnd('.') + "."); // the draft's errors end in one
                }
            }

            // I-74 Lote 18: what asks for the rack as the counts leave it. The place of the tope before the fondo it goes against, and each level
            // of the desviador in the column its post has now.
            foreach (var effective in effectiveValues.Where(effective => GoesLast(effective.Descriptor))
                         .OrderBy(effective => effective.Descriptor.PropertyId == SelectiveSafetyProperties.TopeWhere ? 0 : 1))
            {
                if (effective.Descriptor.Place is { } at && !SelectivePlaces.Exists(design, at)) continue;
                if (Put(effective.Descriptor, design, effective.Value, context) is { } problem)
                {
                    return SelectiveEffectiveResolution.Failure(
                        SelectiveEffectiveOutcome.UnusableTarget, effective.Descriptor.PropertyId, rack + ": " + problem + ".");
                }
            }

            if (effectiveValues.Count > 0) GiveTemplateSafety(design, effectiveValues, context);

            // What the window does not write, a variable does not either (I-74 Lote 18): a larguero that does not bolt to the posts of the type.
            if (typed && BlockedOf(design, context.Products) is { } blocked)
            {
                return SelectiveEffectiveResolution.Failure(
                    SelectiveEffectiveOutcome.UnusableTarget, SelectiveChoiceProperties.HeaderType, rack + ": " + blocked);
            }

            return SelectiveEffectiveResolution.Success(design);
        }

        /// <summary>
        /// Why a structural rack that resolves could not be drawn or counted with these values, as the window says before it writes it; null when it
        /// can, and for a formed one. A change of variables asks it of every rack it would draw again (revisión independiente, hallazgo 6); a
        /// rack that is only opened does not, so it can be corrected.
        /// </summary>
        internal static string DrawProblem(SelectivePalletDesign design, SelectiveLinkedContext context)
            => design != null && RackCad.Application.RackFrames.HeaderConstructionRules.For(design.HeaderConstruction).IsStructural ? BlockedOf(design, context.Products) : null;

        /// <summary>
        /// The same question of a rack that a change of variables would draw again, when the change is what brings the problem: a rack that
        /// could not be drawn before it either is written as it always was, with its notice, so a change never waits for another rack.
        /// </summary>
        internal static string NewDrawProblem(
            SelectivePalletDesign after, SelectivePalletDesignDocument before, UsableProjectVariablesRegistry registry, SelectiveLinkedContext context)
        {
            if (DrawProblem(after, context) is not { } problem) return null;
            var was = before == null || registry == null ? null : new SelectiveEffectiveDesignResolver().ResolveAgainst(before, registry, context);
            return was?.IsSuccess == true && DrawProblem(was.Design, context) != null ? null : problem;
        }

        private static string BlockedOf(SelectivePalletDesign design, RackCad.Application.Catalogs.RackCatalog products)
        {
            if (products == null) return null;
            design = SelectivePalletDesignDocument.From(design, null, null).ToDomain(); // the depth of each fondo is put on the custom cabeceras it counts
            try
            {
                return RackCad.Application.VentanaRackCad.SelectiveDraftEditor.BlockReasonOf(new SelectiveGeometryResolver().Resolve(design, products), products);
            }
            catch (InvalidOperationException ex)
            {
                return ex.Message;
            }
        }

        // Why the cabeceras of a rack do not pass to that type with the links it has, or null: the post and its peralte (a structural post gives
        // it), and the railings, which a structural cabecera has not. The variant of the tope is judged with its own link.
        private static string TypeRefusal(SelectivePalletDesignDocument authored, RackCad.Domain.RackFrames.FrameConstruction construction, SelectiveLinkedContext context)
        {
            if (SelectiveFormedOnlyBinding.Refusal(authored, construction) is { } formed) return formed;
            if (RackCad.Application.RackFrames.HeaderConstructionRules.For(construction).HasRailingPosts) return null;
            return context.Properties.RowsFor(authored).Any(row => row.Place is { Kind: SelectivePlaceKind.FrontPost or SelectivePlaceKind.BackPost })
                ? RackCad.Application.VentanaRackCad.SelectiveDraftEditor.StructuralRailingText + " Desvincula primero el barandal de sus postes."
                : null;
        }

        private static bool GoesLast(SelectiveLinkedPropertyDescriptor row)
            => SelectiveSafetyProperties.IsOfTope(row.PropertyId) || row.ElementKind == SelectivePlaceKind.PostLevel;

        // Puts the value a link gives; why the design does not take it, or null.
        private static string Put(SelectiveLinkedPropertyDescriptor row, SelectivePalletDesign design, double value, SelectiveLinkedContext context)
            => SelectiveLinkedValues.LinkRefusal(row, design, value, context)
               ?? (SelectiveLinkedValues.TryWrite(row, design, value, context, out var problem) ? null : problem);

        // I-74 Lote 13 with I-76: a variable that gives the «larguero a piso» of a front moves its largueros, and the tope and the parrilla its
        // templates give go with them, as the editor puts them on every recomposition; only in those fronts: a link of anything else says
        // nothing of them (the levels are put by the draft, SelectiveStructureCounts). A box a variable governs keeps what the variable says,
        // also after that draft, which knows no links.
        private static void GiveTemplateSafety(
            SelectivePalletDesign design, IReadOnlyList<(SelectiveLinkedPropertyDescriptor Descriptor, double Value)> values, SelectiveLinkedContext context)
        {
            if (design.SystemTemplates.Count == 0) return;
            var governed = new HashSet<(string, int, int)>();
            var moved = new HashSet<int>();
            foreach (var (row, value) in values)
            {
                if (SelectivePlace.BaseOf(row.PropertyId) == SelectiveElementMeasures.FloorBeam && row.Place is { } front) moved.Add(front.B);
                if (RackCad.Application.VentanaRackCad.SelectiveTemplateLinkGuard.BoxOf(row) is not { } box) continue;
                governed.Add(box);
                if (SelectivePlaces.Exists(design, row.Place.Value) && SelectiveLinkedValues.Value(row, design, context) != value)
                    SelectiveLinkedValues.TryWrite(row, design, value, context, out _);
            }

            if (moved.Count == 0) return;
            SelectiveSystemTemplateSafety.Impose(design, design.SafetySelections, context.Products?.SafetyElements, out _,
                demand => !moved.Contains(demand.Front) || governed.Contains((demand.Type, demand.Front, demand.Grid)));
        }

        /// <summary>The variable of the entry exactly as it was persisted (null for an expression or a null entry).</summary>
        private static string PersistedVariableId(SelectivePalletDesignDocument authored, string token)
            => authored.PropertyValues != null && authored.PropertyValues.TryGetValue(token, out var source)
                ? source?.VariableId
                : null;

        private static string Describe(RegistrySymbolResult result)
            => string.Join(", ", result.Diagnostics.Select(diagnostic => diagnostic.Code.ToString()));

        /// <summary>Maps an inspection failure onto the outcome vocabulary this resolver already published.</summary>
        private static SelectiveEffectiveOutcome OutcomeOf(BindingInspection inspection)
        {
            switch (inspection.Outcome)
            {
                case BindingInspectionOutcome.FatalUnknownProperty:
                    return SelectiveEffectiveOutcome.UnknownPropertyId;

                case BindingInspectionOutcome.FatalUnusableTarget:
                    return SelectiveEffectiveOutcome.UnusableTarget;

                case BindingInspectionOutcome.FatalMalformedReference:
                    return inspection.Malformed == MalformedReferenceReason.UnknownKind
                        ? SelectiveEffectiveOutcome.UnknownReferenceKind
                        : SelectiveEffectiveOutcome.MalformedReference;

                default:
                    // Missing target and incompatible target are both "this reference yields no value".
                    return SelectiveEffectiveOutcome.BrokenProjectVariableReference;
            }
        }


        /// <summary>
        /// The rack, named the way a user can find it: by its name, and by its id only when it has none (the id reached the user inside the
        /// reasons of a change of variables; smoke of I-74 Lote 04).
        /// </summary>
        private static string Describe(SelectivePalletDesignDocument authored)
            => RackCad.Application.ProjectVariables.RackReasonText.Subject(authored.Id, authored.Name);
    }
}
