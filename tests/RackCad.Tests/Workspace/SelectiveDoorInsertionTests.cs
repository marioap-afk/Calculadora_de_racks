using System;
using System.Collections.Generic;
using System.Linq;
using RackCad.Application.Catalogs;
using RackCad.Application.Persistence;
using RackCad.Application.ProjectVariables;
using RackCad.Application.RackFrames;
using RackCad.Application.Systems.Selective;
using RackCad.Application.Systems.Shared;
using RackCad.Application.VentanaRackCad;
using RackCad.Domain.RackFrames;
using RackCad.Domain.Systems.Selective;
using RackCad.Domain.Systems.Shared;
using Xunit;
using static RackCad.Tests.DimensionViewScenarios;

namespace RackCad.Tests
{
    /// <summary>
    /// Selectivo E2, part A (I-64 A-14, line D): the rules of «Insertar vista…» and of the new Selectivo of the RackCad window that need
    /// no AutoCAD (<see cref="SelectiveDoorInsertion"/>), and the write of the door that carries them (<see cref="SelectiveDoorWrite"/>).
    /// </summary>
    public sealed class SelectiveDoorInsertionTests
    {
        private static SelectiveDoorWrite Write(SelectiveRackSystem system, IReadOnlyList<RackViewAddress> views = null, bool newRack = false, string rackId = "rack-1")
            => new SelectiveDoorWrite(3, default, rackId, "Selectivo A", new SelectivePalletDesign(), system, null, views, newRack);

        [Fact]
        public void ViewOptions_ListTheTwoFrontalsOfEachFondo_ThenTheCuts_ThenThePlan()
        {
            var catalog = Catalog;
            var system = Selective(DimensionDetail.Standard, twoFondos: true, catalog);
            var options = SelectiveDoorInsertion.ViewOptions(system, catalog);

            var fondos = SelectiveDepthLayout.Count(system);
            var cuts = new SelectiveLateralBuilder().Cortes(system, catalog);
            // I-78: a frontal per side of each fondo; the classic «Insertar varias…» keeps the left one alone.
            var expected = Enumerable.Range(0, fondos).SelectMany(i => new[]
                {
                    ("Frontal · fondo " + (i + 1) + " · lado izquierdo", RackViewAddress.Fondo(i)),
                    ("Frontal · fondo " + (i + 1) + " · lado derecho", RackViewAddress.Fondo(i, RackFondoSide.Right)),
                })
                .Concat(cuts.Select(cut => ("Lateral · poste " + (cut.PostIndex + 1), RackViewAddress.Post(cut.PostIndex))))
                .Append(("Planta", RackViewAddress.Whole(DimensionViewKind.Planta)))
                .ToList();

            Assert.Equal(2, fondos);
            Assert.NotEmpty(cuts);
            Assert.Equal(expected, options.Select(option => (option.Label, option.Address)).ToList());
        }

        [Fact]
        public void ViewOptions_WithoutASystem_OfferTheFrontalsOfOneFondoAndThePlan()
        {
            var options = SelectiveDoorInsertion.ViewOptions(null, null);
            Assert.Equal(new[] { "Frontal · fondo 1 · lado izquierdo", "Frontal · fondo 1 · lado derecho", "Planta" }, options.Select(option => option.Label).ToArray());
        }

        [Fact]
        public void DrawableViews_KeepTheOrder_DropRepeats_AndViewsTheRackCannotDraw()
        {
            var catalog = Catalog;
            var system = Selective(DimensionDetail.Standard, twoFondos: false, catalog);
            var post = new SelectiveLateralBuilder().Cortes(system, catalog).First().PostIndex;
            var chosen = new[]
            {
                RackViewAddress.Whole(DimensionViewKind.Planta),
                RackViewAddress.Fondo(0),
                RackViewAddress.Fondo(1),          // the rack has one fondo
                RackViewAddress.Post(post),
                RackViewAddress.Post(999),         // no cut there
                RackViewAddress.Fondo(0),          // repeated
            };

            var drawable = SelectiveDoorInsertion.DrawableViews(chosen, system, catalog);

            Assert.Equal(new[] { RackViewAddress.Whole(DimensionViewKind.Planta), RackViewAddress.Fondo(0), RackViewAddress.Post(post) }, drawable.ToArray());
            Assert.Empty(SelectiveDoorInsertion.DrawableViews(null, system, catalog));
        }

        [Fact]
        public void Write_WithoutViews_IsTheUpdateOfE1_AndPasses()
        {
            var write = new SelectiveDoorWrite(3, default, "rack-1", "Selectivo A", new SelectivePalletDesign(), null, null);
            Assert.False(write.Inserts);
            Assert.False(write.NewRack);
            Assert.Null(SelectiveDoorInsertion.RefusalOf(write));
        }

        [Fact]
        public void Write_WithViews_Inserts_AndANewRackNeedsViewsAndAnIdentity()
        {
            var views = new[] { RackViewAddress.Fondo(0) };
            Assert.True(Write(null, views).Inserts);
            Assert.Null(SelectiveDoorInsertion.RefusalOf(Write(null, views)));
            Assert.Null(SelectiveDoorInsertion.RefusalOf(Write(null, views, newRack: true)));
            Assert.NotNull(SelectiveDoorInsertion.RefusalOf(Write(null, Array.Empty<RackViewAddress>(), newRack: true)));
            Assert.NotNull(SelectiveDoorInsertion.RefusalOf(Write(null, views, newRack: true, rackId: " ")));
            Assert.NotNull(SelectiveDoorInsertion.RefusalOf(null));
        }

