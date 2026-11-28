using System.Globalization;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using RackCad.Application.Catalogs;
using RackCad.Application.Persistence;
using RackCad.Application.RackFrames;
using RackCad.Application.Systems.Dynamic;
using RackCad.Application.Systems.PushBack;
using RackCad.Domain.RackFrames;
using RackCad.Domain.Systems.Dynamic;
using RackCad.Domain.Systems.PushBack;
using RackCad.Domain.Systems.Shared;
using Xunit;

namespace RackCad.Tests
{
    /// <summary>
    /// I-35 (PB-011) — CHARACTERIZATION of the base, captured BEFORE any behavior changes.
    ///
    /// These tests do not assert what Push Back SHOULD do; they pin what it does TODAY, so the initiative that
    /// adds the advanced module editor cannot move any of it by accident. Four of the seven facts are healthy
    /// invariants to protect; three describe defects that are currently INERT and become real the moment Push
    /// Back gains custom cabeceras — those carry a REGRESION marker naming what must invert them.
    ///
    /// Pure: the real resolve/BOM/plan pipeline runs against the distributed catalog. No WPF, no AutoCAD.
    /// </summary>
    public class PushBackModuleEditorCharacterizationTests
    {
        private static RackCatalog Catalog => JsonRackCatalogProvider.FromBaseDirectory().Load();

        private static PushBackEditorDesignAssembler Assembler() => new PushBackEditorDesignAssembler(Catalog);

        private static PushBackEditorInputs Inputs(int palletsDeep = 4, double palletDepth = 48.0)
            => new PushBackEditorInputs
            {
                Pallet = new PalletSpecification(42.0, palletDepth, 60.0, 1000.0, "kg"),
                PalletsDeep = palletsDeep
            };

        private static DynamicRackDesign Structure(int palletsDeep = 6, int loadLevels = 2)
            => new DynamicRackDesign
            {
                Pallet = new PalletSpecification(42.0, 48.0, 60.0, 1000.0, "kg"),
                PalletsDeep = palletsDeep,
                LoadLevels = loadLevels,
                FirstLevelHeight = 6.0,
                BeamDepth = 4.0
            };

        // ===== Fact 4 — every Push Back cabecera is "calculated" ================================================

        /// <summary>
        /// The premise of PB-011's technical note. <c>DynamicRackSystemBuilder.CreateHeader</c> stamps
        /// <c>UseCalculatedHeaderConfiguration = true</c> and only the DYNAMIC window ever sets it false, so a Push
        /// Back rack built end to end has no custom cabecera anywhere. Everything the two "inert" facts below
        /// describe hangs off this: the day Push Back can set it false, they stop being inert.
        /// </summary>
        [Fact]
        public void Fact4_EveryHeaderOfAFreshPushBack_IsCalculated_InState_Design_AndResolvedSystem()
        {
            var assembler = Assembler();
            var state = new PushBackEditorState();

            var computation = assembler.Build(state, Inputs());

            Assert.True(computation.IsValid, computation.Error);
            var headers = computation.Design.Structure.Modules.Where(module => module.IsHeader).ToList();
            Assert.NotEmpty(headers);
            Assert.All(headers, header => Assert.True(header.UseCalculatedHeaderConfiguration));
            Assert.All(
                computation.System.Structure.Modules.Where(module => module.IsHeader),
                header => Assert.True(header.UseCalculatedHeaderConfiguration));
        }

        /// <summary>
        /// The same fact stated over the SOURCE of the flag, so a future edit to the builder is caught even if no
        /// editor runs: the standard structure any system composes is born fully calculated.
        /// </summary>
        [Fact]
        public void Fact4_TheSharedBuilder_StampsCalculatedProvenance_OnEveryHeaderItCreates()
        {
            var catalog = Catalog;
            var builder = new DynamicRackSystemBuilder(catalog);
            var layout = DynamicDepthGeometry.Resolve(new[] { new DynamicRackFrontDesign { PalletsDeep = 4 } }, 4);

            var system = builder.BuildDefault(
                new PalletSpecification(42.0, 48.0, 60.0, 1000.0, "kg"),
                layout,
                RackFrameTemplateCatalog.Default,
                catalog.Defaults?.Post,
                120.0,
                0.0);

            var headers = system.Modules.Where(module => module.IsHeader).ToList();
            Assert.NotEmpty(headers);
            Assert.All(headers, header => Assert.True(header.UseCalculatedHeaderConfiguration));
        }

