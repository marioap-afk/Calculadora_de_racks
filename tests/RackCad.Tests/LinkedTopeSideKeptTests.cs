using System.Collections.Generic;
using System.Linq;
using RackCad.Application.Catalogs;
using RackCad.Application.Persistence;
using RackCad.Application.ProjectVariables;
using RackCad.Application.Systems.Selective;
using RackCad.Application.VentanaRackCad;
using RackCad.Domain.Systems.Selective;
using Xunit;
using static RackCad.Tests.PostPeralteCommitFixture;

namespace RackCad.Tests
{
    /// <summary>
    /// I-74 Lote 18 (revisión independiente, hallazgos 1 y 2): mientras una variable dice dónde va el tope, «Contra qué fondo» se conserva
    /// también cuando ella lo lleva a una cara, o cuando lo que el rack tenía antes del vínculo era una cara. Nadie lo cambió, y el rack no
    /// pierde topes.
    /// </summary>
    public class LinkedTopeSideKeptTests
    {
        private const string WhereId = H;

        private const string AgainstId = Y;

        private static readonly PropertyId Where = SelectiveSafetyProperties.TopeWhere;

        private static readonly PropertyId Against = SelectiveSafetyProperties.TopeAgainst;

        private static RackCatalog Catalog => LinkedPropertyContractCases.Catalog;

        private static SelectiveLinkedContext Context => SelectiveLinkedContext.Of(Catalog);

        private static double Of(string text) => ChoiceCodes.Of(text);

        private static ProjectVariablesDocument Registry(string where, string against = "AgainstRight", int fondos = 3)
            => G9ContractTestSupport.Registry(LinkedChoiceTests.ChoiceJson(WhereId, "DONDE", VariableType.ChoiceTopeWhere, where),
                LinkedChoiceTests.ChoiceJson(AgainstId, "CONTRA", VariableType.ChoiceTopeAgainst, against), LinkedNumberTests.NumberJson(X, "N", fondos));

        /// <summary>Un rack nuevo con «fondos» fondos y un tope donde dice «where», elegido a mano.</summary>
        private static SelectivePalletDesignDocument Rack(int fondos, string where, string against = null)
        {
            var draft = SelectiveDraftEditor.CreateNew(Catalog);
            Assert.Null(draft.SetFondoCount(fondos).Error);
            var safety = draft.CopySafety().ToList();
            var family = SelectiveSafetyDefaults.TopeType;
            RackCadSafetyEdit.SetVariant(safety, Catalog, family, SelectiveSafetyFamilies.VariantsOfType(Catalog.SafetyElements, family)[0].Id, RackCadSafetySystem.Selective, 4);
            var tope = SelectiveSafetyFamilies.SelectedOfType(safety, Catalog.SafetyElements, family);
            Assert.Null(SelectiveTopePosition.WriteWhere(tope, fondos, where));
            if (against != null) Assert.Null(SelectiveTopePosition.WriteAgainst(tope, fondos, against));
            draft.ReplaceSafety(safety);
            Assert.True(draft.Recompose(), draft.LastError);
            return SelectivePalletDesignDocument.From(draft.Design, RackA, "R");
        }

        private static SelectiveSafetySelection Tope(SelectivePalletDesign design)
            => SelectiveSafetyFamilies.SelectedOfType(design.SafetySelections, Catalog.SafetyElements, SelectiveSafetyDefaults.TopeType);

        private static (string Where, string Against) At(SelectivePalletDesign design)
        {
            var read = SelectiveTopePosition.Read(Tope(design), design.DepthCount);
            return (read.Where, read.Against);
        }

        /// <summary>Lo que hace la ventana al abrir el rack de un dibujo con esas variables.</summary>
        private static SelectiveDraftEditor Open(SelectivePalletDesignDocument rack, ProjectVariablesDocument registry)
        {
            var open = SelectiveEditorOpen.Resolve(rack, Read(registry), Context);
            Assert.True(open.IsOpen, open.Error);
            var draft = new SelectiveDraftEditor(Context);
            draft.SetCarrier(rack);
            Assert.True(draft.LoadFrom(open.Design, open.LinkedPropertyStates, "R"), draft.LastError);
            return draft;
        }

        /// <summary>«Actualizar»: lo que queda en el dibujo, leído otra vez de su texto, y lo que se dibuja.</summary>
        private static (SelectivePalletDesignDocument Rack, SelectivePalletDesign Drawn) Write(
            SelectiveDraftEditor draft, SelectivePalletDesignDocument rack, ProjectVariablesDocument registry)
        {
            var written = LinkedPropertyReconciler.Reconcile(rack, draft.Design, draft.LinkedPropertyFinalStates, Read(registry), RackA, "R", Context);
            Assert.True(written.IsSuccess, written.Error);
            var store = new SelectivePalletDesignStore();
            return (store.Deserialize(store.Serialize(written.Authored)), written.Effective);
        }

