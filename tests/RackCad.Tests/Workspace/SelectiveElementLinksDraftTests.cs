#nullable enable
using System;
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

namespace RackCad.Tests;

// I-74 Lote 04 (ADR-0056): each fondo, gap, front, cell and post has its own link. The battery by catalogue (LinkedPropertyContractTests) takes
// every one of these measures through every route; here, what only they have: the place in the identity, several elements written at once, the
// elements that come and go, and the gestures that write round a link.
public class SelectiveElementLinksDraftTests
{
    private static readonly VariableId VarX = VariableId.Parse(X);
    private static readonly VariableId VarY = VariableId.Parse(Y);

    private static readonly PropertyId Front = SelectiveElementMeasures.PalletFront;

    private static SelectiveDraftEditor New(int fondos = 1, int fronts = 2)
    {
        var draft = SelectiveDraftEditor.CreateNew(LinkedPropertyContractCases.Catalog);
        draft.SetFondoCount(fondos);
        draft.SetFrontCount(fronts);
        Assert.True(draft.Recompose(), draft.LastError);
        return draft;
    }

    private static PropertyId At(PropertyId measure, int a, int b = 0, int c = 0)
        => new SelectivePlace(KindOf(Row(measure)), a - 1, b - 1, c - 1).Of(measure);

    // The kind of element of a row of an element (of a place or of a family, I-74 Lote 09).
    private static SelectivePlaceKind KindOf(SelectiveLinkedPropertyDescriptor row)
        => row.ElementKind ?? throw new InvalidOperationException(row.PropertyId + " no es de un elemento");

    private static SelectiveLinkedPropertyDescriptor Row(PropertyId measure)
        => SelectiveLinkedProperties.All.OfElements().Single(row => row.PropertyId == measure);

    private static LinkedPropertyEditState To(VariableId variable) => LinkedPropertyEditState.Reference(1.0, variable);

    private static void Link(SelectiveDraftEditor draft, double value, params PropertyId[] elements)
        => Assert.Null(draft.SetLinkedSource(elements, To(VarX), value).Error);

    private static SelectiveMatrixPosition[] Cells(params (int Front, int Level)[] at)
        => at.Select(one => new SelectiveMatrixPosition(one.Front - 1, one.Level - 1)).ToArray();

    private static IEnumerable<PropertyId> Linked(SelectiveDraftEditor draft)
        => draft.LinkedPropertyFinalStates.Where(pair => pair.Value.Source.Kind != LinkedPropertySourceKind.Literal && !pair.Value.IsAbsent).Select(pair => pair.Key);

    // What is written in the drawing: the plan of the door and the reconciliation of the command.
    private static SelectivePalletDesignDocument Written(SelectiveDraftEditor draft, double x)
    {
        var photo = draft.SnapshotForWrite();
        var authored = SelectivePalletDesignDocument.From(SelectiveDraftEditor.CreateNew(LinkedPropertyContractCases.Catalog).Design, RackA, null);
        var done = LinkedPropertyReconciler.Reconcile(authored, photo.Design, photo.LinkedPropertyFinalStates, Read(Registry(x)), RackA, null,
            SelectiveLinkedContext.Of(LinkedPropertyContractCases.Catalog));
        Assert.True(done.IsSuccess, done.Error);
        return done.Authored;
    }

    // ------------------------------------------------------------------ the place in the identity

