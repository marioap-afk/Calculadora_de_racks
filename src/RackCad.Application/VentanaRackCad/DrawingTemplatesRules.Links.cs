using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json;
using RackCad.Application.Catalogs;
using RackCad.Application.Persistence;
using RackCad.Application.ProjectVariables;
using RackCad.Application.RackFrames;
using RackCad.Application.Systems.Selective;
using RackCad.Application.Workspace;
using RackCad.Domain.RackFrames;
using RackCad.Domain.Systems.Selective;

namespace RackCad.Application.VentanaRackCad
{
    /// <summary>One template that follows variables, for the page «Variables» (I-74 Lote 21, ADR-0066): what governs it and the racks that use it.</summary>
    public sealed record LinkedTemplateUse(string Id, string Name, TemplateLinks Links, IReadOnlyList<(string RackId, string RackName)> Racks)
    {
        /// <summary>The racks that have it as the drawing has it: the ones a change of its variables reaches.</summary>
        public IReadOnlyList<string> CurrentRackIds { get; init; } = Array.Empty<string>();

        /// <summary>«la plantilla «Estándar»».</summary>
        public string Words => "la plantilla " + UpdateAllText.Quoted(Name);

        /// <summary>The fields of the template that follow that variable, as a text lists them.</summary>
        public IReadOnlyList<string> FieldsFollowing(VariableId variable) => Named(Links.PropertiesBoundTo(variable));

        /// <summary>The fields whose formula names that variable.</summary>
        public IReadOnlyList<string> FieldsInAFormula(VariableId variable) => Named(Links.PropertiesReading(variable).Except(Links.PropertiesBoundTo(variable)));

        private static IReadOnlyList<string> Named(IEnumerable<PropertyId> properties)
            => SelectiveLinkedPropertyLabels.Grouped(SelectiveLinkedPropertyLabels.Ordered(properties), property => SelectiveLinkedPropertyLabels.Title(property) ?? property.Value);

        public bool Reads(VariableId variable) => Links.PropertiesReading(variable).Count > 0;

        /// <summary>Some field names the variable inside a formula: «Desvincular todos y eliminar» does not take it from there.</summary>
        public bool ReadsInAFormula(VariableId variable) => Links.PropertiesReading(variable).Count > Links.PropertiesBoundTo(variable).Count;
    }

    /// <summary>
    /// What a change of the variables does to the templates of the drawing (I-74 Lote 21, ADR-0066): the register with their new numbers and the
    /// racks that use them, all in the one write of the variables. <see cref="Reason"/> refuses the whole of it. <see cref="RegisterJson"/> is null
    /// when no template changes.
    /// </summary>
    public sealed record TemplatesFollowPlan(string Reason, string RegisterJson, IReadOnlyList<UpdateAllItem> Racks, IReadOnlyList<string> Templates, string Notice = null)
    {
        public static TemplatesFollowPlan Nothing { get; } = new TemplatesFollowPlan(null, null, Array.Empty<UpdateAllItem>(), Array.Empty<string>());

        internal static TemplatesFollowPlan Refused(string reason) => new TemplatesFollowPlan(reason, null, Array.Empty<UpdateAllItem>(), Array.Empty<string>());

        public bool CanWrite => Reason == null;

        public bool ChangesTemplates => RegisterJson != null;

        public IReadOnlyList<string> RackIds => Racks.Select(rack => rack.RackId).ToList();

        /// <summary>«; la plantilla «A» tiene ya los valores nuevos», for the answer of the write; empty when none changed.</summary>
        public string DoneText => DoneTextOf(Templates);

        public static string DoneTextOf(IReadOnlyList<string> templates) => templates is not { Count: > 0 } ? string.Empty
            : "; " + WordsOf(templates) + (templates.Count == 1 ? " tiene" : " tienen") + " ya los valores nuevos";

