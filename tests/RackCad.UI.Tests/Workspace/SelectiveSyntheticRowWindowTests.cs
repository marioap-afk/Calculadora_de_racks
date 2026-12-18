#nullable enable
using System;
using System.Linq;
using System.Windows;
using System.Windows.Input;
using RackCad.Application.Catalogs;
using RackCad.Application.Persistence;
using RackCad.Application.ProjectVariables;
using RackCad.Application.VentanaRackCad;
using RackCad.Domain.Systems.Selective;
using RackCad.Domain.Systems.Shared;
using RackCad.UI.Controls;
using RackCad.UI.VentanaRackCad;
using Xunit;
using static RackCad.UI.Tests.SelectiveHolguraLinkWindowTests;
using static RackCad.UI.Tests.SelectiveWindowFixtures;

namespace RackCad.UI.Tests
{
    /// <summary>
    /// I-74 Lote 03 (P-L03-01): a row that only the catalogue knows, in the editor of the window shown: it is linked by its text and from the
    /// list, written and opened again with no code of its own. The only thing replaced is the context the window gives its drafts
    /// (<c>RackCadWindowViewModel.LinkedContextOf</c>), which is also the one the door answers with. The keyboard focus is real.
    /// </summary>
    [Collection(RealFocusWindowCollection.Name)]
    public sealed class SelectiveSyntheticRowWindowTests
    {
        private const string DepthToken = "selective.palletDepth";
        private static readonly PropertyId Depth = PropertyId.Parse(DepthToken);

        // The depth of the tarima of a rack of one fondo, in the place of its literal field.
        private static SelectiveLinkedContext WithTheRow(RackCatalog catalog)
        {
            var row = new SelectiveLinkedPropertyDescriptor(Depth, VariableType.Length, LinkedPropertyDomain.Positive,
                new SelectiveLinkedTarget.Rack(a => a.PalletDepth, (a, v) => a.PalletDepth = v, d => d.PalletDepth, (d, v) => d.PalletDepth = v),
                field: new SelectiveLinkedField(Depth, "depth", "Profundidad", "in", "De la tarima.", 1));
            Assert.True(LinkedPropertyDescriptorSet.TryCreate(SelectiveLinkedProperties.All.Ordered().Append(row), out var rows, out var error), error);
            return new SelectiveLinkedContext(rows, catalog);
        }

        private static ProjectVariablesReadResult Depths(double b = 52.0) => Variables(Length(VarA, "A", 44.0), Length(VarB, "B", b));

        private static SelectiveLinkedContext ContextOf(DraftRig rig) => rig.Window.LinkedContextOf(UiSupport.LoadCatalogSafe());

        // The field of the row in «Lo esencial»: linkable only when the context of the window has it.
        private static SelectiveLinkedFieldItem DepthItem(SelectiveEditorViewModel vm)
            => Assert.IsType<SelectiveLinkedFieldItem>(Assert.Single(vm.Essentials, f => f is SelectiveLinkedFieldItem { Key: "depth" } or DynamicFieldItem { Key: "depth" }));

        // The editor in a window shown, on the tab «Rack».
        private static void Shown(SelectiveEditorViewModel vm, Action<SelectiveEditorView> body)
        {
            var view = new SelectiveEditorView(vm);
            var window = new Window { Content = view, Width = 1500, Height = 900, WindowStartupLocation = WindowStartupLocation.Manual, Left = 0, Top = 0 };
            window.Show();
            try
            {
                Pump();
                view.Tabs.SelectedItem = view.RackTab;
                Pump();
                body(view);
            }
            finally
            {
                window.Close();
            }
        }

