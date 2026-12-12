#nullable enable
using System;
using System.Collections.Generic;
using System.Linq;
using RackCad.Application.Persistence;
using RackCad.Application.ProjectVariables;
using RackCad.Application.Systems.Selective;
using RackCad.Application.Systems.Shared;
using RackCad.Application.VentanaRackCad;
using RackCad.Application.Workspace;
using RackCad.Domain.RackFrames;
using RackCad.Domain.Systems.Selective;
using RackCad.Domain.Systems.Shared;
using RackCad.UI.VentanaRackCad;
using RackCad.UI.Workspace;
using Xunit;
using static RackCad.UI.Tests.SelectiveWindowFixtures;

namespace RackCad.UI.Tests
{
    /// <summary>
    /// I-74 (Proposal V5 §4): «Lo esencial › Peralte del poste» of a Selectivo of the drawing is a linkable field, a
    /// <see cref="LinkedPropertyEditSession"/> that lives in the view model with the admission of the draft. Its confirmations (Enter, a lost
    /// focus with a literal, a reference of the list, «Desvincular»), what it shows (source, expression, effective), its texts, the text
    /// still live, and the field of a new rack, of a copy and of a template of the library, which only takes a literal (P-11, P-32).
    /// </summary>
    public class SelectivePostPeralteLinkTests
    {
        private static readonly SessionId Session = new(7);
        private static readonly RackViewAddress Planta = RackViewAddress.Whole(DimensionViewKind.Planta);
        private const string ConfirmText = "Peralte del poste: Confirma el valor con Enter o cancélalo con Escape";
        private const string TooBigFor = "No se aplicó el peralte de 4 in: el medio frente de F2 dejaría de caber";

        /// <summary>A door that reads and writes a Selectivo; the reads carry the options of the peralte over the register of the test.</summary>
        private sealed class Door : IRackCadSelectiveDoorPort
        {
            public List<RackDoorRequest> SelectiveReads { get; } = new();

            public List<SelectiveDoorWrite> SelectiveWrites { get; } = new();

            public ProjectVariablesReadResult Register { get; set; } = Peraltes();

            public SelectivePropertyValueDocument? Peralte { get; set; }

            public event Action<RackDesignRead>? DesignRead { add { } remove { } }

            public event Action<RackDesignWritten>? DesignWritten;

            public event Action<long>? RequestStarted { add { } remove { } }

            public event Action<SelectiveDesignRead>? SelectiveRead;

            public RackCadClassicResult RequestDesign(RackDoorRequest request) => RackCadClassicResult.Started();

            public RackCadClassicResult RequestDynamicUpdate(RackDoorWrite write) => RackCadClassicResult.Started();

            public RackCadClassicResult RequestSelectiveDesign(RackDoorRequest request)
            {
                SelectiveReads.Add(request);
                return RackCadClassicResult.Started();
            }

            public RackCadClassicResult RequestSelectiveUpdate(SelectiveDoorWrite write)
            {
                SelectiveWrites.Add(write);
                return RackCadClassicResult.Started();
            }

            public void Abandon(long requestId)
            {
            }

            public void Written(RackDesignWritten written) => DesignWritten?.Invoke(written);

            public void AnswerLastSelectiveRead(SelectivePalletDesign? design)
            {
                var request = SelectiveReads.Last();
                SelectiveRead?.Invoke(Read(request.RequestId, request.RackId, design, register: Register, linkable: true, peralte: Peralte));
            }
        }

        private sealed class Rig
        {
            public Rig()
            {
                Host = new WorkspacePortDouble { Snapshot = WorkspacePanelFixtures.Ready(session: 7) };
                var summary = new WorkspaceBrowserSummaryPortDouble
                {
                    ListResponder = (_, _) => BrowserRackList.Ready(new[] { new BrowserRackListEntry("SEL-1", "Selectivo A", "selective", new[] { "frontal" }) }),
                };
                var panel = new WorkspacePanelViewModel(Host, _ => { }, new WorkspaceNavigationPortDouble(), summary, new WorkspacePilotEditPortDouble());
                Window = new RackCadWindowViewModel(panel, null, null, Door, UiSupport.LoadCatalogSafe);
                Window.Refresh();
            }

            public WorkspacePortDouble Host { get; }

            public Door Door { get; } = new();

            public RackCadWindowViewModel Window { get; }

            public SelectiveEditorViewModel OpenEditor(SelectivePalletDesign? design = null)
            {
                Window.OpenRack("SEL-1");
                Window.EditSelectiveHere();
                Door.AnswerLastSelectiveRead(design);
                Assert.True(Window.ActiveSelectiveEditor != null, Window.ActionMessage);
                return Window.ActiveSelectiveEditor!;
            }

