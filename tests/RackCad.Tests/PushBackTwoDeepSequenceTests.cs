using System.Collections.Generic;
using System.Linq;
using RackCad.Application.Bom;
using RackCad.Application.Catalogs;
using RackCad.Application.Drawing;
using RackCad.Application.Persistence;
using RackCad.Application.RackFrames;
using RackCad.Application.Systems.Dynamic;
using RackCad.Application.Systems.PushBack;
using RackCad.Domain.RackFrames;
using RackCad.Domain.Systems.Dynamic;
using RackCad.Domain.Systems.PushBack;
using RackCad.Domain.Systems.Shared;
using Xunit;

namespace RackCad.Tests
{
    /// <summary>
    /// Push Back two pallets deep (Owner, 2026-12-09): the depth is cabecera-separador-poste, not two cabeceras.
    ///
    /// <para>
    /// The Push Back asked the pallet-flow builder for its recipe, and at two deep that recipe puts two end cabeceras back
    /// to back. The Push Back now has its own recipe (<see cref="DynamicDepthPattern.PushBack"/>): cabecera at the entrance,
    /// then a separator, closed at the rear by the boundary post the views and the BOM already derive at the end of a range
    /// that ends in a separator. Every other depth, and the Dinamico at every depth, keep their recipe.
    /// </para>
    /// </summary>
    public class PushBackTwoDeepSequenceTests
    {
        private static RackCatalog Catalog => JsonRackCatalogProvider.FromBaseDirectory().Load();

        private static (PushBackEditorState State, PushBackEditorInputs Inputs, PushBackEditorDesignAssembler Assembler)
            Editor(int palletsDeep, int fronts = 2, int levels = 2)
        {
            var assembler = new PushBackEditorDesignAssembler(Catalog);
            var state = new PushBackEditorState();
            var inputs = state.LoadNew();
            inputs.PalletsDeep = palletsDeep;
            state.SetFrontCount(fronts);
            for (var front = 0; front < fronts; front++)
            {
                state.Structure.Fronts[front].LoadLevels = levels;
                state.Structure.Fronts[front].PalletsDeep = palletsDeep;
                state.AdjustLevels(front, 0);
            }

            return (state, inputs, assembler);
        }

        private static PushBackEditorComputation Compute(
            PushBackEditorState state, PushBackEditorInputs inputs, PushBackEditorDesignAssembler assembler)
        {
            var computation = assembler.Build(state, inputs);
            Assert.True(computation.IsValid, computation.Error);
            return computation;
        }

        private static int Posts(BillOfMaterials bom)
            => bom.Lines.Where(line => line.Category == BomBuilder.Post).Sum(line => line.Quantity);

        private static PushBackEditorComputation Composite(int palletsDeep, bool centralSeparator)
        {
            var state = new PushBackCompositeEditorState();
            state.SideA.LoadNew();
            state.SetSlotCount(2);
            state.SetSideBPresent(true);
            state.SideB.LoadNew();
            state.SetSlotCount(2);
            for (var slot = 0; slot < 2; slot++)
            {
                state.SetSlotPresent(PushBackSide.B, slot, true);
            }

            state.SetGap(54.0);
            state.SetCentralSeparator(centralSeparator);
            foreach (var front in state.SideA.Structure.Fronts) front.PalletsDeep = palletsDeep;
            foreach (var front in state.SideB.Structure.Fronts) front.PalletsDeep = palletsDeep;

            var inputs = PushBackEditorInputs.NewDesign();
            inputs.Pallet = new PalletSpecification(42.0, 48.0, 60.0, 1000.0, "kg");
            inputs.PalletsDeep = palletsDeep;
            var design = new PushBackCompositeEditorAssembler(Catalog).BuildDesign(state, inputs);
            var computation = new PushBackEditorDesignAssembler(Catalog).BuildFrom(design, PushBackSide.A);
            Assert.True(computation.IsValid, computation.Error);
            return computation;
        }

        private static bool[] Headers(DynamicRackSystem structure)
            => structure.Modules.Select(module => module.IsHeader).ToArray();

