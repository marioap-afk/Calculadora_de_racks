using System;
using System.Collections.Generic;
using System.Linq;
using RackCad.Application.Persistence;
using RackCad.Application.RackFrames;
using RackCad.Application.Systems.Mezzanine;
using RackCad.Application.Systems.SteelBeams;
using RackCad.Application.Systems.SteelColumns;
using RackCad.Application.Systems.SteelFrames;
using RackCad.Application.Workspace;

namespace RackCad.Application.VentanaRackCad
{
    /// <summary>The window asks AutoCAD to give an identity to ONE definition; <paramref name="Confirmed"/>: the user read that others may be views of the same rack.</summary>
    public sealed record RackIdentityRequest(long RequestId, SessionId Session, string View, bool Confirmed);

    /// <summary>
    /// What AutoCAD answered to the request of that number: the identity given, the question to ask before (<paramref name="NeedsConfirmation"/>), or
    /// why nothing was written.
    /// </summary>
    public sealed record RackIdentityAnswer(long RequestId, string RackId, bool NeedsConfirmation, string Message);

    /// <summary>I-95: the door of «Recuperar» (RACKIDENTIDADRECUPERAR), with the rules of the other doors.</summary>
    public interface IRackCadIdentityDoorPort
    {
        RackCadClassicResult RequestIdentity(RackIdentityRequest request);

        event Action<RackIdentityAnswer> IdentityAnswered;
    }

    /// <summary>A definition of the drawing with data of RackCad: its handle, that text as it is, and whether its entry holds something else.</summary>
    public sealed record RackIdentityDefinition(string View, string Payload, bool HoldsOtherData = false);

    /// <summary>What to do with the definition: write <paramref name="Payload"/> (then it is the rack <paramref name="RackId"/>), ask first, or neither, with the text.</summary>
    public sealed record RackIdentityPlan(string Payload, string RackId, bool NeedsConfirmation, string Text)
    {
        public bool Writes => Payload != null;
    }

    /// <summary>
    /// I-95: a block of an old version has the design of a rack and no identity, so nothing can open it: a click says so and changes nothing. The
    /// identity is given only when the user asks for it, to that definition alone. The classic editor gives one too, in silence, when it redraws the
    /// block; here the drawing of the block, its name, its design and the data this version does not know stay as they are.
    ///
    /// <para>Which blocks were views of one rack is not written anywhere when they have no identity. Those that look like it are counted and said, and
    /// they are never joined: that would write over data on a guess. Pure.</para>
    /// </summary>
    public static class RackIdentityRecovery
    {
        public const string Command = "RACKIDENTIDADRECUPERAR";

        public const string OfferText = "El bloque seleccionado tiene los datos de un rack, pero no su identidad (es de una versión anterior): así no se puede abrir. "
                                        + "Seleccionarlo no cambia nada. «Recuperar» le da una identidad nueva, sin tocar su dibujo, su nombre ni su diseño, y abre su editor.";

        public const string OtherDrawingText = "La orden corrió en otro dibujo que el de la ventana: no se escribió nada. Vuelve a ese dibujo y selecciona el bloque otra vez.";

        public const string RecoveredText = "El bloque ya tiene identidad de rack; su dibujo, su nombre y su diseño no cambiaron. Un «U» en AutoCAD se la quita.";

        /// <summary>I-95: the block is in the drawing, but it is anonymous, and RackCad does not take those definitions as racks.</summary>
        public const string AnonymousText = "El bloque sí está en el dibujo, pero es anónimo (su nombre lo puso AutoCAD), y RackCad no trata esos bloques como racks: no se puede recuperar su identidad.";

        private const string Nothing = " No se escribió nada.";

        private static readonly string[] SelectiveId = { "Id" };
        private static readonly string[] CantileverId = { "Cantilever", "Line", "Id" };

        /// <param name="definitions">Every definition of this drawing with data of RackCad, without those of an external reference nor the anonymous ones.</param>
        /// <param name="anonymous">The chosen one is not among them because it is anonymous: it only changes the reason, never what is written.</param>
        public static RackIdentityPlan Decide(string view, IReadOnlyList<RackIdentityDefinition> definitions, bool confirmed, Func<Guid> newId = null, bool anonymous = false)
        {
            if (definitions == null) throw new ArgumentNullException(nameof(definitions));
            var chosen = definitions.FirstOrDefault(one => string.Equals(one.View, view, StringComparison.OrdinalIgnoreCase));
            if (chosen == null && anonymous) return Refused(AnonymousText);
            if (chosen == null) return Refused("El bloque ya no está en el dibujo, o es de una referencia externa: corrígelo en su dibujo de origen.");
            if (chosen.HoldsOtherData) return Refused("El bloque guarda junto al rack datos que esta versión no conoce, y se perderían.");

            var store = new RackEmbedStore();
            var embed = store.Deserialize(chosen.Payload);
            if (embed == null) return Refused("Esta versión de RackCad no puede leer los datos del bloque.");
            if (!string.IsNullOrWhiteSpace(embed.Id)) return Refused("El bloque ya tiene identidad de rack: selecciónalo otra vez para abrirlo.");
            if (!RackEmbedDocument.IsKnownKind(embed.Kind)) return Refused("Esta versión de RackCad no conoce el tipo de rack del bloque.");
            if (string.IsNullOrWhiteSpace(embed.Design)) return Refused("El bloque no tiene un diseño que abrir.");

            string inner;
            try
            {
                inner = InnerIdOf(embed.Kind, embed.Design); // throws when its own store cannot read it: that is not made a rack
            }
            catch (Exception ex) when (ex is InvalidOperationException || ex is ArgumentException || ex is System.Text.Json.JsonException)
            {
                return Refused("No se pudo leer el diseño del bloque: " + ex.Message.Trim().TrimEnd('.') + ".");
            }

            if (!confirmed && Question(chosen, embed, inner, definitions, store) is { } question) return new RackIdentityPlan(null, null, true, question);

            var id = (newId ?? Guid.NewGuid)().ToString();
            try
            {
                embed.Design = WithInnerId(embed.Kind, embed.Design, id);
            }
            catch (Exception ex) when (ex is InvalidOperationException || ex is ArgumentException || ex is System.Text.Json.JsonException)
            {
                return Refused("No se pudo dar la identidad al diseño del bloque: " + ex.Message.Trim().TrimEnd('.') + ".");
            }

            embed.Id = id;
            return new RackIdentityPlan(store.Serialize(embed), id, false, RecoveredText);
        }

