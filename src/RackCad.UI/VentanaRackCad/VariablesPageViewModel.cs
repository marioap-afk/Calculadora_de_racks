using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Globalization;
using System.Linq;
using RackCad.Application.Catalogs;
using RackCad.Application.CustomProperties;
using RackCad.Application.Persistence;
using RackCad.Application.ProjectVariables;
using RackCad.Application.Units;
using RackCad.Application.VentanaRackCad;
using RackCad.Application.Workspace;

namespace RackCad.UI.VentanaRackCad
{
    /// <summary>A list of the menu «Nueva variable de lista» (I-74 Lote 07, ADR-0059): its type and its name.</summary>
    public sealed record VariableListKind(VariableType Type, string Name);

    /// <summary>What the draft does with a variable, as the page shows it.</summary>
    public sealed class VariableRowItem : ObservableObject
    {
        private string _name;
        private string _keyForm;
        private ProjectVariableDraftRemoval _removal;
        private string _definitionShown = string.Empty;
        private string _valueText = string.Empty;
        private string _racksText = string.Empty;
        private string _tag = string.Empty;
        private bool _isSelected;
        private bool _hasProblem;
        private int _position;

        internal VariableRowItem(string key, bool isNew, string baseName, string baseKeyForm, VariableType type = VariableType.Length)
        {
            Key = key;
            IsNew = isNew;
            Type = type;
            BaseName = baseName ?? string.Empty;
            BaseKeyForm = baseKeyForm ?? string.Empty;
            _name = BaseName;
            _keyForm = BaseKeyForm;
        }

        /// <summary>The <see cref="VariableId"/> of a variable of the drawing, or a key of the draft for a new one. Never shown (VA-09).</summary>
        public string Key { get; }

        public bool IsNew { get; }

        /// <summary>Longitud or Sí/No (I-74 Lote 06, ADR-0058): chosen when it is created, never changed.</summary>
        public VariableType Type { get; }

        public bool IsYesNo => Type == VariableType.Boolean;

        /// <summary>A variable of number: a length or a number, one kind since the I-74 Lote 26 (ADR-0080).</summary>
        public bool IsNumber => VariableTypes.IsNumeric(Type);

        /// <summary>A variable of a list (I-74 Lote 07, ADR-0059): its value is an option of its list, chosen.</summary>
        public bool IsChoice => VariableTypes.IsChoice(Type);

        /// <summary>A variable of text (I-74 Lote 19, ADR-0065): its text is written, and only the custom properties follow it.</summary>
        public bool IsText => Type == VariableType.Text;

        public string TypeText => VariableTypes.Name(Type);

        internal string BaseName { get; }

        internal string BaseKeyForm { get; }

        public string Name
        {
            get => _name;
            internal set
            {
                if (SetProperty(ref _name, value ?? string.Empty)) OnPropertyChanged(nameof(DisplayName));
            }
        }

        /// <summary>The definition in key form (<see cref="ProjectVariableFormulaText"/>).</summary>
        internal string KeyForm
        {
            get => _keyForm;
            set => _keyForm = value ?? string.Empty;
        }

        public ProjectVariableDraftRemoval Removal
        {
            get => _removal;
            internal set
            {
                if (SetProperty(ref _removal, value)) OnPropertyChanged(nameof(IsRemoved));
            }
        }

        public bool IsRemoved => _removal != ProjectVariableDraftRemoval.None;

        public string DisplayName => string.IsNullOrWhiteSpace(_name) ? "(sin nombre)" : _name.Trim();

        public string DefinitionShown { get => _definitionShown; internal set => SetProperty(ref _definitionShown, value ?? string.Empty); }

        public string ValueText { get => _valueText; internal set => SetProperty(ref _valueText, value ?? string.Empty); }

        public string RacksText { get => _racksText; internal set => SetProperty(ref _racksText, value ?? string.Empty); }

        /// <summary>«Nueva», «Modificada», «Se eliminará», «No válida», or empty.</summary>
        public string Tag { get => _tag; internal set => SetProperty(ref _tag, value ?? string.Empty); }

        public bool IsSelected { get => _isSelected; internal set => SetProperty(ref _isSelected, value); }

        public bool HasProblem { get => _hasProblem; internal set => SetProperty(ref _hasProblem, value); }

        /// <summary>The position in the list, from 1: part of the automation name of its button.</summary>
        public int Position
        {
            get => _position;
            internal set
            {
                if (SetProperty(ref _position, value)) OnPropertyChanged(nameof(AutomationName));
            }
        }

        public string AutomationName => "Variable " + _position.ToString(CultureInfo.InvariantCulture) + ": " + DisplayName;

        internal bool NameChanged => !string.Equals((_name ?? string.Empty).Trim(), BaseName.Trim(), StringComparison.Ordinal);

        internal bool DefinitionChanged => !string.Equals(_keyForm.Trim(), BaseKeyForm.Trim(), StringComparison.Ordinal);
    }

    /// <summary>A rack that uses the variable of the inspector, by its name and the property, with «Abrir»; or a template of the drawing (I-74 Lote 21).</summary>
    public sealed record VariableConsumerItem(string RackId, string Text, string OpenAccessibleText, string TemplateId = null);

    /// <summary>A rack with broken references (by its name), what it keeps and whether its repair is in the draft.</summary>
    public sealed class BrokenRackItem : ObservableObject
    {
        private bool _isQueued;

        internal BrokenRackItem(string rackId, string rackName, string propertiesText, string keepsText, bool canRepair, string blockingReason,
            int bindingCount, IReadOnlyList<(string Label, string After)> bindings)
        {
            RackId = rackId;
            RackName = rackName;
            PropertiesText = propertiesText;
            KeepsText = keepsText;
            CanRepair = canRepair;
            BlockingReason = blockingReason ?? string.Empty;
            BindingCount = bindingCount;
            Bindings = bindings;
        }

        public string RackId { get; }

        public string RackName { get; }

        public string PropertiesText { get; }

        public string KeepsText { get; }

        public bool CanRepair { get; }

        public string BlockingReason { get; }

        internal int BindingCount { get; }

        // What each measure is left with; the elements of one measure together when there are many (I-74 Lote 04).
        internal IReadOnlyList<(string Label, string After)> Bindings { get; }

        public bool IsQueued
        {
            get => _isQueued;
            internal set
            {
                if (SetProperty(ref _isQueued, value)) OnPropertyChanged(nameof(IsNotQueued));
            }
        }

        public bool IsNotQueued => !_isQueued;

        public string RepairAccessibleText => "Reparar " + RackName;

        public string UndoAccessibleText => "No reparar " + RackName;
    }

    /// <summary>One property of a draft of custom properties, as a row of the table of the page (or of the tab «Propiedades» of a rack).</summary>
    public sealed class CustomPropertyRowItem : ObservableObject
    {
        private string _name;
        private string _value;
        private string _tag = string.Empty;
        private string _nameError = string.Empty;
        private string _valueError = string.Empty;
        private string _variableNote = string.Empty;
        private bool _refreshingVariable;
        private int _position;

        internal CustomPropertyRowItem(string key, string id, string name, string value)
        {
            Key = key;
            Id = id;
            _name = name ?? string.Empty;
            _value = value ?? string.Empty;
        }

        /// <summary>The key of the row in the draft: the id of the property, or a key of the draft for a new one. Never shown.</summary>
        public string Key { get; }

        internal string Id { get; }

        public bool IsNew => string.IsNullOrWhiteSpace(Id);

        public string Name { get => _name; set => SetProperty(ref _name, value ?? string.Empty); }

        public string Value { get => _value; set => SetProperty(ref _value, value ?? string.Empty); }

        public string Tag { get => _tag; internal set => SetProperty(ref _tag, value ?? string.Empty); }

        public string NameError { get => _nameError; internal set => SetProperty(ref _nameError, value ?? string.Empty); }

        public string ValueError { get => _valueError; internal set => SetProperty(ref _valueError, value ?? string.Empty); }

        /// <summary>The text variable the property follows (I-74 Lote 19, ADR-0065); null when its value is written. Never shown (VA-09).</summary>
        internal string VariableId { get; private set; }

        /// <summary>Whether the property follows a text variable: its value is the text of the variable, and it is not written here.</summary>
        public bool IsLinked => VariableId != null;

        /// <summary>The table of the row: it gives the entry of the list, and it judges the draft again after a choice.</summary>
        internal Func<string, string> VariableKey { private get; set; }

        internal Action<CustomPropertyRowItem> VariableChosen { private get; set; }

        /// <summary>
        /// The entry of the list «Variable»: empty is «(ninguna)», and the property keeps the text it had. A null is never a choice: it is a
        /// list that is being read again.
        /// </summary>
        public string VariableChoice
        {
            get => _refreshingVariable ? null : VariableId == null ? string.Empty : VariableKey?.Invoke(VariableId) ?? VariableId;
            set
            {
                if (value == null || string.Equals(value, VariableChoice, StringComparison.OrdinalIgnoreCase)) return;
                Follow(value);
                VariableChosen?.Invoke(this);
            }
        }

        /// <summary>What the property says about its variable when it is not in the drawing any more; empty for the rest.</summary>
        public string VariableNote { get => _variableNote; internal set => SetProperty(ref _variableNote, value ?? string.Empty); }

        internal void Follow(string variableId)
        {
            VariableId = string.IsNullOrWhiteSpace(variableId) ? null : variableId.Trim();
            OnPropertyChanged(nameof(IsLinked));
            OnPropertyChanged(nameof(VariableChoice));
        }

        /// <summary>
        /// The list was read again: the ComboBox lost its entry and holds the same value, so it is told that there is none and then the entry;
        /// told only the same value, it would stay empty.
        /// </summary>
        internal void RefreshVariable()
        {
            _refreshingVariable = true;
            OnPropertyChanged(nameof(VariableChoice));
            _refreshingVariable = false;
            OnPropertyChanged(nameof(VariableChoice));
        }

        public int Position
        {
            get => _position;
            internal set
            {
                if (SetProperty(ref _position, value))
                {
                    OnPropertyChanged(nameof(NameAutomationName));
                    OnPropertyChanged(nameof(ValueAutomationName));
                    OnPropertyChanged(nameof(RemoveAutomationName));
                    OnPropertyChanged(nameof(VariableAutomationName));
                }
            }
        }

        private string Label => "la propiedad " + _position.ToString(CultureInfo.InvariantCulture);

        public string NameAutomationName => "Nombre de " + Label;

        public string ValueAutomationName => "Valor de " + Label;

        public string RemoveAutomationName => "Quitar " + Label;

        public string VariableAutomationName => "Variable de " + Label;

        internal CustomPropertyDraftEntry ToDraft() => new CustomPropertyDraftEntry(Id, _name, _value) { VariableId = VariableId };
    }

    /// <summary>A rack with an unwritten draft that uses a variable the page changes (VA-04).</summary>
    public sealed record VariablesConflictItem(string RackId, string Title, string Text, string GoLabel);

