using System.Collections.Generic;
using System.Linq;
using RackCad.Application.Catalogs;
using RackCad.Application.Drawing;
using RackCad.Application.Persistence;
using RackCad.Application.Systems.Selective;
using RackCad.Application.VentanaRackCad;
using RackCad.Domain.Systems.Selective;
using Xunit;

namespace RackCad.Tests
{
    /// <summary>
    /// I-73 — the face of the tope in the drawing, the BOM and the documents (Proposal V2 §3.2, §3.7 and §4; INV-03, INV-04, INV-05).
    /// The rack is the one of <see cref="SelectiveTopeMultiFondoCharacterizationTests"/>: posts f0[0, 42], f1[54, 96], f2[108, 150], and the
    /// TROQUEL_TOPE mate 0.875 in inside each post.
    /// </summary>
    public class SelectiveTopeFaceDrawingTests
    {
        private const string PostId = TestCatalogIds.Profiles.Posts.Standard;
        private const string BeamId = TestCatalogIds.Profiles.Beams.SelectiveThreeRivet;
        private const string TopeId = TestCatalogIds.Safety.Stops.Post;

        private static RackCatalog Catalog => JsonRackCatalogProvider.FromBaseDirectory().Load();

        private static SelectivePalletDesign Design(int fondos, SelectiveTopeFace face, bool shared = true, int topeFondo = -1, SafetySide side = SafetySide.Both, bool frontal = false, int frentes = 1)
        {
            var design = new SelectivePalletDesign
            {
                PostId = PostId, PostPeralte = 3.0, PalletTolerance = 4.0, VerticalClearance = 6.0,
                PalletDepth = 48.0, DepthCount = fondos
            };
            for (var f = 0; f < frentes; f++)
            {
                var bay = new SelectiveBayDesign { FloorBeam = true };
                bay.Levels.Add(new SelectiveCell
                {
                    Pallet = new Tarima { Frente = 40.0, Alto = 45.0 },
                    PalletCount = 2, BeamId = BeamId, BeamPeralte = 4.0
                });
                design.Bays.Add(bay);
            }

            var selection = new SelectiveSafetySelection
            {
                ElementId = TopeId, Quantity = 1, Side = side, TopeShared = shared, TopeFondo = topeFondo, TopeFrontal = frontal
            };
            selection.Tope.Face = face;
            design.SafetySelections.Add(selection);
            return design;
        }

        private static SelectiveRackSystem Rack(SelectivePalletDesign design) => new SelectiveGeometryResolver().Resolve(design, Catalog);

        private static IReadOnlyList<double> LateralXs(SelectiveRackSystem system)
            => new SelectiveLateralBuilder().Cortes(system, Catalog)
                .SelectMany(corte => corte.Largueros)
                .Where(instance => instance.Role == HeaderBlockRole.Tope)
                .Select(instance => System.Math.Round(instance.Insertion.X, 3))
                .Distinct().OrderBy(x => x).ToList();

        private static IReadOnlyList<(double X, bool Mirrored)> Planta(SelectiveRackSystem system)
            => new SelectivePlantaBuilder().Build(system, Catalog)
                .Where(instance => instance.Role == HeaderBlockRole.Tope)
                .Select(instance => (System.Math.Round(instance.Insertion.X, 3), instance.MirroredX))
                .Distinct().OrderBy(x => x.Item1).ToList();

        private static int Pieces(SelectiveRackSystem system)
            => SelectiveBomBuilder.Build(system, Catalog).Components
                .Where(component => component.Category == SelectiveBomBuilder.Tope)
                .Sum(component => component.Quantity);

        // INV-03: the lateral and the BOM follow the face.
        [Theory]
        [InlineData(1, SelectiveTopeFace.Left, "0.875")]
        [InlineData(1, SelectiveTopeFace.Right, "41.125")]
        [InlineData(1, SelectiveTopeFace.Both, "0.875,41.125")]
        [InlineData(2, SelectiveTopeFace.Left, "0.875")]
        [InlineData(2, SelectiveTopeFace.Right, "95.125")]
        [InlineData(3, SelectiveTopeFace.Left, "0.875")]
        [InlineData(3, SelectiveTopeFace.Right, "149.125")]
        public void The_lateral_and_the_bom_follow_the_face(int fondos, SelectiveTopeFace face, string expected)
        {
            var positions = expected.Split(',').Select(v => double.Parse(v, System.Globalization.CultureInfo.InvariantCulture)).ToList();
            var system = Rack(Design(fondos, face));

            Assert.Equal(positions, LateralXs(system));
            Assert.Equal(positions.Count, Pieces(system));

            // The planta, on the same X, with the left face mirrored and the right one not.
            Assert.Equal(positions.Select(x => (x, x < 1.0)).ToList(), Planta(system).Select(p => (p.X, p.Mirrored)).ToList());
        }

        // INV-03: the planta draws a face exactly where the model of before draws the same post (the left face: «Izquierda» with one
        // fondo; the right face: the last fondo with «Derecha»), mirror included.
        [Theory]
        [InlineData(2)]
        [InlineData(3)]
        public void The_planta_draws_a_face_where_the_model_of_before_draws_the_same_post(int fondos)
        {
            Assert.Equal(Planta(Rack(Design(1, SelectiveTopeFace.None, side: SafetySide.Left))),
                Planta(Rack(Design(fondos, SelectiveTopeFace.Left))));
            Assert.Equal(Planta(Rack(Design(fondos, SelectiveTopeFace.None, shared: false, topeFondo: fondos - 1, side: SafetySide.Right))),
                Planta(Rack(Design(fondos, SelectiveTopeFace.Right))));
        }