            public SelectiveEditorViewModel StartNew()
            {
                Window.StartNewSelective();
                Assert.True(Window.NewSelectiveEditor != null, Window.ActionMessage);
                return Window.NewSelectiveEditor!;
            }
        }

        private static VariableId Id(string value) => VariableId.Parse(value);

        // ------------------------------------------------------------------ the confirmations and what the field shows

        [Theory]
        [InlineData("3.5", "Literal", "", "3.5 in", 3.5)]
        [InlineData("=A", "Variable de proyecto «A»", "=A", "3 in", 3.0)]
        [InlineData("=A * 1.5", "Fórmula", "=A * 1.5", "4.5 in", 4.5)]
        public void EnterCommitsALiteralAReferenceOrAFormulaAndTheFieldShowsSourceExpressionAndEffective(string text, string source, string expression,
            string effectiveText, double effective)
        {
            var vm = Linkable();
            var item = PeralteItem(vm);
            Assert.Equal(("Literal", string.Empty, "3 in", "3"), (item.SourceText, item.ExpressionText, item.EffectiveText, item.Text));
            Assert.False(item.IsReadOnly);

            Enter(item, text);

            Assert.Same(item, PeralteItem(vm));
            Assert.Equal((source, expression, effectiveText), (item.SourceText, item.ExpressionText, item.EffectiveText));
            Assert.False(item.IsPending);
            Assert.Equal(string.Empty, item.Error);
            Assert.Equal(effective, vm.Draft.PostPeralte, 9);
            Assert.Equal(text != "3.5", item.IsLinked);
            var state = PeralteState(vm);
            Assert.Equal(text == "=A", state.IsReference);
            Assert.Equal(text.Contains('*'), state.IsExpression);
            if (state.IsReference) Assert.Equal(Id(VarA), state.Source.VariableId);
            Assert.True(vm.IsDirty);
            Assert.Equal("Modificado", vm.StatusText);
            Assert.True(vm.CanUpdate, vm.UpdateBlockedText);
        }

        [Fact]
        public void AReferenceChosenInTheListIsCommittedByIdentityEvenWithTwoVariablesOfTheSameName()
        {
            var vm = Linkable(register: Peraltes(3.0, 4.0, "Altura", "Altura"));
            var item = PeralteItem(vm);
            var homonyms = item.Options.Where(o => o.Name == "Altura").ToList();
            Assert.Equal(2, homonyms.Count);
            Assert.NotEqual(homonyms[0].DisplayText, homonyms[1].DisplayText); // the list tells them apart

            Assert.True(item.Select(Id(VarB)), item.Error);
            Assert.Equal(Id(VarB), PeralteState(vm).Source.VariableId);
            Assert.Equal(4.0, vm.Draft.PostPeralte);
            Assert.Equal("Variable de proyecto «Altura»", item.SourceText);

            Assert.True(item.Select(Id(VarA)), item.Error);
            Assert.Equal(Id(VarA), PeralteState(vm).Source.VariableId);
            Assert.Equal(3.0, vm.Draft.PostPeralte);
        }

        /// <summary>
        /// I-74 Lote 02 (AR-L02-21): a variable of the list that is not a valid peralte («Histórica», 0 in the register, which admits any finite
        /// value) is offered and refused by the session before the admission; the field says it with the text of the Lote 01 (L-06), also right
        /// after an Enter refused for another reason: the reason of a choice is the one of that choice, never what a previous gesture left.
        /// Nothing changes.
        /// </summary>
        [Theory]
        [InlineData("")] // nothing typed before
        [InlineData("=Hist")] // an Enter refused: a name that does not exist
        [InlineData("=Rack.Frentes")] // an Enter refused: a reference of the rack
        [InlineData("3,5")] // an Enter refused: a comma
        public void AVariableOfTheListThatIsNotAValidPeralteIsRefusedWithTheTextOfTodayEvenAfterARefusedEnter(string before)
        {
            var vm = Linkable(register: Holguras(historic: 0.0));
            var item = PeralteItem(vm);
            var design = Json(vm.Draft.Design);
            Assert.Contains(item.Options, option => option.VariableId.Equals(Id(VarHistoric)));
            if (before.Length > 0)
            {
                item.Type(before);
                Assert.False(item.CommitByEnter());
                Assert.NotEqual(SelectiveDraftEditor.InvalidAllPostsPeralteText, item.Error);
            }

            Assert.False(item.Select(Id(VarHistoric)));

            Assert.Equal("El peralte de poste debe ser un número mayor que cero.", item.Error);
            Assert.Equal(SelectiveDraftEditor.InvalidAllPostsPeralteText, item.Error);
            Assert.Equal(LinkedPropertyEditState.Literal(3.0), PeralteState(vm));
            Assert.Equal(3.0, vm.Draft.PostPeralte);
            Assert.Equal(design, Json(vm.Draft.Design));
            Assert.Equal(before.Length > 0 ? before : "3", item.Text);
            Assert.Equal(before.Length > 0, item.IsPending);
        }

