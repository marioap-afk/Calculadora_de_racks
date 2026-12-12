#nullable enable
using System;
using System.Collections.Generic;
using System.Globalization;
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

namespace RackCad.Tests;

// I-74 Lote 04 (ADR-0056): the links of the elements outside the draft: the drawing an element leaves, the classic editor that does not know
// them, the documents of before the fondos had data of their own, the width of the parrilla by a variable, and how many links are named.
public class SelectiveElementLinksRoutesTests
{
    private const string CellToken = "selective.cell.palletFront@2.1.3";
    private const string RackToken = ProjectPropertyIds.SelectiveVerticalClearanceToken;

    private static readonly SelectivePalletDesignStore Store = new SelectivePalletDesignStore();

    private static SelectiveLinkedContext Context => SelectiveLinkedContext.Of(LinkedPropertyContractCases.Catalog);

    private static SelectivePalletDesign Design(int fondos)
    {
        var draft = SelectiveDraftEditor.CreateNew(LinkedPropertyContractCases.Catalog);
        draft.SetFondoCount(fondos);
        Assert.True(draft.Recompose(), draft.LastError);
        return draft.Design;
    }

    private static SelectiveDraftEditor Open(SelectivePalletDesignDocument drawn, double x)
    {
        var read = RackDoorRules.AnswerForSelectiveOpen(1, RackA, RackEmbedDocument.KindSelective, Store.Serialize(drawn), Read(Registry(x)), Context);
        Assert.True(read.Opens, read.Reason);
        var draft = new SelectiveDraftEditor(Context);
        draft.SetOpening(read.Opening);
        Assert.True(draft.LoadFrom(read.EffectiveDesign(), read.LinkedPropertyStates, read.Name, read.LinkedVariableNames), draft.LastError);
        return draft;
    }

    // ------------------------------------------------------------------ the drawing

    [Fact]
    public void AnElementThatLeavesTheRackLeavesTheDrawingWithItsLinkAndTheOthersStay()
    {
        var drawn = Rack(Design(2), RackA, (CellToken, X), ("selective.cell.palletFront@1.1.3", X), (RackToken, X));
        var draft = Open(drawn, 50.0);
        Assert.Null(draft.SetFondoCount(1).Error);
        Assert.True(draft.Recompose(), draft.LastError);

        var photo = draft.SnapshotForWrite();
        var plan = RackDoorRules.PlanSelectiveApply(RackEmbedDocument.KindSelective, Store.Serialize(drawn), Read(Registry(50.0)),
            new SelectiveDoorWrite(2, new SessionId(1), RackA, photo.Name, photo.Design, photo.System, photo.LinkedPropertyFinalStates, Opening: photo.Opening), Context);
        Assert.True(plan.CanWrite, plan.Reason);
        var done = LinkedPropertyReconciler.Reconcile(plan.Saved, photo.Design, photo.LinkedPropertyFinalStates, Read(Registry(50.0)), RackA, null, Context);

        Assert.True(done.IsSuccess, done.Error);
        Assert.Equal(new[] { "selective.cell.palletFront@1.1.3", RackToken }, done.Authored.PropertyValues.Keys.OrderBy(token => token, StringComparer.Ordinal));
        Assert.True(RackDoorRules.AnswerForSelectiveOpen(3, RackA, RackEmbedDocument.KindSelective, Store.Serialize(done.Authored), Read(Registry(50.0)), Context).Opens);
    }

    // ------------------------------------------------------------------ the classic editor

