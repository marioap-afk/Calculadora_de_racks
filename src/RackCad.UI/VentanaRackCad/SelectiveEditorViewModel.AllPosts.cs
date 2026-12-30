using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using RackCad.Application.ProjectVariables;
using RackCad.Application.VentanaRackCad;

namespace RackCad.UI.VentanaRackCad
{
    /// <summary>
    /// T5 pp (I-64, fifth batch; the request of the Owner of 2026-11-26: «en el selectivo no hay forma de colocar un peralte de poste en todos
    /// los postes, tienes que ir uno por uno»). Two pieces:
    /// <list type="bullet">
    /// <item>«Avanzado» › «Postes y cabeceras» has a row «Todos los postes»: a peralte and «Aplicar a todos», which makes it the peralte of
    /// the rack and takes every own peralte away (<see cref="SelectiveDraftEditor.SetPeralteForAllPosts"/>), in the draft; the message says
    /// how many own peraltes it took away. Leaving the box writes nothing: only the button (or Enter in the box) does.</item>
    /// <item>«Rack» › «Lo esencial» has the group «Peralte de poste» with «Peralte del poste» (before, only in «Poste y anotaciones», which
    /// starts folded): «Para todos los postes», and which posts keep an own one.</item>
    /// </list>
    /// What is written goes to the draft; the drawing changes with «Actualizar» (or «Insertar en el dibujo…» for a new rack), no new command.
    /// </summary>
    public sealed partial class SelectiveEditorViewModel
    {
        private string _allPostsText;
        private string _allPostsShown;
        private string _allPostsError = string.Empty;

        /// <summary>The peralte of the row «Todos los postes»: the one of the rack until the user writes another one.</summary>
        public string AllPostsPeralteText
        {
            get => _editor.HeaderConstruction == RackCad.Domain.RackFrames.FrameConstruction.StructuralBolted
                ? Num(_editor.PostPeralte) : _allPostsText ?? Num(_editor.PostPeralte);
            set
            {
                if (!SetProperty(ref _allPostsText, value ?? string.Empty)) return;
                AllPostsError = string.Empty;
            }
        }

        /// <summary>Why the last «Aplicar a todos» wrote nothing; empty otherwise.</summary>
        public string AllPostsError
        {
            get => _allPostsError;
            private set => SetProperty(ref _allPostsError, value ?? string.Empty);
        }

        /// <summary>«Aplicar a todos» is offered while the draft can be edited.</summary>
        public bool CanApplyPeralteToAllPosts => CanEdit;

        public bool IsAllPostsReadOnly => !CanEdit
            || _editor.HeaderConstruction == RackCad.Domain.RackFrames.FrameConstruction.StructuralBolted;

        /// <summary>What «Aplicar a todos» will do, with the own peraltes it will take away and the base plates that keep theirs.</summary>
        public string AllPostsHint
        {
            get
            {
                var own = _editor.OwnPostPeraltes();
                if (_editor.HeaderConstruction == RackCad.Domain.RackFrames.FrameConstruction.StructuralBolted)
                    return WithPlates("Aplica el peralte del poste seleccionado y quita los peraltes propios.");
                var hint = own.Count == 0
                    ? "Pone este peralte como el del rack, para todos los postes. Ningún poste tiene peralte propio."
                    : "Pone este peralte como el del rack y quita " + (own.Count == 1 ? "el peralte propio de " : "los " + own.Count.ToString(CultureInfo.InvariantCulture) + " peraltes propios: ")
                      + string.Join(", ", own.Select(o => "P" + (o.Post + 1).ToString(CultureInfo.InvariantCulture) + " (" + Num(o.Peralte) + (o.Linked ? " in, con vínculo)" : " in)"))) + ".";
                return WithPlates(hint + TemplatePeraltesText()); // correction 3 of the review
            }
        }

        /// <summary>
        /// «Aplicar a todos»: the peralte of the row becomes the one of the rack and no post keeps an own one, in the draft. A value that is
        /// not a number greater than zero is refused in the row and writes nothing; so is one that a «medio frente» would no longer fit
        /// (correction 1 of the review). With the row as it shows the peralte of the rack (the user wrote nothing, or wrote what it shows), the
        /// peralte of the rack is applied as it is, not rounded to what the box shows (correction 2).
        /// </summary>
        public void ApplyPeralteToAllPosts()
        {
            if (!CanEdit)
            {
                Say(BlockedEditText, error: true);
                return;
            }

            var shown = IsAllPostsReadOnly || _allPostsText == null
                || string.Equals(_allPostsText.Trim(), Num(_editor.PostPeralte), System.StringComparison.Ordinal);
            var peralte = _editor.PostPeralte;
            if (!shown && (!UiSupport.TryNum(_allPostsText, out peralte) || !(peralte > 0.0) || double.IsInfinity(peralte)))
            {
                AllPostsError = SelectiveDraftEditor.InvalidAllPostsPeralteText;
                return;
            }

            SelectivePeralteForAllPosts result = null;
            var error = Apply(() =>
            {
                result = _editor.SetPeralteForAllPosts(peralte);
                return result.Edit;
            });
            if (error != null)
            {
                AllPostsError = error;
                return;
            }

            // The row shows the peralte of the rack again, which is the one just written.
            _allPostsText = null;
            _allPostsShown = null;
            AllPostsError = string.Empty;
            RaiseAllPosts();
            SayChange(result.NoticeFor(_isNewRack, CanDiscard, _isCopy)); // T6 ui (point 8): «Descartar» only while it is on; a copy
        }