        // INV-03: a frente whose cells are off carries no tope; the other one follows the face.
        [Theory]
        [InlineData(2, SelectiveTopeFace.Left, 0.875)]
        [InlineData(2, SelectiveTopeFace.Right, 95.125)]
        [InlineData(3, SelectiveTopeFace.Left, 0.875)]
        public void An_off_cell_carries_no_tope_and_the_others_follow_the_face(int fondos, SelectiveTopeFace face, double x)
        {
            var one = Rack(Design(fondos, face));
            var design = Design(fondos, face, frentes: 2);
            for (var level = 0; level < 6; level++) design.SafetySelections[0].TopeOffCells.Add(new SelectiveGridCell { Frente = 1, Level = level });
            var two = Rack(design);

            Assert.Equal(new[] { x }, LateralXs(two));
            Assert.True(Pieces(one) > 0);
            Assert.Equal(Pieces(one), Pieces(two));
            Assert.Equal(2 * Pieces(one), Pieces(Rack(Design(fondos, face, frentes: 2))));
        }

        // INV-04: the frontal does not change — each fondo draws the same with a face as with the stored fields of before, and
        // nothing with «Ninguno».
        [Theory]
        [InlineData(2, SelectiveTopeFace.Left)]
        [InlineData(2, SelectiveTopeFace.Right)]
        [InlineData(3, SelectiveTopeFace.Left)]
        public void The_frontal_does_not_change(int fondos, SelectiveTopeFace face)
        {
            var before = Rack(Design(fondos, SelectiveTopeFace.None, frontal: true));
            var withFace = Rack(Design(fondos, face, frontal: true));
            for (var f = 0; f < fondos; f++)
            {
                Assert.Equal(Frontal(before, f), Frontal(withFace, f));
                Assert.NotEmpty(Frontal(withFace, f));
            }

            Assert.Empty(Frontal(Rack(Design(fondos, face, side: SafetySide.None, frontal: true)), 0));
        }

        private static IReadOnlyList<int> Frontal(SelectiveRackSystem system, int fondo)
            => SelectiveTopePlan.BuildFrontal(SelectiveDepthLayout.FondoSystemView(system, fondo), Catalog)
                .SelectMany(cell => cell.Topes.Select(t => cell.Frente * 100 + t.Level)).ToList();

        // INV-05: the face is copied and goes through the documents; «None» is not written.
        [Fact]
        public void The_face_is_copied_and_round_trips_and_none_is_not_written()
        {
            foreach (var face in new[] { SelectiveTopeFace.Left, SelectiveTopeFace.Right, SelectiveTopeFace.Both })
            {
                var design = Design(2, face);
                Assert.Equal(face, design.SafetySelections[0].DeepCopy().Tope.Face);

                var store = new SelectivePalletDesignStore();
                var json = store.Serialize(SelectivePalletDesignDocument.From(design, "id-73", "Rack I-73"));
                Assert.Contains("\"TopeFace\"", json);
                Assert.Equal(face, store.Deserialize(json).ToDomain().SafetySelections[0].Tope.Face);

                var project = new RackProjectStore().Serialize(RackProject.ForSelectiveRack(SelectivePalletDesignDocument.From(design, "id-73", "Rack I-73")));
                Assert.Contains("\"TopeFace\"", project);
                Assert.Equal(face, new RackProjectStore().Deserialize(project)!.SelectiveRack.ToDomain().SafetySelections[0].Tope.Face);
            }

            var none = Design(2, SelectiveTopeFace.None);
            Assert.DoesNotContain("TopeFace", new SelectivePalletDesignStore().Serialize(SelectivePalletDesignDocument.From(none, "id", "R")));
            Assert.DoesNotContain("TopeFace", new RackProjectStore().Serialize(RackProject.ForSelectiveRack(SelectivePalletDesignDocument.From(none, "id", "R"))));
        }

        // INV-05 (Proposal V2 §4, RECONSTRUCTED for an older build): a member this build does not know, inside a safety selection, does
        // not survive reading and saving again — the mechanism by which a build older than I-73 loses «TopeFace».
        [Fact]
        public void A_member_the_build_does_not_know_inside_a_selection_is_lost_when_saved_again()
        {
            var store = new SelectivePalletDesignStore();
            var json = store.Serialize(SelectivePalletDesignDocument.From(Design(2, SelectiveTopeFace.None), "id-73", "Rack I-73"));
            const string Marker = "\"TopeFondo\":";
            Assert.Contains(Marker, json);
            var foreign = json.Replace(Marker, "\"TopeFaceFromTheFuture\":2," + Marker);
            Assert.Contains("TopeFaceFromTheFuture", foreign);
            Assert.DoesNotContain("TopeFaceFromTheFuture", store.Serialize(store.Deserialize(foreign)));
        }

        // INV-05: a document without the member, or with a value out of range, reads «None» (the reading of before).
        [Theory]
        [InlineData(null)]
        [InlineData(0)]
        [InlineData(4)]
        [InlineData(-1)]
        public void A_document_without_a_valid_face_reads_none(int? stored)
        {
            var document = new SafetySelectionDocument { ElementId = TopeId, Quantity = 1, TopeFace = stored };
            Assert.Equal(SelectiveTopeFace.None, TopeSelectionDocument.ReadFrom(document).ToDomain().Face);
        }
    }
}
