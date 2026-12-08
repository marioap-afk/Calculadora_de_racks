using System.Collections.Generic;
using RackCad.Domain.Systems.Selective;

namespace RackCad.Application.Systems.Selective
{
    /// <summary>
    /// Resolves a bay's "medio frente" tramos into placed geometry. A split bay carries N tramos separated by N-1
    /// INTERMEDIATE posts (of this fondo only, so the shared end posts — and thus every fondo — stay aligned).
    /// Each tramo has a larguero length and a loaded flag; ONE tramo's length is CALCULATED (the remainder of the
    /// bay). The tramos are FREE measures, not tied to pallet counts.
    ///
    /// Which tramo is the calculated one (I-72 A-12, the Owner: «Elegir el tramo calculado»): the only tramo with no
    /// written length (<see cref="SelectiveSegment.Length"/> ≤ 0). When every tramo has one, it is the LAST tramo and
    /// its stored length is ignored — that is how every drawing before A-12 is read, so none changes its measures.
    /// With more than one tramo with no written length the split cannot be resolved (<see cref="CalculatedIndex"/>).
    /// No field was added to the design for this: the missing length says it.
    ///
    /// Geometry: a post spans post-to-post = larguero + 2*(troquelX + inicioPerfilX), so each intermediate post
    /// "consumes" <c>overhead = 2*(troquelX + inicioPerfilX)</c> of the bay (its ménsula overhang on both sides).
    /// Tramo k's left post sits at StartOffset = Σ_{j&lt;k}(L_j + overhead) from the bay's left shared post; the
    /// calculated tramo's length is <c>BeamLength − Σ written − (N−1)*overhead</c>, which lands the far post of the
    /// last tramo exactly on the bay's right shared post. If that remainder is ≤ 0 the split doesn't fit, and the bay
    /// is drawn as a normal full bay (<see cref="Resolve"/> returns null).
    /// </summary>
    public static class SelectiveMedioFrente
    {
        /// <summary>One placed tramo: its larguero length and left-post offset from the bay's left shared post.</summary>
        public readonly struct Tramo
        {
            public Tramo(double startOffset, double length, bool loaded, bool calculated = false)
            {
                StartOffset = startOffset;
                Length = length;
                Loaded = loaded;
                Calculated = calculated;
            }

            /// <summary>Distance (in) from the bay's LEFT shared post to this tramo's left post (0 for the first tramo).</summary>
            public double StartOffset { get; }

            /// <summary>This tramo's larguero length (in). For the calculated tramo it is the remainder.</summary>
            public double Length { get; }

            /// <summary>Whether this tramo carries largueros (a load position) or stays empty.</summary>
            public bool Loaded { get; }

            /// <summary>This is the tramo whose length is the remainder of the bay (I-72 A-12).</summary>
            public bool Calculated { get; }
        }

        /// <summary>
        /// The index of the CALCULATED tramo of a split (I-72 A-12): the only one with no written length; the last one when
        /// every tramo has a length (the reading of every design before A-12, whose last length is ignored). -1 when the
        /// list is not a split (fewer than 2 tramos) or more than one tramo has no written length.
        /// </summary>
        public static int CalculatedIndex(IEnumerable<SelectiveSegment> segments)
        {
            if (segments == null)
            {
                return -1;
            }

            var count = 0;
            var calculated = -1;
            var unwritten = 0;
            foreach (var segment in segments)
            {
                if (segment == null || !(segment.Length > 0.0))
                {
                    calculated = count;
                    unwritten++;
                }

                count++;
            }

            if (count < 2 || unwritten > 1)
            {
                return -1;
            }

            return unwritten == 1 ? calculated : count - 1;
        }

        /// <summary>
        /// Resolves <paramref name="bay"/>'s tramos, or returns null when the bay is NOT split (fewer than 2 tramos)
        /// or the split does not fit geometrically (draw it as a normal full bay in either case). The intermediate
        /// posts are the far posts of every tramo except the last: their offsets are <c>Tramos[k].StartOffset</c> for
        /// k = 1..N-1.
        /// </summary>
        /// <param name="troquelX">The bay posts' larguero-troquel X (slides with the post peralte).</param>
        /// <param name="inicioX">The bay beam's ménsula overhang (INICIO_PERFIL X).</param>
        public static IReadOnlyList<Tramo> Resolve(SelectiveBay bay, double troquelX, double inicioX)
        {
            var segments = bay?.Segments;
            if (segments == null || segments.Count < 2)
            {
                return null; // not split → normal full bay
            }

            var calculated = CalculatedIndex(segments);
            if (calculated < 0)
            {
                return null; // more than one tramo with no written length is nonsense → full bay
            }

            var overhead = 2.0 * (troquelX + inicioX);

            double specified = 0.0;
            for (var k = 0; k < segments.Count; k++)
            {
                if (k != calculated)
                {
                    specified += segments[k].Length;
                }
            }

            var rest = bay.BeamLength - specified - (segments.Count - 1) * overhead;
            if (!(rest > 0.0))
            {
                return null; // the tramos + intermediate posts don't fit the bay → full bay
            }

            var tramos = new List<Tramo>(segments.Count);
            var offset = 0.0;
            for (var k = 0; k < segments.Count; k++)
            {
                var length = k == calculated ? rest : segments[k].Length;
                tramos.Add(new Tramo(offset, length, segments[k] != null && segments[k].Loaded, k == calculated));
                offset += length + overhead;
            }

            return tramos;
        }
    }
}
