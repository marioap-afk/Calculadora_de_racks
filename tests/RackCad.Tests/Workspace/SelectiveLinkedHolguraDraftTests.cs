#nullable enable
using System;
using System.Collections.Generic;
using System.Linq;
using RackCad.Application.Catalogs;
using RackCad.Application.Expressions;
using RackCad.Application.Persistence;
using RackCad.Application.ProjectVariables;
using RackCad.Application.Systems.Selective;
using RackCad.Application.VentanaRackCad;
using RackCad.Domain.RackFrames;
using RackCad.Domain.Systems.Selective;
using Xunit;

namespace RackCad.Tests;

// I-74 Lote 02 (Proposal V3 §§2, 4.1): the draft of a Selectivo of the RackCad window with the two holguras bindable, as the post peralte of
// the Lote 01. A literal or a source of a holgura committed in the draft reaches the document (P-L02-08); the admission of a confirmation is
// the domain of the descriptor, the formed-only rule for the peralte and the guard of the «medios frentes» for the properties of Inputs
// (P-L02-11); SetLinkedSource is atomic for each property and touches no other one (P-L02-12).
public class SelectiveLinkedHolguraDraftTests
{
    private const string RackId = "GUID-SEL-L02-WPD";
    private const string Name = "Selectivo A";
    private const string VarX = "3d6b9f2e-8a41-4c57-b0e3-1f9a7c5d2e84";
    private const string VarY = "a7c2e9f1-4b68-4d3a-9e05-6f1b8d3c2a97";
    private const string VarZ = "5e8a1c3f-7b92-4d06-8f4e-2a9c6b1d3e75";
    private const string Governed = "La gobierna una variable de proyecto: en esta ventana es de solo lectura.";
    private const string GovernedByFormula = "La gobierna una fórmula del dibujo: en esta ventana es de solo lectura.";

    private static readonly PropertyId Clearance = ProjectPropertyIds.SelectiveVerticalClearance;
    private static readonly PropertyId Tolerance = ProjectPropertyIds.SelectivePalletTolerance;
    private static readonly PropertyId Peralte = ProjectPropertyIds.SelectivePostPeralte;
    private static readonly SelectivePalletDesignStore Store = new SelectivePalletDesignStore();

    private static RackCatalog Catalog => JsonRackCatalogProvider.FromBaseDirectory().Load();

    private static PropertyId Property(string key) => key switch
    {
        "tolerance" => Tolerance,
        "clearance" => Clearance,
        "peralte" => Peralte,
        _ => throw new ArgumentOutOfRangeException(nameof(key), key, "Una propiedad que esta prueba no conoce."),
    };

    private static SelectiveLinkedPropertyDescriptor Descriptor(PropertyId property)
    {
        Assert.True(SelectiveLinkedProperties.All.TryGetDescriptor(property, out var descriptor));
        return descriptor;
    }

    // The value of a property in a design and in an authored document, by its descriptor.
    private static double Of(SelectivePalletDesign design, PropertyId property) => Descriptor(property).ReadEffective(design);

    private static double AuthoredOf(SelectivePalletDesignDocument document, PropertyId property) => Descriptor(property).ReadAuthored(document);

    private static SelectivePalletDesign Copy(SelectivePalletDesign design)
        => Store.Deserialize(Store.Serialize(SelectivePalletDesignDocument.From(design, null, null)))!.ToDomain();

    private static string Json(SelectivePalletDesign? design) => Store.Serialize(SelectivePalletDesignDocument.From(design!, null, null));

    // The design of a new formed Selectivo (peralte 3 in, horizontal holgura 4 in, vertical holgura 6 in), as the window creates it.
    private static SelectivePalletDesign NewDesign()
    {
        var created = SelectiveDraftEditor.CreateNew(Catalog);
        Assert.True(created.Design != null, created.LastError);
        Assert.Equal((3.0, 4.0, 6.0), (created.Design!.PostPeralte, created.Design.PalletTolerance, created.Design.VerticalClearance));
        return Copy(created.Design);
    }

