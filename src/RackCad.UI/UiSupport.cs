using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Windows.Controls;
using System.Windows.Media;
using RackCad.UI.Shell;
using RackCad.Application.Catalogs;
using RackCad.Application.Diagnostics;
using RackCad.Application.Formatting;

namespace RackCad.UI
{
    /// <summary>What was wrong with a load of the catalog: nothing, it could not be read, it was read and has no profiles or blocks, or it has
    /// blocks and no profiles (its lists of posts, celosías and largueros are empty all the same).</summary>
    internal enum CatalogLoadProblem
    {
        None,
        Unreadable,
        Empty,
        NoProfiles,
    }

    /// <summary>
    /// Small helpers shared by every window/view-model so they are not re-implemented per file:
    /// resilient catalog loading, culture-tolerant numeric parsing of user input, building the
    /// DisplayName/Id options the combos bind to, and the shared status-bar styling.
    /// </summary>
    internal static class UiSupport
    {
        // Shared status palette across the rack windows: red #B00020 error / green #2F855A ok. Frozen once
        // (SetStatus used to allocate a fresh SolidColorBrush per call in every window).
        private static readonly Brush StatusErrorBrush = FrozenBrush(Color.FromRgb(0xB0, 0x00, 0x20));
        private static readonly Brush StatusOkBrush = FrozenBrush(Color.FromRgb(0x2F, 0x85, 0x5A));

        /// <summary>The ONE status-bar styling (text + error/ok color) every window's SetStatus forwards to.</summary>
        public static void SetStatus(TextBlock target, string message, bool isError)
        {
            if (target == null) return;
            target.Text = message ?? string.Empty;
            target.Foreground = isError ? StatusErrorBrush : StatusOkBrush;
        }

        /// <summary>
        /// La misma banda de estado, pero con la escala de CUATRO severidades del contrato funcional (ADR-0029),
        /// resolviendo el color por la autoridad única que ya existía: los tokens <c>ShellStatus*Brush</c>, vía
        /// <see cref="EditorStatusPalette"/>.
        ///
        /// <para>La sobrecarga booleana se conserva porque para la mayoría de los mensajes la distinción real es
        /// error/ok y cambiarla movería el color de decenas de mensajes ya validados. Esta existe para el caso que
        /// el booleano no sabe expresar: un aviso NO bloqueante, que hoy se pinta de rojo y se lee como un fallo.
        /// No es una segunda paleta — es la del shell, que hasta ahora no tenía ningún consumidor productivo.</para>
        /// </summary>
        public static void SetStatus(TextBlock target, string message, EditorStatusSeverity severity)
        {
            if (target == null) return;
            target.Text = message ?? string.Empty;
            target.Foreground = EditorStatusPalette.For(severity);
        }

        /// <summary>A frozen (shareable, allocation-once) solid brush.</summary>
        public static Brush FrozenBrush(Color color)
        {
            var brush = new SolidColorBrush(color);
            brush.Freeze();
            return brush;
        }

        /// <summary>
        /// The ONE "guardar en la biblioteca de diseños" prompt (was copy-pasted per window): resolves the library
        /// folder (creating it best-effort), sanitizes <paramref name="preferredName"/> into a file name (falling back
        /// to <paramref name="fallbackName"/> when blank) and shows the standard <c>.rackcad.json</c> dialog.
        /// Returns the chosen path, or null when the user cancels.
        /// </summary>
        public static string PromptSaveToLibrary(System.Windows.Window owner, string preferredName, string fallbackName)
        {
            var libraryFolder = RackCad.Application.Settings.UserSettingsStore.ResolveDesignLibraryPath(
                RackCad.Application.Settings.UserSettingsStore.Load());
            try { System.IO.Directory.CreateDirectory(libraryFolder); } catch { /* best-effort default folder */ }

            var baseName = string.IsNullOrWhiteSpace(preferredName)
                ? fallbackName
                : string.Join("_", preferredName.Trim().Split(System.IO.Path.GetInvalidFileNameChars()));

            var dialog = new Microsoft.Win32.SaveFileDialog
            {
                Filter = "Proyecto RackCad (*.rackcad.json)|*.rackcad.json|JSON (*.json)|*.json",
                FileName = baseName + RackCad.Application.Persistence.RackProjectStore.FileExtension,
                InitialDirectory = libraryFolder
            };

            return dialog.ShowDialog(owner) == true ? dialog.FileName : null;
        }
        /// <summary>Loads the catalog, or an empty one if the files are missing/corrupt (UI keeps working).</summary>
        public static RackCatalog LoadCatalogSafe()
        {
            return LoadCatalogSafe(() =>
            {
                return JsonRackCatalogProvider.FromBaseDirectory().Load();
            });
        }

