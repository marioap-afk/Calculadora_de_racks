using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using RackCad.Application.Catalogs;
using RackCad.Application.Persistence;
using RackCad.Application.ProjectVariables;
using RackCad.Application.Systems.PushBack;
using RackCad.Application.Systems.PushBack.Draft;
using RackCad.Application.VentanaRackCad;
using RackCad.Domain.Systems.PushBack;
using Xunit;

namespace RackCad.Tests
{
    /// <summary>
    /// Lo que cuesta recalcular un Push Back, medido en trabajo y no en segundos: cuántas veces se lee el catálogo, y qué se deja de generar
    /// cuando nadie lo va a ver. El resultado es el mismo por los dos caminos.
    /// </summary>
    public sealed class PushBackRecomposeCostTests
    {
        private sealed class CountedLayout : IReadOnlyList<ConnectionLayoutEntry>
        {
            private readonly IReadOnlyList<ConnectionLayoutEntry> _rows;

            public CountedLayout(IReadOnlyList<ConnectionLayoutEntry> rows) => _rows = rows;

            public int Reads { get; private set; }

            public int Count => _rows.Count;

            public ConnectionLayoutEntry this[int index] => _rows[index];

            public IEnumerator<ConnectionLayoutEntry> GetEnumerator()
            {
                Reads++;
                return _rows.GetEnumerator();
            }

            IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();
        }

        /// <summary>Una cama más larga prueba más troqueles para su larguero posterior, y la arista de ese larguero se lee igual una vez.</summary>
        [Fact]
        public void TheHighTroquelIsChosenWithoutReadingTheCatalogueForEachCandidate()
        {
            var (shallow, shortRise) = ReadsOf(2);
            var (deep, longRise) = ReadsOf(9);

            Assert.True(longRise > shortRise + 8.0, shortRise + " / " + longRise); // several troqueles more to try
            Assert.Equal(shallow, deep);
        }

        private static (int Reads, double Rise) ReadsOf(int palletsDeep)
        {
            var draft = PushBackLinkedPropertyTests.Draft(fronts: 1, levels: 1);
            draft.Side(PushBackSide.A).Structure.Fronts[0].PalletsDeep = palletsDeep;
            Assert.True(draft.Recompose(), draft.LastError);

            var catalog = (RackCatalog)typeof(object).GetMethod("MemberwiseClone", BindingFlags.Instance | BindingFlags.NonPublic)!.Invoke(draft.Catalog, null)!;
            var layout = new CountedLayout(catalog.ConnectionLayout);
            catalog.ConnectionLayout = layout;
            var level = Assert.Single(PushBackElevations.Resolve(draft.System, catalog, draft.System.Structure.Fronts[0])).Value;
            return (layout.Reads, level.RearInsertion - level.LowInsertion);
        }

        /// <summary>Leer lo que dicen las variables de un rack ya guardado cuesta menos que dibujarlo una vez.</summary>
        [Fact]
        public void ReadingTheVariablesOfARackDoesNotDrawIt()
        {
            var catalog = (RackCatalog)typeof(object).GetMethod("MemberwiseClone", BindingFlags.Instance | BindingFlags.NonPublic)!.Invoke(LinkedPropertyContractCases.Catalog, null)!;
            var layout = new CountedLayout(catalog.ConnectionLayout);
            catalog.ConnectionLayout = layout;
            var draft = PushBackLinkedPropertyTests.Draft(catalog: catalog);
            PushBackLinkedPropertyTests.Link(draft, PostPeralteCommitFixture.Y, 2.0, "pushback.fronts");

            var start = layout.Reads;
            Assert.True(draft.Recompose(), draft.LastError);
            var drawn = layout.Reads - start;

            start = layout.Reads;
            var read = PushBackEffectiveDesign.ResolveDocument(draft.Design, DynamicLinkedPropertyTests.Register(2.0, 5.0), catalog);
            Assert.True(read.IsSuccess && !read.Changed, read.Error);
            Assert.InRange(layout.Reads - start, 1, drawn - 1);
        }

        public static TheoryData<string> Corpus()
        {
            var data = new TheoryData<string>();
            foreach (var name in PilotKit.Canonical.Concat(PilotKit.Legacy).Concat(new[] { "pb-20-ab" })) data.Add(name);
            return data;
        }

        /// <summary>El paso que no genera los dibujos deja el estado y el diseño que deja el completo, en el rack nuevo y en cada rack del corpus.</summary>
        [Theory]
        [MemberData(nameof(Corpus))]
        public void ThePassWithoutDrawingsLeavesTheStateOfTheWholePass(string fixture)
        {
            var assembler = new PushBackEditorDesignAssembler(PilotKit.Catalog);
            var composite = new PushBackCompositeEditorAssembler(PilotKit.Catalog);
            var envelope = new RackEmbedStore().Deserialize(PilotKit.Text(fixture));
            var whole = new PushBackEditableState();
            var light = new PushBackEditableState();

            void Both(string step)
            {
                var full = PushBackEditableStateSeat.Pass(whole, assembler, composite, PushBackSide.A);
                var only = PushBackEditableStateSeat.PassOfTheState(light, assembler, composite);
                Assert.True(full.IsValid && only.IsValid, step + ": " + full.Error + only.Error);
                Assert.True(PushBackEditableStateComparer.Instance.Equals(whole, light), step);
                Assert.Equal(Json(full.Design), Json(only.Design));
                Assert.NotNull(full.LateralPlan);
                Assert.Null(only.LateralPlan);
                Assert.Null(only.Bom);
            }

            foreach (var state in new[] { whole, light }) state.LoadNew(PilotKit.Catalog);
            Both("rack nuevo");
            foreach (var state in new[] { whole, light }) state.SeedDefaultSafety(PilotKit.Catalog);
            Both("seguridad de fábrica");
            foreach (var state in new[] { whole, light }) state.LoadDesign(new RackProjectStore().Deserialize(envelope.Design).PushBackDesign, envelope.Name, assembler.Resolver);
            Both("diseño guardado");
            Both("otra vez");
        }

        /// <summary>Cargado solo para leerlo, un rack da los mismos números y el mismo diseño; al recomponerlo vuelve a tener sus dibujos.</summary>
        [Theory]
        [MemberData(nameof(Corpus))]
        public void ARackLoadedToReadIsTheLoadedRackWithoutItsDrawings(string fixture)
        {
            var design = new RackProjectStore().Deserialize(new RackEmbedStore().Deserialize(PilotKit.Text(fixture)).Design).PushBackDesign;
            var whole = new PushBackDraftEditor(PilotKit.Catalog);
            var read = new PushBackDraftEditor(PilotKit.Catalog);
            Assert.True(whole.LoadFrom(design, null), whole.LastError);
            Assert.True(read.LoadToRead(design), read.LastError);

            Assert.True(PushBackEditableStateComparer.Instance.Equals(whole.State, read.State));
            Assert.Equal(whole.DesignJson(), read.DesignJson());
            Assert.Null(read.Computation.LateralPlan);

            Assert.True(whole.Recompose() && read.Recompose());
            Assert.NotNull(read.Computation.LateralPlan);
            Assert.Equal(whole.DesignJson(), read.DesignJson());
            Assert.Equal(whole.IsOutputBlocked, read.IsOutputBlocked);
        }

        private static string Json(PushBackDesign design) => new RackProjectStore().Serialize(RackProject.ForPushBack(design));
    }
}
