using System.Collections.Generic;
using System.Linq;
using RackCad.Application.Catalogs;
using RackCad.Application.Drawing;
using RackCad.Application.ComputedParameters;
using RackCad.Application.Persistence;
using RackCad.Application.RackFrames;
using RackCad.Application.Systems.Selective;
using RackCad.Application.Systems.Shared;
using RackCad.Domain.RackFrames;
using RackCad.Domain.Systems.Selective;
using Xunit;

namespace RackCad.Tests
{
    /// <summary>
    /// Fase 1 of doble profundidad: each fondo (back-to-back side) carries its OWN levels/heights while sharing the
    /// horizontal grid (bay widths) with fondo 0, so the posts stay aligned. A fondo's bay with no levels is an empty
    /// frente (a building column). Frontal is fondo 0; lateral/planta/BOM reflect every fondo's own content.
    /// </summary>
    public class SelectivePerFondoTests
    {
        private const string PostId = TestCatalogIds.Profiles.Posts.Standard;
        private const string BeamId = TestCatalogIds.Profiles.Beams.SelectiveThreeRivet;

        private static RackCatalog Catalog => JsonRackCatalogProvider.FromBaseDirectory().Load();

        /// <summary>A bay with <paramref name="cellCount"/> levels (FloorBeam so cells == resolved levels, predictable).</summary>
        private static SelectiveBayDesign Bay(int cellCount, double frente = 40.0)
        {
            var bay = new SelectiveBayDesign { FloorBeam = cellCount > 0 };
            for (var c = 0; c < cellCount; c++)
            {
                bay.Levels.Add(new SelectiveCell { Pallet = new Tarima { Frente = frente, Alto = 45.0 }, PalletCount = 2, BeamId = BeamId, BeamPeralte = 4.0 });
            }

            return bay;
        }

        /// <summary>2 fondos, 2 bays: fondo 0 taller (3 levels/bay), fondo 1 shorter (2 levels/bay).</summary>
        private static SelectivePalletDesign PerFondoDesign()
        {
            var design = new SelectivePalletDesign
            {
                PostId = PostId, PostPeralte = 3.0, PalletTolerance = 4.0, VerticalClearance = 6.0, PalletDepth = 48.0, DepthCount = 2
            };
            design.SeparatorLengths.Add(8.0);
            design.Bays.Add(Bay(3));
            design.Bays.Add(Bay(3));
            design.ExtraFondoBays.Add(new List<SelectiveBayDesign> { Bay(2), Bay(2) });
            return design;
        }

        /// <summary>
        /// I-72 A-7: a front with a structural end NAMES a larguero of troquel redondo. The resolver no longer replaces
        /// the one of the fixture, so the tests of a structural rack choose it (SelectiveStructuralBeamTests covers the rule).
        /// </summary>
        private static SelectivePalletDesign WithRoundBeams(SelectivePalletDesign design)
        {
            foreach (var level in design.Bays.Concat(design.ExtraFondoBays.SelectMany(bays => bays)).SelectMany(bay => bay.Levels))
            {
                level.BeamId = "LARGUERO_ESCALON_TROQUEL_REDONDO";
            }

            return design;
        }

        [Fact]
        public void Lateral_DobleProfundidad_DrawsSeparadoresInTheGap()
        {
            var system = new SelectiveGeometryResolver().Resolve(PerFondoDesign(), Catalog);
            var cortes = new SelectiveLateralBuilder().Cortes(system, Catalog);

            Assert.NotEmpty(cortes);
            var separadores = cortes[0].Largueros.Where(x => x.Role == HeaderBlockRole.Separator).ToList();
            Assert.True(separadores.Count >= 2); // stacked vertically, at least MinCount
            Assert.All(separadores, s => Assert.Equal("SEPARADOR_DE_CABECERA_FORMADA_DE_CINTA_CALIBRE_12_FRONTAL", s.BlockName));
            Assert.All(separadores, s => Assert.True(s.DynamicParameters[SelectiveRackDefaults.LengthParam] > 0.0)); // span the gap
        }

        [Fact]
        public void Planta_DobleProfundidad_DrawsSeparadoresInTheGap()
        {
            var system = new SelectiveGeometryResolver().Resolve(PerFondoDesign(), Catalog);
            var separadores = new SelectivePlantaBuilder().Build(system, Catalog)
                .Where(x => x.Role == HeaderBlockRole.Separator).ToList();

            // 2 fondos reaching all 3 frente posts, one gap → one separador per frente post.
            Assert.Equal(3, separadores.Count);
            Assert.All(separadores, s => Assert.Equal("SEPARADOR_DE_CABECERA_FORMADA_DE_CINTA_CALIBRE_12_PLANTA", s.BlockName));
            Assert.All(separadores, s => Assert.True(s.DynamicParameters[SelectiveRackDefaults.LengthParam] > 0.0)); // span the gap
        }

        [Fact]
        public void Bom_Separador_CountsFromLateralStack()
        {
            var system = new SelectiveGeometryResolver().Resolve(PerFondoDesign(), Catalog);
            var bom = SelectiveBomBuilder.Build(system, Catalog);

            var separadores = bom.Components.Where(
                c => c.ProfileId == TestCatalogIds.Profiles.Spacers.Header).ToList();
            Assert.NotEmpty(separadores);
            Assert.All(separadores, c => Assert.Equal(SelectiveBomBuilder.Separador, c.Category));
            Assert.All(separadores, c => Assert.True(c.Length > 0.0)); // the fondo gap
            // Its description is the real display name from secciones.csv (not the hardcoded id).
            Assert.All(separadores, c => Assert.Equal("Separador de cabecera formado calibre 12", c.Description));
            Assert.Contains(Catalog.SpacerProfiles,
                s => s.Id == TestCatalogIds.Profiles.Spacers.Header); // loaded into the catalog

            // The BOM total equals the drawn lateral stack (frentes × gaps × levels), NOT the planta's collapsed count.
            var lateralStack = new SelectiveLateralBuilder().Cortes(system, Catalog)
                .Sum(c => c.Largueros.Count(x => x.Role == HeaderBlockRole.Separator));
            Assert.Equal(lateralStack, separadores.Sum(c => c.Quantity));
        }

