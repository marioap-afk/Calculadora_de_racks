#nullable enable
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;

namespace RackCad.Application.Performance
{
    /// <summary>One definition the user chose to erase: its handle and the name it had when the analysis showed it.</summary>
    public sealed record DrawingLightenChoice(string Handle, string Name);

    /// <summary>What «Aligerar» did.</summary>
    public enum DrawingLightenOutcomeKind
    {
        /// <summary>The user closed the window or chose nothing: nothing was written.</summary>
        Cancelled,

        /// <summary>The drawing changed since the analysis, or a definition is no longer safe: nothing was written.</summary>
        Refused,

        /// <summary>Every chosen definition was erased, in one transaction that one «U» undoes.</summary>
        Written,

        /// <summary>AutoCAD failed while erasing: the transaction was discarded and nothing was written.</summary>
        Failed,
    }

    /// <summary>The result of «Aligerar», with the analysis before and, when something was written, after.</summary>
    public sealed record DrawingLightenOutcome(
        DrawingLightenOutcomeKind Kind,
        string Message,
        IReadOnlyList<string> ErasedNames,
        DrawingPerformanceReport? Before,
        DrawingPerformanceReport? After);

    /// <summary>
    /// The rules of «Aligerar» (I-82): all or nothing. The choice is checked again against a fresh analysis of the drawing, inside the
    /// transaction that erases; one definition that is no longer a candidate, or whose name changed, stops them all.
    /// </summary>
    public static class DrawingLightenRules
    {
        public const string NothingChosenText = "No se eligió ninguna definición: no se borró nada.";

        /// <summary>Why the choice cannot be erased now; null when every chosen definition is still a candidate with the same name.</summary>
        public static string? RefusalOf(IReadOnlyList<DrawingLightenChoice>? choices, DrawingPerformanceReport fresh)
        {
            if (fresh == null) throw new ArgumentNullException(nameof(fresh));
            if (choices == null || choices.Count == 0) return NothingChosenText;

            var candidates = fresh.Candidates.ToDictionary(c => c.Handle, StringComparer.OrdinalIgnoreCase);
            var reasons = fresh.Protected.ToDictionary(p => p.Block.Handle, p => p.Reason, StringComparer.OrdinalIgnoreCase);
            foreach (var choice in choices)
            {
                if (choice == null || string.IsNullOrWhiteSpace(choice.Handle)) return "Una de las definiciones elegidas no es válida: no se borró nada.";
                if (!candidates.TryGetValue(choice.Handle, out var now))
                {
                    var why = reasons.TryGetValue(choice.Handle, out var reason)
                        ? reason
                        : fresh.Facts.Blocks.Any(b => string.Equals(b.Handle, choice.Handle, StringComparison.OrdinalIgnoreCase))
                            ? "ahora se usa en el dibujo."
                            : "ya no está en el dibujo.";
                    return "«" + choice.Name + "» ya no se puede borrar: " + Lower(why) + " El dibujo cambió desde el análisis: no se borró nada. Vuelve a analizar.";
                }

                if (!string.Equals(now.Name, choice.Name, StringComparison.Ordinal))
                    return "«" + choice.Name + "» cambió de nombre a «" + now.Name + "» desde el análisis: no se borró nada. Vuelve a analizar.";
            }

            if (choices.Select(c => c.Handle).Distinct(StringComparer.OrdinalIgnoreCase).Count() != choices.Count)
                return "Una definición se eligió dos veces: no se borró nada.";
            return null;
        }

        /// <summary>The message of a written cleanup, with real counts of before and after.</summary>
        public static string WrittenText(DrawingPerformanceReport before, DrawingPerformanceReport after, int erased)
        {
            if (before == null) throw new ArgumentNullException(nameof(before));
            if (after == null) throw new ArgumentNullException(nameof(after));
            var c = CultureInfo.InvariantCulture;
            return (erased == 1 ? "Se borró 1 definición de bloque sin uso" : "Se borraron " + erased.ToString(c) + " definiciones de bloque sin uso")
                + ". Definiciones: " + before.Definitions.Count.ToString(c) + " → " + after.Definitions.Count.ToString(c)
                + "; contenido de las definiciones: " + before.DefinitionContent.ToString(c) + " → " + after.DefinitionContent.ToString(c) + " entidades"
                + ". Un solo U lo deshace. El archivo no se guardó: su tamaño cambia solo cuando tú lo guardes.";
        }

        /// <summary>The message of a written cleanup whose analysis afterwards failed: what was erased is said, without numbers of after.</summary>
        public static string WrittenWithoutAfterText(int erased)
            => (erased == 1 ? "Se borró 1 definición de bloque sin uso" : "Se borraron " + erased.ToString(CultureInfo.InvariantCulture) + " definiciones de bloque sin uso")
               + ", pero no se pudo volver a analizar el dibujo: pulsa «Analizar». Un solo U lo deshace. El archivo no se guardó.";

        private static string Lower(string text)
            => string.IsNullOrEmpty(text) ? text : char.ToLowerInvariant(text[0]) + text.Substring(1);
    }
}
