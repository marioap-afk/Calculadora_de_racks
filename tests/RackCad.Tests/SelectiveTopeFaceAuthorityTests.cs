using System.Linq;
using System.Text.Json.Nodes;
using RackCad.Application.Persistence;
using RackCad.Application.ProjectVariables;
using RackCad.Application.Systems.Shared;
using RackCad.Application.VentanaRackCad;
using RackCad.Domain.Systems.Selective;
using Xunit;
using static RackCad.Tests.I58F1Fixtures;
using static RackCad.Tests.I58F1Oracles;
using O = RackCad.Application.Systems.Shared.RackAuthoredComparisonOutcome;

namespace RackCad.Tests
{
    /// <summary>
    /// I-73 — the face of the tope in the comparisons of the authored design (INV-06) and its absence in the documents of Dinámico and
    /// Push Back (INV-14), Proposal V4 §4 and §8.
    /// </summary>
    public class SelectiveTopeFaceAuthorityTests
    {
        private static readonly string[] Kinds = { "dynamic", "pushback" };

        // The AUTH-13 port of the kind over two views of the same raw design (as AuthoredRawReaderSafetyCensusTests).
        private static (O Outcome, string Diagnostic) Read(string kind, string a, string b = null)
        {
            var input = ProductInput(Input(Sibling(kind, a), Sibling(kind, b ?? a, "handle-B")), kind);
            return kind == "dynamic"
                ? Result(RackAuthoredComparatorPorts.Dynamic().Compare(input))
                : Result(RackAuthoredComparatorPorts.PushBack().Compare(input));
        }

        private static (O, string) Result<T>(RackAuthoredComparisonResult<T> result) => (result.Outcome, result.Diagnostic ?? string.Empty);

        // INV-06: AUTH-13 reads «TopeFace»; absent and 0 are the same reading (no face), another face is another design, and a value out of
        // the enum, or not an integer, leaves the rack unreadable.
        [Fact]
        public void Auth13_reads_the_face_and_its_absence_is_no_face()
        {
            foreach (var kind in Kinds)
            {
                var rich = Rich(kind);
                var at = Structure(kind) + ".SafetySelections.0";
                var member = at + ".TopeFace";
                Assert.Null(At(JsonNode.Parse(rich), at)["TopeFace"]);

                var left = Set(rich, member, "1");
                Assert.True(Read(kind, left).Outcome == O.Single, kind + ": " + Read(kind, left).Diagnostic);
                Assert.Equal(O.Single, Read(kind, rich, Set(rich, member, "0")).Outcome);
                Assert.Equal(O.Single, Read(kind, left, Set(rich, member, "1")).Outcome);
                Assert.Equal(O.Divergent, Read(kind, rich, left).Outcome);
                Assert.Equal(O.Divergent, Read(kind, left, Set(rich, member, "2")).Outcome);
                foreach (var refused in new[] { "9", "-1", "4", "true", "\"Left\"" })
                    Assert.True(Read(kind, Set(rich, member, refused)).Outcome == O.Unreadable, kind + " " + refused);
            }
        }

        private static SelectivePalletDesignDocument Document(SelectiveTopeFace face)
        {
            var design = new SelectivePalletDesign { PostId = TestCatalogIds.Profiles.Posts.Standard, PalletDepth = 48.0, DepthCount = 2 };
            var selection = new SelectiveSafetySelection { ElementId = TestCatalogIds.Safety.Stops.Post, Quantity = 1, Side = SafetySide.Both };
            selection.Tope.Face = face;
            design.SafetySelections.Add(selection);
            return SelectivePalletDesignDocument.From(design, "id-73", "Rack I-73");
        }

        // INV-06: two views of a Selectivo that differ only in the face are not the same authority.
        [Fact]
        public void Two_selective_views_that_differ_only_in_the_face_are_not_the_same_authority()
        {
            var faces = new[] { SelectiveTopeFace.None, SelectiveTopeFace.Left, SelectiveTopeFace.Right, SelectiveTopeFace.Both };
            foreach (var a in faces)
                foreach (var b in faces)
                    Assert.True(SelectiveAuthoredAuthority.IsSameAuthority(new[] { Document(a), Document(b) }) == (a == b), a + " vs " + b);
        }

        // INV-14: Dinámico and Push Back do not write «TopeFace» — a tope selection of theirs, with every other member of the tope set,
        // serializes and round-trips without the key — and their window never offers the tope family, where «Dónde va el tope» lives.
        [Fact]
        public void Dynamic_and_push_back_do_not_write_the_face()
        {
            static SelectiveSafetySelection Tope()
            {
                var selection = new SelectiveSafetySelection
                {
                    ElementId = "tope", Quantity = 1, Side = SafetySide.Right, TopeShared = false, TopeFondo = 0, TopeSaque = 5.0, TopeFrontal = true
                };
                selection.TopeOffCells.Add(new SelectiveGridCell { Frente = 0, Level = 0 });
                return selection;
            }

            var dynamic = Dynamic();
            dynamic.SafetySelections.Add(Tope());
            var pushBack = Composite();
            pushBack.Structure.SafetySelections.Add(Tope());

            foreach (var json in new[] { Store.Serialize(RackProject.ForDynamic(dynamic)), Store.Serialize(RackProject.ForPushBack(pushBack)) })
            {
                Assert.Contains("\"TopeFondo\"", json);
                Assert.DoesNotContain("TopeFace", json);
                Assert.DoesNotContain("TopeFace", Store.Serialize(Store.Deserialize(json)!));
            }

            foreach (var kind in Kinds)
                Assert.DoesNotContain("TopeFace", Rich(kind));

            Assert.DoesNotContain(SelectiveSafetyDefaults.TopeType, RackCadSafetyEdit.FamiliesOf(RackCadSafetySystem.Dynamic));
            Assert.DoesNotContain(SelectiveSafetyDefaults.TopeType, RackCadSafetyEdit.FamiliesOf(RackCadSafetySystem.PushBack));
            Assert.Contains(SelectiveSafetyDefaults.TopeType, RackCadSafetyEdit.FamiliesOf(RackCadSafetySystem.Selective));
        }
    }
}
