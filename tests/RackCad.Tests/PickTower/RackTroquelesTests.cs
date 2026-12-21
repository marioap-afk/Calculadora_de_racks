using System;
using System.IO;
using System.Linq;
using System.Text;
using RackCad.Application.Bom;
using RackCad.Application.Catalogs;
using RackCad.Application.Catalogs.Validation;
using RackCad.Application.RackFrames;
using RackCad.Application.Systems.PickTower;
using RackCad.Domain.RackFrames;
using RackCad.Domain.Systems.PickTower;
using Xunit;

namespace RackCad.Tests
{
    /// <summary>
    /// I-79 (Lote 11, ADR-0082): the troquel of the post decides its largueros, and the catalog says both. The omega post of round troquel and the largueros
    /// of its ménsula are not in the catalog yet: here their rows are added to a copy of its files, as <c>docs/guias/piezas-troquel-redondo.md</c> tells, and
    /// the tower takes them with no change of the program.
    /// </summary>
    public class RackTroquelesTests
    {
        private const string Omega = "POSTE_OMEGA_ATORNILLABLE_CON_TROQUEL_GOTA_DE_AGUA";
        private const string RoundOmega = "POSTE_OMEGA_ATORNILLABLE_CON_TROQUEL_REDONDO";
        private const string RoundEscalon = "LARGUERO_ESCALON_TROQUEL_REDONDO";
        private const string RoundAngle = "LARGUERO_ESCALON_CON_ANGULO_TROQUEL_REDONDO";

        private static RackCatalog Catalog => PickTowerTestKit.Catalog;

        // The catalog of the repository with the rows the Owner will add: the post, with the points of the one of today but its first round hole, and the
        // larguero with an angle, with the ones of the escalón of round troquel and the rest point of its angle (Lote 12), as the tables of the Owner have them.
        private static RackCatalog WithTheNewPieces(string perforacion, string postId = RoundOmega) => PickTowerTestKit.Load(folder =>
        {
            string Path_(string name) => Path.Combine(folder, name);
            string[] Found() => CatalogValidator.ValidateDirectory(folder).Issues.Select(issue => issue.ToString()).ToArray();
            var before = Found();
            void Add(string name, params string[] rows) => File.AppendAllText(Path_(name), "\r\n" + string.Join("\r\n", rows) + "\r\n", Encoding.Latin1);
            string[] Like(string name, string id, string other, Func<string, string> change = null) => File.ReadAllLines(Path_(name), Encoding.Latin1)
                .Where(row => row.StartsWith(id + ",", StringComparison.Ordinal)).Select(row => (change ?? (one => one))(row.Replace(id, other, StringComparison.Ordinal))).ToArray();

            Add("secciones.csv",
                "POSTE," + postId + ",Poste omega atornillable con troquel redondo,,OMEGA,,,3,,0.0747,in,14,,,,,,,,,,,," + perforacion + ",,",
                "LARGUERO," + RoundAngle + ",Larguero escalón con ángulo troquel redondo,,Larguero,3;3.5;4;4.5;5;5.5;6,MENSULA_TROQUEL_REDONDO_CAL_10,,,,,,,,,,,,,,,,,,,");
            foreach (var (id, other) in new[] { (Omega, postId), (RoundEscalon, RoundAngle) }) Add("blocks.csv", Like("blocks.csv", id, other));
            Add("connection-layout.csv", Like("connection-layout.csv", Omega, postId, row => row.Contains("TROQUEL_LARGUERO,FRONTAL", StringComparison.Ordinal) ? row.Replace("0.6053", "0.875", StringComparison.Ordinal) : row));
            Add("connection-layout.csv", Like("connection-layout.csv", RoundEscalon, RoundAngle));
            Add("connection-layout.csv", RoundAngle + ",APOYO_ANGULO,LATERAL,0.0529,0,,5.1875,0,", RoundAngle + ",APOYO_ANGULO,PLANTA,0.0375,0,,0.98,0,");

            // The validator of the catalog finds nothing in the new rows that it did not find before.
            Assert.Empty(Found().Except(before));
        });