        [Theory]
        [InlineData(3, 3, 3)]
        [InlineData(3, 4, 3)]
        [InlineData(4, 3, 3)]
        [InlineData(4, 4, 4)]
        public void StructuralSeparatorUsesBothPostOriginsAndCountsTheLateralStack(int firstWidth, int secondWidth, double expected)
        {
            const string separator = "SEPARADOR_DE_CABECERA_ESTRUCTURAL_DE_CINTA_CALIBRE_14";
            var catalog = Catalog;
            var design = WithRoundBeams(PerFondoDesign());
            design.HeaderConstruction = FrameConstruction.StructuralBolted;
            var first = StructuralHeaderFixtures.Reference();
            var second = StructuralHeaderFixtures.Reference();
            first.RightPost.PostCatalogId = firstWidth == 4 ? StructuralHeaderFixtures.FourInchPost : StructuralHeaderFixtures.Post;
            second.LeftPost.PostCatalogId = secondWidth == 4 ? StructuralHeaderFixtures.FourInchPost : StructuralHeaderFixtures.Post;
            design.PostCabeceras.Add(first);
            design.ExtraFondoPostCabeceras.Add(new List<RackFrameConfiguration> { second });
            var store = new SelectivePalletDesignStore();
            var copy = store.Deserialize(store.Serialize(SelectivePalletDesignDocument.From(design, "i72", "Prueba"))).ToDomain();
            var system = new SelectiveGeometryResolver().Resolve(copy, catalog);

            var planta = new SelectivePlantaBuilder().Build(system, catalog);
            var atFirstPost = Assert.Single(planta, item => item.PieceId == separator && item.Insertion.Y == 0);
            Assert.Equal(42.0, atFirstPost.Insertion.X);
            Assert.Equal(expected, atFirstPost.DynamicParameters["Distance1"]);
            Assert.Equal(8.0, atFirstPost.DynamicParameters["LONGITUD"]);

            var lateral = new SelectiveLateralBuilder().Cortes(system, catalog);
            var stack = lateral[0].Largueros.Where(item => item.PieceId == separator).ToList();
            Assert.NotEmpty(stack);
            Assert.All(stack, item =>
            {
                Assert.Equal(42.0, item.Insertion.X);
                Assert.Equal(0.875, item.Insertion.Y % 4.0, 6);
                Assert.DoesNotContain("Distance1", item.DynamicParameters.Keys);
            });
            var bom = SelectiveBomBuilder.Build(system, catalog);
            var total = Assert.Single(bom.Components, component => component.ProfileId == separator);
            Assert.Equal(lateral.Sum(cut => cut.Largueros.Count(item => item.PieceId == separator)), total.Quantity);
        }

        [Fact]
        public void TheLateralCutOfARackIsBuiltByTheBuilderOfTheSystemsWhateverItsType()
        {
            // I-72 A-9 (H-4 of the smoke of A-8). «Actualizar» redrew the lateral cut of a Selectivo with the builder of the
            // loose FORMED cabecera: given the cut of a structural rack it refuses it, and the view kept its old drawing while
            // the frontal and the planta changed. The cut of a RACK is built by the builder of the systems, for both types.
            var catalog = Catalog;
            var structuralDesign = WithRoundBeams(PerFondoDesign());
            structuralDesign.HeaderConstruction = FrameConstruction.StructuralBolted;
            var structural = new SelectiveLateralBuilder().Cortes(new SelectiveGeometryResolver().Resolve(structuralDesign, catalog), catalog);

            Assert.NotEmpty(structural);
            Assert.All(structural, cut =>
            {
                Assert.Equal(FrameConstruction.StructuralBolted, cut.Cabecera.Construction);
                var parameters = LateralHeaderParametersFactory.FromConfiguration(cut.Cabecera);

                // What the redraw of the smoke answered, word for word.
                var refused = Assert.Throws<System.InvalidOperationException>(
                    () => new LateralHeaderLayoutBuilder().Build(cut.Cabecera, parameters, catalog));
                Assert.Equal("Esta operación es de la cabecera formada y recibió una cabecera estructural atornillada.", refused.Message);

                var layout = new LateralHeaderLayoutBuilder().BuildForSystem(cut.Cabecera, parameters, catalog);
                Assert.Equal(2, layout.Instances.Count(item => item.PieceId == StructuralHeaderFixtures.Post));
                Assert.DoesNotContain(layout.Instances, item => item.PieceId == PostId);
            });

            // A formed rack: the builder of the systems draws exactly what the one of the formed cabecera drew, so its
            // lateral views do not change with the route.
            var formed = new SelectiveLateralBuilder().Cortes(new SelectiveGeometryResolver().Resolve(PerFondoDesign(), catalog), catalog);

            Assert.NotEmpty(formed);
            Assert.All(formed, cut =>
            {
                var parameters = LateralHeaderParametersFactory.FromConfiguration(cut.Cabecera);
                var before = new LateralHeaderLayoutBuilder().Build(cut.Cabecera, parameters, catalog);
                var now = new LateralHeaderLayoutBuilder().BuildForSystem(cut.Cabecera, parameters, catalog);

                Assert.Equal(CutSignature(before.Instances), CutSignature(now.Instances));
                Assert.NotEmpty(now.Instances);
            });
        }

        private static string CutSignature(IEnumerable<HeaderBlockInstance> instances)
            => string.Join("\n", instances.Select(item => string.Join("|", item.PieceId, item.BlockName,
                item.Insertion.X.ToString("R", System.Globalization.CultureInfo.InvariantCulture),
                item.Insertion.Y.ToString("R", System.Globalization.CultureInfo.InvariantCulture),
                item.RotationRadians.ToString("R", System.Globalization.CultureInfo.InvariantCulture), item.MirroredX, item.MirroredY,
                string.Join(",", item.DynamicParameters.OrderBy(pair => pair.Key, System.StringComparer.Ordinal)
                    .Select(pair => pair.Key + "=" + pair.Value.ToString("R", System.Globalization.CultureInfo.InvariantCulture))))));

