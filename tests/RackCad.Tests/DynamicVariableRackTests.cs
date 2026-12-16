using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using RackCad.Application.Bom;
using RackCad.Application.ComputedParameters;
using RackCad.Application.Persistence;
using RackCad.Application.ProjectVariables;
using RackCad.Application.Systems.Dynamic;
using RackCad.Application.Systems.Selective;
using RackCad.Application.VentanaRackCad;
using RackCad.Application.Workspace;
using RackCad.Domain.Systems.Dynamic;
using Xunit;
using static RackCad.Tests.PostPeralteCommitFixture;

namespace RackCad.Tests
{
    /// <summary>
    /// I-74 Lote 15 (ADR-0064): un Dinámico vinculado dentro del dibujo. Qué racks lee una variable, qué plan hace cada cambio de la página
    /// «Variables», qué se comprueba al escribir, y cómo lo leen la cubicación, la biblioteca, las plantillas y el editor clásico.
    /// </summary>
    public class DynamicVariableRackTests
    {
        private const string N = Y;
        private const string RackA = G9ContractTestSupport.RackA;
        private const string RackB = G9ContractTestSupport.RackB;
        private static readonly PropertyId Depth = DynamicLinkedProperties.PalletDepth;

        private static ProjectVariablesReadResult Read(ProjectVariablesDocument register) => ProjectVariablesReadResult.Readable(register);

        private static ProjectVariablesDocument Register(double n = 3.0, double x = 50.0) => DynamicLinkedPropertyTests.Register(n, x);

        /// <summary>Un rack con esos campos vinculados a «Peralte» (50 in) o a «N» (3).</summary>
        private static DynamicRackDesign Linked(string variable = X, double value = 50.0, params string[] tokens)
        {
            var draft = DynamicLinkedPropertyTests.Draft();
            DynamicLinkedPropertyTests.Link(draft, variable, value, tokens.Length == 0 ? new[] { Depth.Value } : tokens);
            return draft.Design;
        }

        private static string Json(DynamicRackDesign design) => new RackProjectStore().Serialize(RackProject.ForDynamic(design));

        private static ProjectVariableScanEntry View(string json, string view = RackEmbedDocument.ViewPlanta, string rack = RackA, string name = "Dinámico A", int section = -1)
            => ProjectVariableScanProjection.Project(rack.Substring(0, 4) + "-" + view + section,
                new RackEmbedDocument { Kind = RackEmbedDocument.KindDynamic, Id = rack, Name = name, View = view, Section = section, Design = json }, 1);

        /// <summary>Las dos vistas de un rack, con el mismo diseño.</summary>
        private static List<ProjectVariableScanEntry> Views(DynamicRackDesign design, string rack = RackA, string name = "Dinámico A")
            => new() { View(Json(design), rack: rack, name: name), View(Json(design), RackEmbedDocument.ViewLateral, rack, name, 0) };

        private static ProjectVariablesBatchResult Plan(ProjectVariablesDocument register, IReadOnlyList<ProjectVariableScanEntry> entries,
            IReadOnlyList<string> repairs, params ProjectVariableDraftRow[] rows)
            => ProjectVariablesBatch.Plan(Read(register), entries, new ProjectVariablesBatchRequest(rows, repairs ?? Array.Empty<string>()),
                SelectiveLinkedContext.Of(DynamicLinkedPropertyTests.Catalog));

        private static ProjectVariableDraftRow PeralteRow(string value, ProjectVariableDraftRemoval removal = ProjectVariableDraftRemoval.None)
            => new ProjectVariableDraftRow(X, false, "Peralte", value, removal);

        private static string Errors(ProjectVariablesBatchResult result) => string.Join(" | ", result.Errors.Select(error => error.Text));

        private static ProjectVariablesDocument Written(ProjectVariablesBatchResult result, ProjectVariablesDocument before)
            => result.Plan.RegistryMutation.ApplyTo(before);

        // ------------------------------------------------------------------ el barrido

        [Fact]
        public void ARackWithNoLinksTakesNoPartAndItsDesignIsNotEvenRead()
        {
            var plain = View(Json(DynamicLinkedPropertyTests.Draft().Design));
            Assert.True(plain.IsDynamic);
            Assert.Null(plain.LinkedDynamic);
            Assert.False(plain.UnreadableLinks);
            Assert.False(View("{ esto no es un diseño").UnreadableLinks); // it has no links to speak of, as before this lot

            var result = Plan(Register(), new List<ProjectVariableScanEntry> { plain }, null, PeralteRow("60"));
            Assert.True(result.IsSuccess, Errors(result));
            Assert.Empty(result.Plan.DynamicMutations);
            Assert.Empty(result.RedrawnRackIds);
        }

