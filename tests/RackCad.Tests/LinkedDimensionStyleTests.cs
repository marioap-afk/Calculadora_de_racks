using System;
using System.Collections.Generic;
using System.Linq;
using RackCad.Application.Catalogs;
using RackCad.Application.Persistence;
using RackCad.Application.ProjectVariables;
using RackCad.Application.Systems.Selective;
using RackCad.Application.Systems.Shared;
using RackCad.Application.VentanaRackCad;
using RackCad.Application.Workspace;
using RackCad.Domain.Systems.Selective;
using Xunit;
using static RackCad.Tests.PostPeralteCommitFixture;

namespace RackCad.Tests
{
    /// <summary>
    /// I-74 Lote 18 (decisión 8 del Owner): «Estilo de cota» del Selectivo con una variable de su lista, que son los estilos del dibujo y
    /// «(Automático)». Si el dibujo no tiene el estilo, no se le da a una variable ni se dibuja un rack con él, y lo dice; abrir el rack siempre
    /// se puede.
    /// </summary>
    public class LinkedDimensionStyleTests
    {
        private const string E = Y;

        private const string Token = "selective.dimensionStyle";

        private static readonly PropertyId Style = SelectiveChoiceProperties.DimensionStyle;

        private static readonly string[] Drawing = { "Standard", "Cotas 1-50", "Cotas 1-100" };

        private static RackCatalog Catalog => LinkedPropertyContractCases.Catalog;

        private static SelectiveLinkedContext Plain => SelectiveLinkedContext.Of(Catalog);

        private static SelectiveLinkedContext Context(params string[] styles) => Plain.WithDimensionStyles(styles);

        private static ProjectVariablesDocument Register(string style, double x = 5.0)
            => G9ContractTestSupport.Registry(G9ContractTestSupport.Literal(X, "Peralte", x), LinkedChoiceTests.ChoiceJson(E, "ESTILO", VariableType.ChoiceDimensionStyle, style));

        private static SelectivePalletDesign Design(string style = null)
        {
            var draft = SelectiveDraftEditor.CreateNew(Catalog);
            draft.DimensionStyle = style;
            Assert.True(draft.Recompose(), draft.LastError);
            return draft.Design;
        }

        private static ProjectVariablesBatchResult Plan(SelectivePalletDesignDocument rack, ProjectVariablesDocument register, string text, SelectiveLinkedContext context, string key = E, string name = "ESTILO")
            => ProjectVariablesBatch.Plan(Read(register), new[] { View(rack) },
                new ProjectVariablesBatchRequest(new[] { new ProjectVariableDraftRow(key, false, name, text) }, Array.Empty<string>()), context);

        private static string Errors(ProjectVariablesBatchResult result) => string.Join(" | ", result.Errors.Select(error => error.Text));

        // ------------------------------------------------------------------ la lista

        [Fact]
        public void TheListIsAutomaticAndTheStylesOfTheDrawing()
        {
            Assert.Equal(new[] { "(Automático)", "Standard", "Cotas 1-50", "Cotas 1-100" },
                SelectiveChoiceOffers.OptionsIn(VariableType.ChoiceDimensionStyle, Context(Drawing)).Select(option => option.Label));
            Assert.Equal("(Automático)", Assert.Single(SelectiveChoiceOffers.OptionsIn(VariableType.ChoiceDimensionStyle, Plain)).Text);
            Assert.Equal("Estilo de cota", VariableTypes.ListName(VariableType.ChoiceDimensionStyle));
            Assert.Null(Context().DimensionStyles); // an empty list is one that could not be read: nothing is judged
        }

        [Theory]
        [InlineData("cotas 1-50", true)] // AutoCAD no distingue mayúsculas en sus nombres
        [InlineData("(Automático)", true)]
        [InlineData("", true)]
        [InlineData("Planos", false)]
        public void AStyleIsJudgedAgainstTheOnesOfTheDrawing(string style, bool there)
        {
            Assert.Equal(there, DrawingDimensionStyles.Missing(Drawing, style) == null);
            Assert.Null(DrawingDimensionStyles.Missing(null, style));
            if (!there) Assert.Equal("El dibujo no tiene el estilo de cota «Planos».", SelectiveChoiceOffers.NotAnOptionIn(VariableType.ChoiceDimensionStyle, Context(Drawing), style));
        }

        /// <summary>Un rack se escribe con el nombre que tenía, también si otro dibujo lo escribe con otras mayúsculas.</summary>
        [Fact]
        public void TheSpellingOfEachNameIsKept()
        {
            Assert.Equal("PLANOS lote18", DrawingDimensionStyles.Of(DrawingDimensionStyles.Code("PLANOS lote18")));
            Assert.Equal("Planos Lote18", DrawingDimensionStyles.Of(DrawingDimensionStyles.Code(" Planos Lote18 ")));
            Assert.Equal(DrawingDimensionStyles.Code("Planos Lote18"), DrawingDimensionStyles.Code("Planos Lote18"));
            Assert.Equal(ChoiceCodes.Of("PLANOS lote18"), ChoiceCodes.Of("Planos Lote18")); // the other lists do not tell them apart
            Assert.Null(DrawingDimensionStyles.Of(DrawingDimensionStyles.Code(null)));
            Assert.Null(Design("  ").DimensionStyle);
            Assert.Equal("Planos Lote18", Design("Planos Lote18").DimensionStyle);
        }

