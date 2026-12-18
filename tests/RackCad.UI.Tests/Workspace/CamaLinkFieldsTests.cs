#nullable enable
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using RackCad.Application.Catalogs;
using RackCad.Application.Persistence;
using RackCad.Application.ProjectVariables;
using RackCad.Application.Systems.Shared;
using RackCad.Application.VentanaRackCad;
using RackCad.Domain.Systems.FlowBed;
using RackCad.Domain.Systems.Shared;
using RackCad.UI.VentanaRackCad;
using Xunit;
using static RackCad.UI.Tests.SelectiveWindowFixtures;

namespace RackCad.UI.Tests
{
    /// <summary>
    /// I-74 Lote 20 (ADR-0064): the six fields of a loose cama in its editor, governed by a variable, and the cama in the window with the
    /// boundaries the other systems have: a new one and a design of the library wait for the variables, «Duplicar» and a cama of the drawing open
    /// with the values they give now, «Volver a abrir» and «Variables» reach it, and the library keeps its formulas.
    /// </summary>
    public sealed class CamaLinkFieldsTests : IDisposable
    {
        private const string Small = FlowBedDefaults.RollerId;
        private const string Big = "RODILLO_DE_TUBO_DE_2.5_CALIBRE_14";

        private static readonly RackCatalog Catalog = UiSupport.LoadCatalogSafe();

        private readonly string _folder = Path.Combine(Path.GetTempPath(), "RackCadL20c_" + Guid.NewGuid().ToString("N"));

        public CamaLinkFieldsTests() => Directory.CreateDirectory(_folder);

        public void Dispose()
        {
            try { Directory.Delete(_folder, true); }
            catch (IOException) { }
            catch (UnauthorizedAccessException) { }
        }

        private static ProjectVariableDocument Variable(int n, string name, VariableType type, double? value, string? text = null) => new ProjectVariableDocument
        {
            VariableId = "6e2f3a4b-4c6e-4a7d-9b8f-0e2c4a6b8d" + n.ToString("00"), Name = name, Type = type.ToString(),
            Definition = new ProjectVariableDefinitionDocument { Kind = text == null ? "literal" : "choice", Value = value, Text = text },
        };

        /// <summary>L (120 in), P (4 in), N (6), and the lists of the type and of the roller.</summary>
        private static ProjectVariablesReadResult Register(double l = 120.0, double p = 4.0, double n = 6.0, string type = "Pushback", string roller = Big)
            => Variables(Variable(1, "L", VariableType.Length, l), Variable(2, "P", VariableType.Length, p), Variable(3, "N", VariableType.Number, n),
                Variable(4, "TIPO", VariableType.ChoiceBedType, null, type), Variable(5, "RODILLO", VariableType.ChoiceRoller, null, roller));

        private static FlowBedConfiguration Bed(FlowBedType type = FlowBedType.Dynamic) => new FlowBedConfiguration
        {
            BedType = type, LaneDepth = 96.0, PalletDepth = 48.0, RollerId = Small,
        };

        private static CamaEditorViewModel Editor(FlowBedConfiguration? bed = null, bool linkable = true, bool isNew = false)
            => new CamaEditorViewModel(new CamaDraftEditor(Catalog, bed ?? Bed(), "CAMA 1"), "CAMA-1", _ => { }, isNew,
                linkable ? LinkedPropertyOptions.ForCama(Register(), out _) : null);

        private static IEnumerable<object> All(CamaEditorViewModel vm) => vm.Essentials.Concat(vm.AdvancedFields);

        // I-74 Lote 23: the field of the variable of a list is under it.
        private static SelectiveLinkedFieldItem Field(CamaEditorViewModel vm, string key)
            => Assert.Single(All(vm).OfType<SelectiveElementFieldItem>().Select(field => field.Linked).Concat(ListVariables.Under(All(vm))), field => field.Key == key);

        private static string[] Linked(CamaEditorViewModel vm) => vm.Draft.Snapshot().ValueLinks.Keys.OrderBy(token => token, StringComparer.Ordinal).ToArray();