        [Fact]
        public void ASelectivoThatMixesTheTwoTypesIsNotResolved()
        {
            // I-72 A-8: a rack has ONE cabecera type. There is no Omega–CPS union to mount any more: the design that would
            // need one is refused by the resolver with its reason, in both directions, and the store does not read it.
            var catalog = Catalog;
            var formedRack = WithRoundBeams(PerFondoDesign());
            formedRack.PostCabeceras.Add(StructuralHeaderFixtures.Reference());
            var structuralRack = WithRoundBeams(PerFondoDesign());
            structuralRack.HeaderConstruction = FrameConstruction.StructuralBolted;
            structuralRack.ExtraFondoPostCabeceras.Add(new List<RackFrameConfiguration>
            {
                new RackFrameConfigurationFactory(catalog).Build(RackFrameTemplateCatalog.FindStandardOrDefault(), PostId, 120.0, 42.0)
            });

            foreach (var design in new[] { formedRack, structuralRack })
            {
                var refused = Assert.Throws<RackOutputBlockedException>(() => new SelectiveGeometryResolver().Resolve(design, catalog));
                Assert.Equal(RackHeaderType.MixedReason, refused.Message);

                var store = new SelectivePalletDesignStore();
                var json = store.Serialize(SelectivePalletDesignDocument.From(design, "i72", "Prueba"));
                Assert.Equal(StructuralSystemSchema.MixedRejection,
                    Assert.Throws<System.InvalidOperationException>(() => store.Deserialize(json).ToDomain()).Message);
            }
        }

        [Fact]
        public void StructuralBasePlateUsesTheSamePeralteInFrontalAndPlanta()
        {
            var catalog = Catalog;
            var design = WithRoundBeams(PerFondoDesign());
            design.DepthCount = 1;
            design.HeaderConstruction = FrameConstruction.StructuralBolted;
            design.DrawBasePlate = true;
            design.PostPeraltes.Add(4.0);
            design.PostPeraltes.Add(3.0);
            var system = new SelectiveGeometryResolver().Resolve(design, catalog);
            var frontal = new SelectiveFrontalBuilder().Build(system, catalog);
            var planta = new SelectivePlantaBuilder().Build(system, catalog);

            const string peralte = SelectiveRackDefaults.PeralteParam;
            var frontPlate = Assert.Single(frontal, instance => instance.PieceId == StructuralHeaderFixtures.WeldedBasePlate
                && instance.ConnectionAnchor.X == 0.0);
            var plantaPlate = Assert.Single(planta, instance => instance.PieceId == StructuralHeaderFixtures.WeldedBasePlate
                && instance.ConnectionAnchor.X == 0.0 && instance.ConnectionAnchor.Y == 0.0);
            Assert.Equal(5.0, plantaPlate.DynamicParameters[peralte]);
            Assert.Equal(plantaPlate.DynamicParameters[peralte], frontPlate.DynamicParameters[peralte]);
            Assert.DoesNotContain(frontal, instance => instance.PieceId == StructuralHeaderFixtures.WeldedBasePlate
                && instance.ConnectionAnchor.X > 0.0 && instance.DynamicParameters.ContainsKey(peralte));
        }

        [Fact]
        public void AStructuralSelectiveFrontUsesTheRoundBracketAtTheStructuralPunchElevation()
        {
            // The larguero of troquel redondo is CHOSEN (I-72 A-7): the resolver replaces nothing
            // (SelectiveStructuralBeamTests covers the larguero that does not connect).
            var design = WithRoundBeams(PerFondoDesign());
            design.DepthCount = 1;
            design.HeaderConstruction = FrameConstruction.StructuralBolted;
            var catalog = Catalog;
            var system = new SelectiveGeometryResolver().Resolve(design, catalog);
            Assert.All(system.Bays, bay =>
            {
                Assert.NotEmpty(bay.Levels);
                Assert.All(bay.Levels, beam =>
                {
                    Assert.Equal("LARGUERO_ESCALON_TROQUEL_REDONDO", beam.BeamId);
                    Assert.Equal(0.875, beam.Y % 4.0, 6);
                });
            });
            var frontal = new SelectiveFrontalBuilder().Build(system, catalog);
            Assert.Contains(frontal, item => item.PieceId == StructuralHeaderFixtures.Post);
            Assert.Contains(frontal, item => item.Role == HeaderBlockRole.Beam
                && item.PieceId == "LARGUERO_ESCALON_TROQUEL_REDONDO");
        }

        private const string TopeId = TestCatalogIds.Safety.Stops.Beam;
        private const string PosteTopeId = TestCatalogIds.Safety.Stops.Post;

        [Fact]
        public void PosteTopeVariant_ReusesTopePlacementBomAndRoundTrip()
        {
            var design = PerFondoDesign();
            design.SafetySelections.Add(new SelectiveSafetySelection
            {
                ElementId = PosteTopeId,
                Side = SafetySide.Both,
                TopeFrontal = true
            });
            var system = new SelectiveGeometryResolver().Resolve(design, Catalog);

            var frontal = new SelectiveFrontalBuilder().Build(SelectiveDepthLayout.FondoSystemView(system, 0), Catalog)
                .Where(x => x.Role == HeaderBlockRole.Tope).ToList();
            var lateral = new SelectiveLateralBuilder().Cortes(system, Catalog)
                .SelectMany(c => c.Largueros).Where(x => x.Role == HeaderBlockRole.Tope).ToList();
            var planta = new SelectivePlantaBuilder().Build(system, Catalog)
                .Where(x => x.Role == HeaderBlockRole.Tope).ToList();

            Assert.NotEmpty(frontal);
            Assert.NotEmpty(lateral);
            Assert.NotEmpty(planta);
            Assert.All(frontal, x => Assert.Equal(PosteTopeId + "_FRONTAL", x.BlockName));
            Assert.All(lateral, x => Assert.Equal(PosteTopeId + "_LATERAL", x.BlockName));
            Assert.All(planta, x => Assert.Equal(PosteTopeId + "_PLANTA", x.BlockName));

            var bom = SelectiveBomBuilder.Build(system, Catalog);
            Assert.Contains(bom.Components, c => c.ProfileId == PosteTopeId);

            var store = new SelectivePalletDesignStore();
            var restored = store.Deserialize(store.Serialize(SelectivePalletDesignDocument.From(design, "id", "Rack"))).ToDomain();
            Assert.Equal(PosteTopeId, Assert.Single(restored.SafetySelections).ElementId);
        }

