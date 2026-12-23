#nullable enable
using System;
using System.Text.RegularExpressions;
using Xunit;

namespace RackCad.Tests
{
    /// <summary>
    /// I-79 (Lote 1, review of the lot, finding 2): the Plugin side of «Torre de picking», by its source, as <c>StructuralSectionDoorTests</c>
    /// guards «Perfil estructural»: RACKTORRE opens the page; RACKTORREINSERTAR takes the request, says it started, refuses another drawing or
    /// a wrong request, and draws the views with the point FIRST, ONE transaction and the regen after the commit, so one «U» undoes it;
    /// its report is a step of its own; the door keeps the request before handing it over and forgets it when abandoned.
    /// </summary>
    public class PickTowerPluginSourceTests
    {
        private const string Commands = "src/RackCad.Plugin/RackTorreCommands.cs";
        private const string Materializer = "src/RackCad.Plugin/Drawing/PickTower/PickTowerMaterializer.cs";
        private const string DoorPartial = "src/RackCad.Plugin/VentanaRackCad/RackCadRackDoorPort.PickTower.cs";

        [Fact]
        public void RackTorreOpensThePageOfTheWindow()
        {
            var command = WorkspaceHostSource.Code(Commands);

            Assert.Contains("[CommandMethod(\"RACKTORRE\", RackCadWindowShortcuts.WindowFlags)]", command);
            var open = WorkspaceHostSource.BodyOf(command, @"public void RackTorre\(\)");
            InOrder(open, "MdiActiveDocument", "RackCadWindowShortcuts.Open(document, new RackCadShortcutAsk(RackCadShortcutTarget.PickTower, null, null));",
                "catch (System.Exception ex)", "RackCommandSupport.Report(ex);");
        }

