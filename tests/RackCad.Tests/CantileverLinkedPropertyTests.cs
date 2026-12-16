using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using RackCad.Application.Bom;
using RackCad.Application.Catalogs;
using RackCad.Application.Persistence;
using RackCad.Application.ProjectVariables;
using RackCad.Application.StructuralSections;
using RackCad.Application.Systems.Cantilever;
using RackCad.Application.Systems.Dynamic;
using RackCad.Application.Systems.Selective;
using RackCad.Application.VentanaRackCad;
using RackCad.Application.Workspace;
using RackCad.Domain.Systems.Cantilever;
using Xunit;
using static RackCad.Tests.PostPeralteCommitFixture;

namespace RackCad.Tests
{
    /// <summary>
    /// I-74 Lote 20 (ADR-0064): los campos de un Cantiléver gobernados por variables. El catálogo, cada campo con lo que da su variable, los brazos de
    /// la matriz que siguen al brazo por omisión, lo que el resto de la línea pide de un valor, y el rack dentro del dibujo.
    /// </summary>
    public class CantileverLinkedPropertyTests
    {
        private const string N = Y;
        private const string RackA = G9ContractTestSupport.RackA;
        private const string RackB = G9ContractTestSupport.RackB;
        private const string ColumnW = "AISC-W-W10X33";
        private const string OtherW = "AISC-W-W12X26";
        private const string ArmHss = "AISC-HSS-RECT-HSS4X4X_250";
        private const string OtherHss = "AISC-HSS-RECT-HSS6X4X_250";
        private const string ArmChannel = "AISC-C-C10X15_3";

        private static readonly StructuralSectionCatalog Catalog = new CsvStructuralSectionCatalogProvider(CatalogDirectory.Resolve()).Load();

        private static PropertyId Id(string token) => PropertyId.Parse(token);

        private static PropertyId DefaultArm(CantileverArmField field) => CantileverLinkedProperties.ArmOf(field, ofCell: false);

        private static PropertyId CellArm(CantileverArmField field, int station = 2, int level = 2, int side = 0)
            => SelectivePlace.ArmCell(station - 1, level - 1, side).Of(CantileverLinkedProperties.ArmOf(field, ofCell: true));

        internal static CantileverDraftEditor Draft(bool doubleFace = false, int stations = 3, int levels = 3)
        {
            var draft = CantileverDraftEditor.CreateNew(Catalog);
            void Write(CantileverLineField field, string text) => Assert.Null(draft.Write(field, text));
            Write(CantileverLineField.StationCount, stations.ToString());
            Write(CantileverLineField.Spacing, "96");
            Write(CantileverLineField.LevelCount, levels.ToString());
            Write(CantileverLineField.ClearHeight, "24");
            if (doubleFace) Write(CantileverLineField.FaceMode, "Double");
            Write(CantileverLineField.ColumnSection, ColumnW);
            Write(CantileverLineField.BaseLength, "48");
            Assert.Null(draft.WriteArm(null, CantileverArmField.Section, ArmHss));
            Assert.Null(draft.WriteArm(null, CantileverArmField.CutLength, "36"));
            Assert.True(draft.IsResolved, string.Join(" | ", draft.Missing.Select(missing => missing.Message)));
            return draft;
        }

        private static LinkedPropertyEditState To(string variable)
        {
            Assert.True(VariableId.TryParse(variable, out var id));
            return LinkedPropertyEditState.Reference(1.0, id);
        }

        /// <summary>Lo que hace la ventana: pone el vínculo con el valor de la variable y lo compone; null, o por qué no se hizo.</summary>
        private static string TryLink(CantileverDraftEditor draft, string variable, double value, params PropertyId[] elements)
            => draft.Change(() => draft.SetSource(elements, To(variable), value, "V"));

        internal static void Link(CantileverDraftEditor draft, string variable, double value, params PropertyId[] elements)
        {
            Assert.Null(TryLink(draft, variable, value, elements));
            Assert.All(elements, element => Assert.True(draft.IsLinked(element), element.Value));
        }

        private static ProjectVariablesDocument Lengths(double x) => G9ContractTestSupport.Registry(G9ContractTestSupport.Literal(X, "V", x));

        private static ProjectVariablesDocument Number(string id, double n) => G9ContractTestSupport.Registry(LinkedNumberTests.NumberJson(id, "N", n));

        private static ProjectVariablesDocument Choice(VariableType type, string text) => G9ContractTestSupport.Registry(LinkedChoiceTests.ChoiceJson(X, "V", type, text));

        private static ProjectVariablesDocument YesNo(bool value) => G9ContractTestSupport.Registry(LinkedYesNoTests.YesNoJson(X, "V", value));

        private static EffectiveDesignResult<CantileverLineDesign> Resolve(CantileverLineDesign design, ProjectVariablesDocument register)
            => CantileverEffectiveDesign.Resolve(design, ProjectVariablesReadResult.Readable(register));

        private static CantileverLineDesign RoundTrip(CantileverLineDesign design)
        {
            var store = new RackProjectStore();
            return store.Deserialize(store.Serialize(RackProject.ForCantilever(design))).CantileverLineDesign;
        }

        private static double NumberOf(CantileverLineDesign design, PropertyId element)
        {
            Assert.True(CantileverLinkedProperties.TryGet(element, out var row), element.Value);
            return row.Read(design);
        }

        // ------------------------------------------------------------------ el catálogo

        [Fact]
        public void TheCatalogueHasEveryFieldOfTheWindow()
        {
            var rows = CantileverLinkedProperties.Catalogue;
            Assert.Equal(53, rows.Count);
            Assert.Equal(10, rows.Count(row => row.ElementKind == SelectivePlaceKind.ArmCell));
            Assert.Equal(rows.Count, rows.Select(row => row.Text.Order).Distinct().Count());
            Assert.Equal(rows.Count, rows.Select(row => row.Text.Title).Concat(Array.Empty<string>()).Distinct().Count());
            Assert.All(rows, row => Assert.Equal(row.Text.Title, SelectiveLinkedPropertyLabels.Title(row.PropertyId)));
            Assert.All(rows, row => Assert.Equal("0.####", row.NumberFormat));

            // Cada campo de la línea y cada campo de un brazo que edita la ventana tiene el suyo; los tramos de «Avanzada» se quedan a mano.
            foreach (var field in Enum.GetValues<CantileverArmField>())
            {
                Assert.Contains(rows, row => row.PropertyId.Equals(DefaultArm(field)));
                Assert.Contains(rows, row => row.PropertyId.Equals(CantileverLinkedProperties.ArmOf(field, ofCell: true)));
            }
        }

