#nullable enable
using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using RackCad.Application.Catalogs;
using RackCad.Application.Persistence;
using RackCad.Application.ProjectVariables;
using RackCad.Application.RackFrames;
using RackCad.Application.Systems.Shared;
using RackCad.Application.VentanaRackCad;
using RackCad.Domain.RackFrames;
using RackCad.Domain.Systems.Shared;
using RackCad.UI.VentanaRackCad;
using Xunit;
using static RackCad.UI.Tests.SelectiveWindowFixtures;

namespace RackCad.UI.Tests
{
    /// <summary>
    /// I-74 Lote 20 (ADR-0064): the fields of a cabecera of its own in its editor, governed by a variable, and the cabecera in the window with the
    /// boundaries the other systems have. The cabecera of a post of a rack has none of it.
    /// </summary>
    public sealed class CabeceraLinkFieldsTests
    {
        private const string StructuralType = nameof(FrameConstruction.StructuralBolted);

        private static readonly RackCatalog Catalog = UiSupport.LoadCatalogSafe();

        private static ProjectVariableDocument Variable(int n, string name, VariableType type, double? value, string? text = null) => new ProjectVariableDocument
        {
            VariableId = "7f3a4b5c-5d7f-4b8e-8c9a-1f3d5b7c9e" + n.ToString("00"), Name = name, Type = type.ToString(),
            Definition = new ProjectVariableDefinitionDocument { Kind = text == null ? "literal" : "choice", Value = value, Text = text },
        };

        /// <summary>L (156 in), F (48 in), N (4), SI (yes), and the lists of the type, the template, the post and the plate.</summary>
        private static ProjectVariablesReadResult Register(double l = 156.0, double f = 48.0, double n = 4.0, bool yes = true, string type = StructuralType, string template = "COMPACT-2P")
            => Variables(Variable(1, "L", VariableType.Length, l), Variable(2, "F", VariableType.Length, f), Variable(3, "N", VariableType.Number, n),
                Variable(4, "SI", VariableType.Boolean, yes ? 1.0 : 0.0), Variable(5, "TIPO", VariableType.ChoiceHeaderType, null, type),
                Variable(6, "PLANTILLA", VariableType.ChoiceCabeceraTemplate, null, template), Variable(7, "POSTE", VariableType.ChoicePost, null, Catalog.PostProfiles[0].Id),
                Variable(8, "PLACA", VariableType.ChoiceBasePlate, null, Catalog.BasePlates[0].Id));

        private static RackFrameConfiguration Formed()
        {
            var cabecera = new HardcodedStandardRackFrameService(Catalog).CreateDefault();
            cabecera.Name = "Cabecera A";
            return cabecera;
        }

        private static CabeceraEditorViewModel Editor(RackFrameConfiguration? cabecera = null, bool linkable = true)
            => CabeceraEditorViewModel.Standalone(new CabeceraDraftEditor(cabecera ?? Formed(), Catalog, HeaderTemplateLibrary.Shipped(), CabeceraDraftContext.Standalone), "CAB-1", _ => { },
                linkable ? LinkedPropertyOptions.ForCabecera(Register(), out _) : null);

        private static IEnumerable<object> All(CabeceraEditorViewModel vm)
            => vm.Essentials.Concat(vm.SideColumns.SelectMany(column => column.Fields)).Concat(vm.CelosiaFields);

        // I-74 Lote 23: the field of the variable of a list, or of a box, is under it; the numbers are their field.
        private static IEnumerable<SelectiveLinkedFieldItem> Linkable(CabeceraEditorViewModel vm) => All(vm).SelectMany(item => item is SelectiveElementFieldItem field
            ? new[] { field.Linked } : ListVariables.Under(new[] { item }));

        private static SelectiveLinkedFieldItem Field(CabeceraEditorViewModel vm, string key) => Assert.Single(Linkable(vm), field => field.Key == key);

        private static SelectiveChoiceItem List(CabeceraEditorViewModel vm, string key) => Assert.Single(All(vm).OfType<SelectiveChoiceItem>(), list => list.Key == key);

        private static string[] LinkKeys(CabeceraEditorViewModel vm) => Linkable(vm).Select(field => field.Key).ToArray();

