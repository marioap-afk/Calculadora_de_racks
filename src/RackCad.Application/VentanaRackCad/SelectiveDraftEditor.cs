using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Runtime.CompilerServices;
using RackCad.Application.BomItems;
using RackCad.Application.Catalogs;
using RackCad.Application.Persistence;
using RackCad.Application.ProjectVariables;
using RackCad.Application.Systems.Selective;
using RackCad.Application.Systems.Shared;
using RackCad.Domain.RackFrames;
using RackCad.Domain.Systems.Selective;
using RackCad.Domain.Systems.Shared;

namespace RackCad.Application.VentanaRackCad
{
    /// <summary>
    /// What «Actualizar» hands to AutoCAD for a Selectivo: copies of the design (and its JSON) and of the system, which share no object (a
    /// reader of the system, such as the cuts, never changes the design that is written), the trimmed name and the
    /// final state of every linked property, which the drawing half of RACKEDITAR reconciles onto the authored document so a binding the
    /// user did not touch is kept exactly as it was read. <paramref name="Opening"/> (I-74, Proposal V5 §6.1) is the observation of the
    /// opening the draft carries, untouched; null for a new rack, which brings its document (<paramref name="Carrier"/>) and its products.
    /// </summary>
    public sealed record SelectiveDraftSnapshot(
        string DesignJson,
        string Name,
        SelectivePalletDesign Design,
        SelectiveRackSystem System,
        IReadOnlyDictionary<PropertyId, LinkedPropertyEditState> LinkedPropertyFinalStates,
        SelectiveOpeningObservation Opening = null,
        SelectivePalletDesignDocument Carrier = null, RackCatalog Products = null)
    {
        /// <summary>The calculated items of the BOM of the draft (I-77, ADR-0063); null when it has none.</summary>
        public IReadOnlyList<BomItemDocument> BomItems { get; init; }
    }

    /// <summary>
    /// The outcome of one write of the draft: how many cells, fronts or fondos it wrote, how many of the asked ones do not exist in a fondo
    /// of the scope (a front that only exists in one fondo), or why it wrote nothing at all.
    /// </summary>
    public sealed record SelectiveDraftEdit(int Written, int Omitted, string Error)
    {
        public bool Refused => Error != null;

        public static SelectiveDraftEdit Refuse(string error) => new SelectiveDraftEdit(0, 0, error);

        /// <summary>I-76: how many of the asked cells or fronts were left out because a frente or level template gives them.</summary>
        public int Templated { get; init; }

        /// <summary>What the editor tells the user: the reason of a refusal, or what was not written because it does not exist there.</summary>
        public string Notice => Error ?? Join(Omitted <= 0
            ? null
            : Written > 0
                ? "Parte de lo elegido no existe en todos los fondos: se escribió solo donde existe."
                : "Lo elegido no existe en los fondos de la vista: no se escribió nada.",
            Templated <= 0 ? null : SelectiveDraftEditor.TemplatedCellsText);

        private static string Join(string first, string second) => first == null ? second : second == null ? first : first + " " + second;
    }

    /// <summary>
    /// A value read over the fondos of the scope (decision 2 of the Owner on Selectivo: what you see is where you write). It varies when
    /// two instances differ; <see cref="Missing"/> counts the asked positions that a fondo of the scope does not have.
    /// </summary>
    public readonly struct SelectiveScopedValue<T>
    {
        public SelectiveScopedValue(int count, int missing, bool varies, T value)
        {
            Count = count;
            Missing = missing;
            Varies = varies;
            Value = value;
        }

        /// <summary>How many instances were read.</summary>
        public int Count { get; }

        /// <summary>How many asked instances do not exist in a fondo of the scope.</summary>
        public int Missing { get; }

        /// <summary>True when two instances differ («Varía»).</summary>
        public bool Varies { get; }

        /// <summary>The common value; the default when it varies or when nothing was read.</summary>
        public T Value { get; }

        public bool HasValue => Count > 0 && !Varies;
    }

    /// <summary>One front of one fondo as the draft holds it (read only; the segments are copies).</summary>
    public sealed record SelectiveDraftFront(
        int Fondo,
        int Front,
        int LevelCount,
        bool FloorBeam,
        double FloorBeamRise,
        double? HeightOverride,
        IReadOnlyList<SelectiveSegment> Segments)
    {
        /// <summary>The front is split in tramos («medio frente»).</summary>
        public bool IsSplit => Segments != null && Segments.Count > 0;
    }

    /// <summary>One fondo (a line in depth) as the draft holds it.</summary>
    public sealed record SelectiveDraftFondo(int Fondo, int FrontCount, double PalletDepth, double? CabeceraDepthOverride, double CabeceraDepth);

    /// <summary>
    /// The automatic values next to the manual ones (the approved draft: «Automático: …», «Calculada: ≈ …»): the distinct larguero lengths
    /// and front heights the resolver gives with those manual values emptied (<see cref="SelectiveDraftEditor.AutomaticValues"/>).
    /// </summary>
    public sealed record SelectiveAutomaticValues(IReadOnlyList<double> BeamLengths, IReadOnlyList<double> Heights);

    /// <summary>
    /// The counts of «Calculado» of the window (the approved draft: «Cabeceras», «Largueros», «Separadores»), read from the BOM of the
    /// system (<see cref="SelectiveBomBuilder.Build"/>) and never counted again here: the cabeceras (one per frame, the intermediate ones
    /// of a half front included), the largueros (front and back of every beam) and the separators between fondos, as the BOM lists them.
    /// The BOM imposes the depth of its fondo on the custom cabeceras of the system it reads: the window counts through
    /// <see cref="SelectiveDraftEditor.BomCounts"/>, on a system of its own.
    /// </summary>
    public sealed record SelectiveBomCounts(int Cabeceras, int Largueros, int Separadores)
    {
        /// <summary>The counts of the BOM of that system; zeros for no system.</summary>
        public static SelectiveBomCounts Of(SelectiveRackSystem system, RackCatalog catalog)
        {
            if (system == null) return new SelectiveBomCounts(0, 0, 0);
            var components = SelectiveBomBuilder.Build(system, catalog).Components;
            int Sum(string category) => components.Where(c => string.Equals(c.Category, category, StringComparison.Ordinal)).Sum(c => c.Quantity);
            return new SelectiveBomCounts(Sum(RackCad.Application.Bom.BomBuilder.Cabecera), Sum(RackCad.Application.Systems.Larguero.LargueroBomBuilder.Larguero),
                Sum(SelectiveBomBuilder.Separador));
        }
    }

    /// <summary>
    /// The draft of ONE Selectivo rack in the RackCad window (I-64 A-14, line D, Selectivo E1-A), with no WPF and no AutoCAD. It is the SAME
    /// recomposition as the classic editor (<c>RackSelectiveWindow</c>): the editor state of I-20 (<see cref="SelectiveEditorState"/>,
    /// one matrix per fondo), the <see cref="SelectiveDesignInputs"/> the classic editor reads from its boxes, the assembly of
    /// <see cref="SelectiveEditorState.BuildDesign"/> and the <see cref="SelectiveGeometryResolver"/>; the writes go through the same
    /// operations of the state the classic editor uses (I-43: fondo targets, front operations, cells reached by
    /// <see cref="SelectiveTargetResolver"/>). It adds no geometry of its own.
    ///
    /// <para>
    /// The fondo the classic editor is «editing» is always fondo 0 here, and its slot is committed after every write, so every read comes
    /// from the slots (the stale slot of I-20 never leaks out). Where the classic editor has «Editando fondo» and «Fondos destino», the draft
    /// has ONE scope (decision 2): all the fondos, or fondo n. What it reads over the scope says «varía» when the fondos differ, and a front
    /// that only one fondo has is reported as missing in the other.
    /// </para>
    /// <para>
    /// Declared differences with the classic editor, each with its test (like D-04 of Dinámico): (1) a value keeps its full precision,
    /// where the classic editor rounds the post peralte and the separations to three decimals through its boxes; (2) a post that the
    /// catalog does not have gives way to the first post of the list, as in the classic editor, but the draft says so, and a catalog post
    /// written with other capitals is that post (with the catalog of today, one post, the classic list ends on the same post). The
    /// holguras (decision 12): the window does not offer «=Variable», so a linked holgura
    /// opens with its effective value and is read only (<see cref="IsLinked"/>); the final states keep its binding exactly as it was read,
    /// as the classic editor does when the user does not touch it. The work of <c>LinkedPropertyEditor</c> is not touched.
    /// </para>
    /// <para>
    /// A recomposition that cannot run says why in <see cref="LastError"/> and keeps the last valid design and system; they are never the
    /// objects the state holds, so nothing edited afterwards reaches them, and the system never shares an object with the design, so no
    /// reader of the system changes the design (I-1 of the review of the entrega 2). Nothing here writes the drawing.
    /// </para>
    /// </summary>
    public sealed partial class SelectiveDraftEditor
    {
        private static readonly PropertyId Tolerance = ProjectPropertyIds.SelectivePalletTolerance;
        private static readonly PropertyId Clearance = ProjectPropertyIds.SelectiveVerticalClearance;
        private static readonly PropertyId Peralte = ProjectPropertyIds.SelectivePostPeralte;

        // The two holguras: a draft has their literal state from the start, as the classic editor (the peralte has a state when one is read).
        private static readonly PropertyId[] Holguras = { Clearance, Tolerance };

        private readonly SelectiveEditorState _state = new SelectiveEditorState();
        private readonly SelectiveGeometryResolver _resolver = new SelectiveGeometryResolver();
        private readonly SelectivePalletDesignStore _store = new SelectivePalletDesignStore();
        private readonly List<double> _separators = new List<double>();
        private readonly List<SelectiveSafetySelection> _safety = new List<SelectiveSafetySelection>();

        // I-74 Lote 03 (Proposal V3 §2): the rack rows of the context and the value of each one, the only place that holds it. The value of
        // a family row lives in the selection that governs, in _safety.
        private readonly IReadOnlyList<SelectiveLinkedPropertyDescriptor> _rackRows;
        private readonly IReadOnlyList<SelectiveLinkedPropertyDescriptor> _familyRows;
        private readonly Dictionary<PropertyId, double> _values = new Dictionary<PropertyId, double>();
        private SelectivePalletDesignDocument _carrier;
        private readonly Dictionary<PropertyId, LinkedPropertyEditState> _linkedStates = new Dictionary<PropertyId, LinkedPropertyEditState>();
        private readonly Dictionary<PropertyId, double> _linkedEffective = new Dictionary<PropertyId, double>();
        private readonly Dictionary<PropertyId, string> _linkedNames = new Dictionary<PropertyId, string>();

        // I-74 (Proposal V5 §6.2): the linked states of every valid recomposition, by the design it published. RestoreLastValid gives back
        // those of the design that is the last valid one now, also when the guard of the splits took it back to the one of before a write
        // (KeepTheSplits). Weak: a design nobody holds any longer takes its states with it.
        private readonly ConditionalWeakTable<SelectivePalletDesign, LinkedSnapshot> _validLinked = new ConditionalWeakTable<SelectivePalletDesign, LinkedSnapshot>();

        // I-74 (Proposal V5 §6.1): the observation of the opening, private; it leaves only in SnapshotForWrite. Immutable in depth.
        private SelectiveOpeningObservation _opening;

        // The run-wide floor-beam rise a loaded document carried: written again only for older readers (I-43, gate 8A).
        private double _legacyFloorBeamRise = SelectiveRackDefaults.DefaultFloorBeamRise;

        // The dimension views as loaded: the choice of the user keeps its unknown bits (I-50, ADR-0035).
        private DimensionViewVisibility? _loadedDimensionViews;

        public SelectiveDraftEditor(RackCatalog catalog) : this(SelectiveLinkedContext.Of(catalog)) { }

        public SelectiveDraftEditor(SelectiveLinkedContext context)
        {
            LinkedContext = context ?? throw new ArgumentNullException(nameof(context));
            Catalog = context.Products ?? throw new ArgumentNullException(nameof(context));
            _rackRows = context.Properties.Ordered().Where(row => row.Target is SelectiveLinkedTarget.Rack).ToList();
            _familyRows = context.Properties.Ordered().Where(row => row.Target is SelectiveLinkedTarget.Family).ToList();

            // The defaults of the classic editor's constructor: the first larguero of its list, 2 fronts × 4 levels, one fondo of 48 in.
            _state.DefaultBeamId = BeamChoices.FirstOrDefault()?.Id?.Trim();
            _state.InitMatrix(2, 4);
            _state.FondoMatrices.Clear();
            _state.FondoMatrices.Add(_state.SnapshotWorking(SelectiveRackDefaults.DefaultPalletDepth, 0.0));
            _state.SelectedFondo = 0;
            _state.MaterializeFloorBeamRises(_legacyFloorBeamRise);
            _state.SyncPostCabeceras();

            PostId = ChoosePost(Catalog.Defaults?.Post, out _);
            ReadValues(new SelectivePalletDesign { PostPeralte = NewFormedPeralte, PostId = PostId }); // the post is a rack row too (I-74 Lote 07)
            DeclareLiterals();
            AimAtScope();
        }

        // ------------------------------------------------------------------ the rack-wide inputs

        public RackCatalog Catalog { get; }

        /// <summary>The rows and the products the draft decides with.</summary>
        public SelectiveLinkedContext LinkedContext { get; }

        /// <summary>The fields of the window that edit a rack row of the context, in their order.</summary>
        public IReadOnlyList<SelectiveLinkedField> RackFields => _rackRows.Where(row => row.Field != null).Select(row => row.Field).OrderBy(field => field.Order).ToList();

        /// <summary>The fields of the window that edit a row of the family <paramref name="type"/>, in their order.</summary>
        public IReadOnlyList<SelectiveLinkedField> FamilyFields(string type)
            => _familyRows.Where(row => row.Field != null && SelectiveSafetyDefaults.IsType(((SelectiveLinkedTarget.Family)row.Target).Type, type))
                .Select(row => row.Field).OrderBy(field => field.Order).ToList();

        /// <summary>What governs <paramref name="property"/> now; null when its element is not in the rack.</summary>
        public double? EffectiveOf(PropertyId property)
            => property == SelectiveCountProperties.Fondos ? FondoCount // the count is the structure (I-74 Lote 08, ADR-0060 §5)
                : property == SelectiveChoiceProperties.HeaderType ? HeaderTypes.Of(HeaderConstruction) // and so is the type (Lote 18)
                : _values.TryGetValue(property, out var value) ? value
                : !LinkedContext.Properties.TryGetDescriptor(property, out var row) ? null
                : row.Place.HasValue ? ReadPlace(row) : SelectiveLinkedValues.Value(row, Holding(_safety), LinkedContext);

        /// <summary>Whether a link of that property has one piece to follow in this rack; without it, only its number can be written (CD-L03-124).</summary>
        public bool CanLink(PropertyId property)
            => LinkedContext.Properties.TryGetDescriptor(property, out var row)
               && (row.Place.HasValue ? ReadPlace(row).HasValue
                   : SelectiveLinkedValues.Locate(row, Holding(_safety), LinkedContext).State == SelectiveLinkedTargetState.Present
                     && (property != SelectiveSafetyProperties.TopeAgainst || EffectiveOf(property) > 0.0)); // in a face there is nothing to choose

        /// <summary>The name of the rack (trimmed when written).</summary>
        public string Name { get; set; }

