#nullable enable
using System;
using System.Text.RegularExpressions;
using Xunit;

namespace RackCad.Tests
{
    /// <summary>
    /// I-78 (Lote 2): the Plugin side of «Mezzanine», by its source, as <c>PickTowerPluginSourceTests</c> guards «Torre de picking»:
    /// RACKMEZZANINE opens the page; RACKMEZZANINEINSERTAR takes the request, says it started, refuses another drawing or a wrong request, and
    /// draws the plan with the point FIRST, ONE transaction and the regen after the commit, so one «U» undoes it; a block the drawing already has
    /// is used as it is and only a missing one gets its provisional geometry; the door keeps the request before handing it over and forgets it
    /// when abandoned. I-78 Lote 3: the definition keeps the design; RACKMEZZANINEABRIR only reads, and RACKMEZZANINEACTUALIZAR redraws only
    /// a block that keeps a mezzanine, checked before anything is imported or opened for writing, in one transaction. I-78 Lote 4 (ADR-0075):
    /// the definition keeps the envelope of a rack, with its name resolved before the lock; both doors read it, or the design of a block of the
    /// Lote 3, which the update turns into a rack.
    /// </summary>
    public class MezzaninePluginSourceTests
    {
        private const string Commands = "src/RackCad.Plugin/RackMezzanineCommands.cs";
        private const string Materializer = "src/RackCad.Plugin/Drawing/Mezzanine/MezzanineMaterializer.cs";
        private const string DoorPartial = "src/RackCad.Plugin/VentanaRackCad/RackCadRackDoorPort.Mezzanine.cs";

        [Fact]
        public void RackMezzanineOpensThePageOfTheWindow()
        {
            var command = WorkspaceHostSource.Code(Commands);

            Assert.Contains("[CommandMethod(\"RACKMEZZANINE\", RackCadWindowShortcuts.WindowFlags)]", command);
            var open = WorkspaceHostSource.BodyOf(command, @"public void RackMezzanine\(\)");
            InOrder(open, "MdiActiveDocument", "RackCadWindowShortcuts.Open(document, new RackCadShortcutAsk(RackCadShortcutTarget.Mezzanine, null, null));",
                "catch (System.Exception ex)", "RackCommandSupport.Report(ex);");
        }

        [Fact]
        public void TheDoorCommandDrawsThePlanOfThePageInOneUndoStepAndWordsItsReportApart()
        {
            var command = WorkspaceHostSource.Code(Commands);

            // No flags: the command keeps its undo marker, so ONE «U» undoes the whole insertion.
            Assert.Contains("[CommandMethod(\"RACKMEZZANINEINSERTAR\")]", command);
            var body = WorkspaceHostSource.BodyOf(command, @"public void RackMezzanineInsertar\(\)");
            InOrder(body, "RackCadRackDoorPort.TakePendingMezzanine(MezzanineDoorAction.Insert)", "if (pending == null)", "MezzanineDoorRules.NoRequestText",
                "door?.Started(pending.RequestId);", "pending.Document != RackCadRackDoorPort.KeyOf(document)", "MezzanineDoorRules.OtherDrawingText",
                "MezzanineDoorRules.RefusalOf(request)", "unitsWarned = RackUnitsGuard.WarnIfNotInches(document);",
                "outcome = MezzanineInsertService.Insert(document, request.Drawing, design);",
                "catch (System.Exception ex)", "RackCommandSupport.Report(ex);", "answer = MezzanineDoorRules.Failed(request.RequestId, ex.Message, null, false);",
                "if (outcome != null)", "report = ReportOf(request, outcome);", "answer = AnswerOf(request, outcome, report, unitsWarned, design);",
                "door?.AnswerMezzanineInsert(answer);", "document.Editor.WriteMessage(\"\\n\" + report);");
            Assert.Equal(1, WorkspaceHostSource.Count(command, @"MezzanineInsertService\.Insert\("));
            Assert.Equal(1, WorkspaceHostSource.Count(body, @"RackUnitsGuard\.WarnIfNotInches\("));
            Assert.Equal(2, WorkspaceHostSource.Count(command, @"RackUnitsGuard\.WarnIfNotInches\(")); // L03: and once in RACKMEZZANINEACTUALIZAR

            // The report is worded out of the try of the insertion: a failure there does not turn a drawn floor into «El dibujo no cambió».
            var tryBlock = body.Substring(body.IndexOf("try", StringComparison.Ordinal), body.IndexOf("catch (System.Exception ex)", StringComparison.Ordinal) - body.IndexOf("try", StringComparison.Ordinal));
            Assert.DoesNotContain("ReportOf", tryBlock);

            // Its answer: drawn but failed after the commit, failed before it, cancelled at the point, or drawn (with its provisional blocks).
            var answer = WorkspaceHostSource.BodyOf(command, @"private static MezzanineInserted AnswerOf\(");
            InOrder(answer, "if (!outcome.Success && outcome.Placed) return MezzanineDoorRules.DrawnButFailed(", "if (!outcome.Success) return MezzanineDoorRules.Failed(",
                "if (!outcome.Placed) return MezzanineDoorRules.Cancelled(", "return MezzanineDoorRules.Inserted(", "outcome.ProvisionalBlocks", "design, outcome.RackName);");

            // The command computes and materialises nothing of its own.
            Assert.DoesNotMatch(new Regex(@"StartTransaction|LockDocument|GetPoint|CreateBlockDefinition|InsertReference|ApplyRegen|SendStringToExecute|MezzaninePlan\.Build|MezzanineLayoutBuilder"), command);
        }