        [Fact]
        public void TopeFamily_MalformedDuplicateSelections_UsesOnlyTheFirstVariant()
        {
            var design = PerFondoDesign();
            design.SafetySelections.Add(new SelectiveSafetySelection { ElementId = TopeId, Side = SafetySide.Both });
            design.SafetySelections.Add(new SelectiveSafetySelection { ElementId = PosteTopeId, Side = SafetySide.Both });
            var system = new SelectiveGeometryResolver().Resolve(design, Catalog);

            var lateral = new SelectiveLateralBuilder().Cortes(system, Catalog)
                .SelectMany(c => c.Largueros).Where(x => x.Role == HeaderBlockRole.Tope).ToList();
            Assert.NotEmpty(lateral);
            Assert.All(lateral, x => Assert.Equal(TopeId, x.PieceId));

            var bom = SelectiveBomBuilder.Build(system, Catalog);
            Assert.Contains(bom.Components, c => c.ProfileId == TopeId);
            Assert.DoesNotContain(bom.Components, c => c.ProfileId == PosteTopeId);
        }

        [Fact]
        public void Lateral_Tope_DrawsPerLevelAtCentralBack_WithSaque()
        {
            var design = PerFondoDesign();
            design.SafetySelections.Add(new SelectiveSafetySelection { ElementId = TopeId, Side = SafetySide.Both });
            var system = new SelectiveGeometryResolver().Resolve(design, Catalog);

            var topes = new SelectiveLateralBuilder().Cortes(system, Catalog)
                .SelectMany(c => c.Largueros).Where(x => x.Role == HeaderBlockRole.Tope).ToList();

            Assert.NotEmpty(topes);
            Assert.All(topes, t => Assert.Equal("LARGUERO_ESCALON_TOPE_DE_3_LATERAL", t.BlockName));
            Assert.All(topes, t => Assert.Equal(3.0, t.DynamicParameters["SAQUE"], 3)); // default saque

            // Each tope lands ON the TROQUEL_SEPARADOR grid: (Y − mateBase) is a whole number of pasos (2").
            const double mateBaseY = 2.1563, paso = 2.0;
            Assert.All(topes, t =>
            {
                var k = (t.Insertion.Y - mateBaseY) / paso;
                Assert.Equal(System.Math.Round(k), k, 3);
            });
        }

        [Fact]
        public void Planta_Tope_DrawsAtCentralBack_WithLongitud()
        {
            var design = PerFondoDesign();
            design.SafetySelections.Add(new SelectiveSafetySelection { ElementId = TopeId, Side = SafetySide.Both });
            var system = new SelectiveGeometryResolver().Resolve(design, Catalog);

            var topes = new SelectivePlantaBuilder().Build(system, Catalog).Where(x => x.Role == HeaderBlockRole.Tope).ToList();

            Assert.NotEmpty(topes);
            Assert.All(topes, t => Assert.Equal("LARGUERO_ESCALON_TOPE_DE_3_PLANTA", t.BlockName));
            Assert.All(topes, t => Assert.True(t.DynamicParameters[SelectiveRackDefaults.LengthParam] > 0.0)); // LONGITUD = larguero + ¼"
        }

        [Fact]
        public void Bom_Tope_CountsPerBayPerLevelAtCentralFondo()
        {
            var design = PerFondoDesign();
            design.SafetySelections.Add(new SelectiveSafetySelection { ElementId = TopeId, Side = SafetySide.Both });
            var system = new SelectiveGeometryResolver().Resolve(design, Catalog);
            var bom = SelectiveBomBuilder.Build(system, Catalog);

            var topes = bom.Components.Where(c => c.ProfileId == TopeId).ToList();
            Assert.NotEmpty(topes);
            Assert.All(topes, c => Assert.Equal(SelectiveBomBuilder.Tope, c.Category)); // ONLY under "Tope", never "Seguridad"
            Assert.DoesNotContain(bom.Components, c => c.Category == SelectiveBomBuilder.Safety && c.ProfileId == TopeId);
            Assert.All(topes, c => Assert.True(c.Length > 0.0)); // larguero + ¼"
            // One per larguero at the central fondo (fondo 0).
            var expected = SelectiveDepthLayout.BaysOfFondo(system, 0).Sum(b => b.Levels.Count);
            Assert.Equal(expected, topes.Sum(c => c.Quantity));
        }

        [Fact]
        public void Tope_GridOffCell_DropsFromBom_AndRoundTrips()
        {
            var design = PerFondoDesign();
            var sel = new SelectiveSafetySelection { ElementId = TopeId, Side = SafetySide.Both, TopeShared = false };
            sel.TopeOffCells.Add(new SelectiveGridCell { Frente = 0, Level = 0 }); // turn one cell off
            design.SafetySelections.Add(sel);

            // Round-trip preserves the off-cell + the shared flag.
            var store = new SelectivePalletDesignStore();
            var restored = store.Deserialize(store.Serialize(SelectivePalletDesignDocument.From(design, "id", "Rack"))).ToDomain();
            var rsel = restored.SafetySelections.Single(s => s.ElementId == TopeId);
            Assert.False(rsel.TopeShared);
            Assert.False(rsel.TopeAt(0, 0)); // the off cell
            Assert.True(rsel.TopeAt(0, 1));  // still on

            // BOM (shared): the off cell drops one tope from the central fondo's total.
            var sharedDesign = PerFondoDesign();
            var s2 = new SelectiveSafetySelection { ElementId = TopeId, Side = SafetySide.Both, TopeShared = true };
            s2.TopeOffCells.Add(new SelectiveGridCell { Frente = 0, Level = 0 });
            sharedDesign.SafetySelections.Add(s2);
            var system = new SelectiveGeometryResolver().Resolve(sharedDesign, Catalog);
            var total = SelectiveBomBuilder.Build(system, Catalog).Components.Where(c => c.ProfileId == TopeId).Sum(c => c.Quantity);
            var allOn = SelectiveDepthLayout.BaysOfFondo(system, 0).Sum(b => b.Levels.Count);
            Assert.Equal(allOn - 1, total);
        }

        [Fact]
        public void Tope_CustomSaque_RoundTrips_AndDrawn()
        {
            var design = PerFondoDesign();
            design.SafetySelections.Add(new SelectiveSafetySelection { ElementId = TopeId, Side = SafetySide.Both, TopeSaque = 5.0 });

            var store = new SelectivePalletDesignStore();
            var restored = store.Deserialize(store.Serialize(SelectivePalletDesignDocument.From(design, "id", "R"))).ToDomain();
            Assert.Equal(5.0, restored.SafetySelections.Single(s => s.ElementId == TopeId).TopeSaque, 3);

            var system = new SelectiveGeometryResolver().Resolve(design, Catalog);
            var topes = new SelectiveLateralBuilder().Cortes(system, Catalog)
                .SelectMany(c => c.Largueros).Where(x => x.Role == HeaderBlockRole.Tope).ToList();
            Assert.NotEmpty(topes);
            Assert.All(topes, t => Assert.Equal(5.0, t.DynamicParameters["SAQUE"], 3)); // the configured saque, not the default
        }

