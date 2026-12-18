using System.Collections.Generic;
using System.Linq;
using RackCad.Application.Catalogs;
using RackCad.Application.Drawing;
using RackCad.Application.Persistence;
using RackCad.Application.ProjectVariables;
using RackCad.Application.Systems.Selective;
using RackCad.Application.VentanaRackCad;
using RackCad.Domain.Systems.Selective;
using RackCad.Domain.Systems.Shared;
using Xunit;
using static RackCad.Tests.PostPeralteCommitFixture;

namespace RackCad.Tests
{
    /// <summary>
    /// I-78: a cell of the Selectivo can carry its larguero on both sides (what every cell had), only on the front posts or only on the back
    /// ones, as the floor of a mezzanine on a row against a wall. The level keeps its height and its front larguero still governs the stack;
    /// each view and the BOM draw and count only the side that is there, and a level with one side holds no pallet, parrilla or tope.
    /// </summary>
    public class SelectiveBeamSidesTests
    {
        private const string PostId = TestCatalogIds.Profiles.Posts.Standard;
        private const string Front = TestCatalogIds.Profiles.Beams.SelectiveThreeRivet;
        private const string Back = "LARGUERO_ESCALON_CON_ANGULO_3_REMACHES";
        private const string ParrillaId = TestCatalogIds.Safety.Decks.Generic;
        private const string TopeId = TestCatalogIds.Safety.Stops.Post;

        private static RackCatalog Catalog => JsonRackCatalogProvider.FromBaseDirectory().Load();

        // 2 frentes × 3 cells: N1 is the pallet on the floor, N2 and N3 are largueros. «sides» goes to N3 of every frente.
        private static SelectivePalletDesign Design(SelectiveBeamSides sides, string backBeamId = null, int bays = 2)
        {
            var design = new SelectivePalletDesign
            {
                PostId = PostId,
                PostPeralte = 3.0,
                PalletTolerance = 4.0,
                VerticalClearance = 6.0,
                PalletDepth = 48.0
            };

            for (var b = 0; b < bays; b++)
            {
                var bay = new SelectiveBayDesign();
                for (var l = 0; l < 3; l++)
                {
                    bay.Levels.Add(new SelectiveCell
                    {
                        Pallet = new Tarima { Frente = 40, Alto = 60 },
                        PalletCount = 2,
                        BeamId = Front,
                        BackBeamId = backBeamId,
                        BeamPeralte = 4.0,
                        BeamSides = l == 2 ? sides : SelectiveBeamSides.Both
                    });
                }

                design.Bays.Add(bay);
            }

            return design;
        }

        private static SelectivePalletDesign WithSafety(SelectivePalletDesign design)
        {
            design.SafetySelections.Add(new SelectiveSafetySelection { ElementId = ParrillaId, Side = SafetySide.Both, Quantity = 1, ParrillaFrontal = true, ParrillaLateral = true });
            design.SafetySelections.Add(new SelectiveSafetySelection { ElementId = TopeId, Side = SafetySide.Both, TopeFrontal = true });
            return design;
        }

        private static SelectiveRackSystem Resolve(SelectivePalletDesign design) => new SelectiveGeometryResolver().Resolve(design, Catalog);

        private static List<HeaderBlockInstance> Beams(IEnumerable<HeaderBlockInstance> instances) => instances.Where(i => i.Role == HeaderBlockRole.Beam).ToList();

        private static int BeamCount(SelectivePalletDesign design)
            => SelectiveBomBuilder.Build(Resolve(design), Catalog).Components.Where(c => c.Category == SelectiveBomBuilder.Beam).Sum(c => c.Quantity);

        // ------------------------------------------------------------------ the model

        [Fact]
        public void Resolver_CarriesTheSides_AndDoesNotMoveTheStack()
        {
            var both = Resolve(Design(SelectiveBeamSides.Both));
            var front = Resolve(Design(SelectiveBeamSides.Front));

            Assert.All(front.Bays, bay =>
            {
                Assert.Equal(SelectiveBeamSides.Both, bay.Levels[0].BeamSides);
                Assert.Equal(SelectiveBeamSides.Front, bay.Levels[1].BeamSides);
                Assert.True(bay.Levels[1].HasFrontBeam);
                Assert.False(bay.Levels[1].HasBackBeam);
                Assert.False(bay.Levels[1].CarriesLoad);
            });
            Assert.Equal(both.Bays.SelectMany(b => b.Levels).Select(l => l.Y), front.Bays.SelectMany(b => b.Levels).Select(l => l.Y));
            Assert.Equal(both.Bays.Select(b => b.Height), front.Bays.Select(b => b.Height));
            Assert.Equal(both.Bays.Select(b => b.BeamLength), front.Bays.Select(b => b.BeamLength));
        }

        [Fact]
        public void Sides_ByDefault_AreBoth()
        {
            Assert.Equal(SelectiveBeamSides.Both, new SelectiveCell().BeamSides);
            Assert.Equal(SelectiveBeamSides.Both, new SelectiveEditorCell().BeamSides);
            var level = new SelectiveLevel();
            Assert.True(level.HasFrontBeam && level.HasBackBeam && level.CarriesLoad);
        }

        // ------------------------------------------------------------------ the views

