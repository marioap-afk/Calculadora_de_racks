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

// I-64 A-14, line D, Selectivo E1-A: the door of the RackCad window to a Selectivo. The read decides what RACKEDITAR decides before its
// window exists (a broken reference blocks it, with no fallback); the write is planned again on the rack and the register read at write
// time, with the linked states the window opened, and then goes through the «Actualizar» drawing half of RACKEDITAR. The AutoCAD commands
// cannot run here, so their wiring is fixed on the source; the rules are pure and tested by behaviour.
public class SelectiveRackDoorTests
{
    private const string RackId = "GUID-SEL-VENTANA";
    private const string VarId = "8a1d4e77-2c93-4b60-8f15-6e0b93a7c221";
    private static readonly PropertyId Clearance = ProjectPropertyIds.SelectiveVerticalClearance;
    private static readonly PropertyId Tolerance = ProjectPropertyIds.SelectivePalletTolerance;
    private static readonly PropertyId Peralte = ProjectPropertyIds.SelectivePostPeralte;

    private static SelectivePalletDesign Design(double clearance)
    {
        var design = new SelectivePalletDesign
        {
            PostId = "POSTE",
            PostPeralte = 3.0,
            PalletTolerance = 4.0,
            VerticalClearance = clearance,
            FloorBeamRise = 4.0,
            PalletDepth = 48.0,
            DepthCount = 1,
            DrawBasePlate = true,
        };
        var bay = new SelectiveBayDesign { FloorBeam = true };
        for (var level = 0; level < 2; level++)
        {
            bay.Levels.Add(new SelectiveCell { Pallet = new Tarima { Frente = 42.0, Alto = 60.0 }, PalletCount = 2, BeamId = "LARGUERO", BeamPeralte = 4.0 });
        }

        design.Bays.Add(bay);
        return design;
    }

    private static string Authored(bool bound, double literal = 6.0)
    {
        var document = SelectivePalletDesignDocument.From(Design(literal), RackId, "Selectivo A");
        if (bound)
        {
            document.PropertyValues = new Dictionary<string, SelectivePropertyValueDocument>
            {
                [ProjectPropertyIds.SelectiveVerticalClearanceToken] = SelectivePropertyValueDocument.ToProjectVariable(VarId),
            };
            document.SchemaVersion = SelectivePalletDesignDocument.PromotedSchemaVersion;
        }

        return new SelectivePalletDesignStore().Serialize(document);
    }

    private static ProjectVariablesReadResult Register(double value)
    {
        var document = ProjectVariablesDocument.CreateNew();
        document.Variables = new List<ProjectVariableDocument>
        {
            new ProjectVariableDocument
            {
                VariableId = VarId,
                Name = "Holgura estándar",
                Type = VariableType.Length.ToString(),
                Definition = new ProjectVariableDefinitionDocument { Kind = "literal", Value = value },
            },
        };
        return ProjectVariablesReadResult.Readable(document);
    }

    // I-74 (Proposal V5 §13; D-05 of the map of G1): the write carries the observation of the opening, as the window carries it from the
    // read through the draft, and every literal state takes the value of ITS property in the design: the vertical clearance, the
    // horizontal tolerance and the post peralte (with three properties, «not the clearance» is no longer «the tolerance»).
    private static SelectiveDoorWrite WriteOf(SelectiveDesignRead read, Func<SelectivePalletDesign, SelectivePalletDesign>? edit = null)
    {
        var design = read.EffectiveDesign()!;
        design = edit?.Invoke(design) ?? design;
        var finals = read.LinkedPropertyStates!.ToDictionary(
            pair => pair.Key,
            pair => pair.Value.Source.Kind == LinkedPropertySourceKind.Literal
                ? LinkedPropertyEditState.Literal(LiteralOf(pair.Key, design))
                : pair.Value);
        return new SelectiveDoorWrite(7, default, RackId, "Selectivo A", design, new SelectiveRackSystem(), finals, Opening: read.Opening);
    }

    private static double LiteralOf(PropertyId property, SelectivePalletDesign design)
        => property == Clearance ? design.VerticalClearance
            : property == Tolerance ? design.PalletTolerance
            : property == Peralte ? design.PostPeralte
            // I-74 Lote 06: the yes/no of the rack (1 or 0), as the catalogue reads them; any other row is one this helper does not know.
            // I-74 Lote 07: and the choices of the rack (the number of the option), read the same way.
            // I-74 Lote 08: and the numbers with no unit of the rack (the scale, the fondos), read the same way.
            : SelectiveLinkedProperties.All.TryGetDescriptor(property, out var row)
              && (row.Domain == LinkedPropertyDomain.YesNo || row.Domain == LinkedPropertyDomain.Choice || LinkedPropertyDomains.IsUnitless(row.Domain))
                ? SelectiveLinkedValues.Value(row, design, SelectiveLinkedContext.WithoutProducts)
                  ?? throw new ArgumentOutOfRangeException(nameof(property), property.Value, "Un sí/no que este rack no tiene.")
            : throw new ArgumentOutOfRangeException(nameof(property), property.Value, "Una propiedad que este ayudante no conoce.");

    // ------------------------------------------------------------------ RACKSELECTIVOABRIR

    [Fact]
    public void AnOpenedSelectivoCarriesTheEffectiveDesignAndTheStatesThatRackEditarGivesItsWindow()
    {
        var json = Authored(bound: false);
        var read = RackDoorRules.AnswerForSelectiveOpen(5, RackId, RackEmbedDocument.KindSelective, json, ProjectVariablesReadResult.Absent());

        var open = SelectiveEditorOpen.Resolve(new SelectivePalletDesignStore().Deserialize(json), ProjectVariablesReadResult.Absent());
        Assert.True(read.Opens, read.Reason);
        Assert.Equal((5L, RackId, RackEmbedDocument.KindSelective, "Selectivo A"), (read.RequestId, read.RackId, read.Kind, read.Name));
        Assert.Null(read.Reason);
        Assert.Equal(
            new SelectivePalletDesignStore().Serialize(SelectivePalletDesignDocument.From(open.Design, RackId, "Selectivo A")),
            read.EffectiveDesignJson);
        Assert.Equal(open.LinkedPropertyStates.OrderBy(p => p.Key.Value), read.LinkedPropertyStates!.OrderBy(p => p.Key.Value));
        Assert.False(read.IsLinked(Clearance));
        Assert.False(read.IsLinked(Tolerance));
        Assert.NotSame(read.EffectiveDesign(), read.EffectiveDesign());
    }

    [Fact]
    public void ABoundHolguraOpensWithTheValueOfItsVariableItsFrozenLiteralAndTheNameToShow()
    {
        var read = RackDoorRules.AnswerForSelectiveOpen(5, RackId, RackEmbedDocument.KindSelective, Authored(bound: true), Register(10.0));

        Assert.True(read.Opens, read.Reason);
        Assert.Equal(10.0, read.EffectiveDesign()!.VerticalClearance);
        Assert.True(read.IsLinked(Clearance));
        Assert.True(read.LinkedPropertyStates![Clearance].IsReference);
        Assert.Equal(6.0, read.LinkedPropertyStates[Clearance].CommittedLiteral);
        Assert.Equal("Holgura estándar", read.LinkedVariableNames![Clearance]);
        Assert.False(read.IsLinked(Tolerance));
    }

    [Fact]
    public void ABrokenVariableReferenceBlocksTheOpeningExactlyAsItBlocksRackEditar()
    {
        var json = Authored(bound: true);
        var register = ProjectVariablesReadResult.Absent(); // the variable the rack names is not in the drawing
        var read = RackDoorRules.AnswerForSelectiveOpen(5, RackId, RackEmbedDocument.KindSelective, json, register);

        var rackEditar = SelectiveEditorOpen.Resolve(new SelectivePalletDesignStore().Deserialize(json), register);
        Assert.False(rackEditar.IsOpen);
        Assert.False(read.Opens);
        Assert.Equal(rackEditar.Error, read.Reason);
        Assert.Null(read.EffectiveDesignJson);
        Assert.Null(read.EffectiveDesign());

        var unreadable = RackDoorRules.AnswerForSelectiveOpen(5, RackId, RackEmbedDocument.KindSelective, Authored(bound: false),
            ProjectVariablesReadResult.Unreadable("registro dañado"));
        Assert.False(unreadable.Opens);
        Assert.Equal(SelectiveEditorOpen.Resolve(new SelectivePalletDesignStore().Deserialize(Authored(bound: false)),
            ProjectVariablesReadResult.Unreadable("registro dañado")).Error, unreadable.Reason);
    }

    [Fact]
    public void AnotherKindOrADesignThatCannotBeReadDoesNotOpen()
    {
        var dynamic = RackDoorRules.AnswerForSelectiveOpen(5, RackId, RackEmbedDocument.KindDynamic, Authored(bound: false), ProjectVariablesReadResult.Absent());
        Assert.False(dynamic.Opens);
        Assert.Equal("El rack no es un Selectivo: este editor no lo abre.", dynamic.Reason);

        var broken = RackDoorRules.AnswerForSelectiveOpen(5, RackId, RackEmbedDocument.KindSelective, "{ no es json", ProjectVariablesReadResult.Absent());
        Assert.False(broken.Opens);
        Assert.StartsWith("No se pudieron leer los datos del rack.", broken.Reason);
    }

    // ------------------------------------------------------------------ RACKSELECTIVOAPLICAR

    [Fact]
    public void AWriteWithTheOpenedStatesIsPlannedOnTheRackReadAgainAndKeepsTheBinding()
    {
        var json = Authored(bound: true);
        var read = RackDoorRules.AnswerForSelectiveOpen(5, RackId, RackEmbedDocument.KindSelective, json, Register(10.0));
        var write = WriteOf(read, design => { design.PalletTolerance = 3.0; return design; });

        var plan = RackDoorRules.PlanSelectiveApply(RackEmbedDocument.KindSelective, json, Register(10.0), write);

        Assert.True(plan.CanWrite, plan.Reason);
        Assert.NotNull(plan.Saved);
        var reconciled = LinkedPropertyReconciler.Reconcile(plan.Saved!, write.Design, write.LinkedPropertyFinalStates, Register(10.0), RackId, "Selectivo A");
        Assert.True(reconciled.IsSuccess, reconciled.Error);
        Assert.True(reconciled.Authored.TryGetBinding(Clearance, out _));
        Assert.Equal(6.0, reconciled.Authored.VerticalClearance); // the frozen literal survives the write
        Assert.Equal(10.0, reconciled.Effective.VerticalClearance);
        Assert.Equal(3.0, reconciled.Authored.PalletTolerance);
    }

