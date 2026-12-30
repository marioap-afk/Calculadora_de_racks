using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json;
using RackCad.Application.Catalogs;
using RackCad.Application.Expressions;
using RackCad.Application.Persistence;
using RackCad.Application.ProjectVariables;
using RackCad.Application.Systems.Selective;
using RackCad.Application.Systems.Shared;
using RackCad.Application.VentanaRackCad;
using RackCad.Application.Workspace;
using RackCad.Domain.Systems.Selective;
using RackCad.Domain.Systems.Shared;
using Xunit;
using static RackCad.Tests.G8ContractTestSupport;
using Fixture = RackCad.Tests.PostPeralteCommitFixture;
using Racks = RackCad.Tests.VariablesNoticesTests;

namespace RackCad.Tests
{
    /// <summary>
    /// I-74 Lote 03 G2 (Proposal V3 §6.3; CD-L03-94; AR-L03-08, 21): a new Selectivo with links goes to the drawing only with the products and
    /// the exact values its draft shows, in one sealed document, and it is confirmed when that document is what is read again. The variable
    /// H governs the horizontal clearance, V the vertical one and X the peralte of the posts.
    /// </summary>
    public class SelectiveNewRackLinkedTests
    {
        private const string RackId = Fixture.RackA;
        private const string ResolvedName = "Selectivo 7";
        private const string X = IdA;
        private const string H = IdB;
        private const string V = IdC;
        private const string Other = IdD;
        private const string PeralteToken = ProjectPropertyIds.SelectivePostPeralteToken;
        private const string ToleranceToken = ProjectPropertyIds.SelectivePalletToleranceToken;
        private const string ClearanceToken = ProjectPropertyIds.SelectiveVerticalClearanceToken;

        private static readonly SelectivePalletDesignStore Store = new SelectivePalletDesignStore();

        private static readonly RackViewAddress[] Chosen =
        {
            RackViewAddress.Fondo(0), RackViewAddress.Post(0), RackViewAddress.Whole(DimensionViewKind.Planta),
        };

        private static RackCatalog Catalog => LinkedPropertyContractCases.Catalog;

        private static SelectiveLinkedContext Context => SelectiveLinkedContext.Of(Catalog);

        private static ProjectVariablesReadResult Register(double x = 3.0, double h = 4.0, double v = 6.0)
            => ProjectVariablesReadResult.Readable(ReadRegistry(RegistryJson(
                VariableJson(X, "Peralte", LiteralDefinition(x)),
                VariableJson(H, "Holgura de tarima", LiteralDefinition(h)),
                VariableJson(V, "Holgura entre niveles", LiteralDefinition(v)),
                VariableJson(Other, "Otra", LiteralDefinition(h)))));

        private static SelectivePropertyValueDocument Formula(string variable, double less)
            => SelectivePropertyValueDocument.FromExpression(BoundExpression.Binary(BoundBinaryOperator.Subtract,
                BoundExpression.Reference(SymbolId.ProjectVariable(variable)), BoundExpression.Number(less)));

        /// <summary>The document of a new rack with those links: the identity the window gave it and no name.</summary>
        private static SelectivePalletDesignDocument Carrier(SelectivePalletDesign design, params (string Token, string Variable)[] links)
        {
            var carrier = Fixture.Rack(design, RackId, links);
            carrier.Name = null;
            return carrier;
        }

        /// <summary>The request of the window for the draft over <paramref name="carrier"/>, as it was resolved with <paramref name="then"/>.</summary>
        private static SelectiveDoorWrite Write(SelectivePalletDesignDocument carrier, ProjectVariablesReadResult then)
        {
            var open = SelectiveEditorOpen.Resolve(carrier, then, Context);
            Assert.True(open.IsOpen, open.Error);
            return new SelectiveDoorWrite(9, new SessionId(7), RackId, string.Empty, open.Design, RackDoorRules.ResolveCopy(open.Design, Catalog),
                open.LinkedPropertyStates, Chosen, NewRack: true, Carrier: carrier, Products: Catalog);
        }

        private static SelectiveNewRackPlan Plan(SelectiveDoorWrite write, ProjectVariablesReadResult now, SelectiveLinkedContext context = null)
            => SelectiveDoorInsertion.PlanNewRack(write, false, context ?? Context, now, ResolvedName);

