namespace RackCad.UI.VentanaRackCad
{
    /// <summary>
    /// I-95 (G7): a Selectivo that could not be recomposed when it was opened. The classic editor opens it with the reason and lets the user change
    /// any field until it draws; here it opens read only and «Corregir aquí» does the same. While there is no valid design a change that does not
    /// recompose stays written with its new reason (there is nothing to go back to), except in a linkable field, which keeps what it had. The first one that recomposes ends it: the editor is «Modificado» and only «Actualizar» writes the drawing. «Descartar» goes back to what was read.
    /// </summary>
    public sealed partial class SelectiveEditorViewModel
    {
        internal const string RepairingText = "Cambia el dato que lo impide. Hasta que el rack se recomponga no se puede actualizar ni insertar.";

        internal const string RepairedText = "El rack ya se recompone. Revísalo: el dibujo no cambia hasta «Actualizar».";

        private bool _repairing;

        /// <summary>«Corregir aquí»: the rack was read and could not be recomposed.</summary>
        public bool CanRepair => _loadError != null && !_repairing && !_writing;

        public void StartRepair()
        {
            if (!CanRepair) return;
            _repairing = true;
            Rebuild();
            Say(_loadError + " " + RepairingText, error: true);
            RaiseState();
        }

        // After a change that recomposed: true when it ended the repair.
        private bool EndRepair()
        {
            if (!_repairing || _editor.Design == null) return false;
            _repairing = false;
            _loadError = null;
            return true;
        }
    }
}