    [Fact]
    public void AWriteIsRefusedWhenTheBindingOfAHolguraChangedInTheDrawingSinceItOpened()
    {
        // Opened unbound; meanwhile RACKEDITAR bound the clearance. Writing the opened literal state would silently unlink it.
        var read = RackDoorRules.AnswerForSelectiveOpen(5, RackId, RackEmbedDocument.KindSelective, Authored(bound: false), Register(10.0));
        var plan = RackDoorRules.PlanSelectiveApply(RackEmbedDocument.KindSelective, Authored(bound: true), Register(10.0), WriteOf(read));

        Assert.False(plan.CanWrite);
        Assert.Null(plan.Saved);
        // S-24 (M-06 of the review of the entrega 1): the text says what the window can do; «Descartar» goes back to what it opened.
        Assert.Equal("El vínculo de la holgura vertical cambió en el dibujo desde que se abrió el rack aquí: no se escribió nada. "
                     + "Cierra el editor (los cambios de la ventana se pierden) y vuelve a abrirlo con «Editar aquí».", plan.Reason);

        // And the other way round: opened bound, unlinked in the drawing since.
        var bound = RackDoorRules.AnswerForSelectiveOpen(5, RackId, RackEmbedDocument.KindSelective, Authored(bound: true), Register(10.0));
        Assert.False(RackDoorRules.PlanSelectiveApply(RackEmbedDocument.KindSelective, Authored(bound: false), Register(10.0), WriteOf(bound)).CanWrite);
    }

    [Fact]
    public void AWriteIsRefusedWhenTheVariableThatGovernsAHolguraHasAnotherValueNow()
    {
        var json = Authored(bound: true);
        var read = RackDoorRules.AnswerForSelectiveOpen(5, RackId, RackEmbedDocument.KindSelective, json, Register(10.0));

        var plan = RackDoorRules.PlanSelectiveApply(RackEmbedDocument.KindSelective, json, Register(12.0), WriteOf(read));

        Assert.False(plan.CanWrite);
        Assert.Equal("El valor de lo que gobierna la holgura vertical cambió desde que se abrió el rack aquí: no se escribió nada. "
                     + "Cierra el editor (los cambios de la ventana se pierden) y vuelve a abrirlo con «Editar aquí».", plan.Reason);
    }

    // S-24 (M-11 of the review of the entrega 1): when both holguras changed, the refusal names both, in a fixed order.
    [Fact]
    public void ARefusalNamesBothHolgurasWhenBothChanged()
    {
        const string Reopen = " Cierra el editor (los cambios de la ventana se pierden) y vuelve a abrirlo con «Editar aquí».";

        // Opened with both holguras of the rack; meanwhile the drawing bound both.
        var read = RackDoorRules.AnswerForSelectiveOpen(5, RackId, RackEmbedDocument.KindSelective, Authored(bound: false), Register(10.0));
        var rebound = RackDoorRules.PlanSelectiveApply(RackEmbedDocument.KindSelective, AuthoredBoth(), Register(10.0), WriteOf(read));
        Assert.False(rebound.CanWrite);
        Assert.Equal("Los vínculos de la holgura vertical y de la holgura horizontal cambiaron en el dibujo desde que se abrió el rack aquí: "
                     + "no se escribió nada." + Reopen, rebound.Reason);

        // Opened with both bound to the variable; the variable has another value now.
        var both = RackDoorRules.AnswerForSelectiveOpen(5, RackId, RackEmbedDocument.KindSelective, AuthoredBoth(), Register(10.0));
        Assert.True(both.Opens, both.Reason);
        Assert.True(both.IsLinked(Clearance) && both.IsLinked(Tolerance));
        var revalued = RackDoorRules.PlanSelectiveApply(RackEmbedDocument.KindSelective, AuthoredBoth(), Register(12.0), WriteOf(both));
        Assert.False(revalued.CanWrite);
        Assert.Equal("Los valores de lo que gobierna la holgura vertical y la holgura horizontal cambiaron desde que se abrió el rack aquí: "
                     + "no se escribió nada." + Reopen, revalued.Reason);

        // The same register: it writes.
        Assert.True(RackDoorRules.PlanSelectiveApply(RackEmbedDocument.KindSelective, AuthoredBoth(), Register(10.0), WriteOf(both)).CanWrite);
    }

    // Both holguras governed by the project variable.
    private static string AuthoredBoth()
    {
        var document = SelectivePalletDesignDocument.From(Design(6.0), RackId, "Selectivo A");
        document.PropertyValues = new Dictionary<string, SelectivePropertyValueDocument>
        {
            [ProjectPropertyIds.SelectiveVerticalClearanceToken] = SelectivePropertyValueDocument.ToProjectVariable(VarId),
            [ProjectPropertyIds.SelectivePalletToleranceToken] = SelectivePropertyValueDocument.ToProjectVariable(VarId),
        };
        document.SchemaVersion = SelectivePalletDesignDocument.PromotedSchemaVersion;
        return new SelectivePalletDesignStore().Serialize(document);
    }

    [Fact]
    public void AWriteIsRefusedWhenTheRackWouldNotOpenNowOrIsNotAReadableSelectivo()
    {
        var json = Authored(bound: true);
        var read = RackDoorRules.AnswerForSelectiveOpen(5, RackId, RackEmbedDocument.KindSelective, json, Register(10.0));

        var deleted = RackDoorRules.PlanSelectiveApply(RackEmbedDocument.KindSelective, json, ProjectVariablesReadResult.Absent(), WriteOf(read));
        Assert.False(deleted.CanWrite);
        Assert.Equal(SelectiveEditorOpen.Resolve(new SelectivePalletDesignStore().Deserialize(json), ProjectVariablesReadResult.Absent()).Error
                     + " No se escribió nada.", deleted.Reason);

        Assert.Equal("El rack del dibujo no es un Selectivo legible: no se escribió nada.",
            RackDoorRules.PlanSelectiveApply(RackEmbedDocument.KindDynamic, json, Register(10.0), WriteOf(read)).Reason);
        Assert.Equal("El rack del dibujo no es un Selectivo legible: no se escribió nada.",
            RackDoorRules.PlanSelectiveApply(RackEmbedDocument.KindSelective, "{", Register(10.0), WriteOf(read)).Reason);
    }

    // ------------------------------------------------------------------ I-74: the observation of the opening and R0..R3 (Proposal V5 §6.1)

    private const string X = "5c1e2b9a-7d34-4e6f-9a10-3b8c7d2e4f51";
    private const string Y = "9e7d6c5b-4a39-4281-b7f6-0d1c2b3a4e95";
    private const string Z = "2f4a6c8e-1b3d-4e5f-8a7b-9c0d1e2f3a4b";
    private const string Reopen = " Cierra el editor (los cambios de la ventana se pierden) y vuelve a abrirlo con «Editar aquí».";
    private const string NothingWritten = " No se escribió nada.";

    private static readonly Lazy<RackCatalog> LoadedCatalog = new(() => JsonRackCatalogProvider.FromBaseDirectory().Load());

    private static RackCatalog Catalog => LoadedCatalog.Value;

    private static readonly SelectivePalletDesignStore Store = new();

    private static ProjectVariableDefinitionDocument Value(double value) => new() { Kind = "literal", Value = value };

    private static ProjectVariableDefinitionDocument Refers(string id)
        => new() { Kind = "expression", Expression = BoundExpression.Reference(SymbolId.ProjectVariable(id)) };

    private static ProjectVariablesReadResult Variables(params (string Id, string Name, ProjectVariableDefinitionDocument Definition)[] variables)
    {
        var document = ProjectVariablesDocument.CreateNew();
        document.Variables = variables.Select(v => new ProjectVariableDocument
        {
            VariableId = v.Id,
            Name = v.Name,
            Type = VariableType.Length.ToString(),
            Definition = v.Definition,
        }).ToList();
        return ProjectVariablesReadResult.Readable(document);
    }

    private static SelectivePalletDesign Copy(SelectivePalletDesign design)
        => Store.Deserialize(Store.Serialize(SelectivePalletDesignDocument.From(design, null, null)))!.ToDomain();

    // A formed Selectivo of the product catalogue (the new rack of the window: post peralte 3 in). With «rest», F1 is split in two tramos
    // that leave that much room for the last one at 3 in: 0.6 in fits at 3 in and no longer fits at 4 in (each intermediate post takes more
    // with more peralte; SelectivePeralteForAllPostsTests).
    private static SelectivePalletDesign CatalogDesign(double? rest = null)
    {
        var draft = SelectiveDraftEditor.CreateNew(Catalog);
        Assert.True(draft.System != null, draft.LastError);
        Assert.Equal(3.0, draft.PostPeralte);
        if (rest.HasValue)
        {
            var probe = SelectiveSegmentFit.Of(draft.System!, draft.Catalog, new[] { 0 }, 0, new[] { 10.0 }, 2);
            var first = probe.Width - probe.PostOverhead - rest.Value;
            Assert.False(draft.SetSegments(0, new[] { new SelectiveSegment { Length = first, Loaded = true }, new SelectiveSegment { Loaded = true } }).Refused);
            Assert.True(draft.Recompose(), draft.LastError);
        }

        return Copy(draft.Design!);
    }

