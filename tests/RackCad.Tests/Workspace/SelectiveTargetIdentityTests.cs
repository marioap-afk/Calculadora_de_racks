#nullable enable
using System;
using System.Collections.Generic;
using System.Linq;
using RackCad.Application.Catalogs;
using RackCad.Application.Persistence;
using RackCad.Application.ProjectVariables;
using RackCad.Application.Systems.Selective;
using RackCad.Application.VentanaRackCad;
using RackCad.Domain.Systems.Selective;
using Xunit;
using static RackCad.Tests.PostPeralteCommitFixture;
using Family = RackCad.Tests.SelectiveFamilyDraftFixture;

namespace RackCad.Tests;

// I-74 Lote 03 G3 (Proposal V3 §§2.2, 6.1; P-L03-38): what a row applies to is part of what the window observed when it opened the rack. An element
// the user adds or changes here is written; one that changed in the drawing is refused, also when its number is the same.
public class SelectiveTargetIdentityTests
{
    private const string ChangedInTheDrawing = "El vínculo de la propiedad «" + Family.SaqueToken + "» cambió en el dibujo desde que se abrió el rack aquí: no se escribió nada.";

    private static readonly LinkedPropertyEditState LinkedSaque = LinkedPropertyEditState.Reference(4.0, VariableId.Parse(X));

    private static Dictionary<PropertyId, LinkedPropertyEditState> Finals(LinkedPropertyEditState? saque = null)
        => saque == null ? new() : new() { [Family.Saque] = saque };

    /// <summary>What the window observes of <paramref name="drawn"/>, with X = <paramref name="x"/>.</summary>
    private static SelectiveOpeningObservation Observed(SelectivePalletDesignDocument drawn, double x = 6.0, SelectiveLinkedContext? context = null)
    {
        context ??= Family.Context;
        var open = SelectiveEditorOpen.Resolve(drawn, Read(Registry(x)), context);
        Assert.True(open.IsOpen, open.Error);
        return SelectiveOpeningObservation.Observe(open, context);
    }

    /// <summary>What the door answers to the write of <paramref name="edited"/> over what the drawing holds now.</summary>
    private static SelectiveApplyPlan Plan(SelectivePalletDesignDocument now, SelectiveOpeningObservation opening, SelectivePalletDesign edited,
        IReadOnlyDictionary<PropertyId, LinkedPropertyEditState> finals, SelectiveLinkedContext? context = null)
        => RackDoorRules.PlanSelectiveApply(RackEmbedDocument.KindSelective, Family.Json(now), Read(Registry(6.0)),
            new SelectiveDoorWrite(2, new RackCad.Application.Workspace.SessionId(1), RackA, string.Empty, edited, RackDoorRules.ResolveCopy(edited, Family.Catalog), finals,
                Opening: opening),
            context ?? Family.Context);

    private static SelectivePalletDesignDocument Reconciled(SelectiveApplyPlan plan, SelectivePalletDesign edited, IReadOnlyDictionary<PropertyId, LinkedPropertyEditState> finals)
    {
        Assert.True(plan.CanWrite, plan.Reason);
        var done = LinkedPropertyReconciler.Reconcile(plan.Saved, edited, finals, Read(Registry(6.0)), RackA, null, Family.Context);
        Assert.True(done.IsSuccess, done.Error);
        return done.Authored;
    }

    private static void AssertRefused(SelectiveApplyPlan plan, string reason)
    {
        Assert.False(plan.CanWrite, "A refusal was expected and it was planned.");
        Assert.Null(plan.Saved);
        Assert.Contains(reason, plan.Reason);
    }

    // ------------------------------------------------------------------ the observation

