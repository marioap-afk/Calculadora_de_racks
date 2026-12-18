#nullable enable
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Runtime.CompilerServices;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using RackCad.Application.Catalogs;
using RackCad.Application.Persistence;
using RackCad.Application.ProjectVariables;
using RackCad.Application.Systems.Selective;
using RackCad.Application.VentanaRackCad;
using RackCad.Application.Workspace;
using RackCad.Domain.RackFrames;
using RackCad.Domain.Systems.Selective;
using RackCad.UI.VentanaRackCad;
using Xunit;
using static RackCad.UI.Tests.SelectiveTemplatesEditorTests;
using static RackCad.UI.Tests.SelectiveWindowFixtures;

namespace RackCad.UI.Tests
{
    /// <summary>
    /// I-74 Lote 21 (ADR-0066): the variables of the templates in the page «Plantillas de dibujo», over a drawing in memory that answers with the rules
    /// of the commands. The page alone, with no window. Since the Lote 24 (ADR-0070) they are written in the table of the template.
    /// </summary>
    public sealed class TemplateVariablesPageTests
    {
        private const string FrenteId = "f-1";

        private static readonly RackCatalog Catalog = UiSupport.LoadCatalogSafe();

        private static ProjectVariableDocument Variable(int n, string name, VariableType type, double? value, string? text = null) => new ProjectVariableDocument
        {
            VariableId = "7f3a4b5c-5d7f-4b8e-8c9a-1f3d5b7c9f" + n.ToString("00"), Name = name, Type = type.ToString(),
            Definition = new ProjectVariableDefinitionDocument { Kind = text == null ? "literal" : "choice", Value = value, Text = text },
        };

        private static string Beam(int at) => Catalog.BeamProfiles.Where(b => !string.IsNullOrWhiteSpace(b?.Id)).ElementAt(at).Id.Trim();

        /// <summary>ALTO (50 in), NIVELES (3), SI (yes) and LARGUERO (the second of the catalog).</summary>
        private static ProjectVariablesReadResult Register(double alto = 50.0, double niveles = 3.0, bool yes = true)
            => Variables(Variable(1, "ALTO", VariableType.Length, alto), Variable(2, "NIVELES", VariableType.Number, niveles),
                Variable(3, "SI", VariableType.Boolean, yes ? 1.0 : 0.0), Variable(4, "LARGUERO", VariableType.ChoiceBeam, null, Beam(1)));

        private static DrawingSystemTemplate Frente(int levels = 3)
        {
            var peralte = PeralteList.Parse(Catalog.BeamProfiles.First(b => b.Id.Trim() == Beam(0)).Peraltes)[0];
            var template = new DrawingSystemTemplate { Id = FrenteId, Name = "Tres niveles", Kind = DrawingSystemTemplateKind.Frente, FloorBeam = true, FloorBeamRise = 6.0 };
            for (var i = 0; i < levels; i++)
                template.Levels.Add(new SelectiveCell { Pallet = new Tarima { Frente = 42.0, Alto = 50.0 }, PalletCount = 2, BeamId = Beam(0), BeamPeralte = peralte });
            return template;
        }

        /// <summary>The drawing of the page: its register, its variables, and the answers of the two commands.</summary>
        private sealed class Drawing
        {
            public Drawing(ProjectVariablesReadResult variables, params object[] templates)
            {
                Variables = variables;
                Racks = templates.OfType<TemplateRackSource>().ToArray();
                Register = DrawingTemplatesRegister.Parse(DrawingTemplatesRegister.Empty.With(templates.OfType<DrawingCabeceraTemplate>(), templates.OfType<DrawingSystemTemplate>(), null));
                Page = new TemplatesPageViewModel(new SessionId(7), UiSupport.LoadCatalogSafe, null!);
                Page.ReadRequested += _ => Read();
                Page.WriteRequested += _ => Write();
                Read();
            }

            public ProjectVariablesReadResult Variables { get; set; }

            public DrawingTemplatesRegister Register { get; set; }

            public TemplateRackSource[] Racks { get; }

            public TemplatesPageViewModel Page { get; }

            public SystemTemplatesViewModel Systems => Page.Systems;

            public TemplatesDoorWrite? LastWrite { get; private set; }

            /// <summary>The register the last save wrote, as the drawing keeps it.</summary>
            public string LastJson { get; private set; } = string.Empty;

            /// <summary>The racks the last save wrote: their id and their design.</summary>
            public IReadOnlyList<string> LastRacks { get; private set; } = Array.Empty<string>();

            public void Read() => Page.Load(DrawingTemplatesRules.Read(Register, Racks, Variables, Catalog));

            /// <summary>The page «Variables» over the same drawing, read now.</summary>
            public VariablesPageViewModel VariablesPage(Func<IReadOnlyList<string>, IReadOnlyList<(string RackId, string Name)>>? conflicts = null)
            {
                var page = new VariablesPageViewModel(new SessionId(7), conflicts, UiSupport.LoadCatalogSafe);
                Assert.True(page.Load(new VariablesDoorRead(1, true, Variables, Array.Empty<ProjectVariableScanEntry>(), CustomPropertiesReadResult.Absent(), null)
                {
                    Templates = DrawingTemplatesRules.LinkedTemplates(Register, Racks, Variables, Catalog), TemplateRegister = Register,
                }));
                return page;
            }

            private void Write()
            {
                LastWrite = Page.BuildWrite(1);
                Page.BeginWriting();
                var plan = DrawingTemplatesRules.PlanWrite(Register, Racks, Variables, Catalog, LastWrite);
                if (plan.CanWrite) Register = DrawingTemplatesRegister.Parse(plan.RegisterJson);
                LastJson = plan.RegisterJson;
                LastRacks = plan.Racks.Select(r => r.RackId + " " + (r.Selective == null ? "-" : new SelectivePalletDesignStore().Serialize(SelectivePalletDesignDocument.From(r.Selective.Design, r.RackId, r.Name)))).ToList();
                Page.EndWriting(new TemplatesDoorWritten(1, plan.CanWrite, plan.CanWrite ? plan.DoneText : plan.Reason));
                Read();
            }
        }

