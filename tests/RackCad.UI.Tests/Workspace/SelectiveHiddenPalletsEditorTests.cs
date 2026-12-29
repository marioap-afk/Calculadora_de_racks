#nullable enable
using System.Linq;
using RackCad.UI.VentanaRackCad;
using Xunit;
using static RackCad.UI.Tests.SelectiveWindowFixtures;

namespace RackCad.UI.Tests
{
    /// <summary>ID2: «Dibujar tarimas» of the chosen cells, in the group of the pallet of the inspector; the matrix says which ones are left free.</summary>
    public sealed class SelectiveHiddenPalletsEditorTests
    {
        [Fact]
        public void TheFirstPositionOfAFrontIsLeftFreeAndTheMatrixSaysSo()
        {
            var editor = SelectiveEditor();
            editor.DrawPallets = true;
            editor.ClickCell(1, 0, control: false, shift: false); // F2 · N1
            var choice = Choice(editor.PalletFields, "cDrawPallets");
            Assert.Equal((SelectiveEditorViewModel.PalletsDrawnValue, SelectiveEditorViewModel.PalletsDrawnHint), (choice.SelectedValue, choice.Hint));

            choice.SelectedValue = SelectiveEditorViewModel.PalletsHiddenValue;

            Assert.Equal(string.Empty, choice.Error);
            var hidden = editor.Draft.Design!.Bays.SelectMany((bay, f) => bay.Levels.Select((cell, l) => (f, l, cell.HidePallets))).Where(c => c.HidePallets);
            Assert.Equal(new[] { (1, 0, true) }, hidden);
            var marked = editor.Rows.SelectMany(r => r.Cells).Single(c => c.FrontIndex == 1 && c.LevelIndex == 0);
            Assert.Contains("sin tarima", marked.Detail);
            Assert.True(editor.IsDirty);

            editor.ClickCell(0, 0, control: true, shift: false); // and F1 · N1, which has them
            Assert.Null(Choice(editor.PalletFields, "cDrawPallets").SelectedValue);

            editor.DrawPallets = false;
            editor.ClickCell(1, 0, control: false, shift: false);
            Assert.Equal(SelectiveEditorViewModel.PalletsOffHint, Choice(editor.PalletFields, "cDrawPallets").Hint);
        }
    }
}