    [Theory]
    [InlineData("selective.cell.palletFront@1.2.3", true)]
    [InlineData("selective.cell.palletFront@12.10.9999", true)]
    [InlineData("selective.front.headerHeight@1.2", true)]
    [InlineData("selective.post.peralte@4", true)]
    [InlineData("selective.cell.palletFront", false)]           // the measure of no element
    [InlineData("selective.cell.palletFront@", false)]
    [InlineData("selective.cell.palletFront@1.2", false)]       // a coordinate less
    [InlineData("selective.cell.palletFront@1.2.3.4", false)]   // and one more
    [InlineData("selective.cell.palletFront@0.2.3", false)]
    [InlineData("selective.cell.palletFront@-1.2.3", false)]
    [InlineData("selective.cell.palletFront@+1.2.3", false)]
    [InlineData("selective.cell.palletFront@01.2.3", false)]
    [InlineData("selective.cell.palletFront@1.2.3@1", false)]
    [InlineData("selective.cell.palletFront@1..3", false)]
    [InlineData("selective.cell.palletFront@a.2.3", false)]
    [InlineData("selective.cell.palletfront@1.2.3", false)]
    [InlineData("selective.post.peralte@10000", false)]
    [InlineData("selective.verticalClearance@1", false)]        // a measure of the rack has no place
    [InlineData("selective.safety.topeSaque@1", false)]
    public void OnlyTheCanonicalPlaceIsAProperty(string token, bool known)
    {
        Assert.True(PropertyId.TryParse(token, out var property));
        Assert.Equal(known, SelectiveLinkedProperties.IsKnown(property));
        if (!known) return;

        Assert.True(SelectiveLinkedProperties.All.TryGetDescriptor(property, out var row));
        Assert.Equal(property, row.PropertyId);
        Assert.Equal(token, row.Place!.Value.Of(SelectivePlace.BaseOf(property)).Value);
    }

    // A rack of the drawing with a link to an element it does not have is not opened: nothing says what that link governs.
    [Theory]
    [InlineData("selective.cell.palletFront@1.2.9", "el rack no tiene F2 · N9 del fondo 1")]
    [InlineData("selective.fondo.separator@1", "el rack no tiene separación entre los fondos 1 y 2")]
    [InlineData("selective.post.peralte@4", "el rack no tiene P4")]
    public void ALinkToAnElementTheRackDoesNotHaveDoesNotOpen(string token, string says)
    {
        var drawn = Rack(New().Design, RackA, (token, X));

        var read = RackDoorRules.AnswerForSelectiveOpen(1, RackA, RackEmbedDocument.KindSelective, new SelectivePalletDesignStore().Serialize(drawn),
            Read(Registry(50.0)), SelectiveLinkedContext.Of(LinkedPropertyContractCases.Catalog));

        Assert.False(read.Opens);
        Assert.Contains(says, read.Reason);
    }

    // ------------------------------------------------------------------ every measure, in every element

