using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Text.Json;
using RackCad.Application.Catalogs;
using RackCad.Application.Persistence;
using RackCad.Application.ProjectVariables;
using RackCad.Application.Systems.Dynamic;
using RackCad.Application.Systems.PushBack;
using RackCad.Application.Systems.PushBack.Draft;
using RackCad.Application.Systems.Selective;
using RackCad.Application.VentanaRackCad;
using RackCad.Domain.RackFrames;
using RackCad.Domain.Systems.Dynamic;
using RackCad.Domain.Systems.PushBack;
using RackCad.Domain.Systems.Selective;
using Xunit;
using static RackCad.Tests.PostPeralteCommitFixture;

namespace RackCad.Tests
{
    /// <summary>
    /// I-74 Lote 17 (ADR-0064): un Push Back gobernado por variables. El catálogo, el documento que guarda los vínculos, el resolvedor y el
    /// borrador de la ventana, en un rack de un sentido y en uno de dos, con un vínculo por cada lado.
    /// </summary>
    public class PushBackLinkedPropertyTests
    {
        private const string N = Y;

        private static RackCatalog Catalog => LinkedPropertyContractCases.Catalog;

        /// <summary>El de las pruebas del Dinámico con un larguero IN/OUT más: con el del producto esa lista tiene una sola opción.</summary>
        private static RackCatalog WiderCatalog { get; } = Wider();

        private static RackCatalog Wider()
        {
            const string beam = DynamicRackDefaults.InOutBeamCatalogId;
            var shared = DynamicLinkedPropertyTests.WiderCatalog;
            var catalog = (RackCatalog)typeof(object).GetMethod("MemberwiseClone", BindingFlags.Instance | BindingFlags.NonPublic)!.Invoke(shared, null)!; // a copy: the tests share it
            static T Copy<T>(T entry) => JsonSerializer.Deserialize<T>(JsonSerializer.Serialize(entry))!;
            BeamProfileCatalogEntry Second(BeamProfileCatalogEntry entry) { var copy = Copy(entry); copy.Id = beam + "_B"; copy.DisplayName = "IN/OUT B"; return copy; }
            ConnectionLayoutEntry Layout(ConnectionLayoutEntry entry) { var copy = Copy(entry); copy.PieceId = beam + "_B"; return copy; }
            BlockCatalogEntry Block(BlockCatalogEntry entry) { var copy = Copy(entry); copy.PieceId = beam + "_B"; return copy; }
            catalog.BeamProfiles = shared.BeamProfiles.Concat(shared.BeamProfiles.Where(entry => entry.Id == beam).Select(Second)).ToList();
            catalog.ConnectionLayout = shared.ConnectionLayout.Concat(shared.ConnectionLayout.Where(entry => entry.PieceId == beam).Select(Layout)).ToList();
            catalog.Blocks = shared.Blocks.Concat(shared.Blocks.Where(entry => entry.PieceId == beam).Select(Block)).ToList();
            return catalog;
        }

        private static ProjectVariablesDocument Register(double n = 3.0, double x = 5.0) => DynamicLinkedPropertyTests.Register(n, x);

        /// <summary>El estado de cada rack de partida antes de recomponerlo, armado una vez: los recorridos del catálogo piden el mismo cientos de veces.</summary>
        private static readonly ConcurrentDictionary<(bool TwoWay, int Fronts, int Levels, RackCatalog Catalog), Lazy<PushBackEditableState>> Starts = new();

        /// <summary>
        /// Un rack nuevo con los frentes y los niveles que se pidan y con una pieza de cada familia de seguridad; con lado B, los dos lados iguales.
        /// Es una copia del que se armó la primera vez (<see cref="ACopyOfTheStartIsTheRackBuiltFromScratch"/>), y nada de lo que se le haga llega a otro.
        /// </summary>
        internal static PushBackDraftEditor Draft(bool twoWay = false, int fronts = 2, int levels = 3, RackCatalog catalog = null)
        {
            var start = Starts.GetOrAdd((twoWay, fronts, levels, catalog ?? Catalog),
                key => new Lazy<PushBackEditableState>(() => Start(key.TwoWay, key.Fronts, key.Levels, key.Catalog).Capture()));
            var draft = new PushBackDraftEditor(catalog ?? Catalog);
            draft.Restore(PushBackEditableStateComparer.Copy(start.Value));
            Assert.True(draft.Recompose(), draft.LastError);
            return draft;
        }

        private static PushBackDraftEditor Start(bool twoWay, int fronts, int levels, RackCatalog catalog)
        {
            var draft = PushBackDraftEditor.CreateNew(catalog);
            draft.SetSlotCount(fronts);
            draft.SetLevels(Enumerable.Range(0, fronts), levels);
            foreach (var type in new[] { SelectiveSafetyDefaults.LateralType, SelectiveSafetyDefaults.DesviadorType })
            {
                if (PushBackSafetyEdit.Of(draft.State.SafetySelections, draft.Catalog, type) == null)
                    PushBackSafetyEdit.SetVariant(draft.State.SafetySelections, draft.Catalog, type, PushBackSafetyEdit.Variants(draft.Catalog, type)[0].Id, fronts + 1, draft.LinkedDesviadorLevels());
            }

            if (twoWay) draft.PutTwoWay(true);
            return draft;
        }

        [Theory]
        [InlineData(false, 2, 3)]
        [InlineData(true, 2, 3)]
        [InlineData(false, 1, 1)]
        [InlineData(true, 1, 1)]
        public void ACopyOfTheStartIsTheRackBuiltFromScratch(bool twoWay, int fronts, int levels)
        {
            var built = Start(twoWay, fronts, levels, WiderCatalog);
            Assert.True(built.Recompose(), built.LastError);
            var copy = Draft(twoWay, fronts, levels, WiderCatalog);
            Assert.True(PushBackEditableStateComparer.Instance.Equals(built.State, copy.State));
            Assert.Equal(built.DesignJson(), copy.DesignJson());
            Assert.All(PushBackLinkedProperties.Catalogue.SelectMany(row => PlacesOf(row, twoWay).Select(at => at.HasValue ? at.Value.Of(row.PropertyId) : row.PropertyId)),
                element => Assert.Equal(built.ValueOf(element), copy.ValueOf(element)));

            // What is done to one copy does not reach the next one.
            copy.State.PalletTolerance += 1.0;
            foreach (var side in copy.Sides()) copy.Side(side).Structure.Fronts[0].PalletsDeep += 1;
            Assert.True(copy.Recompose(), copy.LastError);
            Assert.NotEqual(built.DesignJson(), copy.DesignJson());
            Assert.Equal(built.DesignJson(), Draft(twoWay, fronts, levels, WiderCatalog).DesignJson());
        }

        private static LinkedPropertyEditState To(string variable)
        {
            Assert.True(VariableId.TryParse(variable, out var id));
            return LinkedPropertyEditState.Reference(1.0, id);
        }

        internal static void Link(PushBackDraftEditor draft, string variable, double value, params string[] tokens)
        {
            draft.SetSource(tokens.Select(PropertyId.Parse).ToList(), To(variable), value, "V");
            Assert.True(draft.Recompose(), string.Join(", ", tokens) + ": " + draft.LastError);
            Assert.All(tokens, token => Assert.True(draft.IsLinked(PropertyId.Parse(token)), token));
        }

        private static EffectiveDesignResult<PushBackDesign> Resolve(PushBackDesign design, ProjectVariablesDocument register, RackCatalog catalog = null)
            => PushBackEffectiveDesign.Resolve(design, ProjectVariablesReadResult.Readable(register), catalog ?? Catalog);

        private static RackProject RoundTrip(PushBackDesign design, RackProject source = null)
        {
            var store = new RackProjectStore();
            var project = RackProject.ForPushBack(design);
            project.SourceDocument = source?.SourceDocument;
            return store.Deserialize(store.Serialize(project));
        }

        private static double NumberOf(PushBackDesign design, string token, RackCatalog catalog = null)
        {
            Assert.True(PushBackLinkedProperties.TryGet(PropertyId.Parse(token), out var row), token);
            return LinkedRackDesign.Of(design).NumberOf(row, catalog ?? Catalog);
        }

        private static string[] LinksOf(PushBackDesign design) => design.ValueLinks.Keys.OrderBy(key => key, StringComparer.Ordinal).ToArray();

