using System;
using System.Linq;
using System.Reflection;
using RackCad.Application.Persistence;
using RackCad.Application.RackFrames;
using RackCad.Application.Renaming;
using Xunit;

namespace RackCad.Tests
{
    /// <summary>I-81 N-10 and N-22: the copy of the name inside the design, changed alone.</summary>
    public class I81DesignNameTests
    {
        private const string Old = "VIEJO";
        private const string New = "VNA «2» - 3\"";
        private const string Escaped = "VNA \\u00AB2\\u00BB - 3\\u0022"; // as the serializer of the stores writes it

        private static string Designed(string kind) => I81RenameKit.Design(kind, Old);

        /// <summary>The same text with that change and no other, or a failure: the proof that the rest was not touched.</summary>
        private static string Changed(string json, string from, string to)
        {
            var at = json.IndexOf(from, StringComparison.Ordinal);
            Assert.True(at >= 0, "No está: " + from);
            Assert.Equal(at, json.LastIndexOf(from, StringComparison.Ordinal));
            return json.Substring(0, at) + to + json.Substring(at + from.Length);
        }

        [Theory]
        [InlineData(I81RenameKit.Selective)]
        [InlineData(I81RenameKit.Cabecera)]
        [InlineData(I81RenameKit.Cantilever)]
        [InlineData(I81RenameKit.Mezzanine)]
        [InlineData(I81RenameKit.PickTower)]
        [InlineData(I81RenameKit.SteelBeam)]
        [InlineData(I81RenameKit.SteelColumn)]
        [InlineData(I81RenameKit.SteelFrame)]
        public void OnlyTheTextOfTheNameChanges(string kind)
        {
            var design = Designed(kind);
            var written = RackDesignName.Write(kind, design, New);
            Assert.Equal(Changed(design, "\"" + Old + "\"", "\"" + Escaped + "\""), written);
            Assert.Equal(New, RackDesignName.Read(kind, written));
            Assert.Equal(written, RackDesignName.Write(kind, written, New));
            Assert.Equal(design, RackDesignName.Write(kind, written, Old));
        }

        [Theory]
        [InlineData(I81RenameKit.Dynamic)]
        [InlineData(I81RenameKit.PushBack)]
        [InlineData(I81RenameKit.Cama)]
        public void ASystemThatKeepsNoNameInsideIsLeftAsItIs(string kind)
        {
            var design = Designed(kind);
            Assert.Same(design, RackDesignName.Write(kind, design, New));
            Assert.Null(RackDesignName.Read(kind, design));
        }

        [Theory]
        [InlineData(I81RenameKit.Selective)]
        [InlineData(I81RenameKit.Cabecera)]
        [InlineData(I81RenameKit.Cantilever)]
        [InlineData(I81RenameKit.Mezzanine)]
        [InlineData(I81RenameKit.PickTower)]
        [InlineData(I81RenameKit.SteelBeam)]
        [InlineData(I81RenameKit.SteelColumn)]
        [InlineData(I81RenameKit.SteelFrame)]
        public void WhatThisVersionDoesNotKnowStaysInEveryPlaceOfTheDesign(string kind)
        {
            // A newer version wrote data next to the name, deep in the design and with its own spaces.
            var name = "\"Name\":" + (Designed(kind).Contains("\"Name\": ") ? " " : string.Empty) + "\"" + Old + "\"";
            var design = Changed(Designed(kind), name, "\"Nuevo\" :  { \"Name\":\"otro\", \"a\":[1, 2.50, {\"Name\":\"" + "x" + "\"}] },\r\n" + name + ",\t\"Z\":1e3");
            Assert.Equal(Changed(design, name, name.Replace(Old, Escaped)), RackDesignName.Write(kind, design, New));
        }

        [Theory]
        [InlineData(I81RenameKit.Selective)]
        [InlineData(I81RenameKit.Cabecera)]
        [InlineData(I81RenameKit.Cantilever)]
        [InlineData(I81RenameKit.Mezzanine)]
        [InlineData(I81RenameKit.PickTower)]
        [InlineData(I81RenameKit.SteelBeam)]
        [InlineData(I81RenameKit.SteelColumn)]
        [InlineData(I81RenameKit.SteelFrame)]
        public void AnAbsentOrNullNameIsWrittenWhereItBelongs(string kind)
        {
            var space = Designed(kind).Contains("\"Name\": ") ? " " : string.Empty;
            var name = "\"Name\":" + space + "\"" + Old + "\"";
            var isNull = Changed(Designed(kind), name, "\"Name\":" + space + "null");
            Assert.Equal(New, RackDesignName.Read(kind, RackDesignName.Write(kind, isNull, New)));
            Assert.Equal(Changed(isNull, "\"Name\":" + space + "null", "\"Name\":" + space + "\"" + Escaped + "\""), RackDesignName.Write(kind, isNull, New));

            var absent = Changed(Designed(kind), name + ",", string.Empty);
            var written = RackDesignName.Write(kind, absent, New);
            Assert.Equal(New, RackDesignName.Read(kind, written));
            Assert.Equal(absent, Changed(written, "\"Name\":\"" + Escaped + "\",", string.Empty));
        }

