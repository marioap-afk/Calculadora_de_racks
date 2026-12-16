using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using RackCad.Application.Bom;
using RackCad.Application.ComputedParameters;
using RackCad.Application.Persistence;
using RackCad.Application.ProjectVariables;
using RackCad.Application.Systems.Dynamic;
using RackCad.Application.Systems.PushBack;
using RackCad.Application.Systems.PushBack.Draft;
using RackCad.Application.Systems.PushBack.Pilot;
using RackCad.Application.Systems.Selective;
using RackCad.Application.VentanaRackCad;
using RackCad.Application.Workspace;
using RackCad.Domain.Systems.PushBack;
using Xunit;
using static RackCad.Tests.PostPeralteCommitFixture;

namespace RackCad.Tests
{
    /// <summary>
    /// I-74 Lote 17 (ADR-0064): un Push Back vinculado dentro del dibujo, con las mismas reglas que un Dinámico (<see cref="DynamicVariableRackTests"/>):
    /// el plan de la página «Variables», lo que se comprueba al escribir, la cubicación, la biblioteca, las plantillas y el editor clásico.
    /// </summary>
    public class PushBackVariableRackTests
    {
        private const string N = Y;
        private const string RackA = G9ContractTestSupport.RackA;
        private const string RackB = G9ContractTestSupport.RackB;
        private const string Depth = "pushback.palletDepth";

        private static ProjectVariablesReadResult Read(ProjectVariablesDocument register) => ProjectVariablesReadResult.Readable(register);

        private static ProjectVariablesDocument Register(double n = 3.0, double x = 50.0) => DynamicLinkedPropertyTests.Register(n, x);

        private static PushBackDesign Linked(string variable = X, double value = 50.0, params string[] tokens) => Linked(false, variable, value, tokens);

        private static PushBackDesign Linked(bool twoWay, string variable, double value, params string[] tokens)
        {
            var draft = PushBackLinkedPropertyTests.Draft(twoWay);
            PushBackLinkedPropertyTests.Link(draft, variable, value, tokens.Length == 0 ? new[] { Depth } : tokens);
            return draft.Design;
        }

        private static string Json(PushBackDesign design) => new RackProjectStore().Serialize(RackProject.ForPushBack(design));

        private static ProjectVariableScanEntry View(string json, string view = RackEmbedDocument.ViewPlanta, string rack = RackA, string name = "Push Back A", int section = -1)
            => ProjectVariableScanProjection.Project(rack.Substring(0, 4) + "-" + view + section,
                new RackEmbedDocument { Kind = RackEmbedDocument.KindPushBack, Id = rack, Name = name, View = view, Section = section, Design = json }, 1);

        private static List<ProjectVariableScanEntry> Views(PushBackDesign design, string rack = RackA, string name = "Push Back A")
            => new() { View(Json(design), rack: rack, name: name), View(Json(design), RackEmbedDocument.ViewLateral, rack, name, 0) };

        private static ProjectVariablesBatchResult Plan(ProjectVariablesDocument register, IReadOnlyList<ProjectVariableScanEntry> entries,
            IReadOnlyList<string> repairs, params ProjectVariableDraftRow[] rows)
            => ProjectVariablesBatch.Plan(Read(register), entries, new ProjectVariablesBatchRequest(rows, repairs ?? Array.Empty<string>()),
                SelectiveLinkedContext.Of(DynamicLinkedPropertyTests.Catalog));

        private static ProjectVariableDraftRow PeralteRow(string value, ProjectVariableDraftRemoval removal = ProjectVariableDraftRemoval.None)
            => new ProjectVariableDraftRow(X, false, "Peralte", value, removal);

        private static string Errors(ProjectVariablesBatchResult result) => string.Join(" | ", result.Errors.Select(error => error.Text));

        private static RegistryCommitPreparation Commit(MutationPlan plan, ProjectVariablesDocument register, IReadOnlyList<ProjectVariableScanEntry> entries)
            => RegistryCommit.Prepare(plan, Read(register), entries, DynamicLinkedPropertyTests.Catalog);

        // ------------------------------------------------------------------ el barrido y el plan

        [Fact]
        public void ARackWithNoLinksTakesNoPart()
        {
            var plain = View(Json(PushBackLinkedPropertyTests.Draft().Design));
            Assert.True(plain.HoldsItsLinks);
            Assert.Null(plain.LinkedDesign);
            var result = Plan(Register(), new List<ProjectVariableScanEntry> { plain }, null, PeralteRow("60"));
            Assert.True(result.IsSuccess, Errors(result));
            Assert.Empty(result.RedrawnRackIds);
        }

