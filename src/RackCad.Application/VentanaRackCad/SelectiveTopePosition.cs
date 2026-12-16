using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using RackCad.Application.Systems.Selective;
using RackCad.Domain.Systems.Selective;

namespace RackCad.Application.VentanaRackCad
{
    /// <summary>
    /// I-73 — «Dónde va el tope» and «Contra qué fondo» of the tope of a Selectivo, with any number of fondos (decisiones §4, §5 and §7
    /// of I-73; Proposal §3.1, §3.4 and §3.5, with A-2). The ONE place that reads the stored tope as those two choices, writes them back
    /// and puts them in words, so the field, its help and the summary say the same thing. Left and right are as RackCad draws the lateral
    /// and the planta: fondo 1 on the left. What is drawn stays with <see cref="SelectiveSafetyPlacement.TopeSpots"/>; this class only
    /// translates. A-2: there is no «Uno compartido»; a tope stored shared in a gap draws one piece at the back post of fondo k, so it is
    /// shown — and kept, while chosen — as «Fondo k (el de la izquierda)». Pure — no WPF, no AutoCAD.
    /// </summary>
    public static class SelectiveTopePosition
    {
        /// <summary>«Cara izquierda».</summary>
        public const string LeftFace = "L";

        /// <summary>«Cara derecha».</summary>
        public const string RightFace = "R";

        /// <summary>«Las dos caras» (one fondo only).</summary>
        public const string BothFaces = "LR";

        /// <summary>«Ninguno (no se dibuja)»: shown only when the rack read has it (SG-07).</summary>
        public const string Nothing = "N";

        /// <summary>«Entre fondo n−1 y fondo n y cara derecha»: «Fondo n» + «Ambos» stored before I-73; shown only when read.</summary>
        public const string LegacyGapAndRight = "gR";

        public const string AgainstLeft = "left";
        public const string AgainstRight = "right";
        public const string AgainstBoth = "both";

        /// <summary>«Entre fondo k y fondo k+1» (k is 1-based).</summary>
        public static string Gap(int k) => "g" + N(k);

        /// <summary>What the panel shows: the choice of «Dónde va el tope», the gap k when it is «Entre fondo k y fondo k+1» (0
        /// otherwise) and, then, the choice of «Contra qué fondo» (null otherwise).</summary>
        public readonly struct Reading
        {
            public Reading(string where, int gap, string against)
            {
                Where = where;
                Gap = gap;
                Against = against;
            }

            public string Where { get; }

            public int Gap { get; }

            public string Against { get; }

            /// <summary>«Entre fondo k y fondo k+1»: the only choice with «Contra qué fondo».</summary>
            public bool IsGap => Gap > 0;

            /// <summary>A face (or both): «Contra qué fondo» does not apply.</summary>
            public bool IsFace => Where == LeftFace || Where == RightFace || Where == BothFaces;
        }

        /// <summary>Proposal §3.4: the stored tope read as the two choices; it draws what <see cref="SelectiveSafetyPlacement.TopeSpots"/>
        /// draws for the same selection (INV-08).</summary>
        public static Reading Read(SelectiveSafetySelection selection, int fondos)
        {
            if (selection == null) throw new ArgumentNullException(nameof(selection));
            var n = Math.Max(1, fondos);
            if (selection.Side == SafetySide.None) return new Reading(Nothing, 0, null);

            var face = selection.Tope.Face;
            if (face == SelectiveTopeFace.Left) return new Reading(LeftFace, 0, null);
            if (face == SelectiveTopeFace.Right) return new Reading(RightFace, 0, null);
            if (face == SelectiveTopeFace.Both && n == 1) return new Reading(BothFaces, 0, null);

            if (n == 1)
            {
                return new Reading(selection.Side == SafetySide.Left ? LeftFace : selection.Side == SafetySide.Right ? RightFace : BothFaces, 0, null);
            }

            var c = selection.TopeFondo >= 0 && selection.TopeFondo < n ? selection.TopeFondo : SelectiveSafetyPlacement.CentralFondo(n);
            if (c < n - 1) return new Reading(Gap(c + 1), c + 1, AgainstOf(selection));

            // The last fondo chosen before I-73: its own frame (I-46, rule 4).
            if (selection.Side == SafetySide.Left) return new Reading(Gap(n - 1), n - 1, AgainstRight);
            if (selection.Side == SafetySide.Right) return new Reading(RightFace, 0, null);
            return new Reading(LegacyGapAndRight, 0, null);
        }

