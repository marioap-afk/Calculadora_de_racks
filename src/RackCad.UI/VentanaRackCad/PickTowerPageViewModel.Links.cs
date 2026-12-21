using System;
using System.Collections.Generic;
using System.Linq;
using RackCad.Application.Catalogs;
using RackCad.Application.Persistence;
using RackCad.Application.ProjectVariables;
using RackCad.Application.RackFrames;
using RackCad.Application.Systems.PickTower;
using RackCad.Application.VentanaRackCad;
using RackCad.Application.Workspace;
using RackCad.Domain.RackFrames;
using RackCad.Domain.Systems.PickTower;

namespace RackCad.UI.VentanaRackCad
{
    /// <summary>
    /// I-79 (Lote 8, ADR-0079): what the project variables and the templates of the drawing give the tower of the page. Every number of the page but
    /// the depths of «Avanzado» and the ones of the tunnels across takes a variable or a formula, as in the other editors (<see cref="DraftLinkFields"/>): in its
    /// own box; the type of the headers has «Variable…» in its list, and the yes/no, their button. Since Lote 10 the safety takes them too. «Plantilla
    /// de cabecera» offers the templates of the drawing (I-76), one for every header of the tower.
    /// </summary>
    public sealed partial class PickTowerPageViewModel : IDraftLinkHost
    {
        private const string PalletsKey = "pallets";
        private const string WidthKey = "width";
        private const string LevelKey = "level:";
        private const string GuideKey = "guide";

        private readonly List<(PickTowerField Field, PropertyId Property, Action<double> ByHand)> _linkable = new List<(PickTowerField, PropertyId, Action<double>)>();
        private PickTowerDraftEditor _editor;
        private DraftLinkFields _links;
        private ProjectVariablesReadResult _variables;
        private SessionId? _variablesOf;
        private bool _offersReopen;
        private bool _hasBrokenLink;
        private IReadOnlyList<DrawingCabeceraTemplate> _drawingTemplates = Array.Empty<DrawingCabeceraTemplate>();
        private IReadOnlyList<SelectiveChoiceItem> _headerChoices = Array.Empty<SelectiveChoiceItem>();

        LinkedDraftEditor IDraftLinkHost.LinkDraft => _editor;

        RackCatalog IDraftLinkHost.LinkCatalog => PreviewCatalog; // Lote 10: the variants of its safety

        bool IDraftLinkHost.CanEditLinks => true; // what is typed while AutoCAD writes stays to write, as in the rest of the page

        string IDraftLinkHost.LinkWaitText => WaitingText;

        bool IDraftLinkHost.IsDraftOfNewRack => !IsEditingTower;

        void IDraftLinkHost.OfferReopen() => OfferReopen();

        string IDraftLinkHost.ReopenBlockedText() => _request.HasValue ? WaitingText : null;

        void IDraftLinkHost.TakeVariables(ProjectVariablesReadResult registry) => TakeVariables(registry, _variablesOf);

        // Lote 10: a link of the lateral guard of a post takes the tower out of the rule of the ends, as its box does, and that is said with the same words.
        string IDraftLinkHost.WriteLink(Action change)
        {
            var rule = GuardsFollowRule;
            var refusal = Edit(change);
            if (refusal != null) return refusal;
            Changed();
            if (rule && !GuardsFollowRule && !_hasBrokenLink) SayOfAChange(RackCadSafetyPanelViewModel.TowerGuardByPostText, failed: false);
            return null;
        }

        void IDraftLinkHost.LinkChanged() => RaiseHead();

        void IDraftLinkHost.LinkPlaced(string name) => OnPropertyChanged(name);

        string IDraftLinkHost.SideLabel(PropertyId measure, string text)
            => SafetySides.Of(text) is not { } side ? SelectiveChoiceOffers.Label(VariableType.ChoiceSide, text, null)
                : measure == PickTowerSafetyProperties.LateralPost ? RackCadSafetyWords.SideGuard(RackCadSafetySystem.PickTower, side)
                : RackCadSafetyWords.Side(RackCadSafetySystem.PickTower, side);

        string IDraftLinkHost.Message => StatusText;

        bool IDraftLinkHost.MessageIsError => StatusFailed;

        void IDraftLinkHost.Say(string text, bool error) => SetStatus(text, error);

        // ------------------------------------------------------------------ the fields