        // ------------------------------------------------------------------ el rack

        [Fact]
        public void TheRackTakesTheStyleOfItsVariable()
        {
            var rack = Rack(Design("Standard"), RackA, (Token, E));
            var styled = new SelectiveEffectiveDesignResolver().Resolve(rack, Register("Cotas 1-50"), Plain);
            Assert.True(styled.IsSuccess, styled.Error);
            Assert.Equal("Cotas 1-50", styled.Design.DimensionStyle);
            Assert.Equal("Cotas 1-50", new SelectiveGeometryResolver().Resolve(styled.Design, Catalog).DimensionStyle);

            var automatic = new SelectiveEffectiveDesignResolver().Resolve(rack, Register("(Automático)"), Plain);
            Assert.True(automatic.IsSuccess, automatic.Error);
            Assert.Null(automatic.Design.DimensionStyle);
        }

        /// <summary>El estilo que el dibujo ya no tiene (PURGE) no impide abrir el rack: así se puede elegir otro en la variable.</summary>
        [Fact]
        public void ARackWhoseStyleIsGoneStillOpens()
        {
            var json = new SelectivePalletDesignStore().Serialize(Rack(Design(), RackA, (Token, E)));
            var read = RackDoorRules.AnswerForSelectiveOpen(1, RackA, RackEmbedDocument.KindSelective, json, Read(Register("Planos")), Context(Drawing));
            Assert.True(read.Opens, read.Reason);
            Assert.Equal("Planos", read.EffectiveDesign().DimensionStyle);

            var plan = Plan(Rack(Design(), RackA, (Token, E)), Register("Planos"), "Cotas 1-50", Context(Drawing));
            Assert.True(plan.IsSuccess, Errors(plan));
            Assert.Equal("Cotas 1-50", Assert.Single(plan.Plan.RackMutations).EffectiveOutput.DimensionStyle);
        }

        // ------------------------------------------------------------------ «Variables»

        [Fact]
        public void AVariableIsNotGivenAStyleTheDrawingDoesNotHave()
        {
            var rack = Rack(Design(), RackA, (Token, E));
            var refused = Plan(rack, Register("Standard"), "Planos", Context(Drawing));
            Assert.False(refused.IsSuccess);
            var error = Assert.Single(refused.Errors);
            Assert.Equal((E, ProjectVariableDraftField.Definition, "El dibujo no tiene el estilo de cota «Planos»."), (error.Key, error.Field, error.Text));

            var automatic = Plan(rack, Register("Standard"), "(Automático)", Context(Drawing));
            Assert.True(automatic.IsSuccess, Errors(automatic));
            Assert.Null(Assert.Single(automatic.Plan.RackMutations).EffectiveOutput.DimensionStyle);
        }

        /// <summary>Otra variable que cambia el rack lo volvería a dibujar, y su estilo ya no está: se dice en vez de dibujarlo con otro.</summary>
        [Fact]
        public void ARackWithAGoneStyleIsNotRedrawnByAnotherVariable()
        {
            var rack = Rack(Design(), RackA, (Token, E), ("selective.postPeralte", X));
            var refused = Plan(rack, Register("Planos", 3.0), "4", Context(Drawing), X, "Peralte");
            Assert.False(refused.IsSuccess);
            Assert.Contains("no se podría redibujar con este borrador: el dibujo no tiene el estilo de cota «Planos»", Errors(refused));
            Assert.True(Plan(rack, Register("Planos", 3.0), "4", Plain, X, "Peralte").IsSuccess); // the styles are not known: not judged
        }

        // ------------------------------------------------------------------ escribir el rack

        private static SelectiveApplyPlan Update(string inVariable, SelectiveLinkedContext context, bool linked = true)
        {
            var store = new SelectivePalletDesignStore();
            var drawn = linked ? Rack(Design("Standard"), RackA, (Token, E)) : Rack(Design(inVariable), RackA);
            var json = store.Serialize(drawn);
            var register = Read(Register(inVariable));
            var read = RackDoorRules.AnswerForSelectiveOpen(1, RackA, RackEmbedDocument.KindSelective, json, register, Plain);
            Assert.True(read.Opens, read.Reason);
            var draft = new SelectiveDraftEditor(Plain);
            draft.SetOpening(read.Opening);
            Assert.True(draft.LoadFrom(read.EffectiveDesign(), read.LinkedPropertyStates, read.Name, read.LinkedVariableNames), draft.LastError);
            Assert.Equal(inVariable, draft.DimensionStyle);
            var photo = draft.SnapshotForWrite();
            return RackDoorRules.PlanSelectiveApply(RackEmbedDocument.KindSelective, json, register,
                new SelectiveDoorWrite(2, new SessionId(1), RackA, photo.Name, photo.Design, photo.System, photo.LinkedPropertyFinalStates, Opening: photo.Opening), context);
        }

