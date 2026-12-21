using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text;
using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.Json.Nodes;
using RackCad.Application.Expressions;
using RackCad.Application.Persistence;

namespace RackCad.Application.ProjectVariables
{
    /// <summary>
    /// What a library of variables holds once it was read (I-84, ID26): its variables, in the order of the file, or why the file is not one.
    /// A library is all or nothing: one bad entry refuses the whole file, so nothing of it reaches the draft.
    /// </summary>
    public sealed class ProjectVariablesLibraryRead
    {
        private ProjectVariablesLibraryRead(IReadOnlyList<ProjectVariable> variables, string error)
        {
            Variables = variables ?? Array.Empty<ProjectVariable>();
            Error = error;
        }

        public bool IsReadable => Error == null;

        /// <summary>Why the file is refused, in Spanish and naming variables by their name; null when it was read.</summary>
        public string Error { get; }

        /// <summary>The variables of the file, with the identities the file gave them. Empty when it was refused.</summary>
        public IReadOnlyList<ProjectVariable> Variables { get; }

        internal static ProjectVariablesLibraryRead Readable(IReadOnlyList<ProjectVariable> variables) => new ProjectVariablesLibraryRead(variables, null);

        internal static ProjectVariablesLibraryRead Refused(string error) => new ProjectVariablesLibraryRead(null, error ?? "El archivo no se pudo leer.");
    }

    /// <summary>What an export wrote: the text of the file, the variables it holds and the ones it took because a chosen one uses them.</summary>
    public sealed record ProjectVariablesLibraryExport(string Json, IReadOnlyList<string> Names, IReadOnlyList<string> AddedDependencies);

    /// <summary>
    /// The library of variables of a client (I-84, ID26): a set of project variables exported from the page «Variables» of one drawing to a
    /// portable file, and imported into the draft of another. PURE: the page reads and writes the file; this class decides what it holds.
    ///
    /// <para>
    /// <b>The file is the register of the drawing, wrapped.</b> Its <c>variables</c> are a <see cref="ProjectVariablesDocument"/> written by
    /// <see cref="ProjectVariablesStore"/>, the same bytes a DWG keeps: the number with its unit (I-74 Lote 26), the yes/no, the option of a
    /// list by its text, the text and the formula as its bound tree. Reading it goes through the same store, so every rule of readability —
    /// an unknown type, an unknown kind of definition, a newer major — is the register's, not a second copy of it. The wrapper adds what the
    /// register cannot say by itself: that the file IS a library (<see cref="Format"/>) and the version of the wrapper
    /// (<see cref="CurrentVersion"/>); a major this build does not know is refused, never read as if it were this one.
    /// </para>
    /// <para>
    /// <b>The identities of the file are of the file.</b> A formula references its variables by <see cref="VariableId"/>; on import every
    /// variable gets the key of the draft it lands in (a new one, or the one of the drawing it is linked to), and every reference follows that
    /// key. An identity of the file never reaches the drawing: the batch mints the ids of new variables, as it does for a variable written by hand.
    /// </para>
    /// </summary>
    public static class ProjectVariablesLibrary
    {
        /// <summary>What says the file is a library of variables of RackCad.</summary>
        public const string Format = "rackcad-variables";

        /// <summary>The version of the wrapper this build writes.</summary>
        public const string CurrentVersion = "1.0";

        /// <summary>The highest major of the wrapper this build reads.</summary>
        public const int SupportedMajor = 1;

        /// <summary>The extension of the file, as the dialogs offer it.</summary>
        public const string Extension = ".json";

        /// <summary>
        /// The most variables a library holds. Far above a client's set, and it bounds the depth of the walks over its formulas (a chain of
        /// tens of thousands of formulas would overflow the stack of AutoCAD, which no catch survives).
        /// </summary>
        public const int MaxVariables = 2000;

        private static readonly JsonSerializerOptions Indented = new JsonSerializerOptions
        {
            WriteIndented = true,
            Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping, // the names of the variables stay readable: «Holgura estándar»
        };

        // ------------------------------------------------------------------ export