        /// <summary>The plan of a rack whose horizontal clearance is «=H», worth 4, with the read it was sealed with.</summary>
        private static SelectiveNewRackPlan Sealed(string source = "a reference", double h = 4.0)
        {
            var carrier = Carrier(Racks.Design(), (ToleranceToken, H));
            if (source == "a formula") carrier.PropertyValues[ToleranceToken] = Formula(H, 1.0);
            var plan = Plan(Write(carrier, Register(h: h)), Register(h: h));
            Assert.True(plan.CanInsert, plan.Reason);
            Assert.NotNull(plan.SealedJson);
            return plan;
        }

        private static RackSiblingView View(string designJson, int index) => new RackSiblingView("DEF-" + index, new RackEmbedDocument
        {
            Kind = RackEmbedDocument.KindSelective,
            View = index == 0 ? RackEmbedDocument.ViewFrontal : index == 1 ? RackEmbedDocument.ViewLateral : RackEmbedDocument.ViewPlanta,
            Section = index == 1 ? 0 : -1,
            Id = RackId,
            Name = ResolvedName,
            Design = designJson,
        });

        private static SelectiveDesignRead Confirm(SelectiveNewRackPlan plan, ProjectVariablesReadResult now, params string[] placed)
            => RackDoorRules.ConfirmSelectiveInsertion(9, RackId, placed.Select(View).ToList(), now, Context, plan);

        private static void AssertNothingPlaced(SelectiveNewRackPlan plan, bool reopen, params string[] reason)
        {
            Assert.False(plan.CanInsert, "A refusal was expected and it was planned.");
            Assert.Empty(plan.Views);
            Assert.Null(plan.SealedJson);
            Assert.Null(plan.Accredited);
            Assert.All(reason, part => Assert.Contains(part, plan.Reason));
            Assert.Equal(reopen, plan.StaleDraft);
            Assert.Equal(reopen, plan.Reason.Contains("«Volver a abrir»"));
            Assert.DoesNotContain(RackId, plan.Reason); // the user does not know the identity of a rack that is not in the drawing
        }

        // ------------------------------------------------------------------ the plan

        [Theory]
        [InlineData("a reference")]
        [InlineData("a formula")]
        public void ANewRackWithLinksIsPlannedWithItsSealedDocument(string source)
        {
            // A cabecera below its load and a short clear between desviadores: the draft already said both.
            var design = Racks.WithCabecera(Racks.WithDeflectors(Racks.Design(vertical: 3.0)), height: 120.0);
            var linked = Carrier(design, (ClearanceToken, V));
            if (source == "a formula") linked.PropertyValues[ClearanceToken] = Formula(V, 1.0);
            var register = Register(v: source == "a formula" ? 4.0 : 3.0);

            // The links were made in the editor: the carrier of the draft has none.
            var write = Write(linked, register) with { Carrier = SelectivePalletDesignDocument.From(design, RackId, null) };
            var plan = Plan(write, register);

            Assert.True(plan.CanInsert, plan.Reason);
            Assert.Null(plan.Reason);
            Assert.False(plan.StaleDraft);
            Assert.Equal(SelectiveDoorInsertion.DrawableViews(Chosen, write.System, Catalog), plan.Views);
            Assert.NotNull(plan.SealedJson);
            var written = Store.Deserialize(plan.SealedJson);
            Assert.Equal((RackId, ResolvedName, 3.0), (written.Id, written.Name, written.VerticalClearance));
            Assert.Equal(JsonSerializer.Serialize(linked.PropertyValues), JsonSerializer.Serialize(written.PropertyValues));
            Assert.Equal(SelectiveOpeningObservation.Observe(SelectiveEditorOpen.Resolve(written, register, Context), Context), plan.Accredited);
        }

        [Theory]
        [InlineData("unreadable")]
        [InlineData("of a future version")]
        [InlineData("ambiguous")]
        public void NothingIsPlacedWhenTheRegisterCannotBeUsed(string register)
        {
            var now = register switch
            {
                "unreadable" => ProjectVariablesReadResult.Unreadable("El registro no se pudo leer."),
                "of a future version" => ProjectVariablesReadResult.IncompatibleMajor("El registro es de otra versión."),
                _ => ProjectVariablesReadResult.Readable(ReadRegistry(RegistryJson(
                    VariableJson(H, "Holgura de tarima", LiteralDefinition(4.0)), VariableJson(H, "Holgura repetida", LiteralDefinition(4.0))))),
            };

            var plan = Plan(Write(Carrier(Racks.Design(), (ToleranceToken, H)), Register()), now);

            AssertNothingPlaced(plan, reopen: false, UsableProjectVariablesRegistry.Accredit(now).Error);
        }