        [Fact]
        public void TheDoorCommandDrawsTheTowerOfThePageInOneUndoStepAndWordsItsReportApart()
        {
            var command = WorkspaceHostSource.Code(Commands);

            // No flags: the command keeps its undo marker, so ONE «U» undoes the whole insertion.
            Assert.Contains("[CommandMethod(\"RACKTORREINSERTAR\")]", command);
            var body = WorkspaceHostSource.BodyOf(command, @"public void RackTorreInsertar\(\)");
            InOrder(body, "RackCadRackDoorPort.TakePendingPickTowerInsert()", "if (pending == null)", "PickTowerDoorRules.NoRequestText",
                "door?.Started(pending.RequestId);", "pending.Document != RackCadRackDoorPort.KeyOf(document)", "PickTowerDoorRules.OtherDrawingText",
                "PickTowerDoorRules.RefusalOf(request)",
                // Lote 8 (D-72): «Insertar vista…» of a tower of the drawing, with the checks of «Actualizar»; and what its variables give now (I-74),
                // with the items of its BOM (Lote 9).
                "plan is { CanWrite: false }", "PickTowerDoorRules.NothingMissingText",
                "plan == null && (RackDoorRules.PickTowerWriteRefusal(request.Rack, registry, catalog, newRack: true)",
                "?? RackDoorRules.NewRackItemsRefusal(request.BomItems, registry, catalog)) is { } stale",
                "outcome = PickTowerInsertService.Insert(document, request, plan, blocks);",
                "catch (System.Exception ex)", "RackCommandSupport.Report(ex);", "answer = PickTowerDoorRules.Failed(request.RequestId, ex.Message, null, false);",
                "if (outcome != null)", "report = ReportOf(request, outcome);", "answer = AnswerOf(request, outcome, report, unitsWarned);",
                // Lote 9: the properties of a NEW tower, once it is in the drawing.
                "if (answer.Inserted && !request.IsOfATowerOfTheDrawing)", "RackPropertiesDoorData.WithNewRackProperties(document, answer.RackId, request.Properties, answer.AsWritten())",
                "door?.AnswerPickTowerInsert(answer);", "document.Editor.WriteMessage(\"\\n\" + report);");
            InOrder(body, "RackSelectivoCommands.ReadProjectVariables(document), LateralHeaderDrawService.LoadCatalog()",
                "plan = PickTowerEditRules.PlanWrite(request.RackId, request.Rack, request.BomItems, blocks.Select(view => view.Embed).ToList(), registry, catalog);");
            Assert.Equal(1, WorkspaceHostSource.Count(command, @"PickTowerInsertService\.Insert\("));
            Assert.Equal(1, WorkspaceHostSource.Count(body, @"RackUnitsGuard\.WarnIfNotInches\("));
            Assert.Equal(2, WorkspaceHostSource.Count(command, @"RackUnitsGuard\.WarnIfNotInches\(")); // Lote 5: RACKTORREAPLICAR warns too

            // The report is worded out of the try of the insertion: a failure there does not turn a drawn tower into «El dibujo no cambió».
            var tryBlock = body.Substring(body.IndexOf("try", StringComparison.Ordinal), body.IndexOf("catch (System.Exception ex)", StringComparison.Ordinal) - body.IndexOf("try", StringComparison.Ordinal));
            Assert.DoesNotContain("ReportOf", tryBlock);
            var report = WorkspaceHostSource.BodyOf(command, @"private static string ReportOf\(");
            InOrder(report, "try", "return PickTowerDoorRules.ReportOf(request.Rack, outcome.BlockNames, outcome.Placed,", "outcome.RackName);", "catch (System.Exception ex)",
                "RackCommandSupport.Report(ex);", "return null;");

            // Its answer: drawn but failed after the commit, failed before it, cancelled at the point, or drawn.
            var answer = WorkspaceHostSource.BodyOf(command, @"private static PickTowerInserted AnswerOf\(");
            InOrder(answer, "if (!outcome.Success && outcome.Placed)", "return PickTowerDoorRules.DrawnButFailed(", "if (!outcome.Success) return PickTowerDoorRules.Failed(request.RequestId, outcome.ErrorMessage, report, unitsWarned, outcome.LibraryBlocks);",
                "if (!outcome.Placed) return PickTowerDoorRules.Cancelled(", "? PickTowerDoorRules.Added(request.RequestId, outcome.BlockNames, report, unitsWarned, outcome.RackName, outcome.Missing, outcome.Erased)",
                ": PickTowerDoorRules.Inserted(request.RequestId, outcome.BlockNames, report, unitsWarned, outcome.RackName, outcome.Missing)) with { RackId = outcome.RackId };");

            // The command computes and materialises nothing of its own.
            Assert.DoesNotMatch(new Regex(@"StartTransaction|LockDocument|GetPoint|CreateBlockDefinition|InsertReference|ApplyRegen|SendStringToExecute|PickTowerPlans|PickTowerViews"), command);
        }

