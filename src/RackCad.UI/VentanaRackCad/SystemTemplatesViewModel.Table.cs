using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using RackCad.Application.Catalogs;
using RackCad.Application.ProjectVariables;
using RackCad.Application.Systems.Selective;
using RackCad.Application.VentanaRackCad;
using RackCad.Domain.Systems.Selective;

namespace RackCad.UI.VentanaRackCad
{
    /// <summary>
    /// The table of a frente or level template (I-74 Lote 24, ADR-0070, which changes the screen of ADR-0066): its variables are written in it, and
    /// there is no other form of the same template. A box takes a number, or «=» and a variable or a formula; a list has «Variable…» as its last
    /// option; the line under each row says what governs a cell and its value in force. The first row, «Todos», writes in every level at once, as
    /// «Todos los niveles» of the section there was: a level whose value is the one «Todos» gives is gray, and a column whose levels differ says
    /// «varía» in «Todos». Above the table, «Niveles», «Larguero a piso» and its elevation, of a frente only. The registry of the drawing, the
    /// links and the racks are the ones of always: only the window changed.
    /// </summary>
    public sealed partial class SystemTemplatesViewModel
    {
        private const string AllLevelsText = "todos los niveles";
        private const string SafetyOfRack = "RACK";
        private const string SafetyWith = "CON";
        private const string SafetyWithout = "SIN";
        private const string NoBeamLockText = "Sin larguero: el nivel va en el piso.";

        // The boxes of numbers of a level, in the order of the columns.
        private static readonly NumberColumn Front = new NumberColumn("front", "Frente", "Frente de tarima", SystemTemplateLinkedProperties.PalletFront, "in",
            level => SystemLevelRow.Num(level.Pallet?.Frente ?? 0), Positive((level, value) => level.Pallet.Frente = value.Value, "Frente de tarima inválido."));

        private static readonly NumberColumn Height = new NumberColumn("height", "Alto", "Alto de tarima", SystemTemplateLinkedProperties.PalletHeight, "in",
            level => SystemLevelRow.Num(level.Pallet?.Alto ?? 0), Positive((level, value) => level.Pallet.Alto = value.Value, "Alto de tarima inválido."));

        private static readonly NumberColumn Count = new NumberColumn("count", "Tarimas", "Tarimas por nivel", SystemTemplateLinkedProperties.PalletCount, string.Empty,
            level => level.PalletCount.ToString(CultureInfo.InvariantCulture), Whole);

        private static readonly NumberColumn Length = new NumberColumn("length", "Largo", "Largo de larguero", SystemTemplateLinkedProperties.BeamLength, "in",
            level => level.BeamLengthOverride.HasValue ? SystemLevelRow.Num(level.BeamLengthOverride.Value) : string.Empty,
            Positive((level, value) => level.BeamLengthOverride = value, "Largo de larguero inválido (vacío = auto).", blank: true));

        private static readonly NumberColumn Clear = new NumberColumn("clear", "Claro", "Claro debajo", SystemTemplateLinkedProperties.Clear, "in",
            level => level.ClearOverride.HasValue ? SystemLevelRow.Num(level.ClearOverride.Value) : string.Empty,
            Positive((level, value) => level.ClearOverride = value, "Claro inválido (vacío = auto).", blank: true));

        private IReadOnlyList<SystemLevelRow> _levelRows = Array.Empty<SystemLevelRow>();
        private SystemLevelRow _allLevelsRow;
        private string _rowsOf;
        private DynamicFieldItem _levelsField;
        private DynamicFieldItem _floorBeamRiseField;
        private SelectiveLinkedFieldItem _floorBeamVariable;

        /// <summary>The levels, the top one first, as the matrix of the rack.</summary>
        public IReadOnlyList<SystemLevelRow> LevelRows => _levelRows;

        /// <summary>«Todos», the first row: null when the template has one level.</summary>
        public SystemLevelRow AllLevelsRow => _allLevelsRow;

        public bool HasAllLevelsRow => _allLevelsRow != null;

        /// <summary>«Niveles» of a frente: a number, or «=» and a variable or a formula; null in a level template.</summary>
        public DynamicFieldItem LevelsField => _levelsField;

