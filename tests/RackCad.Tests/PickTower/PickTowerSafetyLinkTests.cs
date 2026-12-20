using System;
using System.Collections.Generic;
using System.Linq;
using RackCad.Application.Catalogs;
using RackCad.Application.Persistence;
using RackCad.Application.ProjectVariables;
using RackCad.Application.Systems.Dynamic;
using RackCad.Application.Systems.PickTower;
using RackCad.Application.Systems.Selective;
using RackCad.Application.VentanaRackCad;
using RackCad.Domain.Systems.PickTower;
using RackCad.Domain.Systems.Selective;
using Xunit;

namespace RackCad.Tests
{
    /// <summary>
    /// I-79 (Lote 10): the safety of a picking tower governed by variables, as the one of a Dinámico (I-74 Lote 16), with the rules of the tower: its
    /// ends are also beside a blank front, its floor is a level, and a side is «Lado A» or «Lado B».
    /// </summary>
    public sealed class PickTowerSafetyLinkTests
    {
        private static readonly string X = VariableId.New().Value;

        private static RackCatalog Catalog => DynamicLinkedPropertyTests.WiderCatalog;

        private static PickTowerRack Example() => PickTowerExample.Create(Catalog);

        private static PickTowerDraftEditor Draft(PickTowerRack rack = null) => new PickTowerDraftEditor(rack ?? Example(), null, () => Catalog);

        private static PropertyId P(string token) => PropertyId.Parse(token);

        private static LinkedPropertyEditState Reference()
        {
            Assert.True(VariableId.TryParse(X, out var id));
            return LinkedPropertyEditState.Reference(1.0, id);
        }

        private static string TryLink(PickTowerDraftEditor draft, double value, string token)
            => draft.RefusalOf(new[] { P(token) }, Reference(), value) ?? draft.Run(() => draft.SetSource(new[] { P(token) }, Reference(), value, "V"));

        private static PickTowerDraftEditor Link(PickTowerDraftEditor draft, double value, params string[] tokens)
        {
            foreach (var token in tokens)
            {
                Assert.Null(TryLink(draft, value, token));
                Assert.True(draft.IsLinked(P(token)), token);
            }

            return draft;
        }

        private static ProjectVariablesReadResult Registry(string json) => ProjectVariablesReadResult.Readable(G9ContractTestSupport.Registry(json));

        /// <summary>The tower with the side of its boots given by LADO, which is <see cref="Side"/>.</summary>
        internal static PickTowerRack WithBootSideOfAVariable(PickTowerRack rack) => Link(Draft(rack), Code("SideLeft"), "picktower.safety.botaLado").Rack;

        internal static ProjectVariablesReadResult Side(string text) => Registry(LinkedChoiceTests.ChoiceJson(X, "LADO", VariableType.ChoiceSide, text));

        private static ProjectVariablesReadResult Number(double value) => Registry(G9ContractTestSupport.Literal(X, "V", value));

        private static ProjectVariablesReadResult YesNo(bool value) => Registry(LinkedYesNoTests.YesNoJson(X, "LLEVA", value));

        private static double Code(string side) => ChoiceCodes.Of(side);

        private static SelectiveSafetySelection Family(PickTowerRack rack, string type) => RackCadSafetyEdit.Selected(rack.Safety, Catalog, type);

        private static PickTowerRack Resolved(PickTowerRack rack, ProjectVariablesReadResult registry)
        {
            var result = PickTowerEffectiveDesign.Resolve(rack, registry, Catalog);
            Assert.True(result.IsSuccess, result.Error);
            return result.Design;
        }

        private static int Pieces(PickTowerRack rack, string type) => new PickTowerPlans(rack, Catalog).Safety.Pieces.Count(piece => piece.ElementId == Family(rack, type).ElementId);

        // ------------------------------------------------------------------ the fields

        public static IEnumerable<object[]> Rows()
            => PickTowerLinkedProperties.Catalogue.Where(row => row.Safety != null).Select(row => new object[] { At(row).Value });

