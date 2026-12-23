using System;
using System.Collections.Generic;
using System.Linq;
using RackCad.Application.CustomProperties;
using RackCad.Application.Persistence;
using RackCad.Application.ProjectVariables;
using RackCad.Application.Systems.Selective;
using RackCad.Application.VentanaRackCad;
using RackCad.Application.Workspace;
using Xunit;
using static RackCad.Tests.CustomPropertiesTestKit;
using static RackCad.Tests.G8ContractTestSupport;
using Kit = RackCad.Tests.CustomPropertiesAuthorityTestKit;

namespace RackCad.Tests
{
    /// <summary>
    /// I-74 Lote 19 (ADR-0065): a variable of text, and the custom properties of the racks and of the project that follow it. The register
    /// stores the text; a property stores the id of its variable and the text of now, so whoever reads the property (the BOM, an older
    /// version) reads the same text; a change of the variable writes the properties and draws nothing again.
    /// </summary>
    public class TextVariableTests
    {
        private const string Client = G8ContractTestSupport.IdA;
        private const string Place = G8ContractTestSupport.IdB;
        private const string Height = G8ContractTestSupport.IdC;
        private const string Gone = G8ContractTestSupport.IdD;
        private const string P1 = "6f1c2a3b-0000-4000-8000-000000000001";
        private const string P2 = "6f1c2a3b-0000-4000-8000-000000000002";
        private const string P3 = "6f1c2a3b-0000-4000-8000-000000000003";

        // ------------------------------------------------------------------ the pieces

        private static string TextJson(string id, string name, string text)
            => "{\"VariableId\":" + JsonString(id) + ",\"Name\":" + JsonString(name) + ",\"Type\":\"Text\",\"Definition\":{\"Kind\":\"choice\",\"Text\":" + JsonString(text) + "}}";

        private static ProjectVariablesDocument Registry(string client = "Acme", string place = "Nave 3")
            => ReadRegistry(RegistryJson(TextJson(Client, "CLIENTE", client), TextJson(Place, "UBICACION", place), VariableJson(Height, "ALTO", LiteralDefinition(60))));

        private static ProjectVariablesReadResult Read(ProjectVariablesDocument document) => ProjectVariablesReadResult.Readable(document);

        private static PropertyTexts Texts(string client = "Acme") => ProjectVariableTexts.Of(Read(Registry(client)));

        private static string Linked(string id, string name, string value, string variable) => Entry(id, name, value, ",\"VariableId\":" + JsonString(variable));

        private static string LinkedProps(params string[] entries) => Kit.PropsAt("1.1", entries);

        private static CustomPropertiesReadResult Collection(params string[] entries) => ReadText(LinkedProps(entries));

        private static CustomPropertyDraftEntry Draft(string id, string name, string value, string variable = null) => new(id, name, value) { VariableId = variable };

        private static ProjectVariableScanEntry Scan(string definition, string properties, string rack = Kit.RackA, string kind = "cantilever")
            => ProjectVariableScanProjection.Project(definition, new RackEmbedStore().Deserialize(Kit.EnvelopeText(rack, properties, kind)), 1);

        private static ProjectVariablesBatchResult Plan(IReadOnlyList<ProjectVariableScanEntry> entries, params ProjectVariableDraftRow[] rows)
            => ProjectVariablesBatch.Plan(Read(Registry()), entries, new ProjectVariablesBatchRequest(rows, Array.Empty<string>()));

        private static ProjectVariableDraftRow ClientTo(string text) => new(Client, false, "CLIENTE", text, ProjectVariableDraftRemoval.None, VariableType.Text);

        private static ProjectVariableDraftRow Remove(ProjectVariableDraftRemoval removal) => new(Client, false, "CLIENTE", null, removal, VariableType.Text);

        private static string Why(ProjectVariablesBatchResult result) => string.Join(" | ", result.Errors.Select(error => error.Text));

        private static CustomPropertiesDocument Written(RackPropertiesView view) => ReadAsElement(view.After.GetRawText()).Document;

        // ------------------------------------------------------------------ the register

        [Fact]
        public void TheRegisterKeepsTheTextAsItWasWritten()
        {
            var store = new ProjectVariablesStore();
            var read = ReadRegistry(store.Serialize(Registry("Acme S.A. de C.V.", "=ALTO*2")));
            var variables = read.ToProjectVariables();

            Assert.Equal(VariableType.Text, variables[0].Type);
            Assert.Equal("Acme S.A. de C.V.", ChoiceCodes.TextOf(variables[0].Definition.LiteralValue));
            Assert.Equal("=ALTO*2", ChoiceCodes.TextOf(variables[1].Definition.LiteralValue)); // a text, never a formula
            Assert.Equal("Texto", VariableTypes.Name(VariableType.Text));

            // Two spellings of one word are two texts.
            Assert.Equal("ACME", ProjectVariableTexts.Of(Read(ReadRegistry(store.Serialize(Registry("ACME"))))).TextOf(Client));
            Assert.Equal("acme", ProjectVariableTexts.Of(Read(ReadRegistry(store.Serialize(Registry("acme"))))).TextOf(Client));
        }

