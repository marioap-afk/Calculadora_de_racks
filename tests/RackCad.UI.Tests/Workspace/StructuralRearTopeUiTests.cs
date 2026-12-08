#nullable enable
using System.Linq;
using RackCad.Application.Systems.PushBack;
using RackCad.Application.VentanaRackCad;
using RackCad.Domain.RackFrames;
using RackCad.Domain.Systems.PushBack;
using RackCad.UI.VentanaRackCad;
using Xunit;

namespace RackCad.UI.Tests
{
    /// <summary>
    /// What the editor of a Push Back says about its rear tope when the rack has structural cabeceras.
    /// <para>
    /// I-72 A-10 drew and counted none, and the window said it was pending. A-16 (Owner 2026-12-08: «Funciona bien, falta agregarlo
    /// al pushback»): a side with no type takes the poste tope, which goes on a CPS post, and the window says what a formed rack says.
    /// «Tipo de tope» offers only the pieces that go on that post. A larguero tope chosen by hand is kept, draws nothing, and the
    /// window says why. The marks of the cells are kept.
    /// </para>
    /// </summary>
    public class StructuralRearTopeUiTests
    {
        private const string Formed = nameof(FrameConstruction.Formed);
        private const string Structural = nameof(FrameConstruction.StructuralBolted);
        private const string Larguero = PushBackRearTopeBuilder.TopePieceId;
        private const string Poste = "POSTE_3_1_5_8_TOPE";

        private static void PickType(PushBackEditorViewModel vm, string type)
            => vm.HeaderChoices.Single(choice => choice.Key == "headerConstruction").SelectedValue = type;

        private static SelectiveChoiceItem TopeType(PushBackEditorViewModel vm) => vm.TopeChoices.Single(choice => choice.Key == "topeTypeA");

        private static string[] Offered(PushBackEditorViewModel vm) => TopeType(vm).Options.Select(option => option.Value).ToArray();

        private static bool CountsPieces(string line) => line.StartsWith("Topes posteriores: ") && line.EndsWith("piezas");

        [Fact]
        public void TheEditorOfAStructuralPushBackOffersThePosteTopeAndSaysWhyALargueroTopeIsNotDrawn()
        {
            StaTestRunner.Run(() =>
            {
                var draft = PushBackDraftEditor.CreateNew(UiSupport.LoadCatalogSafe());
                var vm = new PushBackEditorViewModel(draft, "PB", isNewRack: true);

                // A formed rack: what it always said, and every variant offered.
                Assert.StartsWith("Tope posterior: en todas las celdas", vm.TopeSummary);
                Assert.StartsWith("En el extremo alto", vm.TopeNote);
                Assert.Contains(vm.ExtremeLines, CountsPieces);
                Assert.Contains(Larguero, Offered(vm));
                Assert.Contains(Poste, Offered(vm));
                Assert.Equal(Larguero, TopeType(vm).SelectedValue);
                Assert.True(vm.SelectionTope);

                PickType(vm, Structural);

                // Structural cabeceras with no type: the poste tope, drawn and counted like the formed one.
                Assert.Equal(FrameConstruction.StructuralBolted, draft.State.HeaderConstruction);
                Assert.StartsWith("Tope posterior: en todas las celdas", vm.TopeSummary);
                Assert.StartsWith("En el extremo alto", vm.TopeNote);
                Assert.Contains(vm.ExtremeLines, CountsPieces);
                Assert.DoesNotContain(Larguero, Offered(vm));
                Assert.Contains(Poste, Offered(vm));
                Assert.Contains(PushBackRearTopeConfig.NonePieceId, Offered(vm));
                Assert.Equal(Poste, TopeType(vm).SelectedValue);

                // A side that keeps the larguero tope (a rack saved with it): kept, nothing drawn, and the window says why.
                TopeType(vm).SelectedValue = Larguero;

                Assert.Equal(Larguero, draft.Side(PushBackSide.A).RearTopePieceId);
                var notice = draft.TopePendingNotice;
                Assert.StartsWith("La variante «", notice);
                Assert.Equal("Tope posterior: en ninguna celda. " + notice, vm.TopeSummary);
                // The note says that only: where a tope goes and where it is not drawn is of a rack that draws one (decisions §35).
                Assert.Equal(notice + " La marca se conserva.", vm.TopeNote);
                Assert.Contains("Topes posteriores: no lleva", vm.ExtremeLines);
                Assert.True(vm.SelectionTope);   // the mark of the cell is the intent of the user: it stays

                PickType(vm, Formed);

                // Back to formed cabeceras: the larguero tope goes on the omega post again.
                Assert.Equal(FrameConstruction.Formed, draft.State.HeaderConstruction);
                Assert.StartsWith("Tope posterior: en todas las celdas", vm.TopeSummary);
                Assert.StartsWith("En el extremo alto", vm.TopeNote);
                Assert.Contains(vm.ExtremeLines, CountsPieces);
                Assert.Contains(Larguero, Offered(vm));
            });
        }
    }
}
