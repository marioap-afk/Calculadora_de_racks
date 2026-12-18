using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;
using RackCad.Application.Persistence;
using RackCad.Application.ProjectVariables;
using RackCad.Application.Systems.Mezzanine;
using RackCad.Application.VentanaRackCad;
using RackCad.Application.Workspace;
using RackCad.Domain.Systems.Mezzanine;
using RackCad.Domain.Systems.Selective;
using Xunit;

namespace RackCad.Tests
{
    /// <summary>
    /// I-78 (Lote 5, ADR-0077): what the page «Mezzanine» asks AutoCAD, by its pure rules: what opens, what a write does to the views of the drawing and what is said;
    /// and the Plugin side by its source, which decides nothing of its own.
    /// </summary>
    public class MezzanineDoorTests
    {
        private static readonly SessionId Session = new SessionId(7);

        private static MezzanineRack Example() => MezzanineTestKit.Example() with { Name = "Norte" };

        private static MezzanineWriteRequest Ask(MezzanineRack rack, string rackId, params MezzanineViewKey[] insert) => new MezzanineWriteRequest(1, Session, rack, rackId, insert);

        private static MezzanineViewKey Plan(int floor) => new MezzanineViewKey(MezzanineViewKind.Plan, floor);

        private static RackEmbedDocument View(MezzanineRack rack, MezzanineViewKey key, string id = "R1", string name = "Norte") =>
            new RackEmbedStore().Deserialize(MezzanineDesign.PayloadOf(MezzanineDesign.JsonOf(rack), id, name, key));

        private static string AsText(MezzanineRack rack) => MezzanineDesign.JsonOf(rack);

        // ------------------------------------------------------------------ opening one

        [Fact]
        public void AMezzanineOfTheDrawingOpensWithTheNameOfItsRack()
        {
            var rack = Example();
            var views = new[] { View(rack, Plan(0), name: "Norte 2"), View(rack, Plan(1), name: "Norte 2") };
            var read = MezzanineDoorRules.AnswerForOpen(4, "r1", views, null);
            Assert.Equal((true, "Norte 2", (string)null, 4L), (read.Opens, read.Name, read.Reason, read.RequestId));
            Assert.Equal(AsText(rack with { Name = "Norte 2" }), AsText(read.Rack)); // RACKRENOMBRAR and the copy rename the envelope: that name rules
            Assert.Empty(read.Sources);
        }

        [Fact]
        public void WhatIsNotOneWholeMezzanineDoesNotOpen()
        {
            var rack = Example();
            var view = View(rack, Plan(0));
            string Why(params RackEmbedDocument[] views)
            {
                var read = MezzanineDoorRules.AnswerForOpen(1, "R1", views, Array.Empty<MezzanineLevelSet>());
                Assert.False(read.Opens);
                Assert.Null(read.Rack);
                return read.Reason;
            }

            Assert.Equal(MezzanineDoorRules.GoneText, Why());
            Assert.Equal(MezzanineDoorRules.NotAMezzanineText, Why(view, View(rack, Plan(1), id: "R2")));

            var other = View(rack, Plan(1));
            other.Kind = RackEmbedDocument.KindSelective;
            Assert.Equal(MezzanineDoorRules.NotAMezzanineText, Why(other));
            Assert.Equal(MezzanineDoorRules.DivergentText("Norte"), Why(view, View(MezzanineEditing.WithCells(rack, 9), Plan(1))));

            var unknown = View(rack, Plan(1));
            unknown.View = "vista-de-otra-version";
            Assert.Contains("de un tipo que esta versión no conoce", Why(view, unknown));

            var broken = View(rack, Plan(0));
            broken.Design = "{}";
            Assert.StartsWith("Los datos del mezzanine «Norte» no se leen", Why(broken));
        }

        // ------------------------------------------------------------------ writing