    // A new Selectivo with the horizontal holgura at «tolerance» and F1 split in two tramos that leave «rest» in for the last one; formed, or
    // structural with the first structural post of the catalogue.
    private static SelectivePalletDesign SplitDesign(double rest, double tolerance = 2.0, bool structural = false)
    {
        var draft = SelectiveDraftEditor.CreateNew(Catalog);
        if (structural)
        {
            var post = RackHeaderPosts.Select(draft.Catalog, FrameConstruction.StructuralBolted, null, draft.PostPeralte);
            Assert.NotNull(post);
            Assert.False(draft.ChangeHeaderType(FrameConstruction.StructuralBolted, post, null, out _).Refused);
        }

        draft.PalletTolerance = tolerance;
        Assert.True(draft.Recompose(), draft.LastError);
        var probe = SelectiveSegmentFit.Of(draft.System!, draft.Catalog, new[] { 0 }, 0, new[] { 10.0 }, 2);
        Assert.False(draft.SetSegments(0, new[] { new SelectiveSegment { Length = probe.Width - probe.PostOverhead - rest, Loaded = true }, new SelectiveSegment { Loaded = true } }).Refused);
        Assert.True(draft.Recompose(), draft.LastError);
        Assert.Equal(rest, FitOfF1(draft).Remainder, 6);
        Assert.Equal(structural ? FrameConstruction.StructuralBolted : FrameConstruction.Formed, draft.Design!.HeaderConstruction);
        return Copy(draft.Design!);
    }

    private static SelectiveSegmentFitResult FitOfF1(SelectiveDraftEditor draft)
    {
        var segments = draft.Front(0, 0)!.Segments;
        return SelectiveSegmentFit.Of(draft.System!, draft.Catalog, new[] { 0 }, 0, segments.Take(segments.Count - 1).Select(s => s.Length).ToList(), segments.Count);
    }

    // Whether F1 of «design» fits with the horizontal holgura at «tolerance» and, when given, the peralte of the rack at «peralte» (the
    // resolver over a copy).
    private static bool F1FitsAt(SelectivePalletDesign design, double tolerance, double? peralte = null)
    {
        var copy = Copy(design);
        copy.PalletTolerance = tolerance;
        if (peralte is double value) Descriptor(Peralte).WriteEffective(copy, value);
        return SelectiveSplitFitGuard.Fit(new SelectiveGeometryResolver().Resolve(copy, Catalog), Catalog).Entries.Single().Fits;
    }

    // A draft loaded with the states the door hands it, as the window loads a rack of the drawing; the names are for display only.
    private static SelectiveDraftEditor Load(SelectivePalletDesign design, IReadOnlyDictionary<PropertyId, LinkedPropertyEditState>? states = null,
        IReadOnlyDictionary<PropertyId, string>? names = null)
    {
        var draft = new SelectiveDraftEditor(Catalog);
        Assert.True(draft.LoadFrom(design, states, Name, names), draft.LastError);
        return draft;
    }

    // A draft whose «property» the variable X governs, with the value the design has (its frozen literal and its effective), named.
    private static SelectiveDraftEditor Linked(SelectivePalletDesign design, PropertyId property, string? variableName = "Holgura general")
    {
        var states = new Dictionary<PropertyId, LinkedPropertyEditState> { [property] = Reference(Of(design, property), VarX) };
        var names = variableName == null ? null : new Dictionary<PropertyId, string> { [property] = variableName };
        var draft = Load(design, states, names);
        Assert.True(draft.IsLinked(property));
        return draft;
    }

    private static LinkedPropertyEditState Reference(double frozen, string id) => LinkedPropertyEditState.Reference(frozen, VariableId.Parse(id));

    private static LinkedPropertyEditState Formula(double frozen)
        => LinkedPropertyEditState.Expression(frozen,
            BoundExpression.Binary(BoundBinaryOperator.Multiply, BoundExpression.Reference(SymbolId.ProjectVariable(VarX)), BoundExpression.Number(1)));

    private static List<string> States(SelectiveDraftEditor draft)
        => draft.LinkedPropertyFinalStates.OrderBy(pair => pair.Key.Value, StringComparer.Ordinal).Select(pair => pair.Key + ":" + pair.Value).ToList();

    // The geometry a holgura moves: the larguero length and the height of every front and the Y of every level.
    private static List<double> Geometry(SelectiveRackSystem system)
        => system.Bays.SelectMany(bay => new[] { bay.BeamLength, bay.Height }.Concat(bay.Levels.Select(level => level.Y))).ToList();

    // ------------------------------------------------------------------ P-L02-08: what is committed in the draft reaches the document