        [Fact]
        public void TheInsertionAsksThePointFirstAndDrawsInOneTransactionThenRegens()
        {
            var code = WorkspaceHostSource.Code(Materializer);
            var insert = WorkspaceHostSource.BodyOf(code, @"internal static MezzanineInsertOutcome Insert\(");

            InOrder(insert, "GetPoint(", "if (point.Status != PromptStatus.OK) return MezzanineInsertOutcome.Cancelled();",
                "var ucs = document.Editor.CurrentUserCoordinateSystem;", "var committed = false;",
                // Lote 4: the name of the rack and its envelope, before the lock: a failure here leaves the drawing as it was.
                "rackName = MezzanineKeptReader.NameForInsert(drawing.Floor.Name, RackNewRackName.NamesInDrawing(document));",
                "var named = MezzanineDesign.DrawingNamed(drawing, rackName);", "var plan = named.Plan;",
                "var envelope = MezzanineDesign.PayloadOf(MezzanineDesign.JsonOf(named.Floor), design.ToString(), rackName);", "document.LockDocument()",
                // The library first (review of I-78 L02): a provisional block never shadows one of the library.
                "BlockLibraryImporter.EnsureBlocks(document.Database, plan.Definitions.Select(d => d.Name));",
                "StartTransaction()", "MezzanineMaterializer.CreateBlockDefinition(", "MezzanineMaterializer.InsertReference(document.Database, transaction, definitionId, point.Value, ucs);",
                "transaction.Commit();", "committed = true;", "SystemBlockWriter.ApplyRegen(document, regen: true);", "return MezzanineInsertOutcome.Inserted(blockName, provisional, rackName);",
                "catch (System.Exception ex)", "committed ? MezzanineInsertOutcome.FailedAfterCommit(blockName, ex.Message, rackName) : MezzanineInsertOutcome.Failure(ex.Message);");
            Assert.Contains("MezzanineMaterializer.CreateBlockDefinition(document.Database, transaction, plan, envelope, out blockName, out provisional);", insert);
            Assert.Equal(1, WorkspaceHostSource.Count(insert, @"StartTransaction\("));
            Assert.Equal(1, WorkspaceHostSource.Count(insert, @"GetPoint\("));

            // The point the editor gives is in the UCS: the plan lands on it and lies on the UCS.
            var reference = WorkspaceHostSource.BodyOf(code, @"internal static ObjectId InsertReference\(");
            InOrder(reference, "new BlockReference(Point3d.Origin, definitionId);", "reference.TransformBy(ucs);", "reference.Position = insertion.TransformBy(ucs);",
                "modelSpace.AppendEntity(reference);");
        }

