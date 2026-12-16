#nullable enable
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json;
using RackCad.Application.Catalogs;
using RackCad.Application.Persistence;
using RackCad.Application.ProjectVariables;
using RackCad.Application.RackFrames;
using RackCad.Application.Systems.Selective;
using RackCad.Application.VentanaRackCad;
using RackCad.Domain.RackFrames;
using RackCad.Domain.Systems.Selective;
using Xunit;

namespace RackCad.Tests;

// I-74 (Proposal V5 §7.3, P-37 and P-47b): the system a write of a Selectivo draws follows the RECONCILED effective design. When it
// differs from the edited design in a property of the catalogue of linked properties — the post peralte bound to e = 3.14159 while the
// box of the classic editor reads R(e) = 3.142 — the system is derived again from the reconciled design, so the drawing, the effective
// design and the BOM are the same thing; when it does not differ, the system of the editor is drawn and nothing changes; when it cannot be
// derived, nothing is written.
public class SelectiveReconciledSystemTests
{
    private const string RackId = "GUID-SEL-SISTEMA";
    private const string PeralteId = "5c1e2b9a-7d34-4e6f-9a10-3b8c7d2e4f51";
    private const double Effective = 3.14159;
    private const double Box = 3.142; // R(e): format «0.###» of the box of the classic editor

    private static readonly Lazy<RackCatalog> LoadedCatalog = new(() => JsonRackCatalogProvider.FromBaseDirectory().Load());

    private static RackCatalog Catalog => LoadedCatalog.Value;

    private static readonly SelectivePalletDesignStore Store = new();

    private static SelectivePalletDesign Copy(SelectivePalletDesign design)
        => Store.Deserialize(Store.Serialize(SelectivePalletDesignDocument.From(design, null, null)))!.ToDomain();

    private static SelectiveRackSystem Resolve(SelectivePalletDesign design) => new SelectiveGeometryResolver().Resolve(Copy(design), Catalog);

    // A formed Selectivo of the product catalogue, as the editor produced it: its post peralte is the value of the box, R(e), and it carries
    // another legitimate edit (a tolerance of 3.5 in).
    private static SelectivePalletDesign Edited()
    {
        var draft = SelectiveDraftEditor.CreateNew(Catalog);
        Assert.True(draft.System != null, draft.LastError);
        var design = Copy(draft.Design!);
        design.PostPeralte = Box;
        design.PalletTolerance = 3.5;
        return design;
    }

    private static string Json(object value) => JsonSerializer.Serialize(value);

    // P-37 (I-09): the reconciled effective has the full e; the system drawn is derived from it, not the one of the editor (R(e)).
    [Fact]
    public void TheSystemDrawnIsDerivedFromTheReconciledEffectiveWhenItDiffersFromTheEditedDesign()
    {
        var edited = Edited();
        var editorSystem = Resolve(edited);
        var reconciled = Copy(edited);
        reconciled.PostPeralte = Effective;

        var drawn = SelectiveReconciledSystem.For(edited, editorSystem, reconciled, Catalog, out var error);

        Assert.NotNull(drawn);
        Assert.Null(error);
        Assert.Equal(Box, editorSystem.PostPeralte);
        Assert.Equal(Effective, drawn!.PostPeralte);
        Assert.All(Enumerable.Range(0, drawn.PostPeraltes.Count), post => Assert.Equal(Effective, SelectivePostGeometry.PostPeralteAt(drawn, post)));

        // The drawing IS the reconciled effective (the other edit included), and so is the BOM.
        var expected = Resolve(reconciled);
        Assert.Equal(Json(expected), Json(drawn));
        Assert.Equal(Json(SelectiveBomBuilder.Build(expected, Catalog)), Json(SelectiveBomBuilder.Build(drawn, Catalog)));
        Assert.Equal(3.5, reconciled.PalletTolerance);
    }

    // P-37 (control): when the reconciled effective has the values of the edited design in every property of the catalogue, the system of
    // the editor is drawn as it is (also when something outside the catalogue differs).
    [Fact]
    public void WhenTheReconciledEffectiveDoesNotDifferTheSystemOfTheEditorIsDrawn()
    {
        var edited = Edited();
        var editorSystem = Resolve(edited);

        Assert.Same(editorSystem, SelectiveReconciledSystem.For(edited, editorSystem, Copy(edited), Catalog, out var error));
        Assert.Null(error);

        // I-74 Lote 06: «Numerar frentes» is a row of the catalogue now (ADR-0058); Lote 08 (ADR-0060): the scale of the annotations too; Lote
        // 18: the style of the dimensions too. The template a level came from is still outside it.
        var other = Copy(edited);
        other.Bays[0].Levels[0].NivelTemplateId = "OTRA_PLANTILLA";
        Assert.Same(editorSystem, SelectiveReconciledSystem.For(edited, editorSystem, other, Catalog, out error));
        Assert.Null(error);

        var styled = Copy(edited);
        styled.DimensionStyle = "OTRO_ESTILO";
        Assert.Equal("OTRO_ESTILO", SelectiveReconciledSystem.For(edited, editorSystem, styled, Catalog, out error).DimensionStyle);
        Assert.Null(error);

        var scaled = Copy(edited);
        scaled.AnnotationScale = edited.AnnotationScale + 1.0;
        Assert.NotSame(editorSystem, SelectiveReconciledSystem.For(edited, editorSystem, scaled, Catalog, out error));
        Assert.Null(error);

        var numbered = Copy(edited);
        numbered.NumberFronts = !edited.NumberFronts;
        Assert.NotSame(editorSystem, SelectiveReconciledSystem.For(edited, editorSystem, numbered, Catalog, out error));
        Assert.Null(error);

        // What decides is a property of the catalogue: the same reconciled design with the full e is derived again.
        other.PostPeralte = Effective;
        Assert.NotSame(editorSystem, SelectiveReconciledSystem.For(edited, editorSystem, other, Catalog, out error));
        Assert.Null(error);
    }

