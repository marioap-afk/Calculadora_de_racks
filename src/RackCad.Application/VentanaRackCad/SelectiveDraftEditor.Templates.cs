using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using RackCad.Application.Persistence;
using RackCad.Application.ProjectVariables;
using RackCad.Application.RackFrames;
using RackCad.Application.Systems.Selective;
using RackCad.Domain.RackFrames;
using RackCad.Domain.Systems.Selective;

namespace RackCad.Application.VentanaRackCad
{
    /// <summary>
    /// I-76: the cabecera templates of the drawing («Plantillas») in the draft of a Selectivo. Every post of every fondo uses the calculated
    /// cabecera, a template, or one of its own; writing one of the three leaves the other two. The page «Plantillas» and the editor of the
    /// rack write through here, so a template reaches a rack by one rule wherever the change comes from. Every method leaves the
    /// recomposition to the caller, like the other edits of the draft, and refuses without writing anything.
    /// </summary>
    public sealed partial class SelectiveDraftEditor
    {
        private const string NoSystemText = "No se cambió nada: el rack todavía no tiene geometría resuelta. Corrige primero los datos del rack.";

        // The own cabeceras that a template or the calculated one replaced while this rack is open: «Propia, solo aquí» gives them back.
        private readonly Dictionary<SelectiveHeaderAddress, RackFrameConfiguration> _ownSetAside = new Dictionary<SelectiveHeaderAddress, RackFrameConfiguration>();

        /// <summary>The templates some post of the rack uses, as the rack has them.</summary>
        public IReadOnlyList<DrawingCabeceraTemplate> CabeceraTemplates => _state.CabeceraTemplates.Where(t => PostsOfTemplate(t.Id).Count > 0).ToList();

        /// <summary>The template the post of that fondo uses; null when it has a cabecera of its own or the calculated one.</summary>
        public DrawingCabeceraTemplate CabeceraTemplateAt(int fondo, int post)
            => HasCustomCabecera(fondo, post) ? null : DrawingCabeceraTemplates.Find(_state.CabeceraTemplates, _state.TemplateIdAt(fondo, post));

        /// <summary>The posts that use the template, by fondo and post.</summary>
        public IReadOnlyList<SelectiveHeaderAddress> PostsOfTemplate(string id)
            => AllPosts().Where(a => DrawingCabeceraTemplates.SameId(CabeceraTemplateAt(a.FondoIndex, a.PostIndex)?.Id, id)).ToList();

        /// <summary>
        /// The posts <paramref name="posts"/> use <paramref name="template"/> (null = the calculated cabecera), and stop having one of their
        /// own; the one they had is set aside (<see cref="TakesBackOwnCabecera"/>). A rack has ONE version of a template: if it already used it with another recipe, the one given here takes its place in every
        /// post that uses it.
        /// </summary>
        public SelectiveDraftEdit UseTemplate(IReadOnlyList<SelectiveHeaderAddress> posts, DrawingCabeceraTemplate template)
            => UseTemplate(posts, template, linesAtRecompose: false);

        // I-74 Lote 25: a template of the drawing that changed may change together with another one of the same post line (both follow one
        // variable), so its peralte is checked against the others when the rack recomposes, with all of them in (PeralteLineConflict).
        private SelectiveDraftEdit UseTemplate(IReadOnlyList<SelectiveHeaderAddress> posts, DrawingCabeceraTemplate template, bool linesAtRecompose)
        {
            var chosen = (posts ?? Array.Empty<SelectiveHeaderAddress>()).Distinct().ToList();
            if (chosen.Count == 0) return SelectiveDraftEdit.Refuse("Elige al menos un poste.");
            if (chosen.Any(a => a.FondoIndex < 0 || a.FondoIndex >= FondoCount || a.PostIndex < 0 || a.PostIndex > FrontCount(a.FondoIndex)))
                return SelectiveDraftEdit.Refuse("Ese poste no existe en ese fondo.");
            Commit();
            if (template != null)
            {
                var refusal = TakeTemplate(template, chosen.Concat(PostsOfTemplate(template.Id)).Distinct().ToList(), linesAtRecompose);
                if (refusal != null) return SelectiveDraftEdit.Refuse(refusal);
            }

            foreach (var address in chosen)
            {
                SetAside(address);
                Point(address, template?.Id, custom: null);
            }

            return new SelectiveDraftEdit(chosen.Count, 0, null);
        }

        /// <summary>The template changed in the drawing: every post of the rack that uses it takes it as it is now.</summary>
        public SelectiveDraftEdit UpdateTemplate(DrawingCabeceraTemplate template)
        {
            var posts = PostsOfTemplate(template?.Id);
            if (posts.Count == 0) return SelectiveDraftEdit.Refuse("Ningún poste del rack usa esa plantilla.");
            return UseTemplate(posts, template, linesAtRecompose: true);
        }

