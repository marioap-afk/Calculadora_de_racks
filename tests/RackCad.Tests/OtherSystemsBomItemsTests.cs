using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json;
using RackCad.Application.Bom;
using RackCad.Application.BomItems;
using RackCad.Application.Catalogs;
using RackCad.Application.Persistence;
using RackCad.Application.ProjectVariables;
using RackCad.Application.Systems.Dynamic;
using RackCad.Application.Systems.PushBack;
using RackCad.Application.Systems.Selective;
using RackCad.Application.VentanaRackCad;
using RackCad.Domain.Systems.PushBack;
using RackCad.Domain.Systems.Shared;
using Xunit;
using static RackCad.Tests.PostPeralteCommitFixture;

namespace RackCad.Tests
{
    /// <summary>
    /// I-77-L02 (ADR-0063): las partidas calculadas del BOM de un Dinámico, un Push Back y un Cantiléver. Las medidas de cada sistema, contadas a
    /// mano y contra su BOM; cómo se guardan con el rack y con la biblioteca; qué se comprueba al escribir; y las variables que usan.
    /// </summary>
    public class OtherSystemsBomItemsTests
    {
        private const string N = Y;
        private const string Dynamic = RackEmbedDocument.KindDynamic;
        private const string PushBack = RackEmbedDocument.KindPushBack;
        private const string Cantilever = RackEmbedDocument.KindCantilever;

        private static RackCatalog Catalog => LinkedPropertyContractCases.Catalog;

        private static BomPiece Loose => BomPieces.Of(Catalog).First(piece => piece.Category == SelectiveBomBuilder.Separador);

        private static ProjectVariablesDocument Register(double n = 3.0) => DynamicLinkedPropertyTests.Register(n, 50.0);

        public static TheoryData<string> Kinds => new() { Dynamic, PushBack, Cantilever };

        /// <summary>Un rack de cada sistema: 2 frentes de 3 niveles, o una línea de 3 columnas de una cara y 3 niveles.</summary>
        private static (RackProject Project, RackItemSource Rack) Rack(string kind)
        {
            if (kind == Dynamic)
            {
                var draft = DynamicLinkedPropertyTests.Draft();
                return (RackProject.ForDynamic(draft.Design), RackItemSource.Of(draft.SnapshotForWrite().System, Catalog));
            }

            if (kind == PushBack)
            {
                var draft = PushBackLinkedPropertyTests.Draft();
                return (RackProject.ForPushBack(draft.Design), RackItemSource.Of(draft.SnapshotForWrite().System, Catalog));
            }

            var line = CantileverLinkedPropertyTests.Draft();
            return (RackProject.ForCantilever(line.Design), RackItemSource.Of(line.SnapshotForWrite().Line));
        }

        private static BomItemContext Context(string kind, RackItemSource rack, ProjectVariablesDocument register = null)
        {
            var context = RackBomItems.ContextOf(RackA, kind, () => rack, Read(register ?? Register()), out var error);
            Assert.True(context != null, error);
            return context;
        }

        private static Dictionary<string, double?> Measures(string kind, RackItemSource rack)
            => Context(kind, rack).Measures.ToDictionary(measure => measure.Written.Replace("Rack.", string.Empty), measure => measure.Value);

        private static BomItemDocument Item(string kind, string formula)
        {
            var typed = Context(kind, Rack(kind).Rack).Type(formula);
            Assert.True(typed.Stored != null, typed.Error);
            return new BomItemDocument { Id = Guid.NewGuid().ToString("D"), PieceId = Loose.Id, Quantity = typed.Stored };
        }

        private static int Components(BillOfMaterials bom, params string[] categories)
            => bom.Components.Where(component => categories.Contains(component.Category)).Sum(component => component.Quantity);

        private static int PiecesOf(BillOfMaterials bom, string category) => bom.Lines.Where(line => line.Category == category).Sum(line => line.Quantity);

        // ------------------------------------------------------------------ las medidas

