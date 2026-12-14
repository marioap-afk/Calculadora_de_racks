#nullable enable
using System;
using System.Collections.Generic;
using System.Linq;
using RackCad.Application.Persistence;
using RackCad.Application.ProjectVariables;
using RackCad.Application.Systems.Selective;
using RackCad.Application.Systems.Shared;
using RackCad.Application.VentanaRackCad;
using RackCad.Application.Workspace;
using RackCad.Domain.Systems.Selective;
using Xunit;
using static RackCad.Tests.PostPeralteCommitFixture;
using Family = RackCad.Tests.SelectiveFamilyDraftFixture;

namespace RackCad.Tests;

// I-74 Lote 03 G3 (Proposal V3 §§3, 4.3, 6.1, 6.2; P-L03-13, 31, 33, 39, 42; CD-L03-107, 112, 113): the rows of a family in the draft. The value
// lives in the selection that governs, the link in the states; the element and its link go and come back together, and nothing that is not
// the panel changes what a link governs. X governs the measure of each test.
public class SelectiveLinkedFamilyDraftTests
{
    private static readonly VariableId VarX = VariableId.Parse(X);

    private static SelectiveDesignRead ReadOf(SelectivePalletDesignDocument drawn, double x)
    {
        var read = RackDoorRules.AnswerForSelectiveOpen(1, RackA, RackEmbedDocument.KindSelective, Family.Json(drawn), Read(Registry(x)), Family.Context);
        Assert.True(read.Opens, read.Reason);
        return read;
    }

    private static bool Load(SelectiveDraftEditor draft, SelectiveDesignRead read)
        => draft.LoadFrom(read.EffectiveDesign(), read.LinkedPropertyStates, read.Name, read.LinkedVariableNames);

    /// <summary>The draft of a rack of the drawing, as the window opens it.</summary>
    private static SelectiveDraftEditor Open(SelectivePalletDesignDocument drawn, double x = 6.0)
    {
        var read = ReadOf(drawn, x);
        var draft = new SelectiveDraftEditor(Family.Context);
        draft.SetOpening(read.Opening);
        Assert.True(Load(draft, read), draft.LastError);
        return draft;
    }

    private static SelectivePalletDesignDocument LinkedTope() => Family.Linked(Family.Design(saque: 4.0, Family.Tope));

    /// <summary>An edit of the safety of the draft, as the panel makes it: over a copy, and the whole list goes back.</summary>
    private static void Edit(SelectiveDraftEditor draft, Action<List<SelectiveSafetySelection>> change)
    {
        var safety = draft.CopySafety().ToList();
        change(safety);
        draft.ReplaceSafety(safety);
    }

    private static void SetVariant(SelectiveDraftEditor draft, string? elementId)
        => Edit(draft, safety => RackCadSafetyEdit.SetVariant(safety, Family.Catalog, SelectiveSafetyDefaults.TopeType, elementId, RackCadSafetySystem.Selective, 3));

    /// <summary>Why the draft does not take the source, also when it throws; null when it takes it.</summary>
    private static string? Refusal(SelectiveDraftEditor draft, PropertyId property, LinkedPropertyEditState state, double effective)
    {
        string? error = null;
        var thrown = Record.Exception(() => error = draft.SetLinkedSource(property, state, effective).Error);
        return thrown?.Message ?? error;
    }

    private static string Safety(SelectiveDraftEditor draft)
    {
        var design = new SelectivePalletDesign();
        foreach (var selection in draft.CopySafety()) design.SafetySelections.Add(selection);
        return System.Text.Json.JsonSerializer.Serialize(SelectivePalletDesignDocument.From(design, null, null).SafetySelections);
    }

