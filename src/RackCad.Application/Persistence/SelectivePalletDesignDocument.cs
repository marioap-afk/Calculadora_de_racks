using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json;
using System.Text.Json.Serialization;
using RackCad.Application.BomItems;
using RackCad.Application.ProjectVariables;
using RackCad.Application.Systems.Selective;
using RackCad.Domain.RackFrames;
using RackCad.Domain.Systems.Selective;
using RackCad.Domain.Systems.Shared;

namespace RackCad.Application.Persistence
{
    /// <summary>
    /// Serializable snapshot of a pallet-driven selective design (the whole state of the advanced editor)
    /// plus its identity (<see cref="Id"/> + <see cref="Name"/>). This is what gets embedded in the drawing
    /// so a rack can be reopened and edited later. Round-trips through <see cref="SelectivePalletDesignStore"/>.
    /// </summary>
    public sealed class SelectivePalletDesignDocument
    {
        /// <summary>
        /// The LEGACY write line: what a design that was never bound to a project variable keeps writing, so
        /// the common case is not degraded and any earlier build still opens and edits it (I-47 D-07, F2).
        /// </summary>
        public const string CurrentSchemaVersion = "1.0";

        /// <summary>
        /// The line a design moves to the first time it carries a <see cref="PropertyValues"/> binding. An
        /// earlier build then REFUSES to open it, with the message <see cref="SchemaGuard"/> already ships --
        /// which is the point: it fails loudly instead of silently unbinding the rack and redrawing it with
        /// the frozen literal.
        /// </summary>
        public const string PromotedSchemaVersion = "2.0";

        /// <summary>
        /// The line a design moves to the first time it carries a structural bolted cabecera -- the rack default
        /// or any single one (ADR-0054). An earlier build REFUSES it with the same <see cref="SchemaGuard"/>
        /// message, instead of reading the cabeceras as formed.
        /// </summary>
        public const string StructuralSchemaVersion = StructuralSystemSchema.Version;

        /// <summary>
        /// The highest MAJOR this build READS. It is above the legacy line on purpose: without it
        /// <see cref="SchemaGuard"/> would reject the very documents this build just promoted. Reading and
        /// writing stop sharing a constant here, and that is deliberate rather than an oversight.
        /// </summary>
        public const int SupportedReadMajor = StructuralSystemSchema.Major;

        /// <summary>
        /// The stored version. It KEEPS its initializer, unlike
        /// <see cref="ProjectVariablesDocument.SchemaVersion"/>: C4.8-1 governs only the register, which is
        /// born in ID22A and always writes its version. This document is older than versioning, so a missing
        /// value here correctly means legacy.
        /// </summary>
        public string SchemaVersion { get; set; } = CurrentSchemaVersion;

        /// <summary>Stable identity of the rack (GUID string). Kept across edits; assigned by the caller.</summary>
        public string Id { get; set; }

        /// <summary>Client-facing name ("Rack A"); may be empty (an auto-name is used then).</summary>
        public string Name { get; set; }

        public string PostId { get; set; }
        public double PostPeralte { get; set; }
        public double PalletTolerance { get; set; }
        public double VerticalClearance { get; set; }
        public double FloorBeamRise { get; set; }
        public double PalletDepth { get; set; }

        /// <summary>Number of fondos (cabecera-lines in depth). Nullable so legacy documents (no field) load as a single fondo.</summary>
        public int? DepthCount { get; set; }

        /// <summary>Separations (in) between consecutive fondos, one per gap (DepthCount-1). Empty = defaults apply.</summary>
        public List<double> SeparatorLengths { get; set; } = new List<double>();

        /// <summary>Per-fondo pallet depth for fondos 1..N-1 (&lt;=0 = inherit fondo 0's PalletDepth). Empty = all share PalletDepth.</summary>
        public List<double> ExtraFondoDepths { get; set; } = new List<double>();

        /// <summary>Optional custom cabecera-depth per fondo (index k; &lt;=0 = derived by the rule). Empty = every fondo derived.</summary>
        public List<double> CabeceraFondoOverrides { get; set; } = new List<double>();

        public List<SelectiveBayDocument> Bays { get; set; } = new List<SelectiveBayDocument>();

        /// <summary>Per-fondo level matrices for fondos 1..N-1 (each a list of bays). Empty = every fondo shares fondo 0's <see cref="Bays"/>.</summary>
        public List<List<SelectiveBayDocument>> ExtraFondoBays { get; set; } = new List<List<SelectiveBayDocument>>();

        /// <summary>Per-post cabeceras of FONDO 0 (one per post; null = run default), each embedded as a frame
        /// document. This is the legacy field and keeps its legacy meaning exactly: a document written before I-43
        /// carries only this, and it describes fondo 0 alone.</summary>
        public List<RackFrameProjectDocument> PostCabeceras { get; set; } = new List<RackFrameProjectDocument>();

        /// <summary>
        /// The construction of every cabecera that has none of its own. ABSENT means formed, which is what every
        /// document before I-72 says; present, the document is on the structural line (ADR-0054).
        /// </summary>
        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        public FrameConstruction? HeaderConstruction { get; set; }

        /// <summary>
        /// Per-post cabeceras of the fondos AFTER fondo 0 (I-43): entry <c>k-1</c> is fondo <c>k</c>. NULLABLE and
        /// additive — a legacy document has no such field, which deserializes to null and means "every extra fondo is
        /// standard". That is precisely what those drawings showed, so nothing is migrated and no existing rack changes
        /// when it is reopened. Rows may be null, short, or hold nulls; all three mean "standard" at that post.
        /// </summary>
        public List<List<RackFrameProjectDocument>> ExtraFondoPostCabeceras { get; set; }

        /// <summary>Per-post PERALTE overrides (one per post; &lt;= 0 = inherit <see cref="PostPeralte"/>).</summary>
        public List<double> PostPeraltes { get; set; } = new List<double>();

        /// <summary>
        /// The «cabecera tipo» of I-75, ONLY READ: a drawing that has it opens with a template in its place, in the same posts
        /// (<see cref="SelectiveCabeceraTemplates.TakeLegacyType"/>), and the next write of the rack leaves it out.
        /// </summary>
        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        public SelectiveCabeceraTypeDocument CabeceraType { get; set; }

        /// <summary>
        /// I-76: the cabecera templates of the drawing this rack uses, its own copies. Additive and nullable: absent in a legacy document and
        /// not written while no post uses one, so a rack without templates keeps exactly the bytes it had.
        /// </summary>
        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        public List<DrawingCabeceraTemplateDocument> CabeceraTemplates { get; set; }

        /// <summary>I-76: the id of the template of every post: one row per fondo (fondo 0 included), one entry per post; null = calculated.</summary>
        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        public List<List<string>> PostCabeceraTemplates { get; set; }

        /// <summary>
        /// I-76: the frente and level templates of the drawing this rack uses, its own copies; where, the frentes and cells say
        /// (<see cref="SelectiveBayDocument.FrenteTemplateId"/>, <see cref="SelectiveCellDocument.NivelTemplateId"/>). Additive and nullable:
        /// not written while no frente or cell uses one, so a rack without them keeps exactly the bytes it had.
        /// </summary>
        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        public List<DrawingSystemTemplateDocument> SystemTemplates { get; set; }