        /// <summary>«la plantilla «A»», «las plantillas «A» y «B»».</summary>
        internal static string WordsOf(IReadOnlyList<string> templates)
            => (templates.Count == 1 ? "la plantilla " : "las plantillas ") + UpdateAllText.List(templates.Select(UpdateAllText.Quoted));
    }

    /// <summary>
    /// What a draft of the variables would do to the templates, for the page «Variables» while it is written: why it could not, or the templates that
    /// take other values and the racks redrawn through them.
    /// </summary>
    public sealed record TemplatesPreview(string Reason, IReadOnlyList<string> Templates, IReadOnlyList<string> RackIds, string Notice = null)
    {
        public static TemplatesPreview Nothing { get; } = new TemplatesPreview(null, Array.Empty<string>(), Array.Empty<string>());

        /// <summary>The racks of a template are judged with their drawing in front, by the write: «Comprobar» says so instead of promising it. Null when there is none.</summary>
        public string MeasuredText => Templates.Count == 0 || RackIds.Count == 0 ? null
            : "Los racks que usan " + TemplatesFollowPlan.WordsOf(Templates) + " se miden al escribir: si alguno no admite los valores nuevos, no se escribe nada.";
    }

    /// <summary>
    /// I-74 Lote 21 (ADR-0066): the variables of the templates of the drawing. The links are in the register and the numbers in the template, so the
    /// racks read the templates as always. A save puts the numbers the variables give, and a change of a variable changes the template and the racks
    /// that use it, as a save of the page would: all or none.
    /// </summary>
    public static partial class DrawingTemplatesRules
    {
        // ------------------------------------------------------------------ the read

        /// <summary>The templates that follow variables and the racks that use each one; none when the register cannot be read.</summary>
        public static IReadOnlyList<LinkedTemplateUse> LinkedTemplates(DrawingTemplatesRegister register, IReadOnlyList<TemplateRackSource> racks, ProjectVariablesReadResult variables,
            RackCatalog catalog)
        {
            if (register == null || !register.IsReadable || register.Links.Count == 0) return Array.Empty<LinkedTemplateUse>();
            var now = Read(register, racks, variables, catalog);
            return now.Templates.Where(entry => !entry.Links.IsEmpty).Select(entry => new LinkedTemplateUse(entry.Template.Id, entry.Template.Name, entry.Links,
                    entry.Uses.Select(use => (use.RackId, use.RackName)).ToList())
                {
                    CurrentRackIds = entry.Uses.Where(use => DrawingCabeceraTemplates.SameVersion(use.Version, entry.Template)).Select(use => use.RackId).ToList(),
                })
                .Concat(now.Systems.Where(entry => !entry.Links.IsEmpty).Select(entry => new LinkedTemplateUse(entry.Template.Id, entry.Template.Name, entry.Links,
                    entry.Uses.Select(use => (use.RackId, use.RackName)).ToList())
                {
                    CurrentRackIds = entry.Uses.Where(use => SelectiveSystemTemplates.SameVersion(use.Version, entry.Template)).Select(use => use.RackId).ToList(),
                }))
                .ToList();
        }

        /// <summary>
        /// What that change of the variables would do to the templates, without reading the racks again: <paramref name="uses"/> are the ones of
        /// <see cref="LinkedTemplates"/>. The write plans it again over the drawing of then.
        /// </summary>
        public static TemplatesPreview Preview(DrawingTemplatesRegister register, IReadOnlyList<LinkedTemplateUse> uses, ProjectVariablesReadResult before,
            ProjectVariablesReadResult after, RackCatalog catalog)
        {
            var plan = FollowOf(register, before, after, catalog, out var follow);
            if (!plan.CanWrite) return TemplatesPreview.Nothing with { Reason = plan.Reason };
            if (follow == null) return TemplatesPreview.Nothing with { Notice = plan.Notice };
            return new TemplatesPreview(null, follow.Names, (uses ?? Array.Empty<LinkedTemplateUse>())
                .Where(use => follow.Cabeceras.ContainsKey(use.Id) || follow.Systems.ContainsKey(use.Id))
                .SelectMany(use => use.CurrentRackIds).Distinct(StringComparer.OrdinalIgnoreCase).ToList(), plan.Notice);
        }

