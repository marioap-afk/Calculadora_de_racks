#nullable enable
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using Xunit;

namespace RackCad.Tests.Performance
{
    /// <summary>
    /// I-82: the static frontier of the two commands, which run only inside AutoCAD. What may be erased is proved by behaviour in
    /// <see cref="I82AnalyzerTests"/> and <see cref="I82LightenRulesTests"/>; these guards keep the AutoCAD side within what the Owner allowed:
    /// the analysis opens nothing for write, the cleanup erases only block definitions in one transaction, and neither saves, purges globally,
    /// audits, runs OVERKILL or changes a setting.
    /// </summary>
    public sealed class I82SourceGuardTests
    {
        private static string Source(string relative) => File.ReadAllText(Path.Combine(WorkspaceHostSource.RepoRoot(), relative));

        private const string Reader = "src/RackCad.Plugin/Performance/DrawingPerformanceReader.cs";
        private const string Executor = "src/RackCad.Plugin/Performance/DrawingLightenExecutor.cs";
        private const string Commands = "src/RackCad.Plugin/RackAligerarCommands.cs";

        [Fact]
        public void TheAnalysisOpensNothingForWriteAndCommitsNothing()
        {
            var code = Source(Reader);
            Assert.DoesNotContain("OpenMode.ForWrite", code);
            Assert.DoesNotContain(".Commit()", code);
            Assert.DoesNotContain(".Erase(", code);
            Assert.Contains("transaction.Abort(); // read only", code);
        }

        [Fact]
        public void TheCleanupErasesOnlyBlockDefinitionsInOneTransaction()
        {
            var code = Source(Executor);
            Assert.Single(Regex.Matches(code, @"StartTransaction\(\)"));
            Assert.Single(Regex.Matches(code, @"\.Commit\(\)"));
            Assert.Single(Regex.Matches(code, @"\.Erase\(\)"));
            Assert.Contains("record.Erase();", code);
            Assert.Contains("as BlockTableRecord", code);
            Assert.Contains("record.IsLayout", code);
            Assert.Contains("DrawingLightenRules.RefusalOf(choices, fresh)", code); // checked again inside the transaction, before any erase
            Assert.True(code.IndexOf("RefusalOf(choices, fresh)", System.StringComparison.Ordinal) < code.IndexOf("record.Erase();", System.StringComparison.Ordinal));
        }

        [Theory]
        [InlineData(Reader)]
        [InlineData(Executor)]
        [InlineData(Commands)]
        public void NothingSavesPurgesAuditsOrChangesASetting(string path)
        {
            var code = Source(path);
            foreach (var forbidden in new[] { "SaveAs(", ".Save(", "SetSystemVariable", "SendStringToExecute", "SendCommand", ".Explode(", "UserSettingsStore.Save", "Audit(" })
                Assert.DoesNotContain(forbidden, code);

            // No command of AutoCAD is written as text: not PURGE, AUDIT, OVERKILL or a save (comments may name them).
            var statements = string.Join("\n", code.Split('\n').Where(line => !line.TrimStart().StartsWith("//", System.StringComparison.Ordinal)));
            Assert.Empty(Regex.Matches(statements, "\"[^\"\\n]*\\b(PURGE|AUDIT|OVERKILL|QSAVE|SAVEAS|_SAVE)\\b[^\"\\n]*\"", RegexOptions.IgnoreCase));
        }

        [Fact]
        public void TheAnalysisLeavesNoUndoMarkAndTheCleanupIsOneUndo()
        {
            var code = Source(Commands);
            Assert.Contains("[CommandMethod(\"RACKRENDIMIENTO\", CommandFlags.Modal | CommandFlags.NoUndoMarker)]", code);
            Assert.Contains("[CommandMethod(\"RACKALIGERAR\", CommandFlags.Modal)]", code);

            // Typed by hand, only the keyword «Todas», answered, erases: the default is «Ninguna», and any other answer erases nothing.
            Assert.Contains("options.Keywords.Default = RackCadPerformanceCommands.NoneKeyword;", code);
            Assert.Contains("!string.Equals(answer.StringResult, RackCadPerformanceCommands.AllKeyword, StringComparison.Ordinal)", code);
        }
    }
}
