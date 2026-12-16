using System.Collections.Generic;
using System.Linq;
using RackCad.Application.Persistence;
using RackCad.Application.ProjectVariables;
using RackCad.Application.Systems.Selective;
using RackCad.Application.VentanaRackCad;
using RackCad.Application.Workspace;
using RackCad.Domain.Systems.Selective;
using Xunit;
using static RackCad.Tests.PostPeralteCommitFixture;

namespace RackCad.Tests
{
    /// <summary>
    /// I-74 Lote 10: each tramo of a «medio frente» (a front of a fondo split in tramos) links its length and «Con largueros». The calculated
    /// tramo has no length to link: it is what is left of the front. «Aplicar tramos» does not change a tramo a variable governs.
    /// </summary>
    public class LinkedSegmentTests
    {
        private const string B = Y;

        private static RackCad.Application.Catalogs.RackCatalog Catalog => LinkedPropertyContractCases.Catalog;

        private static SelectiveLinkedContext Context => SelectiveLinkedContext.Of(Catalog);

        // F1 of the fondo 1 split in two tramos: the first with its length, the second the calculated one, with 20 in left.
        private static SelectivePalletDesign Split() => SplitDesign(Catalog, rest: 20.0);

        private static PropertyId Length(int tramo, int front = 0, int fondo = 0)
            => SelectivePlace.Segment(fondo, front, tramo).Of(SelectiveElementMeasures.SegmentLength);

        private static PropertyId Loaded(int tramo, int front = 0, int fondo = 0)
            => SelectivePlace.Segment(fondo, front, tramo).Of(SelectiveElementMeasures.SegmentLoaded);

        private static SelectiveLinkedPropertyDescriptor Row(PropertyId property)
        {
            Assert.True(Context.Properties.TryGetDescriptor(property, out var row), property.ToString());
            return row;
        }

        private static SelectiveDraftEditor Draft(SelectivePalletDesign design)
        {
            var draft = SelectiveDraftEditor.CreateNew(Catalog);
            Assert.True(draft.LoadFrom(design, new Dictionary<PropertyId, LinkedPropertyEditState>(), "Selectivo A"), draft.LastError);
            Assert.True(draft.Recompose(), draft.LastError);
            return draft;
        }

        private static ProjectVariablesDocument Register(double tramo, bool b)
            => G9ContractTestSupport.Registry(G9ContractTestSupport.Literal(X, "TRAMO", tramo),
                G9ContractTestSupport.Literal(B, "CARGA", b ? 1.0 : 0.0).Replace("\"Type\":\"Length\"", "\"Type\":\"Boolean\""));

        private static List<SelectiveSegment> Copy(IEnumerable<SelectiveSegment> segments)
            => segments.Select(segment => new SelectiveSegment { Length = segment.Length, Loaded = segment.Loaded }).ToList();

        // ------------------------------------------------------------------ the tramo

        [Fact]
        public void ATramoIsNamedByItsFrontItsNumberAndItsFondo()
        {
            Assert.Equal("F2 · tramo 3 del fondo 1", SelectivePlace.Segment(0, 1, 2).Name);
            Assert.Equal("selective.segment.length@1.2.3", Length(2, front: 1).Value);
            Assert.Equal("selective.segment.loaded@1.2.3", Loaded(2, front: 1).Value);
            Assert.Equal(VariableType.Length, Row(Length(0)).VariableType);
            Assert.Equal(LinkedPropertyDomain.YesNo, Row(Loaded(0)).Domain);
            Assert.NotNull(Row(Length(0)).Fit); // it enters the fit of the medios frentes

            // Only the canonical form, with its three numbers, is a tramo.
            Assert.False(Context.Properties.TryGetDescriptor(PropertyId.Parse("selective.segment.length@1.2"), out _));
            Assert.False(Context.Properties.TryGetDescriptor(SelectiveElementMeasures.SegmentLength, out _));
        }