        /// <summary>
        /// I-75: per-post extension of the front / back post above its cabecera (the railing post of a mezzanine), one per post;
        /// &lt;= 0 = none. Additive and nullable: absent in a legacy document (= no extension anywhere), and not written while
        /// no post has one, so a design without railing posts keeps exactly the bytes it had.
        /// </summary>
        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        public List<double> PostFrontExtensions { get; set; }

        /// <inheritdoc cref="PostFrontExtensions"/>
        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        public List<double> PostBackExtensions { get; set; }

        /// <summary>Drawing toggles. DrawBasePlate is nullable so legacy designs (no field) keep drawing the plate.</summary>
        public bool? DrawBasePlate { get; set; }
        public bool NumberFronts { get; set; }
        public bool NumberLevels { get; set; }
        public bool DrawRackName { get; set; }
        public bool DrawPallets { get; set; }

        /// <summary>Annotation text scale (1 = default). Nullable so legacy designs (no field) keep scale 1.</summary>
        public double? AnnotationScale { get; set; }

        /// <summary>Dimension detail (0=None..3=Detailed). Nullable so legacy designs (no field) keep dimensions off.</summary>
        public int? Dimensions { get; set; }

        /// <summary>
        /// I-50 (ADR-0035, C-06): en qué tipos de vista se dibujan las cotas. ADITIVO y ANULABLE: ausente o null es el
        /// legacy exacto y no se escribe, así que un rack que no la usa conserva su JSON byte a byte. Cualquier
        /// <c>int</c> (Int32) presente se conserva EXACTO en los dos sentidos: sin máscara, sin validar bits y sin
        /// convertirlo nunca en null.
        /// </summary>
        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        public int? DimensionViews { get; set; }

        /// <summary>Chosen AutoCAD dimension style name (null/empty = automatic).</summary>
        public string DimensionStyle { get; set; }

        /// <summary>Selected safety accessories (id + quantity). Null/empty for legacy designs (no field).</summary>
        public List<SafetySelectionDocument> SafetySelections { get; set; }

        /// <summary>
        /// The bindings of this rack: a PropertyId mapped to a TYPED reference. Null or empty for every
        /// design that was never bound, which is why it is absent from their JSON entirely.
        ///
        /// <para>
        /// It is a DECLARED field of the DTO, and that is a requirement rather than a style choice: the
        /// restamp of an independent copy re-serializes THROUGH this document, so anything it does not
        /// declare dies on the first RACKDUPLICAR. Surviving save-and-reopen would not be enough.
        /// </para>
        /// <para>
        /// The value is discriminated by its kind instead of being a bare id, which is what lets a future
        /// rack-to-rack reference arrive as one more case rather than changing the type of what is stored.
        /// </para>
        /// </summary>
        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        public Dictionary<string, SelectivePropertyValueDocument> PropertyValues { get; set; }

        /// <summary>
        /// The links of a TEMPLATE of the library (I-74 Lote 05, ADR-0057): by property token, the formula of each linked measure as it is
        /// typed, with the names of its variables (<c>=CLA</c>, <c>=CLA * 3.5</c>). Only «Guardar en biblioteca…» of the window writes it and
        /// only the opening of a template in the window reads it, typing each formula again in the drawing where it opens; the numbers beside
        /// it are the values in force, so a build that does not know it opens the template with them. It never reaches a drawing
        /// (<see cref="SelectivePalletDesignStore.Serialize"/> leaves it out), and it does not move the line of the schema: identities do not
        /// travel from one drawing to another, and a name is not a binding.
        /// </summary>
        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        public Dictionary<string, string> TemplateFormulas { get; set; }

        /// <summary>
        /// The calculated items of the BOM of this rack (I-77, ADR-0063): pieces that are counted and not drawn. They are of the rack and not of
        /// its design: nothing of the drawing reads them, and a rewrite of the design carries them (<see cref="WithDesign(SelectivePalletDesign)"/>).
        /// They do not move the line of the schema: a build that does not know them keeps them, draws the same rack and does not count them.
        /// </summary>
        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        public List<BomItemDocument> BomItems { get; set; }

        /// <summary>Whether this document is a template that carries the formulas of its links (I-74 Lote 05).</summary>
        [JsonIgnore]
        public bool HasTemplateFormulas => TemplateFormulas != null && TemplateFormulas.Count > 0;

        /// <summary>
        /// Whatever a later build of the same MAJOR wrote and this one does not understand.
        ///
        /// <para>
        /// It does NOT protect against builds compiled before I-47 -- nothing added today can -- and no claim
        /// here depends on that. What it does is let the authored carrier survive load, edit and save intact,
        /// which the multi-view authority comparison later relies on: a carrier that dropped unknown fields
        /// would make two sibling views look divergent when they are not.
        /// </para>
        /// </summary>
        [JsonExtensionData]
        public IDictionary<string, JsonElement> ExtensionData { get; set; }

        /// <summary>
        /// True when this document carries at least one binding. Evaluated on the document ABOUT TO BE
        /// WRITTEN, which is what makes binding-and-saving in one step promote the schema.
        ///
        /// <para>JsonIgnore is not decoration: this is DERIVED state, and a serializer that emitted it would
        /// write a redundant field into every stored rack -- one a later reader would have to decide whether
        /// to trust.</para>
        /// </summary>
        [JsonIgnore]
        public bool HasPropertyValues => PropertyValues != null && PropertyValues.Count > 0;

        /// <summary>
        /// Whether this document CARRIES a binding entry for the property — presence, and nothing else.
        ///
        /// <para>
        /// It deliberately does not look at the kind and does not parse the id, because "there is a binding
        /// here" and "I can interpret that binding" are DIFFERENT QUESTIONS, and answering the first with the
        /// second collapses PRESENT-BUT-UNINTERPRETABLE into UNBOUND. An entry written by a newer build would
        /// then read as no entry at all, and everything downstream would proceed as if the user had never
        /// bound the property.
        /// </para>
        /// <para>
        /// The key is compared exactly, so an entry for a different property — or the same token in another
        /// case — is not this property's binding.
        /// </para>
        /// </summary>
        public bool HasBindingEntry(PropertyId propertyId)
            => PropertyValues != null && PropertyValues.ContainsKey(propertyId.Value);

        /// <summary>
        /// Whether the property is governed by a variable THIS BUILD CAN RESOLVE. Not the same as
        /// <see cref="HasBindingEntry"/>, and the difference matters: use this one only where the answer
        /// needed is about resolution, never to decide whether a binding exists.
        /// </summary>
        public bool IsBound(PropertyId propertyId) => TryGetBinding(propertyId, out _);

        /// <summary>
        /// The variable that governs the property, when there is one this build understands. An entry with an
        /// unknown kind or an unreadable id answers FALSE here; deciding what THAT means is not this type's
        /// job, and treating it as "not bound" at a decision point would be the silent fallback the contract
        /// forbids — which is exactly why <see cref="HasBindingEntry"/> exists beside it.
        /// </summary>
        public bool TryGetBinding(PropertyId propertyId, out VariableId variableId)
        {
            variableId = default;

            if (PropertyValues == null ||
                !PropertyValues.TryGetValue(propertyId.Value, out var reference) ||
                reference == null ||
                !string.Equals(reference.Kind, SelectivePropertyValueDocument.ProjectVariableKind, StringComparison.Ordinal))
            {
                return false;
            }

            return VariableId.TryParse(reference.VariableId, out variableId);
        }