        // Each measure in an element the example has.
        private static PropertyId At(PickTowerLinkedProperty row) => row.ElementKind switch
        {
            null => row.PropertyId,
            SelectivePlaceKind.Post => SelectivePlace.Post(1).Of(row.PropertyId),
            SelectivePlaceKind.TowerPostLevel => SelectivePlace.TowerPostLevel(1, 2).Of(row.PropertyId),
            _ => SelectivePlace.TowerBed(1, 1).Of(row.PropertyId),
        };

        [Fact]
        public void TheSafetyHasTheFieldsOfTheDinamicoWithTheWordsOfTheTower()
        {
            var fields = PickTowerLinkedProperties.Catalogue.Where(row => row.Safety != null).ToList();
            Assert.Equal(DynamicLinkedProperties.Catalogue.Count(row => row.Safety != null), fields.Count);
            Assert.Equal(fields.Select(row => row.PropertyId), PickTowerLinkedProperties.Catalogue.Skip(PickTowerLinkedProperties.Catalogue.Count - fields.Count).Select(row => row.PropertyId));

            string Title(string token) => SelectiveLinkedPropertyLabels.Title(P(token));
            Assert.Equal("Desviador de P2 · piso", Title("picktower.safetyPostLevel.desviador@2.1"));
            Assert.Equal("Desviador de P2 · N2", Title("picktower.safetyPostLevel.desviador@2.3"));
            Assert.Equal("Defensa en el lado A de P1", Title("picktower.safetyPost.defensaA@1"));
            Assert.Equal("Guía de entrada de F3 · N1", Title("picktower.cell.guia@3.2"));
            Assert.Equal((SelectiveSafetyDefaults.DefensaType, (string)null),
                (PickTowerSafetyProperties.FamilyOf(P("picktower.safetyPost.defensaA@1")), PickTowerSafetyProperties.FamilyOf(PickTowerLinkedProperties.FrontWidth)));
        }

        [Theory]
        [MemberData(nameof(Rows))]
        public void EveryFieldTakesWhatItsVariableGivesAndKeepsItInTheDrawing(string token)
        {
            Assert.True(PickTowerLinkedProperties.TryGet(P(token), out var row));
            var rack = Example();
            var now = row.Read(rack, Catalog);
            Assert.True(double.IsFinite(now));
            var (given, registry) = Another(row, now);

            var draft = Link(Draft(rack), now < 0 ? 30 : now, token);
            var stored = PickTowerDesign.Read(PickTowerDesign.JsonOf(draft.Rack)).PickTower;
            Assert.Equal(new[] { token }, stored.ValueLinks.Keys);
            var before = PickTowerDesign.JsonOf(stored);

            var result = PickTowerEffectiveDesign.Resolve(stored, registry, Catalog);
            Assert.True(result.IsSuccess, token + ": " + result.Error);
            Assert.Equal(new[] { P(token) }, result.Moved);
            Assert.Equal(given, row.Read(result.Design, Catalog));
            Assert.Equal(stored.ValueLinks, result.Design.ValueLinks);
            Assert.Equal(before, PickTowerDesign.JsonOf(stored)); // what was read is not touched
            Assert.Equal(now, row.Read(rack, Catalog)); // nor the tower the draft started from

            // And on the draft, the same.
            Assert.Equal(given, Link(Draft(), given, token).ValueOf(P(token)));

            // It draws what it says: the tower of the variable is the one written by hand.
            Assert.Equal(PickTowerDesign.JsonOf(row.PutIn(Example(), given, Catalog) with { ValueLinks = PickTowerRack.NoLinks }),
                PickTowerDesign.JsonOf(result.Design with { ValueLinks = PickTowerRack.NoLinks }));
        }

