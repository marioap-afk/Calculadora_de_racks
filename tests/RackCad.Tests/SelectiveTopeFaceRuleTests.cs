using System.Collections.Generic;
using System.Linq;
using RackCad.Application.Systems.Selective;
using RackCad.Application.VentanaRackCad;
using RackCad.Domain.Systems.Selective;
using Xunit;
using P = RackCad.Application.VentanaRackCad.SelectiveTopePosition;

namespace RackCad.Tests
{
    /// <summary>
    /// I-73 — the rule of the tope with any number of fondos, without drawing (Proposal V4 §3.2 to §3.6, §3.8 and §4, with A-2; INV-01,
    /// INV-02, INV-08, INV-09, INV-10, INV-12, INV-13, INV-15 and INV-17). A spot is (fondo, at its front post, mirrored). The expected spots of each choice are written here
    /// from the table of the Proposal (§3.2), written here by hand, independently of <see cref="SelectiveSafetyPlacement.TopeSpots"/>, and the rule of before
    /// I-73 is copied here as the oracle of what is stored without a face.
    /// </summary>
    public class SelectiveTopeFaceRuleTests
    {
        private static readonly int[] Ns = { 1, 2, 3, 4, 5 };

        private static readonly SafetySide[] Sides = { SafetySide.None, SafetySide.Left, SafetySide.Right, SafetySide.Both };

        private static readonly SelectiveTopeFace[] Faces = { SelectiveTopeFace.None, SelectiveTopeFace.Left, SelectiveTopeFace.Right, SelectiveTopeFace.Both };

        private static (int Fondo, bool AtFront, bool Mirror)[] Spots(SelectiveSafetySelection selection, int n)
            => SelectiveSafetyPlacement.TopeSpots(selection, n).Select(s => (s.Fondo, s.AtFront, s.Mirror)).ToArray();

        private static SelectiveSafetySelection Stored(SelectiveTopeFace face, bool shared, int fondo, SafetySide side)
        {
            var selection = new SelectiveSafetySelection { ElementId = "TOPE", Quantity = 1, Side = side, TopeShared = shared, TopeFondo = fondo };
            selection.Tope.Face = face;
            return selection;
        }

        // Every stored state: −1 (automatic), each fondo, and one out of range.
        private static IEnumerable<(int N, SelectiveSafetySelection Selection)> AllStored()
        {
            foreach (var n in Ns)
                foreach (var face in Faces)
                    foreach (var shared in new[] { true, false })
                        for (var fondo = -1; fondo <= n; fondo++)
                            foreach (var side in Sides)
                                yield return (n, Stored(face, shared, fondo, side));
        }

        // ---- The rule of before I-73, copied (SelectiveSafetyPlacement.TopeSpots at a0e12832) ----
        private static (int, bool, bool)[] Before(SelectiveSafetySelection selection, int n)
        {
            if (selection.Side == SafetySide.None) return new (int, bool, bool)[0];
            var c = selection.TopeFondo >= 0 && selection.TopeFondo < n ? selection.TopeFondo : (n > 0 ? (n - 1) / 2 : 0);
            var gap = c + 1 < n;
            var low = gap ? (c, false, false) : (c, true, true);
            var high = gap ? (c + 1, true, true) : (c, false, false);
            if (selection.TopeShared && gap) return new[] { low };
            var spots = new List<(int, bool, bool)>();
            if (selection.Side == SafetySide.Left || selection.Side == SafetySide.Both) spots.Add(low);
            if (selection.Side == SafetySide.Right || selection.Side == SafetySide.Both) spots.Add(high);
            return spots.ToArray();
        }

        // ---- The table of the Proposal §3.2: the spots of each choice ----
        private static (int, bool, bool)[] Expected(P.Reading reading, int n)
        {
            var left = (0, true, true);
            var right = (n - 1, false, false);
            switch (reading.Where)
            {
                case P.LeftFace: return new[] { left };
                case P.RightFace: return new[] { right };
                case P.BothFaces: return new[] { left, right };
                case P.Nothing: return new (int, bool, bool)[0];
                case P.LegacyGapAndRight: return new[] { (n - 1, true, true), (n - 1, false, false) };
            }

            var k = reading.Gap; // between fondo k and k+1 (1-based): fondo k is 0-based k−1
            var backOfK = (k - 1, false, false);
            var frontOfNext = (k, true, true);
            switch (reading.Against)
            {
                case P.AgainstLeft: return new[] { backOfK }; // also a tope stored shared (A-2): one piece at the back of fondo k
                case P.AgainstRight: return new[] { frontOfNext };
                default: return new[] { backOfK, frontOfNext }; // «Los dos»
            }
        }