        // The field of a variable in the table (I-74 Lote 24, ADR-0070): «Niveles», «Larguero a piso» and its elevation above it; a column of «Todos»,
        // of a level, or of the one row of a template of one level. A box takes «=»; a list has the field of «Variable…» under it.
        private static SelectiveLinkedFieldItem Field(Drawing drawing, string key, int? level = null)
        {
            var systems = drawing.Systems;
            switch (key)
            {
                case "levels": return Assert.IsType<SelectiveElementFieldItem>(systems.LevelsField).Linked;
                case "floorBeamRise": return Assert.IsType<SelectiveElementFieldItem>(systems.FloorBeamRiseField).Linked;
                case "floorBeam": return Assert.IsType<SelectiveLinkedFieldItem>(systems.FloorBeamVariable);
            }

            var cell = Cell(level.HasValue ? Row(drawing, level.Value) : systems.AllLevelsRow ?? Assert.Single(systems.LevelRows), key);
            return cell.List != null ? Assert.IsType<SelectiveLinkedFieldItem>(cell.List.Variable) : Assert.IsType<SelectiveLinkedFieldItem>(cell.Linked);
        }

        private static readonly string[] Keys = { "front", "height", "count", "beam", "backBeam", "peralte", "length", "clear", "parrilla", "tope" };

        private static TemplateCellItem Cell(SystemLevelRow row, string key) => key switch
        {
            "front" => row.FrenteCell,
            "height" => row.AltoCell,
            "count" => row.CountCell,
            "beam" => row.BeamCell,
            "backBeam" => row.BackCell,
            "peralte" => row.PeralteCell,
            "length" => row.LengthCell,
            "clear" => row.ClearCell,
            "parrilla" => row.ParrillaCell,
            "tope" => row.TopeCell,
            _ => throw new ArgumentException(key),
        };

        private static Drawing OpenFrente(int levels = 3, ProjectVariablesReadResult? variables = null)
        {
            var drawing = new Drawing(variables ?? Register(), Frente(levels));
            drawing.Page.OpenSystem(FrenteId);
            Assert.True(drawing.Systems.IsDetail, drawing.Page.Message);
            return drawing;
        }

        private static SystemLevelRow Row(Drawing drawing, int level) => drawing.Systems.LevelRows.Single(row => row.Index == level);

        private static string Links(Drawing drawing, string id = FrenteId) => string.Join(", ", drawing.Register.LinksOf(id).Properties.Select(p => p.Value));

        // ------------------------------------------------------------------ the frente and level templates

        [Fact]
        public void TheTableHasEveryFieldOfTheTemplate_AndALevelTemplateHasNeitherTodosNorTheFieldsOfAFrente()
        {
            var drawing = OpenFrente();
            var all = drawing.Systems.AllLevelsRow!;
            Assert.Equal(("Todos", false), (all.Label, all.ShowsRemove));
            Assert.Equal(new[] { "N3", "N2", "N1" }, drawing.Systems.LevelRows.Select(r => r.Label));
            Assert.Equal(new[] { "Frente", "Alto", "Tarimas", "Larguero", "Trasero", "Peralte", "Largo", "Claro", "Parrilla", "Tope" }, all.Cells.Select(c => c.Column));

            // No field of the template is without its variable: the boxes take «=», and the lists end in «Variable…».
            foreach (var key in new[] { "levels", "floorBeam", "floorBeamRise" }) Assert.NotNull(Field(drawing, key));
            foreach (var key in Keys)
            {
                Assert.NotNull(Field(drawing, key));
                for (var level = 0; level < 3; level++) Assert.NotNull(Field(drawing, key, level));
            }

            Assert.All(drawing.Systems.LevelRows.Append(all).SelectMany(r => r.Cells).Where(c => c.List != null),
                c => Assert.Equal((ListVariable.Value, SelectiveLinkedFieldItem.OpenText), (c.List!.Options[^1].Value, c.List.Options[^1].Label)));
            Assert.Equal(("3", "50", "42"), (Field(drawing, "levels").Text, Field(drawing, "height").Text, Field(drawing, "front").Text));

            // The levels have what «Todos» gives them: gray, and «Todos» says no «varía».
            Assert.All(drawing.Systems.LevelRows.SelectMany(r => r.Cells), c => Assert.True(c.IsMuted, c.Column));
            Assert.All(all.Cells, c => Assert.Equal((false, false), (c.Varies, c.IsMuted)));
            Assert.False(drawing.Page.IsDirty);

            var nivel = Frente(1);
            (nivel.Id, nivel.Name, nivel.Kind, nivel.FloorBeam) = ("n-1", "Nivel", DrawingSystemTemplateKind.Nivel, false);
            var level1 = new Drawing(Register(), nivel);
            level1.Page.OpenSystem("n-1");
            Assert.False(level1.Systems.HasAllLevelsRow);
            Assert.Null(level1.Systems.LevelsField);
            Assert.Null(level1.Systems.FloorBeamRiseField);
            Assert.Null(level1.Systems.FloorBeamVariable);
            var row = Assert.Single(level1.Systems.LevelRows);
            Assert.All(Keys, key => Assert.NotNull(Field(level1, key)));
            Assert.All(row.Cells, c => Assert.False(c.IsMuted || c.Varies, c.Column));
            Assert.False(row.CanRemove);
        }

        [Fact]
        public void AVariableInTodosGoesToEveryLevel_AndIsSavedAsTheSectionOfBeforeSavedIt()
        {
            var drawing = OpenFrente();
            var all = drawing.Systems.AllLevelsRow!;
            var box = Field(drawing, "height");

            Enter(box, "=ALTO + 5");

            Assert.Same(all, drawing.Systems.AllLevelsRow); // the row that is being written is not made again, nor its box
            Assert.Same(box, Field(drawing, "height"));
            Assert.Equal(new[] { "55", "55", "55" }, drawing.Systems.LevelRows.Select(row => row.Alto));
            Assert.All(drawing.Systems.LevelRows, row => Assert.Equal(("=ALTO + 5", true), (row.AltoCell.Linked!.Text, row.AltoCell.IsMuted)));
            Assert.Equal(string.Empty, Row(drawing, 0).GovernedText); // with the variables of the drawing, the cells say it
            Assert.True(drawing.Page.IsDirty);
            Assert.Contains("=ALTO + 5", drawing.Systems.ChangesText);

            drawing.Systems.AskUpdate();

            Assert.Equal("template.level.palletHeight@1, template.level.palletHeight@2, template.level.palletHeight@3", Links(drawing));
            Assert.False(drawing.Page.IsDirty);
            Assert.Equal("Al día", drawing.Systems.State);
            Assert.Equal("=ALTO + 5", Field(drawing, "height").Text);

            // The variable changed in the drawing and nobody took the template: the page says it, and a save puts the value.
            drawing.Variables = Register(alto: 60.0);
            drawing.Read();
            Assert.Contains("dan otros valores", drawing.Systems.LinksNotice);
        }

