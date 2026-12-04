using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using RackCad.Application.Catalogs;
using RackCad.Application.Drawing;
using RackCad.Application.Systems.Selective;
using RackCad.Application.VentanaRackCad;
using RackCad.Domain.Systems.Selective;
using Xunit;

namespace RackCad.Tests
{
    /// <summary>
    /// I-72 A-12, A12-INV-02 (the Owner: «solo puedes incluír la primera medida y la segunda se deduce, pero la que se debería de obtener es
    /// la del larguero»; answered «Elegir el tramo calculado»): the calculated tramo of a «medio frente» is the only one with no written
    /// length; when every tramo has one it is the last, and its stored length does not count — which is how every drawing before A-12 is
    /// read. The frontal, the planta and the BOM give the same largueros whichever tramo is the calculated one.
    /// </summary>
    public class SelectiveCalculatedTramoTests
    {
        private const string PostId = TestCatalogIds.Profiles.Posts.Standard;
        private const string BeamId = TestCatalogIds.Profiles.Beams.SelectiveThreeRivet;

        private static RackCatalog Catalog => JsonRackCatalogProvider.FromBaseDirectory().Load();

        private static SelectiveSegment[] Tramos(params (double length, bool loaded)[] tramos)
            => tramos.Select(t => new SelectiveSegment { Length = t.length, Loaded = t.loaded }).ToArray();

        private static int Index(params double[] lengths)
            => SelectiveMedioFrente.CalculatedIndex(lengths.Select(l => new SelectiveSegment { Length = l }).ToList());

        private static SelectivePalletDesign Design(params (double length, bool loaded)[] segments)
        {
            var design = new SelectivePalletDesign
            {
                PostId = PostId, PostPeralte = 3.0, PalletTolerance = 4.0, VerticalClearance = 6.0, PalletDepth = 48.0
            };
            var bay = new SelectiveBayDesign { FloorBeam = true };
            foreach (var segment in Tramos(segments)) bay.Segments.Add(segment);
            for (var level = 0; level < 2; level++)
            {
                bay.Levels.Add(new SelectiveCell { Pallet = new Tarima { Frente = 40, Alto = 45 }, PalletCount = 2, BeamId = BeamId, BeamPeralte = 4.0 });
            }

            design.Bays.Add(bay);
            return design;
        }

        private static SelectiveRackSystem Resolve(SelectivePalletDesign design) => new SelectiveGeometryResolver().Resolve(design, Catalog);

        // The tramos of a front as the frontal, the planta and the BOM read them.
        private static IReadOnlyList<SelectiveMedioFrente.Tramo> TramosOf(SelectiveRackSystem system, RackCatalog catalog, int front = 0)
        {
            var bay = system.Bays[front];
            var troquelX = SelectiveDepthLayout.MasterGrid(system, catalog).TroquelXs[front];
            var inicioX = SelectivePostGeometry.BeamProfileStartX(catalog, bay, SelectiveRackDefaults.View);
            return SelectiveMedioFrente.Resolve(bay, troquelX, inicioX);
        }

        private static string N(double value) => Math.Round(value, 4).ToString("0.####", CultureInfo.InvariantCulture);

        // Every block of a view: what it is, where, and its length.
        private static string[] Picture(IEnumerable<HeaderBlockInstance> instances)
            => instances.Select(i => i.Role + "|" + i.PieceId + "|" + i.BlockName + "|" + N(i.Insertion.X) + "|" + N(i.Insertion.Y) + "|"
                                     + (i.DynamicParameters != null && i.DynamicParameters.TryGetValue("LONGITUD", out var l) ? N(l) : "-"))
                .OrderBy(s => s, StringComparer.Ordinal).ToArray();

        private static string[] Bom(SelectiveRackSystem system, RackCatalog catalog)
            => SelectiveBomBuilder.Build(system, catalog).Components
                .Select(c => c.Category + "|" + c.ProfileId + "|" + N(c.Length) + "|" + c.Quantity.ToString(CultureInfo.InvariantCulture))
                .OrderBy(s => s, StringComparer.Ordinal).ToArray();

        [Fact]
        public void TheCalculatedTramoIsTheOnlyOneWithNoLengthAndTheLastOneWhenEveryTramoHasOne()
        {
            Assert.Equal(-1, SelectiveMedioFrente.CalculatedIndex(null));
            Assert.Equal(-1, Index());                 // no tramos
            Assert.Equal(-1, Index(30.0));             // one tramo is a whole front
            Assert.Equal(1, Index(30.0, 0.0));         // as every editor wrote it before A-12
            Assert.Equal(1, Index(30.0, 12.0));        // every tramo with a length: the last one, whose length does not count
            Assert.Equal(2, Index(20.0, 25.0, 99.0));
            Assert.Equal(0, Index(0.0, 30.0));         // the first one marked
            Assert.Equal(1, Index(20.0, 0.0, 25.0));   // the one of the middle
            Assert.Equal(1, Index(20.0, -3.0, 25.0));  // a negative length is no length
            Assert.Equal(1, Index(20.0, double.NaN, 25.0));
            Assert.Equal(-1, Index(0.0, 0.0));         // two with no length: it is not known which one is calculated
            Assert.Equal(-1, Index(0.0, 30.0, 0.0));
        }