        /// <summary>
        /// The file of the variables of <paramref name="selected"/>, taken from <paramref name="variables"/> (the drawing as it was read), with
        /// every variable a chosen formula uses, also when it was not chosen: a library never holds a reference it cannot resolve.
        /// </summary>
        /// <exception cref="ArgumentException">A chosen variable is not among <paramref name="variables"/>, or none was chosen.</exception>
        /// <exception cref="InvalidOperationException">A formula uses a variable that is not among <paramref name="variables"/>.</exception>
        public static ProjectVariablesLibraryExport Export(IReadOnlyList<ProjectVariable> variables, IEnumerable<VariableId> selected)
        {
            variables ??= Array.Empty<ProjectVariable>();
            var byId = new Dictionary<VariableId, ProjectVariable>();
            foreach (var variable in variables)
                if (variable != null) byId[variable.Id] = variable;

            var chosen = (selected ?? Enumerable.Empty<VariableId>()).Distinct().ToList();
            if (chosen.Count == 0) throw new ArgumentException("Elige al menos una variable para exportar.", nameof(selected));

            var included = new HashSet<VariableId>();
            var pending = new Stack<VariableId>();
            foreach (var id in chosen)
            {
                if (!byId.ContainsKey(id)) throw new ArgumentException("La variable elegida no está entre las del dibujo.", nameof(selected));
                pending.Push(id);
            }

            while (pending.Count > 0)
            {
                var id = pending.Pop();
                if (!included.Add(id)) continue;
                foreach (var used in UsedIds(byId[id].Definition))
                {
                    if (!byId.ContainsKey(used))
                        throw new InvalidOperationException("La fórmula de «" + byId[id].Name + "» usa una variable que no está en el dibujo.");
                    pending.Push(used);
                }
            }

            var document = ProjectVariablesDocument.CreateNew();
            var names = new List<string>();
            var added = new List<string>();
            foreach (var variable in variables.Where(v => v != null && included.Contains(v.Id)))
            {
                document.Variables.Add(new ProjectVariableDocument
                {
                    VariableId = variable.Id.Value,
                    Name = variable.Name,
                    Type = variable.Type.ToString(),
                    Definition = ProjectVariableDefinitionDocument.From(variable.Definition, variable.Type),
                });
                names.Add(variable.Name);
                if (!chosen.Contains(variable.Id)) added.Add(variable.Name);
            }

            var register = new ProjectVariablesStore().Serialize(document);
            var root = new JsonObject
            {
                ["format"] = Format,
                ["formatVersion"] = CurrentVersion,
                ["variables"] = JsonNode.Parse(register),
            };

            return new ProjectVariablesLibraryExport(root.ToJsonString(Indented), names, added);
        }

        // ------------------------------------------------------------------ read

        /// <summary>
        /// Reads a library, or says why it is not one: not JSON, not a library, a version this build does not know, a register the store does
        /// not accept, two variables with one identity or one name, a formula that uses a variable the file does not have, or formulas that
        /// use each other in a circle, or a value the page would refuse. Never throws for what the file holds.
        /// </summary>
        /// <param name="json">The text of the file.</param>
        /// <param name="context">The products the page judges its draft with (I-74 Lote 03): the values of the file are judged with them.</param>
        public static ProjectVariablesLibraryRead Read(string json, SelectiveLinkedContext context)
        {
            if (string.IsNullOrWhiteSpace(json)) return ProjectVariablesLibraryRead.Refused("El archivo está vacío.");

            JsonDocument parsed;
            try
            {
                parsed = JsonDocument.Parse(json, new JsonDocumentOptions { AllowTrailingCommas = true, CommentHandling = JsonCommentHandling.Skip });
            }
            catch (JsonException)
            {
                return ProjectVariablesLibraryRead.Refused("El archivo no es una biblioteca de variables de RackCad: no es un JSON válido.");
            }

            using (parsed)
            {
                var root = parsed.RootElement;
                if (root.ValueKind != JsonValueKind.Object || !TryString(root, "format", out var format) ||
                    !string.Equals(format, Format, StringComparison.OrdinalIgnoreCase))
                    return ProjectVariablesLibraryRead.Refused("El archivo no es una biblioteca de variables de RackCad.");

                if (!TryString(root, "formatVersion", out var version) || !TryVersion(version, out var major))
                    return ProjectVariablesLibraryRead.Refused("La biblioteca no declara una versión que se pueda leer.");

                if (major > SupportedMajor)
                    return ProjectVariablesLibraryRead.Refused("La biblioteca es de una versión más nueva de RackCad (" + version.Trim() + "): actualiza RackCad para importarla.");

                if (!TryProperty(root, "variables", out var register) || register.ValueKind != JsonValueKind.Object)
                    return ProjectVariablesLibraryRead.Refused("La biblioteca no contiene sus variables.");

                var read = new ProjectVariablesStore().Deserialize(register.GetRawText());
                if (read.Outcome != ProjectVariablesReadOutcome.Readable || read.Document == null)
                    return ProjectVariablesLibraryRead.Refused("Las variables de la biblioteca no se pueden leer: " + (read.Error ?? "sin detalle."));

                IReadOnlyList<ProjectVariable> variables;
                try
                {
                    variables = read.Document.ToProjectVariables();
                }
                catch (Exception ex) when (ex is InvalidOperationException || ex is ArgumentException)
                {
                    return ProjectVariablesLibraryRead.Refused("Las variables de la biblioteca no se pueden leer: " + ex.Message);
                }

                var problem = Problem(variables) ?? DryRun(variables, context);
                return problem == null ? ProjectVariablesLibraryRead.Readable(variables) : ProjectVariablesLibraryRead.Refused(problem);
            }
        }

