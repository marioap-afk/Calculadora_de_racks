using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using RackCad.Application.Systems.Dynamic;
using RackCad.Application.Systems.PushBack;
using RackCad.Application.Systems.Selective;
using RackCad.Domain.Systems.PushBack;
using RackCad.Domain.Systems.Shared;
using Xunit;

namespace RackCad.Tests
{
    /// <summary>
    /// Source-characterization guards for the I-18b increment 4b round-trip wiring: the Push Back kind handler, its
    /// registration as the FIFTH embedded kind, the <c>EditPushBack</c> multiview edit, and the (unchanged) consumers that
    /// adopt Push Back automatically through the registry. RackCad.Tests must NOT load the Plugin (AutoCAD refs, ADR-0003),
    /// so these read the Plugin <c>.cs</c> as TEXT. Same pattern as <see cref="PushBackPluginSourceGuardTests"/>.
    /// </summary>
    public class PushBackRoundTripSourceGuardTests
    {
        private static DirectoryInfo RepoRoot()
        {
            var dir = new DirectoryInfo(AppContext.BaseDirectory);
            while (dir != null && !File.Exists(Path.Combine(dir.FullName, "RackCad.sln")))
            {
                dir = dir.Parent;
            }

            Assert.True(dir != null, "Could not locate the repo root (RackCad.sln) from the test output directory.");
            return dir;
        }

        private static string ReadPluginSource(string relativePath)
        {
            var path = Path.Combine(RepoRoot().FullName, "src", "RackCad.Plugin", relativePath);
            Assert.True(File.Exists(path), $"Plugin source not found: {path}");
            return File.ReadAllText(path);
        }

        private static int Count(string src, string needle)
        {
            var count = 0;
            var i = 0;
            while ((i = src.IndexOf(needle, i, StringComparison.Ordinal)) >= 0)
            {
                count++;
                i += needle.Length;
            }

            return count;
        }

        private static string Handler => ReadPluginSource(Path.Combine("KindHandlers", "PushBackKindHandler.cs"));
        private static string Registry => ReadPluginSource(Path.Combine("KindHandlers", "KindHandlerRegistry.cs"));
        private static string Interface => ReadPluginSource(Path.Combine("KindHandlers", "IRackKindHandler.cs"));
        private static string Commands => ReadPluginSource("RackPushBackCommands.cs");
        private static string Menu => ReadPluginSource("RackMenuCommands.cs");
        private static string BomTotal => ReadPluginSource("RackInventarioCommands.BomTotal.cs");
        private static string Restamp => ReadPluginSource("RackEnvelopeRestamp.cs");
        private static string Duplicar => ReadPluginSource("RackDuplicarCommands.cs");
        private static string Layout => ReadPluginSource("RackLayoutCommands.cs");

        /// <summary>Every <c>[CommandMethod("NAME")]</c> declared anywhere in the Plugin (excluding bin/obj).</summary>
        private static IReadOnlyList<string> AllCommandMethods()
        {
            var pluginDir = Path.Combine(RepoRoot().FullName, "src", "RackCad.Plugin");
            var names = new List<string>();
            foreach (var file in Directory.EnumerateFiles(pluginDir, "*.cs", SearchOption.AllDirectories))
            {
                if (file.Contains($"{Path.DirectorySeparatorChar}obj{Path.DirectorySeparatorChar}", StringComparison.OrdinalIgnoreCase)
                    || file.Contains($"{Path.DirectorySeparatorChar}bin{Path.DirectorySeparatorChar}", StringComparison.OrdinalIgnoreCase))
                {
                    continue;
                }

                foreach (Match match in Regex.Matches(File.ReadAllText(file), "\\[CommandMethod\\(\"([^\"]+)\""))
                {
                    names.Add(match.Groups[1].Value);
                }
            }

            return names;
        }

        // ---- Handler ----

        [Fact]
        public void Handler_ImplementsInterface_WithPushBackKindAndBomLabel()
        {
            Assert.Contains("PushBackKindHandler : IRackKindHandler", Handler);
            Assert.Contains("Kind => RackEmbedDocument.KindPushBack", Handler);
            Assert.Contains("BomLabel => \"Push Back\"", Handler);
        }

        [Fact]
        public void Handler_DelegatesEditToEditPushBack_NoInlineEditLogic()
        {
            Assert.Contains("RackPushBackCommands.EditPushBack(document, blockId, embed)", Handler);
        }