    [Theory]
    [InlineData("tolerance")]
    [InlineData("clearance")]
    public void ALiteralOfAHolguraCommittedInTheDraftReachesTheDocument(string holgura)
    {
        var property = Property(holgura);

        // A formed rack of the drawing with literal holguras, opened as RACKEDITAR and the door open it.
        var authored = SelectivePalletDesignDocument.From(NewDesign(), RackId, Name);
        var open = SelectiveEditorOpen.Resolve(Store.Deserialize(Store.Serialize(authored))!, ProjectVariablesReadResult.Absent());
        Assert.True(open.IsOpen, open.Error);
        var draft = Load(open.Design, open.LinkedPropertyStates);

        // The literal 2.5 committed by the linked session of the window.
        var edit = draft.SetLinkedSource(property, LinkedPropertyEditState.Literal(2.5), 2.5);

        Assert.False(edit.Refused, edit.Error);
        Assert.Equal(2.5, draft.ValueOf(property));
        Assert.Equal(2.5, Of(draft.Design!, property));
        Assert.False(draft.IsLinked(property));
        var snapshot = draft.SnapshotForWrite()!;
        Assert.Equal(2.5, Of(snapshot.Design, property));
        Assert.Equal(LinkedPropertyEditState.Literal(2.5), snapshot.LinkedPropertyFinalStates[property]);
        var reconciled = LinkedPropertyReconciler.Reconcile(
            Store.Deserialize(Store.Serialize(authored))!, snapshot.Design, snapshot.LinkedPropertyFinalStates, ProjectVariablesReadResult.Absent(), RackId, Name);
        Assert.True(reconciled.IsSuccess, reconciled.Error);
        Assert.Equal(2.5, AuthoredOf(reconciled.Authored, property));
        Assert.Equal(2.5, Of(reconciled.Effective, property));
        Assert.False(reconciled.Authored.HasBindingEntry(property));
    }

    [Theory]
    [InlineData("tolerance", "referencia")]
    [InlineData("tolerance", "fórmula")]
    [InlineData("clearance", "referencia")]
    [InlineData("clearance", "fórmula")]
    public void AReferenceOrAFormulaOfAHolguraCommittedInTheDraftKeepsItsSourceAndDrawsItsEffective(string holgura, string source)
    {
        var property = Property(holgura);
        var effective = property == Tolerance ? 6.0 : 12.0;
        var draft = Load(NewDesign());
        var frozen = draft.ValueOf(property);
        var system = draft.System!;
        var state = source == "referencia" ? Reference(frozen, VarX) : Formula(frozen);

        var edit = draft.SetLinkedSource(property, state, effective);

        // The state carries the source and the frozen literal; the draft shows what governs it; the design and the system the effective.
        Assert.False(edit.Refused, edit.Error);
        Assert.True(draft.IsLinked(property));
        Assert.Equal(state, draft.LinkedPropertyFinalStates[property]);
        Assert.Equal(frozen, draft.LinkedPropertyFinalStates[property].CommittedLiteral);
        Assert.Equal(source == "referencia" ? Governed : GovernedByFormula, draft.LinkedReadOnlyReason(property));
        Assert.Equal(effective, draft.ValueOf(property));
        Assert.Equal(effective, Of(draft.Design!, property));
        Assert.NotSame(system, draft.System);
        var literal = NewDesign();
        Descriptor(property).WriteEffective(literal, effective);
        Assert.NotEqual(Geometry(system), Geometry(draft.System!));
        Assert.Equal(Geometry(Load(literal).System!), Geometry(draft.System!));

        // What is written keeps the source and draws the effective.
        var snapshot = draft.SnapshotForWrite()!;
        Assert.Equal(state, snapshot.LinkedPropertyFinalStates[property]);
        Assert.Equal(effective, Of(snapshot.Design, property));
        Assert.True(draft.Recompose(), draft.LastError);
    }

    // ------------------------------------------------------------------ P-L02-11: the admission of a confirmation

