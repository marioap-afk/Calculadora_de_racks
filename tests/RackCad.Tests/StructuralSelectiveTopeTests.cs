using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using RackCad.Application.Catalogs;
using RackCad.Application.Drawing;
using RackCad.Application.RackFrames;
using RackCad.Application.Systems.Selective;
using RackCad.Application.VentanaRackCad;
using RackCad.Domain.RackFrames;
using RackCad.Domain.Systems.Selective;
using Xunit;

namespace RackCad.Tests
{
    /// <summary>
    /// I-72 A-11 — the TOPES of a Selectivo of structural cabeceras (H-6).
    /// <para>
    /// A structural Selectivo with topes chosen drew and counted the tope of the FORMED post, anchored as if its post
    /// were formed. The Owner had said that the tope of the structural cabecera is a piece of its own, with no block
    /// yet (decisions §25), and ordered «Sí, aplica ya H-6» (decisions §26): the rule A-10 gave the Push Back applies
    /// to the Selectivo too. Until that piece exists, a structural Selectivo places NO tope — none drawn, none counted
    /// — and the question is asked in one place, the plan of the topes.
    /// </para>
    /// <para>The formed rack keeps what it had; the variant, the cells and the measures the user chose are not touched.</para>
    /// </summary>
    public class StructuralSelectiveTopeTests
    {
        private const string FormedPost = TestCatalogIds.Profiles.Posts.Standard;
        private const string Round = "LARGUERO_ESCALON_TROQUEL_REDONDO"; // it bolts to a CPS post and hooks on a formed one
        private const string BeamTope = TestCatalogIds.Safety.Stops.Beam;
        private const string PostTope = TestCatalogIds.Safety.Stops.Post;
        private const string TopeType = SelectiveSafetyDefaults.TopeType;

        private static RackCatalog Catalog => JsonRackCatalogProvider.FromBaseDirectory().Load();

        private static SelectiveBayDesign Bay()
        {
            var bay = new SelectiveBayDesign { FloorBeam = true };
            for (var level = 0; level < 2; level++)
            {
                bay.Levels.Add(new SelectiveCell
                {
                    Pallet = new Tarima { Frente = 40.0, Alto = 45.0 }, PalletCount = 2, BeamId = Round, BeamPeralte = 4.0
                });
            }

            return bay;
        }

        /// <summary>Two fronts of two largueros in every fondo, with a tope chosen in every cell and «en la frontal» on.</summary>
        private static SelectiveRackSystem Rack(RackCatalog catalog, FrameConstruction construction, int fondos, bool shared, string topeId = BeamTope)
        {
            var design = new SelectivePalletDesign
            {
                PostId = construction == FrameConstruction.StructuralBolted ? StructuralHeaderFixtures.Post : FormedPost,
                PostPeralte = 3.0, PalletTolerance = 4.0, VerticalClearance = 6.0, PalletDepth = 48.0, DepthCount = fondos,
                HeaderConstruction = construction
            };
            design.Bays.Add(Bay());
            design.Bays.Add(Bay());
            for (var fondo = 1; fondo < fondos; fondo++)
            {
                design.SeparatorLengths.Add(8.0);
                design.ExtraFondoBays.Add(new List<SelectiveBayDesign> { Bay(), Bay() });
            }

            design.SafetySelections.Add(new SelectiveSafetySelection
            {
                ElementId = topeId, Quantity = 1, Side = SafetySide.Both, TopeShared = shared, TopeFondo = -1, TopeFrontal = true
            });

            var system = new SelectiveGeometryResolver().Resolve(design, catalog);
            Assert.Equal(construction, system.HeaderConstruction);
            Assert.Null(SelectiveStructuralBeams.BlockReason(system, catalog));
            return system;
        }

        private static int Topes(IEnumerable<HeaderBlockInstance> view) => view.Count(item => item.Role == HeaderBlockRole.Tope);

        /// <summary>The topes of the four outputs: the lateral cuts, the frontal of every fondo, the planta and the BOM.</summary>
        private static (int Lateral, int Frontal, int Planta, int Bom) Topes(SelectiveRackSystem system, RackCatalog catalog)
            => (Topes(new SelectiveLateralBuilder().Cortes(system, catalog).SelectMany(corte => corte.Largueros)),
                Enumerable.Range(0, SelectiveDepthLayout.Count(system))
                    .Sum(fondo => Topes(new SelectiveFrontalBuilder().Build(SelectiveDepthLayout.FondoSystemView(system, fondo), catalog))),
                Topes(new SelectivePlantaBuilder().Build(system, catalog)),
                BomTopes(system, catalog));