        [Theory]
        [InlineData(2, 0, 1)]
        [InlineData(2, 1, 0)]
        [InlineData(0, 0, 2)]
        [InlineData(0, 0, 0)]
        public void AnswerForInsert_IsTheAnswerOfDinamico(int redrawn, int erased, int inserted)
        {
            Assert.Equal(RackDoorRules.AnswerForInsert(5, "r", redrawn, erased, inserted), SelectiveDoorInsertion.AnswerForInsert(5, "r", redrawn, erased, inserted));
        }

        [Theory]
        [InlineData(3, "Selectivo 4")]
        [InlineData(1, null)]
        [InlineData(0, "Selectivo 4")]
        public void AnswerForNewRack_IsTheAnswerOfDinamico_WithTheAutomaticName(int placed, string name)
        {
            var answer = SelectiveDoorInsertion.AnswerForNewRack(5, "r", placed, name);
            Assert.Equal(RackDoorRules.AnswerForNewRack(5, "r", placed, name), answer);
            Assert.Equal(placed > 0, answer.Written);
        }

        // ------------------------------------------------------------------ RACKSELECTIVONUEVO (Selectivo E2, A2)

        private static readonly PropertyId Clearance = ProjectPropertyIds.SelectiveVerticalClearance;

        private static SelectiveDoorWrite NewWrite(SelectiveRackSystem system, IReadOnlyList<RackViewAddress> views,
            IReadOnlyDictionary<PropertyId, LinkedPropertyEditState> finals = null, string rackId = "nuevo-1", string name = "")
            => new SelectiveDoorWrite(9, default, rackId, name, new SelectivePalletDesign(), system, finals, views, NewRack: true);

        [Fact]
        public void PlanNewRack_InsertsTheChosenViewsTheDraftCanDraw_InTheirOrder_WithoutRepeats()
        {
            var catalog = Catalog;
            var system = Selective(DimensionDetail.Standard, twoFondos: true, catalog);
            var post = new SelectiveLateralBuilder().Cortes(system, catalog).Last().PostIndex;
            var chosen = new[]
            {
                RackViewAddress.Post(post),
                RackViewAddress.Fondo(1),
                RackViewAddress.Fondo(2),          // the draft has two fondos
                RackViewAddress.Whole(DimensionViewKind.Planta),
                RackViewAddress.Post(post),        // repeated
            };
            var literal = new Dictionary<PropertyId, LinkedPropertyEditState> { [Clearance] = LinkedPropertyEditState.Literal(6.0) };

            var plan = SelectiveDoorInsertion.PlanNewRack(NewWrite(system, chosen, literal), identityInDrawing: false, catalog);

            Assert.True(plan.CanInsert);
            Assert.Null(plan.Reason);
            Assert.Equal(new[] { RackViewAddress.Post(post), RackViewAddress.Fondo(1), RackViewAddress.Whole(DimensionViewKind.Planta) }, plan.Views.ToArray());
            Assert.Equal(SelectiveDoorInsertion.DrawableViews(chosen, system, catalog), plan.Views);
        }

        [Fact]
        public void PlanNewRack_RefusesWithoutADraft_ANonNewWrite_WithoutViewsOrIdentity_AndWithNothingDrawable()
        {
            var catalog = Catalog;
            var system = Selective(DimensionDetail.Standard, twoFondos: false, catalog);
            var views = new[] { RackViewAddress.Fondo(0) };

            static void Refused(SelectiveNewRackPlan plan, string reason)
            {
                Assert.False(plan.CanInsert);
                Assert.Empty(plan.Views);
                Assert.Equal(reason, plan.Reason);
            }

            Refused(SelectiveDoorInsertion.PlanNewRack(null, false, catalog), "No hay un borrador válido que insertar.");
            Refused(SelectiveDoorInsertion.PlanNewRack(NewWrite(null, views), false, catalog), "No hay un borrador válido que insertar.");
            Refused(SelectiveDoorInsertion.PlanNewRack(NewWrite(system, views) with { Design = null }, false, catalog), "No hay un borrador válido que insertar.");
            Refused(SelectiveDoorInsertion.PlanNewRack(NewWrite(system, views) with { NewRack = false }, false, catalog),
                "La petición no es la de un rack nuevo: no se insertó nada.");
            Refused(SelectiveDoorInsertion.PlanNewRack(NewWrite(system, Array.Empty<RackViewAddress>()), false, catalog),
                SelectiveDoorInsertion.RefusalOf(NewWrite(system, Array.Empty<RackViewAddress>())));
            Refused(SelectiveDoorInsertion.PlanNewRack(NewWrite(system, views, rackId: " "), false, catalog),
                "El rack nuevo no tiene identidad: no se insertó nada.");
            Refused(SelectiveDoorInsertion.PlanNewRack(NewWrite(system, new[] { RackViewAddress.Fondo(3), RackViewAddress.Post(999) }), false, catalog),
                "Ninguna de las vistas elegidas se puede dibujar con el borrador: no se insertó nada.");
        }

