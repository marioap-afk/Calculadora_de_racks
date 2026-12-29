using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text;
using RackCad.Application.Catalogs;
using RackCad.Application.Persistence;
using RackCad.Application.ProjectVariables;
using RackCad.Application.RackFrames;
using RackCad.Application.Systems.Selective;
using RackCad.Domain.Systems.Selective;

namespace RackCad.Application.VentanaRackCad
{
    /// <summary>
    /// I-76: the frente and level templates in the rules of the templates of a drawing (the Owner, 2026-12-14). They are of the Selectivo only.
    /// As with the cabeceras, the register rules and a template only the racks carry takes the version most racks have; a change goes to every
    /// rack through its own draft. One rack that cannot take a change stops the write, and says why, so the page can offer to leave it as it
    /// is: with its frentes or cells as its own.
    /// </summary>
    public static partial class DrawingTemplatesRules
    {
        // ------------------------------------------------------------------ the read

        /// <summary>The frente and level templates of the drawing without where they are used (what the editor of a rack offers).</summary>
        public static IReadOnlyList<DrawingSystemTemplate> OfferedSystems(DrawingTemplatesRegister register, IEnumerable<TemplateRackSource> racks, ProjectVariablesReadResult variables)
        {
            if (register == null || !register.IsReadable) return Array.Empty<DrawingSystemTemplate>();
            var uses = new List<TemplateSystemUse>();
            foreach (var rack in (racks ?? Enumerable.Empty<TemplateRackSource>()).Where(MayUseSystems))
            {
                var open = Open(rack, variables, SelectiveLinkedContext.Of(null), out _, out _); // solo lee qué plantilla usa: no hace falta el catálogo
                if (open != null) uses.AddRange(SystemUsesOf(rack.RackId, NameOf(rack), open.Design));
            }

            return EffectiveSystems(register, uses);
        }

        /// <summary>
        /// The text of the register with the frente and level templates of <paramref name="nowAndBefore"/> it lacks; null when there is
        /// nothing to add or when the register cannot be read.
        /// </summary>
        public static string AdoptSystems(DrawingTemplatesRegister register, IEnumerable<DrawingSystemTemplate> nowAndBefore)
        {
            if (register == null || !register.IsReadable) return null;
            var templates = register.Systems.ToList();
            foreach (var template in (nowAndBefore ?? Enumerable.Empty<DrawingSystemTemplate>()).Where(SelectiveSystemTemplates.IsUsable))
            {
                if (!register.IsUnread(template.Id) && SelectiveSystemTemplates.Find(templates, template.Id) == null && DrawingCabeceraTemplates.Find(register.Cabeceras, template.Id) == null)
                    templates.Add(SelectiveSystemTemplates.CopyOf(template));
            }

            return templates.Count == register.Systems.Count ? null : register.WithSystems(templates);
        }

        // Cheap: only a Selectivo whose design writes the templates (SelectivePalletDesignDocument writes the list only with one).
        private static bool MayUseSystems(TemplateRackSource rack)
            => rack?.DesignJson != null && !string.IsNullOrWhiteSpace(rack.RackId) && rack.RackKind == TemplateRackKind.Selective
               && rack.DesignJson.Contains("\"" + nameof(SelectivePalletDesignDocument.SystemTemplates) + "\"", StringComparison.OrdinalIgnoreCase);

        private static IEnumerable<TemplateSystemUse> SystemUsesOf(string rackId, string name, SelectivePalletDesign design)
            => SelectiveSystemTemplates.Places(design).GroupBy(p => p.Template.Id, StringComparer.OrdinalIgnoreCase)
                .Select(g => new TemplateSystemUse(rackId, name, Math.Max(1, design.DepthCount), SelectiveSystemTemplates.CopyOf(g.First().Template), g.ToList()));

        private static IReadOnlyList<DrawingSystemTemplate> EffectiveSystems(DrawingTemplatesRegister register, IReadOnlyList<TemplateSystemUse> uses)
        {
            var templates = register.Systems.Select(SelectiveSystemTemplates.CopyOf).ToList();
            foreach (var group in uses.GroupBy(u => u.Version.Id, StringComparer.OrdinalIgnoreCase))
            {
                if (SelectiveSystemTemplates.Find(templates, group.Key) != null || DrawingCabeceraTemplates.Find(register.Cabeceras, group.Key) != null || register.IsUnread(group.Key)) continue;
                var versions = new List<(DrawingSystemTemplate Version, int Racks)>();
                foreach (var use in group)
                {
                    var at = versions.FindIndex(v => SelectiveSystemTemplates.SameVersion(v.Version, use.Version));
                    if (at < 0) versions.Add((use.Version, 1));
                    else versions[at] = (versions[at].Version, versions[at].Racks + 1);
                }

                templates.Add(SelectiveSystemTemplates.CopyOf(versions.OrderByDescending(v => v.Racks).First().Version)); // stable: the first rack on a tie
            }

            return templates.OrderBy(t => t.Kind).ThenBy(t => t.Name, StringComparer.CurrentCultureIgnoreCase).ThenBy(t => t.Id, StringComparer.OrdinalIgnoreCase).ToList();
        }