        // The first reason a set of variables cannot travel as a library; null when it can.
        private static string Problem(IReadOnlyList<ProjectVariable> variables)
        {
            if (variables.Count == 0) return "La biblioteca no tiene variables.";
            if (variables.Count > MaxVariables)
                return "La biblioteca tiene " + variables.Count.ToString(CultureInfo.InvariantCulture) + " variables; RackCad importa hasta " +
                       MaxVariables.ToString(CultureInfo.InvariantCulture) + " de una vez.";
            var ids = new HashSet<VariableId>();
            var names = new HashSet<string>(StringComparer.CurrentCultureIgnoreCase);
            foreach (var variable in variables)
            {
                var name = variable.Name.Trim();
                if (!ids.Add(variable.Id)) return "La biblioteca repite la identidad de «" + name + "».";
                if (!names.Add(name)) return "La biblioteca tiene dos variables llamadas «" + name + "».";
                if (name.IndexOf('{') >= 0 || name.IndexOf('}') >= 0) return "El nombre «" + name + "» no puede llevar llaves «{ }».";
            }

            var byId = variables.ToDictionary(v => v.Id);
            foreach (var variable in variables)
            {
                if (variable.Definition.Kind != VariableDefinitionKind.Expression) continue;
                foreach (var symbol in BoundExpressionDependencies.DirectDependencies(variable.Definition.ExpressionValue))
                {
                    if (symbol.Namespace != SymbolNamespace.ProjectVariable || !VariableId.TryParse(symbol.Key, out var used) || !byId.ContainsKey(used))
                        return "La fórmula de «" + variable.Name.Trim() + "» usa una variable que no está en la biblioteca.";
                }
            }

            var cycle = Cycle(variables, byId);
            return cycle == null ? null : "Las fórmulas de " + string.Join(", ", cycle.Select(v => "«" + v.Name.Trim() + "»")) + " se usan entre sí en círculo.";
        }

        // Every rule the page applies to a new variable — a number that is not negative, a yes/no that is 1 or 0, a formula of its type, a
        // text it accepts — judged by the batch of the page over an empty drawing, with the variables of the file as new rows. A file edited by
        // hand that breaks one is refused here, whole, instead of reaching the draft as rows that «Actualizar» refuses. The option of a list is
        // not judged: it depends on the catalogue and the drawing it lands in, and the preview says when it is not there.
        private static string DryRun(IReadOnlyList<ProjectVariable> variables, SelectiveLinkedContext context)
        {
            var keyed = variables.Select(v => (v.Id.Value, v.Name)).ToList();
            var rows = variables.Select(v => new ProjectVariableDraftRow(v.Id.Value, true, v.Name,
                ProjectVariableFormulaText.FromDefinition(v.Definition, keyed, v.Type), Type: v.Type)).ToList();
            var plan = ProjectVariablesBatch.Plan(ProjectVariablesReadResult.Absent(), Array.Empty<ProjectVariableScanEntry>(),
                new ProjectVariablesBatchRequest(rows, Array.Empty<string>()), context);
            var byKey = variables.ToDictionary(v => v.Id.Value, StringComparer.OrdinalIgnoreCase);
            foreach (var error in plan.Errors)
            {
                if (error.Key != null && byKey.TryGetValue(error.Key, out var variable))
                {
                    if (VariableTypes.IsChoice(variable.Type) && error.Field == ProjectVariableDraftField.Definition) continue;
                    return "«" + variable.Name.Trim() + "»: " + error.Text;
                }

                return error.Text;
            }

            return null;
        }

        // The variables of a circle of formulas, in the order the circle goes; null when there is none.
        private static IReadOnlyList<ProjectVariable> Cycle(IReadOnlyList<ProjectVariable> variables, IReadOnlyDictionary<VariableId, ProjectVariable> byId)
        {
            var state = new Dictionary<VariableId, int>(); // 1 = on the path, 2 = done
            var path = new List<ProjectVariable>();

            IReadOnlyList<ProjectVariable> Visit(ProjectVariable variable)
            {
                state[variable.Id] = 1;
                path.Add(variable);
                foreach (var used in UsedIds(variable.Definition))
                {
                    if (!byId.TryGetValue(used, out var next)) continue;
                    if (state.TryGetValue(used, out var seen))
                    {
                        if (seen == 1) return path.Skip(path.FindIndex(v => v.Id == used)).ToList();
                        continue;
                    }

                    var found = Visit(next);
                    if (found != null) return found;
                }

                path.RemoveAt(path.Count - 1);
                state[variable.Id] = 2;
                return null;
            }

            foreach (var variable in variables)
            {
                if (state.ContainsKey(variable.Id)) continue;
                var found = Visit(variable);
                if (found != null) return found;
            }

            return null;
        }

