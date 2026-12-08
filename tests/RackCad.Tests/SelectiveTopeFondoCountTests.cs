using System.Collections.Generic;
using System.Linq;
using RackCad.Application.Catalogs;
using RackCad.Application.Systems.Selective;
using RackCad.Application.VentanaRackCad;
using RackCad.Domain.Systems.Selective;
using Xunit;
using P = RackCad.Application.VentanaRackCad.SelectiveTopePosition;

namespace RackCad.Tests
{
    /// <summary>
    /// I-73 — «Número de fondos» of the window keeps a face and leaves the rest as stored (Proposal V4 §3.6 with A-2; INV-15), on the
    /// draft editor itself: <see cref="SelectiveDraftEditor.SetFondoCount"/> is the only edit of the window that changes the number of
    /// fondos.
    /// </summary>
    public class SelectiveTopeFondoCountTests
    {
        private const string TopeId = TestCatalogIds.Safety.Stops.Post;

        private static RackCatalog Catalog => JsonRackCatalogProvider.FromBaseDirectory().Load();

        private static SelectiveSafetySelection Stored(SelectiveTopeFace face, bool shared, int fondo, SafetySide side)
        {
            var selection = new SelectiveSafetySelection { ElementId = TopeId, Quantity = 1, Side = side, TopeShared = shared, TopeFondo = fondo };
            selection.Tope.Face = face;
            return selection;
        }

        // The states of a rack with n fondos: the faces chosen in the panel, the states of before I-73 the panel shows as a face, every
        // gap with every «Contra qué fondo», «Las dos caras», «Ninguno» and the combination of before.
        private static IEnumerable<SelectiveSafetySelection> States(int n)
        {
            foreach (var where in new[] { P.LeftFace, P.RightFace })
            {
                var chosen = Stored(SelectiveTopeFace.None, true, -1, SafetySide.Both);
                Assert.Null(P.WriteWhere(chosen, n, where));
                yield return chosen;
            }

            foreach (var shared in new[] { true, false })
            {
                if (n == 1)
                {
                    yield return Stored(SelectiveTopeFace.None, shared, -1, SafetySide.Left);
                    yield return Stored(SelectiveTopeFace.None, shared, -1, SafetySide.Right);
                    yield return Stored(SelectiveTopeFace.None, shared, -1, SafetySide.Both);
                }
                else
                {
                    yield return Stored(SelectiveTopeFace.None, shared, n - 1, SafetySide.Right);
                    yield return Stored(SelectiveTopeFace.None, shared, n - 1, SafetySide.Both); // the combination of before (AR-19)
                    yield return Stored(SelectiveTopeFace.None, shared, n - 1, SafetySide.Left); // «Fondo n» + «Izquierda» of before (AR-19)
                }

                yield return Stored(SelectiveTopeFace.None, shared, -1, SafetySide.None);
            }

            if (n == 1)
            {
                var both = Stored(SelectiveTopeFace.None, true, -1, SafetySide.Both);
                Assert.Null(P.WriteWhere(both, 1, P.BothFaces));
                yield return both;
            }

            for (var k = 1; k < n; k++)
            {
                // A-2: the default tope in the gap stays shared, shown as «Fondo k (el de la izquierda)»; the three options from a tope that
                // was not shared.
                var shared = Stored(SelectiveTopeFace.None, true, -1, SafetySide.Both);
                Assert.Null(P.WriteWhere(shared, n, P.Gap(k)));
                Assert.True(shared.TopeShared);
                yield return shared;
                foreach (var against in new[] { P.AgainstLeft, P.AgainstRight, P.AgainstBoth })
                {
                    var gap = Stored(SelectiveTopeFace.None, false, -1, SafetySide.Both);
                    Assert.Null(P.WriteWhere(gap, n, P.Gap(k)));
                    Assert.Null(P.WriteAgainst(gap, n, against));
                    yield return gap;
                }
            }

            // A shared tope (shown as «Fondo k (el de la izquierda)», A-2) with a side kept by the old field «Lado» (AR-19).
            for (var k = 1; k < n; k++)
            {
                yield return Stored(SelectiveTopeFace.None, true, k - 1, SafetySide.Left);
                yield return Stored(SelectiveTopeFace.None, true, k - 1, SafetySide.Right);
            }
        }

        private static (int, bool, bool)[] Spots(SelectiveSafetySelection selection, int n)
            => SelectiveSafetyPlacement.TopeSpots(selection, n).Select(s => (s.Fondo, s.AtFront, s.Mirror)).ToArray();

        private static (SelectiveTopeFace, bool, int, SafetySide, double, bool) Fields(SelectiveSafetySelection s)
            => (s.Tope.Face, s.TopeShared, s.TopeFondo, s.Side, s.TopeSaque, s.TopeFrontal);

