using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using RackCad.Application.ProjectVariables;
using RackCad.Application.Systems.Selective;
using RackCad.Domain.RackFrames;
using RackCad.Domain.Systems.Selective;

namespace RackCad.Application.VentanaRackCad
{
    /// <summary>The own peralte one post had before «Aplicar a todos» took it away (T5 pp), and whether a link governed it (I-74 Lote 04).</summary>
    public sealed record SelectiveOwnPostPeralte(int Post, double Peralte, bool Linked = false);

    /// <summary>
    /// What «Aplicar a todos» of «Avanzado» › «Postes y cabeceras» did in the draft of a Selectivo (I-64, fifth batch, part pp; the request of
    /// the Owner of 2026-11-26: «no hay forma de colocar un peralte de poste en todos los postes, tienes que ir uno por uno»). The peralte is
    /// the one of the rack now and no post keeps an own one; <see cref="Removed"/> are the own peraltes it took away, in the order of the posts,
    /// and <see cref="PlatesKept"/> the custom cabeceras whose base plates keep a peralte of their own (they do not follow the post). The draft
    /// is recomposed already (the check of the «medios frentes» needs it); the caller may recompose again, as after every write.
    /// </summary>
    public sealed record SelectivePeralteForAllPosts(
        SelectiveDraftEdit Edit,
        double Peralte,
        IReadOnlyList<SelectiveOwnPostPeralte> Removed,
        bool RackPeralteChanged,
        IReadOnlyList<string> PlatesKept)
    {
        public bool Refused => Edit.Refused;

        /// <summary>Whether the draft changed: the peralte of the rack, or at least one own peralte taken away.</summary>
        public bool Changed => !Refused && (RackPeralteChanged || Removed.Count > 0);

        /// <summary>
        /// What the editor says (the message of the Owner's request says how many own peraltes it took away), the base plates that keep their
        /// own peralte, and what «Descartar» does for that rack: a rack of the drawing goes back to what was last read or written, a new
        /// Selectivo to how it opened (T6 ui, UT-S11). T6 ui (point 8): with <paramref name="canDiscard"/> false (the draft is again what the
        /// drawing has, so «Descartar» is off) it says nothing of «Descartar»; <paramref name="copy"/>, a copy of «Duplicar» (correction 1).
        /// </summary>
        public string NoticeFor(bool newRack, bool canDiscard = true, bool copy = false)
        {
            if (Refused) return Edit.Error;
            var peralte = Num(Peralte) + " in";
            var plates = PlatesKept.Count == 0 ? string.Empty : " " + SelectiveDraftEditor.OwnPlatePeralteText(PlatesKept);
            if (!Changed) return "Todos los postes ya tienen " + peralte + " y ninguno tiene peralte propio: el borrador no cambió." + plates;

            var removed = Removed.Count == 0
                ? "ningún poste tenía peralte propio"
                : "se " + (Removed.Count == 1 ? "quitó 1 peralte propio" : "quitaron " + Removed.Count.ToString(CultureInfo.InvariantCulture) + " peraltes propios")
                  + " (" + string.Join(", ", Removed.Select(r => "P" + (r.Post + 1).ToString(CultureInfo.InvariantCulture) + ": " + Num(r.Peralte) + " in" + (r.Linked ? " con vínculo" : string.Empty))) + ")";
            return "Peralte de " + peralte + " en todos los postes del borrador: " + removed + "." + plates
                   + (canDiscard ? " " + SelectiveLayoutRestoreResult.DiscardTextOf(newRack, copy) : string.Empty);
        }

        internal static SelectivePeralteForAllPosts Refuse(string error)
            => new SelectivePeralteForAllPosts(SelectiveDraftEdit.Refuse(error), 0.0, Array.Empty<SelectiveOwnPostPeralte>(), false, Array.Empty<string>());

        private static string Num(double value) => value.ToString("0.###", CultureInfo.InvariantCulture);
    }