    [Theory]
    [InlineData("a row of the rack")]
    [InlineData("present")]
    [InlineData("absent")]
    [InlineData("undetermined")]
    [InlineData("no products")]
    public void TheObservationHasOneEntryPerRowWithItsTarget(string target)
    {
        var drawn = target switch
        {
            "present" => Family.Linked(Family.Design(saque: 4.0, Family.Tope)),
            "undetermined" => Family.Drawn(Family.Design(saque: 4.0, Family.Bota)),
            "no products" => Family.Drawn(Family.Design(saque: 4.0, Family.Tope)),
            _ => Family.Drawn(Family.Design(saque: 4.0)),
        };
        if (target == "undetermined") drawn.SafetySelections[0].ElementId = "PIEZA_QUE_SALIO_DEL_CATALOGO";
        var context = target == "no products" ? Family.With(new RackCatalog { PostProfiles = Family.Catalog.PostProfiles }) : Family.Context;

        var observation = Observed(drawn, context: context);

        var property = target == "a row of the rack" ? ProjectPropertyIds.SelectivePalletTolerance : Family.Saque;
        Assert.True(observation.TryGet(property, out var seen), "The observation has no entry for " + property);
        var expected = target switch
        {
            "a row of the rack" => (LinkedPropertyEditState.Literal(4.0), (double?)4.0, SelectiveLinkedTargetState.Present, (string?)null),
            "present" => (LinkedSaque, 6.0, SelectiveLinkedTargetState.Present, Family.Tope),
            "absent" => (LinkedPropertyEditState.Absent, null, SelectiveLinkedTargetState.Absent, null),
            "undetermined" => (LinkedPropertyEditState.Absent, null, SelectiveLinkedTargetState.Undetermined, null),
            _ => (LinkedPropertyEditState.Absent, null, SelectiveLinkedTargetState.NoProducts, null),
        };
        Assert.Equal(expected, (seen.State, seen.Effective, seen.Target.State, seen.Target.ElementId));
        Assert.Equal(target is "absent" or "undetermined" or "no products", seen.State.IsAbsent);
        Assert.NotEqual(LinkedPropertyEditState.Literal(0.0), LinkedPropertyEditState.Absent);
        Assert.Equal(context.Properties.Ordered().Select(row => row.PropertyId), observation.Properties);
    }

    // ------------------------------------------------------------------ what the user changes here

    [Fact]
    public void AnElementAddedInTheDraftIsLinkedAndWritten()
    {
        var drawn = Family.Drawn(Family.Design(saque: 4.0));
        var edited = Family.Design(saque: 6.0, Family.Tope);
        var finals = Finals(LinkedSaque);

        var written = Reconciled(Plan(drawn, Observed(drawn), edited, finals), edited, finals);

        Assert.Equal(X, written.PropertyValues[Family.SaqueToken].VariableId);
        Assert.Equal(4.0, written.SafetySelections.Single().TopeSaque);
    }

    [Fact]
    public void ReplacingTheVariantInTheDraftWritesAndKeepsTheLink()
    {
        var drawn = Family.Linked(Family.Design(saque: 4.0, Family.Tope));
        var edited = Family.Design(saque: 6.0, Family.OtherTope);
        var finals = Finals(LinkedSaque);

        var written = Reconciled(Plan(drawn, Observed(drawn), edited, finals), edited, finals);

        Assert.Equal(X, written.PropertyValues[Family.SaqueToken].VariableId);
        Assert.Equal((Family.OtherTope, 4.0), (written.SafetySelections.Single().ElementId, written.SafetySelections.Single().TopeSaque));
    }

    // ------------------------------------------------------------------ what changed in the drawing

    [Fact]
    public void ReplacingTheElementInTheDrawingIsRefused()
    {
        var opened = Family.Linked(Family.Design(saque: 4.0, Family.Tope));
        var now = Family.Linked(Family.Design(saque: 4.0, Family.OtherTope)); // the same link, the same literal and the same value in force

        AssertRefused(Plan(now, Observed(opened), Family.Design(saque: 6.0, Family.Tope), Finals(LinkedSaque)), ChangedInTheDrawing);
    }

    [Fact]
    public void AnElementLinkedInTheDrawingMeanwhileIsNamed()
    {
        var opened = Family.Drawn(Family.Design(saque: 4.0));
        var now = Family.Linked(Family.Design(saque: 4.0, Family.Tope));

        AssertRefused(Plan(now, Observed(opened), Family.Design(saque: 4.0), Finals()), ChangedInTheDrawing);
    }

