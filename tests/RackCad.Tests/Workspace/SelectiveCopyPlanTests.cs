using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json;
using RackCad.Application.Catalogs;
using RackCad.Application.Expressions;
using RackCad.Application.Persistence;
using RackCad.Application.ProjectVariables;
using RackCad.Application.Systems.Selective;
using RackCad.Application.VentanaRackCad;
using RackCad.Domain.Systems.Selective;
using Xunit;
using static RackCad.Tests.G8ContractTestSupport;
using Fixture = RackCad.Tests.PostPeralteCommitFixture;
using Racks = RackCad.Tests.VariablesNoticesTests;

namespace RackCad.Tests
{
    /// <summary>
    /// I-74 Lote 03 G2 (Proposal V3 §6.4; CD-L03-92, 94; AR-L03-25): the copy «Duplicar» and «Volver a abrir» take of a new Selectivo. It keeps
    /// every link of its document with the values in force, or there is no copy and it says why. The variable H governs the horizontal
    /// clearance, V the vertical one and X the peralte of the posts.
    /// </summary>
    public class SelectiveCopyPlanTests
    {
        private const string CopyId = Fixture.RackB;
        private const string X = IdA;
        private const string H = IdB;
        private const string V = IdC;
        private const string PeralteToken = ProjectPropertyIds.SelectivePostPeralteToken;
        private const string ToleranceToken = ProjectPropertyIds.SelectivePalletToleranceToken;
        private const string ClearanceToken = ProjectPropertyIds.SelectiveVerticalClearanceToken;

        private static readonly SelectivePalletDesignStore Store = new SelectivePalletDesignStore();

        private static RackCatalog Catalog => LinkedPropertyContractCases.Catalog;

        private static SelectiveLinkedContext Context => SelectiveLinkedContext.Of(Catalog);

        /// <summary>Posts and largueros only: with no overhang of the ménsula, every intermediate post of a split takes less.</summary>
        private static RackCatalog WithoutOverhang() => new RackCatalog { PostProfiles = Catalog.PostProfiles, BeamProfiles = Catalog.BeamProfiles };

        private static ProjectVariablesReadResult Register(double x = 3.0, double h = 4.0, double v = 6.0)
            => ProjectVariablesReadResult.Readable(ReadRegistry(RegistryJson(
                VariableJson(X, "Peralte", LiteralDefinition(x)),
                VariableJson(H, "Holgura de tarima", LiteralDefinition(h)),
                VariableJson(V, "Holgura entre niveles", LiteralDefinition(v)))));

        /// <summary>The draft over <paramref name="carrier"/> as it was resolved with <paramref name="then"/> and <paramref name="products"/>.</summary>
        private static SelectiveDraftSnapshot Draft(SelectivePalletDesignDocument carrier, ProjectVariablesReadResult then, RackCatalog products = null)
        {
            var open = SelectiveEditorOpen.Resolve(carrier, then);
            Assert.True(open.IsOpen, open.Error);
            var json = Store.Serialize(SelectivePalletDesignDocument.From(open.Design, null, null));
            var system = new SelectiveGeometryResolver().Resolve(Store.Deserialize(json).ToDomain(), products ?? Catalog);
            return new SelectiveDraftSnapshot(json, carrier.Name, open.Design, system, open.LinkedPropertyStates, null, carrier, products ?? Catalog);
        }

        /// <summary>The plan of a copy with a new identity and no name; asking for it changes nothing of the original.</summary>
        private static SelectiveCopyPlan Copy(SelectiveDraftSnapshot original, ProjectVariablesReadResult now, SelectiveLinkedContext context = null)
        {
            var before = Store.Serialize(original.Carrier);
            var plan = SelectiveDoorInsertion.PlanCopy(original, CopyId, null, now, context ?? Context);
            Assert.Equal(before, Store.Serialize(original.Carrier));
            return plan;
        }

        private static string Json(object value) => JsonSerializer.Serialize(value);

        private static Dictionary<string, JsonElement> Unknown(string name) => new() { [name] = JsonSerializer.SerializeToElement("kept") };

