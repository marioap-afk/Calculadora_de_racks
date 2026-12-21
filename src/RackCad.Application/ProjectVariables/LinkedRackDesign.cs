using System;
using System.Collections.Generic;
using System.Linq;
using RackCad.Application.BomItems;
using RackCad.Application.Catalogs;
using RackCad.Application.Expressions;
using RackCad.Application.Persistence;
using RackCad.Application.RackFrames;
using RackCad.Application.StructuralSections;
using RackCad.Application.Systems.PickTower;
using RackCad.Application.Systems.Selective;
using RackCad.Application.Systems.Shared;
using RackCad.Application.VentanaRackCad;
using RackCad.Domain.RackFrames;
using RackCad.Domain.Systems.Cantilever;
using RackCad.Domain.Systems.Dynamic;
using RackCad.Domain.Systems.FlowBed;
using RackCad.Domain.Systems.PickTower;
using RackCad.Domain.Systems.PushBack;
using RackCad.Domain.Systems.Selective;

namespace RackCad.Application.ProjectVariables
{
    /// <summary>
    /// The design of a rack whose links travel in it (I-74 Lote 17, ADR-0064): the Dinámico, the Push Back, the Cantilever, and the loose cama and cabecera. The sweep of the drawing, the
    /// plan of «Variables», its commit and the resolver ask this, and only who draws the rack asks of which system it is.
    /// </summary>
    public abstract class LinkedRackDesign
    {
        public static LinkedRackDesign Of(DynamicRackDesign design) => design == null ? null : new DynamicLinkedRackDesign(design);

        public static LinkedRackDesign Of(PushBackDesign design) => design == null ? null : new PushBackLinkedRackDesign(design);

        public static LinkedRackDesign Of(CantileverLineDesign design) => design == null ? null : new CantileverLinkedRackDesign(design);

        public static LinkedRackDesign Of(FlowBedConfiguration design) => design == null ? null : new CamaLinkedRackDesign(design);

        public static LinkedRackDesign Of(RackFrameConfiguration design) => design == null ? null : new CabeceraLinkedRackDesign(design);

        public static LinkedRackDesign Of(PickTowerRack design) => design == null ? null : new PickTowerLinkedRackDesign(design);

        /// <summary>
        /// A frente or level template of the drawing with the links that go beside it (I-74 Lote 21, ADR-0066): it is of no rack, and the resolver of
        /// its variables is the same.
        /// </summary>
        internal static LinkedRackDesign Of(DrawingSystemTemplate template, TemplateLinks links) => template == null ? null : new SystemTemplateLinkedDesign(template, links);

        /// <summary>
        /// The design a view of a rack of that kind carries, when it is of one of these systems; null for any other, or for a cama that cannot be
        /// read. A cama writes its document as it is and the others inside a project, which says why it cannot be read by throwing. A cabecera is read
        /// by the entry of the loose ones, the only one that takes a structural one (ADR-0053).
        /// </summary>
        internal static LinkedRackDesign Read(string kind, string designJson) => Read(kind, designJson, out _);

        /// <summary>The same, with the calculated items of the BOM of the rack (I-77-L02), that travel beside its design; null for a loose piece, which has none.</summary>
        internal static LinkedRackDesign Read(string kind, string designJson, out IReadOnlyList<BomItemDocument> items)
        {
            items = null;
            if (string.Equals(kind, RackEmbedDocument.KindCama, StringComparison.OrdinalIgnoreCase)) return Of(new FlowBedConfigurationStore().Deserialize(designJson));
            if (string.Equals(kind, RackEmbedDocument.KindCabecera, StringComparison.OrdinalIgnoreCase)) return Of(LooseCabecera.Read(designJson)?.Header);
            var project = new RackProjectStore().Deserialize(designJson);
            items = project.BomItems;
            return Of(project);
        }

        /// <summary>The design of a project that was read, when it is of one of these systems; null for any other.</summary>
        internal static LinkedRackDesign Of(RackProject project) => Of(project?.DynamicDesign) ?? Of(project?.PushBackDesign) ?? Of(project?.CantileverLineDesign)
            ?? Of(project?.PickTower);

        internal const string DynamicName = "Dinámico";
        internal const string PushBackName = "Push Back";
        internal const string CantileverName = "Cantilever";
        internal const string CamaName = "Cama";
        internal const string CabeceraName = "Cabecera";
        internal const string PickTowerName = "Torre de picking";

        /// <summary>How the system of the rack is called, for what is said of it.</summary>
        internal abstract string SystemName { get; }