        /// <summary>The post of the rack, by its catalog id. A rack row (I-74 Lote 07, ADR-0059): read only while a variable of posts governs it.</summary>
        public string PostId { get => Choice(SelectiveChoiceProperties.Post); set => PutChoice(SelectiveChoiceProperties.Post, value); }

        /// <summary>«Peralte poste», in inches.</summary>
        public double PostPeralte { get => ValueOf(Peralte); set => PutValue(Peralte, value); }

        public FrameConstruction HeaderConstruction { get; set; }

        /// <summary>The horizontal tolerance, in inches. Read only while a project variable or a formula governs it (<see cref="IsLinked"/>).</summary>
        public double PalletTolerance { get => ValueOf(Tolerance); set => PutValue(Tolerance, value); }

        /// <summary>The vertical clearance, in inches. Read only while a project variable or a formula governs it (<see cref="IsLinked"/>).</summary>
        public double VerticalClearance { get => ValueOf(Clearance); set => PutValue(Clearance, value); }

        // I-74 Lote 06 (ADR-0058): the five yes/no of the rack are rack rows, held as 1 or 0 where the measures keep their number, so a
        // variable Sí/No can govern them. Read only while one does (IsLinked).
        public bool DrawBasePlate { get => YesNo(SelectiveYesNoProperties.DrawBasePlate); set => PutYesNo(SelectiveYesNoProperties.DrawBasePlate, value); }

        public bool NumberFronts { get => YesNo(SelectiveYesNoProperties.NumberFronts); set => PutYesNo(SelectiveYesNoProperties.NumberFronts, value); }

        public bool NumberLevels { get => YesNo(SelectiveYesNoProperties.NumberLevels); set => PutYesNo(SelectiveYesNoProperties.NumberLevels, value); }

        public bool DrawRackName { get => YesNo(SelectiveYesNoProperties.DrawRackName); set => PutYesNo(SelectiveYesNoProperties.DrawRackName, value); }

        /// <summary>«Mostrar tarimas»: a visual reference in the frontal only; not in the BOM (decision 10).</summary>
        public bool DrawPallets { get => YesNo(SelectiveYesNoProperties.DrawPallets); set => PutYesNo(SelectiveYesNoProperties.DrawPallets, value); }

        // A context built for a test may leave a yes/no out of its rows: then the draft holds it apart, as it did before the lote.
        private readonly Dictionary<PropertyId, bool> _unlinkableYesNo = new Dictionary<PropertyId, bool> { [SelectiveYesNoProperties.DrawBasePlate] = true };

        private bool YesNo(PropertyId property)
            => _values.TryGetValue(property, out var value) ? SelectiveYesNoProperties.Is(value) : _unlinkableYesNo.TryGetValue(property, out var held) && held;

        private void PutYesNo(PropertyId property, bool value)
        {
            if (_values.ContainsKey(property)) _values[property] = SelectiveYesNoProperties.Of(value);
            else _unlinkableYesNo[property] = value;
        }

        /// <summary>
        /// The annotation scale (1 = 6"); a value that is not positive is written as 1, as the classic editor does. A rack row (I-74 Lote 08,
        /// ADR-0060): read only while a variable of number governs it.
        /// </summary>
        public double AnnotationScale
        {
            get => _values.TryGetValue(SelectiveNumberProperties.TextScale, out var value) ? value : _unlinkableScale;
            set
            {
                if (_values.ContainsKey(SelectiveNumberProperties.TextScale)) _values[SelectiveNumberProperties.TextScale] = value;
                else _unlinkableScale = value;
            }
        }

        // A context built for a test may leave the scale out of its rows: then the draft holds it apart, as it did before the lote.
        private double _unlinkableScale = 1.0;

        /// <summary>«Cotas». A rack row (I-74 Lote 07, ADR-0059): read only while a variable of the list «Cotas» governs it.</summary>
        public DimensionDetail Dimensions
        {
            get => SelectiveChoiceOffers.DimensionsOf(Choice(SelectiveChoiceProperties.Dimensions)) ?? DimensionDetail.None;
            set => PutChoice(SelectiveChoiceProperties.Dimensions, value.ToString());
        }

        // A context built for a test may leave a choice out of its rows: then the draft holds its text apart, as it did before the lote.
        private readonly Dictionary<PropertyId, string> _unlinkableChoice = new Dictionary<PropertyId, string>();

        private string Choice(PropertyId property)
            => _values.TryGetValue(property, out var value) ? ChoiceCodes.TextOf(value) : _unlinkableChoice.TryGetValue(property, out var held) ? held : null;

        private void PutChoice(PropertyId property, string text)
        {
            if (_values.ContainsKey(property)) _values[property] = ChoiceCodes.OfOrNull(text) ?? 0.0;
            else _unlinkableChoice[property] = text;
        }

        /// <summary>
        /// The dimension views that are written: the loaded policy, exact, until <see cref="SetDimensionViews"/> or a variable chooses them.
        /// I-74 Lote 09 (ADR-0062 §6): its three boxes are yes/no rows of the rack, so a variable Sí/No can govern each one; the policy is
        /// the one the boxes say, with the rule of the classic editor (<see cref="DimensionViewPolicy.FromEditor"/>).
        /// </summary>
        public DimensionViewVisibility? DimensionViews
        {
            get
            {
                if (!SelectiveYesNoProperties.DimensionViews.All(box => _values.ContainsKey(box.Property))) return _unlinkableViews;
                return Views(YesNo(SelectiveYesNoProperties.DimensionsFrontal), YesNo(SelectiveYesNoProperties.DimensionsLateral),
                    YesNo(SelectiveYesNoProperties.DimensionsPlanta));
            }
            set
            {
                _unlinkableViews = value;
                foreach (var (property, kind) in SelectiveYesNoProperties.DimensionViews)
                {
                    if (_values.ContainsKey(property)) _values[property] = SelectiveYesNoProperties.Of(DimensionViewPolicy.Shows(value, kind));
                }
            }
        }

        // A context built for a test may leave the boxes out of its rows: then the draft holds the policy apart, as it did before the lote.
        private DimensionViewVisibility? _unlinkableViews;

        /// <summary>
        /// The dimension style; null (or «(Automático)») is the automatic one. A rack row (I-74 Lote 18): read only while a variable of the list
        /// «Estilo de cota» governs it.
        /// </summary>
        public string DimensionStyle
        {
            get => _values.TryGetValue(SelectiveChoiceProperties.DimensionStyle, out var value) ? DrawingDimensionStyles.Of(value) : _unlinkableStyle;
            set
            {
                if (_values.ContainsKey(SelectiveChoiceProperties.DimensionStyle)) _values[SelectiveChoiceProperties.DimensionStyle] = DrawingDimensionStyles.Code(value);
                else _unlinkableStyle = DrawingDimensionStyles.Named(value);
            }
        }

        // A context built for a test may leave the style out of its rows: then the draft holds it apart, as it did before the lote.
        private string _unlinkableStyle;

        /// <summary>
        /// The views chosen by the user: the policy of the classic editor, keeping the unknown bits of the loaded one. Boxes that are back to
        /// what the loaded policy shows are «not touched» (<see cref="DimensionViewPolicy.FromEditor"/>), so the value is the loaded one,
        /// exactly: a legacy rack (no policy) unticked and ticked again stays with no policy (S-22, M-05 of the review of the entrega 1).
        /// </summary>
        public void SetDimensionViews(bool frontal, bool lateral, bool planta)
        {
            DimensionViews = Views(frontal, lateral, planta);
        }

        // The policy the three boxes say: the loaded one, exactly, while they say what it shows; otherwise the rule of the classic editor.
        private DimensionViewVisibility? Views(bool frontal, bool lateral, bool planta)
        {
            var touched = frontal != Shows(_loadedDimensionViews, DimensionViewKind.Frontal)
                          || lateral != Shows(_loadedDimensionViews, DimensionViewKind.Lateral)
                          || planta != Shows(_loadedDimensionViews, DimensionViewKind.Planta);
            return DimensionViewPolicy.FromEditor(_loadedDimensionViews, touched, frontal, lateral, planta);
        }

        /// <summary>Whether that type of view draws dimensions with the current policy (the rule of ADR-0035, as the classic boxes show it).</summary>
        public bool ShowsDimensions(DimensionViewKind kind) => Shows(DimensionViews, kind);

        private static bool Shows(DimensionViewVisibility? views, DimensionViewKind kind)
            => DimensionViewPolicy.EffectiveDetail(DimensionDetail.Minimal, views, kind) != DimensionDetail.None;

        /// <summary>The posts of the catalog, in the order of the classic list.</summary>
        public IReadOnlyList<ProfileCatalogEntry> PostChoices => Choices(RackHeaderPosts.For(Catalog, HeaderConstruction));

        /// <summary>The largueros of the catalog, in the order of the classic list.</summary>
        public IReadOnlyList<BeamProfileCatalogEntry> BeamChoices => Choices(Catalog.BeamProfiles);

        /// <summary>The peraltes the catalog allows for a larguero, as the list of the classic cell editor offers them.</summary>
        public IReadOnlyList<double> BeamPeraltes(string beamId)
        {
            var raw = Catalog.BeamProfiles?.FirstOrDefault(b => string.Equals(b?.Id?.Trim(), beamId?.Trim(), StringComparison.OrdinalIgnoreCase))?.Peraltes;
            return PeralteList.Parse(raw);
        }

        // ------------------------------------------------------------------ the holguras (decision 12)

        /// <summary>
        /// True when a project variable or a formula governs that holgura. The window does not offer «=Variable», so it shows the effective
        /// value read only; the final states keep the binding as it was read.
        /// </summary>
        public bool IsLinked(PropertyId property)
            => _linkedStates.TryGetValue(property, out var state) && state != null && state.Source.Kind != LinkedPropertySourceKind.Literal;

        public bool PalletToleranceIsLinked => IsLinked(Tolerance);

        public bool VerticalClearanceIsLinked => IsLinked(Clearance);

        /// <summary>Why that holgura is read only in the window; null when it belongs to the rack.</summary>
        public string LinkedReadOnlyReason(PropertyId property)
        {
            if (!IsLinked(property)) return null;
            var known = LinkedContext.Properties.TryGetDescriptor(property, out var row);
            var governs = known && row.Text?.WithArticle?.StartsWith("las ", StringComparison.Ordinal) == true ? "Las gobierna " // «Cotas» (Lote 07)
                : known && row.Text?.Feminine == false ? "Lo gobierna " : "La gobierna ";
            if (_linkedStates[property].IsExpression) return governs + "una fórmula del dibujo: en esta ventana es de solo lectura.";
            return governs + (_linkedNames.TryGetValue(property, out var name) && !string.IsNullOrWhiteSpace(name)
                ? "la variable de proyecto «" + name.Trim() + "»: en esta ventana es de solo lectura."
                : "una variable de proyecto: en esta ventana es de solo lectura.");
        }

        /// <summary>
        /// The final state of every linked property for the design of the last valid recomposition: a property of the rack is the literal
        /// the design has now, read by its descriptor (I-74, I-12: a literal of the peralte written in the draft reaches the document); a
        /// linked one is its state, so its binding and its frozen literal survive the write.
        /// </summary>
        public IReadOnlyDictionary<PropertyId, LinkedPropertyEditState> LinkedPropertyFinalStates => FinalStatesFor(Design);

        // I-74 (Proposal V5 §4, I-17): why the literal writers of the peralte of the rack write nothing while a source governs it.
        private string LinkedPeralteReason()
        {
            if (_linkedStates.TryGetValue(Peralte, out var state) && state != null && state.IsExpression)
                return "El peralte del poste lo gobierna una fórmula: para cambiarlo, cambia la fórmula o desvincúlalo en «Peralte del poste».";
            return _linkedNames.TryGetValue(Peralte, out var name) && !string.IsNullOrWhiteSpace(name)
                ? "El peralte del poste lo gobierna la variable de proyecto «" + name.Trim() + "»: para cambiarlo, cambia la variable o desvincúlalo en «Peralte del poste»."
                : "El peralte del poste lo gobierna una variable de proyecto: para cambiarlo, cambia la variable o desvincúlalo en «Peralte del poste».";
        }

        // ------------------------------------------------------------------ the fondos, the matrix and the scope

        /// <summary>How many fondos (lines in depth) the rack has.</summary>
        public int FondoCount => Math.Max(1, _state.FondoMatrices.Count);

        /// <summary>The scope of the writes and of the «varía» reads: null = all the fondos (where the window starts), else that fondo.</summary>
        public int? FondoScope { get; private set; }

        /// <summary>The fondos of the scope, ascending.</summary>
        public IReadOnlyList<int> ScopeFondos => FondoScope is int fondo ? new[] { fondo } : Enumerable.Range(0, FondoCount).ToArray();

        /// <summary>Sets the scope: null for all the fondos, or a fondo the rack has (another one gives all the fondos).</summary>
        public void SetFondoScope(int? fondo)
        {
            FondoScope = fondo is int f && f >= 0 && f < FondoCount ? f : (int?)null;
            AimAtScope();
        }

        /// <summary>
        /// Runs <paramref name="body"/> (a read or a write of the draft) with that scope, whatever the scope of the view is, and puts the
        /// scope of the view back afterwards, also when the body throws. The «Rack» tab of the window writes the whole rack through it (null,
        /// every fondo: the same write as «Todo» of the matrix with «Todos los fondos»), and the table «Fondos» one fondo. A fondo the rack
        /// no longer has (the body changed the count) leaves the view on all the fondos, as <see cref="SetFondoScope"/> does.
        /// </summary>
        public T WithinScope<T>(int? fondo, Func<T> body)
        {
            if (body == null) throw new ArgumentNullException(nameof(body));
            var view = FondoScope;
            SetFondoScope(fondo);
            try
            {
                return body();
            }
            finally
            {
                SetFondoScope(view);
            }
        }

        /// <summary>Every position (front, level) that some fondo of the scope has: what «Todo» of the matrix selects.</summary>
        public IReadOnlyList<SelectiveMatrixPosition> ScopePositions()
        {
            var positions = new List<SelectiveMatrixPosition>();
            for (var front = 0; front < ScopeFrontCount; front++)
                for (var level = 0; level < ScopeLevelCount(front); level++)
                    positions.Add(new SelectiveMatrixPosition(front, level));
            return positions;
        }

