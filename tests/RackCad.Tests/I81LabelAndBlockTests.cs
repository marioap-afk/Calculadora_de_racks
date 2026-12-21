using System.Collections.Generic;
using System.Linq;
using RackCad.Application;
using RackCad.Application.Persistence;
using RackCad.Application.Renaming;
using RackCad.Application.Systems.Shared;
using RackCad.Domain.Systems.Selective;
using RackCad.Domain.Systems.Shared;
using Xunit;

namespace RackCad.Tests
{
    /// <summary>I-81 N-11 and N-12: which text is the name of the rack, and which name each block ends with.</summary>
    public class I81LabelAndBlockTests
    {
        private const double NameHeight = 9.0; // one and a half times the 6 of the numbers
        private const double NumberHeight = 6.0;

        private static RackRenamePlan Apply(I81Drawing drawing, string prefix, params string[] rackIds)
        {
            var plan = drawing.Plan(I81RenameKit.Options(prefix), rackIds);
            Assert.True(plan.CanApply, string.Join(" ", plan.Errors.Concat(plan.Rows.Select(row => row.Message))));
            Assert.Equal(RackRenameOutcomeKind.Written, drawing.Apply(plan).Kind);
            return plan;
        }

        private static string Texts(I81Drawing drawing, string key) => string.Join(" ", drawing.Of(key).Texts.Select(text => text.Value));

        // ---- N-11: the label ---------------------------------------------------------------------------------------

        [Fact]
        public void ARackCalledLikeAFrenteChangesItsNameAndNotTheNumber()
        {
            var drawing = new I81Drawing();
            var key = drawing.Add(I81RenameKit.Selective, "a", "1", texts: new[]
            {
                drawing.Label("1", NumberHeight), drawing.Label("2", NumberHeight), drawing.Label("1", NameHeight), drawing.Label("1", NumberHeight),
            });
            var label = drawing.Of(key).Texts[2];
            Apply(drawing, "N ", "a");
            Assert.Equal("1 2 N 1 1", Texts(drawing, key));
            Assert.Equal(label with { Value = "N 1" }, drawing.Of(key).Texts[2]); // its layer, its height and which text it is stay
            Assert.Equal(1, drawing.Refreshed);
        }

        [Fact]
        public void TheDrawingIsOnlyRegeneratedForAViewThatIsInsideAnotherBlock()
        {
            var drawing = new I81Drawing();
            var inside = drawing.Add(I81RenameKit.Selective, "a", "Uno", texts: new[] { drawing.Label("Uno", NameHeight) });
            var alone = drawing.Add(I81RenameKit.Selective, "b", "Dos", texts: new[] { drawing.Label("Dos", NameHeight) });
            Assert.False(drawing.Apply(drawing.Plan(I81RenameKit.Options("N "), "a", "b")).NeedsRegen); // confirming drew both again

            drawing.InsideAnotherBlock = inside;
            Assert.False(drawing.Apply(drawing.Plan(I81RenameKit.Options("M "), "b")).NeedsRegen);
            Assert.True(drawing.Apply(drawing.Plan(I81RenameKit.Options("L "), "a", "b")).NeedsRegen); // whichever it is, also the first one
            Assert.Equal(("L 1", "L 2"), (Texts(drawing, inside), Texts(drawing, alone)));
        }

        [Theory]
        [InlineData("A")]
        [InlineData("B")]
        [InlineData("10")]
        public void TheLetterOfASideOrANumberNeedTheHeightOfTheName(string name)
        {
            var drawing = new I81Drawing();
            var key = drawing.Add(I81RenameKit.PushBack, "a", name, "planta", texts: new[] { drawing.Label(name, NumberHeight) });
            var plan = Apply(drawing, "N ", "a");
            Assert.Equal(name, Texts(drawing, key));
            Assert.Contains(plan.Notices, notice => notice.Contains("etiqueta"));
            Assert.Equal(0, drawing.Refreshed);
        }