        private static string[] Linked(CabeceraEditorViewModel vm) => vm.Editor.Snapshot().ValueLinks.Keys.OrderBy(token => token, StringComparer.Ordinal).ToArray();

        // ------------------------------------------------------------------ the fields

        [Fact]
        public void WithTheVariablesEachFieldIsLinkableAndWithoutThemTheEditorIsTheOneOfAlways()
        {
            Assert.Empty(LinkKeys(Editor(linkable: false)));

            var vm = Editor();
            Assert.Equal(new[]
            {
                "tipo.link", "tpl.link", "post.link", "alto", "depth", "peralte", "bothRef.link", "bothRefT.link", "bothRefH", "bothPlate.link", "bothPlPer", "celStart", "celLow", "celHigh",
            }, LinkKeys(vm));
            Assert.Equal(CabeceraLinkedProperties.All.Count, LinkKeys(vm).Length);
            Assert.Equal(("Limpio", "132", "42", string.Empty), (vm.StatusText, Field(vm, "alto").Text, Field(vm, "depth").Text, Field(vm, "bothPlPer").Text));

            // The cabecera of a post of a rack has no links: they are of its rack.
            var embedded = CabeceraEditorViewModel.Embedded(
                new CabeceraDraftEditor(Formed(), Catalog, HeaderTemplateLibrary.Shipped(), new CabeceraDraftContext(true)), new Host(), wasCustom: false);
            Assert.Empty(LinkKeys(embedded));
        }

        private sealed class Host : ICabeceraEditorHost
        {
            public string HostName => "Rack";

            public string Title => "Cabecera";

            public string CopyLabel => "Copiar";

            public IReadOnlyList<CabeceraCopyTarget> CopyTargets => Array.Empty<CabeceraCopyTarget>();

            public CabeceraHostAnswer Apply(RackFrameConfiguration cabecera, bool force) => CabeceraHostAnswer.Done(string.Empty);

            public CabeceraHostAnswer Copy(RackFrameConfiguration cabecera, IReadOnlyList<CabeceraCopyTarget> targets, bool force) => CabeceraHostAnswer.Done(string.Empty);

            public void Back()
            {
            }
        }

        [Fact]
        public void EachFieldFollowsItsVariableOrAFormulaAndDiscardGivesTheNumbersBack()
        {
            var vm = Editor();
            var essentials = vm.Essentials;
            Enter(Field(vm, "tpl.link"), "=PLANTILLA");
            Enter(Field(vm, "post.link"), "=POSTE");
            Enter(Field(vm, "alto"), "=L");
            Enter(Field(vm, "depth"), "=F / 2 + 20");
            Enter(Field(vm, "peralte"), "=F / 16");
            Enter(Field(vm, "bothRef.link"), "=SI");
            Enter(Field(vm, "bothRefH"), "=L - 96");
            Enter(Field(vm, "bothPlate.link"), "=PLACA");
            Enter(Field(vm, "celStart"), "=N");
            Enter(Field(vm, "celHigh"), "=N - 1");

            Assert.Same(essentials, vm.Essentials); // the list is the same: the box that is being written is never replaced
            var cabecera = vm.Editor.Snapshot();
            Assert.Equal((156.0, 44.0, 3.0, 4, 3), (vm.Editor.Height, cabecera.Depth, cabecera.PostPeralte, cabecera.CelosiaStartTroquel, cabecera.DiagonalEndOffsetTroqueles));
            Assert.Equal((true, 60.0, true, 60.0), (cabecera.LeftPost.HasReinforcement, cabecera.LeftPost.ReinforcementHeight, cabecera.RightPost.HasReinforcement, cabecera.RightPost.ReinforcementHeight));
            Assert.Equal("TEMPLATE-COMPACT-2P", cabecera.StandardBaselineId);
            Assert.Equal(10, Linked(vm).Length);
            Assert.True(vm.IsDirty && vm.CanUpdate);
            Assert.Empty(vm.Changes); // what a variable gives is not a change by hand

            // Each list keeps its control, and says «Variable…» while its variable gives it (I-74 Lote 23); the box stays, read only.
            Assert.Equal((ListVariable.Value, "COMPACT-2P", true), (List(vm, "tpl").SelectedValue, List(vm, "tpl").ValueInForce, List(vm, "tpl").IsEnabled));
            Assert.Equal((ListVariable.Value, ListVariable.Value), (List(vm, "post").SelectedValue, List(vm, "bothPlate").SelectedValue));
            Assert.False(List(vm, "bothPost").IsEnabled); // the post of the two posts is the one of «Cabecera»
            Assert.True(List(vm, "bothRefT").IsEnabled);
            Assert.False(All(vm).OfType<CabeceraCheckItem>().Single(box => box.Key == "bothRef").IsEnabled);
            Assert.Equal("Variable de proyecto «SI»", Field(vm, "bothRef.link").SourceText);

            vm.Discard();
            Assert.Equal(("Limpio", "132", 0), (vm.StatusText, Field(vm, "alto").Text, Linked(vm).Length));
            Assert.True(List(vm, "tpl").IsEnabled);
            Assert.NotEqual(ListVariable.Value, List(vm, "tpl").SelectedValue);
        }

