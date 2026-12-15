#nullable enable
using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using RackCad.Application.Catalogs;
using RackCad.Application.Expressions;
using RackCad.Application.Persistence;
using RackCad.Application.ProjectVariables;
using RackCad.Application.Systems.Selective;
using RackCad.Application.VentanaRackCad;
using RackCad.Domain.Systems.Selective;
using RackCad.UI.Controls;
using RackCad.UI.Systems.Selective;
using Xunit;

namespace RackCad.UI.Tests
{
    /// <summary>
    /// I-74 Lote 02 (Proposal V3 §4.3, P-L02-16): the classic Selectivo editor (RACKEDITAR) with the two holguras linked. Its files do not
    /// change; its behaviour changes only in the domain of the options it receives: <c>ForProperty(VerticalClearance)</c>, shared by its two
    /// holguras, gives them <c>NonNegative</c>. A formula or a historic reference that gives 0 is no longer broken, a reference to a historic
    /// negative variable is refused when it is chosen in the list, and opening, saving, another edit and «Insertar» are as in the base. What it
    /// delivers goes through the real paths of the shared half of the Plugin (<see cref="LinkedPropertyReconciler.Reconcile"/>,
    /// <see cref="SelectiveReconciledSystem.For"/>). Without a projection of variables (RACKSELECTIVO, the new design of the classic menu, the
    /// classic opening of the library) its sessions have no accreditation and do as today.
    /// <para>
    /// No <c>Trait Legacy</c>: these tests protect persistence and reconciliation, as <see cref="SelectiveClassicLinkedPeralteTests"/>.
    /// </para>
    /// </summary>
    public sealed class SelectiveClassicLinkedHolguraTests
    {
        private const string RackId = "8e3b6f21-4a7d-4c09-b5e2-93f1d0a6c7b4";
        private const string RackName = "Selectivo A";
        private const string VarX = "5c2e9a41-7d3b-4f86-a1c0-2b9e8f4d6a13";        // «X»
        private const string VarY = "5c2e9a41-7d3b-4f86-a1c0-2b9e8f4d6a14";        // «Y»
        private const string VarZero = "5c2e9a41-7d3b-4f86-a1c0-2b9e8f4d6a15";     // «Cero», a historic variable worth 0
        private const string VarNegative = "5c2e9a41-7d3b-4f86-a1c0-2b9e8f4d6a16"; // «Negativa», a historic variable worth −1

        // Real ids of the product catalogue (see SelectiveClassicLinkedPeralteTests): a beam or a peralte outside its lists leaves the cell
        // editor invalid, and «Actualizar» would end in a modal MessageBox.
        private const string PostId = "POSTE_OMEGA_ATORNILLABLE_CON_TROQUEL_GOTA_DE_AGUA";
        private const string BeamId = "LARGUERO_ESCALON_CAL14_3_REMACHES";
        private const double BeamPeralte = 4.5;

        private const double ClearanceLiteral = 6.0; // the literals frozen in the drawing
        private const double ToleranceLiteral = 4.0;

        private static readonly SelectivePalletDesignStore Store = new SelectivePalletDesignStore();

        private static PropertyId Clearance => ProjectPropertyIds.SelectiveVerticalClearance;

        private static PropertyId Tolerance => ProjectPropertyIds.SelectivePalletTolerance;

        private static PropertyId PropertyOf(string key) => key == "tolerance" ? Tolerance : Clearance;

        private static string EditorName(string key) => key == "tolerance" ? "ToleranceEditor" : "ClearanceEditor";

        // ------------------------------------------------------------------ fixture

        /// <summary>A formed Selectivo of two fronts of one level.</summary>
        private static SelectivePalletDesign Design()
        {
            var design = new SelectivePalletDesign
            {
                PostId = PostId,
                PostPeralte = 3.0,
                PalletTolerance = ToleranceLiteral,
                VerticalClearance = ClearanceLiteral,
                PalletDepth = 48.0,
            };

            for (var front = 0; front < 2; front++)
            {
                var bay = new SelectiveBayDesign();
                bay.Levels.Add(new SelectiveCell
                {
                    Pallet = new Tarima { Frente = 48, Alto = 50 },
                    PalletCount = 1,
                    BeamId = BeamId,
                    BeamPeralte = BeamPeralte,
                });
                design.Bays.Add(bay);
            }

            for (var post = 0; post < 3; post++) design.PostPeraltes.Add(0.0);
            return design;
        }

