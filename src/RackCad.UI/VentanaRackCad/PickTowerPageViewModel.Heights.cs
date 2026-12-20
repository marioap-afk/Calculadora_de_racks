using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using RackCad.Application.ProjectVariables;
using RackCad.Application.Systems.PickTower;
using RackCad.Domain.Systems.PickTower;

namespace RackCad.UI.VentanaRackCad
{
    /// <summary>One header of one line in the table of heights of «Avanzado».</summary>
    public sealed record PickTowerHeaderCell(string Text, bool IsThere, bool IsOwn, bool IsSelected, string Name);

    /// <summary>
    /// I-79 (Lote 11): «Altura por cabecera y línea» of «Avanzado»: a table of the lines of posts (P1 before front 1) by the headers of a line, from side
    /// A to side B, with the height of each one. It is chosen as the matrix (a click, Ctrl, Mayús, the heads) and one box writes the height of all that is
    /// chosen; emptied, they have the one of the tower again.
    /// </summary>
    public sealed partial class PickTowerPageViewModel
    {
        private const string HeaderHeightKey = "headerHeight";

        private readonly List<PickTowerHeaderKey> _headers = new List<PickTowerHeaderKey>();
        private IReadOnlyList<PickTowerModule> _headerModules = Array.Empty<PickTowerModule>();
        private PickTowerView _advancedView;
        private bool _advancedBuilt;

        /// <summary>The table has other heights, another choice or another size.</summary>
        public event Action HeadersChanged;

        /// <summary>The lines of posts: one more than the fronts.</summary>
        public int HeaderLines => MatrixFronts + 1;

        public int HeaderRows => _headerModules.Count;

        internal IReadOnlyList<PickTowerHeaderKey> ChosenHeaders => _headers;

        public string HeaderLineHead(int line) => "P" + (line + 1).ToString(CultureInfo.InvariantCulture) + (IsBesideAnAisle(line) ? "\npasillo" : string.Empty);

        public string HeaderRowHead(int row)
        {
            var name = "Cabecera " + (row + 1).ToString(CultureInfo.InvariantCulture);
            return _headerModules[row].Zone == PickTowerZone.Tunnel ? name + "\nsobre el túnel" : name;
        }

        private bool IsBesideAnAisle(int line) => Draft.FrontAt(line)?.Use == PickTowerFrontUse.Aisle || Draft.FrontAt(line + 1)?.Use == PickTowerFrontUse.Aisle;

        public PickTowerHeaderCell HeaderCell(int line, int row)
        {
            var module = _headerModules[row];
            var name = PickTowerRules.HeaderName(_layout, module) + " de " + PickTowerRules.LinesText(new[] { line });
            if (!PickTowerLayout.LineExists(Draft, line)) return new PickTowerHeaderCell(string.Empty, false, false, false, name + ": ahí no hay postes");
            var own = _layout.OwnHeight(line, module);
            var height = _layout.LineOf(line).Spans[module.Index].Top;
            return new PickTowerHeaderCell(PickTowerNumbers.Plain(height), true, own.HasValue, _headers.Contains(_layout.KeyOf(line, module).Value),
                name + ", " + PickTowerNumbers.Plain(height) + " in" + (own.HasValue ? ", propia" : ", la de la torre"));
        }

        // ------------------------------------------------------------------ what is chosen

        public void ChooseHeader(int line, int row, bool extend) => ChooseHeaders(KeysOf(new[] { line }, new[] { row }), extend);

        public void ChooseHeaderLine(int line, bool extend) => ChooseHeaders(KeysOf(new[] { line }, Enumerable.Range(0, HeaderRows)), extend);

        public void ChooseHeaderRow(int row, bool extend) => ChooseHeaders(KeysOf(Enumerable.Range(0, HeaderLines), new[] { row }), extend);