        private static (double, ProjectVariablesReadResult) Another(PickTowerLinkedProperty row, double now)
        {
            if (VariableTypes.IsChoice(row.VariableType))
            {
                var text = SelectiveChoiceOffers.Options(row.VariableType, Catalog).Select(option => option.Text)
                    .First(option => !ChoiceCodes.Same(option, ChoiceCodes.TextOf(now)) && row.Refuses(ChoiceCodes.Of(option), Catalog) == null);
                return (ChoiceCodes.Of(text), Registry(LinkedChoiceTests.ChoiceJson(X, "V", row.VariableType, text)));
            }

            if (row.VariableType == VariableType.Boolean) return (now == 1.0 ? 0.0 : 1.0, YesNo(now != 1.0));
            var value = row.Domain == LinkedPropertyDomain.EvenIntegerAbove8 ? 22.0 : 0.0; // a defense of 0 is none
            return (value, Number(value));
        }

        // ------------------------------------------------------------------ the sides

        [Theory]
        [InlineData("picktower.safety.botaLado", "SideBoth", "SideAuto", "el lado general no puede ser «Automático»")]
        [InlineData("picktower.safetyPost.lateralLado@1", "SideLeft", "SideAuto", "la regla de los extremos es de todos los postes a la vez")]
        [InlineData("picktower.safety.desviadorLado", "SideBoth", "SideAuto", "el desviador no tiene lado «Automático»")]
        [InlineData("picktower.safety.desviadorLado", "SideBoth", "SideNone", "apaga sus niveles")]
        public void ASideItsFieldDoesNotHaveRefusesTheTower(string token, string now, string given, string reason)
        {
            var result = PickTowerEffectiveDesign.Resolve(Link(Draft(), Code(now), token).Rack, Side(given), Catalog);
            Assert.False(result.IsSuccess);
            Assert.Contains(reason, result.Error);
            Assert.StartsWith(SelectiveLinkedPropertyLabels.Title(P(token)), result.Error);
        }

        [Fact]
        public void TheLeftIsSideAAndTheRightIsSideB()
        {
            var rack = Link(Draft(), Code("SideBoth"), "picktower.safety.botaLado").Rack;
            foreach (var (side, face) in new[] { ("SideLeft", PickTowerSide.A), ("SideRight", PickTowerSide.B) })
            {
                var one = Resolved(rack, Side(side));
                var boots = new PickTowerPlans(one, Catalog).Safety.Pieces.Where(piece => piece.ElementId == Family(one, SelectiveSafetyDefaults.BotaType).ElementId).ToList();
                Assert.NotEmpty(boots);
                Assert.All(boots, boot => Assert.Equal(face, boot.Side));
            }
        }

        /// <summary>The rule of the ends is written line by line before one post leaves it, as by hand: the others do not change.</summary>
        [Fact]
        public void AVariableInOnePostOfTheLateralGuardKeepsTheOthers()
        {
            var plain = Example();
            var last = plain.Fronts.Count;
            SafetySide At(PickTowerRack rack, int line) => PickTowerSafetyRules.GuardAt(Family(rack, SelectiveSafetyDefaults.LateralType), rack, line);
            Assert.Equal((SafetySide.Both, SafetySide.None, SafetySide.Both), (At(plain, 0), At(plain, 1), At(plain, last)));

            var linked = Link(Draft(plain), Code("SideLeft"), "picktower.safetyPost.lateralLado@2").Rack;
            Assert.Equal((SafetySide.Both, SafetySide.Left, SafetySide.Both), (At(linked, 0), At(linked, 1), At(linked, last)));
            Assert.Equal(Pieces(plain, SelectiveSafetyDefaults.LateralType) + 1, Pieces(linked, SelectiveSafetyDefaults.LateralType));
        }

