using System;
using System.Collections.Generic;
using System.Linq;
using RackCad.Application.Drawing;
using RackCad.Application.Persistence;
using RackCad.Application.ProjectVariables;
using RackCad.Application.Renaming;
using RackCad.Application.Systems.Dynamic;
using RackCad.Application.Systems.PushBack;
using RackCad.Application.Systems.Selective;
using RackCad.Domain.Systems.Shared;
using Xunit;

namespace RackCad.Tests
{
    /// <summary>
    /// An independent copy (RACKDUPLICAR and RACKLAYOUT, by <c>RackCloner</c>) of a rack called like a number changes its label and not the number
    /// of a frente, of a level or the letter of a side.
    /// </summary>
    public class RackCopyLabelsTests
    {
        private const double NameHeight = 9.0; // one and a half times the 6 of the numbers
        private const double NumberHeight = 6.0;

        private static RackEmbedDocument Embed(string kind, string name, string design = null)
            => I81RenameKit.Embed(kind, "copia", name, "planta", -1, design ?? I81RenameKit.Design(kind, name));

        private static List<RackRenameText> Texts(params (string Text, double Height)[] texts)
            => texts.Select((text, place) => new RackRenameText("t" + place, text.Text, text.Height, null)).ToList();

        /// <summary>What the texts of the copy say, in their order.</summary>
        private static string[] Copied(RackEmbedDocument embed, IReadOnlyList<RackRenameText> texts, string from, string to, ProjectVariablesReadResult variables = null)
        {
            var labels = RackCopyLabels.Of(embed, texts, from, to, () => variables ?? ProjectVariablesReadResult.Absent(), () => I81RenameKit.Catalog);
            return texts.Select(text => labels.TryGetValue(text.Key, out var renamed) ? renamed : text.Text).ToArray();
        }

        private static void OnlyTheNameChanges(string kind, string design, IEnumerable<HeaderBlockInstance> drawn)
        {
            var annotations = drawn.Where(instance => instance.Role == HeaderBlockRole.Annotation).ToList();
            var name = Assert.Single(annotations, one => one.Text == "1" && Math.Abs(one.TextHeight - NameHeight) < 1e-9);
            Assert.Contains(annotations, one => one.Text == "1" && one != name); // the number that used to change with it
            var texts = Texts(annotations.Select(one => (one.Text, one.TextHeight)).ToArray());
            var before = texts.ToList();

            var copied = Copied(Embed(kind, "1 - copia", design), texts, "1", "1 - copia");

            Assert.Equal(annotations.Select(one => one == name ? "1 - copia" : one.Text), copied);
            Assert.Equal(before, texts); // what it was given is only read
        }

        [Fact]
        public void TheCopyOfASelectivoCalled1KeepsItsFrente1InEveryView()
        {
            var catalog = I81RenameKit.Catalog;
            var system = DimensionViewScenarios.Selective(DimensionDetail.None, false, catalog);
            (system.Name, system.DrawRackName, system.NumberFronts, system.NumberLevels) = ("1", true, true, true);
            var design = I81RenameKit.Design(I81RenameKit.Selective, "1");

            OnlyTheNameChanges(I81RenameKit.Selective, design, new SelectiveFrontalBuilder().Build(system, catalog));
            OnlyTheNameChanges(I81RenameKit.Selective, design, new SelectivePlantaBuilder().Build(system, catalog));
        }

        [Fact]
        public void TheCopyOfADinamicoCalled1KeepsItsFrente1()
        {
            var catalog = I81RenameKit.Catalog;
            var system = DimensionViewScenarios.Dynamic(DimensionDetail.None, catalog);
            (system.Name, system.DrawRackName, system.NumberFronts, system.NumberLevels) = ("1", true, true, true);
            OnlyTheNameChanges(I81RenameKit.Dynamic, I81RenameKit.Design(I81RenameKit.Dynamic, "1"), new DynamicSystemPlantaBuilder().Build(system, catalog));
        }

        [Theory]
        [InlineData("1")]
        [InlineData("10")]
        [InlineData("A")]
        [InlineData("B")]
        public void InAPushBackTheLetterOfASideAndTheNumbersStay(string name)
            => Assert.Equal(
                new[] { name, "copia", name },
                Copied(Embed(I81RenameKit.PushBack, name), Texts((name, NumberHeight), (name, NameHeight), (name, NumberHeight)), name, "copia"));

        [Fact]
        public void ANumberIsNotALabelWhenTheNameIsNotDrawn()
        {
            var design = I81RenameKit.Design(I81RenameKit.Selective, "1", label: false);
            Assert.Equal(new[] { "1", "2" }, Copied(Embed(I81RenameKit.Selective, "1", design), Texts(("1", NumberHeight), ("2", NumberHeight)), "1", "copia"));
        }

        [Fact]
        public void WhetherTheNameIsDrawnIsWhatTheVariableSays()
        {
            foreach (var drawn in new[] { true, false })
            {
                var variables = ProjectVariablesReadResult.Readable(G9ContractTestSupport.Registry(LinkedYesNoTests.YesNoJson(G9ContractTestSupport.IdA, "NOMBRE", drawn)));
                var design = I81RenameKit.Linked(I81RenameKit.Design(I81RenameKit.Selective, "1", label: !drawn), "selective.drawRackName", G9ContractTestSupport.IdA);
                Assert.Equal(new[] { "1", drawn ? "copia" : "1" }, Copied(Embed(I81RenameKit.Selective, "1", design), Texts(("1", NumberHeight), ("1", NameHeight)), "1", "copia", variables));
            }
        }

        [Fact]
        public void TheHeightOfTheNameFollowsTheScaleOfTheAnnotations()
        {
            var design = I81RenameKit.Design(I81RenameKit.Selective, "1", change: selective => selective.AnnotationScale = 2.0);
            Assert.Equal(new[] { "1", "copia" }, Copied(Embed(I81RenameKit.Selective, "1", design), Texts(("1", NumberHeight * 2), ("1", NameHeight * 2)), "1", "copia"));
        }

        [Fact]
        public void ADesignThatCannotBeReadLeavesTheNumbers()
        {
            foreach (var embed in new[] { null, new RackEmbedDocument(), Embed(I81RenameKit.Selective, "1", "{"), Embed(I81RenameKit.Mezzanine, "1") })
                Assert.Equal(new[] { "1" }, Copied(embed, Texts(("1", NumberHeight)), "1", "copia"));
        }

        [Fact]
        public void AnyOtherNameChangesAsAlwaysAndTheDesignIsNotRead()
        {
            var texts = Texts(("Fila 1", NameHeight), ("Fila 1 - lado derecho", NameHeight), ("Fila 10", NameHeight), ("1", NumberHeight));
            var labels = RackCopyLabels.Of(
                null, texts, "Fila 1", "Fila 2", () => throw new InvalidOperationException("variables"), () => throw new InvalidOperationException("catalog"));
            Assert.Equal(new[] { "t0=Fila 2", "t1=Fila 2 - lado derecho" }, labels.Select(label => label.Key + "=" + label.Value));
        }

        [Fact]
        public void TheFrontalOfTheRightSideChangesItsLabelAndKeepsTheFrente1()
            => Assert.Equal(
                new[] { "1", "copia - lado derecho" },
                Copied(Embed(I81RenameKit.Selective, "1"), Texts(("1", NumberHeight), ("1 - lado derecho", NameHeight)), "1", "copia"));
    }
}