    /// <summary>«Actualizar»: the plan of the door and the reconciliation of the command; what the drawing is left with.</summary>
    private static SelectivePalletDesignDocument Written(SelectiveDraftEditor draft, SelectivePalletDesignDocument drawn, double x = 6.0)
    {
        var photo = draft.SnapshotForWrite()!;
        var plan = RackDoorRules.PlanSelectiveApply(RackEmbedDocument.KindSelective, Family.Json(drawn), Read(Registry(x)),
            new SelectiveDoorWrite(2, new SessionId(1), RackA, photo.Name, photo.Design, photo.System, photo.LinkedPropertyFinalStates, Opening: photo.Opening), Family.Context);
        Assert.True(plan.CanWrite, plan.Reason);
        var done = LinkedPropertyReconciler.Reconcile(plan.Saved, photo.Design, photo.LinkedPropertyFinalStates, Read(Registry(x)), RackA, photo.Name, Family.Context);
        Assert.True(done.IsSuccess, done.Error);
        return done.Authored;
    }

    // ------------------------------------------------------------------ linking

    [Fact]
    public void AFamilyRowIsLinkedInTheDraftAndGovernsItsElement()
    {
        var draft = Open(Family.Drawn(Family.Design(saque: 4.0)));
        Assert.Null(draft.EffectiveOf(Family.Saque));
        SetVariant(draft, Family.Tope);
        Assert.True(draft.Recompose(), draft.LastError);

        var link = LinkedPropertyEditState.Reference(3.0, VarX);
        Assert.Null(Refusal(draft, Family.Saque, link, 6.0));

        Assert.Equal(6.0, draft.EffectiveOf(Family.Saque));
        Assert.Equal(6.0, draft.CopySafety().Single().TopeSaque);
        Assert.Equal(6.0, draft.Design!.SafetySelections.Single().TopeSaque);
        Assert.Equal(6.0, draft.System!.SafetySelections.Single().TopeSaque);
        Assert.Equal(link, draft.LinkedPropertyFinalStates[Family.Saque]);

        // Its name is masculine, and its fields are those of its family, in their order.
        Assert.Equal("Lo gobierna una variable de proyecto: en esta ventana es de solo lectura.", draft.LinkedReadOnlyReason(Family.Saque));
        Assert.Equal(new[] { Family.Saque }, draft.FamilyFields(SelectiveSafetyDefaults.TopeType).Select(field => field.Property));
        Assert.Equal(new[] { Family.First, Family.Length }, draft.FamilyFields(SelectiveSafetyDefaults.DesviadorType).Select(field => field.Property));
        Assert.Empty(draft.FamilyFields(SelectiveSafetyDefaults.BotaType));
    }

    [Theory]
    [InlineData("out of the domain")]
    [InlineData("a recomposition that fails")]
    [InlineData("no element")]
    public void ARefusedSourceLeavesTheElementAsItWas(string cause)
    {
        var design = Family.Design(saque: 4.0, cause == "no element" ? Family.Tope : Family.Desviador);
        if (cause != "no element") design.SafetySelections.Single().DesviadorLongitud = 10.5; // inherited: it draws 18 and it stays 10.5
        var draft = Open(Family.Drawn(design));
        if (cause == "a recomposition that fails") draft.PostId = "UN_POSTE_QUE_NO_EXISTE";
        var (safety, before, finals) = (Safety(draft), draft.Design, draft.LinkedPropertyFinalStates);

        var refusal = Refusal(draft, Family.Length, LinkedPropertyEditState.Reference(18.0, VarX), cause == "out of the domain" ? 11.0 : 12.0);

        Assert.Equal(cause switch
        {
            "out of the domain" => "Longitud de prueba: debe ser un entero par mayor de 8.",
            "no element" => "El vínculo de «Longitud de prueba» no tiene a qué aplicarse: el rack no tiene ningún desviador.",
            _ => "Selecciona un poste.",
        }, refusal);
        Assert.Equal(safety, Safety(draft));
        Assert.Same(before, draft.Design);
        Assert.False(draft.IsLinked(Family.Length));
        Assert.Equal(finals, draft.LinkedPropertyFinalStates);
    }

