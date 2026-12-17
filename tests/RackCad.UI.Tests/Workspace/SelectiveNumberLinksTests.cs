#nullable enable
using System;
using System.Collections.Generic;
using System.Linq;
using RackCad.Application.Catalogs;
using RackCad.Application.Persistence;
using RackCad.Application.ProjectVariables;
using RackCad.Application.VentanaRackCad;
using RackCad.Application.Workspace;
using RackCad.Domain.Systems.Selective;
using RackCad.UI.VentanaRackCad;
using Xunit;
using static RackCad.UI.Tests.SelectiveWindowFixtures;

namespace RackCad.UI.Tests
{
    /// <summary>
    /// I-74 Lote 08 (ADR-0060): the numbers with no unit and the counts of the structure in the window. Each one is the field of always, now
    /// linkable to a variable of number: the scale of the text, the pallets per level, the fondos, the fronts and the levels. A count linked
    /// changes the structure as typing the number does. And the page «Variables» creates a variable of number. Generic sample racks, no data
    /// of a client.
    /// </summary>
    public sealed class SelectiveNumberLinksTests
    {
        private const string VarN = "7b2e1d4f-3c5a-4f9b-8d2e-1a4c6e8b0d21";
        private const string VarDos = "7b2e1d4f-3c5a-4f9b-8d2e-1a4c6e8b0d22";

        private static RackCatalog Catalog => UiSupport.LoadCatalogSafe();

        private static ProjectVariableDocument Number(string id, string name, double value) => new ProjectVariableDocument
        {
            VariableId = id,
            Name = name,
            Type = VariableType.Number.ToString(),
            Definition = new ProjectVariableDefinitionDocument { Kind = "literal", Value = value },
        };

        /// <summary>A (44 in), a length; N = 3 and DOS = 2, numbers.</summary>
        private static ProjectVariablesReadResult Register() => Variables(Length(VarA, "A", 44.0), Number(VarN, "N", 3.0), Number(VarDos, "DOS", 2.0));

        private static SelectiveEditorViewModel Editor(SelectivePalletDesign design) => Linkable(design, Register());

        private static IEnumerable<DynamicFieldItem> All(SelectiveEditorViewModel vm)
            => vm.Essentials.OfType<DynamicFieldItem>()
                .Concat(vm.FondoRows.SelectMany(row => new[] { row.Fronts, row.Depth, row.Cabecera, row.Separator }).Where(field => field != null)!)
                .Concat(vm.CellFields.OfType<DynamicFieldItem>()).Concat(vm.FrontFields);

        private static SelectiveElementFieldItem Element(SelectiveEditorViewModel vm, string key)
            => Assert.IsType<SelectiveElementFieldItem>(Assert.Single(All(vm), field => field.Key == key));

        private static IReadOnlyList<string> Linked(SelectiveEditorViewModel vm) => vm.Draft.SnapshotForWrite()!.LinkedPropertyFinalStates
            .Where(pair => pair.Value.IsReference || pair.Value.IsExpression).Select(pair => pair.Key.Value).OrderBy(token => token, StringComparer.Ordinal).ToList();

        private static string Refused(SelectiveLinkedFieldItem item, string text)
        {
            item.Type(text);
            Assert.False(item.CommitByEnter());
            var error = item.Error;
            Assert.False(string.IsNullOrWhiteSpace(error));
            item.Cancel();
            return error;
        }

        // ------------------------------------------------------------------ the numbers with no unit

        [Fact]
        public void TheScaleOfTheTextTakesANumberAndNeverALength()
        {
            var vm = Editor(Structure());
            var scale = Assert.Single(vm.AnnotationFields.OfType<SelectiveLinkedFieldItem>(), item => item.Key == "scale");

            Enter(scale, "=N");

            Assert.Equal(3.0, vm.Draft.AnnotationScale);
            Assert.Equal(new[] { "selective.textScale" }, Linked(vm));
            Assert.DoesNotContain(" in", scale.EffectiveText);
            Refused(scale, "=A");
            Assert.Equal(3.0, vm.Draft.AnnotationScale);
        }

        [Fact]
        public void ThePalletsPerLevelOfTheRackLinkEveryCell()
        {
            var vm = Editor(Structure());

            Enter(Element(vm, "rCount").Linked, "=N");

            var cells = Enumerable.Range(0, vm.Draft.FrontCount(0)).Sum(front => vm.Draft.LevelCount(0, front));
            Assert.Equal(cells, Linked(vm).Count);
            Assert.All(Linked(vm), token => Assert.StartsWith("selective.cell.palletCount@", token));
            Assert.All(vm.Draft.Design!.Bays.SelectMany(bay => bay.Levels), cell => Assert.Equal(3, cell.PalletCount));
            Refused(Element(vm, "rCount").Linked, "=A");
        }