        /// <summary>
        /// I-74 Lote 02 (AR-L02-21, characterization): a choice of the list that the guard of the medios frentes refuses (B = 4 in leaves the
        /// «medio frente» of F2 with no room) says the text of the guard as it is, the one <see cref="SelectiveDraftEditor.AdmitLinked"/>
        /// answers, also right after an Enter refused for another reason, whether the choice comes from the view model or from the control (its
        /// click: the session refuses and the view forwards the reason). Nothing changes.
        /// </summary>
        [Theory]
        [InlineData("", false)] // (control) nothing typed before
        [InlineData("", true)]
        [InlineData("=A +", false)] // an Enter refused: a formula that does not parse
        [InlineData("=A +", true)]
        [InlineData("3,5", false)] // an Enter refused: a comma
        [InlineData("3,5", true)]
        public void AChoiceOfThePeralteThatTheGuardRefusesSaysTheTextOfTheGuardEvenAfterARefusedEnter(string before, bool byTheControl)
        {
            var vm = Linkable(SplitSecondFront(rest: 0.6));
            var item = PeralteItem(vm);
            var design = Json(vm.Draft.Design);
            var guard = vm.Draft.AdmitLinked(Peralte, LinkedPropertyEditState.Reference(3.0, Id(VarB)), 4.0);
            Assert.StartsWith(TooBigFor, guard);
            if (before.Length > 0)
            {
                item.Type(before);
                Assert.False(item.CommitByEnter());
                Assert.DoesNotContain("No se aplicó", item.Error);
            }

            if (byTheControl)
            {
                Assert.False(item.Session.TrySelect(Id(VarB), out var reason));
                item.RefusedInTheControl(reason);
            }
            else
            {
                Assert.False(item.Select(Id(VarB)));
            }

            Assert.Equal(guard, item.Error);
            Assert.Equal(LinkedPropertyEditState.Literal(3.0), PeralteState(vm));
            Assert.Equal(3.0, vm.Draft.PostPeralte);
            Assert.Equal(design, Json(vm.Draft.Design));
        }

        [Fact]
        public void ARenameOfTheVariableKeepsTheLinkAndShowsTheNewName()
        {
            var vm = Linkable(peralte: LinkedTo(VarA));
            var item = PeralteItem(vm);
            Assert.Equal(("Variable de proyecto «A»", "=A", "=A"), (item.SourceText, item.ExpressionText, item.Text));

            // The drawing confirms the rack read with a register where A is called «Alto» now.
            Edit(vm);
            vm.MarkWritten("Escrito.", Json(vm.Draft.Design), vm.Name, Confirmed(vm, Peraltes(nameA: "Alto"), linkable: true));

            Assert.Same(item, PeralteItem(vm));
            Assert.Equal(("Variable de proyecto «Alto»", "=Alto", "=Alto"), (item.SourceText, item.ExpressionText, item.Text));
            Assert.Equal(Id(VarA), PeralteState(vm).Source.VariableId);
            Assert.True(item.IsLinked);
            Assert.False(vm.IsDirty);
        }

        [Fact]
        public void ARackReferenceIsNotAdmittedAndAFailedDependencyIsNamed()
        {
            var register = Variables(Length(VarId, "Holgura estándar", 10.0), Length(VarA, "A", 3.0), Length(VarB, "Roto", Ref(VarMissing)));
            var vm = Linkable(register: register);
            var item = PeralteItem(vm);

            item.Type("=Rack.Frentes");
            Assert.False(item.CommitByEnter());
            Assert.Equal("Las referencias «Rack.…» no se admiten: el peralte del poste solo se vincula a variables de proyecto.", item.Error);
            Assert.True(item.IsPending);
            Assert.True(PeralteState(vm).Source.Kind == LinkedPropertySourceKind.Literal);

            item.Type("=Roto * 2");
            Assert.False(item.CommitByEnter());
            Assert.Equal("La fórmula depende de «Roto», que no tiene un valor válido: corrígela en «Variables».", item.Error);
            Assert.Equal(3.0, vm.Draft.PostPeralte);
            Assert.True(PeralteState(vm).Source.Kind == LinkedPropertySourceKind.Literal);
        }

