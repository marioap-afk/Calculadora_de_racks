using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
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
    }
}