        /// <summary>
        /// What is to say of the variables of a template as the drawing has it: that they give no value, or other numbers than the ones it has (a build
        /// before this one changed one of the two). Null when there is nothing.
        /// </summary>
        public static string LinksNotice(DrawingCabeceraTemplate template, TemplateLinks links, ProjectVariablesReadResult variables, RackCatalog catalog)
            => links == null || links.IsEmpty ? null : LinksNotice(TemplateEffectiveDesign.Resolve(template, links, variables, catalog));

        /// <summary>The same for a frente or level template.</summary>
        public static string LinksNotice(DrawingSystemTemplate template, TemplateLinks links, ProjectVariablesReadResult variables, RackCatalog catalog)
            => links == null || links.IsEmpty ? null : LinksNotice(TemplateEffectiveDesign.Resolve(template, links, variables, catalog));

        /// <summary>The variables give now other values than the ones the template has: a save puts them.</summary>
        private static bool GivesOthers(EffectiveDesignResult effective) => effective is { IsSuccess: true, Changed: true };

        private static string LinksNotice(EffectiveDesignResult effective)
            => !effective.IsSuccess ? "Sus variables no dan un valor: " + effective.Error
                : effective.Changed ? "Las variables del dibujo dan otros valores a " + MovedText(effective) + ": guarda la plantilla para ponerlos."
                : null;

        private static string MovedText(EffectiveDesignResult effective)
            => UpdateAllText.List(SelectiveLinkedPropertyLabels.Grouped(effective.Moved, property => "«" + (SelectiveLinkedPropertyLabels.Title(property) ?? property.Value) + "»"));

        // ------------------------------------------------------------------ the save of the page

        // The numbers of a template are the ones its variables give at the moment of the write: the page showed them, and another number is another
        // template, that nobody saw.
        private static string LinksRefusal(EffectiveDesignResult effective)
            => !effective.IsSuccess ? "No se escribió nada. " + effective.Error
                : effective.Changed ? "Las variables del dibujo dan ahora otros valores a " + MovedText(effective) + ": no se escribió nada. Vuelve a leer la página."
                : null;

        private static IReadOnlyDictionary<string, TemplateLinks> LinksOfOne(string id, TemplateLinks links) => new Dictionary<string, TemplateLinks> { [id] = links };

        // ------------------------------------------------------------------ what follows a change of the variables

        // The templates a change of the variables reaches: each one as it was and as it is now, and the links each one is left with.
        private sealed class TemplatesFollow
        {
            internal Dictionary<string, (DrawingCabeceraTemplate Was, DrawingCabeceraTemplate Now)> Cabeceras { get; } = new(StringComparer.OrdinalIgnoreCase);

            internal Dictionary<string, (DrawingSystemTemplate Was, DrawingSystemTemplate Now)> Systems { get; } = new(StringComparer.OrdinalIgnoreCase);

            internal Dictionary<string, TemplateLinks> Links { get; } = new(StringComparer.OrdinalIgnoreCase);

            internal List<string> Names { get; } = new();

            // A rack follows only the template it had as it was: with another version it keeps it, and the page «Plantillas» says so.
            internal bool Reaches(TemplateRackUse use) => Cabeceras.TryGetValue(use.Version.Id, out var change) && DrawingCabeceraTemplates.SameVersion(use.Version, change.Was);

            internal bool Reaches(TemplateSystemUse use) => Systems.TryGetValue(use.Version.Id, out var change) && SelectiveSystemTemplates.SameVersion(use.Version, change.Was);
        }