        /// <summary>
        /// <see cref="Design"/> with F2 split in two loaded tramos, the last one with <paramref name="rest"/> in of room left at 4 in of
        /// holgura horizontal; at 3 in the beam is 2 in shorter and that «medio frente» no longer fits.
        /// </summary>
        private static SelectivePalletDesign Split(double rest)
        {
            var catalog = UiSupport.LoadCatalogSafe();
            var fit = SelectiveSegmentFit.Of(Resolve(Design(), catalog), catalog, new[] { 0 }, 1, new[] { 10.0 }, 2);
            var design = Design();
            design.Bays[1].Segments.Add(new SelectiveSegment { Length = fit.Width - fit.PostOverhead - rest, Loaded = true });
            design.Bays[1].Segments.Add(new SelectiveSegment { Length = 0.0, Loaded = true });
            return design;
        }

        /// <summary>The authored document of the drawing, with the entries of the holguras that are linked.</summary>
        private static SelectivePalletDesignDocument Authored(SelectivePalletDesign? design = null, SelectivePropertyValueDocument? clearance = null,
            SelectivePropertyValueDocument? tolerance = null)
        {
            var document = SelectivePalletDesignDocument.From(design ?? Design(), RackId, RackName);
            if (clearance == null && tolerance == null) return document;

            document.PropertyValues = new Dictionary<string, SelectivePropertyValueDocument>();
            if (clearance != null) document.PropertyValues[ProjectPropertyIds.SelectiveVerticalClearanceToken] = clearance;
            if (tolerance != null) document.PropertyValues[ProjectPropertyIds.SelectivePalletToleranceToken] = tolerance;
            document.SchemaVersion = SelectivePalletDesignDocument.PromotedSchemaVersion;
            return document;
        }

        /// <summary>The authored document with the holgura of that key linked by that entry, the other one literal.</summary>
        private static SelectivePalletDesignDocument AuthoredWith(string key, SelectivePropertyValueDocument entry)
            => key == "tolerance" ? Authored(tolerance: entry) : Authored(clearance: entry);

        private static ProjectVariableDocument Length(string id, string name, double value) => new ProjectVariableDocument
        {
            VariableId = id,
            Name = name,
            Type = VariableType.Length.ToString(),
            Definition = new ProjectVariableDefinitionDocument { Kind = "literal", Value = value },
        };

        /// <summary>The register: X and Y, and the historic «Cero» (0) and «Negativa» (−1): the register admits any finite value (V3 §4.4).</summary>
        private static ProjectVariablesReadResult Register(double x = 5.0, double y = 3.5)
        {
            var document = ProjectVariablesDocument.CreateNew();
            document.Variables = new List<ProjectVariableDocument>
            {
                Length(VarX, "X", x),
                Length(VarY, "Y", y),
                Length(VarZero, "Cero", 0.0),
                Length(VarNegative, "Negativa", -1.0),
            };
            return ProjectVariablesReadResult.Readable(document);
        }

        private static BoundExpression Ref(string variableId) => BoundExpression.Reference(SymbolId.ProjectVariable(variableId));

