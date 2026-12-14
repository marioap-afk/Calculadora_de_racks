#nullable enable
using System;
using System.Collections.Generic;
using System.Linq;
using RackCad.Application.Catalogs;
using RackCad.Application.Persistence;
using RackCad.Application.ProjectVariables;
using RackCad.Application.RackFrames;
using RackCad.Application.Systems.Selective;
using RackCad.Application.VentanaRackCad;
using RackCad.Domain.Systems.Selective;
using Xunit;

namespace RackCad.Tests;

// I-74 Lote 03, G2 (Proposal V3 §§2, 4.1, 8.3): the draft of a Selectivo holds one value per rack row of its context, in ONE place. The rows are
// those of production and a synthetic one (the depth of the pallet), which must need no code of its own: the values expected here are read from
// the design by LinkedPropertyContractCases, never by the descriptor. Then what travels with the draft (its document and its products) and what
// it says of the heights a change moves, which never stops the change.
public class SelectiveDraftValuesTests
{
    private const string VarX = "3d6b9f2e-8a41-4c57-b0e3-1f9a7c5d2e84";
    private const string FrontLengthToken = "selective.firstFrontLength";

    private static readonly string[] RackTokens = LinkedPropertyContractCases.RackTokens.ToArray();

    private static SelectiveLinkedContext WithDepth => LinkedPropertyContractCases.PalletDepthContext;

    public static TheoryData<string> RackRows => Data(RackTokens);

    private static TheoryData<string> Data(IEnumerable<string> tokens)
    {
        var data = new TheoryData<string>();
        foreach (var token in tokens) data.Add(token);
        return data;
    }

    private static LinkedPropertyContractCase Case(string token) => LinkedPropertyContractCases.Of(token);

    private static SelectiveDraftEditor Load(SelectivePalletDesign design, SelectiveLinkedContext context, SelectivePalletDesignDocument? carrier = null,
        IReadOnlyDictionary<PropertyId, LinkedPropertyEditState>? states = null)
    {
        var draft = new SelectiveDraftEditor(context);
        if (carrier != null) draft.SetCarrier(carrier);
        Assert.True(draft.LoadFrom(design, states, null), draft.LastError);
        return draft;
    }

    private static SelectivePalletDesign NewDesign()
    {
        var draft = SelectiveDraftEditor.CreateNew(LinkedPropertyContractCases.Catalog);
        Assert.True(draft.Design != null, draft.LastError);
        return draft.Design!;
    }

    // ------------------------------------------------------------------ the values

    [Fact]
    public void TheDraftReadsAndWritesEveryRowOfItsContext()
    {
        var design = NewDesign();
        foreach (var token in RackTokens) Case(token).Put(design, Case(token).Frozen);
        var draft = Load(design, WithDepth);

        var problem = Record.Exception(() =>
        {
            foreach (var token in RackTokens)
            {
                Assert.Equal(Case(token).Frozen, draft.ValueOf(Case(token).Property)); // what was loaded
                draft.PutValue(Case(token).Property, Case(token).Valid);
                Assert.Equal(Case(token).Valid, draft.ValueOf(Case(token).Property));
            }
        });
        Assert.True(problem == null, "El borrador no lleva una fila de su contexto: " + problem?.Message);

        Assert.True(draft.Recompose(), draft.LastError);
        Assert.All(RackTokens, token => Assert.Equal(Case(token).Valid, Case(token).Effective(draft.Design!)));

        // Going back to the last valid recomposition brings every value back, and a row that is not of the rack is still not of the draft.
        foreach (var token in RackTokens) draft.PutValue(Case(token).Property, Case(token).OtherValid);
        Assert.True(draft.RestoreLastValid());
        Assert.All(RackTokens, token => Assert.Equal(Case(token).Valid, draft.ValueOf(Case(token).Property)));
        Assert.Throws<ArgumentException>(() => draft.ValueOf(PropertyId.Parse(LinkedPropertyContractCases.ParrillaFrenteToken)));
        Assert.Throws<ArgumentException>(() => draft.PutValue(PropertyId.Parse(LinkedPropertyContractCases.ParrillaFrenteToken), 1.0));
    }

