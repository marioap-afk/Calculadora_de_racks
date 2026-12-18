using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json;
using System.Text.Json.Serialization;
using System.Text.Json.Serialization.Metadata;
using RackCad.Application.BomItems;
using RackCad.Application.ProjectVariables;
using RackCad.Application.RackFrames;
using RackCad.Application.Systems.Shared;
using RackCad.Domain.Systems.Shared;

namespace RackCad.Application.Persistence
{
    /// <summary>
    /// Saves and loads a project that can be any registered rack system, using a top-level <c>Kind</c> discriminator. The
    /// per-kind write / build / validate logic lives in the <see cref="SystemRegistry"/> descriptors, not in a switch here
    /// (initiative I-08). Backward compatible: a legacy file with no <c>kind</c> (a bare header, schema 1.0) loads as a
    /// selective project, and a wrapper whose <c>Kind</c> is not a registered system (e.g. an undefined enum number)
    /// falls back to the historical header/Selective path. Derived header members are rebuilt on load.
    /// </summary>
    public sealed class RackProjectStore
    {
        public const string FileExtension = ".rackcad.json";

        private static readonly JsonSerializerOptions SerializerOptions = CreateOptions();

        private readonly BracingPanelMemberBuilder builder = new BracingPanelMemberBuilder();
        private readonly SystemRegistry registry;

        public RackProjectStore()
            : this(SystemRegistry.Default)
        {
        }

        /// <summary>
        /// Uses <paramref name="registry"/> for per-kind dispatch. Production uses <see cref="SystemRegistry.Default"/>;
        /// the overload is a seam that lets a test prove dispatch is registry-driven (there is no hard-coded kind switch).
        /// </summary>
        public RackProjectStore(SystemRegistry registry)
        {
            this.registry = registry ?? throw new ArgumentNullException(nameof(registry));
        }

        public string Serialize(RackProject project)
        {
            var document = Write(project);
            // I-77-L02: an item written with the names of its variables is of a file of the library, and a rack of a drawing never keeps it.
            document.BomItems = BomItemDocument.Copy(project.BomItems.Where(item => item.Quantity != null || item.Formula == null));
            return JsonSerializer.Serialize(document, SerializerOptions);
        }

        private RackProjectDocument Write(RackProject project)
        {
            if (project == null)
            {
                throw new ArgumentNullException(nameof(project));
            }

            var document = new RackProjectDocument { Kind = project.Kind };

            // The kind's descriptor writes its own payload; a kind with no payload present — and any unregistered kind —
            // falls back to the historical bare-header path, re-stamping Kind = Selective.
            if (!(registry.TryGet(project.Kind, out var descriptor) && descriptor.TryWritePayload(project, document)))
            {
                document.Kind = RackSystemKind.Selective;
                var header = project.Header == null ? null : RackFrameProjectDocument.FromLooseConfiguration(project.Header);

                // A structural bolted cabecera travels in its OWN slot and leaves Header out (ADR-0053).
                if (header != null && header.IsStructural())
                {
                    document.StructuralHeader = header;
                }
                else
                {
                    document.Header = header;
                }
            }

            PreserveUnknownMetadata(document, project.SourceDocument);

            // The wrapper answers for a Dinámico and a Push Back, which have no version that an earlier build checks:
            // with structural cabeceras it moves to their line, and it never comes back (ADR-0054).
            // With a field governed by a variable it moves to the line of the links (ADR-0064), with the same rule.
            document.SchemaVersion = LinkedSystemSchema.ResolveWrapperWriteVersion(
                project.SourceDocument?.SchemaVersion, CarriesStructuralCabeceras(document),
                document.DynamicSystem?.CarriesLinks() == true || document.PushBack?.CarriesLinks() == true || document.Cantilever?.CarriesLinks() == true
                || document.PickTower?.CarriesLinks() == true || (document.Header ?? document.StructuralHeader)?.CarriesLinks() == true);
            return document;
        }

