#nullable enable
using System.Globalization;
using System.Linq;
using RackCad.Application.ProjectVariables;
using RackCad.UI.VentanaRackCad;
using Xunit;
using static RackCad.UI.Tests.SelectiveWindowFixtures;

namespace RackCad.UI.Tests
{
    /// <summary>
    /// I-74 Lote 23 (ADR-0068): «Variable…», the last option of a list, over a field and a draft of the test. The option shows the field and
    /// changes nothing; another option writes by hand and takes the variable away; one the draft refuses gives the variable back.
    /// </summary>
    public sealed class ListVariableTests
    {
        private sealed class Rig
        {
            internal LinkedPropertyEditState State = LinkedPropertyEditState.Literal(4.0);
            internal string Value = "4";
            internal string? Refusal;
            internal int Writes;
            internal SelectiveLinkedFieldItem Field = null!;
            internal SelectiveChoiceItem List = null!;
        }

        // The holgura horizontal at 4 in, in a list of three values, and the variables A = 3 and B = 5.
        private static Rig Make()
        {
            var rig = new Rig();
            var options = LinkedPropertyOptions.ForProperty(Tolerance, Variables(Length(VarA, "A", 3.0), Length(VarB, "B", 5.0)));
            Assert.True(options.IsUsable, options.Error);
            rig.Field = new SelectiveLinkedFieldItem(Tolerance, ToleranceKey, "in", rig.State, options, (candidate, effective) => null,
                (state, effective) =>
                {
                    rig.State = state;
                    rig.Value = effective.ToString(CultureInfo.InvariantCulture);
                    rig.Writes++;
                    return null;
                }, () => { });
            rig.Field.Refresh(rig.State, 4.0, null, null, canUnlink: true);
            var values = new[] { "3", "4", "5" }.Select(value => new SelectiveChoiceOption(value, value + " in")).ToList();
            rig.List = new SelectiveChoiceItem("t", "Holgura", values, rig.Value, string.Empty, value =>
            {
                if (rig.Refusal != null) return rig.Refusal;
                rig.State = LinkedPropertyEditState.Literal(double.Parse(value, CultureInfo.InvariantCulture));
                rig.Value = value;
                rig.Writes++;
                return null;
            }).WithVariable(rig.Field);
            return rig;
        }

        private static void Enter(SelectiveLinkedFieldItem field, string text)
        {
            field.Type(text);
            Assert.True(field.CommitByEnter(), field.Error);
        }

        [Fact]
        public void TheOptionShowsTheFieldAndChangesNothing()
        {
            var rig = Make();
            Assert.Equal((ListVariable.Value, SelectiveLinkedFieldItem.OpenText), (rig.List.Options[^1].Value, rig.List.Options[^1].Label));
            Assert.Equal(("4", false, false), (rig.List.SelectedValue, rig.Field.IsOpen, rig.Field.OffersOpen));

            rig.List.SelectedValue = ListVariable.Value;
            Assert.Equal((ListVariable.Value, true, 0), (rig.List.SelectedValue, rig.Field.IsOpen, rig.Writes));
            Assert.True(rig.Field.TakeFocusAsked()); // the control made for it takes the focus, once
            Assert.False(rig.Field.TakeFocusAsked());
            Assert.Equal("Sigue en «4 in» hasta que confirmes una variable.", rig.Field.WaitingText);
            Assert.True(rig.Field.StartsWithEquals);

            // The value it has: the field goes, and nothing is written.
            rig.List.SelectedValue = "4";
            Assert.Equal(("4", false, 0), (rig.List.SelectedValue, rig.Field.IsOpen, rig.Writes));
        }

        [Fact]
        public void AVariableConfirmedGovernsAndAnotherOptionTakesItAway()
        {
            var rig = Make();
            rig.List.SelectedValue = ListVariable.Value;
            Enter(rig.Field, "=B");
            Assert.True(rig.State.IsReference);
            // «Desvincular» as always; no «Cancelar»: the list takes it away.
            Assert.Equal((ListVariable.Value, true, true, false), (rig.List.SelectedValue, rig.Field.IsOpen, rig.Field.ShowsUnlink, rig.Field.ShowsCancel));

            rig.List.SelectedValue = "3";
            Assert.False(rig.State.IsReference);
            Assert.Equal((3.0, "3", false), (rig.State.CommittedLiteral, rig.List.SelectedValue, rig.Field.IsOpen));
            Assert.Equal(string.Empty, rig.List.Error);
        }

        [Fact]
        public void TheValueInForceChosenByHandKeepsItAndLetsGoOfTheVariable()
        {
            var rig = Make();
            Enter(rig.Field, "=B");
            rig.List.SelectedValue = "5"; // what B gives
            Assert.False(rig.State.IsReference);
            Assert.Equal((5.0, "5", false), (rig.State.CommittedLiteral, rig.List.SelectedValue, rig.Field.IsLinked));
        }

        [Fact]
        public void AnOptionTheDraftRefusesGivesTheVariableBack()
        {
            var rig = Make();
            Enter(rig.Field, "=B");
            rig.Refusal = "No va con lo demás.";

            rig.List.SelectedValue = "3";
            Assert.Equal("No va con lo demás.", rig.List.Error);
            Assert.True(rig.State.IsReference); // the variable is back
            Assert.True(rig.Field.IsLinked);
            Assert.Equal(ListVariable.Value, rig.List.SelectedValue);
        }

        [Fact]
        public void AListThatIsReadOnlyLeavesItsFieldItsOwnButton()
        {
            var rig = Make();
            rig.List.SetGoverned("Lo da otra cosa.");
            Assert.True(rig.List.IsReadOnly);
            rig.List.SelectedValue = ListVariable.Value; // the list changes nothing
            Assert.Equal((false, true), (rig.Field.IsOpen, rig.Field.OffersOpen));

            // Its button opens it, and «Cancelar» takes it away: the list cannot.
            Assert.Null(rig.Field.Open());
            Assert.Equal((true, true), (rig.Field.IsOpen, rig.Field.ShowsCancel));
            rig.Field.Close();
            Assert.Equal((false, 0), (rig.Field.IsOpen, rig.Writes));
        }

        [Fact]
        public void EqualsAloneLeavesNothingPending()
        {
            var rig = Make();
            rig.List.SelectedValue = ListVariable.Value;
            rig.Field.Type("=");
            Assert.True(rig.Field.IsPending);
            rig.Field.DropBareEquals();
            Assert.Equal((false, string.Empty), (rig.Field.IsPending, rig.Field.Error));
            Assert.True(rig.Field.IsOpen); // the field stays, with nothing to confirm
            rig.Field.Close();
            Assert.Equal(("4", false, 0), (rig.List.SelectedValue, rig.Field.IsOpen, rig.Writes));
        }
    }
}
