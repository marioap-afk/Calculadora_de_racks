using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using RackCad.Application.BomItems;
using RackCad.Application.CustomProperties;
using RackCad.Application.Expressions;
using RackCad.Application.Persistence;
using RackCad.Application.Systems.Selective;
using RackCad.Application.VentanaRackCad;
using RackCad.Application.Units;

namespace RackCad.Application.ProjectVariables
{
    /// <summary>What the draft of the page «Variables» does with a variable that it removes (I-64 A-14, cuarta tanda, va).</summary>
    public enum ProjectVariableDraftRemoval
    {
        None = 0,

        /// <summary>«Eliminar»: only when no rack and no formula uses it, as the single delete.</summary>
        Delete = 1,

        /// <summary>«Desvincular todos y eliminar…»: every rack that uses it keeps the value it has NOW, then it is removed.</summary>
        UnlinkAllAndDelete = 2,
    }

    /// <summary>
    /// One variable of the draft of the page «Variables». <see cref="Key"/> is the <see cref="VariableId"/> of a variable of the drawing,
    /// or a key of the draft for a new one (the id of a new variable is minted by <see cref="ProjectVariablesBatch"/>, never by the page).
    /// <see cref="DefinitionText"/> is in KEY FORM (<see cref="ProjectVariableFormulaText"/>): a number in inches, or «=» and a formula whose
    /// references are «{§key§}», so a rename never breaks it; null on a variable of the drawing means «unchanged».
    /// </summary>
    public sealed record ProjectVariableDraftRow(
        string Key,
        bool IsNew,
        string Name,
        string DefinitionText,
        ProjectVariableDraftRemoval Removal = ProjectVariableDraftRemoval.None,
        VariableType Type = VariableType.Length)
    {
        // I-74 Lote 06 (ADR-0058): the type of a NEW variable; a variable of the drawing keeps the one it has, whatever the page sends.
        // A Sí/No has «1» or «0» (or «Sí» or «No») as its definition, never a formula. A variable of a list (Lote 07, ADR-0059) has the
        // text of its option, never a formula.
    }

    /// <summary>The whole draft of the page: its variables and the racks whose broken references it repairs.</summary>
    public sealed record ProjectVariablesBatchRequest(IReadOnlyList<ProjectVariableDraftRow> Rows, IReadOnlyList<string> RepairRacks)
    {
        /// <summary>
        /// The custom properties of the project as the draft leaves them (I-74 Lote 19, ADR-0065), to know which variable of text they follow;
        /// null when they were not read. The batch does not write them: the door does, with the texts the batch leaves.
        /// </summary>
        public IReadOnlyList<CustomPropertyDraftEntry> ProjectProperties { get; init; }

        /// <summary>
        /// The templates of the drawing that follow variables (I-74 Lote 21, ADR-0066), to know which ones a removal leaves without one. The batch
        /// does not write them either: the door does, with the values the batch leaves.
        /// </summary>
        public IReadOnlyList<LinkedTemplateUse> Templates { get; init; }
    }

    /// <summary>The field of a row an error belongs to.</summary>
    public enum ProjectVariableDraftField
    {
        None = 0,
        Name = 1,
        Definition = 2,
        Removal = 3,
        Repair = 4,
        Rack = 5,
    }

    /// <summary>
    /// One reason the draft cannot be written, in Spanish and naming variables and racks by their name, never by an id (VA-09).
    /// <see cref="Key"/> is the key of the row, or the id of the rack for <see cref="ProjectVariableDraftField.Repair"/> and
    /// <see cref="ProjectVariableDraftField.Rack"/>; null for the whole register.
    /// </summary>
    public sealed record ProjectVariableDraftError(string Key, ProjectVariableDraftField Field, string Text);

    /// <summary>What a batch would write, or why it would write nothing.</summary>
    public sealed class ProjectVariablesBatchResult
    {
        internal ProjectVariablesBatchResult(
            IReadOnlyList<ProjectVariableDraftError> errors,
            MutationPlan plan,
            IReadOnlyList<string> redrawnRackIds,
            IReadOnlyDictionary<string, double?> finalValues,
            IReadOnlyDictionary<string, double?> baseValues,
            IReadOnlyDictionary<string, IReadOnlyList<string>> dependents,
            IReadOnlyDictionary<string, double?> keptValues)
        {
            Errors = errors;
            Plan = errors.Count == 0 ? plan ?? MutationPlan.Empty : MutationPlan.Empty;
            RedrawnRackIds = redrawnRackIds;
            FinalValues = finalValues;
            BaseValues = baseValues;
            Dependents = dependents;
            KeptValues = keptValues;
        }

        public bool IsSuccess => Errors.Count == 0;

        public IReadOnlyList<ProjectVariableDraftError> Errors { get; }

        /// <summary>The ONE plan of the whole draft: the register replaced and every rack that changes. Empty on any error.</summary>
        public MutationPlan Plan { get; }

        public bool HasChanges => IsSuccess && !Plan.IsEmpty;

        /// <summary>The racks the plan redraws, in order of their id. Empty on any error.</summary>
        public IReadOnlyList<string> RedrawnRackIds { get; }

        /// <summary>The texts of the variables of text after the draft (I-74 Lote 19, ADR-0065); unknown on any error.</summary>
        public PropertyTexts Texts { get; init; } = PropertyTexts.Unknown;

        /// <summary>The value of each live variable after the draft (by key); null when it has none.</summary>
        public IReadOnlyDictionary<string, double?> FinalValues { get; }

        /// <summary>The value of each variable of the drawing now (by key); null when it has none.</summary>
        public IReadOnlyDictionary<string, double?> BaseValues { get; }

        /// <summary>The live variables whose formula uses each variable (by key).</summary>
        public IReadOnlyDictionary<string, IReadOnlyList<string>> Dependents { get; }

        /// <summary>For each «Desvincular todos y eliminar», the value its racks keep (by key).</summary>
        public IReadOnlyDictionary<string, double?> KeptValues { get; }
    }

    /// <summary>
    /// The batch of the page «Variables» (I-64 A-14, cuarta tanda, va; VA-02 of the Owner): the whole draft is ONE plan — one order of the
    /// door, one «U» — or nothing. PURE.
    ///
    /// <para>
    /// <b>Declared change.</b> Until now Application planned one operation at a time (<see cref="ProjectVariableMutationPreflight"/>), each
    /// over the register as it was. Chaining those single plans would judge every intermediate state, and a draft that is valid as a whole
    /// can pass through invalid ones (lower a variable that a formula subtracts from while changing that formula). So the batch judges the
    /// FINAL state with the rules of each operation, and reuses their building blocks: the repair of a rack is
    /// <see cref="ProjectVariableMutationPreflight.RepairBrokenRack"/>; «Desvincular todos y eliminar» materialises the CURRENT effective
    /// value of each bound property, as the single one does; consumers are found by <see cref="ProjectVariableConsumerDiscovery"/>, and
    /// each rack is resolved against the final register by the same resolver.
    /// </para>
    /// <para>The rules, on the final state:</para>
    /// <list type="bullet">
    /// <item>every live variable has a name, and no two share one, compared without case (VA-05: the page does not admit them);</item>
    /// <item>a new or changed definition evaluates, to a value greater than zero;</item>
    /// <item>a variable that had a value still has one;</item>
    /// <item>«Eliminar» only with no rack and no formula using it; «Desvincular todos y eliminar» only with no formula using it and no
    /// property expression depending on it;</item>
    /// <item>every rack that changes resolves against the final register.</item>
    /// </list>
    /// <para>
    /// A rack is redrawn when its authored design changes (a repair, an unlink) or when a variable it reads changes its RESULT; a rack whose
    /// variable keeps its value is not redrawn (the single change of definition redraws every consumer; declared).
    /// </para>
    /// </summary>
    public static class ProjectVariablesBatch
    {
        private static readonly SelectiveEffectiveDesignResolver Resolver = new SelectiveEffectiveDesignResolver();

        public static ProjectVariablesBatchResult Plan(
            ProjectVariablesReadResult registry,
            IReadOnlyList<ProjectVariableScanEntry> entries,
            ProjectVariablesBatchRequest request)
            => Plan(registry, entries, request, SelectiveLinkedContext.WithoutProducts);