        /// <summary>The template goes from the rack and its posts use <paramref name="other"/> (null = the calculated cabecera).</summary>
        public SelectiveDraftEdit ReplaceTemplate(string id, DrawingCabeceraTemplate other)
        {
            var posts = PostsOfTemplate(id);
            return posts.Count == 0 ? SelectiveDraftEdit.Refuse("Ningún poste del rack usa esa plantilla.") : UseTemplate(posts, other);
        }

        /// <summary>
        /// The posts have a cabecera of their own: the one that was set aside when a template or the calculated one took its place
        /// (<see cref="TakesBackOwnCabecera"/>); else what each one uses now, just as it is (its height, the depth of its fondo, its peralte),
        /// and then the drawing does not change. A post that already has its own keeps it.
        /// </summary>
        public SelectiveDraftEdit MakeOwnCabecera(IReadOnlyList<SelectiveHeaderAddress> posts) => MakeOwn(posts, takeBack: true);

        /// <summary>«Propia, solo aquí» would give that post back the cabecera of its own it had before, in this opening of the rack.</summary>
        public bool TakesBackOwnCabecera(int fondo, int post) => SetAsideAt(new SelectiveHeaderAddress(fondo, post)) != null;

        private RackFrameConfiguration SetAsideAt(SelectiveHeaderAddress address)
            => !HasCustomCabecera(address.FondoIndex, address.PostIndex) && _ownSetAside.TryGetValue(address, out var own) && own.Construction == HeaderConstruction
                ? own : null;

        // The cabecera of its own a post is about to lose; what it uses next is not its own.
        private void SetAside(SelectiveHeaderAddress address)
        {
            var own = _state.CabeceraAt(address.FondoIndex, address.PostIndex);
            if (own != null) _ownSetAside[address] = new RackFrameProjectStore().DeepCopy(own);
        }

        // The one that was set aside, with the depth its fondo and the peralte its post have now.
        private RackFrameConfiguration TakeBack(SelectiveHeaderAddress address)
        {
            var own = SetAsideAt(address);
            if (own == null) return null;
            own = new RackFrameProjectStore().DeepCopy(own);
            own.PostPeralte = EffectivePostPeralte(address.PostIndex);
            SelectiveCabeceraAuthority.ImposeFondoDepth(own, CabeceraDepthAt(address.FondoIndex));
            return own;
        }

        private SelectiveDraftEdit MakeOwn(IReadOnlyList<SelectiveHeaderAddress> posts, bool takeBack)
        {
            if (System == null) return SelectiveDraftEdit.Refuse(NoSystemText);
            var chosen = (posts ?? Array.Empty<SelectiveHeaderAddress>()).Distinct().ToList();
            var copies = chosen.Select(a => (Address: a, Own: (takeBack ? TakeBack(a) : null) ?? CabeceraSeed(a.FondoIndex, a.PostIndex))).ToList();
            if (copies.Count == 0 || copies.Any(c => c.Own == null)) return SelectiveDraftEdit.Refuse("Ese poste no existe en ese fondo.");
            var given = chosen.Select(a => a.PostIndex).Distinct()
                .Select(post => (Post: post, Peralte: DrawingCabeceraTemplates.GivenPostPeralte(PeralteTemplateAt(post)))).Where(g => g.Peralte.HasValue).ToList();
            foreach (var (address, own) in copies) Point(address, null, own);

            // I-74 Lote 25 (ADR-0078): a post line that had the peralte of its template keeps it, as its own, with the cabecera it keeps: the
            // drawing does not change. One whose own peralte a variable governs keeps the variable.
            foreach (var (post, peralte) in given)
            {
                if (PeralteTemplateAt(post) == null && !IsLinked(SelectivePlace.Post(post).Of(SelectiveElementMeasures.OwnPostPeralte))) SetPostPeralte(post, peralte);
            }

            return new SelectiveDraftEdit(copies.Count, 0, null);
        }

        /// <summary>The rack leaves the template and every post that used it keeps, as its own, the cabecera it has now: the drawing does not change.</summary>
        public SelectiveDraftEdit ReleaseTemplate(string id)
        {
            var posts = PostsOfTemplate(id);
            return posts.Count == 0 ? SelectiveDraftEdit.Refuse("Ningún poste del rack usa esa plantilla.") : MakeOwn(posts, takeBack: false);
        }

