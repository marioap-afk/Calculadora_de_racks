using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Globalization;
using System.Linq;
using RackCad.Application.Systems.Shared;
using RackCad.Application.VentanaRackCad;
using RackCad.Domain.Systems.Shared;

namespace RackCad.UI.VentanaRackCad
{
    /// <summary>The help of each group of the panel, as the system of the editor words it (DG-07: every system has its own).</summary>
    public sealed record RackViewInsertGroupTexts(string Frontal, string Lateral, string Planta);

    /// <summary>
    /// What the editor tells the panel «Insertar vista…» each time it changes: the rack (its name, whether it is new, its system), whether
    /// the draft has changes, why the views cannot be inserted now (empty when they can; DG-05), the kinds of view the drawing already has
    /// (null = not known; DG-04) and the help of each group. I-90 (V10): <paramref name="ExistingViews"/> are the views of the rack the
    /// drawing has, by address, when every one of them was read without doubt; null when the window does not know them (it never guesses).
    /// </summary>
    public sealed record RackViewInsertPanelContext(
        string RackName,
        bool IsNewRack,
        string SystemName,
        bool HasChanges,
        string Reason,
        IReadOnlyList<string> ExistingKinds,
        RackViewInsertGroupTexts Texts,
        IReadOnlyList<RackViewAddress> ExistingViews = null);

    /// <summary>One check box of «Vistas de este rack»: the view by its short name in its group, and its place in the order when marked.</summary>
    public sealed class RackViewInsertOptionItem : ObservableObject
    {
        private readonly RackViewInsertPanelViewModel _owner;
        private string _label;
        private bool _isChecked;
        private int _position;
        private bool _isInDrawing;
        private bool _canMark = true;
        private string _equivalenceTag = string.Empty;
        private string _sameAsText = string.Empty;

        internal RackViewInsertOptionItem(RackViewInsertPanelViewModel owner, RackViewAddress address)
        {
            _owner = owner;
            Address = address;
            Chip = RackViewInsertChoice.ChipOf(address);
        }

        public RackViewAddress Address { get; }

        /// <summary>The name inside its group: «Fondo 1», «Salida», «Poste 3», «Planta».</summary>
        public string Chip { get; }

        /// <summary>The whole name, unique in the panel («Lateral · poste 3»): the name of the box for UI Automation.</summary>
        public string Label { get => _label; private set => SetProperty(ref _label, value); }

        /// <summary>Marked: it is in «Orden de colocación». A click marks it at the end of the order, or takes it out.</summary>
        public bool IsChecked
        {
            get => _isChecked;
            set
            {
                if (value == _isChecked) return;
                _owner.Toggle(Address);
                // The owner refreshes every item; a toggle that did nothing puts the box back as it was.
                OnPropertyChanged(nameof(IsChecked));
            }
        }

        /// <summary>The number of its place in the order («2»), shown on the box while it is marked.</summary>
        public string Number => _position > 0 ? _position.ToString(CultureInfo.InvariantCulture) : string.Empty;

        public bool HasNumber => _position > 0;

        /// <summary>
        /// «puesto 2 del orden» for UI Automation (its item status), empty when it is not marked; I-90: «ya en el dibujo» is added when the
        /// window knows the drawing has this view.
        /// </summary>
        public string NumberText
        {
            get
            {
                var parts = new List<string>();
                if (_position > 0) parts.Add("puesto " + Number + " del orden");
                if (_isInDrawing) parts.Add(InDrawingTag);
                if (_sameAsText.Length > 0) parts.Add("corte " + _equivalenceTag + ", " + _sameAsText); // I-92 (V06)
                return string.Join("; ", parts);
            }
        }

        /// <summary>I-92 (V06): the letter of the group of cuts that draw the same as this one («A»); empty when it draws unlike the others.</summary>
        public string EquivalenceTag => _equivalenceTag;

        public bool HasEquivalence => _equivalenceTag.Length > 0;

        /// <summary>I-92 (V06): «igual que los postes 1 y 4»; empty when it draws unlike the others (or that could not be proved).</summary>
        public string SameAsText => _sameAsText;

        /// <summary>I-90 (V10): the window knows the drawing already has this view of the rack (by its address, never by a guess).</summary>
        public bool IsInDrawing => _isInDrawing;

        /// <summary>The tag of a view the drawing has.</summary>
        public string InDrawingTag => "ya en el dibujo";

        /// <summary>The box can be marked: false for a view the drawing has while «Solo las que faltan» is on.</summary>
        public bool CanMark => _canMark;