        /// <summary>The variables a definition uses, in the order of its tree; none for a literal.</summary>
        internal static IReadOnlyList<VariableId> UsedIds(VariableDefinition definition)
        {
            if (definition == null || definition.Kind != VariableDefinitionKind.Expression) return Array.Empty<VariableId>();
            var used = new List<VariableId>();
            foreach (var symbol in BoundExpressionDependencies.DirectDependencies(definition.ExpressionValue))
                if (symbol.Namespace == SymbolNamespace.ProjectVariable && VariableId.TryParse(symbol.Key, out var id) && !used.Contains(id)) used.Add(id);
            return used;
        }

        private static bool TryProperty(JsonElement root, string name, out JsonElement value)
        {
            foreach (var property in root.EnumerateObject())
            {
                if (string.Equals(property.Name, name, StringComparison.OrdinalIgnoreCase))
                {
                    value = property.Value;
                    return true;
                }
            }

            value = default;
            return false;
        }

        private static bool TryString(JsonElement root, string name, out string value)
        {
            value = null;
            if (!TryProperty(root, name, out var element) || element.ValueKind != JsonValueKind.String) return false;
            value = element.GetString();
            return !string.IsNullOrWhiteSpace(value);
        }

        // A strict MAJOR.MINOR, as the register reads its own.
        private static bool TryVersion(string version, out int major)
        {
            major = 0;
            var parts = (version ?? string.Empty).Trim().Split('.');
            return parts.Length == 2 &&
                   int.TryParse(parts[0], NumberStyles.Integer, CultureInfo.InvariantCulture, out major) && major > 0 &&
                   int.TryParse(parts[1], NumberStyles.Integer, CultureInfo.InvariantCulture, out var minor) && minor >= 0;
        }
    }

    /// <summary>A variable of the draft of the page, as an import sees it: its key, its name, its type and its definition in key form.</summary>
    public sealed record LibraryTargetRow(string Key, string Name, VariableType Type, string KeyForm, bool IsRemoved = false);

    /// <summary>What happens to a variable of the library.</summary>
    public enum LibraryImportStatus
    {
        /// <summary>Not chosen, and no chosen one uses it: it is not imported.</summary>
        NotChosen = 0,

        /// <summary>The draft has no variable with its name: it is added.</summary>
        New = 1,

        /// <summary>The draft has a variable with its name, its type and its value: it is not added, and what uses it uses that one.</summary>
        Same = 2,

        /// <summary>The draft has a variable with its name and its type, with another value.</summary>
        Conflict = 3,

        /// <summary>The draft has a variable with its name and another type: never linked to it.</summary>
        Incompatible = 4,
    }

    /// <summary>What the user decides for a variable whose name the draft already has. Nothing of the draft is ever replaced.</summary>
    public enum LibraryConflictChoice
    {
        /// <summary>It is added with another name (the default): the one of the draft stays as it is.</summary>
        Rename = 0,

        /// <summary>It is not added, and what uses it uses the one of the draft (only of a compatible type).</summary>
        UseExisting = 1,

        /// <summary>It is not added; nothing that is imported may use it.</summary>
        Skip = 2,
    }

    /// <summary>One variable of the library in the preview of an import.</summary>
    public sealed record LibraryImportEntry(
        string FileKey,
        string Name,
        VariableType Type,
        string DefinitionShown,
        bool IsChosen,
        bool IsDependency,
        LibraryImportStatus Status,
        LibraryConflictChoice Choice,
        IReadOnlyList<LibraryConflictChoice> Choices,
        string FinalName,
        string Text,
        string Warning)
    {
        /// <summary>Whether the variable becomes a new row of the draft.</summary>
        public bool IsAdded => Status == LibraryImportStatus.New ||
                               ((Status == LibraryImportStatus.Conflict || Status == LibraryImportStatus.Incompatible) && Choice == LibraryConflictChoice.Rename);
    }

    /// <summary>A new row an import adds to the draft: its key there, its name, its type and its definition in key form.</summary>
    public sealed record LibraryImportRow(string Key, string Name, VariableType Type, string KeyForm);

    /// <summary>
    /// The preview of an import (I-84, ID26): what is added, what is left out and why, what needs a decision, and the errors that stop it.
    /// PURE, and it changes nothing: the page adds <see cref="Rows"/> to its draft only when the user confirms.
    /// </summary>
    public sealed class LibraryImportPlan
    {
        private readonly IReadOnlyDictionary<string, ProjectVariable> _byKey;
        private readonly IReadOnlyDictionary<string, string> _linkedKey;
        private readonly IReadOnlyList<ProjectVariable> _order;

