using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Globalization;
using System.Linq;
using RackCad.Application.Catalogs;
using RackCad.Application.ProjectVariables;
using RackCad.Application.Systems.Selective;
using RackCad.Domain.Systems.Selective;

namespace RackCad.Application.VentanaRackCad
{
    /// <summary>The address of one split front: its fondo and its front, both from 0.</summary>
    public readonly record struct SelectiveSplitKey(int Fondo, int Front);

    /// <summary>One tramo of a split front exactly as the system stores it.</summary>
    public readonly record struct SelectiveSplitTramo(double Length, bool Loaded);

    /// <summary>A property of <see cref="SelectiveSplitFitGuard.Inputs"/> and the value it would take (I-74 Lote 02, Proposal V3 §§4.1, 6).</summary>
    public readonly record struct SelectiveFitChange(PropertyId Property, double Value);

    /// <summary>
    /// One split front of a system: its tramos as stored (a copy) and how they fit, as <see cref="SelectiveSegmentFit.OfSegments"/>
    /// says for that fondo alone.
    /// </summary>
    public sealed class SelectiveSplitFitEntry
    {
        internal SelectiveSplitFitEntry(SelectiveSplitKey key, IReadOnlyList<SelectiveSplitTramo> tramos, SelectiveSegmentFitResult result)
        {
            Key = key;
            Tramos = tramos;
            Result = result;
        }

        public SelectiveSplitKey Key { get; }

        /// <summary>The tramos in their order (length and «cargado»), read only.</summary>
        public IReadOnlyList<SelectiveSplitTramo> Tramos { get; }

        /// <summary>How the tramos fit their front in that fondo.</summary>
        public SelectiveSegmentFitResult Result { get; }

        public bool Fits => Result.Fits;
    }

    /// <summary>
    /// The fit of every split front of ONE system (<see cref="SelectiveSplitFitGuard.Fit"/>): one entry per front with two tramos or more,
    /// in every fondo, ordered by fondo and then by front. Read only; it shares no object with the system it was read from.
    /// </summary>
    public sealed class SelectiveSplitFitMap
    {
        private readonly Dictionary<SelectiveSplitKey, SelectiveSplitFitEntry> _byKey;

        internal SelectiveSplitFitMap(int fondoCount, IReadOnlyList<SelectiveSplitFitEntry> entries)
        {
            FondoCount = fondoCount;
            Entries = entries;
            _byKey = entries.ToDictionary(entry => entry.Key);
        }

        /// <summary>How many fondos the system has (1 for no system): it decides whether a front is named with its fondo.</summary>
        public int FondoCount { get; }

        /// <summary>The split fronts, ordered by fondo and then by front.</summary>
        public IReadOnlyList<SelectiveSplitFitEntry> Entries { get; }

        public bool TryGet(SelectiveSplitKey key, out SelectiveSplitFitEntry entry) => _byKey.TryGetValue(key, out entry);
    }

    /// <summary>
    /// THE guard of the «medios frentes» against a change of the properties that enter their fit, <see cref="Inputs"/> (I-74, Proposal V5
    /// §8, Q-A2; Lote 02, Proposal V3 §§2, 8: the post peralte and the horizontal holgura), shared by the draft and the propagation of
    /// project variables, so both refuse the same split for the same reason.
    ///
    /// <para>
    /// A larger peralte makes every intermediate post of a «medio frente» take more of its front (the larguero troquel slides with the
    /// peralte of the post), so a split that fitted can stop fitting, and the resolver would then draw the whole front with no notice
    /// (DG-10). The rule of geometry is not here: whether a split fits is <see cref="SelectiveSegmentFit.OfSegments"/>, the authority the
    /// draft already used (<c>KeepingTheSplits</c> of <see cref="SelectiveDraftEditor"/>), and this only compares two readings of it.
    /// Only a split that fitted BEFORE and does not fit AFTER is a reason: a split that already did not fit was drawn whole already.
    /// </para>
    /// <para>
    /// It is pure and never changes what it reads: neither the systems nor the maps it is given.
    /// </para>
    /// </summary>
    public static class SelectiveSplitFitGuard
    {
        /// <summary>
        /// The text of a commit whose plan no longer matches the drawing (the authored base, the effective values or the fit of the
        /// candidate differ from what the plan assumed).
        /// </summary>
        public const string StalePlanText =
            "El dibujo cambió desde que se planeó el cambio de variables (plan desactualizado): no se escribió nada. Vuelve a aplicarlo.";

