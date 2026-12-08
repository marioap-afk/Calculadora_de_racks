using System;
using System.Collections.Generic;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using RackCad.Application.Catalogs;
using RackCad.Application.Persistence;
using RackCad.Application.RackFrames;
using RackCad.Domain.RackFrames;
using Xunit;

namespace RackCad.Tests
{
    /// <summary>
    /// I-72 INV-22 — a FORMED cabecera is written byte for byte as before.
    ///
    /// I-72 adds nullable fields to the cabecera DTO and a slot to the project wrapper. None of them may appear in a
    /// document that has no structural cabecera: an older build reads these documents with a closed vocabulary
    /// (AUTH-13), so one stray member — even a null — would make every existing rack unreadable to it.
    ///
    /// Each pin is the SHA-256 of what the store writes for a model, followed by what it writes after reading that
    /// text back. They were captured on <c>b168f39b</c>, whose persistence code is the one of <c>main</c>
    /// (<c>a0e12832</c>), BEFORE any I-72 change to persistence. They are NOT re-pinned.
    /// </summary>
    public class FormedPersistenceCharacterizationTests
    {
        private const string Post = TestCatalogIds.Profiles.Posts.Standard;

        private static RackCatalog Catalog => JsonRackCatalogProvider.FromBaseDirectory().Load();

        private static RackFrameConfiguration Standard(double height)
        {
            var configuration = new RackFrameConfigurationFactory(Catalog).Build(RackFrameTemplateCatalog.Default, Post, height, 42.0);
            configuration.Name = "Cabecera 1";
            return configuration;
        }

        private static RackFrameConfiguration Rich()
        {
            var configuration = Standard(180.0);
            configuration.PostPeralte = 4.0;
            configuration.LeftPost.HasReinforcement = true;
            configuration.LeftPost.ReinforcementCatalogId = Post;
            configuration.LeftPost.ReinforcementHeight = 60.0;
            configuration.RightBasePlate.PeralteOverride = 6.5;
            configuration.Horizontals[0].Quantity = 2;
            configuration.Horizontals[1].MountingFace = FrameSide.Back;
            configuration.BracingPanels[0].Arrangement = BracingPattern.DoubleDiagonal;
            configuration.BracingPanels[1].MountingFace = FrameSide.Both;
            configuration.BracingPanels[2].DiagonalDirection = DiagonalDirection.UpLeft;
            return configuration;
        }

        /// <summary>The line ending of indented JSON follows the platform; the bytes that matter are the rest.</summary>
        private static string Eol(string text) => text.Replace("\r\n", "\n");

        private static string TwoPasses(string first, Func<string, string> rewrite)
            => Eol(first) + "\n=== rewritten ===\n" + Eol(rewrite(first));

        private static string LooseCabecera(RackFrameConfiguration configuration)
        {
            var store = new RackProjectStore();
            return TwoPasses(store.Serialize(RackProject.ForSelective(configuration)), json => store.Serialize(store.Deserialize(json)));
        }

        private static string BareHeader(RackFrameConfiguration configuration)
        {
            var store = new RackFrameProjectStore();
            return TwoPasses(store.Serialize(configuration), json => store.Serialize(store.Deserialize(json)));
        }

        private static string Selective()
        {
            var state = SelectiveHeaderBatchFixtures.State(SelectiveHeaderBatchFixtures.Fondo(2), SelectiveHeaderBatchFixtures.Fondo(2));
            SelectiveHeaderBatchFixtures.StoreCustom(state, 0, 1, SelectiveHeaderBatchFixtures.Custom(132.0));
            SelectiveHeaderBatchFixtures.StoreCustom(state, 1, 0, SelectiveHeaderBatchFixtures.Custom(180.0));
            var design = state.BuildDesign(SelectiveHeaderBatchFixtures.Inputs(state));
            var store = new SelectivePalletDesignStore();
            var document = SelectivePalletDesignDocument.From(design, "I72-INV22-SELECTIVO", "Selectivo 1");
            return TwoPasses(store.Serialize(document), json => store.Serialize(store.Deserialize(json)));
        }

