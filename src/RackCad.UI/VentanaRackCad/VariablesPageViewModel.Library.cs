using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Globalization;
using System.IO;
using System.Linq;
using RackCad.Application.ProjectVariables;

namespace RackCad.UI.VentanaRackCad
{
    /// <summary>A decision of the preview of an import, with its words.</summary>
    public sealed record LibraryChoiceOption(LibraryConflictChoice Choice, string Label);

    /// <summary>A variable of the drawing in the list «Exportar variables»: chosen or not.</summary>
    public sealed class LibraryExportItem : ObservableObject
    {
        private bool _isChosen = true;

        internal LibraryExportItem(VariableId id, string name, string typeText)
        {
            Id = id;
            Name = name;
            TypeText = typeText;
        }

        internal VariableId Id { get; }

        public string Name { get; }

        public string TypeText { get; }

        public bool IsChosen { get => _isChosen; set => SetProperty(ref _isChosen, value); }

        public string AutomationName => "Exportar «" + Name + "»";
    }

    /// <summary>A variable of the library in the preview «Importar variables»: chosen or not, what happens to it and, in a conflict, what the user decides.</summary>
    public sealed class LibraryImportItem : ObservableObject
    {
        private static readonly IReadOnlyList<LibraryChoiceOption> NoChoices = Array.Empty<LibraryChoiceOption>();
        private static readonly Dictionary<string, IReadOnlyList<LibraryChoiceOption>> ChoiceLists = new();

        private readonly Action _changed;
        private bool _isChosen = true;
        private string _text = string.Empty;
        private string _warning = string.Empty;
        private string _finalName = string.Empty;
        private bool _isDependency;
        private LibraryImportStatus _status;
        private IReadOnlyList<LibraryChoiceOption> _choices = NoChoices;
        private LibraryChoiceOption _choice;
        private LibraryConflictChoice? _wanted; // the last decision of the user, kept while its variable has no conflict

        internal LibraryImportItem(string fileKey, string name, string typeText, string definitionShown, Action changed)
        {
            FileKey = fileKey;
            Name = name;
            TypeText = typeText;
            DefinitionShown = definitionShown;
            _changed = changed;
        }

        internal string FileKey { get; }

        public string Name { get; }

        public string TypeText { get; }

        public string DefinitionShown { get; }

        /// <summary>Chosen by the user. A variable a chosen one uses comes along anyway, and says so.</summary>
        public bool IsChosen
        {
            get => _isChosen;
            set
            {
                if (SetProperty(ref _isChosen, value)) _changed?.Invoke();
            }
        }

        public bool IsDependency { get => _isDependency; private set => SetProperty(ref _isDependency, value); }

        public LibraryImportStatus Status { get => _status; private set => SetProperty(ref _status, value); }

        /// <summary>What happens to it, in a sentence.</summary>
        public string Text { get => _text; private set => SetProperty(ref _text, value ?? string.Empty); }

        public string Warning { get => _warning; private set => SetProperty(ref _warning, value ?? string.Empty); }

        public string FinalName { get => _finalName; private set => SetProperty(ref _finalName, value ?? string.Empty); }

        /// <summary>The decisions it has: only a variable whose name the drawing already has.</summary>
        public IReadOnlyList<LibraryChoiceOption> Choices
        {
            get => _choices;
            private set
            {
                if (ReferenceEquals(_choices, value)) return; // never replace the list of a ComboBox with an equal one
                _choices = value;
                OnPropertyChanged();
                OnPropertyChanged(nameof(HasChoices));
            }
        }

        public bool HasChoices => _choices.Count > 0;

        /// <summary>The decision of the user; choosing one goes to the preview at once.</summary>
        public LibraryChoiceOption Choice
        {
            get => _choice;
            set
            {
                if (value == null || Equals(value, _choice)) return;
                _choice = value;
                _wanted = value.Choice;
                OnPropertyChanged();
                _changed?.Invoke();
            }
        }

        /// <summary>What the user decided, also while a change elsewhere left this variable without its conflict: it comes back with it.</summary>
        internal LibraryConflictChoice? Decided => _wanted;

        public string AutomationName => "Importar «" + Name + "»";