        [Theory]
        [InlineData("cantilever.spacing", true)]
        [InlineData("cantilever.spacing@1.1", false)]
        [InlineData("cantilever.arm.cutLength", false)]
        [InlineData("cantilever.arm.cutLength@2.3.1", true)]
        [InlineData("cantilever.arm.cutLength@2.3.2", true)]
        [InlineData("cantilever.arm.cutLength@2.3.3", false)]
        [InlineData("cantilever.arm.cutLength@2.3", false)]
        [InlineData("cantilever.arm.cutLength@02.3.1", false)]
        public void AnIdentityIsKnownOnlyInItsCanonicalPlace(string token, bool known)
            => Assert.Equal(known, CantileverLinkedProperties.TryGet(Id(token), out _));

        [Fact]
        public void AnElementIsNamedByItsStationItsLevelAndItsSide()
        {
            Assert.Equal("E2 · N3 +Y", SelectivePlace.ArmCell(1, 2, 0).Name);
            Assert.Equal("E2 · N3 −Y", SelectivePlace.ArmCell(1, 2, 1).Name);
            Assert.Equal(SelectivePlace.ArmCell(1, 2, 1), CantileverLinkedProperties.PlaceOf(new CantileverLineCell(1, 2, CantileverArmSide.NegativeY)));
            Assert.Equal(new CantileverLineCell(1, 2, CantileverArmSide.NegativeY), CantileverLinkedProperties.CellOf(SelectivePlace.ArmCell(1, 2, 1)));
        }

        // ------------------------------------------------------------------ cada campo

        private static (ProjectVariablesDocument Register, double Value) Giving(CantileverLinkedProperty row, double now)
        {
            string Measure() => SelectivePlace.BaseOf(row.PropertyId).Value;
            if (row.VariableType == VariableType.ChoiceProfile)
            {
                var text = Measure() switch
                {
                    "cantilever.columnSection" or "cantilever.baseSection" => OtherW,
                    "cantilever.separatorSection" => Other(CantileverDraftEditor.SeparatorFamilies, now),
                    "cantilever.braceSection" => Other(CantileverDraftEditor.BraceFamilies, now),
                    _ => OtherHss,
                };
                return (Choice(row.VariableType, text), ChoiceCodes.Of(text));
            }

            if (VariableTypes.IsChoice(row.VariableType))
            {
                var text = CantileverChoices.Of(row.VariableType).Select(option => option.Text).First(option => !ChoiceCodes.Same(option, ChoiceCodes.TextOf(now)));
                return (Choice(row.VariableType, text), ChoiceCodes.Of(text));
            }

            if (row.VariableType == VariableType.Boolean)
            {
                var yes = now == VariableTypes.No;
                return (YesNo(yes), yes ? VariableTypes.Yes : VariableTypes.No);
            }

            var value = Measure() switch
            {
                "cantilever.topClearFactor" => 0.5,
                "cantilever.manualHeight" => 180.0,
                "cantilever.firstPunch" => now + 2.0,
                "cantilever.connectionAboveBase" => now + 1.0,
                "cantilever.panelCount" => 2.0,
                "cantilever.punchDiameter" => 0.5,
                "cantilever.connectionPitch" or "cantilever.columnPitch" or "cantilever.bottomPlatePitch" => now + 0.5,
                _ => row.VariableType == VariableType.Number ? now + 1.0 : now + 0.0625,
            };
            return (row.VariableType == VariableType.Number ? G9ContractTestSupport.Registry(LinkedNumberTests.NumberJson(X, "V", value)) : Lengths(value), value);
        }

        private static string Other(IReadOnlyList<StructuralSectionFamily> families, double now)
            => StructuralSectionSearch.Choices(Catalog).Where(section => families.Contains(section.Family))
                .Select(section => section.Id.Value).First(id => !ChoiceCodes.Same(id, ChoiceCodes.TextOf(now)));

        // La placa de extremo con retén, en el orden en que existen sus campos.
        private static string Stop(CantileverDraftEditor draft)
            => draft.WriteArm(null, CantileverArmField.EndPlate, nameof(CantileverArmEndPlateMode.Cap))
               ?? draft.WriteArm(null, CantileverArmField.EndPlateThickness, "0.25")
               ?? draft.WriteArm(null, CantileverArmField.EndPlate, nameof(CantileverArmEndPlateMode.Stop))
               ?? draft.WriteArm(null, CantileverArmField.ExtraStopHeight, "2");

