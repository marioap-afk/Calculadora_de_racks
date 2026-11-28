using AcApplication = Autodesk.AutoCAD.ApplicationServices.Application;

namespace RackCad.Plugin
{
    /// <summary>
    /// ADR-0052 / I-70: the classic (modal) editors are Legacy and the RackCad window is the supported editor. This helper writes ONE
    /// non-blocking line to the command line, at the moment a command is about to open a classic surface (the classic menu, the
    /// classic editors and the doors that lead to them). It is the same kind of advisory as <see cref="RackUnitsGuard"/>: it never
    /// opens a window or a dialog, never redirects to the RackCad window, never changes what the command does, and never throws.
    /// It is called only from the branches that really open a classic window; the supported RackCad window never calls it.
    /// </summary>
    internal static class RackLegacyEditorAdvisory
    {
        // Sin acentos: mensaje de linea de comandos (evita mojibake en consolas no-Unicode), como el resto del Plugin.
        internal const string Message =
            "RackCad: este editor es Legacy (sin funciones nuevas ni arreglos). La edicion soportada esta en la ventana RACKCAD.";

        /// <summary>Writes the advisory once to the command line of the active document. A missing document writes nothing.</summary>
        internal static void Write()
        {
            try
            {
                AcApplication.DocumentManager.MdiActiveDocument?.Editor.WriteMessage("\n" + Message);
            }
            catch (System.Exception)
            {
                // An advisory must never stop the command it precedes.
            }
        }
    }
}