        [Fact]
        public void ANewMezzanineNeedsViewsAndNoErrors()
        {
            var rack = Example();
            Assert.Equal(MezzanineDoorRules.NothingToWriteText, MezzanineDoorRules.PlanNew(Ask(null, null, Plan(0)), "M", MezzanineTestKit.Catalog).Reason);
            Assert.Equal(MezzanineDoorRules.NoViewsText, MezzanineDoorRules.PlanNew(Ask(rack, null), "M", MezzanineTestKit.Catalog).Reason);
            Assert.Equal(MezzanineDoorRules.NoViewsText, MezzanineDoorRules.PlanNew(Ask(rack, null, Plan(9)), "M", MezzanineTestKit.Catalog).Reason); // a view it does not have

            var wrong = MezzanineEditing.WithFrame(rack, rack.Frames[0].Id, frame => frame with { AutoHeight = false, Height = 60 });
            Assert.StartsWith("El mezzanine tiene errores: ", MezzanineDoorRules.PlanNew(Ask(wrong, null, Plan(0)), "M", MezzanineTestKit.Catalog).Reason);

            var plan = MezzanineDoorRules.PlanNew(Ask(rack, null, Plan(0), Plan(2), Plan(0)), "Mezzanine 3", MezzanineTestKit.Catalog);
            Assert.True(plan.CanWrite);
            Assert.Equal("Mezzanine 3", plan.Name);
            Assert.Equal(new[] { Plan(0), Plan(2) }, plan.Insert);
            Assert.Empty(plan.Views);
            Assert.Equal("Mezzanine 3", MezzanineDesign.Read(plan.DesignJson).Mezzanine.Name);
        }

        [Fact]
        public void AnUpdateKeepsEachViewAndErasesTheOnesThatAreGone()
        {
            var before = Example();
            var lineE = before.Lines[before.Lines.Count - 1];
            var frontE = new MezzanineViewKey(MezzanineViewKind.FrontUp, lineE.Id);
            var views = new[] { View(before, Plan(0)), View(before, Plan(3)), View(before, frontE), View(before, new MezzanineViewKey(MezzanineViewKind.Section, 2)) };

            var after = MezzanineEditing.RemoveFloor(MezzanineEditing.RemoveLine(before, before.Lines.Count - 1), 2) with { Name = "  " };
            var plan = MezzanineDoorRules.PlanUpdate(Ask(after, "R1"), views, MezzanineTestKit.Catalog);
            Assert.True(plan.CanWrite, plan.Reason);
            Assert.Equal(new[] { false, true, true, false }, plan.Views.Select(view => view.Erases).ToArray());
            Assert.Equal((2, 2, "Norte"), (plan.Redrawn, plan.Erased, plan.Name)); // a blank name is the one it had
            Assert.Empty(plan.FloorsWithoutPlan); // it had the plan of a floor that is gone: no other is missed by it

            // With every view of it gone nothing is written, unless another one comes in.
            var gone = new[] { views[1], views[2] };
            Assert.Equal(MezzanineDoorRules.NoSurvivorText, MezzanineDoorRules.PlanUpdate(Ask(after, "R1"), gone, MezzanineTestKit.Catalog).Reason);
            Assert.True(MezzanineDoorRules.PlanUpdate(Ask(after, "R1", Plan(1)), gone, MezzanineTestKit.Catalog).CanWrite);
        }

        [Fact]
        public void ANewFloorWithNoPlanInTheDrawingIsSaid()
        {
            var before = Example();
            var after = MezzanineEditing.AddFloor(before);
            var plan = MezzanineDoorRules.PlanUpdate(Ask(after, "R1"), new[] { View(before, Plan(1)), View(before, Plan(2)), View(before, Plan(3)) }, MezzanineTestKit.Catalog);
            Assert.Equal(new[] { 4 }, plan.FloorsWithoutPlan);
            var done = MezzanineDoorRules.Done(Ask(after, "R1"), "R1", plan, null, " Nota. ");
            Assert.Equal("AutoCAD volvió a dibujar el mezzanine «Norte» en su lugar (3 vistas). El dibujo no tiene la planta del Piso 4: puedes insertarla con «Insertar vista…». Un «U» lo deshace. Nota.", done.Message);
            Assert.Equal((true, false, "R1", "Norte"), (done.Written, done.Failed, done.RackId, done.RackName));
        }

