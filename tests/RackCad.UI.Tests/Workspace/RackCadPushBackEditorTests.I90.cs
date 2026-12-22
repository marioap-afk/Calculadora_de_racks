#nullable enable
using RackCad.Application.Systems.Shared;
using RackCad.Application.Views.Placement;
using RackCad.Domain.Systems.Shared;
using Xunit;

namespace RackCad.UI.Tests
{
    /// <summary>I-90 (V11): «Colocación» on «Insertar vista…» of a rack of the drawing (not a new one), through the door of Push Back.</summary>
    public partial class RackCadPushBackEditorTests
    {
        [Fact]
        public void InsertViewOfARackOfTheDrawingCarriesTheAutomaticPlacementAndManualByDefault()
        {
            var rig = new Rig();
            var editor = rig.OpenEditor();
            editor.InsertView();
            var panel = editor.InsertPanel!;
            panel.Mark(RackViewAddress.Post(0), RackViewAddress.Whole(DimensionViewKind.Planta));
            Assert.True(panel.IsManualPlacement);
            panel.IsAutomaticPlacement = true;
            panel.Insert();

            var write = Assert.Single(rig.Door.Writes);
            Assert.False(write.NewRack);
            Assert.Equal(new[] { RackViewAddress.Post(0), RackViewAddress.Whole(DimensionViewKind.Planta) }, write.InsertViews);
            Assert.Equal(RackViewPlacementMode.Automatic, write.Placement);

            var other = new Rig();
            var manual = other.OpenEditor();
            manual.InsertView();
            manual.InsertPanel!.Mark(RackViewAddress.Post(0), RackViewAddress.Whole(DimensionViewKind.Planta));
            manual.InsertPanel!.Insert();
            Assert.Equal(RackViewPlacementMode.Manual, Assert.Single(other.Door.Writes).Placement);
        }
    }
}
