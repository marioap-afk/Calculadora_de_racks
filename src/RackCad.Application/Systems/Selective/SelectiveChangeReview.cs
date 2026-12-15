using System;
using System.Collections.Generic;
using System.Linq;
using RackCad.Application.Catalogs;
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
    /// literal nobody touched is not judged). <c>DeflectorPost</c>: the name of a post by its key in the grid of the desviador, asked only for
    /// a short clear because it costs the planta and the cuts of the rack; without it, «P» and its number. <c>Products</c>: the ones this side
    /// was resolved with; null for those of the context.
    /// </summary>
    internal sealed record SelectiveChangeState(SelectivePalletDesign Design, SelectiveRackSystem System,
        IReadOnlyCollection<PropertyId> Judged = null, Func<int, string> DeflectorPost = null, RackCatalog Products = null);

    /// <summary>
    /// THE before/after validator of a change of a Selectivo (I-74 Lote 03, Proposal V3 §8.1): it composes what the owner of each rule says
    /// of the previous state and of the candidate, and keeps what is new or worse. It is pure, has no numeric criterion of its own, and
    /// decides only whether a change is WRITTEN: whether a rack may leave the program is another boundary.
    /// </summary>
    internal sealed class SelectiveChangeReview
    {
        /// <summary>The one notice there is when the rules that only inform could not be measured.</summary>
        internal const string UnverifiedText = "No se pudo comprobar la altura de las cabeceras, el claro de los desviadores ni las parrillas.";

        private readonly string _notice;

        private SelectiveChangeReview(IReadOnlyList<SelectiveChangeFinding> findings, string notice) => (Findings, _notice) = (findings, notice);

        /// <summary>
        /// What is new or worse in <paramref name="candidate"/>; with no <paramref name="previous"/> there is nothing to compare with and only
        /// the domain is judged. Each side is measured with its products: whoever brings a previous state checks first that they can decide a
        /// fit, as <see cref="SelectiveSplitFitGuard.HasCatalog"/> already asks of every caller.
        /// </summary>
        internal static SelectiveChangeReview Of(SelectiveChangeState previous, SelectiveChangeState candidate, SelectiveLinkedContext context)
        {
            var findings = new List<SelectiveChangeFinding>();
            AddSplits(findings, previous, candidate, context);
            AddDomains(findings, candidate, context);
            var notice = previous == null ? null : string.Join(" ", new[]
            {
                SelectiveStructureCounts.Notice(previous.Design, candidate.Design), // I-74 Lote 08 (ADR-0060 §4): a count changed the structure
                AddHeights(findings, previous.System, candidate.System),
                AddClearance(findings, previous, candidate, context),
                AddParrillas(findings, previous, candidate, context),
            }.Where(text => !string.IsNullOrEmpty(text)));
            return new SelectiveChangeReview(findings.AsReadOnly(), string.IsNullOrEmpty(notice) ? null : notice);
        }

        /// <summary>Only what refuses a change: the split fronts that stop fitting. Nothing else is measured, and a measure that throws is not contained.</summary>
        internal static IReadOnlyList<SelectiveChangeFinding> Blocks(SelectiveChangeState previous, SelectiveChangeState candidate, SelectiveLinkedContext context)
        {
            var findings = new List<SelectiveChangeFinding>();
            AddSplits(findings, previous, candidate, context);
            return findings.AsReadOnly();
        }

        /// <summary>The notice of the heights alone; null when there is none.</summary>
        internal static string HeightsNotice(SelectiveRackSystem before, SelectiveRackSystem after)
        {
            var text = AddHeights(new List<SelectiveChangeFinding>(), before, after);
            return string.IsNullOrEmpty(text) ? null : text;
        }

        /// <summary>The text of a measure that only informs: one that throws stops nothing, and says that it could not be checked.</summary>
        internal static string Contained(Func<string> measure)
        {
            try { return measure(); }
            catch (Exception) { return UnverifiedText; }
        }

        /// <summary>The blocks first; then the notices: severe heights, the other heights, the clear and the parrillas.</summary>
        internal IReadOnlyList<SelectiveChangeFinding> Findings { get; }

        /// <summary>One text for the rack, with the notices only; null when there is none.</summary>
        internal string NoticeText() => _notice;

        // The products of a side: the ones it was resolved with, or those of the context.
        private static RackCatalog ProductsOf(SelectiveChangeState side, SelectiveLinkedContext context) => side.Products ?? context.Products;

        private static void AddSplits(List<SelectiveChangeFinding> findings, SelectiveChangeState before, SelectiveChangeState after, SelectiveLinkedContext context)
        {
            if (before == null) return;
            var fit = SelectiveSplitFitGuard.Fit(after.System, ProductsOf(after, context));
            foreach (var key in SelectiveSplitFitGuard.Broken(SelectiveSplitFitGuard.Fit(before.System, ProductsOf(before, context)), fit))
            {
                fit.TryGet(key, out var entry);
                findings.Add(new SelectiveChangeFinding(SelectiveChangeRule.SplitFit, SelectiveChangeSeverity.Block,
                    SelectiveSplitFitGuard.FrontName(key, fit.FondoCount), false, SelectiveSegmentFit.RefusalOf(entry.Result, severalFondos: false), key));
            }
        }

        private static void AddDomains(List<SelectiveChangeFinding> findings, SelectiveChangeState candidate, SelectiveLinkedContext context)
        {
            foreach (var property in SelectiveLinkedPropertyLabels.Ordered(candidate.Judged).Distinct())
            {
                // A judged property with no row, or with no value to read, cannot be accepted.
                var known = context.Properties.TryGetDescriptor(property, out var row);
                // As it is stored: the fallback of a family always fits its domain, and would hide what was written (CD-L03-85).
                var value = known ? SelectiveLinkedValues.Raw(row, candidate.Design, context) : null;
                if (value.HasValue && LinkedPropertyDomains.Accepts(row.Domain, value.Value)) continue;
                var title = SelectiveLinkedPropertyLabels.Title(property) ?? property.ToString();
                findings.Add(new SelectiveChangeFinding(SelectiveChangeRule.Domain, SelectiveChangeSeverity.Block, title, false,
                    title + ": " + LinkedPropertyDomains.Requirement(row?.Domain)));
            }
        }

        private static string AddHeights(List<SelectiveChangeFinding> findings, SelectiveRackSystem before, SelectiveRackSystem after)
        {
            var known = SelectiveCabeceraHeightReview.OfSystem(before).ToDictionary(finding => finding.Address);
            var changed = new List<SelectiveCabeceraHeightDestinationFinding>();
            foreach (var finding in SelectiveCabeceraHeightReview.OfSystem(after).OrderBy(finding => finding.Issue != SelectiveCabeceraHeightIssue.Severe))
            {
                var existed = known.TryGetValue(finding.Address, out var previous);
                if (existed && !SelectiveCabeceraHeightReview.IsWorse(previous, finding)) continue;
                changed.Add(finding);
                findings.Add(Notice(SelectiveChangeRule.HeaderHeight, SelectiveCabeceraHeightReview.Place(finding), existed, finding.Describe()));
            }

            return SelectiveCabeceraHeightReview.DescribeChanged(changed, SelectiveCabeceraHeightReview.NoticePlaces);
        }

        private static string AddClearance(List<SelectiveChangeFinding> findings, SelectiveChangeState before, SelectiveChangeState after, SelectiveLinkedContext context)
        {
            var plan = SelectiveDesviadorPlan.Build(after.System, ProductsOf(after, context));
            var issue = plan.NarrowestClearance;
            if (issue == null) return null;
            var previous = SelectiveDesviadorPlan.Build(before.System, ProductsOf(before, context));
            var existed = previous.NarrowestClearance != null;
            if (existed && !SelectiveDesviadorPlan.LacksMore(previous, plan)) return null;
            var post = after.DeflectorPost?.Invoke(issue.PostIndex) ?? SelectiveDesviadorPlan.PostName(issue);
            var text = SelectiveDesviadorPlan.ClearanceText(issue, plan.Longitud, post);
            findings.Add(Notice(SelectiveChangeRule.DeflectorClearance, post, existed, text));
            return text;
        }

        private static string AddParrillas(List<SelectiveChangeFinding> findings, SelectiveChangeState before, SelectiveChangeState after, SelectiveLinkedContext context)
        {
            var known = EmptyCells(before.System, ProductsOf(before, context)).Select(cell => (cell.Frente, cell.Level)).ToHashSet();
            var changed = EmptyCells(after.System, ProductsOf(after, context)).Where(cell => !known.Contains((cell.Frente, cell.Level))).ToList();
            findings.AddRange(changed.Select(cell => Notice(SelectiveChangeRule.EmptyParrilla, SelectiveParrillaPlan.CellName(cell), false,
                SelectiveParrillaPlan.EmptyText(new[] { cell }))));
            return SelectiveParrillaPlan.EmptyText(changed, SelectiveCabeceraHeightReview.NoticePlaces);
        }

        /// <summary>
        /// Whether the width or the count of the parrilla is not the one it was (the count: I-74 Lote 08, ADR-0060 §6): what asks for
        /// <see cref="ParrillaWidthRefusal"/>, which judges both with the rule of the panel.
        /// </summary>
        internal static bool ParrillaWidthMoved(SelectivePalletDesign before, SelectivePalletDesign after, SelectiveLinkedContext context)
            => Moved(SelectiveLinkedProperties.ParrillaWidth, before, after, context) || Moved(SelectiveNumberProperties.ParrillaCount, before, after, context);

        private static bool Moved(PropertyId property, SelectivePalletDesign before, SelectivePalletDesign after, SelectiveLinkedContext context)
            => context.Properties.TryGetDescriptor(property, out var row)
               && SelectiveLinkedValues.Value(row, after, context) is double value && SelectiveLinkedValues.Value(row, before, context) != value;

        /// <summary>
        /// Why the width of the parrilla of <paramref name="after"/> is refused (I-74 Lote 04, ADR-0056): the rule the panel applies to a
        /// number written by hand, and only when <paramref name="before"/> did not break it already as much. Null when it is not.
        /// </summary>
        internal static string ParrillaWidthRefusal(SelectiveChangeState before, SelectiveChangeState after, SelectiveLinkedContext context)
        {
            (IReadOnlyList<SelectiveParrillaPlan.Cell> Cells, SelectiveSafetySelection Selection) Of(SelectiveChangeState side)
                => (SelectiveParrillaPlan.Cells(side.System, ProductsOf(side, context)), SelectiveSafetyFamilies.SelectedOfType(
                    side.System?.SafetySelections, ProductsOf(side, context)?.SafetyElements, SelectiveSafetyDefaults.ParrillaType));
            var now = Of(after);
            if (now.Selection == null) return null;
            var refusal = SelectiveParrillaPlan.WidthRefusal(now.Cells, now.Selection, now.Selection.ParrillaFrente);
            if (refusal == null || before == null) return refusal;
            var then = Of(before);
            if (then.Selection == null || SelectiveParrillaPlan.WidthRefusal(then.Cells, then.Selection, then.Selection.ParrillaFrente) == null) return refusal;
            return SelectiveParrillaPlan.Lacking(now.Cells, now.Selection) > SelectiveParrillaPlan.Lacking(then.Cells, then.Selection) ? refusal : null;
        }

        private static IReadOnlyList<SelectiveParrillaPlan.Cell> EmptyCells(SelectiveRackSystem system, RackCatalog products)
            => SelectiveParrillaPlan.EmptyCells(SelectiveParrillaPlan.Cells(system, products),
                SelectiveSafetyFamilies.SelectedOfType(system?.SafetySelections, products?.SafetyElements, SelectiveSafetyDefaults.ParrillaType));

        private static SelectiveChangeFinding Notice(SelectiveChangeRule rule, string place, bool worse, string text)
            => new SelectiveChangeFinding(rule, SelectiveChangeSeverity.Notice, place, worse, text);
    }
}
