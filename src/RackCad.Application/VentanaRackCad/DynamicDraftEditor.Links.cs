using System;
using System.Collections.Generic;
using System.Linq;
using RackCad.Application.ProjectVariables;
using RackCad.Application.Systems.Dynamic;
using RackCad.Application.Systems.Selective;
using RackCad.Domain.Systems.Dynamic;

namespace RackCad.Application.VentanaRackCad
{
    /// <summary>
    /// The fields governed by a project variable, in the draft of a Dinámico (I-74 Lotes 15 and 16, ADR-0064). Each element (a front, a
    /// cell) has its own link, by its position (ADR-0056): the link leaves with its element, and an element that appears is born with a number.
    /// The number of the draft is always the one its link gives. A change that would leave a linked element with another number is not composed:
    /// the reason says what governs it and the two ways out. A write through the linked field itself is the one that changes or takes the link.
    /// </summary>
    public sealed partial class DynamicDraftEditor
    {
        private sealed record Link(LinkedPropertySource Source, double Value, string Variable);

        private readonly Dictionary<PropertyId, Link> _links = new Dictionary<PropertyId, Link>();

        // The links this version cannot read, as the design has them. They are never dropped and never judged here: whoever opens or redraws the
        // rack resolves them before (DynamicEffectiveDesign), and that refuses the rack with its reason.
        private readonly Dictionary<string, string> _unreadLinks = new Dictionary<string, string>(StringComparer.Ordinal);

        /// <summary>What the links of the draft are at a moment; <see cref="RestoreLinks"/> gives them back.</summary>
        public sealed class LinksSnapshot
        {
            internal LinksSnapshot(object links) => Links = links;

            internal object Links { get; }
        }

        public LinksSnapshot SnapshotLinks() => new LinksSnapshot(new Dictionary<PropertyId, Link>(_links));

        public void RestoreLinks(LinksSnapshot snapshot)
        {
            if (snapshot?.Links is not Dictionary<PropertyId, Link> links) return;
            _links.Clear();
            foreach (var pair in links) _links[pair.Key] = pair.Value;
        }

        /// <summary>True when a project variable or a formula governs that element.</summary>
        public bool IsLinked(PropertyId element) => _links.ContainsKey(element);

        /// <summary>The elements a variable or a formula governs now.</summary>
        public IReadOnlyCollection<PropertyId> LinkedElements => _links.Keys;

        /// <summary>How the window calls a variable, for a link the draft does not know the name of: one that was just made.</summary>
        public Func<VariableId, string> VariableName { get; set; }

        /// <summary>What the variable of that element is called; null when it has none or its name is not known.</summary>
        public string VariableOf(PropertyId element) => _links.TryGetValue(element, out var link) ? NameOf(link) : null;

        private string NameOf(Link link)
            => !string.IsNullOrWhiteSpace(link.Variable) ? link.Variable
                : link.Source.Kind == LinkedPropertySourceKind.ProjectVariableReference ? VariableName?.Invoke(link.Source.VariableId) : null;

        /// <summary>The number the draft has there; null when the rack has no such element.</summary>
        public double? ValueOf(PropertyId element)
            => DynamicLinkedProperties.TryGet(element, out var row) && Has(row) ? row.ReadDraft(this) : null;

        /// <summary>The identity of <paramref name="measure"/> in each of those elements the rack has, in their order.</summary>
        public IReadOnlyList<PropertyId> ElementsOf(PropertyId measure, IEnumerable<SelectivePlace> places)
            => (places ?? Enumerable.Empty<SelectivePlace>()).Select(place => place.Of(measure)).Where(element => ValueOf(element).HasValue).ToList();

        /// <summary>What governs that element: its link, or its number.</summary>
        public LinkedPropertyEditState StateOf(PropertyId element)
            => _links.TryGetValue(element, out var link) ? LinkedPropertyEditState.Create(double.IsFinite(link.Value) ? link.Value : 0.0, link.Source)
                : ValueOf(element) is not double value ? LinkedPropertyEditState.Absent
                : double.IsFinite(value) ? LinkedPropertyEditState.Literal(value) : LinkedPropertyEditState.Varied; // the levels of a front, when they differ

