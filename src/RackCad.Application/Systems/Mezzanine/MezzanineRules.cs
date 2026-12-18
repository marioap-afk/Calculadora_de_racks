using System;
using System.Collections.Generic;
using System.Linq;
using RackCad.Application.Systems.Shared.Access;
using RackCad.Domain.Systems.Mezzanine;

namespace RackCad.Application.Systems.Mezzanine
{
    /// <summary>
    /// I-78 Lote 2: the rules of a mezzanine floor. An error stops the drawing and the list of pieces; a warning is only said. An issue of an
    /// access carries its row (1 for the first access). The pieces check their own norm (<see cref="AccessStandards"/>); nothing here sizes a
    /// profile or checks a load (deferred by the Owner).
    /// </summary>
    public static class MezzanineRules
    {
        /// <summary>Past this span between columns the rules say that nothing is sized: 360" (30 ft).</summary>
        public const double LongSpan = 360.0;

        /// <summary>A gate narrower than this does not let a 48" pallet through.</summary>
        public const double GateMinWidth = 48.0;

        /// <summary>The longest measure a field takes: 20000" (508 m), as the page of the picking tower; past it, it is an error.</summary>
        public const double MaxLength = 20000.0;

        /// <summary>The most pieces of one kind (panels, columns, secondary beams, posts, risers) a floor may have: past it, it is an error,
        /// so a typo never makes AutoCAD draw, count or preview without end (review of I-78 L02).</summary>
        public const int MaxPieces = 5000;

        public static bool IsValid(MezzanineFloor floor) => floor != null && !Check(floor).Any(i => i.IsError);