    [Theory]
    [InlineData("tolerance", -1.0, "Holgura horizontal: debe ser un número mayor o igual que cero.")]
    [InlineData("clearance", -1.0, "Holgura vertical: debe ser un número mayor o igual que cero.")]
    [InlineData("peralte", 0.0, SelectiveDraftEditor.InvalidAllPostsPeralteText)]
    public void AdmitLinkedRefusesAValueOutOfTheDomainOfTheDescriptorWithItsText(string key, double value, string text)
    {
        var property = Property(key);
        var draft = Load(NewDesign());
        var design = draft.Design;
        var system = draft.System;
        var states = States(draft);
        var json = Json(draft.Design);

        Assert.Equal(text, draft.AdmitLinked(property, LinkedPropertyEditState.Literal(value), value));
        Assert.Equal(text, draft.AdmitLinked(property, Reference(draft.ValueOf(property), VarX), value));

        // Nothing changes: the admission writes nothing.
        Assert.Same(design, draft.Design);
        Assert.Same(system, draft.System);
        Assert.Equal(states, States(draft));
        Assert.Equal(json, Json(draft.Design));
        Assert.False(draft.IsLinked(property));
        Assert.Null(draft.LastError);
    }

    [Theory]
    [InlineData("tolerance")]
    [InlineData("clearance")]
    [InlineData("peralte")]
    public void AdmitLinkedAdmitsZeroInEitherHolguraAndRefusesItInThePeralte(string key)
    {
        var property = Property(key);
        var draft = Load(NewDesign());
        var expected = property == Peralte ? SelectiveDraftEditor.InvalidAllPostsPeralteText : null;

        Assert.Equal(expected, draft.AdmitLinked(property, LinkedPropertyEditState.Literal(0.0), 0.0));
        Assert.Equal(expected, draft.AdmitLinked(property, Reference(draft.ValueOf(property), VarX), 0.0));
        Assert.Equal(expected, draft.AdmitLinked(property, Formula(draft.ValueOf(property)), 0.0));
        Assert.NotEqual(0.0, draft.ValueOf(property)); // admitted, not written
    }

    [Fact]
    public void AdmitLinkedRefusesAToleranceThatLeavesAMedioFrenteThatFittedWithNoRoomAndNothingChanges()
    {
        // F1 fits with the 2 in of the rack and does not with 1.5 in (the larguero is 1.5 in shorter with two pallets).
        var split = SplitDesign(rest: 0.6);
        Assert.True(F1FitsAt(split, 2.0));
        Assert.False(F1FitsAt(split, 1.5));
        var draft = Linked(split, Tolerance);
        var design = draft.Design;
        var system = draft.System;
        var states = States(draft);
        var json = Json(draft.Design);

        var literal = draft.AdmitLinked(Tolerance, LinkedPropertyEditState.Literal(1.5), 1.5);
        var linked = draft.AdmitLinked(Tolerance, Reference(2.0, VarY), 1.5);

        Assert.NotNull(literal);
        Assert.StartsWith("No se aplicó la holgura horizontal de 1.5 in: el medio frente de F1 dejaría de caber", literal, StringComparison.Ordinal);
        Assert.Contains("porque el largo del larguero depende de la holgura horizontal", literal, StringComparison.Ordinal);
        Assert.EndsWith(" Ajusta antes sus tramos en «Matriz» (inspector del frente).", literal, StringComparison.Ordinal);
        Assert.Equal(literal, linked);

        // It changes nothing: neither the value, nor the source, nor the design, nor the system.
        Assert.Equal(2.0, draft.PalletTolerance);
        Assert.Equal(states, States(draft));
        Assert.Same(design, draft.Design);
        Assert.Same(system, draft.System);
        Assert.Equal(json, Json(draft.Design));
        Assert.Equal(0.6, FitOfF1(draft).Remainder, 6);
        Assert.Null(draft.LastError);

        // A value the split still fits is admitted, writing nothing.
        Assert.True(F1FitsAt(split, 1.9));
        Assert.Null(draft.AdmitLinked(Tolerance, LinkedPropertyEditState.Literal(1.9), 1.9));
        Assert.Null(draft.AdmitLinked(Tolerance, Reference(2.0, VarY), 1.9));
        Assert.Equal(2.0, draft.PalletTolerance);
    }

    [Fact]
    public void AdmitLinkedRefusesTheSameToleranceInAStructuralRack()
    {
        // The exception of the structural rack is the peralte's (its post gives it); the larguero is as long as the holgura says.
        var split = SplitDesign(rest: 0.6, structural: true);
        Assert.False(F1FitsAt(split, 1.5));
        var draft = Load(split);
        Assert.Equal(FrameConstruction.StructuralBolted, draft.HeaderConstruction);
        var design = draft.Design;
        var system = draft.System;

        var literal = draft.AdmitLinked(Tolerance, LinkedPropertyEditState.Literal(1.5), 1.5);
        var linked = draft.AdmitLinked(Tolerance, Reference(2.0, VarX), 1.5);

        Assert.NotNull(literal);
        Assert.StartsWith("No se aplicó la holgura horizontal de 1.5 in: el medio frente de F1 dejaría de caber", literal, StringComparison.Ordinal);
        Assert.Contains("porque el largo del larguero depende de la holgura horizontal", literal, StringComparison.Ordinal);
        Assert.Equal(literal, linked);
        Assert.Equal(2.0, draft.PalletTolerance);
        Assert.Same(design, draft.Design);
        Assert.Same(system, draft.System);
    }

