using System;
using System.Collections.Generic;
using System.Linq;
using RackCad.Application.Persistence;
using RackCad.Application.ProjectVariables;
using RackCad.Application.Systems.Selective;
using RackCad.Application.Systems.Shared;
using RackCad.Application.VentanaRackCad;
using RackCad.Domain.Systems.Selective;
using RackCad.Domain.Systems.Shared;
using Xunit;
using static RackCad.Tests.PostPeralteCommitFixture;

namespace RackCad.Tests
{
    /// <summary>
    /// I-74 Lote 09 (ADR-0062): the tope and the parrilla of each box of the grid of the safety (a front and a larguero, in every fondo) and
    /// the three views of «Mostrar cotas en», each one a yes/no of its own.
    /// </summary>
    public class LinkedSafetyCellTests
    {
        private const string B = Y;

        private static RackCad.Application.Catalogs.RackCatalog Catalog => LinkedPropertyContractCases.Catalog;

        private static SelectiveLinkedContext Context => SelectiveLinkedContext.Of(Catalog);

        // F2 · larguero 2: N3 of the matrix of a new rack, whose N1 is the floor.
        private static readonly SelectivePlace Box = SelectivePlace.SafetyCell(1, 1);

        private static readonly SelectiveMatrixPosition BoxCell = new SelectiveMatrixPosition(1, 2);

        private static PropertyId Tope => Box.Of(SelectiveElementMeasures.TopeCell);

        private static SelectiveLinkedPropertyDescriptor Row(PropertyId property)
        {
            Assert.True(Context.Properties.TryGetDescriptor(property, out var row), property.ToString());
            return row;
        }

        private static SelectivePalletDesign WithTope() => LinkedPropertyContractCases.Of("selective.safety.topeSaque").Design(6.0);

        private static SelectivePalletDesign WithParrilla() => LinkedPropertyContractCases.Of("selective.safety.parrillaAncho").Design(20.0);

        private static SelectivePalletDesign WithoutSafety() => LinkedPropertyContractCases.Of(ProjectPropertyIds.SelectiveVerticalClearanceToken).Design(5.0);

        private static SelectiveDraftEditor Draft(SelectivePalletDesign design)
        {
            var draft = SelectiveDraftEditor.CreateNew(Catalog);
            Assert.True(draft.LoadFrom(design, new Dictionary<PropertyId, LinkedPropertyEditState>(), "Selectivo A"), draft.LastError);
            Assert.True(draft.Recompose(), draft.LastError);
            return draft;
        }

        private static void Link(SelectiveDraftEditor draft, PropertyId property, double value)
            => Assert.Null(draft.SetLinkedSource(property, LinkedPropertyEditState.Reference(value, VariableId.Parse(B)), value).Error);

        private static bool IsLinked(SelectiveDraftEditor draft, PropertyId property)
            => draft.LinkedPropertyFinalStates.TryGetValue(property, out var state) && state.IsReference;

        private static SelectiveSafetySelection Family(IEnumerable<SelectiveSafetySelection> safety, string type)
            => SelectiveSafetyFamilies.SelectedOfType(safety.ToList(), Catalog.SafetyElements, type) ?? throw new InvalidOperationException(type);

        private static IList<SelectiveGridCell> TopeOff(SelectivePalletDesign design) => Family(design.SafetySelections, SelectiveSafetyDefaults.TopeType).TopeOffCells;

        // ------------------------------------------------------------------ the box

        [Fact]
        public void ABoxIsNamedByItsFrontAndItsLarguero()
        {
            Assert.Equal("F3 · larguero 2", SelectivePlace.SafetyCell(2, 1).Name);
            Assert.Equal("selective.safetyCell.tope@3.2", SelectivePlace.SafetyCell(2, 1).Of(SelectiveElementMeasures.TopeCell).Value);
            Assert.Equal("Tope de F3 · larguero 2", Row(PropertyId.Parse("selective.safetyCell.tope@3.2")).Text.Title);
            Assert.Equal("la parrilla de F3 · larguero 2", Row(PropertyId.Parse("selective.safetyCell.parrilla@3.2")).Text.WithArticle);

            // Only the canonical form, with its two numbers, is a box.
            Assert.False(Context.Properties.TryGetDescriptor(PropertyId.Parse("selective.safetyCell.tope@3"), out _));
            Assert.False(Context.Properties.TryGetDescriptor(PropertyId.Parse("selective.safetyCell.tope@1.3.2"), out _));
            Assert.False(Context.Properties.TryGetDescriptor(SelectiveElementMeasures.TopeCell, out _)); // the row alone governs nothing
        }

