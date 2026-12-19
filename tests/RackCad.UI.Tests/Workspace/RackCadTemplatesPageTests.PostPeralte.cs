#nullable enable
using System.Linq;
using RackCad.Application.VentanaRackCad;
using RackCad.Domain.RackFrames;
using RackCad.Domain.Systems.Selective;
using RackCad.UI.VentanaRackCad;
using Xunit;
using static RackCad.UI.Tests.SelectiveTemplatesEditorTests;
using static RackCad.UI.Tests.SelectiveWindowFixtures;

namespace RackCad.UI.Tests
{
    /// <summary>
    /// I-74 Lote 25 (ADR-0078): «Peralte de los postes» of a cabecera template, «El de cada rack» or «El de la plantilla», as «Alto de los
    /// postes» chooses the height. Generic sample racks, no data of a client.
    /// </summary>
    public sealed partial class RackCadTemplatesPageTests
    {
        [Fact]
        public void ThePeralteIsTheOneOfEachRackOrTheOneOfTheTemplate()
        {
            var rig = TwoRacks();
            var page = rig.ShowTemplate();
            // The recipe says 0, the width of its post: the template takes that one as its own.
            Assert.Equal(0.0, Reinforced().Cabecera.PostPeralte);
            var peralte = CabeceraDraftEditor.Inches(RackCad.Application.RackFrames.DrawingCabeceraTemplates.PeralteOfRecipe(Reinforced().Cabecera, UiSupport.LoadCatalogSafe()));
            Assert.NotEqual("0 in", peralte);
            Assert.Equal((true, false, true), (page.IsRackPostPeralte, page.IsOwnPostPeralte, page.CanChoosePostPeralte));
            Assert.Equal("El de la plantilla: " + peralte, page.OwnPostPeralteLabel);
            Assert.Contains("El fondo y el peralte los pone cada rack", page.FactsNote);

            page.IsOwnPostPeralte = true;

            Assert.False(page.IsRackPostPeralte);
            Assert.Contains("Peralte: El de cada rack → " + peralte, page.ChangesText);
            Assert.Contains("El peralte de los postes y lo demás", page.FactsNote);
            page.AskUpdate();
            page.Confirm();
            rig.Door.AnswerWrite();
            rig.Door.AnswerRead();
            Assert.True(rig.Door.Design("SEL-1").CabeceraTemplates.Single().OwnPostPeralte);
            Assert.Equal("Al día", page.State);

            // Back to what the drawing has: nothing to write.
            page.IsRackPostPeralte = true;
            Assert.True(page.IsDirty);
            page.IsOwnPostPeralte = true;
            Assert.False(page.IsDirty);
        }

        [Fact]
        public void TheCabeceraOfTheTemplateTakesThePeralteOnlyWhenItIsItsOwn()
        {
            var page = TwoRacks().ShowTemplate();
            page.Modify();
            Assert.NotNull(page.Cabecera!.Editor.Context.LockedPostPeralte);
            Assert.Contains("«El de la plantilla»", page.Cabecera.Editor.Context.PostPeralteOrigin);

            var own = TwoRacks().ShowTemplate();
            own.IsOwnPostPeralte = true;
            own.Modify();
            Assert.Null(own.Cabecera!.Editor.Context.LockedPostPeralte);
            Assert.StartsWith("El de la plantilla", own.Cabecera.Editor.Context.PostPeralteOrigin);
        }

        [Fact]
        public void ASelectivoSaysWhichPostsHaveThePeralteOfTheirTemplate()
        {
            var template = Reinforced();
            template.OwnPostPeralte = true;
            template.Cabecera.PostPeralte = 4.0;
            var design = Structure();
            design.CabeceraTemplates.Add(template);
            design.PostCabeceraTemplateIds.Add(Enumerable.Range(0, design.Bays.Count + 1).Select(p => p == 0 ? template.Id : null).ToList());
            var vm = SelectiveEditor(design);

            Assert.Equal(("4", true, "Lo da la plantilla «Cabecera reforzada»."), (vm.PostRows[0].Field.Text, vm.PostRows[0].Field.IsReadOnly, vm.PostRows[0].Field.Hint));
            Assert.False(vm.PostRows[1].Field.IsReadOnly);
            Assert.EndsWith("P1 lleva el peralte de su plantilla.", vm.AllPostsHint);
            Assert.Equal(4.0, vm.Draft.System!.PostPeraltes[0], 6);
        }
    }
}
