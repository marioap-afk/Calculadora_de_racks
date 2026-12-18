using System;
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
    /// I-74 Lote 18: the sides of the botas, the protector lateral and the desviador of a Selectivo, the levels of the desviador of each post,
    /// and where the tope goes, each one governed by a variable.
    /// </summary>
    public class LinkedSafetyFieldTests
    {
        private const string L = H;

        private static RackCatalog Catalog => LinkedPropertyContractCases.Catalog;

        private static SelectiveLinkedContext Context => SelectiveLinkedContext.Of(Catalog);

        private static readonly PropertyId Where = SelectiveSafetyProperties.TopeWhere;

        private static readonly PropertyId Against = SelectiveSafetyProperties.TopeAgainst;

        private static PropertyId Level(int post, int level) => SelectivePlace.PostLevel(post, level).Of(SelectiveSafetyProperties.DesviadorLevel);

        private static PropertyId Bota(int post) => SelectivePlace.Post(post).Of(SelectiveSafetyProperties.BotaPost);

        private static PropertyId Lateral(int post) => SelectivePlace.Post(post).Of(SelectiveSafetyProperties.LateralPost);

        private static double Of(string text) => ChoiceCodes.Of(text);

        // A rack of 3 fronts with those families, as the window gives them.
        private static SelectiveDraftEditor Draft(params string[] families) => Draft(1, families);

        private static SelectiveDraftEditor Draft(int fondos, params string[] families)
        {
            var draft = SelectiveDraftEditor.CreateNew(Catalog);
            Assert.Null(draft.SetFondoCount(fondos).Error);
            Assert.Null(draft.SetFrontCount(3).Error);
            var safety = draft.CopySafety().ToList();
            foreach (var family in families)
                RackCadSafetyEdit.SetVariant(safety, Catalog, family, SelectiveSafetyFamilies.VariantsOfType(Catalog.SafetyElements, family)[0].Id, RackCadSafetySystem.Selective, 4);
            draft.ReplaceSafety(safety);
            Assert.True(draft.Recompose(), draft.LastError);
            return draft;
        }

        private static string Link(SelectiveDraftEditor draft, PropertyId property, double value)
            => draft.SetLinkedSource(property, LinkedPropertyEditState.Reference(draft.EffectiveOf(property) ?? 0.0, VariableId.Parse(L)), value).Error;

        private static bool IsLinked(SelectiveDraftEditor draft, PropertyId property)
            => draft.LinkedPropertyFinalStates.TryGetValue(property, out var state) && state.IsReference;

        private static SelectiveSafetySelection Family(IEnumerable<SelectiveSafetySelection> safety, string type)
            => SelectiveSafetyFamilies.SelectedOfType(safety.ToList(), Catalog.SafetyElements, type);

        private static SelectiveSafetySelection Desviador(SelectiveDraftEditor draft) => Family(draft.Design.SafetySelections, SelectiveSafetyDefaults.DesviadorType);

        // The botas of the BOM: the ones drawn.
        private static int Botas(SelectiveDraftEditor draft)
        {
            var piece = Family(draft.Design.SafetySelections, SelectiveSafetyDefaults.BotaType).ElementId;
            return SelectiveBomBuilder.Build(draft.System, Catalog).Components.Where(component => component.ProfileId == piece).Sum(component => component.Quantity);
        }

        private static (int, int)[] Off(SelectiveSafetySelection desviador)
            => desviador.DesviadorOffCells.Select(cell => (cell.Frente, cell.Level)).OrderBy(cell => cell).ToArray();

        // F1 in two tramos with its intermediate post, in every fondo.
        private static void Split(SelectiveDraftEditor draft, int front)
        {
            Assert.Null(draft.SetSegments(front, new[] { new SelectiveSegment { Length = 40.0, Loaded = true }, new SelectiveSegment { Loaded = true } }).Error);
            Assert.True(draft.Recompose(), draft.LastError);
        }

        private static void Join(SelectiveDraftEditor draft, int front)
        {
            Assert.Null(draft.SetSegments(front, Array.Empty<SelectiveSegment>()).Error);
            Assert.True(draft.Recompose(), draft.LastError);
        }

        // Writes the rack as «Actualizar» does, over its document, and opens it again.
        private static (SelectivePalletDesignDocument Written, SelectiveDraftEditor Again) WriteAndOpen(SelectiveDraftEditor draft, ProjectVariablesDocument registry)
        {
            var snapshot = draft.SnapshotForWrite();
            var result = LinkedPropertyReconciler.Reconcile(
                Rack(snapshot.Design, RackA), snapshot.Design, snapshot.LinkedPropertyFinalStates, Read(registry), RackA, "Selectivo A", Context);
            Assert.True(result.IsSuccess, result.Error);
            return (result.Authored, Open(result.Authored, registry));
        }

        private static SelectiveDraftEditor Open(SelectivePalletDesignDocument document, ProjectVariablesDocument registry)
        {
            var open = SelectiveEditorOpen.Resolve(document, Read(registry), Context);
            Assert.True(open.IsOpen, open.Error);
            var draft = new SelectiveDraftEditor(Context);
            Assert.True(draft.LoadFrom(open.Design, open.LinkedPropertyStates, "Selectivo A"), draft.LastError);
            return draft;
        }

        private static ProjectVariablesDocument Choice(VariableType type, string text)
            => G9ContractTestSupport.Registry(G9ContractTestSupport.Literal(X, "Peralte", 5.0), LinkedChoiceTests.ChoiceJson(L, "L", type, text));

        private static ProjectVariablesDocument YesNo(bool value)
            => G9ContractTestSupport.Registry(G9ContractTestSupport.Literal(X, "Peralte", 5.0),
                G9ContractTestSupport.Literal(L, "CON", value ? 1.0 : 0.0).Replace("\"Type\":\"Length\"", "\"Type\":\"Boolean\""));

        // ------------------------------------------------------------------ the sides

        [Fact]
        public void TheGeneralSideOfTheBotasIsTheOneOfItsVariable()
        {
            var draft = Draft(SelectiveSafetyDefaults.BotaType);
            Assert.Null(Link(draft, SelectiveSafetyProperties.BotaSide, Of("SideLeft")));
            Assert.Equal(SafetySide.Left, RackCadSafetyEdit.BootGeneral(Family(draft.Design.SafetySelections, SelectiveSafetyDefaults.BotaType)));

            // By hand it is not changed, and «Automático» is not a general side.
            var copy = draft.CopySafety().ToList();
            RackCadSafetyEdit.SetBootGeneral(Family(copy, SelectiveSafetyDefaults.BotaType), SafetySide.Both);
            Assert.Contains("No se aplicó nada de «Editar seguridad…»", draft.SafetyEditRefusal(copy));
            draft.ReplaceSafety(copy);
            Assert.False(draft.Recompose());
            Assert.Contains("Lado general de las botas", draft.LastError);
            Assert.True(draft.RestoreLastValid());
            Assert.Contains("es el que toman los postes que van en automático", Link(draft, SelectiveSafetyProperties.BotaSide, Of(SafetySides.Automatic)));
            Assert.Equal(Of("SideLeft"), draft.EffectiveOf(SelectiveSafetyProperties.BotaSide));
        }

        [Fact]
        public void TheBotasOfAPostTakeTheirOwnSideOrTheGeneralOne()
        {
            var draft = Draft(SelectiveSafetyDefaults.BotaType);
            Assert.Equal(Of(SafetySides.Automatic), draft.EffectiveOf(Bota(1)));
            Assert.Null(Link(draft, Bota(1), Of("SideRight")));
            var bota = Family(draft.Design.SafetySelections, SelectiveSafetyDefaults.BotaType);
            Assert.Equal(SafetySide.Right, RackCadSafetyEdit.BootOwn(bota, 1));
            Assert.Null(RackCadSafetyEdit.BootOwn(bota, 0));
            Assert.Equal("Lado de las botas de P2", SelectiveLinkedPropertyLabels.Title(Bota(1)));

            Assert.Null(Link(draft, Bota(1), Of(SafetySides.Automatic)));
            Assert.Null(RackCadSafetyEdit.BootOwn(Family(draft.Design.SafetySelections, SelectiveSafetyDefaults.BotaType), 1));
        }

        [Theory]
        [InlineData(1)]
        [InlineData(0)] // a rack of before, whose family is there only while it draws
        public void AVariableTakesNoSafetyOutOfTheRack(int quantity)
        {
            // «Ninguno» everywhere draws no bota, and the family and its links stay; another option of the variable brings them back.
            var draft = Draft(SelectiveSafetyDefaults.BotaType);
            var copy = draft.CopySafety().ToList();
            copy.Single().Quantity = quantity;
            draft.ReplaceSafety(copy);
            Assert.Null(Link(draft, SelectiveSafetyProperties.BotaSide, Of("SideNone")));
            Assert.NotNull(Family(draft.Design.SafetySelections, SelectiveSafetyDefaults.BotaType));
            Assert.Equal(0, Botas(draft));

            var (written, again) = WriteAndOpen(draft, Choice(VariableType.ChoiceSide, "SideNone"));
            Assert.True(IsLinked(again, SelectiveSafetyProperties.BotaSide));
            Assert.NotNull(Family(again.Design.SafetySelections, SelectiveSafetyDefaults.BotaType));

            var both = new SelectiveEffectiveDesignResolver().Resolve(written, Choice(VariableType.ChoiceSide, "SideBoth"), Context);
            Assert.True(both.IsSuccess, both.Error);
            Assert.Equal(SafetySide.Both, RackCadSafetyEdit.BootGeneral(Family(both.Design.SafetySelections, SelectiveSafetyDefaults.BotaType)));
            Assert.True(Botas(Open(written, Choice(VariableType.ChoiceSide, "SideBoth"))) > 0);

            // Unlinked at «Ninguno», the rack keeps or drops the family as choosing it by hand.
            Assert.Null(again.SetLinkedSource(SelectiveSafetyProperties.BotaSide, LinkedPropertyEditState.Literal(Of("SideNone")), Of("SideNone")).Error);
            var byHand = Draft(SelectiveSafetyDefaults.BotaType);
            copy = byHand.CopySafety().ToList();
            copy.Single().Quantity = quantity;
            RackCadSafetyEdit.SetBootGeneral(copy.Single(), SafetySide.None);
            byHand.ReplaceSafety(copy);
            Assert.True(byHand.Recompose(), byHand.LastError);
            Assert.Equal(quantity, byHand.Design.SafetySelections.Count);
            Assert.Equal(quantity, again.Design.SafetySelections.Count);
            Assert.Equal(quantity == 1, again.EffectiveOf(SelectiveSafetyProperties.BotaSide).HasValue);
        }

        [Fact]
        public void ACountOfAVariableKeepsAFamilyThatDrawsNothing()
        {
            // The counts go through a draft with no links: the botas a variable leaves in «Ninguno» must come out of it.
            var draft = Draft(SelectiveSafetyDefaults.BotaType);
            Assert.Null(Link(draft, SelectiveSafetyProperties.BotaSide, Of("SideNone")));
            var rack = Rack(draft.Design, RackA, (SelectiveSafetyProperties.BotaSide.Value, L), ("selective.fondo.fronts@1", Y));
            var registry = G9ContractTestSupport.Registry(G9ContractTestSupport.Literal(X, "Peralte", 5.0),
                LinkedChoiceTests.ChoiceJson(L, "L", VariableType.ChoiceSide, "SideNone"), LinkedNumberTests.NumberJson(Y, "N", 5));
            var resolution = new SelectiveEffectiveDesignResolver().Resolve(rack, registry, Context);
            Assert.True(resolution.IsSuccess, resolution.Error);
            Assert.Equal(5, SelectivePlaces.FrontCount(resolution.Design, 0));
            Assert.NotNull(Family(resolution.Design.SafetySelections, SelectiveSafetyDefaults.BotaType));
        }

        [Fact]
        public void TheProtectorLateralOfAPostIsTheOneOfItsVariable()
        {
            var draft = Draft(SelectiveSafetyDefaults.LateralType);
            var before = Enumerable.Range(0, 4).Select(post => RackCadSafetyEdit.LateralAt(Family(draft.Design.SafetySelections, SelectiveSafetyDefaults.LateralType), post, 4,
                RackCadSafetySystem.Selective)).ToArray();
            Assert.Null(Link(draft, Lateral(2), Of("SideBoth")));
            var after = Enumerable.Range(0, 4).Select(post => RackCadSafetyEdit.LateralAt(Family(draft.Design.SafetySelections, SelectiveSafetyDefaults.LateralType), post, 4,
                RackCadSafetySystem.Selective)).ToArray();
            Assert.Equal(SafetySide.Both, after[2]);
            Assert.Equal(before.Where((_, post) => post != 2), after.Where((_, post) => post != 2));
            Assert.Contains("no tiene lado «Automático»", Link(draft, Lateral(2), Of(SafetySides.Automatic)));
        }

        [Fact]
        public void TheDesviadorHasNoNingunoNorAutomatico()
        {
            var draft = Draft(SelectiveSafetyDefaults.DesviadorType);
            Assert.Null(Link(draft, SelectiveSafetyProperties.DesviadorSide, Of("SideRight")));
            Assert.Equal(SafetySide.Right, Desviador(draft).Side);
            Assert.Contains("apaga sus niveles", Link(draft, SelectiveSafetyProperties.DesviadorSide, Of("SideNone")));
            Assert.Contains("no tiene lado «Automático»", Link(draft, SelectiveSafetyProperties.DesviadorSide, Of(SafetySides.Automatic)));
            Assert.Equal(SafetySide.Right, Desviador(draft).Side);

            // The same when the variable changes: the rack says why it does not take it.
            var rack = Rack(draft.Design, RackA, (SelectiveSafetyProperties.DesviadorSide.Value, L));
            var refused = new SelectiveEffectiveDesignResolver().Resolve(rack, Choice(VariableType.ChoiceSide, "SideNone"), Context);
            Assert.False(refused.IsSuccess);
            Assert.Contains("«Lado del desviador»: el desviador no puede ir en «Ninguno»", refused.Error);
        }

        // ------------------------------------------------------------------ the levels of the desviador of a post

        [Fact]
        public void ALevelOfTheDesviadorIsOfItsPostAlsoBehindAMedioFrente()
        {
            var draft = Draft(SelectiveSafetyDefaults.DesviadorType);
            var levels = draft.DesviadorLevelsPerPost();
            Assert.Equal(4, levels.Count);
            Assert.True(levels.All(count => count >= 2));
            Assert.Equal("Desviador de P3 · N2", SelectiveLinkedPropertyLabels.Title(Level(2, 1)));

            // P3 at N2 off by its variable; P4 at N1 off by hand.
            Assert.Null(Link(draft, Level(2, 1), 0.0));
            Assert.Equal(new[] { (2, 1) }, Off(Desviador(draft)));
            var copy = draft.CopySafety().ToList();
            RackCadSafetyEdit.SetDesviador(Family(copy, SelectiveSafetyDefaults.DesviadorType), 3, 0, false);
            draft.ReplaceSafety(copy);
            Assert.True(draft.Recompose(), draft.LastError);

            // F1 is split: its intermediate post takes the second column, and the marks go with their posts.
            Split(draft, 0);
            Assert.Equal(new[] { (3, 1), (4, 0) }, Off(Desviador(draft)));
            Assert.Equal(0.0, draft.EffectiveOf(Level(2, 1)));
            Assert.Equal(1.0, draft.EffectiveOf(Level(1, 1)));
            Assert.True(IsLinked(draft, Level(2, 1)));
            Assert.Equal(Off(Desviador(draft)), Off(Family(draft.CopySafety(), SelectiveSafetyDefaults.DesviadorType)));

            // A level of the intermediate post off by hand, and the front whole again: it goes with its post, and the others come back.
            copy = draft.CopySafety().ToList();
            RackCadSafetyEdit.SetDesviador(Family(copy, SelectiveSafetyDefaults.DesviadorType), 1, 0, false);
            draft.ReplaceSafety(copy);
            Assert.True(draft.Recompose(), draft.LastError);
            Join(draft, 0);
            Assert.Equal(new[] { (2, 1), (3, 0) }, Off(Desviador(draft)));
        }

        [Fact]
        public void AVariableTurnsTheLevelOfThePostAndNotTheOneOfItsColumn()
        {
            var draft = Draft(SelectiveSafetyDefaults.DesviadorType);
            Split(draft, 0);
            Assert.Null(Link(draft, Level(2, 1), 1.0));
            var (written, again) = WriteAndOpen(draft, YesNo(true));
            Assert.True(IsLinked(again, Level(2, 1)));
            Assert.Empty(Off(Desviador(again)));

            var no = new SelectiveEffectiveDesignResolver().Resolve(written, YesNo(false), Context);
            Assert.True(no.IsSuccess, no.Error);
            Assert.Equal(new[] { (3, 1) }, Off(Family(no.Design.SafetySelections, SelectiveSafetyDefaults.DesviadorType)));
            Assert.Equal(0.0, Open(written, YesNo(false)).EffectiveOf(Level(2, 1)));
        }

        [Fact]
        public void ALevelThatIsNoLongerThereTakesItsLinkAndTheRackIsWritten()
        {
            var draft = Draft(SelectiveSafetyDefaults.DesviadorType);
            var last = draft.DesviadorLevelsPerPost()[3] - 1;
            Assert.Null(Link(draft, Level(3, last), 0.0));
            Assert.Null(Link(draft, Level(3, 0), 0.0));
            var rack = Rack(draft.Design, RackA, (Level(3, last).Value, L), (Level(3, 0).Value, L));

            // The last front with one level less: the top level of P4 is not there.
            var open = Open(rack, YesNo(false));
            Assert.Null(open.SetLevelCount(new[] { 2 }, open.LevelCount(0, 2) - 1).Error);
            Assert.True(open.Recompose(), open.LastError);
            Assert.True(open.DesviadorLevelsPerPost()[3] == last, "P4 sigue con sus niveles");
            Assert.False(IsLinked(open, Level(3, last)));
            Assert.True(IsLinked(open, Level(3, 0)));

            var snapshot = open.SnapshotForWrite();
            var result = LinkedPropertyReconciler.Reconcile(rack, snapshot.Design, snapshot.LinkedPropertyFinalStates, Read(YesNo(false)), RackA, "Selectivo A", Context);
            Assert.True(result.IsSuccess, result.Error);
            Assert.Equal(new[] { Level(3, 0).Value }, result.Authored.PropertyValues.Keys);
        }

        [Fact]
        public void ALevelTheRackDoesNotHaveDoesNotStopItFromOpening()
        {
            // The document bounds the levels of a post from above; the rack may have fewer.
            var draft = Draft(2, SelectiveSafetyDefaults.DesviadorType);
            var phantom = Level(1, draft.DesviadorLevelsPerPost()[1]);
            Assert.True(SelectivePlaces.Exists(draft.Design, SelectivePlace.PostLevel(1, draft.DesviadorLevelsPerPost()[1])));
            Assert.Null(draft.EffectiveOf(phantom));
            var open = Open(Rack(draft.Design, RackA, (phantom.Value, L)), YesNo(false));
            Assert.False(IsLinked(open, phantom));
            Assert.True(open.Recompose(), open.LastError);
        }

        [Fact]
        public void AWriteThatIsRefusedLeavesTheMarksAsTheyWere()
        {
            var draft = Draft(SelectiveSafetyDefaults.DesviadorType);
            Split(draft, 0);
            Assert.Null(Link(draft, Level(2, 1), 0.0));
            var before = Off(Desviador(draft));

            // A peralte with which the split does not fit: it is tried, the columns move, and everything comes back.
            Assert.NotNull(draft.SetRackPostPeralte(60.0).Error);
            Assert.Equal(before, Off(Desviador(draft)));
            Assert.Equal(before, Off(Family(draft.CopySafety(), SelectiveSafetyDefaults.DesviadorType)));
            Assert.True(draft.Recompose(), draft.LastError);
            Assert.Equal(before, Off(Desviador(draft)));
        }

        // ------------------------------------------------------------------ where the tope goes

        [Fact]
        public void TheTopeGoesWhereItsVariableSays()
        {
            var draft = Draft(3, SelectiveSafetyDefaults.TopeType);
            Assert.Null(Link(draft, Where, Of("TopeGap2")));
            SelectiveTopePosition.Reading Reading() => SelectiveTopePosition.Read(Family(draft.Design.SafetySelections, SelectiveSafetyDefaults.TopeType), 3);
            Assert.Equal(2, Reading().Gap);

            Assert.Null(Link(draft, Against, Of("AgainstRight")));
            Assert.Equal((2, SelectiveTopePosition.AgainstRight), (Reading().Gap, Reading().Against));

            // Another gap keeps the fondo its variable gives.
            Assert.Null(Link(draft, Where, Of("TopeGap1")));
            Assert.Equal((1, SelectiveTopePosition.AgainstRight), (Reading().Gap, Reading().Against));

            // A face has no fondo to choose: first «Contra qué fondo» is unlinked.
            var refused = Link(draft, Where, Of("TopeLeft"));
            Assert.Contains("el tope va en una cara del rack", refused);
            Assert.Equal((1, SelectiveTopePosition.AgainstRight), (Reading().Gap, Reading().Against));
            Assert.Null(draft.SetLinkedSource(Against, LinkedPropertyEditState.Literal(Of("AgainstRight")), Of("AgainstRight")).Error);
            Assert.Null(Link(draft, Where, Of("TopeLeft")));
            Assert.True(Reading().IsFace);
            Assert.False(draft.CanLink(Against));
            Assert.Contains("solo se elige entre dos fondos", Link(draft, Against, Of("AgainstBoth")));
        }

        [Fact]
        public void ARackTakesOnlyAGapItHas()
        {
            var draft = Draft(2, SelectiveSafetyDefaults.TopeType);
            Assert.Contains("el rack tiene 2 fondos y no tiene el hueco «Entre fondo 2 y fondo 3»", Link(draft, Where, Of("TopeGap2")));
            Assert.Contains("solo existe en un rack de 1 fondo", Link(draft, Where, Of("TopeBothFaces")));
            Assert.False(IsLinked(draft, Where));

            Assert.Null(draft.SetFondoCount(4).Error);
            Assert.True(draft.Recompose(), draft.LastError);
            Assert.Null(Link(draft, Where, Of("TopeGap3")));

            // Fewer fondos would take that gap away: the count is not changed, and says why.
            var refused = draft.SetFondoCount(3).Error;
            Assert.Contains("con 3 fondos el tope no puede ir en «Entre fondo 3 y fondo 4»", refused);
            Assert.Equal(4, draft.FondoCount);

            // With the gap in the middle, it stays the same gap with more fondos (the central one is kept counting from an end).
            Assert.Null(Link(draft, Where, Of("TopeGap2")));
            Assert.Null(draft.SetFondoCount(3).Error);
            Assert.True(draft.Recompose(), draft.LastError);
            Assert.Equal(2, SelectiveTopePosition.Read(Family(draft.Design.SafetySelections, SelectiveSafetyDefaults.TopeType), 3).Gap);
            Assert.Equal(Of("TopeGap2"), draft.EffectiveOf(Where));
        }

        [Fact]
        public void TheOptionOfTheVariableAndTheNumberOfFondosAreReadTogether()
        {
            // The fondos and the place of the tope by variable: the place is judged with the fondos the variable gives.
            var draft = Draft(2, SelectiveSafetyDefaults.TopeType);
            var rack = Rack(draft.Design, RackA, (Where.Value, L), ("selective.fondos", Y));
            ProjectVariablesDocument Registry(int fondos) => G9ContractTestSupport.Registry(G9ContractTestSupport.Literal(X, "Peralte", 5.0),
                LinkedChoiceTests.ChoiceJson(L, "L", VariableType.ChoiceTopeWhere, "TopeGap2"), LinkedNumberTests.NumberJson(Y, "N", fondos));
            var three = new SelectiveEffectiveDesignResolver().Resolve(rack, Registry(3), Context);
            Assert.True(three.IsSuccess, three.Error);
            Assert.Equal(2, SelectiveTopePosition.Read(Family(three.Design.SafetySelections, SelectiveSafetyDefaults.TopeType), 3).Gap);

            var two = new SelectiveEffectiveDesignResolver().Resolve(rack, Registry(2), Context);
            Assert.False(two.IsSuccess);
            Assert.Contains("«Dónde va el tope»: el rack tiene 2 fondos", two.Error);
        }

        [Fact]
        public void WhatTheRackHadBehindItsLinkGoesBackAsItWas()
        {
            // «Ninguno» and the combination of before are read and written back, and no list offers them.
            foreach (var (side, fondo, code) in new[] { (SafetySide.None, -1, SelectiveTopePosition.Nothing), (SafetySide.Both, 1, SelectiveTopePosition.LegacyGapAndRight) })
            {
                var tope = new SelectiveSafetySelection { ElementId = "X", Side = side, TopeFondo = fondo, TopeShared = false, Quantity = 1 };
                var where = TopePositions.Where(tope, 2);
                if (SelectiveTopePosition.Read(tope, 2).Where != code) continue;
                Assert.DoesNotContain(TopePositions.WhereOptions, option => ChoiceCodes.Of(option.Text) == where);
                Assert.NotNull(TopePositions.WhereRefusal(2, where));
                TopePositions.PutWhere(tope, 2, Of("TopeLeft"));
                TopePositions.PutWhere(tope, 2, where);
                Assert.Equal(code, SelectiveTopePosition.Read(tope, 2).Where);
            }

            // Every option goes in and comes back, in the selection and in its document.
            for (var fondos = 1; fondos <= SelectiveRackDefaults.MaxDepthCount; fondos++)
            {
                foreach (var option in TopePositions.WhereOptions.Where(option => TopePositions.WhereRefusal(fondos, ChoiceCodes.Of(option.Text)) == null))
                {
                    var tope = new SelectiveSafetySelection { ElementId = "X", Side = SafetySide.Both, TopeSaque = 6.0 };
                    TopePositions.PutWhere(tope, fondos, ChoiceCodes.Of(option.Text));
                    Assert.Equal(ChoiceCodes.Of(option.Text), TopePositions.Where(tope, fondos));
                    Assert.Equal(ChoiceCodes.Of(option.Text), TopePositions.Where(SafetySelectionDocument.From(tope).ToDomain(), fondos));
                }
            }
        }

        // ------------------------------------------------------------------ the templates

        [Fact]
        public void ATemplateOfTheLibraryBringsTheseLinksToAnotherDrawing()
        {
            var draft = Draft(3, SelectiveSafetyDefaults.BotaType, SelectiveSafetyDefaults.TopeType, SelectiveSafetyDefaults.DesviadorType);
            var formulas = new Dictionary<string, string>(StringComparer.Ordinal)
            {
                [SelectiveSafetyProperties.BotaSide.Value] = "=LADO", [Bota(1).Value] = "=LADO", [Level(2, 1).Value] = "=CON",
                [Against.Value] = "=CONTRA", [Where.Value] = "=DONDE", // «Contra» goes first in the file: the place is put before it
            };
            SelectiveTemplatePlan Plan(string where)
            {
                var template = SelectiveLibraryExport.FromEffective(draft.Design, "plantilla", "Plantilla");
                template.TemplateFormulas = formulas;
                var registry = G9ContractTestSupport.Registry(G9ContractTestSupport.Literal(X, "Peralte", 5.0), LinkedChoiceTests.ChoiceJson(H, "LADO", VariableType.ChoiceSide, "SideRight"),
                    G9ContractTestSupport.Literal(Y, "CON", 0.0).Replace("\"Type\":\"Length\"", "\"Type\":\"Boolean\""),
                    LinkedChoiceTests.ChoiceJson("3f2504e0-4f89-41d3-9a0c-0305e82c33a1", "DONDE", VariableType.ChoiceTopeWhere, where),
                    LinkedChoiceTests.ChoiceJson("3f2504e0-4f89-41d3-9a0c-0305e82c33a2", "CONTRA", VariableType.ChoiceTopeAgainst, "AgainstLeft"));
                return SelectiveTemplateFormulas.Plan(template, Guid.NewGuid().ToString(), null, Read(registry), Context);
            }

            var plan = Plan("TopeGap2");
            Assert.NotNull(plan.Document);
            Assert.Equal(formulas.Keys.OrderBy(token => token, StringComparer.Ordinal), plan.Document.PropertyValues.Keys.OrderBy(token => token, StringComparer.Ordinal));
            var opened = new SelectivePalletDesignStore().Deserialize(plan.Read.EffectiveDesignJson).ToDomain();
            Assert.Equal(SafetySide.Right, RackCadSafetyEdit.BootGeneral(Family(opened.SafetySelections, SelectiveSafetyDefaults.BotaType)));
            Assert.Equal(SafetySide.Right, RackCadSafetyEdit.BootOwn(Family(opened.SafetySelections, SelectiveSafetyDefaults.BotaType), 1));
            Assert.Equal(new[] { (2, 1) }, Off(Family(opened.SafetySelections, SelectiveSafetyDefaults.DesviadorType)));
            var tope = SelectiveTopePosition.Read(Family(opened.SafetySelections, SelectiveSafetyDefaults.TopeType), 3);
            Assert.Equal((2, SelectiveTopePosition.AgainstLeft), (tope.Gap, tope.Against));

            // In a drawing whose variable asks for a gap the rack has not, it opens with its numbers and says why.
            var refused = Plan("TopeGap3");
            Assert.Null(refused.Document);
            Assert.Contains("sin sus vínculos", refused.Notice);
            Assert.Contains("«Dónde va el tope»: el rack tiene 3 fondos", refused.Notice);
        }

        [Fact]
        public void ATemplateOfAFrenteWithFewerLevelsTakesTheLinksOfTheLevelsThatGo()
        {
            var draft = Draft(SelectiveSafetyDefaults.DesviadorType);
            var last = draft.DesviadorLevelsPerPost()[3] - 1;
            Assert.Null(Link(draft, Level(3, last), 0.0));
            Assert.Null(Link(draft, Level(3, 0), 0.0));
            Assert.Null(Link(draft, Level(0, last), 0.0));
            var rack = Rack(draft.Design, RackA, (Level(3, last).Value, L), (Level(3, 0).Value, L), (Level(0, last).Value, L));
            var open = Open(rack, YesNo(false));

            var template = new DrawingSystemTemplate { Id = "f1", Name = "Dos niveles", Kind = DrawingSystemTemplateKind.Frente, FloorBeam = false, FloorBeamRise = 4.0 };
            foreach (var level in open.Design.Bays[2].Levels.Take(open.Design.Bays[2].Levels.Count - 1)) template.Levels.Add(SelectiveSystemTemplates.CopyLevel(level));
            Assert.Null(open.UseFrenteTemplate(new[] { 2 }, template).Error);
            Assert.True(open.Recompose(), open.LastError);
            Assert.Equal(last, open.DesviadorLevelsPerPost()[3]);
            Assert.Equal((false, true, true), (IsLinked(open, Level(3, last)), IsLinked(open, Level(3, 0)), IsLinked(open, Level(0, last))));

            var snapshot = open.SnapshotForWrite();
            var result = LinkedPropertyReconciler.Reconcile(rack, snapshot.Design, snapshot.LinkedPropertyFinalStates, Read(YesNo(false)), RackA, "Selectivo A", Context);
            Assert.True(result.IsSuccess, result.Error);
            Assert.Equal(2, result.Authored.PropertyValues.Count);
            Assert.Equal("f1", Open(result.Authored, YesNo(true)).FrenteTemplateAt(0, 2)?.Id);
        }

        // ------------------------------------------------------------------ each field, written and opened again

        public static TheoryData<string, string, string, string> Fields => new()
        {
            { "selective.safety.botaLado", "bota", "SideLeft", "SideRight" },
            { "selective.safetyPost.botaLado@3", "bota", "SideNone", "SideAuto" },
            { "selective.safetyPost.lateralLado@2", "lateral", "SideLeft", "SideNone" },
            { "selective.safety.desviadorLado", "desviador", "SideLeft", "SideBoth" },
            { "selective.safety.topeDonde", "tope", "TopeLeft", "TopeGap1" },
            { "selective.safety.topeContra", "tope", "AgainstRight", "AgainstBoth" },
        };

        [Theory]
        [MemberData(nameof(Fields))]
        public void EachFieldIsWrittenWithItsLinkAndFollowsItsVariable(string token, string family, string first, string second)
        {
            var type = family switch
            {
                "bota" => SelectiveSafetyDefaults.BotaType, "lateral" => SelectiveSafetyDefaults.LateralType, "tope" => SelectiveSafetyDefaults.TopeType,
                _ => SelectiveSafetyDefaults.DesviadorType,
            };
            var draft = Draft(2, type);
            var property = PropertyId.Parse(token);
            Assert.True(Context.Properties.TryGetDescriptor(property, out var row));
            var literal = draft.EffectiveOf(property).Value;
            Assert.Null(Link(draft, property, Of(first)));

            var (written, again) = WriteAndOpen(draft, Choice(row.VariableType, first));
            Assert.Equal(Of(first), again.EffectiveOf(property));
            Assert.True(IsLinked(again, property));
            Assert.Equal(literal, SelectiveLinkedValues.Value(row, written, Context)); // the number behind the link is the one the rack had
            Assert.Equal(Of(second), Open(written, Choice(row.VariableType, second)).EffectiveOf(property));

            // «Desvincular»: the option of now stays.
            Assert.Null(again.SetLinkedSource(property, LinkedPropertyEditState.Literal(Of(first)), Of(first)).Error);
            Assert.False(IsLinked(again, property));
            Assert.Equal(Of(first), again.EffectiveOf(property));
        }
    }
}