        internal LibraryImportPlan(IReadOnlyList<LibraryImportEntry> entries, IReadOnlyList<string> errors,
            IReadOnlyDictionary<string, ProjectVariable> byKey, IReadOnlyDictionary<string, string> linkedKey, IReadOnlyList<ProjectVariable> order)
        {
            Entries = entries;
            Errors = errors;
            _byKey = byKey;
            _linkedKey = linkedKey;
            _order = order;
        }

        /// <summary>Every variable of the library, in the order of the file.</summary>
        public IReadOnlyList<LibraryImportEntry> Entries { get; }

        /// <summary>Why the import cannot be applied; empty when it can.</summary>
        public IReadOnlyList<string> Errors { get; }

        public int AddedCount => Entries.Count(e => e.IsAdded);

        /// <summary>Whether the import adds something and nothing stops it.</summary>
        public bool CanApply => Errors.Count == 0 && AddedCount > 0;

        /// <summary>What the import does, in one sentence.</summary>
        public string Summary
        {
            get
            {
                var added = Entries.Count(e => e.Status == LibraryImportStatus.New);
                var renamed = Entries.Count(e => e.IsAdded && e.Status != LibraryImportStatus.New);
                var same = Entries.Count(e => e.Status == LibraryImportStatus.Same);
                var linked = Entries.Count(e => (e.Status == LibraryImportStatus.Conflict) && e.Choice == LibraryConflictChoice.UseExisting);
                var skipped = Entries.Count(e => (e.Status == LibraryImportStatus.Conflict || e.Status == LibraryImportStatus.Incompatible) && e.Choice == LibraryConflictChoice.Skip);
                var parts = new List<string>();
                if (added > 0) parts.Add(Count(added, "se agrega", "se agregan"));
                if (renamed > 0) parts.Add(Count(renamed, "se agrega con otro nombre", "se agregan con otro nombre"));
                if (same > 0) parts.Add(Count(same, "ya está igual y se omite", "ya están iguales y se omiten"));
                if (linked > 0) parts.Add(Count(linked, "usa la del dibujo", "usan la del dibujo"));
                if (skipped > 0) parts.Add(Count(skipped, "no se importa", "no se importan"));
                return parts.Count == 0 ? "No se agrega ninguna variable." : Capital(string.Join("; ", parts)) + ".";
            }
        }

        /// <summary>
        /// The rows to add to the draft, each with a key <paramref name="mintKey"/> gives, in an order where a variable comes after the ones
        /// its formula uses. Every reference of a formula follows the key of the draft its variable lands in: a new row, or the variable of the
        /// draft it is linked to. Empty when the plan cannot be applied.
        /// </summary>
        public IReadOnlyList<LibraryImportRow> Rows(Func<string> mintKey)
        {
            if (!CanApply) return Array.Empty<LibraryImportRow>();
            if (mintKey == null) throw new ArgumentNullException(nameof(mintKey));
            var entryOf = Entries.ToDictionary(e => e.FileKey, StringComparer.OrdinalIgnoreCase);
            var keyOf = new Dictionary<string, string>(_linkedKey, StringComparer.OrdinalIgnoreCase);
            var added = _order.Where(v => entryOf[v.Id.Value].IsAdded).ToList();
            foreach (var variable in added) keyOf[variable.Id.Value] = mintKey();
            return added.Select(v => new LibraryImportRow(keyOf[v.Id.Value], entryOf[v.Id.Value].FinalName, v.Type,
                ProjectVariablesLibraryImport.KeyFormOf(v, _byKey, key => keyOf.TryGetValue(key, out var mapped) ? mapped
                    : throw new InvalidOperationException("Una fórmula de «" + v.Name + "» usa una variable que no se importa ni está en el dibujo.")))).ToList();
        }

        private static string Count(int count, string one, string many) => count.ToString(CultureInfo.InvariantCulture) + " " + (count == 1 ? one : many);

        private static string Capital(string text) => text.Length == 0 ? text : char.ToUpper(text[0], CultureInfo.CurrentCulture) + text.Substring(1);
    }

    /// <summary>
    /// Plans the import of a library into the draft of the page «Variables» (I-84, ID26). PURE.
    ///
    /// <para>The rules, and none of them replaces anything of the draft:</para>
    /// <list type="bullet">
    /// <item>what is chosen is imported with every variable its formula uses, also when that one was not chosen;</item>
    /// <item>a variable whose name the draft does not have is added;</item>
    /// <item>one whose name, type and value the draft has is not added, and what uses it uses that one;</item>
    /// <item>one whose name the draft has with another value is added with another name unless the user says to use the one of the draft or
    /// to leave it out; with another type it is never linked: it is added with another name or left out;</item>
    /// <item>a variable left out cannot be used by one that is imported: that stops the import;</item>
    /// <item>names are compared without case, as the page compares them; a removed row of the draft is not linked to.</item>
    /// </list>
    /// </summary>
    public static class ProjectVariablesLibraryImport
    {
        private const char Mark = '§';