        // ------------------------------------------------------------------ el catálogo

        [Fact]
        public void TheCatalogueHasEveryFieldOfTheWindow()
        {
            var types = PushBackLinkedProperties.Catalogue.ToDictionary(row => row.PropertyId.Value, row => (row.VariableType, row.Domain, row.ElementKind));
            Assert.Equal(new Dictionary<string, (VariableType, LinkedPropertyDomain, SelectivePlaceKind?)>
            {
                ["pushback.twoWay"] = (VariableType.Boolean, LinkedPropertyDomain.YesNo, null),
                ["pushback.fronts"] = (VariableType.Number, LinkedPropertyDomain.WholeAtLeast1, null),
                ["pushback.front.blank"] = (VariableType.Boolean, LinkedPropertyDomain.YesNo, SelectivePlaceKind.SideFront),
                ["pushback.front.lanes"] = (VariableType.Number, LinkedPropertyDomain.WholeAtLeast1, SelectivePlaceKind.SideFront),
                ["pushback.front.levels"] = (VariableType.Number, LinkedPropertyDomain.WholeAtLeast1, SelectivePlaceKind.SideFront),
                ["pushback.front.palletsDeep"] = (VariableType.Number, LinkedPropertyDomain.WholeAtLeast2, SelectivePlaceKind.SideFront),
                ["pushback.palletDepth"] = (VariableType.Length, LinkedPropertyDomain.Positive, null),
                ["pushback.cell.palletFront"] = (VariableType.Length, LinkedPropertyDomain.Positive, SelectivePlaceKind.SideCell),
                ["pushback.cell.palletHeight"] = (VariableType.Length, LinkedPropertyDomain.Positive, SelectivePlaceKind.SideCell),
                ["pushback.cell.palletWeight"] = (VariableType.Number, LinkedPropertyDomain.NonNegativeNumber, SelectivePlaceKind.SideCell),
                ["pushback.front.firstLevel"] = (VariableType.Length, LinkedPropertyDomain.NonNegative, SelectivePlaceKind.SideFront),
                ["pushback.cell.clear"] = (VariableType.Length, LinkedPropertyDomain.NonNegative, SelectivePlaceKind.SideCell),
                ["pushback.tolerance"] = (VariableType.Length, LinkedPropertyDomain.Positive, null),
                ["pushback.gap"] = (VariableType.Length, LinkedPropertyDomain.NonNegative, null),
                ["pushback.centralSeparator"] = (VariableType.Boolean, LinkedPropertyDomain.YesNo, null),
                ["pushback.headerType"] = (VariableType.ChoiceHeaderType, LinkedPropertyDomain.Choice, null), // I-74 Lote 18
                ["pushback.post"] = (VariableType.ChoicePost, LinkedPropertyDomain.Choice, null),
                ["pushback.postPeralte"] = (VariableType.Length, LinkedPropertyDomain.NonNegative, null),
                ["pushback.textScale"] = (VariableType.Number, LinkedPropertyDomain.PositiveNumber, null),
                ["pushback.numberFronts"] = (VariableType.Boolean, LinkedPropertyDomain.YesNo, null),
                ["pushback.numberLevels"] = (VariableType.Boolean, LinkedPropertyDomain.YesNo, null),
                ["pushback.drawRackName"] = (VariableType.Boolean, LinkedPropertyDomain.YesNo, null),
                ["pushback.dimensions"] = (VariableType.ChoiceDimensions, LinkedPropertyDomain.Choice, null),
                ["pushback.dimensionsFrontal"] = (VariableType.Boolean, LinkedPropertyDomain.YesNo, null),
                ["pushback.dimensionsLateral"] = (VariableType.Boolean, LinkedPropertyDomain.YesNo, null),
                ["pushback.dimensionsPlanta"] = (VariableType.Boolean, LinkedPropertyDomain.YesNo, null),
                ["pushback.manualHeight"] = (VariableType.Length, LinkedPropertyDomain.Positive, null),
                ["pushback.derivedHeight"] = (VariableType.Length, LinkedPropertyDomain.Positive, null),
                ["pushback.reinforced"] = (VariableType.Boolean, LinkedPropertyDomain.YesNo, null),
                ["pushback.reinforcement"] = (VariableType.Length, LinkedPropertyDomain.Positive, null),
                ["pushback.separatorCount"] = (VariableType.Number, LinkedPropertyDomain.WholeAtLeast1, null),
                ["pushback.separatorSpacing"] = (VariableType.Length, LinkedPropertyDomain.Positive, null),
                ["pushback.side.structure"] = (VariableType.Number, LinkedPropertyDomain.WholeAtLeast2, SelectivePlaceKind.Side),
                ["pushback.side.topeVariante"] = (VariableType.ChoiceTopeVariant, LinkedPropertyDomain.Choice, SelectivePlaceKind.Side),
                ["pushback.side.topeSaque"] = (VariableType.Length, LinkedPropertyDomain.Positive, SelectivePlaceKind.Side),
                ["pushback.front.depthStart"] = (VariableType.Number, LinkedPropertyDomain.WholeAtLeast1, SelectivePlaceKind.SideFront),
                ["pushback.rackCell.beds"] = (VariableType.ChoiceBeds, LinkedPropertyDomain.Choice, SelectivePlaceKind.DynamicCell),
                ["pushback.rackCell.runFondo"] = (VariableType.Number, LinkedPropertyDomain.WholeAtLeast2, SelectivePlaceKind.DynamicCell),
                ["pushback.cell.fondo"] = (VariableType.Number, LinkedPropertyDomain.WholeAtLeast2, SelectivePlaceKind.SideCell),
                ["pushback.cell.drawPallet"] = (VariableType.Boolean, LinkedPropertyDomain.YesNo, SelectivePlaceKind.SideCell),
                ["pushback.cell.tope"] = (VariableType.Boolean, LinkedPropertyDomain.YesNo, SelectivePlaceKind.SideCell),
                ["pushback.cell.inOutBeam"] = (VariableType.ChoiceBeam, LinkedPropertyDomain.Choice, SelectivePlaceKind.SideCell),
                ["pushback.cell.inOutPeralte"] = (VariableType.Length, LinkedPropertyDomain.Positive, SelectivePlaceKind.SideCell),
                ["pushback.cell.intermediateBeam"] = (VariableType.ChoiceBeam, LinkedPropertyDomain.Choice, SelectivePlaceKind.SideCell),
                ["pushback.cell.intermediatePeralte"] = (VariableType.Length, LinkedPropertyDomain.Positive, SelectivePlaceKind.SideCell),
                ["pushback.cell.rearPeralte"] = (VariableType.Length, LinkedPropertyDomain.Positive, SelectivePlaceKind.SideCell),
                ["pushback.cell.beamLength"] = (VariableType.Length, LinkedPropertyDomain.Positive, SelectivePlaceKind.SideCell),
                ["pushback.side.botaVariante"] = (VariableType.ChoiceBotaVariant, LinkedPropertyDomain.Choice, SelectivePlaceKind.Side),
                ["pushback.side.botaLado"] = (VariableType.ChoiceSide, LinkedPropertyDomain.Choice, SelectivePlaceKind.Side),
                ["pushback.sidePost.botaLado"] = (VariableType.ChoiceSide, LinkedPropertyDomain.Choice, SelectivePlaceKind.SidePost),
                ["pushback.sidePost.defensa"] = (VariableType.Length, LinkedPropertyDomain.NonNegative, SelectivePlaceKind.SidePost),
                ["pushback.safetyPost.defensaPosterior"] = (VariableType.Length, LinkedPropertyDomain.NonNegative, SelectivePlaceKind.Post),
                ["pushback.safety.lateralVariante"] = (VariableType.ChoiceLateralVariant, LinkedPropertyDomain.Choice, null),
                ["pushback.safetyPost.lateralLado"] = (VariableType.ChoiceSide, LinkedPropertyDomain.Choice, SelectivePlaceKind.Post),
                ["pushback.safety.desviadorVariante"] = (VariableType.ChoiceDesviadorVariant, LinkedPropertyDomain.Choice, null),
                ["pushback.safety.desviadorLongitud"] = (VariableType.Length, LinkedPropertyDomain.EvenIntegerAbove8, null),
                ["pushback.safety.desviadorPrimerNivel"] = (VariableType.Length, LinkedPropertyDomain.EvenIntegerAbove8, null),
                ["pushback.safetyPostLevel.desviador"] = (VariableType.Boolean, LinkedPropertyDomain.YesNo, SelectivePlaceKind.PostLevel),
            }, types);

            // The order of the page is the one of the rows, and no two have the same.
            Assert.Equal(types.Count, PushBackLinkedProperties.Catalogue.Select(row => row.Text.Order).Distinct().Count());
        }