    // It knows none of these links: it hands back the design it built and declares the two holguras at most. What it did not touch stays linked
    // (its boxes show three decimals); what it changed or took away is refused, and the text says where it is done.
    [Theory]
    [InlineData("nada", null)]
    [InlineData("la caja con tres decimales", null)]
    [InlineData("otra celda", null)]
    [InlineData("la celda vinculada", "El ancho de tarima de F1 · N3 del fondo 2 tiene en el dibujo un vínculo que este editor no gestiona")]
    [InlineData("el fondo de la celda", "El rack del dibujo tiene vinculado el ancho de tarima de F1 · N3 del fondo 2 y el diseño editado ya no lo tiene.")]
    public void TheClassicEditorKeepsTheLinkOfACellAndRefusesToWriteOverIt(string what, string? says)
    {
        const double governed = 50.123456;
        var drawn = Rack(Design(2), RackA, (CellToken, X));
        var edited = new SelectiveEffectiveDesignResolver().Resolve(drawn, Registry(governed), Context).Design;
        switch (what)
        {
            case "la caja con tres decimales": edited.ExtraFondoBays[0][0].Levels[2].Pallet.Frente = 50.123; break;
            case "otra celda": edited.ExtraFondoBays[0][0].Levels[1].Pallet.Frente = 44.0; break;
            case "la celda vinculada": edited.ExtraFondoBays[0][0].Levels[2].Pallet.Frente = 44.0; break;
            case "el fondo de la celda":
                edited.DepthCount = 1;
                edited.ExtraFondoBays.Clear();
                edited.ExtraFondoDepths.Clear();
                break;
        }

        var done = LinkedPropertyReconciler.Reconcile(drawn, edited, new Dictionary<PropertyId, LinkedPropertyEditState>(), Read(Registry(governed)), null, null, Context);

        Assert.Equal(says == null, done.IsSuccess);
        if (says != null)
        {
            Assert.StartsWith(says, done.Error, StringComparison.Ordinal);
            Assert.EndsWith("edita el rack en la ventana RackCad.", done.Error, StringComparison.Ordinal);
            return;
        }

        Assert.Equal(X, done.Authored.PropertyValues[CellToken].VariableId);
        Assert.Equal(drawn.ExtraFondoBays[0][0].Levels[2].Frente, done.Authored.ExtraFondoBays[0][0].Levels[2].Frente);
        Assert.Equal(governed, done.Effective.ExtraFondoBays[0][0].Levels[2].Pallet.Frente);
    }

    // ------------------------------------------------------------------ documents of before

    // A document may have shorter lists than fondos, gaps or posts (they came later): what is missing has a value by rule, the link governs it, and
    // what is behind it is that value.
    [Theory]
    [InlineData("selective.fondo.palletDepth@3", 48.0)]
    [InlineData("selective.fondo.cabeceraDepth@3", 0.0)]
    [InlineData("selective.fondo.separator@2", 8.0)]
    [InlineData("selective.post.peralte@3", 0.0)]
    public void AMeasureWithNoPlaceInAnOldDocumentIsGovernedAndGoesBackToItsRule(string token, double rule)
    {
        var drawn = Rack(Design(3), RackA, (token, X));
        drawn.ExtraFondoDepths = null;
        drawn.CabeceraFondoOverrides = null;
        drawn.SeparatorLengths = new List<double> { 8.0 };
        drawn.PostPeraltes = null;
        var others = new[] { "selective.fondo.palletDepth@2", "selective.fondo.cabeceraDepth@2", "selective.fondo.separator@1", "selective.post.peralte@2" };
        Assert.True(SelectiveLinkedProperties.All.TryGetDescriptor(PropertyId.Parse(token), out var row));
        double?[] Others(SelectivePalletDesign design) => others.Select(other =>
            SelectiveLinkedProperties.All.TryGetDescriptor(PropertyId.Parse(other), out var one) ? SelectiveLinkedValues.Value(one, design, Context) : null).ToArray();

        var resolved = new SelectiveEffectiveDesignResolver().Resolve(drawn, Registry(40.0), Context);

        Assert.True(resolved.IsSuccess, resolved.Error);
        Assert.Equal(40.0, SelectiveLinkedValues.Value(row, resolved.Design, Context));
        Assert.Equal(new double?[] { 48.0, 0.0, 8.0, 0.0 }, Others(resolved.Design)); // the neighbours keep theirs

        // Opened and written again with nothing changed: the link, and behind it the value of the rule.
        var draft = Open(drawn, 40.0);
        var photo = draft.SnapshotForWrite();
        var done = LinkedPropertyReconciler.Reconcile(drawn, photo.Design, photo.LinkedPropertyFinalStates, Read(Registry(40.0)), RackA, null, Context);
        Assert.True(done.IsSuccess, done.Error);
        Assert.Equal(X, done.Authored.PropertyValues[token].VariableId);
        Assert.Equal(rule, SelectiveLinkedValues.Value(row, done.Authored, Context) ?? 0.0);
        Assert.Null(drawn.ExtraFondoDepths);
    }

