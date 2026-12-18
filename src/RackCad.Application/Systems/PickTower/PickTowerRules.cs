using System;
using System.Collections.Generic;
using System.Linq;
using System.Globalization;
using RackCad.Domain.Systems.PickTower;

namespace RackCad.Application.Systems.PickTower
{
    /// <summary>I-79 (Lote 1): whether a finding of the rules stops the insertion (an error) or is only said (a warning).</summary>
    public enum PickTowerIssueSeverity
    {
        Error,
        Warning,
    }

    /// <summary>
    /// I-79 (Lote 1): one finding of <see cref="PickTowerRules.Check"/>: its severity, the number of the level it is about (1-based; null
    /// for the tower) and the sentence the page shows.
    /// </summary>
    public sealed record PickTowerIssue(PickTowerIssueSeverity Severity, int? Level, string Text)
    {
        public bool IsError => Severity == PickTowerIssueSeverity.Error;
    }

    /// <summary>
    /// I-79 (Lote 1): the rules of the cross-section of a tower, pure, so the page and the door say the same thing. An error stops the
    /// insertion; a warning is only said. The rules of the contract (§8):
    /// <list type="bullet">
    /// <item>the elevations go up from level to level;</item>
    /// <item>a lane of a level that stays under the beam of the tunnel cannot enter the tunnel: its length fits in its block;</item>
    /// <item>above the beam, the two lanes of a level together fit in the depth of the tower;</item>
    /// <item>positive numbers where they are needed, and an empty side carries no positions.</item>
    /// </list>
    /// </summary>
    public static class PickTowerRules
    {
        /// <summary>
        /// The most fronts a tower takes (Lote 2, decision D-13; 10,000 in Lote 1): the front views and the plans draw a piece per front. The
        /// length limit comes first: with fronts of 45" a tower takes at most 444 fronts; the 500 are reached with fronts of 40" or less.
        /// </summary>
        public const int MaxFronts = 500;

        /// <summary>
        /// The longest length of a tower, in inches (about 500 m): far above any tower, it keeps an absurd number (a typo of many digits) out
        /// of the count and of the drawing, whose coordinates must stay finite.
        /// </summary>
        public const double MaxLength = 20000;

        /// <summary>The most levels a tower takes.</summary>
        public const int MaxLevels = 20;

        /// <summary>The most pallet positions a lane takes.</summary>
        public const int MaxPositions = 100;

        private const double Tolerance = 1e-6;

        /// <summary>Every finding, errors and warnings, in the order of the page (the tower, then each level). Never null.</summary>
        public static IReadOnlyList<PickTowerIssue> Check(PickTowerSection section)
        {
            var issues = new List<PickTowerIssue>();
            if (section == null)
            {
                issues.Add(Error(null, "No hay ningún corte que revisar."));
                return issues;
            }

            CheckTower(section, issues);
            var levels = section.LevelsOrEmpty;
            for (var i = 0; i < levels.Count; i++) CheckLevel(section, levels, i, issues);
            return issues;
        }

        /// <summary>Whether the section has no error (warnings allowed): what the insertion needs.</summary>
        public static bool IsValid(PickTowerSection section)
        {
            foreach (var issue in Check(section))
                if (issue.IsError) return false;
            return true;
        }

        /// <summary>The length of a lane (its positions times the depth of one position); 0 for an empty side.</summary>
        public static double LaneLength(PickTowerLevel level, PickTowerLane lane)
        {
            if (level == null || lane == null || lane.IsEmpty || lane.Positions <= 0 || !(level.PositionDepth > 0)) return 0;
            return lane.Positions * level.PositionDepth;
        }

        /// <summary>Whether a level stays under the top of the beam of the tunnel, so its lanes cannot cross the tunnel.</summary>
        public static bool IsUnderTunnelBeam(PickTowerSection section, PickTowerLevel level) =>
            section != null && level != null && level.Elevation < section.TunnelTop - Tolerance;

