#nullable enable
using System;
using System.Collections.Generic;
using System.Linq;
using RackCad.Application.Performance;
using RackCad.Application.VentanaRackCad;
using Xunit;

namespace RackCad.Tests.Performance
{
    /// <summary>I-82: what «Analizar» counts, and which unused block definitions «Aligerar» may offer.</summary>
    public sealed class I82AnalyzerTests
    {
        internal static BlockDefinitionFact Unused(string handle, string name, int entities = 3) =>
            new(handle, name, IsPurgeable: true, ReferenceCount: 0, EntityCount: entities);

        internal static DrawingPerformanceFacts Facts(
            IEnumerable<BlockDefinitionFact> blocks,
            IEnumerable<string>? library = null,
            IEnumerable<string>? mentioned = null,
            LibraryNamesState state = LibraryNamesState.Known,
            DrawingFileFact? file = null,
            IEnumerable<DrawingSpaceFact>? spaces = null,
            IEnumerable<DrawingTableFact>? tables = null) =>
            new(file ?? new DrawingFileFact("prueba.dwg", @"C:\x\prueba.dwg", 2048, false, false),
                (spaces ?? new[] { new DrawingSpaceFact("Modelo", true, 10, 4) }).ToList(),
                blocks.ToList(),
                (tables ?? Array.Empty<DrawingTableFact>()).ToList(),
                (library ?? Array.Empty<string>()).ToList(),
                state,
                (mentioned ?? Array.Empty<string>()).ToList(),
                new DateTime(2026, 12, 21, 1, 2, 3));

        [Fact]
        public void APlainUnusedDefinitionIsACandidate()
        {
            var report = DrawingPerformanceAnalyzer.Analyze(Facts(new[] { Unused("1A", "BASURA") }));
            Assert.Equal("BASURA", Assert.Single(report.Candidates).Name);
            Assert.Empty(report.Protected);
        }

        public static IEnumerable<object[]> Protections() => new[]
        {
            new object[] { Unused("A", "X") with { IsXref = true }, DrawingPerformanceAnalyzer.XrefReason },
            new object[] { Unused("A", "X") with { IsDependent = true }, DrawingPerformanceAnalyzer.XrefReason },
            new object[] { Unused("A", "PLANO|BLOQUE"), DrawingPerformanceAnalyzer.XrefReason },
            new object[] { Unused("A", "*U12") with { IsAnonymous = true }, DrawingPerformanceAnalyzer.AnonymousReason },
            new object[] { Unused("A", "*D3"), DrawingPerformanceAnalyzer.AnonymousReason },
            new object[] { Unused("A", "PUERTA") with { IsDynamic = true }, DrawingPerformanceAnalyzer.DynamicReason },
            new object[] { Unused("A", "_ArchTick"), DrawingPerformanceAnalyzer.SystemReason },
            new object[] { Unused("A", "SISTEMA") with { HasExtensionDictionary = true }, DrawingPerformanceAnalyzer.DataReason },
            new object[] { Unused("A", "SISTEMA") with { HasXData = true }, DrawingPerformanceAnalyzer.DataReason },
            new object[] { Unused("A", "ETIQUETA") with { HasAttributeDefinitions = true }, DrawingPerformanceAnalyzer.AttributesReason },
            new object[] { Unused("A", "RARO") with { UnknownEntityCount = 1 }, DrawingPerformanceAnalyzer.UnknownReason },
            new object[] { Unused("A", "AJENO") with { EntitiesWithData = 2 }, DrawingPerformanceAnalyzer.ContentDataReason },
            new object[] { Unused("", "SIN_HANDLE"), DrawingPerformanceAnalyzer.UnknownReason },
        };

        [Theory]
        [MemberData(nameof(Protections))]
        public void EachProtectionKeepsTheDefinitionWithItsReason(BlockDefinitionFact block, string reason)
        {
            var report = DrawingPerformanceAnalyzer.Analyze(Facts(new[] { block }));
            Assert.Empty(report.Candidates);
            Assert.Equal(reason, Assert.Single(report.Protected).Reason);
        }

        [Fact]
        public void ABlockOfTheLibraryOrTheCatalogueIsKeptWhateverTheCase()
        {
            var report = DrawingPerformanceAnalyzer.Analyze(Facts(new[] { Unused("A", "poste_frontal"), Unused("B", "OTRO") }, library: new[] { "POSTE_FRONTAL" }));
            Assert.Equal(DrawingPerformanceAnalyzer.LibraryReason, Assert.Single(report.Protected).Reason);
            Assert.Equal("OTRO", Assert.Single(report.Candidates).Name);
        }

