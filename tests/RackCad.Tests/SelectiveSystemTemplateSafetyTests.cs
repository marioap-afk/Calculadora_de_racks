using System.Linq;
using RackCad.Application.Catalogs;
using RackCad.Application.Persistence;
using RackCad.Application.ProjectVariables;
using RackCad.Application.Systems.Selective;
using RackCad.Application.VentanaRackCad;
using RackCad.Application.Workspace;
using RackCad.Domain.Systems.Selective;
using Xunit;

namespace RackCad.Tests
{
    /// <summary>
    /// I-76 (the Owner, 2026-12-14: «Sí, sigue»): the parrilla and the tope inside the frente and level templates. Each level of a template
    /// says «con», «sin» or nothing; the larguero of every frente or cell that uses it carries what it says, in the piece the rack chose,
    /// the same in every fondo. The matrix does not change them there, and two templates that disagree on one larguero are refused.
    /// </summary>
    public class SelectiveSystemTemplateSafetyTests
    {
        private static RackCatalog Catalog => SelectiveTemplateFixtures.Catalog;

        private static readonly ProjectVariablesReadResult NoVariables = ProjectVariablesReadResult.Absent();

        private static SelectiveSafetySelection Parrilla()
            => new SelectiveSafetySelection { ElementId = TestCatalogIds.Safety.Decks.Generic, Side = SafetySide.Both, Quantity = 1, ParrillaFrontal = true, ParrillaLateral = true };

        private static SelectiveSafetySelection Tope()
            => new SelectiveSafetySelection { ElementId = TestCatalogIds.Safety.Stops.Beam, Side = SafetySide.Both, TopeFrontal = true, TopeSaque = 3.0 };

        // Three frentes of three levels (N1 on the floor, N2 and N3 on largueros), with parrilla and tope everywhere.
        private static SelectivePalletDesign Design(bool parrilla = true, bool tope = true)
        {
            var design = SelectiveTemplateFixtures.Design();
            if (parrilla) design.SafetySelections.Add(Parrilla());
            if (tope) design.SafetySelections.Add(Tope());
            return design;
        }

        private static SelectiveDraftEditor Editor(SelectivePalletDesign design)
        {
            var editor = new SelectiveDraftEditor(Catalog);
            Assert.True(editor.LoadFrom(design, null, "A"), editor.LastError);
            Assert.True(editor.Recompose(), editor.LastError);
            return editor;
        }

        private static void Ok(SelectiveDraftEditor editor, SelectiveDraftEdit edit)
        {
            Assert.False(edit.Refused, edit.Error);
            Assert.True(editor.Recompose(), editor.LastError);
        }

        private static void Ok(SelectiveDraftEditor editor, SelectiveSafetyEdit edit)
        {
            Assert.False(edit.Refused, edit.Error);
            Assert.True(editor.Recompose(), editor.LastError);
        }

        private static SelectiveMatrixPosition At(int front, int level) => new SelectiveMatrixPosition(front, level);

        private static bool ParrillaAt(SelectiveDraftEditor editor, int front, int level)
        {
            var read = SelectiveSafetyView.ReadParrilla(editor, new[] { At(front, level) });
            Assert.True(read.HasValue);
            return read.Value;
        }

        private static bool TopeAt(SelectiveDraftEditor editor, int front, int level)
        {
            var read = SelectiveSafetyView.ReadTope(editor, new[] { At(front, level) });
            Assert.True(read.HasValue);
            return read.Value;
        }

        // A frente template of three levels like the fixture's, whose N3 has no parrilla and whose N2 has no tope.
        private static DrawingSystemTemplate Frente(string id = "f1", string name = "Sin parrilla arriba", bool? parrillaN3 = false, bool? topeN2 = false)
        {
            var template = new DrawingSystemTemplate { Id = id, Name = name, Kind = DrawingSystemTemplateKind.Frente, FloorBeam = false, FloorBeamRise = 4.0 };
            foreach (var level in SelectiveTemplateFixtures.Bay().Levels) template.Levels.Add(SelectiveSystemTemplates.CopyLevel(level));
            SelectiveSystemTemplates.SetSafety(template, 1, null, topeN2);
            SelectiveSystemTemplates.SetSafety(template, 2, parrillaN3, null);
            return template;
        }