    // The draft holds each measure in one place of its own table: a row of the catalogue with no entry there would be linkable nowhere.
    [Fact]
    public void TheDraftHoldsEveryMeasureInEveryElementAndWritesOnlyThatOne()
    {
        foreach (var row in SelectiveLinkedProperties.All.OfElements())
        {
            // I-74 Lote 12: a back larguero holds only with the front one of its cell, not any option of the list; its cases are in
            // LinkedBackBeamTests.
            // I-74 Lote 13: nor a peralte, which only takes the peraltes of its larguero; its cases are in LinkedBeamPeralteTests.
            if (row.PropertyId == SelectiveChoiceProperties.BackBeam || row.PropertyId == SelectiveElementMeasures.BeamPeralte) continue;
            var draft = New(fondos: 3, fronts: 3);
            if (row.Target is SelectiveLinkedTarget.FamilyPlace family) // I-74 Lote 09 (ADR-0062): its boxes are there with their family
            {
                var piece = SelectiveSafetyFamilies.VariantsOfType(draft.Catalog.SafetyElements, family.Type).First().Id;
                draft.ReplaceSafety(draft.CopySafety().Append(RackCadSafetyEdit.Fresh(family.Type, piece, RackCadSafetySystem.Selective, draft.Design.Bays.Count + 1)));
                Assert.True(draft.Recompose(), draft.LastError);
            }

            if (KindOf(row) == SelectivePlaceKind.Segment) // I-74 Lote 10: its tramos are there when the fronts are split, here in three
            {
                for (var front = 0; front < 3; front++)
                {
                    var tramos = new[] { new SelectiveSegment { Length = 20.0 }, new SelectiveSegment { Length = 20.0 }, new SelectiveSegment() };
                    Assert.Null(draft.WithinScope(null, () => draft.SetSegments(front, tramos)).Error);
                }

                Assert.True(draft.Recompose(), draft.LastError);
            }

            // The length of the calculated tramo is not written: it is what is left of its front.
            var places = SelectivePlaces.All(draft.Design, KindOf(row))
                .Where(place => row.PropertyId != SelectiveElementMeasures.SegmentLength || place.C != 2)
                // I-74 Lote 18: the levels of the desviador are the ones its table shows; the design only bounds them.
                .Where(place => place.Kind != SelectivePlaceKind.PostLevel || place.B < draft.DesviadorLevelsPerPost()[place.A]).ToList();
            var elements = draft.ElementsOf(row.PropertyId, places);
            Assert.True(places.Count == elements.Count && places.Count > 1, row.PropertyId + " no está en el borrador");

            // Each element with a value of its own, then one more of them: the others keep theirs, in the draft and in the design.
            // A yes/no (I-74 Lote 06) holds Sí or No: they alternate, and the last one turns to the other.
            // A choice (Lote 07) holds an option of its list: they take the options in turn, and the last one turns to another.
            var yesNo = row.Domain == LinkedPropertyDomain.YesNo;
            // I-74 Lote 18: and a side field, the options it takes.
            var options = SelectiveChoiceOffers.Options(row.VariableType, draft.Catalog).Select(option => ChoiceCodes.Of(option.Text))
                .Where(code => row.Refuses?.Invoke(null!, 3, code) == null).ToList();
            var choice = row.Domain == LinkedPropertyDomain.Choice;
            Assert.True(!choice || options.Count > 1, row.PropertyId + " necesita dos opciones");
            var values = elements.Select((element, index) => (element, Value: yesNo ? index % 2 : choice ? options[index % options.Count] : 20.0 + index))
                .ToDictionary(pair => pair.element, pair => pair.Value);
            foreach (var (element, value) in values) Assert.Null(draft.SetLinkedSource(element, LinkedPropertyEditState.Literal(value), value).Error);
            var last = yesNo ? 1.0 - values[elements[^1]] : choice ? options.First(code => code != values[elements[^1]])
                : row.PropertyId == SelectiveElementMeasures.SegmentLength ? 15.0 : 99.0; // a tramo of 99 in would not fit its front
            values[elements[^1]] = last;
            Link(draft, last, elements[^1]);

            foreach (var (element, value) in values)
            {
                Assert.Equal(value, draft.EffectiveOf(element));
                Assert.True(SelectiveLinkedProperties.All.TryGetDescriptor(element, out var placed));
                Assert.Equal(value, SelectiveLinkedValues.Value(placed, draft.Design, draft.LinkedContext));
            }

            Assert.Equal(new[] { elements[^1] }, Linked(draft));
        }
    }

    // ------------------------------------------------------------------ several at once

    [Fact]
    public void LinkingSeveralCellsGivesEachOneItsLinkOverItsOwnNumber()
    {
        var draft = New();
        Assert.Null(draft.SetPalletFront(Cells((1, 1)), 46.0).Error);
        Assert.Null(draft.SetPalletFront(Cells((2, 3)), 50.0).Error);
        Assert.True(draft.Recompose(), draft.LastError);
        var cells = new[] { At(Front, 1, 1, 1), At(Front, 1, 2, 3) };
        Assert.Same(LinkedPropertyEditState.Varied, draft.StateOf(cells));

        Link(draft, 60.0, cells);

        Assert.Equal(new[] { 60.0, 60.0 }, cells.Select(cell => draft.EffectiveOf(cell)!.Value));
        Assert.True(draft.StateOf(cells).IsReference);
        var document = Written(draft, 60.0);
        Assert.Equal(cells.Select(cell => cell.Value), document.PropertyValues.Keys.OrderBy(token => token, StringComparer.Ordinal));
        Assert.Equal((46.0, 50.0), (document.Bays[0].Levels[0].Frente, document.Bays[1].Levels[2].Frente)); // each one its own, behind the link

        // «Desvincular» leaves each one with the value it shows.
        Assert.Null(draft.SetLinkedSource(cells, LinkedPropertyEditState.Literal(60.0), 60.0).Error);
        Assert.Empty(Linked(draft));
        Assert.Equal(new[] { 60.0, 60.0 }, cells.Select(cell => draft.EffectiveOf(cell)!.Value));
    }

