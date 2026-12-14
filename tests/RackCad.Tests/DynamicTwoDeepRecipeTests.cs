using System.Linq;
using RackCad.Application.Bom;
using RackCad.Application.Catalogs;
using RackCad.Application.Drawing;
using RackCad.Application.Persistence;
using RackCad.Application.Systems.Dynamic;
using RackCad.Application.VentanaRackCad;
using RackCad.Domain.Systems.Dynamic;
using RackCad.Domain.Systems.Shared;
using Xunit;

namespace RackCad.Tests
{
    /// <summary>
    /// The Dinamico two pallets deep follows the Push Back recipe (Owner, 2026-12-14: «el dinámico debe de seguir la misma
    /// receta que el pushback en el 2 de fondo»).
    ///
    /// <para>
    /// It used to put two cabeceras back to back. Now it is the Push Back's: the cabecera at position 1 (X=0, the exit of a
    /// pallet flow), then a separator, closed at the other end (the entrance) by the closing post, turned inward and
    /// reinforced like a derived post (<see cref="DynamicDepthGeometry.ClosingPostSide"/>). The depth of the rack, the
    /// entrance and exit beams and the safety elements stay where they were: the closing post's outer face is where the
    /// cabecera's was. Every other depth keeps its recipe.
    /// </para>
    /// </summary>
    public class DynamicTwoDeepRecipeTests
    {
        private static RackCatalog Catalog => JsonRackCatalogProvider.FromBaseDirectory().Load();

        private static DynamicRackDesign Design(bool reinforced = true, int fronts = 2)
        {
            var design = new DynamicRackDesign
            {
                Pallet = new PalletSpecification(42.0, 48.0, 60.0, 1000.0, "kg"),
                PalletsDeep = 2,
                LoadLevels = 3,
                FirstLevelHeight = 6.0,
                BeamDepth = 4.0,
                DerivedPostReinforced = reinforced
            };
            for (var front = 0; front < fronts; front++)
            {
                design.Fronts.Add(new DynamicRackFrontDesign { PalletCount = 1, LoadLevels = 3, PalletsDeep = 2, DepthStartPosition = 1 });
            }

            return design;
        }

        private static DynamicRackSystem Resolve(DynamicRackDesign design)
            => new DynamicRackSystemResolver(Catalog).Resolve(design).System;

        private static double Profile(DynamicRackSystem system)
            => CatalogLookup.Local(Catalog, DynamicFrontGeometry.PostId(system, Catalog), "FIN_POSTE",
                DynamicRackDefaults.IntermediateBeamView).X;

        [Fact]
        public void TwoDeep_IsCabeceraThenSeparador_AndKeepsTheDepth()
        {
            var system = Resolve(Design());

            Assert.Equal(
                new[] { DynamicRackModuleKind.HeaderStart, DynamicRackModuleKind.Separator },
                system.Modules.Select(module => module.Kind).ToArray());
            Assert.Equal(2.0 * (system.Pallet.Depth + DynamicRackDefaults.HeaderEndAllowance), system.TotalLength, 6);
        }

        [Theory]
        [InlineData(3, new[] { true, false, true })]
        [InlineData(4, new[] { true, false, false, true })]
        [InlineData(5, new[] { true, false, true, false, true })]
        public void OtherDepths_KeepTheirRecipe(int palletsDeep, bool[] headers)
        {
            var design = Design();
            design.PalletsDeep = palletsDeep;
            foreach (var front in design.Fronts) front.PalletsDeep = palletsDeep;

            Assert.Equal(headers, Resolve(design).Modules.Select(module => module.IsHeader).ToArray());
        }

