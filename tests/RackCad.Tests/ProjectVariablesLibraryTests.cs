using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json.Nodes;
using RackCad.Application.Persistence;
using RackCad.Application.ProjectVariables;
using RackCad.Application.Systems.Selective;
using Xunit;

namespace RackCad.Tests
{
    /// <summary>
    /// I-84 (ID26): the library of variables of a client. A set of variables of one drawing is exported to a portable file and imported into the
    /// draft of another: every type travels, the references follow the keys of the drawing they land in, a name the drawing already has is never
    /// replaced, and a bad file is refused whole. The drawings here are registers written by the batch of the page, as «Actualizar» writes them,
    /// and read back by the store, as a reopened DWG is.
    /// </summary>
    public class ProjectVariablesLibraryTests
    {
        private static readonly ProjectVariablesStore Store = new ProjectVariablesStore();

        private sealed record Row(string Key, string Name, string Text, VariableType Type = VariableType.Length);

        /// <summary>A drawing written by «Actualizar» with <paramref name="rows"/>, over <paramref name="over"/> (empty by default), and read back.</summary>
        private static ProjectVariablesReadResult Drawing(ProjectVariablesReadResult over, params Row[] rows)
        {
            over ??= ProjectVariablesReadResult.Absent();
            var existing = Targets(over);
            var keyed = existing.Select(t => (t.Key, t.Name)).Concat(rows.Select(r => (r.Key, r.Name))).ToList();
            var draft = existing.Select(t => new ProjectVariableDraftRow(t.Key, false, t.Name, null, Type: t.Type))
                .Concat(rows.Select(r => new ProjectVariableDraftRow(r.Key, true, r.Name, ProjectVariableFormulaText.Encode(r.Text, keyed), Type: r.Type))).ToList();
            return Written(over, draft);
        }

        private static ProjectVariablesReadResult Written(ProjectVariablesReadResult over, IReadOnlyList<ProjectVariableDraftRow> draft)
        {
            var plan = ProjectVariablesBatch.Plan(over, Array.Empty<ProjectVariableScanEntry>(), new ProjectVariablesBatchRequest(draft, Array.Empty<string>()));
            Assert.True(plan.IsSuccess, string.Join(" | ", plan.Errors.Select(e => e.Text)));
            var reread = Store.Deserialize(Store.Serialize(plan.Plan.RegistryMutation.Replacement));
            Assert.Equal(ProjectVariablesReadOutcome.Readable, reread.Outcome);
            return reread;
        }

        /// <summary>The variables of a drawing as the draft of the page has them: key, name, type and key form.</summary>
        private static IReadOnlyList<LibraryTargetRow> Targets(ProjectVariablesReadResult read)
        {
            var variables = read.Document?.ToProjectVariables() ?? Array.Empty<ProjectVariable>();
            var keyed = variables.Select(v => (v.Id.Value, v.Name)).ToList();
            return variables.Select(v => new LibraryTargetRow(v.Id.Value, v.Name, v.Type, ProjectVariableFormulaText.FromDefinition(v.Definition, keyed, v.Type))).ToList();
        }

        private static IReadOnlyList<ProjectVariable> Variables(ProjectVariablesReadResult read) => read.Document.ToProjectVariables();

        private static ProjectVariable Named(ProjectVariablesReadResult read, string name) => Variables(read).Single(v => v.Name == name);

        /// <summary>The value of each variable of a drawing, by name.</summary>
        private static IReadOnlyDictionary<string, double> Values(ProjectVariablesReadResult read)
            => ProjectVariablesWorkspace.Build(read, Array.Empty<ProjectVariableScanEntry>(), SelectiveLinkedContext.WithoutProducts).Variables
                .ToDictionary(v => v.Name, v => v.EvaluatedValue);

        /// <summary>Imports the plan into the drawing as the page does: new rows in the draft, then one «Actualizar».</summary>
        private static ProjectVariablesReadResult Imported(ProjectVariablesReadResult into, LibraryImportPlan plan)
        {
            Assert.True(plan.CanApply, string.Join(" | ", plan.Errors));
            var n = 0;
            var rows = plan.Rows(() => "importada-" + (++n));
            var draft = Targets(into).Select(t => new ProjectVariableDraftRow(t.Key, false, t.Name, null, Type: t.Type))
                .Concat(rows.Select(r => new ProjectVariableDraftRow(r.Key, true, r.Name, r.KeyForm, Type: r.Type))).ToList();
            return Written(into, draft);
        }