        // <paramref name="byHand"/>: what a number typed does when it is not what a variable does.
        private PickTowerField Linkable(PickTowerField field, PropertyId property, Action<double> byHand = null)
        {
            _linkable.Add((field, property, byHand));
            return field;
        }

        // The draft of a tower: its safety is of the catalog of the page (Lote 10).
        private PickTowerDraftEditor DraftOf(PickTowerRack rack, IReadOnlyDictionary<PropertyId, string> variables) => new PickTowerDraftEditor(rack, variables, () => PreviewCatalog);

        // Another tower: nothing of what was written in the fields of the one before, and the variables of its drawing.
        private void ForgetLinks()
        {
            _links = new DraftLinkFields(this);
            _hasBrokenLink = false;
            if (_variables != null) _links.SetOptions(LinkedPropertyOptions.ForPickTower(_variables, out _));
            OnPropertyChanged(nameof(DrawPalletsLink));
            OnPropertyChanged(nameof(ReinforcedLink));
            OnPropertyChanged(nameof(HasTunnelLink));
            OnPropertyChanged(nameof(HasFloorsLink));
            OnPropertyChanged(nameof(GuideLink));
            ForgetDimensionLinks(); // Lote 15
        }

        private void LinkFields()
        {
            foreach (var (field, property, byHand) in _linkable)
            {
                var isHeight = ReferenceEquals(field, Height);
                Link(field, property.Value, property, byHand: byHand, offered: !isHeight || field.IsEnabled || _editor.IsLinked(property),
                    hint: isHeight && !field.IsEnabled ? field.Note : null);
            }

            _links.PlaceBeside(PickTowerLinkedProperties.DrawPallets,
                _links.LinkBeside("kDrawPallets", SelectiveEditorViewModel.YesNoLinkLabel, PickTowerLinkedProperties.DrawPallets), nameof(DrawPalletsLink));
            _links.PlaceBeside(PickTowerLinkedProperties.Reinforced, // Lote 15
                _links.LinkBeside("kReinforced", SelectiveEditorViewModel.YesNoLinkLabel, PickTowerLinkedProperties.Reinforced), nameof(ReinforcedLink));
            _links.PlaceBeside(PickTowerLinkedProperties.HasTunnel,
                _links.LinkBeside("kHasTunnel", SelectiveEditorViewModel.YesNoLinkLabel, PickTowerLinkedProperties.HasTunnel), nameof(HasTunnelLink));
            _links.PlaceBeside(PickTowerLinkedProperties.HasFloors,
                _links.LinkBeside("kHasFloors", SelectiveEditorViewModel.YesNoLinkLabel, PickTowerLinkedProperties.HasFloors), nameof(HasFloorsLink));
            OnPropertyChanged(nameof(CanWriteHasFloors));
            OnPropertyChanged(nameof(CanWriteDrawPallets));
            OnPropertyChanged(nameof(CanWriteReinforced));
            OnPropertyChanged(nameof(CanWriteHasTunnel));
            LinkDimensions(); // Lote 15
            ShowHeaderChoices();
        }

        private void Link(PickTowerField field, string key, PropertyId measure, IReadOnlyList<SelectivePlace> places = null, Action<double> byHand = null, bool offered = true,
            string hint = null)
            => field.Take((_links.Linkable(new DynamicFieldItem(key, field.Name, field.Unit, string.Empty, hint, null, isReadOnly: !field.IsEnabled),
                measure, places, byHand, offered) as SelectiveElementFieldItem)?.Linked);

        private void LinkLevel(PickTowerLevelRow row)
            => Link(row.Elevation, LevelKey + row.Name, PickTowerLinkedProperties.Elevation, new[] { SelectivePlace.TowerLevel(row.Level) });

        // The pallets of the cells chosen take one variable when they are the same thing: the ones of a side of a cell, or the ones of a bed that
        // crosses the tower, which is one for its two sides.
        private void LinkPallets(IReadOnlyCollection<PickTowerCellKey> loaded)
        {
            var at = loaded.Select(key => PickTowerLinkedProperties.PalletsAt(Draft, key)).Distinct().ToList();
            var measures = at.Select(one => one.Measure).Distinct().ToList();
            Link(Pallets, PalletsKey, measures.Count == 1 ? measures[0] : PickTowerLinkedProperties.Pallets, at.Select(one => one.Place).ToList(), offered: measures.Count == 1);
        }