        // ------------------------------------------------------------------ the counts

        [Fact]
        public void WithVariablesTheFondosAreLinkedInTheirFieldAndWithoutThemTheyKeepTheFieldOfAlways()
        {
            Assert.IsNotType<SelectiveLinkedFieldItem>(Field(SelectiveEditor(Structure()).Essentials, FondosKey));

            var vm = Editor(Structure());
            Enter(LinkableItem(vm, FondosKey), "=DOS");

            Assert.Equal(2, vm.Draft.FondoCount);
            Assert.Equal(new[] { "selective.fondos" }, Linked(vm));
            Refused(LinkableItem(vm, FondosKey), "=A");
        }

        [Fact]
        public void TheFrontsOfTheRackFollowTheirVariableInEveryFondo()
        {
            var vm = Editor(TwoFondos());

            Enter(Element(vm, "fronts").Linked, "=DOS");

            Assert.Equal((2, 2), (vm.Draft.FrontCount(0), vm.Draft.FrontCount(1)));
            Assert.Equal(new[] { "selective.fondo.fronts@1", "selective.fondo.fronts@2" }, Linked(vm));
            // The texts of the guide of the Owner Validation (OV-08).
            Assert.Equal(SelectiveLinkedFieldItem.OtherTypeText, Refused(Element(vm, "fronts").Linked, "=A"));
            Assert.Equal("La fórmula no da un número de frentes válido: debe ser un entero mayor o igual que 1.", Refused(Element(vm, "fronts").Linked, "=N/2"));
            Assert.Equal("La fórmula no da un número de fondos válido: debe ser un entero de 1 a 4.", Refused(LinkableItem(vm, FondosKey), "=N*2"));
        }

        [Fact]
        public void TheFrontsOfAFondoAndTheLevelsOfAFrontAreLinkedWhereTheyAre()
        {
            var vm = Editor(TwoFondos());

            Enter(Element(vm, "fondo1Fronts").Linked, "=DOS");
            Assert.Equal((2, 2), (vm.Draft.FrontCount(0), vm.Draft.FrontCount(1)));
            Assert.Equal(new[] { "selective.fondo.fronts@2" }, Linked(vm));

            vm.ClickCell(0, 0, control: false, shift: false);
            Enter(Element(vm, "fLevels").Linked, "=DOS");
            Assert.Equal(2, vm.Draft.LevelCount(0, 0));
            Assert.Contains("selective.front.levels@1.1", Linked(vm));
        }

        [Fact]
        public void TheLevelsOfTheRackGrowAsTypingThem()
        {
            var vm = Editor(Structure());

            Enter(Element(vm, "rLevels").Linked, "=N+1");

            Assert.All(Enumerable.Range(0, vm.Draft.FrontCount(0)), front => Assert.Equal(4, vm.Draft.LevelCount(0, front)));
            Assert.All(Linked(vm), token => Assert.StartsWith("selective.front.levels@", token));
        }

        // ------------------------------------------------------------------ the page «Variables»

        private static VariablesPageViewModel Page(ProjectVariablesReadResult register)
        {
            var page = new VariablesPageViewModel(new SessionId(7), products: () => Catalog);
            Assert.True(page.Load(new VariablesDoorRead(1, true, register, new List<ProjectVariableScanEntry>(),
                new CustomPropertiesStore().Read(CustomPropertiesPayload.Absent()), null)));
            return page;
        }

        [Fact]
        public void ThePageSaysANumberWithNoUnitAndCreatesOne()
        {
            var page = Page(Register());
            var n = page.Rows.Single(row => row.Name == "N");
            Assert.True(n.IsNumber);
            Assert.Equal("3", n.ValueText);
            Assert.Equal("44 in", page.Rows.Single(row => row.Name == "A").ValueText);

            page.Select(n);
            Assert.True(page.InspectorIsWritten); // it is written, as a length
            Assert.Equal(string.Empty, page.InspectorUnit);
            // Revisión única, 3: its hint says no inches; that of a length still does.
            Assert.Equal("Un número, sin unidad, o «=» y una fórmula. Lo escrito va al borrador al salir del campo o con Enter.", page.InspectorDefinitionHint);
            page.Select(page.Rows.Single(row => row.Name == "A"));
            Assert.StartsWith("Un número en pulgadas, o «=»", page.InspectorDefinitionHint);
            page.Select(n);

            page.NewNumberVariable();
            var row = page.Rows.Last();
            Assert.True(row.IsNew);
            Assert.Equal(VariableType.Number, row.Type);
            page.InspectorName = "M";
            page.CommitInspectorName();
            page.InspectorDefinition = "=N*2";
            page.CommitInspectorDefinition();
            Assert.Equal("6", row.ValueText);
            Assert.False(row.HasProblem);
        }
    }
}