        /// <summary>
        /// The cabeceras the WRAPPER answers for. A Selectivo has its own version and moves it itself; the loose
        /// structural cabecera keeps its slot and no version changes for it (ADR-0053, decision 4).
        /// </summary>
        private static bool CarriesStructuralCabeceras(RackProjectDocument document)
            => document?.DynamicSystem?.CarriesStructuralCabeceras() == true
               || document?.PushBack?.Structure?.CarriesStructuralCabeceras() == true;

        /// <summary>
        /// A design FILE is the design library, and the classic editors open it too. They know no structural
        /// cabecera, so a rack that carries one is neither saved there nor loaded from there (ADR-0054).
        /// </summary>
        private static void RefuseStructuralInTheLibrary(RackProjectDocument document)
        {
            if (CarriesStructuralCabeceras(document) || document?.SelectiveRack?.CarriesStructuralCabeceras() == true)
            {
                throw new InvalidOperationException(StructuralSystemSchema.LibraryRejection);
            }
        }

        /// <summary>
        /// The variables are of the drawing and a design file is not: a Dinámico, a Push Back or a Cantilever is saved with the numbers in force, without its links and on
        /// the line of a design that has none (I-74 Lote 15, ADR-0064), as <c>SelectiveLibraryExport</c> does with a Selectivo. The formulas of
        /// its links go beside the numbers, by the names of their variables (Lote 16, ADR-0057): an earlier build does not see them.
        /// </summary>
        private static void LeaveLinksInTheDrawing(RackProjectDocument document, RackProjectDocument source, IReadOnlyDictionary<string, string> formulas)
        {
            var typed = formulas == null || formulas.Count == 0 ? null : new Dictionary<string, string>(formulas, StringComparer.Ordinal);
            if (document.FlowBed is { } bed)
            {
                // A cama has a version of its own, and it is the one that says it has links (I-74 Lote 20).
                bed.PropertyValues = null;
                bed.TemplateFormulas = typed;
                var stored = source?.FlowBed?.SchemaVersion;
                bed.SchemaVersion = FlowBedDocument.ResolveWriteVersion(
                    SchemaVersionPolicy.MajorOf(stored) == SchemaVersionPolicy.MajorOf(FlowBedDocument.LinkedSchemaVersion) ? null : stored, carriesLinks: false);
                return;
            }

            var cabecera = document.Header ?? document.StructuralHeader;
            if (document.DynamicSystem == null && document.PushBack == null && document.Cantilever == null && cabecera == null) return;
            if (document.DynamicSystem is { } dynamic)
            {
                dynamic.PropertyValues = null;
                dynamic.TemplateFormulas = typed;
            }
            else if (document.PushBack is { } pushBack)
            {
                pushBack.PropertyValues = null;
                pushBack.TemplateFormulas = typed;
            }
            else if (document.Cantilever is { } cantilever)
            {
                cantilever.PropertyValues = null;
                cantilever.TemplateFormulas = CantileverLinkedProperties.LeaveWaitingStops(cantilever.Line, typed);
            }
            else
            {
                cabecera.PropertyValues = null;
                cabecera.TemplateFormulas = typed;
            }

            document.SchemaVersion = LinkedSystemSchema.ResolveWrapperWriteVersion(
                SchemaVersionPolicy.MajorOf(source?.SchemaVersion) == LinkedSystemSchema.Major ? null : source?.SchemaVersion, CarriesStructuralCabeceras(document), false);
        }

