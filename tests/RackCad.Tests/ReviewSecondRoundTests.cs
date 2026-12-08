using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using RackCad.Application.Bom;
using RackCad.Application.Catalogs;
using RackCad.Application.Drawing;
using RackCad.Application.RackFrames;
using RackCad.Application.Systems.Dynamic;
using RackCad.Application.Systems.PushBack;
using RackCad.Application.Systems.Selective;
using RackCad.Application.VentanaRackCad;
using RackCad.Domain.RackFrames;
using RackCad.Domain.Systems.Dynamic;
using RackCad.Domain.Systems.PushBack;
using RackCad.Domain.Systems.Selective;
using RackCad.Domain.Systems.Shared;
using Xunit;

namespace RackCad.Tests
{
    /// <summary>
    /// I-72 — the second round of the independent review of the branch (decisions §35): R-3, the planta of a Dinámico and of a Push Back
    /// of structural cabeceras hangs its largueros on the troquel the frontal uses; R-5, the BOM gives each protector lateral the length
    /// it is drawn with; R-6, the lateral corte of a post shows what reaches that post; R-8, each type of cabecera takes again the post
    /// and the peralte it had; a split with more than one tramo with no length, which the resolver draws as the whole front, is not said
    /// to fit; and the intermediate posts of a line that do not hold the same bota are said to vary.
    /// </summary>
    public class ReviewSecondRoundTests
    {
        private const string FormedPost = TestCatalogIds.Profiles.Posts.Standard;
        private const string Round = "LARGUERO_ESCALON_TROQUEL_REDONDO";
        private const string LateralGuard = "PROTECTOR_LATERAL_BOTA_C_4";
        private const string Tope = "LARGUERO_ESCALON_TOPE_DE_3";
        private const string Planta = "PLANTA";

        private static RackCatalog Catalog => JsonRackCatalogProvider.FromBaseDirectory().Load();

        private static double R(double value) => Math.Round(value, 4);

        // ------------------------------------------------------------------ R-3: the planta of Dinámico and Push Back

        [Theory]
        [InlineData(false, FrameConstruction.Formed, 0.0)]
        [InlineData(false, FrameConstruction.StructuralBolted, 0.0)] // the channel of 3 in
        [InlineData(false, FrameConstruction.StructuralBolted, 4.0)] // the channel of 4 in
        [InlineData(true, FrameConstruction.Formed, 0.0)]
        [InlineData(true, FrameConstruction.StructuralBolted, 0.0)]
        [InlineData(true, FrameConstruction.StructuralBolted, 4.0)]
        public void ThePlantaHangsTheLarguerosOnTheTroquelOfThePostAsTheFrontalDoes(bool pushBack, FrameConstruction construction, double peralte)
        {
            var catalog = Catalog;
            var design = new DynamicRackDesign
            {
                Pallet = new PalletSpecification(42.0, 48.0, 60.0, 1000.0, "kg"),
                PalletsDeep = 4,
                LoadLevels = 3,
                FirstLevelHeight = 6.0,
                BeamDepth = 4.0,
                HeaderConstruction = construction
            };
            if (peralte > 0.0) design.PostPeralte = peralte;

            DynamicRackSystem structure;
            IReadOnlyList<HeaderBlockInstance> planta;
            if (pushBack)
            {
                var system = new PushBackResolver(catalog).Resolve(new PushBackDesign { Structure = design });
                structure = system.Structure;
                planta = new PushBackSystemPlantaBuilder().Build(system, catalog);
            }
            else
            {
                structure = new DynamicRackSystemResolver(catalog).Resolve(design).System;
                planta = new DynamicSystemPlantaBuilder().Build(structure, catalog);
            }

            Assert.Equal(construction, structure.HeaderConstruction);
            var layout = DynamicFrontGeometry.Compute(structure, catalog);
            var postId = DynamicFrontGeometry.PostId(structure, catalog);

            // Where the frontal hangs the larguero of the only front: the troquel of its first post. The spacing of the posts already
            // counts that troquel twice, so a planta that starts the larguero anywhere else does not reach the hook of the far post.
            var column = DynamicEndBeamIdentity.ColumnX(layout, 0);
            Assert.True(layout.TroquelPositions[0] > 0.0);
            Assert.Equal(layout.PostPositions[0] + layout.TroquelPositions[0], column, 6);

            var beams = planta.Where(item => item.Role == HeaderBlockRole.Beam).ToList();
            Assert.NotEmpty(beams);
            Assert.All(beams, beam => Assert.Equal(R(column), R(beam.ConnectionAnchor.Y)));

            // The point is the one the catalog gives to that post in the planta, by the rule of its type of cabecera (A-7).
            var point = catalog.ConnectionLayout.FindConnectionLayout(postId, HeaderConstructionRules.For(construction).PostBeamPoint, Planta);
            Assert.NotNull(point);
            if (construction == FrameConstruction.StructuralBolted)
            {
                Assert.Equal(peralte > 0.0 ? StructuralHeaderFixtures.FourInchPost : StructuralHeaderFixtures.Post, postId);
                Assert.Equal(R(point.LocalY), R(beams[0].ConnectionAnchor.Y - layout.PostPositions[0]));
            }
        }