        /// <summary>
        /// What the templates of the drawing take of a change of its variables, with the racks as that change leaves them: <paramref name="before"/>
        /// and <paramref name="after"/> are the variables around it. Only a template whose values change with it is touched, and of the racks that use
        /// it only the ones that had it as it was: one with another version keeps it, and the page «Plantillas» says so. A template linked to a
        /// variable that is gone keeps its number without the link.
        /// </summary>
        public static TemplatesFollowPlan PlanFollow(DrawingTemplatesRegister register, IReadOnlyList<TemplateRackSource> racks, ProjectVariablesReadResult before,
            ProjectVariablesReadResult after, RackCatalog catalog, long requestId, SessionId session)
        {
            var plan = FollowOf(register, before, after, catalog, out var follow) with { Notice = null }; // the plan of the variables says it
            if (follow == null || follow.Cabeceras.Count + follow.Systems.Count == 0) return plan;

            var now = Read(register, racks, after, catalog);
            if (!now.IsReadable) return TemplatesFollowPlan.Refused(now.Error);
            var uses = now.Templates.SelectMany(entry => entry.Uses).Where(follow.Reaches).ToLookup(use => use.RackId, StringComparer.OrdinalIgnoreCase);
            var systemUses = now.Systems.SelectMany(entry => entry.Uses).Where(follow.Reaches).ToLookup(use => use.RackId, StringComparer.OrdinalIgnoreCase);
            var (items, problems) = (new List<UpdateAllItem>(), new List<string>());
            foreach (var rack in racks.Where(rack => uses.Contains(rack.RackId) || systemUses.Contains(rack.RackId)))
            {
                var reason = FollowInRack(rack, uses[rack.RackId].Select(use => (use, follow.Cabeceras[use.Version.Id].Now)).ToList(),
                    systemUses[rack.RackId].Select(use => follow.Systems[use.Version.Id].Now).ToList(), after, catalog, new TemplatesDoorWrite(requestId, session, null, null), out var item);
                if (reason == null) items.Add(item);
                else problems.Add(UpdateAllText.Quoted(NameOf(rack)) + ": " + reason.Trim());
            }

            return problems.Count > 0
                ? TemplatesFollowPlan.Refused("Un rack que usa una plantilla con variables no puede tomar los valores nuevos. " + string.Join(" ", problems))
                : plan with { Racks = items, Notice = now.Notice }; // the notice names a rack that cannot be read: nobody knows whether it uses them
        }

        /// <summary>
        /// Whether that change reaches some template, and the racks it would redraw through them, read with the variables as they are now; or why it
        /// cannot be written; and what is left to say: a template that reads those variables and does not take the change. The racks themselves are
        /// planned by <see cref="PlanFollow"/>, when the change of the variables is in them.
        /// </summary>
        public static (string Reason, bool Follows, IReadOnlyList<string> RackIds, string Notice) FollowedRacks(DrawingTemplatesRegister register, IReadOnlyList<TemplateRackSource> racks,
            ProjectVariablesReadResult before, ProjectVariablesReadResult after, RackCatalog catalog)
        {
            var plan = FollowOf(register, before, after, catalog, out var follow);
            if (follow == null || follow.Cabeceras.Count + follow.Systems.Count == 0) return (plan.Reason, follow != null, Array.Empty<string>(), plan.Notice);
            var now = Read(register, racks, before, catalog);
            return (now.Error, true, now.Templates.SelectMany(entry => entry.Uses).Where(follow.Reaches).Select(use => use.RackId)
                .Concat(now.Systems.SelectMany(entry => entry.Uses).Where(follow.Reaches).Select(use => use.RackId)).Distinct(StringComparer.OrdinalIgnoreCase).ToList(), plan.Notice);
        }

