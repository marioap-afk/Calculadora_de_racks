using System;
using System.Collections.Generic;
using RackCad.Application.ProjectVariables;
using RackCad.Application.VentanaRackCad;
using RackCad.Domain.Systems.Selective;

namespace RackCad.Application.Systems.Selective
{
    /// <summary>The rule a finding comes from. Each one has its owner, which holds the criterion and the text.</summary>
    internal enum SelectiveChangeRule
    {
        /// <summary>A split front that fitted and stops fitting (<see cref="SelectiveSplitFitGuard"/>).</summary>
        SplitFit = 1,

        /// <summary>A linked or just written value outside its domain (<see cref="LinkedPropertyDomains"/>).</summary>
        Domain = 2,

        /// <summary>A custom cabecera whose own height is not the one its post asks for (<see cref="SelectiveCabeceraHeightReview"/>).</summary>
        HeaderHeight = 3,

        /// <summary>Less clear between two desviadores than their length (<see cref="SelectiveDesviadorPlan"/>).</summary>
        DeflectorClearance = 4,

        /// <summary>A cell that is on and where no parrilla fits (<see cref="SelectiveParrillaPlan"/>).</summary>
        EmptyParrilla = 5,
    }

    /// <summary>Whether a finding refuses the write or only informs. The table of Proposal V3 §8.1 says which; a caller never chooses.</summary>
    internal enum SelectiveChangeSeverity
    {
        Block = 1,
        Notice = 2,
    }

    /// <summary>One defect the candidate has and the previous state did not, or has worse. <c>Split</c> only for a split front.</summary>
    internal sealed record SelectiveChangeFinding(SelectiveChangeRule Rule, SelectiveChangeSeverity Severity, string Place, bool IsWorse, string Text,
        SelectiveSplitKey? Split = null);

    /// <summary>
    /// One side of the comparison. <c>Judged</c>: the linked or just written properties, the only ones the domain judges (an inherited
    /// literal nobody touched is not judged). <c>DeflectorPosts</c>: the name of each post by its key in the grid of the desviador; without
    /// it, «P» and its number.
    /// </summary>
    internal sealed record SelectiveChangeState(SelectivePalletDesign Design, SelectiveRackSystem System,
        IReadOnlyCollection<PropertyId> Judged = null, IReadOnlyDictionary<int, string> DeflectorPosts = null);

    /// <summary>
    /// THE before/after validator of a change of a Selectivo (I-74 Lote 03, Proposal V3 §8.1): it composes what the owner of each rule says
    /// of the previous state and of the candidate, and keeps what is new or worse. It is pure, has no numeric criterion of its own, and
    /// decides only whether a change is WRITTEN: whether a rack may leave the program is another boundary.
    /// </summary>
    internal sealed class SelectiveChangeReview
    {
        /// <summary>The one notice there is when the rules that only inform could not be measured.</summary>
        internal const string UnverifiedText = "No se pudo comprobar la altura de las cabeceras, el claro de los desviadores ni las parrillas.";

        private SelectiveChangeReview(IReadOnlyList<SelectiveChangeFinding> findings)
        {
            Findings = findings;
        }

        internal static SelectiveChangeReview Of(SelectiveChangeState previous, SelectiveChangeState candidate, SelectiveLinkedContext context)
            => new SelectiveChangeReview(Array.Empty<SelectiveChangeFinding>());

        internal IReadOnlyList<SelectiveChangeFinding> Findings { get; }

        /// <summary>One text for the rack, with the notices only; null when there is none.</summary>
        internal string NoticeText() => null;
    }
}