    [Fact]
    public void ElementsThatAreNotGovernedAlikeSayItAndUnlinkEachWithItsValue()
    {
        var draft = New();
        var a = At(Front, 1, 1, 1);
        var b = At(Front, 1, 1, 2);
        var c = At(Front, 1, 2, 1);
        Link(draft, 60.0, a);
        Assert.Null(draft.SetLinkedSource(b, To(VarY), 55.0).Error);
        var own = draft.EffectiveOf(c)!.Value;

        Assert.Same(LinkedPropertyEditState.VariedLinked, draft.StateOf(new[] { a, b }));
        Assert.Same(LinkedPropertyEditState.VariedLinked, draft.StateOf(new[] { a, c }));
        Assert.Same(LinkedPropertyEditState.Absent, draft.StateOf(Array.Empty<PropertyId>()));
        Assert.Equal(LinkedPropertyEditState.Literal(own), draft.StateOf(new[] { c, At(Front, 1, 2, 2) }));

        Assert.Null(draft.Unlink(new[] { a, b, c }).Error);

        Assert.Empty(Linked(draft));
        Assert.Equal((60.0, 55.0, own), (draft.EffectiveOf(a), draft.EffectiveOf(b), draft.EffectiveOf(c)));
    }

    [Fact]
    public void SeveralElementsAreWrittenAllOrNone()
    {
        var draft = New();
        var cells = new[] { At(Front, 1, 1, 1), At(Front, 1, 2, 1) };
        var design = draft.Design;

        Assert.Equal("Ancho de tarima de F1 · N1 del fondo 1: " + LinkedPropertyDomains.Requirement(LinkedPropertyDomain.Positive), draft.SetLinkedSource(cells, To(VarX), 0.0).Error);

        // F1 is split with nothing to spare: a shorter larguero in both fronts is refused in both, and F2 alone takes it.
        var split = new SelectiveDraftEditor(LinkedPropertyContractCases.Catalog);
        Assert.True(split.LoadFrom(SplitDesign(LinkedPropertyContractCases.Catalog), null, null), split.LastError);
        var lengths = Enumerable.Range(1, split.LevelCount(0, 0)).SelectMany(level => new[] { At(SelectiveElementMeasures.BeamLength, 1, 1, level), At(SelectiveElementMeasures.BeamLength, 1, 2, level) }).ToArray();
        var before = split.Design;
        var refused = split.SetLinkedSource(lengths, To(VarX), 80.0);
        Assert.Contains("el medio frente de F1 dejaría de caber", refused.Error);
        Assert.Same(before, split.Design);
        Assert.Empty(Linked(split));
        Link(split, 80.0, lengths.Where(element => element.Value.Contains("@1.2.")).ToArray());

        Assert.Same(design, draft.Design);
        Assert.Empty(Linked(draft));
    }

    // ------------------------------------------------------------------ empty is automatic

    [Fact]
    public void AnOptionalMeasureGoesBackToAutomaticByHandAndNoLinkGivesZero()
    {
        var draft = New();
        var clear = At(SelectiveElementMeasures.Clear, 1, 1, 2);
        Assert.Equal(0.0, draft.EffectiveOf(clear)); // automatic

        Link(draft, 80.0, clear);
        Assert.Equal(80.0, draft.Cell(0, 0, 1)!.Clear);
        Assert.NotNull(draft.SetLinkedSource(clear, To(VarY), 0.0).Error);
        Assert.Equal(80.0, draft.EffectiveOf(clear));

        Assert.Null(draft.SetLinkedSource(clear, LinkedPropertyEditState.Literal(0.0), 0.0).Error);
        Assert.Null(draft.Cell(0, 0, 1)!.Clear);
        Assert.Null(draft.Design!.Bays[0].Levels[1].ClearOverride);
        Assert.Empty(Linked(draft));

        // Linked over «automatic»: unlinked in the drawing it would go back to it, and the document says so.
        Link(draft, 80.0, clear);
        Assert.Null(Written(draft, 80.0).Bays[0].Levels[1].ClearOverride);
    }

    [Fact]
    public void TheOwnPeralteWrittenAsTheOneOfTheRackIsTheOneOfTheRack()
    {
        var draft = New();
        var own = At(SelectiveElementMeasures.OwnPostPeralte, 2);
        Link(draft, 4.0, own);
        Assert.Equal(4.0, draft.PostPeralteOverride(1));

        Assert.Null(draft.SetLinkedSource(own, LinkedPropertyEditState.Literal(draft.PostPeralte), draft.PostPeralte).Error);

        Assert.Null(draft.PostPeralteOverride(1));
        Assert.Empty(Linked(draft));
    }