        private static void Link(SelectiveDraftEditor draft, PropertyId property, string variable, string option)
            => Assert.Null(draft.SetLinkedSource(property, LinkedPropertyEditState.Reference(draft.EffectiveOf(property) ?? 0.0, VariableId.Parse(variable)), Of(option)).Error);

        private static void Choose(SelectiveDraftEditor draft, string against)
        {
            var safety = draft.CopySafety().ToList();
            var tope = SelectiveSafetyFamilies.SelectedOfType(safety, Catalog.SafetyElements, SelectiveSafetyDefaults.TopeType);
            Assert.Null(SelectiveTopePosition.WriteAgainst(tope, draft.FondoCount, against));
            draft.ReplaceSafety(safety);
            Assert.True(draft.Recompose(), draft.LastError);
        }

        private static int Drawn(SelectivePalletDesign design) => SelectiveTopePosition.PerCell(Tope(design), design.DepthCount);

        [Theory]
        [InlineData(SelectiveTopePosition.LeftFace)]
        [InlineData(SelectiveTopePosition.RightFace)]
        [InlineData("g1")]
        [InlineData("g2")]
        public void TheSideChosenByHandStaysWhateverTheRackHadBeforeTheLink(string before)
        {
            foreach (var against in new[] { SelectiveTopePosition.AgainstLeft, SelectiveTopePosition.AgainstRight, SelectiveTopePosition.AgainstBoth })
            {
                var rack = Rack(3, before);
                var draft = Open(rack, Registry("TopeGap1"));
                Link(draft, Where, WhereId, "TopeGap1");
                Choose(draft, against);
                var expected = (SelectiveTopePosition.Gap(1), against);
                Assert.Equal(expected, At(draft.Design));

                var first = Write(draft, rack, Registry("TopeGap1"));
                Assert.Equal(expected, At(first.Drawn));
                Assert.Equal(against == SelectiveTopePosition.AgainstBoth ? 2 : 1, Drawn(first.Drawn));

                // Again with no change, and opened again: the same rack.
                var second = Write(draft, first.Rack, Registry("TopeGap1"));
                Assert.Equal(expected, At(second.Drawn));
                var third = Write(Open(second.Rack, Registry("TopeGap1")), second.Rack, Registry("TopeGap1"));
                Assert.Equal(expected, At(third.Drawn));

                // What the rack had before its link is still there, for the day its variable is missing.
                Assert.Equal(before, SelectiveTopePosition.Read(Tope(third.Rack.ToDomain()), 3).Where);
            }
        }

        [Theory]
        [InlineData("AgainstBoth")]
        [InlineData("AgainstRight")]
        [InlineData("AgainstLeft")]
        public void AVariableThatGoesToAFaceAndBackLeavesTheSideAsItWas(string side)
        {
            var against = side == "AgainstBoth" ? SelectiveTopePosition.AgainstBoth : side == "AgainstRight" ? SelectiveTopePosition.AgainstRight : SelectiveTopePosition.AgainstLeft;
            var rack = Rack(2, SelectiveTopePosition.Gap(1), against);
            var draft = Open(rack, Registry("TopeGap1"));
            Link(draft, Where, WhereId, "TopeGap1");
            rack = Write(draft, rack, Registry("TopeGap1")).Rack;

            foreach (var face in new[] { "TopeLeft", "TopeRight" })
            {
                // The variable takes it to a face, and the window writes the rack there with no change.
                var onFace = Write(Open(rack, Registry(face)), rack, Registry(face));
                Assert.True(SelectiveTopePosition.Read(Tope(onFace.Drawn), 2).IsFace);
                Assert.Equal(1, Drawn(onFace.Drawn));
                rack = onFace.Rack;
                var back = new SelectiveEffectiveDesignResolver().Resolve(rack, Registry("TopeGap1"), Context);
                Assert.True(back.IsSuccess, back.Error);
                Assert.Equal((SelectiveTopePosition.Gap(1), against), At(back.Design));
            }
        }

