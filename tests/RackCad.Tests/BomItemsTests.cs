using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json;
using RackCad.Application.Bom;
using RackCad.Application.BomItems;
using RackCad.Application.Catalogs;
using RackCad.Application.ComputedParameters;
using RackCad.Application.Persistence;
using RackCad.Application.ProjectVariables;
using RackCad.Application.Systems.Selective;
using RackCad.Application.Systems.Shared;
using RackCad.Application.VentanaRackCad;
using RackCad.Application.Workspace;
using RackCad.Domain.Systems.Selective;
using Xunit;
using static RackCad.Tests.PostPeralteCommitFixture;

namespace RackCad.Tests
{
    /// <summary>
    /// I-77 (ID23, ADR-0063): las partidas calculadas del BOM de un Selectivo. Las medidas que una fórmula lee, la cuenta siempre hacia arriba,
    /// el BOM con ellas y su marca en la exportación; las variables que usan; y cómo se guardan, se abren, se copian y van a la biblioteca.
    /// </summary>
    public class BomItemsTests
    {
        private const string N = Y;

        private static RackCatalog Catalog => LinkedPropertyContractCases.Catalog;

        private static SelectiveLinkedContext Plain => SelectiveLinkedContext.Of(Catalog);

        private static IReadOnlyList<BomPiece> Pieces => BomPieces.Of(Catalog);

        // Una pieza que el rack no dibuja, y otra que sí.
        private static BomPiece Loose => Pieces.First(piece => piece.Category == SelectiveBomBuilder.Separador);

        private static ProjectVariablesDocument Register(double n = 3.0, double length = 5.0)
            => G9ContractTestSupport.Registry(G9ContractTestSupport.Literal(X, "Modulo", length), LinkedNumberTests.NumberJson(N, "N", n));

        private static SelectivePalletDesign Design(Action<SelectiveDraftEditor> change = null)
        {
            var draft = SelectiveDraftEditor.CreateNew(Catalog);
            Assert.True(draft.Recompose(), draft.LastError);
            change?.Invoke(draft);
            Assert.True(draft.Recompose(), draft.LastError);
            return draft.Design;
        }

        private static SelectiveRackSystem System(SelectivePalletDesign design) => new SelectiveGeometryResolver().Resolve(design, Catalog);

        private static BomItemContext Context(SelectivePalletDesign design = null, ProjectVariablesDocument register = null)
        {
            var context = RackBomItems.ContextOf(RackA, () => System(design ?? Design()), Catalog, Read(register ?? Register()), out var error);
            Assert.True(context != null, error);
            return context;
        }

        private static BomItemDocument Item(string formula, BomPiece piece = null, double? length = null, BomItemContext context = null)
        {
            var typed = (context ?? Context()).Type(formula);
            Assert.True(typed.Stored != null, typed.Error);
            return new BomItemDocument { Id = Guid.NewGuid().ToString("D"), PieceId = (piece ?? Loose).Id, Length = length, Quantity = typed.Stored };
        }

        // ------------------------------------------------------------------ las medidas

        /// <summary>El Selectivo nuevo: 2 frentes de 4 niveles con 2 tarimas y 1 fondo, o sea 3 cabeceras. Cada número, contado a mano.</summary>
        [Fact]
        public void TheMeasuresOfANewRack()
        {
            Assert.Equal(new (string, double?)[]
            {
                ("Rack.Frentes", 2), ("Rack.FrentesVacios", 0), ("Rack.Fondos", 1), ("Rack.Niveles", 4), ("Rack.Postes", 6), ("Rack.PlacasBase", 6),
                ("Rack.Largueros", 12), ("Rack.PosicionesTarima", 16),
            }, Context().Measures.Select(measure => (measure.Written, measure.Value)));
            Assert.Equal(new[] { "Modulo", "N" }, Context().VariableNames);
        }

        /// <summary>Lo que es una pieza del BOM se cuenta en el BOM: la fórmula y el renglón de al lado no se pueden contradecir.</summary>
        [Fact]
        public void TheMeasuresAreTheOnesOfTheBom()
        {
            var design = Design(draft => Assert.Null(draft.SetFondoCount(2).Error));
            var bom = SelectiveBomBuilder.Build(System(design), Catalog);
            double Measure(string name) => Context(design).Measures.Single(measure => measure.Written == "Rack." + name).Value.Value;
            Assert.Equal(2, Measure("Fondos"));
            Assert.Equal(12, Measure("Postes"));
            Assert.Equal(32, Measure("PosicionesTarima"));
            Assert.Equal(bom.Lines.Where(line => line.Category == BomBuilder.Post).Sum(line => line.Quantity), Measure("Postes"));
            Assert.Equal(bom.Lines.Where(line => line.Category == BomBuilder.BasePlate).Sum(line => line.Quantity), Measure("PlacasBase"));
            Assert.Equal(bom.Components.Where(component => component.Category == SelectiveBomBuilder.Beam).Sum(component => component.Quantity), Measure("Largueros"));
        }

