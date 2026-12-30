namespace RackCad.UI.VentanaRackCad
{
    /// <summary>
    /// H04 (partial): what the pages of the RackCad window say when the catalog of RackCad cannot fill their lists. One text for each cause, and the
    /// gesture of each page to try again. The text of the failure is never shown, because it can carry a path of the user: it is in the log
    /// (<see cref="UiSupport.LoadCatalogSafe()"/>).
    /// </summary>
    internal static class CatalogNotices
    {
        /// <param name="problem">What was wrong with the catalog.</param>
        /// <param name="tryAgain">The gesture of the page that reads it again, after «y »: «vuelve a pulsar «Nuevo»».</param>
        /// <returns>The notice; empty when the catalog can be used.</returns>
        public static string Of(CatalogLoadProblem problem, string tryAgain) => problem switch
        {
            CatalogLoadProblem.Unreadable =>
                "El catálogo de RackCad no se pudo leer: las listas de piezas de los editores pueden salir vacías. "
                + "Si un archivo del catálogo está abierto en Excel, ciérralo y " + tryAgain + ".",
            CatalogLoadProblem.Empty =>
                "El catálogo de RackCad está vacío, sin perfiles ni bloques: las listas de piezas de los editores saldrán vacías. "
                + "Revisa la instalación de RackCad y " + tryAgain + ".",
            CatalogLoadProblem.NoProfiles =>
                "El catálogo de RackCad no tiene perfiles: las listas de postes, celosías y largueros saldrán vacías. "
                + "Revisa la instalación de RackCad y " + tryAgain + ".",
            _ => string.Empty,
        };
    }
}