        [Fact]
        public void Frontal_FrontOnly_KeepsTheFrontFace_AndTheBackFaceLosesThatLevel()
        {
            var catalog = Catalog;
            var both = Resolve(Design(SelectiveBeamSides.Both));
            var front = Resolve(Design(SelectiveBeamSides.Front));

            Assert.Equal(Beams(new SelectiveFrontalBuilder().Build(both, catalog)).Count, Beams(new SelectiveFrontalBuilder().Build(front, catalog)).Count);
            var backBoth = Beams(new SelectiveFrontalBuilder().BuildBackFace(both, catalog));
            var backFront = Beams(new SelectiveFrontalBuilder().BuildBackFace(front, catalog));
            Assert.Equal(backBoth.Count - 2, backFront.Count); // one larguero less per frente
        }

        [Fact]
        public void Frontal_BackOnly_DrawsNoLargueroOfThatLevel()
        {
            var catalog = Catalog;
            var system = Resolve(Design(SelectiveBeamSides.Back));
            var topY = system.Bays[0].Levels[1].Y;

            var beams = Beams(new SelectiveFrontalBuilder().Build(system, catalog));
            Assert.Equal(2, beams.Count); // N2 of each frente; N3 has no front larguero
            Assert.DoesNotContain(beams, b => System.Math.Abs(b.Insertion.Y - topY) < 1e-6);
            Assert.Equal(4, Beams(new SelectiveFrontalBuilder().BuildBackFace(system, catalog)).Count); // the back face keeps both levels
        }

        [Fact]
        public void Lateral_DrawsOnlyTheSideThatIsThere()
        {
            var catalog = Catalog;
            foreach (var (sides, mirrored) in new[] { (SelectiveBeamSides.Front, false), (SelectiveBeamSides.Back, true) })
            {
                var system = Resolve(Design(sides));
                var topY = System.Math.Round(system.Bays[0].Levels[1].Y, 4);
                foreach (var corte in new SelectiveLateralBuilder().Cortes(system, catalog))
                {
                    var atTop = Beams(corte.Largueros).Where(b => System.Math.Round(b.Insertion.Y, 4) == topY).ToList();
                    var single = Assert.Single(atTop);
                    Assert.Equal(mirrored, single.MirroredX);
                }
            }
        }

        [Fact]
        public void Lateral_NeighboursWithOppositeSides_EachGiveTheirSection()
        {
            // Frente 1 has N3 only in front, frente 2 only behind: at the post between them, the corte has both sections of N3.
            var design = Design(SelectiveBeamSides.Front);
            design.Bays[1].Levels[2].BeamSides = SelectiveBeamSides.Back;
            var system = Resolve(design);
            var topY = System.Math.Round(system.Bays[0].Levels[1].Y, 4);

            var corte = new SelectiveLateralBuilder().Cortes(system, Catalog).Single(c => c.PostIndex == 1);
            var atTop = Beams(corte.Largueros).Where(b => System.Math.Round(b.Insertion.Y, 4) == topY).ToList();
            Assert.Equal(new[] { false, true }, atTop.Select(b => b.MirroredX).OrderBy(m => m));
        }

        [Fact]
        public void Planta_AllBoth_IsUnchanged_AndALineNoLevelCarriesIsNotDrawn()
        {
            var catalog = Catalog;
            var both = Beams(new SelectivePlantaBuilder().Build(Resolve(Design(SelectiveBeamSides.Both)), catalog));
            Assert.Equal(2, both.Count(b => !b.MirroredX));
            Assert.Equal(2, both.Count(b => b.MirroredX));

            // One level of each frente with one side: the other level still carries both lines.
            var front = Beams(new SelectivePlantaBuilder().Build(Resolve(Design(SelectiveBeamSides.Front)), catalog));
            Assert.Equal(both.Select(b => (b.PieceId, b.MirroredX, b.Insertion)), front.Select(b => (b.PieceId, b.MirroredX, b.Insertion)));

            // Every level only in front: no back line.
            var design = Design(SelectiveBeamSides.Front);
            foreach (var cell in design.Bays.SelectMany(b => b.Levels)) cell.BeamSides = SelectiveBeamSides.Front;
            var onlyFront = Beams(new SelectivePlantaBuilder().Build(Resolve(design), catalog));
            Assert.Equal(2, onlyFront.Count(b => !b.MirroredX));
            Assert.DoesNotContain(onlyFront, b => b.MirroredX);
        }

        [Fact]
        public void Planta_BackOnlyWithItsOwnBackBeam_DrawsThatBeamBehind()
        {
            var catalog = Catalog;
            var design = Design(SelectiveBeamSides.Back, Back);
            foreach (var cell in design.Bays.SelectMany(b => b.Levels)) cell.BeamSides = SelectiveBeamSides.Back;

            var beams = Beams(new SelectivePlantaBuilder().Build(Resolve(design), catalog));
            Assert.DoesNotContain(beams, b => !b.MirroredX);
            Assert.Equal(2, beams.Count(b => b.MirroredX));
            Assert.All(beams, b => Assert.Equal(Back, b.PieceId));
        }

        [Fact]
        public void Tarimas_AreNotDrawnOnALevelWithOneSide()
        {
            var catalog = Catalog;
            var system = Resolve(Design(SelectiveBeamSides.Front));
            var top = system.Bays[0].Levels[1];

            var rows = SelectiveFrontalBuilder.PalletRows(system.Bays[0], 0.0, 0.0).ToList();
            Assert.DoesNotContain(rows, row => ReferenceEquals(row.Level, top));
            Assert.Contains(rows, row => ReferenceEquals(row.Level, system.Bays[0].Levels[0]));
        }

        // ------------------------------------------------------------------ the BOM