        private static void AssertNotCopied(SelectiveCopyPlan plan, params string[] reason)
        {
            Assert.False(plan.CanCopy, "A refusal was expected and it was copied.");
            Assert.Null(plan.Document);
            Assert.Null(plan.Read);
            Assert.All(reason, part => Assert.Contains(part, plan.Reason));
        }

        [Theory]
        [InlineData("a reference")]
        [InlineData("a formula")]
        [InlineData("no link")]
        public void ACopyKeepsItsLinks(string source)
        {
            var carrier = Fixture.Rack(Racks.Design(), Fixture.RackA, source == "no link" ? Array.Empty<(string, string)>() : new[] { (ToleranceToken, H) });
            if (source == "a formula")
                carrier.PropertyValues[ToleranceToken] = SelectivePropertyValueDocument.FromExpression(BoundExpression.Binary(BoundBinaryOperator.Add,
                    BoundExpression.Reference(SymbolId.ProjectVariable(H)), BoundExpression.Number(1.0)));

            var original = Draft(carrier, Register());

            var plan = Copy(original, Register());

            Assert.True(plan.CanCopy, plan.Reason);
            if (source == "no link") // the document of before this lote
                Assert.Equal(Store.Serialize(SelectivePalletDesignDocument.From(original.Design, CopyId, null)), Store.Serialize(plan.Document));
            Assert.Equal(CopyId, plan.Document.Id);
            Assert.Null(plan.Document.Name);
            Assert.Equal(Json(carrier.PropertyValues), Json(plan.Document.PropertyValues));
            Assert.NotNull(plan.Read);
            Assert.True(plan.Read.Opens, plan.Read.Reason);
            Assert.Equal(source != "no link", plan.Read.IsLinked(ProjectPropertyIds.SelectivePalletTolerance));
            Assert.Null(plan.Notice);
        }

        [Fact]
        public void ACopyTakesTheValuesInForceAndSaysWhatChanged()
        {
            var carrier = Fixture.Rack(Racks.Design(), Fixture.RackA, (ToleranceToken, H), (ClearanceToken, V));

            var plan = Copy(Draft(carrier, Register()), Register(h: 5.5));

            Assert.True(plan.CanCopy, plan.Reason);
            Assert.NotNull(plan.Read);
            Assert.Equal((5.5, 6.0), (plan.Read.EffectiveDesign().PalletTolerance, plan.Read.EffectiveDesign().VerticalClearance));
            Assert.Equal(4.0, plan.Document.PalletTolerance); // the frozen literal stays behind its link
            Assert.Contains("«Holgura horizontal» pasó de 4 a 5.5 in.", plan.Notice);
            Assert.DoesNotContain("Holgura vertical", plan.Notice);
        }

        [Theory]
        [InlineData("a variable that is gone")]
        [InlineData("a broken formula")]
        [InlineData("a value out of its domain")]
        public void ALinkThatCannotBeAccreditedIsNotCopied(string cause)
        {
            var carrier = Fixture.Rack(Racks.Design(), Fixture.RackA, (ToleranceToken, H));
            if (cause == "a value out of its domain") // a variable is always above zero, so the rack reads «=H-100»
                carrier.PropertyValues[ToleranceToken] = SelectivePropertyValueDocument.FromExpression(BoundExpression.Binary(BoundBinaryOperator.Subtract,
                    BoundExpression.Reference(SymbolId.ProjectVariable(H)), BoundExpression.Number(100.0)));
            var then = Register(h: cause == "a value out of its domain" ? 104.0 : 4.0);
            var now = cause switch
            {
                "a variable that is gone" => ProjectVariablesReadResult.Absent(),
                "a broken formula" => ProjectVariablesReadResult.Readable(
                    ReadRegistry(RegistryJson(VariableJson(H, "Holgura de tarima", ExpressionDefinition(Reference(Fixture.Missing)))))),
                _ => Register(h: 99.0),
            };

            var plan = Copy(Draft(carrier, then), now);

            // The cause is the one the copy itself would give when it is opened, without an identity the user has never seen.
            (carrier.Id, carrier.Name) = (CopyId, null);
            AssertNotCopied(plan);
            Assert.Equal(SelectiveEditorOpen.Resolve(carrier, now).Error.Replace("El rack " + CopyId, "El rack")
                + " Para seguir, desvincula «Holgura horizontal».", plan.Reason);
            Assert.DoesNotContain(CopyId, plan.Reason);
        }