        [Theory]
        [InlineData("{\"Kind\":\"literal\",\"Value\":3}")]
        [InlineData("{\"Kind\":\"choice\",\"Text\":\"\"}")]
        public void ARegisterWithATextThatIsNotOneIsNotRead(string definition)
        {
            var json = RegistryJson("{\"VariableId\":" + JsonString(Client) + ",\"Name\":\"CLIENTE\",\"Type\":\"Text\",\"Definition\":" + definition + "}");

            Assert.NotEqual(ProjectVariablesReadOutcome.Readable, new ProjectVariablesStore().Deserialize(json).Outcome);
        }

        [Fact]
        public void ANewTextIsCreatedRenamedAndChangedWithoutDrawingAnything()
        {
            var created = Plan(Array.Empty<ProjectVariableScanEntry>(), new ProjectVariableDraftRow("nueva-1", true, "OBRA", "  Planta Norte ", ProjectVariableDraftRemoval.None, VariableType.Text));
            Assert.True(created.IsSuccess, Why(created));
            Assert.Equal(new[] { "Acme", "Planta Norte", "Nave 3" }, created.Texts.Variables.Select(variable => variable.Text));
            Assert.Empty(created.RedrawnRackIds);

            var changed = Plan(Array.Empty<ProjectVariableScanEntry>(), new ProjectVariableDraftRow(Client, false, "EMPRESA", "=ALTO", ProjectVariableDraftRemoval.None, VariableType.Text));
            Assert.True(changed.IsSuccess, Why(changed));
            Assert.Equal("=ALTO", changed.Texts.TextOf(Client));
            Assert.Equal("EMPRESA", changed.Texts.Find(Client).Name);
            Assert.Empty(changed.Plan.PropertyMutations);
        }

        [Fact]
        public void ATextIsNeverEmptyAndHasTheRulesOfTheValueOfAProperty()
        {
            Assert.Equal("Escribe el texto de la variable.", Why(Plan(Array.Empty<ProjectVariableScanEntry>(), ClientTo("  "))));
            Assert.False(Plan(Array.Empty<ProjectVariableScanEntry>(), ClientTo(new string('x', 1001))).IsSuccess);
            Assert.True(Plan(Array.Empty<ProjectVariableScanEntry>(), ClientTo(new string('x', 1000))).IsSuccess);
        }

        [Fact]
        public void ATextNeverEntersAFormulaOfAnotherVariable()
        {
            var result = Plan(Array.Empty<ProjectVariableScanEntry>(), new ProjectVariableDraftRow(Height, false, "ALTO", "=CLIENTE*2"));

            Assert.False(result.IsSuccess);
            Assert.StartsWith("«CLIENTE» es una variable de texto", Why(result));

            // Nor through the classic window, that does not change nor delete one either (ADR-0052).
            var classic = ProjectVariableMutationPreflight.ChangeDefinition(Registry(), VariableId.Parse(Client), VariableDefinition.Literal(3), Array.Empty<ProjectVariableScanEntry>());
            Assert.False(classic.IsSuccess);
            Assert.Equal(ProjectVariableMutationPreflight.TextElsewhereText,
                ProjectVariableMutationPreflight.Delete(Registry(), VariableId.Parse(Client), Array.Empty<ProjectVariableScanEntry>()).Error);
            Assert.Equal(ProjectVariableMutationPreflight.TextElsewhereText,
                ProjectVariableMutationPreflight.UnlinkAllAndDelete(Registry(), VariableId.Parse(Client), Array.Empty<ProjectVariableScanEntry>()).Error);
        }

        // ------------------------------------------------------------------ the property on disk

        [Fact]
        public void OnlyACollectionWithALinkIsWrittenWithTheNewMinor()
        {
            var linked = Collection(Linked(P1, "Cliente", "Acme", Client), Entry(P2, "Nota", "x")).Document;
            var text = Serialize(linked);
            Assert.Contains("\"SchemaVersion\":\"1.1\"", text);
            Assert.Contains("\"Value\":\"Acme\",\"VariableId\":\"" + Client + "\"", text);
            Assert.Equal(1, text.Split("VariableId").Length - 1);

            var plain = Serialize(Readable(Kit.Props(Entry(P1, "Cliente", "Acme"))));
            Assert.Contains("\"SchemaVersion\":\"1.0\"", plain);
            Assert.DoesNotContain("VariableId", plain);
        }