        [Fact]
        public void PlanNewRack_NeverInsertsOverARackOfTheDrawingWithTheSameIdentity_WithTheTextOfDinamico()
        {
            var catalog = Catalog;
            var system = Selective(DimensionDetail.Standard, twoFondos: false, catalog);

            var plan = SelectiveDoorInsertion.PlanNewRack(NewWrite(system, new[] { RackViewAddress.Fondo(0) }), identityInDrawing: true, catalog);

            Assert.False(plan.CanInsert);
            Assert.Equal(SelectiveDoorInsertion.IdentityInDrawingText, plan.Reason);
            // RACKDINAMICONUEVO refuses the same case with the same words.
            Assert.Contains("\"" + SelectiveDoorInsertion.IdentityInDrawingText + "\"", WorkspaceHostSource.Code(Commands), StringComparison.Ordinal);
        }

        [Fact]
        public void PlanNewRack_AsksTheRegisterOnlyForALink()
        {
            var catalog = Catalog;
            var system = Selective(DimensionDetail.Standard, twoFondos: false, catalog);
            var views = new[] { RackViewAddress.Fondo(0) };
            var bound = new Dictionary<PropertyId, LinkedPropertyEditState>
            {
                [Clearance] = LinkedPropertyEditState.Reference(6.0, VariableId.Parse("8a1d4e77-2c93-4b60-8f15-6e0b93a7c221")),
            };

            var refused = SelectiveDoorInsertion.PlanNewRack(NewWrite(system, views, bound), false, catalog);
            Assert.False(refused.CanInsert);
            Assert.Equal(UsableProjectVariablesRegistry.Accredit(null).Error + " No se insertó nada.", refused.Reason);

            // Literal states, or none, are what a new draft of the window carries: they pass.
            Assert.True(SelectiveDoorInsertion.PlanNewRack(NewWrite(system, views), false, catalog).CanInsert);
            Assert.True(SelectiveDoorInsertion.PlanNewRack(NewWrite(system, views,
                new Dictionary<PropertyId, LinkedPropertyEditState> { [Clearance] = LinkedPropertyEditState.Literal(6.0), [ProjectPropertyIds.SelectivePalletTolerance] = null }),
                false, catalog).CanInsert);
        }

        // P-32 (I-13), as I-74 Lote 03 leaves it (Proposal V3 §6.3): a new rack goes with its links, so any state that is not literal — of the
        // post peralte as of a holgura, a reference as a formula — needs a register that can be used, and the refusal is the cause of it.
        [Theory]
        [InlineData("peralte", "referencia")]
        [InlineData("peralte", "formula")]
        [InlineData("holgura", "referencia")]
        [InlineData("holgura", "formula")]
        public void PlanNewRack_RefusesThePeralteLinkedOrAnyNonLiteralState_WithTheCauseOfTheRegister(string property, string source)
        {
            var catalog = Catalog;
            var system = Selective(DimensionDetail.Standard, twoFondos: false, catalog);
            var id = VariableId.Parse("8a1d4e77-2c93-4b60-8f15-6e0b93a7c221");
            var state = source == "referencia"
                ? LinkedPropertyEditState.Reference(3.0, id)
                : LinkedPropertyEditState.Expression(3.0, RackCad.Application.Expressions.BoundExpression.Reference(
                    RackCad.Application.Expressions.SymbolId.ProjectVariable(id.Value)));
            var finals = new Dictionary<PropertyId, LinkedPropertyEditState>
            {
                [property == "peralte" ? ProjectPropertyIds.SelectivePostPeralte : Clearance] = state,
            };

            var refused = SelectiveDoorInsertion.PlanNewRack(NewWrite(system, new[] { RackViewAddress.Fondo(0) }, finals), false, catalog,
                ProjectVariablesReadResult.IncompatibleMajor("El registro es de otra versión."));

            Assert.False(refused.CanInsert);
            Assert.Empty(refused.Views);
            Assert.Equal("El registro es de otra versión. No se insertó nada.", refused.Reason);
        }

