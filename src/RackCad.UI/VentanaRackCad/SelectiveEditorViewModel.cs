using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using RackCad.Domain.Systems.Dynamic;
using RackCad.Application.Systems.Dynamic;
using RackCad.Application.Persistence;
using RackCad.Application.Catalogs;
using RackCad.Application.ProjectVariables;
using RackCad.Application.RackFrames;
using RackCad.Application.Systems.Selective;
using RackCad.Application.Systems.Shared;
using RackCad.Application.VentanaRackCad;
using RackCad.Domain.Systems.Selective;
using RackCad.Domain.Systems.Shared;

using RackCad.Domain.RackFrames;

namespace RackCad.UI.VentanaRackCad
{
    /// <summary>One option of a list of the Selectivo editor: the value it writes and what it shows.</summary>
    public sealed record SelectiveChoiceOption(string Value, string Label)
    {
        // What a list item says to a screen reader and to the search by typing: its label, never the shape of the record (smoke of I-74
        // Lote 04, the variants of «Extremos y seguridad»).
        public override string ToString() => Label;
    }

    internal static class SystemCabeceraChoices
    {
        public static readonly IReadOnlyList<SelectiveChoiceOption> Types =
            HeaderTypes.Options.Select(type => new SelectiveChoiceOption(type.Text, type.Label)).ToList(); // the list of its variable too (I-74 Lote 18)

        /// <summary>
        /// «Tipo de cabecera» and «Poste» of the rack. <paramref name="template"/> (I-76): the cabecera template the rack uses, which gives
        /// the type, and the post when it is a formed one (<see cref="RackCabeceraTemplateChoice.PostOf"/>); those are then not chosen apart.
        /// </summary>
        public static IReadOnlyList<SelectiveChoiceItem> Rack(RackCatalog catalog, FrameConstruction construction,
            string postId, double peralte, Func<FrameConstruction, ProfileCatalogEntry, string> apply, bool readOnly,
            DrawingCabeceraTemplate template = null)
        {
            var given = template == null ? null : "Lo da la plantilla «" + template.Name + "»: elige «Calculadas» en «Plantilla de cabecera» para cambiarlo.";
            var profiles = RackHeaderPosts.For(catalog, construction)
                .Where(profile => profile != null && !string.IsNullOrWhiteSpace(profile.Id))
                .GroupBy(profile => profile.Id.Trim(), StringComparer.OrdinalIgnoreCase)
                .Select(group => group.First()).OrderBy(profile => profile.Label, StringComparer.CurrentCultureIgnoreCase)
                .ToList();
            var selected = RackHeaderPosts.Select(catalog, construction, postId, peralte);
            return new[]
            {
                Default(construction, type => Choose(type, RackHeaderPosts.Select(catalog, type, postId, peralte)), readOnly || template != null, given),
                new SelectiveChoiceItem("post", "Poste", profiles.Select(profile =>
                    new SelectiveChoiceOption(profile.Id.Trim(), profile.Label ?? profile.Id)).ToList(),
                    selected?.Id.Trim(), RackCabeceraTemplateChoice.GivesPost(template) ? given : string.Empty,
                    value => Choose(construction, profiles.FindProfile(value)), readOnly || RackCabeceraTemplateChoice.GivesPost(template))
            };

            string Choose(FrameConstruction type, ProfileCatalogEntry profile)
                => profile == null ? "El catálogo no tiene un poste para ese tipo de cabecera." : apply(type, profile);
        }

        public static SelectiveChoiceItem Default(FrameConstruction value, Func<FrameConstruction, string> apply, bool readOnly, string hint = null)
            => new SelectiveChoiceItem("headerConstruction", "Tipo de cabecera", Types, value.ToString(),
                hint ?? "El de todas las cabeceras del rack.", selected => apply(Enum.Parse<FrameConstruction>(selected)), readOnly);

        /// <summary>The value of «Calculadas» in «Plantilla de cabecera».</summary>
        internal const string CalculatedKey = "calc";

        /// <summary>
        /// I-76 (Owner, 2026-12-13: «Todo el rack»): «Plantilla de cabecera» of a Dinámico or a Push Back: «Calculadas», or a template of the
        /// drawing that every calculated cabecera of the rack takes. The ones of the drawing are offered, and the one of the rack when the
        /// drawing does not have it; the rack keeps its own version of the one it uses until the page «Plantillas» updates it.
        /// </summary>
        public static SelectiveChoiceItem Template(IReadOnlyList<DrawingCabeceraTemplate> drawing, DrawingCabeceraTemplate current,
            Func<DrawingCabeceraTemplate, string> choose, bool readOnly)
        {
            var usable = (drawing ?? Array.Empty<DrawingCabeceraTemplate>()).Where(DrawingCabeceraTemplates.IsUsable).ToList();
            var own = DrawingCabeceraTemplates.IsUsable(current) && DrawingCabeceraTemplates.Find(usable, current.Id) == null;
            var offered = usable.Concat(own ? new[] { current } : Array.Empty<DrawingCabeceraTemplate>())
                .OrderBy(t => t.Name, StringComparer.CurrentCultureIgnoreCase).ThenBy(t => t.Id, StringComparer.OrdinalIgnoreCase).ToList();
            var options = new[] { new SelectiveChoiceOption(CalculatedKey, "Calculadas") }
                .Concat(offered.Select(t => new SelectiveChoiceOption(KeyOf(t), t.Name))).ToList();
            var ofDrawing = current == null ? null : DrawingCabeceraTemplates.Find(usable, current.Id);
            var hint = current == null
                ? "Una plantilla del dibujo para todas las cabeceras del rack, o las calculadas."
                : "Todas las cabeceras del rack que no son propias, " + (current.EachPostHeight ? "con el alto que calcula cada una" : "de " + DrawingTemplatesText.Height(current))
                  + (DrawingCabeceraTemplates.GivenPostPeralte(current).HasValue ? ", y todos los postes con el peralte de la plantilla, " + DrawingTemplatesText.Peralte(current) : string.Empty) + "."
                  + (ofDrawing != null && !DrawingCabeceraTemplates.SameVersion(ofDrawing, current) ? " El rack tiene otra versión de la plantilla: se actualiza en «Plantillas»." : string.Empty);
            return new SelectiveChoiceItem("cabeceraTemplate", "Plantilla de cabecera", options, current == null ? CalculatedKey : KeyOf(current), hint,
                value => value == CalculatedKey ? choose(null)
                    : offered.FirstOrDefault(t => KeyOf(t) == value) is { } chosen ? choose(chosen) : "Esa plantilla ya no está en el dibujo.", readOnly);
        }

        private static string KeyOf(DrawingCabeceraTemplate template) => "tpl:" + template.Id.Trim().ToUpperInvariant();
    }

    /// <summary>
    /// One value of the Selectivo editor chosen from a list (a post or a larguero of the catalog, a peralte the catalog allows, the detail of
    /// the dimensions): its label, its options, the hint when the selection has several values, and its error. Like the field of the
    /// editor, the item lives as long as the editor and a recomposition refreshes it in place. Choosing the value it shows changes nothing.
    /// </summary>
    public sealed partial class SelectiveChoiceItem : ObservableObject
    {
        private Func<string, string> _commit;
        private IReadOnlyList<SelectiveChoiceOption> _options;
        private string _selectedValue;
        private string _shownValue;
        private string _hint;
        private string _error = string.Empty;
        private bool _isReadOnly;
        private bool _committing;
        private bool _refreshing;
        private bool _showAgain;
        private bool _showAgainQueued;

        public SelectiveChoiceItem(string key, string label, IReadOnlyList<SelectiveChoiceOption> options, string selectedValue, string hint,
            Func<string, string> commit, bool isReadOnly = false)
        {
            Key = key;
            Label = label;
            _options = options ?? Array.Empty<SelectiveChoiceOption>();
            _selectedValue = selectedValue;
            _shownValue = selectedValue;
            _hint = hint ?? string.Empty;
            _commit = commit;
            _isReadOnly = isReadOnly;
        }

        public string Key { get; }

        public string Label { get; }

        public IReadOnlyList<SelectiveChoiceOption> Options => _options;

        /// <summary>«Varía» when the values of the selection differ and nothing is chosen; empty otherwise.</summary>
        public string Hint
        {
            get => _hint;
            private set => SetProperty(ref _hint, value ?? string.Empty);
        }

        public string Error
        {
            get => _error;
            private set => SetProperty(ref _error, value ?? string.Empty);
        }

        public bool IsReadOnly
        {
            get => _isReadOnly;
            private set
            {
                if (SetProperty(ref _isReadOnly, value)) OnPropertyChanged(nameof(IsEnabled));
            }
        }

        public bool IsEnabled => !_isReadOnly;

        /// <summary>
        /// The value chosen. A choice of the user goes to the draft at once; the value it showed, or no value (a list that empties while it
        /// is refreshed), changes nothing.
        /// </summary>
        public string SelectedValue
        {
            get => Shown;
            set
            {
                if (_refreshing || string.IsNullOrEmpty(value) || string.Equals(value, Shown, StringComparison.Ordinal)) return;
                if (_variable != null && (value == ListVariable.Value || _variable.Shows))
                {
                    ChooseWithVariable(value); // I-74 Lote 23
                    return;
                }

                _selectedValue = value;
                OnPropertyChanged(nameof(SelectedValue));
                Commit();
            }
        }

        private void Commit()
        {
            if (_committing || _commit == null || _isReadOnly) return;
            if (string.Equals(_selectedValue, _shownValue, StringComparison.Ordinal))
            {
                Error = string.Empty;
                return;
            }

            var pushed = _selectedValue;
            _committing = true;
            try
            {
                Error = _commit(_selectedValue) ?? string.Empty;
            }
            finally
            {
                _committing = false;
            }

            // I-74 Lote 13 (smoke, OV-05): a choice the draft refused applied nothing and rebuilt nothing, so the list still holds the
            // refused value; it goes back to the value it showed, with the reason. A change that rebuilt the fields brought its own value.
            if (Error.Length > 0 && string.Equals(_selectedValue, pushed, StringComparison.Ordinal)
                && !string.Equals(_shownValue, pushed, StringComparison.Ordinal))
            {
                _selectedValue = _shownValue;
                _showAgain = true;
            }

            // I-72 A-9 (H-1): the control that pushed the value is still inside its own selection change, and what it is told
            // there it does not select. A value the draft refused, or changed, is shown again once the control is done.
            var showAgain = _showAgain || !string.Equals(_selectedValue, pushed, StringComparison.Ordinal);
            _showAgain = false;
            if (showAgain) ShowAgainLater();
        }

        private void ShowAgainLater()
        {
            if (_showAgainQueued) return;
            var dispatcher = System.Windows.Threading.Dispatcher.FromThread(System.Threading.Thread.CurrentThread);
            if (dispatcher == null) return; // no control listens on a thread that has no dispatcher
            _showAgainQueued = true;
            dispatcher.BeginInvoke(System.Windows.Threading.DispatcherPriority.Normal, new Action(ShowAgain));
        }

        /// <summary>Tells the control its value from nothing: a ComboBox that already holds the value, with another option selected, selects it.</summary>
        private void ShowAgain()
        {
            _showAgainQueued = false;
            if (Shown == null) return;
            _refreshing = true;
            try
            {
                _blank = true;
                OnPropertyChanged(nameof(SelectedValue));
                _blank = false;
                OnPropertyChanged(nameof(SelectedValue));
            }
            finally
            {
                _blank = false;
                _refreshing = false;
            }
        }

        internal void SetReadOnly(bool readOnly)
        {
            IsReadOnly = readOnly;
            Follow(_variable);
        }

        /// <summary>I-74 Lote 07: a variable of its list governs it; the list is read only and says why.</summary>
        internal void SetGoverned(string hint)
        {
            IsReadOnly = true;
            Hint = hint;
            Follow(_variable); // I-74 Lote 23: a field under it is not taken away by the list any more
        }

        // Keeping the choices in place avoids detaching a ComboBox while WPF is processing its selection.
        internal static bool RefreshList(ref IReadOnlyList<SelectiveChoiceItem> current, IReadOnlyList<SelectiveChoiceItem> next)
        {
            if (!current.Select(item => item.Key).SequenceEqual(next.Select(item => item.Key), StringComparer.Ordinal))
            {
                current = next;
                return true;
            }

            for (var i = 0; i < current.Count; i++) current[i].Refresh(next[i]);
            return false;
        }

        internal void Refresh(SelectiveChoiceItem next)
        {
            var optionsChanged = !_options.SequenceEqual(next._options);
            var shown = Shown;
            _commit = next._commit;
            _shownValue = next._shownValue;
            _refreshing = true;
            try
            {
                if (optionsChanged)
                {
                    // I-72 A-9 (H-2): a ComboBox that loses its selected option with its list reads the value back while it
                    // is still changing its selection, and then holds the new value with nothing selected. With no value
                    // while the list changes, the value arrives after the list and is selected. Not inside the change of
                    // this very control: there it is shown again afterwards.
                    if (!_committing && shown != null)
                    {
                        _blank = true;
                        OnPropertyChanged(nameof(SelectedValue));
                    }

                    _options = next._options;
                    OnPropertyChanged(nameof(Options));
                }

                _selectedValue = next._selectedValue;
                IsReadOnly = next._isReadOnly;
                Follow(next._variable);
                _blank = false;
                if (optionsChanged || !string.Equals(shown, Shown, StringComparison.Ordinal))
                {
                    OnPropertyChanged(nameof(SelectedValue));
                    if (_committing) _showAgain = true;
                }

                Hint = next._hint;
                Error = string.Empty;
            }
            finally
            {
                _refreshing = false;
            }
        }
    }

    /// <summary>
    /// One cell of the matrix of the Selectivo editor: front × level over the fondos of the scope, with one datum (the pallet, width ×
    /// height; decision 1 of the Owner on Selectivo), «varía» when the fondos differ, and the floor line of a level on the floor with no
    /// larguero (decision 4), and T / P of the entrega 2 (in <c>SelectiveEditorViewModel.Safety.cs</c>). Refreshed in place.
    /// </summary>
    public sealed partial class SelectiveCellItem : ObservableObject
    {
        private string _text = string.Empty;
        private string _detail = string.Empty;
        private bool _showDetail;
        private bool _exists;
        private bool _isSelected;
        private bool _isPrimary;
        private bool _isOnFloor;
        private bool _varies;
        private bool _isModified;
        private bool _isDistinct;
        private bool _isManual;
        private string _accessibleText = string.Empty;

        public SelectiveCellItem(int frontIndex, int levelIndex)
        {
            FrontIndex = frontIndex;
            LevelIndex = levelIndex;
        }

        public int FrontIndex { get; }

        public int LevelIndex { get; }

        public string Text { get => _text; private set => SetProperty(ref _text, value); }

        /// <summary>«Ver detalle en celdas» (decision 1): the pallets per level and the peralte, or «piso».</summary>
        public string Detail { get => _detail; private set => SetProperty(ref _detail, value); }

        public bool ShowDetail { get => _showDetail; private set => SetProperty(ref _showDetail, value); }

        public bool Exists { get => _exists; private set => SetProperty(ref _exists, value); }

        public bool IsSelected { get => _isSelected; private set => SetProperty(ref _isSelected, value); }

        public bool IsPrimary { get => _isPrimary; private set => SetProperty(ref _isPrimary, value); }

        /// <summary>N1 of a front with no «Larguero a piso»: the pallet is on the floor, with no larguero (the floor line of decision 4).</summary>
        public bool IsOnFloor { get => _isOnFloor; private set => SetProperty(ref _isOnFloor, value); }

        /// <summary>The fondos of the scope do not have the same pallet in this cell («varía»; decision 2).</summary>
        public bool Varies { get => _varies; private set => SetProperty(ref _varies, value); }

        /// <summary>The cell differs from what was last read from the drawing or written to it (the legend: «Modificada en el borrador»).</summary>
        public bool IsModified { get => _isModified; private set => SetProperty(ref _isModified, value); }

        /// <summary>The cell is not like most cells of the view (the legend: «Distinta del resto»); a modified cell says modified instead.</summary>
        public bool IsDistinct { get => _isDistinct; private set => SetProperty(ref _isDistinct, value); }

        /// <summary>The cell has a manual larguero length or a manual clear (the legend: «M Valor manual»).</summary>
        public bool IsManual { get => _isManual; private set => SetProperty(ref _isManual, value); }

        /// <summary>What a screen reader says of the cell, and its name for UI Automation: its position first («Frente 2 · Nivel 3: 42×60»).</summary>
        public string AccessibleText { get => _accessibleText; private set => SetProperty(ref _accessibleText, value); }

        internal void Set(string text, string detail, bool showDetail, bool exists, bool isSelected, bool isPrimary, bool isOnFloor, bool varies, string accessible,
            bool isModified = false, bool isDistinct = false, bool isManual = false)
        {
            Text = text;
            Detail = detail;
            ShowDetail = showDetail && exists;
            Exists = exists;
            IsSelected = isSelected;
            IsPrimary = isPrimary;
            IsOnFloor = isOnFloor;
            Varies = varies;
            IsModified = isModified && exists;
            IsDistinct = isDistinct && exists && !isModified;
            IsManual = isManual && exists;
            AccessibleText = accessible;
        }
    }

    /// <summary>One row of the matrix: «N4» … «N1», top to bottom.</summary>
    public sealed class SelectiveMatrixRow
    {
        public SelectiveMatrixRow(int levelIndex, string label, IReadOnlyList<SelectiveCellItem> cells)
        {
            LevelIndex = levelIndex;
            Label = label;
            Cells = cells;
        }

        public int LevelIndex { get; }

        public string Label { get; }

        /// <summary>The name of the head of the row for UI Automation (the approved draft): «Nivel 1, el piso: seleccionar la fila».</summary>
        public string AccessibleText => "Nivel " + (LevelIndex + 1).ToString(CultureInfo.InvariantCulture) + (LevelIndex == 0 ? ", el piso" : string.Empty) + ": seleccionar la fila";

        public IReadOnlyList<SelectiveCellItem> Cells { get; }
    }

    /// <summary>The scope of the inspector (the approved draft: «Celda · Frente · Nivel · Todo»).</summary>
    public enum SelectiveEditScope
    {
        Cell,
        Front,
        Level,
        All,
    }

    /// <summary>One button of a segmented choice of the editor (the fondos of the view, the scope of the inspector): its label and whether it is the chosen one.</summary>
    public sealed class SelectiveSegmentOption : ObservableObject
    {
        private string _label;
        private bool _isOn;

        public SelectiveSegmentOption(int value, string label, string group)
        {
            Value = value;
            _label = label ?? string.Empty;
            Group = group ?? string.Empty;
        }

        /// <summary>What it chooses: the index of the option (0 = «Todos los fondos», n = «Fondo n»), or the <see cref="SelectiveEditScope"/>.</summary>
        public int Value { get; }

        public string Group { get; }

        public string Label
        {
            get => _label;
            private set
            {
                if (SetProperty(ref _label, value ?? string.Empty)) OnPropertyChanged(nameof(AccessibleText));
            }
        }

        public bool IsOn
        {
            get => _isOn;
            private set
            {
                if (SetProperty(ref _isOn, value)) OnPropertyChanged(nameof(ItemStatus));
            }
        }

        /// <summary>The name for UI Automation: the group and the option («Fondos de la vista: Fondo 2»), unique in the editor.</summary>
        public string AccessibleText => Group + ": " + Label;

        /// <summary>«elegido» for the chosen option (what aria-pressed says in the draft).</summary>
        public string ItemStatus => _isOn ? "elegido" : string.Empty;

        internal void Set(string label, bool isOn)
        {
            Label = label;
            IsOn = isOn;
        }
    }

    /// <summary>A titled group of fields of the editor (the approved draft: «Estructura», «Tarima», «Larguero y holguras»).</summary>
    public sealed record SelectiveFieldGroup(string Title, IReadOnlyList<object> Fields);

    /// <summary>
    /// One row of the table «Fondos» of the «Rack» tab (two or more fondos; the approved draft): what goes by fondo, its fronts, the depth
    /// of its pallet and of its cabecera, and the separation to the next fondo (none for the last one), with its state. Its fields are
    /// refreshed in place.
    /// </summary>
    public sealed class SelectiveFondoRow : ObservableObject
    {
        private string _state = "Correcto";
        private bool _hasProblem;

        public SelectiveFondoRow(int fondo, DynamicFieldItem fronts, DynamicFieldItem depth, DynamicFieldItem cabecera, DynamicFieldItem separator)
        {
            Fondo = fondo;
            Fronts = fronts;
            Depth = depth;
            Cabecera = cabecera;
            Separator = separator;
        }

        /// <summary>The row is drawn, or it is not any more: only a drawn one listens to its fields, which outlive it (I-74 Lote 04).</summary>
        internal void Follow(bool drawn)
        {
            foreach (var field in Fields)
            {
                field.PropertyChanged -= OnFieldChanged;
                if (drawn) field.PropertyChanged += OnFieldChanged;
            }

            if (drawn) SayState(); // a field that goes on from the previous row brings its problem
        }

        public int Fondo { get; }

        public string Title => "Fondo " + (Fondo + 1).ToString(CultureInfo.InvariantCulture);

        public DynamicFieldItem Fronts { get; }

        public DynamicFieldItem Depth { get; }

        public DynamicFieldItem Cabecera { get; }

        /// <summary>The separation to the next fondo; null for the last one («Último»).</summary>
        public DynamicFieldItem Separator { get; }

        public bool IsLast => Separator == null;

        public bool HasSeparator => Separator != null;

        /// <summary>«Correcto», or the problem of the last value refused in the row.</summary>
        public string State { get => _state; private set => SetProperty(ref _state, value); }

        public bool HasProblem { get => _hasProblem; private set => SetProperty(ref _hasProblem, value); }

        internal IEnumerable<DynamicFieldItem> Fields => new[] { Fronts, Depth, Cabecera, Separator }.Where(f => f != null);

        internal void Refresh(SelectiveFondoRow next)
        {
            Fronts.Refresh(next.Fronts);
            Depth.Refresh(next.Depth);
            Cabecera.Refresh(next.Cabecera);
            Separator?.Refresh(next.Separator);
        }

        private void OnFieldChanged(object sender, System.ComponentModel.PropertyChangedEventArgs e)
        {
            if (e.PropertyName == nameof(DynamicFieldItem.Error)) SayState();
        }

        private void SayState()
        {
            var errors = Fields.Select(f => f.Error).Where(t => !string.IsNullOrWhiteSpace(t)).ToList();
            HasProblem = errors.Count > 0;
            State = errors.Count == 0 ? "Correcto" : (errors.Count == 1 ? "1 problema: " : errors.Count + " problemas: ") + string.Join(" ", errors);
        }
    }

    /// <summary>The height of one post under the matrix (the approved draft, «Altura por poste»): «P1 144 in», marked when a manual height governs it.</summary>
    public sealed record SelectivePostHeightChip(string Id, string Value, bool IsManual, string AccessibleText);

    /// <summary>The heights of the posts of one fondo of the view.</summary>
    public sealed record SelectivePostHeightBlock(string Title, bool HasTitle, string AccessibleText, IReadOnlyList<SelectivePostHeightChip> Chips);

    /// <summary>One column head of the matrix: «F1» …, with «½» for a front in tramos (decision 7) and the fondos that have it; refreshed in place.</summary>
    public sealed partial class SelectiveColumnHead : ObservableObject // I-76: partial (its frente template, SelectiveEditorViewModel.Systems.cs)
    {
        private string _title;
        private bool _isPartial;
        private string _accessibleText = string.Empty;