        [Fact]
        public void TheInsertionAsksThePointFirstAndDrawsInOneTransactionThenRegens()
        {
            var code = WorkspaceHostSource.Code(Materializer);
            var insert = WorkspaceHostSource.BodyOf(code, @"internal static PickTowerInsertOutcome Insert\(");

            InOrder(insert, "var keys = PickTowerDoorRules.KeysOf(request, plan?.Shown);", "GetPoint(new PromptPointOptions(PickTowerDoorRules.PointPromptOf(keys))", "if (point.Status != PromptStatus.OK) return PickTowerInsertOutcome.Cancelled();",
                "var committed = false;", "var imported = 0;",
                // Lote 4 (D-27, ADR-0073): the name of the rack, ONE identity and the design, and (Lote 7) every view built with the catalog of the
                // drawing half, all before the lock: a failure there leaves the drawing as it was.
                // Lote 8 (D-72): the views added to a tower of the drawing take ITS identity, its name and its design.
                "var rackId = plan == null ? Guid.NewGuid().ToString() : request.RackId.Trim();",
                "try", "rackName = plan?.Name ?? RackNewRackName.Resolve(document, RackSystemKind.PickTower, request.Rack.Name?.Trim());",
                "var rack = plan?.Rack ?? request.Rack with { Name = rackName };", "var designJson = plan?.DesignJson ?? PickTowerDesign.JsonOf(rack, items: request.BomItems?.Items);",
                "var catalog = LateralHeaderDrawService.LoadCatalog();", "var plans = new PickTowerPlans(rack, catalog);",
                "PickTowerViews.Arrange(keys.Select(key => PickTowerViews.Build(plans, key)));",
                "var redrawn = plan == null ? null : PickTowerUpdateService.Build(plan, catalog);",
                "document.LockDocument()",
                // The blocks of the library come in first, OUTSIDE the transaction, as every import of RackCad; how many, so a failure after them
                // does not say the drawing did not change (review of Lote 3).
                "imported = PickTowerMaterializer.EnsureBlocks(document.Database, redrawn == null ? views : views.Concat(redrawn.Values));",
                // Lote 7: the equal pieces of the views are configured once; what it remembers ends after the transaction.
                "using (RackUpdateAllScope.ReusePieces())", "StartTransaction()",
                // Lote 8: the views it had are written in that same transaction, so the tower never keeps two designs.
                "if (plan != null) PickTowerUpdateService.WriteViews(document.Database, transaction, rackId, plan, blocks, redrawn, stale, outcomes);",
                // Review of Lote 2: the names of every view reserved together, inside the transaction, sharing one number.
                "var names = PickTowerMaterializer.ReserveNames(document.Database, transaction, rackName, views);", "for (var i = 0; i < placed.Count; i++)",
                "PickTowerMaterializer.CreateBlock(document.Database, transaction, views[i], names[i]);",
                // Lote 4: every definition carries the envelope of the tower, in the same transaction (one «U» takes the rack with its views).
                "RackBlockData.Write(transaction, block.DefinitionId, PickTowerDesign.PayloadOf(designJson, rackId, rackName, views[i].Key, blocks?[0].Embed));",
                "PickTowerMaterializer.InsertReference(document.Database, transaction, block.DefinitionId, point.Value + new Vector3d(placed[i].OffsetX, 0.0, 0.0));",
                "blockNames.Add(block.BlockName);", "transaction.Commit();", "committed = true;", "SystemBlockWriter.PurgeAfterCommit(document.Database, stale);",
                "SystemBlockWriter.ApplyRegen(document, regen: true);", "return PickTowerInsertOutcome.Inserted(blockNames, rackId, rackName, PickTowerMaterializer.MissingText(catalog, outcomes), plan?.Erased ?? 0);",
                "catch (System.Exception ex)", "committed ? PickTowerInsertOutcome.FailedAfterCommit(blockNames, ex.Message, rackId, rackName) : PickTowerInsertOutcome.Failure(ex.Message, imported);");
            Assert.Equal(1, WorkspaceHostSource.Count(insert, @"RackBlockData\.Write\("));
            Assert.Equal(1, WorkspaceHostSource.Count(insert, @"Guid\.NewGuid\("));
            Assert.Equal(1, WorkspaceHostSource.Count(insert, @"StartTransaction\("));
            Assert.Equal(1, WorkspaceHostSource.Count(insert, @"GetPoint\("));
            Assert.Equal(1, WorkspaceHostSource.Count(insert, @"\.Commit\("));
            var reserve = WorkspaceHostSource.BodyOf(code, @"internal static IReadOnlyList<string> ReserveNames\(");
            InOrder(reserve, "PickTowerBlockNames.Reserve(", "PickTowerBlockNames.Suggest(towerName, view)", "blockTable.Has);");

            // Lote 7: the blocks, the texts and the dimensions are the ones of every other rack, placed by its drawer; only the lines of a table are
            // added here, on the layer of the texts. No block of the tower is its own.
            var create = WorkspaceHostSource.BodyOf(code, @"internal static LateralHeaderBlockResult CreateBlock\(");
            InOrder(create, "new LateralHeaderDrawer().CreateSystemBlock(database, transaction, view.Plan, blockName);", "AppendLines(database, transaction, result.DefinitionId, view);", "return result;");
            var lines = WorkspaceHostSource.BodyOf(code, @"private static void AppendLines\(");
            InOrder(lines, "if (view.Lines.Count == 0) return;", "LayerHelper.EnsureLayer(database, transaction, StructuralSectionMaterializer.AnnotationLayer", "foreach (var line in view.Lines)",
                "LayerId = layers[line.Kind],", "ColorIndex = 256,", "Linetype = \"ByLayer\",", "definition.AppendEntity(entity);");
            // Lote 16: the steel of the tunnels on two layers of its own, the hidden one dashed with the linetype of the pages of I-88.
            InOrder(lines, "PickTowerLineKind.Steel => LayerHelper.EnsureLayer(database, transaction, SteelLayer, 5)", "PickTowerLineKind.SteelHidden => HiddenLayerOf(database, transaction)");
            var hidden = WorkspaceHostSource.BodyOf(code, @"private static ObjectId HiddenLayerOf\(");
            InOrder(hidden, "if (layers.Has(SteelHiddenLayer)) return layers[SteelHiddenLayer];", "if (linetypes.Has(HiddenLinetype))", "LinetypeObjectId = linetype");
            Assert.DoesNotMatch(new Regex(@"new BlockTableRecord|Polyline|DBText|PickTowerProvisionalBlocks"), code);
        }

