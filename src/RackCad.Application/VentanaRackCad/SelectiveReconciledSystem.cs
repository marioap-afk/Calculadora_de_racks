using RackCad.Application.Catalogs;
using RackCad.Application.Systems.Selective;
using RackCad.Domain.Systems.Selective;

namespace RackCad.Application.VentanaRackCad
{
    /// <summary>
    /// The system a write of a Selectivo draws (I-74, Proposal V5 §7.3): the drawing follows the RECONCILED effective design. When it
    /// differs from the edited design in a property of the catalogue of linked properties (a binding an editor does not declare, such as
    /// the post peralte for the classic editor), the system is derived again from the reconciled design with
    /// <see cref="SelectiveGeometryResolver"/>; when it does not, the system of the editor is drawn and nothing changes; when it cannot be
    /// derived, nothing is written. Shared by the two drawing halves of RACKEDITAR and by the plan of the window.
    /// </summary>
    public static class SelectiveReconciledSystem
    {
        /// <summary>
        /// The system to draw for <paramref name="reconciled"/>, given the design the editor produced (<paramref name="edited"/>) and
        /// the system it resolved (<paramref name="editorSystem"/>); null with <paramref name="error"/> when it cannot be derived.
        /// Not derived again yet: it answers the system of the editor.
        /// </summary>
        public static SelectiveRackSystem For(SelectivePalletDesign edited, SelectiveRackSystem editorSystem, SelectivePalletDesign reconciled,
            RackCatalog catalog, out string error)
        {
            error = null;
            return editorSystem;
        }
    }
}