        // Problems already written to the log since the last correct load. The catalog is asked for on every opening, so
        // without this a broken folder would repeat the same entry without limit; a correct load clears it, so a problem
        // that comes back is logged again.
        private static readonly HashSet<string> ReportedCatalogProblems = new HashSet<string>(StringComparer.Ordinal);

        /// <summary>The load behind <see cref="LoadCatalogSafe()"/>, with the loader as a test seam. A failure and a catalog that
        /// loaded empty leave different entries in <see cref="RackLog"/> (log only, like the Plugin's own loader).</summary>
        internal static RackCatalog LoadCatalogSafe(Func<RackCatalog> load) => LoadCatalogSafe(load, out _);

        /// <summary>The same load, saying what was wrong with the catalog for who shows it.</summary>
        internal static RackCatalog LoadCatalogSafe(Func<RackCatalog> load, out CatalogLoadProblem problem)
        {
            problem = CatalogLoadProblem.None;
            RackCatalog catalog;
            try
            {
                catalog = load() ?? new RackCatalog();
            }
            catch (Exception ex)
            {
                problem = CatalogLoadProblem.Unreadable;
                if (IsNewCatalogProblem(ex.GetType().FullName + "|" + ex.Message + "|" + ex.GetBaseException().Message))
                {
                    RackLog.Exception("Carga del catalogo de producto en la interfaz", ex);
                }

                return new RackCatalog();
            }

            if (HasProfiles(catalog))
            {
                lock (ReportedCatalogProblems)
                {
                    ReportedCatalogProblems.Clear();
                }

                return catalog;
            }

            if (catalog.Blocks.Count > 0)
            {
                problem = CatalogLoadProblem.NoProfiles;
                if (IsNewCatalogProblem("no-profiles"))
                {
                    RackLog.Warning(
                        "Catalogo de producto en la interfaz",
                        "El catalogo se cargo con bloques pero sin perfiles: las listas de postes, celosias y largueros saldran vacias.");
                }

                return catalog;
            }

            problem = CatalogLoadProblem.Empty;
            if (IsNewCatalogProblem("empty"))
            {
                RackLog.Warning(
                    "Catalogo de producto en la interfaz",
                    "El catalogo se cargo vacio (sin perfiles ni bloques): las listas de los editores saldran vacias.");
            }

            return catalog;
        }

        private static bool IsNewCatalogProblem(string problem)
        {
            lock (ReportedCatalogProblems)
            {
                return ReportedCatalogProblems.Add(problem);
            }
        }

        /// <summary>With no profiles and no blocks the catalog is empty: the criterion of the Plugin's <c>RackCatalogLoader</c>, which the UI cannot
        /// reference. With blocks and no profiles the Plugin says nothing, and the lists of the editors are empty too.</summary>
        private static bool HasProfiles(RackCatalog catalog)
            => catalog.PostProfiles.Count > 0
                || catalog.TrussProfiles.Count > 0
                || catalog.BeamProfiles.Count > 0;

        /// <summary>Parses a user-typed measurement without allowing ambiguous thousands separators.</summary>
        public static bool TryNum(string text, out double value)
            => LocalizedNumberParser.TryDouble(text, out value);

        /// <summary>Parses an integer in either the current or invariant culture.</summary>
        public static bool TryInt(string text, out int value)
            => LocalizedNumberParser.TryInteger(text, out value);

        /// <summary>Parses an OPTIONAL positive number: empty/whitespace → null (auto); a valid &gt; 0 value → that value;
        /// anything else (non-numeric or &lt;= 0) → false, so the caller can report an error instead of silently defaulting.</summary>
        public static bool TryOptionalNum(string text, out double? value)
        {
            value = null;
            if (string.IsNullOrWhiteSpace(text))
            {
                return true;
            }

            if (TryNum(text, out var v) && v > 0.0)
            {
                value = v;
                return true;
            }

            return false;
        }

        /// <summary>Distinct, ordered DisplayName/Id options for a combo (skips blank ids).</summary>
        public static List<CatalogOption> ToOptions<T>(IEnumerable<T> entries) where T : CatalogEntryBase
        {
            return (entries ?? Enumerable.Empty<T>())
                .Where(entry => entry != null && !string.IsNullOrWhiteSpace(entry.Id))
                .GroupBy(entry => entry.Id.Trim(), StringComparer.OrdinalIgnoreCase)
                .Select(group => group.First())
                .OrderBy(entry => entry.Label, StringComparer.CurrentCultureIgnoreCase)
                .Select(entry => new CatalogOption(entry.Id.Trim(), entry.Label))
                .ToList();
        }
    }
}