        /// <summary>
        /// Why a change of the variables that does not write the templates cannot be done (the classic window, which knows nothing of them): it would
        /// leave one behind, or it cannot be known. Null when it moves none.
        /// </summary>
        public static string LeftBehind(DrawingTemplatesRegister register, ProjectVariablesReadResult before, ProjectVariablesReadResult after, RackCatalog catalog)
        {
            var plan = FollowOf(register, before, after, catalog, out var follow);
            if (!plan.CanWrite) return plan.Reason + " No se escribió nada.";
            if (follow == null) return plan.Notice == null ? null : plan.Notice + " Cámbiala en la página «Variables» de la ventana RackCad. No se escribió nada.";
            var names = register.Cabeceras.Where(template => follow.Links.ContainsKey(template.Id)).Select(template => template.Name)
                .Concat(register.Systems.Where(template => follow.Links.ContainsKey(template.Id)).Select(template => template.Name)).ToList();
            return (names.Count == 1 ? "La plantilla " : "Las plantillas ") + UpdateAllText.List(names.Select(UpdateAllText.Quoted)) + (names.Count == 1 ? " sigue" : " siguen")
                   + " esa variable: cámbiala en la página «Variables» de la ventana RackCad, que actualiza también la plantilla y los racks que la usan. No se escribió nada.";
        }

        // The register after the change, with no rack yet. «follow» is null when there is nothing to write.
        private static TemplatesFollowPlan FollowOf(DrawingTemplatesRegister register, ProjectVariablesReadResult before, ProjectVariablesReadResult after, RackCatalog catalog,
            out TemplatesFollow follow)
        {
            follow = null;
            if (register == null) return TemplatesFollowPlan.Nothing;
            var gone = GoneVariables(before, after);
            if (!register.IsReadable)
            {
                // Nobody knows which variables its templates follow: none is deleted, as the one a rack that cannot be read may follow, and a change says it.
                if (gone.Count > 0)
                    return TemplatesFollowPlan.Refused(register.Error.Trim() + " Una plantilla puede seguir " + NamesOf(gone, before) + ": no se elimina ninguna variable mientras no se puedan leer.");
                return Moves(before, after) ? TemplatesFollowPlan.Nothing with { Notice = register.Error.Trim() + " Si una plantilla sigue esa variable, no toma el valor nuevo." } : TemplatesFollowPlan.Nothing;
            }

            // The same of one that is not read, for the variables its links name.
            var unread = register.UnreadLinks.Values.SelectMany(links => links.Variables).ToHashSet();
            if (gone.Where(unread.Contains).ToList() is { Count: > 0 } needed)
                return TemplatesFollowPlan.Refused(register.Notice + " Sigue " + NamesOf(needed, before) + ": no se elimina ninguna variable mientras no se pueda leer.");
            var (found, left) = (new TemplatesFollow(), new List<string>());
            if (unread.Count > 0 && Moves(before, after)) left.Add(register.Notice + " Si sigue esa variable, no toma el valor nuevo.");
            if (register.Links.Count == 0) return TemplatesFollowPlan.Nothing with { Notice = left.FirstOrDefault() };
            foreach (var template in register.Cabeceras)
            {
                var now = Follow(template, register.LinksOf(template.Id), gone,
                    (some, read) => (TemplateEffectiveDesign.Resolve(template, some, read, catalog, out var rest), rest), before, after,
                    DrawingCabeceraTemplates.SameVersion, out var refused, out var kept, out var skipped);
                if (refused != null) return FollowRefused(template.Name, refused);
                if (skipped != null) left.Add(SkippedText(template.Name, skipped));
                if (now == null) continue;
                found.Links[template.Id] = kept;
                if (DrawingCabeceraTemplates.SameVersion(template, now)) continue;
                found.Cabeceras[template.Id] = (template, now);
                found.Names.Add(template.Name);
            }

            foreach (var template in register.Systems)
            {
                var now = Follow(template, register.LinksOf(template.Id), gone,
                    (some, read) => (TemplateEffectiveDesign.Resolve(template, some, read, catalog, out var rest), rest), before, after,
                    SelectiveSystemTemplates.SameVersion, out var refused, out var kept, out var skipped);
                if (refused != null) return FollowRefused(template.Name, refused);
                if (skipped != null) left.Add(SkippedText(template.Name, skipped));
                if (now == null) continue;
                found.Links[template.Id] = kept;
                if (SelectiveSystemTemplates.SameVersion(template, now)) continue;
                found.Systems[template.Id] = (template, now);
                found.Names.Add(template.Name);
            }

            var notice = left.Count == 0 ? null : string.Join(" ", left);
            if (found.Links.Count == 0) return TemplatesFollowPlan.Nothing with { Notice = notice };
            follow = found;
            var json = register.With(register.Cabeceras.Select(template => found.Cabeceras.TryGetValue(template.Id, out var change) ? change.Now : template),
                register.Systems.Select(template => found.Systems.TryGetValue(template.Id, out var change) ? change.Now : template), found.Links);
            return new TemplatesFollowPlan(null, json, Array.Empty<UpdateAllItem>(), found.Names, notice);
        }

