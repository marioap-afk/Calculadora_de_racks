using System.Collections.Generic;
using System.Linq;
using RackCad.Application.Catalogs;
using RackCad.Application.Persistence;
using RackCad.Application.ProjectVariables;
using RackCad.Application.RackFrames;
using RackCad.Application.Systems.Selective;
using RackCad.Application.VentanaRackCad;
using RackCad.Domain.RackFrames;
using RackCad.Domain.Systems.Selective;
using Xunit;
using static RackCad.Tests.PostPeralteCommitFixture;

namespace RackCad.Tests
{
    /// <summary>
    /// I-74 Lote 11: the railing of the front and of the back post of each post line (I-75) links a variable of length; 0 = none. It is there
    /// only where a post rises: formed cabeceras, and a fondo that reaches the post. A structural cabecera is refused while one is linked.
    /// </summary>
    public class LinkedRailingTests
    {
        private static RackCad.Application.Catalogs.RackCatalog Catalog => LinkedPropertyContractCases.Catalog;

        private static SelectiveLinkedContext Context => SelectiveLinkedContext.Of(Catalog);

        private static SelectivePalletDesign NewRack()
        {
            var draft = SelectiveDraftEditor.CreateNew(Catalog);
            if (draft.Design == null) Assert.True(draft.Recompose(), draft.LastError);
            return draft.Design;
        }

        private static PropertyId Front(int post) => SelectivePlace.FrontPost(post).Of(SelectiveElementMeasures.RailingFront);

        private static PropertyId Back(int post) => SelectivePlace.BackPost(post).Of(SelectiveElementMeasures.RailingBack);

        private static SelectiveLinkedPropertyDescriptor Row(PropertyId property)
        {
            Assert.True(Context.Properties.TryGetDescriptor(property, out var row), property.ToString());
            return row;
        }

        private static SelectiveDraftEditor Draft(SelectivePalletDesign design)
        {
            var draft = SelectiveDraftEditor.CreateNew(Catalog);
            Assert.True(draft.LoadFrom(design, new Dictionary<PropertyId, LinkedPropertyEditState>(), "Selectivo A"), draft.LastError);
            Assert.True(draft.Recompose(), draft.LastError);
            return draft;
        }

        private static ProjectVariablesDocument Register(double railing)
            => G9ContractTestSupport.Registry(G9ContractTestSupport.Literal(X, "BARANDAL", railing));

        private static double Railing(IList<double> list, int post) => post < list.Count ? list[post] : 0.0;

        // ------------------------------------------------------------------ the railing

        [Fact]
        public void ARailingIsNamedByItsPostAndItsSide()
        {
            Assert.Equal("selective.post.railingFront@3", Front(2).Value);
            Assert.Equal("selective.post.railingBack@1", Back(0).Value);
            Assert.Equal("P3", SelectivePlace.FrontPost(2).Name);
            Assert.Equal("P3", SelectivePlace.BackPost(2).Name);
            Assert.Equal(VariableType.Length, Row(Front(0)).VariableType);
            Assert.Equal(LinkedPropertyDomain.NonNegative, Row(Front(0)).Domain);
            Assert.Equal(LinkedPropertyDomain.NonNegative, Row(Back(0)).Domain);
            Assert.Null(Row(Front(0)).Fit); // the railing rises above the cabecera: it does not enter the fit of the medios frentes
            Assert.Equal("Barandal adelante de P1", Row(Front(0)).Text.Title);
            Assert.Equal("Barandal atrás de P3", Row(Back(2)).Text.Title);

            // Only the canonical form, with its one number, is a railing.
            Assert.False(Context.Properties.TryGetDescriptor(PropertyId.Parse("selective.post.railingFront@1.2"), out _));
            Assert.False(Context.Properties.TryGetDescriptor(SelectiveElementMeasures.RailingBack, out _));
        }

        [Fact]
        public void ARailingIsThereOnlyWhereAFormedPostRises()
        {
            var design = NewRack();
            var fronts = design.Bays.Count;
            Assert.Equal(FrameConstruction.Formed, design.HeaderConstruction);
            Assert.True(SelectivePlaces.Exists(design, SelectivePlace.FrontPost(0)));
            Assert.True(SelectivePlaces.Exists(design, SelectivePlace.FrontPost(fronts)));
            Assert.False(SelectivePlaces.Exists(design, SelectivePlace.FrontPost(fronts + 1)));
            Assert.Equal(fronts + 1, SelectivePlaces.All(design, SelectivePlaceKind.FrontPost).Count());
            Assert.Equal(fronts + 1, SelectivePlaces.All(design, SelectivePlaceKind.BackPost).Count());
            Assert.True(SelectivePlaces.Exists(SelectivePalletDesignDocument.From(design, RackA, null), SelectivePlace.BackPost(fronts)));

            // A structural cabecera has no post that rises: no railing, in the design nor in the document.
            design.HeaderConstruction = FrameConstruction.StructuralBolted;
            Assert.False(SelectivePlaces.Exists(design, SelectivePlace.FrontPost(0)));
            Assert.Empty(SelectivePlaces.All(design, SelectivePlaceKind.BackPost));
            Assert.False(SelectivePlaces.Exists(SelectivePalletDesignDocument.From(design, RackA, null), SelectivePlace.FrontPost(0)));
        }

