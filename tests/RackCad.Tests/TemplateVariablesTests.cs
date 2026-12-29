using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json.Nodes;
using RackCad.Application.Catalogs;
using RackCad.Application.Persistence;
using RackCad.Application.ProjectVariables;
using RackCad.Application.RackFrames;
using RackCad.Application.Systems.Selective;
using RackCad.Application.VentanaRackCad;
using RackCad.Application.Workspace;
using RackCad.Domain.RackFrames;
using RackCad.Domain.Systems.Selective;
using Xunit;
using static RackCad.Tests.PostPeralteCommitFixture;

namespace RackCad.Tests
{
    /// <summary>
    /// I-74 Lote 21 (ADR-0066): the variables of the templates of the drawing. The template is plain numbers and its links are beside it in the
    /// register; a save puts what the variables give, and a change of a variable takes the template and every rack that uses it, or none.
    /// </summary>
    public class TemplateVariablesTests
    {
        private static RackCatalog Catalog => SelectiveTemplateFixtures.Catalog;

        private static readonly ProjectVariablesReadResult NoVariables = ProjectVariablesReadResult.Absent();

        private static readonly PropertyId PalletHeight = SystemTemplateLinkedProperties.PalletHeight;

        private static ProjectVariablesReadResult Lengths(double value, string name = "ALTO") => Read(G9ContractTestSupport.Literal(X, name, value));

        private static ProjectVariablesReadResult Read(params string[] variables) => ProjectVariablesReadResult.Readable(G9ContractTestSupport.Registry(variables));

        private static LinkedPropertyEditState To(string variable) => LinkedPropertyEditState.Reference(1.0, VariableId.Parse(variable));

        private static SelectiveCell Level()
        {
            var level = SelectiveSystemTemplates.CopyLevel(SelectiveTemplateFixtures.Bay().Levels[0]);
            level.Pallet.Alto = 50.0;
            return level;
        }

        private static DrawingSystemTemplate Frente(int levels = 3, string id = "f1", string name = "Tres niveles")
        {
            var template = new DrawingSystemTemplate { Id = id, Name = name, Kind = DrawingSystemTemplateKind.Frente, FloorBeam = false, FloorBeamRise = 4.0 };
            for (var i = 0; i < levels; i++) template.Levels.Add(Level());
            return template;
        }

        private static DrawingSystemTemplate Nivel(string id = "n1", string name = "Nivel base")
        {
            var template = new DrawingSystemTemplate { Id = id, Name = name, Kind = DrawingSystemTemplateKind.Nivel };
            template.Levels.Add(Level());
            return template;
        }

        private static DrawingCabeceraTemplate Cabecera(double height = 240.0, bool eachPost = false) => SelectiveTemplateFixtures.Template("t1", "Reforzada", height, eachPost);

        private static SystemTemplateDraftEditor Draft(DrawingSystemTemplate template, TemplateLinks links = null) => new SystemTemplateDraftEditor(template, links, Catalog);

        /// <summary>What the page does: asks whether the field takes the link, and puts it.</summary>
        private static string Link(SystemTemplateDraftEditor draft, PropertyId property, string variable, double value)
            => draft.RefusalOf(new[] { property }, To(variable), value) ?? draft.Change(_ => draft.SetSource(new[] { property }, To(variable), value, "V"));

        // The links of a cabecera template, made as its editor makes them: in the recipe.
        private static TemplateLinks CabeceraLinks(PropertyId property, string variable, double value)
        {
            var draft = new CabeceraDraftEditor(CabeceraLinkedPropertyTests.Formed(), Catalog, HeaderTemplateLibrary.Shipped(), null);
            Assert.Null(draft.RefusalOf(new[] { property }, To(variable), value));
            var edit = draft.Change(() =>
            {
                draft.SetSource(new[] { property }, To(variable), value, "V");
                return CabeceraEdit.Done();
            });
            Assert.True(edit.Applied, edit.Error);
            return TemplateLinks.OfRecipe(draft.Snapshot());
        }

        private static DrawingTemplatesRegister Register(IEnumerable<DrawingCabeceraTemplate> cabeceras, IEnumerable<DrawingSystemTemplate> systems, params (string Id, TemplateLinks Links)[] links)
            => DrawingTemplatesRegister.Parse(DrawingTemplatesRegister.Empty.With(cabeceras, systems, links.ToDictionary(l => l.Id, l => l.Links)));

        private static DrawingTemplatesRegister Register(DrawingSystemTemplate template, TemplateLinks links)
            => Register(Array.Empty<DrawingCabeceraTemplate>(), new[] { template }, (template.Id, links));

        private static DrawingTemplatesRegister Register(DrawingCabeceraTemplate template, TemplateLinks links)
            => Register(new[] { template }, Array.Empty<DrawingSystemTemplate>(), (template.Id, links));

        private static TemplateRackSource Rack(string id, SelectivePalletDesign design)
            => new TemplateRackSource(id, id, new SelectivePalletDesignStore().Serialize(SelectivePalletDesignDocument.From(design, id, id)));