        [Theory]
        [InlineData("\"nada\"")]
        [InlineData("3")]
        [InlineData("null")]
        public void ALinkThatIsNotAnIdMakesTheCollectionUnreadable(string variable)
        {
            var read = ReadText(LinkedProps(Entry(P1, "Cliente", "Acme", ",\"VariableId\":" + variable)));

            Assert.False(read.CanWrite);
            Assert.Contains("VariableId", read.Error);
        }

        // ------------------------------------------------------------------ the draft of a table

        [Fact]
        public void APropertyTakesTheTextOfItsVariableAndKeepsItWhenItStopsFollowing()
        {
            var plain = Collection(Entry(P1, "Cliente", "a mano"));
            var linked = CustomPropertiesBatch.Apply(plain, new[] { Draft(P1, "Cliente", "lo que sea", Client), Draft(null, "Lugar", "", Place) }, Texts());
            Assert.True(linked.Succeeded, linked.Error);
            Assert.Equal(new[] { "Acme", "Nave 3" }, linked.Document.Entries.Select(entry => entry.Value));
            Assert.Equal(new[] { Client, Place }, linked.Document.Entries.Select(entry => entry.VariableId));

            var over = ReadText(Serialize(linked.Document));
            var free = CustomPropertiesBatch.Apply(over, new[] { Draft(P1, "Cliente", "Acme"), Draft(linked.Document.Entries[1].Id, "Lugar", "Nave 9") }, Texts());
            Assert.True(free.Succeeded, free.Error);
            Assert.Equal(new[] { "Acme", "Nave 9" }, free.Document.Entries.Select(entry => entry.Value));
            Assert.All(free.Document.Entries, entry => Assert.Null(entry.VariableId));
        }

        [Fact]
        public void ANewLinkToAVariableThatIsNotThereIsRefusedAndAnOldOneKeepsItsText()
        {
            var refused = CustomPropertiesBatch.Apply(Collection(Entry(P1, "Cliente", "x")), new[] { Draft(P1, "Cliente", "x", Gone) }, Texts());
            Assert.Equal(CustomPropertiesRejection.VariableMissing, refused.Rejection);
            Assert.Single(CustomPropertiesBatch.Check(Collection(Entry(P1, "Cliente", "x")), new[] { Draft(P1, "Cliente", "x", Gone) }, Texts()));

            // A length is not a text: it is not one to follow.
            Assert.False(CustomPropertiesBatch.Apply(Collection(Entry(P1, "Cliente", "x")), new[] { Draft(P1, "Cliente", "x", Height) }, Texts()).Succeeded);

            var old = Collection(Linked(P1, "Cliente", "Acme", Gone), Entry(P2, "Nota", "a"));
            var kept = CustomPropertiesBatch.Apply(old, new[] { Draft(P1, "Cliente", "Acme", Gone), Draft(P2, "Nota", "b") }, Texts());
            Assert.True(kept.Succeeded, kept.Error);
            Assert.Equal(Gone, kept.Document.Entries[0].VariableId);
            Assert.Equal(new[] { "Acme", "b" }, kept.Document.Entries.Select(entry => entry.Value));

            // A register that could not be read changes no link and no text.
            var blind = CustomPropertiesBatch.Apply(old, new[] { Draft(P1, "Cliente", "otro", Gone), Draft(P2, "Nota", "a") }, PropertyTexts.Unknown);
            Assert.Equal("Acme", blind.Document.Entries[0].Value);
        }

        [Fact]
        public void TheTextShownByALinkedPropertyIsNotAChangeAndTheLinkIs()
        {
            var document = Collection(Linked(P1, "Cliente", "Acme", Client)).Document;

            Assert.True(CustomPropertiesBatch.IsUnchanged(document, new[] { Draft(P1, "Cliente", "Beta", Client) }));
            Assert.False(CustomPropertiesBatch.IsUnchanged(document, new[] { Draft(P1, "Cliente", "Acme", Place) }));
            Assert.False(CustomPropertiesBatch.IsUnchanged(document, new[] { Draft(P1, "Cliente", "Acme") }));
        }

        [Fact]
        public void TheValueOfALinkedPropertyIsNotWrittenByHand()
        {
            var linked = Collection(Linked(P1, "Cliente", "Acme", Client));
            var id = Id(P1);

            Assert.Equal(CustomPropertiesRejection.ValueIsLinked, Apply(linked, CustomPropertiesIntent.ChangeValue(id, "Beta")).Rejection);

            // The classic window can still rename it, and delete it.
            var renamed = Apply(linked, CustomPropertiesIntent.Rename(id, "Empresa"));
            Assert.True(renamed.Succeeded, renamed.Error);
            Assert.Equal(Client, renamed.Document.Entries[0].VariableId);
            Assert.True(Apply(linked, CustomPropertiesIntent.Delete(id)).Succeeded);
        }