        [Fact]
        public void Bom_CountsOnlyTheLarguerosThatAreThere()
        {
            // 2 frentes × 2 largueros × 2 sides = 8 with both; N3 of each frente on one side = 6.
            Assert.Equal(8, BeamCount(Design(SelectiveBeamSides.Both)));
            Assert.Equal(6, BeamCount(Design(SelectiveBeamSides.Front)));
            Assert.Equal(6, BeamCount(Design(SelectiveBeamSides.Back)));
        }

        [Fact]
        public void Bom_BackOnlyWithItsOwnBackBeam_CountsThatBeam()
        {
            var bom = SelectiveBomBuilder.Build(Resolve(Design(SelectiveBeamSides.Back, Back)), Catalog);
            var beams = bom.Components.Where(c => c.Category == SelectiveBomBuilder.Beam).ToList();

            Assert.Equal(2, beams.Single(c => c.Pieces.Any(p => p.ProfileId == Front)).Quantity); // N2 in front
            Assert.Equal(4, beams.Single(c => c.Pieces.Any(p => p.ProfileId == Back)).Quantity);  // N2 and N3 behind
        }

        [Fact]
        public void Bom_AllBoth_IsTheSameAsBefore()
        {
            var catalog = Catalog;
            var plain = Design(SelectiveBeamSides.Both);
            foreach (var cell in plain.Bays.SelectMany(b => b.Levels)) Assert.Equal(SelectiveBeamSides.Both, cell.BeamSides);
            var reread = new SelectivePalletDesignStore().Deserialize(new SelectivePalletDesignStore().Serialize(SelectivePalletDesignDocument.From(plain, "id", "A"))).ToDomain();

            Assert.Equal(
                SelectiveBomBuilder.Build(Resolve(plain), catalog).Components.Select(c => (c.Category, c.Quantity)),
                SelectiveBomBuilder.Build(Resolve(reread), catalog).Components.Select(c => (c.Category, c.Quantity)));
        }

        [Fact]
        public void ParrillaAndTope_AreNeitherPlannedNorCountedOnALevelWithOneSide()
        {
            var catalog = Catalog;
            var both = Resolve(WithSafety(Design(SelectiveBeamSides.Both)));
            var front = Resolve(WithSafety(Design(SelectiveBeamSides.Front)));

            var bothCells = SelectiveParrillaPlan.Cells(both, catalog).ToList();
            var frontCells = SelectiveParrillaPlan.Cells(front, catalog).ToList();
            Assert.Equal(4, bothCells.Count);
            Assert.Equal(2, frontCells.Count); // N2 of each frente

            static int Topes(SelectiveRackSystem system) => SelectiveTopePlan.Build(system, Catalog).Sum(spot => spot.Cells.Sum(cell => cell.LargueroYs.Count));
            Assert.True(Topes(both) > 0);
            Assert.True(Topes(front) < Topes(both));

            static int Count(SelectiveRackSystem system, string category)
                => SelectiveBomBuilder.Build(system, Catalog).Components.Where(c => c.Category == category).Sum(c => c.Quantity);
            Assert.True(Count(both, SelectiveBomBuilder.Parrilla) > 0);
            Assert.Equal(Count(both, SelectiveBomBuilder.Parrilla) / 2, Count(front, SelectiveBomBuilder.Parrilla));
            Assert.True(Count(front, SelectiveBomBuilder.Tope) < Count(both, SelectiveBomBuilder.Tope));
        }

        [Fact]
        public void TheGridsOfTheSafety_AreNotTouched_SoBothSidesGiveEverythingBack()
        {
            var design = WithSafety(Design(SelectiveBeamSides.Front));
            var before = new SelectivePalletDesignStore().Serialize(SelectivePalletDesignDocument.From(design, "id", "A"));
            Resolve(design);
            foreach (var cell in design.Bays.SelectMany(b => b.Levels)) cell.BeamSides = SelectiveBeamSides.Both;

            Assert.Equal(4, SelectiveParrillaPlan.Cells(Resolve(design), Catalog).Count());
            Assert.Contains("\"BeamSides\"", before);
            Assert.All(design.SafetySelections, s => Assert.Empty(s.ParrillaOffCells));
        }

        // ------------------------------------------------------------------ the document

        [Fact]
        public void Document_RoundTripsTheSides()
        {
            var store = new SelectivePalletDesignStore();
            foreach (var sides in new[] { SelectiveBeamSides.Front, SelectiveBeamSides.Back })
            {
                var json = store.Serialize(SelectivePalletDesignDocument.From(Design(sides), "id", "A"));
                Assert.Matches("\"BeamSides\":\\s*" + (int)sides, json);
                var design = store.Deserialize(json).ToDomain();
                Assert.All(design.Bays, bay => Assert.Equal(sides, bay.Levels[2].BeamSides));
                Assert.All(design.Bays, bay => Assert.Equal(SelectiveBeamSides.Both, bay.Levels[1].BeamSides));
            }
        }

        [Fact]
        public void Document_WithBothSides_WritesNoField()
        {
            // A design with both sides everywhere keeps exactly the bytes it had: the field is not written for both.
            var json = new SelectivePalletDesignStore().Serialize(SelectivePalletDesignDocument.From(Design(SelectiveBeamSides.Both), "id", "A"));

            Assert.DoesNotContain("BeamSides", json);
        }

