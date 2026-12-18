using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using RackCad.Domain.RackFrames;
using RackCad.Domain.Systems.PickTower;

namespace RackCad.Application.Systems.PickTower
{
    public enum PickTowerIssueSeverity
    {
        Error,
        Warning,
    }

    /// <summary>One finding about a tower: its level (0 = the floor) when it is about one, and the text the page shows.</summary>
    public sealed record PickTowerIssue(PickTowerIssueSeverity Severity, int? Level, string Text)
    {
        public bool IsError => Severity == PickTowerIssueSeverity.Error;
    }

    /// <summary>
    /// I-79 (Lote 7): what is wrong in a tower described front by front. An error stops the drawing; a warning only says. The same fault in
    /// many fronts is one finding with the fronts it is in.
    /// </summary>
    public static class PickTowerRules
    {
        public const int MaxFronts = 200;

        public const int MaxHeaders = 12;

        public const int MaxLevels = 12;

        public const int MaxPallets = 60;

        public const double MinModuleDepth = 5;

        public const double MaxLength = 20000;

        /// <summary>The least height of the headers over a tunnel (inches).</summary>
        public const double MinHeaderOverTunnel = 36;

        private const double Tolerance = 1e-6;

        public static IReadOnlyList<PickTowerIssue> Check(PickTowerRack rack)
        {
            var issues = new List<PickTowerIssue>();
            if (rack == null)
            {
                issues.Add(Error("No hay ninguna torre que revisar."));
                return issues;
            }

            CheckMeasures(rack, issues);
            if (issues.Count > 0) return issues; // the rest measures beds with these numbers

            var layout = PickTowerLayout.Of(rack);
            CheckModules(rack, layout, issues);
            CheckLevels(rack, issues);
            CheckFronts(rack, issues);
            CheckTunnels(rack, issues);
            if (!issues.Any(i => i.IsError)) CheckCells(rack, layout, issues);
            return issues;
        }

        public static bool IsValid(PickTowerRack rack) => Check(rack).All(issue => !issue.IsError);

        private static void CheckMeasures(PickTowerRack rack, List<PickTowerIssue> issues)
        {
            if (!Enum.IsDefined(typeof(FrameConstruction), rack.Construction)) issues.Add(Error("Cabeceras: el tipo no existe."));
            Positive(rack.Height, "Altura", issues);
            Headers(rack.HeadersA, "A", issues);
            Headers(rack.HeadersB, "B", issues);
            Positive(rack.HeaderDepth, "Fondo de cabecera", issues);
            Positive(rack.SeparatorDepth, "Separador", issues);
            if (rack.HasTunnel)
            {
                Positive(rack.TunnelWidth, "Ancho del túnel", issues);
                Positive(rack.UpperHeaderDepth, "Fondo de cabecera arriba del túnel", issues);
            }

            if (HasTunnels(rack))
            {
                Positive(rack.TunnelClear, "Alto libre del túnel", issues);
                if (!(rack.TunnelBeam >= 0) || rack.TunnelBeam > MaxLength) issues.Add(Error("Alto de la viga: no puede ser negativo."));
            }

            Positive(rack.PalletFront, "Frente de tarima", issues);
            Positive(rack.PalletDepth, "Fondo de tarima", issues);
            Positive(rack.PalletHeight, "Alto de tarima", issues);
            Positive(rack.FrontWidth, "Ancho de frente", issues);
            foreach (var depth in rack.ModuleDepths ?? Array.Empty<PickTowerModuleDepth>())
                if (depth == null || !(depth.Depth > 0) || depth.Depth > MaxLength) issues.Add(Error("Avanzado: un fondo debe ser mayor que 0."));
        }

