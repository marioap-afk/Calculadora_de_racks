#nullable enable
using System.Linq;
using RackCad.Application.VentanaRackCad;
using RackCad.Domain.RackFrames;
using RackCad.UI.VentanaRackCad;
using Xunit;

namespace RackCad.UI.Tests
{
    /// <summary>
    /// I-72 A-10 — what the editor of a Push Back says about its rear tope when the rack has structural cabeceras: the tope of
    /// that cabecera is a piece of its own that the catalog does not carry yet, so the rack draws none and counts none, and
    /// the window says it instead of «en todas las celdas» or «no lleva». The marks of the cells are kept.
    /// </summary>
    public class StructuralRearTopeUiTests
    {
        private const string Formed = nameof(FrameConstruction.Formed);
        private const string Structural = nameof(FrameConstruction.StructuralBolted);
        private const string Pending = "Topes posteriores: pendientes (el tope estructural aún no está en el catálogo)";

        private static void PickType(PushBackEditorViewModel vm, string type)
            => vm.HeaderChoices.Single(choice => choice.Key == "headerConstruction").SelectedValue = type;

        [Fact]
        public void TheEditorOfAStructuralPushBackSaysItsRearTopeIsPending()
        {
            StaTestRunner.Run(() =>
            {
                var draft = PushBackDraftEditor.CreateNew(UiSupport.LoadCatalogSafe());
                var vm = new PushBackEditorViewModel(draft, "PB", isNewRack: true);

                // A formed rack: what it always said.
                Assert.StartsWith("Tope posterior: en todas las celdas", vm.TopeSummary);
                Assert.StartsWith("En el extremo alto", vm.TopeNote);
                Assert.Contains(vm.ExtremeLines, line => line.StartsWith("Topes posteriores: ") && line.EndsWith("piezas"));
                Assert.True(vm.SelectionTope);

                PickType(vm, Structural);

                Assert.Equal(FrameConstruction.StructuralBolted, draft.State.HeaderConstruction);
                Assert.Equal("Tope posterior: pendiente. " + PushBackDraftEditor.TopePendingText, vm.TopeSummary);
                // The note says that only: where a tope goes and where it is not drawn is of a rack that has one (decisions §35).
                Assert.Equal(PushBackDraftEditor.TopePendingText + " La marca se conserva.", vm.TopeNote);
                Assert.Contains(Pending, vm.ExtremeLines);
                Assert.DoesNotContain(vm.ExtremeLines, line => line.StartsWith("Topes posteriores: ") && line != Pending);
                Assert.True(vm.SelectionTope);   // the mark of the cell is the intent of the user: it stays

                PickType(vm, Formed);

                Assert.Equal(FrameConstruction.Formed, draft.State.HeaderConstruction);
                Assert.StartsWith("Tope posterior: en todas las celdas", vm.TopeSummary);
                Assert.StartsWith("En el extremo alto", vm.TopeNote);
                Assert.DoesNotContain(Pending, vm.ExtremeLines);
                Assert.Contains(vm.ExtremeLines, line => line.StartsWith("Topes posteriores: ") && line.EndsWith("piezas"));
            });
        }
    }
}