        /// <summary>The text of a guard that would have to run with no product catalog: it fails closed, it never accepts.</summary>
        public const string MissingCatalogText =
            "No se pudo comprobar que los medios frentes sigan cabiendo, porque no hay catálogo de productos: no se escribió nada.";

        // The rows that declare a fit, in its order: how the refusal of a draft names each one with its value (null: its form with article, from
        // SelectiveLinkedPropertyLabels) and the cause it gives. Each cause is a rule of fit.
        private static readonly IReadOnlyList<SelectiveLinkedPropertyDescriptor> InputRows =
            SelectiveLinkedProperties.All.Ordered().Where(row => row.Fit != null).OrderBy(row => row.Fit.Order).ToList();

        /// <summary>
        /// The properties of the whole rack whose effective value enters the fit of the «medios frentes» (I-74 Lote 02, Proposal V3 §2), in
        /// their order. A change of any of them is what triggers the guard in the draft, in R3 and in every plan of <c>RegistryCommit</c>.
        /// The vertical clearance does not enter the fit and is not here (D-L02-05). The measures of an element that enter it
        /// (<see cref="Enters"/>) trigger it the same way (I-74 Lote 04, ADR-0056).
        /// </summary>
        public static IReadOnlyList<PropertyId> Inputs { get; } =
            new ReadOnlyCollection<PropertyId>(InputRows.Select(row => row.PropertyId).ToList());

        /// <summary>Whether the value of the property <paramref name="token"/> names enters the fit, of the whole rack or of one element.</summary>
        internal static bool Enters(string token) => PropertyId.TryParse(token, out var property) && FitOf(property) != null;

        /// <summary>The rows of <paramref name="rows"/> that enter the fit, in the order of their causes and then by element.</summary>
        internal static IReadOnlyList<SelectiveLinkedPropertyDescriptor> InputsOf(IEnumerable<SelectiveLinkedPropertyDescriptor> rows)
            => rows.Where(row => row.Fit != null).OrderBy(row => row.Fit.Order).ThenBy(row => row.Place ?? default, SelectivePlace.ByPosition).ToList();

        /// <summary>
        /// Whether <paramref name="catalog"/> can decide a fit: present, with posts and largueros. With a catalog that cannot, the guard is
        /// not consulted and the caller refuses with <see cref="MissingCatalogText"/>.
        /// </summary>
        public static bool HasCatalog(RackCatalog catalog)
            => catalog != null
               && catalog.PostProfiles != null && catalog.PostProfiles.Count > 0
               && catalog.BeamProfiles != null && catalog.BeamProfiles.Count > 0;

        /// <summary>
        /// For every front with two tramos or more, in every fondo of <paramref name="system"/>, the tramos as they are and how they fit
        /// (<see cref="SelectiveSegmentFit.OfSegments"/> over that fondo alone). An empty map with no system.
        /// </summary>
        public static SelectiveSplitFitMap Fit(SelectiveRackSystem system, RackCatalog catalog)
        {
            var entries = new List<SelectiveSplitFitEntry>();
            if (system == null) return new SelectiveSplitFitMap(1, entries.AsReadOnly());
            if (catalog == null) throw new ArgumentNullException(nameof(catalog));

            var fondos = SelectiveDepthLayout.Count(system);
            for (var fondo = 0; fondo < fondos; fondo++)
            {
                var bays = SelectiveDepthLayout.BaysOfFondo(system, fondo);
                for (var front = 0; bays != null && front < bays.Count; front++)
                {
                    var segments = bays[front]?.Segments;
                    if (segments == null || segments.Count < 2) continue;
                    var stored = segments.Select(s => new SelectiveSegment { Length = s?.Length ?? 0.0, Loaded = s?.Loaded ?? true }).ToList();
                    var tramos = new ReadOnlyCollection<SelectiveSplitTramo>(stored.Select(s => new SelectiveSplitTramo(s.Length, s.Loaded)).ToList());
                    var result = SelectiveSegmentFit.OfSegments(system, catalog, new[] { fondo }, front, stored);
                    entries.Add(new SelectiveSplitFitEntry(new SelectiveSplitKey(fondo, front), tramos, result));
                }
            }

            return new SelectiveSplitFitMap(fondos, entries.AsReadOnly());
        }

        /// <summary>The split fronts of <paramref name="fit"/> that do not fit, by fondo and then by front.</summary>
        public static IReadOnlyList<SelectiveSplitKey> NotFitting(SelectiveSplitFitMap fit)
        {
            if (fit == null) throw new ArgumentNullException(nameof(fit));
            return fit.Entries.Where(entry => !entry.Fits).Select(entry => entry.Key).ToList().AsReadOnly();
        }

