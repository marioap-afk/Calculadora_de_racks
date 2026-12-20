using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using RackCad.Application.Systems.Mezzanine;
using RackCad.Domain.Systems.Mezzanine;

namespace RackCad.UI.VentanaRackCad
{
    /// <summary>How a cell of the matrix looks.</summary>
    public enum MezzanineCellLook
    {
        /// <summary>No front, or an aisle with no floor.</summary>
        Empty,

        /// <summary>A front of a rack: the colour is the one of its type.</summary>
        Front,

        /// <summary>The post of a line of posts and its larguero.</summary>
        Post,

        /// <summary>A cell of an aisle with floor.</summary>
        Aisle,
    }

    /// <summary>One cell of the matrix as the page shows it.</summary>
    public sealed record MezzanineMatrixCell(string Text, MezzanineCellLook Look, int Color, bool IsSelected, string Name);

    /// <summary>
    /// The tab «Matriz»: the lines of the mezzanine with the aisles between them, by cells, and what is selected with what can be changed there. Its rows are the
    /// aisles (the even ones: the edge at the top is the first) and the lines (the odd ones). Only cells of one kind are selected together.
    /// </summary>
    public sealed partial class MezzaninePageViewModel
    {
        public const string MatrixHelpText =
            "Entre línea y línea está el pasillo: sus números son los pisos que lleva. Clic: una celda. Mayús+clic: un rango. Ctrl+clic: añadir o quitar. El nombre "
            + "de la línea y el número de la celda seleccionan todo el renglón o la columna.";

        private readonly List<(int At, int Cell)> _selection = new List<(int At, int Cell)>();
        private bool _isAisles;
        private (int At, int Cell) _anchor;

        public int MatrixRows => 2 * _rack.Lines.Count + 1;

        public int MatrixColumns => _rack.CellCount;

        internal bool AreAislesSelected => _isAisles;

        /// <summary>What is selected: lines or aisles, and cells, from 0.</summary>
        internal IReadOnlyList<(int At, int Cell)> Selection => _selection;

        /// <summary>The same in words, for a screen reader.</summary>
        internal string SelectionText => _selection.Count == 1 ? MatrixCell(RowOf(_selection[0].At), _selection[0].Cell).Name : _selection.Count + (_isAisles ? " celdas de pasillo" : " frentes");

        private static bool IsAisleRow(int row) => row % 2 == 0;

        /// <summary>The name of a row: «Rack A», «Postes P1», the width of an aisle, «Separador», or the edge.</summary>
        internal string MatrixHead(int row)
        {
            var at = row / 2;
            if (!IsAisleRow(row)) return (_rack.Lines[at].Kind == MezzanineLineKind.Posts ? "Postes " : "Rack ") + _rack.Lines[at].Name;
            return at == 0 ? "Orilla arriba" : at == _rack.Lines.Count ? "Orilla abajo"
                : _rack.Aisles[at].Use == MezzanineAisleUse.Separator ? "Separador" : MezzanineNumbers.Plain(_rack.Aisles[at].Width) + " in";
        }