    /// <summary>
    /// T5 pp: one peralte for every post of a Selectivo in one gesture. Until now the peralte of the rack («Peralte del poste») only reached the
    /// posts with no own peralte, and taking the own ones away was one box at a time in «Avanzado» (or «Restaurar layout…» › «Peraltes
    /// propios», which also takes the rest of the layout). The own peralte is of the post in every fondo (the authority of
    /// <c>SelectiveEditorState.PostPeraltes</c>), so this write is of the whole rack, whatever the fondos of the view are.
    /// <para>
    /// Correction 1 of the review: a larger peralte makes every intermediate post of a «medio frente» take more of its front (the troquel of the
    /// larguero slides with the peralte of the post), so a split can stop fitting and the resolver would draw the whole front with no notice
    /// (DG-10). Both writes of the peralte of the rack here («Aplicar a todos» and <see cref="SetRackPostPeralte"/>, the box of «Lo esencial»)
    /// recompose and check every split front with <see cref="SelectiveSegmentFit.Of"/>: a split that fitted and no longer does undoes the
    /// write, all of it, and refuses it with the front and the reason. A split that did not fit before is not a reason (it was drawn whole
    /// already).
    /// </para>
    /// </summary>
    public sealed partial class SelectiveDraftEditor
    {
        /// <summary>The text of a peralte that is not a number greater than zero.</summary>
        public const string InvalidAllPostsPeralteText = "El peralte de poste debe ser un número mayor que cero.";

        /// <summary>The posts with an own peralte now, in their order, with that peralte.</summary>
        public IReadOnlyList<SelectiveOwnPostPeralte> OwnPostPeraltes()
            => Enumerable.Range(0, PostCount)
                .Where(post => PostPeralteOverride(post).HasValue)
                .Select(post => new SelectiveOwnPostPeralte(post, PostPeralteOverride(post).Value, IsLinked(SelectivePlace.Post(post).Of(SelectiveElementMeasures.OwnPostPeralte))))
                .ToList();

        /// <summary>
        /// Correction 3 of the review: the custom cabeceras («P2», «P2 · Fondo 1») whose base plates have a peralte of their own
        /// (<c>PeralteOverride</c> of the left or the right plate). Those plates keep it when the peralte of the post changes.
        /// </summary>
        public IReadOnlyList<string> CabecerasWithOwnPlatePeralte()
        {
            var list = new List<string>();
            for (var fondo = 0; fondo < FondoCount; fondo++)
            {
                for (var post = 0; post <= FrontCount(fondo); post++)
                {
                    var cabecera = _state.CabeceraAt(fondo, post);
                    if (cabecera?.LeftBasePlate?.PeralteOverride != null || cabecera?.RightBasePlate?.PeralteOverride != null)
                        list.Add(CabeceraWhere(fondo, post));
                }
            }

            return list;
        }

        /// <summary>«La cabecera personalizada de P2 tiene placas base con peralte propio: no cambian con el poste.» (or the plural).</summary>
        public static string OwnPlatePeralteText(IReadOnlyList<string> cabeceras)
        {
            if (cabeceras == null || cabeceras.Count == 0) return string.Empty;
            var names = cabeceras.Count == 1 ? cabeceras[0] : string.Join(", ", cabeceras.Take(cabeceras.Count - 1)) + " y " + cabeceras[cabeceras.Count - 1];
            return cabeceras.Count == 1
                ? "La cabecera personalizada de " + names + " tiene placas base con peralte propio: no cambian con el poste."
                : "Las cabeceras personalizadas de " + names + " tienen placas base con peralte propio: no cambian con el poste.";
        }