        // A rack whose second frente uses the frente template.
        private static SelectivePalletDesign Uses(DrawingSystemTemplate template)
        {
            var editor = new SelectiveDraftEditor(Catalog);
            Assert.True(editor.LoadFrom(SelectiveTemplateFixtures.Design(), null, "A"), editor.LastError);
            Assert.True(editor.Recompose(), editor.LastError);
            var edit = template.Kind == DrawingSystemTemplateKind.Frente ? editor.UseFrenteTemplate(new[] { 1 }, template) : editor.UseNivelTemplate(new[] { new SelectiveMatrixPosition(0, 0) }, template);
            Assert.False(edit.Refused, edit.Error);
            Assert.True(editor.Recompose(), editor.LastError);
            return editor.Design;
        }

        private static TemplatesFollowPlan Follow(DrawingTemplatesRegister register, ProjectVariablesReadResult before, ProjectVariablesReadResult after, params TemplateRackSource[] racks)
            => DrawingTemplatesRules.PlanFollow(register, racks, before, after, Catalog, 5, new SessionId(1));

        // ------------------------------------------------------------------ the fields

        [Fact]
        public void TheCatalogueHasWhatATemplateGives_AndEveryFieldHasItsName()
        {
            Assert.Equal(new[] { "template.frente.levels", "template.frente.floorBeam", "template.frente.floorBeamRise" }, SystemTemplateLinkedProperties.OfFrente.Select(p => p.Value));
            Assert.Equal(new[] { "palletFront", "palletHeight", "palletCount", "beam", "backBeam", "beamPeralte", "beamLength", "clear", "parrilla", "tope" },
                SystemTemplateLinkedProperties.OfLevels.Select(p => p.Value.Split('.').Last()));
            var rows = SystemTemplateLinkedProperties.Catalogue;
            Assert.All(rows, row => Assert.Equal(row.Text.Title, SelectiveLinkedPropertyLabels.Title(row.PropertyId)));
            Assert.Equal(rows.Count, rows.Select(row => row.Text.Order).Distinct().Count());
            Assert.True(rows.Min(row => row.Text.Order) > CabeceraLinkedProperties.Catalogue.Max(row => row.Text.Order));
            Assert.Equal("template.level.palletHeight@2", SystemTemplateLinkedProperties.At(PalletHeight, 1).Value);
            Assert.Contains("N2", SelectiveLinkedPropertyLabels.Title(SystemTemplateLinkedProperties.At(PalletHeight, 1)));
        }

        public static TheoryData<string, double, double> Numbers => new TheoryData<string, double, double>
        {
            { "template.frente.floorBeamRise", 6.0, 6.0 },
            { "template.level.palletFront@2", 44.0, 44.0 },
            { "template.level.palletHeight@2", 61.0, 61.0 },
            { "template.level.beamLength@2", 108.0, 108.0 },
            { "template.level.clear@2", 77.0, 77.0 },
        };

        [Theory]
        [MemberData(nameof(Numbers))]
        public void AVariableGivesTheFieldItsValue_AndItIsStable(string token, double value, double expected)
        {
            var property = PropertyId.Parse(token);
            var draft = Draft(Frente());
            Assert.Null(Link(draft, property, X, value));
            Assert.True(draft.Links.Has(property));

            var given = TemplateEffectiveDesign.Resolve(draft.Template, draft.Links, Lengths(value), Catalog);
            Assert.True(given.IsSuccess, given.Error);
            Assert.False(given.Changed);
            Assert.True(SystemTemplateLinkedProperties.TryGet(property, out var row));
            Assert.Equal(expected, row.Read(given.Design));

            var other = TemplateEffectiveDesign.Resolve(draft.Template, draft.Links, Lengths(value + 8.0), Catalog);
            Assert.Equal(expected + 8.0, row.Read(other.Design));
            Assert.Equal(new[] { property }, other.Moved);
        }

        [Fact]
        public void TheNumberOfLevelsIsPutFirst_AndALevelItTakesAwayGoesWithItsLink()
        {
            var draft = Draft(Frente());
            Assert.Null(Link(draft, SystemTemplateLinkedProperties.Levels, X, 3.0));
            Assert.Null(Link(draft, SystemTemplateLinkedProperties.At(PalletHeight, 2), Y, 60.0));

            ProjectVariablesReadResult With(double levels) => Read(LinkedNumberTests.NumberJson(X, "NIVELES", levels), G9ContractTestSupport.Literal(Y, "ALTO", 60.0));
            var five = TemplateEffectiveDesign.Resolve(draft.Template, draft.Links, With(5.0), Catalog);
            Assert.True(five.IsSuccess, five.Error);
            Assert.Equal(new[] { 50.0, 50.0, 60.0, 60.0, 60.0 }, five.Design.Levels.Select(level => level.Pallet.Alto)); // the ones on top are like the one there was

            // As in a rack: the link of the level that is gone goes with it, and the next change finds the template as it is.
            var fewer = Follow(Register(draft.Template, draft.Links), With(3.0), With(2.0), Rack("A", Uses(draft.Template)));
            Assert.True(fewer.CanWrite, fewer.Reason);
            Assert.Equal(2, fewer.Racks.Single().Selective.Design.Bays[1].Levels.Count);
            var stored = DrawingTemplatesRegister.Parse(fewer.RegisterJson);
            Assert.Equal(new[] { SystemTemplateLinkedProperties.Levels }, stored.LinksOf("f1").Properties);
            Assert.Equal(3, DrawingTemplatesRegister.Parse(Follow(stored, With(2.0), With(3.0)).RegisterJson).Systems.Single().Levels.Count);
        }