        /// <summary>
        /// «Hacer plantilla…» from the cabecera of a post: a new template with that recipe, its height fixed, and the post uses it. The other
        /// posts of the rack whose own cabecera is the same recipe (the copies of «Copiar a otros postes…») use it too, so the next change
        /// of the template reaches them.
        /// </summary>
        public SelectiveDraftEdit MakeTemplate(int fondo, int post, string id, string name, out DrawingCabeceraTemplate template)
        {
            template = null;
            if (string.IsNullOrWhiteSpace(name)) return SelectiveDraftEdit.Refuse("Escribe un nombre para la plantilla.");
            if (string.IsNullOrWhiteSpace(id)) return SelectiveDraftEdit.Refuse("La plantilla necesita un identificador.");
            var seed = CabeceraSeed(fondo, post);
            if (seed == null) return SelectiveDraftEdit.Refuse("Ese poste no existe en ese fondo.");
            var rackPost = RackStructuralPost(post);
            if (rackPost != null && !StructuralPostRule.IsPost(seed, rackPost))
                return SelectiveDraftEdit.Refuse("La cabecera de " + CabeceraWhere(fondo, post) + " lleva un poste distinto del que el rack tiene ahí, y en una plantilla "
                    + "estructural el poste lo pone cada rack. Ponle antes el poste del rack.");
            var made = new DrawingCabeceraTemplate { Id = id.Trim(), Name = name.Trim(), Cabecera = seed };
            var posts = AllPosts()
                .Where(a => (a.FondoIndex == fondo && a.PostIndex == post) || (RackStructuralPost(a.PostIndex) == rackPost
                    && DrawingCabeceraTemplates.SameRecipe(_state.CabeceraAt(a.FondoIndex, a.PostIndex), seed)))
                .ToList();
            var edit = UseTemplate(posts, made);
            if (!edit.Refused) template = DrawingCabeceraTemplates.CopyOf(made);
            return edit;
        }

        /// <summary>
        /// The posts of <paramref name="posts"/> where a template of fixed height would end below the top load level (the severe finding of
        /// <see cref="SelectiveCabeceraHeightReview"/>); none with the height of each post, which always reaches.
        /// </summary>
        public IReadOnlyList<SelectiveCabeceraHeightDestinationFinding> TemplateTooLowAt(DrawingCabeceraTemplate template, IReadOnlyList<SelectiveHeaderAddress> posts)
            => System == null || !DrawingCabeceraTemplates.IsUsable(template) || template.EachPostHeight
                ? Array.Empty<SelectiveCabeceraHeightDestinationFinding>()
                : SelectiveCabeceraHeightReview.OfDestinations(System, posts, template.Cabecera.Height).Where(f => f.Issue == SelectiveCabeceraHeightIssue.Severe).ToList();

        /// <summary>
        /// I-74 Lote 25 (ADR-0078): the template that gives its peralte to the post line <paramref name="post"/> (the rule of
        /// <see cref="SelectiveCabeceraTemplates.PeralteOf"/>: the first fondo whose post there uses a template with a peralte of its own);
        /// null when the line has the own peralte of the post or the one of the rack.
        /// </summary>
        public DrawingCabeceraTemplate PeralteTemplateAt(int post)
        {
            if (HeaderConstruction == FrameConstruction.StructuralBolted) return null;
            for (var k = 0; k < FondoCount; k++)
            {
                if (post < 0 || post > FrontCount(k)) continue;
                var template = CabeceraTemplateAt(k, post);
                if (DrawingCabeceraTemplates.GivenPostPeralte(template).HasValue) return template;
            }

            return null;
        }

        /// <summary>The peralte the posts of that line have: the one their template gives, their own, or the one of the rack.</summary>
        public double EffectivePostPeralte(int post) => DrawingCabeceraTemplates.GivenPostPeralte(PeralteTemplateAt(post)) ?? PostPeralteOverride(post) ?? PostPeralte;

        /// <summary>The post lines whose peralte a template gives.</summary>
        public IReadOnlyList<int> PostsWithTemplatePeralte => Enumerable.Range(0, PostCount).Where(post => PeralteTemplateAt(post) != null).ToList();

        // A post line has one peralte in every fondo: two templates that give it different ones cannot meet there. Why not, or null.
        private string PeralteConflict(DrawingCabeceraTemplate template, IReadOnlyList<SelectiveHeaderAddress> posts)
        {
            var given = DrawingCabeceraTemplates.GivenPostPeralte(template);
            if (!given.HasValue || HeaderConstruction == FrameConstruction.StructuralBolted) return null;
            foreach (var post in posts.Select(a => a.PostIndex).Distinct().OrderBy(p => p))
            {
                for (var k = 0; k < FondoCount; k++)
                {
                    if (post > FrontCount(k) || posts.Contains(new SelectiveHeaderAddress(k, post))) continue;
                    var other = CabeceraTemplateAt(k, post);
                    if (other == null || DrawingCabeceraTemplates.SameId(other.Id, template.Id)) continue;
                    if (DrawingCabeceraTemplates.GivenPostPeralte(other) is double theirs && Math.Abs(theirs - given.Value) > 1e-6)
                        return "La plantilla «" + template.Name + "» pone a sus postes un peralte de " + Num(given.Value) + " in, y en " + CabeceraWhere(k, post)
                               + " la plantilla «" + other.Name + "» pone " + Num(theirs) + " in: una línea de postes tiene un solo peralte en todos los fondos.";
                }
            }

            return null;
        }

