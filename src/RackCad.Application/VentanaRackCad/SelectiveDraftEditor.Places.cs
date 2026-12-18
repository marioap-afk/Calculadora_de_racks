using System;
using System.Collections.Generic;
using System.Linq;
using RackCad.Application.ProjectVariables;
using RackCad.Application.Systems.Selective;
using RackCad.Domain.RackFrames;
using RackCad.Domain.Systems.Selective;

namespace RackCad.Application.VentanaRackCad
{
    /// <summary>
    /// The measures of an element in the draft (I-74 Lote 04, ADR-0056): each fondo, gap, front, cell and post has its own value and its own
    /// link, by its position. A field of the window writes several at once (a selection, a fondo, the whole rack), all of them or none. The
    /// link leaves with its element, and an element that appears is born with a number (CD-L03-04).
    /// </summary>
    public sealed partial class SelectiveDraftEditor
    {
        // Where the draft holds a measure: its value (0 when it is empty, null when the element is not there), and the operation of the state
        // that writes it, the one its own setter uses.
        private sealed record PlaceField(Func<SelectiveDraftEditor, SelectivePlace, double?> Read, Action<SelectiveDraftEditor, SelectivePlace, double> Write);

        private static readonly IReadOnlyDictionary<PropertyId, PlaceField> PlaceFields = new Dictionary<PropertyId, PlaceField>
        {
            [SelectiveElementMeasures.PalletFront] = OfCell(cell => cell.Frente, (cell, value) => cell.Frente = value),
            [SelectiveElementMeasures.PalletHeight] = OfCell(cell => cell.Alto, (cell, value) => cell.Alto = value),
            [SelectiveElementMeasures.BeamLength] = OfCell(cell => cell.BeamLength, (cell, value) => cell.BeamLength = OrEmpty(value)),
            // I-74 Lote 13: the peralte of the larguero of a cell.
            [SelectiveElementMeasures.BeamPeralte] = OfCell(cell => cell.BeamPeralte, (cell, value) => cell.BeamPeralte = value),
            [SelectiveElementMeasures.Clear] = OfCell(cell => cell.Clear, (cell, value) => cell.Clear = OrEmpty(value)),
            // I-74 Lote 08 (ADR-0060): a whole number its domain already admitted.
            [SelectiveElementMeasures.PalletCount] = OfCell(cell => cell.PalletCount, (cell, value) => cell.PalletCount = (int)Math.Round(value)),
            [SelectiveElementMeasures.PalletDepth] = new PlaceField(
                (draft, at) => draft.Fondo(at.A)?.PalletDepth,
                (draft, at, value) => draft._state.ApplyPalletDepthToTargets(value)),
            [SelectiveElementMeasures.CabeceraDepth] = new PlaceField(
                (draft, at) => draft.Fondo(at.A) is { } fondo ? fondo.CabeceraDepthOverride ?? 0.0 : null,
                (draft, at, value) => draft._state.ApplyCabeceraDepthToTargets(OrEmpty(value))),
            [SelectiveElementMeasures.Separator] = new PlaceField(
                (draft, at) => at.A < draft._separators.Count ? draft._separators[at.A] : null,
                (draft, at, value) => draft._separators[at.A] = value),
            [SelectiveElementMeasures.FloorBeamRise] = new PlaceField(
                (draft, at) => draft.Front(at.A, at.B)?.FloorBeamRise,
                (draft, at, value) => draft._state.ApplyFloorBeamRiseToTargets(SelectiveFrontApplyScope.Front, at.B, value)),
            [SelectiveElementMeasures.HeaderHeight] = new PlaceField(
                (draft, at) => draft.Front(at.A, at.B) is { } front ? front.HeightOverride ?? 0.0 : null,
                (draft, at, value) => draft._state.ApplyBayHeightToTargets(SelectiveFrontApplyScope.Front, at.B, OrEmpty(value))),
            // I-74 Lote 06 (ADR-0058): a yes/no of a front, 1 or 0.
            [SelectiveElementMeasures.FloorBeam] = new PlaceField(
                (draft, at) => draft.Front(at.A, at.B) is { } front ? SelectiveYesNoProperties.Of(front.FloorBeam) : null,
                (draft, at, value) => draft._state.ApplyFloorBeamToTargets(SelectiveFrontApplyScope.Front, at.B, SelectiveYesNoProperties.Is(value))),
            [SelectiveElementMeasures.OwnPostPeralte] = new PlaceField(
                (draft, at) => at.A < draft._state.PostPeraltes.Count ? draft._state.PostPeraltes[at.A] : null,
                (draft, at, value) => draft._state.PostPeraltes[at.A] = value),
            // I-74 Lote 08 (ADR-0060): the counts of the structure. They are read here; WritePlaces puts them as their fields do.
            [SelectiveCountProperties.FondoFronts] = new PlaceField(
                (draft, at) => at.A < draft.FondoCount ? draft.FrontCount(at.A) : null,
                (draft, at, value) => { }),
            [SelectiveCountProperties.FrontLevels] = new PlaceField(
                (draft, at) => draft.Front(at.A, at.B) != null ? draft.LevelCount(at.A, at.B) : null,
                (draft, at, value) => { }),
            // I-74 Lote 07 (ADR-0059): the larguero of a cell, the number of its option; it takes a peralte it admits, as by hand.
            [SelectiveChoiceProperties.Beam] = new PlaceField(
                (draft, at) => draft._state.CellAt(Address(at)) is { } cell ? ChoiceCodes.OfOrNull(cell.BeamId) ?? 0.0 : null,
                (draft, at, value) => draft.PutBeam(draft._state.CellAt(Address(at)), ChoiceCodes.TextOf(value), draft.IsLinked(at.Of(SelectiveChoiceProperties.BackBeam)),
                    draft.IsLinked(at.Of(SelectiveElementMeasures.BeamPeralte)))),
            // I-74 Lote 12: the back larguero of a cell (I-75): the one it names, the front one when it has none. The one its variable gives is
            // kept as it says, the front one too: a later front larguero by hand is judged against it (SetBeam).
            [SelectiveChoiceProperties.BackBeam] = new PlaceField(
                (draft, at) => draft._state.CellAt(Address(at)) is { } cell ? ChoiceCodes.OfOrNull(SelectiveBackBeam.OrFront(cell.BackBeamId, cell.BeamId)) ?? 0.0 : null,
                (draft, at, value) =>
                {
                    var cell = draft._state.CellAt(Address(at));
                    cell.BackBeamId = ChoiceCodes.TextOf(value)?.Trim() ?? cell.BackBeamId;
                }),
            // I-78: the sides of a cell that carry a larguero; a number that is not an option leaves the ones it has.
            [SelectiveChoiceProperties.BeamSides] = new PlaceField(
                (draft, at) => draft._state.CellAt(Address(at)) is { } cell ? SelectiveBeamSidesOptions.Code(cell.BeamSides) : null,
                (draft, at, value) =>
                {
                    var cell = draft._state.CellAt(Address(at));
                    cell.BeamSides = SelectiveBeamSidesOptions.Of(value) ?? cell.BeamSides;
                }),
            // I-74 Lote 09 (ADR-0062): the tope and the parrilla of a box of the grid of the safety, in the selection that governs.
            [SelectiveElementMeasures.TopeCell] = OfSafety(SelectiveElementMeasures.TopeCell),
            [SelectiveElementMeasures.ParrillaCell] = OfSafety(SelectiveElementMeasures.ParrillaCell),
            // I-74 Lote 18: the sides of the botas and of the protector lateral of a post, and each level of its desviador.
            [SelectiveSafetyProperties.BotaPost] = OfSafety(SelectiveSafetyProperties.BotaPost),
            [SelectiveSafetyProperties.LateralPost] = OfSafety(SelectiveSafetyProperties.LateralPost),
            [SelectiveSafetyProperties.DesviadorLevel] = OfSafety(SelectiveSafetyProperties.DesviadorLevel),
            // I-74 Lote 11: the railing of the front and the back post of a post line (I-75); null where the field is read only (a structural
            // rack, or a post its fondo does not reach), so it has no element to link there.
            [SelectiveElementMeasures.RailingFront] = OfRailing(back: false),
            [SelectiveElementMeasures.RailingBack] = OfRailing(back: true),
            // I-74 Lote 10: a tramo of the «medio frente» of a front, in its fondo. The calculated one takes no length: it is what is left.
            [SelectiveElementMeasures.SegmentLength] = OfSegment(segment => segment.Length, (segment, value) => segment.Length = value, skipCalculated: true),
            [SelectiveElementMeasures.SegmentLoaded] = OfSegment(segment => SelectiveYesNoProperties.Of(segment.Loaded),
                (segment, value) => segment.Loaded = SelectiveYesNoProperties.Is(value), skipCalculated: false),
        };