        [Fact]
        public void TheDoorKeepsTheRequestBeforeHandingItOverAndForgetsItWhenAbandoned()
        {
            var door = WorkspaceHostSource.Code(DoorPartial);
            var request = WorkspaceHostSource.BodyOf(door, @"public RackCadClassicResult RequestPickTowerInsert\(PickTowerInsertRequest request\)");
            InOrder(request, "PickTowerDoorRules.RefusalOf(request)", "RackCadClassicStatus.Failed", "Send(PickTowerDoorRules.InsertCommand + \" \",",
                "_pendingPickTowerInsert = new PendingPickTowerInsert(request, KeyOf(document))", "_pendingPickTowerInsert = null");
            var take = WorkspaceHostSource.BodyOf(door, @"internal static PendingPickTowerInsert TakePendingPickTowerInsert\(\)");
            InOrder(take, "var pending = _pendingPickTowerInsert;", "_pendingPickTowerInsert = null;", "return pending;");
            var forget = WorkspaceHostSource.BodyOf(door, @"private static void AbandonPickTower\(long requestId\)");
            InOrder(forget, "_pendingPickTowerInsert.RequestId == requestId", "_pendingPickTowerInsert = null;");
            Assert.DoesNotMatch(new Regex(@"LockDocument|StartTransaction|SendStringToExecute|\[CommandMethod"), door);

            // «Dejar de esperar» before AutoCAD takes it: a late RACKTORREINSERTAR finds nothing and inserts nothing.
            var abandon = WorkspaceHostSource.BodyOf(WorkspaceHostSource.Code("src/RackCad.Plugin/VentanaRackCad/RackCadRackDoorPort.cs"), @"public void Abandon\(long requestId\)");
            Assert.Contains("AbandonPickTower(requestId);", abandon);
        }

        // ------------------------------------------------------------------ Lote 5: RACKTORREABRIR, RACKTORREAPLICAR and RACKEDITAR

        private const string UpdateService = "src/RackCad.Plugin/Drawing/PickTower/PickTowerUpdateService.cs";

