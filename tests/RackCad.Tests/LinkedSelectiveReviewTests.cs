using System;
using System.Collections.Generic;
using System.Linq;
using RackCad.Application.Bom;
using RackCad.Application.Catalogs;
using RackCad.Application.Expressions;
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
    /// I-74 Lote 18: lo que encontró la revisión independiente fuera del tope (hallazgos 3 a 9). «Contra qué fondo» va en
    /// <see cref="LinkedTopeSideKeptTests"/>.
    /// </summary>
    public class LinkedSelectiveReviewTests
    {
        private const string V = H;

        private static RackCatalog Catalog => LinkedPropertyContractCases.Catalog;

        private static SelectiveLinkedContext Context => SelectiveLinkedContext.Of(Catalog);

        private static PropertyId Level(int post, int level) => SelectivePlace.PostLevel(post, level).Of(SelectiveSafetyProperties.DesviadorLevel);

        private static SelectiveDraftEditor Draft(int fronts, string family = null, string variant = null)
        {
            var draft = SelectiveDraftEditor.CreateNew(Catalog);
            Assert.Null(draft.SetFrontCount(fronts).Error);
            if (family != null)
            {
                var safety = draft.CopySafety().ToList();
                RackCadSafetyEdit.SetVariant(safety, Catalog, family, variant ?? SelectiveSafetyFamilies.VariantsOfType(Catalog.SafetyElements, family)[0].Id,
                    RackCadSafetySystem.Selective, 4);
                draft.ReplaceSafety(safety);
            }

            Assert.True(draft.Recompose(), draft.LastError);
            return draft;
        }

        private static SelectiveSafetySelection Family(IEnumerable<SelectiveSafetySelection> safety, string type)
            => SelectiveSafetyFamilies.SelectedOfType(safety.ToList(), Catalog.SafetyElements, type);

        private static (int, int)[] Off(SelectiveDraftEditor draft)
            => Family(draft.Design.SafetySelections, SelectiveSafetyDefaults.DesviadorType).DesviadorOffCells.Select(cell => (cell.Frente, cell.Level)).OrderBy(cell => cell).ToArray();

        private static string Link(SelectiveDraftEditor draft, PropertyId property, double value, string variable = V)
            => draft.SetLinkedSource(property, LinkedPropertyEditState.Reference(draft.EffectiveOf(property) ?? 0.0, VariableId.Parse(variable)), value).Error;

        private static string ChangeType(SelectiveDraftEditor draft, FrameConstruction type)
        {
            var error = draft.ChangeHeaderType(type, RackHeaderPosts.Default(Catalog, type), new RackHeaderTypeMemory(), out _).Error;
            if (error == null) Assert.True(draft.Recompose(), draft.LastError);
            return error;
        }

        private static LinkedPropertyReconciliation Write(SelectiveDraftEditor draft, SelectivePalletDesignDocument rack, ProjectVariablesDocument registry)
            => LinkedPropertyReconciler.Reconcile(rack, draft.Design, draft.LinkedPropertyFinalStates, Read(registry), RackA, "R", Context);

        // ------------------------------------------------------------------ 3: las marcas del desviador

        /// <summary>El poste que se fue se lleva sus niveles apagados: no pasan al que toma su columna, tampoco a uno de una variable.</summary>
        [Fact]
        public void TheLevelsOffOfAPostThatLeftDoNotLandOnAnother()
        {
            var draft = Draft(2, SelectiveSafetyDefaults.DesviadorType);
            var safety = draft.CopySafety().ToList();
            RackCadSafetyEdit.SetDesviador(Family(safety, SelectiveSafetyDefaults.DesviadorType), 2, 0, false); // P3 · N1
            draft.ReplaceSafety(safety);
            Assert.True(draft.Recompose(), draft.LastError);
            Assert.Null(Link(draft, Level(1, 0), 1.0)); // P2 · N1, encendido por su variable

            Assert.Null(draft.SetFrontCount(1).Error);
            Assert.True(draft.Recompose(), draft.LastError);
            Assert.Null(draft.SetSegments(0, new[] { new SelectiveSegment { Length = 40.0, Loaded = true }, new SelectiveSegment { Loaded = true } }).Error);
            Assert.True(draft.Recompose(), draft.LastError);
            Assert.Empty(Off(draft));
            Assert.Equal(1.0, draft.EffectiveOf(Level(1, 0)));

            var registry = G9ContractTestSupport.Registry(G9ContractTestSupport.Literal(V, "CON", 1.0).Replace("\"Type\":\"Length\"", "\"Type\":\"Boolean\""));
            var written = Write(draft, Rack(draft.Design, RackA), registry);
            Assert.True(written.IsSuccess, written.Error);
        }

        // ------------------------------------------------------------------ 4: el literal detrás de la variante del tope

        /// <summary>Con la variante del tope en una variable que sí va en un poste estructural, el tipo cambia y el rack se escribe.</summary>
        [Fact]
        public void ATopeOfAVariableLetsTheRackTurnStructural()
        {
            var rules = HeaderConstructionRules.For(FrameConstruction.StructuralBolted);
            var variants = SelectiveSafetyFamilies.VariantsOfType(Catalog.SafetyElements, SelectiveSafetyDefaults.TopeType).Select(variant => variant.Id).ToList();
            var fits = variants.First(id => rules.TopeFits(Catalog, id));
            var formedOnly = variants.First(id => !rules.TopeFits(Catalog, id));
            var draft = Draft(2, SelectiveSafetyDefaults.TopeType, formedOnly);
            var rack = Rack(draft.Design, RackA);
            var registry = G9ContractTestSupport.Registry(LinkedChoiceTests.ChoiceJson(V, "TOPE", VariableType.ChoiceTopeVariant, fits));
            Assert.Null(Link(draft, SelectiveChoiceProperties.TopeVariant, ChoiceCodes.Of(fits)));
            var first = Write(draft, rack, registry);
            Assert.True(first.IsSuccess, first.Error);

            Assert.Null(ChangeType(draft, FrameConstruction.StructuralBolted));
            var second = Write(draft, first.Authored, registry);
            Assert.True(second.IsSuccess, second.Error);
            Assert.True(second.Authored.HasBindingEntry(SelectiveChoiceProperties.TopeVariant));
            Assert.Equal(fits, Family(second.Effective.SafetySelections, SelectiveSafetyDefaults.TopeType).ElementId);
            // Detrás queda una variante que el rack admite: si la variable falta un día, reparar el rack lo dibuja.
            Assert.Equal(fits, Family(second.Authored.ToDomain().SafetySelections, SelectiveSafetyDefaults.TopeType).ElementId);
            Assert.True(Write(draft, second.Authored, registry).IsSuccess);
        }

        // ------------------------------------------------------------------ 5: el larguero trasero de una variable

        /// <summary>Al pasar a estructural, un larguero trasero de una variable no se toca: el rack se sigue pudiendo editar y dice qué larguero es.</summary>
        [Fact]
        public void ABackLargueroOfAVariableIsNotReplacedByTheTypeOfCabecera()
        {
            var draft = Draft(2);
            var cell = SelectivePlace.Cell(0, 0, 1);
            var property = cell.Of(SelectiveChoiceProperties.BackBeam);
            var formed = draft.Cell(0, 0, 1).BeamId.Trim();
            foreach (var back in new[] { formed, "LARGUERO_ESCALON_CON_ANGULO_3_REMACHES" })
            {
                Assert.Null(Link(draft, property, ChoiceCodes.Of(back)));
                Assert.Null(ChangeType(draft, FrameConstruction.StructuralBolted));
                Assert.Equal(back, SelectiveBackBeam.OrFront(draft.Cell(0, 0, 1).BackBeamId, draft.Cell(0, 0, 1).BeamId).Trim(), ignoreCase: true);
                Assert.True(draft.IsLinked(property));
                Assert.Contains("no conecta con el poste estructural", draft.OutputBlockReason);
                Assert.Equal(SelectiveStructuralBeams.DefaultBeamId, draft.Cell(0, 1, 1).BeamId, ignoreCase: true); // the others follow the type

                // Se puede seguir editando, y desvincularlo y elegir otro por la lista lo resuelve.
                Assert.Null(draft.SetLevelCount(new[] { 1 }, 5).Error);
                Assert.True(draft.Recompose(), draft.LastError);
                Assert.Null(draft.Unlink(new[] { property }).Error);
                var at = new[] { new SelectiveMatrixPosition(0, 1) };
                Assert.Null(draft.SetBackBeam(at, null).Error);
                Assert.Null(draft.SetBeam(at, SelectiveStructuralBeams.DefaultBeamId).Error);
                Assert.True(draft.Recompose(), draft.LastError);
                Assert.Null(draft.OutputBlockReason);
                Assert.Null(ChangeType(draft, FrameConstruction.Formed));
            }
        }

        // ------------------------------------------------------------------ 6: una cabecera estructural que no cabe

        [Fact]
        public void AStructuralRackWhoseCabeceraDoesNotFitIsRefusedBeforeItIsDrawn()
        {
            var draft = Draft(2);
            Assert.Null(ChangeType(draft, FrameConstruction.StructuralBolted));
            Assert.Null(draft.OutputBlockReason);
            var rack = Rack(draft.Design, RackA, (SelectivePlace.Front(0, 0).Of(SelectiveElementMeasures.HeaderHeight).Value, X), (SelectivePlace.Front(0, 1).Of(SelectiveElementMeasures.HeaderHeight).Value, X));
            rack.SchemaVersion = SelectivePalletDesignDocument.StructuralSchemaVersion;
            ProjectVariablesDocument Registry(double value) => G9ContractTestSupport.Registry(G9ContractTestSupport.Literal(X, "ALTO", value));
            ProjectVariablesBatchResult Plan(double value) => ProjectVariablesBatch.Plan(Read(Registry(200.0)), new[] { View(rack) },
                new ProjectVariablesBatchRequest(new[] { new ProjectVariableDraftRow(X, false, "ALTO", value.ToString(System.Globalization.CultureInfo.InvariantCulture)) }, Array.Empty<string>()), Context);

            var fine = Plan(210.0);
            Assert.True(fine.IsSuccess, string.Join(" | ", fine.Errors.Select(error => error.Text)));
            var refused = Plan(6.0);
            Assert.False(refused.IsSuccess);
            Assert.Contains("no se podría redibujar con este borrador: La primera placa de celosía no cabe en el poste", Assert.Single(refused.Errors).Text);

            // Y la ventana lo dice antes de escribir, también a mano.
            Assert.Null(draft.SetHeightOverride(new[] { 0, 1 }, 6.0).Error);
            Assert.True(draft.Recompose(), draft.LastError);
            Assert.Contains("no cabe en el poste", draft.OutputBlockReason);
        }

        // ------------------------------------------------------------------ 7: el peralte de poste de Push Back

        /// <summary>En Push Back 0 es «el de la cabecera», como dice su campo: una variable también lo da. En Dinámico y en el Selectivo, no.</summary>
        [Fact]
        public void OnlyThePushBackTakesZeroAsTheOneOfTheCabecera()
        {
            Assert.True(LinkedPropertyDomains.Accepts(PushBackLinkedProperties.Catalogue.Single(row => row.PropertyId == PushBackLinkedProperties.PostPeralte).Domain, 0.0));
            Assert.False(LinkedPropertyDomains.Accepts(DynamicLinkedProperties.Catalogue.Single(row => row.PropertyId == DynamicLinkedProperties.PostPeralte).Domain, 0.0));
            Assert.True(Context.Properties.TryGetDescriptor(ProjectPropertyIds.SelectivePostPeralte, out var selective));
            Assert.False(LinkedPropertyDomains.Accepts(selective.Domain, 0.0));
        }

        // ------------------------------------------------------------------ 8: el nivel que ya no existe

        /// <summary>Un cambio de variables que quita un nivel se lleva el vínculo del desviador de ese nivel, aunque los frentes de al lado sumen más.</summary>
        [Fact]
        public void ALevelOfTheDesviadorThatAVariableTakesAwayTakesItsLink()
        {
            var draft = Draft(2, SelectiveSafetyDefaults.DesviadorType);
            Assert.Null(draft.SetLevelCount(new[] { 0, 1 }, 4).Error);
            Assert.True(draft.Recompose(), draft.LastError);
            var last = draft.DesviadorLevelsPerPost()[1] - 1;
            var gone = Level(1, last).Value;
            var stays = Level(1, 0).Value;
            var rack = Rack(draft.Design, RackA, (SelectivePlace.Front(0, 0).Of(SelectiveCountProperties.FrontLevels).Value, X), (SelectivePlace.Front(0, 1).Of(SelectiveCountProperties.FrontLevels).Value, X), (gone, V), (stays, V));
            ProjectVariablesDocument Registry(int count) => G9ContractTestSupport.Registry(LinkedNumberTests.NumberJson(X, "NIVELES", count),
                G9ContractTestSupport.Literal(V, "CON", 1.0).Replace("\"Type\":\"Length\"", "\"Type\":\"Boolean\""));
            var plan = ProjectVariablesBatch.Plan(Read(Registry(4)), new[] { View(rack) },
                new ProjectVariablesBatchRequest(new[] { new ProjectVariableDraftRow(X, false, "NIVELES", "3") }, Array.Empty<string>()), Context);
            Assert.True(plan.IsSuccess, string.Join(" | ", plan.Errors.Select(error => error.Text)));
            var mutation = Assert.Single(plan.Plan.RackMutations);
            Assert.DoesNotContain(gone, mutation.AuthoredOutput.PropertyValues.Keys);
            Assert.Contains(stays, mutation.AuthoredOutput.PropertyValues.Keys);
        }

        // ------------------------------------------------------------------ 9: las palabras

        [Fact]
        public void ARefusalNamesTheRackOnceAndTheFieldByItsName()
        {
            // Una fórmula del campo que divide entre una variable que pasa a valer 0: una longitud puede valer 0 (decisión 10).
            var rack = Rack(Draft(2).Design, RackA, ("selective.palletTolerance", X));
            rack.PropertyValues["selective.palletTolerance"] = SelectivePropertyValueDocument.FromExpression(
                BoundExpression.Binary(BoundBinaryOperator.Divide, BoundExpression.Number(4.0), BoundExpression.Reference(SymbolId.ProjectVariable(X))));
            var registry = G9ContractTestSupport.Registry(G9ContractTestSupport.Literal(X, "N", 2.0));
            var plan = ProjectVariablesBatch.Plan(Read(registry), new[] { View(rack) }, new ProjectVariablesBatchRequest(
                new[] { new ProjectVariableDraftRow(X, false, "N", "0") }, Array.Empty<string>()), Context);
            Assert.EndsWith(" no se podría redibujar con este borrador: " + SelectiveLinkedPropertyLabels.WithArticle(PropertyId.Parse("selective.palletTolerance"))
                            + ": su fórmula no da un número: división entre cero.", Assert.Single(plan.Errors).Text);

            Assert.Equal("el tope no va", RackReasonText.Unnamed("El rack «A»: el tope no va", RackA, "A"));
            Assert.Equal("El rack «B»: el tope no va", RackReasonText.Unnamed("El rack «B»: el tope no va", RackA, "A"));
            Assert.Equal("El fondo de tarima debe ser mayor que cero.", RackReasonText.Of(new ArgumentOutOfRangeException("pallet", "El fondo de tarima debe ser mayor que cero.")));
        }
    }
}