        // What makes it doubtful that the block is a rack of its own; null when nothing does.
        private static string Question(RackIdentityDefinition chosen, RackEmbedDocument embed, string inner, IReadOnlyList<RackIdentityDefinition> definitions, RackEmbedStore store)
        {
            var alike = 0;
            string owner = null;
            foreach (var other in definitions)
            {
                if (ReferenceEquals(other, chosen) || !(store.Deserialize(other.Payload) is { } one)) continue;
                if (!string.Equals(one.Kind, embed.Kind, StringComparison.OrdinalIgnoreCase)) continue;
                if (!string.IsNullOrWhiteSpace(one.Id))
                {
                    if (!string.IsNullOrWhiteSpace(inner) && string.Equals(one.Id.Trim(), inner.Trim(), StringComparison.OrdinalIgnoreCase)) owner = string.IsNullOrWhiteSpace(one.Name) ? "sin nombre" : one.Name.Trim();
                }
                else if ((!string.IsNullOrWhiteSpace(embed.Name) && string.Equals(one.Name?.Trim(), embed.Name.Trim(), StringComparison.OrdinalIgnoreCase))
                         || string.Equals(one.Design, embed.Design, StringComparison.Ordinal))
                {
                    alike++;
                }
            }

            if (owner == null && alike == 0) return null;
            var doubt = owner != null
                ? "El diseño del bloque dice que era del rack «" + owner + "», que está en el dibujo. "
                : alike == 1
                    ? "Hay otro bloque sin identidad que parece una vista del mismo rack (mismo tipo, con el mismo nombre o el mismo diseño). "
                    : "Hay otros " + alike.ToString(System.Globalization.CultureInfo.InvariantCulture) + " bloques sin identidad que parecen vistas del mismo rack (mismo tipo, con el mismo nombre o el mismo diseño). ";
            return doubt + "RackCad no puede saberlo y no los une. ¿Recuperar solo el bloque elegido, como un rack aparte? Los demás no cambian.";
        }

        // Reads the design with the store of its kind, which throws when it cannot. Only the Selectivo and the Cantiléver keep the identity inside as
        // well, and there the design has to say the same one as its envelope; Dinámico, Push Back and the cama are read by their editor.
        private static string InnerIdOf(string kind, string design)
        {
            if (Is(kind, RackEmbedDocument.KindSelective)) return new SelectivePalletDesignStore().Deserialize(design)?.Id;
            if (Is(kind, RackEmbedDocument.KindCabecera)) LooseCabecera.Read(design);
            else if (Is(kind, RackEmbedDocument.KindMezzanine)) MezzanineDesign.Read(design);
            else if (Is(kind, RackEmbedDocument.KindSteelBeam)) SteelBeamDesign.Read(design);
            else if (Is(kind, RackEmbedDocument.KindSteelColumn)) SteelColumnDesign.Read(design);
            else if (Is(kind, RackEmbedDocument.KindSteelFrame)) SteelFrameDesign.Read(design);
            if (!Is(kind, RackEmbedDocument.KindCantilever)) return null;
            var line = new RackProjectStore().Deserialize(design)?.CantileverLineDesign;
            return line == null || line.Id == Guid.Empty ? null : line.Id.ToString();
        }

        private static string WithInnerId(string kind, string design, string id)
        {
            var path = Is(kind, RackEmbedDocument.KindSelective) ? SelectiveId : Is(kind, RackEmbedDocument.KindCantilever) ? CantileverId : null;
            if (path == null) return design;
            var written = RackDesignText.Replace(design, new[] { path }, id);
            if (written == null || !string.Equals(InnerIdOf(kind, written), id, StringComparison.OrdinalIgnoreCase))
                throw new InvalidOperationException("la identidad nueva no se puede leer de vuelta en el diseño");
            return written;
        }

        private static bool Is(string kind, string expected) => string.Equals(kind, expected, StringComparison.OrdinalIgnoreCase);

        private static RackIdentityPlan Refused(string reason) => new RackIdentityPlan(null, null, false, reason + Nothing);
    }
}
