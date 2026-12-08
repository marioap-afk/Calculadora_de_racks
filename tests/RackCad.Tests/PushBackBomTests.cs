using System;
using System.Linq;
using RackCad.Application.Catalogs;
using RackCad.Application.Drawing;
using RackCad.Application.Persistence;
using RackCad.Application.VentanaRackCad;
using RackCad.Domain.RackFrames;
using RackCad.Application.Systems.Dynamic;
using RackCad.Application.Systems.PushBack;
using RackCad.Domain.Systems.Dynamic;
using RackCad.Domain.Systems.PushBack;
using RackCad.Domain.Systems.Shared;
using Xunit;

namespace RackCad.Tests
{
    /// <summary>
    /// I-18a — PushBackBomBuilder (item 5). Composes the dynamic BOM as a black box for the shared structure and
    /// substitutes the pallet-flow-specific categories: one low IN/OUT + one high TROQUEL_REDONDO per front x level, one
    /// opaque full-span bed per lane x level, and one rear tope per active cell — with NO second dynamic IN/OUT, NO −4"
    /// bed, NO brakes, NO guides, and no double counting.
    /// </summary>
    public class PushBackBomTests
    {
        private static RackCatalog Catalog => JsonRackCatalogProvider.FromBaseDirectory().Load();

        private static PushBackDesign Design()
            => new PushBackDesign
            {
                Structure = new DynamicRackDesign
                {
                    Pallet = new PalletSpecification(42.0, 48.0, 60.0, 1000.0, "kg"),
                    PalletsDeep = 4,
                    LoadLevels = 3,
                    FirstLevelHeight = 6.0,
                    BeamDepth = 4.0
                }
            };

        private static PushBackSystem System(RackCatalog catalog) => new PushBackResolver(catalog).Resolve(Design());

        private static int Cells(PushBackSystem system) => system.Structure.Fronts.Sum(front => Math.Max(1, front.LoadLevels));

        [Fact]
        public void StructuralConstructionSurvivesPushBackSaveAndBuildsCabecerasAndSeparators()
        {
            const string separator = "SEPARADOR_DE_CABECERA_ESTRUCTURAL_DE_CINTA_CALIBRE_14";
            var catalog = Catalog;
            var design = Design();
            design.Structure.HeaderConstruction = FrameConstruction.StructuralBolted;
            design.Structure.PostPeralte = 4.0;

            var store = new RackProjectStore();
            var loaded = store.Deserialize(store.Serialize(RackProject.ForPushBack(design))).PushBackDesign;
            Assert.Equal(FrameConstruction.StructuralBolted, loaded.Structure.HeaderConstruction);
            var system = new PushBackResolver(catalog).Resolve(loaded);

            var planta = new PushBackSystemPlantaBuilder().Build(system, catalog);
            var separators = planta.Where(item => item.PieceId == separator).ToList();
            Assert.NotEmpty(separators);
            Assert.All(separators, item => Assert.Equal(4.0, item.DynamicParameters["Distance1"]));
            Assert.Contains(planta, item => item.PieceId == StructuralHeaderFixtures.FourInchPost);

            var frontal = new PushBackSystemFrontalBuilder().BuildPlan(system, catalog, PushBackFrontalEnd.EntradaSalida)
                .Flatten().Instances;
            var frontPlates = frontal.Where(item => item.PieceId == StructuralHeaderFixtures.WeldedBasePlate).ToList();
            Assert.NotEmpty(frontPlates);
            Assert.All(frontPlates, item => Assert.Equal(5.0, item.DynamicParameters["PERALTE"]));

            var lateral = new PushBackSystemLateralBuilder().Build(system, catalog, 0).Flatten().Instances;
            Assert.Contains(lateral, item => item.PieceId == separator && item.View == "FRONTAL");
            Assert.Contains(lateral, item => item.PieceId == StructuralHeaderFixtures.PlateM);
            var bom = PushBackBomBuilder.Build(system, catalog);
            Assert.Contains(bom.Components, component => component.ProfileId == separator && component.Quantity > 0);
            Assert.Contains(bom.Lines, piece => piece.ProfileId == StructuralHeaderFixtures.FourInchPost);
        }

        [Fact]
        public void APushBackThatMixesTheTwoTypesIsNotResolved()
        {
            // I-72 A-8: a rack has ONE cabecera type. The Push Back asks the rule through its structure, in both directions.
            var catalog = Catalog;
            var resolver = new PushBackResolver(catalog);

            foreach (var construction in new[] { FrameConstruction.Formed, FrameConstruction.StructuralBolted })
            {
                // A design that names its modules, as a stored one does.
                var design = Design();
                design.Structure.HeaderConstruction = construction;
                var structure = resolver.Resolve(design).Structure;
                design.Structure = new DynamicRackSystemResolver(catalog).Snapshot(structure, design.Structure.LoadLevels,
                    design.Structure.FirstLevelHeight, design.Structure.BeamDepth, catalog.Defaults.Post);
                Assert.Equal(construction, design.Structure.HeaderConstruction);
                Assert.All(resolver.Resolve(design).Structure.Modules.Where(item => item.IsHeader),
                    item => Assert.Equal(construction, item.AssociatedFrameConfiguration.Construction));

                var module = design.Structure.Modules.First(item => item.IsHeader);
                var other = construction == FrameConstruction.Formed
                    ? StructuralHeaderFixtures.Reference()
                    : new RackCad.Application.RackFrames.RackFrameConfigurationFactory(catalog).Build(
                        RackCad.Application.RackFrames.RackFrameTemplateCatalog.FindStandardOrDefault(), catalog.Defaults.Post, 120.0, module.Length);
                other.Depth = module.Length;
                design.Structure.HeaderLineOverrides.Add(new DynamicHeaderLineOverride { ModuleId = module.ModuleId, PostIndex = 0, Header = other });

                Assert.Equal(RackCad.Application.Systems.Shared.RackHeaderType.MixedReason,
                    Assert.Throws<RackCad.Application.Systems.Shared.RackOutputBlockedException>(() => resolver.Resolve(design)).Message);
            }
        }