        /// <summary>
        /// «Aplicar a todos»: <paramref name="peralte"/> becomes the peralte of the rack and every own peralte goes, so every post of every
        /// fondo takes it. A value that is not a number greater than zero writes nothing; a «medio frente» that would stop fitting writes
        /// nothing either (correction 1 of the review), and the refusal names it.
        /// </summary>
        public SelectivePeralteForAllPosts SetPeralteForAllPosts(double peralte)
        {
            if (IsLinked(Peralte)) return SelectivePeralteForAllPosts.Refuse(LinkedPeralteReason()); // I-74: a source governs it (I-03, I-17)
            if (!(peralte > 0.0) || double.IsInfinity(peralte)) return SelectivePeralteForAllPosts.Refuse(InvalidAllPostsPeralteText);
            if (HeaderConstruction == FrameConstruction.StructuralBolted && Math.Abs(PostPeralte - peralte) > 1e-9)
                return SelectivePeralteForAllPosts.Refuse("Para cambiar el peralte estructural, elige el poste en «Rack».");

            var removed = OwnPostPeraltes();
            var plates = CabecerasWithOwnPlatePeralte();
            var rackChanged = Math.Abs(PostPeralte - peralte) > 1e-9;
            var previousRack = PostPeralte;
            var previousOwn = _state.PostPeraltes.ToList();
            var linked = new LinkedSnapshot(_linkedStates, _linkedEffective, _linkedNames);
            var refusal = KeepingTheSplits(peralte, () =>
            {
                DropLinks(removed.Select(own => SelectivePlace.Post(own.Post).Of(SelectiveElementMeasures.OwnPostPeralte)));
                PostPeralte = peralte;
                for (var post = 0; post < _state.PostPeraltes.Count; post++) _state.PostPeraltes[post] = 0.0;
            }, () =>
            {
                linked.RestoreInto(_linkedStates, _linkedEffective, _linkedNames);
                PostPeralte = previousRack;
                for (var post = 0; post < _state.PostPeraltes.Count && post < previousOwn.Count; post++) _state.PostPeraltes[post] = previousOwn[post];
            });
            if (refusal != null) return SelectivePeralteForAllPosts.Refuse(refusal);
            return new SelectivePeralteForAllPosts(new SelectiveDraftEdit(PostCount, 0, null), peralte, removed, rackChanged, plates);
        }

        /// <summary>
        /// The peralte of the rack alone («Lo esencial» › «Peralte de poste»): the own peraltes stay. A «medio frente» that would stop fitting
        /// writes nothing (correction 1 of the review), as «Aplicar a todos».
        /// </summary>
        public SelectiveDraftEdit SetRackPostPeralte(double peralte)
        {
            if (IsLinked(Peralte)) return SelectiveDraftEdit.Refuse(LinkedPeralteReason()); // I-74: a source governs it (I-17)
            if (!(peralte > 0.0) || double.IsInfinity(peralte)) return SelectiveDraftEdit.Refuse(InvalidAllPostsPeralteText);
            var previous = PostPeralte;
            var refusal = KeepingTheSplits(peralte, () => PostPeralte = peralte, () => PostPeralte = previous);
            return refusal != null ? SelectiveDraftEdit.Refuse(refusal) : new SelectiveDraftEdit(1, 0, null);
        }

        /// <summary>
        /// The value of <paramref name="property"/> in the draft (I-74 Lote 02, Proposal V3 §2; Lote 03: one for each rack row of its context).
        /// </summary>
        public double ValueOf(PropertyId property)
            => !_values.TryGetValue(property, out var value) ? throw new ArgumentException(NotOfTheDraft(property), nameof(property))
                : property == SelectiveCountProperties.Fondos ? FondoCount // the count is the structure (I-74 Lote 08, ADR-0060 §5)
                : property == SelectiveChoiceProperties.HeaderType ? HeaderTypes.Of(HeaderConstruction) // and so is the type (Lote 18)
                : value;

        /// <summary>Puts <paramref name="value"/> as the value of <paramref name="property"/> in the draft (the pair of <see cref="ValueOf"/>).</summary>
        public void PutValue(PropertyId property, double value)
        {
            if (!_values.ContainsKey(property)) throw new ArgumentException(NotOfTheDraft(property), nameof(property));
            if (property == SelectiveCountProperties.Fondos)
            {
                SetFondoCount((int)Math.Round(value)); // as typed in «Fondos»: its domain already admitted it (ADR-0060 §4)
                return;
            }

            if (property == SelectiveChoiceProperties.HeaderType)
            {
                PutHeaderType(value); // the domain of its list already admitted it (Lote 18)
                return;
            }

            _values[property] = value;
        }