        /// <summary>2 frentes de 1 carril y 3 niveles: 6 camas, y en cada una su fondo de tarimas. Lo que es una pieza coincide con el BOM.</summary>
        [Theory]
        [InlineData(Dynamic)]
        [InlineData(PushBack)]
        public void TheMeasuresOfARackOfFlow(string kind)
        {
            var (project, rack) = Rack(kind);
            var measures = Measures(kind, rack);
            var deep = kind == Dynamic ? project.DynamicDesign.Fronts[0].PalletsDeep : project.PushBackDesign.Structure.Fronts[0].PalletsDeep;
            Assert.Equal((2, 0, 3, 6, 6 * deep), (measures["Frentes"], measures["FrentesVacios"], measures["Niveles"], measures["Camas"], measures["PosicionesTarima"]));

            var bom = rack.Drawn;
            Assert.Equal(PiecesOf(bom, BomBuilder.Post), measures["Postes"]);
            Assert.Equal(PiecesOf(bom, BomBuilder.BasePlate), measures["PlacasBase"]);
            Assert.Equal(Components(bom, SystemBomBuilder.Cama), measures["Camas"]);
            Assert.Equal(Components(bom, SystemBomBuilder.Separator), measures["Separadores"]);
            Assert.Equal(Components(bom, SystemBomBuilder.IntermediateBeam), measures["LarguerosIntermedios"]);
            Assert.Equal(12, measures["Largueros"] - measures["LarguerosIntermedios"]); // the two ends of each of the 6 front-levels
            Assert.All(measures, measure => Assert.True(measure.Value > 0 || measure.Key == "FrentesVacios", measure.Key));
        }

        /// <summary>Un frente sin camas sigue siendo un frente, y cuenta como vacío.</summary>
        [Theory]
        [InlineData(false)]
        [InlineData(true)]
        public void ABlankFrontOfAPushBackIsCountedApart(bool twoWay)
        {
            var draft = PushBackLinkedPropertyTests.Draft(twoWay, fronts: 3);
            Assert.Null(draft.SetBlank(twoWay ? new[] { PushBackSide.A, PushBackSide.B } : new[] { PushBackSide.A }, 1, true));
            Assert.True(draft.Recompose(), draft.LastError);
            var rack = RackItemSource.Of(draft.SnapshotForWrite().System, Catalog);
            var measures = Measures(PushBack, rack);
            Assert.Equal((3, 1, 3), (measures["Frentes"], measures["FrentesVacios"], measures["Niveles"]));
            Assert.Equal(Components(rack.Drawn, SystemBomBuilder.Cama), measures["Camas"]);
            Assert.Equal(twoWay ? 12 : 6, measures["Camas"]);
        }

        /// <summary>Dos sentidos: dos camas encontradas son dos, y sus tarimas también; con las camas de un solo lado, la mitad.</summary>
        [Fact]
        public void APushBackOfTwoWaysCountsItsPhysicalCamas()
        {
            var draft = PushBackLinkedPropertyTests.Draft(twoWay: true);
            var both = Measures(PushBack, RackItemSource.Of(draft.SnapshotForWrite().System, Catalog));
            var one = Measures(PushBack, Rack(PushBack).Rack);
            Assert.Equal((2, 0, 3, 12), (both["Frentes"], both["FrentesVacios"], both["Niveles"], both["Camas"]));
            Assert.Equal(2 * one["PosicionesTarima"], both["PosicionesTarima"]);

            draft.SetBeds(Enumerable.Range(0, 2).SelectMany(front => Enumerable.Range(0, 3).Select(level => (front, level))), PushBackCellBeds.SoloA);
            Assert.True(draft.Recompose(), draft.LastError);
            var rack = RackItemSource.Of(draft.SnapshotForWrite().System, Catalog);
            var sideA = Measures(PushBack, rack);
            Assert.Equal((6, one["PosicionesTarima"]), (sideA["Camas"], sideA["PosicionesTarima"]));
            Assert.Equal(Components(rack.Drawn, SystemBomBuilder.Cama), sideA["Camas"]);

            // One that runs through both sides is one cama, with the pallets of the two.
            draft.SetBeds(Enumerable.Range(0, 2).SelectMany(front => Enumerable.Range(0, 3).Select(level => (front, level))), PushBackCellBeds.CorridaAToB);
            Assert.True(draft.Recompose(), draft.LastError);
            rack = RackItemSource.Of(draft.SnapshotForWrite().System, Catalog);
            var run = Measures(PushBack, rack);
            Assert.Equal((6, Components(rack.Drawn, SystemBomBuilder.Cama)), (run["Camas"], run["Camas"]));
            Assert.Equal(2 * one["PosicionesTarima"], run["PosicionesTarima"]);
        }