        [Fact]
        public void AViewWithLinksThisVersionCannotReadOrThatDiffersStopsTheChange()
        {
            var later = View(Json(Linked()).Replace("\"SchemaVersion\": \"4.0\"", "\"SchemaVersion\": \"5.0\""));
            Assert.True(later.UnreadableLinks);
            var divergent = new List<ProjectVariableScanEntry>
            {
                View(Json(Linked())), View(Json(Linked(X, 50.0, Depth, "pushback.sidePost.defensa@1.1")), RackEmbedDocument.ViewLateral, section: 0),
            };

            foreach (var views in new[] { new List<ProjectVariableScanEntry> { later }, divergent })
            {
                var result = Plan(Register(), views, null, PeralteRow("60"));
                Assert.False(result.IsSuccess);
                Assert.Empty(result.Plan.LinkedMutations);
            }
        }

        [Fact]
        public void ChangingAValueRedrawsEveryViewOfTheRackAndOnlyTheRacksThatReadIt()
        {
            var entries = Views(Linked()).Concat(Views(Linked(N, 3.0, "pushback.front.levels@1.1"), RackB, "Push Back B")).ToList();
            var result = Plan(Register(), entries, null, PeralteRow("60"));

            Assert.True(result.IsSuccess, Errors(result));
            Assert.Equal(new[] { RackA }, result.RedrawnRackIds);
            var rack = Assert.Single(result.Plan.LinkedMutations);
            Assert.Equal(("Push Back A", 2), (rack.Name, rack.Destinations.Count));
            Assert.Null(rack.Output.Dynamic);
            Assert.Equal((50.0, 60.0), (rack.Before.PushBack.Structure.Pallet.Depth, rack.Output.PushBack.Structure.Pallet.Depth));
            Assert.Equal(rack.Before.PushBack.ValueLinks[Depth], rack.Output.PushBack.ValueLinks[Depth]);

            var commit = Commit(result.Plan, Register(), entries);
            Assert.True(commit.IsReady, commit.Error);
            var touched = Linked();
            touched.Structure.Pallet.Height += 1.0;
            Assert.True(Commit(result.Plan, Register(), Views(touched)).IsBlocked);
            Assert.True(Commit(result.Plan, Register(x: 51.0), entries).IsBlocked);
        }

        /// <summary>48.00000000000001 in, lo que da 1219.2/25.4, es la profundidad que el rack ya tiene: se escribe, y no deja el cambio pendiente (revisión independiente, M1).</summary>
        [Fact]
        public void ADepthTheRackCannotTellFromItsOwnIsNotAChange()
        {
            var almost = 1219.2 / 25.4;
            Assert.NotEqual(48.0, almost);
            var draft = PushBackLinkedPropertyTests.Draft();
            Assert.Equal(48.0, draft.State.Pallet.Depth);
            PushBackLinkedPropertyTests.Link(draft, X, almost, Depth);
            var values = PushBackEffectiveDesign.Resolve(draft.Design, Read(Register(x: almost)), DynamicLinkedPropertyTests.Catalog);
            Assert.True(values.IsSuccess, values.Error);
            Assert.False(values.Changed);

            var entries = Views(Linked(X, 48.0, Depth));
            var result = Plan(Register(x: 48.0), entries, null, PeralteRow("=1219.2/25.4"));
            Assert.True(result.IsSuccess, Errors(result));
            var commit = Commit(result.Plan, Register(x: 48.0), entries);
            Assert.False(commit.IsBlocked, commit.Error);
        }

        /// <summary>Un rack que su editor no puede leer se rechaza con su motivo y no detiene la lectura de los demás (revisión independiente, menor 1).</summary>
        [Fact]
        public void ARackItsEditorCannotReadIsRefusedAndDoesNotStopTheOthers()
        {
            var broken = Linked();
            foreach (var front in broken.Structure.Fronts) front.DepthStartPosition = 2;
            var values = PushBackEffectiveDesign.Resolve(broken, Read(Register()), DynamicLinkedPropertyTests.Catalog);
            Assert.False(values.IsSuccess);
            Assert.Contains("no se puede leer", values.Error);

            var result = Plan(Register(), Views(Linked(), RackB, "Push Back B").Concat(Views(broken)).ToList(), null, PeralteRow("60"));
            Assert.False(result.IsSuccess);
            Assert.Contains("no se puede leer", Errors(result));
        }

