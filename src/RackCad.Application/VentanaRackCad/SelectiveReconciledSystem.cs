using System;
using RackCad.Application.Catalogs;
using RackCad.Application.Persistence;
using RackCad.Application.ProjectVariables;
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
        private const string CannotDerive = "No se pudo volver a calcular el rack con el valor vigente de sus propiedades vinculadas";
        private const string NothingWritten = " No se escribió nada.";

        /// <summary>
        /// The system to draw for <paramref name="reconciled"/>, given the design the editor produced (<paramref name="edited"/>) and
        /// the system it resolved (<paramref name="editorSystem"/>); null with <paramref name="error"/> when it cannot be derived.
        /// The comparison is exact, property by property of the catalogue. The derived system is resolved on a copy of the reconciled
        /// design (it owns its custom cabeceras, as the systems of both editors do) and keeps the name of the system of the editor.
        /// </summary>
        public static SelectiveRackSystem For(SelectivePalletDesign edited, SelectiveRackSystem editorSystem, SelectivePalletDesign reconciled,
            RackCatalog catalog, out string error)
        {
            error = null;
            if (reconciled == null)
            {
                error = CannotDerive + "." + NothingWritten;
                return null;
            }

            if (edited != null && !DiffersInALinkedProperty(edited, reconciled)) return editorSystem;

            if (catalog == null)
            {
                error = CannotDerive + ", porque no hay catálogo de productos." + NothingWritten;
                return null;
            }

            try
            {
                var store = new SelectivePalletDesignStore();
                var copy = store.Deserialize(store.Serialize(SelectivePalletDesignDocument.From(reconciled, null, null)))?.ToDomain();
                var system = copy == null ? null : new SelectiveGeometryResolver().Resolve(copy, catalog);
                if (system == null || system.Height <= 0.0)
                {
                    error = CannotDerive + " (revisa tarima/niveles)." + NothingWritten;
                    return null;
                }

                if (editorSystem != null) system.Name = editorSystem.Name;
                return system;
            }
            catch (Exception ex) when (ex is InvalidOperationException || ex is ArgumentException)
            {
                // RackOutputBlockedException (a mix of header types, I-72 A-8) is an InvalidOperationException.
                var reason = (ex.Message ?? string.Empty).Trim();
                error = CannotDerive + (reason.Length == 0 ? "." : ": " + (reason.EndsWith(".", StringComparison.Ordinal) ? reason : reason + ".")) + NothingWritten;
                return null;
            }
        }

        internal static SelectiveRackSystem For(SelectivePalletDesign edited, SelectiveRackSystem editorSystem, SelectivePalletDesign reconciled,
            out string error, SelectiveLinkedContext context)
            => For(edited, editorSystem, reconciled, context.Products, out error);

        private static bool DiffersInALinkedProperty(SelectivePalletDesign edited, SelectivePalletDesign reconciled)
        {
            foreach (var descriptor in SelectiveLinkedProperties.All.Ordered())
            {
                if (!SelectiveLinkedValues.Value(descriptor, edited, SelectiveLinkedContext.WithoutProducts)
                        .Equals(SelectiveLinkedValues.Value(descriptor, reconciled, SelectiveLinkedContext.WithoutProducts))) return true;
            }

            return false;
        }
    }
}