    [Fact]
    public void ASecondElementInTheDrawingIsRefused()
    {
        var opened = Family.Linked(Family.Design(saque: 4.0, Family.Tope));
        var now = Family.Linked(Family.Design(saque: 4.0, Family.Tope, Family.Tope));
        now.SafetySelections[1].TopeFondo = 0;

        AssertRefused(Plan(now, Observed(opened), Family.Design(saque: 6.0, Family.Tope), Finals(LinkedSaque)),
            "El rack guarda dos topes y no se puede saber a cuál corresponde el vínculo.");
    }

    [Theory]
    [InlineData("the tope the rack had")]
    [InlineData("another piece, and the rack had no tope")]
    public void AProductThatLeftTheCatalogueIsRefusedAndDoesNotOpen(string product)
    {
        var without = Family.Without(product == "the tope the rack had" ? Family.Tope : Family.Bota);
        var drawn = Family.Drawn(product == "the tope the rack had" ? Family.Design(saque: 4.0, Family.Tope) : Family.Design(saque: 4.0, Family.Bota));

        // Literal when it was opened, with every product; linked here; and the drawing is written with the products of now.
        var edited = product == "the tope the rack had" ? Family.Design(saque: 6.0, Family.Tope) : Family.Design(saque: 6.0, Family.Tope, Family.Bota);
        AssertRefused(Plan(drawn, Observed(drawn), edited, Finals(LinkedSaque), without), ChangedInTheDrawing);

        if (product != "the tope the rack had") return;
        var linked = Family.Linked(Family.Design(saque: 4.0, Family.Tope));
        var open = SelectiveEditorOpen.Resolve(linked, Read(Registry(6.0)), without);
        Assert.False(open.IsOpen);
        Assert.Contains("El catálogo de productos no conoce la pieza «" + Family.Tope + "»", open.Error);
    }

    [Fact]
    public void AChangeThatIsNotOfALinkedRowDoesNotRefuse()
    {
        var opened = Family.Linked(Family.Design(saque: 4.0, Family.Tope, Family.Desviador));
        var now = Family.Linked(Family.Design(saque: 4.0, Family.Tope, Family.OtherDesviador));

        var plan = Plan(now, Observed(opened), Family.Design(saque: 6.0, Family.Tope, Family.Desviador), Finals(LinkedSaque));

        Assert.True(plan.CanWrite, plan.Reason);
    }
}

// The rows of the family tests of the draft: those of production and three of families whose tokens no production row will ever have
// (CD-L03-110), and the racks they need, of the real catalogue and of one fondo. It only builds.
internal static class SelectiveFamilyDraftFixture
{
    internal const string SaqueToken = "selective.safety.saqueDePrueba";
    internal const string Tope = "LARGUERO_ESCALON_TOPE_DE_3";
    internal const string OtherTope = "POSTE_3_1_5_8_TOPE";
    internal const string Desviador = "DESVIADOR_A_3";
    internal const string OtherDesviador = "DESVIADOR_A_4";
    internal const string Bota = "PROTECTOR_BOTA_C_4";

    internal static readonly PropertyId Saque = PropertyId.Parse(SaqueToken);
    internal static readonly PropertyId Length = PropertyId.Parse("selective.safety.longitudDePrueba");
    internal static readonly PropertyId First = PropertyId.Parse("selective.safety.primerNivelDePrueba");

    internal static RackCatalog Catalog => LinkedPropertyContractCases.Catalog;

    internal static SelectiveLinkedContext Context { get; } = With(Catalog);

