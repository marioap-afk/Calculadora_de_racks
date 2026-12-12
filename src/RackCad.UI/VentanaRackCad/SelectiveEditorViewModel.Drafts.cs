using System.Collections.Generic;
using RackCad.Application.ProjectVariables;
using RackCad.Application.VentanaRackCad;
using RackCad.Domain.Systems.Selective;

namespace RackCad.UI.VentanaRackCad
{
    /// <summary>
    /// What the drafts of «Nuevo» (cuarta tanda, part «new») need from the editor of a Selectivo, in a file of their own. «Duplicar»
    /// (point 1 of the review of the part): the copy keeps the base of «Modificado» of its original, so a copy of a draft with changes is
    /// born «Modificado» and its work is protected like any other (the veto of the close, the prune, the question of «Descartar el
    /// borrador» and of «Cerrar el editor»). The window opens the copy over the base of the original and then hands it the copied design
    /// as an edit.
    /// </summary>
    public sealed partial class SelectiveEditorViewModel
    {
        /// <summary>The base of «Modificado» and of «Descartar»: the design (its document JSON) this editor compares with; null before a valid one.</summary>
        internal string BaselineDesignJson => _baselineJson;

        /// <summary>
        /// The draft takes <paramref name="design"/> as an edit over its base: the same load as «Descartar», without taking a new base,
        /// so the editor is «Modificado» exactly when the design differs from its base. False when the design does not recompose: the
        /// draft is then left without a valid design, and the window drops this editor (it is not registered yet). The rest is of the copy.
        /// </summary>
        internal bool TakeDesignAsEdit(SelectivePalletDesign design, IReadOnlyDictionary<PropertyId, LinkedPropertyEditState> states = null,
            string name = null, IReadOnlyDictionary<PropertyId, string> variableNames = null)
        {
            if (design == null || !CanEdit) return false;
            if (!_editor.LoadFrom(design, _confirmation?.LinkedPropertyStates, _editor.Name, _confirmation?.LinkedVariableNames)) return false; // I-74: its states

            _isCopy = true; // T6 ui (correction 1 of the review): only a copy of «Duplicar» takes a design as an edit
            UpdateDirty();
            Rebuild();
            return true;
        }

        /// <summary>«Volver a abrir» makes sense for this draft (I-74 Lote 03).</summary>
        public bool OffersReopen => false;

        /// <summary>Offers «Volver a abrir» until the draft is opened again or inserted.</summary>
        internal void OfferReopen() { }

        /// <summary>Why «Volver a abrir» has to wait; null when it can.</summary>
        internal string ReopenBlockedText() => null;

        /// <summary>AutoCAD did not write the draft: the reason.</summary>
        internal void WriteRefused(RackDesignWritten written) => Say(written.Message, error: true);

        // T6 ui: a copy of «Duplicar»: its «Descartar» goes back to how its original opened, and its texts say so.
        private bool _isCopy;
    }
}