        private static int BomTopes(SelectiveRackSystem system, RackCatalog catalog)
            => SelectiveBomBuilder.Build(system, catalog).Components
                .Where(component => component.Category == SelectiveBomBuilder.Tope).Sum(component => component.Quantity);

        // ---- the structural rack: no tope, in the views nor in the BOM --------------------------------------------------

        [Theory]
        [InlineData(1, true, BeamTope)]
        [InlineData(2, true, BeamTope)]
        [InlineData(2, false, BeamTope)]
        [InlineData(3, false, BeamTope)]
        // I-72 A-15: the poste tope goes on a CPS post now (StructuralSelectivePosteTopeTests); the larguero tope still does not.
        public void AStructuralSelectivoDrawsNoTopeAndItsBomCountsNone(int fondos, bool shared, string topeId)
        {
            var catalog = Catalog;
            var system = Rack(catalog, FrameConstruction.StructuralBolted, fondos, shared, topeId);

            // H-6: with the same rack it drew and counted the tope of the formed post.
            Assert.Equal((0, 0, 0, 0), Topes(system, catalog));
            Assert.Empty(SelectiveTopePlan.Build(system, catalog));
            for (var fondo = 0; fondo < fondos; fondo++)
            {
                Assert.Empty(SelectiveTopePlan.BuildFrontal(SelectiveDepthLayout.FondoSystemView(system, fondo), catalog));
            }

            // The rest of the rack is still there: only the topes are out.
            Assert.NotEmpty(new SelectiveFrontalBuilder().Build(system, catalog));
            Assert.NotEmpty(SelectiveBomBuilder.Build(system, catalog).Components);
        }

        [Fact]
        public void TheAnswerIsTheOneOfTheRulesAndTheSelectionIsNotTouched()
        {
            var catalog = Catalog;
            var structural = Rack(catalog, FrameConstruction.StructuralBolted, fondos: 2, shared: false);
            var formed = Rack(catalog, FrameConstruction.Formed, fondos: 2, shared: false);

            // I-72 A-15: the answer is whether the chosen variant goes on the posts of the rack. The larguero tope of this rack does not
            // go on a CPS post; on a formed post every variant goes.
            Assert.False(SelectiveTopePlan.Available(structural, catalog));
            Assert.True(SelectiveTopePlan.Available(formed, catalog));
            Assert.False(SelectiveTopePlan.Fits(structural, catalog, BeamTope));
            Assert.True(SelectiveTopePlan.Fits(formed, catalog, BeamTope));

            // No system at all answers as a formed rack: what every caller before I-72 got.
            Assert.True(SelectiveTopePlan.Available(null, catalog));

            // The view of one fondo, which is what the frontal draws, answers as its rack.
            Assert.False(SelectiveTopePlan.Available(SelectiveDepthLayout.FondoSystemView(structural, 1), catalog));
            Assert.True(SelectiveTopePlan.Available(SelectiveDepthLayout.FondoSystemView(formed, 1), catalog));

            // The selection still says «a tope here»: what changed is that the rack has none to place.
            var selection = SelectiveSafetyFamilies.SelectedOfType(structural.SafetySelections, catalog.SafetyElements, TopeType);
            Assert.NotNull(selection);
            Assert.Equal(BeamTope, selection.ElementId);
            Assert.Equal(SafetySide.Both, selection.Side);
            Assert.True(selection.TopeFrontal);
            Assert.Empty(selection.TopeOffCells);
            Assert.NotEmpty(SelectiveSafetyPlacement.TopeSpots(selection, SelectiveDepthLayout.Count(structural)));
        }

        // ---- the formed rack keeps its topes ----------------------------------------------------------------------------

        [Theory]
        [InlineData(1, true, 12, 4, 4, 8)]
        [InlineData(2, true, 6, 8, 2, 4)]
        [InlineData(2, false, 12, 8, 4, 8)]
        public void TheFormedSelectivoKeepsItsTopes(int fondos, bool shared, int lateral, int frontal, int planta, int bom)
        {
            var catalog = Catalog;
            var system = Rack(catalog, FrameConstruction.Formed, fondos, shared);

            Assert.Equal((lateral, frontal, planta, bom), Topes(system, catalog));

            // The BOM counts the pieces of the plan: one per larguero of each loaded tramo of each spot.
            var planned = SelectiveTopePlan.Build(system, catalog)
                .Sum(spot => spot.Cells.Sum(cell => cell.Segments.Count * cell.LargueroYs.Count));
            Assert.Equal(bom, planned);
        }

        // ---- the draft of the window --------------------------------------------------------------------------------------

        private static SelectiveSafetySelection Tope(SelectiveDraftEditor editor) => SelectiveSafetyView.Selected(editor, TopeType);