        [Fact]
        public void Document_AnUnknownNumber_ReadsAsBoth()
        {
            Assert.Equal(SelectiveBeamSides.Both, SelectiveBeamSidesRules.FromStored(null));
            Assert.Equal(SelectiveBeamSides.Both, SelectiveBeamSidesRules.FromStored(7));
            Assert.Equal(SelectiveBeamSides.Both, SelectiveBeamSidesRules.FromStored(-1));
            Assert.Equal(SelectiveBeamSides.Back, SelectiveBeamSidesRules.FromStored(2));
            Assert.Null(SelectiveBeamSidesRules.ToStored(SelectiveBeamSides.Both));
            Assert.Equal(1, SelectiveBeamSidesRules.ToStored(SelectiveBeamSides.Front));

            var document = SelectivePalletDesignDocument.From(Design(SelectiveBeamSides.Both), "id", "A");
            document.Bays[0].Levels[2].BeamSides = 9;
            Assert.Equal(SelectiveBeamSides.Both, document.ToDomain().Bays[0].Levels[2].BeamSides);
        }

        // ------------------------------------------------------------------ the mirror (for RACKMIRROR, I-52)

        [Fact]
        public void Mirror_SwapsTheSidesAndTheLargueros()
        {
            Assert.Equal(SelectiveBeamSides.Back, SelectiveBeamSidesRules.Mirrored(SelectiveBeamSides.Front));
            Assert.Equal(SelectiveBeamSides.Front, SelectiveBeamSidesRules.Mirrored(SelectiveBeamSides.Back));
            Assert.Equal(SelectiveBeamSides.Both, SelectiveBeamSidesRules.Mirrored(SelectiveBeamSides.Both));

            var cell = new SelectiveCell { BeamId = Front, BackBeamId = Back, BeamSides = SelectiveBeamSides.Back };
            SelectiveBeamSidesRules.Mirror(cell);
            Assert.Equal((Back, Front, SelectiveBeamSides.Front), (cell.BeamId, cell.BackBeamId, cell.BeamSides));

            var plain = new SelectiveCell { BeamId = Front, BeamSides = SelectiveBeamSides.Front };
            SelectiveBeamSidesRules.Mirror(plain);
            Assert.Equal((Front, (string)null, SelectiveBeamSides.Back), (plain.BeamId, plain.BackBeamId, plain.BeamSides));
        }

        [Fact]
        public void Mirror_DrawsTheMirroredLateral()
        {
            // A rack mirrored front to back draws behind what it drew in front: the lateral sections swap faces.
            var catalog = Catalog;
            var design = Design(SelectiveBeamSides.Front, Back);
            var mirrored = Design(SelectiveBeamSides.Front, Back);
            foreach (var cell in mirrored.Bays.SelectMany(b => b.Levels)) SelectiveBeamSidesRules.Mirror(cell);

            static IEnumerable<(double, string, bool)> Sections(SelectiveRackSystem system, RackCatalog catalog)
                => new SelectiveLateralBuilder().Cortes(system, catalog).Where(c => c.PostIndex == 0).SelectMany(c => c.Largueros)
                    .Where(b => b.Role == HeaderBlockRole.Beam).Select(b => (System.Math.Round(b.Insertion.Y, 4), b.PieceId, b.MirroredX)).OrderBy(s => s);

            var swapped = Sections(Resolve(mirrored), catalog).Select(s => (s.Item1, s.Item2, !s.Item3)).OrderBy(s => s);
            Assert.Equal(Sections(Resolve(design), catalog), swapped);
        }

        // ------------------------------------------------------------------ the editor

        [Fact]
        public void EditorState_RoundTripsTheSides_AndCloneCopiesThem()
        {
            var state = new SelectiveEditorState { DefaultBeamId = Front };
            var matrix = state.FondoMatrixFromDesignBays(Design(SelectiveBeamSides.Back).Bays, out _);

            Assert.All(matrix.Bays, column => Assert.Equal(SelectiveBeamSides.Back, column[2].BeamSides));
            Assert.Equal(SelectiveBeamSides.Back, matrix.Bays[0][2].Clone().BeamSides);

            var rebuilt = SelectiveEditorState.BuildBayDesigns(matrix);
            Assert.All(rebuilt, bay => Assert.Equal(SelectiveBeamSides.Back, bay.Levels[2].BeamSides));
        }

        [Fact]
        public void ClassicApply_KeepsTheTargetsSides()
        {
            // The classic cell editor has no such field (ADR-0052): applying its values keeps the sides each target has.
            var target = new SelectiveEditorCell { BeamId = Front, BeamPeralte = 4.0, BeamSides = SelectiveBeamSides.Front };
            target.CopyFrom(new SelectiveEditorCell { Frente = 48, Alto = 50, PalletCount = 1, BeamId = Front, BeamPeralte = 4.5 });

            Assert.Equal(48, target.Frente);
            Assert.Equal(SelectiveBeamSides.Front, target.BeamSides);
        }