        /// <summary>A variable ajusta el alto de la misma cabecera; a mano sigue la regla de siempre, que pregunta antes de perder algo.</summary>
        [Fact]
        public void TheHeightOfAVariableKeepsTheChangesAndTheOneByHandAsksFirst()
        {
            var vm = Editor();
            Assert.Null(Change(vm, editor => editor.SetPanelArrangement(new[] { 0 }, BracingPattern.XBracing)));
            Enter(Field(vm, "alto"), "=L");
            Assert.Equal((156.0, BracingPattern.XBracing, false), (vm.Editor.Height, vm.Editor.Panels[0].Arrangement, vm.IsRegenOpen));

            Enter(Field(vm, "alto"), "180");
            Assert.True(vm.IsRegenOpen);
            Assert.Contains(vm.RegenLosses, line => line.Contains("P1"));
            Assert.Equal((156.0, "=L"), (vm.Editor.Height, Field(vm, "alto").Text)); // nothing is lost until it is confirmed
            vm.ConfirmRegen(false);
            Assert.Equal((156.0, "=L", 1), (vm.Editor.Height, Field(vm, "alto").Text, Linked(vm).Length));

            Enter(Field(vm, "alto"), "180");
            vm.ConfirmRegen(true);
            Assert.Equal((180.0, "180", 0), (vm.Editor.Height, Field(vm, "alto").Text, Linked(vm).Length));
            Assert.NotEqual(BracingPattern.XBracing, vm.Editor.Panels[0].Arrangement);

            // With nothing by hand it does not ask.
            Enter(Field(vm, "alto"), "144");
            Assert.Equal((144.0, false), (vm.Editor.Height, vm.IsRegenOpen));
        }

        /// <summary>
        /// I-74 Lote 23: another template by hand, in place of the one of a variable, asks first like any other; answered «no», the variable is back,
        /// and «sí» leaves the template by hand.
        /// </summary>
        [Fact]
        public void AnotherTemplateByHandInPlaceOfItsVariableAsksFirstAndNoGivesTheVariableBack()
        {
            var vm = Editor();
            Enter(Field(vm, "tpl.link"), "=PLANTILLA");
            Assert.Null(Change(vm, editor => editor.SetPanelArrangement(new[] { 0 }, BracingPattern.XBracing)));
            Assert.Equal((ListVariable.Value, 1), (List(vm, "tpl").SelectedValue, Linked(vm).Length));

            List(vm, "tpl").SelectedValue = "TALL-4P";
            Assert.True(vm.IsRegenOpen);
            vm.ConfirmRegen(false);
            Assert.Equal(("COMPACT-2P", BracingPattern.XBracing), (vm.Editor.TemplateId, vm.Editor.Panels[0].Arrangement));
            Assert.Equal((ListVariable.Value, 1, true), (List(vm, "tpl").SelectedValue, Linked(vm).Length, Field(vm, "tpl.link").IsLinked));

            List(vm, "tpl").SelectedValue = "TALL-4P";
            Assert.True(vm.IsRegenOpen);
            vm.ConfirmRegen(true);
            Assert.Equal(("TALL-4P", "TALL-4P", 0), (vm.Editor.TemplateId, List(vm, "tpl").SelectedValue, Linked(vm).Length));
            Assert.False(Field(vm, "tpl.link").IsLinked);
        }