        [Fact]
        public void AViewWithLinksThisVersionCannotReadStopsEveryChangeThatCouldTouchIt()
        {
            var later = View(Json(Linked()).Replace("\"SchemaVersion\": \"4.0\"", "\"SchemaVersion\": \"5.0\""));
            Assert.True(later.UnreadableLinks);

            var result = Plan(Register(), new List<ProjectVariableScanEntry> { later }, null, PeralteRow("60"));
            Assert.False(result.IsSuccess);
            Assert.Contains("no puede interpretar", Errors(result));
            Assert.Empty(result.Plan.DynamicMutations);
        }

        [Fact]
        public void ViewsThatDoNotSayTheSameStopTheChange()
        {
            var with = Linked();
            var other = Linked(X, 50.0, Depth.Value, "dynamic.cell.clear@1.1");
            var withoutLinks = View(Json(DynamicLinkedPropertyTests.Draft().Design), RackEmbedDocument.ViewLateral, section: 0);

            foreach (var views in new[]
                     {
                         new List<ProjectVariableScanEntry> { View(Json(with)), View(Json(other), RackEmbedDocument.ViewLateral, section: 0) },
                         new List<ProjectVariableScanEntry> { View(Json(with)), withoutLinks },
                     })
            {
                var result = Plan(Register(), views, null, PeralteRow("60"));
                Assert.False(result.IsSuccess);
                Assert.Empty(result.Plan.DynamicMutations);
            }
        }

        // ------------------------------------------------------------------ el plan de la página «Variables»

        [Fact]
        public void ChangingAValueRedrawsEveryViewOfTheRackWithItsNewNumber()
        {
            var entries = Views(Linked()).Concat(Views(Linked(N, 3.0, "dynamic.front.levels@1"), RackB, "Dinámico B")).ToList();
            var result = Plan(Register(), entries, null, PeralteRow("60"));

            Assert.True(result.IsSuccess, Errors(result));
            Assert.Equal(new[] { RackA }, result.RedrawnRackIds); // the other one reads «N»
            var rack = Assert.Single(result.Plan.DynamicMutations);
            Assert.Equal("Dinámico A", rack.Name);
            Assert.Equal(2, rack.Destinations.Count);
            Assert.Equal(50.0, rack.Before.Pallet.Depth);
            Assert.Equal(60.0, rack.Output.Pallet.Depth);
            Assert.Equal(rack.Before.ValueLinks[Depth.Value], rack.Output.ValueLinks[Depth.Value]);
            Assert.Equal(1, result.Plan.RackCount);
            Assert.Empty(result.Plan.RackMutations);
        }

        [Fact]
        public void ACountChangesTheStructureAndTheNoticeSaysIt()
        {
            var entries = Views(Linked(N, 3.0, "dynamic.front.levels@1"));
            var register = Register();
            var row = new ProjectVariableDraftRow(N, false, "N", "4");
            var plan = VariablesDoorRules.PlanWrite(Read(register), entries, null,
                new VariablesDoorWrite(1, new SessionId(7), VariablesDoorRules.RegistryFingerprint(Read(register)),
                    new ProjectVariablesBatchRequest(new[] { row }, Array.Empty<string>()), null, null),
                SelectiveLinkedContext.Of(DynamicLinkedPropertyTests.Catalog));

            Assert.True(plan.CanWrite, plan.Reason);
            Assert.Equal(new[] { RackA }, plan.RedrawnRackIds);
            Assert.Equal(4, plan.Variables.DynamicMutations.Single().Output.Fronts[0].LoadLevels);
            var notice = Assert.Single(plan.Notices);
            Assert.Equal((RackA, "Dinámico A"), (notice.RackId, notice.Name));
            Assert.Contains("F1 pasa de 3 niveles a 4 niveles", notice.Text);
        }