        [Fact]
        public void ATramoIsThereWhileItsFrontIsSplit()
        {
            var design = Split();
            Assert.True(SelectivePlaces.Exists(design, SelectivePlace.Segment(0, 0, 0)));
            Assert.True(SelectivePlaces.Exists(design, SelectivePlace.Segment(0, 0, 1)));
            Assert.False(SelectivePlaces.Exists(design, SelectivePlace.Segment(0, 0, 2)));
            Assert.False(SelectivePlaces.Exists(design, SelectivePlace.Segment(0, 1, 0))); // F2 is whole
            Assert.Equal(2, SelectivePlaces.All(design, SelectivePlaceKind.Segment).Count());

            var document = SelectivePalletDesignDocument.From(design, RackA, "Rack");
            Assert.True(SelectivePlaces.Exists(document, SelectivePlace.Segment(0, 0, 1)));
            Assert.False(SelectivePlaces.Exists(document, SelectivePlace.Segment(0, 1, 0)));

            // One tramo is a whole front: no tramo.
            design.Bays[0].Segments.RemoveAt(1);
            Assert.False(SelectivePlaces.Exists(design, SelectivePlace.Segment(0, 0, 0)));
        }

        // ------------------------------------------------------------------ the variable

        [Fact]
        public void AVariableGivesTheLengthOfATramoAndWhetherItCarriesLargueros()
        {
            var design = Split();
            var before = design.Bays[0].Segments[0].Length;
            var rack = Rack(design, RackA, (Length(0).Value, X), (Loaded(1).Value, B));

            var resolution = new SelectiveEffectiveDesignResolver().Resolve(rack, Register(before - 10.0, b: false), Context);
            Assert.True(resolution.IsSuccess, resolution.Error);
            Assert.Equal(before - 10.0, resolution.Design.Bays[0].Segments[0].Length, 6);
            Assert.False(resolution.Design.Bays[0].Segments[1].Loaded);
            Assert.True(resolution.Design.Bays[0].Segments[0].Loaded); // the one with no link is as it was
            Assert.Equal(before, rack.ToDomain().Bays[0].Segments[0].Length, 6); // behind the link, its number
        }

        [Fact]
        public void TheCalculatedTramoTakesNoLength()
        {
            // A link put by hand in the document on the calculated tramo writes nothing: a length there would make the first one calculated.
            var design = Split();
            var rack = Rack(design, RackA, (Length(1).Value, X));
            var resolution = new SelectiveEffectiveDesignResolver().Resolve(rack, Register(30.0, b: true), Context);
            Assert.True(resolution.IsSuccess, resolution.Error);
            Assert.Equal(1, SelectiveMedioFrente.CalculatedIndex(resolution.Design.Bays[0].Segments));
            Assert.Equal(design.Bays[0].Segments[1].Length, resolution.Design.Bays[0].Segments[1].Length, 6);

            // The draft does not link it.
            var draft = Draft(design);
            var state = LinkedPropertyEditState.Reference(30.0, VariableId.Parse(X));
            Assert.Equal(SelectiveDraftEditor.CalculatedSegmentText, draft.AdmitLinked(new[] { Length(1) }, state, 30.0));
            Assert.Equal(SelectiveDraftEditor.CalculatedSegmentText, draft.SetLinkedSource(new[] { Length(1) }, state, 30.0).Error);
            Assert.Null(draft.SetLinkedSource(new[] { Loaded(1) }, LinkedPropertyEditState.Reference(1.0, VariableId.Parse(B)), 1.0).Error);
        }

        [Fact]
        public void ARackOfTheDrawingOpensWithWhatTheVariablesOfItsTramosSay()
        {
            var design = Split();
            var length = design.Bays[0].Segments[0].Length - 8.0;
            var open = SelectiveEditorOpen.Resolve(Rack(design, RackA, (Length(0).Value, X), (Loaded(0).Value, B)), Read(Register(length, b: false)), Context);

            Assert.True(open.IsOpen, open.Error);
            Assert.Equal(length, open.Design.Bays[0].Segments[0].Length, 6);
            Assert.False(open.Design.Bays[0].Segments[0].Loaded);
            Assert.True(open.LinkedPropertyStates[Length(0)].IsReference);
            Assert.True(open.LinkedPropertyStates[Loaded(0)].IsReference);
        }