        /// <summary>Con un fondo propio en una celda, se cuentan las tarimas de esa celda.</summary>
        [Fact]
        public void ACellOfAPushBackWithItsOwnDepthCountsItsPallets()
        {
            var draft = PushBackLinkedPropertyTests.Draft();
            var before = Measures(PushBack, RackItemSource.Of(draft.SnapshotForWrite().System, Catalog))["PosicionesTarima"];
            var deep = draft.Design.Structure.Fronts[0].PalletsDeep;
            draft.SetCellFondo(new[] { (0, 1) }, 2);
            Assert.True(draft.Recompose(), draft.LastError);
            Assert.Equal(before - (deep - 2), Measures(PushBack, RackItemSource.Of(draft.SnapshotForWrite().System, Catalog))["PosicionesTarima"]);
            Assert.True(deep > 2);
        }

        /// <summary>3 columnas con 3 niveles: 2 claros, y por cada cara una base por columna y un brazo por columna y nivel.</summary>
        [Theory]
        [InlineData(false, 3, 9)]
        [InlineData(true, 6, 18)]
        public void TheMeasuresOfALineOfCantilever(bool twoFaces, int bases, int arms)
        {
            var rack = RackItemSource.Of(CantileverLinkedPropertyTests.Draft(twoFaces).SnapshotForWrite().Line);
            var measures = Measures(Cantilever, rack);
            Assert.Equal((3, 2, twoFaces ? 2 : 1, 3), (measures["Columnas"], measures["Claros"], measures["Caras"], measures["Niveles"]));
            Assert.Equal((bases, arms), (measures["Bases"], measures["Brazos"]));
            Assert.True(measures["Separadores"] > 0 && measures["Tensores"] > 0);
        }

        /// <summary>Cada sistema tiene sus medidas: la de otro no es una fórmula en este.</summary>
        [Fact]
        public void AMeasureOfAnotherSystemIsNotOne()
        {
            Assert.Null(Context(Dynamic, Rack(Dynamic).Rack).Type("=Rack.Brazos").Stored);
            Assert.Null(Context(Cantilever, Rack(Cantilever).Rack).Type("=Rack.Frentes").Stored);
            Assert.Null(Context(PushBack, Rack(PushBack).Rack).Type("=Rack.Fondos").Stored);
            Assert.Equal(3, Context(Cantilever, Rack(Cantilever).Rack).Type("=Rack.Columnas").Quantity);
        }

        /// <summary>Un rack que no se puede calcular como está no da medidas ni se cuenta, y no tira la ventana.</summary>
        [Theory]
        [MemberData(nameof(Kinds))]
        public void ARackThatCannotBeResolvedHasNoMeasures(string kind)
        {
            var nothing = kind == Dynamic ? RackItemSource.Of((RackCad.Domain.Systems.Dynamic.DynamicRackSystem)null, Catalog)
                : kind == PushBack ? RackItemSource.Of((PushBackSystem)null, Catalog) : RackItemSource.Of((RackCad.Application.Systems.Cantilever.CantileverLineAssembly)null);
            Assert.False(nothing.CanBeCounted);
            Assert.All(Context(kind, nothing).Measures, measure => Assert.Null(measure.Value));
            Assert.Equal(6, Context(kind, nothing).Type("=N * 2").Quantity);
            Assert.NotNull(RackBomItems.ContextOf(RackA, kind, () => throw new InvalidOperationException("x"), Read(Register()), out _));
        }

        // ------------------------------------------------------------------ el BOM

