#nullable enable
using System;
using System.Collections.Generic;
using System.Linq;
using RackCad.Application.Catalogs;
using RackCad.Application.Persistence;
using RackCad.Application.ProjectVariables;
using RackCad.Application.Systems.Selective;
using RackCad.Application.VentanaRackCad;
using RackCad.Domain.RackFrames;
using RackCad.Domain.Systems.Selective;
using Xunit;

namespace RackCad.Tests;

// I-74 (Proposal V5 §4, §5.1 site 5 and §6.2): the draft of a Selectivo of the RackCad window with «Peralte del poste» bindable. A literal
// committed in the draft reaches the document (I-12, P-01); while a source governs the peralte the literal writers write nothing and
// Recompose fails closed when the link and the peralte diverge (I-17, P-12); the change of the type of cabecera decides with the formed-only
// rule and asks to unlink first (P-15, P-24 site 5); SetPostPeralteSource is atomic and RestoreLastValid gives the linked states of the last
// valid recomposition back (P-43).
public class SelectiveLinkedPeralteDraftTests
{
    private const string RackId = "GUID-SEL-I74-D2";
    private const string Name = "Selectivo A";
    private const string VarX = "7c4b1e2a-9d35-4f60-8a17-3e5d2c9b0f41";
    private const string VarY = "2e8f6a13-5b70-4c29-9d84-1a3c7e5f0b62";
    private const string UnlinkFirst = " Desvincula primero el peralte del poste.";
    private const string GovernedByX =
        "El peralte del poste lo gobierna la variable de proyecto «Peralte general»: para cambiarlo, cambia la variable o desvincúlalo en «Peralte del poste».";

    private static readonly PropertyId Peralte = ProjectPropertyIds.SelectivePostPeralte;
    private static readonly SelectivePalletDesignStore Store = new SelectivePalletDesignStore();

    private static RackCatalog Catalog => JsonRackCatalogProvider.FromBaseDirectory().Load();

    private static SelectivePalletDesign Copy(SelectivePalletDesign design)
        => Store.Deserialize(Store.Serialize(SelectivePalletDesignDocument.From(design, null, null)))!.ToDomain();

    private static string Json(SelectivePalletDesign? design) => Store.Serialize(SelectivePalletDesignDocument.From(design!, null, null));

    // The design of a new formed Selectivo (peralte 3 in), as the window creates it.
    private static SelectivePalletDesign NewDesign()
    {
        var created = SelectiveDraftEditor.CreateNew(Catalog);
        Assert.True(created.Design != null, created.LastError);
        Assert.Equal(3.0, created.Design!.PostPeralte);
        return Copy(created.Design);
    }

    // The same with F1 split in two tramos that leave «rest» in for the last one with the 3 in of the rack.
    private static SelectivePalletDesign SplitDesign(double rest)
    {
        var draft = SelectiveDraftEditor.CreateNew(Catalog);
        var probe = SelectiveSegmentFit.Of(draft.System!, draft.Catalog, new[] { 0 }, 0, new[] { 10.0 }, 2);
        Assert.False(draft.SetSegments(0, new[] { new SelectiveSegment { Length = probe.Width - probe.PostOverhead - rest, Loaded = true }, new SelectiveSegment { Loaded = true } }).Refused);
        Assert.True(draft.Recompose(), draft.LastError);
        Assert.Equal(rest, FitOfF1(draft).Remainder, 6);
        return Copy(draft.Design!);
    }

    private static SelectiveSegmentFitResult FitOfF1(SelectiveDraftEditor draft)
    {
        var segments = draft.Front(0, 0)!.Segments;
        return SelectiveSegmentFit.Of(draft.System!, draft.Catalog, new[] { 0 }, 0, segments.Take(segments.Count - 1).Select(s => s.Length).ToList(), segments.Count);
    }

