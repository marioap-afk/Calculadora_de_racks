using System.Collections.Generic;

namespace RackCad.Domain.Systems.Selective
{
    /// <summary>I-76: what a template of a Selectivo system gives: a whole frente (all its levels) or one level.</summary>
    public enum DrawingSystemTemplateKind
    {
        Frente = 0,
        Nivel = 1,
    }

    /// <summary>
    /// I-76: a template of a Selectivo system of the DRAWING («Plantillas de dibujo»): a named frente, with all its levels, or a named level,
    /// that frentes and cells use by reference, so changing it once changes every rack that uses it (the Owner, 2026-12-14: frente and nivel
    /// together; a frente template rules all its levels; no «sistema completo»).
    /// <para>
    /// A level is a whole <see cref="SelectiveCell"/>: the pallet, how many, the front and the back larguero, the peralte and the manual
    /// values. A frente adds its «larguero a piso», its elevation and how many levels it has. The rack keeps what is of the rack: the fondo,
    /// the post, the cabeceras, the holguras, the manual height of the frente, the «medio frente», and the parrilla and the tope (they go
    /// with the larguero in every fondo, with the variant the rack chose).
    /// </para>
    /// <para>
    /// The LINK is <see cref="Id"/>, never the name. What a template gives is WRITTEN in the frente or the cell that uses it, so the resolver
    /// reads them as any other and a build that does not know templates draws the same; the link holds only while that content is the
    /// template's (<c>SelectiveSystemTemplates</c>). A rack keeps its own copy of every template it uses.
    /// </para>
    /// </summary>
    public sealed class DrawingSystemTemplate
    {
        /// <summary>The identity of the template in the drawing and in every rack that uses it (compared without case).</summary>
        public string Id { get; set; }

        /// <summary>The name the user gave it.</summary>
        public string Name { get; set; }

        public DrawingSystemTemplateKind Kind { get; set; }

        /// <summary>Frente: whether its ground level carries a larguero (<see cref="SelectiveBayDesign.FloorBeam"/>). Not of a level.</summary>
        public bool FloorBeam { get; set; }

        /// <summary>Frente: the elevation of that larguero (<see cref="SelectiveBayDesign.FloorBeamRiseOverride"/>), in. Not of a level.</summary>
        public double FloorBeamRise { get; set; } = SelectiveRackDefaults.DefaultFloorBeamRise;

        /// <summary>The levels, bottom to top: those of the frente, or the only one of a level.</summary>
        public IList<SelectiveCell> Levels { get; } = new List<SelectiveCell>();
    }
}