        [Theory]
        [MemberData(nameof(Kinds))]
        public void AnItemIsOneMoreComponentOrLeavesNoBom(string kind)
        {
            var (_, rack) = Rack(kind);
            BomBuildResult Build(params BomItemDocument[] items) => RackBomItems.Build(RackA, "Rack A", rack, Catalog, items, Read(Register()));

            Assert.Same(rack.Drawn, Build().Bom); // with none it is the BOM of always
            var counted = Build(Item(kind, "=N * 2"));
            Assert.True(counted.IsSuccess, counted.Error);
            Assert.Equal(rack.Drawn.Components.Sum(component => component.Quantity) + 6, counted.Bom.Components.Sum(component => component.Quantity));
            Assert.Equal(6, counted.Bom.Components.Sum(component => component.Calculated));

            var negative = Build(Item(kind, "=N - 9"));
            Assert.Equal((false, true), (negative.IsSuccess, negative.Bom == null));
            Assert.Contains("la partida «" + Loose.Label + "»: su fórmula da un número negativo (-6)", negative.Error);
        }

        // ------------------------------------------------------------------ guardar y abrir

        private static readonly RackProjectStore Store = new RackProjectStore();

        private static string Json(string kind, params BomItemDocument[] items) => Store.Serialize(Rack(kind).Project.WithBomItems(items));

        [Theory]
        [MemberData(nameof(Kinds))]
        public void TheItemsAreStoredWithTheRackAndARackWithNoneIsWrittenAsAlways(string kind)
        {
            Assert.DoesNotContain("BomItems", Json(kind));
            Assert.DoesNotContain("BomItems", Store.Serialize(Rack(kind).Project));

            var item = Item(kind, "=N * 2");
            item.ExtensionData = new Dictionary<string, JsonElement> { ["Later"] = JsonDocument.Parse("7").RootElement };
            var read = Store.Deserialize(Json(kind, item));
            Assert.True(BomItemDocument.Same(new[] { item }, read.BomItems));
            Assert.Equal(7, read.BomItems[0].ExtensionData["Later"].GetInt32());

            // What the classic editor writes over the project it opened: the items stay (ADR-0063, limit: it does not show them).
            var again = Store.Deserialize(Store.Serialize(Rack(kind).Project.WithSourceMetadataFrom(read)));
            Assert.True(BomItemDocument.Same(read.BomItems, again.BomItems));
            Assert.Empty(Store.Deserialize(Store.Serialize(Rack(kind).Project.WithSourceMetadataFrom(read).WithBomItems(null))).BomItems);
        }

        /// <summary>«Actualizar» escribe las mismas partidas en todas las vistas, y otra escritura deja las de cada una.</summary>
        [Theory]
        [InlineData(Dynamic, RackSystemKind.PalletFlow)]
        [InlineData(PushBack, RackSystemKind.PushBack)]
        [InlineData(Cantilever, RackSystemKind.Cantilever)]
        public void AWritePutsTheSameItemsInEveryView(string kind, RackSystemKind system)
        {
            var old = Item(kind, "=N");
            var views = new[] { Json(kind, old), Json(kind, old) };
            IReadOnlyList<BomItemDocument>[] After(RackProject written)
            {
                var preflight = Store.PreflightInnerSources(views, system, written);
                Assert.False(preflight.Aborted);
                return preflight.ResolvedSources.Select(source => Store.Deserialize(Store.Serialize(Rack(kind).Project.WithSourceMetadataFrom(source))).BomItems).ToArray();
            }

            Assert.All(After(Rack(kind).Project), items => Assert.True(BomItemDocument.Same(new[] { old }, items)));
            var next = new[] { old, Item(kind, "=2") };
            Assert.All(After(Rack(kind).Project.WithBomItems(next)), items => Assert.True(BomItemDocument.Same(next, items)));
            Assert.All(After(Rack(kind).Project.WithBomItems(Array.Empty<BomItemDocument>())), Assert.Empty);

            // RACKEDITAR over views that have different ones: those of the view that was picked go in all of them, as the window says it does.
            views[1] = Json(kind, next);
            Assert.All(After(Store.Deserialize(views[0])), items => Assert.True(BomItemDocument.Same(new[] { old }, items)));
            Assert.All(After(Store.Deserialize(views[1])), items => Assert.True(BomItemDocument.Same(next, items)));
            Assert.All(After(Store.Deserialize(Json(kind))), Assert.Empty);
        }