        /// <summary>
        /// I-74 Lote 23, the review: asked again before an answer, «no» still gives the variable back; another variable confirmed meanwhile stays;
        /// «Descartar» goes back to the drawing; and a write started with the question open writes what is shown.
        /// </summary>
        [Fact]
        public void TheQuestionOfATemplateByHandGivesTheVariableBackOnlyWhenNothingElseDecided()
        {
            CabeceraEditorViewModel Asked()
            {
                var asked = Editor();
                Enter(Field(asked, "tpl.link"), "=PLANTILLA");
                Assert.Null(Change(asked, editor => editor.SetPanelArrangement(new[] { 0 }, BracingPattern.XBracing)));
                List(asked, "tpl").SelectedValue = "TALL-4P";
                Assert.True(asked.IsRegenOpen);
                Assert.Empty(Linked(asked));
                return asked;
            }

            // Another template by hand before the answer: «no» gives the variable back, «sí» does not.
            var vm = Asked();
            List(vm, "tpl").SelectedValue = "STD-3P";
            Assert.True(vm.IsRegenOpen);
            vm.ConfirmRegen(false);
            Assert.Equal(("COMPACT-2P", 1), (vm.Editor.TemplateId, Linked(vm).Length));

            // «Descartar» with the question open: what the drawing has, with no variable of this session.
            vm = Asked();
            vm.Discard();
            Assert.Equal((false, 0, false), (vm.IsRegenOpen, Linked(vm).Length, vm.IsDirty));

            // A write started with the question open: what is shown, the template by hand with no variable.
            vm = Asked();
            vm.SetWriting(true);
            Assert.Equal((false, 0), (vm.IsRegenOpen, Linked(vm).Length));
            vm.SetWriting(false);
            Assert.Empty(Linked(vm));
        }

        private static string? Change(CabeceraEditorViewModel vm, Func<CabeceraDraftEditor, CabeceraEdit> change)
        {
            var edit = vm.Editor.Change(() => change(vm.Editor));
            return edit.Applied ? null : edit.Error;
        }

        /// <summary>The type of a variable: the essentials are the same fields, and the ones a structural cabecera does not have are read only.</summary>
        [Fact]
        public void TheTypeOfAVariableKeepsTheListOfTheFieldItIsWrittenIn()
        {
            var vm = Editor();
            var essentials = vm.Essentials;
            Enter(Field(vm, "tipo.link"), "=TIPO");
            Assert.True(vm.IsStructural, Field(vm, "tipo.link").Error);
            Assert.Same(essentials, vm.Essentials);
            Assert.Equal(ListVariable.Value, List(vm, "tipo").SelectedValue);
            Assert.Contains(List(vm, "tpl").Options, option => option.Value == "EST-CPS3");
            Assert.True(Field(vm, "post.link").IsReadOnly && Field(vm, "peralte").IsReadOnly);
            Assert.Contains("de él sale el peralte", Field(vm, "post.link").Hint);
            Assert.Equal(new[] { "tipo.link", "tpl.link", "post.link", "alto", "depth", "peralte", "bothRef.link", "bothRefH", "bothPlate.link" }, LinkKeys(vm));

            // Back to a formed one, with its own post; and a post of a variable does not go with a structural cabecera.
            Field(vm, "tipo.link").Unlink();
            List(vm, "tipo").SelectedValue = nameof(FrameConstruction.Formed);
            Assert.True(vm.IsRegenOpen); // by hand it asks first, as always
            vm.ConfirmRegen(true);
            Assert.True(vm.IsFormed);
            Enter(Field(vm, "post.link"), "=POSTE");
            Field(vm, "tipo.link").Type("=TIPO");
            Assert.False(Field(vm, "tipo.link").CommitByEnter());
            Assert.Contains("la cabecera es estructural", Field(vm, "tipo.link").Error);
            Assert.True(vm.IsFormed);
        }