        private static string KeyOf(object item) => item switch
        {
            CamaChoiceItem choice => choice.Key,
            CamaFieldItem box => "box." + box.Key,
            SelectiveElementFieldItem field => field.Key,
            _ => throw new InvalidOperationException(item.GetType().Name),
        };

        private const string LengthKey = CamaDraftRules.LaneKey;
        private const string PalletKey = CamaDraftRules.PalletKey;
        private const string PitchKey = CamaDraftRules.PitchKey;
        private const string BrakesKey = CamaDraftRules.BrakesKey;

        // ------------------------------------------------------------------ the fields

        [Fact]
        public void WithTheVariablesTheSixFieldsAreLinkableAndWithoutThemTheEditorIsTheOneOfAlways()
        {
            var plain = Editor(linkable: false);
            Assert.Equal(new object[] { plain.TypeField, plain.RollerField, plain.LaneField, plain.PalletField }, plain.Essentials.ToArray());
            Assert.Equal(new object[] { plain.PitchField, plain.BrakesField }, plain.AdvancedFields.ToArray());

            var vm = Editor();
            Assert.Equal(new[] { CamaDraftRules.TypeKey, CamaDraftRules.RollerKey, LengthKey, PalletKey }, vm.Essentials.Select(KeyOf).ToArray());
            Assert.Equal(("type.link", "roller.link"), (vm.TypeField.Variable?.Key, vm.RollerField.Variable?.Key)); // under their list
            Assert.Null(plain.TypeField.Variable);
            Assert.Equal(new[] { PitchKey, BrakesKey }, vm.AdvancedFields.Select(KeyOf).ToArray());
            Assert.Equal(("Limpio", "96", "48", string.Empty), (vm.StatusText, Field(vm, LengthKey).Text, Field(vm, PalletKey).Text, Field(vm, PitchKey).Text));
            Assert.Equal(0, vm.MarkedCount);
        }

        [Fact]
        public void EachFieldFollowsItsVariableOrAFormulaAndTheSchemeFollowsIt()
        {
            var vm = Editor();
            var essentials = vm.Essentials;
            Enter(Field(vm, LengthKey), "=L");
            Enter(Field(vm, PalletKey), "=L * 0.4 - 2");
            Enter(Field(vm, PitchKey), "=P");
            Enter(Field(vm, BrakesKey), "=N + 1");
            Enter(Field(vm, "roller.link"), "=RODILLO");

            Assert.Same(essentials, vm.Essentials); // the list is the same: the box that is being written is never replaced
            var bed = vm.Draft.Snapshot();
            Assert.Equal((120.0, 46.0, 4.0, 7, Big), (bed.LaneDepth, bed.PalletDepth, bed.RollerPitchOverride!.Value, bed.BrakeEveryRollers!.Value, bed.RollerId));
            Assert.Equal(new[] { "cama.brakes", "cama.length", "cama.palletDepth", "cama.roller", "cama.rollerPitch" }, Linked(vm));
            Assert.Equal((120.0, 4.0), (vm.Layout.RailLength, vm.Layout.Pitch));
            Assert.Equal((true, "5 valores cambiados"), (vm.IsDirty, vm.DiffText));
            Assert.Equal("Paso de una variable: 4 in · Freno cada 7 rodillos", vm.AdvancedSummary);

            // The list keeps its control, and says «Variable…» while the variable gives it (I-74 Lote 23).
            Assert.Equal((ListVariable.Value, Big, false), (vm.RollerField.SelectedValue, vm.RollerField.ValueInForce, vm.RollerField.IsReadOnly));
            Assert.Equal("Variable de proyecto «RODILLO»", Field(vm, "roller.link").SourceText);

            vm.RequestWrite();
            vm.Discard();
            Assert.Equal(("Limpio", "96", 0), (vm.StatusText, Field(vm, LengthKey).Text, Linked(vm).Length));
            Assert.NotEqual(ListVariable.Value, vm.RollerField.SelectedValue);
        }