    // P-37: a system that cannot be derived again from the reconciled effective is a refusal: no system, and the reason, so nothing is written.
    [Fact]
    public void ASystemThatCannotBeDerivedAgainIsRefusedWithoutWriting()
    {
        var edited = Edited();
        var editorSystem = Resolve(edited);

        // A reconciled design that mixes a structural cabecera into a formed rack (I-72 A-8): the resolver refuses it.
        var mixed = Copy(edited);
        mixed.PostPeralte = Effective;
        mixed.PostCabeceras.Clear();
        mixed.PostCabeceras.Add(StructuralHeaderFixtures.Reference());

        var refused = SelectiveReconciledSystem.For(edited, editorSystem, mixed, Catalog, out var error);

        Assert.Null(refused);
        Assert.False(string.IsNullOrWhiteSpace(error));
        Assert.EndsWith("No se escribió nada.", error, StringComparison.Ordinal);

        // Without a product catalogue there is nothing to derive it with.
        var withoutCatalog = Copy(edited);
        withoutCatalog.PostPeralte = Effective;
        Assert.Null(SelectiveReconciledSystem.For(edited, editorSystem, withoutCatalog, null!, out error));
        Assert.EndsWith("No se escribió nada.", error, StringComparison.Ordinal);
    }

    // P-47b (I-03, I-09; §7.5 S-02): the classic editor, with the post peralte bound to e = 3.14159, customises the cabecera of a post that
    // inherits it (its configurator is seeded with the box, R(e) = 3.142, and the post keeps inheriting: PostPeraltes[i] = 0), and writes by
    // «Actualizar». The reconciliation keeps the binding and the frozen literal; the system the half hands the writer is derived from the
    // reconciled effective, so that post is drawn with e — in the system and in the peralte per post the frontal reads. RED: without the
    // derivation of §7.3, the same observation gives 3.142.
    [Fact]
    public void ACustomizedCabeceraOfAnInheritingPostIsDrawnWithTheFullEffectiveAndKeepsTheLinkAndTheLiteral()
    {
        var opened = Copy(SelectiveDraftEditor.CreateNew(Catalog).Design!);
        var saved = SelectivePalletDesignDocument.From(opened, RackId, "Selectivo A");
        saved.PostPeralte = 3.0;
        saved.PropertyValues = new Dictionary<string, SelectivePropertyValueDocument>
        {
            [ProjectPropertyIds.SelectivePostPeralteToken] = SelectivePropertyValueDocument.ToProjectVariable(PeralteId),
        };
        saved.SchemaVersion = SelectivePalletDesignDocument.PromotedSchemaVersion;
        var variables = ProjectVariablesDocument.CreateNew();
        variables.Variables = new List<ProjectVariableDocument>
        {
            new()
            {
                VariableId = PeralteId, Name = "Peralte", Type = VariableType.Length.ToString(),
                Definition = new ProjectVariableDefinitionDocument { Kind = "literal", Value = Effective },
            },
        };
        var registry = ProjectVariablesReadResult.Readable(variables);

        // What the classic editor builds: the box (R(e)) as the peralte of the rack, the custom cabecera of P2 (it inherits), and the two
        // holguras it declares.
        var edited = Copy(opened);
        edited.PostPeralte = Box;
        var custom = new RackFrameConfigurationFactory(Catalog).Build(RackFrameTemplateCatalog.FindStandardOrDefault(), edited.PostId, 120.0, 42.0);
        var posts = edited.Bays.Count + 1;
        edited.PostCabeceras.Clear();
        for (var post = 0; post < posts; post++) edited.PostCabeceras.Add(post == 1 ? custom : null!);
        Assert.All(edited.PostPeraltes, own => Assert.Equal(0.0, own));
        var finals = new Dictionary<PropertyId, LinkedPropertyEditState>
        {
            [ProjectPropertyIds.SelectiveVerticalClearance] = LinkedPropertyEditState.Literal(edited.VerticalClearance),
            [ProjectPropertyIds.SelectivePalletTolerance] = LinkedPropertyEditState.Literal(edited.PalletTolerance),
        };
        var reconciled = LinkedPropertyReconciler.Reconcile(saved, edited, finals, registry, RackId, "Selectivo A");
        Assert.True(reconciled.IsSuccess, reconciled.Error);

        var drawn = SelectiveReconciledSystem.For(edited, new SelectiveGeometryResolver().Resolve(Copy(edited), Catalog), reconciled.Effective, Catalog, out var error);

        Assert.NotNull(drawn);
        Assert.Null(error);
        Assert.Equal(Effective, drawn!.PostPeralte);
        Assert.Equal(Effective, SelectivePostGeometry.PostPeralteAt(drawn, 1));
        Assert.True(reconciled.Authored.TryGetBinding(ProjectPropertyIds.SelectivePostPeralte, out var bound));
        Assert.Equal(PeralteId, bound.Value);
        Assert.Equal(3.0, reconciled.Authored.PostPeralte);
    }
}