        /// <summary>Un rack que no se puede calcular como está no da medidas, y una fórmula sin ellas sigue contando.</summary>
        [Fact]
        public void ARackThatCannotBeResolvedHasNoMeasures()
        {
            var context = RackBomItems.ContextOf(RackA, () => throw new InvalidOperationException("x"), Catalog, Read(Register()), out var error);
            Assert.Null(error);
            Assert.All(context.Measures, measure => Assert.Null(measure.Value));
            Assert.Equal(6, context.Type("=N * 2").Quantity);
            var measured = context.Type("=Rack.Frentes");
            Assert.NotNull(measured.Stored); // the formula is right: it is the rack that has no value
            Assert.Equal("Su fórmula usa medidas del rack, y el rack no se puede calcular como está.", measured.Error);

            Assert.Null(RackBomItems.ContextOf(RackA, () => System(Design()), Catalog, ProjectVariablesReadResult.Unreadable("dañado"), out var unread));
            Assert.False(string.IsNullOrWhiteSpace(unread));
        }

        // ------------------------------------------------------------------ la fórmula y su cuenta

        [Theory]
        [InlineData("=Rack.Frentes * 2", 4)]
        [InlineData("Rack.Postes + 1", 7)] // «=» is optional
        [InlineData("=rack.frentes", 2)]
        [InlineData("=12", 12)]
        [InlineData("=0", 0)]
        [InlineData("=Rack.Frentes / 3", 1)] // always up (P-3)
        [InlineData("=7 / 2", 4)]
        [InlineData("=0.1 * 30", 3)] // 3.0000000000000004: the noise of a decimal is not a piece
        [InlineData("=Rack.FrentesVacios * 8", 0)]
        [InlineData("=MAX(Rack.Niveles - 5, 0)", 0)]
        [InlineData("=Rack.PosicionesTarima / N", 6)] // 16 / 3 = 5.33
        [InlineData("=Modulo * 2", 10)] // a length enters in inches
        public void AFormulaCountsWholePiecesAndAlwaysUp(string formula, int quantity)
        {
            var context = Context();
            var typed = context.Type(formula);
            Assert.True(typed.IsCounted, typed.Error);
            Assert.Equal(quantity, typed.Quantity);
            Assert.Equal(quantity, context.Count(typed.Stored).Quantity); // and the stored one counts the same
        }

        [Theory]
        [InlineData("", "Falta la fórmula de la cantidad.")]
        [InlineData(" = ", "Falta la fórmula de la cantidad.")]
        [InlineData("=Rack.Anclas", "El rack no tiene la medida «Rack.Anclas».")]
        [InlineData("=Proyecto.Racks", "Antes del punto solo puede ir «Rack», por ejemplo Rack.Frentes.")]
        public void ATextThatIsNotAFormulaIsNotStored(string text, string error)
        {
            var typed = Context().Type(text);
            Assert.Null(typed.Stored);
            Assert.Equal(error, typed.Error);
        }

        [Theory]
        [InlineData("=Rack.Frentes - 5", "Su fórmula da un número negativo (-3).")]
        [InlineData("=Rack.Frentes * 1000000", "Su fórmula da más de cien mil piezas (2000000).")]
        public void AFormulaWithNoCountSaysWhyAndIsKept(string text, string error)
        {
            var typed = Context().Type(text);
            Assert.NotNull(typed.Stored);
            Assert.Null(typed.Quantity);
            Assert.Equal(error, typed.Error);
        }

        [Fact]
        public void DividingByZeroIsNotAZero()
        {
            var typed = Context().Type("=Rack.Frentes / Rack.FrentesVacios");
            Assert.Null(typed.Quantity);
            Assert.False(string.IsNullOrWhiteSpace(typed.Error));
        }

        [Fact]
        public void AVariableThatIsNotANumberDoesNotEnterAFormula()
        {
            var register = G9ContractTestSupport.Registry(G9ContractTestSupport.Literal(X, "Modulo", 5.0), LinkedNumberTests.NumberJson(N, "N", 3.0),
                LinkedChoiceTests.ChoiceJson(H, "ESTILO", VariableType.ChoiceDimensionStyle, "Standard"));
            var context = Context(register: register);
            Assert.Equal(new[] { "Modulo", "N" }, context.VariableNames);
            Assert.Null(context.Type("=ESTILO * 2").Quantity);
        }

        /// <summary>La fórmula guarda la identidad de la variable: si cambia de nombre, se escribe con el de ahora.</summary>
        [Fact]
        public void AFormulaFollowsTheNameOfItsVariable()
        {
            var stored = Context().Type("=Rack.Niveles*N").Stored;
            Assert.Equal("=Rack.Niveles * N", Context().Write(stored));
            var renamed = G9ContractTestSupport.Registry(G9ContractTestSupport.Literal(X, "Modulo", 5.0), LinkedNumberTests.NumberJson(N, "PIEZAS", 4.0));
            Assert.Equal("=Rack.Niveles * PIEZAS", Context(register: renamed).Write(stored));
            Assert.Equal(16, Context(register: renamed).Count(stored).Quantity);

            var gone = Context(register: G9ContractTestSupport.Registry(G9ContractTestSupport.Literal(X, "Modulo", 5.0)));
            Assert.Null(gone.Write(stored));
            Assert.Equal("Su fórmula usa una variable que ya no está en el dibujo.", gone.Count(stored).Error);
        }