        /// <summary>
        /// What the drawing would have if the manual values of those cells and fronts were emptied («vacío = automático», «vacía =
        /// calculada»), over the fondos of the scope: the larguero length of the front of each cell (the widest level of the front governs,
        /// a manual length of another cell included) and the height of each front. It is the SAME resolver over a copy of the last valid
        /// design with those manual values removed, so no rule of the geometry is repeated here. Distinct values, ascending, with three
        /// decimals; empty before the first valid recomposition.
        /// </summary>
        public SelectiveAutomaticValues AutomaticValues(IEnumerable<SelectiveMatrixPosition> cells, IEnumerable<int> fronts)
        {
            var empty = new SelectiveAutomaticValues(Array.Empty<double>(), Array.Empty<double>());
            if (Design == null) return empty;
            var design = Copy(Design);
            if (design == null) return empty;

            var askedCells = (cells ?? Enumerable.Empty<SelectiveMatrixPosition>()).Distinct().ToList();
            var askedFronts = (fronts ?? Enumerable.Empty<int>()).Distinct().ToList();
            foreach (var fondo in ScopeFondos)
            {
                var bays = DesignBays(design, fondo);
                if (bays == null) continue;
                foreach (var p in askedCells)
                {
                    if (p.FrontIndex < 0 || p.FrontIndex >= bays.Count) continue;
                    var levels = bays[p.FrontIndex].Levels;
                    if (p.LevelIndex >= 0 && p.LevelIndex < levels.Count) levels[p.LevelIndex].BeamLengthOverride = null;
                }

                foreach (var front in askedFronts)
                {
                    if (front >= 0 && front < bays.Count) bays[front].HeightOverride = null;
                }
            }

            var system = _resolver.Resolve(design, Catalog);
            var lengths = new List<double>();
            var heights = new List<double>();
            foreach (var fondo in ScopeFondos)
            {
                var resolved = SelectiveDepthLayout.BaysOfFondo(system, fondo);
                if (resolved == null) continue;
                foreach (var p in askedCells)
                {
                    if (p.FrontIndex >= 0 && p.FrontIndex < resolved.Count && p.LevelIndex >= 0 && p.LevelIndex < LevelCount(fondo, p.FrontIndex))
                        lengths.Add(resolved[p.FrontIndex].BeamLength);
                }

                foreach (var front in askedFronts)
                {
                    if (front >= 0 && front < resolved.Count) heights.Add(resolved[front].Height);
                }
            }

            return new SelectiveAutomaticValues(Distinct(lengths), Distinct(heights));
        }

        /// <summary>
        /// The counts of «Calculado» (<see cref="SelectiveBomCounts"/>) of the last valid design, counted on a system of their own
        /// (<see cref="ResolveCopy"/>). The BOM imposes the depth of its fondo on every custom cabecera it reads, in place
        /// (<see cref="SelectiveCabeceraAuthority.EffectiveCustomAt"/>; ARQ-43-10, deferred). Since I-1 of the review of the entrega 2 that can
        /// no longer reach <see cref="Design"/> (the system is resolved from a copy of its own); counting apart also leaves
        /// <see cref="System"/> as the resolver gave it (I-01 of the review of the polish of the entrega 1). Zeros before the first valid
        /// recomposition.
        /// </summary>
        public SelectiveBomCounts BomCounts() => SelectiveBomCounts.Of(ResolveCopy(), Catalog);

        /// <summary>
        /// A system resolved from a COPY of the last valid design, for a reader that keeps it or imposes on what it reads: the BOM and the
        /// plans of the safety (the depth of its fondo on every custom cabecera, ARQ-43-10) and the classic dialog «Elementos de seguridad»,
        /// which keeps the system it is given. Neither <see cref="Design"/> (whose system never shares an object with it, I-1 of the review of
        /// the entrega 2) nor <see cref="System"/> is touched by what they do. Null before the first valid recomposition.
        /// </summary>
        public SelectiveRackSystem ResolveCopy()
        {
            var design = Copy(Design);
            return design == null ? null : _resolver.Resolve(design, Catalog);
        }

        /// <summary>
        /// The fondo whose fronts give their width to the same fronts of every fondo: the one with the most fronts, the first on a tie
        /// (<see cref="SelectiveDepthLayout.MasterFondoIndex"/>, the master of the resolver). A manual larguero length of a cell of another
        /// fondo is kept and written, but the drawing does not use it (M-02 of the review of the polish). The resolver only lets another fondo
        /// govern a front where the master has an empty column, which the draft never has (every front keeps at least one level, and a load
        /// pads an empty one). 0 before the first valid recomposition.
        /// </summary>
        public int WidthMasterFondo => System == null ? 0 : SelectiveDepthLayout.MasterFondoIndex(System);

        // The design bays of a fondo, as the resolver reads them (a fondo with no own bays uses those of fondo 0).
        private static IList<SelectiveBayDesign> DesignBays(SelectivePalletDesign design, int fondo)
        {
            if (fondo <= 0) return design.Bays;
            var index = fondo - 1;
            return index < design.ExtraFondoBays.Count && design.ExtraFondoBays[index] != null && design.ExtraFondoBays[index].Count > 0
                ? design.ExtraFondoBays[index]
                : design.Bays;
        }

        private static IReadOnlyList<double> Distinct(IEnumerable<double> values)
            => values.Select(v => Math.Round(v, 3)).Distinct().OrderBy(v => v).ToList();

        public int FrontCount(int fondo) => Slot(fondo)?.Bays.Count ?? 0;

        public int LevelCount(int fondo, int front)
        {
            var slot = Slot(fondo);
            return slot != null && front >= 0 && front < slot.Bays.Count ? slot.Bays[front].Count : 0;
        }

        /// <summary>The most fronts a fondo of the scope has (the columns of the matrix of the window).</summary>
        public int ScopeFrontCount => ScopeFondos.Select(FrontCount).DefaultIfEmpty(0).Max();

        /// <summary>The most levels that front has in a fondo of the scope (the rows of its column).</summary>
        public int ScopeLevelCount(int front) => ScopeFondos.Select(fondo => LevelCount(fondo, front)).DefaultIfEmpty(0).Max();

        /// <summary>A copy of a cell; null when that fondo does not have it.</summary>
        public SelectiveEditorCell Cell(int fondo, int front, int level)
        {
            var slot = Slot(fondo);
            if (slot == null || front < 0 || front >= slot.Bays.Count) return null;
            var column = slot.Bays[front];
            return level >= 0 && level < column.Count ? column[level].Clone() : null;
        }

        /// <summary>A front of a fondo; null when that fondo does not have it.</summary>
        public SelectiveDraftFront Front(int fondo, int front)
        {
            var slot = Slot(fondo);
            if (slot == null || front < 0 || front >= slot.Bays.Count) return null;
            var segments = front < slot.BaySegments.Count ? slot.BaySegments[front] : null;
            return new SelectiveDraftFront(
                fondo,
                front,
                slot.Bays[front].Count,
                front < slot.FloorBeams.Count && slot.FloorBeams[front],
                (front < slot.FloorBeamRiseOverrides.Count ? slot.FloorBeamRiseOverrides[front] : null) ?? _legacyFloorBeamRise,
                front < slot.BayHeights.Count ? slot.BayHeights[front] : null,
                (segments ?? new List<SelectiveSegment>()).Select(s => new SelectiveSegment { Length = s.Length, Loaded = s.Loaded }).ToList());
        }

        public SelectiveDraftFondo Fondo(int fondo)
        {
            var slot = Slot(fondo);
            if (slot == null) return null;
            return new SelectiveDraftFondo(
                fondo,
                slot.Bays.Count,
                slot.Depth > 0.0 ? slot.Depth : SelectiveRackDefaults.DefaultPalletDepth,
                slot.CabeceraOverride > 0.0 ? slot.CabeceraOverride : (double?)null,
                _state.CabeceraDepthOfFondo(fondo));
        }

        /// <summary>The value of those cells over the fondos of the scope (a copy of each cell is read).</summary>
        public SelectiveScopedValue<T> ReadCells<T>(IEnumerable<SelectiveMatrixPosition> positions, Func<SelectiveEditorCell, T> read, IEqualityComparer<T> comparer = null)
        {
            var asked = (positions ?? Enumerable.Empty<SelectiveMatrixPosition>()).Distinct().ToList();
            return Scoped(ScopeFondos.SelectMany(fondo => asked.Select(p => Cell(fondo, p.FrontIndex, p.LevelIndex))), read, comparer);
        }

        /// <summary>The value of those fronts over the fondos of the scope.</summary>
        public SelectiveScopedValue<T> ReadFronts<T>(IEnumerable<int> fronts, Func<SelectiveDraftFront, T> read, IEqualityComparer<T> comparer = null)
        {
            var asked = (fronts ?? Enumerable.Empty<int>()).Distinct().ToList();
            return Scoped(ScopeFondos.SelectMany(fondo => asked.Select(front => Front(fondo, front))), read, comparer);
        }

        /// <summary>The value of the fondos of the scope.</summary>
        public SelectiveScopedValue<T> ReadFondos<T>(Func<SelectiveDraftFondo, T> read, IEqualityComparer<T> comparer = null)
            => Scoped(ScopeFondos.Select(Fondo), read, comparer);

        /// <summary>The separation of each gap between consecutive fondos, in inches (none with one fondo).</summary>
        public IReadOnlyList<double> Separators => _separators.ToList();

        /// <summary>How many posts the rack has (the fronts of its longest fondo plus one).</summary>
        public int PostCount => _state.PostPeraltes.Count;

        /// <summary>The own peralte of a post; null when it takes the peralte of the rack.</summary>
        public double? PostPeralteOverride(int post)
            => post >= 0 && post < _state.PostPeraltes.Count && _state.PostPeraltes[post] > 0.0 ? _state.PostPeraltes[post] : (double?)null;

        /// <summary>Whether that post of that fondo carries a custom cabecera (they are kept; they are edited in the classic editor).</summary>
        public bool HasCustomCabecera(int fondo, int post) => _state.CabeceraAt(fondo, post) != null;

        /// <summary>E2-B «Restaurar layout…»: the custom cabecera of that post goes back to the standard one in the fondos of the scope
        /// (the classic «Restablecer poste», without its peralte, which <see cref="SetPostPeralte"/> restores).</summary>
        public SelectiveDraftEdit ResetCustomCabecera(int post)
        {
            if (post < 0 || post >= _state.PostPeraltes.Count) return SelectiveDraftEdit.Refuse("Ese poste no existe.");
            AimAtScope();
            for (var k = 0; k < FondoCount; k++) SetAside(new SelectiveHeaderAddress(k, post)); // I-76: «Propia, solo aquí» gives it back
            var result = _state.ApplyCabeceraToTargets(post, null, configuration => configuration);
            return new SelectiveDraftEdit(result.AppliedFondos.Count, result.OmittedFondos.Count, null);
        }

        // ------------------------------------------------------------------ writes over the scope (the caller recomposes)

        /// <summary>«Número de fondos» of the rack: a new fondo copies fondo 0, the fondos beyond the count are dropped, as in the classic editor.</summary>
        public SelectiveDraftEdit SetFondoCount(int count)
        {
            if (count < 1) return SelectiveDraftEdit.Refuse("Número de fondos inválido (mínimo 1).");
            count = Math.Min(SelectiveRackDefaults.MaxDepthCount, count);
            if (count == FondoCount) return new SelectiveDraftEdit(0, 0, null);

            // I-73 (Proposal §3.6): the tope is read with the number of before; a face stays that face with the new one.
            var before = FondoCount;
            var tope = SelectiveSafetyFamilies.SelectedOfType(_safety, Catalog.SafetyElements, SelectiveSafetyDefaults.TopeType);
            if (TopeRefusal(count) is { } held) return SelectiveDraftEdit.Refuse(held);

            var matrices = _state.FondoMatrices;
            var first = matrices[0];
            while (matrices.Count < count) matrices.Add(_state.CloneAligned(first, first.Bays.Count, first));
            while (matrices.Count > count) matrices.RemoveAt(matrices.Count - 1);

            // The separations follow the classic fields: the gaps that stay keep their value, a new gap takes the last one.
            var current = _separators.ToList();
            _separators.Clear();
            for (var gap = 0; gap < count - 1; gap++) _separators.Add(SelectiveDepthLayout.Separator(current, gap));
            if (tope != null) SelectiveTopePosition.KeepFace(tope, before, count);
            PutTope(); // I-74 Lote 18: a gap is kept counting from an end, so the one a variable gives is written again for this number

            _state.SyncTargetFondos();
            Commit();
            SyncPosts();
            if (FondoScope is int f && f >= count) FondoScope = null;
            AimAtScope();
            return new SelectiveDraftEdit(1, 0, null);
        }

        // I-74 Lote 18: why the rack cannot have «count» fondos while a variable says where its tope goes: it would lose that place.
        private string TopeRefusal(int count)
            => IsLinked(SelectiveSafetyProperties.TopeWhere) && _linkedEffective.TryGetValue(SelectiveSafetyProperties.TopeWhere, out var where)
               && TopePositions.WhereRefusal(count, where) != null
               && LinkedContext.Properties.TryGetDescriptor(SelectiveSafetyProperties.TopeWhere, out var row)
                ? "No se cambió el número de fondos: con " + count.ToString(CultureInfo.InvariantCulture) + (count == 1 ? " fondo" : " fondos") + " el tope no puede ir en «"
                  + LinkedPropertyDomains.Text(row.Domain, where) + "». " + LinkedElementReason(row)
                : null;

        // Puts again where the tope goes and the fondo it goes against, as their variables say.
        private void PutTope()
        {
            PutLinked(SelectiveSafetyProperties.TopeWhere);
            PutAgainst();
        }

        // Another place of the tope starts against the fondo of the left; the one a variable gives is put again (in a face it has none).
        private void PutAgainst() => PutLinked(SelectiveSafetyProperties.TopeAgainst);

        private void PutLinked(PropertyId property)
        {
            if (IsLinked(property) && _linkedEffective.TryGetValue(property, out var value) && LinkedContext.Properties.TryGetDescriptor(property, out var row))
                SelectiveLinkedValues.TryWrite(row, Holding(_safety), value, LinkedContext, out _);
        }

        /// <summary>«Frentes» of every fondo of the scope: each one is resized on its own; a new front copies the last one.</summary>
        public SelectiveDraftEdit SetFrontCount(int fronts)
        {
            if (fronts < 1) return SelectiveDraftEdit.Refuse("Cantidad de frentes inválida (mínimo 1).");
            AimAtScope();
            var result = _state.ApplyBayCountToTargets(fronts);
            _state.MaterializeFloorBeamRises(_legacyFloorBeamRise); // the fronts that just appeared get a direct value
            Commit();
            SyncPosts();
            return new SelectiveDraftEdit(result.AppliedFondos.Count, result.OmittedFondos.Count, null);
        }

        /// <summary>«Profundidad de tarima» of the fondos of the scope; their custom cabeceras follow it.</summary>
        public SelectiveDraftEdit SetPalletDepth(double depth)
        {
            if (!(depth > 0.0) || double.IsInfinity(depth)) return SelectiveDraftEdit.Refuse("Profundidad de tarima inválida.");
            AimAtScope();
            var result = _state.ApplyPalletDepthToTargets(depth);
            Commit();
            return new SelectiveDraftEdit(result.AppliedFondos.Count, result.OmittedFondos.Count, null);
        }

        /// <summary>«Profundidad de cabecera» of the fondos of the scope; null goes back to the rule (tarima − 6").</summary>
        public SelectiveDraftEdit SetCabeceraDepth(double? depth)
        {
            if (depth.HasValue && (!(depth.Value > 0.0) || double.IsInfinity(depth.Value)))
                return SelectiveDraftEdit.Refuse("Profundidad de cabecera inválida (vacía = la de la tarima menos 6\").");
            AimAtScope();
            var result = _state.ApplyCabeceraDepthToTargets(depth);
            Commit();
            return new SelectiveDraftEdit(result.AppliedFondos.Count, result.OmittedFondos.Count, null);
        }

        /// <summary>The separation of one gap between consecutive fondos (zero-based).</summary>
        public SelectiveDraftEdit SetSeparator(int gap, double value)
        {
            if (gap < 0 || gap >= _separators.Count) return SelectiveDraftEdit.Refuse("Esa separación no existe.");
            if (!(value > 0.0) || double.IsInfinity(value)) return SelectiveDraftEdit.Refuse("Separación inválida (debe ser mayor que cero).");
            _separators[gap] = value;
            return new SelectiveDraftEdit(1, 0, null);
        }