        [Fact]
        public void Handler_BuildBom_UsesStore_RequiresPushBackDesign_PushBackResolverAndBomBuilder()
        {
            Assert.Contains("new RackProjectStore().Deserialize(embed.Design)", Handler);
            Assert.Contains("project?.PushBackDesign == null", Handler);
            // I-74 Lote 17 (ADR-0064): the design with what its variables give, and never the stored one when a link gives no value.
            Assert.Contains("PushBackEffectiveDesign.ResolveDocument(project.PushBackDesign, projectVariables, catalog)", Handler);
            // I-77-L02 (ADR-0063): what the rack draws is counted by PushBackBomBuilder in RackItemSource, and its items are added to it.
            Assert.Contains("RackBomItems.Build(embed.Id, embed.Name, RackItemSource.Of(new PushBackResolver(catalog).Resolve(resolution.Design), catalog), catalog,", Handler);
            Assert.Contains("PushBackBomBuilder.Build(system, catalog)", File.ReadAllText(Path.Combine(RepoRoot().FullName, "src", "RackCad.Application", "BomItems", "RackItemSource.cs")));
            Assert.Contains("BomBuildResult.BrokenProjectVariableReference(", Handler);
        }

        [Fact]
        public void Handler_NeverUsesDynamicResolverOrSystemBomBuilder()
        {
            Assert.DoesNotContain("DynamicRackSystemResolver", Handler);
            Assert.DoesNotContain("SystemBomBuilder", Handler);
        }

        [Fact]
        public void Handler_RestampReturnsDesignJsonUnchanged()
        {
            // I-47 G14 la reapunta al contrato tipado: la propiedad protegida sigue siendo que Push Back no
            // tiene identidad interior que re-estampar, no la forma exacta del retorno.
            Assert.Contains(
                "RestampDesign(string designJson, string newId, string copyName) => RestampResult.Success(designJson)",
                Handler);
        }

        // ---- Registry ----

        // I-37D re-apunta estas dos: lo que fijan es que Push Back siga INMEDIATAMENTE despues de Dynamic y que no
        // haya duplicados, no que el registro tenga para siempre cinco entradas. Cantilever entra DESPUES de Push
        // Back, asi que la relacion protegida no se toca y el conteo sube a seis.
        [Fact]
        public void Registry_RegistersTenHandlers_PushBackImmediatelyAfterDynamic_InExactOrder()
        {
            var order = new[]
            {
                "new SelectiveKindHandler()",
                "new DynamicKindHandler()",
                "new PushBackKindHandler()",
                "new CantileverKindHandler()",
                "new CabeceraKindHandler()",
                "new CamaKindHandler()",
                "new PickTowerKindHandler()",
                "new MezzanineKindHandler()",
                "new SteelBeamKindHandler()",
                "new SteelColumnKindHandler()",
                "new SteelFrameKindHandler()",
            };

            var previous = -1;
            foreach (var handler in order)
            {
                var index = Registry.IndexOf(handler, StringComparison.Ordinal);
                Assert.True(index > previous, $"registry handler out of canonical order or missing: {handler}");
                previous = index;
            }

            Assert.Equal(11, Count(Registry, "KindHandler()")); // exactly eleven constructions (I-79 Lote 4: the tower; I-78 Lote 5: the mezzanine; I-88: the beam, the column and the frame), no duplicates
            Assert.Equal(1, Count(Registry, "new PushBackKindHandler()"));

            // Push Back sigue pegado a Dynamic: nada se colo entre los dos.
            Assert.True(
                Registry.IndexOf("new PushBackKindHandler()", StringComparison.Ordinal) >
                Registry.IndexOf("new DynamicKindHandler()", StringComparison.Ordinal));
        }

        [Fact]
        public void Registry_CommentUpdatedToTenKinds()
        {
            Assert.Contains("eleven embedded kinds", Registry); // I-79 Lote 4, I-78 Lote 5 and I-88
            Assert.DoesNotContain("ten embedded kinds", Registry);
            Assert.DoesNotContain("nine embedded kinds", Registry);
            Assert.DoesNotContain("eight embedded kinds", Registry);
            Assert.DoesNotContain("seven embedded kinds", Registry);
            Assert.DoesNotContain("six embedded kinds", Registry);
            Assert.DoesNotContain("four embedded kinds", Registry);
            Assert.DoesNotContain("five embedded kinds", Registry);
        }

