using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text;
using RackCad.Application.Persistence;

namespace RackCad.Application.Renaming
{
    /// <summary>One rack of the batch, in its place, and whether it takes part.</summary>
    public sealed record RackRenameEntry(string RackId, bool IsIncluded);

    /// <summary>
    /// What the user asks for: what was picked, the order it is named in and the racks in that order, how they are named, and the racks with work the
    /// window has not written, each with its reason.
    /// </summary>
    public sealed record RackRenameRequest(
        RackRenameSelection Selection, RackRenameOrder Order, IReadOnlyList<RackRenameEntry> Entries, RackNameOptions Options, IReadOnlyDictionary<string, string> Drafts)
    {
        /// <summary>
        /// The same on what the drawing has now of what was picked: a direction is followed from where each rack is, and what the user put by hand stays.
        /// </summary>
        public RackRenameRequest Now(IReadOnlyList<RackRenamePicked> found)
        {
            var selection = Selection.Now(found);
            if (Order == RackRenameOrder.Manual) return this with { Selection = selection };
            var entries = Entries.ToDictionary(entry => entry.RackId, StringComparer.OrdinalIgnoreCase);
            return this with { Selection = selection, Entries = RackRenameOrdering.Order(selection.Picks, Order).RackIds.Select(rackId => entries[rackId]).ToList() };
        }
    }

    public enum RackRenameRowState
    {
        Renamed,
        Unchanged,
        Excluded,
        Error,
    }

    /// <summary>One line of the preview. <see cref="NewName"/> is null when the rack takes none; <see cref="Message"/> is an error or a warning.</summary>
    public sealed record RackRenameRow(string RackId, int Order, string CurrentName, string System, string Fondos, string NewName, RackRenameRowState State, string Message);

    /// <summary>
    /// What one definition has when it ends; <see cref="BlockName"/> is null when it keeps the one it has, and <see cref="LabelKey"/> when it has no
    /// label. A label that already says its text is not drawn again (<see cref="DrawsLabel"/>), and it is read back all the same.
    /// </summary>
    public sealed record RackRenameWrite(string DefinitionKey, RackEmbedDocument Embed, string BlockName, string LabelKey, string LabelText, bool DrawsLabel);

    /// <summary>
    /// The whole renaming of a batch, worked out and nothing written (I-81 §1 and §2.6). The preview shows it, the approval is of it and what is
    /// applied is it: <see cref="Signature"/> says whether one made again on a fresh read of the drawing is the same.
    /// </summary>
    public sealed class RackRenamePlan
    {
        private readonly RackRenameReading _reading;
        private readonly IReadOnlyList<(RackRenameRack Rack, string Name)> _changes;
        private readonly IReadOnlyDictionary<string, string> _blockNames;
        private readonly Lazy<string> _signature;

        private RackRenamePlan(
            RackRenameReading reading, RackRenameRequest request, IReadOnlyList<RackRenameRow> rows, IReadOnlyList<(RackRenameRack Rack, string Name)> changes,
            IReadOnlyDictionary<string, string> blockNames, long identifiers, IReadOnlyList<string> errors, IReadOnlyList<string> notices)
        {
            _reading = reading;
            _changes = changes;
            _blockNames = blockNames;
            Request = request;
            Rows = rows;
            IdentifierCount = identifiers;
            Errors = errors;
            Notices = notices;
            _signature = new Lazy<string>(SignatureOf);
        }

        public RackRenameRequest Request { get; }

        public IReadOnlyList<RackRenameRow> Rows { get; }

        public long IdentifierCount { get; }

        public int IncludedCount => Rows.Count(row => row.State != RackRenameRowState.Excluded);

        public int UnchangedCount => Rows.Count(row => row.State == RackRenameRowState.Unchanged);

        /// <summary>The racks that change of name.</summary>
        public int ChangeCount => _changes.Count;

        /// <summary>What stops the batch, the first one first; empty when it can be applied.</summary>
        public IReadOnlyList<string> Errors { get; }

        public IReadOnlyList<string> Notices { get; }

        public bool CanApply => Errors.Count == 0;

        /// <summary>The same for two plans made of the same on the same drawing, and only for them (I-81 §2.8). Nobody needs it until one is applied.</summary>
        public string Signature => _signature.Value;

        /// <summary>The racks that cannot take a name, and taking them out mends it. A row without a message is not one of them: the numbering is wrong for all.</summary>
        public IReadOnlyList<string> RackIdsWithErrors => Rows.Where(row => row.State == RackRenameRowState.Error && row.Message != null).Select(row => row.RackId).ToList();

        /// <summary>The name each changed rack ends with.</summary>
        public IReadOnlyDictionary<string, string> NewNames => _changes.ToDictionary(change => change.Rack.RackId, change => change.Name, StringComparer.OrdinalIgnoreCase);