        [Fact]
        public void EachPostAndEachLargueroOfTheCatalogSaysItsTroquel()
        {
            Assert.Equal(RackTroquel.GotaDeAgua, RackTroqueles.OfPost(Catalog, Omega));
            Assert.NotEmpty(Catalog.StructuralPostProfiles);
            Assert.All(Catalog.StructuralPostProfiles, post => Assert.Equal(RackTroquel.Redondo, RackTroqueles.OfPost(Catalog, post.Id)));
            Assert.Equal((RackTroquel.Unknown, RackTroquel.Unknown, RackTroquel.Unknown),
                (RackTroqueles.OfPost(Catalog, "NO_ESTA"), RackTroqueles.OfPost(Catalog, null), RackTroqueles.OfPost(null, Omega)));

            Assert.Equal(new[]
                {
                    "LARGUERO_ESCALON_CAL14_3_REMACHES", "LARGUERO_ESCALON_CON_ANGULO_3_REMACHES", "LARGUERO_ESCALON_INVERTIDO_CAL14_3_REMACHES",
                    "LARGUERO_ESCALON_INVERTIDO_CON_ANGULO_3_REMACHES", "LARGUERO_TUBO_1_9_3_REMACHES",
                }, RackTroqueles.BeamsFor(Catalog, RackTroquel.GotaDeAgua).Select(beam => beam.Id).OrderBy(id => id, StringComparer.Ordinal));
            Assert.Equal(new[] { RoundEscalon }, RackTroqueles.BeamsFor(Catalog, RackTroquel.Redondo).Select(beam => beam.Id)); // not the C6 of the bed of a Dinámico
            Assert.Equal(RackTroquel.Redondo, RackTroqueles.OfBeam(Catalog, "LARGUERO_IN_OUT_C6"));
            Assert.Equal(RackTroquel.Unknown, RackTroqueles.OfBeam(Catalog, "LARGUERO_ESCALON_INFINITO"));
            Assert.Empty(RackTroqueles.BeamsFor(Catalog, RackTroquel.Unknown));

            // Its pitch is the one each construction already had.
            Assert.Equal((HeaderConstructionRules.For(FrameConstruction.Formed).PostPitch, HeaderConstructionRules.For(FrameConstruction.StructuralBolted).PostPitch),
                (RackTroqueles.PitchOf(RackTroquel.GotaDeAgua), RackTroqueles.PitchOf(RackTroquel.Redondo)));
        }

        [Theory]
        [InlineData("LARGUERO_ESCALON_CAL14_3_REMACHES", RackLargueroShape.Escalon)]
        [InlineData("LARGUERO_ESCALON_INVERTIDO_TROQUEL_REDONDO", RackLargueroShape.EscalonInvertido)]
        [InlineData(RoundAngle, RackLargueroShape.EscalonConAngulo)]
        [InlineData("LARGUERO_ESCALON_INVERTIDO_CON_ANGULO_TROQUEL_REDONDO", RackLargueroShape.EscalonInvertidoConAngulo)]
        [InlineData("LARGUERO_TUBO_1_9_TROQUEL_REDONDO", RackLargueroShape.Tubo)]
        [InlineData("LARGUERO_ESCALON_TOPE_DE_3", RackLargueroShape.Other)]
        [InlineData("LARGUERO_IN_OUT_C6", RackLargueroShape.Other)]
        [InlineData(null, RackLargueroShape.Other)]
        public void TheWordsOfItsIdAreItsShape(string id, RackLargueroShape shape) => Assert.Equal(shape, RackTroqueles.ShapeOf(id));

        [Theory]
        [InlineData("REDONDO", "POSTE_OMEGA_NUEVO", RackTroquel.Redondo)]
        [InlineData("Troquel redondo", "POSTE_OMEGA_NUEVO", RackTroquel.Redondo)]
        [InlineData("GOTA DE AGUA", RoundOmega, RackTroquel.GotaDeAgua)]
        [InlineData("", RoundOmega, RackTroquel.Redondo)] // empty, by its id
        [InlineData("", "POSTE_OMEGA_NUEVO", RackTroquel.GotaDeAgua)]
        public void TheColumnOfThePostRulesOverItsId(string perforacion, string id, RackTroquel expected) =>
            Assert.Equal(expected, RackTroqueles.OfPost(WithTheNewPieces(perforacion, id), id));