    // Control: the vertical holgura does not enter the fit of the «medios frentes» (it is not in Inputs), so it has no guard.
    [Theory]
    [InlineData(0.0)]
    [InlineData(12.0)]
    public void AdmitLinkedAdmitsAVerticalClearanceWithoutTheGuard(double value)
    {
        var draft = Linked(SplitDesign(rest: 0.6), Clearance);

        Assert.Null(draft.AdmitLinked(Clearance, LinkedPropertyEditState.Literal(value), value));
        Assert.Null(draft.AdmitLinked(Clearance, Reference(6.0, VarY), value));
        Assert.Equal(6.0, draft.VerticalClearance);
    }

    // Control: the admission of the peralte of the Lote 01 is the general one, with its texts of today.
    [Fact]
    public void AdmitPostPeralteAnswersAsAdmitLinkedOfThePeralteWithItsTextsOfToday()
    {
        var draft = Load(SplitDesign(rest: 0.6, tolerance: 4.0));
        var cases = new (LinkedPropertyEditState Candidate, double Effective)[]
        {
            (LinkedPropertyEditState.Literal(4.0), 4.0),
            (Reference(3.0, VarX), 4.0),
            (Reference(3.0, VarX), 3.5),
            (LinkedPropertyEditState.Literal(0.0), 0.0),
            (Reference(3.0, VarX), -2.0),
            (Reference(3.0, VarX), double.NaN),
            (Reference(3.0, VarX), double.PositiveInfinity),
        };

        foreach (var (candidate, effective) in cases)
        {
            Assert.Equal(draft.AdmitPostPeralte(candidate, effective), draft.AdmitLinked(Peralte, candidate, effective));
        }

        var refusal = draft.AdmitLinked(Peralte, Reference(3.0, VarX), 4.0);
        Assert.StartsWith("No se aplicó el peralte de 4 in: el medio frente de F1 dejaría de caber, porque cada poste intermedio ocupa más con más peralte. No cabe: ",
            refusal, StringComparison.Ordinal);
        Assert.EndsWith(" Ajusta antes sus tramos en «Matriz» (inspector del frente).", refusal, StringComparison.Ordinal);
        Assert.Null(draft.AdmitLinked(Peralte, Reference(3.0, VarX), 3.5));
        foreach (var bad in new[] { 0.0, -2.0, double.NaN, double.PositiveInfinity })
        {
            Assert.Equal(SelectiveDraftEditor.InvalidAllPostsPeralteText, draft.AdmitLinked(Peralte, Reference(3.0, VarX), bad));
        }

        // The formed-only rule, for the peralte alone.
        var structural = Load(SplitDesign(rest: 0.6, tolerance: 4.0, structural: true));
        var width = structural.PostPeralte;
        Assert.Equal(SelectiveFormedOnlyBinding.RefusalText, structural.AdmitLinked(Peralte, Reference(width, VarX), width));
        Assert.Equal(structural.AdmitPostPeralte(Reference(width, VarX), width), structural.AdmitLinked(Peralte, Reference(width, VarX), width));
    }

    // ------------------------------------------------------------------ P-L02-12: SetLinkedSource, atomic for each property