        public SelectiveDraftEdit SetPalletFront(IEnumerable<SelectiveMatrixPosition> cells, double frente)
            => !(frente > 0.0) || double.IsInfinity(frente)
                ? SelectiveDraftEdit.Refuse("Frente de tarima inválido.")
                : WriteCells(cells, null, cell => cell.Frente = frente);

        public SelectiveDraftEdit SetPalletHeight(IEnumerable<SelectiveMatrixPosition> cells, double alto)
            => !(alto > 0.0) || double.IsInfinity(alto)
                ? SelectiveDraftEdit.Refuse("Alto de tarima inválido.")
                : WriteCells(cells, null, cell => cell.Alto = alto);

        public SelectiveDraftEdit SetPalletCount(IEnumerable<SelectiveMatrixPosition> cells, int count)
            => count < 1
                ? SelectiveDraftEdit.Refuse("Tarimas por nivel inválido.")
                : WriteCells(cells, null, cell => cell.PalletCount = count);

        /// <summary>
        /// ID2: whether the drawing shows the pallets of those cells while the rack shows them (<see cref="DrawPallets"/>); a front left free is a
        /// bridge. Only the visual reference: nothing else of the rack changes, so it is written in a cell of a template too, and its link holds.
        /// </summary>
        public SelectiveDraftEdit SetPalletsDrawn(IEnumerable<SelectiveMatrixPosition> cells, bool drawn)
            => WriteCells(cells, null, cell => cell.HidePallets = !drawn, ofTemplate: false);

        /// <summary>
        /// The larguero of those cells. As the list of the classic cell editor does, a peralte the new larguero does not allow becomes its
        /// first allowed one.
        /// </summary>
        public SelectiveDraftEdit SetBeam(IEnumerable<SelectiveMatrixPosition> cells, string beamId) => WriteBeam(cells, beamId, givesTheFront: false);

        // I-78: «givesTheFront» is the list of the cells, where a cell with «Ninguno» in front gets it (SetFrontBeam). The list of the whole rack
        // changes the larguero and leaves each level on the sides it has.
        private SelectiveDraftEdit WriteBeam(IEnumerable<SelectiveMatrixPosition> cells, string beamId, bool givesTheFront)
        {
            var beam = Catalog.BeamProfiles?.FirstOrDefault(b => !string.IsNullOrWhiteSpace(b?.Id)
                && string.Equals(b.Id.Trim(), beamId?.Trim(), StringComparison.OrdinalIgnoreCase));
            if (beam == null) return SelectiveDraftEdit.Refuse(string.IsNullOrWhiteSpace(beamId) ? "Selecciona un larguero." : "El larguero «" + beamId.Trim() + "» no está en el catálogo.");

            // I-74 Lote 07 (ADR-0059): the list does not write a cell whose larguero a variable governs.
            var chosen = (cells ?? Enumerable.Empty<SelectiveMatrixPosition>()).ToList();
            var governed = GovernedBeams(chosen);
            if (governed > 0) return SelectiveDraftEdit.Refuse(BeamLinkedText(governed));

            var id = beam.Id.Trim();
            var allowed = BeamPeraltes(id);
            var linkedBacks = LinkedBackCells(chosen); // I-74 Lote 12: their back larguero is what its variable says, not cleared
            var linkedPeraltes = LinkedCells(chosen, SelectiveElementMeasures.BeamPeralte); // I-74 Lote 13: their peralte is what its variable says
            return WriteCells(
                chosen,
                cell =>
                {
                    // I-74 Lote 13: a peralte its variable governs stays, and the larguero must admit it.
                    if (linkedPeraltes.Contains(cell) && !allowed.Any(p => Shown(p) == Shown(cell.BeamPeralte)))
                        return LinkedPeralteText(id, cell.BeamPeralte);

                    // I-75: the back larguero shares the peralte, so the one the front larguero leaves must suit it too.
                    var peralte = !linkedPeraltes.Contains(cell) && allowed.Count > 0 && !allowed.Any(p => Shown(p) == Shown(cell.BeamPeralte)) ? allowed[0] : cell.BeamPeralte;
                    var back = givesTheFront && cell.BeamSides == SelectiveBeamSides.Back ? SelectiveBackBeam.OrFront(cell.BackBeamId, cell.BeamId) : cell.BackBeamId;
                    return string.Equals(back?.Trim(), id, StringComparison.OrdinalIgnoreCase) ? null : BackBeamRefusal(back, id, peralte);
                },
                cell =>
                {
                    if (givesTheFront && cell.BeamSides == SelectiveBeamSides.Back)
                    {
                        cell.BackBeamId = SelectiveBackBeam.OrFront(cell.BackBeamId, cell.BeamId); // the back one stays the one its list showed
                        cell.BeamSides = SelectiveBeamSides.Both;
                    }

                    PutBeam(cell, id, linkedBacks.Contains(cell), linkedPeraltes.Contains(cell));
                });
        }

        /// <summary>Why the list «Larguero» did not change: a variable governs the peralte of a cell, and <paramref name="beamId"/> does not admit it.</summary>
        public static string LinkedPeralteText(string beamId, double peralte)
            => "Una variable gobierna el peralte del larguero de esa celda, y el larguero «" + beamId + "» no admite un peralte de " + Shown(peralte)
               + " in en el catálogo. No se aplicó nada.";

        // I-74 Lote 13: the cells of those positions, in the fondos of the scope, whose «measure» a variable governs.
        private HashSet<SelectiveEditorCell> LinkedCells(IReadOnlyList<SelectiveMatrixPosition> positions, PropertyId measure)
        {
            AimAtScope();
            var plan = SelectiveTargetResolver.Resolve(SelectiveTopology.From(_state), _state.TargetFondos, SelectiveApplyScope.Selected,
                new SelectiveCellAddress(0, 0, 0), positions);
            return new HashSet<SelectiveEditorCell>(plan.Targets
                .Where(at => IsLinked(SelectivePlace.Cell(at.FondoIndex, at.FrontIndex, at.LevelIndex).Of(measure)))
                .Select(_state.CellAt).Where(cell => cell != null), ReferenceEqualityComparer.Instance);
        }

        /// <summary>How many cells of those positions, in the fondos of the scope, have the peralte of their larguero governed by a variable (I-74 Lote 13).</summary>
        public int GovernedPeraltes(IEnumerable<SelectiveMatrixPosition> cells)
        {
            var positions = (cells ?? Enumerable.Empty<SelectiveMatrixPosition>()).ToList();
            if (positions.Count == 0 || !LinkedContext.Properties.TryGetRow(SelectiveElementMeasures.BeamPeralte, out _)) return 0;
            return LinkedCells(positions, SelectiveElementMeasures.BeamPeralte).Count;
        }

        /// <summary>Why the list «Peralte del larguero» did not change: a variable governs the peralte of <paramref name="count"/> cells.</summary>
        public static string PeralteLinkedText(int count)
            => "Una variable gobierna el peralte del larguero de " + (count == 1 ? "esa celda" : "esas celdas")
               + ": cámbialo en su campo, o desvincúlalo antes. No se aplicó nada.";

        // I-74 Lote 12: the cells of those positions, in the fondos of the scope, whose back larguero a variable governs.
        private HashSet<SelectiveEditorCell> LinkedBackCells(IReadOnlyList<SelectiveMatrixPosition> positions)
        {
            AimAtScope();
            var plan = SelectiveTargetResolver.Resolve(SelectiveTopology.From(_state), _state.TargetFondos, SelectiveApplyScope.Selected,
                new SelectiveCellAddress(0, 0, 0), positions);
            return new HashSet<SelectiveEditorCell>(plan.Targets
                .Where(at => IsLinked(SelectivePlace.Cell(at.FondoIndex, at.FrontIndex, at.LevelIndex).Of(SelectiveChoiceProperties.BackBeam)))
                .Select(_state.CellAt).Where(cell => cell != null), ReferenceEqualityComparer.Instance);
        }

        /// <summary>How many cells of those positions, in the fondos of the scope, have their larguero governed by a variable (I-74 Lote 07).</summary>
        public int GovernedBeams(IEnumerable<SelectiveMatrixPosition> cells)
        {
            var positions = (cells ?? Enumerable.Empty<SelectiveMatrixPosition>()).ToList();
            if (positions.Count == 0 || !LinkedContext.Properties.TryGetRow(SelectiveChoiceProperties.Beam, out _)) return 0;
            AimAtScope();
            var plan = SelectiveTargetResolver.Resolve(SelectiveTopology.From(_state), _state.TargetFondos, SelectiveApplyScope.Selected,
                new SelectiveCellAddress(0, 0, 0), positions);
            return plan.Targets.Count(at => IsLinked(SelectivePlace.Cell(at.FondoIndex, at.FrontIndex, at.LevelIndex).Of(SelectiveChoiceProperties.Beam)));
        }

        /// <summary>How many cells of those positions, in the fondos of the scope, have their back larguero governed by a variable (I-74 Lote 12).</summary>
        public int GovernedBackBeams(IEnumerable<SelectiveMatrixPosition> cells)
        {
            var positions = (cells ?? Enumerable.Empty<SelectiveMatrixPosition>()).ToList();
            if (positions.Count == 0 || !LinkedContext.Properties.TryGetRow(SelectiveChoiceProperties.BackBeam, out _)) return 0;
            AimAtScope();
            var plan = SelectiveTargetResolver.Resolve(SelectiveTopology.From(_state), _state.TargetFondos, SelectiveApplyScope.Selected,
                new SelectiveCellAddress(0, 0, 0), positions);
            return plan.Targets.Count(at => IsLinked(SelectivePlace.Cell(at.FondoIndex, at.FrontIndex, at.LevelIndex).Of(SelectiveChoiceProperties.BackBeam)));
        }

        /// <summary>Why the list «Larguero trasero» did not change: a variable governs the back larguero of <paramref name="count"/> cells.</summary>
        public static string BackBeamLinkedText(int count)
            => "Una variable de la lista «Larguero» gobierna el larguero trasero de " + (count == 1 ? "esa celda" : "esas celdas")
               + ": cámbialo en su campo, o desvincúlalo antes. No se aplicó nada.";

        /// <summary>Why the list «Larguero» did not change: a variable governs the larguero of <paramref name="count"/> cells.</summary>
        public static string BeamLinkedText(int count)
            => "Una variable de la lista «Larguero» gobierna el larguero de " + (count == 1 ? "esa celda" : "esas celdas")
               + ": cámbialo en su campo, o desvincúlalo antes. No se aplicó nada.";

        /// <summary>
        /// I-75: the BACK larguero of those cells (the one on the back posts); blank = the same as the front one. It shares the
        /// level's troquel, length and peralte, so the catalog must allow the peralte of every cell for it. Choosing the front
        /// larguero itself stores nothing: the cell keeps saying «igual que el delantero». I-78: a cell that had «Ninguno» behind gets it back;
        /// one with «Ninguno» in front has no front larguero to follow, so the one chosen is the larguero of the level.
        /// </summary>
        public SelectiveDraftEdit SetBackBeam(IEnumerable<SelectiveMatrixPosition> cells, string beamId)
        {
            // I-74 Lote 12: the list does not write a cell whose back larguero a variable governs, as the front one (Lote 07).
            var chosen = (cells ?? Enumerable.Empty<SelectiveMatrixPosition>()).ToList();
            var governed = GovernedBackBeams(chosen);
            if (governed > 0) return SelectiveDraftEdit.Refuse(BackBeamLinkedText(governed));
            var governedSides = GovernedSides(chosen, cell => cell.BeamSides == SelectiveBeamSides.Front); // I-78
            if (governedSides > 0) return SelectiveDraftEdit.Refuse(BeamSidesLinkedText(governedSides));
            cells = chosen;
            if (string.IsNullOrWhiteSpace(beamId))
            {
                return WriteCells(cells, null, cell =>
                {
                    cell.BackBeamId = null;
                    if (cell.BeamSides == SelectiveBeamSides.Front) cell.BeamSides = SelectiveBeamSides.Both;
                });
            }

            var beam = Catalog.BeamProfiles?.FirstOrDefault(b => !string.IsNullOrWhiteSpace(b?.Id)
                && string.Equals(b.Id.Trim(), beamId.Trim(), StringComparison.OrdinalIgnoreCase));
            if (beam == null) return SelectiveDraftEdit.Refuse("El larguero «" + beamId.Trim() + "» no está en el catálogo.");

            var id = beam.Id.Trim();
            var allowed = BeamPeraltes(id);
            var linkedBeams = LinkedCells(chosen, SelectiveChoiceProperties.Beam);
            var linkedPeraltes = LinkedCells(chosen, SelectiveElementMeasures.BeamPeralte);
            bool IsAlone(SelectiveEditorCell cell) => cell.BeamSides == SelectiveBeamSides.Back && !linkedBeams.Contains(cell); // I-78
            return WriteCells(
                cells,
                cell => !IsAlone(cell) ? BackBeamRefusal(id, cell.BeamId, cell.BeamPeralte)
                    : linkedPeraltes.Contains(cell) && !allowed.Any(p => Shown(p) == Shown(cell.BeamPeralte)) ? LinkedPeralteText(id, cell.BeamPeralte)
                    : null,
                cell =>
                {
                    if (IsAlone(cell))
                    {
                        cell.BackBeamId = null;
                        PutBeam(cell, id, peralteLinked: linkedPeraltes.Contains(cell));
                        return;
                    }

                    cell.BackBeamId = string.Equals(cell.BeamId?.Trim(), id, StringComparison.OrdinalIgnoreCase) ? null : id;
                    if (cell.BeamSides == SelectiveBeamSides.Front) cell.BeamSides = SelectiveBeamSides.Both;
                });
        }

        /// <summary>
        /// I-78: the sides of those cells that carry a larguero: both (what every cell had), only the front or only the back. A level with one
        /// side holds no pallet, parrilla or tope; its height and its largueros stay as they are, so choosing both again gives back what it had.
        /// The window offers it only with a variable of «Lados del larguero»; by hand it is «Ninguno» in the list of each side (NoBeam.cs).
        /// </summary>
        public SelectiveDraftEdit SetBeamSides(IEnumerable<SelectiveMatrixPosition> cells, SelectiveBeamSides sides)
        {
            if (!Enum.IsDefined(typeof(SelectiveBeamSides), sides)) return SelectiveDraftEdit.Refuse("Selecciona de qué lados va el larguero.");
            // As the larguero (ADR-0059): the list does not write a cell whose sides a variable governs.
            var chosen = (cells ?? Enumerable.Empty<SelectiveMatrixPosition>()).ToList();
            var governed = GovernedBeamSides(chosen);
            if (governed > 0) return SelectiveDraftEdit.Refuse(BeamSidesLinkedText(governed));
            // N1 of a front with no «Larguero a piso» has no larguero: its pallet is on the floor, so it keeps both sides (it shows none and could
            // not be set back on its own). Only cells that carry a larguero are written.
            return WriteCells(chosen, null, cell => cell.BeamSides = sides, HasLarguero);
        }

        /// <summary>I-78: why the sides of a larguero were not written: every cell chosen is N1 on the floor, with no larguero.</summary>
        public const string NoLargueroText = "Esa celda no lleva larguero: su tarima va en el piso. No se aplicó nada.";

