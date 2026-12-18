#nullable enable
using System;
using System.Collections.Generic;
using System.Linq;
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
    /// of the commands. The page alone, with no window.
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
                Page.EndWriting(new TemplatesDoorWritten(1, plan.CanWrite, plan.CanWrite ? plan.DoneText : plan.Reason));
                Read();
            }
        }

        private static SelectiveLinkedFieldItem Field(Drawing drawing, string key)
            => Assert.Single(drawing.Systems.FrenteLinkFields.Concat(drawing.Systems.LevelLinkFields).OfType<SelectiveElementFieldItem>(), field => field.Key == key).Linked;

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
        public void TheSectionHasEveryFieldOfTheTemplate_AndALevelTemplateHasTheOnesOfItsLevel()
        {
            var drawing = OpenFrente();
            Assert.True(drawing.Systems.OffersLinks);
            Assert.Equal(new[] { "levels", "floorBeam", "floorBeamRise" }, drawing.Systems.FrenteLinkFields.Cast<SelectiveElementFieldItem>().Select(f => f.Key));
            Assert.Equal(new[] { "front", "height", "count", "beam", "backBeam", "peralte", "length", "clear", "parrilla", "tope" },
                drawing.Systems.LevelLinkFields.Cast<SelectiveElementFieldItem>().Select(f => f.Key));
            Assert.Equal(SystemTemplateLinkedProperties.OfFrente.Count + SystemTemplateLinkedProperties.OfLevels.Count,
                drawing.Systems.FrenteLinkFields.Count + drawing.Systems.LevelLinkFields.Count); // no field of the template is without its variable
            Assert.Equal(new[] { "Todos los niveles", "N3", "N2", "N1" }, drawing.Systems.LinkLevel.Options.Select(o => o.Label));
            Assert.Equal(("3", "50", "42"), (Field(drawing, "levels").Text, Field(drawing, "height").Text, Field(drawing, "front").Text));
            Assert.False(drawing.Page.IsDirty);

            var nivel = Frente(1);
            (nivel.Id, nivel.Name, nivel.Kind, nivel.FloorBeam) = ("n-1", "Nivel", DrawingSystemTemplateKind.Nivel, false);
            var level = new Drawing(Register(), nivel);
            level.Page.OpenSystem("n-1");
            Assert.Empty(level.Systems.FrenteLinkFields);
            Assert.Equal(10, level.Systems.LevelLinkFields.Count);
            Assert.False(level.Systems.HasLinkLevels);
        }

        [Fact]
        public void AVariableForEveryLevel_IsSavedWithTheTemplate_AndTheTableIsReadOnlyThere()
        {
            var drawing = OpenFrente();
            var fields = drawing.Systems.LevelLinkFields;

            Enter(Field(drawing, "height"), "=ALTO + 5");

            Assert.Same(fields, drawing.Systems.LevelLinkFields); // the box that is being written is never replaced
            Assert.Equal(new[] { "55", "55", "55" }, drawing.Systems.LevelRows.Select(row => row.Alto));
            Assert.All(drawing.Systems.LevelRows, row => Assert.Equal((false, true), (row.CanEditAlto, row.CanEditFrente)));
            Assert.Equal("Con variable: alto de tarima. Se cambia en «Variables y fórmulas».", Row(drawing, 0).GovernedText);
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
        public void OneLevelHasItsOwnVariable_AndTheOthersStayByHand()
        {
            var drawing = OpenFrente();
            drawing.Systems.LinkLevel.SelectedValue = "1";
            Enter(Field(drawing, "height"), "=ALTO + 9");

            Assert.Equal(("50", "59", "50"), (Row(drawing, 0).Alto, Row(drawing, 1).Alto, Row(drawing, 2).Alto));
            Assert.Equal((true, false), (Row(drawing, 0).CanEditAlto, Row(drawing, 1).CanEditAlto));
            Row(drawing, 0).Alto = "48";
            Assert.Equal("48", Row(drawing, 0).Alto);

            drawing.Systems.LinkLevel.SelectedValue = "TODOS";
            Assert.StartsWith("Varía", Field(drawing, "height").SourceText);

            // The level goes, and its variable with it; the ones above keep theirs.
            drawing.Systems.LinkLevel.SelectedValue = "2";
            Enter(Field(drawing, "front"), "=ALTO - 8");
            drawing.Systems.RemoveLevel(1);
            Assert.Equal(new[] { "template.level.palletFront@2" }, drawing.Page.Systems.LevelRows.Where(row => row.GovernedText.Length > 0)
                .Select(row => "template.level.palletFront@" + (row.Index + 1)));
            Assert.Equal(2, drawing.Systems.LevelRows.Count);
        }

        [Fact]
        public void TheListsAndTheYesNosFollowTheirVariables()
        {
            var drawing = OpenFrente();
            Enter(Field(drawing, "beam"), "=LARGUERO");
            Enter(Field(drawing, "parrilla"), "=SI");
            Enter(Field(drawing, "floorBeam"), "=SI");

            Assert.All(drawing.Systems.LevelRows, row =>
            {
                Assert.Equal((Beam(1).ToUpperInvariant(), false), (row.Beam.SelectedValue, row.Beam.IsEnabled));
                Assert.Equal(("CON", false), (row.Parrilla.SelectedValue, row.Parrilla.IsEnabled));
                Assert.True(row.Tope.IsEnabled);
            });
            Assert.False(drawing.Systems.CanEditFloorBeam);
            Assert.True(drawing.Systems.CanEditFloorBeamRise);
            Assert.Contains("larguero a piso", drawing.Systems.FrenteGovernedText);

            Field(drawing, "parrilla").Unlink();
            Assert.All(drawing.Systems.LevelRows, row => Assert.Equal(("CON", true), (row.Parrilla.SelectedValue, row.Parrilla.IsEnabled)));
        }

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
            Assert.All(drawing.Systems.LevelRows, row => Assert.Equal(("SIN", "48"), (row.Parrilla.SelectedValue, row.Alto)));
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
            Assert.Equal(("CON", "65"), (Row(drawing, 1).Parrilla.SelectedValue, Row(drawing, 1).Alto));
            Assert.Equal("=ALTO > 55", Field(drawing, "parrilla").Text);
        }

        [Fact]
        public void AConditionIsNotANumber_NorANumberACondition_AlsoInATemplate()
        {
            var drawing = OpenFrente();
            Assert.Equal("«ALTO > 55» da Sí o No, y aquí va un número: usa =SI(ALTO > 55, 1, 0).", Refused("height", "=ALTO > 55"));
            Assert.NotEmpty(Refused("parrilla", "=ALTO + 5"));
            Assert.NotEmpty(Refused("beam", "=ALTO > 55"));
            Assert.All(drawing.Systems.LevelRows, row => Assert.Equal(("50", "RACK"), (row.Alto, row.Parrilla.SelectedValue)));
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
            Assert.Equal(new[] { "Todos los niveles", "N2", "N1" }, drawing.Systems.LinkLevel.Options.Select(o => o.Label));
            Assert.False(drawing.Systems.CanAddLevel);
            Assert.All(drawing.Systems.LevelRows, row => Assert.False(row.CanRemove));
            Assert.Contains("niveles", drawing.Systems.FrenteGovernedText);
            drawing.Systems.AddLevel();
            Assert.Equal(2, drawing.Systems.LevelRows.Count);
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
        public void WithoutTheVariablesOfTheDrawingThePageIsTheOneOfAlways()
        {
            var drawing = OpenFrente(variables: ProjectVariablesReadResult.Unreadable("El registro de variables está dañado."));
            Assert.False(drawing.Systems.OffersLinks);
            Row(drawing, 0).Alto = "48";
            Assert.Equal("48", Row(drawing, 0).Alto);
            drawing.Systems.AskUpdate();
            Assert.Equal("Al día", drawing.Systems.State);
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
