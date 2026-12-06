using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using RackCad.Application.Catalogs;
using RackCad.Domain.RackFrames;

namespace RackCad.Application.VentanaRackCad
{
    /// <summary>
    /// What a rack takes when its type of cabecera or its post is chosen in the window: the post, the peralte, and what the editor
    /// says about it (null when only the post of the same type changed).
    /// </summary>
    public sealed record RackHeaderTypeChange(string PostId, double Peralte, string Notice);

    /// <summary>
    /// The post and the peralte each type of cabecera had while a rack is open in the RackCad window (I-72, R-8 of the independent
    /// review; decisions §35).
    /// <para>
    /// A rack keeps ONE «Poste» and one peralte for its two types (I-72 A-7), so changing the type writes over them: a formed rack of a
    /// post of 5 in that went to structural and came back was left with the peralte of the channel, with no notice. The type that is
    /// LEFT now keeps what it had, and the rack takes it again when it goes back to that type — if the catalog still has that post.
    /// With nothing kept the change is the one of always: the post the rack derives for the type and, in a structural rack, the peralte
    /// of its channel.
    /// </para>
    /// <para>
    /// It is of the editor, not of the design: nothing is stored in the drawing, and «Descartar» forgets it (<see cref="Clear"/>). The
    /// largueros follow their own rule when the type changes (A7-INV-06), which this does not touch.
    /// </para>
    /// <para>
    /// What a type had is given back AS IT WAS, a peralte of 0 included: a formed Push Back holds 0 for «the one of the cabecera», and
    /// leaving the peralte of the channel there would draw the rack with another post.
    /// </para>
    /// Pure — no AutoCAD, no window.
    /// </summary>
    public sealed class RackHeaderTypeMemory
    {
        private readonly Dictionary<FrameConstruction, (string PostId, double Peralte)> _left
            = new Dictionary<FrameConstruction, (string PostId, double Peralte)>();

        private readonly string _noPeralte;

        /// <param name="noPeralte">What the editor calls a peralte of 0, where 0 is a value of its own: «el de la cabecera» in a Push
        /// Back. Null where a rack always has a peralte; the notice then says the number.</param>
        public RackHeaderTypeMemory(string noPeralte = null) => _noPeralte = noPeralte;

        /// <summary>The name the window gives to a type of cabecera.</summary>
        public static string TypeName(FrameConstruction construction)
            => construction == FrameConstruction.StructuralBolted ? "Estructural atornillada" : "Formada";

        /// <summary>
        /// The choice of <paramref name="profile"/> for the type <paramref name="to"/>, in a rack that has the type
        /// <paramref name="from"/> with the post <paramref name="postId"/> and the peralte <paramref name="peralte"/>.
        /// <list type="bullet">
        /// <item>The same type: the post chosen, with the peralte of its channel in a structural rack and the one the rack has in a
        /// formed one. Nothing is kept and nothing is said.</item>
        /// <item>Another type: what the rack has is kept for the type it leaves. It takes what was kept for the new type when the
        /// catalog has that post among those of the type; otherwise <paramref name="profile"/>, the post the rack derives.</item>
        /// </list>
        /// </summary>
        public RackHeaderTypeChange Choose(
            RackCatalog catalog, FrameConstruction from, string postId, double peralte, FrameConstruction to, ProfileCatalogEntry profile)
        {
            if (profile == null) throw new ArgumentNullException(nameof(profile));
            var structural = to == FrameConstruction.StructuralBolted;
            if (to == from)
            {
                return new RackHeaderTypeChange(profile.Id, structural ? profile.Width : peralte, null);
            }

            _left[from] = (postId, peralte);

            var post = profile;
            var taken = structural ? profile.Width : peralte;
            var back = false;
            if (_left.TryGetValue(to, out var kept) && !string.IsNullOrWhiteSpace(kept.PostId))
            {
                var remembered = RackHeaderPosts.For(catalog, to)
                    .FirstOrDefault(entry => entry != null && string.Equals(entry.Id?.Trim(), kept.PostId.Trim(), StringComparison.OrdinalIgnoreCase));
                if (remembered != null)
                {
                    post = remembered;
                    taken = structural ? remembered.Width : kept.Peralte;
                    back = true;
                }
            }

            var says = taken > 0.0 || string.IsNullOrWhiteSpace(_noPeralte)
                ? taken.ToString("0.###", CultureInfo.InvariantCulture) + " in"
                : _noPeralte;
            var notice = "Tipo de cabecera: " + TypeName(to) + ". Poste: " + (string.IsNullOrWhiteSpace(post.Label) ? post.Id : post.Label)
                         + "; peralte: " + says + "."
                         + (back ? " Son los que el rack tenía con este tipo." : string.Empty);
            return new RackHeaderTypeChange(post.Id, taken, notice);
        }

        /// <summary>Forgets what each type had: the draft went back to what was read from the drawing.</summary>
        public void Clear() => _left.Clear();
    }
}