        /// <summary>The design of a Dinámico; null when it is of another system.</summary>
        public virtual DynamicRackDesign Dynamic => null;

        /// <summary>The design of a Push Back; null when it is of another system.</summary>
        public virtual PushBackDesign PushBack => null;

        /// <summary>The design of a Cantilever; null when it is of another system.</summary>
        public virtual CantileverLineDesign Cantilever => null;

        /// <summary>The design of a loose cama; null when it is of another system.</summary>
        public virtual FlowBedConfiguration Cama => null;

        /// <summary>The design of a loose cabecera; null when it is of another system.</summary>
        public virtual RackFrameConfiguration Cabecera => null;

        /// <summary>The design of a picking tower; null when it is of another system.</summary>
        public virtual PickTowerRack PickTower => null;

        /// <summary>A frente or level template of the drawing; null for a rack.</summary>
        internal virtual DrawingSystemTemplate SystemTemplate => null;

        /// <summary>The values of its variables are put with the catalog of products; a Cantilever has its own, the one of the structural profiles.</summary>
        internal virtual bool NeedsProducts => true;

        /// <summary>The links of the design, by the token of their property.</summary>
        internal abstract IDictionary<string, string> Links { get; }

        public bool HasLinks => Links.Count > 0;

        /// <summary>The row of an element in the catalogue of this system.</summary>
        internal abstract bool TryGet(PropertyId property, out DraftLinkedProperty row);

        /// <summary>True when the design has the element of that row. With no catalog, the pieces it depends on are not judged.</summary>
        internal abstract bool Exists(DraftLinkedProperty row, RackCatalog catalog);

        /// <summary>Why the design has not that element: «el rack no tiene F3», «el rack no tiene botas».</summary>
        internal abstract string MissingText(DraftLinkedProperty row);

        /// <summary>The number the design has there; not a number when there is none.</summary>
        internal abstract double NumberOf(DraftLinkedProperty row, RackCatalog catalog);

        /// <summary>Why the editor of the rack cannot read its design, or null.</summary>
        internal virtual string ReadError(RackCatalog catalog) => null;

        /// <summary>Why a link of the post or of its peralte does not go on the cabeceras of this rack, or null.</summary>
        internal abstract string StructuralRefusal { get; }

        /// <summary>A copy of the design, as it is stored.</summary>
        internal abstract LinkedRackDesign Copy();

        /// <summary>The same design, value by value, with the same links.</summary>
        internal abstract bool SameAs(LinkedRackDesign other);

        /// <summary>
        /// The draft of its editor with the design in it, to put the values of its variables; null when a value cannot be put there, and then
        /// <paramref name="refused"/> says why.
        /// </summary>
        internal abstract LinkedDraftEditor Edit(RackCatalog catalog, IReadOnlyDictionary<PropertyId, string> names, out string refused);

        /// <summary>What passing to <paramref name="after"/> does to the structure of the rack («pasa de 2 frentes a 3 frentes»), or null.</summary>
        internal abstract string StructureNotice(LinkedRackDesign after);

        /// <summary>Whether a link of the design gives that property.</summary>
        internal bool Gives(PropertyId property) => Links.ContainsKey(property.Value);

        /// <summary>What every link of the design gives, in the order of its identities, with the verdict of the rack.</summary>
        internal RackRepairabilityAssessment Assess(UsableProjectVariablesRegistry registry, RackCatalog catalog = null)
        {
            if (registry == null) throw new ArgumentNullException(nameof(registry));
            var inspections = new List<BindingInspection>();
            RegistryEvaluation evaluation = null;
            foreach (var token in Links.Keys.OrderBy(key => key, StringComparer.Ordinal))
            {
                evaluation ??= RegistryEvaluation.Evaluate(ProjectVariablesExpressionAdapter.From(registry));
                inspections.Add(Inspect(token, registry, evaluation, catalog));
            }

            return RackRepairabilityAssessment.Of(inspections, StructuralRefusal);
        }

        private BindingInspection Inspect(string token, UsableProjectVariablesRegistry registry, RegistryEvaluation evaluation, RackCatalog catalog)
        {
            var link = ValueLinksJson.Read(Links[token]);
            if (!PropertyId.TryParse(token, out var property) || !TryGet(property, out var row))
            {
                return BindingInspection.UnknownProperty(token, property,
                    "declara un vinculo sobre una propiedad que esta version no conoce ('" + (token ?? "<null>") + "').");
            }

            return Exists(row, catalog)
                ? LinkedPropertyInspection.InspectSource(token, property, row, link, registry, evaluation)
                : BindingInspection.UnusableTarget(token, property, link?.VariableId, "propiedad '" + property + "': " + MissingText(row) + ".");
        }

