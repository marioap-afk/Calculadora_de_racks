using System;
using RackCad.Application.Persistence;
using RackCad.Application.RackFrames;
using RackCad.Domain.Systems.PushBack;
using RackCad.Domain.Systems.Shared;

namespace RackCad.Application.Systems.Shared
{
    /// <summary>
    /// The default set of system descriptors, wired with the Application persistence operations RackProjectStore
    /// delegates to. Kept in this companion file so the generic registry mechanics stay free of persistence detail. Each
    /// operation maps <see cref="RackProjectDocument"/> to/from <see cref="RackProject"/> and reproduces the pre-registry
    /// behavior verbatim (frozen by the F1 characterization): same write chain, same build + member reconstruction, same
    /// per-kind "usable" predicates, same messages. The standalone cabecera (Selective) uses the store's shared header
    /// fallback, so its payload writer defers (returns false).
    /// </summary>
    public sealed partial class SystemRegistry
    {
        /// <summary>
        /// The registry for the eleven system kinds that exist today, in <see cref="RackSystemKind"/> declaration order,
        /// with the labels verbatim and the persistence operations the store delegates to.
        /// </summary>
        public static SystemRegistry Default { get; } = new SystemRegistry(new[]
        {
            new SystemDescriptor(RackSystemKind.Selective, "Cabecera", "la cabecera",
                DeferToHeaderFallback, BuildSelectiveHeader, IsUsableSelectiveHeader),
            new SystemDescriptor(RackSystemKind.PalletFlow, "Sistema dinámico", "el sistema dinámico",
                WriteDynamic, BuildDynamic, IsUsableDynamic),
            new SystemDescriptor(RackSystemKind.SelectiveRack, "Selectivo", "el rack selectivo",
                WriteSelectiveRack, BuildSelectiveRack, IsUsableSelectiveRack),
            new SystemDescriptor(RackSystemKind.Cama, "Cama de rodamiento", "la cama",
                WriteCama, BuildCama, IsUsableCama),
            new SystemDescriptor(RackSystemKind.Larguero, "Larguero", "el larguero",
                WriteLarguero, BuildLarguero, IsUsableLarguero),
            new SystemDescriptor(RackSystemKind.PushBack, "Push Back", "el sistema Push Back",
                WritePushBack, BuildPushBack, IsUsablePushBack),
            new SystemDescriptor(RackSystemKind.Cantilever, "Cantilever", "la línea Cantilever",
                WriteCantilever, BuildCantilever, IsUsableCantilever),
            new SystemDescriptor(RackSystemKind.PickTower, "Torre de picking", "la torre de picking",
                WritePickTower, BuildPickTower, IsUsablePickTower),
            new SystemDescriptor(RackSystemKind.Mezzanine, "Mezzanine", "el mezzanine",
                WriteMezzanine, BuildMezzanine, IsUsableMezzanine),
            new SystemDescriptor(RackSystemKind.SteelBeam, "Viga", "la viga",
                WriteSteelBeam, BuildSteelBeam, IsUsableSteelBeam),
            new SystemDescriptor(RackSystemKind.SteelColumn, "Columna", "la columna",
                WriteSteelColumn, BuildSteelColumn, IsUsableSteelColumn),
            new SystemDescriptor(RackSystemKind.SteelFrame, "Marco rígido", "el marco",
                WriteSteelFrame, BuildSteelFrame, IsUsableSteelFrame),
        });

        // --- Selective (standalone cabecera) ---
        // The header is written by the store's shared fallback (re-stamping Kind = Selective), so this kind's payload
        // writer defers. Build/validate use the header logic; the same Build also serves an unregistered/undefined Kind.
        private static bool DeferToHeaderFallback(RackProject project, RackProjectDocument document) => false;

        private static RackProject BuildSelectiveHeader(RackProjectDocument document, BracingPanelMemberBuilder builder)
        {
            var header = document.Header?.ToConfiguration();
            if (header != null)
            {
                builder.RefreshPhysicalModel(header);
            }

            return RackProject.ForSelective(header);
        }

        private static bool IsUsableSelectiveHeader(RackProject project)
            => RackDesignValidation.IsUsableHeader(project.Header);

        // --- Pallet flow (dynamic) ---
        private static bool WriteDynamic(RackProject project, RackProjectDocument document)
        {
            if (project.DynamicDesign == null && project.DynamicSystem == null)
            {
                return false;
            }

            document.DynamicSystem = project.DynamicDesign != null
                ? DynamicRackSystemDocument.From(project.DynamicDesign)
                : DynamicRackSystemDocument.From(project.DynamicSystem);
            return true;
        }