        // ===== Fact 2 — the preservation machinery already works ================================================

        /// <summary>
        /// A recompute WITHOUT a structural change reuses a copy of <c>WorkingBaseline</c>, so a custom cabecera —
        /// provenance flag AND semantic configuration — survives verbatim. This is the healthy half of the base and
        /// the reason the editor does not need to be rebuilt from scratch: the machinery exists, the surface does not.
        /// </summary>
        [Fact]
        public void Fact2_RecomputeWithoutStructuralChange_PreservesACustomCabecera_AndItsProvenance()
        {
            const double marker = 40.0;   // the frame default PanelClear is 44
            var assembler = Assembler();
            var state = new PushBackEditorState();
            var inputs = state.LoadFromDesign(CustomConfigDesign(marker), assembler.Resolver);

            var computation = assembler.Build(state, inputs);

            Assert.True(computation.IsValid, computation.Error);
            var custom = computation.Design.Structure.Modules
                .FirstOrDefault(module => module.IsHeader && !module.UseCalculatedHeaderConfiguration);
            Assert.NotNull(custom);
            Assert.Equal(marker, custom.HeaderConfiguration.PanelClear, 4);
        }

        /// <summary>The baseline only advances on a SUCCESSFUL computation, so a failed recompute can never corrupt
        /// the structure the user customized. Protects the transactional property the foundation builds on.</summary>
        [Fact]
        public void Fact2_AFailedRecompute_LeavesTheWorkingBaselineUntouched()
        {
            var assembler = Assembler();
            var state = new PushBackEditorState();
            state.LoadFromDesign(CustomConfigDesign(40.0), assembler.Resolver);
            var before = state.WorkingBaseline;
            Assert.NotNull(before);

            var broken = Inputs(palletDepth: 0.0);   // zero pallet depth: the structure build throws
            var failed = assembler.Build(state, broken);
            assembler.AcceptComputation(state, failed);

            Assert.False(failed.IsValid);
            Assert.Same(before, state.WorkingBaseline);
        }

        // ===== Fact 5 — the reconciliation loses the custom cabecera (INERT defect) =============================

        /// <summary>
        /// El hecho 5 INVERTIDO por la adopcion, como su propio marcador exigia. Antes, un cambio estructural
        /// (tarima o fondos) reconstruia y <c>RestoreHeaderFondos</c> —que guarda SOLO el fondo, por ordinal—
        /// re-estampaba la cabecera como calculada: la personalizacion se perdia en silencio.
        ///
        /// Ahora Push Back reconcilia por <c>ModuleId + Kind</c> y la cabecera personalizada SOBREVIVE, con su
        /// fondo y su procedencia. La prueba se conserva con el mismo escenario para que la regresion sea evidente
        /// si alguien vuelve al emparejamiento por ordinal.
        ///
        /// El DINAMICO conserva el comportamiento historico: I-35 no toca <c>RestoreHeaderFondos</c>.
        /// </summary>
        [Fact]
        public void Fact5_AStructuralChange_NowPreservesACustomCabecera_ByModuleIdAndKind()
        {
            const double marker = 40.0;
            var assembler = Assembler();
            var state = new PushBackEditorState();
            var inputs = state.LoadFromDesign(CustomConfigDesign(marker), assembler.Resolver);

            // Sanity: with no structural change the custom cabecera is there (Fact 2).
            var stable = assembler.Build(state, inputs);
            Assert.True(stable.IsValid, stable.Error);
            assembler.AcceptComputation(state, stable);
            var customId = stable.Design.Structure.Modules
                .First(module => module.IsHeader && !module.UseCalculatedHeaderConfiguration).ModuleId;

            // A pallet-depth change is a STRUCTURAL change: MustRebuild fires and the structure is rebuilt.
            inputs.Pallet = new PalletSpecification(42.0, 52.0, 60.0, 1000.0, "kg");
            var rebuilt = assembler.Build(state, inputs);
            Assert.True(rebuilt.IsValid, rebuilt.Error);

            var survivor = rebuilt.Design.Structure.Modules.FirstOrDefault(module => module.ModuleId == customId);
            Assert.NotNull(survivor);
            Assert.False(survivor.UseCalculatedHeaderConfiguration);
            Assert.Equal(marker, survivor.HeaderConfiguration.PanelClear, 4);
            Assert.Contains(customId, state.LastModuleReconciliation.Preserved);
            Assert.False(state.LastModuleReconciliation.LostAnything);
        }