        private static string Try(CantileverDraftEditor draft, PropertyId element, CantileverLinkedProperty row)
        {
            // Lo que tiene que haber para que el campo exista o para que la línea se resuelva con él.
            var field = row.Of.Arm;
            if (field is CantileverArmField.ExtraStopHeight or CantileverArmField.EndPlateThickness or CantileverArmField.EndPlate && Stop(draft) is { } stop) return "preparar: " + stop;
            if (field == CantileverArmField.Arrangement && draft.WriteArm(null, CantileverArmField.Section, ArmChannel) is { } channel) return "preparar: " + channel;
            if (row.PropertyId.Equals(CantileverLinkedProperties.BraceKind))
            {
                foreach (var (line, text) in new[]
                         {
                             (CantileverLineField.BraceKind, nameof(CantileverBraceBodyKind.StructuralSection)),
                             (CantileverLineField.BraceSection, Other(CantileverDraftEditor.BraceFamilies, 0.0)),
                             (CantileverLineField.BraceKind, nameof(CantileverBraceBodyKind.ColdRolledRound)),
                         })
                    if (draft.Write(line, text) is { } brace) return "preparar: " + brace;
            }

            if (row.PropertyId.Equals(CantileverLinkedProperties.BaseFollows) is false && row.PropertyId.Equals(CantileverLinkedProperties.BaseSection)
                && draft.Write(CantileverLineField.BaseSection, "AISC-W-W10X33") is { } own) return "preparar: " + own;
            if (row.PropertyId.Equals(CantileverLinkedProperties.BraceSection) && draft.Write(CantileverLineField.BraceKind, nameof(CantileverBraceBodyKind.StructuralSection)) is { } kind)
                return "preparar: " + kind;

            if (draft.ValueOf(element) is not double now) return "el rack no lo tiene";
            if (row.EmptyIsAutomatic) now = row.PropertyId.Equals(CantileverLinkedProperties.PanelCount) ? 1.0 : 200.0; // vacío no lo da ninguna variable
            if (TryLink(draft, X, now, element) is { } refused) return "vincular: " + refused;
            if (!draft.IsLinked(element)) return "perdió el vínculo";
            if (draft.ValueOf(element) != now) return "cambió al recomponer: " + draft.ValueOf(element);
            if (NumberOf(RoundTrip(draft.Design), element) != now) return "el documento dice " + NumberOf(RoundTrip(draft.Design), element);

            var (register, given) = Giving(row, now);
            var resolution = Resolve(RoundTrip(draft.Design), register);
            if (!resolution.IsSuccess) return "resolver: " + resolution.Error;
            if (!resolution.Changed) return "no cambió";
            if (NumberOf(resolution.Design, element) is var put && put != given) return "quedó en " + put + " y no en " + given;
            if (!resolution.Design.ValueLinks.ContainsKey(element.Value)) return "el diseño nuevo no tiene el vínculo";
            if (NumberOf(draft.Design, element) != now) return "tocó el diseño guardado";

            var again = Resolve(RoundTrip(resolution.Design), register);
            if (!again.IsSuccess || again.Changed) return "al volver a leer: " + (again.Error ?? "cambia otra vez");

            var opened = new CantileverDraftEditor(Catalog);
            opened.Load(again.Design, "D", again.Variables);
            if (opened.VariableOf(element) != "V") return "no sabe cómo se llama su variable";
            var other = row.PropertyId.Equals(CantileverLinkedProperties.Spacing) ? CantileverLineField.BaseLength : CantileverLineField.Spacing;
            if (opened.Write(other, "97") is { } edit) return "editar otro campo: " + edit;
            if (!opened.IsDirty) return "editar otro campo no ensució";
            return opened.ValueOf(element) == given && opened.Design.ValueLinks.ContainsKey(element.Value) ? null : "al editar otro campo quedó en " + opened.ValueOf(element);
        }

        [Theory]
        [InlineData(false)]
        [InlineData(true)]
        public void EveryFieldOfTheCatalogueTakesWhatItsVariableGives(bool doubleFace)
        {
            var failures = new List<string>();
            foreach (var row in CantileverLinkedProperties.Catalogue)
            {
                var place = row.ElementKind == null ? (SelectivePlace?)null : SelectivePlace.ArmCell(1, 1, 0);
                var element = place?.Of(row.PropertyId) ?? row.PropertyId;
                Assert.True(CantileverLinkedProperties.TryGet(element, out var at));
                if (Try(Draft(doubleFace), element, at) is { } failure) failures.Add(element + ": " + failure);
            }

            Assert.True(failures.Count == 0, string.Join(Environment.NewLine, failures));
        }

        [Fact]
        public void TheFactorOfTheTopClearKeepsItsThirdAndRefusesLess()
        {
            var draft = Draft();
            var element = CantileverLinkedProperties.TopClearFactor;
            Link(draft, X, 0.3333, element);
            Assert.Equal(CantileverStationDefaults.TopClearFactor, draft.Design.StationTopology.TopClearFactor); // el tercio exacto, como a mano
            Assert.False(Resolve(RoundTrip(draft.Design), G9ContractTestSupport.Registry(LinkedNumberTests.NumberJson(X, "V", 0.3333))).Changed);
            var less = Resolve(draft.Design, G9ContractTestSupport.Registry(LinkedNumberTests.NumberJson(X, "V", 0.25)));
            Assert.False(less.IsSuccess);
            Assert.Contains("1/3", less.Error);
        }

        // ------------------------------------------------------------------ los brazos que siguen al brazo por omisión

        [Fact]
        public void AnArmWithItsOwnVariableKeepsItWhenTheDefaultArmChanges()
        {
            var draft = Draft();
            var cell = CellArm(CantileverArmField.CutLength);
            Link(draft, X, 30.0, cell);
            Assert.Equal(30.0, draft.ValueOf(cell));

            // A mano y por otra variable.
            Assert.Null(draft.WriteArm(null, CantileverArmField.CutLength, "40"));
            Assert.Equal((30.0, 40.0), (draft.ValueOf(cell), draft.ValueOf(CellArm(CantileverArmField.CutLength, 1, 1))));
            Link(draft, N, 44.0, DefaultArm(CantileverArmField.CutLength));
            Assert.Equal((30.0, 44.0), (draft.ValueOf(cell), draft.ValueOf(CellArm(CantileverArmField.CutLength, 1, 1))));

            // El mismo número que el brazo por omisión: su brazo no se guarda aparte y el vínculo sigue.
            var both = G9ContractTestSupport.Registry(G9ContractTestSupport.Literal(X, "V", 50.0), G9ContractTestSupport.Literal(N, "W", 50.0));
            var same = Resolve(RoundTrip(draft.Design), both);
            Assert.True(same.IsSuccess, same.Error);
            Assert.Equal(2, same.Design.ValueLinks.Count);
            Assert.Equal((50.0, 50.0), (NumberOf(same.Design, cell), NumberOf(same.Design, DefaultArm(CantileverArmField.CutLength))));
            Assert.False(Resolve(RoundTrip(same.Design), both).Changed);
            var apart = Resolve(RoundTrip(same.Design), G9ContractTestSupport.Registry(G9ContractTestSupport.Literal(X, "V", 20.0), G9ContractTestSupport.Literal(N, "W", 50.0)));
            Assert.Equal((20.0, 50.0), (NumberOf(apart.Design, cell), NumberOf(apart.Design, DefaultArm(CantileverArmField.CutLength))));
        }