        [Fact]
        public void AValueThatChangedPlacesNothingAndNamesBothValuesAndBothExits()
        {
            var one = Plan(Write(Carrier(Racks.Design(), (ToleranceToken, H)), Register(h: 3.0)), Register(h: 3.5));
            AssertNothingPlaced(one, reopen: true,
                "Pulsa «Volver a abrir» para seguir con 3.5, o desvincula «Holgura horizontal» para quedarte con 3.", "No se insertó nada.");

            var two = Plan(Write(Carrier(Racks.Design(), (ToleranceToken, H), (ClearanceToken, V)), Register()), Register(h: 5.0, v: 8.0));
            AssertNothingPlaced(two, reopen: true,
                "Pulsa «Volver a abrir» para seguir con 5 y 8, o desvincula «Holgura horizontal» y «Holgura vertical» para quedarte con 4 y 6.");
        }

        [Fact]
        public void AVariableThatNoLongerExistsOffersOnlyToUnlink()
        {
            var plan = Plan(Write(Carrier(Racks.Design(), (ToleranceToken, H)), Register()), ProjectVariablesReadResult.Absent());

            AssertNothingPlaced(plan, reopen: false, "no existe en este dibujo", "desvincula");
        }

        [Fact]
        public void ALinkOutOfItsDomainPlacesNothing()
        {
            var carrier = Carrier(Racks.Design(), (ToleranceToken, H));
            carrier.PropertyValues[ToleranceToken] = Formula(H, 100.0); // a variable is always above zero, so the rack reads «=H-100»

            AssertNothingPlaced(Plan(Write(carrier, Register(h: 104.0)), Register(h: 99.0)), reopen: false,
                LinkedPropertyDomains.Requirement(LinkedPropertyDomain.NonNegative), "desvincula");
        }

        /// <summary>CD-L03-104: the way out names the field, as the window does, and not «ese campo».</summary>
        [Theory]
        [InlineData("a variable that is gone")]
        [InlineData("a value out of its domain")]
        public void ARefusedLinkNamesTheFieldToUnlink(string cause)
        {
            var gone = cause == "a variable that is gone";
            var carrier = Carrier(Racks.Design(), (ClearanceToken, V), (ToleranceToken, H));
            if (!gone) carrier.PropertyValues[ToleranceToken] = Formula(H, 100.0);
            var now = gone
                ? ProjectVariablesReadResult.Readable(ReadRegistry(RegistryJson(VariableJson(V, "Holgura entre niveles", LiteralDefinition(6.0)))))
                : Register(h: 99.0);

            var plan = Plan(Write(carrier, Register(h: gone ? 4.0 : 104.0)), now);

            AssertNothingPlaced(plan, reopen: false);
            Assert.EndsWith(" Para insertarlo, desvincula «Holgura horizontal». No se insertó nada.", plan.Reason);
        }

        /// <summary>CD-L03-104: what is not the fault of a link has another way out.</summary>
        [Theory]
        [InlineData("a property that is not linkable")]
        [InlineData("an unreadable register")]
        [InlineData("a link of a later version")]
        public void WhatIsNotALinkOffersNoUnlinking(string cause)
        {
            var unknown = cause == "a property that is not linkable";
            var write = Write(Carrier(Racks.Design(), (ToleranceToken, H)), Register());
            if (cause == "a link of a later version") write.Carrier.PropertyValues["selective.noExiste"] = write.Carrier.PropertyValues[ToleranceToken];
            if (unknown)
                write = write with
                {
                    LinkedPropertyFinalStates = new Dictionary<PropertyId, LinkedPropertyEditState>(write.LinkedPropertyFinalStates)
                        { [PropertyId.Parse("selective.noExiste")] = LinkedPropertyEditState.Literal(1.0) },
                };

            var plan = Plan(write, cause != "an unreadable register" ? Register() : ProjectVariablesReadResult.Unreadable("El registro no se pudo leer."));

            AssertNothingPlaced(plan, reopen: false);
            Assert.DoesNotContain("desvincula", plan.Reason);
        }