        /// <summary>The elevation of the larguero a piso of a frente; null in a level template.</summary>
        public DynamicFieldItem FloorBeamRiseField => _floorBeamRiseField;

        /// <summary>«Variable…» of «Larguero a piso», under its box; null when the variables of the drawing were not read, and in a level template.</summary>
        public SelectiveLinkedFieldItem FloorBeamVariable => _floorBeamVariable;

        // The variables of the drawing were read: every cell takes «=».
        private bool ReadsVariables => _links?.Offers(SystemTemplateLinkedProperties.PalletFront) == true;

        private void PlaceTable()
        {
            if (Selected != null) _ = Editor; // with its fields
            PlaceFrenteFields();
            var sameTemplate = SelectiveSystemTemplates.SameId(_rowsOf, _selectedId);
            var (all, next) = BuildRows();
            if (next.Count > 0 && next.Count == _levelRows.Count && sameTemplate)
            {
                for (var i = 0; i < next.Count; i++) _levelRows[i].Refresh(next[i]);
            }
            else
            {
                _levelRows = next;
                OnPropertyChanged(nameof(LevelRows));
            }

            if (all != null && _allLevelsRow != null && sameTemplate) _allLevelsRow.Refresh(all);
            else if (!ReferenceEquals(all, _allLevelsRow))
            {
                _allLevelsRow = all;
                OnPropertyChanged(nameof(AllLevelsRow));
                OnPropertyChanged(nameof(HasAllLevelsRow));
            }

            _rowsOf = _selectedId;

            // A level that left takes with it what was written in its cells and not confirmed: it is said, and it stops no save.
            if (_links == null) return;
            _links.DropGone(string.Empty);
            if (_links.TakeDropped() is { Length: > 0 } dropped) _page.Say(DraftLinkFields.Join(_page.Message, dropped), _page.MessageIsError);
        }

        // ------------------------------------------------------------------ above the table

        private void PlaceFrenteFields()
        {
            DynamicFieldItem levels = null, rise = null;
            SelectiveLinkedFieldItem floorBeam = null;
            if (Selected is { Kind: DrawingSystemTemplateKind.Frente } template)
            {
                levels = _links.Linkable(new DynamicFieldItem("levels", "Niveles", string.Empty, template.Levels.Count.ToString(CultureInfo.InvariantCulture), string.Empty,
                    WriteLevelCount, !CanEdit || (!ReadsVariables && LevelsAreGoverned)), SystemTemplateLinkedProperties.Levels);
                rise = _links.Linkable(new DynamicFieldItem("floorBeamRise", "Elevación del larguero a piso", "in", DrawingSystemTemplateFacts.Num(template.FloorBeamRise),
                    string.Empty, WriteFloorBeamRise, !CanEdit || (!ReadsVariables && IsGoverned(SystemTemplateLinkedProperties.FloorBeamRise))),
                    SystemTemplateLinkedProperties.FloorBeamRise);
                floorBeam = (_links.LinkBeside("floorBeam", SelectiveEditorViewModel.YesNoLinkLabel, SystemTemplateLinkedProperties.FloorBeam) as SelectiveElementFieldItem)
                    ?.Linked?.UnderItsControl();
            }

            KeepField(ref _levelsField, levels, nameof(LevelsField));
            KeepField(ref _floorBeamRiseField, rise, nameof(FloorBeamRiseField));
            if (ReferenceEquals(_floorBeamVariable, floorBeam)) return;
            _floorBeamVariable = floorBeam;
            OnPropertyChanged(nameof(FloorBeamVariable));
        }

        // A box of always is refreshed where it is, so the one that has the focus is not made again; a linkable one is the same item while it lives.
        private void KeepField(ref DynamicFieldItem field, DynamicFieldItem next, string name)
        {
            if (field != null && next != null && field.GetType() == typeof(DynamicFieldItem) && next.GetType() == typeof(DynamicFieldItem))
            {
                field.Refresh(next);
                return;
            }

            if (ReferenceEquals(field, next)) return;
            field = next;
            OnPropertyChanged(name);
        }