        [Fact]
        public void AnyOtherNameIsToldByItsTextWhateverItsHeight()
        {
            var drawing = new I81Drawing();
            var key = drawing.Add(I81RenameKit.Dynamic, "a", " VNA 7 ", "planta", texts: new[] { drawing.Label("VNA 7", 22.0), drawing.Label("VNA 70", NameHeight), drawing.Label("F1", NumberHeight) });
            Apply(drawing, "N ", "a");
            Assert.Equal("N 1 VNA 70 F1", Texts(drawing, key));
        }

        [Fact]
        public void TheFrontOfTheRightSideSaysItsSide()
        {
            var drawing = new I81Drawing();
            var design = I81RenameKit.Design(I81RenameKit.Selective, "R");
            var left = drawing.Add(I81RenameKit.Selective, "a", "R", "frontal", 0, design, "R", texts: new[] { drawing.Label("R", NameHeight) });
            var right = drawing.Add(I81RenameKit.Selective, "a", "R", RackViewCodec.SelectiveRightFrontal, 0, design, "R - lado derecho", texts: new[] { drawing.Label("R - lado derecho", NameHeight), drawing.Label("R", NumberHeight) });
            Apply(drawing, "N ", "a");
            Assert.Equal("N 1", Texts(drawing, left));
            Assert.Equal("N 1 - lado derecho R", Texts(drawing, right));
            Assert.Equal("N 1 - lado derecho", drawing.Of(right).BlockName);
        }

        [Fact]
        public void TheLabelIsDrawnWithoutTheOuterSpacesAndTheNameKeepsThem()
        {
            var drawing = new I81Drawing();
            var key = drawing.Add(I81RenameKit.Selective, "a", "R", texts: new[] { drawing.Label("R", NameHeight) });
            var plan = drawing.Plan(I81RenameKit.Options("  N ") with { Suffix = "  " }, "a");
            drawing.Apply(plan);
            Assert.Equal("N 1", drawing.Of(key).Texts[0].Value);
            Assert.Equal("  N 1  ", drawing.EmbedOf(key).Name);
            Assert.Contains(plan.Notices, notice => notice.Contains("espacio"));
            Assert.Equal("N 1", drawing.Of(key).BlockName);
        }

        [Fact]
        public void ALabelThatIsMissingOrRepeatedIsNotTouchedAndItIsSaid()
        {
            foreach (var texts in new[] { new[] { "Otro" }, new[] { "R", "R" }, new string[0] })
            {
                var drawing = new I81Drawing();
                var key = drawing.Add(I81RenameKit.Selective, "a", "R", texts: texts.Select(text => drawing.Label(text, NameHeight)).ToArray());
                var plan = Apply(drawing, "N ", "a");
                Assert.Equal(string.Join(" ", texts), Texts(drawing, key));
                Assert.Contains(plan.Notices, notice => notice.Contains("etiqueta"));
                Assert.Equal("N 1", drawing.EmbedOf(key).Name);
            }
        }

        [Fact]
        public void WithTheOptionOffATextLikeTheNameIsOfTheUser()
        {
            var drawing = new I81Drawing();
            var key = drawing.Add(
                I81RenameKit.Selective, "a", "R", design: I81RenameKit.Design(I81RenameKit.Selective, "R", label: false), texts: new[] { drawing.Label("R", NameHeight) });
            var plan = Apply(drawing, "N ", "a");
            Assert.Equal("R", Texts(drawing, key));
            Assert.DoesNotContain(plan.Notices, notice => notice.Contains("etiqueta"));
        }

        [Fact]
        public void WhetherItIsDrawnIsWhatTheVariableSays()
        {
            foreach (var drawn in new[] { true, false })
            {
                var drawing = new I81Drawing
                {
                    Variables = ProjectVariablesReadResult.Readable(G9ContractTestSupport.Registry(LinkedYesNoTests.YesNoJson(G9ContractTestSupport.IdA, "NOMBRE", drawn))),
                };
                var design = I81RenameKit.Linked(I81RenameKit.Design(I81RenameKit.Selective, "R", label: !drawn), "selective.drawRackName", G9ContractTestSupport.IdA);
                var key = drawing.Add(I81RenameKit.Selective, "a", "R", design: design, texts: new[] { drawing.Label("R", NameHeight) });
                Apply(drawing, "N ", "a");
                Assert.Equal(drawn ? "N 1" : "R", Texts(drawing, key));
            }
        }