        // ------------------------------------------------------------------ the Selectivo of R-5, R-6 and the tramos

        private static SelectiveBayDesign Bay(double palletHeight, int levels, params (double length, bool loaded)[] tramos)
        {
            var bay = new SelectiveBayDesign { FloorBeam = true };
            foreach (var (length, loaded) in tramos) bay.Segments.Add(new SelectiveSegment { Length = length, Loaded = loaded });
            for (var level = 0; level < levels; level++)
            {
                bay.Levels.Add(new SelectiveCell { Pallet = new Tarima { Frente = 40.0, Alto = palletHeight }, PalletCount = 2, BeamId = Round, BeamPeralte = 4.0 });
            }

            return bay;
        }

        private static SelectivePalletDesign Design(int fondos)
            => new SelectivePalletDesign
            {
                PostId = FormedPost, PostPeralte = 3.0, PalletTolerance = 4.0, VerticalClearance = 6.0, PalletDepth = 48.0, DepthCount = fondos,
                HeaderConstruction = FrameConstruction.Formed
            };

        private static SelectiveRackSystem Resolve(SelectivePalletDesign design, RackCatalog catalog)
            => new SelectiveGeometryResolver().Resolve(design, catalog);

        // ------------------------------------------------------------------ R-5: the length of each protector lateral

        private static string[] DrawnGuards(SelectiveRackSystem system, RackCatalog catalog)
            => new SelectivePlantaBuilder().Build(system, catalog)
                .Where(item => item.Role == HeaderBlockRole.Safety && item.PieceId == LateralGuard)
                .GroupBy(item => R(item.DynamicParameters[SelectiveRackDefaults.LengthParam] + SelectiveSafetyPlacement.LateralLengthAllowance))
                .OrderBy(group => group.Key)
                .Select(group => group.Key.ToString("0.####", CultureInfo.InvariantCulture) + " x " + group.Count())
                .ToArray();

        private static string[] CountedGuards(SelectiveRackSystem system, RackCatalog catalog)
            => SelectiveBomBuilder.Build(system, catalog).Components
                .Where(component => component.Category == SelectiveBomBuilder.Safety && component.ProfileId == LateralGuard)
                .OrderBy(component => component.Length)
                .Select(component => R(component.Length).ToString("0.####", CultureInfo.InvariantCulture) + " x " + component.Quantity)
                .ToArray();

        [Fact]
        public void TheBomGivesEachProtectorLateralTheLengthItIsDrawnWith()
        {
            var catalog = Catalog;

            // Two fondos, and the second one stops one front short: the lines of P1 and P2 span the two fondos, the line of P3 only one.
            var design = Design(2);
            design.Bays.Add(Bay(45.0, 2));
            design.Bays.Add(Bay(45.0, 2));
            design.SeparatorLengths.Add(8.0);
            design.ExtraFondoBays.Add(new List<SelectiveBayDesign> { Bay(45.0, 2) });
            design.SafetySelections.Add(new SelectiveSafetySelection { ElementId = LateralGuard, Quantity = 1, Side = SafetySide.Both });
            var system = Resolve(design, catalog);

            var drawn = DrawnGuards(system, catalog);
            Assert.Equal(new[] { "46 x 2", "96 x 4" }, drawn);
            Assert.Equal(drawn, CountedGuards(system, catalog));
        }

        [Fact]
        public void ProtectoresLateralesOfOneLengthStayOneLineOfTheBom()
        {
            var catalog = Catalog;
            var design = Design(1);
            design.Bays.Add(Bay(45.0, 2));
            design.Bays.Add(Bay(45.0, 2));
            design.SafetySelections.Add(new SelectiveSafetySelection { ElementId = LateralGuard, Quantity = 1, Side = SafetySide.Both });
            var system = Resolve(design, catalog);

            Assert.Equal(new[] { "46 x 6" }, DrawnGuards(system, catalog));
            Assert.Equal(new[] { "46 x 6" }, CountedGuards(system, catalog));
        }