        /// <summary>
        /// I-53D (D-39) — REAPUNTADA desde el par ordinal <c>SnapshotHeaderFondos</c> / <c>RestoreHeaderFondos</c>, que G7
        /// retiro, al contrato vigente de reconstruccion del DINAMICO: <see cref="DynamicRackRebuild"/> (OD-2.b). Mismo
        /// escenario —una cabecera con fondo manual y configuracion propia, y otro numero de fondos que reconstruye— y la
        /// garantia sigue apuntando a la autoridad que el editor del Dinamico usa de verdad. Antes fijaba que el par devolvia
        /// solo el fondo y re-estampaba la procedencia; ahora fija que la reconstruccion conserva fondo, configuracion y
        /// procedencia por <c>ModuleId + Kind</c>, que lo informa, y que la ventana ya no reconcilia por ordinal. Volver al
        /// emparejamiento por ordinal, en Application o en la ventana, falla aqui.
        /// </summary>
        [Fact]
        public void Fact5_TheDynamicRebuild_NowKeepsFondoConfigurationAndProvenance_ByModuleIdAndKind()
        {
            var catalog = Catalog;
            var builder = new DynamicRackSystemBuilder(catalog);
            var resolver = new DynamicRackSystemResolver(catalog);
            var system = resolver.Resolve(Structure()).System;

            var header = system.Modules.First(module => module.IsHeader);
            header.Length = 55.0;
            header.IsManualOverride = true;
            header.IsCalculated = false;
            header.UseCalculatedHeaderConfiguration = false;
            header.AssociatedFrameConfiguration.PanelClear = 40.0;

            var result = DynamicRackRebuild.Rebuild(
                system,
                new DynamicHeaderBatchState(),
                new DynamicRackRebuildRequest
                {
                    Pallet = system.Pallet,
                    DepthLayout = DynamicDepthGeometry.Resolve(new[] { new DynamicRackFrontDesign { PalletsDeep = 8 } }, 8),
                    HeaderPostCatalogId = catalog.Defaults?.Post,
                    HeaderHeight = 120.0,
                    PostPeralte = system.PostPeralte,
                    LoadLevels = 2,
                    FirstLevelHeight = 6.0,
                    BeamDepth = 4.0
                },
                builder,
                resolver);

            var restored = result.System.Modules.First(module => module.IsHeader);
            Assert.Equal(header.ModuleId, restored.ModuleId);
            Assert.Equal(55.0, restored.Length, 6);                                   // the fondo comes back...
            Assert.False(restored.UseCalculatedHeaderConfiguration);                  // ...with its provenance...
            Assert.Equal(40.0, restored.AssociatedFrameConfiguration.PanelClear, 4); // ...and its configuration
            Assert.Contains(header.ModuleId, result.Reconciliation.Preserved);
            Assert.False(result.Reconciliation.LostAnything);

            // And the DINAMICO editor rebuilds through that authority —its one rebuild route—, never through an ordinal pair
            // and never by building a default sequence of its own.
            var dynamicWindow = File.ReadAllText(UiSourcePath("RackDynamicSystemWindow.xaml.cs"));
            Assert.Single(Regex.Matches(dynamicWindow, @"DynamicRackRebuild\.Rebuild\("));
            Assert.DoesNotContain("BuildDefault(", dynamicWindow);
            Assert.DoesNotContain("SnapshotHeaderFondos", dynamicWindow);
            Assert.DoesNotContain("RestoreHeaderFondos", dynamicWindow);
        }