    [Fact]
    public void ChangingTheVariantKeepsTheLink()
    {
        var drawn = Family.Drawn(Family.Design(saque: 4.0, Family.Tope));
        var draft = Open(drawn);
        var link = LinkedPropertyEditState.Reference(4.0, VarX);
        Assert.Null(Refusal(draft, Family.Saque, link, 6.0));

        SetVariant(draft, Family.OtherTope);
        Assert.True(draft.Recompose(), draft.LastError);

        Assert.True(draft.IsLinked(Family.Saque));
        Assert.Equal((Family.OtherTope, 6.0), (draft.Design!.SafetySelections.Single().ElementId, draft.Design.SafetySelections.Single().TopeSaque));
        var written = Written(draft, drawn);
        Assert.Equal(X, written.PropertyValues[Family.SaqueToken].VariableId);
        Assert.Equal((Family.OtherTope, 4.0), (written.SafetySelections.Single().ElementId, written.SafetySelections.Single().TopeSaque));
    }

    // ------------------------------------------------------------------ writing

    [Theory]
    [InlineData(10.5)]
    [InlineData(null)]
    public void WritingWithoutTouchingKeepsTheFrozenValueFromTheWindow(double? frozen)
    {
        var drawn = Family.Linked(Family.Design(saque: 4.0, Family.Desviador), Family.Length);
        drawn.SafetySelections.Single().DesviadorLongitud = frozen;
        var draft = Open(drawn, x: 12.0);
        Assert.Equal(12.0, draft.Design!.SafetySelections.Single().DesviadorLongitud);

        var written = Written(draft, drawn, x: 12.0);

        Assert.Equal(frozen, written.SafetySelections.Single().DesviadorLongitud);
        Assert.Equal(X, written.PropertyValues[Family.Length.Value].VariableId);
    }

    // A copy that goes back to its base (literal) with «Descartar» keeps the document it was copied with, whose link nobody sees (CD-L03-107).
    [Theory]
    [InlineData("insert", true)]
    [InlineData("insert", false)]
    [InlineData("duplicate", true)]
    [InlineData("duplicate", false)]
    public void ADiscardedCopyDoesNotKeepAHiddenLink(string then, bool baseHasTheElement)
    {
        var register = Read(Registry(6.0, y: 5.0));
        var copied = LinkedTope();
        var draft = new SelectiveDraftEditor(Family.Context);
        draft.SetCarrier(copied);
        Assert.True(draft.LoadFrom(baseHasTheElement ? Family.Design(saque: 6.0, Family.Tope) : Family.Design(saque: 6.0), null, null), draft.LastError);
        Assert.False(draft.IsLinked(Family.Saque));

        // Another measure is linked, so the insertion is sealed over that document.
        if (then == "insert")
            Assert.Null(Refusal(draft, ProjectPropertyIds.SelectivePalletTolerance, LinkedPropertyEditState.Reference(4.0, VariableId.Parse(Y)), 5.0));
        var photo = draft.SnapshotForWrite()!;

        SelectivePalletDesignDocument document;
        if (then == "insert")
        {
            var plan = SelectiveDoorInsertion.PlanNewRack(
                new SelectiveDoorWrite(3, new SessionId(1), RackA, string.Empty, photo.Design, photo.System, photo.LinkedPropertyFinalStates,
                    new[] { RackViewAddress.Fondo(0) }, NewRack: true, Carrier: photo.Carrier, Products: photo.Products),
                false, Family.Context, register, "Selectivo 1");
            Assert.True(plan.CanInsert, plan.Reason);
            document = new SelectivePalletDesignStore().Deserialize(plan.SealedJson);
            Assert.Equal(Y, document.PropertyValues[ToleranceToken].VariableId);
        }
        else
        {
            var plan = SelectiveDoorInsertion.PlanCopy(photo, RackB, null, register, Family.Context);
            Assert.True(plan.CanCopy, plan.Reason);
            document = plan.Document;
        }

        Assert.False(document.HasBindingEntry(Family.Saque));
        Assert.Equal(baseHasTheElement ? new double?[] { 6.0 } : Array.Empty<double?>(), document.SafetySelections.Select(piece => piece.TopeSaque));
    }

    // ------------------------------------------------------------------ taking the element out