        [Fact]
        public void ASiNoGivesTheParrillaAndTheTope_AndCadaRackHasNoNumber()
        {
            var draft = Draft(Nivel());
            var parrilla = SystemTemplateLinkedProperties.At(SystemTemplateLinkedProperties.Parrilla, 0);
            Assert.Null(SelectiveSystemTemplates.SafetyAt(draft.Template, 0).Parrilla);
            Assert.Null(Link(draft, parrilla, X, VariableTypes.Yes));

            var yes = TemplateEffectiveDesign.Resolve(draft.Template, draft.Links, Read(LinkedYesNoTests.YesNoJson(X, "CON", true)), Catalog);
            var no = TemplateEffectiveDesign.Resolve(draft.Template, draft.Links, Read(LinkedYesNoTests.YesNoJson(X, "CON", false)), Catalog);
            Assert.True(yes.IsSuccess, yes.Error);
            Assert.Equal((true, false), (SelectiveSystemTemplates.SafetyAt(yes.Design, 0).Parrilla, SelectiveSystemTemplates.SafetyAt(no.Design, 0).Parrilla));
            Assert.Null(SelectiveSystemTemplates.SafetyAt(yes.Design, 0).Tope);
        }

        [Fact]
        public void RemovingALevelTakesItsLinksDown_AndAddingOneIsBornWithNumbers()
        {
            var draft = Draft(Frente());
            foreach (var (level, variable) in new[] { (0, X), (1, Y), (2, H) })
                Assert.Null(Link(draft, SystemTemplateLinkedProperties.At(PalletHeight, level), variable, 50.0 + level));

            Assert.Null(draft.Change(_ => draft.RemoveLevel(1)));

            Assert.Equal(new[] { 50.0, 52.0 }, draft.Template.Levels.Select(level => level.Pallet.Alto));
            Assert.Equal(new[] { X, H }, new[] { 0, 1 }.Select(level => draft.Links.PropertiesReading(VariableId.Parse(level == 0 ? X : H)).Single().Value == "template.level.palletHeight@" + (level + 1) ? (level == 0 ? X : H) : "?"));
            Assert.Empty(draft.Links.PropertiesReading(VariableId.Parse(Y)));

            Assert.Null(draft.Change(_ => draft.AddLevel()));
            Assert.Equal(52.0, draft.Template.Levels[2].Pallet.Alto);
            Assert.Equal(2, draft.Links.Properties.Count);
        }

        [Fact]
        public void ALinkedLargueroBringsItsPeralte_AsByHand()
        {
            var beams = Catalog.BeamProfiles.Where(beam => SelectiveChoiceOffers.Refusal(VariableType.ChoiceBeam, Catalog, default, ChoiceCodes.Of(VariableType.ChoiceBeam, beam.Id)) == null).ToList();
            var draft = Draft(Nivel());
            var now = draft.Template.Levels[0];
            var other = beams.First(beam => !string.Equals(beam.Id, now.BeamId, StringComparison.OrdinalIgnoreCase));
            var property = SystemTemplateLinkedProperties.At(SystemTemplateLinkedProperties.Beam, 0);
            Assert.Null(Link(draft, property, X, ChoiceCodes.Of(VariableType.ChoiceBeam, now.BeamId)));

            var given = TemplateEffectiveDesign.Resolve(draft.Template, draft.Links, Read(LinkedChoiceTests.ChoiceJson(X, "LARGUERO", VariableType.ChoiceBeam, other.Id)), Catalog);

            Assert.True(given.IsSuccess, given.Error);
            Assert.Equal(other.Id, given.Design.Levels[0].BeamId, ignoreCase: true);
            Assert.Null(SelectiveChoiceOffers.PeralteFor(Catalog, other.Id, given.Design.Levels[0].BeamPeralte)); // the catalogue admits it
        }

        // ------------------------------------------------------------------ the cabecera

        [Fact]
        public void TheHeightOfACabeceraTemplateFollowsItsVariable()
        {
            var links = CabeceraLinks(CabeceraLinkedProperties.Height, X, 132.0);
            var given = TemplateEffectiveDesign.Resolve(Cabecera(), links, Lengths(288.0), Catalog);

            Assert.True(given.IsSuccess, given.Error);
            Assert.Equal(288.0, given.Design.Cabecera.Height);
            Assert.Empty(given.Design.Cabecera.ValueLinks);
            Assert.True(given.Changed);
            Assert.False(TemplateEffectiveDesign.Resolve(given.Design, links, Lengths(288.0), Catalog).Changed);
        }

