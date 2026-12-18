#nullable enable
using System;
using System.Text.RegularExpressions;
using Xunit;

namespace RackCad.Tests
{
    /// <summary>
    /// I-79 (Lote 1, review of the lot, finding 2): the Plugin side of «Torre de picking», by its source, as <c>StructuralSectionDoorTests</c>
    /// guards «Perfil estructural»: RACKTORRE opens the page; RACKTORREINSERTAR takes the request, says it started, refuses another drawing or
    /// a wrong request, and draws the schematic with the point FIRST, ONE transaction and the regen after the commit, so one «U» undoes it;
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
        public void TheDoorCommandDrawsTheSchematicOfThePageInOneUndoStepAndWordsItsReportApart()
        {
            var command = WorkspaceHostSource.Code(Commands);

            // No flags: the command keeps its undo marker, so ONE «U» undoes the whole insertion.
            Assert.Contains("[CommandMethod(\"RACKTORREINSERTAR\")]", command);
            var body = WorkspaceHostSource.BodyOf(command, @"public void RackTorreInsertar\(\)");
            InOrder(body, "RackCadRackDoorPort.TakePendingPickTowerInsert()", "if (pending == null)", "PickTowerDoorRules.NoRequestText",
                "door?.Started(pending.RequestId);", "pending.Document != RackCadRackDoorPort.KeyOf(document)", "PickTowerDoorRules.OtherDrawingText",
                "PickTowerDoorRules.RefusalOf(request)", "unitsWarned = RackUnitsGuard.WarnIfNotInches(document);",
                "outcome = PickTowerInsertService.Insert(document, request.Sheet);",
                "catch (System.Exception ex)", "RackCommandSupport.Report(ex);", "answer = PickTowerDoorRules.Failed(request.RequestId, ex.Message, null, false);",
                "if (outcome != null)", "report = ReportOf(request, outcome);", "answer = AnswerOf(request, outcome, report, unitsWarned);",
                "door?.AnswerPickTowerInsert(answer);", "document.Editor.WriteMessage(\"\\n\" + report);");
            Assert.Equal(1, WorkspaceHostSource.Count(command, @"PickTowerInsertService\.Insert\("));
            Assert.Equal(1, WorkspaceHostSource.Count(body, @"RackUnitsGuard\.WarnIfNotInches\("));
            Assert.Equal(2, WorkspaceHostSource.Count(command, @"RackUnitsGuard\.WarnIfNotInches\(")); // Lote 5: RACKTORREAPLICAR warns too

            // The report is worded out of the try of the insertion: a failure there does not turn a drawn tower into «El dibujo no cambió».
            var tryBlock = body.Substring(body.IndexOf("try", StringComparison.Ordinal), body.IndexOf("catch (System.Exception ex)", StringComparison.Ordinal) - body.IndexOf("try", StringComparison.Ordinal));
            Assert.DoesNotContain("ReportOf", tryBlock);
            var report = WorkspaceHostSource.BodyOf(command, @"private static string ReportOf\(");
            InOrder(report, "try", "return PickTowerDoorRules.ReportOf(request.Sheet, outcome.BlockNames, outcome.Placed,", "outcome.RackName);", "catch (System.Exception ex)",
                "RackCommandSupport.Report(ex);", "return null;");

            // Its answer: drawn but failed after the commit, failed before it, cancelled at the point, or drawn.
            var answer = WorkspaceHostSource.BodyOf(command, @"private static PickTowerInserted AnswerOf\(");
            InOrder(answer, "if (!outcome.Success && outcome.Placed) return PickTowerDoorRules.DrawnButFailed(", "if (!outcome.Success) return PickTowerDoorRules.Failed(request.RequestId, outcome.ErrorMessage, report, unitsWarned, outcome.LibraryBlocks);",
                "if (!outcome.Placed) return PickTowerDoorRules.Cancelled(", "return PickTowerDoorRules.Inserted(request.RequestId, outcome.BlockNames, report, unitsWarned, outcome.RackName);");

            // The command computes and materialises nothing of its own.
            Assert.DoesNotMatch(new Regex(@"StartTransaction|LockDocument|GetPoint|CreateBlockDefinition|InsertReference|ApplyRegen|SendStringToExecute|PickTowerSchematicBuilder"), command);
        }

