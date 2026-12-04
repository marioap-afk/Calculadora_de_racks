using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using RackCad.Application.Bom;
using RackCad.Application.Catalogs;
using RackCad.Application.Drawing;
using RackCad.Application.Systems.Selective;
using RackCad.Domain.RackFrames;
using RackCad.Domain.Systems.Selective;
using Xunit;

namespace RackCad.Tests
{
    /// <summary>
    /// I-72 A-12 — the «medio frente» of a Selectivo, formed or structural (the Owner, decisions §27: «Sí se tiene que corregir, pero hay
    /// varias cosas que corregir incluyendo en el selectivo formado…»): the intermediate post of a structural rack is structural in the
    /// frontal (A12-INV-01); a cabecera no larguero of its fondo reaches is not placed, with its separador and its bota (A12-INV-04,
    /// A12-INV-07); and the intermediate post carries the bota of the general rule (A12-INV-05).
    /// </summary>
    public class SelectiveMedioFrenteA12Tests
    {
        private const string FormedPost = TestCatalogIds.Profiles.Posts.Standard;
        private const string Round = "LARGUERO_ESCALON_TROQUEL_REDONDO"; // it bolts to a CPS post and hooks on a formed one
        private const string Boot = TestCatalogIds.Safety.Boots.H3_16_18;

        private static RackCatalog Catalog => JsonRackCatalogProvider.FromBaseDirectory().Load();

        private static SelectiveBayDesign Bay(params (double length, bool loaded)[] tramos)
        {
            var bay = new SelectiveBayDesign { FloorBeam = true };
            foreach (var (length, loaded) in tramos) bay.Segments.Add(new SelectiveSegment { Length = length, Loaded = loaded });
            for (var level = 0; level < 2; level++)
            {
                bay.Levels.Add(new SelectiveCell { Pallet = new Tarima { Frente = 40.0, Alto = 45.0 }, PalletCount = 2, BeamId = Round, BeamPeralte = 4.0 });
            }

            return bay;
        }

        /// <summary>A rack whose fondo 1 has <paramref name="fondo1"/>; every other fondo has as many whole fronts.</summary>
        private static SelectiveRackSystem Rack(RackCatalog catalog, FrameConstruction construction, int fondos, bool botas, params SelectiveBayDesign[] fondo1)
        {
            var design = new SelectivePalletDesign
            {
                PostId = construction == FrameConstruction.StructuralBolted ? StructuralHeaderFixtures.Post : FormedPost,
                PostPeralte = 3.0, PalletTolerance = 4.0, VerticalClearance = 6.0, PalletDepth = 48.0, DepthCount = fondos,
                HeaderConstruction = construction
            };
            foreach (var bay in fondo1) design.Bays.Add(bay);
            for (var fondo = 1; fondo < fondos; fondo++)
            {
                design.SeparatorLengths.Add(8.0);
                design.ExtraFondoBays.Add(fondo1.Select(_ => Bay()).ToList());
            }

            if (botas)
            {
                design.SafetySelections.Add(new SelectiveSafetySelection { ElementId = Boot, Quantity = 1, Side = SafetySide.Both });
            }

            var system = new SelectiveGeometryResolver().Resolve(design, catalog);
            Assert.Equal(construction, system.HeaderConstruction);
            Assert.Null(SelectiveStructuralBeams.BlockReason(system, catalog));
            return system;
        }

        private static IReadOnlyList<HeaderBlockInstance> Frontal(SelectiveRackSystem system, RackCatalog catalog, int fondo)
            => new SelectiveFrontalBuilder().Build(SelectiveDepthLayout.FondoSystemView(system, fondo), catalog);

        // The tramos of a front of a fondo as the frontal, the planta and the BOM read them; null when the front is whole.
        private static IReadOnlyList<SelectiveMedioFrente.Tramo> TramosOf(SelectiveRackSystem system, RackCatalog catalog, int fondo, int front)
        {
            var bay = SelectiveDepthLayout.BaysOfFondo(system, fondo)[front];
            var troquelX = SelectiveDepthLayout.MasterGrid(system, catalog).TroquelXs[front];
            var inicioX = SelectivePostGeometry.BeamProfileStartX(catalog, bay, SelectiveRackDefaults.View);
            return SelectiveMedioFrente.Resolve(bay, troquelX, inicioX);
        }