        [Fact]
        public void TheTypeOfAVariableIsShownInItsListAndWhatDoesNotApplyIsNotWritten()
        {
            var vm = Editor();
            Field(vm, BrakesKey).Type("=N"); // not confirmed
            Assert.Equal((true, true), (vm.IsDirty, vm.PrimaryBlockedText.Contains("Freno cada N rodillos")));
            Enter(Field(vm, "type.link"), "=TIPO");

            Assert.Equal((ListVariable.Value, nameof(FlowBedType.Pushback), FlowBedType.Pushback), (vm.TypeField.SelectedValue, vm.TypeField.ValueInForce, vm.Draft.BedType));
            Assert.Contains("Se descartó lo escrito sin confirmar en «Freno cada N rodillos»", vm.Message);
            Assert.True(Field(vm, BrakesKey).IsReadOnly);
            Assert.True(Field(vm, PalletKey).IsReadOnly);
            Assert.Equal(string.Empty, vm.PrimaryBlockedText);

            Field(vm, "type.link").Unlink(); // it keeps what it has, and the list shows it again
            Assert.Equal((nameof(FlowBedType.Pushback), FlowBedType.Pushback, 0), (vm.TypeField.SelectedValue, vm.Draft.BedType, Linked(vm).Length));

            // Another type chosen in the list while a variable gives it: the variable goes, and the type is the one chosen (ADR-0068).
            Enter(Field(vm, "type.link"), "=TIPO");
            vm.TypeField.SelectedValue = nameof(FlowBedType.Dynamic);
            Assert.Equal((FlowBedType.Dynamic, 0, nameof(FlowBedType.Dynamic)), (vm.Draft.BedType, Linked(vm).Length, vm.TypeField.SelectedValue));
            Assert.False(Field(vm, BrakesKey).IsReadOnly);
        }

        [Fact]
        public void WhatTheCamaDoesNotAdmitStaysMarkedInItsField()
        {
            var vm = Editor();
            Field(vm, PitchKey).Type("1");
            Field(vm, PitchKey).CommitByEnter();
            Assert.Contains("mínimo 2 in", Field(vm, PitchKey).Error);
            Assert.Equal(("1", false, true), (Field(vm, PitchKey).Text, vm.CanPrimary, vm.CanDiscard));
            Assert.Null(vm.DraftBom());
            Assert.StartsWith("Paso de rodillos: ", vm.SaveRefusal());
            vm.Discard();
            Assert.Equal((string.Empty, string.Empty, "Limpio"), (Field(vm, PitchKey).Text, Field(vm, PitchKey).Error, vm.StatusText));

            // The roller of the list does not go with the pitch a variable gives: the list stays, marked, and so does the variable.
            Enter(Field(vm, PitchKey), "=P - 2");
            vm.RollerField.SelectedValue = Big;
            Assert.Equal((Small, true, Small), (vm.RollerField.SelectedValue, vm.RollerField.HasError, vm.Draft.RollerId));
            Assert.Equal(new[] { "cama.rollerPitch" }, Linked(vm));
        }

        /// <summary>Question 4 of the prototype, with the linkable fields: what was read and is not accepted is said under its field and stops the write.</summary>
        [Fact]
        public void APitchReadThatIsNotAcceptedIsSaidUnderItsFieldAndCanBeCorrected()
        {
            var bed = Bed();
            bed.RollerPitchOverride = 1.0;
            var vm = Editor(bed);
            Assert.Equal((1, true, true), (vm.MarkedCount, vm.AdvancedHasProblem, vm.IsAdvancedOpen));
            Assert.False(string.IsNullOrEmpty(Field(vm, PitchKey).Hint));
            Assert.Equal(vm.PitchField.Error, Field(vm, PitchKey).Hint);

            // Another field is changed without correcting it first; the write waits for it.
            Enter(Field(vm, LengthKey), "=L");
            Assert.StartsWith("Corrige el valor marcado", vm.PrimaryBlockedText);
            Enter(Field(vm, PitchKey), string.Empty);
            Assert.Equal((0, string.Empty), (vm.MarkedCount, vm.PrimaryBlockedText));
            Assert.Null(vm.Draft.RollerPitch);
        }

