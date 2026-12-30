#nullable enable
using System.Linq;
using RackCad.Application.Persistence;
using RackCad.Application.VentanaRackCad;
using RackCad.Domain.RackFrames;
using RackCad.UI.VentanaRackCad;
using Xunit;
using static RackCad.UI.Tests.SelectiveWindowFixtures;

namespace RackCad.UI.Tests
{
    /// <summary>
    /// I-95: the cabeceras of a Push Back by module and line in the window: one is edited, copied to others and put back to the calculated one,
    /// and the derived post has a height of its own in a line. The rest of the rack does not change, and it survives the JSON of the drawing.
    /// </summary>
    public class PushBackCabecerasTests
    {
        private static PushBackEditorViewModel Editor()
        {
            var json = PushBackDraftEditor.CreateNew(UiSupport.LoadCatalogSafe()).DesignJson();
            return new PushBackEditorViewModel(Read(json), "PB-1", _ => { });
        }

        private static PushBackDraftEditor Read(string json)
        {
            var draft = new PushBackDraftEditor(UiSupport.LoadCatalogSafe());
            Assert.True(draft.LoadFrom(new RackProjectStore().Deserialize(json)!.PushBackDesign, "PB 1"), draft.LastError);
            return draft;
        }

        private static void Choose(PushBackEditorViewModel vm, PushBackCabeceraAt at)
        {
            Choice(vm.CabeceraChoices, "cabModule").SelectedValue = at.ModuleId;
            Choice(vm.CabeceraChoices, "cabLine").SelectedValue = at.Line.ToString();
        }

        private static BracingPattern PatternOf(PushBackDraftEditor draft, PushBackCabeceraAt at) => draft.CabeceraSeed(at).BracingPanels[0].Arrangement;

        private static PushBackCabeceraAt[] All(PushBackDraftEditor draft)
            => draft.CabeceraRows().SelectMany(row => draft.CabeceraLines().Select(line => new PushBackCabeceraAt(row.ModuleId, line))).ToArray();

        private static CabeceraEditorViewModel Edited(PushBackEditorViewModel vm, PushBackCabeceraAt at)
        {
            Choose(vm, at);
            Assert.True(vm.CanEditCabecera);
            vm.EditCabecera();
            Assert.True(vm.EmbeddedCabecera != null, vm.Message);
            Choice(vm.EmbeddedCabecera!.PanelFields, "pArr").SelectedValue = BracingPattern.XBracing.ToString();
            return vm.EmbeddedCabecera;
        }

        [Fact]
        public void OneCabeceraOfOneLineIsEditedAndTheOthersStay()
        {
            var vm = Editor();
            var all = All(vm.Draft);
            Assert.True(all.Length >= 4);
            var at = all[1];
            var before = all.Select(a => PatternOf(vm.Draft, a)).ToArray();
            Assert.NotEqual(BracingPattern.XBracing, before[1]);

            var cab = Edited(vm, at);
            Assert.True(vm.IsDirty);
            Assert.False(vm.CanUpdate);
            Assert.Equal(PushBackEditorViewModel.CabeceraPendingText, vm.UpdateBlockedText);
            cab.Apply();

            Assert.Null(vm.EmbeddedCabecera);
            Assert.True(vm.CanUpdate, vm.UpdateBlockedText);
            foreach (var other in all) Assert.Equal(other == at ? BracingPattern.XBracing : before[0], PatternOf(vm.Draft, other));

            var again = Read(vm.Draft.SnapshotForWrite()!.DesignJson);
            Assert.True(again.HasCustomCabecera(at));
            Assert.Equal(BracingPattern.XBracing, PatternOf(again, at));
            Assert.Equal(before[0], PatternOf(again, all[0]));

            vm.ResetCabecera();
            Assert.All(all, a => Assert.False(vm.Draft.HasCustomCabecera(a)));
            Assert.False(vm.IsDirty, vm.Message);
        }

        [Fact]
        public void TheCopyReachesTheCabecerasChosenEachWithTheLengthOfItsModule()
        {
            var vm = Editor();
            var all = All(vm.Draft);
            var cab = Edited(vm, all[0]);
            cab.OpenCopy();
            Assert.Equal(all.Length - 1, cab.CopyTargets.Count);
            cab.CopyAll(true);
            cab.ConfirmCopy();

            Assert.Null(vm.EmbeddedCabecera);
            Assert.All(all, a => Assert.True(vm.Draft.HasCustomCabecera(a)));
            Assert.All(all, a => Assert.Equal(BracingPattern.XBracing, PatternOf(vm.Draft, a)));
            var lengths = vm.Draft.CabeceraRows().ToDictionary(r => r.ModuleId, r => r.Length);
            Assert.All(vm.Draft.System!.Structure.HeaderLineOverrides, line => Assert.Equal(lengths[line.ModuleId], line.Header.Depth, 6));

            vm.Discard();
            Assert.All(all, a => Assert.False(vm.Draft.HasCustomCabecera(a)));
            Assert.False(vm.IsDirty);
        }

        [Fact]
        public void TheDerivedPostHasAHeightOfItsOwnInALineAndGoesToAll()
        {
            var vm = Editor();
            var lines = vm.Draft.CabeceraLines();
            Choice(vm.CabeceraChoices, "cabLine").SelectedValue = lines[1].ToString();
            var field = vm.CabeceraFields.Single();
            field.Text = "0";
            field.Commit();
            Assert.NotEqual(string.Empty, field.Error);
            Assert.False(vm.IsDirty);

            field.Text = "90";
            field.Commit();
            Assert.Equal(90.0, vm.Draft.DerivedPostHeightAt(lines[1]));
            Assert.Null(vm.Draft.DerivedPostHeightAt(lines[0]));
            Assert.Equal(90.0, Read(vm.Draft.SnapshotForWrite()!.DesignJson).DerivedPostHeightAt(lines[1]));

            vm.SpreadDerivedPost();
            Assert.All(lines, line => Assert.Equal(90.0, vm.Draft.DerivedPostHeightAt(line)));

            field.Text = string.Empty;
            field.Commit();
            Assert.Null(vm.Draft.DerivedPostHeightAt(lines[1]));
            Assert.Equal(90.0, vm.Draft.DerivedPostHeightAt(lines[0]));
        }
    }
}