    [Theory]
    [InlineData("tolerance")]
    [InlineData("clearance")]
    public void SetLinkedSourceIsAtomicForEachHolguraAndARefusalChangesNeitherSourceLiteralDesignNorSystem(string holgura)
    {
        var property = Property(holgura);
        var draft = Linked(SplitDesign(rest: 0.6), property);
        var value = draft.ValueOf(property);
        var design = draft.Design;
        var system = draft.System;
        var states = States(draft);
        var json = Json(draft.Design);

        // Refused: a value out of the domain and, for the horizontal holgura, one that leaves F1 with no room (0.6 in at 2 in).
        var candidates = new List<(LinkedPropertyEditState State, double Effective)>
        {
            (LinkedPropertyEditState.Literal(-1.0), -1.0),
            (Reference(value, VarY), double.NaN),
        };
        if (property == Tolerance)
        {
            candidates.Add((Reference(value, VarY), 1.5));
            candidates.Add((LinkedPropertyEditState.Literal(1.5), 1.5));
        }

        foreach (var (state, effective) in candidates)
        {
            var admission = draft.AdmitLinked(property, state, effective);
            var edit = draft.SetLinkedSource(property, state, effective);
            Assert.True(edit.Refused);
            Assert.NotNull(admission);
            Assert.Equal(admission, edit.Error);
            Assert.Equal(states, States(draft));
            Assert.True(draft.IsLinked(property));
            Assert.Equal(value, draft.ValueOf(property));
            Assert.Same(design, draft.Design);
            Assert.Same(system, draft.System);
            Assert.Equal(json, Json(draft.Design));
            Assert.Null(draft.LastError);
        }

        // Admitted: source, literal, design and system change together. Another variable...
        var other = Reference(value, VarY);
        var moved = property == Tolerance ? 1.9 : 8.0;
        Assert.False(draft.SetLinkedSource(property, other, moved).Refused);
        Assert.Equal(other, draft.LinkedPropertyFinalStates[property]);
        Assert.Equal(moved, draft.ValueOf(property));
        Assert.Equal(moved, Of(draft.Design!, property));
        Assert.NotSame(system, draft.System);
        Assert.NotEqual(Geometry(system!), Geometry(draft.System!));

        // ...and a literal: the source goes, the value stays the full one.
        var literal = property == Tolerance ? 2.5 : 7.0;
        Assert.False(draft.SetLinkedSource(property, LinkedPropertyEditState.Literal(literal), literal).Refused);
        Assert.False(draft.IsLinked(property));
        Assert.Equal(LinkedPropertyEditState.Literal(literal), draft.LinkedPropertyFinalStates[property]);
        Assert.Equal(literal, Of(draft.Design!, property));
    }

    [Theory]
    [InlineData("tolerance")]
    [InlineData("clearance")]
    [InlineData("peralte")]
    public void SetLinkedSourceOfOnePropertyLeavesTheStatesAndValuesOfTheOtherTwoAsTheyWere(string key)
    {
        var property = Property(key);
        var design = NewDesign();
        var states = new Dictionary<PropertyId, LinkedPropertyEditState>
        {
            [Peralte] = Reference(3.0, VarX),
            [Tolerance] = Reference(4.0, VarY),
            [Clearance] = Reference(6.0, VarZ),
        };
        var names = new Dictionary<PropertyId, string> { [Peralte] = "Peralte general", [Tolerance] = "Holgura horizontal general", [Clearance] = "Holgura vertical general" };
        var draft = Load(design, states, names);
        var others = new[] { Peralte, Tolerance, Clearance }.Where(p => p != property).ToList();
        var before = others.Select(p => (draft.LinkedPropertyFinalStates[p], draft.ValueOf(p), Of(draft.Design!, p), draft.LinkedReadOnlyReason(p))).ToList();
        var value = property == Peralte ? 3.5 : property == Tolerance ? 3.0 : 7.0;

        var edit = draft.SetLinkedSource(property, LinkedPropertyEditState.Literal(value), value);

        Assert.False(edit.Refused, edit.Error);
        Assert.Equal(LinkedPropertyEditState.Literal(value), draft.LinkedPropertyFinalStates[property]);
        Assert.Equal(value, Of(draft.Design!, property));
        Assert.Equal(before, others.Select(p => (draft.LinkedPropertyFinalStates[p], draft.ValueOf(p), Of(draft.Design!, p), draft.LinkedReadOnlyReason(p))).ToList());
        Assert.All(others, p => Assert.True(draft.IsLinked(p)));
        Assert.True(draft.Recompose(), draft.LastError);
    }

