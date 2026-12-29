using System.Collections.Generic;
using System.Linq;
using RackCad.Application.Catalogs;
using RackCad.Application.Drawing;
using RackCad.Application.Persistence;
using RackCad.Application.Systems.Selective;
using RackCad.Application.VentanaRackCad;
using RackCad.Domain.Systems.Selective;
using RackCad.Domain.Systems.Shared;
using Xunit;

namespace RackCad.Tests
{
    /// <summary>
    /// ID2: with «Mostrar tarimas» on, a cell (fondo, front, level) can be left without its pallets in the drawing, for example the first
    /// position of a front that is a bridge. It is only the visual reference: the geometry, the BOM and the places of pallet stay the same.
    /// </summary>
    public class SelectiveHiddenPalletsTests
    {
        private const string Beam = TestCatalogIds.Profiles.Beams.SelectiveThreeRivet;

        private static RackCatalog Catalog => JsonRackCatalogProvider.FromBaseDirectory().Load();

        // 2 fronts x 3 cells of 2 pallets: N1 on the floor, N2 and N3 on largueros.
        private static SelectivePalletDesign Design(int fondos = 1, bool floorBeam = false)
        {
            var design = new SelectivePalletDesign
            {
                PostId = TestCatalogIds.Profiles.Posts.Standard, PostPeralte = 3.0, PalletTolerance = 4.0, VerticalClearance = 6.0,
                PalletDepth = 48.0, DepthCount = fondos, DrawPallets = true
            };
            for (var b = 0; b < 2; b++) design.Bays.Add(Bay(floorBeam));
            for (var k = 1; k < fondos; k++) design.ExtraFondoBays.Add(new List<SelectiveBayDesign> { Bay(floorBeam), Bay(floorBeam) });
            return design;
        }

        private static SelectiveBayDesign Bay(bool floorBeam)
        {
            var bay = new SelectiveBayDesign { FloorBeam = floorBeam };
            for (var l = 0; l < 3; l++)
                bay.Levels.Add(new SelectiveCell { Pallet = new Tarima { Frente = 40, Alto = 60 }, PalletCount = 2, BeamId = Beam, BeamPeralte = 4.0 });
            return bay;
        }

        private static SelectiveRackSystem Resolve(SelectivePalletDesign design) => new SelectiveGeometryResolver().Resolve(design, Catalog);

        private static List<HeaderBlockInstance> Pallets(IEnumerable<HeaderBlockInstance> instances) => instances.Where(i => i.Role == HeaderBlockRole.Pallet).ToList();

        private static List<HeaderBlockInstance> Frontal(SelectiveRackSystem system) => Pallets(new SelectiveFrontalBuilder().Build(system, Catalog));

        private static List<HeaderBlockInstance> Lateral(SelectiveRackSystem system, int post)
            => Pallets(new SelectiveLateralBuilder().Cortes(system, Catalog).Single(c => c.PostIndex == post).Largueros);

        [Theory]
        [InlineData(false)]
        [InlineData(true)]
        public void Frontal_TheFirstPositionOfAFront_CanBeLeftFree(bool floorBeam)
        {
            var design = Design(floorBeam: floorBeam);
            Assert.Equal(12, Frontal(Resolve(design)).Count);
            var bottom = Frontal(Resolve(design)).Min(p => p.Insertion.Y);

            design.Bays[0].Levels[0].HidePallets = true;
            var pallets = Frontal(Resolve(design));

            Assert.Equal(10, pallets.Count);
            Assert.Equal(2, pallets.Count(p => System.Math.Abs(p.Insertion.Y - bottom) < 1e-6)); // the other front keeps its first position
        }

        [Fact]
        public void Frontal_AnUpperLevel_AndAHalfFront_CanBeLeftFree()
        {
            var design = Design();
            design.Bays[1].Levels[2].HidePallets = true;
            Assert.Equal(10, Frontal(Resolve(design)).Count);

            var split = Design();
            split.Bays[0].Segments.Add(new SelectiveSegment { Length = 42.0, Loaded = true });
            split.Bays[0].Segments.Add(new SelectiveSegment { Loaded = false });
            var before = Frontal(Resolve(split)).Count;
            split.Bays[0].Levels[0].HidePallets = true;
            Assert.Equal(before - 1, Frontal(Resolve(split)).Count); // the only loaded tramo holds one pallet
        }