        [Fact]
        public void ALevelHasItsOwnVariable_TodosSaysItVaries_AndALevelThatGoesTakesItsVariable()
        {
            var drawing = OpenFrente();
            Enter(Field(drawing, "height", level: 1), "=ALTO + 9");

            Assert.Equal(("50", "59", "50"), (Row(drawing, 0).Alto, Row(drawing, 1).Alto, Row(drawing, 2).Alto));
            Assert.All(drawing.Systems.LevelRows, row => Assert.False(row.AltoCell.IsMuted));
            Assert.All(drawing.Systems.LevelRows, row => Assert.True(row.FrenteCell.IsMuted)); // the other columns are as they were
            var height = drawing.Systems.AllLevelsRow!.AltoCell;
            Assert.Equal((true, string.Empty), (height.Varies, height.Field.Text));
            Assert.StartsWith("Varía", Field(drawing, "height").SourceText);

            // A number by hand in a level; one in «Todos» goes to all of them.
            Row(drawing, 0).Alto = "48";
            Assert.Equal(("48", "59"), (Row(drawing, 0).Alto, Row(drawing, 1).Alto));
            drawing.Systems.AllLevelsRow.Alto = "52";
            Assert.Equal(new[] { "52", "52", "52" }, drawing.Systems.LevelRows.Select(row => row.Alto));
            Assert.All(drawing.Systems.LevelRows, row => Assert.True(row.AltoCell.IsMuted));
            Assert.False(drawing.Systems.AllLevelsRow.AltoCell.Varies);

            // The level goes, and its variable with it; the ones above keep theirs.
            Enter(Field(drawing, "front", level: 2), "=ALTO - 8");
            drawing.Systems.RemoveLevel(1);
            Assert.Equal(2, drawing.Systems.LevelRows.Count);
            Assert.Equal(("42", "=ALTO - 8"), (Row(drawing, 0).FrenteCell.Linked!.Text, Row(drawing, 1).FrenteCell.Linked!.Text));
            drawing.Systems.AskUpdate();
            Assert.Equal("template.level.palletFront@2", Links(drawing));
        }

        // Review of the Lote 24, 2: what was written and not confirmed in the row of a level that leaves, or of one above it, does not stay in the level
        // that comes down to its place.
        [Fact]
        public void ALevelThatLeavesTakesWhatWasWrittenInTheRowsThatMove_AndSaysIt()
        {
            var drawing = OpenFrente();
            Field(drawing, "front", level: 1).Type("=ALTO");
            Field(drawing, "front", level: 2).Type("=ALTO - 1");
            Assert.False(drawing.Systems.CanUpdate);

            drawing.Systems.RemoveLevel(1);

            Assert.Equal(new[] { "N2", "N1" }, drawing.Systems.LevelRows.Select(row => row.Label));
            Assert.All(drawing.Systems.LevelRows, row => Assert.Equal(("42", false), (row.Frente, row.FrenteCell.Linked!.IsPending)));
            Assert.Contains("«Frente de tarima de N2»", drawing.Page.Message);
            Assert.Contains("«Frente de tarima de N3»", drawing.Page.Message);
            Assert.True(drawing.Systems.CanUpdate, drawing.Systems.UpdateBlockedText);
        }

        [Fact]
        public void AListOfALevelThatDiffersMakesTodosSayItVaries_AndTodosMakesThemTheSameAgain()
        {
            var drawing = OpenFrente();
            var all = drawing.Systems.AllLevelsRow!;
            Row(drawing, 2).Beam.SelectedValue = Beam(1).ToUpperInvariant();

            Assert.Equal((true, (string?)null), (all.BeamCell.Varies, all.Beam.SelectedValue));
            Assert.All(drawing.Systems.LevelRows, row => Assert.False(row.BeamCell.IsMuted));

            all.Beam.SelectedValue = Beam(2).ToUpperInvariant();
            Assert.All(drawing.Systems.LevelRows, row => Assert.Equal((Beam(2).ToUpperInvariant(), true), (row.Beam.SelectedValue, row.BeamCell.IsMuted)));
            Assert.False(all.BeamCell.Varies);
        }

        [Fact]
        public void TheListsAndTheYesNosFollowTheirVariables()
        {
            var drawing = OpenFrente();
            var all = drawing.Systems.AllLevelsRow!;
            all.Beam.SelectedValue = ListVariable.Value; // «Variable…» shows its field, and writes nothing
            Assert.True(all.Beam.Variable!.IsOpen);
            Assert.False(drawing.Page.IsDirty);

            Enter(Field(drawing, "beam"), "=LARGUERO");
            Enter(Field(drawing, "parrilla"), "=SI");
            Enter(Field(drawing, "floorBeam"), "=SI");

            Assert.All(drawing.Systems.LevelRows, row =>
            {
                Assert.Equal((Beam(1).ToUpperInvariant(), true), (row.Beam.ValueInForce, row.BeamCell.IsMuted));
                Assert.Equal((SafetyWith, true), (row.Parrilla.ValueInForce, row.ParrillaCell.IsMuted));
                Assert.True(row.Tope.IsEnabled);
            });
            Assert.False(drawing.Systems.CanEditFloorBeam);
            Assert.True(Field(drawing, "floorBeam").IsLinked);
            Assert.Empty(drawing.Systems.FrenteGovernedText); // with the variables of the drawing, the field under the box says it

            Field(drawing, "parrilla").Unlink();
            Assert.All(drawing.Systems.LevelRows, row => Assert.Equal((SafetyWith, true), (row.Parrilla.SelectedValue, row.Parrilla.IsEnabled)));
        }

