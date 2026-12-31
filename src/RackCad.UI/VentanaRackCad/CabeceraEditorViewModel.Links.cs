using System;
using System.Collections.Generic;
using System.Linq;
using RackCad.Application.Catalogs;
using RackCad.Application.Persistence;
using RackCad.Application.ProjectVariables;
using RackCad.Application.VentanaRackCad;
using RackCad.Domain.RackFrames;

namespace RackCad.UI.VentanaRackCad
{
    /// <summary>
    /// The fields of a cabecera of its own that a project variable or a formula can govern (I-74 Lote 20, ADR-0064). When the variables of the
    /// drawing were read, each measure is the linkable field of the other systems (<see cref="DraftLinkFields"/>) in the place of its box, each
    /// yes/no keeps its box with the field of its variable beside it, and each list has «Variable…» (Lote 23, ADR-0068). What is of the two posts and plates has ONE link for both:
    /// with the posts apart, those fields have a column of their own. Without the variables, and in the cabecera of a rack, the editor is the one
    /// of always. The cabecera of a template of the drawing has the fields the template gives (Lote 21, ADR-0066).
    /// <para>
    /// A variable changes the cabecera as <see cref="CabeceraDraftEditor"/> says: it never loses what was made by hand. «Alto» written by hand still
    /// generates the frame again from its template, and asks first when there is something to lose (CB-02).
    /// </para>
    /// </summary>
    public sealed partial class CabeceraEditorViewModel : IDraftLinkHost
    {
        private const string BothKey = "both";
        private const string LinkedSidesTitle = "Los dos postes, con una variable";
        private const string GovernedSideText = "Lo da una variable en los dos postes: se cambia en «" + LinkedSidesTitle + "».";
        private const string GovernedPostText = "Lo da una variable: se cambia en «Poste», en «Cabecera».";
        private const string StructuralPostLinkText = "En una cabecera estructural el poste se elige a mano: de él sale el peralte.";
        private const string NeedsConfirmation = "?";

        private static readonly PostSide[] BothSides = { PostSide.Left, PostSide.Right };

        // What each field of a column of «Postes y placas» writes, by the end of its key.
        private static readonly IReadOnlyDictionary<string, PropertyId> SideMeasures = new Dictionary<string, PropertyId>(StringComparer.Ordinal)
        {
            ["Post"] = CabeceraLinkedProperties.Post,
            ["Ref"] = CabeceraLinkedProperties.Reinforced,
            ["RefT"] = CabeceraLinkedProperties.ReinforcementPost,
            ["RefH"] = CabeceraLinkedProperties.ReinforcementHeight,
            ["Plate"] = CabeceraLinkedProperties.Plate,
            ["PlPer"] = CabeceraLinkedProperties.PlatePeralte,
        };

        private readonly DraftLinkFields _links;
        private bool _offersReopen;
        private double? _heightByHand;

        LinkedDraftEditor IDraftLinkHost.LinkDraft => _editor;

        RackCatalog IDraftLinkHost.LinkCatalog => _editor.Catalog;

        bool IDraftLinkHost.CanEditLinks => CanEdit;

        string IDraftLinkHost.LinkWaitText => WritingText;

        bool IDraftLinkHost.IsDraftOfNewRack => _isNewRack;

        void IDraftLinkHost.OfferReopen() => OfferReopen();

        string IDraftLinkHost.ReopenBlockedText() => ReopenBlockedText();

        void IDraftLinkHost.TakeVariables(ProjectVariablesReadResult registry) => TakeVariables(registry);

        string IDraftLinkHost.WriteLink(Action change) => WriteLink(change);

        void IDraftLinkHost.LinkChanged() => RaiseState();

        void IDraftLinkHost.LinkPlaced(string name) => OnPropertyChanged(name);

        string IDraftLinkHost.SideLabel(PropertyId measure, string text) => text;

        private string WritingText => _writeTaken ? TakenWriteText : WaitingWriteText;

        // ------------------------------------------------------------------ the fields

        // «Lo esencial». The type changes which fields apply, and it may be written in one of them: the list is always of the same ones.
        private IReadOnlyList<object> LinkEssentials(
            SelectiveChoiceItem type, SelectiveChoiceItem template, SelectiveChoiceItem post, DynamicFieldItem height, DynamicFieldItem depth, DynamicFieldItem peralte)
        {
            var fields = new List<object>();
            if (type != null) fields.Add(_links.WithVariable(type, "tipo.link", CabeceraLinkedProperties.Type));
            fields.Add(_links.WithVariable(template, "tpl.link", CabeceraLinkedProperties.Template));
            fields.Add(_links.WithVariable(post, "post.link", CabeceraLinkedProperties.Post, locked: _editor.IsStructural ? StructuralPostLinkText : null));
            fields.Add(_links.Offers(CabeceraLinkedProperties.Height)
                ? _links.Linkable(Hinted(height, height.Hint + " Una variable ajusta el alto sin regenerarla."), CabeceraLinkedProperties.Height, byHand: value => _heightByHand = value)
                : height);
            fields.Add(_links.Linkable(depth, CabeceraLinkedProperties.Depth));
            fields.Add(_editor.IsStructural && _links.Offers(CabeceraLinkedProperties.PostPeralte) && peralte.Text.Length > 0
                ? _links.Linkable(Hinted(peralte, "Lo da el canal (" + peralte.Text + " in): no se edita."), CabeceraLinkedProperties.PostPeralte)
                : _links.Linkable(peralte, CabeceraLinkedProperties.PostPeralte));
            return fields;
        }