        // Puts the value of a row where the draft holds it: for a family, the selection that governs. Why it cannot; null when it did.
        private string Hold(SelectiveLinkedPropertyDescriptor row, double value)
        {
            if (row.Place.HasValue)
            {
                if (!ReadPlace(row).HasValue) return (FamilyProblemOf(row) ?? "No se aplicó nada: " + row.Place.Value.Missing) + ".";
                return WritePlaces(new[] { (row, value) });
            }

            if (row.Target is SelectiveLinkedTarget.Family)
            {
                if (!SelectiveLinkedValues.TryWrite(row, Holding(_safety), value, LinkedContext, out var problem)) return problem + ".";
                if (row.PropertyId == SelectiveSafetyProperties.TopeWhere) PutAgainst();
                return null;
            }

            if (row.PropertyId == SelectiveChoiceProperties.HeaderType) return PutHeaderType(value);
            PutValue(row.PropertyId, value);
            return null;
        }

        private static string NotOfTheDraft(PropertyId property) => "La propiedad '" + property + "' no es del borrador del Selectivo.";

        // The descriptor of a property of the catalogue; a property that is not one is not of the draft (as ValueOf).
        private SelectiveLinkedPropertyDescriptor DescriptorOf(PropertyId property)
            => LinkedContext.Properties.TryGetDescriptor(property, out var descriptor)
                ? descriptor
                : throw new ArgumentException(NotOfTheDraft(property), nameof(property));

        /// <summary>
        /// The ATOMIC admission of a confirmation of a linkable property of the window (I-74 Lote 02, Proposal V3 §4.1), the one the linked
        /// session of its item asks (<see cref="LinkedPropertyAdmission"/>): <paramref name="candidate"/> is the state that would be committed
        /// and <paramref name="effective"/> the value it would put in force. It checks, in this order: the domain of the descriptor of
        /// <paramref name="property"/> (<see cref="LinkedPropertyDomains.Accepts"/>, a finite number; for the peralte with the text of the
        /// Lote 01, <see cref="InvalidAllPostsPeralteText"/>); for the peralte, that the rack is formed when the candidate is linked
        /// (<see cref="SelectiveFormedOnlyBinding"/>); and, for every row (Lote 03: what it enters is not asked by name), that no «medio
        /// frente» stops fitting (<see cref="SelectiveSplitFitGuard"/>, over a copy of the last valid design with the value put). On a
        /// structural rack the peralte is the one of its post (<see cref="Recompose"/> puts it), so a peralte there leaves the medios frentes
        /// as they are; the horizontal holgura is guarded there too. It answers null, or the reason; it changes nothing: the write is
        /// <see cref="SetLinkedSource"/>.
        /// </summary>
        public string AdmitLinked(PropertyId property, LinkedPropertyEditState candidate, double effective)
            => Admit(new[] { WriteOf(property, candidate ?? throw new ArgumentNullException(nameof(candidate)), effective) });

        // One property of a confirmation: its row, the state it takes and the value that state puts in force.
        private sealed record LinkedWrite(SelectiveLinkedPropertyDescriptor Row, LinkedPropertyEditState State, double Effective)
        {
            internal PropertyId Property => Row.PropertyId;

            internal bool IsLinked => State.Source.Kind != LinkedPropertySourceKind.Literal;
        }

        // An own peralte written by hand as the one of the rack is «the one of the rack», and follows it (the rule of SetPostPeralte).
        private LinkedWrite WriteOf(PropertyId property, LinkedPropertyEditState state, double effective)
        {
            var row = DescriptorOf(property);
            return state.Source.Kind == LinkedPropertySourceKind.Literal && SelectivePlace.BaseOf(property) == SelectiveElementMeasures.OwnPostPeralte
                   && Math.Abs(effective - PostPeralte) < 1e-6
                ? new LinkedWrite(row, LinkedPropertyEditState.Literal(0.0), 0.0)
                : new LinkedWrite(row, state, effective);
        }

