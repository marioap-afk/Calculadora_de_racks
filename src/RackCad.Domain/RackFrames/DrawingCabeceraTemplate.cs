namespace RackCad.Domain.RackFrames
{
    /// <summary>
    /// I-76: a cabecera template of the DRAWING («Plantillas de dibujo»): a named cabecera that posts use by reference, so changing it once
    /// changes every post that uses it. It is not a <see cref="RackFrameTemplate"/> of the catalog (the base a cabecera is generated from).
    /// <para>
    /// The LINK is <see cref="Id"/>, never the name: renaming it breaks nothing, and two templates are never the same one because they are
    /// called alike. A rack keeps its own copy of every template it uses, so it draws and quotes on its own, also in another drawing; the
    /// register of the drawing keeps the ones no rack uses yet.
    /// </para>
    /// </summary>
    public sealed class DrawingCabeceraTemplate
    {
        /// <summary>The identity of the template in the drawing and in every rack that uses it (compared without case).</summary>
        public string Id { get; set; }

        /// <summary>The name the user gave it.</summary>
        public string Name { get; set; }

        /// <summary>
        /// True: every post keeps the height its rack calculates and the recipe is fitted to it. False: the height is the one of
        /// <see cref="Cabecera"/>, the same in every post.
        /// </summary>
        public bool EachPostHeight { get; set; }

        /// <summary>
        /// I-74 Lote 25 (ADR-0078): true, the posts that use it take the peralte of <see cref="Cabecera"/>, the one of the template (only a
        /// formed cabecera: in a structural one the peralte is the channel the rack has). False, the default and what every template had
        /// before: each rack gives the peralte of its posts.
        /// </summary>
        public bool OwnPostPeralte { get; set; }

        /// <summary>
        /// The recipe. Its depth is not of the template: each place gives its own (the fondo). Its post peralte is not either, unless
        /// <see cref="OwnPostPeralte"/> says so.
        /// </summary>
        public RackFrameConfiguration Cabecera { get; set; }
    }
}