    [Fact]
    public void RemovingTheElementRetiresItsLinkAtOnce()
    {
        var drawn = LinkedTope();
        var draft = Open(drawn);
        Assert.True(draft.IsLinked(Family.Saque));

        SetVariant(draft, null);

        Assert.False(draft.IsLinked(Family.Saque));
        Assert.Null(draft.LinkedReadOnlyReason(Family.Saque));
        Assert.Null(draft.EffectiveOf(Family.Saque));
        Assert.True(draft.Recompose(), draft.LastError);
        Assert.True(draft.LinkedPropertyFinalStates[Family.Saque].IsAbsent);
        var written = Written(draft, drawn);
        Assert.False(written.HasBindingEntry(Family.Saque));
        Assert.Empty(written.SafetySelections);
    }

    // A piece the catalogue does not know behind the tope does not hinder its link, and the rack opens. Without the tope nobody can say whether
    // the rack has one (undetermined, with no piece of the family): the user took it out here, so its link leaves with it.
    [Fact]
    public void RemovingItBeforeAPieceTheCatalogueDoesNotKnowRetiresItsLink()
    {
        var drawn = Family.Linked(Family.Design(saque: 4.0, Family.Tope, Family.Bota));
        var unknown = drawn.SafetySelections[1];
        (unknown.ElementId, unknown.Quantity, unknown.Side, unknown.DesviadorLongitud) = ("PIEZA_QUE_SALIO_DEL_CATALOGO", 7, (int)SafetySide.Left, 10.5);
        var asItWas = System.Text.Json.JsonSerializer.Serialize(unknown);
        var draft = Open(drawn);
        Assert.Equal(6.0, draft.EffectiveOf(Family.Saque));

        SetVariant(draft, null);
        Assert.True(draft.Recompose(), draft.LastError);

        var at = SelectiveLinkedValues.Locate(Family.Context.Properties.Ordered().Single(row => row.PropertyId == Family.Saque), draft.Design, Family.Context);
        Assert.Equal((SelectiveLinkedTargetState.Undetermined, -1), (at.State, at.Index));
        Assert.True(draft.LinkedPropertyFinalStates[Family.Saque].IsAbsent);
        var written = Written(draft, drawn);
        Assert.False(written.HasBindingEntry(Family.Saque));
        Assert.Equal(asItWas, System.Text.Json.JsonSerializer.Serialize(written.SafetySelections.Single()));
    }

    [Fact]
    public void PuttingItBackGivesTheDefaultsWithoutALink()
    {
        var drawn = LinkedTope();
        var draft = Open(drawn);

        SetVariant(draft, null);
        Assert.True(draft.Recompose(), draft.LastError);
        SetVariant(draft, Family.Tope);
        Assert.True(draft.Recompose(), draft.LastError);

        Assert.False(draft.IsLinked(Family.Saque));
        Assert.Equal(3.0, draft.EffectiveOf(Family.Saque));
        Assert.Equal(LinkedPropertyEditState.Literal(3.0), draft.LinkedPropertyFinalStates[Family.Saque]);
        var written = Written(draft, drawn);
        Assert.False(written.HasBindingEntry(Family.Saque));
        Assert.Equal(3.0, written.SafetySelections.Single().TopeSaque);
    }

    [Theory]
    [InlineData("discard")]
    [InlineData("roll back")]
    public void DiscardingOrRollingBackBringsTheLinkBack(string how)
    {
        var drawn = LinkedTope();
        var draft = Open(drawn);
        SetVariant(draft, null);

        if (how == "discard")
        {
            Assert.True(draft.Recompose(), draft.LastError);
            Assert.True(Load(draft, ReadOf(drawn, 6.0)), draft.LastError);
        }
        else
        {
            Assert.True(draft.RestoreLastValid());
        }

        Assert.Contains("gobierna la variable de proyecto «Peralte»", draft.LinkedReadOnlyReason(Family.Saque));
        Assert.True(draft.Recompose(), draft.LastError);
        Assert.Equal(6.0, draft.Design!.SafetySelections.Single().TopeSaque);
        Assert.Equal(LinkedPropertyEditState.Reference(4.0, VarX), draft.LinkedPropertyFinalStates[Family.Saque]);
        Assert.Equal(Family.Json(drawn), Family.Json(Written(draft, drawn)));
    }