        /// <summary>A client's set: a length, a number with its unit, a formula of both, a yes/no, a condition, a list and a text.</summary>
        private static ProjectVariablesReadResult Client()
            => Drawing(null,
                new Row("a", "Holgura", "4"),
                new Row("b", "Altura tarima", "1.2[m]"),
                new Row("c", "Altura nivel", "=Holgura + Altura tarima"),
                new Row("d", "Con refuerzo", "1", VariableType.Boolean),
                new Row("e", "Alto", "=Altura nivel > 40", VariableType.Boolean),
                new Row("f", "Cotas", "Standard", VariableType.ChoiceDimensions),
                new Row("g", "Cliente", "Bodega norte", VariableType.Text));

        private static string Export(ProjectVariablesReadResult read, params string[] names)
            => ProjectVariablesLibrary.Export(Variables(read), (names.Length == 0 ? Variables(read) : names.Select(n => Named(read, n))).Select(v => v.Id).ToList()).Json;

        // ------------------------------------------------------------------ round trip

        [Fact]
        public void EveryTypeGoesAndComesBackIntoAnEmptyDrawingWithTheSameValuesAfterReopeningIt()
        {
            var client = Client();
            var file = Export(client);

            var library = ProjectVariablesLibrary.Read(file, SelectiveLinkedContext.WithoutProducts);
            Assert.True(library.IsReadable, library.Error);
            Assert.Equal(7, library.Variables.Count);

            var plan = ProjectVariablesLibraryImport.Plan(library, null, Array.Empty<LibraryTargetRow>());
            Assert.All(plan.Entries, e => Assert.Equal(LibraryImportStatus.New, e.Status));
            Assert.Equal("7 se agregan.", plan.Summary);

            var reopened = Imported(ProjectVariablesReadResult.Absent(), plan);
            Assert.Equal(Values(client).OrderBy(p => p.Key), Values(reopened).OrderBy(p => p.Key));
            Assert.Equal(4.0 + 1.2 / 0.0254, Values(reopened)["Altura nivel"], 6);

            // The new drawing has identities of its own (the file's never reach it) and keeps the unit as it was written.
            Assert.Empty(Variables(reopened).Select(v => v.Id).Intersect(Variables(client).Select(v => v.Id)));
            var keyed = Variables(reopened).Select(v => (v.Id.Value, v.Name)).ToList();
            Assert.Equal("1.2[m]", ProjectVariableFormulaText.FromDefinition(Named(reopened, "Altura tarima").Definition, keyed, VariableType.Length));
            Assert.Equal("Bodega norte", ProjectVariableFormulaText.FromDefinition(Named(reopened, "Cliente").Definition, keyed, VariableType.Text));
            Assert.Equal("Standard", ProjectVariableFormulaText.FromDefinition(Named(reopened, "Cotas").Definition, keyed, VariableType.ChoiceDimensions));

            // Exported again, it says the same: names, types and formulas (only the identities differ).
            var again = ProjectVariablesLibrary.Read(Export(reopened), SelectiveLinkedContext.WithoutProducts);
            Assert.Equal(library.Variables.Select(v => (v.Name, v.Type)), again.Variables.Select(v => (v.Name, v.Type)));
        }

        [Fact]
        public void TheFileIsTheRegisterWrappedWithItsFormatAndVersion()
        {
            var root = JsonNode.Parse(Export(Client()))!.AsObject();
            Assert.Equal(ProjectVariablesLibrary.Format, (string)root["format"]!);
            Assert.Equal("1.0", (string)root["formatVersion"]!);
            Assert.Equal(ProjectVariablesDocument.CurrentSchemaVersion, (string)root["variables"]!["SchemaVersion"]!);
            Assert.Contains("Bodega norte", Export(Client()), StringComparison.Ordinal);
        }

        [Fact]
        public void AChosenVariableTakesTheOnesItsFormulaUsesAndNothingElse()
        {
            var client = Client();
            var export = ProjectVariablesLibrary.Export(Variables(client), new[] { Named(client, "Alto").Id });

            Assert.Equal(new[] { "Holgura", "Altura tarima", "Altura nivel", "Alto" }, export.Names);
            Assert.Equal(new[] { "Holgura", "Altura tarima", "Altura nivel" }, export.AddedDependencies);
        }