    // ------------------------------------------------------------------ the width of the parrilla

    // By a variable it has the rule of the number written in the panel: as many as asked have to fit, and one at least.
    [Fact]
    public void TheWidthOfTheParrillaByAVariableHasTheRuleOfTheOneWrittenByHand()
    {
        const string width = "selective.safety.parrillaAncho";
        var design = Design(1);
        var parrilla = RackCadSafetyEdit.Fresh(SelectiveSafetyDefaults.ParrillaType, "PARRILLA_GENERICA", RackCadSafetySystem.Selective, design.Bays.Count + 1);
        (parrilla.ParrillaFrente, parrilla.ParrillaCantidad) = (20.0, 2);
        design.SafetySelections.Add(parrilla);
        var drawn = Rack(design, RackA, (width, X));
        var draft = Open(drawn, 20.0);
        var property = PropertyId.Parse(width);

        // In the draft.
        var many = draft.AdmitLinked(property, LinkedPropertyEditState.Reference(20.0, VariableId.Parse(Y)), 80.0);
        var none = draft.AdmitLinked(property, LinkedPropertyEditState.Reference(20.0, VariableId.Parse(Y)), 800.0);
        var cells = SelectiveParrillaPlan.Cells(draft.System, LinkedPropertyContractCases.Catalog);
        Assert.Equal(SelectiveParrillaPlan.TooMany(cells, 80.0, 2), many);
        Assert.NotNull(many);
        Assert.StartsWith("No cabe ninguna parrilla de 800 in", none);
        Assert.Null(draft.AdmitLinked(property, LinkedPropertyEditState.Reference(20.0, VariableId.Parse(Y)), 30.0));

        // And from «Variables»: the plan does not reach the drawing.
        Assert.Null(Commit(drawn, 20.0, 30.0).Error);
        var refused = Commit(drawn, 20.0, 80.0);
        Assert.True(refused.IsBlocked);
        Assert.Equal("El rack " + RackA + " (" + drawn.Name + ") no admite el cambio de variables: " + many + " No se escribió nada.", refused.Error);

        // A rack that already lacked them is not stopped by a change that does not make it worse.
        Assert.Null(Commit(drawn, 80.0, 79.0).Error);
    }

    // The same width from another source, or unlinked, is not a new width: what the beams left without room was not left so by that gesture.
    [Fact]
    public void TheWidthOfTheParrillaThatStaysAsItIsIsNotRefusedWhenTheBeamsNoLongerHaveRoom()
    {
        var width = PropertyId.Parse("selective.safety.parrillaAncho");
        var design = Design(1);
        var parrilla = RackCadSafetyEdit.Fresh(SelectiveSafetyDefaults.ParrillaType, "PARRILLA_GENERICA", RackCadSafetySystem.Selective, design.Bays.Count + 1);
        (parrilla.ParrillaFrente, parrilla.ParrillaCantidad) = (40.0, 2);
        design.SafetySelections.Add(parrilla);
        var draft = Open(Rack(design, RackA, (width.Value, X)), 40.0);
        Assert.Null(draft.SetBeamLengthOverride(Enumerable.Range(0, draft.FrontCount(0)).SelectMany(front =>
            Enumerable.Range(0, draft.LevelCount(0, front)).Select(level => new SelectiveMatrixPosition(front, level))), 60.0).Error);
        Assert.True(draft.Recompose(), draft.LastError);

        Assert.Null(draft.AdmitLinked(width, LinkedPropertyEditState.Reference(40.0, VariableId.Parse(Y)), 40.0));
        Assert.StartsWith("No caben 2 por nivel", draft.AdmitLinked(width, LinkedPropertyEditState.Reference(40.0, VariableId.Parse(Y)), 39.0));
        Assert.Null(draft.Unlink(new[] { width }).Error);
        Assert.False(draft.IsLinked(width));
        Assert.Equal(40.0, draft.EffectiveOf(width));
    }