        private static string N(double value) => Math.Round(value, 4).ToString("0.####", CultureInfo.InvariantCulture);

        // The post and the plate the frontal draws at a post, relative to it: what they are, their block and their parameters.
        private static string[] PostBlocks(IEnumerable<HeaderBlockInstance> frontal, double x)
            => frontal.Where(i => (i.Role == HeaderBlockRole.Post || i.Role == HeaderBlockRole.BasePlate) && Math.Abs(i.Insertion.X - x) < 3.0)
                .Select(i => i.Role + "|" + i.PieceId + "|" + i.BlockName + "|" + N(i.Insertion.X - x) + "|" + N(i.Insertion.Y) + "|" + i.MirroredX + "|" + i.MirroredY + "|"
                             + string.Join(",", i.DynamicParameters.OrderBy(p => p.Key, StringComparer.Ordinal).Select(p => p.Key + "=" + N(p.Value))))
                .OrderBy(s => s, StringComparer.Ordinal).ToArray();

        // ------------------------------------------------------------------ A12-INV-01: the intermediate post of a structural rack

        [Theory]
        [InlineData(FrameConstruction.StructuralBolted)]
        [InlineData(FrameConstruction.Formed)]
        public void TheIntermediatePostIsDrawnInTheFrontalAsThePostsOfTheFramesOfItsRack(FrameConstruction construction)
        {
            var catalog = Catalog;
            var system = Rack(catalog, construction, 1, false, Bay((30.0, true), (0.0, true)), Bay());
            var frontal = Frontal(system, catalog, 0);
            var postXs = SelectiveDepthLayout.MasterGrid(system, catalog).PostXs;
            var tramos = TramosOf(system, catalog, 0, 0);
            Assert.NotNull(tramos);

            // The post and the plate of the first frame, and the same two at the intermediate post: the frontal says what the planta
            // draws and the BOM counts there, a cabecera of the rack. A structural rack drew the post of a formed one (the review of §27).
            var frame = PostBlocks(frontal, postXs[0]);
            Assert.NotEmpty(frame);
            Assert.Equal(frame, PostBlocks(frontal, postXs[0] + tramos[1].StartOffset));
        }

        // ------------------------------------------------------------------ A12-INV-04: a cabecera no larguero reaches is not placed

        // The case of the image of the Owner (decisions §27): two fronts in a row, the first with its larguero at the start and the
        // second with its larguero at the end. No larguero of that fondo reaches the frame between the two gaps.
        private static SelectiveBayDesign[] TheTwoFrontsOfTheImage() => new[] { Bay((60.0, true), (0.0, false)), Bay((20.0, false), (0.0, true)) };

        private static int BomCount(SelectiveRackSystem system, RackCatalog catalog, string category)
            => SelectiveBomBuilder.Build(system, catalog).Components.Where(c => c.Category == category).Sum(c => c.Quantity);

        private static string[] Bom(SelectiveRackSystem system, RackCatalog catalog)
            => SelectiveBomBuilder.Build(system, catalog).Components
                .Select(c => c.Category + "|" + c.ProfileId + "|" + N(c.Length) + "|" + c.Quantity.ToString(CultureInfo.InvariantCulture))
                .OrderBy(s => s, StringComparer.Ordinal).ToArray();

        private static bool At(double value, double line) => Math.Abs(value - line) < 3.0;

        private static int Count(IEnumerable<HeaderBlockInstance> instances, HeaderBlockRole role, Func<HeaderBlockInstance, bool> where = null)
            => instances.Count(i => i.Role == role && (where == null || where(i)));

        // What stands on a line of posts of a view: the posts, their plates and their botas.
        private static bool StandsOnALine(HeaderBlockInstance instance)
            => instance.Role == HeaderBlockRole.Post || instance.Role == HeaderBlockRole.BasePlate || instance.Role == HeaderBlockRole.Safety;

        private static int[] PostsWithACorte(SelectiveRackSystem system, RackCatalog catalog)
            => new SelectiveLateralBuilder().Cortes(system, catalog).Select(c => c.PostIndex).ToArray();