        /// <summary>The options of «Dónde va el tope», left to right; «Ninguno» and the combination of before only when read.</summary>
        public static IReadOnlyList<KeyValuePair<string, string>> WhereOptions(int fondos, Reading current)
        {
            var n = Math.Max(1, fondos);
            var options = new List<KeyValuePair<string, string>> { Option(LeftFace, "Cara izquierda") };
            for (var k = 1; k < n; k++) options.Add(Option(Gap(k), "Entre fondo " + N(k) + " y fondo " + N(k + 1)));
            options.Add(Option(RightFace, "Cara derecha"));
            if (n == 1) options.Add(Option(BothFaces, "Las dos caras"));
            if (current.Where == LegacyGapAndRight) options.Add(Option(LegacyGapAndRight, "Entre fondo " + N(n - 1) + " y fondo " + N(n) + " y cara derecha"));
            if (current.Where == Nothing) options.Add(Option(Nothing, "Ninguno (no se dibuja)"));
            return options;
        }

        /// <summary>The options of «Contra qué fondo» in the gap k: the three of A-2 (§3.1), without «Uno compartido».</summary>
        public static IReadOnlyList<KeyValuePair<string, string>> AgainstOptions(int gap) => new[]
        {
            Option(AgainstLeft, "Fondo " + N(gap) + " (el de la izquierda)"),
            Option(AgainstRight, "Fondo " + N(gap + 1) + " (el de la derecha)"),
            Option(AgainstBoth, "Los dos")
        };

        /// <summary>The help of «Dónde va el tope».</summary>
        public static string WhereHint(int fondos)
        {
            var n = Math.Max(1, fondos);
            var c = SelectiveSafetyPlacement.CentralFondo(n);
            return "De izquierda a derecha, como en la lateral y la planta."
                   + (n == 1 ? " Con 1 fondo solo hay las dos caras." : " Por omisión, el hueco del centro: entre fondo " + N(c + 1) + " y fondo " + N(c + 2) + ".");
        }

        /// <summary>The help of «Contra qué fondo»: one and the same for every option since A-2 (§3.1).</summary>
        public static string AgainstHint(Reading reading) => "Entre dos fondos hay dos postes: elige a cuál se pega el tope.";

        /// <summary>The note of a face: «Contra qué fondo» is not offered there.</summary>
        public const string FaceNote = "«Contra qué fondo» no aparece: en una cara hay un solo poste.";

        /// <summary>Where the tope goes, in the words of the summary (the card and the inspector).</summary>
        public static string Words(Reading reading, int fondos)
        {
            var n = Math.Max(1, fondos);
            switch (reading.Where)
            {
                case LeftFace: return "en la cara izquierda";
                case RightFace: return "en la cara derecha";
                case BothFaces: return "en las dos caras";
                case Nothing: return "no se dibuja";
                case LegacyGapAndRight: return "entre fondo " + N(n - 1) + " y fondo " + N(n) + ", contra el fondo " + N(n) + ", y en la cara derecha";
            }

            var k = reading.Gap;
            var against = reading.Against == AgainstLeft ? "contra el fondo " + N(k)
                : reading.Against == AgainstRight ? "contra el fondo " + N(k + 1)
                : "contra los dos";
            return "entre fondo " + N(k) + " y fondo " + N(k + 1) + ", " + against;
        }