        // INV-01: without a face — and with «Las dos caras» on more than one fondo — the spots are exactly those of before.
        [Fact]
        public void Without_a_face_the_spots_are_exactly_those_of_before()
        {
            var checkedStates = 0;
            foreach (var (n, selection) in AllStored())
            {
                if (selection.Tope.Face != SelectiveTopeFace.None && !(selection.Tope.Face == SelectiveTopeFace.Both && n > 1)) continue;
                Assert.Equal(Before(selection, n), Spots(selection, n));
                checkedStates++;
            }

            Assert.True(checkedStates > 300, checkedStates.ToString());
        }

        // INV-02: each face, with any number of fondos; «Las dos caras» only with one.
        [Theory]
        [InlineData(1)]
        [InlineData(2)]
        [InlineData(3)]
        [InlineData(4)]
        [InlineData(5)]
        public void Each_face_draws_its_post_with_any_number_of_fondos(int n)
        {
            foreach (var shared in new[] { true, false })
                for (var fondo = -1; fondo <= n; fondo++)
                    foreach (var side in new[] { SafetySide.Left, SafetySide.Right, SafetySide.Both })
                    {
                        Assert.Equal(new[] { (0, true, true) }, Spots(Stored(SelectiveTopeFace.Left, shared, fondo, side), n));
                        Assert.Equal(new[] { (n - 1, false, false) }, Spots(Stored(SelectiveTopeFace.Right, shared, fondo, side), n));
                        var both = Stored(SelectiveTopeFace.Both, shared, fondo, side);
                        Assert.Equal(n == 1 ? new[] { (0, true, true), (0, false, false) } : Before(both, n), Spots(both, n));
                    }

            // «Ninguno» wins over a face.
            Assert.Empty(Spots(Stored(SelectiveTopeFace.Left, true, -1, SafetySide.None), n));
            Assert.Empty(Spots(Stored(SelectiveTopeFace.Right, false, n - 1, SafetySide.None), n));
        }

        // INV-08: what the panel reads is what is drawn, for every stored state.
        [Fact]
        public void What_the_panel_reads_is_what_is_drawn()
        {
            foreach (var (n, selection) in AllStored())
            {
                var reading = P.Read(selection, n);
                Assert.True(Expected(reading, n).SequenceEqual(Spots(selection, n)),
                    "n=" + n + " face=" + selection.Tope.Face + " shared=" + selection.TopeShared + " fondo=" + selection.TopeFondo + " side=" + selection.Side
                    + " read=" + reading.Where + "/" + reading.Against);
                Assert.Contains(P.WhereOptions(n, reading), o => o.Key == reading.Where);
                if (reading.IsGap) Assert.Contains(P.AgainstOptions(reading.Gap), o => o.Key == reading.Against);
            }
        }

        // INV-09: every choice the panel offers draws its spots and reads back as itself, whatever was stored before.
        [Fact]
        public void What_the_panel_writes_is_drawn_and_reads_back_the_same()
        {
            foreach (var (n, start) in AllStored())
            {
                var offered = P.WhereOptions(n, P.Read(start, n)).Select(o => o.Key)
                    .Where(w => w != P.Nothing && w != P.LegacyGapAndRight).ToList();
                foreach (var where in offered)
                {
                    var selection = start.DeepCopy();
                    Assert.Null(P.WriteWhere(selection, n, where));
                    var reading = P.Read(selection, n);
                    Assert.Equal(where, reading.Where);
                    Assert.Equal(Expected(reading, n), Spots(selection, n));
                    Assert.True(StoredAsTheProposalSays(start, selection, n, where, Inherited(start, n)), Label(n, start) + " where=" + where);
                    if (!reading.IsGap) continue;

                    foreach (var against in P.AgainstOptions(reading.Gap).Select(o => o.Key))
                    {
                        var chosen = selection.DeepCopy();
                        Assert.Null(P.WriteAgainst(chosen, n, against));
                        var again = P.Read(chosen, n);
                        Assert.Equal((where, against), (again.Where, again.Against));
                        Assert.Equal(Expected(again, n), Spots(chosen, n));
                        Assert.True(StoredAsTheProposalSays(selection, chosen, n, where, against), Label(n, start) + " where=" + where + " against=" + against);
                    }
                }
            }
        }