        public static SelectivePalletDesignDocument From(SelectivePalletDesign design, string id, string name)
        {
            if (design == null)
            {
                throw new ArgumentNullException(nameof(design));
            }

            var document = new SelectivePalletDesignDocument
            {
                Id = id,
                Name = name,
                PostId = design.PostId,
                PostPeralte = design.PostPeralte,
                HeaderConstruction = design.HeaderConstruction == FrameConstruction.Formed ? null : design.HeaderConstruction,
                PalletTolerance = design.PalletTolerance,
                VerticalClearance = design.VerticalClearance,
                FloorBeamRise = design.FloorBeamRise,
                PalletDepth = design.PalletDepth,
                DepthCount = design.DepthCount,
                SeparatorLengths = design.SeparatorLengths.ToList(),
                ExtraFondoDepths = design.ExtraFondoDepths.ToList(),
                CabeceraFondoOverrides = design.CabeceraFondoOverrides.ToList()
            };

            foreach (var bay in design.Bays)
            {
                document.Bays.Add(SelectiveBayDocument.From(bay));
            }

            foreach (var fondo in design.ExtraFondoBays)
            {
                var fondoDoc = new List<SelectiveBayDocument>();
                if (fondo != null)
                {
                    foreach (var bay in fondo)
                    {
                        fondoDoc.Add(SelectiveBayDocument.From(bay));
                    }
                }

                document.ExtraFondoBays.Add(fondoDoc);
            }

            foreach (var cabecera in design.PostCabeceras)
            {
                document.PostCabeceras.Add(cabecera == null ? null : RackFrameProjectDocument.FromConfiguration(cabecera));
            }

            // The extra fondos' rows are written ONLY when at least one of them carries something. Writing an empty
            // structure into every design would churn the JSON of every single-fondo rack for no information (I-43).
            if (design.ExtraFondoPostCabeceras.Any(row => row != null && row.Any(cabecera => cabecera != null)))
            {
                document.ExtraFondoPostCabeceras = new List<List<RackFrameProjectDocument>>();
                foreach (var row in design.ExtraFondoPostCabeceras)
                {
                    document.ExtraFondoPostCabeceras.Add(row == null
                        ? null
                        : row.Select(cabecera => cabecera == null ? null : RackFrameProjectDocument.FromConfiguration(cabecera)).ToList());
                }
            }

            document.PostPeraltes = design.PostPeraltes.ToList();
            WriteCabeceraTemplates(document, design);
            WriteSystemTemplates(document, design);
            document.PostFrontExtensions = design.PostFrontExtensions.Any(value => value > 0.0) ? design.PostFrontExtensions.ToList() : null;
            document.PostBackExtensions = design.PostBackExtensions.Any(value => value > 0.0) ? design.PostBackExtensions.ToList() : null;
            document.DrawBasePlate = design.DrawBasePlate;
            document.NumberFronts = design.NumberFronts;
            document.NumberLevels = design.NumberLevels;
            document.DrawRackName = design.DrawRackName;
            document.DrawPallets = design.DrawPallets;
            document.AnnotationScale = design.AnnotationScale;
            document.Dimensions = (int)design.Dimensions;
            document.DimensionViews = (int?)design.DimensionViews; // I-50 C-06: el int exacto; null no se escribe
            document.DimensionStyle = design.DimensionStyle;
            document.SafetySelections = design.SafetySelections
                .Where(s => s != null)
                .Select(SafetySelectionDocument.From)
                .ToList();

            // A document that carries a structural cabecera is BORN on its line, so reading it back in memory --
            // without a store in between -- already admits what it holds (ADR-0054).
            if (document.CarriesStructuralCabeceras())
            {
                document.SchemaVersion = StructuralSchemaVersion;
            }

            return document;
        }

        // I-76: only the templates some post uses, and only their posts: a post with its own custom cabecera names none.
        private static void WriteCabeceraTemplates(SelectivePalletDesignDocument document, SelectivePalletDesign design)
        {
            var used = new List<DrawingCabeceraTemplate>();
            var rows = new List<List<string>>();
            for (var k = 0; k < design.PostCabeceraTemplateIds.Count; k++)
            {
                var row = new List<string>();
                for (var post = 0; post < (design.PostCabeceraTemplateIds[k]?.Count ?? 0); post++)
                {
                    var template = SelectiveCabeceraTemplates.At(design, k, post);
                    row.Add(template?.Id.Trim());
                    if (template != null && !used.Contains(template)) used.Add(template);
                }

                rows.Add(row);
            }

            if (used.Count == 0) return;
            document.CabeceraTemplates = used.Select(DrawingCabeceraTemplateDocument.From).ToList();
            document.PostCabeceraTemplates = rows;
        }

        // I-76: only the frente and level templates some frente or cell really uses (SelectiveSystemTemplates.Places, the one rule: the link
        // holds while the content is the template's), and the id only there. A frente or cell whose link does not hold is written as its own.
        private static void WriteSystemTemplates(SelectivePalletDesignDocument document, SelectivePalletDesign design)
        {
            var places = SelectiveSystemTemplates.Places(design);
            if (places.Count == 0) return;
            foreach (var place in places)
            {
                var bays = place.Fondo == 0 || place.Fondo - 1 >= document.ExtraFondoBays.Count || document.ExtraFondoBays[place.Fondo - 1].Count == 0
                    ? document.Bays
                    : document.ExtraFondoBays[place.Fondo - 1];
                if (place.Front >= bays.Count) continue;
                var bay = bays[place.Front];
                if (place.Level is int level)
                {
                    if (level < bay.Levels.Count) bay.Levels[level].NivelTemplateId = place.Template.Id.Trim();
                }
                else
                {
                    bay.FrenteTemplateId = place.Template.Id.Trim();
                }
            }

            document.SystemTemplates = SelectiveSystemTemplates.Used(design).Select(DrawingSystemTemplateDocument.From).Where(t => t != null).ToList();
        }

        /// <summary>
        /// True when the rack is of structural bolted cabeceras (ADR-0054). The nested cabeceras are looked at too,
        /// so a document that mixes types -- which the read refuses (I-72 A-8) -- is never taken for a formed rack.
        /// A method, not a property: a property would be serialized.
        /// </summary>
        public bool CarriesStructuralCabeceras()
            => HeaderConstruction.HasValue || CustomCabeceras().Any(cabecera => cabecera.IsStructural());