        [Fact]
        public void AValueTheRackCannotTakeRefusesTheWholeDraftNamingTheRackAndTheField()
        {
            var result = Plan(Register(), Views(Linked(N, 3.0, "dynamic.front.palletsDeep@1", "dynamic.front.palletsDeep@2")), null,
                new ProjectVariableDraftRow(N, false, "N", "1"));
            Assert.False(result.IsSuccess);
            Assert.Contains("Dinámico A no se podría redibujar con este borrador", Errors(result));
            Assert.Contains("entero mayor o igual que 2", Errors(result));
            Assert.Empty(result.Plan.DynamicMutations);
        }

        [Fact]
        public void AVariableInUseIsNotDeletedAndUnlinkingAllKeepsTheNumberOfTheRack()
        {
            var entries = Views(Linked());
            var refused = Plan(Register(), entries, null, PeralteRow(null, ProjectVariableDraftRemoval.Delete));
            Assert.False(refused.IsSuccess);
            Assert.Contains("Dinámico A", Errors(refused));

            var result = Plan(Register(), entries, null, PeralteRow(null, ProjectVariableDraftRemoval.UnlinkAllAndDelete));
            Assert.True(result.IsSuccess, Errors(result));
            var rack = Assert.Single(result.Plan.DynamicMutations);
            Assert.Equal(50.0, rack.Output.Pallet.Depth);
            Assert.Empty(rack.Output.ValueLinks);
            Assert.Single(rack.Before.ValueLinks); // the design of the plan is a copy
            Assert.DoesNotContain(Written(result, Register()).Variables, variable => variable.VariableId == X);
        }

        [Fact]
        public void ABrokenLinkIsShownAndRepairingItKeepsTheNumberAndTheOtherLinks()
        {
            var design = Linked(X, 50.0, Depth.Value);
            design.ValueLinks["dynamic.front.levels@1"] = Linked(N, 3.0, "dynamic.front.levels@1").ValueLinks["dynamic.front.levels@1"];
            var entries = Views(design);
            var register = G9ContractTestSupport.Registry(LinkedNumberTests.NumberJson(N, "N", 3.0)); // «Peralte» is not in the drawing

            var workspace = ProjectVariablesWorkspace.Build(Read(register), entries, SelectiveLinkedContext.Of(DynamicLinkedPropertyTests.Catalog));
            var broken = Assert.Single(workspace.BrokenBindings);
            Assert.Equal((RackA, "Dinámico A", Depth.Value, 50.0), (broken.RackId, broken.RackName, broken.PropertyId, broken.StoredLiteral));
            Assert.Equal(new[] { Depth.Value }, broken.RepairBatch.Bindings.Select(link => link.PropertyId));
            Assert.Equal(new[] { "Dinámico A" }, workspace.Variables.Single().Consumers.Select(consumer => consumer.RackName));

            var result = Plan(register, entries, new[] { RackA });
            Assert.True(result.IsSuccess, Errors(result));
            var rack = Assert.Single(result.Plan.DynamicMutations);
            Assert.Equal(50.0, rack.Output.Pallet.Depth);
            Assert.Equal(new[] { "dynamic.front.levels@1" }, rack.Output.ValueLinks.Keys);
            Assert.Equal(Depth, Assert.Single(result.Plan.PlanReadSet.RepairDecisionObservations).PropertyId);

            var commit = Commit(result.Plan, register, entries);
            Assert.False(commit.IsBlocked, commit.Error);
            // The variable came back before the write: there is nothing to repair any more.
            Assert.True(Commit(result.Plan, Register(), entries).IsBlocked);
        }

        [Fact]
        public void TheClassicWindowOfVariablesDoesNotWriteADinamicoAndSaysWhereItIsDone()
        {
            var entries = Views(Linked());
            var id = VariableId.Parse(X);
            foreach (var refused in new[]
                     {
                         ProjectVariableMutationPreflight.ChangeDefinition(Register(), id, VariableDefinition.Literal(60.0), entries),
                         ProjectVariableMutationPreflight.UnlinkAllAndDelete(Register(), id, entries),
                     })
            {
                Assert.False(refused.IsSuccess);
                Assert.Contains("«Dinámico A» es Dinámico", refused.Error);
                Assert.Contains("página «Variables»", refused.Error);
            }

            Assert.False(ProjectVariableMutationPreflight.Delete(Register(), id, entries).IsSuccess);
        }