        /// <summary>A copy of the design without the links of <paramref name="tokens"/>: their numbers stay.</summary>
        internal LinkedRackDesign Without(IEnumerable<string> tokens)
        {
            var copy = Copy();
            foreach (var token in tokens) copy.Links.Remove(token);
            return copy;
        }

        // A post the catalog does not have would give way to the default one: a change of a variable does not change the post of a rack, unless it is
        // the variable of its post.
        private static string MissingPostText(string post)
            => "El poste «" + post + "» del rack no está en el catálogo, y una variable no cambia el poste de un rack. Elige antes un poste del catálogo en su editor.";

        private sealed class DynamicLinkedRackDesign : LinkedRackDesign
        {
            internal DynamicLinkedRackDesign(DynamicRackDesign design) => Dynamic = design;

            public override DynamicRackDesign Dynamic { get; }

            internal override string SystemName => DynamicName;

            internal override IDictionary<string, string> Links => Dynamic.ValueLinks;

            internal override bool TryGet(PropertyId property, out DraftLinkedProperty row)
            {
                row = DynamicLinkedProperties.TryGet(property, out var found) ? found : null;
                return row != null;
            }

            internal override bool Exists(DraftLinkedProperty row, RackCatalog catalog) => DynamicLinkedProperties.Exists(Dynamic, (DynamicLinkedProperty)row, catalog);

            internal override string MissingText(DraftLinkedProperty row) => DynamicLinkedProperties.MissingText(Dynamic, (DynamicLinkedProperty)row);

            internal override double NumberOf(DraftLinkedProperty row, RackCatalog catalog) => ((DynamicLinkedProperty)row).Read(Dynamic, catalog);

            internal override string StructuralRefusal
                => SelectiveFormedOnlyBinding.Refusal(Dynamic.HeaderConstruction, Gives(DynamicLinkedProperties.PostPeralte), Gives(DynamicLinkedProperties.Post));

            internal override LinkedRackDesign Copy() => Of(DynamicRackSystemDocument.From(Dynamic).ToDesign(allowStructural: true));

            internal override bool SameAs(LinkedRackDesign other)
                => other?.Dynamic != null && AuthoredTypedValues.Same(DynamicRackSystemDocument.From(Dynamic), DynamicRackSystemDocument.From(other.Dynamic));

            internal override string StructureNotice(LinkedRackDesign after) => DynamicStructureCounts.Notice(Dynamic, after?.Dynamic);

            internal override LinkedDraftEditor Edit(RackCatalog catalog, IReadOnlyDictionary<PropertyId, string> names, out string refused)
            {
                var draft = new DynamicDraftEditor(catalog);
                draft.LoadFrom(Dynamic, null, names);
                refused = draft.MissingPost is { } post && !Gives(DynamicLinkedProperties.Post) ? MissingPostText(post) : null;
                return refused == null ? draft : null;
            }
        }

        /// <summary>The design of a Cantilever (I-74 Lote 20).</summary>
        private sealed class CantileverLinkedRackDesign : LinkedRackDesign
        {
            internal CantileverLinkedRackDesign(CantileverLineDesign design) => Cantilever = design;

            public override CantileverLineDesign Cantilever { get; }

            internal override string SystemName => CantileverName;

            internal override bool NeedsProducts => false;

            internal override IDictionary<string, string> Links => Cantilever.ValueLinks;

            internal override bool TryGet(PropertyId property, out DraftLinkedProperty row)
            {
                row = CantileverLinkedProperties.TryGet(property, out var found) ? found : null;
                return row != null;
            }

            internal override bool Exists(DraftLinkedProperty row, RackCatalog catalog) => CantileverLinkedProperties.Exists(Cantilever, (CantileverLinkedProperty)row);

            internal override string MissingText(DraftLinkedProperty row) => CantileverLinkedProperties.MissingText(Cantilever, (CantileverLinkedProperty)row);

            internal override double NumberOf(DraftLinkedProperty row, RackCatalog catalog) => ((CantileverLinkedProperty)row).Read(Cantilever);

            internal override string StructuralRefusal => null; // a Cantilever has no cabeceras

            internal override LinkedRackDesign Copy() => Of(Cantilever.DeepCopy());

