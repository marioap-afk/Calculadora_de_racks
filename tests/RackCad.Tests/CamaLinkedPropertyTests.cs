using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using RackCad.Application.Catalogs;
using RackCad.Application.Persistence;
using RackCad.Application.ProjectVariables;
using RackCad.Application.Systems.Dynamic;
using RackCad.Application.Systems.Selective;
using RackCad.Application.VentanaRackCad;
using RackCad.Application.Workspace;
using RackCad.Domain.Systems.FlowBed;
using Xunit;
using static RackCad.Tests.PostPeralteCommitFixture;

namespace RackCad.Tests
{
    /// <summary>
    /// I-74 Lote 20 (ADR-0064): los seis campos de una cama suelta gobernados por variables. Lo que da cada variable, lo que la cama no admite, los
    /// campos que no aplican a una Pushback, el rack dentro del dibujo y la biblioteca.
    /// </summary>
    public class CamaLinkedPropertyTests
    {
        private const string N = Y;
        private const string RackA = G9ContractTestSupport.RackA;
        private const string RackB = G9ContractTestSupport.RackB;
        private const string Small = FlowBedDefaults.RollerId; // 1.9 in: el paso minimo es 2
        private const string Big = "RODILLO_DE_TUBO_DE_2.5_CALIBRE_14"; // 2.5 in: 3

        private static readonly RackCatalog Catalog = JsonRackCatalogProvider.FromBaseDirectory().Load();

        internal static FlowBedConfiguration Bed(FlowBedType type = FlowBedType.Dynamic) => new FlowBedConfiguration
        {
            BedType = type, LaneDepth = 96.0, PalletDepth = 48.0, RollerId = Small,
        };

        private static CamaDraftEditor Draft(FlowBedConfiguration bed = null) => new CamaDraftEditor(Catalog, bed ?? Bed(), "Cama A");

        private static LinkedPropertyEditState To(string variable)
        {
            Assert.True(VariableId.TryParse(variable, out var id));
            return LinkedPropertyEditState.Reference(1.0, id);
        }

        /// <summary>Lo que hace la ventana: pregunta si el campo admite el vinculo y, si lo admite, lo pone; null, o por que no.</summary>
        private static string TryLink(CamaDraftEditor draft, string variable, double value, PropertyId property)
            => draft.RefusalOf(new[] { property }, To(variable), value) ?? draft.Change(() => draft.SetSource(new[] { property }, To(variable), value, "V"));

        private static CamaDraftEditor Link(CamaDraftEditor draft, string variable, double value, PropertyId property)
        {
            Assert.Null(TryLink(draft, variable, value, property));
            Assert.True(draft.IsLinked(property));
            return draft;
        }

        private static ProjectVariablesDocument Lengths(double x) => G9ContractTestSupport.Registry(G9ContractTestSupport.Literal(X, "V", x));

        private static ProjectVariablesDocument Choice(VariableType type, string text) => G9ContractTestSupport.Registry(LinkedChoiceTests.ChoiceJson(X, "V", type, text));

        private static EffectiveDesignResult<FlowBedConfiguration> Resolve(FlowBedConfiguration bed, ProjectVariablesDocument register)
            => CamaEffectiveDesign.Resolve(bed, ProjectVariablesReadResult.Readable(register), Catalog);

        private static string Json(FlowBedConfiguration bed) => new FlowBedConfigurationStore().Serialize(bed);

        private static FlowBedConfiguration RoundTrip(FlowBedConfiguration bed) => new FlowBedConfigurationStore().Deserialize(Json(bed));

        // ------------------------------------------------------------------ los campos