        private const string SafetyWith = "CON";

        // I-74 Lote 22 (ADR-0067): the conditions are read by the fields of a template as by those of a rack.
        [Fact]
        public void AConditionGovernsAYesNoOfTheTemplate_AndAChoiceItsNumbers()
        {
            var drawing = OpenFrente();
            Enter(Field(drawing, "parrilla"), "=ALTO > 55");
            Enter(Field(drawing, "floorBeam"), "=NO(ALTO > 55)");
            Enter(Field(drawing, "levels"), "=SI(ALTO > 55, 2, NIVELES)");
            Enter(Field(drawing, "height"), "=SI(Y(ALTO > 55, NIVELES >= 3), ALTO + 5, 48)");

            Assert.Equal((true, 3), (drawing.Systems.FloorBeam, drawing.Systems.LevelRows.Count));
            Assert.All(drawing.Systems.LevelRows, row => Assert.Equal(("SIN", "48"), (row.Parrilla.ValueInForce, row.Alto)));
            drawing.Systems.AskUpdate();
            Assert.Equal("Al día", drawing.Systems.State);

            // What the variable does to it, read by the page «Variables» and by the template that is read again.
            var variables = drawing.VariablesPage();
            Pick(variables, "ALTO");
            Define(variables, "60");
            Assert.StartsWith("La plantilla «Tres niveles» toma los valores nuevos.", variables.RedrawText);

            drawing.Systems.AskRename();
            drawing.Systems.QuestionName = "Dos niveles";
            drawing.Systems.Confirm();
            drawing.Variables = Register(alto: 60.0);
            drawing.Read(); // the draft takes what the variables give now
            Assert.Equal((false, 2), (drawing.Systems.FloorBeam, drawing.Systems.LevelRows.Count));
            Assert.All(drawing.Systems.LevelRows, row => Assert.Equal("65", row.Alto));
            Assert.Equal((SafetyWith, "65"), (Row(drawing, 1).Parrilla.ValueInForce, Row(drawing, 1).Alto));
            Assert.Equal("=ALTO > 55", Field(drawing, "parrilla").Text);
        }

        [Fact]
        public void AConditionIsNotANumber_NorANumberACondition_AlsoInATemplate()
        {
            var drawing = OpenFrente();
            Assert.Equal("«ALTO > 55» da Sí o No, y aquí va un número: usa =SI(ALTO > 55, 1, 0).", Refused("height", "=ALTO > 55"));
            Assert.NotEmpty(Refused("parrilla", "=ALTO + 5"));
            Assert.NotEmpty(Refused("beam", "=ALTO > 55"));
            Assert.All(drawing.Systems.LevelRows, row => Assert.Equal(("50", "RACK"), (row.Alto, row.Parrilla.ValueInForce)));
            Assert.False(drawing.Systems.CanUpdate);

            string Refused(string key, string text)
            {
                var field = Field(drawing, key);
                field.Type(text);
                Assert.False(field.CommitByEnter());
                return field.Error;
            }
        }

        [Fact]
        public void TheNumberOfLevelsFollowsItsVariable_AndLevelsAreNotAddedByHand()
        {
            var drawing = OpenFrente(levels: 4, Register(niveles: 2.0));
            Enter(Field(drawing, "levels"), "=NIVELES");

            Assert.Equal(2, drawing.Systems.LevelRows.Count);
            Assert.True(drawing.Systems.HasAllLevelsRow);
            Assert.False(drawing.Systems.CanAddLevel);
            Assert.All(drawing.Systems.LevelRows, row => Assert.False(row.CanRemove));
            drawing.Systems.AddLevel();
            Assert.Equal(2, drawing.Systems.LevelRows.Count);

            // A number in «Niveles»: levels on top, as «Añadir nivel»; or the top ones go.
            Field(drawing, "levels").Unlink();
            Enter(Field(drawing, "levels"), "3");
            Assert.Equal(new[] { "N3", "N2", "N1" }, drawing.Systems.LevelRows.Select(row => row.Label));
            Assert.True(drawing.Systems.CanAddLevel);
            Enter(Field(drawing, "levels"), "1");
            Assert.Equal(new[] { "N1" }, drawing.Systems.LevelRows.Select(row => row.Label));
            Assert.False(drawing.Systems.HasAllLevelsRow); // one level: no «Todos»
        }

        [Fact]
        public void ATextThatIsNotConfirmedStopsTheSave_AndDiscardGivesTheTemplateBack()
        {
            var drawing = OpenFrente();
            Enter(Field(drawing, "height"), "=ALTO + 5");
            Field(drawing, "front").Type("=NADA");

            Assert.False(drawing.Systems.CanUpdate);
            Assert.Contains("Frente de tarima", drawing.Systems.UpdateBlockedText);
            Assert.True(drawing.Page.IsDirty);

            drawing.Systems.Discard();
            Assert.Equal(new[] { "50", "50", "50" }, drawing.Systems.LevelRows.Select(row => row.Alto));
            Assert.Equal("50", Field(drawing, "height").Text);
            Assert.False(drawing.Page.IsDirty);
        }

        [Fact]
        public void ADuplicateFollowsTheSameVariables_AndADraftTakesTheValuesOfNow()
        {
            var drawing = OpenFrente();
            Enter(Field(drawing, "height"), "=ALTO + 5");
            drawing.Systems.AskDuplicate();
            drawing.Systems.QuestionName = "Copia";
            drawing.Systems.Confirm();
            Assert.Equal("Copia", drawing.Systems.Name);
            Assert.Equal("=ALTO + 5", Field(drawing, "height").Text);

            drawing.Variables = Register(alto: 60.0);
            drawing.Read();

            Assert.Equal(new[] { "65", "65", "65" }, drawing.Systems.LevelRows.Select(row => row.Alto));
            Assert.Empty(drawing.Systems.LinksNotice);
            drawing.Systems.AskUpdate();
            Assert.Equal(3, drawing.Register.LinksOf(drawing.Systems.SelectedId).Properties.Count);
        }