        internal void Refresh(string label, bool isChecked, int position, bool isInDrawing = false, bool canMark = true,
            string equivalenceTag = "", string sameAsText = "")
        {
            Label = label;
            SetProperty(ref _isChecked, isChecked, nameof(IsChecked));
            equivalenceTag ??= string.Empty;
            sameAsText ??= string.Empty;
            if (_equivalenceTag != equivalenceTag || _sameAsText != sameAsText)
            {
                _equivalenceTag = equivalenceTag;
                _sameAsText = sameAsText;
                OnPropertyChanged(nameof(EquivalenceTag));
                OnPropertyChanged(nameof(HasEquivalence));
                OnPropertyChanged(nameof(SameAsText));
                OnPropertyChanged(nameof(NumberText));
            }

            if (_isInDrawing != isInDrawing || _canMark != canMark)
            {
                _isInDrawing = isInDrawing;
                _canMark = canMark;
                OnPropertyChanged(nameof(IsInDrawing));
                OnPropertyChanged(nameof(CanMark));
                OnPropertyChanged(nameof(NumberText));
            }

            if (_position == position) return;
            _position = position;
            OnPropertyChanged(nameof(Number));
            OnPropertyChanged(nameof(HasNumber));
            OnPropertyChanged(nameof(NumberText));
        }
    }

    /// <summary>One group of «Vistas de este rack» (Frontal · Lateral · Planta): its title, its help and its views.</summary>
    public sealed class RackViewInsertGroupItem : ObservableObject
    {
        private string _title;
        private string _help;
        private bool _hasCuts;
        private bool _canMarkAll;
        private bool _canMarkNone;
        private string _markAllLabel = "Todos los postes";
        private bool _hasGroupButtons;
        private bool _canMarkGroup;
        private bool _canUnmarkGroup;
        private bool _hasDistinctCuts;
        private bool _canMarkDistinct;
        private string _equivalenceText = string.Empty;

        internal RackViewInsertGroupItem(RackViewInsertGroup group)
        {
            Group = group;
        }

        public RackViewInsertGroup Group { get; }

        public string Title { get => _title; private set => SetProperty(ref _title, value); }

        public string Help { get => _help; private set => SetProperty(ref _help, value); }

        public ObservableCollection<RackViewInsertOptionItem> Options { get; } = new ObservableCollection<RackViewInsertOptionItem>();

        /// <summary>The group has lateral cuts by post (or by station): «Todos los postes» and «Ninguno» are offered (dolor 10).</summary>
        public bool HasCuts { get => _hasCuts; private set => SetProperty(ref _hasCuts, value); }

        /// <summary>«Todos los postes», or «Todas las estaciones» for Cantilever.</summary>
        public string MarkAllLabel { get => _markAllLabel; private set => SetProperty(ref _markAllLabel, value); }

        /// <summary>Some cut is not marked yet.</summary>
        public bool CanMarkAll { get => _canMarkAll; private set => SetProperty(ref _canMarkAll, value); }

        /// <summary>Some cut is in the order.</summary>
        public bool CanMarkNone { get => _canMarkNone; private set => SetProperty(ref _canMarkNone, value); }

        /// <summary>I-92 (V06): some cuts draw the same, so «Solo los distintos» is offered (next to «Todos los postes», which stays).</summary>
        public bool HasDistinctCuts { get => _hasDistinctCuts; private set => SetProperty(ref _hasDistinctCuts, value); }

        /// <summary>«Solo los distintos» would change the order.</summary>
        public bool CanMarkDistinct { get => _canMarkDistinct; private set => SetProperty(ref _canMarkDistinct, value); }

        /// <summary>I-92 (V06): which cuts draw the same («Se dibujan iguales: A, postes 1 a 10; …»); empty for a group without cuts.</summary>
        public string EquivalenceText { get => _equivalenceText; private set => SetProperty(ref _equivalenceText, value ?? string.Empty); }

        public bool HasEquivalenceText => _equivalenceText.Length > 0;

        /// <summary>The name of «Solo los distintos» for UI Automation (the same words as the button of Mezzanine).</summary>
        public string MarkDistinctName => "Marcar solo los cortes distintos";

        // The names of «Todos los postes» and «Ninguno» for UI Automation, which say what they do.
        public string MarkAllName => "Marcar " + MarkAllLabel.ToLowerInvariant();

        public string MarkNoneName => "Quitar " + MarkAllLabel.ToLowerInvariant() + " del orden";

