using System;
using System.Collections.Generic;
using System.Linq;
using RackCad.Application.Catalogs;
using RackCad.Application.Persistence;
using RackCad.Application.ProjectVariables;
using RackCad.Application.RackFrames;
using RackCad.Application.Systems.Selective;
using RackCad.Application.VentanaRackCad;
using RackCad.Domain.RackFrames;
using RackCad.Domain.Systems.Selective;
using Xunit;
using static RackCad.Tests.PostPeralteCommitFixture;

namespace RackCad.Tests
{
    /// <summary>
    /// I-74 Lote 18 (decisión 7 del Owner): «Tipo de cabecera» del Selectivo con una variable de su lista. La variable elige el tipo y el rack toma
    /// el poste de un rack nuevo de ese tipo, con su peralte y su larguero; con el tipo que ya tiene no cambia nada. Si algo vinculado no cabe en
    /// ese tipo, se rehúsa y lo dice.
    /// </summary>
    public class LinkedHeaderTypeTests
    {
        private const string T = Y;

        private const string Type = "selective.headerType";

        private static RackCatalog Catalog => LinkedPropertyContractCases.Catalog;

        private static SelectiveLinkedContext Context => SelectiveLinkedContext.Of(Catalog);

        private static readonly PropertyId TypeId = SelectiveChoiceProperties.HeaderType;

        private static ProjectVariablesDocument Register(FrameConstruction type, double x = 5.0)
            => G9ContractTestSupport.Registry(G9ContractTestSupport.Literal(X, "Peralte", x), LinkedChoiceTests.ChoiceJson(T, "TIPO", VariableType.ChoiceHeaderType, type.ToString()));

        private static SelectiveDraftEditor Draft()
        {
            var draft = SelectiveDraftEditor.CreateNew(Catalog);
            Assert.True(draft.Recompose(), draft.LastError);
            return draft;
        }

        private static SelectiveEffectiveResolution Resolve(SelectivePalletDesignDocument rack, FrameConstruction type, double x = 5.0)
            => new SelectiveEffectiveDesignResolver().Resolve(rack, Register(type, x), Context);

        private static string BeamOf(SelectivePalletDesign design) => design.Bays[0].Levels[1].BeamId;

        /// <summary>El diseño al que llega la ventana cuando se elige el tipo a mano en un rack nuevo.</summary>
        private static SelectivePalletDesign ByHand(SelectiveDraftEditor draft, FrameConstruction type)
        {
            Assert.Null(draft.ChangeHeaderType(type, RackHeaderPosts.Default(Catalog, type), new RackHeaderTypeMemory(), out _).Error);
            Assert.True(draft.Recompose(), draft.LastError);
            return draft.Design;
        }

        private static SelectiveDraftEdit Link(SelectiveDraftEditor draft, PropertyId property, string variable, double value)
            => draft.SetLinkedSource(property, LinkedPropertyEditState.Reference(draft.EffectiveOf(property) ?? 0.0, VariableId.Parse(variable)), value);

        // ------------------------------------------------------------------ la lista

        [Fact]
        public void TheListHasTheTwoTypesWithTheWordsOfTheWindow()
        {
            Assert.Equal(new[] { "Formada", "Estructural atornillada" }, SelectiveChoiceOffers.Options(VariableType.ChoiceHeaderType, null).Select(option => option.Label));
            Assert.Equal("Tipo de cabecera", VariableTypes.ListName(VariableType.ChoiceHeaderType));
            Assert.Equal(FrameConstruction.StructuralBolted, HeaderTypes.Of(ChoiceCodes.Of("structuralbolted")));
            Assert.Null(HeaderTypes.Of(ChoiceCodes.Of("Soldada")));
            Assert.Null(HeaderTypes.Of(0.0));
        }

        // ------------------------------------------------------------------ el resolvedor