        [Theory]
        [InlineData("pushback.palletDepth", true)]
        [InlineData("pushback.side.topeSaque@2", true)]
        [InlineData("pushback.side.topeSaque@3", false)] // un rack tiene dos lados
        [InlineData("pushback.front.levels@1.2", true)]
        [InlineData("pushback.front.levels@2", false)] // un frente es de un lado
        [InlineData("pushback.cell.clear@2.1.3", true)]
        [InlineData("pushback.cell.clear@1.3", false)]
        [InlineData("pushback.cell.clear@3.1.3", false)]
        [InlineData("pushback.cell.clear@01.1.3", false)] // solo la forma canónica
        [InlineData("pushback.rackCell.beds@1.3", true)] // las camas son del rack
        [InlineData("pushback.sidePost.defensa@2.1", true)]
        [InlineData("pushback.otra", false)]
        [InlineData("dynamic.palletDepth", false)]
        public void AnIdentityIsKnownOnlyInItsCanonicalPlace(string token, bool known)
            => Assert.Equal(known, PushBackLinkedProperties.TryGet(PropertyId.Parse(token), out _));

        // ------------------------------------------------------------------ cada campo, en cada lado

        private static (ProjectVariablesDocument Register, double Value) Giving(PushBackLinkedProperty row, double now)
        {
            if (VariableTypes.IsChoice(row.VariableType))
            {
                var text = SelectiveChoiceOffers.Options(row.VariableType, WiderCatalog).Select(option => option.Text)
                    .First(option => !ChoiceCodes.Same(option, ChoiceCodes.TextOf(now)) && row.Refuses(ChoiceCodes.Of(option), WiderCatalog) == null);
                return (G9ContractTestSupport.Registry(LinkedChoiceTests.ChoiceJson(X, "V", row.VariableType, text)), ChoiceCodes.Of(text));
            }

            if (row.VariableType == VariableType.Boolean)
            {
                var yes = now == VariableTypes.No;
                return (G9ContractTestSupport.Registry(LinkedYesNoTests.YesNoJson(X, "V", yes)), SelectiveYesNoProperties.Of(yes));
            }

            double OtherPeralte(string beam) => DynamicRackLevelGeometry.AllowedPeraltes(WiderCatalog, beam).First(peralte => Math.Abs(peralte - now) > 1e-6);
            var value = SelectivePlace.BaseOf(row.PropertyId).Value switch
            {
                "pushback.cell.inOutPeralte" => OtherPeralte(DynamicRackDefaults.InOutBeamCatalogId),
                "pushback.cell.intermediatePeralte" => OtherPeralte(DynamicRackDefaults.IntermediateBeamCatalogId),
                "pushback.cell.rearPeralte" => new PushBackDraftEditor(WiderCatalog).AllowedRearPeraltes().First(peralte => Math.Abs(peralte - now) > 1e-6),
                "pushback.front.depthStart" => 2.0,
                "pushback.cell.fondo" or "pushback.rackCell.runFondo" => 2.0,
                "pushback.side.structure" => 12.0, // what its cells need fits
                "pushback.sidePost.defensa" => 0.0, // no defense
                _ when row.Domain == LinkedPropertyDomain.EvenIntegerAbove8 => 24.0,
                _ => row.VariableType == VariableType.Number ? 4.0 : 61.0,
            };
            return (G9ContractTestSupport.Registry(row.VariableType == VariableType.Number ? LinkedNumberTests.NumberJson(X, "V", value) : G9ContractTestSupport.Literal(X, "V", value)), value);
        }

        /// <summary>Los lugares de un campo que se prueban: el último de cada lado.</summary>
        private static IEnumerable<SelectivePlace?> PlacesOf(PushBackLinkedProperty row, bool twoWay)
        {
            foreach (var side in twoWay ? new[] { 0, 1 } : new[] { 0 })
            {
                SelectivePlace? place = row.ElementKind switch
                {
                    SelectivePlaceKind.Side => SelectivePlace.Side(side),
                    SelectivePlaceKind.SideFront => SelectivePlace.SideFront(side, 1),
                    SelectivePlaceKind.SideCell => SelectivePlace.SideCell(side, 1, 2),
                    SelectivePlaceKind.SidePost => SelectivePlace.SidePost(side, 1),
                    SelectivePlaceKind.Post when side == 0 => SelectivePlace.Post(1),
                    SelectivePlaceKind.PostLevel when side == 0 => SelectivePlace.PostLevel(2, 1),
                    SelectivePlaceKind.DynamicCell when side == 0 => SelectivePlace.DynamicCell(1, 1),
                    _ => null,
                };
                if (place.HasValue || (row.ElementKind == null && side == 0)) yield return place;
            }
        }

        /// <summary>
        /// Los tres recorridos del catálogo entero son los casos más largos de la suite Core, y xUnit corre en fila los de una misma clase: juntos
        /// en esta marcaban ellos solos lo que tarda la CI, con cobertura hasta su límite de tiempo. Cada uno va en su clase anidada, que es otra
        /// colección, para que corran a la vez. Los casos y lo que comprueban son los mismos.
        /// </summary>
        public class EveryField
        {
            [Theory]
            [InlineData(false)]
            [InlineData(true)]
            public void EveryFieldOfTheCatalogueTakesWhatItsVariableGives(bool twoWay)
            {
                var failures = new List<string>();
                var tried = 0;
                foreach (var row in PushBackLinkedProperties.Catalogue)
                {
                    foreach (var at in PlacesOf(row, twoWay))
                    {
                        var element = at.HasValue ? at.Value.Of(row.PropertyId) : row.PropertyId;
                        var draft = Draft(twoWay, catalog: WiderCatalog);
                        if (draft.ValueOf(element) is null)
                        {
                            // Only what a rack of that kind does not have.
                            if (!(twoWay ? row.PropertyId == PushBackSafetyProperties.DefenseRear : row.Of.TwoWay)) failures.Add(element + ": el rack no lo tiene");
                            continue;
                        }

                        tried++;
                        if (Try(draft, element, row) is { } failure) failures.Add(element + ": " + failure);
                    }
                }

                Assert.True(failures.Count == 0, string.Join(Environment.NewLine, failures));
                Assert.True(tried >= (twoWay ? 80 : 50), tried.ToString());
            }
        }

        private static SelectivePlace PlaceOf(PropertyId element) => PushBackLinkedProperties.TryGet(element, out var row) ? row.Place.Value : default;