        private void LinkWidth()
            => Link(Width, WidthKey, PickTowerLinkedProperties.OwnWidth, ChosenFronts.Select(front => SelectivePlace.DynamicFront(front - 1)).ToList());

        // The guide of the cells chosen (Lote 10); one that has a link shows it also where no bed takes the guide now.
        private void LinkGuide()
            => _links.PlaceBeside(PickTowerSafetyProperties.Guide, _links.LinkBeside(GuideKey, SelectiveEditorViewModel.YesNoLinkLabel, PickTowerSafetyProperties.Guide,
                    _chosen.Select(key => (key.Front, key.Level)).Distinct().Where(cell => TakesGuide(cell) || IsGuideLinked(cell)).Select(GuidePlace).ToList()),
                nameof(GuideLink));

        private static SelectivePlace GuidePlace((int Front, int Level) cell) => SelectivePlace.TowerBed(cell.Front, cell.Level);

        private bool IsGuideLinked((int Front, int Level) cell) => _editor.IsLinked(GuidePlace(cell).Of(PickTowerSafetyProperties.Guide));

        /// <summary>The field of the variable of «Guía de entrada» of the cells chosen; null while there is nothing to link.</summary>
        public SelectiveLinkedFieldItem GuideLink => (_links.Beside(PickTowerSafetyProperties.Guide) as SelectiveElementFieldItem)?.Linked;

        // A level left: the ones over it are others now, and so is what was written in their fields and not confirmed.
        private void DropLevelLinks()
            => _links.DropWhere(key => key == PalletsKey || key == GuideKey || key.StartsWith(LevelKey, StringComparison.Ordinal)
                                       || key.StartsWith(SafetyKey + DeflectorKey, StringComparison.Ordinal));

        // What was written in a field that is of other elements now, or that the tower no longer has.
        private void SayDropped()
        {
            var dropped = _links.TakeDropped();
            if (dropped.Length > 0) SetStatus(dropped, failed: false);
        }

        /// <summary>The field of the variable of «Mostrar tarimas»; null while the variables of the drawing were not read.</summary>
        public SelectiveLinkedFieldItem DrawPalletsLink => (_links.Beside(PickTowerLinkedProperties.DrawPallets) as SelectiveElementFieldItem)?.Linked;

        public SelectiveLinkedFieldItem HasTunnelLink => (_links.Beside(PickTowerLinkedProperties.HasTunnel) as SelectiveElementFieldItem)?.Linked;

        /// <summary>The field of the variable of «Reforzar el poste derivado» (Lote 15).</summary>
        public SelectiveLinkedFieldItem ReinforcedLink => (_links.Beside(PickTowerLinkedProperties.Reinforced) as SelectiveElementFieldItem)?.Linked;

        /// <summary>No variable gives «Reforzar el poste derivado».</summary>
        public bool CanWriteReinforced => _links.ByHand(PickTowerLinkedProperties.Reinforced);

        /// <summary>No variable gives «Mostrar tarimas».</summary>
        public bool CanWriteDrawPallets => _links.ByHand(PickTowerLinkedProperties.DrawPallets);

        public bool CanWriteHasTunnel => _links.ByHand(PickTowerLinkedProperties.HasTunnel);

        // ------------------------------------------------------------------ the type of the headers and their template

        /// <summary>«Tipo de cabecera», «Poste» (Lote 11) and «Plantilla de cabecera», the same lists as in the Dinámico and the Push Back.</summary>
        public IReadOnlyList<SelectiveChoiceItem> HeaderChoices => _headerChoices;

        private void ShowHeaderChoices()
        {
            var template = Draft.CabeceraTemplate;
            var given = template == null ? null : "Lo da la plantilla «" + template.Name + "».";
            var next = new[]
            {
                _links.WithVariable(SystemCabeceraChoices.Default(Draft.Construction, type => Choose(() => WithBeamsThatGo(() => Edit(rack => PickTowerEditing.WithConstruction(rack, type)))),
                        template != null, given ?? string.Empty), "kHeaderType", PickTowerLinkedProperties.HeaderType,
                    locked: _editor.IsLinked(PickTowerLinkedProperties.HeaderType) ? null : given),
                PostChoice(),
                SystemCabeceraChoices.Template(_drawingTemplates, template,
                    chosen => Choose(() => WithBeamsThatGo(() => Keeping(() => _editor.ChooseTemplate(chosen, PreviewCatalog)))), readOnly: false),
            };
            if (SelectiveChoiceItem.RefreshList(ref _headerChoices, next)) OnPropertyChanged(nameof(HeaderChoices));
        }