        [Fact]
        public void TheDraftOfARackIsStillWrittenAfterItsVariableChangedItsText()
        {
            // The editor read the rack with «Acme»; the page «Variables» wrote «Beta» in the variable and in the rack; the editor writes after.
            var read = Kit.Authority("H1", Kit.View("H1", properties: LinkedProps(Linked(P1, "Cliente", "Acme", Client), Entry(P2, "Nota", "a"))));
            var now = Kit.Authority("H1", Kit.View("H1", properties: LinkedProps(Linked(P1, "Cliente", "Beta", Client), Entry(P2, "Nota", "a"))));
            var write = new RackPropertiesWrite(RackPropertiesRules.Read(read).Fingerprint, new[] { Draft(P1, "Cliente", "Acme", Client), Draft(P2, "Nota", "b") }, null);

            var result = RackPropertiesRules.Plan(now, write, Texts("Beta"));
            Assert.True(result.IsPlanned, result.Error);
            var after = ReadAsElement(new RackEmbedStore().Deserialize(result.Plan.Single().Payload).CustomProperties.Value.GetRawText()).Document;
            Assert.Equal(new[] { "Beta", "b" }, after.Entries.Select(entry => entry.Value));

            // Another link, or another value written by hand, is another collection.
            var other = Kit.Authority("H1", Kit.View("H1", properties: LinkedProps(Linked(P1, "Cliente", "Acme", Place), Entry(P2, "Nota", "a"))));
            Assert.False(RackPropertiesRules.Plan(other, write, Texts()).IsPlanned);
        }

        /// <summary>
        /// Revisión independiente, hallazgo 2: «Desvincular todos y eliminar» took the link away with an editor of the rack open. Its draft is
        /// still the one of the rack, also when it did not touch that row; any other difference is another collection, as always.
        /// </summary>
        [Fact]
        public void TheDraftOfARackIsStillWrittenAfterItsVariableWasDeletedWithItsLinks()
        {
            var read = Kit.Authority("H1", Kit.View("H1", properties: LinkedProps(Linked(P1, "Cliente \"A|B\"", "Acme", Client), Linked(P2, "Lugar", "Nave 3", Place), Entry(P3, "Nota", "a"))));
            var fingerprint = RackPropertiesRules.Read(read).Fingerprint;
            var left = ProjectVariableTexts.Of(Read(ReadRegistry(RegistryJson(TextJson(Place, "UBICACION", "Nave 3")))));
            RackCustomPropertiesAuthorityResult Now(string client, string place, string note)
                => Kit.Authority("H1", Kit.View("H1", properties: LinkedProps(client, place, Entry(P3, "Nota", note))));
            IReadOnlyList<CustomPropertyEntryDocument> After(CustomPropertiesCommitResult result)
                => ReadAsElement(new RackEmbedStore().Deserialize(result.Plan.Single().Payload).CustomProperties.Value.GetRawText()).Document.Entries;

            var released = Entry(P1, "Cliente \"A|B\"", "Acme \"Norte\"");
            var lugar = Linked(P2, "Lugar", "Nave 3", Place);
            var now = Now(released, lugar, "a");
            foreach (var row in new[] { Draft(P1, "Cliente \"A|B\"", "Acme", Client), Draft(P1, "Cliente \"A|B\"", "Acme \"Norte\"") })
            {
                var result = RackPropertiesRules.Plan(now, new RackPropertiesWrite(fingerprint, new[] { row, Draft(P2, "Lugar", "Nave 3", Place), Draft(P3, "Nota", "b") }), left);
                Assert.True(result.IsPlanned, result.Error);
                Assert.Equal(new[] { "Acme \"Norte\"", "Nave 3", "b" }, After(result).Select(entry => entry.Value));
                Assert.Equal(new[] { null, Place, null }, After(result).Select(entry => entry.VariableId));
            }

            var write = new RackPropertiesWrite(fingerprint, new[] { Draft(P1, "Cliente", "x"), Draft(P2, "Lugar", "Nave 3", Place), Draft(P3, "Nota", "a") });
            Assert.False(RackPropertiesRules.Plan(now, write, Texts()).IsPlanned);                                        // the variable is there: someone took the link away
            Assert.False(RackPropertiesRules.Plan(now, write, PropertyTexts.Unknown).IsPlanned);                          // nobody knows
            Assert.False(RackPropertiesRules.Plan(Now(released, lugar, "otra"), write, left).IsPlanned);                  // and the note changed
            Assert.False(RackPropertiesRules.Plan(Now(released, Entry(P2, "Lugar", "Nave 3"), "a"), write, left).IsPlanned);
            Assert.False(RackPropertiesRules.Plan(Now(Entry(P1, "Otro", "Acme"), lugar, "a"), write, left).IsPlanned);
        }

