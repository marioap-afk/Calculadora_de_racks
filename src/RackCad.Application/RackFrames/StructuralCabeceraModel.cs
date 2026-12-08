using System.Collections.Generic;
using RackCad.Application.Drawing;
using RackCad.Application.Geometry;
using RackCad.Domain.RackFrames;

namespace RackCad.Application.RackFrames
{
    public enum StructuralMemberKind
    {
        /// <summary>
        /// Horizontal member between the two plates of one level: first hole to first hole, or — when
        /// <see cref="StructuralMember.AtUpperHole"/> — second hole to second hole (I-72 A-13).
        /// </summary>
        Travesano = 0,

        /// <summary>Second hole of the start post's plate at a level to the first hole of the opposite plate one level up.</summary>
        Diagonal = 1
    }

    /// <summary>One post of a resolved structural cabecera, with what the BOM needs to count it.</summary>
    public sealed class StructuralPostSide
    {
        public PostSide Side { get; set; }
        public string PostId { get; set; }
        public string BasePlateId { get; set; }

        /// <summary>Explicit dynamic peralte for the plate in FRONTAL and PLANTA, or null to keep the block default.</summary>
        public double? BasePlatePeralte { get; set; }
        public string LatticePlateId { get; set; }

        /// <summary>Null when the post is not reinforced.</summary>
        public string ReinforcementId { get; set; }

        /// <summary>Height the reinforcement actually covers (in), already clamped to the post; 0 when there is none.</summary>
        public double ReinforcementHeight { get; set; }
    }

    /// <summary>A lattice plate welded to a post at a horizontal, with its two holes in LATERAL world coordinates.</summary>
    public sealed class StructuralLatticePlate
    {
        public PostSide Side { get; set; }
        public string HorizontalId { get; set; }
        public string PieceId { get; set; }

        /// <summary>Elevation of the plate's LOWER edge (in): the horizontal's elevation, never snapped to a troquel.</summary>
        public double Elevation { get; set; }

        /// <summary>The plate's origin: on the web end of the post, or on the flat face of its reinforcement.</summary>
        public Point2D Origin { get; set; }
        public Point2D FirstHole { get; set; }
        public Point2D SecondHole { get; set; }

        /// <summary>True when the reinforcement covers the whole plate, so it sits on the reinforcement's flat face.</summary>
        public bool OnReinforcement { get; set; }

        /// <summary>X of the plate's hole in PLANTA, where its two holes overlap.</summary>
        public double PlantaHoleX { get; set; }

        /// <summary>X of the plate's origin in PLANTA.</summary>
        public double PlantaOriginX { get; set; }
    }

    /// <summary>
    /// A bolted member between two holes. <see cref="HoleDistance"/> is what the block's LONGITUD receives;
    /// <see cref="CutLength"/> is what the BOM counts. Both come from the SAME two holes, so the drawing and the BOM
    /// cannot disagree — which is exactly what the formed cabecera does not guarantee.
    /// </summary>
    public sealed class StructuralMember
    {
        public StructuralMemberKind Kind { get; set; }
        public string PieceId { get; set; }

        /// <summary>The horizontal id of a travesaño, or the panel id of a diagonal.</summary>
        public string SourceId { get; set; }

        /// <summary>Side of the plate it bolts on: Front = side A, Back = side B, Both = two physical pieces.</summary>
        public FrameSide Face { get; set; }

        public Point2D Start { get; set; }
        public Point2D End { get; set; }
        public double HoleDistance { get; set; }
        public double CutLength { get; set; }

        /// <summary>X of its two holes in PLANTA (start, end).</summary>
        public double PlantaStartX { get; set; }
        public double PlantaEndX { get; set; }

        /// <summary>Thickness of the plate it bolts on; a member sits half of it away from the plate's mid-plane in PLANTA.</summary>
        public double PlateThickness { get; set; }

        /// <summary>
        /// True for the travesaño that bolts on the UPPER holes of its two plates (I-72 A-13). False for the travesaño
        /// of the lower holes, which every horizontal has, and for a diagonal.
        /// </summary>
        public bool AtUpperHole { get; set; }

        /// <summary>Physical pieces this member stands for: two when it goes on both sides of the plate.</summary>
        public int PhysicalCount => Face == FrameSide.Both ? 2 : 1;
    }

    /// <summary>
    /// The WHOLE resolved structural bolted cabecera: its posts, lattice plates and members, and the block instances of
    /// both views. The drawing, the BOM and the editor all read it from here (Proposal I-72, A-4).
    /// </summary>
    public sealed class StructuralCabeceraModel
    {
        public double Height { get; set; }
        public double Depth { get; set; }
        public IReadOnlyList<StructuralPostSide> Posts { get; set; } = new List<StructuralPostSide>();
        public IReadOnlyList<StructuralLatticePlate> Plates { get; set; } = new List<StructuralLatticePlate>();
        public IReadOnlyList<StructuralMember> Members { get; set; } = new List<StructuralMember>();
        public IReadOnlyList<HeaderBlockInstance> Lateral { get; set; } = new List<HeaderBlockInstance>();
        public IReadOnlyList<HeaderBlockInstance> Planta { get; set; } = new List<HeaderBlockInstance>();
    }

    /// <summary>
    /// Either the whole model or the reasons it could not be resolved — never a partial result. With reasons there is
    /// no model at all, so nothing can draw one view and skip the other.
    /// </summary>
    public sealed class StructuralCabeceraResolution
    {
        private StructuralCabeceraResolution(StructuralCabeceraModel model, IReadOnlyList<string> reasons)
        {
            Model = model;
            Reasons = reasons;
        }

        public bool IsResolved => Model != null;
        public StructuralCabeceraModel Model { get; }
        public IReadOnlyList<string> Reasons { get; }

        public static StructuralCabeceraResolution Resolved(StructuralCabeceraModel model)
            => new StructuralCabeceraResolution(model, new List<string>());

        public static StructuralCabeceraResolution Failed(IReadOnlyList<string> reasons)
            => new StructuralCabeceraResolution(null, reasons);
    }
}