        [Fact]
        public void TheSectionOfAnArmProposesItsPunchesAndTheOnesOfAVariableStay()
        {
            var draft = Draft();
            var punches = DefaultArm(CantileverArmField.VerticalPunches);
            Assert.Null(draft.WriteArm(null, CantileverArmField.Section, ArmChannel));
            var proposed = draft.ValueOf(punches);
            Assert.Null(draft.WriteArm(null, CantileverArmField.Section, ArmHss));
            Assert.NotEqual(proposed, draft.ValueOf(punches)); // sin vínculo, la sección los propone

            Link(draft, N, 6.0, punches);
            Assert.Null(draft.WriteArm(null, CantileverArmField.Section, ArmChannel));
            Assert.Equal(6.0, draft.ValueOf(punches));

            // Y por variables, la sección y los troqueles a la vez: los troqueles son los de su variable.
            Link(draft, X, ChoiceCodes.Of(ArmChannel), DefaultArm(CantileverArmField.Section));
            var read = Resolve(RoundTrip(draft.Design), G9ContractTestSupport.Registry(
                LinkedChoiceTests.ChoiceJson(X, "V", VariableType.ChoiceProfile, ArmHss), LinkedNumberTests.NumberJson(N, "N", 5.0)));
            Assert.True(read.IsSuccess, read.Error);
            Assert.Equal((ArmHss, 5), (read.Design.DefaultArmTemplate.Body.SectionId, read.Design.DefaultArmTemplate.MountingPlate.VerticalPunchCount));
        }

        [Fact]
        public void AFieldOfAVariableIsNotWrittenByHandNorRestored()
        {
            var draft = Draft();
            var cell = CellArm(CantileverArmField.CutLength);
            Link(draft, X, 30.0, cell);
            var before = draft.DesignJson;
            var at = new[] { new CantileverLineCell(1, 1, CantileverArmSide.PositiveY) };
            Assert.NotNull(draft.WriteArm(at, CantileverArmField.CutLength, "20"));
            Assert.NotNull(draft.RestoreCells(at));
            Assert.Equal(before, draft.DesignJson);
            Assert.True(draft.IsLinked(cell));

            Assert.Null(draft.Change(() => draft.Unlink(new[] { cell })));
            Assert.Equal(30.0, draft.ValueOf(cell)); // se queda con su número
            Assert.Null(draft.RestoreCells(at));
            Assert.Equal(36.0, draft.ValueOf(cell));
        }

        [Fact]
        public void WhatGoesWithAStationALevelOrAFaceGoesWithItsLinks()
        {
            var draft = Draft(doubleFace: true);
            var last = CellArm(CantileverArmField.CutLength, 3, 3, 1);
            var first = CellArm(CantileverArmField.CutLength, 1, 1);
            Link(draft, X, 30.0, last, first);
            Assert.Null(draft.Write(CantileverLineField.FaceMode, nameof(CantileverStationFaceMode.Single)));
            Assert.False(draft.IsLinked(last));
            Assert.True(draft.IsLinked(first));
            Assert.Equal(new[] { first.Value }, draft.Design.ValueLinks.Keys);

            // Por variables: menos estaciones se llevan el vínculo de la última, y vuelve a crecer sin él.
            var grown = Draft();
            Link(grown, N, 3.0, CantileverLinkedProperties.Stations);
            Link(grown, X, 30.0, CellArm(CantileverArmField.CutLength, 3, 1));
            var register = G9ContractTestSupport.Registry(G9ContractTestSupport.Literal(X, "V", 30.0), LinkedNumberTests.NumberJson(N, "N", 2.0));
            var read = Resolve(RoundTrip(grown.Design), register);
            Assert.True(read.IsSuccess, read.Error);
            Assert.Equal((2, 1), (read.Design.StationCount, read.Design.ValueLinks.Count));
            Assert.Contains("pasa de 3 estaciones a 2 estaciones", LinkedRackDesign.Of(grown.Design).StructureNotice(LinkedRackDesign.Of(read.Design)));
        }

        [Fact]
        public void DiscardAndWriteKeepTheLinksTheyShould()
        {
            var draft = Draft();
            draft.MarkWritten(draft.DesignJson);
            Link(draft, X, 120.0, CantileverLinkedProperties.Spacing);
            Assert.True(draft.IsDirty);
            draft.Discard();
            Assert.False(draft.IsLinked(CantileverLinkedProperties.Spacing));
            Assert.Empty(draft.Design.ValueLinks);

            Link(draft, X, 120.0, CantileverLinkedProperties.Spacing);
            draft.MarkWritten(draft.DesignJson);
            Assert.False(draft.IsDirty);
            Assert.Null(draft.Write(CantileverLineField.BaseLength, "50"));
            draft.Discard();
            Assert.True(draft.IsLinked(CantileverLinkedProperties.Spacing));
            Assert.Equal("V", draft.VariableOf(CantileverLinkedProperties.Spacing));
        }

        // ------------------------------------------------------------------ lo que el resto de la línea pide de un valor

        [Fact]
        public void AProfileThatDoesNotGoInItsPieceIsRefused()
        {
            var draft = Draft();
            var column = CantileverLinkedProperties.ColumnSection;
            Link(draft, X, ChoiceCodes.Of(ColumnW), column);
            var wrong = Resolve(draft.Design, Choice(VariableType.ChoiceProfile, ArmHss));
            Assert.False(wrong.IsSuccess);
            Assert.Contains("La columna admite", wrong.Error);
            var unknown = Resolve(draft.Design, Choice(VariableType.ChoiceProfile, "NO-EXISTE"));
            Assert.False(unknown.IsSuccess);

            // Un canal doble pide una C, se ponga la sección o el arreglo.
            var channel = Draft();
            Link(channel, X, ChoiceCodes.Of(nameof(CantileverArmBodyArrangement.Single)), DefaultArm(CantileverArmField.Arrangement));
            var twin = CantileverChoices.Bodies.Select(option => option.Text).First(text => text != nameof(CantileverArmBodyArrangement.Single));
            var refused = Resolve(channel.Design, Choice(VariableType.ChoiceArmBody, twin));
            Assert.False(refused.IsSuccess);
            Assert.Contains("sección de canal (C)", refused.Error);
        }

        [Fact]
        public void TheBaseFollowsTheColumnOfItsVariable()
        {
            var draft = Draft();
            Assert.True(draft.Design.StationTopology.ColumnBaseTemplate.BaseFollowsColumn);
            Link(draft, X, ChoiceCodes.Of(ColumnW), CantileverLinkedProperties.ColumnSection);
            var read = Resolve(RoundTrip(draft.Design), Choice(VariableType.ChoiceProfile, OtherW));
            Assert.True(read.IsSuccess, read.Error);
            var template = read.Design.StationTopology.ColumnBaseTemplate;
            Assert.Equal((OtherW, OtherW, true), (template.ColumnSectionId, template.Base.SectionId, template.BaseFollowsColumn));

            // Con la sección de la base puesta por una variable, la base deja de seguir a la columna, como a mano.
            var own = Draft();
            Link(own, X, ChoiceCodes.Of(OtherW), CantileverLinkedProperties.BaseSection);
            Assert.False(own.Design.StationTopology.ColumnBaseTemplate.BaseFollowsColumn);
            Assert.Null(own.Write(CantileverLineField.ColumnSection, "AISC-W-W10X49"));
            Assert.Equal(OtherW, own.Design.StationTopology.ColumnBaseTemplate.Base.SectionId);
        }

