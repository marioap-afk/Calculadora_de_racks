using System;
using RackCad.Application.Catalogs;

namespace RackCad.UI.VentanaRackCad
{
    /// <summary>
    /// The notice of the catalog in «Nuevo» (H04, partial): the editors of the window open with empty lists when the catalog of RackCad fails,
    /// so «Nuevo», where they start, says it before. It follows the notice of «Nuevo › Larguero», but never shows the text of the
    /// failure, which can carry a path of the user: the detail is in the log (<see cref="UiSupport.LoadCatalogSafe()"/>).
    /// </summary>
    public sealed partial class RackCadWindowViewModel
    {
        internal const string CatalogUnreadableText =
            "El catálogo de RackCad no se pudo leer: las listas de piezas de los editores pueden salir vacías. "
            + "Si un archivo del catálogo está abierto en Excel, ciérralo y vuelve a pulsar «Nuevo».";

        internal const string CatalogEmptyText =
            "El catálogo de RackCad está vacío, sin perfiles ni bloques: las listas de piezas de los editores saldrán vacías. "
            + "Revisa la instalación de RackCad y vuelve a pulsar «Nuevo».";

        private string _catalogNotice = string.Empty;

        /// <summary>The catalog the notice checks: the provider itself, which throws when it cannot read it; the tests give theirs.</summary>
        internal Func<RackCatalog> CatalogNoticeLoader { get; set; } = LoadRackCatalog;

        /// <summary>What is wrong with the catalog of RackCad; empty when it can be used.</summary>
        public string CatalogNotice => _catalogNotice;

        public bool HasCatalogNotice => _catalogNotice.Length > 0;

        // Every time «Nuevo» is asked for: the provider caches by the signature of the files, so a catalog with no changes is not read again.
        private void RefreshCatalogNotice()
        {
            UiSupport.LoadCatalogSafe(CatalogNoticeLoader, out var problem);
            var notice = problem switch
            {
                CatalogLoadProblem.Unreadable => CatalogUnreadableText,
                CatalogLoadProblem.Empty => CatalogEmptyText,
                _ => string.Empty,
            };
            if (notice == _catalogNotice) return;
            _catalogNotice = notice;
            OnPropertyChanged(nameof(CatalogNotice));
            OnPropertyChanged(nameof(HasCatalogNotice));
        }
    }
}