        private string Admit(IReadOnlyList<LinkedWrite> writes)
        {
            foreach (var write in writes)
            {
                var outOfDomain = DomainRefusal(write.Row, write.Effective, write.IsLinked);
                if (outOfDomain != null) return outOfDomain;
            }

            var rackPeralte = writes.FirstOrDefault(write => write.Property == Peralte);
            if (rackPeralte != null)
            {
                var formed = SelectiveFormedOnlyBinding.Refusal(HeaderConstruction, rackPeralte.IsLinked);
                if (formed != null) return formed;
            }

            // I-74 Lote 07 (ADR-0059): the post is linked only on a formed rack, as its peralte.
            var post = writes.FirstOrDefault(write => write.Property == SelectiveChoiceProperties.Post);
            if (post != null && SelectiveFormedOnlyBinding.Refusal(HeaderConstruction, false, post.IsLinked) is { } formedPost) return formedPost;

            // I-74 Lote 18: the type of the cabeceras, with what does not go on it.
            if (writes.FirstOrDefault(write => write.Property == SelectiveChoiceProperties.HeaderType) is { } type && HeaderTypes.Of(type.Effective) is { } construction
                && HeaderTypeRefusal(construction) is { } unfit) return unfit;

            if (Design == null || System == null) return null;
            if (rackPeralte != null && HeaderConstruction == FrameConstruction.StructuralBolted) return null;
            if (!SelectiveSplitFitGuard.HasCatalog(Catalog)) return writes.Any(write => write.Row.Fit != null) ? SelectiveSplitFitGuard.MissingCatalogText : null;

            try
            {
                var copy = Copy(Design);
                foreach (var write in writes)
                {
                    // I-74 Lote 18: an option this rack does not take from a variable; a number by hand is judged where it is written.
                    if (write.IsLinked && SelectiveLinkedValues.LinkRefusal(write.Row, copy, write.Effective, LinkedContext) is { } refused) return refused + ".";
                    if (!SelectiveLinkedValues.TryWrite(write.Row, copy, write.Effective, LinkedContext, out var problem)) return problem + ".";
                }

                // I-74 Lote 13: a larguero written here keeps the peralte its variable gives (it took the first one it admits): put back before
                // anything is judged, so a refusal names the peralte that goes (revisión independiente, hallazgo 4).
                var heldPeraltes = writes.Select(write => LinkedPeralteOf(write.Row)).OfType<PropertyId>().Distinct().ToList();
                foreach (var held in heldPeraltes)
                {
                    if (PeralteBack(copy, held) is { } failed) return failed + ".";
                }

                // I-74 Lote 12: the back larguero of a cell holds with its front one, as the list does by hand; and the two of a cell are not
                // linked at once.
                foreach (var write in writes)
                {
                    if (write.IsLinked && SelectiveLinkedValues.BothLinkedRefusal(write.Row, IsLinked) is { } both) return both + ".";
                    if (SelectiveLinkedValues.BackBeamRefusal(write.Row, copy, LinkedContext) is { } back) return back + ".";
                }

                // I-74 Lote 13: the peralte of a variable goes with the larguero of its cell, the one written here and the one kept.
                foreach (var write in writes)
                {
                    if (SelectiveLinkedValues.PeralteRefusal(write.Row, copy, LinkedContext) is { } peralte) return peralte + ".";
                }

                foreach (var held in heldPeraltes)
                {
                    if (LinkedContext.Properties.TryGetDescriptor(held, out var row) && SelectiveLinkedValues.PeralteRefusal(row, copy, LinkedContext) is { } kept)
                        return kept + ".";
                }

                var after = SelectiveSplitFitGuard.Fit(_resolver.Resolve(copy, Catalog), Catalog);
                var broken = SelectiveSplitFitGuard.Broken(SelectiveSplitFitGuard.Fit(System, Catalog), after);
                return SelectiveSplitFitGuard.DraftRefusal(ChangesOf(writes), broken, after) ?? ParrillaRefusal(writes);
            }
            catch (Exception ex)
            {
                return "No se pudo generar el sistema: " + ex.Message;
            }
        }