        [Fact]
        public void TheSeparatorIsClosedAtTheEntrance_ByAPostTurnedInward_ReinforcedLikeTheDerivedPost()
        {
            var system = Resolve(Design());
            var rear = system.TotalLength;
            var profile = Profile(system);

            Assert.Equal(DynamicClosingPostSide.End, DynamicDepthGeometry.ClosingPostSide(system, rear));
            var posts = new DynamicSystemLateralBuilder().Build(system, Catalog).Flatten().Instances
                .Where(instance => instance.Role == HeaderBlockRole.Post && instance.ConnectionAnchor.X > system.Modules[0].EndX + 1.0)
                .ToList();
            // The post at the rear end, mirrored (it faces -X, into the rack), and its reinforcement one profile inside.
            Assert.Contains(posts, post => post.MirroredX && System.Math.Abs(post.ConnectionAnchor.X - rear) <= 1e-6);
            Assert.Contains(posts, post => post.MirroredX && System.Math.Abs(post.ConnectionAnchor.X - (rear - profile)) <= 1e-6);
            Assert.Equal(2, posts.Count);
        }

        [Fact]
        public void TheEntranceAndExitBeams_StayAtTheEndsOfTheRack()
        {
            var system = Resolve(Design());

            var placements = DynamicLoadBeamGeometry.Placements(system);

            Assert.All(placements.Where(placement => placement.IsEntrance), placement => Assert.Equal(system.TotalLength, placement.X, 6));
            Assert.All(placements.Where(placement => !placement.IsEntrance), placement => Assert.Equal(0.0, placement.X, 6));
        }

        [Fact]
        public void TheFormedSeparator_EndsOnTheReinforcementOfTheClosingPost()
        {
            var system = Resolve(Design());
            var separator = system.Modules[1];

            DynamicSeparatorGeometry.FormedAt(system, separator, Catalog, 0, 0.0, out var start, out var length);

            Assert.Equal(separator.StartX, start, 6);
            Assert.Equal(system.TotalLength - 2.0 * Profile(system), start + length, 6);
        }

        [Fact]
        public void TheBom_BuysOneCabeceraAndOneClosingPostPerLine()
        {
            // Two fronts: three post lines. Each line has the two posts of its cabecera and the post that closes the
            // separator: 3 x (2 + 1) = 9 posts. Two cabeceras would have been 3 x 4 = 12. Without the reinforcement, so
            // that the count tells the two apart.
            var system = Resolve(Design(reinforced: false));

            var bom = SystemBomBuilder.Build(system, Catalog);

            Assert.Equal(9, bom.Lines.Where(line => line.Category == BomBuilder.Post).Sum(line => line.Quantity));
        }

        [Fact]
        public void ADinamicoSavedWithTwoCabeceras_IsRebuiltAsCabeceraSeparador_WhenTheEditorRecomputes()
        {
            var catalog = Catalog;
            var editor = DynamicDraftEditor.CreateNew(catalog);
            foreach (var front in editor.Matrix.Fronts)
            {
                front.PalletsDeep = 2;
                front.DepthStartPosition = 1;
            }

            Assert.True(editor.Recompose(), editor.LastError);
            var saved = editor.SnapshotForWrite().Design;
            Assert.Equal(new[] { true, false }, saved.Modules.Select(module => module.IsHeader).ToArray());

            // A rack saved before 2026-12-14: the second position is a cabecera.
            saved.Modules[1].Kind = DynamicRackModuleKind.HeaderEnd;
            saved.Modules[1].UseCalculatedHeaderConfiguration = true;
            saved.Modules[1].HeaderConfiguration = new RackFrameProjectStore().DeepCopy(saved.Modules[0].HeaderConfiguration);
            var reopened = new DynamicDraftEditor(catalog);
            reopened.LoadFrom(saved, "Rack");
            Assert.Equal(new[] { true, true }, reopened.System.Modules.Select(module => module.IsHeader).ToArray());

            Assert.True(reopened.Recompose(), reopened.LastError);

            Assert.Equal(new[] { true, false }, reopened.System.Modules.Select(module => module.IsHeader).ToArray());
        }
    }
}