        private static void CheckModules(PickTowerRack rack, PickTowerLayout layout, List<PickTowerIssue> issues)
        {
            var headers = 0;
            var separators = 0;
            foreach (var module in layout.Modules)
            {
                var name = module.IsHeader ? "Cabecera " + ++headers : "Separador " + ++separators;
                if (module.Depth < MinModuleDepth - Tolerance)
                    issues.Add(Error(name + ": mide " + PickTowerNumbers.Inches(module.Depth) + "; el mínimo es " + PickTowerNumbers.Inches(MinModuleDepth) + "."));
            }

            foreach (var depth in rack.ModuleDepths ?? Array.Empty<PickTowerModuleDepth>())
                if (depth.Index < 0 || depth.Index >= layout.Modules.Count) issues.Add(Error("Avanzado: hay un fondo de una pieza que la torre ya no tiene."));
            if (layout.TotalDepth > MaxLength)
                issues.Add(Error("La torre mide " + PickTowerNumbers.Inches(layout.TotalDepth) + " de fondo; el máximo es " + PickTowerNumbers.Inches(MaxLength) + "."));
        }

        private static void CheckLevels(PickTowerRack rack, List<PickTowerIssue> issues)
        {
            var levels = rack.Levels ?? Array.Empty<double>();
            if (levels.Count > MaxLevels) issues.Add(Error("Como máximo " + MaxLevels + " niveles."));
            for (var i = 0; i < levels.Count; i++)
            {
                var name = LevelName(i + 1);
                if (!(levels[i] > 0) || levels[i] > MaxLength) issues.Add(Error(name + ": la elevación debe ser mayor que 0.", i + 1));
                else if (i > 0 && levels[i] <= levels[i - 1] + Tolerance)
                    issues.Add(Error(name + ": su elevación (" + PickTowerNumbers.Inches(levels[i]) + ") debe ser mayor que la del nivel " + i + " ("
                                     + PickTowerNumbers.Inches(levels[i - 1]) + ").", i + 1));
                else if (levels[i] >= rack.Height - Tolerance)
                    issues.Add(Error(name + ": su elevación (" + PickTowerNumbers.Inches(levels[i]) + ") llega arriba de las cabeceras ("
                                     + PickTowerNumbers.Inches(rack.Height) + ").", i + 1));
                else if (i > 0 && levels[i] - levels[i - 1] < rack.PalletHeight)
                    issues.Add(Warning(name + ": del nivel " + i + " a este hay " + PickTowerNumbers.Inches(levels[i] - levels[i - 1])
                                       + " y la tarima mide " + PickTowerNumbers.Inches(rack.PalletHeight) + " de alto.", i + 1));
            }
        }

        private static void CheckTunnels(PickTowerRack rack, List<PickTowerIssue> issues)
        {
            var tunnels = rack.CrossTunnels ?? Array.Empty<PickTowerCrossTunnel>();
            if (HasTunnels(rack) && rack.Height - rack.TunnelTop < MinHeaderOverTunnel - Tolerance)
                issues.Add(Error("Túnel: su alto libre más la viga llegan a " + PickTowerNumbers.Inches(rack.TunnelTop) + "; arriba deben quedar al menos "
                                 + PickTowerNumbers.Inches(MinHeaderOverTunnel) + " de cabecera (la altura es " + PickTowerNumbers.Inches(rack.Height) + ")."));
            var fronts = rack.Fronts?.Count ?? 0;
            for (var i = 0; i < tunnels.Count; i++)
            {
                var tunnel = tunnels[i];
                var name = "Túnel transversal " + (i + 1);
                if (tunnel == null || !Enum.IsDefined(typeof(PickTowerSide), tunnel.Side)) issues.Add(Error(name + ": elige su lado."));
                else if (tunnel.From < 1 || tunnel.To > fronts || tunnel.From > tunnel.To)
                    issues.Add(Error(name + ": va de un frente a otro, entre 1 y " + fronts + "."));
                else
                    for (var j = 0; j < i; j++)
                        if (tunnels[j] != null && tunnels[j].Side == tunnel.Side && tunnels[j].From <= tunnel.To && tunnel.From <= tunnels[j].To)
                            issues.Add(Error(name + ": se encima con el túnel transversal " + (j + 1) + ", del mismo lado."));
            }
        }