        [Fact]
        public void Tope_PerFondo_Both_CountsBothCentralBacks()
        {
            var design = PerFondoDesign();
            design.SafetySelections.Add(new SelectiveSafetySelection { ElementId = TopeId, Side = SafetySide.Both, TopeShared = false });
            var system = new SelectiveGeometryResolver().Resolve(design, Catalog);

            var total = SelectiveBomBuilder.Build(system, Catalog).Components.Where(c => c.ProfileId == TopeId).Sum(c => c.Quantity);
            // Per-fondo Both (2 fondos) = the central pair (fondos 0 and 1): both fondos' largueros carry a tope.
            var expected = SelectiveDepthLayout.BaysOfFondo(system, 0).Sum(b => b.Levels.Count)
                         + SelectiveDepthLayout.BaysOfFondo(system, 1).Sum(b => b.Levels.Count);
            Assert.Equal(expected, total);

            // Shared draws fewer (only the central fondo).
            design.SafetySelections.Clear();
            design.SafetySelections.Add(new SelectiveSafetySelection { ElementId = TopeId, Side = SafetySide.Both, TopeShared = true });
            var sharedSystem = new SelectiveGeometryResolver().Resolve(design, Catalog);
            var shared = SelectiveBomBuilder.Build(sharedSystem, Catalog).Components.Where(c => c.ProfileId == TopeId).Sum(c => c.Quantity);
            Assert.True(shared < total);
        }

        [Fact]
        public void Frontal_Tope_OnlyWhenToggleOn()
        {
            var offDesign = PerFondoDesign();
            offDesign.SafetySelections.Add(new SelectiveSafetySelection { ElementId = TopeId, TopeShared = true, TopeFrontal = false });
            var offSystem = new SelectiveGeometryResolver().Resolve(offDesign, Catalog);
            Assert.DoesNotContain(
                new SelectiveFrontalBuilder().Build(SelectiveDepthLayout.FondoSystemView(offSystem, 0), Catalog),
                x => x.Role == HeaderBlockRole.Tope);

            var onDesign = PerFondoDesign();
            onDesign.SafetySelections.Add(new SelectiveSafetySelection { ElementId = TopeId, TopeShared = true, TopeFrontal = true, TopeSaque = 3.0 });
            var onSystem = new SelectiveGeometryResolver().Resolve(onDesign, Catalog);
            var topes = new SelectiveFrontalBuilder().Build(SelectiveDepthLayout.FondoSystemView(onSystem, 0), Catalog)
                .Where(x => x.Role == HeaderBlockRole.Tope).ToList();

            Assert.NotEmpty(topes);
            Assert.All(topes, t => Assert.Equal("LARGUERO_ESCALON_TOPE_DE_3_FRONTAL", t.BlockName));
            Assert.All(topes, t => Assert.True(t.DynamicParameters[SelectiveRackDefaults.LengthParam] > 0.0)); // spans the bay
            Assert.All(topes, t => Assert.Equal(3.0, t.DynamicParameters["SAQUE"], 3));
        }

        [Fact]
        public void Tope_NotSelected_NoneDrawn()
        {
            var system = new SelectiveGeometryResolver().Resolve(PerFondoDesign(), Catalog);
            Assert.DoesNotContain(new SelectivePlantaBuilder().Build(system, Catalog), x => x.Role == HeaderBlockRole.Tope);
            Assert.DoesNotContain(new SelectiveLateralBuilder().Cortes(system, Catalog).SelectMany(c => c.Largueros), x => x.Role == HeaderBlockRole.Tope);
        }

        [Fact]
        public void Lateral_SingleFondo_HasNoSeparadores()
        {
            var design = new SelectivePalletDesign { PostId = PostId, PostPeralte = 3.0, PalletTolerance = 4.0, VerticalClearance = 6.0, PalletDepth = 48.0 };
            design.Bays.Add(Bay(3));
            design.Bays.Add(Bay(3));
            var cortes = new SelectiveLateralBuilder().Cortes(new SelectiveGeometryResolver().Resolve(design, Catalog), Catalog);

            Assert.All(cortes, c => Assert.DoesNotContain(c.Largueros, x => x.Role == HeaderBlockRole.Separator));
        }

        [Fact]
        public void SeparatorLevelCalculator_100_CountsOneEvery100()
        {
            Assert.Equal(2, SeparatorLevelCalculator.Count(100, 100.0)); // floor(100/100)+1
            Assert.Equal(3, SeparatorLevelCalculator.Count(200, 100.0)); // floor(200/100)+1
            Assert.Equal(2, SeparatorLevelCalculator.Count(80, 100.0));  // min 2
            Assert.Equal(3, SeparatorLevelCalculator.Count(120));        // the dynamic default (60) is unchanged
        }

        [Fact]
        public void Resolve_PopulatesFondoBays_SharesWidths_KeepsOwnLevelsAndHeights()
        {
            var system = new SelectiveGeometryResolver().Resolve(PerFondoDesign(), Catalog);

            Assert.Equal(2, system.FondoBays.Count);
            Assert.Equal(3, system.FondoBays[0][0].Levels.Count); // fondo 0: 3 levels
            Assert.Equal(2, system.FondoBays[1][0].Levels.Count); // fondo 1: 2 levels

            // Shared horizontal grid: every fondo's bay adopts fondo 0's width, so the posts align.
            for (var i = 0; i < system.Bays.Count; i++)
            {
                Assert.Equal(system.FondoBays[0][i].BeamLength, system.FondoBays[1][i].BeamLength, 4);
            }

            // Distinct heights: fondo 0 (taller) governs the overall height; fondo 1 is shorter.
            var h0 = system.FondoBays[0].Max(b => b.Height);
            var h1 = system.FondoBays[1].Max(b => b.Height);
            Assert.True(h0 > h1, $"fondo 0 ({h0}) should be taller than fondo 1 ({h1})");
            Assert.Equal(h0, system.Height, 4);
        }