        [Fact]
        public void TheRackTakesTheTypeOfItsVariableWithThePostOfANewOne()
        {
            var rack = Rack(Draft().Design, RackA, (Type, T));
            var same = Resolve(rack, FrameConstruction.Formed);
            Assert.True(same.IsSuccess, same.Error);
            Assert.True(SelectiveStructureCounts.SameStructure(rack.ToDomain(), same.Design));

            var structural = Resolve(rack, FrameConstruction.StructuralBolted);
            Assert.True(structural.IsSuccess, structural.Error);
            var hand = ByHand(Draft(), FrameConstruction.StructuralBolted);
            Assert.Equal(FrameConstruction.StructuralBolted, structural.Design.HeaderConstruction);
            Assert.Equal(hand.PostId, structural.Design.PostId);
            Assert.Equal(hand.PostPeralte, structural.Design.PostPeralte);
            Assert.Equal(BeamOf(hand), BeamOf(structural.Design)); // the larguero that bolts, as by hand
            Assert.NotEqual(BeamOf(rack.ToDomain()), BeamOf(structural.Design));

            // And back: the document written is structural, and its variable makes it formed again with the post of a new rack.
            var written = SelectiveStructureCounts.Follow(rack, structural.Design, Context);
            Assert.Equal(FrameConstruction.StructuralBolted, written.HeaderConstruction);
            Assert.True(written.PropertyValues.ContainsKey(Type));
            var back = Resolve(written, FrameConstruction.Formed);
            Assert.True(back.IsSuccess, back.Error);
            Assert.Equal((FrameConstruction.Formed, rack.PostId, 3.0, BeamOf(rack.ToDomain())),
                (back.Design.HeaderConstruction, back.Design.PostId, back.Design.PostPeralte, BeamOf(back.Design)));
            Assert.Same(written, SelectiveStructureCounts.Follow(written, Resolve(written, FrameConstruction.StructuralBolted).Design, Context));
        }

        [Fact]
        public void WithTheTypeItAlreadyHasAPostChosenByHandStays()
        {
            var draft = Draft();
            var post = RackHeaderPosts.For(Catalog, FrameConstruction.StructuralBolted).First(one => one.Id != RackHeaderPosts.Default(Catalog, FrameConstruction.StructuralBolted).Id);
            Assert.Null(draft.ChangeHeaderType(FrameConstruction.StructuralBolted, post, new RackHeaderTypeMemory(), out _).Error);
            Assert.True(draft.Recompose(), draft.LastError);
            var rack = Rack(draft.Design, RackA, (Type, T));
            rack.SchemaVersion = SelectivePalletDesignDocument.StructuralSchemaVersion;
            var resolution = Resolve(rack, FrameConstruction.StructuralBolted);
            Assert.True(resolution.IsSuccess, resolution.Error);
            Assert.Equal((post.Id.Trim(), post.Width), (resolution.Design.PostId, resolution.Design.PostPeralte));
        }

        [Theory]
        [InlineData("selective.postPeralte", "El peralte del poste está vinculado")]
        [InlineData("selective.post.railingFront@1", "barandal")]
        public void ALinkThatDoesNotGoOnTheNewTypeRefusesTheRack(string token, string says)
        {
            var rack = Rack(Draft().Design, RackA, (Type, T), (token, X));
            Assert.True(Resolve(rack, FrameConstruction.Formed).IsSuccess);
            var refused = Resolve(rack, FrameConstruction.StructuralBolted);
            Assert.False(refused.IsSuccess);
            Assert.Equal(SelectiveEffectiveOutcome.IncompatibleHeaderConstruction, refused.Outcome);
            Assert.Contains(says, refused.Error);
        }

        /// <summary>Una cabecera propia es de un tipo, y la variable no la cambia por otra: el rack se rehúsa y dice qué cabecera es.</summary>
        [Fact]
        public void AnOwnCabeceraOfTheOtherTypeStopsTheChange()
        {
            var design = Draft().Design;
            design.PostCabeceras[0] = new RackFrameConfigurationFactory(Catalog).Build(
                RackFrameTemplateCatalog.FindStandardOrDefault(), design.PostId, 120.0, 42.0);
            var rack = Rack(design, RackA, (Type, T));
            var formed = Resolve(rack, FrameConstruction.Formed);
            Assert.True(formed.IsSuccess, formed.Error);
            var refused = Resolve(rack, FrameConstruction.StructuralBolted);
            Assert.False(refused.IsSuccess);
            Assert.Contains("este tiene cabeceras personalizadas de otro tipo", refused.Error);
        }

        /// <summary>Un larguero elegido a mano que no atornilla detiene el cambio: la ventana no escribiría ese rack.</summary>
        [Fact]
        public void ALargueroThatDoesNotBoltStopsTheChange()
        {
            var draft = Draft();
            var other = draft.BeamChoices.First(beam => !SelectiveStructuralBeams.Connects(Catalog, beam.Id) && beam.Id.Trim() != BeamOf(draft.Design)).Id.Trim();
            Assert.Null(draft.SetBeam(new[] { new SelectiveMatrixPosition(0, 1) }, other).Error);
            Assert.True(draft.Recompose(), draft.LastError);
            Assert.Equal(other, BeamOf(draft.Design));
            var refused = Resolve(Rack(draft.Design, RackA, (Type, T)), FrameConstruction.StructuralBolted);
            Assert.False(refused.IsSuccess);
            Assert.Contains("no conecta con el poste estructural", refused.Error);
        }