        /// <summary>Un Dinámico y un Push Back que leen la misma variable se redibujan los dos, en la misma operación.</summary>
        [Fact]
        public void ADinamicoAndAPushBackThatReadTheSameVariableAreRedrawnTogether()
        {
            var dynamicDraft = DynamicLinkedPropertyTests.Draft();
            DynamicLinkedPropertyTests.Link(dynamicDraft, X, 50.0, "dynamic.palletDepth");
            var json = new RackProjectStore().Serialize(RackProject.ForDynamic(dynamicDraft.Design));
            var entries = Views(Linked());
            entries.Add(ProjectVariableScanProjection.Project("D-1",
                new RackEmbedDocument { Kind = RackEmbedDocument.KindDynamic, Id = RackB, Name = "Dinámico B", View = RackEmbedDocument.ViewPlanta, Section = -1, Design = json }, 1));

            var result = Plan(Register(), entries, null, PeralteRow("60"));
            Assert.True(result.IsSuccess, Errors(result));
            Assert.Equal(2, result.Plan.LinkedMutations.Count);
            Assert.Equal(60.0, result.Plan.LinkedMutations.Single(rack => rack.Output.PushBack != null).Output.PushBack.Structure.Pallet.Depth);
            Assert.Equal(60.0, result.Plan.LinkedMutations.Single(rack => rack.Output.Dynamic != null).Output.Dynamic.Pallet.Depth);
        }

        [Fact]
        public void WhatAChangeDoesToTheStructureIsSaidBeforeItIsWritten()
        {
            static string Notice(ProjectVariablesDocument register, PushBackDesign design, ProjectVariableDraftRow row)
            {
                var plan = VariablesDoorRules.PlanWrite(Read(register), Views(design), null,
                    new VariablesDoorWrite(1, new SessionId(7), VariablesDoorRules.RegistryFingerprint(Read(register)),
                        new ProjectVariablesBatchRequest(new[] { row }, Array.Empty<string>()), null, null),
                    SelectiveLinkedContext.Of(DynamicLinkedPropertyTests.Catalog));
                Assert.True(plan.CanWrite, plan.Reason);
                var notice = Assert.Single(plan.Notices);
                Assert.Equal((RackA, "Push Back A"), (notice.RackId, notice.Name));
                return notice.Text;
            }

            Assert.Contains("F1 del lado B pasa de 3 niveles a 4 niveles",
                Notice(Register(), Linked(true, N, 3.0, "pushback.front.levels@2.1"), new ProjectVariableDraftRow(N, false, "N", "4")));
            Assert.Contains("pasa a ser de dos sentidos, con un lado B",
                Notice(YesNo(false), Linked(X, 0.0, "pushback.twoWay"), new ProjectVariableDraftRow(X, false, "V", "Sí", Type: VariableType.Boolean)));
            Assert.Contains("deja de ser de dos sentidos y pierde el lado B",
                Notice(YesNo(true), Linked(true, X, 1.0, "pushback.twoWay"), new ProjectVariableDraftRow(X, false, "V", "No", Type: VariableType.Boolean)));
        }

        private static ProjectVariablesDocument YesNo(bool value) => G9ContractTestSupport.Registry(LinkedYesNoTests.YesNoJson(X, "V", value));

        [Fact]
        public void AValueTheRackCannotTakeRefusesTheWholeDraftNamingTheRackAndTheField()
        {
            var result = Plan(Register(), Views(Linked(N, 3.0, "pushback.front.palletsDeep@1.1", "pushback.front.palletsDeep@1.2")), null,
                new ProjectVariableDraftRow(N, false, "N", "1"));
            Assert.False(result.IsSuccess);
            Assert.Contains("Push Back A no se podría redibujar con este borrador", Errors(result));
            Assert.Contains("entero mayor o igual que 2", Errors(result));
            Assert.Empty(result.Plan.LinkedMutations);
        }