        public string ChoiceAutomationName => "Qué hacer con «" + Name + "»";

        /// <param name="entry">What the plan does with it.</param>
        /// <param name="pageWarning">What the page adds to the warning of the plan (H213); null for nothing.</param>
        internal void Show(LibraryImportEntry entry, string pageWarning = null)
        {
            Status = entry.Status;
            IsDependency = entry.IsDependency;
            Text = entry.Text;
            Warning = string.Join(" ", new[] { entry.Warning, pageWarning }.Where(w => !string.IsNullOrWhiteSpace(w)));
            FinalName = entry.FinalName;
            Choices = ListOf(entry.Choices);
            var shown = _choices.FirstOrDefault(c => c.Choice == entry.Choice);
            if (!Equals(shown, _choice))
            {
                _choice = shown;
                OnPropertyChanged(nameof(Choice));
            }
        }

        // One list per set of decisions, the same instance every time.
        private static IReadOnlyList<LibraryChoiceOption> ListOf(IReadOnlyList<LibraryConflictChoice> choices)
        {
            if (choices == null || choices.Count == 0) return NoChoices;
            var key = string.Join(",", choices);
            lock (ChoiceLists)
            {
                if (!ChoiceLists.TryGetValue(key, out var list))
                    ChoiceLists[key] = list = choices.Select(c => new LibraryChoiceOption(c, ProjectVariablesLibraryImport.ChoiceText(c))).ToList();
                return list;
            }
        }
    }

    /// <summary>
    /// I-84 (ID26): the library of variables of a client in the page «Variables». «Exportar…» writes the chosen variables of the drawing, as it
    /// was read, to a portable file; «Importar…» reads one, shows what it would add, leave out or needs a decision, and only when the user
    /// confirms adds NEW rows to the draft. The drawing does not change until «Actualizar», with its one «U»; «Descartar» removes them; nothing
    /// of the draft is replaced. Every rule is <see cref="ProjectVariablesLibrary"/>'s and <see cref="ProjectVariablesLibraryImport"/>'s.
    /// </summary>
    public sealed partial class VariablesPageViewModel
    {
        private ProjectVariablesLibraryRead _library;
        private string _libraryFile = string.Empty;
        private LibraryImportPlan _importPlan;
        private bool _isExporting;
        private bool _isImporting;

        /// <summary>The dialogs and the disk; tests give their own.</summary>
        public IVariablesLibraryFiles LibraryFiles { get; set; } = new VariablesLibraryFileShell();

        public ObservableCollection<LibraryExportItem> ExportEntries { get; } = new();

        public ObservableCollection<LibraryImportItem> ImportEntries { get; } = new();

        public bool IsExporting => _isExporting;

        public bool IsImporting => _isImporting;

        /// <summary>«Exportar…»: the drawing has variables the page can read.</summary>
        public bool CanExport => IsLoaded && IsNotBlocked && !_isWriting && !_isImporting && (_workspace?.Variables.Count ?? 0) > 0;

        /// <summary>«Importar…»: the draft can take new variables.</summary>
        public bool CanImport => CanEditVariables && !_isExporting;

        public string ExportNote => !HasDraft ? "Se exporta lo que tiene el dibujo. Lo que usa una fórmula elegida va también."
            : "Se exporta lo que tiene el dibujo, sin el borrador sin escribir. Lo que usa una fórmula elegida va también.";

        public bool CanSaveExport => _isExporting && ExportEntries.Any(e => e.IsChosen);

        public string ImportTitle => "Importar variables de «" + _libraryFile + "»";

        public string ImportSummary => _importPlan?.Summary ?? string.Empty;

        public string ImportErrors => _importPlan == null ? string.Empty : string.Join(" ", _importPlan.Errors);

        public bool CanConfirmImport => _isImporting && CanEditVariables && _importPlan?.CanApply == true;

        public string ImportNote => "Las variables van al borrador: el dibujo no cambia hasta «Actualizar», con un solo «U». Ninguna variable del dibujo se reemplaza.";

        // ------------------------------------------------------------------ export