        /// <summary>
        /// I-53D (D-39) — REAPUNTADA desde <c>SnapshotHeaderFondos</c> a las INTENCIONES de la reconstruccion del Dinamico. Antes
        /// fijaba en su origen la causa del defecto: la instantanea del par ordinal era una lista de fondos que no podia llevar
        /// configuracion ni procedencia. Ahora fija, en el mismo origen, que ese objetivo se cumplio: la reconstruccion parte de
        /// <see cref="DynamicRackSystemResolver.Snapshot"/>, cuyas intenciones llevan el fondo manual, la configuracion y la
        /// procedencia, y el par que solo podia llevar el fondo ya no existe.
        /// </summary>
        [Fact]
        public void Fact5_TheDynamicRebuildIntents_CarryTheManualFondo_TheConfigurationAndTheProvenance()
        {
            const double manualFondo = 55.0;
            var catalog = Catalog;
            var resolver = new DynamicRackSystemResolver(catalog);
            var system = resolver.Resolve(Structure()).System;

            var header = system.Modules.First(module => module.IsHeader);
            header.Length = manualFondo;
            header.IsManualOverride = true;
            header.IsCalculated = false;
            header.UseCalculatedHeaderConfiguration = false;      // fully custom
            header.AssociatedFrameConfiguration.PanelClear = 40.0;

            var intents = resolver.Snapshot(system, 2, 6.0, 4.0, catalog.Defaults?.Post).Modules;

            Assert.Equal(system.Modules.Count, intents.Count);
            var intent = intents.Single(module => module.ModuleId == header.ModuleId);
            Assert.Equal(manualFondo, intent.Length, 4);
            Assert.True(intent.IsManualOverride);
            Assert.False(intent.UseCalculatedHeaderConfiguration);
            Assert.Equal(40.0, intent.HeaderConfiguration.PanelClear, 4);
            Assert.All(intents.Where(module => module.IsHeader && module.ModuleId != header.ModuleId), other =>
            {
                Assert.False(other.IsManualOverride);
                Assert.True(other.UseCalculatedHeaderConfiguration);
            });

            // The ordinal pair, which could carry nothing but the fondo, is gone from the Dinamico's assembler.
            Assert.Null(typeof(DynamicEditorDesignAssembler).GetMethod("SnapshotHeaderFondos"));
            Assert.Null(typeof(DynamicEditorDesignAssembler).GetMethod("RestoreHeaderFondos"));
        }

        // ===== Fact 6 — the resolver's clone is not the canonical one (INERT defect) ============================

        /// <summary>
        /// REGRESION de I-35: el clon del resolver no es el clon canonico de I-17. Las <c>Exceptions</c> son estado
        /// RUNTIME que el documento no persiste y que <c>RackFrameProjectStore.DeepCopy</c> reanexa a proposito; el
        /// round-trip por documento que usa <c>DynamicRackSystemResolver.CloneHeader</c> las descarta.
        ///
        /// Esta prueba contrasta los dos clones sobre la MISMA cabecera para que la diferencia sea inequivoca.
        /// Hoy es inerte en Push Back por Fact 4; deja de serlo con la primera cabecera personalizada.
        /// </summary>
        [Fact]
        public void Fact6_REGRESION_TheDocumentRoundTrip_DropsRuntimeExceptions_WhileDeepCopyKeepsThem()
        {
            var configuration = HeaderWithRuntimeException();
            Assert.Single(configuration.Exceptions);

            var canonical = new RackFrameProjectStore().DeepCopy(configuration);
            var documentRoundTrip = RackFrameProjectDocument.FromConfiguration(configuration).ToConfiguration();

            Assert.Single(canonical.Exceptions);                 // I-17: the canonical clone is complete
            Assert.Empty(documentRoundTrip.Exceptions);          // what CloneHeader does today
        }