        // Review of the Lotes 21 and 22, D4: the notice said «guarda la plantilla para ponerlos» with the button off.
        [Fact]
        public void AFrenteWhoseVariablesGiveOtherValuesIsSavedWithThem()
        {
            var drawing = OpenFrente();
            Enter(Field(drawing, "height"), "=ALTO + 5");
            drawing.Systems.AskUpdate();
            drawing.Variables = Register(alto: 60.0);
            drawing.Read();

            Assert.Equal("Sus variables dan otros valores", drawing.Systems.State);
            Assert.True(drawing.Systems.CanUpdate, drawing.Systems.UpdateBlockedText);
            Assert.False(drawing.Page.IsDirty);
            drawing.Systems.AskUpdate();

            Assert.Equal(("Al día", string.Empty), (drawing.Systems.State, drawing.Systems.LinksNotice));
            Assert.All(drawing.Register.Systems.Single().Levels, level => Assert.Equal(65.0, level.Pallet.Alto));
            Assert.Equal(new[] { "65", "65", "65" }, drawing.Systems.LevelRows.Select(row => row.Alto));
            Assert.Equal("=ALTO + 5", Field(drawing, "height").Text);
        }

        [Fact]
        public void ACabeceraWhoseVariablesGiveOtherValuesIsSavedWithThem()
        {
            var drawing = new Drawing(Register(alto: 200.0), Reinforced());
            drawing.Page.Open(ReinforcedId);
            drawing.Page.Modify();
            Enter(drawing.Page.Cabecera!.Essentials.OfType<SelectiveElementFieldItem>().Single(f => f.Key == "alto").Linked, "=ALTO + 4");
            drawing.Page.Cabecera.Apply();
            drawing.Page.AskUpdate();
            drawing.Variables = Register(alto: 240.0);
            drawing.Read();

            Assert.True(drawing.Page.CanUpdate, drawing.Page.UpdateBlockedText);
            drawing.Page.AskUpdate();

            Assert.Equal(("Al día", string.Empty), (drawing.Page.State, drawing.Page.LinksNotice));
            Assert.Equal(244.0, drawing.Register.Cabeceras.Single(template => template.Id == ReinforcedId).Cabecera.Height);
        }

        [Fact]
        public void Variables_WithTemplatesThatCannotBeRead_ADeletionIsRefusedAndAChangeSaysIt()
        {
            var drawing = new Drawing(Register(), Frente()) { Register = DrawingTemplatesRegister.Parse("{ no es un registro") };
            var page = drawing.VariablesPage();
            Pick(page, "ALTO");
            Define(page, "60");
            Assert.EndsWith("Si una plantilla sigue esa variable, no toma el valor nuevo.", page.RedrawText);
            Assert.True(page.CanUpdate, page.UpdateBlockedText);
            Define(page, "50");

            page.Delete();
            Assert.False(page.CanUpdate);
            Assert.Contains("Una plantilla puede seguir «ALTO»", page.UpdateBlockedText);
        }

        [Fact]
        public void WithoutTheVariablesOfTheDrawingTheTableIsTheOneOfAlways()
        {
            var drawing = OpenFrente(variables: ProjectVariablesReadResult.Unreadable("El registro de variables está dañado."));
            var all = drawing.Systems.AllLevelsRow!;
            Assert.Null(drawing.Systems.FloorBeamVariable);
            Assert.IsNotType<SelectiveElementFieldItem>(drawing.Systems.LevelsField);
            Assert.All(drawing.Systems.LevelRows.Append(all).SelectMany(row => row.Cells), cell =>
            {
                Assert.Null(cell.Linked);
                Assert.DoesNotContain(cell.List?.Options ?? Array.Empty<SelectiveChoiceOption>(), option => option.Value == ListVariable.Value);
            });

            Row(drawing, 0).Alto = "48";
            Assert.Equal(("48", true), (Row(drawing, 0).Alto, all.AltoCell.Varies));
            all.Count = "3";
            Assert.Equal(new[] { "3", "3", "3" }, drawing.Systems.LevelRows.Select(row => row.Count));
            Write(drawing.Systems.LevelsField!, "4");
            Assert.Equal(4, drawing.Systems.LevelRows.Count);
            drawing.Systems.AskUpdate();
            Assert.Equal("Al día", drawing.Systems.State);
        }

        [Fact]
        public void WithoutTheVariablesOfTheDrawing_WhatAVariableGivesIsOnlyRead()
        {
            var drawing = OpenFrente();
            Enter(Field(drawing, "height", level: 0), "=ALTO + 5");
            Enter(Field(drawing, "parrilla"), "=SI");
            drawing.Systems.AskUpdate();
            drawing.Variables = ProjectVariablesReadResult.Unreadable("El registro de variables está dañado.");
            drawing.Read();

            var all = drawing.Systems.AllLevelsRow!;
            Assert.StartsWith("Con variable: alto de tarima", Row(drawing, 0).GovernedText);
            Assert.EndsWith("Aquí no se cambia: no se pudieron leer las variables del dibujo.", Row(drawing, 0).GovernedText);
            Assert.Equal((true, false), (Row(drawing, 0).AltoCell.Plain!.IsReadOnly, Row(drawing, 1).AltoCell.Plain!.IsReadOnly));
            Assert.True(all.AltoCell.Plain!.IsReadOnly); // «Todos» would write over the level a variable gives
            Assert.False(all.FrenteCell.Plain!.IsReadOnly);
            Assert.Equal((false, false), (all.Parrilla.IsEnabled, Row(drawing, 1).Parrilla.IsEnabled));
        }

        // ------------------------------------------------------------------ the view, with real WPF and no window

        private sealed class BindingErrors : TraceListener
        {
            public List<string> Messages { get; } = new();

            public override void Write(string? message)
            {
            }

            public override void WriteLine(string? message)
            {
                if (message != null) Messages.Add(message);
            }
        }

        private static void WithBindingErrors(Action body)
        {
            var errors = new BindingErrors();
            PresentationTraceSources.Refresh();
            var source = PresentationTraceSources.DataBindingSource;
            var level = source.Switch.Level;
            source.Listeners.Add(errors);
            source.Switch.Level = SourceLevels.Error;
            try
            {
                body();
            }
            finally
            {
                source.Listeners.Remove(errors);
                source.Switch.Level = level;
            }

            Assert.Empty(errors.Messages);
        }