        /// <summary>A front left blank takes the post away and not its link: what it was given is still its own, so the front can be left blank.</summary>
        [Fact]
        public void APostThatLeavesWithABlankFrontKeepsItsVariable()
        {
            const string Token = "picktower.safetyPost.lateralLado@1";
            var draft = Link(Draft(), Code("SideLeft"), Token, "picktower.safetyPost.botaLado@1");
            PickTowerRack Use(PickTowerRack rack, PickTowerFrontUse use) => PickTowerEditing.WithUse(rack, new[] { 1 }, use);
            Assert.Null(draft.Change(rack => Use(rack, PickTowerFrontUse.Blank)));
            Assert.False(PickTowerLayout.LineExists(draft.Rack, 0));
            Assert.Equal((2, Code("SideLeft")), (draft.Rack.ValueLinks.Count, draft.ValueOf(P(Token))));
            Assert.Equal(SafetySide.None, PickTowerSafetyRules.GuardAt(Family(draft.Rack, SelectiveSafetyDefaults.LateralType), draft.Rack, 0)); // and nothing is drawn there
            Assert.True(PickTowerEffectiveDesign.Resolve(draft.Rack, Side("SideRight"), Catalog).IsSuccess);

            Assert.Null(draft.Change(rack => Use(rack, PickTowerFrontUse.Loaded)));
            Assert.Equal(SafetySide.Left, PickTowerSafetyRules.GuardAt(Family(draft.Rack, SelectiveSafetyDefaults.LateralType), draft.Rack, 0));
        }

        // ------------------------------------------------------------------ the defense

        [Theory]
        [InlineData(0.0, 0.0)] // 0 = no defense at that side
        [InlineData(30.0, 30.0)]
        public void ADefenseTakesItsLengthAndZeroTakesItAway(double given, double length)
        {
            var rack = Resolved(Link(Draft(), 24.0, "picktower.safetyPost.defensaA@2").Rack, Number(given));
            var defense = Family(rack, SelectiveSafetyDefaults.DefensaType);
            Assert.Equal(length, PickTowerSafetyRules.DefenseAt(defense, rack, 1, PickTowerSide.A));
            Assert.Equal(PickTowerSafetyRules.AutomaticDefense(rack, 1), PickTowerSafetyRules.DefenseAt(defense, rack, 1, PickTowerSide.B));
        }

        [Fact]
        public void UnlinkedTheDefenseIsAutomaticAgain()
        {
            var draft = Link(Draft(), 30.0, "picktower.safetyPost.defensaB@2");
            Assert.Null(draft.Run(() => draft.Unlink(new[] { P("picktower.safetyPost.defensaB@2") })));
            Assert.Empty(draft.Rack.ValueLinks);
            Assert.Equal(PickTowerSafetyRules.AutomaticDefense(draft.Rack, 1),
                PickTowerSafetyRules.DefenseAt(Family(draft.Rack, SelectiveSafetyDefaults.DefensaType), draft.Rack, 1, PickTowerSide.B));
        }

        // ------------------------------------------------------------------ the families

        /// <summary>A variant of another family would take the piece away: it is refused before it is put, and the piece stays.</summary>
        [Fact]
        public void AVariantOfAnotherFamilyIsRefused()
        {
            var botas = SelectiveChoiceOffers.Options(VariableType.ChoiceBotaVariant, Catalog);
            var rack = Link(Draft(), ChoiceCodes.Of(botas[0].Text), "picktower.safety.botaVariante").Rack;
            ProjectVariablesReadResult Variant(string text) => Registry(LinkedChoiceTests.ChoiceJson(X, "BOTA", VariableType.ChoiceBotaVariant, text));
            var other = PickTowerEffectiveDesign.Resolve(rack, Variant("GUIA_ENTRADA"), Catalog);
            Assert.False(other.IsSuccess);
            Assert.Contains("no es una variante de bota del catálogo", other.Error);
            Assert.Equal(botas[1].Text, Family(Resolved(rack, Variant(botas[1].Text)), SelectiveSafetyDefaults.BotaType).ElementId);
        }