        /// <summary>
        /// I-90 (V03): «Todas» and «Ninguna» of a group of two or more views with no lateral cuts (the group with cuts keeps «Todos los
        /// postes» and «Ninguno»).
        /// </summary>
        public bool HasGroupButtons { get => _hasGroupButtons; private set => SetProperty(ref _hasGroupButtons, value); }

        /// <summary>Some view of the group can still be marked.</summary>
        public bool CanMarkGroup { get => _canMarkGroup; private set => SetProperty(ref _canMarkGroup, value); }

        /// <summary>Some view of the group is in the order.</summary>
        public bool CanUnmarkGroup { get => _canUnmarkGroup; private set => SetProperty(ref _canUnmarkGroup, value); }

        // The names of «Todas» and «Ninguna» of the group for UI Automation, unique in the panel.
        public string MarkGroupName => "Marcar todas las vistas " + GroupWord;

        public string UnmarkGroupName => "Quitar del orden las vistas " + GroupWord;

        private string GroupWord => Group == RackViewInsertGroup.Frontal ? "frontales" : Group == RackViewInsertGroup.Lateral ? "laterales" : "de planta";

        internal void Refresh(string title, string help, bool hasCuts, string markAllLabel, bool canMarkAll, bool canMarkNone,
            bool hasGroupButtons = false, bool canMarkGroup = false, bool canUnmarkGroup = false,
            bool hasDistinctCuts = false, bool canMarkDistinct = false, string equivalenceText = "")
        {
            HasDistinctCuts = hasDistinctCuts;
            CanMarkDistinct = canMarkDistinct;
            EquivalenceText = equivalenceText;
            OnPropertyChanged(nameof(HasEquivalenceText));
            Title = title;
            Help = help;
            HasCuts = hasCuts;
            MarkAllLabel = markAllLabel;
            CanMarkAll = canMarkAll;
            CanMarkNone = canMarkNone;
            HasGroupButtons = hasGroupButtons;
            CanMarkGroup = canMarkGroup;
            CanUnmarkGroup = canUnmarkGroup;
            OnPropertyChanged(nameof(MarkAllName));
            OnPropertyChanged(nameof(MarkNoneName));
            OnPropertyChanged(nameof(MarkGroupName));
            OnPropertyChanged(nameof(UnmarkGroupName));
        }
    }

    /// <summary>One row of «Orden de colocación»: its number, the view, whether the draft lost it, and «Subir», «Bajar» and «Quitar».</summary>
    public sealed class RackViewInsertOrderItem : ObservableObject
    {
        private string _number;
        private string _label;
        private bool _isGone;
        private bool _canMoveUp;
        private bool _canMoveDown;

        internal RackViewInsertOrderItem(RackViewAddress address)
        {
            Address = address;
        }

        public RackViewAddress Address { get; }

        /// <summary>Its place among the views that are inserted («2»); empty for a view the draft lost (correction 5 of the review).</summary>
        public string Number { get => _number; private set => SetProperty(ref _number, value); }

        public bool HasNumber => !string.IsNullOrEmpty(_number);

        public string Label { get => _label; private set => SetProperty(ref _label, value); }

        /// <summary>The draft can no longer draw it: it stays in the order, crossed out, and is not inserted (DG-08).</summary>
        public bool IsGone { get => _isGone; private set => SetProperty(ref _isGone, value); }

        public string GoneTag => "Ya no existe en el borrador: no se insertará";

        public bool CanMoveUp { get => _canMoveUp; private set => SetProperty(ref _canMoveUp, value); }

        public bool CanMoveDown { get => _canMoveDown; private set => SetProperty(ref _canMoveDown, value); }

        // The names for UI Automation, unique in the panel (every view is once in the order).
        public string MoveUpName => "Subir " + Label;

        public string MoveDownName => "Bajar " + Label;

        public string RemoveName => "Quitar " + Label + " del orden";

        /// <summary>The whole row for UI Automation: «2: Lateral · poste 3», or, for a view the draft lost, «Lateral · poste 3; Ya no existe…».</summary>
        public string AccessibleText => IsGone ? Label + "; " + GoneTag : Number + ": " + Label;

        internal void Refresh(int index, int count, string label, bool isGone, int position)
        {
            Number = position > 0 ? position.ToString(CultureInfo.InvariantCulture) : string.Empty;
            OnPropertyChanged(nameof(HasNumber));
            Label = label;
            IsGone = isGone;
            CanMoveUp = index > 0;
            CanMoveDown = index < count - 1;
            OnPropertyChanged(nameof(MoveUpName));
            OnPropertyChanged(nameof(MoveDownName));
            OnPropertyChanged(nameof(RemoveName));
            OnPropertyChanged(nameof(AccessibleText));
        }
    }