        [Fact]
        public void RestoreLeavesWhatAVariableGives()
        {
            var vm = Editor();
            Enter(Field(vm, PitchKey), "=P");
            vm.OpenRestore();
            Assert.False(vm.IsRestoreOpen);
            Assert.Contains("lo da una variable", vm.Message);

            Write(All(vm).OfType<SelectiveElementFieldItem>().Single(field => field.Key == BrakesKey), "5");
            vm.OpenRestore();
            Assert.Equal((true, false, true), (vm.IsRestoreOpen, vm.CanRestorePitch, vm.CanRestoreBrakes));
            Assert.Equal("Paso de rodillos manual (lo da la variable «P»)", vm.RestorePitchLabel);
            vm.ConfirmRestore();
            Assert.Equal((4.0, null), (vm.Draft.RollerPitch, vm.Draft.BrakeEveryRollers));
        }

        // ------------------------------------------------------------------ the window

        private static CamaEditorViewModel Active(DraftRig rig)
        {
            Assert.True(rig.Window.NewCamaEditor != null, "«Nuevo» no muestra una cama. " + rig.Window.ActionMessage);
            return rig.Window.NewCamaEditor!;
        }

        private static CamaEditorViewModel New(DraftRig rig, ProjectVariablesReadResult? register = null)
        {
            rig.Window.StartNewCama();
            rig.Door.AnswerTheRead(register ?? Register());
            return Active(rig);
        }

        private static string Stored(params (string Key, string Text)[] links)
        {
            var vm = Editor();
            foreach (var (key, text) in links) Enter(Field(vm, key), text);
            return vm.Draft.Json;
        }

        private static CamaEditorViewModel? Open(DraftRig rig, string json, ProjectVariablesReadResult register)
        {
            rig.Window.OpenRack("CAMA-1");
            rig.Window.EditCamaHere();
            rig.Door.AnswerTheCamaOpening(json, register);
            return rig.Window.ActiveCamaEditor;
        }

        [Fact]
        public void ANewCamaWaitsForTheVariablesAndIsInsertedWithItsLinks()
        {
            var rig = new DraftRig();
            var asked = rig.Window.OpenAsNewDraft(RackCadDraftSeed.Defaults(RackSystemKind.Cama));
            Assert.Equal((false, true, 0), (asked.Opened, asked.IsWaiting, rig.Window.Drafts.Count));
            rig.Door.AnswerTheRead(Register());
            var vm = Active(rig);
            Assert.False(vm.IsDirty);

            Enter(Field(vm, LengthKey), "=L");
            vm.RequestWrite();
            var write = Assert.Single(rig.Door.CamaWrites);
            Assert.True(write.NewRack);
            Assert.Equal((120.0, 1), (write.Bed.LaneDepth, write.Bed.ValueLinks.Count));

            // AutoCAD did not take it: its variables changed.
            rig.Door.AnswerTheCamaWrite(false, "cambió. Pulsa «Volver a abrir» para seguir con los de ahora.", stale: true);
            Assert.True(vm.OffersReopen && rig.Window.Drafts[0].CanReopen);
            rig.Window.ReopenDraft(rig.Window.Drafts[0]);
            rig.Door.AnswerTheRead(Register(l: 110.0));
            Assert.Equal((110.0, false), (vm.Draft.LaneDepth, rig.Window.Drafts[0].CanReopen));
            vm.RequestWrite();
            Assert.Equal(110.0, rig.Door.CamaWrites.Last().Bed.LaneDepth);
            rig.Door.AnswerTheCamaWrite(true, "Insertada.");
            Assert.False(vm.OffersReopen);
        }