        [Fact]
        public void WhatAWriteDidIsSaidInAFewWords()
        {
            var rack = Example();
            var request = Ask(rack, null, Plan(0), Plan(1));
            Assert.Equal("AutoCAD insertó el mezzanine «Sur» con 2 vistas. Ya es un rack del dibujo: sale en la lista de la ventana y en el BOM. Un «U» lo deshace.",
                MezzanineDoorRules.Done(request, "X", MezzanineDoorRules.PlanNew(request, "Sur", MezzanineTestKit.Catalog)).Message);

            var update = Ask(MezzanineEditing.RemoveFloor(rack, 2), "R1", Plan(1));
            var plan = MezzanineDoorRules.PlanUpdate(update, new[] { View(rack, Plan(0)), View(rack, Plan(3)) }, MezzanineTestKit.Catalog);
            Assert.StartsWith("AutoCAD volvió a dibujar el mezzanine «Norte» en su lugar (1 vista), insertó 1 vista nueva y borró 1 vista que ya no tiene.", MezzanineDoorRules.Done(update, "R1", plan).Message);

            Assert.Equal((false, false), (MezzanineDoorRules.Cancelled(request).Written, MezzanineDoorRules.Cancelled(request).Failed));
            Assert.EndsWith("El dibujo no cambió.", MezzanineDoorRules.Failed(request, "algo.").Message);
            Assert.Contains("se copiaron de la biblioteca 1 bloque de pieza", MezzanineDoorRules.Failed(request, null, 1).Message);
            Assert.True(MezzanineDoorRules.Refused(request, " ").Failed);
        }

        [Fact]
        public void TheCustomPropertiesAndWhatThisVersionDoesNotKnowStay()
        {
            var rack = Example();
            var view = View(rack, Plan(0));
            view.Design = view.Design.Replace("\"Kind\"", "\"DeOtraVersion\": 5, \"Kind\"");
            var plan = MezzanineDoorRules.PlanUpdate(Ask(MezzanineEditing.WithCells(rack, 8), "R1"), new[] { view }, MezzanineTestKit.Catalog);
            Assert.True(plan.CanWrite, plan.Reason);
            Assert.Contains("\"DeOtraVersion\": 5", plan.DesignJson);
            Assert.Equal(8, MezzanineDesign.Read(plan.DesignJson).Mezzanine.CellCount);
        }

        [Fact]
        public void ThePointIsWhatTheFirstViewStartsAt()
        {
            Assert.Contains("esquina superior izquierda de la planta", MezzanineDoorRules.PointPromptOf(new[] { Plan(0) }));
            Assert.Contains("esquina izquierda, al nivel de piso", MezzanineDoorRules.PointPromptOf(new[] { new MezzanineViewKey(MezzanineViewKind.Section, 1) }));
        }

        // ------------------------------------------------------------------ the numbers of the page

        [Theory]
        [InlineData("92.5", 92.5)]
        [InlineData(" 92,5 in", 92.5)]
        [InlineData("36 5/16\"", 36.3125)]
        [InlineData("3/4", 0.75)]
        [InlineData(".5", 0.5)]
        [InlineData("0", 0.0)]
        public void AMeasureIsReadAsItIsWritten(string text, double value)
        {
            Assert.True(MezzanineNumbers.TryParse(text, out var read));
            Assert.Equal(value, read, 9);
        }

        [Theory]
        [InlineData(null)]
        [InlineData("")]
        [InlineData("ancho")]
        [InlineData("-4")]
        [InlineData("1,234.5")]
        [InlineData("1/0")]
        [InlineData("12 4")]
        [InlineData("1e3")]
        public void WhatIsNotAMeasureIsNotANumber(string text) => Assert.False(MezzanineNumbers.TryParse(text, out _));

        // ------------------------------------------------------------------ the types that follow the drawing