        // The custom cabeceras of every post of every fondo: the entries that are there. I-75, I-76: the recipe of the cabecera tipo and of
        // every template is one more cabecera of the rack, of its type like the others.
        private IEnumerable<RackFrameProjectDocument> CustomCabeceras()
            => (PostCabeceras ?? Enumerable.Empty<RackFrameProjectDocument>())
                .Concat((ExtraFondoPostCabeceras ?? Enumerable.Empty<List<RackFrameProjectDocument>>())
                    .Where(row => row != null).SelectMany(row => row))
                .Concat(new[] { CabeceraType?.Cabecera })
                .Concat((CabeceraTemplates ?? Enumerable.Empty<DrawingCabeceraTemplateDocument>()).Select(template => template?.Cabecera))
                .Where(cabecera => cabecera != null);

        /// <summary>
        /// The AUTHORED CARRIER: produces the document to persist after an edit, keeping everything the
        /// design itself cannot carry.
        ///
        /// <para>
        /// It exists because From(design, id, name) builds a document out of the DOMAIN, and the domain has
        /// no version, no bindings and no unknown fields -- so the round trip document, domain, document
        /// destroys exactly the state that has to survive. Saving an existing rack UPDATES its authored
        /// document; it does not fabricate another.
        /// </para>
        /// <para>
        /// And the literal: while a property is bound, its authored literal is FROZEN AND INACTIVE. The value
        /// the user sees in the editor is the variable's, so copying it back would silently overwrite the
        /// intention the user typed before binding -- and that literal is the only honest thing left to use
        /// the day the reference has to be repaired.
        /// </para>
        /// <para>
        /// Freezing is decided by PRESENCE of the binding entry, not by whether this build can interpret it
        /// (<see cref="HasBindingEntry"/>, never <see cref="IsBound"/>). An entry with an unknown kind or an
        /// unreadable id is a binding this version does not understand -- it is NOT the absence of one -- and
        /// asking the interpreting question here would overwrite the frozen literal in precisely the case
        /// where something was already wrong, destroying the value the repair needs. Whether such an entry is
        /// an error is decided by the semantic layer, which already reports it as one; persisting faithfully
        /// and resolving correctly are separate responsibilities.
        /// </para>
        /// </summary>
        public SelectivePalletDesignDocument WithDesign(SelectivePalletDesign design)
            => WithDesign(design, null, null);

        /// <summary>
        /// The same carrier, carrying an identity the editor may have changed.
        ///
        /// <para>
        /// <paramref name="name"/> exists because the user can RENAME a rack while editing it, and the name
        /// belongs to the editor rather than to the carrier. A null argument keeps what this document already
        /// had, so the common case reads as "just update the design".
        /// </para>
        /// <para>
        /// The result is INDEPENDENT of this document (I-74, Proposal V5 §3 «Carrier aislado»): a new map of
        /// bindings with the same comparer and order, new entries with their unknown fields copied, and the root
        /// unknown fields copied. Only the bound <see cref="SelectivePropertyValueDocument.Expression"/> is shared,
        /// because it is immutable. Whoever changes the result -- the reconciler applies its final states on it --
        /// therefore cannot change the document that was read.
        /// </para>
        /// <para>
        /// The frozen literal is kept for EVERY descriptor of the catalogue whose entry is present, by presence
        /// (<see cref="HasBindingEntry"/>): the carrier names no property, so a property that joins the catalogue
        /// is frozen here by the mere fact of joining it.
        /// </para>
        /// </summary>
        public SelectivePalletDesignDocument WithDesign(SelectivePalletDesign design, string id, string name)
            => WithDesign(design, id, name, SelectiveLinkedContext.WithoutProducts);

        /// <summary>
        /// The same carrier with the context of the decision (I-74 Lote 03, Proposal V3 §2.3): its rows say where the frozen literal of
        /// each linked property lives.
        /// </summary>
        public SelectivePalletDesignDocument WithDesign(SelectivePalletDesign design, string id, string name, SelectiveLinkedContext context)
        {
            var next = From(design, id ?? Id, name ?? Name);

            // The stored line is kept, and a design that now carries a structural cabecera moves up with it: the
            // line is entered by content and never left (ADR-0054).
            next.SchemaVersion = next.CarriesStructuralCabeceras() && !StructuralSystemSchema.Admits(SchemaVersion)
                ? StructuralSchemaVersion
                : SchemaVersion;
            next.PropertyValues = CopyPropertyValues(PropertyValues);
            next.BomItems = BomItemDocument.Copy(BomItems);
            next.ExtensionData = CopyExtensionData(ExtensionData);

            foreach (var row in context.Properties.RowsFor(this))
            {
                // As it is stored, empty or out of its domain too. If one of the two lacks the element, there is nothing to freeze: the entry
                // stays, and the reconciler or the resolver says why it cannot.
                if (HasBindingEntry(row.PropertyId) && SelectiveLinkedValues.Value(row, this, context).HasValue)
                {
                    SelectiveLinkedValues.TryWrite(row, next, SelectiveLinkedValues.Raw(row, this, context), context, out _);
                }
            }

            return next;
        }

        // A new map with the same comparer, filled in the order of the original: a dictionary that was never
        // removed from enumerates in insertion order, so the copy enumerates like the original. An explicit null
        // entry stays null (presence still freezes, and the resolver classifies it).
        private static Dictionary<string, SelectivePropertyValueDocument> CopyPropertyValues(
            Dictionary<string, SelectivePropertyValueDocument> propertyValues)
        {
            if (propertyValues == null)
            {
                return null;
            }

            var copy = new Dictionary<string, SelectivePropertyValueDocument>(propertyValues.Comparer);
            foreach (var pair in propertyValues)
            {
                copy.Add(pair.Key, pair.Value == null
                    ? null
                    : new SelectivePropertyValueDocument
                    {
                        Kind = pair.Value.Kind,
                        VariableId = pair.Value.VariableId,
                        Expression = pair.Value.Expression, // immutable: shared, never copied
                        ExtensionData = CopyExtensionData(pair.Value.ExtensionData),
                    });
            }

            return copy;
        }

        // The unknown fields, in a new dictionary with the same order (and the same comparer when it has one). The
        // values are JsonElements of a parsed document, which nobody writes.
        internal static IDictionary<string, JsonElement> CopyExtensionData(IDictionary<string, JsonElement> extensionData)
        {
            if (extensionData == null)
            {
                return null;
            }

            var copy = extensionData is Dictionary<string, JsonElement> dictionary
                ? new Dictionary<string, JsonElement>(dictionary.Comparer)
                : new Dictionary<string, JsonElement>();
            foreach (var pair in extensionData)
            {
                copy.Add(pair.Key, pair.Value);
            }

            return copy;
        }