        // A choice of a list: the list says why it was refused.
        private string Choose(Func<string> change)
        {
            var refusal = change();
            if (refusal == null) Changed();
            return refusal;
        }

        /// <summary>The templates of the drawing, as the window last read them; the tower keeps its own version of the one it uses.</summary>
        internal void SetDrawingTemplates(IReadOnlyList<DrawingCabeceraTemplate> templates)
        {
            _drawingTemplates = (templates ?? Array.Empty<DrawingCabeceraTemplate>()).Where(DrawingCabeceraTemplates.IsUsable).ToList();
            ShowHeaderChoices();
        }

        // ------------------------------------------------------------------ the variables of the drawing

        /// <summary>The page has a tower that is not in the drawing, and never got the variables of the one in front.</summary>
        internal bool NeedsVariables => !IsEditingTower && !_request.HasValue && _host.Presented is { } session && _variablesOf != session;

        /// <summary>
        /// The variables of the drawing <paramref name="session"/> were read: the fields offer them, and a text that was not confirmed stays. A tower
        /// that is not in the drawing as the page has it (a new one, or one with changes) takes the values they give now.
        /// </summary>
        internal void TakeVariables(ProjectVariablesReadResult registry, SessionId? session)
        {
            var options = LinkedPropertyOptions.ForPickTower(registry, out var unreadable);
            if (unreadable != null) return;
            _variables = registry;
            _variablesOf = session;
            _links.SetOptions(options);
            SetOffersReopen(false);
            TabsTakeVariables(registry);
            if ((!IsEditingTower || _dirty) && _editor.LinkedElements.Count > 0)
            {
                var values = PickTowerEffectiveDesign.Resolve(Draft, registry, PreviewCatalog);
                if (TakeValues(values)) return;
                SayBroken(values);
            }

            Recompute();
        }

        // A field whose variable is not in this drawing, or gives nothing: it is said until every one is right (review of Lote 8).
        private void SayBroken(EffectiveDesignResult<PickTowerRack> values)
        {
            var had = _hasBrokenLink;
            _hasBrokenLink = !values.IsSuccess;
            if (!_hasBrokenLink)
            {
                if (had && _statusIsOfAChange) SetStatus(string.Empty, failed: false);
                return;
            }

            SetStatus("Una variable de esta torre ya no da su valor: " + values.Error + " Escribe el valor en su campo, o elige otra variable.", failed: true);
            _statusIsOfAChange = true;
        }

        // The tower takes the values its variables give now, as an edit over what was opened: «Descartar» goes back to that.
        private bool TakeValues(EffectiveDesignResult<PickTowerRack> values)
        {
            if (!values.IsSuccess || !values.Changed) return false;
            _hasBrokenLink = false;
            var names = _editor.VariableName;
            _editor = DraftOf(values.Design, values.Variables);
            _editor.VariableName = names;
            Changed();
            SetStatus(RackDoorRules.ValuesTaken(values), failed: false);
            return true;
        }

        // How the variables of the tower are called, for the tower «Descartar» goes back to.
        private IReadOnlyDictionary<PropertyId, string> VariableNames()
            => _editor.LinkedElements.Where(element => _editor.VariableOf(element) != null).ToDictionary(element => element, element => _editor.VariableOf(element));

        // ------------------------------------------------------------------ «Volver a abrir»

        /// <summary>The variables changed since the page read them: «Volver a abrir» reads them again for a tower that is not in the drawing.</summary>
        public bool OffersReopen => _offersReopen && !IsEditingTower;

        internal void OfferReopen() => SetOffersReopen(true);

        private void SetOffersReopen(bool value)
        {
            if (_offersReopen == value) return;
            _offersReopen = value;
            OnPropertyChanged(nameof(OffersReopen));
        }

        /// <summary>«Volver a abrir».</summary>
        public void Reopen()
        {
            if (!OffersReopen || _request.HasValue) return;
            if (_host.RequestVariables() is { } refusal) SetStatus(refusal, failed: true);
        }
    }
}