        // ------------------------------------------------------------------ partial choice, existing drawing

        [Fact]
        public void APartialChoiceImportsTheDependenciesAndSaysWhyTheyComeAlong()
        {
            var library = ProjectVariablesLibrary.Read(Export(Client()), SelectiveLinkedContext.WithoutProducts);
            var chosen = new[] { library.Variables.Single(v => v.Name == "Altura nivel").Id.Value };

            var plan = ProjectVariablesLibraryImport.Plan(library, chosen, Array.Empty<LibraryTargetRow>());

            Assert.Equal(new[] { "Holgura", "Altura tarima", "Altura nivel" }, plan.Entries.Where(e => e.IsAdded).Select(e => e.Name));
            var holgura = plan.Entries.Single(e => e.Name == "Holgura");
            Assert.True(holgura.IsDependency);
            Assert.Equal("Se agrega. La usa «Altura nivel».", holgura.Text);
            Assert.Equal("No se importa.", plan.Entries.Single(e => e.Name == "Cliente").Text);
            Assert.Equal("=Holgura + Altura tarima", plan.Entries.Single(e => e.Name == "Altura nivel").DefinitionShown);

            var reopened = Imported(ProjectVariablesReadResult.Absent(), plan);
            Assert.Equal(new[] { "Altura nivel", "Altura tarima", "Holgura" }, Values(reopened).Keys.OrderBy(k => k));
        }

        [Fact]
        public void IntoAnExistingDrawingTheSameIsLinkedAConflictIsRenamedAndNothingOfTheDrawingChanges()
        {
            var library = ProjectVariablesLibrary.Read(Export(Client()), SelectiveLinkedContext.WithoutProducts);
            // The drawing already has «Holgura» = 4 (the same), «Altura tarima» = 50 (another value) and a «Cliente» that is a number.
            var drawing = Drawing(null, new Row("x", "Holgura", "4"), new Row("y", "altura TARIMA", "50"), new Row("z", "Cliente", "3"), new Row("w", "Otra", "=Holgura * 2"));
            var before = Values(drawing);

            var plan = ProjectVariablesLibraryImport.Plan(library, null, Targets(drawing));

            Assert.Equal(LibraryImportStatus.Same, plan.Entries.Single(e => e.Name == "Holgura").Status);
            var tarima = plan.Entries.Single(e => e.Name == "Altura tarima");
            Assert.Equal(LibraryImportStatus.Conflict, tarima.Status);
            Assert.Equal(LibraryConflictChoice.Rename, tarima.Choice);
            Assert.Equal("Altura tarima 2", tarima.FinalName);
            Assert.Equal("El dibujo tiene «altura TARIMA» con otro valor, que no se cambia. Se agrega como «Altura tarima 2».", tarima.Text);
            var cliente = plan.Entries.Single(e => e.Name == "Cliente");
            Assert.Equal(LibraryImportStatus.Incompatible, cliente.Status);
            Assert.Equal(new[] { LibraryConflictChoice.Rename, LibraryConflictChoice.Skip }, cliente.Choices);
            Assert.Equal("4 se agregan; 2 se agregan con otro nombre; 1 ya está igual y se omite.", plan.Summary);

            var after = Imported(drawing, plan);
            var values = Values(after);
            foreach (var (name, value) in before) Assert.Equal(value, values[name]); // nothing of the drawing is replaced
            Assert.Equal(4.0 + 1.2 / 0.0254, values["Altura nivel"], 6);            // it uses the renamed one, with the value of the library
            Assert.Equal(1.2 / 0.0254, values["Altura tarima 2"], 6);
            Assert.Single(Variables(after), v => v.Name == "Holgura");              // the same one is not added twice
            Assert.Equal(VariableType.Text, Named(after, "Cliente 2").Type);
        }