        private static RackProject BuildDynamic(RackProjectDocument document, BracingPanelMemberBuilder builder)
        {
            RequirePayload(document.DynamicSystem, "sistema dinámico");
            // Structural cabeceras are read only from a wrapper on their line (ADR-0054); below it they are refused.
            var allowStructural = StructuralSystemSchema.Admits(document.SchemaVersion);
            var design = document.DynamicSystem.ToDesign(allowStructural);
            var system = document.DynamicSystem.ToDomain(allowStructural);
            foreach (var module in system.Modules)
            {
                if (module.AssociatedFrameConfiguration != null)
                {
                    builder.RefreshPhysicalModel(module.AssociatedFrameConfiguration);
                }
            }

            return RackProject.ForDynamic(design, system);
        }

        private static bool IsUsableDynamic(RackProject project)
            => RackDesignValidation.IsUsableDynamic(project.DynamicDesign, project.DynamicSystem);

        // --- Selective rack (full pallet rack) ---
        private static bool WriteSelectiveRack(RackProject project, RackProjectDocument document)
        {
            if (project.SelectiveRack == null)
            {
                return false;
            }

            document.SelectiveRack = project.SelectiveRack;
            return true;
        }

        private static RackProject BuildSelectiveRack(RackProjectDocument document, BracingPanelMemberBuilder builder)
        {
            RequirePayload(document.SelectiveRack, "rack selectivo");
            return RackProject.ForSelectiveRack(document.SelectiveRack);
        }

        private static bool IsUsableSelectiveRack(RackProject project)
            => RackDesignValidation.IsUsableSelective(project.SelectiveRack);

        // --- Cama (flow bed) ---
        private static bool WriteCama(RackProject project, RackProjectDocument document)
        {
            if (project.FlowBed == null)
            {
                return false;
            }

            document.FlowBed = FlowBedDocument.FromDomain(project.FlowBed);
            return true;
        }

        private static RackProject BuildCama(RackProjectDocument document, BracingPanelMemberBuilder builder)
        {
            RequirePayload(document.FlowBed, "cama");
            SchemaGuard.CheckReadable(document.FlowBed.SchemaVersion, FlowBedDocument.LinkedSchemaVersion, "La cama");
            return RackProject.ForCama(document.FlowBed.ToDomain());
        }

        private static bool IsUsableCama(RackProject project)
            => RackDesignValidation.IsUsableFlowBed(project.FlowBed);

        // --- Larguero ---
        private static bool WriteLarguero(RackProject project, RackProjectDocument document)
        {
            if (project.Larguero == null)
            {
                return false;
            }

            document.Larguero = LargueroDocument.FromDomain(project.Larguero);
            return true;
        }

        private static RackProject BuildLarguero(RackProjectDocument document, BracingPanelMemberBuilder builder)
        {
            RequirePayload(document.Larguero, "larguero");
            SchemaGuard.CheckReadable(document.Larguero.SchemaVersion, LargueroDocument.CurrentSchemaVersion, "El larguero");
            return RackProject.ForLarguero(document.Larguero.ToDomain());
        }

        private static bool IsUsableLarguero(RackProject project)
            => RackDesignValidation.IsUsableLarguero(project.Larguero);

        // --- Push Back ---
        // The payload preserves its own I-11 metadata (SchemaVersion non-downgrade + ExtensionData) by inheriting from the
        // loaded source document, so no PushBack block is needed in RackProjectStore.PreserveUnknownMetadata.
        private static bool WritePushBack(RackProject project, RackProjectDocument document)
        {
            if (project.PushBackDesign == null)
            {
                return false;
            }

            document.PushBack = PushBackDesignDocument.FromDomain(project.PushBackDesign, project.SourceDocument?.PushBack);
            return true;
        }

        private static RackProject BuildPushBack(RackProjectDocument document, BracingPanelMemberBuilder builder)
        {
            RequirePayload(document.PushBack, "sistema Push Back");
            SchemaGuard.CheckReadable(document.PushBack.SchemaVersion, PushBackDesignDocument.CurrentSchemaVersion, "El sistema Push Back");
            var design = document.PushBack.ToDomain(StructuralSystemSchema.Admits(document.SchemaVersion));

            // Reconstruct the derived physical model of each header configuration (never persisted), as BuildDynamic does.
            // No geometry is resolved here: a library load carries only the editable design.
            foreach (var module in design.Structure.Modules)
            {
                if (module?.HeaderConfiguration != null)
                {
                    builder.RefreshPhysicalModel(module.HeaderConfiguration);
                }
            }

            return RackProject.ForPushBack(design);
        }

        private static bool IsUsablePushBack(RackProject project)
            => RackDesignValidation.IsUsablePushBack(project.PushBackDesign);

        // A wrapper that names a type but omits its payload is corrupt/truncated — fail clearly, with the same message the
        // store used before the migration. Strongly typed (no object) to honor the no-object/no-unchecked-cast rule.
        // --- Cantilever (the line) ---

