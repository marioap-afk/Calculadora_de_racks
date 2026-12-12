using System.Collections.Generic;
using System.Linq;
using RackCad.Application.Persistence;
using RackCad.Domain.Systems.Selective;

namespace RackCad.Application.ProjectVariables
{
    /// <summary>Whether a rack has the one element a linked value applies to (I-74 Lote 03, Proposal V3 §2.2).</summary>
    internal enum SelectiveLinkedTargetState
    {
        /// <summary>A field of the rack, or the only selection of the family with every piece before it known.</summary>
        Present = 1,

        /// <summary>Every selection of the rack is known and none is of the family.</summary>
        Absent = 2,

        /// <summary>Two or more of the family, or a piece the catalogue does not know where the one that governs could be.</summary>
        Undetermined = 3,

        /// <summary>The products bring no safety piece of any type.</summary>
        NoProducts = 4,
    }

    /// <summary>
    /// Where the value of a row is in one rack. <see cref="Index"/> is the selection that governs a LITERAL (the first one of the family),
    /// or -1; <see cref="Problem"/> is the reason a link has nothing to apply to, null when the target is present.
    /// </summary>
    internal readonly record struct SelectiveLinkedLocation(SelectiveLinkedTargetState State, int Index, string ElementId, string Problem);

    /// <summary>
    /// The one reader and writer of the value of a row (I-74 Lote 03, Proposal V3 §2.2): the only place that calls the accessors a row
    /// declares. A row of the rack is always present and its value is the field as it is, in its domain or not.
    /// </summary>
    internal static class SelectiveLinkedValues
    {
        internal static SelectiveLinkedLocation Locate(
            SelectiveLinkedPropertyDescriptor row, SelectivePalletDesignDocument authored, SelectiveLinkedContext context)
            => LocationOf(row, First(authored?.SafetySelections)?.ElementId);

        internal static SelectiveLinkedLocation Locate(
            SelectiveLinkedPropertyDescriptor row, SelectivePalletDesign design, SelectiveLinkedContext context)
            => LocationOf(row, First(design?.SafetySelections)?.ElementId);

        /// <summary>The stored value exactly as it was persisted; null when it is not there.</summary>
        internal static double? Raw(
            SelectiveLinkedPropertyDescriptor row, SelectivePalletDesignDocument authored, SelectiveLinkedContext context)
            => row.Target switch
            {
                SelectiveLinkedTarget.Rack rack => rack.ReadAuthored(authored),
                SelectiveLinkedTarget.Family family when First(authored?.SafetySelections) is { } selection => family.ReadAuthored(selection),
                _ => null,
            };

        /// <summary>The value that governs: the stored one, or the fallback of the family when the domain does not admit it.</summary>
        internal static double? Value(
            SelectiveLinkedPropertyDescriptor row, SelectivePalletDesignDocument authored, SelectiveLinkedContext context)
            => row.Target switch
            {
                SelectiveLinkedTarget.Rack rack => rack.ReadAuthored(authored),
                SelectiveLinkedTarget.Family family when First(authored?.SafetySelections) is { } selection
                    => Governing(row.Domain, family, family.ReadAuthored(selection)),
                _ => null,
            };

        /// <summary>The same over a design.</summary>
        internal static double? Value(SelectiveLinkedPropertyDescriptor row, SelectivePalletDesign design, SelectiveLinkedContext context)
            => row.Target switch
            {
                SelectiveLinkedTarget.Rack rack => rack.ReadEffective(design),
                SelectiveLinkedTarget.Family family when First(design?.SafetySelections) is { } selection
                    => Governing(row.Domain, family, family.ReadEffective(selection)),
                _ => null,
            };

        /// <summary>Writes the literal in the document; false, with its reason and nothing written, when the target is not present.</summary>
        internal static bool TryWrite(
            SelectiveLinkedPropertyDescriptor row, SelectivePalletDesignDocument authored, double value, SelectiveLinkedContext context,
            out string problem)
        {
            problem = null;
            if (row.Target is SelectiveLinkedTarget.Rack rack)
            {
                rack.WriteAuthored(authored, value);
            }
            else if (row.Target is SelectiveLinkedTarget.Family family && First(authored?.SafetySelections) is { } selection)
            {
                family.WriteAuthored(selection, value);
            }

            return true;
        }

        /// <summary>The same over a design.</summary>
        internal static bool TryWrite(
            SelectiveLinkedPropertyDescriptor row, SelectivePalletDesign design, double value, SelectiveLinkedContext context,
            out string problem)
        {
            problem = null;
            if (row.Target is SelectiveLinkedTarget.Rack rack)
            {
                rack.WriteEffective(design, value);
            }
            else if (row.Target is SelectiveLinkedTarget.Family family && First(design?.SafetySelections) is { } selection)
            {
                family.WriteEffective(selection, value);
            }

            return true;
        }

        private static SelectiveLinkedLocation LocationOf(SelectiveLinkedPropertyDescriptor row, string elementId)
            => row.Target is SelectiveLinkedTarget.Family
                ? new SelectiveLinkedLocation(SelectiveLinkedTargetState.Present, 0, elementId, null)
                : new SelectiveLinkedLocation(SelectiveLinkedTargetState.Present, -1, null, null);

        private static T First<T>(IEnumerable<T> selections) where T : class => selections?.FirstOrDefault();

        // A stored value the domain does not admit is a SENTINEL, as the drawing already reads it: the fallback of the family governs.
        private static double Governing(LinkedPropertyDomain domain, SelectiveLinkedTarget.Family family, double? raw)
            => raw.HasValue && LinkedPropertyDomains.Accepts(domain, raw.Value) ? raw.Value : family.Fallback;
    }
}