        // I-74 Lote 13: the peralte of the cell of a larguero written here, when a variable governs it; null for any other row.
        private PropertyId? LinkedPeralteOf(SelectiveLinkedPropertyDescriptor row)
            => row.Target is SelectiveLinkedTarget.Place { At: { } at } && SelectivePlace.BaseOf(row.PropertyId) == SelectiveChoiceProperties.Beam
               && IsLinked(at.Of(SelectiveElementMeasures.BeamPeralte))
                ? at.Of(SelectiveElementMeasures.BeamPeralte)
                : null;

        // The linked peralte put back in its cell of the copy (the larguero took the first one it admits); why it cannot be written, or null.
        private string PeralteBack(SelectivePalletDesign copy, PropertyId peralte)
        {
            if (!LinkedContext.Properties.TryGetDescriptor(peralte, out var row) || EffectiveOf(peralte) is not double value) return null;
            return SelectiveLinkedValues.TryWrite(row, copy, value, LinkedContext, out var problem) ? null : problem;
        }

        private static IReadOnlyList<SelectiveFitChange> ChangesOf(IReadOnlyList<LinkedWrite> writes)
            => writes.Select(write => new SelectiveFitChange(write.Property, write.Effective)).ToList();

        // The width of the parrilla follows the rule of the panel for a number: one that fits, and as many as the rack asks for (Lote 04). The
        // same width from another source, or unlinked, is not a new one: what no longer fits was not left so by this write.
        private string ParrillaRefusal(IReadOnlyList<LinkedWrite> writes)
        {
            var width = writes.FirstOrDefault(write => write.Property == SelectiveLinkedProperties.ParrillaWidth);
            var selection = width == null || EffectiveOf(width.Property) == width.Effective ? null : SelectiveSafetyFamilies.SelectedOfType(_safety, Catalog.SafetyElements, SelectiveSafetyDefaults.ParrillaType);
            if (selection != null) return SelectiveParrillaPlan.WidthRefusal(SelectiveParrillaPlan.Cells(System, Catalog), selection, width.Effective);

            // The count follows the rule of its field: as many as fit with the width it has (I-74 Lote 08, ADR-0060 §6).
            var count = writes.FirstOrDefault(write => write.Property == SelectiveNumberProperties.ParrillaCount);
            selection = count == null || EffectiveOf(count.Property) == count.Effective ? null : SelectiveSafetyFamilies.SelectedOfType(_safety, Catalog.SafetyElements, SelectiveSafetyDefaults.ParrillaType);
            return selection == null ? null
                : SelectiveParrillaPlan.TooMany(SelectiveParrillaPlan.OnCells(SelectiveParrillaPlan.Cells(System, Catalog), selection), selection.ParrillaFrente,
                    (int)Math.Round(count.Effective));
        }

        /// <summary>«<Título>: debe ser un número mayor que cero.», by the domain of the row (V3 §4.1); null when it admits the value.</summary>
        public string DomainRefusal(PropertyId property, double value) => DomainRefusal(DescriptorOf(property), value, linked: false);

        // An optional measure admits the empty field (0) by hand, and no link can give it (Lote 04, ADR-0056).
        private static string DomainRefusal(SelectiveLinkedPropertyDescriptor row, double value, bool linked)
        {
            if (double.IsFinite(value) && (linked ? LinkedPropertyDomains.Accepts(row.Domain, value) : row.AdmitsLiteral(value))) return null;
            return row.PropertyId == Peralte ? InvalidAllPostsPeralteText : TitleOf(row) + ": " + LinkedPropertyDomains.Requirement(row.Domain);
        }