        // «Lo esencial» › «Peralte de poste»: the peralte of the rack, the same write as the box of «Poste y anotaciones» had (the own peraltes
        // stay), and refused when a «medio frente» would no longer fit (correction 1 of the review). I-74 (Proposal V5 §4): for a rack of the
        // drawing it is the linkable field, the same item in every mode; elsewhere only a literal, which says when it can be linked.
        private object RackPeralteEssential()
        {
            var structural = _editor.HeaderConstruction == RackCad.Domain.RackFrames.FrameConstruction.StructuralBolted;
            if (_peralteItem != null)
            {
                _peralteItem.Refresh(LinkedState(PeralteProperty), _editor.PostPeralte, structural ? PostGivesPeralteText : RackPeralteHint(),
                    !CanEdit ? BlockedEditText : structural ? PostGivesPeralteText : null);
                return _peralteItem;
            }

            return structural
                ? new DynamicFieldItem("peralte", "Peralte del poste", "in", Num(_editor.PostPeralte), PostGivesPeralteText, null, isReadOnly: true)
                : Number("peralte", "Peralte del poste", "in", _editor.PostPeralte, v => v > 0.0, SelectiveDraftEditor.InvalidAllPostsPeralteText,
                    v => _editor.SetRackPostPeralte(v), RackPeralteHint() + LinkLaterText());
        }

        private const string PostGivesPeralteText = "Lo da el poste seleccionado.";

        // I-74 (Proposal V5 §4; Lote 02, Proposal V3 §4.2): a new rack whose variables could not be read takes only a literal of the peralte
        // and of the holguras; once AutoCAD placed the rack, the same editor stays literal (its fields do not change of type) and says how to
        // link them.
        private string LinkLaterText()
            => _isNewRack ? " Se vincula una vez insertado el rack." : _placedHere ? " Para vincularlo, ciérralo y vuelve a abrirlo." : string.Empty;

        // ------------------------------------------------------------------ I-74: the linkable fields (Proposal V5 §§4, 6.2; Lote 02, V3 §4.1)

        // The committed state of a linkable property in the draft (its final state; a literal of its value when the draft holds none;
        // absent when its element is not in the rack).
        private LinkedPropertyEditState LinkedState(PropertyId property)
            => _editor.LinkedPropertyFinalStates.TryGetValue(property, out var state) && state != null
                ? state
                : _editor.EffectiveOf(property) is double value ? LinkedPropertyEditState.Literal(value) : LinkedPropertyEditState.Absent;

        // The fields of the rows in the order of the window: the ones of the rack, then each family of the safety in the order of its panel.
        private IEnumerable<SelectiveLinkedField> LinkedFields => _editor.RackFields.Concat(FamilyFields);

        private IEnumerable<SelectiveLinkedField> FamilyFields => RackCadSafetyEdit.FamiliesOf(RackCadSafetySystem.Selective).SelectMany(_editor.FamilyFields);

        // The linkable fields in the order of the window.
        private IEnumerable<SelectiveLinkedFieldItem> LinkedItemsInOrder
            => LinkedFields
                .Select(field => _linkedItems.TryGetValue(field.Property, out var item) ? item : null)
                .Where(item => item != null)
                .Concat(_elementItems.Values.Select(item => item.Linked));

        /// <summary>The text of a linkable field is not confirmed: «Modificado», and no write of the editor runs.</summary>
        private bool LinkedPending => LinkedItemsInOrder.Any(item => item.IsPending);

        // «<Título>: » + why of the first linkable field with a live text, in the order of the window: what every write boundary says while
        // it is live; null when nothing is pending.
        private string LinkedPendingText => LinkedItemsInOrder.FirstOrDefault(item => item.IsPending)?.PendingText;