        /// <summary>
        /// Carry the JSON fields this build does not know about from the loaded <paramref name="source"/> onto the freshly
        /// written <paramref name="document"/> (I-11 D3). Only UNKNOWN keys move: wrapper-level extension data, plus the
        /// extension data of the two I-11 payloads (FlowBed / Larguero) and of the Dinámico (ADR-0064) when the active payload matches. Known payload slots
        /// are typed properties, never extension data, so an inactive known payload is never resurrected; the fresh
        /// document's own known fields (just written from the possibly-edited model) always win.
        /// </summary>
        private static void PreserveUnknownMetadata(RackProjectDocument document, RackProjectDocument source)
        {
            if (source == null)
            {
                return;
            }

            // Preserve the wrapper's unknown fields. Its schema version is resolved by the caller, which never
            // DOWNGRADES a newer same-major minor a future build wrote (I-11). The known payload slots are typed
            // properties (never extension data), so this never resurrects an inactive known payload.
            document.ExtensionData = source.ExtensionData;

            if (document.FlowBed != null && source.FlowBed != null)
            {
                document.FlowBed.SchemaVersion = FlowBedDocument.ResolveWriteVersion(source.FlowBed.SchemaVersion, document.FlowBed.CarriesLinks());
                document.FlowBed.ExtensionData = source.FlowBed.ExtensionData;
            }

            if (document.Larguero != null && source.Larguero != null)
            {
                document.Larguero.SchemaVersion = SchemaVersionPolicy.ResolveWriteVersion(source.Larguero.SchemaVersion, LargueroDocument.CurrentSchemaVersion);
                document.Larguero.ExtensionData = source.Larguero.ExtensionData;
            }

            // ADR-0064 §3: the Dinámico also keeps what it does not know. It has no version of its own: its wrapper answers for it.
            if (document.DynamicSystem != null && source.DynamicSystem != null)
            {
                document.DynamicSystem.ExtensionData = source.DynamicSystem.ExtensionData;
            }
        }

        public RackProject Deserialize(string json)
        {
            if (string.IsNullOrWhiteSpace(json))
            {
                throw new InvalidOperationException("El proyecto esta vacio.");
            }

            bool isWrapper;

            try
            {
                using var probe = JsonDocument.Parse(json);
                isWrapper = LooksLikeWrapper(probe.RootElement);
            }
            catch (JsonException ex)
            {
                throw new InvalidOperationException("El proyecto no es un JSON valido: " + ex.Message, ex);
            }

            return isWrapper ? DeserializeWrapper(json) : DeserializeLegacyHeader(json);
        }

        /// <summary>
        /// The LOOSE-CABECERA read (ADR-0053, decision 4): everything <see cref="Deserialize"/> reads, plus a structural
        /// bolted cabecera. Only what works on a standalone cabecera calls it — the RackCad window, the cabecera kind
        /// (BOM and re-stamp), its drawing, the preflight of its inner sources and the project population reader.
        /// Slot and field must agree: a <c>StructuralHeader</c> that is not structural, a <c>Header</c> that is, or a
        /// wrapper carrying both, are refused.
        /// </summary>
        public RackProject DeserializeLooseCabecera(string json)
        {
            if (string.IsNullOrWhiteSpace(json))
            {
                throw new InvalidOperationException("El proyecto esta vacio.");
            }

            bool isWrapper;

            try
            {
                using var probe = JsonDocument.Parse(json);
                isWrapper = LooksLikeWrapper(probe.RootElement);
            }
            catch (JsonException ex)
            {
                throw new InvalidOperationException("El proyecto no es un JSON valido: " + ex.Message, ex);
            }

            if (!isWrapper)
            {
                return RackProject.ForSelective(new RackFrameProjectStore().DeserializeLoose(json));
            }

            RackProjectDocument document;

            try
            {
                document = JsonSerializer.Deserialize<RackProjectDocument>(json, SerializerOptions);
            }
            catch (JsonException ex)
            {
                throw new InvalidOperationException("El proyecto no es un JSON valido: " + ex.Message, ex);
            }

            if (document?.StructuralHeader == null)
            {
                // No structural slot: exactly the default read, which also refuses a Header that says it is structural.
                return DeserializeWrapper(json);
            }

            SchemaGuard.CheckReadable(document.SchemaVersion, RackProjectDocument.LinkedSchemaVersion, "El proyecto");
            SchemaGuard.CheckReadable(document.StructuralHeader.SchemaVersion, RackFrameProjectDocument.CurrentSchemaVersion, "La cabecera");

            if (document.Header != null || document.Kind != RackSystemKind.Selective || !document.StructuralHeader.IsStructural())
            {
                throw new InvalidOperationException(
                    "El proyecto mezcla una cabecera estructural con otro contenido, o su ranura y su construcción no coinciden.");
            }

            var header = document.StructuralHeader.ToLooseCabeceraConfiguration();
            if (!RackDesignValidation.IsUsableHeader(header))
            {
                throw Degenerate("la cabecera");
            }

            builder.RefreshPhysicalModel(header);
            var project = RackProject.ForSelective(header);
            project.SourceDocument = document;
            return project;
        }