        private static string Try(PushBackDraftEditor draft, PropertyId element, PushBackLinkedProperty row)
        {
            if (row.PropertyId == PushBackLinkedProperties.DepthStart) // a front may start later only when it is the shallow one
            {
                foreach (var side in draft.Sides()) draft.Side(side).Structure.Fronts[0].PalletsDeep += 1;
                if (!draft.Recompose()) return "preparar: " + draft.LastError;
            }

            if (row.PropertyId == PushBackLinkedProperties.CentralSeparator) draft.Composite.SetGap(12.0);
            if (row.PropertyId == PushBackLinkedProperties.RunFondo) draft.SetBeds(new[] { (1, 1) }, PushBackCellBeds.CorridaAToB);

            var now = draft.ValueOf(element).Value;
            // A cell that takes the fondo of its front is empty, which no variable gives: governed, it says that number.
            if (row.PropertyId == PushBackLinkedProperties.CellFondo) now = draft.Side(PushBackLinkedProperties.SideOf(PlaceOf(element))).Structure.Fronts[1].PalletsDeep;
            draft.SetSource(new[] { element }, To(X), now, "V");
            if (!draft.Recompose()) return "vincular: " + draft.LastError;
            if (!draft.IsLinked(element)) return "perdió el vínculo";
            if (draft.ValueOf(element) != now) return "cambió al recomponer";
            if (NumberOf(draft.Design, element.Value, WiderCatalog) != now) return "el documento dice " + NumberOf(draft.Design, element.Value, WiderCatalog) + " y el borrador " + now;

            var (register, given) = Giving(row, now);
            var resolution = Resolve(RoundTrip(draft.Design).PushBackDesign, register, WiderCatalog);
            if (!resolution.IsSuccess) return "resolver: " + resolution.Error;
            if (!resolution.Changed) return "no cambió";
            if (NumberOf(resolution.Design, element.Value, WiderCatalog) is var put && put != given) return "quedó en " + put + " y no en " + given;
            if (!resolution.Design.ValueLinks.ContainsKey(element.Value)) return "el diseño nuevo no tiene el vínculo";
            if (NumberOf(draft.Design, element.Value, WiderCatalog) != now) return "tocó el diseño guardado";

            // Written and read again, the same value is no change.
            var again = Resolve(RoundTrip(resolution.Design).PushBackDesign, register, WiderCatalog);
            if (!again.IsSuccess || again.Changed) return "al volver a leer: " + (again.Error ?? "cambia otra vez");

            // Opened again, any other field is still edited: the link has the number of the rack, and the change does not go round it.
            var opened = new PushBackDraftEditor(WiderCatalog);
            if (!opened.LoadFrom(again.Design, "D", again.Variables)) return "abrir: " + opened.LastError;
            if (opened.VariableOf(element) != "V") return "no sabe cómo se llama su variable";
            if (row.PropertyId == PushBackLinkedProperties.TextScale) opened.State.PalletTolerance += 1.0;
            else opened.State.AnnotationScale += 1.0;
            if (!opened.Recompose()) return "editar otro campo: " + opened.LastError;
            return opened.ValueOf(element) == given && opened.Design.ValueLinks.ContainsKey(element.Value) ? null : "al editar otro campo quedó en " + opened.ValueOf(element);
        }

        // ------------------------------------------------------------------ lo que el diseño guarda es lo que se vuelve a leer

        private static ProjectVariablesDocument That(PushBackLinkedProperty row, double value)
            => VariableTypes.IsChoice(row.VariableType) ? G9ContractTestSupport.Registry(LinkedChoiceTests.ChoiceJson(X, "V", row.VariableType, ChoiceCodes.TextOf(value)))
                : row.VariableType == VariableType.Boolean ? G9ContractTestSupport.Registry(LinkedYesNoTests.YesNoJson(X, "V", value == VariableTypes.Yes))
                : G9ContractTestSupport.Registry(row.VariableType == VariableType.Number ? LinkedNumberTests.NumberJson(X, "V", value) : G9ContractTestSupport.Literal(X, "V", value));

        /// <summary>En su clase anidada por lo mismo que <see cref="EveryField"/>.</summary>
        public class EveryValueReadBack
        {
            /// <summary>
            /// Cada campo con el valor que ya tenía (el de su frente, el de un rack nuevo), y una longitud con el número de al lado, que un cálculo da
            /// en lugar del redondo (1219.2/25.4): escrito y vuelto a leer no cambia otra vez, también si su frente queda en blanco y vuelve
            /// (revisión independiente, M1 a M3).
            /// </summary>
            [Theory]
            [InlineData(false)]
            [InlineData(true)]
            public void AValueTheRackAlreadyHadIsReadBackAsTheOneOfItsVariable(bool twoWay)
            {
                var failures = new List<string>();
                var tried = 0;
                var draft = Draft(twoWay, catalog: WiderCatalog); // only read: each value is tried on its own copy
                foreach (var row in PushBackLinkedProperties.Catalogue)
                {
                    foreach (var at in PlacesOf(row, twoWay))
                    {
                        var element = at.HasValue ? at.Value.Of(row.PropertyId) : row.PropertyId;
                        foreach (var blank in new[] { false, true })
                        {
                            if (draft.ValueOf(element) is not double own) continue;
                            if (blank && row.PropertyId == PushBackLinkedProperties.Blank) continue;
                            var empty = row.EmptyIsAutomatic && own == row.AutomaticValue; // a variable does not give the empty field
                            if (empty && row.PropertyId != PushBackLinkedProperties.CellFondo) continue;
                            var same = empty ? draft.Side(PushBackSide.A).Structure.Fronts[1].PalletsDeep : own;
                            foreach (var value in row.VariableType == VariableType.Length && same > 0.0 ? new[] { same, Math.BitIncrement(same) } : new[] { same })
                            {
                                if (row.Domain == LinkedPropertyDomain.EvenIntegerAbove8 && value != same) continue;
                                if (VariableTypes.IsChoice(row.VariableType) && !(value > 0.0)) continue;
                                tried++;
                                if (ReadBack(Draft(twoWay, catalog: WiderCatalog), element, row, value, blank) is { } failure)
                                    failures.Add(element + (blank ? ", en blanco" : string.Empty) + " = " + value.ToString("R") + ": " + failure);
                            }
                        }
                    }
                }

                Assert.True(failures.Count == 0, string.Join(Environment.NewLine, failures));
                Assert.True(tried >= (twoWay ? 150 : 90), tried.ToString());
            }
        }

        private static string ReadBack(PushBackDraftEditor draft, PropertyId element, PushBackLinkedProperty row, double value, bool blank)
        {
            draft.SetSource(new[] { element }, To(X), value, "V");
            if (!draft.Recompose()) return "vincular: " + draft.LastError;
            if (blank)
            {
                foreach (var side in draft.Sides()) if (draft.SetBlank(side, 1, true) is { } refused) return "en blanco: " + refused;
                if (!draft.Recompose()) return "en blanco: " + draft.LastError;
            }

            if (!draft.Design.ValueLinks.ContainsKey(element.Value)) return blank ? null : "perdió el vínculo";
            var read = Resolve(RoundTrip(draft.Design).PushBackDesign, That(row, value), WiderCatalog);
            if (!read.IsSuccess) return "resolver: " + read.Error;
            if (read.Changed) return "cambia otra vez: el diseño dice " + NumberOf(draft.Design, element.Value, WiderCatalog).ToString("R");
            var opened = new PushBackDraftEditor(WiderCatalog);
            if (!opened.LoadFrom(read.Design, "D", read.Variables)) return "abrir: " + opened.LastError;
            opened.State.PalletTolerance += 1.0;
            if (row.PropertyId != PushBackLinkedProperties.Tolerance && !opened.Recompose()) return "editar otro campo: " + opened.LastError;
            return Resolve(RoundTrip(opened.Design).PushBackDesign, That(row, value), WiderCatalog) is var after && after.IsSuccess && !after.Changed
                ? null : "tras editar otro campo: " + (after.Error ?? "cambia otra vez");
        }

        /// <summary>En su clase anidada por lo mismo que <see cref="EveryField"/>.</summary>
        public class EveryPairOfFields
        {
            /// <summary>
            /// Cada campo del rack con cada Sí/No del rack al revés de como nace: lo que el diseño guarda de un campo no depende de otro que lo apaga
            /// («Reforzar poste derivado» en No borraba la altura del refuerzo: segunda pasada de la revisión independiente).
            /// </summary>
            [Theory]
            [InlineData(false)]
            [InlineData(true)]
            public void NoFieldOfTheRackLosesItsNumberWhenAnotherIsSwitched(bool twoWay)
            {
                var failures = new List<string>();
                var tried = 0;
                var ofTheRack = PushBackLinkedProperties.Catalogue.Where(row => PlacesOf(row, twoWay).All(at => !at.HasValue)).ToList();
                foreach (var flag in ofTheRack.Where(row => row.VariableType == VariableType.Boolean))
                {
                    foreach (var row in ofTheRack.Where(row => row != flag))
                    {
                        PushBackDraftEditor Switched()
                        {
                            var draft = Draft(twoWay, fronts: 1, levels: 1, catalog: WiderCatalog); // the smallest one: there are many pairs
                            if (draft.ValueOf(flag.PropertyId) is not double now) return null;
                            flag.Put(draft, now == VariableTypes.Yes ? VariableTypes.No : VariableTypes.Yes);
                            return draft.Recompose() && draft.ValueOf(row.PropertyId).HasValue ? draft : null;
                        }

                        if (Switched() is not { } first) continue;
                        var own = first.ValueOf(row.PropertyId).Value;
                        if (VariableTypes.IsChoice(row.VariableType) && !(own > 0.0)) continue;
                        var value = row.EmptyIsAutomatic && own == row.AutomaticValue ? LinkedPropertyDomains.IsWholeNumber(row.Domain) ? 3.0 : 45.0 : own;
                        tried++;
                        if (ReadBack(first, row.PropertyId, row, value, blank: false) is { } failure) failures.Add(flag.PropertyId + " al revés, " + row.PropertyId + ": " + failure);
                    }
                }

                Assert.True(failures.Count == 0, string.Join(Environment.NewLine, failures));
                Assert.True(tried >= 100, tried.ToString());
            }
        }