        public void BeginExport()
        {
            if (!CanExport) return;
            CloseLibrary();
            foreach (var variable in _workspace.Variables)
                ExportEntries.Add(new LibraryExportItem(variable.Id, variable.Name, VariableTypes.Name(variable.Type)));
            foreach (var item in ExportEntries) item.PropertyChanged += (_, _) => OnPropertyChanged(nameof(CanSaveExport));
            _isExporting = true;
            RaiseLibrary();
        }

        /// <summary>«Guardar…»: asks where, writes the file and says what went in it. Cancelling the dialog keeps the list open.</summary>
        public void SaveExport()
        {
            if (!CanSaveExport || _workspace == null) return;
            var variables = _workspace.Variables.Select(v => ProjectVariable.Create(v.Id, v.Name, v.Type, v.Definition)).ToList();
            var export = ProjectVariablesLibrary.Export(variables, ExportEntries.Where(e => e.IsChosen).Select(e => e.Id).ToList());
            var path = LibraryFiles.AskSavePath("Variables" + ProjectVariablesLibrary.Extension);
            if (string.IsNullOrWhiteSpace(path)) return;
            try
            {
                LibraryFiles.WriteText(path, export.Json);
            }
            catch (Exception ex) when (ex is IOException || ex is UnauthorizedAccessException || ex is ArgumentException || ex is NotSupportedException)
            {
                Say("No se pudo escribir el archivo: " + ex.Message, true);
                return;
            }

            CloseLibrary();
            Say("Exportadas " + Count(export.Names.Count, "variable", "variables") + " a «" + Path.GetFileName(path) + "»"
                + (export.AddedDependencies.Count == 0 ? string.Empty : ", con " + ProjectVariablesBatch.List(export.AddedDependencies.Select(n => "«" + n + "»"))
                   + (export.AddedDependencies.Count == 1 ? ", que usa una fórmula elegida" : ", que usan las fórmulas elegidas"))
                + "." + (HasDraft ? " El borrador sin escribir no va en el archivo." : string.Empty), false);
        }

        // ------------------------------------------------------------------ import

        /// <summary>«Importar…»: asks for the file and shows its preview. Cancelling the dialog does nothing.</summary>
        public void BeginImport()
        {
            if (!CanImport) return;
            var path = LibraryFiles.AskOpenPath();
            if (string.IsNullOrWhiteSpace(path)) return;
            string text;
            try
            {
                text = LibraryFiles.ReadText(path);
            }
            catch (Exception ex) when (ex is IOException || ex is UnauthorizedAccessException || ex is ArgumentException || ex is NotSupportedException)
            {
                Say("No se pudo leer el archivo: " + ex.Message, true);
                return;
            }

            PreviewImport(text, Path.GetFileName(path));
        }

        /// <summary>The preview of a library: refused whole with its reason, or every variable with what would happen to it. The draft does not change.</summary>
        public void PreviewImport(string text, string fileName)
        {
            if (!CanImport) return;
            var library = ProjectVariablesLibrary.Read(text, _context);
            if (!library.IsReadable)
            {
                CloseLibrary();
                Say("No se importó nada de «" + (fileName ?? string.Empty) + "»: " + library.Error, true);
                return;
            }

            CloseLibrary();
            _library = library;
            _libraryFile = fileName ?? string.Empty;
            var keyed = library.Variables.Select(v => (v.Id.Value, v.Name)).ToList();
            foreach (var variable in library.Variables)
            {
                var shown = ProjectVariableFormulaText.Decode(ProjectVariableFormulaText.FromDefinition(variable.Definition, keyed, variable.Type),
                    key => keyed.FirstOrDefault(k => string.Equals(k.Value, key, StringComparison.OrdinalIgnoreCase)).Name);
                ImportEntries.Add(new LibraryImportItem(variable.Id.Value, variable.Name.Trim(), VariableTypes.Name(variable.Type), shown, Replan));
            }

            _isImporting = true;
            Say(string.Empty, false);
            Replan();
        }

