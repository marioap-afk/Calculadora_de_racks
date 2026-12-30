#nullable enable
using System.Linq;
using RackCad.Application.Persistence;
using RackCad.Application.Systems.Dynamic;
using RackCad.Application.VentanaRackCad;
using RackCad.Domain.RackFrames;
using RackCad.UI.VentanaRackCad;
using Xunit;
using static RackCad.UI.Tests.SelectiveWindowFixtures;

namespace RackCad.UI.Tests
{
    /// <summary>
    /// I-95 (G3): the modules of a Dinámico in the window: the cabecera of a module, its copy to others, back to the calculated one, its length and
    /// its type. The result is the one of the protocol the classic editor uses, it survives the JSON of the drawing, and a refusal changes nothing.
    /// </summary>
    public class DynamicModuleCabeceraTests
    {
        private static DynamicEditorViewModel Editor()
        {
            var draft = DynamicDraftEditor.CreateNew(UiSupport.LoadCatalogSafe());
            var written = new RackProjectStore().Serialize(RackProject.ForDynamic(draft.Design));
            var read = new DynamicDraftEditor(UiSupport.LoadCatalogSafe());
            read.LoadFrom(new RackProjectStore().Deserialize(written)!.DynamicDesign, "DIN 1");
            return new DynamicEditorViewModel(read, "DIN-1", _ => { });
        }

        private static string[] Headers(DynamicEditorViewModel vm) => vm.Draft.System!.Modules.Where(m => m.IsHeader).Select(m => m.ModuleId).ToArray();

        private static void Choose(DynamicEditorViewModel vm, string key, string value) => vm.ModuleChoices.Single(c => c.Key == key).SelectedValue = value;

        private static BracingPattern PatternOf(DynamicEditorViewModel vm, string module)
            => vm.Draft.ModuleOf(module)!.AssociatedFrameConfiguration.BracingPanels[0].Arrangement;

        private static CabeceraEditorViewModel Edit(DynamicEditorViewModel vm, string module)
        {
            Choose(vm, "module", module);
            Assert.True(vm.CanEditModuleCabecera);
            vm.EditModuleCabecera();
            return vm.EmbeddedCabecera!;
        }

        [Fact]
        public void TheCabeceraOfAModuleIsWrittenInTheDraftAndGoesBackToTheCalculatedOne()
        {
            var vm = Editor();
            var module = Headers(vm)[0];
            var other = PatternOf(vm, Headers(vm)[1]);
            var cab = Edit(vm, module);
            Assert.True(cab.IsEmbedded);
            Assert.Equal("Copiar a otros módulos…", cab.CopyLabel);
            Assert.False(vm.IsDirty);

            Choice(cab.PanelFields, "pArr").SelectedValue = BracingPattern.XBracing.ToString();
            Assert.True(vm.IsDirty); // work not applied counts (D-08), and is not written without it
            Assert.False(vm.CanUpdate);
            Assert.Equal(DynamicEditorViewModel.CabeceraPendingText, vm.UpdateBlockedText);

            cab.Apply();
            Assert.Null(vm.EmbeddedCabecera);
            Assert.True(vm.Draft.HasCustomCabecera(module), vm.Message);
            Assert.Equal(BracingPattern.XBracing, PatternOf(vm, module));
            Assert.Equal(other, PatternOf(vm, Headers(vm)[1]));
            Assert.True(vm.CanUpdate, vm.UpdateBlockedText);

            // What «Actualizar» sends keeps it when the drawing is read again.
            var again = new DynamicDraftEditor(UiSupport.LoadCatalogSafe());
            again.LoadFrom(new RackProjectStore().Deserialize(vm.Draft.SnapshotForWrite()!.DesignJson)!.DynamicDesign, "DIN 1");
            Assert.True(again.HasCustomCabecera(module));
            Assert.Equal(BracingPattern.XBracing, again.ModuleOf(module)!.AssociatedFrameConfiguration.BracingPanels[0].Arrangement);

            vm.ResetModuleCabecera();
            Assert.False(vm.Draft.HasCustomCabecera(module));
            Assert.False(vm.IsDirty, vm.Message);
        }