        /// <summary>True only for a design that the default read refuses BECAUSE it is a loose structural cabecera.</summary>
        private bool TryDeserializeStructuralCabecera(string json, out RackProject project)
        {
            project = null;

            try
            {
                var loose = DeserializeLooseCabecera(json);
                if (loose?.Header == null || loose.Header.Construction != RackCad.Domain.RackFrames.FrameConstruction.StructuralBolted)
                {
                    return false;
                }

                project = loose;
                return true;
            }
            catch (Exception)
            {
                return false;
            }
        }

        /// <summary>
        /// Try to deserialize a persisted design into a project (e.g. the inner <c>Design</c> a drawing block carries for
        /// its dynamic/cabecera view). Returns false, <paramref name="project"/> null, on any failure.
        /// <paramref name="incompatibleMajor"/> is true ONLY when the failure is a higher wrapper/header MAJOR this build
        /// cannot read — so a caller re-stamping a sibling block can avoid HIDING that incompatibility behind a fallback
        /// (I-11); a benign failure (malformed/legacy/empty) leaves it false.
        /// </summary>
        public bool TryDeserialize(string json, out RackProject project, out bool incompatibleMajor)
        {
            project = null;
            incompatibleMajor = false;
            if (string.IsNullOrWhiteSpace(json))
            {
                return false;
            }

            try
            {
                project = Deserialize(json);
                return true;
            }
            catch (Exception)
            {
                // Any read failure yields false (matching the "on any failure" contract) so a corrupt sibling inner
                // design never escapes the caller's redraw. incompatibleMajor is derived from the readability gate.
                incompatibleMajor = !IsReadable(json);
                return false;
            }
        }

        /// <summary>
        /// True unless the JSON declares a wrapper/header schema MAJOR higher than this build writes — the non-throwing
        /// readability gate that mirrors the store's own wrapper-vs-header decision (a <c>kind</c> property = wrapper,
        /// schema 2.x; otherwise a bare header, schema 1.x). Missing/malformed/legacy versions read as readable.
        /// </summary>
        public bool IsReadable(string json)
        {
            if (string.IsNullOrWhiteSpace(json))
            {
                return true;
            }

            try
            {
                using var probe = JsonDocument.Parse(json);
                var root = probe.RootElement;
                if (root.ValueKind != JsonValueKind.Object)
                {
                    return true;
                }

                string version = null;
                var isWrapper = false;
                foreach (var property in root.EnumerateObject())
                {
                    if (string.Equals(property.Name, "kind", StringComparison.OrdinalIgnoreCase))
                    {
                        isWrapper = true;
                    }
                    else if (string.Equals(property.Name, "schemaVersion", StringComparison.OrdinalIgnoreCase)
                        && property.Value.ValueKind == JsonValueKind.String)
                    {
                        version = property.Value.GetString();
                    }
                }

                var current = isWrapper
                    ? RackProjectDocument.LinkedSchemaVersion
                    : RackFrameProjectDocument.CurrentSchemaVersion;
                return SchemaVersionPolicy.IsReadable(version, current);
            }
            catch (JsonException)
            {
                return true; // malformed → benign, not a MAJOR incompatibility
            }
        }