        [Theory]
        [InlineData(FrameConstruction.Formed)]
        [InlineData(FrameConstruction.StructuralBolted)]
        public void InTheCaseOfTheImageTheCabeceraBetweenTheTwoGapsIsNotPlacedNorItsSeparadorNorItsBota(FrameConstruction construction)
        {
            var catalog = Catalog;
            var whole = Rack(catalog, construction, 2, true, Bay(), Bay());
            var system = Rack(catalog, construction, 2, true, TheTwoFrontsOfTheImage());
            var line = SelectiveDepthLayout.MasterGrid(system, catalog).PostXs[1];
            var secondFondo = SelectiveDepthLayout.Offsets(system)[1] - 4.0; // the middle of the 8 in between the two fondos

            // The BOM counted eight cabeceras: the six of the frames and the two intermediate ones. Now seven. One post line of
            // separadores less, and the BOM counts the botas the planta draws.
            Assert.Equal(6, BomCount(whole, catalog, BomBuilder.Cabecera));
            Assert.Equal(7, BomCount(system, catalog, BomBuilder.Cabecera));
            var separadores = BomCount(whole, catalog, SelectiveBomBuilder.Separador);
            Assert.True(separadores >= 3 && separadores % 3 == 0, "separadores of the whole rack: " + separadores);
            Assert.Equal(separadores - separadores / 3, BomCount(system, catalog, SelectiveBomBuilder.Separador));

            // The frontal of fondo 1 has neither that post nor its plate nor its bota. The frontal of fondo 2 keeps them.
            Assert.NotEmpty(Frontal(whole, catalog, 0).Where(i => StandsOnALine(i) && At(i.Insertion.X, line)));
            Assert.Empty(Frontal(system, catalog, 0).Where(i => StandsOnALine(i) && At(i.Insertion.X, line)));
            Assert.NotEmpty(PostBlocks(Frontal(system, catalog, 1), line));
            Assert.Equal(PostBlocks(Frontal(whole, catalog, 1), line), PostBlocks(Frontal(system, catalog, 1), line));

            // The planta: on that line, no cabecera of fondo 1 and the one of fondo 2 as it was; no separador between the two; and of
            // the two botas of the line, the one of the back, which stands on fondo 2.
            var planta = new SelectivePlantaBuilder().Build(system, catalog);
            var plantaWhole = new SelectivePlantaBuilder().Build(whole, catalog);
            Assert.True(Count(plantaWhole, HeaderBlockRole.Post, i => At(i.Insertion.Y, line) && i.Insertion.X < secondFondo) > 0);
            Assert.Equal(0, Count(planta, HeaderBlockRole.Post, i => At(i.Insertion.Y, line) && i.Insertion.X < secondFondo));
            Assert.True(Count(planta, HeaderBlockRole.Post, i => At(i.Insertion.Y, line) && i.Insertion.X > secondFondo) > 0);
            Assert.Equal(
                Count(plantaWhole, HeaderBlockRole.Post, i => At(i.Insertion.Y, line) && i.Insertion.X > secondFondo),
                Count(planta, HeaderBlockRole.Post, i => At(i.Insertion.Y, line) && i.Insertion.X > secondFondo));
            Assert.True(Count(plantaWhole, HeaderBlockRole.Separator, i => At(i.Insertion.Y, line)) > 0);
            Assert.Equal(0, Count(planta, HeaderBlockRole.Separator, i => At(i.Insertion.Y, line)));
            Assert.Equal(2, Count(plantaWhole, HeaderBlockRole.Safety, i => At(i.Insertion.Y, line)));
            var bota = Assert.Single(planta.Where(i => i.Role == HeaderBlockRole.Safety && At(i.Insertion.Y, line)));
            Assert.True(bota.Insertion.X > secondFondo, "the bota left on the line is the one of the back");
            Assert.Equal(Count(planta, HeaderBlockRole.Safety), BomCount(system, catalog, SelectiveBomBuilder.Safety));

            // The lateral corte of that post is drawn from the cabecera of fondo 2, alone: no other cabecera, no separador, the
            // largueros of fondo 2 only, and the bota of the back, at the back post of that cabecera.
            Assert.Equal(new[] { 0, 1, 2 }, PostsWithACorte(system, catalog));
            var corte = new SelectiveLateralBuilder().Cortes(system, catalog).Single(c => c.PostIndex == 1);
            var corteWhole = new SelectiveLateralBuilder().Cortes(whole, catalog).Single(c => c.PostIndex == 1);
            Assert.True(Count(corteWhole.Largueros, HeaderBlockRole.Post) > 0);
            Assert.Equal(0, Count(corte.Largueros, HeaderBlockRole.Post));
            Assert.True(Count(corteWhole.Largueros, HeaderBlockRole.Separator) > 0);
            Assert.Equal(0, Count(corte.Largueros, HeaderBlockRole.Separator));
            Assert.Equal(Count(corteWhole.Largueros, HeaderBlockRole.Beam) / 2, Count(corte.Largueros, HeaderBlockRole.Beam));
            Assert.Equal(2, Count(corteWhole.Largueros, HeaderBlockRole.Safety));
            var corteBota = Assert.Single(corte.Largueros.Where(i => i.Role == HeaderBlockRole.Safety));
            Assert.True(At(corteBota.Insertion.X, SelectiveDepthLayout.CabeceraDepthOfFondo(system, 1)), "bota of the corte at X = " + N(corteBota.Insertion.X));
        }