        [Fact]
        public void ABlockTheDrawingHasIsUsedAsItIs_OnlyAMissingOneGetsItsProvisionalGeometry()
        {
            var code = WorkspaceHostSource.Code(Materializer);
            var create = WorkspaceHostSource.BodyOf(code, @"internal static ObjectId CreateBlockDefinition\(");
            var nestedBlocks = WorkspaceHostSource.BodyOf(code, @"private static Dictionary<string, ObjectId> NestedBlocks\(");
            var fill = WorkspaceHostSource.BodyOf(code, @"private static void Fill\(");

            InOrder(create, "NestedBlocks(blockTable, transaction, plan, annotationLayerId, out provisionalBlocks);",
                "blockName = UniqueBlockName(blockTable, SuggestName(plan));", "Fill(database, transaction, outer, plan, annotationLayerId, nested);",
                "if (!string.IsNullOrEmpty(envelope)) RackBlockData.Write(transaction, outerId, envelope);");
            // Lote 4: nothing new is written under the key of the Lote 3.
            Assert.DoesNotContain("WriteUnder", code);
            InOrder(nestedBlocks, "foreach (var definition in plan.Definitions)", "if (blockTable.Has(definition.Name))", "nested[definition.Name] = blockTable[definition.Name];",
                "continue;", "new BlockTableRecord { Name = definition.Name", "definition.ProvisionalCurves", "provisionalBlocks++;");
            InOrder(fill, "foreach (var placement in plan.Blocks)",
                "if (!nested.TryGetValue(placement.BlockName, out var id)) continue;", "reference.Layer = \"0\";", "reference.ColorIndex = 0;",
                "LayerId = annotationLayerId,", "ColorIndex = 256,", "label.AdjustAlignment(database);");
            // A block of the drawing is never opened, redefined, emptied or erased: only its id is taken.
            foreach (var body in new[] { create, nestedBlocks, fill })
                Assert.DoesNotMatch(new Regex(@"\.Erase\(|UpgradeOpen|GetObject\(\s*blockTable\[|GetObject\(\s*nested\["), body);

            // The structure takes the layer and the look of the block; the annotations, the ones of their layer, whatever is current.
            var append = WorkspaceHostSource.BodyOf(code, @"private static void Append\(");
            InOrder(append, "polyline.LayerId = annotationLayerId;", "polyline.ColorIndex = 256;", "polyline.Linetype = \"ByLayer\";",
                "polyline.Layer = \"0\";", "polyline.ColorIndex = 0;", "polyline.Linetype = \"ByBlock\";");
        }

        [Fact]
        public void TheDoorKeepsTheRequestBeforeHandingItOverAndForgetsItWhenAbandoned()
        {
            var door = WorkspaceHostSource.Code(DoorPartial);
            var request = WorkspaceHostSource.BodyOf(door, @"public RackCadClassicResult RequestMezzanineInsert\(MezzanineInsertRequest request\)");
            InOrder(request, "MezzanineDoorRules.RefusalOf(request)", "RackCadClassicStatus.Failed", "Send(MezzanineDoorRules.CommandOf(request.Action) + \" \",",
                "_pendingMezzanineInsert = new PendingMezzanineInsert(request, KeyOf(document))", "_pendingMezzanineInsert = null");
            // Each command takes only a request of its own action: one typed by hand never eats another.
            var take = WorkspaceHostSource.BodyOf(door, @"internal static PendingMezzanineInsert TakePendingMezzanine\(MezzanineDoorAction action\)");
            InOrder(take, "var pending = _pendingMezzanineInsert;", "if (pending == null || pending.Request.Action != action) return null;",
                "_pendingMezzanineInsert = null;", "return pending;");
            var forget = WorkspaceHostSource.BodyOf(door, @"private static void AbandonMezzanine\(long requestId\)");
            InOrder(forget, "_pendingMezzanineInsert.RequestId == requestId", "_pendingMezzanineInsert = null;");
            Assert.DoesNotMatch(new Regex(@"LockDocument|StartTransaction|SendStringToExecute|\[CommandMethod"), door);

            // «Dejar de esperar» before AutoCAD takes it: a late RACKMEZZANINEINSERTAR finds nothing and inserts nothing.
            var abandon = WorkspaceHostSource.BodyOf(WorkspaceHostSource.Code("src/RackCad.Plugin/VentanaRackCad/RackCadRackDoorPort.cs"), @"public void Abandon\(long requestId\)");
            Assert.Contains("AbandonMezzanine(requestId);", abandon);
        }