    /// <summary>
    /// The page «Variables» of the RackCad window (I-64 A-14, cuarta tanda, va; prototype «variables», VA-01 to VA-10), for ONE drawing.
    ///
    /// <para>
    /// It replaces the intermediate step that opened RACKVARIABLES. Everything goes to the draft of the page; the drawing changes only
    /// with ONE «Actualizar», all or nothing, in one order of the door and one «U» (VA-02): the register, its broken references (repair,
    /// asked inline: VA-03) and the custom properties of the project in the second tab (VA-06). Names never repeat (VA-05), and no internal
    /// identifier is shown (VA-09). «=Variable» does not come back to the editors (decision 12 of Selectivo): a rack is still linked in
    /// RACKEDITAR.
    /// </para>
    /// <para>
    /// Every rule is Application's: the batch (<see cref="ProjectVariablesBatch"/>) judges the draft as a whole and says what each row has
    /// wrong, what its values become and which racks are redrawn; the project draft is checked by <see cref="CustomPropertiesBatch"/>. This
    /// class only keeps the draft and says it. It never reads or writes the drawing: the window does, through its door.
    /// </para>
    /// </summary>
    public sealed partial class VariablesPageViewModel : ObservableObject, ICustomPropertiesTable
    {
        private const string PageNote =
            "Valores del dibujo. Un rack vinculado toma su valor de aquí. Lo que cambies va al borrador de esta página: el dibujo no cambia hasta «Actualizar».";

        private readonly Func<IReadOnlyList<string>, IReadOnlyList<(string RackId, string Name)>> _conflictsOf;
        private readonly Func<RackCatalog> _products;
        private RackCatalog _productsRead; // of the read, as _context: the lists offer the products the draft is judged with
        private string _catalogNotice = string.Empty;
        private readonly Dictionary<string, string> _rackNames = new(StringComparer.OrdinalIgnoreCase);
        private VariablesDoorRead _read;
        private SelectiveLinkedContext _context; // of the read: what it shows and what the draft plans are judged with the same products
        private ProjectVariablesWorkspace _workspace;
        private ProjectVariablesBatchResult _analysis;
        private IReadOnlyList<CustomPropertyDraftProblem> _propertyProblems = Array.Empty<CustomPropertyDraftProblem>();
        private IReadOnlyList<CustomPropertyDraftEntry> _baseProperties = Array.Empty<CustomPropertyDraftEntry>();

        // The draft of the properties of the project that a write could not write while it wrote the variables (VA-S7): the next read
        // keeps it, over the collection it reads (correction 2 of the review).
        private IReadOnlyList<CustomPropertyDraftEntry> _keptProperties;
        private readonly PropertyVariableList _propertyVariables = new PropertyVariableList(); // I-74 Lote 19
        private bool _propertiesBehind;
        private VariableRowItem _selected;
        private string _inspectorName = string.Empty;
        private string _inspectorDefinition = string.Empty;
        private string _askingUnlinkKey;
        private BrokenRackItem _askingRepair;
        private int _selectedTab;
        private int _nextKey;
        private bool _isWriting;
        private bool _writeTaken;
        private bool _isReading;
        private bool _otherRequestWaiting;
        private string _message = string.Empty;
        private bool _messageIsError;
        private string _twinSaid; // H213: the message of «No eliminar» about a repeated name, while shown; it goes when its clash ends
        private VariableRowItem _twinOf; // H213: the variable that message is about
        private IReadOnlyList<string> _changes = Array.Empty<string>();
        private IReadOnlyList<VariablesConflictItem> _conflicts = Array.Empty<VariablesConflictItem>();

        /// <param name="session">The drawing of the page.</param>
        /// <param name="conflictsOf">The racks, among the ones given, that have an unwritten draft in the window (VA-04); optional.</param>
        /// <param name="products">The product catalogue of the window, to judge the draft with the same products as its racks (I-74 Lote 03, Proposal V3 §2.3); optional.</param>
        public VariablesPageViewModel(SessionId session, Func<IReadOnlyList<string>, IReadOnlyList<(string RackId, string Name)>> conflictsOf = null,
            Func<RackCatalog> products = null)
        {
            Session = session;
            _conflictsOf = conflictsOf;
            _products = products;
        }

        public SessionId Session { get; }

        /// <summary>What is wrong with the catalog of the window, asked with each read of the drawing (H04).</summary>
        internal Func<CatalogLoadProblem> CatalogProblem { get; set; } = () => CatalogLoadProblem.None;

        /// <summary>What was wrong with the catalog of the read the page shows; empty when its lists can be used.</summary>
        public string CatalogNotice => _catalogNotice;

        public bool HasCatalogNotice => _catalogNotice.Length > 0;

        /// <summary>«Actualizar»: the window hands the request of the draft to its door.</summary>
        public event Action<VariablesPageViewModel> UpdateRequested;

        /// <summary>«Leer las variables del dibujo» (or the first time the page is shown): the window asks its door.</summary>
        public event Action<VariablesPageViewModel> ReadRequested;

        /// <summary>«Abrir» of a rack that uses a variable, or «Ir a…» of a conflict: the window opens its page.</summary>
        public event Action<string> OpenRackRequested;

        /// <summary>«Más» › «Abrir el menú clásico (RACKMENU), con la ventana clásica de Variables» (T6 rl: RACKVARIABLES opens this page).</summary>
        public event Action ClassicRequested;

        public ObservableCollection<VariableRowItem> Rows { get; } = new();

        public ObservableCollection<VariableConsumerItem> Consumers { get; } = new();

        public ObservableCollection<BrokenRackItem> Broken { get; } = new();

        public ObservableCollection<CustomPropertyRowItem> Properties { get; } = new();

        // ------------------------------------------------------------------ the state of the page

        public bool IsLoaded => _read != null;

        public bool IsNotLoaded => _read == null;

        public bool IsReading => _isReading;

        public bool IsWriting => _isWriting;

        /// <summary>There is something «Actualizar» would write: the draft, or a property of the project whose text is behind its variable.</summary>
        public bool IsDirty => HasDraft || PropertiesChanged;

        /// <summary>
        /// Something the user changed: what «Descartar» drops, and what a read or the end of the drawing would lose. A text that is behind its
        /// variable is not (I-74 Lote 19): nobody wrote it, and it would stop the page from reading the drawing again.
        /// </summary>
        public bool HasDraft => IsLoaded && (Rows.Any(r => r.IsNew || r.IsRemoved || r.NameChanged || r.DefinitionChanged)
                                             || Broken.Any(b => b.IsQueued) || PropertiesEdited);

        public string StatusText => _isWriting ? "Escribiendo" : IsDirty ? "Modificado" : "Limpio";

        public string DiffText => _isWriting || !IsLoaded ? string.Empty
            : IsDirty ? Count(_changes.Count, "cambio sin escribir", "cambios sin escribir") : "Sin cambios que escribir.";

        public string Note => PageNote;

        public string NotLoadedText => _isReading
            ? "Leyendo las variables del dibujo en AutoCAD…"
            : "La página todavía no leyó las variables de este dibujo.";

        public bool IsBlocked => IsLoaded && _workspace != null && !_workspace.IsEditable;

        public bool IsNotBlocked => IsLoaded && !IsBlocked;

        public string BlockedText => !IsBlocked ? string.Empty
            : "El registro de variables de este dibujo no se puede administrar con esta versión de RackCad. Detalle: "
              + (string.IsNullOrWhiteSpace(_workspace.Error) ? "sin detalle." : _workspace.Error.Trim())
              + " No se ofrece crear ni editar variables, porque escribir encima borraría lo que guarda."
              + (Broken.Count > 0 ? " Reparar una referencia rota sigue disponible." : string.Empty);

        public int SelectedTab
        {
            get => _selectedTab;
            set
            {
                if (SetProperty(ref _selectedTab, value)) CancelAsk();
            }
        }

        public bool CanEdit => IsLoaded && !_isWriting;

        public bool CanEditVariables => CanEdit && IsNotBlocked;

        public bool CanUpdate => CanEdit && IsDirty && UpdateBlockedText.Length == 0;

        public bool CanDiscard => CanEdit && HasDraft;

        public bool CanRead => !_isWriting && !_isReading && !HasDraft;

        /// <summary>Why «Actualizar» cannot write the draft now; empty when it can or there is nothing to write.</summary>
        public string UpdateBlockedText
        {
            get
            {
                if (!IsLoaded || !IsDirty || _isWriting) return string.Empty;
                if (_otherRequestWaiting) return "AutoCAD está escribiendo o leyendo otra petición.";
                var problems = ProblemCount;
                // Every value is right and it is a rack that does not admit them: no field has the reason, «Comprobar» does.
                var refused = (_analysis?.Errors ?? Array.Empty<ProjectVariableDraftError>()).Where(e => e.Field == ProjectVariableDraftField.Rack).ToList();
                if (problems > 0 && refused.Count == problems)
                    return ProjectVariablesBatch.List(refused.Select(e => NameOfRack(e.Key)))
                           + (problems == 1 ? " no admite" : " no admiten") + " este borrador: pulsa «Comprobar» para leer el motivo.";
                if (problems == 1 && _templates.Reason != null) return _templates.Reason; // I-74 Lote 21: no field has it either
                if (problems > 0 && RepeatedNames() is { Count: > 0 } repeated) // H213: which name, and how to end it
                {
                    // The repeated ones, and a formula that uses one of them: it cannot be bound while the name repeats, and is right again after.
                    var keys = new HashSet<string>(repeated.SelectMany(group => group).Select(row => row.Key), StringComparer.OrdinalIgnoreCase);
                    var users = new HashSet<string>(Rows.Where(row => !row.IsRemoved && ProjectVariableFormulaText.Keys(row.KeyForm).Any(keys.Contains))
                        .Select(row => row.Key), StringComparer.OrdinalIgnoreCase);
                    var others = problems - (_analysis?.Errors ?? Array.Empty<ProjectVariableDraftError>())
                        .Count(e => e.Key != null && ((e.Field == ProjectVariableDraftField.Name && keys.Contains(e.Key))
                                                      || (e.Field == ProjectVariableDraftField.Definition && users.Contains(e.Key))));
                    return (repeated.Count == 1 ? "El nombre «" + repeated[0].First().DisplayName + "» está repetido: "
                               : "Los nombres " + ProjectVariablesBatch.List(repeated.Select(group => "«" + group.First().DisplayName + "»")) + " están repetidos: ")
                           + TwinWayOut + (others <= 0 ? string.Empty : others == 1 ? " Hay además 1 valor no válido." : " Hay además " + others + " valores no válidos.");
                }

                if (problems > 0) return problems == 1 ? "Hay 1 valor no válido." : "Hay " + problems + " valores no válidos.";
                if (_conflicts.Count > 0)
                    return "Antes, escribe o descarta el borrador de " + ProjectVariablesBatch.List(_conflicts.Select(c => NameOfRack(c.RackId))) + ".";
                return string.Empty;
            }
        }

        public string Message => _message;

        public bool MessageIsError => _messageIsError;

        public bool HasMessage => _message.Length > 0;

        public string WritingText => !_isWriting ? string.Empty
            : _writeTaken
                ? "La orden ya corre en AutoCAD: se termina o se cancela allí, y la respuesta siempre llega."
                : "Se pidió a AutoCAD que escriba " + Count(_changes.Count, "cambio", "cambios") + " en una sola orden"
                  + (RedrawNames.Count > 0 ? " y redibuje " + ProjectVariablesBatch.List(RedrawNames) : string.Empty)
                  + ". La página no se puede editar hasta que conteste.";

        public string VariablesTabHeader => "Variables de proyecto" + (VariableProblems > 0 ? " (con problemas)" : string.Empty);

        public string PropertiesTabHeader => "Propiedades del proyecto" + (_propertyProblems.Count > 0 ? " (con problemas)" : string.Empty);

        public string CountText => Count(Rows.Count(r => !r.IsRemoved), "variable", "variables");

        public bool HasNoVariables => IsNotBlocked && Rows.Count == 0;

        public bool HasBroken => IsLoaded && Broken.Count > 0;

        // ------------------------------------------------------------------ «Lo que escribirá Actualizar»

        public IReadOnlyList<string> Changes => _changes;

        public bool HasChanges => IsDirty && _changes.Count > 0;