        /// <summary>
        /// I-78: that cell holds pallets: N1 on the floor always does, a cell with a larguero only with it on both sides
        /// (<see cref="SelectiveBeamSidesFacts.CarriesLoad"/>, the rule the drawing and the BOM use).
        /// </summary>
        public bool HoldsPallets(int fondo, int front, int level)
            => !HasLarguero(new SelectiveCellAddress(fondo, front, level)) || (Cell(fondo, front, level)?.BeamSides ?? SelectiveBeamSides.Both).CarriesLoad();

        // I-78: the cell at that address carries a larguero (every level but N1 of a front with no «Larguero a piso»).
        private bool HasLarguero(SelectiveCellAddress at) => at.LevelIndex > 0 || Front(at.FondoIndex, at.FrontIndex)?.FloorBeam == true;

        /// <summary>I-78: how many cells of those positions, in the fondos of the scope, have the sides of their larguero governed by a variable.</summary>
        public int GovernedBeamSides(IEnumerable<SelectiveMatrixPosition> cells)
        {
            var positions = (cells ?? Enumerable.Empty<SelectiveMatrixPosition>()).ToList();
            if (positions.Count == 0 || !LinkedContext.Properties.TryGetRow(SelectiveChoiceProperties.BeamSides, out _)) return 0;
            AimAtScope();
            var plan = SelectiveTargetResolver.Resolve(SelectiveTopology.From(_state), _state.TargetFondos, SelectiveApplyScope.Selected,
                new SelectiveCellAddress(0, 0, 0), positions);
            return plan.Targets.Count(at => IsLinked(SelectivePlace.Cell(at.FondoIndex, at.FrontIndex, at.LevelIndex).Of(SelectiveChoiceProperties.BeamSides)));
        }

        /// <summary>I-78: why the list «Lados del larguero» did not change: a variable governs the sides of <paramref name="count"/> cells.</summary>
        public static string BeamSidesLinkedText(int count)
            => "Una variable de la lista «Lados del larguero» gobierna " + (count == 1 ? "esa celda" : "esas celdas")
               + ": cámbiala en su campo, o desvincúlala antes. No se aplicó nada.";

        // Why a back larguero cannot go with that front larguero and peralte, or null if it can (or there is no back larguero of its own).
        // It shares the peralte; and the posts are spaced by the front larguero's ménsula, so a back one that starts its profile at
        // another X would not reach them.
        private string BackBeamRefusal(string backBeamId, string frontBeamId, double peralte)
            => SelectiveBackBeam.Refusal(Catalog, backBeamId, frontBeamId, peralte);

        /// <summary>The peralte of the larguero of those cells: only a value the catalog allows for the larguero of every cell.</summary>
        public SelectiveDraftEdit SetBeamPeralte(IEnumerable<SelectiveMatrixPosition> cells, double peralte)
        {
            if (!(peralte > 0.0) || double.IsInfinity(peralte)) return SelectiveDraftEdit.Refuse("Selecciona un peralte de larguero.");
            // I-74 Lote 13: the list does not write a cell whose peralte a variable governs, as the larguero (Lote 07).
            var chosen = (cells ?? Enumerable.Empty<SelectiveMatrixPosition>()).ToList();
            var governed = GovernedPeraltes(chosen);
            if (governed > 0) return SelectiveDraftEdit.Refuse(PeralteLinkedText(governed));
            return WriteCells(
                chosen,
                cell =>
                {
                    var allowed = BeamPeraltes(cell.BeamId);
                    if (allowed.Count == 0) return "El larguero «" + cell.BeamId + "» no tiene peraltes en el catálogo.";
                    return allowed.Any(p => Shown(p) == Shown(peralte))
                        ? BackBeamRefusal(cell.BackBeamId, cell.BeamId, peralte)
                        : "El larguero «" + cell.BeamId + "» no admite un peralte de " + Shown(peralte) + " in en el catálogo.";
                },
                cell => cell.BeamPeralte = peralte);
        }

        /// <summary>The manual length of the larguero; null = automatic.</summary>
        public SelectiveDraftEdit SetBeamLengthOverride(IEnumerable<SelectiveMatrixPosition> cells, double? length)
            => length.HasValue && (!(length.Value > 0.0) || double.IsInfinity(length.Value))
                ? SelectiveDraftEdit.Refuse("Longitud de larguero inválida (deja vacío para auto).")
                : WriteCells(cells, null, cell => cell.BeamLength = length);

        /// <summary>The manual clear under the larguero; null = automatic (the resolver fits it to the troquel).</summary>
        public SelectiveDraftEdit SetClearOverride(IEnumerable<SelectiveMatrixPosition> cells, double? clear)
            => clear.HasValue && (!(clear.Value > 0.0) || double.IsInfinity(clear.Value))
                ? SelectiveDraftEdit.Refuse("Claro inválido (deja vacío para auto).")
                : WriteCells(cells, null, cell => cell.Clear = clear);

        /// <summary>«Larguero a piso» of those fronts; their elevations stay as they are.</summary>
        public SelectiveDraftEdit SetFloorBeam(IEnumerable<int> fronts, bool floorBeam)
        {
            // I-74 Lote 06 (ADR-0058): the box does not write a front whose «Larguero a piso» a variable Sí/No governs.
            var chosen = (fronts ?? Enumerable.Empty<int>()).ToList();
            var governed = ScopeFondos.SelectMany(fondo => chosen.Select(front => SelectivePlace.Front(fondo, front).Of(SelectiveElementMeasures.FloorBeam)))
                .Count(IsLinked);
            if (governed > 0) return SelectiveDraftEdit.Refuse(FloorBeamLinkedText(governed));
            return WriteFronts(chosen, front => _state.ApplyFloorBeamToTargets(SelectiveFrontApplyScope.Front, front, floorBeam), templateOwns: true);
        }

        /// <summary>Why the box «Larguero a piso» did not change: a variable Sí/No governs it in <paramref name="count"/> fronts.</summary>
        public static string FloorBeamLinkedText(int count)
            => "Una variable Sí/No gobierna el larguero a piso de " + (count == 1 ? "ese frente" : "esos frentes")
               + ": cámbialo en su campo, o desvincúlalo antes. No se aplicó nada.";

        /// <summary>A yes/no of the catalogue (I-74 Lote 06, ADR-0058): its field is a box, and only a variable Sí/No links it.</summary>
        public bool IsYesNo(PropertyId property)
            => LinkedContext.Properties.TryGetRow(property, out var row) && row.Domain == LinkedPropertyDomain.YesNo;

        /// <summary>A choice of a list of the catalogue (I-74 Lote 07, ADR-0059): its field is a list, and only a variable of that list links it.</summary>
        public bool IsChoice(PropertyId property)
            => LinkedContext.Properties.TryGetRow(property, out var row) && row.Domain == LinkedPropertyDomain.Choice;

        /// <summary>The type of variable that governs <paramref name="property"/>; null for a property that is not in the catalogue.</summary>
        public VariableType? VariableTypeOf(PropertyId property)
            => LinkedContext.Properties.TryGetRow(property, out var row) ? row.VariableType : (VariableType?)null;

        /// <summary>The elevation of the floor larguero of those fronts (a direct value of each front; 0 is a value).</summary>
        public SelectiveDraftEdit SetFloorBeamRise(IEnumerable<int> fronts, double rise)
            => !(rise >= 0.0) || double.IsInfinity(rise)
                ? SelectiveDraftEdit.Refuse("Elevación del larguero a piso inválida (número ≥ 0).")
                : WriteFronts(fronts, front => _state.ApplyFloorBeamRiseToTargets(SelectiveFrontApplyScope.Front, front, rise), templateOwns: true);

        /// <summary>The manual height of those fronts (decision 9: <c>HeightOverride</c>); null = calculated.</summary>
        public SelectiveDraftEdit SetHeightOverride(IEnumerable<int> fronts, double? height)
            => height.HasValue && (!(height.Value > 0.0) || double.IsInfinity(height.Value))
                ? SelectiveDraftEdit.Refuse("Altura manual inválida (vacía = calculada).")
                : WriteFronts(fronts, front => _state.ApplyBayHeightToTargets(SelectiveFrontApplyScope.Front, front, height));

        /// <summary>The exact number of levels of those fronts: growing copies the top level, shrinking drops the tail.</summary>
        public SelectiveDraftEdit SetLevelCount(IEnumerable<int> fronts, int levels)
            => levels < 1
                ? SelectiveDraftEdit.Refuse("Número de niveles inválido (mínimo 1).")
                : WriteFronts(fronts, front => _state.ApplyLevelCountToTargets(SelectiveFrontApplyScope.Front, front, levels), templateOwns: true);

        /// <summary>
        /// The tramos of «medio frente» of one front, in every fondo of the scope (decision 7; the checks of the classic dialog): fewer than
        /// two tramos is a whole front; every tramo but the calculated one needs a length, and they cannot reach the whole front.
        /// <para>
        /// I-72 A-12 (the Owner: «Elegir el tramo calculado»): <paramref name="calculated"/> is the tramo whose length is the rest of the
        /// front. With no value it is read from the tramos as the resolver reads them (<see cref="SelectiveMedioFrente.CalculatedIndex"/>:
        /// the only one with no written length, or the last one). The calculated tramo is stored with no length, which is what says it.
        /// </para>
        /// </summary>
        public SelectiveDraftEdit SetSegments(int front, IEnumerable<SelectiveSegment> segments, int? calculated = null)
        {
            var working = (segments ?? Enumerable.Empty<SelectiveSegment>()).Where(s => s != null)
                .Select(s => new SelectiveSegment { Length = s.Length, Loaded = s.Loaded }).ToList();
            HoldLinkedLengths(front, working);
            if (working.Count < 2)
            {
                working.Clear();
            }
            else
            {
                var rest = calculated ?? SelectiveMedioFrente.CalculatedIndex(working);
                if (calculated.HasValue && (rest < 0 || rest >= working.Count)) return SelectiveDraftEdit.Refuse("Ese tramo no existe.");
                if (rest < 0) rest = working.Count - 1; // several with no length: the last one is the calculated one, and the others are asked for
                for (var i = 0; i < working.Count; i++)
                {
                    if (i == rest || working[i].Length > 0.0) continue;
                    return SelectiveDraftEdit.Refuse("El tramo " + (i + 1).ToString(CultureInfo.InvariantCulture) + " necesita una longitud mayor que 0 ("
                                                     + (rest == working.Count - 1 ? "el último se calcula solo" : "solo el tramo calculado va sin longitud") + ").");
                }

                // The calculated tramo carries no length: that is what says which one it is. The last one needs no mark (it is the
                // calculated one when every tramo has a length), so what it carried is kept as it came, as before A-12.
                if (rest != working.Count - 1) working[rest].Length = 0.0;
                var written = working.Where((s, i) => i != rest).Select(s => s.Length).ToList();

                var full = FrontWidth(front);
                var specified = written.Sum();
                if (full > 0.0 && specified >= full)
                {
                    return SelectiveDraftEdit.Refuse(string.Format(CultureInfo.InvariantCulture,
                        "Los tramos ({0:0.#} in) no pueden igualar ni superar el frente completo ({1:0.#} in).", specified, full));
                }

                // T4 ins (DG-10): the intermediate posts take their part of the front too; a split the resolver would draw as the whole front,
                // with no notice, is not applied (the classic dialog accepted it).
                var fit = SelectiveSegmentFit.Of(System, Catalog, ScopeFondos, front, written, working.Count) with { CalculatedIsLast = rest == working.Count - 1 };
                var refusal = SelectiveSegmentFit.RefusalOf(fit, FondoCount > 1);
                if (refusal != null) return SelectiveDraftEdit.Refuse(refusal);
            }

            if (LinkedSegmentRefusal(front, working) is { } governed) return SelectiveDraftEdit.Refuse(governed);
            AimAtScope();
            var result = _state.ApplySegmentsToTargets(front, working);
            Commit();
            return new SelectiveDraftEdit(result.Count, result.OmittedFondos.Count, null);
        }

        /// <summary>The whole width of a front in the last valid system (the first fondo of the scope that has it); 0 when none.</summary>
        public double FrontWidth(int front)
        {
            if (System == null) return 0.0;
            foreach (var fondo in ScopeFondos)
            {
                var bays = SelectiveDepthLayout.BaysOfFondo(System, fondo);
                if (bays != null && front >= 0 && front < bays.Count) return bays[front].BeamLength;
            }

            return 0.0;
        }

        /// <summary>
        /// The own peralte of a post (the rule of the classic box): null takes the peralte of the rack, and a value equal to it is stored as
        /// «takes the peralte of the rack», so it follows it if it changes.
        /// </summary>
        public SelectiveDraftEdit SetPostPeralte(int post, double? peralte)
        {
            if (post < 0 || post >= _state.PostPeraltes.Count) return SelectiveDraftEdit.Refuse("Ese poste no existe.");
            if (peralte.HasValue && (!(peralte.Value > 0.0) || double.IsInfinity(peralte.Value)))
                return SelectiveDraftEdit.Refuse("Peralte de poste inválido (deja vacío para usar el peralte del rack).");

            var value = peralte ?? 0.0;
            if (value > 0.0 && Math.Abs(value - PostPeralte) < 1e-6) value = 0.0;
            _state.PostPeraltes[post] = value;
            return new SelectiveDraftEdit(1, 0, null);
        }

        /// <summary>I-75: the text of a railing extension that is not a number ≥ 0.</summary>
        public const string InvalidPostExtensionText = "La extensión del poste debe ser un número mayor o igual que cero (vacío o 0 = sin extensión).";

        /// <summary>I-75: why a structural rack has no railing post.</summary>
        public const string StructuralPostExtensionText = "El poste de barandal solo se dibuja en una cabecera formada.";

        /// <summary>
        /// I-75: how much the front post (<paramref name="back"/> false: fondo 0's front) or the back post (the last fondo's back) of
        /// <paramref name="post"/> rises above its cabecera — the railing post of a mezzanine; null = none.
        /// </summary>
        public double? PostExtension(int post, bool back)
        {
            var list = back ? _state.PostBackExtensions : _state.PostFrontExtensions;
            return post >= 0 && post < list.Count && list[post] > 0.0 ? list[post] : (double?)null;
        }

        /// <summary>
        /// I-75: whether the post line <paramref name="post"/> has a front post where the railing rises (in fondo 1) or, with
        /// <paramref name="back"/>, a back post (in the last fondo): a shorter fondo does not reach every post of the master grid.
        /// </summary>
        public bool PostExtensionReaches(int post, bool back)
            => post >= 0 && post <= FrontCount(back ? FondoCount - 1 : 0);

        /// <summary>I-75: why the railing of a post line cannot rise there.</summary>
        public string PostExtensionUnreachedText(int post, bool back)
            => back
                ? "El último fondo no llega a P" + (post + 1).ToString(CultureInfo.InvariantCulture) + ": ahí no hay poste de atrás que suba."
                : "El fondo 1 no llega a P" + (post + 1).ToString(CultureInfo.InvariantCulture) + ": ahí no hay poste de adelante que suba.";