        [Fact]
        public void TheTopOfTheStopExistsOnlyWithItsPlate()
        {
            var draft = Draft();
            var height = DefaultArm(CantileverArmField.ExtraStopHeight);
            Assert.Null(draft.ValueOf(height));
            Assert.Null(Stop(draft));
            Link(draft, X, 3.0, height);
            Assert.Null(draft.WriteArm(null, CantileverArmField.EndPlate, nameof(CantileverArmEndPlateMode.Cap)));
            Assert.False(draft.IsLinked(height));
            Assert.Empty(draft.Design.ValueLinks);
        }

        /// <summary>
        /// El tope lo pone y lo quita una variable: su altura se escribe antes, espera mientras no hay tope y vuelve con él; lo que se dibuja y se
        /// cuenta sin tope es lo de siempre.
        /// </summary>
        [Theory]
        [InlineData(false)]
        [InlineData(true)]
        public void AVariablePutsTheStopAndTakesItAndItsHeightWaits(bool ofCell)
        {
            PropertyId Field(CantileverArmField field) => ofCell ? CellArm(field) : DefaultArm(field);
            CantileverArmEndPlateDesign End(CantileverLineDesign design) => (ofCell ? design.EffectiveArm(1, 1, CantileverArmSide.PositiveY) : design.DefaultArmTemplate).EndPlate;
            string Bom(CantileverLineDesign design) => System.Text.Json.JsonSerializer.Serialize(CantileverLineBomBuilder.Build(Resolved(design)));
            ProjectVariablesDocument Both(string end, double height) => G9ContractTestSupport.Registry(
                LinkedChoiceTests.ChoiceJson(X, "V", VariableType.ChoiceArmEnd, end), G9ContractTestSupport.Literal(N, "W", height));

            var draft = Draft();
            var (plate, stop) = (Field(CantileverArmField.EndPlate), Field(CantileverArmField.ExtraStopHeight));
            Assert.Null(draft.ValueOf(stop));
            Link(draft, X, ChoiceCodes.Of("None"), plate);
            Assert.Equal(0.0, draft.ValueOf(stop)); // con la variable, la altura ya se puede dar
            var without = Bom(draft.Design);
            Link(draft, N, 3.0, stop);
            Assert.Equal(without, Bom(draft.Design));

            var design = RoundTrip(draft.Design);
            foreach (var (mode, height) in new[] { ("None", 3.0), ("Stop", 3.0), ("Cap", 3.0), ("Cap", 4.0), ("Stop", 4.0), ("None", 4.0) })
            {
                var next = Resolve(design, Both(mode, height));
                Assert.True(next.IsSuccess, mode + ": " + next.Error);
                Assert.Equal((mode, height, 2), (End(next.Design).Mode.ToString(), End(next.Design).ExtraStopHeight, next.Design.ValueLinks.Count));
                design = RoundTrip(next.Design);
                Assert.False(Resolve(design, Both(mode, height)).Changed);
                if (mode == "None") Assert.Equal(without, Bom(design));
                else Assert.NotEqual(without, Bom(design));
            }

            // A mano: la placa deja su variable, y la altura que esperaba se va con ella.
            var opened = new CantileverDraftEditor(Catalog);
            opened.Load(design, "D");
            Assert.Null(opened.Change(() => opened.SetSource(new[] { plate }, LinkedPropertyEditState.Literal(ChoiceCodes.Of("Cap")), ChoiceCodes.Of("Cap"))));
            Assert.Equal((null, 0.0, 0), (opened.ValueOf(stop), End(opened.Design).ExtraStopHeight, opened.Design.ValueLinks.Count));
        }

        /// <summary>
        /// La excepcion de una celda hecha a mano sigue ahi aunque la variable deje el brazo por omision igual que ella por un rato: al volver, la
        /// celda es la de antes y se cuenta lo mismo.
        /// </summary>
        [Theory]
        [InlineData("Cap", "Stop")]
        [InlineData("None", "Stop")]
        [InlineData("None", "Cap")]
        public void AnExceptionMadeByHandOutlivesADefaultArmLikeIt(string byHand, string first)
        {
            string Bom(CantileverLineDesign design) => System.Text.Json.JsonSerializer.Serialize(CantileverLineBomBuilder.Build(Resolved(design)));
            ProjectVariablesDocument Both(string end) => G9ContractTestSupport.Registry(
                LinkedChoiceTests.ChoiceJson(X, "V", VariableType.ChoiceArmEnd, end), G9ContractTestSupport.Literal(N, "W", 3.0));

            var draft = Draft();
            Link(draft, X, ChoiceCodes.Of("Cap"), DefaultArm(CantileverArmField.EndPlate));
            Link(draft, N, 3.0, DefaultArm(CantileverArmField.ExtraStopHeight));
            var design = Resolve(RoundTrip(draft.Design), Both(first)).Design;
            var own = new CantileverDraftEditor(Catalog);
            own.Load(design, "D");
            var cell = new CantileverLineCell(1, 1, CantileverArmSide.PositiveY);
            Assert.Null(own.WriteArm(new[] { cell }, CantileverArmField.EndPlate, byHand));
            var start = Bom(own.Design);

            design = RoundTrip(own.Design);
            foreach (var end in new[] { byHand, first, "Stop", byHand, "None", "Cap", first })
            {
                var next = Resolve(design, Both(end));
                Assert.True(next.IsSuccess, end + ": " + next.Error);
                Assert.Equal((end, byHand), (next.Design.DefaultArmTemplate.EndPlate.Mode.ToString(), next.Design.EffectiveArm(1, 1, CantileverArmSide.PositiveY).EndPlate.Mode.ToString()));
                design = RoundTrip(next.Design);
            }

            Assert.Equal(start, Bom(design));
        }

        private static CantileverLineAssembly Resolved(CantileverLineDesign design)
        {
            var draft = new CantileverDraftEditor(Catalog);
            draft.Load(design, "D");
            Assert.True(draft.IsResolved, string.Join(" | ", draft.Missing.Select(missing => missing.Message)));
            return draft.Computation.Line;
        }