        [Fact]
        public void TheDraftWritesTheLengthOfATramoItLinks()
        {
            var draft = Draft(Split());
            var length = draft.Front(0, 0).Segments[0].Length - 6.0;
            Assert.Null(draft.SetLinkedSource(new[] { Length(0) }, LinkedPropertyEditState.Reference(length, VariableId.Parse(X)), length).Error);
            Assert.True(draft.Recompose(), draft.LastError);
            Assert.Equal(length, draft.Front(0, 0).Segments[0].Length, 6);
            Assert.Equal(length, draft.Design.Bays[0].Segments[0].Length, 6);
            Assert.True(draft.LinkedPropertyFinalStates[Length(0)].IsReference);
        }

        [Fact]
        public void ALengthThatLeavesNoRoomForTheOthersIsRefusedByTheDraftAndByItsVariable()
        {
            var draft = Draft(Split());
            var length = draft.Front(0, 0).Segments[0].Length;
            var refused = draft.SetLinkedSource(new[] { Length(0) }, LinkedPropertyEditState.Reference(length + 300.0, VariableId.Parse(X)), length + 300.0);
            Assert.Contains("el medio frente de F1 dejaría de caber", refused.Error);
            Assert.Contains("porque los tramos se reparten el frente", refused.Error);
            Assert.False(draft.LinkedPropertyFinalStates.TryGetValue(Length(0), out var state) && state.IsReference);

            // Linked with a length that fits, and then the variable asks for one that does not: the plan of the variables refuses the same.
            var rack = Rack(Split(), RackA, (Length(0).Value, X));
            var plan = ProjectVariablesBatch.Plan(Read(Registry(length)), new[] { View(rack) },
                new ProjectVariablesBatchRequest(new[] { new ProjectVariableDraftRow(X, false, "Peralte", (length + 300.0).ToString(System.Globalization.CultureInfo.InvariantCulture)) },
                    System.Array.Empty<string>()), Context);
            Assert.True(plan.IsSuccess);
            var commit = RegistryCommit.PrepareWith(plan.Plan, Read(Registry(length)), new[] { View(rack) }, Context);
            Assert.True(commit.IsBlocked);
            Assert.Contains("F1 dejaría de caber", commit.Error);
            Assert.Contains("porque los tramos se reparten el frente", commit.Error);
        }

        // ------------------------------------------------------------------ «Aplicar tramos»

        [Fact]
        public void ApplyingTramosDoesNotChangeOrTakeAwayALinkedTramo()
        {
            var draft = Draft(Split());
            var length = draft.Front(0, 0).Segments[0].Length;
            Assert.Null(draft.SetLinkedSource(new[] { Length(0) }, LinkedPropertyEditState.Reference(length, VariableId.Parse(X)), length).Error);
            Assert.True(draft.Recompose(), draft.LastError);
            var now = Copy(draft.Front(0, 0).Segments);

            // Another length of the linked tramo, or that tramo made the calculated one, or no medio frente: refused, with the way out.
            var longer = Copy(now);
            longer[0].Length -= 4.0;
            var refusal = draft.SetSegments(0, longer).Error;
            Assert.StartsWith("No se aplicaron los tramos: Longitud de F1 · tramo 1 del fondo 1: la gobierna ", refusal);
            Assert.EndsWith("desvincúlala.", refusal);
            Assert.NotNull(draft.SetSegments(0, Copy(now), calculated: 0).Error);
            Assert.NotNull(draft.SetSegments(0, new List<SelectiveSegment>()).Error);
            Assert.Equal(length, draft.Front(0, 0).Segments[0].Length, 6);

            // What leaves the linked tramo as it is goes through: the calculated one with no largueros.
            var other = Copy(now);
            other[1].Loaded = false;
            Assert.Null(draft.SetSegments(0, other).Error);
            Assert.False(draft.Front(0, 0).Segments[1].Loaded);
        }

        [Fact]
        public void ALinkedLengthWithMoreDecimalsThanTheTableShowsIsKeptWhenAnotherTramoChanges()
        {
            // Revisión independiente del Lote 10, hallazgo 2: the table shows three decimals; 1000 mm are 39.3700787… in.
            var draft = Draft(Split());
            var exact = draft.Front(0, 0).Segments[0].Length - 0.0000787;
            Assert.Null(draft.SetLinkedSource(new[] { Length(0) }, LinkedPropertyEditState.Reference(exact, VariableId.Parse(X)), exact).Error);
            Assert.True(draft.Recompose(), draft.LastError);

            var shown = Copy(draft.Front(0, 0).Segments);
            shown[0].Length = double.Parse(shown[0].Length.ToString("0.###", System.Globalization.CultureInfo.InvariantCulture), System.Globalization.CultureInfo.InvariantCulture);
            shown[1].Loaded = false;
            Assert.Null(draft.SetSegments(0, shown).Error);
            Assert.True(draft.Recompose(), draft.LastError);
            Assert.Equal(exact, draft.Front(0, 0).Segments[0].Length, 9);
            Assert.False(draft.Front(0, 0).Segments[1].Loaded);
            Assert.True(draft.LinkedPropertyFinalStates[Length(0)].IsReference);

            // Another number, even by a decimal the table shows, is another length.
            shown[0].Length -= 0.001;
            Assert.NotNull(draft.SetSegments(0, shown).Error);
        }