        private static List<SelectiveMatrixPosition> LargueroCells(SelectiveDraftEditor editor)
        {
            var cells = new List<SelectiveMatrixPosition>();
            for (var front = 0; front < editor.FrontCount(0); front++)
            {
                for (var level = 0; level < editor.LevelCount(0, front); level++)
                {
                    if (SelectiveSafetyView.IsCell(editor, front, level)) cells.Add(new SelectiveMatrixPosition(front, level));
                }
            }

            return cells;
        }

        [Fact]
        public void TheDraftOfAStructuralSelectivoSaysItsTopeIsPendingAndKeepsWhatWasChosen()
        {
            var catalog = Catalog;
            var editor = SelectiveDraftEditor.CreateNew(catalog);
            var formedPost = editor.PostId;

            // A tope in every larguero but one, with a saque of its own and «en la frontal» on.
            var safety = editor.CopySafety().ToList();
            var chosen = RackCadSafetyEdit.SetVariant(safety, catalog, TopeType, BeamTope, RackCadSafetySystem.Selective, editor.FrontCount(0) + 1);
            chosen.TopeSaque = 5.0;
            chosen.TopeFrontal = true;
            editor.ReplaceSafety(safety);
            Assert.True(editor.Recompose(), editor.LastError);
            var cells = LargueroCells(editor);
            Assert.True(cells.Count > 2);
            var off = cells[0];
            Assert.Null(SelectiveSafetyView.WriteTope(editor, new[] { off }, on: false).Error);
            Assert.True(editor.Recompose(), editor.LastError);

            Assert.True(SelectiveSafetyView.TopeAvailable(editor));
            Assert.Equal(string.Empty, SelectiveSafetyView.TopePendingNotice(editor));
            var formedMarks = SelectiveSafetyView.Marks(editor);
            Assert.Equal(SelectiveSafetyMark.Off, formedMarks.Tope(off.FrontIndex, off.LevelIndex));
            Assert.All(cells.Skip(1), cell => Assert.Equal(SelectiveSafetyMark.On, formedMarks.Tope(cell.FrontIndex, cell.LevelIndex)));
            var formedStates = cells.Select(cell => formedMarks.StateOf(0, cell.FrontIndex, cell.LevelIndex)).ToList();
            var formedTopes = SelectiveSafetyView.Count(editor).Topes;
            Assert.True(formedTopes > 0);
            var formedCells = SelectiveSafetyView.CellsOn(editor, TopeType);
            Assert.Equal((cells.Count - 1, cells.Count), formedCells);

            editor.HeaderConstruction = FrameConstruction.StructuralBolted;
            editor.PostId = StructuralHeaderFixtures.Post;
            Assert.True(editor.Recompose(), editor.LastError);

            Assert.Equal(FrameConstruction.StructuralBolted, editor.System.HeaderConstruction);
            Assert.Null(editor.OutputBlockReason);
            Assert.False(SelectiveSafetyView.TopeAvailable(editor));
            Assert.Equal(
                "La variante «Larguero tope de 3» no va en una cabecera estructural: este rack no dibuja ni cuenta topes. Elige «Poste tope de 3 x 1 5/8».",
                SelectiveSafetyView.TopePendingNotice(editor)); // I-72 A-15

            // Nothing is placed: the BOM counts none and no cell of the matrix shows the mark.
            Assert.Equal(0, SelectiveSafetyView.Count(editor).Topes);
            var structuralMarks = SelectiveSafetyView.Marks(editor);
            Assert.All(cells, cell => Assert.Equal(SelectiveSafetyMark.None, structuralMarks.Tope(cell.FrontIndex, cell.LevelIndex)));

            // What the user chose is all there: the variant, its measures, the cells, and what «Modificada» compares.
            var kept = Tope(editor);
            Assert.Equal(BeamTope, kept.ElementId);
            Assert.Equal(5.0, kept.TopeSaque);
            Assert.True(kept.TopeFrontal);
            Assert.Equal(formedCells, SelectiveSafetyView.CellsOn(editor, TopeType));
            Assert.Equal(formedStates, cells.Select(cell => structuralMarks.StateOf(0, cell.FrontIndex, cell.LevelIndex)).ToList());
            Assert.False(SelectiveSafetyView.Tope(editor, off.FrontIndex, off.LevelIndex));
            Assert.True(SelectiveSafetyView.Tope(editor, cells[1].FrontIndex, cells[1].LevelIndex));

            // And it can still be edited: a second cell goes off while the rack is structural.
            Assert.Null(SelectiveSafetyView.WriteTope(editor, new[] { cells[1] }, on: false).Error);
            Assert.True(editor.Recompose(), editor.LastError);
            Assert.Equal((cells.Count - 2, cells.Count), SelectiveSafetyView.CellsOn(editor, TopeType));
            Assert.Equal(0, SelectiveSafetyView.Count(editor).Topes);

            // Back to formed cabeceras: the topes are back, as they were left.
            editor.HeaderConstruction = FrameConstruction.Formed;
            editor.PostId = formedPost;
            Assert.True(editor.Recompose(), editor.LastError);

            Assert.True(SelectiveSafetyView.TopeAvailable(editor));
            Assert.Equal(string.Empty, SelectiveSafetyView.TopePendingNotice(editor));
            var backMarks = SelectiveSafetyView.Marks(editor);
            Assert.All(cells.Take(2), cell => Assert.Equal(SelectiveSafetyMark.Off, backMarks.Tope(cell.FrontIndex, cell.LevelIndex)));
            Assert.All(cells.Skip(2), cell => Assert.Equal(SelectiveSafetyMark.On, backMarks.Tope(cell.FrontIndex, cell.LevelIndex)));
            var backTopes = SelectiveSafetyView.Count(editor).Topes;
            Assert.True(backTopes > 0 && backTopes < formedTopes);
            Assert.Equal(5.0, Tope(editor).TopeSaque);
        }