        private static string Label(int n, SelectiveSafetySelection s)
            => "n=" + n + " face=" + s.Tope.Face + " shared=" + s.TopeShared + " fondo=" + s.TopeFondo + " side=" + s.Side;

        // Proposal §3.5 with A-2: the «Contra qué fondo» a gap inherits — the one shown if it already was a gap; else shared → «Fondo k
        // (el de la izquierda)», else by the side (Left → left, Right → right, Both or None → «Los dos»).
        private static string Inherited(SelectiveSafetySelection start, int n)
        {
            var shown = P.Read(start, n);
            if (shown.IsGap) return shown.Against;
            if (start.TopeShared) return P.AgainstLeft;
            return start.Side == SafetySide.Left ? P.AgainstLeft : start.Side == SafetySide.Right ? P.AgainstRight : P.AgainstBoth;
        }

        // INV-09 (AR-22): what each write of Proposal §3.5 stores, field by field, written here by hand. The gap k stores idx(k−1): −1 for
        // the central gap, as the default.
        private static bool StoredAsTheProposalSays(SelectiveSafetySelection start, SelectiveSafetySelection s, int n, string where, string against)
        {
            var fields = (s.Tope.Face, s.Side, s.TopeShared, s.TopeFondo);
            switch (where)
            {
                case P.LeftFace: return fields == (SelectiveTopeFace.Left, SafetySide.Left, false, 0);
                case P.RightFace: return fields == (SelectiveTopeFace.Right, SafetySide.Right, false, n - 1);
                case P.BothFaces: return fields == (SelectiveTopeFace.Both, SafetySide.Both, start.TopeShared, -1);
            }

            var k = int.Parse(where.Substring(1), System.Globalization.CultureInfo.InvariantCulture);
            var fondo = k - 1 == (n - 1) / 2 ? -1 : k - 1;
            switch (against)
            {
                case P.AgainstLeft:
                    // A-2 (§3.5): on a tope stored shared, «Fondo k (el de la izquierda)» keeps it shared (the side only leaves «Ninguno»).
                    return start.TopeShared
                        ? fields == (SelectiveTopeFace.None, start.Side == SafetySide.None ? SafetySide.Both : start.Side, true, fondo)
                        : fields == (SelectiveTopeFace.None, SafetySide.Left, false, fondo);
                case P.AgainstRight: return fields == (SelectiveTopeFace.None, SafetySide.Right, false, fondo);
                default: return fields == (SelectiveTopeFace.None, SafetySide.Both, false, fondo);
            }
        }

        // INV-09 (AR-22): choosing the central gap on the default tope leaves exactly the default tope.
        [Fact]
        public void The_central_gap_on_the_default_tope_leaves_the_default_tope()
        {
            foreach (var n in Ns.Where(x => x > 1))
            {
                var fresh = Stored(SelectiveTopeFace.None, true, -1, SafetySide.Both);
                var selection = fresh.DeepCopy();
                Assert.Null(P.WriteWhere(selection, n, P.Gap((n - 1) / 2 + 1)));
                Assert.True((fresh.Tope.Face, fresh.Side, fresh.TopeShared, fresh.TopeFondo) == (selection.Tope.Face, selection.Side, selection.TopeShared, selection.TopeFondo), n.ToString());
            }
        }