        /// <summary>La altura del refuerzo con su variable espera mientras el poste no se refuerza, a mano y por variable, y no llega al dibujo ni al BOM.</summary>
        [Fact]
        public void TheHeightOfTheReinforcementWaitsWhileThePostIsNotReinforced()
        {
            var draft = Draft();
            var element = PushBackLinkedProperties.Reinforcement;
            var flag = PushBackLinkedProperties.Reinforced;
            Link(draft, X, 50.0, element.Value);
            draft.State.Advanced.DerivedPostReinforced = false;
            Assert.True(draft.Recompose(), draft.LastError);
            Assert.Equal(50.0, NumberOf(RoundTrip(draft.Design).PushBackDesign, element.Value));
            Assert.Null(draft.Computation.System.Structure.DerivedPostReinforcementHeight);

            ProjectVariablesDocument Values(bool yes) => G9ContractTestSupport.Registry(G9ContractTestSupport.Literal(X, "V", 50.0), LinkedYesNoTests.YesNoJson(Y, "R", yes));
            Assert.False(Resolve(RoundTrip(draft.Design).PushBackDesign, Values(false)).Changed);

            draft.State.Advanced.DerivedPostReinforced = true;
            Link(draft, Y, VariableTypes.Yes, flag.Value);
            var off = Resolve(RoundTrip(draft.Design).PushBackDesign, Values(false));
            Assert.True(off.IsSuccess && off.Changed, off.Error ?? "no cambió");
            Assert.False(off.Design.Structure.DerivedPostReinforced);
            Assert.False(Resolve(RoundTrip(off.Design).PushBackDesign, Values(false)).Changed);
            var on = Resolve(RoundTrip(off.Design).PushBackDesign, Values(true));
            Assert.True(on.IsSuccess && on.Changed, on.Error ?? "no cambió");
            Assert.Equal(50.0, on.Design.Structure.DerivedPostReinforcementHeight);

            // With no variable, as always: a post with no reinforcement has no height of it.
            draft.Unlink(new[] { element, flag });
            draft.State.Advanced.DerivedPostReinforcementHeight = 50.0;
            draft.State.Advanced.DerivedPostReinforced = false;
            Assert.True(draft.Recompose(), draft.LastError);
            Assert.Null(draft.Design.Structure.DerivedPostReinforcementHeight);
        }

        [Fact]
        public void ACellThatComesToHaveTheFondoOfItsFrontKeepsTheNumberOfItsVariable()
        {
            var draft = Draft(fronts: 2);
            draft.Side(PushBackSide.A).Structure.Fronts[1].PalletsDeep = 4;
            Link(draft, X, 3.0, "pushback.cell.fondo@1.2.3");
            var register = G9ContractTestSupport.Registry(LinkedNumberTests.NumberJson(X, "V", 4.0));
            var moved = Resolve(RoundTrip(draft.Design).PushBackDesign, register); // the variable passes to the fondo of the front
            Assert.True(moved.IsSuccess, moved.Error);
            Assert.Equal(4.0, NumberOf(RoundTrip(moved.Design).PushBackDesign, "pushback.cell.fondo@1.2.3"));
            Assert.False(Resolve(RoundTrip(moved.Design).PushBackDesign, register).Changed);

            var opened = new PushBackDraftEditor(Catalog);
            Assert.True(opened.LoadFrom(RoundTrip(moved.Design).PushBackDesign, "D"), opened.LastError);
            Assert.Equal(4.0, opened.ValueOf(PropertyId.Parse("pushback.cell.fondo@1.2.3")));
            Assert.Equal(0.0, opened.ValueOf(PropertyId.Parse("pushback.cell.fondo@1.2.2"))); // one with no link goes on inheriting
        }

        /// <summary>El peralte posterior, el fondo y la tarima dibujada de una celda vinculada siguen siendo los de su variable mientras su frente está en blanco.</summary>
        [Theory]
        [InlineData(false)]
        [InlineData(true)]
        public void ACellOfAFrontInBlankKeepsWhatItsVariableGives(bool byVariable)
        {
            var peralte = new PushBackDraftEditor(WiderCatalog).AllowedRearPeraltes().First(one => Math.Abs(one - PushBackDefaults.HighEndBeamDefaultPeralte) > 1e-6);
            var draft = Draft(fronts: 2, catalog: WiderCatalog);
            Link(draft, X, peralte, "pushback.cell.rearPeralte@1.2.1");
            if (byVariable) Link(draft, Y, VariableTypes.No, "pushback.front.blank@1.2");
            else
            {
                Assert.Null(draft.SetBlank(PushBackSide.A, 1, true));
                Assert.True(draft.Recompose(), draft.LastError);
            }

            ProjectVariablesDocument Register(double given, bool blank)
                => G9ContractTestSupport.Registry(G9ContractTestSupport.Literal(X, "V", given), LinkedYesNoTests.YesNoJson(Y, "B", blank));
            var read = Resolve(RoundTrip(draft.Design).PushBackDesign, Register(peralte, true), WiderCatalog);
            Assert.True(read.IsSuccess, read.Error);
            Assert.Equal(byVariable, read.Changed);
            var again = Resolve(RoundTrip(read.Design).PushBackDesign, Register(peralte, true), WiderCatalog);
            Assert.True(again.IsSuccess && !again.Changed, again.Error ?? "cambia otra vez");
            Assert.Equal(peralte, NumberOf(read.Design, "pushback.cell.rearPeralte@1.2.1", WiderCatalog));
        }

        /// <summary>
        /// «Empieza en la posición» del lado B no mueve nada en un rack de dos sentidos, y con todos sus frentes fuera de la 1 el rack se dibujaba
        /// y ya no se volvía a abrir (revisión independiente, menor 1).
        /// </summary>
        [Fact]
        public void ARackWhoseSideBStartsLaterIsReadBack()
        {
            var draft = Draft(twoWay: true, fronts: 2);
            foreach (var front in draft.Side(PushBackSide.B).Structure.Fronts) front.DepthStartPosition = 2;
            draft.Side(PushBackSide.B).Structure.Fronts[1].DepthStartPosition = 3;
            Assert.True(draft.Recompose(), draft.LastError);
            var opened = new PushBackDraftEditor(Catalog);
            Assert.True(opened.LoadFrom(RoundTrip(draft.Design).PushBackDesign, "D"), opened.LastError);
            Assert.Equal(new[] { 2, 3 }, opened.Side(PushBackSide.B).Structure.Fronts.Select(front => front.DepthStartPosition));
            Assert.Equal(draft.DesignJson(), opened.DesignJson());

            Link(draft, X, 2.0, "pushback.front.depthStart@2.1");
            var read = Resolve(RoundTrip(draft.Design).PushBackDesign, G9ContractTestSupport.Registry(LinkedNumberTests.NumberJson(X, "V", 3.0)));
            Assert.True(read.IsSuccess, read.Error);
            Assert.Equal(3.0, NumberOf(read.Design, "pushback.front.depthStart@2.1"));
        }

        /// <summary>También con un solo frente fuera de la posición 1, que el lado B solo no admitía (segunda pasada de la revisión independiente).</summary>
        [Theory]
        [InlineData(3, 3, 1, 2)]
        [InlineData(3, 4, 1, 2)]
        [InlineData(4, 3, 2, 1)]
        [InlineData(4, 3, 1, 2)]
        public void ASideBOfAnyStartsIsReadBack(int firstDeep, int secondDeep, int firstStart, int secondStart)
        {
            var draft = Draft(twoWay: true, fronts: 2);
            var fronts = draft.Side(PushBackSide.B).Structure.Fronts;
            (fronts[0].PalletsDeep, fronts[1].PalletsDeep) = (firstDeep, secondDeep);
            (fronts[0].DepthStartPosition, fronts[1].DepthStartPosition) = (firstStart, secondStart);
            Assert.True(draft.Recompose(), draft.LastError);
            var opened = new PushBackDraftEditor(Catalog);
            Assert.True(opened.LoadFrom(RoundTrip(draft.Design).PushBackDesign, "D"), opened.LastError);
            Assert.Equal(new[] { firstStart, secondStart }, opened.Side(PushBackSide.B).Structure.Fronts.Select(front => front.DepthStartPosition));
            Assert.Equal(new[] { firstDeep, secondDeep }, opened.Side(PushBackSide.B).Structure.Fronts.Select(front => front.PalletsDeep));
            Assert.Equal(draft.DesignJson(), opened.DesignJson());
        }

