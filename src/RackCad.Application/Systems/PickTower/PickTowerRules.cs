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

        /// <summary>The least height of a header, on the floor or over a tunnel (inches): in a lower one the lattice does not fit.</summary>
        public const double MinHeaderHeight = 36;

        private const double Tolerance = 1e-6;

        public static IReadOnlyList<PickTowerIssue> Check(PickTowerRack rack) => Check(rack, new List<Refused>());

        /// <summary>
        /// The tower without the loads its rules refuse, to show the rest of it while they are corrected: a narrower tunnel is seen with its headers
        /// and the beds that still fit. Null when what is wrong is not a load. Never what is inserted: that takes a tower with no errors.
        /// </summary>
        public static PickTowerRack WithoutWhatDoesNotFit(PickTowerRack rack)
        {
            var refused = new List<Refused>();
            var errors = Check(rack, refused).Count(issue => issue.IsError);
            if (errors == 0) return rack;
            if (refused.Count == 0) return null;

            var fronts = rack.Fronts.Select((front, i) =>
            {
                var cells = front.Cells?.ToArray() ?? Array.Empty<PickTowerCell>();
                foreach (var load in refused.Where(load => load.Front == i + 1))
                    cells[load.Level] = load.Side.HasValue ? cells[load.Level].With(load.Side.Value, PickTowerBed.Empty) : PickTowerCell.Empty;
                return front with { Cells = cells };
            }).ToArray();
            return rack with { Fronts = fronts };
        }

        /// <summary>A load the rules refuse: that of a side of a cell, or all of the cell.</summary>
        private readonly record struct Refused(int Front, int Level, PickTowerSide? Side);

        private static IReadOnlyList<PickTowerIssue> Check(PickTowerRack rack, List<Refused> refused)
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
            CheckLevels(rack, layout, issues);
            CheckFronts(rack, issues);
            CheckTunnels(rack, layout, issues);
            CheckOwnHeights(rack, layout, issues);
            CheckFloors(rack, issues);
            CheckSteel(rack, issues);
            if (!issues.Any(i => i.IsError)) CheckCells(rack, layout, issues, refused);
            return issues;
        }

        public static bool IsValid(PickTowerRack rack) => Check(rack).All(issue => !issue.IsError);

        private static void CheckMeasures(PickTowerRack rack, List<PickTowerIssue> issues)
        {
            if (!Enum.IsDefined(typeof(FrameConstruction), rack.Construction)) issues.Add(Error("Cabeceras: el tipo no existe."));
            else if (PickTowerCabeceraTemplate.Of(rack) is { } template && template.Cabecera.Construction != rack.Construction)
                issues.Add(Error("Cabeceras: la plantilla «" + template.Name + "» es de otro tipo. Elige otra, o «Calculadas»."));
            Positive(rack.Height, "Altura", issues);
            if (rack.Height > 0 && rack.Height < MinHeaderHeight - Tolerance) issues.Add(Error("Altura: como mínimo " + PickTowerNumbers.Inches(MinHeaderHeight) + "."));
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
                if (rack.HasTunnel) Beam(rack.TunnelBeam, "Alto de la viga");
                if (rack.CrossTunnels?.Count > 0) Beam(rack.CrossTunnelBeam, "Alto de la viga de los túneles transversales");
            }

            void Beam(double height, string what)
            {
                if (!(height >= 0)) issues.Add(Error(what + ": no puede ser negativo."));
                else if (height > MaxLength) issues.Add(Error(what + ": como máximo " + PickTowerNumbers.Inches(MaxLength) + "."));
            }

            Positive(rack.PalletFront, "Frente de tarima", issues);
            Positive(rack.PalletDepth, "Fondo de tarima", issues);
            Positive(rack.PalletHeight, "Alto de tarima", issues);
            Positive(rack.FrontWidth, "Ancho de frente", issues);
            foreach (var depth in rack.ModuleDepths ?? Array.Empty<PickTowerModuleDepth>())
                if (depth == null || !(depth.Depth > 0) || depth.Depth > MaxLength) issues.Add(Error("Avanzado: un fondo debe ser mayor que 0."));
            if ((rack.HeaderHeights ?? Array.Empty<PickTowerHeaderHeight>()).Any(own => own == null || !(own.Height > 0) || own.Height > MaxLength))
                issues.Add(Error("Avanzado: la altura de una cabecera debe ser mayor que 0, y como máximo " + PickTowerNumbers.Inches(MaxLength) + "."));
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

        private static void CheckLevels(PickTowerRack rack, PickTowerLayout layout, List<PickTowerIssue> issues)
        {
            var levels = rack.Levels ?? Array.Empty<double>();
            var highest = Math.Max(rack.Height, layout.Highest); // the lines that go higher may carry one more level (Lote 11)
            if (levels.Count > MaxLevels) issues.Add(Error("Como máximo " + MaxLevels + " niveles."));
            for (var i = 0; i < levels.Count; i++)
            {
                var name = LevelName(i + 1);
                if (!(levels[i] > 0) || levels[i] > MaxLength) issues.Add(Error(name + ": la elevación debe ser mayor que 0.", i + 1));
                else if (i > 0 && levels[i] <= levels[i - 1] + Tolerance)
                    issues.Add(Error(name + ": su elevación (" + PickTowerNumbers.Inches(levels[i]) + ") debe ser mayor que la del nivel " + i + " ("
                                     + PickTowerNumbers.Inches(levels[i - 1]) + ").", i + 1));
                else if (levels[i] >= highest - Tolerance)
                    issues.Add(Error(name + ": su elevación (" + PickTowerNumbers.Inches(levels[i]) + ") llega arriba de las cabeceras ("
                                     + PickTowerNumbers.Inches(highest) + "). "
                                     + (PickTowerHeights.FixedBy(rack) is { } template ? "Elige una plantilla más alta que «" + template.Name + "», o «Calculadas»."
                                         : "Súbelas, o borra su altura para que se calcule."), i + 1));
            }
        }

        private static void CheckTunnels(PickTowerRack rack, PickTowerLayout layout, List<PickTowerIssue> issues)
        {
            var tunnels = rack.CrossTunnels ?? Array.Empty<PickTowerCrossTunnel>();
            if (rack.HasTunnel) CheckStand(rack, layout.Central, "Túnel", "las cabeceras de arriba del túnel", issues);
            if (layout.HasLinesAcross) CheckStand(rack, layout.Across, "Túneles transversales", "los postes de arriba de los túneles transversales", issues);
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

        /// <summary>Lote 16: the most separators between two frames.</summary>
        public const int MaxTies = 20;

        // The steel of the tunnels (Lote 16, ADR-0088): what is written of it. Whether its templates fit and where each piece goes, only the catalog of sections tells
        // (PickTowerSteelPlan).
        private static void CheckSteel(PickTowerRack rack, List<PickTowerIssue> issues)
        {
            if (rack.Steel is not { IsOn: true } steel) return;
            if (!Enum.IsDefined(typeof(PickTowerTunnelSupport), steel.Support)) issues.Add(Error("Túneles: elige cómo se carga el túnel central."));
            if (!Enum.IsDefined(typeof(PickTowerTunnelMeasure), steel.Measure)) issues.Add(Error("Túneles: elige de dónde sale el ancho del túnel central."));
            if (!Enum.IsDefined(typeof(PickTowerTransferClear), steel.UnderTransfer)) issues.Add(Error("Túneles: elige el alto libre bajo los marcos de transferencia."));
            if (rack.HasTunnel && steel.Support == PickTowerTunnelSupport.Frames && steel.Measure == PickTowerTunnelMeasure.InsideFrames && (!(steel.InsideWidth > 0) || steel.InsideWidth > MaxLength))
                issues.Add(Error("Túneles: el ancho libre entre las columnas de los marcos debe ser mayor que 0."));
            if (steel.Ties < 0 || steel.Ties > MaxTies) issues.Add(Error("Túneles: los separadores entre dos marcos del túnel central van de 0 a " + MaxTies + "."));
            var tunnels = rack.CrossTunnels ?? Array.Empty<PickTowerCrossTunnel>();
            for (var i = 0; i < tunnels.Count; i++)
            {
                var cross = steel.CrossAt(i);
                var name = "Túneles, túnel transversal " + (i + 1);
                if (cross.Ties < 0 || cross.Ties > MaxTies) issues.Add(Error(name + ": los separadores entre dos marcos van de 0 a " + MaxTies + "."));
                if (!Enum.IsDefined(typeof(PickTowerTransferJoint), cross.Joint)) issues.Add(Error(name + ": elige cómo llegan las vigas al marco de transferencia."));
            }

            if (!rack.HasTunnel && tunnels.Count == 0) issues.Add(Warning("Túneles: el acero está encendido, pero la torre no tiene túneles: no se dibuja nada de él."));
        }

        /// <summary>The most joists and the most rails a floor of an aisle takes.</summary>
        public const int MaxFloorPieces = 20;

        // The floors of the aisles (Lote 11): what is written of them. Where each piece goes, and whether the posts reach it, only the catalog tells
        // (PickTowerFloorPlan).
        private static void CheckFloors(PickTowerRack rack, List<PickTowerIssue> issues)
        {
            var floors = rack.Floors;
            var levels = Enumerable.Range(1, Math.Max(0, rack.LevelCount - 1)).Where(level => Enumerable.Range(1, rack.Fronts.Count).Any(front => rack.HasFloorAt(front, level))).ToList();
            if (levels.Count == 0) return;
            if (!(floors.BeamPeralte > 0) || floors.BeamPeralte > MaxLength) issues.Add(Error("Piso de los pasillos: el peralte del larguero debe ser mayor que 0."));
            if (floors.Joists < 0 || floors.Joists > MaxFloorPieces) issues.Add(Error("Piso de los pasillos: los entrepaños por frente van de 0 a " + MaxFloorPieces + "."));
            if (floors.Rails < 0 || floors.Rails > MaxFloorPieces) issues.Add(Error("Piso de los pasillos: los travesaños del barandal van de 0 a " + MaxFloorPieces + "."));
            if (floors.Rails > 0 && (!(floors.RailHeight > 0) || floors.RailHeight > MaxLength)) issues.Add(Error("Piso de los pasillos: la altura del barandal debe ser mayor que 0."));
            var below = 0;
            foreach (var level in levels)
            {
                var elevation = ElevationOf(level);
                if (!(elevation > 0) || elevation > MaxLength) issues.Add(Error("Piso del pasillo en el " + LevelName(level).ToLowerInvariant() + ": su elevación debe ser mayor que 0.", level));
                else if (below > 0 && elevation <= ElevationOf(below) + Tolerance && (floors.ElevationAt(level) ?? floors.ElevationAt(below)) != null) // the beds' own are said as levels
                    issues.Add(Error("Piso del pasillo en el " + LevelName(level).ToLowerInvariant() + ": debe quedar arriba del piso del " + LevelName(below).ToLowerInvariant() + ".", level));
                below = level;
            }

            double ElevationOf(int level) => floors.ElevationAt(level) ?? rack.Levels[level - 1];
        }

        // A header with a height of its own (Lote 11) still has to hold its lattice, and so does what it joins: the separators beside it are as high as the
        // lower of their two headers, and over a tunnel they start on its beam. The same one in several lines is one finding.
        private static void CheckOwnHeights(PickTowerRack rack, PickTowerLayout layout, List<PickTowerIssue> issues)
        {
            if (!(rack.HeaderHeights?.Count > 0)) return;
            var found = new List<(string Text, List<int> Lines)>();
            foreach (var line in layout.Lines)
                foreach (var header in layout.Modules.Where(module => module.IsHeader))
                {
                    if (!(layout.OwnHeight(line.Line, header) is double own)) continue;
                    var from = Enumerable.Range(Math.Max(0, header.Index - 1), 3).Where(index => index < line.Spans.Count).Max(index => line.Spans[index].Base);
                    if (own - from >= MinHeaderHeight - Tolerance) continue;
                    var text = " llega a " + PickTowerNumbers.Inches(own) + (from > 0 ? ", y lo que va sobre el túnel empieza a " + PickTowerNumbers.Inches(from) : string.Empty)
                               + ": ponle al menos " + PickTowerNumbers.Inches(from + MinHeaderHeight) + ".";
                    text = "Avanzado: la " + HeaderName(layout, header).ToLowerInvariant() + "{0}" + text;
                    var at = found.FindIndex(one => one.Text == text);
                    if (at < 0) found.Add((text, new List<int> { line.Line }));
                    else found[at].Lines.Add(line.Line);
                }

            foreach (var (text, lines) in found) issues.Add(Error(text.Replace("{0}", " de " + LinesText(lines))));
            var hidden = layout.LinesInNoCut.ToList();
            if (hidden.Count > 0)
                issues.Add(Warning("Avanzado: ningún corte muestra las alturas de " + LinesText(hidden) + ", porque cada corte dibuja una sola de las dos líneas de su frente. El BOM sí las cuenta."));
        }

        /// <summary>«Cabecera 3»: its number in the row, from side A to side B, as «Avanzado» counts them.</summary>
        public static string HeaderName(PickTowerLayout layout, PickTowerModule header) =>
            "Cabecera " + layout.Modules.Count(module => module.IsHeader && module.Index <= header.Index).ToString(CultureInfo.InvariantCulture);

        /// <summary>«P7», «P7 y P8», «P1 a P35»: the lines of posts as the table of the safety calls them, P1 before front 1.</summary>
        public static string LinesText(IEnumerable<int> lines) => Listed(lines.Select(line => line + 1), "P");

        // What is over a tunnel: room for a header, and its free height when a low level brings its beam down.
        private static void CheckStand(PickTowerRack rack, PickTowerStand stand, string name, string over, List<PickTowerIssue> issues)
        {
            if (rack.Height - stand.Base < MinHeaderHeight - Tolerance)
                issues.Add(Error(name + ": lo de arriba empieza a " + PickTowerNumbers.Inches(stand.Base) + " y deben quedar al menos "
                                 + PickTowerNumbers.Inches(MinHeaderHeight) + " de cabecera (la altura es " + PickTowerNumbers.Inches(rack.Height) + ")."));
            if (!(stand.LoweredBy is int level)) return;
            var up = "Sube el nivel " + level.ToString(CultureInfo.InvariantCulture) + " a "
                     + PickTowerNumbers.Inches(Math.Ceiling(rack.Levels[level - 1] + stand.Drop)) + " para conservar " + PickTowerNumbers.Inches(rack.TunnelClear) + ".";
            if (stand.Clear < Tolerance)
                issues.Add(Error(name + ": no queda alto libre debajo de los largueros del nivel " + level.ToString(CultureInfo.InvariantCulture) + ". " + up, level));
            else
                issues.Add(Warning(name + ": " + over + " bajan hasta " + PickTowerNumbers.Inches(stand.Base) + " para sostener los largueros del nivel "
                                   + level.ToString(CultureInfo.InvariantCulture) + ", y quedan " + PickTowerNumbers.Inches(stand.Clear) + " libres. " + up, level));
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

        private static void CheckCells(PickTowerRack rack, PickTowerLayout layout, List<PickTowerIssue> issues, List<Refused> refused)
        {
            var found = new List<(int Level, string Text, bool IsError, List<int> Fronts)>();
            void Add(int level, int front, string text, bool isError = true, PickTowerSide? side = null)
            {
                if (isError) refused.Add(new Refused(front, level, side));
                var at = found.FindIndex(f => f.Level == level && f.Text == text);
                if (at < 0) found.Add((level, text, isError, new List<int> { front }));
                else found[at].Fronts.Add(front);
            }

            var loads = 0;
            for (var front = 1; front <= rack.Fronts.Count; front++)
            {
                var below = new List<(int Level, PickTowerStretch Load)>();
                for (var level = 0; level < rack.LevelCount; level++)
                {
                    var here = new List<PickTowerStretch>();
                    var through = PickTowerLayout.EffectiveThrough(rack, front, level);
                    if (through != null)
                    {
                        loads++;
                        var text = ThroughFault(rack, layout, front, level, through);
                        if (text != null) Add(level, front, text);
                        else here.Add(PickTowerStretch.Of(layout, level, through.LoadedAtB ? PickTowerSide.B : PickTowerSide.A, PickTowerBedKind.Dynamic, layout.TotalDepth));
                        CheckHeights(level, front, here, below);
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
                            Add(level, front, "lado " + side + ": " + text, side: side);
                        }
                        else
                        {
                            spans[(int)side] = layout.ReachOf(front, level, side, bed).Length;
                            here.Add(PickTowerStretch.Of(layout, level, side, bed.Kind, spans[(int)side]));
                        }
                    }

                    if (!faults && spans[0] + spans[1] > layout.TotalDepth + PickTowerLayout.ReachTolerance)
                        Add(level, front, "las camas de los dos lados se enciman: la de A mide " + PickTowerNumbers.Inches(spans[0]) + ", la de B "
                                          + PickTowerNumbers.Inches(spans[1]) + " y la torre " + PickTowerNumbers.Inches(layout.TotalDepth) + ".");
                    CheckHeights(level, front, here, below);
                }
            }

            foreach (var (level, text, isError, fronts) in found)
            {
                var whole = FrontsText(fronts) + ", " + LevelName(level).ToLowerInvariant() + ", " + text;
                issues.Add(isError ? Error(whole, level) : Warning(whole, level));
            }

            if (loads == 0) issues.Add(Warning("La torre no lleva ninguna tarima: elige celdas de la matriz y di qué llevan."));

            // The beds rise from their lower end: what is free over and under them is measured along them, not from the elevation of the level.
            void CheckHeights(int level, int front, List<PickTowerStretch> here, List<(int Level, PickTowerStretch Load)> below)
            {
                // The posts of its two lines have to go up to the bed where each one holds it.
                var over = here.SelectMany(load => new[] { front - 1, front }.SelectMany(layout.PostsOf)
                        .Where(post => post.Position >= load.From - PickTowerLayout.ReachTolerance && post.Position <= load.To + PickTowerLayout.ReachTolerance)
                        .Select(post => (Post: post, Bed: load.ElevationAt(Math.Min(load.To, Math.Max(load.From, post.Position))))))
                    .Where(one => one.Bed > one.Post.Span.Top + Tolerance).ToList();
                if (over.Count > 0 && over.All(one => one.Post.Span.Top == rack.Height))
                    Add(level, front, "su cama sube hasta " + PickTowerNumbers.Inches(here.Max(load => load.Top)) + " en la parte alta y las cabeceras llegan a "
                                      + PickTowerNumbers.Inches(rack.Height) + ": baja el nivel o sube la altura.");
                else if (over.Count > 0)
                {
                    var (post, bed) = over.OrderBy(one => one.Post.Span.Top - one.Bed).First();
                    Add(level, front, "su cama sube hasta " + PickTowerNumbers.Inches(bed) + " y una de sus cabeceras llega a " + PickTowerNumbers.Inches(post.Span.Top)
                                      + ": súbela en «Avanzado» o baja el nivel.");
                }

                var tight = here.SelectMany(load => below.Select(one => (one.Level, Room: load.RoomOver(one.Load)))).Where(one => one.Room.HasValue)
                    .OrderBy(one => one.Room.Value).FirstOrDefault();
                if (tight.Room < Tolerance) Add(level, front, "se encima con lo que lleva " + UnderName(tight.Level) + ".");
                else if (tight.Room < rack.PalletHeight - Tolerance)
                    Add(level, front, "sobre " + UnderName(tight.Level) + " quedan " + PickTowerNumbers.Inches(tight.Room.Value) + " en la parte más justa y la tarima mide "
                                      + PickTowerNumbers.Inches(rack.PalletHeight) + " de alto.", isError: false);
                below.AddRange(here.Select(load => (level, load)));
            }
        }

        private static string UnderName(int level) => level <= 0 ? "el piso" : "el nivel " + level.ToString(CultureInfo.InvariantCulture);

        private static string ThroughFault(PickTowerRack rack, PickTowerLayout layout, int front, int level, PickTowerThroughBed bed)
        {
            if (level == 0) return "el dinámico de lado a lado va en los niveles de arriba, no en el piso.";
            if (bed.Pallets < 1 || bed.Pallets > MaxPallets) return "pon de 1 a " + MaxPallets + " tarimas de fondo.";
            var reach = layout.ReachOf(front, level, bed);
            if (reach.Modules == 0) return "el dinámico de lado a lado pasaría por el túnel: sube el nivel a " + PickTowerNumbers.Inches(rack.TunnelClear) + " o más.";
            return reach.Fits ? null : Needs(bed.Pallets, rack, reach.Needed) + " y la torre tiene " + PickTowerNumbers.Inches(reach.Room) + " de fondo.";
        }

        private static string BedFault(PickTowerRack rack, PickTowerLayout layout, int front, int level, PickTowerSide side, PickTowerBed bed)
        {
            if (!Enum.IsDefined(typeof(PickTowerBedKind), bed.Kind)) return "no dice qué lleva.";
            if (bed.Pallets < 1 || bed.Pallets > MaxPallets) return "pon de 1 a " + MaxPallets + " tarimas de fondo.";
            if (bed.Kind == PickTowerBedKind.Floor && level > 0) return "«Picking a piso» solo va en el piso.";
            var reach = layout.ReachOf(front, level, side, bed);
            if (reach.Fits) return null;
            if (reach.Modules == 1 && reach.Needed <= reach.Room + PickTowerLayout.ReachTolerance)
                return "antes del túnel solo hay una cabecera, y una cama ocupa al menos una cabecera y un separador.";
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
            var count = (fronts ?? Array.Empty<int>()).Distinct().Count();
            return count == 0 ? "Ningún frente" : count == 1 ? "Frente " + fronts[0] : "Frentes " + Listed(fronts);
        }

        // «1 a 6», «1, 3 y 8 a 12».
        private static string Listed(IEnumerable<int> numbers, string mark = "")
        {
            string Name(int number) => mark + number.ToString(CultureInfo.InvariantCulture);
            var sorted = numbers.Distinct().OrderBy(n => n).ToList();
            var parts = new List<string>();
            for (var i = 0; i < sorted.Count;)
            {
                var j = i;
                while (j + 1 < sorted.Count && sorted[j + 1] == sorted[j] + 1) j++;
                if (j - i >= 2) parts.Add(Name(sorted[i]) + " a " + Name(sorted[j]));
                else
                    for (var k = i; k <= j; k++) parts.Add(Name(sorted[k]));
                i = j + 1;
            }

            return parts.Count == 1 ? parts[0] : string.Join(", ", parts.Take(parts.Count - 1)) + " y " + parts[parts.Count - 1];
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