        [Fact]
        public void Lateral_EachFondoDrawsItsOwnLevelsAndCabecera()
        {
            var system = new SelectiveGeometryResolver().Resolve(PerFondoDesign(), Catalog);
            var depth = SelectiveDepthLayout.CabeceraDepthOfFondo(system, 0); // frame depth = tarima 48 − 6 = 42
            var offsets = SelectiveDepthLayout.Offsets(system); // [0, 50]

            var corte = new SelectiveLateralBuilder().Cortes(system, Catalog).First(c => c.PostIndex == 0);

            int BeamsAt(double front, double back) => corte.Largueros.Count(b => b.Role == HeaderBlockRole.Beam
                && (System.Math.Abs(b.Insertion.X - front) < 1e-6 || System.Math.Abs(b.Insertion.X - back) < 1e-6));

            var f0 = BeamsAt(offsets[0], offsets[0] + depth);
            var f1 = BeamsAt(offsets[1], offsets[1] + depth);

            // Post 0 touches bay 0 only: fondo 0 has 3 levels, fondo 1 has 2 — each ×2 (front+back).
            Assert.Equal(system.FondoBays[0][0].Levels.Count * 2, f0);
            Assert.Equal(system.FondoBays[1][0].Levels.Count * 2, f1);
            Assert.True(f0 > f1);

            // fondo 1's own cabecera is present (its posts at the fondo-1 offset).
            Assert.Contains(corte.Largueros, i => i.Role == HeaderBlockRole.Post && System.Math.Abs(i.Insertion.X - offsets[1]) < 1e-6);
        }

        [Fact]
        public void Planta_EmptyBayInAFondo_IsAColumn_NoLargueroThere()
        {
            var design = new SelectivePalletDesign
            {
                PostId = PostId, PostPeralte = 3.0, PalletTolerance = 4.0, VerticalClearance = 6.0, PalletDepth = 48.0, DepthCount = 2
            };
            design.SeparatorLengths.Add(8.0);
            design.Bays.Add(Bay(3));
            design.Bays.Add(Bay(3));
            // fondo 1: bay 0 has levels, bay 1 is EMPTY (a building column blocks that frente).
            design.ExtraFondoBays.Add(new List<SelectiveBayDesign> { Bay(2), Bay(0) });

            var system = new SelectiveGeometryResolver().Resolve(design, Catalog);
            var offsets = SelectiveDepthLayout.Offsets(system); // [0, 56]

            var beams = new SelectivePlantaBuilder().Build(system, Catalog).Where(i => i.Role == HeaderBlockRole.Beam).ToList();

            // fondo 0: 2 bays × (front+back) = 4; fondo 1: only bay 0 (bay 1 is a column) × 2 = 2. Total 6, not 8.
            Assert.Equal(6, beams.Count);
            Assert.Equal(2, beams.Count(b => b.Insertion.X >= offsets[1])); // fondo 1 band (X past the separator)
            Assert.Equal(4, beams.Count(b => b.Insertion.X < offsets[1]));  // fondo 0 band
        }

        [Fact]
        public void Bom_SumsEachFondosRealContent_NotAFlatMultiplier()
        {
            var system = new SelectiveGeometryResolver().Resolve(PerFondoDesign(), Catalog);

            var bom = SelectiveBomBuilder.Build(system, Catalog);
            // Largueros are COMPONENTS now (perfil + 2 ménsulas); their total quantity is the beam count.
            var beamQty = bom.Components.Where(c => c.Category == SelectiveBomBuilder.Beam).Sum(c => c.Quantity);

            var f0Beams = system.FondoBays[0].Sum(b => b.Levels.Count);
            var f1Beams = system.FondoBays[1].Sum(b => b.Levels.Count);

            // Every fondo's real content, doubled for front + back cabeceras.
            Assert.Equal(2 * (f0Beams + f1Beams), beamQty);
            // NOT the naive "fondo 0 × 2 fondos" (which would over-count the shorter fondo 1).
            Assert.NotEqual(2 * 2 * f0Beams, beamQty);

            // Posts (flattened piece total): each cabecera component = 2 posts; (frentes+1) cabeceras per fondo × 2 fondos.
            var postQty = bom.Lines.Where(l => l.Category == SelectiveBomBuilder.Post).Sum(l => l.Quantity);
            Assert.Equal((system.Bays.Count + 1) * 2 * 2, postQty);
        }

        [Fact]
        public void Resolve_WiderPalletsInFondo1_StillAdoptFondo0Width_PostsStayAligned()
        {
            var design = new SelectivePalletDesign
            {
                PostId = PostId, PostPeralte = 3.0, PalletTolerance = 4.0, VerticalClearance = 6.0, PalletDepth = 48.0, DepthCount = 2
            };
            design.SeparatorLengths.Add(8.0);
            design.Bays.Add(Bay(3, frente: 40.0));
            // fondo 1's pallets are wider (48) — but the shared grid comes from fondo 0, so the width is fondo 0's.
            design.ExtraFondoBays.Add(new List<SelectiveBayDesign> { Bay(2, frente: 48.0) });

            var system = new SelectiveGeometryResolver().Resolve(design, Catalog);

            Assert.Equal(system.FondoBays[0][0].BeamLength, system.FondoBays[1][0].BeamLength, 4);
        }

        [Fact]
        public void Resolve_PerFondoDepth_DrivesOffsetsAndFondoDepths()
        {
            var design = new SelectivePalletDesign
            {
                PostId = PostId, PostPeralte = 3.0, PalletTolerance = 4.0, VerticalClearance = 6.0, PalletDepth = 48.0, DepthCount = 3
            };
            design.SeparatorLengths.Add(8.0);
            design.SeparatorLengths.Add(8.0);
            design.ExtraFondoDepths.Add(40.0); // fondo 1 = 40; fondo 0 = 48 (PalletDepth); fondo 2 inherits 48
            design.Bays.Add(Bay(2));
            design.Bays.Add(Bay(2));

            var system = new SelectiveGeometryResolver().Resolve(design, Catalog);

            Assert.Equal(new[] { 48.0, 40.0, 48.0 }, system.FondoDepths); // pallet depths (unchanged by the rule)
            Assert.Equal(40.0, SelectiveDepthLayout.DepthOfFondo(system, 1), 4);       // pallet
            Assert.Equal(34.0, SelectiveDepthLayout.CabeceraDepthOfFondo(system, 1), 4); // cabecera = 40 − 6

            var offsets = SelectiveDepthLayout.Offsets(system);
            Assert.Equal(0.0, offsets[0], 4);
            Assert.Equal(50.0, offsets[1], 4); // 0 + cabecera(fondo 0)=42 + sep=8
            Assert.Equal(92.0, offsets[2], 4); // 50 + cabecera(fondo 1)=34 + sep=8
        }