        // P-46 (I-05, Proposal V5 §6.1 R3) by «Insertar vista…»: the same plan as «Actualizar» (RACKSELECTIVOINSERTAR plans with
        // PlanSelectiveApply). The drawing has the literal 3 in and F1 split in tramos that fit at 3 in and not at 4 in; the draft bound the
        // peralte to X = 4 with its opening: R3 refuses and names the front.
        [Fact]
        public void InsertView_R3RefusesALinkedPeralteThatLeavesAMedioFrenteThatFittedWithNoRoom()
        {
            const string X = "5c1e2b9a-7d34-4e6f-9a10-3b8c7d2e4f51";
            var catalog = Catalog;
            var store = new SelectivePalletDesignStore();
            var draft = SelectiveDraftEditor.CreateNew(catalog);
            var probe = SelectiveSegmentFit.Of(draft.System, draft.Catalog, new[] { 0 }, 0, new[] { 10.0 }, 2);
            Assert.False(draft.SetSegments(0, new[]
            {
                new SelectiveSegment { Length = probe.Width - probe.PostOverhead - 0.6, Loaded = true },
                new SelectiveSegment { Loaded = true },
            }).Refused);
            Assert.True(draft.Recompose(), draft.LastError);
            Assert.Equal(3.0, draft.Design.PostPeralte);
            var json = store.Serialize(SelectivePalletDesignDocument.From(draft.Design, "rack-1", "Selectivo A"));

            var variables = ProjectVariablesDocument.CreateNew();
            variables.Variables = new List<ProjectVariableDocument>
            {
                new ProjectVariableDocument
                {
                    VariableId = X, Name = "Peralte", Type = VariableType.Length.ToString(),
                    Definition = new ProjectVariableDefinitionDocument { Kind = "literal", Value = 4.0 },
                },
            };
            var registry = ProjectVariablesReadResult.Readable(variables);
            var read = RackDoorRules.AnswerForSelectiveOpen(5, "rack-1", RackEmbedDocument.KindSelective, json, registry);
            Assert.True(read.Opens, read.Reason);

            var design = read.EffectiveDesign();
            design.PostPeralte = 4.0;
            var finals = read.LinkedPropertyStates.ToDictionary(pair => pair.Key, pair => pair.Value);
            finals[ProjectPropertyIds.SelectivePostPeralte] = LinkedPropertyEditState.Reference(3.0, VariableId.Parse(X));
            var insert = new SelectiveDoorWrite(3, default, "rack-1", "Selectivo A", design, new SelectiveGeometryResolver().Resolve(design, catalog),
                finals, new[] { RackViewAddress.Fondo(0) }, Opening: read.Opening);
            Assert.True(insert.Inserts);
            Assert.Null(SelectiveDoorInsertion.RefusalOf(insert));

            var plan = RackDoorRules.PlanSelectiveApply(RackEmbedDocument.KindSelective, json, registry, insert, catalog);

            Assert.False(plan.CanWrite);
            Assert.Null(plan.Saved);
            Assert.StartsWith("No se aplicó el peralte de 4 in: el medio frente de F1 dejaría de caber", plan.Reason, StringComparison.Ordinal);
            Assert.EndsWith(" No se escribió nada. Cierra el editor (los cambios de la ventana se pierden) y vuelve a abrirlo con «Editar aquí».",
                plan.Reason, StringComparison.Ordinal);
        }

        // P-L02-13 (I-74 Lote 02, Proposal V3 §6, R3) by «Insertar vista…» with the horizontal holgura: the drawing has the literal 2 in and F1
        // split in tramos that fit at 2 in and not at 1.5 in; the draft bound the holgura to W = 1.5 with its opening: R3 refuses and names
        // the front and the cause.
        [Fact]
        public void InsertView_R3RefusesALinkedToleranceThatLeavesAMedioFrenteThatFittedWithNoRoom()
        {
            const string W = "6b3e9d1a-2c84-4f75-a0e6-8d1f3b5c7a92";
            var catalog = Catalog;
            var store = new SelectivePalletDesignStore();
            var draft = SelectiveDraftEditor.CreateNew(catalog);
            draft.PalletTolerance = 2.0;
            Assert.True(draft.Recompose(), draft.LastError);
            var probe = SelectiveSegmentFit.Of(draft.System, draft.Catalog, new[] { 0 }, 0, new[] { 10.0 }, 2);
            Assert.False(draft.SetSegments(0, new[]
            {
                new SelectiveSegment { Length = probe.Width - probe.PostOverhead - 0.6, Loaded = true },
                new SelectiveSegment { Loaded = true },
            }).Refused);
            Assert.True(draft.Recompose(), draft.LastError);
            Assert.Equal(2.0, draft.Design.PalletTolerance);
            var json = store.Serialize(SelectivePalletDesignDocument.From(draft.Design, "rack-1", "Selectivo A"));

            var variables = ProjectVariablesDocument.CreateNew();
            variables.Variables = new List<ProjectVariableDocument>
            {
                new ProjectVariableDocument
                {
                    VariableId = W, Name = "Holgura horizontal", Type = VariableType.Length.ToString(),
                    Definition = new ProjectVariableDefinitionDocument { Kind = "literal", Value = 1.5 },
                },
            };
            var registry = ProjectVariablesReadResult.Readable(variables);
            var read = RackDoorRules.AnswerForSelectiveOpen(5, "rack-1", RackEmbedDocument.KindSelective, json, registry);
            Assert.True(read.Opens, read.Reason);

            var design = read.EffectiveDesign();
            design.PalletTolerance = 1.5;
            var finals = read.LinkedPropertyStates.ToDictionary(pair => pair.Key, pair => pair.Value);
            finals[ProjectPropertyIds.SelectivePalletTolerance] = LinkedPropertyEditState.Reference(2.0, VariableId.Parse(W));
            var insert = new SelectiveDoorWrite(3, default, "rack-1", "Selectivo A", design, new SelectiveGeometryResolver().Resolve(design, catalog),
                finals, new[] { RackViewAddress.Fondo(0) }, Opening: read.Opening);
            Assert.True(insert.Inserts);
            Assert.Null(SelectiveDoorInsertion.RefusalOf(insert));
            Assert.False(SelectiveSplitFitGuard.Fit(insert.System, catalog).Entries.Single().Fits);

            var plan = RackDoorRules.PlanSelectiveApply(RackEmbedDocument.KindSelective, json, registry, insert, catalog);

            Assert.False(plan.CanWrite);
            Assert.Null(plan.Saved);
            Assert.StartsWith("No se aplicó la holgura horizontal de 1.5 in: el medio frente de F1 dejaría de caber", plan.Reason, StringComparison.Ordinal);
            Assert.Contains("porque el largo del larguero depende de la holgura horizontal", plan.Reason, StringComparison.Ordinal);
            Assert.EndsWith(" No se escribió nada. Cierra el editor (los cambios de la ventana se pierden) y vuelve a abrirlo con «Editar aquí».",
                plan.Reason, StringComparison.Ordinal);
        }