        private static DynamicFieldItem Hinted(DynamicFieldItem field, string hint)
            => new DynamicFieldItem(field.Key, field.Label, field.Unit, field.Text, hint, null, field.IsReadOnly);

        // The columns of «Postes y placas»: the fields of their two posts with the links of both; with the posts apart, the links are in a column of
        // their own, and what a variable gives is read only in each post.
        private IReadOnlyList<CabeceraSideColumn> LinkColumns(IReadOnlyList<CabeceraSideColumn> columns)
            => _sidesTogether || !_links.Offers(CabeceraLinkedProperties.Plate) ? columns
                : columns.Append(new CabeceraSideColumn(LinkedSidesTitle,
                    SideColumn(BothSides, string.Empty, BothKey).Fields.Select(field => field as SelectiveElementFieldItem ?? OnItsOwn(field)).Where(field => field != null).ToList<object>()))
                    .ToList();

        // The field of the variable of a list or a box of the two posts, without its control: each post has its own.
        private DynamicFieldItem OnItsOwn(object field)
        {
            if (KeyOf(field) is not { } name || !SideMeasures.TryGetValue(name.Substring(BothKey.Length), out var measure)) return null;
            var link = SideLink(measure) as SelectiveElementFieldItem;
            link?.Linked.OnItsOwn();
            return link;
        }

        private IReadOnlyList<object> LinkSide(IReadOnlyList<object> fields, string key)
        {
            if (!_links.Offers(CabeceraLinkedProperties.Plate)) return fields;
            var both = key == BothKey;
            var linked = new List<object>();
            foreach (var field in fields)
            {
                if (KeyOf(field) is not { } name || !SideMeasures.TryGetValue(name.Substring(key.Length), out var measure) || !CabeceraLinkedProperties.IsOf(_editor.Construction, measure))
                {
                    linked.Add(field);
                    continue;
                }

                switch (field)
                {
                    case SelectiveChoiceItem list when both && SideLink(measure) is { } variable:
                        linked.Add(list.WithVariable(variable));
                        break;
                    case SelectiveChoiceItem list: // the one of «Poste» is in «Cabecera»
                        if (_editor.IsLinked(measure)) list.SetGoverned(measure.Equals(CabeceraLinkedProperties.Post) ? GovernedPostText : GovernedSideText);
                        linked.Add(list);
                        break;
                    case CabeceraCheckItem box:
                        linked.Add((_editor.IsLinked(measure) ? new CabeceraCheckItem(box.Key, box.Label, box.IsChecked, null, isReadOnly: true) : box)
                            .WithVariable(both ? SideLink(measure) : null));
                        break;
                    case DynamicFieldItem number when both:
                        var note = measure.Equals(CabeceraLinkedProperties.ReinforcementHeight) && number.IsReadOnly && CanEdit;
                        linked.Add(_links.Linkable(
                            note ? new DynamicFieldItem(number.Key, number.Label, number.Unit, number.Text, number.Hint + " Sin refuerzo no se usa.", null, false) : number, measure));
                        break;
                    case DynamicFieldItem number:
                        linked.Add(_editor.IsLinked(measure) ? new DynamicFieldItem(number.Key, number.Label, number.Unit, number.Text, GovernedSideText, null, true) : number);
                        break;
                    default:
                        linked.Add(field);
                        break;
                }
            }

            return linked;
        }

        // The field of the variable of a list or a box of the two posts. The one of «Poste» is in «Cabecera».
        private DynamicFieldItem SideLink(PropertyId measure)
            => measure.Equals(CabeceraLinkedProperties.Reinforced) ? _links.LinkBeside("bothRef.link", "Poste reforzado: variable Sí/No", measure)
                : measure.Equals(CabeceraLinkedProperties.ReinforcementPost) ? _links.LinkBeside("bothRefT.link", "Tipo de refuerzo: variable de lista", measure)
                : measure.Equals(CabeceraLinkedProperties.Plate) ? _links.LinkBeside("bothPlate.link", "Placa: variable de lista", measure)
                : null;

        // ------------------------------------------------------------------ the writes

        // Every change of the draft, by hand or through a linkable field: one that would move what a variable gives is refused, and nothing changes.
        private CabeceraEdit Attempt(Func<CabeceraEdit> write)
        {
            try
            {
                return _editor.Change(write);
            }
            catch (InvalidOperationException ex)
            {
                return CabeceraEdit.Refuse(ex.Message);
            }
            catch (ArgumentException ex)
            {
                return CabeceraEdit.Refuse(ex.Message);
            }
        }