    [Fact]
    public void TheNamedPropertiesAreTheValuesOfTheirRows()
    {
        var draft = new SelectiveDraftEditor(LinkedPropertyContractCases.Catalog);
        var (tolerance, peralte, clearance) = (ProjectPropertyIds.SelectivePalletTolerance, ProjectPropertyIds.SelectivePostPeralte, ProjectPropertyIds.SelectiveVerticalClearance);
        (double, double, double) Named() => (draft.PalletTolerance, draft.PostPeralte, draft.VerticalClearance);
        (double, double, double) Rows() => (draft.ValueOf(tolerance), draft.ValueOf(peralte), draft.ValueOf(clearance));

        Assert.Equal((4.0, 3.0, 6.0), Named()); // a draft with nothing loaded
        Assert.Equal((4.0, 3.0, 6.0), Rows());

        (draft.PalletTolerance, draft.PostPeralte, draft.VerticalClearance) = (2.0, 3.5, 8.0);
        Assert.Equal((2.0, 3.5, 8.0), Rows());

        draft.PutValue(tolerance, 5.0);
        draft.PutValue(peralte, 4.0);
        draft.PutValue(clearance, 7.0);
        Assert.Equal((5.0, 4.0, 7.0), Named());
    }

    [Theory]
    [MemberData(nameof(RackRows))]
    public void ALinkOfEveryRowIsAdmittedAndComposedIntoTheDesign(string token)
    {
        var one = Case(token);
        var draft = Load(one.Design(one.Frozen), WithDepth);
        var link = LinkedPropertyEditState.Reference(one.Frozen, VariableId.Parse(VarX));
        string? refusal = "no llegó a juzgarse";

        var problem = Record.Exception(() => refusal = draft.SetLinkedSource(one.Property, link, one.Valid).Error);
        Assert.True(problem == null && refusal == null, "No se admitió el vínculo: " + (problem?.Message ?? refusal));

        Assert.True(draft.IsLinked(one.Property));
        Assert.Equal(one.Valid, one.Effective(draft.Design!));
        var snapshot = draft.SnapshotForWrite()!;
        Assert.Equal(one.Valid, one.Effective(snapshot.Design));
        Assert.Equal(link, snapshot.LinkedPropertyFinalStates[one.Property]);

        // Out of the domain of the row: refused, and nothing changes.
        var before = draft.Design;
        var refused = draft.SetLinkedSource(one.Property, link, one.OutOfDomain);
        Assert.True(refused.Refused);
        Assert.Same(before, draft.Design);
        Assert.Equal(one.Valid, draft.ValueOf(one.Property));

        // A value that goes round the link fails closed, as the holguras always did.
        draft.PutValue(one.Property, one.OtherValid);
        Assert.False(draft.Recompose());
        Assert.False(string.IsNullOrWhiteSpace(draft.LastError));
    }

    // Every admitted design passed the guard of the «medios frentes», also the one of a row that declares no fit: the length of F1, whose tramos
    // stop fitting when it shrinks.
    [Fact]
    public void ARowThatDeclaresNoFitPassesTheGuardToo()
    {
        var property = PropertyId.Parse(FrontLengthToken);
        var row = new SelectiveLinkedPropertyDescriptor(property, VariableType.Length, LinkedPropertyDomain.Positive, new SelectiveLinkedTarget.Rack(
            authored => authored.Bays[0].Levels[0].BeamLengthOverride ?? 0.0, (authored, value) => authored.Bays[0].Levels.ForEach(level => level.BeamLengthOverride = value),
            design => design.Bays.FirstOrDefault()?.Levels[0].BeamLengthOverride ?? 0.0, (design, value) => design.Bays[0].Levels.ToList().ForEach(level => level.BeamLengthOverride = value)));
        Assert.True(LinkedPropertyDescriptorSet.TryCreate(SelectiveLinkedProperties.All.Ordered().Append(row), out var rows, out var error), error);
        var catalog = LinkedPropertyContractCases.Catalog;
        var split = PostPeralteCommitFixture.SplitDesign(catalog);
        var length = new SelectiveGeometryResolver().Resolve(split, catalog).Bays[0].BeamLength;
        foreach (var level in split.Bays[0].Levels) level.BeamLengthOverride = length;
        var draft = Load(split, new SelectiveLinkedContext(rows, catalog));
        Assert.True(PostPeralteCommitFixture.FitOf(draft.Design!, catalog).Entries.Single().Fits);

        string? admission = null;
        var problem = Record.Exception(() => admission = draft.AdmitLinked(property, LinkedPropertyEditState.Literal(length - 10.0), length - 10.0));

        Assert.True(problem == null, problem?.Message);
        Assert.Contains("el medio frente de F1 dejaría de caber", admission ?? "(se admitió)");
        Assert.Null(draft.AdmitLinked(property, LinkedPropertyEditState.Literal(length + 2.0), length + 2.0));
    }

    // ------------------------------------------------------------------ what travels with the draft