        /// <summary>
        /// I-75: the railing extension of the front or back post of <paramref name="posts"/>; null or 0 = none. The cabecera keeps its
        /// height and recipe: only that post rises, in the lateral, the frontal and the BOM. Formed cabeceras only. The caller recomposes.
        /// </summary>
        public SelectiveDraftEdit SetPostExtension(IEnumerable<int> posts, bool back, double? extension)
        {
            if (extension.HasValue && (extension.Value < 0.0 || double.IsNaN(extension.Value) || double.IsInfinity(extension.Value)))
                return SelectiveDraftEdit.Refuse(InvalidPostExtensionText);
            var value = extension ?? 0.0;
            if (value > 0.0 && !RackFrames.HeaderConstructionRules.For(HeaderConstruction).HasRailingPosts) return SelectiveDraftEdit.Refuse(StructuralPostExtensionText);

            var list = back ? _state.PostBackExtensions : _state.PostFrontExtensions;
            var targets = (posts ?? Enumerable.Empty<int>()).Distinct().ToList();
            if (targets.Count == 0) return SelectiveDraftEdit.Refuse("Elige un poste.");
            if (targets.Any(post => post < 0 || post >= _state.PostPeraltes.Count)) return SelectiveDraftEdit.Refuse("Ese poste no existe.");
            var missing = targets.FirstOrDefault(post => !PostExtensionReaches(post, back), -1);
            if (value > 0.0 && missing >= 0) return SelectiveDraftEdit.Refuse(PostExtensionUnreachedText(missing, back));

            while (list.Count < _state.PostPeraltes.Count) list.Add(0.0);
            foreach (var post in targets) list[post] = value;
            return new SelectiveDraftEdit(targets.Count, 0, null);
        }

        /// <summary>What the refusal of <see cref="ChangeHeaderType"/> adds to the reason of the formed-only rule.</summary>
        public const string UnlinkPeralteFirstText = "Desvincula primero el peralte del poste.";

        /// <summary>What a structural type asks while the post is linked (I-74 Lote 07, ADR-0059).</summary>
        public const string UnlinkPostFirstText = "Desvincula primero el poste.";

        /// <summary>
        /// «Tipo de cabecera» of the rack (I-74, Proposal V5 §5.1, site 5; decision D-01 of the map): the type <paramref name="construction"/>
        /// with <paramref name="profile"/>, the post the rack derives for it, through the memory of the types of the editor
        /// (<see cref="RackHeaderTypeMemory.Choose"/>): <paramref name="change"/> is the post and the peralte the rack takes, and what the
        /// editor says. The caller recomposes.
        /// <para>
        /// The rule «bindable only on a formed rack» decides first (<see cref="SelectiveFormedOnlyBinding.Refusal(FrameConstruction, bool)"/>):
        /// a structural type with the peralte linked is refused with its reason and <see cref="UnlinkPeralteFirstText"/>, before the memory of
        /// the types is asked, so neither the draft nor that memory change and <paramref name="change"/> is null.
        /// </para>
        /// </summary>
        public SelectiveDraftEdit ChangeHeaderType(FrameConstruction construction, ProfileCatalogEntry profile, RackHeaderTypeMemory memory,
            out RackHeaderTypeChange change)
        {
            if (profile == null) throw new ArgumentNullException(nameof(profile));
            // I-74 Lote 18: a type that a variable governs is changed in its field.
            var refusal = IsLinked(SelectiveChoiceProperties.HeaderType) && construction != HeaderConstruction
                ? LinkedReadOnlyReason(SelectiveChoiceProperties.HeaderType)
                : HeaderTypeRefusal(construction);
            if (refusal != null)
            {
                change = null;
                return SelectiveDraftEdit.Refuse(refusal);
            }

            // I-74 Lote 07 (ADR-0059): a post that a variable governs is changed in its field.
            if (IsLinked(SelectiveChoiceProperties.Post) && !string.Equals(profile.Id?.Trim(), PostId?.Trim(), StringComparison.OrdinalIgnoreCase))
            {
                change = null;
                return SelectiveDraftEdit.Refuse(LinkedReadOnlyReason(SelectiveChoiceProperties.Post) + " " + UnlinkPostFirstText);
            }

            change = (memory ?? new RackHeaderTypeMemory()).Choose(Catalog, HeaderConstruction, PostId, PostPeralte, construction, profile);
            HeaderConstruction = construction;
            PostId = change.PostId;
            PostPeralte = change.Peralte;
            return new SelectiveDraftEdit(1, 0, null);
        }

        /// <summary>The peralte of the formed post of a new rack, and of one that a variable makes formed (I-74 Lote 18).</summary>
        private const double NewFormedPeralte = 3.0;

        /// <summary>
        /// Why the rack cannot take a cabecera of <paramref name="construction"/> with what its variables govern: the post or its peralte (a
        /// structural post gives it), a railing, which is unlinked first (Lote 11), or a tope that does not go on its posts. Null when it can.
        /// </summary>
        private string HeaderTypeRefusal(FrameConstruction construction)
        {
            if (SelectiveFormedOnlyBinding.Refusal(construction, IsLinked(Peralte), IsLinked(SelectiveChoiceProperties.Post)) is { } formed)
                return formed + " " + (IsLinked(Peralte) ? UnlinkPeralteFirstText : UnlinkPostFirstText);
            if (RailingRefusal(construction) is { } railing) return railing;
            return construction != HeaderConstruction && IsLinked(SelectiveChoiceProperties.TopeVariant)
                   && SelectiveChoiceOffers.Refusal(VariableType.ChoiceTopeVariant, Catalog, construction, EffectiveOf(SelectiveChoiceProperties.TopeVariant)) is { } tope
                ? "No se cambió el tipo de cabecera: " + tope + ". " + LinkedReadOnlyReason(SelectiveChoiceProperties.TopeVariant)
                : null;
        }

        /// <summary>
        /// The type of the cabeceras a variable gives (I-74 Lote 18, decision 7 of the Owner): the rack takes it with the post of a new rack of
        /// that type and its peralte; the type it already has changes nothing, so a post chosen by hand stays. Why it cannot, or null.
        /// </summary>
        internal string PutHeaderType(double value)
        {
            if (HeaderTypes.Of(value) is not { } construction) return "No es una opción de la lista «" + VariableTypes.ListName(VariableType.ChoiceHeaderType) + "».";
            if (construction == HeaderConstruction) return null;
            if (RackHeaderPosts.Default(Catalog, construction) is not { } post)
                return "El catálogo no tiene postes para una cabecera «" + HeaderTypes.Label(construction) + "».";
            HeaderConstruction = construction;
            PostId = post.Id.Trim();
            PostPeralte = construction == FrameConstruction.StructuralBolted ? post.Width : NewFormedPeralte;
            return null;
        }

        // ------------------------------------------------------------------ safety (kept; edited in entrega 2)

        /// <summary>Copies of the safety of the draft.</summary>
        public IReadOnlyList<SelectiveSafetySelection> CopySafety() => _safety.Select(s => s.DeepCopy()).ToList();

        /// <summary>
        /// The safety of the draft becomes copies of these selections (only those that draw or count, as in the classic editor). It is the one
        /// place where the link of a family leaves with its element (I-74 Lote 03, Proposal V3 §6.1): put back, the element has no link.
        /// </summary>
        public void ReplaceSafety(IEnumerable<SelectiveSafetySelection> selections)
        {
            TakeSafety((selections ?? Enumerable.Empty<SelectiveSafetySelection>()).Where(Stays).Select(s => s.DeepCopy()));
            PutAgainst();
            SyncLinks(_familyRows.Select(row => row.PropertyId));
            SyncLinksOfElements(); // I-74 Lote 09 (ADR-0062 §5): the boxes of a family leave with it too
        }

        private void TakeSafety(IEnumerable<SelectiveSafetySelection> own)
        {
            var taken = own.ToList();
            _safety.Clear();
            _safety.AddRange(taken);
        }

        // I-74 Lote 18: a variable takes no safety out of the rack. A family with a side that a variable governs stays also when they all say
        // «Ninguno»: it draws nothing, and its links keep the piece they follow. With none linked, it leaves as by hand.
        private bool Stays(SelectiveSafetySelection selection)
            => Draws(selection) || (selection != null && !string.IsNullOrWhiteSpace(selection.ElementId) && (KeepsIdleSafety || IsGoverned(selection)));

        private bool IsGoverned(SelectiveSafetySelection selection)
        {
            var type = Catalog.SafetyElements?.FirstOrDefault(e => string.Equals(e?.Id?.Trim(), selection.ElementId.Trim(), StringComparison.OrdinalIgnoreCase))?.Type;
            return type != null && _linkedStates.Keys.Where(SelectiveSafetyProperties.IsOfSide).Where(IsLinked).Any(property => LinkedContext.Properties.TryGetDescriptor(property, out var row)
                && SelectiveSafetyDefaults.IsType(row.Target is SelectiveLinkedTarget.Family family ? family.Type : (row.Target as SelectiveLinkedTarget.FamilyPlace)?.Type, type));
        }

        /// <summary>The draft keeps the safety that draws nothing: the one that only changes the structure of a design (I-74 Lote 18).</summary>
        internal bool KeepsIdleSafety { get; set; }

        // What no longer stays leaves with its links, once the links of a write are in their place.
        private void DropIdleSafety()
        {
            if (!_safety.All(Stays)) ReplaceSafety(CopySafety());
        }

        /// <summary>Why the safety of «Editar seguridad…» cannot be applied: it changes or removes what a link governs. Null when it can.</summary>
        public string SafetyEditRefusal(IEnumerable<SelectiveSafetySelection> result)
        {
            var kept = (result ?? Enumerable.Empty<SelectiveSafetySelection>()).Where(Stays).ToList();
            var after = Holding(kept);
            var families = _familyRows
                .Where(row => IsLinked(row.PropertyId) && SelectiveLinkedValues.Value(row, after, LinkedContext) != EffectiveOf(row.PropertyId))
                .Select(row => row.Text?.WithArticle ?? TitleOf(row))
                .ToList();
            // I-74 Lote 09 (ADR-0062 §4): a linked box of the grid of the safety, the tope or the parrilla of one larguero; it is unlinked in
            // «Matriz», next to its box. What is of a post (Lote 18) is in «Extremos y seguridad», as the fields of the family.
            var touched = LinkedElements().Where(row => row.Target is SelectiveLinkedTarget.FamilyPlace && SafetyWith(row, kept) != EffectiveOf(row.PropertyId)).ToList();
            families.AddRange(touched.Where(row => row.ElementKind != SelectivePlaceKind.SafetyCell).Select(row => row.Text?.WithArticle ?? TitleOf(row)));
            var boxes = touched.Where(row => row.ElementKind == SelectivePlaceKind.SafetyCell).Select(row => row.Text?.WithArticle ?? TitleOf(row)).ToList();
            if (families.Count + boxes.Count == 0) return null;
            var where = boxes.Count == 0 ? "Eso se hace en «Extremos y seguridad»."
                : "Desvincula " + (boxes.Count == 1 ? "la casilla" : "las casillas") + " en «Matriz» › «Seguridad de la celda»"
                  + (families.Count == 0 ? "." : "; lo demás se hace en «Extremos y seguridad».");
            return "No se aplicó nada de «Editar seguridad…»: cambia o quita algo vinculado ("
                   + RackDoorRules.Enumerate(families.Concat(boxes).ToList()) + "). " + where;
        }

        /// <summary>
        /// Why these selections cannot replace the safety of the draft from «Matriz» or a card of a family (I-74 Lote 09, ADR-0062 §4): they
        /// change what a variable governs, the tope or the parrilla of a box, or a side, a place or a level of «Extremos y seguridad» (Lote 18).
        /// Null when they can. «Editar seguridad…» says it with its own words.
        /// </summary>
        public string SafetyCellsRefusal(IEnumerable<SelectiveSafetySelection> result)
        {
            var kept = (result ?? Enumerable.Empty<SelectiveSafetySelection>()).ToList();
            var touched = LinkedElements().Where(row => row.Target is SelectiveLinkedTarget.FamilyPlace && SafetyWith(row, kept) != EffectiveOf(row.PropertyId))
                .OrderBy(row => row.Place.Value, SelectivePlace.ByPosition).ToList();
            if (touched.FirstOrDefault(row => row.ElementKind != SelectivePlaceKind.SafetyCell) is { } ofPost) return "No se cambió nada. " + LinkedElementReason(ofPost);
            if (touched.Count == 0) return null;
            var names = touched.Select(row => row.Text?.WithArticle ?? TitleOf(row)).ToList();
            return "No se cambió nada: una variable de proyecto gobierna " + RackDoorRules.Enumerate(names.Take(6).Concat(names.Count > 6
                       ? new[] { (names.Count - 6).ToString(CultureInfo.InvariantCulture) + " más" } : Array.Empty<string>()))
                   + ". Escribe Sí o No en su campo «Variable Sí/No» o desvincula " + (touched.Count == 1 ? "la casilla." : "las casillas.");
        }

        // A design with only those selections, the same objects: what is written in it is written in them. It has the fondos of the draft: the
        // place of the tope is read and written with them (I-74 Lote 18).
        private SelectivePalletDesign Holding(IEnumerable<SelectiveSafetySelection> safety)
        {
            var design = new SelectivePalletDesign { DepthCount = FondoCount };
            foreach (var selection in safety) design.SafetySelections.Add(selection);
            return design;
        }

        // ------------------------------------------------------------------ what the last recomposition produced

        /// <summary>The last valid design (a copy the state does not hold); null before the first valid recomposition.</summary>
        public SelectivePalletDesign Design { get; private set; }

        /// <summary>
        /// The system resolved from a copy of <see cref="Design"/> of its own: it shares no object with the design (nor with the state), so
        /// no reader of it can change the design that is written, whatever it imposes on what it reads (I-1 of the review of the entrega 2).
        /// Null before the first valid recomposition.
        /// </summary>
        public SelectiveRackSystem System { get; private set; }

        /// <summary>Why the last recomposition did not run; null when it ran.</summary>
        public string LastError { get; private set; }

        public string OutputBlockReason { get; private set; }

        /// <summary>What the last load had to change to open the design (a post the catalog does not have, an empty front); null when nothing.</summary>
        public string LoadNotice { get; private set; }

        // ------------------------------------------------------------------ operations

        /// <summary>A new rack with the defaults of the classic editor, already recomposed.</summary>
        public static SelectiveDraftEditor CreateNew(RackCatalog catalog)
        {
            var editor = new SelectiveDraftEditor(catalog);
            editor.Recompose();
            return editor;
        }

        /// <summary>
        /// Loads the EFFECTIVE design that opens a rack of the drawing (what <see cref="SelectiveEditorOpen"/> gives RACKEDITAR), with the
        /// committed state of every linked property and the name, as the classic editor loads it (<c>LoadExisting</c>), and recomposes,
        /// as the classic load ends with a recomputation: a rack opened and written without a change is written as the classic editor would
        /// write it. The design is copied first, so nothing the draft does reaches the caller's design. Variable names are for display only.
        /// </summary>
        public bool LoadFrom(
            SelectivePalletDesign effective,
            IReadOnlyDictionary<PropertyId, LinkedPropertyEditState> linkedPropertyStates,
            string name,
            IReadOnlyDictionary<PropertyId, string> linkedVariableNames = null)
        {
            if (effective == null) throw new ArgumentNullException(nameof(effective));

            Name = name;
            Design = null;
            System = null;
            _ownSetAside.Clear(); // I-76
            LoadState(effective);

            // A domain design IS the unbound case; the states read from the authored document come on top (I-48 G4C): their literal is
            // the frozen one, so writing without a change keeps it.
            _linkedStates.Clear();
            _linkedEffective.Clear();
            _linkedNames.Clear();
            DeclareLiterals();
            foreach (var pair in linkedPropertyStates ?? new Dictionary<PropertyId, LinkedPropertyEditState>())
            {
                if (pair.Value != null) _linkedStates[pair.Key] = pair.Value;
            }

            // I-74 Lote 18: no rack was recomposed yet, and a linked level of the desviador is read in the column of its post. A level the rack
            // does not have keeps no link: it draws nothing, and nothing would show it.
            _columnsOf = null;
            TakeSafety(_safety.Where(Stays).ToList());
            _columns = LinkedElements().Any(row => row.ElementKind == SelectivePlaceKind.PostLevel) ? SelectiveDesviadorColumns.Of(effective, Catalog) : null;
            DropGoneLevels();

            // I-74: the effective a source of each property gives (the design opened is the effective).
            foreach (var row in _rackRows.Concat(_familyRows).Concat(LinkedElements()))
            {
                if (EffectiveOf(row.PropertyId) is { } governs) _linkedEffective[row.PropertyId] = governs;
            }

            foreach (var pair in linkedVariableNames ?? new Dictionary<PropertyId, string>())
            {
                _linkedNames[pair.Key] = pair.Value;
            }

            // T6 bom (P-2 of the Owner): a «medio frente» that does not fit is said when the rack opens (the editor shows the load notice).
            var recomposed = Recompose();
            var splits = recomposed ? SelectiveSegmentFit.OpeningNotice(System, Catalog, severalCalculated: true) : null; // decisions §35
            if (splits != null) LoadNotice = string.IsNullOrWhiteSpace(LoadNotice) ? splits : LoadNotice + " " + splits;
            return recomposed;
        }