        /// <summary>
        /// The same loss, observed END TO END on the path Push Back actually walks: every recompute without a
        /// structural change goes through <c>CopyStructureSystem</c> (Snapshot + Resolve), and both halves clone the
        /// header by document. On the RESOLVED system — the object the drawing and the BOM read — the persisted model
        /// survives and the derived model is rebuilt by <c>builder.Refresh</c>; only the runtime overrides are
        /// dropped, which is exactly why nothing visible breaks today.
        /// <para>
        /// Note the asymmetry the base actually has: on the DESIGN (a snapshot) the derived model is NOT rebuilt,
        /// because <c>CloneHeader</c> skips <c>RefreshPhysicalModel</c> and only the system gets <c>Refresh</c>.
        /// </para>
        /// </summary>
        [Fact]
        public void Fact6_REGRESION_ARecompute_DropsTheRuntimeExceptions_ButKeepsPersistedAndDerivedModel()
        {
            const double marker = 40.0;
            var assembler = Assembler();
            var state = new PushBackEditorState();
            var design = CustomConfigDesign(marker);
            design.Structure.Modules
                .First(module => module.IsHeader && module.HeaderConfiguration != null)
                .HeaderConfiguration.Exceptions.Add(RuntimeException());

            var inputs = state.LoadFromDesign(design, assembler.Resolver);
            var computation = assembler.Build(state, inputs);

            Assert.True(computation.IsValid, computation.Error);

            var resolved = computation.System.Structure.Modules
                .First(module => module.IsHeader && !module.UseCalculatedHeaderConfiguration);
            Assert.Equal(marker, resolved.AssociatedFrameConfiguration.PanelClear, 4);   // persisted model: survives
            Assert.NotEmpty(resolved.AssociatedFrameConfiguration.Members);              // derived model: rebuilt
            Assert.Empty(resolved.AssociatedFrameConfiguration.Exceptions);              // runtime state: LOST

            var persisted = computation.Design.Structure.Modules
                .First(module => module.IsHeader && !module.UseCalculatedHeaderConfiguration);
            Assert.Equal(marker, persisted.HeaderConfiguration.PanelClear, 4);
            Assert.Empty(persisted.HeaderConfiguration.Exceptions);
            Assert.Empty(persisted.HeaderConfiguration.Members);   // the snapshot never refreshes the derived model
        }

        // ===== Fact 3 — the restore exists with no consumer =====================================================

        /// <summary>
        /// <c>forceRebuild</c> is the "restaurar estandar" semantics and it works: it discards the manual fondo the
        /// non-forced path preserves. The Push Back WINDOW never calls it — that is the missing button, not a missing
        /// capability, so the initiative wires it instead of inventing one.
        /// </summary>
        [Fact]
        public void Fact3_ForceRebuild_DiscardsTheManualFondo_ThatTheNonForcedRebuildPreserves()
        {
            const double manualFondo = 55.0;
            var assembler = Assembler();
            var state = new PushBackEditorState();
            var inputs = state.LoadFromDesign(CustomFondoDesign(manualFondo), assembler.Resolver);

            // Structural change, NOT forced: the fondo is snapshotted and restored by ordinal.
            inputs.Pallet = new PalletSpecification(42.0, 52.0, 60.0, 1000.0, "kg");
            var preserved = assembler.BuildDesign(state, inputs, forceRebuild: false);
            Assert.Contains(
                preserved.Structure.Modules,
                module => module.IsHeader && module.Length == manualFondo);

            // Same inputs, FORCED: the standard structure wins and the manual fondo is gone.
            var reset = assembler.BuildDesign(state, inputs, forceRebuild: true);
            Assert.DoesNotContain(
                reset.Structure.Modules,
                module => module.IsHeader && module.Length == manualFondo);
        }

        /// <summary>
        /// El hecho 3 INVERTIDO: Push Back ya tiene su «Restaurar estandar». No lo pide con el literal
        /// <c>forceRebuild: true</c> —eso sigue siendo del Dinamico— sino a traves de la sesion, que declara la
        /// INTENCION y deja que el ensamblador la traduzca; asi el boton no conoce el mecanismo del recalculo.
        /// Guardia por fuente: lee los `.cs` y el `.xaml` como texto, sin cargar WPF ni AutoCAD (patron de I-05/I-33).
        /// </summary>
        [Fact]
        public void Fact3_PushBackNowHasAStandardRestore_ExpressedAsAnIntent_NotAsTheRawFlag()
        {
            var pushBackWindow = File.ReadAllText(UiSourcePath("RackPushBackSystemWindow.xaml.cs"));
            var pushBackXaml = File.ReadAllText(UiSourcePath("RackPushBackSystemWindow.xaml"));
            var dynamicWindow = File.ReadAllText(UiSourcePath("RackDynamicSystemWindow.xaml.cs"));
            var assembler = File.ReadAllText(ApplicationSourcePath("PushBackEditorDesignAssembler.cs"));

            Assert.Contains("RestoreAllModulesButton", pushBackXaml);
            Assert.Contains("RequestStandardRestore()", pushBackWindow);
            Assert.Contains("StandardRestoreRequested", assembler);          // the assembler translates the intent
            Assert.Contains("forceRebuild: true", dynamicWindow);            // the dynamic editor keeps its own literal
            // I-53D (D-39): ...and that flag now reaches the Dinamico's rebuild authority as «Restaurar estándar», a rebuild
            // WITHOUT intents (DynamicRackRebuild), instead of a bare BuildDefault.
            Assert.Contains("RestoreStandard = forceRebuild", dynamicWindow);

            // The window never PASSES the flag: it names the mechanism only in prose. Matching the named-argument
            // form is what distinguishes a call from a comment.
            Assert.DoesNotContain("forceRebuild:", pushBackWindow);
            Assert.DoesNotContain("forceRebuild)", pushBackWindow);
        }