        private static string SkippedText(string template, string reason)
            => "La plantilla " + UpdateAllText.Quoted(template) + " no toma los valores nuevos, porque otra de sus variables no da un valor: " + reason.Trim();

        private static TemplatesFollowPlan FollowRefused(string template, string reason)
            => TemplatesFollowPlan.Refused("La plantilla " + UpdateAllText.Quoted(template) + " sigue esas variables. " + reason);

        // What one template is after the change of the variables; null when that change is not of it. «kept» are its links, without those of the
        // variables that are gone (what they governed keeps its number) nor those of a level that a variable took away. «skipped» is why the template
        // does not take a change that is of it: another of its variables gave no value before, and gives none now.
        private static T Follow<T>(T template, TemplateLinks links, IReadOnlyCollection<VariableId> gone,
            Func<TemplateLinks, ProjectVariablesReadResult, (EffectiveDesignResult<T> Result, TemplateLinks Left)> resolve,
            ProjectVariablesReadResult before, ProjectVariablesReadResult after, Func<T, T, bool> same, out string refused, out TemplateLinks kept, out string skipped)
            where T : class
        {
            refused = skipped = null;
            kept = links;
            if (links.IsEmpty) return null;
            var without = links.Without(gone.SelectMany(links.PropertiesBoundTo).Distinct());
            var (now, left) = resolve(without, after);
            var (was, _) = resolve(links, before);
            kept = left;
            if (!now.IsSuccess)
            {
                if (was.IsSuccess)
                {
                    refused = now.Error;
                    return null;
                }

                // It already had no value: this change is not what breaks it. It keeps its numbers, without the links of what is gone.
                if (links.Properties.Any(property => !without.Has(property) ? false : Moved(without.Without(without.Properties.Where(other => !other.Equals(property))))))
                    skipped = now.Error;
                kept = without;
                return without.SameAs(links) ? null : template;

                bool Moved(TemplateLinks one)
                    => resolve(one, before).Result is { IsSuccess: true } then && resolve(one, after).Result is { IsSuccess: true } next && !same(then.Design, next.Design);
            }

            return kept.SameAs(links) && was.IsSuccess && same(was.Design, now.Design) ? null : now.Design;
        }

        private static string NamesOf(IEnumerable<VariableId> variables, ProjectVariablesReadResult registry)
            => ProjectVariablesBatch.List(variables.Select(id => "«" + registry.Document.Variables.First(variable => VariableId.TryParse(variable?.VariableId, out var own) && own.Equals(id)).Name + "»").ToList());

        // Some variable that was there is written in another way: the ones its formulas reach move with it.
        private static bool Moves(ProjectVariablesReadResult before, ProjectVariablesReadResult after)
        {
            Dictionary<string, string> Written(ProjectVariablesReadResult registry)
                => (registry?.Document?.Variables ?? new List<ProjectVariableDocument>()).Where(variable => variable?.VariableId != null)
                    .ToDictionary(variable => variable.VariableId, variable => JsonSerializer.Serialize(variable.Definition), StringComparer.OrdinalIgnoreCase);

            var now = Written(after);
            return Written(before).Any(variable => now.TryGetValue(variable.Key, out var written) && written != variable.Value);
        }