        [Fact]
        public void ALinkedTypeFollowsItsSourceAndTheOthersStay()
        {
            var rack = MezzanineTestKit.Example();
            var grid = MezzanineTestKit.Grid(rack);
            MezzanineLevelSet Source(double first) => new MezzanineLevelSet(new MezzanineLevelSource(MezzanineSourceKind.Selective, "S1", 1, "Selectivo «S», frente 1"),
                new[] { new MezzanineSourceLevel(grid.Base + first, MezzanineBeam.Step, 4, MezzanineSurface.None), new MezzanineSourceLevel(grid.Base + first + 30, MezzanineBeam.Step, 4, MezzanineSurface.None) });

            var linked = MezzanineEditing.WithSource(rack, grid, "m1", Source(6));
            var (same, none) = MezzanineEditing.FollowSources(linked, grid, new[] { Source(6) });
            Assert.Same(linked, same);
            Assert.Empty(none);

            var (moved, changed) = MezzanineEditing.FollowSources(linked, grid, new[] { Source(10) });
            Assert.Equal(new[] { linked.Types.Single(type => type.Id == "m1").Name }, changed);
            Assert.Equal(10.0, moved.Types.Single(type => type.Id == "m1").Sections[0][0].Separation);
            Assert.Equal(rack.Types.Where(type => type.Id != "m1"), moved.Types.Where(type => type.Id != "m1"));

            // A source the drawing no longer has changes nothing: the levels are the mezzanine's own.
            Assert.Same(linked, MezzanineEditing.FollowSources(linked, grid, Array.Empty<MezzanineLevelSet>()).Rack);
        }

        // ------------------------------------------------------------------ the lists of the racks of the drawing

        [Fact]
        public void TheListsNameTheViewsOfAMezzanineInItsWords()
        {
            var rack = Example();
            var keys = new[]
            {
                Plan(0), Plan(1), new MezzanineViewKey(MezzanineViewKind.Section, 2), new MezzanineViewKey(MezzanineViewKind.FrontUp, 3), new MezzanineViewKey(MezzanineViewKind.FrontDown, 3),
                new MezzanineViewKey(MezzanineViewKind.Lateral, 3), new MezzanineViewKey(MezzanineViewKind.LinePlan, 3),
            };
            var entry = Assert.Single(RackListBuilder.Build(keys.Select(key => View(rack, key)).ToList()));
            Assert.Equal("corte del mezzanine, frontal de línea ×2, lateral de línea, planta de línea, planta del mezzanine ×2", entry.ViewsLabel);

            // One word repeated is not another view, and what is not of a mezzanine stays as it was.
            Assert.Null(MezzanineViewWords.KindOf("planta", 0));
            Assert.Null(MezzanineViewWords.KindOf("linea-lateral", 0));
        }

        [Fact]
        public void TheTemplatesOfTheDrawingKnowTheMezzaninesThatTakeTheirLevels()
        {
            var rack = Example();
            var linked = rack with { Types = rack.Types.Select((type, at) => at == 0 ? type with { Source = new MezzanineLevelSource(MezzanineSourceKind.Template, "F1", 0, "Plantilla «Tres niveles»") } : type).ToList() };
            Assert.Equal(new[] { "F1" }, MezzanineSources.TemplatesOf(AsText(linked)));
            Assert.Empty(MezzanineSources.TemplatesOf(AsText(rack)));
            Assert.Empty(MezzanineSources.TemplatesOf("{}"));
            Assert.Empty(MezzanineSources.TemplatesOf("no es un diseño"));
            Assert.Empty(MezzanineSources.TemplatesOf(null));

            var template = new DrawingSystemTemplate { Id = "f1", Name = "Tres niveles", Kind = DrawingSystemTemplateKind.Frente };
            template.Levels.Add(new SelectiveCell { Pallet = new Tarima { Frente = 40, Alto = 50 }, PalletCount = 2, BeamId = TestCatalogIds.Profiles.Beams.SelectiveThreeRivet, BeamPeralte = 4.0 });
            var register = DrawingTemplatesRegister.Parse(DrawingTemplatesRegister.Empty.WithSystems(new[] { template }));
            TemplateRackSource Rack(string id, string name, MezzanineRack of) => new TemplateRackSource(id, name, AsText(of), RackEmbedDocument.KindMezzanine);
            var read = DrawingTemplatesRules.Read(register, new[] { Rack("R2", "Sur", linked), Rack("R1", "Norte", linked), Rack("R3", "Otro", rack) }, ProjectVariablesReadResult.Absent(), null);
            var entry = Assert.Single(read.Systems);
            Assert.Equal(new[] { "Norte", "Sur" }, entry.Mezzanines);
            Assert.Empty(entry.Uses); // a write of the page never redraws a mezzanine
        }

        // ------------------------------------------------------------------ the Plugin side, by its source