        // ===== Fact 1 — Push Back has no module surface =========================================================

        /// <summary>
        /// El hecho 1 INVERTIDO: Push Back ya tiene su superficie de edicion por modulo. NO es una copia de la del
        /// Dinamico —los nombres son propios y la de Push Back es transaccional (confirmar/cancelar/restaurar), que
        /// el Dinamico no tiene—, y no aparecen ni la cantidad ni la separacion de separadores, que son overrides de
        /// RACK del Dinamico y quedan fuera de I-35.
        /// </summary>
        [Trait("Category", "Legacy")]
        [Fact]
        public void Fact1_ThePushBackXaml_NowHasItsOwnModuleSurface_WithoutCopyingTheDynamicOne()
        {
            var pushBack = File.ReadAllText(UiSourcePath("RackPushBackSystemWindow.xaml"));
            var dynamicXaml = File.ReadAllText(UiSourcePath("RackDynamicSystemWindow.xaml"));

            // Push Back's own surface: single selection, length, provenance, configurator and the transaction.
            foreach (var name in new[]
                     {
                         "AdvancedModulesToggle", "AdvancedModulesPanel", "ModuleBox", "ModuleLengthBox",
                         "ModuleCalculatedRadio", "ModuleCustomRadio", "ConfigureModuleHeaderButton",
                         "ConfirmModuleButton", "CancelModuleButton", "RestoreModuleButton"
                     })
            {
                Assert.Contains(name, pushBack);
            }

            // It did NOT copy the dynamic editor's controls...
            foreach (var name in new[] { "AdvancedPanel", "ModulesGrid", "ConfigBox", "ApplyModuleButton", "EditHeaderButton" })
            {
                Assert.Contains(name, dynamicXaml);
                Assert.DoesNotContain(name, pushBack);
            }

            // ...and the four RACK-WIDE scopes the Owner asked for in round 2 use Push Back's OWN names, in their own
            // section: reusing the dynamic editor's x:Name would blur exactly the line this test defends.
            foreach (var name in new[] { "x:Name=\"SeparatorCountBox\"", "x:Name=\"SeparatorSpacingBox\"" })
            {
                Assert.Contains(name, dynamicXaml);
                Assert.DoesNotContain(name, pushBack);
            }

            foreach (var name in new[]
                     {
                         "RackHeaderHeightBox", "DerivedPostReinforcedCheck", "DerivedPostReinforcementHeightBox",
                         "RackSeparatorCountBox", "RackSeparatorSpacingBox", "RestoreRackParametersButton"
                     })
            {
                Assert.Contains(name, pushBack);
                Assert.DoesNotContain(name, dynamicXaml);
            }

            // The transaction is Push Back's alone: the dynamic editor has no confirm/cancel for a module edit.
            Assert.DoesNotContain("ConfirmModuleButton", dynamicXaml);
            Assert.DoesNotContain("CancelModuleButton", dynamicXaml);
        }

        // ===== Fact 7 — no confirm/cancel anywhere ==============================================================