        /// <summary>El larguero de una celda con su propia variable se queda en el que ella dice, y los demás toman el del tipo.</summary>
        [Fact]
        public void ALinkedLargueroKeepsTheOneOfItsVariable()
        {
            var bolts = SelectiveStructuralBeams.DefaultBeamId;
            var rack = Rack(Draft().Design, RackA, (Type, T), ("selective.cell.beam@1.1.2", X));
            var register = G9ContractTestSupport.Registry(LinkedChoiceTests.ChoiceJson(X, "LARGUERO", VariableType.ChoiceBeam, bolts),
                LinkedChoiceTests.ChoiceJson(T, "TIPO", VariableType.ChoiceHeaderType, nameof(FrameConstruction.StructuralBolted)));
            var resolution = new SelectiveEffectiveDesignResolver().Resolve(rack, register, Context);
            Assert.True(resolution.IsSuccess, resolution.Error);
            Assert.Equal(bolts, resolution.Design.Bays[0].Levels[1].BeamId, ignoreCase: true);
        }

        /// <summary>El tipo va primero y las cuentas detrás: un frente nuevo nace ya con el larguero del tipo.</summary>
        [Fact]
        public void TheTypeAndACountOfTheStructureChangeTogether()
        {
            var rack = Rack(Draft().Design, RackA, (Type, T), ("selective.fondo.fronts@1", X));
            var register = G9ContractTestSupport.Registry(LinkedNumberTests.NumberJson(X, "N", 3.0),
                LinkedChoiceTests.ChoiceJson(T, "TIPO", VariableType.ChoiceHeaderType, nameof(FrameConstruction.StructuralBolted)));
            var resolution = new SelectiveEffectiveDesignResolver().Resolve(rack, register, Context);
            Assert.True(resolution.IsSuccess, resolution.Error);
            Assert.Equal((3, FrameConstruction.StructuralBolted), (resolution.Design.Bays.Count, resolution.Design.HeaderConstruction));
            Assert.Equal(BeamOf(resolution.Design), resolution.Design.Bays[2].Levels[1].BeamId);
            Assert.Equal("Cambia su estructura: la cabecera pasa de «Formada» a «Estructural atornillada», con el poste de ese tipo; pasa de 2 frentes a 3 frentes."
                         + " Lo nuevo es copia de lo que ya había, sin vínculos.", SelectiveStructureCounts.Notice(rack.ToDomain(), resolution.Design));
        }

        [Fact]
        public void AChangeOfTheVariableRewritesTheRackAndWhatItDrawsIsWhatItWrites()
        {
            var rack = Rack(Draft().Design, RackA, (Type, T));
            var result = ProjectVariablesBatch.Plan(Read(Register(FrameConstruction.Formed)), new[] { View(rack) },
                new ProjectVariablesBatchRequest(new[] { new ProjectVariableDraftRow(T, false, "TIPO", nameof(FrameConstruction.StructuralBolted)) }, Array.Empty<string>()), Context);
            Assert.True(result.IsSuccess, string.Join(" | ", result.Errors.Select(error => error.Text)));
            var mutation = Assert.Single(result.Plan.RackMutations);
            Assert.Equal(FrameConstruction.StructuralBolted, mutation.EffectiveOutput.HeaderConstruction);
            Assert.Equal(FrameConstruction.StructuralBolted, mutation.AuthoredOutput.HeaderConstruction);
            Assert.True(mutation.AuthoredOutput.CarriesStructuralCabeceras());
            var store = new SelectivePalletDesignStore();
            var again = Resolve(store.Deserialize(store.Serialize(mutation.AuthoredOutput)), FrameConstruction.StructuralBolted);
            Assert.True(again.IsSuccess, again.Error);
            Assert.Null(SelectiveStructureCounts.Notice(mutation.EffectiveOutput, again.Design));
        }

        // ------------------------------------------------------------------ una plantilla de la biblioteca

        /// <summary>La plantilla guarda su tipo y la fórmula: al abrirse en un dibujo con esa variable, toma el tipo que ella dice.</summary>
        [Fact]
        public void ATemplateOpensWithTheTypeOfItsVariable()
        {
            var template = SelectiveLibraryExport.FromEffective(Draft().Design, "plantilla", "Plantilla");
            template.TemplateFormulas = new Dictionary<string, string>(StringComparer.Ordinal) { [Type] = "=TIPO" };
            var plan = SelectiveTemplateFormulas.Plan(template, Guid.NewGuid().ToString(), null, Read(Register(FrameConstruction.StructuralBolted)), Context);
            Assert.NotNull(plan.Document);
            Assert.Equal(T, plan.Document.PropertyValues[Type].VariableId);
            Assert.Equal(FrameConstruction.StructuralBolted, plan.Document.HeaderConstruction);
            Assert.Equal(FrameConstruction.StructuralBolted, plan.Read.EffectiveDesign().HeaderConstruction);
        }