        // ------------------------------------------------------------------ a change of the variable, over the racks

        /// <summary>Hallazgos 5 y 6: a rack of a later version is not written, and one that comes with an external reference is of another drawing.</summary>
        [Fact]
        public void ARackOfAKindThisVersionDoesNotKnowStopsTheChangeAndOneOfAnXrefDoesNotCount()
        {
            var linked = LinkedProps(Linked(P1, "Cliente", "Acme", Client));
            var unknown = new[] { Scan("D1", linked, kind: "entrepiso") };
            var refused = Plan(unknown, ClientTo("Beta"));
            Assert.False(refused.IsSuccess);
            Assert.Contains("el rack es de un tipo que no conoce («entrepiso»)", Why(refused));
            Assert.False(Plan(unknown, Remove(ProjectVariableDraftRemoval.Delete)).IsSuccess);
            Assert.False(Plan(unknown, Remove(ProjectVariableDraftRemoval.UnlinkAllAndDelete)).IsSuccess);
            Assert.Equal(new[] { "(esta versión no la puede leer)" },
                ProjectVariablesWorkspace.Build(Read(Registry()), unknown).Variables.Single(variable => variable.Id.Value == Client).Consumers.Single().CustomProperties);
            Assert.True(Plan(new[] { Scan("D1", LinkedProps(Linked(P1, "Lugar", "Nave 3", Place)), kind: "entrepiso") }, ClientTo("Beta")).IsSuccess);

            var xref = ProjectVariableScanProjection.Project("D1", new RackEmbedStore().Deserialize(Kit.EnvelopeText(Kit.RackA, linked, "cama")), 1, isDependent: true);
            var own = Scan("D2", linked, kind: "cama");
            var plan = Plan(new[] { xref, own }, ClientTo("Beta"));
            Assert.True(plan.IsSuccess, Why(plan));
            Assert.Equal(new[] { "D2" }, plan.Plan.PropertyMutations.Single().Views.Select(view => view.DefinitionId));
            Assert.True(Plan(new[] { xref }, Remove(ProjectVariableDraftRemoval.Delete)).IsSuccess);

            // The kinds this version knows are the ones of the envelope, all of them.
            var kinds = typeof(RackEmbedDocument).GetFields().Where(field => field.IsLiteral && field.Name.StartsWith("Kind", StringComparison.Ordinal)).Select(field => (string)field.GetValue(null)).ToList();
            Assert.Equal(11, kinds.Count); // I-79 Lote 4: picktower; I-78 Lote 5: mezzanine; I-88: viga, columna y marco
            Assert.All(kinds, kind => Assert.True(RackEmbedDocument.IsKnownKind(kind.ToUpperInvariant()), kind));
            Assert.False(RackEmbedDocument.IsKnownKind(null));
        }

        [Fact]
        public void ATextThatChangesIsWrittenInEveryViewOfEverySystemAndNothingIsDrawnAgain()
        {
            var entries = new[]
            {
                Scan("D1", LinkedProps(Linked(P1, "Cliente", "Acme", Client), Entry(P2, "Nota", "a"))),
                Scan("D2", LinkedProps(Linked(P1, "Cliente", "Acme", Client), Entry(P2, "Nota", "otra"))), // another view, different in the rest
                Scan("D3", LinkedProps(Linked(P1, "Lugar", "Nave 3", Place)), Kit.RackB, "cama"), // follows another one
                Scan("D4", LinkedProps(Linked(P3, "Empresa", "Acme", Client)), "c3c3c3c3-3333-4333-8333-cccccccccccc", "cabecera"),
                Scan("D5", null, "d4d4d4d4-4444-4444-8444-dddddddddddd"),
            };

            var result = Plan(entries, ClientTo("Beta"));
            Assert.True(result.IsSuccess, Why(result));
            Assert.Empty(result.RedrawnRackIds);
            Assert.Equal(0, result.Plan.RackCount);
            Assert.Equal(new[] { "D1", "D2", "D4" }, result.Plan.PropertyMutations.SelectMany(rack => rack.Views).Select(view => view.DefinitionId));
            var first = result.Plan.PropertyMutations[0].Views;
            Assert.Equal(new[] { "Beta", "a" }, Written(first[0]).Entries.Select(entry => entry.Value));
            Assert.Equal(new[] { "Beta", "otra" }, Written(first[1]).Entries.Select(entry => entry.Value));
            Assert.Equal(Client, Written(first[0]).Entries[0].VariableId);

            // Only the collection of the envelope changes: the design the drawing holds when it is written stays.
            var now = new RackEmbedStore().Deserialize(Kit.EnvelopeText(Kit.RackA, LinkedProps(Linked(P1, "Cliente", "Acme", Client)), "cantilever").Replace("\"Design\":\"{}\"", "\"Design\":\"otro\""));
            var written = new RackEmbedStore().Deserialize(RackPropertyLinks.Payload(now, first[0]));
            Assert.Equal("otro", written.Design);
            Assert.Equal("Rack A", written.Name);
            Assert.Contains("Beta", written.CustomProperties.Value.GetRawText());

            // The same text, or only another name, writes no property.
            Assert.Empty(Plan(entries, ClientTo("Acme")).Plan.PropertyMutations);
            Assert.Empty(Plan(entries, new ProjectVariableDraftRow(Client, false, "EMPRESA", null, ProjectVariableDraftRemoval.None, VariableType.Text)).Plan.PropertyMutations);
        }