        /// <summary>
        /// Con la estructura de un lado puesta a mano, una variable puede pedir una cama que no cabe en ella. A mano ese rack no se puede escribir, y
        /// por una variable tampoco: el cambio se rechaza con el motivo.
        /// </summary>
        [Fact]
        public void ABedThatDoesNotFitItsSideIsNotWrittenByAVariableEither()
        {
            var draft = PushBackLinkedPropertyTests.Draft(twoWay: true);
            PushBackLinkedPropertyTests.Link(draft, N, 3.0, "pushback.front.palletsDeep@1.1", "pushback.front.palletsDeep@1.2", "pushback.front.palletsDeep@2.1", "pushback.front.palletsDeep@2.2");
            draft.Composite.SetStructureOverride(PushBackSide.A, 3);
            Assert.True(draft.Recompose(), draft.LastError);
            Assert.False(draft.IsOutputBlocked, draft.OutputStatus);

            var result = Plan(Register(), Views(draft.Design), null, new ProjectVariableDraftRow(N, false, "N", "6"));
            Assert.False(result.IsSuccess);
            Assert.Contains("Push Back A no se podría redibujar con este borrador", Errors(result));
            Assert.Empty(result.Plan.LinkedMutations);
            Assert.True(Plan(Register(), Views(draft.Design), null, new ProjectVariableDraftRow(N, false, "N", "2")).IsSuccess);
        }

        [Fact]
        public void AVariableInUseIsNotDeletedAndUnlinkingAllKeepsTheNumberOfTheRack()
        {
            var entries = Views(Linked());
            Assert.Contains("Push Back A", Errors(Plan(Register(), entries, null, PeralteRow(null, ProjectVariableDraftRemoval.Delete))));

            var result = Plan(Register(), entries, null, PeralteRow(null, ProjectVariableDraftRemoval.UnlinkAllAndDelete));
            Assert.True(result.IsSuccess, Errors(result));
            var rack = Assert.Single(result.Plan.LinkedMutations);
            Assert.Equal(50.0, rack.Output.PushBack.Structure.Pallet.Depth);
            Assert.Empty(rack.Output.PushBack.ValueLinks);
            Assert.Single(rack.Before.PushBack.ValueLinks);
        }

        [Fact]
        public void ABrokenLinkIsShownWithItsNumberAndRepairingItKeepsTheOthers()
        {
            var design = Linked();
            design.ValueLinks["pushback.front.levels@1.1"] = Linked(N, 3.0, "pushback.front.levels@1.1").ValueLinks["pushback.front.levels@1.1"];
            var entries = Views(design);
            var register = G9ContractTestSupport.Registry(LinkedNumberTests.NumberJson(N, "N", 3.0)); // «Peralte» is not in the drawing

            var workspace = ProjectVariablesWorkspace.Build(Read(register), entries, SelectiveLinkedContext.Of(DynamicLinkedPropertyTests.Catalog));
            var broken = Assert.Single(workspace.BrokenBindings);
            Assert.Equal((RackA, "Push Back A", Depth, 50.0), (broken.RackId, broken.RackName, broken.PropertyId, broken.StoredLiteral));
            Assert.Equal(new[] { "Push Back A" }, workspace.Variables.Single().Consumers.Select(consumer => consumer.RackName));

            var result = Plan(register, entries, new[] { RackA });
            Assert.True(result.IsSuccess, Errors(result));
            var rack = Assert.Single(result.Plan.LinkedMutations);
            Assert.Equal(50.0, rack.Output.PushBack.Structure.Pallet.Depth);
            Assert.Equal(new[] { "pushback.front.levels@1.1" }, rack.Output.PushBack.ValueLinks.Keys);
            var commit = Commit(result.Plan, register, entries);
            Assert.False(commit.IsBlocked, commit.Error);
        }

        [Fact]
        public void TheClassicWindowsSayWhereItIsDone()
        {
            var entries = Views(Linked());
            var refused = ProjectVariableMutationPreflight.ChangeDefinition(Register(), VariableId.Parse(X), VariableDefinition.Literal(60.0), entries);
            Assert.False(refused.IsSuccess);
            Assert.Contains("«Push Back A» es Push Back", refused.Error);
            Assert.Contains("página «Variables»", refused.Error);

            Assert.Contains("ventana RackCad", DynamicEffectiveDesign.ClassicEditNotice(Json(Linked())));
            Assert.Null(DynamicEffectiveDesign.ClassicEditNotice(Json(PushBackLinkedPropertyTests.Draft().Design)));
        }