        /// <summary>Un frente en blanco junto a otro de distinto fondo detenía el rack entero con «Index was out of range» (revisión independiente).</summary>
        [Fact]
        public void AFrontInBlankBesideOneOfAnotherFondoIsDrawnWithDesviadores()
        {
            var draft = Draft(fronts: 3);
            draft.Side(PushBackSide.A).Structure.Fronts[0].PalletsDeep = 4;
            Assert.True(draft.Recompose(), draft.LastError);
            Assert.Null(draft.SetBlank(PushBackSide.A, 1, true));
            Assert.True(draft.Recompose(), draft.LastError);
            Assert.Null(draft.SetBlank(PushBackSide.A, 2, true));
            Assert.True(draft.Recompose(), draft.LastError);
        }

        /// <summary>El borrador que tiene un elemento y el diseño que se vuelve a leer dicen lo mismo, también en un frente en blanco.</summary>
        [Theory]
        [InlineData(false)]
        [InlineData(true)]
        public void TheDraftAndTheDesignReadAgainHaveTheSameElements(bool twoWay)
        {
            var draft = Draft(twoWay, fronts: 3, catalog: WiderCatalog);
            draft.SetLevels(new[] { 1 }, 2);
            Assert.Null(draft.SetBlank(PushBackSide.A, 2, true));
            if (twoWay) Assert.Null(draft.SetBlank(PushBackSide.B, 0, true));
            Assert.True(draft.Recompose(), draft.LastError);
            var design = LinkedRackDesign.Of(RoundTrip(draft.Design).PushBackDesign);
            var differences = new List<string>();
            foreach (var measure in PushBackLinkedProperties.Catalogue)
            {
                var places = measure.ElementKind switch
                {
                    null => new SelectivePlace?[] { null },
                    _ => (from a in Enumerable.Range(0, 5) from b in Enumerable.Range(0, 5) from c in Enumerable.Range(0, 4) select measure.ElementKind switch
                    {
                        SelectivePlaceKind.Side => (SelectivePlace?)SelectivePlace.Side(a % 2),
                        SelectivePlaceKind.SideFront => SelectivePlace.SideFront(a % 2, b),
                        SelectivePlaceKind.SideCell => SelectivePlace.SideCell(a % 2, b, c),
                        SelectivePlaceKind.SidePost => SelectivePlace.SidePost(a % 2, b),
                        SelectivePlaceKind.Post => SelectivePlace.Post(a),
                        SelectivePlaceKind.PostLevel => SelectivePlace.PostLevel(a, b),
                        _ => SelectivePlace.DynamicCell(a, b),
                    }).Distinct().ToArray(),
                };
                foreach (var place in places)
                {
                    var row = place.HasValue ? measure.In(place.Value) : measure;
                    var here = draft.ValueOf(row.PropertyId);
                    var there = design.Exists(row, WiderCatalog) ? design.NumberOf(row, WiderCatalog) : (double?)null;
                    if (!Nullable.Equals(here, there)) differences.Add(row.PropertyId + ": borrador " + (here?.ToString() ?? "no") + ", diseño " + (there?.ToString() ?? "no"));
                }
            }

            Assert.True(differences.Count == 0, string.Join(Environment.NewLine, differences));
        }

        // ------------------------------------------------------------------ lo que una variable le hace al rack

        private static ProjectVariablesDocument YesNo(bool yes) => G9ContractTestSupport.Registry(LinkedYesNoTests.YesNoJson(X, "V", yes));

        private static ProjectVariablesDocument Choice(VariableType type, string text) => G9ContractTestSupport.Registry(LinkedChoiceTests.ChoiceJson(X, "V", type, text));

        [Fact]
        public void TwoWaysByAVariableBringASideBLikeSideAAndTakeItAway()
        {
            var draft = Draft(fronts: 3);
            draft.Side(PushBackSide.A).Structure.Fronts[1].Cells[0].PalletFront = 60.0;
            Assert.Null(draft.SetBlank(PushBackSide.A, 2, true));
            Link(draft, X, VariableTypes.No, "pushback.twoWay");
            Assert.False(draft.Design.IsComposite);

            var two = Resolve(draft.Design, YesNo(true)).Design;
            Assert.True(two.IsComposite);
            var opened = new PushBackDraftEditor(Catalog);
            Assert.True(opened.LoadFrom(two, "R"), opened.LastError);
            Assert.Equal(new[] { true, true, false }, Enumerable.Range(0, 3).Select(front => opened.IsPresent(PushBackSide.B, front)));
            Assert.Equal(60.0, opened.Side(PushBackSide.B).Structure.Fronts[1].Cells[0].PalletFront);
            Assert.Equal(PushBackCellBeds.Encontradas, opened.BedsAt(0, 0));

            // And back: what side B had goes with it, its links too, and whoever changes the variable is told.
            Link(opened, N, 3.0, "pushback.front.levels@2.1", "pushback.front.levels@1.1");
            var registry = G9ContractTestSupport.Registry(LinkedYesNoTests.YesNoJson(X, "V", false), LinkedNumberTests.NumberJson(N, "N", 3.0));
            var one = Resolve(opened.Design, registry);
            Assert.True(one.IsSuccess, one.Error);
            Assert.False(one.Design.IsComposite);
            Assert.Equal(new[] { "pushback.front.levels@1.1", "pushback.twoWay" }, LinksOf(one.Design));
            Assert.Equal("Cambia su estructura: deja de ser de dos sentidos y pierde el lado B. Lo que se quita se va con sus vínculos y con sus vistas colocadas.",
                PushBackStructureCounts.Notice(opened.Design, one.Design));
            Assert.Equal("Cambia su estructura: pasa a ser de dos sentidos, con un lado B. Lo nuevo es copia de lo que ya había, sin vínculos.",
                PushBackStructureCounts.Notice(draft.Design, two));
        }

        [Fact]
        public void TheCountsCopyTheLastElementInEachSideAndWhatLeavesGoesWithItsLinks()
        {
            var draft = Draft(twoWay: true, fronts: 2, levels: 3);
            draft.Side(PushBackSide.A).Structure.Fronts[1].Cells[2].PalletFront = 60.0;
            draft.Side(PushBackSide.B).Cell(1, 2).DrawPallet = true;
            draft.SetBeds(new[] { (1, 2) }, PushBackCellBeds.CorridaBToA);
            Assert.True(draft.Recompose(), draft.LastError);
            Link(draft, N, 2.0, "pushback.fronts");
            Link(draft, N, 3.0, "pushback.front.levels@1.2", "pushback.front.levels@2.2");
            Link(draft, X, 5.0, "pushback.cell.clear@2.2.3", "pushback.cell.clear@1.1.1");

            var resolved = Resolve(draft.Design, Register(n: 4.0));
            Assert.True(resolved.IsSuccess, resolved.Error);
            var more = new PushBackDraftEditor(Catalog);
            Assert.True(more.LoadFrom(resolved.Design, "R"), more.LastError);
            Assert.Equal(4, more.SlotCount);
            Assert.Equal((4, 4, 3, 3), (more.LevelsAt(PushBackSide.A, 1), more.LevelsAt(PushBackSide.B, 1), more.LevelsAt(PushBackSide.A, 3), more.LevelsAt(PushBackSide.B, 3)));
            Assert.Equal(60.0, more.Side(PushBackSide.A).Structure.Fronts[1].Cells[3].PalletFront); // a new level copies the last one of its front
            Assert.Equal(60.0, more.Side(PushBackSide.A).Structure.Fronts[3].Cells[2].PalletFront); // and a new front the last one
            Assert.True(more.Side(PushBackSide.B).Cell(3, 2).DrawPallet);
            Assert.Equal(PushBackCellBeds.CorridaBToA, more.BedsAt(3, 2)); // with its beds
            Assert.Equal(PushBackCellBeds.CorridaBToA, more.BedsAt(1, 3));
            Assert.True(more.IsPresent(PushBackSide.B, 3));
            Assert.Equal(5, resolved.Design.ValueLinks.Count); // nothing new has a link

            var fewer = Resolve(draft.Design, Register(n: 1.0)).Design;
            Assert.Equal(new[] { "pushback.cell.clear@1.1.1", "pushback.fronts" }, LinksOf(fewer));
            Assert.Equal("Cambia su estructura: pasa de 2 frentes a 4 frentes; F2 pasa de 3 niveles a 4 niveles; F2 del lado B pasa de 3 niveles a 4 niveles. "
                         + "Lo nuevo es copia de lo que ya había, sin vínculos.", PushBackStructureCounts.Notice(draft.Design, resolved.Design));
        }