        public string RedrawText => TemplatesText + (RedrawNames.Count == 0
            ? "No se redibuja ningún rack."
            : "Se redibujan todas las vistas de " + ProjectVariablesBatch.List(RedrawNames) + ", en la misma orden y con un solo «U».")
            + (_templates.Notice == null ? string.Empty : " " + _templates.Notice);

        public IReadOnlyList<VariablesConflictItem> Conflicts => _conflicts;

        private IReadOnlyList<string> RedrawNames => RedrawnRackIds.Select(NameOfRack).ToList();

        /// <summary>The racks «Actualizar» redraws, by id: the window forgets the clean editors of these after the write.</summary>
        public IReadOnlyList<string> RedrawnRackIds
            => (_analysis?.RedrawnRackIds ?? Array.Empty<string>()).Concat(_templates.RackIds).Distinct(StringComparer.OrdinalIgnoreCase).ToList();

        // ------------------------------------------------------------------ the inspector

        public VariableRowItem Selected => _selected;

        public bool HasSelection => _selected != null && IsNotBlocked;

        public bool HasNoSelection => !HasSelection && IsNotBlocked;

        public string NoSelectionText => "Elige una variable de la lista, o crea una con «Nueva variable».";

        public string InspectorTitle => _selected?.DisplayName ?? string.Empty;

        public string InspectorTag => _selected?.Tag ?? string.Empty;

        /// <summary>
        /// The type of the chosen variable, as ADR-0059 §1 names it: «Longitud», «Número», «Sí/No» or «Lista: Cotas», «Lista: Larguero»…
        /// (I-74 Lote 13, smoke of the Lote 07, OV-01: the window never showed it).
        /// </summary>
        public string InspectorTypeText => _selected?.TypeText ?? string.Empty;

        public string InspectorName
        {
            get => _inspectorName;
            set => SetProperty(ref _inspectorName, value ?? string.Empty);
        }

        public string InspectorDefinition
        {
            get => _inspectorDefinition;
            set => SetProperty(ref _inspectorDefinition, value ?? string.Empty);
        }

        public bool InspectorReadOnly => !CanEditVariables || _selected == null || _selected.IsRemoved;

        public string InspectorNameError => ErrorOf(_selected, ProjectVariableDraftField.Name);

        public string InspectorDefinitionError => ErrorOf(_selected, ProjectVariableDraftField.Definition);

        public string InspectorValueText => _selected == null ? string.Empty : _selected.IsRemoved ? "—" : ValueOf(FinalValue(_selected.Key), _selected.Type);

        public string InspectorValueHint
        {
            get
            {
                if (_selected == null) return string.Empty;
                if (_selected.IsNew) return "Variable nueva: todavía no está en el dibujo.";
                var before = BaseValue(_selected.Key);
                var after = FinalValue(_selected.Key);
                return before.HasValue && after.HasValue && !Same(before, after)
                    ? "Antes " + ValueOf(before, _selected.Type) + ". Cambia al actualizar."
                    : "El de ahora en el dibujo.";
            }
        }

        public string RemovedText
        {
            get
            {
                if (_selected == null || !_selected.IsRemoved) return string.Empty;
                var text = "Se eliminará al actualizar.";
                if (_selected.Removal == ProjectVariableDraftRemoval.UnlinkAllAndDelete)
                {
                    var racks = UserNames(_selected);
                    text += " Antes, " + ProjectVariablesBatch.List(racks)
                            + (racks.Count == 1 ? " deja de seguirla y conserva " : " dejan de seguirla y conservan ") + KeptText(_selected.Key) + ".";
                }

                // H213: said before «No eliminar», which brings it back as it is, next to the other one.
                var twins = TwinsOf(_selected);
                return twins.Count == 0 ? text
                    : text + " Si pulsas «No eliminar», su nombre se repetirá con " + TwinWords(twins) + ": se conservan " + (twins.Count == 1 ? "las dos" : "todas")
                      + " y, para escribir, " + TwinWayOut;
            }
        }

        // H213: what ends two variables with one name. The page never chooses: the user renames or removes one of them.
        private const string TwinWayOut = "cambia el nombre de una o elimina una antes de «Actualizar».";

        /// <summary>
        /// H213: the variables of the draft, not removed, whose name is the one of <paramref name="row"/>, as the batch compares names (VA-05):
        /// trimmed and without case. A removed variable brought back with «No eliminar» next to one of these repeats its name.
        /// </summary>
        private IReadOnlyList<VariableRowItem> TwinsOf(VariableRowItem row)
        {
            var name = (row?.Name ?? string.Empty).Trim();
            if (!CountsForRepeats(name)) return Array.Empty<VariableRowItem>();
            return Rows.Where(other => !ReferenceEquals(other, row) && !other.IsRemoved
                                       && string.Equals((other.Name ?? string.Empty).Trim(), name, StringComparison.CurrentCultureIgnoreCase)).ToList();
        }

        // A name the batch checks for repeats: an empty one, or one with braces, has its own reason and is never «repeated» (VA-05).
        private static bool CountsForRepeats(string name)
            => !string.IsNullOrWhiteSpace(name) && name.IndexOf('{') < 0 && name.IndexOf('}') < 0;

        // «Holgura estándar» (nueva, 12): each one with where it comes from and its definition, so the user tells them apart.
        private string TwinWords(IReadOnlyList<VariableRowItem> twins)
            => ProjectVariablesBatch.List(twins.Select(twin => "«" + twin.DisplayName + "» (" + (twin.IsNew ? "nueva" : "del dibujo") + ", "
                                                               + (Shown(twin).Trim() is { Length: > 0 } shown ? shown : "—") + ")"));

        // H213: the names more than one variable of the draft has, with the variables that have them, as the batch refuses them (VA-05).
        private IReadOnlyList<IGrouping<string, VariableRowItem>> RepeatedNames()
            => Rows.Where(row => !row.IsRemoved && CountsForRepeats(row.Name))
                .GroupBy(row => row.Name.Trim(), StringComparer.CurrentCultureIgnoreCase)
                .Where(group => group.Count() > 1).ToList();

        public bool IsSelectedRemoved => _selected != null && _selected.IsRemoved;

        public bool HasConsumers => Consumers.Count > 0;

        public bool HasNoConsumers => _selected != null && Consumers.Count == 0;

        public bool HasDependents => DependentsOf(_selected?.Key).Count > 0;

        /// <summary>The custom properties of the project that follow the variable of text of the inspector (I-74 Lote 19); empty for the rest.</summary>
        public string ProjectUseText
        {
            get
            {
                var names = ProjectPropertiesOf(_selected);
                return names.Count == 0 ? string.Empty
                    : "En «Propiedades del proyecto»: " + ProjectVariablesBatch.List(names.Select(name => "«" + name + "»")) + ".";
            }
        }

        // The names of the properties of the project that follow a variable, in the draft or in the drawing.
        private IReadOnlyList<string> ProjectPropertiesOf(VariableRowItem row)
            => row == null || !row.IsText ? Array.Empty<string>()
                : Properties.Where(property => CustomPropertiesBatch.SameVariable(property.VariableId, row.Key)).Select(property => property.Name.Trim()).ToList();

        // Who uses a variable, by name: the racks and, for one of text, the project.
        private IReadOnlyList<string> UserNames(VariableRowItem row)
            => ConsumerNames(row.Key).Concat(TemplatesOf(row.Key).Select(template => template.Words))
                .Concat(ProjectPropertiesOf(row).Count == 0 ? Array.Empty<string>() : new[] { "el proyecto" }).ToList();

        public string NoConsumersText => _selected == null ? string.Empty
            : _selected.IsText
                ? _selected.IsNew
                    ? "Una variable nueva no la usa ninguna propiedad. Escríbela con «Actualizar» y elígela en la lista «Variable» de una propiedad."
                    : "Ningún rack la usa todavía en sus propiedades."
            : _selected.IsNew
                ? "Una variable nueva no la usa ningún rack. Escríbela con «Actualizar» y vincúlala en un rack o en una plantilla, con «=»."
                : "Ningún rack la usa todavía.";

        public string DependentsText
        {
            get
            {
                var users = DependentsOf(_selected?.Key);
                return users.Count == 0 ? string.Empty
                    : ProjectVariablesBatch.List(users.Select(k => "«" + RowOf(k)?.DisplayName + "»")) + ". Siguen a esta variable por su identidad.";
            }
        }

        public string DeleteLabel => _selected != null && _selected.IsNew ? "Quitar" : "Eliminar";

        public bool CanDelete => CanEditVariables && _selected != null && !_selected.IsRemoved && DeleteWhy.Length == 0;

        public bool ShowUnlink => _selected != null && !_selected.IsNew && (Consumers.Count > 0 || ProjectPropertiesOf(_selected).Count > 0);

        // A formula cannot keep its value when its variable goes (I-64): «Desvincular todos y eliminar…» is not offered, and DeleteWhy
        // says which racks and fields to unlink first (smoke of I-74 Lote 04, OV-10).
        public bool CanUnlink => CanEditVariables && ShowUnlink && !_selected.IsRemoved && DependentsOf(_selected.Key).Count == 0
                                 && InFormulas(_selected.Key).Count == 0 && TemplatesInAFormula(_selected.Key).Count == 0;

        /// <summary>Why «Eliminar» (or «Desvincular todos y eliminar…») is not offered, said below the buttons (dolores 9 and 17).</summary>
        public string DeleteWhy
        {
            get
            {
                if (_selected == null || _selected.IsRemoved) return string.Empty;
                if (_selected.IsText) // I-74 Lote 19: only the custom properties use it
                {
                    var names = UserNames(_selected);
                    return names.Count == 0 ? string.Empty
                        : "La siguen propiedades de " + ProjectVariablesBatch.List(names)
                          + ", así que «Eliminar» no se ofrece. «Desvincular todos y eliminar…» las desvincula conservando su texto.";
                }

                var users = DependentsOf(_selected.Key);
                var racks = _selected.IsNew ? 0 : ConsumerNames(_selected.Key).Count;
                if (users.Count > 0)
                    return "La usa la fórmula de " + ProjectVariablesBatch.List(users.Select(k => "«" + RowOf(k)?.DisplayName + "»"))
                           + ": cámbiala antes de eliminar esta variable."
                           + (racks == 0 ? string.Empty : racks == 1 ? " También la usa 1 rack." : " También la usan " + racks + " racks.")
                           + (TemplatesOf(_selected.Key) is { Count: > 0 } also ? (also.Count == 1 ? " También la usa " : " También la usan ") + TemplateWords(also) + "." : string.Empty);
                var inFormulas = racks == 0 ? Array.Empty<VariableConsumerSummary>() : InFormulas(_selected.Key);
                if (inFormulas.Count > 0)
                {
                    var fields = inFormulas.Sum(c => c.FormulaPropertyIds.Count + c.BomItems.Count);
                    var items = inFormulas.Any(c => c.BomItems.Count > 0); // I-77: an item of the BOM has no link to drop, its formula is changed
                    return (racks == 1 ? "La usa 1 rack" : "La usan " + racks + " racks") + ", así que «Eliminar» no se ofrece. "
                           + "«Desvincular todos y eliminar…» tampoco, porque no cambia una fórmula: "
                           + ProjectVariablesBatch.List(inFormulas.Select(c => RackName(c.RackId, c.RackName) + " ("
                               + string.Join(", ", PropertyNames(c.FormulaPropertyIds).Select(InSentence).Concat(c.BomItems.Select(BomItemName))) + ")"))
                           + (inFormulas.Count == 1 ? " la usa" : " la usan") + " dentro de una fórmula. "
                           + (items ? (fields == 1 ? "Cambia antes esa fórmula en su rack" : "Cambia antes esas fórmulas en su rack")
                               : "Desvincula antes " + (fields == 1 ? "ese campo en su rack" : "esos campos en su rack"))
                           + " y vuelve a leer esta página («Más…» › «Volver a leer del dibujo»); después podrás eliminarla."
                           + (TemplatesInAFormula(_selected.Key).Count == 0 ? string.Empty : " " + InTemplateFormulasText(_selected.Key));
                }

                if (TemplatesInAFormula(_selected.Key).Count > 0) return InTemplateFormulasText(_selected.Key);
                if (TemplatesOf(_selected.Key) is { Count: > 0 } templates)
                    return (racks + templates.Count == 1 ? "La usa " : "La usan ") + (racks == 0 ? string.Empty : Count(racks, "rack", "racks") + " y ") + TemplateWords(templates)
                           + ", así que «Eliminar» no se ofrece. «Desvincular todos y eliminar…» "
                           + (racks + templates.Count == 1 ? "la desvincula" : "los desvincula") + " conservando su valor.";
                if (racks > 0)
                    return (racks == 1 ? "La usa 1 rack" : "La usan " + racks + " racks")
                           + ", así que «Eliminar» no se ofrece. «Desvincular todos y eliminar…» los desvincula conservando su valor.";
                return string.Empty;
            }
        }