        public SelectiveColumnHead(int frontIndex)
        {
            FrontIndex = frontIndex;
            _title = "F" + (frontIndex + 1).ToString(CultureInfo.InvariantCulture);
        }

        public int FrontIndex { get; }

        public string Title { get => _title; private set => SetProperty(ref _title, value); }

        /// <summary>«Todos los fondos» and only some fondos have this front (decision 2: «un frente que solo existe en un fondo lo indica»).</summary>
        public bool IsPartial { get => _isPartial; private set => SetProperty(ref _isPartial, value); }

        public string AccessibleText { get => _accessibleText; private set => SetProperty(ref _accessibleText, value); }

        internal void Set(string title, bool isPartial, string accessible)
        {
            Title = title;
            IsPartial = isPartial;
            AccessibleText = accessible;
        }
    }

    /// <summary>One computed value of the rack (read only), with how it is computed (the approved draft).</summary>
    public sealed record SelectiveCalcItem(string Label, string Value, string Hint = "");

    /// <summary>One post of «Avanzado»: its own peralte (empty = the one of the rack), its height and its cabecera in each fondo; refreshed in place.</summary>
    public sealed partial class SelectivePostRow : ObservableObject // T4 cb: partial (its cabeceras, SelectiveEditorViewModel.Cabecera.cs)
    {
        private string _cabecera;
        private string _height;

        public SelectivePostRow(int postIndex, DynamicFieldItem field, string cabecera, string height = "",
            DynamicFieldItem frontRailing = null, DynamicFieldItem backRailing = null)
        {
            PostIndex = postIndex;
            Post = "P" + (postIndex + 1).ToString(CultureInfo.InvariantCulture);
            Field = field;
            FrontRailing = frontRailing;
            BackRailing = backRailing;
            _cabecera = cabecera ?? string.Empty;
            _height = height ?? string.Empty;
        }

        public int PostIndex { get; }

        public string Post { get; }

        public DynamicFieldItem Field { get; }

        /// <summary>I-75: how much the front post rises above the cabecera (the railing post of a mezzanine); empty = none.</summary>
        public DynamicFieldItem FrontRailing { get; }

        /// <summary>I-75: how much the back post rises above the cabecera; empty = none.</summary>
        public DynamicFieldItem BackRailing { get; }

        /// <summary>«Calculada» or «Personalizada», by fondo: the custom cabeceras are kept and edited in the classic editor.</summary>
        public string Cabecera { get => _cabecera; private set => SetProperty(ref _cabecera, value ?? string.Empty); }

        /// <summary>The height of the post, by fondo («144 in / 120 in»), as the drawing gives it (the column «Altura» of the draft).</summary>
        public string Height { get => _height; private set => SetProperty(ref _height, value ?? string.Empty); }

        internal void Refresh(SelectivePostRow next)
        {
            Field.Refresh(next.Field);
            if (next.FrontRailing != null) FrontRailing?.Refresh(next.FrontRailing);
            if (next.BackRailing != null) BackRailing?.Refresh(next.BackRailing);
            Cabecera = next._cabecera;
            Height = next._height;
        }
    }

    /// <summary>One tramo of «Medio frente» in the inspector of the front, while it is written (applied with «Aplicar tramos»).</summary>
    public sealed class SelectiveSegmentRow : ObservableObject
    {
        private string _lengthText;
        private bool _loaded;
        private string _restText = "(resto)";

        public SelectiveSegmentRow(int index, bool isRest, string lengthText, bool loaded)
        {
            Index = index;
            IsRest = isRest;
            _lengthText = lengthText ?? string.Empty;
            _loaded = loaded;
        }

        public int Index { get; }

        public string Title => "Tramo " + Number;

        /// <summary>The number of the tramo, for the column «Tramo» of the table.</summary>
        public string Number => (Index + 1).ToString(CultureInfo.InvariantCulture);

        /// <summary>The names for UI Automation, unique in every row (the approved draft): «Tramo 2: longitud», «Tramo 2 con largueros», «Quitar el tramo 2».</summary>
        public string LengthName => Title + ": longitud";

        public string LoadedName => Title + " con largueros";

        public string RemoveName => "Quitar el tramo " + Number;

        /// <summary>«Tramo 2 se calcula»: the mark of the calculated tramo (I-72 A-12).</summary>
        public string CalculatedName => Title + " se calcula";

        /// <summary>
        /// The calculated tramo: what is left of the front. I-72 A-12: the one the user marks («Se calcula»), one per front; the last one in
        /// every drawing before it.
        /// </summary>
        public bool IsRest { get; }

        public bool HasLength => !IsRest;

        public string LengthText { get => _lengthText; set => SetProperty(ref _lengthText, value ?? string.Empty); }

        /// <summary>«(resto) ≈ n in» of the calculated tramo: the width of the front less the tramos written and the intermediate posts.</summary>
        public string RestText { get => _restText; internal set => SetProperty(ref _restText, value ?? "(resto)"); }

        /// <summary>«con largueros».</summary>
        public bool Loaded { get => _loaded; set => SetProperty(ref _loaded, value); }
    }

    /// <summary>
    /// The editor of ONE Selectivo rack in the RackCad window (I-64 A-14, line D, Selectivo E1-B): the draft the Owner approved, with the
    /// tabs Rack, Matriz (the first one) and Avanzado and no preview (decision 11), over the same recomposition as the classic editor
    /// (<see cref="SelectiveDraftEditor"/>). It follows the editor of Dinámico without changing it: the same fields, the same one way to
    /// confirm (a field goes to the draft when it is left or with Enter; leaving it without changing its text changes nothing), the same
    /// state (Limpio / Modificado / Escribiendo, where «Modificado» is a difference of the JSON of the design with what was last read or
    /// written, never a gesture), the same «Descartar» and «Cerrar el editor».
    ///
    /// <para>
    /// The scope has two axes. The fondos (decision 2): «Todos los fondos», where it starts, or «Fondo n»; what is read over the scope says
    /// «Varía» when the fondos differ, and a front that only some fondos have is said. The cells: the selection of the matrix, which this
    /// view-model keeps; the draft receives positions (<see cref="SelectiveMatrixPosition"/>) and explicit fronts.
    /// </para>
    /// <para>
    /// A write that the draft refuses writes nothing and its reason goes to its field; a write that cannot be recomposed goes back to the
    /// last valid recomposition (<see cref="SelectiveDraftEditor.RestoreLastValid"/>, I-09 of Dinámico), with the selection as it was. A
    /// holgura governed by a project variable or a formula shows its effective value read only, with the reason and the name of the
    /// variable, and nothing here offers «=Variable» (decision 12: the work of <c>LinkedPropertyEditor</c> stays, out of this view).
    /// Nothing here writes the drawing: «Actualizar» hands the editor to the host, and while AutoCAD writes nothing can be edited.
    /// </para>
    /// </summary>
    public sealed partial class SelectiveEditorViewModel : ObservableObject
    {
        private const string Varies = "Varía";
        private const string WaitingWriteText = "AutoCAD está escribiendo el rack: espera a que termine o pulsa «Dejar de esperar».";

        // S-28 (M-11 of the review of the entrega 1): once the command took the write, «Dejar de esperar» is no longer offered (I-02 of the
        // fifth review of Dinámico), and its answer will come.
        private const string TakenWriteText = "AutoCAD ya tomó la escritura del rack: espera a que termine, o termina o cancela la orden en AutoCAD; la ventana recibirá su respuesta.";

        // S-21 (M-04): tramos written in the inspector and not applied are a change that «Actualizar» does not write.
        private const string PendingSegmentsText = "Aplica los tramos con «Aplicar tramos» o descártalos antes de escribir.";

        // S-20 (I-01), the label of the approved draft when the fronts of the selection differ.
        private const string FloorBeamText = "Larguero a piso en N1";
        private const string FloorBeamVariesText = "Larguero a piso en N1 (varía; marcar lo pone en todos)";

        // S-23 (M-07), the hints of the approved draft for N1 on the floor.
        private const string NoBeamText = "Sin larguero (piso)";
        private const string NotInN1Text = "No en N1";

        // S-27 (M-10): the first entry of the list of dimension styles, as in the classic editor (no named style).
        private const string AutomaticStyle = DrawingDimensionStyles.Automatic;

        // The names of the groups of segmented buttons, for UI Automation.
        private const string ScopeGroup = "Alcance de la edición";
        private const string FondoViewGroup = "Fondos de la vista";

        // The groups of «Lo esencial» of the approved draft, by the keys of their fields.
        private static readonly (string Title, string[] Keys)[] EssentialLayout =
        {
            ("Estructura", new[] { "headerConstruction", "post", "fronts", "rLevels", "fondos", "rCount" }),
            ("Tarima", new[] { "rWidth", "rHeight", "depth", "cabecera" }),
            ("Larguero y holguras", new[] { "rBeam", "rPeralte", "tolerance", "clearance" }),
            ("Peralte de poste", new[] { "peralte" }), // T5 pp: the peralte of every post, seen without unfolding «Poste y anotaciones»; not «Poste» (the list of the expander has that name)
        };

        // The group of a field of the catalogue that has no place in the layout (I-74 Lote 03).
        private const string OtherEssentials = "Otras medidas";

        /// <summary>
        /// A field of the window that edits a property of the catalogue (I-74 Lote 02, Proposal V3 §2): its key, unit, hint and order in
        /// the window, by <see cref="PropertyId"/>: those its row declares. The title is the one of <see cref="SelectiveLinkedPropertyLabels"/>.
        /// </summary>
        internal sealed record LinkableField(PropertyId Property, string Key, string Unit, string Hint, int Order)
        {
            internal string Title => SelectiveLinkedPropertyLabels.Title(Property);
        }

        /// <summary>
        /// The linkable fields of the window, in its order (I-74 Lote 02, Proposal V3 §2): «Holgura horizontal», «Holgura vertical» and
        /// «Peralte del poste», with the keys and the hints they had (the hint of the peralte is built with the posts that have their own).
        /// </summary>
        internal static readonly IReadOnlyList<LinkableField> LinkableFields = SelectiveLinkedPropertyLabels.Fields
            .Select(field => new LinkableField(field.Property, field.Key, field.Unit, field.Hint, field.Order)).ToList();

        // The options of a linkable property in a read of the door (I-74 Lote 02, Proposal V3 §4.1); null when the read does not carry them.
        private static LinkedPropertyOptionsResult OptionsOf(SelectiveDesignRead read, PropertyId property)
            => read?.LinkedOptions != null && read.LinkedOptions.TryGetValue(property, out var options) ? options : null;

        private static readonly SelectivePalletDesignStore Store = new SelectivePalletDesignStore();
        private static readonly PropertyId PeralteProperty = ProjectPropertyIds.SelectivePostPeralte;
        private static readonly SelectiveDraftEdit Done = new SelectiveDraftEdit(1, 0, null);

        private static readonly IReadOnlyList<(DimensionDetail Detail, string Label)> DimensionDetails = new[]
        {
            (DimensionDetail.None, "Ninguna"),
            (DimensionDetail.Minimal, "Mínimo"),
            (DimensionDetail.Standard, "Estándar"),
            (DimensionDetail.Detailed, "Detallado"),
        };

        private readonly SelectiveDraftEditor _editor;
        private readonly Action<SelectiveEditorViewModel> _update;
        // I-74 (Proposal V5 §6.3): the confirmation in force, the read of the opening and then the confirmed read of each write: «Descartar»
        // loads it (design, name, states and names of variables). Null for a rack that is not in the drawing, or was placed with no
        // confirmation: «Descartar» goes back to the baseline of the draft then.
        private SelectiveDesignRead _confirmation;

        // I-74 (Proposal V5 §6.2): the final states of the linked properties of the baseline, part of «Modificado» with the design and the name.
        private IReadOnlyDictionary<PropertyId, LinkedPropertyEditState> _baselineStates = new Dictionary<PropertyId, LinkedPropertyEditState>();

        // I-74 (Proposal V5 §6.3): AutoCAD wrote or placed the rack and the write could not be confirmed: «Modificado» until «Descartar» or a
        // confirmed write.
        private bool _unconfirmed;

        // I-74 (Proposal V5 §4; Lote 02, Proposal V3 §4.1): the linkable fields of a rack of the drawing, by property, one for each property
        // whose options the read carried; none when the read carried none (the variables could not be read: the fields are literal). Fixed
        // for the life of the editor (the rule of I-73): a field does not change of type.
        private readonly IReadOnlyDictionary<PropertyId, SelectiveLinkedFieldItem> _linkedItems;

        // «Peralte del poste» among them; null when it is not linkable.
        private readonly SelectiveLinkedFieldItem _peralteItem;
        private readonly List<SelectiveMatrixPosition> _selection = new List<SelectiveMatrixPosition>();
        private SelectiveMatrixPosition _primary;
        private SelectiveMatrixPosition _anchor;

        private readonly IReadOnlyList<string> _drawingStyles;
        private readonly string _loadedStyle;

        private int _selectedTab = 1;
        private bool _dirty;
        private bool _designDirty;
        private bool _writing;
        private bool _writeTaken;
        private bool _confirmingClose;
        private bool _showDetail;
        private string _loadError;
        private string _baselineJson;
        private string _baselineName = string.Empty;
        private string _message = string.Empty;
        private bool _messageIsError;

        // What each type of cabecera had while the rack is open: going back to a type takes its post and its peralte again (decisions §35).
        private readonly RackHeaderTypeMemory _headerTypes = new RackHeaderTypeMemory();

        private IReadOnlyList<object> _essentials = Array.Empty<object>();
        private IReadOnlyList<SelectiveFieldGroup> _essentialGroups = Array.Empty<SelectiveFieldGroup>();
        private IReadOnlyList<SelectiveFondoRow> _fondoRows = Array.Empty<SelectiveFondoRow>();
        private IReadOnlyList<object> _annotationFields = Array.Empty<object>();
        private IReadOnlyList<object> _cellFields = Array.Empty<object>();
        private IReadOnlyList<object> _palletFields = Array.Empty<object>();
        private IReadOnlyList<object> _beamFields = Array.Empty<object>();
        private IReadOnlyList<object> _manualFields = Array.Empty<object>();
        private IReadOnlyList<DynamicFieldItem> _frontFields = Array.Empty<DynamicFieldItem>();
        private IReadOnlyList<DynamicFieldItem> _segmentLinkFields = Array.Empty<DynamicFieldItem>();
        private IReadOnlyList<SelectivePostRow> _postRows = Array.Empty<SelectivePostRow>();
        private IReadOnlyList<SelectiveCalcItem> _calculated;
        private SelectiveRackSystem _calculatedFor;
        private SelectiveAutomaticValues _automatic = new SelectiveAutomaticValues(Array.Empty<double>(), Array.Empty<double>());
        private IReadOnlyList<SelectivePostHeightBlock> _postHeights = Array.Empty<SelectivePostHeightBlock>();
        private IReadOnlyList<string> _halfFronts = Array.Empty<string>();
        private IReadOnlyList<SelectiveColumnHead> _columns = Array.Empty<SelectiveColumnHead>();
        private IReadOnlyList<SelectiveMatrixRow> _rows = Array.Empty<SelectiveMatrixRow>();
        private IReadOnlyList<string> _fondoOptions = Array.Empty<string>();
        private IReadOnlyList<SelectiveSegmentOption> _fondoViews = Array.Empty<SelectiveSegmentOption>();
        private readonly IReadOnlyList<SelectiveSegmentOption> _scopes = new[]
        {
            new SelectiveSegmentOption((int)SelectiveEditScope.Cell, "Celda", ScopeGroup),
            new SelectiveSegmentOption((int)SelectiveEditScope.Front, "Frente", ScopeGroup),
            new SelectiveSegmentOption((int)SelectiveEditScope.Level, "Nivel", ScopeGroup),
            new SelectiveSegmentOption((int)SelectiveEditScope.All, "Todo", ScopeGroup),
        };

        // The scope of the inspector (the approved draft): how the selection was made, and what its buttons choose.
        private SelectiveEditScope _scope = SelectiveEditScope.Cell;

        // What every cell held when the draft was last read from the drawing or written to it, for the mark «Modificada en el borrador».
        private Dictionary<(int Fondo, int Front, int Level), string> _baselineCells = new Dictionary<(int, int, int), string>();

        // «Medio frente»: the tramos being written in the inspector, for one front in one scope, until «Aplicar tramos».
        private List<SelectiveSegmentRow> _segmentRows = new List<SelectiveSegmentRow>();
        private (int Front, int? Scope)? _segmentKey;
        private string _segmentError = string.Empty;

        // S-21 (M-04): whether the rows of the inspector differ from the tramos the draft holds for their front, as last measured (before the
        // change in progress), and what to say when a change of front or of fondos dropped them.
        private bool _segmentsPending;
        private string _droppedSegments;

        /// <param name="editor">The draft of the rack, as it was read (its design is the baseline of «Modificado» and of «Descartar»).</param>
        /// <param name="rackId">The identity of the rack in the drawing.</param>
        /// <param name="update">What «Actualizar» does with this editor (the host writes the drawing); null when it is not offered.</param>
        /// <param name="opened">
        /// The read the rack was opened with (I-74, Proposal V5 §§4, 6.3): the first confirmation, which «Descartar» loads again (design,
        /// name, states of the linked properties and names of their variables), and the options of each linkable property («Holgura
        /// horizontal», «Holgura vertical», «Peralte del poste»; Lote 02, Proposal V3 §4.1), which make its field linkable; null for a
        /// rack that is not in the drawing.
        /// </param>
        /// <param name="dimensionStyles">The dimension styles of the drawing, for the list of «Estilo de cota» (S-27); null = none read.</param>
        /// <param name="linked">For a rack that is not in the drawing (I-74 Lote 03): a read that only gives the options; it confirms nothing.</param>
        public SelectiveEditorViewModel(
            SelectiveDraftEditor editor,
            string rackId,
            Action<SelectiveEditorViewModel> update = null,
            SelectiveDesignRead opened = null,
            IReadOnlyList<string> dimensionStyles = null,
            SelectiveDesignRead linked = null)
        {
            _editor = editor ?? throw new ArgumentNullException(nameof(editor));
            RackId = rackId;
            _update = update;
            _confirmation = opened != null && opened.Opens ? opened : null;
            _drawingStyles = (dimensionStyles ?? Array.Empty<string>())
                .Where(name => !string.IsNullOrWhiteSpace(name))
                .Select(name => name.Trim())
                .Distinct(StringComparer.Ordinal)
                .ToList();
            _loadedStyle = NamedStyle(editor.DimensionStyle);

            // A rack that the draft could not recompose when it was opened has no valid design to compare, to roll back to or to write:
            // it is shown read only, with the reason (S-08).
            if (editor.Design == null) _loadError = string.IsNullOrWhiteSpace(editor.LastError) ? "sin detalle." : editor.LastError;

            // I-74 (Proposal V5 §4; Lote 02, Proposal V3 §4.1): the session of each linkable field lives here, with the admission of the
            // draft for its property, when the read carried its options.
            var items = new Dictionary<PropertyId, SelectiveLinkedFieldItem>();
            foreach (var field in LinkedFields)
            {
                var options = OptionsOf(opened ?? linked, field.Property);
                if (options?.IsUsable != true) continue;
                var property = field.Property;
                items[property] = new SelectiveLinkedFieldItem(property, field.Key, field.Unit, LinkedState(property), options,
                    (candidate, effective) => _editor.AdmitLinked(property, candidate, effective),
                    (state, effective) => WriteLinked(property, state, effective), LinkedChanged,
                    LinkLabelOf(property, field.ShortLabel), UnknownTextOf(property), optionLabel: OptionLabelOf(property));
            }

            _linkedItems = items;
            TakeElementOptions(opened ?? linked);
            _peralteItem = items.TryGetValue(PeralteProperty, out var peralteItem) ? peralteItem : null;

            _selection.Add(new SelectiveMatrixPosition(0, 0));
            TakeBaseline();
            Rebuild();
            if (_loadError != null) Say(LoadFailedText, error: true);
            else if (!string.IsNullOrWhiteSpace(editor.LoadNotice)) Say(editor.LoadNotice, error: false);
        }

        /// <summary>«Cerrar el editor» was confirmed (or the draft had nothing to lose): the host forgets this editor.</summary>
        public event Action<SelectiveEditorViewModel> CloseRequested;

        // ------------------------------------------------------------------ what the editor shows

        public SelectiveDraftEditor Draft => _editor;

        public string RackId { get; }

        public string Name
        {
            get => _editor.Name ?? string.Empty;
            set
            {
                var next = value ?? string.Empty;
                if (string.Equals(_editor.Name ?? string.Empty, next, StringComparison.Ordinal)) return;
                if (!CanEdit)
                {
                    OnPropertyChanged(nameof(Name));
                    return;
                }

                _editor.Name = next;
                OnPropertyChanged(nameof(Name));
                UpdateDirty();
            }
        }

        /// <summary>0 = Rack, 1 = Matriz (the first tab, as the Owner decided for Dinámico), 2 = Extremos y seguridad, 3 = Avanzado.</summary>
        public int SelectedTab
        {
            get => _selectedTab;
            set
            {
                // «Calculado» reads the BOM: the view is told to read it again only while it is shown (the Rack tab), and when it is shown.
                if (!SetProperty(ref _selectedTab, value)) return;
                if (value == 0) OnPropertyChanged(nameof(Calculated));
                _itemsTab?.Show(value == ItemsTabIndex); // I-77: the quantities are those of the draft when it is looked at
                if (value == SafetyTabIndex) OnSafetyTabShown(); // E2 seguridad: the same rule for what that tab reads from the BOM
            }
        }

        public bool IsDirty => _dirty;

        /// <summary>AutoCAD is writing this draft: nothing can be edited until it answers or the window stops waiting.</summary>
        public bool IsWriting => _writing;

        /// <summary>The rack could not be recomposed when it was opened: it is read only here (S-08).</summary>
        public bool IsLoadFailed => _loadError != null;

        public bool CanEdit => !_writing && _loadError == null;

        public bool IsNameReadOnly => !CanEdit;

        public bool CanDiscard => _dirty && CanEdit;

        /// <summary>«Cerrar el editor» is offered while AutoCAD does not write this draft.</summary>
        public bool CanClose => !_writing;

        public string StatusText => _writing ? "Escribiendo" : _dirty ? "Modificado" : "Limpio";

        public string Message => _message;

        public bool MessageIsError => _messageIsError;

        // E2 P3: a new Selectivo of the window is written with «Insertar en el dibujo…», never with «Actualizar».
        public bool CanUpdate => _update != null && !_isNewRack && _loadError == null && _dirty && !_writing && !LinkedPending && !_segmentsPending && !PropertiesBlockUpdate && !ItemsBlockWrite
                                 && _editor.Design != null && string.IsNullOrEmpty(_editor.LastError) && _editor.OutputBlockReason == null;

        public string UpdateBlockedText
        {
            get
            {
                if (_isNewRack) return NewRackUpdateText;
                if (_update == null) return "Aquí no se puede escribir el dibujo.";
                if (_loadError != null) return LoadFailedText;
                if (_writing) return WritingText;
                if (LinkedPending) return LinkedPendingText; // I-74: the text of a linkable field is not confirmed (Proposal V5 §4; Lote 02, V3 §4.1)
                if (_segmentsPending) return PendingSegmentsText;
                if (!_dirty) return "Sin cambios que escribir.";
                if (!string.IsNullOrEmpty(_editor.LastError)) return _editor.LastError;
                if (_editor.OutputBlockReason != null) return _editor.OutputBlockReason;
                if (ItemsBlockWrite) return ItemsTab.BlockedText; // I-77
                if (PropertiesBlockUpdate) return PropertiesTab.BlockedText; // T4 va (VA-07)
                return string.Empty;
            }
        }

