using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using RackCad.Application.Catalogs;
using RackCad.Application.Persistence;
using RackCad.Application.ProjectVariables;
using RackCad.Application.Systems.Dynamic;
using RackCad.Application.Systems.PickTower;
using RackCad.Application.Systems.Mezzanine;
using RackCad.Application.Systems.PushBack;
using RackCad.Application.Systems.Selective;
using RackCad.Application.Systems.SteelBeams;
using RackCad.Application.Systems.SteelColumns;
using RackCad.Application.Systems.SteelFrames;
using RackCad.Domain.RackFrames;
using RackCad.Domain.Systems.Dynamic;
using RackCad.Domain.Systems.Selective;
using RackCad.Application.RackFrames;

namespace RackCad.Application.VentanaRackCad
{
    /// <summary>
    /// One rack of the drawing that can use a template: its id, the name of its envelope, its inner design as it is stored and its kind
    /// (<see cref="RackEmbedDocument.KindSelective"/>, <see cref="RackEmbedDocument.KindDynamic"/>, <see cref="RackEmbedDocument.KindPushBack"/> or
    /// <see cref="RackEmbedDocument.KindPickTower"/>).
    /// </summary>
    public sealed record TemplateRackSource(string RackId, string Name, string DesignJson, string Kind = RackEmbedDocument.KindSelective)
    {
        /// <summary>The kind of the rack for the page; null for one that cannot use a template.</summary>
        public TemplateRackKind? RackKind => Kind switch
        {
            RackEmbedDocument.KindSelective => TemplateRackKind.Selective,
            RackEmbedDocument.KindDynamic => TemplateRackKind.Dynamic,
            RackEmbedDocument.KindPushBack => TemplateRackKind.PushBack,
            RackEmbedDocument.KindPickTower => TemplateRackKind.PickTower,
            _ => null,
        };
    }

    /// <summary>
    /// What a write of the page does: the text of the register and the racks to redraw, each with the write its own «Actualizar» would make.
    /// </summary>
    public sealed record TemplatesWritePlan(string Reason, string RegisterJson, IReadOnlyList<UpdateAllItem> Racks, string DoneText)
    {
        public bool CanWrite => Reason == null;

        /// <summary>I-76: the racks that could not take the write, when that is why it was refused (the page offers to leave them as they are).</summary>
        public IReadOnlyList<TemplateRackProblem> Problems { get; init; } = Array.Empty<TemplateRackProblem>();

        internal static TemplatesWritePlan Refused(string reason) => new TemplatesWritePlan(reason, null, Array.Empty<UpdateAllItem>(), null);
    }

    /// <summary>
    /// I-76: the pure rules of the templates of a drawing: which there are, where each is used, and what a change writes. The register rules;
    /// a template only the racks carry (made in the editor of a rack, or a drawing of I-75) takes the version most racks have. A change goes
    /// to every rack through the draft editor of the window, so each one is written as its own «Actualizar» would write it.
    /// </summary>
    public static partial class DrawingTemplatesRules
    {
        public const string ChangedText = "Las plantillas del dibujo cambiaron desde que se leyó esta página: no se escribió nada. Revisa la página e inténtalo de nuevo.";

        // ------------------------------------------------------------------ the read