        /// <summary>
        /// Writes the line payload, and THROWS when there is none.
        ///
        /// Every other writer here returns false when its payload is absent, and the store answers that by
        /// re-stamping <c>Kind = Selective</c> and writing a bare header. That fallback is right for the kinds it
        /// was built for: a header exists for all of them and the historical bare-header file is a real format.
        ///
        /// It is WRONG here. A <see cref="RackProject"/> with <c>Kind = Cantilever</c> and no design is a
        /// programming error, not a legacy document — <c>ForCantilever</c> is the only way to make one — and the
        /// fallback would turn it into a file that says it is a cabecera. The rack would be gone, the file would
        /// load without complaint, and the loss would surface as an empty drawing much later. Failing here costs
        /// an exception at the moment of the mistake.
        /// </summary>
        private static bool WriteCantilever(RackProject project, RackProjectDocument document)
        {
            if (project.CantileverLineDesign == null)
            {
                throw new InvalidOperationException(
                    "El proyecto declara tipo 'la línea Cantilever' pero no trae su diseño; " +
                    "guardarlo lo convertiría en una cabecera vacía.");
            }

            document.Cantilever = CantileverLineDocument.FromDomain(
                project.CantileverLineDesign, project.SourceDocument?.Cantilever);

            return true;
        }

        /// <summary>
        /// Rebuilds the line project from its document.
        ///
        /// It carries only the DESIGN. Resolving the line needs the section catalogue and the two eligibility
        /// policies, and the store has no business loading a catalogue: a caller that has one resolves it, exactly
        /// as a library load defers the Push Back system. <paramref name="builder"/> is the dynamic-structure
        /// member builder and has nothing to rebuild here — a Cantilever line has no bracing panel members.
        /// </summary>
        private static RackProject BuildCantilever(RackProjectDocument document, BracingPanelMemberBuilder builder)
        {
            RequirePayload(document.Cantilever, "la línea Cantilever");
            SchemaGuard.CheckReadable(
                document.Cantilever.SchemaVersion,
                CantileverLineDocument.CurrentSchemaVersion,
                "La línea Cantilever");

            return RackProject.ForCantilever(document.Cantilever.ToDomain());
        }

        private static bool IsUsableCantilever(RackProject project)
            => RackDesignValidation.IsUsableCantilever(project.CantileverLineDesign);

        // --- Picking tower (I-79 Lote 4, ADR-0073) ---

        /// <summary>
        /// Writes the tower, and THROWS when there is none, as Cantilever does: a project of this kind with no tower is a
        /// programming error, and the store's fallback would turn it into a file that says it is a cabecera.
        /// </summary>
        private static bool WritePickTower(RackProject project, RackProjectDocument document)
        {
            if (project.PickTower == null)
            {
                throw new InvalidOperationException(
                    "El proyecto declara tipo 'la torre de picking' pero no trae sus datos; " +
                    "guardarlo lo convertiría en una cabecera vacía.");
            }

            document.PickTower = PickTowerDocument.FromDomain(project.PickTower, project.SourceDocument?.PickTower);
            return true;
        }

        /// <summary>The tower project from its document: the cross-section only; its views and structure are computed by whoever draws it.</summary>
        private static RackProject BuildPickTower(RackProjectDocument document, BracingPanelMemberBuilder builder)
        {
            RequirePayload(document.PickTower, "la torre de picking");
            SchemaGuard.CheckReadable(document.PickTower.SchemaVersion, PickTowerDocument.CurrentSchemaVersion, "La torre de picking");
            return RackProject.ForPickTower(document.PickTower.ToDomain());
        }

        private static bool IsUsablePickTower(RackProject project)
            => RackDesignValidation.IsUsablePickTower(project.PickTower);

        // --- Mezzanine (I-78 Lote 5, ADR-0077) ---

        /// <summary>
        /// Writes the mezzanine, and THROWS when there is none, as Cantilever does: a project of this kind with no mezzanine is a programming error, and
        /// the store's fallback would turn it into a file that says it is a cabecera.
        /// </summary>
        private static bool WriteMezzanine(RackProject project, RackProjectDocument document)
        {
            if (project.Mezzanine == null)
            {
                throw new InvalidOperationException(
                    "El proyecto declara tipo 'el mezzanine' pero no trae sus datos; " +
                    "guardarlo lo convertiría en una cabecera vacía.");
            }

            document.Mezzanine = MezzanineDocument.FromDomain(project.Mezzanine, project.SourceDocument?.Mezzanine);
            return true;
        }