        [Fact]
        public void WithoutVariablesItIsBornWithNumbersSaysWhyAndOpensAgain()
        {
            var rig = new DraftRig();
            var vm = New(rig, ProjectVariablesReadResult.Unreadable("registro ilegible"));
            Assert.DoesNotContain(All(vm), item => item is SelectiveElementFieldItem);
            Assert.Contains("registro ilegible", vm.Message);
            Assert.True(rig.Window.Drafts[0].CanReopen);

            vm.LaneField.Text = "90";
            vm.LaneField.Commit();
            vm.PalletField.Text = "nada";
            vm.PalletField.Commit();
            Assert.Equal(1, vm.MarkedCount);
            rig.Window.ReopenDraft(rig.Window.Drafts[0]);
            rig.Door.AnswerTheRead(Register());
            Assert.Same(vm, Active(rig));
            Assert.Equal((0, "90"), (vm.MarkedCount, Field(vm, LengthKey).Text));
            Enter(Field(vm, BrakesKey), "=N");
            Assert.Equal(6, vm.Draft.BrakeEveryRollers);
        }

        [Fact]
        public void ACopyKeepsItsLinksWithTheValuesOfNowAndThereIsNoneWhenAVariableGivesNothing()
        {
            var rig = new DraftRig();
            var original = New(rig);
            Enter(Field(original, LengthKey), "=L");
            rig.Window.DuplicateDraft(rig.Window.Drafts[0]);
            rig.Door.AnswerTheRead(Register(l: 130.0));
            var copy = Active(rig);
            Assert.NotSame(original, copy);
            Assert.Equal((130.0, true, "=L"), (copy.Draft.LaneDepth, copy.IsDirty, Field(copy, LengthKey).Text));
            Assert.Equal("Variable de proyecto «L»", Field(copy, LengthKey).SourceText);

            rig.Window.DuplicateDraft(rig.Window.Drafts[0]);
            rig.Door.AnswerTheRead(ProjectVariablesReadResult.Absent());
            Assert.Equal(2, rig.Window.Drafts.Count);
            Assert.StartsWith("No se pudo copiar el diseño: ", rig.Window.ActionMessage);
        }

        [Fact]
        public void ACamaOfTheDrawingOpensWithTheNumbersItsVariablesGiveNow()
        {
            var rig = new DraftRig();
            var stored = Stored((LengthKey, "=L"), ("roller.link", "=RODILLO"));
            var same = Open(rig, stored, Register())!;
            Assert.Equal(("Limpio", "=L"), (same.StatusText, Field(same, LengthKey).Text));
            same.RequestClose();

            var now = Open(rig, stored, Register(l: 104.0))!;
            Assert.Equal((true, 104.0), (now.IsDirty, now.Draft.LaneDepth));
            Assert.EndsWith("el borrador ya los tiene.", now.Message);
            now.RequestWrite();
            Assert.Equal((104.0, 2), (rig.Door.CamaWrites.Single().Bed.LaneDepth, rig.Door.CamaWrites.Single().Bed.ValueLinks.Count));
            rig.Door.AnswerTheCamaWrite(true, "AutoCAD redibujó la cama.");
            Assert.Equal(("Limpio", 2), (now.StatusText, Linked(now).Length));
            now.RequestClose();

            Assert.Null(Open(rig, stored, ProjectVariablesReadResult.Absent()));
            Assert.StartsWith("No se pudo abrir la cama: ", rig.Window.ActionMessage);
            Assert.EndsWith(" Repáralo en «Variables».", rig.Window.ActionMessage);

            var plain = Open(rig, Editor().Draft.Json, ProjectVariablesReadResult.Unreadable("registro ilegible"))!;
            Assert.DoesNotContain(All(plain), item => item is SelectiveElementFieldItem);
        }