        private string LoadFailedText =>
            "No se pudo recomponer el rack al abrirlo: " + _loadError + " Aquí queda de solo lectura; edítalo con RACKEDITAR (el editor clásico).";

        /// <summary>What the editor says while AutoCAD writes it: «Dejar de esperar» only while the command has not taken the write (S-28).</summary>
        public string WritingText => _writeTaken ? TakenWriteText : WaitingWriteText;

        /// <summary>«Cerrar el editor» of a draft with changes asks first, inline: discard them and close, or cancel.</summary>
        public bool IsConfirmingClose => _confirmingClose;

        /// <summary>
        /// «Lo esencial» of the rack, as the approved draft has it: the fronts, levels, fondos and pallets per level, the pallet (width,
        /// height, depth; and the depth of the cabecera with one fondo), the larguero and its peralte, the holguras, and (T5 pp) the peralte
        /// of the post. Every field writes the WHOLE rack, in every fondo, whatever the fondos of the view of «Matriz» are: the same write as
        /// «Todo» of the matrix with «Todos los fondos». In the order of <see cref="EssentialGroups"/>.
        /// </summary>
        public IReadOnlyList<object> Essentials => _essentials;

        /// <summary>«Lo esencial» in the groups of the approved draft: «Estructura», «Tarima» and «Larguero y holguras» (the same field items);
        /// T5 pp adds «Peralte de poste».</summary>
        public IReadOnlyList<SelectiveFieldGroup> EssentialGroups => _essentialGroups;

        /// <summary>The line under «Lo esencial» (the approved draft).</summary>
        public string EssentialsHelp => "Escribe en todo el rack" + (HasFondos ? ", en todos los fondos" : string.Empty)
                                        + ". Para un frente, un nivel o una celda, usa «Matriz».";

        /// <summary>The table «Fondos» (two or more fondos): what goes by fondo, each row written in its fondo only.</summary>
        public IReadOnlyList<SelectiveFondoRow> FondoRows => _fondoRows;

        /// <summary>The separation of each gap between consecutive fondos (none with one fondo): the column «Separación al siguiente» of <see cref="FondoRows"/>.</summary>
        public IReadOnlyList<DynamicFieldItem> SeparatorFields => _fondoRows.Where(r => r.Separator != null).Select(r => r.Separator).ToList();

        /// <summary>«Poste y anotaciones»: the post, the annotation scale and the dimensions (the approved draft; T5 pp: the peralte of the
        /// post is in «Lo esencial» › «Peralte de poste»).</summary>
        public IReadOnlyList<object> AnnotationFields => _annotationFields;

        /// <summary>The summary of the folded «Poste y anotaciones» (the approved draft): «Poste 3 in · cotas: Estándar · con tarimas».</summary>
        public string AnnotationSummary => "Poste " + Num(_editor.PostPeralte) + " in · cotas: "
                                           + (DimensionDetails.FirstOrDefault(d => d.Detail == _editor.Dimensions).Label ?? _editor.Dimensions.ToString())
                                           + (_editor.DrawPallets ? " · con tarimas" : " · sin tarimas");

        /// <summary>
        /// «Calculado» (the approved draft): the larguero length, the height of the cabecera, the separation N2 → N3, the depth of the
        /// cabecera, and the counts of cabeceras, largueros, pallet positions and separators. The counts of pieces are read from the BOM
        /// (<see cref="SelectiveDraftEditor.BomCounts"/>, on a copy: reading them changes nothing of the draft); they are computed when the list
        /// is read, once per recomposition, and the view is told to read it only while the Rack tab is shown.
        /// </summary>
        public IReadOnlyList<SelectiveCalcItem> Calculated
        {
            get
            {
                if (_calculated == null || !ReferenceEquals(_calculatedFor, _editor.System))
                {
                    _calculated = BuildCalculated();
                    _calculatedFor = _editor.System;
                    CalculatedBuilds++;
                }

                return _calculated;
            }
        }

        /// <summary>Test seam (M-03 of the review of the polish): how many times «Calculado» was counted (each one reads the BOM).</summary>
        internal int CalculatedBuilds { get; private set; }

        public IReadOnlyList<SelectiveColumnHead> Columns => _columns;

        public IReadOnlyList<SelectiveMatrixRow> Rows => _rows;

        /// <summary>«Altura por poste» under the matrix (the approved draft): the posts of each fondo of the view with their height.</summary>
        public IReadOnlyList<SelectivePostHeightBlock> PostHeights => _postHeights;

        /// <summary>The inspector: the pallet, the larguero and the manual values of the selected cells (in the order of the three groups below).</summary>
        public IReadOnlyList<object> CellFields => _cellFields;

        /// <summary>The group «Tarima» of the inspector: width, height and pallets per level.</summary>
        public IReadOnlyList<object> PalletFields => _palletFields;

        /// <summary>The group «Larguero» of the inspector: the larguero and its peralte.</summary>
        public IReadOnlyList<object> BeamFields => _beamFields;

        /// <summary>The group «Manual» of the inspector: the manual length of the larguero and the manual clear.</summary>
        public IReadOnlyList<object> ManualFields => _manualFields;

        /// <summary>The summary of «Larguero» (the approved draft): «Peralte 4 in», «Peralte varía» or «Sin larguero (piso)».</summary>
        public string BeamSummary
        {
            get
            {
                if (_selection.Count > 0 && _selection.All(p => HasNoLarguero(p.FrontIndex, p.LevelIndex))) return NoBeamText;
                var peralte = _editor.ReadCells(_selection, c => c.BeamPeralte);
                return peralte.Varies ? "Peralte varía" : peralte.HasValue ? "Peralte " + Num(peralte.Value) + " in" : string.Empty;
            }
        }

        /// <summary>The summary of «Manual» (the approved draft): «Automático» or «n celdas con valor manual».</summary>
        public string ManualSummary
        {
            get
            {
                var manual = _editor.ScopeFondos
                    .SelectMany(k => _selection.Select(p => _editor.Cell(k, p.FrontIndex, p.LevelIndex)))
                    .Count(c => c != null && (c.BeamLength.HasValue || c.Clear.HasValue));
                return manual == 0 ? "Automático" : Count(manual, "celda con valor manual", "celdas con valor manual");
            }
        }

        /// <summary>The inspector: the levels, the floor larguero and the manual height of the fronts of the selection.</summary>
        public IReadOnlyList<DynamicFieldItem> FrontFields => _frontFields;

        /// <summary>The title of the section of the fronts (the approved draft): «Frente 2», «Frentes 1, 2», with the fondos when there are several.</summary>
        public string FrontTitle
        {
            get
            {
                var fronts = SelectedFronts.Select(f => f + 1).ToList();
                var fondos = _editor.ScopeFondos.Where(k => SelectedFronts.Any(f => f < _editor.FrontCount(k))).ToList();
                return ListText(fronts, "Frente", "Frentes")
                       + (HasFondos ? " · " + (fondos.Count == 1 ? "fondo " + (fondos[0] + 1) : "fondos " + JoinAnd(fondos.Select(k => k + 1))) : string.Empty);
            }
        }

        /// <summary>The summary of the section of the fronts (the approved draft): «3 niveles · larguero a piso · medio frente».</summary>
        public string FrontSummary
        {
            get
            {
                var levels = _editor.ReadFronts(SelectedFronts, f => f.LevelCount);
                var floor = _editor.ReadFronts(SelectedFronts, f => f.FloorBeam);
                var split = SegmentFront is int front && _editor.ScopeFondos.Select(k => _editor.Front(k, front)).Any(f => f?.IsSplit == true);
                return (levels.Varies ? "niveles: varía" : levels.HasValue ? Count(levels.Value, "nivel", "niveles") : string.Empty)
                       + (floor.HasValue && floor.Value ? " · larguero a piso" : string.Empty)
                       + (split ? " · medio frente" : string.Empty);
            }
        }

        /// <summary>«Avanzado»: the own peralte of each post, its height and its cabecera.</summary>
        public IReadOnlyList<SelectivePostRow> PostRows => _postRows;

        /// <summary>The head of the column of the heights of «Postes y cabeceras» (the approved draft).</summary>
        public string PostHeightHeader => HasFondos ? "Altura (por fondo)" : "Altura";

        /// <summary>The summary of «Postes y cabeceras» (the approved draft): «3 postes · 1 peralte propio · 0 cabeceras personalizadas».</summary>
        public string PostsSummary
        {
            get
            {
                var (cabeceras, peraltes) = Kept();
                var templates = _editor.CabeceraTemplates.Sum(t => _editor.PostsOfTemplate(t.Id).Count); // I-76
                return Count(_editor.PostCount, "poste", "postes") + " · " + Count(peraltes, "peralte propio", "peraltes propios") + " · "
                       + Count(cabeceras, "cabecera personalizada", "cabeceras personalizadas")
                       + (templates > 0 ? " · " + templates.ToString(CultureInfo.InvariantCulture) + " con plantilla" : string.Empty);
            }
        }

        /// <summary>«Avanzado»: the fronts in tramos.</summary>
        public IReadOnlyList<string> HalfFronts => _halfFronts;

        public string HalfFrontsText => _halfFronts.Count == 0 ? "Ningún frente está partido." : "Frentes partidos: " + string.Join(" · ", _halfFronts) + ".";

        /// <summary>«Ver detalle en celdas» (decision 1): each cell adds its pallets per level and its peralte.</summary>
        public bool ShowDetail
        {
            get => _showDetail;
            set
            {
                if (_showDetail == value) return;
                _showDetail = value;
                OnPropertyChanged(nameof(ShowDetail));
                RebuildSelection();
            }
        }

        // ------------------------------------------------------------------ the scope of the fondos (decision 2)

        /// <summary>The rack has more than one fondo: the matrix offers «Todos los fondos / Fondo 1 / Fondo n».</summary>
        public bool HasFondos => _editor.FondoCount > 1;

        public IReadOnlyList<string> FondoOptions => _fondoOptions;

        /// <summary>The segmented buttons over the matrix (the approved draft): «Todos los fondos · Fondo 1 · Fondo n», the chosen one marked.</summary>
        public IReadOnlyList<SelectiveSegmentOption> FondoViews => _fondoViews;

        /// <summary>0 = «Todos los fondos» (where the window starts), n = «Fondo n». It changes what is shown and written, not the draft.</summary>
        public int FondoScopeIndex
        {
            get => _editor.FondoScope is int fondo ? fondo + 1 : 0;
            set
            {
                // A list that is being replaced loses its selection (-1): that is not a choice of the user.
                if (value < 0) return;
                var scope = value == 0 ? (int?)null : value - 1;
                if (scope == _editor.FondoScope) return;
                _editor.SetFondoScope(scope);
                Rebuild();
                OnPropertyChanged(nameof(FondoScopeIndex));
                OnPropertyChanged(nameof(FondoScopeText));
                SayDropped();
            }
        }

        /// <summary>Where the matrix and the inspector write (decision 2: «lo que ves es donde escribes»).</summary>
        public string FondoScopeText
        {
            get
            {
                if (!HasFondos) return string.Empty;
                return _editor.FondoScope is int fondo
                    ? "Lo que ves es donde escribes: solo en el fondo " + (fondo + 1).ToString(CultureInfo.InvariantCulture) + "."
                    : "Lo que ves es donde escribes: cada celda escribe en el mismo frente y nivel de todos los fondos que lo tienen.";
            }
        }

        // ------------------------------------------------------------------ the inspector

        public IReadOnlyList<SelectiveMatrixPosition> SelectedPositions => _selection.ToList();

        public IReadOnlyList<int> SelectedFronts => _selection.Select(p => p.FrontIndex).Distinct().OrderBy(f => f).ToList();

        public IReadOnlyList<int> SelectedLevels => _selection.Select(p => p.LevelIndex).Distinct().OrderBy(l => l).ToList();

        public SelectiveMatrixPosition PrimaryPosition => _primary;

        /// <summary>The scope of the inspector: how the selection was made (a click, «F…», «N…», «Todo») or chosen with its buttons.</summary>
        public SelectiveEditScope Scope => _scope;

        /// <summary>The buttons «Celda · Frente · Nivel · Todo» of the inspector (the approved draft); «Celdas (n)» for several cells.</summary>
        public IReadOnlyList<SelectiveSegmentOption> ScopeOptions => _scopes;

        /// <summary>The title of the inspector (the approved draft): «Frente 1 · Nivel 1», «n celdas», «Frentes 1, 2», «Niveles 2, 3», «Todo el rack», «Todo el fondo 2».</summary>
        public string InspectorTitle
        {
            get
            {
                switch (_scope)
                {
                    case SelectiveEditScope.All:
                        return HasFondos && _editor.FondoScope is int fondo ? "Todo el fondo " + (fondo + 1).ToString(CultureInfo.InvariantCulture) : "Todo el rack";
                    case SelectiveEditScope.Front:
                        return ListText(SelectedFronts.Select(f => f + 1).ToList(), "Frente", "Frentes");
                    case SelectiveEditScope.Level:
                        return ListText(SelectedLevels.Select(l => l + 1).ToList(), "Nivel", "Niveles");
                    default:
                        return _selection.Count == 1
                            ? "Frente " + (_selection[0].FrontIndex + 1).ToString(CultureInfo.InvariantCulture) + " · Nivel " + (_selection[0].LevelIndex + 1).ToString(CultureInfo.InvariantCulture)
                            : Count(_selection.Count, "celda", "celdas");
                }
            }
        }

        /// <summary>
        /// «Destino: …» of the inspector (the approved draft): how many cells a write of the inspector reaches (each selected position in
        /// every fondo of the view that has it), in which fondos, and in which fronts.
        /// </summary>
        public string TargetText
        {
            get
            {
                var targets = _editor.ScopeFondos.SelectMany(k => _selection.Where(p => p.LevelIndex < _editor.LevelCount(k, p.FrontIndex)).Select(p => k)).ToList();
                var fondos = targets.Distinct().OrderBy(k => k).ToList();
                return "Destino: " + Count(targets.Count, "celda", "celdas")
                       + (HasFondos && fondos.Count > 0 ? " en " + FondoList(fondos) : string.Empty)
                       + " · " + ListText(SelectedFronts.Select(f => f + 1).ToList(), "frente", "frentes") + ".";
            }
        }

        /// <summary>
        /// A button of the scope of the inspector: «Celda» keeps the main cell, «Frente» takes every cell of the fronts of the selection,
        /// «Nivel» the levels of the selection in every front that has them, «Todo» every cell of the fondos of the view.
        /// </summary>
        public void SetScope(SelectiveEditScope scope)
        {
            switch (scope)
            {
                case SelectiveEditScope.Cell:
                {
                    var primary = _primary;
                    _selection.Clear();
                    Add(primary.FrontIndex, primary.LevelIndex);
                    _primary = _anchor = primary;
                    break;
                }

                case SelectiveEditScope.Front:
                {
                    var fronts = SelectedFronts;
                    _selection.Clear();
                    foreach (var f in fronts)
                        for (var l = 0; l < _editor.ScopeLevelCount(f); l++) Add(f, l);
                    break;
                }

                case SelectiveEditScope.Level:
                {
                    var levels = SelectedLevels;
                    _selection.Clear();
                    for (var f = 0; f < _editor.ScopeFrontCount; f++)
                        foreach (var l in levels) Add(f, l);
                    break;
                }

                default:
                    _selection.Clear();
                    foreach (var p in _editor.ScopePositions()) Add(p.FrontIndex, p.LevelIndex);
                    break;
            }

            _scope = scope;
            RebuildSelection();
            SayDropped();
        }

        /// <summary>What the selection does not have in every fondo of the scope, and what N1 on the floor means; empty otherwise.</summary>
        public string InspectorNote
        {
            get
            {
                var notes = new List<string>();
                var partial = SelectedFronts
                    .Select(f => (Front: f, In: _editor.ScopeFondos.Where(k => f < _editor.FrontCount(k)).ToList()))
                    .Where(x => x.In.Count < _editor.ScopeFondos.Count)
                    .ToList();
                foreach (var (front, fondos) in partial)
                {
                    notes.Add("F" + (front + 1) + " solo existe en " + FondoList(fondos) + ": se escribe solo donde existe.");
                }

                if (partial.Count == 0 && _editor.ReadCells(_selection, c => 0).Missing > 0)
                    notes.Add("Parte de la selección no existe en todos los fondos de la vista: se escribe solo donde existe.");

                if (_selection.Any(p => IsOnFloor(p.FrontIndex, p.LevelIndex)))
                    notes.Add("N1 es la tarima en el piso: no lleva larguero, salvo con «Larguero a piso» (en el frente).");

                return string.Join(" ", notes);
            }
        }

        /// <summary>
        /// «Larguero a piso» of the fronts of the selection: true when all have it, false when none, null when they differ. Writing it puts
        /// it in, or takes it out of, those fronts in the fondos of the scope. When the fronts differ («varía»), a click puts it in every
        /// one of them, as the approved draft says («marcar lo pone en todos»), never takes it out: WPF turns an indeterminate box into
        /// false, and that false means «all» here (S-20, I-01 of the review of the entrega 1).
        /// </summary>
        public bool? SelectionFloorBeam
        {
            get
            {
                var value = _editor.ReadFronts(SelectedFronts, f => f.FloorBeam);
                return value.Count == 0 ? false : value.Varies ? (bool?)null : value.Value;
            }
            set
            {
                var shown = SelectionFloorBeam;
                var next = shown.HasValue ? value : value.HasValue ? true : (bool?)null;
                if (!next.HasValue || next == shown)
                {
                    RaiseFloorBeam();
                    return;
                }

                var fronts = SelectedFronts;
                var error = Apply(() => _editor.SetFloorBeam(fronts, next.Value));
                if (error != null) Say(error, error: true);
                RaiseFloorBeam();
            }
        }

        /// <summary>The label of the box: it says «varía» when the fronts of the selection differ, with what a click does (the approved draft).</summary>
        public string SelectionFloorBeamLabel => SelectionFloorBeam.HasValue ? FloorBeamText : FloorBeamVariesText;

        private void RaiseFloorBeam()
        {
            OnPropertyChanged(nameof(SelectionFloorBeam));
            OnPropertyChanged(nameof(SelectionFloorBeamLabel));
            OnPropertyChanged(nameof(FloorBeamLink));
            OnPropertyChanged(nameof(FloorBeamEditable));
        }

        // ------------------------------------------------------------------ «Poste y anotaciones»

        public bool DrawBasePlate
        {
            get => _editor.DrawBasePlate;
            set { if (_editor.DrawBasePlate != value) SetYesNo(SelectiveYesNoProperties.DrawBasePlate, () => _editor.DrawBasePlate = value, nameof(DrawBasePlate)); }
        }

        public bool NumberFronts
        {
            get => _editor.NumberFronts;
            set { if (_editor.NumberFronts != value) SetYesNo(SelectiveYesNoProperties.NumberFronts, () => _editor.NumberFronts = value, nameof(NumberFronts)); }
        }

        public bool NumberLevels
        {
            get => _editor.NumberLevels;
            set { if (_editor.NumberLevels != value) SetYesNo(SelectiveYesNoProperties.NumberLevels, () => _editor.NumberLevels = value, nameof(NumberLevels)); }
        }

        public bool DrawRackName
        {
            get => _editor.DrawRackName;
            set { if (_editor.DrawRackName != value) SetYesNo(SelectiveYesNoProperties.DrawRackName, () => _editor.DrawRackName = value, nameof(DrawRackName)); }
        }

        /// <summary>«Mostrar tarimas» (decision 10): a visual reference in the frontal only; it does not go into the BOM.</summary>
        public bool DrawPallets
        {
            get => _editor.DrawPallets;
            set { if (_editor.DrawPallets != value) SetYesNo(SelectiveYesNoProperties.DrawPallets, () => _editor.DrawPallets = value, nameof(DrawPallets)); }
        }

        /// <summary>
        /// «Mostrar cotas en: Frontal», with the policy of the classic editor (ADR-0035). I-74 Lote 09 (ADR-0062 §6): a yes/no of the rack,
        /// not changed by hand while a variable Sí/No governs it.
        /// </summary>
        public bool DimensionsFrontal
        {
            get => _editor.ShowsDimensions(DimensionViewKind.Frontal);
            set { if (DimensionsFrontal != value) SetViews(DimensionViewKind.Frontal, value, nameof(DimensionsFrontal)); }
        }

        public bool DimensionsLateral
        {
            get => _editor.ShowsDimensions(DimensionViewKind.Lateral);
            set { if (DimensionsLateral != value) SetViews(DimensionViewKind.Lateral, value, nameof(DimensionsLateral)); }
        }

        public bool DimensionsPlanta
        {
            get => _editor.ShowsDimensions(DimensionViewKind.Planta);
            set { if (DimensionsPlanta != value) SetViews(DimensionViewKind.Planta, value, nameof(DimensionsPlanta)); }
        }

        // ------------------------------------------------------------------ «Medio frente» (decision 7: in the inspector, with no dialog)

        /// <summary>The one front of the selection whose tramos the inspector writes; null when the selection touches several fronts.</summary>
        public int? SegmentFront => SelectedFronts.Count == 1 ? SelectedFronts[0] : (int?)null;

        public IReadOnlyList<SelectiveSegmentRow> SegmentRows => _segmentRows;

        public bool HasSegmentRows => _segmentRows.Count > 0;

        public bool CanEditSegments => CanEdit && SegmentFront.HasValue;

        public bool CanStartSegments => CanEditSegments && _segmentRows.Count == 0;

        public bool CanChangeSegments => CanEditSegments && _segmentRows.Count > 0;

        /// <summary>
        /// The tramos of the inspector differ from those of their front in the draft: written and not applied. They are a change (the editor
        /// is «Modificado», «Cerrar el editor» asks and the drawing does not close), and «Actualizar» does not write until they are applied or
        /// discarded (S-21, M-04 of the review of the entrega 1).
        /// </summary>
        public bool HasPendingSegments => _segmentsPending;

        /// <summary>«Descartar tramos»: the rows go back to the tramos the front has in the draft.</summary>
        public bool CanDiscardSegments => CanEdit && _segmentsPending;

        public string SegmentError => _segmentError;

        public string SegmentNote
        {
            get
            {
                if (!SegmentFront.HasValue) return "Elige un solo frente para partirlo en tramos.";
                var front = SegmentFront.Value;
                var width = _editor.FrontWidth(front);
                var widthText = width > 0.0 ? " de ≈ " + Num(width) + " in" : string.Empty;
                var segments = _editor.ScopeFondos.Select(k => _editor.Front(k, front)).Where(f => f != null).Select(f => SegmentsKey(f.Segments)).Distinct().ToList();
                if (segments.Count > 1) return "Los fondos de la vista no tienen los mismos tramos en F" + (front + 1) + ": aplicar aquí los iguala.";
                if (_segmentRows.Count == 0) return "F" + (front + 1) + " es un frente de un solo tramo" + widthText + ".";
                if (_segmentRows.Count == 1) return "Con un solo tramo, F" + (front + 1) + " es un frente completo: agrega otro tramo o usa «Sin medio frente»."; // T4 ins

                // I-72, decisions §35: the tramos the front has in the draft cannot be drawn (more than one with no length), and here is
                // where they are written. Once a row is touched the note is the one of the rows again.
                if (!_segmentsPending
                    && _editor.ScopeFondos.Select(k => _editor.Front(k, front)).Any(f => f?.Segments != null && f.Segments.Count >= 2 && SelectiveMedioFrente.CalculatedIndex(f.Segments) < 0))
                {
                    return "F" + (front + 1) + " tiene más de un tramo sin longitud: hoy se dibuja como frente entero. Escribe la longitud de todos menos la del "
                           + "que se calcula y pulsa «Aplicar tramos».";
                }

                return "F" + (front + 1) + widthText + " en " + _segmentRows.Count.ToString(CultureInfo.InvariantCulture)
                       + " tramos. Se calcula el tramo " + (CalculatedRow + 1).ToString(CultureInfo.InvariantCulture)
                       + ": lo que sobra del frente. Se escribe con «Aplicar tramos»."; // I-72 A-12: the marked one, not always the last
            }
        }

