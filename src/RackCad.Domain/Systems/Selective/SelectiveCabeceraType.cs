using RackCad.Domain.RackFrames;

namespace RackCad.Domain.Systems.Selective
{
    /// <summary>
    /// I-75: the «cabecera tipo» of a Selectivo: ONE named cabecera that every post without its own custom cabecera uses, in every fondo,
    /// instead of the calculated one. The rack carries the recipe, so it draws and quotes on its own; the NAME is what links the racks of a
    /// drawing: changing the type of one rack and propagating it (RACKCABECERATIPO) rewrites every rack whose type has the same name.
    /// <para>
    /// The recipe is a cabecera like the custom ones: its height and its frame recipe are in force; the depth is still the one of each
    /// fondo, imposed where it is read (<c>SelectiveCabeceraAuthority.EffectiveCustomAt</c>), and the railing extension of a post rises on
    /// top of it. It is of the type of cabecera of the rack (formed or structural), like every cabecera of a rack.
    /// </para>
    /// </summary>
    public sealed class SelectiveCabeceraType
    {
        /// <summary>The name that links the racks of the drawing that use the same type (compared without case).</summary>
        public string Name { get; set; }

        /// <summary>The recipe of the type.</summary>
        public RackFrameConfiguration Cabecera { get; set; }
    }
}