        [Fact]
        public void ABoxIsThereWhileAFondoHasThatLarguero()
        {
            var design = WithTope();
            Assert.False(design.Bays[1].FloorBeam);
            var levels = design.Bays[1].Levels.Count;
            Assert.True(SelectivePlaces.Exists(design, SelectivePlace.SafetyCell(1, levels - 2))); // the top larguero
            Assert.False(SelectivePlaces.Exists(design, SelectivePlace.SafetyCell(1, levels - 1))); // N1 is the floor: one larguero less
            Assert.False(SelectivePlaces.Exists(design, SelectivePlace.SafetyCell(design.Bays.Count, 0)));

            design.Bays[1].FloorBeam = true;
            Assert.True(SelectivePlaces.Exists(design, SelectivePlace.SafetyCell(1, levels - 1)));
            Assert.Equal(design.Bays.Sum(bay => bay.FloorBeam ? bay.Levels.Count : bay.Levels.Count - 1),
                SelectivePlaces.All(design, SelectivePlaceKind.SafetyCell).Count());
        }

        [Fact]
        public void ABoxSaysYesUnlessTheFamilyKeepsItOff()
        {
            var design = WithTope();
            var row = Row(Tope);
            Assert.Equal(1.0, SelectiveLinkedValues.Value(row, design, Context));

            TopeOff(design).Add(new SelectiveGridCell { Frente = 1, Level = 1 });
            Assert.Equal(0.0, SelectiveLinkedValues.Value(row, design, Context));
            Assert.Equal(1.0, SelectiveLinkedValues.Value(Row(SelectivePlace.SafetyCell(0, 1).Of(SelectiveElementMeasures.TopeCell)), design, Context));

            Assert.True(SelectiveLinkedValues.TryWrite(row, design, 1.0, Context, out var problem), problem);
            Assert.Empty(TopeOff(design));
            Assert.True(SelectiveLinkedValues.TryWrite(row, design, 0.0, Context, out problem), problem);
            Assert.True(SelectiveLinkedValues.TryWrite(row, design, 0.0, Context, out problem), problem);
            Assert.Single(TopeOff(design)); // No twice is one mark
        }

        [Fact]
        public void TheParrillaOfABoxIsKeptByItsOwnFamily()
        {
            var design = WithParrilla();
            var row = Row(Box.Of(SelectiveElementMeasures.ParrillaCell));
            Assert.Equal(1.0, SelectiveLinkedValues.Value(row, design, Context));
            Assert.True(SelectiveLinkedValues.TryWrite(row, design, 0.0, Context, out var problem), problem);
            var parrilla = Family(design.SafetySelections, SelectiveSafetyDefaults.ParrillaType);
            Assert.Equal((1, 1), parrilla.ParrillaOffCells.Select(cell => (cell.Frente, cell.Level)).Single());
            Assert.Null(SelectiveLinkedValues.Value(Row(Tope), design, Context)); // this rack has no tope
        }

        [Fact]
        public void WithoutItsFamilyABoxHasNothingToApplyTo()
        {
            var design = WithoutSafety();
            Assert.True(SelectivePlaces.Exists(design, Box));
            var at = SelectiveLinkedValues.Locate(Row(Tope), design, Context);
            Assert.NotEqual(SelectiveLinkedTargetState.Present, at.State);
            Assert.Null(SelectiveLinkedValues.Value(Row(Tope), design, Context));
            Assert.False(SelectiveLinkedValues.TryWrite(Row(Tope), design, 0.0, Context, out _));
        }

        // ------------------------------------------------------------------ the draft

        [Fact]
        public void TheBoxesOfTheMatrixDoNotChangeABoxAVariableGoverns()
        {
            var draft = Draft(WithTope());
            Assert.Equal(new[] { Box }, SelectiveSafetyView.Boxes(draft, new[] { BoxCell }));
            Link(draft, Tope, 1.0);

            var refused = SelectiveSafetyView.WriteTope(draft, new[] { BoxCell }, false);
            Assert.True(refused.Refused);
            Assert.Contains("gobierna el tope de F2 · larguero 2", refused.Error);
            Assert.Equal(1.0, draft.EffectiveOf(Tope));
            Assert.True(SelectiveSafetyView.WriteAll(draft, SelectiveSafetyDefaults.TopeType, false).Refused); // not only the free ones

            // Another box is free, and the box itself is written through its variable.
            Assert.False(SelectiveSafetyView.WriteTope(draft, new[] { new SelectiveMatrixPosition(0, 2) }, false).Refused);
            Link(draft, Tope, 0.0);
            Assert.Equal(0.0, draft.EffectiveOf(Tope));
            Assert.True(draft.Recompose(), draft.LastError);
            Assert.Contains(TopeOff(draft.Design), cell => cell.Frente == 1 && cell.Level == 1);

            // Unlinked, the box writes it again.
            Assert.Null(draft.SetLinkedSource(Tope, LinkedPropertyEditState.Literal(0.0), 0.0).Error);
            Assert.False(SelectiveSafetyView.WriteTope(draft, new[] { BoxCell }, true).Refused);
            Assert.Equal(1.0, draft.EffectiveOf(Tope));
        }