        [Fact]
        public void Registry_PreservesTheDispatchSurface()
        {
            Assert.Contains("KindDispatch<IRackKindHandler>", Registry); // explicit construction, no reflection
            Assert.Contains("TryGet(string kind", Registry);             // ordinal lookup
            Assert.Contains("TryGetIgnoreCase(string kind", Registry);   // ignore-case lookup
            Assert.Contains("TryResolveAll(", Registry);                 // preflight-all
            Assert.Contains("IReadOnlyList<IRackKindHandler> Handlers", Registry); // read-only collection
        }

        [Fact]
        public void Interface_IsNotModifiedForPushBack()
        {
            Assert.DoesNotContain("PushBack", Interface);
        }

        // ---- EditPushBack ----

        [Fact]
        public void EditPushBack_Exists_UsesWindowAndLoadExisting()
        {
            Assert.Contains("internal static void EditPushBack(", Commands);
            Assert.Contains("new RackPushBackSystemWindow(canInsertInAutoCad: true)", Commands);
            Assert.Contains("window.LoadExisting(project.PushBackDesign, embed.Id, embed.Name, project)", Commands);
        }

        [Fact]
        public void EditPushBack_FindsLinkedBlocks_AndInnerPreflightsBeforeAnyRedraw()
        {
            Assert.Contains("RackCommandSupport.FindRackBlocks(document, id)", Commands);
            Assert.Contains("RackCommandSupport.PreflightInnerSources(blocks, RackSystemKind.PushBack, project)", Commands);

            var preflight = Commands.IndexOf("PreflightInnerSources(blocks, RackSystemKind.PushBack", StringComparison.Ordinal);
            var firstRedraw = Commands.IndexOf("RedrawInPlace(", StringComparison.Ordinal);
            Assert.True(preflight >= 0 && firstRedraw >= 0 && preflight < firstRedraw,
                "inner-source preflight must precede the first RedrawInPlace");
        }

        [Fact]
        public void EditPushBack_ValidatesKindViewAndSectionBeforeModifying()
        {
            var firstRedraw = Commands.IndexOf("RedrawInPlace(", StringComparison.Ordinal);
            var kindCheck = Commands.IndexOf("RackEmbedDocument.KindPushBack, StringComparison.OrdinalIgnoreCase", StringComparison.Ordinal);
            var descriptorCall = Commands.IndexOf("IsValidPushBackDescriptor(viewBlock.Embed)", StringComparison.Ordinal);

            Assert.True(kindCheck >= 0 && kindCheck < firstRedraw, "envelope kind check must precede geometry");
            Assert.True(descriptorCall >= 0 && descriptorCall < firstRedraw, "view descriptor check must precede geometry");

            // the descriptor helper covers all three views + the section rule
            Assert.Contains("RackEmbedDocument.ViewPlanta", Commands);
            Assert.Contains("RackEmbedDocument.ViewFrontal", Commands);
            Assert.Contains("RackEmbedDocument.ViewLateral", Commands);

            // I-42: la regla de la SECCION frontal deja de ser una comparacion literal contra los dos ordinales y pasa
            // a delegarse en la autoridad compartida (0 y 1 = los dos cortes del lado A, 2 y 3 = los del lado B). Se
            // exige la delegacion, que es MAS fuerte: asi el comando y el editor no pueden discrepar sobre que
            // secciones existen, cosa que dos listas de literales si permitian.
            Assert.Contains("PushBackSystemFrontalBuilder.IsValidSection(", Commands);
            Assert.Contains("PushBackSystemFrontalBuilder.DecodeSection(", Commands);
            Assert.DoesNotContain("section != (int)PushBackFrontalEnd", Commands);
        }

        [Fact]
        public void EditPushBack_RedrawsWithTheThreeDrawServices_EveryRedrawRegenFalse()
        {
            Assert.Contains("new PushBackPlantaDrawService().RedrawInPlace(", Commands);
            Assert.Contains("new PushBackFrontalDrawService().RedrawInPlace(", Commands);
            Assert.Contains("new PushBackSystemDrawService().RedrawInPlace(", Commands);
            Assert.Equal(Count(Commands, "RedrawInPlace("), Count(Commands, "regen: false")); // every RedrawInPlace defers regen
        }