        /// <summary>Una fórmula de una versión posterior no se entiende, y se conserva como está.</summary>
        [Fact]
        public void AFormulaOfALaterVersionIsKeptAndSaysSo()
        {
            var later = JsonDocument.Parse("{\"Kind\":\"Conditional\",\"If\":1}").RootElement;
            Assert.Equal("Esta versión de RackCad no puede leer su fórmula.", Context().Count(later).Error);
            Assert.Null(Context().Write(later));
            var item = new BomItemDocument { Id = "1", PieceId = Loose.Id, Quantity = later };
            var rows = BomItemsDraft.RowsOf(new[] { item }, Context());
            var reading = Assert.Single(BomItemsDraft.Read(rows, Context(), Pieces));
            Assert.False(reading.IsWrong);
            Assert.Equal("Esta versión de RackCad no puede leer su fórmula.", reading.Notice);
            Assert.True(BomItemDocument.Same(new[] { item }, new[] { reading.Item }));
        }

        // ------------------------------------------------------------------ el BOM

        private static BomBuildResult Bom(IReadOnlyList<BomItemDocument> items, SelectivePalletDesign design = null, ProjectVariablesDocument register = null)
            => RackBomItems.Build(RackA, "S", System(design ?? Design()), Catalog, items, Read(register ?? Register()));

        [Fact]
        public void WithNoItemsItIsTheBomOfAlways()
        {
            var drawn = JsonSerializer.Serialize(SelectiveBomBuilder.Build(System(Design()), Catalog));
            Assert.Equal(drawn, JsonSerializer.Serialize(Bom(null).Bom));
            Assert.Equal(drawn, JsonSerializer.Serialize(Bom(Array.Empty<BomItemDocument>()).Bom));
            Assert.True(RackBomItems.Build(RackA, "S", System(Design()), Catalog, null, ProjectVariablesReadResult.Unreadable("dañado")).IsSuccess); // nothing to count
        }

        [Fact]
        public void AnItemIsOneMoreComponentAndIsMarked()
        {
            var bom = Bom(new[] { Item("=Rack.Frentes * N", length: 48.0) }).Bom;
            var item = Assert.Single(bom.Components, component => component.Calculated > 0);
            Assert.Equal((Loose.Category, Loose.Id, Loose.Label, 48.0, 6, 6), (item.Category, item.ProfileId, item.Description, item.Length, item.Quantity, item.Calculated));
            Assert.Equal(1, Assert.Single(item.Pieces).Quantity);
            var line = Assert.Single(bom.Lines, l => l.Calculated > 0);
            Assert.Equal((Loose.Id, 48.0, 6, 6), (line.ProfileId, line.Length, line.Quantity, line.Calculated));
            Assert.True(bom.HasCalculated);
        }

        [Fact]
        public void AnItemThatCountsZeroLeavesNoLine()
            => Assert.DoesNotContain(Bom(new[] { Item("=Rack.FrentesVacios") }).Bom.Components, component => component.Quantity == 0 || component.Calculated > 0);

        /// <summary>Dos partidas de la misma pieza son un renglón, y la marca dice cuántas son de fórmula.</summary>
        [Fact]
        public void TheSamePieceIsOneLine()
        {
            var bom = Bom(new[] { Item("=2"), Item("=3"), Item("=1", length: 10.0) }).Bom;
            Assert.Equal(new[] { (0.0, 5, 5), (10.0, 1, 1) }, bom.Components.Where(c => c.Calculated > 0).Select(c => (c.Length, c.Quantity, c.Calculated)).OrderBy(c => c.Length));
        }

        /// <summary>La misma pieza que el rack ya dibuja: un renglón del total de piezas, con su parte de fórmula.</summary>
        [Fact]
        public void APieceTheRackDrawsIsJoinedInTheTotalOfPieces()
        {
            var drawn = SelectiveBomBuilder.Build(System(Design()), Catalog).Lines.First(line => line.Category == BomBuilder.BasePlate);
            var bom = Bom(new[] { Item("=4", Pieces.First(piece => piece.Id == drawn.ProfileId), drawn.Length > 0 ? drawn.Length : null) }).Bom;
            var line = Assert.Single(bom.Lines, l => l.ProfileId == drawn.ProfileId && l.Category == drawn.Category && l.Length == drawn.Length);
            Assert.Equal((drawn.Quantity + 4, 4), (line.Quantity, line.Calculated));
        }

        /// <summary>Lo que no se puede contar no es un cero: el rack se queda sin BOM y dice cuál y por qué.</summary>
        [Fact]
        public void AnItemWithNoCountLeavesNoBom()
        {
            var items = new[]
            {
                Item("=2"), Item("=Rack.Frentes - 9"), new BomItemDocument { Id = "x", PieceId = "NO_EXISTE", Quantity = Context().Type("=1").Stored },
                new BomItemDocument { Id = "y", Quantity = Context().Type("=1").Stored },
            };
            var result = Bom(items);
            Assert.False(result.IsSuccess);
            Assert.Null(result.Bom);
            Assert.Contains("la partida «" + Loose.Label + "»: su fórmula da un número negativo (-7).", result.Error);
            Assert.Contains("la partida «NO_EXISTE»: la pieza «NO_EXISTE» no está en el catálogo.", result.Error);
            Assert.Contains("la partida «sin pieza»: falta elegir la pieza.", result.Error);

            Assert.Contains("Sus partidas calculadas no se pueden contar", RackBomItems.Build(RackA, "S", System(Design()), Catalog, items, ProjectVariablesReadResult.Unreadable("dañado")).Error);
        }