        [Fact]
        public void AVariableThatIsUsedIsNotDeletedWithoutUnlinkingItsProperties()
        {
            var entries = new[] { Scan("D1", LinkedProps(Linked(P1, "Cliente", "Acme", Client))) };
            var refused = Plan(entries, Remove(ProjectVariableDraftRemoval.Delete));
            Assert.EndsWith(", así que no se puede eliminar sin más: usa «Desvincular todos y eliminar…», que conserva su texto.", Why(refused));
            Assert.Contains("Rack A", Why(refused));

            var free = Plan(entries, Remove(ProjectVariableDraftRemoval.UnlinkAllAndDelete));
            Assert.True(free.IsSuccess, Why(free));
            Assert.Null(free.Texts.TextOf(Client));
            var entry = Written(free.Plan.PropertyMutations.Single().Views.Single()).Entries.Single();
            Assert.Equal("Acme", entry.Value);
            Assert.Null(entry.VariableId);

            Assert.True(Plan(Array.Empty<ProjectVariableScanEntry>(), Remove(ProjectVariableDraftRemoval.Delete)).IsSuccess);
        }

        [Fact]
        public void APropertiesCollectionThatCannotBeWrittenStopsOnlyTheVariablesItNames()
        {
            var newer = Scan("D1", Kit.PropsAt("2.0", Linked(P1, "Cliente", "Acme", Client)));

            var refused = Plan(new[] { newer }, ClientTo("Beta"));
            Assert.False(refused.IsSuccess);
            Assert.StartsWith("Las propiedades de Rack A usan esta variable de texto y esta versión no las puede escribir: ", Why(refused));

            var other = Plan(new[] { newer }, new ProjectVariableDraftRow(Place, false, "UBICACION", "Nave 5", ProjectVariableDraftRemoval.None, VariableType.Text));
            Assert.True(other.IsSuccess, Why(other));

            // The page is not blocked by it (ADR-0039 §3): it says the rack as one that uses the variable, and deleting it is refused.
            var workspace = ProjectVariablesWorkspace.Build(Read(Registry()), new[] { newer });
            Assert.True(workspace.IsEditable, workspace.Error);
            Assert.Equal(new[] { RackPropertyLinks.UnreadableName }, workspace.Variables.Single(variable => variable.Id.Value == Client).Consumers.Single().CustomProperties);
            Assert.False(Plan(new[] { newer }, Remove(ProjectVariableDraftRemoval.Delete)).IsSuccess);
            Assert.False(Plan(new[] { newer }, Remove(ProjectVariableDraftRemoval.UnlinkAllAndDelete)).IsSuccess);
        }

        [Fact]
        public void ThePlanIsWrittenOnlyOverThePropertiesItWasMadeFrom()
        {
            var entries = new[] { Scan("D1", LinkedProps(Linked(P1, "Cliente", "Acme", Client))) };
            var plan = Plan(entries, ClientTo("Beta")).Plan;

            Assert.False(RegistryCommit.Prepare(plan, Read(Registry()), entries).IsBlocked);
            var moved = RegistryCommit.Prepare(plan, Read(Registry()), new[] { Scan("D1", LinkedProps(Linked(P1, "Cliente", "Acme", Client), Entry(P2, "Nota", "a"))) });
            Assert.True(moved.IsBlocked);
            Assert.Equal("Las propiedades de Rack A cambiaron en el dibujo desde que se planeó el cambio: no se escribió nada.", moved.Error);
            Assert.True(RegistryCommit.Prepare(plan, Read(Registry()), Array.Empty<ProjectVariableScanEntry>()).IsBlocked);
        }