        [Fact]
        public void DraftEditor_SetBeamSides_WritesAWholeLevel_AndReachesTheDrawing()
        {
            var editor = new SelectiveDraftEditor(Catalog);
            editor.Recompose();
            var level = Enumerable.Range(0, editor.FrontCount(0)).Select(f => new SelectiveMatrixPosition(f, 1)).ToList();

            var edit = editor.SetBeamSides(level, SelectiveBeamSides.Front);
            Assert.False(edit.Refused, edit.Error);
            Assert.All(Enumerable.Range(0, editor.FrontCount(0)), f => Assert.Equal(SelectiveBeamSides.Front, editor.Cell(0, f, 1).BeamSides));
            Assert.Equal(SelectiveBeamSides.Both, editor.Cell(0, 0, 2).BeamSides); // only that level

            editor.Recompose();
            Assert.Equal(SelectiveBeamSides.Front, editor.Design.Bays[0].Levels[1].BeamSides);
            Assert.False(editor.ResolveCopy().Bays[0].Levels.First().HasBackBeam);

            Assert.False(editor.SetBeamSides(level, SelectiveBeamSides.Both).Refused);
            Assert.Equal(SelectiveBeamSides.Both, editor.Cell(0, 0, 1).BeamSides);
            Assert.True(editor.SetBeamSides(level, (SelectiveBeamSides)7).Refused);
        }

        [Fact]
        public void DraftEditor_ACellOfALevelTemplate_IsNotWritten_AndNoTemplateIsMadeWithOneSide()
        {
            var editor = new SelectiveDraftEditor(Catalog);
            editor.Recompose();
            var cell = new[] { new SelectiveMatrixPosition(0, 1) };

            var made = editor.MakeNivelTemplate(cell, "t-nivel", "Nivel A", out _);
            Assert.False(made.Refused, made.Error);
            var refused = editor.SetBeamSides(cell, SelectiveBeamSides.Front);
            Assert.True(refused.Refused);
            Assert.Equal(SelectiveDraftEditor.TemplatedCellsText, refused.Error);
            Assert.Equal(SelectiveBeamSides.Both, editor.Cell(0, 0, 1).BeamSides);

            var other = new[] { new SelectiveMatrixPosition(0, 2) };
            Assert.False(editor.SetBeamSides(other, SelectiveBeamSides.Back).Refused);
            var oneSide = editor.MakeNivelTemplate(other, "t-otro", "Nivel B", out var template);
            Assert.True(oneSide.Refused);
            Assert.Equal(SelectiveDraftEditor.OneSideTemplateText, oneSide.Error);
            Assert.Null(template);
            Assert.Equal(SelectiveBeamSides.Back, editor.Cell(0, 0, 2).BeamSides);
            Assert.True(editor.MakeFrenteTemplate(new[] { 0 }, "t-frente", "Frente A", out _).Refused);
        }

        [Fact]
        public void Templates_ACellWithOneSide_DoesNotHoldItsLevelTemplate()
        {
            var level = Design(SelectiveBeamSides.Both).Bays[0].Levels[1];
            var nivel = new DrawingSystemTemplate { Id = "n", Name = "N", Kind = DrawingSystemTemplateKind.Nivel };
            nivel.Levels.Add(SelectiveSystemTemplates.CopyLevel(level));

            Assert.True(SelectiveSystemTemplates.Holds(nivel, level));
            level.BeamSides = SelectiveBeamSides.Front;
            Assert.False(SelectiveSystemTemplates.Holds(nivel, level));
            Assert.Equal(SelectiveBeamSides.Both, SelectiveSystemTemplates.CopyLevel(level).BeamSides);
            SelectiveSystemTemplates.Give(nivel, level);
            Assert.Equal(SelectiveBeamSides.Both, level.BeamSides);
        }

        // ------------------------------------------------------------------ the variable (ADR-0068)

        [Fact]
        public void TheListHasItsOwnTypeOfVariable()
        {
            Assert.True(VariableTypes.IsChoice(VariableType.ChoiceBeamSides));
            Assert.True(VariableTypes.IsSupported(VariableType.ChoiceBeamSides));
            Assert.Equal("Lados del larguero", VariableTypes.ListName(VariableType.ChoiceBeamSides));
            Assert.Equal(new[] { "Both", "Front", "Back" }, SelectiveChoiceOffers.Options(VariableType.ChoiceBeamSides, null).Select(o => o.Text));
            Assert.Equal(new[] { "Los dos lados", "Solo adelante", "Solo atrás" }, SelectiveChoiceOffers.Options(VariableType.ChoiceBeamSides, null).Select(o => o.Label));
            Assert.Null(SelectiveChoiceOffers.Refusal(VariableType.ChoiceBeamSides, null, RackCad.Domain.RackFrames.FrameConstruction.Formed, ChoiceCodes.Of("Back")));
            Assert.NotNull(SelectiveChoiceOffers.Refusal(VariableType.ChoiceBeamSides, null, RackCad.Domain.RackFrames.FrameConstruction.Formed, ChoiceCodes.Of("Arriba")));
            Assert.Equal("Solo atrás", SelectiveChoiceOffers.FixedLabel("back"));
        }