        // «Niveles» by hand: levels on top, or the top ones go, as «Añadir nivel» and «Quitar» do it.
        private string WriteLevelCount(string text)
        {
            if (!int.TryParse(text?.Trim(), NumberStyles.Integer, CultureInfo.InvariantCulture, out var count) || count < 1) return "Niveles inválido (mínimo 1).";
            if (!CanEdit || Selected == null || !IsFrente) return WaitText;
            if (count == Selected.Levels.Count) return null;
            return Change(_ =>
            {
                while (Editor.Template.Levels.Count < count) Editor.AddLevel();
                while (Editor.Template.Levels.Count > count) Editor.RemoveLevel(Editor.Template.Levels.Count - 1);
            });
        }

        private string WriteFloorBeamRise(string text)
        {
            if (!double.TryParse(text?.Trim().Replace(',', '.'), NumberStyles.Float, CultureInfo.InvariantCulture, out var rise) || !(rise >= 0.0) || double.IsInfinity(rise))
                return "Elevación inválida (número ≥ 0).";
            if (!CanEdit || Selected == null || !IsFrente) return WaitText;
            return rise.Equals(Selected.FloorBeamRise) ? null : Change(t => t.FloorBeamRise = rise);
        }

        // ------------------------------------------------------------------ the rows

        private (SystemLevelRow All, IReadOnlyList<SystemLevelRow> Levels) BuildRows()
        {
            var template = Selected;
            if (template == null) return (null, Array.Empty<SystemLevelRow>());
            var catalog = _catalog();
            var beams = (catalog.BeamProfiles ?? Enumerable.Empty<BeamProfileCatalogEntry>()).Where(b => !string.IsNullOrWhiteSpace(b?.Id)).Select(b => b.Id.Trim())
                .Distinct(StringComparer.OrdinalIgnoreCase).ToList();
            var every = Enumerable.Range(0, template.Levels.Count).ToList();
            var withBeam = every.Where(index => !OnTheFloor(template, index)).ToList(); // the ones that show a parrilla and a tope
            var hasAll = every.Count > 1;

            // What «Todos» gives to every level of a column: the same value, and the same variable or none.
            bool Same(PropertyId measure, IReadOnlyList<int> levels, Func<int, string> shown) => hasAll && SameIn(measure, levels, shown);
            var same = new Dictionary<string, bool>(StringComparer.Ordinal);
            foreach (var column in new[] { Front, Height, Count, Length, Clear })
                same[column.Key] = Same(column.Measure, every, index => column.Text(template.Levels[index]));
            same["beam"] = Same(SystemTemplateLinkedProperties.Beam, every, index => BeamKey(template.Levels[index]));
            same["back"] = Same(SystemTemplateLinkedProperties.BackBeam, every, index => BackKey(template.Levels[index]));
            same["peralte"] = Same(SystemTemplateLinkedProperties.BeamPeralte, every, index => DrawingSystemTemplateFacts.Num(template.Levels[index].BeamPeralte));
            same["parrilla"] = Same(SystemTemplateLinkedProperties.Parrilla, withBeam, index => SafetyKey(SelectiveSystemTemplates.SafetyAt(template, index).Parrilla));
            same["tope"] = Same(SystemTemplateLinkedProperties.Tope, withBeam, index => SafetyKey(SelectiveSystemTemplates.SafetyAt(template, index).Tope));

            // The parrilla and the tope a row shows are of its levels with a larguero; the ones it writes, of «Todos», are of all its levels, also N1 of
            // a frente with no larguero a piso, as «Todos los niveles» of the section there was wrote them (review of the Lote 24, 1).
            SystemLevelRow Row(IReadOnlyList<int> levels, IReadOnlyList<int> safety, IReadOnlyList<int> written, bool all)
            {
                bool Varies(string key) => all && !same[key];
                bool Muted(string key) => !all && same[key];
                bool SafetyMuted(string key) => Muted(key) && safety.Count > 0;
                var index = all ? -1 : levels[0];
                return new SystemLevelRow(index, levels.Select(i => template.Levels[i]).ToList(),
                    !all && CanEdit && template.Kind == DrawingSystemTemplateKind.Frente && template.Levels.Count > 1 && !LevelsAreGoverned, all ? string.Empty : GovernedTextOf(index),
                    NumberCell(Front, levels, all, Varies("front"), Muted("front")),
                    NumberCell(Height, levels, all, Varies("height"), Muted("height")),
                    NumberCell(Count, levels, all, Varies("count"), Muted("count")),
                    BeamCell(levels, all, beams, Varies("beam"), Muted("beam")),
                    BackCell(levels, all, beams, Varies("back"), Muted("back")),
                    PeralteCell(levels, all, catalog, Varies("peralte"), Muted("peralte")),
                    NumberCell(Length, levels, all, Varies("length"), Muted("length")),
                    NumberCell(Clear, levels, all, Varies("clear"), Muted("clear")),
                    SafetyCell("parrilla", "Parrilla", true, SystemTemplateLinkedProperties.Parrilla, levels, safety, written, all, Varies("parrilla"), SafetyMuted("parrilla")),
                    SafetyCell("tope", "Tope", false, SystemTemplateLinkedProperties.Tope, levels, safety, written, all, Varies("tope"), SafetyMuted("tope")));
            }

            var rows = every.Select(index =>
            {
                var safety = withBeam.Contains(index) ? new[] { index } : Array.Empty<int>();
                return Row(new[] { index }, safety, safety, all: false);
            }).ToList();
            rows.Reverse(); // the top level first, as the matrix of the rack
            return (hasAll ? Row(every, withBeam, every, all: true) : null, rows);
        }