        [Fact]
        public void UsingTheOneOfTheDrawingLinksTheFormulasToItAndAnIncompatibleOneIsNeverOffered()
        {
            var library = ProjectVariablesLibrary.Read(Export(Client()), SelectiveLinkedContext.WithoutProducts);
            var drawing = Drawing(null, new Row("y", "Altura tarima", "50"));
            var tarima = library.Variables.Single(v => v.Name == "Altura tarima").Id.Value;

            var plan = ProjectVariablesLibraryImport.Plan(library, null, Targets(drawing),
                new Dictionary<string, LibraryConflictChoice> { [tarima] = LibraryConflictChoice.UseExisting });

            Assert.Equal("Se usa la del dibujo.", plan.Entries.Single(e => e.FileKey == tarima).Text.Split(". ").Last());
            var after = Imported(drawing, plan);
            Assert.Equal(4.0 + 50.0, Values(after)["Altura nivel"]);
            Assert.Equal(50.0, Values(after)["Altura tarima"]);

            // A text cannot use a number of the drawing: the choice is ignored, it is renamed.
            var cliente = library.Variables.Single(v => v.Name == "Cliente").Id.Value;
            var other = ProjectVariablesLibraryImport.Plan(library, new[] { cliente }, Targets(Drawing(null, new Row("z", "Cliente", "3"))),
                new Dictionary<string, LibraryConflictChoice> { [cliente] = LibraryConflictChoice.UseExisting });
            Assert.Equal(LibraryConflictChoice.Rename, other.Entries.Single(e => e.FileKey == cliente).Choice);
        }

        [Fact]
        public void LeavingOutAVariableThatAnImportedOneUsesStopsTheImport()
        {
            var library = ProjectVariablesLibrary.Read(Export(Client()), SelectiveLinkedContext.WithoutProducts);
            var drawing = Drawing(null, new Row("y", "Altura tarima", "50"));
            var tarima = library.Variables.Single(v => v.Name == "Altura tarima").Id.Value;

            var plan = ProjectVariablesLibraryImport.Plan(library, null, Targets(drawing),
                new Dictionary<string, LibraryConflictChoice> { [tarima] = LibraryConflictChoice.Skip });

            Assert.False(plan.CanApply);
            Assert.Equal("«Altura nivel» usa «Altura tarima», que no se importa: agrégala con otro nombre o usa la del dibujo.", Assert.Single(plan.Errors));
            Assert.Empty(plan.Rows(() => "k"));
        }

        [Fact]
        public void ImportingTwiceAddsNothingTheSecondTime()
        {
            var client = Client();
            var library = ProjectVariablesLibrary.Read(Export(client), SelectiveLinkedContext.WithoutProducts);
            var once = Imported(ProjectVariablesReadResult.Absent(), ProjectVariablesLibraryImport.Plan(library, null, Array.Empty<LibraryTargetRow>()));

            var twice = ProjectVariablesLibraryImport.Plan(library, null, Targets(once));

            Assert.All(twice.Entries, e => Assert.Equal(LibraryImportStatus.Same, e.Status));
            Assert.False(twice.CanApply);
            Assert.Equal("7 ya están iguales y se omiten.", twice.Summary);
        }

        [Fact]
        public void ReimportingIntoTheSameDrawingWithAChangedValueRenamesAndTheDependentsFollowTheRenamedOne()
        {
            // The file's identities are the drawing's own: a key of the file is a key of the draft, and every reference still lands right.
            var client = Client();
            var file = Export(client);
            var changed = Written(client, Targets(client).Select(t => new ProjectVariableDraftRow(t.Key, false, t.Name, t.Name == "Holgura" ? "9" : null, Type: t.Type)).ToList());

            var plan = ProjectVariablesLibraryImport.Plan(ProjectVariablesLibrary.Read(file, SelectiveLinkedContext.WithoutProducts), null, Targets(changed));

            Assert.Equal("Holgura 2", plan.Entries.Single(e => e.Name == "Holgura").FinalName);
            Assert.Equal(LibraryImportStatus.Conflict, plan.Entries.Single(e => e.Name == "Altura nivel").Status); // it now uses another key
            var after = Imported(changed, plan);
            Assert.Equal(9.0 + 1.2 / 0.0254, Values(after)["Altura nivel"], 6);
            Assert.Equal(4.0 + 1.2 / 0.0254, Values(after)["Altura nivel 2"], 6);
        }

        [Fact]
        public void AnOptionThatTheDrawingDoesNotHaveIsSaid()
        {
            var library = ProjectVariablesLibrary.Read(Export(Client()), SelectiveLinkedContext.WithoutProducts);
            var plan = ProjectVariablesLibraryImport.Plan(library, null, Array.Empty<LibraryTargetRow>(), knownOption: (_, _) => false);
            Assert.Equal("La opción «Standard» no está en las listas de este dibujo: elige otra antes de «Actualizar».",
                plan.Entries.Single(e => e.Name == "Cotas").Warning);
            Assert.Null(plan.Entries.Single(e => e.Name == "Holgura").Warning);
        }