        [Fact]
        public void TheNameIsFoundAsTheStoreReadsItWithoutLookingAtTheCase()
        {
            var design = Changed(Designed(I81RenameKit.Selective), "\"Name\"", "\"nAmE\"");
            Assert.Equal(Old, RackDesignName.Read(I81RenameKit.Selective, design));
            Assert.Equal(Changed(design, Old, Escaped), RackDesignName.Write(I81RenameKit.Selective, design, New));
        }

        [Theory]
        [InlineData(I81RenameKit.Selective)]
        [InlineData(I81RenameKit.Cabecera)]
        [InlineData(I81RenameKit.Cantilever)]
        [InlineData(I81RenameKit.Mezzanine)]
        [InlineData(I81RenameKit.PickTower)]
        [InlineData(I81RenameKit.SteelBeam)]
        [InlineData(I81RenameKit.SteelColumn)]
        [InlineData(I81RenameKit.SteelFrame)]
        public void ANameSaidTwiceIsNotTouched(string kind)
        {
            var name = "\"Name\":" + (Designed(kind).Contains("\"Name\": ") ? " " : string.Empty) + "\"" + Old + "\"";
            var twice = Changed(Designed(kind), name, name + ",\"name\":\"otro\"");
            Assert.Contains("más de una vez", Assert.Throws<InvalidOperationException>(() => RackDesignName.Write(kind, twice, New)).Message);
        }

        [Fact]
        public void APlaceOfTheNameSaidTwiceIsNotTouchedEither()
        {
            var design = Designed(I81RenameKit.Cabecera);
            var twice = Changed(design, "\"Header\": {", "\"header\": null,\"Header\": {");
            Assert.Throws<InvalidOperationException>(() => RackDesignName.Write(I81RenameKit.Cabecera, twice, New));
        }

        [Fact]
        public void ANameThatIsNotATextOrADesignWithoutItsPlaceIsNotTouched()
        {
            var number = Changed(Designed(I81RenameKit.Selective), "\"" + Old + "\"", "5");
            Assert.ThrowsAny<Exception>(() => RackDesignName.Write(I81RenameKit.Selective, number, New));
            Assert.ThrowsAny<Exception>(() => RackDesignName.Write(I81RenameKit.Cantilever, "{\"Kind\":\"Cantilever\"}", New));
            Assert.ThrowsAny<Exception>(() => RackDesignName.Write(I81RenameKit.Selective, "no es un diseño", New));
        }

        [Fact]
        public void AStructuralCabeceraKeepsItsNameInItsOwnPlace()
        {
            var cabecera = StructuralHeaderFixtures.Reference();
            cabecera.Name = Old;
            var design = new RackProjectStore().Serialize(RackProject.ForSelective(cabecera));
            Assert.Contains("StructuralHeader", design);
            var written = RackDesignName.Write(I81RenameKit.Cabecera, design, New);
            Assert.Equal(New, RackDesignName.Read(I81RenameKit.Cabecera, written));
            Assert.Equal(design, RackDesignName.Write(I81RenameKit.Cabecera, written, Old));
        }

        [Fact]
        public void ACabeceraFromBeforeTheProjectsKeepsItInItsRoot()
        {
            var cabecera = CabeceraLinkedPropertyTests.Formed();
            cabecera.Name = Old;
            var design = new RackFrameProjectStore().Serialize(cabecera);
            Assert.Equal(Old, RackDesignName.Read(I81RenameKit.Cabecera, design));
            Assert.Equal(Changed(design, "\"" + Old + "\"", "\"" + Escaped + "\""), RackDesignName.Write(I81RenameKit.Cabecera, design, New));
        }

        [Theory]
        [InlineData(null)]
        [InlineData("")]
        [InlineData("   ")]
        public void ARackIsNeverLeftWithoutAName(string name)
            => Assert.Throws<ArgumentException>(() => RackDesignName.Write(I81RenameKit.Selective, Designed(I81RenameKit.Selective), name));

        [Fact]
        public void OuterSpacesAreKeptInside()
            => Assert.Equal("  x ", RackDesignName.Read(I81RenameKit.Selective, RackDesignName.Write(I81RenameKit.Selective, Designed(I81RenameKit.Selective), "  x ")));

        [Fact]
        public void EveryKindOfTheEnvelopeHasDecidedWhereItsNameIs()
        {
            // A new kind fails here until somebody decides it: without that a rack of it would be renamed outside and not inside.
            var kinds = typeof(RackEmbedDocument).GetFields(BindingFlags.Public | BindingFlags.Static)
                .Where(field => field.IsLiteral && field.Name.StartsWith("Kind", StringComparison.Ordinal)).Select(field => (string)field.GetRawConstantValue()).ToList();
            Assert.Equal(I81RenameKit.Kinds.Append(I81RenameKit.Mezzanine).Append(I81RenameKit.PickTower).Append(I81RenameKit.SteelBeam).Append(I81RenameKit.SteelColumn).Append(I81RenameKit.SteelFrame).OrderBy(kind => kind), kinds.OrderBy(kind => kind));
            Assert.All(kinds, kind => Assert.True(RackDesignName.Knows(kind), kind));
            Assert.False(RackDesignName.Knows("torre"));
            Assert.Contains("torre", Assert.Throws<InvalidOperationException>(() => RackDesignName.Write("torre", "{}", New)).Message);
        }
    }
}