        [Fact]
        public void TheCatalogueHasTheSixFieldsOfTheEditor()
        {
            var rows = CamaLinkedProperties.Catalogue;
            Assert.Equal(new[] { "cama.type", "cama.roller", "cama.length", "cama.palletDepth", "cama.rollerPitch", "cama.brakes" }, rows.Select(row => row.PropertyId.Value));
            Assert.All(rows, row => Assert.Equal(row.Text.Title, SelectiveLinkedPropertyLabels.Title(row.PropertyId)));
            Assert.All(rows, row => Assert.True(row.Place == null && row.ElementKind == null));
            Assert.Equal(rows.Count, rows.Select(row => row.Text.Order).Distinct().Count());
            Assert.True(rows.Min(row => row.Text.Order) > CantileverLinkedProperties.Catalogue.Max(row => row.Text.Order));
        }

        [Fact]
        public void EveryFieldTakesWhatItsVariableGivesAndKeepsItInTheDrawing()
        {
            var cases = new (PropertyId Property, ProjectVariablesDocument Register, Func<FlowBedConfiguration, object> Read, object Given)[]
            {
                (CamaLinkedProperties.Type, Choice(VariableType.ChoiceBedType, "Pushback"), bed => bed.BedType, FlowBedType.Pushback),
                (CamaLinkedProperties.Roller, Choice(VariableType.ChoiceRoller, Big), bed => bed.RollerId, Big),
                (CamaLinkedProperties.Length, Lengths(120.5), bed => bed.LaneDepth, 120.5),
                (CamaLinkedProperties.PalletDepth, Lengths(40.0), bed => bed.PalletDepth, 40.0),
                (CamaLinkedProperties.RollerPitch, Lengths(4.0), bed => bed.RollerPitchOverride, 4.0),
                (CamaLinkedProperties.Brakes, G9ContractTestSupport.Registry(LinkedNumberTests.NumberJson(X, "V", 6.0)), bed => bed.BrakeEveryRollers, 6),
            };
            Assert.Equal(CamaLinkedProperties.All, cases.Select(item => item.Property));
            foreach (var (property, register, read, given) in cases)
            {
                // El vinculo se guarda con el numero de antes, y al leer el dibujo el campo toma lo que la variable da ahora.
                var bed = Bed();
                var before = read(bed);
                bed.ValueLinks[property.Value] = LinkTextOf(property);
                var stored = RoundTrip(bed);
                Assert.Equal(before, read(stored));
                Assert.Equal(bed.ValueLinks, stored.ValueLinks);

                var result = Resolve(stored, register);
                Assert.True(result.IsSuccess, property.Value + ": " + result.Error);
                Assert.True(result.Changed, property.Value);
                Assert.Equal(given, read(result.Design));
                Assert.Equal(bed.ValueLinks, result.Design.ValueLinks);
                Assert.Equal(before, read(stored)); // el leido no se toca
            }
        }

        // El vinculo de un campo con X, escrito como lo escribe el borrador.
        internal static string LinkTextOf(PropertyId property)
        {
            var draft = Draft();
            var now = draft.ValueOf(property).GetValueOrDefault();
            Assert.Null(draft.Change(() => draft.SetSource(new[] { property }, To(X), now == 0.0 ? 3.0 : now, "V")));
            return draft.Snapshot().ValueLinks[property.Value];
        }