        /// <summary>
        /// The split fronts that do not fit <paramref name="after"/> and did fit (or were not split) <paramref name="before"/>, by fondo and
        /// then by front. A defect that was already there does not count.
        /// </summary>
        public static IReadOnlyList<SelectiveSplitKey> Broken(SelectiveSplitFitMap before, SelectiveSplitFitMap after)
        {
            if (before == null) throw new ArgumentNullException(nameof(before));
            if (after == null) throw new ArgumentNullException(nameof(after));
            var previous = new HashSet<SelectiveSplitKey>(NotFitting(before));
            return NotFitting(after).Where(key => !previous.Contains(key)).ToList().AsReadOnly();
        }

        /// <summary>
        /// True when both maps have the same split fronts and, for each, exactly the same tramos and exactly the same fit. The fit depends
        /// on the larguero length (its overrides included), on the troquel X and the peralte of the post, on the overhang of the larguero
        /// that governs and on the tramos; the vertical clearance does not enter it.
        /// </summary>
        public static bool SameFit(SelectiveSplitFitMap a, SelectiveSplitFitMap b)
        {
            if (a == null) throw new ArgumentNullException(nameof(a));
            if (b == null) throw new ArgumentNullException(nameof(b));
            if (a.Entries.Count != b.Entries.Count) return false;
            foreach (var entry in a.Entries)
            {
                if (!b.TryGet(entry.Key, out var other)) return false;
                if (!entry.Tramos.SequenceEqual(other.Tramos)) return false;
                if (!Equals(entry.Result, other.Result)) return false;
            }

            return true;
        }

        /// <summary>
        /// What the draft says when a peralte of the rack would leave <paramref name="broken"/> without room (the text of
        /// <c>KeepingTheSplits</c>, unchanged), with how they do not fit in <paramref name="after"/>. Null when nothing is broken. It is
        /// <see cref="DraftRefusal"/> with only the post peralte.
        /// </summary>
        public static string PeralteRefusal(double peralte, IReadOnlyList<SelectiveSplitKey> broken, SelectiveSplitFitMap after)
            => DraftRefusal(new[] { new SelectiveFitChange(ProjectPropertyIds.SelectivePostPeralte, peralte) }, broken, after);

        /// <summary>
        /// The refusal of a draft when the values in <paramref name="changed"/> (properties of <see cref="Inputs"/>, with the value each
        /// would take) leave <paramref name="broken"/> with no room (I-74 Lote 02, Proposal V3 §§4.1, 6): it names what changed with its
        /// value and the cause of each, in the order of <see cref="Inputs"/>, and how the first front does not fit in
        /// <paramref name="after"/>; null when nothing breaks. With only the post peralte it is the text of the Lote 01
        /// (<see cref="PeralteRefusal"/>).
        /// </summary>
        public static string DraftRefusal(IReadOnlyList<SelectiveFitChange> changed, IReadOnlyList<SelectiveSplitKey> broken, SelectiveSplitFitMap after)
        {
            if (changed == null) throw new ArgumentNullException(nameof(changed));
            if (after == null) throw new ArgumentNullException(nameof(after));
            if (broken == null || broken.Count == 0) return null;
            var ordered = changed.OrderBy(change => InputIndex(change.Property))
                .ThenBy(change => SelectiveLinkedPropertyLabels.PlaceOf(change.Property) ?? default, SelectivePlace.ByPosition).ToList();
            if (ordered.Count == 0) throw new ArgumentException("Un rechazo del borrador nombra al menos una propiedad que cambió.", nameof(changed));

            var names = broken.Select(key => FrontName(key, after.FondoCount)).ToList();
            var said = ordered.GroupBy(change => (Measure: SelectivePlace.BaseOf(change.Property), change.Value)).SelectMany(NamesOf).ToList();
            return (said.Count == 1 ? "No se aplicó " : "No se aplicaron ") + Enumerate(said) + ": "
                   + Fronts(names) + Causes(ordered.Select(change => change.Property)) + ". "
                   + (names.Count == 1 ? string.Empty : "En " + names[0] + ": ")
                   + SelectiveSegmentFit.RefusalOf(ResultOf(after, broken[0]), severalFondos: false)
                   + " Ajusta antes sus tramos en «Matriz» (inspector del frente).";
        }