        /// <summary>What was being written in a field that the new type does not have cannot be confirmed: it goes, it is said, and the cabecera can be written.</summary>
        [Theory]
        [InlineData("celStart", true)]
        [InlineData("celStart", false)]
        [InlineData("celHigh", true)]
        [InlineData("post.link", true)]
        [InlineData("peralte", false)]
        [InlineData("bothRefT.link", true)]
        [InlineData("bothPlPer", false)]
        public void ATextThatTheNewTypeDoesNotHaveGoesWithItsField(string key, bool byVariable)
        {
            var vm = Editor();
            Field(vm, key).Type("=NO");
            Assert.False(Field(vm, key).CommitByEnter());
            Assert.False(vm.CanUpdate);
            var label = Field(vm, key).NamedLabel;

            if (byVariable)
            {
                Enter(Field(vm, "tipo.link"), "=TIPO");
            }
            else
            {
                List(vm, "tipo").SelectedValue = StructuralType;
                Assert.True(vm.IsRegenOpen);
                vm.ConfirmRegen(true);
            }

            Assert.True(vm.IsStructural);
            Assert.True(vm.CanUpdate, vm.UpdateBlockedText);
            Assert.Contains("Se descartó lo escrito sin confirmar en «" + label + "»", vm.Message);
            Assert.False(vm.MessageIsError);
        }

        /// <summary>With the posts apart, what is of both has its links in a column of its own, and in each post it is read only.</summary>
        [Fact]
        public void WithThePostsApartTheLinksAreInAColumnOfTheirOwn()
        {
            var vm = Editor();
            vm.SidesTogether = false;
            Assert.Equal(new[] { "Poste izquierdo", "Poste derecho", "Los dos postes, con una variable" }, vm.SideColumns.Select(column => column.Title).ToArray());
            Assert.Equal(new[] { "bothRef.link", "bothRefT.link", "bothRefH", "bothPlate.link", "bothPlPer" },
                vm.SideColumns[2].Fields.Cast<SelectiveElementFieldItem>().Select(field => field.Key).ToArray());

            var left = vm.SideColumns[0].Fields.OfType<DynamicFieldItem>().Single(field => field.Key == "leftPlPer");
            Write(left, "5");
            Assert.Equal((5.0, null), (vm.Editor.Plate(PostSide.Left).PeralteOverride, vm.Editor.Plate(PostSide.Right).PeralteOverride));
            Assert.Equal(("Varía", string.Empty), (Field(vm, "bothPlPer").Hint, Field(vm, "bothPlPer").Text));

            Enter(Field(vm, "bothPlPer"), "=F / 8");
            Assert.Equal((6.0, 6.0), (vm.Editor.Plate(PostSide.Left).PeralteOverride, vm.Editor.Plate(PostSide.Right).PeralteOverride));
            left = vm.SideColumns[0].Fields.OfType<DynamicFieldItem>().Single(field => field.Key == "leftPlPer");
            Assert.Equal((true, "6"), (left.IsReadOnly, left.Text));
            Assert.Contains("Los dos postes, con una variable", left.Hint);

            vm.SidesTogether = true;
            Assert.Equal(("Los dos postes", "=F / 8"), (Assert.Single(vm.SideColumns).Title, Field(vm, "bothPlPer").Text));
        }

        [Fact]
        public void WhatIsNotConfirmedOrNotAdmittedStaysInItsFieldAndStopsTheWrite()
        {
            var vm = Editor();
            Field(vm, "depth").Type("=F"); // not confirmed
            Assert.Equal((true, false, true), (vm.IsDirty, vm.CanUpdate, vm.UpdateBlockedText.StartsWith("Profundidad: ", StringComparison.Ordinal)));
            Assert.Equal(vm.UpdateBlockedText, vm.InsertViewBlockedText.Length == 0 ? "" : vm.UpdateBlockedText);
            Field(vm, "depth").CommitByEnter();
            Assert.True(vm.CanUpdate);

            Field(vm, "celStart").Type("0");
            Assert.False(Field(vm, "celStart").CommitByEnter());
            Assert.Equal(("0", false), (Field(vm, "celStart").Text, vm.CanUpdate));
            Field(vm, "celStart").Cancel();

            // A panel added by hand moves the height, and a variable gives it: it is not added, and it says what governs it.
            Enter(Field(vm, "alto"), "=L");
            vm.AddPanel();
            Assert.Equal((156.0, true), (vm.Editor.Height, vm.MessageIsError));
            Assert.Contains("la variable de proyecto «L»", vm.Message);

            // With a template by hand, the height of the variable stays.
            List(vm, "tpl").SelectedValue = "TALL-4P";
            Assert.Equal(("TALL-4P", 156.0, "=L"), (vm.Editor.TemplateId, vm.Editor.Height, Field(vm, "alto").Text));
        }