        /// <summary>
        /// «Partir en tramos»: the classic seed, a loaded tramo with its length to write and the calculated rest, which is the empty one
        /// (I-72 A-12: what is written is the measure of the larguero).
        /// </summary>
        public void StartSegments()
        {
            if (!CanStartSegments) return;
            ReplaceSegmentRows(new List<SelectiveSegmentRow>
            {
                new SelectiveSegmentRow(0, false, string.Empty, true),
                new SelectiveSegmentRow(1, true, string.Empty, false),
            });
            _segmentError = string.Empty;
            SegmentGesture("Dos tramos, como la semilla del diálogo clásico: escribe la longitud del tramo 1 y pulsa «Aplicar tramos»."); // T4 ins
            RefreshDirty();
            RaiseSegments();
        }

        /// <summary>
        /// «+ Agregar tramo»: one more loaded tramo at the end, with its length to write. I-72 A-12: the calculated tramo stays the one it
        /// was (before, the new last tramo took its place and the one that was the rest asked for a length).
        /// </summary>
        public void AddSegment()
        {
            if (!CanChangeSegments) return;
            var calculated = CalculatedRow;
            var rows = PendingSegments();
            rows.Add(new SelectiveSegment { Length = 0.0, Loaded = true });
            ReplaceSegmentRows(RowsOf(rows, calculated));
            SegmentGesture("Tramo " + rows.Count.ToString(CultureInfo.InvariantCulture) + " agregado, con largueros: escribe su longitud. El tramo "
                           + (CalculatedRow + 1).ToString(CultureInfo.InvariantCulture) + " sigue siendo el que se calcula."); // T4 ins
            RefreshDirty();
            RaiseSegments();
        }

        /// <summary>
        /// «Quitar» of a tramo of the inspector (it is written with «Aplicar tramos»). I-72 A-12: the calculated tramo stays; when it is the
        /// one removed, the last tramo with no largueros takes its place, or the last one when every tramo has them.
        /// </summary>
        public void RemoveSegment(int index)
        {
            if (!CanChangeSegments || index < 0 || index >= _segmentRows.Count) return;
            var countBefore = _segmentRows.Count; // T4 ins: what the gesture says (dolor 15)
            var calculated = CalculatedRow;
            var rows = PendingSegments();
            rows.RemoveAt(index);
            var next = index < calculated ? calculated - 1 : calculated;
            string lostLength = null;
            if (index == calculated)
            {
                next = rows.FindLastIndex(s => !s.Loaded);
                if (next < 0) next = rows.Count - 1;
                if (next >= 0) lostLength = _segmentRows[next < index ? next : next + 1].LengthText;
            }

            ReplaceSegmentRows(RowsOf(rows, next));
            SegmentRemovedGesture(index == calculated ? next : -1, countBefore, lostLength);
            RefreshDirty();
            RaiseSegments();
        }

        /// <summary>
        /// «Se calcula» of a tramo (I-72 A-12, the Owner: «Elegir el tramo calculado»): that tramo becomes the calculated one, and the one
        /// that was is written with the measure it had, so no tramo changes its measure. With nothing to keep yet (the tramo marked had no
        /// length, or the split does not fit) the one that stops being calculated asks for its length. Written with «Aplicar tramos».
        /// </summary>
        public void SetCalculatedSegment(int index)
        {
            if (!CanChangeSegments || index < 0 || index >= _segmentRows.Count) return;
            var current = CalculatedRow;
            if (current == index || current < 0) return;
            var fit = SegmentFit;
            var keeps = WrittenLength(_segmentRows[index]) > 0.0 && fit.HasWidth && fit.Remainder > 0.0;
            var kept = keeps ? Math.Round(fit.Remainder, 4).ToString("0.####", CultureInfo.InvariantCulture) : string.Empty;
            var segments = PendingSegments();
            segments[index].Length = 0.0;
            var rows = RowsOf(segments, index);
            rows[current].LengthText = kept; // before the rows listen: up to four decimals, so the tramo marked keeps the length it had
            ReplaceSegmentRows(rows);
            _segmentError = string.Empty;
            var marked = "Ahora se calcula el tramo " + (index + 1).ToString(CultureInfo.InvariantCulture) + ". ";
            var other = (current + 1).ToString(CultureInfo.InvariantCulture);
            SegmentGesture(keeps
                ? marked + "El tramo " + other + " queda escrito con la medida que tenía: " + kept + " in."
                : marked + "Escribe la longitud del tramo " + other + ".");
            RefreshDirty();
            RaiseSegments();
        }

        /// <summary>«Descartar tramos»: the tramos written and not applied go back to those the front has in the draft (S-21).</summary>
        public void DiscardSegments()
        {
            if (!CanDiscardSegments || !_segmentKey.HasValue) return;
            var (front, scope) = _segmentKey.Value;
            ReplaceSegmentRows(RowsOf(StoredSegments(front, scope)));
            _segmentError = string.Empty;
            SegmentGesture(string.Empty); // T4 ins
            RefreshDirty();
            RaiseSegments();
            Say("Se descartaron los tramos sin aplicar de F" + (front + 1).ToString(CultureInfo.InvariantCulture) + ".", error: false);
        }

        /// <summary>«Aplicar tramos»: the tramos of the inspector go to the front in the fondos of the scope, with the checks of the classic dialog.</summary>
        public void ApplySegments()
        {
            if (!CanEditSegments) return;
            var front = SegmentFront.Value;
            var segments = new List<SelectiveSegment>();
            for (var i = 0; i < _segmentRows.Count; i++)
            {
                var row = _segmentRows[i];
                var length = 0.0;
                if (!row.IsRest && !string.IsNullOrWhiteSpace(row.LengthText) && (!UiSupport.TryNum(row.LengthText, out length) || length <= 0.0))
                {
                    SetSegmentError("La longitud del tramo " + (i + 1).ToString(CultureInfo.InvariantCulture) + " debe ser un número mayor que 0.");
                    return;
                }

                segments.Add(new SelectiveSegment { Length = row.IsRest ? 0.0 : length, Loaded = row.Loaded });
            }

            // I-72 A-12: the tramo marked «Se calcula» goes with the tramos (one tramo is a whole front: there is nothing to mark).
            var calculated = segments.Count >= 2 && CalculatedRow >= 0 ? CalculatedRow : (int?)null;
            var error = Apply(() => _editor.SetSegments(front, segments, calculated));
            if (error != null)
            {
                SetSegmentError(error);
                return;
            }

            // Applied: the rows are the tramos of the front now, read again from the draft (nothing was dropped).
            _segmentKey = null;
            SetSegmentError(string.Empty);
            SegmentGesture(string.Empty); // T4 ins
            RebuildSegments(announceDrop: false);
        }

        /// <summary>«Sin medio frente»: the front goes back to one tramo in the fondos of the scope.</summary>
        public void ClearSegments()
        {
            if (!CanEditSegments) return;
            var front = SegmentFront.Value;
            var error = Apply(() => _editor.SetSegments(front, Array.Empty<SelectiveSegment>()));
            if (error != null)
            {
                SetSegmentError(error);
                return;
            }

            // A whole front now, which the user asked for: rows written and not applied go with it, with no notice of a drop.
            _segmentKey = null;
            SetSegmentError(string.Empty);
            SegmentGesture(string.Empty); // T4 ins
            RebuildSegments(announceDrop: false);
        }

        // ------------------------------------------------------------------ the selection of the matrix (the scope of the cells)

        /// <summary>A click on a cell: one cell; with Ctrl, add or remove it; with Mayús, the rectangle from the anchor (the last plain click).</summary>
        public void ClickCell(int frontIndex, int levelIndex, bool control, bool shift)
        {
            var clicked = new SelectiveMatrixPosition(frontIndex, levelIndex);
            if (!Exists(frontIndex, levelIndex)) return;

            if (shift)
            {
                var from = Exists(_anchor.FrontIndex, _anchor.LevelIndex) ? _anchor : _primary;
                _selection.Clear();
                for (var f = Math.Min(from.FrontIndex, frontIndex); f <= Math.Max(from.FrontIndex, frontIndex); f++)
                    for (var l = Math.Min(from.LevelIndex, levelIndex); l <= Math.Max(from.LevelIndex, levelIndex); l++)
                        Add(f, l);
                Add(frontIndex, levelIndex);
                _primary = clicked;
            }
            else if (control)
            {
                if (_selection.Contains(clicked))
                {
                    // The selection is never empty.
                    if (_selection.Count > 1)
                    {
                        _selection.Remove(clicked);
                        if (_primary == clicked) _primary = _selection[_selection.Count - 1];
                    }
                }
                else
                {
                    Add(frontIndex, levelIndex);
                    _primary = clicked;
                }

                _anchor = clicked;
            }
            else
            {
                _selection.Clear();
                Add(frontIndex, levelIndex);
                _primary = clicked;
                _anchor = clicked;
            }

            _scope = SelectiveEditScope.Cell;
            RebuildSelection();
            SayDropped();
        }

        /// <summary>«F1»…: every cell of that front in the fondos of the scope.</summary>
        public void SelectFront(int frontIndex)
        {
            var levels = _editor.ScopeLevelCount(frontIndex);
            if (levels == 0) return;
            _selection.Clear();
            for (var l = 0; l < levels; l++) Add(frontIndex, l);
            _primary = _anchor = new SelectiveMatrixPosition(frontIndex, 0);
            _scope = SelectiveEditScope.Front;
            RebuildSelection();
            SayDropped();
        }

        /// <summary>«N1»…: that level in every front that has it.</summary>
        public void SelectLevel(int levelIndex)
        {
            var fronts = Enumerable.Range(0, _editor.ScopeFrontCount).Where(f => Exists(f, levelIndex)).ToList();
            if (fronts.Count == 0) return;
            _selection.Clear();
            foreach (var f in fronts) Add(f, levelIndex);
            _primary = _anchor = new SelectiveMatrixPosition(fronts[0], levelIndex);
            _scope = SelectiveEditScope.Level;
            RebuildSelection();
            SayDropped();
        }

        /// <summary>«Todo»: every cell of the fondos of the scope.</summary>
        public void SelectAll()
        {
            _selection.Clear();
            foreach (var p in _editor.ScopePositions()) Add(p.FrontIndex, p.LevelIndex);
            if (_selection.Count == 0) return;
            _primary = _anchor = _selection[0];
            _scope = SelectiveEditScope.All;
            RebuildSelection();
            SayDropped();
        }

        // ------------------------------------------------------------------ the gestures of the rack

        /// <summary>
        /// «Descartar»: the draft goes back to the confirmation in force (I-74, Proposal V5 §6.3: what was last read from the drawing, or
        /// confirmed after a write of this editor), as if the rack were opened again now; a rack that has none goes back to its baseline.
        /// </summary>
        public void Discard()
        {
            if (!CanEdit)
            {
                Say(BlockedEditText, error: true);
                return;
            }

            SelectivePalletDesign baseline;
            try
            {
                // I-74 (Proposal V5 §6.3): the target is the confirmation in force (what AutoCAD confirmed), else the base it opened with.
                var json = _confirmation != null ? _confirmation.EffectiveDesignJson : _baselineJson;
                baseline = json == null ? null : Store.Deserialize(json)?.ToDomain();
            }
            catch (Exception ex)
            {
                Say("No se pudo volver a lo leído del dibujo: " + ex.Message + " El borrador sigue como está.", error: true);
                return;
            }

            _headerTypes.Clear(); // what each type of cabecera had was of the draft that is discarded

            // «Descartar» also discards the tramos written and not applied (S-21): the rows are read again from the draft, with no notice of a drop.
            _segmentKey = null;
            _segmentsPending = false;
            _droppedSegments = null;
            ResetAllPosts(); // T5 pp: «Descartar» drops what was written in the row «Todos los postes» and its reason
            if (baseline != null && !(_confirmation != null
                    ? _editor.LoadFrom(baseline, _confirmation.LinkedPropertyStates, _confirmation.Name, _confirmation.LinkedVariableNames)
                    : _editor.LoadFrom(baseline, null, _baselineName, null)))
            {
                _loadError = string.IsNullOrWhiteSpace(_editor.LastError) ? "sin detalle." : _editor.LastError;
                Say(LoadFailedText, error: true);
                Rebuild();
                return;
            }

            ResetLinked(); // I-74: the text of a linkable field that was live is dropped
            TakeBaseline();
            _itemsTab?.Reset(); // I-77
            _propertiesTab?.Reset(); // T4 va: «Descartar» drops the properties written in the tab too (VA-07)
            _confirmingClose = false;
            Say(_isNewRack
                ? RackCadDraftNaming.DiscardedTextOf(_isCopy) // T6 ui (point 10; correction 1: a copy)
                : "Borrador descartado: se muestra lo último que se leyó del dibujo o se escribió en él desde este editor.", error: false);
            Rebuild();
            OnPropertyChanged(nameof(IsConfirmingClose));
        }

        /// <summary>«Actualizar»: hands this editor to the host, which writes the drawing. Nothing happens when there is nothing to write.</summary>
        public void RequestWrite()
        {
            if (!CanUpdate)
            {
                Say(UpdateBlockedText, error: true);
                return;
            }

            if (DrawingChange.AsksBeforeWrite()) return; // T6 st: the drawing changed and the draft has changes: it asks first, inline
            _update(this);
        }

        /// <summary>«Cerrar el editor»: closes it at once when the draft has nothing to lose, and asks first when it has changes.</summary>
        public void RequestClose()
        {
            if (_writing)
            {
                Say(WritingText, error: true);
                return;
            }

            if (_dirty)
            {
                SetConfirmingClose(true);
                return;
            }

            CloseRequested?.Invoke(this);
        }

        /// <summary>«Descartar y cerrar» of the inline question.</summary>
        public void ConfirmClose()
        {
            if (!_confirmingClose || _writing) return;
            SetConfirmingClose(false);
            CloseRequested?.Invoke(this);
        }

        /// <summary>«Cancelar» of the inline question: the editor and its draft stay.</summary>
        public void CancelClose() => SetConfirmingClose(false);

        /// <summary>The host handed this draft to AutoCAD: nothing can be edited until it answers or the window stops waiting.</summary>
        public void BeginWriting()
        {
            if (_writing) return;
            _writing = true;
            _writeTaken = false;
            SetConfirmingClose(false);
            _itemsTab?.Lock(true); // I-77
            _propertiesTab?.Lock(true); // T4 va
            Say("Escribiendo el rack en el dibujo…", error: false);
            Rebuild();
        }

        /// <summary>
        /// The command of AutoCAD took the write (<c>RequestStarted</c>): its answer will come, and the window no longer offers «Dejar de
        /// esperar», so the editor no longer says to press it (S-28).
        /// </summary>
        public void WriteTaken()
        {
            if (!_writing || _writeTaken) return;
            _writeTaken = true;
            RaiseState();
        }

        /// <summary>The answer arrived, or the window stopped waiting: the editor can be edited again.</summary>
        public void EndWriting()
        {
            if (!_writing) return;
            _writing = false;
            _writeTaken = false;
            _itemsTab?.Lock(false); // I-77
            _propertiesTab?.Lock(false); // T4 va
            Rebuild();
        }

        /// <summary>
        /// The host wrote the draft (the answer of this request, for this rack). I-74 (Proposal V5 §6.3): only a confirmed read of the write
        /// (<paramref name="confirmed"/>, <see cref="RackDesignWritten.Confirmed"/>: it opens and it is of this rack) renews, together, the
        /// baseline of «Modificado» (what the draft holds now, which is what was sent: nothing can be edited while AutoCAD writes), the
        /// target of «Descartar» (the confirmation) and the observation of the next write; the notice of a change of the drawing is cleared.
        /// Written with no confirmation renews nothing: the draft stays «Modificado» against the confirmation before, and says to open it
        /// again. <paramref name="writtenJson"/> and <paramref name="writtenName"/> (what was sent) are no longer the target of «Descartar».
        /// For a new rack this only says the message: its placement is <see cref="MarkInserted"/>.
        /// </summary>
        public void MarkWritten(string message, string writtenJson, string writtenName, SelectiveDesignRead confirmed = null)
        {
            if (_isNewRack)
            {
                Say(message, error: false);
                return;
            }

            ResetAllPosts(); // T5 pp: what AutoCAD wrote starts the row «Todos los postes» again from the peralte of the rack
            if (!Confirms(confirmed))
            {
                _unconfirmed = true;
                Say(UnconfirmedWriteText, error: true);
                UpdateDirty();
                RaiseState();
                return;
            }

            Renew(confirmed);
            Say(message, error: false);
            RaiseState();
        }

        /// <summary>What the editor says when AutoCAD wrote the rack and the write could not be confirmed (I-74, Proposal V5 §6.3).</summary>
        internal const string UnconfirmedWriteText =
            "AutoCAD escribió el rack, pero no se pudo confirmar cómo quedó; ciérralo y vuelve a abrirlo antes de seguir.";

        // A confirmed read of a write of this rack: it opens and it is of the same rack.
        private bool Confirms(SelectiveDesignRead confirmed)
            => confirmed != null && confirmed.Opens && string.Equals(confirmed.RackId, RackId, StringComparison.OrdinalIgnoreCase);

        // I-74 (Proposal V5 §6.3): the confirmation in force is the confirmed read; the baseline is the draft as it is now (JSON, name and
        // states), the observation of the next write is the one of the confirmation, and the notice of a change of the drawing is cleared.
        private void Renew(SelectiveDesignRead confirmed)
        {
            _confirmation = confirmed;
            _editor.SetOpening(confirmed.Opening);
            _drawingChange?.Clear(); // T6 st: what was written is the drawing now
            _unconfirmed = false;
            _baselineJson = DesignJson();
            _baselineName = (_editor.Name ?? string.Empty).Trim();
            _baselineStates = FinalStates();
            // A variable renamed shows its new name: each linkable field takes the options of its property in the confirmation.
            ResetLinked(confirmed);
            UpdateDirty();

            // What was written is what the draft holds (nothing can be edited while AutoCAD writes): the marks «Modificada» start from it.
            if (!_designDirty) TakeBaselineCells();
            Rebuild();
            RebuildSelection();
        }

        // What a change of the type of cabecera did (the post and the peralte the rack took), before what the change itself said.
        private string SayHeaderType(string error, RackHeaderTypeChange change)
        {
            if (error == null && !string.IsNullOrEmpty(change?.Notice))
            {
                Say(string.IsNullOrWhiteSpace(Message) ? change.Notice : change.Notice + " " + Message, MessageIsError);
            }

            return error;
        }

        /// <summary>What the host or the view needs to say.</summary>
        public void Say(string text, bool error)
        {
            _message = text ?? string.Empty;
            _messageIsError = error && _message.Length > 0;
            OnPropertyChanged(nameof(Message));
            OnPropertyChanged(nameof(MessageIsError));
        }

        // ------------------------------------------------------------------ internals: the state

        private string BlockedEditText => _loadError != null ? LoadFailedText : WritingText;

        private string DesignJson() => _editor.Design == null ? null : Store.Serialize(SelectivePalletDesignDocument.From(_editor.Design, null, null));

        private void TakeBaseline()
        {
            _baselineJson = DesignJson();
            _baselineName = (_editor.Name ?? string.Empty).Trim();
            _baselineStates = FinalStates(); // I-74 (Proposal V5 §6.2): the signature of the draft recomposed, not the one read
            _unconfirmed = false;
            _designDirty = false;
            TakeBaselineCells();
            ResetAllPosts(); // T5 pp: a new baseline starts the row «Todos los postes» from the peralte of the rack
            _segmentsPending = MeasurePendingSegments();
            _dirty = _segmentsPending;
            RaiseState();
        }

        // What every cell of every fondo holds now (its pallet, larguero and manual values, and the «Larguero a piso» of its front).
        private void TakeBaselineCells()
        {
            var cells = new Dictionary<(int Fondo, int Front, int Level), string>();
            var marks = SafetyMarks(); // E2 seguridad: T and P of the cell are part of its state («Modificada», the approved draft)
            for (var k = 0; k < _editor.FondoCount; k++)
                for (var f = 0; f < _editor.FrontCount(k); f++)
                    for (var l = 0; l < _editor.LevelCount(k, f); l++)
                        cells[(k, f, l)] = StateKey(k, f, l) + marks.StateOf(k, f, l);
            _baselineCells = cells;
        }

        // The content of a cell (as «Distinta del resto» compares it) and the floor larguero of its front (as «Modificada» compares it).
        private static string CellKey(SelectiveEditorCell cell)
            => cell == null
                ? string.Empty
                : string.Join("|", Num(cell.Frente), Num(cell.Alto), cell.PalletCount.ToString(CultureInfo.InvariantCulture), (cell.BeamId ?? string.Empty).Trim().ToUpperInvariant(),
                    Num(cell.BeamPeralte), cell.BeamLength.HasValue ? Num(cell.BeamLength.Value) : "-", cell.Clear.HasValue ? Num(cell.Clear.Value) : "-",
                    (cell.BackBeamId ?? string.Empty).Trim().ToUpperInvariant())
               + (cell.BeamSides == SelectiveBeamSides.Both ? string.Empty : "|" + cell.BeamSides) // I-78: a cell with both sides keeps the key it had
               + (cell.HidePallets ? "|sin tarimas" : string.Empty); // ID2

        private string StateKey(int fondo, int front, int level)
            => CellKey(_editor.Cell(fondo, front, level)) + "|" + (_editor.Front(fondo, front)?.FloorBeam == true ? "piso" : "-");

        // «Modificado» is a difference of the design (its JSON) or of the name with what the drawing has (as last read or written), never a
        // gesture: leaving a field, a value refused, or a change undone leave the draft clean. Tramos written in the inspector and not applied
        // are a change too (S-21), so the editor asks before closing and the drawing does not close.
        // I-74 (Proposal V5 §6.2): and of the final states of the linked properties (a change of source, or of the committed literal, with
        // the same geometry), and the text of «Peralte del poste» not confirmed, and a write not confirmed.
        private void UpdateDirty()
        {
            _designDirty = !string.Equals(DesignJson(), _baselineJson, StringComparison.Ordinal)
                           || !string.Equals((_editor.Name ?? string.Empty).Trim(), _baselineName, StringComparison.Ordinal)
                           || !SameStates(FinalStates(), _baselineStates);
            RefreshDirty();
        }

        private IReadOnlyDictionary<PropertyId, LinkedPropertyEditState> FinalStates()
            => _editor.Design == null ? new Dictionary<PropertyId, LinkedPropertyEditState>() : _editor.LinkedPropertyFinalStates;