        private static DrawingSystemTemplate Nivel(string id = "n1", bool? parrilla = false, bool? tope = null)
        {
            var template = new DrawingSystemTemplate { Id = id, Name = "Nivel sin parrilla", Kind = DrawingSystemTemplateKind.Nivel };
            template.Levels.Add(SelectiveSystemTemplates.CopyLevel(SelectiveTemplateFixtures.Bay().Levels[0]));
            SelectiveSystemTemplates.SetSafety(template, 0, parrilla, tope);
            return template;
        }

        // ------------------------------------------------------------------ making a template

        [Fact]
        public void Make_AFrenteTemplateSaysWhatTheLarguerosOfItsLevelsCarry()
        {
            var editor = Editor(Design());
            Ok(editor, SelectiveSafetyView.WriteParrilla(editor, new[] { At(0, 2) }, false));

            Ok(editor, editor.MakeFrenteTemplate(new[] { 0 }, "f9", "Como el F1", out var made));

            Assert.Null(SelectiveSystemTemplates.SafetyAt(made, 0).Parrilla); // N1 rests on the floor: no larguero, each rack decides
            Assert.Null(SelectiveSystemTemplates.SafetyAt(made, 0).Tope);
            Assert.True(SelectiveSystemTemplates.SafetyAt(made, 1).Parrilla);
            Assert.True(SelectiveSystemTemplates.SafetyAt(made, 1).Tope);
            Assert.False(SelectiveSystemTemplates.SafetyAt(made, 2).Parrilla);
            Assert.True(SelectiveSystemTemplates.SafetyAt(made, 2).Tope);
        }

        [Fact]
        public void Make_ARackWithoutThePieceLeavesItToEachRack()
        {
            var editor = Editor(Design(parrilla: false));

            Ok(editor, editor.MakeNivelTemplate(new[] { At(0, 1) }, "n9", "Nivel", out var made));

            Assert.Null(SelectiveSystemTemplates.SafetyAt(made, 0).Parrilla);
            Assert.True(SelectiveSystemTemplates.SafetyAt(made, 0).Tope);
        }

        [Fact]
        public void Make_FrentesThatDifferOnlyInTheirParrilla_MakeNoTemplate_AndAreToldWhy()
        {
            var editor = Editor(Design());
            Ok(editor, SelectiveSafetyView.WriteParrilla(editor, new[] { At(1, 2) }, false));

            var refused = editor.MakeFrenteTemplate(new[] { 0, 1 }, "f9", "X", out var made);

            Assert.True(refused.Refused);
            Assert.Null(made);
            Assert.Contains("parrilla", refused.Error);
        }

        // ------------------------------------------------------------------ using it

        [Fact]
        public void Use_TheLarguerosOfTheFrenteCarryWhatTheTemplateSays_AndTheOthersKeepTheirs()
        {
            var editor = Editor(Design());

            Ok(editor, editor.UseFrenteTemplate(new[] { 1 }, Frente()));

            Assert.False(ParrillaAt(editor, 1, 2));
            Assert.True(ParrillaAt(editor, 1, 1)); // the template says nothing of it: the rack's
            Assert.False(TopeAt(editor, 1, 1));
            Assert.True(TopeAt(editor, 1, 2));
            Assert.True(ParrillaAt(editor, 0, 2));
            Assert.True(ParrillaAt(editor, 2, 2));
            Assert.Equal("f1", editor.FrenteTemplateAt(0, 1).Id);
        }

        [Fact]
        public void Use_ALevelTemplateGivesItsCellOnly()
        {
            var editor = Editor(Design());

            Ok(editor, editor.UseNivelTemplate(new[] { At(2, 1) }, Nivel()));

            Assert.False(ParrillaAt(editor, 2, 1));
            Assert.True(ParrillaAt(editor, 2, 2));
            Assert.True(TopeAt(editor, 2, 1));
        }

