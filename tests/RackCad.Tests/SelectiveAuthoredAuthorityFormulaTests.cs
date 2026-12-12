using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json;
using System.Text.Json.Nodes;
using RackCad.Application.Expressions;
using RackCad.Application.Persistence;
using RackCad.Application.ProjectVariables;
using RackCad.Application.Systems.Shared;
using RackCad.Application.Units;
using RackCad.Application.VentanaRackCad;
using Xunit;
using static RackCad.Tests.G8ContractTestSupport;
using Fixture = RackCad.Tests.PostPeralteCommitFixture;

namespace RackCad.Tests
{
    /// <summary>
    /// I-74 Lote 03, amendment A-1 (P-L03-49): two views of a rack that only differ in the formula of a link are NOT the same authority. The
    /// comparison was structural over a serialization that reduced a formula to the shape of its tree, so «=A+1» and «=B+2» read as equal.
    /// The same formula, in memory or read back from the drawing, is still one authority.
    /// </summary>
    public class SelectiveAuthoredAuthorityFormulaTests
    {
        private const string Rack = Fixture.RackA;
        private const string ClearanceToken = ProjectPropertyIds.SelectiveVerticalClearanceToken;
        private const string ToleranceToken = ProjectPropertyIds.SelectivePalletToleranceToken;

        private static readonly SelectivePalletDesignStore Store = new SelectivePalletDesignStore();

        private static BoundExpression Formula(string id, double number, BoundBinaryOperator binaryOperator = BoundBinaryOperator.Add, LengthUnit? unit = null)
            => BoundExpression.Binary(binaryOperator, BoundExpression.Reference(SymbolId.ProjectVariable(id)), BoundExpression.Number(number, unit));

        private static SelectivePalletDesignDocument Drawn(BoundExpression formula)
        {
            var document = Fixture.Rack(Fixture.SplitDesign(Fixture.Catalog()), Rack);
            document.PropertyValues = new Dictionary<string, SelectivePropertyValueDocument> { [ClearanceToken] = SelectivePropertyValueDocument.FromExpression(formula) };
            return document;
        }

        /// <summary>The document as the drawing holds it: written by the store, which seals its schema.</summary>
        private static string Saved(BoundExpression formula) => Store.Serialize(Drawn(formula));

        private static SelectivePalletDesignDocument Read(string json) => Store.Deserialize(json);

        /// <summary>Two formulas with the same shape of tree that are not the same formula.</summary>
        private static (BoundExpression One, BoundExpression Other) Pair(string difference) => difference switch
        {
            "another variable" => (Formula(IdA, 1), Formula(IdB, 1)),
            "another number" => (Formula(IdA, 1), Formula(IdA, 2)),
            "another operator" => (Formula(IdA, 1), Formula(IdA, 1, BoundBinaryOperator.Subtract)),
            _ => throw new ArgumentOutOfRangeException(nameof(difference), difference, null),
        };

        // A and B are both worth 5, so «=A+1» and «=B+1» give the same effective value: only the formula tells them apart.
        private static ProjectVariablesReadResult Register() => ProjectVariablesReadResult.Readable(ReadRegistry(RegistryJson(
            VariableJson(IdA, "Holgura A", LiteralDefinition(5.0)),
            VariableJson(IdB, "Holgura B", LiteralDefinition(5.0)))));

        private static IReadOnlyList<RackSiblingView> Views(params string[] designs) => designs.Select((design, i) => new RackSiblingView("DEF-" + i,
            new RackEmbedDocument
            {
                Kind = RackEmbedDocument.KindSelective,
                View = i == 0 ? RackEmbedDocument.ViewFrontal : RackEmbedDocument.ViewPlanta,
                Id = Rack,
                Name = "Selectivo A",
                Design = design,
            })).ToList();