        [Fact]
        public void EachItemIsCountedWithTheRackAsItIs()
        {
            var items = new[] { Item("=Rack.Postes * 2") };
            Assert.Equal(12, Bom(items).Bom.Components.Single(c => c.Calculated > 0).Quantity);
            Assert.Equal(24, Bom(items, Design(draft => Assert.Null(draft.SetFondoCount(2).Error))).Bom.Components.Single(c => c.Calculated > 0).Quantity);
        }

        // ------------------------------------------------------------------ el total y la exportación

        private static ConsolidatedBom Total(params IReadOnlyList<BomItemDocument>[] racks)
            => ConsolidatedBomBuilder.Build(racks.Select((items, at) => new ConsolidatedRackBom { Name = "S" + at, Kind = "Selectivo", Copies = at + 1, Bom = Bom(items).Bom }));

        [Fact]
        public void TheTotalOfTheDrawingMultipliesTheCalculatedPartByTheCopies()
        {
            var total = Total(new[] { Item("=2") }, new[] { Item("=3") });
            var item = Assert.Single(total.GrandTotal.Components, component => component.Calculated > 0);
            Assert.Equal((2 + 3 * 2, 8), (item.Quantity, item.Calculated));
        }

        /// <summary>Sin partidas, el CSV es el de antes, letra por letra; con ellas, la columna «Calculadas» dice cuántas son de fórmula.</summary>
        [Fact]
        public void TheExportMarksWhatIsCalculatedOnlyWhenThereIsSomething()
        {
            Assert.DoesNotContain("Calculadas", BomCsvExporter.ToCsv(Bom(null).Bom));
            Assert.DoesNotContain("Calculadas", ConsolidatedBomCsvExporter.ToCsv(Total(null, null)));

            var rows = BomCsvExporter.ToCsv(Bom(new[] { Item("=5") }).Bom).Split("\r\n", StringSplitOptions.RemoveEmptyEntries);
            Assert.EndsWith("Calculadas", rows[0].TrimEnd('"'));
            Assert.Contains(rows, row => row.Contains(Loose.Id) && row.TrimEnd('"').EndsWith("5"));
            Assert.Contains("Calculadas", ConsolidatedBomCsvExporter.ToCsv(Total(new[] { Item("=5") }, null)));
        }

        /// <summary>El Excel del dibujo, abierto: en su hoja de detalle, «Calculadas» dice cuántas piezas de cada renglón vienen de una fórmula.</summary>
        [Fact]
        public void TheExcelOfTheDrawingSaysHowManyAreCalculated()
        {
            var sheets = BomExcelTestKit.Unzip(ConsolidatedBomXlsxExporter.ToXlsx(Total(new[] { Item("=2") }, new[] { Item("=3") })));
            var rows = BomExcelTestKit.Rows(sheets["xl/worksheets/sheet1.xml"]);
            var at = rows[0].FindIndex(cell => cell.Raw == "Calculadas");
            Assert.True(at > 0);
            var loose = rows.Skip(1).Where(row => row.Any(cell => cell.Raw == Loose.Id)).Select(row => row[at].Raw).ToList();
            Assert.Equal(new[] { "2", "2", "3", "3" }, loose); // de una copia, como «Cantidad»: el componente y su pieza, en S0 y en S1
            Assert.All(rows.Skip(1).Where(row => row.All(cell => cell.Raw != Loose.Id)), row => Assert.Equal("0", row[at].Raw));
        }

        /// <summary>Una cantidad que no cabe se dice; nunca sale un número negativo.</summary>
        [Fact]
        public void MorePiecesThanATotalCanSayAreRefused()
        {
            Assert.Equal("Su fórmula da más de cien mil piezas (100001).", Context().Type("=100001").Error);
            var bom = Bom(new[] { Item("=100000") }).Bom;
            var rack = new ConsolidatedRackBom { Name = "S", Kind = "Selectivo", Copies = 30_000, Bom = bom };
            Assert.Equal(ConsolidatedBomBuilder.TooManyText, Assert.Throws<InvalidOperationException>(() => ConsolidatedBomBuilder.Build(new[] { rack })).Message);
        }

        /// <summary>La ventana clásica no conoce las partidas: no da un BOM corto, y avisa al abrir un diseño de la biblioteca que las trae.</summary>
        [Fact]
        public void TheClassicEditorDoesNotGiveAShortBom()
        {
            Assert.Null(BomItemsDraft.ClassicBomNotice(null));
            Assert.Null(BomItemsDraft.ClassicLibraryNotice(Array.Empty<BomItemDocument>()));
            Assert.StartsWith("El rack tiene 2 partidas calculadas del BOM", BomItemsDraft.ClassicBomNotice(new[] { Item("=1"), Item("=2") }));
            Assert.StartsWith("El diseño tiene 1 partida calculada del BOM", BomItemsDraft.ClassicLibraryNotice(new[] { Item("=1") }));

            var window = WorkspaceHostSource.Code("src/RackCad.UI/Systems/Selective/RackSelectiveWindow.xaml.cs");
            var bom = window.Substring(window.IndexOf("void ShowBom_Click", StringComparison.Ordinal));
            Assert.InRange(bom.IndexOf("if (bomItemsNotice != null)", StringComparison.Ordinal), 0, bom.IndexOf("SelectiveBomBuilder.Build(", StringComparison.Ordinal));
            Assert.Contains("bomItemsNotice = BomItemsDraft.ClassicBomNotice(document.BomItems);", window);
            Assert.Contains("bomItemsNotice = BomItemsDraft.ClassicLibraryNotice(document.BomItems);", window);
        }

