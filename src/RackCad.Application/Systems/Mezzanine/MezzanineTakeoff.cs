using System.Collections.Generic;
using System.Linq;
using RackCad.Application.Systems.Shared.Access;
using RackCad.Domain.Systems.Mezzanine;

namespace RackCad.Application.Systems.Mezzanine
{
    /// <summary>I-78 Lote 2: one line of the list of pieces of a floor: its group, what it is, how many (with its unit) and a note.</summary>
    public sealed record MezzanineTakeoffLine(string Group, string Item, string Quantity, string Note = "")
    {
        /// <summary>The line as the page says it: «Barandal · Postes: 24 (a no más de 72")».</summary>
        public string Text => Group + " · " + Item + ": " + Quantity + (string.IsNullOrEmpty(Note) ? string.Empty : " (" + Note + ")");
    }

    /// <summary>
    /// I-78 Lote 2: the list of pieces of a floor, by group (piso, estructura, barandal and each access), from its layout: what a quote counts
    /// by piece. It is not the calculated BOM of a rack yet (the floor is not saved in this lot); the page shows it and the drawing does not
    /// carry it.
    /// </summary>
    public static class MezzanineTakeoff
    {
        public const string FloorGroup = "Piso";
        public const string StructureGroup = "Estructura";
        public const string GuardrailGroup = "Barandal";
        public const string StairGroup = "Escalera";
        public const string GateGroup = "Puerta de tarima";
        public const string LadderGroup = "Escala marina";
        public const string OpeningGroup = "Hueco";