            internal override bool SameAs(LinkedRackDesign other)
                => other?.Cantilever != null && AuthoredTypedValues.Same(CantileverLineDocument.FromDomain(Cantilever), CantileverLineDocument.FromDomain(other.Cantilever));

            internal override string StructureNotice(LinkedRackDesign after) => CantileverStructureCounts.Notice(Cantilever, after?.Cantilever);

            internal override LinkedDraftEditor Edit(RackCatalog catalog, IReadOnlyDictionary<PropertyId, string> names, out string refused)
            {
                var sections = StructuralSectionCatalogSource.TryLoad();
                refused = sections.Loaded ? null : sections.PageText;
                if (refused != null) return null;
                var draft = new CantileverDraftEditor(sections.Catalog);
                draft.Load(Cantilever, null, names);
                return draft;
            }
        }

        /// <summary>The design of a picking tower (I-79 Lote 8, ADR-0079), which nobody changes in place: its links are put in a copy.</summary>
        private sealed class PickTowerLinkedRackDesign : LinkedRackDesign
        {
            internal PickTowerLinkedRackDesign(PickTowerRack design) => PickTower = design;

            public override PickTowerRack PickTower { get; }

            internal override string SystemName => PickTowerName;

            // Only its safety is of the catalog.
            internal override bool NeedsProducts => Links.Keys.Any(key => PropertyId.TryParse(key, out var property) && PickTowerSafetyProperties.FamilyOf(property) != null);

            internal override IDictionary<string, string> Links => PickTower.ValueLinks;

            internal override bool TryGet(PropertyId property, out DraftLinkedProperty row)
            {
                row = PickTowerLinkedProperties.TryGet(property, out var found) ? found : null;
                return row != null;
            }

            internal override bool Exists(DraftLinkedProperty row, RackCatalog catalog) => ((PickTowerLinkedProperty)row).IsIn(PickTower, catalog);

            internal override string MissingText(DraftLinkedProperty row) => ((PickTowerLinkedProperty)row).MissingIn(PickTower);

            internal override double NumberOf(DraftLinkedProperty row, RackCatalog catalog) => ((PickTowerLinkedProperty)row).Read(PickTower, catalog);

            internal override string StructuralRefusal => null; // a tower has no peralte of the post to give

            internal override LinkedRackDesign Copy() => Of(PickTower with { ValueLinks = new Dictionary<string, string>(Links, StringComparer.Ordinal) });

            internal override bool SameAs(LinkedRackDesign other)
                => other?.PickTower != null && string.Equals(PickTowerDesign.JsonOf(PickTower), PickTowerDesign.JsonOf(other.PickTower), StringComparison.Ordinal);

            internal override string StructureNotice(LinkedRackDesign after) => PickTowerStructureCounts.Notice(PickTower, after?.PickTower);

            internal override LinkedDraftEditor Edit(RackCatalog catalog, IReadOnlyDictionary<PropertyId, string> names, out string refused)
            {
                refused = null;
                return new PickTowerDraftEditor(PickTower, names, () => catalog);
            }
        }

        /// <summary>The design of a loose cama (I-74 Lote 20): the rail, its rollers and its brakes are the ones its builder places.</summary>
        private sealed class CamaLinkedRackDesign : LinkedRackDesign
        {
            internal CamaLinkedRackDesign(FlowBedConfiguration design) => Cama = design;

            public override FlowBedConfiguration Cama { get; }

            internal override string SystemName => CamaName;

            internal override IDictionary<string, string> Links => Cama.ValueLinks;

            internal override bool TryGet(PropertyId property, out DraftLinkedProperty row)
            {
                row = CamaLinkedProperties.TryGet(property, out var found) ? found : null;
                return row != null;
            }

            internal override bool Exists(DraftLinkedProperty row, RackCatalog catalog) => true;

            internal override string MissingText(DraftLinkedProperty row) => "la cama no tiene ese campo";

            internal override double NumberOf(DraftLinkedProperty row, RackCatalog catalog) => ((CamaLinkedProperty)row).Read(Cama);

            internal override string StructuralRefusal => null; // a cama has no cabeceras

            internal override LinkedRackDesign Copy() => Of(CamaDraftRules.Copy(Cama));

            internal override bool SameAs(LinkedRackDesign other)
                => other?.Cama != null && string.Equals(Store.Serialize(Cama), Store.Serialize(other.Cama), StringComparison.Ordinal);

            internal override string StructureNotice(LinkedRackDesign after) => after?.Cama == null ? null : CamaDraftRules.TypeNotice(Cama.BedType, after.Cama.BedType);

