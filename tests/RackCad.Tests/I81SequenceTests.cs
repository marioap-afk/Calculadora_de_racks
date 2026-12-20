using System.Linq;
using RackCad.Application.Renaming;
using Xunit;

namespace RackCad.Tests
{
    /// <summary>I-81 N-1, N-2 and N-3: the identifiers of a batch and the name around them.</summary>
    public class I81SequenceTests
    {
        private const string Last = "9223372036854775807";

        private static string[] First(int count, RackNameOptions options)
        {
            Assert.True(RackNameSequence.TryCreate(options, out var sequence, out var error), error);
            return Enumerable.Range(0, count).Select(position => sequence.IdentifierAt(position)).ToArray();
        }

        private static string ErrorOf(RackNameOptions options)
        {
            Assert.False(RackNameSequence.TryCreate(options, out var sequence, out var error));
            Assert.Null(sequence);
            return error;
        }

        private static RackNameOptions Numbers(string start, string increment = "1", string digits = "1")
            => new RackNameOptions { Start = start, Increment = increment, MinimumDigits = digits };

        private static RackNameOptions Letters(string start, string increment = "1")
            => new RackNameOptions { Numbering = RackNameNumbering.Alphabetic, Start = start, Increment = increment };

        [Theory]
        [InlineData("1", "1", "1", "1,2,3")]
        [InlineData("0", "1", "1", "0,1,2")]
        [InlineData("7", "5", "1", "7,12,17")]
        [InlineData("8", "1", "2", "08,09,10")]
        [InlineData("998", "1", "1", "998,999,1000")]
        [InlineData("98", "1", "3", "098,099,100")]
        [InlineData("998", "1", "3", "998,999,1000")] // the minimum fills in, it never cuts
        [InlineData("001", "1", "1", "001,002,003")] // the first one is what was written
        [InlineData("009", "1", "2", "009,010,011")]
        [InlineData(" 4 ", " 2 ", " 1 ", "4,6,8")]
        public void NumbersGoOnWithTheirIncrementAndTheirDigits(string start, string increment, string digits, string expected)
            => Assert.Equal(expected.Split(','), First(3, Numbers(start, increment, digits)));

        [Fact]
        public void TheLastWholeNumberIsWrittenAndTheNextOneIsNot()
        {
            Assert.Equal(new[] { "9223372036854775806", Last, null }, First(3, Numbers("9223372036854775806")));
            Assert.Equal(new[] { "1", Last, null }, First(3, Numbers("1", "9223372036854775806")));
        }

        [Theory]
        [InlineData("", "1", "1", "inicio")]
        [InlineData("  ", "1", "1", "inicio")]
        [InlineData("-1", "1", "1", "inicio")]
        [InlineData("1.5", "1", "1", "inicio")]
        [InlineData("1,000", "1", "1", "inicio")]
        [InlineData("A", "1", "1", "inicio")]
        [InlineData("9223372036854775808", "1", "1", "inicio")]
        [InlineData("1", "0", "1", "incremento")]
        [InlineData("1", "-2", "1", "incremento")]
        [InlineData("1", "", "1", "incremento")]
        [InlineData("1", "1.5", "1", "incremento")]
        [InlineData("1", "1", "0", "dígitos")]
        [InlineData("1", "1", "20", "dígitos")]
        [InlineData("1", "1", "", "dígitos")]
        public void ANumberThatIsNotValidIsSaidAndNotChanged(string start, string increment, string digits, string field)
            => Assert.Contains(field, ErrorOf(Numbers(start, increment, digits)));

        [Theory]
        [InlineData("A", "1", "A,B,C")]
        [InlineData("Z", "1", "Z,AA,AB")]
        [InlineData("AZ", "1", "AZ,BA,BB")]
        [InlineData("BZ", "1", "BZ,CA,CB")]
        [InlineData("ZZ", "1", "ZZ,AAA,AAB")]
        [InlineData("M", "1", "M,N,O")] // without Ñ
        [InlineData("a", "1", "A,B,C")]
        [InlineData(" az ", "1", "AZ,BA,BB")]
        [InlineData("Y", "3", "Y,AB,AE")]
        public void LettersGoOnLikeTheColumnsOfASpreadsheet(string start, string increment, string expected)
            => Assert.Equal(expected.Split(','), First(3, Letters(start, increment)));