        [Fact]
        public void AVariableGivesTheRailingOfAPostAndZeroTakesItAway()
        {
            var rack = Rack(NewRack(), RackA, (Front(1).Value, X), (Back(2).Value, X));

            var raised = new SelectiveEffectiveDesignResolver().Resolve(rack, Register(36.0), Context);
            Assert.True(raised.IsSuccess, raised.Error);
            Assert.Equal(36.0, Railing(raised.Design.PostFrontExtensions, 1), 6);
            Assert.Equal(36.0, Railing(raised.Design.PostBackExtensions, 2), 6);
            Assert.Equal(0.0, Railing(raised.Design.PostFrontExtensions, 2), 6); // the others keep theirs
            Assert.Equal(0.0, Railing(raised.Design.PostBackExtensions, 1), 6);

            var none = new SelectiveEffectiveDesignResolver().Resolve(rack, Register(0.0), Context);
            Assert.True(none.IsSuccess, none.Error);
            Assert.Equal(0.0, Railing(none.Design.PostFrontExtensions, 1), 6);
        }

        [Fact]
        public void ARackOfTheDrawingOpensWithWhatTheVariableOfItsRailingSays()
        {
            var open = SelectiveEditorOpen.Resolve(Rack(NewRack(), RackA, (Back(0).Value, X)), Read(Register(42.0)), Context);

            Assert.True(open.IsOpen, open.Error);
            Assert.Equal(42.0, Railing(open.Design.PostBackExtensions, 0), 6);
            Assert.True(open.LinkedPropertyStates[Back(0)].IsReference);
        }

        [Fact]
        public void AStructuralRackHasNoRailingForItsVariable()
        {
            var design = NewRack();
            design.HeaderConstruction = FrameConstruction.StructuralBolted;

            // A stored rack whose link of a railing finds no post that rises: the window says the link has nothing to apply to.
            var stored = SelectiveDraftEditor.CreateNew(Catalog);
            var states = new Dictionary<PropertyId, LinkedPropertyEditState> { [Front(1)] = LinkedPropertyEditState.Reference(36.0, VariableId.Parse(X)) };
            stored.LoadFrom(design, states, "Selectivo A");
            Assert.False(stored.Recompose());
            Assert.Equal("El vínculo de «Barandal adelante de P2» no tiene a qué aplicarse: en P2 no hay poste de adelante que suba (solo en cabecera "
                         + "formada, donde llega el fondo 1).", stored.LastError);
        }

        // ------------------------------------------------------------------ the draft

        [Fact]
        public void TheDraftWritesTheRailingItLinksAndAStructuralCabeceraIsRefusedWhileItIsLinked()
        {
            var draft = Draft(NewRack());
            Assert.Null(draft.SetLinkedSource(new[] { Front(1) }, LinkedPropertyEditState.Reference(36.0, VariableId.Parse(X)), 36.0).Error);
            Assert.True(draft.Recompose(), draft.LastError);
            Assert.Equal(36.0, draft.PostExtension(1, back: false));
            Assert.Equal(36.0, Railing(draft.Design.PostFrontExtensions, 1), 6);
            Assert.True(draft.LinkedPropertyFinalStates[Front(1)].IsReference);

            var structural = RackHeaderPosts.For(Catalog, FrameConstruction.StructuralBolted).First();
            var refused = draft.ChangeHeaderType(FrameConstruction.StructuralBolted, structural, new RackHeaderTypeMemory(), out var change);
            Assert.StartsWith(SelectiveDraftEditor.StructuralRailingText + " Barandal adelante de P2: lo gobierna ", refused.Error);
            Assert.EndsWith("desvincúlalo.", refused.Error);
            Assert.Null(change);
            Assert.Equal(FrameConstruction.Formed, draft.HeaderConstruction);

            // Unlinked, the railing is a number again, and the cabecera may be structural.
            Assert.Null(draft.Unlink(new[] { Front(1) }).Error);
            Assert.Null(draft.ChangeHeaderType(FrameConstruction.StructuralBolted, structural, new RackHeaderTypeMemory(), out _).Error);
            Assert.True(draft.Recompose(), draft.LastError);
            Assert.Empty(draft.ElementsOf(SelectiveElementMeasures.RailingFront, new[] { SelectivePlace.FrontPost(1) }));
        }

        [Fact]
        public void ARailingThatLeavesWithItsPostTakesItsLink()
        {
            // The last post line leaves when a variable of number takes a front away: its railing leaves with it.
            var design = NewRack();
            var fronts = design.Bays.Count;
            var rack = Rack(design, RackA, (Front(fronts).Value, X), ("selective.fondo.fronts@1", H));
            var registry = G9ContractTestSupport.Registry(G9ContractTestSupport.Literal(X, "BARANDAL", 36.0), LinkedNumberTests.NumberJson(H, "N", fronts - 1));

            var resolution = new SelectiveEffectiveDesignResolver().Resolve(rack, registry, Context);
            Assert.True(resolution.IsSuccess, resolution.Error);
            Assert.Equal(fronts - 1, resolution.Design.Bays.Count);
            var next = SelectiveStructureCounts.Follow(rack, resolution.Design, Context);
            Assert.Equal(new[] { "selective.fondo.fronts@1" }, next.PropertyValues.Keys);
        }
    }
}