        /// <summary>The same plan, with the context of the decision (I-74 Lote 03, Proposal V3 §2.3).</summary>
        public static ProjectVariablesBatchResult Plan(
            ProjectVariablesReadResult registry, IReadOnlyList<ProjectVariableScanEntry> entries, ProjectVariablesBatchRequest request,
            SelectiveLinkedContext context)
        {
            var errors = new List<ProjectVariableDraftError>();
            var finalValues = new Dictionary<string, double?>(StringComparer.OrdinalIgnoreCase);
            var baseValues = new Dictionary<string, double?>(StringComparer.OrdinalIgnoreCase);
            var dependents = new Dictionary<string, IReadOnlyList<string>>(StringComparer.OrdinalIgnoreCase);
            var kept = new Dictionary<string, double?>(StringComparer.OrdinalIgnoreCase);
            var noRacks = Array.Empty<string>();
            var texts = PropertyTexts.Unknown;
            entries ??= Array.Empty<ProjectVariableScanEntry>();
            var rows = request?.Rows ?? Array.Empty<ProjectVariableDraftRow>();
            var repairs = (request?.RepairRacks ?? Array.Empty<string>())
                .Where(rack => !string.IsNullOrWhiteSpace(rack)).Select(rack => rack.Trim())
                .Distinct(StringComparer.OrdinalIgnoreCase).ToList();

            ProjectVariablesBatchResult Done(MutationPlan plan = null, IReadOnlyList<string> redrawn = null)
                => new ProjectVariablesBatchResult(errors, plan, errors.Count == 0 ? redrawn ?? noRacks : noRacks, finalValues, baseValues, dependents, kept)
                {
                    Texts = texts,
                };

            var baseAccreditation = UsableProjectVariablesRegistry.Accredit(registry);
            if (!baseAccreditation.IsUsable)
            {
                // A register this build cannot administer (PresentButUnreadable, IncompatibleMajor, an ambiguous identity): nothing is
                // planned, repairs included. A repair resolves the rack against the register, and an unreadable one is not an empty one
                // (I-47, ADR-0034 §8; correction 7 of the review of the cuarta tanda).
                if (rows.Any(row => row.IsNew || row.Removal != ProjectVariableDraftRemoval.None || row.DefinitionText != null) || repairs.Count > 0)
                {
                    errors.Add(new ProjectVariableDraftError(null, ProjectVariableDraftField.None,
                        "El registro de variables de este dibujo no se puede administrar: " + (baseAccreditation.Error ?? "no se pudo leer.")));
                }

                return Done();
            }

            var baseDocument = registry?.Document ?? ProjectVariablesDocument.CreateNew();
            var baseUsable = baseAccreditation.IsUsable ? baseAccreditation.Registry : null;
            var baseEvaluation = baseUsable == null ? null : RegistryEvaluation.Evaluate(ProjectVariablesExpressionAdapter.From(baseUsable));
            var baseTargets = baseUsable == null ? new List<VariableTargetSnapshot>() : baseUsable.Targets().ToList();
            foreach (var target in baseTargets)
                baseValues[target.VariableId.Value] = ValueOf(baseEvaluation.Result(SymbolId.ProjectVariable(target.VariableId.Value)));

            // ---------------------------------------------------------------- the rows, keyed
            var byKey = new Dictionary<string, ProjectVariableDraftRow>(StringComparer.OrdinalIgnoreCase);
            foreach (var row in rows)
            {
                if (row == null || string.IsNullOrWhiteSpace(row.Key)) continue;
                if (byKey.ContainsKey(row.Key.Trim()))
                {
                    errors.Add(new ProjectVariableDraftError(row.Key, ProjectVariableDraftField.None, "El borrador repite una variable."));
                    continue;
                }

                if (!row.IsNew && (!VariableId.TryParse(row.Key.Trim(), out var existing) || baseUsable == null || !baseUsable.TryGetTarget(existing, out _)))
                {
                    errors.Add(new ProjectVariableDraftError(row.Key, ProjectVariableDraftField.None,
                        "Esta variable ya no está en el registro que se leyó del dibujo: vuelve a leer la página."));
                    continue;
                }

                byKey[row.Key.Trim()] = row;
            }

            if (errors.Count > 0) return Done();

            // Every variable of the drawing is in the draft, as it is when the page did not send its row.
            var all = new List<ProjectVariableDraftRow>();
            foreach (var target in baseTargets)
            {
                all.Add(byKey.TryGetValue(target.VariableId.Value, out var row)
                    ? row with { Key = target.VariableId.Value, Type = target.VariableType }
                    : new ProjectVariableDraftRow(target.VariableId.Value, false, target.Name, null, Type: target.VariableType));
            }

            all.AddRange(byKey.Values.Where(row => row.IsNew).Select(row => row with { Key = row.Key.Trim() }));
            var live = all.Where(row => row.Removal == ProjectVariableDraftRemoval.None).ToList();
            var removed = new HashSet<string>(all.Where(row => !row.IsNew && row.Removal != ProjectVariableDraftRemoval.None).Select(row => row.Key),
                StringComparer.OrdinalIgnoreCase);

            // ---------------------------------------------------------------- names (VA-05)
            var finalName = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
            var seen = new Dictionary<string, string>(StringComparer.CurrentCultureIgnoreCase);
            foreach (var row in all)
            {
                var name = (row.Name ?? string.Empty).Trim();
                finalName[row.Key] = name;
                if (row.Removal != ProjectVariableDraftRemoval.None) continue;
                if (name.Length == 0)
                {
                    errors.Add(new ProjectVariableDraftError(row.Key, ProjectVariableDraftField.Name, "Una variable necesita un nombre."));
                    continue;
                }

                if (name.IndexOf('{') >= 0 || name.IndexOf('}') >= 0)
                {
                    errors.Add(new ProjectVariableDraftError(row.Key, ProjectVariableDraftField.Name, "El nombre no puede llevar llaves «{ }»."));
                    continue;
                }

                if (seen.TryGetValue(name, out var other))
                {
                    errors.Add(new ProjectVariableDraftError(row.Key, ProjectVariableDraftField.Name, "Ya hay otra variable con este nombre."));
                    if (!errors.Any(e => e.Key == other && e.Field == ProjectVariableDraftField.Name))
                        errors.Add(new ProjectVariableDraftError(other, ProjectVariableDraftField.Name, "Ya hay otra variable con este nombre."));
                    continue;
                }

                seen[name] = row.Key;
            }

            // ---------------------------------------------------------------- the register with every row (names, then definitions)
            var idOf = new Dictionary<string, VariableId>(StringComparer.OrdinalIgnoreCase);
            var document = ProjectVariableCloning.Clone(baseDocument) ?? ProjectVariablesDocument.CreateNew();
            foreach (var row in all)
            {
                if (!row.IsNew)
                {
                    var id = VariableId.Parse(row.Key);
                    idOf[row.Key] = id;
                    var target = baseTargets.First(t => t.VariableId.Equals(id));
                    if (finalName[row.Key].Length > 0 && !string.Equals(finalName[row.Key], target.Name, StringComparison.Ordinal))
                        document = RegistryMutation.Rename(id, finalName[row.Key]).ApplyTo(document);
                    continue;
                }

                if (row.Removal != ProjectVariableDraftRemoval.None) continue;
                var minted = VariableId.New();
                while (baseUsable != null && baseUsable.TryGetTarget(minted, out _)) minted = VariableId.New();
                idOf[row.Key] = minted;

                // A provisional literal until its definition is bound below, so the names are all there to bind against. A variable of a
                // list stores the text of an option, so its provisional one is an option too (ADR-0059 §2).
                var provisional = VariableTypes.StoresText(row.Type)
                    ? VariableDefinition.Literal(ChoiceCodes.Of(row.Type, string.IsNullOrWhiteSpace(row.DefinitionText) ? "?" : row.DefinitionText))
                    : VariableDefinition.Literal(1.0);
                document = RegistryMutation.Add(ProjectVariable.Create(
                    minted, finalName[row.Key].Length > 0 ? finalName[row.Key] : "(sin nombre)", row.Type, provisional))
                    .ApplyTo(document);
            }

            var redefined = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

            // A removed variable gives up its name: another one may take it, or a new one, in the same draft (correction 4 of the
            // review). A formula that uses a removed variable is refused below by its key, before it is bound.
            var bindingDocument = document;
            foreach (var row in all.Where(r => !r.IsNew && r.Removal != ProjectVariableDraftRemoval.None))
                bindingDocument = RegistryMutation.Remove(idOf[row.Key]).ApplyTo(bindingDocument);
            var namesForBinding = Accredited(bindingDocument);
            foreach (var row in live)
            {
                if (!row.IsNew && row.DefinitionText == null) continue;
                if (row.Type == VariableType.Text)
                {
                    // I-74 Lote 19 (ADR-0065): a text is what is written, whatever it looks like: it is never read as a formula.
                    if (TextProblem(row.DefinitionText) is { } problem)
                    {
                        errors.Add(new ProjectVariableDraftError(row.Key, ProjectVariableDraftField.Definition, problem));
                        continue;
                    }

                    document = RegistryMutation.ChangeValue(idOf[row.Key], VariableDefinition.Literal(ChoiceCodes.Of(row.Type, row.DefinitionText))).ApplyTo(document);
                    redefined.Add(row.Key);
                    continue;
                }

                var text = ProjectVariableFormulaText.Substitute(row.DefinitionText, key =>
                    !idOf.ContainsKey(key) && !byKey.ContainsKey(key) ? null : finalName.TryGetValue(key, out var n) ? n : null, out var missing);
                if (missing != null)
                {
                    errors.Add(new ProjectVariableDraftError(row.Key, ProjectVariableDraftField.Definition, missing));
                    continue;
                }

                var removedUse = ProjectVariableFormulaText.Keys(row.DefinitionText).FirstOrDefault(key => removed.Contains(key)
                    || (byKey.TryGetValue(key, out var r) && r.Removal != ProjectVariableDraftRemoval.None));
                if (removedUse != null)
                {
                    errors.Add(new ProjectVariableDraftError(row.Key, ProjectVariableDraftField.Definition,
                        "Usa «" + Display(finalName, removedUse) + "», que se eliminará."));
                    continue;
                }

                if (!TryBind(text, row.Type, namesForBinding, context, out var definition, out var error))
                {
                    errors.Add(new ProjectVariableDraftError(row.Key, ProjectVariableDraftField.Definition, error));
                    continue;
                }

                document = RegistryMutation.ChangeValue(idOf[row.Key], definition).ApplyTo(document);
                redefined.Add(row.Key);
            }

            // Every row, removed ones included: who uses whom (the formulas of the draft).
            var withAll = Accredited(document);
            var allEvaluation = withAll == null ? null : RegistryEvaluation.Evaluate(ProjectVariablesExpressionAdapter.From(withAll));
            var keyOfId = idOf.ToDictionary(pair => pair.Value.Value, pair => pair.Key, StringComparer.OrdinalIgnoreCase);
            foreach (var row in all.Where(r => idOf.ContainsKey(r.Key)))
            {
                dependents[row.Key] = allEvaluation == null
                    ? Array.Empty<string>()
                    : allEvaluation.DependencyGraph.DirectDependents(SymbolId.ProjectVariable(idOf[row.Key].Value))
                        .Select(symbol => keyOfId.TryGetValue(symbol.Key, out var k) ? k : null)
                        .Where(k => k != null && live.Any(l => string.Equals(l.Key, k, StringComparison.OrdinalIgnoreCase))).ToList();
            }

            // ---------------------------------------------------------------- removals
            foreach (var row in all.Where(r => !r.IsNew && r.Removal != ProjectVariableDraftRemoval.None))
            {
                var users = dependents.TryGetValue(row.Key, out var d) ? d : Array.Empty<string>();
                if (users.Count > 0)
                {
                    errors.Add(new ProjectVariableDraftError(row.Key, ProjectVariableDraftField.Removal,
                        "La usa la fórmula de " + List(users.Select(k => "«" + Display(finalName, k) + "»")) + ": cámbiala antes de eliminar esta variable."));
                }
                else if (BomItemLinks.RemovalRefusal(BomItemLinks.UsesOf(entries, idOf[row.Key], context.Products)) is { } items)
                {
                    // I-77 (ADR-0063): of every removal, because the formula of an item has no number to keep.
                    errors.Add(new ProjectVariableDraftError(row.Key, ProjectVariableDraftField.Removal, items));
                }
                else if (TemplatesReading(request, idOf[row.Key]) is { Count: > 0 } templates
                    && (row.Removal == ProjectVariableDraftRemoval.Delete || templates.Any(template => template.ReadsInAFormula(idOf[row.Key]))))
                {
                    // I-74 Lote 21 (ADR-0066): a template that follows the variable keeps its number with «Desvincular todos y eliminar…»; a formula has none to keep.
                    errors.Add(new ProjectVariableDraftError(row.Key, ProjectVariableDraftField.Removal, row.Removal == ProjectVariableDraftRemoval.Delete
                        ? (templates.Count == 1 ? "La usa " : "La usan ") + List(templates.Select(template => template.Words))
                          + ", así que no se puede eliminar sin más: usa «Desvincular todos y eliminar…», que conserva su valor."
                        : "La usa dentro de una fórmula " + List(templates.Where(template => template.ReadsInAFormula(idOf[row.Key])).Select(template => template.Words))
                          + ": cámbiala en la página «Plantillas» antes de eliminar esta variable."));
                }
                else if (row.Removal == ProjectVariableDraftRemoval.Delete && row.Type == VariableType.Text)
                {
                    // I-74 Lote 19 (ADR-0065): a text is used by the custom properties, of the racks and of the project.
                    var names = (request?.ProjectProperties ?? Array.Empty<CustomPropertyDraftEntry>())
                        .Where(property => CustomPropertiesBatch.SameVariable(property.VariableId, row.Key)).Select(property => "la propiedad «" + (property.Name ?? string.Empty).Trim() + "» del proyecto")
                        .Concat(RackPropertyLinks.UsesOf(entries, idOf[row.Key]).Select(use => RackLabel(use.RackName))).Distinct().ToList();
                    if (names.Count > 0)
                        errors.Add(new ProjectVariableDraftError(row.Key, ProjectVariableDraftField.Removal,
                            (names.Count == 1 ? "La usa " : "La usan ") + List(names) + ", así que no se puede eliminar sin más: usa «Desvincular todos y eliminar…», que conserva su texto."));
                }
                else if (row.Removal == ProjectVariableDraftRemoval.Delete)
                {
                    // On the sweep of NOW (the command plans again on a fresh read): a rack linked after the page read it, or a «U» that
                    // undid an unlink, would be left with a broken reference (correction 1 of the review).
                    var discovery = ProjectVariableConsumerDiscovery.DiscoverConsumers(entries, new[] { idOf[row.Key] }, context);
                    if (!discovery.IsSuccess)
                    {
                        errors.Add(new ProjectVariableDraftError(row.Key, ProjectVariableDraftField.Removal, discovery.Error));
                    }
                    else if (discovery.Count > 0)
                    {
                        var names = discovery.Consumers.Select(c => RackLabel(c.Authored?.Name)).Concat(discovery.Linked.Select(rack => RackLabel(rack.Name))).Distinct().ToList();
                        errors.Add(new ProjectVariableDraftError(row.Key, ProjectVariableDraftField.Removal,
                            (names.Count == 1 ? "La usa " : "La usan ") + List(names) + ", así que no se puede eliminar sin más: usa «Desvincular todos y eliminar…», que conserva su valor."));
                    }
                }

                document = RegistryMutation.Remove(idOf[row.Key]).ApplyTo(document);
            }

            // ---------------------------------------------------------------- the final register
            var finalUsable = Accredited(document);
            if (finalUsable == null)
            {
                errors.Add(new ProjectVariableDraftError(null, ProjectVariableDraftField.None, "El registro que quedaría no es válido."));
                return Done();
            }

            var finalEvaluation = RegistryEvaluation.Evaluate(ProjectVariablesExpressionAdapter.From(finalUsable));
            foreach (var row in live)
            {
                if (!idOf.TryGetValue(row.Key, out var id)) continue;
                var result = finalEvaluation.Result(SymbolId.ProjectVariable(id.Value));
                finalValues[row.Key] = ValueOf(result);
                if (errors.Any(e => e.Key == row.Key && e.Field == ProjectVariableDraftField.Definition)) continue;

                var hadValue = !row.IsNew && baseValues.TryGetValue(row.Key, out var before) && before.HasValue;
                if (!row.IsNew && !redefined.Contains(row.Key) && !hadValue) continue; // it had no value and the draft does not touch it

                // VA-S5: not redefined and with the same result as now (also a value its type does not admit): it is how the drawing
                // is, not something the draft did (correction 6 of the review).
                if (!row.IsNew && !redefined.Contains(row.Key) && baseEvaluation != null
                    && RegistryResultComparer.Equals(baseEvaluation.Result(SymbolId.ProjectVariable(id.Value)), result)) continue;
                if (result.Succeeded && VariableTypes.Admits(row.Type, result.Value)) continue;

                var why = result.Succeeded
                    ? row.Type == VariableType.Boolean ? "Tiene que ser Sí o No."
                    : row.Type == VariableType.Text ? "Escribe el texto de la variable."
                    : VariableTypes.IsChoice(row.Type) ? "Elige una opción de la lista."
                    : "El resultado tiene que ser " + VariableTypes.Bound(row.Type) + " (da " + Format(result.Value) + ")."
                    : Explain(result, finalUsable, keyOfId, finalName);
                errors.Add(new ProjectVariableDraftError(row.Key, ProjectVariableDraftField.Definition,
                    redefined.Contains(row.Key) || row.IsNew ? why : "Con este borrador deja de tener valor. " + why));
            }

            // ---------------------------------------------------------------- racks
            var authored = new Dictionary<string, SelectivePalletDesignDocument>(StringComparer.OrdinalIgnoreCase);
            var siblings = new Dictionary<string, IReadOnlyList<ProjectVariableScanEntry>>(StringComparer.OrdinalIgnoreCase);
            var rackNames = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);

