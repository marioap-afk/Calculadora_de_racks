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
            string name = null, IReadOnlyDictionary<PropertyId, string> variableNames = null, bool copy = true)
        {
            if (design == null || !CanEdit) return false;
            if (!_editor.LoadFrom(design, states ?? _confirmation?.LinkedPropertyStates, name ?? _editor.Name, variableNames ?? _confirmation?.LinkedVariableNames)) return false; // I-74: its states

            _isCopy = copy; // T6 ui (correction 1 of the review): a copy of «Duplicar»; «Volver a abrir» passes what the draft was
            UpdateDirty();
            Rebuild();
            return true;
        }

        /// <summary>«Volver a abrir» makes sense for this draft (I-74 Lote 03): it was offered, and the rack is not in the drawing (CD-L03-91).</summary>
        public bool OffersReopen => _offersReopen && _isNewRack;

        private bool _offersReopen;

        /// <summary>Offers «Volver a abrir» until the draft is opened again or inserted.</summary>
        internal void OfferReopen()
        {
            _offersReopen = true;
            OnPropertyChanged(nameof(OffersReopen));
        }

        // What a new rack says of a variable its read did not bring (CD-L03-65), and its way out; null in a rack of the drawing.
        private string UnknownVariableText()
        {
            if (!_isNewRack) return null;
            OfferReopen();
            return "No está entre las variables que había al abrir este borrador. Si la acabas de crear, pulsa Esc y después «Volver a abrir». Si no, elige una de la lista.";
        }

        /// <summary>What a new rack says of a name of the condition of a yes/no that is not of one of its variables.</summary>
        internal const string UnknownYesNoText = "No es una de las variables que había al abrir este borrador. Si la acabas de crear, pulsa Esc y después «Volver a abrir». Si no, elige una Sí/No de la lista.";

        // The same for a yes/no (I-74 Lote 06): its list has only the variables Sí/No, though its condition may name a length (Lote 22).
        private string UnknownYesNoVariableText()
        {
            if (!_isNewRack) return null;
            OfferReopen();
            return UnknownYesNoText;
        }

        /// <summary>Why «Volver a abrir» has to wait; null when it can.</summary>
        internal string ReopenBlockedText()
        {
            if (CabeceraPending) return "Aplica al borrador los cambios de la cabecera que tienes abierta, o ciérrala sin ellos, antes de volver a abrir.";
            // I-77 (M5 of its review): a wrong item is not a reason, because what is wrong may be that the variables could not be read.
            var blocked = DesignBlockedText;
            if (blocked.Length == 0 && _isNewRack && PropertiesBlockUpdate) blocked = PropertiesTab.BlockedText;
            return blocked.Length == 0 ? null : blocked;
        }

        /// <summary>AutoCAD did not write the draft: the reason.</summary>
        internal void WriteRefused(RackDesignWritten written)
        {
            if (written.StaleDraft) OfferReopen();
            Say(written.Message, error: true);
        }

        // T6 ui: a copy of «Duplicar»: its «Descartar» goes back to how its original opened, and its texts say so.
        private bool _isCopy;
        internal bool IsCopy => _isCopy;
    }
}
