using System;
using System.Collections.Generic;
using System.Linq;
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
    /// I-74 Lote 13 with I-76: the linkable fields and the variables keep the rule of the frente and level templates. What a template gives is
    /// not changed in a field nor by a variable, and the rack always opens again.
    /// </summary>
    public class SelectiveTemplateAndLinkTests
    {
        private static SelectiveLinkedContext Context => SelectiveLinkedContext.Of(SelectiveTemplateFixtures.Catalog);

        private static SelectiveDraftEditor Editor(SelectivePalletDesign design)
        {
            var editor = new SelectiveDraftEditor(SelectiveTemplateFixtures.Catalog);
            Assert.True(editor.LoadFrom(design, new Dictionary<PropertyId, LinkedPropertyEditState>(), "A"), editor.LastError);
            Assert.True(editor.Recompose(), editor.LastError);
            return editor;
        }

        private static DrawingSystemTemplate Frente(bool? topeN2 = null)
        {
            var template = new DrawingSystemTemplate { Id = "f1", Name = "Tres niveles", Kind = DrawingSystemTemplateKind.Frente, FloorBeam = false, FloorBeamRise = 4.0 };
            foreach (var level in SelectiveTemplateFixtures.Bay().Levels) template.Levels.Add(SelectiveSystemTemplates.CopyLevel(level));
            if (topeN2 != null) SelectiveSystemTemplates.SetSafety(template, 1, null, topeN2);
            return template;
        }

        private static DrawingSystemTemplate Nivel(bool? tope = null, string id = "n1", string name = "Nivel base")
        {
            var template = new DrawingSystemTemplate { Id = id, Name = name, Kind = DrawingSystemTemplateKind.Nivel };
            template.Levels.Add(SelectiveSystemTemplates.CopyLevel(SelectiveTemplateFixtures.Bay().Levels[0]));
            if (tope != null) SelectiveSystemTemplates.SetSafety(template, 0, null, tope);
            return template;
        }

        private static SelectivePalletDesign WithTope()
        {
            var design = SelectiveTemplateFixtures.Design();
            design.SafetySelections.Add(new SelectiveSafetySelection { ElementId = TestCatalogIds.Safety.Stops.Beam, Side = SafetySide.Both, TopeFrontal = true, TopeSaque = 3.0 });
            return design;
        }

        // F2 uses the frente template.
        private static SelectiveDraftEditor OnFrente(bool? topeN2 = null)
        {
            var editor = Editor(topeN2 == null ? SelectiveTemplateFixtures.Design() : WithTope());
            Assert.Null(editor.UseFrenteTemplate(new[] { 1 }, Frente(topeN2)).Error);
            Assert.True(editor.Recompose(), editor.LastError);
            return editor;
        }

        private static PropertyId Cell(int front, int level, PropertyId measure) => SelectivePlace.Cell(0, front, level).Of(measure);

        private static PropertyId Of(int front, PropertyId measure) => SelectivePlace.Front(0, front).Of(measure);

        private static LinkedPropertyEditState Link(double value) => LinkedPropertyEditState.Reference(value, VariableId.Parse(H));

        private static string Json(SelectivePalletDesign design) => new SelectivePalletDesignStore().Serialize(SelectivePalletDesignDocument.From(design, "x", "A"));

        // ------------------------------------------------------------------ the fields of the window

        public static TheoryData<string, double> GivenByAFrente => new TheoryData<string, double>
        {
            { Cell(1, 0, SelectiveElementMeasures.PalletFront).Value, 48.0 },
            { Cell(1, 0, SelectiveElementMeasures.PalletHeight).Value, 50.0 },
            { Cell(1, 0, SelectiveElementMeasures.PalletCount).Value, 1.0 },
            { Cell(1, 1, SelectiveElementMeasures.BeamPeralte).Value, 5.0 },
            { Cell(1, 1, SelectiveElementMeasures.BeamLength).Value, 120.0 },
            { Cell(1, 1, SelectiveElementMeasures.Clear).Value, 80.0 },
            { Of(1, SelectiveElementMeasures.FloorBeam).Value, 1.0 },
            { Of(1, SelectiveElementMeasures.FloorBeamRise).Value, 8.0 },
            { Of(1, SelectiveCountProperties.FrontLevels).Value, 2.0 },
        };

        [Theory]
        [MemberData(nameof(GivenByAFrente))]
        public void AFieldDoesNotChangeWhatAFrenteTemplateGives_ByHandNorLinked(string token, double value)
        {
            var property = PropertyId.Parse(token);
            foreach (var state in new[] { LinkedPropertyEditState.Literal(value), Link(value) })
            {
                var editor = OnFrente();
                var before = Json(editor.Design);

                Assert.Equal(SelectiveDraftEditor.TemplatedCellsText, editor.AdmitLinked(new[] { property }, state, value));
                var refused = editor.SetLinkedSource(new[] { property }, state, value);

                Assert.Equal(SelectiveDraftEditor.TemplatedCellsText, refused.Error);
                Assert.Equal("f1", editor.FrenteTemplateAt(0, 1)?.Id);
                Assert.Equal(before, Json(editor.Design));
            }
        }

        [Fact]
        public void AFieldDoesNotChangeTheLarguerosATemplateGives()
        {
            var tube = ChoiceCodes.Of(TestCatalogIds.Profiles.Beams.SelectiveThreeRivet);
            foreach (var measure in new[] { SelectiveChoiceProperties.Beam, SelectiveChoiceProperties.BackBeam })
            {
                var editor = OnFrente();
                Assert.Equal(SelectiveDraftEditor.TemplatedCellsText, editor.SetLinkedSource(new[] { Cell(1, 1, measure) }, Link(tube), tube).Error);
                Assert.Equal("f1", editor.FrenteTemplateAt(0, 1)?.Id);
            }
        }

        [Fact]
        public void ALevelTemplateKeepsItsCellAndLeavesTheOthersAndTheFrontFree()
        {
            var editor = Editor(SelectiveTemplateFixtures.Design());
            Assert.Null(editor.UseNivelTemplate(new[] { new SelectiveMatrixPosition(1, 0) }, Nivel()).Error);
            Assert.True(editor.Recompose(), editor.LastError);

            Assert.Equal(SelectiveDraftEditor.TemplatedCellsText, editor.SetLinkedSource(new[] { Cell(1, 0, SelectiveElementMeasures.PalletFront) }, Link(48.0), 48.0).Error);
            Assert.Null(editor.SetLinkedSource(new[] { Cell(1, 1, SelectiveElementMeasures.PalletFront) }, Link(48.0), 48.0).Error);
            Assert.Null(editor.SetLinkedSource(new[] { Of(1, SelectiveElementMeasures.FloorBeamRise) }, Link(8.0), 8.0).Error);

            Assert.Equal("n1", editor.NivelTemplateAt(0, 1, 0)?.Id);
            Assert.Equal(48.0, editor.Cell(0, 1, 1).Frente);
        }

        [Fact]
        public void AFieldOfTheWholeRackLinksTheCellsThatAreItsOwnAndSaysTheRest()
        {
            var editor = OnFrente();
            var all = Enumerable.Range(0, 3).SelectMany(front => Enumerable.Range(0, 3).Select(level => Cell(front, level, SelectiveElementMeasures.PalletFront))).ToArray();

            Assert.Null(editor.AdmitLinked(all, Link(48.0), 48.0));
            var edit = editor.SetLinkedSource(all, Link(48.0), 48.0);

            Assert.Null(edit.Error);
            Assert.Equal((6, 3), (edit.Written, edit.Templated));
            Assert.Contains(SelectiveDraftEditor.TemplatedCellsText, edit.Notice);
            Assert.Equal(48.0, editor.Cell(0, 0, 0).Frente);
            Assert.Equal(40.0, editor.Cell(0, 1, 0).Frente);
            Assert.Equal("f1", editor.FrenteTemplateAt(0, 1)?.Id);
            Assert.False(editor.IsLinked(all[3]));
        }

        [Fact]
        public void ACellLinkedBeforeItsTemplateIsUnlinkedWithTheValueItHas()
        {
            var editor = Editor(SelectiveTemplateFixtures.Design());
            var width = new[] { Cell(1, 0, SelectiveElementMeasures.PalletFront) };
            Assert.Null(editor.SetLinkedSource(width, Link(40.0), 40.0).Error);
            Assert.Null(editor.UseFrenteTemplate(new[] { 1 }, Frente()).Error); // the two say the same
            Assert.True(editor.Recompose(), editor.LastError);

            Assert.Null(editor.Unlink(width).Error);

            Assert.False(editor.IsLinked(width[0]));
            Assert.Equal("f1", editor.FrenteTemplateAt(0, 1)?.Id);
        }

        // ------------------------------------------------------------------ a change of variables

        private static RegistryCommitPreparation Change(SelectivePalletDesignDocument rack, ProjectVariablesDocument register, string name, string text, out RackMutation mutation)
        {
            var plan = ProjectVariablesBatch.Plan(Read(register), new[] { View(rack) },
                new ProjectVariablesBatchRequest(new[] { new ProjectVariableDraftRow(H, false, name, text) }, Array.Empty<string>()), Context);
            Assert.True(plan.IsSuccess, string.Join(" | ", plan.Errors.Select(error => error.Text)));
            mutation = Assert.Single(plan.Plan.RackMutations);
            return RegistryCommit.Prepare(plan.Plan, Read(register), new[] { View(rack) }, SelectiveTemplateFixtures.Catalog);
        }

        private static ProjectVariablesDocument Length(double value) => G9ContractTestSupport.Registry(G9ContractTestSupport.Literal(H, "A", value));

        private static ProjectVariablesDocument YesNo(bool value) => G9ContractTestSupport.Registry(LinkedYesNoTests.YesNoJson(H, "T", value));

        [Fact]
        public void AVariableDoesNotTakeAFrenteOffItsTemplate()
        {
            var design = OnFrente().Design;
            var rack = Rack(design, RackA, (Cell(1, 0, SelectiveElementMeasures.PalletFront).Value, H));

            var refused = Change(rack, Length(40.0), "A", "44", out _);

            Assert.True(refused.IsBlocked);
            Assert.Contains("no admite el cambio de variables: F2 usa la plantilla de frente «Tres niveles», y una variable cambiaría lo que esa plantilla da.", refused.Error);
            Assert.EndsWith("No se escribió nada.", refused.Error);

            // A cell of its own follows the variable as always, and the frente keeps its template.
            var free = Rack(design, RackA, (Cell(0, 0, SelectiveElementMeasures.PalletFront).Value, H));
            Assert.False(Change(free, Length(40.0), "A", "44", out var mutation).IsBlocked);
            Assert.Equal(44.0, mutation.EffectiveOutput.Bays[0].Levels[0].Pallet.Frente);
            Assert.Equal("f1", SelectiveSystemTemplates.FrenteOf(mutation.EffectiveOutput, mutation.EffectiveOutput.Bays[1])?.Id);
        }

        [Fact]
        public void AVariableDoesNotTakeACellOffItsLevelTemplate()
        {
            var editor = Editor(SelectiveTemplateFixtures.Design());
            Assert.Null(editor.UseNivelTemplate(new[] { new SelectiveMatrixPosition(2, 1) }, Nivel()).Error);
            Assert.True(editor.Recompose(), editor.LastError);
            var rack = Rack(editor.Design, RackA, (Cell(2, 1, SelectiveElementMeasures.PalletHeight).Value, H));

            var refused = Change(rack, Length(60.0), "A", "50", out _);

            Assert.True(refused.IsBlocked);
            Assert.Contains("F3 · N2 usa la plantilla de nivel «Nivel base»", refused.Error);
        }

        [Fact]
        public void AVariableThatSaysOtherwiseThanTheTemplateOfATopeIsRefused_AndTheRackOpens()
        {
            var editor = OnFrente(topeN2: false);
            var box = SelectivePlace.SafetyCell(1, 0).Of(SelectiveElementMeasures.TopeCell);
            var rack = Rack(editor.Design, RackA, (box.Value, H));

            var refused = Change(rack, YesNo(false), "T", "Sí", out _);

            Assert.True(refused.IsBlocked);
            Assert.Contains("gobierna el tope de F2 · larguero 1 y la plantilla «Tres niveles» dice otra cosa", refused.Error);

            var open = SelectiveEditorOpen.Resolve(rack, Read(YesNo(false)), Context);
            Assert.True(open.IsOpen, open.Error);
            var again = new SelectiveDraftEditor(SelectiveTemplateFixtures.Catalog);
            Assert.True(again.LoadFrom(open.Design, open.LinkedPropertyStates, "A"), again.LastError);
            Assert.True(again.Recompose(), again.LastError);
        }

        [Fact]
        public void AVariableThatMovesTheLarguerosOfAFrontMovesTheTopeItsTemplatesGive()
        {
            // N2 of F2 uses a level template with no tope; a variable gives F2 its larguero a piso, so the larguero of N2 is the second one.
            var editor = Editor(WithTope());
            Assert.Null(editor.UseNivelTemplate(new[] { new SelectiveMatrixPosition(1, 1) }, Nivel(tope: false)).Error);
            Assert.True(editor.Recompose(), editor.LastError);
            var rack = Rack(editor.Design, RackA, (Of(1, SelectiveElementMeasures.FloorBeam).Value, H));

            Assert.False(Change(rack, YesNo(false), "T", "Sí", out var mutation).IsBlocked);

            var off = mutation.EffectiveOutput.SafetySelections.Single().TopeOffCells;
            Assert.Contains(off, cell => cell.Frente == 1 && cell.Level == 1);
        }

        [Fact]
        public void ACountOfAVariableDoesNotHideThatTheTopeOfAnotherSaysOtherwise()
        {
            // The structure is put by a draft that knows no links: the box keeps what its variable says, and the refusal sees it.
            var editor = OnFrente(topeN2: false);
            var box = SelectivePlace.SafetyCell(1, 0).Of(SelectiveElementMeasures.TopeCell);
            var rack = Rack(editor.Design, RackA, (box.Value, H), (SelectivePlace.Fondo(0).Of(SelectiveCountProperties.FondoFronts).Value, X));
            ProjectVariablesDocument Both(bool tope, double fronts)
                => G9ContractTestSupport.Registry(LinkedYesNoTests.YesNoJson(H, "T", tope), LinkedNumberTests.NumberJson(X, "N", fronts));

            var yes = new SelectiveEffectiveDesignResolver().Resolve(rack, Both(true, 4), Context);
            Assert.True(yes.IsSuccess, yes.Error);
            Assert.Equal(4, yes.Design.Bays.Count);
            Assert.DoesNotContain(yes.Design.SafetySelections.Single().TopeOffCells, cell => cell.Frente == 1 && cell.Level == 0);

            var refused = Change(rack, Both(false, 4), "T", "Sí", out _);
            Assert.True(refused.IsBlocked);
            Assert.Contains("gobierna el tope de F2 · larguero 1", refused.Error);
        }

        // ------------------------------------------------------------------ the larguero a piso of a variable

        private static PropertyId Floor(int fondo, int front) => SelectivePlace.Front(fondo, front).Of(SelectiveElementMeasures.FloorBeam);

        private static string Off(SelectivePalletDesign design)
            => string.Join(" ", design.SafetySelections.Single().TopeOffCells.OrderBy(c => c.Frente).ThenBy(c => c.Level).Select(c => "F" + (c.Frente + 1) + "L" + (c.Level + 1)));

        // N2 of F2 uses a level template with no tope.
        private static SelectivePalletDesign NoTopeInN2()
        {
            var editor = Editor(WithTope());
            Assert.Null(editor.UseNivelTemplate(new[] { new SelectiveMatrixPosition(1, 1) }, Nivel(tope: false)).Error);
            Assert.True(editor.Recompose(), editor.LastError);
            return editor.Design;
        }

        // Two fondos: N2 of F2 in fondo 1 with no tope (larguero 1), N3 of F2 in fondo 2 with it (larguero 2).
        private static SelectiveDraftEditor TwoThatAgree()
        {
            var editor = Editor(WithTope());
            Assert.Null(editor.SetFondoCount(2).Error);
            Assert.True(editor.Recompose(), editor.LastError);
            Assert.Null(editor.WithinScope(0, () => editor.UseNivelTemplate(new[] { new SelectiveMatrixPosition(1, 1) }, Nivel(false, "n1", "Sin tope"))).Error);
            Assert.Null(editor.WithinScope(1, () => editor.UseNivelTemplate(new[] { new SelectiveMatrixPosition(1, 2) }, Nivel(true, "n2", "Con tope"))).Error);
            Assert.True(editor.Recompose(), editor.LastError);
            return editor;
        }

        [Fact]
        public void AVariableThatMakesTwoTemplatesAskDifferentThingsIsRefused_AlsoInACopyAndInTheField()
        {
            var refused = Change(Rack(TwoThatAgree().Design, RackA, (Floor(0, 1).Value, H)), YesNo(false), "T", "Sí", out _);
            Assert.True(refused.IsBlocked);
            Assert.Contains("no admite el cambio de variables: dos plantillas pedirían cosas distintas. El tope va con el larguero en todos los fondos: en F2", refused.Error);

            var editor = TwoThatAgree();
            Assert.Null(editor.SetLinkedSource(new[] { Floor(0, 1) }, Link(0.0), 0.0).Error);
            Assert.True(editor.Recompose(), editor.LastError);
            Assert.True(SelectiveDoorInsertion.PlanCopy(editor.SnapshotForWrite(), Guid.NewGuid().ToString(), "B", Read(YesNo(false)), Context).CanCopy);
            var copy = SelectiveDoorInsertion.PlanCopy(editor.SnapshotForWrite(), Guid.NewGuid().ToString(), "B", Read(YesNo(true)), Context);
            Assert.False(copy.CanCopy);
            Assert.Contains("dos plantillas pedirían cosas distintas", copy.Reason);

            // The field of the window says it too: the draft is not composed, as with the box by hand.
            var field = TwoThatAgree();
            var edit = field.SetLinkedSource(new[] { Floor(0, 1) }, Link(1.0), 1.0);
            Assert.True(edit.Refused || !field.Recompose());
        }

        [Fact]
        public void ARackThatAlreadyDisagreedGoesBackWithItsVariable()
        {
            // Written before this rule: the change that takes the disagreement away is not refused.
            var rack = Rack(TwoThatAgree().Design, RackA, (Floor(0, 1).Value, H));
            Assert.False(Change(rack, YesNo(true), "T", "No", out var mutation).IsBlocked);
            Assert.Null(SelectiveSystemTemplateSafety.Conflict(mutation.EffectiveOutput));
        }

        [Fact]
        public void UnlinkingTheLargueroAPisoKeepsTheTopesTheRackDraws()
        {
            var rack = Rack(NoTopeInN2(), RackA, (Floor(0, 1).Value, H));
            Assert.False(Change(rack, YesNo(false), "T", "Sí", out var changed).IsBlocked);
            var drawn = Off(changed.EffectiveOutput);
            Assert.Contains("F2L2", drawn);

            // «Desvincular todos y eliminar» of the page.
            var plan = ProjectVariablesBatch.Plan(Read(YesNo(true)), new[] { View(changed.AuthoredOutput) },
                new ProjectVariablesBatchRequest(new[] { new ProjectVariableDraftRow(H, false, "T", null, ProjectVariableDraftRemoval.UnlinkAllAndDelete) }, Array.Empty<string>()), Context);
            Assert.True(plan.IsSuccess, string.Join(" | ", plan.Errors.Select(error => error.Text)));
            var unlinked = Assert.Single(plan.Plan.RackMutations);
            Assert.Equal(drawn, Off(unlinked.EffectiveOutput));
            Assert.False(RegistryCommit.Prepare(plan.Plan, Read(YesNo(true)), new[] { View(changed.AuthoredOutput) }, SelectiveTemplateFixtures.Catalog).IsBlocked);

            // The same one at a time, and deleting the variable from the classic window.
            var one = ProjectVariableMutationPreflight.Unlink(YesNo(true), RackA, Floor(0, 1), new[] { View(changed.AuthoredOutput) }, Context);
            Assert.Equal(drawn, Off(Assert.Single(one.Plan.RackMutations).EffectiveOutput));
            var all = ProjectVariableMutationPreflight.UnlinkAllAndDelete(YesNo(true), VariableId.Parse(H), new[] { View(changed.AuthoredOutput) }, Context);
            Assert.Equal(drawn, Off(Assert.Single(all.Plan.RackMutations).EffectiveOutput));

            // And the window opens it as it is drawn.
            Assert.Equal(drawn, Off(Editor(unlinked.AuthoredOutput.ToDomain()).Design));
        }

        [Fact]
        public void ARepairedLargueroAPisoCarriesTheTopesOfItsTemplates()
        {
            // The number behind the link is Sí and the marks are those of No: the variable is gone, and what is kept governs again.
            var design = NoTopeInN2();
            design.Bays[1].FloorBeam = true;
            var rack = Rack(design, RackA, (Floor(0, 1).Value, H));

            var repair = ProjectVariableMutationPreflight.RepairBrokenRack(G9ContractTestSupport.Registry(), RackA, new[] { View(rack) }, true, Context);

            Assert.True(repair.IsSuccess, repair.Error);
            Assert.Contains("F2L2", Off(Assert.Single(repair.Plan.RackMutations).EffectiveOutput));
        }

        [Fact]
        public void ALinkOfAnythingElseSaysNothingOfTheTopes()
        {
            // The marks of the rack are not those of its template (the classic editor knows no templates): what is drawn is the same with and
            // without a link of the holgura.
            var design = NoTopeInN2();
            design.SafetySelections.Single().TopeOffCells.Clear();
            var resolver = new SelectiveEffectiveDesignResolver();

            var plain = resolver.Resolve(Rack(design, RackA), null, Context);
            var linked = resolver.Resolve(Rack(design, RackA, (ClearanceToken, H)), Registry(3.0, null, 6.0), Context);

            Assert.True(linked.IsSuccess, linked.Error);
            Assert.Equal(Off(plain.Design), Off(linked.Design));
        }

        [Fact]
        public void ACountThatAddsOrTakesWhatHasTemplatesIsNotRefused()
        {
            foreach (var (token, from, to) in new[]
            {
                (SelectivePlace.Fondo(0).Of(SelectiveCountProperties.FondoFronts).Value, 3, 1), (SelectivePlace.Fondo(1).Of(SelectiveCountProperties.FondoFronts).Value, 3, 5),
                (SelectiveCountProperties.Fondos.Value, 2, 1), (SelectiveCountProperties.Fondos.Value, 2, 3),
                (Of(1, SelectiveCountProperties.FrontLevels).Value, 3, 1), (Of(1, SelectiveCountProperties.FrontLevels).Value, 3, 5),
            })
            {
                var rack = Rack(TwoThatAgree().Design, RackA, (token, H));
                var commit = Change(rack, G9ContractTestSupport.Registry(LinkedNumberTests.NumberJson(H, "N", from)), "N", to.ToString(), out _);
                Assert.False(commit.IsBlocked, token + ": " + commit.Error);
            }
        }

        // ------------------------------------------------------------------ copies and templates of the library

        [Fact]
        public void ACopyWhoseVariableChangedDoesNotLoseItsTemplate()
        {
            var editor = Editor(SelectiveTemplateFixtures.Design());
            Assert.Null(editor.SetLinkedSource(new[] { Cell(1, 0, SelectiveElementMeasures.PalletFront) }, Link(40.0), 40.0).Error);
            Assert.Null(editor.UseFrenteTemplate(new[] { 1 }, Frente()).Error);
            Assert.True(editor.Recompose(), editor.LastError);

            var refused = SelectiveDoorInsertion.PlanCopy(editor.SnapshotForWrite(), Guid.NewGuid().ToString(), "B", Read(Length(44.0)), Context);
            Assert.False(refused.CanCopy);
            Assert.Contains("F2 usa la plantilla de frente «Tres niveles»", refused.Reason);

            var same = SelectiveDoorInsertion.PlanCopy(editor.SnapshotForWrite(), Guid.NewGuid().ToString(), "B", Read(Length(40.0)), Context);
            Assert.True(same.CanCopy, same.Reason);
        }
    }
}