        /// <summary>
        /// Recomposes the rack from the current state with the rules of the classic editor (its checks and messages, the assembly of
        /// <see cref="SelectiveEditorState.BuildDesign"/> and the resolver). False with <see cref="LastError"/> when it cannot run; the last
        /// valid design and system stay.
        /// </summary>
        public bool Recompose()
        {
            LastError = null;

            // The classic list only holds posts of the catalog: a post outside it cannot be chosen there.
            var posts = PostChoices;
            if (HeaderConstruction == FrameConstruction.StructuralBolted)
            {
                var structural = RackHeaderPosts.Select(Catalog, HeaderConstruction, PostId, PostPeralte);
                PostId = structural?.Id;
                PostPeralte = structural?.Width ?? PostPeralte;
            }
            if (string.IsNullOrWhiteSpace(PostId)
                || (posts.Count > 0 && !posts.Any(p => string.Equals(p.Id.Trim(), PostId.Trim(), StringComparison.OrdinalIgnoreCase))))
            {
                LastError = "Selecciona un poste.";
                return false;
            }

            if (!(PostPeralte > 0.0) || double.IsInfinity(PostPeralte))
            {
                LastError = "Peralte de poste inválido.";
                return false;
            }

            if (PeralteLineConflict() is string conflict) // I-74 Lote 25 (ADR-0078)
            {
                LastError = conflict;
                return false;
            }

            // I-74 (Proposal V5 §4, I-17): while a source governs the peralte, the peralte of the rack is the effective it gives, exactly.
            // A write that went round the writers of the draft fails closed here, as a linked holgura does.
            if (IsLinked(Peralte) && _linkedEffective.TryGetValue(Peralte, out var governed) && PostPeralte != governed)
            {
                LastError = LinkedPeralteReason();
                return false;
            }

            LastError = _rackRows.Where(row => row.PropertyId != Peralte).Concat(_familyRows.Where(row => IsLinked(row.PropertyId)))
                .Concat(LinkedElements()).Select(ProblemOf).FirstOrDefault(problem => problem != null);
            if (LastError != null) return false;

            try
            {
                var proposedFor = ProposeBeams();
                var built = _state.BuildDesign(Inputs());
                if (built == null)
                {
                    LastError = "Define frentes y niveles.";
                    return false;
                }

                // I-76: the parrilla and the tope the frente and level templates give, in what the rack chose (two templates that
                // disagree on one larguero cannot both be used).
                if (!ImposeTemplateSafety(built)) return false;

                // I-72 A-8: asked here, before the copy through the document, so the editor says what to do (the read of that copy
                // refuses the same design, with the words of a stored design that is not read).
                SelectiveGeometryResolver.RequireOneHeaderType(built);
                foreach (var row in _rackRows) SelectiveLinkedValues.TryWrite(row, built, ValueOf(row.PropertyId), LinkedContext, out _);

                // The published design is a copy through its document, never the objects of the state (the custom cabeceras are shared
                // with the state, and a later depth change imposes itself on them). The system is resolved from ANOTHER copy: the resolver
                // hands the custom cabeceras of the design to the system as they are, and the readers of the drawing (the BOM, the cuts,
                // the planta) impose the depth of its fondo on them in place (ARQ-43-10), so a system sharing them with the design would
                // let any reader of System change the design that is written (I-1 of the review of the entrega 2).
                var design = Copy(built);
                var system = _resolver.Resolve(Copy(design), Catalog);
                if (system.Height <= 0.0)
                {
                    LastError = "No se pudo derivar la geometría (revisa tarima/niveles).";
                    return false;
                }

                system.Name = Name?.Trim();
                MoveDesviador(design, system); // I-74 Lote 18
                Design = design;
                System = system;
                DropGoneLevels();
                _validLinked.AddOrUpdate(design, new LinkedSnapshot(_linkedStates, _linkedEffective, _linkedNames));
                _proposedFor = proposedFor;
                OutputBlockReason = BlockReasonOf(system, Catalog);
                return true;
            }
            catch (Exception ex)
            {
                LastError = "No se pudo generar el sistema: " + ex.Message;
                return false;
            }
        }

        /// <summary>
        /// Why a rack that resolves cannot be written: a separator or a larguero that does not go on its posts, or a structural cabecera whose
        /// celosía does not fit on them; null when it can.
        /// </summary>
        internal static string BlockReasonOf(SelectiveRackSystem system, RackCatalog catalog)
            => SelectiveCabeceraAuthority.SeparatorBlockReason(system, catalog) ?? SelectiveStructuralBeams.BlockReason(system, catalog)
               ?? SelectiveBomBuilder.CabeceraBlockReason(system, catalog);

        /// <summary>
        /// Puts every input back as it was at the last valid recomposition (the rollback of a change that could not be recomposed), and
        /// clears the error of the refused change (I-09 of Dinámico). The linked states of that recomposition come back too (I-74, Proposal
        /// V5 §6.2), so a source and the peralte it gives never part. The scope stays. False when there was never a valid recomposition.
        /// </summary>
        public bool RestoreLastValid()
        {
            if (Design == null) return false;
            var notice = LoadNotice;
            var loadedViews = _loadedDimensionViews; // T6 bom: the policy of dimensions that was read stays the one of the opening
            LoadState(Design);
            if (_validLinked.TryGetValue(Design, out var linked)) linked.RestoreInto(_linkedStates, _linkedEffective, _linkedNames);
            LoadNotice = notice; // what the opening had to change still holds
            _loadedDimensionViews = loadedViews;
            LastError = null;
            return true;
        }

        /// <summary>
        /// The observation of the opening of this rack (I-74, Proposal V5 §6.1, «Transporte»: <c>SelectiveDesignRead.Opening</c> → this
        /// draft → <see cref="SelectiveDraftSnapshot.Opening"/> → <c>SelectiveDoorWrite.Opening</c>): the window hands it when it opens
        /// the rack and replaces it when a write is confirmed (§6.3). Null: the draft has none (a new rack, a copy of «Duplicar»). It is of
        /// the opening, not of a load: <see cref="LoadFrom"/> («Descartar», a design taken as an edit) and the edits of the draft keep it.
        /// </summary>
        public void SetOpening(SelectiveOpeningObservation opening) => _opening = opening;

        /// <summary>
        /// The calculated items of the BOM of the rack, as the tab «Partidas del BOM» leaves them (I-77, ADR-0063). Nothing of the drawing reads
        /// them, so they are no part of the design: they go beside it, in the document of the rack.
        /// </summary>
        public IReadOnlyList<BomItemDocument> BomItems { get; private set; }

        public void SetBomItems(IReadOnlyList<BomItemDocument> items) => BomItems = BomItemDocument.Copy(items);

        /// <summary>The document a new rack is written over (I-74 Lote 03): handed before <see cref="LoadFrom"/>.</summary>
        public void SetCarrier(SelectivePalletDesignDocument authored) => _carrier = authored;

        /// <summary>
        /// Copies for «Actualizar»: the design through its JSON, the system resolved again from ANOTHER copy of that JSON, the trimmed name
        /// and the final states of the linked properties for that design. Nothing the editor does afterwards reaches them, and the design
        /// and the system share no object: RACKSELECTIVOINSERTAR and RACKSELECTIVONUEVO read the cuts of the system before they reconcile
        /// the design, and the cuts impose the depth of its fondo on the custom cabeceras they read (M-1 of the review of the entrega 2), so
        /// what AutoCAD writes is <see cref="SelectiveDraftSnapshot.DesignJson"/>. It carries the observation of the opening as it was
        /// handed (<see cref="SetOpening"/>; I-74, Proposal V5 §6.1). Null before the first valid recomposition.
        /// </summary>
        public SelectiveDraftSnapshot SnapshotForWrite()
        {
            if (Design == null) return null;

            var json = _store.Serialize(SelectivePalletDesignDocument.From(Design, null, null));
            var design = _store.Deserialize(json)?.ToDomain();
            var source = _store.Deserialize(json)?.ToDomain();
            if (design == null || source == null) return null;

            var name = Name?.Trim();
            var system = _resolver.Resolve(source, Catalog);
            system.Name = name;
            return new SelectiveDraftSnapshot(json, name, design, system, FinalStatesFor(design), _opening, _carrier, LinkedContext.Products)
            {
                BomItems = BomItemDocument.Copy(BomItems),
            };
        }

        // ------------------------------------------------------------------ the load and the inputs of the classic editor

        // The classic LoadDesign, on a private copy (the load coerces the depth of the custom cabeceras of fondo 0 and the state keeps them).
        private void LoadState(SelectivePalletDesign source)
        {
            // The fronts are checked BEFORE the copy: the copy goes through the store, which refuses a design with no fronts (S-29, M-03 of
            // the review of the entrega 1). The classic editor keeps what it had in that case; so does the draft, and it says so.
            if (source == null || source.Bays.Count == 0)
            {
                LoadNotice = "El diseño leído no tiene frentes: el editor conserva el rack que tenía.";
                return;
            }

            var design = Copy(source);
            var notices = new List<string>();

            HeaderConstruction = design.HeaderConstruction;
            SyncDefaultBeam();
            ReadValues(design);
            if (HeaderConstruction == FrameConstruction.StructuralBolted)
            {
                var post = RackHeaderPosts.Select(Catalog, HeaderConstruction, design.PostId, PostPeralte);
                PostId = post?.Id;
                PostPeralte = post?.Width ?? PostPeralte;

                // As the formed post: a post that was written and is not in the catalog is said, not replaced in silence (I-72 A-7).
                if (post != null && !string.IsNullOrWhiteSpace(design.PostId)
                    && !string.Equals(post.Id?.Trim(), design.PostId.Trim(), StringComparison.OrdinalIgnoreCase))
                {
                    notices.Add("El poste «" + design.PostId.Trim() + "» no está entre los postes estructurales del catálogo: se usa «" + post.Id.Trim() + "».");
                }
            }
            else
            {
                PostId = ChoosePost(design.PostId, out var postNotice);
                if (postNotice != null) notices.Add(postNotice);
            }
            // 0 is a legitimate rise ("no elevation at all"), so only a NEGATIVE value falls back to the default.
            _legacyFloorBeamRise = design.FloorBeamRise >= 0.0 ? design.FloorBeamRise : SelectiveRackDefaults.DefaultFloorBeamRise;

            var matrices = _state.FondoMatrices;
            matrices.Clear();
            matrices.Add(_state.FondoMatrixFromDesignBays(design.Bays, out var padded));
            var depthCount = Math.Max(1, design.DepthCount);
            for (var k = 1; k < depthCount; k++)
            {
                var extra = (k - 1) < design.ExtraFondoBays.Count ? design.ExtraFondoBays[k - 1] : null;
                if (extra != null && extra.Count > 0)
                {
                    matrices.Add(_state.FondoMatrixFromDesignBays(extra, out var morePadded));
                    padded += morePadded;
                }
                else
                {
                    matrices.Add(_state.CloneAligned(matrices[0], matrices[0].Bays.Count, matrices[0]));
                }
            }

            var baseDepth = design.PalletDepth > 0.0 ? design.PalletDepth : SelectiveRackDefaults.DefaultPalletDepth;
            matrices[0].Depth = baseDepth;
            for (var k = 1; k < matrices.Count; k++)
            {
                var over = (k - 1) < design.ExtraFondoDepths.Count ? design.ExtraFondoDepths[k - 1] : 0.0;
                matrices[k].Depth = over > 0.0 ? over : baseDepth;
            }

            for (var k = 0; k < matrices.Count; k++)
            {
                matrices[k].CabeceraOverride = k < design.CabeceraFondoOverrides.Count ? design.CabeceraFondoOverrides[k] : 0.0;
            }

            _state.SelectedFondo = 0;
            _state.RestoreWorkingFrom(matrices[0]);
            _state.MaterializeFloorBeamRises(_legacyFloorBeamRise);

            _separators.Clear();
            for (var gap = 0; gap < depthCount - 1; gap++) _separators.Add(SelectiveDepthLayout.Separator(design.SeparatorLengths, gap));

            // A custom cabecera of fondo 0 obeys the rule of its fondo (cabecera = tarima − 6", or the override), as the classic load coerces it.
            _state.PostCabeceras.Clear();
            var loadedOverride = design.CabeceraFondoOverrides.Count > 0 ? design.CabeceraFondoOverrides[0] : 0.0;
            var loadedCabeceraFondo = loadedOverride > 0.0 ? loadedOverride : baseDepth - SelectiveRackDefaults.CabeceraFondoAllowance;
            if (loadedCabeceraFondo <= 0.0) loadedCabeceraFondo = baseDepth;
            foreach (var cabecera in design.PostCabeceras)
            {
                if (cabecera != null) cabecera.Depth = loadedCabeceraFondo;
                _state.PostCabeceras.Add(cabecera);
            }

            _state.ExtraFondoPostCabeceras.Clear();
            for (var k = 1; k < matrices.Count; k++)
            {
                var stored = (k - 1) < design.ExtraFondoPostCabeceras.Count ? design.ExtraFondoPostCabeceras[k - 1] : null;
                _state.ExtraFondoPostCabeceras.Add(stored == null ? new List<RackFrameConfiguration>() : new List<RackFrameConfiguration>(stored));
            }

            _state.PostPeraltes.Clear();
            _state.PostPeraltes.AddRange(design.PostPeraltes);
            _state.PostFrontExtensions.Clear();
            _state.PostFrontExtensions.AddRange(design.PostFrontExtensions); // I-75
            _state.PostBackExtensions.Clear();
            _state.PostBackExtensions.AddRange(design.PostBackExtensions);
            _state.LoadTemplates(design.CabeceraTemplates, design.PostCabeceraTemplateIds); // I-76
            _state.LoadSystemTemplates(design.SystemTemplates); // I-76: frentes and levels (their links came with the bays)

            DrawBasePlate = design.DrawBasePlate;
            NumberFronts = design.NumberFronts;
            NumberLevels = design.NumberLevels;
            DrawRackName = design.DrawRackName;
            DrawPallets = design.DrawPallets;
            AnnotationScale = design.AnnotationScale > 0.0 ? design.AnnotationScale : 1.0;
            Dimensions = design.Dimensions >= DimensionDetail.None && design.Dimensions <= DimensionDetail.Detailed ? design.Dimensions : DimensionDetail.None;
            _loadedDimensionViews = design.DimensionViews;
            DimensionViews = design.DimensionViews;
            DimensionStyle = design.DimensionStyle;

            TakeSafety(design.SafetySelections.Select(s => s?.DeepCopy()).Where(s => s != null)); // LoadFrom leaves out what draws nothing, once it has the links

            _state.SelBay = 0;
            _state.SelLevel = 0;
            _state.ClampSelection();
            _state.SyncPostCabeceras();
            if (FondoScope is int f && f >= matrices.Count) FondoScope = null;
            AimAtScope();

            // What is loaded is kept as it was written: the proposal of a larguero starts from the type of this state (I-72 A-7).
            _proposedFor = HeaderConstruction;

            if (padded > 0)
            {
                notices.Add(padded.ToString(CultureInfo.InvariantCulture)
                    + " frente(s) vacío(s) (columna) del diseño se cargaron con un nivel por defecto: el editor aún no maneja columnas; revisa antes de escribir.");
            }

            LoadNotice = notices.Count == 0 ? null : string.Join(" ", notices);
        }