        [Fact]
        public void WhatTheCamaDoesNotAdmitIsRefusedWithItsReason()
        {
            // Lo que una variable no puede dar a un campo se sabe al resolver el dibujo, y no se abre ni se escribe nada.
            string Given(PropertyId property, ProjectVariablesDocument register)
            {
                var bed = Bed();
                bed.ValueLinks[property.Value] = LinkTextOf(property);
                var result = Resolve(bed, register);
                Assert.False(result.IsSuccess, property.Value);
                return result.Error;
            }

            Assert.Contains("mayor que cero", Given(CamaLinkedProperties.Length, Lengths(0.0)));
            Assert.Contains("mayor que cero", Given(CamaLinkedProperties.PalletDepth, Lengths(0.0)));
            Assert.Contains("número entero de pulgadas", Given(CamaLinkedProperties.RollerPitch, Lengths(2.5)));
            Assert.Contains("mínimo 2 in", Given(CamaLinkedProperties.RollerPitch, Lengths(1.0)));
            Assert.Contains("entero", Given(CamaLinkedProperties.Brakes, G9ContractTestSupport.Registry(LinkedNumberTests.NumberJson(X, "V", 1.5))));

            // Y lo que la ventana dice al escribirlo en el campo.
            Assert.Contains("mínimo 2 in", TryLink(Draft(), X, 1.0, CamaLinkedProperties.RollerPitch));
            Assert.Contains("«Tipo de cama»", TryLink(Draft(), X, ChoiceCodes.Of("OTRO"), CamaLinkedProperties.Type));
            Assert.NotNull(TryLink(Draft(), X, ChoiceCodes.Of("RODILLO_QUE_NO_ESTA"), CamaLinkedProperties.Roller));

            // El rodillo de la variable no cabe en el paso escrito a mano, y al reves; el que ya estaba se queda.
            var narrow = Bed();
            narrow.RollerPitchOverride = 2.0;
            Assert.Contains("cambia antes el paso", TryLink(Draft(narrow), X, ChoiceCodes.Of(Big), CamaLinkedProperties.Roller));
            var linked = Link(Draft(), X, 2.0, CamaLinkedProperties.RollerPitch);
            string error = null;
            error = linked.Change(() => error = linked.SetRoller(Big)) ?? error;
            Assert.NotNull(error);
            Assert.Equal(Small, linked.RollerId);
            Assert.True(linked.IsLinked(CamaLinkedProperties.RollerPitch));
        }

        /// <summary>A una Pushback no le aplican la tarima ni los frenos: conserva su valor y tambien su vinculo, como cuando se cambia a mano.</summary>
        [Fact]
        public void APushbackKeepsTheLinksOfWhatDoesNotApplyToIt()
        {
            var draft = Link(Draft(), X, 40.0, CamaLinkedProperties.PalletDepth);
            Link(draft, N, 6.0, CamaLinkedProperties.Brakes);
            Assert.Null(draft.Change(() => draft.PutBedType(FlowBedType.Pushback)));
            Assert.Null(draft.Notice);
            Assert.Equal((40.0, 6, 2), (draft.PalletDepth, draft.BrakeEveryRollers, draft.Snapshot().ValueLinks.Count));
            Assert.Empty(draft.Layout().Brakes);
            Assert.Null(draft.Change(() => draft.PutBedType(FlowBedType.Dynamic)));
            Assert.NotEmpty(draft.Layout().Brakes);

            // Una Pushback sin tarima que una variable hace Dinamica toma la de siempre, y se dice.
            var empty = Bed(FlowBedType.Pushback);
            empty.PalletDepth = 0.0;
            var dynamic = Link(Draft(empty), X, ChoiceCodes.Of("Dynamic"), CamaLinkedProperties.Type);
            Assert.True(dynamic.PalletDepth > 0.0);
            Assert.NotNull(dynamic.Notice);
        }

        [Fact]
        public void RestoreTakesOnlyWhatIsWrittenByHand()
        {
            var bed = Bed();
            bed.BrakeEveryRollers = 5;
            var draft = Link(Draft(bed), X, 4.0, CamaLinkedProperties.RollerPitch);
            Assert.Equal((false, true), (draft.HasPitchByHand, draft.HasBrakesByHand));
            Assert.Single(draft.Restore(pitch: true, brakes: true));
            Assert.Equal((4.0, null), (draft.RollerPitch, draft.BrakeEveryRollers));
        }

        [Fact]
        public void ANumberWrittenByHandTakesTheVariableAway()
        {
            var draft = Link(Draft(), X, 120.0, CamaLinkedProperties.Length);
            Assert.Equal(2, CamaDraftRules.ChangedFields(Link(Draft(), N, 50.0, CamaLinkedProperties.PalletDepth).Snapshot(), draft.Snapshot()));
            Assert.Null(draft.Change(() => draft.SetSource(new[] { CamaLinkedProperties.Length }, LinkedPropertyEditState.Literal(100.0), 100.0)));
            Assert.Empty(draft.Snapshot().ValueLinks);
            Assert.Equal(100.0, draft.LaneDepth);
            Assert.Equal(1, CamaDraftRules.ChangedFields(draft.Snapshot(), Bed()));
            Assert.Equal(0, CamaDraftRules.ChangedFields(Bed(), Bed()));
        }

