#nullable enable
using System.Linq;
using RackCad.UI.VentanaRackCad;
using Xunit;

namespace RackCad.UI.Tests
{
    /// <summary>
    /// I-73 (A-1), the guard of the Architect (AR-29): the fields of the inspector are merged by parts only in the tope of the Selectivo. In
    /// the Push Back, «Rack de dos sentidos» adds the fields of the side B and the label of a field that stays changes («Ubicación general» →
    /// «Ubicación general · lado A»): the inspector shows the label of now, not the one of before.
    /// </summary>
    public partial class RackCadPushBackEditorTests
    {
        [Fact]
        public void TheBootsOfAPushBackShowTheLabelOfTheSideWhenTheRackGoesTwoWayAndBack()
        {
            var editor = NewDraft(new Rig());
            var panel = editor.SafetyPanel;
            panel.Pick("BOTA");
            Assert.Equal("Ubicación general", ListOf(panel.Inspector, "generalA").Label);
            Assert.DoesNotContain(panel.Inspector.Fields.OfType<SelectiveChoiceItem>(), f => f.Key == "generalB");

            editor.TwoWay = true;
            Assert.True(editor.TwoWay);
            Assert.Equal("Ubicación general · lado A", ListOf(panel.Inspector, "generalA").Label);
            Assert.Equal("Ubicación general · lado B", ListOf(panel.Inspector, "generalB").Label);

            editor.TwoWay = false;
            Assert.False(editor.TwoWay);
            Assert.Equal("Ubicación general", ListOf(panel.Inspector, "generalA").Label);
            Assert.DoesNotContain(panel.Inspector.Fields.OfType<SelectiveChoiceItem>(), f => f.Key == "generalB");
        }
    }
}