        private static void AppendSystems(StringBuilder text, DrawingTemplatesRegister register, IEnumerable<DrawingSystemTemplateEntry> systems)
        {
            foreach (var entry in systems ?? Enumerable.Empty<DrawingSystemTemplateEntry>())
            {
                text.Append("\n#").Append(register.WithSystems(new[] { entry.Template }));
                foreach (var use in entry.Uses)
                {
                    text.Append('\n').Append(use.RackId.ToUpperInvariant()).Append('|').Append(register.WithSystems(new[] { use.Version })).Append('|');
                    foreach (var place in use.Places) text.Append(FormattableString.Invariant($"{place.Fondo}:{place.Front}:{place.Level?.ToString(CultureInfo.InvariantCulture) ?? "-"};"));
                }
            }
        }

        // ------------------------------------------------------------------ the write

        /// <summary>Why a frente or level template with that name cannot be saved among the others of the drawing; null when it can.</summary>
        public static string SystemNameProblem(string name, string id, IEnumerable<DrawingSystemTemplate> templates)
        {
            if (string.IsNullOrWhiteSpace(name)) return "Escribe un nombre para la plantilla.";
            return (templates ?? Enumerable.Empty<DrawingSystemTemplate>())
                .Any(t => !SelectiveSystemTemplates.SameId(t.Id, id) && string.Equals(t.Name?.Trim(), name.Trim(), StringComparison.CurrentCultureIgnoreCase))
                ? "Ya hay una plantilla de frente o de nivel con ese nombre en el dibujo. Escribe otro."
                : null;
        }

        private static TemplatesWritePlan PlanSaveSystem(DrawingTemplatesRegister register, IReadOnlyList<TemplateRackSource> racks, ProjectVariablesReadResult variables,
            RackCatalog catalog, TemplatesDoorWrite write, DrawingTemplatesSnapshot now)
        {
            var template = SelectiveSystemTemplates.CopyOf(write.SystemTemplate);
            if (!SelectiveSystemTemplates.IsUsable(template))
                return TemplatesWritePlan.Refused("A la plantilla le falta algún nivel completo (tarima, tarimas por nivel y larguero): no se escribió nada.");
            if (register.IsUnread(template.Id)) return TemplatesWritePlan.Refused(DrawingTemplatesRegister.UnreadText);
            if (now.Find(template.Id) != null) return TemplatesWritePlan.Refused("Ese identificador ya es de una plantilla de cabecera: no se escribió nada.");
            var existing = now.FindSystem(template.Id);
            if (existing != null && existing.Template.Kind != template.Kind)
                return TemplatesWritePlan.Refused("Una plantilla de frente no se convierte en una de nivel, ni al revés: no se escribió nada.");
            var others = now.Systems.Select(t => t.Template).Where(t => !SelectiveSystemTemplates.SameId(t.Id, template.Id)).ToList();
            var problem = SystemNameProblem(template.Name, template.Id, others);
            if (problem != null) return TemplatesWritePlan.Refused(problem);
            var links = write.Links ?? register.LinksOf(template.Id); // I-74 Lote 21: its numbers are the ones its variables give now
            if (LinksRefusal(TemplateEffectiveDesign.Resolve(template, links, variables, catalog, out var given)) is { } stale) return TemplatesWritePlan.Refused(stale);

            template.Name = template.Name.Trim();
            var keep = new HashSet<string>(write.KeepOwnRackIds ?? Array.Empty<string>(), StringComparer.OrdinalIgnoreCase);
            // A rack that already carries the template as it is is not redrawn: a change of name only writes the register.
            var uses = (existing?.Uses ?? Array.Empty<TemplateSystemUse>())
                .Where(u => keep.Contains(u.RackId) || !SelectiveSystemTemplates.SameVersion(u.Version, template)).ToList();
            var items = EditSystems(uses, racks, variables, catalog, write,
                use => keep.Contains(use.RackId) ? SystemChange.Release(template.Id) : SystemChange.Update(template), out var refusal, out var problems);
            if (refusal != null) return TemplatesWritePlan.Refused(refusal) with { Problems = problems };

            others.Add(template);
            var updated = uses.Count(u => !keep.Contains(u.RackId));
            var kept = uses.Count - updated;
            var done = "Plantilla «" + template.Name + "» guardada en el dibujo"
                       + (updated > 0 ? "; se actualiz" + (updated == 1 ? "ó " : "aron ") + DrawingTemplatesText.Racks(updated) : string.Empty)
                       + (kept > 0 ? "; " + DrawingTemplatesText.Racks(kept) + (kept == 1 ? " se quedó" : " se quedaron") + " con " + OwnWords(template.Kind) : string.Empty) + ".";
            return new TemplatesWritePlan(null, register.With(register.Cabeceras, others, LinksOfOne(template.Id, given)), items, done);
        }