        public SelectivePalletDesign ToDomain()
        {
            var allowStructural = StructuralSystemSchema.Admits(SchemaVersion);
            StructuralSystemSchema.CheckConstruction(HeaderConstruction, allowStructural);
            StructuralSystemSchema.CheckOneType(HeaderConstruction, allowStructural, CustomCabeceras());
            var design = new SelectivePalletDesign
            {
                PostId = PostId,
                PostPeralte = PostPeralte,
                HeaderConstruction = HeaderConstruction ?? FrameConstruction.Formed,
                PalletTolerance = PalletTolerance,
                VerticalClearance = VerticalClearance,
                FloorBeamRise = FloorBeamRise,
                PalletDepth = PalletDepth > 0.0 ? PalletDepth : SelectiveRackDefaults.DefaultPalletDepth, // legacy docs had no fondo
                DepthCount = DepthCount.HasValue && DepthCount.Value > 0 ? DepthCount.Value : 1 // legacy docs = single fondo
            };

            foreach (var separator in SeparatorLengths ?? Enumerable.Empty<double>())
            {
                design.SeparatorLengths.Add(separator);
            }

            foreach (var fondoDepth in ExtraFondoDepths ?? Enumerable.Empty<double>())
            {
                design.ExtraFondoDepths.Add(fondoDepth);
            }

            foreach (var cabeceraOverride in CabeceraFondoOverrides ?? Enumerable.Empty<double>())
            {
                design.CabeceraFondoOverrides.Add(cabeceraOverride);
            }

            foreach (var bay in Bays ?? Enumerable.Empty<SelectiveBayDocument>())
            {
                design.Bays.Add(bay.ToDomain());
            }

            foreach (var fondo in ExtraFondoBays ?? Enumerable.Empty<List<SelectiveBayDocument>>())
            {
                var fondoDesign = new List<SelectiveBayDesign>();
                foreach (var bay in fondo ?? Enumerable.Empty<SelectiveBayDocument>())
                {
                    fondoDesign.Add(bay.ToDomain());
                }

                design.ExtraFondoBays.Add(fondoDesign);
            }

            foreach (var cabecera in PostCabeceras ?? Enumerable.Empty<RackFrameProjectDocument>())
            {
                design.PostCabeceras.Add(StructuralSystemSchema.ReadCabecera(cabecera, allowStructural));
            }

            // Absent field (a legacy document) = no extra rows at all = every fondo after 0 is standard. There is no
            // migration: propagating fondo 0's customs to the other fondos would change drawings that already exist.
            foreach (var row in ExtraFondoPostCabeceras ?? Enumerable.Empty<List<RackFrameProjectDocument>>())
            {
                design.ExtraFondoPostCabeceras.Add(row == null
                    ? new List<RackFrameConfiguration>()
                    : row.Select(cabecera => StructuralSystemSchema.ReadCabecera(cabecera, allowStructural)).ToList());
            }

            foreach (var peralte in PostPeraltes ?? Enumerable.Empty<double>())
            {
                design.PostPeraltes.Add(peralte);
            }

            if (CabeceraTemplates != null)
            {
                foreach (var template in CabeceraTemplates.Select(template => template?.ToDomain(allowStructural)).Where(template => template != null))
                    design.CabeceraTemplates.Add(template);
                foreach (var row in PostCabeceraTemplates ?? Enumerable.Empty<List<string>>())
                    design.PostCabeceraTemplateIds.Add(row?.ToList() ?? new List<string>());
            }
            else if (CabeceraType?.Cabecera != null)
            {
                SelectiveCabeceraTemplates.TakeLegacyType(design, CabeceraType.Name, StructuralSystemSchema.ReadCabecera(CabeceraType.Cabecera, allowStructural));
            }

            foreach (var template in (SystemTemplates ?? Enumerable.Empty<DrawingSystemTemplateDocument>()).Select(t => t?.ToDomain()).Where(t => t != null))
            {
                if (SelectiveSystemTemplates.Find(design.SystemTemplates, template.Id) == null) design.SystemTemplates.Add(template);
            }

            foreach (var extension in PostFrontExtensions ?? Enumerable.Empty<double>()) design.PostFrontExtensions.Add(extension);
            foreach (var extension in PostBackExtensions ?? Enumerable.Empty<double>()) design.PostBackExtensions.Add(extension);

            design.DrawBasePlate = DrawBasePlate ?? true; // legacy designs (no field) keep drawing the plate
            design.NumberFronts = NumberFronts;
            design.NumberLevels = NumberLevels;
            design.DrawRackName = DrawRackName;
            design.DrawPallets = DrawPallets;
            design.AnnotationScale = AnnotationScale.HasValue && AnnotationScale.Value > 0.0 ? AnnotationScale.Value : 1.0;
            design.Dimensions = ToDimensionDetail(Dimensions);
            design.DimensionViews = (DimensionViewVisibility?)DimensionViews; // I-50 C-06: cast crudo, sin máscara ni validación
            design.DimensionStyle = string.IsNullOrWhiteSpace(DimensionStyle) ? null : DimensionStyle.Trim();
            foreach (var safety in SafetySelections ?? Enumerable.Empty<SafetySelectionDocument>())
            {
                if (safety != null && !string.IsNullOrWhiteSpace(safety.ElementId))
                {
                    design.SafetySelections.Add(safety.ToDomain());
                }
            }

            return design;
        }

        /// <summary>Map the persisted int to <see cref="SafetySide"/>; null/out-of-range (legacy) defaults to Both.</summary>
        /// <summary>Map the persisted int to <see cref="DimensionDetail"/>, clamping out-of-range/legacy values to None.</summary>
        private static DimensionDetail ToDimensionDetail(int? value)
        {
            if (!value.HasValue) return DimensionDetail.None; // legacy docs (no field) draw no dimensions
            return value.Value >= (int)DimensionDetail.None && value.Value <= (int)DimensionDetail.Detailed
                ? (DimensionDetail)value.Value
                : DimensionDetail.None;
        }
    }

    /// <summary>One frente (bay) column: its "larguero a piso" flag, optional height override, medio-frente tramos, and level cells.</summary>
    public sealed class SelectiveBayDocument
    {
        public bool FloorBeam { get; set; }
        public double? HeightOverride { get; set; }

        /// <summary>
        /// This frente's own "elevacion de larguero a piso" (in), or null to inherit the run-wide
        /// <c>FloorBeamRise</c> (I-43, ID14). Additive and nullable: a document written before this field existed has
        /// no such property, deserializes to null, and therefore behaves exactly as it always did. <c>0.0</c> is a
        /// stored, explicit value and round-trips as itself, distinct from null — no migration, no schema bump.
        /// </summary>
        public double? FloorBeamRiseOverride { get; set; }

        /// <summary>"Medio frente" generalizado: N tramos (each length + loaded); the last length is calculated. Empty = full bay.</summary>
        public List<SelectiveSegmentDocument> Segments { get; set; } = new List<SelectiveSegmentDocument>();

        /// <summary>LEGACY (pre-N-way) single medio-frente length (in). Read-only fallback: when <see cref="Segments"/> is
        /// empty and this is &gt; 0, it maps to a loaded tramo + an empty calculated remainder. Newer docs use Segments.</summary>
        public double MedioFrenteLength { get; set; }

        public List<SelectiveCellDocument> Levels { get; set; } = new List<SelectiveCellDocument>();

        /// <summary>
        /// I-76: the frente template this frente uses. Written by the document of the rack only where the link holds; additive and nullable,
        /// absent in a legacy document and not written while null.
        /// </summary>
        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        public string FrenteTemplateId { get; set; }

        public static SelectiveBayDocument From(SelectiveBayDesign bay)
        {
            var document = new SelectiveBayDocument
            {
                FloorBeam = bay.FloorBeam,
                HeightOverride = bay.HeightOverride,
                FloorBeamRiseOverride = bay.FloorBeamRiseOverride
            };

            foreach (var segment in bay.Segments)
            {
                document.Segments.Add(new SelectiveSegmentDocument { Length = segment.Length, Loaded = segment.Loaded });
            }

            foreach (var cell in bay.Levels)
            {
                document.Levels.Add(SelectiveCellDocument.From(cell));
            }

            return document;
        }

