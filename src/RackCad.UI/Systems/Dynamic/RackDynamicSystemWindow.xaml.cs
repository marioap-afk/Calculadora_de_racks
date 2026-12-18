using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Shapes;
using RackCad.Application.Bom;
using RackCad.Application.BomItems;
using RackCad.Application.Catalogs;
using RackCad.Application.Drawing;
using RackCad.Application.Geometry;
using RackCad.Application.Persistence;
using RackCad.Application.RackFrames;
using RackCad.Application.Systems.Dynamic;
using RackCad.Application.Systems.Shared;
using RackCad.Application.Views.Policy;
using RackCad.Domain.RackFrames;
using RackCad.Domain.Systems.Dynamic;
using RackCad.Domain.Systems.Selective;
using RackCad.Domain.Systems.Shared;
using RackCad.UI.Editor;
using RackCad.UI.Preview;
using RackCad.UI.RackFrames;
using RackCad.UI.Shell;
using RackCad.UI.Systems.Selective;

namespace RackCad.UI.Systems.Dynamic
{
    /// <summary>
    /// Independent module: the dynamic (pallet flow) system as an editable sequence of modules. It
    /// builds its own headers through the header FACTORY (reusing that logic without coupling to the
    /// header configurator window), draws a richer side view, lets each module be selected/edited,
    /// and opens the existing header configurator to edit a header module's configuration.
    /// </summary>
    public partial class RackDynamicSystemWindow : Window, IDynamicEditOutcome
    {
        private const string KindHeader = "Cabecera";
        private const string KindSeparator = "Separador";

        private static readonly Brush UprightStroke = EditorPreviewPalette.Upright;
        private static readonly Brush HorizontalStroke = EditorPreviewPalette.Horizontal;
        private static readonly Brush DiagonalStroke = EditorPreviewPalette.Diagonal;
        private static readonly Brush SeparatorStroke = EditorPreviewPalette.Separator;
        private static readonly Brush PostStroke = EditorPreviewPalette.Post;
        private static readonly Brush FloorStroke = EditorPreviewPalette.Floor;
        private static readonly Brush LabelStroke = EditorPreviewPalette.Label;
        private static readonly Brush SelectionStroke = EditorPreviewPalette.Selection;
        private static readonly Brush HeaderFill = EditorPreviewPalette.HeaderFill;
        private static readonly Brush SeparatorFill = EditorPreviewPalette.SeparatorFill;
        private static readonly Brush ModuleBoundaryStroke = EditorPreviewPalette.ModuleBoundary;
        private static readonly Brush PostFill = EditorPreviewPalette.PostFill;
        private static readonly Brush PlateFill = EditorPreviewPalette.PlateFill;
        private static readonly Brush ReinforcementStroke = EditorPreviewPalette.Reinforcement;
        private static readonly Brush FlowBedStroke = EditorPreviewPalette.FlowBed;
        private static readonly Brush SafetyStroke = EditorPreviewPalette.Safety;
        private static readonly Brush LoadBeamStroke = EditorPreviewPalette.LoadBeam;

        private readonly RackCatalog catalog;
        private readonly DynamicRackSystemBuilder builder;
        private readonly DynamicRackSystemResolver resolver;
        private readonly DynamicEditorDesignAssembler assembler;
        private readonly string defaultPostCatalogId;
        private readonly double defaultHeaderHeight;
        private double computedHeaderHeight;
        private DynamicRackSystem system;
        private DynamicRackDesign design;
        private DynamicRackModule selectedModule;
        private readonly List<SelectiveSafetySelection> safetySelections = new List<SelectiveSafetySelection>();

        /// <summary>The editable front x level grid and its selection, extracted to a pure, testable model (I-21). The
        /// window renders and edits it through the matrix; every structural mutation and the selection now live there.</summary>
        private readonly DynamicFrontMatrix matrix = new DynamicFrontMatrix();
        private int selectedLateralPostIndex;
        private bool suppressLateralPostSelection;
        private DynamicPreviewMode previewMode = DynamicPreviewMode.Lateral;
        private const string AutoDimStyle = "(Automático)";

        private const string ConfigCalculated = "Calculada";
        private bool suppressConfigSelection;
        private bool suppressRecompose;

        private double mapScale;
        private double mapOffsetX;
        private double mapBottomY;
        private readonly bool canInsertInAutoCad;

        /// <summary>Set when the user asks to draw the system in AutoCAD; the host command draws it after this
        /// window (and the menu) close, so the placement jig has the editor free. Backed by the shared session (I-15).</summary>
        public bool InsertRequested => session.InsertRequested;
        public RackInsertionRequest InsertionRequest => session.InsertionRequest;

        public DynamicRackSystem SystemToInsert => (session.InsertionRequest as DynamicInsertionRequest)?.System;

        /// <summary>The editable inputs that produced <see cref="SystemToInsert"/>; this is what the DWG persists.</summary>
        public DynamicRackDesign DesignToInsert => (session.InsertionRequest as DynamicInsertionRequest)?.Design;

        /// <summary>Stable id + client name of the system for the drawing round-trip (embed / reopen / edit).</summary>
        public string RackId => session.Identity.Id;
        public string RackName => session.Identity.Name;

        /// <summary>Requested linked view; null when the user only updates existing blocks.</summary>
        public string InsertView => session.InsertView;

        /// <summary>Frontal section: 0 = exit, 1 = entrance; -1 for lateral/planta/update.</summary>
        public int InsertSection => session.InsertSection;

        public bool UpdateOnly => session.UpdateOnly;

        /// <summary>The project this system was opened from (library), exposed so the host command can carry its wrapper
        /// metadata into a library→drawing insert (I-11). Null for a brand-new system.</summary>
        public RackProject SourceProjectToInsert => sourceProject;

        /// <summary>Test seam (I-15): confirms the window carries identity + insert through the shared session.</summary>
        internal RackEditorSession<DynamicRackDesign, DynamicRackSystem> Session => session;

        /// <summary>Test seam (I-24): runs the real recompute/assembly exactly as the insert/update path does (the same
        /// private <see cref="Recompose(bool)"/>), then exposes the design it built so a characterization test can lock the
        /// load→build geometry across the window's I-21 state adoption. Mirrors <see cref="RackSelectiveWindow.BuildDesignForTest"/>;
        /// not used in production — the window builds through <see cref="Recompose(bool)"/> on the insert path.</summary>
        internal DynamicRackDesign BuildDesignForTest(out bool ok)
        {
            ok = Recompose();
            return design;
        }

        /// <summary>Test seam (I-64 A-14, line D): the matrix of the window, so an equivalence test can make the same edit in the
        /// editor of the RackCad window and here. Not used in production.</summary>
        internal DynamicFrontMatrix MatrixForTest => matrix;

        /// <summary>The shared editor session (I-15): the catalog, the rack identity (GUID + name) and the insert/update
        /// contract. Its coalescing gate is unused here (the dynamic editor recomputes synchronously via Recompose); the
        /// internal editor state (system/design/modules) stays in the window (its extraction is I-21).</summary>
        private readonly RackEditorSession<DynamicRackDesign, DynamicRackSystem> session
            = new RackEditorSession<DynamicRackDesign, DynamicRackSystem>();
        private bool isEditingExisting;

        /// <summary>El lienzo muestra el ULTIMO calculo valido, no la captura actual (ADR-0029 D4).</summary>
        private bool previewIsStale;

        /// <summary>The project this system was opened from (library or drawing), if any, so a re-save preserves its
        /// wrapper's unknown JSON metadata + non-downgraded schema version. SaveSystem_Click re-snapshots the design, so
        /// this retained field is the ONLY source of that metadata (it cannot be recovered from the recomputed design). (I-11)</summary>
        private RackProject sourceProject;

        // I-77-L02: what this window says instead of a BOM without the calculated items of the rack; null when it has none.
        private string bomItemsNotice;

        public RackDynamicSystemWindow()
            : this(false)
        {
        }

        public RackDynamicSystemWindow(bool canInsertInAutoCad)
        {
            this.canInsertInAutoCad = canInsertInAutoCad;
            InitializeComponent();

            catalog = session.Catalog; // the session loads it once via UiSupport.LoadCatalogSafe (I-15)
            builder = new DynamicRackSystemBuilder(catalog);
            resolver = new DynamicRackSystemResolver(catalog);
            assembler = new DynamicEditorDesignAssembler(catalog, builder, resolver);
            // I-64, cuarta tanda (decision of the Owner, 2026-11-26): a new Dinámico reads its desviador by post.
            safetySelections.AddRange(DynamicSafetyDefaults.BuildForDynamic(catalog).Select(selection => selection.DeepCopy()));
            defaultPostCatalogId = catalog.Defaults.Post;
            defaultHeaderHeight = catalog.Defaults.DefaultHeaderHeight;
            computedHeaderHeight = defaultHeaderHeight;
            PostBox.ItemsSource = BuildPostOptions();
            PostBox.SelectedValue = defaultPostCatalogId;
            PostPeralteBox.Text = Num(SelectedPostCatalogPeralte());
            SelectedInOutBeamBox.ItemsSource = InOutBeamOptions();
            SelectedIntermediateBeamBox.ItemsSource = IntermediateBeamOptions();
            KindBox.ItemsSource = new[] { KindHeader, KindSeparator };
            if (DimensionsBox != null) DimensionsBox.SelectedIndex = 0;
            ShowDimensionViews(null); // I-50: a new system is legacy — the three view types shown on, nothing touched
            if (DimStyleBox != null)
            {
                DimStyleBox.Items.Add(AutoDimStyle);
                DimStyleBox.SelectedIndex = 0;
            }
            LoadSelectedFrontEditor();
            RenderFrontMatrix();
            UpdateDrawButtons();
            Recompose();
        }

        /// <summary>El aviso que Push Back ya usaba para lo mismo; se reutiliza literal para que las dos ventanas
        /// digan lo mismo ante la misma situación (ADR-0029 D4).</summary>
        private const string StalePreviewNotice = "La vista previa corresponde al ÚLTIMO cálculo válido.";

        private void UpdateDrawButtons()
        {
            if (InsertLateralButton == null)
            {
                return;
            }

            var canDraw = canInsertInAutoCad && !previewIsStale;
            InsertLateralButton.IsEnabled = canDraw
                && (isEditingExisting || IsFirstViewExposed(RackViewAddress.Post(0)));
            UpdateButton.IsEnabled = canDraw && isEditingExisting;
            InsertExitButton.IsEnabled = canDraw
                && (isEditingExisting || IsFirstViewExposed(RackViewAddress.FlowEnd(RackFlowEnd.Exit)));
            InsertEntranceButton.IsEnabled = canDraw
                && (isEditingExisting || IsFirstViewExposed(RackViewAddress.FlowEnd(RackFlowEnd.Entrance)));
            InsertPlantaButton.IsEnabled = canDraw
                && (isEditingExisting || IsFirstViewExposed(RackViewAddress.Whole(DimensionViewKind.Planta)));

            if (!canInsertInAutoCad)
            {
                const string reason = "Disponible solo cuando la ventana se abre desde AutoCAD.";
                UpdateButton.ToolTip = reason;
                InsertLateralButton.ToolTip = reason;
                InsertExitButton.ToolTip = reason;
                InsertEntranceButton.ToolTip = reason;
                InsertPlantaButton.ToolTip = reason;
            }
            else if (previewIsStale)
            {
                // ADR-0029 D4 y D6: un preview marcado «último válido obsoleto» no habilita ninguna acción que
                // materialice, y una acción bloqueada expone su motivo. Antes estos cinco botones seguían
                // habilitados y la defensa era en tiempo de clic: el usuario pulsaba y recibía un error.
                const string stale = StalePreviewNotice + " Recalcula antes de dibujar en AutoCAD.";
                UpdateButton.ToolTip = stale;
                InsertLateralButton.ToolTip = stale;
                InsertExitButton.ToolTip = stale;
                InsertEntranceButton.ToolTip = stale;
                InsertPlantaButton.ToolTip = stale;
            }
            else if (!isEditingExisting)
            {
                UpdateButton.ToolTip = "Actualizar requiere abrir un rack existente con RACKEDITAR.";
                InsertLateralButton.ToolTip = "Pide el número de poste e inserta ese corte lateral como primera vista.";
                InsertExitButton.ToolTip = "Inserta el corte frontal de salida como primera vista.";
                InsertEntranceButton.ToolTip = "Inserta el corte frontal de entrada como primera vista.";
                InsertPlantaButton.ToolTip = "Inserta la vista planta como primera vista.";
            }
            else
            {
                UpdateButton.ToolTip = "Redibuja en sitio todas las vistas existentes del sistema sin insertar otra.";
                InsertLateralButton.ToolTip = "Pide el número de poste e inserta ese corte lateral enlazado al sistema.";
                InsertExitButton.ToolTip = "Inserta el corte frontal de salida con los largueros IN/OUT en su elevación baja.";
                InsertEntranceButton.ToolTip = "Inserta el corte frontal de entrada con los largueros IN/OUT elevados por la pendiente.";
                InsertPlantaButton.ToolTip = "Inserta la vista planta de la estructura, sin camas.";
            }
        }

        private static bool IsFirstViewExposed(RackViewAddress address)
            => RackViewExposure.IsExposed(
                RackSystemKind.PalletFlow,
                address,
                RackViewProductOperation.CreateFirst);

        public void SetDimensionStyles(IEnumerable<string> styleNames)
        {
            if (DimStyleBox == null)
            {
                return;
            }

            var selected = SelectedDimensionStyle();
            DimStyleBox.Items.Clear();
            DimStyleBox.Items.Add(AutoDimStyle);
            foreach (var name in (styleNames ?? Enumerable.Empty<string>())
                         .Where(name => !string.IsNullOrWhiteSpace(name))
                         .Distinct(StringComparer.OrdinalIgnoreCase)
                         .OrderBy(name => name, StringComparer.OrdinalIgnoreCase))
            {
                DimStyleBox.Items.Add(name);
            }

            SelectDimensionStyle(selected);
        }

        private string SelectedDimensionStyle()
        {
            var value = DimStyleBox?.SelectedItem as string;
            return string.IsNullOrWhiteSpace(value) || string.Equals(value, AutoDimStyle, StringComparison.Ordinal)
                ? null
                : value;
        }

        private void SelectDimensionStyle(string name)
        {
            if (DimStyleBox == null)
            {
                return;
            }

            if (!string.IsNullOrWhiteSpace(name))
            {
                foreach (var item in DimStyleBox.Items)
                {
                    if (item is string candidate && string.Equals(candidate, name, StringComparison.OrdinalIgnoreCase))
                    {
                        DimStyleBox.SelectedItem = item;
                        return;
                    }
                }
            }

            DimStyleBox.SelectedIndex = 0;
        }

        /// <summary>Read the drawing-annotation controls into the pure options the design assembler consumes (I-21).</summary>
        private DynamicAnnotationOptions ReadAnnotationOptions()
            => new DynamicAnnotationOptions
            {
                NumberFronts = NumberFrontsCheck?.IsChecked == true,
                NumberLevels = NumberLevelsCheck?.IsChecked == true,
                DrawRackName = DrawRackNameCheck?.IsChecked == true,
                AnnotationScale = TryNum(AnnotationScaleBox?.Text, out var annotationScale) && annotationScale > 0.0
                    ? annotationScale
                    : 1.0,
                Dimensions = (DimensionDetail)Math.Min(
                    (int)DimensionDetail.Detailed,
                    Math.Max(0, DimensionsBox?.SelectedIndex ?? 0)),
                DimensionViews = SelectedDimensionViews(), // I-50 C-07
                DimensionStyle = SelectedDimensionStyle()
            };

        // ---- I-50 (C-07): cotas por TIPO de vista ------------------------------------------------------------------

        /// <summary>
        /// I-50 — la política de cotas por tipo de vista que trajo el diseño RESTAURADO. <c>null</c> es legacy: las tres
        /// casillas se muestran activas, pero recalcular sin tocarlas vuelve a escribir <c>null</c>, no 7.
        /// </summary>
        private DimensionViewVisibility? loadedDimensionViews;

        /// <summary>Si el USUARIO cambió alguna de las tres casillas desde la última restauración. Restaurar, recalcular,
        /// cambiar el nivel o el estilo de cota no cuentan.</summary>
        private bool dimensionViewsTouched;

        /// <summary>
        /// Adopta <paramref name="views"/> como la política restaurada y pinta las tres casillas desde ella. Se pinta bajo
        /// <see cref="suppressRecompose"/>, el mismo interruptor con el que <see cref="RestoreFrom"/> sincroniza una carga,
        /// así que sus Checked/Unchecked ni recalculan ni marcan «tocado» aunque una casilla cambie de verdad (MIN-4). Cada
        /// casilla muestra la regla única de ADR-0035: ese tipo dibuja cotas si su detalle efectivo no es <c>None</c>.
        /// </summary>
        private void ShowDimensionViews(DimensionViewVisibility? views)
        {
            loadedDimensionViews = views;
            dimensionViewsTouched = false;
            if (DimensionsFrontalCheck == null || DimensionsLateralCheck == null || DimensionsPlantaCheck == null)
            {
                return;
            }

            var wasSuppressed = suppressRecompose;
            suppressRecompose = true;
            try
            {
                DimensionsFrontalCheck.IsChecked = ShowsCotas(views, DimensionViewKind.Frontal);
                DimensionsLateralCheck.IsChecked = ShowsCotas(views, DimensionViewKind.Lateral);
                DimensionsPlantaCheck.IsChecked = ShowsCotas(views, DimensionViewKind.Planta);
            }
            finally
            {
                suppressRecompose = wasSuppressed;
            }
        }

        private static bool ShowsCotas(DimensionViewVisibility? views, DimensionViewKind kind)
            => DimensionViewPolicy.EffectiveDetail(DimensionDetail.Minimal, views, kind) != DimensionDetail.None;

        /// <summary>La política que se guarda: la restaurada, exacta, si el usuario no tocó las casillas; si las tocó, las tres
        /// casillas con los bits desconocidos de la restaurada conservados (<see cref="DimensionViewPolicy.FromEditor"/>).</summary>
        private DimensionViewVisibility? SelectedDimensionViews()
            => DimensionViewPolicy.FromEditor(
                loadedDimensionViews,
                dimensionViewsTouched,
                DimensionsFrontalCheck?.IsChecked == true,
                DimensionsLateralCheck?.IsChecked == true,
                DimensionsPlantaCheck?.IsChecked == true);

