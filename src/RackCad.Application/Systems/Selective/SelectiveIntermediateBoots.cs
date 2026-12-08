using System.Collections.Generic;
using System.Linq;
using RackCad.Domain.Systems.Selective;

namespace RackCad.Application.Systems.Selective
{
    /// <summary>One intermediate post of a «medio frente»: its fondo, its front and its order inside the front (from 1).</summary>
    public readonly record struct SelectiveIntermediatePost(int Fondo, int Front, int Boundary);

    /// <summary>
    /// I-72 A-12 — THE BOTA OF AN INTERMEDIATE POST of a «medio frente» of a Selectivo (the Owner, decisions §27: «no se le coloca bota a
    /// ese poste intermedio y no estoy seguro si hay forma de elegirlo»; «Regla general y elegible»). ONE resolution for the frontal, the
    /// planta, the BOM —which counts what the planta draws— and the table by post of «Seguridad»:
    /// <list type="number">
    /// <item>what the post ASKS for is its own decision (<see cref="SelectiveBotaConfig.IntermediatePosts"/>) or, with none, the general
    /// rule of the rack: what a frame post with no decision of its own inherits;</item>
    /// <item>of that, only the faces that give to an AISLE carry a bota (decisions §27): the near face, when no fondo stands in front of
    /// the post in its front; the far one, when none stands behind. A post that exists only in fondo 1 of a rack of two fondos carries
    /// one bota, at its front: its back post gives to the space between the fondos.</item>
    /// </list>
    /// Whether the post stands at all is not decided here: <see cref="SelectiveCabeceraPresence.Intermediate"/> says it, and the callers
    /// ask it first.
    /// </summary>
    public static class SelectiveIntermediateBoots
    {
        /// <summary>
        /// A post index no frame post of a run has. The general rule is asked with it: the answer is what a post with no decision of its
        /// own, no historic entry and no blank inherits (<see cref="SelectiveSafetySelection.BootFacesAt"/>).
        /// </summary>
        public const int NoPost = -1;

        /// <summary>The decision of its own of that post; null when it takes the general rule.</summary>
        public static BootPlacement? Own(SelectiveSafetySelection bota, SelectiveIntermediatePost post)
            => bota?.Bota.AtIntermediate(post.Fondo, post.Front, post.Boundary);

        /// <summary>The faces the general rule of the rack asks for at a post with no decision of its own.</summary>
        public static BootFaces General(SelectiveSafetySelection bota)
            => bota == null ? default : bota.BootFacesAt(NoPost);

        /// <summary>The faces the post asks for —its own decision, else the general rule—, before looking at the aisles.</summary>
        public static BootFaces Asked(SelectiveSafetySelection bota, SelectiveIntermediatePost post)
        {
            var own = Own(bota, post);
            return own.HasValue
                ? new BootFaces(BootPlacements.IncludesEntryExit(own.Value), BootPlacements.IncludesRear(own.Value))
                : General(bota);
        }

        /// <summary>
        /// The faces of the intermediate posts of a front of a fondo that give to an aisle: the near one when that fondo is the first one
        /// that has the front, the far one when it is the last. The fondos are ordered along the depth, so «first» and «last» are the
        /// same ends the botas of a frame line use (<see cref="SelectivePlantaBuilder"/>).
        /// </summary>
        public static BootFaces Exposed(SelectiveRackSystem system, int fondo, int front)
        {
            var first = -1;
            var last = -1;
            var count = SelectiveDepthLayout.Count(system);
            for (var k = 0; k < count; k++)
            {
                var bays = SelectiveDepthLayout.BaysOfFondo(system, k);
                if (bays == null || front < 0 || front >= bays.Count)
                {
                    continue; // fondo k does not have that front
                }

                if (first < 0) first = k;
                last = k;
            }

            return new BootFaces(near: first >= 0 && fondo == first, far: last >= 0 && fondo == last);
        }

        /// <summary>
        /// The same, for a system that may be the VIEW of one fondo (<see cref="SelectiveDepthLayout.FondoSystemView"/>): the view no
        /// longer has the other fondos, so it carries what was resolved on the whole rack (<see cref="ToFondoView"/>).
        /// </summary>
        public static BootFaces Exposed(SelectiveRackSystem system, SelectiveSafetySelection bota, int fondo, int front)
        {
            var declared = bota?.Bota.IntermediateAisles;
            if (declared == null || declared.Count == 0)
            {
                return Exposed(system, fondo, front);
            }

            if (front < 0 || front >= declared.Count)
            {
                return default;
            }

            return new BootFaces(BootPlacements.IncludesEntryExit(declared[front]), BootPlacements.IncludesRear(declared[front]));
        }

        /// <summary>The faces of that post that carry a bota: what it asks for, on the faces that give to an aisle.</summary>
        public static BootFaces Faces(SelectiveRackSystem system, SelectiveSafetySelection bota, int fondo, int front, int boundary)
        {
            var asked = Asked(bota, new SelectiveIntermediatePost(fondo, front, boundary));
            var exposed = Exposed(system, bota, fondo, front);
            return new BootFaces(asked.Near && exposed.Near, asked.Far && exposed.Far);
        }

        /// <summary>
        /// Turns the copy of a selection into the one of the VIEW of fondo <paramref name="fondo"/>, which for its consumers is a rack
        /// of one fondo: the decisions of the intermediate posts of that fondo become those of fondo 0 —the others have no post in the
        /// view— and the faces that give to an aisle are left written, resolved on the whole rack.
        /// </summary>
        internal static void ToFondoView(SelectiveRackSystem system, int fondo, SelectiveSafetySelection copy)
        {
            if (system == null || copy == null)
            {
                return;
            }

            var config = copy.Bota;
            var fronts = SelectiveDepthLayout.BaysOfFondo(system, fondo)?.Count ?? 0;
            var aisles = new List<BootPlacement>(fronts);
            for (var front = 0; front < fronts; front++)
            {
                var exposed = Exposed(system, copy, fondo, front); // a view of a view keeps what the first one resolved
                aisles.Add(BootPlacements.Of(exposed.Near, exposed.Far));
            }

            var own = config.IntermediatePosts.Where(post => post != null && post.Fondo == fondo).ToList();
            config.IntermediatePosts.Clear();
            foreach (var post in own)
            {
                config.IntermediatePosts.Add(new BootIntermediatePlacement
                {
                    Fondo = 0, Front = post.Front, Boundary = post.Boundary, Placement = post.Placement,
                });
            }

            config.IntermediateAisles.Clear();
            foreach (var faces in aisles)
            {
                config.IntermediateAisles.Add(faces);
            }
        }
    }
}