        private static bool SameStates(IReadOnlyDictionary<PropertyId, LinkedPropertyEditState> a, IReadOnlyDictionary<PropertyId, LinkedPropertyEditState> b)
        {
            // A property only one of them names is the same when that one gives it no link: its number is in the design (Lote 04).
            return a.Keys.Union(b.Keys).All(property =>
            {
                a.TryGetValue(property, out var one);
                b.TryGetValue(property, out var other);
                return one != null && other != null ? Equals(one, other) : (one ?? other).Source.Kind == LinkedPropertySourceKind.Literal;
            });
        }

        // The state again with the design measured last and the tramos of the inspector measured now (each keystroke in a tramo comes here,
        // with no serialization of the design).
        private void RefreshDirty()
        {
            var pending = MeasurePendingSegments();
            var dirty = _designDirty || pending || CabeceraPending || PropertiesDirty || ItemsDirty // T4 cb: a cabecera with changes not applied (D-08); T4 va: the tab «Propiedades» (VA-07)
                        || LinkedPending || _unconfirmed; // I-74 (Proposal V5 §§4, 6.3; Lote 02, V3 §4.1)
            if (dirty == _dirty && pending == _segmentsPending) return;
            _segmentsPending = pending;
            _dirty = dirty;
            if (!dirty) SetConfirmingClose(false);
            RaiseState();
        }

        // The rows of the inspector against the tramos their front has in the draft, in the first fondo of their scope that has it, compared
        // as the inspector shows them (up to three decimals), so a row nobody touched is never pending.
        private bool MeasurePendingSegments()
        {
            if (!_segmentKey.HasValue) return false;
            var (front, scope) = _segmentKey.Value;
            return !string.Equals(RowsKey(_segmentRows), RowsKey(RowsOf(StoredSegments(front, scope))), StringComparison.Ordinal);
        }

        // A gesture that changed the front or the fondos of the inspector says what it dropped (S-21).
        private void SayDropped()
        {
            var dropped = TakeDropped();
            if (dropped != null) Say(dropped, error: false);
        }

        private string TakeDropped()
        {
            var dropped = string.Join(" ", _droppedFields.Prepend(_droppedSegments).Where(text => !string.IsNullOrEmpty(text)));
            _droppedSegments = null;
            _droppedFields.Clear();
            return dropped.Length == 0 ? null : dropped;
        }

        private void SetConfirmingClose(bool value)
        {
            if (_confirmingClose == value) return;
            if (value) CloseRestore(); // E2 Restaurar: the question of closing closes the panel of «Restaurar layout…» (the approved draft)
            _confirmingClose = value;
            OnPropertyChanged(nameof(IsConfirmingClose));
        }

        // Every change of the draft: the write of the draft (which refuses a value it cannot take, writing nothing), then the recomposition.
        // A change that cannot be recomposed goes back to the last valid recomposition (I-09 of Dinámico) with the selection as it was, and
        // its reason goes back to the field. What the write omitted, and what the reduction of fronts or fondos lost, is said (S-09).
        private string Apply(Func<SelectiveDraftEdit> change, string reduces = null)
        {
            if (!CanEdit)
            {
                Say(BlockedEditText, error: true);
                return BlockedEditText;
            }

            var before = _editor.System;
            var keptBefore = reduces == null ? default : Kept();
            var selection = (Cells: _selection.ToList(), Primary: _primary, Anchor: _anchor);
            var splits = _editor.GuardSplits(); // T6 bom (PP-S10)
            var edit = change() ?? Done;
            if (edit.Refused) return edit.Error;

            // T6 bom (PP-S10): a «medio frente» that fitted and that this change leaves with no room goes back like a change that cannot be
            // recomposed (the resolver would draw the whole front with no notice); the reason goes to the field.
            if (!_editor.Recompose() || !_editor.KeepTheSplits(splits))
            {
                var reason = _editor.LastError;
                _editor.RestoreLastValid();
                _selection.Clear();
                _selection.AddRange(selection.Cells);
                _primary = selection.Primary;
                _anchor = selection.Anchor;
                Rebuild();
                UpdateDirty();
                Say(string.Join(" ", new[] { reason, TakeDropped() }.Where(t => !string.IsNullOrWhiteSpace(t))), error: true);
                return reason;
            }

            var notices = new List<string>();
            if (!string.IsNullOrWhiteSpace(edit.Notice)) notices.Add(edit.Notice);
            var keptAfter = reduces == null ? default : Kept();

            // What the change dropped from the tramos of the inspector (fewer fronts or fondos move the selection) is said with it (S-21).
            Rebuild();
            UpdateDirty();
            if (reduces != null)
            {
                var lost = LossText(keptBefore, keptAfter, reduces); // T6 ui (point 8): after UpdateDirty, so it knows whether «Descartar» is on
                if (lost != null) notices.Add(lost);
            }

            var dropped = TakeDropped();
            if (dropped != null) notices.Add(dropped);
            _heights = _editor.HeightsNotice(before);
            SayChange(string.Join(" ", notices));
            return null;
        }

        // What a change by hand says: its own notice and then the cabeceras it left at another height (I-74 Lote 03, CD-L03-O2).
        private void SayChange(string notice) => Say(string.Join(" ", new[] { notice, _heights }.Where(t => !string.IsNullOrWhiteSpace(t))), error: false);

        private string _heights;

        // The custom cabeceras and the own peraltes of the posts the draft holds now.
        private (int Cabeceras, int Peraltes) Kept()
        {
            var cabeceras = 0;
            for (var k = 0; k < _editor.FondoCount; k++)
                for (var p = 0; p < _editor.PostCount; p++)
                    if (_editor.HasCustomCabecera(k, p)) cabeceras++;
            var peraltes = Enumerable.Range(0, _editor.PostCount).Count(p => _editor.PostPeralteOverride(p).HasValue);
            return (cabeceras, peraltes);
        }

        // S-09: reducing the fronts or the fondos drops the custom cabeceras and the own peraltes of the posts that disappear, as the
        // classic editor does, which says nothing; the window says it after the write. What «Descartar» does is said as for «Restaurar»: a
        // new Selectivo goes back to how it opened (M-4 of the review of the entrega 2; T6 ui, UT-S11).
        private string LossText((int Cabeceras, int Peraltes) before, (int Cabeceras, int Peraltes) after, string what)
        {
            var cabeceras = Math.Max(0, before.Cabeceras - after.Cabeceras);
            var peraltes = Math.Max(0, before.Peraltes - after.Peraltes);
            if (cabeceras == 0 && peraltes == 0) return null;
            var parts = new List<string>();
            if (cabeceras > 0) parts.Add(Count(cabeceras, "cabecera personalizada", "cabeceras personalizadas"));
            if (peraltes > 0) parts.Add(Count(peraltes, "peralte propio", "peraltes propios"));
            // T6 ui (point 8): «Descartar» is named only while it is on (the draft may be again what the drawing has).
            return "Al reducir " + what + " se quitaron " + string.Join(" y ", parts) + " de los postes que ya no existen, como en el editor clásico. "
                   + (CanDiscard
                       ? "Volver a subirlos no los recupera; " + SelectiveLayoutRestoreResult.DiscardTextOf(_isNewRack, _isCopy) // T6 ui: and a copy
                       : "Volver a subirlos no los recupera.");
        }

        private void SetFlag(Action change, string propertyName)
        {
            var error = Apply(() =>
            {
                change();
                return Done;
            });
            if (error != null) Say(error, error: true);
            OnPropertyChanged(propertyName);
        }

        private void SetViews(DimensionViewKind kind, bool value, string propertyName)
        {
            var property = SelectiveYesNoProperties.DimensionViews.First(box => box.Kind == kind).Property;
            if (_editor.IsLinked(property))
            {
                Say(_editor.LinkedReadOnlyReason(property), error: true);
                OnPropertyChanged(propertyName);
                return;
            }

            var frontal = kind == DimensionViewKind.Frontal ? value : DimensionsFrontal;
            var lateral = kind == DimensionViewKind.Lateral ? value : DimensionsLateral;
            var planta = kind == DimensionViewKind.Planta ? value : DimensionsPlanta;
            SetFlag(() => _editor.SetDimensionViews(frontal, lateral, planta), propertyName);
            OnPropertyChanged(nameof(DimensionsFrontal));
            OnPropertyChanged(nameof(DimensionsLateral));
            OnPropertyChanged(nameof(DimensionsPlanta));
        }

        private void RaiseState()
        {
            OnPropertyChanged(nameof(IsDirty));
            OnPropertyChanged(nameof(IsWriting));
            OnPropertyChanged(nameof(IsLoadFailed));
            OnPropertyChanged(nameof(CanEdit));
            RaiseYesNoEditable();
            OnPropertyChanged(nameof(CanClose));
            OnPropertyChanged(nameof(IsNameReadOnly));
            OnPropertyChanged(nameof(CanDiscard));
            OnPropertyChanged(nameof(StatusText));
            OnPropertyChanged(nameof(CanUpdate));
            OnPropertyChanged(nameof(UpdateBlockedText));
            OnPropertyChanged(nameof(WritingText));
            OnPropertyChanged(nameof(CanEditSegments));
            OnPropertyChanged(nameof(CanStartSegments));
            OnPropertyChanged(nameof(CanChangeSegments));
            OnPropertyChanged(nameof(HasPendingSegments));
            OnPropertyChanged(nameof(CanDiscardSegments));
            OnPropertyChanged(nameof(CanInsertView));
            OnPropertyChanged(nameof(InsertViewBlockedText));
            RaiseSafetyState(); // E2 seguridad
            RaiseStateIns(); // T4 ins: the button and the panel «Insertar vista…», «Aplicar tramos»
            RaiseAllPosts(); // T5 pp: the row «Todos los postes» of «Postes y cabeceras»
            _drawingChange?.Refresh(); // T6 st: the notice follows the changes of the draft
        }

        // ------------------------------------------------------------------ internals: the lists, refreshed in place

        // The lists keep their items: a recomposition refreshes them in place, so the focus, the box being written and the button under the
        // mouse survive it (I-05 of Dinámico). Only a list whose fields change is replaced.
        private void Rebuild()
        {
            _elementsDrawn.Clear();
            if (Merge(ref _essentials, BuildEssentials(), nameof(Essentials)))
            {
                // I-74 Lote 13 (smoke of the Lote 07, OV-05): the field of the variable of a list of the rack has the key of its list («post»),
                // and only the first item of a key was taken: «Poste» had no field in the window. Every item of a key goes, in its order.
                _essentialGroups = EssentialLayout
                    .Select(g => new SelectiveFieldGroup(g.Title, g.Keys.SelectMany(key => _essentials.Where(f => KeyOf(f) == key)).ToList()))
                    .Append(new SelectiveFieldGroup(OtherEssentials, _essentials.Where(f => !EssentialLayout.Any(g => g.Keys.Contains(KeyOf(f)))).ToList()))
                    .Where(g => g.Fields.Count > 0)
                    .ToList();
                OnPropertyChanged(nameof(EssentialGroups));
            }

            MergeFondoRows(BuildFondoRows());
            Merge(ref _annotationFields, BuildAnnotationFields(), nameof(AnnotationFields));
            MergePosts(BuildPostRows());
            RefreshCabeceraCells(); // T4 cb: «Editar cabecera…» / «Volver a la calculada» of each post and fondo
            _calculated = null;
            _halfFronts = BuildHalfFronts();
            if (_selectedTab == 0) OnPropertyChanged(nameof(Calculated));
            OnPropertyChanged(nameof(HalfFronts));
            OnPropertyChanged(nameof(HalfFrontsText));
            OnPropertyChanged(nameof(EssentialsHelp));
            OnPropertyChanged(nameof(AnnotationSummary));
            OnPropertyChanged(nameof(PostHeightHeader));
            OnPropertyChanged(nameof(PostsSummary));

            var options = _editor.FondoCount > 1
                ? new[] { "Todos los fondos" }.Concat(Enumerable.Range(1, _editor.FondoCount).Select(k => "Fondo " + k.ToString(CultureInfo.InvariantCulture))).ToList()
                : new List<string>();
            if (!options.SequenceEqual(_fondoOptions))
            {
                _fondoOptions = options;
                _fondoViews = options.Select((label, index) => new SelectiveSegmentOption(index, label, FondoViewGroup)).ToList();
                OnPropertyChanged(nameof(FondoOptions));
                OnPropertyChanged(nameof(FondoViews));
            }

            foreach (var view in _fondoViews) view.Set(_fondoOptions[view.Value], view.Value == FondoScopeIndex);

            OnPropertyChanged(nameof(HasFondos));
            OnPropertyChanged(nameof(FondoScopeIndex));
            OnPropertyChanged(nameof(FondoScopeText));
            OnPropertyChanged(nameof(Name));
            OnPropertyChanged(nameof(DrawBasePlate));
            OnPropertyChanged(nameof(NumberFronts));
            OnPropertyChanged(nameof(NumberLevels));
            OnPropertyChanged(nameof(DrawRackName));
            OnPropertyChanged(nameof(DrawPallets));
            RefreshYesNo();
            OnPropertyChanged(nameof(DimensionsFrontal));
            OnPropertyChanged(nameof(DimensionsLateral));
            OnPropertyChanged(nameof(DimensionsPlanta));
            RebuildSelection();
            ForgetElementsNotDrawn();
            RefreshRestore(); // E2 Restaurar: the open panel of «Restaurar layout…» follows the draft
            RefreshInsertPanel(); // T4 ins: the open panel of «Insertar vista…» follows the draft (DG-08)
            RaiseState();
        }

        private void RebuildSelection()
        {
            CleanSelection();
            var fronts = _editor.ScopeFrontCount;
            var levels = Math.Max(1, Enumerable.Range(0, fronts).Select(_editor.ScopeLevelCount).DefaultIfEmpty(1).Max());

            // The shape (fronts × levels) changed: new rows and columns. Otherwise the same items are refreshed in place.
            if (_columns.Count != fronts || _rows.Count != levels)
            {
                _columns = Enumerable.Range(0, fronts).Select(f => new SelectiveColumnHead(f)).ToList();
                _rows = Enumerable.Range(0, levels).Reverse()
                    .Select(l => new SelectiveMatrixRow(l, "N" + (l + 1), Enumerable.Range(0, fronts).Select(f => new SelectiveCellItem(f, l)).ToList()))
                    .ToList();
                OnPropertyChanged(nameof(Columns));
                OnPropertyChanged(nameof(Rows));
            }

            var scope = _editor.ScopeFondos;
            foreach (var column in _columns)
            {
                var f = column.FrontIndex;
                var holders = scope.Where(k => f < _editor.FrontCount(k)).ToList();
                var half = holders.Any(k => _editor.Front(k, f)?.IsSplit == true);
                var partial = scope.Count > 1 && holders.Count < scope.Count;
                var frenteTemplate = FrenteTemplateNameOf(f); // I-76
                var accessible = "Frente " + (f + 1) + (partial ? ", solo en " + FondoList(holders) : string.Empty)
                                 + (half ? ", con medio frente" : string.Empty)
                                 + (frenteTemplate == null ? string.Empty : ", plantilla de frente «" + frenteTemplate + "»") + ": seleccionar la columna";
                column.Set("F" + (f + 1) + (half ? " ½" : string.Empty), partial, accessible);
                column.SetTemplate(frenteTemplate);
            }

            // What every cell of the view holds now, read once: its content, its state (with the floor larguero of its front) and whether it
            // has a manual value the drawing uses. «Distinta del resto» (the approved draft): the content most cells of the view have; a cell
            // with another one is distinct, when the view has more than one content. M-02 of the review of the polish: a manual larguero length
            // in a fondo that is not the width master is kept, but the resolver does not use it, so it is no «M» (it says so, unused).
            var master = _editor.WidthMasterFondo;
            var marks = SafetyMarks(); // E2 seguridad: T and P, read once for the matrix
            var now = new Dictionary<(int Fondo, int Front, int Level), (string Content, string State, bool Manual, bool Unused)>();
            foreach (var k in scope)
            {
                for (var f = 0; f < _editor.FrontCount(k); f++)
                {
                    var floor = _editor.Front(k, f)?.FloorBeam == true ? "piso" : "-";
                    for (var l = 0; l < _editor.LevelCount(k, f); l++)
                    {
                        var cell = _editor.Cell(k, f, l);
                        var content = CellKey(cell);
                        var length = cell?.BeamLength.HasValue == true;
                        now[(k, f, l)] = (content, content + "|" + floor + marks.StateOf(k, f, l), cell?.Clear.HasValue == true || (length && k == master), length && k != master);
                    }
                }
            }

            // T6 ui (point 6): «the content most cells have» is one that MORE THAN HALF of the cells have. Without it (two tarimas half and
            // half, three in thirds) the first of the most common contents was taken, and the other half of the cells was «distinct».
            // T6 ui (correction 4 of the review): the cells are those of the MATRIX, each with what it shows, the different contents of its
            // fondos: in «Todos los fondos» the majority was counted over every fondo and a cell was marked when any fondo differed from it.
            string Shown(int front, int level) => string.Join("\n", scope.Where(k => now.ContainsKey((k, front, level)))
                .Select(k => now[(k, front, level)].Content).Distinct(StringComparer.Ordinal).OrderBy(c => c, StringComparer.Ordinal));
            var matrixCells = now.Keys.Select(key => (key.Front, key.Level)).Distinct().ToList();
            var contents = matrixCells.GroupBy(p => Shown(p.Front, p.Level), StringComparer.Ordinal).OrderByDescending(g => g.Count()).ToList();
            var usual = contents.Count > 1 && contents[0].Count() * 2 > matrixCells.Count ? contents[0].Key : null;

            foreach (var row in _rows)
            {
                foreach (var item in row.Cells)
                {
                    var f = item.FrontIndex;
                    var l = item.LevelIndex;
                    var position = "Frente " + (f + 1).ToString(CultureInfo.InvariantCulture) + " · Nivel " + (l + 1).ToString(CultureInfo.InvariantCulture);
                    var (tope, parrilla) = (marks.Tope(f, l), marks.Parrilla(f, l));
                    item.SetSafety(tope, parrilla);
                    var system = SystemMarkOf(f, l); // I-76
                    item.SetTemplate(system.Kind, system.Name, system.Varies);
                    if (!Exists(f, l))
                    {
                        item.Set("—", string.Empty, false, false, false, false, false, false, position + ": no existe en los fondos de la vista");
                        continue;
                    }

                    var at = new[] { new SelectiveMatrixPosition(f, l) };
                    var frente = _editor.ReadCells(at, c => c.Frente);
                    var alto = _editor.ReadCells(at, c => c.Alto);
                    var count = _editor.ReadCells(at, c => c.PalletCount);
                    var peralte = _editor.ReadCells(at, c => c.BeamPeralte);
                    var sides = _editor.ReadCells(at, c => c.BeamSides); // I-78
                    var hidden = _editor.ReadCells(at, c => c.HidePallets); // ID2
                    var varies = frente.Varies || alto.Varies;
                    var onFloor = IsOnFloor(f, l);
                    var text = varies ? "varía" : Num(frente.Value) + "×" + Num(alto.Value);
                    var detail = "×" + (count.Varies ? "?" : count.Value.ToString(CultureInfo.InvariantCulture))
                                 + (onFloor ? " · piso" : " · P" + (peralte.Varies ? "?" : Num(peralte.Value)) + SidesMark(sides))
                                 + (hidden.Varies ? " · tarima?" : hidden.HasValue && hidden.Value ? " · sin tarima" : string.Empty);
                    var selected = _selection.Contains(at[0]);
                    var holders = scope.Where(k => now.ContainsKey((k, f, l))).Select(k => now[(k, f, l)]).ToList();
                    var modified = scope.Any(k => now.TryGetValue((k, f, l), out var held)
                                                  && (!_baselineCells.TryGetValue((k, f, l), out var was) || !string.Equals(was, held.State, StringComparison.Ordinal)));
                    var distinct = usual != null && !string.Equals(Shown(f, l), usual, StringComparison.Ordinal); // T6 ui (correction 4)
                    var manual = holders.Any(h => h.Manual);
                    var states = new List<string>();
                    if (onFloor) states.Add("en el piso, sin larguero");
                    else if (SidesState(sides) is { } oneSide) states.Add(oneSide); // I-78
                    if (hidden.Varies) states.Add("dibujar sus tarimas varía entre los fondos"); // ID2
                    else if (hidden.HasValue && hidden.Value) states.Add("sin tarimas en el dibujo");
                    if (modified) states.Add("modificada en el borrador");
                    else if (distinct) states.Add("distinta del resto");
                    if (manual) states.Add("con un valor manual");
                    if (holders.Any(h => h.Unused)) states.Add("con un largo manual que no cambia el dibujo");
                    states.AddRange(SafetyStates(tope, parrilla));
                    states.AddRange(SystemStates(f, l)); // I-76
                    var accessible = position + ": " + (varies ? "la tarima varía entre los fondos" : text) + (states.Count > 0 ? "; " + string.Join(", ", states) : string.Empty);
                    item.Set(text, detail, _showDetail, true, selected, selected && _primary == at[0], onFloor, varies, accessible, modified, distinct, manual);
                }
            }

            // The automatic values beside the manual ones, resolved once for the selection (the cells and their fronts).
            _automatic = _editor.AutomaticValues(_selection, SelectedFronts);
            if (Merge(ref _cellFields, BuildCellFields(), nameof(CellFields)))
            {
                _palletFields = _cellFields.Where(f => new[] { "cFront", "cHeight", "cCount", "cDrawPallets" }.Contains(KeyOf(f))).ToList();
                // I-75: the back larguero goes in the group of the larguero, beside the front one (the smoke found it built and never shown).
                _beamFields = _cellFields.Where(f => new[] { "cBeam", "cBackBeam", "cBeamSides", "cPeralte" }.Contains(KeyOf(f))).ToList(); // I-74 Lote 10 / Lote 23: each list has its variable under it
                _manualFields = _cellFields.Where(f => new[] { "cLength", "cClear" }.Contains(KeyOf(f))).ToList();
                OnPropertyChanged(nameof(PalletFields));
                OnPropertyChanged(nameof(BeamFields));
                OnPropertyChanged(nameof(ManualFields));
            }

            MergeFields(ref _frontFields, BuildFrontFields(), nameof(FrontFields));
            MergeFields(ref _segmentLinkFields, BuildSegmentLinks(), nameof(SegmentLinkFields)); // I-74 Lote 10
            OnPropertyChanged(nameof(HasSegmentLinkFields));
            _topeLink = BuildSafetyCellLink("cTopeLink", SelectiveElementMeasures.TopeCell); // I-74 Lote 09 (ADR-0062): beside each box
            _parrillaLink = BuildSafetyCellLink("cParrillaLink", SelectiveElementMeasures.ParrillaCell);
            RefreshSystemChoices(); // I-76: the section «Plantilla» of the inspector
            _postHeights = BuildPostHeights();
            foreach (var option in _scopes)
            {
                var label = option.Value == (int)SelectiveEditScope.Cell && _scope == SelectiveEditScope.Cell && _selection.Count > 1
                    ? "Celdas (" + _selection.Count.ToString(CultureInfo.InvariantCulture) + ")"
                    : option.Value == (int)SelectiveEditScope.Cell ? "Celda" : option.Label;
                option.Set(label, option.Value == (int)_scope);
            }

            RaiseFloorBeam();
            RaiseSafetyCellLinks();
            OnPropertyChanged(nameof(PostHeights));
            OnPropertyChanged(nameof(SelectedPositions));
            OnPropertyChanged(nameof(SelectedFronts));
            OnPropertyChanged(nameof(SelectedLevels));
            OnPropertyChanged(nameof(PrimaryPosition));
            OnPropertyChanged(nameof(Scope));
            OnPropertyChanged(nameof(InspectorTitle));
            OnPropertyChanged(nameof(TargetText));
            OnPropertyChanged(nameof(InspectorNote));
            OnPropertyChanged(nameof(BeamSummary));
            OnPropertyChanged(nameof(ManualSummary));
            OnPropertyChanged(nameof(FrontTitle));
            OnPropertyChanged(nameof(FrontSummary));
            OnSafetyChanged(); // «Extremos y seguridad» (entrega 2): T/P of the selection and the table by post
            RebuildSegments();
        }