        [Fact]
        public void AFamilyThatLeavesTakesItsLinks()
        {
            var draft = Link(Draft(), 22.0, "picktower.safety.desviadorLongitud");
            Link(draft, 1.0, "picktower.safetyPostLevel.desviador@1.1", "picktower.cell.guia@1.2");
            string Without(string type) => draft.Change(rack =>
            {
                var safety = rack.Safety.Select(selection => selection.DeepCopy()).ToList();
                RackCadSafetyEdit.Remove(safety, Catalog, type);
                return rack with { Safety = safety };
            });
            Assert.Null(Without(SelectiveSafetyDefaults.DesviadorType));
            Assert.Equal(new[] { "picktower.cell.guia@1.2" }, draft.Rack.ValueLinks.Keys);
            Assert.Null(draft.ValueOf(PickTowerSafetyProperties.DesviadorLength));

            // On reading the drawing, a link of a family the tower does not have is said, and so is one of a post that is not there.
            var gone = Link(Draft(), 22.0, "picktower.safety.desviadorLongitud").Rack with { Safety = draft.Rack.Safety };
            Assert.Contains("la torre no tiene desviadores", PickTowerEffectiveDesign.Resolve(gone, Number(22), Catalog).Error);
            var far = Link(Draft(), 1.0, "picktower.safetyPostLevel.desviador@35.1").Rack;
            Assert.Contains("P35", PickTowerEffectiveDesign.Resolve(far with { Fronts = far.Fronts.Take(3).ToList() }, YesNo(true), Catalog).Error);
        }

        [Fact]
        public void ByHandALinkedFieldIsNotChanged()
        {
            var draft = Link(Draft(), Code("SideLeft"), "picktower.safety.botaLado");
            var before = draft.Rack;
            var refusal = draft.Change(rack =>
            {
                var safety = rack.Safety.Select(selection => selection.DeepCopy()).ToList();
                RackCadSafetyEdit.SetBootGeneral(RackCadSafetyEdit.Selected(safety, Catalog, SelectiveSafetyDefaults.BotaType), SafetySide.Both);
                return rack with { Safety = safety };
            });
            Assert.Equal("Lado general de las botas: lo gobierna la variable de proyecto «V». Para cambiarlo, cambia la variable o desvincúlalo.", refusal);
            Assert.Same(before, draft.Rack);
        }

        // ------------------------------------------------------------------ with the levels and the fronts

        [Fact]
        public void TheLinksGoWithTheirLevelAndTheirPost()
        {
            var draft = Draft();
            Assert.Null(draft.Change(rack => PickTowerEditing.WithFrontCount(rack, 4)));
            Link(draft, 0.0, "picktower.safetyPostLevel.desviador@2.1", "picktower.safetyPostLevel.desviador@2.3", "picktower.safetyPostLevel.desviador@2.4", "picktower.safetyPostLevel.desviador@3.4", "picktower.cell.guia@2.4");
            Assert.Null(draft.ValueOf(P("picktower.safetyPostLevel.desviador@2.5"))); // no level over the last one
            Link(draft, 1.0, "picktower.safetyPostLevel.desviador@5.2", "picktower.cell.guia@4.2");
            Link(draft, 30.0, "picktower.safetyPost.defensaA@5");

            // Level 2 leaves: its links with it, and those over it go down one, with what they give.
            Assert.Null(draft.RemoveLevel(2, rack => PickTowerEditing.WithLevelRemoved(rack, 2)));
            Assert.Equal(new[]
                {
                    "picktower.cell.guia@2.3", "picktower.cell.guia@4.2", "picktower.safetyPost.defensaA@5", "picktower.safetyPostLevel.desviador@2.1",
                    "picktower.safetyPostLevel.desviador@2.3", "picktower.safetyPostLevel.desviador@3.3", "picktower.safetyPostLevel.desviador@5.2",
                },
                draft.Rack.ValueLinks.Keys.OrderBy(key => key, StringComparer.Ordinal));
            Assert.Equal((0.0, 0.0, 1.0), (draft.ValueOf(P("picktower.safetyPostLevel.desviador@2.3")), draft.ValueOf(P("picktower.cell.guia@2.3")),
                draft.ValueOf(P("picktower.safetyPostLevel.desviador@5.2"))));

            // The last front leaves with its post and its cells.
            Assert.Null(draft.Change(rack => PickTowerEditing.WithFrontCount(rack, 3)));
            Assert.Equal(new[] { "picktower.cell.guia@2.3", "picktower.safetyPostLevel.desviador@2.1", "picktower.safetyPostLevel.desviador@2.3", "picktower.safetyPostLevel.desviador@3.3" },
                draft.Rack.ValueLinks.Keys.OrderBy(key => key, StringComparer.Ordinal));
        }