        [Fact]
        public void TheFieldsOfThePlaceAndTheHeightOfEachPostAreNotOfTheTemplate()
        {
            foreach (var property in CabeceraTemplateLinks.OfThePlace) Assert.False(CabeceraTemplateLinks.Takes(Cabecera(), property));
            var height = CabeceraLinks(CabeceraLinkedProperties.Height, X, 132.0);

            var refused = TemplateEffectiveDesign.Resolve(Cabecera(eachPost: true), height, Lengths(288.0), Catalog);

            Assert.False(refused.IsSuccess);
            Assert.Contains("alto de cada poste", refused.Error);
            Assert.True(CabeceraTemplateLinks.For(true, height).IsEmpty);
            Assert.Same(height, CabeceraTemplateLinks.For(false, height));
        }

        // ------------------------------------------------------------------ the register

        [Fact]
        public void Register_KeepsTheLinksBesideTheTemplates_AndDropsThoseOfATemplateThatIsGone()
        {
            var links = CabeceraLinks(CabeceraLinkedProperties.Height, X, 132.0);
            var register = Register(new[] { Cabecera(), SelectiveTemplateFixtures.Template("t2", "Otra") }, new[] { Frente() }, ("t1", links));

            Assert.True(register.IsReadable, register.Error);
            Assert.True(register.LinksOf("T1").SameAs(links));
            Assert.True(register.LinksOf("t2").IsEmpty);
            Assert.DoesNotContain("ValueLinks", register.Json);
            Assert.Contains("\"Vinculos\"", register.With(register.Cabeceras));
            Assert.DoesNotContain("\"Vinculos\"", register.With(register.Cabeceras.Skip(1)));
            Assert.DoesNotContain("\"Vinculos\"", DrawingTemplatesRegister.Empty.With(new[] { Cabecera() }, new[] { Frente() })); // bytes as before
        }

        [Fact]
        public void Register_ALinkOfALaterBuildIsKeptAsItIs_AndSaysItGivesNoValue()
        {
            var json = Register(Cabecera(), CabeceraLinks(CabeceraLinkedProperties.Height, X, 132.0)).Json.Replace("projectVariable", "otraCosa");

            var register = DrawingTemplatesRegister.Parse(json);

            Assert.True(register.IsReadable, register.Error);
            Assert.Equal(json, register.With(register.Cabeceras));
            Assert.Contains("no dan un valor", DrawingTemplatesRules.Read(register, Array.Empty<TemplateRackSource>(), Lengths(240.0), Catalog).Find("t1").LinksNotice);
            Assert.False(Save(register, Lengths(240.0), Cabecera(), null, null).CanWrite);
            Assert.Equal(TemplatesFollowPlan.Nothing, Follow(register, Lengths(240.0), Lengths(250.0)));
        }

        [Fact]
        public void Register_AFormulaItCannotReadIsNeverWrittenOver()
        {
            var json = Register(Cabecera(), CabeceraLinks(CabeceraLinkedProperties.Height, X, 132.0)).Json
                .Replace("\"Kind\":\"projectVariable\"", "\"Kind\":\"expression\",\"Expression\":{\"Kind\":\"quienSabe\"}");

            Assert.False(DrawingTemplatesRegister.Parse(json).IsReadable);
        }

        // ------------------------------------------------------------------ the save

        private static TemplatesWritePlan Save(DrawingTemplatesRegister register, ProjectVariablesReadResult variables, DrawingCabeceraTemplate template, DrawingSystemTemplate system,
            TemplateLinks links, params TemplateRackSource[] racks)
            => DrawingTemplatesRules.PlanWrite(register, racks, variables, Catalog, new TemplatesDoorWrite(7, new SessionId(1),
                DrawingTemplatesRules.Read(register, racks, variables, Catalog).Fingerprint, template, SystemTemplate: system) { Links = links });

        [Fact]
        public void Save_WritesTheLinksAndTheRacksTakeTheNumbers()
        {
            var template = Frente();
            var draft = Draft(template);
            Assert.Null(Link(draft, SystemTemplateLinkedProperties.At(PalletHeight, 0), X, 64.0));

            var plan = Save(Register(template, TemplateLinks.None), Lengths(64.0), null, draft.Template, draft.Links, Rack("A", Uses(template)));

            Assert.True(plan.CanWrite, plan.Reason);
            Assert.Equal(64.0, Assert.Single(plan.Racks).Selective.Design.Bays[1].Levels[0].Pallet.Alto);
            var stored = DrawingTemplatesRegister.Parse(plan.RegisterJson);
            Assert.True(stored.LinksOf("f1").SameAs(draft.Links));
            Assert.Equal(64.0, stored.Systems.Single().Levels[0].Pallet.Alto);
        }