        public bool IsAskingUnlink => _askingUnlinkKey != null && _selected != null && string.Equals(_askingUnlinkKey, _selected.Key, StringComparison.Ordinal);

        public string UnlinkTitle => _selected == null ? string.Empty : "¿Desvincular todos y eliminar «" + _selected.DisplayName + "»?";

        public string UnlinkText
        {
            get
            {
                if (_selected == null) return string.Empty;
                var row = _workspace?.Variables.FirstOrDefault(v => string.Equals(v.Id.Value, _selected.Key, StringComparison.OrdinalIgnoreCase));
                var consumers = row?.Consumers ?? Array.Empty<VariableConsumerSummary>();
                if (_selected.IsText)
                    return "Las propiedades que la siguen dejan de seguirla y conservan su texto de ahora, " + KeptText(_selected.Key) + ": "
                           + string.Join(", ", consumers.Select(c => RackName(c.RackId, c.RackName) + " (" + string.Join(", ", c.CustomProperties.Select(name => "«" + name + "»")) + ")")
                               .Concat(ProjectPropertiesOf(_selected) is { Count: > 0 } own ? new[] { "el proyecto (" + string.Join(", ", own.Select(name => "«" + name + "»")) + ")" } : Array.Empty<string>()))
                           + ". Después se elimina la variable. Va al borrador: el dibujo no cambia hasta «Actualizar».";
                var names = ConsumerNames(_selected.Key);
                if (TemplatesOf(_selected.Key) is { Count: > 0 } templates) return UnlinkWithTemplatesText(names.Count, consumers, templates);
                return (names.Count == 1 ? "El rack que la usa deja de seguirla y conserva su valor de ahora, " : "Los " + names.Count
                           + " racks que la usan dejan de seguirla y conservan su valor de ahora, ") + KeptText(_selected.Key) + ": "
                       + string.Join(", ", consumers.Select(c => RackName(c.RackId, c.RackName) + " (" + string.Join(", ", PropertyNames(c.PropertyIds)
                           .Select(InSentence)) + ")"))
                       + ". Después se elimina la variable. Va al borrador: el dibujo no cambia hasta «Actualizar».";
            }
        }

        public string RenameNote => "Renombrar no redibuja ningún rack: los racks y las fórmulas siguen a la variable por su identidad, no por su nombre.";

        public string FormulaHelp =>
            "Una variable de número vale un número mayor o igual que cero, o «=» y una fórmula con otras variables, + − * /, paréntesis, MIN, MAX y ABS. "
            + "Donde la sigue una medida, el número es en pulgadas; donde la sigue una cantidad o una escala, no lleva unidad. Otra unidad se escribe entre "
            + "corchetes, pegada al número, sola o en una fórmula: 2.5" + ProjectVariableDiagnosticText.Unit(LengthUnit.Meter) + ", =ALTO + 30"
            + ProjectVariableDiagnosticText.Unit(LengthUnit.Centimeter) + "; las unidades son " + ProjectVariableDiagnosticText.Units + ". "
            + "SI elige entre dos valores: =SI(ALTO > 200, 3, 2). "
            + "Una variable Sí/No vale Sí o No, o «=» y una condición: =ALTO > 200, con >, <, >=, <=, = o <>. Varias se juntan con Y(…), O(…) y NO(…): =Y(ALTO > 200, REFUERZO). "
            + "Las variables de lista y de texto no entran en las fórmulas; a una de texto la siguen las propiedades que la eligen en su lista «Variable».";

        // ------------------------------------------------------------------ the inline repair

        public bool IsAskingRepair => _askingRepair != null;

        public string RepairTitle => _askingRepair == null ? string.Empty : "¿Reparar " + _askingRepair.RackName + "?";

        public string RepairYesLabel => _askingRepair == null ? string.Empty : "Reparar " + _askingRepair.RackName;

        public string RepairText => _askingRepair == null ? string.Empty
            : "Reparar actúa sobre todo el rack: se quitan todos sus vínculos rotos (" + _askingRepair.BindingCount + "), no solo una fila. "
              + string.Join("; ", _askingRepair.Bindings.Select(b => "Su " + InSentence(b.Label)
                  + " deja de apuntar a la variable que falta y queda en " + b.After))
              + ". No hay un valor de variable que conservar, así que la geometría puede cambiar. Va al borrador: el dibujo no cambia hasta «Actualizar».";

        // ------------------------------------------------------------------ the project properties (VA-06)

        public string PropertiesCount => Properties.Count + " de " + CustomPropertiesMutations.MaxEntriesOnCreate;

        public bool CanAddProperty => CanEdit && ProjectPropertiesWritable && Properties.Count < CustomPropertiesMutations.MaxEntriesOnCreate;

        public bool ProjectPropertiesWritable => _read?.ProjectProperties != null && _read.ProjectProperties.CanWrite;

        public string ProjectPropertiesNote => !IsLoaded ? string.Empty
            : ProjectPropertiesWritable
                ? "Nombre y valor de texto guardados en el dibujo. Cada propiedad conserva su identidad aunque cambie de nombre. Se escriben con el «Actualizar» de esta página."
                : "Las propiedades del proyecto no se pueden escribir: " + (_read?.ProjectProperties?.Error ?? "no se pudieron leer.");

        public bool HasNoProperties => IsLoaded && Properties.Count == 0;

        public string PropertiesTitle => "Propiedades del proyecto";

        public string PropertiesNote => _propertiesBehind ? ProjectPropertiesNote + " " + RackPropertiesTabViewModel.BehindNote : ProjectPropertiesNote;

        /// <summary>The list «Variable» of the properties of the project (I-74 Lote 19): the variables of text the drawing has, not the new ones of the draft.</summary>
        public IReadOnlyList<PropertyVariableOption> PropertyVariables => _propertyVariables.Options;

        public bool ShowsPropertyVariables => _propertyVariables.IsShown;

        public bool CanEditProperties => CanEdit && ProjectPropertiesWritable;

        public string PropertiesRemovedText
        {
            get
            {
                var removed = _baseProperties.Where(b => Properties.All(p => !string.Equals(p.Id, b.Id, StringComparison.OrdinalIgnoreCase)))
                    .Select(b => "«" + b.Name + "»").ToList();
                return removed.Count == 0 ? string.Empty : "Se quitarán al actualizar: " + ProjectVariablesBatch.List(removed) + ".";
            }
        }

        public string PropertiesHelp =>
            "Hasta 50 propiedades. El nombre es obligatorio, de hasta 80 caracteres y sin repetir otro. El valor puede quedar vacío, admite varias líneas y llega a 1000 caracteres.";

        private bool PropertiesChanged => PropertiesEdited || (IsLoaded && ProjectPropertiesWritable && _propertiesBehind);

        private bool PropertiesEdited => IsLoaded && ProjectPropertiesWritable
                                         && !CustomPropertiesBatch.IsUnchanged(_read.ProjectProperties.Document, PropertyDrafts());

        private IReadOnlyList<CustomPropertyDraftEntry> PropertyDrafts() => Properties.Select(p => p.ToDraft()).ToList();

        // A row of the table of the project, that answers to its list «Variable»: what it chooses goes to the draft at once.
        private CustomPropertyRowItem PropertyRow(CustomPropertyDraftEntry entry)
        {
            var row = new CustomPropertyRowItem(entry.Id ?? "nueva-" + (++_nextKey).ToString(CultureInfo.InvariantCulture), entry.Id, entry.Name, entry.Value)
            {
                VariableKey = _propertyVariables.KeyOf,
                VariableChosen = _ => CommitProperties(),
            };
            row.Follow(entry.VariableId);
            return row;
        }

        // ------------------------------------------------------------------ the read and the write (by the window)

        /// <summary>The window asked its door to read: the page says it waits.</summary>
        internal void BeginReading()
        {
            _isReading = true;
            RaiseAll();
        }

        internal void EndReading(string failure)
        {
            _isReading = false;
            if (failure != null) Say(failure, true);
            RaiseAll();
        }

        /// <summary>The answer of RACKVARIABLESLEER: the page shows the drawing, and the draft starts over (it never replaces one with changes).</summary>
        internal bool Load(VariablesDoorRead read, Func<string, string> listedName = null)
        {
            _isReading = false;
            if (read == null || !read.Read)
            {
                Say("No se pudieron leer las variables: " + (read?.Reason ?? "sin detalle."), true);
                RaiseAll();
                return false;
            }

            if (HasDraft || _isWriting)
            {
                Say("La página tiene un borrador con cambios: no se reemplazó con la lectura.", false);
                RaiseAll();
                return false;
            }

            CloseLibrary(); // I-84: a new read closes the lists of the library, which were of the read before
            _read = read;
            var products = _products?.Invoke();
            if (!ReferenceEquals(products, _productsRead)) _choiceOptions.Clear(); // H04: a catalog that failed and was put right fills the lists again
            _productsRead = products;
            _catalogNotice = CatalogNotices.Of(CatalogProblem(), "vuelve a leer la página, sin cambios pendientes, en «Más…» › «Volver a leer del dibujo»");
            _context = SelectiveLinkedContext.Of(products).WithDimensionStyles(read.DimensionStyles);
            _choiceOptions.Remove(VariableType.ChoiceDimensionStyle); // the styles are of the drawing: they come with each read (I-74 Lote 18)
            _workspace = read.Workspace(_context);
            // The racks of every system: only the Selectivo has its design here (Authored); the name of the others is in their envelope.
            _rackNames.Clear();
            foreach (var entry in read.Entries ?? Array.Empty<ProjectVariableScanEntry>())
            {
                if (entry?.RackId == null || _rackNames.ContainsKey(entry.RackId)) continue;
                var name = new[] { entry.Authored?.Name, entry.RackName }.FirstOrDefault(n => !string.IsNullOrWhiteSpace(n)) ?? listedName?.Invoke(entry.RackId);
                if (!string.IsNullOrWhiteSpace(name)) _rackNames[entry.RackId] = name.Trim();
            }

            foreach (var (rackId, rackName) in (read.Templates ?? Array.Empty<LinkedTemplateUse>()).SelectMany(template => template.Racks)) // I-74 Lote 21
                if (!string.IsNullOrWhiteSpace(rackName)) _rackNames.TryAdd(rackId, rackName.Trim());

            var keyed = _workspace.Variables.Select(v => (v.Id.Value, v.Name)).ToList();
            Rows.Clear();
            foreach (var variable in _workspace.Variables)
                Rows.Add(new VariableRowItem(variable.Id.Value, false, variable.Name, ProjectVariableFormulaText.FromDefinition(variable.Definition, keyed, variable.Type), variable.Type));

            Broken.Clear();
            foreach (var group in _workspace.BrokenBindings.GroupBy(b => b.RackId, StringComparer.OrdinalIgnoreCase))
            {
                var first = group.First();
                var bindings = AfterRepair(group.ToList());
                Broken.Add(new BrokenRackItem(first.RackId, RackName(first.RackId, first.RackName),
                    string.Join(", ", bindings.Select(b => b.Label)), string.Join(", ", bindings.Select(b => b.After)),
                    first.RackCanRepair, first.RackBlockingReason, group.Count(), bindings));
            }

            _baseProperties = read.ProjectProperties?.Document == null
                ? Array.Empty<CustomPropertyDraftEntry>()
                : CustomPropertiesBatch.DraftOf(read.ProjectProperties.Document);
            Properties.Clear();
            foreach (var entry in _keptProperties ?? _baseProperties)
                Properties.Add(PropertyRow(entry));
            _keptProperties = null;
            var texts = ProjectVariableTexts.Of(read.Registry); // I-74 Lote 19
            if (_propertyVariables.Take(texts, Properties))
            {
                OnPropertyChanged(nameof(PropertyVariables));
                OnPropertyChanged(nameof(ShowsPropertyVariables));
                foreach (var row in Properties) row.RefreshVariable();
            }

            _propertiesBehind = _baseProperties.Any(entry => entry.IsLinked && texts.TextOf(entry.VariableId) is { } text && !string.Equals(text, entry.Value, StringComparison.Ordinal));

            _askingRepair = null;
            _askingUnlinkKey = null;
            Select(Rows.FirstOrDefault());
            Recompute();
            return true;
        }