        // ------------------------------------------------------------------ what is written is what was sent (M-1 of the review of E2)

        private const string Post = "POSTE_OMEGA_ATORNILLABLE_CON_TROQUEL_GOTA_DE_AGUA";
        private const string Beam = "LARGUERO_ESCALON_CAL14_3_REMACHES";

        private static SelectiveBayDesign Bay(int levels, bool floor = false)
        {
            var bay = new SelectiveBayDesign { FloorBeam = floor, FloorBeamRiseOverride = 4.0 };
            for (var level = 0; level < levels; level++)
                bay.Levels.Add(new SelectiveCell { Pallet = new Tarima { Frente = 42.0, Alto = 60.0 }, PalletCount = 2, BeamId = Beam, BeamPeralte = 4.0 });
            return bay;
        }

        // Two fondos (48 and 40 in deep) with a custom cabecera on P1 of fondo 2 that keeps the depth it was made with (42 in), not the rule
        // of its fondo (40 − 6 = 34 in), as an older document can carry it; recomposed by the draft of the window and copied as the window
        // sends it (SnapshotForWrite).
        private static SelectiveDraftSnapshot DraftWithACustomCabeceraOutOfItsRule(RackCatalog catalog)
        {
            var design = new SelectivePalletDesign
            {
                PostId = Post, PostPeralte = 3.0, PalletTolerance = 4.0, VerticalClearance = 6.0, FloorBeamRise = 4.0, PalletDepth = 48.0, DepthCount = 2,
            };
            design.Bays.Add(Bay(3, floor: true));
            design.Bays.Add(Bay(2));
            design.ExtraFondoBays.Add(new List<SelectiveBayDesign> { Bay(3, floor: true), Bay(3), Bay(3) });
            design.ExtraFondoDepths.Add(40.0);
            design.SeparatorLengths.Add(10.0);
            design.CabeceraFondoOverrides.Add(0.0);
            design.CabeceraFondoOverrides.Add(0.0);
            foreach (var peralte in new[] { 0.0, 0.0, 0.0, 0.0 }) design.PostPeraltes.Add(peralte);
            design.ExtraFondoPostCabeceras.Add(new List<RackFrameConfiguration>
            {
                new RackFrameConfigurationFactory(catalog).Build(RackFrameTemplateCatalog.FindStandardOrDefault(), Post, 96.0, 42.0),
            });

            var draft = new SelectiveDraftEditor(catalog);
            Assert.True(draft.LoadFrom(design, null, "Selectivo A"), draft.LastError);
            var snapshot = draft.SnapshotForWrite();
            Assert.NotNull(snapshot);
            Assert.Equal((42.0, 34.0), (snapshot!.Design.ExtraFondoPostCabeceras[0][0]!.Depth, SelectiveDepthLayout.CabeceraDepthOfFondo(snapshot.System, 1)));
            return snapshot;
        }

        private static string Serialized(SelectivePalletDesign design)
            => new SelectivePalletDesignStore().Serialize(SelectivePalletDesignDocument.From(design, null, null));

        [Fact]
        public void RackSelectivoInsertarAndNuevo_WriteTheDesignTheWindowSent_WhateverTheirPlanReadsOfTheSystem()
        {
            // M-1 of the review of the entrega 2: RACKSELECTIVOINSERTAR (DrawableViews) and RACKSELECTIVONUEVO (PlanNewRack) read the cuts of
            // the system of the write before they reconcile its design; the cuts impose the depth of its fondo on every custom cabecera
            // (ARQ-43-10). The system of the write is resolved from a copy of its own, so the design they write is the one that was sent, the
            // JSON the window keeps as «Limpio».
            var catalog = Catalog;
            var views = new[] { RackViewAddress.Post(0), RackViewAddress.Fondo(1), RackViewAddress.Whole(DimensionViewKind.Planta) };

            var sent = DraftWithACustomCabeceraOutOfItsRule(catalog);
            var insert = new SelectiveDoorWrite(3, default, "rack-1", sent.Name, sent.Design, sent.System, sent.LinkedPropertyFinalStates, views);
            Assert.Equal(views, SelectiveDoorInsertion.DrawableViews(insert.InsertViews, insert.System, catalog).ToArray());
            Assert.Equal(sent.DesignJson, Serialized(insert.Design));
            Assert.Equal(42.0, insert.Design.ExtraFondoPostCabeceras[0][0]!.Depth);

            var created = DraftWithACustomCabeceraOutOfItsRule(catalog);
            var nuevo = new SelectiveDoorWrite(9, default, "nuevo-1", created.Name, created.Design, created.System, created.LinkedPropertyFinalStates, views, NewRack: true);
            var plan = SelectiveDoorInsertion.PlanNewRack(nuevo, identityInDrawing: false, catalog);
            Assert.True(plan.CanInsert, plan.Reason);
            Assert.Equal(views, plan.Views.ToArray());
            Assert.Equal(created.DesignJson, Serialized(nuevo.Design));
            Assert.Equal(42.0, nuevo.Design.ExtraFondoPostCabeceras[0][0]!.Depth);
        }