        private const string Commands = "src/RackCad.Plugin/RackMezzanineCommands.cs";
        private const string Writer = "src/RackCad.Plugin/Drawing/Mezzanine/MezzanineWriter.cs";
        private const string DoorPartial = "src/RackCad.Plugin/VentanaRackCad/RackCadRackDoorPort.Mezzanine.cs";

        [Fact]
        public void TheCommandsHaveTheFlagsOfWhatTheyDo()
        {
            var command = WorkspaceHostSource.Code(Commands);
            Assert.Contains("[CommandMethod(\"RACKMEZZANINE\", RackCadWindowShortcuts.WindowFlags)]", command);
            Assert.Contains("[CommandMethod(\"RACKMEZZANINEABRIR\", CommandFlags.NoUndoMarker | CommandFlags.NoHistory)]", command); // it only reads
            Assert.Contains("[CommandMethod(\"RACKMEZZANINEINSERTAR\")]", command); // with their undo marker: one «U» undoes the whole write
            Assert.Contains("[CommandMethod(\"RACKMEZZANINEAPLICAR\")]", command);

            var read = WorkspaceHostSource.BodyOf(command, @"public void ReadMezzanine\(\)");
            InOrder(read, "TakePendingMezzanineRead()", "if (pending == null)", "MezzanineDoorRules.NothingWaitingText", "pending.Document != RackCadRackDoorPort.KeyOf(document)",
                "MezzanineDoorRules.OtherDrawingText", "MezzanineSources.OfDrawing(", "MezzanineDoorRules.AnswerForOpen(", "catch (System.Exception ex)", "MezzanineDesignRead.Refused(",
                "door?.AnswerMezzanineRead(read);");
            Assert.DoesNotMatch(new Regex(@"Started\(|WarnIfNotInches|MezzanineWriter|RackBlockData\.Write"), read);
        }

        [Fact]
        public void AWriteChecksTheDrawingFirstThenAsksThePointAndWritesOnce()
        {
            var command = WorkspaceHostSource.Code(Commands);
            var written = WorkspaceHostSource.BodyOf(command, @"private static MezzanineWritten Written\(");
            InOrder(written, "RackCommandSupport.FindRackBlocks(document, request.RackId)", "MezzanineDoorRules.PlanNew(", "MezzanineDoorRules.PlanUpdate(",
                "if (!plan.CanWrite) return MezzanineDoorRules.Refused(request, plan.Reason);", "RackUnitsGuard.WarnIfNotInches(document)", "document.Editor.GetPoint(",
                "return MezzanineDoorRules.Cancelled(request);", "MezzanineWriter.Write(document, rackId, plan, blocks, point);", "return MezzanineDoorRules.Done(");
            var write = WorkspaceHostSource.BodyOf(command, @"private static void Write\(bool inserts\)");
            InOrder(write, "TakePendingMezzanineWrite(inserts)", "door?.Started(pending.Request.RequestId);", "pending.Document == RackCadRackDoorPort.KeyOf(document)", "MezzanineDoorRules.OtherDrawingText",
                "catch (System.Exception ex)", "ErrorStatus.OnLockedLayer", "MezzanineDoorRules.Failed(", "door?.AnswerMezzanineWrite(answer);");
            Assert.DoesNotMatch(new Regex(@"CreateSystemBlock|RedefineSystemBlock|SendStringToExecute|MezzanineViews\."), command);
        }

        [Fact]
        public void TheWriterDoesEverythingInOneTransaction()
        {
            var write = WorkspaceHostSource.BodyOf(WorkspaceHostSource.Code(Writer), @"internal static string\[\] Write\(");
            InOrder(write, "new MezzanineAssembly(plan.Rack, catalog)", "MezzanineViews.Arrange(", "document.LockDocument()", "BlockLibraryImporter.EnsureForPlan(", "RackUpdateAllScope.ReusePieces()",
                "StartTransaction()", "foreach (var update in plan.Views)", "stale.UnionWith(Erase(transaction, blockId));", ".RedefineSystemBlock(", "AppendShapes(", "RackBlockData.Write(",
                ".CreateSystemBlock(", "RackBlockData.Write(", "Place(", "transaction.Commit();", "SystemBlockWriter.PurgeAfterCommit(", "SystemBlockWriter.ApplyRegen(document, regen: true);");
            Assert.Equal(1, WorkspaceHostSource.Count(write, @"StartTransaction\("));
            Assert.Equal(1, WorkspaceHostSource.Count(write, @"\.Commit\("));
        }