        [Fact]
        public void TheCopyGoesToTheModulesChosenEachWithItsLength()
        {
            var vm = Editor();
            var headers = Headers(vm);
            var lengths = headers.Select(h => vm.Draft.ModuleOf(h)!.Length).ToArray();
            var cab = Edit(vm, headers[0]);
            Choice(cab.PanelFields, "pArr").SelectedValue = BracingPattern.XBracing.ToString();
            cab.OpenCopy();
            Assert.Equal(headers.Length - 1, cab.CopyTargets.Count);
            cab.CopyAll(true);
            cab.ConfirmCopy();

            Assert.Null(vm.EmbeddedCabecera);
            Assert.All(headers, h => Assert.Equal(BracingPattern.XBracing, PatternOf(vm, h)));
            Assert.Equal(lengths, headers.Select(h => vm.Draft.ModuleOf(h)!.Length).ToArray());
            Assert.All(headers, h => Assert.Equal(vm.Draft.ModuleOf(h)!.Length, vm.Draft.ModuleOf(h)!.AssociatedFrameConfiguration.Depth, 6));
        }

        // The same write by the protocol, straight on the system, as the classic window runs it.
        [Fact]
        public void TheDraftWritesWhatTheProtocolOfTheClassicEditorWrites()
        {
            var vm = Editor();
            var module = Headers(vm)[0];
            var edited = vm.Draft.CabeceraSeed(module);
            edited.BracingPanels[0].Arrangement = BracingPattern.XBracing;
            edited.Depth += 6.0;

            var catalog = UiSupport.LoadCatalogSafe();
            var classic = new DynamicRackSystemResolver(catalog).Resolve(vm.Draft.Design).System;
            var state = new DynamicHeaderBatchState();
            DynamicHeaderBatch.Apply(DynamicHeaderBatch.Prepare(classic, state, DynamicHeaderBatchRequest.Edit(edited, module)), classic, state, new DynamicRackSystemBuilder(catalog));

            Assert.True(vm.Draft.WriteCabecera(module, edited, null, out _), vm.Draft.LastError);
            Assert.Equal(classic.Modules.Select(m => (m.ModuleId, m.Kind, m.Length, m.IsManualOverride, m.UseCalculatedHeaderConfiguration)).ToArray(),
                vm.Draft.System!.Modules.Select(m => (m.ModuleId, m.Kind, m.Length, m.IsManualOverride, m.UseCalculatedHeaderConfiguration)).ToArray());
            var store = new RackFrameProjectStore();
            Assert.Equal(store.Serialize(classic.Modules.Single(m => m.ModuleId == module).AssociatedFrameConfiguration),
                store.Serialize(vm.Draft.ModuleOf(module)!.AssociatedFrameConfiguration));
        }

        [Fact]
        public void TheLengthAndTheTypeOfAModuleAreWrittenAndARefusedLengthChangesNothing()
        {
            var vm = Editor();
            var module = Headers(vm)[0];
            Choose(vm, "module", module);
            var before = vm.Draft.ModuleOf(module)!.Length;

            var field = vm.ModuleFields.Single();
            field.Text = "0";
            field.Commit();
            Assert.NotEqual(string.Empty, field.Error);
            Assert.Equal(before, vm.Draft.ModuleOf(module)!.Length);
            Assert.False(vm.IsDirty);

            field.Text = CabeceraDraftEditor.Num(before + 6.0);
            field.Commit();
            Assert.Equal(before + 6.0, vm.Draft.ModuleOf(module)!.Length, 6);
            Assert.True(vm.Draft.ModuleOf(module)!.IsManualOverride);
            Assert.Equal("Sí", vm.Modules[0].Manual);

            var middle = vm.Draft.System!.Modules.First(m => !m.IsHeader).ModuleId;
            Choose(vm, "module", middle);
            Assert.False(vm.CanEditModuleCabecera);
            Choose(vm, "moduleKind", "cabecera");
            Assert.True(vm.Draft.ModuleOf(middle)!.IsHeader, vm.Message);
            Assert.True(vm.CanEditModuleCabecera);

            vm.Discard();
            Assert.Equal(before, vm.Draft.ModuleOf(module)!.Length);
            Assert.False(vm.Draft.ModuleOf(middle)!.IsHeader);
            Assert.False(vm.IsDirty);
        }
    }
}
