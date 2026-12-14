using System.Collections.Generic;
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
    /// I-76: the frente and level templates of the drawing in a Selectivo (the Owner, 2026-12-14). What a template gives is written in the
    /// frente or the cell; the link holds while the content is what the template gives, and a frente template rules all its levels.
    /// </summary>
    public class SelectiveSystemTemplatesTests
    {
        private const string Beam = TestCatalogIds.Profiles.Beams.SelectiveThreeRivet;

        private static RackCatalog Catalog => SelectiveTemplateFixtures.Catalog;

        private static readonly ProjectVariablesReadResult NoVariables = ProjectVariablesReadResult.Absent();

        private static SelectiveCell Level(double frente = 48, double alto = 50, int count = 2)
            => new SelectiveCell { Pallet = new Tarima { Frente = frente, Alto = alto }, PalletCount = count, BeamId = Beam, BeamPeralte = 4.0 };

        private static DrawingSystemTemplate Frente(string id = "f1", string name = "Cuatro niveles", int levels = 4, bool floorBeam = false)
        {
            var template = new DrawingSystemTemplate { Id = id, Name = name, Kind = DrawingSystemTemplateKind.Frente, FloorBeam = floorBeam, FloorBeamRise = 4.0 };
            for (var i = 0; i < levels; i++) template.Levels.Add(Level());
            return template;
        }

        private static DrawingSystemTemplate Nivel(string id = "n1", string name = "Tarima chica", double frente = 36, double alto = 40, int count = 3)
        {
            var template = new DrawingSystemTemplate { Id = id, Name = name, Kind = DrawingSystemTemplateKind.Nivel };
            template.Levels.Add(Level(frente, alto, count));
            return template;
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

        private static SelectiveMatrixPosition At(int front, int level) => new SelectiveMatrixPosition(front, level);

        // A design whose second frente uses the frente template and whose first cell uses the level template.
        private static SelectivePalletDesign Linked()
        {
            var editor = Editor(SelectiveTemplateFixtures.Design());
            Ok(editor, editor.UseFrenteTemplate(new[] { 1 }, Frente()));
            Ok(editor, editor.UseNivelTemplate(new[] { At(0, 0) }, Nivel()));
            return editor.Design;
        }

        private static SelectivePalletDesign RoundTrip(SelectivePalletDesign design)
        {
            var store = new SelectivePalletDesignStore();
            return store.Deserialize(store.Serialize(SelectivePalletDesignDocument.From(design, "r1", "A"))).ToDomain();
        }

        // ------------------------------------------------------------------ the design and its document

        [Fact]
        public void Document_KeepsTheTemplatesAndWhereTheyAreUsed()
        {
            var design = RoundTrip(Linked());

            Assert.Equal(new[] { "f1", "n1" }, design.SystemTemplates.Select(t => t.Id).OrderBy(i => i));
            Assert.Equal("f1", design.Bays[1].FrenteTemplateId);
            Assert.Equal(4, design.Bays[1].Levels.Count);
            Assert.Equal("n1", design.Bays[0].Levels[0].NivelTemplateId);
            Assert.Equal(36.0, design.Bays[0].Levels[0].Pallet.Frente);
            Assert.Null(design.Bays[2].FrenteTemplateId);
            Assert.Equal("f1", SelectiveSystemTemplates.FrenteOf(design, design.Bays[1]).Id);
            Assert.Equal("n1", SelectiveSystemTemplates.NivelOf(design, design.Bays[0], design.Bays[0].Levels[0]).Id);
        }

        [Fact]
        public void Document_AFrenteThatNoLongerHasWhatItsTemplateGives_IsWrittenAsItsOwn()
        {
            var design = Linked();
            design.Bays[1].Levels[2].PalletCount = 1; // an edit by another way (the classic window, an old build)
            design.Bays[0].Levels[0].Pallet.Alto = 44;

            var read = RoundTrip(design);

            Assert.Null(read.Bays[1].FrenteTemplateId);
            Assert.Null(read.Bays[0].Levels[0].NivelTemplateId);
            Assert.Empty(read.SystemTemplates);
            Assert.Equal(1, read.Bays[1].Levels[2].PalletCount); // the edit stays: it is never undone
        }

        [Fact]
        public void Document_ALevelOfAFrenteWithATemplateTakesNoLevelTemplate()
        {
            var design = Linked();
            design.Bays[1].Levels[0].NivelTemplateId = "n1";

            Assert.Null(SelectiveSystemTemplates.NivelOf(design, design.Bays[1], design.Bays[1].Levels[0]));
            Assert.Null(RoundTrip(design).Bays[1].Levels[0].NivelTemplateId);
        }

        [Fact]
        public void Document_ATemplateThatCannotBeUsedIsDropped()
        {
            var bad = Frente();
            bad.Levels[0].BeamId = " ";
            Assert.False(SelectiveSystemTemplates.IsUsable(bad));
            Assert.Null(DrawingSystemTemplateDocument.From(bad));
            Assert.Null(new DrawingSystemTemplateDocument { Id = "x", Name = "x", Kind = "Cama", Levels = new List<SelectiveCellDocument> { SelectiveCellDocument.From(Level()) } }.ToDomain());
        }

        // ------------------------------------------------------------------ the draft of the editor

        [Fact]
        public void Draft_AFrenteTakesTheLevelsOfItsTemplate_AndItsLevelsAreNotWrittenAnotherWay()
        {
            var editor = Editor(SelectiveTemplateFixtures.Design());

            Ok(editor, editor.UseFrenteTemplate(new[] { 1 }, Frente(floorBeam: true)));

            Assert.Equal("f1", editor.FrenteTemplateAt(0, 1).Id);
            Assert.Equal(4, editor.LevelCount(0, 1));
            Assert.True(editor.Design.Bays[1].FloorBeam);
            Assert.Equal("f1", editor.SystemTemplateGiving(0, 1, 3).Id);

            var refused = editor.SetPalletCount(new[] { At(1, 0) }, 1);
            Assert.True(refused.Refused);
            Assert.Equal(SelectiveDraftEditor.TemplatedCellsText, refused.Error);
            Assert.True(editor.SetLevelCount(new[] { 1 }, 2).Refused);
            Assert.True(editor.SetFloorBeam(new[] { 1 }, false).Refused);

            // With cells of their own too, those are written and the rest is said.
            var mixed = editor.SetPalletCount(new[] { At(0, 0), At(1, 0) }, 1);
            Ok(editor, mixed);
            Assert.Equal(1, mixed.Written);
            Assert.Equal(1, mixed.Templated);
            Assert.Contains(SelectiveDraftEditor.TemplatedCellsText, mixed.Notice);
            Assert.Equal(1, editor.Design.Bays[0].Levels[0].PalletCount);
            Assert.Equal(2, editor.Design.Bays[1].Levels[0].PalletCount);
        }

        [Fact]
        public void Draft_TakingTheTemplateAwayKeepsWhatTheFrenteHas_AsItsOwn()
        {
            var editor = Editor(Linked());

            Ok(editor, editor.UseFrenteTemplate(new[] { 1 }, null));

            Assert.Null(editor.FrenteTemplateAt(0, 1));
            Assert.Equal(4, editor.LevelCount(0, 1));
            Ok(editor, editor.SetPalletCount(new[] { At(1, 0) }, 1));
            Assert.Equal(new[] { "n1" }, RoundTrip(editor.Design).SystemTemplates.Select(t => t.Id));
        }

        [Fact]
        public void Draft_ALevelTemplateIsNotForACellItsFrenteGives()
        {
            var editor = Editor(Linked());

            var refused = editor.UseNivelTemplate(new[] { At(1, 0) }, Nivel());

            Assert.True(refused.Refused);
            Assert.Contains("Cuatro niveles", refused.Error);

            var mixed = editor.UseNivelTemplate(new[] { At(1, 0), At(2, 1) }, Nivel());
            Ok(editor, mixed);
            Assert.Equal(1, mixed.Templated);
            Assert.Equal("n1", editor.NivelTemplateAt(0, 2, 1).Id);
        }

        // Review of e9aa0ed2, 1: the cells that used the template are found before the rack takes the other version.
        [Fact]
        public void Draft_AnotherVersionOfALevelTemplateReachesTheCellsThatUsedIt()
        {
            var editor = Editor(Linked());

            Ok(editor, editor.UseNivelTemplate(new[] { At(2, 1) }, Nivel(count: 2)));

            Assert.Equal("n1", editor.NivelTemplateAt(0, 0, 0)?.Id);
            Assert.Equal("n1", editor.NivelTemplateAt(0, 2, 1)?.Id);
            Assert.Equal(2, editor.NivelTemplateAt(0, 0, 0).Levels[0].PalletCount);
        }

        // Review of e9aa0ed2, 2: «Propio» on frentes of which only some use a frente template leaves the others' level templates.
        [Fact]
        public void Draft_TakingAwayTheFrenteTemplateOfSomeFrentes_KeepsTheLevelTemplatesOfTheOthers()
        {
            var editor = Editor(Linked());

            Ok(editor, editor.UseFrenteTemplate(new[] { 0, 1 }, null));

            Assert.Null(editor.FrenteTemplateAt(0, 1));
            Assert.Equal("n1", editor.NivelTemplateAt(0, 0, 0)?.Id);
        }

        [Fact]
        public void Draft_MakingATemplateFromAFrente_TheFrenteUsesIt()
        {
            var editor = Editor(SelectiveTemplateFixtures.Design());

            Ok(editor, editor.MakeFrenteTemplate(new[] { 0, 2 }, "f9", "Como el F1", out var made));

            Assert.Equal(3, made.Levels.Count);
            Assert.Equal("f9", editor.FrenteTemplateAt(0, 0).Id);
            Assert.Equal("f9", editor.FrenteTemplateAt(0, 2).Id);
            Assert.Null(editor.FrenteTemplateAt(0, 1));

            Ok(editor, editor.SetPalletCount(new[] { At(1, 0) }, 1));
            Assert.True(editor.MakeFrenteTemplate(new[] { 1, 2 }, "f8", "Otra", out _).Refused); // F3 already uses one
            var different = Editor(editor.Design).MakeFrenteTemplate(new[] { 1 }, "f8", "Otra", out var other);
            Assert.False(different.Refused, different.Error);
            Assert.Equal(1, other.Levels[0].PalletCount);
        }

        [Fact]
        public void Draft_DifferentFrentesMakeNoTemplate()
        {
            var editor = Editor(SelectiveTemplateFixtures.Design());
            Ok(editor, editor.SetPalletCount(new[] { At(1, 0) }, 1));

            var refused = editor.MakeFrenteTemplate(new[] { 0, 1 }, "f9", "X", out var made);

            Assert.True(refused.Refused);
            Assert.Null(made);
            Assert.Null(editor.FrenteTemplateAt(0, 0));
        }

        [Fact]
        public void Draft_AnUpdateReachesEveryFrenteThatUsesTheTemplate_AndAReleaseLeavesThemAsTheyAre()
        {
            var editor = Editor(SelectiveTemplateFixtures.Design());
            Ok(editor, editor.UseFrenteTemplate(new[] { 0, 2 }, Frente()));
            var changed = Frente(levels: 5);

            Ok(editor, editor.UpdateSystemTemplate(changed));

            Assert.Equal(5, editor.LevelCount(0, 0));
            Assert.Equal(5, editor.LevelCount(0, 2));
            Assert.Equal(3, editor.LevelCount(0, 1));

            Ok(editor, editor.ReleaseSystemTemplate("f1"));
            Assert.Null(editor.FrenteTemplateAt(0, 0));
            Assert.Equal(5, editor.LevelCount(0, 0));
            Assert.Empty(editor.SystemTemplatePlaces());
        }

        [Fact]
        public void Draft_InEveryFondoOfTheView()
        {
            var editor = Editor(SelectiveTemplateFixtures.Design());
            Ok(editor, editor.SetFondoCount(2));

            Ok(editor, editor.UseFrenteTemplate(new[] { 1 }, Frente()));
            Assert.Equal("f1", editor.FrenteTemplateAt(0, 1).Id);
            Assert.Equal("f1", editor.FrenteTemplateAt(1, 1).Id);

            editor.SetFondoScope(1);
            Ok(editor, editor.UseFrenteTemplate(new[] { 1 }, null));
            Assert.Equal("f1", editor.FrenteTemplateAt(0, 1).Id);
            Assert.Null(editor.FrenteTemplateAt(1, 1));

            var read = RoundTrip(editor.Design);
            Assert.Equal("f1", read.Bays[1].FrenteTemplateId);
            Assert.Null(read.ExtraFondoBays[0][1].FrenteTemplateId);
        }

        [Fact]
        public void State_AddingALevelInTheClassicWayReleasesTheFrente()
        {
            var design = Linked();
            var editor = Editor(design);
            Assert.Equal("f1", editor.FrenteTemplateAt(0, 1).Id);

            // The classic window adds a level to the column: every cell still names the template, but the frente no longer is it.
            design.Bays[1].Levels.Add(SelectiveSystemTemplates.CopyLevel(design.Bays[1].Levels[3]));
            design.Bays[1].Levels[4].NivelTemplateId = null;
            Assert.Null(SelectiveSystemTemplates.FrenteOf(design, design.Bays[1]));
            Assert.Null(Editor(design).FrenteTemplateAt(0, 1));
        }

        // ------------------------------------------------------------------ the page: read, write, adopt

        private static TemplateRackSource Rack(string id, SelectivePalletDesign design)
            => new TemplateRackSource(id, id, new SelectivePalletDesignStore().Serialize(SelectivePalletDesignDocument.From(design, id, id)));

        private static DrawingTemplatesRegister Empty => DrawingTemplatesRegister.Parse(DrawingTemplatesRegister.Empty.With(System.Array.Empty<RackCad.Domain.RackFrames.DrawingCabeceraTemplate>()));

        private static DrawingTemplatesSnapshot Read(DrawingTemplatesRegister register, params TemplateRackSource[] racks)
            => DrawingTemplatesRules.Read(register, racks, NoVariables, Catalog);

        private static TemplatesWritePlan Plan(DrawingTemplatesRegister register, TemplateRackSource[] racks, DrawingSystemTemplate template,
            string[] keep = null, string delete = null, string replacement = null)
            => DrawingTemplatesRules.PlanWrite(register, racks, NoVariables, Catalog,
                new TemplatesDoorWrite(7, new SessionId(1), Read(register, racks).Fingerprint, null, keep, delete, replacement, template));

        [Fact]
        public void Read_TheTemplatesOnlyTheRacksCarry_WithWhereEachIsUsed()
        {
            var snapshot = Read(Empty, Rack("r1", Linked()), Rack("r2", SelectiveTemplateFixtures.Design()));

            var frente = snapshot.FindSystem("f1");
            var use = Assert.Single(frente.Uses);
            Assert.Equal("r1", use.RackId);
            Assert.Equal("F2", use.Where);
            Assert.Equal("F1 (N1)", Assert.Single(snapshot.FindSystem("n1").Uses).Where);
            Assert.Equal(DrawingTemplatesRules.OfferedSystems(Empty, new[] { Rack("r1", Linked()) }, NoVariables).Select(t => t.Id).OrderBy(i => i), new[] { "f1", "n1" });
        }

        [Fact]
        public void Write_AChangedTemplateGoesToEveryRack_ButTheOnesKeptAsTheyAre()
        {
            var racks = new[] { Rack("r1", Linked()), Rack("r2", Linked()) };
            var changed = Frente(levels: 5);

            var plan = Plan(Empty, racks, changed, keep: new[] { "r2" });

            Assert.True(plan.CanWrite, plan.Reason);
            Assert.Equal(2, plan.Racks.Count);
            var r1 = plan.Racks.Single(i => i.RackId == "r1").Selective.Design;
            var r2 = plan.Racks.Single(i => i.RackId == "r2").Selective.Design;
            Assert.Equal(5, r1.Bays[1].Levels.Count);
            Assert.Equal("f1", SelectiveSystemTemplates.FrenteOf(r1, r1.Bays[1]).Id);
            Assert.Equal(4, r2.Bays[1].Levels.Count);
            Assert.Null(SelectiveSystemTemplates.FrenteOf(r2, r2.Bays[1]));
            Assert.Equal(5, Assert.Single(DrawingTemplatesRegister.Parse(plan.RegisterJson).Systems, t => t.Id == "f1").Levels.Count);
            Assert.Contains("se quedó con esos frentes como propios", plan.DoneText);
        }

        [Fact]
        public void Write_AFixedCabeceraThatWouldNoLongerReachStopsTheWrite_AndSaysWhichRack()
        {
            var design = Linked();
            var cabecera = SelectiveTemplateFixtures.Template("c1", "Fija", height: 200.0);
            design.CabeceraTemplates.Add(cabecera);
            design.PostCabeceraTemplateIds.Add(new List<string> { null, "c1", "c1", null });
            var racks = new[] { Rack("r1", design) };
            var taller = Frente(levels: 6);

            var plan = Plan(Empty, racks, taller);

            Assert.False(plan.CanWrite);
            var problem = Assert.Single(plan.Problems);
            Assert.Equal("r1", problem.RackId);
            Assert.Contains("ya no llegaría al último nivel", problem.Reason);

            var kept = Plan(Empty, racks, taller, keep: new[] { "r1" });
            Assert.True(kept.CanWrite, kept.Reason);
        }

        [Fact]
        public void Delete_ATemplateIsReplacedOnlyByOneOfItsKind()
        {
            var racks = new[] { Rack("r1", Linked()) };

            Assert.False(Plan(Empty, racks, null, delete: "f1", replacement: "n1").CanWrite);

            var released = Plan(Empty, racks, null, delete: "f1");
            Assert.True(released.CanWrite, released.Reason);
            var design = Assert.Single(released.Racks).Selective.Design;
            Assert.Equal(4, design.Bays[1].Levels.Count);
            Assert.Null(SelectiveSystemTemplates.FrenteOf(design, design.Bays[1]));
            Assert.DoesNotContain(DrawingTemplatesRegister.Parse(released.RegisterJson).Systems, t => t.Id == "f1");
        }

        [Fact]
        public void Adopt_TheTemplatesOfAWrittenRackJoinTheRegister()
        {
            var json = DrawingTemplatesRules.Adopt(Empty, SelectivePalletDesignDocument.From(Linked(), "r1", "A"));

            var register = DrawingTemplatesRegister.Parse(json);
            Assert.True(register.IsReadable, register.Error);
            Assert.Equal(new[] { "f1", "n1" }, register.Systems.Select(t => t.Id).OrderBy(i => i));
            Assert.Null(DrawingTemplatesRules.Adopt(register, SelectivePalletDesignDocument.From(Linked(), "r1", "A")));
        }

        [Fact]
        public void Register_AnIdOfACabeceraAndOfAFrenteIsUnreadable()
        {
            var cabecera = SelectiveTemplateFixtures.Template("same", "Una");
            var frente = Frente(id: "same");
            var json = DrawingTemplatesRegister.Parse(DrawingTemplatesRegister.Empty.With(new[] { cabecera })).WithSystems(new[] { frente });

            Assert.False(DrawingTemplatesRegister.Parse(json).IsReadable);
        }

        [Fact]
        public void Words_ThePlacesAndTheSummary()
        {
            var places = new[]
            {
                new SelectiveSystemTemplatePlace(0, 0, null, Frente()), new SelectiveSystemTemplatePlace(0, 1, null, Frente()),
                new SelectiveSystemTemplatePlace(0, 2, null, Frente()), new SelectiveSystemTemplatePlace(0, 4, null, Frente()),
                new SelectiveSystemTemplatePlace(1, 3, 1, Nivel()), new SelectiveSystemTemplatePlace(1, 3, 2, Nivel()),
            };

            Assert.Equal("Fondo 1: F1 a F3, F5 · Fondo 2: F4 (N2, N3)", DrawingTemplatesRules.SystemPlaces(places, 2));
            Assert.Equal("4 niveles · 48×50 · 2 tarimas · " + Beam + " · larguero a piso", DrawingSystemTemplateFacts.Summary(Frente(floorBeam: true)));
            Assert.Equal("36×40 · 3 tarimas · " + Beam, DrawingSystemTemplateFacts.Summary(Nivel()));
            Assert.Contains("4 niveles → 5 niveles", DrawingSystemTemplateFacts.Changes(Frente(), Frente(levels: 5)));
        }
    }
}
