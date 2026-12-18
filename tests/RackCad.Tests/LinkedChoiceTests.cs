using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json;
using RackCad.Application.Catalogs;
using RackCad.Application.ComputedParameters;
using RackCad.Application.Expressions;
using RackCad.Application.Persistence;
using RackCad.Application.ProjectVariables;
using RackCad.Application.Systems.Selective;
using RackCad.Application.VentanaRackCad;
using RackCad.Domain.RackFrames;
using RackCad.Domain.Systems.Selective;
using RackCad.Domain.Systems.Shared;
using Xunit;
using static RackCad.Tests.PostPeralteCommitFixture;

namespace RackCad.Tests
{
    /// <summary>
    /// I-74 Lote 07 (ADR-0059): the variables of a list and the eight choices of the Selectivo they govern. A variable of a list holds the
    /// text of one option of its list and has no formula; it never enters the formula of a length, and a choice is governed only by a
    /// variable of its own list, by its name. Its value is written with what the list does by hand, and never where the rack does not take it.
    /// </summary>
    public class LinkedChoiceTests
    {
        /// <summary>The variable of a list of these tests, «L»; X stays the length «Peralte».</summary>
        private const string L = H;

        /// <summary>The catalog of the tests, with a second formed post and a second parrilla, so every list has two options to move between.</summary>
        private static RackCatalog Catalog { get; } = WithSecondOptions(PostPeralteCommitFixture.Catalog());

        internal static RackCatalog WithSecondOptions(RackCatalog shared)
        {
            // A copy: the catalog of the base directory is shared by the other tests, and the two lists it changes are new lists.
            var catalog = (RackCatalog)typeof(object).GetMethod("MemberwiseClone", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic)!
                .Invoke(shared, null)!;
            static T Copy<T>(T entry, string id) where T : CatalogEntryBase
            {
                var copy = JsonSerializer.Deserialize<T>(JsonSerializer.Serialize(entry))!;
                copy.Id = id;
                copy.DisplayName = (entry.DisplayName ?? entry.Id) + " B";
                return copy;
            }

            var posts = catalog.PostProfiles.ToList();
            if (posts.Count < 2) posts.Add(Copy(posts[0], posts[0].Id.Trim() + "_B"));
            catalog.PostProfiles = posts;
            var safety = catalog.SafetyElements.ToList();
            foreach (var family in new[] { SelectiveSafetyDefaults.TopeType, SelectiveSafetyDefaults.ParrillaType, SelectiveSafetyDefaults.BotaType,
                         SelectiveSafetyDefaults.LateralType, SelectiveSafetyDefaults.DesviadorType })
            {
                var variants = SelectiveSafetyFamilies.VariantsOfType(safety, family);
                if (variants.Count == 1) safety.Insert(safety.IndexOf(variants[0]) + 1, Copy(variants[0], variants[0].Id.Trim() + "_B"));
            }

            catalog.SafetyElements = safety;
            return catalog;
        }

        private static SelectiveLinkedContext Context => SelectiveLinkedContext.Of(Catalog);

        internal static string ChoiceJson(string id, string name, VariableType type, string text)
            => "{\"VariableId\":" + JsonSerializer.Serialize(id) + ",\"Name\":" + JsonSerializer.Serialize(name) + ",\"Type\":\"" + type
               + "\",\"Definition\":{\"Kind\":\"choice\",\"Text\":" + JsonSerializer.Serialize(text) + "}}";

        private static ProjectVariablesDocument Register(VariableType type, string text, double x = 5.0)
            => G9ContractTestSupport.Registry(G9ContractTestSupport.Literal(X, "Peralte", x), ChoiceJson(L, "L", type, text));

        private static UsableProjectVariablesRegistry Usable(ProjectVariablesDocument document)
        {
            var accreditation = UsableProjectVariablesRegistry.Accredit(Read(document));
            Assert.True(accreditation.IsUsable, accreditation.Error);
            return accreditation.Registry;
        }

        private static SelectiveLinkedPropertyDescriptor Row(string token)
        {
            Assert.True(Context.Properties.TryGetDescriptor(PropertyId.Parse(token), out var row), token);
            return row;
        }

        private static IReadOnlyList<ChoiceOption> Options(VariableType type)
        {
            var options = SelectiveChoiceOffers.Options(type, Catalog);
            Assert.True(options.Count >= 2, VariableTypes.ListName(type) + " necesita dos opciones en el catálogo de las pruebas");
            return options;
        }

        // ------------------------------------------------------------------ the codes and the types

        [Fact]
        public void AnOptionTravelsAsTheSameWholeNumberAndComesBackAsItsText()
        {
            var a = ChoiceCodes.Of("LARGUERO_A");
            Assert.Equal(a, ChoiceCodes.Of(" larguero_a "));
            Assert.NotEqual(a, ChoiceCodes.Of("LARGUERO_B"));
            Assert.True(a >= 1.0 && a == Math.Floor(a));
            Assert.True(ChoiceCodes.TryText(a, out var text));
            Assert.Equal("LARGUERO_A", text);
            Assert.True(ChoiceCodes.Same("Standard", " standard"));

            foreach (var other in new[] { 0.0, -1.0, 0.5, double.NaN, double.PositiveInfinity, 1e12 })
            {
                Assert.False(ChoiceCodes.TryText(other, out _), other.ToString());
            }

            Assert.Null(ChoiceCodes.OfOrNull(" "));
            Assert.Throws<ArgumentException>(() => ChoiceCodes.Of(""));
        }