        [Fact]
        public void TheReadOfATowerOnlyReadsAndAnswersWithTheRulesOfThePage()
        {
            var command = WorkspaceHostSource.Code(Commands);

            // No undo marker and no history: the read changes nothing (and RACKEDITAR runs it inside itself).
            Assert.Contains("[CommandMethod(\"RACKTORREABRIR\", CommandFlags.NoUndoMarker | CommandFlags.NoHistory)]", command);
            var read = WorkspaceHostSource.BodyOf(command, @"public void ReadPickTower\(\)");
            InOrder(read, "RackCadRackDoorPort.TakePendingPickTowerRead()", "if (pending == null)", "PickTowerEditRules.NoReadText",
                "pending.Document != RackCadRackDoorPort.KeyOf(document)", "PickTowerEditRules.OtherDrawingText",
                "RackCommandSupport.FindRackBlocks(document, pending.RackId);",
                "var answer = PickTowerEditRules.AnswerForOpen(pending.RequestId, pending.RackId, views.Select(view => view.Embed).ToList());",
                // Lote 8: with the templates and the variables of the drawing; Lote 9: and its properties.
                "if (answer.Opens)", "Templates = DrawingTemplatesData.Offered(document),", "Variables = RackSelectivoCommands.ReadProjectVariables(document),",
                "Properties = RackPropertiesDoorData.Read(document, views[0].BlockId),",
                "door?.AnswerPickTowerRead(answer);",
                "catch (System.Exception ex)", "door?.AnswerPickTowerRead(PickTowerDesignRead.Refused(pending.RequestId, pending.RackId, null, ex.Message));");
            Assert.DoesNotMatch(new Regex(@"Started\(|WarnIfNotInches|PickTowerUpdateService|RackBlockData\.Write"), read);
        }