        private static void CheckFronts(PickTowerRack rack, List<PickTowerIssue> issues)
        {
            var fronts = rack.Fronts ?? Array.Empty<PickTowerFront>();
            if (fronts.Count < 1)
            {
                issues.Add(Error("Frentes: pon al menos 1 frente."));
                return;
            }

            if (fronts.Count > MaxFronts) issues.Add(Error("Frentes: como máximo " + MaxFronts + "."));
            for (var i = 0; i < fronts.Count; i++)
            {
                var front = fronts[i];
                if (front == null || !Enum.IsDefined(typeof(PickTowerFrontUse), front.Use)) issues.Add(Error("Frente " + (i + 1) + ": no dice qué es."));
                else if (front.Width.HasValue && (!(front.Width.Value > 0) || front.Width.Value > MaxLength))
                    issues.Add(Error("Frente " + (i + 1) + ": su ancho debe ser mayor que 0."));
            }

            if (issues.Any(issue => issue.IsError)) return;
            if (fronts.All(front => front.Use == PickTowerFrontUse.Blank))
                issues.Add(Error("Todos los frentes están en blanco: deja al menos uno con tarimas o de pasillo."));
            var length = fronts.Sum(rack.WidthOf);
            if (length > MaxLength)
                issues.Add(Error("La torre mide " + PickTowerNumbers.Inches(length) + " de largo; el máximo es " + PickTowerNumbers.Inches(MaxLength) + "."));
            var narrow = Enumerable.Range(1, fronts.Count)
                .Where(n => fronts[n - 1].Use == PickTowerFrontUse.Loaded && rack.WidthOf(fronts[n - 1]) < rack.PalletFront).ToList();
            if (narrow.Count > 0) issues.Add(Warning(FrontsText(narrow) + ": la tarima (" + PickTowerNumbers.Inches(rack.PalletFront) + " de frente) no cabe en el ancho."));
        }

        private static void CheckCells(PickTowerRack rack, PickTowerLayout layout, List<PickTowerIssue> issues)
        {
            var found = new List<(int Level, string Text, List<int> Fronts)>();
            void Add(int level, int front, string text)
            {
                var at = found.FindIndex(f => f.Level == level && f.Text == text);
                if (at < 0) found.Add((level, text, new List<int> { front }));
                else found[at].Fronts.Add(front);
            }

            var loads = 0;
            for (var front = 1; front <= rack.Fronts.Count; front++)
                for (var level = 0; level < rack.LevelCount; level++)
                {
                    var through = PickTowerLayout.EffectiveThrough(rack, front, level);
                    if (through != null)
                    {
                        loads++;
                        var text = ThroughFault(rack, layout, front, level, through);
                        if (text != null) Add(level, front, text);
                        continue;
                    }

                    var spans = new double[2];
                    var faults = false;
                    foreach (var side in new[] { PickTowerSide.A, PickTowerSide.B })
                    {
                        var bed = PickTowerLayout.EffectiveBed(rack, front, level, side);
                        if (bed.IsEmpty) continue;
                        loads++;
                        var text = BedFault(rack, layout, front, level, side, bed);
                        if (text != null)
                        {
                            faults = true;
                            Add(level, front, "lado " + side + ": " + text);
                        }
                        else spans[(int)side] = layout.ReachOf(front, level, side, bed).Length;
                    }

                    if (!faults && spans[0] + spans[1] > layout.TotalDepth + PickTowerLayout.ReachTolerance)
                        Add(level, front, "las camas de los dos lados se enciman: la de A mide " + PickTowerNumbers.Inches(spans[0]) + ", la de B "
                                          + PickTowerNumbers.Inches(spans[1]) + " y la torre " + PickTowerNumbers.Inches(layout.TotalDepth) + ".");
                }

            foreach (var (level, text, fronts) in found)
                issues.Add(Error(FrontsText(fronts) + ", " + LevelName(level).ToLowerInvariant() + ", " + text, level));
            if (loads == 0) issues.Add(Warning("La torre no lleva ninguna tarima: elige celdas de la matriz y di qué llevan."));
        }