        /// <summary>The plan of that request on that reading. Pure, and cheap enough to make it again on every key of a field.</summary>
        public static RackRenamePlan Of(RackRenameReading reading, RackRenameRequest request)
        {
            if (reading == null) throw new ArgumentNullException(nameof(reading));
            if (request == null) throw new ArgumentNullException(nameof(request));

            var errors = new List<string>();
            var notices = new List<string>();
            if (reading.Unreadable != null) errors.Add(reading.Unreadable);
            if (!RackNameSequence.TryCreate(request.Options, out var sequence, out var optionsError)) errors.Add(optionsError);

            var rows = new List<RackRenameRow>();
            var changes = new List<(RackRenameRack Rack, string Name)>();
            var named = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase); // the racks of the batch that end with a name of it
            var identifiers = 0L;
            string sequenceError = null;
            foreach (var entry in request.Entries)
            {
                reading.Racks.TryGetValue(entry.RackId, out var rack);
                var fondos = rack?.Fondos?.ToString(CultureInfo.InvariantCulture) ?? "—";
                RackRenameRow Row(RackRenameRowState state, string newName, string message)
                    => new RackRenameRow(entry.RackId, rows.Count + 1, rack?.Name ?? string.Empty, rack?.System ?? string.Empty, fondos, newName, state, message);

                var error = ErrorOf(rack, entry, request);
                if (!entry.IsIncluded)
                {
                    rows.Add(Row(RackRenameRowState.Excluded, null, error));
                    continue;
                }

                if (error != null)
                {
                    rows.Add(Row(RackRenameRowState.Error, null, error));
                    continue;
                }

                var count = request.Options.PerFondo ? rack.Fondos ?? 1 : 1;
                var name = sequence?.NameAt(identifiers, count);
                if (name == null)
                {
                    sequenceError ??= sequence?.LimitText;
                    rows.Add(Row(RackRenameRowState.Error, null, sequence?.LimitText));
                    identifiers += count;
                    continue;
                }

                identifiers += count;
                named[rack.RackId] = name;
                var unchanged = rack.IsNamed(name);
                if (!unchanged) changes.Add((rack, name));
                rows.Add(Row(unchanged ? RackRenameRowState.Unchanged : RackRenameRowState.Renamed, name, null));
            }

            if (sequenceError != null) errors.Add(sequenceError);
            var refused = rows.Count(row => row.State == RackRenameRowState.Error);
            if (refused > 0 && sequence != null && sequenceError == null)
                errors.Add((refused == 1 ? "Un rack incluido no se puede renombrar" : refused.ToString(CultureInfo.InvariantCulture) + " racks incluidos no se pueden renombrar") + ": mira su motivo en la tabla, o quítalos.");
            if (errors.Count == 0 && named.Count == 0) errors.Add("No hay ningún rack incluido.");
            if (errors.Count == 0 && changes.Count == 0) errors.Add("Todos los racks incluidos ya tienen ese nombre: no hay nada que cambiar.");

            // The order by hand has nothing to say. The others say what they could not do, and that is part of what is approved.
            if (request.Order != RackRenameOrder.Manual && RackRenameOrdering.Order(request.Selection.Picks, request.Order).Notice is { } order) notices.Add(order);
            Repeated(reading, named, rows, notices);
            var blockNames = BlockNamesOf(reading, changes, notices);
            LabelsNotFound(changes, notices);
            SeveralNames(changes, notices);
            if (named.Values.Any(name => name.Length != name.Trim().Length))
                notices.Add("Los nombres empiezan o terminan con un espacio. Se guardan así, pero el editor de un rack lo quita cuando lo vuelve a guardar.");
            return new RackRenamePlan(reading, request, rows, changes, blockNames, identifiers, errors, notices);
        }

        /// <summary>What is written, definition by definition. It is only worked out to apply the plan: the preview does not need it.</summary>
        public IReadOnlyList<RackRenameWrite> Writes()
        {
            if (!CanApply) throw new InvalidOperationException("Un plan con errores no se aplica.");
            var writes = new List<RackRenameWrite>();
            foreach (var (rack, name) in _changes)
            {
                foreach (var view in rack.Views)
                {
                    var label = view.Label == null ? null : RackRenameLabels.Drawn(view.Address, name);
                    writes.Add(new RackRenameWrite(
                        view.Definition.Key, RackRenameEnvelope.Renamed(view.Definition.Embed, name), _blockNames.TryGetValue(view.Definition.Key, out var blockName) ? blockName : null,
                        view.Label?.Key, label, !string.Equals(label, view.Label?.Text, StringComparison.Ordinal)));
                }
            }

            return writes;
        }

        private static string ErrorOf(RackRenameRack rack, RackRenameEntry entry, RackRenameRequest request)
        {
            if (rack == null) return "Ya no está en el dibujo.";
            if (request.Selection.IsLost(entry.RackId)) return "Lo que elegiste ya no dibuja este rack. Quítalo, o vuelve a seleccionar los racks.";
            if (rack.Error != null) return rack.Error;
            return request.Drafts != null && request.Drafts.TryGetValue(entry.RackId, out var draft) ? draft : null;
        }