        [Fact]
        public void RestoringTheLayoutTakesAwayTheMedioFrenteAndTheLinksOfItsTramos()
        {
            // Revisión independiente del Lote 10, hallazgo 1: the restore said it took the medio frente away, and «Aplicar tramos» refused.
            var draft = Draft(Split());
            var length = draft.Front(0, 0).Segments[0].Length;
            Assert.Null(draft.SetLinkedSource(new[] { Length(0) }, LinkedPropertyEditState.Reference(length, VariableId.Parse(X)), length).Error);
            Assert.True(draft.Recompose(), draft.LastError);
            Assert.Contains(SelectiveLayoutRestore.Losses(draft), loss => loss.Text == "Medio frente en F1 (2 tramos, con vínculo)");

            var result = SelectiveLayoutRestore.Apply(draft, SelectiveLayoutRestoreOptions.None with { HalfFront = true });

            Assert.Equal(1, result.Total);
            Assert.False(draft.Front(0, 0).IsSplit);
            Assert.False(draft.LinkedPropertyFinalStates.TryGetValue(Length(0), out var state) && (state.IsReference || state.IsExpression));
            Assert.Empty(SelectiveLayoutRestore.Losses(draft));
        }

        [Fact]
        public void ApplyingTramosDoesNotChangeALinkedCarga()
        {
            var draft = Draft(Split());
            Assert.Null(draft.SetLinkedSource(new[] { Loaded(1) }, LinkedPropertyEditState.Reference(1.0, VariableId.Parse(B)), 1.0).Error);
            var now = Copy(draft.Front(0, 0).Segments);
            now[1].Loaded = false;
            Assert.StartsWith("No se aplicaron los tramos: ", draft.SetSegments(0, now).Error);

            // Its length is not what it governs.
            var length = Copy(draft.Front(0, 0).Segments);
            length[0].Length -= 4.0;
            Assert.Null(draft.SetSegments(0, length).Error);
        }

        // ------------------------------------------------------------------ the tramo leaves

        [Fact]
        public void ATramoThatLeavesWithItsFrontTakesItsLink()
        {
            // The split front is the last one, and a variable of number leaves the fondo with one front fewer: its tramos leave with it.
            var draft = Draft(Split());
            Assert.Null(draft.SetFrontCount(2).Error);
            Assert.True(draft.Recompose(), draft.LastError);
            var design = draft.Design;
            design.Bays[1].Segments.Clear();
            foreach (var segment in design.Bays[0].Segments) design.Bays[1].Segments.Add(new SelectiveSegment { Length = segment.Length, Loaded = segment.Loaded });
            design.Bays[0].Segments.Clear();
            var rack = Rack(design, RackA, (Loaded(0, front: 1).Value, B), ("selective.fondo.fronts@1", H));
            var registry = G9ContractTestSupport.Registry(G9ContractTestSupport.Literal(X, "TRAMO", 30.0),
                G9ContractTestSupport.Literal(B, "CARGA", 1.0).Replace("\"Type\":\"Length\"", "\"Type\":\"Boolean\""),
                LinkedNumberTests.NumberJson(H, "N", 1));

            var resolution = new SelectiveEffectiveDesignResolver().Resolve(rack, registry, Context);
            Assert.True(resolution.IsSuccess, resolution.Error);
            Assert.Single(resolution.Design.Bays);
            var next = SelectiveStructureCounts.Follow(rack, resolution.Design, Context);
            Assert.Equal(new[] { "selective.fondo.fronts@1" }, next.PropertyValues.Keys);
        }
    }
}