        // ------------------------------------------------------------------ the wiring, on the source (the Plugin needs AutoCAD)

        private const string Commands = "src/RackCad.Plugin/VentanaRackCad/RackCadRackDoorCommands.cs";
        private const string Port = "src/RackCad.Plugin/VentanaRackCad/RackCadRackDoorPort.cs";

        [Fact]
        public void TheNewSelectivoIsACommandThatPlansWithTheRuleThenUsesTheDispatchOfNuevoAndAnswersWithTheRule()
        {
            var code = WorkspaceHostSource.Code(Commands);
            var command = WorkspaceHostSource.BodyOf(code, @"public void InsertNewSelective\(\)");

            Assert.Contains("[CommandMethod(\"RACKSELECTIVONUEVO\")]", code, StringComparison.Ordinal);
            InOrder(command,
                "RackCadRackDoorPort.TakePendingSelectiveNew()",
                "door?.Started(pending.RequestId)",
                "pending.Document != RackCadRackDoorPort.KeyOf(document)",
                "SelectiveDoorInsertion.PlanNewRack(",
                "RackCommandSupport.FindRackBlocks(document, pending.RackId).Count > 0",
                "if (!plan.CanInsert)",
                "RackMenuCommands.DispatchInsertion(document,",
                "SelectiveDraftOutcome.NewRackRequest(write.RackId, name, write.Design, write.System, plan.Views, plan.SealedJson, products)",
                "RackCommandSupport.FindRackBlocks(document, pending.RackId)",
                "SelectiveDoorInsertion.AnswerForNewRack(");
            // The dispatch of «Nuevo» warns about the units itself; the command does not warn twice.
            Assert.DoesNotContain("RackUnitsGuard.WarnIfNotInches", command, StringComparison.Ordinal);
            Assert.DoesNotMatch(new System.Text.RegularExpressions.Regex(@"new\s+RackDesignWritten\s*\([^;]*,\s*true\s*,"), command);
        }

        [Fact]
        public void InsertarVistaOfASelectivoPlansAgainThenUsesTheExtractedInsertarHalfOfRackEditar()
        {
            var code = WorkspaceHostSource.Code(Commands);
            var command = WorkspaceHostSource.BodyOf(code, @"public void InsertSelectiveViews\(\)");

            Assert.Contains("[CommandMethod(\"RACKSELECTIVOINSERTAR\")]", code, StringComparison.Ordinal);
            InOrder(command,
                "RackCadRackDoorPort.TakePendingSelectiveInsert()",
                "door?.Started(pending.RequestId)",
                "pending.Document != RackCadRackDoorPort.KeyOf(document)",
                "RackCommandSupport.FindRackBlocks(document, pending.RackId)",
                "SelectiveDoorInsertion.RefusalOf(write)",
                "RackSelectivoCommands.ReadProjectVariables(document, out _)",
                "RackDoorRules.PlanSelectiveApply(",
                "SelectiveDoorInsertion.DrawableViews(",
                "RackUnitsGuard.WarnIfNotInches(document)",
                "RackSelectivoCommands.InsertSelectiveViews(",
                "SelectiveDoorInsertion.AnswerForInsert(");
            Assert.DoesNotMatch(new System.Text.RegularExpressions.Regex(@"new\s+RackDesignWritten\s*\([^;]*,\s*true\s*,"), command);
        }

        [Fact]
        public void RackEditarInsertsThroughTheExtractedHalfAsBefore()
        {
            var code = WorkspaceHostSource.Code("src/RackCad.Plugin/RackSelectivoCommands.cs");
            var edit = WorkspaceHostSource.BodyOf(code, @"internal static void EditSelective\(");
            var half = WorkspaceHostSource.BodyOf(code, @"internal static int InsertSelectiveViews\(");

            // RACKEDITAR: the units warning before any block, then «Insertar» through the extracted half with the views of its window, and
            // nothing after it (the «Actualizar» half is not reached).
            InOrder(edit,
                "if (!window.UpdateOnly)",
                "RackUnitsGuard.WarnIfNotInches(document);",
                "if (!window.UpdateOnly)",
                "InsertSelectiveViews(document, blockId, embed, saved, registry, window, window.InsertionRequest.Views);",
                "return;",
                "ApplySelectiveEdit(document, blockId, embed, saved, registry, window);");
            // The half: the steps of the former branch, in its order.
            InOrder(half,
                "var insertId = string.IsNullOrWhiteSpace(embed.Id) ? window.RackId : embed.Id;",
                "LinkedPropertyReconciler.Reconcile(",
                "SerializeSelectiveAuthored(insertReconciled.Authored)",
                "RackViewCodec.Encode(RackSystemKind.SelectiveRack, requested[0])",
                "new SelectiveInsertPort(",
                "port.ScanAndClassifyOnce()",
                "port.CheckCustomProperties(membership)",
                "port.TryPrepare(address, membership, out var product, out var diagnostic)",
                "port.CreateRedrawPort(prepared[requested[0]])",
                "RackSiblingRedrawRun.Execute(membership, redrawPort)",
                "RackSiblingRedrawDisposition.DeferToFirstPlacement",
                "RackProductSourceKind.ExistingRack, RackSystemKind.SelectiveRack, insertId, requested",
                "driver.Execute(request)",
                "return batch.Report.PlacedCount;");
            // Each «return;» of the former branch before any view was placed is a refusal now (the reconciliation, the gate of the custom
            // properties, a preparation, the redraw and its mutation), and RACKEDITAR ignores it.
            Assert.Equal(5, WorkspaceHostSource.Count(half, @"return -1;"));
        }