        private static PlaceField OfRailing(bool back) => new PlaceField(
            (draft, at) => draft.HasRailing(at.A, back) ? draft.PostExtension(at.A, back) ?? 0.0 : null,
            (draft, at, value) =>
            {
                var list = back ? draft._state.PostBackExtensions : draft._state.PostFrontExtensions;
                while (list.Count < draft._state.PostPeraltes.Count) list.Add(0.0);
                list[at.A] = value;
            });

        // Whether the post line «post» has a front (or back) post that rises as a railing: formed cabeceras, and a fondo that reaches it.
        private bool HasRailing(int post, bool back)
            => RackFrames.HeaderConstructionRules.For(HeaderConstruction).HasRailingPosts && post >= 0 && post < _state.PostPeraltes.Count
               && PostExtensionReaches(post, back);

        /// <summary>
        /// I-74 Lote 11: why the rack cannot take a cabecera of <paramref name="construction"/>: it is structural, where no post rises as a
        /// railing, and a variable governs the railing of a post. Null when it can.
        /// </summary>
        private string RailingRefusal(FrameConstruction construction)
            => RackFrames.HeaderConstructionRules.For(construction).HasRailingPosts ? null
                : LinkedElements().FirstOrDefault(row => row.Place is { Kind: SelectivePlaceKind.FrontPost or SelectivePlaceKind.BackPost }) is { } row
                    ? StructuralRailingText + " " + LinkedElementReason(row)
                    : null;