        private static string TitleOf(SelectiveLinkedPropertyDescriptor row) => row.Text?.Title ?? row.Field?.ShortLabel ?? row.PropertyId.ToString();

        /// <summary>
        /// Puts <paramref name="state"/> as the source and the committed literal of <paramref name="property"/> and
        /// <paramref name="effective"/> as its value in the draft, atomically (I-74 Lote 02, Proposal V3 §4.1; the P-43 of the Lote 01 for
        /// every property): source, literal, design, system and the name shown of THAT property change together or not at all, and the other
        /// properties are not touched. It asks <see cref="AdmitLinked"/> first and recomposes; a refusal, a recomposition that fails or
        /// a «medio frente» that the recomposition leaves with no room puts
        /// everything back as it was (the same objects of design and system) and says why. The name of the variable that is shown stays only
        /// while the source is the same one.
        /// </summary>
        public SelectiveDraftEdit SetLinkedSource(PropertyId property, LinkedPropertyEditState state, double effective)
            => Write(new[] { WriteOf(property, state ?? throw new ArgumentNullException(nameof(state)), effective) });

        private SelectiveDraftEdit Write(IReadOnlyList<LinkedWrite> writes)
        {
            var admission = Admit(writes);
            if (admission != null) return SelectiveDraftEdit.Refuse(admission);

            var linked = new LinkedSnapshot(_linkedStates, _linkedEffective, _linkedNames);
            var elements = writes.Count > 0 && writes.All(write => write.Row.Place.HasValue);
            var previousValues = writes.Select(write => (write.Row, HeldBy(write.Row))).ToList();
            var previousPeralte = PostPeralte;
            var previousPost = PostId;
            var previousDesign = Design;
            var previousSystem = System;
            var previousProposed = _proposedFor;
            var previousBlock = OutputBlockReason;
            var previousError = LastError;
            var previousScope = FondoScope; // a count of fondos takes the view off a fondo it removes
            var previousSafety = CopySafety(); // a tramo moves the columns of the desviador and the place of the tope its fondo (I-74 Lote 18)

            // The links are put first, so no element that a write finds linked is asked with the value of before.
            foreach (var write in writes)
            {
                var hadState = _linkedStates.TryGetValue(write.Property, out var previousState);
                if (hadState || write.IsLinked || !write.Row.Place.HasValue) _linkedStates[write.Property] = write.State; // a number of an element is only of the design
                if (write.IsLinked || !write.Row.Place.HasValue) _linkedEffective[write.Property] = write.Effective;
                else _linkedEffective.Remove(write.Property);
                if (!hadState || !write.State.IsReference || !Equals(previousState?.Source, write.State.Source)) _linkedNames.Remove(write.Property);
            }

            var refusal = HoldAll(writes.Select(write => (write.Row, write.Effective)), elements);
            DropIdleSafety(); // I-74 Lote 18: a side unlinked at «Ninguno» leaves as by hand
            if (refusal != null) { /* said below, with everything put back */ }
            else if (!Recompose()) refusal = LastError;
            else if (previousSystem != null && SelectiveSplitFitGuard.HasCatalog(Catalog))
            {
                var after = SelectiveSplitFitGuard.Fit(System, Catalog);
                var broken = SelectiveSplitFitGuard.Broken(SelectiveSplitFitGuard.Fit(previousSystem, Catalog), after);
                refusal = SelectiveSplitFitGuard.DraftRefusal(ChangesOf(writes), broken, after);
            }

            if (refusal == null) return new SelectiveDraftEdit(writes.Count, 0, null);

            // I-74 Lote 08 (ADR-0060): a count took elements away or made copies, and putting the number of before back would not bring
            // them back as they were: the whole last valid state comes back.
            if (writes.Any(write => SelectiveCountProperties.IsCount(write.Property)))
            {
                Design = previousDesign;
                System = previousSystem;
                RestoreLastValid();
                SetFondoScope(previousScope); // the fondos came back, and so does the fondo that was in view
                linked.RestoreInto(_linkedStates, _linkedEffective, _linkedNames);
                _proposedFor = previousProposed;
                OutputBlockReason = previousBlock;
                LastError = previousError;
                return SelectiveDraftEdit.Refuse(refusal);
            }

            Design = previousDesign;
            System = previousSystem;
            TakeSafety(previousSafety);
            HoldAll(previousValues, elements);
            linked.RestoreInto(_linkedStates, _linkedEffective, _linkedNames);
            PostPeralte = previousPeralte; // a recomposition of a structural rack puts the peralte of its post
            PostId = previousPost;
            _proposedFor = previousProposed;
            OutputBlockReason = previousBlock;
            LastError = previousError;
            return SelectiveDraftEdit.Refuse(refusal);
        }