        // ------------------------------------------------------------------ the window

        private static CabeceraEditorViewModel Active(DraftRig rig)
        {
            Assert.True(rig.Window.NewCabeceraEditor != null, "«Nuevo» no muestra una cabecera. " + rig.Window.ActionMessage);
            return rig.Window.NewCabeceraEditor!;
        }

        private static CabeceraEditorViewModel New(DraftRig rig, ProjectVariablesReadResult? register = null)
        {
            rig.Window.StartNewCabecera();
            rig.Door.AnswerTheRead(register ?? Register());
            return Active(rig);
        }

        // As the drawing keeps it.
        private static string Stored(params (string Key, string Text)[] links)
        {
            var vm = Editor();
            foreach (var (key, text) in links) Enter(Field(vm, key), text);
            return new RackProjectStore().Serialize(RackProject.ForSelective(vm.Editor.Snapshot()));
        }

        private static CabeceraEditorViewModel? Open(DraftRig rig, string json, ProjectVariablesReadResult register)
        {
            rig.Window.OpenRack("CAB-1");
            rig.Window.EditCabeceraHere();
            rig.Door.AnswerTheCabeceraOpening(json, register);
            return rig.Window.ActiveCabeceraEditor;
        }

        private static void Insert(CabeceraEditorViewModel vm) => vm.InsertNewAction(vm, new[] { RackViewAddress.Whole(DimensionViewKind.Lateral) });

        [Fact]
        public void ANewCabeceraWaitsForTheVariablesAndIsInsertedWithItsLinks()
        {
            var rig = new DraftRig();
            var asked = rig.Window.OpenAsNewDraft(RackCadDraftSeed.Defaults(RackSystemKind.Selective));
            Assert.Equal((false, true, 0), (asked.Opened, asked.IsWaiting, rig.Window.Drafts.Count));
            rig.Door.AnswerTheRead(Register());
            var vm = Active(rig);
            Assert.False(vm.IsDirty);

            Enter(Field(vm, "alto"), "=L");
            Assert.Equal(string.Empty, vm.InsertViewBlockedText);
            Insert(vm);
            var write = Assert.Single(rig.Door.CabeceraWrites);
            Assert.True(write.NewRack);
            Assert.Equal((152.0, 1), (write.Cabecera.Horizontals.Max(h => h.Elevation), write.Cabecera.ValueLinks.Count));

            // AutoCAD did not take it: its variables changed.
            rig.Door.AnswerTheCabeceraWrite(false, "cambió. Pulsa «Volver a abrir» para seguir con los de ahora.", stale: true);
            Assert.True(vm.OffersReopen && rig.Window.Drafts[0].CanReopen);
            rig.Window.ReopenDraft(rig.Window.Drafts[0]);
            rig.Door.AnswerTheRead(Register(l: 144.0));
            Assert.Equal((144.0, false), (vm.Editor.Height, rig.Window.Drafts[0].CanReopen));
            Insert(vm);
            rig.Door.AnswerTheCabeceraWrite(true, "Insertada.");
            Assert.False(vm.OffersReopen);
        }

        /// <summary>RACKCABECERA: the draft waits for the read the order runs inside itself, and the order says its name when it ends.</summary>
        [Fact]
        public void TheOrderOfAutoCadSaysTheDraftItOpened()
        {
            var rig = new DraftRig();
            var ask = new RackCadShortcutAsk(RackCadShortcutTarget.NewCabecera, null!, null!);
            rig.Door.Ask(ask);
            Assert.Equal((true, 1, 0), (ask.Taken, rig.Door.Reads.Count, rig.Window.Drafts.Count));
            rig.Door.AnswerTheRead(Register());
            rig.Door.Done(ask);
            Assert.Equal(RackCadShortcutRules.NewCabeceraText("Borrador 1"), ask.Said);
            Assert.NotEmpty(LinkKeys(Active(rig)));

            // The window is waiting for AutoCAD: the order says it, and opens nothing.
            rig.Window.StartNewCama();
            var busy = new RackCadShortcutAsk(RackCadShortcutTarget.NewCabecera, null!, null!);
            rig.Door.Ask(busy);
            rig.Door.Done(busy);
            Assert.False(string.IsNullOrEmpty(busy.Said));
            Assert.Single(rig.Window.Drafts);
        }