        /// <summary>«Agregar al borrador»: the new rows go to the draft, judged again over the draft of now.</summary>
        public void ConfirmImport()
        {
            if (!_isImporting) return;
            Replan();
            if (!CanConfirmImport)
            {
                Say(ImportErrors.Length > 0 ? ImportErrors : "No hay variables que agregar.", ImportErrors.Length > 0);
                return;
            }

            var rows = _importPlan.Rows(() => "nueva-" + (++_nextKey).ToString(CultureInfo.InvariantCulture));
            var file = _libraryFile;
            VariableRowItem first = null;
            foreach (var row in rows)
            {
                var item = new VariableRowItem(row.Key, true, string.Empty, string.Empty, row.Type) { Name = row.Name, KeyForm = row.KeyForm };
                Rows.Add(item);
                first ??= item;
            }

            CloseLibrary();
            Select(first);
            Recompute();
            Say("Se agregaron " + Count(rows.Count, "variable", "variables") + " de «" + file + "» al borrador. El dibujo no cambia hasta «Actualizar»; «Descartar» descarta todo el borrador, también estas.", false);
        }

        public void CancelLibrary()
        {
            if (!_isImporting && !_isExporting) return;
            CloseLibrary();
        }

        // Closes both lists without touching the draft: on cancel, and when the page reads the drawing again.
        private void CloseLibrary()
        {
            _isExporting = false;
            _isImporting = false;
            _library = null;
            _importPlan = null;
            ExportEntries.Clear();
            ImportEntries.Clear();
            RaiseLibrary();
        }

        // The plan over the draft of now, shown on the rows it already has (the list is never rebuilt by a click). The page calls it on every
        // change of its draft too, so the preview never shows a plan «Agregar al borrador» would not apply.
        private void Replan()
        {
            if (!_isImporting || _library == null) return;
            var draft = Rows.Where(r => !string.IsNullOrWhiteSpace(r.Name))
                .Select(r => new LibraryTargetRow(r.Key, r.Name.Trim(), r.Type, r.KeyForm, r.IsRemoved)).ToList();
            var choices = ImportEntries.Where(e => e.Decided.HasValue).ToDictionary(e => e.FileKey, e => e.Decided.Value, StringComparer.OrdinalIgnoreCase);
            _importPlan = ProjectVariablesLibraryImport.Plan(_library, ImportEntries.Where(e => e.IsChosen).Select(e => e.FileKey).ToList(), draft, choices, KnownOption);
            foreach (var item in ImportEntries)
            {
                var entry = _importPlan.Entries.FirstOrDefault(e => string.Equals(e.FileKey, item.FileKey, StringComparison.OrdinalIgnoreCase));
                if (entry != null) item.Show(entry, RemovedTwinWarning(entry));
            }

            RaiseLibrary();
        }

        // H213: the plan does not link to a removed variable of the draft (its rule), so one of the library with its name is added with that
        // name. Said here, before «Agregar al borrador»: «No eliminar» would then leave two variables with one name.
        private string RemovedTwinWarning(LibraryImportEntry entry)
        {
            if (!entry.IsAdded || !CountsForRepeats(entry.FinalName)) return null;
            var removed = Rows.FirstOrDefault(row => row.IsRemoved
                                                     && string.Equals((row.Name ?? string.Empty).Trim(), entry.FinalName.Trim(), StringComparison.CurrentCultureIgnoreCase));
            return removed == null ? null
                : "En el borrador, «" + removed.DisplayName + "» se va a eliminar: si pulsas «No eliminar», su nombre se repetirá con esta.";
        }

        // An option the lists of this window have; unknown (not said) when the window has no list for it.
        private bool KnownOption(VariableType type, string text)
        {
            var options = ChoiceOptions(type);
            return options.Count == 0 || options.Any(option => ChoiceCodes.Same(option.Text, text));
        }

        private void RaiseLibrary()
        {
            OnPropertyChanged(nameof(IsExporting));
            OnPropertyChanged(nameof(IsImporting));
            OnPropertyChanged(nameof(CanExport));
            OnPropertyChanged(nameof(CanImport));
            OnPropertyChanged(nameof(ExportNote));
            OnPropertyChanged(nameof(CanSaveExport));
            OnPropertyChanged(nameof(ImportTitle));
            OnPropertyChanged(nameof(ImportSummary));
            OnPropertyChanged(nameof(ImportErrors));
            OnPropertyChanged(nameof(CanConfirmImport));
        }
    }
}