        // What the classic BuildDesign reads from its boxes, from the committed state (INV-13: never a pending text).
        private SelectiveDesignInputs Inputs()
        {
            var slot = _state.FondoMatrices.Count > 0 ? _state.FondoMatrices[0] : null;
            var depth = slot != null && slot.Depth > 0.0 ? slot.Depth : SelectiveRackDefaults.DefaultPalletDepth;
            return new SelectiveDesignInputs
            {
                PostId = PostId.Trim(),
                PostPeralte = PostPeralte,
                HeaderConstruction = HeaderConstruction,
                PalletTolerance = PalletTolerance,
                VerticalClearance = VerticalClearance,
                FloorBeamRise = _legacyFloorBeamRise, // legacy field only: every front carries its own value
                Fondo = depth,
                DepthCount = Math.Max(1, _state.FondoMatrices.Count),
                WorkingDepth = depth,
                WorkingCabeceraOverride = slot?.CabeceraOverride ?? 0.0,
                Separators = _separators.Select(value => value > 0.0 ? value : SelectiveRackDefaults.DefaultSeparator).ToList(),
                DrawBasePlate = DrawBasePlate,
                NumberFronts = NumberFronts,
                NumberLevels = NumberLevels,
                DrawRackName = DrawRackName,
                DrawPallets = DrawPallets,
                AnnotationScale = AnnotationScale > 0.0 ? AnnotationScale : 1.0,
                Dimensions = Dimensions >= DimensionDetail.None && Dimensions <= DimensionDetail.Detailed ? Dimensions : DimensionDetail.None,
                DimensionViews = DimensionViews,
                DimensionStyle = DimensionStyle,
                SafetySelections = _safety.Where(Stays).Select(s => s.DeepCopy()).ToList(),
            };
        }

        private void ReadValues(SelectivePalletDesign design)
        {
            foreach (var row in _rackRows) _values[row.PropertyId] = SelectiveLinkedValues.Value(row, design, LinkedContext).Value;
        }

        // The literal state of every rack row of a draft that brings its document (a new rack); without it, the two holguras, as always.
        private void DeclareLiterals()
        {
            foreach (var property in _carrier == null ? Holguras : _values.Keys.ToArray()) _linkedStates[property] = LinkedPropertyEditState.Literal(ValueOf(property));
        }

        // Why the value of a row cannot be composed: its link has no element, it is out of its domain, or it is not the one its source
        // gives; null when it can. The literal of a family is not asked: a sentinel draws its fallback.
        private string ProblemOf(SelectiveLinkedPropertyDescriptor row)
        {
            if (row.Place.HasValue)
                return ReadPlace(row) is not { } held
                    ? (FamilyProblemOf(row) ?? "El vínculo de «" + TitleOf(row) + "» no tiene a qué aplicarse: " + row.Place.Value.Missing) + "."
                    : _linkedEffective.TryGetValue(row.PropertyId, out var given) && held != given ? LinkedElementReason(row) : null;
            var missing = SelectiveLinkedValues.Locate(row, Holding(_safety), LinkedContext).Problem;
            if (missing != null) return missing + ".";
            // I-74 Lote 18: what its variable gives has no place here any more (the tope went to a face, where no fondo is chosen).
            if (IsLinked(row.PropertyId) && _linkedEffective.TryGetValue(row.PropertyId, out var asked)
                && SelectiveLinkedValues.LinkRefusal(row, Holding(_safety), asked, LinkedContext) is { } refused)
                return refused + ". " + LinkedElementReason(row);
            // A count with no link is the structure as it came (I-74 Lote 08, ADR-0060 §5): an older drawing may bring more fondos than its field
            // gives, and opens as it always did. Only a variable is held to the domain.
            if (SelectiveCountProperties.IsCount(row.PropertyId) && !IsLinked(row.PropertyId)) return null;
            var value = EffectiveOf(row.PropertyId).Value;
            var label = row.PropertyId == Tolerance ? "Tolerancia horizontal" : TitleOf(row);
            if (!LinkedPropertyDomains.Accepts(row.Domain, value)) return label + (row.Text?.Feminine == false ? " inválido." : " inválida.");
            return IsLinked(row.PropertyId) && _linkedEffective.TryGetValue(row.PropertyId, out var effective) && value != effective
                ? label + ": " + LinkedReadOnlyReason(row.PropertyId)
                : null;
        }

        // The final state of every property the draft declares (I-74, Proposal V5 §6.2, I-12): a linked one is its state; the literal of one
        // of the rack is read from the design by its descriptor, so a literal written in the draft (the peralte of «Lo esencial» included)
        // is the one that reaches the document, never the literal committed when it opened. With no design yet, the value the draft holds.
        // A row without its element stays «absent». And the link of a family the document of a new rack brings is always answered, or a copy
        // that was discarded would be written with a link nobody sees (CD-L03-107).
        private IReadOnlyDictionary<PropertyId, LinkedPropertyEditState> FinalStatesFor(SelectivePalletDesign design)
        {
            var states = new Dictionary<PropertyId, LinkedPropertyEditState>();
            foreach (var pair in _linkedStates)
            {
                if (pair.Value.IsAbsent || pair.Value.Source.Kind != LinkedPropertySourceKind.Literal)
                {
                    states[pair.Key] = pair.Value;
                    continue;
                }

                var value = !LinkedContext.Properties.TryGetDescriptor(pair.Key, out var descriptor) ? pair.Value.CommittedLiteral
                    : design != null ? SelectiveLinkedValues.Value(descriptor, design, LinkedContext) ?? pair.Value.CommittedLiteral
                    : _values.TryGetValue(pair.Key, out var held) ? held : pair.Value.CommittedLiteral;
                states[pair.Key] = LinkedPropertyEditState.Literal(value);
            }

            foreach (var row in LinkedContext.Properties.RowsFor(_carrier).Where(row => row.Target is not SelectiveLinkedTarget.Rack
                && _carrier?.HasBindingEntry(row.PropertyId) == true && !states.ContainsKey(row.PropertyId)))
            {
                var value = design == null ? EffectiveOf(row.PropertyId) : SelectiveLinkedValues.Value(row, design, LinkedContext);
                states[row.PropertyId] = value.HasValue ? LinkedPropertyEditState.Literal(value.Value) : LinkedPropertyEditState.Absent;
            }

            return states;
        }

        // The linked states, their effective values and the names of their variables as one valid recomposition had them (copies).
        private sealed class LinkedSnapshot
        {
            private readonly Dictionary<PropertyId, LinkedPropertyEditState> _states;
            private readonly Dictionary<PropertyId, double> _effective;
            private readonly Dictionary<PropertyId, string> _names;

            internal LinkedSnapshot(
                IDictionary<PropertyId, LinkedPropertyEditState> states, IDictionary<PropertyId, double> effective, IDictionary<PropertyId, string> names)
            {
                _states = new Dictionary<PropertyId, LinkedPropertyEditState>(states);
                _effective = new Dictionary<PropertyId, double>(effective);
                _names = new Dictionary<PropertyId, string>(names);
            }

            internal void RestoreInto(
                IDictionary<PropertyId, LinkedPropertyEditState> states, IDictionary<PropertyId, double> effective, IDictionary<PropertyId, string> names)
            {
                Replace(states, _states);
                Replace(effective, _effective);
                Replace(names, _names);
            }

            private static void Replace<T>(IDictionary<PropertyId, T> target, IDictionary<PropertyId, T> source)
            {
                target.Clear();
                foreach (var pair in source) target[pair.Key] = pair.Value;
            }
        }

        // ------------------------------------------------------------------ helpers

        // The slot of a fondo: authoritative, because the live matrix (fondo 0) is committed after every write.
        private SelectiveEditorFondoMatrix Slot(int fondo)
            => fondo >= 0 && fondo < _state.FondoMatrices.Count ? _state.FondoMatrices[fondo] : null;

        private void Commit()
        {
            var slot = _state.FondoMatrices.Count > 0 ? _state.FondoMatrices[0] : null;
            _state.SaveWorkingToSelected(slot?.Depth ?? SelectiveRackDefaults.DefaultPalletDepth, slot?.CabeceraOverride ?? 0.0);
            SyncLinksOfElements(); // every write that takes fondos, fronts or levels away ends here
        }

        private void AimAtScope()
        {
            if (FondoScope is int fondo && fondo >= 0 && fondo < FondoCount) _state.SetTargetFondos(new[] { fondo });
            else
            {
                FondoScope = null;
                _state.FollowAllFondos();
            }
        }

        // The cells of the scope reached by the write authority of I-43 (the positions projected on every target fondo), checked first and
        // then written, so a refused write writes nothing.
        // include (I-78): which of the targets the write is about; the others are left out without a word (a floor cell, for the sides of the larguero).
        private SelectiveDraftEdit WriteCells(IEnumerable<SelectiveMatrixPosition> positions, Func<SelectiveEditorCell, string> check, Action<SelectiveEditorCell> write,
            Func<SelectiveCellAddress, bool> include = null, bool ofTemplate = true)
        {
            AimAtScope();
            var plan = SelectiveTargetResolver.Resolve(
                SelectiveTopology.From(_state),
                _state.TargetFondos,
                SelectiveApplyScope.Selected,
                new SelectiveCellAddress(0, 0, 0),
                (positions ?? Enumerable.Empty<SelectiveMatrixPosition>()).ToList());
            // I-76: what a frente or level template gives is left out, and said (SelectiveDraftEdit.Templated).
            // ofTemplate: false is a value no template gives (ID2), which is written there too.
            var templated = ofTemplate ? TemplatedCells() : new HashSet<SelectiveCellAddress>();
            var present = plan.Targets.Where(target => _state.CellAt(target) != null).ToList();
            var existing = present.Where(target => include == null || include(target)).ToList();
            if (present.Count > 0 && existing.Count == 0) return SelectiveDraftEdit.Refuse(NoLargueroText);
            var cells = existing.Where(target => !templated.Contains(target)).Select(_state.CellAt).ToList();
            if (existing.Count > 0 && cells.Count == 0) return SelectiveDraftEdit.Refuse(TemplatedCellsText);
            if (check != null)
            {
                foreach (var cell in cells)
                {
                    var error = check(cell);
                    if (error != null) return SelectiveDraftEdit.Refuse(error);
                }
            }

            foreach (var cell in cells) write(cell);
            Commit();
            return new SelectiveDraftEdit(cells.Count, plan.OmittedCells.Count, null) { Templated = existing.Count - cells.Count };
        }

        // templateOwns: what is written is of a frente template («larguero a piso», its elevation, the level count), so a front that uses one
        // in a fondo of the scope is left out (I-76).
        private SelectiveDraftEdit WriteFronts(IEnumerable<int> fronts, Func<int, SelectiveFrontApplyResult> apply, bool templateOwns = false)
        {
            AimAtScope();
            var written = 0;
            var omitted = 0;
            var asked = (fronts ?? Enumerable.Empty<int>()).Distinct().OrderBy(index => index).ToList();
            var free = templateOwns ? asked.Where(front => !IsTemplatedFront(front)).ToList() : asked;
            if (asked.Count > 0 && free.Count == 0) return SelectiveDraftEdit.Refuse(TemplatedCellsText);
            foreach (var front in free)
            {
                var result = apply(front);
                written += result.Count;
                omitted += result.OmittedFondos.Count;
            }

            Commit();
            return new SelectiveDraftEdit(written, omitted, null) { Templated = asked.Count - free.Count };
        }

        private static SelectiveScopedValue<TValue> Scoped<TItem, TValue>(IEnumerable<TItem> items, Func<TItem, TValue> read, IEqualityComparer<TValue> comparer)
            where TItem : class
        {
            comparer ??= EqualityComparer<TValue>.Default;
            var count = 0;
            var missing = 0;
            var varies = false;
            var first = default(TValue);
            foreach (var item in items)
            {
                if (item == null)
                {
                    missing++;
                    continue;
                }

                var value = read(item);
                if (count == 0) first = value;
                else if (!comparer.Equals(first, value)) varies = true;
                count++;
            }

            return new SelectiveScopedValue<TValue>(count, missing, varies, varies ? default : first);
        }

        // The post as the classic list chooses it: one of the catalog. A catalog post in another spelling is that post (declared
        // difference: the classic list matches it exactly); a post the catalog does not have gives way to the first post of the list.
        private string ChoosePost(string postId, out string notice)
        {
            notice = null;
            var choices = PostChoices;
            var first = choices.FirstOrDefault()?.Id?.Trim();
            if (string.IsNullOrWhiteSpace(postId)) return first ?? postId;

            var known = choices.FirstOrDefault(p => string.Equals(p.Id.Trim(), postId.Trim(), StringComparison.OrdinalIgnoreCase));
            if (known != null) return known.Id.Trim();
            if (choices.Count == 0) return postId;

            notice = "El poste «" + postId + "» no está en el catálogo: se usa «" + first + "», como en el editor clásico.";
            return first;
        }

        // The options of a classic list (UiSupport.ToOptions): one per id, ordered by their label.
        private static IReadOnlyList<T> Choices<T>(IEnumerable<T> entries) where T : CatalogEntryBase
            => (entries ?? Enumerable.Empty<T>())
                .Where(entry => entry != null && !string.IsNullOrWhiteSpace(entry.Id))
                .GroupBy(entry => entry.Id.Trim(), StringComparer.OrdinalIgnoreCase)
                .Select(group => group.First())
                .OrderBy(entry => entry.Label, StringComparer.CurrentCultureIgnoreCase)
                .ToList();

        // A selection draws or counts: a quantity, a side by default, or a post that draws (the rule of the classic editor and of the resolver).
        private static bool Draws(SelectiveSafetySelection selection)
            => selection != null && !string.IsNullOrWhiteSpace(selection.ElementId)
               && (selection.Quantity > 0 || selection.Side != SafetySide.None || (selection.PostSides?.Any(p => p != null && p.Side != SafetySide.None) ?? false));

        private SelectivePalletDesign Copy(SelectivePalletDesign design)
            => design == null ? null : _store.Deserialize(_store.Serialize(SelectivePalletDesignDocument.From(design, null, null)))?.ToDomain();

        private static string Shown(double value) => value.ToString("0.###", CultureInfo.InvariantCulture);
    }
}