        [Fact]
        public void AnOmegaPostOfRoundTroquelTakesItsLarguerosByItself()
        {
            var catalog = WithTheNewPieces("REDONDO");
            var formed = PickTowerEditing.WithConstruction(PickTowerExample.Create(), FrameConstruction.Formed);

            // It is offered, and the tower with it hangs its floors every 4 in from its first hole, with the largueros of its ménsula.
            Assert.Contains(PickTowerPosts.For(formed, catalog), post => post.Id == RoundOmega);
            var rack = PickTowerEditing.WithPost(formed, RoundOmega);
            var plans = new PickTowerPlans(rack, catalog);
            Assert.DoesNotContain(plans.Issues, issue => issue.IsError);
            Assert.Equal((RoundOmega, RackTroquel.Redondo, RoundEscalon, RoundAngle), (plans.Floors.PostId, plans.Floors.Troquel, plans.Floors.Edge.Id, plans.Floors.Inner.Id));
            Assert.Equal(0.875 + 27 * 4, plans.Floors.Stretches[0].Elevation, 6);
            var posts = PickTowerBom.Build(plans).Components.SelectMany(one => one.Pieces).Select(line => line.ProfileId).ToHashSet();
            Assert.Contains(RoundOmega, posts);
            Assert.DoesNotContain(Omega, posts);
            Assert.Contains(PickTowerViews.Build(plans, new PickTowerViewKey(PickTowerViewKind.Section, 7)).Plan.Flatten().Instances, piece => piece.BlockName == RoundOmega + "_LATERAL");
            Assert.Contains(PickTowerViews.Build(plans, new PickTowerViewKey(PickTowerViewKind.Section, 7)).Plan.Flatten().Instances, piece => piece.BlockName == RoundAngle + "_LATERAL");

            // Its beds still hang every 2 in, as the ones of the engines of the other systems, and the tower says so; one with no beds has nothing to say.
            Assert.Equal("Poste: los troqueles de «Poste omega atornillable con troquel redondo» van cada 4\", y las camas todavía se cuelgan cada 2\": revisa la altura de sus largueros antes de "
                + "fabricar. Los pisos de los pasillos sí siguen el troquel.", Assert.Single(plans.Issues).Text);
            var aisles = PickTowerEditing.WithUse(rack, Enumerable.Range(1, rack.Fronts.Count), PickTowerFrontUse.Aisle) with { CrossTunnels = Array.Empty<PickTowerCrossTunnel>() };
            Assert.Empty(new PickTowerPlans(aisles, catalog).Issues);

            // A structural tower takes the new larguero too, and a formed one that did not choose the new post stays with the one it had.
            Assert.Equal(RoundAngle, new PickTowerPlans(PickTowerExample.Create(), catalog).Floors.Inner.Id);
            var before = new PickTowerPlans(formed, catalog).Floors;
            Assert.Equal((Omega, RackTroquel.GotaDeAgua, "LARGUERO_ESCALON_CON_ANGULO_3_REMACHES"), (before.PostId, before.Troquel, before.Inner.Id));

            // Saved with it and opened in a computer whose catalog has no such post, it says so.
            Assert.Equal("El poste «" + RoundOmega + "» no está en el catálogo para una cabecera formada: elige otro en «Poste».",
                new PickTowerPlans(rack, Catalog).Issues.First(issue => issue.IsError).Text);
            Assert.Null(PickTowerEditing.WithConstruction(rack, FrameConstruction.StructuralBolted).PostId);
        }

        [Fact]
        public void TheThreeInchChannelCanBeChosenToday()
        {
            var id = Catalog.StructuralPostProfiles.Single(post => post.Width == 3).Id;
            var plans = new PickTowerPlans(PickTowerEditing.WithPost(PickTowerExample.Create(), id), Catalog);
            Assert.Equal(new[] { "no tiene dónde apoyar los entrepaños" }, plans.Issues.Select(issue => issue.Text.Contains("no tiene dónde apoyar los entrepaños", StringComparison.Ordinal)
                ? "no tiene dónde apoyar los entrepaños" : issue.Text)); // the round troquel has no larguero with an angle yet (Lote 12)
            Assert.Equal(id, plans.Floors.PostId);
            var posts = PickTowerBom.Build(plans).Components.SelectMany(one => one.Pieces).Where(line => line.Category == BomBuilder.Post).ToList();
            Assert.NotEmpty(posts);
            Assert.All(posts, line => Assert.Equal(id, line.ProfileId));
        }
    }
}