    /// <summary>
    /// The panel «Insertar vista…» of the RackCad window (I-64 A-14, line D, fourth batch, part «ins»; the prototype «dialogos», DG-01 to
    /// DG-08, accepted by the Owner on 2026-11-26): what replaces the classic dialog «Insertar varias vistas» inside the window. It is not
    /// modal: it lives in the page of the editor, under its head, and AutoCAD and the editor stay free while the views are chosen. It is the
    /// same for every system (DG-07): an editor gives it its views (<see cref="RackViewInsertOption"/>), its system (the exposure policy of
    /// the classic dialog) and a <see cref="RackViewInsertPanelContext"/>, and receives the views chosen, in their order, when «Insertar N
    /// vistas» is pressed. Push Back, Cantilever and Cabecera take it when their editors migrate; the Cama has none (one view only).
    /// <list type="bullet">
    /// <item>DG-02: the order is the order of marking, changed with «Subir» and «Bajar». A rack of the drawing opens with nothing marked; a new
    /// rack with the first view of each group (<see cref="RackViewInsertChoice.SeedFirstOfEachGroup"/>).</item>
    /// <item>DG-03: every view is a check box, so it is once in a pass; another copy is inserted again.</item>
    /// <item>DG-04: the kinds of view the drawing already has, as the list read them.</item>
    /// <item>DG-05: the panel opens also when the views cannot be inserted now, and says why next to «Insertar N vistas».</item>
    /// <item>DG-06: no name foreseen; a new rack takes the automatic one of I-60 when it has none.</item>
    /// <item>DG-08: the panel follows the draft (<see cref="Follow"/>).</item>
    /// </list>
    /// The lists keep their items and are refreshed in place, so the box or the button with the focus survives a gesture.
    /// </summary>
    public sealed partial class RackViewInsertPanelViewModel : ObservableObject // I-90 (V11): partial, the placement in .Placement.cs
    {
        private readonly RackViewInsertChoice _choice;
        private readonly Action<IReadOnlyList<RackViewAddress>> _insert;
        private readonly Action _close;
        private RackViewInsertPanelContext _context;
        private string _failureText = string.Empty;

        /// <param name="system">The system of the rack: its exposure policy filters the views, as the classic dialog does.</param>
        /// <param name="options">The views the draft can draw now.</param>
        /// <param name="context">The rack and the state of its editor.</param>
        /// <param name="insert">What «Insertar N vistas» does with the views chosen (the editor hands them to the window).</param>
        /// <param name="close">What «Cancelar» does (the editor closes the panel).</param>
        public RackViewInsertPanelViewModel(RackSystemKind system, IEnumerable<RackViewInsertOption> options, RackViewInsertPanelContext context,
            Action<IReadOnlyList<RackViewAddress>> insert, Action close)
        {
            _choice = new RackViewInsertChoice(system, options);
            _context = context ?? throw new ArgumentNullException(nameof(context));
            _insert = insert;
            _close = close;
            Know(context);
            if (context.IsNewRack) _choice.SeedFirstOfEachGroup();
            Refresh();
        }

        /// <summary>The choice behind the panel (the views offered and the order).</summary>
        public RackViewInsertChoice Choice => _choice;

        public RackViewInsertPanelContext Context => _context;

        // ------------------------------------------------------------------ the texts

        public string Title => _context.IsNewRack
            ? "Insertar " + (RackCadDraftNaming.NewText(_context.SystemName ?? string.Empty).EndsWith(" nueva", StringComparison.Ordinal) ? "la " : "el ") // T7 cab: «la Cabecera nueva»
              + RackCadDraftNaming.NewText(_context.SystemName ?? string.Empty) + " en el dibujo"
            : "Insertar vistas de " + (string.IsNullOrWhiteSpace(_context.RackName) ? "este rack" : _context.RackName.Trim());

        public string Lead => EffectivePlacement == RackCad.Application.Views.Placement.RackViewPlacementMode.Automatic // I-90 (V11)
            ? "Marca las vistas y ordénalas en «Orden de colocación»: AutoCAD pide el punto de la primera y pone las demás a su derecha en ese orden. Mientras eliges, AutoCAD y el editor siguen libres."
            : "Marca las vistas y ordénalas en «Orden de colocación»: AutoCAD pide el punto de cada una en ese orden. Mientras eliges, AutoCAD y el editor siguen libres.";

        public ObservableCollection<RackViewInsertGroupItem> Groups { get; } = new ObservableCollection<RackViewInsertGroupItem>();