        private string WriteLink(Action change)
        {
            if (!CanEdit) return WritingText;
            _heightByHand = null;
            var edit = Attempt(() =>
            {
                change();
                return _heightByHand is not double height ? CabeceraEdit.Done()
                    : _editor.RegenerationLossesForHeight(height).Count > 0 ? CabeceraEdit.Refuse(NeedsConfirmation) : _editor.SetHeight(height);
            });
            var byHand = _heightByHand;
            _heightByHand = null;
            if (byHand is double asked && !edit.Applied && edit.Error == NeedsConfirmation)
            {
                var losses = _editor.RegenerationLossesForHeight(asked).Select(change => change.Line).ToList();
                Rebuild(); // the field shows the height there is until it is confirmed
                ShowRegeneration(() =>
                {
                    _editor.Unlink(new[] { CabeceraLinkedProperties.Height });
                    return _editor.SetHeight(asked);
                }, RegenerateTitle, RegenerateApplyText, HeightChangeText(asked) + RegenerateText, losses);
                return null;
            }

            if (!edit.Applied) return edit.Error;
            CleanSelection(resetToFirst: byHand.HasValue);
            ForgetWhatTheTypeDoesNotHave();
            Rebuild();
            Say(DraftLinkFields.Join(edit.Notice ?? _editor.Notice, _links.TakeDropped()), error: false);
            return null;
        }

        private static string HeightChangeText(double height) => "Cambiar el alto a " + CabeceraDraftEditor.Inches(height);

        // ------------------------------------------------------------------ what was written and is not confirmed

        // What was being written in a field that a cabecera of this type does not have cannot be confirmed any more: it goes, and it is said. It is
        // the text of the message when something went.
        private void ForgetWhatTheTypeDoesNotHave()
        {
            foreach (var property in CabeceraLinkedProperties.All)
            {
                if (!CabeceraLinkedProperties.IsOf(_editor.Construction, property)) _links.Forget(property);
            }
        }

        private bool LinkPending => _links.Pending;

        private string LinkPendingText => _links.PendingText;

        // ------------------------------------------------------------------ the variables of the drawing

        /// <summary>
        /// The variables of the drawing were read again: the fields offer the ones of now, and a text that was not confirmed stays. A draft that is
        /// not in the drawing as it is (a new cabecera, or one with changes) takes the values they give now; an editor with no changes shows the
        /// drawing, and if that changed the window already says it.
        /// </summary>
        internal void TakeVariables(ProjectVariablesReadResult registry)
        {
            var options = LinkedPropertyOptions.ForCabecera(registry, out var unreadable);
            if (unreadable != null || !CanEdit || !_editor.Context.TakesLinks) return;
            _links.SetOptions(options.Where(option => _editor.Context.TakesLink(option.Key)).ToDictionary(option => option.Key, option => option.Value));
            SetOffersReopen(false);
            if ((_isNewRack || IsDirty || IsTemplate) && _editor.LinkedElements.Count > 0)
            {
                var values = CabeceraEffectiveDesign.Resolve(_editor.Snapshot(), registry, _editor.Catalog);
                if (!values.IsSuccess)
                    Say("Una variable de esta cabecera ya no da su valor: " + values.Error + " Cambia el valor en su campo, o elige otra variable.", error: true);
                else if (TakeValues(values)) return;
            }

            Rebuild();
        }

        /// <summary>
        /// The draft takes the values its variables give now, as an edit over what it was opened with: «Descartar» goes back to that. False when
        /// they are the ones it has.
        /// </summary>
        internal bool TakeValues(EffectiveDesignResult<RackFrameConfiguration> values)
        {
            if (values?.IsSuccess != true || !values.Changed) return false;
            _editor.TakeAsEdit(values.Design, values.Variables);
            _sidesTogether = _editor.SidesAreEqual;
            CleanSelection(resetToFirst: true);
            Say(RackDoorRules.ValuesTaken(values), error: false);
            Rebuild();
            return true;
        }

        /// <summary>H04-R1: the page that holds the cabecera read another catalog, so its lists offer the pieces of that one.</summary>
        internal void TakeCatalog(RackCatalog catalog)
        {
            if (catalog == null || !CanEdit || ReferenceEquals(catalog, _editor.Catalog)) return;
            _editor.TakeCatalog(catalog);
            Rebuild();
        }

        // ------------------------------------------------------------------ «Volver a abrir»

        /// <summary>«Volver a abrir» makes sense for this draft: it was offered, and the cabecera is not in the drawing.</summary>
        public bool OffersReopen => _offersReopen && _isNewRack;

        /// <summary>Offers «Volver a abrir», which reads the variables again, until they are read.</summary>
        internal void OfferReopen() => SetOffersReopen(true);

        private void SetOffersReopen(bool value)
        {
            if (_offersReopen == value) return;
            _offersReopen = value;
            OnPropertyChanged(nameof(OffersReopen));
        }

        /// <summary>Why «Volver a abrir» has to wait; null when it can.</summary>
        internal string ReopenBlockedText() => CanEdit ? null : WritingText;
    }
}