        // ------------------------------------------------------------------ dentro del dibujo

        private static ProjectVariableScanEntry View(string json, string rack = RackA, string name = "Cama A")
            => ProjectVariableScanProjection.Project(rack.Substring(0, 4) + "-cama",
                new RackEmbedDocument { Kind = RackEmbedDocument.KindCama, Id = rack, Name = name, Section = -1, Design = json }, 1);

        private static ProjectVariablesBatchResult Plan(ProjectVariablesDocument register, IReadOnlyList<ProjectVariableScanEntry> entries, IReadOnlyList<string> repairs,
            params ProjectVariableDraftRow[] rows)
            => ProjectVariablesBatch.Plan(ProjectVariablesReadResult.Readable(register), entries,
                new ProjectVariablesBatchRequest(rows, repairs ?? Array.Empty<string>()), SelectiveLinkedContext.Of(Catalog));

        private static string Errors(ProjectVariablesBatchResult result) => string.Join(" | ", result.Errors.Select(error => error.Text));

        private static FlowBedConfiguration Linked(double value = 96.0) => Link(Draft(), X, value, CamaLinkedProperties.Length).Snapshot();

        [Fact]
        public void ChangingAValueRedrawsOnlyTheCamasThatReadIt()
        {
            var plain = View(Json(Bed()), RackB, "Cama B");
            Assert.True(plain.HoldsItsLinks);
            Assert.Null(plain.LinkedDesign);

            var entries = new List<ProjectVariableScanEntry> { View(Json(Linked())), plain };
            var result = Plan(Lengths(96.0), entries, null, new ProjectVariableDraftRow(X, false, "V", "120"));
            Assert.True(result.IsSuccess, Errors(result));
            Assert.Equal(new[] { RackA }, result.RedrawnRackIds);
            var rack = Assert.Single(result.Plan.LinkedMutations);
            Assert.Equal(("Cama A", 1), (rack.Name, rack.Destinations.Count));
            Assert.Equal((96.0, 120.0), (rack.Before.Cama.LaneDepth, rack.Output.Cama.LaneDepth));
            Assert.Equal(rack.Before.Cama.ValueLinks, rack.Output.Cama.ValueLinks);

            RegistryCommitPreparation Commit(FlowBedConfiguration now, double value = 96.0)
                => RegistryCommit.Prepare(result.Plan, ProjectVariablesReadResult.Readable(Lengths(value)), new[] { View(Json(now)), plain }, Catalog);
            Assert.True(Commit(Linked()).IsReady, Commit(Linked()).Error);
            var touched = Linked();
            touched.PalletDepth = 40.0;
            Assert.True(Commit(touched).IsBlocked);
            Assert.True(Commit(Linked(), 97.0).IsBlocked);

            // Un valor que la cama no admite no se escribe, y se dice de que cama es.
            Assert.Contains("Cama A", Errors(Plan(Lengths(96.0), entries, null, new ProjectVariableDraftRow(X, false, "V", "0"))));
        }

        [Fact]
        public void ANewTypeIsSaidBeforeItIsWritten()
        {
            var bed = Link(Draft(), X, ChoiceCodes.Of("Dynamic"), CamaLinkedProperties.Type).Snapshot();
            var read = ProjectVariablesReadResult.Readable(Choice(VariableType.ChoiceBedType, "Dynamic"));
            var plan = VariablesDoorRules.PlanWrite(read, new[] { View(Json(bed)) }, null,
                new VariablesDoorWrite(1, new SessionId(7), VariablesDoorRules.RegistryFingerprint(read),
                    new ProjectVariablesBatchRequest(new[] { new ProjectVariableDraftRow(X, false, "V", "Pushback", Type: VariableType.ChoiceBedType) }, Array.Empty<string>()), null, null),
                SelectiveLinkedContext.Of(Catalog));
            Assert.True(plan.CanWrite, plan.Reason);
            Assert.Contains("pasa de Dinámica a Pushback, sin frenos", Assert.Single(plan.Notices).Text);
        }