        /// <summary>A la biblioteca va la fórmula con sus nombres, nunca la identidad de una variable de un dibujo; y al revés en el dibujo.</summary>
        [Theory]
        [MemberData(nameof(Kinds))]
        public void TheLibraryKeepsTheFormulaWithItsNamesAndTheDrawingItsIdentities(string kind)
        {
            var folder = Directory.CreateTempSubdirectory("RackCadI77L02").FullName;
            try
            {
                var path = Path.Combine(folder, "Uno" + RackProjectStore.FileExtension);
                var stored = Item(kind, "=N * 2");
                var named = BomItemsDraft.ForLibrary(new[] { stored }, Context(kind, Rack(kind).Rack), out var error);
                Assert.Null(error);
                Store.Save(Rack(kind).Project.WithBomItems(named), path);
                Assert.DoesNotContain(N, File.ReadAllText(path), StringComparison.OrdinalIgnoreCase);
                var file = Store.Load(path);
                Assert.Equal(("=N * 2", false), (Assert.Single(file.BomItems).Formula, file.BomItems[0].Quantity.HasValue));

                // The classic editor inserts a design of the library without its items (it says so), and saves a rack of the drawing without them.
                Assert.Empty(Store.Deserialize(Store.Serialize(file)).BomItems);
                Store.Save(Rack(kind).Project.WithBomItems(new[] { stored }), path);
                Assert.Empty(Store.Load(path).BomItems);
                Assert.DoesNotContain(N, File.ReadAllText(path), StringComparison.OrdinalIgnoreCase);

                // A version without them keeps what it does not know, with the variables of its drawing: it opens to be written again, and is not inserted.
                File.WriteAllText(path, Json(kind, stored));
                var old = Store.Load(path);
                Assert.Equal((string.Empty, false), (Assert.Single(old.BomItems).Formula, old.BomItems[0].Quantity.HasValue));
                Assert.NotNull(BomItemsDraft.ClassicLibraryNotice(old.BomItems));
                Assert.DoesNotContain(N, Store.Serialize(Rack(kind).Project.WithSourceMetadataFrom(old)), StringComparison.OrdinalIgnoreCase);
                BomItemsDraft.FromLibrary(old.BomItems, Context(kind, Rack(kind).Rack), out var notice, BomPieces.Of(Catalog));
                Assert.Contains("necesita revisión", notice);
            }
            finally
            {
                Directory.Delete(folder, true);
            }
        }

        // ------------------------------------------------------------------ lo que se comprueba al escribir

        [Theory]
        [MemberData(nameof(Kinds))]
        public void TheItemsOfAWriteAreCheckedAgainstTheDrawingAndItsVariables(string kind)
        {
            var old = Item(kind, "=N");
            var next = Item(kind, "=N * 3");
            RackProject Drawn() => Store.Deserialize(Json(kind, old));
            string Refusal(RackProject project, RackBomItemsWrite write, ProjectVariablesDocument register = null)
                => RackDoorRules.ItemsRefusal(project, write, Read(register ?? Register()), Catalog);

            var untouched = Drawn();
            Assert.Null(Refusal(untouched, null)); // nothing of the items was changed: the rack keeps its own
            Assert.True(BomItemDocument.Same(new[] { old }, untouched.BomItems));

            var write = new RackBomItemsWrite(new[] { old }, new[] { next });
            var project = Drawn();
            Assert.Null(Refusal(project, write));
            Assert.Null(Refusal(project, write)); // the preflight and the write itself ask the same
            Assert.True(BomItemDocument.Same(new[] { next }, project.BomItems));

            var other = Refusal(Drawn(), new RackBomItemsWrite(Array.Empty<BomItemDocument>(), new[] { next }));
            Assert.Contains("No se escribió nada.", other);
            var gone = Refusal(Drawn(), write, G9ContractTestSupport.Registry(G9ContractTestSupport.Literal(X, "Peralte", 5.0)));
            Assert.Contains("No se escribió nada.", gone);
            Assert.NotEqual(other, gone);

            // «Escribir encima»: whatever the drawing has now is replaced, also by none, but a formula without its variable does not go in.
            var over = new RackBomItemsWrite(Array.Empty<BomItemDocument>(), new[] { next }, Over: true);
            var changed = Drawn();
            Assert.Null(Refusal(changed, over));
            Assert.True(BomItemDocument.Same(new[] { next }, changed.BomItems));
            Assert.Equal(gone, Refusal(Drawn(), over, G9ContractTestSupport.Registry(G9ContractTestSupport.Literal(X, "Peralte", 5.0))));
            Assert.Null(Refusal(changed, new RackBomItemsWrite(Array.Empty<BomItemDocument>(), Array.Empty<BomItemDocument>(), Over: true)));
            Assert.Empty(changed.BomItems);

            Assert.Null(RackDoorRules.NewRackItemsRefusal(null, Read(Register()), Catalog));
            Assert.Null(RackDoorRules.NewRackItemsRefusal(new RackBomItemsWrite(null, new[] { next }), Read(Register()), Catalog));
            next.PieceId = "PIEZA_VIEJA";
            Assert.EndsWith(" Pulsa «Volver a abrir» y corrígela en «Partidas del BOM».",
                RackDoorRules.NewRackItemsRefusal(new RackBomItemsWrite(null, new[] { next }), Read(Register()), Catalog));
        }