        // A state the session committed goes to the draft, atomically (SetLinkedSource asks the admission again and recomposes); a refusal
        // leaves source, literal, design and system of the property as they were, and the field shows what the draft holds.
        private string WriteLinked(PropertyId property, LinkedPropertyEditState state, double effective)
            => CanEdit && Equals(LinkedState(property), state) ? null // Enter on the committed text, or the reference already chosen: nothing changes
                : WriteLinked(() => _editor.SetLinkedSource(property, state, effective), reduces: ReducesOf(property));

        // «reduces» (I-74 Lote 08): what a count that goes down takes away, said as its field by hand says it (Apply).
        private string WriteLinked(Func<SelectiveDraftEdit> write, int omitted = 0, string reduces = null)
        {
            if (!CanEdit) return BlockedEditText;
            var before = _editor.System;
            var keptBefore = reduces == null ? default : Kept();
            var edit = write();
            var repaired = EndRepair(); // I-95
            Rebuild();
            if (edit.Refused) return edit.Error;
            UpdateDirty();
            _heights = _editor.HeightsNotice(before);
            var notice = (edit with { Omitted = omitted }).Notice;
            if (reduces != null && LossText(keptBefore, Kept(), reduces) is { } lost) notice = string.Join(" ", new[] { notice, lost }.Where(text => !string.IsNullOrWhiteSpace(text)));
            SayChange(repaired ? string.Join(" ", new[] { RepairedText, notice }.Where(text => !string.IsNullOrWhiteSpace(text))) : notice);
            return null;
        }

        // What a count of the structure takes away when it goes down: posts with what they had (I-74 Lote 08, ADR-0060 §4); null for any other.
        private static string ReducesOf(PropertyId property)
        {
            var measure = SelectivePlace.BaseOf(property);
            return measure == SelectiveCountProperties.Fondos ? "los fondos" : measure == SelectiveCountProperties.FondoFronts ? "los frentes" : null;
        }

        // The text or the state of a linkable field changed: «Modificado» and the reasons of the boundaries follow it.
        private void LinkedChanged()
        {
            RefreshDirty();
            RaiseState();
        }

        private string RackPeralteHint()
        {
            var own = _editor.OwnPostPeraltes();
            var hint = own.Count == 0
                ? "Para todos los postes. Un peralte propio, poste por poste, en «Avanzado»."
                : "Para todos los postes salvo " + (own.Count == 1 ? "el de peralte propio: P" : "los de peralte propio: P")
                  + string.Join(", P", own.Select(o => (o.Post + 1).ToString(CultureInfo.InvariantCulture)))
                  + ". «Aplicar a todos», en «Avanzado», " + (own.Count == 1 ? "lo quita." : "los quita.");
            return WithPlates(hint + TemplatePeraltesText()); // correction 3 of the review
        }

        // I-74 Lote 25 (ADR-0078): the posts whose template gives them its peralte keep it, whatever the rack says; say which.
        private string TemplatePeraltesText()
        {
            var given = _editor.PostsWithTemplatePeralte;
            if (given.Count == 0) return string.Empty;
            return (given.Count == 1 ? " P" : " Los postes P") + string.Join(", P", given.Select(p => (p + 1).ToString(CultureInfo.InvariantCulture)))
                   + (given.Count == 1 ? " lleva el peralte de su plantilla." : " llevan el peralte de su plantilla.");
        }

        // Correction 3 of the review: the base plates of custom cabeceras with a peralte of their own do not follow the post; say which.
        private string WithPlates(string hint)
        {
            var plates = SelectiveDraftEditor.OwnPlatePeralteText(_editor.CabecerasWithOwnPlatePeralte());
            return plates.Length == 0 ? hint : hint + " " + plates;
        }

        // Correction 4 of the review: «Descartar» and what AutoCAD wrote start the row again from the peralte of the rack, with no reason.
        private void ResetAllPosts()
        {
            _allPostsText = null;
            _allPostsShown = null;
            _allPostsError = string.Empty;
            OnPropertyChanged(nameof(AllPostsError));
            OnPropertyChanged(nameof(AllPostsPeralteText));
        }

        // After a recomposition, and when the state changes: the row follows the peralte of the rack unless the user wrote another one.
        private void RaiseAllPosts()
        {
            var rack = Num(_editor.PostPeralte);
            if (_allPostsText != null && _allPostsShown != null && string.Equals(_allPostsText, _allPostsShown, System.StringComparison.Ordinal))
                _allPostsText = null;
            _allPostsShown = rack;
            OnPropertyChanged(nameof(AllPostsPeralteText));
            OnPropertyChanged(nameof(AllPostsHint));
            OnPropertyChanged(nameof(CanApplyPeralteToAllPosts));
            OnPropertyChanged(nameof(IsAllPostsReadOnly));
        }
    }
}