        [Fact]
        public void Save_WhatTheVariablesNoLongerGiveIsRefused()
        {
            var links = CabeceraLinks(CabeceraLinkedProperties.Height, X, 132.0);
            var stale = Save(Register(Cabecera(), links), Lengths(288.0), Cabecera(), null, links);
            var gone = Save(Register(Cabecera(), links), NoVariables, Cabecera(), null, links);

            Assert.Contains("otros valores", stale.Reason);
            Assert.False(gone.CanWrite);
            Assert.Contains("No se escribió nada", gone.Reason);
            Assert.NotNull(DrawingTemplatesRules.Read(Register(Cabecera(), links), Array.Empty<TemplateRackSource>(), Lengths(288.0), Catalog).Find("t1").LinksNotice);
            Assert.Null(DrawingTemplatesRules.Read(Register(Cabecera(), links), Array.Empty<TemplateRackSource>(), Lengths(240.0), Catalog).Find("t1").LinksNotice);
        }

        [Fact]
        public void Save_WithoutSayingTheLinksKeepsTheOnesOfTheDrawing()
        {
            var links = CabeceraLinks(CabeceraLinkedProperties.Height, X, 132.0);
            var renamed = Cabecera();
            renamed.Name = "Otro nombre";

            var plan = Save(Register(Cabecera(), links), Lengths(240.0), renamed, null, null);

            Assert.True(plan.CanWrite, plan.Reason);
            Assert.True(DrawingTemplatesRegister.Parse(plan.RegisterJson).LinksOf("t1").SameAs(links));
        }

        // ------------------------------------------------------------------ the change of a variable

        private static TemplateLinks FrenteLinks(DrawingSystemTemplate template, double value = 50.0)
        {
            var draft = Draft(template);
            Assert.Null(Link(draft, SystemTemplateLinkedProperties.At(PalletHeight, 0), X, value));
            return draft.Links;
        }

        [Fact]
        public void Follow_TheTemplateAndEveryRackThatHadIt_AndNobodyElse()
        {
            var template = Frente();
            var other = Frente();
            other.Levels[0].Pallet.Alto = 44.0; // another version of it: it stays as it is
            var racks = new[] { Rack("A", Uses(template)), Rack("B", Uses(other)), Rack("C", SelectiveTemplateFixtures.Design()) };
            var register = Register(template, FrenteLinks(template));

            var plan = Follow(register, Lengths(50.0), Lengths(62.0), racks);

            Assert.True(plan.CanWrite, plan.Reason);
            Assert.Equal(new[] { "A" }, plan.RackIds);
            Assert.Equal(62.0, plan.Racks[0].Selective.Design.Bays[1].Levels[0].Pallet.Alto);
            Assert.Equal("f1", plan.Racks[0].Selective.Design.Bays[1].FrenteTemplateId); // still on the template
            Assert.Equal(62.0, DrawingTemplatesRegister.Parse(plan.RegisterJson).Systems.Single().Levels[0].Pallet.Alto);
            Assert.Contains("«Tres niveles» tiene ya los valores nuevos", plan.DoneText);
            Assert.Equal(new[] { "Tres niveles" }, VariablesDoorRules.AnswerForWrite(3, true, plan.RackIds, 1, false, null, templates: plan).Templates); // the page names them
            Assert.Empty(VariablesDoorRules.AnswerForWrite(3, false, plan.RackIds, 0, true, null, templates: plan).Templates);
            var (reason, follows, ids, _) = DrawingTemplatesRules.FollowedRacks(register, racks, Lengths(50.0), Lengths(62.0), Catalog);
            Assert.Null(reason);
            Assert.True(follows);
            Assert.Equal(new[] { "A" }, ids);
        }

        [Fact]
        public void Follow_OneRackWithTwoTemplatesIsWrittenOnce()
        {
            var (frente, nivel) = (Frente(), Nivel());
            var editor = new SelectiveDraftEditor(Catalog);
            Assert.True(editor.LoadFrom(Uses(frente), null, "A"), editor.LastError);
            Assert.True(editor.Recompose(), editor.LastError);
            Assert.False(editor.UseNivelTemplate(new[] { new SelectiveMatrixPosition(0, 0) }, nivel).Refused);
            Assert.True(editor.Recompose(), editor.LastError);
            Assert.False(editor.UseTemplate(new[] { new SelectiveHeaderAddress(0, 0) }, Cabecera()).Refused);
            Assert.True(editor.Recompose(), editor.LastError);
            var register = Register(new[] { Cabecera() }, new[] { frente, nivel }, ("f1", FrenteLinks(frente)), ("n1", FrenteLinks(nivel)),
                ("t1", CabeceraLinks(CabeceraLinkedProperties.Height, Y, 132.0)));
            ProjectVariablesReadResult With(double alto, double post) => Read(G9ContractTestSupport.Literal(X, "ALTO", alto), G9ContractTestSupport.Literal(Y, "POSTE", post));

            var plan = Follow(register, With(50.0, 240.0), With(62.0, 288.0), Rack("A", editor.Design));

            Assert.True(plan.CanWrite, plan.Reason);
            var design = Assert.Single(plan.Racks).Selective.Design;
            Assert.Equal((62.0, 62.0), (design.Bays[1].Levels[0].Pallet.Alto, design.Bays[0].Levels[0].Pallet.Alto));
            Assert.Equal(288.0, design.CabeceraTemplates.Single().Cabecera.Height);
            Assert.Equal(3, plan.Templates.Count);
        }

