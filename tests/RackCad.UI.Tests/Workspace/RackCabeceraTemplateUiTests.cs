#nullable enable
using System;
using System.Collections.Generic;
using System.Linq;
using RackCad.Application.Catalogs;
using RackCad.Application.RackFrames;
using RackCad.Application.VentanaRackCad;
using RackCad.Domain.RackFrames;
using RackCad.UI.VentanaRackCad;
using Xunit;

namespace RackCad.UI.Tests
{
    /// <summary>
    /// I-76 (Owner, 2026-12-13: «Todo el rack»): the tab «Rack» of a Dinámico and of a Push Back offers «Plantilla de cabecera»: the calculated
    /// cabeceras or a template of the drawing. While a template is in use, it gives the type of cabecera, the post of a formed template and,
    /// with a fixed height, the height of the rack; the editor says so where each one is.
    /// </summary>
    public class RackCabeceraTemplateUiTests
    {
        private const double FixedHeight = 240.0;

        private const string FourInchPost = "POSTE_CPS_4_X_6.7_TROQUEL_REDONDO";

        private static SelectiveChoiceItem Of(IEnumerable<SelectiveChoiceItem> choices, string key) => choices.Single(choice => choice.Key == key);

        private static DrawingCabeceraTemplate Template(RackCatalog catalog, string id = "t1", string name = "Reforzada", double height = FixedHeight,
            bool eachPost = false)
        {
            var post = catalog.PostProfiles.Any(p => p.Id == FourInchPost) ? FourInchPost : catalog.PostProfiles.First().Id;
            return new DrawingCabeceraTemplate
            {
                Id = id,
                Name = name,
                EachPostHeight = eachPost,
                Cabecera = new RackFrameConfigurationFactory(catalog).Build(RackFrameTemplateCatalog.FindStandardOrDefault(), post, height, 36.0),
            };
        }

        // The editor of each system, its choices, its advanced fields, what «Calculado» says and the template of its draft.
        private sealed record Editor(Func<IReadOnlyList<SelectiveChoiceItem>> Choices, Func<IReadOnlyList<DynamicFieldItem>> Advanced,
            Func<IReadOnlyList<DynamicCalcItem>> Calculated, Func<DrawingCabeceraTemplate?> Template, Func<string> Post,
            Action<IReadOnlyList<DrawingCabeceraTemplate>> SetTemplates);

        private static Editor Open(bool pushBack, RackCatalog catalog)
        {
            if (pushBack)
            {
                var draft = PushBackDraftEditor.CreateNew(catalog);
                var vm = new PushBackEditorViewModel(draft, "PB", isNewRack: true);
                return new Editor(() => vm.HeaderChoices, () => vm.AdvancedFields, () => vm.Calculated, () => draft.State.CabeceraTemplate,
                    () => draft.State.PostCatalogId, vm.SetDrawingTemplates);
            }

            var dynamicDraft = DynamicDraftEditor.CreateNew(catalog);
            var dynamicVm = new DynamicEditorViewModel(dynamicDraft, "DIN", isNewRack: true);
            return new Editor(() => dynamicVm.HeaderChoices, () => dynamicVm.AdvancedFields, () => dynamicVm.Calculated, () => dynamicDraft.CabeceraTemplate,
                () => dynamicDraft.PostCatalogId, dynamicVm.SetDrawingTemplates);
        }

        [Theory]
        [InlineData(false)]
        [InlineData(true)]
        public void TheRackTakesATemplateOfTheDrawing_ThatGivesItsTypeItsPostAndItsHeight(bool pushBack)
        {
            StaTestRunner.Run(() =>
            {
                var catalog = UiSupport.LoadCatalogSafe();
                var editor = Open(pushBack, catalog);
                var template = Template(catalog);
                editor.SetTemplates(new[] { template, Template(catalog, "t2", "Alta", 300.0, eachPost: true) });

                var choice = Of(editor.Choices(), "cabeceraTemplate");
                Assert.Equal(new[] { "Calculadas", "Alta", "Reforzada" }, choice.Options.Select(o => o.Label));
                Assert.Equal("Calculadas", choice.Options.Single(o => o.Value == choice.SelectedValue).Label);
                Assert.False(Of(editor.Choices(), "headerConstruction").IsReadOnly);

                choice.SelectedValue = choice.Options.Single(o => o.Label == "Reforzada").Value;

                Assert.Equal("t1", editor.Template()?.Id);
                Assert.Equal(template.Cabecera.LeftPost.PostCatalogId, editor.Post());
                Assert.True(Of(editor.Choices(), "headerConstruction").IsReadOnly);
                Assert.Contains("Lo da la plantilla «Reforzada»", Of(editor.Choices(), "headerConstruction").Hint);
                Assert.True(Of(editor.Choices(), "post").IsReadOnly);
                var manual = editor.Advanced().Single(f => f.Key == "manual");
                Assert.True(manual.IsReadOnly);
                Assert.Equal("La da la plantilla «Reforzada».", manual.Hint);
                Assert.Contains("240 in (plantilla)", editor.Calculated().Single(c => c.Label == "Altura de cabecera").Value);

                choice = Of(editor.Choices(), "cabeceraTemplate");
                choice.SelectedValue = choice.Options.Single(o => o.Label == "Calculadas").Value;

                Assert.Null(editor.Template());
                Assert.False(Of(editor.Choices(), "headerConstruction").IsReadOnly);
                Assert.False(editor.Advanced().Single(f => f.Key == "manual").IsReadOnly);
            });
        }

        [Theory]
        [InlineData(false)]
        [InlineData(true)]
        public void ATemplateBelowTheTopLoadIsRefused_AndTheRackStaysAsItWas(bool pushBack)
        {
            StaTestRunner.Run(() =>
            {
                var catalog = UiSupport.LoadCatalogSafe();
                var editor = Open(pushBack, catalog);
                editor.SetTemplates(new[] { Template(catalog, "low", "Baja", 24.0) });
                var post = editor.Post();

                var choice = Of(editor.Choices(), "cabeceraTemplate");
                choice.SelectedValue = choice.Options.Single(o => o.Label == "Baja").Value;

                Assert.Null(editor.Template());
                Assert.Equal(post, editor.Post());
                Assert.Contains("por debajo del nivel de carga superior", Of(editor.Choices(), "cabeceraTemplate").Error);
            });
        }
    }
}
