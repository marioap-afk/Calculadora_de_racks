using System;

namespace RackCad.Application.Systems.Shared
{
    /// <summary>
    /// The rack is well formed, but it CANNOT BE PRODUCED, and <see cref="Exception.Message"/> is the reason the user
    /// reads: a cabecera that does not resolve, a separator whose mount is not defined, a piece without its block.
    /// <para>
    /// It is a type of its own so the output gate can tell that reason from any other failure. An
    /// <see cref="InvalidOperationException"/> is also what LINQ throws on an empty sequence: showing ITS text to the
    /// user as the reason a rack is blocked would be a bug dressed as a rule (I-72 A-7).
    /// </para>
    /// </summary>
    public class RackOutputBlockedException : InvalidOperationException
    {
        public RackOutputBlockedException(string reason)
            : base(string.IsNullOrWhiteSpace(reason) ? "El rack no se puede producir." : reason)
        {
        }
    }
}