        /// <summary>The templates of the drawing with their racks, posts and top load levels (the page).</summary>
        public static DrawingTemplatesSnapshot Read(DrawingTemplatesRegister register, IEnumerable<TemplateRackSource> racks, ProjectVariablesReadResult variables, RackCatalog catalog)
        {
            if (register == null || !register.IsReadable) return DrawingTemplatesSnapshot.Unreadable(register?.Error);
            var uses = new List<TemplateRackUse>();
            var systemUses = new List<TemplateSystemUse>();
            var unread = new List<string>();
            var mezzanines = new List<(string Template, string Name)>(); // I-78 L05
            var beams = new List<SteelBeamOfDrawing>(); // I-88
            var columns = new List<SteelColumnOfDrawing>();
            var frames = new List<SteelFrameOfDrawing>();
            foreach (var rack in racks ?? Enumerable.Empty<TemplateRackSource>())
            {
                if (rack?.Kind == RackEmbedDocument.KindMezzanine) mezzanines.AddRange(MezzanineSources.TemplatesOf(rack.DesignJson).Select(template => (template, NameOf(rack))));
                if (rack?.Kind == RackEmbedDocument.KindSteelBeam) beams.Add(SteelBeamTemplates.BeamOf(rack.RackId, NameOf(rack), rack.DesignJson));
                if (rack?.Kind == RackEmbedDocument.KindSteelColumn) columns.Add(SteelColumnTemplates.ColumnOf(rack.RackId, NameOf(rack), rack.DesignJson));
                if (rack?.Kind == RackEmbedDocument.KindSteelFrame) frames.Add(SteelFrameTemplates.FrameOf(rack.RackId, NameOf(rack), rack.DesignJson));
                var cabeceras = MayUseTemplates(rack);
                var systems = MayUseSystems(rack);
                if (!cabeceras && !systems) continue;
                var name = NameOf(rack);
                if (systems)
                {
                    // I-76: a Selectivo with frente or level templates is opened once for both.
                    var open = Open(rack, variables, SelectiveLinkedContext.Of(catalog), out _, out _);
                    if (open == null)
                    {
                        unread.Add(name);
                        continue;
                    }

                    if (cabeceras) uses.AddRange(UsesOf(rack.RackId, name, open.Design, catalog == null ? null : Resolve(open.Design, catalog)));
                    systemUses.AddRange(SystemUsesOf(rack.RackId, name, open.Design));
                    continue;
                }

                var rackUses = UsesOf(rack, name, variables, catalog);
                if (rackUses == null) unread.Add(name);
                else uses.AddRange(rackUses);
            }

            var systemEntries = EffectiveSystems(register, systemUses)
                .Select(t => (Template: t, Links: register.LinksOf(t.Id)))
                .Select(entry => (entry.Template, entry.Links, Effective: catalog == null || entry.Links.IsEmpty ? null : TemplateEffectiveDesign.Resolve(entry.Template, entry.Links, variables, catalog)))
                .Select(entry => new DrawingSystemTemplateEntry(entry.Template, systemUses.Where(u => SelectiveSystemTemplates.SameId(u.Version.Id, entry.Template.Id))
                    .OrderBy(u => u.RackName, StringComparer.CurrentCultureIgnoreCase).ThenBy(u => u.RackId, StringComparer.OrdinalIgnoreCase).ToList())
                {
                    Mezzanines = mezzanines.Where(one => SelectiveSystemTemplates.SameId(one.Template, entry.Template.Id)).Select(one => one.Name).OrderBy(one => one, StringComparer.CurrentCultureIgnoreCase).ToList(),
                    Links = entry.Links,
                    LinksNotice = entry.Effective == null ? null : LinksNotice(entry.Effective),
                    GivesOthers = GivesOthers(entry.Effective),
                })
                .ToList();
            var templates = Effective(register, uses)
                .Select(t => (Template: t, Links: register.LinksOf(t.Id)))
                .Select(entry => (entry.Template, entry.Links, Effective: catalog == null || entry.Links.IsEmpty ? null : TemplateEffectiveDesign.Resolve(entry.Template, entry.Links, variables, catalog)))
                .Select(entry => new DrawingTemplateEntry(entry.Template, uses.Where(u => DrawingCabeceraTemplates.SameId(u.Version.Id, entry.Template.Id))
                    .OrderBy(u => u.RackName, StringComparer.CurrentCultureIgnoreCase).ThenBy(u => u.RackId, StringComparer.OrdinalIgnoreCase).ToList())
                {
                    Links = entry.Links,
                    LinksNotice = entry.Effective == null ? null : LinksNotice(entry.Effective),
                    GivesOthers = GivesOthers(entry.Effective),
                })
                .ToList();
            var notice = unread.Count == 0 ? null
                : "No se pudo leer " + UpdateAllText.List(unread.Select(UpdateAllText.Quoted)) + ": si usan una plantilla, aquí no aparecen y no se actualizan.";
            return new DrawingTemplatesSnapshot(null, templates, notice, FingerprintOf(register, templates, systemEntries, unread)) { Systems = systemEntries, Variables = variables, Beams = SteelBeamTemplates.Of(register, beams), Columns = SteelColumnTemplates.Of(register, columns), Frames = SteelFrameTemplates.Of(register, frames) };
        }

        /// <summary>The templates of the drawing without where they are used (the list the editor of a rack offers); none when the register cannot be read.</summary>
        public static IReadOnlyList<DrawingCabeceraTemplate> Offered(DrawingTemplatesRegister register, IEnumerable<TemplateRackSource> racks, ProjectVariablesReadResult variables)
        {
            if (register == null || !register.IsReadable) return Array.Empty<DrawingCabeceraTemplate>();
            var uses = new List<TemplateRackUse>();
            foreach (var rack in (racks ?? Enumerable.Empty<TemplateRackSource>()).Where(MayUseTemplates))
            {
                uses.AddRange(UsesOf(rack, NameOf(rack), variables, null) ?? Enumerable.Empty<TemplateRackUse>());
            }

            return Effective(register, uses);
        }