    // A draft whose peralte the variable X governs (its frozen literal and its effective are the 3 in of the design), loaded with the states
    // the door hands it, as the window loads a rack of the drawing; the name of the variable is for display only.
    private static SelectiveDraftEditor Linked(SelectivePalletDesign? design = null, string? variableName = "Peralte general")
    {
        var draft = new SelectiveDraftEditor(Catalog);
        var states = new Dictionary<PropertyId, LinkedPropertyEditState> { [Peralte] = LinkedPropertyEditState.Reference(3.0, VariableId.Parse(VarX)) };
        var names = variableName == null ? null : new Dictionary<PropertyId, string> { [Peralte] = variableName };
        Assert.True(draft.LoadFrom(design ?? NewDesign(), states, Name, names), draft.LastError);
        Assert.True(draft.IsLinked(Peralte));
        return draft;
    }

    private static List<string> States(SelectiveDraftEditor draft)
        => draft.LinkedPropertyFinalStates.OrderBy(pair => pair.Key.Value, StringComparer.Ordinal).Select(pair => pair.Key + ":" + pair.Value).ToList();

    private static ProjectVariablesReadResult Register(double value)
    {
        var document = ProjectVariablesDocument.CreateNew();
        document.Variables = new List<ProjectVariableDocument>
        {
            new ProjectVariableDocument
            {
                VariableId = VarX,
                Name = "Peralte general",
                Type = VariableType.Length.ToString(),
                Definition = new ProjectVariableDefinitionDocument { Kind = "literal", Value = value },
            },
        };
        return ProjectVariablesReadResult.Readable(document);
    }

    private static ProfileCatalogEntry StructuralPost(SelectiveDraftEditor draft)
    {
        var post = RackHeaderPosts.Select(draft.Catalog, FrameConstruction.StructuralBolted, null, draft.PostPeralte);
        Assert.NotNull(post);
        return post;
    }

    // ------------------------------------------------------------------ P-01 (I-12)

    [Fact]
    public void ALiteralOfThePeralteCommittedInTheDraftReachesTheDocument()
    {
        // A formed rack of the drawing with a literal peralte of 3 in, opened as RACKEDITAR and the door open it: the catalogue declares the
        // peralte, so the states read carry it as a literal.
        var authored = SelectivePalletDesignDocument.From(NewDesign(), RackId, Name);
        var open = SelectiveEditorOpen.Resolve(Store.Deserialize(Store.Serialize(authored))!, ProjectVariablesReadResult.Absent());
        Assert.True(open.IsOpen, open.Error);
        Assert.Equal(LinkedPropertyEditState.Literal(3.0), open.LinkedPropertyStates[Peralte]);
        var draft = new SelectiveDraftEditor(Catalog);
        Assert.True(draft.LoadFrom(open.Design, open.LinkedPropertyStates, Name), draft.LastError);

        // The literal 3.5 committed in the draft by its writer of «Lo esencial».
        Assert.False(draft.SetRackPostPeralte(3.5).Refused);
        Assert.True(draft.Recompose(), draft.LastError);
        Assert.Equal(3.5, draft.Design!.PostPeralte);

        Assert.Equal(LinkedPropertyEditState.Literal(3.5), draft.LinkedPropertyFinalStates[Peralte]);
        var snapshot = draft.SnapshotForWrite()!;
        Assert.Equal(LinkedPropertyEditState.Literal(3.5), snapshot.LinkedPropertyFinalStates[Peralte]);
        var reconciled = LinkedPropertyReconciler.Reconcile(
            Store.Deserialize(Store.Serialize(authored))!, snapshot.Design, snapshot.LinkedPropertyFinalStates, ProjectVariablesReadResult.Absent(), RackId, Name);
        Assert.True(reconciled.IsSuccess, reconciled.Error);
        Assert.Equal(3.5, reconciled.Authored.PostPeralte);
        Assert.Equal(3.5, reconciled.Effective.PostPeralte);
        Assert.False(reconciled.Authored.HasBindingEntry(Peralte));

        // The literal committed by the linked session of the window (its confirmation puts the state in the draft) reaches it the same way.
        Assert.False(draft.SetPostPeralteSource(LinkedPropertyEditState.Literal(3.75), 3.75).Refused);
        Assert.Equal(LinkedPropertyEditState.Literal(3.75), draft.LinkedPropertyFinalStates[Peralte]);
        snapshot = draft.SnapshotForWrite()!;
        reconciled = LinkedPropertyReconciler.Reconcile(
            Store.Deserialize(Store.Serialize(authored))!, snapshot.Design, snapshot.LinkedPropertyFinalStates, ProjectVariablesReadResult.Absent(), RackId, Name);
        Assert.True(reconciled.IsSuccess, reconciled.Error);
        Assert.Equal(3.75, reconciled.Authored.PostPeralte);
    }