        private static string Dynamic()
        {
            // The editor's own persistence route: the resolver's snapshot (with its modules and their cabeceras) into
            // the store. One module carries a customised cabecera so the document holds a non-standard nested header.
            var editor = new DynamicHeaderBatchFixtures.Editor(DynamicHeaderBatchFixtures.Design(palletsDeep: 5));
            editor.System.Modules[0].AssociatedFrameConfiguration.PanelClear = 40.0;
            var store = new RackProjectStore();
            return TwoPasses(DynamicHeaderBatchFixtures.Serialized(editor), json => store.Serialize(store.Deserialize(json)));
        }

        private static readonly IReadOnlyDictionary<string, Func<string>> Documents = new Dictionary<string, Func<string>>(StringComparer.Ordinal)
        {
            ["cabecera-suelta-estandar"] = () => LooseCabecera(Standard(132.0)),
            ["cabecera-suelta-rica"] = () => LooseCabecera(Rich()),
            ["cabecera-desnuda-estandar"] = () => BareHeader(Standard(132.0)),
            ["cabecera-desnuda-rica"] = () => BareHeader(Rich()),
            ["selectivo-con-cabeceras-anidadas"] = Selective,
            ["dinamico-con-cabeceras-anidadas"] = Dynamic
        };

        private static string Sha(string content)
            => Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(content)));

        // Captured on b168f39b (persistence code of main a0e12832). Do NOT regenerate.
        private static readonly IReadOnlyDictionary<string, string> Expected = new Dictionary<string, string>(StringComparer.Ordinal)
        {
            ["cabecera-desnuda-estandar"] = "B0723343F0FDA184A4883A1DEB2146CD7BFF0027C2BF57432E31F3B117AD3B85",
            ["cabecera-desnuda-rica"] = "5C1CB7CC7A1E214E98EA25DB445AF6E30AADCB259F1458AD9290FB30D148C012",
            ["cabecera-suelta-estandar"] = "744E7B2BDF30EB41AD252F2D97717224822A13135063856715EE7FCC630F2615",
            ["cabecera-suelta-rica"] = "8054DA8498F06CFDDF94148453DCAF3C0D34A55E18C18C31D9CAEBE74B65185E",
            ["dinamico-con-cabeceras-anidadas"] = "17F6CBC992AB98276118EC4BD1B6F56F40073562D997E5B2F17361452F38C95F",
            ["selectivo-con-cabeceras-anidadas"] = "099EDE75744B8CB45041D9FAB7593112E45E24739BB18CFAB444A5CDAF51C466"
        };

        public static IEnumerable<object[]> Names() => Documents.Keys.OrderBy(name => name, StringComparer.Ordinal).Select(name => new object[] { name });

        [Theory]
        [MemberData(nameof(Names))]
        public void AFormedDocumentIsWrittenAndRewrittenExactlyAsBefore(string name)
        {
            var text = Documents[name]();
            var actual = Sha(text);

            Assert.True(Expected.TryGetValue(name, out var expected), "No pin for " + name + ": " + actual);
            Assert.True(expected == actual, name + " moved.\nexpected " + expected + "\nactual   " + actual + "\n" + text);
        }

        [Theory]
        [MemberData(nameof(Names))]
        public void TheDocumentIsDeterministic(string name)
        {
            Assert.Equal(Documents[name](), Documents[name]());
        }

        [Fact]
        public void EveryDocumentHasAPin()
        {
            Assert.Equal(
                Documents.Keys.OrderBy(name => name, StringComparer.Ordinal),
                Expected.Keys.OrderBy(name => name, StringComparer.Ordinal));
        }

        /// <summary>The corpus must really carry nested cabeceras, or its pins would prove nothing about them.</summary>
        [Fact]
        public void TheSelectiveAndTheDynamicDocumentsCarryNestedCabeceras()
        {
            Assert.Contains("\"PostCabeceras\"", Selective());
            Assert.Contains("\"ExtraFondoPostCabeceras\"", Selective());
            Assert.Contains("\"StandardBaselineId\"", Selective());
            Assert.Contains("\"Header\": {", Dynamic());
        }
    }
}
