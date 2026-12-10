#nullable enable
using System;
using System.Linq;
using RackCad.Application.CustomProperties;
using RackCad.Application.Persistence;
using RackCad.Application.ProjectVariables;
using RackCad.Application.VentanaRackCad;
using RackCad.UI.VentanaRackCad;
using Xunit;
using static RackCad.UI.Tests.SelectiveWindowFixtures;

namespace RackCad.UI.Tests
{
    /// <summary>
    /// I-74 (Proposal V5 §§4, 6.3): the linkable peralte of a Selectivo of the drawing written through the window, and «Descartar» after a
    /// second edition, which goes back to the last CONFIRMED write, never to the opening nor to what was sent (P-01, P-30, P-34m).
    /// </summary>
    public partial class RackCadSelectiveWindowTests
    {
        [Fact]
        public void ALiteralOfThePeralteTypedWithEnterIsWrittenInTheDocument()
        {
            var rig = new Rig();
            var editor = rig.OpenEditor(linkable: true);
            Enter(PeralteItem(editor), "3.5");

            editor.RequestWrite();

            var write = Assert.Single(rig.Door.SelectiveWrites);
            Assert.Equal(3.5, write.Design.PostPeralte);
            Assert.Equal(LinkedPropertyEditState.Literal(3.5), write.LinkedPropertyFinalStates[Peralte]);
            // RACKSELECTIVOAPLICAR admits what the window sends, and the document it persists carries 3.5, with no link.
            var plan = RackDoorRules.PlanSelectiveApply(RackEmbedDocument.KindSelective, Authored(Structure()), rig.Door.Register!, write, UiSupport.LoadCatalogSafe());
            Assert.True(plan.CanWrite, plan.Reason);
            var persisted = new SelectivePalletDesignStore().Deserialize(Persisted(write, rig.Door.Register));
            Assert.Equal(3.5, persisted.PostPeralte);
            Assert.False(persisted.HasBindingEntry(Peralte));
        }

        [Fact]
        public void AfterAConfirmedUpdateASecondEditOfTheSourceIsWrittenWithoutAFalseConflict()
        {
            var rig = new Rig();
            var editor = rig.OpenEditor(linkable: true);
            var item = PeralteItem(editor);
            Enter(item, "=A");
            editor.RequestWrite();
            var first = Assert.Single(rig.Door.SelectiveWrites);
            Assert.Same(rig.Door.LastRead!.Opening, first.Opening);
            rig.Door.AnswerLastSelectiveWrite(true, "Escrito.");
            Assert.Equal("Limpio", editor.StatusText);

            Enter(item, "=A * 1.5");
            editor.RequestWrite();

            var second = rig.Door.SelectiveWrites.Last();
            Assert.NotSame(first, second);
            Assert.True(second.LinkedPropertyFinalStates[Peralte].IsExpression);
            Assert.Same(rig.Door.LastConfirmed!.Opening, second.Opening); // the observation of the confirmation, not of the opening
            var drawing = Persisted(first, rig.Door.Register);
            var plan = RackDoorRules.PlanSelectiveApply(RackEmbedDocument.KindSelective, drawing, rig.Door.Register!, second, UiSupport.LoadCatalogSafe());
            Assert.True(plan.CanWrite, plan.Reason);

            // With the observation of the opening it would be a false conflict: the drawing has =A since the first write.
            var stale = RackDoorRules.PlanSelectiveApply(RackEmbedDocument.KindSelective, drawing, rig.Door.Register!,
                second with { Opening = rig.Door.LastRead!.Opening }, UiSupport.LoadCatalogSafe());
            Assert.False(stale.CanWrite);
        }

        [Fact]
        public void DiscardAfterASecondEditGoesBackToTheLinkedConfirmation()
        {
            // (1) C1 = «=A» written and confirmed; then the literal 4; «Descartar» → =A, effective 3, «Limpio».
            var rig = new Rig();
            var editor = rig.OpenEditor(linkable: true);
            var item = PeralteItem(editor);
            Enter(item, "=A");
            editor.RequestWrite();
            rig.Door.AnswerLastSelectiveWrite(true, "Escrito.");
            Enter(item, "4");
            Assert.Equal(4.0, editor.Draft.PostPeralte);
            Assert.Equal("Modificado", editor.StatusText);

            editor.Discard();

            Assert.Same(item, PeralteItem(editor));
            Assert.Equal(VariableId.Parse(VarA), PeralteState(editor).Source.VariableId);
            Assert.Equal(("=A", "=A", "3 in"), (item.Text, item.ExpressionText, item.EffectiveText));
            Assert.Equal(3.0, editor.Draft.PostPeralte);
            Assert.Equal("Limpio", editor.StatusText);
        }