        // The tramos of the inspector follow the front and the scope; while they are being written (not applied yet) a recomposition of
        // another value keeps them. Another front, or other fondos of the view, read them again from the draft: tramos written and not
        // applied are dropped, and the gesture says so in the line of messages (S-21).
        private void RebuildSegments(bool announceDrop = true)
        {
            var front = SegmentFront;
            var key = front.HasValue ? (front.Value, _editor.FondoScope) : ((int, int?)?)null;
            if (key != _segmentKey)
            {
                if (announceDrop && _segmentsPending && _segmentKey.HasValue)
                {
                    _droppedSegments = "Los tramos sin aplicar de F" + (_segmentKey.Value.Front + 1).ToString(CultureInfo.InvariantCulture)
                                       + " se descartaron: se eligió otro frente u otros fondos de la vista.";
                }

                _segmentKey = key;
                ReplaceSegmentRows(front.HasValue ? RowsOf(StoredSegments(front.Value, _editor.FondoScope)) : new List<SelectiveSegmentRow>());
                _segmentError = string.Empty;
                _segmentHint = string.Empty; // T4 ins
                RefreshDirty();
            }
            else if (key.HasValue && !_segmentsPending)
            {
                // I-74 Lote 10: with nothing written and not applied, the rows show the tramos as they are now, also when a variable
                // changed them (the pending state is still the one measured before this change).
                var stored = RowsOf(StoredSegments(_segmentKey.Value.Front, _segmentKey.Value.Scope));
                if (!string.Equals(RowsKey(_segmentRows), RowsKey(stored), StringComparison.Ordinal)) ReplaceSegmentRows(stored);
            }

            RaiseSegments();
        }

        // The rows of the inspector are replaced as a whole; a keystroke in one of them measures again whether they are pending.
        private void ReplaceSegmentRows(List<SelectiveSegmentRow> rows)
        {
            foreach (var row in _segmentRows) row.PropertyChanged -= OnSegmentRowChanged;
            _segmentRows = rows ?? new List<SelectiveSegmentRow>();
            foreach (var row in _segmentRows) row.PropertyChanged += OnSegmentRowChanged;
            UpdateRestText();
        }

        private void OnSegmentRowChanged(object sender, System.ComponentModel.PropertyChangedEventArgs e)
        {
            if (e.PropertyName == nameof(SelectiveSegmentRow.RestText)) return;
            UpdateRestText();
            RefreshDirty();
            OnPropertyChanged(nameof(HasPendingSegments));
            OnPropertyChanged(nameof(CanDiscardSegments));
            SegmentGesture(string.Empty); // T4 ins: a length or «con largueros» written; the strip and the fit follow
            RaiseSegmentsIns();
        }

        // «(resto) ≈ n in» of the calculated tramo (the approved draft): the width of the front less the lengths written; T4 ins (DG-10):
        // and less what the intermediate posts take, as the resolver draws it (RestTextOf).
        private void UpdateRestText()
        {
            var rest = _segmentRows.LastOrDefault(r => r.IsRest);
            if (rest == null) return;
            rest.RestText = RestTextOf();
        }

        private void RaiseSegments()
        {
            OnPropertyChanged(nameof(SegmentFront));
            OnPropertyChanged(nameof(SegmentRows));
            OnPropertyChanged(nameof(HasSegmentRows));
            OnPropertyChanged(nameof(CanEditSegments));
            OnPropertyChanged(nameof(CanStartSegments));
            OnPropertyChanged(nameof(CanChangeSegments));
            OnPropertyChanged(nameof(HasPendingSegments));
            OnPropertyChanged(nameof(CanDiscardSegments));
            OnPropertyChanged(nameof(SegmentNote));
            OnPropertyChanged(nameof(SegmentError));
            RaiseSegmentsIns(); // T4 ins
        }

        private void SetSegmentError(string text)
        {
            _segmentError = text ?? string.Empty;
            OnPropertyChanged(nameof(SegmentError));
        }

        // The tramos of the front in the first fondo of that scope that has it (when the fondos differ, the note says so).
        private IReadOnlyList<SelectiveSegment> StoredSegments(int front, int? scope)
            => (scope is int fondo ? new[] { fondo } : Enumerable.Range(0, _editor.FondoCount))
                   .Select(k => _editor.Front(k, front)).FirstOrDefault(f => f != null)?.Segments
               ?? (IReadOnlyList<SelectiveSegment>)Array.Empty<SelectiveSegment>();

        // The rows as the inspector shows them: a length with up to three decimals (or the text as written, when it is not one), and
        // whether the tramo carries largueros.
        private static string RowsKey(IEnumerable<SelectiveSegmentRow> rows)
            => string.Join(";", rows.Select(row =>
            {
                var text = (row.LengthText ?? string.Empty).Trim();
                var length = row.IsRest ? "resto" : UiSupport.TryNum(text, out var value) && value > 0.0 ? Num(value) : text;
                return length + (row.Loaded ? "+" : "-");
            }));

        private List<SelectiveSegment> PendingSegments()
        {
            var list = new List<SelectiveSegment>();
            foreach (var row in _segmentRows)
            {
                var length = !row.IsRest && UiSupport.TryNum(row.LengthText, out var value) && value > 0.0 ? value : 0.0;
                list.Add(new SelectiveSegment { Length = length, Loaded = row.Loaded });
            }

            return list;
        }

        // The row marked «Se calcula» (I-72 A-12); -1 with no rows.
        private int CalculatedRow => _segmentRows.FindIndex(r => r.IsRest);

        // The rows of the tramos as they are stored: the calculated one is the one the resolver reads (I-72 A-12: the only one with no
        // written length, or the last one).
        private static List<SelectiveSegmentRow> RowsOf(IReadOnlyList<SelectiveSegment> segments)
            => RowsOf(segments, SelectiveMedioFrente.CalculatedIndex(segments));

        // The rows of the tramos with the calculated one of the inspector, which is kept while they are written (the last one when it is
        // not known).
        private static List<SelectiveSegmentRow> RowsOf(IReadOnlyList<SelectiveSegment> segments, int calculated)
        {
            if (calculated < 0 || calculated >= segments.Count) calculated = segments.Count - 1;
            var rows = new List<SelectiveSegmentRow>();
            for (var i = 0; i < segments.Count; i++)
            {
                var rest = i == calculated;
                rows.Add(new SelectiveSegmentRow(i, rest, rest || !(segments[i].Length > 0.0) ? string.Empty : Num(segments[i].Length), segments[i].Loaded));
            }

            return rows;
        }

        private static string SegmentsKey(IReadOnlyList<SelectiveSegment> segments)
            => string.Join(";", (segments ?? Array.Empty<SelectiveSegment>()).Select(s => s.Length.ToString("R", CultureInfo.InvariantCulture) + (s.Loaded ? "+" : "-")));

        private static string KeyOf(object item) => item switch
        {
            DynamicFieldItem field => field.Key,
            SelectiveChoiceItem choice => choice.Key,
            SelectiveLinkedFieldItem linked => linked.Key, // I-74: the same item for the life of the editor, refreshed where it is built
            _ => null,
        };

        // True when the list was replaced (its fields changed), false when its items were refreshed in place.
        private bool Merge(ref IReadOnlyList<object> current, IReadOnlyList<object> next, string propertyName)
        {
            var same = current.Count == next.Count;
            for (var i = 0; same && i < current.Count; i++)
                same = current[i].GetType() == next[i].GetType() && string.Equals(KeyOf(current[i]), KeyOf(next[i]), StringComparison.Ordinal);

            if (same)
            {
                for (var i = 0; i < current.Count; i++)
                {
                    if (current[i] is DynamicFieldItem field) field.Refresh((DynamicFieldItem)next[i]);
                    else if (current[i] is SelectiveChoiceItem choice) choice.Refresh((SelectiveChoiceItem)next[i]);
                }

                return false;
            }

            current = next;
            OnPropertyChanged(propertyName);
            return true;
        }

        // The rows of «Fondos» are refreshed in place while the fondos are the same; another count of fondos gives new rows.
        private void MergeFondoRows(IReadOnlyList<SelectiveFondoRow> next)
        {
            if (_fondoRows.Count == next.Count)
            {
                for (var i = 0; i < next.Count; i++) _fondoRows[i].Refresh(next[i]);
                return;
            }

            foreach (var row in _fondoRows) row.Follow(false);
            foreach (var row in next) row.Follow(true);
            _fondoRows = next;
            OnPropertyChanged(nameof(FondoRows));
            OnPropertyChanged(nameof(SeparatorFields));
        }

        private void MergeFields(ref IReadOnlyList<DynamicFieldItem> current, IReadOnlyList<DynamicFieldItem> next, string propertyName)
        {
            if (current.Select(f => (f.Key, f.GetType())).SequenceEqual(next.Select(f => (f.Key, f.GetType()))))
            {
                for (var i = 0; i < current.Count; i++) current[i].Refresh(next[i]);
                return;
            }

            current = next;
            OnPropertyChanged(propertyName);
        }

        private void MergePosts(IReadOnlyList<SelectivePostRow> next)
        {
            // I-74 Lote 11 (revisión independiente): a railing that becomes linkable or stops being it (another type of cabecera, a fondo that
            // reaches the post or no more) is another kind of field: the rows are replaced, as when the posts are not as many.
            if (_postRows.Count == next.Count && _postRows.Zip(next, SameFields).All(same => same))
            {
                for (var i = 0; i < next.Count; i++) _postRows[i].Refresh(next[i]);
                return;
            }

            _postRows = next;
            OnPropertyChanged(nameof(PostRows));
        }

        private static bool SameFields(SelectivePostRow now, SelectivePostRow next)
            => now.Field?.GetType() == next.Field?.GetType() && now.FrontRailing?.GetType() == next.FrontRailing?.GetType()
               && now.BackRailing?.GetType() == next.BackRailing?.GetType();

        // ------------------------------------------------------------------ internals: the fields

        // «Lo esencial» of the approved draft: the WHOLE rack, in every fondo, whatever the fondos of the view are (WholeRack: the same write
        // as «Todo» of the matrix with «Todos los fondos»). The holguras governed by a project variable or a formula are read only, with
        // their effective value and the reason, and with no «=» (decision 12).
        private IReadOnlyList<object> BuildEssentials()
        {
            var fondos = HasFondos;
            var fronts = _editor.WithinScope(null, () => _editor.ReadFondos(f => f.FrontCount));
            var depth = _editor.WithinScope(null, () => _editor.ReadFondos(f => f.PalletDepth));
            var all = _editor.WithinScope(null, _editor.ScopePositions);
            var allFronts = Enumerable.Range(0, _editor.WithinScope(null, () => _editor.ScopeFrontCount)).ToList();
            var levels = _editor.WithinScope(null, () => _editor.ReadFronts(allFronts, f => f.LevelCount));
            var width = _editor.WithinScope(null, () => _editor.ReadCells(all, c => c.Frente));
            var height = _editor.WithinScope(null, () => _editor.ReadCells(all, c => c.Alto));
            var count = _editor.WithinScope(null, () => _editor.ReadCells(all, c => c.PalletCount));
            var beam = _editor.WithinScope(null, () => BeamChoice("rBeam", all, onFloor: false, InWholeRack, BeamLink("rBeamLink", all, AllFondos, whole: true)));
            var peralte = _editor.WithinScope(null, () => PeralteChoice("rPeralte", all, onFloor: false, "Los que admite el larguero.", InWholeRack,
                PeralteLink("rPeralteLink", all, AllFondos, whole: true)));

            var list = new List<object>
            {
                // I-74 Lote 08 (ADR-0060): the counts, linkable in every element they write.
                Linkable(WholeInt("fronts", "Frentes (bahías)", fronts, fondos ? "En todos los fondos." : "Columnas de la matriz.",
                    "La cantidad de frentes debe ser un entero mayor o igual que 1.", v => _editor.SetFrontCount(v), "los frentes"),
                    SelectiveCountProperties.FondoFronts, AllFondos.Select(SelectivePlace.Fondo), whole: true),
                Linkable(WholeInt("rLevels", "Niveles", levels, "Cantidad; N1 es la tarima en el piso.",
                    "El número de niveles debe ser un entero mayor o igual que 1.", v => _editor.SetLevelCount(allFronts, v)),
                    SelectiveCountProperties.FrontLevels, FrontPlaces(allFronts, AllFondos), whole: true),
                new DynamicFieldItem("fondos", "Fondos", string.Empty, _editor.FondoCount.ToString(CultureInfo.InvariantCulture), "1 = sencillo; de 2 a 4, doble profundidad.", text =>
                {
                    if (!UiSupport.TryInt(text, out var value) || value < 1 || value > SelectiveRackDefaults.MaxDepthCount)
                        return "El número de fondos debe ser un entero de 1 a " + SelectiveRackDefaults.MaxDepthCount.ToString(CultureInfo.InvariantCulture) + ".";
                    return Apply(() => _editor.SetFondoCount(value), "los fondos");
                }, !CanEdit),
                Linkable(WholeInt("rCount", "Tarimas por nivel", count, "Lado a lado en cada nivel.",
                    "Las tarimas por nivel deben ser un entero mayor o igual que 1.", v => _editor.SetPalletCount(all, v)),
                    SelectiveElementMeasures.PalletCount, CellPlaces(all, AllFondos), whole: true), // I-74 Lote 08 (ADR-0060)
                Linkable(WholeNumber("rWidth", "Ancho", width, "Hoy «Frente tarima».", "El ancho de tarima debe ser un número mayor que cero.", v => _editor.SetPalletFront(all, v)),
                    SelectiveElementMeasures.PalletFront, CellPlaces(all, AllFondos), whole: true),
                Linkable(WholeNumber("rHeight", "Alto", height, string.Empty, "El alto de tarima debe ser un número mayor que cero.", v => _editor.SetPalletHeight(all, v)),
                    SelectiveElementMeasures.PalletHeight, CellPlaces(all, AllFondos), whole: true),
                Linkable(WholeNumber("depth", "Profundidad", depth, "Hoy «Fondo de tarima».", "La profundidad de tarima debe ser un número mayor que cero.", v => _editor.SetPalletDepth(v)),
                    SelectiveElementMeasures.PalletDepth, AllFondos.Select(SelectivePlace.Fondo)),
            };

            // With one fondo there is no table «Fondos»: the depth of the cabecera stays here, so a rack of one fondo can still have its own.
            if (!fondos)
            {
                var fondo = _editor.Fondo(0);
                var own = fondo?.CabeceraDepthOverride;
                list.Add(Linkable(new DynamicFieldItem("cabecera", "Profundidad de cabecera", "in", own.HasValue ? Num(own.Value) : string.Empty,
                    own.HasValue ? "Vacía = la de la tarima − 6 in." : "Auto: " + Num(fondo?.CabeceraDepth ?? 0.0) + " in (la de la tarima − 6 in).", text =>
                    {
                        if (string.IsNullOrWhiteSpace(text)) return Apply(() => _editor.SetCabeceraDepth(null));
                        if (!UiSupport.TryNum(text, out var value) || value <= 0.0) return "La profundidad de cabecera debe ser un número mayor que cero, o vacía.";
                        return Apply(() => _editor.SetCabeceraDepth(value));
                    }, !CanEdit), SelectiveElementMeasures.CabeceraDepth, new[] { SelectivePlace.Fondo(0) }));
            }

            list.Add(beam); // each one with the field of its variable (I-74 Lotes 07, 13 and 23)
            list.Add(peralte);
            list.AddRange(SystemCabeceraChoices.Rack(_editor.Catalog, _editor.HeaderConstruction, _editor.PostId, _editor.PostPeralte,
                (construction, profile) =>
                {
                    // I-74 (Proposal V5 §§4, 5.1 site 5; Lote 02, V3 §4.1): a text of a linkable field not confirmed stops the change, and
                    // the draft decides it with the rule «bindable only on a formed rack»; a refusal leaves the type of the rack, and the list
                    // shows it again.
                    var pending = LinkedPendingText;
                    if (pending != null)
                    {
                        Rebuild();
                        return pending;
                    }

                    RackHeaderTypeChange change = null;
                    var error = SayHeaderType(Apply(() => _editor.ChangeHeaderType(construction, profile, _headerTypes, out change)), change);
                    if (error != null && change == null) Rebuild();
                    return error;
                }, !CanEdit));
            PlaceRackChoiceLink(list, "headerConstruction", SelectiveChoiceProperties.HeaderType); // I-74 Lote 18
            PlaceRackChoiceLink(list, "post", SelectiveChoiceProperties.Post); // I-74 Lote 07 (ADR-0059): formed only
            // I-74 Lote 03 (Proposal V3 §4.1): the field of a rack row goes where one with its key is drawn; with no place, at the end.
            foreach (var field in _editor.RackFields)
            {
                if (_editor.IsYesNo(field.Property)) continue; // I-74 Lote 06: a yes/no is its box, with its field of the variable beside it
                if (_editor.IsChoice(field.Property)) continue; // I-74 Lote 07: a choice is its list, with its field under it (PlaceRackChoiceLink)
                if (field.Property == SelectiveNumberProperties.TextScale) continue; // I-74 Lote 08: where its literal is (BuildAnnotationFields)
                if (field.Property == SelectiveCountProperties.Fondos)
                {
                    // I-74 Lote 08: «Fondos» keeps its own field until there are variables to link it to.
                    var fondosAt = list.FindIndex(item => KeyOf(item) == field.Key);
                    if (fondosAt >= 0 && (_linkedItems.ContainsKey(field.Property) || _editor.IsLinked(field.Property))) list[fondosAt] = RackRowEssential(field);
                    continue;
                }

                var place = list.FindIndex(item => KeyOf(item) == field.Key);
                if (place < 0) list.Add(RackRowEssential(field));
                else list[place] = RackRowEssential(field);
            }

            return list;
        }

        // The table «Fondos» (two or more fondos; the approved draft): each row writes in its own fondo only.
        private IReadOnlyList<SelectiveFondoRow> BuildFondoRows()
        {
            if (!HasFondos) return Array.Empty<SelectiveFondoRow>();
            var separators = _editor.Separators;
            var rows = new List<SelectiveFondoRow>();
            for (var k = 0; k < _editor.FondoCount; k++)
            {
                var fondo = k;
                var data = _editor.Fondo(fondo);
                var name = "Fondo " + (fondo + 1).ToString(CultureInfo.InvariantCulture);
                var fronts = Linkable(new DynamicFieldItem("fondo" + fondo + "Fronts", name + ": frentes", string.Empty, data.FrontCount.ToString(CultureInfo.InvariantCulture), string.Empty, text =>
                {
                    if (!UiSupport.TryInt(text, out var value) || value < 1) return "La cantidad de frentes debe ser un entero mayor o igual que 1.";
                    return Apply(() => _editor.WithinScope(fondo, () => _editor.SetFrontCount(value)), "los frentes");
                }, !CanEdit), SelectiveCountProperties.FondoFronts, new[] { SelectivePlace.Fondo(fondo) }); // I-74 Lote 08 (ADR-0060)
                var depth = Linkable(new DynamicFieldItem("fondo" + fondo + "Depth", name + ": profundidad de tarima", "in", Num(data.PalletDepth), string.Empty, text =>
                {
                    if (!UiSupport.TryNum(text, out var value) || value <= 0.0) return "La profundidad de tarima debe ser un número mayor que cero.";
                    return Apply(() => _editor.WithinScope(fondo, () => _editor.SetPalletDepth(value)));
                }, !CanEdit), SelectiveElementMeasures.PalletDepth, new[] { SelectivePlace.Fondo(fondo) });
                var cabecera = Linkable(new DynamicFieldItem("fondo" + fondo + "Cabecera", name + ": profundidad de cabecera", "in",
                    data.CabeceraDepthOverride.HasValue ? Num(data.CabeceraDepthOverride.Value) : string.Empty,
                    data.CabeceraDepthOverride.HasValue ? string.Empty : "Auto: " + Num(data.CabeceraDepth), text =>
                    {
                        if (string.IsNullOrWhiteSpace(text)) return Apply(() => _editor.WithinScope(fondo, () => _editor.SetCabeceraDepth(null)));
                        if (!UiSupport.TryNum(text, out var value) || value <= 0.0) return "La profundidad de cabecera debe ser un número mayor que cero, o vacía.";
                        return Apply(() => _editor.WithinScope(fondo, () => _editor.SetCabeceraDepth(value)));
                    }, !CanEdit), SelectiveElementMeasures.CabeceraDepth, new[] { SelectivePlace.Fondo(fondo) });
                var separator = fondo < separators.Count
                    ? Linkable(Number("sep" + fondo.ToString(CultureInfo.InvariantCulture), name + ": separación al fondo siguiente", "in", separators[fondo], v => v > 0.0,
                        "La separación debe ser un número mayor que cero.", v => _editor.SetSeparator(fondo, v)), SelectiveElementMeasures.Separator, new[] { SelectivePlace.Separator(fondo) })
                    : null;
                rows.Add(new SelectiveFondoRow(fondo, fronts, depth, cabecera, separator));
            }

            return rows;
        }

        private IReadOnlyList<object> BuildAnnotationFields()
        {
            var list = AnnotationFieldsAsBuilt().ToList();
            PlaceRackChoiceLink(list, "dims", SelectiveChoiceProperties.Dimensions); // I-74 Lote 07 (ADR-0059)
            PlaceRackChoiceLink(list, "dimStyle", SelectiveChoiceProperties.DimensionStyle); // I-74 Lote 18

            // I-74 Lote 08 (ADR-0060): the scale is a rack row, and with variables its linkable field takes the place of the literal one, here;
            // without them it keeps the field of always, as «Fondos».
            if (_editor.RackFields.FirstOrDefault(field => field.Property == SelectiveNumberProperties.TextScale) is { } scale
                && (_linkedItems.ContainsKey(scale.Property) || _editor.IsLinked(scale.Property)))
            {
                var place = list.FindIndex(item => KeyOf(item) == scale.Key);
                if (place >= 0) list[place] = RackRowEssential(scale);
            }

            return list;
        }

        private IReadOnlyList<object> AnnotationFieldsAsBuilt() => new object[]
        {
            // T5 pp: «Peralte del poste» is in «Lo esencial» › «Peralte de poste» now (RackPeralteEssential), seen without unfolding this expander.
            Number("scale", "Escala de texto", string.Empty, _editor.AnnotationScale, v => v > 0.0, "La escala de texto debe ser mayor que cero.", v =>
            {
                _editor.AnnotationScale = v;
                return Done;
            }, "1 = texto de 6 in. Un valor no válido se marca; ya no pasa a 1 sin avisar."),
            new SelectiveChoiceItem("dims", "Cotas", DimensionDetails.Select(d => new SelectiveChoiceOption(d.Detail.ToString(), d.Label)).ToList(),
                _editor.Dimensions.ToString(), string.Empty, value =>
                {
                    if (!Enum.TryParse<DimensionDetail>(value, out var detail)) return "Elige el detalle de las cotas.";
                    if (_editor.IsLinked(SelectiveChoiceProperties.Dimensions)) return GovernedListText; // I-74 Lote 07: its variable governs it
                    return Apply(() =>
                    {
                        _editor.Dimensions = detail;
                        return Done;
                    });
                }, !CanEdit),
            // S-27 (M-10): the styles of the drawing, as the list of the classic editor: «(Automático)» first, and the style the rack was opened
            // with kept even when the drawing does not have it, so it is written back as it was read.
            new SelectiveChoiceItem("dimStyle", "Estilo de cota", StyleOptions(), NamedStyle(_editor.DimensionStyle) ?? AutomaticStyle,
                "O un estilo del dibujo: la ventana siempre los lee.",
                value => _editor.IsLinked(SelectiveChoiceProperties.DimensionStyle) ? GovernedListText // I-74 Lote 18: its variable governs it
                    : Apply(() =>
                    {
                        _editor.DimensionStyle = value == AutomaticStyle ? null : value;
                        return Done;
                    }), !CanEdit),
        };