        /// <summary>
        /// Resolve the source project a view-block carries in its inner <c>Design</c> for a redraw that must preserve that
        /// block's metadata (I-11), as a DISCRIMINATED result so the caller can PREFLIGHT every linked view and abort the
        /// whole edit without overwriting anything:
        /// <list type="bullet">
        /// <item>readable and matching <paramref name="expectedKind"/> =&gt; <see cref="InnerSourceOutcome.Success"/>;</item>
        /// <item>readable but a DIFFERENT kind =&gt; <see cref="InnerSourceOutcome.WrongKind"/> (blocking);</item>
        /// <item>a higher schema MAJOR =&gt; <see cref="InnerSourceOutcome.IncompatibleMajor"/> (blocking — never downgraded);</item>
        /// <item>a benign failure (missing/malformed/legacy) =&gt; <see cref="InnerSourceOutcome.BenignFallback"/> to
        /// <paramref name="initiating"/>.</item>
        /// </list>
        /// </summary>
        public InnerSourceResolution ResolveInnerSource(string designJson, RackSystemKind expectedKind, RackProject initiating)
        {
            // A loose structural cabecera is refused by the default read, but it IS a readable design of the cabecera
            // kind: for a cabecera it is the source, and for any other kind it blocks as a wrong kind instead of
            // slipping into the benign fallback (ADR-0053).
            if (TryDeserialize(designJson, out var source, out var incompatibleMajor)
                || TryDeserializeStructuralCabecera(designJson, out source))
            {
                return source.Kind == expectedKind
                    ? InnerSourceResolution.Success(source)
                    : InnerSourceResolution.WrongKind();
            }

            return incompatibleMajor
                ? InnerSourceResolution.IncompatibleMajor()
                : InnerSourceResolution.BenignFallback(initiating);
        }

        /// <summary>
        /// Preflight the inner designs of ALL linked view-blocks at once (I-11): resolve each via <see cref="ResolveInnerSource"/>
        /// and, on the FIRST blocking outcome (incompatible major or wrong kind), abort with NO resolved sources so the caller
        /// modifies no block (no partial update). Otherwise return the per-view resolved sources aligned with
        /// <paramref name="designJsons"/>.
        /// </summary>
        public InnerSourcePreflightResult PreflightInnerSources(
            IReadOnlyList<string> designJsons, RackSystemKind expectedKind, RackProject initiating)
        {
            var resolved = new List<RackProject>(designJsons.Count);
            foreach (var designJson in designJsons)
            {
                var resolution = ResolveInnerSource(designJson, expectedKind, initiating);
                if (resolution.IsBlocking)
                {
                    return InnerSourcePreflightResult.Abort(resolution.Outcome);
                }

                resolved.Add(resolution.Project?.WithBomItemsOf(initiating)); // I-77-L02: the items of a write go in every view
            }

            return InnerSourcePreflightResult.Ok(resolved);
        }

        public void Save(RackProject project, string path)
        {
            // I-03 (D2): atomic write (temp + File.Replace) so an interrupted save cannot leave a half-written
            // project that destroys the previous good copy. Load already distinguishes missing from unreadable.
            var document = Write(project);
            RefuseStructuralInTheLibrary(document);
            LeaveLinksInTheDrawing(document, project.SourceDocument, project.TemplateFormulas);
            // I-77-L02 (ADR-0057): and an item goes with the names of its variables, never with the identities of a drawing.
            document.BomItems = BomItemDocument.Copy(project.BomItems.Where(item => item.Formula != null));
            document.BomItems?.ForEach(item => item.Quantity = null);
            AtomicFile.WriteAllText(path, JsonSerializer.Serialize(document, SerializerOptions));
        }