        /// <summary>
        /// REGRESION de I-35: el configurador de cabecera —la ventana que el Dinamico abre para personalizar una
        /// cabecera y que Push Back necesitaria— recibe la configuracion POR REFERENCIA, la muta, y no expone
        /// Aceptar/Cancelar ni `DialogResult`. Cerrarlo sin querer el cambio deja el cambio aplicado.
        ///
        /// El snapshot del Dinamico existe, pero solo compara para NO duplicar el preset «Personalizada N»: la
        /// palabra clave es que nunca se reasigna la configuracion desde el. Por eso la sesion transaccional de la
        /// fundacion es necesaria, y por eso tocar esta ventana compartida esta fuera de alcance sin decision.
        /// </summary>
        [Trait("Category", "Legacy")]
        [Fact]
        public void Fact7_REGRESION_TheSharedHeaderConfigurator_HasNoConfirmCancel_AndMutatesByReference()
        {
            var configurator = File.ReadAllText(UiSourcePath("RackFrameConfiguratorWindow.xaml.cs"));
            var configuratorXaml = File.ReadAllText(UiSourcePath("RackFrameConfiguratorWindow.xaml"));
            var dynamicWindow = File.ReadAllText(UiSourcePath("RackDynamicSystemWindow.xaml.cs"));

            // No confirm/cancel contract: neither a DialogResult nor an Aceptar/Cancelar pair.
            Assert.DoesNotContain("DialogResult", configurator);
            Assert.DoesNotContain("Content=\"Aceptar\"", configuratorXaml);
            Assert.DoesNotContain("Content=\"Cancelar\"", configuratorXaml);

            // The ViewModel is built ON the caller's instance, so every edit lands on the caller's object.
            Assert.Contains("new RackFrameConfiguratorViewModel(configuration)", configurator);

            // The dynamic editor snapshots before the dialog but never restores from it.
            Assert.Contains("var beforeEdit = new RackProjectStore().Serialize(", dynamicWindow);
            Assert.DoesNotContain("AssociatedFrameConfiguration = beforeEdit", dynamicWindow);
        }

        // ===== The axis: modules are ONE rack-wide longitudinal sequence ========================================

        /// <summary>
        /// The fact that decides whether PB-011 is even the right scope. The module sequence is derived from the
        /// DEPTH layout: adding FRONTS leaves <c>Modules</c> byte-identical, while adding FONDOS changes it.
        /// Customizing a module therefore customizes the WHOLE rack — there is no per-front or per-post module. If
        /// the Owner expects per-front/per-post customization, the model does not support it.
        /// <para>
        /// The depth layout is fed by each front's own <c>PalletsDeep</c> (<c>BuildFrontMatrix</c> →
        /// <c>BuildFrontDesigns</c>), not by the rack-wide input — which is why the fondo arm below changes the
        /// FRONT and not <c>Inputs.PalletsDeep</c>. The single sequence still spans the union of every front's range.
        /// </para>
        /// </summary>
        [Fact]
        public void Axis_TheModuleSequence_FollowsTheDepthLayout_NotTheFrontCount()
        {
            var assembler = Assembler();

            var oneFront = new PushBackEditorState();
            var threeFronts = new PushBackEditorState();
            threeFronts.SetFrontCount(3);

            var baseline = Signature(assembler.BuildDesign(oneFront, Inputs()));
            var moreFronts = Signature(assembler.BuildDesign(threeFronts, Inputs()));

            var deeperState = new PushBackEditorState();
            deeperState.Structure.Fronts[0].PalletsDeep += 2;   // the same rack, two fondos deeper
            var deeper = Signature(assembler.BuildDesign(deeperState, Inputs()));

            Assert.Equal(baseline, moreFronts);      // more fronts: the very same module sequence
            Assert.NotEqual(baseline, deeper);       // more fondos: a different module sequence
        }

        /// <summary>A lateral section reads a RANGE of that same shared list, which is why a per-post module edit has
        /// nowhere to live: the sections do not own modules, they window into the rack's sequence.</summary>
        [Fact]
        public void Axis_ALateralSection_WindowsIntoTheSharedModuleList_ItDoesNotOwnModules()
        {
            var assembler = Assembler();
            var state = new PushBackEditorState();
            state.SetFrontCount(3);

            var computation = assembler.Build(state, Inputs(palletsDeep: 6));
            Assert.True(computation.IsValid, computation.Error);

            var structure = computation.System.Structure;
            var seen = 0;

            for (var postIndex = 0; postIndex < structure.Fronts.Count; postIndex++)
            {
                var range = DynamicDepthGeometry.AtPost(structure, postIndex);
                foreach (var module in DynamicDepthGeometry.ModulesInRange(structure, range))
                {
                    Assert.Contains(module, structure.Modules);   // the very same instances, not per-section copies
                    seen++;
                }
            }

            Assert.True(seen > 0);
        }