        // INV-09 (decisiones §7): a face stays on its face when the number of fondos changes; «Las dos caras» only counts with one fondo.
        [Fact]
        public void A_face_stays_when_the_number_of_fondos_changes()
        {
            foreach (var n in Ns)
                foreach (var later in Ns)
                {
                    var left = Stored(SelectiveTopeFace.None, true, -1, SafetySide.Both);
                    P.WriteWhere(left, n, P.LeftFace);
                    Assert.Equal(new[] { (0, true, true) }, Spots(left, later));

                    var right = Stored(SelectiveTopeFace.None, true, -1, SafetySide.Both);
                    P.WriteWhere(right, n, P.RightFace);
                    Assert.Equal(new[] { (later - 1, false, false) }, Spots(right, later));
                }

            var both = Stored(SelectiveTopeFace.None, true, -1, SafetySide.Both);
            Assert.Null(P.WriteWhere(both, 1, P.BothFaces));
            foreach (var later in Ns.Where(x => x > 1))
            {
                Assert.Equal(Before(both, later), Spots(both, later)); // the stored fields decide, as before I-73: the central gap
                Assert.Equal(P.Gap(SelectiveSafetyPlacement.CentralFondo(later) + 1), P.Read(both, later).Where);
            }
        }

        // INV-10 (Proposal V2 §4, decisiones §7 and §8): a face is chosen with n0 fondos, the rack goes to n1 through the window
        // («Número de fondos», which keeps the face, §3.6) or without it (the classic editor), and then the face is lost (the classic
        // «Aceptar», an older build). What is kept beside it draws the table below, written here by hand.
        [Fact]
        public void Without_the_face_what_is_kept_beside_it_draws_what_the_proposal_says()
        {
            foreach (var n0 in Ns)
                foreach (var n1 in Ns)
                    foreach (var throughTheWindow in new[] { true, false })
                        foreach (var shared in new[] { true, false })
                            foreach (var where in n0 == 1 ? new[] { P.LeftFace, P.RightFace, P.BothFaces } : new[] { P.LeftFace, P.RightFace })
                            {
                                if (throughTheWindow && n1 > SelectiveRackDefaults.MaxDepthCount) continue; // the window goes up to 4
                                var selection = Stored(SelectiveTopeFace.None, shared, -1, SafetySide.Both);
                                Assert.Null(P.WriteWhere(selection, n0, where));
                                if (throughTheWindow && n1 != n0) P.KeepFace(selection, n0, n1);
                                var withFace = Spots(selection, n1);
                                selection.Tope.Face = SelectiveTopeFace.None;
                                var withoutFace = Spots(selection, n1);
                                var label = where + " n0=" + n0 + " n1=" + n1 + " window=" + throughTheWindow + " shared=" + shared;

                                (int, bool, bool)[] expected;
                                if (where == P.BothFaces) expected = withFace; // only one fondo counts it; the rest is the stored rule
                                else if (where == P.LeftFace) expected = n1 == 1 ? new[] { (0, true, true) } : new[] { (0, false, false) };
                                else if (throughTheWindow || n1 == n0 || n1 == 1) expected = new[] { (n1 - 1, false, false) };
                                else if (n1 > n0) expected = new[] { (n0, true, true) }; // between fondo n0 and n0+1, against fondo n0+1
                                else expected = new[] { (SelectiveSafetyPlacement.CentralFondo(n1) + 1, true, true) }; // the central gap, against the right

                                Assert.True(expected.SequenceEqual(withoutFace), label);
                            }
        }

        // INV-15 (Proposal V2 §3.6), the rule: «Número de fondos» writes again a tope read as a face with the number of before — stored
        // with the face or not — and leaves anything else exactly as stored.
        [Fact]
        public void The_number_of_fondos_keeps_a_face_and_leaves_the_rest_as_stored()
        {
            var faces = 0;
            foreach (var (n0, start) in AllStored())
                foreach (var n1 in Ns.Where(x => x != n0))
                {
                    var selection = start.DeepCopy();
                    var before = P.Read(selection, n0);
                    P.KeepFace(selection, n0, n1);
                    var label = "n0=" + n0 + " n1=" + n1 + " face=" + start.Tope.Face + " shared=" + start.TopeShared + " fondo=" + start.TopeFondo + " side=" + start.Side;
                    if (before.Where == P.LeftFace || before.Where == P.RightFace)
                    {
                        faces++;
                        Assert.True(before.Where == P.LeftFace ? selection.Tope.Face == SelectiveTopeFace.Left : selection.Tope.Face == SelectiveTopeFace.Right, label);
                        Assert.Equal(before.Where, P.Read(selection, n1).Where);
                        Assert.True((before.Where == P.LeftFace ? new[] { (0, true, true) } : new[] { (n1 - 1, false, false) }).SequenceEqual(Spots(selection, n1)), label);
                        Assert.Equal((before.Where == P.LeftFace ? 0 : n1 - 1, false), (selection.TopeFondo, selection.TopeShared));
                    }
                    else
                    {
                        Assert.True((start.Tope.Face, start.TopeShared, start.TopeFondo, start.Side) == (selection.Tope.Face, selection.TopeShared, selection.TopeFondo, selection.Side), label);
                        Assert.True(Spots(start, n1).SequenceEqual(Spots(selection, n1)), label);
                    }
                }

            Assert.True(faces > 100, faces.ToString());
        }