        [Fact]
        public void TheHeightOfTheNameFollowsTheScaleOfTheAnnotations()
        {
            var drawing = new I81Drawing();
            var design = I81RenameKit.Design(I81RenameKit.Selective, "1", change: selective => selective.AnnotationScale = 2.0);
            var key = drawing.Add(I81RenameKit.Selective, "a", "1", design: design, texts: new[] { drawing.Label("1", NameHeight), drawing.Label("1", NameHeight * 2) });
            Apply(drawing, "N ", "a");
            Assert.Equal("1 N 1", Texts(drawing, key));
        }

        [Fact]
        public void TheHeightTheBuildersDrawTheNameWithIsTheOneExpected()
        {
            // If a system drew it with another height, a rack called «1» would lose its label: the three say it here.
            var catalog = I81RenameKit.Catalog;
            var selective = DimensionViewScenarios.Selective(DimensionDetail.None, false, catalog);
            var dynamic = DimensionViewScenarios.Dynamic(DimensionDetail.None, catalog);
            var pushBack = DimensionViewScenarios.PushBackSingleSided(DimensionDetail.None, catalog);
            foreach (var views in new[] { DimensionViewScenarios.SelectiveViews(selective, catalog), DimensionViewScenarios.DynamicViews(dynamic, catalog), DimensionViewScenarios.PushBackSingleSidedViews(pushBack, catalog) })
            {
                var names = views.SelectMany(view => view.Instances).Where(instance => instance.Text?.Trim() == DimensionViewScenarios.RackName).ToList();
                Assert.NotEmpty(names);
                Assert.All(names, name => Assert.Equal(NameHeight, name.TextHeight, 6));
                Assert.DoesNotContain(views.SelectMany(view => view.Instances), instance => instance.Text != null && instance.Text.Trim().All(char.IsDigit) && instance.TextHeight == NameHeight);
            }
        }

        // ---- N-12: the names of the blocks -------------------------------------------------------------------------

        private static string Resolve(string blocks, params string[] others)
        {
            var moving = blocks.Split(' ').Select(block => block.Split('>')).Select(block => new RackRenameBlock(block[0], block[0], block[1])).ToList();
            var all = moving.Select(block => block.Current).Concat(others).ToList();
            var given = RackRenameBlockNames.Resolve(moving, all);

            // Whatever was decided, the table of blocks accepts it step by step and nothing temporary is left.
            var changes = moving.Where(block => given.ContainsKey(block.Key)).Select(block => (block.Key, block.Current, given[block.Key])).ToList();
            var table = all.ToDictionary(name => name, name => name);
            foreach (var (key, name) in RackRenameBlockNames.Steps(changes, all, index => "tmp" + index))
            {
                Assert.DoesNotContain(table.Where(entry => entry.Key != key), entry => string.Equals(entry.Value, name, System.StringComparison.OrdinalIgnoreCase));
                table[key] = name;
            }

            Assert.DoesNotContain(table.Values, name => name.StartsWith("tmp"));
            return string.Join(" ", moving.Select(block => table[block.Key]));
        }

        [Theory]
        [InlineData("a>b b>a", "b a")] // two that swap
        [InlineData("a>b b>c c>a", "b c a")] // a cycle of three
        [InlineData("a>b b>c c>d", "b c d")] // a chain
        [InlineData("c>d b>c a>b", "d c b")]
        [InlineData("a>x b>y", "x y")]
        [InlineData("a>a b>A", "a b")] // only its case changes: it stays, and nobody takes it
        [InlineData("a>x b>x", "x b")] // two that want the same: the first has it
        [InlineData("a>X b>x", "X b")]
        [InlineData("a>x b>x c>b", "x b c")] // the one that loses keeps its own, which then nobody takes
        [InlineData("a>x b>x c>b d>c", "x b c d")]
        [InlineData("a> b>a", "a b")] // nothing can be written: it stays
        public void ANameIsLookedAtAsItWillBeAtTheEnd(string blocks, string expected) => Assert.Equal(expected, Resolve(blocks));

