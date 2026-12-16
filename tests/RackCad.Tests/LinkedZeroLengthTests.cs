using System;
using System.Linq;
using RackCad.Application.ProjectVariables;
using RackCad.Application.VentanaRackCad;
using RackCad.Domain.Systems.Selective;
using Xunit;
using static RackCad.Tests.PostPeralteCommitFixture;

namespace RackCad.Tests
{
    /// <summary>
    /// I-74 Lote 18 (decisión 10 del Owner): una variable de longitud puede valer 0. Cada campo dice si le sirve: una holgura, un barandal o una
    /// defensa sí (0 es «sin él»); un peralte o una tarima no, y el borrador se rechaza diciendo cuál.
    /// </summary>
    public class LinkedZeroLengthTests
    {
        private static SelectiveLinkedContext Context => SelectiveLinkedContext.Of(LinkedPropertyContractCases.Catalog);

        private static SelectivePalletDesign Design()
        {
            var draft = SelectiveDraftEditor.CreateNew(LinkedPropertyContractCases.Catalog);
            Assert.True(draft.Recompose(), draft.LastError);
            return draft.Design;
        }

        private static ProjectVariablesBatchResult Plan(string text, params string[] tokens)
            => ProjectVariablesBatch.Plan(Read(Registry(5.0)), new[] { View(Rack(Design(), RackA, tokens.Select(token => (token, X)).ToArray())) },
                new ProjectVariablesBatchRequest(new[] { new ProjectVariableDraftRow(X, false, "Peralte", text) }, Array.Empty<string>()), Context);

        private static string Errors(ProjectVariablesBatchResult result) => string.Join(" | ", result.Errors.Select(error => error.Text));

        [Theory]
        [InlineData("0")]
        [InlineData("-0")]
        [InlineData("=3 - 3")]
        public void AVariableOfZeroGovernsAClearanceAndTakesTheRailingAway(string text)
        {
            var plan = Plan(text, "selective.palletTolerance", "selective.post.railingFront@1");
            Assert.True(plan.IsSuccess, Errors(plan));
            var rack = Assert.Single(plan.Plan.RackMutations).EffectiveOutput;
            Assert.Equal(0.0, rack.PalletTolerance);
            Assert.Equal(0.0, rack.PostFrontExtensions.ElementAtOrDefault(0));
            Assert.Equal(0.0, plan.FinalValues[X]);
            Assert.False(double.IsNegative(plan.FinalValues[X].Value));
        }

        [Theory]
        [InlineData("selective.postPeralte", "el peralte del poste")]
        [InlineData("selective.cell.palletFront@1.1.1", "el ancho de tarima de F1 · N1 del fondo 1")]
        public void AFieldThatDoesNotTakeAZeroRefusesTheDraft(string token, string field)
        {
            var refused = Plan("0", token);
            Assert.False(refused.IsSuccess);
            Assert.Equal("Rack 3f2b no se podría redibujar con este borrador: " + field + " debe ser un número mayor que cero.", Errors(refused));
        }

        [Fact]
        public void AVariableIsNeverNegative()
        {
            Assert.Equal("Tiene que ser mayor o igual que cero.", Errors(Plan("-3", "selective.palletTolerance")));
            Assert.Equal("El resultado tiene que ser mayor o igual que cero (da -1).", Plan("=2 - 3", "selective.palletTolerance").Errors[0].Text);
        }
    }
}