    // The authored JSON of the drawing: the design, its post peralte authored as «literal», and the entry of the post peralte when given.
    private static string Drawing(SelectivePalletDesign design, SelectivePropertyValueDocument? peralte = null, double literal = 3.0)
    {
        var document = SelectivePalletDesignDocument.From(design, RackId, "Selectivo A");
        document.PostPeralte = literal;
        if (peralte != null)
        {
            document.PropertyValues = new Dictionary<string, SelectivePropertyValueDocument> { [ProjectPropertyIds.SelectivePostPeralteToken] = peralte };
            if (document.SchemaVersion == SelectivePalletDesignDocument.CurrentSchemaVersion)
                document.SchemaVersion = SelectivePalletDesignDocument.PromotedSchemaVersion;
        }

        return Store.Serialize(document);
    }

    private static SelectivePropertyValueDocument Ref(string id) => SelectivePropertyValueDocument.ToProjectVariable(id);

    // What the window opened (it must open); the write carries its observation (WriteOf).
    private static SelectiveDesignRead Opened(string json, ProjectVariablesReadResult registry)
    {
        var read = RackDoorRules.AnswerForSelectiveOpen(5, RackId, RackEmbedDocument.KindSelective, json, registry);
        Assert.True(read.Opens, read.Reason);
        return read;
    }

    // A write of the opened rack with the post peralte of the draft at «peralte» and its final state «final»; the system is the one the
    // design draws, unless another one is given.
    private static SelectiveDoorWrite PeralteWrite(SelectiveDesignRead read, double peralte, LinkedPropertyEditState final, SelectiveRackSystem? system = null)
    {
        var write = WriteOf(read, design => { design.PostPeralte = peralte; return design; });
        var finals = write.LinkedPropertyFinalStates.ToDictionary(pair => pair.Key, pair => pair.Value);
        finals[Peralte] = final;
        return write with { System = system ?? new SelectiveGeometryResolver().Resolve(write.Design, Catalog), LinkedPropertyFinalStates = finals };
    }

    private static SelectiveApplyPlan Plan(string json, ProjectVariablesReadResult registry, SelectiveDoorWrite write, RackCatalog? catalog)
        => RackDoorRules.PlanSelectiveApply(RackEmbedDocument.KindSelective, json, registry, write, catalog);

    private static LinkedPropertyEditState RefState(double frozen, string id) => LinkedPropertyEditState.Reference(frozen, VariableId.Parse(id));

    // P-16 (I-06, §5.1 site 1 over the output): a write that turns a formed rack whose peralte is bound into a structural one is refused by
    // the rule. X is 3 in, the width of the channel of the structural post, so the effective peralte does not move: nothing but the rule
    // (no rebound, no revalued, no R3) can refuse it.
    [Fact]
    public void AWriteThatTurnsAFormedRackWithThePeralteLinkedStructuralIsRefused()
    {
        var registry = Variables((X, "Peralte", Value(3.0)));
        var json = Drawing(CatalogDesign(), Ref(X));
        var read = Opened(json, registry);
        var write = WriteOf(read, design =>
        {
            design.HeaderConstruction = FrameConstruction.StructuralBolted;
            design.PostId = StructuralHeaderFixtures.Post;
            design.PostPeralte = 3.0;
            return design;
        });
        Assert.True(write.LinkedPropertyFinalStates[Peralte].IsReference);

        var plan = Plan(json, registry, write, Catalog);

        Assert.False(plan.CanWrite);
        Assert.Null(plan.Saved);
        Assert.Contains(SelectiveFormedOnlyBinding.RefusalText, plan.Reason, StringComparison.Ordinal);
        Assert.EndsWith(NothingWritten, plan.Reason, StringComparison.Ordinal);
    }

    // P-17 (I-08): the refusals of concurrency name the post peralte «el peralte del poste», never its token, and every property whose value
    // moved — in the drawing (R1) or since the draft (R2) — goes in ONE message. The texts of the holguras do not change (the tests above).
    [Fact]
    public void TheRefusalsOfConcurrencyCallItThePeralteOfThePostAndJoinEveryRevaluedPropertyInOneMessage()
    {
        // Rebound: opened with the peralte bound to X; meanwhile the drawing bound it to Y.
        var registry = Variables((X, "Peralte", Value(3.0)), (Y, "Otro peralte", Value(3.0)));
        var bound = Opened(Drawing(CatalogDesign(), Ref(X)), registry);
        var rebound = Plan(Drawing(CatalogDesign(), Ref(Y)), registry, PeralteWrite(bound, 3.0, RefState(3.0, X)), Catalog);
        Assert.False(rebound.CanWrite);
        Assert.Equal("El vínculo del peralte del poste cambió en el dibujo desde que se abrió el rack aquí: no se escribió nada." + Reopen, rebound.Reason);

        // Revalued: the clearance is bound to V and its value moved in the drawing (R1); the peralte was bound to X in the draft and X
        // moved since (R2). One message names both, in the order of the labels.
        var withClearance = new Func<SelectivePalletDesign, string>(design =>
        {
            var document = SelectivePalletDesignDocument.From(design, RackId, "Selectivo A");
            document.PropertyValues = new Dictionary<string, SelectivePropertyValueDocument>
            {
                [ProjectPropertyIds.SelectiveVerticalClearanceToken] = SelectivePropertyValueDocument.ToProjectVariable(VarId),
            };
            document.SchemaVersion = SelectivePalletDesignDocument.PromotedSchemaVersion;
            return Store.Serialize(document);
        });
        var json = withClearance(CatalogDesign());
        var opened = Opened(json, Variables((VarId, "Holgura estándar", Value(10.0)), (X, "Peralte", Value(4.0))));
        var write = PeralteWrite(opened, 4.0, RefState(3.0, X));
        var revalued = Plan(json, Variables((VarId, "Holgura estándar", Value(12.0)), (X, "Peralte", Value(5.0))), write, Catalog);

        Assert.False(revalued.CanWrite);
        Assert.Null(revalued.Saved);
        Assert.Equal("Los valores de lo que gobierna la holgura vertical y el peralte del poste cambiaron desde que se abrió el rack aquí: "
                     + "no se escribió nada." + Reopen, revalued.Reason);
        Assert.DoesNotContain(ProjectPropertyIds.SelectivePostPeralteToken, rebound.Reason + revalued.Reason, StringComparison.Ordinal);
    }

    // P-22 (I-08, R1): moving a bound peralte from X to Y in the draft, with nothing changed in the drawing, is written. The rule of
    // before («drawing ≠ final») refused every change of a binding.
    [Fact]
    public void ARefToAnotherRefWithNothingChangedInTheDrawingIsWritten()
    {
        var registry = Variables((X, "Peralte", Value(3.0)), (Y, "Peralte alto", Value(3.5)));
        var json = Drawing(CatalogDesign(), Ref(X));
        var read = Opened(json, registry);

        var plan = Plan(json, registry, PeralteWrite(read, 3.5, RefState(3.0, Y)), Catalog);

        Assert.True(plan.CanWrite, plan.Reason);
        Assert.NotNull(plan.Saved);
    }

    // P-22 (I-08, R1 rebound): the drawing bound the peralte to another variable since the window opened it.
    [Fact]
    public void AWriteIsRefusedWhenThePeralteWasReboundInTheDrawingSinceItOpened()
    {
        var registry = Variables((X, "Peralte", Value(3.0)), (Y, "Otro peralte", Value(3.0)));
        var read = Opened(Drawing(CatalogDesign(), Ref(X)), registry);
        var write = PeralteWrite(read, 3.0, RefState(3.0, X));

        foreach (var now in new[] { Drawing(CatalogDesign(), Ref(Y)), Drawing(CatalogDesign()) })
        {
            var plan = Plan(now, registry, write, Catalog);
            Assert.False(plan.CanWrite);
            Assert.Null(plan.Saved);
            Assert.Equal("El vínculo del peralte del poste cambió en el dibujo desde que se abrió el rack aquí: no se escribió nada." + Reopen, plan.Reason);
        }
    }

    // P-22.3 (I-08, R1 on the literal of the opening): linking freezes the literal the window opened; if the drawing changed it since, the
    // link would freeze a value nobody saw.
    [Fact]
    public void AWriteThatLinksThePeralteIsRefusedWhenTheLiteralItWouldFreezeChangedInTheDrawing()
    {
        var registry = Variables((X, "Peralte", Value(3.0)));
        var read = Opened(Drawing(CatalogDesign()), registry);
        var write = PeralteWrite(read, 3.0, RefState(3.0, X));

        var plan = Plan(Drawing(CatalogDesign(), literal: 3.5), registry, write, Catalog);

        Assert.False(plan.CanWrite);
        Assert.Null(plan.Saved);
        Assert.Equal("El vínculo del peralte del poste cambió en el dibujo desde que se abrió el rack aquí: no se escribió nada." + Reopen, plan.Reason);

        // The same write over the drawing as it was opened is written.
        Assert.True(Plan(Drawing(CatalogDesign()), registry, write, Catalog).CanWrite);
    }

    // P-22 (I-08): the observation is immutable in depth, and the door keeps it with «with» through the snapshot of the draft and the write.
    [Fact]
    public void TheObservationIsImmutableAndTheDoorKeepsItWithWith()
    {
        var registry = Variables((X, "Peralte", Value(3.0)));
        var json = Drawing(CatalogDesign(), Ref(X));
        var read = Opened(json, registry);
        var observation = read.Opening;

        // It is what Observe gives on the same opening, by value; and what it holds does not move with its source.
        var open = SelectiveEditorOpen.Resolve(Store.Deserialize(json), registry);
        Assert.Equal(SelectiveOpeningObservation.Observe(open), observation);
        Assert.NotNull(observation);
        var again = SelectiveOpeningObservation.Observe(open);
        ((IDictionary<PropertyId, LinkedPropertyEditState>)open.LinkedPropertyStates)[Peralte] = LinkedPropertyEditState.Literal(99.0);
        open.Design.PostPeralte = 99.0;
        Assert.True(again.TryGet(Peralte, out var kept));
        Assert.Equal(RefState(3.0, X), kept.State);
        Assert.Equal(3.0, kept.Effective);
        Assert.Throws<NotSupportedException>(() => ((ICollection<PropertyId>)observation.Properties).Add(Peralte));

        // «with» keeps it, in the write and in the snapshot of the draft.
        var write = WriteOf(read);
        Assert.Same(observation, write.Opening);
        Assert.Same(observation, (write with { Name = "Otro" }).Opening);
        var snapshot = new SelectiveDraftSnapshot("{}", "Selectivo A", write.Design, write.System, write.LinkedPropertyFinalStates, observation);
        Assert.Same(observation, (snapshot with { Name = "Otro" }).Opening);
    }