        [Fact]
        public void ACommaSaysToUseTheDecimalPoint()
        {
            var vm = Linkable();
            var item = PeralteItem(vm);

            item.Type("3,5");
            Assert.False(item.CommitByEnter());

            Assert.Equal("«3,5» no es un número válido: usa punto decimal.", item.Error);
            Assert.Contains("usa punto decimal", item.Error);
            Assert.Equal("3,5", item.Text);
            Assert.True(item.IsPending);
            Assert.Equal(3.0, vm.Draft.PostPeralte);
            Assert.Equal("Peralte del poste: '3,5' no es un numero valido.", item.PendingText);
        }

        [Theory]
        [InlineData(true)]
        [InlineData(false)]
        public void AValidLiteralCommittedWithEnterOrLostFocusIsCommitted(bool enter)
        {
            var vm = Linkable();
            var item = PeralteItem(vm);

            item.Type("3.5");
            Assert.True(item.IsPending);
            Assert.True(enter ? item.CommitByEnter() : item.CommitByLostFocus(), item.Error);

            Assert.False(item.IsPending);
            Assert.Null(item.PendingText);
            Assert.Equal("3.5", item.Text);
            Assert.Equal(3.5, vm.Draft.PostPeralte);
            Assert.Equal(LinkedPropertyEditState.Literal(3.5), PeralteState(vm));
            Assert.True(vm.IsDirty);
            Assert.True(vm.CanUpdate, vm.UpdateBlockedText);
        }

        [Theory]
        [InlineData(true)]
        [InlineData(false)]
        public void ALiteralRefusedByTheAdmissionStaysLiveModifiedAndBlocksUpdateInsertViewAndTheHeaderChange(bool enter)
        {
            var rig = new Rig();
            var vm = rig.OpenEditor(SplitSecondFront(rest: 0.6));
            var item = PeralteItem(vm);
            var before = Json(vm.Draft.Design);

            item.Type("4");
            Assert.False(enter ? item.CommitByEnter() : item.CommitByLostFocus());

            // The text stays live, and nothing of the draft changed.
            Assert.StartsWith(TooBigFor, item.Error);
            Assert.Equal("4", item.Text);
            Assert.True(item.IsPending);
            Assert.Equal(ConfirmText, item.PendingText);
            Assert.Equal(3.0, vm.Draft.PostPeralte);
            Assert.Equal(before, Json(vm.Draft.Design));
            Assert.Equal(LinkedPropertyEditState.Literal(3.0), PeralteState(vm));

            // «Modificado», and every boundary says why it does not write.
            Assert.True(vm.IsDirty);
            Assert.Equal("Modificado", vm.StatusText);
            Assert.False(vm.CanUpdate);
            Assert.Equal(ConfirmText, vm.UpdateBlockedText);
            Assert.False(vm.CanInsertView);
            Assert.Equal(ConfirmText, vm.InsertViewBlockedText);
            vm.RequestWrite();
            vm.InsertWith(Planta);
            Assert.Empty(rig.Door.SelectiveWrites);

            var header = Choice(vm.Essentials, "headerConstruction");
            header.SelectedValue = nameof(FrameConstruction.StructuralBolted);
            Assert.Equal(FrameConstruction.Formed, vm.Draft.HeaderConstruction);
            Assert.Equal(ConfirmText, header.Error);
            Assert.Same(item, PeralteItem(vm));
            Assert.Equal("4", item.Text);
        }

        [Fact]
        public void EscapeRestoresTheCommittedTextAndClearsThePendingWithoutAsking()
        {
            var vm = Linkable(SplitSecondFront(rest: 0.6));
            var item = PeralteItem(vm);
            var message = vm.Message;

            item.Type("4"); // a value the admission would refuse: Escape does not ask it
            Assert.True(item.IsPending);
            Assert.True(vm.IsDirty);

            item.Cancel();

            Assert.Equal("3", item.Text);
            Assert.False(item.IsPending);
            Assert.Equal(string.Empty, item.Error);
            Assert.False(vm.IsDirty);
            Assert.Equal("Limpio", vm.StatusText);
            Assert.Equal(message, vm.Message);
            Assert.Equal(3.0, vm.Draft.PostPeralte);
        }