        /// <summary>
        /// I-74 Lote 25 (ADR-0078): two templates that give different peraltes to one post line, in two fondos, said as it is; null when every
        /// line has one peralte. <see cref="Recompose"/> refuses it: some changes reach a line without a template being chosen there (more fronts
        /// in a fondo, two templates of the drawing that change together), and a line has one peralte in every fondo.
        /// </summary>
        public string PeralteLineConflict()
        {
            if (!HeaderConstructionRules.For(HeaderConstruction).TemplateGivesPostPeralte) return null;
            var lines = Enumerable.Range(0, FondoCount).Select(FrontCount).DefaultIfEmpty(0).Max();
            for (var post = 0; post <= lines; post++)
            {
                DrawingCabeceraTemplate first = null;
                var firstFondo = 0;
                var firstPeralte = 0.0;
                for (var k = 0; k < FondoCount; k++)
                {
                    if (post > FrontCount(k)) continue;
                    var template = CabeceraTemplateAt(k, post);
                    if (!(DrawingCabeceraTemplates.GivenPostPeralte(template) is double peralte)) continue;
                    if (first == null)
                    {
                        (first, firstFondo, firstPeralte) = (template, k, peralte);
                        continue;
                    }

                    if (Math.Abs(peralte - firstPeralte) > 1e-6)
                        return "En " + CabeceraWhere(firstFondo, post) + " la plantilla «" + first.Name + "» pone a los postes un peralte de " + Num(firstPeralte)
                               + " in, y en " + CabeceraWhere(k, post) + " la plantilla «" + template.Name + "» pone " + Num(peralte)
                               + " in: una línea de postes tiene un solo peralte en todos los fondos.";
                }
            }

            return null;
        }

        private IEnumerable<SelectiveHeaderAddress> AllPosts()
        {
            for (var k = 0; k < FondoCount; k++)
            {
                for (var p = 0; p <= FrontCount(k); p++) yield return new SelectiveHeaderAddress(k, p);
            }
        }

        // The version of the rack of a template becomes the one given, checked at every post that will use it. Why not, or null.
        private string TakeTemplate(DrawingCabeceraTemplate template, IReadOnlyList<SelectiveHeaderAddress> posts, bool linesAtRecompose)
        {
            if (!DrawingCabeceraTemplates.IsUsable(template)) return DrawingTemplatesText.NotUsable;
            if (template.Cabecera.Construction != HeaderConstruction) return DrawingTemplatesText.WrongType(template, HeaderConstruction);
            if (System == null) return NoSystemText;
            var low = TemplateTooLowAt(template, posts);
            if (low.Count > 0)
            {
                var places = low.Take(6).Select(f => CabeceraWhere(f.Address.FondoIndex, f.Address.PostIndex) + " (" + Num(f.Reference) + " in)").ToList();
                var more = low.Count > places.Count ? " y " + (low.Count - places.Count).ToString(CultureInfo.InvariantCulture) + " más" : string.Empty;
                return "La plantilla «" + template.Name + "» mide " + Num(template.Cabecera.Height) + " in y queda por debajo del nivel de carga superior en "
                       + string.Join(", ", places) + more + ".";
            }

            if (!linesAtRecompose && PeralteConflict(template, posts) is string conflict) return conflict; // I-74 Lote 25

            _state.CabeceraTemplates.RemoveAll(t => DrawingCabeceraTemplates.SameId(t.Id, template.Id));
            _state.CabeceraTemplates.Add(DrawingCabeceraTemplates.CopyOf(template));
            return null;
        }

        // What ONE post uses: a custom of its own, a template, or neither (calculated).
        private void Point(SelectiveHeaderAddress address, string templateId, RackFrameConfiguration custom)
        {
            var row = address.FondoIndex == 0 ? _state.PostCabeceras : _state.ExtraFondoPostCabeceras[address.FondoIndex - 1];
            while (row.Count <= address.PostIndex) row.Add(null);
            row[address.PostIndex] = custom;
            _state.PostCabeceraTemplateIds[address.FondoIndex][address.PostIndex] = custom == null ? templateId : null;
        }
    }
}
