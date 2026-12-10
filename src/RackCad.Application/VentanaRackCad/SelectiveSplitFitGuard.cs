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
    /// THE guard of the «medios frentes» against a change of the post peralte (I-74, Proposal V5 §8, Q-A2), shared by the draft and the
    /// propagation of project variables, so both refuse the same split for the same reason.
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

        /// <summary>
        /// Whether <paramref name="catalog"/> can decide a fit: present, with posts and largueros. With a catalog that cannot, the guard is
        /// not consulted and the caller refuses with <see cref="MissingCatalogText"/>.
        /// </summary>
        /// <summary>
        /// The properties whose effective value enters the fit of the «medios frentes» (I-74 Lote 02, Proposal V3 §2): the only list, in
        /// its order. A change of any of them is what triggers the guard in the draft, in R3 and in every plan of <c>RegistryCommit</c>.
        /// </summary>
        public static IReadOnlyList<PropertyId> Inputs { get; } =
            new ReadOnlyCollection<PropertyId>(new[] { ProjectPropertyIds.SelectivePostPeralte }); // surface S (G1): the base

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
        /// <c>KeepingTheSplits</c>, unchanged), with how they do not fit in <paramref name="after"/>. Null when nothing is broken.
        /// </summary>
        public static string PeralteRefusal(double peralte, IReadOnlyList<SelectiveSplitKey> broken, SelectiveSplitFitMap after)
        {
            if (after == null) throw new ArgumentNullException(nameof(after));
            if (broken == null || broken.Count == 0) return null;
            var names = broken.Select(key => FrontName(key, after.FondoCount)).ToList();
            return "No se aplicó el peralte de " + Num(peralte) + " in: "
                   + Fronts(names) + ", porque cada poste intermedio ocupa más con más peralte. "
                   + (names.Count == 1 ? string.Empty : "En " + names[0] + ": ")
                   + SelectiveSegmentFit.RefusalOf(ResultOf(after, broken[0]), severalFondos: false)
                   + " Ajusta antes sus tramos en «Matriz» (inspector del frente).";
        }

        /// <summary>
        /// What a change of project variables says when it would leave <paramref name="broken"/> of a rack without room: the rack, the
        /// fronts and how the first does not fit in <paramref name="after"/>. With <paramref name="repairable"/> (the previous state is the
        /// one the repair would leave, ADR-0043 D18) it reminds that repairing the rack lets its frozen literal govern. Null when nothing is
        /// broken.
        /// </summary>
        /// <summary>
        /// The refusal of a draft when the values in <paramref name="changed"/> (properties of <see cref="Inputs"/>, with the value each
        /// would take) leave <paramref name="broken"/> with no room (I-74 Lote 02, Proposal V3 §§4.1, 6): it names what changed and the
        /// cause of each, in the order of <see cref="Inputs"/>; null when nothing breaks. With only the post peralte it is
        /// <see cref="PeralteRefusal"/>.
        /// </summary>
        public static string DraftRefusal(IReadOnlyList<SelectiveFitChange> changed, IReadOnlyList<SelectiveSplitKey> broken, SelectiveSplitFitMap after)
        {
            if (changed == null) throw new ArgumentNullException(nameof(changed));
            // Surface S (G1): the text of the base, which only knew the peralte.
            var value = changed.Count == 0 ? 0.0 : changed[0].Value;
            foreach (var change in changed)
            {
                if (change.Property == ProjectPropertyIds.SelectivePostPeralte) value = change.Value;
            }

            return PeralteRefusal(value, broken, after);
        }

        /// <summary>
        /// The refusal of a change of variables for a rack (I-74 Lote 02, Proposal V3 §8): it names what changed among
        /// <see cref="Inputs"/> (<paramref name="changed"/>) and, when the previous state is the repairable <c>A₀</c>, the sources the
        /// repair would retire (<paramref name="retired"/>). With only the peralte, the text of the Lote 01.
        /// </summary>
        public static string PropagationRefusal(string rackId, string rackName, IReadOnlyList<SelectiveSplitKey> broken, SelectiveSplitFitMap after,
            IReadOnlyList<PropertyId> changed, IReadOnlyList<PropertyId> retired)
        {
            // Surface S (G1): the text of the base, which only knew the peralte.
            return PropagationRefusal(rackId, rackName, broken, after, retired != null && retired.Count > 0);
        }

        public static string PropagationRefusal(string rackId, string rackName, IReadOnlyList<SelectiveSplitKey> broken, SelectiveSplitFitMap after,
            bool repairable = false)
        {
            if (after == null) throw new ArgumentNullException(nameof(after));
            if (broken == null || broken.Count == 0) return null;
            var names = broken.Select(key => FrontName(key, after.FondoCount)).ToList();
            var rack = string.IsNullOrWhiteSpace(rackName) ? "El rack " + rackId : "El rack " + rackId + " (" + rackName.Trim() + ")";
            return rack + " no admite el cambio de variables: con el peralte del poste que le daría, "
                   + Fronts(names) + ", porque cada poste intermedio ocupa más con más peralte. "
                   + (names.Count == 1 ? string.Empty : "En " + names[0] + ": ")
                   + SelectiveSegmentFit.RefusalOf(ResultOf(after, broken[0]), severalFondos: false)
                   + " No se escribió nada: ajusta antes sus tramos."
                   + (repairable ? " Reparar el rack deja gobernar el valor congelado de su peralte." : string.Empty);
        }

        private static SelectiveSegmentFitResult ResultOf(SelectiveSplitFitMap fit, SelectiveSplitKey key)
            => fit.TryGet(key, out var entry) ? entry.Result : null;

        private static string Fronts(IReadOnlyList<string> names)
            => names.Count == 1
                ? "el medio frente de " + names[0] + " dejaría de caber"
                : "los medios frentes de " + string.Join(", ", names.Take(names.Count - 1)) + " y " + names[names.Count - 1] + " dejarían de caber";

        private static string FrontName(SelectiveSplitKey key, int fondoCount)
            => "F" + (key.Front + 1).ToString(CultureInfo.InvariantCulture)
               + (fondoCount > 1 ? " del fondo " + (key.Fondo + 1).ToString(CultureInfo.InvariantCulture) : string.Empty);

        private static string Num(double value) => value.ToString("0.###", CultureInfo.InvariantCulture);
    }
}