    // ------------------------------------------------------------------ elements that come and go

    [Theory]
    [InlineData("selective.cell.palletFront@2.2.3", "niveles")]
    [InlineData("selective.cell.clear@2.2.3", "niveles")]
    [InlineData("selective.cell.palletFront@2.2.3", "frentes")]
    [InlineData("selective.front.headerHeight@2.2", "frentes")]
    [InlineData("selective.post.peralte@3", "frentes")]
    [InlineData("selective.cell.palletFront@2.2.3", "fondos")]
    [InlineData("selective.front.floorBeamRise@2.2", "fondos")]
    [InlineData("selective.fondo.palletDepth@2", "fondos")]
    [InlineData("selective.fondo.cabeceraDepth@2", "fondos")]
    [InlineData("selective.fondo.separator@1", "fondos")]
    public void TheLinkLeavesWithItsElementAndTheOneThatComesBackHasANumber(string token, string gone)
    {
        var draft = New(fondos: 2);
        var element = PropertyId.Parse(token);
        Link(draft, 60.0, element);
        Assert.Equal(new[] { element }, Linked(draft));

        Resize(draft, gone, 1);
        Assert.True(draft.Recompose(), draft.LastError);
        Assert.Null(draft.EffectiveOf(element));
        Assert.Empty(Linked(draft));

        Resize(draft, gone, gone == "niveles" ? 4 : 2);
        Assert.True(draft.Recompose(), draft.LastError);
        Assert.NotNull(draft.EffectiveOf(element));
        Assert.Empty(Linked(draft));
    }

    // The same, with the two changes before the recomposition: the link of the post that left is not the one of the post that came.
    [Theory]
    [InlineData("selective.cell.palletFront@2.2.3", "niveles")]
    [InlineData("selective.post.peralte@3", "frentes")]
    [InlineData("selective.fondo.separator@1", "fondos")]
    public void AnElementThatLeavesAndComesBackInOneGestureHasANumber(string token, string gone)
    {
        var draft = New(fondos: 2);
        Link(draft, 60.0, PropertyId.Parse(token));

        Resize(draft, gone, 1);
        Resize(draft, gone, gone == "niveles" ? 4 : 2);

        Assert.True(draft.Recompose(), draft.LastError);
        Assert.Empty(Linked(draft));
    }

    private static void Resize(SelectiveDraftEditor draft, string what, int count)
    {
        var edit = what switch
        {
            "niveles" => draft.SetLevelCount(new[] { 0, 1 }, count),
            "frentes" => draft.SetFrontCount(count),
            _ => draft.SetFondoCount(count),
        };
        Assert.Null(edit.Error);
    }

    // CD-L03-04: a new front takes the measures of the last one as numbers, and a new fondo those of the first.
    [Fact]
    public void ANewElementTakesTheNumberOfItsNeighbourAndNotItsLink()
    {
        var draft = New(fondos: 2);
        var linked = new[] { At(Front, 1, 2, 1), At(Front, 2, 2, 1), At(SelectiveElementMeasures.PalletDepth, 1) };
        Link(draft, 60.0, linked);

        Assert.Null(draft.SetFrontCount(3).Error);
        Assert.Null(draft.SetFondoCount(3).Error);
        Assert.True(draft.Recompose(), draft.LastError);

        Assert.Equal(60.0, draft.EffectiveOf(At(Front, 1, 3, 1)));
        Assert.Equal(60.0, draft.EffectiveOf(At(SelectiveElementMeasures.PalletDepth, 3)));
        Assert.Equal(60.0, draft.EffectiveOf(At(Front, 3, 2, 1)));
        Assert.Equal(linked.OrderBy(one => one.Value, StringComparer.Ordinal), Linked(draft).OrderBy(one => one.Value, StringComparer.Ordinal));
    }

    // ------------------------------------------------------------------ the writes that go round a link

