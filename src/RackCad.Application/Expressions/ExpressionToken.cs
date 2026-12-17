namespace RackCad.Application.Expressions
{
    internal enum ExpressionTokenKind
    {
        /// <summary>A numeral: ASCII digits with at most one fractional part.</summary>
        Number,

        /// <summary>A bare name: words joined by single spaces.</summary>
        Name,

        /// <summary>A braced name, already unescaped.</summary>
        BracedName,

        /// <summary>
        /// <c>#</c> and a complete D-format GUID, or <c>#{</c> and an exact key (Amendment A2 §3.3); its text is the key.
        /// </summary>
        Qualifier,

        /// <summary><c>[</c> unit <c>]</c>; its text is the trimmed content between the brackets.</summary>
        UnitSuffix,

        Plus,

        Minus,

        Star,

        Slash,

        LeftParenthesis,

        RightParenthesis,

        Comma,

        Dot,

        /// <summary><c>&gt;</c> (I-74 Lote 22, ADR-0067): a comparison, as the five below it.</summary>
        Greater,

        /// <summary><c>&lt;</c>.</summary>
        Less,

        /// <summary><c>&gt;=</c> or <c>≥</c>.</summary>
        GreaterOrEqual,

        /// <summary><c>&lt;=</c> or <c>≤</c>.</summary>
        LessOrEqual,

        /// <summary><c>=</c>.</summary>
        Equal,

        /// <summary><c>&lt;&gt;</c> or <c>≠</c>.</summary>
        NotEqual,

        /// <summary>Stands in for characters the grammar has no token for, so context checks never look past them.</summary>
        Invalid,

        EndOfText,
    }

    /// <summary>
    /// One lexeme, with everything the parser and the context checks need and nothing else. A token for which a
    /// lexical diagnostic was already reported is <see cref="IsValid"/> = false, and no later check reasons from it.
    /// </summary>
    internal readonly struct ExpressionToken
    {
        internal ExpressionToken(
            ExpressionTokenKind kind,
            SourceSpan span,
            string text,
            double value,
            bool precededByWhitespace,
            bool isValid)
        {
            Kind = kind;
            Span = span;
            Text = text;
            Value = value;
            PrecededByWhitespace = precededByWhitespace;
            IsValid = isValid;
        }

        internal ExpressionTokenKind Kind { get; }

        internal SourceSpan Span { get; }

        /// <summary>
        /// The numeral, the name, the unit content or the key of a qualifier —as typed, with <c>}}</c> already unescaped—;
        /// null for punctuation.
        /// </summary>
        internal string Text { get; }

        /// <summary>The invariant value of a valid numeral.</summary>
        internal double Value { get; }

        internal bool PrecededByWhitespace { get; }

        internal bool IsValid { get; }
    }
}