        [Fact]
        public void TheInsertionAsksThePointFirstAndDrawsInOneTransactionThenRegens()
        {
            var code = WorkspaceHostSource.Code(Materializer);
            var insert = WorkspaceHostSource.BodyOf(code, @"internal static PickTowerInsertOutcome Insert\(");

            // Lote 2: every view of the sheet, its definition and its reference at its offset, inside the ONE transaction.
            InOrder(insert, "GetPoint(new PromptPointOptions(PickTowerDoorRules.PointPromptOf(sheet))", "if (point.Status != PromptStatus.OK) return PickTowerInsertOutcome.Cancelled();", "var committed = false;", "var imported = 0;",
                // Lote 4 (D-27, ADR-0073): the name of the rack resolved and the sheet laid out again with it, ONE identity for the insertion and
                // the design of the named section, all before the lock: a failure there leaves the drawing as it was.
                "try", "rackName = RackNewRackName.Resolve(document, RackSystemKind.PickTower, sheet.Section.Name?.Trim());",
                "sheet = PickTowerSheetBuilder.Named(sheet, rackName);", "var rackId = Guid.NewGuid().ToString();",
                "var designJson = PickTowerDesign.JsonOf(sheet.Section);",
                "document.LockDocument()",
                // Lote 3: the blocks of the pieces the library has come in first, OUTSIDE the transaction, as every import of RackCad; how many,
                // so a failure after them does not say the drawing did not change (review of Lote 3).
                "imported = BlockLibraryImporter.EnsureBlocks(document.Database, PickTowerMaterializer.PieceBlockNames(sheet));",
                "StartTransaction()", "var views = sheet.ViewsOrEmpty;",
                // Review of Lote 2: the names of every view reserved together, inside the transaction, sharing one number.
                "var names = PickTowerMaterializer.ReserveNames(document.Database, transaction, sheet);", "for (var i = 0; i < views.Count; i++)",
                "PickTowerMaterializer.CreateBlockDefinition(document.Database, transaction, views[i].Schematic, names[i]);",
                // Lote 4: every definition carries the envelope of the tower, in the same transaction (one «U» takes the rack with its views).
                "RackBlockData.Write(transaction, definitionId, PickTowerDesign.PayloadOf(designJson, rackId, rackName, views[i].Schematic));",
                "PickTowerMaterializer.InsertReference(document.Database, transaction, definitionId, point.Value + new Vector3d(views[i].OffsetX, 0.0, 0.0));",
                "blockNames.Add(names[i]);", "transaction.Commit();", "committed = true;", "SystemBlockWriter.ApplyRegen(document, regen: true);",
                "return PickTowerInsertOutcome.Inserted(blockNames, rackName);",
                "catch (System.Exception ex)", "committed ? PickTowerInsertOutcome.FailedAfterCommit(blockNames, ex.Message, rackName) : PickTowerInsertOutcome.Failure(ex.Message, imported);");
            Assert.Equal(1, WorkspaceHostSource.Count(insert, @"RackBlockData\.Write\("));
            Assert.Equal(1, WorkspaceHostSource.Count(insert, @"Guid\.NewGuid\("));
            Assert.Equal(1, WorkspaceHostSource.Count(insert, @"StartTransaction\("));
            Assert.Equal(1, WorkspaceHostSource.Count(insert, @"GetPoint\("));
            Assert.Equal(1, WorkspaceHostSource.Count(insert, @"\.Commit\("));
            var reserve = WorkspaceHostSource.BodyOf(code, @"internal static IReadOnlyList<string> ReserveNames\(");
            InOrder(reserve, "PickTowerBlockNames.Suggest(view.Schematic)", "return PickTowerBlockNames.Reserve(suggested, blockTable.Has);");

            // The structure takes the layer and the look of the block; the annotations, the ones of their layer, whatever is current.
            var create = WorkspaceHostSource.BodyOf(code, @"internal static ObjectId CreateBlockDefinition\(");
            // Lote 5: the drawing of a view lives apart (DrawInto), shared by a new definition and one redefined in place.
            InOrder(create, "new BlockTableRecord { Name = blockName, Origin = Point3d.Origin }", "blockTable.Add(definition);",
                "DrawInto(database, transaction, blockTable, definition, schematic);", "return definitionId;");
            var draw = WorkspaceHostSource.BodyOf(code, @"private static void DrawInto\(");
            InOrder(draw, "AppendCurve(definition, transaction, curve, annotationLayerId);", "LayerId = annotationLayerId,", "ColorIndex = 256,",
                "label.AdjustAlignment(database);",
                // Lote 3: each piece, a reference to its block at its corner, on layer 0 «por bloque».
                "foreach (var piece in schematic.PiecesOrEmpty)", "EnsurePieceDefinition(transaction, blockTable, piece);",
                // Review of Lote 3 (D-23): a mirrored piece at the lower right corner of its box, with an X scale of -1.
                "new BlockReference(new Point3d(piece.Mirrored ? piece.Corner.X + piece.Width : piece.Corner.X, piece.Corner.Y, 0.0), pieceId)",
                "ScaleFactors = piece.Mirrored ? new Scale3d(-1.0, 1.0, 1.0) : new Scale3d(1.0),", "Layer = \"0\",", "ColorIndex = 0,", "Linetype = \"ByBlock\",",
                "definition.AppendEntity(reference);");
            var append = WorkspaceHostSource.BodyOf(code, @"private static void AppendCurve\(");
            InOrder(append, "if (IsAnnotation(curve.Role) && !annotationLayerId.IsNull)", "polyline.LayerId = annotationLayerId;", "polyline.ColorIndex = 256;",
                "polyline.Linetype = \"ByLayer\";", "polyline.Layer = \"0\";", "polyline.ColorIndex = 0;", "polyline.Linetype = \"ByBlock\";");

            // Lote 3 (decision D-18): a block of the name of a piece that the drawing has is used as it is, never opened to write, erased or
            // redefined; only a missing one is created, with the provisional geometry.
            var ensure = WorkspaceHostSource.BodyOf(code, @"internal static ObjectId EnsurePieceDefinition\(");
            InOrder(ensure, "var name = piece.BlockName;", "if (blockTable.Has(name))", "var existing = blockTable[name];", "if (!existing.IsErased) return existing;",
                "new BlockTableRecord { Name = name, Origin = Point3d.Origin }", "blockTable.Add(definition);",
                "PickTowerProvisionalBlocks.CurvesOf(piece.Kind, piece.Width, piece.Height)", "AppendCurve(definition, transaction, curve, ObjectId.Null);");
            Assert.DoesNotMatch(new Regex(@"GetObject\(existing|OpenMode\.ForWrite|\.Erase\(|UpgradeOpen|Purge"), ensure);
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
                "door?.AnswerPickTowerRead(PickTowerEditRules.AnswerForOpen(pending.RequestId, pending.RackId, views.Select(view => view.Embed).ToList()));",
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
                "var plan = PickTowerEditRules.PlanUpdate(request, views.Select(view => view.Embed).ToList());",
                "if (!plan.CanWrite)", "new PickTowerUpdated(request.RequestId, request.RackId, false, plan.Reason);",
                "RackUnitsGuard.WarnIfNotInches(document);", "var warning = PickTowerUpdateService.Apply(document, request.RackId, plan, views);",
                "answer = PickTowerEditRules.AnswerForUpdate(request.RequestId, request.RackId, plan, true, warning);",
                // Review of Lote 5: the failure is said once (the answer); the log keeps the exception; a locked layer in Spanish.
                "catch (System.Exception ex)", "RackLog.Exception(\"RackTorreCommands.UpdatePickTower\", ex);",
                "autocad.ErrorStatus == ErrorStatus.OnLockedLayer", "PickTowerEditRules.LockedLayerText",
                "answer = PickTowerEditRules.AnswerForUpdate(request.RequestId, request.RackId, null, false, why);",
                "door?.AnswerPickTowerUpdate(answer);", "document.Editor.WriteMessage(\"\\nRackCad: \" + answer.Message);");
            Assert.Equal(1, WorkspaceHostSource.Count(command, @"PickTowerUpdateService\.Apply\("));