        private static TemplatesWritePlan PlanDeleteSystem(DrawingTemplatesRegister register, IReadOnlyList<TemplateRackSource> racks, ProjectVariablesReadResult variables,
            RackCatalog catalog, TemplatesDoorWrite write, DrawingTemplatesSnapshot now)
        {
            var entry = now.FindSystem(write.DeleteId);
            DrawingSystemTemplate other = null;
            if (write.ReplacementId != null)
            {
                other = SelectiveSystemTemplates.SameId(write.ReplacementId, write.DeleteId) ? null : now.FindSystem(write.ReplacementId)?.Template;
                if (other == null) return TemplatesWritePlan.Refused("La plantilla que la sustituiría ya no está en el dibujo: no se escribió nada.");
                if (other.Kind != entry.Template.Kind) return TemplatesWritePlan.Refused("Una plantilla de frente solo se cambia por otra de frente, y una de nivel por otra de nivel.");
            }

            // A rack that could not take the other template (a fixed cabecera that would no longer reach) may be left as it is (KeepOwnRackIds).
            var keep = new HashSet<string>(write.KeepOwnRackIds ?? Array.Empty<string>(), StringComparer.OrdinalIgnoreCase);
            var items = EditSystems(entry.Uses, racks, variables, catalog, write,
                use => other == null || keep.Contains(use.RackId) ? SystemChange.Release(write.DeleteId) : SystemChange.Replace(write.DeleteId, other),
                out var refusal, out var problems);
            if (refusal != null) return TemplatesWritePlan.Refused(refusal) with { Problems = problems };

            var count = entry.Uses.Count;
            var replaced = other == null ? 0 : entry.Uses.Count(u => !keep.Contains(u.RackId));
            var kept = count - replaced;
            var done = "Plantilla «" + entry.Template.Name + "» eliminada"
                       + (count == 0 ? "."
                           : ": " + (replaced > 0 ? DrawingTemplatesText.Racks(replaced) + (replaced == 1 ? " usa ahora «" : " usan ahora «") + other.Name + "»" : string.Empty)
                             + (replaced > 0 && kept > 0 ? "; " : string.Empty)
                             + (kept > 0 ? DrawingTemplatesText.Racks(kept) + (kept == 1 ? " se quedó" : " se quedaron") + " con " + OwnWords(entry.Template.Kind) : string.Empty) + ".");
            return new TemplatesWritePlan(null, register.WithSystems(now.Systems.Select(t => t.Template).Where(t => !SelectiveSystemTemplates.SameId(t.Id, write.DeleteId))), items, done);
        }

        private static string OwnWords(DrawingSystemTemplateKind kind)
            => kind == DrawingSystemTemplateKind.Frente ? "esos frentes como propios" : "esas celdas como propias";

        // What the page does to one rack: the template takes a new version, or another template takes its place, or it is released and the
        // frentes or cells keep what they have, as their own.
        private sealed record SystemChange(string Id, DrawingSystemTemplate Template)
        {
            public static SystemChange Update(DrawingSystemTemplate template) => new SystemChange(template.Id, template);

            public static SystemChange Replace(string id, DrawingSystemTemplate other) => new SystemChange(id, other);

            public static SystemChange Release(string id) => new SystemChange(id, null);

            public bool Releases => Template == null;
        }

