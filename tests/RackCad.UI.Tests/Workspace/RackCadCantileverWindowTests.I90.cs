#nullable enable
using System.Linq;
using RackCad.Application.Systems.Shared;
using RackCad.Application.Views.Placement;
using RackCad.Domain.Systems.Shared;
using RackCad.UI.VentanaRackCad;
using Xunit;

namespace RackCad.UI.Tests
{
    /// <summary>
    /// I-90 (V11): «Colocación» through the door of Cantilever, for a line of the drawing and for a new one. The new line is filled with the
    /// essentials first (its defaults do not resolve: CT-05), so it is not in the common theory of I90PlacementPanelTests.
    /// </summary>
    public partial class RackCadCantileverWindowTests
    {
        [Theory]
        [InlineData(false)]
        [InlineData(true)]
        public void InsertViewOfALineOfTheDrawingCarriesThePlacementOfThePanel(bool automatic)
        {
            var rig = new Rig();
            var editor = rig.OpenEditor();
            editor.InsertView();
            var panel = editor.InsertPanel!;
            panel.Mark(RackViewAddress.Station(0), RackViewAddress.Station(2));
            Assert.True(panel.IsManualPlacement);
            panel.IsAutomaticPlacement = automatic;
            panel.Insert();

            var write = Assert.Single(rig.Door.CantileverWrites);
            Assert.False(write.NewRack);
            Assert.Equal(new[] { RackViewAddress.Station(0), RackViewAddress.Station(2) }, write.InsertViews!.ToArray());
            Assert.Equal(automatic ? RackViewPlacementMode.Automatic : RackViewPlacementMode.Manual, write.Placement);
        }

        [Theory]
        [InlineData(false)]
        [InlineData(true)]
        public void ANewLineCarriesThePlacementOfThePanelInItsRequestOfANewRack(bool automatic)
        {
            var rig = new Rig();
            rig.Window.StartNewCantilever();
            var editor = Assert.IsType<CantileverEditorViewModel>(rig.Window.NewCantileverEditor);
            FillEssentials(editor);
            editor.InsertView();
            var panel = editor.InsertPanel!;
            panel.Mark(RackViewAddress.Whole(DimensionViewKind.Frontal), RackViewAddress.Station(0));
            panel.IsAutomaticPlacement = automatic;
            Assert.True(panel.Insert(), panel.Reason);

            var write = Assert.Single(rig.Door.CantileverWrites);
            Assert.True(write.NewRack);
            Assert.Equal(new[] { RackViewAddress.Whole(DimensionViewKind.Frontal), RackViewAddress.Station(0) }, write.InsertViews!.ToArray());
            Assert.Equal(automatic ? RackViewPlacementMode.Automatic : RackViewPlacementMode.Manual, write.Placement);
        }
    }
}