    // ------------------------------------------------------------------ P-12 (I-17)

    [Fact]
    public void WhileASourceGovernsThePeralteAllPostsAndSetRackPostPeralteWriteNothingAndSayWhy()
    {
        var draft = Linked();
        Assert.False(draft.SetPostPeralte(0, 5.0).Refused); // an own peralte, which «Aplicar a todos» would take away
        Assert.True(draft.Recompose(), draft.LastError);
        var json = Json(draft.Design);
        var states = States(draft);

        var all = draft.SetPeralteForAllPosts(4.0);
        var rack = draft.SetRackPostPeralte(4.0);

        Assert.True(all.Refused);
        Assert.False(all.Changed);
        Assert.Equal(GovernedByX, all.Edit.Error);
        Assert.Equal(GovernedByX, all.NoticeFor(newRack: false));
        Assert.True(rack.Refused);
        Assert.Equal(GovernedByX, rack.Error);

        // Nothing was written: the peralte of the rack, the own one and the source stay; a variable never runs «Aplicar a todos» (I-03), not
        // even with the value it gives.
        Assert.Equal(3.0, draft.PostPeralte);
        Assert.Equal(5.0, draft.PostPeralteOverride(0));
        Assert.True(draft.SetPeralteForAllPosts(3.0).Refused);
        Assert.True(draft.SetRackPostPeralte(3.0).Refused);
        Assert.True(draft.Recompose(), draft.LastError);
        Assert.Equal(json, Json(draft.Design));
        Assert.Equal(states, States(draft));

        // Without the name of the variable it says what governs it all the same.
        Assert.Equal(
            "El peralte del poste lo gobierna una variable de proyecto: para cambiarlo, cambia la variable o desvincúlalo en «Peralte del poste».",
            Linked(variableName: null).SetRackPostPeralte(4.0).Error);
    }

    [Fact]
    public void RecomposeFailsClosedWhenALinkAndThePeralteOfTheDesignDiverge()
    {
        var draft = Linked();
        var design = draft.Design;
        var system = draft.System;

        draft.PostPeralte = 4.0; // a write of the peralte that goes round the writers of the draft

        Assert.False(draft.Recompose());
        Assert.Equal(GovernedByX, draft.LastError);
        Assert.Same(design, draft.Design); // the last valid recomposition stays
        Assert.Same(system, draft.System);

        Assert.True(draft.RestoreLastValid());
        Assert.Equal(3.0, draft.PostPeralte);
        Assert.True(draft.Recompose(), draft.LastError);
        Assert.True(draft.IsLinked(Peralte));

        // The value the link gives recomposes.
        draft.PostPeralte = 3.0;
        Assert.True(draft.Recompose(), draft.LastError);
    }

    // ------------------------------------------------------------------ P-15 and P-24 site 5 (I-06)

    [Fact]
    public void ChangeHeaderTypeToStructuralWithThePeralteLinkedIsRefusedAndAsksToUnlinkFirst()
    {
        var draft = Linked();
        var memory = new RackHeaderTypeMemory();
        var structural = StructuralPost(draft);

        var refused = draft.ChangeHeaderType(FrameConstruction.StructuralBolted, structural, memory, out var none);

        Assert.True(refused.Refused);
        Assert.EndsWith(UnlinkFirst, refused.Error);
        Assert.Null(none);
        Assert.Equal(FrameConstruction.Formed, draft.HeaderConstruction);
        Assert.Equal(3.0, draft.PostPeralte);
        Assert.True(draft.Recompose(), draft.LastError);
        Assert.Equal(FrameConstruction.Formed, draft.Design!.HeaderConstruction);

        // Unlinked (its full effective stays as the literal), the same transition is admitted.
        Assert.False(draft.SetPostPeralteSource(LinkedPropertyEditState.Literal(3.0), 3.0).Refused);
        Assert.False(draft.IsLinked(Peralte));
        var admitted = draft.ChangeHeaderType(FrameConstruction.StructuralBolted, structural, memory, out var change);
        Assert.False(admitted.Refused, admitted.Error);
        Assert.Equal(structural.Id, change!.PostId);
        Assert.Equal(FrameConstruction.StructuralBolted, draft.HeaderConstruction);
        Assert.True(draft.Recompose(), draft.LastError);
        Assert.Equal(FrameConstruction.StructuralBolted, draft.Design!.HeaderConstruction);
        Assert.Equal(structural.Width, draft.Design.PostPeralte);
    }