        /// <summary>
        /// The request of «Actualizar», with what the page read: the batch of the whole draft, the project draft and the repairs the user
        /// confirmed, each with the source and the cause the page showed.
        /// </summary>
        internal VariablesDoorWrite BuildWrite(long requestId)
        {
            if (_read == null) return null;
            return new VariablesDoorWrite(requestId, Session,
                VariablesDoorRules.RegistryFingerprint(_read.Registry), BatchRequest(),
                VariablesDoorRules.PropertiesFingerprint(_read.ProjectProperties),
                PropertiesChanged ? PropertyDrafts() : null,
                _analysis?.Plan.PlanReadSet.RepairDecisionObservations ?? Array.Empty<RepairDecisionObservation>());
        }

        internal void BeginWriting()
        {
            _isWriting = true;
            _writeTaken = false;
            CancelAsk();
            RaiseAll();
        }

        internal void WriteTaken()
        {
            _writeTaken = true;
            OnPropertyChanged(nameof(WritingText));
        }

        /// <summary>
        /// The answer of RACKVARIABLESAPLICAR. Written: the drawing is the authority, so the page forgets what it read and the window reads it
        /// again; not written: the draft stays, with the reason.
        /// </summary>
        internal void EndWriting(VariablesDoorWritten written)
        {
            _isWriting = false;
            _writeTaken = false;
            if (written != null && written.Written)
            {
                var names = (written.RedrawnRackIds ?? Array.Empty<string>()).Select(NameOfRack).ToList();
                var propertiesFailed = !string.IsNullOrWhiteSpace(written.PropertiesError);
                var count = _changes.Count - (propertiesFailed && PropertiesChanged ? 1 : 0);
                if (propertiesFailed && PropertiesChanged) _keptProperties = PropertyDrafts();
                _read = null;
                _workspace = null;
                _analysis = null;
                Rows.Clear();
                Broken.Clear();
                Properties.Clear();
                _changes = Array.Empty<string>();
                _conflicts = Array.Empty<VariablesConflictItem>();
                Select(null);
                var said = "Variables escritas en el dibujo: " + Count(count, "cambio", "cambios")
                           + (names.Count == 0 ? "; no se redibujó ningún rack" : (names.Count == 1 ? "; se redibujó " : "; se redibujaron ") + ProjectVariablesBatch.List(names))
                           + VariablesDoorRules.PropertiesText(written.PropertyRacks) + TemplatesFollowPlan.DoneTextOf(written.Templates) + ". Un «U» en AutoCAD lo deshace todo.";
                var notices = string.Concat((written.Notices ?? Array.Empty<VariablesRackNotice>())
                    .Select(notice => " " + (notice.RackId == null ? string.Empty : NameOfRack(notice.RackId) + ": ") + notice.Text));
                Say((propertiesFailed
                    ? said + " Pero las propiedades del proyecto no se escribieron: " + written.PropertiesError.Trim() + " Siguen en el borrador."
                    : said) + notices, propertiesFailed);
            }
            else
            {
                Say(written?.Message ?? "AutoCAD no escribió el borrador.", true);
            }

            RaiseAll();
        }

        /// <summary>The window stopped waiting for a write the command had not taken: the draft stays, not written.</summary>
        internal void StoppedWaiting()
        {
            _isWriting = false;
            _writeTaken = false;
            Say("Se dejó de esperar a AutoCAD: si la orden llega a correr, no escribirá nada. El borrador sigue sin escribir.", false);
            RaiseAll();
        }

        /// <summary>Whether another request of the window waits for AutoCAD (one at a time, for every page and editor).</summary>
        internal void SetOtherRequestWaiting(bool waiting)
        {
            if (_otherRequestWaiting == waiting) return;
            _otherRequestWaiting = waiting;
            RaiseState();
        }

        /// <summary>The window says something about the page (a refusal of the door, for instance).</summary>
        public void Say(string text, bool error)
        {
            _message = text ?? string.Empty;
            _messageIsError = error && _message.Length > 0;
            OnPropertyChanged(nameof(Message));
            OnPropertyChanged(nameof(MessageIsError));
            OnPropertyChanged(nameof(HasMessage));
        }

        /// <summary>The draft changed elsewhere (a rack draft of the window): the conflicts follow (VA-04).</summary>
        public void RefreshConflicts()
        {
            if (!IsLoaded) return;
            ComputeConflicts();
            RaiseState();
        }

        // ------------------------------------------------------------------ gestures

        public void RequestRead()
        {
            if (!CanRead) return;
            Say(string.Empty, false); // smoke T4 (F-2): a reason of an earlier refusal does not outlive a new read the user asked for
            ReadRequested?.Invoke(this);
        }

        public void RequestWrite()
        {
            if (!CanUpdate) return;
            UpdateRequested?.Invoke(this);
        }

        public void Discard()
        {
            if (!CanDiscard || _read == null) return;
            var read = _read;
            _read = null;
            Rows.Clear();
            Load(read);
            Say("Borrador descartado: se muestra lo último que se leyó del dibujo o se escribió en él.", false);
        }

        /// <summary>«Más» › «Comprobar»: what «Actualizar» would do, or why it would not.</summary>
        public void Check()
        {
            if (!IsLoaded) return;
            var problems = AllProblemTexts().ToList();
            if (problems.Count > 0)
                Say("Comprobado: " + Count(problems.Count, "problema", "problemas") + ". " + string.Join(" · ", problems.Take(2)) + (problems.Count > 2 ? " · …" : string.Empty), true);
            else if (_conflicts.Count > 0)
                Say("Comprobado: sin errores, pero " + ProjectVariablesBatch.List(_conflicts.Select(c => NameOfRack(c.RackId)))
                    + (_conflicts.Count == 1 ? " tiene" : " tienen") + " cambios sin escribir y usa una variable que cambia.", true);
            else if (IsDirty && WriteRefusal() is { Length: > 0 } refusal)
                Say("Comprobado: «Actualizar» no lo escribiría. " + refusal, true);
            else if (IsDirty)
                Say("Comprobado: sin errores. «Actualizar» escribirá " + Count(_changes.Count, "cambio", "cambios") + " y redibujará "
                    + Count(RedrawNames.Count, "rack", "racks") + "." + (_templates.MeasuredText is { } measured ? " " + measured : string.Empty), false);
            else
                Say("Sin cambios: la página coincide con lo último que se leyó del dibujo o se escribió en él.", false);
        }

        // I-74 Lote 13 (smoke of the Lote 10, OV-05): «Actualizar» measures the racks in scope against the register it would write (a
        // «medio frente» that would stop fitting, the width of a parrilla) and refuses. «Comprobar» said «sin errores» for that draft:
        // it asks the same question now, over the last read, with the products the read was judged with. The plugin asks it again over
        // its re-read before writing; this one writes nothing.
        private string WriteRefusal()
        {
            if (_read == null || _analysis == null || !_analysis.IsSuccess || _analysis.Plan == null) return null;
            var preparation = RegistryCommit.Prepare(
                _analysis.Plan, _read.Registry, _read.Entries ?? Array.Empty<ProjectVariableScanEntry>(), _context?.Products);
            return preparation.IsBlocked ? preparation.Error : null;
        }

        public void OpenClassic() => ClassicRequested?.Invoke();

        public void Select(VariableRowItem row)
        {
            if (row != null && !Rows.Contains(row)) return;
            if (!ReferenceEquals(_selected, row)) _askingUnlinkKey = null;
            _selected = row;
            foreach (var item in Rows) item.IsSelected = ReferenceEquals(item, row);
            InspectorName = row?.Name ?? string.Empty;
            InspectorDefinition = row == null ? string.Empty : Shown(row);
            FillConsumers();
            OnPropertyChanged(nameof(InspectorChoiceOptions)); // only when the variable changes: never from the commit of its own list
            RaiseInspector();
        }

        /// <summary>
        /// «Nueva variable» (I-74 Lote 26, ADR-0080): the one of every number, for a measure, in inches, and for a count or a scale. It keeps the
        /// type of the length, so a version from before the Lote 26 reads it.
        /// </summary>
        public void NewVariable() => Add(VariableType.Length, string.Empty);

        /// <summary>«Nueva variable Sí/No» (I-74 Lote 06, ADR-0058): it starts as «Sí».</summary>
        public void NewYesNoVariable() => Add(VariableType.Boolean, "1");

        /// <summary>«Nueva variable de texto» (I-74 Lote 19, ADR-0065): its text is written as it is, never as a formula.</summary>
        public void NewTextVariable() => Add(VariableType.Text, string.Empty);

        /// <summary>The lists a variable of a list can be of, in the order of the menu «Nueva variable de lista» (I-74 Lote 07, ADR-0059).</summary>
        public IReadOnlyList<VariableListKind> ChoiceKinds { get; } = VariableTypes.Choices.Select(type => new VariableListKind(type, VariableTypes.ListName(type))).ToList();

        /// <summary>«Nueva variable de lista» of the list of <paramref name="type"/>: it starts with the first option of its list, as a Sí/No with «Sí».</summary>
        public void NewChoiceVariable(VariableType type)
        {
            if (!VariableTypes.IsChoice(type)) return;
            Add(type, ChoiceOptions(type).FirstOrDefault()?.Text ?? string.Empty);
        }

        /// <summary>The variable of the inspector is of a list: it is chosen in its list, not written.</summary>
        public bool InspectorIsChoice => _selected?.IsChoice == true;

        /// <summary>The options of the list of the variable of the inspector; empty for any other. The same list while the variable is the same (a list a ComboBox holds is not replaced under it).</summary>
        public IReadOnlyList<ChoiceOption> InspectorChoiceOptions => _selected?.IsChoice == true ? ChoiceOptions(_selected.Type) : Array.Empty<ChoiceOption>();