        /// <summary>«Contra qué fondo» se desvincula y «Dónde va el tope» sigue en su variable, sobre una cara de antes: el rack dibuja lo mismo.</summary>
        [Theory]
        [InlineData(SelectiveTopePosition.LeftFace, false)]
        [InlineData(SelectiveTopePosition.LeftFace, true)]
        [InlineData(SelectiveTopePosition.RightFace, false)]
        [InlineData(SelectiveTopePosition.RightFace, true)]
        public void UnlinkingTheSideKeepsTheOneItHas(string before, bool fromThePage)
        {
            var rack = Rack(3, before);
            var registry = Registry("TopeGap1", "AgainstRight");
            var draft = Open(rack, registry);
            Link(draft, Where, WhereId, "TopeGap1");
            Link(draft, Against, AgainstId, "AgainstRight");
            rack = Write(draft, rack, registry).Rack;

            if (fromThePage)
            {
                var plan = ProjectVariablesBatch.Plan(Read(registry), new[] { View(rack) }, new ProjectVariablesBatchRequest(
                    new[] { new ProjectVariableDraftRow(AgainstId, false, "CONTRA", null, ProjectVariableDraftRemoval.UnlinkAllAndDelete) }, System.Array.Empty<string>()), Context);
                Assert.True(plan.IsSuccess, string.Join(" | ", plan.Errors.Select(error => error.Text)));
                rack = Assert.Single(plan.Plan.RackMutations).AuthoredOutput;
            }
            else
            {
                draft = Open(rack, registry);
                Assert.Null(draft.SetLinkedSource(Against, LinkedPropertyEditState.Literal(Of("AgainstRight")), Of("AgainstRight")).Error);
                rack = Write(draft, rack, registry).Rack;
            }

            Assert.False(rack.HasBindingEntry(Against));
            Assert.True(rack.HasBindingEntry(Where));
            var resolved = new SelectiveEffectiveDesignResolver().Resolve(rack, registry, Context);
            Assert.True(resolved.IsSuccess, resolved.Error);
            Assert.Equal((SelectiveTopePosition.Gap(1), SelectiveTopePosition.AgainstRight), At(resolved.Design));
        }

        /// <summary>El número de fondos también por variable: la cara guarda su «Contra qué fondo» al crecer el rack.</summary>
        [Fact]
        public void TheFondosOfAVariableKeepTheSideBehindAFace()
        {
            var rack = Rack(2, SelectiveTopePosition.LeftFace);
            var draft = Open(rack, Registry("TopeGap1", fondos: 2));
            Link(draft, Where, WhereId, "TopeGap1");
            Choose(draft, SelectiveTopePosition.AgainstBoth);
            rack = Write(draft, rack, Registry("TopeGap1", fondos: 2)).Rack;
            rack.PropertyValues["selective.fondos"] = SelectivePropertyValueDocument.ToProjectVariable(X);
            foreach (var (fondos, where, code) in new[] { (3, "TopeGap2", SelectiveTopePosition.Gap(2)), (4, "TopeGap1", SelectiveTopePosition.Gap(1)) })
            {
                var resolved = new SelectiveEffectiveDesignResolver().Resolve(rack, Registry(where, fondos: fondos), Context);
                Assert.True(resolved.IsSuccess, resolved.Error);
                Assert.Equal((code, SelectiveTopePosition.AgainstBoth), At(resolved.Design));
            }
        }

        /// <summary>
        /// Lo que solo se lee de un rack de antes («Ninguno», o un hueco con una cara) no puede guardar un «Contra qué fondo»: si se eligió uno, lo
        /// que queda detrás del vínculo es el hueco de ahora, y si no, queda como estaba.
        /// </summary>
        [Fact]
        public void APlaceThatIsOnlyReadGivesWayToTheSideChosenByHand()
        {
            foreach (var (side, fondo, code) in new[] { (SafetySide.None, -1, SelectiveTopePosition.Nothing), (SafetySide.Both, 1, SelectiveTopePosition.LegacyGapAndRight) })
            {
                var tope = new SelectiveSafetySelection { ElementId = "X", Side = side, TopeFondo = fondo, TopeShared = false, Quantity = 1 };
                var before = TopePositions.Where(tope, 2);
                TopePositions.PutWhere(tope, 2, Of("TopeGap1"));
                TopePositions.PutWhere(tope, 2, before);
                Assert.Equal(code, SelectiveTopePosition.Read(tope, 2).Where);

                TopePositions.PutWhere(tope, 2, Of("TopeGap1"));
                Assert.Null(SelectiveTopePosition.WriteAgainst(tope, 2, SelectiveTopePosition.AgainstRight));
                TopePositions.PutWhere(tope, 2, before);
                Assert.Equal((SelectiveTopePosition.Gap(1), SelectiveTopePosition.AgainstRight),
                    (SelectiveTopePosition.Read(tope, 2).Where, SelectiveTopePosition.Read(tope, 2).Against));
            }
        }
    }
}