    // With nothing written behind the link there is no number to promise: the measure is calculated again.
    [Theory]
    [InlineData("selective.cell.clear@1.1.2", true)]
    [InlineData("selective.cell.beamLength@1.1.2", true)]
    [InlineData("selective.front.headerHeight@1.1", true)]
    [InlineData("selective.fondo.cabeceraDepth@1", true)]
    [InlineData("selective.post.peralte@2", true)]
    [InlineData("selective.safety.parrillaAncho", true)]
    [InlineData("selective.cell.palletFront@1.1.2", false)]
    [InlineData("selective.front.floorBeamRise@1.1", false)]
    public void ABrokenLinkOverAnEmptyFieldSaysThatItGoesBackToAutomatic(string token, bool automatic)
    {
        const string gone = "5d0f5c1e-7b8a-4a53-9c60-1f2e3d4c5b6a";
        var design = Design(1);
        design.Bays[0].FloorBeam = true;
        design.SafetySelections.Add(RackCadSafetyEdit.Fresh(
            SelectiveSafetyDefaults.ParrillaType, "PARRILLA_GENERICA", RackCadSafetySystem.Selective, design.Bays.Count + 1));
        var drawn = Rack(design, RackA, (token, gone));

        var row = Assert.Single(ProjectVariablesWorkspace.Build(Read(Registry(50.0)), new[] { View(drawn) }, Context).BrokenBindings);

        Assert.True(row.RackCanRepair, row.RackBlockingReason);
        Assert.Equal((automatic, automatic), (row.BecomesAutomatic, Assert.Single(row.RepairBatch.Bindings).BecomesAutomatic));
        Assert.Equal(automatic, row.StoredLiteral == 0.0);
        var asked = ProjectVariableMutationPreflight.RepairBrokenRack(Registry(50.0), RackA, new[] { View(drawn) }, confirmed: false, Context);
        Assert.Equal(automatic, asked.Error.Contains("(valor tras reparar automatico)"));
    }

    private static RegistryCommitPreparation Commit(SelectivePalletDesignDocument drawn, double from, double to)
    {
        var rows = new[] { new ProjectVariableDraftRow(X, false, "Peralte", to.ToString(CultureInfo.InvariantCulture)) };
        var plan = ProjectVariablesBatch.Plan(Read(Registry(from)), new[] { View(drawn) }, new ProjectVariablesBatchRequest(rows, Array.Empty<string>()), Context);
        Assert.True(plan.IsSuccess, string.Join(" | ", plan.Errors.Select(error => error.Text)));
        return RegistryCommit.PrepareWith(plan.Plan, Read(Registry(from)), new[] { View(drawn) }, Context);
    }

    // ------------------------------------------------------------------ the names

    [Fact]
    public void TheElementsOfAMeasureAreNamedOneByOneAndCountedWhenThereAreMany()
    {
        string[] Names(params string[] tokens) => SelectiveLinkedPropertyLabels
            .Grouped(tokens.Select(PropertyId.Parse), id => SelectiveLinkedPropertyLabels.Title(id)).ToArray();

        Assert.Equal(new[] { "Holgura vertical", "Ancho de tarima de F1 · N2 del fondo 1", "Ancho de tarima de F10 · N1 del fondo 1" },
            Names(RackToken, "selective.cell.palletFront@1.10.1", "selective.cell.palletFront@1.1.2"));
        Assert.Equal(new[] { "Ancho de tarima (3 celdas)", "Separación entre los fondos 1 y 2", "Profundidad de tarima del fondo 2", "Peralte propio de P4" },
            Names("selective.cell.palletFront@1.1.1", "selective.cell.palletFront@1.1.2", "selective.cell.palletFront@1.1.3", "selective.fondo.separator@1",
                "selective.fondo.palletDepth@2", "selective.post.peralte@4"));
    }
}