        [Fact]
        public void ThereIsOneTypeOfVariableForEachList()
        {
            // I-74 Lote 16: the roller of a bed and the side of a safety piece; Lote 17: the beds of a Push Back; Lote 18: where the tope goes and against what, the type of cabecera and the dimension style;
            // Lote 20: the profile, the sides, the arrangement, the end plate and the brace of a Cantiléver, and the type of a loose cama.
            // I-78: the sides of the larguero of a cell of a Selectivo.
            Assert.Equal(24, VariableTypes.Choices.Count);
            Assert.All(VariableTypes.Choices, type => Assert.True(VariableTypes.IsSupported(type) && VariableTypes.IsChoice(type)));
            Assert.False(VariableTypes.IsChoice(VariableType.Length));
            Assert.False(VariableTypes.IsChoice(VariableType.Boolean));
            Assert.Equal("Lista: Larguero", VariableTypes.Name(VariableType.ChoiceBeam));
            Assert.Equal("Variante de tope", VariableTypes.ListName(VariableType.ChoiceTopeVariant));
            Assert.Equal("Rodillo", VariableTypes.ListName(VariableType.ChoiceRoller));
            Assert.Equal("Lado de seguridad", VariableTypes.ListName(VariableType.ChoiceSide));
            Assert.Equal(PushBackBeds.Options.Select(option => option.Text), SelectiveChoiceOffers.Options(VariableType.ChoiceBeds, null).Select(option => option.Text));
            Assert.True(VariableTypes.TryParseToken("ChoicePost", out var post));
            Assert.Equal(VariableType.ChoicePost, post);

            Assert.True(VariableTypes.Admits(VariableType.ChoiceDimensions, ChoiceCodes.Of("Standard")));
            Assert.False(VariableTypes.Admits(VariableType.ChoiceDimensions, 0.0));
            Assert.False(VariableTypes.Admits(VariableType.ChoiceDimensions, 2.5));
        }

        [Fact]
        public void EachListOffersTheOptionsOfItsListInTheWindow()
        {
            Assert.Equal(new[] { "None", "Minimal", "Standard", "Detailed" }, SelectiveChoiceOffers.Options(VariableType.ChoiceDimensions, null).Select(o => o.Text));
            Assert.Equal("Estándar", SelectiveChoiceOffers.Label(VariableType.ChoiceDimensions, "standard", null));
            Assert.Equal(Catalog.BeamProfiles.Select(b => b.Id.Trim()).Distinct(StringComparer.OrdinalIgnoreCase).OrderBy(id => id, StringComparer.Ordinal),
                Options(VariableType.ChoiceBeam).Select(o => o.Text).OrderBy(id => id, StringComparer.Ordinal));
            Assert.Equal(RackHeaderPosts.For(Catalog, FrameConstruction.Formed).Select(p => p.Id.Trim()).Distinct().OrderBy(id => id, StringComparer.Ordinal),
                Options(VariableType.ChoicePost).Select(o => o.Text).OrderBy(id => id, StringComparer.Ordinal));
            foreach (var type in new[] { VariableType.ChoiceTopeVariant, VariableType.ChoiceParrillaVariant, VariableType.ChoiceBotaVariant,
                         VariableType.ChoiceLateralVariant, VariableType.ChoiceDesviadorVariant })
            {
                var family = SelectiveChoiceOffers.FamilyOf(type);
                Assert.Equal(SelectiveSafetyFamilies.VariantsOfType(Catalog.SafetyElements, family).Select(v => v.Id.Trim()),
                    SelectiveChoiceOffers.Options(type, Catalog).Select(o => o.Text));
            }
        }

        // ------------------------------------------------------------------ the register

        [Fact]
        public void ARegisterWithAVariableOfAListIsReadWithItsTypeAndTheNumberOfItsOption()
        {
            var beam = Options(VariableType.ChoiceBeam)[1].Text;
            var usable = Usable(Register(VariableType.ChoiceBeam, beam));
            Assert.True(usable.TryGetTarget(VariableId.Parse(L), out var target));
            Assert.Equal(VariableType.ChoiceBeam, target.VariableType);

            var evaluation = RegistryEvaluation.Evaluate(ProjectVariablesExpressionAdapter.From(usable));
            Assert.Equal(ChoiceCodes.Of(beam), evaluation.Result(SymbolId.ProjectVariable(L)).Value);
        }

        [Theory]
        [InlineData("{\"Kind\":\"choice\",\"Text\":\"\"}", "ChoiceBeam")]
        [InlineData("{\"Kind\":\"literal\",\"Value\":3}", "ChoiceBeam")]
        [InlineData("{\"Kind\":\"choice\",\"Text\":\"A\",\"Value\":3}", "ChoiceBeam")]
        [InlineData("{\"Kind\":\"choice\",\"Text\":\"A\"}", "Length")]
        public void ARegisterWithAWrongOptionIsNotRead(string definition, string type)
        {
            var json = "{\"VariableId\":" + JsonSerializer.Serialize(L) + ",\"Name\":\"L\",\"Type\":\"" + type + "\",\"Definition\":" + definition + "}";
            var read = new ProjectVariablesStore().Deserialize(G8ContractTestSupport.RegistryJson(json));
            Assert.NotEqual(ProjectVariablesReadOutcome.Readable, read.Outcome);
        }

        private static ProjectVariablesBatchResult Batch(ProjectVariablesDocument register, params ProjectVariableDraftRow[] rows)
            => ProjectVariablesBatch.Plan(Read(register), Array.Empty<ProjectVariableScanEntry>(), new ProjectVariablesBatchRequest(rows, Array.Empty<string>()), Context);

        private static string ErrorOf(ProjectVariablesBatchResult result, string key)
            => Assert.Single(result.Errors, error => error.Key == key).Text;

        [Fact]
        public void ANewVariableOfAListIsCreatedWithItsTypeAndTheTextOfItsOption()
        {
            var register = G9ContractTestSupport.Registry(G9ContractTestSupport.Literal(X, "Peralte", 5.0));
            var result = Batch(register, new ProjectVariableDraftRow("nueva", true, "COTAS", "Standard", Type: VariableType.ChoiceDimensions));

            Assert.True(result.IsSuccess, string.Join(" | ", result.Errors.Select(error => error.Text)));
            Assert.Equal(ChoiceCodes.Of("Standard"), result.FinalValues["nueva"]);
            var written = Assert.Single(result.Plan.RegistryMutation.ApplyTo(register).Variables, variable => variable.Name == "COTAS");
            Assert.Equal(VariableType.ChoiceDimensions.ToString(), written.Type);
            Assert.Equal(ProjectVariableDefinitionDocument.ChoiceKind, written.Definition.Kind);
            Assert.Equal("Standard", written.Definition.Text);
            Assert.Null(written.Definition.Value);
        }