        [Fact]
        public void Matrix_DoesNotChangeWhatATemplateGives_ButChangesTheRest()
        {
            var editor = Editor(Design());
            Ok(editor, editor.UseFrenteTemplate(new[] { 1 }, Frente()));

            var refused = SelectiveSafetyView.WriteParrilla(editor, new[] { At(1, 2) }, true);
            Assert.True(refused.Refused);
            Assert.Contains("la da la plantilla «Sin parrilla arriba»", refused.Error);

            var mixed = SelectiveSafetyView.WriteParrilla(editor, new[] { At(1, 2), At(2, 2) }, false);
            Ok(editor, mixed);
            Assert.False(ParrillaAt(editor, 2, 2));

            var same = SelectiveSafetyView.WriteParrilla(editor, new[] { At(1, 2) }, false); // what the template gives anyway
            Assert.False(same.Refused, same.Error);

            var everywhere = SelectiveSafetyView.WriteAll(editor, SelectiveSafetyDefaults.ParrillaType, true);
            Ok(editor, everywhere);
            Assert.Contains("plantilla", everywhere.Notice);
            Assert.False(ParrillaAt(editor, 1, 2));
            Assert.True(ParrillaAt(editor, 2, 2));
        }

        [Fact]
        public void Use_ARackWithoutThePieceGetsNone_IsTold_AndGetsItOnceItChoosesThePiece()
        {
            var editor = Editor(Design(parrilla: false));
            var template = Frente(parrillaN3: true, topeN2: null);
            SelectiveSystemTemplates.SetSafety(template, 1, false, null);

            Ok(editor, editor.UseFrenteTemplate(new[] { 0 }, template));
            Assert.Contains("pide parrilla", editor.TemplateSafetyNotice);
            Assert.Equal("f1", editor.FrenteTemplateAt(0, 0).Id);

            editor.ReplaceSafety(editor.CopySafety().Concat(new[] { Parrilla() }));
            Assert.True(editor.Recompose(), editor.LastError);

            Assert.Null(editor.TemplateSafetyNotice);
            Assert.False(ParrillaAt(editor, 0, 1));
            Assert.True(ParrillaAt(editor, 0, 2));
            Assert.True(ParrillaAt(editor, 1, 1));
        }

        [Fact]
        public void Use_TwoTemplatesThatDisagreeOnOneLargueroInTwoFondos_AreRefused()
        {
            var editor = Editor(Design());
            Ok(editor, editor.SetFondoCount(2));
            editor.SetFondoScope(0);
            Ok(editor, editor.UseFrenteTemplate(new[] { 1 }, Frente()));

            editor.SetFondoScope(1);
            var edit = editor.UseFrenteTemplate(new[] { 1 }, Frente("f2", "Con parrilla arriba", parrillaN3: true));

            Assert.False(edit.Refused, edit.Error);
            Assert.False(editor.Recompose());
            Assert.Contains("va con el larguero en todos los fondos", editor.LastError);
            Assert.Contains("«Con parrilla arriba»", editor.LastError);
        }

        // ------------------------------------------------------------------ the document and the page