        [Fact]
        public void BringingAMezzanineOnlyReadsTheDesignOfThePickedBlock()
        {
            var command = WorkspaceHostSource.Code(Commands);
            Assert.Contains("[CommandMethod(\"RACKMEZZANINEABRIR\")]", command);
            var body = WorkspaceHostSource.BodyOf(command, @"public void RackMezzanineAbrir\(\)");
            InOrder(body, "RackCadRackDoorPort.TakePendingMezzanine(MezzanineDoorAction.Open)", "MezzanineDoorRules.NoOpenRequestText",
                "door?.Started(pending.RequestId);", "pending.Document != RackCadRackDoorPort.KeyOf(document)",
                "MezzanineDoorRules.OtherDrawingTextOf(MezzanineDoorAction.Open)", "MezzanineOpenService.Open(document);", "if (!outcome.Picked)", "MezzanineDoorRules.OpenCancelledText",
                "outcome.Kept == null && outcome.Problem == MezzanineKeptProblem.Unreadable", "outcome.Detail ?? MezzanineKeptReader.UnreadableText",
                "else if (outcome.Kept == null)", "MezzanineDoorRules.NotAMezzanineText",
                "MezzanineDoorRules.Opened(id, outcome.BlockName, outcome.Kept.Floor, outcome.Kept.Design)",
                "catch (System.Exception ex)", "door?.AnswerMezzanineInsert(answer);");

            var code = WorkspaceHostSource.Code(Materializer);
            var open = WorkspaceHostSource.BodyOf(code, @"internal static MezzanineOpenOutcome Open\(Document document\)");
            InOrder(open, "GetEntity(options);", "if (pick.Status != PromptStatus.OK) return MezzanineOpenOutcome.Cancelled();",
                "StartOpenCloseTransaction()", "OpenMode.ForRead", "MezzanineMaterializer.KeptOf(transaction, definition.ObjectId, out var problem, out var detail);");
            // Lote 4: the envelope of the rack first; the design of the Lote 3 only read, under its own key.
            var kept = WorkspaceHostSource.BodyOf(code, @"internal static MezzanineKept KeptOf\(");
            InOrder(kept, "MezzanineKeptReader.Read(RackBlockData.Read(transaction, definitionId),",
                "RackBlockData.ReadUnder(transaction, definitionId, MezzanineDoorRules.PayloadKey), out problem, out detail);");
            // It writes nothing: no lock, no write, no regen.
            Assert.DoesNotMatch(new Regex(@"OpenMode\.ForWrite|LockDocument|ApplyRegen|\.Erase\(|RackBlockData\.Write"), open);
        }