        // ------------------------------------------------------------------ a change of variables (the review of the lot)

        private static ProjectVariablesDocument Register(bool b)
            => G9ContractTestSupport.Registry(G9ContractTestSupport.Literal(X, "Peralte", 5.0),
                G9ContractTestSupport.Literal(B, "PISO", b ? 1.0 : 0.0).Replace("\"Type\":\"Length\"", "\"Type\":\"Boolean\""));

        [Fact]
        public void AVariableThatTakesTheLargueroAPisoAwayTakesTheLinkOfTheBoxThatGoesWithIt()
        {
            // F1 with «Larguero a piso»: its last larguero is its top level, and exists only while the floor beam does.
            var draft = Draft(WithTope());
            Assert.Null(draft.SetFloorBeam(new[] { 0 }, true).Error);
            Assert.True(draft.Recompose(), draft.LastError);
            var top = SelectivePlace.SafetyCell(0, draft.LevelCount(0, 0) - 1);
            var floorBeam = SelectivePlace.Front(0, 0).Of(SelectiveElementMeasures.FloorBeam);
            var rack = Rack(draft.Design, RackA, (floorBeam.Value, B), (top.Of(SelectiveElementMeasures.TopeCell).Value, B));
            Assert.True(SelectivePlaces.Exists(rack, top));

            // PISO = No: the change goes through, the box is not there and its link leaves; the link of the floor beam stays.
            var resolution = new SelectiveEffectiveDesignResolver().Resolve(rack, Register(false), Context);
            Assert.True(resolution.IsSuccess, resolution.Error);
            Assert.False(resolution.Design.Bays[0].FloorBeam);
            Assert.False(SelectivePlaces.Exists(resolution.Design, top));
            var next = SelectiveStructureCounts.Follow(rack, resolution.Design, Context);
            Assert.NotSame(rack, next);
            Assert.Equal(new[] { floorBeam.Value }, next.PropertyValues.Keys);
            Assert.Equal(2, rack.PropertyValues.Count); // the document read is not touched
            Assert.Equal(rack.DimensionViews, next.DimensionViews);

            // PISO = Sí: nothing leaves.
            var yes = new SelectiveEffectiveDesignResolver().Resolve(rack, Register(true), Context);
            Assert.True(yes.IsSuccess, yes.Error);
            Assert.Same(rack, SelectiveStructureCounts.Follow(rack, yes.Design, Context));
        }

        [Fact]
        public void ARackThatNeverChoseItsViewsStillHasNotWhenACountChangesItsStructure()
        {
            var design = Draft(WithTope()).Design;
            Assert.Null(design.DimensionViews);
            var fronts = SelectivePlaces.FrontCount(design, 0);
            var rack = Rack(design, RackA, (SelectiveYesNoProperties.DimensionsFrontal.Value, B), ("selective.fondo.fronts@1", H));
            var registry = G9ContractTestSupport.Registry(G9ContractTestSupport.Literal(X, "Peralte", 5.0),
                G9ContractTestSupport.Literal(B, "PISO", 0.0).Replace("\"Type\":\"Length\"", "\"Type\":\"Boolean\""),
                LinkedNumberTests.NumberJson(H, "N", fronts + 1));

            var resolution = new SelectiveEffectiveDesignResolver().Resolve(rack, registry, Context);
            Assert.True(resolution.IsSuccess, resolution.Error);
            Assert.False(DimensionViewPolicy.Shows(resolution.Design.DimensionViews, DimensionViewKind.Frontal)); // what the variable says
            var next = SelectiveStructureCounts.Follow(rack, resolution.Design, Context);

            Assert.Equal(fronts + 1, SelectivePlaces.FrontCount(next.ToDomain(), 0)); // the structure the count gives
            Assert.Null(next.DimensionViews); // and the views as they were: never chosen
            Assert.True(next.PropertyValues.ContainsKey(SelectiveYesNoProperties.DimensionsFrontal.Value));
        }