        /// <summary>
        /// What governs those elements as one field shows it: the source they share, or the same number; «varied» when they do not, and absent
        /// when there is none.
        /// </summary>
        public LinkedPropertyEditState StateOf(IReadOnlyList<PropertyId> elements)
        {
            LinkedPropertyEditState first = null;
            var same = true;
            foreach (var state in elements.Select(StateOf))
            {
                first ??= state;
                same &= state.Source.Equals(first.Source) && state.IsVaried == first.IsVaried && (state.Source.Kind != LinkedPropertySourceKind.Literal || state.CommittedLiteral.Equals(first.CommittedLiteral));
            }

            return first == null ? LinkedPropertyEditState.Absent
                : same ? first
                : elements.Any(IsLinked) ? LinkedPropertyEditState.VariedLinked : LinkedPropertyEditState.Varied;
        }

        /// <summary>
        /// Those elements take the source and the value it gives; a literal is a number by hand and takes their link away. The caller
        /// recomposes, and gives the links back with the rest of its inputs when that is refused.
        /// </summary>
        public void SetSource(IReadOnlyList<PropertyId> elements, LinkedPropertyEditState state, double value, string variable = null)
        {
            if (state == null) throw new ArgumentNullException(nameof(state));
            foreach (var element in elements)
            {
                if (!DynamicLinkedProperties.TryGet(element, out var row) || !Has(row)) continue;
                row.Put(this, state.Source.Kind == LinkedPropertySourceKind.Literal ? ByHand(row, value) : value);
                if (state.Source.Kind == LinkedPropertySourceKind.Literal) _links.Remove(element);
                else _links[element] = new Link(state.Source, row.ReadDraft(this), variable);
            }
        }

        // By hand, the pitch of its roller is no pitch of its own: its field always kept it as nothing, so the bed stays as before.
        private double ByHand(DynamicLinkedProperty row, double value)
            => SelectivePlace.BaseOf(row.PropertyId) == DynamicLinkedProperties.RollerPitch && row.Place is { } at
               && Math.Abs(value - DynamicBedRules.MinimumPitch(Matrix.Fronts[at.A].RollerId, Catalog)) < 1e-9 ? row.AutomaticValue : value;

        /// <summary>The type of variable a field of the catalogue takes, the one of an element with no place.</summary>
        public static VariableType VariableTypeOf(PropertyId measure) => DynamicLinkedProperties.Catalogue.First(row => row.PropertyId == measure).VariableType;

        /// <summary>
        /// «Desvincular» of several elements: each linked one stays with the number it has, and one that may be left empty is computed again
        /// (ADR-0064, Q-3).
        /// </summary>
        public void Unlink(IEnumerable<PropertyId> elements)
        {
            foreach (var element in (elements ?? Enumerable.Empty<PropertyId>()).ToList())
            {
                if (_links.Remove(element) && DynamicLinkedProperties.TryGet(element, out var row) && row.EmptyIsAutomatic && Has(row)) row.Put(this, row.AutomaticValue);
            }
        }

        /// <summary>
        /// Why the rack would not take that source there, or null: a number by hand has to be one its field admits, and the change is tried on a
        /// copy of the draft, which is recomposed; this one is not touched.
        /// </summary>
        public string RefusalOf(IReadOnlyList<PropertyId> elements, LinkedPropertyEditState state, double value)
        {
            if (state.Source.Kind == LinkedPropertySourceKind.Literal && elements.Count > 0
                && DynamicLinkedProperties.TryGet(elements[0], out var row) && !(double.IsFinite(value) && row.AdmitsLiteral(value)))
            {
                var measure = DynamicLinkedProperties.TryGetRow(SelectivePlace.BaseOf(elements[0]), out var whole) ? whole : row;
                var asks = LinkedPropertyDomains.Requirement(row.Domain);
                return (elements.Count == 1 ? row : measure).Text.Title + ": " + (row.EmptyIsAutomatic ? asks.TrimEnd('.') + ", o vacío para automático." : asks);
            }

            foreach (var element in elements)
            {
                if (DynamicLinkedProperties.TryGet(element, out var asked) && asked.Refuses(value, Catalog) is { } never) return asked.Text.Title + ": " + never;
            }

            if (Design == null) return null;
            var probe = new DynamicDraftEditor(Catalog) { VariableName = VariableName };
            probe.LoadFrom(Design, Name, _links.ToDictionary(pair => pair.Key, pair => NameOf(pair.Value)));
            probe.SetSource(elements, state, value);
            foreach (var element in elements)
            {
                if (DynamicLinkedProperties.TryGet(element, out var written) && probe.Has(written) && written.Misfit(probe) is { } misfit) return written.Text.Title + ": " + misfit;
            }

            return probe.Recompose() ? null : probe.LastError;
        }

        // ------------------------------------------------------------------ how the counts of the structure are put