        // ------------------------------------------------------------------ negative cases: refused whole

        private static JsonObject Root() => JsonNode.Parse(Export(Client()))!.AsObject();

        private static JsonArray Entries(JsonObject root) => root["variables"]!["Variables"]!.AsArray();

        [Theory]
        [InlineData("", "El archivo está vacío.")]
        [InlineData("no es json", "El archivo no es una biblioteca de variables de RackCad: no es un JSON válido.")]
        [InlineData("[]", "El archivo no es una biblioteca de variables de RackCad.")]
        [InlineData("{\"format\":\"otra-cosa\",\"formatVersion\":\"1.0\",\"variables\":{}}", "El archivo no es una biblioteca de variables de RackCad.")]
        [InlineData("{\"format\":\"rackcad-variables\",\"variables\":{}}", "La biblioteca no declara una versión que se pueda leer.")]
        [InlineData("{\"format\":\"rackcad-variables\",\"formatVersion\":\"uno\",\"variables\":{}}", "La biblioteca no declara una versión que se pueda leer.")]
        [InlineData("{\"format\":\"rackcad-variables\",\"formatVersion\":\"2.0\",\"variables\":{}}", "La biblioteca es de una versión más nueva de RackCad (2.0): actualiza RackCad para importarla.")]
        [InlineData("{\"format\":\"rackcad-variables\",\"formatVersion\":\"1.0\"}", "La biblioteca no contiene sus variables.")]
        [InlineData("{\"format\":\"rackcad-variables\",\"formatVersion\":\"1.0\",\"variables\":{\"schemaVersion\":\"1.0\",\"variables\":[]}}", "La biblioteca no tiene variables.")]
        public void AFileThatIsNotALibraryIsRefusedWithItsReason(string json, string error)
        {
            var read = ProjectVariablesLibrary.Read(json, SelectiveLinkedContext.WithoutProducts);
            Assert.False(read.IsReadable);
            Assert.Equal(error, read.Error);
            Assert.Empty(read.Variables);
        }

        [Fact]
        public void ANewerRegisterAnUnknownTypeOrKindIsRefusedByTheStoreOfTheDrawing()
        {
            var newer = Root();
            newer["variables"]!["SchemaVersion"] = "2.0";
            Assert.StartsWith("Las variables de la biblioteca no se pueden leer: Las variables de proyecto fueron creadas con una versión más nueva",
                ProjectVariablesLibrary.Read(newer.ToJsonString(), SelectiveLinkedContext.WithoutProducts).Error);

            var type = Root();
            Entries(type)[0]!["Type"] = "Futuro";
            Assert.Contains("declara un tipo desconocido ('Futuro')", ProjectVariablesLibrary.Read(type.ToJsonString(), SelectiveLinkedContext.WithoutProducts).Error);

            var kind = Root();
            Entries(kind)[0]!["Definition"]!["Kind"] = "tabla";
            Assert.False(ProjectVariablesLibrary.Read(kind.ToJsonString(), SelectiveLinkedContext.WithoutProducts).IsReadable);
        }

        [Fact]
        public void AnOrphanReferenceARepeatedNameOrIdentityAndACircleAreRefused()
        {
            // «Altura nivel» uses «Holgura»: a file without it has an orphan reference.
            var orphan = Root();
            Entries(orphan).RemoveAt(0);
            Assert.Equal("La fórmula de «Altura nivel» usa una variable que no está en la biblioteca.", ProjectVariablesLibrary.Read(orphan.ToJsonString(), SelectiveLinkedContext.WithoutProducts).Error);

            var name = Root();
            Entries(name)[1]!["Name"] = "HOLGURA";
            Assert.Equal("La biblioteca tiene dos variables llamadas «HOLGURA».", ProjectVariablesLibrary.Read(name.ToJsonString(), SelectiveLinkedContext.WithoutProducts).Error);

            var identity = Root();
            Entries(identity)[1]!["VariableId"] = (string)Entries(identity)[0]!["VariableId"]!;
            Assert.Equal("La biblioteca repite la identidad de «Altura tarima».", ProjectVariablesLibrary.Read(identity.ToJsonString(), SelectiveLinkedContext.WithoutProducts).Error);

            // «Holgura» made to use «Altura nivel», which uses «Holgura».
            var circle = Root();
            Entries(circle)[0]!["Definition"] = JsonNode.Parse(Entries(circle)[2]!["Definition"]!.ToJsonString());
            var error = ProjectVariablesLibrary.Read(circle.ToJsonString(), SelectiveLinkedContext.WithoutProducts).Error;
            Assert.StartsWith("Las fórmulas de «Holgura»", error);
            Assert.EndsWith("se usan entre sí en círculo.", error);
        }