        /// <summary>The mezzanine project from its document; its lines, its views and its BOM are computed by whoever draws it.</summary>
        private static RackProject BuildMezzanine(RackProjectDocument document, BracingPanelMemberBuilder builder)
        {
            RequirePayload(document.Mezzanine, "el mezzanine");
            SchemaGuard.CheckReadable(document.Mezzanine.SchemaVersion, MezzanineDocument.CurrentSchemaVersion, "El mezzanine");
            return RackProject.ForMezzanine(document.Mezzanine.ToDomain());
        }

        private static bool IsUsableMezzanine(RackProject project)
            => RackDesignValidation.IsUsableMezzanine(project.Mezzanine);

        // --- Loose steel beam (I-88, ADR-0085) ---

        /// <summary>Writes the beam, and THROWS when there is none, as the mezzanine does and for the same reason.</summary>
        private static bool WriteSteelBeam(RackProject project, RackProjectDocument document)
        {
            if (project.SteelBeam == null)
            {
                throw new InvalidOperationException(
                    "El proyecto declara tipo 'la viga' pero no trae sus datos; " +
                    "guardarlo lo convertiría en una cabecera vacía.");
            }

            document.SteelBeam = SteelBeamDocument.FromDomain(project.SteelBeam, project.SourceDocument?.SteelBeam);
            return true;
        }

        /// <summary>The beam project from its document; its pieces, its views and its BOM are computed by whoever draws it.</summary>
        private static RackProject BuildSteelBeam(RackProjectDocument document, BracingPanelMemberBuilder builder)
        {
            RequirePayload(document.SteelBeam, "la viga");
            SchemaGuard.CheckReadable(document.SteelBeam.SchemaVersion, SteelBeamDocument.CurrentSchemaVersion, "La viga");
            return RackProject.ForSteelBeam(document.SteelBeam.ToDomain());
        }

        private static bool IsUsableSteelBeam(RackProject project)
            => RackDesignValidation.IsUsableSteelBeam(project.SteelBeam);

        // --- Loose steel column (I-88, ADR-0086) ---

        /// <summary>Writes the column, and THROWS when there is none, as the mezzanine does and for the same reason.</summary>
        private static bool WriteSteelColumn(RackProject project, RackProjectDocument document)
        {
            if (project.SteelColumn == null)
            {
                throw new InvalidOperationException(
                    "El proyecto declara tipo 'la columna' pero no trae sus datos; " +
                    "guardarlo lo convertiría en una cabecera vacía.");
            }

            document.SteelColumn = SteelColumnDocument.FromDomain(project.SteelColumn, project.SourceDocument?.SteelColumn);
            return true;
        }

        /// <summary>The column project from its document; its pieces, its views and its BOM are computed by whoever draws it.</summary>
        private static RackProject BuildSteelColumn(RackProjectDocument document, BracingPanelMemberBuilder builder)
        {
            RequirePayload(document.SteelColumn, "la columna");
            SchemaGuard.CheckReadable(document.SteelColumn.SchemaVersion, SteelColumnDocument.CurrentSchemaVersion, "La columna");
            return RackProject.ForSteelColumn(document.SteelColumn.ToDomain());
        }

        private static bool IsUsableSteelColumn(RackProject project)
            => RackDesignValidation.IsUsableSteelColumn(project.SteelColumn);

        // --- Rigid frame (I-88, ADR-0087) ---

        /// <summary>Writes the frame, and THROWS when there is none, as the mezzanine does and for the same reason.</summary>
        private static bool WriteSteelFrame(RackProject project, RackProjectDocument document)
        {
            if (project.SteelFrame == null)
            {
                throw new InvalidOperationException(
                    "El proyecto declara tipo 'el marco' pero no trae sus datos; " +
                    "guardarlo lo convertiría en una cabecera vacía.");
            }

            document.SteelFrame = SteelFrameDocument.FromDomain(project.SteelFrame, project.SourceDocument?.SteelFrame);
            return true;
        }

        /// <summary>The frame project from its document; its pieces, its views and its BOM are computed by whoever draws it.</summary>
        private static RackProject BuildSteelFrame(RackProjectDocument document, BracingPanelMemberBuilder builder)
        {
            RequirePayload(document.SteelFrame, "el marco");
            SchemaGuard.CheckReadable(document.SteelFrame.SchemaVersion, SteelFrameDocument.CurrentSchemaVersion, "El marco");
            return RackProject.ForSteelFrame(document.SteelFrame.ToDomain());
        }

        private static bool IsUsableSteelFrame(RackProject project)
            => RackDesignValidation.IsUsableSteelFrame(project.SteelFrame);

        private static void RequirePayload<T>(T payload, string typeName)
            where T : class
        {
            if (payload == null)
            {
                throw new InvalidOperationException("El proyecto declara tipo '" + typeName + "' pero no contiene sus datos.");
            }
        }
    }
}