        /// <summary>The fronts of the rack become <paramref name="count"/>: the new ones copy the last one, and the rest leave from the end.</summary>
        internal void PutFrontCount(int count)
        {
            Matrix.SetFrontCount(count, Matrix.Count - 1);
            Matrix.NormalizeSelection();
        }

        /// <summary>The levels of a front become <paramref name="count"/>: the new ones copy the last one the front has.</summary>
        internal void PutLevels(int front, int count)
        {
            var row = Matrix.Fronts[front];
            row.EnsureCellCount(row.LoadLevels);
            if (count > row.LoadLevels) row.Cells.RemoveRange(row.LoadLevels, row.Cells.Count - row.LoadLevels); // not one it had before
            row.LoadLevels = count;
            row.EnsureCellCount(count);
            Matrix.NormalizeSelection();
        }

        // ------------------------------------------------------------------ the links in the design

        // The links of a design that was read, and what each variable is called when the caller knows it.
        private void LoadLinks(DynamicRackDesign loaded, IReadOnlyDictionary<PropertyId, string> variables)
        {
            _links.Clear();
            _unreadLinks.Clear();
            foreach (var pair in loaded.ValueLinks)
            {
                if (DynamicLinks.TryRead(pair.Key, pair.Value, out var row, out var source) && Has(row))
                {
                    _links[row.PropertyId] = new Link(
                        source, row.ReadDraft(this), variables != null && variables.TryGetValue(row.PropertyId, out var name) ? name : null);
                }
                else
                {
                    _unreadLinks[pair.Key] = pair.Value;
                }
            }
        }

        // Why this change is not composed: it leaves a linked element with another number. Null when every link keeps its own.
        private string LinkRefusal()
        {
            // On a structural rack the peralte is the one of its post: the same rule, and the same reason, as in the Selectivo.
            if (SelectiveFormedOnlyBinding.Refusal(HeaderConstruction, IsLinked(DynamicLinkedProperties.PostPeralte), IsLinked(DynamicLinkedProperties.Post)) is { } structural)
                return structural;
            foreach (var pair in _links)
            {
                // An element the rack no longer has takes its link with it.
                if (DynamicLinkedProperties.TryGet(pair.Key, out var row) && Has(row) && !row.ReadDraft(this).Equals(pair.Value.Value)) return LinkReason(row, pair.Value);
            }

            // And a link gives a value that goes with the rest of the rack, as its field by hand (I-74 Lote 16).
            foreach (var element in _links.Keys)
            {
                if (DynamicLinkedProperties.TryGet(element, out var row) && Has(row) && row.Misfit(this) is { } misfit) return row.Text.Title + ": " + misfit;
            }

            return null;
        }

        private string LinkReason(DynamicLinkedProperty row, Link link)
        {
            var feminine = row.Text.Feminine;
            return row.Text.Title + ": " + (feminine ? "la" : "lo") + " gobierna "
                   + (link.Source.IsExpression ? "una fórmula"
                       : NameOf(link) is { } name && !string.IsNullOrWhiteSpace(name) ? "la variable de proyecto «" + name.Trim() + "»" : "una variable de proyecto")
                   + ". Para " + (feminine ? "cambiarla" : "cambiarlo") + ", " + (LinkedPropertyDomains.InWords(row.Domain) ? "cambia la variable o " : "escribe un número en su campo o ")
                   + (feminine ? "desvincúlala." : "desvincúlalo.");
        }

        // The design that was just assembled takes the links of the elements it has.
        private void WriteLinks(DynamicRackDesign design)
        {
            foreach (var pair in _links)
            {
                if (DynamicLinkedProperties.TryGet(pair.Key, out var row) && DynamicLinkedProperties.Exists(design, row, Catalog))
                    design.ValueLinks[pair.Key.Value] = DynamicLinks.Write(pair.Value.Source);
            }

            foreach (var pair in _unreadLinks) design.ValueLinks[pair.Key] = pair.Value;
        }

        // The draft keeps the links the composed design has: those of an element that left went with it.
        private void KeepLinksOf(DynamicRackDesign design)
        {
            foreach (var element in _links.Keys.Where(element => !design.ValueLinks.ContainsKey(element.Value)).ToList()) _links.Remove(element);
        }

        private bool Has(DynamicLinkedProperty row)
            => DynamicLinkedProperties.HasPlace(row.Place, Matrix.Count, front => Matrix.Fronts[front].LoadLevels)
               && (row.Safety == null || row.Safety.Of(SafetySelections, Catalog) != null);
    }
}
