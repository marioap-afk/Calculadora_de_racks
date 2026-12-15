using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;
using RackCad.Application.ProjectVariables;

namespace RackCad.Application.Systems.Selective
{
    /// <summary>
    /// What one opening observed of ONE linked property (I-74, Proposal V5 §6.1): its state (the source by identity — a
    /// <see cref="VariableId"/> or a bound tree — and the authored literal), its effective value, the full double, and what it applies
    /// to (I-74 Lote 03, Proposal V3 §6.1). No names, no text, no dependencies: a rename that keeps the <see cref="VariableId"/> is not a
    /// change. With nothing it can apply to, the state is <see cref="LinkedPropertyEditState.Absent"/> and there is no effective value.
    /// </summary>
    public sealed record SelectiveObservedProperty(LinkedPropertyEditState State, double? Effective)
    {
        /// <summary>What the row applies to: the rack, one element, none, or it cannot be known. Not its place: another piece before it changes nothing.</summary>
        internal (SelectiveLinkedTargetState State, string ElementId) Target { get; init; } = (SelectiveLinkedTargetState.Present, null);
    }

    /// <summary>
    /// What a Selectivo was, for every property of the catalogue, when it was opened (I-74, Proposal V5 §6.1): the base the window
    /// compares the drawing against before it writes, so a binding or a value that changed in between is not overwritten in silence.
    ///
    /// <para>
    /// Immutable in depth: the entries are copied once, their states are immutable values, and nothing hands out a mutable view. It is
    /// produced by ONE pure function, <see cref="Observe"/>, over <see cref="SelectiveEditorOpen"/>, and never from the state of a draft
    /// (loading a draft normalises a structural rack, so a draft is not what the drawing holds). Equality is by value, exact.
    /// </para>
    /// </summary>
    public sealed class SelectiveOpeningObservation : IEquatable<SelectiveOpeningObservation>
    {
        private readonly IReadOnlyDictionary<PropertyId, SelectiveObservedProperty> _byProperty;

        private SelectiveOpeningObservation(IReadOnlyList<KeyValuePair<PropertyId, SelectiveObservedProperty>> entries)
        {
            _byProperty = new ReadOnlyDictionary<PropertyId, SelectiveObservedProperty>(
                entries.ToDictionary(pair => pair.Key, pair => pair.Value));
            Properties = new ReadOnlyCollection<PropertyId>(entries.Select(pair => pair.Key).ToList());
        }

        /// <summary>The observed properties, ordered as the catalogue orders them (Ordinal by id).</summary>
        public IReadOnlyList<PropertyId> Properties { get; }

        /// <summary>What was observed of <paramref name="property"/>; false when the observation has no entry for it.</summary>
        public bool TryGet(PropertyId property, out SelectiveObservedProperty observed) => _byProperty.TryGetValue(property, out observed);

        public static SelectiveOpeningObservation Observe(SelectiveEditorOpenResult open) => Observe(open, SelectiveLinkedContext.WithoutProducts);

        /// <summary>
        /// THE observation of an opening: one entry for EVERY row of the context, with the committed state the opening read, its value in
        /// <c>open.Design</c> and its target there; the measure of an element, only when it is linked (I-74 Lote 04, ADR-0056). Null when
        /// the opening did not open: there is nothing observed.
        /// </summary>
        public static SelectiveOpeningObservation Observe(SelectiveEditorOpenResult open, SelectiveLinkedContext context)
        {
            if (open == null)
            {
                throw new ArgumentNullException(nameof(open));
            }

            if (!open.IsOpen || open.Design == null)
            {
                return null;
            }

            var entries = new List<KeyValuePair<PropertyId, SelectiveObservedProperty>>();
            foreach (var descriptor in context.Properties.RowsFor(open.LinkedPropertyStates.Keys.Select(property => property.Value)))
            {
                var at = SelectiveLinkedValues.Locate(descriptor, open.Design, context);
                var observed = new SelectiveObservedProperty(LinkedPropertyEditState.Absent, null) { Target = (at.State, null) };
                if (at.State == SelectiveLinkedTargetState.Present)
                {
                    if (!open.LinkedPropertyStates.TryGetValue(descriptor.PropertyId, out var state) || state == null) continue; // opened with other rows
                    observed = new SelectiveObservedProperty(state, SelectiveLinkedValues.Value(descriptor, open.Design, context)) { Target = (at.State, at.ElementId) };
                }

                entries.Add(new KeyValuePair<PropertyId, SelectiveObservedProperty>(descriptor.PropertyId, observed));
            }

            return new SelectiveOpeningObservation(entries);
        }

        public bool Equals(SelectiveOpeningObservation other)
        {
            if (other == null || other.Properties.Count != Properties.Count)
            {
                return false;
            }

            foreach (var property in Properties)
            {
                if (!other.TryGet(property, out var observed) || !Equals(observed, _byProperty[property]))
                {
                    return false;
                }
            }

            return true;
        }

        public override bool Equals(object obj) => Equals(obj as SelectiveOpeningObservation);

        public override int GetHashCode()
        {
            var hash = 17;
            foreach (var property in Properties)
            {
                hash = unchecked(hash * 31 + property.GetHashCode());
                hash = unchecked(hash * 31 + _byProperty[property].GetHashCode());
            }

            return hash;
        }
    }
}