        /// <summary>Lo que se inserta: con el diseño de la biblioteca o sin él, las partidas son siempre las del borrador.</summary>
        [Theory]
        [InlineData(Dynamic, RackSystemKind.PalletFlow)]
        [InlineData(PushBack, RackSystemKind.PushBack)]
        [InlineData(Cantilever, RackSystemKind.Cantilever)]
        public void ANewRackIsInsertedWithTheItemsOfItsDraft(string kind, RackSystemKind system)
        {
            var library = Rack(kind).Project.WithBomItems(new[] { new BomItemDocument { Id = "1", PieceId = Loose.Id, Formula = "=N" } });
            var json = RackLibrarySourceDesign.Of(library);
            var items = new[] { Item(kind, "=2") };
            Assert.True(BomItemDocument.Same(items, RackLibrarySourceDesign.Read(json, system, items, Rack(kind).Project).BomItems));
            Assert.True(BomItemDocument.Same(items, RackLibrarySourceDesign.Read(null, system, items, Rack(kind).Project).BomItems));
            Assert.Empty(RackLibrarySourceDesign.Read(json, system, null, Rack(kind).Project).BomItems);
            Assert.Null(RackLibrarySourceDesign.Read(null, system, null, Rack(kind).Project)); // as always: nothing to carry
        }

        // ------------------------------------------------------------------ dentro del dibujo

        private static ProjectVariableScanEntry View(string kind, string json, string view = RackEmbedDocument.ViewPlanta, int section = -1)
            => ProjectVariableScanProjection.Project("2A-" + view,
                new RackEmbedDocument { Kind = kind, Id = RackA, Name = "Rack A", View = view, Section = section, Design = json }, 1);

        private static ProjectVariableScanEntry[] Views(string kind, string planta, string lateral)
            => new[] { View(kind, planta), View(kind, lateral, RackEmbedDocument.ViewLateral, 0) };

        private static ProjectVariablesBatchResult Plan(IReadOnlyList<ProjectVariableScanEntry> entries, ProjectVariableDraftRow row)
            => ProjectVariablesBatch.Plan(Read(Register()), entries, new ProjectVariablesBatchRequest(new[] { row }, Array.Empty<string>()), SelectiveLinkedContext.Of(Catalog));

        private static string Errors(ProjectVariablesBatchResult result) => string.Join(" | ", result.Errors.Select(error => error.Text));

        [Theory]
        [MemberData(nameof(Kinds))]
        public void AVariableAnItemReadsIsNotDeletedAndItsValueRedrawsNothing(string kind)
        {
            var json = Json(kind, Item(kind, "=N + 1"));
            var views = Views(kind, json, json);
            foreach (var removal in new[] { ProjectVariableDraftRemoval.Delete, ProjectVariableDraftRemoval.UnlinkAllAndDelete })
            {
                var refused = Plan(views, new ProjectVariableDraftRow(N, false, "N", null, removal));
                Assert.False(refused.IsSuccess);
                Assert.Contains("La usa la partida «" + Loose.Label + "» del BOM de «Rack A»: cambia su fórmula, o quítala, antes de eliminar esta variable.", Errors(refused));
                Assert.True(Plan(views, new ProjectVariableDraftRow(X, false, "Peralte", null, removal)).IsSuccess);
            }

            var changed = Plan(views, new ProjectVariableDraftRow(N, false, "N", "8"));
            Assert.True(changed.IsSuccess, Errors(changed));
            Assert.Empty(changed.RedrawnRackIds);
        }