        // The levels of a column are the same: one value, and either no variable or the same one in all of them.
        private bool SameIn(PropertyId measure, IReadOnlyList<int> levels, Func<int, string> shown)
        {
            if (levels.Count == 0 || levels.Select(shown).Distinct(StringComparer.Ordinal).Count() > 1) return false;
            var elements = levels.Select(index => SystemTemplateLinkedProperties.At(measure, index)).ToList();
            var linked = elements.Count(Editor.IsLinked);
            if (linked == 0) return true;
            if (linked < elements.Count) return false;
            var state = Editor.StateOf(elements);
            return !state.IsVaried && !state.VariesLinked;
        }

        // N1 of a frente with no «larguero a piso» rests on the floor: no larguero, so no parrilla nor tope there.
        private static bool OnTheFloor(DrawingSystemTemplate template, int index) => template.Kind == DrawingSystemTemplateKind.Frente && !template.FloorBeam && index == 0;

        private static string Label(int index) => "N" + (index + 1).ToString(CultureInfo.InvariantCulture);

        private static string Of(IReadOnlyList<int> levels, bool all) => all ? AllLevelsText : Label(levels[0]);

        private static string KeyOf(string key, IReadOnlyList<int> levels, bool all) => key + (all ? "*" : levels[0].ToString(CultureInfo.InvariantCulture));

        // Why a value was not written in one of the levels of «Todos»: the level says which.
        private static string Refused(IReadOnlyList<int> levels, int index, string refusal) => levels.Count == 1 ? refusal : Label(index) + ": " + refusal;

        // Without the variables of the drawing: what a variable gives to the level, which is not changed here; empty with them, or with nothing governed.
        private string GovernedTextOf(int level)
        {
            if (ReadsVariables) return string.Empty;
            var governed = SystemTemplateLinkedProperties.OfLevels.Where(measure => IsGoverned(measure, level)).Select(NameOf).ToList();
            return governed.Count == 0 ? string.Empty : "Con variable: " + UpdateAllText.List(governed) + ". " + NoVariablesText;
        }

        // A value of the levels of a row: null when it went to the draft, or why not.
        private string SetLevels(IReadOnlyList<int> levels, Action<DrawingSystemTemplate> write)
        {
            if (!CanEdit || Selected == null || levels.Count == 0 || levels.Any(index => index < 0 || index >= Selected.Levels.Count)) return WaitText;
            return Change(write);
        }

        // ------------------------------------------------------------------ the boxes of numbers

        private TemplateCellItem NumberCell(NumberColumn column, IReadOnlyList<int> levels, bool all, bool varies, bool muted)
        {
            var template = Selected;
            var texts = levels.Select(index => column.Text(template.Levels[index])).Distinct(StringComparer.Ordinal).ToList();

            // Without the variables of the drawing, what a variable gives is only read: in «Todos», when it gives it to any level.
            var readOnly = !CanEdit || (!ReadsVariables && levels.Any(index => IsGoverned(column.Measure, index)));
            var field = new DynamicFieldItem(KeyOf(column.Key, levels, all), column.Label + " de " + Of(levels, all), column.Unit, texts.Count == 1 ? texts[0] : string.Empty,
                string.Empty, text => WriteNumber(column, levels, text), readOnly);
            return new TemplateCellItem(column.Column, _links.Linkable(field, column.Measure, levels.Select(SelectivePlace.TemplateLevel).ToList()), varies, muted);
        }

