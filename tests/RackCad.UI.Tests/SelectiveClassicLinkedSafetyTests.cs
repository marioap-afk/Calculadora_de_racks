#nullable enable
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text.RegularExpressions;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Interop;
using RackCad.Application.Catalogs;
using RackCad.Application.Persistence;
using RackCad.Application.ProjectVariables;
using RackCad.Application.Systems.Selective;
using RackCad.Domain.Systems.Selective;
using RackCad.UI.Systems.Selective;
using Xunit;

namespace RackCad.UI.Tests
{
    /// <summary>
    /// I-74 Lote 03 (P-L03-27 and the classic half of P-L03-33; Proposal V3 §7): the classic Selectivo editor with the measures of the tope and
    /// of the desviador governed by project variables. The classic is not touched: it opens with the effectives, declares none of the three
    /// and hands them back in the design it builds. What it delivers goes through the real paths of RACKEDITAR: the opening and the
    /// reconciliation, both with the products.
    /// <para>
    /// The window, its dialog «Elementos de seguridad» and the two grids are the real ones, and none is shown: a window may own another once
    /// it has its handle, so nothing takes the focus.
    /// </para>
    /// </summary>
    public sealed class SelectiveClassicLinkedSafetyTests
    {
        private const string RackId = "2c9b1e74-5f0a-4d3b-8a67-91e4c0d7b528";
        private const string RackName = "Selectivo A";

        private const string SaqueToken = "selective.safety.topeSaque";
        private const string LengthToken = "selective.safety.desviadorLongitud";
        private const string FirstToken = "selective.safety.desviadorPrimerNivel";

        private const string Tope = "LARGUERO_ESCALON_TOPE_DE_3";
        private const string OtherTope = "POSTE_3_1_5_8_TOPE";
        private const string Desviador = "DESVIADOR_A_3";
        private const string OtherDesviador = "DESVIADOR_L_3";

        /// <summary>The variable of each measure.</summary>
        private static readonly IReadOnlyDictionary<string, string> Variables = new Dictionary<string, string>
        {
            [SaqueToken] = "0f6a7c31-92d4-4b1e-a5c8-3e70d9b2f416",
            [LengthToken] = "5d21e8f9-07b3-4c6a-9e14-b8f3a260c7d5",
            [FirstToken] = "a83c4b60-e175-4f92-8d0b-64c1f7e93a2d",
        };

        /// <summary>The three measures; null in the document is an empty literal.</summary>
        private sealed record Measures(double? Saque, double? Length, double? First);

        private static readonly Measures Usual = new(6.0, 20.0, 24.0);
        private static readonly Measures UsualFrozen = new(5.0, 22.0, 26.0);

        private static RackCatalog Catalog => UiSupport.LoadCatalogSafe();

        private static SelectiveLinkedContext Context => SelectiveLinkedContext.Of(Catalog);

        // ------------------------------------------------------------------ fixture

        /// <summary>
        /// A drawn Selectivo of two fronts with a tope and a desviador. Its ids are real ones (see <see cref="SelectiveClassicLinkedPeralteTests"/>):
        /// a beam or a peralte outside its lists would end «Actualizar» in a modal message.
        /// </summary>
        private static SelectivePalletDesignDocument Drawn(Measures frozen, params string[] linked)
        {
            var design = new SelectivePalletDesign
            {
                PostId = "POSTE_OMEGA_ATORNILLABLE_CON_TROQUEL_GOTA_DE_AGUA",
                PostPeralte = 3.0,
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
                    BeamId = "LARGUERO_ESCALON_CAL14_3_REMACHES",
                    BeamPeralte = 4.5,
                });
                design.Bays.Add(bay);
            }

            for (var post = 0; post < 3; post++) design.PostPeraltes.Add(0.0);
            design.SafetySelections.Add(new SelectiveSafetySelection { ElementId = Tope, Quantity = 1, Side = SafetySide.Both });
            design.SafetySelections.Add(new SelectiveSafetySelection { ElementId = Desviador, Quantity = 1, Side = SafetySide.Both });