        [Fact]
        public void ANewFrontOfASideThatHasNoneThereIsBornInBlank()
        {
            var draft = Draft(twoWay: true, fronts: 2);
            Assert.Null(draft.SetBlank(PushBackSide.A, 1, true));
            Link(draft, N, 2.0, "pushback.fronts");
            var more = new PushBackDraftEditor(Catalog);
            Assert.True(more.LoadFrom(Resolve(draft.Design, Register(n: 3.0)).Design, "R"), more.LastError);
            Assert.Equal((false, true), (more.IsPresent(PushBackSide.A, 2), more.IsPresent(PushBackSide.B, 2)));
        }

        [Fact]
        public void AVariableNeverLeavesTheRackOrASideWithNoFront()
        {
            var draft = Draft(fronts: 1);
            Link(draft, X, VariableTypes.No, "pushback.front.blank@1.1");
            Assert.Equal("Al menos un frente del rack debe permanecer activo.", Resolve(draft.Design, YesNo(true)).Error);

            var two = Draft(twoWay: true, fronts: 2);
            Link(two, X, VariableTypes.No, "pushback.front.blank@2.1");
            Assert.True(Resolve(two.Design, YesNo(true)).IsSuccess);
            Link(two, X, VariableTypes.No, "pushback.front.blank@2.2");
            Assert.Contains("usa «Rack de dos sentidos (lado B)»", Resolve(two.Design, YesNo(true)).Error);
        }

        [Fact]
        public void AFrontInBlankKeepsItsLinks()
        {
            var draft = Draft(fronts: 2);
            Link(draft, X, 10.0, "pushback.cell.clear@1.2.3", "pushback.front.firstLevel@1.2");
            Assert.Null(draft.SetBlank(PushBackSide.A, 1, true));
            Assert.True(draft.Recompose(), draft.LastError);
            Assert.Equal(2, draft.Design.ValueLinks.Count);

            var moved = Resolve(RoundTrip(draft.Design).PushBackDesign, G9ContractTestSupport.Registry(G9ContractTestSupport.Literal(X, "V", 12.0)));
            Assert.True(moved.IsSuccess, moved.Error);
            Assert.Equal(12.0, NumberOf(moved.Design, "pushback.cell.clear@1.2.3"));
        }

        [Fact]
        public void EachSideHasItsOwnLinkAndBothTakeOneVariable()
        {
            var draft = Draft(twoWay: true);
            Link(draft, X, 10.0, "pushback.cell.clear@1.1.1");
            var one = Resolve(draft.Design, Register(x: 12.0)).Design;
            Assert.Equal((12.0, 6.0), (NumberOf(one, "pushback.cell.clear@1.1.1"), NumberOf(one, "pushback.cell.clear@2.1.1")));
            Link(draft, X, 10.0, "pushback.cell.clear@2.1.1");
            var both = Resolve(draft.Design, Register(x: 12.0)).Design;
            Assert.Equal((12.0, 12.0), (NumberOf(both, "pushback.cell.clear@1.1.1"), NumberOf(both, "pushback.cell.clear@2.1.1")));
        }

        [Fact]
        public void APeralteOutOfItsLargueroRefusesTheRackAndNeverBecomesAnother()
        {
            var draft = Draft(catalog: WiderCatalog);
            Link(draft, X, 3.5, "pushback.cell.rearPeralte@1.1.1");
            Assert.Contains("Peralte posterior de F1 · N1: debe ser uno del catálogo", Resolve(draft.Design, Register(x: 3.6), WiderCatalog).Error);

            // The larguero of the cell changes by a variable and its peralte follows it, as its list by hand.
            var beams = Draft(catalog: WiderCatalog);
            var element = PropertyId.Parse("pushback.cell.intermediateBeam@1.1.1");
            Link(beams, X, beams.ValueOf(element).Value, element.Value);
            var other = DynamicRackLevelGeometry.CompatibleIntermediateBeams(WiderCatalog).First(beam => !ChoiceCodes.Same(beam.Id, ChoiceCodes.TextOf(beams.ValueOf(element).Value)));
            var resolved = Resolve(beams.Design, Choice(VariableType.ChoiceBeam, other.Id), WiderCatalog);
            Assert.True(resolved.IsSuccess, resolved.Error);
            Assert.Contains(NumberOf(resolved.Design, "pushback.cell.intermediatePeralte@1.1.1", WiderCatalog), DynamicRackLevelGeometry.AllowedPeraltes(WiderCatalog, other.Id));
            Assert.Contains("no va ahí", Resolve(beams.Design, Choice(VariableType.ChoiceBeam, DynamicRackDefaults.InOutBeamCatalogId), WiderCatalog).Error);
        }

        [Fact]
        public void ThePostOfAStructuralRackIsNotGoverned()
        {
            var draft = Draft();
            Link(draft, X, 4.0, "pushback.postPeralte");
            draft.State.HeaderConstruction = FrameConstruction.StructuralBolted;
            Assert.False(draft.Recompose());
            Assert.Equal(SelectiveFormedOnlyBinding.RefusalText, draft.LastError);
        }

        [Fact]
        public void ACentralSeparatorNeedsAGapAndTheWordsSayIt()
        {
            var draft = Draft(twoWay: true);
            Link(draft, X, VariableTypes.No, "pushback.centralSeparator");
            Assert.Equal("Separador central: necesita un hueco entre lados mayor que cero: sin él no hay dónde colocarlo.", Resolve(draft.Design, YesNo(true)).Error);
        }

        // ------------------------------------------------------------------ la seguridad, por lado

        [Fact]
        public void TheBotasOfEachSideAreItsOwnAndAutomaticGivesThemBack()
        {
            var draft = Draft(twoWay: true);
            var side = PropertyId.Parse("pushback.side.botaLado@2");
            Assert.Equal(SafetySides.Code(null), draft.ValueOf(side)); // nobody chose: automatic
            Link(draft, X, draft.ValueOf(side).Value, side.Value);
            var both = Resolve(draft.Design, Choice(VariableType.ChoiceSide, "SideBoth")).Design;
            Assert.Equal(SafetySides.Code(SafetySide.Both), NumberOf(both, side.Value));
            Assert.Equal(SafetySides.Code(null), NumberOf(both, "pushback.side.botaLado@1"));

            draft.Unlink(new[] { side });
            PushBackSafetyCopy none = draft.CopySafety();
            PushBackSafetyEdit.SetBootPiece(none, Catalog, PushBackSide.B, PushBackDefaults.NonePieceId);
            draft.ReplaceSafety(none);
            Assert.True(draft.Recompose(), draft.LastError);
            Assert.Null(draft.ValueOf(side)); // a variable never puts botas in a side that has none
            Assert.NotNull(draft.ValueOf(PropertyId.Parse("pushback.side.botaLado@1")));
        }