    [Theory]
    [InlineData("tolerance")]
    [InlineData("clearance")]
    public void SetLinkedSourceChangesTheDisplayedNameOfAHolguraTogetherWithItsSource(string holgura)
    {
        var property = Property(holgura);
        var draft = Linked(NewDesign(), property, "Holgura general");
        var value = draft.ValueOf(property);
        const string Named = "La gobierna la variable de proyecto «Holgura general»: en esta ventana es de solo lectura.";
        Assert.Equal(Named, draft.LinkedReadOnlyReason(property));

        // The same source: the name stays.
        Assert.False(draft.SetLinkedSource(property, Reference(value, VarX), value).Refused);
        Assert.Equal(Named, draft.LinkedReadOnlyReason(property));

        // A refusal changes nothing, the name included.
        Assert.True(draft.SetLinkedSource(property, Reference(value, VarY), -1.0).Refused);
        Assert.Equal(Named, draft.LinkedReadOnlyReason(property));

        // Another source: the name goes with the source it named.
        Assert.False(draft.SetLinkedSource(property, Reference(value, VarY), value + 1.0).Refused);
        Assert.Equal(Governed, draft.LinkedReadOnlyReason(property));
        Assert.False(draft.SetLinkedSource(property, Formula(value), value).Refused);
        Assert.Equal(GovernedByFormula, draft.LinkedReadOnlyReason(property));
        Assert.False(draft.SetLinkedSource(property, LinkedPropertyEditState.Literal(value), value).Refused);
        Assert.Null(draft.LinkedReadOnlyReason(property));
    }

    // AR-L02-23 (a): a failure AFTER the admission. AdmitLinked reads the last valid design; the recomposition of SetLinkedSource reads the
    // inputs of the draft, where an edit may still wait for its recomposition (the draft edits its state and the caller recomposes). With
    // the post of the rack left blank, the admission admits the candidate and the recomposition fails: SetLinkedSource puts back the
    // source, the committed literal, the effective, the name shown and the value of that holgura, and the last error, and touches nothing
    // else.
    [Theory]
    [InlineData("tolerance")]
    [InlineData("clearance")]
    public void SetLinkedSourceOfAHolguraWhoseRecompositionFailsAfterTheAdmissionPutsBackSourceLiteralEffectiveAndName(string holgura)
    {
        var property = Property(holgura);
        var draft = Linked(NewDesign(), property, "Holgura general");
        var value = draft.ValueOf(property);
        var linked = draft.LinkedPropertyFinalStates[property];
        Assert.Equal(Reference(value, VarX), linked);
        const string Named = "La gobierna la variable de proyecto «Holgura general»: en esta ventana es de solo lectura.";
        Assert.Equal(Named, draft.LinkedReadOnlyReason(property));
        var others = new[] { Peralte, Tolerance, Clearance }.Where(p => p != property).ToList();
        var otherValues = others.Select(draft.ValueOf).ToList();
        var post = draft.PostId;
        var design = draft.Design;
        var system = draft.System;
        var states = States(draft);
        var json = Json(draft.Design);
        var block = draft.OutputBlockReason;
        Assert.Null(draft.LastError);

        // An edit that waits for its recomposition: no post (the «Selecciona un poste.» of the classic editor).
        draft.PostId = string.Empty;

        // Another variable, a formula and a literal, each with another literal and another effective.
        var moved = value + 1.0;
        foreach (var candidate in new[] { Reference(moved, VarY), Formula(moved), LinkedPropertyEditState.Literal(moved) })
        {
            // Admitted: what refuses it comes after the admission.
            Assert.Null(draft.AdmitLinked(property, candidate, moved));

            var edit = draft.SetLinkedSource(property, candidate, moved);

            Assert.True(edit.Refused);
            Assert.Equal("Selecciona un poste.", edit.Error);

            // The source and the committed literal, the name shown, the value, the design and the system, and the last error, as they were.
            Assert.Equal(states, States(draft));
            Assert.Equal(linked, draft.LinkedPropertyFinalStates[property]);
            Assert.Equal(value, draft.LinkedPropertyFinalStates[property].CommittedLiteral);
            Assert.True(draft.IsLinked(property));
            Assert.Equal(Named, draft.LinkedReadOnlyReason(property));
            Assert.Equal(value, draft.ValueOf(property));
            Assert.Same(design, draft.Design);
            Assert.Same(system, draft.System);
            Assert.Equal(json, Json(draft.Design));
            Assert.Null(draft.LastError);
            Assert.Equal(block, draft.OutputBlockReason);

            // The other properties and the edit that waits are not touched.
            Assert.Equal(otherValues, others.Select(draft.ValueOf).ToList());
            Assert.True(string.IsNullOrEmpty(draft.PostId)); // I-74 Lote 07: the post is a rack row, and an empty one is no option
        }

        // The effective came back too: with the post back the draft recomposes (a linked holgura whose value is not its effective fails
        // closed) and gives the design of before.
        draft.PostId = post;
        Assert.True(draft.Recompose(), draft.LastError);
        Assert.Equal(value, draft.ValueOf(property));
        Assert.Equal(states, States(draft));
        Assert.Equal(json, Json(draft.Design));
    }