            internal override LinkedDraftEditor Edit(RackCatalog catalog, IReadOnlyDictionary<PropertyId, string> names, out string refused)
            {
                refused = null;
                return new CamaDraftEditor(catalog, Cama, null, names: names);
            }

            private static readonly FlowBedConfigurationStore Store = new FlowBedConfigurationStore();
        }

        /// <summary>The design of a loose cabecera (I-74 Lote 20), formed or structural.</summary>
        private sealed class CabeceraLinkedRackDesign : LinkedRackDesign
        {
            internal CabeceraLinkedRackDesign(RackFrameConfiguration design) => Cabecera = design;

            public override RackFrameConfiguration Cabecera { get; }

            internal override string SystemName => CabeceraName;

            internal override IDictionary<string, string> Links => Cabecera.ValueLinks;

            internal override bool TryGet(PropertyId property, out DraftLinkedProperty row)
            {
                row = CabeceraLinkedProperties.TryGet(property, out var found) ? found : null;
                return row != null;
            }

            internal override bool Exists(DraftLinkedProperty row, RackCatalog catalog) => true;

            internal override string MissingText(DraftLinkedProperty row) => "la cabecera no tiene ese campo";

            internal override double NumberOf(DraftLinkedProperty row, RackCatalog catalog) => ((CabeceraLinkedProperty)row).Read(Cabecera);

            internal override string StructuralRefusal => CabeceraLinkedProperties.StructuralRefusal(Cabecera.Construction, Gives);

            internal override LinkedRackDesign Copy() => Of(Store.DeepCopy(Cabecera));

            internal override bool SameAs(LinkedRackDesign other)
                => other?.Cabecera != null && string.Equals(Store.Serialize(Cabecera), Store.Serialize(other.Cabecera), StringComparison.Ordinal);

            internal override string StructureNotice(LinkedRackDesign after)
            {
                if (after?.Cabecera == null) return null;
                var (was, now) = (CabeceraDraftEditor.BaselineTemplateOf(Cabecera), CabeceraDraftEditor.BaselineTemplateOf(after.Cabecera));
                var change = HeaderTypes.Change(Cabecera.Construction, after.Cabecera.Construction)
                    ?? (ChoiceCodes.Same(was, now) ? null : "su plantilla pasa de «" + CabeceraTemplateOptions.Label(was) + "» a «" + CabeceraTemplateOptions.Label(now) + "»");
                return change == null ? null : "Cambia su estructura: " + change + ".";
            }

            internal override LinkedDraftEditor Edit(RackCatalog catalog, IReadOnlyDictionary<PropertyId, string> names, out string refused)
            {
                refused = null;
                return new CabeceraDraftEditor(Cabecera, catalog, HeaderTemplateLibrary.Load(), null, names: names);
            }

            private static readonly RackFrameProjectStore Store = new RackFrameProjectStore();
        }

        /// <summary>A frente or level template of the drawing (I-74 Lote 21), with its links beside it.</summary>
        private sealed class SystemTemplateLinkedDesign : LinkedRackDesign
        {
            internal SystemTemplateLinkedDesign(DrawingSystemTemplate template, TemplateLinks links)
            {
                SystemTemplate = template;
                Links = (links ?? TemplateLinks.None).ToDictionary();
            }

            internal override DrawingSystemTemplate SystemTemplate { get; }

            internal override string SystemName => "Plantilla";

            internal override IDictionary<string, string> Links { get; }

            internal override bool TryGet(PropertyId property, out DraftLinkedProperty row)
            {
                row = SystemTemplateLinkedProperties.TryGet(property, out var found) ? found : null;
                return row != null;
            }

            internal override bool Exists(DraftLinkedProperty row, RackCatalog catalog) => SystemTemplateLinkedProperties.Has(SystemTemplate, (SystemTemplateLinkedProperty)row);

            internal override string MissingText(DraftLinkedProperty row) => row.Place?.Missing ?? "una plantilla de nivel no tiene ese campo";

            internal override double NumberOf(DraftLinkedProperty row, RackCatalog catalog) => ((SystemTemplateLinkedProperty)row).Read(SystemTemplate);

            internal override string StructuralRefusal => null; // a template of a frente or of a level has no cabeceras

            internal override LinkedRackDesign Copy() => Of(SelectiveSystemTemplates.CopyOf(SystemTemplate), TemplateLinks.Of(Links));