        /// <summary>
        /// The text of the register after a rack is written: the templates it has now, and those it had before, that the register lacks join
        /// it. So a template is of the drawing from then on, and a post that goes back to «Calculada» does not erase it. Null when there is
        /// nothing to add, or when the register cannot be read (it is never written over).
        /// </summary>
        public static string Adopt(DrawingTemplatesRegister register, params SelectivePalletDesignDocument[] nowAndBefore)
        {
            var designs = (nowAndBefore ?? Array.Empty<SelectivePalletDesignDocument>()).Where(CarriesTemplates).Select(d => d.ToDomain()).ToList();
            var cabeceras = AdoptTemplates(register, designs.SelectMany(d => d.CabeceraTemplates));
            // I-76: the frente and level templates the rack carries join the register the same way.
            var adopted = cabeceras == null ? register : DrawingTemplatesRegister.Parse(cabeceras);
            return AdoptSystems(adopted, designs.SelectMany(d => d.SystemTemplates)) ?? cabeceras;
        }

        /// <summary>
        /// <see cref="Adopt"/> for a Dinámico or a Push Back: <paramref name="nowAndBefore"/> are the templates of the rack written and of
        /// the rack it replaced (none is null-safe).
        /// </summary>
        public static string AdoptTemplates(DrawingTemplatesRegister register, IEnumerable<DrawingCabeceraTemplate> nowAndBefore)
        {
            if (register == null || !register.IsReadable) return null;
            var templates = register.Cabeceras.ToList();
            foreach (var template in (nowAndBefore ?? Enumerable.Empty<DrawingCabeceraTemplate>()).Where(t => t != null))
            {
                if (DrawingCabeceraTemplates.IsUsable(template) && DrawingCabeceraTemplates.Find(templates, template.Id) == null) templates.Add(template);
            }

            return templates.Count == register.Cabeceras.Count ? null : register.With(templates);
        }

        /// <summary>The design carries templates, or the «cabecera tipo» of I-75 that is read as one.</summary>
        public static bool CarriesTemplates(SelectivePalletDesignDocument design)
            => design?.CabeceraTemplates?.Count > 0 || design?.CabeceraType?.Cabecera != null || design?.SystemTemplates?.Count > 0;

        private static string NameOf(TemplateRackSource rack) => string.IsNullOrWhiteSpace(rack.Name) ? "Rack sin nombre" : rack.Name.Trim();

        // Cheap: only the designs that can carry a template are read (what SelectivePalletDesignDocument and DynamicRackSystemDocument write
        // only with one).
        private static bool MayUseTemplates(TemplateRackSource rack)
            => rack?.DesignJson != null && !string.IsNullOrWhiteSpace(rack.RackId) && rack.RackKind switch
            {
                TemplateRackKind.Selective => rack.DesignJson.Contains("\"" + nameof(SelectivePalletDesignDocument.CabeceraTemplates) + "\"", StringComparison.OrdinalIgnoreCase)
                                              || rack.DesignJson.Contains("\"" + nameof(SelectivePalletDesignDocument.CabeceraType) + "\"", StringComparison.OrdinalIgnoreCase),
                TemplateRackKind.Dynamic or TemplateRackKind.PushBack or TemplateRackKind.PickTower // the same name in the three documents
                    => rack.DesignJson.Contains("\"" + nameof(DynamicRackSystemDocument.CabeceraTemplate) + "\"", StringComparison.OrdinalIgnoreCase),
                _ => false,
            };

        // What one rack uses, with the top load levels when there is a catalog; null when it cannot be read.
        private static IReadOnlyList<TemplateRackUse> UsesOf(TemplateRackSource rack, string name, ProjectVariablesReadResult variables, RackCatalog catalog)
        {
            if (rack.RackKind == TemplateRackKind.Selective)
            {
                var open = Open(rack, variables, SelectiveLinkedContext.Of(catalog), out _, out _);
                return open == null ? null : UsesOf(rack.RackId, name, open.Design, catalog == null ? null : Resolve(open.Design, catalog)).ToList();
            }

            var project = ProjectOf(rack, out _);
            if (project == null) return null;
            if (rack.RackKind == TemplateRackKind.PickTower)
            {
                if (project.PickTower.CabeceraTemplate is not { } own) return Array.Empty<TemplateRackUse>();
                var tower = catalog == null ? project.PickTower : PickTowerEffectiveDesign.Resolve(project.PickTower, variables, catalog).Design;
                return tower == null ? null : new[]
                {
                    new TemplateRackUse(rack.RackId, name, 1, DrawingCabeceraTemplates.CopyOf(own),
                        new[] { new TemplatePostUse(0, 0, catalog == null ? 0.0 : PickTowerHeights.TopLoadLevel(tower)) }, TemplateRackKind.PickTower),
                };
            }

            var template = project.DynamicDesign?.CabeceraTemplate ?? project.PushBackDesign?.Structure?.CabeceraTemplate;
            if (template == null) return Array.Empty<TemplateRackUse>();
            if (catalog != null)
            {
                // I-74 Lotes 15 and 17: its levels are the ones its variables give; a link that gives none is a rack that cannot be read.
                project = project.DynamicDesign != null
                    ? DynamicEffectiveDesign.Resolve(project.DynamicDesign, variables, catalog) is { IsSuccess: true } dynamic ? RackProject.ForDynamic(dynamic.Design) : null
                    : PushBackEffectiveDesign.Resolve(project.PushBackDesign, variables, catalog) is { IsSuccess: true } pushBack ? RackProject.ForPushBack(pushBack.Design) : null;
                if (project == null) return null;
            }

            var top = catalog == null ? 0.0 : DynamicCabeceraTemplate.TopLoadLevel(StructureOf(project, catalog));
            return new[]
            {
                new TemplateRackUse(rack.RackId, name, 1, DrawingCabeceraTemplates.CopyOf(template), new[] { new TemplatePostUse(0, 0, top) }, rack.RackKind.Value),
            };
        }