        [Theory]
        [InlineData("=Peralte", "Una variable de lista no tiene fórmula: elige una opción de su lista.")]
        [InlineData("", "Elige una opción de la lista.")]
        public void AVariableOfAListTakesNoFormula(string text, string says)
        {
            var result = Batch(Register(VariableType.ChoiceDimensions, "Minimal"), new ProjectVariableDraftRow("nueva", true, "COTAS", text, Type: VariableType.ChoiceDimensions));
            Assert.Equal(says, ErrorOf(result, "nueva"));

            var changed = Batch(Register(VariableType.ChoiceDimensions, "Minimal"), new ProjectVariableDraftRow(L, false, "L", text));
            Assert.Equal(says, ErrorOf(changed, L));
        }

        [Fact]
        public void AVariableOfAListHoldsOnlyAnOptionOfItsList()
        {
            // Revisión única, hallazgo 3: «Cotas» always, a list of the catalog with the products of the window.
            var cotas = Batch(Register(VariableType.ChoiceDimensions, "Minimal"), new ProjectVariableDraftRow("nueva", true, "COTAS", "FOO", Type: VariableType.ChoiceDimensions));
            Assert.Equal("«FOO» no es una opción de la lista «Cotas».", ErrorOf(cotas, "nueva"));
            var beam = Batch(Register(VariableType.ChoiceBeam, Options(VariableType.ChoiceBeam)[0].Text), new ProjectVariableDraftRow(L, false, "L", "NO_ES_UN_LARGUERO"));
            Assert.Equal("«NO_ES_UN_LARGUERO» no es una opción de la lista «Larguero».", ErrorOf(beam, L));

            // The single operations have no products: they know the list of «Cotas».
            Assert.Equal("«FOO» no es una opción de la lista «Cotas».", ProjectVariableMutationPreflight.Create(
                Register(VariableType.ChoiceDimensions, "Minimal"), "C2", VariableType.ChoiceDimensions, VariableDefinition.Literal(ChoiceCodes.Of("FOO"))).Error);
        }

        [Fact]
        public void AVariableOfAListOfTheDrawingChangesItsOptionAndKeepsItsType()
        {
            var register = Register(VariableType.ChoiceDimensions, "Minimal");
            var result = Batch(register, new ProjectVariableDraftRow(L, false, "L", "Detailed", Type: VariableType.Length));

            Assert.True(result.IsSuccess, string.Join(" | ", result.Errors.Select(error => error.Text)));
            var written = Assert.Single(result.Plan.RegistryMutation.ApplyTo(register).Variables, variable => variable.VariableId == L);
            Assert.Equal(VariableType.ChoiceDimensions.ToString(), written.Type);
            Assert.Equal("Detailed", written.Definition.Text);
        }

        [Theory]
        [InlineData("=L")]
        [InlineData("=L*2")]
        [InlineData("=Peralte+L")]
        public void AVariableOfAListNeverEntersTheFormulaOfALength(string formula)
        {
            var result = Batch(Register(VariableType.ChoiceBeam, Options(VariableType.ChoiceBeam)[0].Text), new ProjectVariableDraftRow("nueva", true, "ALTO", formula));
            Assert.Equal("«L» es una variable de lista (Larguero): no entra en una fórmula.", ErrorOf(result, "nueva"));
        }

        [Fact]
        public void TheSingleOperationsOfTheRegisterKeepTheSameRules()
        {
            var register = Register(VariableType.ChoiceDimensions, "Minimal");
            var noEntries = Array.Empty<ProjectVariableScanEntry>();
            const string Refused = "Una variable de lista solo vale una opción de su lista, sin fórmula.";

            Assert.True(ProjectVariableMutationPreflight.Create(register, "C2", VariableType.ChoiceDimensions, VariableDefinition.Literal(ChoiceCodes.Of("None"))).IsSuccess);
            Assert.Equal(Refused, ProjectVariableMutationPreflight.Create(register, "C2", VariableType.ChoiceDimensions, VariableDefinition.Literal(0.5)).Error);
            Assert.Equal(Refused, ProjectVariableMutationPreflight.ChangeDefinition(register, VariableId.Parse(L),
                G9ContractTestSupport.ExpressionDefinition(BoundExpression.Reference(SymbolId.ProjectVariable(X))), noEntries).Error);
            Assert.Equal("«L» es una variable de lista (Cotas): no entra en una fórmula.",
                ProjectVariableMutationPreflight.ChangeDefinition(register, VariableId.Parse(X),
                    G9ContractTestSupport.ExpressionDefinition(BoundExpression.Reference(SymbolId.ProjectVariable(L))), noEntries).Error);
        }

        [Fact]
        public void TheWorkspaceShowsTheOptionOfAVariableOfAList()
        {
            var row = Assert.Single(ProjectVariablesWorkspace.Build(Read(Register(VariableType.ChoiceDimensions, "Detailed")),
                Array.Empty<ProjectVariableScanEntry>(), Context).Variables, r => r.Id.Value == L);
            Assert.Equal("Detailed", row.DefinitionText);
        }

        // ------------------------------------------------------------------ a choice takes only the name of a variable of its list