            // I-74 Lotes 15 and 17 (ADR-0064): the racks whose links travel in their design, each with the design it is left with. Their numbers are in the design, so a link that goes
            // leaves the number it has.
            var linked = new Dictionary<string, (LinkedVariableRack Rack, LinkedRackDesign Design)>(StringComparer.OrdinalIgnoreCase);

            var decisions = new List<RepairDecisionObservation>();
            foreach (var rack in repairs)
            {
                if (LinkedVariableRacks.Find(entries, rack) is { } broken && broken.Design.Assess(baseUsable, context?.Products) is { CanRepair: true } damage)
                {
                    decisions.AddRange(damage.Missing.Select(link => RepairDecisionObservation.Capture(
                        broken.RackId, link.PropertyId, ValueLinksJson.Read(broken.Design.Links[link.PropertyToken]), link.RepairReason)));
                    linked[rack] = (broken, broken.Design.Without(damage.Missing.Select(link => link.PropertyToken)));
                    continue;
                }

                var repair = ProjectVariableMutationPreflight.RepairBrokenRack(baseDocument, rack, entries, true, context);
                if (!repair.IsSuccess || repair.Plan.RackMutations.Count != 1)
                {
                    errors.Add(new ProjectVariableDraftError(rack, ProjectVariableDraftField.Repair,
                        "No se puede reparar este rack: vuelve a leer la página; si sigue igual, revísalo con «Variables de proyecto (ventana clásica)» del menú clásico (RACKMENU).")); // T6 rl: RACKVARIABLES opens this very page
                    continue;
                }

                var mutation = repair.Plan.RackMutations[0];
                decisions.AddRange(repair.Plan.PlanReadSet.RepairDecisionObservations);
                authored[rack] = mutation.AuthoredOutput;
                siblings[rack] = mutation.Destinations;
                rackNames[rack] = mutation.AuthoredOutput?.Name;
            }