        // The project of a Dinámico or a Push Back as the window opens it; null, with the reason, when it cannot be read.
        private static RackProject ProjectOf(TemplateRackSource rack, out string reason)
        {
            RackProject project;
            try
            {
                project = new RackProjectStore().Deserialize(rack.DesignJson);
            }
            catch (Exception ex) when (!(ex is OutOfMemoryException))
            {
                reason = "No se pudieron leer sus datos: " + ex.Message;
                return null;
            }

            var fits = rack.RackKind switch
            {
                TemplateRackKind.Dynamic => project?.DynamicDesign != null,
                TemplateRackKind.PickTower => project?.PickTower != null,
                _ => project?.PushBackDesign?.Structure != null,
            };
            reason = fits ? null : "No se pudieron leer sus datos.";
            return fits ? project : null;
        }

        // The resolved structure whose load levels the template must reach; null when it cannot be resolved (the rack is listed all the same).
        private static DynamicRackSystem StructureOf(RackProject project, RackCatalog catalog)
        {
            try
            {
                return project.DynamicDesign != null
                    ? new DynamicRackSystemResolver(catalog).Resolve(project.DynamicDesign).System
                    : new PushBackResolver(catalog).Resolve(project.PushBackDesign)?.Structure;
            }
            catch (Exception ex) when (ex is InvalidOperationException || ex is ArgumentException)
            {
                return null;
            }
        }

        // Copia combinada de validación: con I-74 L03, un Selectivo se abre con el contexto de sus vínculos y los productos del catálogo.
        private static SelectiveEditorOpenResult Open(TemplateRackSource rack, ProjectVariablesReadResult variables, SelectiveLinkedContext context,
            out SelectivePalletDesignDocument saved, out string reason)
        {
            saved = null;
            try
            {
                saved = new SelectivePalletDesignStore().Deserialize(rack.DesignJson);
            }
            catch (Exception ex) when (!(ex is OutOfMemoryException))
            {
                reason = "No se pudieron leer sus datos: " + ex.Message;
                return null;
            }

            if (saved == null)
            {
                reason = "No se pudieron leer sus datos.";
                return null;
            }

            var open = SelectiveEditorOpen.Resolve(saved, variables, context);
            reason = open.IsOpen ? null : open.Error;
            return open.IsOpen ? open : null;
        }

        private static SelectiveRackSystem Resolve(SelectivePalletDesign design, RackCatalog catalog)
        {
            try
            {
                return new SelectiveGeometryResolver().Resolve(design, catalog);
            }
            catch (Exception ex) when (ex is InvalidOperationException || ex is ArgumentException)
            {
                return null; // the rack is listed all the same; its write says why it cannot be drawn
            }
        }

        private static IEnumerable<TemplateRackUse> UsesOf(string rackId, string name, SelectivePalletDesign design, SelectiveRackSystem system)
        {
            var posts = new List<(DrawingCabeceraTemplate Template, TemplatePostUse Use)>();
            var rows = design.PostCabeceraTemplateIds;
            for (var k = 0; k < rows.Count; k++)
            {
                for (var p = 0; p < (rows[k]?.Count ?? 0); p++)
                {
                    var template = SelectiveCabeceraTemplates.At(design, k, p);
                    if (template == null) continue;
                    var bays = system == null ? null : SelectiveDepthLayout.BaysOfFondo(system, k);
                    posts.Add((template, new TemplatePostUse(k, p, bays == null || p > bays.Count ? 0.0 : SelectivePostGeometry.TopLevelYAtPost(bays, p))));
                }
            }

            return posts.GroupBy(p => p.Template).Select(g => new TemplateRackUse(rackId, name, Math.Max(1, design.DepthCount),
                DrawingCabeceraTemplates.CopyOf(g.Key), g.Select(p => p.Use).ToList()));
        }