        /// <summary>The option of the variable of a list in the inspector, by its text: choosing one goes to the draft at once.</summary>
        public string InspectorChoice
        {
            get => _selected?.IsChoice == true ? KnownOption(_selected) : null;
            set
            {
                if (_selected == null || !_selected.IsChoice || InspectorReadOnly || string.IsNullOrEmpty(value)
                    || string.Equals(value, _selected.KeyForm?.Trim(), StringComparison.OrdinalIgnoreCase)) return;
                _selected.KeyForm = value.Trim();
                InspectorDefinition = Shown(_selected);
                if (IsLoaded) Recompute();
                OnPropertyChanged(nameof(InspectorChoice));
            }
        }

        // The option a ComboBox can select: the text of the list, with its case; the stored text when the list does not have it.
        private string KnownOption(VariableRowItem row)
            => ChoiceOptions(row.Type).FirstOrDefault(option => ChoiceCodes.Same(option.Text, row.KeyForm))?.Text ?? row.KeyForm?.Trim();

        private readonly Dictionary<VariableType, IReadOnlyList<ChoiceOption>> _choiceOptions = new Dictionary<VariableType, IReadOnlyList<ChoiceOption>>();

        // The options of a list, read once from the products of the read: the same instance until a read brings other products.
        private IReadOnlyList<ChoiceOption> ChoiceOptions(VariableType type)
        {
            if (!_choiceOptions.TryGetValue(type, out var options))
                _choiceOptions[type] = options = type == VariableType.ChoiceDimensionStyle ? StyleOptions() : SelectiveChoiceOffers.Options(type, _productsRead);
            return options;
        }

        // I-74 Lote 18: the styles of the drawing, then the ones a variable read from it names and the drawing does not have any more: the list
        // shows what the variable holds, and says it.
        private IReadOnlyList<ChoiceOption> StyleOptions()
        {
            var options = SelectiveChoiceOffers.OptionsIn(VariableType.ChoiceDimensionStyle, _context).ToList();
            foreach (var text in (_workspace?.Variables ?? Array.Empty<ProjectVariableRow>()).Where(variable => variable.Type == VariableType.ChoiceDimensionStyle)
                         .Select(variable => ChoiceCodes.TextOf(variable.Definition.LiteralValue)))
            {
                if (text != null && !options.Any(option => ChoiceCodes.Same(option.Text, text)))
                    options.Add(new ChoiceOption(text, _context?.DimensionStyles == null ? text : text + " (no está en el dibujo)"));
            }

            return options;
        }

        // The words of an option of a list: «Estándar», the name of a larguero; the text itself when the list does not have it.
        private string ChoiceLabel(VariableType type, string text)
            => ChoiceOptions(type).FirstOrDefault(option => ChoiceCodes.Same(option.Text, text))?.Label ?? text;

        private void Add(VariableType type, string keyForm)
        {
            if (!CanEditVariables) return;
            var row = new VariableRowItem("nueva-" + (++_nextKey).ToString(CultureInfo.InvariantCulture), true, string.Empty, string.Empty, type)
            {
                KeyForm = keyForm,
            };
            Rows.Add(row);
            Select(row);
            Recompute();
        }

        /// <summary>The variable of the inspector is a Sí/No: it is chosen with its box, or its condition is written (I-74 Lote 22, ADR-0067).</summary>
        public bool InspectorIsYesNo => _selected?.IsYesNo == true;

        /// <summary>The definition of the variable of the inspector is written in its field: all of them but the ones of a list.</summary>
        public bool InspectorIsWritten => !InspectorIsChoice;

        // A Sí/No that follows its condition: its box shows what it gives and is not touched.
        private bool HasCondition => _selected?.IsYesNo == true && _selected.KeyForm.TrimStart().StartsWith("=", StringComparison.Ordinal);

        /// <summary>The box «Sí» can be changed: not while a condition gives the value.</summary>
        public bool InspectorYesNoEditable => InspectorEditable && !HasCondition;

        public string InspectorYesNoHint => HasCondition
            ? "La marca su condición. Para volver a elegir, escribe Sí o No en el campo de abajo."
            : "Marcada = Sí; sin marcar = No. Va al borrador al cambiarla. Gobierna las casillas de los racks que la nombran.";

        /// <summary>What is written in «Valor o fórmula»: a number of a variable of number has no unit (I-74 Lote 08, ADR-0060).</summary>
        public string InspectorDefinitionHint => _selected?.IsText == true
            ? "El texto, tal como se escribe: no es una fórmula. Va al borrador al salir del campo o con Enter. Lo dicen las propiedades de los racks y del proyecto que la eligen en su lista «Variable»."
            : _selected?.IsYesNo == true
            ? "Sí o No, o «=» y una condición: =ALTO > 200. Lo escrito va al borrador al salir del campo o con Enter."
            : "Un número (en pulgadas en una medida; sin unidad en una cantidad), un número con su unidad, 2.5" + ProjectVariableDiagnosticText.Unit(LengthUnit.Meter)
              + ", o «=» y una fórmula. Lo escrito va al borrador al salir del campo o con Enter.";

        public string InspectorDefinitionLabel => _selected?.IsText == true ? "Texto" : _selected?.IsYesNo == true ? "Sí, No o una condición" : "Valor o fórmula";

        public string InspectorDefinitionAccessibleText => InspectorDefinitionLabel + " de la variable";

        public bool InspectorEditable => !InspectorReadOnly;

        /// <summary>The value of a Sí/No in the inspector, also the one its condition gives: changing it goes to the draft at once.</summary>
        public bool InspectorYesNo
        {
            get => HasCondition ? FinalValue(_selected.Key) == VariableTypes.Yes : _selected?.IsYesNo == true && string.Equals(_selected.KeyForm.Trim(), "1", StringComparison.Ordinal);
            set
            {
                if (_selected == null || !_selected.IsYesNo || !InspectorYesNoEditable || value == InspectorYesNo) return;
                _selected.KeyForm = value ? "1" : "0";
                InspectorDefinition = Shown(_selected);
                if (IsLoaded) Recompute();
                OnPropertyChanged(nameof(InspectorYesNo));
            }
        }

        /// <summary>The name of the inspector goes to the draft (leaving the box, or Enter); leaving it unchanged does nothing.</summary>
        public void CommitInspectorName()
        {
            if (_selected == null || InspectorReadOnly) return;
            if (string.Equals(InspectorName, _selected.Name, StringComparison.Ordinal)) return;
            _selected.Name = InspectorName;
            Recompute();
        }

        /// <summary>The value or formula of the inspector goes to the draft; its names become identities, so a later rename keeps it.</summary>
        public void CommitInspectorDefinition()
        {
            if (_selected == null || InspectorReadOnly || _selected.IsChoice) return; // a list is chosen, never written
            if (_selected.IsText) // I-74 Lote 19: a text is not read as a formula, whatever it looks like
            {
                if (string.Equals(InspectorDefinition, _selected.KeyForm, StringComparison.Ordinal)) return;
                _selected.KeyForm = InspectorDefinition;
                Recompute();
                return;
            }

            if (string.Equals(InspectorDefinition, Shown(_selected), StringComparison.Ordinal)) return;
            _selected.KeyForm = _selected.IsYesNo && VariableTypes.TryParseYesNo(InspectorDefinition, out var yesNo)
                ? yesNo == VariableTypes.Yes ? "1" : "0"
                : ProjectVariableFormulaText.Encode(InspectorDefinition, Rows.Where(r => !r.IsRemoved).Select(r => (r.Key, r.Name)).ToList());
            Recompute();
            InspectorDefinition = Shown(_selected);
        }

        public void Delete()
        {
            if (!CanDelete) return;
            if (_selected.IsNew)
            {
                var index = Rows.IndexOf(_selected);
                Rows.Remove(_selected);
                Select(Rows.Count == 0 ? null : Rows[Math.Min(index, Rows.Count - 1)]);
            }
            else
            {
                _selected.Removal = ProjectVariableDraftRemoval.Delete;
            }

            _askingUnlinkKey = null;
            Recompute();
        }

        public void UndoDelete()
        {
            if (!CanEdit || _selected == null || !_selected.IsRemoved) return;
            _selected.Removal = ProjectVariableDraftRemoval.None;
            Recompute();
            // H213: both stay as they are, with their values and what follows them by identity; the batch marks the two names.
            var twins = TwinsOf(_selected);
            if (twins.Count == 0) return;
            _twinSaid = "«" + _selected.DisplayName + "» ya no se eliminará, y su nombre se repite con " + TwinWords(twins) + ". Se conservan "
                        + (twins.Count == 1 ? "las dos" : "todas") + ", con su valor y lo que las usa: " + TwinWayOut;
            _twinOf = _selected;
            Say(_twinSaid, true);
        }

        public void AskUnlink()
        {
            if (!CanUnlink) return;
            _askingRepair = null;
            _askingUnlinkKey = _selected.Key;
            RaiseInspector();
            RaiseRepair();
        }

        public void ConfirmUnlink()
        {
            if (!IsAskingUnlink || !CanUnlink) return;
            _selected.Removal = ProjectVariableDraftRemoval.UnlinkAllAndDelete;
            _askingUnlinkKey = null;
            Recompute();
        }

        public void AskRepair(BrokenRackItem rack)
        {
            if (!CanEdit || rack == null || !rack.CanRepair || rack.IsQueued || !Broken.Contains(rack)) return;
            _askingUnlinkKey = null;
            _askingRepair = rack;
            RaiseRepair();
            RaiseInspector();
        }

        public void ConfirmRepair()
        {
            if (_askingRepair == null || !CanEdit) return;
            _askingRepair.IsQueued = true;
            _askingRepair = null;
            Recompute();
        }

        public void UndoRepair(BrokenRackItem rack)
        {
            if (!CanEdit || rack == null || !rack.IsQueued) return;
            rack.IsQueued = false;
            Recompute();
        }

        public void CancelAsk()
        {
            if (_askingRepair == null && _askingUnlinkKey == null) return;
            _askingRepair = null;
            _askingUnlinkKey = null;
            RaiseRepair();
            RaiseInspector();
        }

        public void OpenRack(string rackId)
        {
            if (!string.IsNullOrWhiteSpace(rackId)) OpenRackRequested?.Invoke(rackId);
        }

        public void AddProperty()
        {
            if (!CanAddProperty) return;
            Properties.Add(PropertyRow(new CustomPropertyDraftEntry(null, string.Empty, string.Empty)));
            Recompute();
        }

        public void RemoveProperty(CustomPropertyRowItem row)
        {
            if (!CanEdit || row == null || !Properties.Remove(row)) return;
            Recompute();
        }

        /// <summary>A name or a value of the table of properties was left (or Enter): the page judges the draft again.</summary>
        public void CommitProperties()
        {
            if (!IsLoaded) return;
            Recompute();
        }

        // ------------------------------------------------------------------ the analysis

        private ProjectVariablesBatchRequest BatchRequest()
            => new ProjectVariablesBatchRequest(
                Rows.Select(r => new ProjectVariableDraftRow(r.Key, r.IsNew, r.Name,
                    r.IsNew || r.DefinitionChanged ? r.KeyForm : null, r.Removal, r.Type)).ToList(),
                Broken.Where(b => b.IsQueued).Select(b => b.RackId).ToList())
            {
                ProjectProperties = ProjectPropertiesWritable ? PropertyDrafts() : null, // I-74 Lote 19: a variable of text they follow is not deleted
                Templates = _read?.Templates, // Lote 21: neither is one that a template follows
            };