        [Fact]
        public void ABoxOfAFamilyTheRackKeepsTwiceIsNotReadNorWritten()
        {
            var design = WithTope();
            var tope = Family(design.SafetySelections, SelectiveSafetyDefaults.TopeType);
            design.SafetySelections.Add(new SelectiveSafetySelection { ElementId = tope.ElementId, Side = tope.Side, TopeFrontal = true, TopeSaque = 3.0 });
            var draft = SelectiveDraftEditor.CreateNew(Catalog);
            draft.LoadFrom(design, new Dictionary<PropertyId, LinkedPropertyEditState>(), "Selectivo A");

            Assert.Null(draft.EffectiveOf(Tope));
            Assert.NotNull(draft.SetLinkedSource(Tope, LinkedPropertyEditState.Reference(0.0, VariableId.Parse(B)), 0.0).Error);
            Assert.All(design.SafetySelections, selection => Assert.Empty(selection.TopeOffCells));
        }

        [Fact]
        public void ALinkedBoxWithoutItsFamilySaysItOnce()
        {
            var draft = Draft(WithTope());
            Link(draft, Tope, 0.0);
            Assert.True(draft.Recompose(), draft.LastError);
            draft.ReplaceSafety(Array.Empty<SelectiveSafetySelection>()); // the family goes: its links with it
            Assert.False(IsLinked(draft, Tope));

            // A stored rack whose link of a box finds no family.
            var rack = Rack(WithoutSafety(), RackA, (Tope.Value, B));
            var stored = SelectiveDraftEditor.CreateNew(Catalog);
            var states = new Dictionary<PropertyId, LinkedPropertyEditState> { [Tope] = LinkedPropertyEditState.Reference(0.0, VariableId.Parse(B)) };
            stored.LoadFrom(rack.ToDomain(), states, "Selectivo A");
            Assert.False(stored.Recompose());
            Assert.Equal("El vínculo de «Tope de F2 · larguero 2» no tiene a qué aplicarse: el rack no tiene ningún tope.", stored.LastError);
        }

        [Fact]
        public void InTwoFondosWithADifferentFloorBeamTheBoxIsTheSameLarguero()
        {
            var draft = Draft(WithTope());
            Assert.Null(draft.SetFondoCount(2).Error);
            Assert.True(draft.Recompose(), draft.LastError);
            draft.SetFondoScope(1);
            Assert.Null(draft.SetFloorBeam(new[] { 0 }, true).Error);
            Assert.True(draft.Recompose(), draft.LastError);

            // Larguero 1 of F1 is N2 in the first fondo (N1 rests on the floor) and N1 in the second (with «Larguero a piso»).
            var first = SelectivePlace.SafetyCell(0, 0);
            draft.SetFondoScope(0);
            Assert.Equal(new[] { first }, SelectiveSafetyView.Boxes(draft, new[] { new SelectiveMatrixPosition(0, 1) }));
            draft.SetFondoScope(1);
            Assert.Equal(new[] { first }, SelectiveSafetyView.Boxes(draft, new[] { new SelectiveMatrixPosition(0, 0) }));
            draft.SetFondoScope(null);
            Assert.Empty(SelectiveSafetyView.Boxes(draft, new[] { new SelectiveMatrixPosition(0, 1) })); // the fondos disagree: no box

            // Linked from the second fondo, the first one does not change it either.
            draft.SetFondoScope(1);
            var tope = first.Of(SelectiveElementMeasures.TopeCell);
            Link(draft, tope, 0.0);
            Assert.True(draft.Recompose(), draft.LastError);
            draft.SetFondoScope(0);
            Assert.Equal(false, SelectiveSafetyView.Tope(draft, 0, 1));
            Assert.True(SelectiveSafetyView.WriteTope(draft, new[] { new SelectiveMatrixPosition(0, 1) }, true).Refused);
        }

        [Fact]
        public void EditarSeguridadDoesNotChangeALinkedBox()
        {
            var draft = Draft(WithTope());
            Link(draft, Tope, 1.0);
            var result = draft.CopySafety().ToList();
            Family(result, SelectiveSafetyDefaults.TopeType).TopeOffCells.Add(new SelectiveGridCell { Frente = 1, Level = 1 });
            Assert.Equal("No se aplicó nada de «Editar seguridad…»: cambia o quita algo vinculado (el tope de F2 · larguero 2). Desvincula la "
                         + "casilla en «Matriz» › «Seguridad de la celda».", draft.SafetyEditRefusal(result));

            var other = draft.CopySafety().ToList();
            Family(other, SelectiveSafetyDefaults.TopeType).TopeOffCells.Add(new SelectiveGridCell { Frente = 0, Level = 1 });
            Assert.Null(draft.SafetyEditRefusal(other));
        }