        // The red condition of A12-INV-02: a design of before A-12 must not change its measures. The expected lengths are written here with
        // the rule of before (every tramo but the last one as written, the last one what is left), not read from the resolver.
        [Fact]
        public void ADrawingOfBeforeKeepsItsMeasures()
        {
            var catalog = Catalog;
            foreach (var written in new[] { new[] { 30.0, 0.0 }, new[] { 30.0, 12.0 }, new[] { 20.0, 25.0, 0.0 }, new[] { 20.0, 25.0, 99.0 } })
            {
                var system = Resolve(Design(written.Select(l => (l, true)).ToArray()));
                var width = system.Bays[0].BeamLength;
                var post = SelectiveSegmentFit.PostOverhead(system, catalog, 0, 0);
                var before = written.Take(written.Length - 1).ToArray();
                var expected = before.Concat(new[] { width - before.Sum() - before.Length * post }).ToArray();

                var tramos = TramosOf(system, catalog);
                Assert.NotNull(tramos);
                Assert.Equal(expected.Select(N), tramos.Select(t => N(t.Length)));
                Assert.Equal(written.Length - 1, tramos.ToList().FindIndex(t => t.Calculated));
                Assert.Single(tramos, t => t.Calculated);
            }

            // The length stored in the last tramo never counted: the same drawing with it and without it.
            var withLength = Resolve(Design((30.0, true), (12.0, false)));
            var without = Resolve(Design((30.0, true), (0.0, false)));
            Assert.Equal(Picture(new SelectiveFrontalBuilder().Build(without, catalog)), Picture(new SelectiveFrontalBuilder().Build(withLength, catalog)));
            Assert.Equal(Bom(without, catalog), Bom(withLength, catalog));
        }

        [Theory]
        [InlineData(0)]
        [InlineData(1)]
        [InlineData(2)]
        public void TheSameSplitGivesTheSameLarguerosWhicheverTramoIsTheCalculatedOne(int calculated)
        {
            var catalog = Catalog;
            var loaded = new[] { true, false, true };
            var reference = Resolve(Design((20.0, loaded[0]), (25.0, loaded[1]), (0.0, loaded[2])));
            var lengths = TramosOf(reference, catalog).Select(t => t.Length).ToArray(); // 20, 25 and what is left
            Assert.Equal(3, lengths.Length);
            Assert.True(lengths[2] > 0.0);

            var system = Resolve(Design(Enumerable.Range(0, 3).Select(k => (k == calculated ? 0.0 : lengths[k], loaded[k])).ToArray()));
            var tramos = TramosOf(system, catalog);
            Assert.NotNull(tramos);
            Assert.Equal(lengths.Select(N), tramos.Select(t => N(t.Length)));
            Assert.Equal(calculated, tramos.ToList().FindIndex(t => t.Calculated));
            Assert.Equal(TramosOf(reference, catalog).Select(t => N(t.StartOffset)), tramos.Select(t => N(t.StartOffset)));

            Assert.Equal(Picture(new SelectiveFrontalBuilder().Build(reference, catalog)), Picture(new SelectiveFrontalBuilder().Build(system, catalog)));
            Assert.Equal(Picture(new SelectivePlantaBuilder().Build(reference, catalog)), Picture(new SelectivePlantaBuilder().Build(system, catalog)));
            Assert.Equal(Bom(reference, catalog), Bom(system, catalog));
        }

        // The case of the Owner: the larguero is in the second tramo, and what is written is its measure (60 in), not the one of the gap.
        [Fact]
        public void WithTheGapCalculatedTheLargueroHasTheMeasureWritten()
        {
            var catalog = Catalog;
            var system = Resolve(Design((0.0, false), (60.0, true)));
            var tramos = TramosOf(system, catalog);
            Assert.True(tramos[0].Calculated);
            Assert.False(tramos[0].Loaded);
            Assert.Equal(60.0, tramos[1].Length, 9);

            var beams = new SelectiveFrontalBuilder().Build(system, catalog).Where(i => i.Role == HeaderBlockRole.Beam).Select(i => i.DynamicParameters["LONGITUD"]).ToArray();
            Assert.Equal(2, beams.Length); // one per level, in the tramo with largueros
            Assert.All(beams, l => Assert.Equal(60.0, l, 9));
        }

        [Fact]
        public void MoreThanOneTramoWithNoLengthIsDrawnAsTheWholeFront()
        {
            var catalog = Catalog;
            var system = Resolve(Design((0.0, true), (0.0, false), (30.0, true)));
            Assert.Null(TramosOf(system, catalog));
            var frontal = new SelectiveFrontalBuilder().Build(system, catalog);
            Assert.Equal(2, frontal.Count(i => i.Role == HeaderBlockRole.Post));
            Assert.All(frontal.Where(i => i.Role == HeaderBlockRole.Beam), i => Assert.Equal(system.Bays[0].BeamLength, i.DynamicParameters["LONGITUD"], 4));
        }