        [Fact]
        public void TheWindowDoesNotWriteARackWithAStyleTheDrawingDoesNotHave()
        {
            Assert.True(Update("Cotas 1-50", Context(Drawing)).CanWrite);
            Assert.True(Update("Planos", Plain).CanWrite);
            var refused = Update("Planos", Context(Drawing));
            Assert.False(refused.CanWrite);
            Assert.Equal("El dibujo no tiene el estilo de cota «Planos», que es el de su variable. Crea ese estilo en el dibujo o elige otro en la variable. No se escribió nada.",
                refused.Reason);
            Assert.True(Update("Planos", Context(Drawing), linked: false).CanWrite); // chosen by hand, it is written as always
        }

        [Fact]
        public void ANewRackIsNotInsertedWithAStyleTheDrawingDoesNotHave()
        {
            SelectiveNewRackPlan Insert(string style, params string[] styles)
            {
                var draft = new SelectiveDraftEditor(Plain);
                draft.SetCarrier(SelectivePalletDesignDocument.From(Design(), RackA, null));
                Assert.True(draft.LoadFrom(Design(), new Dictionary<PropertyId, LinkedPropertyEditState>(), null), draft.LastError);
                var value = DrawingDimensionStyles.Code(style);
                Assert.Null(draft.SetLinkedSource(Style, LinkedPropertyEditState.Reference(draft.ValueOf(Style), VariableId.Parse(E)), value).Error);
                Assert.Equal(style, draft.Design.DimensionStyle);
                var photo = draft.SnapshotForWrite();
                return SelectiveDoorInsertion.PlanNewRack(
                    new SelectiveDoorWrite(3, new SessionId(1), RackA, string.Empty, photo.Design, photo.System, photo.LinkedPropertyFinalStates,
                        new[] { RackViewAddress.Fondo(0) }, NewRack: true, Carrier: photo.Carrier, Products: photo.Products),
                    false, Context(styles), Read(Register(style)), "Selectivo 1");
            }

            var inserted = Insert("Cotas 1-50", Drawing);
            Assert.True(inserted.CanInsert, inserted.Reason);
            Assert.Null(new SelectivePalletDesignStore().Deserialize(inserted.SealedJson).DimensionStyle); // behind the link, what it had
            var refused = Insert("Planos", Drawing);
            Assert.False(refused.CanInsert);
            Assert.Contains("El dibujo no tiene el estilo de cota «Planos»", refused.Reason);
            Assert.EndsWith("No se insertó nada.", refused.Reason);
        }

        // ------------------------------------------------------------------ el borrador

        [Fact]
        public void TheDraftIsGovernedByItsVariableAndKeepsTheStyleWhenItIsUnlinked()
        {
            var draft = SelectiveDraftEditor.CreateNew(Catalog);
            Assert.True(draft.Recompose(), draft.LastError);
            Assert.Null(draft.SetLinkedSource(Style, LinkedPropertyEditState.Reference(draft.ValueOf(Style), VariableId.Parse(E)), DrawingDimensionStyles.Code("Cotas 1-50")).Error);
            Assert.True(draft.IsLinked(Style));
            Assert.Equal(("Cotas 1-50", "Cotas 1-50"), (draft.DimensionStyle, draft.Design.DimensionStyle));
            Assert.Null(draft.SetLinkedSource(Style, LinkedPropertyEditState.Literal(draft.ValueOf(Style)), draft.ValueOf(Style)).Error);
            Assert.False(draft.IsLinked(Style));
            Assert.Equal("Cotas 1-50", draft.Design.DimensionStyle);
        }

        /// <summary>Una plantilla de la biblioteca guarda la fórmula y toma el estilo de la variable del dibujo donde se abre.</summary>
        [Fact]
        public void ATemplateOpensWithTheStyleOfItsVariable()
        {
            var template = SelectiveLibraryExport.FromEffective(Design("Standard"), "plantilla", "Plantilla");
            template.TemplateFormulas = new Dictionary<string, string>(StringComparer.Ordinal) { [Token] = "=ESTILO" };
            var plan = SelectiveTemplateFormulas.Plan(template, Guid.NewGuid().ToString(), null, Read(Register("Cotas 1-100")), Plain);
            Assert.NotNull(plan.Document);
            Assert.Equal(E, plan.Document.PropertyValues[Token].VariableId);
            Assert.Equal("Cotas 1-100", plan.Read.EffectiveDesign().DimensionStyle);
        }
    }
}