        internal MezzanineMatrixCell MatrixCell(int row, int cell)
        {
            var at = row / 2;
            var isSelected = _isAisles == IsAisleRow(row) && _selection.Contains((at, cell));
            var place = ", celda " + (cell + 1).ToString(CultureInfo.InvariantCulture) + ", ";
            if (IsAisleRow(row))
            {
                var floors = string.Concat(Enumerable.Range(0, _rack.FloorCount).Where(floor => MezzanineRules.HasFloor(_rack, at, cell, floor) || MezzanineRules.HasFloorOver(_rack, at, cell, floor)).Select(floor => (floor + 1).ToString(CultureInfo.InvariantCulture)));
                return new MezzanineMatrixCell(floors.Length == 0 ? "·" : floors, floors.Length == 0 ? MezzanineCellLook.Empty : MezzanineCellLook.Aisle, 0, isSelected,
                    AisleName(at) + place + (floors.Length == 0 ? "sin piso" : (floors.Length == 1 ? "piso " : "pisos ") + string.Join(", ", floors.AsEnumerable())));
            }

            var line = _rack.Lines[at];
            var name = "Línea " + line.Name + place;
            if (!MezzanineRules.Has(_rack, at, cell)) return new MezzanineMatrixCell(string.Empty, MezzanineCellLook.Empty, 0, isSelected, name + "sin frente");
            if (line.Kind == MezzanineLineKind.Posts) return new MezzanineMatrixCell("•—•", MezzanineCellLook.Post, 0, isSelected, name + "poste y larguero");
            var type = MezzanineRules.TypeAt(_rack, at, cell);
            return new MezzanineMatrixCell(type.Code, MezzanineCellLook.Front, type.Color, isSelected, name + type.Name);
        }

        /// <summary>«Orilla arriba», «Orilla abajo», «Pasillo entre A y B» or «Separador entre A y A-2».</summary>
        private string AisleName(int aisle) => aisle == 0 ? "Orilla arriba" : aisle == _rack.Lines.Count ? "Orilla abajo"
            : (_rack.Aisles[aisle].Use == MezzanineAisleUse.Separator ? "Separador entre " : "Pasillo entre ") + _rack.Lines[aisle - 1].Name + " y " + _rack.Lines[aisle].Name;

        // ------------------------------------------------------------------ the selection

        /// <summary>A click on a cell: it alone; with Shift, the range from the last one; with Ctrl, it is added or taken away.</summary>
        internal void Pick(int row, int cell, bool extend = false, bool toggle = false)
        {
            if (row < 0 || row >= MatrixRows || cell < 0 || cell >= MatrixColumns) return;
            var (at, isSame) = (row / 2, _isAisles == IsAisleRow(row));
            if (extend && isSame)
            {
                Select(_isAisles, Range(_anchor.At, at), Range(_anchor.Cell, cell), _anchor);
                return;
            }

            if (toggle && isSame)
            {
                _anchor = (at, cell);
                if (!_selection.Contains((at, cell))) _selection.Add((at, cell));
                else if (_selection.Count > 1) _selection.Remove((at, cell));
                Refresh();
                return;
            }

            Select(IsAisleRow(row), new[] { at }, new[] { cell }, (at, cell));
        }

        internal void PickRow(int row) => Select(IsAisleRow(row), new[] { row / 2 }, Range(0, _rack.CellCount - 1), (row / 2, 0));

        internal void PickColumn(int cell) => Select(false, Range(0, _rack.Lines.Count - 1), new[] { cell }, (0, cell));

        internal void PickAll() => Select(false, Range(0, _rack.Lines.Count - 1), Range(0, _rack.CellCount - 1), (0, 0));

        /// <summary>The arrows: the cell at one side of the last one; with Shift, the range grows to it.</summary>
        internal void Step(int rows, int cells, bool extend)
        {
            var last = _selection[_selection.Count - 1];
            if (extend)
            {
                var corner = _selection.OrderByDescending(one => Math.Abs(one.At - _anchor.At) + Math.Abs(one.Cell - _anchor.Cell)).First();
                Pick(RowOf(corner.At + rows), corner.Cell + cells, extend: true);
            }
            else Pick(RowOf(last.At) + rows, last.Cell + cells);
        }

        private int RowOf(int at) => _isAisles ? 2 * at : 2 * at + 1;

        private static IEnumerable<int> Range(int one, int other) => Enumerable.Range(Math.Min(one, other), Math.Abs(one - other) + 1);

        private void Select(bool isAisles, IEnumerable<int> rows, IEnumerable<int> cells, (int At, int Cell) anchor)
        {
            _isAisles = isAisles;
            _anchor = anchor;
            _selection.Clear();
            _selection.AddRange(rows.SelectMany(at => cells.Select(cell => (at, cell))));
            Refresh();
        }