        [Fact]
        public void EachFondo_HasItsOwn()
        {
            var design = Design(fondos: 2);
            design.ExtraFondoBays[0][0].Levels[0].HidePallets = true;
            var system = Resolve(design);

            Assert.Equal(12, Frontal(SelectiveDepthLayout.FondoSystemView(system, 0)).Count);
            Assert.Equal(10, Frontal(SelectiveDepthLayout.FondoSystemView(system, 1)).Count);
            Assert.Equal(6, Lateral(Resolve(Design(fondos: 2)), 0).Count);
            Assert.Equal(5, Lateral(system, 0).Count);
        }

        [Fact]
        public void Lateral_ShowsThePalletOfTheNeighbour_AndNoneWhenBothFrontsAreFree()
        {
            var design = Design();
            design.Bays[0].Levels[0].HidePallets = true;
            design.Bays[0].Levels[2].HidePallets = true;
            var system = Resolve(design);
            Assert.Single(Lateral(system, 0));          // only front 1 arrives at the first post
            Assert.Equal(3, Lateral(system, 1).Count);  // front 2 has them all
            Assert.Equal(3, Lateral(system, 2).Count);

            design.Bays[1].Levels[0].HidePallets = true;
            design.Bays[1].Levels[2].HidePallets = true;
            Assert.Single(Lateral(Resolve(design), 1));
        }

        [Fact]
        public void TheRest_TheBom_AndThePlaces_DoNotChange()
        {
            var catalog = Catalog;
            var plain = Resolve(Design(fondos: 2));
            var hiddenDesign = Design(fondos: 2);
            foreach (var cell in hiddenDesign.Bays.SelectMany(b => b.Levels)) cell.HidePallets = true;
            var hidden = Resolve(hiddenDesign);

            static IEnumerable<string> Rest(SelectiveRackSystem system, RackCatalog catalog)
                => new SelectiveFrontalBuilder().Build(system, catalog)
                    .Concat(new SelectiveLateralBuilder().Cortes(system, catalog).SelectMany(c => c.Largueros))
                    .Where(i => i.Role != HeaderBlockRole.Pallet)
                    .Select(i => i.Role + "|" + i.PieceId + "|" + i.Insertion.X + "|" + i.Insertion.Y + "|" + i.MirroredX);
            Assert.Empty(Frontal(hidden));
            Assert.Equal(Rest(plain, catalog), Rest(hidden, catalog));

            static IEnumerable<(string, string, int)> Bom(SelectiveRackSystem system, RackCatalog catalog)
                => SelectiveBomBuilder.Build(system, catalog).Lines.Select(l => (l.Category, l.ProfileId, l.Quantity));
            Assert.NotEmpty(Bom(plain, catalog));
            Assert.Equal(Bom(plain, catalog), Bom(hidden, catalog));

            static int Places(SelectiveRackSystem system) => system.Bays.SelectMany(b => SelectiveFrontalBuilder.PalletRows(b, 0.0, 0.0)).Sum(r => r.Count);
            Assert.Equal(12, Places(plain));
            Assert.Equal(12, Places(hidden));
        }

        [Fact]
        public void Document_RoundTripsIt_AndWritesNothingWhenEveryPalletIsDrawn()
        {
            var store = new SelectivePalletDesignStore();
            Assert.DoesNotContain("HidePallets", store.Serialize(SelectivePalletDesignDocument.From(Design(), "id", "A")));

            var design = Design(fondos: 2);
            design.Bays[0].Levels[0].HidePallets = true;
            design.ExtraFondoBays[0][1].Levels[2].HidePallets = true;
            var read = store.Deserialize(store.Serialize(SelectivePalletDesignDocument.From(design, "id", "A"))).ToDomain();

            Assert.Equal(new[] { true, false, false, false, false, false }, read.Bays.SelectMany(b => b.Levels).Select(c => c.HidePallets));
            Assert.Equal(new[] { false, false, false, false, false, true }, read.ExtraFondoBays[0].SelectMany(b => b.Levels).Select(c => c.HidePallets));
        }