        /// <summary>What the refusal of a structural cabecera with a railing linked says first (I-74 Lote 11).</summary>
        public const string StructuralRailingText = "No se cambió el tipo de cabecera: en una cabecera estructural los postes no suben como barandal.";

        private static PlaceField OfSegment(Func<SelectiveSegment, double> read, Action<SelectiveSegment, double> write, bool skipCalculated) => new PlaceField(
            (draft, at) => draft.SegmentsOf(at) is { } segments ? read(segments[at.C]) : null,
            (draft, at, value) =>
            {
                if (draft.SegmentsOf(at) is not { } segments || (skipCalculated && at.C == SelectiveMedioFrente.CalculatedIndex(segments))) return;
                write(segments[at.C], value);
                draft._state.ApplySegmentsToTargets(at.B, segments);
            });

        // A copy of the tramos of the front of a tramo, while the front is split and has that tramo; null otherwise.
        private List<SelectiveSegment> SegmentsOf(SelectivePlace at)
            => Front(at.A, at.B)?.Segments is { Count: >= 2 } segments && at.C < segments.Count ? segments.ToList() : null;

        private static PlaceField OfSafety(PropertyId measure) => new PlaceField(
            (draft, at) => draft.SafetyRow(measure, at) is { } row
                ? SelectiveLinkedValues.InFamily(row, draft.Holding(draft._safety), draft.LinkedContext, draft.StoredAt(at)) : null,
            (draft, at, value) =>
            {
                if (draft.SafetyRow(measure, at) is { } row)
                    SelectiveLinkedValues.WriteInFamily(row, draft.Holding(draft._safety), value, draft.LinkedContext, draft.StoredAt(at));
            });

        // The row of an element of the safety, when the draft has the element; null otherwise. Its family is asked by the reader.
        private SelectiveLinkedPropertyDescriptor SafetyRow(PropertyId measure, SelectivePlace at)
            => HasSafety(at) && LinkedContext.Properties.TryGetDescriptor(at.Of(measure), out var row) ? row : null;