    [Fact]
    public void ChangeHeaderTypeDecidesWithTheFormedOnlyRuleAndLeavesTheDraftUntouched()
    {
        // A formed rack of the drawing whose peralte is bound to X (3 in), opened as RACKEDITAR and the door open it.
        var authored = SelectivePalletDesignDocument.From(NewDesign(), RackId, Name);
        authored.PropertyValues = new Dictionary<string, SelectivePropertyValueDocument>
        {
            [ProjectPropertyIds.SelectivePostPeralteToken] = SelectivePropertyValueDocument.ToProjectVariable(VarX),
        };
        authored.SchemaVersion = SelectivePalletDesignDocument.PromotedSchemaVersion;
        var open = SelectiveEditorOpen.Resolve(authored, Register(3.0));
        Assert.True(open.IsOpen, open.Error);
        var draft = new SelectiveDraftEditor(Catalog);
        Assert.True(draft.LoadFrom(open.Design, open.LinkedPropertyStates, Name), draft.LastError);
        Assert.True(draft.IsLinked(Peralte));

        var memory = new RackHeaderTypeMemory();
        var structural = StructuralPost(draft);
        var postId = draft.PostId;
        var json = Json(draft.Design);
        var system = draft.System;
        var states = States(draft);

        var edit = draft.ChangeHeaderType(FrameConstruction.StructuralBolted, structural, memory, out var change);

        // The reason is the one of the rule, for the construction asked and the link of the draft, and it asks to unlink first.
        var reason = SelectiveFormedOnlyBinding.Refusal(FrameConstruction.StructuralBolted, linked: true);
        Assert.NotNull(reason);
        Assert.True(edit.Refused);
        Assert.Equal(reason + UnlinkFirst, edit.Error);
        Assert.Null(change);

        // Construction, post, peralte, states, design and system untouched.
        Assert.Equal(FrameConstruction.Formed, draft.HeaderConstruction);
        Assert.Equal(postId, draft.PostId);
        Assert.Equal(3.0, draft.PostPeralte);
        Assert.Equal(states, States(draft));
        Assert.Equal(json, Json(draft.Design));
        Assert.Same(system, draft.System);

        // The memory of the types was not touched: coming back to formed from structural finds nothing kept for the formed type.
        var formed = RackHeaderPosts.Select(draft.Catalog, FrameConstruction.Formed, postId, 3.0);
        var back = memory.Choose(draft.Catalog, FrameConstruction.StructuralBolted, structural.Id, structural.Width, FrameConstruction.Formed, formed);
        Assert.DoesNotContain("Son los que el rack tenía con este tipo.", back.Notice);

        // The rule admits the formed type with the link.
        Assert.Null(SelectiveFormedOnlyBinding.Refusal(FrameConstruction.Formed, linked: true));
        var kept = draft.ChangeHeaderType(FrameConstruction.Formed, formed, new RackHeaderTypeMemory(), out _);
        Assert.False(kept.Refused, kept.Error);
        Assert.True(draft.IsLinked(Peralte));
        Assert.Equal(3.0, draft.PostPeralte);
        Assert.True(draft.Recompose(), draft.LastError);
    }

    // ------------------------------------------------------------------ support of P-22 and P-30 (not in the map): the transport of §6.1