        // ------------------------------------------------------------------ las variables que usan

        private static SelectivePalletDesignDocument Saved(string formula, string rackId = RackA, params (string Token, string VariableId)[] links)
        {
            var rack = Rack(Design(), rackId, links);
            rack.BomItems = new List<BomItemDocument> { Item(formula) };
            return rack;
        }

        private static ProjectVariablesBatchResult Plan(SelectivePalletDesignDocument rack, ProjectVariableDraftRow row, params string[] deleted)
            => ProjectVariablesBatch.Plan(Read(Register()), new[] { View(rack) },
                new ProjectVariablesBatchRequest(row == null ? Array.Empty<ProjectVariableDraftRow>() : new[] { row }, deleted), Plain);

        [Fact]
        public void AVariableAnItemReadsIsNotDeleted()
        {
            var rack = Saved("=Rack.Frentes * N");
            Assert.True(BomItemLinks.Reads(rack.BomItems[0], VariableId.Parse(N)));
            Assert.False(BomItemLinks.Reads(rack.BomItems[0], VariableId.Parse(X)));

            foreach (var removal in new[] { ProjectVariableDraftRemoval.Delete, ProjectVariableDraftRemoval.UnlinkAllAndDelete })
            {
                var refused = Plan(rack, new ProjectVariableDraftRow(N, false, "N", null, removal));
                Assert.False(refused.IsSuccess);
                Assert.Contains("La usa la partida «" + Loose.Label + "» del BOM de «" + rack.Name + "»: cambia su fórmula, o quítala, antes de eliminar esta variable.",
                    string.Join(" | ", refused.Errors.Select(error => error.Text)));
                var other = Plan(rack, new ProjectVariableDraftRow(X, false, "Modulo", null, removal));
                Assert.True(other.IsSuccess, string.Join(" | ", other.Errors.Select(error => error.Text)));
            }
        }

        /// <summary>La ventana clásica de variables tampoco elimina la que usa una partida.</summary>
        [Fact]
        public void TheClassicWindowDoesNotDeleteItEither()
        {
            var rack = Saved("=Rack.Frentes * N");
            foreach (var refused in new[]
                     {
                         ProjectVariableMutationPreflight.Delete(Register(), VariableId.Parse(N), new[] { View(rack) }, Plain),
                         ProjectVariableMutationPreflight.UnlinkAllAndDelete(Register(), VariableId.Parse(N), new[] { View(rack) }, Plain),
                     })
            {
                Assert.Equal(VariableMutationOutcome.BlockedByConsumers, refused.Outcome);
                Assert.Contains("La usa la partida «" + Loose.Label + "» del BOM de «" + rack.Name + "»", refused.Error);
            }
        }

        /// <summary>Cambiar el valor de una variable que solo usa el BOM no vuelve a dibujar el rack: la cantidad no se guarda.</summary>
        [Fact]
        public void AValueOnlyAnItemReadsRedrawsNothing()
        {
            var plan = Plan(Saved("=N"), new ProjectVariableDraftRow(N, false, "N", "8"));
            Assert.True(plan.IsSuccess, string.Join(" | ", plan.Errors.Select(error => error.Text)));
            Assert.Empty(plan.Plan.RackMutations);
        }

        /// <summary>Un rack que otra variable vuelve a dibujar conserva sus partidas.</summary>
        [Fact]
        public void ARackRedrawnByAVariableKeepsItsItems()
        {
            var rack = Saved("=N", RackA, (ClearanceToken, X));
            var plan = Plan(rack, new ProjectVariableDraftRow(X, false, "Modulo", "7"));
            Assert.True(plan.IsSuccess, string.Join(" | ", plan.Errors.Select(error => error.Text)));
            Assert.True(BomItemDocument.Same(rack.BomItems, Assert.Single(plan.Plan.RackMutations).AuthoredOutput.BomItems));
        }

        // ------------------------------------------------------------------ guardar, abrir y escribir

        private static readonly SelectivePalletDesignStore Store = new SelectivePalletDesignStore();

        [Fact]
        public void TheItemsAreStoredWithTheRackAndNoQuantity()
        {
            var rack = Saved("=Rack.Frentes * 2");
            rack.BomItems[0].ExtensionData = new Dictionary<string, JsonElement> { ["Later"] = JsonDocument.Parse("7").RootElement };
            var json = Store.Serialize(rack);
            var read = Store.Deserialize(json);
            Assert.True(BomItemDocument.Same(rack.BomItems, read.BomItems));
            Assert.Equal(7, read.BomItems[0].ExtensionData["Later"].GetInt32());
            Assert.Equal(rack.SchemaVersion, read.SchemaVersion);

            // The classic editor saves over the document it opened: the items stay (ADR-0063, limit: it does not show them).
            var again = read.WithDesign(Design(), RackA, "otro", Plain);
            Assert.True(BomItemDocument.Same(rack.BomItems, again.BomItems));
            Assert.NotSame(read.BomItems, again.BomItems);

            Assert.DoesNotContain("BomItems", Store.Serialize(Rack(Design(), RackA))); // a rack with none is written as always
        }