        /// <summary>The classic opened as RACKEDITAR opens it: the options of the vertical holgura for both, the effective design and the states.</summary>
        private static RackSelectiveWindow Open(SelectivePalletDesignDocument authored, ProjectVariablesReadResult register)
        {
            var open = SelectiveEditorOpen.Resolve(authored, register);
            Assert.True(open.IsOpen, open.Error);

            var options = LinkedPropertyOptions.ForProperty(ProjectPropertyIds.SelectiveVerticalClearance, register);
            Assert.True(options.IsUsable, options.Error);

            var window = SelectiveWindowTestSupport.Open(canInsertInAutoCad: true);
            window.SetProjectVariables(options);
            window.LoadExisting(authored, open.Design, open.LinkedPropertyStates);

            // The fixture is valid against the catalogue (see PalletToleranceEditorTests.Abrir).
            Assert.Equal(BeamId, window.CellBeamBox.SelectedValue);
            Assert.Equal("4.5", window.BeamPeralteCombo.SelectedItem);
            return window;
        }

        /// <summary>Opens the classic, runs <paramref name="body"/> and closes it (the UI suite shares one STA thread).</summary>
        private static T With<T>(SelectivePalletDesignDocument authored, ProjectVariablesReadResult register, Func<RackSelectiveWindow, T> body)
            => StaTestRunner.Run(() =>
            {
                var window = Open(authored, register);
                try
                {
                    return body(window);
                }
                finally
                {
                    window.Close();
                }
            });

        private static LinkedPropertyEditor Editor(RackSelectiveWindow window, string name)
            => EditorWindowTestSupport.Find<LinkedPropertyEditor>(window, editor => editor.Name == name);

        private static string Status(Window window) => ((TextBlock)window.FindName("StatusText")).Text ?? string.Empty;

        /// <summary>«=» opens the list of the field, and the user picks the option of that variable.</summary>
        private static void ChooseInTheList(LinkedPropertyEditor editor, string variableId)
        {
            editor.Box.Text = "=";
            var index = editor.Candidates.Items.Cast<LinkedPropertyOption>().ToList().FindIndex(option => option.VariableId.Value == variableId);
            Assert.True(index >= 0, "La variable " + variableId + " no está en la lista del campo.");
            editor.Candidates.SelectedIndex = index;
            editor.SelectFromList();
        }

        /// <summary>What the classic hands to the Plugin.</summary>
        private sealed record Delivered(
            SelectivePalletDesign Design,
            SelectiveRackSystem System,
            IReadOnlyDictionary<PropertyId, LinkedPropertyEditState> Finals,
            RackCatalog Catalog);

        /// <summary>«Actualizar» (or another button that draws), which must hand a design to the Plugin.</summary>
        private static Delivered Deliver(RackSelectiveWindow window, string button = "UpdateButton")
        {
            EditorWindowTestSupport.ClickNamed(window, button);
            Assert.True(window.InsertRequested, Status(window));
            Assert.NotNull(window.DesignToInsert);
            Assert.NotNull(window.SystemToInsert);
            return new Delivered(window.DesignToInsert, window.SystemToInsert, window.LinkedPropertyFinalStates, window.Session.Catalog);
        }

        /// <summary>The reconciliation of the shared half of the Plugin (<c>ApplySelectiveEdit</c>).</summary>
        private static LinkedPropertyReconciliation Reconcile(SelectivePalletDesignDocument authored, Delivered delivered, ProjectVariablesReadResult register)
            => LinkedPropertyReconciler.Reconcile(authored, delivered.Design, delivered.Finals, register, RackId, RackName);

        private static SelectiveRackSystem Resolve(SelectivePalletDesign design, RackCatalog catalog)
            => new SelectiveGeometryResolver().Resolve(Store.Deserialize(Store.Serialize(SelectivePalletDesignDocument.From(design, null, null)))!.ToDomain(), catalog);

        private static string Json(SelectivePalletDesign design) => Store.Serialize(SelectivePalletDesignDocument.From(design, null, null));

        private static string Json(object value) => System.Text.Json.JsonSerializer.Serialize(value);

        private static double ValueOf(SelectivePalletDesign design, string key) => key == "tolerance" ? design.PalletTolerance : design.VerticalClearance;

