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

            if (floor.Support == MezzanineSupport.Structural)
            {
                if (!(floor.ColumnSpanX > 0)) issues.Add(AccessIssue.Error("Claro entre columnas a lo largo: escribe una medida mayor que cero."));
                if (!(floor.ColumnSpanY > 0)) issues.Add(AccessIssue.Error("Claro entre columnas a lo ancho: escribe una medida mayor que cero."));
                if (!(floor.JoistSpacing > 0)) issues.Add(AccessIssue.Error("Separación de vigas secundarias: escribe una medida mayor que cero."));
                if (floor.ColumnSpanX > LongSpan || floor.ColumnSpanY > LongSpan)
                    issues.Add(AccessIssue.Warning("Claro entre columnas de más de " + AccessNumbers.Inches(LongSpan) + ": RackCad no dimensiona vigas ni "
                                                   + "columnas; revisa el cálculo estructural."));
            }

            if (MezzanineText.Sides.Any(floor.HasGuardrail)) issues.AddRange(GuardrailLayout.Check(floor.PostSpacing));

            var accesses = floor.AccessesOrEmpty;
            if (accesses.Any(a => a?.Type == MezzanineAccessType.Stair)) issues.AddRange(StairDesign.CheckSteps(floor.StairMaxRiser, floor.StairTread));

            for (var i = 0; i < accesses.Count; i++)
            {
                var access = accesses[i];
                var row = i + 1;
                if (access == null) continue;
                var name = MezzanineText.Access(access.Type) + " " + row;
                var side = floor.SideLength(access.Side);

                if (!(access.Width > 0)) issues.Add(AccessIssue.Error(name + ": el ancho debe ser mayor que cero.", row));
                if (access.Offset < 0) issues.Add(AccessIssue.Error(name + ": la posición no puede ser negativa.", row));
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

            if (!accesses.Any(a => a?.Type == MezzanineAccessType.Stair || a?.Type == MezzanineAccessType.Ladder))
                issues.Add(AccessIssue.Warning("El piso no tiene escalera ni escala marina: agrega una para poder subir."));

            foreach (var side in MezzanineText.Sides.Where(s => !floor.HasGuardrail(s)))
                issues.Add(AccessIssue.Warning("El lado " + MezzanineText.Side(side) + " no lleva barandal: confirma que da a un muro o a otra estructura."));

            return issues;
        }
    }
}