        /// <summary>Una celda que solo copió el brazo por omisión sigue siendo él, aunque su altura de tope esté esperando.</summary>
        [Fact]
        public void AnArmLikeTheDefaultOneIsNotAnExceptionBecauseOfAHeightThatWaits()
        {
            var draft = Draft();
            Link(draft, X, ChoiceCodes.Of("Cap"), DefaultArm(CantileverArmField.EndPlate));
            Link(draft, N, 3.0, DefaultArm(CantileverArmField.ExtraStopHeight));
            var cell = new CantileverLineCell(0, 0, CantileverArmSide.PositiveY);
            Assert.Null(draft.WriteArm(new[] { cell }, CantileverArmField.CutLength, "40"));
            Assert.True(draft.Matrix.HasOverride(cell));
            Assert.Null(draft.WriteArm(new[] { cell }, CantileverArmField.CutLength, "36"));
            Assert.False(draft.Matrix.HasOverride(cell));
            Assert.Null(draft.WriteArm(new[] { cell }, CantileverArmField.EndPlate, "None"));
            Assert.Equal(0.0, draft.Matrix.Effective(cell).EndPlate.ExtraStopHeight);
            Assert.True(draft.IsResolved);
        }

        /// <summary>Un tope sin altura no se resuelve, y el motivo dice qué falta, no solo en qué estación.</summary>
        [Fact]
        public void AStopWithoutItsHeightSaysWhatItLacks()
        {
            var draft = Draft();
            Link(draft, X, ChoiceCodes.Of("Cap"), DefaultArm(CantileverArmField.EndPlate));
            var read = Resolve(RoundTrip(draft.Design), Choice(VariableType.ChoiceArmEnd, "Stop"));
            Assert.False(read.IsSuccess);
            Assert.Contains("Altura extra de tope", read.Error);
        }

        [Fact]
        public void AVariableDoesNotLeaveALineThatResolvedWithoutResolving()
        {
            var draft = Draft();
            Link(draft, X, 24.0, CantileverLinkedProperties.Clear);
            Link(draft, N, 200.0, CantileverLinkedProperties.ManualHeight);
            var read = Resolve(RoundTrip(draft.Design), G9ContractTestSupport.Registry(
                G9ContractTestSupport.Literal(X, "V", 400.0), G9ContractTestSupport.Literal(N, "W", 100.0)));
            Assert.False(read.IsSuccess);
            Assert.False(string.IsNullOrWhiteSpace(read.Error));

            // Una línea que todavía no se resuelve sí admite variables: lo que falta se dice como siempre.
            var fresh = CantileverDraftEditor.CreateNew(Catalog);
            Link(fresh, X, 120.0, CantileverLinkedProperties.Spacing);
            Assert.False(fresh.IsResolved);
            Assert.Equal(120.0, fresh.Design.ColumnCentreSpacing);
            Assert.Null(fresh.Write(CantileverLineField.StationCount, "4"));
            Assert.True(fresh.IsLinked(CantileverLinkedProperties.Spacing));
        }

        // ------------------------------------------------------------------ dentro del dibujo

        private static string Json(CantileverLineDesign design) => new RackProjectStore().Serialize(RackProject.ForCantilever(design));

        private static ProjectVariableScanEntry View(string json, string view = RackEmbedDocument.ViewPlanta, string rack = RackA, string name = "Cantilever A", int section = -1)
            => ProjectVariableScanProjection.Project(rack.Substring(0, 4) + "-" + view + section,
                new RackEmbedDocument { Kind = RackEmbedDocument.KindCantilever, Id = rack, Name = name, View = view, Section = section, Design = json }, 1);

        private static List<ProjectVariableScanEntry> Views(CantileverLineDesign design, string rack = RackA, string name = "Cantilever A")
            => new() { View(Json(design), rack: rack, name: name), View(Json(design), RackEmbedDocument.ViewLateral, rack, name, 0) };

        private static ProjectVariablesBatchResult Plan(ProjectVariablesDocument register, IReadOnlyList<ProjectVariableScanEntry> entries, IReadOnlyList<string> repairs,
            params ProjectVariableDraftRow[] rows)
            => ProjectVariablesBatch.Plan(ProjectVariablesReadResult.Readable(register), entries,
                new ProjectVariablesBatchRequest(rows, repairs ?? Array.Empty<string>()), SelectiveLinkedContext.Of(LinkedPropertyContractCases.Catalog));

        private static string Errors(ProjectVariablesBatchResult result) => string.Join(" | ", result.Errors.Select(error => error.Text));

        private static CantileverLineDesign Linked(double value = 96.0)
        {
            var draft = Draft();
            Link(draft, X, value, CantileverLinkedProperties.Spacing);
            return draft.Design;
        }

        [Fact]
        public void ChangingAValueRedrawsEveryViewOfTheRackAndOnlyTheRacksThatReadIt()
        {
            var plain = View(Json(Draft().Design), rack: RackB, name: "Cantilever B");
            Assert.True(plain.HoldsItsLinks);
            Assert.Null(plain.LinkedDesign);

            var entries = Views(Linked());
            entries.Add(plain);
            var result = Plan(Lengths(96.0), entries, null, new ProjectVariableDraftRow(X, false, "V", "120"));
            Assert.True(result.IsSuccess, Errors(result));
            Assert.Equal(new[] { RackA }, result.RedrawnRackIds);
            var rack = Assert.Single(result.Plan.LinkedMutations);
            Assert.Equal(("Cantilever A", 2), (rack.Name, rack.Destinations.Count));
            Assert.Equal((96.0, 120.0), (rack.Before.Cantilever.ColumnCentreSpacing, rack.Output.Cantilever.ColumnCentreSpacing));
            Assert.Equal(rack.Before.Cantilever.ValueLinks, rack.Output.Cantilever.ValueLinks);

            RegistryCommitPreparation Commit(IReadOnlyList<ProjectVariableScanEntry> now, double value = 96.0)
                => RegistryCommit.Prepare(result.Plan, ProjectVariablesReadResult.Readable(Lengths(value)), now, LinkedPropertyContractCases.Catalog);
            Assert.True(Commit(entries).IsReady, Commit(entries).Error);
            var touched = Linked();
            touched.StationCount = 4;
            Assert.True(Commit(Views(touched)).IsBlocked);
            Assert.True(Commit(entries, 97.0).IsBlocked);
        }