    [Fact]
    public void TheSnapshotCarriesItsDocumentAndItsProducts()
    {
        var context = SelectiveLinkedContext.Of(LinkedPropertyContractCases.Catalog);
        var design = NewDesign();
        var carrier = SelectivePalletDesignDocument.From(design, PostPeralteCommitFixture.RackA, null);

        var snapshot = Load(design, context, carrier).SnapshotForWrite()!;

        Assert.Same(carrier, snapshot.Carrier);
        Assert.Same(context.Products, snapshot.Products);
        Assert.Null(Load(design, context).SnapshotForWrite()!.Carrier); // a rack of the drawing has none
    }

    [Fact]
    public void WithACarrierEveryRowHasAState()
    {
        var design = NewDesign();
        Case(LinkedPropertyContractCases.PalletDepthToken).Put(design, 42.0);
        var carrier = SelectivePalletDesignDocument.From(design, PostPeralteCommitFixture.RackA, null);
        var link = LinkedPropertyEditState.Reference(5.0, VariableId.Parse(VarX));
        var linked = new Dictionary<PropertyId, LinkedPropertyEditState> { [ProjectPropertyIds.SelectiveVerticalClearance] = link };

        // The five yes/no (I-74 Lote 06), the choices (Lote 07) and the numbers (Lote 08) of the rack are declared always, as the holguras: they are not what this
        // test looks at.
        string[] Declared(SelectiveDraftEditor draft)
            => draft.LinkedPropertyFinalStates.Where(pair => !LinkedPropertyContractCases.YesNoTokens.Contains(pair.Key.Value)
                && !LinkedPropertyContractCases.ChoiceTokens.Contains(pair.Key.Value) && !LinkedPropertyContractCases.NumberRackTokens.Contains(pair.Key.Value)).Select(pair => pair.Key + " = " + (pair.Value.IsReference ? "vínculo" : pair.Value.CommittedLiteral.ToString("0.###"))).OrderBy(s => s, StringComparer.Ordinal).ToArray();

        Assert.Equal(new[] { "selective.palletDepth = 42", "selective.palletTolerance = 4", "selective.postPeralte = 3", "selective.verticalClearance = 6" },
            Declared(Load(design, WithDepth, carrier)));
        Assert.Equal(new[] { "selective.palletDepth = 42", "selective.palletTolerance = 4", "selective.postPeralte = 3", "selective.verticalClearance = vínculo" },
            Declared(Load(design, WithDepth, carrier, linked)));
        Assert.Equal(new[] { "selective.palletTolerance = 4", "selective.verticalClearance = 6" }, Declared(Load(design, WithDepth))); // without it, those of always
    }

    // ------------------------------------------------------------------ the heights

    private static SelectivePalletDesign WithCabecera(double height)
    {
        var design = NewDesign();
        design.PostCabeceras.Clear();
        design.PostCabeceras.Add(null!);
        design.PostCabeceras.Add(new RackFrameConfigurationFactory(LinkedPropertyContractCases.Catalog)
            .Build(RackFrameTemplateCatalog.FindStandardOrDefault(), design.PostId, height, 42.0));
        return design;
    }

    // What the draft says after putting the vertical clearance, against the system it had.
    private static string? NoticeOf(SelectiveDraftEditor draft, double clearance)
    {
        var before = draft.System;
        draft.VerticalClearance = clearance;
        Assert.True(draft.Recompose(), draft.LastError);
        return draft.HeightsNotice(before!);
    }

    [Fact]
    public void AChangeThatMovesHeightsIsSaid()
    {
        var draft = Load(WithCabecera(Load(NewDesign(), WithDepth).System!.Height), WithDepth); // the custom cabecera of P2 is the resolved one

        var notice = NoticeOf(draft, 30.0);

        Assert.StartsWith("Cabeceras por debajo del nivel de carga superior: F1, Poste 2 (", notice ?? "(nada)", StringComparison.Ordinal);
        Assert.Null(NoticeOf(draft, 24.0)); // it still is low, but less: nothing new
        Assert.Null(NoticeOf(Load(NewDesign(), WithDepth), 30.0)); // no custom cabecera: every one follows the rack
    }

    [Fact]
    public void AMeasureThatThrowsDoesNotStopTheDraft()
    {
        var draft = Load(WithCabecera(120.0), WithDepth);
        var malformed = draft.ResolveCopy()!;
        malformed.FondoBays.Clear();
        malformed.Bays[0] = null!;
        draft.VerticalClearance = 8.0;
        Assert.True(draft.Recompose(), draft.LastError);

        string? notice = null;
        Assert.Null(Record.Exception(() => notice = draft.HeightsNotice(malformed)));

        Assert.Equal(SelectiveChangeReview.UnverifiedText, notice ?? "(nada)");
        Assert.Equal(8.0, draft.Design!.VerticalClearance); // the change stays
    }
}