        [Fact]
        public void EditPushBack_RenamesViaSyncName_ErasesStale_AndDoesExactlyOneBatchRegen()
        {
            Assert.Contains("RackBlockRenamer.SyncName(", Commands);
            Assert.Contains("RackCommandSupport.EraseViewBlocks(document, staleViewBlocks)", Commands);
            Assert.Equal(1, Count(Commands, "document.Editor.Regen()")); // one explicit batch regen for the in-place work
        }

        [Fact]
        public void EditPushBack_UsesResolvedByBlockPerView_AndAdditionalViewCarriesEmbedAndProject()
        {
            Assert.Contains("preflight.ResolvedByBlock[viewBlock.BlockId]", Commands);
            Assert.Contains("RackSystemKind.PushBack, id, window.InsertionRequest.Views", Commands);
            Assert.Contains("batchProducts.PrepareAll(batchRequest", Commands);
            Assert.Contains("RackViewBatchExecution.Run(document, batchProducts, batchRequest", Commands);
        }

        [Fact]
        public void EditPushBack_UsesNoDynamicOrSelectiveDrawServicesOrBuilders()
        {
            Assert.DoesNotContain("DynamicSystemDrawService", Commands);
            Assert.DoesNotContain("DynamicPlantaDrawService", Commands);
            Assert.DoesNotContain("DynamicFrontalDrawService", Commands);
            Assert.DoesNotContain("DynamicSystemLateralBuilder", Commands);
            Assert.DoesNotContain("SelectiveSystemDrawService", Commands);
            Assert.DoesNotContain("SelectiveLateralBuilder", Commands);
        }

        // ---- Consumers (unchanged; adopt Push Back through the registry only) ----

        [Fact]
        public void Rackeditar_ResolvesOnlyViaKindHandlerDispatch_NoPushBackEditBranch()
        {
            Assert.Contains("KindHandlerDispatch.TryResolve(editor, embed.Kind, out var handler)", Menu);

            // Scope to the RACKEDITAR method (the file's RACKCAD menu keeps the 4a PushBackInsertionRequest dispatch).
            var editIdx = Menu.IndexOf("[CommandMethod(\"RACKEDITAR\")]", StringComparison.Ordinal);
            Assert.True(editIdx >= 0);
            var editSection = Menu.Substring(editIdx);
            Assert.DoesNotContain("PushBack", editSection);
        }

        [Fact]
        public void Rackbomtotal_ResolvesAllViaKindHandlerDispatch_NoPushBackBranch()
        {
            Assert.Contains("KindHandlerDispatch.TryResolveAll(", BomTotal);
            Assert.DoesNotContain("PushBack", BomTotal);
        }

        [Fact]
        public void RackEnvelopeRestamp_ResolvesViaRegistryIgnoreCase_NoPushBackBranch()
        {
            Assert.Contains("KindHandlerRegistry.Default.TryGetIgnoreCase(", Restamp);
            Assert.DoesNotContain("PushBack", Restamp);
        }

        /// <summary>I-51 G4: the RACKDUPLICAR half moved to <see cref="G_R3_Duplicar_ResolvesKindIgnoreCase_WithNoPerSystemBranch"/>
        /// (a property, not one exact line); the RACKLAYOUT half stays literal.</summary>
        [Fact]
        public void CopyAndLayout_AcceptPushBackViaIgnoreCaseLookup_WithNoPerKindBranch()
        {
            var src = Layout;

            Assert.Contains("KindHandlerDispatch.TryResolveIgnoreCase(editor, embed.Kind, out _)", src);
            Assert.DoesNotContain("KindPushBack", src);        // no hard-coded per-kind arm
            Assert.DoesNotContain("PushBackKindHandler", src);
        }