        // INV-12 (core): the line of the prototype says how many topes one cell with larguero carries, with its caveat.
        [Fact]
        public void The_line_per_cell_says_the_positions_of_the_choice()
        {
            foreach (var (n, selection) in AllStored())
            {
                var count = Expected(P.Read(selection, n), n).Length;
                Assert.Equal(count, P.PerCell(selection, n));
                var line = P.PerCellLine(selection, n);
                if (count == 0) Assert.Equal(string.Empty, line);
                else Assert.Equal(count + (count == 1 ? " tope" : " topes") + " por celda con larguero; en un medio frente, por tramo cargado.", line);
            }
        }

        // INV-13 (Proposal V2 §3.8): the summary of each choice, from the table written here by hand; for the faces and the gaps it also
        // contains the words of the option.
        private static string Said(string where, string against, int n)
        {
            switch (where)
            {
                case P.LeftFace: return "en la cara izquierda";
                case P.RightFace: return "en la cara derecha";
                case P.BothFaces: return "en las dos caras";
                case P.Nothing: return "no se dibuja";
                case P.LegacyGapAndRight: return "entre fondo " + (n - 1) + " y fondo " + n + ", contra el fondo " + n + ", y en la cara derecha";
            }

            var k = int.Parse(where.Substring(1), System.Globalization.CultureInfo.InvariantCulture);
            var gap = "entre fondo " + k + " y fondo " + (k + 1) + ", ";
            switch (against)
            {
                case P.AgainstLeft: return gap + "contra el fondo " + k;
                case P.AgainstRight: return gap + "contra el fondo " + (k + 1);
                default: return gap + "contra los dos";
            }
        }

        [Fact]
        public void The_summary_says_the_words_of_the_choice()
        {
            var checkedChoices = 0;
            foreach (var (n, selection) in AllStored())
            {
                var reading = P.Read(selection, n);
                var words = P.Words(reading, n);
                Assert.Equal(Said(reading.Where, reading.Against, n), words);
                checkedChoices++;
                var option = P.WhereOptions(n, reading).Single(o => o.Key == reading.Where).Value;
                if (reading.IsFace || reading.IsGap) Assert.Contains(option.ToLowerInvariant(), words.ToLowerInvariant());
                if (reading.IsGap)
                {
                    var againstWords = P.AgainstOptions(reading.Gap).Single(o => o.Key == reading.Against).Value;
                    var core = againstWords.Split(" (")[0].ToLowerInvariant(); // «Fondo k (el de la izquierda)» → «fondo k»
                    Assert.Contains(core, words.ToLowerInvariant());
                }
            }

            Assert.True(checkedChoices > 300, checkedChoices.ToString());
        }

        // Proposal §3.5: an option that does not belong to the number of fondos is refused, and nothing is written.
        [Fact]
        public void An_option_that_does_not_belong_is_refused_without_writing()
        {
            var selection = Stored(SelectiveTopeFace.None, true, -1, SafetySide.Both);
            var before = selection.DeepCopy();
            Assert.NotNull(P.WriteWhere(selection, 2, P.BothFaces));
            Assert.NotNull(P.WriteWhere(selection, 2, P.Gap(2)));
            Assert.NotNull(P.WriteWhere(selection, 2, P.Gap(0)));
            Assert.NotNull(P.WriteWhere(selection, 2, P.Nothing));
            Assert.NotNull(P.WriteAgainst(Stored(SelectiveTopeFace.Left, true, -1, SafetySide.Left), 2, P.AgainstBoth));
            Assert.NotNull(P.WriteAgainst(selection, 2, "shared")); // A-2: «Uno compartido» is no longer an option
            Assert.Equal((before.Tope.Face, before.TopeShared, before.TopeFondo, before.Side), (selection.Tope.Face, selection.TopeShared, selection.TopeFondo, selection.Side));
        }