        /// <summary>
        /// The refusal of a change of variables for a rack (I-74 Lote 02, Proposal V3 §8): the rack, what changed among
        /// <see cref="Inputs"/> (<paramref name="changed"/>, in their order, with the cause of each), the fronts and how the first does
        /// not fit in <paramref name="after"/>. When the previous state is the repairable <c>A₀</c> (ADR-0043 D18),
        /// <paramref name="retired"/> are the sources the repair would retire, and it reminds that repairing the rack lets their frozen
        /// value govern, named in the order of <see cref="SelectiveLinkedPropertyLabels"/>. With only the peralte changed and only the
        /// peralte retired (or none), the text of the Lote 01. Null when nothing is broken.
        /// </summary>
        public static string PropagationRefusal(string rackId, string rackName, IReadOnlyList<SelectiveSplitKey> broken, SelectiveSplitFitMap after,
            IReadOnlyList<PropertyId> changed, IReadOnlyList<PropertyId> retired)
        {
            if (after == null) throw new ArgumentNullException(nameof(after));
            if (broken == null || broken.Count == 0) return null;
            var moved = (changed ?? Array.Empty<PropertyId>()).Distinct().OrderBy(InputIndex).ToList();
            if (moved.Count == 0)
            {
                // A caller of the Lote 01 that names nothing meant the peralte, the only input there was.
                moved.Add(ProjectPropertyIds.SelectivePostPeralte);
            }

            var names = broken.Select(key => FrontName(key, after.FondoCount)).ToList();
            var rack = RackReasonText.Subject(rackId, rackName);
            var frozen = SelectiveLinkedPropertyLabels.Ordered((retired ?? Array.Empty<PropertyId>()).Distinct()).ToList();
            return rack + " no admite el cambio de variables: con " + Enumerate(SelectiveLinkedPropertyLabels.Grouped(moved, WithArticleOf)) + " que le daría, "
                   + Fronts(names) + Causes(moved) + ". "
                   + (names.Count == 1 ? string.Empty : "En " + names[0] + ": ")
                   + SelectiveSegmentFit.RefusalOf(ResultOf(after, broken[0]), severalFondos: false)
                   + " No se escribió nada: ajusta antes sus tramos."
                   + (frozen.Count == 0
                       ? string.Empty
                       : " Reparar el rack deja gobernar el valor congelado de " + Enumerate(SelectiveLinkedPropertyLabels.Grouped(frozen, PossessiveOf)) + ".");
        }

        /// <summary>
        /// What a change of project variables says when a peralte would leave <paramref name="broken"/> of a rack without room (the form
        /// of the Lote 01): <see cref="PropagationRefusal(string, string, IReadOnlyList{SelectiveSplitKey}, SelectiveSplitFitMap, IReadOnlyList{PropertyId}, IReadOnlyList{PropertyId})"/>
        /// with only the peralte changed and, with <paramref name="repairable"/>, only the peralte retired.
        /// </summary>
        public static string PropagationRefusal(string rackId, string rackName, IReadOnlyList<SelectiveSplitKey> broken, SelectiveSplitFitMap after,
            bool repairable = false)
            => PropagationRefusal(rackId, rackName, broken, after,
                new[] { ProjectPropertyIds.SelectivePostPeralte },
                repairable ? new[] { ProjectPropertyIds.SelectivePostPeralte } : Array.Empty<PropertyId>());

        /// <summary>
        /// What a change of project variables says when the structure its counts give (I-74 Lote 08, ADR-0060 §4) leaves <paramref name="broken"/>
        /// of a rack without room: «… no admite el cambio de variables: con la estructura que le daría (F2 pasa de 4 niveles a 3 niveles), el medio
        /// frente de F2 dejaría de caber. …». <paramref name="structure"/> is what changes, as the notice says it; <paramref name="changed"/>, the
        /// inputs of the fit that change in the same change, are named before it («con el peralte del poste y la estructura que le daría (…)»).
        /// Null when nothing is broken.
        /// </summary>
        public static string StructureRefusal(string rackId, string rackName, IReadOnlyList<string> structure, IReadOnlyList<SelectiveSplitKey> broken,
            SelectiveSplitFitMap after, IReadOnlyList<PropertyId> changed, IReadOnlyList<PropertyId> retired)
        {
            if (after == null) throw new ArgumentNullException(nameof(after));
            if (broken == null || broken.Count == 0) return null;
            var names = broken.Select(key => FrontName(key, after.FondoCount)).ToList();
            var moved = (changed ?? Array.Empty<PropertyId>()).Distinct().OrderBy(InputIndex).ToList();
            var frozen = SelectiveLinkedPropertyLabels.Ordered((retired ?? Array.Empty<PropertyId>()).Distinct()).ToList();
            return RackReasonText.Subject(rackId, rackName) + " no admite el cambio de variables: con "
                   + (moved.Count == 0 ? string.Empty : Enumerate(SelectiveLinkedPropertyLabels.Grouped(moved, WithArticleOf)) + " y ")
                   + "la estructura que le daría (" + string.Join("; ", structure ?? Array.Empty<string>()) + "), " + Fronts(names) + Causes(moved) + ". "
                   + (names.Count == 1 ? string.Empty : "En " + names[0] + ": ")
                   + SelectiveSegmentFit.RefusalOf(ResultOf(after, broken[0]), severalFondos: false)
                   + " No se escribió nada: ajusta antes sus tramos."
                   + (frozen.Count == 0
                       ? string.Empty
                       : " Reparar el rack deja gobernar el valor congelado de " + Enumerate(SelectiveLinkedPropertyLabels.Grouped(frozen, PossessiveOf)) + ".");
        }

