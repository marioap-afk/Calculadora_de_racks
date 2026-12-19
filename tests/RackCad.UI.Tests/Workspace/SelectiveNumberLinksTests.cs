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
        private const string VarSi = "7b2e1d4f-3c5a-4f9b-8d2e-1a4c6e8b0d23";

        private static RackCatalog Catalog => UiSupport.LoadCatalogSafe();

        private static ProjectVariableDocument Number(string id, string name, double value) => new ProjectVariableDocument
        {
            VariableId = id,
            Name = name,
            Type = VariableType.Number.ToString(),
            Definition = new ProjectVariableDefinitionDocument { Kind = "literal", Value = value },
        };

        private static ProjectVariableDocument YesNo(string id, string name, bool value) => new ProjectVariableDocument
        {
            VariableId = id,
            Name = name,
            Type = VariableType.Boolean.ToString(),
            Definition = new ProjectVariableDefinitionDocument { Kind = "literal", Value = SelectiveYesNoProperties.Of(value) },
        };

        /// <summary>
        /// A (44 in), a length; N = 3 and DOS = 2, numbers; SI, a Sí/No. Since the Lote 26 (ADR-0080) a number and a length are one kind, so the
        /// variable of another type is the Sí/No.
        /// </summary>
        private static ProjectVariablesReadResult Register()
            => Variables(Length(VarA, "A", 44.0), Number(VarN, "N", 3.0), Number(VarDos, "DOS", 2.0), YesNo(VarSi, "SI", true));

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
        public void TheScaleOfTheTextTakesAnyNumberAndNeverASiNo()
        {
            var vm = Editor(Structure());
            var scale = Assert.Single(vm.AnnotationFields.OfType<SelectiveLinkedFieldItem>(), item => item.Key == "scale");

            Enter(scale, "=N");

            Assert.Equal(3.0, vm.Draft.AnnotationScale);
            Assert.Equal(new[] { "selective.textScale" }, Linked(vm));
            Assert.DoesNotContain(" in", scale.EffectiveText);
            Assert.StartsWith("«SI» da Sí o No", Refused(scale, "=SI"));
            Assert.Equal(3.0, vm.Draft.AnnotationScale);
            Assert.Equal(LinkedPropertyEditSession.NoUnitMessage, Refused(scale, "2[m]")); // I-74 Lote 26: a scale has no unit
            Assert.Equal(3.0, vm.Draft.AnnotationScale);

            // I-74 Lote 26 (ADR-0080): the name of a variable of length governs a scale too, with no unit.
            Enter(scale, "=A");
            Assert.Equal(44.0, vm.Draft.AnnotationScale);
            Assert.DoesNotContain(" in", scale.EffectiveText);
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
            Assert.StartsWith("«SI» da Sí o No", Refused(Element(vm, "rCount").Linked, "=SI"));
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
            Assert.StartsWith("«SI» da Sí o No", Refused(LinkableItem(vm, FondosKey), "=SI"));
            Assert.Equal("La fórmula no da un número de fondos válido: debe ser un entero de 1 a 4.", Refused(LinkableItem(vm, FondosKey), "=A")); // a length, judged by its domain
        }

        [Fact]
        public void TheFrontsOfTheRackFollowTheirVariableInEveryFondo()
        {
            var vm = Editor(TwoFondos());

            Enter(Element(vm, "fronts").Linked, "=DOS");

            Assert.Equal((2, 2), (vm.Draft.FrontCount(0), vm.Draft.FrontCount(1)));
            Assert.Equal(new[] { "selective.fondo.fronts@1", "selective.fondo.fronts@2" }, Linked(vm));
            // The texts of the guide of the Owner Validation (OV-08).
            Assert.StartsWith("«SI» da Sí o No", Refused(Element(vm, "fronts").Linked, "=SI"));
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

        // I-74 Lote 26 (ADR-0080): a length and a number are one kind, «Número», told the same; the page creates them with «Nueva variable».
        [Fact]
        public void ThePageSaysEveryNumberTheSameAndCreatesThemWithOneButton()
        {
            var page = Page(Register());
            var n = page.Rows.Single(row => row.Name == "N");
            var a = page.Rows.Single(row => row.Name == "A");
            Assert.True(n.IsNumber);
            Assert.True(a.IsNumber);
            Assert.Equal("3", n.ValueText);
            Assert.Equal("44", a.ValueText);
            Assert.Equal("Número", n.TypeText);
            Assert.Equal("Número", a.TypeText);

            page.Select(n);
            Assert.True(page.InspectorIsWritten);
            var hint = page.InspectorDefinitionHint;
            Assert.StartsWith("Un número (en pulgadas en una medida; sin unidad en una cantidad), un número con su unidad, 2.5[m]", hint);
            page.Select(a);
            Assert.Equal(hint, page.InspectorDefinitionHint);
            page.Select(n);

            page.NewVariable();
            var row = page.Rows.Last();
            Assert.True(row.IsNew);
            Assert.Equal(VariableType.Length, row.Type); // the type a version from before the Lote 26 reads
            Assert.Equal("Número", row.TypeText);
            page.InspectorName = "M";
            page.CommitInspectorName();
            page.InspectorDefinition = "=N*2";
            page.CommitInspectorDefinition();
            Assert.Equal("6", row.ValueText);
            Assert.False(row.HasProblem);

            // A number with its unit, with no «=»: it is kept as it was written, and it is worth its inches.
            page.InspectorDefinition = "2.5[m]";
            page.CommitInspectorDefinition();
            Assert.Equal(string.Empty, page.InspectorDefinitionError);
            Assert.Equal("2.5[m]", row.DefinitionShown);
            Assert.Equal("98.425", row.ValueText);

            // A unit written wrong says which there are.
            page.InspectorDefinition = "2[M]";
            page.CommitInspectorDefinition();
            Assert.Equal("Unidad no admitida: usa [mm], [cm], [m], [in] o [ft].", page.InspectorDefinitionError);
            Assert.Equal(("No válida", "2[M]"), (row.Tag, row.DefinitionShown));
        }
    }
}