        /// <summary>El piloto de F4B escribe el diseño sin saber de vínculos: no admite un rack que los tiene.</summary>
        [Fact]
        public void ThePilotDoesNotTakeARackWithLinks()
        {
            string Text(PushBackDesign design) => new RackEmbedStore().Serialize(new RackEmbedDocument
            {
                Kind = RackEmbedDocument.KindPushBack, Id = RackA, Name = "Push Back A", View = RackEmbedDocument.ViewPlanta, Section = -1, Design = Json(design),
            });

            var small = PushBackPilotMaterializer.Materialize(Text(Linked()), DynamicLinkedPropertyTests.Catalog);
            Assert.Equal((PushBackPilotMaterializationKind.OutOfPilot, PushBackPilotMaterializer.LinkedOutOfPilotReason), (small.Kind, small.Reason));
            var full = PushBackFullDraftMaterializer.Materialize(Text(Linked()), DynamicLinkedPropertyTests.Catalog);
            Assert.Equal((PushBackPilotMaterializationKind.OutOfPilot, PushBackPilotMaterializer.LinkedOutOfPilotReason), (full.Kind, full.Reason));
            Assert.Equal(PushBackPilotMaterializationKind.Admitted,
                PushBackFullDraftMaterializer.Materialize(Text(PushBackLinkedPropertyTests.Draft().Design), DynamicLinkedPropertyTests.Catalog).Kind);
        }

        // ------------------------------------------------------------------ la escritura desde la ventana, la cubicación y la biblioteca

        [Fact]
        public void TheDraftOfTheWindowIsWrittenOnlyWithTheNumbersItsVariablesGiveNow()
        {
            var design = Linked(true, X, 50.0, Depth, "pushback.sidePost.defensa@1.1");
            string Refusal(ProjectVariablesReadResult register, bool newRack = false)
                => RackDoorRules.PushBackWriteRefusal(design, register, DynamicLinkedPropertyTests.Catalog, newRack);

            Assert.Null(Refusal(Read(Register())));
            Assert.Null(RackDoorRules.PushBackWriteRefusal(PushBackLinkedPropertyTests.Draft().Design, null, DynamicLinkedPropertyTests.Catalog));
            Assert.StartsWith("Los valores de lo que gobierna la profundidad de tarima y ", Refusal(Read(Register(x: 60.0))));
            Assert.Contains("no se escribió nada. Cierra el editor", Refusal(Read(Register(x: 60.0))));
            Assert.EndsWith("Pulsa «Volver a abrir» para seguir con los de ahora.", Refusal(Read(Register(x: 60.0)), newRack: true));
            Assert.Contains("no existe en este dibujo", Refusal(ProjectVariablesReadResult.Absent()));
        }

        [Fact]
        public void TheBomOfALinkedRackNeedsViewsThatAgreeAndTheGateJudgesItAsDrawn()
        {
            var entries = Views(Linked());
            Assert.True(BomAuthoredAuthority.Resolve(RackA, entries).IsSuccess);
            var divergent = new[] { entries[0], View(Json(PushBackLinkedPropertyTests.Draft().Design), RackEmbedDocument.ViewLateral, section: 0) };
            Assert.Equal(BomAuthorityOutcome.DivergentSiblings, BomAuthoredAuthority.Resolve(RackA, divergent).Outcome);

            var resolution = PushBackEffectiveDesign.ResolveDocument(Linked(), null, DynamicLinkedPropertyTests.Catalog);
            Assert.False(resolution.IsSuccess);
            Assert.Equal((Depth, X), (resolution.FailedProperty, resolution.FailedVariable));
            Assert.Contains("«Profundidad de tarima»", resolution.Error);

            foreach (var register in new[] { Register(), Register(x: 60.0), null })
            {
                Assert.Equal(RackOutputVerdictKind.Allow, RackOutputVerdict.Evaluate(
                    RackEmbedDocument.KindPushBack, Json(Linked()), RackCatalogInput.Loaded(DynamicLinkedPropertyTests.Catalog), register).Kind);
            }
        }

        [Fact]
        public void ADesignOfTheLibraryHasTheNumbersAndNoLinks()
        {
            var path = Path.Combine(Path.GetTempPath(), "rackcad-l17-" + Guid.NewGuid().ToString("N") + ".rackcad.json");
            try
            {
                var store = new RackProjectStore();
                var drawn = store.Deserialize(Json(Linked()));
                store.Save(RackProject.ForPushBack(drawn.PushBackDesign).WithSourceMetadataFrom(drawn), path);
                var text = File.ReadAllText(path);
                Assert.DoesNotContain("PropertyValues", text);
                Assert.DoesNotContain("\"SchemaVersion\": \"4.0\"", text);
                Assert.Equal(50.0, store.Load(path).PushBackDesign.Structure.Pallet.Depth);
                Assert.Single(drawn.PushBackDesign.ValueLinks);

                File.WriteAllText(path, Json(Linked()));
                var loaded = store.Load(path).PushBackDesign;
                Assert.Equal(50.0, loaded.Structure.Pallet.Depth);
                Assert.Empty(loaded.ValueLinks);
            }
            finally
            {
                File.Delete(path);
            }
        }