        /// <summary>
        /// I-77-L03 (ADR-0069): la partida personalizada se lee en cada vista y se guarda con su descripción; dos vistas con la misma tienen un
        /// BOM, y con otra descripción no.
        /// </summary>
        [Theory]
        [MemberData(nameof(Kinds))]
        public void ViewsWithACustomItemAreReadAndCompared(string kind)
        {
            BomItemDocument Custom(string description)
            {
                var item = Item(kind, "=2");
                (item.PieceId, item.Description) = (null, description);
                return item;
            }

            var (one, other) = (Json(kind, Custom("Tope especial")), Json(kind, Custom("Tope especial B")));
            Assert.Contains("\"Description\": \"Tope especial\"", one);
            Assert.DoesNotContain("IsCustom", one);
            var catalogued = Json(kind, Item(kind, "=2"));
            Assert.DoesNotContain("Description", catalogued.Substring(catalogued.IndexOf("\"BomItems\"", StringComparison.Ordinal))); // una del catálogo, como antes
            var resolved = BomAuthoredAuthority.Resolve(RackA, Views(kind, one, one));
            Assert.True(resolved.IsSuccess, resolved.Error);
            Assert.Equal(BomAuthorityOutcome.DivergentSiblings, BomAuthoredAuthority.Resolve(RackA, Views(kind, one, other)).Outcome);
        }

        /// <summary>Dos vistas con partidas distintas no tienen un BOM: no se elige una.</summary>
        [Theory]
        [MemberData(nameof(Kinds))]
        public void ViewsWithDifferentItemsHaveNoBom(string kind)
        {
            var (one, other) = (Json(kind, Item(kind, "=N")), Json(kind, Item(kind, "=2")));
            Assert.True(BomAuthoredAuthority.Resolve(RackA, Views(kind, one, one)).IsSuccess);
            Assert.Equal(BomAuthorityOutcome.DivergentSiblings, BomAuthoredAuthority.Resolve(RackA, Views(kind, one, other)).Outcome);
            Assert.Equal(BomAuthorityOutcome.DivergentSiblings, BomAuthoredAuthority.Resolve(RackA, Views(kind, Json(kind), other)).Outcome);

            RackSiblingDesignsVerdict Compare(string left, string right)
                => RackSiblingDesigns.Compare(RackA, Views(kind, left, right).Select(view => new RackSiblingView(view.DefinitionId, view.Envelope)).ToList());
            Assert.True(Compare(one, one).Coincide);
            Assert.False(Compare(one, other).Coincide);
            Assert.False(Compare(one, one.Replace("\"PieceId\"", "\"Pieza\"", StringComparison.Ordinal)).Coincide); // a member this version does not know
        }

        // ------------------------------------------------------------------ la ventana clásica

        /// <summary>Las tres ventanas clásicas dicen que no cuentan las partidas en lugar de dar un BOM corto, como la del Selectivo.</summary>
        [Theory]
        [InlineData("Dynamic/RackDynamicSystemWindow.xaml.cs", 2)]
        [InlineData("PushBack/RackPushBackSystemWindow.xaml.cs", 1)]
        [InlineData("Cantilever/RackCantileverWindow.xaml.cs", 1)]
        public void TheClassicEditorDoesNotGiveAShortBom(string file, int buttons)
        {
            var source = WorkspaceHostSource.Code("src/RackCad.UI/Systems/" + file);
            int Times(string text) => source.Split(text).Length - 1;
            Assert.True(Times("if (bomItemsNotice != null)") >= buttons + 1, file); // each BOM button, and the opening of a design of the library
            Assert.True(Times("BomItemsDraft.ClassicBomNotice(sourceProject?.BomItems)") >= 1, file);
            Assert.Equal(1, Times("BomItemsDraft.ClassicLibraryNotice("));
        }
    }
}
