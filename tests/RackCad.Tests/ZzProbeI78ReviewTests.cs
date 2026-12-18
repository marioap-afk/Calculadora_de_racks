using System.Collections.Generic;
using System.Linq;
using RackCad.Application.Catalogs;
using RackCad.Application.Drawing;
using RackCad.Application.Persistence;
using RackCad.Application.Systems.Selective;
using RackCad.Application.VentanaRackCad;
using RackCad.Domain.Systems.Selective;
using Xunit;
using Xunit.Abstractions;

namespace RackCad.Tests
{
    public class ZzProbeI78ReviewTests
    {
        private readonly ITestOutputHelper _out;
        public ZzProbeI78ReviewTests(ITestOutputHelper output) => _out = output;

        private static RackCatalog Catalog => JsonRackCatalogProvider.FromBaseDirectory().Load();

        [Fact]
        public void Probe_MarksOnOneSidedLevel()
        {
            var catalog = Catalog;
            var editor = SelectiveDraftEditor.CreateNew(catalog);
            var safety = editor.CopySafety().ToList();
            var tope = RackCadSafetyEdit.SetVariant(safety, catalog, SelectiveSafetyDefaults.TopeType, TestCatalogIds.Safety.Stops.Beam, RackCadSafetySystem.Selective, editor.FrontCount(0) + 1);
            tope.TopeFrontal = true;
            RackCadSafetyEdit.SetVariant(safety, catalog, SelectiveSafetyDefaults.ParrillaType, TestCatalogIds.Safety.Decks.Generic, RackCadSafetySystem.Selective, editor.FrontCount(0) + 1);
            editor.ReplaceSafety(safety);
            Assert.True(editor.Recompose(), editor.LastError);

            var cells = new List<SelectiveMatrixPosition>();
            for (var f = 0; f < editor.FrontCount(0); f++)
                for (var l = 0; l < editor.LevelCount(0, f); l++)
                    if (SelectiveSafetyView.IsCell(editor, f, l)) cells.Add(new SelectiveMatrixPosition(f, l));
            var target = cells[0];
            var before = SelectiveSafetyView.Marks(editor);
            _out.WriteLine($"before: tope={before.Tope(target.FrontIndex, target.LevelIndex)} parrilla={before.Parrilla(target.FrontIndex, target.LevelIndex)} topes={SelectiveSafetyView.Count(editor).Topes} parrillas={SelectiveSafetyView.Count(editor).Parrillas}");

            Assert.False(editor.SetBeamSides(new[] { target }, SelectiveBeamSides.Front).Refused);
            Assert.True(editor.Recompose(), editor.LastError);
            var after = SelectiveSafetyView.Marks(editor);
            _out.WriteLine($"after: tope={after.Tope(target.FrontIndex, target.LevelIndex)} parrilla={after.Parrilla(target.FrontIndex, target.LevelIndex)} topes={SelectiveSafetyView.Count(editor).Topes} parrillas={SelectiveSafetyView.Count(editor).Parrillas}");
        }

        [Fact]
        public void Probe_FloorCellInMixedSelection()
        {
            var catalog = Catalog;
            var editor = SelectiveDraftEditor.CreateNew(catalog);
            Assert.True(editor.Recompose(), editor.LastError);
            _out.WriteLine("floorBeam f0=" + editor.Front(0, 0).FloorBeam + " levels=" + editor.LevelCount(0, 0));
            var mixed = new[] { new SelectiveMatrixPosition(0, 0), new SelectiveMatrixPosition(0, 1) };
            Assert.False(editor.SetBeamSides(mixed, SelectiveBeamSides.Front).Refused);
            Assert.False(editor.SetBeamSides(new[] { new SelectiveMatrixPosition(0, 1) }, SelectiveBeamSides.Both).Refused);
            _out.WriteLine("floor cell sides=" + editor.Cell(0, 0, 0).BeamSides + " N2 sides=" + editor.Cell(0, 0, 1).BeamSides);
            var made = editor.MakeFrenteTemplate(new[] { 0 }, "t-f", "F", out _);
            _out.WriteLine("make frente template refused=" + made.Refused + " error=" + made.Error);
            Assert.True(editor.Recompose(), editor.LastError);
            var json = new SelectivePalletDesignStore().Serialize(SelectivePalletDesignDocument.From(editor.Design, "id", "A"));
            _out.WriteLine("json has BeamSides=" + json.Contains("\"BeamSides\""));
        }

        [Fact]
        public void Probe_DoubleDepthBom()
        {
            var catalog = Catalog;
            SelectivePalletDesign Design(SelectiveBeamSides f1Top)
            {
                var design = new SelectivePalletDesign
                {
                    PostId = TestCatalogIds.Profiles.Posts.Standard, PostPeralte = 3.0, PalletTolerance = 4.0, VerticalClearance = 6.0, PalletDepth = 48.0, DepthCount = 2
                };
                SelectiveBayDesign Bay(SelectiveBeamSides top)
                {
                    var bay = new SelectiveBayDesign();
                    for (var l = 0; l < 3; l++)
                        bay.Levels.Add(new SelectiveCell { Pallet = new Tarima { Frente = 40, Alto = 60 }, PalletCount = 2, BeamId = TestCatalogIds.Profiles.Beams.SelectiveThreeRivet, BeamPeralte = 4.0, BeamSides = l == 2 ? top : SelectiveBeamSides.Both });
                    return bay;
                }
                design.Bays.Add(Bay(SelectiveBeamSides.Both));
                design.Bays.Add(Bay(SelectiveBeamSides.Both));
                design.ExtraFondoBays.Add(new List<SelectiveBayDesign> { Bay(f1Top), Bay(f1Top) });
                return design;
            }

            int Beams(SelectivePalletDesign d) => SelectiveBomBuilder.Build(new SelectiveGeometryResolver().Resolve(d, catalog), catalog).Components.Where(c => c.Category == SelectiveBomBuilder.Beam).Sum(c => c.Quantity);
            _out.WriteLine("both=" + Beams(Design(SelectiveBeamSides.Both)) + " back=" + Beams(Design(SelectiveBeamSides.Back)) + " front=" + Beams(Design(SelectiveBeamSides.Front)));
            var sys = new SelectiveGeometryResolver().Resolve(Design(SelectiveBeamSides.Back), catalog);
            var lateralBeams = new SelectiveLateralBuilder().Cortes(sys, catalog).SelectMany(c => c.Largueros).Count(i => i.Role == HeaderBlockRole.Beam);
            var lateralBoth = new SelectiveLateralBuilder().Cortes(new SelectiveGeometryResolver().Resolve(Design(SelectiveBeamSides.Both), catalog), catalog).SelectMany(c => c.Largueros).Count(i => i.Role == HeaderBlockRole.Beam);
            _out.WriteLine("lateral beams both=" + lateralBoth + " back=" + lateralBeams);
            var planta = new SelectivePlantaBuilder().Build(sys, catalog).Count(i => i.Role == HeaderBlockRole.Beam);
            var plantaBoth = new SelectivePlantaBuilder().Build(new SelectiveGeometryResolver().Resolve(Design(SelectiveBeamSides.Both), catalog), catalog).Count(i => i.Role == HeaderBlockRole.Beam);
            _out.WriteLine("planta beams both=" + plantaBoth + " back(top level only)=" + planta);
        }
    }
}