        /// <summary>Both links and both frozen literals kept, with the effective of the register (X = 5 above, Y = 3.5 at the sides).</summary>
        private static void AssertKeepsBothLinksAndLiterals(LinkedPropertyReconciliation reconciled)
        {
            Assert.True(reconciled.IsSuccess, reconciled.Error);
            Assert.True(reconciled.Authored.TryGetBinding(Clearance, out var clearance));
            Assert.True(reconciled.Authored.TryGetBinding(Tolerance, out var tolerance));
            Assert.Equal(VariableId.Parse(VarX), clearance);
            Assert.Equal(VariableId.Parse(VarY), tolerance);
            Assert.Equal(ClearanceLiteral, reconciled.Authored.VerticalClearance);
            Assert.Equal(ToleranceLiteral, reconciled.Authored.PalletTolerance);
            Assert.Equal(5.0, reconciled.Effective.VerticalClearance);
            Assert.Equal(3.5, reconciled.Effective.PalletTolerance);
        }

        private static SelectivePalletDesignDocument BothLinked() => Authored(clearance: SelectivePropertyValueDocument.ToProjectVariable(VarX),
            tolerance: SelectivePropertyValueDocument.ToProjectVariable(VarY));

        // ------------------------------------------------------------------ (a) K: as in the base

        [Fact]
        public void OpeningAndSavingWithoutTouchingKeepBothLinkedHolgurasAndTheirLiteralsAsInTheBase()
        {
            var authored = BothLinked();
            var register = Register();

            var (boxes, delivered) = With(authored, register, window =>
                ((Editor(window, "ClearanceEditor").Box.Text, Editor(window, "ToleranceEditor").Box.Text), Deliver(window)));

            Assert.Equal(("=X", "=Y"), boxes);
            Assert.Equal(5.0, delivered.Design.VerticalClearance); // the drawing takes the effective
            Assert.Equal(3.5, delivered.Design.PalletTolerance);
            Assert.Equal(VariableId.Parse(VarX), delivered.Finals[Clearance].Source.VariableId);
            Assert.Equal(VariableId.Parse(VarY), delivered.Finals[Tolerance].Source.VariableId);
            AssertKeepsBothLinksAndLiterals(Reconcile(authored, delivered, register));
        }

        [Fact]
        public void AnotherEditOfTheClassicKeepsBothLinksAndDrawsTheirEffectiveAsInTheBase()
        {
            var authored = BothLinked();
            var register = Register();

            var delivered = With(authored, register, window =>
            {
                EditorWindowTestSupport.SetText(window, "PostPeralteBox", "3.5");
                SelectiveWindowTestSupport.RaiseLostFocus(window, "PostPeralteBox");
                return Deliver(window);
            });

            Assert.Equal(3.5, delivered.Design.PostPeralte);
            var reconciled = Reconcile(authored, delivered, register);
            AssertKeepsBothLinksAndLiterals(reconciled);
            Assert.Equal(3.5, reconciled.Effective.PostPeralte);

            var drawn = SelectiveReconciledSystem.For(delivered.Design, delivered.System, reconciled.Effective, delivered.Catalog, out var error);
            Assert.True(drawn != null, error);
            var expected = Resolve(reconciled.Effective, delivered.Catalog);
            expected.Name = delivered.System.Name;
            Assert.Equal(Json((object)expected), Json((object)drawn!));
        }

        [Fact]
        public void InsertarWithBothHolgurasLinkedCarriesThemAsInTheBase()
        {
            var authored = BothLinked();
            var register = Register();

            var delivered = With(authored, register, window => Deliver(window, "InsertLateralButton"));

            Assert.Equal(5.0, delivered.Design.VerticalClearance);
            Assert.Equal(3.5, delivered.Design.PalletTolerance);
            Assert.True(delivered.Finals[Clearance].IsReference);
            Assert.True(delivered.Finals[Tolerance].IsReference);
            AssertKeepsBothLinksAndLiterals(Reconcile(authored, delivered, register));
        }

        // ------------------------------------------------------------------ (a) C: the domain NonNegative of the shared context