            var document = SelectivePalletDesignDocument.From(design, RackId, RackName);
            document.SafetySelections.Single(selection => selection.ElementId == Tope).TopeSaque = frozen.Saque;
            var desviador = document.SafetySelections.Single(selection => selection.ElementId == Desviador);
            (desviador.DesviadorLongitud, desviador.DesviadorPrimerNivelAltura) = (frozen.Length, frozen.First);
            if (linked.Length == 0) return document;

            document.PropertyValues = linked.ToDictionary(token => token, token => SelectivePropertyValueDocument.ToProjectVariable(Variables[token]));
            document.SchemaVersion = SelectivePalletDesignDocument.PromotedSchemaVersion;
            return document;
        }

        private static SelectivePalletDesignDocument DrawnWithTheThree(Measures? frozen = null) => Drawn(frozen ?? UsualFrozen, SaqueToken, LengthToken, FirstToken);

        private static ProjectVariablesReadResult Register(Measures? measures = null)
        {
            measures ??= Usual;
            ProjectVariableDocument Variable(string token, string name, double? value) => new()
            {
                VariableId = Variables[token],
                Name = name,
                Type = VariableType.Length.ToString(),
                Definition = new ProjectVariableDefinitionDocument { Kind = "literal", Value = value!.Value },
            };
            var document = ProjectVariablesDocument.CreateNew();
            document.Variables = new List<ProjectVariableDocument>
            {
                Variable(SaqueToken, "Saque", measures.Saque),
                Variable(LengthToken, "Longitud", measures.Length),
                Variable(FirstToken, "Primer nivel", measures.First),
            };
            return ProjectVariablesReadResult.Readable(document);
        }

        private static Measures? Of(SelectivePalletDesignDocument? document)
            => document == null ? null : new Measures(
                document.SafetySelections.SingleOrDefault(selection => selection.ElementId is Tope or OtherTope)?.TopeSaque,
                document.SafetySelections.SingleOrDefault(selection => selection.ElementId is Desviador or OtherDesviador)?.DesviadorLongitud,
                document.SafetySelections.SingleOrDefault(selection => selection.ElementId is Desviador or OtherDesviador)?.DesviadorPrimerNivelAltura);

        private static Measures? Of(SelectivePalletDesign? design)
            => design == null ? null : new Measures(
                design.SafetySelections.SingleOrDefault(selection => selection.ElementId is Tope or OtherTope)?.TopeSaque,
                design.SafetySelections.SingleOrDefault(selection => selection.ElementId is Desviador or OtherDesviador)?.DesviadorLongitud,
                design.SafetySelections.SingleOrDefault(selection => selection.ElementId is Desviador or OtherDesviador)?.DesviadorPrimerNivelAltura);

        // ------------------------------------------------------------------ the classic, as the user drives it

        /// <summary>
        /// Opens <paramref name="drawn"/> as RACKEDITAR does, accepts «Elementos de seguridad…» after <paramref name="gesture"/> and presses
        /// «Actualizar»; then, the reconciliation of the Plugin with what the window hands over.
        /// </summary>
        private static LinkedPropertyReconciliation Edit(SelectivePalletDesignDocument drawn, ProjectVariablesReadResult register, Action<SelectiveSafetyWindow> gesture)
            => StaTestRunner.Run(() =>
            {
                var open = SelectiveEditorOpen.Resolve(drawn, register, Context);
                Assert.True(open.IsOpen, open.Error);
                var options = LinkedPropertyOptions.ForProperty(ProjectPropertyIds.SelectiveVerticalClearance, register);
                Assert.True(options.IsUsable, options.Error);

                var window = SelectiveWindowTestSupport.Open(canInsertInAutoCad: true);
                try
                {
                    window.SetProjectVariables(options);
                    window.LoadExisting(drawn, open.Design, open.LinkedPropertyStates);

                    var accepted = false;
                    window.SafetyWindowDialog = dialog =>
                    {
                        Handle(dialog);
                        try
                        {
                            gesture(dialog);
                            dialog.BuildResultForTest();
                            return accepted = true;
                        }
                        finally
                        {
                            dialog.Close();
                        }
                    };
                    Handle(window);
                    EditorWindowTestSupport.ClickNamed(window, "SafetyButton");
                    Assert.True(accepted, Status(window));

                    EditorWindowTestSupport.ClickNamed(window, "UpdateButton");
                    Assert.True(window.InsertRequested, Status(window));
                    return LinkedPropertyReconciler.Reconcile(drawn, window.DesignToInsert, window.LinkedPropertyFinalStates, register, RackId, RackName, Context);
                }
                finally
                {
                    window.Close();
                }
            });

        private static void Handle(Window window) => new WindowInteropHelper(window).EnsureHandle();

        private static string Status(Window window) => ((TextBlock)window.FindName("StatusText")).Text ?? string.Empty;

        /// <summary>«Configurar…» of the tope and of the desviador, accepted; with a token, <paramref name="typed"/> goes in its box first.</summary>
        private static void AcceptTheGrids(SelectiveSafetyWindow dialog, Measures shown, string? token = null, double typed = 0.0)
        {
            void Type(DependencyObject grid, string measure, double? value)
            {
                // The box shows the whole effective: that is why accepting without touching changes nothing.
                var box = SafetyDialogTestSupport.Descendants(grid).OfType<TextBox>().Single(one => one.Text == value!.Value.ToString(CultureInfo.InvariantCulture));
                if (measure == token) box.Text = typed.ToString(CultureInfo.InvariantCulture);
            }

            var opened = 0;
            dialog.TopeDialog = grid =>
            {
                try
                {
                    opened++;
                    Type(grid, SaqueToken, shown.Saque);
                    var built = grid.BuildResult();
                    Assert.NotNull(built);
                    // Its «Aceptar», without the DialogResult, which only exists under ShowDialog (see SelectiveTopeSideEditTopeChainTests).
                    typeof(SafetyTopeGridWindow).GetProperty(nameof(SafetyTopeGridWindow.Result))!.GetSetMethod(nonPublic: true)!.Invoke(grid, new object[] { built! });
                    return true;
                }
                finally
                {
                    grid.Close();
                }
            };
            dialog.DesviadorDialog = grid =>
            {
                try
                {
                    opened++;
                    Type(grid, LengthToken, shown.Length);
                    Type(grid, FirstToken, shown.First);
                    return grid.BuildResult();
                }
                finally
                {
                    grid.Close();
                }
            };
            Configure(dialog, "Tope trasero:");
            Configure(dialog, "Desviador:");
            Assert.Equal(2, opened);
        }

        private static void Configure(SelectiveSafetyWindow dialog, string tip)
        {
            var button = SafetyDialogTestSupport.Descendants(dialog).OfType<Button>().Single(one => (one.ToolTip as string ?? string.Empty).StartsWith(tip, StringComparison.Ordinal));
            button.RaiseEvent(new RoutedEventArgs(ButtonBase.ClickEvent, button));
        }

        /// <summary>The list of the variants where <paramref name="id"/> is, with <paramref name="chosen"/> picked; null is «Ninguno».</summary>
        private static void Choose(SelectiveSafetyWindow dialog, string id, string? chosen)
        {
            var list = SafetyDialogTestSupport.Descendants(dialog).OfType<ComboBox>().Single(combo => combo.Items.OfType<CatalogOption>().Any(option => option.Id == id));
            list.SelectedItem = list.Items.OfType<CatalogOption>().Single(option => option.Id == chosen);
        }

        private static void AssertKeepsTheLinksAndTheLiterals(LinkedPropertyReconciliation written, Measures frozen, Measures effective)
        {
            Assert.True(written.IsSuccess, written.Error);
            Assert.Equal(Variables.OrderBy(pair => pair.Key), written.Authored.PropertyValues.ToDictionary(pair => pair.Key, pair => pair.Value.VariableId).OrderBy(pair => pair.Key));
            Assert.Equal(frozen, Of(written.Authored));
            Assert.Equal(effective, Of(written.Effective));
        }

        private static void AssertWritesNothing(LinkedPropertyReconciliation written)
        {
            Assert.False(written.IsSuccess);
            Assert.Null(written.Authored);
            Assert.Null(written.Effective);
        }

        // ------------------------------------------------------------------ P-L03-27 and P-L03-33

        [Theory]
        [InlineData("the usual values")]
        [InlineData("an effective with many decimals")]
        [InlineData("an empty literal and a 10.5 behind the link")]
        public void OpensWithTheEffectivesAndSavingUntouchedKeepsEverything(string what)
        {
            var effective = what == "an effective with many decimals" ? new Measures(3.14159265, 18.0000005, 24.0000004) : Usual;
            var frozen = what == "an empty literal and a 10.5 behind the link" ? new Measures(null, null, 10.5) : UsualFrozen;

            var written = Edit(DrawnWithTheThree(frozen), Register(effective), dialog => AcceptTheGrids(dialog, effective));

            AssertKeepsTheLinksAndTheLiterals(written, frozen, effective);
        }

        [Fact]
        public void ChangingTheVariantKeepsTheLinks()
        {
            var written = Edit(DrawnWithTheThree(), Register(), dialog =>
            {
                Choose(dialog, Tope, OtherTope);
                Choose(dialog, Desviador, OtherDesviador);
            });

            AssertKeepsTheLinksAndTheLiterals(written, UsualFrozen, Usual);
            Assert.Equal(new[] { OtherDesviador, OtherTope }, written.Authored.SafetySelections.Select(selection => selection.ElementId).OrderBy(id => id, StringComparer.Ordinal));
        }

        [Theory]
        [InlineData(SaqueToken, 7.0, "El saque del tope", 6.0)]
        [InlineData(LengthToken, 28.0, "La longitud del desviador", 20.0)]
        [InlineData(FirstToken, 30.0, "El primer nivel del desviador", 24.0)]
        public void ChangingALinkedMeasureIsRefusedAndPointsToTheWindow(string token, double typed, string label, double effective)
        {
            var written = Edit(DrawnWithTheThree(), Register(), dialog => AcceptTheGrids(dialog, Usual, token, typed));

            AssertWritesNothing(written);
            Assert.Equal(FormattableString.Invariant(
                $"{label} tiene en el dibujo un vínculo que este editor no gestiona, pero el diseño editado trae {typed} y el valor vigente es {effective}. Para cambiar ese valor, edita el rack en la ventana RackCad."),
                written.Error);
        }

        [Theory]
        [InlineData(Tope, "^El rack del dibujo tiene vinculado el saque del tope y el diseño editado ya no tiene ningún tope\\.")]
        [InlineData(Desviador, "^El rack del dibujo tiene (?:vinculada la longitud|vinculado el primer nivel) del desviador y el diseño editado ya no tiene ningún desviador\\.")]
        public void RemovingTheElementIsRefusedAndPointsToTheWindow(string element, string reason)
        {
            var written = Edit(DrawnWithTheThree(), Register(), dialog => Choose(dialog, element, null));

            AssertWritesNothing(written);
            Assert.True(Regex.IsMatch(written.Error, reason + " Para quitarlo, edita el rack en la ventana RackCad\\.$"), written.Error);
        }

        [Fact]
        public void WithoutProductsItDoesNotOpen()
        {
            var drawn = DrawnWithTheThree();
            var open = SelectiveEditorOpen.Resolve(drawn, Register(), Context);
            Assert.True(open.IsOpen, open.Error);

            var closed = SelectiveEditorOpen.Resolve(drawn, Register(), SelectiveLinkedContext.Of(new RackCatalog()));

            Assert.False(closed.IsOpen);
            Assert.Null(closed.Design);
            Assert.Contains("El catálogo de productos no trae ninguna pieza de seguridad.", closed.Error);
        }

        // ------------------------------------------------------------------ control: nothing linked

        /// <summary>The same rack with no safety link: the classic changes a measure and takes the desviador out, as today.</summary>
        [Fact]
        public void ARackWithoutSafetyLinksIsWrittenAsToday()
        {
            var changed = Edit(Drawn(UsualFrozen), Register(), dialog => AcceptTheGrids(dialog, UsualFrozen, SaqueToken, 7.0));
            Assert.True(changed.IsSuccess, changed.Error);
            Assert.Equal(UsualFrozen with { Saque = 7.0 }, Of(changed.Authored));
            Assert.Equal(UsualFrozen with { Saque = 7.0 }, Of(changed.Effective));

            var removed = Edit(Drawn(UsualFrozen), Register(), dialog => Choose(dialog, Desviador, null));
            Assert.True(removed.IsSuccess, removed.Error);
            Assert.Equal(Tope, Assert.Single(removed.Authored.SafetySelections).ElementId);
            Assert.True(removed.Authored.PropertyValues == null || removed.Authored.PropertyValues.Count == 0);
        }
    }
}