    // The draft leaves out a piece that neither draws nor counts: its link has nothing to apply to, and it is not written in silence.
    [Fact]
    public void ALinkedElementThatDoesNotDrawFailsClosed()
    {
        var drawn = LinkedTope();
        (drawn.SafetySelections.Single().Quantity, drawn.SafetySelections.Single().Side) = (0, (int)SafetySide.None);
        var draft = new SelectiveDraftEditor(Family.Context);

        Assert.False(Load(draft, ReadOf(drawn, 6.0)));

        Assert.Equal("El vínculo de «Saque de prueba» no tiene a qué aplicarse: el rack no tiene ningún tope.", draft.LastError);
        Assert.Null(draft.SnapshotForWrite());
    }

    [Fact]
    public void ARackThatNeverHadTheElementDeclaresNothing()
    {
        var draft = Open(Family.Drawn(Family.Design(saque: 4.0)));
        Assert.DoesNotContain(Family.Saque, draft.LinkedPropertyFinalStates.Keys);

        SetVariant(draft, Family.Tope);
        SetVariant(draft, null);
        Assert.True(draft.Recompose(), draft.LastError);

        // Those of the rack, measures, yes/no (I-74 Lote 06) and choices (Lote 07); none of a family the rack does not have.
        Assert.Equal(
            new[] { ProjectPropertyIds.SelectivePalletTolerance, ProjectPropertyIds.SelectivePostPeralte, ProjectPropertyIds.SelectiveVerticalClearance }
                .Concat(SelectiveYesNoProperties.OfTheRack).Concat(new[] { SelectiveChoiceProperties.Post, SelectiveChoiceProperties.Dimensions })
                .Concat(LinkedPropertyContractCases.NumberRackTokens.Select(PropertyId.Parse)) // and its numbers (Lote 08)
                .OrderBy(property => property.Value, StringComparer.Ordinal),
            draft.LinkedPropertyFinalStates.Keys.OrderBy(property => property.Value, StringComparer.Ordinal));
    }

    // ------------------------------------------------------------------ «Editar seguridad…»

    [Theory]
    [InlineData("nothing", false)]
    [InlineData("another thing", false)]
    [InlineData("the variant", false)]
    [InlineData("the measure", true)]
    [InlineData("the element", true)]
    public void TheSafetyDialogCannotChangeWhatALinkGoverns(string change, bool refused)
    {
        var draft = Open(LinkedTope());
        var result = draft.CopySafety().ToList();
        switch (change)
        {
            case "another thing": result[0].TopeFrontal = !result[0].TopeFrontal; result.Add(Family.Fresh(Family.Bota)); break;
            case "the variant": result[0].ElementId = Family.OtherTope; break;
            case "the measure": result[0].TopeSaque = 5.0; break;
            case "the element": result.Clear(); break;
        }

        var refusal = draft.SafetyEditRefusal(result);

        Assert.Equal(refused, refusal != null);
        Assert.Equal(6.0, draft.CopySafety().Single().TopeSaque); // asking changes nothing
        if (!refused) return;
        Assert.Contains("el saque de prueba", refusal);
        Assert.Contains("No se aplicó nada", refusal);
        Assert.EndsWith("Eso se hace en «Extremos y seguridad».", refusal);

        // Without its link the dialog writes as always.
        Assert.Null(Refusal(draft, Family.Saque, LinkedPropertyEditState.Literal(6.0), 6.0));
        Assert.Null(draft.SafetyEditRefusal(result));
    }

    [Fact]
    public void AnEffectiveOfManyDecimalsIsNotAChange()
    {
        const double exact = 6.123456789012345;
        var draft = Open(LinkedTope(), x: exact);
        var result = draft.CopySafety().ToList();

        Assert.Null(draft.SafetyEditRefusal(result));
        result[0].TopeSaque = Math.Round(exact, 6);
        Assert.NotNull(draft.SafetyEditRefusal(result));
    }
}