        [Fact]
        public void TheSameEffectivesWithOtherProductsPlaceNothingAndOfferToReopen()
        {
            var write = Write(Carrier(Racks.Design(), (ToleranceToken, H)), Register());
            Assert.True(Plan(write, Register()).CanInsert, Plan(write, Register()).Reason);

            // The same content in another instance: the files were read again.
            var reread = new RackCatalog();
            foreach (var member in typeof(RackCatalog).GetProperties().Where(member => member.CanWrite)) member.SetValue(reread, member.GetValue(Catalog));

            var plan = Plan(write, Register(), SelectiveLinkedContext.Of(reread));

            AssertNothingPlaced(plan, reopen: true, "productos");
            Assert.DoesNotContain("desvincula", plan.Reason);
        }

        [Fact]
        public void AnEmptyCatalogSaysSoAndDoesNotOfferToReopen()
        {
            var write = Write(Carrier(Racks.Design(), (ToleranceToken, H)), Register());
            foreach (var products in new[] { null, new RackCatalog() })
            {
                var plan = Plan(write with { Products = new RackCatalog() }, Register(), SelectiveLinkedContext.Of(products));

                AssertNothingPlaced(plan, reopen: false);
                Assert.Equal(SelectiveSplitFitGuard.MissingCatalogText, plan.Reason);
            }
        }

        [Fact]
        public void AHalfFrontThatAlreadyDidNotFitDoesNotBlock()
        {
            var write = Write(Carrier(Fixture.SplitDesign(Catalog), (PeralteToken, X)), Register(x: 4.0));
            Assert.Single(SelectiveSplitFitGuard.NotFitting(SelectiveSplitFitGuard.Fit(write.System, Catalog)));

            var plan = Plan(write, Register(x: 4.0));

            Assert.True(plan.CanInsert, plan.Reason);
            Assert.NotNull(plan.SealedJson);
        }

        [Fact]
        public void ANewRackWithoutLinksKeepsThePathOfToday()
        {
            var write = Write(Carrier(Racks.Design()), Register()) with { Products = new RackCatalog() };
            Assert.False(SelectiveDoorInsertion.IsLinked(write));

            var plan = Plan(write, null);

            Assert.True(plan.CanInsert, plan.Reason);
            Assert.Equal(SelectiveDoorInsertion.DrawableViews(Chosen, write.System, Catalog), plan.Views);
            Assert.Equal((null, null, null, false), (plan.Reason, plan.SealedJson, plan.Accredited, plan.StaleDraft));

            var none = Plan(write with { InsertViews = new[] { RackViewAddress.Post(999) } }, null);
            Assert.Equal("Ninguna de las vistas elegidas se puede dibujar con el borrador: no se insertó nada.", none.Reason);
            var literal = Store.Serialize(SelectivePalletDesignDocument.From(write.Design, RackId, ResolvedName));
            Assert.NotNull(Confirm(plan, Register(), literal, literal));
            Assert.Null(Confirm(plan, Register(), Store.Serialize(Fixture.Rack(write.Design, RackId, (ToleranceToken, H)))));
        }

        // ------------------------------------------------------------------ the confirmation

        [Theory]
        [InlineData("a reference")]
        [InlineData("a formula")]
        public void TheInsertionIsConfirmedWhenTheReReadIsTheSealedOne(string source)
        {
            var plan = Sealed(source);

            var confirmed = Confirm(plan, Register(), plan.SealedJson, plan.SealedJson);

            Assert.NotNull(confirmed);
            Assert.True(confirmed.IsLinked(ProjectPropertyIds.SelectivePalletTolerance));
            Assert.Equal(ResolvedName, confirmed.Name);
            Assert.Equal(plan.Accredited, confirmed.Opening);
        }

        [Theory]
        [InlineData("a literal")]
        [InlineData("another variable")]
        [InlineData("another formula")]
        [InlineData("another design")]
        public void ALiteralAnotherVariableAnotherFormulaOrAnotherAuthorityIsNotConfirmed(string reRead)
        {
            var plan = Sealed(reRead == "another formula" ? "a formula" : "a reference");
            Assert.NotNull(Confirm(plan, Register(), plan.SealedJson));

            // Every one is worth the same as the sealed one.
            var other = Store.Deserialize(plan.SealedJson);
            if (reRead == "a literal") other.PropertyValues.Clear();
            else if (reRead == "another variable") other.PropertyValues[ToleranceToken] = SelectivePropertyValueDocument.ToProjectVariable(Other);
            else if (reRead == "another formula") other.PropertyValues[ToleranceToken] = Formula(Other, 1.0);
            else other.DrawBasePlate = !other.DrawBasePlate;

            Assert.Null(Confirm(plan, Register(), Store.Serialize(other)));
        }