        /// <summary>
        /// The value of a linked element of the safety with these selections instead of those of the draft (what «Editar seguridad…» would
        /// leave); null when they do not keep it.
        /// </summary>
        private double? SafetyWith(SelectiveLinkedPropertyDescriptor row, IEnumerable<SelectiveSafetySelection> selections)
            => HasSafety(row.Place.Value) ? SelectiveLinkedValues.InFamily(row, Holding(selections), LinkedContext, StoredAt(row.Place.Value)) : null;

        // A box of the grid exists while some fondo has that front with that larguero (ADR-0062 §1), read on the matrix of the draft; a post,
        // while the rack has it, and a level of its desviador, while the table of the safety shows it (I-74 Lote 18).
        private bool HasSafety(SelectivePlace at)
            => at.Kind switch
            {
                SelectivePlaceKind.Post => at.A < PostCount,
                SelectivePlaceKind.PostLevel => at.A < PostCount && (DesviadorColumns is not { } columns || at.B < columns.LevelsAt(at.A)),
                _ => Enumerable.Range(0, FondoCount).Any(fondo => Front(fondo, at.A) is { } front && at.B < SelectivePlaces.Largueros(front.LevelCount, front.FloorBeam)),
            };

        // Where the family keeps an element: a level of the desviador, in the column its post has in the grid (I-74 Lote 18).
        private SelectivePlace StoredAt(SelectivePlace at)
            => at.Kind == SelectivePlaceKind.PostLevel && DesviadorColumns?.KeyOf(at.A) is int key ? at with { A = key } : at;

        // The columns of the desviador in the last valid rack, or in the one that is being opened; null when neither is known.
        private SelectiveDesviadorColumns DesviadorColumns
        {
            get
            {
                if (System != null && !ReferenceEquals(_columnsOf, System))
                {
                    _columns = SelectiveDesviadorColumns.Of(System, Catalog);
                    _columnsOf = System;
                }

                return _columns;
            }
        }

        private SelectiveDesviadorColumns _columns;
        private SelectiveRackSystem _columnsOf;

        /// <summary>The levels of the desviador of each post of the rack, as the table of the safety shows them (I-74 Lote 18).</summary>
        public IReadOnlyList<int> DesviadorLevelsPerPost()
            => Enumerable.Range(0, PostCount).Select(post => System == null ? 0 : DesviadorColumns.LevelsAt(post)).ToList();

        /// <summary>
        /// I-74 Lote 18: the levels the desviador has off are kept by column of its grid, and a medio frente that appears or leaves moves the
        /// columns after it. Each post keeps its levels: the marks go with it, in the draft and in what this recomposition publishes.
        /// </summary>
        private void MoveDesviador(SelectivePalletDesign design, SelectiveRackSystem system)
        {
            if (System == null || DesviadorOf(_safety)?.DesviadorOffCells.Count is null or 0) return;
            var before = DesviadorColumns;
            var after = SelectiveDesviadorColumns.Of(system, Catalog);
            if (!before.Shifts(after)) return;
            foreach (var selections in new IEnumerable<SelectiveSafetySelection>[] { _safety, design.SafetySelections, system.SafetySelections })
            {
                before.Move(DesviadorOf(selections), after);
            }
        }

        private SelectiveSafetySelection DesviadorOf(IEnumerable<SelectiveSafetySelection> selections)
            => SelectiveSafetyFamilies.SelectedOfType(selections, Catalog.SafetyElements, SelectiveSafetyDefaults.DesviadorType);

        // Why the draft cannot read the family of an element that is there (missing, twice or unknown), in a sentence; null otherwise.
        private string FamilyProblemOf(SelectiveLinkedPropertyDescriptor row)
            => row.Target is SelectiveLinkedTarget.FamilyPlace && HasSafety(row.Place.Value)
                ? SelectiveLinkedValues.LocateFamily(row, Holding(_safety), LinkedContext).Problem
                : null;