        public RackProject Load(string path)
        {
            if (!File.Exists(path))
            {
                throw new FileNotFoundException("No se encontro el proyecto.", path);
            }

            var project = Deserialize(File.ReadAllText(path));
            RefuseStructuralInTheLibrary(project.SourceDocument);
            project.DynamicDesign?.ValueLinks.Clear(); // a design of the library opens with its numbers and without links, as a Selectivo does
            project.PushBackDesign?.ValueLinks.Clear();
            project.CantileverLineDesign?.ValueLinks.Clear();
            project.FlowBed?.ValueLinks.Clear();
            project.Header?.ValueLinks.Clear();
            // I-77-L02 (ADR-0057): an item a version without them saved holds the variables of its drawing: it opens with no formula, to write it again.
            foreach (var item in (project.SourceDocument?.BomItems ?? new List<BomItemDocument>()).Where(item => item?.Quantity != null))
                (item.Quantity, item.Formula) = (null, item.Formula ?? string.Empty);
            return project.WithTemplateFormulas(project.SourceDocument?.DynamicSystem?.TemplateFormulas ?? project.SourceDocument?.PushBack?.TemplateFormulas
                ?? project.SourceDocument?.Cantilever?.TemplateFormulas ?? project.SourceDocument?.FlowBed?.TemplateFormulas
                ?? project.SourceDocument?.Header?.TemplateFormulas);
        }

        private RackProject DeserializeWrapper(string json)
        {
            RackProjectDocument document;

            try
            {
                document = JsonSerializer.Deserialize<RackProjectDocument>(json, SerializerOptions);
            }
            catch (JsonException ex)
            {
                throw new InvalidOperationException("El proyecto no es un JSON valido: " + ex.Message, ex);
            }

            if (document == null)
            {
                throw new InvalidOperationException("El proyecto esta vacio o es invalido.");
            }

            SchemaGuard.CheckReadable(document.SchemaVersion, RackProjectDocument.LinkedSchemaVersion, "El proyecto");

            if (document.StructuralHeader != null)
            {
                // Default deny (ADR-0053): only DeserializeLooseCabecera reads a structural bolted cabecera.
                throw new InvalidOperationException(RackFrameProjectDocument.StructuralRejection);
            }

            if (document.SelectiveRack != null)
            {
                // I-47 G15 -- el ANIDADO tiene su propia guarda. El sobre la tenia y el diseno interior no, asi
                // que un Selectivo escrito por un MAJOR futuro entraba entero por debajo de una version que no
                // lo entiende. El techo de lectura es el mismo que en el dibujo (la linea promocionada), asi
                // que la guarda mide el MAJOR y no la procedencia del archivo.
                SchemaGuard.CheckReadable(
                    document.SelectiveRack.SchemaVersion,
                    SelectivePalletDesignDocument.StructuralSchemaVersion,
                    "El diseno selectivo del archivo");
            }

            var project = BuildProject(document);
            ValidateProject(project);
            return project;
        }

        private RackProject BuildProject(RackProjectDocument document)
        {
            // Unregistered / undefined numeric Kind (e.g. (RackSystemKind)999): exactly the historical header/Selective
            // fallback. Get(Selective) is always registered, and its Build is the header path.
            var project = registry.TryGet(document.Kind, out var descriptor)
                ? descriptor.Build(document, builder)
                : registry.Get(RackSystemKind.Selective).Build(document, builder);

            // Keep the source document so a later re-save can carry forward unknown JSON fields (I-11 D3).
            project.SourceDocument = document;
            return project;
        }

        private RackProject DeserializeLegacyHeader(string json)
        {
            RackFrameProjectDocument document;

            try
            {
                document = JsonSerializer.Deserialize<RackFrameProjectDocument>(json, SerializerOptions);
            }
            catch (JsonException ex)
            {
                throw new InvalidOperationException("El proyecto no es un JSON valido: " + ex.Message, ex);
            }

            SchemaGuard.CheckReadable(document?.SchemaVersion, RackFrameProjectDocument.CurrentSchemaVersion, "La cabecera");

            var header = document?.ToConfiguration();
            if (!RackDesignValidation.IsUsableHeader(header))
            {
                throw Degenerate("la cabecera");
            }

            builder.RefreshPhysicalModel(header);
            return RackProject.ForSelective(header);
        }