        [Fact]
        public void UnlinkingAllAndRepairingKeepTheNumberOfTheCama()
        {
            var entries = new[] { View(Json(Linked())) };
            Assert.Contains("Cama A", Errors(Plan(Lengths(96.0), entries, null, new ProjectVariableDraftRow(X, false, "V", null, ProjectVariableDraftRemoval.Delete))));
            var result = Plan(Lengths(96.0), entries, null, new ProjectVariableDraftRow(X, false, "V", null, ProjectVariableDraftRemoval.UnlinkAllAndDelete));
            Assert.True(result.IsSuccess, Errors(result));
            var rack = Assert.Single(result.Plan.LinkedMutations);
            Assert.Equal((96.0, 0), (rack.Output.Cama.LaneDepth, rack.Output.Cama.ValueLinks.Count));

            var register = G9ContractTestSupport.Registry(G9ContractTestSupport.Literal(N, "W", 3.0)); // «V» no esta en el dibujo
            var broken = Assert.Single(ProjectVariablesWorkspace.Build(ProjectVariablesReadResult.Readable(register), entries, SelectiveLinkedContext.Of(Catalog)).BrokenBindings);
            Assert.Equal(("Cama A", "cama.length", 96.0), (broken.RackName, broken.PropertyId, broken.StoredLiteral));
            var repaired = Plan(register, entries, new[] { RackA });
            Assert.True(repaired.IsSuccess, Errors(repaired));
            Assert.Empty(Assert.Single(repaired.Plan.LinkedMutations).Output.Cama.ValueLinks);
        }

        [Fact]
        public void TheDoorTheBomAndTheClassicEditorKnowTheLinks()
        {
            var bed = Linked();
            Assert.Null(RackDoorRules.CamaWriteRefusal(bed, ProjectVariablesReadResult.Readable(Lengths(96.0)), Catalog));
            Assert.Null(RackDoorRules.CamaWriteRefusal(Bed(), null, Catalog));
            Assert.Contains("la profundidad de la cama cambió", RackDoorRules.CamaWriteRefusal(bed, ProjectVariablesReadResult.Readable(Lengths(97.0)), Catalog));
            Assert.Contains("no existe en este dibujo", RackDoorRules.CamaWriteRefusal(bed, ProjectVariablesReadResult.Absent(), Catalog));

            var missing = CamaEffectiveDesign.ResolveDocument(bed, null, Catalog);
            Assert.Equal((false, "cama.length", X), (missing.IsSuccess, missing.FailedProperty, missing.FailedVariable));
            Assert.Equal(97.0, CamaEffectiveDesign.ResolveDocument(bed, Lengths(97.0), Catalog).Design.LaneDepth);

            Assert.Contains("ventana RackCad", DynamicEffectiveDesign.ClassicEditNotice(Json(bed), RackEmbedDocument.KindCama));
            Assert.Null(DynamicEffectiveDesign.ClassicEditNotice(Json(Bed()), RackEmbedDocument.KindCama));

            var open = CamaDoorRules.AnswerForOpen(1, RackA, RackEmbedDocument.KindCama, "Cama A", null, -1, Json(bed));
            Assert.True(open.Opens, open.Reason);
            Assert.Equal(bed.ValueLinks, open.Document().ToDomain().ValueLinks);
        }