        // P-34g (I-74, Proposal V5 §6.3): RACKSELECTIVOINSERTAR no longer infers the views redrawn from the views counted after
        // («blocks.Count - erased»): «written» follows the redraw of the views that existed as the half measured it — committed in its one
        // transaction before placing, or the mutation the first placement deferred applied. Without it the draft is not written, with the
        // text of AnswerForInsert. With it, the views of the identity are read again after the last write and the pure rule binds them to
        // what the half persisted, with the register the half reconciled with; the answer carries the confirmed read.
        [Fact]
        public void TheSelectivoInsertAdapterConfirmsAfterTheReReadAndUsesTheMeasuredRedraw()
        {
            var command = WorkspaceHostSource.BodyOf(WorkspaceHostSource.Code(Commands), @"public void InsertSelectiveViews\(\)");
            InOrder(command,
                "var report = new SelectiveWriteReport();",
                "RackSelectivoCommands.InsertSelectiveViews(",
                "if (placed < 0 || !report.RedrawConfirmed)",
                "SelectiveDoorInsertion.AnswerForInsert(pending.RequestId, pending.RackId, 0, 0,",
                "return;",
                "var after = RackCommandSupport.FindRackBlocks(document, pending.RackId);",
                "SelectiveDoorInsertion.AnswerForInsert(",
                "RackDoorRules.ConfirmSelectiveWrite(pending.RequestId, pending.RackId, report.PersistedJson, report.RedrawConfirmed, Views(after), registry,",
                "SelectiveLinkedContext.Of(catalog))",
                "door?.AnswerWrite(answer);");
            Assert.Matches(@"RackSelectivoCommands\.InsertSelectiveViews\([^;]*,\s*views,\s*report,\s*catalog,\s*RackCad\.Plugin\.Views\.RackViewRowPlacer\.For\(write\.Placement\)\);", command);
            Assert.Matches(@"answer\s*=\s*answer\s+with\s*\{\s*Confirmed\s*=\s*RackDoorRules\.ConfirmSelectiveWrite\(", command);
            Assert.DoesNotContain("blocks.Count - erased", command, StringComparison.Ordinal);
            Assert.DoesNotMatch(@"\bSerialize\w*\(|\bReconcile\w*\(", command);

            // The half measures the redraw and reports the JSON it serialized; the counts after the placement decide nothing.
            var half = WorkspaceHostSource.BodyOf(WorkspaceHostSource.Code("src/RackCad.Plugin/RackSelectivoCommands.cs"), @"internal static int InsertSelectiveViews\(");
            InOrder(half,
                "RackSiblingRedrawRun.Execute(membership, redrawPort)",
                "var redrawConfirmed = redraw.Outcome == RackSiblingRedrawOutcome.Committed;",
                "redrawPort.Mutate(units)",
                "redrawPort.Post(redraw.Plan, mutation);",
                "redrawConfirmed = true;",
                "report.PersistedJson = designJson;",
                "report.RedrawConfirmed = redrawConfirmed;",
                "driver.Execute(request)");
        }

        // P-34g (I-74, Proposal V5 §6.3): RACKSELECTIVONUEVO reads the register after the dispatch and, once the answer of the rule (and its
        // tab «Propiedades») says the rack was placed, confirms the first insertion on the views of the fresh identity read again after that
        // last write; the answer carries the confirmed read. It neither reconciles nor serializes.
        [Fact]
        public void TheNewSelectivoAdapterConfirmsTheInsertionAfterTheReReadOfTheDispatch()
        {
            var command = WorkspaceHostSource.BodyOf(WorkspaceHostSource.Code(Commands), @"public void InsertNewSelective\(\)");
            InOrder(command,
                "RackMenuCommands.DispatchInsertion(document,",
                "var placed = RackCommandSupport.FindRackBlocks(document, pending.RackId);",
                "var registry = RackSelectivoCommands.ReadProjectVariables(document, out _);",
                "door?.AnswerWrite(RackPropertiesDoorData.WithNewRackProperties(document, pending.RackId, write.Properties,",
                "SelectiveDoorInsertion.AnswerForNewRack(",
                "Confirmed = RackDoorRules.ConfirmSelectiveInsertion(pending.RequestId, pending.RackId,",
                "Views(RackCommandSupport.FindRackBlocks(document, pending.RackId)), registry, context, plan)",
                "SelectiveDoorInsertion.WithMovedValue(answer, plan, registry, context)");
            Assert.Matches(@"\{\s*Written:\s*true\s*\}\s*\w+\s*=>\s*\w+\s+with", command);
            Assert.Equal(1, WorkspaceHostSource.Count(command, @"RackDoorRules\.ConfirmSelectiveInsertion\("));
            Assert.DoesNotContain("ConfirmSelectiveWrite", command, StringComparison.Ordinal);
            Assert.DoesNotMatch(@"\bSerialize\w*\(|\bReconcile\w*\(", command);
        }