    // Proposal V5 §6.1, «Transporte»: SelectiveDesignRead.Opening → the draft (private) → SelectiveDraftSnapshot.Opening →
    // SelectiveDoorWrite.Opening. The draft carries the observation of the opening untouched; one with none gives null.
    [Fact]
    public void TheObservationOfTheOpeningReachesTheSnapshotIntactAndADraftWithoutOneGivesNull()
    {
        // A formed rack of the drawing whose peralte is bound to X (3 in), opened and observed as the door reads it.
        var authored = SelectivePalletDesignDocument.From(NewDesign(), RackId, Name);
        authored.PropertyValues = new Dictionary<string, SelectivePropertyValueDocument>
        {
            [ProjectPropertyIds.SelectivePostPeralteToken] = SelectivePropertyValueDocument.ToProjectVariable(VarX),
        };
        authored.SchemaVersion = SelectivePalletDesignDocument.PromotedSchemaVersion;
        var open = SelectiveEditorOpen.Resolve(authored, Register(3.0));
        Assert.True(open.IsOpen, open.Error);
        var observation = SelectiveOpeningObservation.Observe(open);
        Assert.NotNull(observation);
        Assert.True(observation.TryGet(Peralte, out var observed));
        Assert.Equal(new SelectiveObservedProperty(LinkedPropertyEditState.Reference(3.0, VariableId.Parse(VarX)), 3.0), observed);
        var expected = SelectiveOpeningObservation.Observe(SelectiveEditorOpen.Resolve(authored, Register(3.0)));

        var draft = new SelectiveDraftEditor(Catalog);
        Assert.True(draft.LoadFrom(open.Design, open.LinkedPropertyStates, Name), draft.LastError);
        draft.SetOpening(observation);

        // It reaches the snapshot as it was handed: the same object, equal to a fresh observation of the same opening.
        Assert.Same(observation, draft.SnapshotForWrite()!.Opening);
        Assert.Equal(expected, draft.SnapshotForWrite()!.Opening);

        // Edits of the draft and its reloads («Descartar», a design taken as an edit) do not touch it: it is of the opening.
        Assert.False(draft.SetPostPeralte(0, 3.25).Refused);
        Assert.True(draft.Recompose(), draft.LastError);
        Assert.Same(observation, draft.SnapshotForWrite()!.Opening);
        Assert.True(draft.LoadFrom(open.Design, open.LinkedPropertyStates, Name), draft.LastError);
        Assert.Same(observation, draft.SnapshotForWrite()!.Opening);

        // The same method replaces it (the renewal of §6.3, the window's) and clears it.
        var literal = SelectiveEditorOpen.Resolve(
            Store.Deserialize(Store.Serialize(SelectivePalletDesignDocument.From(NewDesign(), RackId, Name)))!, ProjectVariablesReadResult.Absent());
        var renewed = SelectiveOpeningObservation.Observe(literal);
        Assert.NotNull(renewed);
        draft.SetOpening(renewed);
        Assert.Same(renewed, draft.SnapshotForWrite()!.Opening);
        draft.SetOpening(null);
        Assert.Null(draft.SnapshotForWrite()!.Opening);

        // A new rack and a copy of «Duplicar» (a new draft loaded with no states, as CreateSelectiveDraft does) have none.
        var created = SelectiveDraftEditor.CreateNew(Catalog);
        Assert.Null(created.SnapshotForWrite()!.Opening);
        var copy = new SelectiveDraftEditor(Catalog);
        Assert.True(copy.LoadFrom(draft.SnapshotForWrite()!.Design, null, Name + " (copia)", null), copy.LastError);
        Assert.Null(copy.SnapshotForWrite()!.Opening);
    }

    // ------------------------------------------------------------------ P-43 (I-07, I-14)