        [Fact]
        public void Follow_AVariableThatIsNotOfTheTemplateChangesNothing()
        {
            var template = Frente();
            ProjectVariablesReadResult With(double other) => Read(G9ContractTestSupport.Literal(X, "ALTO", 50.0), G9ContractTestSupport.Literal(Y, "OTRA", other));

            Assert.Equal(TemplatesFollowPlan.Nothing, Follow(Register(template, FrenteLinks(template)), With(1.0), With(2.0), Rack("A", Uses(template))));
        }

        [Fact]
        public void Follow_ARackThatCannotTakeItStopsItAll()
        {
            var register = Register(Cabecera(), CabeceraLinks(CabeceraLinkedProperties.Height, X, 132.0));
            var racks = new[] { Rack("A", SelectiveTemplateFixtures.With(Cabecera())) };

            var plan = Follow(register, Lengths(240.0), Lengths(90.0), racks);

            Assert.False(plan.CanWrite);
            Assert.Contains("«A»", plan.Reason);
            Assert.Null(plan.RegisterJson);
        }

        [Fact]
        public void Follow_ATemplateLeftWithoutAValueStopsTheChange_ButOneThatHadNoneDoesNot()
        {
            var template = Frente();
            var register = Register(template, FrenteLinks(template));
            var bad = Read(LinkedChoiceTests.ChoiceJson(X, "ALTO", VariableType.ChoicePost, "A"));

            Assert.Contains("«Tres niveles»", Follow(register, Lengths(50.0), bad).Reason);
            Assert.Equal(TemplatesFollowPlan.Nothing, Follow(register, bad, bad));
        }

        // Review of the Lotes 21 and 22, D1: with templates nobody can read, a variable was deleted or changed and nothing was said.
        [Fact]
        public void Follow_WithTemplatesThatCannotBeRead_NothingIsDeletedAndAChangeSaysIt()
        {
            var damaged = DrawingTemplatesRegister.Parse("{ no es un registro");
            Assert.False(damaged.IsReadable);

            Assert.Contains("Una plantilla puede seguir «ALTO»", Follow(damaged, Lengths(50.0), NoVariables).Reason);
            var (reason, follows, ids, notice) = DrawingTemplatesRules.FollowedRacks(damaged, Array.Empty<TemplateRackSource>(), Lengths(50.0), Lengths(60.0), Catalog);
            Assert.Equal((null, false, 0), (reason, follows, ids.Count));
            Assert.EndsWith("Si una plantilla sigue esa variable, no toma el valor nuevo.", notice);
            Assert.Equal(notice, DrawingTemplatesRules.Preview(damaged, null, Lengths(50.0), Lengths(60.0), Catalog).Notice);
            Assert.EndsWith("Cámbiala en la página «Variables» de la ventana RackCad. No se escribió nada.", DrawingTemplatesRules.LeftBehind(damaged, Lengths(50.0), Lengths(60.0), Catalog));

            // A name, or another variable, moves none.
            Assert.Equal(TemplatesPreview.Nothing, DrawingTemplatesRules.Preview(damaged, null, Lengths(50.0), Lengths(50.0, "ALTURA"), Catalog));
            Assert.Null(DrawingTemplatesRules.LeftBehind(damaged, NoVariables, Lengths(50.0), Catalog));
        }

        // H264: the same with one template that is not read, for the variables its links name; the others follow theirs.
        [Fact]
        public void Follow_OneThatIsNotReadKeepsItsLinksAndItsVariables()
        {
            var links = CabeceraLinks(CabeceraLinkedProperties.Height, X, 132.0);
            var node = JsonNode.Parse(Register(new[] { Cabecera() }, new[] { Frente() }, ("t1", links), ("f1", FrenteLinks(Frente()))).Json).AsObject();
            node["Cabeceras"][0].AsObject().Remove("Cabecera");
            var register = DrawingTemplatesRegister.Parse(node.ToJsonString());

            Assert.True(register.IsReadable, register.Error);
            Assert.True(JsonNode.DeepEquals(node["Vinculos"]["t1"], JsonNode.Parse(register.WithSystems(Array.Empty<DrawingSystemTemplate>()))["Vinculos"]["t1"]));

            var gone = Follow(register, Lengths(50.0), NoVariables);
            Assert.False(gone.CanWrite);
            Assert.Contains("Sigue «ALTO»", gone.Reason);

            var moved = Follow(register, Lengths(50.0), Lengths(60.0));
            Assert.True(moved.CanWrite, moved.Reason);
            var after = DrawingTemplatesRegister.Parse(moved.RegisterJson);
            Assert.Equal(60.0, after.Systems.Single().Levels[0].Pallet.Alto);
            Assert.Contains("«Reforzada»", after.Notice);
            Assert.EndsWith("Si sigue esa variable, no toma el valor nuevo.", DrawingTemplatesRules.Preview(register, null, Lengths(50.0), Lengths(60.0), Catalog).Notice);
        }