        [Fact]
        public void WhatAChangeDoesToTheStructureIsSaidBeforeItIsWritten()
        {
            string Notice(CantileverLineDesign design, ProjectVariablesDocument register, ProjectVariableDraftRow row)
            {
                var read = ProjectVariablesReadResult.Readable(register);
                var plan = VariablesDoorRules.PlanWrite(read, Views(design), null,
                    new VariablesDoorWrite(1, new SessionId(7), VariablesDoorRules.RegistryFingerprint(read),
                        new ProjectVariablesBatchRequest(new[] { row }, Array.Empty<string>()), null, null),
                    SelectiveLinkedContext.Of(LinkedPropertyContractCases.Catalog));
                Assert.True(plan.CanWrite, plan.Reason);
                return Assert.Single(plan.Notices).Text;
            }

            var levels = Draft();
            Link(levels, N, 3.0, CantileverLinkedProperties.Levels);
            Assert.Contains("pasa de 3 niveles a 4 niveles", Notice(levels.Design, Number(N, 3.0), new ProjectVariableDraftRow(N, false, "N", "4")));

            var faces = Draft(doubleFace: true);
            Link(faces, X, VariableTypes.Yes, CantileverLinkedProperties.DoubleFace);
            Assert.Contains("deja de ser de doble cara y pierde los brazos de un lado",
                Notice(faces.Design, YesNo(true), new ProjectVariableDraftRow(X, false, "V", "No", Type: VariableType.Boolean)));
        }

        [Fact]
        public void UnlinkingAllAndRepairingKeepTheNumberOfTheRack()
        {
            var entries = Views(Linked());
            Assert.Contains("Cantilever A", Errors(Plan(Lengths(96.0), entries, null, new ProjectVariableDraftRow(X, false, "V", null, ProjectVariableDraftRemoval.Delete))));
            var result = Plan(Lengths(96.0), entries, null, new ProjectVariableDraftRow(X, false, "V", null, ProjectVariableDraftRemoval.UnlinkAllAndDelete));
            Assert.True(result.IsSuccess, Errors(result));
            var rack = Assert.Single(result.Plan.LinkedMutations);
            Assert.Equal((96.0, 0), (rack.Output.Cantilever.ColumnCentreSpacing, rack.Output.Cantilever.ValueLinks.Count));

            var register = Number(N, 3.0); // «V» no está en el dibujo
            var workspace = ProjectVariablesWorkspace.Build(ProjectVariablesReadResult.Readable(register), entries, SelectiveLinkedContext.Of(LinkedPropertyContractCases.Catalog));
            var broken = Assert.Single(workspace.BrokenBindings);
            Assert.Equal(("Cantilever A", "cantilever.spacing", 96.0), (broken.RackName, broken.PropertyId, broken.StoredLiteral));
            var repaired = Plan(register, entries, new[] { RackA });
            Assert.True(repaired.IsSuccess, Errors(repaired));
            Assert.Empty(Assert.Single(repaired.Plan.LinkedMutations).Output.Cantilever.ValueLinks);
        }

        [Fact]
        public void TheDoorTheBomAndTheClassicEditorKnowTheLinks()
        {
            var design = Linked();
            Assert.Null(RackDoorRules.CantileverWriteRefusal(design, ProjectVariablesReadResult.Readable(Lengths(96.0))));
            Assert.Null(RackDoorRules.CantileverWriteRefusal(Draft().Design, null));
            Assert.Contains("la separación entre centros cambió", RackDoorRules.CantileverWriteRefusal(design, ProjectVariablesReadResult.Readable(Lengths(97.0))));
            Assert.Contains("no existe en este dibujo", RackDoorRules.CantileverWriteRefusal(design, ProjectVariablesReadResult.Absent()));

            // Lo que se exporta a otro programa es lo que sus variables dan ahora (RACKRAMPAQUETE).
            Assert.Null(RackDoorRules.CantileverExportRefusal(design, ProjectVariablesReadResult.Readable(Lengths(96.0))));
            Assert.Null(RackDoorRules.CantileverExportRefusal(Draft().Design, null));
            Assert.EndsWith("Actualiza el rack y vuelve a exportarlo.", RackDoorRules.CantileverExportRefusal(design, ProjectVariablesReadResult.Readable(Lengths(97.0))));
            Assert.EndsWith("No se exportó nada.", RackDoorRules.CantileverExportRefusal(design, ProjectVariablesReadResult.Absent()));

            Assert.True(BomAuthoredAuthority.Resolve(RackA, Views(design)).IsSuccess);
            var divergent = new[] { View(Json(design)), View(Json(Draft().Design), RackEmbedDocument.ViewLateral, section: 0) };
            Assert.Equal(BomAuthorityOutcome.DivergentSiblings, BomAuthoredAuthority.Resolve(RackA, divergent).Outcome);
            var missing = CantileverEffectiveDesign.ResolveDocument(design, null);
            Assert.Equal((false, "cantilever.spacing", X), (missing.IsSuccess, missing.FailedProperty, missing.FailedVariable));

            Assert.Contains("ventana RackCad", DynamicEffectiveDesign.ClassicEditNotice(Json(design)));
            Assert.Null(DynamicEffectiveDesign.ClassicEditNotice(Json(Draft().Design)));
        }

        [Fact]
        public void AVersionThatDoesNotKnowTheLinksDoesNotReadTheRackAndOneWithoutThemIsTheSameAsBefore()
        {
            var linked = Json(Linked());
            Assert.Contains("\"PropertyValues\"", linked);
            Assert.Contains("\"SchemaVersion\": \"4.0\"", linked);
            var plain = Json(Draft().Design);
            Assert.DoesNotContain("PropertyValues", plain);
            Assert.DoesNotContain("ValueLinks", plain);
            Assert.DoesNotContain("\"SchemaVersion\": \"4.0\"", plain);
            Assert.True(View(linked.Replace("\"SchemaVersion\": \"4.0\"", "\"SchemaVersion\": \"5.0\"")).UnreadableLinks);
        }

        // ------------------------------------------------------------------ la biblioteca