        [Fact]
        public void UnlinkingAHealthyLinkKeepsTheFullEffectiveAndABrokenOneIsRefusedToTheRepair()
        {
            var vm = Linkable(register: Peraltes(a: 3.14159), peralte: LinkedTo(VarA));
            var item = PeralteItem(vm);
            Assert.True(item.IsLinked);
            Assert.True(item.CanUnlink);

            Assert.True(item.Unlink(), item.Error);

            Assert.Equal(LinkedPropertyEditState.Literal(3.14159), PeralteState(vm)); // the full effective, not what the box shows
            Assert.Equal(3.14159, vm.Draft.PostPeralte);
            Assert.False(item.IsLinked);
            Assert.False(item.CanUnlink);
            Assert.Equal(("Literal", "3.142"), (item.SourceText, item.Text));
            Assert.True(vm.IsDirty);

            // A link with no effective value (here the options of the field come from a register without A: the door does not open a
            // broken rack) is not unlinked: the reason points to the repair, and nothing changes.
            // I-74 Lote 02: only the entry of the peralte is replaced; the others of the read stay as the door gave them.
            var opened = Read(1, RackId, register: Peraltes(), linkable: true, peralte: LinkedTo(VarA));
            var options = opened.LinkedOptions!.ToDictionary(pair => pair.Key, pair => pair.Value);
            options[Peralte] = LinkedPropertyOptions.ForProperty(Peralte, Register(10.0));
            var read = opened with { LinkedOptions = options };
            var broken = SelectiveWindowFixtures.Editor(read);
            var field = PeralteItem(broken);
            Assert.False(field.Unlink());
            Assert.Contains("reparación", field.Error);
            Assert.Equal(Id(VarA), PeralteState(broken).Source.VariableId);
            Assert.Equal(3.0, broken.Draft.PostPeralte);
            Assert.False(broken.IsDirty);
        }

        // ------------------------------------------------------------------ only a literal where the rack has no link to keep (P-32)

        [Fact]
        public void ANewRackOffersOnlyALiteralAndSaysItIsLinkedOnceInserted()
        {
            var rig = new Rig();
            var vm = rig.StartNew();

            var field = LiteralPeralte(vm);
            Assert.EndsWith(" Se vincula una vez insertado el rack.", field.Hint);
            Write(field, "3.5");
            Assert.Equal(3.5, vm.Draft.PostPeralte);
            Assert.False(vm.Draft.IsLinked(Peralte)); // a new rack holds no state of a link
        }

        [Fact]
        public void AfterTheFirstInsertionTheSameEditorStaysLiteralAndSaysToReopen()
        {
            var rig = new Rig();
            var vm = rig.StartNew();
            Assert.IsType<DynamicFieldItem>(LiteralPeralte(vm));

            vm.InsertWith(Planta);
            var write = Assert.Single(rig.Door.SelectiveWrites);
            rig.Door.Written(SelectiveDoorInsertion.AnswerForNewRack(write.RequestId, write.RackId, 1, "Selectivo 1")
                with { Confirmed = Confirmed(write, Peraltes(), linkable: true, name: "Selectivo 1") });
            Assert.False(vm.IsNewRack);

            // Even with a confirmation that carries the options of the peralte, the type of the field does not change in the life of the
            // view model (the rule of I-73).
            var field = LiteralPeralte(vm);
            Assert.EndsWith(" Para vincularlo, ciérralo y vuelve a abrirlo.", field.Hint);
            Assert.DoesNotContain("Se vincula una vez insertado el rack", field.Hint);
        }

        [Fact]
        public void ADuplicateAndATemplateOfTheLibraryOfferOnlyALiteral()
        {
            var rig = new Rig();
            var template = Store.Deserialize(Authored(Structure(), peralte: LinkedTo(VarA)));
            Assert.True(template.HasBindingEntry(Peralte));

            var opening = rig.Window.OpenAsNewDraft(RackCadDraftSeed.FromLibrary(RackProject.ForSelectiveRack(template), "Plantilla"));
            Assert.True(opening.Opened, opening.Reason);
            var fromTemplate = rig.Window.NewSelectiveEditor!;
            Assert.EndsWith(" Se vincula una vez insertado el rack.", LiteralPeralte(fromTemplate).Hint);

            var copy = rig.Window.DuplicateDraft(opening.Draft!);
            Assert.True(copy.Opened, copy.Reason);
            var duplicate = rig.Window.NewSelectiveEditor!;
            Assert.NotSame(fromTemplate, duplicate);
            Assert.EndsWith(" Se vincula una vez insertado el rack.", LiteralPeralte(duplicate).Hint);
            Assert.Equal(3.0, duplicate.Draft.PostPeralte);
            Assert.False(duplicate.Draft.IsLinked(Peralte));
        }

        private static void Edit(SelectiveEditorViewModel editor, string text = "72") => Write(Field(editor.CellFields, "cHeight"), text);
    }
}