        // P-46 (I-74, Proposal V5 §6.1, R3): RACKSELECTIVOINSERTAR plans with the catalogue the Plugin loads to draw, and reaches the
        // «Insertar» half only when the plan can write.
        [Fact]
        public void InsertarVistaPassesTheCatalogToItsPlanAndCallsTheHalfOnlyIfThePlanCanWrite()
        {
            var command = WorkspaceHostSource.BodyOf(WorkspaceHostSource.Code(Commands), @"public void InsertSelectiveViews\(\)");
            Assert.Matches(@"var\s+registry\s*=\s*RackSelectivoCommands\.ReadProjectVariables\(document,\s*out\s+_\);\s*"
                           + @"var\s+catalog\s*=\s*(RackCad\.Plugin\.Drawing\.)?LateralHeaderDrawService\.LoadCatalog\(\);\s*"
                           + @"var\s+plan\s*=\s*RackDoorRules\.PlanSelectiveApply\(embed\?\.Kind,\s*embed\?\.Design,\s*registry,\s*write,\s*RackCommandSupport\.LinkedContext\(document,\s*catalog\)\);\s*"
                           + @"if\s*\(\s*!plan\.CanWrite\s*\)", command);
            InOrder(command, "if (!plan.CanWrite)", "RackSelectivoCommands.InsertSelectiveViews(");
        }

        // P-37 (I-74, Proposal V5 §7.3): the «Insertar» half draws — the redraw of the views that exist and the views it places — the system
        // derived from the reconciled effective design (the helper of §7.3, with the catalogue it draws with). A system that cannot be
        // derived refuses in the branch of the reconciliation, so the half keeps exactly five refusals (D-11).
        [Fact]
        public void TheInsertarHalfDrawsTheSystemDerivedFromTheReconciledEffective()
        {
            var half = WorkspaceHostSource.BodyOf(WorkspaceHostSource.Code("src/RackCad.Plugin/RackSelectivoCommands.cs"), @"internal static int InsertSelectiveViews\(");

            Assert.Matches(@"SelectiveReconciledSystem\.For\(\s*design,\s*system,\s*insertReconciled\.Effective,\s*catalog,\s*out\s+", half);
            Assert.Matches(@"if\s*\(\s*!insertReconciled\.IsSuccess\s*\|\|\s*drawn\s*==\s*null\s*\)\s*\{[^}]*return\s+-1;\s*\}", half);
            InOrder(half,
                "var catalog = products ?? LateralHeaderDrawService.LoadCatalog();",
                "LinkedPropertyReconciler.Reconcile(",
                "SelectiveLinkedContext.Of(catalog));",
                "SelectiveReconciledSystem.For(",
                "system = drawn;",
                "SerializeSelectiveAuthored(insertReconciled.Authored)",
                "new SelectiveInsertPort(document, blockId, embed, system, designJson,");
            // The system of the editor is only the input of the helper: the port draws with the one it returns.
            Assert.Equal(1, WorkspaceHostSource.Count(half, @"window\.SystemToInsert"));
            Assert.Equal(1, WorkspaceHostSource.Count(half, @"\bsystem\s*=\s*drawn\s*;"));
            Assert.DoesNotContain("SelectiveGeometryResolver", half, StringComparison.Ordinal);
            Assert.Equal(5, WorkspaceHostSource.Count(half, @"return -1;"));
        }

        [Fact]
        public void TheDoorSendsANewSelectivoToItsOwnCommandFirst_NeverWithoutViews_AndAbandonsItsSlot()
        {
            var port = WorkspaceHostSource.Code(Port);
            var request = WorkspaceHostSource.BodyOf(port, @"public RackCadClassicResult RequestSelectiveUpdate\(SelectiveDoorWrite write\)");

            Assert.Contains("SelectiveInsertCommand = \"RACKSELECTIVOINSERTAR\"", port, StringComparison.Ordinal);
            Assert.Contains("SelectiveNewCommand = \"RACKSELECTIVONUEVO\"", port, StringComparison.Ordinal);
            InOrder(request,
                "if (write.NewRack)",
                "SelectiveDoorInsertion.RefusalOf(write)",
                "SelectiveNewCommand + \" \"",
                "_pendingSelectiveNew = PendingCopy(write, document)",
                "var insert = write.Inserts;");
            // The refusal of part A («todavía no se puede insertar») is gone: the new Selectivo has its command.
            Assert.DoesNotContain("todavía no se puede insertar", port, StringComparison.Ordinal);

            var abandon = WorkspaceHostSource.BodyOf(port, @"public void Abandon\(long requestId\)");
            Assert.Contains("_pendingSelectiveInsert = null", abandon, StringComparison.Ordinal);
            Assert.Contains("_pendingSelectiveNew = null", abandon, StringComparison.Ordinal);
            Assert.Contains("internal static PendingSelectiveWrite TakePendingSelectiveNew()", port, StringComparison.Ordinal);
        }

        private static void InOrder(string text, params string[] steps)
        {
            var at = -1;
            foreach (var step in steps)
            {
                var next = text.IndexOf(step, at + 1, StringComparison.Ordinal);
                Assert.True(next > at, "out of order or missing: " + step);
                at = next;
            }
        }
    }
}