        [Fact]
        public void DiscardGoesBackToTheExpressionOfTheLastConfirmedWrite()
        {
            // (2) C1 = the opening with =A; «=A * 1» written and confirmed (C2); an edit; «Descartar» → =A * 1.
            var rig = new Rig();
            rig.Door.Peralte = LinkedTo(VarA);
            var editor = rig.OpenEditor(linkable: true);
            var item = PeralteItem(editor);
            Enter(item, "=A * 1");
            editor.RequestWrite();
            rig.Door.AnswerLastSelectiveWrite(true, "Escrito.");
            Enter(item, "3.5");

            editor.Discard();

            Assert.True(PeralteState(editor).IsExpression);
            Assert.Equal(("=A * 1", "Fórmula"), (item.ExpressionText, item.SourceText));
            Assert.Equal(3.0, editor.Draft.PostPeralte);
            Assert.Equal("Limpio", editor.StatusText);
        }

        [Fact]
        public void DiscardAfterAnUnconfirmedSecondWriteGoesBackToTheFirstConfirmation()
        {
            // (3) C1 = the opening with =A; a second write written without a confirmation; «Descartar» → C1.
            var rig = new Rig();
            rig.Door.Peralte = LinkedTo(VarA);
            var editor = rig.OpenEditor(linkable: true);
            var item = PeralteItem(editor);
            Enter(item, "=A * 1");
            editor.RequestWrite();
            rig.Door.AnswerLastSelectiveWrite(true, "AutoCAD redibujó 1 vista del rack con el borrador.", confirm: false);
            Assert.Equal("Modificado", editor.StatusText);

            editor.Discard();

            Assert.True(PeralteState(editor).IsReference);
            Assert.Equal(VariableId.Parse(VarA), PeralteState(editor).Source.VariableId);
            Assert.Equal("=A", item.ExpressionText);
            Assert.Equal("Limpio", editor.StatusText);
        }

        /// <summary>
        /// I-74 (Proposal V5 §6.3, AR-I74-14): the answer of a write is correlated by number, session AND rack. An answer of another rack
        /// with the number in force, with its own name, properties and confirmation, consumes nothing: the request keeps waiting, and the
        /// draft keeps its design, its name and its properties. The correlated answer after it completes the write as always, and the base of
        /// «Descartar» and the observation of the next write are those of the correlated confirmation, never of the other rack.
        /// </summary>
        [Fact]
        public void AnAnswerOfAnotherRackWithTheSameNumberLeavesTheRequestWaitingAndTheCorrelatedOneCompletesIt()
        {
            var rig = new Rig();
            var editor = rig.OpenEditor();
            Edit(editor);
            var name = editor.Name;
            var design = Json(editor.Draft.Design);
            var properties = Rows(editor);
            editor.RequestWrite();
            var write = Assert.Single(rig.Door.SelectiveWrites);
            var confirmed = Confirmed(write);
            var other = Confirmed(write, name: "Otro rack");

            rig.Door.Written(new RackDesignWritten(write.RequestId, "OTRO-RACK", true, "Escrito.", Name: "Otro rack", Properties: OtherProperties(),
                Confirmed: other));

            Assert.True(rig.Window.IsWaitingForAutoCad);
            Assert.True(editor.IsWriting);
            Assert.True(editor.IsDirty);
            Assert.Equal(name, editor.Name);
            Assert.Equal(design, Json(editor.Draft.Design));
            Assert.Equal(properties, Rows(editor));

            rig.Door.Written(new RackDesignWritten(write.RequestId, write.RackId, true, "Escrito.", Confirmed: confirmed));

            Assert.False(rig.Window.IsWaitingForAutoCad);
            Assert.False(editor.IsWriting);
            Assert.False(editor.IsDirty);
            Assert.Equal("Limpio", editor.StatusText);
            Assert.Equal(name, editor.Name);
            Assert.Equal(properties, Rows(editor));

            // The base: «Descartar» goes back to the correlated confirmation.
            Edit(editor, "70");
            editor.Name = "Cambio";
            editor.Discard();
            Assert.Equal(name, editor.Name);
            Assert.Equal(design, Json(editor.Draft.Design));

            // The observation: the next write carries the opening of the correlated confirmation.
            Edit(editor, "70");
            editor.RequestWrite();
            var next = rig.Door.SelectiveWrites.Last();
            Assert.NotSame(write, next);
            Assert.Same(confirmed.Opening, next.Opening);
            Assert.NotSame(other.Opening, next.Opening);
        }

        // The rows of «Propiedades» of the editor, as text.
        private static string Rows(SelectiveEditorViewModel editor)
            => string.Join(" | ", editor.PropertiesTab.Properties.Select(p => p.Name + "=" + p.Value));

        // The properties of another rack, which an answer of that rack carries.
        private static RackPropertiesRead OtherProperties()
            => new(true, false, null, new[] { new CustomPropertyDraftEntry("id-otro", "Zona", "Otro") }, Array.Empty<RackPropertiesViewSummary>(), 1,
                "fp-otro");
    }
}