        // ===== Fixtures ========================================================================================

        private static string UiSourcePath(string fileName) => SourcePath("RackCad.UI", fileName);

        private static string ApplicationSourcePath(string fileName)
            => SourcePath("RackCad.Application", Path.Combine("Systems", "PushBack", fileName));

        // I-23 repartió las ventanas por sistema, así que la ruta ya no es plana. Se resuelve por NOMBRE de
        // archivo dentro del proyecto: la guarda vigila el contenido, no dónde vive el archivo, y así no
        // vuelve a romperse con el siguiente movimiento de carpeta.
        private static string SourcePath(string project, string relative)
        {
            var directory = new DirectoryInfo(Directory.GetCurrentDirectory());
            while (directory != null && !Directory.Exists(Path.Combine(directory.FullName, "src", project)))
            {
                directory = directory.Parent;
            }

            Assert.NotNull(directory);
            var root = Path.Combine(directory.FullName, "src", project);
            var direct = Path.Combine(root, relative);
            if (File.Exists(direct))
            {
                return direct;
            }

            var matches = Directory.GetFiles(root, Path.GetFileName(relative), SearchOption.AllDirectories)
                .Where(candidate => !candidate.Contains($"{Path.DirectorySeparatorChar}obj{Path.DirectorySeparatorChar}")
                    && !candidate.Contains($"{Path.DirectorySeparatorChar}bin{Path.DirectorySeparatorChar}"))
                .ToList();

            Assert.True(matches.Count == 1, $"Se esperaba exactamente un {relative} bajo {root}, hay {matches.Count}.");
            return matches[0];
        }

        private static string Signature(PushBackDesign design)
            => string.Join(
                "|",
                design.Structure.Modules.Select(module => string.Format(
                    CultureInfo.InvariantCulture,
                    "{0}:{1:0.####}",
                    module.Kind,
                    module.Length)));

        /// <summary>A Push Back design whose first header is REALLY custom: provenance false plus a semantically
        /// modified configuration, so only a faithful preservation path keeps it.</summary>
        private static PushBackDesign CustomConfigDesign(double panelClear)
        {
            var resolver = new PushBackResolver(Catalog);
            var system = resolver.Resolve(new PushBackDesign { Structure = Structure() });

            var header = system.Structure.Modules
                .First(module => module.IsHeader && module.AssociatedFrameConfiguration != null);
            header.UseCalculatedHeaderConfiguration = false;
            header.AssociatedFrameConfiguration.PanelClear = panelClear;

            return resolver.Snapshot(system);
        }

        /// <summary>A Push Back design whose first header carries a MANUAL fondo (the thing the snapshot does capture).</summary>
        private static PushBackDesign CustomFondoDesign(double manualFondo)
        {
            var resolver = new PushBackResolver(Catalog);
            var system = resolver.Resolve(new PushBackDesign { Structure = Structure() });

            var header = system.Structure.Modules.First(module => module.IsHeader);
            header.Length = manualFondo;
            header.IsManualOverride = true;
            header.IsCalculated = false;

            return resolver.Snapshot(system);
        }

        private static RackFrameConfiguration HeaderWithRuntimeException()
        {
            var catalog = Catalog;
            var configuration = new DynamicRackSystemBuilder(catalog).BuildHeaderConfiguration(
                RackFrameTemplateCatalog.Default,
                catalog.Defaults?.Post,
                120.0,
                48.0);
            configuration.Exceptions.Add(RuntimeException());
            return configuration;
        }

        private static FrameExceptionOverride RuntimeException()
            => new FrameExceptionOverride
            {
                ExceptionType = ExceptionType.SpecialClear,
                TargetId = "H1",
                StandardValue = "44",
                OverrideValue = "40",
                Reason = "runtime-only override; the document never persists it"
            };
    }
}