        /// <summary>Esa ventana enseña también los vínculos rotos de un Dinámico: al repararlos dice dónde se hace, y no que el rack no está.</summary>
        [Fact]
        public void TheClassicWindowOfVariablesSaysWhereABrokenDinamicoIsRepaired()
        {
            var register = G9ContractTestSupport.Registry(LinkedNumberTests.NumberJson(N, "N", 3.0)); // «Peralte» no está en el dibujo
            foreach (var confirmed in new[] { false, true })
            {
                var refused = ProjectVariableMutationPreflight.RepairBrokenRack(register, RackA, Views(Linked()), confirmed);
                Assert.False(refused.IsSuccess);
                Assert.Contains("«Dinámico A» es Dinámico: haz el cambio en la página «Variables»", refused.Error);
            }
        }

        /// <summary>
        /// 48 in escritas en milímetros (1219.2/25.4) dan 48.00000000000001, que el rack no distingue de las que tiene. No es un cambio: si lo
        /// fuera, lo sería siempre, y ni el rack ni ningún otro cambio de variables se podrían escribir.
        /// </summary>
        [Fact]
        public void ADepthTheRackCannotTellFromItsOwnIsNotAChange()
        {
            var almost = 1219.2 / 25.4;
            Assert.NotEqual(48.0, almost);
            var draft = DynamicLinkedPropertyTests.Draft();
            Assert.Equal(48.0, draft.PalletDepth);
            DynamicLinkedPropertyTests.Link(draft, X, almost, Depth.Value);

            var values = DynamicEffectiveDesign.ResolveDocument(draft.Design, Register(x: almost), DynamicLinkedPropertyTests.Catalog);
            Assert.True(values.IsSuccess, values.Error);
            Assert.False(values.Changed);

            // Y cambiar la variable a ese valor se escribe: el plan es el mismo al confirmarlo.
            var entries = Views(Linked(X, 48.0, Depth.Value));
            var result = Plan(Register(x: 48.0), entries, null, PeralteRow("=1219.2/25.4"));
            Assert.True(result.IsSuccess, Errors(result));
            var commit = Commit(result.Plan, Register(x: 48.0), entries);
            Assert.False(commit.IsBlocked, commit.Error);
        }

        [Fact]
        public void AVariableDoesNotChangeThePostOfARackWhosePostIsNotInTheCatalog()
        {
            var design = Linked();
            design.HeaderPostCatalogId = "POSTE_QUE_NO_ESTA";
            var values = DynamicEffectiveDesign.ResolveDocument(design, Register(x: 61.0), DynamicLinkedPropertyTests.Catalog);
            Assert.False(values.IsSuccess);
            Assert.Equal("El poste «POSTE_QUE_NO_ESTA» del rack no está en el catálogo, y una variable no cambia el poste de un rack. "
                         + "Elige antes un poste del catálogo en su editor.", values.Error);
            Assert.DoesNotContain("se usa", values.Error);
        }

        // ------------------------------------------------------------------ lo que se comprueba al escribir

        private static RegistryCommitPreparation Commit(MutationPlan plan, ProjectVariablesDocument register, IReadOnlyList<ProjectVariableScanEntry> entries)
            => RegistryCommit.Prepare(plan, Read(register), entries, DynamicLinkedPropertyTests.Catalog);

        [Fact]
        public void TheWriteIsMadeOnlyOverTheRackThePlanWasMadeFrom()
        {
            var entries = Views(Linked());
            var result = Plan(Register(), entries, null, PeralteRow("60"));
            Assert.True(RegistryCommit.RequiresReread(result.Plan));

            var same = Commit(result.Plan, Register(), entries);
            Assert.True(same.IsReady, same.Error);

            var touched = Linked();
            touched.Pallet.Height += 1.0;
            Assert.True(Commit(result.Plan, Register(), Views(touched)).IsBlocked);
            Assert.True(Commit(result.Plan, Register(), new List<ProjectVariableScanEntry>()).IsBlocked);
            Assert.True(Commit(result.Plan, Register(x: 51.0), entries).IsBlocked);
        }

