#nullable enable
using System.Linq;
using RackCad.Application.Persistence;
using RackCad.Application.ProjectVariables;
using RackCad.Application.Systems.Selective;
using RackCad.UI.VentanaRackCad;
using Xunit;
using static RackCad.UI.Tests.SelectiveWindowFixtures;

namespace RackCad.UI.Tests
{
    /// <summary>
    /// I-74 Lote 25: a Selectivo open in the window offers the variables of now when they are read again, as a Dinámico and a Push Back do
    /// (Lotes 15 and 17). The Owner found it in «Peralte del poste»: with the rack open, a variable made in «Variables» did not come up with
    /// «=», and «=NOMBRE» was refused as a variable that does not exist. Generic sample racks, no data of a client.
    /// </summary>
    public sealed class SelectiveTakesVariablesTests
    {
        private const string VarNew = "3f6c1a20-5b7e-4c1d-9a2e-0c4b8d7e1f1d";
        private const string VarC = "3f6c1a20-5b7e-4c1d-9a2e-0c4b8d7e1f1e";

        // The register of the tests with one more variable of length, «NUEVO», made after the rack was opened.
        private static ProjectVariablesReadResult WithNew(double value = 3.5)
            => Variables(Length(VarId, "Holgura estándar", 10.0), Length(VarA, "A", 3.0), Length(VarB, "B", 4.0), Length(VarNew, "NUEVO", value));

        private static bool Offers(SelectiveLinkedFieldItem item, string name) => item.Options.Any(option => option.Name == name);

        private static SelectiveLinkedFieldItem OwnPeralteOfP1(SelectiveEditorViewModel vm)
        {
            var field = Assert.IsType<SelectiveElementFieldItem>(vm.PostRows[0].Field);
            return field.Linked;
        }

        [Fact]
        public void TheFieldsOfTheRackAndOfAPostOfferTheVariableMadeAfterItOpened()
        {
            var vm = Linkable(Structure());
            Assert.False(Offers(PeralteItem(vm), "NUEVO"));
            Assert.False(Offers(OwnPeralteOfP1(vm), "NUEVO"));

            vm.TakeVariables(WithNew());

            Assert.True(Offers(PeralteItem(vm), "NUEVO"));
            Assert.True(Offers(OwnPeralteOfP1(vm), "NUEVO"));
            Enter(PeralteItem(vm), "=NUEVO");
            Assert.Equal((string.Empty, 3.5), (PeralteItem(vm).Error, vm.Draft.PostPeralte));
            Assert.Equal("Variable de proyecto «NUEVO»", PeralteItem(vm).SourceText);
        }

        [Fact]
        public void ATextThatWasNotConfirmedStaysAndTheValuesOfTheDraftDoNotChange()
        {
            var vm = Linkable(Structure());
            var item = PeralteItem(vm);
            item.Type("=NUE");
            var json = Store.Serialize(SelectivePalletDesignDocument.From(vm.Draft.Design!, RackId, "Selectivo A"));

            vm.TakeVariables(WithNew());

            Assert.Same(item, PeralteItem(vm));
            Assert.Equal("=NUE", item.Text);
            Assert.True(item.Session.IsQuerying);
            Assert.Contains(item.Session.Candidates, option => option.Name == "NUEVO");
            Assert.Equal(3.0, vm.Draft.PostPeralte);
            Assert.Equal(json, Store.Serialize(SelectivePalletDesignDocument.From(vm.Draft.Design!, RackId, "Selectivo A")));
        }

        [Fact]
        public void AVariableThatIsGoneIsNotOfferedAnyMore()
        {
            var vm = Linkable(Structure(), register: WithNew());
            Assert.True(Offers(PeralteItem(vm), "NUEVO"));

            vm.TakeVariables(Peraltes());

            Assert.False(Offers(PeralteItem(vm), "NUEVO"));
        }

        /// <summary>
        /// CD-L03-O1: a field whose variable is gone keeps the options it has, so «Desvincular» leaves the number it shows; the others take the new
        /// ones.
        /// </summary>
        [Fact]
        public void AFieldWhoseVariableIsGoneKeepsWhatItHadSoUnlinkingLeavesItsNumber()
        {
            var vm = Linkable(Structure(), register: WithNew());
            Enter(PeralteItem(vm), "=NUEVO");
            Assert.Equal(3.5, vm.Draft.PostPeralte);

            vm.TakeVariables(Variables(Length(VarId, "Holgura estándar", 10.0), Length(VarA, "A", 3.0), Length(VarB, "B", 4.0), Length(VarC, "C", 5.0)));

            Assert.False(Offers(OwnPeralteOfP1(vm), "NUEVO")); // the others take the variables of now
            Assert.True(Offers(OwnPeralteOfP1(vm), "C"));
            Assert.True(PeralteItem(vm).Unlink(), PeralteItem(vm).Error);
            Assert.Equal((false, 3.5), (PeralteItem(vm).IsLinked, vm.Draft.PostPeralte));
        }

        /// <summary>The way of the Owner: the rack of the drawing and a new one open, and a variable made in «Variables».</summary>
        [Fact]
        public void WhatIsReadInVariablesReachesTheSelectivosOpenInTheWindow()
        {
            var rig = new DraftRig();
            var fromDrawing = rig.Edit(Store.Serialize(SelectivePalletDesignDocument.From(Structure(), RackId, "Selectivo A")), Holguras(),
                SelectiveLinkedContext.Of(UiSupport.LoadCatalogSafe()));
            var draft = rig.New();
            Assert.False(Offers(PeralteItem(fromDrawing), "NUEVO"));
            Assert.False(Offers(PeralteItem(draft), "NUEVO"));

            rig.Window.ShowPage(RackCadWindowPage.Variables);
            rig.Door.AnswerTheRead(WithNew());

            Assert.True(Offers(PeralteItem(fromDrawing), "NUEVO"));
            Assert.True(Offers(PeralteItem(draft), "NUEVO"));
            Enter(PeralteItem(fromDrawing), "=NUEVO");
            Assert.Equal(3.5, fromDrawing.Draft.PostPeralte);
        }
    }
}