        [Fact]
        public void WhatIsWrittenInVariablesReachesTheNewCamaAndMarksTheOneOfTheDrawing()
        {
            var rig = new DraftRig();
            var stored = Stored((LengthKey, "=L"));
            var fromDrawing = Open(rig, stored, Register())!;
            var draft = New(rig);
            Enter(Field(draft, LengthKey), "=L");

            rig.Window.ShowPage(RackCadWindowPage.Variables);
            var view = ProjectVariableScanProjection.Project("2B", new RackEmbedDocument
            {
                Kind = RackEmbedDocument.KindCama, Id = "CAMA-1", Name = "CAMA 1", Section = -1, Design = stored,
            }, 1);
            rig.Door.AnswerWith(new(rig.Door.Reads.Last().RequestId, true, Register(), new[] { view }, new CustomPropertiesStore().Read(CustomPropertiesPayload.Absent()), null));
            var page = rig.Window.VariablesPage!;
            page.Select(page.Rows.Single(row => row.Name == "L"));
            page.InspectorDefinition = "108";
            page.CommitInspectorDefinition();
            Assert.True(page.CanUpdate, page.UpdateBlockedText);

            // A draft with changes of a cama the write would redraw stops it.
            Field(fromDrawing, PalletKey).Type("50");
            Assert.Equal("CAMA 1 tiene cambios sin escribir", Assert.Single(page.Conflicts).Title);
            Field(fromDrawing, PalletKey).Cancel();
            Assert.Empty(page.Conflicts);

            page.RequestWrite();
            rig.Door.AnswerTheVariablesWrite(register: true, "CAMA-1");
            rig.Door.AnswerTheRead(Register(l: 108.0));
            Assert.True(fromDrawing.DrawingChange.IsChanged);
            Assert.Equal((120.0, 108.0), (fromDrawing.Draft.LaneDepth, draft.Draft.LaneDepth));
        }

        [Fact]
        public void TheLibraryKeepsTheNumbersAndTheFormulas()
        {
            var rig = new DraftRig(library: _folder);
            var editor = New(rig);
            editor.Name = "Cama L20";
            Enter(Field(editor, LengthKey), "=L");
            Enter(Field(editor, BrakesKey), "=N - 1");
            editor.SaveToLibrary();
            rig.Window.Library.Save();
            var file = Path.Combine(_folder, "Cama L20" + RackProjectStore.FileExtension);
            Assert.True(File.Exists(file), rig.Window.ActionMessage);
            Assert.DoesNotContain("PropertyValues", File.ReadAllText(file));
            Assert.Equal("=N - 1", new RackProjectStore().Load(file).TemplateFormulas!["cama.brakes"]);

            rig.Window.Library.OpenSelected();
            rig.Door.AnswerTheRead(Register(l: 100.0));
            Assert.False(rig.Window.ActionFailed, rig.Window.ActionMessage);
            var opened = Active(rig);
            Assert.NotSame(editor, opened);
            Assert.Equal((100.0, 5, true), (opened.Draft.LaneDepth, opened.Draft.BrakeEveryRollers, opened.IsDirty));
            Assert.Equal(new[] { "cama.brakes", "cama.length" }, Linked(opened));
            opened.Discard();
            Assert.Equal((120.0, 0), (opened.Draft.LaneDepth, Linked(opened).Length));
        }

        // ------------------------------------------------------------------ the view

        [Fact]
        public void TheViewDrawsTheControlOfTheLinkableFields()
        {
            StaTestRunner.Run(() =>
            {
                int Controls(bool linkable)
                {
                    var vm = Editor(linkable: linkable);
                    vm.IsAdvancedOpen = true;
                    var view = new CamaEditorView(vm);
                    view.Measure(new Size(1400, 1400));
                    view.Arrange(new Rect(0, 0, 1400, 1400));
                    view.UpdateLayout();
                    Assert.Equal(2, Count<ComboBox>(view.EssentialsList, combo => combo.ItemsSource is IEnumerable<CamaChoiceOption>));
                    return Count<SelectiveLinkedFieldControl>(view, _ => true);
                }

                Assert.Equal(0, Controls(linkable: false));
                Assert.Equal(4, Controls(linkable: true)); // I-74 Lote 23: the one of a list only after «Variable…»
            });
        }

        private static int Count<T>(DependencyObject parent, Func<T, bool> which) where T : DependencyObject
        {
            var total = parent is T item && which(item) ? 1 : 0;
            for (var i = 0; i < VisualTreeHelper.GetChildrenCount(parent); i++) total += Count(VisualTreeHelper.GetChild(parent, i), which);
            return total;
        }
    }
}