        [Fact]
        public void ANameInTheDataOfRackCadIsKept()
        {
            var report = DrawingPerformanceAnalyzer.Analyze(Facts(new[] { Unused("A", "Cabecera 1_2") }, mentioned: new[] { "CABECERA 1_2" }));
            Assert.Equal(DrawingPerformanceAnalyzer.MentionedReason, Assert.Single(report.Protected).Reason);
        }

        [Theory]
        [InlineData(LibraryNamesState.CatalogUnknown, DrawingPerformanceAnalyzer.CatalogUnknownReason)]
        [InlineData(LibraryNamesState.LibraryUnreadable, DrawingPerformanceAnalyzer.LibraryUnreadableReason)]
        public void WithoutKnowingTheLibraryNothingIsOffered(LibraryNamesState state, string reason)
        {
            var report = DrawingPerformanceAnalyzer.Analyze(Facts(new[] { Unused("A", "UNO"), Unused("B", "DOS") }, state: state));
            Assert.Empty(report.Candidates);
            Assert.All(report.Protected, p => Assert.Equal(reason, p.Reason));
            Assert.Contains(reason, DrawingPerformanceText.Lines(report));
        }

        [Fact]
        public void ADefinitionInUseIsNeitherOfferedNorListedAsProtected()
        {
            var blocks = new[]
            {
                new BlockDefinitionFact("A", "USADO", IsPurgeable: false, EntityCount: 5),
                new BlockDefinitionFact("B", "REFERIDO", IsPurgeable: true, ReferenceCount: 2, EntityCount: 5), // AutoCAD said purgeable, a reference says no
                new BlockDefinitionFact("C", "*Model_Space", IsLayout: true, IsPurgeable: true, EntityCount: 99),
            };
            var report = DrawingPerformanceAnalyzer.Analyze(Facts(blocks));
            Assert.Empty(report.Candidates);
            Assert.Empty(report.Protected);
            Assert.Equal(0, report.UnusedCount);
            Assert.Equal(2, report.Definitions.Count); // a space is not a definition
        }

        [Fact]
        public void TheContentIsCountedOnceAndApartFromTheReferences()
        {
            var blocks = new[]
            {
                new BlockDefinitionFact("A", "RACK", IsPurgeable: false, EntityCount: 40, NestedReferenceCount: 6),
                Unused("B", "BASURA", entities: 7),
                Unused("C", "*U1", entities: 2) with { IsAnonymous = true },
                new BlockDefinitionFact("D", "*Paper_Space", IsLayout: true, EntityCount: 1000),
            };
            var spaces = new[] { new DrawingSpaceFact("Modelo", true, 120, 30), new DrawingSpaceFact("Plano 1", false, 8, 1) };
            var report = DrawingPerformanceAnalyzer.Analyze(Facts(blocks, spaces: spaces));
            Assert.Equal(49, report.DefinitionContent); // 40 + 7 + 2: the layout's 1000 are the space, not a definition
            Assert.Equal(128, report.SpaceEntities);
            Assert.Equal(7, report.CandidateContent);
            Assert.Equal(2, report.UnusedCount);

            var lines = DrawingPerformanceText.Lines(report);
            Assert.Contains("Espacio modelo: 120 entidades, de ellas 30 referencias de bloque.", lines);
            Assert.Contains("Presentación «Plano 1»: 8 entidades, de ellas 1 referencias de bloque.", lines);
            Assert.Contains(lines, l => l.StartsWith("Definiciones de bloque: 3, con 49 entidades dentro", StringComparison.Ordinal) && l.Contains("6 referencias anidadas"));
            Assert.Contains("Sin uso (lo que PURGE listaría): 2. De ellas, se pueden borrar sin duda: 1 (7 entidades dentro); se protegen: 1.", lines);
        }

        [Fact]
        public void TheCandidatesAreSortedByName()
        {
            var report = DrawingPerformanceAnalyzer.Analyze(Facts(new[] { Unused("1", "b"), Unused("2", "A"), Unused("3", "C") }));
            Assert.Equal(new[] { "A", "b", "C" }, report.Candidates.Select(c => c.Name));
        }