        private void Recompute()
        {
            if (_read == null)
            {
                _templates = TemplatesPreview.Nothing;
                RaiseAll();
                return;
            }

            _analysis = IsNotBlocked || Broken.Any(b => b.IsQueued)
                ? ProjectVariablesBatch.Plan(_read.Registry, _read.Entries, IsBlocked
                    ? new ProjectVariablesBatchRequest(Array.Empty<ProjectVariableDraftRow>(), Broken.Where(b => b.IsQueued).Select(b => b.RackId).ToList())
                    : BatchRequest(), _context)
                : null;
            _templates = _analysis is { IsSuccess: true } ? VariablesDoorRules.PreviewTemplates(_read, _analysis.Plan, _context?.Products) : TemplatesPreview.Nothing;
            // I-74 Lote 19: a property says the text its variable has in the draft.
            _propertyVariables.Describe(Properties);
            foreach (var property in Properties.Where(p => p.IsLinked))
                if (_analysis?.Texts.TextOf(property.VariableId) is { } text) property.Value = text;
            _propertyProblems = ProjectPropertiesWritable
                ? CustomPropertiesBatch.Check(_read.ProjectProperties, PropertyDrafts(), _propertyVariables.Texts)
                : Array.Empty<CustomPropertyDraftProblem>();

            for (var i = 0; i < Rows.Count; i++) Describe(Rows[i], i + 1);
            for (var i = 0; i < Properties.Count; i++) DescribeProperty(Properties[i], i);
            _changes = BuildChanges();
            ComputeConflicts();
            FillConsumers();
            Replan(); // I-84: the preview of an import follows the draft
            // H213: the message of «No eliminar» goes when its own clash ends: its variable renamed, removed again or gone, or no twin left.
            if (_twinSaid != null && (!ReferenceEquals(_message, _twinSaid) || _twinOf == null || !Rows.Contains(_twinOf) || _twinOf.IsRemoved
                                      || TwinsOf(_twinOf).Count == 0))
            {
                if (ReferenceEquals(_message, _twinSaid)) Say(string.Empty, false);
                _twinSaid = null;
                _twinOf = null;
            }

            RaiseAll();
        }

        private void Describe(VariableRowItem row, int position)
        {
            row.Position = position;
            var bad = !row.IsRemoved && (ErrorOf(row, ProjectVariableDraftField.Name).Length > 0 || ErrorOf(row, ProjectVariableDraftField.Definition).Length > 0);
            row.HasProblem = bad;
            row.Tag = row.IsRemoved ? "Se eliminará" : bad ? "No válida" : row.IsNew ? "Nueva" : row.NameChanged || row.DefinitionChanged ? "Modificada" : string.Empty;
            row.DefinitionShown = Shown(row) is { Length: > 0 } shown ? shown : "—";
            var after = FinalValue(row.Key);
            var before = BaseValue(row.Key);
            row.ValueText = row.IsRemoved ? "—"
                : ValueOf(after, row.Type) + (!row.IsNew && after.HasValue && before.HasValue && !Same(before, after) ? " (antes " + Bare(before.Value, row.Type) + ")" : string.Empty);
            row.RacksText = row.IsNew ? "—" : RacksReached(row.Key).ToString(CultureInfo.InvariantCulture);
        }

        private void DescribeProperty(CustomPropertyRowItem row, int index)
        {
            row.Position = index + 1;
            var before = _baseProperties.FirstOrDefault(b => string.Equals(b.Id, row.Id, StringComparison.OrdinalIgnoreCase));
            row.Tag = row.IsNew ? "Nueva"
                : before != null && (!string.Equals(before.Name, row.Name.Trim(), StringComparison.Ordinal) || !CustomPropertiesBatch.SameValue(before, row.ToDraft()))
                    ? "Modificada" : string.Empty;
            row.NameError = string.Join(" ", _propertyProblems.Where(p => p.Index == index && p.Field == CustomPropertyDraftField.Name).Select(p => p.Text));
            row.ValueError = string.Join(" ", _propertyProblems.Where(p => p.Index == index && p.Field == CustomPropertyDraftField.Value).Select(p => p.Text));
        }

        private IReadOnlyList<string> BuildChanges()
        {
            var changes = new List<string>();
            if (_analysis != null)
            {
                foreach (var row in Rows)
                {
                    if (row.IsText && row.Removal != ProjectVariableDraftRemoval.Delete && !(row.IsNew && row.IsRemoved))
                    {
                        changes.AddRange(TextChanges(row));
                        continue;
                    }

                    var shown = Shown(row).Trim();
                    var unit = "."; // a Sí/No says «Sí» or «No» (I-74 Lote 06); a list, its option (Lote 07); a number, no unit (Lotes 08 and 26)
                    if (row.IsNew)
                    {
                        if (row.IsRemoved) continue;
                        var value = FinalValue(row.Key);
                        changes.Add(shown.StartsWith("=", StringComparison.Ordinal)
                            ? "Nueva: «" + row.DisplayName + "», con la fórmula " + shown + (value.HasValue ? " (" + Bare(value.Value, row.Type) + ")" : string.Empty) + "."
                            : "Nueva: «" + row.DisplayName + "» = " + (shown.Length == 0 ? "—" : shown) + unit);
                        continue;
                    }

                    if (row.Removal == ProjectVariableDraftRemoval.Delete)
                    {
                        changes.Add("Eliminar «" + row.BaseName + "».");
                        continue;
                    }

                    if (row.Removal == ProjectVariableDraftRemoval.UnlinkAllAndDelete)
                    {
                        var racks = UserNames(row);
                        changes.Add("Desvincular todos y eliminar «" + row.BaseName + "»: " + ProjectVariablesBatch.List(racks)
                                    + (racks.Count == 1 ? " deja de seguirla y conserva " : " dejan de seguirla y conservan ") + KeptText(row.Key) + ".");
                        continue;
                    }

                    if (row.NameChanged) changes.Add("Renombrar «" + row.BaseName + "» a «" + row.DisplayName + "». No redibuja ningún rack.");
                    if (row.DefinitionChanged)
                    {
                        var was = (row.IsYesNo || row.IsChoice ? Shown(new VariableRowItem(row.Key, false, row.BaseName, row.BaseKeyForm, row.Type) { KeyForm = row.BaseKeyForm }) : Shown(row.BaseKeyForm)).Trim();
                        var before = BaseValue(row.Key);
                        var after = FinalValue(row.Key);
                        changes.Add(!was.StartsWith("=", StringComparison.Ordinal) && !shown.StartsWith("=", StringComparison.Ordinal)
                            ? "«" + row.DisplayName + "»: " + was + " → " + shown + unit
                            : "«" + row.DisplayName + "»: " + was + " → " + shown
                              + (before.HasValue && after.HasValue && !Same(before, after) ? " (" + Bare(before.Value, row.Type) + " → " + Bare(after.Value, row.Type) + ")" : string.Empty) + ".");
                    }
                }
            }

            foreach (var rack in Broken.Where(b => b.IsQueued))
                changes.Add("Reparar " + rack.RackName + ": " + string.Join("; ", rack.Bindings.Select(b => InSentence(b.Label) + " queda en " + b.After)) + ".");

            if (PropertiesChanged)
            {
                var draft = PropertyDrafts();
                var added = draft.Count(d => d.IsNew);
                var removed = _baseProperties.Count(b => draft.All(d => !string.Equals(d.Id, b.Id, StringComparison.OrdinalIgnoreCase)));
                var changed = draft.Count(d => !d.IsNew && _baseProperties.Any(b => string.Equals(b.Id, d.Id, StringComparison.OrdinalIgnoreCase)
                    && (!string.Equals(b.Name, (d.Name ?? string.Empty).Trim(), StringComparison.Ordinal) || !CustomPropertiesBatch.SameValue(b, d)
                        || d.IsLinked && _propertyVariables.Texts.TextOf(d.VariableId) is { } own && !string.Equals(b.Value, own, StringComparison.Ordinal))));
                var parts = new List<string>();
                if (added > 0) parts.Add(added + (added == 1 ? " nueva" : " nuevas"));
                if (changed > 0) parts.Add(changed + (changed == 1 ? " cambiada" : " cambiadas"));
                if (removed > 0) parts.Add(removed + (removed == 1 ? " quitada" : " quitadas"));
                if (parts.Count == 0) parts.Add("cambia el orden");
                changes.Add("Propiedades del proyecto: " + string.Join(", ", parts) + ". No redibuja ningún rack.");
            }

            return changes;
        }

        // What «Actualizar» does with a variable of text (I-74 Lote 19): its texts go between quotes, and it says whose properties change.
        private IEnumerable<string> TextChanges(VariableRowItem row)
        {
            static string Quoted(string text) => string.IsNullOrWhiteSpace(text) ? "—" : "«" + text.Trim() + "»";
            if (row.IsNew)
            {
                yield return "Nueva: «" + row.DisplayName + "» = " + Quoted(row.KeyForm) + ".";
                yield break;
            }

            var users = UserNames(row);
            if (row.IsRemoved)
            {
                yield return "Desvincular todos y eliminar «" + row.BaseName + "»: " + ProjectVariablesBatch.List(users)
                             + (users.Count == 1 ? " deja de seguirla y conserva " : " dejan de seguirla y conservan ") + KeptText(row.Key) + ".";
                yield break;
            }

            if (row.NameChanged) yield return "Renombrar «" + row.BaseName + "» a «" + row.DisplayName + "». No redibuja ningún rack.";
            if (row.DefinitionChanged)
                yield return "«" + row.DisplayName + "»: " + Quoted(row.BaseKeyForm) + " → " + Quoted(row.KeyForm) + ". No redibuja ningún rack"
                             + (users.Count == 0 ? "." : "; cambian las propiedades de " + ProjectVariablesBatch.List(users) + ".");
        }

        private void ComputeConflicts()
        {
            var redrawn = RedrawnRackIds;
            var conflicts = redrawn.Count == 0 || _conflictsOf == null ? Array.Empty<(string RackId, string Name)>() : _conflictsOf(redrawn) ?? Array.Empty<(string, string)>();
            _conflicts = conflicts.Select(c =>
            {
                var name = string.IsNullOrWhiteSpace(c.Name) ? NameOfRack(c.RackId) : c.Name.Trim();
                if (!_rackNames.ContainsKey(c.RackId)) _rackNames[c.RackId] = name;
                return new VariablesConflictItem(c.RackId, name + " tiene cambios sin escribir",
                    (_analysis?.RedrawnRackIds?.Contains(c.RackId, StringComparer.OrdinalIgnoreCase) == true ? "Usa una variable que cambia en este borrador."
                        : "Usa una plantilla que sigue una variable que cambia en este borrador.") + " Escribe o descarta antes su borrador: si no, su «Actualizar» se negaría después, "
                    + "porque el valor de la variable ya no sería el que leyó.", "Ir a " + name);
            }).ToList();
        }

        private void FillConsumers()
        {
            Consumers.Clear();
            if (_selected == null || _selected.IsNew || _workspace == null) return;
            FillTemplateConsumers();
            var row = _workspace.Variables.FirstOrDefault(v => string.Equals(v.Id.Value, _selected.Key, StringComparison.OrdinalIgnoreCase));
            if (row == null) return;
            var at = 0; // before the templates
            foreach (var consumer in row.Consumers)
            {
                var name = RackName(consumer.RackId, consumer.RackName);
                // A field that reads the variable inside a formula is named too, and says so (smoke of I-74 Lote 04, OV-06).
                var fields = PropertyNames(consumer.PropertyIds)
                    .Concat(PropertyNames(consumer.FormulaPropertyIds).Select(field => field + " (en una fórmula)"))
                    .Concat(consumer.CustomProperties.Select(property => "propiedad «" + property + "»")) // I-74 Lote 19
                    .Concat(consumer.BomItems.Select(BomItemName)); // I-77
                Consumers.Insert(at++, new VariableConsumerItem(consumer.RackId, name + " · " + string.Join(", ", fields), "Abrir " + name + " en su página"));
            }
        }