        private static SelectiveSafetySelection TopeOf(SelectiveDraftEditor draft) => draft.CopySafety().Single(s => s.ElementId == TopeId);

        // A draft with n0 fondos holding the state, recomposed. The window goes up to 4 fondos; 5 only comes loaded from a design (LoadState
        // does not cap it).
        private static SelectiveDraftEditor Draft(int n0, SelectiveSafetySelection state)
        {
            var draft = SelectiveDraftEditor.CreateNew(Catalog);
            if (n0 > 1) Assert.False(draft.SetFondoCount(System.Math.Min(n0, SelectiveRackDefaults.MaxDepthCount)).Refused);
            draft.ReplaceSafety(new[] { state });
            Assert.True(draft.Recompose(), draft.LastError);
            if (n0 <= SelectiveRackDefaults.MaxDepthCount) return draft;

            var design = draft.Design;
            design.DepthCount = n0;
            var loaded = SelectiveDraftEditor.CreateNew(Catalog);
            Assert.True(loaded.LoadFrom(design, null, "I-73"), loaded.LastError);
            Assert.Equal(n0, loaded.FondoCount);
            return loaded;
        }

        // INV-15: «Número de fondos» with a real change keeps a face and leaves the rest exactly as stored.
        [Theory]
        [InlineData(1)]
        [InlineData(2)]
        [InlineData(3)]
        [InlineData(4)]
        [InlineData(5)]
        public void The_window_keeps_a_face_and_leaves_the_rest_as_stored(int n0)
        {
            foreach (var n1 in new[] { 1, 2, 3, 4 }.Where(x => x != n0))
                foreach (var state in States(n0))
                {
                    var draft = Draft(n0, state);
                    Assert.False(draft.SetFondoCount(n1).Refused);
                    Assert.True(draft.Recompose(), draft.LastError);
                    Assert.Equal(n1, draft.FondoCount);
                    var after = TopeOf(draft);

                    var before = P.Read(state, n0);
                    var label = "n0=" + n0 + " n1=" + n1 + " read=" + before.Where + "/" + before.Against + " face=" + state.Tope.Face
                                + " shared=" + state.TopeShared + " fondo=" + state.TopeFondo + " side=" + state.Side;
                    if (before.Where == P.LeftFace || before.Where == P.RightFace)
                    {
                        Assert.True(after.Tope.Face == (before.Where == P.LeftFace ? SelectiveTopeFace.Left : SelectiveTopeFace.Right), label);
                        Assert.Equal(before.Where, P.Read(after, n1).Where);
                        Assert.True((before.Where == P.LeftFace ? new[] { (0, true, true) } : new[] { (n1 - 1, false, false) }).SequenceEqual(Spots(after, n1)), label);
                        Assert.True((before.Where == P.LeftFace ? 0 : n1 - 1, false) == (after.TopeFondo, after.TopeShared), label);
                    }
                    else
                    {
                        Assert.True(Fields(state) == Fields(after), label);
                    }

                    // The design the window writes carries what the draft holds.
                    var written = draft.Design.SafetySelections.Single(s => s.ElementId == TopeId);
                    Assert.True(Fields(after) == Fields(written), label);
                    Assert.Equal(n1, draft.Design.DepthCount);
                }
        }

        // INV-15: the same number of fondos, or a request the cap leaves the same, writes nothing.
        [Theory]
        [InlineData(1, 1)]
        [InlineData(2, 2)]
        [InlineData(4, 4)]
        [InlineData(4, 5)]
        public void The_same_number_of_fondos_writes_nothing(int n0, int requested)
        {
            foreach (var state in States(n0))
            {
                var draft = Draft(n0, state);
                Assert.False(draft.SetFondoCount(requested).Refused);
                Assert.Equal(n0, draft.FondoCount);
                Assert.True(Fields(state) == Fields(TopeOf(draft)), "n0=" + n0 + " requested=" + requested + " side=" + state.Side + " fondo=" + state.TopeFondo);
            }
        }

        // INV-15 (AR-21): when the change is not recomposed, the last valid design comes back — the number of fondos and the tope as they
        // were, without a face if it had none.
        [Theory]
        [InlineData(1, 3)]
        [InlineData(2, 3)]
        [InlineData(3, 1)]
        [InlineData(5, 2)]
        public void The_last_valid_design_brings_the_tope_back_as_it_was(int n0, int n1)
        {
            foreach (var state in States(n0))
            {
                var draft = Draft(n0, state);
                Assert.False(draft.SetFondoCount(n1).Refused);
                Assert.True(draft.RestoreLastValid());
                Assert.Equal(n0, draft.FondoCount);
                Assert.True(Fields(state) == Fields(TopeOf(draft)), "n0=" + n0 + " n1=" + n1 + " side=" + state.Side + " fondo=" + state.TopeFondo);
            }
        }
    }
}