        [Fact]
        public void TheDraftOfTheWindowIsWrittenOnlyWithTheNumbersItsVariablesGiveNow()
        {
            var design = Linked(X, 50.0, Depth.Value, "dynamic.cell.clear@1.1", "dynamic.cell.clear@1.2");
            string Refusal(ProjectVariablesReadResult register, bool newRack = false)
                => RackDoorRules.DynamicWriteRefusal(design, register, DynamicLinkedPropertyTests.Catalog, newRack);

            Assert.Null(Refusal(Read(Register())));
            Assert.Null(RackDoorRules.DynamicWriteRefusal(DynamicLinkedPropertyTests.Draft().Design, null, DynamicLinkedPropertyTests.Catalog));

            var moved = Refusal(Read(Register(x: 60.0)));
            Assert.Equal("Los valores de lo que gobierna la profundidad de tarima, el claro libre de F1 · N1 y el claro libre de F1 · N2 cambiaron", moved.Split(" desde que")[0]);
            Assert.Contains("no se escribió nada. Cierra el editor", moved);
            Assert.EndsWith("desde que se abrió el borrador: no se insertó nada. Pulsa «Volver a abrir» para seguir con los de ahora.", Refusal(Read(Register(x: 60.0)), newRack: true));
            Assert.Contains("no existe en este dibujo", Refusal(ProjectVariablesReadResult.Absent()));
            Assert.EndsWith(" No se escribió nada.", Refusal(ProjectVariablesReadResult.Unreadable("El registro no se puede leer.")));
        }

        // ------------------------------------------------------------------ la cubicación

        [Fact]
        public void TheBomOfALinkedRackNeedsViewsThatAgree()
        {
            var entries = Views(Linked());
            Assert.True(BomAuthoredAuthority.Resolve(RackA, entries).IsSuccess);

            var divergent = new[] { entries[0], View(Json(DynamicLinkedPropertyTests.Draft().Design), RackEmbedDocument.ViewLateral, section: 0) };
            Assert.Equal(BomAuthorityOutcome.DivergentSiblings, BomAuthoredAuthority.Resolve(RackA, divergent).Outcome);
            Assert.Equal(BomAuthorityOutcome.DivergentSiblings, BomAuthoredAuthority.Resolve(RackA, divergent.Reverse().ToList()).Outcome);

            var later = View(Json(Linked()).Replace("\"SchemaVersion\": \"4.0\"", "\"SchemaVersion\": \"5.0\""), RackEmbedDocument.ViewLateral, section: 0);
            Assert.Equal(BomAuthorityOutcome.UnreadableSibling, BomAuthoredAuthority.Resolve(RackA, new[] { entries[0], later }).Outcome);

            // With no links nothing is demanded, as before: two views that differ are quoted from the first one.
            var plain = DynamicLinkedPropertyTests.Draft();
            var other = DynamicLinkedPropertyTests.Draft(fronts: 3);
            Assert.True(BomAuthoredAuthority.Resolve(RackA, new[] { View(Json(plain.Design)), View(Json(other.Design), section: 0) }).IsSuccess);
        }

        [Fact]
        public void TheFailureOfALinkSaysItsFieldAndItsVariableToTheBom()
        {
            var resolution = DynamicEffectiveDesign.ResolveDocument(Linked(), null, DynamicLinkedPropertyTests.Catalog);
            Assert.False(resolution.IsSuccess);
            Assert.Equal((Depth.Value, X), (resolution.FailedProperty, resolution.FailedVariable));
            Assert.Contains("«Profundidad de tarima»", resolution.Error);

            var moved = DynamicEffectiveDesign.ResolveDocument(Linked(), Register(x: 60.0), DynamicLinkedPropertyTests.Catalog);
            Assert.Equal(60.0, moved.Design.Pallet.Depth);
            Assert.Equal(new[] { Depth }, moved.Moved);
        }

        // ------------------------------------------------------------------ la biblioteca y el editor clásico

        [Fact]
        public void ADesignOfTheLibraryHasTheNumbersAndNoLinks()
        {
            var path = Path.Combine(Path.GetTempPath(), "rackcad-l15-" + Guid.NewGuid().ToString("N") + ".rackcad.json");
            try
            {
                var store = new RackProjectStore();
                var drawn = store.Deserialize(Json(Linked())); // a project of the drawing, on the line of the links
                store.Save(RackProject.ForDynamic(drawn.DynamicDesign).WithSourceMetadataFrom(drawn), path);
                var text = File.ReadAllText(path);
                Assert.DoesNotContain("PropertyValues", text);
                Assert.Contains("\"SchemaVersion\": \"2.0\"", text);
                Assert.Equal(50.0, store.Load(path).DynamicDesign.Pallet.Depth);
                Assert.Single(drawn.DynamicDesign.ValueLinks); // the rack of the drawing keeps its link

                // A file somebody wrote with links opens with its numbers and without them.
                File.WriteAllText(path, Json(Linked()));
                var loaded = store.Load(path).DynamicDesign;
                Assert.Equal(50.0, loaded.Pallet.Depth);
                Assert.Empty(loaded.ValueLinks);
            }
            finally
            {
                File.Delete(path);
            }
        }

