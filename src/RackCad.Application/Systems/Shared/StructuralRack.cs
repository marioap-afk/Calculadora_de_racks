using System;
using System.Text.Json;
using RackCad.Application.Persistence;

namespace RackCad.Application.Systems.Shared
{
    /// <summary>
    /// What the entries of a STORED Selectivo, Dinámico or Push Back ask about its structural bolted cabeceras
    /// (ADR-0054), without each of them reading the design its own way.
    /// </summary>
    public static class StructuralRack
    {
        /// <summary>What RACKEDITAR says instead of opening the classic editor on a rack with structural cabeceras.</summary>
        public const string ClassicEditNoticeText =
            "Este rack tiene cabeceras estructurales atornilladas: se edita en la ventana RackCad (comando RACKCAD), no en el editor clásico.";

        /// <summary>
        /// The notice RACKEDITAR gives INSTEAD of opening the classic editor. That editor is Legacy (ADR-0052) and
        /// knows no structural cabecera: it would rebuild the rack as formed and save it over the drawing. Null for
        /// anything else -- a formed rack goes on to the classic editor exactly as before, and so does a design that
        /// cannot be read, so the classic path reports its own failure as it always did.
        /// </summary>
        public static string ClassicEditNotice(string kindToken, string designJson)
            => CarriesStructuralCabeceras(kindToken, designJson) ? ClassicEditNoticeText : null;

        /// <summary>
        /// True when the stored design of that kind READS and its rack default, or any single cabecera, is structural
        /// bolted. False otherwise, never an exception.
        /// </summary>
        public static bool CarriesStructuralCabeceras(string kindToken, string designJson)
        {
            if (string.IsNullOrWhiteSpace(designJson))
            {
                return false;
            }

            try
            {
                if (string.Equals(kindToken, RackEmbedDocument.KindSelective, StringComparison.Ordinal))
                {
                    return new SelectivePalletDesignStore().Deserialize(designJson).CarriesStructuralCabeceras();
                }

                if (string.Equals(kindToken, RackEmbedDocument.KindDynamic, StringComparison.Ordinal)
                    || string.Equals(kindToken, RackEmbedDocument.KindPushBack, StringComparison.Ordinal))
                {
                    var document = new RackProjectStore().Deserialize(designJson).SourceDocument;
                    return document?.DynamicSystem?.CarriesStructuralCabeceras() == true
                           || document?.PushBack?.Structure?.CarriesStructuralCabeceras() == true;
                }
            }
            catch (Exception)
            {
                return false;
            }

            return false;
        }

        /// <summary>
        /// True when the stored design is on the structural LINE: the only place where a rack may carry structural
        /// cabeceras. It reads one field of the root and nothing else, and never throws -- a design below the line, or
        /// one that is not even JSON, answers false.
        /// </summary>
        public static bool IsOnStructuralLine(string designJson)
        {
            if (string.IsNullOrWhiteSpace(designJson))
            {
                return false;
            }

            try
            {
                using var probe = JsonDocument.Parse(designJson);
                if (probe.RootElement.ValueKind != JsonValueKind.Object)
                {
                    return false;
                }

                foreach (var property in probe.RootElement.EnumerateObject())
                {
                    if (string.Equals(property.Name, "SchemaVersion", StringComparison.OrdinalIgnoreCase))
                    {
                        return property.Value.ValueKind == JsonValueKind.String
                               && StructuralSystemSchema.Admits(property.Value.GetString());
                    }
                }
            }
            catch (JsonException)
            {
                return false;
            }

            return false;
        }
    }
}