    // P-22 (I-08, R0): a write of a rack that is in the drawing must carry its observation, even when nothing in it is linked; and the
    // observation must have the entry of every pertinent property.
    [Fact]
    public void AWriteOfAnExistingRackWithoutItsOpeningIsRefused()
    {
        var registry = Variables((X, "Peralte", Value(3.0)));
        var json = Drawing(CatalogDesign());
        var read = Opened(json, registry);
        var literal = WriteOf(read, design => { design.PalletTolerance = 3.0; return design; });
        Assert.True(Plan(json, registry, literal, Catalog).CanWrite);

        var without = Plan(json, registry, literal with { Opening = null }, Catalog);
        Assert.False(without.CanWrite);
        Assert.Null(without.Saved);
        Assert.EndsWith("no se escribió nada." + Reopen, without.Reason, StringComparison.Ordinal);

        // An observation without the entry of the peralte the write links.
        var open = SelectiveEditorOpen.Resolve(Store.Deserialize(json), registry);
        var partial = SelectiveOpeningObservation.Observe(SelectiveEditorOpenResult.Open(open.Design, open.VerticalClearance,
            open.LinkedPropertyStates.Where(pair => pair.Key != Peralte).ToDictionary(pair => pair.Key, pair => pair.Value)));
        var links = PeralteWrite(read, 3.0, RefState(3.0, X)) with { Opening = partial };
        var missing = Plan(json, registry, links, Catalog);
        Assert.False(missing.CanWrite);
        Assert.Equal(without.Reason, missing.Reason);
    }

    // P-24, the door (I-06, §5.1): a plan over a structural rack whose document carries the entry of the post peralte (H-1, edited outside
    // RackCad after the window opened it formed) is refused with the reason of the rule, and nothing is planned.
    [Fact]
    public void APlanOverAStructuralRackWithTheEntryOfThePeralteIsRefusedWithTheReasonOfTheFormedOnlyRule()
    {
        var registry = Variables((X, "Peralte", Value(3.0)));
        var formed = CatalogDesign();
        var read = Opened(Drawing(formed, Ref(X)), registry);
        var write = WriteOf(read);

        var structural = Copy(formed);
        structural.HeaderConstruction = FrameConstruction.StructuralBolted;
        structural.PostId = StructuralHeaderFixtures.Post;
        var plan = Plan(Drawing(structural, Ref(X)), registry, write, Catalog);

        Assert.False(plan.CanWrite);
        Assert.Null(plan.Saved);
        Assert.Contains(SelectiveFormedOnlyBinding.RefusalText, plan.Reason, StringComparison.Ordinal);
    }

    // P-28 (I-08, R2): the draft bound the peralte to X, a dependency the opening did not have; X changed since. R2 accredits the final
    // source again with the register of now: another result is a revalued, and a deleted variable, a cycle or a value ≤ 0 fail the
    // reconciliation.
    [Theory]
    [InlineData("otro resultado")]
    [InlineData("borrada")]
    [InlineData("ciclo")]
    [InlineData("cero")]
    public void AWriteIsRefusedWhenANewDependencyOfThePeralteChangedSinceTheDraft(string change)
    {
        var json = Drawing(CatalogDesign());
        var read = Opened(json, Variables((X, "Peralte", Value(4.0))));
        var write = PeralteWrite(read, 4.0, RefState(3.0, X));
        var now = change switch
        {
            "otro resultado" => Variables((X, "Peralte", Value(5.0))),
            "borrada" => Variables((Y, "Otra", Value(4.0))),
            "ciclo" => Variables((X, "Peralte", Refers(Z)), (Z, "Ciclo", Refers(X))),
            _ => Variables((X, "Peralte", Value(0.0))),
        };

        var plan = Plan(json, now, write, Catalog);

        Assert.False(plan.CanWrite);
        Assert.Null(plan.Saved);
        if (change == "otro resultado")
        {
            Assert.Equal("El valor de lo que gobierna el peralte del poste cambió desde que se abrió el rack aquí: no se escribió nada." + Reopen, plan.Reason);
        }
        else
        {
            var reconciled = LinkedPropertyReconciler.Reconcile(Store.Deserialize(json), write.Design, write.LinkedPropertyFinalStates, now, RackId, "Selectivo A");
            Assert.False(reconciled.IsSuccess);
            Assert.Equal(reconciled.Error + NothingWritten, plan.Reason);
        }
    }

    // P-29 (I-08, R1 on an unlink): unlinking materialises the value the window saw; if X went from 3 to 4 since, that is not the value of
    // the drawing any more.
    [Fact]
    public void UnlinkingThePeralteIsRefusedWhenItsVariableWentFrom3To4()
    {
        var json = Drawing(CatalogDesign(), Ref(X));
        var read = Opened(json, Variables((X, "Peralte", Value(3.0))));

        var plan = Plan(json, Variables((X, "Peralte", Value(4.0))), PeralteWrite(read, 3.0, LinkedPropertyEditState.Literal(3.0)), Catalog);

        Assert.False(plan.CanWrite);
        Assert.Null(plan.Saved);
        Assert.Equal("El valor de lo que gobierna el peralte del poste cambió desde que se abrió el rack aquí: no se escribió nada." + Reopen, plan.Reason);
    }

    [Fact]
    public void UnlinkingThePeralteIsWrittenWhenItsVariableIsStill3()
    {
        var registry = Variables((X, "Peralte", Value(3.0)));
        var json = Drawing(CatalogDesign(), Ref(X), literal: 2.5);
        var read = Opened(json, registry);

        var plan = Plan(json, registry, PeralteWrite(read, 3.0, LinkedPropertyEditState.Literal(3.0)), Catalog);

        Assert.True(plan.CanWrite, plan.Reason);
        Assert.NotNull(plan.Saved);
    }

    // P-30 (I-08): after a confirmed «Actualizar», the next write carries the observation of the confirmation (Confirmed.Opening), so a
    // second edit of the source has no false conflict; with the observation of the first opening, the drawing it wrote itself would look
    // rebound.
    [Fact]
    public void AfterAConfirmedUpdateASecondEditWithAnExpressionHasNoFalseConflict()
    {
        var registry = Variables((X, "Peralte", Value(3.0)));
        var json = Drawing(CatalogDesign());
        var read = Opened(json, registry);
        var first = PeralteWrite(read, 3.0, RefState(3.0, X));
        var plan = Plan(json, registry, first, Catalog);
        Assert.True(plan.CanWrite, plan.Reason);
        var persisted = Store.Serialize(LinkedPropertyReconciler.Reconcile(plan.Saved!, first.Design, first.LinkedPropertyFinalStates, registry, RackId, "Selectivo A").Authored);

        var confirmed = RackDoorRules.ConfirmSelectiveWrite(8, RackId, persisted, true, Views(persisted, 2), registry);
        Assert.NotNull(confirmed);
        Assert.True(confirmed!.IsLinked(Peralte));

        var expression = BoundExpression.Binary(BoundBinaryOperator.Multiply, BoundExpression.Reference(SymbolId.ProjectVariable(X)), BoundExpression.Number(1));
        var second = PeralteWrite(confirmed, 3.0, LinkedPropertyEditState.Expression(3.0, expression));
        Assert.Same(confirmed.Opening, second.Opening);

        var again = Plan(persisted, registry, second, Catalog);
        Assert.True(again.CanWrite, again.Reason);

        // With the observation of the first opening the same write is a false conflict.
        Assert.False(Plan(persisted, registry, second with { Opening = read.Opening }, Catalog).CanWrite);
    }

    private static IReadOnlyList<RackSiblingView> Views(string designJson, int count, string name = "Selectivo A")
        => Enumerable.Range(0, count).Select(i => new RackSiblingView("DEF-" + i, new RackEmbedDocument
        {
            Kind = RackEmbedDocument.KindSelective,
            View = i == 0 ? RackEmbedDocument.ViewFrontal : RackEmbedDocument.ViewPlanta,
            Id = RackId,
            Name = name,
            Design = designJson,
        })).ToList();

    // P-34l (I-08, I-13): the first insertion, confirmed, hands its observation to the next «Actualizar», and R0 admits it.
    [Fact]
    public void AfterAConfirmedFirstInsertionTheNextUpdateCarriesItsOpeningAndR0AdmitsIt()
    {
        var registry = Variables((X, "Peralte", Value(3.0)));
        var inserted = Store.Serialize(SelectivePalletDesignDocument.From(CatalogDesign(), RackId, "Selectivo 1"));

        var confirmed = RackDoorRules.ConfirmSelectiveInsertion(9, RackId, Views(inserted, 2, "Selectivo 1"), registry);
        Assert.NotNull(confirmed);
        Assert.Equal("Selectivo 1", confirmed!.Name);
        Assert.NotNull(confirmed.Opening);

        var next = WriteOf(confirmed, design => { design.PalletTolerance = 3.0; return design; });
        Assert.Same(confirmed.Opening, next.Opening);
        var plan = Plan(inserted, registry, next, Catalog);
        Assert.True(plan.CanWrite, plan.Reason);
    }

    // P-34l (I-08, I-13): without the confirmation of the first insertion there is no observation, and R0 refuses the next «Actualizar» with
    // the text that says to reopen it; nothing is planned, so nothing is written.
    [Fact]
    public void AfterAnUnconfirmedFirstInsertionTheNextUpdateIsRefusedByR0WithTheReopenText()
    {
        var registry = Variables((X, "Peralte", Value(3.0)));
        var inserted = Store.Serialize(SelectivePalletDesignDocument.From(CatalogDesign(), RackId, "Selectivo 1"));
        var read = RackDoorRules.AnswerForSelectiveOpen(5, RackId, RackEmbedDocument.KindSelective, inserted, registry);
        var next = WriteOf(read, design => { design.PalletTolerance = 3.0; return design; }) with { Opening = null };

        var plan = Plan(inserted, registry, next, Catalog);

        Assert.False(plan.CanWrite);
        Assert.Null(plan.Saved);
        Assert.EndsWith(Reopen, plan.Reason, StringComparison.Ordinal);
    }