        [Fact]
        public void TheUpdateOfATowerChecksTheDrawingAsItIsAndWritesItInOneUndoStep()
        {
            var command = WorkspaceHostSource.Code(Commands);

            Assert.Contains("[CommandMethod(\"RACKTORREAPLICAR\")]", command);
            var update = WorkspaceHostSource.BodyOf(command, @"public void UpdatePickTower\(\)");
            InOrder(update, "RackCadRackDoorPort.TakePendingPickTowerUpdate()", "if (pending == null)", "PickTowerEditRules.NoUpdateText",
                "door?.Started(pending.RequestId);", "pending.Document != RackCadRackDoorPort.KeyOf(document)", "PickTowerEditRules.OtherDrawingText",
                "RackCommandSupport.FindRackBlocks(document, request.RackId);",
                // Lote 8 (I-74) and Lote 9 (I-77): the plan has what its variables give now and the items of its BOM.
                "var plan = PickTowerEditRules.PlanWrite(request, views.Select(view => view.Embed).ToList(),",
                "RackSelectivoCommands.ReadProjectVariables(document), LateralHeaderDrawService.LoadCatalog());",
                "if (!plan.CanWrite)", "new PickTowerUpdated(request.RequestId, request.RackId, false, plan.Reason);",
                "RackUnitsGuard.WarnIfNotInches(document);", "var warning = PickTowerUpdateService.Apply(document, request.RackId, plan, views);",
                "answer = PickTowerEditRules.AnswerForUpdate(request.RequestId, request.RackId, plan, true, warning);",
                // (I-76) its template, and the one it had, stay in the drawing.
                "DrawingTemplatesData.AdoptTemplates(document, plan.Rack.CabeceraTemplate, plan.TemplateBefore);",
                // Review of Lote 5: the failure is said once (the answer); the log keeps the exception; a locked layer in Spanish.
                "catch (System.Exception ex)", "RackLog.Exception(\"RackTorreCommands.UpdatePickTower\", ex);",
                "autocad.ErrorStatus == ErrorStatus.OnLockedLayer", "PickTowerEditRules.LockedLayerText",
                "answer = PickTowerEditRules.AnswerForUpdate(request.RequestId, request.RackId, null, false, why);",
                "if (answer.Written) answer = answer.With(RackPropertiesDoorData.WithRackProperties(document, request.RackId, request.Properties, answer.AsWritten()));", // Lote 9
                "door?.AnswerPickTowerUpdate(answer);", "document.Editor.WriteMessage(\"\\nRackCad: \" + answer.Message);");
            Assert.Equal(1, WorkspaceHostSource.Count(command, @"PickTowerUpdateService\.Apply\("));

            // The drawing half: the library first, OUTSIDE the transaction; every view in ONE transaction; the regen after the commit.
            var service = WorkspaceHostSource.Code(UpdateService);
            var apply = WorkspaceHostSource.BodyOf(service, @"internal static string Apply\(");
            InOrder(apply, "document.LockDocument()",
                "PickTowerMaterializer.EnsureBlocks(document.Database, views.Values);", "using (RackUpdateAllScope.ReusePieces())", "StartTransaction()",
                "WriteViews(document.Database, transaction, rackId, plan, blocks, views, stale, outcomes);", "transaction.Commit();",
                // The nested blocks nobody uses any more go after the commit, so the drawing does not grow with each update.
                "SystemBlockWriter.PurgeAfterCommit(document.Database, stale);", "var missing = PickTowerMaterializer.MissingText(catalog, outcomes);",
                "SystemBlockWriter.ApplyRegen(document, regen: true);", "return missing;", "catch (System.Exception ex)",
                "return \"AutoCAD no regeneró el dibujo (\" + ex.Message + \"): usa REGEN para verla.\"");
            InOrder(WorkspaceHostSource.BodyOf(service, @"internal static void WriteViews\("), "foreach (var update in plan.Views)", "var (blockId, embed) = blocks[update.Index];",
                "if (update.Erases)", "stale.UnionWith(PickTowerMaterializer.EraseView(transaction, blockId));", "continue;",
                "WriteView(database, transaction, rackId, plan, update, blockId, embed, views, out var old)", "stale.UnionWith(old);");
            InOrder(WorkspaceHostSource.BodyOf(service, @"internal static LateralHeaderDrawOutcome WriteView\("),
                "PickTowerMaterializer.RedefineBlock(database, transaction, blockId, views[update.Key.Value], out stale);",
                // The envelope composed over the one the view had: its custom properties and unknown fields stay.
                "RackBlockData.Write(transaction, blockId, PickTowerDesign.PayloadOf(plan.DesignJson, rackId, plan.Name, update.Key.Value, embed));");
            Assert.Equal(1, WorkspaceHostSource.Count(apply, @"StartTransaction\("));
            Assert.Equal(1, WorkspaceHostSource.Count(apply, @"\.Commit\("));
            Assert.DoesNotMatch(new Regex(@"GetPoint|Guid\.NewGuid|CreateBlock|InsertReference|RackNewRackName"), service);
        }

        [Fact]
        public void AViewIsRedrawnInItsOwnBlockAndAViewGoneTakesItsReferencesAway()
        {
            var code = WorkspaceHostSource.Code(Materializer);

            // Redefined in place by the drawer of every rack, which erases, draws again and makes every reference recompute its graphics.
            var redefine = WorkspaceHostSource.BodyOf(code, @"internal static LateralHeaderDrawOutcome RedefineBlock\(");
            InOrder(redefine, "new LateralHeaderDrawer().RedefineSystemBlock(database, transaction, blockId, view.Plan, out stale);", "AppendLines(database, transaction, blockId, view);", "return outcome;");
            var drawer = WorkspaceHostSource.Code("src/RackCad.Plugin/Drawing/LateralHeaderDrawer.cs");
            InOrder(WorkspaceHostSource.BodyOf(drawer, @"public LateralHeaderDrawOutcome RedefineSystemBlock\("), ".Erase();", ".Position = ", ".RecordGraphicsModified(true);");

            // A view gone: its references and its definition (the views of a rack are found by the data of their definitions).
            // What it nested comes back to be purged with the rest, or each update would leave its blocks in the drawing.
            var erase = WorkspaceHostSource.BodyOf(code, @"internal static IReadOnlyCollection<ObjectId> EraseView\(");
            InOrder(erase, "nested.Add(piece.BlockTableRecord);", "nested.Add(dimension.DimBlockId);", "definition.GetBlockReferenceIds(directOnly: true, forceValidity: true)",
                "reference.Erase();", "definition.Erase();", "return nested;");
        }