        [Fact]
        public void AVariableGivesTheSidesOfACell()
        {
            var catalog = LinkedPropertyContractCases.Catalog;
            var context = SelectiveLinkedContext.Of(catalog);
            var draft = SelectiveDraftEditor.CreateNew(catalog);
            if (draft.Design == null) Assert.True(draft.Recompose(), draft.LastError);
            var token = SelectivePlace.Cell(0, 0, 1).Of(SelectiveChoiceProperties.BeamSides);
            Assert.Equal("selective.cell.beamSides@1.1.2", token.Value);
            Assert.True(context.Properties.TryGetDescriptor(token, out var row));
            Assert.Equal(VariableType.ChoiceBeamSides, row.VariableType);

            var rack = Rack(draft.Design, RackA, (token.Value, H));
            var register = G9ContractTestSupport.Registry(LinkedChoiceTests.ChoiceJson(H, "L", VariableType.ChoiceBeamSides, "Front"));
            var resolved = new SelectiveEffectiveDesignResolver().Resolve(rack, register, context);
            Assert.True(resolved.IsSuccess, resolved.Error);
            Assert.Equal(SelectiveBeamSides.Front, resolved.Design.Bays[0].Levels[1].BeamSides);
            Assert.Equal(SelectiveBeamSides.Both, resolved.Design.Bays[0].Levels[2].BeamSides); // the others keep theirs

            // The document keeps its literal: both is written as nothing.
            Assert.True(SelectiveLinkedValues.TryWrite(row, rack, ChoiceCodes.Of("Both"), context, out var problem), problem);
            Assert.Null(SelectivePlaces.Cell(rack, SelectivePlace.Cell(0, 0, 1)).BeamSides);
            Assert.True(SelectiveLinkedValues.TryWrite(row, rack, ChoiceCodes.Of("Back"), context, out problem), problem);
            Assert.Equal(2, SelectivePlaces.Cell(rack, SelectivePlace.Cell(0, 0, 1)).BeamSides);
            Assert.False(SelectiveLinkedValues.TryWrite(row, rack, ChoiceCodes.Of("Arriba"), context, out _));
        }

        [Fact]
        public void TheListDoesNotWriteACellItsVariableGoverns()
        {
            var catalog = LinkedPropertyContractCases.Catalog;
            var draft = SelectiveDraftEditor.CreateNew(catalog);
            Assert.True(draft.Recompose(), draft.LastError);
            var token = SelectivePlace.Cell(0, 0, 1).Of(SelectiveChoiceProperties.BeamSides);
            Assert.Null(draft.SetLinkedSource(new[] { token }, LinkedPropertyEditState.Reference(ChoiceCodes.Of("Front"), VariableId.Parse(H)), ChoiceCodes.Of("Front")).Error);
            Assert.Equal(SelectiveBeamSides.Front, draft.Cell(0, 0, 1).BeamSides);

            var cells = new[] { new SelectiveMatrixPosition(0, 1), new SelectiveMatrixPosition(1, 1) };
            Assert.Equal(1, draft.GovernedBeamSides(cells));
            Assert.Equal(SelectiveDraftEditor.BeamSidesLinkedText(1), draft.SetBeamSides(cells, SelectiveBeamSides.Back).Error);
            Assert.Equal(SelectiveBeamSides.Both, draft.Cell(0, 1, 1).BeamSides); // nothing was applied
        }

        // ------------------------------------------------------------------ «Ninguno» in the list of each side

        private static (string Front, string Back, SelectiveBeamSides Sides) Of(SelectiveDraftEditor editor, int front, int level)
            => editor.Cell(0, front, level) is { } cell ? (cell.BeamId, cell.BackBeamId, cell.BeamSides) : default;

        [Fact]
        public void None_BehindAndInFront_LeavesTheOtherSideAsItWas()
        {
            var editor = SelectiveDraftEditor.CreateNew(Catalog);
            var cell = new[] { new SelectiveMatrixPosition(0, 1) };
            Assert.False(editor.SetBackBeam(cell, Back).Refused);

            // Behind: only the front one; its own back one goes away, so it does not limit the peralte, and «Igual que el delantero» gives both.
            Assert.False(editor.RemoveBackBeam(cell).Refused);
            Assert.Equal((Front, (string)null, SelectiveBeamSides.Front), Of(editor, 0, 1));
            Assert.False(editor.SetBackBeam(cell, null).Refused);
            Assert.Equal((Front, (string)null, SelectiveBeamSides.Both), Of(editor, 0, 1));
            Assert.False(editor.RemoveBackBeam(cell).Refused);
            Assert.False(editor.SetBackBeam(cell, Back).Refused);
            Assert.Equal((Front, Back, SelectiveBeamSides.Both), Of(editor, 0, 1));

            // In front: only the back one, which is now the larguero of the level; the drawing has the same piece behind.
            Assert.False(editor.RemoveFrontBeam(cell).Refused);
            Assert.Equal((Back, (string)null, SelectiveBeamSides.Back), Of(editor, 0, 1));
            editor.Recompose();
            var level = editor.ResolveCopy().Bays[0].Levels.First();
            Assert.Equal((false, true, Back), (level.HasFrontBeam, level.HasBackBeam, level.BackBeamOrFront));

            // A front one again: the back one stays the one its list showed.
            Assert.False(editor.SetFrontBeam(cell, Front).Refused);
            Assert.Equal((Front, Back, SelectiveBeamSides.Both), Of(editor, 0, 1));
            Assert.Equal((Front, (string)null, SelectiveBeamSides.Both), Of(editor, 1, 1)); // the other cells, untouched
        }

        [Fact]
        public void None_TheSameLargueroBehindIsKeptWhenTheFrontOneComesBackWithAnother()
        {
            var editor = SelectiveDraftEditor.CreateNew(Catalog);
            var cell = new[] { new SelectiveMatrixPosition(0, 1) };
            Assert.False(editor.RemoveFrontBeam(cell).Refused);
            Assert.Equal((Front, (string)null, SelectiveBeamSides.Back), Of(editor, 0, 1));
            Assert.False(editor.SetFrontBeam(cell, Back).Refused);
            Assert.Equal((Back, Front, SelectiveBeamSides.Both), Of(editor, 0, 1));
            Assert.False(editor.RemoveFrontBeam(cell).Refused);
            Assert.False(editor.SetFrontBeam(cell, Front).Refused); // the one that is behind: «Igual que el delantero»
            Assert.Equal((Front, (string)null, SelectiveBeamSides.Both), Of(editor, 0, 1));
        }