        [Fact]
        public void ThePageSaysWhichPropertiesOfWhichRacksFollowAText()
        {
            var entries = new[] { Scan("D1", LinkedProps(Linked(P1, "Cliente", "Acme", Client), Linked(P2, "Empresa", "Acme", Client))), Scan("D2", LinkedProps(Linked(P1, "Cliente", "Acme", Client))) };
            var workspace = ProjectVariablesWorkspace.Build(Read(Registry()), entries);

            var row = workspace.Variables.Single(variable => variable.Id.Value == Client);
            Assert.Equal("Acme", row.DefinitionText);
            var consumer = row.Consumers.Single();
            Assert.Equal(Kit.RackA, consumer.RackId);
            Assert.Equal("Rack A", consumer.RackName);
            Assert.Equal(new[] { "Cliente", "Empresa" }, consumer.CustomProperties);
            Assert.Empty(workspace.Variables.Single(variable => variable.Id.Value == Place).Consumers);
        }

        /// <summary>A template whose formula names a variable that in this drawing is a text opens with its numbers, and says why (ADR-0057).</summary>
        [Fact]
        public void ATemplateWithAFormulaThatNamesATextOpensWithItsNumbers()
        {
            var draft = SelectiveDraftEditor.CreateNew(LinkedPropertyContractCases.Catalog);
            var template = SelectiveLibraryExport.FromEffective(draft.Design, "plantilla", "Plantilla");
            template.TemplateFormulas = new Dictionary<string, string>(StringComparer.Ordinal) { ["selective.palletTolerance"] = "=CLIENTE" };

            var plan = SelectiveTemplateFormulas.Plan(template, Guid.NewGuid().ToString(), null, Read(Registry()), SelectiveLinkedContext.Of(LinkedPropertyContractCases.Catalog));

            Assert.Null(plan.Document);
            Assert.Equal("«Holgura horizontal» queda con 4 in: su fórmula «=CLIENTE» nombra una variable de otro tipo en este dibujo.", plan.Notice);
        }

        // ------------------------------------------------------------------ the properties of the project, at the door

        private static VariablesDoorWrite Write(CustomPropertiesReadResult properties, IReadOnlyList<CustomPropertyDraftEntry> draft, params ProjectVariableDraftRow[] rows)
            => new(1, new SessionId(7), VariablesDoorRules.RegistryFingerprint(Read(Registry())), new ProjectVariablesBatchRequest(rows, Array.Empty<string>()),
                VariablesDoorRules.PropertiesFingerprint(properties), draft);

        private static VariablesWritePlan Door(CustomPropertiesReadResult properties, VariablesDoorWrite write)
            => VariablesDoorRules.PlanWrite(Read(Registry()), Array.Empty<ProjectVariableScanEntry>(), properties, write);

        [Fact]
        public void ThePropertiesOfTheProjectFollowTheTextAlsoWhenThePageDoesNotChangeThem()
        {
            var properties = Collection(Linked(P1, "Cliente", "Acme", Client), Entry(P2, "Nota", "a"));

            var plan = Door(properties, Write(properties, null, ClientTo("Beta")));
            Assert.True(plan.CanWrite, plan.Reason);
            Assert.Equal(new[] { "Beta", "a" }, plan.ProjectProperties.Entries.Select(entry => entry.Value));

            // What the edge of the drawing writes again with those entries and texts is the same.
            var edge = CustomPropertiesBatch.Apply(properties, plan.ProjectEntries, plan.Texts);
            Assert.Equal(Serialize(plan.ProjectProperties), Serialize(edge.Document));

            // Another variable, or only a name, does not touch them.
            Assert.Null(Door(properties, Write(properties, null, new ProjectVariableDraftRow(Place, false, "UBICACION", "Nave 5", ProjectVariableDraftRemoval.None, VariableType.Text))).ProjectProperties);
        }

        [Fact]
        public void ThePropertiesOfTheProjectKeepTheTextOfAVariableThatGoes()
        {
            var properties = Collection(Linked(P1, "Cliente", "Acme", Client));

            var refused = Door(properties, Write(properties, null, Remove(ProjectVariableDraftRemoval.Delete)));
            Assert.False(refused.CanWrite);
            Assert.Contains("la propiedad «Cliente» del proyecto", refused.Reason);

            var plan = Door(properties, Write(properties, null, Remove(ProjectVariableDraftRemoval.UnlinkAllAndDelete)));
            Assert.True(plan.CanWrite, plan.Reason);
            Assert.Equal("Acme", plan.ProjectProperties.Entries.Single().Value);
            Assert.Null(plan.ProjectProperties.Entries.Single().VariableId);

            // A draft that stops following it lets it go at once.
            var draft = Door(properties, Write(properties, new[] { Draft(P1, "Cliente", "Acme") }, Remove(ProjectVariableDraftRemoval.Delete)));
            Assert.True(draft.CanWrite, draft.Reason);
        }

