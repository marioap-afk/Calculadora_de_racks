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
            => row.Target switch
            {
                SelectiveLinkedTarget.Place place => LocationOf(row, place.At, authored != null && place.At is { } at && SelectivePlaces.Exists(authored, at)),
                SelectiveLinkedTarget.FamilyPlace element => ElementOf(row, element.At,
                    LocationOf(row, authored == null ? null : authored.SafetySelections?.Select(selection => selection?.ElementId) ?? NoIds, context),
                    authored != null && element.At is { } at && SelectivePlaces.Exists(authored, at)),
                _ => LocationOf(row, authored == null ? null : authored.SafetySelections?.Select(selection => selection?.ElementId) ?? NoIds, context),
            };

        internal static SelectiveLinkedLocation Locate(
            SelectiveLinkedPropertyDescriptor row, SelectivePalletDesign design, SelectiveLinkedContext context)
            => row.Target switch
            {
                SelectiveLinkedTarget.Place place => LocationOf(row, place.At, design != null && place.At is { } at && SelectivePlaces.Exists(design, at)),
                SelectiveLinkedTarget.FamilyPlace element => ElementOf(row, element.At,
                    LocationOf(row, design?.SafetySelections.Select(selection => selection?.ElementId), context),
                    design != null && element.At is { } at && SelectivePlaces.Exists(design, at)),
                _ => LocationOf(row, design?.SafetySelections.Select(selection => selection?.ElementId), context),
            };

        /// <summary>The stored value exactly as it was persisted; null when it is not there.</summary>
        internal static double? Raw(
            SelectiveLinkedPropertyDescriptor row, SelectivePalletDesignDocument authored, SelectiveLinkedContext context)
            => row.Target switch
            {
                SelectiveLinkedTarget.Rack rack => rack.ReadAuthored(authored),
                SelectiveLinkedTarget.Family family when Locate(row, authored, context).Index is >= 0 and var index
                    => family.ReadAuthored(authored.SafetySelections[index], FondosOf(authored)),
                SelectiveLinkedTarget.Place { At: { } at } place when SelectivePlaces.Exists(authored, at) => place.ReadAuthored(authored, at),
                SelectiveLinkedTarget.FamilyPlace { At: { } at } element when Locate(row, authored, context).Index is >= 0 and var index
                    => StoredAt(at, authored, context) is { } held ? element.ReadAuthored(authored.SafetySelections[index], held) : 1.0,
                _ => null,
            };

        /// <summary>The same over a design.</summary>
        internal static double? Raw(SelectiveLinkedPropertyDescriptor row, SelectivePalletDesign design, SelectiveLinkedContext context)
            => row.Target switch
            {
                SelectiveLinkedTarget.Rack rack => rack.ReadEffective(design),
                SelectiveLinkedTarget.Family family when Locate(row, design, context).Index is >= 0 and var index
                    => family.ReadEffective(design.SafetySelections[index], FondosOf(design)),
                SelectiveLinkedTarget.Place { At: { } at } place when SelectivePlaces.Exists(design, at) => place.ReadEffective(design, at),
                SelectiveLinkedTarget.FamilyPlace { At: { } at } element when Locate(row, design, context).Index is >= 0 and var index
                    => StoredAt(at, design, context) is { } held ? element.ReadEffective(design.SafetySelections[index], held) : 1.0,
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
                    => Governing(row.Domain, family, family.ReadAuthored(authored.SafetySelections[index], FondosOf(authored))),
                SelectiveLinkedTarget.Place { At: { } at } place when SelectivePlaces.Exists(authored, at) => Governing(place, place.ReadAuthored(authored, at)),
                SelectiveLinkedTarget.FamilyPlace { At: { } at } element when Locate(row, authored, context).Index is >= 0 and var index
                    => StoredAt(at, authored, context) is { } held ? element.ReadAuthored(authored.SafetySelections[index], held) : 1.0,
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
                    => Governing(row.Domain, family, family.ReadEffective(design.SafetySelections[index], FondosOf(design))),
                SelectiveLinkedTarget.Place { At: { } at } place when SelectivePlaces.Exists(design, at) => Governing(place, place.ReadEffective(design, at)),
                SelectiveLinkedTarget.FamilyPlace { At: { } at } element when Locate(row, design, context).Index is >= 0 and var index
                    => StoredAt(at, design, context) is { } held ? element.ReadEffective(design.SafetySelections[index], held) : 1.0,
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

            if (row.Target is SelectiveLinkedTarget.Family family) family.WriteAuthored(authored.SafetySelections[location.Index], FondosOf(authored), value);
            else if (row.Target is SelectiveLinkedTarget.Place place) place.WriteAuthored(authored, place.At.Value, Stored(place, value));
            else if (row.Target is SelectiveLinkedTarget.FamilyPlace element)
            {
                if (StoredAt(element.At.Value, authored, context) is { } held) element.WriteAuthored(authored.SafetySelections[location.Index], held, value.Value);
            }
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

            if (row.Target is SelectiveLinkedTarget.Family family) family.WriteEffective(design.SafetySelections[location.Index], FondosOf(design), value);
            else if (row.Target is SelectiveLinkedTarget.Place place) place.WriteEffective(design, place.At.Value, Stored(place, value));
            else if (row.Target is SelectiveLinkedTarget.FamilyPlace element)
            {
                if (StoredAt(element.At.Value, design, context) is { } held) element.WriteEffective(design.SafetySelections[location.Index], held, value);
            }
            else ((SelectiveLinkedTarget.Rack)row.Target).WriteEffective(design, value);

            // A larguero takes a peralte it admits, as the list of the cell does by hand (I-74 Lote 07, ADR-0059 §5).
            if (IsFrontBeam(row) && row.Target is SelectiveLinkedTarget.Place { At: { } beamAt }
                && SelectivePlaces.Cell(design, beamAt) is { } cell)
            {
                if (SelectiveChoiceOffers.PeralteFor(context.Products, cell.BeamId, cell.BeamPeralte) is { } peralte) cell.BeamPeralte = peralte;

                // I-74 Lote 12: a back larguero equal to the new front one is none of its own, as the list does by hand (PutBeam).
                cell.BackBeamId = SelectiveBackBeam.Own(cell.BackBeamId, cell.BeamId);
            }

            return true;
        }

        /// <summary>
        /// I-74 Lote 07 (re-revisión, A): a larguero that becomes a literal keeps the peralte its cell has in <paramref name="effective"/>,
        /// the one its variable made it take; nothing for any other row.
        /// </summary>
        internal static void KeepPeralte(SelectiveLinkedPropertyDescriptor row, SelectivePalletDesignDocument authored, SelectivePalletDesign effective)
        {
            if (IsFrontBeam(row) && row.Target is SelectiveLinkedTarget.Place { At: { } at }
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
            // I-74 Lote 13 (revisión independiente, hallazgo 1): a peralte kept in the document governs again too, and the larguero of its cell
            // may have changed by hand meanwhile: one it does not admit goes to the first one it admits, as the list does by hand.
            if ((IsFrontBeam(row) || SelectivePlace.BaseOf(row.PropertyId) == SelectiveElementMeasures.BeamPeralte)
                && row.Target is SelectiveLinkedTarget.Place { At: { } at }
                && SelectivePlaces.Cell(authored, at) is { } cell
                && SelectiveChoiceOffers.PeralteFor(context.Products, cell.BeamId, cell.BeamPeralte) is { } peralte)
            {
                cell.BeamPeralte = peralte;
            }
        }

        /// <summary>
        /// I-74 Lote 13: why the peralte of the larguero of a cell, the one <paramref name="row"/> wrote in <paramref name="design"/>, does not
        /// go: its larguero must admit it in the catalog and its back larguero hold with it, as the list does by hand. Judged once every value
        /// is in. Null for any other row, or when it goes.
        /// </summary>
        internal static string PeralteRefusal(SelectiveLinkedPropertyDescriptor row, SelectivePalletDesign design, SelectiveLinkedContext context)
        {
            if (row?.Target is not SelectiveLinkedTarget.Place { At: { } at } || at.Kind != SelectivePlaceKind.Cell) return null;
            if (SelectivePlace.BaseOf(row.PropertyId) != SelectiveElementMeasures.BeamPeralte) return null;
            if (SelectivePlaces.Cell(design, at) is not { } cell || context.Products == null) return null;
            var beam = context.Products.BeamProfiles?.FirstOrDefault(entry => ChoiceCodes.Same(entry?.Id, cell.BeamId));
            var allowed = PeralteList.Parse(beam?.Peraltes);
            var shown = cell.BeamPeralte.ToString("0.###", CultureInfo.InvariantCulture);
            string refusal = allowed.Count == 0 ? "el larguero «" + cell.BeamId?.Trim() + "» no tiene peraltes en el catálogo"
                : !allowed.Any(peralte => peralte.ToString("0.###", CultureInfo.InvariantCulture) == shown)
                    ? "el larguero «" + cell.BeamId?.Trim() + "» no admite un peralte de " + shown + " in en el catálogo"
                    : BackPeralteRefusal(context.Products, SelectiveBackBeam.Own(cell.BackBeamId, cell.BeamId), cell.BeamId, cell.BeamPeralte);
            return refusal == null ? null : "«" + row.Text.Title + "»: " + refusal;
        }

        // I-74 Lote 13 (revisión independiente, hallazgo 2): the back larguero of the cell only speaks of the peralte. One that does not have the
        // ménsula of the front one is drawn as the front one, as a larguero of a variable leaves it (Lote 12, §5): that is not the peralte's.
        private static string BackPeralteRefusal(RackCatalog products, string own, string front, double peralte)
            => own != null && SelectiveBackBeam.HasFrontMensula(products, own, front)
               && SelectiveBackBeam.Refusal(products, own, front, peralte) is { } back
                ? char.ToLowerInvariant(back[0]) + back.Substring(1).TrimEnd('.')
                : null;

        /// <summary>
        /// I-74 Lote 12: why <paramref name="row"/>, the larguero or the back larguero of a cell, is not linked while a variable governs the
        /// other one of the same cell: the back one is judged against the front one, and the front one kept in the rack is the one it had
        /// before its variable, so the two together could not be judged. Null for any other row, or when the other one is not linked.
        /// </summary>
        internal static string BothLinkedRefusal(SelectiveLinkedPropertyDescriptor row, Func<PropertyId, bool> isLinked)
        {
            if (row?.Target is not SelectiveLinkedTarget.Place { At: { } at } || at.Kind != SelectivePlaceKind.Cell) return null;
            var measure = SelectivePlace.BaseOf(row.PropertyId);
            if (measure == SelectiveChoiceProperties.BackBeam && isLinked(at.Of(SelectiveChoiceProperties.Beam)))
                return "«" + row.Text.Title + "»: no se vincula mientras una variable gobierna el larguero de adelante de esa celda; desvincula uno de los dos";
            if (measure == SelectiveChoiceProperties.Beam && isLinked(at.Of(SelectiveChoiceProperties.BackBeam)))
                return "«" + row.Text.Title + "»: no se vincula mientras una variable gobierna el larguero trasero de esa celda; desvincula uno de los dos";
            return null;
        }

        // The larguero of a cell, not its back one (I-74 Lote 12: both are of the list «Larguero»; only the front one moves the peralte).
        private static bool IsFrontBeam(SelectiveLinkedPropertyDescriptor row)
            => row.VariableType == VariableType.ChoiceBeam && SelectivePlace.BaseOf(row.PropertyId) == SelectiveChoiceProperties.Beam;

        /// <summary>
        /// I-74 Lote 12: why the cell of a larguero or a back larguero that <paramref name="row"/> wrote in <paramref name="design"/> cannot
        /// keep its back larguero: it must hold with the front one and its peralte, as the list does by hand (I-75). Judged once every value is
        /// in. Null for any other row, or when it holds.
        /// </summary>
        internal static string BackBeamRefusal(SelectiveLinkedPropertyDescriptor row, SelectivePalletDesign design, SelectiveLinkedContext context)
        {
            if (row?.Target is not SelectiveLinkedTarget.Place { At: { } at } || at.Kind != SelectivePlaceKind.Cell) return null;
            var measure = SelectivePlace.BaseOf(row.PropertyId);
            if (measure != SelectiveChoiceProperties.Beam && measure != SelectiveChoiceProperties.BackBeam) return null;
            if (SelectivePlaces.Cell(design, at) is not { } cell) return null;
            var own = SelectiveBackBeam.Own(cell.BackBeamId, cell.BeamId);
            var refusal = SelectiveBackBeam.Refusal(context.Products, own, cell.BeamId, cell.BeamPeralte);
            return refusal == null ? null : "«" + row.Text.Title + "»: " + char.ToLowerInvariant(refusal[0]) + refusal.Substring(1).TrimEnd('.');
        }

        private static int FondosOf(SelectivePalletDesignDocument authored) => Math.Max(1, authored.DepthCount ?? 1);

        private static int FondosOf(SelectivePalletDesign design) => Math.Max(1, design.DepthCount);

        // Where the family keeps an element (I-74 Lote 18): a level of the desviador at a post, in the column of that post in its grid; null when
        // the grid has none, and then nothing is off there. Any other element, where it says.
        private static SelectivePlace? StoredAt(SelectivePlace at, SelectivePalletDesign design, SelectiveLinkedContext context)
            => at.Kind != SelectivePlaceKind.PostLevel ? at : SelectiveDesviadorColumns.KeyOf(design, context.Products, at.A) is int key ? at with { A = key } : null;

        private static SelectivePlace? StoredAt(SelectivePlace at, SelectivePalletDesignDocument authored, SelectiveLinkedContext context)
            => at.Kind != SelectivePlaceKind.PostLevel ? at : SelectiveDesviadorColumns.KeyOf(authored, context.Products, at.A) is int key ? at with { A = key } : null;

        /// <summary>
        /// I-74 Lote 18: why <paramref name="design"/> does not take from a link the option <paramref name="value"/> of a field that judges it
        /// itself (<see cref="SelectiveLinkedPropertyDescriptor.Refuses"/>); null when it does, and for any other row. What the rack already had
        /// is not asked: it goes back as it was.
        /// </summary>
        internal static string LinkRefusal(SelectiveLinkedPropertyDescriptor row, SelectivePalletDesign design, double value, SelectiveLinkedContext context)
            => row.Refuses != null && LocateFamily(row, design, context).Index is >= 0 and var index
               && row.Refuses(design.SafetySelections[index], FondosOf(design), value) is { } refusal
                ? "«" + (row.Text?.Title ?? row.PropertyId.ToString()) + "»: " + refusal.TrimEnd('.')
                : null;

        // A choice writes only an option its rack takes (I-74 Lote 07, ADR-0059 §5): a variant of another family would make the rack lose the
        // one it has, so nothing of a choice is written before this says yes. Null for any other row.
        private static string ChoiceRefusal(SelectiveLinkedPropertyDescriptor row, FrameConstruction construction, double? value, SelectiveLinkedContext context)
            => row.Domain == LinkedPropertyDomain.Choice && row.Refuses == null
               && SelectiveChoiceOffers.Refusal(row.VariableType, context.Products, construction, value) is { } refusal
                ? "«" + (row.Text?.Title ?? row.PropertyId.ToString()) + "»: " + refusal
                : null;

        /// <summary>
        /// Exactly the same value of every row in both designs, the measures of each element included (I-74 Lote 04, ADR-0056): another
        /// element, or the same one with another number, is another value.
        /// </summary>
        internal static bool SameValues(SelectivePalletDesign a, SelectivePalletDesign b, SelectiveLinkedContext context)
            => context.Properties.Ordered().All(row => Value(row, a, context).Equals(Value(row, b, context)))
               && context.Properties.OfElements().All(row =>
               {
                   var places = SelectivePlaces.All(a, row.ElementKind.Value).ToList();
                   if (!places.SequenceEqual(SelectivePlaces.All(b, row.ElementKind.Value))) return false;
                   // I-74 Lote 18: the columns of the desviador are the same in both (one of another structure went out above), so its marks are
                   // compared as they are kept.
                   if (row.ElementKind == SelectivePlaceKind.PostLevel) return MarksOf(row, a, context).SetEquals(MarksOf(row, b, context));
                   if (row.Target is SelectiveLinkedTarget.Place element)
                       return places.All(at => Governing(element, element.ReadEffective(a, at)).Equals(Governing(element, element.ReadEffective(b, at))));

                   // I-74 Lote 09 (ADR-0062): an element of a family is read through its family, which one of the two may not have.
                   return places.All(at => Value(row.AtPlace(at), a, context).Equals(Value(row.AtPlace(at), b, context)));
               });

        private static HashSet<(int, int)> MarksOf(SelectiveLinkedPropertyDescriptor row, SelectivePalletDesign design, SelectiveLinkedContext context)
            => new HashSet<(int, int)>(LocateFamily(row, design, context).Index is >= 0 and var index
                ? design.SafetySelections[index].DesviadorOffCells.Where(cell => cell != null).Select(cell => (cell.Frente, cell.Level))
                : Enumerable.Empty<(int, int)>());

        private static readonly string[] NoIds = new string[0];

        // An element is there or it is not: nothing about it is uncertain, and the products have no say.
        private static SelectiveLinkedLocation LocationOf(SelectiveLinkedPropertyDescriptor row, SelectivePlace? at, bool exists)
            => exists ? new SelectiveLinkedLocation(SelectiveLinkedTargetState.Present, -1, null, null)
                : new SelectiveLinkedLocation(SelectiveLinkedTargetState.Absent, -1, null,
                    "El vínculo de «" + (row.Text?.Title ?? row.PropertyId.ToString()) + "» no tiene a qué aplicarse: "
                    + (at?.Missing ?? "no dice de qué elemento es"));

        /// <summary>
        /// The family of an element of a family, without asking for the element (I-74 Lote 09, ADR-0062 §2): the draft of the window holds its
        /// structure apart from its safety, and asks for the element itself.
        /// </summary>
        internal static SelectiveLinkedLocation LocateFamily(SelectiveLinkedPropertyDescriptor row, SelectivePalletDesign design, SelectiveLinkedContext context)
            => LocationOf(row, design?.SafetySelections.Select(selection => selection?.ElementId), context);

        /// <summary>
        /// The value of an element of a family in the selection that governs, the element asked by its caller (<see cref="LocateFamily"/>);
        /// null when no selection governs. <paramref name="held"/> is where the family keeps it, when the caller knows it is another place than
        /// the one it says (the column of a post in the grid of the desviador, I-74 Lote 18).
        /// </summary>
        internal static double? InFamily(SelectiveLinkedPropertyDescriptor row, SelectivePalletDesign design, SelectiveLinkedContext context, SelectivePlace? held = null)
            => row.Target is SelectiveLinkedTarget.FamilyPlace { At: { } at } element && Governing(row, design, context) is int index
                ? element.ReadEffective(design.SafetySelections[index], held ?? at)
                : null;

        // The selection that governs: the family is there and only once (two of them, or an unknown piece before it, govern nothing).
        private static int? Governing(SelectiveLinkedPropertyDescriptor row, SelectivePalletDesign design, SelectiveLinkedContext context)
            => LocateFamily(row, design, context) is { State: SelectiveLinkedTargetState.Present, Index: >= 0 and var index } ? index : null;

        /// <summary>Writes <see cref="InFamily"/>; false when no selection governs.</summary>
        internal static bool WriteInFamily(
            SelectiveLinkedPropertyDescriptor row, SelectivePalletDesign design, double value, SelectiveLinkedContext context, SelectivePlace? held = null)
        {
            if (row.Target is not SelectiveLinkedTarget.FamilyPlace { At: { } at } element || Governing(row, design, context) is not int index)
                return false;
            element.WriteEffective(design.SafetySelections[index], held ?? at, value);
            return true;
        }

        // I-74 Lote 09 (ADR-0062 §2): an element of a family is there when its family is, and then when the rack has the element. Without
        // the element there is no selection to write in.
        private static SelectiveLinkedLocation ElementOf(SelectiveLinkedPropertyDescriptor row, SelectivePlace? at, SelectiveLinkedLocation family, bool exists)
            => family.State != SelectiveLinkedTargetState.Present || exists ? family : LocationOf(row, at, false);

        // The empty field of an optional measure is null where it is stored, and 0 here: the number no link can give.
        private static double? Stored(SelectiveLinkedTarget.Place place, double? value) => place.EmptyIsAutomatic && !(value > 0.0) ? null : value;

        private static double? Governing(SelectiveLinkedTarget.Place place, double? raw) => place.EmptyIsAutomatic ? Stored(place, raw) ?? 0.0 : raw;

        // Which selection governs is said by the products, with the families of SelectiveSafetyFamilies (the first one wins, as everywhere). A
        // piece they do not know could be of the family, so before the one that governs (or anywhere when none does) nothing is certain.
        // ids are the ElementId of each selection in its order; null when there is no rack to look at.
        private static SelectiveLinkedLocation LocationOf(SelectiveLinkedPropertyDescriptor row, IEnumerable<string> ids, SelectiveLinkedContext context)
        {
            (string Type, string Noun, string Plural, bool Feminine)? owner = row.Target switch
            {
                SelectiveLinkedTarget.Family whole => (whole.Type, whole.Noun, whole.Plural, whole.Feminine),
                SelectiveLinkedTarget.FamilyPlace element => (element.Type, element.Noun, element.Plural, element.Feminine), // ADR-0062 §2
                _ => null,
            };
            if (owner is not { } family)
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