        [Fact]
        public void ASyntheticRackRowIsLinkedWrittenAndReopenedInTheWindow() => StaTestRunner.Run(() =>
        {
            var rig = new DraftRig();
            rig.Window.LinkedContextOf = WithTheRow;
            var drawn = Authored(Structure());
            var vm = rig.Edit(drawn, Depths(), ContextOf(rig));

            Shown(vm, view =>
            {
                var item = DepthItem(vm);
                var editor = Assert.Single(Descendants<LinkedPropertyEditor>(view), e => ReferenceEquals(e.Session, item.Session));
                Type(editor.Box, "=A");
                Press(editor.Box, Key.Enter);
                Assert.Equal(("=A", 44.0), (editor.Box.Text, vm.Draft.Design!.PalletDepth));

                Type(editor.Box, "=");
                Click(editor, VarB);
                Assert.Equal(("=B", 52.0), (editor.Box.Text, vm.Draft.Design!.PalletDepth));
                Assert.Equal("Variable de proyecto «B»", item.SourceText);
            });

            vm.RequestWrite();
            var written = RackCadLinkedInsertionTests.Apply(rig, drawn, Depths(), ContextOf(rig));
            Assert.Equal("Limpio", vm.StatusText);
            var document = Store.Deserialize(written)!;
            Assert.Equal((VarB, 48.0), (document.PropertyValues[DepthToken].VariableId, document.PalletDepth)); // the literal stays under the link

            vm.RequestClose();
            Assert.Null(rig.Window.ActiveSelectiveEditor);
            var again = rig.Edit(written, Depths(b: 46.0), ContextOf(rig));
            Assert.Equal(("=B", 46.0, "Limpio"), (DepthItem(again).Text, again.Draft.Design!.PalletDepth, again.StatusText));
        });

        /// <summary>
        /// (control) Without the row the same window offers there the depth of the fondo, which is linked under its own token (I-74 Lote 04),
        /// and does not open a rack that links the token of the row.
        /// </summary>
        [Fact]
        public void WithoutTheRowTheFieldIsTheOneOfTheFondoAndItsTokenIsRefused() => StaTestRunner.Run(() =>
        {
            var rig = new DraftRig();
            var vm = rig.Edit(Authored(Structure()), Depths(), ContextOf(rig));
            // I-74 Lote 08 (ADR-0060): «Fondos» is linkable too. I-74 Lote 13 (smoke of the Lote 07, OV-05): and the field of the post, which
            // the groups of the window left out (it has the key of its list). I-74 Lote 18: and «Tipo de cabecera». I-74 Lote 23 (ADR-0068): the
            // field of each of those two lists is made when «Variable…» is chosen in it.
            Shown(vm, view => Assert.Equal(4, Descendants<LinkedPropertyEditor>(view)
                .Count(e => vm.Essentials.OfType<SelectiveLinkedFieldItem>().Any(item => ReferenceEquals(item.Session, e.Session)))));
            var field = Field(vm.Essentials, "depth");
            Assert.IsType<SelectiveElementFieldItem>(field);
            Write(field, "=A");
            Assert.Equal((string.Empty, 44.0), (field.Error, vm.Draft.Design!.PalletDepth));
            Assert.Equal("selective.fondo.palletDepth@1", Assert.Single(vm.Draft.SnapshotForWrite()!.LinkedPropertyFinalStates, s => s.Value.IsReference).Key.Value);
            vm.Discard();
            vm.RequestClose();

            var linked = Store.Deserialize(Authored(Structure(), tolerance: LinkedTo(VarA)))!;
            linked.PropertyValues = new() { [DepthToken] = LinkedTo(VarA) };
            rig.Window.OpenRack(RackId);
            rig.Window.EditSelectiveHere();
            rig.Door.AnswerTheOpening(RackDoorRules.AnswerForSelectiveOpen(rig.Door.Openings.Last().RequestId, RackId, RackEmbedDocument.KindSelective,
                Store.Serialize(linked), Depths(), ContextOf(rig)));
            Assert.Null(rig.Window.ActiveSelectiveEditor);
            Assert.Contains(DepthToken, rig.Window.ActionMessage);
        });
    }
}