        // ------------------------------------------------------------------ R-6: the corte of a post shows what reaches it

        private static double[] Ys(SelectiveCorte corte, HeaderBlockRole role)
            => corte.Largueros.Where(item => item.Role == role && !string.IsNullOrEmpty(item.PieceId))
                .Select(item => R(item.ConnectionAnchor.Y)).Distinct().OrderBy(y => y).ToArray();

        private static SelectiveRackSystem TwoFrontsOfOtherHeights(RackCatalog catalog, params (double length, bool loaded)[] tramosOfTheFirst)
        {
            var design = Design(1);
            design.DrawPallets = true;
            design.Bays.Add(Bay(45.0, 2, tramosOfTheFirst));
            design.Bays.Add(Bay(30.0, 3)); // other heights: three levels of a lower pallet
            design.SafetySelections.Add(new SelectiveSafetySelection { ElementId = Tope, Quantity = 1, Side = SafetySide.Both });
            return Resolve(design, catalog);
        }

        [Fact]
        public void TheCorteOfAPostDoesNotShowTheLevelsOfAFrontWhoseTramoNextToItIsEmpty()
        {
            var catalog = Catalog;

            // The reference: the same rack with the first front whole. The corte of the shared post shows the levels of the two fronts.
            var whole = new SelectiveLateralBuilder().Cortes(TwoFrontsOfOtherHeights(catalog), catalog);
            Assert.Equal(new[] { 0, 1, 2 }, whole.Select(corte => corte.PostIndex));
            var both = Ys(whole[1], HeaderBlockRole.Beam);
            Assert.Equal(Ys(whole[0], HeaderBlockRole.Beam).Union(Ys(whole[2], HeaderBlockRole.Beam)).OrderBy(y => y), both);
            Assert.True(both.Length > Ys(whole[2], HeaderBlockRole.Beam).Length);

            // The first front split: its tramo next to P2 is empty, so no larguero of F1 reaches P2. The frontal draws none there.
            var system = TwoFrontsOfOtherHeights(catalog, (30.0, true), (0.0, false));
            Assert.NotNull(SelectiveMedioFrente.Resolve(system.Bays[0], 0.75, SelectivePostGeometry.BeamProfileStartX(catalog, system.Bays[0], SelectiveRackDefaults.View)));
            var cortes = new SelectiveLateralBuilder().Cortes(system, catalog);
            Assert.Equal(new[] { 0, 1, 2 }, cortes.Select(corte => corte.PostIndex));

            // P1 keeps the levels of F1 (its tramo next to P1 is loaded) and P3 those of F2, as before.
            foreach (var role in new[] { HeaderBlockRole.Beam, HeaderBlockRole.Pallet, HeaderBlockRole.Tope })
            {
                Assert.Equal(Ys(whole[0], role), Ys(cortes[0], role));
                Assert.Equal(Ys(whole[2], role), Ys(cortes[2], role));
                Assert.NotEmpty(Ys(cortes[2], role));

                // P2 shows what reaches it: the levels of F2 only — largueros, tarimas and topes.
                Assert.Equal(Ys(cortes[2], role), Ys(cortes[1], role));
            }
        }

        [Fact]
        public void TheCorteOfAPostKeepsTheLevelsOfASplitFrontWhoseTramoNextToItIsLoaded()
        {
            var catalog = Catalog;
            var whole = new SelectiveLateralBuilder().Cortes(TwoFrontsOfOtherHeights(catalog), catalog);

            // The empty tramo is the first one: F1 reaches P2 and not P1. P1 has no cabecera then (A-12), so it has no corte.
            var cortes = new SelectiveLateralBuilder().Cortes(TwoFrontsOfOtherHeights(catalog, (30.0, false), (0.0, true)), catalog);
            Assert.Equal(new[] { 1, 2 }, cortes.Select(corte => corte.PostIndex));
            foreach (var role in new[] { HeaderBlockRole.Beam, HeaderBlockRole.Pallet, HeaderBlockRole.Tope })
            {
                Assert.Equal(Ys(whole[1], role), Ys(cortes[0], role));
                Assert.Equal(Ys(whole[2], role), Ys(cortes[1], role));
            }
        }

        // ------------------------------------------------------------------ a split with more than one tramo with no length

