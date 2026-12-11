using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text.Json;
using RackCad.Application.Persistence;
using RackCad.Application.Systems.Selective;
using RackCad.Domain.RackFrames;
using RackCad.Domain.Systems.Selective;

namespace RackCad.Application.VentanaRackCad
{
    /// <summary>
    /// I-75: the «cabecera tipo» of a Selectivo in the draft of the RackCad window. One named cabecera that every post without its own custom
    /// cabecera uses, in every fondo; changing it changes all of them. The name is what links the racks of a drawing that share it:
    /// RACKCABECERATIPO takes the type of one rack to every other rack whose type has the same name. Every method leaves the recomposition to
    /// the caller, like the other edits of the draft.
    /// </summary>
    public sealed partial class SelectiveDraftEditor
    {
        /// <summary>The text of a type without a name.</summary>
        public const string CabeceraTypeNameMissingText = "Escribe un nombre para la cabecera tipo: con él la reconocen los demás racks del dibujo.";

        /// <summary>The name of the cabecera tipo of the rack; null when it has none.</summary>
        public string CabeceraTypeName => _state.CabeceraType?.Cabecera != null ? _state.CabeceraType.Name : null;

        /// <summary>Whether the rack has a cabecera tipo.</summary>
        public bool HasCabeceraType => CabeceraTypeName != null;

        /// <summary>The height of the cabecera tipo (0 without one).</summary>
        public double CabeceraTypeHeight => _state.CabeceraType?.Cabecera?.Height ?? 0.0;

        /// <summary>Whether the post of that fondo draws the cabecera tipo: the rack has one and the post has no custom of its own.</summary>
        public bool FollowsCabeceraType(int fondo, int post) => HasCabeceraType && !HasCustomCabecera(fondo, post);

        /// <summary>
        /// A copy of the recipe of the cabecera tipo, to edit it (with the depth of fondo 1 and the peralte of the rack, as the editor of
        /// cabeceras works inside a Selectivo); null when the rack has none.
        /// </summary>
        public RackFrameConfiguration CabeceraTypeSeed()
        {
            if (!HasCabeceraType) return null;
            var seed = new RackFrameProjectStore().DeepCopy(_state.CabeceraType.Cabecera);
            var depth = CabeceraDepthAt(0);
            if (depth > 0.0) seed.Depth = depth;
            seed.PostPeralte = PostPeralte;
            return seed;
        }

        /// <summary>
        /// «Hacer cabecera tipo» from the cabecera of a post in a fondo — its custom, the type it follows, or the calculated one of that post —, with the name
        /// <paramref name="name"/>. The posts whose custom cabecera is that same recipe (the copies «Copiar a otros postes…» made) stop
        /// carrying their own and follow the type, so the next change of the type reaches them; any other custom stays. The caller recomposes.
        /// </summary>
        public SelectiveDraftEdit MakeCabeceraType(int fondo, int post, string name)
        {
            if (string.IsNullOrWhiteSpace(name)) return SelectiveDraftEdit.Refuse(CabeceraTypeNameMissingText);
            var seed = CabeceraSeed(fondo, post);
            if (seed == null) return SelectiveDraftEdit.Refuse("Ese poste no existe en ese fondo.");
            return SetCabeceraType(name, seed);
        }

        /// <summary>
        /// The cabecera tipo of the rack becomes <paramref name="cabecera"/> with the name <paramref name="name"/> (the editor of the type
        /// applies here, and so does RACKCABECERATIPO in every rack it reaches). It is of the type of cabecera of the rack and has a height.
        /// The own customs that are that same recipe go (see <see cref="MakeCabeceraType"/>). The caller recomposes.
        /// <para>
        /// The height is reviewed at every post that will follow the type, in every fondo (the review of «Copiar a otros postes»,
        /// <see cref="SelectiveCabeceraHeightReview.OfDestinations"/>): a type below the top load level of any of them is refused, and the
        /// refusal names them — those posts need their own cabecera, or the type a greater height.
        /// </para>
        /// </summary>
        public SelectiveDraftEdit SetCabeceraType(string name, RackFrameConfiguration cabecera)
        {
            if (string.IsNullOrWhiteSpace(name)) return SelectiveDraftEdit.Refuse(CabeceraTypeNameMissingText);
            if (cabecera == null || !(cabecera.Height > 0.0)) return SelectiveDraftEdit.Refuse("La cabecera tipo necesita una altura.");
            if (cabecera.Construction != HeaderConstruction)
                return SelectiveDraftEdit.Refuse("La cabecera tipo es «" + CabeceraDraftEditor.ConstructionLabel(cabecera.Construction)
                    + "» y el rack usa «" + CabeceraDraftEditor.ConstructionLabel(HeaderConstruction) + "». Un rack usa un solo tipo de cabecera.");
            if (System == null)
                return SelectiveDraftEdit.Refuse("No se aplicó la cabecera tipo: el rack todavía no tiene geometría resuelta. Corrige primero los datos del rack.");

            Commit();
            var low = CabeceraTypeHeightFindings(cabecera).Where(f => f.Issue == SelectiveCabeceraHeightIssue.Severe).ToList();
            if (low.Count > 0)
            {
                var places = low.Take(6).Select(f => CabeceraWhere(f.Address.FondoIndex, f.Address.PostIndex) + " (" + Num(f.Reference) + " in)").ToList();
                var more = low.Count > places.Count ? " y " + (low.Count - places.Count).ToString(CultureInfo.InvariantCulture) + " más" : string.Empty;
                return SelectiveDraftEdit.Refuse("No se aplicó la cabecera tipo: mide " + Num(cabecera.Height) + " in y queda por debajo del nivel de carga superior en "
                    + string.Join(", ", places) + more + ". Dale a esos postes su propia cabecera o usa una cabecera tipo más alta.");
            }

            var recipe = new RackFrameProjectStore().DeepCopy(cabecera);
            _state.CabeceraType = new SelectiveCabeceraType { Name = name.Trim(), Cabecera = recipe };
            var released = ReleaseCopiesOf(recipe);
            return new SelectiveDraftEdit(1 + released, 0, null);
        }