        // The larguero of one cell and the peralte it takes: the one the cell has when the catalog admits it, else the first one it admits.
        private void PutBeam(SelectiveEditorCell cell, string beamId, bool backLinked = false, bool peralteLinked = false)
        {
            if (cell == null || string.IsNullOrWhiteSpace(beamId)) return;
            cell.BeamId = beamId.Trim();
            // I-75 (al juntar con I-74, como la copia combinada validada): a back larguero equal to the new front one goes back to
            // «igual que el delantero». I-74 Lote 12: not one its variable governs, which keeps what the variable says.
            if (!backLinked && string.Equals(cell.BackBeamId?.Trim(), cell.BeamId, StringComparison.OrdinalIgnoreCase)) cell.BackBeamId = null;
            // I-74 Lote 13: not a peralte its variable governs, which keeps what the variable says (the window judged it before).
            var allowed = BeamPeraltes(cell.BeamId);
            if (!peralteLinked && allowed.Count > 0 && !allowed.Any(p => Shown(p) == Shown(cell.BeamPeralte))) cell.BeamPeralte = allowed[0];
        }

        private static PlaceField OfCell(Func<SelectiveEditorCell, double?> read, Action<SelectiveEditorCell, double> write) => new PlaceField(
            (draft, at) => draft._state.CellAt(Address(at)) is { } cell ? read(cell) ?? 0.0 : null,
            (draft, at, value) => write(draft._state.CellAt(Address(at)), value));

        private static SelectiveCellAddress Address(SelectivePlace at) => new SelectiveCellAddress(at.A, at.B, at.C);

        private static double? OrEmpty(double value) => value > 0.0 ? value : null;

        // The field of the row of an element; null for one the draft does not hold (a set of another test).
        private static PlaceField FieldOf(SelectiveLinkedPropertyDescriptor row)
            => row.Place.HasValue && PlaceFields.TryGetValue(SelectivePlace.BaseOf(row.PropertyId), out var field) ? field : null;

        private double? ReadPlace(SelectiveLinkedPropertyDescriptor row) => FieldOf(row)?.Read(this, row.Place.Value);

        // Writes values that are known to be there; the caller recomposes. Every operation of the state writes the fondo it is aimed at. Why a
        // count could not be put (I-74 Lote 08), or null.
        private string WritePlaces(IEnumerable<(SelectiveLinkedPropertyDescriptor Row, double Value)> writes)
        {
            var all = writes.ToList();
            foreach (var (row, value) in all.Where(write => !SelectiveCountProperties.IsCount(write.Row.PropertyId)))
            {
                var at = row.Place.Value;
                if (at.Kind is SelectivePlaceKind.Fondo or SelectivePlaceKind.Front or SelectivePlaceKind.Segment) _state.SetTargetFondos(new[] { at.A });
                FieldOf(row).Write(this, at, value);
            }

            Commit();
            AimAtScope();

            // I-74 Lote 08 (ADR-0060 §4): the counts last, each one as typed in its field.
            var counts = all.Where(write => SelectiveCountProperties.IsCount(write.Row.PropertyId)).ToList();
            return counts.Count > 0 ? SelectiveStructureCounts.Put(this, counts) : null;
        }

        /// <summary>The measures of an element that can be linked.</summary>
        public IReadOnlyList<PropertyId> ElementMeasures => LinkedContext.Properties.OfElements().Select(row => row.PropertyId).ToList();

        /// <summary>The identity of <paramref name="measure"/> in each of those elements the rack has, in their order.</summary>
        public IReadOnlyList<PropertyId> ElementsOf(PropertyId measure, IEnumerable<SelectivePlace> places)
            => places.Select(place => place.Of(measure)).Where(property => EffectiveOf(property).HasValue).ToList();

        /// <summary>
        /// What governs those elements, as one field shows it: the state they share (the same source, or the same number); «varied» when they
        /// do not, or absent when there is none.
        /// </summary>
        public LinkedPropertyEditState StateOf(IReadOnlyList<PropertyId> elements)
        {
            LinkedPropertyEditState first = null;
            var same = true;
            foreach (var element in elements)
            {
                var state = StateOf(element);
                first ??= state;
                same &= state.Source.Equals(first.Source) && (state.Source.Kind != LinkedPropertySourceKind.Literal || state.CommittedLiteral.Equals(first.CommittedLiteral));
            }

            return first == null ? LinkedPropertyEditState.Absent
                : same ? first
                : elements.Any(IsLinked) ? LinkedPropertyEditState.VariedLinked : LinkedPropertyEditState.Varied;
        }