        // What is selected stays in a mezzanine with fewer lines or cells; with nothing left, the first front.
        private void KeepSelectionInside()
        {
            var rows = _isAisles ? _rack.Aisles.Count : _rack.Lines.Count;
            _selection.RemoveAll(one => one.At >= rows || one.Cell >= _rack.CellCount);
            if (_selection.Count > 0)
            {
                if (_anchor.At >= rows || _anchor.Cell >= _rack.CellCount) _anchor = _selection[0];
                return;
            }

            _isAisles = false;
            _anchor = (0, 0);
            _selection.Add(_anchor);
        }

        // ------------------------------------------------------------------ what can be changed there

        private string SelectionShape => _isAisles + string.Concat(_selection.Select(one => "|" + one.At + "," + one.Cell)) + LinesShape + UsesShape + TypesShape + _rack.FloorCount
            + string.Concat(_rack.Floors.Select(floor => "|" + floor.Height)); // the heights are in the names of the marks

        private IReadOnlyList<MezzanineBlock> AisleBlocks()
        {
            var cells = _selection.ToList();
            var aisles = cells.Select(one => one.At).Where(at => !MezzanineRules.IsEdge(_rack, at)).Distinct().ToList();
            var isOne = cells.All(one => one.At == cells[0].At);

            // The marks say what there is in the ones that can be changed or, where there is none, in all of them.
            IEnumerable<(int At, int Cell)> Marked() => cells.Where(one => IsMarked(one.At) || !cells.Any(any => IsMarked(any.At)));
            var blocks = new List<MezzanineBlock>
            {
                new MezzanineTitle(isOne ? AisleName(cells[0].At) : "Pasillos"),
                new MezzanineNote("Se aplicará a: " + (cells.Count == 1 ? "celda " + (cells[0].Cell + 1) : cells.Count + " celdas")),
            };
            if (aisles.Count > 0)
                blocks.Add(new MezzanineFields(
                    MezzanineBox.Number("Ancho del pasillo", () => Same(aisles.Select(at => (double?)_rack.Aisles[at].Width)), width => Change(rack => aisles.Aggregate(rack, (one, at) =>
                        MezzanineEditing.WithAisle(one, at, aisle => aisle with { Width = width })))).With("Ancho del pasillo (in)"),
                    MezzanineList.Of("Uso del pasillo", AisleUses, () => aisles.Select(at => _rack.Aisles[at].Use), use => Change(rack => aisles.Aggregate(rack, (one, at) =>
                        MezzanineEditing.WithAisle(one, at, aisle => aisle with { Use = use })))).With("Uso", 280)));
            blocks.Add(new MezzanineTitle(aisles.Count > 0 ? "Pisos del pasillo" : "Da a otra estructura con piso", isMain: false));
            blocks.Add(new MezzanineFields(Enumerable.Range(0, _rack.FloorCount).Select(floor => (MezzanineCell)new MezzanineCheck("Piso " + (floor + 1) + " en lo seleccionado",
                "Piso " + (floor + 1) + " · " + MezzanineNumbers.Plain(_rack.Floors[floor].Height) + " in", () => Marked().Select(one => IsFloorShown(one.At, one.Cell, floor)),
                isOn => Change(rack => MezzanineEditing.WithAisleFloor(rack, cells, floor, isOn)),
                () => cells.Any(one => IsMarked(one.At))) { Width = 280 }).ToArray()));
            if (aisles.Count > 0) blocks.Add(new MezzanineNote(() => AreaText(floor => cells.Sum(one => MezzanineAreas.OfAisle(Assembly, one.At, one.Cell, floor)))));
            blocks.Add(new MezzanineNote(aisles.Count > 0 ? "Quita un piso en algunas celdas para dejar el hueco de una escalera."
                : "Con piso al otro lado, la cara de la orilla lleva larguero de piso y no lleva barandal."));
            return blocks;
        }

