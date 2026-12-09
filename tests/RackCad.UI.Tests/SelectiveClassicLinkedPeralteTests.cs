#nullable enable
using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text.Json;
using System.Windows;
using System.Windows.Controls;
using RackCad.Application.Catalogs;
using RackCad.Application.Persistence;
using RackCad.Application.ProjectVariables;
using RackCad.Application.Systems.Selective;
using RackCad.Application.Systems.Shared;
using RackCad.Application.VentanaRackCad;
using RackCad.Domain.Systems.Selective;
using RackCad.UI.Controls;
using RackCad.UI.Systems.Selective;
using Xunit;

namespace RackCad.UI.Tests
{
    /// <summary>
    /// I-74 (Proposal V5 §7, CD-I74-01): the classic Selectivo editor with the post peralte of the rack bound to a project variable. The
    /// classic is not touched and gains no function: it declares only the two holguras, shows the effective peralte in its box with three
    /// decimals (<c>R(e)</c>, «0.###») and hands that value back in the design it builds. What it delivers goes through the real paths of the
    /// shared half of the Plugin: <see cref="LinkedPropertyReconciler.Reconcile"/> with the final states of the window, and the system to draw
    /// derived again from the reconciled effective with <see cref="SelectiveReconciledSystem.For"/> (§7.3). The rack: e = 3.14159 in the
    /// variable, a frozen literal of 3 in the drawing, and the box reads 3.142.
    /// <para>
    /// No <c>Trait Legacy</c>: these tests protect persistence and reconciliation (I-74 map, header of the new classes).
    /// </para>
    /// </summary>
    public sealed class SelectiveClassicLinkedPeralteTests
    {
        private const string RackId = "6d0f3a2b-8c41-4e97-a5b3-2f7e19c0d845";
        private const string RackName = "Selectivo A";
        private const string PeralteVar = "4b7e2d19-35a8-4c6f-9e02-71d8a3f5c6b0";
        private const double Effective = 3.14159; // e
        private const double Box = 3.142;         // R(e): the box of the classic, «0.###»
        private const double Literal = 3.0;       // the literal frozen in the drawing

        // Real ids of the product catalogue (see PalletToleranceEditorTests): a beam or a peralte outside its lists leaves the cell editor
        // invalid, and «Actualizar» would end in a modal MessageBox.
        private const string PostId = "POSTE_OMEGA_ATORNILLABLE_CON_TROQUEL_GOTA_DE_AGUA";
        private const string BeamId = "LARGUERO_ESCALON_CAL14_3_REMACHES";
        private const double BeamPeralte = 4.5;

        private static readonly SelectivePalletDesignStore Store = new SelectivePalletDesignStore();

        private static PropertyId Peralte => ProjectPropertyIds.SelectivePostPeralte;

        // ------------------------------------------------------------------ fixture