    [Fact]
    public void AWriteThatGoesRoundALinkIsNotComposedAndSaysWhatGovernsIt()
    {
        var draft = New();
        var cell = At(Front, 1, 1, 1);
        Link(draft, 60.0, cell);
        var design = draft.Design;

        draft.SetPalletFront(Cells((1, 1), (1, 2)), 48.0);

        Assert.False(draft.Recompose());
        Assert.Equal("Ancho de tarima de F1 · N1 del fondo 1: lo gobierna una variable de proyecto. Para cambiarlo, escribe un número en su campo o desvincúlalo.",
            draft.LastError);
        Assert.Same(design, draft.Design);
        Assert.True(draft.RestoreLastValid());
        Assert.Equal(60.0, draft.EffectiveOf(cell));
        Assert.Equal(new[] { cell }, Linked(draft));

        // The same number changes nothing, and the link stays.
        draft.SetPalletFront(Cells((1, 1)), 60.0);
        Assert.True(draft.Recompose(), draft.LastError);
        Assert.Equal(new[] { cell }, Linked(draft));
    }

    [Fact]
    public void ApplyToEveryPostTakesTheLinksOfTheOwnPeraltesWithThem()
    {
        var draft = New();
        Link(draft, 4.0, At(SelectiveElementMeasures.OwnPostPeralte, 2), At(Front, 1, 1, 1));

        Assert.Null(draft.SetPostPeralte(0, 5.0).Error);
        Assert.True(draft.Recompose(), draft.LastError);
        var done = draft.SetPeralteForAllPosts(3.5);

        Assert.False(done.Refused, done.Edit?.Error);
        Assert.Contains("se quitaron 2 peraltes propios (P1: 5 in, P2: 4 in con vínculo)", done.NoticeFor(newRack: false));
        Assert.True(draft.Recompose(), draft.LastError);
        Assert.Null(draft.PostPeralteOverride(1));
        Assert.Equal(new[] { At(Front, 1, 1, 1) }, Linked(draft));
    }

    // The cabecera of a post whose linked peralte is the one of the rack: it is applied and copied, and the link stays; a peralte that is not
    // the one of the link is refused, and nothing is applied.
    [Theory]
    [InlineData(3.0)]
    [InlineData(4.0)]
    public void TheCabeceraOfAPostWithALinkedPeralteIsAppliedAndCopied(double linked)
    {
        var own = At(SelectiveElementMeasures.OwnPostPeralte, 2);
        var draft = New();
        Assert.Equal(3.0, draft.PostPeralte);
        Link(draft, linked, own);
        RackCad.Domain.RackFrames.RackFrameConfiguration Cabecera(int post)
        {
            var copy = draft.CabeceraSeed(0, post);
            copy.Height += 12.0;
            return copy;
        }

        var here = Cabecera(1);
        Assert.Equal(linked, here.PostPeralte);
        Assert.Null(draft.WriteCabecera(0, 1, here, null, force: true).Edit.Error);
        Assert.True(draft.Recompose(), draft.LastError);
        Assert.Equal((linked, true), (draft.PostPeralteOverride(1), draft.HasCustomCabecera(0, 1)));

        Assert.Null(draft.WriteCabecera(0, 0, Cabecera(0), draft.CabeceraCopyTargets(0, 0), force: true).Edit.Error);
        Assert.True(draft.Recompose(), draft.LastError);
        Assert.Equal(linked, draft.PostPeralteOverride(1));
        Assert.Equal(new[] { own }, Linked(draft));

        var another = Cabecera(1);
        another.PostPeralte = 5.0;
        draft.WriteCabecera(0, 1, another, null, force: true);
        Assert.False(draft.Recompose());
        Assert.Contains("Peralte propio de P2: lo gobierna", draft.LastError);
    }

    // The refusal names the empty field as what it is.
    [Fact]
    public void AnEmptyFieldThatLeavesAHalfFrontWithNoRoomIsNotNamedAsAZero()
    {
        var text = SelectiveSplitFitGuard.DraftRefusal(new[] { new SelectiveFitChange(At(SelectiveElementMeasures.OwnPostPeralte, 2), 0.0) },
            new[] { new SelectiveSplitKey(0, 0) }, NotFitting());
        Assert.StartsWith("No se aplicó el peralte propio de P2 vacío (automático): el medio frente de F1", text);
        Assert.StartsWith("No se aplicó la holgura horizontal de 0 in: ", SelectiveSplitFitGuard.DraftRefusal(
            new[] { new SelectiveFitChange(ProjectPropertyIds.SelectivePalletTolerance, 0.0) }, new[] { new SelectiveSplitKey(0, 0) }, NotFitting()));
    }