        public ObservableCollection<RackViewInsertOrderItem> Order { get; } = new ObservableCollection<RackViewInsertOrderItem>();

        public bool IsOrderEmpty => _choice.IsEmpty;

        public string EmptyText => "Todavía no hay vistas: márcalas en «Vistas de este rack». Se añaden aquí en el orden en que las marques.";

        public bool HasGone => _choice.HasGone;

        public string GoneText =>
            "Lo tachado ya no existe en el borrador (cambiaron los fondos o los frentes): no se insertará. Quítalo, o devuelve el borrador a como estaba.";

        /// <summary>DG-04: the kinds of view the drawing already has (a rack of the drawing only).</summary>
        public string ExistingText
        {
            get
            {
                if (_context.IsNewRack) return string.Empty;
                if (_choice.KnowsDrawing) return KnownDrawingText();
                const string again = "una vista que ya existe se coloca otra vez, enlazada al mismo rack.";
                var kinds = (_context.ExistingKinds ?? Array.Empty<string>()).Where(k => !string.IsNullOrWhiteSpace(k)).ToList();
                if (kinds.Count == 0) return "La lista del dibujo no dice qué vistas tiene ya este rack: " + again;
                return "En el dibujo ya hay: " + JoinY(kinds) + " (según la última lectura de la lista). La ventana todavía no sabe cuál es cada una "
                       + "(de qué fondo o de qué poste): " + again;
            }
        }

        public bool HasExistingText => !string.IsNullOrEmpty(ExistingText);

        public int InsertCount => _choice.InsertCount;

        /// <summary>«Insertar 2 vistas», «Insertar con 3 vistas» for a new rack, or «Elige al menos una vista».</summary>
        public string InsertLabel
        {
            get
            {
                var n = _choice.InsertCount;
                if (n == 0) return "Elige al menos una vista";
                return (_context.IsNewRack ? "Insertar con " : "Insertar ") + Plural(n, "vista", "vistas");
            }
        }

        /// <summary>DG-05: why the views cannot be inserted now, next to the button; empty when they can.</summary>
        public string Reason => _context.Reason ?? string.Empty;

        public bool HasReason => !string.IsNullOrEmpty(Reason);

        public bool CanInsert => _choice.InsertCount > 0 && !HasReason;

        /// <summary>What happens when AutoCAD writes (decision 10 of Dinámico: the draft first, in the views that exist).</summary>
        public string Note => _context.IsNewRack
            ? "Rack nuevo: se inserta con una identidad nueva y, si no le pones nombre, toma el automático (I-60)."
            : _context.HasChanges
                ? "Hay cambios: AutoCAD escribe antes el borrador en las vistas que ya existen y luego coloca las nuevas, enlazadas al rack."
                : "Sin cambios: AutoCAD redibuja tal cual las vistas que ya existen y luego coloca las nuevas, enlazadas al rack.";

        /// <summary>
        /// What a cancellation of the placement in AutoCAD leaves (I-90, A-1 of the audit of parity A). Each view of the batch is placed on its
        /// own (ID18: «never treats the independent placements as one transaction»), so a cancellation after the first point keeps the views
        /// already placed (PLACEMENT_CANCELLED_PARTIAL_BATCH): with two or more views the note says so, and it promises no rollback.
        /// </summary>
        public string CancelNote
        {
            get
            {
                var several = _choice.InsertCount >= 2;
                if (EffectivePlacement == RackCad.Application.Views.Placement.RackViewPlacementMode.Automatic) return AutomaticCancelNote; // I-90 (V11)
                if (_context.IsNewRack)
                    return several
                        ? "Si cancelas la colocación en AutoCAD en la primera vista, el rack nuevo no se inserta y sigue aquí; si cancelas después, el rack nuevo queda en el dibujo con las vistas que ya colocaste y las demás no se insertan."
                        : "Si cancelas la colocación en AutoCAD, el rack nuevo no se inserta y sigue aquí.";
                return several
                    ? "Si cancelas la colocación en AutoCAD, las vistas que ya existían quedan escritas; las nuevas que ya colocaste se quedan en el dibujo, enlazadas al rack, y las demás no se insertan."
                    : "Si cancelas la colocación en AutoCAD, las vistas que ya existían quedan escritas y no se coloca ninguna nueva.";
            }
        }

        // ------------------------------------------------------------------ I-90: all, none, only the missing ones and the summary

        /// <summary>«Todas» is offered: some view can still be marked.</summary>
        public bool CanMarkAllViews => _choice.CanMarkAll;