        [Fact]
        public void None_OnBothSides_IsRefused_AndNothingIsApplied()
        {
            var editor = SelectiveDraftEditor.CreateNew(Catalog);
            var first = new SelectiveMatrixPosition(0, 1);
            var second = new SelectiveMatrixPosition(1, 1);
            Assert.False(editor.RemoveBackBeam(new[] { first }).Refused);
            Assert.Equal(SelectiveDraftEditor.NoBeamAtAllText, editor.RemoveFrontBeam(new[] { second, first }).Error);
            Assert.Equal(SelectiveBeamSides.Front, editor.Cell(0, 0, 1).BeamSides);
            Assert.Equal(SelectiveBeamSides.Both, editor.Cell(0, 1, 1).BeamSides);

            Assert.False(editor.RemoveFrontBeam(new[] { second }).Refused);
            Assert.Equal(SelectiveDraftEditor.NoBeamAtAllText, editor.RemoveBackBeam(new[] { second }).Error);
            Assert.Equal(SelectiveBeamSides.Back, editor.Cell(0, 1, 1).BeamSides);
        }

        [Fact]
        public void None_InFront_TheLargueroBehindIsChosenAloneWithItsPeralte()
        {
            // With both, a tube does not go behind a larguero of 4 in; alone it is the larguero of the level and takes its own peralte.
            const string tube = "LARGUERO_TUBO_1_9_3_REMACHES";
            var editor = SelectiveDraftEditor.CreateNew(Catalog);
            var cell = new[] { new SelectiveMatrixPosition(0, 1) };
            Assert.True(editor.SetBackBeam(cell, tube).Refused);
            Assert.False(editor.RemoveFrontBeam(cell).Refused);
            var edit = editor.SetBackBeam(cell, tube);
            Assert.False(edit.Refused, edit.Error);
            Assert.Equal((tube, (string)null, SelectiveBeamSides.Back), Of(editor, 0, 1));
            Assert.Equal(1.9, editor.Cell(0, 0, 1).BeamPeralte, 3);

            // A front one that does not hold with the one behind is refused, as with both.
            Assert.True(editor.SetFrontBeam(cell, Front).Refused);
            Assert.Equal((tube, (string)null, SelectiveBeamSides.Back), Of(editor, 0, 1));
        }

        [Fact]
        public void None_IsNotWrittenOnN1OnTheFloor_NorWhereAVariableGoverns()
        {
            var editor = SelectiveDraftEditor.CreateNew(Catalog);
            var floor = new SelectiveMatrixPosition(0, 0);
            var n2 = new SelectiveMatrixPosition(0, 1);
            Assert.Equal(SelectiveDraftEditor.NoLargueroText, editor.RemoveFrontBeam(new[] { floor }).Error);
            Assert.Equal(SelectiveDraftEditor.NoLargueroText, editor.RemoveBackBeam(new[] { floor }).Error);
            Assert.False(editor.RemoveBackBeam(new[] { floor, n2 }).Refused);
            Assert.Equal((SelectiveBeamSides.Both, SelectiveBeamSides.Front), (editor.Cell(0, 0, 0).BeamSides, editor.Cell(0, 0, 1).BeamSides));

            var linked = SelectiveDraftEditor.CreateNew(LinkedPropertyContractCases.Catalog);
            Assert.True(linked.Recompose(), linked.LastError);
            var token = SelectivePlace.Cell(0, 0, 1).Of(SelectiveChoiceProperties.BeamSides);
            Assert.Null(linked.SetLinkedSource(new[] { token }, LinkedPropertyEditState.Reference(ChoiceCodes.Of("Front"), VariableId.Parse(H)), ChoiceCodes.Of("Front")).Error);
            var governed = SelectiveDraftEditor.BeamSidesLinkedText(1);
            Assert.Equal(governed, linked.RemoveFrontBeam(new[] { n2 }).Error);
            Assert.Equal(governed, linked.SetBackBeam(new[] { n2 }, null).Error); // it would give the back one back
            Assert.Null(linked.RemoveBackBeam(new[] { n2 }).Error); // it already has none there
            Assert.Null(linked.SetFrontBeam(new[] { n2 }, Back).Error); // the larguero is not the side
            Assert.Equal(SelectiveBeamSides.Front, linked.Cell(0, 0, 1).BeamSides);
        }

        [Fact]
        public void None_TheListOfTheWholeRackChangesTheLargueroAndKeepsTheSides()
        {
            var editor = SelectiveDraftEditor.CreateNew(Catalog);
            var cell = new[] { new SelectiveMatrixPosition(0, 1) };
            Assert.False(editor.RemoveFrontBeam(cell).Refused);
            Assert.False(editor.SetBeam(new[] { new SelectiveMatrixPosition(0, 1), new SelectiveMatrixPosition(1, 1) }, Back).Refused);
            Assert.Equal((Back, (string)null, SelectiveBeamSides.Back), Of(editor, 0, 1));
            Assert.Equal((Back, (string)null, SelectiveBeamSides.Both), Of(editor, 1, 1));
        }

        // ------------------------------------------------------------------ the independent review

