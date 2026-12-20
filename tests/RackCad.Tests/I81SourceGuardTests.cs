using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;
using Xunit;

namespace RackCad.Tests
{
    /// <summary>
    /// I-81 N-18 and N-28: the engine knows neither AutoCAD nor WPF; the command writes in one transaction, confirmed in one place, and does not
    /// name a rack with the writer of one block nor with the allocator of new names.
    /// </summary>
    public sealed class I81SourceGuardTests
    {
        private const string Engine = "src/RackCad.Application/Renaming/";
        private const string Adapter = "src/RackCad.Plugin/Renaming/";
        private const string Executor = Adapter + "RackRenameExecutor.cs";
        private const string Drawing = Adapter + "RackRenameDrawing.cs";
        private const string Command = "src/RackCad.Plugin/RackRenombrarCommands.cs";

        private static readonly IReadOnlyDictionary<string, string> Sources = EnvelopeSourceGuards.ProductionSources().ToDictionary(file => file.Path, file => file.Code);

        private static readonly Regex OtherNameWriters = new Regex(@"\b(?:RackBlockRenamer|SyncName|RackLogicalNameAllocator|RackLogicalNameSource)\b");

        private static IReadOnlyList<KeyValuePair<string, string>> Of(params string[] places)
        {
            var found = Sources.Where(source => places.Any(place => source.Key.StartsWith(place, StringComparison.Ordinal))).ToList();
            Assert.All(places, place => Assert.Contains(found, source => source.Key.StartsWith(place, StringComparison.Ordinal)));
            return found;
        }

        [Fact]
        public void TheEngineKnowsNeitherAutoCadNorTheWindow()
        {
            var engine = Of(Engine);
            Assert.True(engine.Count >= 10, engine.Count + " archivos");
            Assert.All(engine, source => Assert.DoesNotMatch(@"\bAutodesk\b|\bSystem\.Windows\b|\bRackCad\.(?:Plugin|UI)\b", source.Value));
        }

        [Fact]
        public void NothingOfTheRenamingUsesAnotherWriterOfNames()
        {
            var everything = Of(Engine, Adapter, Command, "src/RackCad.UI/RackRename", "src/RackCad.Plugin/VentanaRackCad/RackCadRackDoorPort.Rename.cs");
            Assert.All(everything, source => Assert.DoesNotMatch(OtherNameWriters, source.Value));
            Assert.Matches(OtherNameWriters, "RackBlockRenamer.SyncName(transaction, id, name);");
            Assert.Contains(Sources, source => OtherNameWriters.IsMatch(source.Value)); // they are still called like that where they belong
        }

        [Fact]
        public void EverythingIsWrittenInOneTransactionThatIsConfirmedOnceAndOnlyWhenItWrote()
        {
            var all = string.Join("\n", Of(Adapter, Command).Select(source => source.Value));
            Assert.Single(Regex.Matches(all, @"\bStartTransaction\s*\("));
            Assert.Single(Regex.Matches(all, @"\bLockDocument\s*\("));
            Assert.Single(Regex.Matches(all, @"\.\s*Commit\s*\("));
            Assert.DoesNotMatch(@"\bStartOpenCloseTransaction\b|\bOpenCloseTransaction\b", all);
            Assert.Matches(@"if \(outcome\.Kind == RackRenameOutcomeKind\.Written\) transaction\.Commit\(\);", Sources[Executor]);
        }

        /// <summary>Only a property that is written is in the Undo: without it, U gives the names back and the screen keeps the ones that were undone.</summary>
        [Fact]
        public void AReferenceIsDrawnAgainWhenItIsUndoneToo()
        {
            Assert.Matches(@"reference\.Position = reference\.Position;\s*reference\.RecordGraphicsModified\(true\);", Sources[Drawing]);
        }

        [Fact]
        public void TheWindowHasNoWayToTheDrawing()
        {
            var window = Of("src/RackCad.UI/RackRename");
            Assert.All(window, source => Assert.DoesNotMatch(@"\bAutodesk\b|\bIRackRenameDrawing\b|\bRackRenameRun\b", source.Value));
        }
    }
}