        // I-77 (ADR-0063): an item of the BOM whose formula reads the variable, among the fields of its rack.
        private static string BomItemName(string piece) => "partida «" + piece + "» del BOM";

        private IEnumerable<string> AllProblemTexts()
        {
            if (_analysis != null)
                foreach (var error in _analysis.Errors)
                {
                    var row = error.Key == null ? null : RowOf(error.Key);
                    yield return row != null ? "«" + row.DisplayName + "»: " + error.Text : error.Text;
                }

            if (_templates.Reason != null) yield return _templates.Reason;
            foreach (var problem in _propertyProblems) yield return "Propiedad del proyecto: " + problem.Text;
        }

        private int VariableProblems => (_analysis?.Errors.Count ?? 0) + (_templates.Reason == null ? 0 : 1);

        private int ProblemCount => VariableProblems + _propertyProblems.Count;

        private string ErrorOf(VariableRowItem row, ProjectVariableDraftField field)
            => row == null || _analysis == null ? string.Empty
                : string.Join(" ", _analysis.Errors.Where(e => string.Equals(e.Key, row.Key, StringComparison.OrdinalIgnoreCase) && e.Field == field).Select(e => e.Text));

        private IReadOnlyList<string> DependentsOf(string key)
            => key != null && _analysis != null && _analysis.Dependents.TryGetValue(key, out var users) ? users : Array.Empty<string>();

        // The racks that read the variable inside a formula of one of their properties.
        private IReadOnlyList<VariableConsumerSummary> InFormulas(string key)
            => _workspace?.Variables.FirstOrDefault(v => string.Equals(v.Id.Value, key, StringComparison.OrdinalIgnoreCase)) is { } row
                ? row.Consumers.Where(c => c.UsesItInAFormula).ToList()
                : Array.Empty<VariableConsumerSummary>();

        private IReadOnlyList<string> ConsumerNames(string key)
        {
            var row = _workspace?.Variables.FirstOrDefault(v => string.Equals(v.Id.Value, key, StringComparison.OrdinalIgnoreCase));
            return row == null ? Array.Empty<string>() : row.Consumers.Select(c => RackName(c.RackId, c.RackName)).Distinct().ToList();
        }

        private string KeptText(string key)
        {
            var value = _analysis != null && _analysis.KeptValues.TryGetValue(key, out var kept) ? kept : BaseValue(key);
            if (RowOf(key)?.IsText == true) return value.HasValue ? "«" + ValueOf(value, VariableType.Text) + "»" : "su texto"; // I-74 Lote 19
            return value.HasValue ? ValueOf(value, RowOf(key)?.Type ?? VariableType.Length) : "su valor";
        }

        private VariableRowItem RowOf(string key) => Rows.FirstOrDefault(r => string.Equals(r.Key, key, StringComparison.OrdinalIgnoreCase));

        private double? FinalValue(string key) => _analysis != null && _analysis.FinalValues.TryGetValue(key, out var v) ? v : null;

        private double? BaseValue(string key) => _analysis != null && _analysis.BaseValues.TryGetValue(key, out var v) ? v
            : _workspace?.Variables.FirstOrDefault(r => string.Equals(r.Id.Value, key, StringComparison.OrdinalIgnoreCase)) is { EvaluationSucceeded: true } found ? found.EvaluatedValue : null;

        private string Shown(string keyForm) => ProjectVariableFormulaText.Decode(keyForm ?? string.Empty, key => RowOf(key)?.Name);

        // The definition of a row as the page shows it: «Sí» or «No» for a Sí/No.
        private string Shown(VariableRowItem row)
            => row.IsYesNo && double.TryParse(row.KeyForm.Trim(), NumberStyles.Float, CultureInfo.InvariantCulture, out var value) && VariableTypes.YesNoText(value) is { } yesNo
                ? yesNo
                : row.IsChoice ? ChoiceLabel(row.Type, row.KeyForm?.Trim() ?? string.Empty) // I-74 Lote 07: the words of its option
                : row.IsText ? row.KeyForm ?? string.Empty // I-74 Lote 19: the text itself, also when it looks like a formula
                : Shown(row.KeyForm);

        private string NameOfRack(string rackId) => _rackNames.TryGetValue(rackId ?? string.Empty, out var name) ? name : "un rack sin nombre";

        private string RackName(string rackId, string name)
        {
            if (!string.IsNullOrWhiteSpace(name)) return name.Trim();
            return NameOfRack(rackId);
        }

        // I-74 Lote 02 (Proposal V3 §4.5): a linked property is named with its title in the one table of labels, in every place of the page
        // that names it (Consumers, the question of «Desvincular todos y eliminar…» and the broken links).
        internal static string PropertyLabel(string propertyId)
            => (PropertyId.TryParse(propertyId, out var property) ? SelectiveLinkedPropertyLabels.Title(property) : null) ?? "Otra propiedad";

        // The names of the linked properties of a rack: the elements of one measure are counted when there are many (Lote 04, ADR-0056).
        internal static IReadOnlyList<string> PropertyNames(IEnumerable<string> propertyIds)
        {
            var ids = propertyIds.ToList();
            return SelectiveLinkedPropertyLabels.Grouped(ids.Where(id => PropertyId.TryParse(id, out _)).Select(PropertyId.Parse), id => PropertyLabel(id.Value))
                .Concat(ids.Where(id => !PropertyId.TryParse(id, out _)).Select(PropertyLabel)).ToList();
        }

        // A label inside a sentence: only its first letter changes («ancho de tarima de F1 · N2»).
        private static string InSentence(string label) => label.Length == 0 ? label : char.ToLower(label[0], CultureInfo.CurrentCulture) + label.Substring(1);

        /// <summary>
        /// What each broken link of a rack leaves behind when it is repaired: the number of its field, or «automático» when it is empty. The
        /// elements of one measure go together when there are many, with each value once.
        /// </summary>
        internal static IReadOnlyList<(string Label, string After)> AfterRepair(IReadOnlyList<BrokenBindingRow> rows)
        {
            static string After(BrokenBindingRow row) => row.BecomesAutomatic ? "automático"
                : PropertyId.TryParse(row.PropertyId, out var property) ? SelectiveLinkedPropertyLabels.ValueText(property, Math.Round(row.StoredLiteral, 3))
                : Format(row.StoredLiteral) + " in";
            return rows.GroupBy(row => PropertyId.TryParse(row.PropertyId, out var property) ? SelectivePlace.BaseOf(property).Value : row.PropertyId, StringComparer.Ordinal)
                .SelectMany(measure =>
                {
                    var names = PropertyNames(measure.Select(row => row.PropertyId));
                    if (names.Count == measure.Count()) return measure.Select(row => (PropertyLabel(row.PropertyId), After(row)));
                    var values = measure.Select(After).Distinct().ToList();
                    return new[] { (names[0], values.Count == 1 ? values[0] : "el valor de cada elemento (" + string.Join(", ", values) + ")") };
                }).ToList();
        }

        // A value as the page says it: «3.5», or «Sí» / «No» for a variable Sí/No (I-74 Lote 06); a number has no unit (Lotes 08 and 26).
        private string ValueOf(double? value, VariableType type = VariableType.Length)
            => !value.HasValue ? "Sin valor" : type == VariableType.Boolean ? VariableTypes.YesNoText(value.Value) ?? Format(value.Value)
                : VariableTypes.IsChoice(type) ? (ChoiceCodes.TextOf(value.Value) is { } option ? ChoiceLabel(type, option) : "Sin valor") // I-74 Lote 07
                : type == VariableType.Text ? ChoiceCodes.TextOf(value.Value) ?? "Sin texto" // I-74 Lote 19
                : Format(value.Value);

        // The same with no unit: «(antes 3.5)», «(antes Sí)».
        private string Bare(double value, VariableType type)
            => type == VariableType.Boolean ? VariableTypes.YesNoText(value) ?? Format(value)
                : VariableTypes.StoresText(type) ? ValueOf(value, type)
                : Format(value);

        private static bool Same(double? a, double? b) => a.HasValue && b.HasValue && Math.Abs(a.Value - b.Value) < 1e-9;

        private static string Format(double value) => Math.Round(value, 3).ToString("0.###", CultureInfo.InvariantCulture);

        private static string Count(int count, string one, string many) => count.ToString(CultureInfo.InvariantCulture) + " " + (count == 1 ? one : many);

        private void RaiseInspector()
        {
            foreach (var name in new[]
                     {
                         nameof(Selected), nameof(HasSelection), nameof(HasNoSelection), nameof(InspectorTitle), nameof(InspectorTag), nameof(InspectorTypeText),
                         nameof(InspectorReadOnly), nameof(InspectorNameError), nameof(InspectorDefinitionError),
                         nameof(InspectorValueText), nameof(InspectorValueHint), nameof(InspectorIsYesNo), nameof(InspectorYesNoEditable), nameof(InspectorYesNoHint), nameof(InspectorIsWritten), nameof(InspectorDefinitionHint), nameof(InspectorDefinitionLabel), nameof(InspectorDefinitionAccessibleText), nameof(ProjectUseText), nameof(InspectorEditable), nameof(InspectorYesNo), nameof(InspectorIsChoice), nameof(InspectorChoice), nameof(RemovedText), nameof(IsSelectedRemoved), nameof(HasConsumers), nameof(HasNoConsumers), nameof(HasDependents),
                         nameof(ConsumersTitle), nameof(NoConsumersText), nameof(DependentsText), nameof(DeleteLabel), nameof(CanDelete), nameof(ShowUnlink), nameof(CanUnlink),
                         nameof(DeleteWhy), nameof(IsAskingUnlink), nameof(UnlinkTitle), nameof(UnlinkText),
                     })
                OnPropertyChanged(name);
        }

        private void RaiseRepair()
        {
            OnPropertyChanged(nameof(IsAskingRepair));
            OnPropertyChanged(nameof(RepairTitle));
            OnPropertyChanged(nameof(RepairYesLabel));
            OnPropertyChanged(nameof(RepairText));
        }

        private void RaiseState()
        {
            foreach (var name in new[]
                     {
                         nameof(IsDirty), nameof(HasDraft), nameof(StatusText), nameof(DiffText), nameof(CanUpdate), nameof(CanDiscard), nameof(CanRead),
                         nameof(UpdateBlockedText), nameof(Changes), nameof(HasChanges), nameof(RedrawText), nameof(Conflicts), nameof(WritingText),
                         nameof(VariablesTabHeader), nameof(PropertiesTabHeader), nameof(RedrawnRackIds),
                     })
                OnPropertyChanged(name);
        }

        private void RaiseAll()
        {
            foreach (var name in new[]
                     {
                         nameof(CatalogNotice), nameof(HasCatalogNotice), nameof(IsLoaded), nameof(IsNotLoaded), nameof(IsReading), nameof(IsWriting), nameof(NotLoadedText), nameof(IsBlocked),
                         nameof(IsNotBlocked), nameof(BlockedText), nameof(CanEdit), nameof(CanEditVariables), nameof(CountText), nameof(HasNoVariables),
                         nameof(HasBroken), nameof(PropertiesCount), nameof(CanAddProperty), nameof(ProjectPropertiesWritable),
                         nameof(ProjectPropertiesNote), nameof(HasNoProperties), nameof(PropertiesRemovedText), nameof(PropertiesNote), nameof(CanEditProperties),
                     })
                OnPropertyChanged(name);
            RaiseState();
            RaiseInspector();
            RaiseRepair();
            RaiseLibrary(); // I-84
        }
    }
}
