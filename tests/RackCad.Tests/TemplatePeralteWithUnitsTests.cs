using System;
using System.Linq;
using RackCad.Application.Catalogs;
using RackCad.Application.Persistence;
using RackCad.Application.ProjectVariables;
using RackCad.Application.RackFrames;
using RackCad.Application.Systems.Selective;
using RackCad.Application.VentanaRackCad;
using RackCad.Domain.RackFrames;
using Xunit;
using static RackCad.Tests.PostPeralteCommitFixture;

namespace RackCad.Tests
{
    /// <summary>
    /// Where the Lotes 25 and 26 of I-74 meet (ADR-0078 and ADR-0080): the peralte a template gives to its posts is a measure, so any variable of
    /// number governs it, in inches, and it takes a unit between brackets. Generic sample racks, no data of a client.
    /// </summary>
    public class TemplatePeralteWithUnitsTests
    {
        private static RackCatalog Catalog => SelectiveTemplateFixtures.Catalog;

        private static DrawingCabeceraTemplate Template()
        {
            var template = SelectiveTemplateFixtures.Template("t1", "Reforzada");
            template.Cabecera.PostPeralte = 4.0;
            template.OwnPostPeralte = true;
            return template;
        }

        // X is a variable of length; N, one of number of before the Lote 26; and PER, one written as the page «Variables» writes it.
        private static ProjectVariablesDocument Register(string per)
        {
            var before = G9ContractTestSupport.Registry(G9ContractTestSupport.Literal(X, "LARGO", 3.5), LinkedNumberTests.NumberJson(Y, "N", 5.0));
            var written = ProjectVariablesBatch.Plan(ProjectVariablesReadResult.Readable(before), Array.Empty<ProjectVariableScanEntry>(),
                new ProjectVariablesBatchRequest(new[] { new ProjectVariableDraftRow("nueva", true, "PER", per) }, Array.Empty<string>()),
                SelectiveLinkedContext.Of(Catalog));
            Assert.True(written.IsSuccess, string.Join(" | ", written.Errors.Select(error => error.Text)));
            return written.Plan.RegistryMutation.ApplyTo(before);
        }

        [Theory]
        [InlineData("=PER", "10[cm]", 10.0 / 2.54)] // the name alone, of a variable written with its unit
        [InlineData("=N", "1", 5.0)] // a variable of number of before: until the Lote 26 a measure did not take it
        [InlineData("=LARGO", "1", 3.5)]
        [InlineData("=PER + 1[cm]", "3", 3.0 + 1.0 / 2.54)]
        [InlineData("=0.1[m]", "1", 100.0 / 25.4)]
        public void ThePeralteOfATemplateTakesAnyNumberAndItsPostsHaveItInInches(string text, string per, double inches)
        {
            var registry = ProjectVariablesReadResult.Readable(Register(per));
            Assert.True(CabeceraLinkedProperties.TryGet(CabeceraLinkedProperties.PostPeralte, out var row));
            var context = LinkedPropertyAuthoringContext.For(row, UsableProjectVariablesRegistry.Accredit(registry).Registry);
            var field = new LinkedPropertyEditSession(LinkedPropertyEditState.Literal(4.0), context.DirectSelectionOptions(), context);
            field.Type(text);
            Assert.True(field.TryCommitByEnter(out var error), error);
            Assert.True(field.TryGetEffectiveValue(out var value));
            Assert.Equal(inches, value, 6);

            var draft = new CabeceraDraftEditor(Template().Cabecera, Catalog, HeaderTemplateLibrary.Shipped(), null);
            Assert.True(draft.Change(() =>
            {
                draft.SetSource(new[] { CabeceraLinkedProperties.PostPeralte }, field.Committed, value, null);
                return CabeceraEdit.Done();
            }).Applied);

            var given = TemplateEffectiveDesign.Resolve(Template(), TemplateLinks.OfRecipe(draft.Snapshot()), registry, Catalog);
            Assert.True(given.IsSuccess, given.Error);
            Assert.Equal(inches, given.Design.Cabecera.PostPeralte, 6);

            // And the posts of a Selectivo that use the template have it.
            var system = new SelectiveGeometryResolver().Resolve(SelectiveTemplateFixtures.With(given.Design), Catalog);
            Assert.Contains(system.PostPeraltes, peralte => Math.Abs(peralte - inches) < 1e-6);
        }
    }
}