        private LinkedPropertyEditState StateOf(PropertyId element)
            => IsLinked(element) ? _linkedStates[element]
                : EffectiveOf(element) is double value ? LinkedPropertyEditState.Literal(value) : LinkedPropertyEditState.Absent;

        /// <summary><see cref="AdmitLinked(PropertyId, LinkedPropertyEditState, double)"/> for several elements of one measure, in one check.</summary>
        public string AdmitLinked(IReadOnlyList<PropertyId> elements, LinkedPropertyEditState candidate, double effective)
            => CalculatedSegmentRefusal(elements, candidate) ?? TemplatedRefusal(WritesOf(elements, candidate, effective), out var free) ?? Admit(free);

        /// <summary>I-74 Lote 10: why the length of the calculated tramo is not linked: it has none, it is what is left of the front.</summary>
        public const string CalculatedSegmentText = "El tramo calculado no lleva longitud: es lo que sobra del frente. Vincula la longitud de otro tramo, o marca otro como calculado.";

        private string CalculatedSegmentRefusal(IReadOnlyList<PropertyId> elements, LinkedPropertyEditState state)
            => state != null && state.Source.Kind != LinkedPropertySourceKind.Literal && elements.Any(IsCalculatedSegment) ? CalculatedSegmentText : null;

        // The length of a tramo that is the calculated one of its front.
        private bool IsCalculatedSegment(PropertyId element)
            => SelectivePlace.BaseOf(element) == SelectiveElementMeasures.SegmentLength
               && LinkedContext.Properties.TryGetDescriptor(element, out var row) && row.Place is { } at
               && SegmentsOf(at) is { } segments && at.C == SelectiveMedioFrente.CalculatedIndex(segments);

        /// <summary>
        /// I-74 Lote 10: why the tramos <paramref name="written"/> of <paramref name="front"/> are not applied in the fondos of the scope: they
        /// change or take away a tramo a variable governs, or make its length the calculated one. Null when they leave every linked tramo as
        /// it is. The tramos the variable governs are changed in the variable, or unlinked first.
        /// </summary>
        private string LinkedSegmentRefusal(int front, IReadOnlyList<SelectiveSegment> written)
            => LinkedSegmentRows(front).Select(row => KeepsLinkedSegment(row, written) ? null : "No se aplicaron los tramos: " + LinkedElementReason(row))
                .FirstOrDefault(refusal => refusal != null);

        // The links of the tramos of «front» in the fondos of the scope, by position.
        private IEnumerable<SelectiveLinkedPropertyDescriptor> LinkedSegmentRows(int front)
            => LinkedElements().Where(row => row.Place is { Kind: SelectivePlaceKind.Segment } at && at.B == front && ScopeFondos.Contains(at.A))
                .OrderBy(row => row.Place.Value, SelectivePlace.ByPosition);

        /// <summary>
        /// I-74 Lote 10 (revisión independiente, hallazgo 2): the table of the tramos shows a length with three decimals, as every length of
        /// the window, and a variable may give more. A linked length that comes back as the table shows it is the one the variable gave: it
        /// keeps its exact number, so a change of another tramo is not refused for the decimals nobody saw.
        /// </summary>
        private void HoldLinkedLengths(int front, IList<SelectiveSegment> written)
        {
            foreach (var row in LinkedSegmentRows(front).Where(row => SelectivePlace.BaseOf(row.PropertyId) == SelectiveElementMeasures.SegmentLength))
            {
                var at = row.Place.Value;
                if (SegmentsOf(at) is { } now && at.C < written.Count && Shown(written[at.C].Length) == Shown(now[at.C].Length))
                    written[at.C].Length = now[at.C].Length;
            }
        }