        [Theory]
        [InlineData("another variable")]
        [InlineData("another number")]
        [InlineData("another operator")]
        public void TwoFormulasOfTheSameShapeAreNotTheSameAuthority(string difference)
        {
            var (one, other) = Pair(difference);

            Assert.False(SelectiveAuthoredAuthority.IsSameAuthority(new[] { Drawn(one), Drawn(other) }));
            Assert.False(SelectiveAuthoredAuthority.IsSameAuthority(new[] { Read(Saved(one)), Read(Saved(other)) }));

            var authority = SelectiveAuthoredAuthority.Resolve(Rack, new[] { Fixture.View(Read(Saved(one))), Fixture.View(Read(Saved(other))) });
            Assert.Equal(AuthoredAuthorityOutcome.Divergent, authority.Outcome);
            Assert.Null(authority.Authored);
        }

        // With an explicit unit, the schema already sealed and data this build does not know: in the root, and in the entry of a link to a
        // variable, because the store refuses it in the one of a formula.
        [Fact]
        public void TheSameFormulaInMemoryAndReadBackIsOneAuthority()
        {
            var sealedOnce = Read(Saved(Formula(IdA, 2, unit: LengthUnit.Foot)));
            using (var unknown = JsonDocument.Parse("{\"b\":1,\"a\":[true,null]}"))
            {
                sealedOnce.ExtensionData = new Dictionary<string, JsonElement> { ["futuro"] = unknown.RootElement.Clone() };
                var linked = SelectivePropertyValueDocument.ToProjectVariable(IdB);
                linked.ExtensionData = new Dictionary<string, JsonElement> { ["nota"] = unknown.RootElement.Clone() };
                sealedOnce.PropertyValues[ToleranceToken] = linked;
            }

            var readBack = Read(Store.Serialize(sealedOnce));

            Assert.NotSame(sealedOnce.PropertyValues[ClearanceToken].Expression, readBack.PropertyValues[ClearanceToken].Expression);
            Assert.Single(readBack.PropertyValues[ToleranceToken].ExtensionData);
            Assert.Single(readBack.ExtensionData);
            Assert.True(SelectiveAuthoredAuthority.IsSameAuthority(new[] { sealedOnce, readBack }));
            Assert.True(SelectiveAuthoredAuthority.Resolve(Rack, new[] { Fixture.View(sealedOnce), Fixture.View(readBack) }).IsSingle);
        }

        [Fact]
        public void TheOrderOfTheMembersOfTheFileDoesNotMatter()
        {
            var json = Saved(Formula(IdA, 2, unit: LengthUnit.Foot));
            var reordered = Reversed(JsonNode.Parse(json)).ToJsonString();

            Assert.NotEqual(JsonNode.Parse(json).ToJsonString(), reordered);
            Assert.True(SelectiveAuthoredAuthority.IsSameAuthority(new[] { Read(json), Read(reordered) }));
        }

        // ------------------------------------------------------------------ the confirmation of a write of the window

        [Fact]
        public void TwoIdenticalViewsConfirmTheWrite()
        {
            var json = Saved(Formula(IdA, 1));

            var confirmed = RackDoorRules.ConfirmSelectiveWrite(8, Rack, json, true, Views(json, json), Register());

            Assert.NotNull(confirmed);
            Assert.Equal(6.0, confirmed.EffectiveDesign().VerticalClearance);
        }

        [Theory]
        [InlineData("only the second view")]
        [InlineData("every view")]
        public void AViewWithAnotherFormulaConfirmsNothing(string where)
        {
            var saved = Saved(Formula(IdA, 1));
            var other = Saved(Formula(IdB, 1));
            var views = where == "every view" ? Views(other, other) : Views(saved, other);

            // The other formula opens and is worth the same: nothing but the formula can refuse it.
            Assert.Equal(6.0, RackDoorRules.ConfirmSelectiveWrite(8, Rack, other, true, Views(other, other), Register()).EffectiveDesign().VerticalClearance);
            Assert.Null(RackDoorRules.ConfirmSelectiveWrite(8, Rack, saved, true, views, Register()));
        }

        // The same JSON with the members of every object in the opposite order; the order of a list is data and stays.
        private static JsonNode Reversed(JsonNode node) => node switch
        {
            JsonObject json => new JsonObject(json.Reverse().Select(pair => KeyValuePair.Create(pair.Key, Reversed(pair.Value)))),
            JsonArray list => new JsonArray(list.Select(Reversed).ToArray()),
            _ => node?.DeepClone(),
        };
    }
}