    // P-46 (I-05, R3): the drawing has the literal 3 in and F1 split in tramos that fit at 3 in and not at 4 in; X = 4. The draft bound the
    // peralte to X with its design at 4 and its opening: nothing moved (no rebound, no revalued), so only R3 can refuse — and it does, naming
    // the front.
    [Fact]
    public void R3RefusesAWriteWhoseLinkedPeralteLeavesAMedioFrenteThatFittedWithNoRoomAndNamesIt()
    {
        var registry = Variables((X, "Peralte", Value(4.0)));
        var json = Drawing(CatalogDesign(rest: 0.6));
        var read = Opened(json, registry);

        var plan = Plan(json, registry, PeralteWrite(read, 4.0, RefState(3.0, X)), Catalog);

        Assert.False(plan.CanWrite);
        Assert.Null(plan.Saved);
        Assert.StartsWith("No se aplicó el peralte de 4 in: el medio frente de F1 dejaría de caber, porque cada poste intermedio ocupa más con más peralte. ",
            plan.Reason, StringComparison.Ordinal);
        Assert.EndsWith(" Ajusta antes sus tramos en «Matriz» (inspector del frente)." + NothingWritten + Reopen, plan.Reason, StringComparison.Ordinal);
    }

    // P-46 (control): a split that did not fit at 3 in either (the drawing has it whole already) is no reason.
    [Fact]
    public void R3DoesNotCountAMedioFrenteThatDidNotFitBefore()
    {
        var registry = Variables((X, "Peralte", Value(4.0)));
        var design = CatalogDesign(rest: 0.6);
        design.Bays[0].Segments[0].Length += 5.0;
        var json = Drawing(design);
        var read = Opened(json, registry);

        var plan = Plan(json, registry, PeralteWrite(read, 4.0, RefState(3.0, X)), Catalog);

        Assert.True(plan.CanWrite, plan.Reason);
    }

    // P-46 (control): X is still the value of the drawing: R3 does not fire.
    [Fact]
    public void R3WritesWhenTheVariableIsStillTheValueOfTheDrawing()
    {
        var registry = Variables((X, "Peralte", Value(3.0)));
        var json = Drawing(CatalogDesign(rest: 0.6));
        var read = Opened(json, registry);

        var plan = Plan(json, registry, PeralteWrite(read, 3.0, RefState(3.0, X)), Catalog);

        Assert.True(plan.CanWrite, plan.Reason);
    }

    // P-46: when R3 fires, a null or empty product catalogue cannot decide the fit: it fails closed.
    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void R3RefusesWithANullOrEmptyCatalogWhenItTriggers(bool none)
    {
        var registry = Variables((X, "Peralte", Value(4.0)));
        var json = Drawing(CatalogDesign(rest: 0.6));
        var read = Opened(json, registry);

        var plan = Plan(json, registry, PeralteWrite(read, 4.0, RefState(3.0, X)), none ? null : new RackCatalog());

        Assert.False(plan.CanWrite);
        Assert.Null(plan.Saved);
        Assert.Equal(SelectiveSplitFitGuard.MissingCatalogText, plan.Reason);
    }

    // P-46 (control): a literal edit — literal at the opening, in the drawing and in the final — does not reach R3, so it needs no catalogue.
    [Fact]
    public void R3IsNotEvaluatedForALiteralEditWithoutACatalog()
    {
        var registry = Variables((X, "Peralte", Value(4.0)));
        var json = Drawing(CatalogDesign(rest: 0.6));
        var read = Opened(json, registry);

        var plan = Plan(json, registry, PeralteWrite(read, 3.5, LinkedPropertyEditState.Literal(3.5)), catalog: null);

        Assert.True(plan.CanWrite, plan.Reason);

        // The same drawing with the peralte bound in the final does reach R3, and without a catalogue it is refused.
        Assert.Equal(SelectiveSplitFitGuard.MissingCatalogText, Plan(json, registry, PeralteWrite(read, 4.0, RefState(3.0, X)), catalog: null).Reason);
    }

    // P-46: the system of the write is not the one its design draws (here, the one of 3 in with a design at 4 in, a split that fits at both):
    // the guard would judge a drawing that is not the one written.
    [Fact]
    public void R3RefusesWhenTheSystemOfTheWriteIsNotTheOneTheDesignWouldDraw()
    {
        var registry = Variables((X, "Peralte", Value(4.0)));
        var design = CatalogDesign(rest: 2.0);
        var json = Drawing(design);
        var read = Opened(json, registry);
        var stale = new SelectiveGeometryResolver().Resolve(read.EffectiveDesign()!, Catalog);
        Assert.True(Plan(json, registry, PeralteWrite(read, 4.0, RefState(3.0, X)), Catalog).CanWrite);

        var plan = Plan(json, registry, PeralteWrite(read, 4.0, RefState(3.0, X), stale), Catalog);

        Assert.False(plan.CanWrite);
        Assert.Null(plan.Saved);
        Assert.StartsWith("El borrador no coincide con lo que se dibujaría", plan.Reason, StringComparison.Ordinal);
        Assert.EndsWith(NothingWritten + Reopen, plan.Reason, StringComparison.Ordinal);
    }

    // ------------------------------------------------------------------ I-74 Lote 02: the holguras by the window (Proposal V3 §§4.1, 4.5, 6)

    private const string W = "6b3e9d1a-2c84-4f75-a0e6-8d1f3b5c7a92"; // a variable of a holgura

    // A formed Selectivo of the product catalogue with the horizontal holgura at «tolerance» and F1 split in two tramos that leave «rest» in
    // for the last one: with two pallets the larguero is 1.5 in shorter at 1.5 in than at 2 in, so 0.6 in fits at 2 in and not at 1.5 in.
    private static SelectivePalletDesign ToleranceDesign(double rest, double tolerance = 2.0)
    {
        var draft = SelectiveDraftEditor.CreateNew(Catalog);
        draft.PalletTolerance = tolerance;
        Assert.True(draft.Recompose(), draft.LastError);
        var probe = SelectiveSegmentFit.Of(draft.System!, draft.Catalog, new[] { 0 }, 0, new[] { 10.0 }, 2);
        var first = probe.Width - probe.PostOverhead - rest;
        Assert.False(draft.SetSegments(0, new[] { new SelectiveSegment { Length = first, Loaded = true }, new SelectiveSegment { Loaded = true } }).Refused);
        Assert.True(draft.Recompose(), draft.LastError);
        return Copy(draft.Design!);
    }

    // Whether F1 of «design» fits with the horizontal holgura at «tolerance».
    private static bool F1FitsAt(SelectivePalletDesign design, double tolerance)
    {
        var copy = Copy(design);
        copy.PalletTolerance = tolerance;
        return SelectiveSplitFitGuard.Fit(new SelectiveGeometryResolver().Resolve(copy, Catalog), Catalog).Entries.Single().Fits;
    }

    // The authored JSON of the drawing with the entries given (the peralte authored as the literal 3 in, as Drawing does).
    private static string LinkedDrawing(SelectivePalletDesign design, params (string Token, string VariableId)[] links)
    {
        var document = SelectivePalletDesignDocument.From(design, RackId, "Selectivo A");
        document.PostPeralte = 3.0;
        document.PropertyValues = links.ToDictionary(link => link.Token, link => SelectivePropertyValueDocument.ToProjectVariable(link.VariableId));
        document.SchemaVersion = SelectivePalletDesignDocument.PromotedSchemaVersion;
        return Store.Serialize(document);
    }

    // A write of the opened rack with the horizontal holgura of the draft at «tolerance» and its final state «final» (and, when given, the
    // peralte and its final state); the system is the one the design draws, unless another one is given.
    private static SelectiveDoorWrite ToleranceWrite(SelectiveDesignRead read, double tolerance, LinkedPropertyEditState final,
        SelectiveRackSystem? system = null, double? peralte = null, LinkedPropertyEditState? peralteFinal = null)
    {
        var write = WriteOf(read, design =>
        {
            design.PalletTolerance = tolerance;
            if (peralte.HasValue) design.PostPeralte = peralte.Value;
            return design;
        });
        var finals = write.LinkedPropertyFinalStates.ToDictionary(pair => pair.Key, pair => pair.Value);
        finals[Tolerance] = final;
        if (peralteFinal != null) finals[Peralte] = peralteFinal;
        return write with { System = system ?? new SelectiveGeometryResolver().Resolve(write.Design, Catalog), LinkedPropertyFinalStates = finals };
    }

    // A write of the opened rack made by the draft of the window: loaded with what the read hands it and its opening, edited, and written
    // from its snapshot, as the window writes it.
    private static SelectiveDoorWrite DraftWrite(SelectiveDesignRead read, Action<SelectiveDraftEditor> edit)
    {
        var draft = new SelectiveDraftEditor(Catalog);
        Assert.True(draft.LoadFrom(read.EffectiveDesign()!, read.LinkedPropertyStates, read.Name, read.LinkedVariableNames), draft.LastError);
        draft.SetOpening(read.Opening);
        edit(draft);
        var snapshot = draft.SnapshotForWrite()!;
        return new SelectiveDoorWrite(7, default, RackId, snapshot.Name, snapshot.Design, snapshot.System, snapshot.LinkedPropertyFinalStates,
            Opening: snapshot.Opening);
    }

    private static PropertyId Holgura(string key) => key == "tolerance" ? Tolerance : Clearance;