        /// <summary>Hallazgo 4: the properties of the project of a later version that name the text stop its change, and only its change.</summary>
        [Fact]
        public void TheProjectPropertiesThatCannotBeWrittenStopTheChangeOfATheirText()
        {
            var later = ReadText(Kit.PropsAt("2.0", Linked(P1, "Cliente", "Acme", Client)));
            Assert.False(later.CanWrite);

            foreach (var row in new[] { ClientTo("Beta"), Remove(ProjectVariableDraftRemoval.Delete), Remove(ProjectVariableDraftRemoval.UnlinkAllAndDelete) })
            {
                var refused = Door(later, Write(later, null, row));
                Assert.False(refused.CanWrite);
                Assert.StartsWith("Las propiedades del proyecto usan la variable «CLIENTE» y esta versión no las puede escribir: ", refused.Reason);
            }

            var other = Door(later, Write(later, null, new ProjectVariableDraftRow(Place, false, "UBICACION", "Nave 4", ProjectVariableDraftRemoval.None, VariableType.Text)));
            Assert.True(other.CanWrite, other.Reason);
            var renamed = Door(later, Write(later, null, new ProjectVariableDraftRow(Client, false, "EMPRESA", "Acme", ProjectVariableDraftRemoval.None, VariableType.Text)));
            Assert.True(renamed.CanWrite, renamed.Reason);
        }

        /// <summary>
        /// Hallazgos 1, 6, 7 y 10, in the half no test loads (ADR-0003): the properties are written after the redraws and before the one commit;
        /// the cama is redrawn with the envelope it has after «Variables»; the properties of the project are written over the ones the plan read,
        /// and every sweep of the variables says what comes with an external reference.
        /// </summary>
        [Fact]
        public void ThePluginWritesThePropertiesOverTheDrawingOfNow()
        {
            var executor = Code("RackCad.Plugin", "ProjectVariableMutationExecutor.cs");
            InOrder(executor, "destination.Write(", "EraseView(transaction, orphan, stale);", "WriteProperties(transaction, plan, swept);", "transaction.Commit();", "SystemBlockWriter.PurgeAfterCommit(");
            Assert.Single(System.Text.RegularExpressions.Regex.Matches(executor, @"(?<!void )WriteProperties\("));

            var all = Code("RackCad.Plugin", "VentanaRackCad", "RackCadUpdateAllCommands.cs");
            var cama = all.Substring(all.LastIndexOf("case UpdateAllSystem.Cama:", StringComparison.Ordinal));
            InOrder(cama, "RackCommandSupport.FindRackBlocks(_document, write.RackId).Find(block => block.BlockId == blockId).Embed;",
                "RackCamaCommands.ApplyCamaUpdate(_document, blockId, now, plan.Source,");
            InOrder(all, "_projectFingerprint = VariablesDoorRules.PropertiesFingerprint(properties);", "ExecuteProjectDraft(_document, _projectFingerprint, plan.ProjectEntries, plan.Texts)");

            foreach (var sweep in new[] { executor, Code("RackCad.Plugin", "RackVariablesCommands.cs"), Code("RackCad.Plugin", "RackSelectivoCommands.cs") })
                Assert.Contains("envelope.DirectReferenceCount, envelope.IsDependent)", sweep, StringComparison.Ordinal);
            Assert.Contains("record.IsDependent)", Code("RackCad.Plugin", "RackBlockFinder.cs"), StringComparison.Ordinal);
        }

        private static string Code(params string[] path) => WorkspaceHostSource.Code("src/" + string.Join("/", path));

        private static void InOrder(string text, params string[] parts)
        {
            var at = 0;
            foreach (var part in parts)
            {
                var found = text.IndexOf(part, at, StringComparison.Ordinal);
                Assert.True(found >= 0, part);
                at = found + part.Length;
            }
        }

        [Fact]
        public void TheAnswerNamesTheRacksWhosePropertiesChanged()
        {
            var entries = new[] { Scan("D1", LinkedProps(Linked(P1, "Cliente", "Acme", Client))) };
            var plan = Plan(entries, ClientTo("Beta")).Plan;

            var answer = VariablesDoorRules.AnswerForWrite(3, true, Array.Empty<string>(), 0, false, null, null, true, plan.PropertyMutations);
            Assert.Equal(new[] { "Rack A" }, answer.PropertyRacks);
            Assert.Contains("; las propiedades de Rack A tienen ya el texto nuevo", answer.Message);
            Assert.Empty(VariablesDoorRules.AnswerForWrite(3, true, Array.Empty<string>(), 0, false, null, null, true).PropertyRacks);
        }
    }
}