        [Fact]
        public void AChoiceIsGovernedOnlyByTheNameOfAVariableOfItsList()
        {
            var context = LinkedPropertyAuthoringContext.For(Row(SelectiveChoiceProperties.Dimensions.Value), Usable(Register(VariableType.ChoiceDimensions, "Detailed")));
            var authoring = new LinkedPropertyExpressionAuthoring(context);

            var linked = authoring.Run("=L");
            Assert.True(linked.Succeeded);
            Assert.Equal(ChoiceCodes.Of("Detailed"), linked.Value);
            foreach (var other in new[] { "=L+0", "=1", "=L*1" })
            {
                Assert.Equal(LinkedPropertyEditDiagnosticCode.OnlyAVariable, Assert.Single(authoring.Run(other).Diagnostics).Code);
            }

            // A length is not offered to a choice, nor a variable of another list.
            Assert.Equal(LinkedPropertyEditDiagnosticCode.UnknownSymbol, authoring.Run("=Peralte").Diagnostics.First().Code);
            Assert.Equal(new[] { L }, context.DirectSelectionOptions().Select(option => option.VariableId.Value));
            var beam = LinkedPropertyAuthoringContext.For(Row("selective.cell.beam@1.1.1"), Usable(Register(VariableType.ChoiceDimensions, "Detailed")));
            Assert.Empty(beam.DirectSelectionOptions());
            Assert.False(new LinkedPropertyExpressionAuthoring(beam).Run("=L").Succeeded);
        }

        [Fact]
        public void TheFieldOfAChoiceTakesOnlyTheNameOfAVariable()
        {
            var context = LinkedPropertyAuthoringContext.For(Row(SelectiveChoiceProperties.Dimensions.Value), Usable(Register(VariableType.ChoiceDimensions, "Minimal")));
            var session = new LinkedPropertyEditSession(LinkedPropertyEditState.Literal(ChoiceCodes.Of("Standard")), context.DirectSelectionOptions(), context);
            Assert.Equal(string.Empty, session.Text);

            foreach (var typed in new[] { "Standard", "2", "" })
            {
                session.Type(typed);
                Assert.False(session.TryCommitByEnter(out var error), typed);
                Assert.Equal(LinkedPropertyEditSession.ChoiceLiteralMessage, error);
                session.Cancel();
            }

            session.Type("=L");
            Assert.True(session.TryCommitByEnter(out var linkError), linkError);
            Assert.True(session.Committed.IsReference);
            Assert.True(session.TryGetEffectiveValue(out var value));
            Assert.Equal(ChoiceCodes.Of("Minimal"), value);
        }

        [Fact]
        public void TheListOfVariablesShowsTheOptionOfAVariableOfAList()
        {
            var options = LinkedPropertyAuthoringContext.For(Row(SelectiveChoiceProperties.Dimensions.Value), Usable(Register(VariableType.ChoiceDimensions, "Detailed"))).DirectSelectionOptions();
            Assert.StartsWith("L = Detailed", Assert.Single(options).DisplayText);
        }

        // ------------------------------------------------------------------ the eight choices in a rack

        public static TheoryData<string, string> Eight => new()
        {
            // The choice and the case whose rack has its element (a cell of another fondo, a family).
            { "selective.cell.beam@1.2.3", "selective.cell.beamLength@1.2.3" },
            { "selective.postProfile", ProjectPropertyIds.SelectiveVerticalClearanceToken },
            { "selective.dimensions", ProjectPropertyIds.SelectiveVerticalClearanceToken },
            { "selective.safety.topeVariante", "selective.safety.topeSaque" },
            { "selective.safety.parrillaVariante", "selective.safety.parrillaAncho" },
            { "selective.safety.botaVariante", ProjectPropertyIds.SelectiveVerticalClearanceToken },
            { "selective.safety.lateralVariante", ProjectPropertyIds.SelectiveVerticalClearanceToken },
            { "selective.safety.desviadorVariante", "selective.safety.desviadorLongitud" },
        };

        [Fact]
        public void TheEightAreEveryChoiceOfTheCatalogue()
        {
            var tokens = Eight.Select(row => (string)row[0]).Select(token => token.Split('@')[0]).OrderBy(token => token, StringComparer.Ordinal);
            // I-74 Lote 12: the back larguero holds only with the front one of its cell; its cases are in LinkedBackBeamTests.
            Assert.Equal(LinkedPropertyContractCases.ChoiceTokens.Concat(LinkedPropertyContractCases.ChoiceElementRows)
                .Where(token => token != "selective.cell.backBeam" && token != "selective.headerType" && token != "selective.dimensionStyle" // LinkedHeaderTypeTests, LinkedDimensionStyleTests
                    && token != "selective.cell.beamSides" // I-78: a fixed list, not of the catalogue; its cases are in SelectiveBeamSidesTests
                    && !LinkedPropertyContractCases.SafetyChoiceRows.Contains(token)) // LinkedSafetyFieldTests
                .OrderBy(token => token, StringComparer.Ordinal), tokens);
        }

        // The rack of a case, with the family of a variant when the case does not bring it.
        private static SelectivePalletDesign DesignOf(string token, string caseToken)
        {
            var @case = LinkedPropertyContractCases.Of(caseToken);
            var design = @case.Design(@case.Valid);
            var family = SelectiveChoiceOffers.FamilyOf(Row(token).VariableType);
            if (family != null && SelectiveSafetyFamilies.SelectedOfType(design.SafetySelections, Catalog.SafetyElements, family) == null)
            {
                var safety = design.SafetySelections.ToList();
                RackCadSafetyEdit.SetVariant(safety, Catalog, family, Options(Row(token).VariableType)[0].Text, RackCadSafetySystem.Selective, design.Bays.Count + 1);
                design.SafetySelections.Clear();
                foreach (var selection in safety) design.SafetySelections.Add(selection);
            }

            return design;
        }

        // An option of the list that is not the one the rack has.
        private static string OtherThan(SelectiveLinkedPropertyDescriptor row, double? current)
            => Options(row.VariableType).First(option => !current.HasValue || ChoiceCodes.OfOrNull(option.Text) != current).Text;

