using System;
using System.Collections.Generic;
using System.Linq;
using RackCad.Domain.Systems.Selective;

namespace RackCad.Application.Systems.Selective
{
    /// <summary>
    /// I-76: the frente and level templates of the drawing in the state of the editor of a Selectivo. The state keeps the rack's copies
    /// (<see cref="SystemTemplates"/>) and, in its cells, where each one comes from (<see cref="SelectiveEditorCell.FrenteTemplateId"/>,
    /// <see cref="SelectiveEditorCell.NivelTemplateId"/>); whether a link holds is the one rule of <see cref="SelectiveSystemTemplates"/>,
    /// asked on the frente as the design would have it (<see cref="DesignBayAt"/>). Every write goes to the live matrix for the fondo being
    /// edited and to the slot for the others, as every other write of the state.
    /// </summary>
    public sealed partial class SelectiveEditorState
    {
        /// <summary>The frente and level templates of the drawing this rack uses, its own copies; the document of the rack keeps the used ones.</summary>
        public List<DrawingSystemTemplate> SystemTemplates { get; } = new List<DrawingSystemTemplate>();

        /// <summary>The templates as a design gives them (the links are in its bays and cells, loaded with them).</summary>
        public void LoadSystemTemplates(IEnumerable<DrawingSystemTemplate> templates)
        {
            SystemTemplates.Clear();
            foreach (var template in (templates ?? Enumerable.Empty<DrawingSystemTemplate>()).Where(SelectiveSystemTemplates.IsUsable))
            {
                if (SelectiveSystemTemplates.Find(SystemTemplates, template.Id) == null) SystemTemplates.Add(SelectiveSystemTemplates.CopyOf(template));
            }
        }

        /// <summary>The rack has this version of the template from now on (it takes the place of the one it had with that id).</summary>
        public void TakeSystemTemplate(DrawingSystemTemplate template)
        {
            if (!SelectiveSystemTemplates.IsUsable(template)) return;
            SystemTemplates.RemoveAll(t => SelectiveSystemTemplates.SameId(t.Id, template.Id));
            SystemTemplates.Add(SelectiveSystemTemplates.CopyOf(template));
        }

        // The frente template every cell of the column carries; null when one does not (a column is a list of cells, so the id goes with
        // every copy of the column: a frente that clones another uses its template too).
        private static string CommonFrenteTemplateId(List<SelectiveEditorCell> column)
        {
            if (column == null || column.Count == 0) return null;
            var id = column[0].FrenteTemplateId;
            return string.IsNullOrWhiteSpace(id) || column.Any(c => !SelectiveSystemTemplates.SameId(c.FrenteTemplateId, id)) ? null : id.Trim();
        }

        /// <summary>The frente of a fondo as the design would have it (its cells, «larguero a piso», elevation and links); null when it does not exist.</summary>
        public SelectiveBayDesign DesignBayAt(int fondoIndex, int frontIndex)
        {
            var columns = ColumnsOf(fondoIndex);
            var floor = FloorBeamRow(fondoIndex);
            var rises = FloorBeamRiseRow(fondoIndex);
            if (columns == null || frontIndex < 0 || frontIndex >= columns.Count) return null;
            var single = new SelectiveEditorFondoMatrix();
            single.Bays.Add(columns[frontIndex]);
            single.FloorBeams.Add(floor != null && frontIndex < floor.Count && floor[frontIndex]);
            single.BayHeights.Add(null);
            single.FloorBeamRiseOverrides.Add(rises != null && frontIndex < rises.Count ? rises[frontIndex] : null);
            single.BaySegments.Add(new List<SelectiveSegment>());
            return BuildBayDesigns(single)[0];
        }

        /// <summary>A cell of the editor with what a level carries; the links are given by who puts it.</summary>
        public SelectiveEditorCell EditorCellOf(SelectiveCell level)
            => new SelectiveEditorCell
            {
                Frente = level.Pallet?.Frente ?? 42.0,
                Alto = level.Pallet?.Alto ?? 60.0,
                PalletCount = level.PalletCount,
                BeamId = level.BeamId?.Trim() ?? DefaultBeamId,
                BackBeamId = string.IsNullOrWhiteSpace(level.BackBeamId) ? null : level.BackBeamId.Trim(),
                BeamPeralte = level.BeamPeralte,
                BeamLength = level.BeamLengthOverride,
                Clear = level.ClearOverride,
            };

        /// <summary>The frente of that fondo has what the frente template gives and is linked to it. False when it does not exist.</summary>
        public bool GiveFrente(int fondoIndex, int frontIndex, DrawingSystemTemplate frente)
        {
            var columns = ColumnsOf(fondoIndex);
            var floor = FloorBeamRow(fondoIndex);
            var rises = FloorBeamRiseRow(fondoIndex);
            if (frente == null || columns == null || floor == null || rises == null || frontIndex < 0 || frontIndex >= columns.Count) return false;
            var column = columns[frontIndex];
            var hidden = column.Select(cell => cell.HidePallets).ToList(); // ID2: not what a template gives, so each cell keeps its own
            column.Clear();
            foreach (var level in frente.Levels)
            {
                var cell = EditorCellOf(level);
                cell.FrenteTemplateId = frente.Id.Trim();
                cell.HidePallets = column.Count < hidden.Count && hidden[column.Count];
                column.Add(cell);
            }

            if (frontIndex < floor.Count) floor[frontIndex] = frente.FloorBeam;
            if (frontIndex < rises.Count) rises[frontIndex] = frente.FloorBeamRise;
            ClampSelection(); // the frente may have fewer levels now
            return true;
        }

        /// <summary>The cell of that fondo has what the level template gives and is linked to it. False when it does not exist.</summary>
        public bool GiveNivel(int fondoIndex, int frontIndex, int levelIndex, DrawingSystemTemplate nivel)
        {
            var cell = nivel == null ? null : CellAt(new SelectiveCellAddress(fondoIndex, frontIndex, levelIndex));
            if (cell == null) return false;
            var level = EditorCellOf(nivel.Levels[0]);
            level.FrenteTemplateId = null;
            level.NivelTemplateId = nivel.Id.Trim();
            level.HidePallets = cell.HidePallets; // ID2
            var column = ColumnsOf(fondoIndex)[frontIndex];
            column[levelIndex] = level;
            return true;
        }

        /// <summary>
        /// The frente of that fondo keeps what it has, as its own: no cell of it names the frente template any longer. A frente that uses no
        /// frente template is left as it is: its cells keep their nivel templates («Propio» on frentes of which only some had one).
        /// </summary>
        public void LeaveFrente(int fondoIndex, int frontIndex)
        {
            var columns = ColumnsOf(fondoIndex);
            if (columns == null || frontIndex < 0 || frontIndex >= columns.Count) return;
            foreach (var cell in columns[frontIndex])
            {
                if (cell.FrenteTemplateId == null) continue;
                cell.FrenteTemplateId = null;
                cell.NivelTemplateId = null;
            }
        }

        /// <summary>The cell of that fondo keeps what it has, as its own.</summary>
        public void LeaveNivel(int fondoIndex, int frontIndex, int levelIndex)
        {
            var cell = CellAt(new SelectiveCellAddress(fondoIndex, frontIndex, levelIndex));
            if (cell != null) cell.NivelTemplateId = null;
        }
    }
}