        /// <summary>The position of <paramref name="property"/> among what enters the fit; any other property goes after them.</summary>
        private static int InputIndex(PropertyId property) => FitOf(property)?.Order ?? int.MaxValue;

        private static SelectiveLinkedFit FitOf(PropertyId property)
            => SelectiveLinkedProperties.All.TryGetRow(property, out var row) ? row.Fit : null;

        // «el ancho de tarima de F1 · N2 del fondo 1 de 48 in», or «el ancho de tarima de 48 in en 24 celdas» when several take the same value.
        private static IEnumerable<string> NamesOf(IGrouping<(PropertyId Measure, double Value), SelectiveFitChange> group)
        {
            var all = group.ToList();
            var empty = group.Key.Value == 0.0 && SelectiveLinkedProperties.All.TryGetRow(group.Key.Measure, out var row) && row.EmptyIsAutomatic;
            var unitless = SelectiveLinkedProperties.All.TryGetRow(group.Key.Measure, out var measure) && LinkedPropertyDomains.IsUnitless(measure.Domain); // I-74 Lote 08
            var value = empty ? " vacío (automático)" : " de " + Num(group.Key.Value) + (unitless ? string.Empty : " in");
            return all.Count > 2 && SelectiveLinkedPropertyLabels.PlaceOf(all[0].Property) is { } place
                ? new[] { DraftNameOf(group.Key.Measure) + value + " en " + SelectivePlace.CountText(place.Kind, all.Count) }
                : all.Select(change => DraftNameOf(change.Property) + value);
        }

        private static string WithArticleOf(PropertyId property)
            => SelectiveLinkedPropertyLabels.WithArticle(property) ?? "la propiedad «" + property + "»";

        private static string PossessiveOf(PropertyId property)
            => SelectiveLinkedPropertyLabels.Possessive(property) ?? "su propiedad «" + property + "»";

        private static string DraftNameOf(PropertyId property) => FitOf(property)?.DraftName ?? WithArticleOf(property);

        /// <summary>«, » and the cause of each property of <see cref="Inputs"/> among <paramref name="properties"/>, joined by « y ».</summary>
        private static string Causes(IEnumerable<PropertyId> properties)
        {
            var causes = properties.Select(FitOf).Where(fit => fit != null).Select(fit => fit.Cause).Distinct().ToList();
            return causes.Count == 0 ? string.Empty : ", " + string.Join(" y ", causes);
        }

        /// <summary>«a», «a y b», «a, b y c».</summary>
        private static string Enumerate(IReadOnlyList<string> items)
            => items.Count <= 1
                ? string.Join(string.Empty, items)
                : string.Join(", ", items.Take(items.Count - 1)) + " y " + items[items.Count - 1];

        private static SelectiveSegmentFitResult ResultOf(SelectiveSplitFitMap fit, SelectiveSplitKey key)
            => fit.TryGet(key, out var entry) ? entry.Result : null;

        private static string Fronts(IReadOnlyList<string> names)
            => names.Count == 1
                ? "el medio frente de " + names[0] + " dejaría de caber"
                : "los medios frentes de " + string.Join(", ", names.Take(names.Count - 1)) + " y " + names[names.Count - 1] + " dejarían de caber";

        /// <summary>The split front as every text names it: with its fondo only when there are several.</summary>
        internal static string FrontName(SelectiveSplitKey key, int fondoCount)
            => "F" + (key.Front + 1).ToString(CultureInfo.InvariantCulture)
               + (fondoCount > 1 ? " del fondo " + (key.Fondo + 1).ToString(CultureInfo.InvariantCulture) : string.Empty);

        private static string Num(double value) => value.ToString("0.###", CultureInfo.InvariantCulture);
    }
}