    /// <summary>The same rows with other products.</summary>
    internal static SelectiveLinkedContext With(RackCatalog products)
    {
        var rows = new[]
        {
            new SelectiveLinkedPropertyDescriptor(Saque, VariableType.Length, LinkedPropertyDomain.Positive,
                new SelectiveLinkedTarget.Family(SelectiveSafetyDefaults.TopeType, "tope", "topes", false, SelectiveSafetyDefaults.TopeSaque,
                    selection => selection.TopeSaque, (selection, value) => selection.TopeSaque = value,
                    selection => selection.TopeSaque, (selection, value) => selection.TopeSaque = value),
                new SelectiveLinkedText("Saque de prueba", "el saque de prueba", "su saque de prueba", "un saque de prueba", false, 90),
                new SelectiveLinkedField(Saque, "saque-de-prueba", "Saque", "in", null, 90)),
            new SelectiveLinkedPropertyDescriptor(Length, VariableType.Length, LinkedPropertyDomain.EvenIntegerAbove8,
                new SelectiveLinkedTarget.Family(SelectiveSafetyDefaults.DesviadorType, "desviador", "desviadores", false, SelectiveSafetyDefaults.DesviadorLongitud,
                    selection => selection.DesviadorLongitud, (selection, value) => selection.DesviadorLongitud = value,
                    selection => selection.DesviadorLongitud, (selection, value) => selection.DesviadorLongitud = value),
                new SelectiveLinkedText("Longitud de prueba", "la longitud de prueba", "su longitud de prueba", "una longitud de prueba", true, 92),
                new SelectiveLinkedField(Length, "longitud-de-prueba", "Longitud", "in", null, 92)),
            new SelectiveLinkedPropertyDescriptor(First, VariableType.Length, LinkedPropertyDomain.EvenIntegerAbove8,
                new SelectiveLinkedTarget.Family(SelectiveSafetyDefaults.DesviadorType, "desviador", "desviadores", false, SelectiveSafetyDefaults.DesviadorPrimerNivelAltura,
                    selection => selection.DesviadorPrimerNivelAltura, (selection, value) => selection.DesviadorPrimerNivelAltura = value,
                    selection => selection.DesviadorPrimerNivelAltura, (selection, value) => selection.DesviadorPrimerNivelAltura = value),
                new SelectiveLinkedText("Primer nivel de prueba", "el primer nivel de prueba", "su primer nivel de prueba", "un primer nivel de prueba", false, 91),
                new SelectiveLinkedField(First, "primero-de-prueba", "Primer nivel", "in", null, 91)), // before the length, against the order of their tokens
        };
        // Only the rows of the rack of the catalogue: its rows of a family have these same fields, and a field has one row.
        var rack = SelectiveLinkedProperties.All.Ordered().Where(row => row.Target is SelectiveLinkedTarget.Rack);
        Assert.True(LinkedPropertyDescriptorSet.TryCreate(rack.Concat(rows), out var set, out var error), error);
        return new SelectiveLinkedContext(set, products);
    }

    /// <summary>The same rows with the real products but one.</summary>
    internal static SelectiveLinkedContext Without(string elementId)
    {
        var products = new RackCatalog(); // the loaded one is shared
        foreach (var part in typeof(RackCatalog).GetProperties().Where(part => part.CanWrite)) part.SetValue(products, part.GetValue(Catalog));
        products.SafetyElements = products.SafetyElements.Where(piece => piece.Id != elementId).ToList();
        return With(products);
    }

    internal static SelectiveSafetySelection Fresh(string elementId, int posts = 3)
        => RackCadSafetyEdit.Fresh(Catalog.SafetyElements.Single(piece => piece.Id == elementId).Type, elementId, RackCadSafetySystem.Selective, posts);

    /// <summary>A new rack with those pieces as the panel chooses them, the topes with <paramref name="saque"/>.</summary>
    internal static SelectivePalletDesign Design(double saque, params string[] elements)
    {
        var draft = SelectiveDraftEditor.CreateNew(Catalog);
        Assert.True(draft.Design != null, draft.LastError);
        foreach (var element in elements)
        {
            var piece = Fresh(element, draft.Design!.Bays.Count + 1);
            if (element is Tope or OtherTope) piece.TopeSaque = saque;
            draft.Design.SafetySelections.Add(piece);
        }

        return draft.Design!;
    }

    internal static SelectivePalletDesignDocument Drawn(SelectivePalletDesign design) => Rack(design, RackA);

    /// <summary>The same with <paramref name="property"/> (the saque) linked to X; the value of the design is the frozen one.</summary>
    internal static SelectivePalletDesignDocument Linked(SelectivePalletDesign design, PropertyId? property = null) => Rack(design, RackA, ((property ?? Saque).Value, X));

    internal static string Json(SelectivePalletDesignDocument document) => new SelectivePalletDesignStore().Serialize(document);
}