        /// <summary>«Mayús+clic»: from the first one chosen to this one.</summary>
        public void ChooseHeaderRange(int line, int row)
        {
            if (FirstHeader() is not { } first) ChooseHeader(line, row, extend: false);
            else ChooseHeaders(KeysOf(Between(first.Line, line), Between(first.Row, row)), extend: false);
        }

        public void ChooseHeaderLineRange(int line)
        {
            if (FirstHeader() is not { } first) ChooseHeaderLine(line, extend: false);
            else ChooseHeaders(KeysOf(Between(first.Line, line), Enumerable.Range(0, HeaderRows)), extend: false);
        }

        public void ChooseHeaderRowRange(int row)
        {
            if (FirstHeader() is not { } first) ChooseHeaderRow(row, extend: false);
            else ChooseHeaders(KeysOf(Enumerable.Range(0, HeaderLines), Between(first.Row, row)), extend: false);
        }

        public void ChooseAllHeaders() => ChooseHeaders(KeysOf(Enumerable.Range(0, HeaderLines), Enumerable.Range(0, HeaderRows)), extend: false);

        /// <summary>«Las de los pasillos»: every header of the two lines of each aisle.</summary>
        public void ChooseAisleHeaders() => ChooseHeaders(KeysOf(Enumerable.Range(0, HeaderLines).Where(IsBesideAnAisle), Enumerable.Range(0, HeaderRows)), extend: false);

        public bool HasAisles => Draft.Fronts.Any(front => front.Use == PickTowerFrontUse.Aisle);

        private (int Line, int Row)? FirstHeader()
        {
            if (_headers.Count == 0 || _layout.HeaderOf(_headers[0]) is not { } module) return null;
            return (_headers[0].Line, _headerModules.ToList().IndexOf(module));
        }

        private List<PickTowerHeaderKey> KeysOf(IEnumerable<int> lines, IEnumerable<int> rows)
        {
            var modules = rows.Select(row => _headerModules[row]).ToList();
            return lines.Where(line => PickTowerLayout.LineExists(Draft, line)).SelectMany(line => modules.Select(module => _layout.KeyOf(line, module).Value)).ToList();
        }

        private void ChooseHeaders(List<PickTowerHeaderKey> keys, bool extend)
        {
            if (keys.Count == 0) return;
            if (!extend)
            {
                // The first one stays the first one, so another «Mayús+clic» starts from it again.
                var first = _headers.Count > 0 && keys.Contains(_headers[0]) ? _headers[0] : keys[0];
                _headers.Clear();
                _headers.AddRange(keys.OrderBy(key => key == first ? 0 : 1));
            }
            else if (keys.All(_headers.Contains)) _headers.RemoveAll(keys.Contains);
            else _headers.AddRange(keys.Where(key => !_headers.Contains(key)));

            var hadProblem = HeaderHeight.HasProblem;
            ShowHeaders(force: true);
            if (hadProblem) Recompute(); // the box that could not be read was about the headers of before
            else StaleAdvanced();
        }

        // ------------------------------------------------------------------ their height

        /// <summary>The height of the headers chosen, from the floor; empty when they have the one of the tower, or they differ.</summary>
        public PickTowerField HeaderHeight { get; }

        public string ChosenHeadersText
        {
            get
            {
                if (_headers.Count == 0) return "Elige una o varias cabeceras de la tabla.";
                if (_headers.Count > 1) return PickTowerNumbers.Count(_headers.Count) + " cabeceras elegidas, de " + PickTowerRules.LinesText(_headers.Select(key => key.Line));
                return PickTowerRules.HeaderName(_layout, _layout.HeaderOf(_headers[0])) + " de " + PickTowerRules.LinesText(new[] { _headers[0].Line });
            }
        }

        public bool HasOwnHeights => Draft.HeaderHeights.Count > 0;