        /// <summary>
        /// Reject a semantically-empty project (e.g. <c>{}</c> → a header with height 0) instead of returning it. The
        /// per-kind predicate and grammatical noun are selected via the descriptor, not a switch; <see cref="Get"/> is
        /// safe here because a built project's <see cref="RackProject.Kind"/> is always a registered kind.
        /// </summary>
        private void ValidateProject(RackProject project)
        {
            var descriptor = registry.Get(project.Kind);
            if (!descriptor.IsUsable(project))
            {
                throw Degenerate(descriptor.ValidationNoun);
            }
        }

        private static InvalidOperationException Degenerate(string what)
            => new InvalidOperationException("El proyecto no tiene datos válidos para " + what + " (¿archivo vacío o incompleto?).");

        private static bool LooksLikeWrapper(JsonElement root)
        {
            if (root.ValueKind != JsonValueKind.Object)
            {
                return false;
            }

            foreach (var property in root.EnumerateObject())
            {
                if (string.Equals(property.Name, "kind", StringComparison.OrdinalIgnoreCase))
                {
                    return true;
                }
            }

            return false;
        }

        /// <summary>The two properties no document may carry again. See <see cref="CreateOptions"/>.</summary>
        private static readonly string[] RetiredCantileverPunchMargins =
        {
            "ColumnBottomPlateEndOffset",
            "ColumnTopPunchOffset"
        };

        /// <summary>
        /// Removes the retired margins from the serialized shape of <c>CantileverPunchParameters</c>.
        ///
        /// It drops them for WRITING and for READING alike: a legacy JSON that still carries them is not
        /// rejected — the key is simply skipped — so an old file opens, resolves and re-saves clean.
        /// </summary>
        private static void DropRetiredCantileverPunchMargins(JsonTypeInfo type)
        {
            if (type.Type != typeof(RackCad.Domain.Systems.Cantilever.CantileverPunchParameters))
            {
                return;
            }

            for (var i = type.Properties.Count - 1; i >= 0; i--)
            {
                if (System.Array.IndexOf(RetiredCantileverPunchMargins, type.Properties[i].Name) >= 0)
                {
                    type.Properties.RemoveAt(i);
                }
            }
        }

        /// <summary>
        /// A project that carries a structural bolted cabecera writes NO <c>Header</c> member at all — not even a null.
        /// Every other project keeps writing it exactly as before, so their bytes do not move (ADR-0053).
        /// </summary>
        private static void OmitHeaderNextToAStructuralCabecera(JsonTypeInfo type)
        {
            if (type.Type != typeof(RackProjectDocument))
            {
                return;
            }

            foreach (var property in type.Properties)
            {
                if (property.Name == nameof(RackProjectDocument.Header))
                {
                    property.ShouldSerialize = (document, value) =>
                        value != null || ((RackProjectDocument)document).StructuralHeader == null;
                }
            }
        }

        private static JsonSerializerOptions CreateOptions()
        {
            var options = new JsonSerializerOptions
            {
                WriteIndented = true,
                PropertyNameCaseInsensitive = true,
                ReadCommentHandling = JsonCommentHandling.Skip,
                AllowTrailingCommas = true
            };

            options.Converters.Add(new JsonStringEnumConverter());
            PersistedBoundExpressionJson.AddConverter(options); // ADR-0064: a field of a Dinámico may be governed by a formula

            // The two Cantilever punch margins are LEGACY: the owner retired them as parameters without product
            // utility (I-37D, ronda 2). They survive on the design type because it belongs to the I-37A contract
            // already integrated in main, and removing the properties would break that API. What they must NOT
            // do is come back: a new document never writes them, and an older one that carries them loads,
            // resolves and re-saves WITHOUT them. Dropping them here — at the serialization boundary — keeps
            // Domain free of persistence attributes, which is the layering this repository holds.
            options.TypeInfoResolver = new DefaultJsonTypeInfoResolver
            {
                Modifiers = { DropRetiredCantileverPunchMargins, OmitHeaderNextToAStructuralCabecera }
            };

            return options;
        }
    }
}