        /// <summary>«Ninguna» is offered: the order is not empty.</summary>
        public bool CanUnmarkAllViews => !_choice.IsEmpty;

        /// <summary>«Solo las que faltan» can be used: a rack of the drawing whose views the window knows by address.</summary>
        public bool CanOnlyMissing => !_context.IsNewRack && _choice.KnowsDrawing;

        /// <summary>A new rack has nothing in the drawing: the box is not shown (review, narrow panel).</summary>
        public bool ShowsOnlyMissing => !_context.IsNewRack;

        /// <summary>«Solo las que faltan» (V10). Off by default: the panel keeps the behaviour of before (a view that exists can be placed again).</summary>
        public bool OnlyMissing
        {
            get => _choice.OnlyMissing;
            set
            {
                if (value == _choice.OnlyMissing) return;
                Changed(_choice.SetOnlyMissing(value));
                OnPropertyChanged(nameof(OnlyMissing));
            }
        }

        public string OnlyMissingLabel => "Solo las que faltan en el dibujo";

        /// <summary>Why «Solo las que faltan» is off for a rack of the drawing (the window does not know which view is which).</summary>
        public string OnlyMissingHelp => _context.IsNewRack ? string.Empty
            : _choice.KnowsDrawing
                ? "Las vistas que ya están en el dibujo salen del orden y no se pueden marcar."
                : "No disponible: la ventana no sabe con certeza qué vistas de este rack hay en el dibujo.";

        /// <summary>
        /// The summary of what «Insertar N vistas» will do, before it is pressed (V02): how many views, by group, and which of them the
        /// drawing already has (they are placed again). Empty when nothing is marked.
        /// </summary>
        public string Summary
        {
            get
            {
                var views = _choice.ToInsert;
                if (views.Count == 0)
                {
                    return _choice.OnlyMissing && _choice.Missing.Count == 0
                        ? "Todas las vistas que puede dibujar el borrador ya están en el dibujo: no falta ninguna."
                        : string.Empty;
                }

                var parts = new List<string>();
                var frontal = views.Count(v => RackViewInsertChoice.GroupOf(v) == RackViewInsertGroup.Frontal);
                var lateral = views.Count(v => RackViewInsertChoice.GroupOf(v) == RackViewInsertGroup.Lateral);
                var planta = views.Count(v => RackViewInsertChoice.GroupOf(v) == RackViewInsertGroup.Planta);
                if (frontal > 0) parts.Add(Plural(frontal, "frontal", "frontales"));
                if (lateral > 0) parts.Add(Plural(lateral, "lateral", "laterales"));
                if (planta > 0) parts.Add(Plural(planta, "planta", "plantas"));
                var text = (_context.IsNewRack ? "Se insertará el rack nuevo con " : "Se insertarán ") + Plural(views.Count, "vista", "vistas")
                           + ": " + JoinY(parts) + ", " + PlacementSummaryPart + "."; // I-90 (V11)
                var again = _choice.MarkedInDrawing;
                if (again.Count > 0)
                {
                    var labels = again.Select(a => _choice.Options.First(o => o.Address.Equals(a)).Label).ToList();
                    text += " " + (again.Count == 1 ? "Ya está en el dibujo y se colocará otra vez: " : "Ya están en el dibujo y se colocarán otra vez: ")
                            + JoinY(labels) + ".";
                }

                return text;
            }
        }

        public bool HasSummary => !string.IsNullOrEmpty(Summary);

        // ------------------------------------------------------------------ the gestures

        public bool Toggle(RackViewAddress address) => Changed(_choice.Toggle(address));

        public bool MoveUp(int index) => Changed(_choice.MoveUp(index));

        public bool MoveDown(int index) => Changed(_choice.MoveDown(index));

        public bool Remove(int index) => Changed(_choice.Remove(index));

        /// <summary>The row of the order of that view.</summary>
        public int IndexOf(RackViewAddress address) => _choice.IndexOf(address);

        /// <summary>«Todos los postes».</summary>
        public bool MarkAllCuts() => Changed(_choice.MarkAllCuts());

        /// <summary>«Ninguno».</summary>
        public bool UnmarkAllCuts() => Changed(_choice.UnmarkAllCuts());

        /// <summary>I-92 (V06): «Solo los distintos», one cut of each group of cuts that draw the same.</summary>
        public bool MarkDistinctCuts() => Changed(_choice.MarkDistinctCuts());

        /// <summary>I-90: «Todas» of a group.</summary>
        public bool MarkGroup(RackViewInsertGroup group) => Changed(_choice.MarkGroup(group));