        // The point is said in the UCS of the user and the blocks go in the world; a mezzanine with another name takes it to its blocks; and what counts pieces starts at 0.
        [Fact]
        public void WhereAndWithWhichNameItIsWritten()
        {
            var command = WorkspaceHostSource.Code(Commands);
            Assert.Contains("point = answer.Value.TransformBy(document.Editor.CurrentUserCoordinateSystem);", command);
            InOrder(WorkspaceHostSource.BodyOf(command, @"private static void Write\(bool inserts\)"), "MezzanineWriter.Imported = 0;", "try", "catch (System.Exception ex)", "MezzanineDoorRules.Failed(");
            var writer = WorkspaceHostSource.Code(Writer);
            InOrder(WorkspaceHostSource.BodyOf(writer, @"internal static string\[\] Write\("), "!string.Equals(embed.Name?.Trim(), plan.Name, StringComparison.Ordinal)", "Rename(", "MezzanineBlockNames.Reserve(");
            InOrder(WorkspaceHostSource.BodyOf(writer, @"private static void Rename\("), "if (blockTable.Has(name)) return;", ".Name = name;");
            foreach (var kind in Enum.GetNames(typeof(MezzanineShapeKind)).Where(kind => kind != nameof(MezzanineShapeKind.Railing)))
                Assert.Contains("MezzanineShapeKind." + kind + " => (\"RACKCAD_MEZZANINE_", writer); // each kind on its own layer; «_» is the railing
        }

        // What does not serve a mezzanine says so, and never «draw its planta first».
        [Fact]
        public void TheWarehouseAndTheProjectionSayAMezzanineIsNotForThem()
        {
            foreach (var file in new[] { "src/RackCad.Plugin/RackLayoutCommands.cs", "src/RackCad.Plugin/RackLayoutCommands.Fill.cs" })
                InOrder(WorkspaceHostSource.Code(file), "if (SaysItIsAMezzanine(editor, embed)) return;", "Where(IsPlantaViewBlock)");
            InOrder(WorkspaceHostSource.Code("src/RackCad.Plugin/RackLayoutCommands.Ventana.cs"), "if (IsMezzanine(blocks[0].Embed))", "MezzanineDoorRules.NoWarehouseText", "Where(IsPlantaViewBlock)");
            Assert.Contains("RackEmbedDocument.KindMezzanine", WorkspaceHostSource.Code("src/RackCad.Plugin/Views/RackProjectionSnapshotReader.cs"));
        }

        [Fact]
        public void TheDoorKeepsTheRequestBeforeHandingItOverAndForgetsItWhenAbandoned()
        {
            var door = WorkspaceHostSource.Code(DoorPartial);
            InOrder(WorkspaceHostSource.BodyOf(door, @"public RackCadClassicResult RequestMezzanineWrite\(MezzanineWriteRequest request\)"), "request?.Rack == null", "return Send(", "_pendingMezzanineWrite = new PendingMezzanineWrite(",
                "_pendingMezzanineWrite = null");
            InOrder(WorkspaceHostSource.BodyOf(door, @"internal static PendingMezzanineWrite TakePendingMezzanineWrite\(bool inserts\)"), "pending.Request.Inserts != inserts) return null;", "_pendingMezzanineWrite = null;", "return pending;");
            Assert.DoesNotMatch(new Regex(@"LockDocument|StartTransaction|SendStringToExecute|\[CommandMethod"), door);
            Assert.Contains("AbandonMezzanine(requestId);", WorkspaceHostSource.BodyOf(WorkspaceHostSource.Code("src/RackCad.Plugin/VentanaRackCad/RackCadRackDoorPort.cs"), @"public void Abandon\(long requestId\)"));
        }

        private static void InOrder(string text, params string[] parts)
        {
            var at = 0;
            foreach (var part in parts)
            {
                var found = text.IndexOf(part, at, StringComparison.Ordinal);
                Assert.True(found >= 0, "Falta, en ese orden: " + part);
                at = found + part.Length;
            }
        }
    }
}