        private static void Lay(FrameworkElement view)
        {
            view.Measure(new Size(1400, 2000));
            view.Arrange(new Rect(0, 0, 1400, 2000));
            view.UpdateLayout();
        }

        // Shown on the page: it and every element above it are visible (IsVisible needs a window).
        private static bool Shown(DependencyObject element)
        {
            for (var current = element; current != null; current = VisualTreeHelper.GetParent(current))
                if (current is UIElement ui && ui.Visibility != Visibility.Visible) return false;
            return true;
        }

        private static IEnumerable<T> Descendants<T>(DependencyObject root) where T : DependencyObject
        {
            for (var i = 0; i < VisualTreeHelper.GetChildrenCount(root); i++)
            {
                var child = VisualTreeHelper.GetChild(root, i);
                if (child is T match) yield return match;
                foreach (var nested in Descendants<T>(child)) yield return nested;
            }
        }

        private static IReadOnlyList<string> ShownTexts(DependencyObject root)
            => Descendants<TextBlock>(root).Where(Shown).Select(t => t.Text).Where(t => !string.IsNullOrEmpty(t)).ToList();

        [Fact]
        public void TheTableIsDrawnWithNoBindingError_AndSaysUnderARowWhatGovernsItsCells()
        {
            StaTestRunner.Run(() => WithBindingErrors(() =>
            {
                var drawing = OpenFrente();
                var view = new TemplatesPageView(drawing.Page);
                Lay(view);

                Assert.True(Shown(view.SystemAllLevelsRow));
                Assert.Contains("Todos", ShownTexts(view.SystemAllLevelsRow));
                Assert.Equal(3, view.SystemLevelList.Items.Count);
                Assert.True(Shown(view.SystemLevelsField) && Shown(view.SystemFloorRiseField));
                Assert.Null(view.FindName("SystemLinksCard"));
                Assert.Equal(5, Descendants<ComboBox>(view.SystemAllLevelsRow).Count(Shown));
                Assert.Equal(5, Descendants<SelectiveLinkedFieldControl>(view.SystemAllLevelsRow).Count(Shown)); // Frente, Alto, Tarimas, Largo, Claro
                Assert.DoesNotContain("varía", ShownTexts(view.SystemAllLevelsRow));

                // «=» in a box of a level: the line under its row says the formula and its value; «Todos» says «varía».
                Enter(Field(drawing, "height", level: 1), "=ALTO + 9");
                Lay(view);
                var levels = ShownTexts(view.SystemLevelList);
                Assert.Contains("=ALTO + 9", levels);
                Assert.Contains(levels, text => text.StartsWith("En vigor: 59", StringComparison.Ordinal));
                Assert.Contains("varía", ShownTexts(view.SystemAllLevelsRow));
                Assert.Contains(Descendants<Button>(view.SystemLevelList).Where(Shown), button => Equals(button.Content, "Desvincular"));

                // The same in «Todos»: the levels are gray and leave it to the line of «Todos».
                Enter(Field(drawing, "height"), "=ALTO + 5");
                Lay(view);
                Assert.Contains("=ALTO + 5", ShownTexts(view.SystemAllLevelsRow));
                Assert.DoesNotContain("=ALTO + 5", ShownTexts(view.SystemLevelList));
                Assert.DoesNotContain("varía", ShownTexts(view.SystemAllLevelsRow));

                // «Variable…» of a list shows its field under the row.
                drawing.Systems.AllLevelsRow!.Beam.SelectedValue = ListVariable.Value;
                Lay(view);
                Assert.Equal(6, Descendants<SelectiveLinkedFieldControl>(view.SystemAllLevelsRow).Count(Shown));
            }));
        }

        // ------------------------------------------------------------------ the register: the one the section of before wrote, byte by byte

        // On main (bc4b0e80) the same scenarios were made in «Variables y fórmulas», with its level, and the register and the racks a save wrote are
        // in the file of Golden: the table of the Lote 24 writes the same bytes.
        private static void Golden(Drawing drawing, string key, int? level, string text) => Enter(Field(drawing, key, level), text);

        private static string GoldenPath([CallerFilePath] string here = "")
            => Path.Combine(Path.GetDirectoryName(here)!, "Golden", "I-74-L24-registro-de-main-bc4b0e80.txt");

        [Fact]
        public void TheTableWritesTheRegisterAndTheRacksTheSectionOfBeforeWrote_ByteByByte()
        {
            var before = File.ReadAllLines(GoldenPath());
            var now = GoldenScenarios();
            Assert.Equal(before.Length, now.Count);
            for (var i = 0; i < before.Length; i++) Assert.Equal(before[i], now[i]);
        }

        private static TemplateRackSource RackOf(string id, string name, DrawingSystemTemplate template)
        {
            var draft = new SelectiveDraftEditor(Catalog);
            Assert.True(draft.LoadFrom(Structure(), null, "A"), draft.LastError);
            var edit = draft.UseFrenteTemplate(new[] { 0 }, template);
            Assert.False(edit.Refused, edit.Error);
            Assert.True(draft.Recompose(), draft.LastError);
            return new TemplateRackSource(id, name, new SelectivePalletDesignStore().Serialize(SelectivePalletDesignDocument.From(draft.Design, id, name)));
        }