        /// <summary>Una casilla de vista cambiada por el usuario: marca «tocado» y recalcula por el camino de las anotaciones.</summary>
        private void DimensionViews_Changed(object sender, RoutedEventArgs e)
        {
            if (suppressRecompose)
            {
                return; // una restauración o el pintado de ShowDimensionViews: no es un gesto del usuario
            }

            dimensionViewsTouched = true;
            Annotation_Changed(sender, e);
        }

        private void Annotation_Changed(object sender, RoutedEventArgs e)
        {
            if (suppressRecompose || system == null)
            {
                return;
            }

            if (!TryNum(AnnotationScaleBox?.Text, out var scale) || scale <= 0.0)
            {
                SetStatus("La escala de texto debe ser mayor que cero.", true);
                return;
            }

            Recompose();
        }

        /// <summary>Post-type options (DisplayName shown, Id stored) for the basic "Tipo de poste" combo.</summary>
        private List<CatalogOption> BuildPostOptions() => UiSupport.ToOptions(catalog?.PostProfiles);

        /// <summary>The selected post id, or the catalog default if the combo has no selection yet.</summary>
        private string SelectedPostId() => PostBox?.SelectedValue as string ?? defaultPostCatalogId;

        private double SelectedPostCatalogPeralte()
        {
            var width = catalog?.PostProfiles?.FirstOrDefault(profile => string.Equals(
                profile?.Id,
                SelectedPostId(),
                StringComparison.OrdinalIgnoreCase))?.Width ?? 0.0;
            return width > 0.0 ? width : DynamicRackDefaults.DefaultPostPeralte;
        }

        private void PostBox_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            // Ignore the initial selection set during construction and changes applied while syncing a load.
            if (system == null || suppressRecompose)
            {
                return;
            }

            Recompose();
        }

        private void AdvancedToggle_Changed(object sender, RoutedEventArgs e)
        {
            if (AdvancedPanel != null)
            {
                AdvancedPanel.Visibility = AdvancedToggle.IsChecked == true ? Visibility.Visible : Visibility.Collapsed;
            }
        }

        // ---- Build / edit ----

        private void Update_Click(object sender, RoutedEventArgs e)
        {
            Recompose();
        }

        /// <summary>
        /// Recalcula y, además, declara la FRESCURA del preview (ADR-0029 D4).
        ///
        /// <para>Cuando la captura actual es inválida, el núcleo sale temprano SIN tocar el lienzo, así que el dibujo
        /// anterior sigue en pantalla. Esa semántica se conserva a propósito —el contrato dice que no se borra un
        /// preview válido solo por homogeneidad— pero deja de ser muda: la imagen queda marcada como el último
        /// cálculo válido y las cinco acciones que materializan se apagan con ese motivo.</para>
        /// </summary>
        private bool Recompose(bool forceRebuild = false)
        {
            RecomputeCount++; // I-53D (D-32): every recomposition of the window is a recompute of the rack
            var recomputed = RecomposeCore(forceRebuild);

            // Solo es «obsoleto» si hay algo anterior que mirar: sin modelo previo el lienzo está vacío y el estado
            // correcto es «no disponible», no «obsoleto».
            previewIsStale = !recomputed && system != null;
            UpdateDrawButtons();

            if (previewIsStale && StatusText != null && !StatusText.Text.Contains(StalePreviewNotice))
            {
                StatusText.Text = StatusText.Text + "  " + StalePreviewNotice;
            }

            return recomputed;
        }

        private bool RecomposeCore(bool forceRebuild = false)
        {
            if (!TryReadFrontInputs(out var palletTolerance, out var error))
            {
                SetStatus(error, true);
                return false;
            }

            if (!TryReadInputs(out var pallet, out var palletsDeep, out error))
            {
                SetStatus(error, true);
                return false;
            }

            DynamicDepthLayout depthLayout;
            try
            {
                depthLayout = DynamicDepthGeometry.Resolve(
                    matrix.Fronts.Select(row => new DynamicRackFrontDesign
                    {
                        PalletsDeep = row.PalletsDeep,
                        DepthStartPosition = row.DepthStartPosition
                    }),
                    palletsDeep);
                palletsDeep = depthLayout.TotalPositions;
                PalletsDeepBox.Text = palletsDeep.ToString(CultureInfo.InvariantCulture);
            }
            catch (ArgumentException ex)
            {
                SetStatus(ex.Message, true);
                return false;
            }

            if (!TryReadHeightInputs(out var levels, out var firstLevel, out var beamDepth, out error))
            {
                SetStatus(error, true);
                return false;
            }

            if (!TryReadPostPeralte(out var postPeralte, out error))
            {
                SetStatus(error, true);
                return false;
            }

            try
            {
                beamDepth = DynamicLoadBeamGeometry.ResolveBeamDepth(
                    catalog,
                    DynamicRackDefaults.InOutBeamCatalogId,
                    beamDepth);
                BeamDepthBox.Text = Num(beamDepth);
                computedHeaderHeight = ComputeHeaderHeight(pallet, palletsDeep, levels, firstLevel, beamDepth);

                // A full rebuild (BuildDefault, from scratch) is only needed when the pallet or the number of fondos
                // changes — that changes the module SEQUENCE. When only the height inputs change (niveles / peralte /
                // 1er nivel / altura manual, or the post), update the header height IN PLACE so the per-module edits
                // (custom fondo/length, cabeceras) survive instead of reverting to the calculated defaults.
                var mustRebuild = forceRebuild || DynamicEditorDesignAssembler.MustRebuild(system, pallet, depthLayout);

                // I-53D (OD-2.b): a pallet/fondos change rebuilds the module sequence through Application's rebuild with
                // reconciliation —the previous intents by the resolver's snapshot, BuildDefault, and every customization
                // carried by ModuleId + Kind, adapted or reported lost— which also advances the batch generation and drops a
                // remembered source and explicit destinations. An explicit «Restaurar estándar» (forceRebuild) rebuilds
                // WITHOUT intents: it is meant to reset everything.
                DynamicRackRebuildResult rebuild = null;
                // I-76: the cabecera template of the rack is of the rack, not of its modules: a rebuild keeps it.
                var cabeceraTemplate = system?.CabeceraTemplate;
                if (mustRebuild)
                {
                    rebuild = DynamicRackRebuild.Rebuild(
                        system,
                        headerBatch,
                        new DynamicRackRebuildRequest
                        {
                            Pallet = pallet,
                            DepthLayout = depthLayout,
                            HeaderPostCatalogId = SelectedPostId(),
                            HeaderHeight = computedHeaderHeight,
                            PostPeralte = postPeralte,
                            LoadLevels = levels,
                            FirstLevelHeight = firstLevel,
                            BeamDepth = beamDepth,
                            RestoreStandard = forceRebuild
                        },
                        builder,
                        resolver);
                    system = rebuild.System;
                }
                else
                {
                    assembler.UpdateHeaderHeightInPlace(system, computedHeaderHeight, SelectedPostId());
                }

                builder.ApplyPostPeralte(system, postPeralte);
                system.CabeceraTemplate = cabeceraTemplate;

                ApplySeparatorOverrides();
                ApplyDerivedPostOptions();
                ApplyHeightOverride();
                design = assembler.BuildDesign(
                    system,
                    matrix,
                    levels,
                    firstLevel,
                    beamDepth,
                    SelectedPostId(),
                    depthLayout.TotalPositions,
                    postPeralte,
                    palletTolerance,
                    ReadAnnotationOptions(),
                    safetySelections);
                var resolution = resolver.Resolve(design);
                system = resolution.System;
                system.Name = NameBox?.Text?.Trim();
                RefreshFrontRows(system.Fronts);
                computedHeaderHeight = DynamicCabeceraTemplate.HeightOverride(system.CabeceraTemplate, system.ManualHeaderHeightOverride)
                                       ?? resolution.Height.HeaderHeight;
                selectedModule = null;
                BindModules();
                UpdateSelectedPanel();
                UpdateSummary();
                DrawSideView();
                if (rebuild == null)
                {
                    SetStatus("Altura actualizada; se conservaron los módulos (fondos y cabeceras).", false);
                }
                else
                {
                    ReportRebuild(rebuild, forceRebuild);
                }

                return true;
            }
            catch (Exception ex)
            {
                system = null;
                ModulesGrid.ItemsSource = null;
                PreviewCanvas.Children.Clear();
                RefreshHeaderBatchPanel();
                SetStatus("No se pudo generar el sistema: " + ex.Message, true);
                return false;
            }
        }

        /// <summary>
        /// I-33 — niveles efectivos POR FRENTE, desde la autoridad compartida. Es la lista que consumen la guía y las
        /// demás rejillas frente × nivel del diálogo. Un frente EN BLANCO aporta CERO, así que su columna se dibuja sin
        /// celdas. Nunca es la lista de N+1 postes: esa es otra cosa y tiene su propio método.
        /// </summary>
        internal IReadOnlyList<int> SafetyLevelsPerFrente()
        {
            var levels = system?.Fronts.Count > 0
                ? DynamicFrontActivation.EffectiveLevelsPerFront(system).ToList()
                : matrix.EffectiveLevelCounts().ToList();
            if (levels.Count == 0)
            {
                levels.Add(Math.Max(1, system?.LoadBeamLevels.Count ?? 1));
            }

            return levels;
        }

        /// <summary>
        /// I-33 — niveles efectivos POR POSTE (N frentes ⇒ N+1 postes), por la regla canónica «el frente adyacente más
        /// alto manda» que usa el dibujo. Es la lista que consume EXCLUSIVAMENTE el desviador.
        /// <para>
        /// Antes el Dinámico entregaba su lista por FRENTE marcada como por poste, así que el último poste caía
        /// artificialmente a 1 nivel y los interiores vecinos de un frente más alto perdían niveles que el dibujo sí
        /// colocaba — el mismo defecto de contrato que PB-002 corrigió en Push Back. Entregar la lista por poste NO
        /// cambia la lectura de la celda en el dibujo (<c>DesviadorCellsAreByPost</c> sigue en false para el Dinámico):
        /// solo corrige la FORMA de la rejilla, y no toca el selector de lado, que el Dinámico conserva.
        /// </para>
        /// </summary>
        internal IReadOnlyList<int> DesviadorLevelsPerPost()
            => DynamicFrontActivation.EffectiveLevelsPerPost(SafetyLevelsPerFrente());

        private void Safety_Click(object sender, RoutedEventArgs e)
        {
            var elements = (catalog?.SafetyElements ?? new List<SafetyElementCatalogEntry>())
                .Where(element => element != null
                                  && (SelectiveSafetyDefaults.IsType(element.Type, SelectiveSafetyDefaults.BotaType)
                                      || SelectiveSafetyDefaults.IsType(element.Type, SelectiveSafetyDefaults.LateralType)
                                      || SelectiveSafetyDefaults.IsType(element.Type, SelectiveSafetyDefaults.DesviadorType)
                                      || SelectiveSafetyDefaults.IsType(element.Type, SelectiveSafetyDefaults.DefensaType)
                                      || SelectiveSafetyDefaults.IsType(element.Type, SelectiveSafetyDefaults.GuiaType)))
                .ToList();
            var postCount = Math.Max(2, (system?.Fronts.Count ?? matrix.Count) + 1);
            var levels = SafetyLevelsPerFrente();
            var intro = "Izquierda es la salida y derecha la entrada. La selección se proyecta en lateral, frontal y "
                        + "planta: el protector lateral reemplaza las botas del mismo poste y los desviadores respetan "
                        + "la matriz frente por nivel. La defensa de montacargas permite longitud independiente en "
                        + "salida y entrada por poste. La guía se coloca por frente y nivel únicamente en la entrada. "
                        + "El BOM conserva el conteo físico sin duplicar vistas.";
            var dialog = new SelectiveSafetyWindow(
                elements,
                safetySelections,
                postCount: postCount,
                // Por FRENTE: guía y demás rejillas frente × nivel.
                levelsPerFrente: levels,
                fondoCount: 1,
                catalog: catalog,
                // Ya no hay camino de fallback para el desviador: recibe su lista por poste explícita (abajo), así que
                // esta bandera —que solo gobierna ese fallback— deja de aplicar al Dinámico.
                fallbackLevelsArePerPost: false,
                introduction: intro,
                includeDefensa: true,
                includeGuia: true,
                useDynamicSafetyDefaults: true,
                // El Dinamico conserva el vocabulario por UBICACION que tiene hoy. Llego como efecto colateral
                // de I-42 y no hay decision registrada para este sistema, asi que 8.6H lo deja igual y lo declara
                // explicitamente en vez de arrastrarlo por omision (I-43, gate 8.6H, R2-10).
                bootUsesPlacementNames: true,
                // Por POSTE y SOLO para el desviador; la forma de la rejilla no decide nada más.
                desviadorLevelsPerPost: DesviadorLevelsPerPost(),
                // I-64, cuarta tanda (decision of the Owner, 2026-11-26): a desviador chosen here for the first time is read by post.
                newDesviadorByPost: true,
                allowBlankFrontColumns: true,
                // El Dinámico SÍ elige cara de pasillo: el selector queda visible (default explícito por claridad).
                showDesviadorSide: true) { Owner = this };
            var accepted = SafetyWindowDialog != null ? SafetyWindowDialog(dialog) : dialog.ShowDialog(); // T6 seg: test seam
            if (accepted != true)
            {
                return;
            }

            safetySelections.Clear();
            safetySelections.AddRange(dialog.Result.Select(selection => selection.DeepCopy()));
            UpdateSafetyButton();
            Recompose();
        }

        private void PostPeralte_Changed(object sender, RoutedEventArgs e)
        {
            if (system == null || suppressRecompose)
            {
                return;
            }

            Recompose();
        }

        /// <summary>
        /// T6 seg (I-64, sexta tanda) — seam de prueba de «Elementos de seguridad…», como el <c>SafetyWindowDialog</c> del editor clásico de Push
        /// Back: sustituye UNICAMENTE el <c>ShowDialog</c>; el dialogo que recibe es el real, construido con los argumentos que ve el usuario.
        /// </summary>
        internal Func<SelectiveSafetyWindow, bool?> SafetyWindowDialog;

        // T6 seg (the Owner, 2026-11-27: «Solo lo que dibuja»): only the families that place something in the drawing; one kept with everything
        // off is not counted. The levels and the posts are the ones the dialog opens with.
        private void UpdateSafetyButton()
        {
            var posts = Math.Max(2, (system?.Fronts.Count ?? matrix.Count) + 1);
            var levels = SafetyLevelsPerFrente();
            var count = safetySelections.Count(s => DynamicEditorSafety.Draws(s) && SelectiveSafetyWindow.PlacesSomething(s, catalog?.SafetyElements,
                levels, _ => DesviadorLevelsPerPost(), posts, lateralFollowsTheRuleOfTheEnds: true));
            SafetyButton.Content = count > 0
                ? "Elementos de seguridad (" + count.ToString(CultureInfo.InvariantCulture) + ")…"
                : "Elementos de seguridad…";
        }