        [Theory]
        [InlineData("{\"bloque\":\"BASE_1\"}", "BASE_1", true)]
        [InlineData("usa BASE_1 y más", "base_1", true)]
        [InlineData("BASE_12", "BASE_1", false)]
        [InlineData("XBASE_1", "BASE_1", false)]
        [InlineData("BASE_1-A", "BASE_1", false)]
        [InlineData("A$C1BASE_1", "BASE_1", false)]
        [InlineData("BASE_1", "BASE_1", true)]
        [InlineData("", "BASE_1", false)]
        public void ANameIsMentionedOnlyWhole(string text, string name, bool mentioned)
        {
            Assert.Equal(mentioned, DrawingPerformanceAnalyzer.NamesMentioned(new[] { name }, new[] { text }).Count == 1);
        }

        [Theory]
        [InlineData("{\"bloque\":\"PEQUE\\u00D1A\"}", "PEQUEÑA")]
        [InlineData("{\"b\":\"R\\u0026D 1\"}", "R&D 1")]
        [InlineData("{\"b\":\"O\\u0027BRIEN\"}", "O'BRIEN")]
        [InlineData("{\"b\":\"a\\/b\"}", "a/b")]
        public void ANameEscapedInTheJsonOfRackCadIsStillMentioned(string text, string name)
        {
            Assert.Single(DrawingPerformanceAnalyzer.NamesMentioned(new[] { name }, new[] { text }));
        }

        [Theory]
        [InlineData("sin escapes", "sin escapes")]
        [InlineData("\\u00F1", "ñ")]
        [InlineData("a\\\\b", "a\\b")]
        [InlineData("corto \\u00F", "corto \\u00F")]
        [InlineData("fin \\", "fin \\")]
        [InlineData("\\q", "\\q")]
        public void TheEscapesOfJsonAreDecodedAndAnythingElseIsKept(string text, string decoded)
        {
            Assert.Equal(decoded, DrawingPerformanceAnalyzer.UnescapeJson(text));
        }

        [Fact]
        public void TheFileLineSaysTheSavedSizeAndTheUnsavedChanges()
        {
            Assert.Equal("Archivo guardado: 2.0 KB en el disco; sin cambios sin guardar.",
                DrawingPerformanceText.FileLine(new DrawingFileFact("a.dwg", @"C:\a.dwg", 2048, false, false)));
            Assert.Equal("El dibujo no se ha guardado nunca: no hay tamaño de archivo; tiene cambios sin guardar, que ese tamaño no cuenta.",
                DrawingPerformanceText.FileLine(new DrawingFileFact("Drawing1.dwg", null, null, true, false)));
            Assert.Equal("Archivo guardado: 3.00 MB en el disco; sin cambios sin guardar; abierto como solo lectura.",
                DrawingPerformanceText.FileLine(new DrawingFileFact("a.dwg", @"C:\a.dwg", 3L * 1024 * 1024, false, true)));
            Assert.Equal("512 B", DrawingPerformanceText.Bytes(512));
        }

        [Fact]
        public void TheTablesAreOnlyDiagnosedAndTheLimitsAreSaid()
        {
            var report = DrawingPerformanceAnalyzer.Analyze(Facts(Array.Empty<BlockDefinitionFact>(), tables: new[] { new DrawingTableFact("Capas", 12, 3) }));
            Assert.Contains("Capas: 12, sin uso 3 (solo diagnóstico).", DrawingPerformanceText.Lines(report));
            Assert.Contains(DrawingPerformanceText.Limits, l => l.Contains("no ejecuta PURGE, AUDIT ni OVERKILL"));
            Assert.Contains(DrawingPerformanceText.Limits, l => l.Contains("no guarda el dibujo"));
        }

        [Fact]
        public void ThePageGetsTheRowsOfTheAnalysis()
        {
            var report = DrawingPerformanceAnalyzer.Analyze(Facts(new[] { Unused("A1", "BASURA", 4), Unused("B2", "*U3") with { IsAnonymous = true } }));
            var shown = RackCadPerformanceShown.Of(5, report);
            Assert.Equal(5, shown.AnalysisId);
            Assert.Equal("prueba.dwg", shown.DrawingName);
            Assert.Equal(new RackCadPerformanceRow("A1", "BASURA", 4, null), Assert.Single(shown.Candidates));
            Assert.Equal(DrawingPerformanceAnalyzer.AnonymousReason, Assert.Single(shown.Protected).Reason);
            Assert.Null(shown.BeforeLines);
            Assert.Equal(DrawingPerformanceText.Lines(report), shown.Lines);

            var after = RackCadPerformanceShown.Of(6, report, "hecho", before: report);
            Assert.NotNull(after.BeforeLines);
            Assert.False(after.OutcomeFailed);
        }
    }
}