        // INV-17 (A-2): «Contra qué fondo» offers three options, in order, with one help, and «shared» is refused without writing.
        [Fact]
        public void Against_offers_three_options_without_uno_compartido()
        {
            for (var k = 1; k <= 4; k++)
            {
                Assert.Equal(new[] { ("left", "Fondo " + k + " (el de la izquierda)"), ("right", "Fondo " + (k + 1) + " (el de la derecha)"), ("both", "Los dos") },
                    P.AgainstOptions(k).Select(o => (o.Key, o.Value)).ToArray());
            }

            foreach (var n in Ns.Where(x => x > 1))
            {
                var shared = Stored(SelectiveTopeFace.None, true, -1, SafetySide.Both);
                var reading = P.Read(shared, n);
                Assert.Equal("Entre dos fondos hay dos postes: elige a cuál se pega el tope.", P.AgainstHint(reading));
                var notShared = Stored(SelectiveTopeFace.None, false, -1, SafetySide.Right);
                var before = (notShared.Tope.Face, notShared.TopeShared, notShared.TopeFondo, notShared.Side);
                Assert.NotNull(P.WriteAgainst(notShared, n, "shared"));
                Assert.Equal(before, (notShared.Tope.Face, notShared.TopeShared, notShared.TopeFondo, notShared.Side));
            }
        }

        // INV-17 (A-2): a tope stored shared that reads in a gap is «Fondo k (el de la izquierda)», draws one piece at the back post of
        // fondo k, and choosing that option — or any gap, which inherits it — keeps it shared, field by field as §3.5 says.
        [Fact]
        public void A_shared_tope_in_a_gap_reads_as_the_left_one_and_stays_shared()
        {
            var checkedStates = 0;
            foreach (var (n, start) in AllStored())
            {
                if (!start.TopeShared || start.Tope.Face != SelectiveTopeFace.None || start.Side == SafetySide.None) continue;
                var reading = P.Read(start, n);
                if (!reading.IsGap || reading.Where == P.Gap(n - 1) && start.TopeFondo == n - 1) continue; // c = n−1: not a gap of the rule
                var label = Label(n, start);
                Assert.True(reading.Against == P.AgainstLeft, label);
                Assert.True(new[] { (reading.Gap - 1, false, false) }.SequenceEqual(Spots(start, n)), label);

                var chosen = start.DeepCopy();
                Assert.Null(P.WriteAgainst(chosen, n, P.AgainstLeft));
                Assert.True((SelectiveTopeFace.None, start.Side, true) == (chosen.Tope.Face, chosen.Side, chosen.TopeShared), label);
                Assert.Equal(reading.Gap - 1 == (n - 1) / 2 ? -1 : reading.Gap - 1, chosen.TopeFondo);

                for (var k = 1; k < n; k++)
                {
                    var moved = start.DeepCopy();
                    Assert.Null(P.WriteWhere(moved, n, P.Gap(k)));
                    Assert.True((SelectiveTopeFace.None, start.Side, true) == (moved.Tope.Face, moved.Side, moved.TopeShared), label + " gap=" + k);
                    Assert.Equal((P.Gap(k), P.AgainstLeft), (P.Read(moved, n).Where, P.Read(moved, n).Against));
                }

                checkedStates++;
            }

            Assert.True(checkedStates > 30, checkedStates.ToString());
        }

        // The central gap is stored «automatic» (−1), as the default; another gap, by its fondo.
        [Fact]
        public void The_central_gap_is_stored_automatic()
        {
            var selection = Stored(SelectiveTopeFace.Left, true, -1, SafetySide.Left);
            Assert.Null(P.WriteWhere(selection, 4, P.Gap(2)));
            Assert.Equal((SelectiveTopeFace.None, -1), (selection.Tope.Face, selection.TopeFondo));
            Assert.Null(P.WriteWhere(selection, 4, P.Gap(3)));
            Assert.Equal(2, selection.TopeFondo);
        }
    }
}
