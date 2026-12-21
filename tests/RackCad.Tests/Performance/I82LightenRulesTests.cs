#nullable enable
using System.Linq;
using RackCad.Application.Performance;
using RackCad.Application.VentanaRackCad;
using Xunit;
using static RackCad.Tests.Performance.I82AnalyzerTests;

namespace RackCad.Tests.Performance
{
    /// <summary>I-82: «Aligerar» checks the choice again against the drawing as it is, all or nothing.</summary>
    public sealed class I82LightenRulesTests
    {
        private static DrawingPerformanceReport Fresh(params BlockDefinitionFact[] blocks) => DrawingPerformanceAnalyzer.Analyze(Facts(blocks));

        private static DrawingLightenChoice[] Choose(params (string Handle, string Name)[] picks) => picks.Select(p => new DrawingLightenChoice(p.Handle, p.Name)).ToArray();

        [Fact]
        public void AChoiceThatIsStillACandidatePasses()
        {
            Assert.Null(DrawingLightenRules.RefusalOf(Choose(("A", "UNO"), ("b", "DOS")), Fresh(Unused("A", "UNO"), Unused("B", "DOS"))));
        }

        [Fact]
        public void NothingChosenIsRefused()
        {
            Assert.Equal(DrawingLightenRules.NothingChosenText, DrawingLightenRules.RefusalOf(Choose(), Fresh(Unused("A", "UNO"))));
            Assert.Equal(DrawingLightenRules.NothingChosenText, DrawingLightenRules.RefusalOf(null, Fresh(Unused("A", "UNO"))));
        }

        [Fact]
        public void ADefinitionThatIsNowUsedStopsThemAll()
        {
            var fresh = Fresh(Unused("A", "UNO"), new BlockDefinitionFact("B", "DOS", IsPurgeable: false));
            var refusal = DrawingLightenRules.RefusalOf(Choose(("A", "UNO"), ("B", "DOS")), fresh);
            Assert.Equal("«DOS» ya no se puede borrar: ahora se usa en el dibujo. El dibujo cambió desde el análisis: no se borró nada. Vuelve a analizar.", refusal);
        }

        [Fact]
        public void ADefinitionThatIsNowProtectedSaysWhy()
        {
            var fresh = Fresh(Unused("A", "UNO") with { HasExtensionDictionary = true });
            var refusal = DrawingLightenRules.RefusalOf(Choose(("A", "UNO")), fresh);
            Assert.Contains("la definición lleva datos", refusal);
            Assert.Contains("no se borró nada", refusal);
        }

        [Fact]
        public void ADefinitionThatIsGoneStopsThemAll()
        {
            Assert.Contains("ya no está en el dibujo", DrawingLightenRules.RefusalOf(Choose(("Z", "FANTASMA")), Fresh(Unused("A", "UNO"))));
        }

        [Fact]
        public void ARenamedDefinitionStopsThemAll()
        {
            Assert.Equal("«UNO» cambió de nombre a «OTRO» desde el análisis: no se borró nada. Vuelve a analizar.",
                DrawingLightenRules.RefusalOf(Choose(("A", "UNO")), Fresh(Unused("A", "OTRO"))));
        }

        [Fact]
        public void TheSameDefinitionTwiceIsRefused()
        {
            Assert.Contains("dos veces", DrawingLightenRules.RefusalOf(Choose(("A", "UNO"), ("a", "UNO")), Fresh(Unused("A", "UNO"))));
        }

        [Fact]
        public void TheWrittenTextHasTheRealCountsAndSaysNothingWasSaved()
        {
            var before = Fresh(Unused("A", "UNO", 5), Unused("B", "DOS", 2), new BlockDefinitionFact("C", "RACK", EntityCount: 10));
            var after = Fresh(Unused("B", "DOS", 2), new BlockDefinitionFact("C", "RACK", EntityCount: 10));
            Assert.Equal("Se borró 1 definición de bloque sin uso. Definiciones: 3 → 2; contenido de las definiciones: 17 → 12 entidades. Un solo U lo deshace. El archivo no se guardó: su tamaño cambia solo cuando tú lo guardes.",
                DrawingLightenRules.WrittenText(before, after, 1));
        }

        [Fact]
        public void AFailedAnalysisAfterWritingSaysWhatWasErasedWithoutNumbers()
        {
            var text = DrawingLightenRules.WrittenWithoutAfterText(2);
            Assert.StartsWith("Se borraron 2 definiciones de bloque sin uso", text);
            Assert.Contains("Un solo U lo deshace", text);
            Assert.DoesNotContain("→", text);
        }

        [Fact]
        public void ThePageCannotAskWithoutAnAnalysisOrAChoice()
        {
            Assert.Equal("Antes hay que analizar el dibujo.", RackCadPerformanceCommands.RefusalOf(null));
            Assert.Equal("Antes hay que analizar el dibujo.", RackCadPerformanceCommands.RefusalOf(new RackCadLightenRequest(0, Choose(("A", "UNO")))));
            Assert.Equal(DrawingLightenRules.NothingChosenText, RackCadPerformanceCommands.RefusalOf(new RackCadLightenRequest(3, Choose())));
            Assert.Null(RackCadPerformanceCommands.RefusalOf(new RackCadLightenRequest(3, Choose(("A", "UNO")))));
        }

        [Fact]
        public void TypedByHandItListsEveryCandidateAndItsQuestionErasesNothingByDefault()
        {
            var report = Fresh(Unused("A", "UNO", 1), Unused("B", "DOS", 4), Unused("C", "*U1") with { IsAnonymous = true });
            Assert.Equal(new[] { "Se puede borrar: DOS (4 entidades dentro).", "Se puede borrar: UNO (1 entidad dentro)." }, RackCadPerformanceCommands.CandidateLines(report));
            Assert.Equal("¿Borrar las 2 definiciones listadas? Un solo U lo deshace y el dibujo no se guarda [Todas/Ninguna] <Ninguna>: ", RackCadPerformanceCommands.TypedQuestion(2));
            Assert.StartsWith("¿Borrar la definición listada?", RackCadPerformanceCommands.TypedQuestion(1));
            Assert.Equal("Todas", RackCadPerformanceCommands.AllKeyword);
            Assert.Equal("Ninguna", RackCadPerformanceCommands.NoneKeyword);
        }

        [Fact]
        public void TheCommandUsesOnlyTheRequestOfThisDrawingAndOfItsLastAnalysis()
        {
            Assert.Contains("otro dibujo", RackCadPerformanceCommands.RefusalWhenRun(sameDrawing: false, sameAnalysis: true));
            Assert.Contains("otro análisis", RackCadPerformanceCommands.RefusalWhenRun(sameDrawing: true, sameAnalysis: false));
            Assert.Null(RackCadPerformanceCommands.RefusalWhenRun(sameDrawing: true, sameAnalysis: true));
        }
    }
}