        public static IReadOnlyList<AccessIssue> Check(MezzanineFloor floor)
        {
            var issues = new List<AccessIssue>();
            if (floor == null)
            {
                issues.Add(AccessIssue.Error("No hay piso que revisar."));
                return issues;
            }

            if (!(floor.Length > 0)) issues.Add(AccessIssue.Error("Largo: escribe una medida mayor que cero."));
            if (!(floor.Width > 0)) issues.Add(AccessIssue.Error("Ancho: escribe una medida mayor que cero."));
            if (!(floor.Elevation > 0)) issues.Add(AccessIssue.Error("Altura del piso: escribe una medida mayor que cero."));
            else if (floor.Elevation < AccessStandards.MinHeadroom)
                issues.Add(AccessIssue.Warning("Altura del piso de " + AccessNumbers.Inches(floor.Elevation) + ": abajo quedan menos de 2.00 m libres "
                                               + "(NOM-001-STPS), y todavía falta restar la estructura."));

            issues.AddRange(DeckPanelDesign.Check(floor.PanelLength, floor.PanelWidth));
            TooLong(issues, floor.Length, "Largo");
            TooLong(issues, floor.Width, "Ancho");
            TooLong(issues, floor.Elevation, "Altura del piso");
            TooLong(issues, floor.PanelLength, "Largo del panel");
            TooLong(issues, floor.PanelWidth, "Ancho del panel");
            var sized = floor.Length > 0 && floor.Width > 0 && floor.Length <= MaxLength && floor.Width <= MaxLength;
            if (sized && floor.PanelLength > 0 && floor.PanelWidth > 0)
                TooMany(issues, Pieces(floor.Length, floor.PanelLength) * Pieces(floor.Width, floor.PanelWidth), "paneles", "usa paneles más grandes");

            if (floor.Support == MezzanineSupport.Structural)
            {
                if (!(floor.ColumnSpanX > 0)) issues.Add(AccessIssue.Error("Claro entre columnas a lo largo: escribe una medida mayor que cero."));
                if (!(floor.ColumnSpanY > 0)) issues.Add(AccessIssue.Error("Claro entre columnas a lo ancho: escribe una medida mayor que cero."));
                if (!(floor.JoistSpacing > 0)) issues.Add(AccessIssue.Error("Separación de vigas secundarias: escribe una medida mayor que cero."));
                TooLong(issues, floor.ColumnSpanX, "Claro entre columnas a lo largo");
                TooLong(issues, floor.ColumnSpanY, "Claro entre columnas a lo ancho");
                TooLong(issues, floor.JoistSpacing, "Separación de vigas secundarias");
                if (floor.ColumnSpanX > LongSpan || floor.ColumnSpanY > LongSpan)
                    issues.Add(AccessIssue.Warning("Claro entre columnas de más de " + AccessNumbers.Inches(LongSpan) + ": RackCad no dimensiona vigas ni "
                                                   + "columnas; revisa el cálculo estructural."));
                if (sized && floor.ColumnSpanX > 0 && floor.ColumnSpanY > 0)
                    TooMany(issues, (Pieces(floor.Length, floor.ColumnSpanX) + 1) * (Pieces(floor.Width, floor.ColumnSpanY) + 1), "columnas", "usa claros más grandes");
                if (sized && floor.JoistSpacing > 0 && floor.ColumnSpanY > 0)
                    TooMany(issues, (Pieces(floor.Length, floor.JoistSpacing) + 1) * Pieces(floor.Width, floor.ColumnSpanY), "vigas secundarias",
                        "sepáralas más");
            }

            if (MezzanineText.Sides.Any(floor.HasGuardrail))
            {
                issues.AddRange(GuardrailLayout.Check(floor.PostSpacing));
                TooLong(issues, floor.PostSpacing, "Separación de postes");
                if (sized && floor.PostSpacing > 0)
                    TooMany(issues, 2 * (Pieces(floor.Length, floor.PostSpacing) + Pieces(floor.Width, floor.PostSpacing)) + 2 * floor.AccessesOrEmpty.Count + 4,
                        "postes de barandal", "sepáralos más");
            }

            var accesses = floor.AccessesOrEmpty;
            if (accesses.Any(a => a?.Type == MezzanineAccessType.Stair))
            {
                issues.AddRange(StairDesign.CheckSteps(floor.StairMaxRiser, floor.StairTread));
                if (floor.Elevation > 0 && floor.Elevation <= MaxLength && floor.StairMaxRiser > 0)
                    TooMany(issues, Pieces(floor.Elevation, floor.StairMaxRiser), "peraltes por escalera", "sube el peralte máximo");
            }

            for (var i = 0; i < accesses.Count; i++)
            {
                var access = accesses[i];
                var row = i + 1;
                if (access == null) continue;
                var name = MezzanineText.Access(access.Type) + " " + row;
                var side = floor.SideLength(access.Side);

                if (!(access.Width > 0)) issues.Add(AccessIssue.Error(name + ": el ancho debe ser mayor que cero.", row));
                if (!(access.Offset >= 0)) issues.Add(AccessIssue.Error(name + ": la posición no puede ser negativa.", row));
                else if (access.Width > 0 && floor.Length > 0 && floor.Width > 0 && access.Offset + access.Width > side + AccessStandards.Tolerance)
                    issues.Add(AccessIssue.Error(name + ": no cabe en el lado " + MezzanineText.Side(access.Side) + ", que mide " + AccessNumbers.Inches(side)
                                                 + " (" + AccessNumbers.Inches(access.Offset) + " + " + AccessNumbers.Inches(access.Width) + ").", row));

                for (var j = 0; j < i; j++)
                {
                    var other = accesses[j];
                    if (other == null || other.Side != access.Side) continue;
                    if (access.Offset < other.Offset + other.Width - AccessStandards.Tolerance && other.Offset < access.Offset + access.Width - AccessStandards.Tolerance)
                    {
                        issues.Add(AccessIssue.Error(name + ": se encima con " + MezzanineText.Access(other.Type) + " " + (j + 1) + " en el lado "
                                                     + MezzanineText.Side(access.Side) + ".", row));
                        break;
                    }
                }

                switch (access.Type)
                {
                    case MezzanineAccessType.Stair when access.Width > 0:
                        issues.AddRange(StairDesign.CheckWidth(access.Width, row, name));
                        if (floor.Elevation > 0)
                            issues.AddRange(StairDesign.CheckAngle(new StairSpec(floor.Elevation, access.Width, floor.StairMaxRiser, floor.StairTread), row, name));
                        break;
                    case MezzanineAccessType.Ladder when access.Width > 0:
                        issues.AddRange(FixedLadderDesign.Check(floor.Elevation, access.Width, row));
                        if (floor.HasGuardrail(access.Side))
                            issues.Add(AccessIssue.Warning(name + ": su hueco en el barandal necesita una puerta de cierre automático o un paso "
                                                           + "desfasado, para no caminar directo al vacío (OSHA 1910.29(b)(13)).", row));
                        break;
                    case MezzanineAccessType.PalletGate:
                        if (access.Width > 0 && access.Width < GateMinWidth)
                            issues.Add(AccessIssue.Warning(name + " de " + AccessNumbers.Inches(access.Width) + ": no pasa una tarima de "
                                                           + AccessNumbers.Inches(GateMinWidth) + ".", row));
                        if (!floor.HasGuardrail(access.Side))
                            issues.Add(AccessIssue.Warning(name + ": el lado " + MezzanineText.Side(access.Side) + " no lleva barandal.", row));
                        break;
                    case MezzanineAccessType.Opening:
                        issues.Add(AccessIssue.Warning(name + ": queda abierto, sin barandal ni puerta; confirma que da a otro piso, a un elevador o a un muro.", row));
                        break;
                }
            }

            // What needs the whole floor: only when nothing above stops it, so its loops stay short.
            if (!issues.Any(x => x.IsError))
            {
                CheckGatesAtCorners(floor, issues);
                if (floor.Support == MezzanineSupport.Structural) CheckColumnsInOpenings(floor, issues);
            }

            if (!accesses.Any(a => a?.Type == MezzanineAccessType.Stair || a?.Type == MezzanineAccessType.Ladder))
                issues.Add(AccessIssue.Warning("El piso no tiene escalera ni escala marina: agrega una para poder subir."));

            foreach (var side in MezzanineText.Sides.Where(s => !floor.HasGuardrail(s)))
                issues.Add(AccessIssue.Warning("El lado " + MezzanineText.Side(side) + " no lleva barandal: confirma que da a un muro o a otra estructura."));

            return issues;
        }