        private static (SelectiveDesignRead Read, SelectiveDraftSnapshot Photo, string Json) Open(SelectivePalletDesignDocument rack)
        {
            var json = Store.Serialize(rack);
            var read = RackDoorRules.AnswerForSelectiveOpen(1, RackA, RackEmbedDocument.KindSelective, json, Read(Register()), Plain);
            Assert.True(read.Opens, read.Reason);
            var draft = new SelectiveDraftEditor(Plain);
            draft.SetOpening(read.Opening);
            Assert.True(draft.LoadFrom(read.EffectiveDesign(), read.LinkedPropertyStates, read.Name, read.LinkedVariableNames), draft.LastError);
            return (read, draft.SnapshotForWrite(), json);
        }

        private static SelectiveApplyPlan Write(string json, SelectiveDraftSnapshot photo, RackBomItemsWrite items, ProjectVariablesDocument register = null)
            => RackDoorRules.PlanSelectiveApply(RackEmbedDocument.KindSelective, json, Read(register ?? Register()),
                new SelectiveDoorWrite(2, new SessionId(1), RackA, photo.Name, photo.Design, photo.System, photo.LinkedPropertyFinalStates, Opening: photo.Opening) { BomItems = items }, Plain);

        [Fact]
        public void TheWindowReadsTheItemsAndWritesThemWithTheRack()
        {
            var rack = Saved("=N");
            var (read, photo, json) = Open(rack);
            Assert.True(BomItemDocument.Same(rack.BomItems, read.BomItems));
            Assert.NotNull(read.Variables);

            var untouched = Write(json, photo, null);
            Assert.True(untouched.CanWrite, untouched.Reason);
            Assert.True(BomItemDocument.Same(rack.BomItems, untouched.Saved.BomItems));

            var next = new[] { Item("=Rack.Postes"), rack.BomItems[0] };
            var written = Write(json, photo, new RackBomItemsWrite(read.BomItems, next));
            Assert.True(written.CanWrite, written.Reason);
            Assert.True(BomItemDocument.Same(next, written.Saved.BomItems));

            var emptied = Write(json, photo, new RackBomItemsWrite(read.BomItems, Array.Empty<BomItemDocument>()));
            Assert.True(emptied.CanWrite, emptied.Reason);
            Assert.Null(emptied.Saved.BomItems);
        }

        [Fact]
        public void TheItemsOfAnotherMomentOfTheDrawingAreNotWritten()
        {
            var (_, photo, json) = Open(Saved("=N"));
            var stale = Write(json, photo, new RackBomItemsWrite(Array.Empty<BomItemDocument>(), new[] { Item("=2") }));
            Assert.False(stale.CanWrite);
            Assert.Contains("Las partidas del BOM cambiaron en el dibujo desde que se abrió el rack aquí.", stale.Reason);
        }

        [Fact]
        public void AFormulaOfAVariableThatIsGoneIsNotWritten()
        {
            var rack = Saved("=2");
            var (read, photo, json) = Open(rack);
            var withoutN = G9ContractTestSupport.Registry(G9ContractTestSupport.Literal(X, "Modulo", 5.0));
            var refused = Write(json, photo, new RackBomItemsWrite(read.BomItems, new[] { rack.BomItems[0], Item("=N") }), withoutN);
            Assert.False(refused.CanWrite);
            Assert.Contains("usa una variable que ya no está en el dibujo.", refused.Reason);

            // One that was already there with its variable gone does not stop the rest of the rack.
            var broken = Saved("=N");
            var (opened, photoOfIt, jsonOfIt) = Open(broken);
            var more = Write(jsonOfIt, photoOfIt, new RackBomItemsWrite(opened.BomItems, new[] { broken.BomItems[0], Item("=2") }), withoutN);
            Assert.True(more.CanWrite, more.Reason);
        }

        private static SelectiveNewRackPlan Insert(IReadOnlyList<BomItemDocument> items, ProjectVariablesDocument register = null)
        {
            var draft = new SelectiveDraftEditor(Plain);
            var carrier = SelectivePalletDesignDocument.From(Design(), RackA, null);
            carrier.BomItems = new List<BomItemDocument> { new BomItemDocument { Id = "biblioteca", PieceId = Loose.Id, Formula = "=N" } };
            draft.SetCarrier(carrier);
            Assert.True(draft.LoadFrom(Design(), new Dictionary<PropertyId, LinkedPropertyEditState>(), null), draft.LastError);
            draft.SetBomItems(items);
            var photo = draft.SnapshotForWrite();
            Assert.True(BomItemDocument.Same(items, photo.BomItems));
            return SelectiveDoorInsertion.PlanNewRack(
                new SelectiveDoorWrite(3, new SessionId(1), RackA, string.Empty, photo.Design, photo.System, photo.LinkedPropertyFinalStates,
                    new[] { RackViewAddress.Fondo(0) }, NewRack: true, Carrier: photo.Carrier, Products: photo.Products)
                { BomItems = items == null ? null : new RackBomItemsWrite(null, items) },
                false, Plain, Read(register ?? Register()), "Selectivo 1");
        }