        private static IReadOnlyList<string> GoldenScenarios()
        {
            var lines = new List<string>();
            void Saved(Drawing drawing)
            {
                drawing.Systems.AskUpdate();
                if (drawing.Systems.IsAskingUpdate) drawing.Systems.Confirm(); // a rack uses it
                Assert.True(!drawing.Page.IsDirty && drawing.Page.Message.Contains("guardada"), drawing.Page.Message + " | " + drawing.Systems.UpdateBlockedText);
                lines.Add(drawing.LastJson);
                lines.AddRange(drawing.LastRacks);
            }

            // 1. A frente with a rack: «Todos» (the section of before with «Todos los niveles») and one level.
            var one = new Drawing(Register(), Frente(), RackOf("SEL-1", "Selectivo A", Frente()));
            one.Page.OpenSystem(FrenteId);
            Golden(one, "height", null, "=ALTO + 5");
            Golden(one, "parrilla", null, "=SI");
            Golden(one, "beam", null, "=LARGUERO");
            Golden(one, "floorBeam", null, "=SI");
            Golden(one, "floorBeamRise", null, "=ALTO / 10");
            Golden(one, "front", 1, "=ALTO - 8");
            Row(one, 2).Count = "3";
            Saved(one);

            // 2. The levels follow NIVELES; a tope of one level; a box by hand; a length for all.
            var two = new Drawing(Register(niveles: 4.0), Frente());
            two.Page.OpenSystem(FrenteId);
            Golden(two, "levels", null, "=NIVELES");
            Golden(two, "tope", 1, "=SI");
            Row(two, 0).Alto = "48";
            Golden(two, "length", null, "=ALTO * 2");
            Saved(two);

            // 3. A level template.
            var nivel = Frente(1);
            (nivel.Id, nivel.Name, nivel.Kind, nivel.FloorBeam) = ("n-1", "Nivel", DrawingSystemTemplateKind.Nivel, false);
            var three = new Drawing(Register(), nivel);
            three.Page.OpenSystem("n-1");
            Golden(three, "height", null, "=ALTO + 1");
            Golden(three, "tope", null, "=SI");
            Row(three, 0).Count = "4";
            Saved(three);

            // 4. A frente without larguero a piso: the parrilla of all its levels, also N1, which rests on the floor; a larguero and a tope by hand.
            var floor = Frente();
            floor.FloorBeam = false;
            var four = new Drawing(Register(), floor);
            four.Page.OpenSystem(FrenteId);
            Golden(four, "parrilla", null, "=SI");
            Row(four, 1).Beam.SelectedValue = Beam(2).ToUpperInvariant();
            Row(four, 2).Tope.SelectedValue = "SIN";
            Saved(four);

            // 5. Without the variables of the drawing: the boxes and the lists of always.
            var five = new Drawing(ProjectVariablesReadResult.Unreadable("El registro de variables está dañado."), Frente());
            five.Page.OpenSystem(FrenteId);
            Row(five, 0).Alto = "47";
            Row(five, 2).Count = "1";
            Row(five, 1).Parrilla.SelectedValue = "CON";
            Saved(five);
            return lines;
        }

        // ------------------------------------------------------------------ the cabecera templates

        [Fact]
        public void ACabeceraTemplateIsLinkedInItsEditor_WithTheFieldsTheTemplateGives()
        {
            var drawing = new Drawing(Register(alto: 200.0), Reinforced());
            drawing.Page.Open(ReinforcedId);
            drawing.Page.Modify();
            var editor = drawing.Page.Cabecera!;
            var keys = editor.Essentials.OfType<SelectiveElementFieldItem>().Select(f => f.Key).ToList();
            Assert.Contains("alto", keys);
            Assert.DoesNotContain("depth", keys); // each rack puts its own
            Assert.DoesNotContain("peralte", keys);

            var height = editor.Essentials.OfType<SelectiveElementFieldItem>().Single(f => f.Key == "alto").Linked;
            Enter(height, "=ALTO + 4");
            Assert.Equal((string.Empty, 204.0), (height.Error, editor.Editor.Height));
            editor.Apply();

            Assert.Null(drawing.Page.Cabecera);
            Assert.True(drawing.Page.HasLinks);
            Assert.Equal("=ALTO + 4", Assert.Single(drawing.Page.LinkFacts).Value);
            Assert.Contains("204 in", drawing.Page.FixedHeightLabel);
            drawing.Page.AskUpdate();
            Assert.Equal(CabeceraLinkedProperties.Height.Value, Links(drawing, ReinforcedId));
            Assert.False(drawing.Page.IsDirty);

            // Open again: the same field, linked; the copy of the racks has no links.
            drawing.Page.Modify();
            Assert.Equal("=ALTO + 4", drawing.Page.Cabecera!.Essentials.OfType<SelectiveElementFieldItem>().Single(f => f.Key == "alto").Linked.Text);
            Assert.False(drawing.Page.Cabecera.IsDirty);
            Assert.All(drawing.Register.Cabeceras, template => Assert.Empty(template.Cabecera.ValueLinks));
            drawing.Page.Cabecera.Back();

            // With the height of each post there is no height to govern.
            drawing.Page.IsEachPostHeight = true;
            Assert.False(drawing.Page.HasLinks);
            Assert.Contains("deja de seguir su variable", drawing.Page.Message);

            // And its editor says why the height takes none (smoke of this lot: it only said «un número mayor que cero»).
            drawing.Page.Modify();
            var alto = drawing.Page.Cabecera!.Essentials.OfType<DynamicFieldItem>().Single(f => f.Key == "alto");
            Assert.Contains("elige en la plantilla «El mismo en todos los postes»", alto.Hint);
            Write(alto, "=ALTO");
            Assert.Equal(alto.Hint, alto.Error);
        }

        [Fact]
        public void AnOpenTemplateTakesTheValueOfNow_AndSaysTheOnesThatGiveNone()
        {
            var drawing = new Drawing(Register(alto: 200.0), Reinforced());
            drawing.Page.Open(ReinforcedId);
            drawing.Page.Modify();
            Enter(drawing.Page.Cabecera!.Essentials.OfType<SelectiveElementFieldItem>().Single(f => f.Key == "alto").Linked, "=ALTO + 4");
            drawing.Page.Cabecera.Apply();
            drawing.Page.AskUpdate();

            drawing.Variables = Register(alto: 210.0);
            drawing.Read();
            Assert.Contains("dan otros valores a «Alto»", drawing.Page.LinksNotice);
            drawing.Page.Modify();
            Assert.Equal(214.0, drawing.Page.Cabecera!.Editor.Height);
            Assert.True(drawing.Page.Cabecera.IsDirty);
            drawing.Page.Cabecera.Apply();
            Assert.Empty(drawing.Page.LinksNotice);
            drawing.Page.AskUpdate();
            Assert.Equal(214.0, Assert.Single(drawing.Register.Cabeceras).Cabecera.Height);
        }

        // ------------------------------------------------------------------ the page «Variables»