        /// <summary>Names that end repeated are allowed and said: RackCad does not ask for them to be unique (I-81 §2.6).</summary>
        private static void Repeated(RackRenameReading reading, IReadOnlyDictionary<string, string> named, List<RackRenameRow> rows, List<string> notices)
        {
            var holders = reading.AllNames
                .Select(rack => named.TryGetValue(rack.RackId, out var name) ? name : rack.Name)
                .Where(name => !string.IsNullOrWhiteSpace(name))
                .GroupBy(name => name.Trim(), StringComparer.OrdinalIgnoreCase)
                .Where(group => group.Count() > 1)
                .ToDictionary(group => group.Key, group => group.Count(), StringComparer.OrdinalIgnoreCase);
            var repeated = 0;
            for (var i = 0; i < rows.Count; i++)
            {
                if (rows[i].NewName == null || !holders.ContainsKey(rows[i].NewName.Trim())) continue;
                rows[i] = rows[i] with { Message = "Otro rack del dibujo se llama igual." };
                repeated++;
            }

            if (repeated > 0)
                notices.Add((repeated == 1 ? "Un nombre nuevo ya lo tiene" : repeated.ToString(CultureInfo.InvariantCulture) + " nombres nuevos ya los tiene") + " otro rack del dibujo. Se puede aplicar: los dos se quedan con el mismo nombre.");
        }

        private static IReadOnlyDictionary<string, string> BlockNamesOf(RackRenameReading reading, IReadOnlyList<(RackRenameRack Rack, string Name)> changes, List<string> notices)
        {
            var wanted = changes
                .SelectMany(change => change.Rack.Views.Select(view => new RackRenameBlock(view.Definition.Key, view.Definition.BlockName, RackRenameBlockNames.Of(view, change.Name))))
                .ToList();
            var given = RackRenameBlockNames.Resolve(wanted, reading.Snapshot.BlockNames);
            var kept = wanted.Where(block => !given.ContainsKey(block.Key) && !string.Equals(block.Current, block.Wanted, StringComparison.Ordinal)).ToList();
            if (kept.Count > 0)
                notices.Add((kept.Count == 1 ? "El bloque «" + kept[0].Current + "» conserva" : kept.Count.ToString(CultureInfo.InvariantCulture) + " bloques conservan")
                    + " su nombre de AutoCAD, porque el nuevo lo tiene otro bloque, solo cambia mayúsculas o no es válido. El nombre del rack cambia igual.");
            return given;
        }

        private static void LabelsNotFound(IReadOnlyList<(RackRenameRack Rack, string Name)> changes, List<string> notices)
        {
            var missing = changes.Count(change => change.Rack.Views.Any(view => view.Facts.DrawsName && view.Label == null));
            if (missing > 0)
                notices.Add((missing == 1 ? "Un rack tiene" : missing.ToString(CultureInfo.InvariantCulture) + " racks tienen")
                    + " «Colocar nombre de rack» activo, pero en alguna de sus vistas la etiqueta no está o hay varios textos que podrían serlo. No se tocan: «Actualizar», en su editor, la vuelve a dibujar.");
        }

        private static void SeveralNames(IReadOnlyList<(RackRenameRack Rack, string Name)> changes, List<string> notices)
        {
            var several = changes.Count(change => change.Rack.HasSeveralNames);
            if (several > 0)
                notices.Add((several == 1 ? "Las vistas de un rack tienen" : "Las vistas de " + several.ToString(CultureInfo.InvariantCulture) + " racks tienen")
                    + " nombres distintos entre sí. Al aplicar, todas quedan con el nuevo.");
        }

        private string SignatureOf()
        {
            var text = new StringBuilder();
            void Add(string part) => text.Append(part?.Length.ToString(CultureInfo.InvariantCulture) ?? "-").Append(':').Append(part).Append('|');
            Add(_reading.Snapshot.Drawing);
            Add(Request.Options.ToString());
            var drawn = _reading.Snapshot.Selected.ToDictionary(one => one.ReferenceKey, one => one.DefinitionKey, StringComparer.Ordinal);
            foreach (var key in Request.Selection.ReferenceKeys.OrderBy(key => key, StringComparer.Ordinal)) // what was picked and is not a rack does not count
            {
                Add(key);
                Add(drawn.TryGetValue(key, out var definition) ? definition : null);
            }

            foreach (var row in Rows)
            {
                foreach (var part in new[] { row.RackId, row.CurrentName, row.System, row.Fondos, row.NewName, row.State.ToString(), row.Message }) Add(part);
            }

            foreach (var notice in Notices.Concat(Errors)) Add(notice);
            // Every definition of the racks that take part, also of those that already have their name: the approval was of them as they were.
            var included = Request.Entries.Where(entry => entry.IsIncluded && _reading.Racks.ContainsKey(entry.RackId)).SelectMany(entry => _reading.Racks[entry.RackId].Views);
            foreach (var view in included.OrderBy(view => view.Definition.Key, StringComparer.Ordinal))
            {
                Add(view.Definition.Key);
                Add(view.Fingerprint);
                Add(view.Definition.BlockName);
                Add(view.Definition.ReferenceCount.ToString(CultureInfo.InvariantCulture));
                Add(_blockNames.TryGetValue(view.Definition.Key, out var blockName) ? blockName : null);
                Add(view.Label?.Key);
                Add(view.Label?.Text);
            }

            return text.ToString();
        }
    }
}