        [Fact]
        public void EditorState_RoundTripsIt_AndTheClassicCellEditorKeepsIt()
        {
            var design = Design();
            design.Bays[1].Levels[0].HidePallets = true;
            var matrix = new SelectiveEditorState { DefaultBeamId = Beam }.FondoMatrixFromDesignBays(design.Bays, out _);
            var rebuilt = SelectiveEditorState.BuildBayDesigns(matrix);
            Assert.Equal(new[] { false, false, false, true, false, false }, rebuilt.SelectMany(b => b.Levels).Select(c => c.HidePallets));

            matrix.Bays[1][0].CopyFrom(new SelectiveEditorCell { Frente = 48, BeamId = Beam });
            Assert.True(matrix.Bays[1][0].HidePallets);
        }

        [Fact]
        public void DraftEditor_WritesTheChosenCells_AlsoInALevelTemplate_WhichStaysLinked()
        {
            var editor = new SelectiveDraftEditor(Catalog);
            editor.Recompose();
            var cell = new[] { new SelectiveMatrixPosition(0, 1) };
            Assert.False(editor.MakeNivelTemplate(cell, "t", "Nivel A", out _).Refused);

            var edit = editor.SetPalletsDrawn(cell.Append(new SelectiveMatrixPosition(0, 0)), false);
            Assert.False(edit.Refused, edit.Error);
            Assert.Equal(2, edit.Written);
            Assert.True(editor.Recompose(), editor.LastError);
            Assert.Equal(new[] { true, true }, editor.Design.Bays[0].Levels.Take(2).Select(c => c.HidePallets));
            Assert.False(editor.Design.Bays[1].Levels[0].HidePallets);
            Assert.NotNull(SelectiveSystemTemplates.NivelOf(editor.Design, editor.Design.Bays[0], editor.Design.Bays[0].Levels[1]));

            Assert.False(editor.SetPalletsDrawn(cell, true).Refused);
            Assert.False(editor.Cell(0, 0, 1).HidePallets);
        }

        [Fact]
        public void GivingATemplate_KeepsWhichPalletsAreDrawn()
        {
            var design = Design();
            var frente = new DrawingSystemTemplate { Id = "f", Name = "F", Kind = DrawingSystemTemplateKind.Frente };
            design.Bays[0].FloorBeamRiseOverride = frente.FloorBeamRise;
            foreach (var level in design.Bays[0].Levels) frente.Levels.Add(SelectiveSystemTemplates.CopyLevel(level));
            design.Bays[0].Levels[0].HidePallets = true;

            Assert.True(SelectiveSystemTemplates.Holds(frente, design.Bays[0])); // which pallets are drawn is not what a template gives
            SelectiveSystemTemplates.Give(frente, design.Bays[0]);
            Assert.Equal(new[] { true, false, false }, design.Bays[0].Levels.Select(c => c.HidePallets));

            var state = new SelectiveEditorState { DefaultBeamId = Beam };
            var matrix = state.FondoMatrixFromDesignBays(design.Bays, out _);
            state.RestoreWorkingFrom(matrix);
            Assert.True(state.GiveFrente(0, 0, frente));
            Assert.True(state.Bays[0][0].HidePallets);
            var nivel = new DrawingSystemTemplate { Id = "n", Name = "N", Kind = DrawingSystemTemplateKind.Nivel };
            nivel.Levels.Add(SelectiveSystemTemplates.CopyLevel(design.Bays[0].Levels[1]));
            Assert.True(state.GiveNivel(0, 0, 0, nivel));
            Assert.True(state.Bays[0][0].HidePallets);
        }
    }
}