        // ------------------------------------------------------------------ the draft of the RackCad window

        private static SelectiveDraftEditor Draft()
        {
            var draft = SelectiveDraftEditor.CreateNew(Catalog);
            Assert.True(draft.System != null, draft.LastError);
            return draft;
        }

        private static double[] Stored(SelectiveDraftEditor draft) => draft.Front(0, 0).Segments.Select(s => s.Length).ToArray();

        [Fact]
        public void TheDraftWritesTheTramoMarkedWithNoLengthAndKeepsWhatTheLastOneCarried()
        {
            var draft = Draft();
            var width = draft.FrontWidth(0);
            var post = SelectiveSegmentFit.PostOverhead(draft.System, draft.Catalog, 0, 0);

            // The first tramo marked: a length it carries is dropped, because the missing length is what says which one is calculated.
            Assert.Null(draft.SetSegments(0, Tramos((44.0, true), (30.0, false)), calculated: 0).Error);
            Assert.Equal(new[] { 0.0, 30.0 }, Stored(draft));
            Assert.True(draft.Recompose(), draft.LastError);
            var tramos = TramosOf(draft.System, draft.Catalog);
            Assert.True(tramos[0].Calculated);
            Assert.Equal(width - 30.0 - post, tramos[0].Length, 9);
            Assert.Equal(30.0, tramos[1].Length, 9);

            // With no mark the tramos say it: the only one with no length...
            Assert.Null(draft.SetSegments(0, Tramos((0.0, true), (25.0, false))).Error);
            Assert.Equal(new[] { 0.0, 25.0 }, Stored(draft));

            // ...and the last one when every tramo has a length, which is kept as it came (as before A-12).
            Assert.Null(draft.SetSegments(0, Tramos((30.0, true), (12.0, false))).Error);
            Assert.Equal(new[] { 30.0, 12.0 }, Stored(draft));
            Assert.Null(draft.SetSegments(0, Tramos((30.0, true), (12.0, false)), calculated: 1).Error);
            Assert.Equal(new[] { 30.0, 12.0 }, Stored(draft));
        }

        [Fact]
        public void TheDraftRefusesAMarkThatIsNotATramoATramoNotMarkedWithNoLengthAndASplitThatDoesNotFit()
        {
            var draft = Draft();
            var width = draft.FrontWidth(0);

            Assert.Equal("Ese tramo no existe.", draft.SetSegments(0, Tramos((30.0, true), (0.0, false)), calculated: 2).Error);
            Assert.Equal("Ese tramo no existe.", draft.SetSegments(0, Tramos((30.0, true), (0.0, false)), calculated: -1).Error);
            Assert.Equal("El tramo 2 necesita una longitud mayor que 0 (solo el tramo calculado va sin longitud).",
                draft.SetSegments(0, Tramos((0.0, true), (0.0, false), (30.0, true)), calculated: 0).Error);
            // With no mark and two tramos with no length the last one is the calculated one, and the text is the one of before A-12.
            Assert.Equal("El tramo 1 necesita una longitud mayor que 0 (el último se calcula solo).",
                draft.SetSegments(0, Tramos((0.0, true), (0.0, false))).Error);

            // It does not fit with its intermediate post: the refusal names the tramo that is calculated, which is not the last one here.
            var error = draft.SetSegments(0, Tramos((0.0, true), (width - 1.0, false)), calculated: 0).Error;
            Assert.StartsWith("No cabe: los tramos suman ", error, StringComparison.Ordinal);
            Assert.EndsWith(" y no queda resto para el tramo que se calcula.", error, StringComparison.Ordinal);
            Assert.EndsWith(" y no queda resto para el último tramo.", draft.SetSegments(0, Tramos((width - 1.0, true), (0.0, false))).Error, StringComparison.Ordinal);
            Assert.False(draft.Front(0, 0).IsSplit);
        }

        [Fact]
        public void TheFitOfStoredTramosCountsEveryLengthButTheCalculatedOne()
        {
            var draft = Draft();
            SelectiveSegmentFitResult Fit(params (double length, bool loaded)[] tramos)
                => SelectiveSegmentFit.OfSegments(draft.System, draft.Catalog, new[] { 0 }, 0, Tramos(tramos));

            var last = Fit((30.0, true), (0.0, false));
            var legacy = Fit((30.0, true), (12.0, false));
            var first = Fit((0.0, true), (30.0, false));
            Assert.True(last.CalculatedIsLast);
            Assert.True(legacy.CalculatedIsLast);
            Assert.False(first.CalculatedIsLast);
            Assert.Equal(30.0, first.Specified, 9);
            Assert.Equal(last.Remainder, first.Remainder, 9);
            Assert.Equal(last.Remainder, legacy.Remainder, 9);
            Assert.Equal(last, legacy); // the length of the last tramo does not count
            Assert.Equal(new[] { 30.0 }, SelectiveSegmentFit.WrittenLengths(Tramos((0.0, true), (30.0, false))));
            Assert.Equal(new[] { 20.0, 25.0 }, SelectiveSegmentFit.WrittenLengths(Tramos((20.0, true), (0.0, false), (25.0, true))));
        }
    }
}