        [Fact]
        public void TwoDeep_IsCabeceraThenSeparador()
        {
            var (state, inputs, assembler) = Editor(palletsDeep: 2);

            var structure = Compute(state, inputs, assembler).System.Structure;

            Assert.Equal(
                new[] { DynamicRackModuleKind.HeaderStart, DynamicRackModuleKind.Separator },
                structure.Modules.Select(module => module.Kind).ToArray());
        }

        [Fact]
        public void TwoDeep_ClosesTheSeparatorWithAPostAtTheRear_AndKeepsTheDepth()
        {
            var (state, inputs, assembler) = Editor(palletsDeep: 2);

            var system = Compute(state, inputs, assembler).System;
            var structure = system.Structure;
            var depth = structure.Pallet.Depth;

            // The depth of the rack does not change: two positions with their +6 in, as before.
            Assert.Equal(2.0 * (depth + DynamicRackDefaults.HeaderEndAllowance), structure.TotalLength, 6);

            // The post that closes the separator: at the rear end of the rack, in every view and in the BOM.
            var rear = structure.TotalLength;
            Assert.Contains(DynamicDepthGeometry.BoundaryPostOffsets(structure, new DynamicDepthRange(1, 2)),
                offset => System.Math.Abs(offset - rear) <= 1e-6);

            var cabeceraEnd = structure.Modules[0].EndX;
            var lateral = new PushBackSystemLateralBuilder().Build(system, Catalog).Flatten().Instances;
            Assert.Contains(lateral, instance => instance.Role == HeaderBlockRole.Post
                                                 && instance.ConnectionAnchor.X > cabeceraEnd + 1.0);
        }

        [Fact]
        public void TwoDeep_TheBomBuysOneCabeceraAndOneClosingPostPerLine()
        {
            // Two fronts: three post lines. Each line has the two posts of its cabecera and the post that closes the
            // separator: 3 x (2 + 1) = 9 posts. Two cabeceras would have been 3 x 4 = 12. Without the reinforcement, so that
            // the count tells the two apart: the reinforced closing post is PushBackClosingPostTests'.
            var (state, inputs, assembler) = Editor(palletsDeep: 2, fronts: 2);
            inputs.DerivedPostReinforced = false;

            var bom = Compute(state, inputs, assembler).Bom;

            Assert.Equal(9, Posts(bom));
        }

        [Theory]
        [InlineData(3, new[] { true, false, true })]
        [InlineData(4, new[] { true, false, false, true })]
        [InlineData(5, new[] { true, false, true, false, true })]
        public void OtherDepths_KeepTheirRecipe(int palletsDeep, bool[] headers)
        {
            var (state, inputs, assembler) = Editor(palletsDeep);

            Assert.Equal(headers, Headers(Compute(state, inputs, assembler).System.Structure));
        }

        [Fact]
        public void TheDinamico_StillPutsTwoCabecerasBackToBack()
        {
            var pallet = new PalletSpecification(42.0, 48.0, 60.0, 1000.0, "kg");
            var structure = new DynamicRackSystemBuilder(Catalog).BuildDefault(
                pallet, 2, RackFrameTemplateCatalog.Default, Catalog.Defaults?.Post, 100.0);

            Assert.Equal(
                new[] { DynamicRackModuleKind.HeaderStart, DynamicRackModuleKind.HeaderEnd },
                structure.Modules.Select(module => module.Kind).ToArray());
        }