        /// <summary>«Restablecer alturas».</summary>
        public void ResetHeights()
        {
            HeaderHeight.Show(null, force: true); // what could not be read there goes with them
            Write(() => Edit(() =>
            {
                _editor.Put(rack => rack with { HeaderHeights = Array.Empty<PickTowerHeaderHeight>() });
                _spareHeights = Array.Empty<PickTowerHeaderHeight>(); // nor do they come back with the fronts taken away
            }));
        }

        private void WriteHeaderHeight(PickTowerField field)
        {
            if (field.HasProblem) Changed();
            else Write(rack => PickTowerEditing.WithHeaderHeight(rack, _headers, field.Value));
        }

        // The headers the tower no longer has are not chosen; then the box and the table. <paramref name="force"/>: they are others, so what could not be read goes.
        private void ShowHeaders(bool force = false)
        {
            _headerModules = _layout.Modules.Where(module => module.IsHeader).ToList();
            force |= _headers.RemoveAll(key => _layout.HeaderOf(key) == null || !PickTowerLayout.LineExists(Draft, key.Line)) > 0 && _headers.Count == 0;
            var own = _headers.Select(key => _layout.OwnHeight(key.Line, _layout.HeaderOf(key))).Distinct().ToList();
            HeaderHeight.IsEnabled = _headers.Count > 0;
            HeaderHeight.ShowEmptyAs(own.Count == 1 ? Draft.Height : null, varies: own.Count > 1);
            Link(HeaderHeight, HeaderHeightKey, PickTowerLinkedProperties.OwnHeight, _headers.Select(PickTowerLinkedProperties.PlaceOf).ToList(), offered: _headers.Count > 0);
            HeaderHeight.Show(own.Count == 1 ? own[0] : null, force);
            foreach (var name in new[] { nameof(ChosenHeadersText), nameof(HasOwnHeights), nameof(HasAisles) }) OnPropertyChanged(name);
            HeadersChanged?.Invoke();
        }

        // ------------------------------------------------------------------ the cut under the table

        // The front whose cut draws the line of the first header chosen, or one just like it; the one of «Matriz» when none is chosen, or when no cut does.
        private int AdvancedFront
        {
            get
            {
                if (_headers.Count == 0) return _chosen[0].Front;
                var line = _headers[0].Line;
                bool Draws(int front) => front >= 1 && front <= MatrixFronts && Draft.FrontAt(front).Use != PickTowerFrontUse.Blank && _layout.CutLineOf(front) == line;
                bool Alike(int front) => Draft.FrontAt(front).Use != PickTowerFrontUse.Blank && _layout.LineOf(_layout.CutLineOf(front)).Key == _layout.LineOf(line).Key;
                if (Draws(_chosen[0].Front)) return _chosen[0].Front;
                foreach (var front in new[] { line + 1, line })
                    if (Draws(front)) return front;
                return Enumerable.Range(1, MatrixFronts).Where(Alike).DefaultIfEmpty(_chosen[0].Front).First();
            }
        }

        // The line of the first header chosen is in no cut: the one under the table is of another.
        private string NotShown => _headers.Count > 0 && _layout.LinesInNoCut.Contains(_headers[0].Line)
            ? " Ningún corte muestra " + PickTowerRules.LinesText(new[] { _headers[0].Line }) + "." : string.Empty;

        /// <summary>The cut «Avanzado» shows: the one of the line of the first header chosen.</summary>
        public PickTowerView AdvancedView
        {
            get
            {
                if (AdvancedFront == _chosen[0].Front) return SectionView;
                if (!_advancedBuilt)
                {
                    _advancedBuilt = true;
                    _advancedView = BuildView(new PickTowerViewKey(PickTowerViewKind.Section, AdvancedFront));
                }

                return _advancedView;
            }
        }

        public string AdvancedCaption => CaptionOfCut(AdvancedFront) + NotShown;

        private void StaleAdvanced()
        {
            _advancedBuilt = false;
            OnPropertyChanged(nameof(AdvancedView));
            OnPropertyChanged(nameof(AdvancedCaption));
        }
    }
}