        // Whether the floors of an aisle are marked by hand: between two fondos the floor goes on by itself.
        private bool IsMarked(int aisle) => MezzanineRules.IsEdge(_rack, aisle) || _rack.Aisles[aisle].Use == MezzanineAisleUse.Aisle;

        private bool IsFloorShown(int aisle, int cell, int floor) => IsMarked(aisle) ? _rack.Aisles[aisle].Floors[cell][floor] : MezzanineRules.HasFloorOver(_rack, aisle, cell, floor);

        // «Piso aquí: Piso 1, 12.3 m²; Piso 2, 12.3 m²»
        private string AreaText(Func<int, double> metersAt)
        {
            var floors = Enumerable.Range(0, _rack.FloorCount).Select(floor => (Floor: floor, Meters: metersAt(floor))).Where(one => one.Meters > 0.0).ToList();
            return floors.Count == 0 ? "Aquí no hay piso." : "Piso aquí: " + string.Join("; ", floors.Select(one => "Piso " + (one.Floor + 1) + ", " + MezzanineAreas.Text(one.Meters))) + ".";
        }

        private IReadOnlyList<MezzanineBlock> FrontBlocks()
        {
            var fronts = _selection.ToList();
            var racks = fronts.Where(front => _rack.Lines[front.At].Kind == MezzanineLineKind.Rack).ToList();
            var posts = fronts.Where(front => _rack.Lines[front.At].Kind == MezzanineLineKind.Posts).ToList();
            var cells = fronts.Select(front => front.Cell).Distinct().ToList();
            var blocks = new List<MezzanineBlock>
            {
                new MezzanineTitle(fronts.Count == 1 ? "Línea " + _rack.Lines[fronts[0].At].Name + " · celda " + (fronts[0].Cell + 1) : "Selección"),
                new MezzanineNote("Se aplicará a: " + (fronts.Count == 1 ? "1 frente" : fronts.Count + " frentes")),
                new MezzanineNote(() => AreaText(floor => fronts.Sum(front => MezzanineAreas.OfFront(Assembly, front.At, front.Cell, floor)))),
            };
            if (racks.Count > 0)
            {
                string TypeId() => racks.Select(front => _rack.Lines[front.At].Cells[front.Cell]).Distinct().Take(2).ToList() is { Count: 1 } one ? one[0] : null;
                blocks.Add(new MezzanineFields(
                    MezzanineList.Of("Tipo de frente", _rack.Types.Select(type => (type.Id, type.Name)).Append((string.Empty, "Sin frente")),
                        () => racks.Select(front => _rack.Lines[front.At].Cells[front.Cell] ?? string.Empty),
                        id => Change(rack => MezzanineEditing.WithFronts(rack, racks, id.Length == 0 ? null : id))).With("Tipo de frente", 290),
                    new MezzanineButtons(
                        new MezzanineButton("Ver los niveles del tipo de frente", "Ver sus niveles", () => { _typeId = TypeId(); Tab = MezzanineTab.Fronts; }, () => TypeId() != null),
                        new MezzanineButton("Niveles solo para lo seleccionado", racks.Count == 1 ? "Niveles solo para este frente" : "Niveles solo para estos frentes", () =>
                        {
                            var (own, id) = MezzanineEditing.WithOwnType(_rack, racks);
                            if (id == null) return;
                            Change(_ => own);
                            _typeId = id;
                            Tab = MezzanineTab.Fronts;
                        }, () => TypeId() != null))));
            }

            if (posts.Count > 0)
                blocks.Add(new MezzanineFields(MezzanineList.Of("Línea de postes", new[] { (true, "Poste y larguero"), (false, "Sin frente") },
                    () => posts.Select(front => MezzanineRules.Has(_rack, front.At, front.Cell)),
                    isOn => Change(rack => MezzanineEditing.WithFronts(rack, posts, isOn ? MezzanineRack.PostCell : null))).With("Línea de postes", 290)));
            blocks.Add(new MezzanineFields(MezzanineBox.Number("Largo del larguero en lo seleccionado", () => Same(cells.Select(cell => (double?)Assembly.LengthOf(cell))),
                length => Change(rack => MezzanineEditing.WithCellLength(rack, cells, length)), least: LeastBeam)
                .With("Largo del larguero en " + (cells.Count == 1 ? "la celda " + (cells[0] + 1) : cells.Count + " celdas") + " (in)", 290)));
            blocks.Add(new MezzanineNote("Vale para esa celda en todas las líneas."));

            AddFloorBeams(blocks, racks, MezzanineLineKind.Rack, posts.Count > 0);
            AddFloorBeams(blocks, posts, MezzanineLineKind.Posts, racks.Count > 0);
            return blocks;
        }