        [Fact]
        public void ARackSavedWithTwoCabeceras_IsRebuiltAsCabeceraSeparador_WhenTheEditorRecomputes()
        {
            var (state, inputs, assembler) = Editor(palletsDeep: 2);
            var first = Compute(state, inputs, assembler);
            assembler.AcceptComputation(state, first);

            // The baseline of a rack saved before the fix: the second position is a cabecera.
            var saved = state.WorkingBaseline.Structure;
            saved.Modules[1].Kind = DynamicRackModuleKind.HeaderEnd;
            saved.Modules[1].UseCalculatedHeaderConfiguration = true;
            saved.Modules[1].AssociatedFrameConfiguration = new RackFrameProjectStore().DeepCopy(saved.Modules[0].AssociatedFrameConfiguration);
            Assert.Equal(new[] { true, true }, Headers(saved));

            var structure = Compute(state, inputs, assembler).System.Structure;

            Assert.Equal(new[] { true, false }, Headers(structure));
            Assert.Equal(saved.Modules[0].ModuleId, structure.Modules[0].ModuleId);
        }

        [Fact]
        public void TheShapeCheck_OnlyTellsApartTheTwoDeepPushBack()
        {
            var pallet = new PalletSpecification(42.0, 48.0, 60.0, 1000.0, "kg");
            var builder = new DynamicRackSystemBuilder(Catalog);
            var flowLayout = new DynamicDepthLayout(new DynamicDepthRange(1, 2), 2, new[] { new DynamicDepthRange(1, 2) });
            var pushBackLayout = flowLayout.WithPattern(DynamicDepthPattern.PushBack);
            var twoCabeceras = builder.BuildDefault(pallet, flowLayout, RackFrameTemplateCatalog.Default, Catalog.Defaults?.Post, 100.0);
            var cabeceraSeparador = builder.BuildDefault(pallet, pushBackLayout, RackFrameTemplateCatalog.Default, Catalog.Defaults?.Post, 100.0);

            Assert.True(DynamicDepthGeometry.Matches(twoCabeceras, flowLayout));
            Assert.False(DynamicDepthGeometry.Matches(twoCabeceras, pushBackLayout));
            Assert.True(DynamicDepthGeometry.Matches(cabeceraSeparador, pushBackLayout));
        }

        [Theory]
        [InlineData(false)]
        [InlineData(true)]
        public void ACompositeTwoDeep_PutsTheCabeceraAtEachEntrance_AndTheSeparatorsTowardTheGap(bool centralSeparator)
        {
            var computation = Composite(palletsDeep: 2, centralSeparator);

            // Saved and reopened: the same answer, from the resolver alone.
            foreach (var structure in new[] { computation.System.Structure, new PushBackResolver(Catalog).Resolve(computation.Design).Structure })
            {
                var kinds = structure.Modules.ToDictionary(module => module.ModuleId, module => module.Kind);
                Assert.True(structure.Modules.Single(module => module.ModuleId == "M1").IsHeader);
                Assert.Equal(DynamicRackModuleKind.Separator, kinds["M2"]);
                Assert.True(structure.Modules.Single(module => module.ModuleId == "B:M1").IsHeader);
                Assert.Equal(DynamicRackModuleKind.Separator, kinds["B:M2"]);
                Assert.Equal(2, structure.Modules.Count(module => module.IsHeader));
            }
        }

        [Fact]
        public void ACompositeTwoDeepWithAGap_ClosesEachSeparatorWithAPostAtTheGap()
        {
            var computation = Composite(palletsDeep: 2, centralSeparator: false);
            var structure = computation.System.Structure;
            var innerA = structure.Modules.Single(module => module.ModuleId == "M2").EndX;
            var innerB = structure.Modules.Single(module => module.ModuleId == "B:M2").StartX;

            // Each side ends at the gap on its own post line, in the lateral and in the BOM.
            var lateral = new PushBackSystemLateralBuilder().Build(computation.System, Catalog).Flatten().Instances
                .Where(instance => instance.Role == HeaderBlockRole.Post)
                .Select(instance => instance.ConnectionAnchor.X)
                .ToList();
            Assert.Contains(lateral, x => System.Math.Abs(x - innerA) <= 6.0);
            Assert.Contains(lateral, x => System.Math.Abs(x - innerB) <= 6.0);

            // Three post lines: 2 cabeceras x 2 posts + 2 reinforced closing posts x 2 profiles = 8 per line, 24 in all,
            // each closing post once.
            Assert.Equal(24, Posts(computation.Bom));
        }
    }
}