        /// <summary>Renames the cabecera tipo (the link with the other racks is by name). The caller recomposes.</summary>
        public SelectiveDraftEdit RenameCabeceraType(string name)
        {
            if (!HasCabeceraType) return SelectiveDraftEdit.Refuse("El rack no tiene cabecera tipo.");
            if (string.IsNullOrWhiteSpace(name)) return SelectiveDraftEdit.Refuse(CabeceraTypeNameMissingText);
            _state.CabeceraType.Name = name.Trim();
            return new SelectiveDraftEdit(1, 0, null);
        }

        /// <summary>«Quitar cabecera tipo»: the posts that followed it go back to the calculated cabecera; the own customs stay. The caller recomposes.</summary>
        public SelectiveDraftEdit ClearCabeceraType()
        {
            if (!HasCabeceraType) return SelectiveDraftEdit.Refuse("El rack no tiene cabecera tipo.");
            _state.CabeceraType = null;
            return new SelectiveDraftEdit(1, 0, null);
        }

        /// <summary>
        /// The height of <paramref name="cabecera"/> as the cabecera tipo, reviewed at every post that would follow it (in every fondo): the
        /// posts with no custom of their own, and those whose own custom is that recipe (they follow it once it is the type). Empty with no
        /// resolved system.
        /// </summary>
        public IReadOnlyList<SelectiveCabeceraHeightDestinationFinding> CabeceraTypeHeightFindings(RackFrameConfiguration cabecera)
        {
            if (System == null || cabecera == null) return Array.Empty<SelectiveCabeceraHeightDestinationFinding>();
            var followers = new List<SelectiveHeaderAddress>();
            for (var k = 0; k < FondoCount; k++)
            {
                for (var p = 0; p <= FrontCount(k); p++)
                {
                    var own = _state.CabeceraAt(k, p);
                    if (own == null || SameCabeceraRecipe(own, cabecera)) followers.Add(new SelectiveHeaderAddress(k, p));
                }
            }

            return SelectiveCabeceraHeightReview.OfDestinations(System, followers, cabecera.Height);
        }

        /// <summary>
        /// Whether two cabeceras are the same recipe: what is persisted of them but the name, the depth and the peralte (those two are of each
        /// fondo and post, not of the recipe). RACKCABECERATIPO compares the type of each rack with it.
        /// </summary>
        public static bool SameCabeceraRecipe(RackFrameConfiguration first, RackFrameConfiguration second)
            => first != null && second != null && first.Construction == second.Construction
               && string.Equals(RecipeKey(first, second), RecipeKey(second, second), StringComparison.Ordinal);

        // The own customs that are the recipe of the type (with the depth and the peralte of the type: those two are of each fondo and post)
        // go, so the posts follow the type. Answers how many went.
        private int ReleaseCopiesOf(RackFrameConfiguration recipe)
        {
            var key = RecipeKey(recipe, recipe);
            var released = 0;
            for (var k = 0; k < FondoCount; k++)
            {
                var row = k == 0 ? _state.PostCabeceras : k - 1 < _state.ExtraFondoPostCabeceras.Count ? _state.ExtraFondoPostCabeceras[k - 1] : null;
                if (row == null) continue;
                for (var i = 0; i < row.Count; i++)
                {
                    if (row[i] == null || row[i].Construction != recipe.Construction) continue;
                    if (!string.Equals(RecipeKey(row[i], recipe), key, StringComparison.Ordinal)) continue;
                    row[i] = null;
                    released++;
                }
            }

            return released;
        }

        // The persisted recipe of a cabecera without what is not of the recipe: its name, and its depth and peralte (taken from the reference).
        private static string RecipeKey(RackFrameConfiguration cabecera, RackFrameConfiguration reference)
        {
            var document = RackFrameProjectDocument.FromConfiguration(cabecera);
            document.Name = null;
            document.Depth = reference.Depth;
            document.PostPeralte = reference.PostPeralte;
            return JsonSerializer.Serialize(document);
        }

        /// <summary>«Cabecera tipo «X» · 340 in», or «Sin cabecera tipo».</summary>
        public string CabeceraTypeSummary()
            => HasCabeceraType
                ? "Cabecera tipo «" + CabeceraTypeName + "» · " + CabeceraTypeHeight.ToString("0.###", CultureInfo.InvariantCulture) + " in"
                : "Sin cabecera tipo";
    }
}