        private string WriteNumber(NumberColumn column, IReadOnlyList<int> levels, string text)
        {
            var (write, invalid) = column.Parse(text);
            return invalid ?? SetLevels(levels, template =>
            {
                foreach (var index in levels) write(template.Levels[index]);
            });
        }

        private static Func<string, (Action<SelectiveCell> Write, string Invalid)> Positive(Action<SelectiveCell, double?> put, string invalid, bool blank = false)
            => text =>
            {
                if (blank && string.IsNullOrWhiteSpace(text)) return (level => put(level, null), null);
                if (!double.TryParse(text?.Trim().Replace(',', '.'), NumberStyles.Float, CultureInfo.InvariantCulture, out var value) || double.IsInfinity(value) || !(value > 0.0))
                    return (null, invalid);
                return (level => put(level, value), null);
            };

        private static (Action<SelectiveCell> Write, string Invalid) Whole(string text)
            => int.TryParse(text?.Trim(), NumberStyles.Integer, CultureInfo.InvariantCulture, out var count) && count >= 1
                ? (level => level.PalletCount = count, null)
                : (null, "Tarimas por nivel inválido (mínimo 1).");

        // ------------------------------------------------------------------ the lists

        // A list of a row, with «Variable…» when the variables of the drawing were read. Without them «Todos» is not written over a level that a variable
        // gives: there is no way here to take the variable away.
        private TemplateCellItem ListCell(string column, SelectiveChoiceItem list, PropertyId measure, IReadOnlyList<int> levels, bool all, bool varies, bool muted,
            string locked = null, string unit = null)
        {
            var cell = _links.WithVariable(list, list.Key, measure, levels.Select(SelectivePlace.TemplateLevel).ToList(), locked, unit);
            if (all && !ReadsVariables && levels.Any(index => IsGoverned(measure, index))) cell.SetReadOnly(true);
            return new TemplateCellItem(column, cell, varies, muted);
        }

        // The value every level of the list has; null when they differ.
        private static string Common(IEnumerable<string> values)
        {
            var distinct = values.Distinct(StringComparer.Ordinal).ToList();
            return distinct.Count == 1 ? distinct[0] : null;
        }

        private static string BeamKey(SelectiveCell level) => level.BeamId?.Trim().ToUpperInvariant();

        private static string BackKey(SelectiveCell level) => string.IsNullOrWhiteSpace(level.BackBeamId) ? SameAsFront : level.BackBeamId.Trim().ToUpperInvariant();

        private TemplateCellItem BeamCell(IReadOnlyList<int> levels, bool all, IReadOnlyList<string> beams, bool varies, bool muted)
        {
            var template = Selected;
            var common = Common(levels.Select(index => BeamKey(template.Levels[index])));
            var options = beams.Select(b => new SelectiveChoiceOption(b.ToUpperInvariant(), b)).ToList();
            var id = common == null ? null : template.Levels[levels[0]].BeamId.Trim();
            if (!string.IsNullOrWhiteSpace(id) && !beams.Any(b => string.Equals(b, id, StringComparison.OrdinalIgnoreCase)))
                options.Insert(0, new SelectiveChoiceOption(common, id + " (no está en el catálogo)"));
            var list = new SelectiveChoiceItem(KeyOf("beam", levels, all), "Larguero de " + Of(levels, all), options, common, string.Empty,
                key => SetBeams(levels, beams.FirstOrDefault(b => string.Equals(b, key, StringComparison.OrdinalIgnoreCase)) ?? key), !CanEdit);
            return ListCell("Larguero", list, SystemTemplateLinkedProperties.Beam, levels, all, varies, muted);
        }