        /// <summary>CD-L03-104: with two links, the way out names the one that fails.</summary>
        [Theory]
        [InlineData(true, "«Holgura horizontal»")]
        [InlineData(false, "«Holgura vertical»")]
        public void ARefusedLinkOfACopyNamesTheFieldToUnlink(bool horizontal, string field)
        {
            var carrier = Fixture.Rack(Racks.Design(), Fixture.RackA, (ToleranceToken, H), (ClearanceToken, V));
            var now = ProjectVariablesReadResult.Readable(ReadRegistry(RegistryJson(horizontal
                ? VariableJson(V, "Holgura entre niveles", LiteralDefinition(6.0))
                : VariableJson(H, "Holgura de tarima", LiteralDefinition(4.0)))));

            var plan = Copy(Draft(carrier, Register()), now);

            AssertNotCopied(plan);
            Assert.EndsWith(" Para seguir, desvincula " + field + ".", plan.Reason);
        }

        [Fact]
        public void AHalfFrontThatStopsFittingIsNotCopiedAndIsNamed()
        {
            var original = Draft(Fixture.Rack(Fixture.SplitDesign(Catalog), Fixture.RackA, (PeralteToken, X)), Register());

            AssertNotCopied(Copy(original, Register(x: 4.0)), "F1", "No cabe: los tramos suman");
            Assert.True(Copy(original, Register(x: 3.5)).CanCopy); // it keeps fitting
        }

        [Fact]
        public void AHalfFrontThatAlreadyDidNotFitDoesNotStopTheCopy()
        {
            var original = Draft(Fixture.Rack(Fixture.SplitDesign(Catalog), Fixture.RackA, (PeralteToken, X)), Register(x: 4.0));
            Assert.Single(SelectiveSplitFitGuard.NotFitting(SelectiveSplitFitGuard.Fit(original.System, Catalog)));

            var plan = Copy(original, Register(x: 4.5));

            Assert.True(plan.CanCopy, plan.Reason);
            Assert.NotNull(plan.Read);
            Assert.Equal(4.5, plan.Read.EffectiveDesign().PostPeralte);
        }

        [Fact]
        public void TheOriginalIsMeasuredWithItsProductsAndTheCopyWithTheOnesInForce()
        {
            var old = WithoutOverhang();
            var carrier = Fixture.Rack(Fixture.SplitDesign(old), Fixture.RackA, (PeralteToken, X));
            Assert.Single(SelectiveSplitFitGuard.NotFitting(Fixture.FitOf(carrier.ToDomain(), Catalog)));

            AssertNotCopied(Copy(Draft(carrier, Register(), old), Register()), "F1");

            // Already whole with the products of the original: nothing stops fitting.
            var plan = Copy(Draft(carrier, Register()), Register());
            Assert.True(plan.CanCopy, plan.Reason);
        }

        [Fact]
        public void TheCopyKeepsUnknownDataAndTheRawFrozenLiteral()
        {
            var carrier = Fixture.Rack(Racks.Design(horizontal: 4.1234567), Fixture.RackA, (ToleranceToken, H));
            carrier.ExtensionData = Unknown("ofTheRoot");
            carrier.PropertyValues[ToleranceToken].ExtensionData = Unknown("ofTheEntry");
            var expected = Store.Deserialize(Store.Serialize(carrier));
            (expected.Id, expected.Name) = (CopyId, null);

            var plan = Copy(Draft(carrier, Register()), Register(h: 5.0));

            Assert.True(plan.CanCopy, plan.Reason);
            Assert.Equal(Store.Serialize(expected), Store.Serialize(plan.Document));
        }

