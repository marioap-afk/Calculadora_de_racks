using System;
using RackCad.Application.Persistence;
using RackCad.Application.ProjectVariables;
using RackCad.Application.RackFrames;
using RackCad.Domain.RackFrames;

namespace RackCad.Application.Systems.Selective
{
    /// <summary>
    /// The rule «the post peralte is bindable only on a FORMED Selectivo» (I-74, Proposal V5 §5.1, Q-A1), in ONE place.
    ///
    /// <para>
    /// On a structural bolted rack the peralte is the width of the chosen structural post, so a binding of
    /// <see cref="ProjectPropertyIds.SelectivePostPeralte"/> would govern a value nobody draws. The rule decides by the construction and
    /// by the PRESENCE of the entry (<see cref="SelectivePalletDesignDocument.HasBindingEntry"/>), never by whether this build can
    /// interpret it: an unreadable entry on a structural rack is still a binding there.
    /// </para>
    /// <para>
    /// It deliberately does NOT use <see cref="SelectivePalletDesignDocument.CarriesStructuralCabeceras"/> nor the schema line: a 3.x
    /// document whose construction is explicitly formed is compatible, and an absent construction means formed. What a construction
    /// means is asked of its one authority, <see cref="HeaderConstructionRules"/> (I-72 A-7), not branched on here. Every site that
    /// applies the rule calls one of these two forms and none repeats the predicate, so all of them decide alike and give the same
    /// reason. It is pure, of the Selectivo, and needs no register.
    /// </para>
    /// </summary>
    public static class SelectiveFormedOnlyBinding
    {
        /// <summary>The reason of every refusal of the rule, the same at every site.</summary>
        public const string RefusalText =
            "El peralte del poste está vinculado y el rack es estructural: solo un rack de poste formado admite ese vínculo, porque "
            + "en uno estructural el peralte lo da el poste seleccionado.";

        /// <summary>
        /// The same rule for the post itself (I-74 Lote 07, ADR-0059): in a structural rack the post gives the peralte, so a variable of posts
        /// would change both at once.
        /// </summary>
        public const string PostRefusalText =
            "El poste está vinculado y el rack es estructural: solo un rack de poste formado admite ese vínculo, porque "
            + "en uno estructural del poste sale el peralte.";

        /// <summary>
        /// Why <paramref name="document"/> is not compatible with the rule, or null when it is: incompatible exactly when its
        /// construction is the structural bolted one (absent counts as formed) and it carries an entry of
        /// <see cref="ProjectPropertyIds.SelectivePostPeralte"/>.
        /// </summary>
        public static string Refusal(SelectivePalletDesignDocument document)
        {
            if (document == null)
            {
                throw new ArgumentNullException(nameof(document));
            }

            return Refusal(document, document.HeaderConstruction);
        }

        /// <summary>The same for a document whose cabeceras are of <paramref name="construction"/>, the one a variable gives (I-74 Lote 18).</summary>
        internal static string Refusal(SelectivePalletDesignDocument document, FrameConstruction? construction)
        {
            // An absent construction is formed (ADR-0054): only a present one can be structural.
            var structural = construction.HasValue && HeaderConstructionRules.For(construction.Value).IsStructural;
            return Refuse(structural, document.HasBindingEntry(ProjectPropertyIds.SelectivePostPeralte))
                   ?? (structural && document.HasBindingEntry(SelectiveChoiceProperties.Post) ? PostRefusalText : null);
        }

        /// <summary>The same rule for a draft, with the post linked too (I-74 Lote 07).</summary>
        public static string Refusal(FrameConstruction construction, bool peralteLinked, bool postLinked)
            => Refusal(construction, peralteLinked)
               ?? (postLinked && HeaderConstructionRules.For(construction).IsStructural ? PostRefusalText : null);

        /// <summary>
        /// The same rule for a draft, which holds the construction and whether the post peralte is linked instead of a document.
        /// </summary>
        public static string Refusal(FrameConstruction construction, bool linked)
            => Refuse(HeaderConstructionRules.For(construction).IsStructural, linked);

        private static string Refuse(bool structural, bool linked) => structural && linked ? RefusalText : null;
    }
}
