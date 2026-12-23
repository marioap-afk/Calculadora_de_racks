using System;
using System.Collections.Generic;
using System.Linq;

namespace RackCad.UI.VentanaRackCad
{
    /// <summary>I-88: a part of the page «Marco rígido» with a border and a title: a piece of the frame, or a question. What it has is a list of parts as any other.</summary>
    public sealed class SteelFrameCard : MezzanineBlock
    {
        internal SteelFrameCard(string title, IEnumerable<MezzanineBlock> blocks)
        {
            Title = title;
            Blocks = blocks.ToArray();
        }

        public string Title { get; }

        public IReadOnlyList<MezzanineBlock> Blocks { get; }

        internal override IEnumerable<MezzanineCell> Cells => Blocks.SelectMany(block => block.Cells);
    }

    /// <summary>What a piece has, as «Perfil: W12X65»; what it lacks goes in red.</summary>
    public sealed class SteelFrameFacts : MezzanineBlock
    {
        internal SteelFrameFacts(IEnumerable<(string Label, string Text, bool IsMissing)> facts) => Facts = facts.Select(fact => new SteelFrameFact(fact.Label, fact.Text, fact.IsMissing)).ToArray();

        public IReadOnlyList<SteelFrameFact> Facts { get; }
    }

    public sealed record SteelFrameFact(string Label, string Text, bool IsMissing);

    /// <summary>Whether a joint agrees, why, and the button that shows it.</summary>
    public sealed class SteelFrameState : MezzanineBlock
    {
        internal SteelFrameState(string title, string why, bool fits, MezzanineButton button = null) => (Title, Why, Fits, Button) = (title, why, fits, button);

        public string Title { get; }

        public string Why { get; }

        public bool Fits { get; }

        public string Sign => Fits ? "✓" : "!";

        public MezzanineButton Button { get; }

        internal override IEnumerable<MezzanineCell> Cells => Button == null ? Array.Empty<MezzanineCell>() : new[] { Button };
    }

    /// <summary>One of several ways, with what it is.</summary>
    public sealed class SteelFrameChoice : MezzanineCell
    {
        private readonly Func<bool> _isChosen;
        private readonly Func<string> _text;
        private readonly Action _choose;

        internal SteelFrameChoice(string group, string header, string text, Func<bool> isChosen, Action choose, string extra = "") : base(group + ": " + header + ". " + text, null) =>
            (Group, Header, _text, Extra, _isChosen, _choose) = (group, header, () => text, extra, isChosen, choose);

        /// <summary>One that may not be chosen for a while, and says why.</summary>
        internal SteelFrameChoice(string group, string header, Func<string> text, Func<bool> isChosen, Action choose, Func<bool> isOn) : base(group + ": " + header, isOn) =>
            (Group, Header, _text, Extra, _isChosen, _choose) = (group, header, text, string.Empty, isChosen, choose);

        /// <summary>The ones of a group go off when another one goes on.</summary>
        public string Group { get; }

        public string Header { get; }

        public string Text => _text();

        /// <summary>«recomendada».</summary>
        public string Extra { get; }

        public bool IsChosen
        {
            get => _isChosen();
            set
            {
                // The one that goes off says nothing: the one that goes on does.
                if (value && !_isChosen()) _choose();
            }
        }
    }

    /// <summary>A question with its ways, one under the other.</summary>
    public sealed class SteelFrameChoices : MezzanineBlock
    {
        internal SteelFrameChoices(IEnumerable<SteelFrameChoice> choices) => Choices = choices.ToArray();

        public IReadOnlyList<SteelFrameChoice> Choices { get; }

        internal override IEnumerable<MezzanineCell> Cells => Choices;
    }

    /// <summary>What a line of a list of pieces is of.</summary>
    public enum SteelFrameLineKind
    {
        /// <summary>The piece has it.</summary>
        Has,

        /// <summary>A proposal puts it.</summary>
        Added,

        /// <summary>A proposal takes it away.</summary>
        Removed,

        /// <summary>It is the same, somewhere else.</summary>
        Moved,

        /// <summary>It should have something and has not.</summary>
        Missing,
    }

    public sealed record SteelFrameListLine(SteelFrameLineKind Kind, string Text)
    {
        public string Sign => Kind switch { SteelFrameLineKind.Added => "+", SteelFrameLineKind.Removed => "−", SteelFrameLineKind.Moved => "↕", _ => "·" };
    }

    /// <summary>The pieces something has, or what a proposal changes of them.</summary>
    public sealed class SteelFrameLines : MezzanineBlock
    {
        internal SteelFrameLines(IEnumerable<SteelFrameListLine> lines) => Lines = lines.ToArray();

        public IReadOnlyList<SteelFrameListLine> Lines { get; }
    }

    /// <summary>A name that is written, with why it cannot be used.</summary>
    public sealed class SteelFrameNameBox : MezzanineCell
    {
        private readonly Func<string> _get;
        private readonly Action<string> _set;
        private readonly Func<string> _problem;

        internal SteelFrameNameBox(string name, Func<string> get, Action<string> set, Func<string> problem) : base(name, null) => (_get, _set, _problem) = (get, set, problem);

        public string Text
        {
            get => _get();
            set
            {
                if (value == _get()) return;
                _set(value ?? string.Empty);
                Refresh();
                Written?.Invoke();
            }
        }

        public string Problem => _problem() ?? string.Empty;

        /// <summary>Told when it was written: whether its button is on follows.</summary>
        internal Action Written { get; set; }
    }

    /// <summary>What the tab is for, as a button that stands out.</summary>
    public sealed class SteelFrameAction : MezzanineBlock
    {
        internal SteelFrameAction(MezzanineButton button) => Button = button;

        public MezzanineButton Button { get; }

        internal override IEnumerable<MezzanineCell> Cells => new[] { Button };
    }

    /// <summary>What was just done, with the button that undoes it.</summary>
    public sealed class SteelFrameDone : MezzanineBlock
    {
        internal SteelFrameDone(string text, MezzanineButton undo) => (Text, Undo) = (text, undo);

        public string Text { get; }

        public MezzanineButton Undo { get; }

        internal override IEnumerable<MezzanineCell> Cells => new[] { Undo };
    }
}
