using System;
using System.Threading;
using System.Windows.Threading;

namespace RackCad.UI.VentanaRackCad
{
    /// <summary>
    /// «Variable…», the last option of a list that a project variable can govern (I-74 Lote 23, ADR-0068), and what the three kinds of list of the
    /// window do with it. With that option the list shows the field of its variable (<see cref="SelectiveLinkedFieldItem.IsOpen"/>); with any other
    /// one the field goes away, and the value is written by hand as always, also where a variable governed it.
    /// </summary>
    internal sealed class ListVariable
    {
        /// <summary>The value of the option; no option of a list is written so.</summary>
        internal const string Value = "::variable";

        /// <summary>Why a list is not changed by hand when only some of its elements follow a variable: choosing here would take it away unseen.</summary>
        /// <summary>«Ninguno» of a list whose variable never gives it: as «Sin variante» of a family (ADR-0068 §4), «Desvincular» first.</summary>
        internal const string NoneWhileLinkedText = "Una variable lo da: para dejarlo en «Ninguno», primero pulsa «Desvincular», debajo de la lista.";

        internal const string VariesText = "Algunos siguen una variable. «Desvincular» los deja con el valor que tienen, y entonces se elige aquí.";

        private readonly Func<string, string> _keeps;

        /// <param name="field">The field of the variable of the list.</param>
        /// <param name="keeps">Why an option is not written while a variable governs; null for the rest of them.</param>
        internal ListVariable(SelectiveLinkedFieldItem field, Func<string, string> keeps = null)
        {
            Field = field ?? throw new ArgumentNullException(nameof(field));
            _keeps = keeps;
        }

        internal SelectiveLinkedFieldItem Field { get; }

        /// <summary>The list says «Variable…», and the field is under it.</summary>
        internal bool Shows => Field.IsOpen;

        /// <summary>An option chosen by the user; null when it was taken, or why not.</summary>
        /// <param name="value">The option.</param>
        /// <param name="inForce">The option the draft has, asked when the variable has already left.</param>
        /// <param name="write">What the list does with an option by hand.</param>
        internal string Choose(string value, Func<string> inForce, Func<string, string> write)
        {
            if (value == Value) return Field.Open();
            string Write() => string.Equals(value, inForce(), StringComparison.Ordinal) ? null : write(value);
            if (!Field.IsOpen) return Write();
            if (Field.VariesLinked) return VariesText;
            if (_keeps?.Invoke(value) is { } reason && Field.IsLinked) return reason;
            if (Field.IsLinked) return Field.ReplaceByHand(Write);
            Field.Close();
            return Write();
        }

        /// <summary>Once the control that is changing has ended; on a thread with no dispatcher no control listens.</summary>
        internal static void Later(Action show)
            => Dispatcher.FromThread(Thread.CurrentThread)?.BeginInvoke(DispatcherPriority.Normal, show);
    }
}