        // The key of a variable of the library while it has none of the draft: no key of the draft has it.
        private const string Unlanded = "\u0001sin-clave\u0001";

        /// <param name="library">A library that was read.</param>
        /// <param name="chosen">The keys of the file (<see cref="LibraryImportEntry.FileKey"/>) the user chose; null chooses all.</param>
        /// <param name="draft">The variables of the draft of the page, with their key forms.</param>
        /// <param name="choices">What the user decided for each variable in conflict, by its key of the file; the default is to rename it.</param>
        /// <param name="knownOption">Whether an option of a list is among the ones of this drawing; null when it is not checked.</param>
        public static LibraryImportPlan Plan(
            ProjectVariablesLibraryRead library,
            IReadOnlyCollection<string> chosen,
            IReadOnlyList<LibraryTargetRow> draft,
            IReadOnlyDictionary<string, LibraryConflictChoice> choices = null,
            Func<VariableType, string, bool> knownOption = null)
        {
            var variables = library?.IsReadable == true ? library.Variables : Array.Empty<ProjectVariable>();
            var byKey = variables.ToDictionary(v => v.Id.Value, StringComparer.OrdinalIgnoreCase);
            var errors = new List<string>();
            if (library == null || !library.IsReadable)
            {
                errors.Add(library?.Error ?? "No hay biblioteca que importar.");
                return new LibraryImportPlan(Array.Empty<LibraryImportEntry>(), errors, byKey, new Dictionary<string, string>(), Array.Empty<ProjectVariable>());
            }

            var chosenSet = new HashSet<string>(chosen ?? byKey.Keys, StringComparer.OrdinalIgnoreCase);
            var live = (draft ?? Array.Empty<LibraryTargetRow>()).Where(r => r != null && !r.IsRemoved && !string.IsNullOrWhiteSpace(r.Name)).ToList();
            var taken = new HashSet<string>((draft ?? Array.Empty<LibraryTargetRow>()).Where(r => r != null && !string.IsNullOrWhiteSpace(r.Name)).Select(r => r.Name.Trim()),
                StringComparer.CurrentCultureIgnoreCase);

            // What is imported: the chosen ones and what their formulas use; who uses each one, to say why it comes along.
            var needed = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            var usedBy = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
            var pending = new Stack<string>(variables.Where(v => chosenSet.Contains(v.Id.Value)).Select(v => v.Id.Value).Reverse());
            while (pending.Count > 0)
            {
                var key = pending.Pop();
                if (!needed.Add(key)) continue;
                foreach (var used in ProjectVariablesLibrary.UsedIds(byKey[key].Definition))
                {
                    usedBy.TryAdd(used.Value, byKey[key].Name.Trim());
                    pending.Push(used.Value);
                }
            }

            // Deepest first: a variable is judged after the ones it uses, so «the same» compares formulas that point to the same keys.
            var order = TopologicalOrder(variables, byKey);
            var linked = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase); // key of the file → key of the draft it uses
            var judged = new Dictionary<string, (LibraryImportStatus Status, LibraryConflictChoice Choice, IReadOnlyList<LibraryConflictChoice> Choices, LibraryTargetRow Existing)>(StringComparer.OrdinalIgnoreCase);
            foreach (var variable in order)
            {
                var key = variable.Id.Value;
                if (!needed.Contains(key))
                {
                    judged[key] = (LibraryImportStatus.NotChosen, LibraryConflictChoice.Rename, Array.Empty<LibraryConflictChoice>(), null);
                    continue;
                }

                var existing = live.FirstOrDefault(r => string.Equals(r.Name.Trim(), variable.Name.Trim(), StringComparison.CurrentCultureIgnoreCase));
                if (existing == null)
                {
                    judged[key] = (LibraryImportStatus.New, LibraryConflictChoice.Rename, Array.Empty<LibraryConflictChoice>(), null);
                    continue;
                }

                if (!Compatible(existing.Type, variable.Type))
                {
                    var choice = Pick(choices, key, LibraryConflictChoice.Rename, LibraryConflictChoice.Skip);
                    judged[key] = (LibraryImportStatus.Incompatible, choice, new[] { LibraryConflictChoice.Rename, LibraryConflictChoice.Skip }, existing);
                    continue;
                }

                var keyForm = KeyFormOf(variable, byKey, used => linked.TryGetValue(used, out var mapped) ? mapped : Unlanded);
                if (SameDefinition(variable.Type, keyForm, existing.KeyForm))
                {
                    linked[key] = existing.Key;
                    judged[key] = (LibraryImportStatus.Same, LibraryConflictChoice.UseExisting, Array.Empty<LibraryConflictChoice>(), existing);
                    continue;
                }

                var decided = Pick(choices, key, LibraryConflictChoice.Rename, LibraryConflictChoice.UseExisting, LibraryConflictChoice.Skip);
                if (decided == LibraryConflictChoice.UseExisting) linked[key] = existing.Key;
                judged[key] = (LibraryImportStatus.Conflict, decided,
                    new[] { LibraryConflictChoice.Rename, LibraryConflictChoice.UseExisting, LibraryConflictChoice.Skip }, existing);
            }