        /// <summary>
        /// Proposal §3.5: writes «Dónde va el tope» into <paramref name="selection"/>; null, or why it refuses (nothing is written). A face
        /// keeps beside it, in <c>Side</c> and <c>TopeFondo</c>, the nearest position the model of before draws (Proposal §4).
        /// </summary>
        public static string WriteWhere(SelectiveSafetySelection selection, int fondos, string where)
        {
            if (selection == null) throw new ArgumentNullException(nameof(selection));
            var n = Math.Max(1, fondos);
            var current = Read(selection, n);
            switch (where)
            {
                case LeftFace:
                    // The post the model of before draws for the first fondo with «Izquierda», with any number of fondos (Proposal §4).
                    selection.Tope.Face = SelectiveTopeFace.Left;
                    selection.Side = SafetySide.Left;
                    selection.TopeFondo = 0;
                    selection.TopeShared = false;
                    return null;
                case RightFace:
                    selection.Tope.Face = SelectiveTopeFace.Right;
                    selection.Side = SafetySide.Right;
                    selection.TopeFondo = n - 1;
                    selection.TopeShared = false;
                    return null;
                case BothFaces:
                    // «Compartido» is not touched: with more fondos the rack draws what it drew before I-73 (decisiones §7).
                    if (n != 1) return "«Las dos caras» solo existe con 1 fondo.";
                    selection.Tope.Face = SelectiveTopeFace.Both;
                    selection.Side = SafetySide.Both;
                    selection.TopeFondo = -1;
                    return null;
                case Nothing:
                case LegacyGapAndRight:
                    return string.Equals(current.Where, where, StringComparison.Ordinal) ? null : "Esa opción solo se muestra al leer un rack que la tiene.";
            }

            var k = GapOf(where);
            if (k < 1 || k > n - 1) return "«Dónde va el tope» no tiene esa opción con " + N(n) + (n == 1 ? " fondo." : " fondos.");
            Apply(selection, n, k, current.IsGap ? current.Against : AgainstOf(selection));
            return null;
        }

        /// <summary>
        /// Puts the place a variable gives, or the one the rack had before it (I-74 Lote 18), also the two that are only read; one the rack
        /// cannot have with its fondos of now leaves the tope as it is.
        /// <para>
        /// «Contra qué fondo» stays: a variable takes the tope to a face and back to a gap, and nobody changed the side meanwhile, so a face
        /// keeps it in <c>Side</c>, where a face draws nothing by it (revisión independiente del Lote 18, hallazgos 1 y 2). The two that are
        /// only read have no place for a side of their own: they are not put back over a tope that would lose it.
        /// </para>
        /// </summary>
        internal static void Restore(SelectiveSafetySelection selection, int fondos, string where)
        {
            var n = Math.Max(1, fondos);
            var read = Read(selection, n);
            if (where == Nothing)
            {
                if (read.IsGap && read.Against != (selection.TopeShared ? AgainstLeft : AgainstBoth)) return;
                selection.Side = SafetySide.None;
            }
            else if (where == LegacyGapAndRight)
            {
                if (n == 1 || (read.IsGap && read.Against != AgainstBoth)) return;
                selection.Tope.Face = SelectiveTopeFace.None;
                selection.TopeFondo = Index(n - 1, n);
                selection.TopeShared = false;
                selection.Side = SafetySide.Both;
            }
            else if (selection.Side != SafetySide.None && (where == LeftFace || where == RightFace || (where == BothFaces && n == 1)))
            {
                PutFace(selection, n, where);
            }
            else
            {
                WriteWhere(selection, n, where);
            }
        }

        /// <summary>
        /// «Contra qué fondo» of a tope whose place a variable governs (I-74 Lote 18): in a gap it is written as by hand, and behind a face it
        /// is kept for the gap its variable may give. Where the tope goes does not change; one that draws nothing keeps none.
        /// </summary>
        internal static void KeepAgainst(SelectiveSafetySelection selection, int fondos, string against)
        {
            var n = Math.Max(1, fondos);
            var read = Read(selection, n);
            if (read.IsGap)
            {
                WriteAgainst(selection, n, against);
            }
            else if (read.IsFace)
            {
                PutFace(selection, n, read.Where); // the face is said by itself and no longer by the side
                selection.TopeShared = false;
                selection.Side = SideOf(against);
            }
        }

        private static void PutFace(SelectiveSafetySelection selection, int n, string where)
        {
            selection.Tope.Face = where == LeftFace ? SelectiveTopeFace.Left : where == RightFace ? SelectiveTopeFace.Right : SelectiveTopeFace.Both;
            selection.TopeFondo = where == LeftFace ? 0 : where == RightFace ? n - 1 : -1;
        }