        [Theory]
        [MemberData(nameof(Eight))]
        public void EachChoiceOpensWithTheOptionOfItsVariable(string token, string caseToken)
        {
            var design = DesignOf(token, caseToken);
            var row = Row(token);
            var before = SelectiveLinkedValues.Value(row, design, Context);
            Assert.True(before.HasValue, token + " no está en el rack");

            var governs = OtherThan(row, before);
            var open = SelectiveEditorOpen.Resolve(Rack(design, RackA, (token, L)), Read(Register(row.VariableType, governs)), Context);

            Assert.True(open.IsOpen, open.Error);
            Assert.Equal(ChoiceCodes.Of(governs), SelectiveLinkedValues.Value(row, open.Design, Context));
            Assert.True(open.LinkedPropertyStates[PropertyId.Parse(token)].IsReference);
        }

        [Theory]
        [MemberData(nameof(Eight))]
        public void EachChoiceLinkedInTheDraftIsWrittenAndUnlinkedKeepsItsOption(string token, string caseToken)
        {
            var draft = SelectiveDraftEditor.CreateNew(Catalog);
            Assert.True(draft.LoadFrom(DesignOf(token, caseToken), new Dictionary<PropertyId, LinkedPropertyEditState>(), "Selectivo A"), draft.LastError);
            Assert.True(draft.Recompose(), draft.LastError);
            var property = PropertyId.Parse(token);
            var row = Row(token);
            var before = SelectiveLinkedValues.Value(row, draft.Design, Context)!.Value;
            var other = ChoiceCodes.Of(OtherThan(row, before));

            Assert.True(draft.IsChoice(property));
            Assert.Null(draft.SetLinkedSource(property, LinkedPropertyEditState.Reference(before, VariableId.Parse(L)), other).Error);
            Assert.Equal(other, SelectiveLinkedValues.Value(row, draft.Design, Context));
            Assert.True(draft.LinkedPropertyFinalStates[property].IsReference);

            // «Desvincular»: the choice stays with the option the variable gave it, as a measure stays with its number.
            Assert.Null(draft.SetLinkedSource(property, LinkedPropertyEditState.Literal(other), other).Error);
            Assert.False(draft.LinkedPropertyFinalStates[property].IsReference);
            Assert.Equal(other, SelectiveLinkedValues.Value(row, draft.Design, Context));
        }

        [Fact]
        public void TheChoicesOfTheRackGovernWhatTheDraftDraws()
        {
            var draft = SelectiveDraftEditor.CreateNew(Catalog);
            Assert.Equal(DimensionDetail.None, draft.Dimensions);
            Assert.Null(draft.SetLinkedSource(SelectiveChoiceProperties.Dimensions,
                LinkedPropertyEditState.Reference(ChoiceCodes.Of("None"), VariableId.Parse(L)), ChoiceCodes.Of("Detailed")).Error);
            Assert.Equal(DimensionDetail.Detailed, draft.Dimensions);
            Assert.Equal(DimensionDetail.Detailed, draft.Design.Dimensions);

            var post = OtherThan(Row(SelectiveChoiceProperties.Post.Value), ChoiceCodes.OfOrNull(draft.PostId));
            Assert.Null(draft.SetLinkedSource(SelectiveChoiceProperties.Post,
                LinkedPropertyEditState.Reference(ChoiceCodes.Of(draft.PostId), VariableId.Parse(L)), ChoiceCodes.Of(post)).Error);
            Assert.Equal(post, draft.PostId);
            Assert.Equal(post, draft.Design.PostId);
        }

        // ------------------------------------------------------------------ what a value does when it is written

        [Fact]
        public void ALargueroOfAVariableTakesAPeralteItAdmitsAsTheListOfTheCellDoes()
        {
            var draft = SelectiveDraftEditor.CreateNew(Catalog);
            Assert.True(draft.Recompose(), draft.LastError);
            var cell = SelectivePlace.Cell(0, 0, 1).Of(SelectiveChoiceProperties.Beam);
            var current = draft.Cell(0, 0, 1);
            var beam = Catalog.BeamProfiles.FirstOrDefault(b => PeralteList.Parse(b.Peraltes) is { Count: > 0 } peraltes
                && !peraltes.Any(p => Math.Abs(p - current.BeamPeralte) < 1e-9));
            Assert.True(beam != null, "el catálogo de las pruebas necesita un larguero que no admita el peralte " + current.BeamPeralte);

            Assert.Null(draft.SetLinkedSource(cell, LinkedPropertyEditState.Reference(ChoiceCodes.Of(current.BeamId), VariableId.Parse(L)), ChoiceCodes.Of(beam.Id.Trim())).Error);
            Assert.Equal(beam.Id.Trim(), draft.Cell(0, 0, 1).BeamId);
            Assert.Equal(PeralteList.Parse(beam.Peraltes)[0], draft.Cell(0, 0, 1).BeamPeralte);

            // The same where a variable writes it when the rack is drawn again: the document and the design.
            var at = SelectivePlace.Cell(0, 1, 2);
            var fresh = SelectiveDraftEditor.CreateNew(Catalog).Design;
            var authored = Rack(fresh, RackA);
            var peralte = SelectivePlaces.Cell(authored, at).BeamPeralte;
            // In the document a larguero is the literal the cell had before its variable: the peralte of the cell is its own (hallazgo 1).
            Assert.True(SelectiveLinkedValues.TryWrite(Row(at.Of(SelectiveChoiceProperties.Beam).Value), authored, ChoiceCodes.Of(beam.Id.Trim()), Context, out var problem), problem);
            Assert.Equal(beam.Id.Trim(), SelectivePlaces.Cell(authored, at).BeamId);
            Assert.Equal(peralte, SelectivePlaces.Cell(authored, at).BeamPeralte);
            Assert.True(SelectiveLinkedValues.TryWrite(Row(at.Of(SelectiveChoiceProperties.Beam).Value), fresh, ChoiceCodes.Of(beam.Id.Trim()), Context, out problem), problem);
            Assert.Equal(PeralteList.Parse(beam.Peraltes)[0], SelectivePlaces.Cell(fresh, at).BeamPeralte);
        }