        /// <summary>«=X - 3» with X = 3, or a reference to «Cero»: before, the rack did not open (broken); now it is healthy and drawn with 0.</summary>
        [Theory]
        [InlineData("clearance", "formula")]
        [InlineData("clearance", "reference")]
        [InlineData("tolerance", "formula")]
        [InlineData("tolerance", "reference")]
        public void AFormulaOrAHistoricReferenceThatGivesZeroIsHealthyAndDrawnWithZero(string key, string kind)
        {
            var entry = kind == "formula"
                ? SelectivePropertyValueDocument.FromExpression(BoundExpression.Binary(BoundBinaryOperator.Subtract, Ref(VarX), BoundExpression.Number(3)))
                : SelectivePropertyValueDocument.ToProjectVariable(VarZero);
            var authored = AuthoredWith(key, entry);
            var register = Register(x: 3.0);

            var delivered = With(authored, register, window => Deliver(window));

            Assert.Equal(0.0, ValueOf(delivered.Design, key));
            var final = delivered.Finals[PropertyOf(key)];
            Assert.Equal(kind == "formula", final.IsExpression);
            Assert.Equal(kind == "reference", final.IsReference);

            var reconciled = Reconcile(authored, delivered, register);
            Assert.True(reconciled.IsSuccess, reconciled.Error);
            Assert.True(reconciled.Authored.HasBindingEntry(PropertyOf(key)));
            Assert.Equal(key == "tolerance" ? ToleranceLiteral : ClearanceLiteral,
                key == "tolerance" ? reconciled.Authored.PalletTolerance : reconciled.Authored.VerticalClearance);
            Assert.Equal(0.0, ValueOf(reconciled.Effective, key));

            var drawn = SelectiveReconciledSystem.For(delivered.Design, delivered.System, reconciled.Effective, delivered.Catalog, out var error);
            Assert.True(drawn != null, error);
        }

        /// <summary>«Negativa» (−1) is in the list (the list is not filtered by the domain), and choosing it is refused: nothing changes.</summary>
        [Theory]
        [InlineData("clearance")]
        [InlineData("tolerance")]
        public void AReferenceToAHistoricNegativeVariableIsRefusedWhenChosenInTheList(string key)
        {
            var r = With(Authored(), Register(), window =>
            {
                var editor = Editor(window, EditorName(key));
                var refusals = new List<string>();
                editor.Refused += (_, reason) => refusals.Add(reason);
                var before = editor.FinalState;

                ChooseInTheList(editor, VarNegative);

                return (Before: before, After: editor.FinalState, Refusals: refusals.ToList());
            });

            Assert.Single(r.Refusals);
            Assert.Equal(r.Before, r.After);
            Assert.Equal(LinkedPropertySourceKind.Literal, r.After!.Source.Kind);
        }

        /// <summary>The two sessions of the classic share the options of <c>ForProperty(VerticalClearance)</c>: both admit «=X - 3» with X = 3.</summary>
        [Fact]
        public void TheSharedContextAppliesNonNegativeToBothHolguras()
        {
            var results = With(Authored(), Register(x: 3.0), window =>
            {
                var list = new List<(string Name, LinkedPropertyEditState? State, bool HasEffective, double Effective, List<string> Refusals)>();
                foreach (var name in new[] { "ClearanceEditor", "ToleranceEditor" })
                {
                    var editor = Editor(window, name);
                    var refusals = new List<string>();
                    editor.Refused += (_, reason) => refusals.Add(reason);

                    editor.Box.Text = "=X - 3";
                    editor.CommitByEnterForTest();

                    var hasEffective = editor.Session.TryGetEffectiveValue(out var effective);
                    list.Add((name, editor.FinalState, hasEffective, effective, refusals));
                }

                return list;
            });

            Assert.All(results, result =>
            {
                Assert.True(result.Refusals.Count == 0, result.Name + ": " + string.Join(" | ", result.Refusals));
                Assert.True(result.State!.IsExpression, result.Name);
                Assert.True(result.HasEffective, result.Name);
                Assert.Equal(0.0, result.Effective);
            });
        }