        [Theory]
        [InlineData(0, "Value", "-5", "«Holgura»: ")]          // a number below zero
        [InlineData(3, "Value", "7", "«Con refuerzo»: ")]     // a yes/no that is not 1 or 0
        public void AValueTheDrawingWouldRefuseIsRefusedWholeBeforeTheDraft(int entry, string field, string value, string start)
        {
            var root = Root();
            Entries(root)[entry]!["Definition"]![field] = JsonNode.Parse(value);
            var read = ProjectVariablesLibrary.Read(root.ToJsonString(), SelectiveLinkedContext.WithoutProducts);
            Assert.False(read.IsReadable);
            Assert.StartsWith(start, read.Error);
        }

        [Fact]
        public void AFormulaOfAnotherKindIsRefusedWhole()
        {
            // «Alto» is a yes/no: its formula is made the number of «Altura nivel».
            var root = Root();
            Entries(root)[4]!["Definition"] = JsonNode.Parse(Entries(root)[2]!["Definition"]!.ToJsonString());
            var read = ProjectVariablesLibrary.Read(root.ToJsonString(), SelectiveLinkedContext.WithoutProducts);
            Assert.False(read.IsReadable);
            Assert.StartsWith("«Alto»: ", read.Error);
        }

        [Fact]
        public void ALibraryAboveTheLimitIsRefusedWithoutWalkingIt()
        {
            var root = Root();
            var entries = Entries(root);
            var model = entries[0]!.ToJsonString();
            for (var i = entries.Count; i <= ProjectVariablesLibrary.MaxVariables; i++)
            {
                var copy = JsonNode.Parse(model)!.AsObject();
                copy["VariableId"] = Guid.NewGuid().ToString();
                copy["Name"] = "V" + i;
                entries.Add(copy);
            }

            Assert.Equal("La biblioteca tiene 2001 variables; RackCad importa hasta 2000 de una vez.", ProjectVariablesLibrary.Read(root.ToJsonString(), SelectiveLinkedContext.WithoutProducts).Error);
        }

        [Fact]
        public void TheSameNumberWithAnotherUnitIsTheSame()
        {
            var library = ProjectVariablesLibrary.Read(Export(Client(), "Altura tarima"), SelectiveLinkedContext.WithoutProducts); // 1.2[m]
            var drawing = Drawing(null, new Row("y", "Altura tarima", "120[cm]"));
            Assert.Equal(LibraryImportStatus.Same, Assert.Single(ProjectVariablesLibraryImport.Plan(library, null, Targets(drawing)).Entries).Status);

            var other = Drawing(null, new Row("y", "Altura tarima", "121[cm]"));
            Assert.Equal(LibraryImportStatus.Conflict, Assert.Single(ProjectVariablesLibraryImport.Plan(library, null, Targets(other)).Entries).Status);
        }

        [Fact]
        public void ARefusedLibraryPlansNothing()
        {
            var plan = ProjectVariablesLibraryImport.Plan(ProjectVariablesLibrary.Read("{}", SelectiveLinkedContext.WithoutProducts), null, Array.Empty<LibraryTargetRow>());
            Assert.False(plan.CanApply);
            Assert.Empty(plan.Entries);
            Assert.Empty(plan.Rows(() => "k"));
        }

        [Fact]
        public void ExportingNothingOrAVariableOfAnotherDrawingIsRefused()
        {
            var client = Client();
            Assert.Throws<ArgumentException>(() => ProjectVariablesLibrary.Export(Variables(client), Array.Empty<VariableId>()));
            Assert.Throws<ArgumentException>(() => ProjectVariablesLibrary.Export(Variables(client), new[] { VariableId.New() }));
        }
    }
}