        [Theory]
        [InlineData(FrameConstruction.Formed)]
        [InlineData(FrameConstruction.StructuralBolted)]
        public void WithOneFondoThePostBetweenTheTwoGapsHasNoCabeceraNoBotaAndNoCorte(FrameConstruction construction)
        {
            var catalog = Catalog;
            var system = Rack(catalog, construction, 1, true, TheTwoFrontsOfTheImage());
            var postXs = SelectiveDepthLayout.MasterGrid(system, catalog).PostXs;

            // Five cabeceras before (the three of the frames and the two intermediate ones), four now.
            Assert.Equal(4, BomCount(system, catalog, BomBuilder.Cabecera));

            var frontal = Frontal(system, catalog, 0);
            var planta = new SelectivePlantaBuilder().Build(system, catalog);
            Assert.Empty(frontal.Where(i => StandsOnALine(i) && At(i.Insertion.X, postXs[1])));
            Assert.Empty(planta.Where(i => StandsOnALine(i) && At(i.Insertion.Y, postXs[1])));
            foreach (var end in new[] { postXs[0], postXs[2] })
            {
                Assert.NotEmpty(PostBlocks(frontal, end));
                Assert.Equal(2, Count(planta, HeaderBlockRole.Safety, i => At(i.Insertion.Y, end)));
            }

            // With no cabecera on that line there is nothing to cut there.
            Assert.Equal(new[] { 0, 2 }, PostsWithACorte(system, catalog));
        }

        [Fact]
        public void ACabeceraAtAnEndOfTheRackAndAnIntermediateOneBetweenTwoEmptyTramosAreNotPlacedEither()
        {
            var catalog = Catalog;
            var system = Rack(catalog, FrameConstruction.Formed, 1, false,
                Bay((20.0, false), (0.0, true)), Bay((30.0, true), (15.0, false), (0.0, false)));
            var postXs = SelectiveDepthLayout.MasterGrid(system, catalog).PostXs;
            var first = TramosOf(system, catalog, 0, 0);
            var second = TramosOf(system, catalog, 0, 1);
            Assert.NotNull(first);
            Assert.NotNull(second);
            Assert.Equal(3, second.Count);

            // What is left: the frame between the two fronts and the two intermediate posts with a larguero on one side. Not placed: the
            // two ends of the rack, whose only front starts or ends empty, and the intermediate post between the two empty tramos.
            var placed = new[] { postXs[0] + first[1].StartOffset, postXs[1], postXs[1] + second[1].StartOffset };
            var notPlaced = new[] { postXs[0], postXs[1] + second[2].StartOffset, postXs[2] };

            Assert.Equal(3, BomCount(system, catalog, BomBuilder.Cabecera)); // six before
            var frontal = Frontal(system, catalog, 0);
            var planta = new SelectivePlantaBuilder().Build(system, catalog);
            foreach (var x in placed)
            {
                Assert.NotEmpty(PostBlocks(frontal, x));
                Assert.True(Count(planta, HeaderBlockRole.Post, i => At(i.Insertion.Y, x)) > 0, "planta, line " + N(x));
            }

            foreach (var x in notPlaced)
            {
                Assert.Empty(PostBlocks(frontal, x));
                Assert.Equal(0, Count(planta, HeaderBlockRole.Post, i => At(i.Insertion.Y, x)));
            }

            Assert.Equal(new[] { 1 }, PostsWithACorte(system, catalog));
        }

