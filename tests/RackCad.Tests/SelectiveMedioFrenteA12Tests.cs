using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using RackCad.Application.Bom;
using RackCad.Application.Catalogs;
using RackCad.Application.Drawing;
using RackCad.Application.Persistence;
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

        // ------------------------------------------------------------------ H-7 (decisions §30): the botas of a line in the frontal of ANOTHER fondo

        // The botas a view draws on a line of posts, by how each faces: false is the near one, which stands on the cabecera of the first
        // fondo of the line; true the far one, on the last. The frontal draws the two at the post; the planta, at the two ends of the line.
        private static bool[] Faces(IEnumerable<HeaderBlockInstance> botas) => botas.Select(b => b.MirroredX).OrderBy(m => m).ToArray();

        private static bool[] FrontalFaces(IEnumerable<HeaderBlockInstance> frontal, double x)
            => Faces(frontal.Where(i => i.Role == HeaderBlockRole.Safety && At(i.Insertion.X, x)));

        private static string Said(IEnumerable<bool> faces) => "[" + string.Join(",", faces.Select(f => f ? "far" : "near")) + "]";

        [Theory]
        [InlineData(FrameConstruction.Formed)]
        [InlineData(FrameConstruction.StructuralBolted)]
        public void InTheCaseOfTheImageTheFrontalOfTheOtherFondoDoesNotDrawTheBotaOfTheCabeceraThatIsNotPlaced(FrameConstruction construction)
        {
            var catalog = Catalog;
            var whole = Rack(catalog, construction, 2, true, Bay(), Bay());
            var system = Rack(catalog, construction, 2, true, TheTwoFrontsOfTheImage());
            var postXs = SelectiveDepthLayout.MasterGrid(system, catalog).PostXs;
            var frontal2 = Frontal(system, catalog, 1);

            // The smoke of evidence §51: the frontal of fondo 2 drew at the central post the two botas of the line, one over the other.
            // The near one stands on the cabecera of fondo 1, which is not placed; the planta, the corte and the BOM had one bota there.
            Assert.Equal(new[] { false, true }, FrontalFaces(Frontal(whole, catalog, 1), postXs[1]));
            Assert.NotEmpty(PostBlocks(frontal2, postXs[1]));
            Assert.Equal(new[] { true }, FrontalFaces(frontal2, postXs[1]));

            // The two ends of the rack keep their two: there the cabecera of fondo 1 is placed.
            Assert.Equal(new[] { false, true }, FrontalFaces(frontal2, postXs[0]));
            Assert.Equal(new[] { false, true }, FrontalFaces(frontal2, postXs[2]));
            Assert.Equal(new[] { false, true }, FrontalFaces(Frontal(system, catalog, 0), postXs[0]));
            Assert.Equal(new[] { false, true }, FrontalFaces(Frontal(system, catalog, 0), postXs[2]));
        }

        [Fact]
        public void TheFrontalOfEveryFondoDrawsAtAFramePostTheBotasThePlantaDrawsOnThatLine()
        {
            var catalog = Catalog;
            SelectiveBayDesign[] Whole(int fronts = 2) => Enumerable.Range(0, fronts).Select(_ => Bay()).ToArray();
            var racks = new (string Name, SafetySide Botas, SelectiveBayDesign[][] Fondos)[]
            {
                ("no medio frente", SafetySide.Both, new[] { Whole(), Whole() }),
                ("the image in fondo 1 of two", SafetySide.Both, new[] { TheTwoFrontsOfTheImage(), Whole() }),
                ("the image in fondo 2 of two", SafetySide.Both, new[] { Whole(), TheTwoFrontsOfTheImage() }),
                ("the image in fondo 1 of three", SafetySide.Both, new[] { TheTwoFrontsOfTheImage(), Whole(), Whole() }),
                ("the image in the fondo between two others", SafetySide.Both, new[] { Whole(), TheTwoFrontsOfTheImage(), Whole() }),
                ("the image in the two end fondos of three", SafetySide.Both, new[] { TheTwoFrontsOfTheImage(), Whole(), TheTwoFrontsOfTheImage() }),
                ("the image in fondo 1, botas at the entrance only", SafetySide.Left, new[] { TheTwoFrontsOfTheImage(), Whole() }),
                ("the image in fondo 2, botas at the back only", SafetySide.Right, new[] { Whole(), TheTwoFrontsOfTheImage() }),
                ("a fondo shorter than the other", SafetySide.Both, new[] { Whole(3), Whole(2) }),
            };

            foreach (var (name, botas, fondos) in racks)
            {
                var system = RackOf(catalog, FrameConstruction.Formed, botas, fondos);
                var postXs = SelectiveDepthLayout.MasterGrid(system, catalog).PostXs;
                var planta = new SelectivePlantaBuilder().Build(system, catalog);
                var presence = SelectiveCabeceraPresence.Of(system, catalog);

                for (var fondo = 0; fondo < fondos.Length; fondo++)
                {
                    var frontal = Frontal(system, catalog, fondo);
                    for (var post = 0; post < postXs.Count; post++)
                    {
                        var where = name + ", frontal of fondo " + (fondo + 1) + ", post " + (post + 1);
                        var line = postXs[post];
                        if (!presence.Frame(fondo, post))
                        {
                            // The cabecera of this fondo is not placed there: this frontal has no post, no plate and no bota.
                            Assert.False(frontal.Any(i => StandsOnALine(i) && At(i.Insertion.X, line)), where + ": something stands there");
                            continue;
                        }

                        // A bota stands on a cabecera: the frontal shows the ones of its line that exist, no other.
                        var onTheLine = Faces(planta.Where(i => i.Role == HeaderBlockRole.Safety && At(i.Insertion.Y, line)));
                        var drawn = FrontalFaces(frontal, line);
                        Assert.True(PostBlocks(frontal, line).Length > 0, where + ": the post is not drawn");
                        Assert.True(onTheLine.SequenceEqual(drawn), where + ": the planta has " + Said(onTheLine) + " and the frontal draws " + Said(drawn));
                    }
                }

                Assert.Equal(Count(planta, HeaderBlockRole.Safety), BomCount(system, catalog, SelectiveBomBuilder.Safety));
            }
        }

        [Fact]
        public void TheLineOfAPostEndsInItsFirstAndItsLastFondoAndThePresenceSaysWhichOfTheTwoCabecerasArePlaced()
        {
            var catalog = Catalog;
            SelectiveBayDesign[] Whole(int fronts = 2) => Enumerable.Range(0, fronts).Select(_ => Bay()).ToArray();
            (bool, bool)[] Ends(params SelectiveBayDesign[][] fondos)
            {
                var system = RackOf(catalog, FrameConstruction.Formed, null, fondos);
                var presence = SelectiveCabeceraPresence.Of(system, catalog);
                return Enumerable.Range(0, SelectiveDepthLayout.MasterGrid(system, catalog).PostXs.Count).Select(post => presence.LineEnds(post)).ToArray();
            }

            var both = (true, true);
            Assert.Equal(new[] { both, both, both }, Ends(Whole(), Whole()));
            Assert.Equal(new[] { both, (false, true), both }, Ends(TheTwoFrontsOfTheImage(), Whole()));
            Assert.Equal(new[] { both, (true, false), both }, Ends(Whole(), TheTwoFrontsOfTheImage()));
            Assert.Equal(new[] { both, (false, true), both }, Ends(TheTwoFrontsOfTheImage(), Whole(), Whole()));
            Assert.Equal(new[] { both, both, both }, Ends(Whole(), TheTwoFrontsOfTheImage(), Whole())); // the fondo between two others ends no line
            Assert.Equal(new[] { both, (false, false), both }, Ends(TheTwoFrontsOfTheImage(), Whole(), TheTwoFrontsOfTheImage()));
            Assert.Equal(new[] { both, (false, false), both }, Ends(TheTwoFrontsOfTheImage())); // one fondo: the two ends are its own cabecera
            Assert.Equal(new[] { both, both, both, both }, Ends(Whole(3), Whole(2))); // the last post is of fondo 1 alone: its line ends there

            // Where the rack has no post, no cabecera is placed.
            var presenceOfTwo = SelectiveCabeceraPresence.Of(RackOf(catalog, FrameConstruction.Formed, null, Whole(), Whole()), catalog);
            Assert.Equal((false, false), presenceOfTwo.LineEnds(3));
            Assert.Equal((false, false), presenceOfTwo.LineEnds(-1));
        }

        [Fact]
        public void TheViewOfAFondoSaysWhichRackItShowsAndAViewOfAViewKeepsIt()
        {
            var catalog = Catalog;
            var system = Rack(catalog, FrameConstruction.Formed, 2, true, TheTwoFrontsOfTheImage());
            var postXs = SelectiveDepthLayout.MasterGrid(system, catalog).PostXs;

            // The rack is not a view. Each view says its rack and its fondo; that is derived, and the rack is left as it was.
            Assert.Null(system.ViewOf);
            Assert.Equal(0, system.ViewFondo);
            var view = SelectiveDepthLayout.FondoSystemView(system, 1);
            Assert.Same(system, view.ViewOf);
            Assert.Equal(1, view.ViewFondo);
            Assert.Same(system, SelectiveDepthLayout.FondoSystemView(system, 0).ViewOf);
            Assert.Equal(0, SelectiveDepthLayout.FondoSystemView(system, 0).ViewFondo);
            Assert.Null(system.ViewOf);

            // A view of a view —what the plans of the desviador and of the parrilla take from the frontal— is still that fondo of that
            // rack, and its frontal draws the same botas.
            var again = SelectiveDepthLayout.FondoSystemView(view, 0);
            Assert.Same(system, again.ViewOf);
            Assert.Equal(1, again.ViewFondo);
            Assert.Equal(new[] { true }, FrontalFaces(new SelectiveFrontalBuilder().Build(again, catalog), postXs[1]));
            Assert.Equal(new[] { false, true }, FrontalFaces(new SelectiveFrontalBuilder().Build(again, catalog), postXs[0]));

            // A rack given whole to the frontal —it draws its fondo 1— asks itself: the far bota of the central post stands on the
            // cabecera of fondo 2, which here is the one that is not placed.
            var other = RackOf(catalog, FrameConstruction.Formed, SafetySide.Both, new[] { Bay(), Bay() }, TheTwoFrontsOfTheImage());
            var otherXs = SelectiveDepthLayout.MasterGrid(other, catalog).PostXs;
            var whole = new SelectiveFrontalBuilder().Build(other, catalog);
            Assert.Equal(new[] { false }, FrontalFaces(whole, otherXs[1]));
            Assert.Equal(new[] { false, true }, FrontalFaces(whole, otherXs[0]));
        }

        // ------------------------------------------------------------------ R-2 (decisions §32): the desviadores of a line in the frontal of ANOTHER fondo

        private static string DesviadorOf(RackCatalog catalog)
            => catalog.SafetyElements.First(e => SelectiveSafetyDefaults.IsType(e.Type, SelectiveSafetyDefaults.DesviadorType)).Id;

        /// <summary>A formed rack with the fronts given for EACH fondo and desviadores on those faces, with those cells of the grid off.</summary>
        private static SelectiveRackSystem WithDesviadores(RackCatalog catalog, SafetySide faces, SelectiveBayDesign[][] fondos, params (int Column, int Level)[] off)
        {
            var selection = new SelectiveSafetySelection { ElementId = DesviadorOf(catalog), Quantity = 1, Side = faces };
            foreach (var (column, level) in off) selection.DesviadorOffCells.Add(new SelectiveGridCell { Frente = column, Level = level });
            return Resolve(DesignOf(FrameConstruction.Formed, selection, fondos), catalog);
        }

        // The heights of the desviadores a frontal draws on a line of posts (the two faces of a line fall on the same place there)…
        private static string[] DesviadoresDrawn(IEnumerable<HeaderBlockInstance> frontal, string desviador, double line)
            => frontal.Where(i => i.Role == HeaderBlockRole.Safety && i.PieceId == desviador && At(i.Insertion.X, line))
                .Select(i => N(i.Insertion.Y)).OrderBy(s => s, StringComparer.Ordinal).ToArray();

        // …and the heights at which the plan of the rack places one there: what the planta, the corte, the table by post and the BOM read.
        private static string[] DesviadoresPlaced(SelectiveDesviadorPlan.Result plan, double line)
            => plan.Spots.Where(s => s.Enabled && At(s.RunPostX, line)).Select(s => N(s.Y)).Distinct().OrderBy(s => s, StringComparer.Ordinal).ToArray();

        // Every line of posts of the rack: the frames of the master run and the intermediate posts of every fondo, placed or not.
        private static double[] LinesOf(SelectiveRackSystem system, RackCatalog catalog)
        {
            var postXs = SelectiveDepthLayout.MasterGrid(system, catalog).PostXs;
            var presence = SelectiveCabeceraPresence.Of(system, catalog);
            var lines = new List<double>(postXs);
            for (var fondo = 0; fondo < SelectiveDepthLayout.Count(system); fondo++)
            {
                for (var front = 0; front < SelectiveDepthLayout.BaysOfFondo(system, fondo).Count; front++)
                {
                    var tramos = presence.Tramos(fondo, front);
                    for (var t = 1; tramos != null && t < tramos.Count; t++)
                    {
                        var line = postXs[front] + tramos[t].StartOffset;
                        if (!lines.Any(x => At(x, line))) lines.Add(line);
                    }
                }
            }

            return lines.OrderBy(x => x).ToArray();
        }

        [Fact]
        public void InTheCaseOfTheImageTheFrontalOfTheOtherFondoDoesNotDrawTheDesviadoresOfTheCabeceraThatIsNotPlaced()
        {
            var catalog = Catalog;
            var desviador = DesviadorOf(catalog);
            SelectiveBayDesign[] Whole() => new[] { Bay(), Bay() };

            // Desviadores at the entrance only: they are bolted to the front post of the cabeceras of fondo 1. The one between the two
            // gaps is not placed, so that line has none: the plan, the planta and the BOM said so, and the frontal of fondo 2 drew them.
            var system = WithDesviadores(catalog, SafetySide.Left, new[] { TheTwoFrontsOfTheImage(), Whole() });
            var postXs = SelectiveDepthLayout.MasterGrid(system, catalog).PostXs;
            var plan = SelectiveDesviadorPlan.Build(system, catalog);
            var frontal2 = Frontal(system, catalog, 1);
            Assert.Empty(DesviadoresPlaced(plan, postXs[1]));
            Assert.NotEmpty(PostBlocks(frontal2, postXs[1]));
            Assert.Empty(DesviadoresDrawn(frontal2, desviador, postXs[1]));

            // At the two ends of the rack the cabecera of fondo 1 is placed: the frontal of fondo 2 keeps showing the ones of the line.
            Assert.NotEmpty(DesviadoresPlaced(plan, postXs[0]));
            Assert.Equal(DesviadoresPlaced(plan, postXs[0]), DesviadoresDrawn(frontal2, desviador, postXs[0]));
            Assert.Equal(DesviadoresPlaced(plan, postXs[2]), DesviadoresDrawn(frontal2, desviador, postXs[2]));

            // From the other side: desviadores at the back only, and the image in fondo 2. The frontal of fondo 1 drew them.
            var mirrored = WithDesviadores(catalog, SafetySide.Right, new[] { Whole(), TheTwoFrontsOfTheImage() });
            var mirroredXs = SelectiveDepthLayout.MasterGrid(mirrored, catalog).PostXs;
            var frontal1 = Frontal(mirrored, catalog, 0);
            Assert.Empty(DesviadoresPlaced(SelectiveDesviadorPlan.Build(mirrored, catalog), mirroredXs[1]));
            Assert.NotEmpty(PostBlocks(frontal1, mirroredXs[1]));
            Assert.Empty(DesviadoresDrawn(frontal1, desviador, mirroredXs[1]));
            Assert.NotEmpty(DesviadoresDrawn(frontal1, desviador, mirroredXs[0]));
        }

        [Fact]
        public void ADesviadorSwitchedOffIsOffAtTheSamePostInThePlanOfTheRackAndInTheFrontalOfEveryFondo()
        {
            var catalog = Catalog;
            var desviador = DesviadorOf(catalog);

            // The rack has five lines of posts —the three frames and the two intermediate posts of fondo 1—; fondo 2 has three. The cell
            // that is off is the first level of the THIRD line of the rack, the frame between the two gaps. Counted in the three columns
            // of fondo 2, the third was the last post of the rack: the frontal of fondo 2 switched that one off.
            var system = WithDesviadores(catalog, SafetySide.Both, new[] { TheTwoFrontsOfTheImage(), new[] { Bay(), Bay() } }, (2, 0));
            var postXs = SelectiveDepthLayout.MasterGrid(system, catalog).PostXs;
            var plan = SelectiveDesviadorPlan.Build(system, catalog);
            Assert.Equal(5, plan.LevelCounts.Count);
            Assert.Single(DesviadoresPlaced(plan, postXs[1]));
            Assert.Equal(2, DesviadoresPlaced(plan, postXs[2]).Length);

            var frontal2 = Frontal(system, catalog, 1);
            Assert.Equal(DesviadoresPlaced(plan, postXs[1]), DesviadoresDrawn(frontal2, desviador, postXs[1]));
            Assert.Equal(DesviadoresPlaced(plan, postXs[2]), DesviadoresDrawn(frontal2, desviador, postXs[2]));
            Assert.Equal(DesviadoresPlaced(plan, postXs[2]), DesviadoresDrawn(Frontal(system, catalog, 0), desviador, postXs[2]));
        }

        [Fact]
        public void TheFrontalOfEveryFondoDrawsOnTheLinesOfItsPostsTheDesviadoresThePlanOfTheRackPlacesThere()
        {
            var catalog = Catalog;
            var desviador = DesviadorOf(catalog);
            SelectiveBayDesign[] Whole(int fronts = 2) => Enumerable.Range(0, fronts).Select(_ => Bay()).ToArray();
            var none = Array.Empty<(int, int)>();
            var racks = new (string Name, SafetySide Faces, SelectiveBayDesign[][] Fondos, (int, int)[] Off)[]
            {
                ("no medio frente", SafetySide.Both, new[] { Whole(), Whole() }, none),
                ("no medio frente, a cell off", SafetySide.Left, new[] { Whole(), Whole() }, new[] { (1, 1) }),
                ("the image in fondo 1 of two, desviadores at the entrance", SafetySide.Left, new[] { TheTwoFrontsOfTheImage(), Whole() }, none),
                ("the image in fondo 1 of two, at the two faces", SafetySide.Both, new[] { TheTwoFrontsOfTheImage(), Whole() }, none),
                ("the image in fondo 1 of two, at the back", SafetySide.Right, new[] { TheTwoFrontsOfTheImage(), Whole() }, none),
                ("the image in fondo 2 of two, at the back", SafetySide.Right, new[] { Whole(), TheTwoFrontsOfTheImage() }, none),
                ("the image in fondo 2 of two, at the two faces", SafetySide.Both, new[] { Whole(), TheTwoFrontsOfTheImage() }, none),
                ("the image in fondo 1 of three", SafetySide.Both, new[] { TheTwoFrontsOfTheImage(), Whole(), Whole() }, none),
                ("the image in the fondo between two others", SafetySide.Both, new[] { Whole(), TheTwoFrontsOfTheImage(), Whole() }, none),
                ("the image in the two end fondos of three", SafetySide.Both, new[] { TheTwoFrontsOfTheImage(), Whole(), TheTwoFrontsOfTheImage() }, none),
                ("a fondo shorter than the other", SafetySide.Both, new[] { Whole(3), Whole(2) }, none),
                ("the image in fondo 1, off at the frame between the gaps", SafetySide.Both, new[] { TheTwoFrontsOfTheImage(), Whole() }, new[] { (2, 0) }),
                ("the image in fondo 1, off at an intermediate post and at the last one", SafetySide.Both, new[] { TheTwoFrontsOfTheImage(), Whole() }, new[] { (1, 0), (4, 1) }),
            };

            foreach (var (name, faces, fondos, off) in racks)
            {
                var system = WithDesviadores(catalog, faces, fondos, off);
                var plan = SelectiveDesviadorPlan.Build(system, catalog);
                var lines = LinesOf(system, catalog);
                Assert.True(plan.PhysicalQuantity > 0, name + ": no desviador at all");

                for (var fondo = 0; fondo < fondos.Length; fondo++)
                {
                    var frontal = Frontal(system, catalog, fondo);
                    foreach (var line in lines)
                    {
                        // Every fondo of these racks has the same levels, so a desviador of the line is at the same height whatever the
                        // fondo it is bolted to: the frontal shows, where it draws a post, the ones the plan places on that line.
                        var where = name + ", frontal of fondo " + (fondo + 1) + ", line at " + N(line);
                        var placed = PostBlocks(frontal, line).Length > 0 ? DesviadoresPlaced(plan, line) : Array.Empty<string>();
                        var drawn = DesviadoresDrawn(frontal, desviador, line);
                        Assert.True(placed.SequenceEqual(drawn),
                            where + ": the plan places [" + string.Join(",", placed) + "] and the frontal draws [" + string.Join(",", drawn) + "]");
                    }
                }

                // The planta and the BOM read that plan: a line has desviadores in the planta when the plan places one there.
                var planta = new SelectivePlantaBuilder().Build(system, catalog).Where(i => i.Role == HeaderBlockRole.Safety && i.PieceId == desviador).ToList();
                foreach (var line in lines)
                {
                    Assert.True(DesviadoresPlaced(plan, line).Length > 0 == planta.Any(i => At(i.Insertion.Y, line)), name + ", planta, line at " + N(line));
                }

                Assert.Equal(plan.PhysicalQuantity, SelectiveBomBuilder.Build(system, catalog).Components.Where(c => c.ProfileId == desviador).Sum(c => c.Quantity));
            }
        }

        [Fact]
        public void WithOtherLevelsInEachFondoTheFrontalOfAFondoKeepsItsDesviadoresAtTheHeightsOfItsOwnLevels()
        {
            var catalog = Catalog;
            var desviador = DesviadorOf(catalog);
            SelectiveBayDesign Tall()
            {
                var bay = Bay();
                bay.Levels.Add(new SelectiveCell { Pallet = new Tarima { Frente = 40.0, Alto = 45.0 }, PalletCount = 2, BeamId = Round, BeamPeralte = 4.0 });
                return bay;
            }

            // Fondo 1 has two levels and fondo 2 three. What this round does NOT decide (decisions §32): each frontal goes on drawing
            // the desviadores of the lines of its posts at the heights of ITS levels, as before, whatever the fondo they are bolted to.
            var system = WithDesviadores(catalog, SafetySide.Both, new[] { new[] { Bay(), Bay() }, new[] { Tall(), Tall() } });
            var alone1 = WithDesviadores(catalog, SafetySide.Both, new[] { new[] { Bay(), Bay() } });
            var alone2 = WithDesviadores(catalog, SafetySide.Both, new[] { new[] { Tall(), Tall() } });
            foreach (var line in SelectiveDepthLayout.MasterGrid(system, catalog).PostXs)
            {
                var own1 = DesviadoresDrawn(Frontal(alone1, catalog, 0), desviador, line);
                var own2 = DesviadoresDrawn(Frontal(alone2, catalog, 0), desviador, line);
                Assert.Equal(2, own1.Length);
                Assert.Equal(3, own2.Length);
                Assert.Equal(own1, DesviadoresDrawn(Frontal(system, catalog, 0), desviador, line));
                Assert.Equal(own2, DesviadoresDrawn(Frontal(system, catalog, 1), desviador, line));
            }
        }

        // ------------------------------------------------------------------ R-7 (decisions §32): the faces the table by post says

        [Fact]
        public void TheTableByPostSaysOfAFramePostTheFacesOfTheBotasThatArePlacedOnItsLine()
        {
            var catalog = Catalog;
            SelectiveBayDesign[] Whole() => new[] { Bay(), Bay() };
            SelectivePostSafetyRow Central(SelectiveRackSystem rack) => SelectivePostSafetySummary.Build(rack, catalog).Single(r => !r.IsIntermediate && r.PostIndex == 1);

            // The case of the image: the cabecera of fondo 1 between the two gaps is not placed, so of the two botas asked for that line
            // the one of the back is left. The table counted one bota there and said «Izquierda y Derecha».
            var central = Central(RackOf(catalog, FrameConstruction.Formed, SafetySide.Both, TheTwoFrontsOfTheImage(), Whole()));
            Assert.Equal(1, central.Boots);
            Assert.False(central.BootNear);
            Assert.True(central.BootFar);
            Assert.Equal(RackCad.Application.VentanaRackCad.SelectiveSafetyView.Right, RackCad.Application.VentanaRackCad.SelectiveSafetyView.BootSide(central));

            // From the other side: the image in fondo 2 leaves the bota of the entrance.
            central = Central(RackOf(catalog, FrameConstruction.Formed, SafetySide.Both, Whole(), TheTwoFrontsOfTheImage()));
            Assert.Equal(1, central.Boots);
            Assert.True(central.BootNear);
            Assert.False(central.BootFar);
            Assert.Equal(RackCad.Application.VentanaRackCad.SelectiveSafetyView.Left, RackCad.Application.VentanaRackCad.SelectiveSafetyView.BootSide(central));

            // Where the two cabeceras of the ends of the line are placed, the two faces, as always.
            central = Central(RackOf(catalog, FrameConstruction.Formed, SafetySide.Both, Whole(), Whole()));
            Assert.Equal(2, central.Boots);
            Assert.True(central.BootNear && central.BootFar);
        }

        [Fact]
        public void TheTableByPostSaysOfEveryFramePostTheFacesOfTheBotasThePlantaDrawsOnItsLine()
        {
            var catalog = Catalog;
            SelectiveBayDesign[] Whole(int fronts = 2) => Enumerable.Range(0, fronts).Select(_ => Bay()).ToArray();
            var racks = new (string Name, SafetySide Botas, SelectiveBayDesign[][] Fondos)[]
            {
                ("no medio frente", SafetySide.Both, new[] { Whole(), Whole() }),
                ("one fondo with the image", SafetySide.Both, new[] { TheTwoFrontsOfTheImage() }),
                ("the image in fondo 1 of two", SafetySide.Both, new[] { TheTwoFrontsOfTheImage(), Whole() }),
                ("the image in fondo 2 of two", SafetySide.Both, new[] { Whole(), TheTwoFrontsOfTheImage() }),
                ("the image in fondo 1 of three", SafetySide.Both, new[] { TheTwoFrontsOfTheImage(), Whole(), Whole() }),
                ("the image in the fondo between two others", SafetySide.Both, new[] { Whole(), TheTwoFrontsOfTheImage(), Whole() }),
                ("the image in the two end fondos of three", SafetySide.Both, new[] { TheTwoFrontsOfTheImage(), Whole(), TheTwoFrontsOfTheImage() }),
                ("the image in fondo 1, botas at the entrance only", SafetySide.Left, new[] { TheTwoFrontsOfTheImage(), Whole() }),
                ("the image in fondo 2, botas at the back only", SafetySide.Right, new[] { Whole(), TheTwoFrontsOfTheImage() }),
                ("a fondo shorter than the other", SafetySide.Both, new[] { Whole(3), Whole(2) }),
            };

            foreach (var (name, botas, fondos) in racks)
            {
                var system = RackOf(catalog, FrameConstruction.Formed, botas, fondos);
                var postXs = SelectiveDepthLayout.MasterGrid(system, catalog).PostXs;
                var planta = new SelectivePlantaBuilder().Build(system, catalog);
                var rows = SelectivePostSafetySummary.Build(system, catalog).Where(r => !r.IsIntermediate).ToList();
                Assert.Equal(postXs.Count, rows.Count);

                foreach (var row in rows)
                {
                    // The near bota is the one that is not mirrored, on the first fondo of the line; the far one, mirrored, on the last.
                    var onTheLine = Faces(planta.Where(i => i.Role == HeaderBlockRole.Safety && At(i.Insertion.Y, postXs[row.PostIndex])));
                    var where = name + ", post " + (row.PostIndex + 1) + ": the planta has " + Said(onTheLine);
                    Assert.True(onTheLine.Length == row.Boots, where + " and the table counts " + row.Boots);
                    Assert.True(onTheLine.Contains(false) == row.BootNear, where + " and the table says near = " + row.BootNear);
                    Assert.True(onTheLine.Contains(true) == row.BootFar, where + " and the table says far = " + row.BootFar);
                }
            }
        }

        // ------------------------------------------------------------------ A12-INV-05: the bota of the intermediate post

        private static SelectiveSafetySelection Botas(SafetySide general) => new SelectiveSafetySelection { ElementId = Boot, Quantity = 1, Side = general };

        /// <summary>A rack with the fronts given for EACH fondo, and botas with that general side (null: no botas).</summary>
        private static SelectiveRackSystem RackOf(RackCatalog catalog, FrameConstruction construction, SafetySide? botas, params SelectiveBayDesign[][] fondos)
            => Resolve(DesignOf(construction, botas.HasValue ? Botas(botas.Value) : null, fondos), catalog);

        private static SelectiveRackSystem Resolve(SelectivePalletDesign design, RackCatalog catalog)
        {
            var system = new SelectiveGeometryResolver().Resolve(design, catalog);
            Assert.Null(SelectiveStructuralBeams.BlockReason(system, catalog));
            return system;
        }

        private static SelectivePalletDesign DesignOf(FrameConstruction construction, SelectiveSafetySelection botas, params SelectiveBayDesign[][] fondos)
        {
            var design = new SelectivePalletDesign
            {
                PostId = construction == FrameConstruction.StructuralBolted ? StructuralHeaderFixtures.Post : FormedPost,
                PostPeralte = 3.0, PalletTolerance = 4.0, VerticalClearance = 6.0, PalletDepth = 48.0, DepthCount = fondos.Length,
                HeaderConstruction = construction
            };
            foreach (var bay in fondos[0]) design.Bays.Add(bay);
            for (var fondo = 1; fondo < fondos.Length; fondo++)
            {
                design.SeparatorLengths.Add(8.0);
                design.ExtraFondoBays.Add(fondos[fondo].ToList());
            }

            if (botas != null)
            {
                design.SafetySelections.Add(botas);
            }

            return design;
        }

        // Where the intermediate post of a boundary of a front of a fondo stands along the run.
        private static double IntermediateLine(SelectiveRackSystem system, RackCatalog catalog, int fondo, int front, int boundary)
            => SelectiveDepthLayout.MasterGrid(system, catalog).PostXs[front] + TramosOf(system, catalog, fondo, front)[boundary].StartOffset;

        private static List<HeaderBlockInstance> BotasAt(IEnumerable<HeaderBlockInstance> planta, double line)
            => planta.Where(i => i.Role == HeaderBlockRole.Safety && At(i.Insertion.Y, line)).OrderBy(i => i.Insertion.X).ToList();

        // A bota of the planta as seen from its line of posts: its block, where it sits along the depth and how it faces.
        private static string[] AlongTheDepth(IEnumerable<HeaderBlockInstance> botas)
            => botas.Select(b => b.PieceId + "|" + b.BlockName + "|" + N(b.Insertion.X) + "|" + b.MirroredX + "|" + b.MirroredY).ToArray();

        // The botas the frontal draws at a post, relative to it.
        private static string[] FrontalBotas(IEnumerable<HeaderBlockInstance> frontal, double x)
            => frontal.Where(i => i.Role == HeaderBlockRole.Safety && At(i.Insertion.X, x))
                .Select(b => b.PieceId + "|" + b.BlockName + "|" + N(b.Insertion.X - x) + "|" + N(b.Insertion.Y) + "|" + b.MirroredX + "|" + b.MirroredY)
                .OrderBy(s => s, StringComparer.Ordinal).ToArray();

        [Theory]
        [InlineData(FrameConstruction.Formed)]
        [InlineData(FrameConstruction.StructuralBolted)]
        public void InTheCaseOfTheImageEachIntermediatePostCarriesTheBotaOfTheFaceThatGivesToTheAisle(FrameConstruction construction)
        {
            var catalog = Catalog;
            var system = Rack(catalog, construction, 2, true, TheTwoFrontsOfTheImage());
            var planta = new SelectivePlantaBuilder().Build(system, catalog);
            var frontal1 = Frontal(system, catalog, 0);
            var frontal2 = Frontal(system, catalog, 1);
            var middleOfFondo1 = SelectiveDepthLayout.CabeceraDepthOfFondo(system, 0) / 2.0;

            for (var front = 0; front < 2; front++)
            {
                // The post stands in fondo 1 only: its front gives to the aisle, its back to the 8 in between the two fondos.
                var line = IntermediateLine(system, catalog, 0, front, 1);
                var bota = Assert.Single(BotasAt(planta, line));
                Assert.True(bota.Insertion.X < middleOfFondo1, "front " + front + ": the bota of the intermediate post is at X = " + N(bota.Insertion.X));
                Assert.False(bota.MirroredX);
                Assert.Equal(Boot, bota.PieceId);

                // The frontal of fondo 1 draws it at the post; the one of fondo 2 has no post there.
                Assert.NotEmpty(PostBlocks(frontal1, line));
                var drawn = Assert.Single(frontal1.Where(i => i.Role == HeaderBlockRole.Safety && At(i.Insertion.X, line)));
                Assert.False(drawn.MirroredX);
                Assert.Empty(frontal2.Where(i => StandsOnALine(i) && At(i.Insertion.X, line)));
            }

            // Five botas at the frames (two, one —the cabecera between the two gaps is not placed— and two) and one at each
            // intermediate post. The BOM counts the ones the planta draws.
            Assert.Equal(7, Count(planta, HeaderBlockRole.Safety));
            Assert.Equal(7, BomCount(system, catalog, SelectiveBomBuilder.Safety));

            // A rack with no botas gets none.
            var without = Rack(catalog, construction, 2, false, TheTwoFrontsOfTheImage());
            Assert.Equal(0, Count(new SelectivePlantaBuilder().Build(without, catalog), HeaderBlockRole.Safety));
            Assert.Equal(0, Count(Frontal(without, catalog, 0), HeaderBlockRole.Safety));
        }

        [Theory]
        [InlineData(FrameConstruction.Formed)]
        [InlineData(FrameConstruction.StructuralBolted)]
        public void WithOneFondoTheIntermediatePostCarriesTheTwoBotasOfAFramePost(FrameConstruction construction)
        {
            var catalog = Catalog;
            var system = Rack(catalog, construction, 1, true, TheTwoFrontsOfTheImage());
            var postXs = SelectiveDepthLayout.MasterGrid(system, catalog).PostXs;
            var planta = new SelectivePlantaBuilder().Build(system, catalog);
            var frontal = Frontal(system, catalog, 0);
            var ofAFrame = AlongTheDepth(BotasAt(planta, postXs[0]));
            Assert.Equal(2, ofAFrame.Length);

            for (var front = 0; front < 2; front++)
            {
                // Its two faces give to an aisle: the same two botas, at the same two posts of its cabecera, as a frame post.
                var line = IntermediateLine(system, catalog, 0, front, 1);
                Assert.Equal(ofAFrame, AlongTheDepth(BotasAt(planta, line)));
                Assert.Equal(FrontalBotas(frontal, postXs[0]), FrontalBotas(frontal, line));
                Assert.Equal(2, FrontalBotas(frontal, line).Length);
            }

            // Two at each end and two at each intermediate post; the post between the two gaps has neither cabecera nor bota.
            Assert.Equal(8, Count(planta, HeaderBlockRole.Safety));
            Assert.Equal(8, BomCount(system, catalog, SelectiveBomBuilder.Safety));
        }

        [Theory]
        [InlineData(SafetySide.Left, 1, false)]  // «Izquierda»: the face of the entrance
        [InlineData(SafetySide.Right, 1, true)]  // «Derecha»: the one of the back
        [InlineData(SafetySide.Both, 2, false)]
        public void TheBotaOfTheIntermediatePostIsTheOneOfTheGeneralRuleOfTheRack(SafetySide general, int expected, bool mirrored)
        {
            var catalog = Catalog;
            var system = RackOf(catalog, FrameConstruction.Formed, general, new[] { Bay((60.0, true), (0.0, false)), Bay() });
            var postXs = SelectiveDepthLayout.MasterGrid(system, catalog).PostXs;
            var planta = new SelectivePlantaBuilder().Build(system, catalog);
            var line = IntermediateLine(system, catalog, 0, 0, 1);

            // What a frame post of this rack takes from the general rule, the intermediate post takes too.
            var botas = BotasAt(planta, line);
            Assert.Equal(expected, botas.Count);
            Assert.Equal(mirrored, botas[0].MirroredX);
            Assert.Equal(AlongTheDepth(BotasAt(planta, postXs[0])), AlongTheDepth(botas));
            Assert.Equal(FrontalBotas(Frontal(system, catalog, 0), postXs[0]), FrontalBotas(Frontal(system, catalog, 0), line));
            Assert.Equal(Count(planta, HeaderBlockRole.Safety), BomCount(system, catalog, SelectiveBomBuilder.Safety));
        }

        [Fact]
        public void WithTheSameMedioFrenteInTheTwoFondosTheIntermediateLineCarriesTheBotasOfAFrameLine()
        {
            var catalog = Catalog;
            SelectiveBayDesign[] Fronts() => new[] { Bay((60.0, true), (0.0, false)), Bay() };
            var system = RackOf(catalog, FrameConstruction.Formed, SafetySide.Both, Fronts(), Fronts());
            var postXs = SelectiveDepthLayout.MasterGrid(system, catalog).PostXs;
            var planta = new SelectivePlantaBuilder().Build(system, catalog);
            var line = IntermediateLine(system, catalog, 0, 0, 1);
            Assert.Equal(N(line), N(IntermediateLine(system, catalog, 1, 0, 1)));

            // One at the front post of fondo 1 and one at the back post of fondo 2: the two aisles. None between the fondos.
            Assert.Equal(2, BotasAt(planta, line).Count);
            Assert.Equal(AlongTheDepth(BotasAt(planta, postXs[0])), AlongTheDepth(BotasAt(planta, line)));

            // Each frontal draws the bota that stands on the post of ITS fondo.
            var front = Assert.Single(Frontal(system, catalog, 0).Where(i => i.Role == HeaderBlockRole.Safety && At(i.Insertion.X, line)));
            var back = Assert.Single(Frontal(system, catalog, 1).Where(i => i.Role == HeaderBlockRole.Safety && At(i.Insertion.X, line)));
            Assert.False(front.MirroredX);
            Assert.True(back.MirroredX);
            Assert.Equal(Count(planta, HeaderBlockRole.Safety), BomCount(system, catalog, SelectiveBomBuilder.Safety));
        }

        [Fact]
        public void AnIntermediatePostOfAFondoBetweenTwoOthersGivesToNoAisleAndCarriesNoBota()
        {
            var catalog = Catalog;
            SelectiveBayDesign[] Whole() => new[] { Bay(), Bay() };
            var system = RackOf(catalog, FrameConstruction.Formed, SafetySide.Both, Whole(), new[] { Bay((60.0, true), (0.0, false)), Bay() }, Whole());
            var planta = new SelectivePlantaBuilder().Build(system, catalog);
            var line = IntermediateLine(system, catalog, 1, 0, 1);

            Assert.True(Count(planta, HeaderBlockRole.Post, i => At(i.Insertion.Y, line)) > 0, "the intermediate cabecera of fondo 2 is in the planta");
            Assert.Empty(BotasAt(planta, line));
            Assert.Empty(Frontal(system, catalog, 1).Where(i => i.Role == HeaderBlockRole.Safety && At(i.Insertion.X, line)));
            Assert.Equal(6, Count(planta, HeaderBlockRole.Safety)); // the three frame lines, front and back
        }

        // ------------------------------------------------------------------ A12-INV-06: the bota of an intermediate post is chosen

        private static BootIntermediatePlacement Own(int fondo, int front, int boundary, BootPlacement placement)
            => new BootIntermediatePlacement { Fondo = fondo, Front = front, Boundary = boundary, Placement = placement };

        private static SelectiveSafetySelection Botas(SafetySide general, params BootIntermediatePlacement[] own)
        {
            var botas = Botas(general);
            foreach (var post in own) botas.Bota.IntermediatePosts.Add(post);
            return botas;
        }

        private static string[] Decisions(SelectiveSafetySelection botas)
            => botas.Bota.IntermediatePosts.Select(p => p.Fondo + "/" + p.Front + "/" + p.Boundary + "=" + p.Placement).ToArray();

        [Fact]
        public void AnIntermediatePostTakesABotaOfItsOwnOrNoneAndTheOthersKeepTheGeneralRule()
        {
            var catalog = Catalog;
            SelectiveRackSystem With(SafetySide general, params BootIntermediatePlacement[] own)
                => Resolve(DesignOf(FrameConstruction.Formed, Botas(general, own), TheTwoFrontsOfTheImage()), catalog);

            var asTheRule = With(SafetySide.Both);
            var first = IntermediateLine(asTheRule, catalog, 0, 0, 1);
            var second = IntermediateLine(asTheRule, catalog, 0, 1, 1);
            Assert.Equal(8, BomCount(asTheRule, catalog, SelectiveBomBuilder.Safety));

            // Without a bota: the post of F1 has none in the planta nor in the frontal; the one of F2 keeps the two of the rule.
            var none = With(SafetySide.Both, Own(0, 0, 1, BootPlacement.None));
            var planta = new SelectivePlantaBuilder().Build(none, catalog);
            Assert.Empty(BotasAt(planta, first));
            Assert.Equal(2, BotasAt(planta, second).Count);
            Assert.Empty(FrontalBotas(Frontal(none, catalog, 0), first));
            Assert.Equal(2, FrontalBotas(Frontal(none, catalog, 0), second).Length);
            Assert.Equal(6, BomCount(none, catalog, SelectiveBomBuilder.Safety));

            // Only the face of the back: one, mirrored, at the back post of its cabecera.
            var back = With(SafetySide.Both, Own(0, 0, 1, BootPlacement.Rear));
            var only = Assert.Single(BotasAt(new SelectivePlantaBuilder().Build(back, catalog), first));
            Assert.True(only.MirroredX);
            Assert.True(only.Insertion.X > SelectiveDepthLayout.CabeceraDepthOfFondo(back, 0) / 2.0);
            Assert.True(Assert.Single(Frontal(back, catalog, 0).Where(i => i.Role == HeaderBlockRole.Safety && At(i.Insertion.X, first))).MirroredX);
            Assert.Equal(7, BomCount(back, catalog, SelectiveBomBuilder.Safety));

            // The general rule is a default, not a switch: with «Ninguno» in general, a post with its own decision carries it, alone.
            var alone = With(SafetySide.None, Own(0, 1, 1, BootPlacement.Both));
            planta = new SelectivePlantaBuilder().Build(alone, catalog);
            Assert.Equal(2, BotasAt(planta, second).Count);
            Assert.Equal(2, Count(planta, HeaderBlockRole.Safety));
            Assert.Equal(2, BomCount(alone, catalog, SelectiveBomBuilder.Safety));

            // A decision that names no post of the rack changes nothing.
            var stray = With(SafetySide.Both, Own(1, 0, 1, BootPlacement.None), Own(0, 0, 2, BootPlacement.None), Own(0, 5, 1, BootPlacement.None));
            Assert.Equal(Bom(asTheRule, catalog), Bom(stray, catalog));
        }

        [Fact]
        public void TheDecisionOfAnIntermediatePostIsOfItsFondo()
        {
            var catalog = Catalog;
            SelectiveBayDesign[] Fronts() => new[] { Bay((60.0, true), (0.0, false)), Bay() };
            SelectiveRackSystem With(params BootIntermediatePlacement[] own)
                => Resolve(DesignOf(FrameConstruction.Formed, Botas(SafetySide.Both, own), Fronts(), Fronts()), catalog);

            // The post of fondo 1 without a bota: the line keeps the one of the back, which stands on the post of fondo 2.
            var system = With(Own(0, 0, 1, BootPlacement.None));
            var line = IntermediateLine(system, catalog, 0, 0, 1);
            var left = Assert.Single(BotasAt(new SelectivePlantaBuilder().Build(system, catalog), line));
            Assert.True(left.MirroredX);
            Assert.True(left.Insertion.X > SelectiveDepthLayout.Offsets(system)[1]);
            Assert.Empty(Frontal(system, catalog, 0).Where(i => i.Role == HeaderBlockRole.Safety && At(i.Insertion.X, line)));
            Assert.Single(Frontal(system, catalog, 1).Where(i => i.Role == HeaderBlockRole.Safety && At(i.Insertion.X, line)));

            // And the other way round. The view of a fondo —what its frontal is built from— takes the decisions of ITS posts only,
            // and a view of that view still knows which of its faces give to an aisle.
            system = With(Own(1, 0, 1, BootPlacement.None));
            Assert.False(Assert.Single(BotasAt(new SelectivePlantaBuilder().Build(system, catalog), line)).MirroredX);
            Assert.Single(Frontal(system, catalog, 0).Where(i => i.Role == HeaderBlockRole.Safety && At(i.Insertion.X, line)));
            Assert.Empty(Frontal(system, catalog, 1).Where(i => i.Role == HeaderBlockRole.Safety && At(i.Insertion.X, line)));

            var whole = With();
            var view = SelectiveDepthLayout.FondoSystemView(whole, 1);
            var again = SelectiveDepthLayout.FondoSystemView(view, 0);
            Assert.Equal(
                FrontalBotas(new SelectiveFrontalBuilder().Build(view, catalog), line),
                FrontalBotas(new SelectiveFrontalBuilder().Build(again, catalog), line));
            Assert.Single(FrontalBotas(new SelectiveFrontalBuilder().Build(again, catalog), line));
            Assert.Empty(BotaOf(whole, catalog).Bota.IntermediateAisles); // the rack itself is not marked: only its views
            Assert.Equal(new[] { BootPlacement.Rear, BootPlacement.Rear }, BotaOf(view, catalog).Bota.IntermediateAisles);
        }

        private static SelectiveSafetySelection BotaOf(SelectiveRackSystem system, RackCatalog catalog)
            => SelectiveSafetyFamilies.SelectedOfType(system.SafetySelections, catalog.SafetyElements, SelectiveSafetyDefaults.BotaType);

        [Fact]
        public void TheDecisionOfAnIntermediatePostIsSavedInTheDrawingAndADrawingOfBeforeOpensWithNone()
        {
            var catalog = Catalog;
            var store = new SelectivePalletDesignStore();
            SelectiveBayDesign[] Fronts() => new[] { Bay((60.0, true), (0.0, false)), Bay() };
            var design = DesignOf(FrameConstruction.Formed,
                Botas(SafetySide.Both, Own(0, 0, 1, BootPlacement.None), Own(1, 0, 1, BootPlacement.Rear)), Fronts(), Fronts());

            // Saved and opened: the same decisions, of the same posts, and the same drawing.
            var json = store.Serialize(SelectivePalletDesignDocument.From(design, "I72-A12", "Selectivo 1"));
            Assert.Contains("BotaIntermediatePosts", json);
            var opened = store.Deserialize(json).ToDomain();
            Assert.Equal(new[] { "0/0/1=None", "1/0/1=Rear" }, Decisions(opened.SafetySelections.Single()));
            Assert.Equal(Bom(Resolve(design, catalog), catalog), Bom(Resolve(opened, catalog), catalog));
            Assert.Equal(json, store.Serialize(SelectivePalletDesignDocument.From(opened, "I72-A12", "Selectivo 1")));

            // The resolved rack and every copy of the selection carry them.
            Assert.Equal(new[] { "0/0/1=None", "1/0/1=Rear" }, Decisions(BotaOf(Resolve(design, catalog), catalog)));
            Assert.Equal(new[] { "0/0/1=None", "1/0/1=Rear" }, Decisions(design.SafetySelections.Single().DeepCopy()));

            // A rack with no decision writes nothing new: a drawing of before and one of now are the same document.
            var plain = DesignOf(FrameConstruction.Formed, Botas(SafetySide.Both), Fronts(), Fronts());
            var plainJson = store.Serialize(SelectivePalletDesignDocument.From(plain, "I72-A12", "Selectivo 1"));
            Assert.DoesNotContain("BotaIntermediatePosts", plainJson);
            Assert.Empty(store.Deserialize(plainJson).ToDomain().SafetySelections.Single().Bota.IntermediatePosts);

            // What does not name a post, or is not a placement, is not read; of two entries for one post, the first.
            var document = store.Deserialize(json);
            document.SafetySelections.Single().BotaIntermediatePosts = new List<BootIntermediateDocument>
            {
                new BootIntermediateDocument { Fondo = 0, Front = 0, Boundary = 1, Placement = (int)BootPlacement.Rear },
                new BootIntermediateDocument { Fondo = 0, Front = 0, Boundary = 1, Placement = (int)BootPlacement.None },
                new BootIntermediateDocument { Fondo = -1, Front = 0, Boundary = 1, Placement = 1 },
                new BootIntermediateDocument { Fondo = 0, Front = -1, Boundary = 1, Placement = 1 },
                new BootIntermediateDocument { Fondo = 0, Front = 0, Boundary = 0, Placement = 1 },
                new BootIntermediateDocument { Fondo = 0, Front = 1, Boundary = 1, Placement = 9 },
                null,
            };
            Assert.Equal(new[] { "0/0/1=Rear" }, Decisions(document.ToDomain().SafetySelections.Single()));
        }

        [Fact]
        public void TheTableByPostListsEachIntermediatePostWithItsBotaAndItIsChangedThere()
        {
            var catalog = Catalog;
            var design = DesignOf(FrameConstruction.Formed, Botas(SafetySide.Both), TheTwoFrontsOfTheImage(), new[] { Bay(), Bay() });
            var system = Resolve(design, catalog);

            // The summary the BOM is read from: a row for each intermediate post, with the bota the planta places there.
            var summary = SelectivePostSafetySummary.Build(system, catalog);
            Assert.Equal(new[] { "P1", "F1/1", "P2", "F2/1", "P3" },
                summary.Select(r => r.IsIntermediate ? "F" + (r.IntermediateOfFront + 1) + "/" + r.IntermediateOrdinal : "P" + (r.PostIndex + 1)));
            Assert.Equal(new[] { 2, 1, 1, 1, 2 }, summary.Select(r => r.Boots));
            Assert.Equal(7, BomCount(system, catalog, SelectiveBomBuilder.Safety));
            foreach (var inner in summary.Where(r => r.IsIntermediate))
            {
                Assert.True(inner.BootNear);
                Assert.False(inner.BootFar);
                Assert.Equal(new[] { new SelectiveIntermediatePost(0, inner.IntermediateOfFront.Value, 1) }, inner.IntermediatePosts);
            }

            // The rows of the table of «Seguridad» of the window.
            var rows = RackCad.Application.VentanaRackCad.SelectiveSafetyRows.Build(system, catalog);
            Assert.Equal(new[] { "P1", "F1 · intermedio 1", "P2", "F2 · intermedio 1", "P3" }, rows.Select(r => r.Post));
            var row = rows[1];
            Assert.Null(row.FramePost);
            Assert.Equal("de medio frente", row.Kind);
            Assert.Equal(1, row.Boots);
            Assert.Equal(rows.Sum(r => r.Boots), BomCount(system, catalog, SelectiveBomBuilder.Safety));

            // Changed there: without a bota, and back to the general rule.
            var botas = design.SafetySelections.Single();
            Assert.Null(RackCad.Application.VentanaRackCad.RackCadSafetyEdit.BootOwnIntermediate(botas, row.IntermediatePosts));
            RackCad.Application.VentanaRackCad.RackCadSafetyEdit.SetBootIntermediate(botas, row.IntermediatePosts, SafetySide.None);
            Assert.Equal(SafetySide.None, RackCad.Application.VentanaRackCad.RackCadSafetyEdit.BootOwnIntermediate(botas, row.IntermediatePosts));
            Assert.Equal(new[] { "0/0/1=None" }, Decisions(botas));
            var without = Resolve(design, catalog);
            Assert.Equal(new[] { 2, 0, 1, 1, 2 }, RackCad.Application.VentanaRackCad.SelectiveSafetyRows.Build(without, catalog).Select(r => r.Boots));
            Assert.Equal(6, BomCount(without, catalog, SelectiveBomBuilder.Safety));

            RackCad.Application.VentanaRackCad.RackCadSafetyEdit.SetBootIntermediate(botas, row.IntermediatePosts, SafetySide.Left);
            Assert.Equal(new[] { "0/0/1=EntryExit" }, Decisions(botas)); // written once: it replaces the one it had
            RackCad.Application.VentanaRackCad.RackCadSafetyEdit.SetBootIntermediate(botas, row.IntermediatePosts, null);
            Assert.Empty(botas.Bota.IntermediatePosts);
            Assert.Equal(Bom(system, catalog), Bom(Resolve(design, catalog), catalog));

            // «Todos los postes al general» takes the decisions of the intermediate posts too.
            RackCad.Application.VentanaRackCad.RackCadSafetyEdit.SetBootIntermediate(botas, row.IntermediatePosts, SafetySide.None);
            RackCad.Application.VentanaRackCad.RackCadSafetyEdit.BootPostsToGeneral(botas);
            Assert.Empty(botas.Bota.IntermediatePosts);
        }

        [Fact]
        public void TheRowOfAnIntermediateLineOfTwoFondosIsOneAndItsDecisionGoesToTheTwoPosts()
        {
            var catalog = Catalog;
            SelectiveBayDesign[] Fronts() => new[] { Bay((60.0, true), (0.0, false)), Bay() };
            var design = DesignOf(FrameConstruction.Formed, Botas(SafetySide.Both), Fronts(), Fronts());
            var rows = RackCad.Application.VentanaRackCad.SelectiveSafetyRows.Build(Resolve(design, catalog), catalog);
            Assert.Equal(new[] { "P1", "F1 · intermedio 1", "P2", "P3" }, rows.Select(r => r.Post));
            var row = rows[1];
            Assert.Equal(new[] { new SelectiveIntermediatePost(0, 0, 1), new SelectiveIntermediatePost(1, 0, 1) }, row.IntermediatePosts);
            Assert.Equal(2, row.Boots);
            Assert.True(row.BootNear && row.BootFar);

            var botas = design.SafetySelections.Single();
            RackCad.Application.VentanaRackCad.RackCadSafetyEdit.SetBootIntermediate(botas, row.IntermediatePosts, SafetySide.Right);
            Assert.Equal(new[] { "0/0/1=Rear", "1/0/1=Rear" }, Decisions(botas));
            row = RackCad.Application.VentanaRackCad.SelectiveSafetyRows.Build(Resolve(design, catalog), catalog)[1];
            Assert.Equal(1, row.Boots); // the face of the back, on the post of fondo 2
            Assert.True(row.BootFar && !row.BootNear);
        }

        [Fact]
        public void TheBotaOfAnIntermediatePostIsResolvedInOnePlace()
        {
            var selective = Path.Combine(RepositoryRoot(), "src", "RackCad.Application", "Systems", "Selective");

            // The frontal and the planta place it through the same call, and the summary by post asks the same resolution.
            foreach (var consumer in new[] { "SelectiveFrontalBuilder.cs", "SelectivePlantaBuilder.cs" })
            {
                Assert.Contains("AppendAtIntermediatePost", File.ReadAllText(Path.Combine(selective, consumer)));
            }

            Assert.Contains("SelectiveIntermediateBoots.Faces", File.ReadAllText(Path.Combine(selective, "SelectivePostSafetySummary.cs")));

            // Which faces give to an aisle, and what a post with no decision takes, are read in that file only.
            var readers = Directory.EnumerateFiles(selective, "*.cs")
                .Where(file => Regex.IsMatch(File.ReadAllText(file), @"\.IntermediateAisles\b|\.AtIntermediate\("))
                .Select(Path.GetFileName)
                .ToArray();
            Assert.Equal(new[] { "SelectiveIntermediateBoots.cs" }, readers);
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