        private static void CheckTower(PickTowerSection section, List<PickTowerIssue> issues)
        {
            if (section.Fronts < 1) issues.Add(Error(null, "Frentes: pon al menos 1 frente."));
            else if (section.Fronts > MaxFronts) issues.Add(Error(null, "Frentes: como máximo " + Count(MaxFronts) + "."));

            // Lote 2: the width of a front, and the length of the tower (fronts × width), which the front views and the plans draw.
            if (Positive(section.FrontWidth, "Ancho de frente", issues) && section.Fronts >= 1 && section.Fronts <= MaxFronts
                && section.Length > MaxLength + Tolerance)
                issues.Add(Error(null, "Largo de la torre: " + Count(section.Fronts) + " frentes de " + PickTowerNumbers.Inches(section.FrontWidth) + " miden "
                                       + PickTowerNumbers.Inches(section.Length) + "; como máximo " + PickTowerNumbers.Inches(MaxLength) + "."));

            Positive(section.LoadHeight, "Alto de la carga", issues);

            var leftOk = NonNegative(section.LeftBlockDepth, "Fondo del bloque izquierdo", issues);
            var rightOk = NonNegative(section.RightBlockDepth, "Fondo del bloque derecho", issues);
            if (leftOk && rightOk && section.LeftBlockDepth <= 0 && section.RightBlockDepth <= 0)
                issues.Add(Error(null, "La torre necesita fondo en al menos uno de los dos bloques."));

            Positive(section.TunnelWidth, "Ancho del túnel", issues);
            Positive(section.TunnelClearHeight, "Alto libre del túnel", issues);
            var beamOk = NonNegative(section.TunnelBeamDepth, "Peralte de la viga del túnel", issues);

            var count = section.LevelsOrEmpty.Count;
            if (count == 0) issues.Add(Error(null, "Agrega al menos un nivel."));
            else if (count > MaxLevels) issues.Add(Error(null, "Como máximo " + MaxLevels + " niveles."));

            // Lote 3: the depths of the headers the lateral draws, and where none fits (a warning: that part is drawn without headers).
            var headerOk = Positive(section.HeaderDepth, "Fondo de cabecera", issues);
            var beamHeaderOk = Positive(section.BeamHeaderDepth, "Fondo de cabecera sobre viga", issues);
            if (headerOk && leftOk && section.LeftBlockDepth > 0 && PickTowerStructure.FramesOf(section.LeftBlockDepth, section.HeaderDepth).Headers == 0)
                issues.Add(Warning(null, NoHeaderText("izquierdo", section.LeftBlockDepth, section.HeaderDepth)));
            if (headerOk && rightOk && section.RightBlockDepth > 0 && PickTowerStructure.FramesOf(section.RightBlockDepth, section.HeaderDepth).Headers == 0)
                issues.Add(Warning(null, NoHeaderText("derecho", section.RightBlockDepth, section.HeaderDepth)));
            if (beamHeaderOk && beamOk && leftOk && rightOk && IsFinite(section.TunnelWidth) && section.TunnelWidth > 0 && IsFinite(section.TunnelClearHeight)
                && section.LevelsOrEmpty.Any(level => level != null && IsFinite(level.Elevation) && !IsUnderTunnelBeam(section, level)))
            {
                // Review of Lote 3: the room is the stretch between the posts, and whether a header fits is the rule the drawing uses.
                var room = PickTowerStructure.TunnelSpanOf(section).Length;
                if (!(section.TunnelBeamDepth > 0))
                    issues.Add(Warning(null, "Sobre el túnel: sin viga (peralte 0) no hay dónde apoyar cabeceras; los niveles de arriba se dibujan sin ellas."));
                else if (PickTowerStructure.TunnelFramesOf(room, section.BeamHeaderDepth).Headers == 0)
                    issues.Add(Warning(null, "Sobre el túnel: en " + PickTowerNumbers.Inches(room) + " no cabe una cabecera de "
                                             + PickTowerNumbers.Inches(section.BeamHeaderDepth) + " con un separador de "
                                             + PickTowerNumbers.Inches(PickTowerStructure.MinimumSeparator) + " a cada lado; se dibuja sin cabeceras sobre la viga."));
            }
        }