        [Fact]
        public void FewerLevelsTakeTheLinksOfTheBoxesThatGo()
        {
            var draft = Draft(WithTope());
            var top = SelectivePlace.SafetyCell(1, 2).Of(SelectiveElementMeasures.TopeCell); // N4 of F2
            Link(draft, top, 1.0);
            Link(draft, Tope, 1.0);
            Assert.True(IsLinked(draft, top));

            Assert.Null(draft.SetLevelCount(new[] { 1 }, 3).Error);
            Assert.True(draft.Recompose(), draft.LastError);
            Assert.False(IsLinked(draft, top));
            Assert.True(IsLinked(draft, Tope)); // the box that stays keeps its link
        }

        [Fact]
        public void TakingTheFamilyAwayTakesTheLinksOfItsBoxes()
        {
            var draft = Draft(WithTope());
            Link(draft, Tope, 1.0);
            var tope = Family(draft.CopySafety(), SelectiveSafetyDefaults.TopeType).ElementId;
            draft.ReplaceSafety(draft.CopySafety().Where(s => !string.Equals(s.ElementId, tope, StringComparison.OrdinalIgnoreCase)));
            Assert.True(draft.Recompose(), draft.LastError);
            Assert.False(IsLinked(draft, Tope));
        }

        // ------------------------------------------------------------------ «Mostrar cotas en»

        [Fact]
        public void EachViewOfTheDimensionsIsAYesNoOfItsOwn()
        {
            var design = WithoutSafety();
            design.DimensionViews = null;
            var frontal = Row(SelectiveYesNoProperties.DimensionsFrontal);
            Assert.Equal(1.0, SelectiveLinkedValues.Value(frontal, design, Context));

            // Sí on a rack that never chose its views keeps it so.
            Assert.True(SelectiveLinkedValues.TryWrite(frontal, design, 1.0, Context, out var problem), problem);
            Assert.Null(design.DimensionViews);

            Assert.True(SelectiveLinkedValues.TryWrite(frontal, design, 0.0, Context, out problem), problem);
            Assert.Equal(DimensionViewVisibility.Lateral | DimensionViewVisibility.Planta, design.DimensionViews);
            Assert.Equal(0.0, SelectiveLinkedValues.Value(frontal, design, Context));
            Assert.Equal(1.0, SelectiveLinkedValues.Value(Row(SelectiveYesNoProperties.DimensionsPlanta), design, Context));

            // A mark this version does not know stays.
            design.DimensionViews = (DimensionViewVisibility)16 | DimensionViewVisibility.Frontal;
            Assert.True(SelectiveLinkedValues.TryWrite(Row(SelectiveYesNoProperties.DimensionsLateral), design, 1.0, Context, out problem), problem);
            Assert.Equal((DimensionViewVisibility)16 | DimensionViewVisibility.Frontal | DimensionViewVisibility.Lateral, design.DimensionViews);
        }

        [Fact]
        public void AViewLinkedInTheDraftIsDrawnAndItsBoxIsReadOnly()
        {
            var draft = Draft(WithoutSafety());
            Link(draft, SelectiveYesNoProperties.DimensionsPlanta, 0.0);
            Assert.True(draft.Recompose(), draft.LastError);
            Assert.False(DimensionViewPolicy.Shows(draft.Design.DimensionViews, DimensionViewKind.Planta));
            Assert.True(DimensionViewPolicy.Shows(draft.Design.DimensionViews, DimensionViewKind.Frontal));
            Assert.False(DimensionViewPolicy.Shows(draft.DimensionViews, DimensionViewKind.Planta));
            Assert.NotNull(draft.LinkedReadOnlyReason(SelectiveYesNoProperties.DimensionsPlanta));

            // The other two are still written by hand, and the linked one stays as its variable says.
            draft.SetDimensionViews(false, true, false);
            Assert.True(draft.Recompose(), draft.LastError);
            Assert.False(DimensionViewPolicy.Shows(draft.Design.DimensionViews, DimensionViewKind.Frontal));
            Assert.Equal(0.0, draft.EffectiveOf(SelectiveYesNoProperties.DimensionsPlanta));
        }
    }
}