        /// <summary>ADR-0057 (decisión 12 del Owner): la biblioteca guarda las fórmulas por su nombre, y en otro dibujo se vinculan a las suyas.</summary>
        [Fact]
        public void AModelOfTheLibraryTakesTheVariablesOfTheDrawingWhereItOpens()
        {
            var draft = PushBackLinkedPropertyTests.Draft(twoWay: true);
            PushBackLinkedPropertyTests.Link(draft, X, 50.0, Depth);
            PushBackLinkedPropertyTests.Link(draft, N, 3.0, "pushback.front.levels@2.1");
            var options = LinkedPropertyOptions.ForPushBack(Read(Register()), out var unreadable);
            Assert.Null(unreadable);
            Assert.Equal(PushBackLinkedProperties.Catalogue.Count, options.Count);
            var capture = LinkedTemplateFormulas.Capture(draft, element => options[SelectivePlace.BaseOf(element)]);
            Assert.Equal(new[] { "pushback.front.levels@2.1", Depth }, capture.Formulas.Keys.OrderBy(key => key, StringComparer.Ordinal));

            var plan = PushBackTemplateFormulas.Plan(draft.Design, capture.Formulas, Read(Register(n: 4.0, x: 60.0)), DynamicLinkedPropertyTests.Catalog);
            Assert.NotNull(plan.Read);
            Assert.Null(plan.Notice);
            Assert.Equal(60.0, plan.Read.Design.Structure.Pallet.Depth);
            Assert.Equal(2, plan.Read.Design.ValueLinks.Count);
            Assert.Equal(50.0, draft.Design.Structure.Pallet.Depth); // the model is not touched

            var none = PushBackTemplateFormulas.Plan(draft.Design, capture.Formulas, ProjectVariablesReadResult.Absent(), DynamicLinkedPropertyTests.Catalog);
            Assert.Null(none.Read);
            Assert.NotNull(none.Notice);
            Assert.Null(PushBackTemplateFormulas.Plan(draft.Design, null, Read(Register()), DynamicLinkedPropertyTests.Catalog));
        }

        // ------------------------------------------------------------------ las plantillas de cabecera del dibujo

        [Fact]
        public void ANewVersionOfATemplateKeepsTheLinksOfTheRackAndItsNumbers()
        {
            var catalog = DynamicLinkedPropertyTests.Catalog;
            var design = Linked(true, X, 50.0, Depth);
            design.Structure.CabeceraTemplate = SelectiveTemplateFixtures.Template("t1", "Reforzada", 240.0);
            var templates = DrawingTemplatesRegister.Parse(DrawingTemplatesRegister.Empty.With(new[] { SelectiveTemplateFixtures.Template("t1", "Reforzada", 240.0) }));
            var racks = new[] { new TemplateRackSource(RackA, "Push Back A", Json(design), RackEmbedDocument.KindPushBack) };
            foreach (var keep in new[] { false, true })
            {
                var read = DrawingTemplatesRules.Read(templates, racks, Read(Register(x: 55.0)), catalog);
                var plan = DrawingTemplatesRules.PlanWrite(templates, racks, Read(Register(x: 55.0)), catalog,
                    new TemplatesDoorWrite(7, new SessionId(1), read.Fingerprint, SelectiveTemplateFixtures.Template("t1", "Reforzada", 264.0), keep ? new[] { RackA } : null));
                Assert.True(plan.CanWrite, plan.Reason);
                var written = plan.Racks.Single().PushBack.Design;
                Assert.Equal(design.ValueLinks, written.ValueLinks);
                Assert.Equal(55.0, written.Structure.Pallet.Depth); // what its variable gives now
                Assert.Equal(keep, written.Structure.CabeceraTemplate == null);
                Assert.Null(RackDoorRules.PushBackWriteRefusal(written, Read(Register(x: 55.0)), catalog));
            }

            var none = G9ContractTestSupport.Registry(LinkedNumberTests.NumberJson(N, "N", 3.0));
            Assert.Contains("«Push Back A»", DrawingTemplatesRules.Read(DrawingTemplatesRegister.Empty, racks, Read(none), catalog).Notice);
        }
    }
}
