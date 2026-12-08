#nullable enable
using System.Linq;
using RackCad.Application.Systems.Selective;
using RackCad.Domain.RackFrames;
using RackCad.UI.VentanaRackCad;
using Xunit;
using static RackCad.UI.Tests.SelectiveWindowFixtures;

namespace RackCad.UI.Tests
{
    /// <summary>
    /// I-72 A-7: the larguero of a structural rack, as the window shows it. The proposal of the draft is seen in the
    /// inspector of the cell, and a larguero that does not bolt turns off «Actualizar» with the reason the drawing would give.
    /// I-72 A-8: a rack has ONE cabecera type, and the window does not change it while a post holds a custom cabecera.
    /// </summary>
    public class SelectiveStructuralBeamUiTests
    {
        private const string Infinite = "LARGUERO_ESCALON_INFINITO";

        private static SelectiveChoiceItem Type(SelectiveEditorViewModel vm)
            => vm.EssentialGroups.Single(group => group.Title == "Estructura").Fields.OfType<SelectiveChoiceItem>()
                .Single(item => item.Key == "headerConstruction");

        private static string? Beam(SelectiveEditorViewModel vm) => Choice(vm.CellFields, "cBeam").SelectedValue;

        [Fact]
        public void TheStructuralTypeShowsTheRoundLargueroInTheInspectorAndTheRackCanBeUpdated()
        {
            var updates = 0;
            var vm = SelectiveEditor(update: _ => updates++);
            vm.ClickCell(0, 1, control: false, shift: false);
            Assert.Equal(BeamId, Beam(vm));

            Type(vm).SelectedValue = nameof(FrameConstruction.StructuralBolted);

            Assert.True(string.IsNullOrEmpty(Type(vm).Error), Type(vm).Error);
            Assert.Equal(SelectiveStructuralBeams.DefaultBeamId, Beam(vm));
            Assert.True(vm.CanUpdate, vm.UpdateBlockedText);
            vm.RequestWrite();
            Assert.Equal(1, updates);
        }

        [Fact]
        public void TheTypeOfARackDoesNotChangeWhileAPostHoldsACustomCabecera()
        {
            var vm = SelectiveEditor();
            vm.EditCabecera(0, 0);
            var cabecera = vm.EmbeddedCabecera!;
            Assert.DoesNotContain(cabecera.Essentials.OfType<SelectiveChoiceItem>(), item => item.Key == "tipo");
            Choice(cabecera.PanelFields, "pArr").SelectedValue = BracingPattern.XBracing.ToString();
            cabecera.Apply();
            Assert.True(vm.Draft.HasCustomCabecera(0, 0), vm.Message);

            Type(vm).SelectedValue = nameof(FrameConstruction.StructuralBolted);

            // The refused change goes back whole, and the editor says what to do.
            Assert.Contains("Un rack usa un solo tipo de cabecera", vm.Message);
            Assert.Contains("Devuélvelas a la calculada", vm.Message);
            Assert.Equal(nameof(FrameConstruction.Formed), Type(vm).SelectedValue);
            Assert.Equal(FrameConstruction.Formed, vm.Draft.HeaderConstruction);
            Assert.True(vm.Draft.HasCustomCabecera(0, 0));
            Assert.True(vm.CanUpdate, vm.UpdateBlockedText);

            // «Volver a la calculada» opens the way, and the cabecera of a post of the structural rack opens as structural.
            vm.ResetCabecera(0, 0);
            Type(vm).SelectedValue = nameof(FrameConstruction.StructuralBolted);
            Assert.Equal(FrameConstruction.StructuralBolted, vm.Draft.HeaderConstruction);
            vm.EditCabecera(0, 0);
            Assert.True(vm.HasEmbeddedCabecera, vm.Message);
            Assert.DoesNotContain(vm.EmbeddedCabecera!.Essentials.OfType<SelectiveChoiceItem>(), item => item.Key == "tipo");
        }

        [Fact]
        public void ALargueroThatDoesNotBoltTurnsOffUpdateWithItsReasonAndFormedGivesTheDefaultBack()
        {
            var updates = 0;
            var vm = SelectiveEditor(update: _ => updates++);
            Type(vm).SelectedValue = nameof(FrameConstruction.StructuralBolted);
            vm.ClickCell(0, 1, control: false, shift: false);

            Choice(vm.CellFields, "cBeam").SelectedValue = Infinite;

            Assert.Equal(Infinite, Beam(vm));
            Assert.False(vm.CanUpdate);
            Assert.StartsWith("Frente 1: el larguero", vm.UpdateBlockedText);
            Assert.Contains("no conecta con el poste estructural", vm.UpdateBlockedText);
            vm.RequestWrite();
            Assert.Equal(0, updates);

            Type(vm).SelectedValue = nameof(FrameConstruction.Formed);

            // What was chosen by hand stays; what the type had proposed goes back to the default of the formed front.
            vm.ClickCell(0, 1, control: false, shift: false);
            Assert.Equal(Infinite, Beam(vm));
            vm.ClickCell(0, 2, control: false, shift: false);
            Assert.Equal(BeamId, Beam(vm));
            Assert.True(vm.CanUpdate, vm.UpdateBlockedText);
        }
    }
}