        [Theory]
        [InlineData("a>z", "a")]
        [InlineData("a>Z", "a")]
        [InlineData("a>z b>a", "a b")]
        [InlineData("a>b b>z", "a b")]
        [InlineData("a>b b>a c>z", "b a c")]
        public void ANameOfABlockOutsideTheBatchIsNotTaken(string blocks, string expected) => Assert.Equal(expected, Resolve(blocks, "z"));

        [Fact]
        public void ATemporaryNameIsNeverOneThatIsUsed()
            => Assert.Equal(new[] { "tmp2", "tmp3" }, RackRenameBlockNames.Steps(new[] { ("1", "a", "b"), ("2", "b", "a") }, new[] { "a", "b", "TMP0", "tmp1" }, index => "tmp" + index).Take(2).Select(step => step.Name));

        [Fact]
        public void ANameLongerThanAutoCadTakesIsNotWritten()
        {
            Assert.True(RackRenameBlockNames.WantsAnother(new RackRenameBlock("a", "a", new string('x', 255))));
            Assert.False(RackRenameBlockNames.WantsAnother(new RackRenameBlock("a", "a", new string('x', 256))));

            var drawing = new I81Drawing();
            var key = drawing.Add(I81RenameKit.Selective, "a", "R", block: "R");
            var prefix = new string('x', 300);
            var plan = Apply(drawing, prefix, "a");
            Assert.Equal("R", drawing.Of(key).BlockName);
            Assert.Equal(prefix + "1", drawing.EmbedOf(key).Name);
            Assert.Contains(plan.Notices, notice => notice.Contains("«R» conserva"));
        }

        /// <summary>The name each view of each system gets is the one «Actualizar» gives it (I-57), written here by hand.</summary>
        [Theory]
        [InlineData("selective", 1, "frontal", 0, "N 1")]
        [InlineData("selective", 2, "frontal", 0, "N 1 - frente F1")]
        [InlineData("selective", 2, "frontal", 1, "N 1 - frente F2")]
        [InlineData("selective", 2, "frontal-derecha", 1, "N 1 - frente F2 - lado derecho")]
        [InlineData("selective", 1, "lateral", 2, "N 1 - lateral 3")]
        [InlineData("selective", 1, "planta", -1, "N 1 - planta")]
        [InlineData("dynamic", 1, "lateral", 0, "N 1 - lateral 1")]
        [InlineData("dynamic", 1, "frontal", 0, "N 1 - frontal salida")]
        [InlineData("dynamic", 1, "frontal", 1, "N 1 - frontal entrada")]
        [InlineData("dynamic", 1, "planta", -1, "N 1 - planta")]
        [InlineData("pushback", 1, "lateral", 1, "N 1 - lateral 2")]
        [InlineData("pushback", 1, "frontal", 0, "N 1 - frontal entrada-salida")]
        [InlineData("pushback", 1, "frontal", 1, "N 1 - frontal posterior")]
        [InlineData("pushback", 1, "planta", -1, "N 1 - planta")]
        [InlineData("cabecera", 1, "lateral", -1, "N 1")]
        [InlineData("cabecera", 1, "planta", -1, "N 1 - planta")]
        [InlineData("cama", 1, null, -1, "N 1")]
        [InlineData("cantilever", 1, "frontal", -1, "N 1 - frontal")]
        [InlineData("cantilever", 1, "lateral", 1, "N 1 - lateral 2")]
        [InlineData("cantilever", 1, "planta", -1, "N 1 - planta")]
        public void EachViewGetsTheNameItsEditorGivesIt(string kind, int fondos, string view, int section, string expected)
        {
            var drawing = new I81Drawing();
            var key = drawing.Add(kind, "a", "R", view, section, I81RenameKit.Design(kind, "R", fondos), "viejo");
            Apply(drawing, "N ", "a");
            Assert.Equal(expected, drawing.Of(key).BlockName);
        }