        private TemplateCellItem BackCell(IReadOnlyList<int> levels, bool all, IReadOnlyList<string> beams, bool varies, bool muted)
        {
            var template = Selected;
            var front = Common(levels.Select(index => BeamKey(template.Levels[index])));
            var options = new[] { new SelectiveChoiceOption(SameAsFront, "Igual que el delantero") }
                .Concat(beams.Where(b => front == null || b.ToUpperInvariant() != front).Select(b => new SelectiveChoiceOption(b.ToUpperInvariant(), b))).ToList();
            var list = new SelectiveChoiceItem(KeyOf("back", levels, all), "Larguero trasero de " + Of(levels, all), options,
                Common(levels.Select(index => BackKey(template.Levels[index]))), string.Empty,
                key => SetBacks(levels, key == SameAsFront ? null : beams.FirstOrDefault(b => string.Equals(b, key, StringComparison.OrdinalIgnoreCase)) ?? key), !CanEdit);
            return ListCell("Trasero", list, SystemTemplateLinkedProperties.BackBeam, levels, all, varies, muted);
        }

        // The peraltes every larguero of the row admits; the one they have, also when the catalog does not admit it.
        private TemplateCellItem PeralteCell(IReadOnlyList<int> levels, bool all, RackCatalog catalog, bool varies, bool muted)
        {
            var template = Selected;
            var allowed = levels.Select(index => Peraltes(catalog, template.Levels[index].BeamId).Select(DrawingSystemTemplateFacts.Num).ToList())
                .Aggregate((IEnumerable<string> first, IEnumerable<string> next) => first.Intersect(next, StringComparer.Ordinal)).Distinct(StringComparer.Ordinal).ToList();
            var common = Common(levels.Select(index => DrawingSystemTemplateFacts.Num(template.Levels[index].BeamPeralte)));
            if (common != null && !allowed.Contains(common)) allowed.Insert(0, common);
            var list = new SelectiveChoiceItem(KeyOf("peralte", levels, all), "Peralte de " + Of(levels, all), allowed.Select(p => new SelectiveChoiceOption(p, p + " in")).ToList(),
                common, string.Empty, key => SetPeraltes(levels, double.Parse(key, CultureInfo.InvariantCulture)), !CanEdit);
            return ListCell("Peralte", list, SystemTemplateLinkedProperties.BeamPeralte, levels, all, varies, muted, unit: "in");
        }

        // «Cada rack», «Con», «Sin»; a level with no larguero shows «Sin larguero» and is not chosen. «Todos» shows what its levels with a larguero
        // have, and writes in all of them (<paramref name="written"/>).
        private TemplateCellItem SafetyCell(string key, string column, bool parrilla, PropertyId measure, IReadOnlyList<int> levels, IReadOnlyList<int> safety,
            IReadOnlyList<int> written, bool all, bool varies, bool muted)
        {
            var template = Selected;
            var label = column + " de " + Of(levels, all);
            if (safety.Count == 0)
            {
                var floor = new SelectiveChoiceItem(KeyOf(key, levels, all), label, new[] { new SelectiveChoiceOption(SafetyOfRack, "Sin larguero") }, SafetyOfRack, string.Empty,
                    _ => null, isReadOnly: true);
                return ListCell(column, floor, measure, levels, all, varies, muted, locked: levels.Any(index => IsGoverned(measure, index)) ? null : NoBeamLockText);
            }

            var options = new[]
            {
                new SelectiveChoiceOption(SafetyOfRack, "Cada rack"),
                new SelectiveChoiceOption(SafetyWith, "Con"),
                new SelectiveChoiceOption(SafetyWithout, "Sin"),
            };
            var says = safety.Select(index => SelectiveSystemTemplates.SafetyAt(template, index)).Select(at => SafetyKey(parrilla ? at.Parrilla : at.Tope));
            var list = new SelectiveChoiceItem(KeyOf(key, levels, all), label, options, Common(says), string.Empty, value => SetSafeties(written, parrilla, value), !CanEdit);
            return ListCell(column, list, measure, written, all, varies, muted);
        }

        private static string SafetyKey(bool? value) => value == true ? SafetyWith : value == false ? SafetyWithout : SafetyOfRack;

        private static IReadOnlyList<double> Peraltes(RackCatalog catalog, string beamId)
            => PeralteList.Parse(catalog.BeamProfiles?.FirstOrDefault(b => string.Equals(b?.Id?.Trim(), beamId?.Trim(), StringComparison.OrdinalIgnoreCase))?.Peraltes);