        [Fact]
        public void WithoutVariablesItIsBornWithNumbersSaysWhyAndOpensAgain()
        {
            var rig = new DraftRig();
            var vm = New(rig, ProjectVariablesReadResult.Unreadable("registro ilegible"));
            Assert.Empty(LinkKeys(vm));
            Assert.Contains("registro ilegible", vm.Message);
            Assert.True(rig.Window.Drafts[0].CanReopen);

            rig.Window.ReopenDraft(rig.Window.Drafts[0]);
            rig.Door.AnswerTheRead(Register());
            Assert.Same(vm, Active(rig));
            Enter(Field(vm, "depth"), "=F");
            Assert.Equal(48.0, vm.Editor.Configuration.Depth);
        }

        [Fact]
        public void ACopyKeepsItsLinksWithTheValuesOfNowAndThereIsNoneWhenAVariableGivesNothing()
        {
            var rig = new DraftRig();
            var original = New(rig);
            Enter(Field(original, "depth"), "=F");
            rig.Window.DuplicateDraft(rig.Window.Drafts[0]);
            rig.Door.AnswerTheRead(Register(f: 50.0));
            var copy = Active(rig);
            Assert.NotSame(original, copy);
            Assert.Equal((50.0, true, "=F"), (copy.Editor.Configuration.Depth, copy.IsDirty, Field(copy, "depth").Text));
            Assert.Equal("Variable de proyecto «F»", Field(copy, "depth").SourceText);

            rig.Window.DuplicateDraft(rig.Window.Drafts[0]);
            rig.Door.AnswerTheRead(ProjectVariablesReadResult.Absent());
            Assert.Equal(2, rig.Window.Drafts.Count);
            Assert.StartsWith("No se pudo copiar el diseño: ", rig.Window.ActionMessage);
        }

        /// <summary>The copy of a structural cabecera: its base is read by the door of a loose one (the library does not keep it, ADR-0053).</summary>
        [Fact]
        public void AStructuralCabeceraIsCopiedToo()
        {
            var rig = new DraftRig();
            var original = New(rig);
            Enter(Field(original, "tipo.link"), "=TIPO");
            Insert(original);
            rig.Door.AnswerTheCabeceraWrite(false, "No se insertó.");
            original.Editor.MarkWritten(); // its base is a structural one
            rig.Window.DuplicateDraft(rig.Window.Drafts[0]);
            rig.Door.AnswerTheRead(Register());
            Assert.False(rig.Window.ActionFailed, rig.Window.ActionMessage);
            Assert.Equal((2, true, 1), (rig.Window.Drafts.Count, Active(rig).IsStructural, Linked(Active(rig)).Length));
        }

        [Fact]
        public void ACabeceraOfTheDrawingOpensWithTheNumbersItsVariablesGiveNow()
        {
            var rig = new DraftRig();
            var stored = Stored(("depth", "=F"), ("tpl.link", "=PLANTILLA"));
            var same = Open(rig, stored, Register())!;
            Assert.Equal(("Limpio", "=F"), (same.StatusText, Field(same, "depth").Text));
            same.RequestClose();

            var now = Open(rig, stored, Register(f: 45.0, template: "TALL-4P"))!;
            Assert.Equal((true, 45.0, "TALL-4P"), (now.IsDirty, now.Editor.Configuration.Depth, now.Editor.TemplateId));
            Assert.EndsWith("el borrador ya los tiene.", now.Message);
            now.RequestWrite();
            var write = Assert.Single(rig.Door.CabeceraWrites);
            Assert.Equal((45.0, 2), (write.Cabecera.Depth, write.Cabecera.ValueLinks.Count));
            rig.Door.AnswerTheCabeceraWrite(true, "AutoCAD redibujó la cabecera.");
            Assert.Equal(("Limpio", 2), (now.StatusText, Linked(now).Length));
            now.RequestClose();

            Assert.Null(Open(rig, stored, ProjectVariablesReadResult.Absent()));
            Assert.StartsWith("No se pudo abrir la cabecera: ", rig.Window.ActionMessage);
            Assert.EndsWith(" Repáralo en «Variables».", rig.Window.ActionMessage);

            var plain = Open(rig, Stored(), ProjectVariablesReadResult.Unreadable("registro ilegible"))!;
            Assert.Empty(LinkKeys(plain));
        }