        private bool KeepsLinkedSegment(SelectiveLinkedPropertyDescriptor row, IReadOnlyList<SelectiveSegment> written)
        {
            var rest = written.Count >= 2 ? SelectiveMedioFrente.CalculatedIndex(written) : -1;
            if (written.Count >= 2 && rest < 0) rest = written.Count - 1;
            var at = row.Place.Value;
            var now = SegmentsOf(at);
            if (now == null) return true;
            var length = SelectivePlace.BaseOf(row.PropertyId) == SelectiveElementMeasures.SegmentLength;
            return at.C < written.Count && written.Count >= 2
                   && (length ? at.C != rest && Math.Abs(written[at.C].Length - now[at.C].Length) < 1e-6 : written[at.C].Loaded == now[at.C].Loaded);
        }

        /// <summary>
        /// <see cref="SetLinkedSource(PropertyId, LinkedPropertyEditState, double)"/> for several elements of one measure: all of them take the
        /// source and the value, or none does. Each one keeps its OWN number behind the link. What a frente or level template gives is left out
        /// and said (<see cref="SelectiveDraftEdit.Templated"/>), as the other writes of the cells and the fronts do (I-76).
        /// </summary>
        public SelectiveDraftEdit SetLinkedSource(IReadOnlyList<PropertyId> elements, LinkedPropertyEditState state, double effective)
        {
            if (CalculatedSegmentRefusal(elements, state) is { } refusal) return SelectiveDraftEdit.Refuse(refusal);
            var asked = WritesOf(elements, state, effective);
            if (TemplatedRefusal(asked, out var free) is { } templated) return SelectiveDraftEdit.Refuse(templated);
            var edit = Write(free);
            return edit.Refused ? edit : edit with { Templated = asked.Count - free.Count };
        }

        // The writes of elements no template gives; why none is left, or null. A number that leaves the value as it is (an unlink) changes
        // nothing the template gives.
        private string TemplatedRefusal(IReadOnlyList<LinkedWrite> writes, out IReadOnlyList<LinkedWrite> free)
        {
            free = writes.Where(write => !IsTemplated(write.Row) || (!write.IsLinked && EffectiveOf(write.Property) == write.Effective)).ToList();
            return writes.Count > 0 && free.Count == 0 ? TemplatedCellsText : null;
        }

        private bool IsTemplated(SelectiveLinkedPropertyDescriptor row)
        {
            if (row.Place is not { } at) return false;
            var measure = SelectivePlace.BaseOf(row.PropertyId);
            return SelectiveTemplateLinkGuard.IsOfCell(measure) ? SystemTemplateGiving(at.A, at.B, at.C) != null
                : SelectiveTemplateLinkGuard.IsOfFrente(measure) && FrenteTemplateAt(at.A, at.B) != null;
        }

        /// <summary>«Desvincular» of several elements that are not governed alike: each linked one stays with the value it has now.</summary>
        public SelectiveDraftEdit Unlink(IReadOnlyList<PropertyId> elements)
            => Write(elements.Where(IsLinked).Select(element => WriteOf(element, LinkedPropertyEditState.Literal(EffectiveOf(element).Value), EffectiveOf(element).Value)).ToList());

        private IReadOnlyList<LinkedWrite> WritesOf(IReadOnlyList<PropertyId> elements, LinkedPropertyEditState state, double effective)
        {
            if (state == null) throw new ArgumentNullException(nameof(state));
            return elements.Select(element => WriteOf(element,
                state.Source.Kind == LinkedPropertySourceKind.Literal ? state : LinkedPropertyEditState.Create(LiteralOf(element), state.Source), effective)).ToList();
        }

        // The number that stays behind a link: the one that was already there, or the one the element has.
        private double LiteralOf(PropertyId element)
            => IsLinked(element) ? _linkedStates[element].CommittedLiteral : EffectiveOf(element) ?? 0.0;

        /// <summary>
        /// The linked boxes of the grid of the family <paramref name="type"/> (I-74 Lote 09, ADR-0062 §5), in the order of their boxes, with
        /// what they are called («el tope de F2 · larguero 2») and what governs them: they leave with the family, and the question of removing
        /// it names them.
        /// </summary>
        public IReadOnlyList<(PropertyId Property, string WithArticle, LinkedPropertyEditState State)> LinkedBoxesOf(string type)
            => LinkedElements()
                .Where(row => row.Target is SelectiveLinkedTarget.FamilyPlace element && string.Equals(element.Type, type, StringComparison.OrdinalIgnoreCase))
                .OrderBy(row => row.Place.Value, SelectivePlace.ByPosition)
                .Select(row => (row.PropertyId, row.Text?.WithArticle ?? TitleOf(row), _linkedStates[row.PropertyId]))
                .ToList();