        [Fact]
        public void APushBackOfTwoSidesSaysItsSide()
        {
            var design = new RackProjectStore().Serialize(RackProject.ForPushBack(DimensionViewScenarios.PushBackCompositeDesign(DimensionDetail.None)));
            var drawing = new I81Drawing();
            var keys = Enumerable.Range(0, 4).Select(section => drawing.Add(I81RenameKit.PushBack, "a", "R", "frontal", section, design, "viejo" + section)).ToList();
            Apply(drawing, "N ", "a");
            Assert.Equal(new[] { "N 1 - frontal entrada-salida A", "N 1 - frontal posterior A", "N 1 - frontal entrada-salida B", "N 1 - frontal posterior B" }, keys.Select(key => drawing.Of(key).BlockName));
        }

        [Fact]
        public void WhatABlockCannotBeCalledIsCleanedAndTheRackKeepsItsWholeName()
        {
            var drawing = new I81Drawing();
            var first = drawing.Add(I81RenameKit.Selective, "a", "Uno", block: "uno");
            var second = drawing.Add(I81RenameKit.Selective, "b", "Dos", block: "dos");
            // «1» and «1» with one more character that a block cannot have clean to the same name: the first row has it.
            var options = I81RenameKit.Options("A/B:") with { Increment = "1" };
            var plan = drawing.Plan(options, "a", "b");
            drawing.Apply(plan);
            Assert.Equal(new[] { "A/B:1", "A/B:2" }, new[] { drawing.EmbedOf(first).Name, drawing.EmbedOf(second).Name });
            Assert.Equal(BlockNaming.SanitizeBlockName("A/B:1"), drawing.Of(first).BlockName);
            Assert.DoesNotContain("/", drawing.Of(second).BlockName);
        }

        [Fact]
        public void AForeignBlockKeepsItsNameAndTheRackChangesAllTheSame()
        {
            var drawing = new I81Drawing();
            var key = drawing.Add(I81RenameKit.Selective, "a", "R", block: "R");
            drawing.AddBlock("n 1");
            var plan = Apply(drawing, "N ", "a");
            Assert.Equal("R", drawing.Of(key).BlockName);
            Assert.Equal("N 1", drawing.EmbedOf(key).Name);
            Assert.Contains(plan.Notices, notice => notice.Contains("«R» conserva"));
            Assert.Contains("n 1", drawing.Blocks);
        }

        [Fact]
        public void TwoRacksSwapTheirNamesAndTheirBlocks()
        {
            var drawing = new I81Drawing();
            var a = drawing.Add(I81RenameKit.Selective, "a", "SEL A", block: "SEL A", texts: new[] { drawing.Label("SEL A", NameHeight) });
            var b = drawing.Add(I81RenameKit.Selective, "b", "SEL B", block: "SEL B", texts: new[] { drawing.Label("SEL B", NameHeight) });
            var plan = drawing.Plan(I81RenameKit.Options("SEL ", "A", numbering: RackNameNumbering.Alphabetic), "b", "a");
            Assert.Empty(plan.Notices);
            drawing.Apply(plan);
            Assert.Equal(("SEL B", "SEL A"), (drawing.Of(a).BlockName, drawing.Of(b).BlockName));
            Assert.Equal(("SEL B", "SEL A"), (drawing.EmbedOf(a).Name, drawing.EmbedOf(b).Name));
            Assert.Equal(("SEL B", "SEL A"), (Texts(drawing, a), Texts(drawing, b)));
            Assert.Equal(4, drawing.Blocks.Count); // with the two spaces, and nothing temporary
        }
    }
}