        [Fact]
        public void ANewRackIsInsertedWithItsItems()
        {
            var items = new[] { Item("=Rack.Frentes * N") };
            var inserted = Insert(items);
            Assert.True(inserted.CanInsert, inserted.Reason);
            Assert.True(BomItemDocument.Same(items, Store.Deserialize(inserted.SealedJson).BomItems));

            var without = Insert(null);
            Assert.True(without.CanInsert, without.Reason);
            Assert.Null(without.SealedJson); // nothing to seal: it is inserted as always, without the items of the file of the library

            var gone = Insert(items, G9ContractTestSupport.Registry(G9ContractTestSupport.Literal(X, "Modulo", 5.0)));
            Assert.False(gone.CanInsert);
            Assert.True(gone.StaleDraft);
            Assert.EndsWith("No se insertó nada.", gone.Reason);
        }

        /// <summary>
        /// Un rack que aún no está en el dibujo no entra con una partida sin pieza o de una pieza ajena al catálogo: quedaría sin total. En uno del
        /// dibujo, la partida que ya estaba así no detiene lo demás.
        /// </summary>
        [Fact]
        public void ANewRackIsNotInsertedWithAnItemWithoutItsPiece()
        {
            var alien = Item("=2");
            alien.PieceId = "PIEZA_VIEJA";
            var none = Item("=2");
            none.PieceId = null;
            var refused = Insert(new[] { alien });
            Assert.Equal((false, true), (refused.CanInsert, refused.StaleDraft));
            Assert.Contains("la pieza «PIEZA_VIEJA» no está en el catálogo.", refused.Reason);
            Assert.Contains("«Volver a abrir» y corrígela en «Partidas del BOM».", refused.Reason);
            Assert.False(Insert(new[] { none }).CanInsert);

            var rack = Saved("=2");
            rack.BomItems[0].PieceId = "PIEZA_VIEJA";
            var (read, photo, json) = Open(rack);
            Assert.True(Write(json, photo, new RackBomItemsWrite(read.BomItems, new[] { rack.BomItems[0], Item("=3") })).CanWrite);
            Assert.False(Write(json, photo, new RackBomItemsWrite(read.BomItems, new[] { rack.BomItems[0], alien })).CanWrite);
        }

        // ------------------------------------------------------------------ la pestaña

        private static BomItemDraftReading Typed(string piece, string length, string formula)
            => Assert.Single(BomItemsDraft.Read(new[] { new BomItemDraftRow("1", piece, length, formula) }, Context(), Pieces));

        [Fact]
        public void ARowGivesItsItemOrSaysWhatIsWrong()
        {
            var right = Typed(Loose.Id, "48,5", "Rack.Frentes*2");
            Assert.False(right.IsWrong);
            Assert.Equal((Loose.Id, (double?)48.5, (int?)4), (right.Item.PieceId, right.Item.Length, right.Quantity));
            Assert.Null(right.Item.Formula);

            var wrong = Typed("", "-3", "=NADA");
            Assert.Equal("Elige la pieza.", wrong.PieceError);
            Assert.Equal("La longitud es un número mayor que cero, en pulgadas, o se deja vacía.", wrong.LengthError);
            Assert.False(string.IsNullOrWhiteSpace(wrong.FormulaError));
            Assert.Null(wrong.Item);

            var later = Typed(Loose.Id, "", "=Rack.Frentes - 5"); // the formula is right, the rack as it is gives no count
            Assert.False(later.IsWrong);
            Assert.Equal("Su fórmula da un número negativo (-3).", later.Notice);
        }

        /// <summary>Lo que ya estaba no se juzga en un rack del dibujo; en uno nuevo no hay nada que respetar, y cada fila se juzga entera.</summary>
        [Fact]
        public void ANewRackJudgesEveryRowWhole()
        {
            var context = Context(register: G9ContractTestSupport.Registry(G9ContractTestSupport.Literal(X, "Modulo", 5.0)));
            var alien = Item("=2");
            alien.PieceId = "PIEZA_VIEJA";
            var gone = Item("=N * 2"); // su variable ya no está, y su fórmula no se puede escribir
            var rows = BomItemsDraft.RowsOf(new[] { alien, gone }, context);

            var there = BomItemsDraft.Read(rows, context, Pieces);
            Assert.All(there, row => Assert.False(row.IsWrong));
            Assert.Equal("Su fórmula usa una variable que ya no está en el dibujo.", there[1].Notice);

            var asNew = BomItemsDraft.Read(rows, context, Pieces, isNewRack: true);
            Assert.StartsWith("La pieza «PIEZA_VIEJA» no está en el catálogo", asNew[0].PieceError);
            Assert.Equal((null, "Su fórmula usa una variable que ya no está en el dibujo. Escríbela de nuevo."), (asNew[1].PieceError, asNew[1].FormulaError));

            // Con las variables leídas otra vez, en un rack nuevo se ve la fórmula como estaba escrita.
            var typed = new BomItemDraftRow(gone.Id, gone.PieceId, string.Empty, "=N * 2");
            Assert.Equal("=N * 2", BomItemsDraft.Renewed(typed, gone, context, isNewRack: true).Formula);
            Assert.Equal(string.Empty, BomItemsDraft.Renewed(typed, gone, context, isNewRack: false).Formula);
            Assert.Same(typed, BomItemsDraft.Renewed(typed, null, context, isNewRack: true));
        }