        // The rows of the elements a source governs now.
        private IEnumerable<SelectiveLinkedPropertyDescriptor> LinkedElements()
        {
            foreach (var property in _linkedStates.Keys.Where(IsLinked))
            {
                if (LinkedContext.Properties.TryGetDescriptor(property, out var row) && row.Place.HasValue) yield return row;
            }
        }

        // The link of a family or of an element leaves with it; back in the rack, it has none (Lote 03, V3 §6.1; CD-L03-04).
        private void SyncLinks(IEnumerable<PropertyId> properties)
        {
            foreach (var property in properties.Where(_linkedStates.ContainsKey).ToList())
            {
                var value = EffectiveOf(property);
                if (value.HasValue != _linkedStates[property].IsAbsent) continue; // still there, whatever its variant, or still out
                _linkedStates[property] = value.HasValue ? LinkedPropertyEditState.Literal(value.Value) : LinkedPropertyEditState.Absent;
                _linkedEffective.Remove(property);
                _linkedNames.Remove(property);
            }
        }

        // I-74 Lote 18: a level of the desviador is counted over the rack resolved (two largueros at the same height are one), so the link of one
        // that is no longer there leaves when the rack is recomposed, and not with the larguero that took it away.
        private void DropGoneLevels()
        {
            foreach (var row in LinkedElements().Where(row => row.ElementKind == SelectivePlaceKind.PostLevel && !HasSafety(row.Place.Value)).ToList())
            {
                _linkedStates[row.PropertyId] = LinkedPropertyEditState.Absent;
                _linkedEffective.Remove(row.PropertyId);
                _linkedNames.Remove(row.PropertyId);
            }
        }

        private void SyncLinksOfElements()
            => SyncLinks(_linkedStates.Keys.Where(property => LinkedContext.Properties.TryGetDescriptor(property, out var row) && row.Place.HasValue));

        // The posts follow the fronts, and their links follow them.
        private void SyncPosts()
        {
            _state.SyncPostCabeceras();
            SyncLinksOfElements();
        }

        /// <summary>
        /// The links of those elements end, each one with the number it has now: a gesture that takes the measure away («Restaurar layout…»,
        /// «Aplicar a todos») says so and takes the link with it. The caller writes and recomposes.
        /// </summary>
        internal void DropLinks(IEnumerable<PropertyId> elements)
        {
            foreach (var element in elements.Where(IsLinked).ToList())
            {
                _linkedStates[element] = LinkedPropertyEditState.Literal(EffectiveOf(element) ?? 0.0);
                _linkedEffective.Remove(element);
                _linkedNames.Remove(element);
            }
        }

        // Why a write that went round the links of the elements is not composed: what governs it, and the two ways out.
        private string LinkedElementReason(SelectiveLinkedPropertyDescriptor row)
        {
            var feminine = row.Text?.Feminine != false;
            var name = _linkedStates[row.PropertyId].IsExpression ? "una fórmula"
                : _linkedNames.TryGetValue(row.PropertyId, out var variable) && !string.IsNullOrWhiteSpace(variable) ? "la variable de proyecto «" + variable.Trim() + "»"
                : "una variable de proyecto";
            return TitleOf(row) + ": " + (feminine ? "la" : "lo") + " gobierna " + name + ". Para " + (feminine ? "cambiarla" : "cambiarlo")
                   + (row.Domain == LinkedPropertyDomain.YesNo ? ", escribe Sí o No en su campo o "
                       : row.Domain == LinkedPropertyDomain.Choice ? ", cambia la opción de su variable en «Variables» o " // I-74 Lote 07: its list is read only
                       : ", escribe un número en su campo o ") // I-74 Lote 06
                   + (feminine ? "desvincúlala." : "desvincúlalo.");
        }
    }
}