        private static SelectiveDraftEditor EditorWithTopeAndParrilla(RackCatalog catalog)
        {
            var editor = SelectiveDraftEditor.CreateNew(catalog);
            var safety = editor.CopySafety().ToList();
            var tope = RackCadSafetyEdit.SetVariant(safety, catalog, SelectiveSafetyDefaults.TopeType, TestCatalogIds.Safety.Stops.Beam, RackCadSafetySystem.Selective, editor.FrontCount(0) + 1);
            tope.TopeFrontal = true;
            RackCadSafetyEdit.SetVariant(safety, catalog, SelectiveSafetyDefaults.ParrillaType, TestCatalogIds.Safety.Decks.Generic, RackCadSafetySystem.Selective, editor.FrontCount(0) + 1);
            editor.ReplaceSafety(safety);
            Assert.True(editor.Recompose(), editor.LastError);
            return editor;
        }

        [Fact]
        public void Review_TheMatrixShowsNoTopeNorParrillaOnALevelWithOneSide()
        {
            // The marks say what the rack carries there: a level with the larguero on one side carries neither, as the BOM counts.
            var editor = EditorWithTopeAndParrilla(Catalog);
            var cell = new SelectiveMatrixPosition(0, 1);
            Assert.True(SelectiveSafetyView.IsCell(editor, cell.FrontIndex, cell.LevelIndex));
            var before = SelectiveSafetyView.Marks(editor);
            Assert.Equal((SelectiveSafetyMark.On, SelectiveSafetyMark.On), (before.Tope(0, 1), before.Parrilla(0, 1)));
            var state = before.StateOf(0, 0, 1);

            Assert.False(editor.SetBeamSides(new[] { cell }, SelectiveBeamSides.Front).Refused);
            Assert.True(editor.Recompose(), editor.LastError);
            var after = SelectiveSafetyView.Marks(editor);
            Assert.Equal((SelectiveSafetyMark.None, SelectiveSafetyMark.None), (after.Tope(0, 1), after.Parrilla(0, 1)));
            Assert.Equal(state, after.StateOf(0, 0, 1)); // the boxes are kept: «Modificada» compares them as always

            Assert.False(editor.SetBeamSides(new[] { cell }, SelectiveBeamSides.Both).Refused);
            Assert.True(editor.Recompose(), editor.LastError);
            Assert.Equal((SelectiveSafetyMark.On, SelectiveSafetyMark.On), (SelectiveSafetyView.Marks(editor).Tope(0, 1), SelectiveSafetyView.Marks(editor).Parrilla(0, 1)));
        }

        [Fact]
        public void Review_TheSidesAreNotWrittenOnN1OnTheFloor_AndItsSidesDoNotStopATemplate()
        {
            var editor = SelectiveDraftEditor.CreateNew(Catalog);
            Assert.False(editor.Front(0, 0).FloorBeam);
            var floor = new SelectiveMatrixPosition(0, 0);
            var n2 = new SelectiveMatrixPosition(0, 1);

            Assert.Equal(SelectiveDraftEditor.NoLargueroText, editor.SetBeamSides(new[] { floor }, SelectiveBeamSides.Front).Error);
            var mixed = editor.SetBeamSides(new[] { floor, n2 }, SelectiveBeamSides.Front);
            Assert.False(mixed.Refused, mixed.Error);
            Assert.Equal((SelectiveBeamSides.Both, SelectiveBeamSides.Front), (editor.Cell(0, 0, 0).BeamSides, editor.Cell(0, 0, 1).BeamSides));

            // A floor cell that kept one side from before (its front lost «Larguero a piso» later) does not count for a template.
            var bay = new SelectiveBayDesign { FloorBeam = false };
            bay.Levels.Add(new SelectiveCell { BeamSides = SelectiveBeamSides.Front });
            bay.Levels.Add(new SelectiveCell());
            Assert.False(SelectiveSystemTemplates.HasOneSide(bay));
            Assert.False(SelectiveSystemTemplates.HasOneSide(bay, 0));
            bay.FloorBeam = true;
            Assert.True(SelectiveSystemTemplates.HasOneSide(bay));
            Assert.False(SelectiveSystemTemplates.HasOneSide(bay, 1));
        }

        [Fact]
        public void Review_APalletPositionOfTheWindowIsWhatTheBomCounts()
        {
            var editor = SelectiveDraftEditor.CreateNew(Catalog);
            Assert.True(editor.HoldsPallets(0, 0, 0)); // N1 on the floor
            Assert.True(editor.HoldsPallets(0, 0, 1));
            Assert.False(editor.SetBeamSides(new[] { new SelectiveMatrixPosition(0, 1) }, SelectiveBeamSides.Back).Refused);
            Assert.False(editor.HoldsPallets(0, 0, 1));
            Assert.True(SelectiveBeamSides.Both.CarriesLoad());
            Assert.False(SelectiveBeamSides.Front.CarriesLoad());
            Assert.False(SelectiveBeamSides.Back.CarriesLoad());
        }

        [Fact]
        public void Review_TheMirrorDoesNotSwapABackLargueroTheCatalogueRefuses()
        {
            // A back larguero the cell does not draw (here, one the catalogue does not have) stays behind: the front one still governs.
            var cell = new SelectiveCell { BeamId = Front, BackBeamId = "NO-EN-EL-CATALOGO", BeamPeralte = 4.0, BeamSides = SelectiveBeamSides.Front };
            SelectiveBeamSidesRules.Mirror(cell, Catalog);
            Assert.Equal((Front, "NO-EN-EL-CATALOGO", SelectiveBeamSides.Back), (cell.BeamId, cell.BackBeamId, cell.BeamSides));
        }
    }
}