        [Fact]
        public void ASplitWithMoreThanOneTramoWithNoLengthIsNotSaidToFit()
        {
            var catalog = Catalog;
            var design = Design(1);
            design.Bays.Add(Bay(45.0, 2, (0.0, true), (0.0, true), (30.0, true)));
            var system = Resolve(design, catalog);
            var segments = system.Bays[0].Segments.ToList();

            // The resolver does not draw that split: it draws the whole front.
            Assert.Equal(-1, SelectiveMedioFrente.CalculatedIndex(segments));
            Assert.Null(SelectiveMedioFrente.Resolve(system.Bays[0], 0.75, SelectivePostGeometry.BeamProfileStartX(catalog, system.Bays[0], SelectiveRackDefaults.View)));

            // So the window does not say that it fits, and says it when the rack opens.
            var fit = SelectiveSegmentFit.OfSegments(system, catalog, new[] { 0 }, 0, segments);
            Assert.False(fit.Fits);
            Assert.True(fit.SeveralCalculated);
            Assert.True(fit.HasRoom); // it is not a matter of room: the lengths written leave some
            Assert.Equal("Hay más de un tramo sin longitud: solo uno puede calcularse, así que el frente se dibuja entero. Escribe la longitud de los demás.",
                SelectiveSegmentFit.RefusalOf(fit, severalFondos: false));
            Assert.Equal("El medio frente de F1 tiene más de un tramo sin longitud: se dibuja como frente entero.",
                SelectiveSegmentFit.OpeningNotice(system, catalog, severalCalculated: true));

            // The classic editor keeps the notice it had: it does not name this case (decisions §35).
            Assert.Null(SelectiveSegmentFit.OpeningNotice(system, catalog));

            // One tramo with no length is the calculated one, as always: it fits and nothing is said.
            var one = Design(1);
            one.Bays.Add(Bay(45.0, 2, (30.0, true), (0.0, true)));
            var fits = Resolve(one, catalog);
            Assert.True(SelectiveSegmentFit.OfSegments(fits, catalog, new[] { 0 }, 0, fits.Bays[0].Segments.ToList()).Fits);
            Assert.Null(SelectiveSegmentFit.OpeningNotice(fits, catalog, severalCalculated: true));
        }

        // ------------------------------------------------------------------ R-8: each type of cabecera keeps its post and its peralte

        [Fact]
        public void ATypeOfCabeceraTakesAgainThePostAndThePeralteItHad()
        {
            var catalog = Catalog;
            var memory = new RackHeaderTypeMemory();
            var formed = RackHeaderPosts.Select(catalog, FrameConstruction.Formed, null, 5.0);
            var threeInch = RackHeaderPosts.Select(catalog, FrameConstruction.StructuralBolted, formed.Id, 5.0);
            var fourInch = catalog.StructuralPostProfiles.Single(post => Math.Abs(post.Width - 4.0) < 1e-6);
            Assert.Equal(3.0, threeInch.Width);

            // A formed rack of a post of 5 in goes to structural for the first time: the post the rack derives, the peralte of its channel.
            var first = memory.Choose(catalog, FrameConstruction.Formed, formed.Id, 5.0, FrameConstruction.StructuralBolted, threeInch);
            Assert.Equal((threeInch.Id, 3.0), (first.PostId, first.Peralte));
            Assert.Equal("Tipo de cabecera: Estructural atornillada. Poste: " + threeInch.Label + "; peralte: 3 in.", first.Notice);

            // Another channel of the same type: the post, its peralte, and nothing to say.
            var other = memory.Choose(catalog, FrameConstruction.StructuralBolted, threeInch.Id, 3.0, FrameConstruction.StructuralBolted, fourInch);
            Assert.Equal((fourInch.Id, 4.0, (string)null), (other.PostId, other.Peralte, other.Notice));

            // Back to formed: the post and the peralte the rack had, not the peralte of the channel.
            var derived = RackHeaderPosts.Select(catalog, FrameConstruction.Formed, fourInch.Id, 4.0);
            var back = memory.Choose(catalog, FrameConstruction.StructuralBolted, fourInch.Id, 4.0, FrameConstruction.Formed, derived);
            Assert.Equal((formed.Id, 5.0), (back.PostId, back.Peralte));
            Assert.Equal("Tipo de cabecera: Formada. Poste: " + formed.Label + "; peralte: 5 in. Son los que el rack tenía con este tipo.", back.Notice);

            // And to structural again: the channel of 4 in it had, not the one the peralte of 5 in derives.
            var again = memory.Choose(catalog, FrameConstruction.Formed, formed.Id, 5.0, FrameConstruction.StructuralBolted, threeInch);
            Assert.Equal((fourInch.Id, 4.0), (again.PostId, again.Peralte));
            Assert.EndsWith(" Son los que el rack tenía con este tipo.", again.Notice);

            // Forgotten («Descartar»): the change of always, where a formed rack keeps the peralte it comes with.
            memory.Clear();
            var forgotten = memory.Choose(catalog, FrameConstruction.StructuralBolted, fourInch.Id, 4.0, FrameConstruction.Formed, derived);
            Assert.Equal((derived.Id, 4.0), (forgotten.PostId, forgotten.Peralte));
            Assert.DoesNotContain("tenía", forgotten.Notice);
        }