        [Fact]
        public void TheLargueroACellHadBeforeItsVariableKeepsThePeralteOfTheCell()
        {
            // Revisión única, hallazgo 1. The cell has A; its variable gives B with a peralte P that B admits and A does not. The document
            // keeps A (the frozen literal) with the P of the cell, and drawn again the cell is B with P: what was drawn is what was kept.
            var design = SelectiveDraftEditor.CreateNew(Catalog).Design;
            var at = SelectivePlace.Cell(0, 0, 1);
            var a = SelectivePlaces.Cell(design, at).BeamId;
            var ofA = PeralteList.Parse(Catalog.BeamProfiles.First(beam => ChoiceCodes.Same(beam.Id, a)).Peraltes);
            var (b, p) = Catalog.BeamProfiles.SelectMany(beam => PeralteList.Parse(beam.Peraltes).Select(peralte => (Id: beam.Id.Trim(), Peralte: peralte)))
                .First(pair => !ofA.Any(admitted => Math.Abs(admitted - pair.Peralte) < 1e-9));
            var row = Row(at.Of(SelectiveChoiceProperties.Beam).Value);
            var authored = Rack(design, RackA, (at.Of(SelectiveChoiceProperties.Beam).Value, L));

            var drawn = SelectiveDraftEditor.CreateNew(Catalog).Design;
            SelectivePlaces.Cell(drawn, at).BeamId = b;
            SelectivePlaces.Cell(drawn, at).BeamPeralte = p;
            var next = authored.WithDesign(drawn, null, null, Context);
            Assert.Equal(a, SelectivePlaces.Cell(next, at).BeamId);
            Assert.Equal(p, SelectivePlaces.Cell(next, at).BeamPeralte);

            var again = SelectiveDraftEditor.CreateNew(Catalog).Design;
            SelectivePlaces.Cell(again, at).BeamPeralte = p;
            Assert.True(SelectiveLinkedValues.TryWrite(row, again, ChoiceCodes.Of(b), Context, out var problem), problem);
            Assert.Equal((b, p), (SelectivePlaces.Cell(again, at).BeamId, SelectivePlaces.Cell(again, at).BeamPeralte));
        }

        [Fact]
        public void UnlinkingALargueroKeepsThePeralteItIsDrawnWith()
        {
            // Re-revisión, A. The cell keeps A with its peralte P; its variable gives C, which does not admit P, so it is drawn C with the
            // first peralte C admits. «Desvincular» and «Desvincular todos y eliminar» say the rack keeps its value of now: C with that peralte.
            var design = SelectiveDraftEditor.CreateNew(Catalog).Design;
            var at = SelectivePlace.Cell(0, 0, 1);
            var token = at.Of(SelectiveChoiceProperties.Beam);
            var p = SelectivePlaces.Cell(design, at).BeamPeralte;
            var c = Catalog.BeamProfiles.First(beam => PeralteList.Parse(beam.Peraltes) is { Count: > 0 } peraltes && !peraltes.Any(q => Math.Abs(q - p) < 1e-9));
            var drawnWith = PeralteList.Parse(c.Peraltes)[0];
            var register = Register(VariableType.ChoiceBeam, c.Id.Trim());
            var entries = new[] { View(Rack(design, RackA, (token.Value, L))) };

            var unlinked = ProjectVariableMutationPreflight.Unlink(register, RackA, token, entries, Context);
            Assert.True(unlinked.IsSuccess, unlinked.Error);
            var rack = Assert.Single(unlinked.Plan.RackMutations);
            Assert.Equal((c.Id.Trim(), drawnWith), (SelectivePlaces.Cell(rack.AuthoredOutput, at).BeamId, SelectivePlaces.Cell(rack.AuthoredOutput, at).BeamPeralte));
            Assert.Equal(drawnWith, SelectivePlaces.Cell(rack.EffectiveOutput, at).BeamPeralte);

            var deleted = ProjectVariableMutationPreflight.UnlinkAllAndDelete(register, VariableId.Parse(L), entries, Context);
            Assert.True(deleted.IsSuccess, deleted.Error);
            rack = Assert.Single(deleted.Plan.RackMutations);
            Assert.Equal((c.Id.Trim(), drawnWith), (SelectivePlaces.Cell(rack.AuthoredOutput, at).BeamId, SelectivePlaces.Cell(rack.AuthoredOutput, at).BeamPeralte));
        }

        [Fact]
        public void RepairingALargueroLetsItsLiteralGovernWithAPeralteItAdmits()
        {
            // Re-revisión, A. The document keeps A with the peralte P its variable made it take (hallazgo 1), and A does not admit P. Its
            // variable is gone; repaired, A governs again with a peralte it admits, as the list of the cell does by hand.
            var design = SelectiveDraftEditor.CreateNew(Catalog).Design;
            var at = SelectivePlace.Cell(0, 0, 1);
            var a = SelectivePlaces.Cell(design, at).BeamId;
            var ofA = PeralteList.Parse(Catalog.BeamProfiles.First(beam => ChoiceCodes.Same(beam.Id, a)).Peraltes);
            var p = Catalog.BeamProfiles.SelectMany(beam => PeralteList.Parse(beam.Peraltes)).First(q => !ofA.Any(admitted => Math.Abs(admitted - q) < 1e-9));
            var authored = Rack(design, RackA, (at.Of(SelectiveChoiceProperties.Beam).Value, Missing));
            SelectivePlaces.Cell(authored, at).BeamPeralte = p;

            var repaired = ProjectVariableMutationPreflight.RepairBrokenRack(Register(VariableType.ChoiceBeam, a), RackA, new[] { View(authored) }, true, Context);
            Assert.True(repaired.IsSuccess, repaired.Error);
            var rack = Assert.Single(repaired.Plan.RackMutations);
            Assert.Equal(a, SelectivePlaces.Cell(rack.AuthoredOutput, at).BeamId);
            Assert.Contains(SelectivePlaces.Cell(rack.AuthoredOutput, at).BeamPeralte, ofA);
            Assert.Equal(SelectivePlaces.Cell(rack.AuthoredOutput, at).BeamPeralte, SelectivePlaces.Cell(rack.EffectiveOutput, at).BeamPeralte);
        }

