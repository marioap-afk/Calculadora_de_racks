using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using RackCad.Application.Persistence;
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
            => HasCustomCabecera(fondo, post) ? null : SelectiveCabeceraTemplates.Find(_state.CabeceraTemplates, _state.TemplateIdAt(fondo, post));

        /// <summary>The posts that use the template, by fondo and post.</summary>
        public IReadOnlyList<SelectiveHeaderAddress> PostsOfTemplate(string id)
            => AllPosts().Where(a => SelectiveCabeceraTemplates.SameId(CabeceraTemplateAt(a.FondoIndex, a.PostIndex)?.Id, id)).ToList();

        /// <summary>
        /// The posts <paramref name="posts"/> use <paramref name="template"/> (null = the calculated cabecera), and stop having one of their
        /// own; the one they had is set aside (<see cref="TakesBackOwnCabecera"/>). A rack has ONE version of a template: if it already used it with another recipe, the one given here takes its place in every
        /// post that uses it.
        /// </summary>
        public SelectiveDraftEdit UseTemplate(IReadOnlyList<SelectiveHeaderAddress> posts, DrawingCabeceraTemplate template)
        {
            var chosen = (posts ?? Array.Empty<SelectiveHeaderAddress>()).Distinct().ToList();
            if (chosen.Count == 0) return SelectiveDraftEdit.Refuse("Elige al menos un poste.");
            if (chosen.Any(a => a.FondoIndex < 0 || a.FondoIndex >= FondoCount || a.PostIndex < 0 || a.PostIndex > FrontCount(a.FondoIndex)))
                return SelectiveDraftEdit.Refuse("Ese poste no existe en ese fondo.");
            Commit();
            if (template != null)
            {
                var refusal = TakeTemplate(template, chosen.Concat(PostsOfTemplate(template.Id)).Distinct().ToList());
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
            return UseTemplate(posts, template);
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
            own.PostPeralte = PostPeralteOverride(address.PostIndex) ?? PostPeralte;
            SelectiveCabeceraAuthority.ImposeFondoDepth(own, CabeceraDepthAt(address.FondoIndex));
            return own;
        }

        private SelectiveDraftEdit MakeOwn(IReadOnlyList<SelectiveHeaderAddress> posts, bool takeBack)
        {
            if (System == null) return SelectiveDraftEdit.Refuse(NoSystemText);
            var chosen = (posts ?? Array.Empty<SelectiveHeaderAddress>()).Distinct().ToList();
            var copies = chosen.Select(a => (Address: a, Own: (takeBack ? TakeBack(a) : null) ?? CabeceraSeed(a.FondoIndex, a.PostIndex))).ToList();
            if (copies.Count == 0 || copies.Any(c => c.Own == null)) return SelectiveDraftEdit.Refuse("Ese poste no existe en ese fondo.");
            foreach (var (address, own) in copies) Point(address, null, own);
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
                    && SelectiveCabeceraTemplates.SameRecipe(_state.CabeceraAt(a.FondoIndex, a.PostIndex), seed)))
                .ToList();
            var edit = UseTemplate(posts, made);
            if (!edit.Refused) template = SelectiveCabeceraTemplates.CopyOf(made);
            return edit;
        }

        /// <summary>
        /// The posts of <paramref name="posts"/> where a template of fixed height would end below the top load level (the severe finding of
        /// <see cref="SelectiveCabeceraHeightReview"/>); none with the height of each post, which always reaches.
        /// </summary>
        public IReadOnlyList<SelectiveCabeceraHeightDestinationFinding> TemplateTooLowAt(DrawingCabeceraTemplate template, IReadOnlyList<SelectiveHeaderAddress> posts)
            => System == null || !SelectiveCabeceraTemplates.IsUsable(template) || template.EachPostHeight
                ? Array.Empty<SelectiveCabeceraHeightDestinationFinding>()
                : SelectiveCabeceraHeightReview.OfDestinations(System, posts, template.Cabecera.Height).Where(f => f.Issue == SelectiveCabeceraHeightIssue.Severe).ToList();

        private IEnumerable<SelectiveHeaderAddress> AllPosts()
        {
            for (var k = 0; k < FondoCount; k++)
            {
                for (var p = 0; p <= FrontCount(k); p++) yield return new SelectiveHeaderAddress(k, p);
            }
        }

        // The version of the rack of a template becomes the one given, checked at every post that will use it. Why not, or null.
        private string TakeTemplate(DrawingCabeceraTemplate template, IReadOnlyList<SelectiveHeaderAddress> posts)
        {
            if (!SelectiveCabeceraTemplates.IsUsable(template)) return "Esa plantilla no se puede usar: le falta la cabecera o su altura.";
            if (template.Cabecera.Construction != HeaderConstruction)
                return "La plantilla «" + template.Name + "» es «" + CabeceraDraftEditor.ConstructionLabel(template.Cabecera.Construction) + "» y el rack usa «"
                       + CabeceraDraftEditor.ConstructionLabel(HeaderConstruction) + "». Un rack usa un solo tipo de cabecera.";
            if (System == null) return NoSystemText;
            var low = TemplateTooLowAt(template, posts);
            if (low.Count > 0)
            {
                var places = low.Take(6).Select(f => CabeceraWhere(f.Address.FondoIndex, f.Address.PostIndex) + " (" + Num(f.Reference) + " in)").ToList();
                var more = low.Count > places.Count ? " y " + (low.Count - places.Count).ToString(CultureInfo.InvariantCulture) + " más" : string.Empty;
                return "La plantilla «" + template.Name + "» mide " + Num(template.Cabecera.Height) + " in y queda por debajo del nivel de carga superior en "
                       + string.Join(", ", places) + more + ".";
            }

            _state.CabeceraTemplates.RemoveAll(t => SelectiveCabeceraTemplates.SameId(t.Id, template.Id));
            _state.CabeceraTemplates.Add(SelectiveCabeceraTemplates.CopyOf(template));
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