        public SelectiveBayDesign ToDomain()
        {
            var bay = new SelectiveBayDesign
            {
                FloorBeam = FloorBeam,
                HeightOverride = HeightOverride,
                FloorBeamRiseOverride = FloorBeamRiseOverride,
                FrenteTemplateId = string.IsNullOrWhiteSpace(FrenteTemplateId) ? null : FrenteTemplateId.Trim()
            };

            if (Segments != null && Segments.Count > 0)
            {
                foreach (var segment in Segments)
                {
                    bay.Segments.Add(new SelectiveSegment { Length = segment.Length, Loaded = segment.Loaded });
                }
            }
            else if (MedioFrenteLength > 0.0)
            {
                // Legacy single medio frente: a custom LOADED tramo + an empty CALCULATED remainder (the classic ½frente).
                bay.Segments.Add(new SelectiveSegment { Length = MedioFrenteLength, Loaded = true });
                bay.Segments.Add(new SelectiveSegment { Length = 0.0, Loaded = false });
            }

            foreach (var cell in Levels ?? Enumerable.Empty<SelectiveCellDocument>())
            {
                bay.Levels.Add(cell.ToDomain());
            }

            return bay;
        }
    }

    /// <summary>One serialized medio-frente tramo: a larguero length + whether it carries largueros (the last tramo's length is calculated).</summary>
    public sealed class SelectiveSegmentDocument
    {
        public double Length { get; set; }
        public bool Loaded { get; set; } = true;
    }

    /// <summary>One selected safety accessory: its catalog id, quantity, the default side, and per-post side overrides.
    /// Side is nullable so legacy designs (no field) default to Both; PostSides is null/empty when there are none.</summary>
    public sealed class SafetySelectionDocument
    {
        public string ElementId { get; set; }
        public int Quantity { get; set; }
        public int? Side { get; set; }
        public List<PostSideDocument> PostSides { get; set; }

        /// <summary>TOPE-only: shared central tope vs one per fondo (nullable = legacy → shared), the SAQUE, whether it draws
        /// in the frontal, and the skipped cells.</summary>
        public bool? TopeShared { get; set; }
        public double? TopeSaque { get; set; }
        public bool? TopeFrontal { get; set; }
        public int? TopeFondo { get; set; }
        public List<GridCellDocument> TopeOffCells { get; set; }
        public double? DesviadorLongitud { get; set; }
        public double? DesviadorPrimerNivelAltura { get; set; }
        public List<GridCellDocument> DesviadorOffCells { get; set; }
        public List<PostDefenseDocument> DefensaPosts { get; set; }
        public List<GridCellDocument> GuiaEntradaOffCells { get; set; }
        public bool? ParrillaFrontal { get; set; }
        public bool? ParrillaLateral { get; set; }
        public double? ParrillaFrente { get; set; }
        public int? ParrillaCantidad { get; set; }
        public List<GridCellDocument> ParrillaOffCells { get; set; }

        /// <summary>
        /// I-42 (S1B) — BOTA: la colocacion general elegida (nulo = la resuelve el sistema) y los postes con
        /// decision propia. Aditivo: un documento anterior no los trae y se lee por su <see cref="Side"/> historico,
        /// cuya intencion es la misma (Izquierda = entrada/salida, Derecha = posterior).
        /// </summary>
        public int? BotaPlacement { get; set; }

        public List<BootPostDocument> BotaPosts { get; set; }

        /// <summary>
        /// I-72 A-12 — BOTA de los postes INTERMEDIOS de un medio frente del Selectivo: los que tienen decision propia,
        /// por fondo, frente y orden dentro del frente. Aditivo y nulo por omision: un documento anterior no lo trae, y
        /// entonces cada poste intermedio lleva la regla general del rack. Solo se escribe cuando hay alguno, asi que el
        /// documento de un rack sin ninguno —y el de todo Dinamico y Push Back, que comparten esta forma— es el de antes
        /// byte a byte.
        /// </summary>
        [System.Text.Json.Serialization.JsonIgnore(Condition = System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingNull)]
        public List<BootIntermediateDocument> BotaIntermediatePosts { get; set; }

        /// <summary>
        /// I-42 (S1E) — BOTA del LADO B de un rack compuesto: su propia colocacion general y sus propios postes.
        /// Aditivo y nulo por omision: un documento anterior no los trae, y entonces su unica configuracion se lee
        /// como la del lado A —que es como se dibujaba— y el lado B no pide nada.
        /// </summary>
        public int? BotaBPlacement { get; set; }

        public List<BootPostDocument> BotaBPosts { get; set; }

        /// <summary>
        /// I-42 (S1E) — true cuando este documento declara las botas POR LADO. Ausente = documento anterior, cuya
        /// unica configuracion se lee como la del lado A y deja el lado B sin pedir nada, que es como se dibujaba.
        /// </summary>
        public bool? BotaSidesDeclared { get; set; }

        /// <summary>
        /// I-42 (S1G) — el TIPO de pieza de cada lado. Ausente = ese lado nunca lo eligio y hereda el del documento
        /// (<see cref="ElementId"/>), que es como se guardaba antes: un documento anterior abre con la misma pieza
        /// en los dos lados y dibuja exactamente lo que dibujaba.
        /// </summary>
        public string BotaPieceId { get; set; }

        public string BotaBPieceId { get; set; }

        /// <summary>
        /// I-42 (A1/B1) — el lado que el USUARIO eligio, antes de que la restriccion de extremo de un sistema lo
        /// colapse. Ausente = documento anterior, que se lee por <see cref="Side"/> como siempre.
        ///
        /// <para>
        /// Sin el, un rack compuesto guardado SIN abrir «Elementos de seguridad» persistia el lado ya colapsado
        /// —«Izquierda»— y al reabrirlo parecia un documento antiguo con una decision global explicita: el lado B
        /// perdia su configuracion automatica y sus botas desaparecian del dibujo y del BOM.
        /// </para>
        /// </summary>
        public int? AuthoredSide { get; set; }

        /// <summary>
        /// I-42 (A1/H8) — los postes cuya entrada en <see cref="PostSides"/> la escribio una regla DERIVADA (los
        /// pasillos de carga que el rack tiene ahora), con el valor que el usuario tenia ahi. No se persiste el
        /// derivado: se persiste lo que el usuario habia decidido, para que degradar un compuesto a un solo sentido
        /// no deje un lado rancio que mueva el desviador al extremo alto.
        /// </summary>
        public List<PostSideDocument> DerivedAisles { get; set; }

        /// <summary>
        /// I-64, cuarta tanda (decision of the Owner, 2026-11-26) — DESVIADOR: its off cells are read by POST, so the last post of a
        /// Dinámico governs its own desviador. Written only when true: absent = every older document, which keeps the historic reading
        /// (the last post reads the column of the post before it) and draws what it drew. The era discriminant, as <see cref="BotaSidesDeclared"/>.
        /// </summary>
        [System.Text.Json.Serialization.JsonIgnore(Condition = System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingNull)]
        public bool? DesviadorCellsByPost { get; set; }

