using System.Collections.Generic;
using System.Linq;
using RackCad.Domain.RackFrames;

namespace RackCad.Application.Systems.Shared
{
    /// <summary>
    /// I-72 A-8 — a rack has ONE cabecera type: the rack's.
    /// <para>
    /// Every cabecera a Selectivo, a Dinámico or a Push Back holds — the calculated ones and the custom ones of a
    /// post, of a module or of a line — is of the type the rack declares. There is no formed cabecera inside a
    /// structural rack, nor the other way round. The rule lives here and the resolvers ask it, so a design that mixes
    /// the two types is never resolved: no drawing and no BOM come out of it. A STORED design that mixes them does
    /// not get this far: its read refuses it (<c>StructuralSystemSchema.MixedRejection</c>).
    /// </para>
    /// <para>
    /// The size of the channel of a structural post (3 in or 4 in) is not a type: it still varies by post.
    /// </para>
    /// </summary>
    public static class RackHeaderType
    {
        /// <summary>Why a rack whose cabeceras are not all of its type cannot be produced, and what to do about it.</summary>
        public const string MixedReason =
            "Un rack usa un solo tipo de cabecera, y este tiene cabeceras personalizadas de otro tipo. "
            + "Devuélvelas a la calculada para cambiar el tipo del rack.";

        /// <summary>Stops the resolution of a rack that holds a cabecera of another type than its own.</summary>
        public static void Require(FrameConstruction rack, IEnumerable<RackFrameConfiguration> cabeceras)
        {
            if (cabeceras != null && cabeceras.Any(cabecera => cabecera != null && cabecera.Construction != rack))
            {
                throw new RackOutputBlockedException(MixedReason);
            }
        }
    }
}