        private void AddFloorBeams(List<MezzanineBlock> blocks, IReadOnlyList<(int At, int Cell)> fronts, MezzanineLineKind kind, bool areBoth)
        {
            if (fronts.Count == 0) return;
            var faces = MezzanineRules.FacesOf(kind);
            blocks.Add(new MezzanineTitle("Larguero de cada piso" + (!areBoth ? string.Empty : kind == MezzanineLineKind.Posts ? ", líneas de postes" : ", racks"), isMain: false));
            blocks.Add(new MezzanineNote("«Auto» lo elige según dónde hay piso. Puedes poner otro, o «Ninguno»."));

            IEnumerable<(int At, int Cell)> There() => fronts.Where(front => MezzanineRules.Has(_rack, front.At, front.Cell)); // where there is no front there is no larguero
            string Auto(int floor, MezzanineFace face)
            {
                var beams = There().Select(front => MezzanineRules.AutomaticBeam(_rack, front.At, front.Cell, floor, face)).Distinct().Take(2).ToList();
                return "Auto: " + (beams.Count == 0 ? "sin frente" : beams.Count > 1 ? "varía" : MezzanineCatalog.LabelOf(beams[0]).Replace("Escalón ", string.Empty).ToLowerInvariant());
            }

            MezzanineCell Beam(int floor, MezzanineFace face) => MezzanineList.OfLabels(
                "Larguero del Piso " + (floor + 1) + (kind == MezzanineLineKind.Posts ? " en las líneas de postes" : face == MezzanineFace.Up ? ", cara de arriba" : ", cara de abajo"),
                MezzanineCatalog.Beams.Select(beam => ((int)beam, (Func<string>)(() => MezzanineCatalog.LabelOf(beam)))).Prepend((AutoBeam, () => Auto(floor, face))),
                () => There().Select(front => MezzanineRules.ChosenBeam(_rack, front.At, front.Cell, floor, face) is MezzanineBeam chosen ? (int)chosen : AutoBeam).DefaultIfEmpty(AutoBeam),
                beam => Change(rack => MezzanineEditing.WithBeam(rack, fronts, floor, face, beam == AutoBeam ? (MezzanineBeam?)null : (MezzanineBeam)beam)), () => There().Any());

            var columns = new List<(string, double)> { ("Piso", 34) };
            if (kind == MezzanineLineKind.Posts) columns.Add(("Larguero", 256));
            else columns.AddRange(new[] { ("Cara de arriba", 128.0), ("Cara de abajo", 128.0) });
            blocks.Add(new MezzanineTable(columns, Enumerable.Range(0, _rack.FloorCount).Select(floor =>
                new MezzanineTableRow(faces.Select(face => Beam(floor, face)).Prepend(new MezzanineText((floor + 1).ToString(CultureInfo.InvariantCulture))).ToArray()))));
        }

        // A larguero of the list is the number of its value; this one, the rule.
        private const int AutoBeam = -1;

        private static double? Same(IEnumerable<double?> values) => values.Distinct().Take(2).ToList() is { Count: 1 } one ? one[0] : null;
    }
}