        // «(Automático)», the styles of the drawing, then the style the rack opened with and the current one, when the drawing lacks them.
        private IReadOnlyList<SelectiveChoiceOption> StyleOptions()
        {
            var names = new List<string> { AutomaticStyle };
            foreach (var name in _drawingStyles.Concat(new[] { _loadedStyle, NamedStyle(_editor.DimensionStyle) }))
            {
                if (!string.IsNullOrEmpty(name) && !names.Contains(name, StringComparer.Ordinal)) names.Add(name);
            }

            return names.Select(name => new SelectiveChoiceOption(name, name)).ToList();
        }

        // A style with a name, trimmed; null for the automatic one (blank or «(Automático)»), as the draft writes it.
        private static string NamedStyle(string style) => DrawingDimensionStyles.Named(style);

        // The inspector of the cells: the pallet, the larguero and its peralte (only those the catalog allows for the larguero of every cell,
        // as the list of the classic editor), and the manual values.
        private IReadOnlyList<object> BuildCellFields()
        {
            var cells = _selection.ToList();

            // S-23 (M-07): the whole selection is N1 on the floor, with no larguero in any fondo of the view; the larguero, its peralte and the
            // clear are not drawn there, so they are not offered, with the texts of the approved draft. What they hold is kept.
            var onFloor = cells.Count > 0 && cells.All(p => HasNoLarguero(p.FrontIndex, p.LevelIndex));

            // «Automático: …» (the approved draft): the length the larguero of those cells would have with their manual length emptied.
            var automatic = _automatic.BeamLengths;
            var length = _editor.ReadCells(cells, c => c.BeamLength);
            var lengthHint = length.Varies
                ? Varies
                : (length.HasValue && length.Value.HasValue
                      ? "Vacío = automático" + (automatic.Count == 1 ? " (" + Num(automatic[0]) + " in)" : string.Empty) + "."
                      : "Automático" + (automatic.Count == 1 ? ": " + Num(automatic[0]) + " in" : string.Empty) + ".")
                  + WidthRule(cells, length.HasValue && length.Value.HasValue);

            DynamicFieldItem OfCells(DynamicFieldItem field, PropertyId measure) => Linkable(field, measure, CellPlaces(cells, _editor.ScopeFondos));
            return new object[]
            {
                OfCells(CellNumber("cFront", "Ancho de tarima", "in", cells, c => c.Frente, (p, v) => _editor.SetPalletFront(p, v), "El ancho de tarima debe ser un número mayor que cero."),
                    SelectiveElementMeasures.PalletFront),
                OfCells(CellNumber("cHeight", "Alto de tarima", "in", cells, c => c.Alto, (p, v) => _editor.SetPalletHeight(p, v), "El alto de tarima debe ser un número mayor que cero."),
                    SelectiveElementMeasures.PalletHeight),
                OfCells(CellInt("cCount", "Tarimas por nivel", cells), SelectiveElementMeasures.PalletCount), // I-74 Lote 08 (ADR-0060)
                // I-74 Lotes 07, 12 and 13: no field without variables, and where N1 is on the floor and has no larguero (revisión única, hallazgo 7)
                // I-78: each side says «Ninguno» when it has no larguero, and then there is none for a variable to choose
                CellBeamChoice("cBeam", cells, onFloor, onFloor || LacksSide(cells, SelectiveBeamSides.Back, _editor.GovernedBeams)
                    ? null : BeamLink("cBeamLink", cells, _editor.ScopeFondos, whole: false)),
                BackBeamChoice("cBackBeam", cells, onFloor, onFloor || LacksSide(cells, SelectiveBeamSides.Front, _editor.GovernedBackBeams)
                    ? null : BackBeamLink("cBackBeamLink", cells, _editor.ScopeFondos)),
                onFloor || !OffersBeamSides(cells) ? null : BeamSidesChoice("cBeamSides", cells, BeamSidesLink("cBeamSidesLink", cells, _editor.ScopeFondos)),
                PeralteChoice("cPeralte", cells, onFloor, string.Empty, write => write(), onFloor ? null : PeralteLink("cPeralteLink", cells, _editor.ScopeFondos, whole: false)),
                OfCells(CellOptional("cLength", "Largo de larguero", cells, c => c.BeamLength, (p, v) => _editor.SetBeamLengthOverride(p, v),
                    "El largo del larguero debe ser un número mayor que cero, o vacío para automático.", hint: lengthHint), SelectiveElementMeasures.BeamLength),
                OfCells(CellOptional("cClear", "Claro debajo", cells, c => c.Clear, (p, v) => _editor.SetClearOverride(p, v),
                    "El claro debe ser un número mayor que cero, o vacío para automático.", onFloor ? NotInN1Text : null,
                    "Vacío = automático. Hasta el larguero de abajo (en N2, desde el piso); al troquel de 2 in."), SelectiveElementMeasures.Clear),
                PalletsDrawnChoice("cDrawPallets", cells), // ID2: shown in the group of the pallet
            }.Where(item => item != null).ToList();
        }

        // ID2: whether the drawing shows the pallets of those cells. It only says which ones; «Mostrar tarimas» of the rack turns them all on or off.
        private SelectiveChoiceItem PalletsDrawnChoice(string key, IReadOnlyList<SelectiveMatrixPosition> cells)
        {
            var hidden = _editor.ReadCells(cells, c => c.HidePallets);
            var options = new[] { new SelectiveChoiceOption(PalletsDrawnValue, "Sí"), new SelectiveChoiceOption(PalletsHiddenValue, "No") };
            return new SelectiveChoiceItem(key, "Dibujar tarimas", options, !hidden.HasValue ? null : hidden.Value ? PalletsHiddenValue : PalletsDrawnValue,
                hidden.Varies ? Varies : _editor.DrawPallets ? PalletsDrawnHint : PalletsOffHint,
                value => Apply(() => _editor.SetPalletsDrawn(cells, value != PalletsHiddenValue)), !CanEdit || hidden.Count == 0);
        }

        internal const string PalletsDrawnValue = "si";
        internal const string PalletsHiddenValue = "no";
        internal const string PalletsDrawnHint = "«No» deja libre esa posición en el dibujo (p. ej., un puente). No cambia el BOM ni las medidas.";
        internal const string PalletsOffHint = "Se verá al marcar «Mostrar tarimas» del rack. No cambia el BOM ni las medidas.";

        // Who fixes the width of the fronts of those cells (M-02 of the review of the polish): the widest level of the front in the width master
        // (SelectiveDraftEditor.WidthMasterFondo, the fondo with the most fronts). In another fondo the master governs: a manual length there is
        // kept and written, but it does not change the drawing, and the hint says so instead of «El mayor del frente fija su ancho».
        private string WidthRule(IReadOnlyList<SelectiveMatrixPosition> cells, bool manual)
        {
            var master = _editor.WidthMasterFondo;
            var reached = _editor.ScopeFondos.Where(k => cells.Any(p => p.LevelIndex >= 0 && p.LevelIndex < _editor.LevelCount(k, p.FrontIndex))).ToList();
            var others = reached.Where(k => k != master).ToList();
            if (others.Count == 0) return " El mayor del frente fija su ancho.";
            var masterName = "fondo " + (master + 1).ToString(CultureInfo.InvariantCulture) + " (el maestro, el de más frentes)";
            if (!reached.Contains(master))
                return " En " + FondoList(others) + " manda el ancho del " + masterName + (manual ? ": este largo no cambia el dibujo." : ".");
            return " Manda el mayor del frente en el " + masterName + (manual ? "; en " + FondoList(others) + " el largo manual no cambia el dibujo." : ".");
        }

        // The larguero of those cells, over the fondos of the scope; the write goes through «through» (the scope of the field).
        private SelectiveChoiceItem BeamChoice(string key, IReadOnlyList<SelectiveMatrixPosition> cells, bool onFloor, Func<Func<SelectiveDraftEdit>, SelectiveDraftEdit> through,
            DynamicFieldItem variable)
        {
            var beam = _editor.ReadCells(cells, c => c.BeamId?.Trim(), StringComparer.OrdinalIgnoreCase);
            var beamOptions = _editor.BeamChoices.Select(b => new SelectiveChoiceOption(b.Id.Trim(), Label(b.Label, b.Id))).ToList();
            var known = beam.HasValue ? beamOptions.FirstOrDefault(o => string.Equals(o.Value, beam.Value, StringComparison.OrdinalIgnoreCase))?.Value : null;
            var governed = variable == null && _editor.GovernedBeams(cells) > 0; // I-74 Lote 07: a variable of the list «Larguero» governs it
            return new SelectiveChoiceItem(key, "Larguero", beamOptions, known, onFloor ? NoBeamText : governed ? GovernedListText : beam.Varies ? Varies : string.Empty,
                value => Apply(() => through(() => _editor.SetBeam(cells, value))), !CanEdit || beam.Count == 0 || onFloor || governed).WithVariable(variable);
        }

        // I-78: the front larguero of the cells of the matrix: the list of the rack and, before it, «Ninguno», a level with the larguero only behind.
        private SelectiveChoiceItem CellBeamChoice(string key, IReadOnlyList<SelectiveMatrixPosition> cells, bool onFloor, DynamicFieldItem variable)
        {
            var beam = _editor.ReadCells(BeamCells(cells), c => c.BeamSides == SelectiveBeamSides.Back ? NoBeamValue : c.BeamId?.Trim(), StringComparer.OrdinalIgnoreCase);
            var options = new List<SelectiveChoiceOption> { new SelectiveChoiceOption(NoBeamValue, NoBeamOptionText) };
            options.AddRange(_editor.BeamChoices.Select(b => new SelectiveChoiceOption(b.Id.Trim(), Label(b.Label, b.Id))));
            var known = beam.HasValue ? options.FirstOrDefault(o => string.Equals(o.Value, beam.Value, StringComparison.OrdinalIgnoreCase))?.Value : null;
            var governed = variable == null && _editor.GovernedBeams(cells) > 0; // I-74 Lote 07: a variable of the list «Larguero» governs it
            return new SelectiveChoiceItem(key, "Larguero", options, known,
                onFloor ? NoBeamText : governed ? GovernedListText : beam.Varies ? Varies : known == NoBeamValue ? NoFrontBeamHint : string.Empty,
                value => Apply(() => value == NoBeamValue ? _editor.RemoveFrontBeam(cells) : _editor.SetFrontBeam(cells, value)),
                !CanEdit || beam.Count == 0 || onFloor || governed).WithVariable(variable);
        }

        // I-75: the BACK larguero of those cells (the one on the back posts). «Igual que el delantero» is a cell that never named one, and the
        // choice that clears it; a choice item ignores an empty value, so it travels as its own sentinel. It shares the troquel, the length
        // and the peralte of the front one. I-78: «Ninguno» is a level with the larguero only in front; a cell with none in front has no
        // «delantero» to follow, so its list names the larguero of the level.
        private SelectiveChoiceItem BackBeamChoice(string key, IReadOnlyList<SelectiveMatrixPosition> cells, bool onFloor, DynamicFieldItem variable)
        {
            var read = BeamCells(cells);
            var back = _editor.ReadCells(read,
                c => c.BeamSides == SelectiveBeamSides.Front ? NoBeamValue
                    : !string.IsNullOrWhiteSpace(c.BackBeamId) ? c.BackBeamId.Trim()
                    : c.BeamSides == SelectiveBeamSides.Back ? c.BeamId?.Trim() : SameAsFrontValue, StringComparer.OrdinalIgnoreCase);
            var sides = _editor.ReadCells(read, c => c.BeamSides);
            var options = new List<SelectiveChoiceOption>();
            if (!sides.HasValue || sides.Value != SelectiveBeamSides.Back) options.Add(new SelectiveChoiceOption(SameAsFrontValue, SameAsFrontText));
            options.Add(new SelectiveChoiceOption(NoBeamValue, NoBeamOptionText));
            options.AddRange(_editor.BeamChoices.Select(b => new SelectiveChoiceOption(b.Id.Trim(), Label(b.Label, b.Id))));
            var known = back.HasValue ? options.FirstOrDefault(o => string.Equals(o.Value, back.Value, StringComparison.OrdinalIgnoreCase))?.Value : null;
            var governed = variable == null && _editor.GovernedBackBeams(cells) > 0; // I-74 Lote 12: a variable of the list «Larguero» governs it
            return new SelectiveChoiceItem(key, "Larguero trasero", options, known,
                onFloor ? NoBeamText : governed ? GovernedListText : back.Varies ? Varies : known == NoBeamValue ? NoBackBeamHint
                    : "El de los postes de atrás (lado derecho); mismo troquel, largo y peralte.",
                value => Apply(() => value == NoBeamValue ? _editor.RemoveBackBeam(cells) : _editor.SetBackBeam(cells, value == SameAsFrontValue ? null : value)),
                !CanEdit || back.Count == 0 || onFloor || governed)
                .WithVariable(variable);
        }

        private const string SameAsFrontValue = "=";
        private const string SameAsFrontText = "Igual que el delantero";

        // I-78: the option of the two lists for a side with no larguero, and what each one says under it.
        internal const string NoBeamValue = "-";
        internal const string NoBeamOptionText = "Ninguno";
        internal const string NoFrontBeamHint = "Sin larguero en el lado izquierdo (adelante): el nivel no lleva tarima, parrilla ni tope.";
        internal const string NoBackBeamHint = "Sin larguero en el lado derecho (atrás): el nivel no lleva tarima, parrilla ni tope.";

        // I-78: the cells whose sides the two lists read. N1 on the floor has no larguero and «Ninguno» does not write it, so beside a level with
        // one side it is left out (else that level would say «Varía»); with both sides everywhere the lists read every cell, as always.
        private IReadOnlyList<SelectiveMatrixPosition> BeamCells(IReadOnlyList<SelectiveMatrixPosition> cells)
        {
            var carrying = cells.Where(p => !HasNoLarguero(p.FrontIndex, p.LevelIndex)).ToList();
            var sides = _editor.ReadCells(carrying, c => c.BeamSides);
            return sides.Varies || (sides.HasValue && sides.Value != SelectiveBeamSides.Both) ? carrying : cells;
        }

        // I-78: some of those cells has no larguero on one side, and no variable chooses it: there is none to link there.
        private bool LacksSide(IReadOnlyList<SelectiveMatrixPosition> cells, SelectiveBeamSides other, Func<IEnumerable<SelectiveMatrixPosition>, int> governed)
        {
            var lacks = _editor.ReadCells(BeamCells(cells), c => c.BeamSides == other);
            return (lacks.Varies || (lacks.HasValue && lacks.Value)) && governed(cells) == 0;
        }

        // I-78: the sides of a level are chosen by hand with «Ninguno»; their own list is only for a variable of «Lados del larguero», so it is
        // there when the drawing has one, or when one already governs a cell.
        private bool OffersBeamSides(IReadOnlyList<SelectiveMatrixPosition> cells)
            => _editor.GovernedBeamSides(cells) > 0
               || (_elementOptions.TryGetValue(SelectiveChoiceProperties.BeamSides, out var options) && options.Options.Count > 0);

        // I-78: the sides of those cells that carry a larguero: both (what every cell had), only the front or only the back. A level with one side
        // holds no pallet, parrilla or tope; a whole level is one row of the matrix, chosen at once.
        private SelectiveChoiceItem BeamSidesChoice(string key, IReadOnlyList<SelectiveMatrixPosition> cells, DynamicFieldItem variable)
        {
            // N1 on the floor has no larguero, so the list neither writes nor reads it (SetBeamSides leaves it out too).
            var sides = _editor.ReadCells(cells.Where(p => !HasNoLarguero(p.FrontIndex, p.LevelIndex)).ToList(), c => c.BeamSides.ToString(), StringComparer.Ordinal);
            var options = SelectiveBeamSidesOptions.Options.Select(o => new SelectiveChoiceOption(o.Text, o.Label)).ToList();
            var known = sides.HasValue ? options.FirstOrDefault(o => string.Equals(o.Value, sides.Value, StringComparison.Ordinal))?.Value : null;
            var governed = variable == null && _editor.GovernedBeamSides(cells) > 0;
            return new SelectiveChoiceItem(key, "Lados del larguero", options, known,
                governed ? GovernedListText : sides.Varies ? Varies : BeamSidesHint,
                value => Apply(() => _editor.SetBeamSides(cells, Enum.TryParse<SelectiveBeamSides>(value, out var chosen) ? chosen : (SelectiveBeamSides)(-1))),
                !CanEdit || sides.Count == 0 || governed)
                .WithVariable(variable);
        }

        /// <summary>I-78: what the list «Lados del larguero» says under it.</summary>
        public const string BeamSidesHint = "Con un solo lado el nivel no lleva tarima, parrilla ni tope (p. ej., el piso de un mezzanine).";

        // I-78: « · solo izq.» or « · solo der.» in the detail of a cell of the matrix, the words of the two frontals of a fondo; nothing with both sides.
        private static string SidesMark(SelectiveScopedValue<SelectiveBeamSides> sides)
            => sides.Count == 0 ? string.Empty
                : sides.Varies ? " · lados?"
                : sides.Value == SelectiveBeamSides.Front ? " · solo izq."
                : sides.Value == SelectiveBeamSides.Back ? " · solo der."
                : string.Empty;

        // I-78: the state the reader of the screen hears of a cell with the larguero on one side; null with both.
        private static string SidesState(SelectiveScopedValue<SelectiveBeamSides> sides)
            => sides.Count == 0 ? null
                : sides.Varies ? "los lados del larguero varían entre los fondos"
                : sides.Value == SelectiveBeamSides.Front ? "larguero solo en el lado izquierdo"
                : sides.Value == SelectiveBeamSides.Back ? "larguero solo en el lado derecho"
                : null;

        // The peralte of the larguero of those cells: only those the catalog allows for the larguero of every cell, as the classic list.
        private SelectiveChoiceItem PeralteChoice(string key, IReadOnlyList<SelectiveMatrixPosition> cells, bool onFloor, string hint,
            Func<Func<SelectiveDraftEdit>, SelectiveDraftEdit> through, DynamicFieldItem variable)
        {
            var beams = _editor.ScopeFondos
                .SelectMany(k => cells.Select(p => _editor.Cell(k, p.FrontIndex, p.LevelIndex)))
                .Where(c => c != null)
                .SelectMany(c => string.IsNullOrWhiteSpace(c.BackBeamId) ? new[] { c.BeamId } : new[] { c.BeamId, c.BackBeamId }) // I-75: the back one too
                .Select(id => id?.Trim() ?? string.Empty)
                .Distinct(StringComparer.OrdinalIgnoreCase)
                .ToList();
            IEnumerable<string> allowed = null;
            foreach (var id in beams)
            {
                var peraltes = _editor.BeamPeraltes(id).Select(Num).ToList();
                allowed = allowed == null ? peraltes : allowed.Intersect(peraltes, StringComparer.Ordinal).ToList();
            }

            var peralteOptions = (allowed ?? Enumerable.Empty<string>()).Select(p => new SelectiveChoiceOption(p, p + " in")).ToList();
            var peralte = _editor.ReadCells(cells, c => c.BeamPeralte);
            var governed = variable == null && _editor.GovernedPeraltes(cells) > 0; // I-74 Lote 13: a variable governs it
            return new SelectiveChoiceItem(key, "Peralte del larguero", peralteOptions, peralte.HasValue ? Num(peralte.Value) : null,
                onFloor ? NoBeamText : governed ? GovernedPeralteText
                    : peralte.Varies ? Varies : peralteOptions.Count == 0 ? "El catálogo no tiene un peralte común para estos largueros." : hint,
                value =>
                {
                    if (!UiSupport.TryNum(value, out var chosen)) return "Elige un peralte del catálogo.";
                    return Apply(() => through(() => _editor.SetBeamPeralte(cells, chosen)));
                }, !CanEdit || peralte.Count == 0 || peralteOptions.Count == 0 || onFloor || governed).WithVariable(variable);
        }

        // A write of the «Rack» tab: the whole rack, in every fondo, whatever the fondos of the view are (the same write as «Todo» of the
        // matrix with «Todos los fondos»). Every cell or front that exists is written, so nothing is «omitted» to say.
        private SelectiveDraftEdit InWholeRack(Func<SelectiveDraftEdit> write)
        {
            var edit = _editor.WithinScope(null, write) ?? Done;
            return edit.Refused ? edit : edit with { Omitted = 0 };
        }

        // The inspector of the fronts that the selection touches, in the fondos of the scope.
        private IReadOnlyList<DynamicFieldItem> BuildFrontFields()
        {
            var fronts = SelectedFronts;
            var levels = _editor.ReadFronts(fronts, f => f.LevelCount);
            var floor = _editor.ReadFronts(fronts, f => f.FloorBeam);
            var rise = _editor.ReadFronts(fronts, f => f.FloorBeamRise);
            var height = _editor.ReadFronts(fronts, f => f.HeightOverride);
            var anyFloor = floor.Varies || (floor.HasValue && floor.Value);

            // «Calculada: …» (the approved draft): the height those fronts would have with their manual height emptied. T4 seg, SD-14 of the
            // Owner («Quitarlo»): no «≈», the value is the one of the resolver.
            var calculated = _automatic.Heights;
            var heightHint = height.Varies
                ? Varies
                : (height.HasValue && height.Value.HasValue
                      ? "Vacía = calculada" + (calculated.Count == 1 ? " (" + Num(calculated[0]) + " in)" : string.Empty) + "."
                      : "Calculada" + (calculated.Count == 1 ? ": " + Num(calculated[0]) + " in" : string.Empty) + ".")
                  + " Manda en los dos postes del frente.";
            DynamicFieldItem OfFronts(DynamicFieldItem field, PropertyId measure) => Linkable(field, measure, FrontPlaces(fronts, _editor.ScopeFondos));
            _floorBeamLink = BuildFloorBeamLink(fronts); // I-74 Lote 06: beside the box, not in the list
            return new[]
            {
                OfFronts(new DynamicFieldItem("fLevels", "Niveles", string.Empty, levels.HasValue ? levels.Value.ToString(CultureInfo.InvariantCulture) : string.Empty,
                    levels.Varies ? Varies : "Cantidad exacta; N1 es el piso.", text =>
                    {
                        if (!UiSupport.TryInt(text, out var count) || count < 1) return "El número de niveles debe ser un entero mayor o igual que 1.";
                        return Apply(() => _editor.SetLevelCount(fronts, count));
                    }, !CanEdit || levels.Count == 0), SelectiveCountProperties.FrontLevels), // I-74 Lote 08 (ADR-0060)
                OfFronts(new DynamicFieldItem("fRise", "Elevación del larguero a piso", "in", rise.HasValue ? Num(rise.Value) : string.Empty,
                    rise.Varies ? Varies
                        : anyFloor ? "Sobre el primer troquel; un frente nuevo copia la del último."
                        : "Solo con «Larguero a piso».", text =>
                    {
                        if (!UiSupport.TryNum(text, out var value) || value < 0.0) return "La elevación del larguero a piso debe ser un número mayor o igual que cero.";
                        return Apply(() => _editor.SetFloorBeamRise(fronts, value));
                    }, !CanEdit || rise.Count == 0 || !anyFloor), SelectiveElementMeasures.FloorBeamRise),
                OfFronts(new DynamicFieldItem("fHeight", "Altura manual de cabecera", "in", height.HasValue && height.Value.HasValue ? Num(height.Value.Value) : string.Empty,
                    heightHint, text =>
                    {
                        if (string.IsNullOrWhiteSpace(text)) return Apply(() => _editor.SetHeightOverride(fronts, null));
                        if (!UiSupport.TryNum(text, out var value) || value <= 0.0) return "La altura manual debe ser un número mayor que cero, o vacía para calculada.";
                        return Apply(() => _editor.SetHeightOverride(fronts, value));
                    }, !CanEdit || height.Count == 0), SelectiveElementMeasures.HeaderHeight),
            };
        }