        private static IReadOnlyList<DrawingCabeceraTemplate> Effective(DrawingTemplatesRegister register, IReadOnlyList<TemplateRackUse> uses)
        {
            var templates = register.Cabeceras.Select(DrawingCabeceraTemplates.CopyOf).ToList();
            foreach (var group in uses.GroupBy(u => u.Version.Id, StringComparer.OrdinalIgnoreCase))
            {
                if (DrawingCabeceraTemplates.Find(templates, group.Key) != null) continue;
                var versions = new List<(DrawingCabeceraTemplate Version, int Racks)>();
                foreach (var use in group)
                {
                    var at = versions.FindIndex(v => DrawingCabeceraTemplates.SameVersion(v.Version, use.Version));
                    if (at < 0) versions.Add((use.Version, 1));
                    else versions[at] = (versions[at].Version, versions[at].Racks + 1);
                }

                templates.Add(DrawingCabeceraTemplates.CopyOf(versions.OrderByDescending(v => v.Racks).First().Version)); // stable: the first rack on a tie
            }

            return templates.OrderBy(t => t.Name, StringComparer.CurrentCultureIgnoreCase).ThenBy(t => t.Id, StringComparer.OrdinalIgnoreCase).ToList();
        }

        private static string FingerprintOf(DrawingTemplatesRegister register, IEnumerable<DrawingTemplateEntry> templates, IEnumerable<DrawingSystemTemplateEntry> systems,
            IEnumerable<string> unread)
        {
            var text = new StringBuilder(register.Json);
            foreach (var entry in templates)
            {
                text.Append('\n').Append(register.With(new[] { entry.Template }));
                foreach (var use in entry.Uses)
                {
                    text.Append('\n').Append(use.RackId.ToUpperInvariant()).Append('|').Append(register.With(new[] { use.Version })).Append('|');
                    foreach (var post in use.Posts) text.Append(FormattableString.Invariant($"{post.Fondo}:{post.Post}:{post.TopLoadLevel:R};"));
                }
            }

            AppendSystems(text, register, systems);
            foreach (var name in unread) text.Append("\n!").Append(name);
            return Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(text.ToString())));
        }

        // ------------------------------------------------------------------ the write

        /// <summary>
        /// What a write of the page does on the drawing as it is NOW. Nothing is planned when the templates or where they are used are not what
        /// the page showed, or when one rack cannot take the change: all or none, and every rack that cannot says why.
        /// </summary>
        public static TemplatesWritePlan PlanWrite(DrawingTemplatesRegister register, IReadOnlyList<TemplateRackSource> racks, ProjectVariablesReadResult variables,
            RackCatalog catalog, TemplatesDoorWrite write)
        {
            if (write == null) return TemplatesWritePlan.Refused("No hay ningún cambio que escribir.");
            var now = Read(register, racks, variables, catalog);
            if (!now.IsReadable) return TemplatesWritePlan.Refused(now.Error + " No se escribió nada.");
            if (!string.Equals(now.Fingerprint, write.Fingerprint, StringComparison.Ordinal)) return TemplatesWritePlan.Refused(ChangedText);
            if (!write.IsWellFormed) return TemplatesWritePlan.Refused("No hay ningún cambio que escribir.");
            if (write.SystemTemplate != null) return PlanSaveSystem(register, racks, variables, catalog, write, now);
            if (write.DeleteId != null && now.FindSystem(write.DeleteId) != null) return PlanDeleteSystem(register, racks, variables, catalog, write, now);
            return write.DeleteId != null
                ? PlanDelete(register, racks, variables, catalog, write, now)
                : PlanSave(register, racks, variables, catalog, write, now);
        }

        /// <summary>Why a template with that name cannot be saved among the others of the drawing; null when it can.</summary>
        public static string NameProblem(string name, string id, IEnumerable<DrawingCabeceraTemplate> templates)
        {
            if (string.IsNullOrWhiteSpace(name)) return "Escribe un nombre para la plantilla.";
            return (templates ?? Enumerable.Empty<DrawingCabeceraTemplate>())
                .Any(t => !DrawingCabeceraTemplates.SameId(t.Id, id) && string.Equals(t.Name?.Trim(), name.Trim(), StringComparison.CurrentCultureIgnoreCase))
                ? "Ya hay una plantilla con ese nombre en el dibujo. Escribe otro."
                : null;
        }

        private static TemplatesWritePlan PlanSave(DrawingTemplatesRegister register, IReadOnlyList<TemplateRackSource> racks, ProjectVariablesReadResult variables,
            RackCatalog catalog, TemplatesDoorWrite write, DrawingTemplatesSnapshot now)
        {
            var template = DrawingCabeceraTemplates.CopyOf(write.Template);
            if (!DrawingCabeceraTemplates.IsUsable(template)) return TemplatesWritePlan.Refused("La plantilla no tiene una cabecera con altura: no se escribió nada.");
            var others = now.Templates.Select(t => t.Template).Where(t => !DrawingCabeceraTemplates.SameId(t.Id, template.Id)).ToList();
            var problem = NameProblem(template.Name, template.Id, others);
            if (problem != null) return TemplatesWritePlan.Refused(problem);
            var links = write.Links ?? register.LinksOf(template.Id); // I-74 Lote 21: its numbers are the ones its variables give now
            if (LinksRefusal(TemplateEffectiveDesign.Resolve(template, links, variables, catalog, out var given)) is { } stale) return TemplatesWritePlan.Refused(stale);

            template.Name = template.Name.Trim();
            var keep = new HashSet<string>(write.KeepOwnRackIds ?? Array.Empty<string>(), StringComparer.OrdinalIgnoreCase);
            // A rack that already carries the recipe is not redrawn: a change of name only writes the register, where the window reads the names.
            var uses = (now.Find(template.Id)?.Uses ?? Array.Empty<TemplateRackUse>())
                .Where(u => keep.Contains(u.RackId) || !DrawingCabeceraTemplates.SameVersion(u.Version, template)).ToList();
            var items = Edit(uses, racks, variables, catalog, write,
                use => keep.Contains(use.RackId) ? TemplateChange.Release(template.Id) : TemplateChange.Update(template), out var refusal);
            if (refusal != null) return TemplatesWritePlan.Refused(refusal);

            others.Add(template);
            var updated = uses.Count(u => !keep.Contains(u.RackId));
            var kept = uses.Count - updated;
            var done = "Plantilla «" + template.Name + "» guardada en el dibujo"
                       + (updated > 0 ? "; se actualiz" + (updated == 1 ? "ó " : "aron ") + DrawingTemplatesText.Racks(updated) : string.Empty)
                       + (kept > 0 ? "; " + DrawingTemplatesText.Racks(kept) + (kept == 1 ? " se quedó" : " se quedaron") + " con su cabecera como propia" : string.Empty) + ".";
            return new TemplatesWritePlan(null, register.With(others, register.Systems, LinksOfOne(template.Id, given)), items, done);
        }

        private static TemplatesWritePlan PlanDelete(DrawingTemplatesRegister register, IReadOnlyList<TemplateRackSource> racks, ProjectVariablesReadResult variables,
            RackCatalog catalog, TemplatesDoorWrite write, DrawingTemplatesSnapshot now)
        {
            var entry = now.Find(write.DeleteId);
            if (entry == null) return TemplatesWritePlan.Refused("Esa plantilla ya no está en el dibujo: no se escribió nada.");
            DrawingCabeceraTemplate other = null;
            if (write.ReplacementId != null)
            {
                other = DrawingCabeceraTemplates.SameId(write.ReplacementId, write.DeleteId) ? null : now.Find(write.ReplacementId)?.Template;
                if (other == null) return TemplatesWritePlan.Refused("La plantilla que la sustituiría ya no está en el dibujo: no se escribió nada.");
            }

            var items = Edit(entry.Uses, racks, variables, catalog, write,
                _ => other == null ? TemplateChange.Release(write.DeleteId) : TemplateChange.Replace(write.DeleteId, other), out var refusal);
            if (refusal != null) return TemplatesWritePlan.Refused(refusal);

            var count = entry.Uses.Count;
            var done = "Plantilla «" + entry.Template.Name + "» eliminada"
                       + (count == 0 ? "."
                           : other != null ? ": " + DrawingTemplatesText.Racks(count) + (count == 1 ? " usa ahora «" : " usan ahora «") + other.Name + "»."
                           : ": " + DrawingTemplatesText.Racks(count) + (count == 1 ? " se quedó" : " se quedaron") + " con su cabecera como propia.");
            return new TemplatesWritePlan(null, register.With(now.Templates.Select(t => t.Template).Where(t => !DrawingCabeceraTemplates.SameId(t.Id, write.DeleteId))), items, done);
        }

        // What the page does to one rack: its template takes a new version, or another template, or it is released and the rack keeps its
        // cabeceras as its own.
        private sealed record TemplateChange(string Id, DrawingCabeceraTemplate Template)
        {
            public static TemplateChange Update(DrawingCabeceraTemplate template) => new TemplateChange(template.Id, template);

            public static TemplateChange Replace(string id, DrawingCabeceraTemplate other) => new TemplateChange(id, other);

            public static TemplateChange Release(string id) => new TemplateChange(id, null);

            public bool Releases => Template == null;

            public bool Updates => Template != null && DrawingCabeceraTemplates.SameId(Id, Template.Id);
        }

        // Every rack through its own draft: opened as the window opens it, changed, recomposed and handed as its «Actualizar» hands it.
        private static IReadOnlyList<UpdateAllItem> Edit(IReadOnlyList<TemplateRackUse> uses, IReadOnlyList<TemplateRackSource> racks, ProjectVariablesReadResult variables,
            RackCatalog catalog, TemplatesDoorWrite write, Func<TemplateRackUse, TemplateChange> change, out string refusal)
        {
            var items = new List<UpdateAllItem>();
            var problems = new List<string>();
            foreach (var use in uses)
            {
                var source = racks.First(r => string.Equals(r.RackId, use.RackId, StringComparison.OrdinalIgnoreCase));
                UpdateAllItem item;
                var reason = use.Kind switch
                {
                    TemplateRackKind.Dynamic => EditDynamic(use, source, variables, catalog, write, change(use), out item),
                    TemplateRackKind.PushBack => EditPushBack(use, source, variables, catalog, write, change(use), out item),
                    TemplateRackKind.PickTower => EditPickTower(use, source, variables, catalog, write, change(use), out item),
                    _ => EditOne(use, source, variables, catalog, write, change(use), out item),
                };
                if (reason == null) items.Add(item);
                else problems.Add(UpdateAllText.Quoted(use.RackName) + ": " + reason.Trim());
            }

            refusal = problems.Count == 0 ? null : "No se escribió nada. " + string.Join(" ", problems);
            return items;
        }

        private static string EditOne(TemplateRackUse use, TemplateRackSource source, ProjectVariablesReadResult variables, RackCatalog catalog, TemplatesDoorWrite write,
            TemplateChange change, out UpdateAllItem item)
        {
            item = null;
            var context = SelectiveLinkedContext.Of(catalog);
            var open = Open(source, variables, context, out var saved, out var reason);
            if (open == null) return reason;
            var draft = new SelectiveDraftEditor(catalog);
            if (!draft.LoadFrom(open.Design, open.LinkedPropertyStates, saved.Name)) return draft.LastError ?? "No se pudo resolver el rack.";
            draft.SetOpening(SelectiveOpeningObservation.Observe(open, context));
            var edit = change.Releases ? draft.ReleaseTemplate(change.Id)
                : change.Updates ? draft.UpdateTemplate(change.Template)
                : draft.ReplaceTemplate(change.Id, change.Template);
            if (edit.Refused) return edit.Error;
            if (!draft.Recompose()) return draft.LastError;
            if (draft.OutputBlockReason != null) return draft.OutputBlockReason;
            var snapshot = draft.SnapshotForWrite();
            if (snapshot == null) return "No hay un diseño válido que escribir.";
            item = new UpdateAllItem(UpdateAllSystem.Selective, source.RackId, use.RackName, Selective: new SelectiveDoorWrite(write.RequestId, write.Session, source.RackId,
                snapshot.Name, snapshot.Design, snapshot.System, snapshot.LinkedPropertyFinalStates, Opening: snapshot.Opening));
            return null;
        }

        // A Dinámico, as the window opens it (DynamicDraftEditor.LoadFrom), takes the change and is handed as its «Actualizar» hands it.
        private static string EditDynamic(TemplateRackUse use, TemplateRackSource source, ProjectVariablesReadResult variables, RackCatalog catalog, TemplatesDoorWrite write,
            TemplateChange change, out UpdateAllItem item)
        {
            item = null;
            var project = ProjectOf(source, out var reason);
            if (project == null) return reason;
            var draft = new DynamicDraftEditor(catalog);
            var effective = DynamicEffectiveDesign.Resolve(project.DynamicDesign, variables, catalog);
            if (!effective.IsSuccess) return effective.Error;
            draft.LoadFrom(effective.Design, source.Name, effective.Variables);
            var refusal = change.Releases ? draft.ReleaseCabeceraTemplate(change.Id)
                : change.Updates ? draft.UpdateCabeceraTemplate(change.Template)
                : draft.ReplaceCabeceraTemplate(change.Id, change.Template);
            if (refusal != null) return refusal;
            if (!draft.Recompose()) return draft.LastError;
            if (draft.OutputBlockReason != null) return draft.OutputBlockReason;
            var snapshot = draft.SnapshotForWrite();
            if (snapshot == null) return "No hay un diseño válido que escribir.";
            item = new UpdateAllItem(UpdateAllSystem.Dynamic, source.RackId, use.RackName, Dynamic: new RackDoorWrite(write.RequestId, write.Session, source.RackId,
                snapshot.Name, snapshot.Design, snapshot.System));
            return null;
        }

        // A Push Back, as the window opens it (PushBackDraftEditor.LoadFrom), takes the change and is handed as its «Actualizar» hands it.
        private static string EditPushBack(TemplateRackUse use, TemplateRackSource source, ProjectVariablesReadResult variables, RackCatalog catalog, TemplatesDoorWrite write,
            TemplateChange change, out UpdateAllItem item)
        {
            item = null;
            var project = ProjectOf(source, out var reason);
            if (project == null) return reason;
            var draft = new PushBackDraftEditor(catalog);
            var effective = PushBackEffectiveDesign.Resolve(project.PushBackDesign, variables, catalog);
            if (!effective.IsSuccess) return effective.Error;
            if (!draft.LoadFrom(effective.Design, source.Name, effective.Variables)) return draft.LastError ?? "No se pudo resolver el rack.";
            var refusal = change.Releases ? draft.ReleaseCabeceraTemplate(change.Id)
                : change.Updates ? draft.UpdateCabeceraTemplate(change.Template)
                : draft.ReplaceCabeceraTemplate(change.Id, change.Template);
            if (refusal != null) return refusal;
            if (!draft.Recompose()) return draft.LastError;
            if (draft.IsOutputBlocked) return draft.OutputStatus ?? "El rack tiene un aviso que impide escribirlo.";
            var snapshot = draft.SnapshotForWrite();
            if (snapshot == null) return "No hay un diseño válido que escribir.";
            item = new UpdateAllItem(UpdateAllSystem.PushBack, source.RackId, use.RackName, PushBack: new PushBackDoorWrite(write.RequestId, write.Session, source.RackId,
                snapshot.Name, snapshot.Design, snapshot.System));
            return null;
        }

        // A picking tower, as the window opens it (PickTowerDraftEditor), takes the change and is handed as its «Actualizar» hands it.
        private static string EditPickTower(TemplateRackUse use, TemplateRackSource source, ProjectVariablesReadResult variables, RackCatalog catalog, TemplatesDoorWrite write,
            TemplateChange change, out UpdateAllItem item)
        {
            item = null;
            var project = ProjectOf(source, out var reason);
            if (project == null) return reason;
            if (change.Releases) return PickTowerDraftEditor.NoOwnHeadersText;
            var effective = PickTowerEffectiveDesign.Resolve(project.PickTower, variables, catalog);
            if (!effective.IsSuccess) return effective.Error;
            var draft = new PickTowerDraftEditor(effective.Design, effective.Variables, () => catalog);
            if (draft.ReplaceTemplate(change.Id, change.Template, catalog) is { } refusal) return refusal;
            if (draft.ComposedBlock is { } blocked) return blocked;
            draft.Rename(source.Name);
            item = new UpdateAllItem(UpdateAllSystem.PickTower, source.RackId, use.RackName,
                PickTower: new PickTowerUpdateRequest(write.RequestId, write.Session, source.RackId, draft.Rack));
            return null;
        }

        /// <summary>The answer of the page after the racks were written, or not, in their one operation.</summary>
        public static TemplatesDoorWritten AnswerForWrite(long requestId, TemplatesWritePlan plan, UpdateAllWritten run)
        {
            if (run == null || !run.Committed)
            {
                var failed = (run?.Items ?? Array.Empty<UpdateAllItemResult>()).Where(i => i.Outcome == UpdateAllOutcome.Failed)
                    .Select(i => UpdateAllText.Quoted(i.Name) + ": " + UpdateAllText.Sentence(i.Cause)).ToList();
                return new TemplatesDoorWritten(requestId, false, failed.Count > 0 ? "No se escribió nada. " + string.Join(" ", failed)
                    : run?.Message ?? "No se escribió nada.");
            }

            var warned = run.Items.Where(i => i.Outcome == UpdateAllOutcome.AppliedWithWarnings)
                .Select(i => " " + UpdateAllText.Quoted(i.Name) + ": " + UpdateAllText.Sentence(i.Cause));
            return new TemplatesDoorWritten(requestId, true, plan.DoneText + " Un «U» en AutoCAD lo deshace todo." + string.Concat(warned),
                run.Items.Select(i => i.RackId).ToList());
        }

        // ------------------------------------------------------------------ the words

        /// <summary>«P1, P3 a P6» with one fondo; «Fondo 1: P1 · Fondo 2: P1 a P4» with several.</summary>
        public static string Places(IEnumerable<TemplatePostUse> posts, int fondoCount)
            => string.Join(" · ", (posts ?? Enumerable.Empty<TemplatePostUse>()).GroupBy(p => p.Fondo).OrderBy(g => g.Key)
                .Select(g => (fondoCount > 1 ? "Fondo " + Number(g.Key) + ": " : string.Empty) + Runs(g.Select(p => p.Post).Distinct().OrderBy(p => p).ToList())));

        private static string Runs(IReadOnlyList<int> posts)
        {
            var parts = new List<string>();
            for (var i = 0; i < posts.Count;)
            {
                var last = i;
                while (last + 1 < posts.Count && posts[last + 1] == posts[last] + 1) last++;
                if (last - i >= 2)
                {
                    parts.Add("P" + Number(posts[i]) + " a P" + Number(posts[last]));
                    i = last + 1;
                }
                else
                {
                    parts.Add("P" + Number(posts[i]));
                    i++;
                }
            }

            return string.Join(", ", parts);
        }

        private static string Number(int index) => (index + 1).ToString(CultureInfo.InvariantCulture);
    }
}