            foreach (var row in all.Where(r => !r.IsNew && r.Removal == ProjectVariableDraftRemoval.UnlinkAllAndDelete))
            {
                var id = idOf[row.Key];
                kept[row.Key] = baseValues.TryGetValue(row.Key, out var value) ? value : null;
                var discovery = ProjectVariableConsumerDiscovery.DiscoverConsumers(entries, new[] { id }, context);
                if (!discovery.IsSuccess)
                {
                    errors.Add(new ProjectVariableDraftError(row.Key, ProjectVariableDraftField.Removal, discovery.Error));
                    continue;
                }

                var symbol = SymbolId.ProjectVariable(id.Value);
                foreach (var consumer in discovery.Consumers)
                {
                    rackNames[consumer.RackId] = consumer.Authored?.Name;
                    if (consumer.Authored.PropertyValues != null && consumer.Authored.PropertyValues.Values.Any(source =>
                            source != null && string.Equals(source.Kind, SelectivePropertyValueDocument.ExpressionKind, StringComparison.Ordinal)
                            && source.Expression != null && BoundExpressionDependencies.DirectDependencies(source.Expression).Contains(symbol)))
                    {
                        errors.Add(new ProjectVariableDraftError(row.Key, ProjectVariableDraftField.Removal,
                            RackLabel(consumer.Authored?.Name) + " la usa dentro de una fórmula de propiedad: no se puede desvincular desde aquí."));
                        continue;
                    }

                    // The value of NOW, against the register as it is, as the single unlink-all-and-delete. A rack this draft also repairs is
                    // read as repaired: its broken references would leave it without a value to keep (correction 5 of the review).
                    var source = authored.TryGetValue(consumer.RackId, out var repaired) ? repaired : consumer.Authored;
                    var current = Resolver.ResolveAgainst(source, baseUsable, context);
                    if (!current.IsSuccess)
                    {
                        errors.Add(new ProjectVariableDraftError(consumer.RackId, ProjectVariableDraftField.Rack,
                            RackLabel(consumer.Authored?.Name) + " no tiene un valor que conservar: " + ReasonOf(current, source)));
                        continue;
                    }

                    if (!authored.TryGetValue(consumer.RackId, out var design))
                    {
                        design = ProjectVariableCloning.Clone(consumer.Authored);
                        authored[consumer.RackId] = design;
                        siblings[consumer.RackId] = consumer.Siblings;
                    }

                    foreach (var property in SelectiveLinkedPropertyKernel.PropertiesBoundTo(consumer.Authored, id))
                    {
                        if (!context.Properties.TryGetDescriptor(property, out var descriptor)) continue;
                        if (!ProjectVariableMutationPreflight.TryMaterialize(descriptor, design, current.Design, context, out var problem))
                        {
                            errors.Add(new ProjectVariableDraftError(consumer.RackId, ProjectVariableDraftField.Rack,
                                RackLabel(consumer.Authored?.Name) + " no tiene un valor que conservar: " + problem));
                            continue;
                        }

                        design.PropertyValues?.Remove(property.Value);
                    }
                }

                foreach (var rack in discovery.Linked)
                {
                    var bound = DesignLinks.PropertiesBoundTo(rack.Design.Links, id);
                    if (bound.Count != DesignLinks.PropertiesReading(rack.Design.Links, id).Count)
                    {
                        errors.Add(new ProjectVariableDraftError(row.Key, ProjectVariableDraftField.Removal,
                            RackLabel(rack.Name) + " la usa dentro de una fórmula de propiedad: no se puede desvincular desde aquí."));
                        continue;
                    }

                    var source = linked.TryGetValue(rack.RackId, out var planned) ? planned.Design : rack.Design;
                    var current = EffectiveDesigns.ResolveAgainst(source, baseUsable, context.Products);
                    if (!current.IsSuccess)
                    {
                        errors.Add(new ProjectVariableDraftError(rack.RackId, ProjectVariableDraftField.Rack,
                            RackLabel(rack.Name) + " no tiene un valor que conservar: " + current.Error));
                        continue;
                    }

                    linked[rack.RackId] = (rack, current.Design.Without(bound.Select(property => property.Value)));
                }
            }

            // The racks that read a variable whose RESULT changes (or that keeps no result).
            if (baseEvaluation != null)
            {
                var changed = new List<VariableId>();
                foreach (var target in baseTargets)
                {
                    if (removed.Contains(target.VariableId.Value)) continue;
                    var symbol = SymbolId.ProjectVariable(target.VariableId.Value);
                    if (!RegistryResultComparer.Equals(baseEvaluation.Result(symbol), finalEvaluation.Result(symbol))) changed.Add(target.VariableId);
                }

                if (changed.Count > 0)
                {
                    var discovery = ProjectVariableConsumerDiscovery.DiscoverConsumers(entries, changed, context);
                    if (!discovery.IsSuccess)
                    {
                        errors.Add(new ProjectVariableDraftError(null, ProjectVariableDraftField.None, discovery.Error));
                    }
                    else
                    {
                        foreach (var consumer in discovery.Consumers)
                        {
                            rackNames[consumer.RackId] = consumer.Authored?.Name;
                            if (authored.ContainsKey(consumer.RackId)) continue;
                            authored[consumer.RackId] = ProjectVariableCloning.Clone(consumer.Authored);
                            siblings[consumer.RackId] = consumer.Siblings;
                        }

                        foreach (var rack in discovery.Linked) linked.TryAdd(rack.RackId, (rack, rack.Design));
                    }
                }
            }