        [Fact]
        public void ALinkAccreditedInThreeAndReReadInFourIsNotConfirmedAndTheTextNamesIt()
        {
            var plan = Sealed(h: 3.0);
            var answer = SelectiveDoorInsertion.AnswerForNewRack(9, RackId, 2, ResolvedName);

            Assert.Null(Confirm(plan, Register(h: 4.0), plan.SealedJson, plan.SealedJson));
            var moved = SelectiveDoorInsertion.WithMovedValue(answer, plan, Register(h: 4.0), Context);

            Assert.True(moved.Written);
            Assert.True(moved.StaleDraft);
            Assert.StartsWith(answer.Message, moved.Message);
            Assert.EndsWith("está dibujado con el valor anterior de «Holgura horizontal». Pulsa «Volver a leer del dibujo» y después «Actualizar» para redibujarlo con el vigente.", moved.Message);

            // Nothing moved, nothing placed, already confirmed or nothing sealed: the same answer.
            Assert.Equal(answer, SelectiveDoorInsertion.WithMovedValue(answer, plan, Register(h: 3.0), Context));
            var cancelled = SelectiveDoorInsertion.AnswerForNewRack(9, RackId, 0, null);
            Assert.Equal(cancelled, SelectiveDoorInsertion.WithMovedValue(cancelled, plan, Register(h: 4.0), Context));
            var confirmed = answer with { Confirmed = Confirm(plan, Register(h: 3.0), plan.SealedJson) };
            Assert.Equal(confirmed, SelectiveDoorInsertion.WithMovedValue(confirmed, plan, Register(h: 4.0), Context));
            Assert.Equal(answer, SelectiveDoorInsertion.WithMovedValue(answer, plan with { SealedJson = null, Accredited = null }, Register(h: 4.0), Context));
        }

        [Fact]
        public void APartialPlacementIsConfirmedOnTheViewsThatExist()
        {
            var plan = Sealed();
            Assert.Equal(3, plan.Views.Count);

            Assert.NotNull(Confirm(plan, Register(), plan.SealedJson));
            Assert.Null(Confirm(plan, Register()));
        }

        [Fact]
        public void EveryViewCarriesTheSealedText()
        {
            var plan = Sealed();
            var envelopes = new RackEmbedStore();

            var placed = Enumerable.Range(0, plan.Views.Count)
                .Select(i => envelopes.Deserialize(envelopes.Serialize(View(plan.SealedJson, i).Envelope)).Design).ToArray();

            Assert.All(placed, design => Assert.Equal(plan.SealedJson, design));
            Assert.Equal(plan.SealedJson, Store.Serialize(Store.Deserialize(plan.SealedJson)));
            Assert.NotNull(Confirm(plan, Register(), placed));
        }

        [Fact]
        public void TheSealedDocumentKeepsUnknownDataAndTheRawFrozenLiteral()
        {
            static Dictionary<string, JsonElement> Unknown(string name) => new() { [name] = JsonSerializer.SerializeToElement("kept") };
            var carrier = Carrier(Racks.Design(horizontal: 4.1234567), (ToleranceToken, H));
            carrier.ExtensionData = Unknown("ofTheRoot");
            carrier.PropertyValues[ToleranceToken].ExtensionData = Unknown("ofTheEntry");
            var expected = Store.Deserialize(Store.Serialize(carrier));
            expected.Name = ResolvedName;

            var plan = Plan(Write(carrier, Register(h: 5.0)), Register(h: 5.0));

            Assert.True(plan.CanInsert, plan.Reason);
            Assert.Equal(Store.Serialize(expected), plan.SealedJson);
        }

        [Fact]
        public void TwoSistersWithTheSealedFormulaConfirmAndAnotherFormulaInTheSecondDoesNot()
        {
            var plan = Sealed("a formula");
            var other = Store.Deserialize(plan.SealedJson);
            other.PropertyValues[ToleranceToken] = Formula(Other, 1.0);

            Assert.NotNull(Confirm(plan, Register(), plan.SealedJson, plan.SealedJson));
            Assert.Null(Confirm(plan, Register(), plan.SealedJson, Store.Serialize(other)));
        }
    }
}
