using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using RackCad.Application.Catalogs;
using RackCad.Application.Persistence;
using RackCad.Application.Systems.Selective;
using RackCad.Domain.RackFrames;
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
            => row.Target is SelectiveLinkedTarget.Place place
                ? LocationOf(row, place, authored != null && place.At is { } at && SelectivePlaces.Exists(authored, at))
                : LocationOf(row, authored == null ? null : authored.SafetySelections?.Select(selection => selection?.ElementId) ?? NoIds, context);

        internal static SelectiveLinkedLocation Locate(
            SelectiveLinkedPropertyDescriptor row, SelectivePalletDesign design, SelectiveLinkedContext context)
            => row.Target is SelectiveLinkedTarget.Place place
                ? LocationOf(row, place, design != null && place.At is { } at && SelectivePlaces.Exists(design, at))
                : LocationOf(row, design?.SafetySelections.Select(selection => selection?.ElementId), context);

        /// <summary>The stored value exactly as it was persisted; null when it is not there.</summary>
        internal static double? Raw(
            SelectiveLinkedPropertyDescriptor row, SelectivePalletDesignDocument authored, SelectiveLinkedContext context)
            => row.Target switch
            {
                SelectiveLinkedTarget.Rack rack => rack.ReadAuthored(authored),
                SelectiveLinkedTarget.Family family when Locate(row, authored, context).Index is >= 0 and var index
                    => family.ReadAuthored(authored.SafetySelections[index]),
                SelectiveLinkedTarget.Place { At: { } at } place when SelectivePlaces.Exists(authored, at) => place.ReadAuthored(authored, at),
                _ => null,
            };

        /// <summary>The same over a design.</summary>
        internal static double? Raw(SelectiveLinkedPropertyDescriptor row, SelectivePalletDesign design, SelectiveLinkedContext context)
            => row.Target switch
            {
                SelectiveLinkedTarget.Rack rack => rack.ReadEffective(design),
                SelectiveLinkedTarget.Family family when Locate(row, design, context).Index is >= 0 and var index
                    => family.ReadEffective(design.SafetySelections[index]),
                SelectiveLinkedTarget.Place { At: { } at } place when SelectivePlaces.Exists(design, at) => place.ReadEffective(design, at),
                _ => null,
            };

        /// <summary>
        /// The value that governs: the stored one, or the fallback of the family when the domain does not admit it. The empty field of an
        /// optional measure is 0, the number that says «automatic» (I-74 Lote 04, ADR-0056).
        /// </summary>
        internal static double? Value(
            SelectiveLinkedPropertyDescriptor row, SelectivePalletDesignDocument authored, SelectiveLinkedContext context)
            => row.Target switch
            {
                SelectiveLinkedTarget.Rack rack => rack.ReadAuthored(authored),
                SelectiveLinkedTarget.Family family when Locate(row, authored, context).Index is >= 0 and var index
                    => Governing(row.Domain, family, family.ReadAuthored(authored.SafetySelections[index])),
                SelectiveLinkedTarget.Place { At: { } at } place when SelectivePlaces.Exists(authored, at) => Governing(place, place.ReadAuthored(authored, at)),
                _ => null,
            };

        /// <summary>The stored field of an optional measure is empty: with no link it is automatic, and 0 is not a number to show (Lote 04).</summary>
        internal static bool IsEmpty(PropertyId property, SelectivePalletDesignDocument authored, SelectiveLinkedContext context)
            => context.Properties.TryGetDescriptor(property, out var row) && row.EmptyIsAutomatic && Value(row, authored, context) == 0.0;

        /// <summary>The same over a design.</summary>
        internal static double? Value(SelectiveLinkedPropertyDescriptor row, SelectivePalletDesign design, SelectiveLinkedContext context)
            => row.Target switch
            {
                SelectiveLinkedTarget.Rack rack => rack.ReadEffective(design),
                SelectiveLinkedTarget.Family family when Locate(row, design, context).Index is >= 0 and var index
                    => Governing(row.Domain, family, family.ReadEffective(design.SafetySelections[index])),
                SelectiveLinkedTarget.Place { At: { } at } place when SelectivePlaces.Exists(design, at) => Governing(place, place.ReadEffective(design, at)),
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
            if (ChoiceRefusal(row, authored.HeaderConstruction ?? FrameConstruction.Formed, value, context) is { } refusal)
            {
                problem = refusal;
                return false;
            }

            if (row.Target is SelectiveLinkedTarget.Family family) family.WriteAuthored(authored.SafetySelections[location.Index], value);
            else if (row.Target is SelectiveLinkedTarget.Place place) place.WriteAuthored(authored, place.At.Value, Stored(place, value));
            else ((SelectiveLinkedTarget.Rack)row.Target).WriteAuthored(authored, value.Value);

            // The literal of a larguero kept here is the one the cell had before its variable: its peralte is the cell's own, not linked, and
            // it is not touched (revisión única de I-74 Lote 07, hallazgo 1). Only the value a variable gives takes a peralte it admits,
            // over the design, below.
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
            if (ChoiceRefusal(row, design.HeaderConstruction, value, context) is { } refusal)
            {
                problem = refusal;
                return false;
            }

            if (row.Target is SelectiveLinkedTarget.Family family) family.WriteEffective(design.SafetySelections[location.Index], value);
            else if (row.Target is SelectiveLinkedTarget.Place place) place.WriteEffective(design, place.At.Value, Stored(place, value));
            else ((SelectiveLinkedTarget.Rack)row.Target).WriteEffective(design, value);

            // A larguero takes a peralte it admits, as the list of the cell does by hand (I-74 Lote 07, ADR-0059 §5).
            if (row.VariableType == VariableType.ChoiceBeam && row.Target is SelectiveLinkedTarget.Place { At: { } beamAt }
                && SelectivePlaces.Cell(design, beamAt) is { } cell
                && SelectiveChoiceOffers.PeralteFor(context.Products, cell.BeamId, cell.BeamPeralte) is { } peralte)
            {
                cell.BeamPeralte = peralte;
            }

            return true;
        }

        /// <summary>
        /// I-74 Lote 07 (re-revisión, A): a larguero that becomes a literal keeps the peralte its cell has in <paramref name="effective"/>,
        /// the one its variable made it take; nothing for any other row.
        /// </summary>
        internal static void KeepPeralte(SelectiveLinkedPropertyDescriptor row, SelectivePalletDesignDocument authored, SelectivePalletDesign effective)
        {
            if (row.VariableType == VariableType.ChoiceBeam && row.Target is SelectiveLinkedTarget.Place { At: { } at }
                && SelectivePlaces.Cell(authored, at) is { } cell && SelectivePlaces.Cell(effective, at) is { } drawn)
            {
                cell.BeamPeralte = drawn.BeamPeralte;
            }
        }

        /// <summary>
        /// I-74 Lote 07 (re-revisión, A): the larguero kept in the document governs again (its link is repaired away), with a peralte it
        /// admits, as the list of the cell does by hand; nothing for any other row.
        /// </summary>
        internal static void AdmitPeralte(SelectiveLinkedPropertyDescriptor row, SelectivePalletDesignDocument authored, SelectiveLinkedContext context)
        {
            if (row.VariableType == VariableType.ChoiceBeam && row.Target is SelectiveLinkedTarget.Place { At: { } at }
                && SelectivePlaces.Cell(authored, at) is { } cell
                && SelectiveChoiceOffers.PeralteFor(context.Products, cell.BeamId, cell.BeamPeralte) is { } peralte)
            {
                cell.BeamPeralte = peralte;
            }
        }

        // A choice writes only an option its rack takes (I-74 Lote 07, ADR-0059 §5): a variant of another family would make the rack lose the
        // one it has, so nothing of a choice is written before this says yes. Null for any other row.
        private static string ChoiceRefusal(SelectiveLinkedPropertyDescriptor row, FrameConstruction construction, double? value, SelectiveLinkedContext context)
            => row.Domain == LinkedPropertyDomain.Choice
               && SelectiveChoiceOffers.Refusal(row.VariableType, context.Products, construction, value) is { } refusal
                ? "«" + (row.Text?.Title ?? row.PropertyId.ToString()) + "»: " + refusal
                : null;

        /// <summary>
        /// Exactly the same value of every row in both designs, the measures of each element included (I-74 Lote 04, ADR-0056): another
        /// element, or the same one with another number, is another value.
        /// </summary>
        internal static bool SameValues(SelectivePalletDesign a, SelectivePalletDesign b, SelectiveLinkedContext context)
            => context.Properties.Ordered().All(row => Value(row, a, context).Equals(Value(row, b, context)))
               && context.Properties.OfElements().Select(row => (SelectiveLinkedTarget.Place)row.Target).All(row =>
               {
                   var places = SelectivePlaces.All(a, row.Kind).ToList();
                   return places.SequenceEqual(SelectivePlaces.All(b, row.Kind))
                          && places.All(at => Governing(row, row.ReadEffective(a, at)).Equals(Governing(row, row.ReadEffective(b, at))));
               });

        private static readonly string[] NoIds = new string[0];

        // An element is there or it is not: nothing about it is uncertain, and the products have no say.
        private static SelectiveLinkedLocation LocationOf(SelectiveLinkedPropertyDescriptor row, SelectiveLinkedTarget.Place place, bool exists)
            => exists ? new SelectiveLinkedLocation(SelectiveLinkedTargetState.Present, -1, null, null)
                : new SelectiveLinkedLocation(SelectiveLinkedTargetState.Absent, -1, null,
                    "El vínculo de «" + (row.Text?.Title ?? row.PropertyId.ToString()) + "» no tiene a qué aplicarse: "
                    + (place.At?.Missing ?? "no dice de qué elemento es"));

        // The empty field of an optional measure is null where it is stored, and 0 here: the number no link can give.
        private static double? Stored(SelectiveLinkedTarget.Place place, double? value) => place.EmptyIsAutomatic && !(value > 0.0) ? null : value;

        private static double? Governing(SelectiveLinkedTarget.Place place, double? raw) => place.EmptyIsAutomatic ? Stored(place, raw) ?? 0.0 : raw;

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