        [Fact]
        public void AVersionThatDoesNotKnowTheLinksDoesNotReadTheCamaAndOneWithoutThemIsTheSameAsBefore()
        {
            var linked = Json(Linked());
            Assert.Contains("\"PropertyValues\"", linked);
            Assert.Contains("\"SchemaVersion\":\"2.0\"", linked);
            var plain = Json(Bed());
            Assert.Contains("\"SchemaVersion\":\"1.0\"", plain);
            foreach (var word in new[] { "PropertyValues", "ValueLinks", "TemplateFormulas" }) Assert.DoesNotContain(word, plain);

            var newer = View(linked.Replace("\"SchemaVersion\":\"2.0\"", "\"SchemaVersion\":\"3.0\""));
            Assert.True(newer.UnreadableLinks);

            // La linea se entra con el primer vinculo y ya no se deja; una cama que nunca tuvo conserva la suya.
            Assert.Equal("2.0", FlowBedDocument.ResolveWriteVersion("2.0", carriesLinks: false));
            Assert.Equal("2.0", FlowBedDocument.ResolveWriteVersion("1.0", carriesLinks: true));
            Assert.Equal("1.3", FlowBedDocument.ResolveWriteVersion("1.3", carriesLinks: false));
            Assert.Equal("2.4", FlowBedDocument.ResolveWriteVersion("2.4", carriesLinks: true));
            Assert.Equal("1.0", FlowBedDocument.ResolveWriteVersion(null, carriesLinks: false));
        }

        // ------------------------------------------------------------------ la biblioteca

        [Fact]
        public void AModelOfTheLibraryTakesTheVariablesOfTheDrawingWhereItOpens()
        {
            var draft = Link(Draft(), X, 120.0, CamaLinkedProperties.Length);
            Link(draft, N, 6.0, CamaLinkedProperties.Brakes);
            ProjectVariablesReadResult Register(double x, double n) => ProjectVariablesReadResult.Readable(
                G9ContractTestSupport.Registry(G9ContractTestSupport.Literal(X, "V", x), LinkedNumberTests.NumberJson(N, "N", n)));
            var options = LinkedPropertyOptions.ForCama(Register(120.0, 6.0), out var unreadable);
            Assert.Null(unreadable);
            Assert.Equal(6, options.Count);
            var capture = LinkedTemplateFormulas.Capture(draft, element => options[element]);
            Assert.Equal(new[] { "cama.brakes", "cama.length" }, capture.Formulas.Keys.OrderBy(token => token, StringComparer.Ordinal));

            var path = Path.Combine(Path.GetTempPath(), "rackcad-l20-" + Guid.NewGuid().ToString("N") + ".rackcad.json");
            try
            {
                var store = new RackProjectStore();
                // Tambien cuando viene de un dibujo que ya tenia vinculos: el archivo lo abre una version anterior, con sus numeros.
                var source = FlowBedDocument.FromDomain(draft.Snapshot());
                Assert.Equal("2.0", source.SchemaVersion);
                store.Save(RackProject.ForCama(draft.Snapshot()).WithTemplateFormulas(capture.Formulas).WithSourceFlowBed(source), path);
                Assert.DoesNotContain("PropertyValues", File.ReadAllText(path));
                var project = store.Load(path);
                Assert.Equal("1.0", project.SourceFlowBedDocument.SchemaVersion);
                Assert.Empty(project.FlowBed.ValueLinks);
                Assert.Equal(capture.Formulas, project.TemplateFormulas);
                Assert.Equal((120.0, 6), (project.FlowBed.LaneDepth, project.FlowBed.BrakeEveryRollers));

                var plan = CamaTemplateFormulas.Plan(project.FlowBed, project.TemplateFormulas, Register(100.0, 5.0), Catalog);
                Assert.Null(plan.Notice);
                Assert.Equal((100.0, 5, 2), (plan.Read.Design.LaneDepth, plan.Read.Design.BrakeEveryRollers, plan.Read.Design.ValueLinks.Count));
                Assert.Equal(120.0, project.FlowBed.LaneDepth);

                var none = CamaTemplateFormulas.Plan(project.FlowBed, project.TemplateFormulas, ProjectVariablesReadResult.Absent(), Catalog);
                Assert.Null(none.Read);
                Assert.NotNull(none.Notice);
                Assert.Null(CamaTemplateFormulas.Plan(project.FlowBed, null, Register(100.0, 5.0), Catalog));
            }
            finally
            {
                File.Delete(path);
            }
        }
    }
}