        /// <summary>I-90: «Ninguna» of a group.</summary>
        public bool UnmarkGroup(RackViewInsertGroup group) => Changed(_choice.UnmarkGroup(group));

        /// <summary>I-90: «Todas» of the panel.</summary>
        public bool MarkAllViews() => Changed(_choice.MarkAll());

        /// <summary>I-90: «Ninguna» of the panel.</summary>
        public bool UnmarkAllViews() => Changed(_choice.UnmarkAll());

        /// <summary>«Insertar N vistas»: the views the draft can draw, in their order, go to the editor; nothing when it cannot insert now.</summary>
        public bool Insert()
        {
            if (!CanInsert || _insert == null) return false;
            _insert(new RackViewInsertOrder(_choice.ToInsert, EffectivePlacement)); // I-90 (V11): the views and how AutoCAD places them
            return true;
        }

        /// <summary>«Cancelar»: the panel closes and nothing is inserted.</summary>
        public void Close() => _close?.Invoke();

        /// <summary>A failure of a gesture of the panel, contained by its view and said in the panel.</summary>
        public string FailureText => _failureText;

        public void SayFailure(string text)
        {
            _failureText = text ?? string.Empty;
            OnPropertyChanged(nameof(FailureText));
        }

        // ------------------------------------------------------------------ the editor

        /// <summary>The draft changed (DG-08): the views it can draw now, and the state of its editor.</summary>
        public void Follow(IEnumerable<RackViewInsertOption> options, RackViewInsertPanelContext context)
        {
            _choice.Follow(options);
            if (context != null)
            {
                _context = context;
                Know(context);
            }

            Refresh();
        }

        /// <summary>Only the state of the editor changed (it can insert now or not, it has changes).</summary>
        public void Update(RackViewInsertPanelContext context)
        {
            if (context == null || Equals(context, _context)) return;
            _context = context;
            Know(context);
            RefreshGroups();
            RefreshOrder();
            RaiseTexts();
        }

        // ------------------------------------------------------------------ internals

        private bool Changed(bool changed)
        {
            Refresh();
            return changed;
        }

        private void Refresh()
        {
            RefreshGroups();
            RefreshOrder();
            RaiseTexts();
        }

        private void RefreshGroups()
        {
            var groups = _choice.Groups;
            Sync(Groups, groups, g => g.Group, g => new RackViewInsertGroupItem(g));
            foreach (var group in Groups)
            {
                var options = _choice.OptionsOf(group.Group);
                Sync(group.Options, options.Select(o => o.Address).ToList(), o => o.Address, a => new RackViewInsertOptionItem(this, a));
                foreach (var item in group.Options)
                {
                    var option = options.First(o => o.Address.Equals(item.Address));
                    var inDrawing = _choice.IsInDrawing(item.Address);
                    item.Refresh(option.Label, _choice.IsMarked(item.Address), _choice.PositionOf(item.Address), inDrawing,
                        !(inDrawing && _choice.OnlyMissing), _choice.CutGroupOf(item.Address)?.Letter ?? string.Empty,
                        RackCutEquivalenceText.SameAs(_choice, item.Address));
                }

                var cuts = options.Where(o => RackViewInsertChoice.IsIndexedCut(o.Address)).ToList();
                var stations = cuts.Count > 0 && cuts.All(o => o.Address.Variant.Kind == RackViewVariantKind.Station);
                var markable = cuts.Where(o => !(_choice.OnlyMissing && _choice.IsInDrawing(o.Address))).ToList();
                group.Refresh(TitleOf(group.Group, cuts.Count > 0, stations), HelpOf(group.Group), cuts.Count > 0,
                    stations ? "Todas las estaciones" : "Todos los postes", markable.Any(o => !_choice.IsMarked(o.Address)), _choice.AnyCutMarked,
                    cuts.Count == 0 && options.Count >= 2, _choice.CanMarkGroup(group.Group), _choice.AnyMarkedIn(group.Group),
                    cuts.Count > 0 && _choice.HasEquivalentCuts, cuts.Count > 0 && _choice.CanMarkDistinctCuts,
                    cuts.Count > 0 ? RackCutEquivalenceText.Describe(_choice) : string.Empty); // I-92 (V06)
            }
        }

        private void RefreshOrder()
        {
            var order = _choice.Order;
            Sync(Order, order.Select(e => e.Address).ToList(), o => o.Address, a => new RackViewInsertOrderItem(a));
            for (var i = 0; i < Order.Count; i++)
                Order[i].Refresh(i, Order.Count, order[i].Label, order[i].IsGone, order[i].Position);
        }

