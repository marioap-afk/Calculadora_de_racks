using System;
using RackCad.Application.Systems.SteelBeams;

namespace RackCad.UI.VentanaRackCad
{
    /// <summary>
    /// I-88: a box with a measure of the beam, or with a whole number. It is a cell as those of the page «Mezzanine», with the numbers of a shop: it writes «3/8» and «0.0747» where that one
    /// writes two decimals. A text that cannot be read changes nothing: the box keeps it and says what is expected until it is corrected, or emptied, which brings back what there was.
    /// </summary>
    public sealed class SteelBeamMeasure : MezzanineCell
    {
        private readonly Func<double> _get;
        private readonly Action<double> _set;
        private readonly double _least;
        private readonly double _most;
        private readonly bool _isWhole;
        private string _unread;

        internal SteelBeamMeasure(string name, Func<double> get, Action<double> set, double least = 0, double most = SteelBeamRules.MostMeasure, bool isWhole = false) : base(name, null)
        {
            (_get, _set, _least, _most, _isWhole) = (get, set, least, most, isWhole);
            Width = 96;
        }

        public string Unit => _isWhole ? string.Empty : "in";

        public string Text
        {
            get => _unread ?? SteelBeamNumbers.Plain(_get());
            set
            {
                value = (value ?? string.Empty).Trim();
                if (value == Text) return;
                _unread = null;
                Problem = string.Empty;
                if (value.Length > 0 && value != SteelBeamNumbers.Plain(_get())) Read(value);
                else if (value.Length == 0) WhenEmptied?.Invoke();
                Refresh();
                WasRead?.Invoke();
            }
        }

        public string Problem { get; private set; } = string.Empty;

        internal string Unread => _unread;

        /// <summary>What an emptied box does before it brings back what there is: a measure the page proposes is proposed again.</summary>
        internal Action WhenEmptied { get; init; }

        /// <summary>Told when the box was read, or could not be.</summary>
        internal Action WasRead { get; set; }

        /// <summary>The text that could not be read of the box that was here goes on being corrected.</summary>
        internal void Keep(string unread) => Read(unread);

        private void Read(string text)
        {
            // Only a place measured from the centre may be negative.
            var isNegative = _least < 0 && text.StartsWith("-", StringComparison.Ordinal);
            if (SteelBeamNumbers.TryParse(isNegative ? text.Substring(1) : text, out var value) && (isNegative ? -value : value) is var read && read >= _least && read <= _most && (!_isWhole || read == Math.Floor(read)))
            {
                _set(read);
                return;
            }

            _unread = text;
            Problem = "Escribe " + (_isWhole ? "un número entero" : "una medida en pulgadas") + " de " + SteelBeamNumbers.Plain(_least) + " a " + SteelBeamNumbers.Plain(_most) + ".";
        }
    }
}