        private static IReadOnlyList<UpdateAllItem> EditSystems(IReadOnlyList<TemplateSystemUse> uses, IReadOnlyList<TemplateRackSource> racks, ProjectVariablesReadResult variables,
            RackCatalog catalog, TemplatesDoorWrite write, Func<TemplateSystemUse, SystemChange> change, out string refusal, out IReadOnlyList<TemplateRackProblem> problems)
        {
            var items = new List<UpdateAllItem>();
            var found = new List<TemplateRackProblem>();
            foreach (var use in uses)
            {
                var source = racks.First(r => string.Equals(r.RackId, use.RackId, StringComparison.OrdinalIgnoreCase));
                var reason = EditOneSystem(use, source, variables, catalog, write, change(use), out var item);
                if (reason == null) items.Add(item);
                else found.Add(new TemplateRackProblem(use.RackId, use.RackName, reason.Trim()));
            }

            problems = found;
            refusal = found.Count == 0 ? null : "No se escribió nada. " + string.Join(" ", found.Select(p => UpdateAllText.Quoted(p.RackName) + ": " + p.Reason));
            return items;
        }

        private static string EditOneSystem(TemplateSystemUse use, TemplateRackSource source, ProjectVariablesReadResult variables, RackCatalog catalog, TemplatesDoorWrite write,
            SystemChange change, out UpdateAllItem item)
        {
            item = null;
            var context = SelectiveLinkedContext.Of(catalog);
            var open = Open(source, variables, context, out var saved, out var reason);
            if (open == null) return reason;
            var draft = new SelectiveDraftEditor(catalog);
            if (!draft.LoadFrom(open.Design, open.LinkedPropertyStates, saved.Name)) return draft.LastError ?? "No se pudo resolver el rack.";
            draft.SetOpening(SelectiveOpeningObservation.Observe(open, context));
            var before = draft.CabecerasBelowTop();
            var edit = change.Releases ? draft.ReleaseSystemTemplate(change.Id) : draft.ReplaceSystemTemplate(change.Id, change.Template);
            if (edit.Refused) return edit.Error;
            if (!draft.Recompose()) return draft.LastError;
            if (draft.OutputBlockReason != null) return draft.OutputBlockReason;
            // A cabecera of a height of its own that no longer reaches the top level is the user's to decide: the page says so.
            var lost = change.Releases ? null : draft.CabecerasNoLongerReaching(before, draft.CabecerasBelowTop());
            if (lost != null) return lost;
            var snapshot = draft.SnapshotForWrite();
            if (snapshot == null) return "No hay un diseño válido que escribir.";
            item = new UpdateAllItem(UpdateAllSystem.Selective, source.RackId, use.RackName, Selective: new SelectiveDoorWrite(write.RequestId, write.Session, source.RackId,
                snapshot.Name, snapshot.Design, snapshot.System, snapshot.LinkedPropertyFinalStates, Opening: snapshot.Opening));
            return null;
        }

        // ------------------------------------------------------------------ the words

        /// <summary>«F1, F3 a F5» for frentes, «F1 (N2, N3), F4 (N1)» for cells; «Fondo 1: … · Fondo 2: …» with several fondos.</summary>
        public static string SystemPlaces(IEnumerable<SelectiveSystemTemplatePlace> places, int fondoCount)
            => string.Join(" · ", (places ?? Enumerable.Empty<SelectiveSystemTemplatePlace>()).GroupBy(p => p.Fondo).OrderBy(g => g.Key)
                .Select(g => (fondoCount > 1 ? "Fondo " + Number(g.Key) + ": " : string.Empty) + FondoPlaces(g.ToList())));

        private static string FondoPlaces(IReadOnlyList<SelectiveSystemTemplatePlace> places)
        {
            var parts = new List<string>();
            var fronts = places.Where(p => p.Level == null).Select(p => p.Front).Distinct().OrderBy(f => f).ToList();
            if (fronts.Count > 0) parts.Add(RunsOf("F", fronts));
            foreach (var front in places.Where(p => p.Level != null).GroupBy(p => p.Front).OrderBy(g => g.Key))
                parts.Add("F" + Number(front.Key) + " (" + RunsOf("N", front.Select(p => p.Level.Value).Distinct().OrderBy(l => l).ToList()) + ")");
            return string.Join(", ", parts);
        }

        private static string RunsOf(string letter, IReadOnlyList<int> indices)
        {
            var parts = new List<string>();
            for (var i = 0; i < indices.Count;)
            {
                var last = i;
                while (last + 1 < indices.Count && indices[last + 1] == indices[last] + 1) last++;
                if (last - i >= 2)
                {
                    parts.Add(letter + Number(indices[i]) + " a " + letter + Number(indices[last]));
                    i = last + 1;
                }
                else
                {
                    parts.Add(letter + Number(indices[i]));
                    i++;
                }
            }

            return string.Join(", ", parts);
        }
    }
}