        [Fact]
        public void RackeditarOnATowerOpensTheWindowAndItsReadRunsInsideTheCommand()
        {
            var handler = WorkspaceHostSource.Code("src/RackCad.Plugin/KindHandlers/PickTowerKindHandler.cs");
            var edit = WorkspaceHostSource.BodyOf(handler, @"public void Edit\(Document document, ObjectId blockId, RackEmbedDocument embed\)");
            Assert.Contains("RackCadWindowShortcuts.Open(document, new RackCadShortcutAsk(RackCadShortcutTarget.PickTowerRack, embed?.Id, null));", edit);

            var shortcuts = WorkspaceHostSource.Code("src/RackCad.Plugin/RackCadWindowShortcuts.cs");
            Assert.Contains("case \"RACKTORREABRIR\": new RackTorreCommands().ReadPickTower(); break;", shortcuts);
        }

        [Fact]
        public void TheBomOfATowerInTheDrawingHasTheCatalogSoItsBedsHaveTheirPieces()
        {
            // Lote 6 (D-50): without the catalog the beds are counted alone; the handler of the drawing passes the one it receives.
            var handler = WorkspaceHostSource.Code("src/RackCad.Plugin/KindHandlers/PickTowerKindHandler.cs");
            var bom = WorkspaceHostSource.BodyOf(handler,
                @"public BomBuildResult BuildBom\(RackEmbedDocument embed, RackCatalog catalog, ProjectVariablesDocument projectVariables\)");
            // Lote 8 (I-74): the tower it counts is the one its variables give, and a link that gives nothing is never quoted with the number of before.
            // Lote 9 (I-77): and with its calculated items.
            InOrder(bom, "var project = PickTowerDesign.Read(embed?.Design);", "PickTowerEffectiveDesign.ResolveDocument(project.PickTower, projectVariables, catalog);", "resolution.IsSuccess",
                "RackBomItems.Build(embed.Id, embed.Name, RackItemSource.Of(resolution.Design, catalog), catalog, project.BomItems,", "BomBuildResult.BrokenProjectVariableReference(embed?.Id, embed?.Name");
        }