        /// <summary>Proposal §3.5: writes «Contra qué fondo» in the gap the panel shows; null, or why it refuses.</summary>
        public static string WriteAgainst(SelectiveSafetySelection selection, int fondos, string against)
        {
            if (selection == null) throw new ArgumentNullException(nameof(selection));
            var n = Math.Max(1, fondos);
            var current = Read(selection, n);
            if (!current.IsGap) return "«Contra qué fondo» solo se elige entre dos fondos.";
            if (against != AgainstLeft && against != AgainstRight && against != AgainstBoth)
            {
                return "«Contra qué fondo» no tiene esa opción.";
            }

            Apply(selection, n, current.Gap, against);
            return null;
        }

        /// <summary>
        /// Proposal §3.6: «Número de fondos» of the window changes from <paramref name="before"/> to <paramref name="after"/>. A tope read as
        /// «Cara izquierda» or «Cara derecha» with the number of before — with the face stored or not — is written again as that face with
        /// the new number; anything else is left as stored (the rule of before draws it with the new number).
        /// </summary>
        public static void KeepFace(SelectiveSafetySelection selection, int before, int after)
        {
            if (selection == null) throw new ArgumentNullException(nameof(selection));
            var where = Read(selection, before).Where;
            if (where != LeftFace && where != RightFace) return;
            // I-74 Lote 18: a face stored as one may keep behind it the side of a gap (Restore); it is the face that is written again.
            if (selection.Tope.Face == SelectiveTopeFace.Left || selection.Tope.Face == SelectiveTopeFace.Right)
            {
                PutFace(selection, Math.Max(1, after), where);
                if (selection.TopeShared) selection.Side = SideOf(AgainstOf(selection));
                selection.TopeShared = false;
            }
            else
            {
                WriteWhere(selection, after, where);
            }
        }

        /// <summary>How many topes one cell with larguero carries (a «medio frente», per loaded tramo): the positions of the choice.</summary>
        public static int PerCell(SelectiveSafetySelection selection, int fondos)
            => selection == null ? 0 : SelectiveSafetyPlacement.TopeSpots(selection, Math.Max(1, fondos)).Count();

        /// <summary>The line of the prototype with its caveat; empty when the choice draws nothing.</summary>
        public static string PerCellLine(SelectiveSafetySelection selection, int fondos)
        {
            var count = PerCell(selection, fondos);
            return count <= 0 ? string.Empty : N(count) + (count == 1 ? " tope" : " topes") + " por celda con larguero; en un medio frente, por tramo cargado.";
        }

        // The gap k with the «Contra qué fondo» given; the central gap is stored «automatic», as before I-73.
        private static void Apply(SelectiveSafetySelection selection, int n, int k, string against)
        {
            selection.Tope.Face = SelectiveTopeFace.None;
            selection.TopeFondo = Index(k - 1, n);
            if (against == AgainstLeft && selection.TopeShared)
            {
                // A-2 (§3.5): a shared tope is «Fondo k (el de la izquierda)» and stays shared while that is chosen, so the default tope
                // and the racks of before are not rewritten; the side only leaves «Ninguno», as «Uno compartido» did.
                if (selection.Side == SafetySide.None) selection.Side = SafetySide.Both;
                return;
            }

            selection.TopeShared = false;
            selection.Side = SideOf(against);
        }

        private static SafetySide SideOf(string against)
            => against == AgainstLeft ? SafetySide.Left : against == AgainstRight ? SafetySide.Right : SafetySide.Both;

        // «Contra qué fondo» of the stored selection: a shared one draws one piece at the back post of fondo k, as «Fondo k (el de la
        // izquierda)» (A-2, §3.4); else by the side (Left → left, Right → right, Both or None → «Los dos»).
        private static string AgainstOf(SelectiveSafetySelection selection)
            => selection.TopeShared || selection.Side == SafetySide.Left ? AgainstLeft
                : selection.Side == SafetySide.Right ? AgainstRight
                : AgainstBoth;

        // The stored fondo of the fondo c: the central one is «automatic» (−1), as the default.
        private static int Index(int c, int n) => c == SelectiveSafetyPlacement.CentralFondo(n) ? -1 : c;

        private static int GapOf(string where)
            => where != null && where.Length > 1 && where[0] == 'g' && int.TryParse(where.Substring(1), NumberStyles.None, CultureInfo.InvariantCulture, out var k) ? k : 0;

        private static KeyValuePair<string, string> Option(string value, string label) => new KeyValuePair<string, string>(value, label);

        private static string N(int value) => value.ToString(CultureInfo.InvariantCulture);
    }
}