    private static SelectiveSplitFitMap NotFitting()
    {
        var draft = new SelectiveDraftEditor(LinkedPropertyContractCases.Catalog);
        Assert.True(draft.LoadFrom(SplitDesign(LinkedPropertyContractCases.Catalog), null, null), draft.LastError);
        return SelectiveSplitFitGuard.Fit(draft.System, LinkedPropertyContractCases.Catalog);
    }

    [Fact]
    public void RestoringTheLayoutSaysWhichMeasuresWereLinkedAndTakesTheirLinks()
    {
        var draft = New();
        var clear = At(SelectiveElementMeasures.Clear, 1, 1, 2);
        var height = At(SelectiveElementMeasures.HeaderHeight, 1, 2);
        Link(draft, 80.0, clear);
        Link(draft, 300.0, height);
        Link(draft, 4.0, At(SelectiveElementMeasures.OwnPostPeralte, 1));
        Link(draft, 60.0, At(Front, 1, 1, 1)); // not a personalisation: it stays
        Assert.Null(draft.SetClearOverride(Cells((2, 2)), 90.0).Error);
        Assert.True(draft.Recompose(), draft.LastError);

        Assert.Equal(new[]
        {
            "Claro manual en F1 · N2 (80 in, con vínculo)", "Altura manual de cabecera en F2 (300 in, con vínculo)", "Claro manual en F2 · N2 (90 in)",
            "Peralte propio en P1 (4 in, con vínculo)",
        }, SelectiveLayoutRestore.Losses(draft).Select(loss => loss.Text));

        SelectiveLayoutRestore.Apply(draft, SelectiveLayoutRestoreOptions.All);

        Assert.True(draft.Recompose(), draft.LastError);
        Assert.Empty(SelectiveLayoutRestore.Losses(draft));
        Assert.Equal(new[] { At(Front, 1, 1, 1) }, Linked(draft));
    }

    // ------------------------------------------------------------------ the rules of a number, by a link

    [Theory]
    [InlineData("selective.post.peralte@1", 4.0, "porque cada poste intermedio ocupa más con más peralte")]
    [InlineData("selective.cell.beamLength@1.1.1", 80.0, "porque los tramos se reparten el largo del larguero")]
    public void AnElementThatLeavesAHalfFrontWithNoRoomIsRefusedByTheDraftAndByItsVariable(string token, double value, string because)
    {
        var element = PropertyId.Parse(token);
        var draft = new SelectiveDraftEditor(LinkedPropertyContractCases.Catalog);
        Assert.True(draft.LoadFrom(SplitDesign(LinkedPropertyContractCases.Catalog), null, null), draft.LastError);
        var levels = Enumerable.Range(1, draft.LevelCount(0, 0)).Select(level => At(SelectiveElementMeasures.BeamLength, 1, 1, level)).ToArray();
        var elements = element.Value.Contains("beamLength") ? levels : new[] { element };

        var refused = draft.SetLinkedSource(elements, To(VarX), value);

        Assert.Contains("el medio frente de F1 dejaría de caber", refused.Error);
        Assert.Contains(because, refused.Error);
        Assert.Empty(Linked(draft));

        // Linked with a value that fits, and then the variable changes: the plan of the variables refuses the same.
        var fits = element.Value.Contains("beamLength") ? 130.0 : 3.1;
        Link(draft, fits, elements);
        var drawn = Written(draft, fits);
        var plan = ProjectVariablesBatch.Plan(Read(Registry(fits)), new[] { View(drawn) },
            new ProjectVariablesBatchRequest(new[] { new ProjectVariableDraftRow(X, false, "Peralte", value.ToString(System.Globalization.CultureInfo.InvariantCulture)) }, Array.Empty<string>()),
            SelectiveLinkedContext.Of(LinkedPropertyContractCases.Catalog));
        Assert.True(plan.IsSuccess);
        var commit = RegistryCommit.PrepareWith(plan.Plan, Read(Registry(fits)), new[] { View(drawn) }, SelectiveLinkedContext.Of(LinkedPropertyContractCases.Catalog));
        Assert.True(commit.IsBlocked);
        Assert.Contains("F1 dejaría de caber", commit.Error);
    }
}