    // AR-L02-23 (a), after a recomposition that RAN (a new design and a new system): the guard of the «medios frentes» refuses after it. The
    // admission reads the last valid design (peralte 3 in: F1 keeps room at 1.9 in); the recomposition reads the peralte of 3.5 in set in the
    // draft and not yet recomposed (F1 fits at 2 in and does not at 1.9 in). SetLinkedSource puts back the source, the committed literal, the
    // effective, the name shown, the value, the design and the system (the same objects) and touches nothing else. Only the horizontal holgura
    // has this guard (Inputs); the vertical one can only fail in the recomposition (the test above).
    [Fact]
    public void SetLinkedSourceOfTheToleranceThatTheGuardRefusesAfterTheRecompositionPutsBackSourceLiteralEffectiveNameDesignAndSystem()
    {
        var split = SplitDesign(rest: 0.6);
        Assert.True(F1FitsAt(split, 1.9));
        Assert.True(F1FitsAt(split, 2.0, peralte: 3.5));
        Assert.False(F1FitsAt(split, 1.9, peralte: 3.5));
        var draft = Linked(split, Tolerance, "Holgura general");
        var linked = draft.LinkedPropertyFinalStates[Tolerance];
        Assert.Equal(Reference(2.0, VarX), linked);
        const string Named = "La gobierna la variable de proyecto «Holgura general»: en esta ventana es de solo lectura.";
        Assert.Equal(Named, draft.LinkedReadOnlyReason(Tolerance));
        var design = draft.Design;
        var system = draft.System;
        var states = States(draft);
        var json = Json(draft.Design);
        var block = draft.OutputBlockReason;
        Assert.Null(draft.LastError);

        // An edit that waits for its recomposition: the peralte of the rack at 3.5 in.
        draft.PostPeralte = 3.5;

        foreach (var candidate in new[] { Reference(2.5, VarY), Formula(2.5), LinkedPropertyEditState.Literal(1.9) })
        {
            // Admitted: what refuses it comes after the admission.
            Assert.Null(draft.AdmitLinked(Tolerance, candidate, 1.9));

            var edit = draft.SetLinkedSource(Tolerance, candidate, 1.9);

            Assert.True(edit.Refused);
            Assert.StartsWith("No se aplicó la holgura horizontal de 1.9 in: el medio frente de F1 dejaría de caber", edit.Error, StringComparison.Ordinal);
            Assert.Contains("porque el largo del larguero depende de la holgura horizontal", edit.Error, StringComparison.Ordinal);

            // The source and the committed literal, the name shown, the value, the design and the system, and the last error, as they were.
            Assert.Equal(states, States(draft));
            Assert.Equal(linked, draft.LinkedPropertyFinalStates[Tolerance]);
            Assert.Equal(2.0, draft.LinkedPropertyFinalStates[Tolerance].CommittedLiteral);
            Assert.True(draft.IsLinked(Tolerance));
            Assert.Equal(Named, draft.LinkedReadOnlyReason(Tolerance));
            Assert.Equal(2.0, draft.PalletTolerance);
            Assert.Same(design, draft.Design);
            Assert.Same(system, draft.System);
            Assert.Equal(json, Json(draft.Design));
            Assert.Equal(0.6, FitOfF1(draft).Remainder, 6);
            Assert.Null(draft.LastError);
            Assert.Equal(block, draft.OutputBlockReason);

            // The other properties and the edit that waits are not touched.
            Assert.Equal(3.5, draft.PostPeralte);
            Assert.Equal(6.0, draft.VerticalClearance);
        }

        // The effective came back too: with the peralte back the draft recomposes (a linked holgura whose value is not its effective fails
        // closed) and gives the design of before.
        draft.PostPeralte = 3.0;
        Assert.True(draft.Recompose(), draft.LastError);
        Assert.Equal(2.0, draft.PalletTolerance);
        Assert.Equal(states, States(draft));
        Assert.Equal(json, Json(draft.Design));
        Assert.Equal(0.6, FitOfF1(draft).Remainder, 6);
    }
}