            // Names: a new one keeps its own; a renamed one takes the first free «Nombre 2», «Nombre 3»…
            foreach (var variable in variables.Where(v => judged[v.Id.Value].Status == LibraryImportStatus.New)) taken.Add(variable.Name.Trim());
            var finalName = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
            foreach (var variable in variables)
            {
                var j = judged[variable.Id.Value];
                var name = variable.Name.Trim();
                if (j.Status != LibraryImportStatus.New && j.Choice == LibraryConflictChoice.Rename &&
                    (j.Status == LibraryImportStatus.Conflict || j.Status == LibraryImportStatus.Incompatible))
                {
                    var n = 2;
                    while (taken.Contains(name + " " + n.ToString(CultureInfo.InvariantCulture))) n++;
                    name = name + " " + n.ToString(CultureInfo.InvariantCulture);
                    taken.Add(name);
                }

                finalName[variable.Id.Value] = name;
            }

            // A variable left out that an imported one uses: the import stops, and says which and how to go on.
            foreach (var variable in variables)
            {
                if (!AddsRow(judged[variable.Id.Value].Status, judged[variable.Id.Value].Choice)) continue;
                foreach (var used in ProjectVariablesLibrary.UsedIds(variable.Definition))
                {
                    var u = judged[used.Value];
                    if ((u.Status == LibraryImportStatus.Conflict || u.Status == LibraryImportStatus.Incompatible) && u.Choice == LibraryConflictChoice.Skip)
                        errors.Add("«" + variable.Name.Trim() + "» usa «" + byKey[used.Value].Name.Trim() + "», que no se importa: agrégala con otro nombre"
                                   + (u.Status == LibraryImportStatus.Conflict ? " o usa la del dibujo." : "."));
                }
            }

            var entries = new List<LibraryImportEntry>();
            foreach (var variable in variables)
            {
                var key = variable.Id.Value;
                var j = judged[key];
                var shown = ProjectVariableFormulaText.Decode(KeyFormOf(variable, byKey, used => used), used => byKey.TryGetValue(used, out var v) ? v.Name : null);
                var dependency = j.Status != LibraryImportStatus.NotChosen && !chosenSet.Contains(key);
                string warning = null;
                if (knownOption != null && VariableTypes.IsChoice(variable.Type) && variable.Definition.Kind == VariableDefinitionKind.Literal &&
                    j.Status != LibraryImportStatus.NotChosen && ChoiceCodes.TextOf(variable.Definition.LiteralValue) is { } option && !knownOption(variable.Type, option))
                    warning = "La opción «" + option + "» no está en las listas de este dibujo: elige otra antes de «Actualizar».";

                entries.Add(new LibraryImportEntry(key, variable.Name.Trim(), variable.Type, shown, chosenSet.Contains(key), dependency, j.Status, j.Choice, j.Choices,
                    finalName[key], TextOf(j.Status, j.Choice, j.Existing, finalName[key], dependency ? usedBy.GetValueOrDefault(key) : null), warning));
            }

            return new LibraryImportPlan(entries, errors.Distinct().ToList(), byKey, linked, order);
        }

        /// <summary>The words of a decision, as the preview offers it.</summary>
        public static string ChoiceText(LibraryConflictChoice choice)
            => choice == LibraryConflictChoice.UseExisting ? "Usar la del dibujo" : choice == LibraryConflictChoice.Skip ? "No importarla" : "Agregar con otro nombre";

        // The sentence of the preview for one variable.
        private static string TextOf(LibraryImportStatus status, LibraryConflictChoice choice, LibraryTargetRow existing, string finalName, string usedBy)
        {
            var why = usedBy == null ? string.Empty : " La usa «" + usedBy + "».";
            switch (status)
            {
                case LibraryImportStatus.NotChosen:
                    return "No se importa.";
                case LibraryImportStatus.New:
                    return "Se agrega." + why;
                case LibraryImportStatus.Same:
                    return "Ya está en el dibujo con el mismo valor: se omite." + why;
                case LibraryImportStatus.Incompatible:
                    return "El dibujo tiene «" + existing.Name.Trim() + "» de otro tipo (" + VariableTypes.Name(existing.Type) + "): no se enlaza. "
                           + (choice == LibraryConflictChoice.Skip ? "No se importa." : "Se agrega como «" + finalName + "».") + why;
                default:
                    return "El dibujo tiene «" + existing.Name.Trim() + "» con otro valor, que no se cambia. "
                           + (choice == LibraryConflictChoice.UseExisting ? "Se usa la del dibujo."
                               : choice == LibraryConflictChoice.Skip ? "No se importa." : "Se agrega como «" + finalName + "».") + why;
            }
        }