        [Fact]
        public void AChangeOfVariablesAndActualizarTodoRedrawATowerInsideTheirOneTransaction()
        {
            // A change of the variables of the drawing: the pieces come in before the transaction of the plan, and each view is redrawn inside it.
            var executor = WorkspaceHostSource.Code("src/RackCad.Plugin/ProjectVariableMutationExecutor.cs");
            InOrder(executor, "rack.Output.PickTower != null ? PreparePickTower(document, rack, catalog, prepared, erasing)", ": PreparePushBack(",
                // Lote 10: the equal pieces of its views are configured once, as in its «Actualizar»; a plan with no tower is written as always.
                "using (plan.LinkedMutations.Any(rack => rack.Output?.PickTower != null) ? RackUpdateAllScope.ReusePieces() : null)", "StartTransaction()",
                "foreach (var destination in prepared)", "transaction.Commit();", "SystemBlockWriter.PurgeAfterCommit(database, stale);");
            var prepare = WorkspaceHostSource.BodyOf(WorkspaceHostSource.Code("src/RackCad.Plugin/ProjectVariableMutationExecutor.PickTower.cs"), @"private static string PreparePickTower\(");
            InOrder(prepare, "MutationDestinationBinding.Bind(rack.RackId, rack.Destinations, present);", "if (!binding.IsBound) return binding.Error;",
                "PickTowerEditRules.PlanUpdate(rack.RackId, rack.Output.PickTower with { Name = rack.Name },", "if (!plan.CanWrite) return plan.Reason;",
                "PickTowerUpdateService.Build(plan, catalog);", "PickTowerMaterializer.EnsureBlocks(document.Database, built.Values);",
                "if (update.Erases)", "erasing.Add(blockId);", "prepared.Add(new PreparedDestination(", "PickTowerUpdateService.WriteView(database, transaction, rack.RackId, plan, update, blockId, embed, built");
            Assert.DoesNotMatch(new Regex(@"StartTransaction|\.Commit\(|Regen"), prepare);

            // «Actualizar todo»: checked before anything is written, and planned again over the views as they are when its turn comes.
            var all = WorkspaceHostSource.Code("src/RackCad.Plugin/VentanaRackCad/RackCadUpdateAllCommands.cs");
            var check = WorkspaceHostSource.BodyOf(all, @"public UpdateAllCheck Preflight\(UpdateAllItem item\)");
            InOrder(check, "case UpdateAllSystem.PickTower:", "var plan = PickTowerPlan(item.PickTower, blocks);", "plan.CanWrite ? Ready(blocks, null) : UpdateAllCheck.Refused(plan.Reason);");
            InOrder(WorkspaceHostSource.BodyOf(all, @"private PickTowerUpdatePlan PickTowerPlan\("),
                "PickTowerEditRules.PlanWrite(write, EmbedsOf(blocks), RackSelectivoCommands.ReadProjectVariables(_document), LateralHeaderDrawService.LoadCatalog())");
            var apply = WorkspaceHostSource.BodyOf(all, @"private UpdateAllApplied ApplyOne\(");
            InOrder(apply, "case UpdateAllSystem.PickTower:", "RackCommandSupport.FindRackBlocks(_document, item.RackId);", "var plan = PickTowerPlan(item.PickTower, now);",
                "if (!plan.CanWrite) return UpdateAllApplied.Failed(plan.Reason);", "PickTowerUpdateService.Apply(_document, item.RackId, plan, now);", "DrawingTemplatesData.AdoptTemplates(_document, plan.Rack.CabeceraTemplate, plan.TemplateBefore);",
                "return RackWritten(item.RackId, now.Count, plan.Redrawn, plan.Erased, item.PickTower.Properties,");
        }

        [Fact]
        public void TheDoorKeepsTheReadAndTheUpdateBeforeHandingThemOverAndForgetsThemWhenAbandoned()
        {
            var door = WorkspaceHostSource.Code(DoorPartial);
            var read = WorkspaceHostSource.BodyOf(door, @"public RackCadClassicResult RequestPickTowerDesign\(RackDoorRequest request\)");
            InOrder(read, "Send(PickTowerEditRules.ReadCommand + \" \",",
                "_pendingPickTowerRead = new PendingRead(request.RequestId, request.RackId.Trim(), KeyOf(document))", "_pendingPickTowerRead = null");
            var update = WorkspaceHostSource.BodyOf(door, @"public RackCadClassicResult RequestPickTowerUpdate\(PickTowerUpdateRequest request\)");
            InOrder(update, "PickTowerEditRules.NothingToWriteText", "Send(PickTowerEditRules.UpdateCommand + \" \",",
                "_pendingPickTowerUpdate = new PendingPickTowerUpdate(copy, KeyOf(document))", "_pendingPickTowerUpdate = null");
            var forget = WorkspaceHostSource.BodyOf(door, @"private static void AbandonPickTower\(long requestId\)");
            InOrder(forget, "_pendingPickTowerInsert = null;", "_pendingPickTowerRead.RequestId == requestId", "_pendingPickTowerRead = null;",
                "_pendingPickTowerUpdate.RequestId == requestId", "_pendingPickTowerUpdate = null;");
        }

        private static void InOrder(string body, params string[] steps)
        {
            var at = -1;
            foreach (var step in steps)
            {
                var next = body.IndexOf(step, at + 1, StringComparison.Ordinal);
                Assert.True(next > at, "out of order or missing: " + step);
                at = next;
            }
        }
    }
}