        // A block where not even one header, its separator and the post at the edge of the tunnel fit.
        private static string NoHeaderText(string side, double depth, double header) =>
            "Bloque " + side + ": en " + PickTowerNumbers.Inches(depth) + " no cabe una cabecera de " + PickTowerNumbers.Inches(header) + " con un separador de "
            + PickTowerNumbers.Inches(PickTowerStructure.MinimumSeparator) + " y el poste de orilla de " + PickTowerNumbers.Inches(PickTowerStructure.EdgePostWidth)
            + "; se dibuja sin cabeceras.";

        private static void CheckLevel(PickTowerSection section, IReadOnlyList<PickTowerLevel> levels, int index, List<PickTowerIssue> issues)
        {
            var number = index + 1;
            var level = levels[index];
            if (level == null)
            {
                issues.Add(Error(number, "Nivel " + number + ": está vacío."));
                return;
            }

            var elevationOk = IsFinite(level.Elevation) && level.Elevation >= 0 && level.Elevation <= MaxLength;
            if (!(IsFinite(level.Elevation) && level.Elevation >= 0)) issues.Add(Error(number, "Nivel " + number + ": la elevación no puede ser negativa."));
            else if (!elevationOk) issues.Add(Error(number, "Nivel " + number + ": la elevación no puede pasar de " + PickTowerNumbers.Inches(MaxLength) + "."));

            var previous = index > 0 ? levels[index - 1] : null;
            if (elevationOk && previous != null && IsFinite(previous.Elevation) && level.Elevation <= previous.Elevation + Tolerance)
                issues.Add(Error(number, "Nivel " + number + ": la elevación (" + PickTowerNumbers.Inches(level.Elevation) + ") debe ser mayor que la del nivel "
                                         + index + " (" + PickTowerNumbers.Inches(previous.Elevation) + ")."));

            var depthOk = level.PositionDepth > 0 && IsFinite(level.PositionDepth) && level.PositionDepth <= MaxLength;
            if (!(level.PositionDepth > 0 && IsFinite(level.PositionDepth))) issues.Add(Error(number, "Nivel " + number + ": el fondo por posición debe ser mayor que 0."));
            else if (!depthOk) issues.Add(Error(number, "Nivel " + number + ": el fondo por posición no puede pasar de " + PickTowerNumbers.Inches(MaxLength) + "."));

            var leftOk = CheckLane(number, "izquierda", level.Left, issues);
            var rightOk = CheckLane(number, "derecha", level.Right, issues);
            var left = level.Left ?? PickTowerLane.Empty;
            var right = level.Right ?? PickTowerLane.Empty;
            if (leftOk && rightOk && left.IsEmpty && right.IsEmpty)
                issues.Add(Warning(number, "Nivel " + number + ": no tiene carriles."));

            if (elevationOk && depthOk && leftOk && rightOk) CheckFit(section, level, number, issues);

            var next = index + 1 < levels.Count ? levels[index + 1] : null;
            if (elevationOk && next != null && IsFinite(next.Elevation) && next.Elevation > level.Elevation && section.LoadHeight > 0
                && level.Elevation + section.LoadHeight > next.Elevation + Tolerance)
                issues.Add(Warning(number, "Nivel " + number + ": la carga llega a " + PickTowerNumbers.Inches(level.Elevation + section.LoadHeight)
                                           + " y el nivel " + (number + 1) + " está a " + PickTowerNumbers.Inches(next.Elevation) + "."));
        }

