using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using RackCad.Application.Persistence;
using RackCad.Application.ProjectVariables;
using RackCad.Application.Systems.Selective;
using RackCad.Domain.Systems.Selective;

namespace RackCad.Application.VentanaRackCad
{
    /// <summary>
    /// I-74 Lote 13 with I-76: what a frente or level template gives is not changed by a variable either. The editor already says so of what
    /// is written in a cell or a front (<see cref="SelectiveDraftEditor.TemplatedCellsText"/>); this says it of the value a variable gives,
    /// when the variables change or a rack is copied. Without it the frente left its template with no notice, and a tope or a parrilla that
    /// both give left a rack the editor could not open (ADR-0062: the two live together while they say the same).
    /// <para>It is pure, and compares two designs: only what the change breaks is a reason.</para>
    /// </summary>
    internal static class SelectiveTemplateLinkGuard
    {
        private const string WayOut = " Quita antes esa plantilla ahí, o desvincula la medida.";

        // What a frente template gives of its front, and what a frente or a level template gives of a cell.
        private static readonly HashSet<PropertyId> FrontMeasures = new HashSet<PropertyId>
        {
            SelectiveElementMeasures.FloorBeam, SelectiveElementMeasures.FloorBeamRise, SelectiveCountProperties.FrontLevels,
        };

        private static readonly HashSet<PropertyId> CellMeasures = new HashSet<PropertyId>
        {
            SelectiveElementMeasures.PalletFront, SelectiveElementMeasures.PalletHeight, SelectiveElementMeasures.PalletCount,
            SelectiveElementMeasures.BeamLength, SelectiveElementMeasures.BeamPeralte, SelectiveElementMeasures.Clear,
            SelectiveChoiceProperties.Beam, SelectiveChoiceProperties.BackBeam,
        };

        /// <summary>Whether a frente template gives <paramref name="measure"/> (with no place) of its front.</summary>
        internal static bool IsOfFrente(PropertyId measure) => FrontMeasures.Contains(measure);

        /// <summary>Whether a frente or a level template gives <paramref name="measure"/> (with no place) of a cell.</summary>
        internal static bool IsOfCell(PropertyId measure) => CellMeasures.Contains(measure);

        /// <summary>
        /// Why <paramref name="after"/> is refused, from <paramref name="before"/>: a frente or a cell that used a template would stop having
        /// what it gives, or a variable would say otherwise than a template of the tope or the parrilla of one larguero. A frente or a cell
        /// that leaves the rack is no reason, nor is what was already so. <paramref name="authored"/> is the document of
        /// <paramref name="after"/>, with its links. Null when there is none.
        /// </summary>
        internal static string Refusal(SelectivePalletDesign before, SelectivePalletDesign after, SelectivePalletDesignDocument authored, SelectiveLinkedContext context)
        {
            if (before == null || after == null || before.SystemTemplates.Count == 0) return null;
            var fondos = SelectiveSystemTemplates.BaysByFondo(after);
            foreach (var place in SelectiveSystemTemplates.Places(before))
            {
                if (place.Fondo >= fondos.Count || place.Front >= fondos[place.Fondo].Count) continue;
                var bay = fondos[place.Fondo][place.Front];
                if (place.Level is int gone && gone >= bay.Levels.Count) continue;
                var now = place.Level is int level ? SelectiveSystemTemplates.NivelOf(after, bay, bay.Levels[level]) : SelectiveSystemTemplates.FrenteOf(after, bay);
                if (now != null && SelectiveSystemTemplates.SameId(now.Id, place.Template.Id)) continue;
                return Where(place, fondos.Count) + " usa la plantilla de " + (place.Level.HasValue ? "nivel" : "frente") + " «" + place.Template.Name
                       + "», y una variable cambiaría lo que esa plantilla da." + WayOut;
            }

            var known = Clashes(before, authored, context).Select(clash => clash.Row.PropertyId).ToHashSet();
            var fresh = Clashes(after, authored, context).FirstOrDefault(clash => !known.Contains(clash.Row.PropertyId));
            return fresh.Row == null ? null : BoxText(fresh.Row, fresh.Demand);
        }

        /// <summary>The words for a box of the tope or the parrilla a variable governs and a template gives otherwise (ADR-0062 §5).</summary>
        internal static string BoxText(SelectiveLinkedPropertyDescriptor row, SelectiveSystemTemplateSafety.Demand demand)
            => "Una variable de proyecto gobierna " + (row.Text?.WithArticle ?? row.PropertyId.ToString()) + " y la plantilla «" + demand.Template.Name
               + "» dice otra cosa. Desvincula la casilla o cambia la plantilla de ese frente.";

        // The linked boxes of the grid of the safety whose value is not the one a template of the design asks.
        private static IEnumerable<(SelectiveLinkedPropertyDescriptor Row, SelectiveSystemTemplateSafety.Demand Demand)> Clashes(
            SelectivePalletDesign design, SelectivePalletDesignDocument authored, SelectiveLinkedContext context)
        {
            var demands = SelectiveSystemTemplateSafety.Demands(design);
            if (demands.Count == 0) yield break;
            foreach (var row in context.Properties.RowsFor(authored))
            {
                if (BoxOf(row) is not { } box || SelectiveLinkedValues.Value(row, design, context) is not double value) continue;
                var demand = demands.FirstOrDefault(d => SelectiveSafetyDefaults.IsType(d.Type, box.Type) && d.Front == box.Front && d.Grid == box.Grid);
                if (demand != null && SelectiveYesNoProperties.Is(value) != demand.On) yield return (row, demand);
            }
        }

        /// <summary>The larguero (type of safety, frente and grid level) of the row of a box of the grid; null for any other row.</summary>
        internal static (string Type, int Front, int Grid)? BoxOf(SelectiveLinkedPropertyDescriptor row)
        {
            if (row.Place is not { } at) return null;
            var measure = SelectivePlace.BaseOf(row.PropertyId);
            return measure == SelectiveElementMeasures.TopeCell ? (SelectiveSafetyDefaults.TopeType, at.A, at.B)
                : measure == SelectiveElementMeasures.ParrillaCell ? (SelectiveSafetyDefaults.ParrillaType, at.A, at.B)
                : null;
        }

        private static string Where(SelectiveSystemTemplatePlace place, int fondos)
            => "F" + Number(place.Front) + (place.Level is int level ? " · N" + Number(level) : string.Empty)
               + (fondos > 1 ? " del fondo " + Number(place.Fondo) : string.Empty);

        private static string Number(int index) => (index + 1).ToString(CultureInfo.InvariantCulture);
    }
}
