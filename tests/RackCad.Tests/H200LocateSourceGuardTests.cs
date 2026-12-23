using System;
using System.Linq;
using System.Text.RegularExpressions;
using Xunit;

namespace RackCad.Tests
{
    /// <summary>
    /// H200: «Localizar en el dibujo» of RACKRENOMBRAR only looks. It opens nothing for writing, writes no selection and has no transaction of its
    /// own, so the one of «Aplicar» stays the only one that writes, with its single U (I81SourceGuardTests keeps that count).
    /// </summary>
    public sealed class H200LocateSourceGuardTests
    {
        private const string Locator = "src/RackCad.Plugin/Renaming/RackRenameLocator.cs";
        private const string Command = "src/RackCad.Plugin/RackRenombrarCommands.cs";

        private static string Source(string path)
            => EnvelopeSourceGuards.ProductionSources().Single(file => string.Equals(file.Path, path, StringComparison.Ordinal)).Code;

        [Fact]
        public void LocatingOnlyReadsTheDrawing()
        {
            var locator = Source(Locator);
            Assert.DoesNotMatch(@"OpenMode\.ForWrite|\bUpgradeOpen\b|\bStartTransaction\b|\bLockDocument\b|\.Commit\s*\(|\bSetImpliedSelection\b|\bErase\s*\(", locator);
            Assert.DoesNotMatch(@"\bWrite(?:Envelope|Label)\b|\bRenameBlock\b|\bRackRenameRun\b|\bRackRenameExecutor\b", locator);
            Assert.Matches(@"InDocumentTransaction\.Run\(", locator);
            Assert.Matches(@"\bSetCurrentView\(", locator);
        }

        [Fact]
        public void TheCommandLocatesWithoutPickingNorReadingTheTableAgain()
        {
            var command = Source(Command);
            var locate = Regex.Match(command, @"private static void Locate\(.*?\r?\n        }\r?\n", RegexOptions.Singleline);
            Assert.True(locate.Success);
            Assert.Contains("RackRenameLocator.Locate(", locate.Value);
            Assert.Contains("batch.Located(", locate.Value);
            Assert.DoesNotMatch(@"\bReadSelection\b|\bbatch\.Show\(|\bApply\(|\bGetSelection\b", locate.Value);
            Assert.Matches(@"window\.Asked == RackRenameAsked\.Locate\)\s*\{\s*Locate\(document, batch, window\.LocatedRackId, ucs\);\s*continue;", command);
        }
    }
}