        [Fact]
        public void EveryIdentifierOfTheAlphabetIsReadBackAsItsPlace()
        {
            var all = First(20000, Letters("A"));
            Assert.Equal(all.Length, all.Distinct().Count());
            foreach (var place in new[] { 0, 25, 26, 701, 702, 18277, 18278, 19998 }) Assert.Equal(all[place + 1], First(2, Letters(all[place]))[1]);
            Assert.Equal(("Z", "AA", "ZZ", "AAA", "ZZZ", "AAAA"), (all[25], all[26], all[701], all[702], all[18277], all[18278]));
        }

        [Fact]
        public void TheLastLettersAreWrittenAndTheNextOnesAreNot()
        {
            Assert.Equal(new[] { "CRPXNLSKVLJFHG", null }, First(2, Letters("CRPXNLSKVLJFHG")));
            Assert.Contains("CRPXNLSKVLJFHG", ErrorOf(Letters("CRPXNLSKVLJFHH")));
            Assert.Contains("inicio", ErrorOf(Letters("AAAAAAAAAAAAAAA")));
        }

        [Theory]
        [InlineData("")]
        [InlineData("1")]
        [InlineData("Ñ")]
        [InlineData("A B")]
        [InlineData("É")]
        public void LettersThatAreNotOfTheAlphabetAreSaid(string start) => Assert.Contains("Ñ", ErrorOf(Letters(start)));

        [Fact]
        public void TheMinimumDigitsAreNotLookedAtWithLetters() => Assert.Equal(new[] { "A", "B" }, First(2, Letters("A") with { MinimumDigits = "x" }));

        [Fact]
        public void PrefixSeparatorAndSuffixAreKeptLetterByLetterAndOnce()
        {
            var options = new RackNameOptions { Prefix = "  VNA\u00A0", Suffix = " / Ñandú  ", Separator = "  +  " };
            Assert.True(RackNameSequence.TryCreate(options, out var sequence, out _));
            Assert.Equal("  VNA\u00A01  +  2  +  3 / Ñandú  ", sequence.NameAt(0, 3));
            Assert.Equal("  VNA\u00A04 / Ñandú  ", sequence.NameAt(3, 1));
        }

        [Fact]
        public void AnEmptySeparatorIsOneToo()
        {
            Assert.True(RackNameSequence.TryCreate(new RackNameOptions { Separator = string.Empty }, out var sequence, out _));
            Assert.Equal("12", sequence.NameAt(0, 2));
        }

        [Fact]
        public void AVeryLongNameIsNotCut()
        {
            var prefix = new string('x', 4000);
            Assert.True(RackNameSequence.TryCreate(new RackNameOptions { Prefix = prefix }, out var sequence, out _));
            Assert.Equal(prefix + "1", sequence.NameAt(0, 1));
        }

        [Theory]
        [InlineData(0x000A)] // a line break
        [InlineData(0x0009)] // a tabulator
        [InlineData(0x0085)]
        [InlineData(0x2028)] // the line separator of Unicode
        [InlineData(0x2029)]
        [InlineData(0xD83D)] // half of a character
        public void WhatANameOfOneLineCannotHaveIsSaidInTheThreeTexts(int code)
        {
            var text = "a" + (char)code + "b";
            Assert.Contains("prefijo", ErrorOf(new RackNameOptions { Prefix = text }));
            Assert.Contains("sufijo", ErrorOf(new RackNameOptions { Suffix = text }));
            Assert.Contains("separador", ErrorOf(new RackNameOptions { Separator = text }));
        }

        [Fact]
        public void AWholeCharacterOutsideTheBasicPlaneIsFine()
        {
            var box = char.ConvertFromUtf32(0x1F4E6);
            Assert.True(RackNameSequence.TryCreate(new RackNameOptions { Prefix = box }, out var sequence, out _));
            Assert.Equal(box + "1", sequence.NameAt(0, 1));
        }

        [Fact]
        public void ANameWithOneIdentifierPastTheLimitIsNone()
        {
            Assert.True(RackNameSequence.TryCreate(Numbers("9223372036854775806"), out var sequence, out _));
            Assert.Equal("9223372036854775806 - " + Last, sequence.NameAt(0, 2));
            Assert.Null(sequence.NameAt(1, 2));
            Assert.Contains(Last, sequence.LimitText);
        }
    }
}