            var racks = new List<RackMutation>();
            foreach (var rack in authored.Keys.OrderBy(k => k, StringComparer.OrdinalIgnoreCase))
            {
                var effective = Resolver.ResolveAgainst(authored[rack], finalUsable, context);
                if (!effective.IsSuccess)
                {
                    errors.Add(new ProjectVariableDraftError(rack, ProjectVariableDraftField.Rack,
                        RackLabel(rackNames.TryGetValue(rack, out var n) ? n : null) + " no se podría redibujar con este borrador: " + ReasonOf(effective, authored[rack])));
                    continue;
                }

                // I-74 Lote 18: every rack this batch draws again, whatever changed in it.
                var before = entries.FirstOrDefault(entry => entry?.Authored != null && string.Equals(entry.RackId, rack, StringComparison.OrdinalIgnoreCase))?.Authored;
                if ((SelectiveEffectiveDesignResolver.NewDrawProblem(effective.Design, before, baseUsable, context) ?? DrawingDimensionStyles.Refusal(authored[rack], effective.Design, context)) is { } style)
                {
                    errors.Add(new ProjectVariableDraftError(rack, ProjectVariableDraftField.Rack,
                        RackLabel(rackNames.TryGetValue(rack, out var named) ? named : null) + " no se podría redibujar con este borrador: " + style));
                    continue;
                }

                racks.Add(new RackMutation(rack, SelectiveStructureCounts.Follow(authored[rack], effective.Design, context), effective.Design, siblings[rack]));
            }

            var linkedRacks = new List<LinkedRackMutation>();
            foreach (var (rack, design) in linked.OrderBy(pair => pair.Key, StringComparer.OrdinalIgnoreCase).Select(pair => pair.Value))
            {
                var effective = EffectiveDesigns.ResolveAgainst(design, finalUsable, context.Products);
                if (effective.IsSuccess)
                {
                    linkedRacks.Add(new LinkedRackMutation(rack.RackId, rack.Name, rack.Design, effective.Design, rack.Siblings, effective.Report));
                }
                else
                {
                    errors.Add(new ProjectVariableDraftError(rack.RackId, ProjectVariableDraftField.Rack,
                        RackLabel(rack.Name) + " no se podría redibujar con este borrador: " + effective.Error));
                }
            }

            // I-74 Lote 19 (ADR-0065): the custom properties that follow a text that changes, or whose variable goes away. They are written with the
            // rest, in the same transaction, and nothing is drawn again for them.
            var finalTexts = ProjectVariableTexts.Of(finalUsable);
            var baseTexts = ProjectVariableTexts.Of(baseUsable);
            var followed = baseTexts.Variables.Where(variable => !removed.Contains(variable.VariableId)
                && !string.Equals(finalTexts.TextOf(variable.VariableId), variable.Text, StringComparison.Ordinal)).Select(variable => variable.VariableId).ToList();
            var released = baseTexts.Variables.Where(variable => removed.Contains(variable.VariableId)).Select(variable => variable.VariableId).ToList();
            var properties = RackPropertyLinks.Follow(entries, baseTexts, finalTexts, followed, released, out var propertiesError);
            if (properties == null) errors.Add(new ProjectVariableDraftError(null, ProjectVariableDraftField.None, propertiesError));
            else if (properties.Count > 0 && ProjectVariableConsumerDiscovery.FirstUnclassifiable(entries) is { } unclassifiable)
                errors.Add(new ProjectVariableDraftError(null, ProjectVariableDraftField.None, unclassifiable));

            if (errors.Count > 0) return Done();

            var registryChanges = !string.Equals(
                ProjectVariableCloning.Canonical(document), ProjectVariableCloning.Canonical(baseDocument), StringComparison.Ordinal);

            // I-74 Lote 03 (Proposal V3 §8.2): the commit looks again at each repair of the batch and at the variables its racks keep. Those
            // are measured here, once each, over the register the batch leaves: a repair measured its own over the one it found.
            var retained = repairs.SelectMany(rack => linked.TryGetValue(rack, out var repaired) ? LinkedVariableRacks.SymbolsOf(repaired.Design)
                    : ProjectVariableMutationPreflight.ReadSymbols(authored[rack])).Distinct()
                .Select(symbol => SymbolResultObservation.Capture(symbol, SymbolObservationPhase.After, finalEvaluation.Result(symbol)));
            var plan = MutationPlan.Of(registryChanges ? RegistryMutation.Replace(document, baseDocument) : RegistryMutation.None, racks,
                new PlanReadSet(retained, decisions), linkedRacks, properties);
            texts = finalTexts;
            return Done(plan, racks.Select(r => r.RackId).Concat(linkedRacks.Select(r => r.RackId)).OrderBy(id => id, StringComparer.OrdinalIgnoreCase).ToList());
        }

        // ------------------------------------------------------------------ helpers

        // Why a rack gives no value, without its name: the sentence already begins with it.
        private static string ReasonOf(SelectiveEffectiveResolution failed, SelectivePalletDesignDocument rack)
            => failed.FieldReason ?? RackReasonText.Unnamed(failed.Error, rack.Id, rack.Name);

        private static UsableProjectVariablesRegistry Accredited(ProjectVariablesDocument document)
        {
            var accreditation = UsableProjectVariablesRegistry.Accredit(ProjectVariablesReadResult.Readable(document));
            return accreditation.IsUsable ? accreditation.Registry : null;
        }

        private static bool TryBind(
            string text, VariableType type, UsableProjectVariablesRegistry names, SelectiveLinkedContext decision, out VariableDefinition definition,
            out string error)
        {
            if (VariableTypes.IsChoice(type)) return TryBindChoice(text, type, decision, out definition, out error);

            definition = null;
            error = null;
            var source = (text ?? string.Empty).Trim();
            if (type == VariableType.Boolean && !source.StartsWith("=", StringComparison.Ordinal)) return TryBindYesNo(source, out definition, out error);

            if (source.Length == 0)
            {
                error = "Escribe un número " + VariableTypes.Bound(type) + ", o «=» y una fórmula.";
                return false;
            }

            if (!source.StartsWith("=", StringComparison.Ordinal))
            {
                if (double.TryParse(source, NumberStyles.Float, CultureInfo.InvariantCulture, out var literal)
                    && !double.IsNaN(literal) && !double.IsInfinity(literal))
                {
                    if (!VariableTypes.Admits(type, literal))
                    {
                        error = "Tiene que ser " + VariableTypes.Bound(type) + ".";
                        return false;
                    }

                    definition = VariableDefinition.Literal(literal + 0.0); // «-0» is 0
                    return true;
                }

                // A number with its unit, written without «=» (I-74 Lote 26, ADR-0080): «2.5[m]» keeps its unit, as «=2.5[m]» does.
                if (VariableTypes.IsNumeric(type) && ProjectVariableUnits.TryNumberWithUnit(source, out var withUnit, out var inches))
                {
                    if (!VariableTypes.Admits(type, inches))
                    {
                        error = "Tiene que ser " + VariableTypes.Bound(type) + ".";
                        return false;
                    }

                    definition = VariableDefinition.Expression(withUnit);
                    return true;
                }

                error = source.IndexOf(',') >= 0 && double.TryParse(source.Replace(',', '.'), NumberStyles.Float, CultureInfo.InvariantCulture, out _)
                    ? "Usa punto decimal: " + source.Replace(',', '.') + "."
                    : ProjectVariableUnits.WritesAUnit(source) ? ProjectVariableUnits.Describe(source)
                    : "Escribe un número " + VariableTypes.Bound(type) + ", con su unidad entre corchetes si no es en pulgadas (2.5[m]), o «=» y una fórmula.";
                return false;
            }

            var body = source.Substring(1);
            if (body.Trim().Length == 0)
            {
                error = type == VariableType.Boolean ? "Después de «=» va la condición, por ejemplo =ALTO > 200." : "Después de «=» va la fórmula.";
                return false;
            }

            var parsed = ExpressionParser.Parse(body);
            if (!parsed.Succeeded)
            {
                error = ProjectVariableDiagnosticText.Describe(parsed.Diagnostics.Select(d => d.Code), body, parsed.Diagnostics.Select(d => d.Span));
                return false;
            }

            var context = names == null
                ? ProjectVariablesExpressionAdapter.From(Array.Empty<ProjectVariable>())
                : ProjectVariablesExpressionAdapter.From(names);
            var bound = ExpressionBinder.Bind(parsed.Syntax, context, SymbolScope.Project);
            if (!bound.Succeeded)
            {
                error = ProjectVariableDiagnosticText.Describe(bound.Diagnostics.Select(d => d.Code), body, bound.Diagnostics.Select(d => d.Span));
                return false;
            }

            // A variable of a list or a text enters no formula (ADR-0059 §3, ADR-0065); lengths, numbers and Sí/No are combined, and the whole
            // gives what the variable holds (ADR-0060 §1, ADR-0067 §5).
            error = ProjectVariableMutationPreflight.FormulaRefusal(names, type, bound.Expression, body);
            if (error != null) return false;

            definition = VariableDefinition.Expression(bound.Expression);
            return true;
        }