        // D2: one link that gives no value stops the whole template, and it was silent.
        [Fact]
        public void Follow_ATemplateWithABrokenLinkSaysItDoesNotTakeTheChange_AndLosesTheLinksOfADeletedVariable()
        {
            var template = Frente();
            var draft = Draft(template);
            Assert.Null(Link(draft, SystemTemplateLinkedProperties.At(PalletHeight, 0), X, 50.0));
            Assert.Null(Link(draft, SystemTemplateLinkedProperties.At(PalletHeight, 1), Y, 50.0)); // a variable the drawing has not
            var register = Register(template, draft.Links);

            var (reason, follows, _, notice) = DrawingTemplatesRules.FollowedRacks(register, Array.Empty<TemplateRackSource>(), Lengths(50.0), Lengths(60.0), Catalog);
            Assert.Equal((null, false), (reason, follows));
            Assert.StartsWith("La plantilla «Tres niveles» no toma los valores nuevos, porque otra de sus variables no da un valor: ", notice);
            Assert.Null(DrawingTemplatesRules.FollowedRacks(register, Array.Empty<TemplateRackSource>(), Lengths(50.0), Lengths(50.0), Catalog).Notice);

            var gone = Follow(register, Lengths(50.0), NoVariables);
            Assert.True(gone.CanWrite, gone.Reason);
            var stored = DrawingTemplatesRegister.Parse(gone.RegisterJson);
            Assert.Equal(new[] { "template.level.palletHeight@2" }, stored.LinksOf("f1").Properties.Select(property => property.Value));
            Assert.Equal(50.0, stored.Systems.Single().Levels[0].Pallet.Alto);
        }

        // D5: a build before this one takes a level away and leaves its link, that no field shows.
        [Fact]
        public void ALinkOfALevelTheTemplateHasNotGovernsNothing_AndGoesWithTheNextWrite()
        {
            var three = Frente();
            var draft = Draft(three);
            Assert.Null(Link(draft, SystemTemplateLinkedProperties.At(PalletHeight, 0), X, 50.0));
            Assert.Null(Link(draft, SystemTemplateLinkedProperties.At(PalletHeight, 2), X, 50.0));
            var two = Frente(2);
            var register = Register(two, draft.Links);

            Assert.Null(Assert.Single(DrawingTemplatesRules.Read(register, null, Lengths(50.0), Catalog).Systems).LinksNotice);
            var saved = DrawingTemplatesRules.PlanWrite(register, Array.Empty<TemplateRackSource>(), Lengths(50.0), Catalog,
                new TemplatesDoorWrite(1, new SessionId(1), DrawingTemplatesRules.Read(register, null, Lengths(50.0), Catalog).Fingerprint, null, SystemTemplate: two) { Links = draft.Links });
            Assert.True(saved.CanWrite, saved.Reason);
            Assert.Equal(new[] { "template.level.palletHeight@1" }, DrawingTemplatesRegister.Parse(saved.RegisterJson).LinksOf("f1").Properties.Select(property => property.Value));

            var plan = Follow(register, Lengths(50.0), Lengths(60.0));
            Assert.True(plan.CanWrite, plan.Reason);
            Assert.Equal(60.0, DrawingTemplatesRegister.Parse(plan.RegisterJson).Systems.Single().Levels[0].Pallet.Alto);
        }

        // D6: «No se escribió nada» was put before «no se sabe si AutoCAD lo escribió».
        [Fact]
        public void AnAnswerAutoCadDidNotConfirmDoesNotSayThatNothingWasWritten()
        {
            const string Cause = "No se sabe si AutoCAD lo escribió: falló la confirmación de la operación.";
            UpdateAllWritten Run(UpdateAllOutcome outcome) => new UpdateAllWritten(7, false, "Resumen.", new[] { new UpdateAllItemResult(UpdateAllSystem.Variables, null, "Variables", outcome, Cause) });

            Assert.Equal((false, Cause), (VariablesDoorRules.AnswerOfRun(7, Run(UpdateAllOutcome.Unknown)).Written, VariablesDoorRules.AnswerOfRun(7, Run(UpdateAllOutcome.Unknown)).Message));
            Assert.StartsWith("No se escribió nada: ", VariablesDoorRules.AnswerOfRun(7, Run(UpdateAllOutcome.Failed)).Message);
        }

        [Fact]
        public void Follow_ADeletedVariableLeavesTheNumberWithoutTheLink()
        {
            var template = Frente();
            var register = Register(template, FrenteLinks(template));

            var plan = Follow(register, Lengths(50.0), NoVariables, Rack("A", Uses(template)));

            Assert.True(plan.CanWrite, plan.Reason);
            Assert.Empty(plan.Racks);
            Assert.Empty(plan.Templates);
            var stored = DrawingTemplatesRegister.Parse(plan.RegisterJson);
            Assert.True(stored.LinksOf("f1").IsEmpty);
            Assert.Equal(50.0, stored.Systems.Single().Levels[0].Pallet.Alto);
        }

        // ------------------------------------------------------------------ the page «Variables»