            internal override bool SameAs(LinkedRackDesign other)
                => other?.SystemTemplate is { } template && SelectiveSystemTemplates.SameVersion(SystemTemplate, template) && TemplateLinks.Of(Links).SameAs(TemplateLinks.Of(other.Links));

            internal override string StructureNotice(LinkedRackDesign after) => null; // the page says it, field by field

            internal override LinkedDraftEditor Edit(RackCatalog catalog, IReadOnlyDictionary<PropertyId, string> names, out string refused)
            {
                refused = null;
                return new SystemTemplateDraftEditor(SystemTemplate, TemplateLinks.Of(Links), catalog, names);
            }
        }

        /// <summary>
        /// The design of a Push Back, read through the draft of its editor: only the draft knows what a cell takes from its front, and the two
        /// sides of the rack by themselves.
        /// </summary>
        private sealed class PushBackLinkedRackDesign : LinkedRackDesign
        {
            private PushBackDraftEditor _draft;
            private string _unread;

            internal PushBackLinkedRackDesign(PushBackDesign design) => PushBack = design;

            public override PushBackDesign PushBack { get; }

            internal override string SystemName => PushBackName;

            internal override IDictionary<string, string> Links => PushBack.ValueLinks;

            internal override bool TryGet(PropertyId property, out DraftLinkedProperty row)
            {
                row = PushBackLinkedProperties.TryGet(property, out var found) ? found : null;
                return row != null;
            }

            internal override bool Exists(DraftLinkedProperty row, RackCatalog catalog)
                => PushBackLinkedProperties.HasPlace(PushBack, (PushBackLinkedProperty)row)
                   && (catalog == null || DraftIn(catalog) is { } draft && PushBackLinkedProperties.Has(draft, (PushBackLinkedProperty)row));

            internal override string MissingText(DraftLinkedProperty row) => _unread ?? PushBackLinkedProperties.MissingText(PushBack, (PushBackLinkedProperty)row);

            internal override string ReadError(RackCatalog catalog) => DraftIn(catalog) == null ? _unread : null;

            internal override double NumberOf(DraftLinkedProperty row, RackCatalog catalog)
                => catalog != null && Exists(row, catalog) ? row.ReadDraft(DraftIn(catalog)) : double.NaN;

            internal override string StructuralRefusal
                => SelectiveFormedOnlyBinding.Refusal(
                    PushBack.Structure.HeaderConstruction, Gives(PushBackLinkedProperties.PostPeralte), Gives(PushBackLinkedProperties.Post));

            internal override LinkedRackDesign Copy() => Of(PushBackDesignDocument.FromDomain(PushBack).ToDomain(allowStructural: true));

            internal override bool SameAs(LinkedRackDesign other)
                => other?.PushBack != null && AuthoredTypedValues.Same(PushBackDesignDocument.FromDomain(PushBack), PushBackDesignDocument.FromDomain(other.PushBack));

            internal override string StructureNotice(LinkedRackDesign after) => PushBackStructureCounts.Notice(PushBack, after?.PushBack);

            internal override LinkedDraftEditor Edit(RackCatalog catalog, IReadOnlyDictionary<PropertyId, string> names, out string refused)
            {
                var draft = DraftIn(catalog);
                _draft = null; // it goes with its changes: whoever reads the design again loads it again
                if (draft == null)
                {
                    refused = _unread;
                    return null;
                }

                draft.NameLinks(PushBack, names);
                var structure = PushBack.Structure;
                refused = structure.HeaderConstruction != FrameConstruction.StructuralBolted && !string.IsNullOrWhiteSpace(structure.HeaderPostCatalogId)
                          && !Gives(PushBackLinkedProperties.Post) && !ChoiceCodes.Same(structure.HeaderPostCatalogId, draft.State.PostCatalogId)
                    ? MissingPostText(structure.HeaderPostCatalogId) : null;
                return refused == null ? draft : null;
            }

            // Null, with the reason, for a design its editor cannot read: one rack of the drawing must not stop the reading of the others.
            private PushBackDraftEditor DraftIn(RackCatalog catalog)
            {
                if (_draft?.Catalog == catalog) return _draft;
                _unread = null;
                try
                {
                    var draft = new PushBackDraftEditor(catalog);
                    draft.LoadToRead(PushBack); // whoever writes on it composes it whole afterwards (ComposeLinks)
                    return _draft = draft;
                }
                catch (Exception ex)
                {
                    _draft = null;
                    _unread = "el diseño del rack no se puede leer (" + RackReasonText.Of(ex).TrimEnd('.') + ")";
                    return null;
                }
            }
        }
    }
}