        private static bool AddsRow(LibraryImportStatus status, LibraryConflictChoice choice)
            => status == LibraryImportStatus.New ||
               ((status == LibraryImportStatus.Conflict || status == LibraryImportStatus.Incompatible) && choice == LibraryConflictChoice.Rename);

        private static LibraryConflictChoice Pick(IReadOnlyDictionary<string, LibraryConflictChoice> choices, string key, params LibraryConflictChoice[] allowed)
            => choices != null && choices.TryGetValue(key, out var choice) && allowed.Contains(choice) ? choice : allowed[0];

        // A number links to a number (the length and the number are one «Número» since the Lote 26, ADR-0080); any other type only to itself.
        private static bool Compatible(VariableType draft, VariableType library)
            => draft == library || (VariableTypes.IsNumeric(draft) && VariableTypes.IsNumeric(library));

        // Whether a definition of the library is the one the draft has: the same text, the same number, or the same option of its list.
        private static bool SameDefinition(VariableType type, string library, string draft)
        {
            var a = (library ?? string.Empty).Trim();
            var b = (draft ?? string.Empty).Trim();
            if (string.Equals(a, b, StringComparison.Ordinal)) return true;
            if (VariableTypes.IsChoice(type)) return ChoiceCodes.Same(a, b);
            if (type == VariableType.Text) return false;
            return Number(a) is { } x && Number(b) is { } y && Math.Abs(x - y) < 1e-9;
        }

        // A number written without a formula, in inches when it carries its unit: «4», «1.2[m]», «120[cm]»; null for a formula.
        private static double? Number(string text)
        {
            if (double.TryParse(text, NumberStyles.Float, CultureInfo.InvariantCulture, out var value)) return value;
            return ProjectVariableUnits.TryNumberWithUnit(text, out _, out var inches) ? inches : (double?)null;
        }

        /// <summary>
        /// The definition of <paramref name="variable"/> in key form, with each reference as the key <paramref name="keyOf"/> gives for the key of the
        /// file it uses: «2.5[m]», «1», the text of an option, or «=» and a formula of «{§key§}».
        /// </summary>
        internal static string KeyFormOf(ProjectVariable variable, IReadOnlyDictionary<string, ProjectVariable> byKey, Func<string, string> keyOf)
        {
            var keyed = byKey.Values.Select(v => (v.Id.Value, v.Name)).ToList();
            var fileForm = ProjectVariableFormulaText.FromDefinition(variable.Definition, keyed, variable.Type);
            return Rekey(fileForm, keyOf);
        }

        // Every «{§key§}» of a key form replaced at once (never one replacement over another: a key of the file may be a key of the draft).
        private static string Rekey(string text, Func<string, string> keyOf)
        {
            text ??= string.Empty;
            var result = new StringBuilder();
            var at = 0;
            while (at < text.Length)
            {
                var open = text.IndexOf("{" + Mark, at, StringComparison.Ordinal);
                var close = open < 0 ? -1 : text.IndexOf(Mark + "}", open + 2, StringComparison.Ordinal);
                if (open < 0 || close < 0)
                {
                    result.Append(text, at, text.Length - at);
                    break;
                }

                var key = text.Substring(open + 2, close - open - 2);
                result.Append(text, at, open - at).Append('{').Append(Mark).Append(keyOf(key) ?? key).Append(Mark).Append('}');
                at = close + 2;
            }

            return result.ToString();
        }

        // The variables of the library, each after the ones its formula uses; the library has no circle (Read refuses one).
        private static IReadOnlyList<ProjectVariable> TopologicalOrder(IReadOnlyList<ProjectVariable> variables, IReadOnlyDictionary<string, ProjectVariable> byKey)
        {
            var order = new List<ProjectVariable>();
            var done = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

            void Visit(ProjectVariable variable)
            {
                if (!done.Add(variable.Id.Value)) return;
                foreach (var used in ProjectVariablesLibrary.UsedIds(variable.Definition))
                    if (byKey.TryGetValue(used.Value, out var next)) Visit(next);
                order.Add(variable);
            }

            foreach (var variable in variables) Visit(variable);
            return order;
        }
    }
}