        [Fact]
        public void TheEditorDoesNotChangeTheTypeOfARackThatHoldsACustomCabecera()
        {
            // I-72 A-8: a rack has ONE cabecera type. Here the custom cabecera is the one of a LINE.
            var draft = PushBackDraftEditor.CreateNew(Catalog);
            var session = draft.Composite.SideA.ModuleSession;
            var moduleId = session.HeaderModuleIds.First();
            Assert.True(session.ApplyHeaderConfigurationToLine(session.HeaderConfigurationCopy(moduleId), 0, new[] { moduleId }).Applied);
            draft.Composite.SideA.CommitModuleEdits();
            Assert.True(draft.Recompose(), draft.LastError);
            Assert.Single(draft.System.Structure.HeaderLineOverrides);

            var before = draft.Capture();
            draft.State.HeaderConstruction = FrameConstruction.StructuralBolted;
            Assert.False(draft.Recompose());
            Assert.Contains(RackCad.Application.Systems.Shared.RackHeaderType.MixedReason, draft.LastError);
            Assert.Equal(FrameConstruction.Formed, draft.System.Structure.HeaderConstruction);

            // «Restaurar layout…» gives the cabecera of the line back to the calculated one: then the type of the rack changes.
            draft.Restore(before);
            draft.RestoreLayout(new PushBackLayoutRestore(ModuleLengths: false, CustomHeaders: true, RackParameters: false,
                CellFondos: false, BeamLengths: false, SideStructure: false));
            draft.State.HeaderConstruction = FrameConstruction.StructuralBolted;
            Assert.True(draft.Recompose(), draft.LastError);
            Assert.False(draft.IsOutputBlocked);
            Assert.Empty(draft.System.Structure.HeaderLineOverrides);
            Assert.All(draft.System.Structure.Modules.Where(module => module.IsHeader),
                module => Assert.Equal(FrameConstruction.StructuralBolted, module.AssociatedFrameConfiguration.Construction));
        }

        [Fact]
        public void Bom_OneInOutAndOneRedondoPerCell_NoSecondInOut()
        {
            var catalog = Catalog;
            var system = System(catalog);
            var bom = PushBackBomBuilder.Build(system, catalog);

            var inOut = bom.Components.Where(c => c.Category == SystemBomBuilder.InOutBeam).Sum(c => c.Quantity);
            var redondo = bom.Components.Where(c => c.Category == PushBackBomBuilder.HighEndBeam).Sum(c => c.Quantity);

            Assert.Equal(Cells(system), inOut);       // one IN/OUT per cell (NOT the dynamic two-per-level)
            Assert.Equal(Cells(system), redondo);     // one high TROQUEL_REDONDO per cell
        }

        [Fact]
        public void Bom_Cama_IsFullSpan_NotMinus4_OnePerLaneAndLevel()
        {
            var catalog = Catalog;
            var system = System(catalog);
            var bom = PushBackBomBuilder.Build(system, catalog);

            var cama = bom.Components.Where(c => c.Category == SystemBomBuilder.Cama).ToList();
            Assert.NotEmpty(cama);
            Assert.All(cama, c => Assert.Equal(system.TotalLength, c.Length, 3));   // full span, NOT span − 4"
            Assert.All(cama, c => Assert.Empty(c.Pieces));                          // opaque

            var lanes = system.Structure.Fronts.Sum(f => Math.Max(1, f.PalletCount) * Math.Max(1, f.LoadLevels));
            Assert.Equal(lanes, cama.Sum(c => c.Quantity));
        }

        [Fact]
        public void Bom_HasNoBrakesNoGuides()
        {
            var catalog = Catalog;
            var system = System(catalog);
            var bom = PushBackBomBuilder.Build(system, catalog);

            Assert.DoesNotContain(bom.Lines, l => (l.ProfileId ?? string.Empty).Contains("FRENO"));
            Assert.DoesNotContain(bom.Lines, l => (l.ProfileId ?? string.Empty).Contains("RODILLO"));   // opaque bed hides the recipe
            Assert.DoesNotContain(bom.Lines, l => (l.ProfileId ?? string.Empty).Contains("GUIA"));
        }

        [Fact]
        public void Bom_RearTopes_ActiveByDefault_DropWhenDeactivated()
        {
            var catalog = Catalog;
            var system = System(catalog);

            var before = PushBackBomBuilder.Build(system, catalog).Components
                .Where(c => c.Category == PushBackBomBuilder.RearTope).Sum(c => c.Quantity);
            Assert.Equal(Cells(system), before);   // active by default, one per cell

            system.RearTope.Disable(0, 0);
            var after = PushBackBomBuilder.Build(system, catalog).Components
                .Where(c => c.Category == PushBackBomBuilder.RearTope).Sum(c => c.Quantity);
            Assert.Equal(before - 1, after);
        }

        [Fact]
        public void Bom_KeepsSharedStructure_SeparatorsAndCabeceraPosts()
        {
            var catalog = Catalog;
            var system = System(catalog);
            var bom = PushBackBomBuilder.Build(system, catalog);

            // The shared structure survives the black-box composition.
            Assert.Contains(bom.Lines, l => (l.ProfileId ?? string.Empty).Contains("POSTE"));
            Assert.Contains(bom.Components, c => c.Category == SystemBomBuilder.Separator);
        }
    }
}