        [Fact]
        public void TheGateOfTheBomJudgesAStructuralRackByTheLargueroItsVariableGives()
        {
            // Re-revisión, B. A structural rack whose cell keeps, from before its variable, a larguero that does not bolt: the BOM total
            // judges it by what its variable says, as the rack is drawn, and the reason, where it blocks, says how to get out.
            var draft = SelectiveDraftEditor.CreateNew(Catalog);
            Assert.True(draft.Recompose(), draft.LastError);
            var formed = draft.Cell(0, 0, 0).BeamId;
            var structural = RackHeaderPosts.For(Catalog, FrameConstruction.StructuralBolted).First();
            Assert.Null(draft.ChangeHeaderType(FrameConstruction.StructuralBolted, structural, new RackHeaderTypeMemory(), out _).Error);
            Assert.True(draft.Recompose(), draft.LastError);
            var bolts = draft.Cell(0, 0, 1).BeamId;
            Assert.NotEqual(formed, bolts);
            var at = SelectivePlace.Cell(0, 0, 1); // N2: a larguero on a beam, not N1 on the floor
            var authored = Rack(draft.Design, RackA, (at.Of(SelectiveChoiceProperties.Beam).Value, L));
            SelectivePlaces.Cell(authored, at).BeamId = formed;
            var json = new SelectivePalletDesignStore().Serialize(authored);

            var byItsLiteral = RackOutputVerdict.HandlerBlockedReason(RackEmbedDocument.KindSelective, json, Catalog);
            Assert.Contains("no conecta", byItsLiteral);
            Assert.Contains("cámbiala en «Variables» o desvincúlalo", byItsLiteral);
            Assert.Null(RackOutputVerdict.HandlerBlockedReason(RackEmbedDocument.KindSelective, json, Catalog, Register(VariableType.ChoiceBeam, bolts)));
            Assert.Contains("no conecta", RackOutputVerdict.HandlerBlockedReason(RackEmbedDocument.KindSelective, json, Catalog, Register(VariableType.ChoiceBeam, formed)));
        }

        [Fact]
        public void TheProposalOfATypeOfCabeceraLeavesTheLargueroAVariableGoverns()
        {
            // Revisión única, hallazgo 2: the larguero of the type the rack had is proposed again for the new type, except where a variable
            // governs it; the draft is never left with a governed cell its variable does not say.
            var draft = SelectiveDraftEditor.CreateNew(Catalog);
            Assert.True(draft.Recompose(), draft.LastError);
            var formed = draft.Cell(0, 0, 0).BeamId;
            var governed = SelectivePlace.Cell(0, 0, 0).Of(SelectiveChoiceProperties.Beam);
            Assert.Null(draft.SetLinkedSource(governed, LinkedPropertyEditState.Reference(ChoiceCodes.Of(formed), VariableId.Parse(L)), ChoiceCodes.Of(formed)).Error);

            var structural = RackHeaderPosts.For(Catalog, FrameConstruction.StructuralBolted).First();
            Assert.Null(draft.ChangeHeaderType(FrameConstruction.StructuralBolted, structural, new RackHeaderTypeMemory(), out _).Error);
            Assert.True(draft.Recompose(), draft.LastError);
            Assert.Equal(formed, draft.Cell(0, 0, 0).BeamId);
            Assert.NotEqual(formed, draft.Cell(0, 0, 1).BeamId); // the others take the larguero that bolts there
            Assert.True(draft.IsLinked(governed));

            // And the draft goes on: back to formed, every cell has the larguero of before.
            var post = RackHeaderPosts.For(Catalog, FrameConstruction.Formed).First();
            Assert.Null(draft.ChangeHeaderType(FrameConstruction.Formed, post, new RackHeaderTypeMemory(), out _).Error);
            Assert.True(draft.Recompose(), draft.LastError);
            Assert.Equal(new[] { formed, formed }, new[] { draft.Cell(0, 0, 0).BeamId, draft.Cell(0, 0, 1).BeamId });
        }

        [Fact]
        public void TheListOfTheLargueroDoesNotWriteACellItsVariableGoverns()
        {
            var draft = SelectiveDraftEditor.CreateNew(Catalog);
            Assert.True(draft.Recompose(), draft.LastError);
            var cell = SelectivePlace.Cell(0, 0, 0).Of(SelectiveChoiceProperties.Beam);
            var before = draft.Cell(0, 0, 0).BeamId;
            var other = OtherThan(Row("selective.cell.beam@1.1.1"), ChoiceCodes.Of(before));
            Assert.Null(draft.SetLinkedSource(cell, LinkedPropertyEditState.Reference(ChoiceCodes.Of(before), VariableId.Parse(L)), ChoiceCodes.Of(before)).Error);

            var cells = new[] { new SelectiveMatrixPosition(0, 0), new SelectiveMatrixPosition(1, 0) };
            Assert.Equal(1, draft.GovernedBeams(cells));
            Assert.Equal(SelectiveDraftEditor.BeamLinkedText(1), draft.SetBeam(cells, other).Error);
            Assert.Equal(before, draft.Cell(0, 0, 0).BeamId);
            Assert.Equal(before, draft.Cell(0, 1, 0).BeamId); // nothing was applied, not even to the other cell

            Assert.Null(draft.SetLinkedSource(cell, LinkedPropertyEditState.Literal(ChoiceCodes.Of(before)), ChoiceCodes.Of(before)).Error);
            Assert.Null(draft.SetBeam(cells, other).Error);
            Assert.Equal(other, draft.Cell(0, 0, 0).BeamId);
        }

