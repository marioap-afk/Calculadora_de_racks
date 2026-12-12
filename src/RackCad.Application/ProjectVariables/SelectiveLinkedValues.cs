using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using RackCad.Application.Catalogs;
using RackCad.Application.Persistence;
using RackCad.Application.Systems.Selective;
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
            => LocationOf(row, authored == null ? null : authored.SafetySelections?.Select(selection => selection?.ElementId) ?? NoIds, context);

        internal static SelectiveLinkedLocation Locate(
            SelectiveLinkedPropertyDescriptor row, SelectivePalletDesign design, SelectiveLinkedContext context)
            => LocationOf(row, design?.SafetySelections.Select(selection => selection?.ElementId), context);

        /// <summary>The stored value exactly as it was persisted; null when it is not there.</summary>
        internal static double? Raw(
            SelectiveLinkedPropertyDescriptor row, SelectivePalletDesignDocument authored, SelectiveLinkedContext context)
            => row.Target switch
            {
                SelectiveLinkedTarget.Rack rack => rack.ReadAuthored(authored),
                SelectiveLinkedTarget.Family family when Locate(row, authored, context).Index is >= 0 and var index
                    => family.ReadAuthored(authored.SafetySelections[index]),
                _ => null,
            };

        /// <summary>The same over a design.</summary>
        internal static double? Raw(SelectiveLinkedPropertyDescriptor row, SelectivePalletDesign design, SelectiveLinkedContext context)
            => row.Target switch
            {
                SelectiveLinkedTarget.Rack rack => rack.ReadEffective(design),
                SelectiveLinkedTarget.Family family when Locate(row, design, context).Index is >= 0 and var index
                    => family.ReadEffective(design.SafetySelections[index]),
                _ => null,
            };

        /// <summary>The value that governs: the stored one, or the fallback of the family when the domain does not admit it.</summary>
        internal static double? Value(
            SelectiveLinkedPropertyDescriptor row, SelectivePalletDesignDocument authored, SelectiveLinkedContext context)
            => row.Target switch
            {
                SelectiveLinkedTarget.Rack rack => rack.ReadAuthored(authored),
                SelectiveLinkedTarget.Family family when Locate(row, authored, context).Index is >= 0 and var index
                    => Governing(row.Domain, family, family.ReadAuthored(authored.SafetySelections[index])),
                _ => null,
            };

        /// <summary>The same over a design.</summary>
        internal static double? Value(SelectiveLinkedPropertyDescriptor row, SelectivePalletDesign design, SelectiveLinkedContext context)
            => row.Target switch
            {
                SelectiveLinkedTarget.Rack rack => rack.ReadEffective(design),
                SelectiveLinkedTarget.Family family when Locate(row, design, context).Index is >= 0 and var index
                    => Governing(row.Domain, family, family.ReadEffective(design.SafetySelections[index])),
                _ => null,
            };

        /// <summary>
        /// Writes the literal in the document; false, with its reason and nothing written, when the target is not present. Null empties the field of a family.
        /// </summary>
        internal static bool TryWrite(
            SelectiveLinkedPropertyDescriptor row, SelectivePalletDesignDocument authored, double? value, SelectiveLinkedContext context,
            out string problem)
        {
            var location = Locate(row, authored, context);
            problem = location.Problem;
            if (location.State != SelectiveLinkedTargetState.Present) return false;
            if (row.Target is SelectiveLinkedTarget.Family family) family.WriteAuthored(authored.SafetySelections[location.Index], value);
            else ((SelectiveLinkedTarget.Rack)row.Target).WriteAuthored(authored, value.Value);
            return true;
        }

        /// <summary>The same over a design.</summary>
        internal static bool TryWrite(
            SelectiveLinkedPropertyDescriptor row, SelectivePalletDesign design, double value, SelectiveLinkedContext context,
            out string problem)
        {
            var location = Locate(row, design, context);
            problem = location.Problem;
            if (location.State != SelectiveLinkedTargetState.Present) return false;
            if (row.Target is SelectiveLinkedTarget.Family family) family.WriteEffective(design.SafetySelections[location.Index], value);
            else ((SelectiveLinkedTarget.Rack)row.Target).WriteEffective(design, value);
            return true;
        }

        private static readonly string[] NoIds = new string[0];

        // Which selection governs is said by the products, with the families of SelectiveSafetyFamilies (the first one wins, as everywhere). A
        // piece they do not know could be of the family, so before the one that governs (or anywhere when none does) nothing is certain.
        // ids are the ElementId of each selection in its order; null when there is no rack to look at.
        private static SelectiveLinkedLocation LocationOf(SelectiveLinkedPropertyDescriptor row, IEnumerable<string> ids, SelectiveLinkedContext context)
        {
            if (row.Target is not SelectiveLinkedTarget.Family family)
            {
                return new SelectiveLinkedLocation(SelectiveLinkedTargetState.Present, -1, null, null);
            }

            if (ids == null || !context.HasProducts)
            {
                return new SelectiveLinkedLocation(SelectiveLinkedTargetState.NoProducts, -1, null,
                    "El catálogo de productos no trae ninguna pieza de seguridad. Puede que no se haya podido leer");
            }

            var pieces = IdsOf(context.Products.SafetyElements);
            var variants = IdsOf(SelectiveSafetyFamilies.VariantsOfType(context.Products.SafetyElements, family.Type));
            var (position, index, count) = (-1, -1, 0);
            string governing = null, unknown = null;
            foreach (var id in ids)
            {
                position++;
                if (string.IsNullOrWhiteSpace(id)) continue; // ToDomain skips it too: the document and its design choose the same selection
                if (variants.Contains(id))
                {
                    if (count++ == 0) (index, governing) = (position, id);
                }
                else if (count == 0 && !pieces.Contains(id))
                {
                    unknown ??= id;
                }
            }

            var problem = count > 1
                ? "El rack guarda " + (count == 2 ? "dos" : count.ToString(CultureInfo.InvariantCulture)) + " " + family.Plural
                  + " y no se puede saber a cuál corresponde el vínculo"
                : unknown != null
                    ? "El catálogo de productos no conoce la pieza «" + unknown + "»: devuélvela al catálogo para abrir este rack"
                    : count == 0
                        ? "El vínculo de «" + (row.Text?.Title ?? row.PropertyId.ToString()) + "» no tiene a qué aplicarse: el rack no tiene "
                          + (family.Feminine ? "ninguna " : "ningún ") + family.Noun
                        : null;
            var state = problem == null ? SelectiveLinkedTargetState.Present
                : count > 1 || unknown != null ? SelectiveLinkedTargetState.Undetermined
                : SelectiveLinkedTargetState.Absent;
            return new SelectiveLinkedLocation(state, index, governing, problem);
        }

        private static HashSet<string> IdsOf(IEnumerable<SafetyElementCatalogEntry> pieces)
            => new HashSet<string>(
                pieces.Where(piece => !string.IsNullOrWhiteSpace(piece?.Id)).Select(piece => piece.Id), StringComparer.OrdinalIgnoreCase);

        // A stored value the domain does not admit is a SENTINEL, as the drawing already reads it: the fallback of the family governs.
        private static double Governing(LinkedPropertyDomain domain, SelectiveLinkedTarget.Family family, double? raw)
            => raw.HasValue && LinkedPropertyDomains.Accepts(domain, raw.Value) ? raw.Value : family.Fallback;
    }
}