        [Fact]
        public void BeforeAValidRecompositionTheWindowHasNothingToSayAboutTheTope()
        {
            Assert.True(SelectiveSafetyView.TopeAvailable(null));
            Assert.Equal(string.Empty, SelectiveSafetyView.TopePendingNotice(null));
            Assert.Contains("cabecera estructural", SelectiveSafetyView.TopeNotFitText("V", new[] { "W" }));
            Assert.Contains("no dibuja ni cuenta topes", SelectiveSafetyView.TopeNotFitText("V", new[] { "W" }));
        }

        // ---- one authority ------------------------------------------------------------------------------------------------

        [Fact]
        public void OnlyThePlanOfTheTopesResolvesWhereATopeGoesAndWhetherTheRackHasOne()
        {
            var selective = Path.Combine(Application(), "Systems", "Selective");
            var files = Directory.EnumerateFiles(selective, "*.cs", SearchOption.AllDirectories)
                .Select(file => (Name: Path.GetFileName(file), Code: Code(file)))
                .ToList();

            // The spots of the topes are resolved by the plan alone (their rule lives in SelectiveSafetyPlacement).
            Assert.Equal(
                new[] { "SelectiveSafetyPlacement.cs", "SelectiveTopePlan.cs" },
                files.Where(file => file.Code.Contains("TopeSpots(", StringComparison.Ordinal)).Select(file => file.Name).OrderBy(name => name, StringComparer.Ordinal));

            // Whether the rack has a tope to place, and by which point of the piece it lands, is asked by the plan alone (I-72 A-15:
            // the point of the tope on a CPS post; the rear tope of the Push Back is no longer the Selectivo's question).
            Assert.Equal(
                new[] { "SelectiveTopePlan.cs" },
                files.Where(file => file.Code.Contains("SelectiveTopePieceMatePoint", StringComparison.Ordinal)).Select(file => file.Name));
            Assert.Empty(files.Where(file => file.Code.Contains("HasRearTope", StringComparison.Ordinal)).Select(file => file.Name));

            // Whoever places a tope or counts one does it from a plan of SelectiveTopePlan.
            var plan = new Regex(@"SelectiveTopePlan\.(Build|BuildFrontal)\(", RegexOptions.Compiled);
            var placers = files
                .Where(file => file.Name != "SelectiveTopePlacement.cs")
                .Where(file => file.Code.Contains("SelectiveTopePlacement.Tope(", StringComparison.Ordinal)
                               || Regex.IsMatch(file.Code, @"Category\s*=\s*Tope\b"))
                .ToList();
            Assert.Equal(
                new[] { "SelectiveBomBuilder.cs", "SelectiveFrontalBuilder.cs", "SelectiveLateralBuilder.cs", "SelectivePlantaBuilder.cs" },
                placers.Select(file => file.Name).OrderBy(name => name, StringComparer.Ordinal));
            Assert.All(placers, file => Assert.True(plan.IsMatch(file.Code), file.Name + " coloca o cuenta un tope sin el plan de topes."));
        }

        private static string Application()
        {
            var directory = new DirectoryInfo(AppContext.BaseDirectory);
            while (directory != null && !File.Exists(Path.Combine(directory.FullName, "RackCad.sln")))
            {
                directory = directory.Parent;
            }

            Assert.NotNull(directory);
            return Path.Combine(directory.FullName, "src", "RackCad.Application");
        }

        private static string Code(string file)
            => Regex.Replace(
                Regex.Replace(File.ReadAllText(file), @"/\*.*?\*/", string.Empty, RegexOptions.Singleline), @"//[^\r\n]*", string.Empty);
    }
}