        [Fact]
        public void WhatIsWrittenInVariablesReachesTheNewCabeceraAndMarksTheOneOfTheDrawing()
        {
            var rig = new DraftRig();
            var stored = Stored(("depth", "=F"));
            var fromDrawing = Open(rig, stored, Register())!;
            var draft = New(rig);
            Enter(Field(draft, "depth"), "=F");

            rig.Window.ShowPage(RackCadWindowPage.Variables);
            var view = ProjectVariableScanProjection.Project("2C", new RackEmbedDocument
            {
                Kind = RackEmbedDocument.KindCabecera, Id = "CAB-1", Name = "CAB 1", View = RackEmbedDocument.ViewLateral, Section = -1, Design = stored,
            }, 1);
            rig.Door.AnswerWith(new(rig.Door.Reads.Last().RequestId, true, Register(), new[] { view }, new CustomPropertiesStore().Read(CustomPropertiesPayload.Absent()), null));
            var page = rig.Window.VariablesPage!;
            page.Select(page.Rows.Single(row => row.Name == "F"));
            page.InspectorDefinition = "54";
            page.CommitInspectorDefinition();
            Assert.True(page.CanUpdate, page.UpdateBlockedText);

            // A draft with changes of a cabecera the write would redraw stops it.
            Field(fromDrawing, "alto").Type("150");
            Assert.Equal("Cabecera A tiene cambios sin escribir", Assert.Single(page.Conflicts).Title);
            Field(fromDrawing, "alto").Cancel();
            Assert.Empty(page.Conflicts);

            page.RequestWrite();
            rig.Door.AnswerTheVariablesWrite(register: true, "CAB-1");
            rig.Door.AnswerTheRead(Register(f: 54.0));
            Assert.True(fromDrawing.DrawingChange.IsChanged);
            Assert.Equal((48.0, 54.0), (fromDrawing.Editor.Configuration.Depth, draft.Editor.Configuration.Depth));
        }

        // ------------------------------------------------------------------ the view

        [Fact]
        public void TheViewDrawsTheControlOfTheLinkableFields()
        {
            StaTestRunner.Run(() =>
            {
                int Controls(bool linkable, int tab, string? open = null)
                {
                    var vm = Editor(linkable: linkable);
                    vm.SelectedTab = tab;
                    if (open != null) List(vm, open).SelectedValue = ListVariable.Value;
                    var view = new CabeceraEditorView(vm);
                    view.Measure(new Size(1400, 1400));
                    view.Arrange(new Rect(0, 0, 1400, 1400));
                    view.UpdateLayout();
                    return Count<SelectiveLinkedFieldControl>(view);
                }

                // I-74 Lote 23: the field of a list is drawn when «Variable…» is chosen in it; the one of a box, as its button «Variable…».
                Assert.Equal(4, Controls(linkable: true, 0, open: "tpl"));
                foreach (var (tab, fields) in new[] { (0, 3), (2, 4), (3, 3) }) // in «Postes» the button of the box, and the one of «Tipo de refuerzo», which has no reinforcement to choose for
                {
                    Assert.Equal(0, Controls(linkable: false, tab));
                    Assert.Equal(fields, Controls(linkable: true, tab));
                }
            });
        }

        private static int Count<T>(DependencyObject parent) where T : DependencyObject
        {
            var total = parent is T ? 1 : 0;
            for (var i = 0; i < VisualTreeHelper.GetChildrenCount(parent); i++) total += Count<T>(VisualTreeHelper.GetChild(parent, i));
            return total;
        }
    }
}