        // As the cell of a rack (SelectiveDraftEditor.SetBeam): a peralte the new larguero does not allow becomes its first allowed one, and a back larguero
        // equal to the new front one goes back to «igual que el delantero». What a variable gives to the back larguero or to the peralte is judged by the
        // draft, with the value it gives (I-74 Lote 21).
        private string SetBeams(IReadOnlyList<int> levels, string beamId)
        {
            var catalog = _catalog();
            var template = Selected;
            if (template == null) return null;
            foreach (var index in levels)
            {
                var level = template.Levels.ElementAtOrDefault(index);
                if (level == null) return null;
                var allowed = Peraltes(catalog, beamId);
                var peralte = allowed.Count > 0 && !allowed.Any(p => p.Equals(level.BeamPeralte)) ? allowed[0] : level.BeamPeralte;
                var back = string.Equals(level.BackBeamId?.Trim(), beamId, StringComparison.OrdinalIgnoreCase) ? null : level.BackBeamId;
                var governed = IsGoverned(SystemTemplateLinkedProperties.BackBeam, index) || IsGoverned(SystemTemplateLinkedProperties.BeamPeralte, index);
                if (!governed && SelectiveBackBeam.Refusal(catalog, back, beamId, peralte) is { } refusal) return Refused(levels, index, refusal);
            }

            return SetLevels(levels, _ =>
            {
                foreach (var index in levels) Editor.PutBeam(index, beamId);
            });
        }

        private string SetBacks(IReadOnlyList<int> levels, string backId)
        {
            var template = Selected;
            if (template == null) return null;
            foreach (var index in levels)
            {
                var level = template.Levels.ElementAtOrDefault(index);
                if (level == null) return null;
                if (SelectiveBackBeam.Refusal(_catalog(), SelectiveBackBeam.Own(backId, level.BeamId), level.BeamId, level.BeamPeralte) is { } refusal)
                    return Refused(levels, index, refusal);
            }

            return SetLevels(levels, draft =>
            {
                foreach (var index in levels) draft.Levels[index].BackBeamId = SelectiveBackBeam.Own(backId, draft.Levels[index].BeamId);
            });
        }

        private string SetPeraltes(IReadOnlyList<int> levels, double peralte)
        {
            var template = Selected;
            if (template == null) return null;
            foreach (var index in levels)
            {
                var level = template.Levels.ElementAtOrDefault(index);
                if (level == null) return null;
                if (SelectiveBackBeam.Refusal(_catalog(), level.BackBeamId, level.BeamId, peralte) is { } refusal) return Refused(levels, index, refusal);
            }

            return SetLevels(levels, draft =>
            {
                foreach (var index in levels) draft.Levels[index].BeamPeralte = peralte;
            });
        }

        // The parrilla or the tope of the levels of a row (I-76).
        private string SetSafeties(IReadOnlyList<int> levels, bool parrilla, string key)
        {
            var value = key == SafetyWith ? true : key == SafetyWithout ? false : (bool?)null;
            return SetLevels(levels, draft =>
            {
                foreach (var index in levels)
                {
                    var now = SelectiveSystemTemplates.SafetyAt(draft, index);
                    SelectiveSystemTemplates.SetSafety(draft, index, parrilla ? value : now.Parrilla, parrilla ? now.Tope : value);
                }
            });
        }

        /// <summary>A box of numbers of the levels: its column, its field, how the template has it, and how a text becomes the value of a level.</summary>
        private sealed class NumberColumn
        {
            internal NumberColumn(string key, string column, string label, PropertyId measure, string unit, Func<SelectiveCell, string> text,
                Func<string, (Action<SelectiveCell> Write, string Invalid)> parse)
            {
                Key = key;
                Column = column;
                Label = label;
                Measure = measure;
                Unit = unit;
                Text = text;
                Parse = parse;
            }

            internal string Key { get; }

            internal string Column { get; }

            internal string Label { get; }

            internal PropertyId Measure { get; }

            internal string Unit { get; }

            internal Func<SelectiveCell, string> Text { get; }

            internal Func<string, (Action<SelectiveCell> Write, string Invalid)> Parse { get; }
        }
    }
}
