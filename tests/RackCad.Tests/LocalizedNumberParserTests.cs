using System.Globalization;
using RackCad.Application.Formatting;
using Xunit;

namespace RackCad.Tests
{
    public sealed class LocalizedNumberParserTests
    {
        [Theory]
        [InlineData("96.5", "es-MX", 96.5)]
        [InlineData("96,5", "es-MX", 96.5)]
        [InlineData("96.5", "es-ES", 96.5)]
        [InlineData("96,5", "en-US", 96.5)]
        public void TryDouble_AcceptsEitherDecimalSeparator(string text, string cultureName, double expected)
        {
            var parsed = LocalizedNumberParser.TryDouble(text, CultureInfo.GetCultureInfo(cultureName), out var value);

            Assert.True(parsed);
            Assert.Equal(expected, value, 6);
        }

        [Theory]
        [InlineData("1,234.5")]
        [InlineData("1.234,5")]
        [InlineData("NaN")]
        [InlineData("Infinity")]
        [InlineData("")]
        public void TryDouble_RejectsGroupedOrNonFiniteInput(string text)
        {
            Assert.False(LocalizedNumberParser.TryDouble(text, CultureInfo.GetCultureInfo("en-US"), out _));
        }

        /// <summary>
        /// I-74 (P-39, Proposal V5 §7.2): R, the contract of the box of the peralte of the classic editor. The box shows the effective
        /// formatted «0.###» in the invariant culture and the classic reads it back with this parser in the culture of the machine: the
        /// value it hands to the reconciler is the rounded effective, 3.142 for 3.14159, the same in every culture.
        /// </summary>
        [Theory]
        [InlineData("")] // invariant
        [InlineData("en-US")]
        [InlineData("es-MX")]
        [InlineData("es-ES")]
        [InlineData("de-DE")]
        [InlineData("fr-FR")]
        public void TryDouble_ReadsTheBoxOfTheClassicPeralteAsTheRoundedEffectiveInEveryCulture(string cultureName)
        {
            var box = 3.14159.ToString("0.###", CultureInfo.InvariantCulture);

            var parsed = LocalizedNumberParser.TryDouble(box, CultureInfo.GetCultureInfo(cultureName), out var value);

            Assert.Equal("3.142", box);
            Assert.True(parsed);
            Assert.Equal(3.142, value);
        }
    }
}