        // «Avanzado»: the own peralte of each post (empty = the one of the rack, the rule of the classic box), its height and its cabecera by
        // fondo (the table of the approved draft). The name of each box carries its post, so a reader of the screen tells them apart.
        private IReadOnlyList<SelectivePostRow> BuildPostRows()
        {
            var rows = new List<SelectivePostRow>();
            for (var p = 0; p < _editor.PostCount; p++)
            {
                var post = p;
                var own = _editor.PostPeralteOverride(post);
                var name = "P" + (post + 1).ToString(CultureInfo.InvariantCulture);
                var key = "post" + post.ToString(CultureInfo.InvariantCulture);
                // I-74 Lote 25 (ADR-0078): a template with a peralte of its own gives it to the line, and the field says so. A variable of
                // before stays, without effect while the template gives it, and can be unlinked (as the height of a Dinámico, Lote 16).
                var template = _editor.PeralteTemplateAt(post);
                var field = template != null
                    ? new DynamicFieldItem(key, name + ": peralte propio", "in", Num(_editor.EffectivePostPeralte(post)), TemplateGivesPeralteText(template), null, isReadOnly: true)
                    : new DynamicFieldItem(key, name + ": peralte propio", "in", own.HasValue ? Num(own.Value) : string.Empty,
                        own.HasValue ? string.Empty : "Del rack: " + Num(_editor.PostPeralte), text =>
                        {
                            if (string.IsNullOrWhiteSpace(text)) return Apply(() => _editor.SetPostPeralte(post, null));
                            if (!UiSupport.TryNum(text, out var value) || value <= 0.0) return "Peralte de poste inválido (deja vacío para usar el peralte del rack).";
                            return Apply(() => _editor.SetPostPeralte(post, value));
                        }, !CanEdit);
                if (template == null || _editor.IsLinked(SelectivePlace.Post(post).Of(SelectiveElementMeasures.OwnPostPeralte)))
                    field = Linkable(field, SelectiveElementMeasures.OwnPostPeralte, new[] { SelectivePlace.Post(post) });
                var reach = Enumerable.Range(0, _editor.FondoCount).Where(k => post <= _editor.FrontCount(k)).ToList();
                var cabeceras = reach.Select(k => (_editor.FondoCount > 1 ? "Fondo " + (k + 1) + ": " : string.Empty)
                    + (_editor.HasCustomCabecera(k, post) ? "personalizada" : _editor.CabeceraTemplateAt(k, post) != null ? "de plantilla" : "calculada"));
                var heights = string.Join(" / ", reach.Select(k => PostHeight(k, post)).Where(h => h > 0.0).Select(h => Num(h) + " in")); // T4 seg, SD-14: exact, no «≈»
                // I-74 Lote 11: the railing of each side is linkable where it can rise (formed cabeceras, a fondo that reaches the post).
                rows.Add(new SelectivePostRow(post, field, "Cabecera " + string.Join(" · ", cabeceras), heights,
                    Linkable(RailingField(post, back: false), SelectiveElementMeasures.RailingFront, new[] { SelectivePlace.FrontPost(post) }),
                    Linkable(RailingField(post, back: true), SelectiveElementMeasures.RailingBack, new[] { SelectivePlace.BackPost(post) })));
            }

            return rows;
        }

        /// <summary>I-74 Lote 25: what the field of the own peralte of a post says while a template gives it.</summary>
        internal static string TemplateGivesPeralteText(DrawingCabeceraTemplate template) => "Lo da la plantilla «" + template.Name + "».";

        // I-75: the railing extension of the front or back post of a post line (in); empty or 0 = none. Read only on a structural rack, and
        // where the front fondo (or the back one) does not reach that post line.
        private DynamicFieldItem RailingField(int post, bool back)
        {
            var name = "P" + (post + 1).ToString(CultureInfo.InvariantCulture);
            var value = _editor.PostExtension(post, back);
            var structural = !RackCad.Application.RackFrames.HeaderConstructionRules.For(_editor.HeaderConstruction).HasRailingPosts;
            var reaches = _editor.PostExtensionReaches(post, back);
            var hint = structural ? SelectiveDraftEditor.StructuralPostExtensionText : reaches ? string.Empty : _editor.PostExtensionUnreachedText(post, back);
            return new DynamicFieldItem((back ? "railB" : "railF") + post.ToString(CultureInfo.InvariantCulture),
                name + (back ? ": barandal atrás" : ": barandal adelante"), "in", value.HasValue ? Num(value.Value) : string.Empty,
                hint, text =>
                {
                    if (string.IsNullOrWhiteSpace(text)) return Apply(() => _editor.SetPostExtension(new[] { post }, back, null));
                    if (!UiSupport.TryNum(text, out var extension) || extension < 0.0) return SelectiveDraftEditor.InvalidPostExtensionText;
                    return Apply(() => _editor.SetPostExtension(new[] { post }, back, extension));
                }, !CanEdit || structural || !reaches);
        }

        // The height of a post of a fondo in the last valid system, as the drawing gives it: its custom cabecera, or the tallest front it
        // touches (SelectivePostGeometry, the rule of the drawing and of the BOM). 0 when there is no system or the fondo does not reach it.
        private double PostHeight(int fondo, int post)
        {
            var system = _editor.System;
            if (system == null) return 0.0;
            var bays = SelectiveDepthLayout.BaysOfFondo(system, fondo);
            if (bays == null || post < 0 || post > bays.Count) return 0.0;
            var row = fondo == 0 ? system.PostCabeceras : fondo - 1 < system.ExtraFondoPostCabeceras.Count ? system.ExtraFondoPostCabeceras[fondo - 1] : null;
            var custom = row != null && post < row.Count ? row[post] : null;
            return custom != null && custom.Height > 0.0 ? custom.Height : SelectivePostGeometry.PostHeight(bays, post, SelectivePostGeometry.FallbackHeight(bays, system.Height));
        }

        // «Altura por poste» under the matrix (the approved draft): the posts of each fondo of the view, marked when a manual height of one of
        // the two fronts it touches governs it.
        private IReadOnlyList<SelectivePostHeightBlock> BuildPostHeights()
        {
            var blocks = new List<SelectivePostHeightBlock>();
            if (_editor.System == null) return blocks;
            foreach (var fondo in _editor.ScopeFondos)
            {
                var fronts = _editor.FrontCount(fondo);
                var of = HasFondos ? " del fondo " + (fondo + 1).ToString(CultureInfo.InvariantCulture) : string.Empty;
                var chips = new List<SelectivePostHeightChip>();
                for (var post = 0; post <= fronts; post++)
                {
                    var height = PostHeight(fondo, post);
                    var manual = new[] { post - 1, post }.Any(f => f >= 0 && f < fronts && _editor.Front(fondo, f)?.HeightOverride.HasValue == true);
                    var custom = _editor.HasCustomCabecera(fondo, post);
                    var id = "P" + (post + 1).ToString(CultureInfo.InvariantCulture);
                    var value = Num(height) + " in"; // T4 seg, SD-14: exact, no «≈»
                    chips.Add(new SelectivePostHeightChip(id, value, manual,
                        "Poste " + (post + 1).ToString(CultureInfo.InvariantCulture) + of + ": " + value
                        + (manual ? ", con una altura manual" : string.Empty) + (custom ? ", cabecera personalizada" : string.Empty)));
                }

                blocks.Add(new SelectivePostHeightBlock("Fondo " + (fondo + 1).ToString(CultureInfo.InvariantCulture), HasFondos, "Altura de cada poste" + of, chips));
            }

            return blocks;
        }

        private IReadOnlyList<string> BuildHalfFronts()
        {
            var list = new List<string>();
            for (var k = 0; k < _editor.FondoCount; k++)
            {
                for (var f = 0; f < _editor.FrontCount(k); f++)
                {
                    var front = _editor.Front(k, f);
                    if (front == null || !front.IsSplit) continue;
                    list.Add((_editor.FondoCount > 1 ? "Fondo " + (k + 1) + " · " : string.Empty) + "F" + (f + 1) + ": "
                             + Count(front.Segments.Count, "tramo", "tramos"));
                }
            }

            return list;
        }

        // «Calculado» (the approved draft), from the last valid recomposition, read only: the larguero length (one value or the range), the
        // height of the cabecera, the separation N2 → N3, the depth of the cabecera of fondo 1, and the counts. Cabeceras, largueros and
        // separators come from the BOM (SelectiveDraftEditor.BomCounts: no count is made again here); the pallet positions are the cells
        // times their pallets per level, in every fondo.
        private IReadOnlyList<SelectiveCalcItem> BuildCalculated()
        {
            var system = _editor.System;
            if (system == null) return new[] { new SelectiveCalcItem("Calculado", "—") };
            var items = new List<SelectiveCalcItem>();
            var fondos = SelectiveDepthLayout.Count(system);
            var several = fondos > 1;
            try
            {
                var master = SelectiveDepthLayout.BaysOfFondo(system, SelectiveDepthLayout.MasterFondoIndex(system)) ?? new List<SelectiveBay>();
                items.Add(new SelectiveCalcItem("Largo del larguero", Range(master.Select(b => b.BeamLength).Where(v => v > 0.0)),
                    "Ancho × tarimas + holgura × (tarimas + 1). En cada frente manda el nivel más ancho."));
                items.Add(new SelectiveCalcItem("Altura de cabecera", Num(system.Height) + " in", /* T4 seg, SD-14 */ "La del frente más alto, al pie entero."));

                // N2 → N3: the separation between the larguero of N2 and the one of N3 of every front that has them, in every fondo.
                var separations = new List<double>();
                for (var k = 0; k < fondos; k++)
                {
                    var bays = SelectiveDepthLayout.BaysOfFondo(system, k) ?? new List<SelectiveBay>();
                    for (var f = 0; f < bays.Count; f++)
                    {
                        var front = _editor.Front(k, f);
                        if (front == null || front.LevelCount < 3) continue;
                        var offset = front.FloorBeam ? 0 : 1; // with no «Larguero a piso», N1 has no larguero: the first one is N2
                        var levels = bays[f].Levels;
                        if (2 - offset < levels.Count) separations.Add(levels[2 - offset].Y - levels[1 - offset].Y);
                    }
                }

                items.Add(new SelectiveCalcItem("Separación N2 → N3", Range(separations), "Alto + holgura, al par, más el peralte; al troquel de 2 in."));
                var own = _editor.Fondo(0)?.CabeceraDepthOverride;
                items.Add(new SelectiveCalcItem("Profundidad de cabecera", Num(SelectiveDepthLayout.CabeceraDepthOfFondo(system, 0)) + " in",
                    (own.HasValue ? "Manual" : "Tarima − 6 in") + (several ? ", en el fondo 1." : ".")));

                // On a system of its own (I-01 of the review of the polish): the BOM imposes the depth of its fondo on the custom cabeceras it
                // reads; the system of the draft no longer shares them with its design (I-1 of the review of the entrega 2), and stays as it is.
                var counts = _editor.BomCounts();
                var split = Enumerable.Range(0, _editor.FondoCount).Any(k => Enumerable.Range(0, _editor.FrontCount(k)).Any(f => _editor.Front(k, f)?.IsSplit == true));
                // I-72 A-12: a cabecera no larguero of its fondo reaches is not placed, and the count says how many and why.
                var notPlaced = split ? SelectiveCabeceraPresence.Of(system, _editor.Catalog).NotPlaced : 0;
                items.Add(new SelectiveCalcItem("Cabeceras", counts.Cabeceras.ToString(CultureInfo.InvariantCulture),
                    (several ? "En los " + fondos.ToString(CultureInfo.InvariantCulture) + " fondos" : "Una por poste") + (split ? ", más las de medio frente." : ".")
                    + (notPlaced == 1 ? " Una no se coloca: no le llega ningún larguero."
                        : notPlaced > 1 ? " " + notPlaced.ToString(CultureInfo.InvariantCulture) + " no se colocan: no les llega ningún larguero."
                        : string.Empty)));
                items.Add(new SelectiveCalcItem("Largueros", counts.Largueros.ToString(CultureInfo.InvariantCulture), "Dos por nivel con larguero; N1 va en el piso."));
                var positions = 0;
                for (var k = 0; k < _editor.FondoCount; k++)
                    for (var f = 0; f < _editor.FrontCount(k); f++)
                        for (var l = 0; l < _editor.LevelCount(k, f); l++)
                            if (_editor.HoldsPallets(k, f, l)) // I-78: a level with the larguero on one side holds none, as in the BOM
                                positions += Math.Max(1, _editor.Cell(k, f, l)?.PalletCount ?? 1);
                items.Add(new SelectiveCalcItem("Posiciones de tarima", positions.ToString(CultureInfo.InvariantCulture),
                    "Celdas × tarimas por nivel" + (several ? ", en todos los fondos." : ".")));
                if (several)
                    items.Add(new SelectiveCalcItem("Separadores", counts.Separadores.ToString(CultureInfo.InvariantCulture), "Entre fondos: 2 o más por poste, uno más cada 100 in de altura."));
            }
            catch (Exception ex)
            {
                items.Add(new SelectiveCalcItem("No se pudo calcular", ex.Message));
            }

            return items;
        }

        // One value, or the range «a–b», in inches; «—» for none.
        private static string Range(IEnumerable<double> values)
        {
            var distinct = values.Select(v => Math.Round(v, 2)).Distinct().OrderBy(v => v).ToList();
            if (distinct.Count == 0) return "—";
            return (distinct.Count == 1 ? Num(distinct[0]) : Num(distinct[0]) + "–" + Num(distinct[distinct.Count - 1])) + " in";
        }

        private DynamicFieldItem Number(string key, string label, string unit, double current, Func<double, bool> valid, string invalid, Func<double, SelectiveDraftEdit> set,
            string hint = "") =>
            new DynamicFieldItem(key, label, unit, Num(current), hint, text =>
            {
                if (!UiSupport.TryNum(text, out var value) || !valid(value)) return invalid;
                return Apply(() => set(value));
            }, !CanEdit);

        // A whole number of the WHOLE rack («Rack» › «Lo esencial»): what every fondo has, «Varía» when they differ.
        private DynamicFieldItem WholeInt(string key, string label, SelectiveScopedValue<int> current, string hint, string invalid, Func<int, SelectiveDraftEdit> set,
            string reduces = null) =>
            new DynamicFieldItem(key, label, string.Empty, current.HasValue ? current.Value.ToString(CultureInfo.InvariantCulture) : string.Empty,
                current.Varies ? Varies : hint, text =>
                {
                    if (!UiSupport.TryInt(text, out var value) || value < 1) return invalid;
                    return Apply(() => InWholeRack(() => set(value)), reduces);
                }, !CanEdit || current.Count == 0);

        // A measure of the WHOLE rack, in inches, greater than zero.
        private DynamicFieldItem WholeNumber(string key, string label, SelectiveScopedValue<double> current, string hint, string invalid, Func<double, SelectiveDraftEdit> set) =>
            new DynamicFieldItem(key, label, "in", current.HasValue ? Num(current.Value) : string.Empty, current.Varies ? Varies : hint, text =>
            {
                if (!UiSupport.TryNum(text, out var value) || !(value > 0.0)) return invalid;
                return Apply(() => InWholeRack(() => set(value)));
            }, !CanEdit || current.Count == 0);

        // The field of a rack row of the catalogue (I-74 Lote 02, Proposal V3 §§4.1, 4.2; Lote 03: any row): its linkable field when the read
        // carried its options, the same item in every mode; else a literal, whose hint says when it can be linked, or the value that a
        // project variable or a formula gives it, read only with the reason. No «=» there (decision 12). The peralte has hints of its own.
        private object RackRowEssential(SelectiveLinkedField field)
        {
            var property = field.Property;
            if (property == PeralteProperty) return RackPeralteEssential();
            var current = _editor.ValueOf(property);
            if (_linkedItems.TryGetValue(property, out var item))
            {
                item.Refresh(LinkedState(property), current, field.Hint, !CanEdit ? BlockedEditText : null);
                return item;
            }

            var label = SelectiveLinkedFieldItem.LabelOf(property, field.ShortLabel);
            if (_editor.IsLinked(property))
                return new DynamicFieldItem(field.Key, label, field.Unit, Num(current), _editor.LinkedReadOnlyReason(property), null, isReadOnly: true);

            return Number(field.Key, label, field.Unit, current, v => _editor.DomainRefusal(property, v) == null, _editor.DomainRefusal(property, double.NaN), v =>
            {
                _editor.PutValue(property, v);
                return Done;
            }, field.Hint + LinkLaterText());
        }

        private DynamicFieldItem CellNumber(string key, string label, string unit, IReadOnlyList<SelectiveMatrixPosition> cells, Func<SelectiveEditorCell, double> read,
            Func<IReadOnlyList<SelectiveMatrixPosition>, double, SelectiveDraftEdit> write, string invalid)
        {
            var value = _editor.ReadCells(cells, read);
            return new DynamicFieldItem(key, label, unit, value.HasValue ? Num(value.Value) : string.Empty, value.Varies ? Varies : string.Empty, text =>
            {
                if (!UiSupport.TryNum(text, out var number) || number <= 0.0) return invalid;
                return Apply(() => write(cells, number));
            }, !CanEdit || value.Count == 0);
        }

        private DynamicFieldItem CellInt(string key, string label, IReadOnlyList<SelectiveMatrixPosition> cells)
        {
            var value = _editor.ReadCells(cells, c => c.PalletCount);
            return new DynamicFieldItem(key, label, string.Empty, value.HasValue ? value.Value.ToString(CultureInfo.InvariantCulture) : string.Empty,
                value.Varies ? Varies : string.Empty, text =>
                {
                    if (!UiSupport.TryInt(text, out var count) || count < 1) return "Las tarimas por nivel deben ser un entero mayor o igual que 1.";
                    return Apply(() => _editor.SetPalletCount(cells, count));
                }, !CanEdit || value.Count == 0);
        }

        // A manual value of the cells; with «locked», read only with that hint (S-23); «hint» says what an empty box means.
        private DynamicFieldItem CellOptional(string key, string label, IReadOnlyList<SelectiveMatrixPosition> cells, Func<SelectiveEditorCell, double?> read,
            Func<IReadOnlyList<SelectiveMatrixPosition>, double?, SelectiveDraftEdit> write, string invalid, string locked = null, string hint = null)
        {
            var value = _editor.ReadCells(cells, read);
            return new DynamicFieldItem(key, label, "in", value.HasValue && value.Value.HasValue ? Num(value.Value.Value) : string.Empty,
                locked ?? (value.Varies ? Varies : hint ?? string.Empty), text =>
                {
                    if (string.IsNullOrWhiteSpace(text)) return Apply(() => write(cells, null));
                    if (!UiSupport.TryNum(text, out var number) || number <= 0.0) return invalid;
                    return Apply(() => write(cells, number));
                }, !CanEdit || value.Count == 0 || locked != null);
        }

        // «Frente 1» / «Frentes 1, 2» (the approved draft).
        private static string ListText(IReadOnlyList<int> numbers, string one, string many)
            => (numbers.Count == 1 ? one : many) + " " + string.Join(", ", numbers.Select(n => n.ToString(CultureInfo.InvariantCulture)));

        // «1 y 2», «1, 2 y 3».
        private static string JoinAnd(IEnumerable<int> numbers)
        {
            var names = numbers.Select(n => n.ToString(CultureInfo.InvariantCulture)).ToList();
            return names.Count <= 1 ? string.Join(string.Empty, names) : string.Join(", ", names.Take(names.Count - 1)) + " y " + names[names.Count - 1];
        }

        // ------------------------------------------------------------------ internals: the matrix

        private bool Exists(int frontIndex, int levelIndex)
            => frontIndex >= 0 && levelIndex >= 0 && _editor.ScopeFondos.Any(k => levelIndex < _editor.LevelCount(k, frontIndex));

        // N1 of a front that some fondo of the scope has with no «Larguero a piso»: its pallet is on the floor, with no larguero.
        private bool IsOnFloor(int frontIndex, int levelIndex)
            => levelIndex == 0 && _editor.ScopeFondos.Select(k => _editor.Front(k, frontIndex)).Any(f => f != null && f.LevelCount > 0 && !f.FloorBeam);

        // N1 of a front that no fondo of the scope has with «Larguero a piso»: there is no larguero in that cell in any fondo of the view (S-23).
        private bool HasNoLarguero(int frontIndex, int levelIndex)
        {
            if (levelIndex != 0) return false;
            var fronts = _editor.ScopeFondos.Select(k => _editor.Front(k, frontIndex)).Where(f => f != null && f.LevelCount > 0).ToList();
            return fronts.Count > 0 && fronts.All(f => !f.FloorBeam);
        }

        private void Add(int frontIndex, int levelIndex)
        {
            var position = new SelectiveMatrixPosition(frontIndex, levelIndex);
            if (!Exists(frontIndex, levelIndex) || _selection.Contains(position)) return;
            _selection.Add(position);
            _selection.Sort();
        }

        // The selection keeps only cells the fondos of the scope have (a change of the scope or of the shape), and is never empty.
        private void CleanSelection()
        {
            _selection.RemoveAll(p => !Exists(p.FrontIndex, p.LevelIndex));
            if (_selection.Count == 0)
            {
                var first = Enumerable.Range(0, _editor.ScopeFrontCount).Where(f => Exists(f, 0)).Select(f => new SelectiveMatrixPosition(f, 0)).FirstOrDefault();
                _selection.Add(first);
            }

            if (!_selection.Contains(_primary)) _primary = _selection[_selection.Count - 1];
        }

        private static string FondoList(IReadOnlyList<int> fondos)
        {
            if (fondos.Count == 0) return "ningún fondo";
            var names = fondos.Select(k => (k + 1).ToString(CultureInfo.InvariantCulture)).ToList();
            return names.Count == 1 ? "el fondo " + names[0] : "los fondos " + string.Join(", ", names.Take(names.Count - 1)) + " y " + names[names.Count - 1];
        }

        private static string Label(string label, string id) => string.IsNullOrWhiteSpace(label) ? id?.Trim() ?? string.Empty : label.Trim();

        private static string Count(int count, string one, string many) => count.ToString(CultureInfo.InvariantCulture) + " " + (count == 1 ? one : many);

        // The values are shown with up to three decimals, as the boxes of the classic editor; the draft keeps the full value (S-02).
        private static string Num(double value) => value.ToString("0.###", CultureInfo.InvariantCulture);
    }
}