        [Theory]
        [InlineData(false)]
        [InlineData(true)]
        public void ACopyWithoutLinksIsBornWithoutARegister(bool read)
        {
            var register = read ? ProjectVariablesReadResult.IncompatibleMajor("El registro es de otra versión.") : null;
            var carrier = Fixture.Rack(Racks.Design(), Fixture.RackA, (ToleranceToken, H));
            carrier.ExtensionData = Unknown("ofTheRoot");

            // The user took the link away in the editor: the carrier still has its entry.
            var linked = Draft(carrier, Register(h: 5.0));
            var original = linked with { LinkedPropertyFinalStates = LiteralsOf(linked.Design) };
            var plan = Copy(original, register);

            Assert.True(plan.CanCopy, plan.Reason);
            Assert.Null(plan.Read);
            Assert.Equal("kept", Assert.Contains("ofTheRoot", plan.Document.ExtensionData ?? new Dictionary<string, JsonElement>()).GetString());
            Assert.Empty(plan.Document.PropertyValues ?? new Dictionary<string, SelectivePropertyValueDocument>());
            Assert.Equal((CopyId, null, 5.0), (plan.Document.Id, plan.Document.Name, plan.Document.PalletTolerance));

            // The guard does not need the register either.
            var old = WithoutOverhang();
            AssertNotCopied(Copy(Draft(Fixture.Rack(Fixture.SplitDesign(old), Fixture.RackA), Register(), old), register), "F1");
        }

        private static IReadOnlyDictionary<PropertyId, LinkedPropertyEditState> LiteralsOf(SelectivePalletDesign design)
            => new Dictionary<PropertyId, LinkedPropertyEditState>
            {
                [ProjectPropertyIds.SelectiveVerticalClearance] = LinkedPropertyEditState.Literal(design.VerticalClearance),
                [ProjectPropertyIds.SelectivePalletTolerance] = LinkedPropertyEditState.Literal(design.PalletTolerance),
                [ProjectPropertyIds.SelectivePostPeralte] = LinkedPropertyEditState.Literal(design.PostPeralte),
            };

        [Fact]
        public void WithoutACatalogNothingIsCopied()
        {
            foreach (var products in new[] { null, new RackCatalog() })
            foreach (var links in new[] { Array.Empty<(string, string)>(), new[] { (ToleranceToken, H) } })
            {
                var plan = Copy(Draft(Fixture.Rack(Racks.Design(), Fixture.RackA, links), Register()), Register(), SelectiveLinkedContext.Of(products));

                AssertNotCopied(plan);
                Assert.Equal(SelectiveSplitFitGuard.MissingCatalogText, plan.Reason);
            }
        }

        [Fact]
        public void AnOriginalWithNoProductsToMeasureItIsNotCopied()
        {
            var original = Draft(Fixture.Rack(Racks.Design(), Fixture.RackA), Register()) with { Products = new RackCatalog() };

            AssertNotCopied(Copy(original, Register()), "No se pudo comprobar que los medios frentes sigan cabiendo: ");
        }

        /// <summary>CD-L03-82. With no profile for its separator, only the name of the post of a short clear cannot be built.</summary>
        [Theory]
        [InlineData("a low cabecera", 24.0)]
        [InlineData("a measure that throws", 4.0)]
        public void TheNoticesOfACopyNeverStopIt(string notice, double after)
        {
            var low = notice == "a low cabecera";
            var products = low ? Catalog : Racks.WithoutStructuralSeparator();
            var carrier = Fixture.Rack(low ? Racks.WithCabecera(Racks.Design()) : Racks.WithDeflectors(Racks.Structural()), Fixture.RackA, (ClearanceToken, V));
            if (!low) carrier.SchemaVersion = SelectivePalletDesignDocument.StructuralSchemaVersion;

            var plan = Copy(Draft(carrier, Register(), products), Register(v: after), SelectiveLinkedContext.Of(products));

            Assert.True(plan.CanCopy, plan.Reason);
            Assert.NotNull(plan.Notice);
            Assert.StartsWith("«Holgura vertical» pasó de 6 a " + after + " in. ", plan.Notice);
            Assert.Contains(low ? Racks.LowCabecera : SelectiveChangeReview.UnverifiedText, plan.Notice);
        }
    }
}