        [Fact]
        public void CabeceraDepth_UsesTheOverrideWhenSet_ElseTheRule()
        {
            var design = new SelectivePalletDesign
            {
                PostId = PostId, PostPeralte = 3.0, PalletTolerance = 4.0, VerticalClearance = 6.0, PalletDepth = 48.0, DepthCount = 2
            };
            design.SeparatorLengths.Add(8.0);
            design.CabeceraFondoOverrides.Add(30.0); // fondo 0: custom cabecera fondo (ignores the rule)
            design.CabeceraFondoOverrides.Add(0.0);  // fondo 1: blank -> derived (48 − 6 = 42)
            design.Bays.Add(Bay(2));

            var system = new SelectiveGeometryResolver().Resolve(design, Catalog);

            Assert.Equal(30.0, SelectiveDepthLayout.CabeceraDepthOfFondo(system, 0), 4); // override wins
            Assert.Equal(42.0, SelectiveDepthLayout.CabeceraDepthOfFondo(system, 1), 4); // rule: tarima 48 − 6
            Assert.Equal(48.0, SelectiveDepthLayout.DepthOfFondo(system, 0), 4);          // the pallet is untouched
        }

        [Fact]
        public void Lateral_PerFondoDepth_BackAtEachFondosOwnDepth()
        {
            var design = new SelectivePalletDesign
            {
                PostId = PostId, PostPeralte = 3.0, PalletTolerance = 4.0, VerticalClearance = 6.0, PalletDepth = 48.0, DepthCount = 2
            };
            design.SeparatorLengths.Add(8.0);
            design.ExtraFondoDepths.Add(40.0); // fondo 1 is shallower (its own fondo)
            design.Bays.Add(Bay(2));

            var system = new SelectiveGeometryResolver().Resolve(design, Catalog);
            var offsets = SelectiveDepthLayout.Offsets(system); // [0, 56]

            var corte = new SelectiveLateralBuilder().Cortes(system, Catalog).First(c => c.PostIndex == 0);

            // Cabecera depths: fondo 0 = 48−6 = 42, fondo 1 = 40−6 = 34. Back at 0+42 and offsets[1]+34 — beams AND fondo 1's cabecera post.
            var cab0 = SelectiveDepthLayout.CabeceraDepthOfFondo(system, 0); // 42
            var cab1 = SelectiveDepthLayout.CabeceraDepthOfFondo(system, 1); // 34
            Assert.Contains(corte.Largueros, b => b.Role == HeaderBlockRole.Beam && System.Math.Abs(b.Insertion.X - cab0) < 1e-6);
            Assert.Contains(corte.Largueros, b => b.Role == HeaderBlockRole.Beam && System.Math.Abs(b.Insertion.X - (offsets[1] + cab1)) < 1e-6);
            Assert.Contains(corte.Largueros, p => p.Role == HeaderBlockRole.Post && System.Math.Abs(p.Insertion.X - (offsets[1] + cab1)) < 1e-6);
        }

        [Fact]
        public void Resolve_ShorterFondo_KeepsOwnCount_SharesMasterPrefixWidths()
        {
            var design = new SelectivePalletDesign
            {
                PostId = PostId, PostPeralte = 3.0, PalletTolerance = 4.0, VerticalClearance = 6.0, PalletDepth = 48.0, DepthCount = 2
            };
            design.Bays.Add(Bay(3));
            design.Bays.Add(Bay(3));
            design.Bays.Add(Bay(3)); // fondo 0: 3 frentes (the longest → master)
            design.ExtraFondoBays.Add(new List<SelectiveBayDesign> { Bay(2) }); // fondo 1: only 1 frente

            var system = new SelectiveGeometryResolver().Resolve(design, Catalog);

            // Each fondo keeps its OWN frente count now (no padding to fondo 0). Fondo 0 is the longest (the master).
            Assert.Equal(3, system.FondoBays[0].Count);
            Assert.Single(system.FondoBays[1]);
            Assert.Equal(0, SelectiveDepthLayout.MasterFondoIndex(system));
            // Its one overlapping frente shares the master width so the posts coincide.
            Assert.Equal(system.FondoBays[0][0].BeamLength, system.FondoBays[1][0].BeamLength, 4);
        }

        [Fact]
        public void Resolve_LongerExtraFondo_IsMaster_ShorterFondoAdoptsItsWidths()
        {
            // A corner layout: fondo 0 has 3 frentes @ 40", fondo 1 has 6 frentes @ 48" (the longest → the width master).
            var design = new SelectivePalletDesign
            {
                PostId = PostId, PostPeralte = 3.0, PalletTolerance = 4.0, VerticalClearance = 6.0, PalletDepth = 48.0, DepthCount = 2
            };
            design.Bays.Add(Bay(2, 40.0));
            design.Bays.Add(Bay(2, 40.0));
            design.Bays.Add(Bay(2, 40.0));
            var fondo1 = new List<SelectiveBayDesign>();
            for (var i = 0; i < 6; i++) fondo1.Add(Bay(2, 48.0));
            design.ExtraFondoBays.Add(fondo1);

            var system = new SelectiveGeometryResolver().Resolve(design, Catalog);

            Assert.Equal(3, system.FondoBays[0].Count); // fondo 0 keeps its 3 frentes
            Assert.Equal(6, system.FondoBays[1].Count); // fondo 1 keeps its 6 — no truncation
            Assert.Equal(1, SelectiveDepthLayout.MasterFondoIndex(system)); // fondo 1 is the longest

            // Fondo 0's overlapping frentes adopt the MASTER (fondo 1, 48") widths so the shared posts coincide.
            for (var i = 0; i < 3; i++)
            {
                Assert.Equal(system.FondoBays[1][i].BeamLength, system.FondoBays[0][i].BeamLength, 4);
            }

            // The master width (48" pallets ×2) is wider than fondo 0's own 40" frente would have been.
            Assert.True(system.FondoBays[0][0].BeamLength > 40.0 * 2);
        }