        /// <summary>A formed Selectivo of two fronts (posts P1..P3, every one inheriting the peralte of the rack).</summary>
        private static SelectivePalletDesign Design()
        {
            var design = new SelectivePalletDesign
            {
                PostId = PostId,
                PostPeralte = Literal,
                PalletTolerance = 4.0,
                VerticalClearance = 6.0,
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

        /// <summary>The authored document of the drawing: the post peralte frozen at 3 and governed by the variable.</summary>
        private static SelectivePalletDesignDocument Authored()
        {
            var document = SelectivePalletDesignDocument.From(Design(), RackId, RackName);
            document.PropertyValues = new Dictionary<string, SelectivePropertyValueDocument>
            {
                [ProjectPropertyIds.SelectivePostPeralteToken] = SelectivePropertyValueDocument.ToProjectVariable(PeralteVar),
            };
            document.SchemaVersion = SelectivePalletDesignDocument.PromotedSchemaVersion;
            return document;
        }

        /// <summary>The register: the variable of the peralte is worth <paramref name="value"/>.</summary>
        private static ProjectVariablesReadResult Register(double value = Effective)
        {
            var document = ProjectVariablesDocument.CreateNew();
            document.Variables = new List<ProjectVariableDocument>
            {
                new ProjectVariableDocument
                {
                    VariableId = PeralteVar,
                    Name = "Peralte General",
                    Type = VariableType.Length.ToString(),
                    Definition = new ProjectVariableDefinitionDocument { Kind = "literal", Value = value },
                },
            };
            return ProjectVariablesReadResult.Readable(document);
        }

        /// <summary>The classic opened as RACKEDITAR opens it: the options of the holgura, the effective design and the states of the authored.</summary>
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

        /// <summary>As <see cref="With{T}"/>, with the classic shown off screen: the configurator of «Personalizar» takes it as its owner.</summary>
        private static T WithShown<T>(SelectivePalletDesignDocument authored, ProjectVariablesReadResult register, Func<RackSelectiveWindow, T> body)
            => StaTestRunner.Run(() =>
            {
                var window = Open(authored, register);
                window.WindowStartupLocation = WindowStartupLocation.Manual;
                window.ShowInTaskbar = false;
                window.ShowActivated = false;
                window.Left = -10000;
                window.Top = -10000;
                window.Show();
                try
                {
                    return body(window);
                }
                finally
                {
                    if (window.IsVisible) window.Close();
                }
            });

        private static string Status(Window window) => ((TextBlock)window.FindName("StatusText")).Text ?? string.Empty;

        private static void TypeInTheBox(RackSelectiveWindow window, string text)
        {
            EditorWindowTestSupport.SetText(window, "PostPeralteBox", text);
            SelectiveWindowTestSupport.RaiseLostFocus(window, "PostPeralteBox");
        }

        /// <summary>«Actualizar», which must hand a design to the Plugin.</summary>
        private static void Update(RackSelectiveWindow window)
        {
            EditorWindowTestSupport.ClickNamed(window, "UpdateButton");
            Assert.True(window.InsertRequested, Status(window));
        }

        /// <summary>
        /// «Personalizar» on post <paramref name="post"/> (zero-based), editing another attribute of the cabecera in the configurator (its
        /// panel clear), so it is a real edit and not a cancel. Answers the peralte the configurator was seeded with.
        /// </summary>
        private static double Customize(RackSelectiveWindow window, int post)
        {
            double? seed = null;
            window.HeaderConfiguratorPresenter = configurator =>
            {
                seed = configurator.ViewModel.Configuration.PostPeralte;
                configurator.ViewModel.Configuration.PanelClear = 40.0;
                configurator.Close();
            };

            ((ComboBox)window.FindName("PostSelectBox")).SelectedIndex = post;
            using (SelectiveCabeceraHeightPrompt.Substitute(_ => true))
            {
                EditorWindowTestSupport.ClickNamed(window, "CustomizePostButton");
            }

            Assert.True(seed.HasValue, "«Personalizar» no abrió el configurador.");
            Assert.IsType<HeaderBatchOutcome<SelectiveHeaderAddress>.Committed>(window.LastHeaderBatchOutcome);
            return seed!.Value;
        }

        /// <summary>What the classic hands to the Plugin after «Actualizar».</summary>
        private sealed record Delivered(
            SelectivePalletDesign Design,
            SelectiveRackSystem System,
            IReadOnlyDictionary<PropertyId, LinkedPropertyEditState> Finals,
            RackCatalog Catalog);

        private static Delivered Deliver(RackSelectiveWindow window)
        {
            Update(window);
            Assert.NotNull(window.DesignToInsert);
            Assert.NotNull(window.SystemToInsert);
            return new Delivered(window.DesignToInsert, window.SystemToInsert, window.LinkedPropertyFinalStates, window.Session.Catalog);
        }

        /// <summary>The reconciliation of the shared half of the Plugin (<c>ApplySelectiveEdit</c>): saved, design, final states, register, id, name.</summary>
        private static LinkedPropertyReconciliation Reconcile(SelectivePalletDesignDocument authored, Delivered delivered, ProjectVariablesReadResult register)
            => LinkedPropertyReconciler.Reconcile(authored, delivered.Design, delivered.Finals, register, RackId, RackName);

        private static void AssertKeepsTheLinkAndTheLiteral(LinkedPropertyReconciliation reconciled)
        {
            Assert.True(reconciled.IsSuccess, reconciled.Error);
            Assert.True(reconciled.Authored.TryGetBinding(Peralte, out var bound));
            Assert.Equal(PeralteVar, bound.Value);
            Assert.Equal(Literal, reconciled.Authored.PostPeralte);
            Assert.Equal(Effective, reconciled.Effective.PostPeralte);
        }

        private static SelectiveRackSystem Resolve(SelectivePalletDesign design, RackCatalog catalog)
            => new SelectiveGeometryResolver().Resolve(Store.Deserialize(Store.Serialize(SelectivePalletDesignDocument.From(design, null, null)))!.ToDomain(), catalog);

        private static string Json(object value) => JsonSerializer.Serialize(value);

        // ------------------------------------------------------------------ P-25 (C*, I-15): saving without touching

        /// <summary>
        /// P-25. The box shows the effective with three decimals; «Actualizar» without touching it hands R(e) for the undeclared peralte, and
        /// the reconciliation keeps the link and the frozen literal, with the effective e.
        /// </summary>
        [Fact]
        public void SavingWithoutTouchingTheBoxKeepsTheLinkAndTheLiteralAndTheBoxShowsTheEffectiveWithThreeDecimals()
        {
            var authored = Authored();
            var register = Register();

            var (box, delivered) = With(authored, register, window => (window.PostPeralteBox.Text, Deliver(window)));

            Assert.Equal("3.142", box);
            Assert.Equal(Box, delivered.Design.PostPeralte);

            // The classic declares the two holguras and nothing else.
            Assert.Equal(2, delivered.Finals.Count);
            Assert.False(delivered.Finals.ContainsKey(Peralte));

            AssertKeepsTheLinkAndTheLiteral(Reconcile(authored, delivered, register));
        }

        // ------------------------------------------------------------------ P-26 (C*, I-15): incompatible value, e and R(e)

        /// <summary>
        /// P-26. A value in the box that is neither e nor R(e) refuses the WHOLE write: no document and no effective, also for the holgura that
        /// was edited legitimately next to it, and the reason names the peralte and sends to the RackCad window.
        /// </summary>
        [Fact]
        public void AnIncompatibleValueInTheBoxRefusesTheWholeWriteWithAReasonThatPointsToTheWindow()
        {
            var authored = Authored();
            var register = Register();

            var delivered = With(authored, register, window =>
            {
                TypeInTheBox(window, "3.5");
                EditorWindowTestSupport.Find<LinkedPropertyEditor>(window, editor => editor.Name == "ToleranceEditor").Box.Text = "3.75";
                return Deliver(window);
            });

            Assert.Equal(3.5, delivered.Design.PostPeralte);
            Assert.Equal(3.75, delivered.Design.PalletTolerance);

            var reconciled = Reconcile(authored, delivered, register);

            Assert.False(reconciled.IsSuccess);
            Assert.Null(reconciled.Authored);
            Assert.Null(reconciled.Effective);
            Assert.StartsWith("El peralte del poste", reconciled.Error, StringComparison.Ordinal);
            Assert.Contains("3.5", reconciled.Error, StringComparison.Ordinal);
            Assert.Contains("3.14159", reconciled.Error, StringComparison.Ordinal);
            Assert.EndsWith("edita el rack en la ventana RackCad.", reconciled.Error, StringComparison.Ordinal);
        }

        /// <summary>P-26 (control). The exact effective and the value of the box are both accepted, and the link and the literal are kept.</summary>
        [Theory]
        [InlineData("3.14159")]
        [InlineData("3.142")]
        public void TheExactEffectiveOrTheValueOfTheBoxIsAcceptedAndKeepsTheLink(string typed)
        {
            var authored = Authored();
            var register = Register();

            var delivered = With(authored, register, window =>
            {
                TypeInTheBox(window, typed);
                return Deliver(window);
            });

            Assert.Equal(double.Parse(typed, CultureInfo.InvariantCulture), delivered.Design.PostPeralte);
            AssertKeepsTheLinkAndTheLiteral(Reconcile(authored, delivered, register));
        }

        // ------------------------------------------------------------------ P-38 (K, I-15): E-1

        /// <summary>
        /// P-38, E-1 (accepted by the Coordinator). An effective below half a thousandth shows «0» in the box, and the classic refuses with its
        /// own validation before reconciling: «Peralte de poste inválido.», nothing handed to the Plugin, and the document keeps its link and
        /// its literal.
        /// </summary>
        [Fact]
        public void AnEffectiveBelowHalfAThousandthShowsZeroAndTheClassicRefusesBeforeReconciling()
        {
            const double tiny = 0.0004; // 0 < e and format(e, "0.###") = "0"
            var authored = Authored();
            var before = Store.Serialize(authored);

            var r = With(authored, Register(tiny), window =>
            {
                var box = window.PostPeralteBox.Text;
                EditorWindowTestSupport.ClickNamed(window, "UpdateButton");
                var built = window.BuildDesignForTest(out var error);
                return (Box: box, Requested: window.InsertRequested, Design: window.DesignToInsert, Status: Status(window), Built: built, Error: error);
            });

            Assert.Equal("0", r.Box);
            Assert.False(r.Requested);
            Assert.Null(r.Design);
            Assert.Equal("Peralte de poste inválido.", r.Status);
            Assert.Null(r.Built);
            Assert.Equal("Peralte de poste inválido.", r.Error);

            // Nothing reached the reconciler: the link and the literal are as they were.
            Assert.Equal(before, Store.Serialize(authored));
            Assert.True(authored.TryGetBinding(Peralte, out _));
            Assert.Equal(Literal, authored.PostPeralte);
        }

        // ------------------------------------------------------------------ P-44 (K, I-10): the library artifact of the classic, X-1

        /// <summary>
        /// P-44, X-1 (accepted by the Coordinator). «Guardar en biblioteca» of the classic composes its design from the box and exports it with
        /// <see cref="SelectiveLibraryExport.FromEffective"/>: the artifact carries R(e) = 3.142, not e, and no link.
        /// </summary>
        [Fact]
        public void TheLibraryArtifactOfTheClassicCarriesTheValueOfTheBox()
        {
            var design = With(Authored(), Register(), window =>
            {
                var built = window.BuildDesignForTest(out var error);
                Assert.True(built != null, error);
                return built!;
            });

            var artifact = SelectiveLibraryExport.FromEffective(design, RackId, RackName);

            Assert.Equal(Box, artifact.PostPeralte);
            Assert.False(artifact.HasPropertyValues);

            var store = new RackProjectStore();
            var json = store.Serialize(RackProject.ForSelectiveRack(artifact));
            var read = store.Deserialize(json).SelectiveRack;

            Assert.Equal(Box, read.PostPeralte);
            Assert.False(read.HasPropertyValues);
            Assert.DoesNotContain("3.14159", json, StringComparison.Ordinal);
            Assert.DoesNotContain(PeralteVar, json, StringComparison.Ordinal);
            Assert.DoesNotContain(ProjectPropertyIds.SelectivePostPeralteToken, json, StringComparison.Ordinal);
        }

        /// <summary>P-44, guard of X-1: <c>SaveToLibrary_Click</c> still composes <c>BuildDesign</c> → <c>FromEffective</c>, once each and in that order.</summary>
        [Fact]
        public void SaveToLibraryOfTheClassicStillComposesBuildDesignThenFromEffective()
        {
            var body = BodyOf(WindowSource(), "private void SaveToLibrary_Click(");

            var build = body.IndexOf("var design = BuildDesign(out var error);", StringComparison.Ordinal);
            var export = body.IndexOf("var document = SelectiveLibraryExport.FromEffective(design, id, name);", StringComparison.Ordinal);

            Assert.True(build >= 0, "SaveToLibrary_Click ya no compone el diseño con BuildDesign.");
            Assert.True(export > build, "SaveToLibrary_Click ya no exporta con FromEffective después de BuildDesign.");
            Assert.Equal(1, Occurrences(body, "BuildDesign("));
            Assert.Equal(1, Occurrences(body, "FromEffective("));
            Assert.DoesNotContain("Materialize", body, StringComparison.Ordinal);
            Assert.DoesNotContain("PropertyValues", body, StringComparison.Ordinal);
        }

        private static string WindowSource()
        {
            var dir = new DirectoryInfo(AppContext.BaseDirectory);
            while (dir != null && !File.Exists(Path.Combine(dir.FullName, "RackCad.sln"))) dir = dir.Parent;
            Assert.True(dir != null, "No se localizo la raiz del repo (RackCad.sln).");
            return File.ReadAllText(Path.Combine(dir!.FullName, "src", "RackCad.UI", "Systems", "Selective", "RackSelectiveWindow.xaml.cs"));
        }

        /// <summary>The body of the member whose declaration starts with <paramref name="signature"/>, by brace matching.</summary>
        private static string BodyOf(string source, string signature)
        {
            var start = source.IndexOf(signature, StringComparison.Ordinal);
            Assert.True(start >= 0, "No se encontro '" + signature + "' en RackSelectiveWindow.xaml.cs.");
            var open = source.IndexOf('{', start);
            var depth = 0;
            for (var i = open; i < source.Length; i++)
            {
                if (source[i] == '{') depth++;
                else if (source[i] == '}' && --depth == 0) return source.Substring(start, i - start + 1);
            }

            return source.Substring(start);
        }

        private static int Occurrences(string text, string token)
        {
            var count = 0;
            for (var at = text.IndexOf(token, StringComparison.Ordinal); at >= 0; at = text.IndexOf(token, at + token.Length, StringComparison.Ordinal)) count++;
            return count;
        }

        // ------------------------------------------------------------------ P-47 (K, I-03) and P-47b (C*, I-03, I-09): S-02

        /// <summary>
        /// P-47, limit S-02 of §7.5. Customizing the cabecera of a post that inherits (P2), editing another attribute in the configurator: the
        /// configurator is seeded with the value of the box, R(e) = 3.142, and since the system of the classic is built from the same box the
        /// post keeps inheriting (<c>PostPeraltes[1]</c> = 0).
        /// </summary>
        [Fact]
        public void CustomizingTheCabeceraOfAnInheritingPostSeedsTheValueOfTheBoxAndThePostKeepsInheriting()
        {
            var r = WithShown(Authored(), Register(), window =>
            {
                var seed = Customize(window, post: 1);
                var design = window.BuildDesignForTest(out var error);
                return (Seed: seed, Custom: window.EditorState.CabeceraAt(0, 1), Own: window.EditorState.PostPeraltes.ToList(), Design: design, Error: error);
            });

            Assert.Equal(Box, r.Seed);
            Assert.NotNull(r.Custom);
            Assert.Equal(40.0, r.Custom!.PanelClear);
            Assert.Equal(Box, r.Custom.PostPeralte);
            Assert.Equal(0.0, r.Own[1]);

            Assert.True(r.Design != null, r.Error);
            Assert.Equal(Box, r.Design!.PostPeralte);
            Assert.NotNull(r.Design.PostCabeceras[1]);
            Assert.Equal(0.0, r.Design.PostPeraltes[1]);
        }

        /// <summary>
        /// P-47b. The same scenario written by «Actualizar»: the reconciliation keeps the link and the frozen literal, and the system derived
        /// again from the reconciled effective (§7.3) draws that post with e = 3.14159, in the system and in the peralte per post the frontal
        /// reads. Without the derivation it would be the 3.142 of the box.
        /// </summary>
        [Fact]
        public void AfterCustomizingTheCabeceraTheWriteKeepsTheLinkAndThatPostIsDrawnWithTheFullEffective()
        {
            var authored = Authored();
            var register = Register();

            var delivered = WithShown(authored, register, window =>
            {
                Customize(window, post: 1);
                return Deliver(window);
            });

            // What the classic hands over: the box as the peralte of the rack, the custom cabecera of P2, and P2 inheriting.
            Assert.Equal(Box, delivered.Design.PostPeralte);
            Assert.NotNull(delivered.Design.PostCabeceras[1]);
            Assert.Equal(0.0, delivered.Design.PostPeraltes[1]);
            Assert.Equal(Box, SelectivePostGeometry.PostPeralteAt(delivered.System, 1));

            var reconciled = Reconcile(authored, delivered, register);
            AssertKeepsTheLinkAndTheLiteral(reconciled);

            var drawn = SelectiveReconciledSystem.For(delivered.Design, delivered.System, reconciled.Effective, delivered.Catalog, out var error);

            Assert.True(drawn != null, error);
            Assert.Null(error);
            Assert.Equal(Effective, drawn!.PostPeralte);
            Assert.Equal(Effective, SelectivePostGeometry.PostPeralteAt(drawn, 1));
            Assert.Equal(Effective, SelectivePostGeometry.PostPeralteAt(SelectiveDepthLayout.FondoSystemView(drawn, 0), 1));
        }

        // ------------------------------------------------------------------ P-37 (C, I-09): another legitimate edit

        /// <summary>
        /// P-37 (assignment of the map, D-08). Another legitimate edit of the classic (the horizontal tolerance, a holgura it declares) with the
        /// peralte bound to e ≠ R(e): the system drawn carries the full e, and the drawing is the reconciled effective and so is its BOM.
        /// </summary>
        [Fact]
        public void AnotherLegitimateEditOfTheClassicIsDrawnWithTheFullEffectiveOfTheLinkedPeralte()
        {
            var authored = Authored();
            var register = Register();

            var delivered = With(authored, register, window =>
            {
                EditorWindowTestSupport.Find<LinkedPropertyEditor>(window, editor => editor.Name == "ToleranceEditor").Box.Text = "3.5";
                return Deliver(window);
            });

            Assert.Equal(3.5, delivered.Design.PalletTolerance);
            Assert.Equal(Box, delivered.Design.PostPeralte);
            Assert.Equal(Box, delivered.System.PostPeralte);

            var reconciled = Reconcile(authored, delivered, register);
            AssertKeepsTheLinkAndTheLiteral(reconciled);
            Assert.Equal(3.5, reconciled.Authored.PalletTolerance);
            Assert.Equal(3.5, reconciled.Effective.PalletTolerance);

            var drawn = SelectiveReconciledSystem.For(delivered.Design, delivered.System, reconciled.Effective, delivered.Catalog, out var error);

            Assert.True(drawn != null, error);
            Assert.Null(error);
            Assert.Equal(Effective, drawn!.PostPeralte);
            Assert.All(Enumerable.Range(0, delivered.Design.Bays.Count + 1), post => Assert.Equal(Effective, SelectivePostGeometry.PostPeralteAt(drawn, post)));

            // The drawing IS the reconciled effective, and its BOM is the BOM of the reconciled effective.
            var expected = Resolve(reconciled.Effective, delivered.Catalog);
            expected.Name = delivered.System.Name;
            Assert.Equal(Json(expected), Json(drawn));
            Assert.Equal(Json(SelectiveBomBuilder.Build(expected, delivered.Catalog)), Json(SelectiveBomBuilder.Build(drawn, delivered.Catalog)));
        }
    }
}