    // P-L02-08: a holgura linked in the draft of the window is planned on the rack read again, and the document written carries its source.
    [Theory]
    [InlineData("tolerance")]
    [InlineData("clearance")]
    public void AWriteThatLinksAHolguraIsPlannedOnTheRackReadAgainAndTheSavedDocumentCarriesItsSource(string holgura)
    {
        var property = Holgura(holgura);
        var value = property == Tolerance ? 5.0 : 8.0;
        var registry = Variables((W, "Holgura general", Value(value)));
        var json = Drawing(CatalogDesign());
        var read = Opened(json, registry);
        var frozen = LiteralOf(property, read.EffectiveDesign()!);
        var write = DraftWrite(read, draft => Assert.False(draft.SetLinkedSource(property, RefState(frozen, W), value).Refused));
        Assert.Equal(RefState(frozen, W), write.LinkedPropertyFinalStates[property]);

        var plan = Plan(json, registry, write, Catalog);

        Assert.True(plan.CanWrite, plan.Reason);
        Assert.NotNull(plan.Saved);
        var reconciled = LinkedPropertyReconciler.Reconcile(plan.Saved!, write.Design, write.LinkedPropertyFinalStates, registry, RackId, "Selectivo A");
        Assert.True(reconciled.IsSuccess, reconciled.Error);
        Assert.True(reconciled.Authored.TryGetBinding(property, out var variable));
        Assert.Equal(VariableId.Parse(W), variable);
        Assert.Equal(frozen, property == Tolerance ? reconciled.Authored.PalletTolerance : reconciled.Authored.VerticalClearance);
        Assert.Equal(value, LiteralOf(property, reconciled.Effective));
    }

    // P-L02-08: as AfterAConfirmedUpdateASecondEditWithAnExpressionHasNoFalseConflict, with a holgura edited twice in the draft of the window.
    [Theory]
    [InlineData("tolerance")]
    [InlineData("clearance")]
    public void AfterAConfirmedUpdateASecondEditOfTheSourceOfAHolguraHasNoFalseConflict(string holgura)
    {
        var property = Holgura(holgura);
        var value = property == Tolerance ? 5.0 : 8.0;
        var registry = Variables((W, "Holgura general", Value(value)));
        var json = Drawing(CatalogDesign());
        var read = Opened(json, registry);
        var frozen = LiteralOf(property, read.EffectiveDesign()!);
        var first = DraftWrite(read, draft => Assert.False(draft.SetLinkedSource(property, RefState(frozen, W), value).Refused));
        var plan = Plan(json, registry, first, Catalog);
        Assert.True(plan.CanWrite, plan.Reason);
        var persisted = Store.Serialize(LinkedPropertyReconciler.Reconcile(plan.Saved!, first.Design, first.LinkedPropertyFinalStates, registry, RackId, "Selectivo A").Authored);

        var confirmed = RackDoorRules.ConfirmSelectiveWrite(8, RackId, persisted, true, Views(persisted, 2), registry);
        Assert.NotNull(confirmed);
        Assert.True(confirmed!.IsLinked(property));

        var expression = BoundExpression.Binary(BoundBinaryOperator.Multiply, BoundExpression.Reference(SymbolId.ProjectVariable(W)), BoundExpression.Number(1));
        var second = DraftWrite(confirmed, draft => Assert.False(draft.SetLinkedSource(property, LinkedPropertyEditState.Expression(frozen, expression), value).Refused));
        Assert.Same(confirmed.Opening, second.Opening);

        var again = Plan(persisted, registry, second, Catalog);
        Assert.True(again.CanWrite, again.Reason);

        // With the observation of the first opening the same write is a false conflict.
        Assert.False(Plan(persisted, registry, second with { Opening = read.Opening }, Catalog).CanWrite);
    }

    // P-L02-13 (R3 with the horizontal holgura): the drawing has the literal 2 in and F1 split in tramos that fit at 2 in and not at 1.5 in;
    // W = 1.5. The draft bound the holgura to W with its design at 1.5 and its opening: nothing moved (no rebound, no revalued), so only R3
    // can refuse — and it does, naming the front and the cause.
    [Fact]
    public void R3RefusesAWriteWhoseLinkedToleranceLeavesAMedioFrenteThatFittedWithNoRoomAndNamesIt()
    {
        var registry = Variables((W, "Holgura horizontal", Value(1.5)));
        var design = ToleranceDesign(rest: 0.6);
        Assert.True(F1FitsAt(design, 2.0));
        Assert.False(F1FitsAt(design, 1.5));
        var json = Drawing(design);
        var read = Opened(json, registry);

        var plan = Plan(json, registry, ToleranceWrite(read, 1.5, RefState(2.0, W)), Catalog);

        Assert.False(plan.CanWrite);
        Assert.Null(plan.Saved);
        Assert.StartsWith("No se aplicó la holgura horizontal de 1.5 in: el medio frente de F1 dejaría de caber, "
                          + "porque el largo del larguero depende de la holgura horizontal. ", plan.Reason, StringComparison.Ordinal);
        Assert.EndsWith(" Ajusta antes sus tramos en «Matriz» (inspector del frente)." + NothingWritten + Reopen, plan.Reason, StringComparison.Ordinal);
    }

    // P-L02-13 (control): a split that did not fit at 2 in either (the drawing has it whole already) is no reason.
    [Fact]
    public void R3DoesNotCountAMedioFrenteThatDidNotFitBeforeTheToleranceMoved()
    {
        var registry = Variables((W, "Holgura horizontal", Value(1.5)));
        var design = ToleranceDesign(rest: 0.6);
        design.Bays[0].Segments[0].Length += 5.0;
        Assert.False(F1FitsAt(design, 2.0));
        var json = Drawing(design);
        var read = Opened(json, registry);

        var plan = Plan(json, registry, ToleranceWrite(read, 1.5, RefState(2.0, W)), Catalog);

        Assert.True(plan.CanWrite, plan.Reason);
    }

    // P-L02-13 (control): W is still the value of the drawing, or moves to one every medio frente still fits: it writes.
    [Theory]
    [InlineData(2.0)]
    [InlineData(1.9)]
    public void R3WritesWhenTheVariableOfTheToleranceStillLetsEveryMedioFrenteFit(double value)
    {
        var registry = Variables((W, "Holgura horizontal", Value(value)));
        var design = ToleranceDesign(rest: 0.6);
        Assert.True(F1FitsAt(design, value));
        var json = Drawing(design);
        var read = Opened(json, registry);

        var plan = Plan(json, registry, ToleranceWrite(read, value, RefState(2.0, W)), Catalog);

        Assert.True(plan.CanWrite, plan.Reason);
    }

    // P-L02-13: when R3 fires for the horizontal holgura, a null or empty product catalogue cannot decide the fit: it fails closed.
    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void R3RefusesWithANullOrEmptyCatalogWhenTheToleranceTriggersIt(bool none)
    {
        var registry = Variables((W, "Holgura horizontal", Value(1.5)));
        var json = Drawing(ToleranceDesign(rest: 0.6));
        var read = Opened(json, registry);

        var plan = Plan(json, registry, ToleranceWrite(read, 1.5, RefState(2.0, W)), none ? null : new RackCatalog());

        Assert.False(plan.CanWrite);
        Assert.Null(plan.Saved);
        Assert.Equal(SelectiveSplitFitGuard.MissingCatalogText, plan.Reason);
    }

    // P-L02-13 (control): the vertical holgura does not enter the fit (it is not in Inputs): bound to a variable that moves it, with no
    // catalogue, the write goes.
    [Fact]
    public void R3WritesWhenOnlyTheVerticalClearanceMoves()
    {
        var registry = Variables((W, "Holgura vertical", Value(8.0)));
        var json = Drawing(CatalogDesign(rest: 0.6));
        var read = Opened(json, registry);
        var write = WriteOf(read, design => { design.VerticalClearance = 8.0; return design; });
        var finals = write.LinkedPropertyFinalStates.ToDictionary(pair => pair.Key, pair => pair.Value);
        finals[Clearance] = RefState(6.0, W);

        var plan = Plan(json, registry, write with { LinkedPropertyFinalStates = finals }, catalog: null);

        Assert.True(plan.CanWrite, plan.Reason);
    }

    // P-L02-13 (K): a front that was whole in the drawing and that the draft splits in tramos that do not fit counts as one that fitted
    // (Broken: «not split before»), so R3 refuses it.
    [Fact]
    public void R3RefusesANewTramoThatDoesNotFitBecauseItCountsAsNotSplitBefore()
    {
        var registry = Variables((X, "Peralte", Value(4.0)));
        var json = Drawing(CatalogDesign());
        var read = Opened(json, registry);
        var split = CatalogDesign(rest: 0.6);
        var write = PeralteWrite(read, 4.0, RefState(3.0, X));
        var design = write.Design;
        design.Bays[0].Segments.Clear();
        foreach (var segment in split.Bays[0].Segments) design.Bays[0].Segments.Add(segment);
        write = write with { System = new SelectiveGeometryResolver().Resolve(Copy(design), Catalog) };

        var plan = Plan(json, registry, write, Catalog);

        Assert.False(plan.CanWrite);
        Assert.Null(plan.Saved);
        Assert.StartsWith("No se aplicó el peralte de 4 in: el medio frente de F1 dejaría de caber", plan.Reason, StringComparison.Ordinal);
        Assert.EndsWith(NothingWritten + Reopen, plan.Reason, StringComparison.Ordinal);
    }

    // P-L02-13 (V3 §6, AR-L02-03): the horizontal holgura was bound at the opening; the draft unlinked it and edited the literal to a value
    // that breaks F1. It is pertinent by the opening, so R3 measures the change and refuses it.
    [Fact]
    public void R3MeasuresAToleranceUnlinkedAndThenEditedAsALiteralThatBreaksAMedioFrente()
    {
        var registry = Variables((W, "Holgura horizontal", Value(2.0)));
        var json = LinkedDrawing(ToleranceDesign(rest: 0.6), (ProjectPropertyIds.SelectivePalletToleranceToken, W));
        var read = Opened(json, registry);
        Assert.True(read.IsLinked(Tolerance));

        var plan = Plan(json, registry, ToleranceWrite(read, 1.5, LinkedPropertyEditState.Literal(1.5)), Catalog);

        Assert.False(plan.CanWrite);
        Assert.Null(plan.Saved);
        Assert.StartsWith("No se aplicó la holgura horizontal de 1.5 in: el medio frente de F1 dejaría de caber", plan.Reason, StringComparison.Ordinal);
        Assert.EndsWith(NothingWritten + Reopen, plan.Reason, StringComparison.Ordinal);
    }