            // The drawing half: the library first, OUTSIDE the transaction; every view in ONE transaction; the regen after the commit.
            var service = WorkspaceHostSource.Code(UpdateService);
            var apply = WorkspaceHostSource.BodyOf(service, @"internal static string Apply\(");
            InOrder(apply, "document.LockDocument()",
                "BlockLibraryImporter.EnsureBlocks(document.Database, PickTowerMaterializer.PieceBlockNames(plan.Views.Select(view => view.Schematic)));",
                "StartTransaction()", "foreach (var update in plan.Views)", "var (blockId, embed) = views[update.Index];", "if (update.Erases)",
                "PickTowerMaterializer.EraseView(transaction, blockId);", "continue;",
                "PickTowerMaterializer.RedefineBlock(document.Database, transaction, blockId, update.Schematic);",
                // The envelope composed over the one the view had: its custom properties and unknown fields stay.
                "RackBlockData.Write(transaction, blockId, PickTowerDesign.PayloadOf(plan.DesignJson, rackId, plan.Name, update.Schematic, embed));",
                "transaction.Commit();", "SystemBlockWriter.ApplyRegen(document, regen: true);", "return null;", "catch (System.Exception ex)",
                "return \"AutoCAD no regeneró el dibujo (\" + ex.Message + \"): usa REGEN para verla.\";");
            Assert.Equal(1, WorkspaceHostSource.Count(apply, @"StartTransaction\("));
            Assert.Equal(1, WorkspaceHostSource.Count(apply, @"\.Commit\("));
            Assert.DoesNotMatch(new Regex(@"GetPoint|Guid\.NewGuid|CreateBlockDefinition|InsertReference|RackNewRackName"), service);
        }

        [Fact]
        public void AViewIsRedrawnInItsOwnBlockAndAViewGoneTakesItsReferencesAway()
        {
            var code = WorkspaceHostSource.Code(Materializer);

            // Redefined in place: its entities erased, drawn again, and every reference recomputes its graphics (and its extents).
            var redefine = WorkspaceHostSource.BodyOf(code, @"internal static void RedefineBlock\(");
            InOrder(redefine, "var definition = (BlockTableRecord)transaction.GetObject(blockId, OpenMode.ForWrite);", "foreach (ObjectId entityId in definition)",
                "entity.Erase();", "DrawInto(database, transaction, blockTable, definition, schematic);",
                "definition.GetBlockReferenceIds(directOnly: true, forceValidity: true)",
                // Review of Lote 5 (F4-S2-03): opening for write records no undo; the no-op assignment does, so «U» repaints the old tower.
                "reference.Position = reference.Position;", "reference.RecordGraphicsModified(true);");
            Assert.DoesNotMatch(new Regex(@"\.Name\s*=|blockTable\.Add"), redefine);

            // A view gone: its references and its definition (the views of a rack are found by the data of their definitions).
            var erase = WorkspaceHostSource.BodyOf(code, @"internal static void EraseView\(");
            InOrder(erase, "definition.GetBlockReferenceIds(directOnly: true, forceValidity: true)", "reference.Erase();", "definition.Erase();");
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
            Assert.Contains("BomBuildResult.Success(PickTowerBom.Build(section, catalog));", bom);
            Assert.DoesNotContain("PickTowerBom.Build(section)", bom);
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