        /// <summary>
        /// I-51 G4, G-R3. RACKDUPLICAR accepts Push Back — and every registered kind — through the case-INSENSITIVE
        /// resolution alone, with no per-system branch however it is written: no <c>RackEmbedDocument.Kind*</c> constant,
        /// no string literal equal to a kind value, no concrete <c>*KindHandler</c> type, no comparison or switch on a
        /// <c>Kind</c>, no system catalogue. Checked on the CODE (comments and literal contents masked), not on one line.
        /// </summary>
        [Fact]
        public void G_R3_Duplicar_ResolvesKindIgnoreCase_WithNoPerSystemBranch()
        {
            var code = PluginSourceCode.Mask(Duplicar);

            Assert.Matches(@"\bTry(?:ResolveIgnoreCase|GetIgnoreCase)\s*\(", code);
            Assert.DoesNotMatch(@"\bTry(?:Resolve|ResolveAll|Get)\s*\(", code);   // the case-SENSITIVE seams

            var kinds = typeof(RackCad.Application.Persistence.RackEmbedDocument)
                .GetFields(System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.Static)
                .Where(field => field.IsLiteral && field.Name.StartsWith("Kind", StringComparison.Ordinal))
                .ToList();
            Assert.Contains(kinds, field => field.Name == "KindPushBack");

            var literals = PluginSourceCode.StringLiterals(Duplicar);
            foreach (var kind in kinds)
            {
                Assert.DoesNotMatch(@"\b" + kind.Name + @"\b", code);
                Assert.DoesNotContain(literals, literal =>
                    string.Equals(literal.Trim(), (string)kind.GetRawConstantValue(), StringComparison.OrdinalIgnoreCase));
            }

            Assert.DoesNotMatch(@"\b(?!IRackKindHandler\b)[A-Z]\w*KindHandler\b", code);
            Assert.DoesNotMatch(@"\b(?:RackSystemKind|SystemRegistry)\b", code);
            Assert.DoesNotMatch(@"\.\s*Kind\b\s*(?:==|!=|\.|\bswitch\b)|(?:==|!=)\s*[\w.]*\.\s*Kind\b|\bswitch\s*\([^)]*\.\s*Kind\s*\)", code);
            Assert.DoesNotContain(PluginSourceCode.Calls(code, "Equals").Concat(PluginSourceCode.Calls(code, "Compare")),
                call => call.Arguments.Any(argument => Regex.IsMatch(argument, @"\.\s*Kind\b")));
        }

        // ---- Increment 5a: end-to-end chain closure ----

        [Fact]
        public void EditPushBack_RegenAndFinalMessage_ShareOneChangedInPlaceAuthority_IncludingErasedCuts()
        {
            // An edit that ONLY erased stale cuts still changed the drawing: the regen and the success message must be
            // driven by the SAME expression, and erasedPhantoms must be part of it.
            Assert.Contains("var changedInPlace = updatedLateral + updatedFrontal + updatedPlanta + erasedPhantoms > 0;", Commands);
            Assert.Contains("if (changedInPlace)", Commands);              // the single explicit regen
            Assert.Contains("editor.WriteMessage(changedInPlace", Commands); // the final report
            Assert.Equal(3, Count(Commands, "changedInPlace"));             // declaration + regen gate + message gate
            Assert.Equal(1, Count(Commands, "document.Editor.Regen()"));
        }

        [Fact]
        public void CommandMethodNames_AreUnique_SoRackpushbackAndRpbCannotCollide()
        {
            var all = AllCommandMethods();
            Assert.NotEmpty(all);

            var duplicates = all
                .GroupBy(name => name, StringComparer.OrdinalIgnoreCase)
                .Where(group => group.Count() > 1)
                .Select(group => group.Key)
                .ToList();
            Assert.True(duplicates.Count == 0, "duplicate [CommandMethod] names: " + string.Join(", ", duplicates));

            Assert.Equal(1, all.Count(n => string.Equals(n, "RACKPUSHBACK", StringComparison.OrdinalIgnoreCase)));
            Assert.Equal(1, all.Count(n => string.Equals(n, "RPB", StringComparison.OrdinalIgnoreCase)));
        }

        [Fact]
        public void MenuAndDirectCommand_ConvergeOnTheSameDrawPath()
        {
            // The direct RACKPUSHBACK command body ends in DrawPushBackView...
            var start = Commands.IndexOf("public void RackPushBack()", StringComparison.Ordinal);
            var end = Commands.IndexOf("internal static void DrawPushBackView(", StringComparison.Ordinal);
            Assert.True(start >= 0 && end > start, "could not isolate the RACKPUSHBACK command body");
            Assert.Contains("DrawPushBackView(", Commands.Substring(start, end - start));

            // The typed menu now composes the same Foundation preparation and G8 placement through the ID18 driver.
            Assert.Contains("RackViewBatchProducts.PushBack", Menu);
            Assert.Contains("pushBack.Views", Menu);
            Assert.Contains("RackViewBatchExecution.Run", Menu);
        }
    }
}