    // P-L02-13 (control): a literal edit of the horizontal holgura — literal at the opening, in the drawing and in the final — does not reach
    // R3, so it needs no catalogue (the guard of the draft is the one that keeps it, V3 §6).
    [Fact]
    public void R3IsNotEvaluatedForAToleranceLiteralAtTheOpeningInTheDrawingAndInTheFinal()
    {
        var registry = Variables((W, "Holgura horizontal", Value(1.5)));
        var json = Drawing(ToleranceDesign(rest: 0.6));
        var read = Opened(json, registry);

        var plan = Plan(json, registry, ToleranceWrite(read, 1.5, LinkedPropertyEditState.Literal(1.5)), catalog: null);

        Assert.True(plan.CanWrite, plan.Reason);
    }

    // P-L02-13 (V3 §6): the system of the write is not the one its design draws (here, the one of the drawing, with a split that fits at both):
    // the refusal names what changed, in the order of Inputs.
    [Theory]
    [InlineData("tolerancia")]
    [InlineData("peralte y tolerancia")]
    public void R3RefusesAStaleDraftNamingWhatChanged(string changed)
    {
        var both = changed == "peralte y tolerancia";
        var registry = both
            ? Variables((X, "Peralte", Value(4.0)), (W, "Holgura horizontal", Value(1.5)))
            : Variables((W, "Holgura horizontal", Value(1.5)));
        var json = Drawing(ToleranceDesign(rest: 5.0));
        var read = Opened(json, registry);
        var stale = new SelectiveGeometryResolver().Resolve(read.EffectiveDesign()!, Catalog);
        var write = ToleranceWrite(read, 1.5, RefState(2.0, W), peralte: both ? 4.0 : null, peralteFinal: both ? RefState(3.0, X) : null);
        Assert.True(Plan(json, registry, write, Catalog).CanWrite);

        var plan = Plan(json, registry, write with { System = stale }, Catalog);

        Assert.False(plan.CanWrite);
        Assert.Null(plan.Saved);
        Assert.Equal("El borrador no coincide con lo que se dibujaría con "
                     + (both ? "el peralte del poste y la holgura horizontal vigentes" : "la holgura horizontal vigente") + "." + NothingWritten + Reopen,
            plan.Reason);
    }

    // P-L02-19 (V3 §4.5): R1 and R2 name the horizontal holgura alone «la holgura horizontal», the name of its field in the window.
    [Theory]
    [InlineData("R1")]
    [InlineData("R2")]
    public void ARefusalOfTheHorizontalHolguraAloneCallsItLaHolguraHorizontal(string rule)
    {
        SelectiveApplyPlan plan;
        if (rule == "R1")
        {
            // Opened with the holgura of the rack; meanwhile the drawing bound it.
            var read = RackDoorRules.AnswerForSelectiveOpen(5, RackId, RackEmbedDocument.KindSelective, Authored(bound: false), Register(10.0));
            plan = RackDoorRules.PlanSelectiveApply(RackEmbedDocument.KindSelective, AuthoredTolerance(), Register(10.0), WriteOf(read));
        }
        else
        {
            // Opened bound to the variable; the variable has another value now.
            var read = RackDoorRules.AnswerForSelectiveOpen(5, RackId, RackEmbedDocument.KindSelective, AuthoredTolerance(), Register(10.0));
            Assert.True(read.IsLinked(Tolerance) && !read.IsLinked(Clearance), read.Reason);
            plan = RackDoorRules.PlanSelectiveApply(RackEmbedDocument.KindSelective, AuthoredTolerance(), Register(12.0), WriteOf(read));
        }

        Assert.False(plan.CanWrite);
        Assert.Null(plan.Saved);
        Assert.Equal(rule == "R1"
                ? "El vínculo de la holgura horizontal cambió en el dibujo desde que se abrió el rack aquí: no se escribió nada." + Reopen
                : "El valor de lo que gobierna la holgura horizontal cambió desde que se abrió el rack aquí: no se escribió nada." + Reopen,
            plan.Reason);
    }

    // Only the horizontal holgura governed by the project variable.
    private static string AuthoredTolerance()
    {
        var document = SelectivePalletDesignDocument.From(Design(6.0), RackId, "Selectivo A");
        document.PropertyValues = new Dictionary<string, SelectivePropertyValueDocument>
        {
            [ProjectPropertyIds.SelectivePalletToleranceToken] = SelectivePropertyValueDocument.ToProjectVariable(VarId),
        };
        document.SchemaVersion = SelectivePalletDesignDocument.PromotedSchemaVersion;
        return new SelectivePalletDesignStore().Serialize(document);
    }

    // ------------------------------------------------------------------ the wiring (AutoCAD cannot run here)

    private const string Commands = "src/RackCad.Plugin/VentanaRackCad/RackCadRackDoorCommands.cs";
    private const string Port = "src/RackCad.Plugin/VentanaRackCad/RackCadRackDoorPort.cs";

    [Fact]
    public void TheReadOfASelectivoIsACommandWithoutUndoThatDecidesWithTheRuleOnTheRegisterOfRackEditar()
    {
        var code = WorkspaceHostSource.Code(Commands);
        var read = Method(code, "public void ReadSelectiveDesign()");

        Assert.Contains("[CommandMethod(\"RACKSELECTIVOABRIR\", CommandFlags.NoUndoMarker | CommandFlags.NoHistory)]", code, StringComparison.Ordinal);
        Assert.Contains("RackCadRackDoorPort.TakePendingSelectiveRead()", read, StringComparison.Ordinal);
        Assert.Contains("pending.Document != RackCadRackDoorPort.KeyOf(document)", read, StringComparison.Ordinal);
        Assert.True(At(read, "RackSelectivoCommands.ReadProjectVariables(document, out _)") < At(read, "RackDoorRules.AnswerForSelectiveOpen("));

        // S-27 (M-10 of the review of the entrega 1): a rack that opens carries the dimension styles of the drawing, read as RACKEDITAR reads them.
        Assert.Contains("if (answer.Opens) answer = answer with { DimensionStyles = RackCommandSupport.ReadDimensionStyleNames(document) };", read, StringComparison.Ordinal);
        Assert.True(At(read, "RackDoorRules.AnswerForSelectiveOpen(") < At(read, "RackCommandSupport.ReadDimensionStyleNames(document)"));
        Assert.True(At(read, "RackCommandSupport.ReadDimensionStyleNames(document)") < At(read, "door?.AnswerSelectiveRead(answer);"));
    }

    [Fact]
    public void AReadCarriesTheDimensionStylesOnlyWhenTheCommandAddsThem()
    {
        // The new field is the last one and optional: the callers that do not send it keep working.
        var read = RackDoorRules.AnswerForSelectiveOpen(5, RackId, RackEmbedDocument.KindSelective, Authored(bound: false), ProjectVariablesReadResult.Absent());
        Assert.Null(read.DimensionStyles);
        Assert.Null(SelectiveDesignRead.Refused(5, RackId, null, null, "x").DimensionStyles);
        Assert.Equal(new[] { "ISO-25" }, (read with { DimensionStyles = new[] { "ISO-25" } }).DimensionStyles);
    }

    [Fact]
    public void TheWriteOfASelectivoPlansAgainThenUsesTheDrawingHalfOfRackEditarAndAnswersWithTheRule()
    {
        var code = WorkspaceHostSource.Code(Commands);
        var write = Method(code, "public void WriteSelectiveDesign()");

        Assert.Contains("[CommandMethod(\"RACKSELECTIVOAPLICAR\")]", code, StringComparison.Ordinal);
        var order = new[]
        {
            "RackCadRackDoorPort.TakePendingSelectiveWrite()",
            "door?.Started(pending.RequestId)",
            "pending.Document != RackCadRackDoorPort.KeyOf(document)",
            "RackCommandSupport.FindRackBlocks(document, pending.RackId)",
            "RackSelectivoCommands.ReadProjectVariables(document, out _)",
            "RackDoorRules.PlanSelectiveApply(",
            "RackSelectivoCommands.ApplySelectiveEdit(",
            "RackDoorRules.AnswerForApply(",
        };
        var at = -1;
        foreach (var step in order)
        {
            var next = write.IndexOf(step, at + 1, StringComparison.Ordinal);
            Assert.True(next > at, "out of order or missing: " + step);
            at = next;
        }

        Assert.DoesNotMatch(new System.Text.RegularExpressions.Regex(@"new\s+RackDesignWritten\s*\([^;]*,\s*true\s*,"), write);
    }

    [Fact]
    public void RackEditarAndTheWindowShareTheExtractedActualizarHalf()
    {
        var code = WorkspaceHostSource.Code("src/RackCad.Plugin/RackSelectivoCommands.cs");
        var edit = Method(code, "internal static void EditSelective(");
        var half = Method(code, "internal static (int Redrawn, int Erased) ApplySelectiveEdit(");

        // RACKEDITAR: the update goes through the extracted half, with the authored document and the register it read before opening.
        Assert.Contains("ApplySelectiveEdit(document, blockId, embed, saved, registry, window);", edit, StringComparison.Ordinal);
        // The half reconciles the final states of the editor and serializes the authored document once for every sibling.
        Assert.Contains("LinkedPropertyReconciler.Reconcile(", half, StringComparison.Ordinal);
        Assert.Contains("saved, design, window.LinkedPropertyFinalStates, registry, id, name", half, StringComparison.Ordinal);
        Assert.Equal(1, WorkspaceHostSource.Count(half, @"SelectivePalletDesignStore\(\)\.Serialize"));
        Assert.Contains("return (updatedFrontal + updatedLateral + updatedPlanta, erasedPhantoms);", half, StringComparison.Ordinal);
        Assert.Contains("return (0, 0);", half, StringComparison.Ordinal);
    }