        private void RaiseTexts()
        {
            OnPropertyChanged(nameof(Title));
            OnPropertyChanged(nameof(IsOrderEmpty));
            OnPropertyChanged(nameof(HasGone));
            OnPropertyChanged(nameof(ExistingText));
            OnPropertyChanged(nameof(HasExistingText));
            OnPropertyChanged(nameof(InsertCount));
            OnPropertyChanged(nameof(InsertLabel));
            OnPropertyChanged(nameof(Reason));
            OnPropertyChanged(nameof(HasReason));
            OnPropertyChanged(nameof(CanInsert));
            OnPropertyChanged(nameof(Note));
            OnPropertyChanged(nameof(CancelNote));
            OnPropertyChanged(nameof(CanMarkAllViews));
            OnPropertyChanged(nameof(CanUnmarkAllViews));
            OnPropertyChanged(nameof(CanOnlyMissing));
            OnPropertyChanged(nameof(ShowsOnlyMissing));
            OnPropertyChanged(nameof(OnlyMissing));
            OnPropertyChanged(nameof(OnlyMissingHelp));
            OnPropertyChanged(nameof(Summary));
            OnPropertyChanged(nameof(HasSummary));
            RaisePlacement(); // I-90 (V11)
        }

        // What the window knows of the drawing: only for a rack of the drawing, and only the views it gave by address (never a guess).
        private void Know(RackViewInsertPanelContext context)
            => _choice.Know(context.IsNewRack ? null : context.ExistingViews);

        private string KnownDrawingText()
        {
            var inDrawing = _choice.InDrawing;
            if (inDrawing.Count == 0) return "Este rack todavía no tiene vistas en el dibujo.";
            var offered = _choice.Options.Where(o => _choice.IsInDrawing(o.Address)).Select(o => o.Label).ToList();
            var others = inDrawing.Count - offered.Count;
            var text = "En el dibujo ya hay " + Plural(inDrawing.Count, "vista", "vistas") + " de este rack";
            if (offered.Count > 0) text += ": " + JoinY(offered);
            if (others > 0) text += (offered.Count > 0 ? ", y " : ", ") + Plural(others, "que el borrador ya no dibuja", "que el borrador ya no dibuja");
            return text + ". Llevan «ya en el dibujo»; si marcas una, se coloca otra vez, enlazada al mismo rack, salvo con «Solo las que faltan».";
        }

        private static string TitleOf(RackViewInsertGroup group, bool hasCuts, bool stations)
        {
            switch (group)
            {
                case RackViewInsertGroup.Frontal: return "Frontal";
                case RackViewInsertGroup.Lateral: return hasCuts ? (stations ? "Lateral (corte por estación)" : "Lateral (corte por poste)") : "Lateral";
                default: return "Planta";
            }
        }

        private string HelpOf(RackViewInsertGroup group)
        {
            var texts = _context.Texts;
            if (texts == null) return string.Empty;
            switch (group)
            {
                case RackViewInsertGroup.Frontal: return texts.Frontal ?? string.Empty;
                case RackViewInsertGroup.Lateral: return texts.Lateral ?? string.Empty;
                default: return texts.Planta ?? string.Empty;
            }
        }

        // The items of a list follow the keys in their order: an item that stays is moved, not replaced, so its container (and the focus in
        // it) survives; a new key gets a new item; an item whose key went away is removed.
        private static void Sync<TItem, TKey>(ObservableCollection<TItem> items, IReadOnlyList<TKey> keys, Func<TItem, TKey> keyOf, Func<TKey, TItem> create)
        {
            for (var i = items.Count - 1; i >= 0; i--)
            {
                if (!keys.Contains(keyOf(items[i]))) items.RemoveAt(i);
            }

            for (var i = 0; i < keys.Count; i++)
            {
                var at = -1;
                for (var j = i; j < items.Count; j++)
                {
                    if (!EqualityComparer<TKey>.Default.Equals(keyOf(items[j]), keys[i])) continue;
                    at = j;
                    break;
                }

                if (at < 0) items.Insert(i, create(keys[i]));
                else if (at != i) items.Move(at, i);
            }
        }

        internal static string JoinY(IReadOnlyList<string> parts)
        {
            if (parts.Count == 0) return string.Empty;
            if (parts.Count == 1) return parts[0];
            return string.Join(", ", parts.Take(parts.Count - 1)) + " y " + parts[parts.Count - 1];
        }

        private static string Plural(int n, string one, string many) => n.ToString(CultureInfo.InvariantCulture) + " " + (n == 1 ? one : many);
    }
}