        /// <summary>«1,200» es mil doscientos para quien lo escribe: no se toma como 1.2. La coma decimal sigue valiendo.</summary>
        [Theory]
        [InlineData("48,5", 48.5)]
        [InlineData("0,125", 0.125)]
        [InlineData("1200", 1200.0)]
        [InlineData("1,200", null)]
        [InlineData("12,000.5", null)]
        public void ALengthWithThousandsIsAsked(string typed, double? length)
        {
            var row = Typed(Loose.Id, typed, "=2");
            Assert.Equal((length == null ? "Escribe la longitud sin coma de millares, en pulgadas." : null, length), (row.LengthError, row.Item?.Length));
        }

        [Fact]
        public void AnItemThatIsBeingCorrectedSaysItAndNotThatItsVariableIsGone()
            => Assert.Equal("Está sin corregir en «Partidas del BOM».", Context().Count((JsonElement?)null).Error);

        /// <summary>
        /// La pieza que la seguridad ya cuenta a mano (guía de entrada, defensa de montacargas) se suma con la partida, y la fila lo avisa: puede
        /// ser a propósito o un descuido.
        /// </summary>
        [Fact]
        public void APieceTheSafetyAlreadyCountsByHandIsAddedAndSaysSo()
        {
            const string guide = "GUIA_ENTRADA";
            var design = Design();
            design.SafetySelections.Add(new SelectiveSafetySelection { ElementId = guide, Quantity = 4 });
            var context = Context(design);
            Assert.Equal((4, 0), (context.CountedByHand(guide), context.CountedByHand(Loose.Id)));

            var row = Assert.Single(BomItemsDraft.Read(new[] { new BomItemDraftRow("1", guide, "", "=Rack.Frentes*2") }, context, Pieces));
            Assert.False(row.IsWrong);
            Assert.Equal("La seguridad del rack ya cuenta 4 de esta pieza, escritas a mano: se suman.", row.Notice);

            var line = Assert.Single(Bom(new[] { row.Item }, design).Bom.Lines, l => l.ProfileId == guide);
            Assert.Equal((8, 4), (line.Quantity, line.Calculated));

            // Una pieza que el rack dibuja no se escribe a mano: su cantidad sale del dibujo y no hay nada que avisar.
            Assert.Null(Assert.Single(BomItemsDraft.Read(new[] { new BomItemDraftRow("1", Loose.Id, "", "=4") }, context, Pieces)).Notice);
        }

        // ------------------------------------------------------------------ la biblioteca

        /// <summary>A la biblioteca va la fórmula con sus nombres, y en otro dibujo toma la variable que allí se llama igual.</summary>
        [Fact]
        public void TheLibraryKeepsTheFormulaWithItsNames()
        {
            var items = new[] { Item("=Rack.Frentes * N", length: 48.0) };
            var file = Assert.Single(BomItemsDraft.ForLibrary(items, Context(), out var error));
            Assert.Null(error);
            Assert.Equal(("=Rack.Frentes * N", true), (file.Formula, file.Quantity == null));
            Assert.DoesNotContain(N, JsonSerializer.Serialize(file), StringComparison.OrdinalIgnoreCase);

            var other = G9ContractTestSupport.Registry(LinkedNumberTests.NumberJson(H, "N", 10.0));
            var opened = Assert.Single(BomItemsDraft.FromLibrary(new[] { file }, Context(register: other), out var notice));
            Assert.Null(notice);
            Assert.Equal((20, (double?)48.0), (Context(register: other).Count(opened.Quantity).Quantity, opened.Length));
            Assert.Null(opened.Formula);
            Assert.NotEqual(file.Id, opened.Id);
        }

        [Fact]
        public void ADrawingWithoutTheVariableOpensTheItemToBeCorrected()
        {
            var without = Context(register: G9ContractTestSupport.Registry(G9ContractTestSupport.Literal(X, "Modulo", 5.0)));
            var opened = BomItemsDraft.FromLibrary(new[] { new BomItemDocument { Id = "1", PieceId = Loose.Id, Formula = "=N * 2" } }, without, out var notice);
            Assert.Contains("necesita revisión: corrígela en «Partidas del BOM» antes de insertar el rack.", notice);
            var reading = Assert.Single(BomItemsDraft.Read(BomItemsDraft.RowsOf(opened, without), without, Pieces));
            Assert.True(reading.IsWrong);
            Assert.NotNull(reading.FormulaError);
        }

        [Fact]
        public void AnItemThatCannotBeNamedIsNotSavedInTheLibrary()
        {
            var withoutN = Context(register: G9ContractTestSupport.Registry(G9ContractTestSupport.Literal(X, "Modulo", 5.0)));
            Assert.Null(BomItemsDraft.ForLibrary(new[] { Item("=N") }, withoutN, out var error));
            Assert.Contains("usa una variable que no se puede nombrar", error);
            Assert.Null(BomItemsDraft.ForLibrary(null, withoutN, out var none));
            Assert.Null(none);
        }
    }
}