    // P-34g (I-74, Proposal V5 §6.3): RACKSELECTIVOAPLICAR hands the half a report; after the half and the tab «Propiedades» it reads every
    // view of the identity again (the last write of the command is behind it) and the pure rule binds that re-read to what the half
    // persisted, with the register the half reconciled with; the answer carries the confirmed read. The adapter neither reconciles nor
    // serializes: the half fills the report with the JSON it serialized and with B-1 over its own counts and the views read again.
    [Fact]
    public void TheSelectivoApplyAdapterConfirmsAfterTheHalfThePropertiesAndTheReReadWithoutSerializingOrReconciling()
    {
        var write = Method(WorkspaceHostSource.Code(Commands), "public void WriteSelectiveDesign()");
        var order = new[]
        {
            "var report = new SelectiveWriteReport();",
            "RackSelectivoCommands.ApplySelectiveEdit(",
            "RackPropertiesDoorData.WithRackProperties(document, pending.RackId, write.Properties,",
            "RackDoorRules.AnswerForApply(pending.RequestId, pending.RackId, redrawn, erased)",
            "var after = RackCommandSupport.FindRackBlocks(document, pending.RackId);",
            "RackDoorRules.ConfirmSelectiveWrite(pending.RequestId, pending.RackId, report.PersistedJson, report.RedrawConfirmed, Views(after), registry,",
            "SelectiveLinkedContext.Of(catalog))",
            "door?.AnswerWrite(answer);",
        };
        var at = -1;
        foreach (var step in order)
        {
            var next = write.IndexOf(step, at + 1, StringComparison.Ordinal);
            Assert.True(next > at, "out of order or missing: " + step);
            at = next;
        }

        Assert.Matches(@"RackSelectivoCommands\.ApplySelectiveEdit\([^;]*,\s*report,\s*catalog\);", write);
        Assert.Matches(@"answer\s*=\s*answer\s+with\s*\{\s*Confirmed\s*=\s*RackDoorRules\.ConfirmSelectiveWrite\(", write);
        Assert.DoesNotMatch(@"\bSerialize\w*\(|\bReconcile\w*\(", write);

        var half = Method(WorkspaceHostSource.Code("src/RackCad.Plugin/RackSelectivoCommands.cs"), "internal static (int Redrawn, int Erased) ApplySelectiveEdit(");
        Assert.Matches(@"report\.PersistedJson\s*=\s*[^;]*\bupdateDesignJson\b", half);
        Assert.Matches(@"report\.RedrawConfirmed\s*=\s*RackCad\.Application\.VentanaRackCad\.UpdateAllVerification\.AfterRackWrite\(", half);
        Assert.True(At(half, "RackCommandSupport.EraseViewBlocks(document, staleViewBlocks)") < At(half, "UpdateAllVerification.AfterRackWrite("));
        Assert.True(At(half, "UpdateAllVerification.AfterRackWrite(") < At(half, "return (updatedFrontal + updatedLateral + updatedPlanta, erasedPhantoms);"));
    }

    // P-46 (I-74, Proposal V5 §6.1, R3): the callers of PlanSelectiveApply — RACKSELECTIVOAPLICAR and «Actualizar todo» before and inside its
    // transaction (RACKSELECTIVOINSERTAR is fixed with «Insertar vista…») — pass the catalogue the Plugin loads to draw, and the half is
    // reached only when the plan can write.
    [Fact]
    public void EveryCallerOfPlanSelectiveApplyPassesTheCatalogAndCallsTheHalfOnlyIfThePlanCanWrite()
    {
        const string Catalog = @"var\s+catalog\s*=\s*(RackCad\.Plugin\.Drawing\.)?LateralHeaderDrawService\.LoadCatalog\(\);\s*";
        const string Plan = @"var\s+plan\s*=\s*RackDoorRules\.PlanSelectiveApply\(embed\?\.Kind,\s*embed\?\.Design,\s*registry,\s*(write|item\.Selective),\s*RackCommandSupport\.LinkedContext\(_?document,\s*catalog\)\);\s*";

        var write = Method(WorkspaceHostSource.Code(Commands), "public void WriteSelectiveDesign()");
        Assert.Matches(Catalog + Plan + @"if\s*\(\s*!plan\.CanWrite\s*\)", write);
        Assert.True(At(write, "if (!plan.CanWrite)") < At(write, "RackSelectivoCommands.ApplySelectiveEdit("));

        var all = WorkspaceHostSource.Code("src/RackCad.Plugin/VentanaRackCad/RackCadUpdateAllCommands.cs");
        var before = Between(all, "public UpdateAllCheck Preflight(", "case UpdateAllSystem.Selective:", "case UpdateAllSystem.PushBack:");
        Assert.Matches(Catalog + Plan + @"return\s+plan\.CanWrite\s*\?", before);
        var inside = Between(all, "private UpdateAllApplied ApplyOne(", "case UpdateAllSystem.Selective:", "case UpdateAllSystem.PushBack:");
        Assert.Matches(Catalog + Plan + @"if\s*\(\s*!plan\.CanWrite\s*\)\s*return\s+UpdateAllApplied\.Failed\(plan\.Reason\);", inside);
        Assert.True(At(inside, "if (!plan.CanWrite)") < At(inside, "RackSelectivoCommands.ApplySelectiveEdit("));

        // The census of the Plugin: four callers, and every one passes the catalogue.
        var calls = WorkspaceHostSource.Files("src/RackCad.Plugin")
            .SelectMany(file => System.Text.RegularExpressions.Regex.Matches(file.Code, @"RackDoorRules\.PlanSelectiveApply\([^;]*;").Select(match => match.Value))
            .ToList();
        Assert.Equal(4, calls.Count);
        Assert.All(calls, call => Assert.Matches(@",\s*RackCommandSupport\.LinkedContext\(_?document,\s*catalog\)\);$", call));
    }

    // P-37 (I-74, Proposal V5 §7.3): the «Actualizar» half draws the system derived from the reconciled effective design (the helper of §7.3,
    // with the catalogue it draws with): after the reconciliation succeeds and before any view is redrawn; a system that cannot be derived
    // writes nothing, as a refusal of the reconciliation. The half resolves no link itself (SelectiveEditorOpenTests, ni Plugin ni UI).
    [Fact]
    public void TheActualizarHalfDrawsTheSystemDerivedFromTheReconciledEffective()
    {
        const string Selectivo = "src/RackCad.Plugin/RackSelectivoCommands.cs";
        var half = Method(WorkspaceHostSource.Code(Selectivo), "internal static (int Redrawn, int Erased) ApplySelectiveEdit(");

        Assert.Matches(@"SelectiveReconciledSystem\.For\(\s*design,\s*system,\s*reconciled\.Effective,\s*catalog,\s*out\s+", half);
        Assert.Equal(1, WorkspaceHostSource.Count(half, @"LateralHeaderDrawService\.LoadCatalog\(\)")); // one load, before the reconciliation
        Assert.True(At(half, "var catalog = products ?? LateralHeaderDrawService.LoadCatalog();") < At(half, "LinkedPropertyReconciler.Reconcile("));
        Assert.Matches(@"if\s*\(\s*!reconciled\.IsSuccess\s*\|\|\s*drawn\s*==\s*null\s*\)\s*\{[^}]*return\s*\(0,\s*0\);\s*\}", half);
        Assert.True(At(half, "LinkedPropertyReconciler.Reconcile(") < At(half, "SelectiveReconciledSystem.For("));
        Assert.True(At(half, "SelectiveReconciledSystem.For(") < At(half, "system = drawn;"));
        Assert.True(At(half, "system = drawn;") < At(half, "new SelectivePalletDesignStore().Serialize(reconciled.Authored)"));
        Assert.True(At(half, "system = drawn;") < At(half, "SelectiveDepthLayout.Count(system)"));
        // The system of the editor is only the input of the helper: every view is drawn with the one it returns.
        Assert.Equal(1, WorkspaceHostSource.Count(half, @"window\.SystemToInsert"));
        Assert.Equal(1, WorkspaceHostSource.Count(half, @"\bsystem\s*=\s*drawn\s*;"));
        Assert.DoesNotContain("SelectiveGeometryResolver", half, StringComparison.Ordinal);

        var raw = WorkspaceHostSource.Text(Selectivo);
        foreach (var resolving in new[] { "PropertyValues", "SelectivePropertyValueDocument", "VariableId", "ToProjectVariables", "SelectiveEffectiveDesignResolver" })
            Assert.DoesNotContain(resolving, raw, StringComparison.Ordinal);
    }

    // The text of a case of a member: from the case to the next one.
    private static string Between(string code, string member, string from, string to)
    {
        var body = code.Substring(At(code, member));
        body = body.Substring(At(body, from));
        return body.Substring(0, At(body, to));
    }

    [Fact]
    public void TheDoorKeepsTheSelectivoRequestsInTheirOwnSlotsAndAbandonsThem()
    {
        var port = WorkspaceHostSource.Code(Port);

        Assert.Contains("SelectiveReadCommand = \"RACKSELECTIVOABRIR\"", port, StringComparison.Ordinal);
        Assert.Contains("SelectiveWriteCommand = \"RACKSELECTIVOAPLICAR\"", port, StringComparison.Ordinal);
        Assert.Contains("class RackCadRackDoorPort : IRackCadSelectiveDoorPort", port, StringComparison.Ordinal);
        var abandon = Method(port, "public void Abandon(long requestId)");
        Assert.Contains("_pendingSelectiveRead = null", abandon, StringComparison.Ordinal);
        Assert.Contains("_pendingSelectiveWrite = null", abandon, StringComparison.Ordinal);
    }

    private static int At(string text, string what)
    {
        var at = text.IndexOf(what, StringComparison.Ordinal);
        Assert.True(at >= 0, "missing: " + what);
        return at;
    }

    // The body of a method, by matching braces from its signature.
    private static string Method(string code, string signature)
    {
        var at = At(code, signature);
        var open = code.IndexOf('{', at);
        var depth = 0;
        for (var i = open; i < code.Length; i++)
        {
            if (code[i] == '{') depth++;
            else if (code[i] == '}' && --depth == 0) return code.Substring(open, i - open + 1);
        }

        Assert.Fail("no body for " + signature);
        return string.Empty;
    }
}
