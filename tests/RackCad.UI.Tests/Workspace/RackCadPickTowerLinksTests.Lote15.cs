#nullable enable
using System.Linq;
using RackCad.Application.Persistence;
using RackCad.Application.ProjectVariables;
using RackCad.UI.VentanaRackCad;
using RackCad.Domain.Systems.Shared;
using Xunit;
using static RackCad.UI.Tests.SelectiveWindowFixtures;

namespace RackCad.UI.Tests
{
    /// <summary>I-79 Lote 15: the dimensions of the tower take variables, as in the Dinámico.</summary>
    public sealed partial class RackCadPickTowerLinksTests
    {
        private static ProjectVariablesReadResult DimensionsRegister(string detail, bool lateral)
            => Variables(Variable(1, "COTAS", VariableType.ChoiceDimensions, null, detail), Variable(2, "SI", VariableType.Boolean, lateral ? 1.0 : 0.0));

        // The review of the dimensions (m-3.2): «Cotas» and a box of «Mostrar cotas en» with a variable follow it, are not written by hand meanwhile, and
        // follow it again when the register changes; the list keeps its item.
        [Fact]
        public void TheDimensionsAndTheirBoxesFollowTheirVariables()
        {
            var page = new Rig().New(DimensionsRegister("Detailed", false));
            var list = Assert.Single(page.DimensionChoices);
            list.SelectedValue = list.Options.Single(option => option.Label == SelectiveLinkedFieldItem.OpenText).Value;
            list.Variable.Type("=COTAS");
            Assert.True(list.Variable.CommitByEnter(), list.Variable.Error);
            Assert.Equal(DimensionDetail.Detailed, page.Rack!.Dimensions);
            Assert.Same(list, Assert.Single(page.DimensionChoices));

            Assert.True(page.CanWriteDimensionsLateral);
            page.DimensionsLateralLink.Open();
            page.DimensionsLateralLink.Type("=SI");
            Assert.True(page.DimensionsLateralLink.CommitByEnter(), page.DimensionsLateralLink.Error);
            Assert.Equal((false, false, true, true), (page.CanWriteDimensionsLateral, page.DimensionsLateral, page.DimensionsFrontal, page.DimensionsPlanta));
            Assert.Equal((DimensionViewVisibility?)(DimensionViewVisibility.Frontal | DimensionViewVisibility.Planta), page.Rack!.DimensionViews);
            Assert.True(page.CanWriteDimensionsFrontal); // only the boxes with a variable
            page.DimensionsPlantaLink.Open();
            page.DimensionsPlantaLink.Type("=SI");
            Assert.True(page.DimensionsPlantaLink.CommitByEnter(), page.DimensionsPlantaLink.Error);
            Assert.Equal((false, false, true), (page.CanWriteDimensionsPlanta, page.DimensionsPlanta, page.CanWriteDimensionsFrontal));

            // The box of the reinforcement of «Avanzado», the same.
            Assert.True(page.CanWriteReinforced);
            page.ReinforcedLink.Open();
            page.ReinforcedLink.Type("=SI");
            Assert.True(page.ReinforcedLink.CommitByEnter(), page.ReinforcedLink.Error);
            Assert.Equal((false, false), (page.CanWriteReinforced, page.DerivedPostReinforced));

            // The register changes: the tower and the page follow it.
            page.TakeVariables(DimensionsRegister("Minimal", true), Session);
            Assert.Equal((DimensionDetail.Minimal, true, true, true), (page.Rack!.Dimensions, page.DimensionsLateral, page.DimensionsPlanta, page.DerivedPostReinforced));
            Assert.Same(list, Assert.Single(page.DimensionChoices));
            Assert.Equal("Minimal", list.ValueInForce);
        }
    }
}