        [Fact]
        public void AModelOfTheLibraryTakesTheVariablesOfTheDrawingWhereItOpens()
        {
            var draft = Draft();
            Link(draft, X, 30.0, CellArm(CantileverArmField.CutLength));
            Link(draft, N, 3.0, CantileverLinkedProperties.Stations);
            ProjectVariablesReadResult Register(double n, double x) => ProjectVariablesReadResult.Readable(
                G9ContractTestSupport.Registry(G9ContractTestSupport.Literal(X, "V", x), LinkedNumberTests.NumberJson(N, "N", n)));
            var options = LinkedPropertyOptions.ForCantilever(Register(3.0, 30.0), out var unreadable);
            Assert.Null(unreadable);
            Assert.Equal(CantileverLinkedProperties.Catalogue.Count, options.Count);
            var capture = LinkedTemplateFormulas.Capture(draft, element => options[SelectivePlace.BaseOf(element)]);
            Assert.Equal(2, capture.Formulas.Count);

            var path = Path.Combine(Path.GetTempPath(), "rackcad-l20-" + Guid.NewGuid().ToString("N") + ".rackcad.json");
            try
            {
                var store = new RackProjectStore();
                store.Save(RackProject.ForCantilever(draft.Design).WithTemplateFormulas(capture.Formulas), path);
                Assert.DoesNotContain("PropertyValues", File.ReadAllText(path));
                var project = store.Load(path);
                Assert.Empty(project.CantileverLineDesign.ValueLinks);
                Assert.Equal(capture.Formulas, project.TemplateFormulas);

                var plan = CantileverTemplateFormulas.Plan(project.CantileverLineDesign, project.TemplateFormulas, Register(4.0, 32.0), Catalog);
                Assert.Null(plan.Notice);
                Assert.Equal((4, 2), (plan.Read.Design.StationCount, plan.Read.Design.ValueLinks.Count));
                Assert.Equal(32.0, NumberOf(plan.Read.Design, CellArm(CantileverArmField.CutLength)));
                Assert.Equal(3, project.CantileverLineDesign.StationCount);

                var none = CantileverTemplateFormulas.Plan(project.CantileverLineDesign, project.TemplateFormulas, ProjectVariablesReadResult.Absent(), Catalog);
                Assert.Null(none.Read);
                Assert.NotNull(none.Notice);
                Assert.Null(CantileverTemplateFormulas.Plan(project.CantileverLineDesign, null, Register(3.0, 30.0), Catalog));
            }
            finally
            {
                File.Delete(path);
            }
        }

        /// <summary>
        /// La altura que espera al tope va a la biblioteca con las formulas, y no en el brazo: el archivo, que se abre sin vinculos, no tiene un brazo
        /// sin tope con altura de tope. Al abrirlo, la altura vuelve a esperar, sea un numero o una variable.
        /// </summary>
        [Theory]
        [InlineData(false, false)]
        [InlineData(false, true)]
        [InlineData(true, false)]
        [InlineData(true, true)]
        public void TheHeightThatWaitsForItsStopGoesToTheLibrary(bool ofCell, bool heightLinked)
        {
            PropertyId Field(CantileverArmField field) => ofCell ? CellArm(field) : DefaultArm(field);
            CantileverArmEndPlateDesign End(CantileverLineDesign design) => (ofCell ? design.EffectiveArm(1, 1, CantileverArmSide.PositiveY) : design.DefaultArmTemplate).EndPlate;
            ProjectVariablesReadResult Register(string end, double height) => ProjectVariablesReadResult.Readable(G9ContractTestSupport.Registry(
                LinkedChoiceTests.ChoiceJson(X, "V", VariableType.ChoiceArmEnd, end), G9ContractTestSupport.Literal(N, "W", height)));

            var draft = Draft();
            var (plate, stop) = (Field(CantileverArmField.EndPlate), Field(CantileverArmField.ExtraStopHeight));
            Link(draft, X, ChoiceCodes.Of("Cap"), plate);
            if (heightLinked) Link(draft, N, 3.25, stop);
            else Assert.Null(draft.Change(() => draft.SetSource(new[] { stop }, LinkedPropertyEditState.Literal(3.25), 3.25)));
            Assert.Equal(("Cap", 3.25), (End(draft.Design).Mode.ToString(), End(draft.Design).ExtraStopHeight));

            var options = LinkedPropertyOptions.ForCantilever(Register("Cap", 3.25), out var unreadable);
            Assert.Null(unreadable);
            var capture = LinkedTemplateFormulas.Capture(draft, element => options[SelectivePlace.BaseOf(element)]);
            Assert.Equal(heightLinked ? 2 : 1, capture.Formulas.Count);
            var path = Path.Combine(Path.GetTempPath(), "rackcad-l20-" + Guid.NewGuid().ToString("N") + ".rackcad.json");
            try
            {
                var store = new RackProjectStore();
                store.Save(RackProject.ForCantilever(draft.Design).WithTemplateFormulas(capture.Formulas), path);
                Assert.Equal(3.25, End(draft.Design).ExtraStopHeight); // guardar no cambia lo que esta abierto
                var project = store.Load(path);
                Assert.Equal(("Cap", 0.0), (End(project.CantileverLineDesign).Mode.ToString(), End(project.CantileverLineDesign).ExtraStopHeight));
                Assert.Equal(2, project.TemplateFormulas.Count);
                if (!heightLinked) Assert.Equal("=3.25", project.TemplateFormulas[stop.Value]);

                foreach (var end in new[] { "Cap", "Stop", "None" })
                {
                    var plan = CantileverTemplateFormulas.Plan(project.CantileverLineDesign, project.TemplateFormulas, Register(end, 4.5), Catalog);
                    Assert.True(plan.Read != null, end + ": " + plan.Notice);
                    Assert.Null(plan.Notice);
                    Assert.Equal((end, heightLinked ? 4.5 : 3.25, heightLinked ? 2 : 1),
                        (End(plan.Read.Design).Mode.ToString(), End(plan.Read.Design).ExtraStopHeight, plan.Read.Design.ValueLinks.Count));
                }

                // Sin esa variable en el dibujo, se abre con sus numeros: un brazo sin tope, y sin altura de tope.
                var other = CantileverTemplateFormulas.Plan(project.CantileverLineDesign, project.TemplateFormulas,
                    ProjectVariablesReadResult.Readable(G9ContractTestSupport.Registry(G9ContractTestSupport.Literal(N, "W", 4.5))), Catalog);
                Assert.Null(other.Read);
                Assert.Contains("no existe en este dibujo", other.Notice);
                Assert.True(new[] { project.CantileverLineDesign }.All(design => Resolved(design) != null));
            }
            finally
            {
                File.Delete(path);
            }
        }
    }
}