        // A drawing whose frente template follows ALTO, with two racks: one has it as it is, and the other had it before.
        private static Drawing Followed(string formula = "=ALTO")
        {
            var linked = new Drawing(Register(), Frente());
            linked.Page.OpenSystem(FrenteId);
            Enter(Field(linked, "height"), formula);
            linked.Systems.AskUpdate();
            Assert.False(linked.Page.IsDirty, linked.Page.Message);

            TemplateRackSource Rack(string id, string name, DrawingSystemTemplate template)
            {
                var draft = new SelectiveDraftEditor(Catalog);
                Assert.True(draft.LoadFrom(Structure(), null, "A"), draft.LastError);
                var edit = draft.UseFrenteTemplate(new[] { 0 }, template);
                Assert.False(edit.Refused, edit.Error);
                Assert.True(draft.Recompose(), draft.LastError);
                return new TemplateRackSource(id, name, new SelectivePalletDesignStore().Serialize(SelectivePalletDesignDocument.From(draft.Design, id, name)));
            }

            var old = Frente();
            old.Levels[0].PalletCount = 1;
            return new Drawing(Register(), Rack("SEL-1", "Selectivo A", Assert.Single(linked.Register.Systems)), Rack("SEL-2", "Selectivo B", old)) { Register = linked.Register };
        }

        private static VariableRowItem Pick(VariablesPageViewModel page, string name)
        {
            var row = page.Rows.Single(r => r.Name == name);
            page.Select(row);
            return row;
        }

        private static void Define(VariablesPageViewModel page, string definition)
        {
            page.InspectorDefinition = definition;
            page.CommitInspectorDefinition();
        }

        [Fact]
        public void Variables_ATemplateIsListedWithItsFieldsAndItsRacks_AndOpensInItsPage()
        {
            var drawing = Followed("=ALTO + 5");
            var page = drawing.VariablesPage();
            var row = Pick(page, "ALTO");

            var item = Assert.Single(page.Consumers);
            Assert.Equal("Plantilla «Tres niveles» · Alto de tarima (3 niveles) (en una fórmula) · en Selectivo A y Selectivo B", item.Text);
            Assert.Equal("2", row.RacksText);
            Assert.Equal("Racks y plantillas que la usan", page.ConsumersTitle);
            string? opened = null;
            page.OpenTemplateRequested += id => opened = id;
            page.OpenConsumer(item);
            Assert.Equal(FrenteId, opened);

            Pick(page, "SI");
            Assert.Empty(page.Consumers);
            Assert.Equal("Racks que la usan", page.ConsumersTitle);
        }

        [Fact]
        public void Variables_ADraftSaysTheTemplatesAndTheRacksItReaches_AndWaitsForTheirDrafts()
        {
            var asked = new List<string>();
            var page = Followed().VariablesPage(racks =>
            {
                asked = racks.ToList();
                return racks.Select(rack => (rack, "Selectivo A")).ToList();
            });
            Pick(page, "ALTO");
            Define(page, "60");

            // Only the rack that has the template as the drawing has it.
            Assert.Equal(new[] { "SEL-1" }, page.RedrawnRackIds);
            Assert.Equal(new[] { "SEL-1" }, asked);
            Assert.StartsWith("La plantilla «Tres niveles» toma los valores nuevos. Se redibujan todas las vistas de ", page.RedrawText);
            Assert.StartsWith("Usa una plantilla que sigue una variable", Assert.Single(page.Conflicts).Text);
            Assert.False(page.CanUpdate);

            Define(page, "50"); // as it was
            Assert.Empty(page.RedrawnRackIds);
            Assert.Equal("No se redibuja ningún rack.", page.RedrawText);
        }

        [Fact]
        public void Variables_AValueATemplateDoesNotTakeIsSaidBeforeWriting()
        {
            var page = Followed("=ALTO - 20").VariablesPage();
            Pick(page, "ALTO");
            Define(page, "10");

            Assert.False(page.CanUpdate);
            Assert.StartsWith("La plantilla «Tres niveles» sigue esas variables. ", page.UpdateBlockedText);
            page.Check();
            Assert.Contains("La plantilla «Tres niveles»", page.Message);
            Assert.Empty(page.RedrawnRackIds);
        }

        [Fact]
        public void Variables_AVariableATemplateFollowsIsUnlinkedAndDeleted_AndOneInAFormulaIsNot()
        {
            var page = Followed().VariablesPage();
            Pick(page, "ALTO");
            Assert.Equal((false, true, true), (page.CanDelete, page.ShowUnlink, page.CanUnlink));
            Assert.Equal("La usa la plantilla «Tres niveles», así que «Eliminar» no se ofrece. «Desvincular todos y eliminar…» la desvincula conservando su valor.", page.DeleteWhy);
            page.AskUnlink();
            Assert.StartsWith("La plantilla que la usa deja de seguirla y conserva su valor de ahora, 50 in: la plantilla «Tres niveles» (alto de tarima", page.UnlinkText);
            page.ConfirmUnlink();
            Assert.True(page.CanUpdate, page.UpdateBlockedText);
            Assert.Contains("la plantilla «Tres niveles» deja de seguirla y conserva 50 in", Assert.Single(page.Changes));
            Assert.Empty(page.RedrawnRackIds); // the numbers stay

            page = Followed("=ALTO + 5").VariablesPage();
            Pick(page, "ALTO");
            Assert.False(page.CanDelete || page.CanUnlink);
            Assert.StartsWith("La usa la plantilla «Tres niveles» (alto de tarima", page.DeleteWhy);
            Assert.Contains("dentro de una fórmula, así que no se puede eliminar: cambia antes esa fórmula en «Plantillas»", page.DeleteWhy);
        }

        [Fact]
        public void ANewTemplateSaysTheClearsOfItsPanels()
        {
            var drawing = new Drawing(Register());
            drawing.Page.AskNew();
            drawing.Page.QuestionName = "Nueva";
            drawing.Page.Confirm();

            var clears = drawing.Page.Facts.Single(fact => fact.Label == "Claros").Value;
            Assert.DoesNotContain("de 0 in", clears);
            Assert.Matches(@"^\d+ de \d", clears);
        }
    }
}
