using System;
using System.Collections.Generic;
using System.Linq;
using RackCad.Application.Catalogs;
using RackCad.Application.ProjectVariables;

namespace RackCad.Application.VentanaRackCad
{
    /// <summary>
    /// The fields governed by a project variable, in the draft of an editor of the window (I-74 Lotes 15 to 17, ADR-0064): the same for the
    /// Dinámico, the Push Back and the Cantilever (Lote 20). Each element (a front, a cell) has its own link, by its position (ADR-0056): the link leaves with its element,
    /// and an element that appears is born with a number. The number of the draft is always the one its link gives. A change that would leave a
    /// linked element with another number is not composed: the reason says what governs it and the two ways out. A write through the linked field
    /// itself is the one that changes or takes the link.
    /// </summary>
    public abstract class LinkedDraftEditor
    {
        private sealed record Link(LinkedPropertySource Source, double Value, string Variable);

        private readonly Dictionary<PropertyId, Link> _links = new Dictionary<PropertyId, Link>();

        // The links this version cannot read, as the design has them. They are never dropped and never judged here: whoever opens or redraws the
        // rack resolves them before (EffectiveDesigns), and that refuses the rack with its reason.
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
            => TryGetLinked(element, out var row) && Has(row) ? row.ReadDraft(this) : null;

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
                if (!TryGetLinked(element, out var row) || !Has(row)) continue;
                row.Put(this, state.Source.Kind == LinkedPropertySourceKind.Literal ? LinkedByHand(row, value) : value);
                if (state.Source.Kind == LinkedPropertySourceKind.Literal) _links.Remove(element);
                else _links[element] = new Link(state.Source, row.ReadDraft(this), variable);
                AfterPut(row);
            }
        }

        /// <summary>
        /// What follows a value that was just put: in a Cantilever, the arms that follow the default one, and the punches a profile proposes. A linked
        /// element that follows it keeps the value of its variable (<see cref="PutAgain"/>).
        /// </summary>
        private protected virtual void AfterPut(DraftLinkedProperty row)
        {
        }

        /// <summary>The linked elements of <paramref name="which"/> take again the value their links give: something they follow was changed.</summary>
        private protected void PutAgain(Func<DraftLinkedProperty, bool> which)
        {
            if (_links.Count == 0) return;
            var rows = new List<(DraftLinkedProperty Row, double Value)>();
            foreach (var pair in _links)
            {
                if (TryGetLinked(pair.Key, out var row) && which(row) && Has(row) && !row.ReadDraft(this).Equals(pair.Value.Value)) rows.Add((row, pair.Value.Value));
            }

            foreach (var (row, value) in rows.OrderBy(entry => entry.Row.PutOrder).ThenBy(entry => entry.Row.Text.Order)) row.Put(this, value);
        }

        /// <summary>
        /// «Desvincular» of several elements: each linked one stays with the number it has, and one that may be left empty is computed again
        /// (ADR-0064, Q-3).
        /// </summary>
        public void Unlink(IEnumerable<PropertyId> elements)
        {
            foreach (var element in (elements ?? Enumerable.Empty<PropertyId>()).ToList())
            {
                if (!_links.Remove(element) || !TryGetLinked(element, out var row) || !row.EmptyIsAutomatic || !row.UnlinksToAutomatic || !Has(row)) continue;
                row.Put(this, row.AutomaticValue);
                AfterPut(row);
            }
        }

        /// <summary>
        /// Why the rack would not take that source there, or null: a number by hand has to be one its field admits, and a variable or a formula is
        /// tried on a copy of the draft, which is recomposed; this one is not touched. A number by hand is not tried: writing it recomposes the
        /// rack, says why not and puts it back, and trying it first made every number of a large rack take twice as long (Lote 17).
        /// </summary>
        public string RefusalOf(IReadOnlyList<PropertyId> elements, LinkedPropertyEditState state, double value)
        {
            if (state.Source.Kind == LinkedPropertySourceKind.Literal && elements.Count > 0
                && TryGetLinked(elements[0], out var row) && !(double.IsFinite(value) && row.AdmitsLiteral(value)))
            {
                var measure = DraftLinkedProperties.TryGetRow(SelectivePlace.BaseOf(elements[0]), out var whole) ? whole : row;
                var asks = LinkedPropertyDomains.Requirement(row.Domain);
                return (elements.Count == 1 ? row : measure).Text.Title + ": " + (row.EmptyIsAutomatic ? asks.TrimEnd('.') + ", o vacío para automático." : asks);
            }

            foreach (var element in elements)
            {
                if (TryGetLinked(element, out var asked) && asked.Refuses(value, LinkCatalog) is { } never) return asked.Text.Title + ": " + never;
            }

            var byHand = state.Source.Kind == LinkedPropertySourceKind.Literal;
            if (byHand && !elements.Any(element => TryGetLinked(element, out var row) && row.Judges)) return null;
            if (LinkProbe(_links.ToDictionary(pair => pair.Key, pair => NameOf(pair.Value))) is not { } probe) return null;
            probe.VariableName = VariableName;
            probe.SetSource(elements, state, value);
            foreach (var element in elements)
            {
                if (TryGetLinked(element, out var written) && probe.Has(written) && written.Misfit(probe) is { } misfit) return written.Text.Title + ": " + misfit;
            }

            return byHand || probe.ComposeLinks(out var error) ? null : error;
        }

        /// <summary>The type of variable a field of these systems takes, the one of an element with no place.</summary>
        public static VariableType VariableTypeOf(PropertyId measure)
            => DraftLinkedProperties.TryGetRow(measure, out var row) ? row.VariableType : throw new ArgumentException("No es un campo vinculable: " + measure, nameof(measure));

        // ------------------------------------------------------------------ what each editor answers

        private protected abstract RackCatalog LinkCatalog { get; }

        /// <summary>The row of an element in the catalogue of this system.</summary>
        private protected abstract bool TryGetLinked(PropertyId element, out DraftLinkedProperty row);

        /// <summary>Whether the rack has the element of that row now.</summary>
        private protected abstract bool Has(DraftLinkedProperty row);

        /// <summary>Whether the design that was just assembled has the element of that row, and its link with it.</summary>
        private protected virtual bool Stays(DraftLinkedProperty row, LinkedRackDesign design) => design.Exists(row, LinkCatalog);

        /// <summary>The number a value typed by hand is kept as: the same one, but where its field keeps it as nothing.</summary>
        private protected virtual double LinkedByHand(DraftLinkedProperty row, double value) => value;

        /// <summary>A copy of the draft as it was last composed, with its links, to try a change on it; null when there is nothing composed.</summary>
        private protected abstract LinkedDraftEditor LinkProbe(IReadOnlyDictionary<PropertyId, string> names);

        /// <summary>Recomposes the rack; false, with why, when it cannot be.</summary>
        internal abstract bool ComposeLinks(out string error);

        /// <summary>The design of the last valid recomposition.</summary>
        internal abstract LinkedRackDesign ComposedDesign { get; }

        /// <summary>What rebuilding the rack left to say; null when there is nothing.</summary>
        internal virtual string ComposedReport => null;

        /// <summary>Why the rack of the last recomposition cannot be written; null when it can.</summary>
        internal abstract string ComposedBlock { get; }

        /// <summary>On a structural rack the post gives its peralte: why a link of them does not go there, or null.</summary>
        private protected abstract string StructuralLinkRefusal();

        // ------------------------------------------------------------------ the links in the design

        // The links of a design that was read, and what each variable is called when the caller knows it.
        private protected void LoadLinks(IDictionary<string, string> links, IReadOnlyDictionary<PropertyId, string> variables)
        {
            _links.Clear();
            _unreadLinks.Clear();
            foreach (var pair in links)
            {
                if (PropertyId.TryParse(pair.Key, out var property) && TryGetLinked(property, out var row) && DesignLinks.TryRead(pair.Value, out var source) && Has(row))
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
        private protected string LinkRefusal()
        {
            if (StructuralLinkRefusal() is { } structural) return structural;
            foreach (var pair in _links)
            {
                // An element the rack no longer has takes its link with it.
                if (TryGetLinked(pair.Key, out var row) && Has(row) && !row.ReadDraft(this).Equals(pair.Value.Value)) return LinkReason(row, pair.Value);
            }

            // And a link gives a value that goes with the rest of the rack, as its field by hand (I-74 Lote 16).
            foreach (var element in _links.Keys)
            {
                if (TryGetLinked(element, out var row) && Has(row) && row.Misfit(this) is { } misfit) return row.Text.Title + ": " + misfit;
            }

            return null;
        }

        /// <summary>Why that element, governed by a variable, is not changed round it; null when nothing governs it.</summary>
        private protected string LinkReasonOf(PropertyId element)
            => _links.TryGetValue(element, out var link) && TryGetLinked(element, out var row) ? LinkReason(row, link) : null;

        private string LinkReason(DraftLinkedProperty row, Link link)
        {
            var feminine = row.Text.Feminine;
            return row.Text.Title + ": " + (feminine ? "la" : "lo") + " gobierna "
                   + (link.Source.IsExpression ? "una fórmula"
                       : NameOf(link) is { } name && !string.IsNullOrWhiteSpace(name) ? "la variable de proyecto «" + name.Trim() + "»" : "una variable de proyecto")
                   + ". Para " + (feminine ? "cambiarla" : "cambiarlo") + ", " + (LinkedPropertyDomains.InWords(row.Domain) ? "cambia la variable o " : "escribe un número en su campo o ")
                   + (feminine ? "desvincúlala." : "desvincúlalo.");
        }

        // The design that was just assembled takes the links of the elements it has.
        private protected void WriteLinks(LinkedRackDesign design)
        {
            foreach (var pair in _links)
            {
                if (TryGetLinked(pair.Key, out var row) && Stays(row, design))
                    design.Links[pair.Key.Value] = DesignLinks.Write(pair.Value.Source);
            }

            foreach (var pair in _unreadLinks) design.Links[pair.Key] = pair.Value;
        }

        // The elements of the rack have other places now (a level of a tower that left from the middle): each link goes with its element, and null
        // is the one that left.
        private protected void MoveLinks(Func<PropertyId, PropertyId?> place)
        {
            var links = _links.ToList();
            _links.Clear();
            foreach (var (element, link) in links)
            {
                if (place(element) is { } now) _links[now] = link;
            }
        }

        // The draft keeps the links the composed design has: those of an element that left went with it.
        private protected void KeepLinksOf(LinkedRackDesign design)
        {
            foreach (var element in _links.Keys.Where(element => !design.Links.ContainsKey(element.Value)).ToList()) _links.Remove(element);
        }
    }
}