        // ------------------------------------------------------------------ the catalog

        /// <summary>Only a tower whose safety a variable governs asks for the catalog; with none, that one says why, and nothing is written over it.</summary>
        [Fact]
        public void WithNoCatalogOnlyASafetyOfAVariableIsNotRead()
        {
            var width = Link(Draft(), 50, "picktower.frontWidth").Rack;
            Assert.Equal(51, PickTowerEffectiveDesign.Resolve(width, Number(51), null).Design.FrontWidth);
            var side = Link(Draft(), Code("SideLeft"), "picktower.safety.botaLado").Rack;
            Assert.Contains("Sin el catálogo", PickTowerEffectiveDesign.Resolve(side, Side("SideBoth"), null).Error);

            var draft = new PickTowerDraftEditor(side);
            Assert.False(draft.IsLinked(P("picktower.safety.botaLado"))); // not read, so never with a value that nobody gave
            Assert.Null(draft.Change(rack => rack with { PalletFront = 41 }));
            Assert.Equal(side.ValueLinks, draft.Rack.ValueLinks);
        }

        // ------------------------------------------------------------------ inside the drawing

        [Fact]
        public void ChangingTheVariableRedrawsTheTowerWithItsSafety()
        {
            var rack = Link(Draft(), Code("SideLeft"), "picktower.safety.botaLado").Rack;
            var entry = ProjectVariableScanProjection.Project("view-1",
                new RackEmbedDocument { Kind = RackEmbedDocument.KindPickTower, Id = G9ContractTestSupport.RackA, Name = "Torre A", View = "cara", Section = 0, Design = PickTowerDesign.JsonOf(rack) }, 1);
            var result = ProjectVariablesBatch.Plan(Side("SideLeft"), new[] { entry },
                new ProjectVariablesBatchRequest(new[] { new ProjectVariableDraftRow(X, false, "LADO", "SideBoth", Type: VariableType.ChoiceSide) }, Array.Empty<string>()),
                SelectiveLinkedContext.Of(Catalog));
            Assert.True(result.IsSuccess, string.Join(" | ", result.Errors.Select(error => error.Text)));
            var output = Assert.Single(result.Plan.LinkedMutations).Output.PickTower;
            Assert.Equal(SafetySide.Both, RackCadSafetyEdit.BootGeneral(Family(output, SelectiveSafetyDefaults.BotaType)));
            Assert.True(Pieces(output, SelectiveSafetyDefaults.BotaType) > Pieces(rack, SelectiveSafetyDefaults.BotaType));

            // «Insertar» and «Actualizar» with the variable as it is now, and as it is not.
            Assert.Null(RackDoorRules.PickTowerWriteRefusal(rack, Side("SideLeft"), Catalog));
            Assert.Contains("ado general de las botas", RackDoorRules.PickTowerWriteRefusal(rack, Side("SideBoth"), Catalog));
            PickTowerUpdatePlan Update(string side) => PickTowerEditRules.PlanWrite(G9ContractTestSupport.RackA, rack, null,
                new[] { new RackEmbedDocument { Kind = RackEmbedDocument.KindPickTower, Id = G9ContractTestSupport.RackA, Name = "Torre A", View = "cara", Section = 0, Design = PickTowerDesign.JsonOf(rack) } },
                Side(side), Catalog);
            Assert.True(Update("SideLeft").CanWrite, Update("SideLeft").Reason);
            Assert.Contains("ado general de las botas", Update("SideBoth").Reason);
        }
    }
}