        [Fact]
        public void Document_KeepsWhatEachLevelSays_AndATemplateThatSaysNothingWritesNothing()
        {
            var template = Frente();
            var read = DrawingSystemTemplateDocument.From(template).ToDomain();
            Assert.True(SelectiveSystemTemplates.SameVersion(template, read));
            Assert.False(SelectiveSystemTemplates.SafetyAt(read, 1).Tope);
            Assert.Null(SelectiveSystemTemplates.SafetyAt(read, 1).Parrilla);
            Assert.False(SelectiveSystemTemplates.SafetyAt(read, 2).Parrilla);

            var plain = Frente(parrillaN3: null, topeN2: null);
            Assert.False(SelectiveSystemTemplates.SaysSafety(plain));
            Assert.Null(DrawingSystemTemplateDocument.From(plain).Safety);
            Assert.False(SelectiveSystemTemplates.SameVersion(template, plain));

            var editor = Editor(Design());
            Ok(editor, editor.UseFrenteTemplate(new[] { 1 }, template));
            var store = new SelectivePalletDesignStore();
            var stored = store.Deserialize(store.Serialize(SelectivePalletDesignDocument.From(editor.Design, "r1", "A"))).ToDomain();
            Assert.True(SelectiveSystemTemplates.SameVersion(template, SelectiveSystemTemplates.FrenteOf(stored, stored.Bays[1])));
        }

        [Fact]
        public void Page_ATemplateWhoseParrillaChangesReachesEveryRackThatUsesIt()
        {
            var editor = Editor(Design());
            Ok(editor, editor.UseFrenteTemplate(new[] { 1 }, Frente()));
            var racks = new[] { Rack("r1", editor.Design) };
            var changed = Frente(parrillaN3: true);

            var plan = DrawingTemplatesRules.PlanWrite(Empty, racks, NoVariables, Catalog,
                new TemplatesDoorWrite(7, new SessionId(1), DrawingTemplatesRules.Read(Empty, racks, NoVariables, Catalog).Fingerprint, null, null, null, null, changed));

            Assert.True(plan.CanWrite, plan.Reason);
            var written = Assert.Single(plan.Racks).Selective.Design;
            Assert.Equal("f1", SelectiveSystemTemplates.FrenteOf(written, written.Bays[1]).Id);
            var parrilla = SelectiveSafetyFamilies.SelectedOfType(written.SafetySelections, Catalog.SafetyElements, SelectiveSafetyDefaults.ParrillaType);
            Assert.DoesNotContain(parrilla.ParrillaOffCells, c => c.Frente == 1 && c.Level == 1);
        }

        // ------------------------------------------------------------------ a box a variable governs (I-74 Lote 09, ADR-0062)

        [Fact]
        public void Use_ATemplateDoesNotOverruleTheTopeOfABoxAVariableGoverns()
        {
            var editor = Editor(Design());
            var box = SelectivePlace.SafetyCell(1, 0).Of(SelectiveElementMeasures.TopeCell); // N2 of F2: the template takes its tope away
            var link = LinkedPropertyEditState.Reference(1.0, VariableId.Parse(PostPeralteCommitFixture.Y));
            Assert.Null(editor.SetLinkedSource(box, link, 1.0).Error);
            Assert.True(editor.Recompose(), editor.LastError);

            var edit = editor.UseFrenteTemplate(new[] { 1 }, Frente());
            var refusal = edit.Refused ? edit.Error : editor.Recompose() ? null : editor.LastError;
            Assert.Contains("gobierna el tope de F2 · larguero 1 y la plantilla «Sin parrilla arriba» dice otra cosa", refusal);
            editor.RestoreLastValid();
            Assert.True(TopeAt(editor, 1, 1));

            // When the variable says what the template says, the two agree.
            Assert.Null(editor.SetLinkedSource(box, LinkedPropertyEditState.Reference(0.0, VariableId.Parse(PostPeralteCommitFixture.Y)), 0.0).Error);
            Assert.True(editor.Recompose(), editor.LastError);
            Ok(editor, editor.UseFrenteTemplate(new[] { 1 }, Frente()));
            Assert.False(TopeAt(editor, 1, 1));
        }

        private static TemplateRackSource Rack(string id, SelectivePalletDesign design)
            => new TemplateRackSource(id, id, new SelectivePalletDesignStore().Serialize(SelectivePalletDesignDocument.From(design, id, id)));

        private static DrawingTemplatesRegister Empty => DrawingTemplatesRegister.Parse(DrawingTemplatesRegister.Empty.With(System.Array.Empty<RackCad.Domain.RackFrames.DrawingCabeceraTemplate>()));
    }
}