        [Fact]
        public void ThePostIsLinkedOnlyOnAFormedRack()
        {
            var draft = SelectiveDraftEditor.CreateNew(Catalog);
            Assert.True(draft.Recompose(), draft.LastError);
            var structural = RackHeaderPosts.For(Catalog, FrameConstruction.StructuralBolted).First();
            var link = LinkedPropertyEditState.Reference(ChoiceCodes.Of(draft.PostId), VariableId.Parse(L));

            // Linked on a formed rack, the rack does not become structural.
            Assert.Null(draft.SetLinkedSource(SelectiveChoiceProperties.Post, link, ChoiceCodes.Of(draft.PostId)).Error);
            var refused = draft.ChangeHeaderType(FrameConstruction.StructuralBolted, structural, new RackHeaderTypeMemory(), out var change);
            Assert.Null(change);
            Assert.Equal(SelectiveFormedOnlyBinding.PostRefusalText + " " + SelectiveDraftEditor.UnlinkPostFirstText, refused.Error);
            Assert.Equal(FrameConstruction.Formed, draft.HeaderConstruction);

            // A post a variable governs is not changed by hand either.
            var formed = RackHeaderPosts.For(Catalog, FrameConstruction.Formed).First(p => !ChoiceCodes.Same(p.Id, draft.PostId));
            Assert.Equal(draft.LinkedReadOnlyReason(SelectiveChoiceProperties.Post) + " " + SelectiveDraftEditor.UnlinkPostFirstText,
                draft.ChangeHeaderType(FrameConstruction.Formed, formed, new RackHeaderTypeMemory(), out _).Error);
            Assert.StartsWith("Lo gobierna una variable de proyecto", draft.LinkedReadOnlyReason(SelectiveChoiceProperties.Post));

            // Unlinked, it becomes structural; there the post is not linked.
            Assert.Null(draft.SetLinkedSource(SelectiveChoiceProperties.Post, LinkedPropertyEditState.Literal(ChoiceCodes.Of(draft.PostId)), ChoiceCodes.Of(draft.PostId)).Error);
            Assert.Null(draft.ChangeHeaderType(FrameConstruction.StructuralBolted, structural, new RackHeaderTypeMemory(), out _).Error);
            Assert.Equal(SelectiveFormedOnlyBinding.PostRefusalText,
                draft.SetLinkedSource(SelectiveChoiceProperties.Post, link, ChoiceCodes.Of(draft.PostId)).Error);

            // A document of a structural rack with its post linked is refused where the peralte is.
            Assert.True(draft.Recompose(), draft.LastError);
            Assert.Equal(FrameConstruction.StructuralBolted, draft.Design!.HeaderConstruction);
            var document = Rack(draft.Design, RackA, (SelectiveChoiceProperties.Post.Value, L));
            Assert.Equal(SelectiveFormedOnlyBinding.PostRefusalText, SelectiveFormedOnlyBinding.Refusal(document));
        }

        [Fact]
        public void AVariantIsWrittenOnlyWhenItIsOfItsFamily()
        {
            var design = DesignOf(SelectiveChoiceProperties.TopeVariant.Value, "selective.safety.topeSaque");
            var row = Row(SelectiveChoiceProperties.TopeVariant.Value);
            var bota = Options(VariableType.ChoiceBotaVariant)[0].Text;
            var before = SelectiveLinkedValues.Value(row, design, Context);

            Assert.False(SelectiveLinkedValues.TryWrite(row, design, ChoiceCodes.Of(bota), Context, out var problem));
            Assert.Contains("no es una variante de tope del catálogo", problem);
            Assert.Equal(before, SelectiveLinkedValues.Value(row, design, Context)); // the tope is still there, with its variant

            Assert.False(SelectiveLinkedValues.TryWrite(row, design, 0.5, Context, out problem));
            Assert.Contains("no es una opción de la lista «Variante de tope»", problem);

            var other = OtherThan(row, before);
            Assert.True(SelectiveLinkedValues.TryWrite(row, design, ChoiceCodes.Of(other), Context, out problem), problem);
            Assert.Equal(ChoiceCodes.Of(other), SelectiveLinkedValues.Value(row, design, Context));
        }

        [Fact]
        public void TheLabelsSayAChoiceByItsOption()
        {
            Assert.True(SelectiveLinkedPropertyLabels.IsChoice(SelectiveChoiceProperties.Dimensions));
            Assert.False(SelectiveLinkedPropertyLabels.IsChoice(SelectiveYesNoProperties.DrawPallets));
            Assert.Equal("Cotas", SelectiveLinkedPropertyLabels.ListName(SelectiveChoiceProperties.Dimensions));
            // An option of «Cotas» is said by its label, as its list shows it, never by the name it is kept with.
            Assert.Equal("Detallado", SelectiveLinkedPropertyLabels.ValueText(SelectiveChoiceProperties.Dimensions, ChoiceCodes.Of("Detailed")));
        }

        [Fact]
        public void AFormulaStoredOnAChoiceDoesNotOpen()
        {
            var design = LinkedPropertyContractCases.Of(ProjectPropertyIds.SelectiveVerticalClearanceToken).Design(5.0);
            var authored = Rack(design, RackA, ("selective.dimensions", L));
            authored.PropertyValues["selective.dimensions"] = SelectivePropertyValueDocument.FromExpression(BoundExpression.Binary(
                BoundBinaryOperator.Add, BoundExpression.Reference(SymbolId.ProjectVariable(L)), BoundExpression.Number(0.0)));

            var open = SelectiveEditorOpen.Resolve(authored, Read(Register(VariableType.ChoiceDimensions, "Standard")), Context);
            Assert.False(open.IsOpen);
            Assert.Contains("una eleccion solo se vincula a una variable de su lista, nunca a una formula", open.Error);
        }

        [Fact]
        public void AChoiceLinkedToAVariableOfAnotherListDoesNotOpenAsHealthy()
        {
            Assert.True(LinkedPropertyDescriptorSet.TryCreate(new[] { Row("selective.dimensions") }, out var rows, out var error), error);
            var inspection = LinkedPropertyInspection.InspectBinding(
                "selective.dimensions", SelectivePropertyValueDocument.ToProjectVariable(L), rows, Usable(Register(VariableType.ChoiceBeam, Options(VariableType.ChoiceBeam)[0].Text)));
            Assert.Equal(BindingInspectionOutcome.FatalIncompatibleTarget, inspection.Outcome);
        }
    }
}