        private static IReadOnlyCollection<VariableId> GoneVariables(ProjectVariablesReadResult before, ProjectVariablesReadResult after)
        {
            var left = IdsOf(after);
            return IdsOf(before).Where(id => !left.Contains(id)).ToList();
        }

        private static HashSet<VariableId> IdsOf(ProjectVariablesReadResult registry)
            => (registry?.Document?.Variables ?? new List<ProjectVariableDocument>())
                .Select(variable => VariableId.TryParse(variable?.VariableId, out var id) ? id : default).Where(id => !id.Equals(default)).ToHashSet();

        // One rack takes all its templates at once, through one draft, and is recomposed with all of them: the intermediate ones would be racks nobody asked for.
        private static string FollowInRack(TemplateRackSource source, IReadOnlyList<(TemplateRackUse Use, DrawingCabeceraTemplate Template)> cabeceras,
            IReadOnlyList<DrawingSystemTemplate> systems, ProjectVariablesReadResult variables, RackCatalog catalog, TemplatesDoorWrite write, out UpdateAllItem item)
        {
            item = null;
            if (source.RackKind == TemplateRackKind.Selective) return FollowInSelective(source, cabeceras.Select(change => change.Template).ToList(), systems, variables, catalog, write, out item);
            var (use, template) = cabeceras[0]; // a Dinámico or a Push Back uses one
            if (use.TooLow(template).Count > 0 && use.TooLow(use.Version).Count == 0)
                return "la cabecera de la plantilla " + UpdateAllText.Quoted(template.Name) + " quedaría en " + DrawingTemplatesText.Height(template) + " y ya no llegaría a su último nivel de carga.";
            var update = TemplateChange.Update(template);
            return source.RackKind == TemplateRackKind.Dynamic
                ? EditDynamic(use, source, variables, catalog, write, update, out item)
                : EditPushBack(use, source, variables, catalog, write, update, out item);
        }

        private static string FollowInSelective(TemplateRackSource source, IReadOnlyList<DrawingCabeceraTemplate> cabeceras, IReadOnlyList<DrawingSystemTemplate> systems,
            ProjectVariablesReadResult variables, RackCatalog catalog, TemplatesDoorWrite write, out UpdateAllItem item)
        {
            item = null;
            var context = SelectiveLinkedContext.Of(catalog);
            var open = Open(source, variables, context, out var saved, out var reason);
            if (open == null) return reason;
            var draft = new SelectiveDraftEditor(catalog);
            if (!draft.LoadFrom(open.Design, open.LinkedPropertyStates, saved.Name)) return draft.LastError ?? "No se pudo resolver el rack.";
            draft.SetOpening(SelectiveOpeningObservation.Observe(open, context));
            var before = draft.CabecerasBelowTop();
            foreach (var template in systems)
            {
                if (draft.UpdateSystemTemplate(template) is { Refused: true } refused) return refused.Error;
            }

            foreach (var template in cabeceras)
            {
                if (draft.UpdateTemplate(template) is { Refused: true } refused) return refused.Error;
            }

            if (!draft.Recompose()) return draft.LastError;
            if (draft.OutputBlockReason != null) return draft.OutputBlockReason;
            if (draft.CabecerasNoLongerReaching(before, draft.CabecerasBelowTop()) is { } lost) return lost;
            var snapshot = draft.SnapshotForWrite();
            if (snapshot == null) return "No hay un diseño válido que escribir.";
            item = new UpdateAllItem(UpdateAllSystem.Selective, source.RackId, NameOf(source), Selective: new SelectiveDoorWrite(write.RequestId, write.Session, source.RackId,
                snapshot.Name, snapshot.Design, snapshot.System, snapshot.LinkedPropertyFinalStates, Opening: snapshot.Opening));
            return null;
        }
    }
}