        [Fact]
        public void AWholeFrontAndASplitThatDoesNotFitKeepEveryCabecera()
        {
            var catalog = Catalog;
            var whole = Rack(catalog, FrameConstruction.Formed, 2, true, Bay(), Bay());

            // Two empty tramos that do not fit in the front: it is drawn as a whole front, with its largueros, as before A-12. What counts
            // is the larguero that is drawn, not the mark of the tramo.
            var noFit = Rack(catalog, FrameConstruction.Formed, 2, true, Bay((500.0, false), (0.0, false)), Bay());
            Assert.Null(TramosOf(noFit, catalog, 0, 0));

            Assert.Equal(6, BomCount(whole, catalog, BomBuilder.Cabecera));
            Assert.Equal(Bom(whole, catalog), Bom(noFit, catalog));
            Assert.Equal(new[] { 0, 1, 2 }, PostsWithACorte(whole, catalog));
            Assert.Equal(new[] { 0, 1, 2 }, PostsWithACorte(noFit, catalog));
            foreach (var fondo in new[] { 0, 1 })
            {
                Assert.Equal(Count(Frontal(whole, catalog, fondo), HeaderBlockRole.Post), Count(Frontal(noFit, catalog, fondo), HeaderBlockRole.Post));
            }

            Assert.Equal(
                Count(new SelectivePlantaBuilder().Build(whole, catalog), HeaderBlockRole.Post),
                Count(new SelectivePlantaBuilder().Build(noFit, catalog), HeaderBlockRole.Post));
        }

        // A desviador is bolted to a post. The rule of the cabecera takes it too (decisions §28): one was left drawn, and counted, on
        // the line of a cabecera that is not placed.
        [Theory]
        [InlineData(1, 16)] // twenty before: five post lines, two faces, two levels. The line between the two gaps loses its two faces
        [InlineData(2, 18)] // with two fondos it loses the face of fondo 1; the one of the back stands on the cabecera of fondo 2
        public void ADesviadorIsNotPlacedOnACabeceraThatIsNotPlacedAndTheGridOfTheOthersDoesNotMove(int fondos, int expected)
        {
            var catalog = Catalog;
            var desviador = catalog.SafetyElements.First(e => SelectiveSafetyDefaults.IsType(e.Type, SelectiveSafetyDefaults.DesviadorType)).Id;
            SelectiveRackSystem With(params SelectiveBayDesign[] fondo1)
            {
                var system = Rack(catalog, FrameConstruction.Formed, fondos, false, fondo1);
                system.SafetySelections.Add(new SelectiveSafetySelection { ElementId = desviador, Quantity = 1, Side = SafetySide.Both });
                return system;
            }

            var system = With(TheTwoFrontsOfTheImage());
            var postXs = SelectiveDepthLayout.MasterGrid(system, catalog).PostXs;
            var plan = SelectiveDesviadorPlan.Build(system, catalog);
            var onTheLine = plan.Spots.Where(s => At(s.RunPostX, postXs[1])).ToList();

            Assert.Equal(expected, plan.PhysicalQuantity);
            Assert.Equal(expected, BomCount(system, catalog, SelectiveBomBuilder.Safety));
            Assert.Equal(fondos == 1 ? 0 : 2, onTheLine.Count);
            Assert.All(onTheLine, spot => Assert.Equal(SelectiveDesviadorPlan.AisleFace.Back, spot.Face));

            // The drawing says the same: nothing on that line in the frontal of fondo 1, and in the planta only what the plan places.
            Assert.Empty(Frontal(system, catalog, 0).Where(i => i.Role == HeaderBlockRole.Safety && At(i.Insertion.X, postXs[1])));
            Assert.Equal(expected / 2, Count(new SelectivePlantaBuilder().Build(system, catalog), HeaderBlockRole.Safety)); // the levels collapse

            // The column of that line keeps its place in the grid, so the cells of the other posts — and what a drawing of before
            // switched off in them — are the same posts: the last post line is still the fifth column.
            Assert.Equal(5, plan.LevelCounts.Count);
            Assert.All(plan.Spots.Where(s => At(s.RunPostX, postXs[2])), spot => Assert.Equal(4, spot.PostIndex));
        }

        // ------------------------------------------------------------------ A12-INV-07: one place decides it