        /// <summary>
        /// I-73: the face of the rack that carries the tope of a Selectivo (1 = left, 2 = right, 3 = both, only with one fondo). Written
        /// only when there is a face: absent = every older document and every Dinámico or Push Back, which keep the rule of before.
        /// </summary>
        [System.Text.Json.Serialization.JsonIgnore(Condition = System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingNull)]
        public int? TopeFace { get; set; }

        /// <summary>Shared explicit mapping used by every rack system that composes the safety subsystem. The wire
        /// format is a FLAT record (unchanged, and shared with the dynamic path); each family flattens its own DTO
        /// (I-22, E7 — <see cref="TopeSelectionDocument"/> and siblings) into these flat properties and reads it back
        /// out, so on-disk names, nullability, effective order and legacy fallbacks are byte-for-byte the prior wire.</summary>
        public static SafetySelectionDocument From(SelectiveSafetySelection selection)
        {
            var document = new SafetySelectionDocument
            {
                ElementId = selection.ElementId,
                Quantity = selection.Quantity,
                Side = (int)selection.Side,
                AuthoredSide = selection.AuthoredSide.HasValue ? (int)selection.AuthoredSide.Value : (int?)null,
                PostSides = AuthoredPostSides(selection)
            };

            TopeSelectionDocument.From(selection.Tope).WriteInto(document);
            DesviadorSelectionDocument.From(selection.Desviador).WriteInto(document);
            DefensaSelectionDocument.From(selection.Defensa).WriteInto(document);
            GuiaSelectionDocument.From(selection.Guia).WriteInto(document);
            ParrillaSelectionDocument.From(selection.Parrilla).WriteInto(document);
            document.BotaPlacement = selection.Bota.Placement.HasValue ? (int)selection.Bota.Placement.Value : (int?)null;
            document.BotaPosts = BootPosts(selection.Bota);
            document.BotaIntermediatePosts = BootIntermediatePosts(selection.Bota);
            document.BotaBPlacement = selection.BotaB.Placement.HasValue
                ? (int)selection.BotaB.Placement.Value
                : (int?)null;
            document.BotaBPosts = BootPosts(selection.BotaB);
            document.BotaSidesDeclared = selection.BootSidesDeclared ? true : (bool?)null;
            document.BotaPieceId = selection.Bota.PieceId;
            document.BotaBPieceId = selection.BotaB.PieceId;
            return document;
        }

        /// <summary>
        /// La matriz por poste TAL Y COMO EL USUARIO LA DEJO: las entradas que una regla derivada escribio se
        /// devuelven a su valor autorado, y las que esa regla creo no se guardan.
        /// </summary>
        private static List<PostSideDocument> AuthoredPostSides(SelectiveSafetySelection selection)
        {
            var derived = selection.DerivedAisles.Where(entry => entry != null).ToList();
            var result = new List<PostSideDocument>();
            foreach (var post in selection.PostSides.Where(entry => entry != null))
            {
                var overwritten = derived.FirstOrDefault(entry => entry.PostIndex == post.PostIndex);
                if (overwritten == null)
                {
                    result.Add(new PostSideDocument { PostIndex = post.PostIndex, Side = (int)post.Side });
                    continue;
                }

                if (overwritten.Authored.HasValue)
                {
                    result.Add(new PostSideDocument
                    {
                        PostIndex = post.PostIndex,
                        Side = (int)overwritten.Authored.Value,
                    });
                }
            }

            return result;
        }

        /// <summary>Los postes con decision propia de un lado, o NULL cuando no hay ninguno.</summary>
        private static List<BootPostDocument> BootPosts(SelectiveBotaConfig config)
            => config == null || config.Posts.Count == 0
                ? null
                : config.Posts.Where(post => post != null)
                    .Select(post => new BootPostDocument { PostIndex = post.PostIndex, Placement = (int)post.Placement })
                    .ToList();

        /// <summary>I-72 A-12 — los postes intermedios con decision propia, o NULL cuando no hay ninguno.</summary>
        private static List<BootIntermediateDocument> BootIntermediatePosts(SelectiveBotaConfig config)
            => config == null || config.IntermediatePosts.Count == 0
                ? null
                : config.IntermediatePosts.Where(post => post != null)
                    .Select(post => new BootIntermediateDocument
                    {
                        Fondo = post.Fondo, Front = post.Front, Boundary = post.Boundary, Placement = (int)post.Placement,
                    })
                    .ToList();

        /// <summary>Version-tolerant domain mapping. Each family reconstructs its own config subtype from its DTO, with
        /// the exact legacy fallback for a missing field (I-22, E7).</summary>
        public SelectiveSafetySelection ToDomain()
        {
            var selection = new SelectiveSafetySelection
            {
                ElementId = ElementId,
                Quantity = Quantity,
                Side = SafetyDocumentMapping.ToSafetySide(Side),
                AuthoredSide = AuthoredSide.HasValue
                    ? SafetyDocumentMapping.ToSafetySide(AuthoredSide.Value)
                    : (SafetySide?)null,
                Tope = TopeSelectionDocument.ReadFrom(this).ToDomain(),
                Desviador = DesviadorSelectionDocument.ReadFrom(this).ToDomain(),
                Defensa = DefensaSelectionDocument.ReadFrom(this).ToDomain(),
                Guia = GuiaSelectionDocument.ReadFrom(this).ToDomain(),
                Parrilla = ParrillaSelectionDocument.ReadFrom(this).ToDomain()
            };

            foreach (var post in PostSides ?? Enumerable.Empty<PostSideDocument>())
            {
                if (post != null && post.PostIndex >= 0)
                {
                    selection.PostSides.Add(new SafetyPostSide { PostIndex = post.PostIndex, Side = SafetyDocumentMapping.ToSafetySide(post.Side) });
                }
            }

            // I-42 (S1B): la colocacion de la bota. Ausente = documento anterior, que se lee por su lado historico.
            if (BotaPlacement.HasValue && Enum.IsDefined(typeof(BootPlacement), BotaPlacement.Value))
            {
                selection.Bota.Placement = (BootPlacement)BotaPlacement.Value;
            }

            BootPostDocumentMapping.Read(BotaPosts, selection.Bota);
            BootPostDocumentMapping.ReadIntermediate(BotaIntermediatePosts, selection.Bota); // I-72 A-12; ausente = ninguno

            // I-42 (S1E): y la del lado B, si el documento la trae. Ausente = documento anterior a S1E.
            if (BotaBPlacement.HasValue && Enum.IsDefined(typeof(BootPlacement), BotaBPlacement.Value))
            {
                selection.BotaB.Placement = (BootPlacement)BotaBPlacement.Value;
            }

            BootPostDocumentMapping.Read(BotaBPosts, selection.BotaB);
            selection.BootSidesDeclared = BotaSidesDeclared ?? false;
            selection.Bota.PieceId = BotaPieceId;
            selection.BotaB.PieceId = BotaBPieceId;

            return selection;
        }

    }