        /// <summary>
        /// Why a text is not the one of a variable of text; null when it is (I-74 Lote 19, ADR-0065). It is never empty, and it is one a custom
        /// property can have, because it is what its properties say.
        /// </summary>
        internal static string TextProblem(string text)
            => string.IsNullOrWhiteSpace(text) ? "Escribe el texto de la variable."
                : CustomPropertiesMutations.ValueProblem(text.Trim()) is { } problem ? problem.Replace("El valor", "El texto", StringComparison.Ordinal) : null;

        // The definition of a Sí/No without a condition: «1» or «0», as the page sends it, or «Sí» or «No» written by hand.
        private static bool TryBindYesNo(string source, out VariableDefinition definition, out string error)
        {
            definition = null;
            if (VariableTypes.TryParseYesNo(source, out var value) || source == "1" || source == "0")
            {
                definition = VariableDefinition.Literal(source == "1" ? VariableTypes.Yes : source == "0" ? VariableTypes.No : value);
                error = null;
                return true;
            }

            error = "Escribe Sí o No, o «=» y una condición, por ejemplo =ALTO > 200.";
            return false;
        }

        // The definition of a variable of a list: the text of its option, as the page sends it (ADR-0059 §2), never a formula. It is an
        // option of its list whenever the list is known: «Cotas» always, the others with the products (revisión única, hallazgo 3).
        private static bool TryBindChoice(string text, VariableType type, SelectiveLinkedContext context, out VariableDefinition definition, out string error)
        {
            definition = null;
            var source = (text ?? string.Empty).Trim();
            if (source.StartsWith("=", StringComparison.Ordinal))
            {
                error = "Una variable de lista no tiene fórmula: elige una opción de su lista.";
                return false;
            }

            if (source.Length == 0)
            {
                error = "Elige una opción de la lista.";
                return false;
            }

            if (SelectiveChoiceOffers.NotAnOptionIn(type, context, source) is { } notAnOption)
            {
                error = notAnOption;
                return false;
            }

            definition = VariableDefinition.Literal(ChoiceCodes.Of(type, source));
            error = null;
            return true;
        }

        private static string Explain(
            RegistrySymbolResult result, UsableProjectVariablesRegistry registry, IReadOnlyDictionary<string, string> keyOfId,
            IReadOnlyDictionary<string, string> names)
        {
            string NameOf(SymbolId symbol) => symbol != null && keyOfId.TryGetValue(symbol.Key, out var key) ? Display(names, key) : "?";

            var codes = result.Diagnostics.Select(d => d.Code).Concat(result.RootCauses.Select(r => r.Code)).Distinct().ToList();
            if (codes.Contains(ExpressionDiagnosticCode.Cycle))
            {
                var members = result.RootCauses.Where(r => r.Code == ExpressionDiagnosticCode.Cycle).Select(r => r.Owner)
                    .Concat(result.Diagnostics.Where(d => d.Code == ExpressionDiagnosticCode.Cycle && d.Cause != null).Select(d => d.Cause))
                    .Distinct().Select(NameOf).Where(n => n != "?").Distinct().ToList();
                return members.Count > 1
                    ? "La fórmula forma un ciclo entre " + List(members.Select(m => "«" + m + "»")) + "."
                    : "La fórmula forma un ciclo.";
            }

            var failed = result.RootCauses.Select(r => r.Owner).Concat(result.Diagnostics.Where(d => d.Cause != null).Select(d => d.Cause))
                .Distinct().Select(NameOf).Where(n => n != "?").Distinct().ToList();
            if (codes.Contains(ExpressionDiagnosticCode.DependencyFailed) && failed.Count > 0)
                return "Depende de " + List(failed.Select(f => "«" + f + "»")) + ", que no tiene valor.";
            return ProjectVariableDiagnosticText.Describe(codes, null, null);
        }

        internal static double? ValueOf(RegistrySymbolResult result) => result != null && result.Succeeded ? result.Value : (double?)null;

        private static string Display(IReadOnlyDictionary<string, string> names, string key)
            => names.TryGetValue(key, out var name) && !string.IsNullOrWhiteSpace(name) ? name : "(sin nombre)";

        private static IReadOnlyList<LinkedTemplateUse> TemplatesReading(ProjectVariablesBatchRequest request, VariableId variable)
            => (request?.Templates ?? Array.Empty<LinkedTemplateUse>()).Where(template => template.Reads(variable)).ToList();

        private static string RackLabel(string name) => string.IsNullOrWhiteSpace(name) ? "Un rack sin nombre" : name.Trim();

        internal static string Format(double value) => Math.Round(value, 3).ToString("0.###", CultureInfo.InvariantCulture);

