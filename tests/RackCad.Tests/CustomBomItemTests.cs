using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json;
using RackCad.Application.Bom;
using RackCad.Application.BomItems;
using RackCad.Application.Catalogs;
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
    /// I-77-L03 (ADR-0069): la partida personalizada. Una pieza que no está en el catálogo, con su descripción escrita a mano y su cantidad como
    /// fórmula: su renglón del BOM, el total, el Excel, cómo se escribe en la pestaña, cómo se guarda y cómo va a la biblioteca.
    /// </summary>
    public class CustomBomItemTests
    {
        private const string N = Y;

        private static RackCatalog Catalog => LinkedPropertyContractCases.Catalog;

        private static SelectiveLinkedContext Plain => SelectiveLinkedContext.Of(Catalog);

        private static IReadOnlyList<BomPiece> Pieces => BomPieces.Of(Catalog);

        private static BomPiece Loose => Pieces.First(piece => piece.Category == SelectiveBomBuilder.Separador);

        private static ProjectVariablesDocument Register(double n = 3.0)
            => G9ContractTestSupport.Registry(G9ContractTestSupport.Literal(X, "Modulo", 5.0), LinkedNumberTests.NumberJson(N, "N", n));

        private static SelectivePalletDesign Design()
        {
            var draft = SelectiveDraftEditor.CreateNew(Catalog);
            Assert.True(draft.Recompose(), draft.LastError);
            return draft.Design;
        }

        private static SelectiveRackSystem System(SelectivePalletDesign design) => new SelectiveGeometryResolver().Resolve(design, Catalog);

        private static BomItemContext Context(ProjectVariablesDocument register = null)
        {
            var context = RackBomItems.ContextOf(RackA, () => System(Design()), Catalog, Read(register ?? Register()), out var error);
            Assert.True(context != null, error);
            return context;
        }

        private static JsonElement? Formula(string formula)
        {
            var typed = Context().Type(formula);
            Assert.True(typed.Stored != null, typed.Error);
            return typed.Stored;
        }

        private static BomItemDocument Custom(string description, string formula = "=Rack.Frentes", double? length = null)
            => new BomItemDocument { Id = Guid.NewGuid().ToString("D"), Description = description, Length = length, Quantity = Formula(formula) };

        private static BomItemDocument Catalogued(string formula)
            => new BomItemDocument { Id = Guid.NewGuid().ToString("D"), PieceId = Loose.Id, Quantity = Formula(formula) };

        private static BomBuildResult Bom(params BomItemDocument[] items)
            => RackBomItems.Build(RackA, "S", System(Design()), Catalog, items, Read(Register()));

        private static IReadOnlyList<BomComponent> Calculated(BillOfMaterials bom) => bom.Components.Where(component => component.Calculated > 0).ToList();

        // ------------------------------------------------------------------ el BOM

        /// <summary>El Selectivo nuevo tiene 2 frentes: «uno por frente» son 2, en la categoría «Personalizada», con la descripción escrita.</summary>
        [Fact]
        public void ACustomItemIsALineOfItsOwnCategory()
        {
            var bom = Bom(Custom("  Protector especial\n de   esquina ")).Bom;
            var item = Assert.Single(Calculated(bom));
            Assert.Equal((BomPieces.Custom, "PROTECTOR ESPECIAL DE ESQUINA", "Protector especial de esquina", 0.0, 2, 2),
                (item.Category, item.ProfileId, item.Description, item.Length, item.Quantity, item.Calculated));
            var piece = Assert.Single(item.Pieces);
            Assert.Equal((BomPieces.Custom, "PROTECTOR ESPECIAL DE ESQUINA", 1), (piece.Category, piece.ProfileId, piece.Quantity));
            var line = Assert.Single(bom.Lines, l => l.Category == BomPieces.Custom);
            Assert.Equal(("Protector especial de esquina", 2, 2), (line.Description, line.Quantity, line.Calculated));
        }

        /// <summary>La misma descripción con otras mayúsculas o espacios es un renglón; otra descripción, otro; nunca se junta con una del catálogo.</summary>
        [Fact]
        public void TheSameDescriptionIsOneLineAndAnotherIsNot()
        {
            var bom = Bom(Custom("Protector especial", "=2"), Custom("PROTECTOR   especial", "=3"), Custom("Protector especial tipo X", "=1"),
                Custom("Protector especial", "=1", length: 48.0), Catalogued("=4")).Bom;
            var custom = Calculated(bom).Where(component => component.Category == BomPieces.Custom)
                .Select(component => (component.ProfileId, component.Length, component.Quantity)).OrderBy(c => c.ProfileId).ThenBy(c => c.Length).ToList();
            Assert.Equal(new[] { ("PROTECTOR ESPECIAL", 0.0, 5), ("PROTECTOR ESPECIAL", 48.0, 1), ("PROTECTOR ESPECIAL TIPO X", 0.0, 1) }, custom);
            Assert.Equal(4, Assert.Single(Calculated(bom), component => component.ProfileId == Loose.Id).Quantity);
        }

        /// <summary>En el total del dibujo, la misma pieza de dos racks es un renglón, por las copias de cada uno.</summary>
        [Fact]
        public void TheTotalJoinsTheSamePieceOfTwoRacks()
        {
            var total = ConsolidatedBomBuilder.Build(new[]
            {
                new ConsolidatedRackBom { Name = "S0", Kind = "Selectivo", Copies = 1, Bom = Bom(Custom("Tope especial", "=2")).Bom },
                new ConsolidatedRackBom { Name = "S1", Kind = "Selectivo", Copies = 3, Bom = Bom(Custom("tope ESPECIAL", "=1")).Bom },
            });
            var item = Assert.Single(total.GrandTotal.Components, component => component.Category == BomPieces.Custom);
            Assert.Equal(("TOPE ESPECIAL", 2 + 3, 5), (item.ProfileId, item.Quantity, item.Calculated));
        }

        /// <summary>Sin descripción no hay pieza: el BOM lo dice, nunca es un cero. Con una pieza del catálogo también, cuenta esa, como una versión anterior.</summary>
        [Fact]
        public void ACustomItemWithoutDescriptionSaysSo()
        {
            var result = Bom(Custom(" \t "), Custom("Tope especial", "=Rack.Frentes - 9"));
            Assert.False(result.IsSuccess);
            Assert.Contains("la partida «personalizada sin descripción»: falta escribir la descripción de la pieza personalizada.", result.Error);
            Assert.Contains("la partida «Tope especial»: su fórmula da un número negativo (-7).", result.Error);

            var both = Custom("Tope especial", "=3");
            both.PieceId = Loose.Id;
            Assert.False(both.IsCustom);
            var item = Assert.Single(Calculated(Bom(both).Bom));
            Assert.Equal((Loose.Id, 3), (item.ProfileId, item.Quantity));

            Assert.Equal("Falta escribir la descripción de la pieza personalizada.", RackBomItems.PieceProblem(Custom(string.Empty), null));
            Assert.Equal("Su longitud debe ser un número mayor que cero, o vacía.", RackBomItems.PieceProblem(Custom("Tope", length: -1.0), null));
        }

        /// <summary>Una descripción que empieza con «=» sigue siendo texto en el Excel: nunca una fórmula de Excel.</summary>
        [Fact]
        public void TheExcelKeepsTheDescriptionAsText()
        {
            var total = ConsolidatedBomBuilder.Build(new[]
            {
                new ConsolidatedRackBom { Name = "S0", Kind = "Selectivo", Copies = 1, Bom = Bom(Custom("=1+1 tope", "=2")).Bom },
            });
            var rows = BomExcelTestKit.Rows(BomExcelTestKit.Unzip(ConsolidatedBomXlsxExporter.ToXlsx(total))["xl/worksheets/sheet1.xml"]);
            var cells = rows.SelectMany(row => row).Where(cell => cell.Raw == "=1+1 tope" || cell.Raw == "=1+1 TOPE").ToList();
            Assert.NotEmpty(cells);
            Assert.All(cells, cell => Assert.False(cell.IsNumber));
            Assert.Contains(rows, row => row.Any(cell => cell.Raw == BomPieces.Custom));
        }

        // ------------------------------------------------------------------ la pestaña

        private static BomItemDraftReading Typed(string description, string formula = "=Rack.Frentes", string length = "")
            => Assert.Single(BomItemsDraft.Read(new[] { new BomItemDraftRow("1", BomPieces.CustomId, length, formula, Description: description) }, Context(), Pieces));

        /// <summary>Del nombre solo se pide que no quede vacío; los espacios de más se juntan.</summary>
        [Fact]
        public void ARowOfACustomPieceAsksOnlyForItsDescription()
        {
            Assert.Equal("Escribe la descripción de la pieza.", Typed("  \r\n ").PieceError);
            Assert.Equal("Escribe la descripción de la pieza.", Typed(null).PieceError);
            Assert.Equal("La descripción admite hasta 250 caracteres.", Typed(new string('x', 251)).PieceError);

            var right = Typed("  Tope\r\n especial «A» #3 / 50% ");
            Assert.False(right.IsWrong);
            Assert.Equal((null, "Tope especial «A» #3 / 50%", (int?)2), (right.Item.PieceId, right.Item.Description, right.Quantity));
            Assert.True(right.Item.IsCustom);
            Assert.Null(right.Notice); // nunca «la seguridad ya cuenta… a mano»: no es una pieza del catálogo
            Assert.False(Typed(new string('x', 250)).IsWrong);
        }

        /// <summary>
        /// La fila de una partida guardada vuelve a decir lo mismo y deja la partida como estaba; otra descripción da otra partida; otra pieza la
        /// vuelve del catálogo, sin descripción.
        /// </summary>
        [Fact]
        public void ARowOfAStoredCustomItem()
        {
            var stored = Custom("Tope especial");
            stored.ExtensionData = new Dictionary<string, JsonElement> { ["Later"] = JsonDocument.Parse("7").RootElement };
            var row = Assert.Single(BomItemsDraft.RowsOf(new[] { stored }, Context()));
            Assert.Equal((BomPieces.CustomId, "Tope especial", true), (row.PieceId, row.Description, row.IsCustom));

            var same = Assert.Single(BomItemsDraft.Read(new[] { row with { Description = " Tope  especial" } }, Context(), Pieces));
            Assert.True(BomItemDocument.Same(new[] { stored }, new[] { same.Item }));

            var other = Assert.Single(BomItemsDraft.Read(new[] { row with { Description = "Tope especial B" } }, Context(), Pieces));
            Assert.Equal(("Tope especial B", 7), (other.Item.Description, other.Item.ExtensionData["Later"].GetInt32()));

            var catalogued = Assert.Single(BomItemsDraft.Read(new[] { row with { PieceId = Loose.Id } }, Context(), Pieces));
            Assert.Equal((Loose.Id, (string)null, false), (catalogued.Item.PieceId, catalogued.Item.Description, catalogued.Item.IsCustom));

            // Una fila a medias va a la copia del borrador como está escrita, y sigue siendo personalizada.
            var unfinished = BomItemsDraft.Unfinished(new BomItemDraftRow("2", BomPieces.CustomId, "", "=", Description: null));
            Assert.Equal((null, string.Empty, true), (unfinished.PieceId, unfinished.Description, unfinished.IsCustom));
            Assert.Equal(BomPieces.CustomId, Assert.Single(BomItemsDraft.RowsOf(new[] { unfinished }, Context())).PieceId);
            Assert.Null(BomItemsDraft.Unfinished(new BomItemDraftRow("3", Loose.Id, "", "=", Description: "queda fuera")).Description);
        }

        // ------------------------------------------------------------------ guardar, insertar y la biblioteca

        private static readonly SelectivePalletDesignStore Store = new SelectivePalletDesignStore();

        /// <summary>La personalizada guarda su descripción; una del catálogo se guarda como antes, sin el campo nuevo.</summary>
        [Fact]
        public void ACustomItemIsStoredWithItsDescriptionAndACatalogueOneAsBefore()
        {
            var rack = Rack(Design(), RackA);
            rack.BomItems = new List<BomItemDocument> { Custom("Tope especial"), Catalogued("=2") };
            var json = Store.Serialize(rack);
            var read = Store.Deserialize(json);
            Assert.True(BomItemDocument.Same(rack.BomItems, read.BomItems));
            Assert.Equal(("Tope especial", true, false), (read.BomItems[0].Description, read.BomItems[0].IsCustom, read.BomItems[1].IsCustom));
            Assert.Null(read.BomItems[1].Description);

            Assert.DoesNotContain("IsCustom", json);

            // Los campos que se guardan: los de siempre, y la descripción solo en una personalizada.
            static IEnumerable<string> Members(BomItemDocument item)
                => JsonDocument.Parse(JsonSerializer.Serialize(item)).RootElement.EnumerateObject().Select(member => member.Name);
            Assert.Equal(new[] { "Id", "PieceId", "Length", "Quantity", "Formula" }, Members(Catalogued("=2")));
            Assert.Equal(new[] { "Id", "PieceId", "Description", "Length", "Quantity", "Formula" }, Members(Custom("Tope especial")));
        }

        private static SelectiveNewRackPlan Insert(IReadOnlyList<BomItemDocument> items)
        {
            var draft = new SelectiveDraftEditor(Plain);
            draft.SetCarrier(SelectivePalletDesignDocument.From(Design(), RackA, null));
            Assert.True(draft.LoadFrom(Design(), new Dictionary<PropertyId, LinkedPropertyEditState>(), null), draft.LastError);
            draft.SetBomItems(items);
            var photo = draft.SnapshotForWrite();
            return SelectiveDoorInsertion.PlanNewRack(
                new SelectiveDoorWrite(3, new SessionId(1), RackA, string.Empty, photo.Design, photo.System, photo.LinkedPropertyFinalStates,
                    new[] { RackViewAddress.Fondo(0) }, NewRack: true, Carrier: photo.Carrier, Products: photo.Products)
                { BomItems = new RackBomItemsWrite(null, items) },
                false, Plain, Read(Register()), "Selectivo 1");
        }

        /// <summary>Un rack nuevo entra con su partida personalizada; sin descripción, no entra y dice por qué.</summary>
        [Fact]
        public void ANewRackIsInsertedWithItsCustomItem()
        {
            var items = new[] { Custom("Tope especial") };
            var inserted = Insert(items);
            Assert.True(inserted.CanInsert, inserted.Reason);
            Assert.True(BomItemDocument.Same(items, Store.Deserialize(inserted.SealedJson).BomItems));

            var refused = Insert(new[] { Custom("  ") });
            Assert.False(refused.CanInsert);
            Assert.Contains("falta escribir la descripción de la pieza personalizada.", refused.Reason);
        }

        /// <summary>A la biblioteca va la descripción con la fórmula por nombres; en otro dibujo se abre sin pedir revisión, aunque no esté en el catálogo.</summary>
        [Fact]
        public void TheLibraryKeepsTheDescription()
        {
            var file = Assert.Single(BomItemsDraft.ForLibrary(new[] { Custom("Tope especial", "=Rack.Frentes * N") }, Context(), out var error));
            Assert.Null(error);
            Assert.Equal(("Tope especial", "=Rack.Frentes * N"), (file.Description, file.Formula));

            var opened = Assert.Single(BomItemsDraft.FromLibrary(new[] { file }, Context(), out var notice, Pieces));
            Assert.Null(notice);
            Assert.Equal(("Tope especial", 6), (opened.Description, Context().Count(opened.Quantity).Quantity));

            BomItemsDraft.FromLibrary(new[] { new BomItemDocument { Id = "1", Description = "", Formula = "=2" } }, Context(), out var empty, Pieces);
            Assert.Equal("La partida «personalizada sin descripción» del BOM necesita revisión: corrígela en «Partidas del BOM» antes de insertar el rack.", empty);
        }

        /// <summary>La variable que usa una partida personalizada no se elimina, y el mensaje la nombra por su descripción.</summary>
        [Fact]
        public void AVariableACustomItemReadsNamesItByItsDescription()
        {
            var rack = Rack(Design(), RackA);
            rack.BomItems = new List<BomItemDocument> { Custom("Tope especial", "=Rack.Frentes * N") };
            var refused = ProjectVariableMutationPreflight.Delete(Register(), VariableId.Parse(N), new[] { View(rack) }, Plain);
            Assert.Equal(VariableMutationOutcome.BlockedByConsumers, refused.Outcome);
            Assert.Contains("La usa la partida «Tope especial» del BOM de «" + rack.Name + "»", refused.Error);
        }

        /// <summary>La ventana clásica no las cuenta, como cualquier partida (ADR-0052): avisa en vez de dar un BOM corto.</summary>
        [Fact]
        public void TheClassicEditorCountsItAsAnItem()
            => Assert.StartsWith("El rack tiene 1 partida calculada del BOM", BomItemsDraft.ClassicBomNotice(new[] { Custom("Tope especial") }));
    }
}