    /// <summary>I-42 (S1B) — la colocacion de bota que UN poste declara por su cuenta.</summary>
    public static class BootPostDocumentMapping
    {
        /// <summary>Vuelca los postes de un lado en su configuracion, ignorando lo que no sea un valor valido.</summary>
        public static void Read(IEnumerable<BootPostDocument> posts, SelectiveBotaConfig config)
        {
            foreach (var post in posts ?? Enumerable.Empty<BootPostDocument>())
            {
                if (post != null && post.PostIndex >= 0 && Enum.IsDefined(typeof(BootPlacement), post.Placement))
                {
                    config.Posts.Add(new BootPostPlacement
                    {
                        PostIndex = post.PostIndex,
                        Placement = (BootPlacement)post.Placement,
                    });
                }
            }
        }

        /// <summary>
        /// I-72 A-12 — vuelca los postes intermedios con decision propia, ignorando lo que no nombre un poste (un fondo o
        /// un frente negativos, un orden menor que 1) o no sea una colocacion valida. De dos entradas para el mismo poste
        /// vale la primera, que es la que lee <see cref="SelectiveBotaConfig.AtIntermediate"/>.
        /// </summary>
        public static void ReadIntermediate(IEnumerable<BootIntermediateDocument> posts, SelectiveBotaConfig config)
        {
            foreach (var post in posts ?? Enumerable.Empty<BootIntermediateDocument>())
            {
                if (post == null || post.Fondo < 0 || post.Front < 0 || post.Boundary < 1
                    || !Enum.IsDefined(typeof(BootPlacement), post.Placement)
                    || config.AtIntermediate(post.Fondo, post.Front, post.Boundary).HasValue)
                {
                    continue;
                }

                config.IntermediatePosts.Add(new BootIntermediatePlacement
                {
                    Fondo = post.Fondo, Front = post.Front, Boundary = post.Boundary, Placement = (BootPlacement)post.Placement,
                });
            }
        }
    }

    public sealed class BootPostDocument
    {
        public int PostIndex { get; set; }

        public int Placement { get; set; }
    }

    /// <summary>I-72 A-12 — la colocacion de bota que UN poste intermedio de un medio frente declara por su cuenta.</summary>
    public sealed class BootIntermediateDocument
    {
        public int Fondo { get; set; }

        public int Front { get; set; }

        /// <summary>El orden del poste dentro de su frente, desde 1.</summary>
        public int Boundary { get; set; }

        public int Placement { get; set; }
    }

    /// <summary>A serialized (frente, level) cell — a tope cell that is turned off.</summary>
    public sealed class GridCellDocument
    {
        public int Frente { get; set; }
        public int Level { get; set; }
    }

    /// <summary>A per-post side override for a safety selection (post index → side int).</summary>
    public sealed class PostSideDocument
    {
        public int PostIndex { get; set; }
        public int? Side { get; set; }
    }

    /// <summary>A persisted per-post forklift-defense length; zero explicitly disables that post.</summary>
    public sealed class PostDefenseDocument
    {
        public int PostIndex { get; set; }
        public double? ExitLength { get; set; }
        public double? EntranceLength { get; set; }

        /// <summary>
        /// PB-010 (I-32) — this end follows the automatic 12"/36" rule instead of the stored length. NULL is the legacy
        /// value every earlier document carries and reads as FALSE (an explicit override), so a saved rack keeps the
        /// exact lengths it was saved with.
        /// </summary>
        public bool? ExitAuto { get; set; }

        /// <summary>PB-010 — same, for the other end. NULL reads as an explicit override (legacy).</summary>
        public bool? EntranceAuto { get; set; }
    }

    /// <summary>One matrix cell (a level of a frente): pallet, count, beam, and the optional manual overrides.</summary>
    public sealed class SelectiveCellDocument
    {
        public double Frente { get; set; }
        public double Alto { get; set; }
        public int PalletCount { get; set; }
        public string BeamId { get; set; }

        /// <summary>
        /// I-75: the back larguero when it differs from the front one. Additive and nullable: a document written before
        /// it has no such property and reads as null = "the same as the front", which is what those drawings showed. Not
        /// written while null, so a design without a back larguero keeps exactly the bytes it had.
        /// </summary>
        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        public string BackBeamId { get; set; }

        /// <summary>
        /// I-78: the sides that carry a larguero (<see cref="SelectiveBeamSides"/>: 1 = only the front, 2 = only the back). Additive and
        /// nullable like <see cref="BackBeamId"/>: null, and any number this build does not know, read as both sides, which is what every
        /// drawing before it shows; both is never written, so a design with both sides everywhere keeps exactly the bytes it had.
        /// </summary>
        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        public int? BeamSides { get; set; }

        /// <summary>
        /// ID2: the drawing leaves this cell without its pallets (<see cref="SelectiveCell.HidePallets"/>). Additive and nullable: null reads as
        /// false, which is what every drawing before it shows; false is never written, so a design with every pallet keeps the bytes it had.
        /// </summary>
        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        public bool? HidePallets { get; set; }

        public double BeamPeralte { get; set; }
        public double? BeamLengthOverride { get; set; }
        public double? ClearOverride { get; set; }

        /// <summary>I-76: the level template this cell uses; as <see cref="SelectiveBayDocument.FrenteTemplateId"/>.</summary>
        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        public string NivelTemplateId { get; set; }

        public static SelectiveCellDocument From(SelectiveCell cell)
        {
            return new SelectiveCellDocument
            {
                Frente = cell.Pallet?.Frente ?? 0.0,
                Alto = cell.Pallet?.Alto ?? 0.0,
                PalletCount = cell.PalletCount,
                BeamId = cell.BeamId,
                BackBeamId = string.IsNullOrWhiteSpace(cell.BackBeamId) ? null : cell.BackBeamId.Trim(),
                BeamSides = SelectiveBeamSidesRules.ToStored(cell.BeamSides),
                HidePallets = cell.HidePallets ? true : (bool?)null,
                BeamPeralte = cell.BeamPeralte,
                BeamLengthOverride = cell.BeamLengthOverride,
                ClearOverride = cell.ClearOverride
            };
        }

        public SelectiveCell ToDomain()
        {
            return new SelectiveCell
            {
                Pallet = new Tarima { Frente = Frente, Alto = Alto },
                PalletCount = PalletCount,
                BeamId = BeamId,
                BackBeamId = string.IsNullOrWhiteSpace(BackBeamId) ? null : BackBeamId.Trim(),
                BeamSides = SelectiveBeamSidesRules.FromStored(BeamSides),
                HidePallets = HidePallets ?? false,
                BeamPeralte = BeamPeralte,
                BeamLengthOverride = BeamLengthOverride,
                ClearOverride = ClearOverride,
                NivelTemplateId = string.IsNullOrWhiteSpace(NivelTemplateId) ? null : NivelTemplateId.Trim()
            };
        }
    }

    /// <summary>The «cabecera tipo» of a Selectivo as I-75 persisted it: its name and its recipe. Only read (I-76).</summary>
    public sealed class SelectiveCabeceraTypeDocument
    {
        public string Name { get; set; }

        public RackFrameProjectDocument Cabecera { get; set; }
    }
}