        // A side: an empty side carries no positions; a lane carries 1 to MaxPositions. True when the side is right.
        private static bool CheckLane(int number, string side, PickTowerLane lane, List<PickTowerIssue> issues)
        {
            lane ??= PickTowerLane.Empty;
            if (!Enum.IsDefined(typeof(PickTowerLaneType), lane.Type))
            {
                issues.Add(Error(number, "Nivel " + number + ", " + side + ": el tipo de carril no existe."));
                return false;
            }

            if (lane.IsEmpty)
            {
                if (lane.Positions == 0) return true;
                issues.Add(Error(number, "Nivel " + number + ", " + side + ": hay posiciones sin tipo de carril; elige el tipo o pon 0."));
                return false;
            }

            if (lane.Positions < 1)
            {
                issues.Add(Error(number, "Nivel " + number + ", " + side + ": pon cuántas posiciones de fondo tiene el carril."));
                return false;
            }

            if (lane.Positions > MaxPositions)
            {
                issues.Add(Error(number, "Nivel " + number + ", " + side + ": como máximo " + MaxPositions + " posiciones de fondo."));
                return false;
            }

            return true;
        }

        // Under the beam each lane fits in its block; above it, the two lanes together fit in the depth of the tower.
        private static void CheckFit(PickTowerSection section, PickTowerLevel level, int number, List<PickTowerIssue> issues)
        {
            var left = LaneLength(level, level.Left);
            var right = LaneLength(level, level.Right);
            if (IsUnderTunnelBeam(section, level))
            {
                var why = "; este nivel queda bajo la viga del túnel (" + PickTowerNumbers.Inches(level.Elevation) + " es menos que "
                          + PickTowerNumbers.Inches(section.TunnelTop) + ") y no puede entrar al túnel.";
                if (left > section.LeftBlockDepth + Tolerance)
                    issues.Add(Error(number, "Nivel " + number + ", izquierda: " + level.Left.Positions + " posiciones miden " + PickTowerNumbers.Inches(left)
                                             + " y el bloque izquierdo tiene " + PickTowerNumbers.Inches(section.LeftBlockDepth) + why));
                if (right > section.RightBlockDepth + Tolerance)
                    issues.Add(Error(number, "Nivel " + number + ", derecha: " + level.Right.Positions + " posiciones miden " + PickTowerNumbers.Inches(right)
                                             + " y el bloque derecho tiene " + PickTowerNumbers.Inches(section.RightBlockDepth) + why));
                return;
            }

            var total = section.TotalDepth;
            if (left + right > total + Tolerance)
                issues.Add(Error(number, "Nivel " + number + ": los dos carriles juntos miden " + PickTowerNumbers.Inches(left + right)
                                         + " y la torre tiene " + PickTowerNumbers.Inches(total) + " de fondo."));
        }

        private static bool Positive(double value, string what, List<PickTowerIssue> issues)
        {
            if (!(value > 0 && IsFinite(value))) issues.Add(Error(null, what + ": debe ser mayor que 0."));
            else if (value > MaxLength) issues.Add(Error(null, what + ": como máximo " + PickTowerNumbers.Inches(MaxLength) + "."));
            else return true;
            return false;
        }

        private static bool NonNegative(double value, string what, List<PickTowerIssue> issues)
        {
            if (!(value >= 0 && IsFinite(value))) issues.Add(Error(null, what + ": no puede ser negativo."));
            else if (value > MaxLength) issues.Add(Error(null, what + ": como máximo " + PickTowerNumbers.Inches(MaxLength) + "."));
            else return true;
            return false;
        }

        private static bool IsFinite(double value) => !double.IsNaN(value) && !double.IsInfinity(value);

        private static string Count(int value) => value.ToString("N0", CultureInfo.InvariantCulture);

        private static PickTowerIssue Error(int? level, string text) => new PickTowerIssue(PickTowerIssueSeverity.Error, level, text);

        private static PickTowerIssue Warning(int? level, string text) => new PickTowerIssue(PickTowerIssueSeverity.Warning, level, text);
    }
}