        [Fact]
        public void TheDefenseOfEachPostIsOfItsSideAndZeroTakesItAway()
        {
            var one = Draft();
            Link(one, X, 20.0, "pushback.sidePost.defensa@1.2", "pushback.safetyPost.defensaPosterior@2");
            var posts = PushBackSafetyEdit.DefenseSide(one.CopySafety(), Catalog, PushBackSide.A).Posts;
            Assert.Equal((1, 20.0, 20.0), (posts[0].PostIndex, posts[0].ExitLength, posts[0].EntranceLength));
            var without = Resolve(one.Design, Register(x: 0.0)).Design;
            Assert.Equal((0.0, 0.0), (NumberOf(without, "pushback.sidePost.defensa@1.2"), NumberOf(without, "pushback.safetyPost.defensaPosterior@2")));

            var two = Draft(twoWay: true);
            Assert.Null(two.ValueOf(PropertyId.Parse("pushback.safetyPost.defensaPosterior@2")));
            Link(two, X, 20.0, "pushback.sidePost.defensa@2.2");
            Assert.Equal((-1.0, 20.0), (NumberOf(two.Design, "pushback.sidePost.defensa@1.2"), NumberOf(two.Design, "pushback.sidePost.defensa@2.2")));

            // The grid keeps two decimals, the ones of the other posts too, and the link knows it.
            var fine = Resolve(one.Design, Register(x: 20.333)).Design;
            Assert.Equal(20.33, NumberOf(fine, "pushback.sidePost.defensa@1.2"));
            Assert.False(Resolve(fine, Register(x: 20.333)).Changed);
            var opened = new PushBackDraftEditor(Catalog);
            Assert.True(opened.LoadFrom(fine, "R"), opened.LastError);
            var copy = opened.CopySafety();
            PushBackSafetyEdit.SetDefenseLength(copy, Catalog, PushBackSide.A, 0, farEnd: false, 15.0);
            opened.ReplaceSafety(copy);
            Assert.True(opened.Recompose(), opened.LastError);
        }

        [Fact]
        public void ADesviadorOfAFrontInBlankWaitsForIt()
        {
            var draft = Draft(fronts: 2, levels: 3);
            Assert.Null(draft.SetBlank(PushBackSide.A, 1, true));
            Assert.True(draft.Recompose(), draft.LastError);
            const string last = "pushback.safetyPostLevel.desviador@3.2"; // the post of the front in blank
            Link(draft, X, VariableTypes.Yes, last);
            var off = Resolve(draft.Design, YesNo(false));
            Assert.True(off.IsSuccess, off.Error);
            Assert.Equal(VariableTypes.No, NumberOf(off.Design, last));
            Assert.False(Resolve(RoundTrip(off.Design).PushBackDesign, YesNo(false)).Changed);
        }

        // ------------------------------------------------------------------ el documento y el borrador

        [Fact]
        public void TheLinksTravelInTheDesignAndMoveTheWrapperToTheirLine()
        {
            var draft = Draft(twoWay: true);
            var plain = new RackProjectStore().Serialize(RackProject.ForPushBack(draft.Design));
            Assert.DoesNotContain("PropertyValues", plain);
            Assert.DoesNotContain("\"SchemaVersion\": \"4.0\"", plain);

            Link(draft, X, 50.0, "pushback.palletDepth", "pushback.cell.clear@2.1.2");
            var back = RoundTrip(draft.Design);
            Assert.Equal("4.0", back.SourceDocument.SchemaVersion);
            Assert.Equal(new[] { "pushback.cell.clear@2.1.2", "pushback.palletDepth" }, LinksOf(back.PushBackDesign));
            Assert.Equal(50.0, back.PushBackDesign.Pallet.Depth);

            back.PushBackDesign.ValueLinks.Clear();
            var without = RoundTrip(back.PushBackDesign, back);
            Assert.Equal("4.0", without.SourceDocument.SchemaVersion); // the line is never left
            Assert.Empty(without.PushBackDesign.ValueLinks);
        }

        [Fact]
        public void ALinkThatGivesNothingRefusesTheRackAndNeverKeepsTheOldNumber()
        {
            var draft = Draft();
            Link(draft, X, 50.0, "pushback.palletDepth");
            var design = draft.Design;
            Assert.Contains("no existe en este dibujo", Resolve(design, G9ContractTestSupport.Registry(LinkedNumberTests.NumberJson(N, "N", 3.0))).Error);
            Assert.False(PushBackEffectiveDesign.Resolve(design, null, Catalog).IsSuccess);
            Assert.False(PushBackEffectiveDesign.Resolve(design, ProjectVariablesReadResult.Absent(), Catalog).IsSuccess);

            void Refused(string token, string why, string variable = X)
            {
                design.ValueLinks[token] = design.ValueLinks["pushback.palletDepth"].Replace(X, variable);
                Assert.Contains(why, Resolve(design, G9ContractTestSupport.Registry(G9ContractTestSupport.Literal(X, "Peralte", 50.0),
                    LinkedNumberTests.NumberJson(N, "N", 3.0), LinkedYesNoTests.YesNoJson(H, "SI", true))).Error);
                design.ValueLinks.Remove(token);
            }

            Refused("pushback.front.levels@1.1", "exige una variable", H); // a Sí/No: a count takes a length since the Lote 26 (ADR-0080)
            Refused("pushback.cell.clear@1.9.1", "el rack no tiene F9 · N1");
            Refused("pushback.cell.clear@2.1.1", "el rack no tiene F1 · N1 del lado B");
            Refused("pushback.gap", "el rack no es de dos sentidos");
            Refused("pushback.deOtraVersion", "esta version no conoce");
        }

        [Fact]
        public void AChangeThatGoesRoundALinkIsNotComposedAndSaysTheTwoWaysOut()
        {
            var draft = Draft(twoWay: true);
            Link(draft, X, 10.0, "pushback.cell.clear@2.1.2");
            var design = draft.Design;
            draft.Side(PushBackSide.B).Structure.Fronts[0].Cells[1].ClearHeight = 12.0;
            Assert.False(draft.Recompose());
            Assert.Equal("Claro sobre la tarima de F1 · N2 del lado B: lo gobierna la variable de proyecto «V». Para cambiarlo, escribe un número en su campo o desvincúlalo.", draft.LastError);
            Assert.Same(design, draft.Design);

            draft.Side(PushBackSide.B).Structure.Fronts[0].Cells[1].ClearHeight = 10.0;
            draft.Side(PushBackSide.A).Structure.Fronts[0].Cells[1].ClearHeight = 12.0; // the same cell of the other side has no link
            Assert.True(draft.Recompose(), draft.LastError);
        }

        [Fact]
        public void ATrialDoesNotTouchTheDraftAndUnlinkingAnOptionalFieldLeavesItAutomatic()
        {
            var draft = Draft();
            var json = draft.DesignJson();
            var depth = new[] { PushBackLinkedProperties.PalletDepth };
            Assert.Null(draft.RefusalOf(depth, To(X), 50.0));
            Assert.NotNull(draft.RefusalOf(depth, To(X), -1.0));
            Assert.Equal(json, draft.DesignJson());

            Link(draft, X, 300.0, "pushback.manualHeight");
            Assert.Equal(300.0, draft.State.Advanced.ManualHeaderHeightOverride);
            draft.Unlink(new[] { PushBackLinkedProperties.ManualHeight });
            Assert.True(draft.Recompose(), draft.LastError);
            Assert.Null(draft.State.Advanced.ManualHeaderHeightOverride);
            Link(draft, X, 50.0, "pushback.palletDepth");
            draft.Unlink(depth);
            Assert.True(draft.Recompose(), draft.LastError);
            Assert.Equal(50.0, draft.Design.Pallet.Depth); // one that always has a number keeps it
            Assert.Empty(draft.Design.ValueLinks);
        }

        [Fact]
        public void ATemplateOfTheRackAndItsVariablesLiveTogether()
        {
            var draft = Draft(twoWay: true);
            Link(draft, X, 4.0, "pushback.postPeralte");
            Link(draft, N, 3.0, "pushback.front.levels@1.1", "pushback.front.levels@2.1");
            draft.State.CabeceraTemplate = new DrawingCabeceraTemplate
            {
                Id = Guid.NewGuid().ToString(),
                Name = "T",
                EachPostHeight = true,
                Cabecera = new RackFrameProjectStore().DeepCopy(draft.System.Structure.Modules.First(module => module.IsHeader).AssociatedFrameConfiguration),
            };
            Assert.True(draft.Recompose(), draft.LastError);
            var resolution = Resolve(RoundTrip(draft.Design).PushBackDesign, Register(n: 5.0, x: 6.0));
            Assert.True(resolution.IsSuccess, resolution.Error);
            Assert.Equal("T", resolution.Design.Structure.CabeceraTemplate.Name);
            Assert.Equal(3, resolution.Design.ValueLinks.Count);
            Assert.Equal((6.0, 5.0), (NumberOf(resolution.Design, "pushback.postPeralte"), NumberOf(resolution.Design, "pushback.front.levels@2.1")));
        }
    }
}
