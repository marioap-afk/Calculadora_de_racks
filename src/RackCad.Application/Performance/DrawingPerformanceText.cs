#nullable enable
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;

namespace RackCad.Application.Performance
{
    /// <summary>
    /// The text of an analysis (I-82), the same on the command line and in the page «Rendimiento» of the RackCad window. Real counts only:
    /// it never estimates how much smaller the file would be, because the size changes only when the user saves.
    /// </summary>
    public static class DrawingPerformanceText
    {
        /// <summary>What «Analizar» and «Aligerar» never do, said every time.</summary>
        public static IReadOnlyList<string> Limits { get; } = new[]
        {
            "Analizar solo lee: no cambia el dibujo ni lo guarda.",
            "Aligerar borra solo definiciones de bloque sin uso que elijas, con un solo U para deshacerlo, y no guarda el dibujo.",
            "No borra capas, tipos de línea, estilos, RegApps, diccionarios ni geometría; no ejecuta PURGE, AUDIT ni OVERKILL; no toca referencias externas.",
            "Las capas, los tipos de línea y los estilos sin uso solo se cuentan: borrarlos queda fuera de esta versión.",
            "Un nombre se busca en los datos de RackCad del dibujo; si otra aplicación o una rutina usa un bloque por su nombre sin insertarlo, RackCad no lo sabe: revisa la lista antes de confirmar.",
        };

        public static string Bytes(long bytes)
        {
            var c = CultureInfo.InvariantCulture;
            if (bytes < 1024) return bytes.ToString(c) + " B";
            if (bytes < 1024L * 1024L) return (bytes / 1024.0).ToString("0.0", c) + " KB";
            return (bytes / (1024.0 * 1024.0)).ToString("0.00", c) + " MB";
        }

        /// <summary>The state of the file: saved size, or that it was never saved; and whether it has changes not saved.</summary>
        public static string FileLine(DrawingFileFact file)
        {
            if (file == null) throw new ArgumentNullException(nameof(file));
            var saved = file.SavedBytes.HasValue
                ? "Archivo guardado: " + Bytes(file.SavedBytes.Value) + " en el disco"
                : "El dibujo no se ha guardado nunca: no hay tamaño de archivo";
            var changes = file.HasUnsavedChanges ? "; tiene cambios sin guardar, que ese tamaño no cuenta" : "; sin cambios sin guardar";
            var readOnly = file.IsReadOnly ? "; abierto como solo lectura" : string.Empty;
            return saved + changes + readOnly + ".";
        }

        public static IReadOnlyList<string> Lines(DrawingPerformanceReport report)
        {
            if (report == null) throw new ArgumentNullException(nameof(report));
            var c = CultureInfo.InvariantCulture;
            var f = report.Facts;
            var lines = new List<string>
            {
                "Dibujo: " + f.File.DrawingName + " (analizado a las " + f.ReadAt.ToString("HH:mm:ss", c) + ").",
                FileLine(f.File),
            };

            foreach (var space in f.Spaces)
            {
                lines.Add((space.IsModel ? "Espacio modelo" : "Presentación «" + space.Name + "»") + ": " + space.EntityCount.ToString(c)
                    + " entidades, de ellas " + space.BlockReferenceCount.ToString(c) + " referencias de bloque.");
            }

            var defs = report.Definitions;
            var nested = defs.Sum(d => d.NestedReferenceCount);
            lines.Add("Definiciones de bloque: " + defs.Count.ToString(c) + ", con " + report.DefinitionContent.ToString(c)
                + " entidades dentro (cada definición contada una vez, aunque tenga muchas referencias), de ellas " + nested.ToString(c)
                + " referencias anidadas.");
            lines.Add("  Anónimas: " + defs.Count(d => d.IsAnonymous).ToString(c)
                + "; dinámicas: " + defs.Count(d => d.IsDynamic).ToString(c)
                + "; referencias externas: " + defs.Count(d => d.IsXref || d.IsDependent).ToString(c)
                + "; con datos: " + defs.Count(d => d.HasExtensionDictionary || d.HasXData).ToString(c)
                + "; con atributos: " + defs.Count(d => d.HasAttributeDefinitions).ToString(c) + ".");
            lines.Add("Sin uso (lo que PURGE listaría): " + report.UnusedCount.ToString(c) + ". De ellas, se pueden borrar sin duda: "
                + report.Candidates.Count.ToString(c) + " (" + report.CandidateContent.ToString(c) + " entidades dentro); se protegen: "
                + report.Protected.Count.ToString(c) + ".");

            foreach (var group in report.Protected.GroupBy(p => p.Reason).OrderByDescending(g => g.Count()))
                lines.Add("  Protegidas, " + group.Count().ToString(c) + ": " + group.Key);

            if (f.LibraryState != LibraryNamesState.Known)
                lines.Add(f.LibraryState == LibraryNamesState.CatalogUnknown ? DrawingPerformanceAnalyzer.CatalogUnknownReason : DrawingPerformanceAnalyzer.LibraryUnreadableReason);

            foreach (var table in f.Tables)
                lines.Add(table.Label + ": " + table.Total.ToString(c) + ", sin uso " + table.Unused.ToString(c) + " (solo diagnóstico).");

            return lines;
        }
    }
}