    [Fact]
    public void SetPostPeralteSourceIsAtomicAndARefusalChangesNeitherSourceLiteralDesignNorSystem()
    {
        var draft = Linked(SplitDesign(rest: 0.6));
        var design = draft.Design;
        var system = draft.System;
        var states = States(draft);

        // Refused: a value that is not a number greater than zero, and a peralte that leaves F1 with no room (0.6 in at 3 in).
        var refusals = new[]
        {
            draft.SetPostPeralteSource(LinkedPropertyEditState.Literal(-1.0), -1.0),
            draft.SetPostPeralteSource(LinkedPropertyEditState.Reference(3.0, VariableId.Parse(VarY)), double.NaN),
            draft.SetPostPeralteSource(LinkedPropertyEditState.Reference(3.0, VariableId.Parse(VarY)), 4.0),
            draft.SetPostPeralteSource(LinkedPropertyEditState.Literal(4.0), 4.0),
        };

        Assert.All(refusals, edit => Assert.True(edit.Refused));
        Assert.Equal(SelectiveDraftEditor.InvalidAllPostsPeralteText, refusals[0].Error);
        Assert.Equal(SelectiveDraftEditor.InvalidAllPostsPeralteText, refusals[1].Error);
        Assert.StartsWith("No se aplicó el peralte de 4 in: el medio frente de F1 dejaría de caber", refusals[2].Error);
        Assert.Equal(refusals[2].Error, refusals[3].Error);
        Assert.Equal(states, States(draft));
        Assert.True(draft.IsLinked(Peralte));
        Assert.Equal(3.0, draft.PostPeralte);
        Assert.Same(design, draft.Design);
        Assert.Same(system, draft.System);
        Assert.Null(draft.LastError);

        // Admitted: source, literal, design and system change together. Another variable that gives 3.5 in (0.1 in left in F1)...
        var other = LinkedPropertyEditState.Reference(3.0, VariableId.Parse(VarY));
        Assert.False(draft.SetPostPeralteSource(other, 3.5).Refused);
        Assert.Equal(other, draft.LinkedPropertyFinalStates[Peralte]);
        Assert.Equal(3.5, draft.PostPeralte);
        Assert.Equal(3.5, draft.Design!.PostPeralte);
        Assert.Equal(3.5, SelectivePostGeometry.PostPeralteAt(draft.System!, 1));
        Assert.NotSame(system, draft.System);
        Assert.Equal(0.1, FitOfF1(draft).Remainder, 6);

        // ...and a literal: the source goes, the value stays the full one.
        Assert.False(draft.SetPostPeralteSource(LinkedPropertyEditState.Literal(3.25), 3.25).Refused);
        Assert.False(draft.IsLinked(Peralte));
        Assert.Equal(LinkedPropertyEditState.Literal(3.25), draft.LinkedPropertyFinalStates[Peralte]);
        Assert.Equal(3.25, draft.Design!.PostPeralte);

        // A link on a structural rack is refused with the formed-only rule, and the structural rack stays as it was.
        var structural = SelectiveDraftEditor.CreateNew(Catalog);
        Assert.False(structural.ChangeHeaderType(FrameConstruction.StructuralBolted, StructuralPost(structural), null, out _).Refused);
        Assert.True(structural.Recompose(), structural.LastError);
        var width = structural.PostPeralte;
        var edit = structural.SetPostPeralteSource(LinkedPropertyEditState.Reference(width, VariableId.Parse(VarX)), width);
        Assert.True(edit.Refused);
        Assert.Equal(SelectiveFormedOnlyBinding.RefusalText, edit.Error);
        Assert.False(structural.IsLinked(Peralte));
        Assert.Equal(FrameConstruction.StructuralBolted, structural.HeaderConstruction);
    }

    [Fact]
    public void RestoreLastValidAlsoRestoresTheLinkedStatesOfTheLastValidRecomposition()
    {
        var draft = Linked(SplitDesign(rest: 0.6));
        var opened = States(draft);
        var json = Json(draft.Design);

        // The write path of the window: the guard of the splits before the gesture; the gesture unlinks the peralte (its full effective as
        // the literal) and gives P1 an own peralte that leaves F1 with no room; the guard takes the last valid recomposition back to the one
        // of before the gesture, and RestoreLastValid puts every input back, the linked states included.
        var guard = draft.GuardSplits();
        Assert.False(draft.SetPostPeralteSource(LinkedPropertyEditState.Literal(3.0), 3.0).Refused);
        Assert.Equal(LinkedPropertyEditState.Literal(3.0), draft.LinkedPropertyFinalStates[Peralte]);
        Assert.False(draft.SetPostPeralte(0, 4.0).Refused);
        Assert.True(draft.Recompose(), draft.LastError);
        Assert.False(draft.KeepTheSplits(guard));

        Assert.True(draft.RestoreLastValid());

        Assert.Equal(opened, States(draft));
        Assert.True(draft.IsLinked(Peralte));
        Assert.Null(draft.PostPeralteOverride(0));
        Assert.Equal(json, Json(draft.Design));
        Assert.True(draft.Recompose(), draft.LastError);
        Assert.Equal(opened, States(draft));
        Assert.Equal(json, Json(draft.Design));
    }
}