        private static string ThroughFault(PickTowerRack rack, PickTowerLayout layout, int front, int level, PickTowerThroughBed bed)
        {
            if (level == 0) return "la cama corrida va en los niveles de arriba, no en el piso.";
            if (bed.Pallets < 1 || bed.Pallets > MaxPallets) return "pon de 1 a " + MaxPallets + " tarimas de fondo.";
            var reach = layout.ReachOf(front, level, bed);
            if (reach.Modules == 0) return "la cama corrida pasaría por el túnel: sube el nivel a " + PickTowerNumbers.Inches(rack.TunnelClear) + " o más.";
            return reach.Fits ? null : Needs(bed.Pallets, rack, reach.Needed) + " y la torre tiene " + PickTowerNumbers.Inches(reach.Room) + " de fondo.";
        }

        private static string BedFault(PickTowerRack rack, PickTowerLayout layout, int front, int level, PickTowerSide side, PickTowerBed bed)
        {
            if (!Enum.IsDefined(typeof(PickTowerBedKind), bed.Kind)) return "no dice qué lleva.";
            if (bed.Pallets < 1 || bed.Pallets > MaxPallets) return "pon de 1 a " + MaxPallets + " tarimas de fondo.";
            if (bed.Kind == PickTowerBedKind.Floor && level > 0) return "«Picking a piso» solo va en el piso.";
            var reach = layout.ReachOf(front, level, side, bed);
            if (reach.Fits) return null;
            return Needs(bed.Pallets, rack, reach.Needed) + " y hay " + PickTowerNumbers.Inches(reach.Room)
                   + (layout.IsUnderTunnel(level) && HasTunnels(rack) ? " antes del túnel." : ".");
        }

        private static bool HasTunnels(PickTowerRack rack) => rack.HasTunnel || rack.CrossTunnels?.Count > 0;

        private static string Needs(int pallets, PickTowerRack rack, double needed) =>
            pallets + (pallets == 1 ? " tarima de " + PickTowerNumbers.Inches(rack.PalletDepth) + " mide " : " tarimas de " + PickTowerNumbers.Inches(rack.PalletDepth) + " miden ")
            + PickTowerNumbers.Inches(needed);

        /// <summary>«Piso», «Nivel 1»…</summary>
        public static string LevelName(int level) => level <= 0 ? "Piso" : "Nivel " + level.ToString(CultureInfo.InvariantCulture);

        /// <summary>«Frente 3», «Frentes 1 a 6», «Frentes 1, 3 y 8 a 12».</summary>
        public static string FrontsText(IReadOnlyList<int> fronts)
        {
            var sorted = (fronts ?? Array.Empty<int>()).Distinct().OrderBy(n => n).ToList();
            if (sorted.Count == 0) return "Ningún frente";
            if (sorted.Count == 1) return "Frente " + sorted[0];
            var parts = new List<string>();
            for (var i = 0; i < sorted.Count;)
            {
                var j = i;
                while (j + 1 < sorted.Count && sorted[j + 1] == sorted[j] + 1) j++;
                if (j - i >= 2) parts.Add(sorted[i] + " a " + sorted[j]);
                else
                    for (var k = i; k <= j; k++) parts.Add(sorted[k].ToString(CultureInfo.InvariantCulture));
                i = j + 1;
            }

            return "Frentes " + (parts.Count == 1 ? parts[0] : string.Join(", ", parts.Take(parts.Count - 1)) + " y " + parts[parts.Count - 1]);
        }

        private static void Headers(int count, string side, List<PickTowerIssue> issues)
        {
            if (count < 1 || count > MaxHeaders) issues.Add(Error("Cabeceras del lado " + side + ": pon de 1 a " + MaxHeaders + "."));
        }

        private static void Positive(double value, string what, List<PickTowerIssue> issues)
        {
            if (!(value > 0) || double.IsInfinity(value)) issues.Add(Error(what + ": debe ser mayor que 0."));
            else if (value > MaxLength) issues.Add(Error(what + ": como máximo " + PickTowerNumbers.Inches(MaxLength) + "."));
        }

        private static PickTowerIssue Error(string text, int? level = null) => new PickTowerIssue(PickTowerIssueSeverity.Error, level, text);

        private static PickTowerIssue Warning(string text, int? level = null) => new PickTowerIssue(PickTowerIssueSeverity.Warning, level, text);
    }
}