        // ------------------------------------------------------------------ el borrador

        [Fact]
        public void TheDraftIsGovernedByItsVariableAndGivesTheTypeBackWhenItIsUnlinked()
        {
            var draft = Draft();
            Assert.Null(Link(draft, TypeId, T, HeaderTypes.Of(FrameConstruction.StructuralBolted)).Error);
            Assert.Equal(FrameConstruction.StructuralBolted, draft.Design.HeaderConstruction);
            Assert.Equal(RackHeaderPosts.Default(Catalog, FrameConstruction.StructuralBolted).Width, draft.PostPeralte);
            Assert.True(draft.IsLinked(TypeId));

            // By hand the type is not changed while its variable governs it; another post of that type is.
            var formed = RackHeaderPosts.Default(Catalog, FrameConstruction.Formed);
            Assert.NotNull(draft.ChangeHeaderType(FrameConstruction.Formed, formed, new RackHeaderTypeMemory(), out var none).Error);
            Assert.Null(none);
            var post = RackHeaderPosts.For(Catalog, FrameConstruction.StructuralBolted).First(one => one.Id.Trim() != draft.PostId);
            Assert.Null(draft.ChangeHeaderType(FrameConstruction.StructuralBolted, post, new RackHeaderTypeMemory(), out _).Error);
            Assert.True(draft.Recompose(), draft.LastError);

            Assert.Null(draft.SetLinkedSource(TypeId, LinkedPropertyEditState.Literal(draft.ValueOf(TypeId)), draft.ValueOf(TypeId)).Error);
            Assert.False(draft.IsLinked(TypeId));
            Assert.Equal((FrameConstruction.StructuralBolted, post.Id.Trim()), (draft.HeaderConstruction, draft.PostId));
            Assert.Null(draft.ChangeHeaderType(FrameConstruction.Formed, formed, new RackHeaderTypeMemory(), out _).Error);
        }

        /// <summary>Un cambio de tipo que se rehúsa deja el borrador como estaba, con su poste, su peralte y sus largueros.</summary>
        [Fact]
        public void ARefusedTypeLeavesTheDraftAsItWas()
        {
            var draft = Draft();
            Assert.Null(Link(draft, ProjectPropertyIds.SelectivePostPeralte, X, 4.0).Error);
            var before = (draft.PostId, draft.PostPeralte, BeamOf(draft.Design), draft.HeaderConstruction);
            var refused = Link(draft, TypeId, T, HeaderTypes.Of(FrameConstruction.StructuralBolted));
            Assert.Contains(SelectiveDraftEditor.UnlinkPeralteFirstText, refused.Error);
            Assert.False(draft.IsLinked(TypeId));
            Assert.Equal(before, (draft.PostId, draft.PostPeralte, BeamOf(draft.Design), draft.HeaderConstruction));
            Assert.True(draft.Recompose(), draft.LastError);
            Assert.Equal(before, (draft.PostId, draft.PostPeralte, BeamOf(draft.Design), draft.HeaderConstruction));
        }

        /// <summary>El rack que escribe la ventana se vuelve a abrir con su vínculo y con lo que dibujó.</summary>
        [Fact]
        public void WhatTheWindowWritesIsWhatTheRackReadsAgain()
        {
            var carrier = SelectivePalletDesignDocument.From(Draft().Design, RackA, "R");
            var draft = new SelectiveDraftEditor(Context);
            draft.SetCarrier(carrier);
            Assert.True(draft.LoadFrom(carrier.ToDomain(), new Dictionary<PropertyId, LinkedPropertyEditState>(), "R"), draft.LastError);
            Assert.Null(Link(draft, TypeId, T, HeaderTypes.Of(FrameConstruction.StructuralBolted)).Error);
            var written = LinkedPropertyReconciler.Reconcile(carrier, draft.Design, draft.LinkedPropertyFinalStates, Read(Register(FrameConstruction.StructuralBolted)), RackA, "R", Context);
            Assert.True(written.IsSuccess, written.Error);
            Assert.True(written.Authored.PropertyValues.ContainsKey(Type));
            Assert.Equal(FrameConstruction.StructuralBolted, written.Authored.HeaderConstruction);
            Assert.Equal(draft.Design.PostId, written.Effective.PostId);
            var stale = LinkedPropertyReconciler.Reconcile(carrier, draft.Design, draft.LinkedPropertyFinalStates, Read(Register(FrameConstruction.Formed)), RackA, "R", Context);
            Assert.True(stale.IsSuccess, stale.Error); // the variable changed meanwhile: the rack is the one of the variable, and the window says what moved
            Assert.Equal(FrameConstruction.Formed, stale.Effective.HeaderConstruction);
        }
    }
}