        [Fact]
        public void UpdatingRedrawsOnlyABlockThatKeepsAMezzanine_CheckedFirst_InOneTransaction()
        {
            var command = WorkspaceHostSource.Code(Commands);
            Assert.Contains("[CommandMethod(\"RACKMEZZANINEACTUALIZAR\")]", command);
            var body = WorkspaceHostSource.BodyOf(command, @"public void RackMezzanineActualizar\(\)");
            InOrder(body, "RackCadRackDoorPort.TakePendingMezzanine(MezzanineDoorAction.Update)", "MezzanineDoorRules.NoUpdateRequestText",
                "door?.Started(pending.RequestId);", "pending.Document != RackCadRackDoorPort.KeyOf(document)",
                "MezzanineDoorRules.OtherDrawingTextOf(MezzanineDoorAction.Update)", "MezzanineDoorRules.RefusalOf(request)",
                "unitsWarned = RackUnitsGuard.WarnIfNotInches(document);",
                "MezzanineUpdateService.Update(document, request.Drawing, request.TargetBlock, request.TargetDesign);",
                "catch (System.Exception ex)", "if (outcome != null)", "MezzanineDoorRules.UpdateReportOf(", "MezzanineDoorRules.Updated(",
                "request.TargetDesign, outcome.BecameRack)",
                "MezzanineDoorRules.UpdatedButFailed(", "MezzanineDoorRules.NotUpdated(", "door?.AnswerMezzanineInsert(answer);",
                "document.Editor.WriteMessage(\"\\n\" + report);");

            var code = WorkspaceHostSource.Code(Materializer);
            var update = WorkspaceHostSource.BodyOf(code, @"internal static MezzanineUpdateOutcome Update\(");
            // The block must still be there and keep THE design of the page BEFORE anything is imported or written.
            InOrder(update, "var committed = false;", "document.LockDocument()", "StartOpenCloseTransaction()", "!blockTable.Has(blockName)",
                "MezzanineDoorRules.TargetGoneText(blockName)", "kept = MezzanineMaterializer.KeptOf(check, blockTable[blockName], out var problem, out _);",
                "if (kept == null && problem == MezzanineKeptProblem.Unreadable)", "MezzanineDoorRules.TargetUnreadableText(blockName)",
                "if (kept == null) return MezzanineUpdateOutcome.Failure(MezzanineDoorRules.TargetNotMezzanineText(blockName));",
                "if (design == Guid.Empty || kept.Design != design)", "MezzanineDoorRules.TargetIsAnotherText(blockName)", "check.Commit();",
                // Lote 4: the name (the page's, or the one it had), the plan with it, and the envelope that keeps what the block had.
                "MezzanineKeptReader.NameOnUpdate(drawing.Floor.Name, kept,", "MezzanineDesign.DrawingNamed(drawing, rackName);",
                "MezzanineDesign.PayloadOf(MezzanineDesign.JsonOf(named.Floor, kept.Project), kept.Envelope?.Id ?? design.ToString(),", "rackName, kept.Envelope);",
                "BlockLibraryImporter.EnsureBlocks(", "StartTransaction()",
                "MezzanineMaterializer.Redefine(document.Database, transaction, blockTable[blockName], plan, envelope, out provisional);",
                "transaction.Commit();", "committed = true;", "SystemBlockWriter.ApplyRegen(document, regen: true);",
                "catch (System.Exception ex)", "committed ? MezzanineUpdateOutcome.FailedAfterCommit(ex.Message, references, becameRack) : MezzanineUpdateOutcome.Failure(ex.Message);");
            Assert.Equal(1, WorkspaceHostSource.Count(update, @"\.StartTransaction\("));

            // The redraw: refused without a design; only the entities of its own definition go; the nested blocks are never opened; the
            // references refresh and leave an Undo record.
            var redefine = WorkspaceHostSource.BodyOf(code, @"internal static int Redefine\(");
            InOrder(redefine, "if (KeptOf(transaction, definitionId, out _, out _) == null) throw", "NestedBlocks(", "GetObject(definitionId, OpenMode.ForWrite)",
                "foreach (ObjectId id in outer)", "entity.Erase();", "Fill(database, transaction, outer, plan, annotationLayerId, nested);",
                "RackBlockData.Write(transaction, definitionId, envelope);",
                "RackBlockData.RemoveUnder(transaction, definitionId, MezzanineDoorRules.PayloadKey);", "GetBlockReferenceIds(true, false)",
                "if (id.IsErased) continue;", "(BlockReference)transaction.GetObject(id, OpenMode.ForWrite, false, true);",
                "reference.Position = reference.Position;", "reference.RecordGraphicsModified(true);");
            Assert.Equal(1, WorkspaceHostSource.Count(redefine, @"\.Erase\("));
            Assert.DoesNotMatch(new Regex(@"GetObject\(\s*blockTable\[|GetObject\(\s*nested\["), redefine);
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