        /// <summary>
        /// The room a pallet gate takes inside the floor: its opening along its edge and <see cref="AccessBlocks.PalletGateDepth"/> into the
        /// floor (min X, min Y, max X, max Y).
        /// </summary>
        public static (double X0, double Y0, double X1, double Y1) GateRoom(MezzanineFloor floor, MezzanineAccess gate)
        {
            var depth = Math.Min(AccessBlocks.PalletGateDepth, gate.Side == MezzanineSide.Front || gate.Side == MezzanineSide.Back ? floor.Width : floor.Length);
            return gate.Side switch
            {
                MezzanineSide.Front => (gate.Offset, 0, gate.Offset + gate.Width, depth),
                MezzanineSide.Back => (gate.Offset, floor.Width - depth, gate.Offset + gate.Width, floor.Width),
                MezzanineSide.Left => (0, gate.Offset, depth, gate.Offset + gate.Width),
                _ => (floor.Length - depth, gate.Offset, floor.Length, gate.Offset + gate.Width),
            };
        }

        // Two pallet gates of different sides that take the same room inside the floor (at a corner, or across a narrow floor).
        private static void CheckGatesAtCorners(MezzanineFloor floor, List<AccessIssue> issues)
        {
            var accesses = floor.AccessesOrEmpty;
            for (var i = 0; i < accesses.Count; i++)
            {
                var gate = accesses[i];
                if (gate?.Type != MezzanineAccessType.PalletGate) continue;
                var a = GateRoom(floor, gate);
                for (var j = 0; j < i; j++)
                {
                    var other = accesses[j];
                    if (other?.Type != MezzanineAccessType.PalletGate || other.Side == gate.Side) continue;
                    var b = GateRoom(floor, other);
                    var t = AccessStandards.Tolerance;
                    if (a.X0 < b.X1 - t && b.X0 < a.X1 - t && a.Y0 < b.Y1 - t && b.Y0 < a.Y1 - t)
                    {
                        issues.Add(AccessIssue.Error(MezzanineText.Access(gate.Type) + " " + (i + 1) + ": se encima con Puerta de tarima " + (j + 1)
                                                     + " dentro del piso; aléjalas de la esquina.", i + 1));
                        break;
                    }
                }
            }
        }

        // A column of the edge that stands inside the opening of an access: the access would be drawn through it.
        private static void CheckColumnsInOpenings(MezzanineFloor floor, List<AccessIssue> issues)
        {
            var xs = MezzanineLayoutBuilder.ColumnLines(floor.Length, floor.ColumnSpanX);
            var ys = MezzanineLayoutBuilder.ColumnLines(floor.Width, floor.ColumnSpanY);
            var accesses = floor.AccessesOrEmpty;
            for (var i = 0; i < accesses.Count; i++)
            {
                var access = accesses[i];
                if (access == null) continue;
                var lines = access.Side == MezzanineSide.Front || access.Side == MezzanineSide.Back ? xs : ys;
                var inside = lines.FirstOrDefault(c => c > access.Offset + AccessStandards.Tolerance && c < access.Offset + access.Width - AccessStandards.Tolerance, double.NaN);
                if (double.IsNaN(inside)) continue;
                issues.Add(AccessIssue.Warning(MezzanineText.Access(access.Type) + " " + (i + 1) + ": la columna a " + AccessNumbers.Inches(inside) + " "
                                               + MezzanineText.OffsetFrom(access.Side) + " queda dentro de su claro; mueve el acceso o cambia el claro.", i + 1));
            }
        }

        private static void TooLong(List<AccessIssue> issues, double value, string what)
        {
            if (value > MaxLength)
                issues.Add(AccessIssue.Error(what + " de " + AccessNumbers.Inches(value) + ": RackCad no acepta más de " + AccessNumbers.Inches(MaxLength)
                                             + " (" + AccessNumbers.Metres(MaxLength) + ")."));
        }

        private static void TooMany(List<AccessIssue> issues, double count, string what, string hint)
        {
            if (count > MaxPieces)
                issues.Add(AccessIssue.Error("Saldrían más de " + AccessNumbers.Count(MaxPieces) + " " + what + ": " + hint + "."));
        }

        // How many pieces of that size cover that length (a double, so a huge count never overflows).
        private static double Pieces(double total, double size) => Math.Max(1, Math.Ceiling(total / size - 1e-9));
    }
}