        [Fact]
        public void TheClassicEditorDoesNotOpenARackItWouldLeaveWithoutItsLinks()
        {
            Assert.Contains("ventana RackCad", DynamicEffectiveDesign.ClassicEditNotice(Json(Linked())));
            Assert.Null(DynamicEffectiveDesign.ClassicEditNotice(Json(DynamicLinkedPropertyTests.Draft().Design)));
            Assert.Null(DynamicEffectiveDesign.ClassicEditNotice("{ esto no es un diseño"));
            Assert.Null(DynamicEffectiveDesign.ClassicEditNotice(null));
        }

        // ------------------------------------------------------------------ las plantillas

        private static TemplateRackSource Source(DynamicRackDesign design)
            => new TemplateRackSource(RackA, "Dinámico A", Json(design), RackEmbedDocument.KindDynamic);

        private static TemplatesWritePlan Template(DynamicRackDesign design, ProjectVariablesDocument register, double height, bool keep = false)
        {
            var catalog = DynamicLinkedPropertyTests.Catalog;
            var templates = DrawingTemplatesRegister.Parse(DrawingTemplatesRegister.Empty.With(new[] { SelectiveTemplateFixtures.Template("t1", "Reforzada", 240.0) }));
            var racks = new[] { Source(design) };
            var read = DrawingTemplatesRules.Read(templates, racks, Read(register), catalog);
            return DrawingTemplatesRules.PlanWrite(templates, racks, Read(register), catalog,
                new TemplatesDoorWrite(7, new SessionId(1), read.Fingerprint, SelectiveTemplateFixtures.Template("t1", "Reforzada", height), keep ? new[] { RackA } : null));
        }

        [Fact]
        public void ANewVersionOfATemplateKeepsTheLinksOfTheRackAndItsNumbers()
        {
            var design = Linked(X, 50.0, Depth.Value, "dynamic.cell.clear@1.1");
            design.CabeceraTemplate = SelectiveTemplateFixtures.Template("t1", "Reforzada", 240.0);
            foreach (var keep in new[] { false, true })
            {
                var plan = Template(design, Register(), 264.0, keep);
                Assert.True(plan.CanWrite, plan.Reason);
                var written = plan.Racks.Single().Dynamic.Design;
                Assert.Equal(design.ValueLinks.OrderBy(link => link.Key), written.ValueLinks.OrderBy(link => link.Key));
                Assert.Equal(50.0, written.Pallet.Depth);
                Assert.Equal(keep, written.CabeceraTemplate == null);
                Assert.Null(RackDoorRules.DynamicWriteRefusal(written, Read(Register()), DynamicLinkedPropertyTests.Catalog));
            }

            // Its variable is not in the drawing: the rack cannot be read, so the page names it and does not write it.
            var none = G9ContractTestSupport.Registry(LinkedNumberTests.NumberJson(N, "N", 3.0));
            var read = DrawingTemplatesRules.Read(DrawingTemplatesRegister.Empty, new[] { Source(design) }, Read(none), DynamicLinkedPropertyTests.Catalog);
            Assert.Contains("«Dinámico A»", read.Notice);
        }

        [Fact]
        public void AVariableThatChangesTheLevelsOfARackWithATemplateKeepsTheTemplate()
        {
            var design = Linked(N, 3.0, "dynamic.front.levels@1", "dynamic.front.levels@2");
            design.CabeceraTemplate = SelectiveTemplateFixtures.Template("t1", "Reforzada", 480.0);
            var result = Plan(Register(), Views(design), null, new ProjectVariableDraftRow(N, false, "N", "4"));
            Assert.True(result.IsSuccess, Errors(result));
            var output = result.Plan.DynamicMutations.Single().Output;
            Assert.All(output.Fronts, front => Assert.Equal(4, front.LoadLevels));
            Assert.Equal("t1", output.CabeceraTemplate.Id);
            Assert.Equal(480.0, output.CabeceraTemplate.Cabecera.Height);
        }
    }
}