        /// <summary>«A», «A y B», «A, B y C»: how the page and the batch name several things.</summary>
        public static string List(IEnumerable<string> items)
        {
            var list = items.ToList();
            return list.Count <= 1 ? string.Concat(list) : string.Join(", ", list.Take(list.Count - 1)) + " y " + list[list.Count - 1];
        }
    }

    /// <summary>
    /// The KEY FORM of a definition of the page «Variables» (cuarta tanda, va): the references of a formula are «{§key§}», so a formula
    /// follows its variables by identity while the user renames them (as the register does by <see cref="VariableId"/>). The page writes
    /// and shows names; this file turns names into keys (<see cref="Encode"/>) and keys into names (<see cref="Decode"/>), with the lexer of
    /// the formulas, so only names are touched — never a function, a number or a unit.
    /// </summary>
    public static class ProjectVariableFormulaText
    {
        private const char Mark = '§';

        /// <summary>
        /// Turns the names of <paramref name="text"/> that are names of the draft into keys. Names that are no variable stay as written,
        /// and the batch says so when it binds. A literal is returned trimmed and unchanged. A name followed by a parenthesis is a function, also
        /// when there is a variable called like it: «Y» may be one, and «Y(» never is (I-74 Lote 22, ADR-0067 §2).
        /// </summary>
        public static string Encode(string text, IReadOnlyList<(string Key, string Name)> variables)
        {
            var source = (text ?? string.Empty).Trim();
            if (!source.StartsWith("=", StringComparison.Ordinal)) return source;
            var body = source.Substring(1);
            var lexed = ExpressionLexer.Tokenize(body);
            var result = new StringBuilder("=");
            var at = 0;
            for (var index = 0; index < lexed.Tokens.Count; index++)
            {
                var token = lexed.Tokens[index];
                if (token.Kind != ExpressionTokenKind.Name && token.Kind != ExpressionTokenKind.BracedName) continue;
                if (token.Kind == ExpressionTokenKind.Name && index + 1 < lexed.Tokens.Count && lexed.Tokens[index + 1].Kind == ExpressionTokenKind.LeftParenthesis) continue;
                var name = (token.Text ?? string.Empty).Trim();
                var match = (variables ?? Array.Empty<(string, string)>())
                    .Where(v => !string.IsNullOrWhiteSpace(v.Name) && string.Equals(v.Name.Trim(), name, StringComparison.CurrentCultureIgnoreCase))
                    .Select(v => v.Key).ToList();
                if (match.Count != 1) continue;
                result.Append(body, at, token.Span.Start - at);
                result.Append('{').Append(Mark).Append(match[0]).Append(Mark).Append('}');
                at = token.Span.End;
            }

            result.Append(body, at, body.Length - at);
            return result.ToString();
        }

        /// <summary>Shows a key-form definition with the names of now: bare when the name reads as one, between braces otherwise.</summary>
        public static string Decode(string text, Func<string, string> nameOf)
        {
            if (string.IsNullOrEmpty(text)) return text ?? string.Empty;
            return Replace(text, key =>
            {
                var name = nameOf?.Invoke(key);
                if (string.IsNullOrWhiteSpace(name)) return "{?}";
                name = name.Trim();
                return ReadsAsBareName(name) ? name : "{" + name + "}";
            });
        }

        /// <summary>The keys a key-form definition uses, in order and without repeating.</summary>
        public static IReadOnlyList<string> Keys(string text)
        {
            var keys = new List<string>();
            Replace(text ?? string.Empty, key =>
            {
                if (!keys.Contains(key, StringComparer.OrdinalIgnoreCase)) keys.Add(key);
                return string.Empty;
            });
            return keys;
        }

        /// <summary>The key form of a definition of the drawing: its formula with each reference as the key of its variable.</summary>
        /// <summary>The same for a variable of <paramref name="type"/>: a variable of a list shows the text of its option (I-74 Lote 07).</summary>
        public static string FromDefinition(VariableDefinition definition, IReadOnlyList<(string Key, string Name)> variables, VariableType type)
            => VariableTypes.StoresText(type)
                ? definition?.Kind == VariableDefinitionKind.Literal ? ChoiceCodes.TextOf(definition.LiteralValue) ?? string.Empty : string.Empty
                : FromDefinition(definition, variables);

        public static string FromDefinition(VariableDefinition definition, IReadOnlyList<(string Key, string Name)> variables)
        {
            if (definition == null) return string.Empty;
            if (definition.Kind == VariableDefinitionKind.Literal) return Literal(definition.LiteralValue);
            if (ProjectVariableUnits.IsNumberWithUnit(definition.ExpressionValue)) return ExpressionFormatter.Format(definition.ExpressionValue, SymbolTable.Empty); // «2.5[m]», as written (I-74 Lote 26)
            var context = ProjectVariablesExpressionAdapter.From((variables ?? Array.Empty<(string, string)>())
                .Where(v => VariableId.TryParse(v.Key, out _))
                .Select(v => ProjectVariable.Create(VariableId.Parse(v.Key), string.IsNullOrWhiteSpace(v.Name) ? "?" : v.Name, VariableType.Length,
                    VariableDefinition.Literal(1.0))));
            return Encode("=" + ExpressionFormatter.Format(definition.ExpressionValue, context.Symbols), variables);
        }

        /// <summary>A literal as the page shows it: up to three decimals, more only when the value needs them to read the same.</summary>
        public static string Literal(double value)
        {
            var rounded = Math.Round(value, 3);
            return Math.Abs(rounded - value) < 1e-9
                ? rounded.ToString("0.###", CultureInfo.InvariantCulture)
                : value.ToString("R", CultureInfo.InvariantCulture);
        }

        // The key form with every key replaced by the name of now, between braces, so the binder reads it as one name.
        internal static string Substitute(string text, Func<string, string> nameOf, out string missing)
        {
            string failure = null;
            var result = Replace(text ?? string.Empty, key =>
            {
                var name = nameOf(key);
                if (string.IsNullOrWhiteSpace(name))
                {
                    failure ??= "Usa una variable que ya no está en el borrador.";
                    return "{?}";
                }

                return "{" + name.Trim() + "}";
            });
            missing = failure;
            return result;
        }

        private static string Replace(string text, Func<string, string> replace)
        {
            var result = new StringBuilder();
            var at = 0;
            while (at < text.Length)
            {
                var open = text.IndexOf("{" + Mark, at, StringComparison.Ordinal);
                var close = open < 0 ? -1 : text.IndexOf(Mark + "}", open + 2, StringComparison.Ordinal);
                if (open < 0 || close < 0)
                {
                    result.Append(text, at, text.Length - at);
                    break;
                }

                result.Append(text, at, open - at);
                result.Append(replace(text.Substring(open + 2, close - open - 2)));
                at = close + 2;
            }

            return result.ToString();
        }

        /// <summary>A piece of a formula as it is written: a name between braces that needs none goes without them.</summary>
        internal static string WithoutBraces(string piece)
            => Regex.Replace(piece ?? string.Empty, @"\{([^{}]+)\}", match => match.Groups[1].Value.Trim() is var name && ReadsAsBareName(name) ? name : match.Value);

        private static bool ReadsAsBareName(string name)
        {
            var lexed = ExpressionLexer.Tokenize(name);
            var tokens = lexed.Tokens.Where(t => t.Kind != ExpressionTokenKind.EndOfText).ToList();
            return lexed.Diagnostics.Count == 0 && tokens.Count == 1 && tokens[0].Kind == ExpressionTokenKind.Name
                   && string.Equals(tokens[0].Text, name, StringComparison.Ordinal);
        }
    }

    /// <summary>
    /// A number with its unit between brackets, written without «=» (I-74 Lote 26, ADR-0080): «2.5[m]», «30[cm]», «100[mm]», «2[ft]». It is
    /// the one number of a formula, so a variable keeps it as it was written and a measure takes it in inches.
    /// </summary>
    public static class ProjectVariableUnits
    {
        /// <summary>True when <paramref name="expression"/> is only a number with its unit.</summary>
        public static bool IsNumberWithUnit(BoundExpression expression) => expression is BoundNumber number && number.Unit.HasValue;

        /// <summary>
        /// Reads <paramref name="text"/> as a number with its unit, and nothing else: the formula it is, and its value in inches. A number with no
        /// unit, a name or an operation are not one; a sign is read, so a negative is refused by the bound of who reads it.
        /// </summary>
        public static bool TryNumberWithUnit(string text, out BoundExpression expression, out double inches)
        {
            expression = null;
            inches = 0.0;
            var source = (text ?? string.Empty).Trim();
            if (source.Length == 0 || source.IndexOf('[') < 0) return false;
            var parsed = ExpressionParser.Parse(source);
            if (!parsed.Succeeded) return false;
            var bound = ExpressionBinder.Bind(parsed.Syntax, ProjectVariablesExpressionAdapter.From(Array.Empty<ProjectVariable>()), SymbolScope.Project);
            if (!bound.Succeeded) return false;
            var negated = bound.Expression is BoundNegate negate;
            var written = negated ? ((BoundNegate)bound.Expression).Operand : bound.Expression;
            if (!(written is BoundNumber number) || !number.Unit.HasValue) return false;
            negated &= number.Value != 0.0; // «-0[m]» is 0[m]
            var value = (negated ? -1.0 : 1.0) * LengthUnits.Authority.ToInches(number.Value, number.Unit.Value);
            if (!IsFinite(value)) return false; // a number too large for its inches is not one (I-74 Lote 26, review)
            expression = negated ? bound.Expression : number; // «-2[m]» is read, so its sign is what is refused
            inches = value;
            return true;
        }

        private static bool IsFinite(double value) => !double.IsNaN(value) && !double.IsInfinity(value);

        // The number with a unit of <paramref name="source"/>, whatever its inches: to say why it is not one.
        private static bool WritesANumberWithUnit(string source)
        {
            var parsed = ExpressionParser.Parse(source);
            if (!parsed.Succeeded) return false;
            var bound = ExpressionBinder.Bind(parsed.Syntax, ProjectVariablesExpressionAdapter.From(Array.Empty<ProjectVariable>()), SymbolScope.Project);
            var written = bound.Succeeded && bound.Expression is BoundNegate negate ? negate.Operand : bound.Succeeded ? bound.Expression : null;
            return written is BoundNumber { Unit: not null };
        }

        /// <summary>True when <paramref name="text"/> writes a unit between brackets, well or badly: «3[m]», «3[M]», «3 [m]».</summary>
        public static bool WritesAUnit(string text) => (text ?? string.Empty).IndexOf('[') >= 0;

        /// <summary>Why <paramref name="text"/>, which writes a unit, is not a number with its unit.</summary>
        public static string Describe(string text)
        {
            var source = (text ?? string.Empty).Trim();
            var parsed = ExpressionParser.Parse(source);
            return parsed.Succeeded && WritesANumberWithUnit(source)
                ? "El número es demasiado grande."
                : parsed.Succeeded
                ? "Escribe un número y su unidad entre corchetes, pegada al número: 2.5[m]. Para más, empieza con «=»."
                : ProjectVariableDiagnosticText.Describe(parsed.Diagnostics.Select(d => d.Code), source, parsed.Diagnostics.Select(d => d.Span));
        }
    }

    /// <summary>The diagnostics of a formula in Spanish, for the page «Variables» (dolor 6 of the inventory: no codes in English).</summary>
    public static class ProjectVariableDiagnosticText
    {
        /// <summary>A unit as a formula writes it, between brackets, from the one authority of the unit tokens.</summary>
        public static string Unit(LengthUnit unit) => "[" + LengthUnits.Authority.Token(unit) + "]";

        /// <summary>Every unit, as a formula writes it: «[mm], [cm], [m], [in] o [ft]» (I-74 Lote 26, ADR-0080).</summary>
        public static string Units
            => Unit(LengthUnit.Millimeter) + ", " + Unit(LengthUnit.Centimeter) + ", " + Unit(LengthUnit.Meter) + ", " + Unit(LengthUnit.Inch) + " o " + Unit(LengthUnit.Foot);

        public static string Describe(IEnumerable<ExpressionDiagnosticCode> codes, string source, IEnumerable<SourceSpan?> spans)
        {
            var list = (codes ?? Enumerable.Empty<ExpressionDiagnosticCode>()).ToList();
            var first = list.Count == 0 ? (ExpressionDiagnosticCode?)null : list[0];
            var at = spans?.FirstOrDefault(s => s.HasValue);
            var piece = source != null && at.HasValue && at.Value.Start >= 0 && at.Value.End <= source.Length
                ? ProjectVariableFormulaText.WithoutBraces(source.Substring(at.Value.Start, at.Value.Length).Trim())
                : null;
            switch (first)
            {
                case ExpressionDiagnosticCode.EmptyExpression: return "Después de «=» va la fórmula.";
                case ExpressionDiagnosticCode.UnexpectedCharacter:
                    return string.IsNullOrEmpty(piece) ? "La fórmula lleva un carácter que no admite." : "Carácter no admitido en una fórmula: «" + piece + "».";
                case ExpressionDiagnosticCode.UnexpectedToken: return "Sobra algo, o falta un operador entre dos términos.";
                case ExpressionDiagnosticCode.UnbalancedParenthesis: return "Los paréntesis no cierran: sobra o falta uno.";
                case ExpressionDiagnosticCode.UnterminatedName: return "Falta cerrar una llave «}».";
                case ExpressionDiagnosticCode.InvalidNumber: return "Hay un número mal escrito.";
                case ExpressionDiagnosticCode.AmbiguousDecimalComma:
                    return "Usa punto decimal (6.5). La coma solo separa argumentos, con un espacio detrás: MAX(A, 5).";
                case ExpressionDiagnosticCode.UnknownUnit: return "Unidad no admitida: usa " + Units + ".";
                case ExpressionDiagnosticCode.UnitNotAllowedHere:
                case ExpressionDiagnosticCode.UnitSyntaxNotSupported: return "Escribe la unidad entre corchetes, pegada al número: 100" + Unit(LengthUnit.Millimeter) + ".";
                case ExpressionDiagnosticCode.InvalidQualifier:
                case ExpressionDiagnosticCode.QualifiedNameMismatch: return "La referencia a una variable no es válida.";
                case ExpressionDiagnosticCode.LimitExceeded: return "La fórmula es demasiado larga o tiene demasiados niveles.";
                case ExpressionDiagnosticCode.UnknownSymbol:
                    return string.IsNullOrEmpty(piece) ? "Usa un nombre que no es de ninguna variable."
                        : "No hay ninguna variable llamada «" + Name(piece) + "»."
                          + (VariableTypes.TryParseYesNo(piece, out _) ? " Una condición ya da Sí o No ella sola: =ALTO > 200." : string.Empty);
                case ExpressionDiagnosticCode.AmbiguousName: return "Hay más de una variable con ese nombre.";
                case ExpressionDiagnosticCode.UnknownNamespace:
                case ExpressionDiagnosticCode.ScopeViolation: return "Una variable de proyecto solo puede usar otras variables de proyecto.";
                case ExpressionDiagnosticCode.UnknownFunction:
                    return "Función desconocida" + (string.IsNullOrEmpty(piece) ? string.Empty : " «" + piece + "»") + ": solo hay " + FunctionNames + ".";
                case ExpressionDiagnosticCode.ReservedName: return "Ese nombre está reservado.";
                case ExpressionDiagnosticCode.NameRequired: return "Falta un nombre.";
                case ExpressionDiagnosticCode.OperatorInName: return "Un nombre no puede llevar operadores; escríbelo entre llaves.";
                case ExpressionDiagnosticCode.BrokenReference: return "Usa una variable que ya no está en el dibujo.";
                case ExpressionDiagnosticCode.Cycle: return "La fórmula forma un ciclo.";
                case ExpressionDiagnosticCode.DependencyFailed: return "Depende de una variable que no tiene valor.";
                case ExpressionDiagnosticCode.InvalidArguments: return Arguments(piece);
                case ExpressionDiagnosticCode.DivisionByZero: return "División entre cero.";
                case ExpressionDiagnosticCode.NonFiniteResult: return "El resultado no es un número finito.";
                case ExpressionDiagnosticCode.OutOfRange: return "El resultado queda fuera del rango admitido.";
                case ExpressionDiagnosticCode.ChainedComparison: return "No se encadenan comparaciones: en vez de A < B < C, escribe Y(A < B, B < C).";
                case ExpressionDiagnosticCode.ConditionNeededByIf:
                    return "SI necesita una condición en su primer lugar, por ejemplo ALTO > 200" + (string.IsNullOrEmpty(piece) ? "." : ", y «" + Name(piece) + "» da un número.");
                case ExpressionDiagnosticCode.ConditionNeeded:
                    return string.IsNullOrEmpty(piece) ? "Y, O y NO necesitan condiciones, por ejemplo ALTO > 200."
                        : "Y, O y NO necesitan condiciones, y «" + Name(piece) + "» da un número: compáralo, por ejemplo " + piece + " > 0.";
                case ExpressionDiagnosticCode.NumberNeeded:
                    return string.IsNullOrEmpty(piece) ? "Una condición no se suma ni se multiplica: usa SI(condición, 1, 0)."
                        : "«" + Name(piece) + "» da Sí o No, y ahí va un número: usa SI(" + piece + ", 1, 0).";
                case ExpressionDiagnosticCode.NumberNeededByComparison:
                    return string.IsNullOrEmpty(piece) ? "Compara dos números."
                        : "Compara dos números: «" + Name(piece) + "» ya da Sí o No. Escríbelo solo, o NO(" + piece + ").";
                case ExpressionDiagnosticCode.BranchesOfDifferentKind: return "Los dos valores de SI tienen que ser de la misma clase: dos números o dos condiciones.";
                case ExpressionDiagnosticCode.ResultKindMismatch: return "La fórmula no da lo que la variable guarda: Sí o No si es Sí/No, y un número si no.";
                default: return "La fórmula no es válida.";
            }
        }

        /// <summary>The functions of a formula, as the texts list them: the one place a new one is named (I-74 Lote 22).</summary>
        public const string FunctionNames = "MIN, MAX, ABS, SI, Y, O y NO";

        /// <summary>
        /// Why a whole formula does not go where it was written (I-74 Lote 22, ADR-0067 §5): it gives a number where a Sí/No goes, or Sí or No
        /// where a number goes, and what to write instead with it.
        /// </summary>
        internal static string OtherKind(ExpressionResultKind wanted, string formula)
        {
            var written = ProjectVariableFormulaText.WithoutBraces(formula).Trim();
            if (written.StartsWith("=", StringComparison.Ordinal)) written = written.Substring(1).Trim();
            return wanted == ExpressionResultKind.Condition
                ? "«" + Name(written) + "» da un número, y aquí va una condición: escribe una comparación, por ejemplo =ALTO > 200."
                : "«" + Name(written) + "» da Sí o No, y aquí va un número: usa =SI(" + written + ", 1, 0).";
        }

        // A name between braces, without them: a text says the variable as it is called. Any other piece, as it is written.
        private static string Name(string piece)
            => piece.Length > 2 && piece[0] == '{' && piece.IndexOf('}') == piece.Length - 1 ? piece.Trim('{', '}', ' ') : piece;

        // What the function of a call takes; the call is known while it is written, not when it is read from a file.
        private static string Arguments(string call)
        {
            var open = call?.IndexOf('(') ?? -1;
            if (open < 0 || !FunctionRegistry.Productive.TryResolveName(call.Substring(0, open).Trim(), out var function))
                return "Una función no lleva los argumentos que necesita, separados por «, »: SI tres, ABS y NO uno, y MIN, MAX, Y y O dos o más.";

            switch (function)
            {
                case FunctionId.If: return "SI lleva tres argumentos: SI(condición, valor si se cumple, valor si no).";
                case FunctionId.And:
                case FunctionId.Or: return "Y y O llevan dos condiciones o más, separadas por «, ».";
                case FunctionId.Not: return "NO lleva una sola condición.";
                default: return "MIN y MAX llevan dos argumentos o más, y ABS uno, separados por «, ».";
            }
        }
    }
}