        [Fact]
        public void Resolve_EmptyColumnInMasterFondo_DoesNotZeroOtherFondosWidth()
        {
            var design = new SelectivePalletDesign
            {
                PostId = PostId, PostPeralte = 3.0, PalletTolerance = 4.0, VerticalClearance = 6.0, PalletDepth = 48.0, DepthCount = 2
            };
            design.Bays.Add(Bay(3)); // fondo 0: 1 loaded frente
            // fondo 1: 3 frentes → the longest (master); its FIRST frente is an empty column (no levels → BeamLength 0).
            design.ExtraFondoBays.Add(new List<SelectiveBayDesign> { Bay(0), Bay(2), Bay(2) });

            var system = new SelectiveGeometryResolver().Resolve(design, Catalog);

            Assert.Equal(1, SelectiveDepthLayout.MasterFondoIndex(system)); // fondo 1 is the longest
            // The master's empty column must NOT collapse fondo 0's real frente to zero width.
            Assert.True(system.FondoBays[0][0].BeamLength > 0.0);
            // Both fondos share that (real) width at the overlapping index so their posts still coincide.
            Assert.Equal(system.FondoBays[0][0].BeamLength, system.FondoBays[1][0].BeamLength, 4);
        }

        [Fact]
        public void Planta_CornerLayout_PlacesEachFondosOwnFrames_OnMasterGrid()
        {
            // fondo 0: 3 frentes (4 posts); fondo 1: 6 frentes (7 posts). Master grid = fondo 1's.
            var design = new SelectivePalletDesign
            {
                PostId = PostId, PostPeralte = 3.0, PalletTolerance = 4.0, VerticalClearance = 6.0, PalletDepth = 48.0, DepthCount = 2
            };
            for (var i = 0; i < 3; i++) design.Bays.Add(Bay(2));
            var fondo1 = new List<SelectiveBayDesign>();
            for (var i = 0; i < 6; i++) fondo1.Add(Bay(2));
            design.ExtraFondoBays.Add(fondo1);

            var system = new SelectiveGeometryResolver().Resolve(design, Catalog);
            var instances = new SelectivePlantaBuilder().Build(system, Catalog);

            // Each planta cabecera-frame is 2 posts (front + back along depth). fondo 0's 4 frames + fondo 1's 7 frames
            // = 11 frames × 2 = 22 posts.
            Assert.Equal((4 + 7) * 2, instances.Count(i => i.Role == HeaderBlockRole.Post));
        }

        [Fact]
        public void Lateral_CornerLayout_HasOneCortePerMasterPost()
        {
            var design = new SelectivePalletDesign
            {
                PostId = PostId, PostPeralte = 3.0, PalletTolerance = 4.0, VerticalClearance = 6.0, PalletDepth = 48.0, DepthCount = 2
            };
            for (var i = 0; i < 3; i++) design.Bays.Add(Bay(2));
            var fondo1 = new List<SelectiveBayDesign>();
            for (var i = 0; i < 6; i++) fondo1.Add(Bay(2));
            design.ExtraFondoBays.Add(fondo1);

            var system = new SelectiveGeometryResolver().Resolve(design, Catalog);
            var cortes = new SelectiveLateralBuilder().Cortes(system, Catalog);

            // The master (fondo 1) has 6 frentes → 7 posts → 7 cortes.
            Assert.Equal(7, cortes.Count);
            // The far cortes (beyond fondo 0's 3 frentes) exist and are anchored on fondo 1 (fondo 0 doesn't reach them).
            Assert.All(cortes, c => Assert.NotNull(c.Cabecera));
        }

        /// <summary>3 fondos (uniform), shared tope. Default → central fondo (1); choosing fondo 0 moves the tope FORWARD
        /// (smaller depth X). The chosen fondo also round-trips.</summary>
        private static SelectivePalletDesign ThreeFondoDesign()
        {
            var design = new SelectivePalletDesign
            {
                PostId = PostId, PostPeralte = 3.0, PalletTolerance = 4.0, VerticalClearance = 6.0, PalletDepth = 48.0, DepthCount = 3
            };
            design.SeparatorLengths.Add(8.0);
            design.Bays.Add(Bay(2));
            design.Bays.Add(Bay(2));
            design.ExtraFondoBays.Add(new List<SelectiveBayDesign> { Bay(2), Bay(2) }); // fondo 1
            design.ExtraFondoBays.Add(new List<SelectiveBayDesign> { Bay(2), Bay(2) }); // fondo 2
            return design;
        }

        [Fact]
        public void Tope_ChosenFondo_RoundTrips_AndMovesTheTopeForward()
        {
            var design = ThreeFondoDesign();
            design.SafetySelections.Add(new SelectiveSafetySelection { ElementId = TopeId, Side = SafetySide.Both, TopeShared = true, TopeFondo = 0 });

            var store = new SelectivePalletDesignStore();
            var restored = store.Deserialize(store.Serialize(SelectivePalletDesignDocument.From(design, "id", "R"))).ToDomain();
            Assert.Equal(0, restored.SafetySelections.Single(s => s.ElementId == TopeId).TopeFondo);

            double MinTopeX(int fondo)
            {
                var d = ThreeFondoDesign();
                d.SafetySelections.Add(new SelectiveSafetySelection { ElementId = TopeId, Side = SafetySide.Both, TopeShared = true, TopeFondo = fondo });
                var sys = new SelectiveGeometryResolver().Resolve(d, Catalog);
                var topes = new SelectiveLateralBuilder().Cortes(sys, Catalog)
                    .SelectMany(c => c.Largueros).Where(x => x.Role == HeaderBlockRole.Tope).ToList();
                Assert.NotEmpty(topes);
                return topes.Min(t => t.Insertion.X);
            }

            // fondo 0 (front) sits forward of the automatic central fondo (index 1) → smaller depth X.
            Assert.True(MinTopeX(0) < MinTopeX(-1));
        }

        [Fact]
        public void Tope_ChosenFondoOutOfRange_FallsBackToCentral()
        {
            double MinTopeX(int fondo)
            {
                var d = ThreeFondoDesign();
                d.SafetySelections.Add(new SelectiveSafetySelection { ElementId = TopeId, Side = SafetySide.Both, TopeShared = true, TopeFondo = fondo });
                var sys = new SelectiveGeometryResolver().Resolve(d, Catalog);
                return new SelectiveLateralBuilder().Cortes(sys, Catalog)
                    .SelectMany(c => c.Largueros).Where(x => x.Role == HeaderBlockRole.Tope).Min(t => t.Insertion.X);
            }

            Assert.Equal(MinTopeX(-1), MinTopeX(99), 4); // out-of-range == automatic central
        }
    }
}
