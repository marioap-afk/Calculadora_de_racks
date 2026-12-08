using System;

namespace RackCad.Domain.RackFrames
{
    public sealed class FrameHorizontal
    {
        public FrameHorizontal()
        {
            Id = Guid.NewGuid().ToString("N");
            Quantity = 1;
            MountingFace = FrameSide.Front;
            State = FrameComponentState.Standard;
        }

        public string Id { get; set; }
        public int Number { get; set; }
        public double Elevation { get; set; }
        public string ProfileId { get; set; }
        public int Quantity { get; set; }
        public FrameSide MountingFace { get; set; }

        /// <summary>
        /// Structural bolted only (I-72 A-13): the side of the lattice plate on which ANOTHER horizontal member bolts,
        /// between the UPPER holes of the two plates of this horizontal. Null = none. <see cref="MountingFace"/> stays
        /// the side of the member of the lower holes, which every horizontal has. A formed cabecera never carries it.
        /// </summary>
        public FrameSide? UpperMountingFace { get; set; }
        public FrameComponentState State { get; set; }
        public string Notes { get; set; }
        public bool IsStandard { get; set; }
    }
}