        [Fact]
        public void APostTheCatalogNoLongerHasIsNotTakenAgain()
        {
            var catalog = Catalog;
            var memory = new RackHeaderTypeMemory();
            var threeInch = RackHeaderPosts.Select(catalog, FrameConstruction.StructuralBolted, null, 3.0);
            var derived = RackHeaderPosts.Select(catalog, FrameConstruction.Formed, threeInch.Id, 3.0);

            memory.Choose(catalog, FrameConstruction.Formed, "POSTE_QUE_YA_NO_ESTA", 5.0, FrameConstruction.StructuralBolted, threeInch);
            var back = memory.Choose(catalog, FrameConstruction.StructuralBolted, threeInch.Id, 3.0, FrameConstruction.Formed, derived);

            Assert.Equal((derived.Id, 3.0), (back.PostId, back.Peralte));
            Assert.DoesNotContain("tenía", back.Notice);
        }

        [Fact]
        public void AFormedPeralteOfZeroIsTakenAgainAsZero()
        {
            // A formed Push Back holds 0 as the peralte of its posts: «the one of the cabecera» (PushBackEditorInputs.PostPeralte). Going
            // back to formed gives that 0 back; leaving the peralte of the channel there would draw the rack with another post.
            var catalog = Catalog;
            var formed = RackHeaderPosts.Select(catalog, FrameConstruction.Formed, null, 0.0);
            var threeInch = RackHeaderPosts.Select(catalog, FrameConstruction.StructuralBolted, formed.Id, 0.0);
            var derived = RackHeaderPosts.Select(catalog, FrameConstruction.Formed, threeInch.Id, threeInch.Width);

            foreach (var (memory, says) in new[] { (new RackHeaderTypeMemory(), "0 in"), (new RackHeaderTypeMemory("el de la cabecera"), "el de la cabecera") })
            {
                memory.Choose(catalog, FrameConstruction.Formed, formed.Id, 0.0, FrameConstruction.StructuralBolted, threeInch);
                var back = memory.Choose(catalog, FrameConstruction.StructuralBolted, threeInch.Id, threeInch.Width, FrameConstruction.Formed, derived);

                Assert.Equal((formed.Id, 0.0), (back.PostId, back.Peralte));
                // The editor that gives 0 a name says the name; another says the number, as its field shows it.
                Assert.Equal("Tipo de cabecera: Formada. Poste: " + formed.Label + "; peralte: " + says + ". Son los que el rack tenía con este tipo.", back.Notice);
            }
        }

        // ------------------------------------------------------------------ the bota of the intermediate posts of one line

        [Fact]
        public void TheIntermediatePostsOfALineVaryWhenTheyDoNotHoldTheSameDecision()
        {
            var bota = new SelectiveSafetySelection { ElementId = "BOTA", Quantity = 1, Side = SafetySide.Both };
            var line = new[] { new SelectiveIntermediatePost(0, 0, 1), new SelectiveIntermediatePost(1, 0, 1) };

            Assert.False(RackCadSafetyEdit.BootIntermediateVaries(bota, line)); // the two take the general rule

            RackCadSafetyEdit.SetBootIntermediate(bota, new[] { line[0] }, SafetySide.None);
            Assert.True(RackCadSafetyEdit.BootIntermediateVaries(bota, line)); // one has a decision of its own, the other one does not
            Assert.Equal(SafetySide.None, RackCadSafetyEdit.BootOwnIntermediate(bota, line)); // the first one found: not the one of the line

            RackCadSafetyEdit.SetBootIntermediate(bota, new[] { line[1] }, SafetySide.Left);
            Assert.True(RackCadSafetyEdit.BootIntermediateVaries(bota, line)); // two decisions that differ

            RackCadSafetyEdit.SetBootIntermediate(bota, line, SafetySide.Left);
            Assert.False(RackCadSafetyEdit.BootIntermediateVaries(bota, line)); // written to the line: one decision again

            Assert.False(RackCadSafetyEdit.BootIntermediateVaries(bota, new[] { line[0] })); // a line of one post has nothing to differ from
            Assert.False(RackCadSafetyEdit.BootIntermediateVaries(null, line));
        }
    }
}