        public static IReadOnlyList<MezzanineTakeoffLine> Of(MezzanineLayout layout)
        {
            var lines = new List<MezzanineTakeoffLine>();
            if (layout == null) return lines;
            var floor = layout.Floor;
            var deck = layout.Deck;

            lines.Add(new MezzanineTakeoffLine(FloorGroup, "Área", AccessNumbers.SquareMetres(deck.Area) + " (" + AccessNumbers.SquareFeet(deck.Area) + ")",
                AccessNumbers.Inches(floor.Length) + " x " + AccessNumbers.Inches(floor.Width) + ", a " + AccessNumbers.Inches(floor.Elevation) + " del piso"));
            lines.Add(new MezzanineTakeoffLine(FloorGroup, "Paneles de " + MezzanineText.Deck(floor.Deck).ToLowerInvariant() + " de "
                                                           + AccessNumbers.Inches(floor.PanelLength) + " x " + AccessNumbers.Inches(floor.PanelWidth),
                AccessNumbers.Count(deck.Panels), deck.CutPanels == 0 ? "todos enteros" : AccessNumbers.Count(deck.WholePanels) + " enteros y "
                                                                                          + AccessNumbers.Count(deck.CutPanels) + " cortados"));

            var structure = layout.Structure;
            if (structure == null)
            {
                lines.Add(new MezzanineTakeoffLine(StructureGroup, "Apoyo", "sobre racks",
                    "los largueros de piso salen de los racks de abajo, con el larguero de un solo lado en las orillas"));
            }
            else
            {
                lines.Add(new MezzanineTakeoffLine(StructureGroup, "Columnas", AccessNumbers.Count(structure.Columns),
                    AccessNumbers.Inches(floor.Elevation) + " al nivel del piso; perfil sin dimensionar"));
                lines.Add(new MezzanineTakeoffLine(StructureGroup, "Placas base", AccessNumbers.Count(structure.Columns), "una por columna"));
                lines.Add(new MezzanineTakeoffLine(StructureGroup, "Anclas", AccessNumbers.Count(4L * structure.Columns), "4 por placa, provisional"));
                lines.Add(new MezzanineTakeoffLine(StructureGroup, "Vigas principales (a lo largo)", AccessNumbers.Count(structure.MainBeams),
                    "de " + AccessNumbers.Inches(structure.MainBeamLength) + "; perfil sin dimensionar"));
                lines.Add(new MezzanineTakeoffLine(StructureGroup, "Vigas secundarias (a lo ancho)", AccessNumbers.Count(structure.Joists),
                    "de " + AccessNumbers.Inches(structure.JoistLength) + ", a cada " + AccessNumbers.Inches(structure.JoistSpacing) + "; perfil sin dimensionar"));
            }

            if (layout.Guardrails.Count > 0)
            {
                var length = layout.GuardrailLength;
                lines.Add(new MezzanineTakeoffLine(GuardrailGroup, "Largo", AccessNumbers.Inches(length) + " (" + AccessNumbers.Metres(length) + ")",
                    string.Join(", ", layout.Guardrails.Select(g => MezzanineText.Side(g.Side).ToLowerInvariant()))));
                lines.Add(new MezzanineTakeoffLine(GuardrailGroup, "Postes", AccessNumbers.Count(layout.Posts.Count),
                    "a no más de " + AccessNumbers.Inches(floor.PostSpacing)));
                lines.Add(new MezzanineTakeoffLine(GuardrailGroup, "Tramos", AccessNumbers.Count(layout.GuardrailSpans), "entre dos postes"));
                lines.Add(new MezzanineTakeoffLine(GuardrailGroup, "Pasamanos, intermedio y rodapié", AccessNumbers.Inches(length) + " de cada uno",
                    "a " + AccessNumbers.Inches(AccessStandards.GuardrailHeight) + ", " + AccessNumbers.Inches(AccessStandards.MidrailHeight)
                    + " y rodapié de " + AccessNumbers.Inches(AccessStandards.ToeboardHeight)));
            }

            foreach (var placed in layout.Of(MezzanineAccessType.Stair).Where(p => p.Stair != null))
            {
                var stair = placed.Stair;
                var group = StairGroup + " " + placed.Row;
                lines.Add(new MezzanineTakeoffLine(group, "Peraltes", AccessNumbers.Count(stair.Risers) + " de " + AccessNumbers.Inches(stair.Riser),
                    Where(placed) + ", " + AccessNumbers.Inches(placed.Access.Width) + " de ancho, " + AccessNumbers.Plain(stair.AngleDegrees) + "°"));
                lines.Add(new MezzanineTakeoffLine(group, "Huellas", AccessNumbers.Count(stair.Treads), "de " + AccessNumbers.Inches(floor.StairTread)));
                lines.Add(new MezzanineTakeoffLine(group, "Tramos", AccessNumbers.Count(stair.Flights.Count),
                    stair.Landings == 0 ? "sin descanso" : AccessNumbers.Count(stair.Landings) + " descanso(s) de " + AccessNumbers.Inches(stair.LandingDepth)));
                lines.Add(new MezzanineTakeoffLine(group, "Zancas", AccessNumbers.Count(stair.Stringers),
                    string.Join(", ", stair.Flights.Select(f => AccessNumbers.Inches(f.StringerLength)))));
                lines.Add(new MezzanineTakeoffLine(group, "Pasamanos", AccessNumbers.Inches(stair.HandrailLength), "los dos lados, a " + AccessNumbers.Inches(AccessStandards.StairHandrailHeight)));
                lines.Add(new MezzanineTakeoffLine(group, "Largo en planta", AccessNumbers.Inches(stair.TotalRun), "por fuera de la orilla"));
            }

            var gates = layout.Of(MezzanineAccessType.PalletGate).ToList();
            if (gates.Count > 0)
                lines.Add(new MezzanineTakeoffLine(GateGroup, "Puertas de doble barrera", AccessNumbers.Count(gates.Count),
                    string.Join(", ", gates.Select(g => AccessNumbers.Inches(g.Access.Width) + " en " + Where(g)))));

            foreach (var placed in layout.Of(MezzanineAccessType.Ladder).Where(p => p.Ladder != null))
            {
                var ladder = placed.Ladder;
                var group = LadderGroup + " " + placed.Row;
                lines.Add(new MezzanineTakeoffLine(group, "Peldaños", AccessNumbers.Count(ladder.Rungs), "a " + AccessNumbers.Inches(ladder.RungSpacing) + ", " + Where(placed)));
                lines.Add(new MezzanineTakeoffLine(group, "Largueros", AccessNumbers.Count(ladder.SideRails), "de " + AccessNumbers.Inches(ladder.RailLength)));
                lines.Add(new MezzanineTakeoffLine(group, "Jaula", ladder.HasCage ? AccessNumbers.Count(ladder.Hoops) + " aros" : "no lleva",
                    ladder.HasCage ? "de " + AccessNumbers.Inches(ladder.CageHeight) + " de alto" : "sube menos de 2.00 m"));
            }

            var openings = layout.Of(MezzanineAccessType.Opening).ToList();
            if (openings.Count > 0)
                lines.Add(new MezzanineTakeoffLine(OpeningGroup, "Huecos sin barandal", AccessNumbers.Count(openings.Count),
                    string.Join(", ", openings.Select(o => AccessNumbers.Inches(o.Access.Width) + " en " + Where(o)))));

            return lines;
        }

        // «Frente, a 120" desde la izquierda».
        private static string Where(MezzaninePlacedAccess placed) =>
            MezzanineText.Side(placed.Access.Side).ToLowerInvariant() + " a " + AccessNumbers.Inches(placed.Access.Offset) + " " + MezzanineText.OffsetFrom(placed.Access.Side);
    }
}