        private void ModulesGrid_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            selectedModule = ModulesGrid.SelectedItem as DynamicRackModule;
            UpdateSelectedPanel();
            DrawSideView();
        }

        private void ApplyModule_Click(object sender, RoutedEventArgs e)
        {
            if (selectedModule == null || system == null)
            {
                return;
            }

            if (!TryNum(ModuleLengthBox.Text, out var length) || length <= 0)
            {
                SetStatus("Longitud inválida (debe ser mayor que cero).", true);
                return;
            }

            var label = KindBox.SelectedItem as string ?? (selectedModule.IsHeader ? KindHeader : KindSeparator);
            var wantsHeader = label == KindHeader;

            selectedModule.Length = length;
            selectedModule.IsManualOverride = true;
            selectedModule.IsCalculated = false;

            if (wantsHeader)
            {
                var index = system.Modules.IndexOf(selectedModule);
                selectedModule.Kind = index == 0
                    ? DynamicRackModuleKind.HeaderStart
                    : index == system.Modules.Count - 1
                        ? DynamicRackModuleKind.HeaderEnd
                        : DynamicRackModuleKind.HeaderIntermediate;

                if (selectedModule.AssociatedFrameConfiguration == null)
                {
                    selectedModule.AssociatedFrameConfiguration = BuildHeaderConfig(Math.Max(length, 1.0));
                    selectedModule.UseCalculatedHeaderConfiguration = true;
                }
            }
            else
            {
                selectedModule.Kind = DynamicRackModuleKind.Separator;
                selectedModule.AssociatedFrameConfiguration = null;
                selectedModule.UseCalculatedHeaderConfiguration = true;
            }

            RefreshModules();
            BindModules();
            UpdateSelectedPanel();
            UpdateSummary();
            DrawSideView();
            SetStatus("Módulo actualizado.", false);
        }

        /// <summary>
        /// «Editar cabecera» — EDIT, the degenerate case of DISTRIBUTE (Proposal V2 §7.4, §7.12; L-1).
        /// <para>
        /// The configurator never sees the live cabecera: it opens on a COPY (the canonical clone, I-17), in the advanced editor
        /// when the cabecera is already custom, and what it leaves when it closes —<c>window.Configuration</c>, read after the
        /// rack-wide peralte is stamped on it— is the data of the EDIT. The window decides nothing else: whether the cabecera
        /// becomes custom, its manual length, the copy and the commit are Application's, through the same gesture as
        /// «Aplicar origen a destinos». Closing the configurator without a change is not an operation.
        /// </para>
        /// </summary>
        private void EditHeader_Click(object sender, RoutedEventArgs e)
        {
            BeginHeaderBatchGesture("editar");
            if (system == null || selectedModule == null || !selectedModule.IsHeader)
            {
                HeaderBatchLog.Add("sin-cabecera");
                SetStatus("Selecciona un módulo de cabecera para editarlo.", true);
                return;
            }

            // L-1: a copy of the configuration in force (or a fresh calculated one when the module has none), never the live
            // instance, so nothing the configurator does reaches the rack before the commit.
            var live = selectedModule.AssociatedFrameConfiguration;
            var seed = live != null ? Clone(live) : BuildHeaderConfig(Math.Max(selectedModule.Length, 1.0));
            var alreadyCustom = live != null && !selectedModule.UseCalculatedHeaderConfiguration;

            // Snapshot before the dialog: closing it without editing is not an edit.
            var beforeEdit = new RackProjectStore().Serialize(RackProject.ForSelective(seed));

            var edited = ShowHeaderConfigurator(seed, alreadyCustom);
            if (edited == null)
            {
                HeaderBatchLog.Add("sin-cambios");
                SetStatus("Cabecera sin cambios.", false);
                return;
            }

            // The dynamic editor owns one rack-wide post PERALTE. The individual header editor may display it, but cannot
            // create a conflicting value for just one module: it is stamped on the RESULT before comparing (§7.12.6).
            if (TryNum(PostPeralteBox?.Text, out var globalPostPeralte) && globalPostPeralte > 0.0)
            {
                edited.PostPeralte = globalPostPeralte;
            }

            if (new RackProjectStore().Serialize(RackProject.ForSelective(edited)) == beforeEdit)
            {
                HeaderBatchLog.Add("sin-cambios");
                SetStatus("Cabecera sin cambios.", false);
                return;
            }

            RunHeaderBatch(DynamicHeaderBatchRequest.Edit(edited, selectedModule.ModuleId));
        }

        /// <summary>
        /// Open the shared configurator on <paramref name="copy"/> and return the configuration that is ACTUALLY effective when
        /// it closes (L-1): read off the window, never assumed to be the instance handed in, because the ViewModel REPLACES its
        /// configuration on «Aplicar» of the quick mode, «Restaurar estándar» and opening a project. An already custom cabecera
        /// opens in the ADVANCED editor: the quick mode's «Aplicar» rebuilds the cabecera from the template and would drop
        /// everything else the user had confirmed. The mode is chosen through the ViewModel's public property; the shared
        /// window is not touched.
        /// </summary>
        private RackFrameConfiguration ShowHeaderConfigurator(RackFrameConfiguration copy, bool alreadyCustom)
        {
            var window = new RackFrameConfiguratorWindow(copy) { Owner = this };
            window.ViewModel.IsAdvancedEditor = alreadyCustom;

            if (HeaderConfiguratorPresenter != null)
            {
                HeaderConfiguratorPresenter(window);
            }
            else
            {
                window.ShowDialog();
            }

            return window.Configuration;
        }

        private void RestoreDefault_Click(object sender, RoutedEventArgs e)
        {
            // Explicit "restore standard": a full rebuild that DOES discard the per-module overrides.
            Recompose(forceRebuild: true);
        }

        // ---- I-53D: reutilizar y distribuir cabeceras de modulo (ID6 REUSE + ID7 BATCH DISTRIBUTION; ADR-0037) ----

        /// <summary>
        /// The runtime state Application keeps for the cabecera batch of this editor (Proposal V2 §7.5, §7.6): the rebuild
        /// generation, the remembered source ADDRESS and «Cabeceras destino». The window owns one and only hands it to
        /// Application, which advances the generation on every rebuild and drops what named the previous sequence. Nothing in
        /// it is persisted, and loading another design forgets the source and the chosen destinations.
        /// </summary>
        private readonly DynamicHeaderBatchState headerBatch = new DynamicHeaderBatchState();

        /// <summary>True while «Cabeceras destino» is rebuilt, so repopulating its boxes does not look like clicks.</summary>
        private bool buildingModuleTargets;

        /// <summary>
        /// Test seam: how the configurator window is SHOWN. Production shows it modally; a test drives the REAL window and its
        /// REAL ViewModel without a modal loop. The mode choice and the read-back are not part of the seam, so a test exercises
        /// the statements production runs (the pattern of Push Back, I-40, and of the Selectivo, I-53S).
        /// </summary>
        internal Action<RackFrameConfiguratorWindow> HeaderConfiguratorPresenter { get; set; }

        /// <summary>Test seam: the batch state (generation, remembered source, module targets).</summary>
        internal DynamicHeaderBatchState HeaderBatchStateForTest => headerBatch;

        /// <summary>Test seam: the Outcome Application produced for the last cabecera gesture; null when the gesture ended with
        /// no outcome (no source, no cabecera selected, the configurator closed without changes, or no resolved system).</summary>
        internal HeaderBatchOutcome<DynamicHeaderAddress> LastHeaderBatchOutcome { get; private set; }

        /// <summary>
        /// Test seam: the phases the last cabecera gesture went through, in order — <c>gesto:*</c>, <c>sin-cabecera</c>,
        /// <c>sin-cambios</c>, <c>sin-origen</c>, <c>fin:*</c>, <c>plan:*</c>, <c>recompute:aplicacion</c>, <c>outcome:*</c>.
        /// Cleared at the start of every gesture.
        /// </summary>
        internal List<string> HeaderBatchLog { get; } = new List<string>();

        /// <summary>
        /// Test seam (D-32): how many recomputes of the rack ran, counted where each one happens — every recomposition of the
        /// window (<see cref="Recompose(bool)"/>), every refresh of the modules the window runs itself, and the one Application
        /// runs inside a committed MUTATE. Application has no counter of its own and its builder is sealed, so its recompute is
        /// counted at the only place that runs it: <see cref="DynamicHeaderBatch.Apply"/> recomputes once after a commit and
        /// never otherwise.
        /// </summary>
        internal int RecomputeCount { get; private set; }

        /// <summary>Test seam (D-33): the result of the last rebuild, as Application reported it; null before any rebuild of the
        /// rack shown (a loaded design has not been rebuilt).</summary>
        internal DynamicRackRebuildResult LastRebuildResult { get; private set; }

        /// <summary>
        /// «Tomar como origen»: remember the ADDRESS of the selected cabecera module, signed with the sequence in force. It copies
        /// nothing, changes no geometry and recomputes nothing: the configuration is captured when the user applies, so an edit
        /// of the source made in between is what gets distributed. Whether the module can be a source is decided then.
        /// </summary>
        private void TakeHeaderSource_Click(object sender, RoutedEventArgs e)
        {
            if (system == null || selectedModule == null || !selectedModule.IsHeader)
            {
                SetStatus("Selecciona un módulo de cabecera para tomarlo como origen.", true);
                return;
            }

            headerBatch.RememberSource(system, selectedModule.ModuleId);
            RefreshHeaderSource();
            SetStatus("Origen: " + selectedModule.ModuleId + ". Al aplicar se usa la cabecera que ese módulo tenga en ese momento.", false);
        }

        /// <summary>
        /// «Aplicar origen a destinos» — DISTRIBUTE: the remembered source to «Cabeceras destino» as they stand. «Actual» is the
        /// module selected now; every recomposition clears the selection, and the window hands that as it is —Application
        /// answers <c>NoTargets</c>— instead of re-aiming it at a module that merely looks like the previous one.
        /// </summary>
        private void ApplyHeaderBatch_Click(object sender, RoutedEventArgs e)
        {
            BeginHeaderBatchGesture("distribuir");
            if (headerBatch.Source == null)
            {
                HeaderBatchLog.Add("sin-origen");
                SetStatus("Primero toma una cabecera como origen con «Tomar como origen».", true);
                return;
            }

            RunHeaderBatch(DynamicHeaderBatchRequest.Distribute(headerBatch.Source, headerBatch.Targets, selectedModule?.ModuleId));
        }

        private void BeginHeaderBatchGesture(string kind)
        {
            HeaderBatchLog.Clear();
            LastHeaderBatchOutcome = null;
            HeaderBatchLog.Add("gesto:" + kind);
        }

        /// <summary>
        /// The ONE cabecera gesture of the Dinamico (Proposal V2 §7.8), shared by EDIT («Editar cabecera») and DISTRIBUTE
        /// («Aplicar origen a destinos»):
        /// <code>
        /// request → PREPARE (pure) → no plan | Rejected | Prepared → MUTATE + the ONE recompute (both Application's) → Outcome
        /// </code>
        /// There is no confirmation step: the plan of the Dinamico carries no notice (G6), so nothing is ever asked and no gesture
        /// can end cancelled. Nothing runs between PREPARE and MUTATE, and MUTATE still verifies the signature before its first
        /// write. The window sets no flag and runs no recompute of its own: after a commit it only shows what Application left.
        /// </summary>
        private void RunHeaderBatch(DynamicHeaderBatchRequest request)
        {
            var preparation = DynamicHeaderBatch.Prepare(system, headerBatch, request);
            if (preparation.PreconditionFailure.HasValue)
            {
                HeaderBatchLog.Add("fin:" + preparation.PreconditionFailure.Value);
                SetStatus("No se aplicó nada: el rack todavía no tiene geometría resuelta. Corrige primero los datos del rack.", true);
                return;
            }

            HeaderBatchLog.Add("plan:" + DescribePlan(preparation.Plan));
            var outcome = DynamicHeaderBatch.Apply(preparation, system, headerBatch, builder);
            if (outcome is HeaderBatchOutcome<DynamicHeaderAddress>.Committed)
            {
                // Application ran the recompute inside this MUTATE (ApplyPostPeralte + Refresh): exactly one per commit.
                RecomputeCount++;
                HeaderBatchLog.Add("recompute:aplicacion");
                BindModules();
                UpdateSelectedPanel();
                UpdateSummary();
                DrawSideView();
            }

            HeaderBatchLog.Add("outcome:" + DescribeOutcome(outcome));
            LastHeaderBatchOutcome = outcome;
            ReportHeaderBatch(outcome, request.Operation);
        }

        /// <summary>
        /// What the gesture tells the user, from the Outcome Application produced: the modules that received a copy and every
        /// omission with its reason, or the rejection in words. It goes to the status band, which is always visible and never
        /// modal.
        /// </summary>
        private void ReportHeaderBatch(HeaderBatchOutcome<DynamicHeaderAddress> outcome, DynamicHeaderBatchOperation operation)
        {
            switch (outcome)
            {
                case HeaderBatchOutcome<DynamicHeaderAddress>.Committed committed:
                    var applied = string.Join(", ", committed.Applied.Select(address => address.ModuleId));
                    var edited = operation == DynamicHeaderBatchOperation.Edit
                        ? system?.Modules.FirstOrDefault(module => module.ModuleId == applied)
                        : null;
                    var text = operation == DynamicHeaderBatchOperation.Edit
                        ? "Cabecera del módulo " + applied + " actualizada"
                          + (edited == null ? "." : " (fondo " + edited.Length.ToString("0.##", CultureInfo.InvariantCulture) + " in).")
                        : string.Format(
                            CultureInfo.InvariantCulture,
                            "Cabecera aplicada en {0} módulo(s): {1}.",
                            committed.Applied.Count,
                            applied);
                    if (committed.Omitted.Count > 0)
                    {
                        text += " Omitidos: " + string.Join("; ", committed.Omitted.Select(omission =>
                            omission.Address.ModuleId + " (" + DescribeOmission(omission.Reason) + ")")) + ".";
                    }

                    // Leaving out the source itself is expected; leaving out a destination that is not drawn is worth noticing.
                    SetStatus(text, committed.Omitted.Any(omission => omission.Reason != HeaderOmissionReason.IsSource));
                    break;
                case HeaderBatchOutcome<DynamicHeaderAddress>.Rejected rejected:
                    SetStatus(DescribeRejection(rejected.Code, operation), true);
                    break;
                case HeaderBatchOutcome<DynamicHeaderAddress>.Cancelled _:
                    SetStatus("Cancelado: no se aplicó ninguna copia de la cabecera.", false);
                    break;
            }
        }

        private static string DescribeOmission(HeaderOmissionReason reason)
        {
            switch (reason)
            {
                case HeaderOmissionReason.IsSource:
                    return "es el origen";
                case HeaderOmissionReason.NotPhysicallyPresent:
                    return "no se dibuja";
                default:
                    return "no existe";
            }
        }

        private static string DescribeRejection(HeaderRejectionCode code, DynamicHeaderBatchOperation operation)
        {
            switch (code)
            {
                case HeaderRejectionCode.StaleTargets:
                    return "No se aplicó nada: el rack cambió desde que elegiste el origen o los destinos. Vuelve a elegirlos.";
                case HeaderRejectionCode.SourceNotFound:
                    return "No se aplicó nada: el origen ya no es una cabecera del rack. Toma otro origen.";
                case HeaderRejectionCode.SourceUnusable:
                    return operation == DynamicHeaderBatchOperation.Edit
                        ? "No se aplicó nada: la cabecera editada no es utilizable."
                        : "No se aplicó nada: el origen no es una cabecera personalizada utilizable. Personalízala primero o toma otra.";
                case HeaderRejectionCode.NoTargets:
                    return "No se aplicó nada: no hay destinos. Selecciona una cabecera o elige «Cabeceras destino».";
                case HeaderRejectionCode.MalformedTarget:
                    return "No se aplicó nada: uno de los destinos no es una cabecera del rack.";
                case HeaderRejectionCode.NoApplicableTargets:
                    return "No se aplicó nada: ningún destino puede recibirla (el único destino es el origen o no se dibuja).";
                default:
                    return "No se aplicó nada: un destino tiene una longitud inválida.";
            }
        }

        private static string DescribePlan(HeaderBatchPlan<DynamicHeaderAddress> plan)
        {
            switch (plan)
            {
                case HeaderBatchPlan<DynamicHeaderAddress>.Prepared prepared:
                    return string.Format(
                        CultureInfo.InvariantCulture,
                        "preparado:{0}|omitidos:{1}|confirmacion={2}",
                        string.Join(",", prepared.Targets.Select(address => address.ModuleId)),
                        string.Join(",", prepared.Omitted.Select(omission => omission.Address.ModuleId + ":" + omission.Reason)),
                        prepared.RequiresConfirmation);
                case HeaderBatchPlan<DynamicHeaderAddress>.Rejected rejected:
                    return "rechazado:" + rejected.Code;
                default:
                    return "desconocido";
            }
        }

        private static string DescribeOutcome(HeaderBatchOutcome<DynamicHeaderAddress> outcome)
        {
            switch (outcome)
            {
                case HeaderBatchOutcome<DynamicHeaderAddress>.Committed committed:
                    return "committed:" + string.Join(",", committed.Applied.Select(address => address.ModuleId));
                case HeaderBatchOutcome<DynamicHeaderAddress>.Rejected rejected:
                    return "rechazado:" + rejected.Code;
                default:
                    return "cancelado";
            }
        }

        /// <summary>
        /// The window's own refresh of the module sequence (an in-place module edit, «Calculada», a derived-post option): the
        /// builder's <c>Refresh</c>, counted like every other recompute of the rack (D-32).
        /// </summary>
        private void RefreshModules()
        {
            RecomputeCount++;
            builder.Refresh(system);
        }

        /// <summary>
        /// What a rebuild tells the user (OD-2.b): Application's own sentence (<see cref="DynamicRackRebuildResult.Describe"/>)
        /// on the status line and in the rebuild report, which stays visible after other messages replace the status line; a
        /// customization lost against the user's wish (<c>LostAnything</c>) is shown as a warning.
        /// </summary>
        private void ReportRebuild(DynamicRackRebuildResult rebuild, bool restoreStandard)
        {
            LastRebuildResult = rebuild;
            ShowRebuildReport(rebuild);

            var report = rebuild.Describe();
            if (string.IsNullOrEmpty(report))
            {
                SetStatus("Vista recalculada (layout estándar).", false);
                return;
            }

            var text = (restoreStandard ? "Vista recalculada (layout estándar): " : "Vista recalculada: ") + report + ".";
            if (rebuild.Reconciliation.LostAnything)
            {
                UiSupport.SetStatus(StatusText, text, EditorStatusSeverity.Warning);
            }
            else
            {
                SetStatus(text, false);
            }
        }

        /// <summary>The report of the last rebuild, or nothing: collapsed when that rebuild had nothing to say.</summary>
        private void ShowRebuildReport(DynamicRackRebuildResult rebuild)
        {
            if (RebuildReportText == null)
            {
                return;
            }

            var report = rebuild?.Describe();
            if (string.IsNullOrEmpty(report))
            {
                RebuildReportText.Text = string.Empty;
                RebuildReportText.Visibility = Visibility.Collapsed;
                return;
            }

            UiSupport.SetStatus(
                RebuildReportText,
                "Última reconstrucción: " + report + ".",
                rebuild.Reconciliation.LostAnything ? EditorStatusSeverity.Warning : EditorStatusSeverity.Info);
            RebuildReportText.Visibility = Visibility.Visible;
        }

        /// <summary>The source caption and «Cabeceras destino», refreshed whenever the modules shown change.</summary>
        private void RefreshHeaderBatchPanel()
        {
            RefreshHeaderSource();
            RefreshModuleTargets();
        }

        /// <summary>
        /// The caption of the remembered source. It reads the rack in force to SAY what that address designates today —a custom
        /// cabecera, a calculated one, or nothing usable because the sequence changed—; whether it can be a source is decided by
        /// PREPARE when the user applies.
        /// </summary>
        private void RefreshHeaderSource()
        {
            if (HeaderSourceText == null)
            {
                return;
            }

            var source = headerBatch.Source;
            if (source == null)
            {
                HeaderSourceText.Text = "Sin origen.";
                return;
            }

            var moduleId = source.Address.ModuleId;
            var module = system?.Modules.FirstOrDefault(candidate => candidate.ModuleId == moduleId);
            var condition = system == null
                ? "sin rack resuelto"
                : source.Signature != DynamicHeaderBatch.SequenceSignature(system, headerBatch.Generation)
                    ? "el rack cambió: vuelve a tomarlo"
                    : module == null || !module.IsHeader
                        ? "ya no es una cabecera"
                        : !module.UseCalculatedHeaderConfiguration && module.AssociatedFrameConfiguration != null
                            ? "personalizada"
                            : "calculada: todavía no sirve de origen";
            HeaderSourceText.Text = "Origen: " + moduleId + " (" + condition + ").";
        }

        /// <summary>
        /// Rebuild «Cabeceras destino» from <see cref="DynamicModuleTargets"/>, with the popup grammar of the Selectivo: «Actual»
        /// and «Todas» are actions, and there is one box per cabecera module of the rack shown. A box shows what the choice names
        /// —none for «Actual», every cabecera for «Todas», the chosen ones otherwise— and a toggle hands exactly the boxes that
        /// are on to Application, signed with the sequence in force. Choosing destinations changes no geometry: no recompute.
        /// </summary>
        private void RefreshModuleTargets()
        {
            if (ModuleTargetsList == null || ModuleTargetsButton == null)
            {
                return;
            }

            buildingModuleTargets = true;
            try
            {
                ModuleTargetsList.Children.Clear();
                var targets = headerBatch.Targets;
                var isCurrent = targets.Mode == DynamicModuleTargetMode.FollowCurrent;
                var isAll = targets.Mode == DynamicModuleTargetMode.All;

                var actual = new Button
                {
                    Content = isCurrent ? "✓ Actual" : "Actual",
                    HorizontalContentAlignment = HorizontalAlignment.Left,
                    Margin = new Thickness(0, 0, 0, 4),
                    Padding = new Thickness(6, 2, 6, 2),
                    ToolTip = "Solo la cabecera seleccionada; sigue a la selección."
                };
                actual.Click += (s, e) =>
                {
                    if (!buildingModuleTargets)
                    {
                        headerBatch.Targets.FollowCurrentModule();
                        RefreshModuleTargets();
                    }
                };
                ModuleTargetsList.Children.Add(actual);

                var all = new Button
                {
                    Content = isAll ? "✓ Todas" : "Todas",
                    HorizontalContentAlignment = HorizontalAlignment.Left,
                    Margin = new Thickness(0, 0, 0, 6),
                    Padding = new Thickness(6, 2, 6, 2),
                    ToolTip = "Todas las cabeceras del rack; crece con el rack."
                };
                all.Click += (s, e) =>
                {
                    if (!buildingModuleTargets)
                    {
                        headerBatch.Targets.FollowAllModules();
                        RefreshModuleTargets();
                    }
                };
                ModuleTargetsList.Children.Add(all);

                var headers = system?.Modules.Where(module => module != null && module.IsHeader).OrderBy(module => module.Index).ToList()
                              ?? new List<DynamicRackModule>();
                foreach (var header in headers)
                {
                    var box = new CheckBox
                    {
                        Content = header.ModuleId,
                        IsChecked = isAll || targets.ExplicitModuleIds.Contains(header.ModuleId),
                        Margin = new Thickness(0, 0, 0, 2)
                    };
                    box.Checked += ModuleTarget_Toggled;
                    box.Unchecked += ModuleTarget_Toggled;
                    ModuleTargetsList.Children.Add(box);
                }

                var chosen = targets.ExplicitModuleIds;
                ModuleTargetsButton.Content = isCurrent
                    ? "Actual"
                    : isAll
                        ? "Todas"
                        : chosen.Count == 0
                            ? "Ninguna"
                            : string.Join(", ", chosen);
            }
            finally
            {
                buildingModuleTargets = false;
            }
        }

        private void ModuleTarget_Toggled(object sender, RoutedEventArgs e)
        {
            if (buildingModuleTargets || system == null)
            {
                return;
            }

            var chosen = ModuleTargetsList.Children.OfType<CheckBox>()
                .Where(box => box.IsChecked == true)
                .Select(box => box.Content as string)
                .ToList();
            headerBatch.Targets.SetTargetModules(chosen, system, headerBatch.Generation);
            RefreshModuleTargets();
        }

        private RackFrameConfiguration BuildHeaderConfig(double depth)
        {
            var postPeralte = TryNum(PostPeralteBox?.Text, out var value) && value > 0.0
                ? value
                : SelectedPostCatalogPeralte();
            return builder.BuildHeaderConfiguration(
                RackFrameTemplateCatalog.Default,
                SelectedPostId(),
                computedHeaderHeight,
                depth,
                postPeralte);
        }

        /// <summary>
        /// Computes the header height from the load inputs (DynamicHeaderHeightCalculator) and shows it.
        /// Load height = the pallet height; total depth (the slope run) = the full run length we already
        /// derive (tarimas x fondo + 12"). Levels/first-level/beam-depth come from the new fields.
        /// </summary>
        private double ComputeHeaderHeight(
            PalletSpecification pallet,
            int palletsDeep,
            int levels,
            double firstLevel,
            double beamDepth)
        {
            var totalDepth = palletsDeep * pallet.Depth + 2.0 * DynamicRackDefaults.HeaderEndAllowance;

            var result = DynamicHeaderHeightCalculator.Calculate(pallet.Height, levels, firstLevel, beamDepth, totalDepth);

            // Manual override wins over the derived height, but we still show what the levels would give.
            var manual = ManualHeightToggle?.IsChecked == true && TryNum(ManualHeightBox.Text, out var m) && m > 0.0
                ? m
                : (double?)null;

            ComputedHeightText.Text = manual.HasValue
                ? string.Format(CultureInfo.InvariantCulture, "Altura manual: {0:0.#}\"  (derivada sería {1:0}\")", manual.Value, result.HeaderHeight)
                : string.Format(CultureInfo.InvariantCulture, "Altura calculada: {0:0.#}\" → {1:0}\"  (pendiente {2:0.#}\")", result.TheoreticalHeight, result.HeaderHeight, result.Slope);

            return manual ?? result.HeaderHeight;
        }

        private bool TryReadHeightInputs(out int levels, out double firstLevel, out double beamDepth, out string error)
        {
            levels = 0;
            firstLevel = 0.0;
            beamDepth = 0.0;
            error = null;

            levels = matrix.MaxLoadLevels();
            if (LoadLevelsBox != null)
            {
                LoadLevelsBox.Text = levels.ToString(CultureInfo.InvariantCulture);
            }

            var firstRow = matrix.Fronts.FirstOrDefault();
            if (firstRow == null)
            {
                error = "Se requiere al menos un frente.";
                return false;
            }
            firstRow.EnsureCellCount(firstRow.LoadLevels);
            firstLevel = firstRow.FirstLevelHeight;
            beamDepth = firstRow.Cells[0].InOutBeamDepth;
            BeamDepthBox.Text = Num(beamDepth);

            return true;
        }

        private bool TryReadPostPeralte(out double postPeralte, out string error)
        {
            error = null;
            if (!TryNum(PostPeralteBox?.Text, out postPeralte) || postPeralte <= 0.0)
            {
                error = "El peralte de poste debe ser un número mayor que cero.";
                return false;
            }

            return true;
        }

        private static bool TryOptionalNonNegative(string text, out double value)
        {
            if (string.IsNullOrWhiteSpace(text))
            {
                value = 0.0;
                return true;
            }

            return TryNum(text, out value) && value >= 0.0;
        }

        /// <summary>Read the manual-height toggle/box onto the system (null = derived from levels). Non-destructive.</summary>
        private void ApplyHeightOverride()
        {
            if (system == null)
            {
                return;
            }

            system.ManualHeaderHeightOverride =
                ManualHeightToggle?.IsChecked == true && TryNum(ManualHeightBox.Text, out var h) && h > 0.0 ? h : (double?)null;
        }

        private void ManualHeight_Changed(object sender, RoutedEventArgs e)
        {
            // Changing the header height requires rebuilding the headers at the new height.
            if (system == null || suppressRecompose)
            {
                return;
            }

            Recompose();
        }

        /// <summary>Flush the advanced separator/derived-post override boxes onto the model WITHOUT a destructive rebuild.</summary>
        private void AdvancedOverride_LostFocus(object sender, RoutedEventArgs e)
        {
            if (system == null || suppressRecompose)
            {
                return;
            }

            ApplySeparatorOverrides();
            ApplyDerivedPostOptions();
            UpdateSummary();
            DrawSideView();
        }

        private bool TryReadInputs(out PalletSpecification pallet, out int palletsDeep, out string error)
        {
            pallet = null;
            palletsDeep = 0;
            error = null;

            if (!TryNum(DepthBox.Text, out var depth) || depth <= 0) { error = "Fondo inválido."; return false; }
            if (!UiSupport.TryInt(PalletsDeepBox.Text, out palletsDeep) || palletsDeep < 2)
            {
                error = "Las tarimas de fondo deben ser un entero >= 2.";
                return false;
            }

            var firstRow = matrix.Fronts.FirstOrDefault();
            if (firstRow == null)
            {
                error = "Se requiere al menos un frente.";
                return false;
            }
            firstRow.EnsureCellCount(firstRow.LoadLevels);
            var firstCell = firstRow.Cells[0];
            pallet = new PalletSpecification(
                firstCell.PalletFront,
                depth,
                firstCell.PalletHeight,
                firstCell.PalletWeight,
                "kg");
            return true;
        }

        private bool TryReadFrontInputs(out double palletTolerance, out string error)
        {
            // Kept on the persisted model only for legacy compatibility. The current physical rule is fixed:
            // BFR = pallet front + 2; IN/OUT = BFR x positions + 6.
            palletTolerance = DynamicRackDefaults.DefaultPalletTolerance;
            error = null;

            if (!CommitSelectedFrontEditor(out error))
            {
                return false;
            }

            if (matrix.Count == 0)
            {
                error = "Se requiere al menos un frente.";
                return false;
            }

            foreach (var row in matrix.Fronts)
            {
                if (row.PalletCount < 1)
                {
                    error = "Cada frente requiere al menos una posición de tarima.";
                    return false;
                }

                if (row.LoadLevels < 1)
                {
                    error = "Cada frente requiere al menos un nivel de carga.";
                    return false;
                }

                if (row.PalletsDeep < 2 || row.DepthStartPosition < 1)
                {
                    error = "Cada frente requiere al menos 2 fondos y una posición inicial >= 1.";
                    return false;
                }

                if (row.FirstLevelHeight < 0.0)
                {
                    error = "El inicio del primer larguero debe ser mayor o igual que cero.";
                    return false;
                }

                row.EnsureCellCount(row.LoadLevels);
                if (row.Cells.Take(row.LoadLevels).Any(cell => !cell.IsValid))
                {
                    error = "Revisa los valores de tarima, claro y largueros de cada celda.";
                    return false;
                }
            }

            return true;
        }

        private void FrontCount_Changed(object sender, RoutedEventArgs e)
        {
            ApplyFrontCount();
        }

        private void FrontCount_KeyDown(object sender, KeyEventArgs e)
        {
            if (e.Key != Key.Enter)
            {
                return;
            }

            ApplyFrontCount();
            e.Handled = true;
        }

        private void ApplyFrontCount()
        {
            if (suppressRecompose || FrontCountBox == null)
            {
                return;
            }

            if (!UiSupport.TryInt(FrontCountBox.Text, out var requestedCount) || requestedCount < 1)
            {
                FrontCountBox.Text = matrix.Count.ToString(CultureInfo.InvariantCulture);
                SetStatus("La cantidad de frentes debe ser un entero >= 1.", true);
                return;
            }

            if (!CommitSelectedFrontEditor(out var error))
            {
                FrontCountBox.Text = matrix.Count.ToString(CultureInfo.InvariantCulture);
                SetStatus(error, true);
                return;
            }

            if (requestedCount == matrix.Count)
            {
                FrontCountBox.Text = requestedCount.ToString(CultureInfo.InvariantCulture);
                return;
            }

            matrix.SetFrontCount(requestedCount);
            FrontCountBox.Text = matrix.Count.ToString(CultureInfo.InvariantCulture);
            LoadSelectedFrontEditor();
            RenderFrontMatrix();
            Recompose();
        }

        private void RefreshFrontRows(IList<DynamicRackFront> resolved)
        {
            if (matrix.RefreshFromResolved(resolved))
            {
                LoadSelectedFrontEditor();
                RenderFrontMatrix();
            }
        }

        private void RestoreFrontRows(IEnumerable<DynamicRackFront> resolved)
        {
            matrix.RestoreFromResolved(resolved);
            if (FrontCountBox != null)
            {
                FrontCountBox.Text = matrix.Count.ToString(CultureInfo.InvariantCulture);
            }
            LoadSelectedFrontEditor();
            RenderFrontMatrix();
        }

        private bool CommitSelectedFrontEditor(out string error)
        {
            if (!TryReadSelectedEditor(out var values, out error))
            {
                return false;
            }

            matrix.CommitEditorValues(values);
            UpdateMaximumLevelText();
            return true;
        }

        private bool TryReadSelectedEditor(out DynamicEditorValues values, out string error)
        {
            values = null;
            error = null;
            if (matrix.Count == 0 || SelectedPositionsBox == null || SelectedLevelsBox == null
                || SelectedPalletsDeepBox == null || SelectedDepthStartBox == null || SelectedBeamLengthBox == null)
            {
                return true;
            }

            if (!UiSupport.TryInt(SelectedPositionsBox.Text, out var positions) || positions < 1)
            {
                error = "Las posiciones del frente deben ser un entero >= 1.";
                return false;
            }

            if (!UiSupport.TryInt(SelectedLevelsBox.Text, out var levels) || levels < 1)
            {
                error = "Los niveles del frente deben ser un entero >= 1.";
                return false;
            }

            if (!UiSupport.TryOptionalNum(SelectedBeamLengthBox.Text, out var manual)
                || manual.HasValue && manual.Value <= 0.0)
            {
                error = "El largo manual debe ser un número mayor que cero o quedar vacío.";
                return false;
            }

            if (!UiSupport.TryInt(SelectedPalletsDeepBox.Text, out var palletsDeep) || palletsDeep < 2)
            {
                error = "Los fondos del frente deben ser un entero >= 2.";
                return false;
            }

            if (!UiSupport.TryInt(SelectedDepthStartBox.Text, out var depthStart) || depthStart < 1)
            {
                error = "La posición inicial de fondo debe ser un entero >= 1.";
                return false;
            }

            if (!TryNum(FirstLevelHeightBox?.Text, out var firstLevelHeight) || firstLevelHeight < 0.0)
            {
                error = "El inicio del primer larguero debe ser un número >= 0.";
                return false;
            }

            if (!TryNum(FrontBox?.Text, out var palletFront) || palletFront <= 0.0)
            {
                error = "El frente de tarima debe ser mayor que cero.";
                return false;
            }
            if (!TryNum(PalletHeightBox?.Text, out var palletHeight) || palletHeight <= 0.0)
            {
                error = "El alto de tarima debe ser mayor que cero.";
                return false;
            }
            if (!TryNum(WeightBox?.Text, out var palletWeight) || palletWeight < 0.0)
            {
                error = "El peso de tarima debe ser mayor o igual que cero.";
                return false;
            }
            if (!TryNum(SelectedClearHeightBox?.Text, out var clearHeight) || clearHeight < 0.0)
            {
                error = "El claro libre debe ser mayor o igual que cero.";
                return false;
            }
            if (!(SelectedInOutPeralteBox?.SelectedItem is double inOutBeamDepth) || inOutBeamDepth <= 0.0)
            {
                error = "Selecciona un peralte de larguero IN/OUT.";
                return false;
            }
            if (!(SelectedIntermediatePeralteBox?.SelectedItem is double intermediateBeamDepth)
                || intermediateBeamDepth <= 0.0)
            {
                error = "Selecciona un peralte de larguero intermedio.";
                return false;
            }

            values = new DynamicEditorValues
            {
                PalletCount = positions,
                LoadLevels = levels,
                PalletsDeep = palletsDeep,
                DepthStartPosition = depthStart,
                BeamLengthOverride = manual,
                FirstLevelHeight = firstLevelHeight,
                PalletFront = palletFront,
                PalletHeight = palletHeight,
                PalletWeight = palletWeight,
                ClearHeight = clearHeight,
                InOutBeamCatalogId = SelectedInOutBeamBox?.SelectedValue as string
                                     ?? DynamicRackDefaults.InOutBeamCatalogId,
                InOutBeamDepth = inOutBeamDepth,
                IntermediateBeamCatalogId = SelectedIntermediateBeamBox?.SelectedValue as string
                                             ?? DynamicRackDefaults.IntermediateBeamCatalogId,
                IntermediateBeamDepth = intermediateBeamDepth
            };
            return true;
        }

        private void UpdateMaximumLevelText()
        {
            if (LoadLevelsBox != null && matrix.Count > 0)
            {
                LoadLevelsBox.Text = matrix.MaxLoadLevels().ToString(CultureInfo.InvariantCulture);
            }
        }

        private void LoadSelectedFrontEditor()
        {
            if (matrix.Count == 0 || SelectedPositionsBox == null)
            {
                return;
            }

            matrix.NormalizeSelection();
            var row = matrix.Fronts[matrix.SelectedFrontIndex];
            row.EnsureCellCount(row.LoadLevels);
            var cell = row.Cells[matrix.SelectedLevelIndex];
            ApplyBlankFrontEditability(row.IsActive);
            SelectedFrontText.Text = string.Format(
                CultureInfo.InvariantCulture,
                "Celda: Frente {0} · Nivel {1}{2}",
                matrix.SelectedFrontIndex + 1,
                matrix.SelectedLevelIndex + 1,
                matrix.SelectedCellCount > 1
                    ? " · " + matrix.SelectedCellCount.ToString(CultureInfo.InvariantCulture) + " seleccionadas"
                    : string.Empty);
            SelectedPositionsBox.Text = row.PalletCount.ToString(CultureInfo.InvariantCulture);
            SelectedLevelsBox.Text = Math.Max(1, row.LoadLevels).ToString(CultureInfo.InvariantCulture);
            SelectedPalletsDeepBox.Text = Math.Max(2, row.PalletsDeep).ToString(CultureInfo.InvariantCulture);
            SelectedDepthStartBox.Text = Math.Max(1, row.DepthStartPosition).ToString(CultureInfo.InvariantCulture);
            FirstLevelHeightBox.Text = Num(row.FirstLevelHeight);
            FrontBox.Text = Num(cell.PalletFront);
            PalletHeightBox.Text = Num(cell.PalletHeight);
            WeightBox.Text = Num(cell.PalletWeight);
            SelectedClearHeightBox.Text = Num(cell.ClearHeight);
            SelectedBeamLengthBox.Text = cell.BeamLengthOverride.HasValue ? Num(cell.BeamLengthOverride.Value) : string.Empty;
            SelectedInOutBeamBox.ItemsSource = InOutBeamOptions();
            SelectedInOutBeamBox.SelectedValue = cell.InOutBeamCatalogId;
            SetPeralteOptions(SelectedInOutPeralteBox, cell.InOutBeamCatalogId, cell.InOutBeamDepth);
            SelectedIntermediateBeamBox.ItemsSource = IntermediateBeamOptions();
            SelectedIntermediateBeamBox.SelectedValue = cell.IntermediateBeamCatalogId;
            SetPeralteOptions(SelectedIntermediatePeralteBox, cell.IntermediateBeamCatalogId, cell.IntermediateBeamDepth);
            var bfr = DynamicFrontGeometry.Bfr(cell.PalletFront);
            var requestedBeam = cell.BeamLengthOverride ?? DynamicFrontGeometry.AutoBeamLength(
                cell.PalletFront, row.PalletCount, DynamicRackDefaults.DefaultPalletTolerance);
            var beam = row.BeamLength > 0.0 ? row.BeamLength : requestedBeam;
            SelectedFrontInfo.Text = string.Format(
                CultureInfo.InvariantCulture,
                "Fondos {0}–{1} · BFR {2:0.##}\" · Solicitud nivel {3:0.##}\" · Largo físico frente {4:0.##}\"",
                row.DepthStartPosition,
                row.DepthStartPosition + row.PalletsDeep - 1,
                bfr,
                requestedBeam,
                beam);
        }

        private void SelectedFront_Changed(object sender, RoutedEventArgs e)
        {
            if (suppressRecompose || system == null)
            {
                return;
            }

            if (!CommitSelectedFrontEditor(out var error))
            {
                SetStatus(error, true);
                return;
            }

            Recompose();
        }

        private void ApplyCell_Click(object sender, RoutedEventArgs e) => ApplyEditorScope(DynamicRackCellScope.Cell);

        private void ApplySelectedCells_Click(object sender, RoutedEventArgs e) => ApplyEditorScope(DynamicRackCellScope.Selected);

        private void ApplyLevel_Click(object sender, RoutedEventArgs e) => ApplyEditorScope(DynamicRackCellScope.Level);

        private void ApplyFront_Click(object sender, RoutedEventArgs e) => ApplyEditorScope(DynamicRackCellScope.Front);

        private void ApplyAll_Click(object sender, RoutedEventArgs e) => ApplyEditorScope(DynamicRackCellScope.All);

        private void ApplyFrontData_Click(object sender, RoutedEventArgs e)
            => ApplyFrontDataTo(new[] { matrix.SelectedFrontIndex }, "este frente");

        private void ApplySelectedFrontData_Click(object sender, RoutedEventArgs e)
            => ApplyFrontDataTo(
                matrix.SelectedFrontIndices,
                "los frentes seleccionados");

        private void ApplyAllFrontData_Click(object sender, RoutedEventArgs e)
            => ApplyFrontDataTo(Enumerable.Range(0, matrix.Count), "todos los frentes");

        private void ApplyFrontDataTo(IEnumerable<int> requestedTargets, string description)
        {
            if (!TryReadSelectedEditor(out var values, out var error))
            {
                SetStatus(error, true);
                return;
            }

            var targets = matrix.NormalizeFrontTargets(requestedTargets);
            if (targets.Count == 0)
            {
                SetStatus("Selecciona al menos una celda para identificar sus frentes.", true);
                return;
            }

            var saved = matrix.Snapshot();
            matrix.ApplyFrontValuesTo(values, targets);
            if (!Recompose())
            {
                matrix.Restore(saved);
                matrix.NormalizeSelection();
                LoadSelectedFrontEditor();
                RenderFrontMatrix();
                return;
            }

            SetStatus(string.Format(
                CultureInfo.InvariantCulture,
                "Datos estructurales aplicados a {0} ({1} frente(s)).",
                description,
                targets.Count), false);
        }

        private void ApplyEditorScope(DynamicRackCellScope scope)
        {
            if (suppressRecompose || system == null)
            {
                return;
            }

            if (!TryReadSelectedEditor(out var values, out var error))
            {
                SetStatus(error, true);
                return;
            }

            var saved = matrix.Snapshot();
            var count = matrix.ApplyScope(values, scope);
            UpdateMaximumLevelText();
            if (!Recompose())
            {
                matrix.Restore(saved);
                LoadSelectedFrontEditor();
                RenderFrontMatrix();
                return;
            }

            SetStatus(string.Format(
                CultureInfo.InvariantCulture,
                "Datos aplicados a {0} celda(s).",
                count), false);
        }

        private void RenderFrontMatrix()
        {
            if (DynamicMatrixGrid == null)
            {
                return;
            }

            DynamicMatrixGrid.Children.Clear();
            DynamicMatrixGrid.RowDefinitions.Clear();
            DynamicMatrixGrid.ColumnDefinitions.Clear();
            DynamicMatrixGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(64.0) });
            foreach (var _ in matrix.Fronts)
            {
                DynamicMatrixGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(118.0) });
            }

            var levels = matrix.MaxLoadLevels();
            DynamicMatrixGrid.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
            for (var level = 0; level < levels; level++)
            {
                DynamicMatrixGrid.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
            }

            AddMatrixElement(new TextBlock
            {
                Text = "",
                Margin = new Thickness(2.0)
            }, 0, 0);

            for (var frontIndex = 0; frontIndex < matrix.Count; frontIndex++)
            {
                var captured = frontIndex;
                var row = matrix.Fronts[frontIndex];
                var header = new StackPanel { Margin = new Thickness(3.0, 0.0, 3.0, 5.0) };
                header.Children.Add(new TextBlock
                {
                    Text = "Frente " + (frontIndex + 1).ToString(CultureInfo.InvariantCulture),
                    HorizontalAlignment = HorizontalAlignment.Center,
                    Foreground = frontIndex == matrix.SelectedFrontIndex ? SelectionStroke : LabelStroke,
                    FontWeight = FontWeights.SemiBold
                });
                header.Children.Add(new TextBlock
                {
                    Text = "Posiciones",
                    HorizontalAlignment = HorizontalAlignment.Center,
                    Foreground = LabelStroke,
                    FontSize = 9.5
                });
                var controls = new StackPanel { Orientation = Orientation.Horizontal, HorizontalAlignment = HorizontalAlignment.Center };
                var minus = new Button { Content = "−", Width = 24.0, Height = 22.0, Padding = new Thickness(0.0), Margin = new Thickness(0.0, 2.0, 5.0, 2.0) };
                minus.Click += (_, __) => AdjustFrontPositions(captured, -1);
                controls.Children.Add(minus);
                controls.Children.Add(new TextBlock
                {
                    Text = row.PalletCount.ToString(CultureInfo.InvariantCulture),
                    Width = 24.0,
                    TextAlignment = TextAlignment.Center,
                    VerticalAlignment = VerticalAlignment.Center,
                    Foreground = LabelStroke
                });
                var plus = new Button { Content = "+", Width = 24.0, Height = 22.0, Padding = new Thickness(0.0), Margin = new Thickness(5.0, 2.0, 0.0, 2.0) };
                plus.Click += (_, __) => AdjustFrontPositions(captured, 1);
                controls.Children.Add(plus);
                header.Children.Add(controls);
                header.Children.Add(new TextBlock
                {
                    Text = "Niveles",
                    HorizontalAlignment = HorizontalAlignment.Center,
                    Foreground = LabelStroke,
                    FontSize = 9.5
                });
                var levelControls = new StackPanel { Orientation = Orientation.Horizontal, HorizontalAlignment = HorizontalAlignment.Center };
                // Los +/- de NIVELES editan niveles: en un frente en blanco no existen (I-33). Los de POSICIONES son
                // estructurales y siguen disponibles.
                var lessLevel = new Button { Content = "−", Width = 24.0, Height = 22.0, Padding = new Thickness(0.0), Margin = new Thickness(0.0, 2.0, 5.0, 2.0), IsEnabled = row.IsActive };
                lessLevel.Click += (_, __) => AdjustFrontLevels(captured, -1);
                levelControls.Children.Add(lessLevel);
                levelControls.Children.Add(new TextBlock
                {
                    Text = row.LoadLevels.ToString(CultureInfo.InvariantCulture),
                    Width = 24.0,
                    TextAlignment = TextAlignment.Center,
                    VerticalAlignment = VerticalAlignment.Center,
                    Foreground = LabelStroke
                });
                var moreLevel = new Button { Content = "+", Width = 24.0, Height = 22.0, Padding = new Thickness(0.0), Margin = new Thickness(5.0, 2.0, 0.0, 2.0), IsEnabled = row.IsActive };
                moreLevel.Click += (_, __) => AdjustFrontLevels(captured, 1);
                levelControls.Children.Add(moreLevel);
                header.Children.Add(levelControls);

                // I-33: el frente en blanco conserva su claro y su estructura, pero deja de llevar carga. La casilla
                // solo cambia ese estado; la configuracion del frente queda dormida y vuelve al reactivarlo.
                var blank = new CheckBox
                {
                    Content = "En blanco",
                    IsChecked = !row.IsActive,
                    HorizontalAlignment = HorizontalAlignment.Center,
                    Margin = new Thickness(0.0, 6.0, 0.0, 0.0),
                    FontSize = 10.5,
                    Foreground = LabelStroke,
                    ToolTip = "Conserva el claro y la estructura del frente, desplaza los frentes posteriores y no lleva "
                              + "niveles ni componentes de carga. Su configuracion se conserva para reactivarlo."
                };
                blank.Checked += (_, __) => SetFrontActive(captured, false);
                blank.Unchecked += (_, __) => SetFrontActive(captured, true);
                header.Children.Add(blank);
                header.MouseLeftButtonDown += (_, __) => SelectFront(captured);
                AddMatrixElement(header, 0, frontIndex + 1);
            }

            for (var displayRow = 0; displayRow < levels; displayRow++)
            {
                var level = levels - displayRow;
                AddMatrixElement(new TextBlock
                {
                    Text = "Nivel " + level.ToString(CultureInfo.InvariantCulture),
                    Foreground = LabelStroke,
                    VerticalAlignment = VerticalAlignment.Center,
                    Margin = new Thickness(2.0, 7.0, 6.0, 7.0)
                }, displayRow + 1, 0);

                for (var frontIndex = 0; frontIndex < matrix.Count; frontIndex++)
                {
                    var captured = frontIndex;
                    var capturedLevel = level - 1;
                    var row = matrix.Fronts[frontIndex];
                    row.EnsureCellCount(row.LoadLevels);
                    var cellValues = row.Cells[Math.Max(0, Math.Min(capturedLevel, row.Cells.Count - 1))];
                    var bfr = DynamicFrontGeometry.Bfr(cellValues.PalletFront);
                    var beam = row.BeamLength > 0.0
                        ? row.BeamLength
                        : cellValues.BeamLengthOverride ?? DynamicFrontGeometry.AutoBeamLength(
                            cellValues.PalletFront, row.PalletCount, DynamicRackDefaults.DefaultPalletTolerance);
                    // Un frente en blanco apaga TODA su columna: no tiene niveles efectivos (I-33). Sus valores siguen
                    // guardados en la fila, asi que reactivarlo devuelve la celda tal cual estaba.
                    var active = row.IsActive && level <= Math.Max(1, row.LoadLevels);
                    var selected = active
                                   && frontIndex == matrix.SelectedFrontIndex
                                   && capturedLevel == matrix.SelectedLevelIndex;
                    var included = active && matrix.IsSelected(frontIndex, capturedLevel);
                    var cell = new Border
                    {
                        BorderBrush = selected
                            ? SelectionStroke
                            : included ? DiagonalStroke : new SolidColorBrush(Color.FromRgb(0xD8, 0xDE, 0xE6)),
                        BorderThickness = new Thickness(selected || included ? 2.0 : 1.0),
                        Background = !active
                            ? new SolidColorBrush(Color.FromRgb(0xF1, 0xF4, 0xF8))
                            : selected || included
                                ? new SolidColorBrush(Color.FromRgb(0xF3, 0xF8, 0xFD))
                                : Brushes.White,
                        Margin = new Thickness(2.0),
                        Padding = new Thickness(5.0),
                        Cursor = active ? Cursors.Hand : Cursors.Arrow,
                        Child = new TextBlock
                        {
                            Text = active
                                ? string.Format(
                                    CultureInfo.InvariantCulture,
                                    "×{0} · BFR {1:0.##}\nL {2:0.##} · P {3:0.##}",
                                     row.PalletCount,
                                     bfr,
                                     beam,
                                     cellValues.IntermediateBeamDepth)
                                : "—",
                            TextAlignment = TextAlignment.Center,
                            Foreground = active
                                ? new SolidColorBrush(Color.FromRgb(0x41, 0x51, 0x61))
                                : new SolidColorBrush(Color.FromRgb(0x9A, 0xA7, 0xB4)),
                            FontSize = 10.5
                        }
                    };
                    cell.MouseLeftButtonDown += (_, __) =>
                    {
                        if (active)
                        {
                            SelectCell(
                                captured,
                                capturedLevel,
                                (Keyboard.Modifiers & ModifierKeys.Control) == ModifierKeys.Control);
                        }
                        else
                        {
                            SelectFront(captured);
                        }
                    };
                    AddMatrixElement(cell, displayRow + 1, frontIndex + 1);
                }
            }
        }

        private void AddMatrixElement(UIElement element, int row, int column)
        {
            Grid.SetRow(element, row);
            Grid.SetColumn(element, column);
            DynamicMatrixGrid.Children.Add(element);
        }

        private IReadOnlyList<BeamProfileCatalogEntry> InOutBeamOptions()
            => DynamicRackLevelGeometry.CompatibleInOutBeams(catalog);

        private IReadOnlyList<BeamProfileCatalogEntry> IntermediateBeamOptions()
            => DynamicRackLevelGeometry.CompatibleIntermediateBeams(catalog);

        private IReadOnlyList<double> BeamPeraltes(string beamId, double fallback)
        {
            var allowed = DynamicRackLevelGeometry.AllowedPeraltes(catalog, beamId);
            return allowed.Count > 0
                ? allowed
                : new[] { fallback };
        }

        private void SetPeralteOptions(ComboBox combo, string beamId, double selected)
        {
            var fallback = string.Equals(beamId, DynamicRackDefaults.InOutBeamCatalogId, StringComparison.OrdinalIgnoreCase)
                ? DynamicRackDefaults.DefaultBeamDepth
                : DynamicRackDefaults.DefaultIntermediateBeamDepth;
            var allowed = BeamPeraltes(beamId, fallback);
            combo.ItemsSource = allowed;
            combo.SelectedItem = allowed.FirstOrDefault(value => Math.Abs(value - selected) < 1e-6);
            if (combo.SelectedIndex < 0)
            {
                combo.SelectedIndex = 0;
            }
        }

        private void SelectedInOutBeam_Changed(object sender, SelectionChangedEventArgs e)
        {
            if (SelectedInOutBeamBox?.SelectedValue is string id)
            {
                SetPeralteOptions(SelectedInOutPeralteBox, id, SelectedInOutPeralteBox?.SelectedItem is double value
                    ? value
                    : DynamicRackDefaults.DefaultBeamDepth);
            }
        }

        private void SelectedIntermediateBeam_Changed(object sender, SelectionChangedEventArgs e)
        {
            if (SelectedIntermediateBeamBox?.SelectedValue is string id)
            {
                SetPeralteOptions(SelectedIntermediatePeralteBox, id, SelectedIntermediatePeralteBox?.SelectedItem is double value
                    ? value
                    : DynamicRackDefaults.DefaultIntermediateBeamDepth);
            }
        }

        private bool SelectedEditorDiffers()
        {
            if (!TryReadSelectedEditor(out var values, out _))
            {
                return false;
            }

            return matrix.SelectedEditorDiffers(values);
        }

        private void SelectFront(int index)
            => SelectCell(index, Math.Min(matrix.SelectedLevelIndex, Math.Max(1, matrix.Fronts.ElementAtOrDefault(index)?.LoadLevels ?? 1) - 1));

        private void SelectCell(int frontIndex, int levelIndex, bool extendSelection = false)
        {
            if (frontIndex < 0 || frontIndex >= matrix.Count)
            {
                return;
            }

            levelIndex = matrix.ClampLevel(frontIndex, levelIndex);
            if (!extendSelection && frontIndex == matrix.SelectedFrontIndex && levelIndex == matrix.SelectedLevelIndex)
            {
                return;
            }

            var changed = SelectedEditorDiffers();
            if (!CommitSelectedFrontEditor(out var error))
            {
                SetStatus(error, true);
                return;
            }

            if (changed && !Recompose())
            {
                return;
            }

            matrix.ToggleCell(frontIndex, levelIndex, extendSelection);
            LoadSelectedFrontEditor();
            RenderFrontMatrix();
            DrawSideView();
        }

        private void AdjustFrontPositions(int index, int delta)
        {
            if (index < 0 || index >= matrix.Count)
            {
                return;
            }

            if (!CommitSelectedFrontEditor(out var error))
            {
                SetStatus(error, true);
                return;
            }

            matrix.AdjustPositions(index, delta);
            LoadSelectedFrontEditor();
            RenderFrontMatrix();
            Recompose();
        }

        private void AdjustFrontLevels(int index, int delta)
        {
            if (index < 0 || index >= matrix.Count)
            {
                return;
            }

            if (!CommitSelectedFrontEditor(out var error))
            {
                SetStatus(error, true);
                return;
            }

            matrix.AdjustLevels(index, delta);
            LoadSelectedFrontEditor();
            RenderFrontMatrix();
            Recompose();
        }

        /// <summary>
        /// I-33: un frente EN BLANCO conserva una seleccion valida, pero sus niveles y celdas no existen, asi que todo
        /// control que los edite —incluidos los alcances ligados a celda— se deshabilita mientras dure ese estado. Los
        /// controles ESTRUCTURALES del frente (posiciones, fondos e inicio en fondo) siguen siendo validos y quedan
        /// disponibles, igual que los tres botones que copian datos del frente. Reactivar el frente vuelve a llamar
        /// aqui y restaura la edicion de inmediato.
        /// </summary>
        private void ApplyBlankFrontEditability(bool isActive)
        {
            const string reason = "El frente está en blanco: no tiene niveles ni celdas que editar. "
                                  + "Desmarca «En blanco» para volver a editarlo.";

            // Niveles y elevacion del primer larguero: editan NIVELES.
            foreach (var control in new Control[] { SelectedLevelsBox, FirstLevelHeightBox })
            {
                SetBlankSensitive(control, isActive, reason);
            }

            // Celda seleccionada: edita CELDAS inexistentes.
            foreach (var control in new Control[]
                     {
                         FrontBox, PalletHeightBox, WeightBox, SelectedClearHeightBox, SelectedBeamLengthBox,
                         SelectedInOutBeamBox, SelectedInOutPeralteBox,
                         SelectedIntermediateBeamBox, SelectedIntermediatePeralteBox
                     })
            {
                SetBlankSensitive(control, isActive, reason);
            }

            // Alcances/aplicaciones ligados a CELDA. Los tres botones de datos del FRENTE quedan disponibles: copian
            // valores estructurales, que siguen siendo validos en un frente en blanco.
            foreach (var control in new Control[]
                     { ApplyCellButton, ApplySelectedCellsButton, ApplyLevelButton, ApplyFrontButton, ApplyAllButton })
            {
                SetBlankSensitive(control, isActive, reason);
            }
        }

        /// <summary>Original tooltips, so explaining WHY a control is disabled never destroys the tooltip the control
        /// already had (several carry real usage notes).</summary>
        private readonly Dictionary<Control, object> blankToolTips = new Dictionary<Control, object>();

        private void SetBlankSensitive(Control control, bool isActive, string reason)
        {
            if (control == null)
            {
                return;
            }

            if (!blankToolTips.ContainsKey(control))
            {
                blankToolTips[control] = control.ToolTip;
            }

            control.IsEnabled = isActive;
            ToolTipService.SetShowOnDisabled(control, true);
            control.ToolTip = isActive ? blankToolTips[control] : reason;
        }

        /// <summary>
        /// Switches one front between Activo and En blanco (I-33). A blank front keeps its claro and its structure and
        /// still displaces the fronts behind it, but stops carrying levels; its configuration stays dormant, so the
        /// same toggle brings it back exactly as it was. The last active front cannot be blanked.
        /// </summary>
        private void SetFrontActive(int index, bool isActive)
        {
            if (index < 0 || index >= matrix.Count || matrix.IsActive(index) == isActive)
            {
                return;
            }

            if (!CommitSelectedFrontEditor(out var error))
            {
                SetStatus(error, true);
                RenderFrontMatrix();
                return;
            }

            if (!matrix.SetActive(index, isActive))
            {
                SetStatus("Al menos un frente debe permanecer activo.", true);
                RenderFrontMatrix();
                return;
            }

            LoadSelectedFrontEditor();
            RenderFrontMatrix();
            Recompose();
            SetStatus(
                isActive
                    ? string.Format(CultureInfo.InvariantCulture, "Frente {0} activo.", index + 1)
                    : string.Format(
                        CultureInfo.InvariantCulture,
                        "Frente {0} en blanco: conserva claro y estructura, sin niveles de carga.",
                        index + 1),
                false);
        }

        // ---- Table + selected panel ----

        private void BindModules()
        {
            var selectedId = selectedModule?.ModuleId;
            ModulesGrid.ItemsSource = system?.Modules.ToList();

            if (selectedId != null && system != null)
            {
                selectedModule = system.Modules.FirstOrDefault(m => m.ModuleId == selectedId);
                ModulesGrid.SelectedItem = selectedModule;
            }

            RefreshHeaderBatchPanel();
        }

        private void UpdateSelectedPanel()
        {
            if (selectedModule == null)
            {
                SelectedInfoText.Text = "Ninguno.";
                KindBox.SelectedItem = null;
                ModuleLengthBox.Text = string.Empty;
                ApplyModuleButton.IsEnabled = false;
                EditHeaderButton.IsEnabled = false;
                TakeHeaderSourceButton.IsEnabled = false;
                ConfigBox.IsEnabled = false;
                SelectConfigProvenance();
                return;
            }

            SelectedInfoText.Text = string.Format(
                CultureInfo.InvariantCulture,
                "{0}  -  X {1:0.##} a {2:0.##}  (long {3:0.##}){4}",
                selectedModule.ModuleId,
                selectedModule.StartX,
                selectedModule.EndX,
                selectedModule.Length,
                selectedModule.IsManualOverride ? "  [override]" : string.Empty);

            KindBox.SelectedItem = selectedModule.IsHeader ? KindHeader : KindSeparator;
            ModuleLengthBox.Text = selectedModule.Length.ToString("0.##", CultureInfo.InvariantCulture);
            ApplyModuleButton.IsEnabled = true;
            EditHeaderButton.IsEnabled = selectedModule.IsHeader;
            TakeHeaderSourceButton.IsEnabled = selectedModule.IsHeader;
            ConfigBox.IsEnabled = selectedModule.IsHeader;
            SelectConfigProvenance();
        }

        // ---- «Configuración de cabecera»: la procedencia del modulo y el restablecimiento a «Calculada» ----

        /// <summary>
        /// «Configuración de cabecera» shows the PROVENANCE of the selected cabecera (I-53D; follow-up N-03): «Calculada» or
        /// «Personalizada». It is not a list of configurations: since OD-8 the only reuse of an authored cabecera is «Tomar como
        /// origen» + «Aplicar origen a destinos», and «Personalizada» cannot be chosen —it becomes true through «Editar cabecera»
        /// or a distribution—. Shown without raising a selection change.
        /// </summary>
        private void SelectConfigProvenance()
        {
            suppressConfigSelection = true;
            try
            {
                ConfigBox.SelectedIndex = selectedModule == null || !selectedModule.IsHeader
                    ? -1
                    : selectedModule.UseCalculatedHeaderConfiguration || selectedModule.AssociatedFrameConfiguration == null ? 0 : 1;
            }
            finally
            {
                suppressConfigSelection = false;
            }
        }

        /// <summary>
        /// Choosing «Calculada» for a custom cabecera: the historical per-module reset, kept as it was (N-02). It is not a preset
        /// and not a reuse: it regenerates the cabecera from the rack inputs and clears the module's manual-length mark.
        /// </summary>
        private void ConfigBox_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            if (suppressConfigSelection || selectedModule == null || !selectedModule.IsHeader || system == null)
            {
                return;
            }

            if (ConfigBox.SelectedIndex != 0)
            {
                return;
            }

            var applied = BuildHeaderConfig(Math.Max(selectedModule.Length, 1.0));
            selectedModule.IsManualOverride = false;
            selectedModule.UseCalculatedHeaderConfiguration = true;

            if (TryNum(PostPeralteBox?.Text, out var globalPostPeralte) && globalPostPeralte > 0.0)
            {
                applied.PostPeralte = globalPostPeralte;
            }

            selectedModule.AssociatedFrameConfiguration = applied;
            RefreshModules();
            BindModules();
            UpdateSelectedPanel();
            UpdateSummary();
            DrawSideView();
            SetStatus("Configuración '" + ConfigCalculated + "' aplicada al módulo.", false);
        }

        // The single canonical deep-clone shared by every editor (initiative I-17): RackFrameProjectStore.DeepCopy.
        // Same store round-trip this window already used for the persisted+derived model, plus the runtime-only
        // overrides DeepCopy re-attaches; no hand-maintained per-field clone.
        private static RackFrameConfiguration Clone(RackFrameConfiguration configuration)
            => new RackFrameProjectStore().DeepCopy(configuration);

        private void UpdateSummary()
        {
            if (system == null)
            {
                SummaryText.Text = string.Empty;
                return;
            }

            var headers = system.Modules.Count(m => m.IsHeader);
            var separators = system.Modules.Count(m => m.Kind == DynamicRackModuleKind.Separator);
            var posts = system.GetDerivedPostOffsets().Count;
            var positions = system.Fronts.Sum(front => Math.Max(1, front.PalletCount));
            var totalWidth = DynamicFrontGeometry.Compute(system, catalog).TotalWidth;

            SummaryText.Text = string.Format(
                CultureInfo.InvariantCulture,
                "Longitud total: {0:0.##} in   (regla: N x fondo + 12)\nMódulos: {1}   |   {2} cabeceras, {3} separadores   |   postes derivados: {4}\nFrentes: {5}   |   posiciones: {6}   |   ancho total: {7:0.##} in",
                system.TotalLength,
                system.Modules.Count,
                headers,
                separators,
                posts,
                system.Fronts.Count,
                positions,
                totalWidth);
        }

        // ---- Drawing ----

        private void PreviewCanvas_SizeChanged(object sender, SizeChangedEventArgs e)
        {
            DrawSideView();
        }

        private void PreviewView_Changed(object sender, RoutedEventArgs e)
        {
            if (PreviewExitRadio?.IsChecked == true)
            {
                previewMode = DynamicPreviewMode.FrontalExit;
                if (PreviewHint != null) PreviewHint.Text = "Vista frontal de salida (X = frentes, Y = altura). Las divisiones interiores representan posiciones/BFR.";
            }
            else if (PreviewEntranceRadio?.IsChecked == true)
            {
                previewMode = DynamicPreviewMode.FrontalEntrance;
                if (PreviewHint != null) PreviewHint.Text = "Vista frontal de entrada (X = frentes, Y = altura). Los largueros aparecen 6\" arriba por la pendiente.";
            }
            else
            {
                previewMode = DynamicPreviewMode.Lateral;
                if (PreviewHint != null) PreviewHint.Text = "Vista lateral por poste (X = flujo, Y = altura). Clic en un módulo para seleccionarlo.";
            }

            UpdateLateralPostSelector();

            if (PreviewCanvas != null)
            {
                DrawSideView();
            }
        }

        private void PreviewLateralPost_Changed(object sender, SelectionChangedEventArgs e)
        {
            if (suppressLateralPostSelection || PreviewLateralPostBox == null)
            {
                return;
            }

            selectedLateralPostIndex = Math.Max(0, PreviewLateralPostBox.SelectedIndex);
            if (previewMode == DynamicPreviewMode.Lateral && PreviewCanvas != null)
            {
                DrawSideView();
            }
        }

        private void UpdateLateralPostSelector()
        {
            if (PreviewLateralPostBox == null || PreviewLateralPostLabel == null)
            {
                return;
            }

            var visible = previewMode == DynamicPreviewMode.Lateral
                ? Visibility.Visible
                : Visibility.Collapsed;
            PreviewLateralPostBox.Visibility = visible;
            PreviewLateralPostLabel.Visibility = visible;
            var count = Math.Max(1, (system?.Fronts.Count ?? matrix.Count) + 1);
            selectedLateralPostIndex = Math.Min(selectedLateralPostIndex, count - 1);
            if (PreviewLateralPostBox.Items.Count == count
                && PreviewLateralPostBox.SelectedIndex == selectedLateralPostIndex)
            {
                return;
            }

            suppressLateralPostSelection = true;
            try
            {
                // I-33 (Owner): los postes se listan TODOS para que su número no cambie, pero el que no existe —la
                // frontera compartida por dos frentes en blanco— se marca, porque su corte está vacío a propósito.
                var activation = system != null
                    ? DynamicFrontActivation.FrontActivation(system)
                    : matrix.Fronts.Select(front => front.IsActive).ToList();
                PreviewLateralPostBox.ItemsSource = Enumerable.Range(0, count)
                    .Select(index => "Poste " + (index + 1).ToString(CultureInfo.InvariantCulture)
                                     + (DynamicFrontActivation.BoundaryExists(activation, index)
                                         ? string.Empty
                                         : " (sin frontera)"))
                    .ToList();
                PreviewLateralPostBox.SelectedIndex = selectedLateralPostIndex;
            }
            finally
            {
                suppressLateralPostSelection = false;
            }
        }

        private void PreviewCanvas_MouseLeftButtonDown(object sender, MouseButtonEventArgs e)
        {
            if (system == null || mapScale <= 0)
            {
                return;
            }

            var worldX = (e.GetPosition(PreviewCanvas).X - mapOffsetX) / mapScale;
            if (previewMode != DynamicPreviewMode.Lateral)
            {
                var preview = DynamicSystemPreviewGeometry.Frontal(system, catalog);
                var layout = preview.Layout;
                var worldY = (mapBottomY - e.GetPosition(PreviewCanvas).Y) / mapScale;
                for (var i = 0; i + 1 < layout.PostPositions.Count; i++)
                {
                    if (worldX >= layout.PostPositions[i] && worldX <= layout.PostPositions[i + 1])
                    {
                        var levels = DynamicFrontGeometry.LoadBeamLevels(system, system.Fronts[i]);
                        var levelIndex = levels.Count == 0
                            ? 0
                            : Enumerable.Range(0, levels.Count)
                                .OrderBy(index => Math.Abs(
                                    (previewMode == DynamicPreviewMode.FrontalEntrance
                                        ? levels[index].EntranceElevation
                                        : levels[index].ExitElevation) - worldY))
                                .First();
                        SelectCell(i, levelIndex);
                        return;
                    }
                }

                return;
            }

            var hit = system.Modules.FirstOrDefault(m => m.Length > 0 && worldX >= m.StartX && worldX <= m.EndX)
                ?? system.Modules.OrderBy(m => Math.Abs((m.StartX + m.EndX) / 2.0 - worldX)).FirstOrDefault();

            if (hit != null)
            {
                ModulesGrid.SelectedItem = hit;
                ModulesGrid.ScrollIntoView(hit);
            }
        }

        private void DrawSideView()
        {
            UpdateLateralPostSelector();
            if (previewMode == DynamicPreviewMode.FrontalExit)
            {
                DrawFrontalPreview(DynamicRackEnd.Exit);
                return;
            }

            if (previewMode == DynamicPreviewMode.FrontalEntrance)
            {
                DrawFrontalPreview(DynamicRackEnd.Entrance);
                return;
            }

            DrawLateralPreview();
        }

        private void DrawLateralPreview()
        {
            PreviewCanvas.Children.Clear();

            if (system == null)
            {
                return;
            }

            var postIndex = Math.Min(selectedLateralPostIndex, system.Fronts.Count);
            var section = DynamicSystemPreviewGeometry.Lateral(system, catalog, postIndex);
            var total = section.Length;
            var height = section.Height;
            var availableWidth = PreviewCanvas.ActualWidth;
            var availableHeight = PreviewCanvas.ActualHeight;

            if (total <= 0 || height <= 0 || availableWidth < 20 || availableHeight < 20)
            {
                return;
            }

            const double horizontalMargin = 52.0;
            const double topMargin = 28.0;
            const double bottomMargin = 76.0;
            var usableWidth = Math.Max(1.0, availableWidth - 2 * horizontalMargin);
            var usableHeight = Math.Max(1.0, availableHeight - topMargin - bottomMargin);
            mapScale = Math.Min(usableWidth / total, usableHeight / height);
            if (mapScale <= 0)
            {
                return;
            }

            var drawHeight = height * mapScale;
            mapOffsetX = (availableWidth - total * mapScale) / 2.0 - section.StartX * mapScale;
            mapBottomY = topMargin + (usableHeight - drawHeight) / 2.0 + drawHeight;

            AddCanvasLabel(
                Map(section.StartX, height).X,
                Math.Max(4.0, mapBottomY - drawHeight - 24.0),
                "Poste " + (postIndex + 1).ToString(CultureInfo.InvariantCulture)
                    + " · longitud total: " + total.ToString("0.##", CultureInfo.InvariantCulture) + " in",
                LabelStroke,
                12,
                320.0,
                FontWeights.SemiBold);
            AddLine(Map(section.StartX, 0), Map(section.EndX, 0), FloorStroke, 1.5);

            var separatorLevels = DynamicSeparatorGeometry.Levels(system, catalog, height);
            var headerOrdinal = 0;

            foreach (var module in section.Modules.Where(m => m.Length > 0.0))
            {
                if (module.IsHeader)
                {
                    // Every other header is mirrored so the celosía alternates along the line (matches AutoCAD).
                    DrawHeader(
                        module,
                        height,
                        headerOrdinal % 2 == 1,
                        DynamicFrontGeometry.HeaderConfigurationAtPost(system, module, catalog, postIndex));
                    headerOrdinal++;
                }
                else
                {
                    DrawSeparator(module, height, drawHeight, separatorLevels);
                }

                AddLengthLabel(module);
            }

            DrawTotalDimension(section.StartX, section.EndX);

            // Derived intermediate posts: markers only, never primary editable modules.
            foreach (var postX in system.GetDerivedPostOffsets()
                         .Where(offset => offset > section.StartX && offset < section.EndX))
            {
                DrawDerivedPost(postX, height, system.DerivedPostReinforced);
            }
            foreach (var postX in DynamicDepthGeometry.BoundaryPostOffsets(system, section.Range))
            {
                DrawDerivedPost(postX, height, reinforced: false);
            }

            var lateralPlan = section.Plan.Flatten().Instances;
            DrawIntermediateBeams(lateralPlan);
            DrawFlowBeds(lateralPlan);
            DrawLoadBeams(lateralPlan);
            DrawSafety(lateralPlan);

            DrawSelectionHighlight(height, drawHeight, section.StartX, section.EndX);
        }

        private void DrawFrontalPreview(DynamicRackEnd end)
        {
            PreviewCanvas.Children.Clear();
            if (system == null || system.Fronts.Count == 0)
            {
                return;
            }

            var preview = DynamicSystemPreviewGeometry.Frontal(system, catalog);
            var layout = preview.Layout;
            var total = layout.TotalWidth;
            var height = preview.Height;
            var availableWidth = PreviewCanvas.ActualWidth;
            var availableHeight = PreviewCanvas.ActualHeight;
            if (total <= 0.0 || height <= 0.0 || availableWidth < 20.0 || availableHeight < 20.0)
            {
                return;
            }

            const double horizontalMargin = 64.0;
            const double topMargin = 34.0;
            const double bottomMargin = 88.0;
            var usableWidth = Math.Max(1.0, availableWidth - 2.0 * horizontalMargin);
            var usableHeight = Math.Max(1.0, availableHeight - topMargin - bottomMargin);
            mapScale = Math.Min(usableWidth / total, usableHeight / height);
            var drawHeight = height * mapScale;
            mapOffsetX = (availableWidth - total * mapScale) / 2.0;
            mapBottomY = topMargin + (usableHeight - drawHeight) / 2.0 + drawHeight;

            var cut = end == DynamicRackEnd.Entrance ? "entrada" : "salida";
            AddCanvasLabel(
                mapOffsetX,
                Math.Max(4.0, mapBottomY - drawHeight - 28.0),
                "Frontal " + cut + " · " + system.Fronts.Count.ToString(CultureInfo.InvariantCulture) + " frentes",
                LabelStroke,
                12.0,
                320.0,
                FontWeights.SemiBold);
            AddLine(Map(0.0, 0.0), Map(total, 0.0), FloorStroke, 1.5);

            for (var postIndex = 0; postIndex < layout.PostPositions.Count; postIndex++)
            {
                var x = layout.PostPositions[postIndex];
                var postHeight = preview.PostHeights[postIndex];
                AddLine(Map(x, 0.0), Map(x, postHeight), UprightStroke, 4.0);
                var floor = Map(x, 0.0);
                AddRectangle(floor.X - 6.0, floor.Y - 3.0, 12.0, 5.0, PlateFill, 1.0, null, PlateFill);
            }

            for (var frontIndex = 0; frontIndex < system.Fronts.Count; frontIndex++)
            {
                var front = system.Fronts[frontIndex];
                var left = layout.PostPositions[frontIndex];
                var right = layout.PostPositions[frontIndex + 1];
                var beamStart = left + layout.TroquelPositions[frontIndex];
                if (frontIndex == matrix.SelectedFrontIndex)
                {
                    var selectedLevels = DynamicFrontGeometry.LoadBeamLevels(system, front);
                    if (selectedLevels.Count > 0)
                    {
                        var levelIndex = Math.Max(0, Math.Min(matrix.SelectedLevelIndex, selectedLevels.Count - 1));
                        double Elevation(DynamicLoadBeamLevel level) => end == DynamicRackEnd.Entrance
                            ? level.EntranceElevation
                            : level.ExitElevation;
                        var bottom = Elevation(selectedLevels[levelIndex]);
                        var top = levelIndex + 1 < selectedLevels.Count
                            ? Elevation(selectedLevels[levelIndex + 1])
                            : front.Height;
                        top = Math.Max(bottom + 1.0, Math.Min(front.Height, top));
                        var topLeft = Map(left, top);
                        AddRectangle(
                            topLeft.X,
                            topLeft.Y,
                            Math.Max(1.0, (right - left) * mapScale),
                            Math.Max(1.0, (top - bottom) * mapScale),
                            SelectionStroke,
                            2.0,
                            Dash(),
                            new SolidColorBrush(Color.FromArgb(0x12, 0xFF, 0xD1, 0x66)));
                    }
                }

                foreach (var level in DynamicFrontGeometry.LoadBeamLevels(system, front))
                {
                    var y = end == DynamicRackEnd.Entrance ? level.EntranceElevation : level.ExitElevation;
                    AddLine(Map(beamStart, y), Map(beamStart + front.BeamLength, y), LoadBeamStroke, 4.0);
                }

                // One BFR band per pallet lane. The beam has three inches of allowance at each end.
                var laneStart = beamStart + DynamicRackDefaults.InOutBeamLengthAllowance / 2.0;
                for (var lane = 1; lane < front.PalletCount; lane++)
                {
                    var x = laneStart + lane * front.Bfr;
                    AddLine(Map(x, 0.0), Map(x, front.Height), SeparatorStroke, 1.0, Dash());
                }

                var center = (left + right) / 2.0;
                AddCenteredLabel(
                    Map(center, 0.0).X,
                    mapBottomY + 10.0,
                    string.Format(CultureInfo.InvariantCulture, "Frente {0} · ×{1}\nBFR {2:0.##} · L {3:0.##}",
                        frontIndex + 1, front.PalletCount, front.Bfr, front.BeamLength),
                    Math.Max(88.0, (right - left) * mapScale),
                    frontIndex == matrix.SelectedFrontIndex ? SelectionStroke : LabelStroke,
                    10.5,
                    frontIndex == matrix.SelectedFrontIndex ? FontWeights.SemiBold : FontWeights.Normal);
            }

            var safety = new DynamicSystemFrontalBuilder()
                .Build(system, catalog, end)
                .Where(instance => instance.Role == HeaderBlockRole.Safety);
            foreach (var piece in safety)
            {
                var at = Map(piece.Insertion.X, piece.Insertion.Y);
                var element = catalog?.SafetyElements?.FirstOrDefault(entry => string.Equals(
                    entry?.Id, piece.PieceId, StringComparison.OrdinalIgnoreCase));
                if (SelectiveSafetyDefaults.IsType(element?.Type, SelectiveSafetyDefaults.DesviadorType)
                    && piece.DynamicParameters.TryGetValue(SelectiveRackDefaults.LengthParam, out var length))
                {
                    AddLine(at, Map(piece.Insertion.X, piece.Insertion.Y + length), SafetyStroke, 2.6);
                }
                else
                {
                    AddRectangle(at.X - 4.0, at.Y - 8.0, 8.0, 8.0, SafetyStroke, 1.8, null);
                }
            }
        }

        private void DrawLoadBeams(IReadOnlyList<HeaderBlockInstance> lateralPlan)
        {
            var depth = system?.InOutBeamDepth > 0.0
                ? system.InOutBeamDepth
                : DynamicRackDefaults.DefaultBeamDepth;
            var beamId = string.IsNullOrWhiteSpace(system?.InOutBeamCatalogId)
                ? DynamicRackDefaults.InOutBeamCatalogId
                : system.InOutBeamCatalogId;
            EditorPreviewParts.LoadBeams(Surface, lateralPlan, beamId, depth);
        }

        private void DrawIntermediateBeams(IReadOnlyList<HeaderBlockInstance> lateralPlan)
        {
            EditorPreviewParts.IntermediateSupports(
                Surface, lateralPlan, catalog,
                DynamicRackDefaults.IntermediateBeamCatalogId,
                DynamicRackDefaults.IntermediateBeamLeftBedMatePoint,
                DynamicRackDefaults.IntermediateBeamRightBedMatePoint,
                DynamicRackDefaults.IntermediateBeamView);
        }

        private void DrawSafety(IReadOnlyList<HeaderBlockInstance> lateralPlan)
        {
            EditorPreviewParts.Safety(Surface, lateralPlan, catalog);
        }

        private void DrawFlowBeds(IReadOnlyList<HeaderBlockInstance> instances)
        {
            EditorPreviewParts.FlowBeds(Surface, instances, catalog);
        }

        private static Point2D LocalToWorld(HeaderBlockInstance instance, Point2D local)
            => EditorPreviewSurface.LocalToWorld(instance, local);

        private void DrawHeader(
            DynamicRackModule module,
            double height,
            bool mirrored,
            RackFrameConfiguration config)
        {
            var topLeft = Map(module.StartX, height);
            var moduleWidth = module.Length * mapScale;
            var moduleHeight = height * mapScale;
            AddRectangle(topLeft.X, topLeft.Y, moduleWidth, moduleHeight, ModuleBoundaryStroke, 1.0, null, HeaderFill);
            AddLine(Map(module.StartX, height), Map(module.EndX, height), ModuleBoundaryStroke, 1.0);
            AddLine(Map(module.StartX, 0), Map(module.EndX, 0), ModuleBoundaryStroke, 1.0);
            DrawHeaderPost(module.StartX, height, moduleWidth, config?.LeftPost, true);
            DrawHeaderPost(module.EndX, height, moduleWidth, config?.RightPost, false);
            DrawBasePlate(module.StartX);
            DrawBasePlate(module.EndX);

            if (config == null)
            {
                DrawFallbackHeaderMembers(module, height, mirrored);
                return;
            }

            var depth = config.Depth <= 0 ? module.Length : config.Depth;
            var drewMembers = false;

            // Mirror a header by flipping member X within the module span (the celosía direction flips).
            double MemberX(double ratio) => mirrored ? module.EndX - ratio * depth : module.StartX + ratio * depth;

            foreach (var member in config.Members ?? Enumerable.Empty<FrameMember>())
            {
                if (member?.Start == null || member.End == null)
                {
                    continue;
                }

                var sx = MemberX(member.Start.HorizontalPositionRatio);
                var ex = MemberX(member.End.HorizontalPositionRatio);
                var thickness = member.MemberType == FrameMemberType.DiagonalBrace ? 3.0 : 3.6;
                AddLine(Map(sx, member.Start.Elevation), Map(ex, member.End.Elevation), MemberBrush(member.MemberType), thickness);
                drewMembers = true;
            }

            if (!drewMembers)
            {
                DrawFallbackHeaderMembers(module, height, mirrored);
            }
        }

        private void DrawSeparator(DynamicRackModule module, double height, double drawHeight, IReadOnlyList<double> levels)
        {
            var topLeft = Map(module.StartX, height);
            var width = Math.Max(1.0, module.Length * mapScale);
            AddRectangle(topLeft.X, topLeft.Y, width, drawHeight, SeparatorStroke, 0.9, Dash(), SeparatorFill);

            // The actual separator beams at each vertical level (so a custom count/spacing is visible).
            foreach (var level in levels)
            {
                AddLine(Map(module.StartX, level), Map(module.EndX, level), SeparatorStroke, 2.2);
            }
        }

        /// <summary>Read the optional separator count/spacing fields onto the system (empty = standard).</summary>
        private void ApplySeparatorOverrides()
        {
            if (system == null)
            {
                return;
            }

            system.SeparatorCountOverride =
                UiSupport.TryInt(SeparatorCountBox.Text, out var count) && count >= 1 ? count : (int?)null;
            system.SeparatorSpacingOverride =
                TryNum(SeparatorSpacingBox.Text, out var spacing) && spacing > 0.0 ? spacing : (double?)null;
        }

        /// <summary>Read the derived-post reinforcement option/length onto the system (empty length = full height).</summary>
        private void ApplyDerivedPostOptions()
        {
            if (system == null)
            {
                return;
            }

            system.DerivedPostReinforced = DerivedReinforceBox.IsChecked == true;
            system.DerivedPostReinforcementHeight =
                TryNum(DerivedReinforcementBox.Text, out var length) && length > 0.0 ? length : (double?)null;
        }

        /// <summary>Validate the OPTIONAL numeric fields so invalid text is reported instead of silently defaulting (the
        /// selective validates the same way). Empty stays valid (= the field's default); only garbage/out-of-range fails.</summary>
        private bool TryValidateOptionalInputs(out string error)
        {
            error = null;

            if (!TryReadHeightInputs(out _, out _, out _, out error))
            {
                return false;
            }

            if (!TryReadFrontInputs(out _, out error))
            {
                return false;
            }

            if (!TryNum(AnnotationScaleBox?.Text, out var annotationScale) || annotationScale <= 0.0)
            {
                error = "La escala de texto debe ser un número mayor que cero.";
                return false;
            }

            var count = SeparatorCountBox.Text?.Trim();
            if (!string.IsNullOrWhiteSpace(count) && !(UiSupport.TryInt(count, out var n) && n >= 1))
            {
                error = "Cantidad de separadores inválida (entero >= 1, o vacío para estándar).";
                return false;
            }

            if (!UiSupport.TryOptionalNum(SeparatorSpacingBox.Text, out _))
            {
                error = "Separación de separadores inválida (deja vacío para estándar).";
                return false;
            }

            if (!UiSupport.TryOptionalNum(DerivedReinforcementBox.Text, out _))
            {
                error = "Altura de refuerzo del poste derivado inválida (deja vacío para altura completa).";
                return false;
            }

            if (ManualHeightToggle?.IsChecked == true && !(UiSupport.TryNum(ManualHeightBox.Text, out var m) && m > 0.0))
            {
                error = "Altura manual inválida (debe ser mayor que cero).";
                return false;
            }

            return true;
        }

        private void DerivedReinforce_Changed(object sender, RoutedEventArgs e)
        {
            // Ignore the initial state set during construction and changes applied while syncing a load.
            if (system == null || suppressRecompose)
            {
                return;
            }

            // Just a scalar option — apply it without a rebuild so per-module overrides survive.
            ApplyDerivedPostOptions();
            RefreshModules();
            UpdateSummary();
            DrawSideView();
        }

        /// <summary>Y of the post's first separator troquel (TROQUEL_SEPARADOR), the base of the separator grid.</summary>
        private double SeparatorBaseY()
        {
            var postId = system?.Modules
                .FirstOrDefault(m => m.IsHeader && m.AssociatedFrameConfiguration != null)?
                .AssociatedFrameConfiguration.LeftPost?.PostCatalogId ?? defaultPostCatalogId;

            var entry = catalog.ConnectionLayout.FindConnectionLayout(postId, DynamicRackDefaults.SeparatorPostPoint, "LATERAL");
            return entry?.LocalY ?? 0.0;
        }

        private void DrawHeaderPost(double x, double height, double moduleWidth, PostAssembly post, bool reinforcementOnRightSide)
        {
            var postCenter = Map(x, height / 2.0);
            var top = Map(x, height).Y;
            var bottom = Map(x, 0).Y;
            // Real post thickness from the catalog profile (its width, in inches), scaled to screen.
            var profileWidth = catalog.PostProfiles.FindProfile(post?.PostCatalogId)?.Width ?? 0.0;
            var postWidth = profileWidth > 0.0
                ? Math.Max(5.0, profileWidth * mapScale)
                : Math.Max(7.0, Math.Min(14.0, moduleWidth * 0.18));
            var left = postCenter.X - postWidth / 2.0;

            AddRectangle(left, top, postWidth, bottom - top, UprightStroke, 1.7, null, PostFill);
            AddLine(new Point(left + postWidth * 0.28, top + 6.0), new Point(left + postWidth * 0.28, bottom - 6.0), ModuleBoundaryStroke, 0.8);
            AddLine(new Point(left + postWidth * 0.72, top + 6.0), new Point(left + postWidth * 0.72, bottom - 6.0), ModuleBoundaryStroke, 0.8);

            if (post?.HasReinforcement == true)
            {
                var offset = reinforcementOnRightSide
                    ? postWidth / 2.0 + 5.0
                    : -(postWidth / 2.0 + 5.0);
                var reinforcementX = postCenter.X + offset;
                AddLine(new Point(reinforcementX, top + 3.0), new Point(reinforcementX, bottom - 3.0), ReinforcementStroke, 3.4);
                AddLine(new Point(reinforcementX - 3.0, top + 10.0), new Point(reinforcementX + 3.0, top + 10.0), ReinforcementStroke, 1.0);
                AddLine(new Point(reinforcementX - 3.0, bottom - 10.0), new Point(reinforcementX + 3.0, bottom - 10.0), ReinforcementStroke, 1.0);
            }
        }

        private void DrawBasePlate(double x)
        {
            var bottom = Map(x, 0).Y;
            var plateWidth = Math.Max(16.0, Math.Min(34.0, 18.0 + 4.0 * mapScale));
            AddRectangle(Map(x, 0).X - plateWidth / 2.0, bottom + 4.0, plateWidth, 5.5, UprightStroke, 1.0, null, PlateFill);
        }

        private void DrawFallbackHeaderMembers(DynamicRackModule module, double height, bool mirrored)
        {
            AddLine(Map(module.StartX, height * 0.12), Map(module.EndX, height * 0.12), HorizontalStroke, 3.6);
            AddLine(Map(module.StartX, height * 0.50), Map(module.EndX, height * 0.50), HorizontalStroke, 3.2);
            AddLine(Map(module.StartX, height * 0.88), Map(module.EndX, height * 0.88), HorizontalStroke, 3.2);

            // Flip the diagonals for a mirrored header so the celosía alternates along the line.
            var lowX = mirrored ? module.EndX : module.StartX;
            var highX = mirrored ? module.StartX : module.EndX;
            AddLine(Map(lowX, height * 0.12), Map(highX, height * 0.50), DiagonalStroke, 3.0);
            AddLine(Map(highX, height * 0.50), Map(lowX, height * 0.88), DiagonalStroke, 3.0);
        }

        private void DrawDerivedPost(double x, double height, bool reinforced)
        {
            var postId = system?.Modules
                .FirstOrDefault(module => module.IsHeader && module.AssociatedFrameConfiguration?.LeftPost != null)?
                .AssociatedFrameConfiguration.LeftPost.PostCatalogId ?? defaultPostCatalogId;
            var finPoste = CatalogLookup.Local(catalog, postId, "FIN_POSTE", "LATERAL");
            var placement = DynamicDerivedPostGeometry.Resolve(
                x,
                reinforced,
                finPoste);
            var primaryX = placement.PrimaryOrigin.X;
            var top = Map(primaryX, height).Y;
            var bottom = Map(primaryX, 0).Y;
            var canvasX = Map(primaryX, 0).X;

            AddLine(new Point(canvasX, top), new Point(canvasX, bottom), PostStroke, 2.4, Dash());
            AddLine(new Point(canvasX - 8.0, top + 8.0), new Point(canvasX + 8.0, top + 8.0), PostStroke, 1.3);
            AddLine(new Point(canvasX - 8.0, bottom - 8.0), new Point(canvasX + 8.0, bottom - 8.0), PostStroke, 1.3);

            if (placement.HasReinforcement)
            {
                var reinforcementHeight = system.DerivedPostReinforcementHeight is double rh && rh > 0.0 ? rh : height;
                var reinforcementTop = Map(placement.ReinforcementOrigin.X, Math.Min(reinforcementHeight, height)).Y;
                var reinforcementX = Map(placement.ReinforcementOrigin.X, 0.0).X;
                AddLine(new Point(reinforcementX, reinforcementTop + 1.0), new Point(reinforcementX, bottom - 1.0), ReinforcementStroke, 3.4);
                AddLine(new Point(reinforcementX - 3.0, bottom - 10.0), new Point(reinforcementX + 3.0, bottom - 10.0), ReinforcementStroke, 1.0);
            }

            AddCenteredLabel(Map(x, 0.0).X, mapBottomY + 34.0, "poste", 52.0, PostStroke, 9.5, null);
        }

        private void DrawSelectionHighlight(
            double height,
            double drawHeight,
            double sectionStartX,
            double sectionEndX)
        {
            if (selectedModule == null || selectedModule.Length <= 0.0)
            {
                return;
            }

            if (selectedModule.EndX <= sectionStartX || selectedModule.StartX >= sectionEndX)
            {
                return;
            }

            var topLeft = Map(selectedModule.StartX, height);
            AddRectangle(topLeft.X - 1, topLeft.Y - 1, Math.Max(selectedModule.Length * mapScale, 2) + 2, drawHeight + 2, SelectionStroke, 2.2, null);
        }

        private void AddLengthLabel(DynamicRackModule module)
        {
            if (module.Length <= 0.0)
            {
                return;
            }

            var centerX = (module.StartX + module.EndX) / 2.0;
            var canvasX = Map(centerX, 0).X;
            var maxWidth = Math.Max(28.0, module.Length * mapScale - 6.0);
            AddCenteredLabel(canvasX, mapBottomY + 7.0, module.Length.ToString("0.##", CultureInfo.InvariantCulture) + " in", maxWidth, LabelStroke, 10.5, FontWeights.SemiBold);

            if (maxWidth >= 54.0)
            {
                AddCenteredLabel(canvasX, mapBottomY + 22.0, ModuleLabel(module), maxWidth, LabelStroke, 9.2, null);
            }
        }

        private void DrawTotalDimension(double startX, double endX)
        {
            var total = Math.Max(0.0, endX - startX);
            var y = mapBottomY + 56.0;
            var start = Map(startX, 0).X;
            var end = Map(endX, 0).X;
            AddLine(new Point(start, y), new Point(end, y), FloorStroke, 1.0);
            AddLine(new Point(start, y - 5.0), new Point(start, y + 5.0), FloorStroke, 1.0);
            AddLine(new Point(end, y - 5.0), new Point(end, y + 5.0), FloorStroke, 1.0);
            AddCenteredLabel((start + end) / 2.0, y + 4.0, total.ToString("0.##", CultureInfo.InvariantCulture) + " in total", Math.Max(80.0, end - start), LabelStroke, 10.5, null);
        }

        private static string ModuleLabel(DynamicRackModule module)
        {
            if (module == null)
            {
                return string.Empty;
            }

            if (module.Kind == DynamicRackModuleKind.Separator)
            {
                return "separador";
            }

            if (module.Kind == DynamicRackModuleKind.HeaderStart)
            {
                return "cab. inicial";
            }

            if (module.Kind == DynamicRackModuleKind.HeaderEnd)
            {
                return "cab. final";
            }

            return "cabecera";
        }

        private static Brush MemberBrush(FrameMemberType type)
        {
            return type == FrameMemberType.DiagonalBrace ? DiagonalStroke : HorizontalStroke;
        }

        private double HeaderHeight()
        {
            var header = system?.Modules.FirstOrDefault(m => m.IsHeader && m.AssociatedFrameConfiguration != null);
            return header?.AssociatedFrameConfiguration.Height ?? computedHeaderHeight;
        }

        /// <summary>Troquel pitch from the first header's configuration (falls back to the standard 2").</summary>
        private double PasoTroquel()
        {
            var header = system?.Modules.FirstOrDefault(m => m.IsHeader && m.AssociatedFrameConfiguration != null);
            var paso = header?.AssociatedFrameConfiguration.PasoTroquel ?? 0.0;
            return paso > 0.0 ? paso : 2.0;
        }

        /// <summary>
        /// The SHARED preview surface (I-18b decision 6): the world→canvas transform and the primitive vocabulary now
        /// live in <see cref="EditorPreviewSurface"/>, which the Push Back editor consumes too. This window keeps its own
        /// fit (mapScale/mapOffsetX/mapBottomY are still computed here and by the click hit-test) and simply hands the
        /// resulting transform to the surface, so the painted scene is bit-identical to the pre-extraction renderer.
        /// </summary>
        private EditorPreviewSurface previewSurface;

        private EditorPreviewSurface Surface
        {
            get
            {
                previewSurface ??= new EditorPreviewSurface(PreviewCanvas);
                previewSurface.UseTransform(mapScale, mapOffsetX, mapBottomY);
                return previewSurface;
            }
        }

        private Point Map(double x, double y) => Surface.Map(x, y);

        private void AddLine(Point a, Point b, Brush stroke, double thickness, DoubleCollection dash = null)
            => Surface.Line(a, b, stroke, thickness, dash);

        private void AddRectangle(double left, double top, double width, double height, Brush stroke, double thickness, DoubleCollection dash, Brush fill = null)
            => Surface.Rectangle(left, top, width, height, stroke, thickness, dash, fill);

        private void AddCanvasLabel(double left, double top, string text, Brush brush, double size, double maxWidth = 0.0, FontWeight? fontWeight = null)
            => Surface.Label(left, top, text, brush, size, maxWidth, fontWeight);

        private void AddCenteredLabel(double centerX, double top, string text, double maxWidth, Brush brush, double size, FontWeight? fontWeight)
            => Surface.CenteredLabel(centerX, top, text, maxWidth, brush, size, fontWeight);

        private static DoubleCollection Dash() => EditorPreviewSurface.Dash();

        // ---- BOM / persistence ----

        private void ExportBom_Click(object sender, RoutedEventArgs e)
        {
            if (system == null) { SetStatus("Genera la vista antes de exportar el BOM.", true); return; }
            if (bomItemsNotice != null) { SetStatus(bomItemsNotice, true); return; } // I-77-L02: a BOM without them looks complete

            var dialog = new Microsoft.Win32.SaveFileDialog { Filter = "CSV (*.csv)|*.csv|Todos (*.*)|*.*", FileName = "bom-sistema.csv" };
            if (dialog.ShowDialog(this) != true) { return; }

            try
            {
                System.IO.File.WriteAllText(dialog.FileName, BomCsvExporter.ToCsv(SystemBomBuilder.Build(system, catalog)));
                SetStatus("BOM del sistema exportado.", false);
            }
            catch (Exception ex)
            {
                SetStatus("No se pudo exportar el BOM: " + ex.Message, true);
            }
        }

        private void ViewBom_Click(object sender, RoutedEventArgs e)
        {
            if (system == null) { SetStatus("Genera la vista antes de ver el BOM.", true); return; }
            if (bomItemsNotice != null) { SetStatus(bomItemsNotice, true); return; } // I-77-L02
            new RackBomWindow(SystemBomBuilder.Build(system, catalog)) { Owner = this }.ShowDialog();
        }

        private void SaveSystem_Click(object sender, RoutedEventArgs e)
        {
            if (system == null) { SetStatus("Genera la vista antes de guardar.", true); return; }
            if (!TryValidateOptionalInputs(out var invalid)) { SetStatus(invalid, true); return; }
            if (!Recompose()) { return; }

            var path = UiSupport.PromptSaveToLibrary(this, NameBox?.Text, "sistema");
            if (path == null) { return; }

            try
            {
                new RackProjectStore().Save(RackProject.ForDynamic(design, system).WithSourceMetadataFrom(sourceProject), path);
                SetStatus("Sistema guardado: " + System.IO.Path.GetFileName(path), false);
            }
            catch (Exception ex)
            {
                SetStatus("No se pudo guardar: " + ex.Message, true);
            }
        }

        private void OpenSystem_Click(object sender, RoutedEventArgs e)
        {
            var dialog = new Microsoft.Win32.OpenFileDialog
            {
                Filter = "Proyecto RackCad (*.rackcad.json)|*.rackcad.json|JSON (*.json)|*.json|Todos (*.*)|*.*"
            };
            if (dialog.ShowDialog(this) != true) { return; }

            try
            {
                var project = new RackProjectStore().Load(dialog.FileName);
                if (project.Kind != RackSystemKind.PalletFlow || project.DynamicDesign == null)
                {
                    SetStatus("El archivo no es un sistema dinámico.", true);
                    return;
                }

                sourceProject = project; // keep the loaded project so a re-save preserves its wrapper metadata (I-11)
                RestoreFrom(project.DynamicDesign);
                SetStatus("Sistema abierto: " + System.IO.Path.GetFileName(dialog.FileName), false);
                if (!isEditingExisting) NoticeLibraryItems(project); // I-77-L02: a rack of the drawing keeps its own items
            }
            catch (Exception ex)
            {
                SetStatus("No se pudo abrir: " + ex.Message, true);
            }
        }

        /// <summary>Restore the whole editor from persisted editable inputs, then resolve one fresh system.</summary>
        private void RestoreFrom(DynamicRackDesign loaded)
        {
            if (loaded == null)
            {
                return;
            }

            safetySelections.Clear();
            safetySelections.AddRange(loaded.SafetySelections
                .Where(DynamicEditorSafety.Draws)
                .Select(selection => selection.DeepCopy()));
            var resolution = resolver.Resolve(loaded);
            design = loaded;
            system = resolution.System;
            system.Name = NameBox?.Text?.Trim();
            selectedModule = null;

            // I-53D: another rack. A remembered source or a set of destinations named modules of the previous one, and ids are
            // positional, so they are forgotten here rather than aimed at whatever inherited their ids; the last rebuild
            // report belonged to the previous rack too.
            headerBatch.ForgetSource();
            headerBatch.Targets.FollowCurrentModule();
            LastRebuildResult = null;
            ShowRebuildReport(null);
            suppressRecompose = true;
            try
            {
                FrontBox.Text = Num(system.Pallet.Front);
                DepthBox.Text = Num(system.Pallet.Depth);
                PalletHeightBox.Text = Num(system.Pallet.Height);
                WeightBox.Text = Num(system.Pallet.Weight);
                PalletsDeepBox.Text = system.PalletsDeep.ToString(CultureInfo.InvariantCulture);
                PostPeralteBox.Text = Num(system.PostPeralte > 0.0
                    ? system.PostPeralte
                    : DynamicFrontGeometry.PostPeralte(system, catalog));
                LoadLevelsBox.Text = loaded.LoadLevels.ToString(CultureInfo.InvariantCulture);
                FirstLevelHeightBox.Text = Num(loaded.FirstLevelHeight);
                BeamDepthBox.Text = Num(system.InOutBeamDepth);
                RestoreFrontRows(system.Fronts);
                NumberFrontsCheck.IsChecked = loaded.NumberFronts;
                NumberLevelsCheck.IsChecked = loaded.NumberLevels;
                DrawRackNameCheck.IsChecked = loaded.DrawRackName;
                AnnotationScaleBox.Text = Num(loaded.AnnotationScale > 0.0 ? loaded.AnnotationScale : 1.0);
                DimensionsBox.SelectedIndex = Math.Min(
                    (int)DimensionDetail.Detailed,
                    Math.Max(0, (int)loaded.Dimensions));
                ShowDimensionViews(loaded.DimensionViews); // I-50 C-07: la política restaurada, sin marcar «tocado»
                SelectDimensionStyle(loaded.DimensionStyle);

                SeparatorCountBox.Text = system.SeparatorCountOverride?.ToString(CultureInfo.InvariantCulture) ?? string.Empty;
                SeparatorSpacingBox.Text = system.SeparatorSpacingOverride.HasValue ? Num(system.SeparatorSpacingOverride.Value) : string.Empty;
                DerivedReinforceBox.IsChecked = system.DerivedPostReinforced;
                DerivedReinforcementBox.Text = system.DerivedPostReinforcementHeight.HasValue ? Num(system.DerivedPostReinforcementHeight.Value) : string.Empty;

                ManualHeightToggle.IsChecked = system.ManualHeaderHeightOverride.HasValue;
                ManualHeightBox.Text = system.ManualHeaderHeightOverride.HasValue ? Num(system.ManualHeaderHeightOverride.Value) : string.Empty;
                computedHeaderHeight = system.ManualHeaderHeightOverride ?? resolution.Height.HeaderHeight;
                ComputedHeightText.Text = system.ManualHeaderHeightOverride.HasValue
                    ? string.Format(CultureInfo.InvariantCulture, "Altura manual: {0:0.#}\"  (derivada sería {1:0}\")", system.ManualHeaderHeightOverride.Value, resolution.Height.HeaderHeight)
                    : string.Format(CultureInfo.InvariantCulture, "Altura calculada: {0:0.#}\" → {1:0}\"  (pendiente {2:0.#}\")", resolution.Height.TheoreticalHeight, resolution.Height.HeaderHeight, resolution.Height.Slope);

                var loadedPostId = loaded.HeaderPostCatalogId;
                if (string.IsNullOrWhiteSpace(loadedPostId))
                {
                    loadedPostId = system.Modules
                        .FirstOrDefault(m => m.IsHeader && m.AssociatedFrameConfiguration?.LeftPost != null)?
                        .AssociatedFrameConfiguration.LeftPost.PostCatalogId;
                }
                if (!string.IsNullOrWhiteSpace(loadedPostId))
                {
                    PostBox.SelectedValue = loadedPostId;
                }
            }
            finally
            {
                suppressRecompose = false;
            }

            BindModules();
            UpdateSelectedPanel();
            UpdateSummary();
            UpdateSafetyButton();
            DrawSideView();
        }

        /// <summary>Open the editor pre-loaded with an existing drawn system (from its embedded payload), keeping Id/Name.
        /// <paramref name="sourceProject"/> is the project the system was read from; passing it lets a re-save preserve its
        /// wrapper metadata (I-11).</summary>
        public void LoadExisting(DynamicRackDesign loaded, string id, string name, RackProject sourceProject = null)
        {
            if (loaded == null)
            {
                return;
            }

            this.sourceProject = sourceProject;
            session.Identity.Adopt(id, name); // keep the drawn system's GUID + name (I-15)
            if (NameBox != null)
            {
                NameBox.Text = name ?? string.Empty;
            }

            isEditingExisting = true;
            bomItemsNotice = BomItemsDraft.ClassicBomNotice(sourceProject?.BomItems); // I-77-L02
            UpdateDrawButtons();

            RestoreFrom(loaded);
        }

        /// <summary>Load a design opened from the library as a NEW insert: keeps the "Insertar" button and mints a fresh
        /// GUID on insert (unlike <see cref="LoadExisting"/>, which is the in-place round-trip edit).</summary>
        public void LoadDesignForNew(DynamicRackDesign loaded, string name, RackProject sourceProject = null)
        {
            if (loaded == null)
            {
                return;
            }

            this.sourceProject = sourceProject;
            if (NameBox != null && !string.IsNullOrWhiteSpace(name))
            {
                NameBox.Text = name.Trim();
            }

            RestoreFrom(loaded);
            NoticeLibraryItems(sourceProject);
        }

        // I-77-L02: the rack this window inserts is drawn without the calculated items of the design, so it says it.
        private void NoticeLibraryItems(RackProject project)
        {
            bomItemsNotice = BomItemsDraft.ClassicLibraryNotice(project?.BomItems);
            if (bomItemsNotice != null) SetStatus(bomItemsNotice, true);
        }

        private void InsertLateral_Click(object sender, RoutedEventArgs e)
            => RequestDraw(RackEmbedDocument.ViewLateral, -1, updateOnly: false);

        private void InsertExit_Click(object sender, RoutedEventArgs e)
            => RequestDraw(RackEmbedDocument.ViewFrontal, (int)DynamicRackEnd.Exit, updateOnly: false);

        private void InsertEntrance_Click(object sender, RoutedEventArgs e)
            => RequestDraw(RackEmbedDocument.ViewFrontal, (int)DynamicRackEnd.Entrance, updateOnly: false);

        private void InsertPlanta_Click(object sender, RoutedEventArgs e)
            => RequestDraw(RackEmbedDocument.ViewPlanta, -1, updateOnly: false);

        private void InsertBatch_Click(object sender, RoutedEventArgs e)
        {
            if (system == null) { SetStatus("Genera la vista antes de insertar en AutoCAD.", true); return; }
            if (!TryValidateOptionalInputs(out var invalid)) { SetStatus(invalid, true); return; }
            if (!Recompose()) return;
            var options = new System.Collections.Generic.List<Views.RackViewBatchOption>
            {
                new Views.RackViewBatchOption("Frontal · salida", RackViewAddress.FlowEnd(RackFlowEnd.Exit)),
                new Views.RackViewBatchOption("Frontal · entrada", RackViewAddress.FlowEnd(RackFlowEnd.Entrance)),
                new Views.RackViewBatchOption("Planta", RackViewAddress.Whole(DimensionViewKind.Planta))
            };
            foreach (var cut in new DynamicSystemLateralBuilder().Cortes(system, catalog))
                options.Insert(options.Count - 1, new Views.RackViewBatchOption(
                    "Lateral · poste " + (cut.PostIndex + 1), RackViewAddress.Post(cut.PostIndex)));
            if (!Views.RackViewBatchDialogPresenter.TryShow(this, RackSystemKind.PalletFlow, options, out var views)) return;
            session.Identity.SetName(NameBox?.Text?.Trim());
            session.SetModel(design, system);
            session.RequestInsertViews(views, ctx =>
            {
                var syntax = RackViewCodec.Encode(RackSystemKind.PalletFlow, ctx.Views[0]);
                return new DynamicInsertionRequest(system, design, ctx.Id, ctx.Name, syntax.View, syntax.Section, SourceProjectToInsert);
            });
            Close();
        }

        private void UpdateExisting_Click(object sender, RoutedEventArgs e)
            => RequestDraw(null, -1, updateOnly: true);

        private void RequestDraw(string view, int section, bool updateOnly)
        {
            if (!canInsertInAutoCad)
            {
                SetStatus("El dibujo en AutoCAD solo está disponible cuando el sistema se abre desde AutoCAD.", true);
                return;
            }

            if (!isEditingExisting && updateOnly)
            {
                SetStatus("Actualizar requiere abrir un rack existente con RACKEDITAR.", true);
                return;
            }

            if (!isEditingExisting && !IsFirstViewExposed(FirstViewAddress(view, section)))
            {
                SetStatus("La vista elegida no está disponible como primera vista del sistema dinámico.", true);
                return;
            }

            if (system == null)
            {
                SetStatus("Genera la vista antes de insertar en AutoCAD.", true);
                return;
            }

            if (!TryValidateOptionalInputs(out var invalid)) { SetStatus(invalid, true); return; }
            if (!Recompose()) { return; }

            // The placement jig needs the editor free, so only flag the request and close; the host command
            // draws the system once every modal window is gone. Route it through the shared session (I-15): it captures
            // the (trimmed) name, ensures the GUID, normalizes view/section and builds the typed payload — same values.
            session.Identity.SetName(NameBox?.Text?.Trim());
            session.SetModel(design, system);
            if (updateOnly)
            {
                session.RequestUpdate(ctx => new DynamicInsertionRequest(system, design, ctx.Id, ctx.Name, ctx.View, ctx.Section, SourceProjectToInsert));
            }
            else
            {
                session.RequestInsert(view, section, ctx => new DynamicInsertionRequest(system, design, ctx.Id, ctx.Name, ctx.View, ctx.Section, SourceProjectToInsert));
            }

            Close();
        }

        private static RackViewAddress FirstViewAddress(string view, int section)
        {
            if (string.Equals(view, RackEmbedDocument.ViewFrontal, StringComparison.OrdinalIgnoreCase))
            {
                return RackViewAddress.FlowEnd(
                    section == (int)DynamicRackEnd.Entrance ? RackFlowEnd.Entrance : RackFlowEnd.Exit);
            }

            if (string.Equals(view, RackEmbedDocument.ViewPlanta, StringComparison.OrdinalIgnoreCase))
            {
                return RackViewAddress.Whole(DimensionViewKind.Planta);
            }

            return RackViewAddress.Post(Math.Max(0, section));
        }

        private void Close_Click(object sender, RoutedEventArgs e)
        {
            Close();
        }

        private enum DynamicPreviewMode
        {
            Lateral,
            FrontalExit,
            FrontalEntrance
        }

        // ---- Helpers ----

        private void SetStatus(string message, bool isError) => UiSupport.SetStatus(StatusText, message, isError);

        private static string Num(double value)
        {
            return value.ToString("0.##", CultureInfo.InvariantCulture);
        }

        private static bool TryNum(string text, out double value) => UiSupport.TryNum(text, out value);
    }
}