        [Fact]
        public void ThePresenceSaysWhichCabecerasOfTheImageArePlaced()
        {
            var catalog = Catalog;
            var system = Rack(catalog, FrameConstruction.Formed, 2, false, TheTwoFrontsOfTheImage());
            var presence = SelectiveCabeceraPresence.Of(system, catalog);

            // Fondo 1: the two ends and the two intermediate posts, not the frame between the two gaps. Fondo 2, whole: its three.
            Assert.Equal(new[] { true, false, true }, new[] { presence.Frame(0, 0), presence.Frame(0, 1), presence.Frame(0, 2) });
            Assert.Equal(new[] { true, true, true }, new[] { presence.Frame(1, 0), presence.Frame(1, 1), presence.Frame(1, 2) });
            Assert.True(presence.Intermediate(0, 0, 1));
            Assert.True(presence.Intermediate(0, 1, 1));
            Assert.Equal(1, presence.NotPlaced);
            Assert.Equal(0, SelectiveCabeceraPresence.Of(Rack(catalog, FrameConstruction.Formed, 2, false, Bay(), Bay()), catalog).NotPlaced);

            // A whole front has no intermediate cabecera, and nothing is placed where the rack has no post or no fondo.
            Assert.Null(presence.Tramos(1, 0));
            Assert.False(presence.Intermediate(1, 0, 1));
            Assert.False(presence.Intermediate(0, 0, 0));
            Assert.False(presence.Intermediate(0, 0, 2));
            Assert.False(presence.Frame(0, 3));
            Assert.False(presence.Frame(2, 0));
            Assert.False(presence.Frame(0, -1));

            // The frontal of a fondo asks for that fondo alone, and gets the same answer.
            var face = SelectiveCabeceraPresence.OfFace(
                SelectiveDepthLayout.BaysOfFondo(system, 0), catalog, SelectiveDepthLayout.MasterGrid(system, catalog).TroquelXs);
            Assert.Equal(new[] { true, false, true }, new[] { face.Frame(0, 0), face.Frame(0, 1), face.Frame(0, 2) });
        }

        [Fact]
        public void WhichCabecerasArePlacedIsDecidedInOnePlaceAndTheOutputsAskIt()
        {
            var selective = Path.Combine(RepositoryRoot(), "src", "RackCad.Application", "Systems", "Selective");

            // The frontal, the planta, the lateral, the BOM and the separadores between fondos ask the one authority.
            foreach (var consumer in new[]
                     {
                         "SelectiveFrontalBuilder.cs", "SelectivePlantaBuilder.cs", "SelectiveLateralBuilder.cs", "SelectiveBomBuilder.cs",
                         "SelectiveSeparadorPlan.cs"
                     })
            {
                Assert.Contains("SelectiveCabeceraPresence", File.ReadAllText(Path.Combine(selective, consumer)));
            }

            // The separadores cannot be asked for without it: there is no way left to stack one on a cabecera that is not placed.
            var gaps = typeof(SelectiveSeparadorPlan).GetMethods().Where(method => method.Name == nameof(SelectiveSeparadorPlan.GapsAt)).ToList();
            Assert.NotEmpty(gaps);
            Assert.All(gaps, method => Assert.Contains(method.GetParameters(), p => p.ParameterType == typeof(SelectiveCabeceraPresence)));
            Assert.Throws<ArgumentNullException>(() => SelectiveSeparadorPlan.GapsAt(new SelectiveRackSystem(), 0, null));

            // And the rule itself — a larguero reaches a frame from the tramo next to it — is written in that file only: no other
            // file of the system reads the first or the last tramo of a front to decide anything.
            var rule = new Regex(@"\[\s*(0|\w+\.Count\s*-\s*1)\s*\]\.Loaded|\[\w+\s*-\s*1\]\.Loaded");
            var readers = Directory.EnumerateFiles(selective, "*.cs")
                .Where(file => rule.IsMatch(File.ReadAllText(file)))
                .Select(Path.GetFileName)
                .ToArray();
            Assert.Equal(new[] { "SelectiveCabeceraPresence.cs" }, readers);
        }

        private static string RepositoryRoot()
        {
            var directory = new DirectoryInfo(AppContext.BaseDirectory);
            while (directory != null && !File.Exists(Path.Combine(directory.FullName, "RackCad.sln")))
            {
                directory = directory.Parent;
            }

            Assert.NotNull(directory);
            return directory.FullName;
        }
    }
}