        /// <summary>
        /// The ATOMIC admission of a confirmation of «Peralte del poste» (I-74, Proposal V5 §4): <see cref="AdmitLinked"/> of the post
        /// peralte (I-74 Lote 02, Proposal V3 §4.1), with its behaviour and its texts of the Lote 01.
        /// </summary>
        public string AdmitPostPeralte(LinkedPropertyEditState candidate, double effective) => AdmitLinked(Peralte, candidate, effective);

        /// <summary>
        /// Puts <paramref name="state"/> as the source and the committed literal of the post peralte and <paramref name="effective"/> as
        /// its value in the draft, atomically (I-74, Proposal V5 P-43): <see cref="SetLinkedSource"/> of the post peralte (I-74 Lote 02,
        /// Proposal V3 §4.1), with its behaviour and its texts of the Lote 01.
        /// </summary>
        public SelectiveDraftEdit SetPostPeralteSource(LinkedPropertyEditState state, double effective) => SetLinkedSource(Peralte, state, effective);

        // The value a row holds, as it is stored: the one of a family may be out of its domain, and goes back as it was.
        private double HeldBy(SelectiveLinkedPropertyDescriptor row)
            => row.Place.HasValue ? ReadPlace(row) ?? 0.0
                : (_familyRows.Contains(row) ? SelectiveLinkedValues.Raw(row, Holding(_safety), LinkedContext) : ValueOf(row.PropertyId)).Value;

        // Puts every value, the ones of the elements in one go; why one cannot be put, or null.
        private string HoldAll(IEnumerable<(SelectiveLinkedPropertyDescriptor Row, double Value)> values, bool elements)
        {
            if (elements) return WritePlaces(values.Where(value => ReadPlace(value.Row).HasValue));

            return values.Select(value => Hold(value.Row, value.Value)).FirstOrDefault(missing => missing != null);
        }

        // Writes, recomposes and checks the split fronts with the guard of the «medios frentes» (I-74, Proposal V5 §8: the same reading
        // the propagation of project variables uses): one that fitted and no longer fits undoes the write, recomposes back and gives the
        // refusal. A recomposition that fails is left to the caller, which recomposes again, says why and goes back to the last valid one.
        private string KeepingTheSplits(double peralte, Action write, Action undo)
        {
            var before = SelectiveSplitFitGuard.Fit(System, Catalog);
            var (design, system, safety) = (Design, System, CopySafety());
            write();
            if (!Recompose()) return null;
            var after = SelectiveSplitFitGuard.Fit(System, Catalog);
            var broken = SelectiveSplitFitGuard.Broken(before, after);
            if (broken.Count == 0) return null;

            undo();
            (Design, System) = (design, system); // the safety was moved with the posts of the rack refused: back over the one it is of (I-74 Lote 18)
            TakeSafety(safety);
            Recompose();
            return SelectiveSplitFitGuard.PeralteRefusal(peralte, broken, after);
        }

        private string FrontName(int fondo, int front)
            => "F" + (front + 1).ToString(CultureInfo.InvariantCulture) + (FondoCount > 1 ? " del fondo " + (fondo + 1).ToString(CultureInfo.InvariantCulture) : string.Empty);
    }
}