        /// <summary>
        /// X-L02-1: the active write paths of the classic do not go through the guard of the «medios frentes». Linking the holgura horizontal to
        /// Y = 3 in, which leaves the split of F2 with no room, is written, and as its literal 3 would be.
        /// </summary>
        [Fact]
        public void LinkingTheToleranceSoThatAMedioFrenteNoLongerFitsIsWrittenAsItsLiteral()
        {
            var authored = Authored(Split(rest: 0.6));
            var register = Register(y: 3.0);

            var linked = With(authored, register, window =>
            {
                var editor = Editor(window, "ToleranceEditor");
                ChooseInTheList(editor, VarY);
                Assert.True(editor.FinalState!.IsReference, Status(window));
                return Deliver(window);
            });
            var literal = With(authored, register, window =>
            {
                var editor = Editor(window, "ToleranceEditor");
                editor.Box.Text = "3";
                editor.CommitByEnterForTest();
                Assert.Equal(LinkedPropertyEditState.Literal(3.0), editor.FinalState);
                return Deliver(window);
            });

            Assert.Equal(3.0, linked.Design.PalletTolerance);
            Assert.Equal(Json(literal.Design), Json(linked.Design));
            Assert.Equal(VariableId.Parse(VarY), linked.Finals[Tolerance].Source.VariableId);

            var reconciled = Reconcile(authored, linked, register);
            Assert.True(reconciled.IsSuccess, reconciled.Error);
            Assert.True(reconciled.Authored.TryGetBinding(Tolerance, out var bound));
            Assert.Equal(VariableId.Parse(VarY), bound);
            Assert.Equal(ToleranceLiteral, reconciled.Authored.PalletTolerance);
            Assert.Equal(3.0, reconciled.Effective.PalletTolerance);
        }

        // ------------------------------------------------------------------ (c) K: the classic without a projection of variables

        /// <summary>
        /// The window as RACKSELECTIVO, the new design of the classic menu and the classic opening of the library build it: no
        /// <c>SetProjectVariables</c>, sessions without accreditation. A literal 0 is admitted, «=0» is refused by the authoring, and
        /// <c>TryStage</c> gives Ready and <c>ApplyStaged</c> applies, as today.
        /// </summary>
        [Theory]
        [InlineData("clearance")]
        [InlineData("tolerance")]
        public void WithoutAProjectionOfVariablesTheClassicAdmitsALiteralZeroRefusesEqualsZeroAndStagesAsToday(string key)
        {
            var r = StaTestRunner.Run(() =>
            {
                var window = SelectiveWindowTestSupport.Open(canInsertInAutoCad: true);
                try
                {
                    var editor = Editor(window, EditorName(key));
                    var refusals = new List<string>();
                    editor.Refused += (_, reason) => refusals.Add(reason);
                    var opened = editor.FinalState;

                    editor.Box.Text = "=0";
                    editor.CommitByEnterForTest();
                    var afterFormula = editor.FinalState;
                    var refusedFormula = refusals.Count;

                    editor.Box.Text = "0";
                    editor.CommitByEnterForTest();
                    var afterZero = editor.FinalState;

                    editor.Box.Text = "7";
                    var staged = editor.TryStage(out var stageError);
                    var beforeApply = editor.FinalState;
                    editor.ApplyStaged();

                    return (Opened: opened, AfterFormula: afterFormula, RefusedFormula: refusedFormula, AfterZero: afterZero, Staged: staged,
                        StageError: stageError, BeforeApply: beforeApply, Applied: editor.FinalState, Refusals: refusals.Count);
                }
                finally
                {
                    window.Close();
                }
            });

            Assert.Equal(1, r.RefusedFormula);
            Assert.Equal(r.Opened, r.AfterFormula);
            Assert.Equal(LinkedPropertyEditState.Literal(0.0), r.AfterZero);
            Assert.True(r.Staged, r.StageError);
            Assert.Null(r.StageError);
            Assert.Equal(LinkedPropertyEditState.Literal(0.0), r.BeforeApply);
            Assert.Equal(LinkedPropertyEditState.Literal(7.0), r.Applied);
            Assert.Equal(1, r.Refusals);
        }
    }
}