        private static ProjectVariablesBatchResult Remove(ProjectVariableDraftRemoval removal, DrawingTemplatesRegister register, ProjectVariablesReadResult variables, params TemplateRackSource[] racks)
            => ProjectVariablesBatch.Plan(variables, Array.Empty<ProjectVariableScanEntry>(),
                new ProjectVariablesBatchRequest(new[] { new ProjectVariableDraftRow(X, false, "ALTO", null, removal) }, Array.Empty<string>())
                {
                    Templates = DrawingTemplatesRules.LinkedTemplates(register, racks, variables, Catalog),
                }, SelectiveLinkedContext.Of(Catalog));

        [Fact]
        public void Deleting_AVariableATemplateFollowsIsRefusedByItsName_AndUnlinkingIsNot()
        {
            var template = Frente();
            var register = Register(template, FrenteLinks(template));
            var rack = Rack("A", Uses(template));

            var use = Assert.Single(DrawingTemplatesRules.LinkedTemplates(register, new[] { rack }, Lengths(50.0), Catalog));
            Assert.Equal(new[] { ("A", "A") }, use.Racks);
            Assert.True(use.Reads(VariableId.Parse(X)));
            Assert.False(use.ReadsInAFormula(VariableId.Parse(X)));

            Assert.Contains("la plantilla «Tres niveles»", Assert.Single(Remove(ProjectVariableDraftRemoval.Delete, register, Lengths(50.0), rack).Errors).Text);
            Assert.True(Remove(ProjectVariableDraftRemoval.UnlinkAllAndDelete, register, Lengths(50.0), rack).IsSuccess);
        }

        [Fact]
        public void PlanWrite_SaysTheRacksItsTemplatesRedraw()
        {
            var template = Frente();
            var racks = new[] { Rack("A", Uses(template)) };
            var variables = Lengths(50.0);
            var write = new VariablesDoorWrite(3, new SessionId(1), VariablesDoorRules.RegistryFingerprint(variables),
                new ProjectVariablesBatchRequest(new[] { new ProjectVariableDraftRow(X, false, "ALTO", "62") }, Array.Empty<string>()), null, null);

            var plan = VariablesDoorRules.PlanWrite(variables, Array.Empty<ProjectVariableScanEntry>(), null, write, Register(template, FrenteLinks(template)), racks, SelectiveLinkedContext.Of(Catalog));

            Assert.True(plan.CanWrite, plan.Reason);
            Assert.Empty(plan.RedrawnRackIds);
            Assert.Equal(new[] { "A" }, plan.TemplateRackIds);
            Assert.True(plan.FollowsTemplates);
        }

        // ------------------------------------------------------------------ what the pages say

        [Fact]
        public void Facts_SayTheSourceOfEachField_AndWhatChangesInADraft()
        {
            var template = Frente();
            var draft = Draft(template);
            Assert.Null(Link(draft, SystemTemplateLinkedProperties.At(PalletHeight, 0), X, 60.0));
            var links = draft.Links;

            var fact = Assert.Single(TemplateLinkFacts.Of(links, Lengths(60.0)));
            Assert.Equal((SelectiveLinkedPropertyLabels.Title(SystemTemplateLinkedProperties.At(PalletHeight, 0)), "=ALTO"), (fact.Label, fact.Value));
            Assert.Equal(new[] { fact.Label + " con =ALTO" }, TemplateLinkFacts.Changes(TemplateLinks.None, links, Lengths(60.0)));
            Assert.Equal(new[] { fact.Label + " sin variable" }, TemplateLinkFacts.Changes(links, TemplateLinks.None, Lengths(60.0)));
            Assert.Empty(TemplateLinkFacts.Changes(links, links, Lengths(60.0)));
        }

        [Fact]
        public void Facts_TheClearsOfACabeceraAreTheOnesOfItsPanels()
        {
            var template = Cabecera();
            template.Cabecera = CabeceraLinkedPropertyTests.Formed();
            var clears = DrawingTemplateFacts.Of(template, Catalog).Single(fact => fact.Label == "Claros").Value;

            Assert.DoesNotContain("de 0", clears);
            Assert.Matches(@"^(\d+ de )?[1-9]", clears);
        }

        [Fact]
        public void Preview_SaysWhatAChangeOfTheVariablesWouldDo_WithoutReadingTheRacks()
        {
            var template = Frente();
            var old = Frente();
            old.Levels[0].Pallet.Alto = 44.0;
            var racks = new[] { Rack("A", Uses(template)), Rack("B", Uses(old)) };
            var register = Register(template, FrenteLinks(template));
            var uses = DrawingTemplatesRules.LinkedTemplates(register, racks, Lengths(50.0), Catalog);

            var use = Assert.Single(uses);
            Assert.Equal(new[] { "A", "B" }, use.Racks.Select(rack => rack.RackId));
            Assert.Equal(new[] { "A" }, use.CurrentRackIds);
            var preview = DrawingTemplatesRules.Preview(register, uses, Lengths(50.0), Lengths(62.0), Catalog);
            Assert.Equal((null, "Tres niveles", "A"), (preview.Reason, Assert.Single(preview.Templates), Assert.Single(preview.RackIds)));
            Assert.Empty(DrawingTemplatesRules.Preview(register, uses, Lengths(50.0), Lengths(50.0), Catalog).Templates);
        }
    }
}
