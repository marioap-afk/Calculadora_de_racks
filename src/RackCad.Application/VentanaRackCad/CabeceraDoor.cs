using System;
using System.Collections.Generic;
using RackCad.Application.Persistence;
using RackCad.Application.Systems.Shared;
using RackCad.Application.Workspace;
using RackCad.Domain.RackFrames;

namespace RackCad.Application.VentanaRackCad
{
    /// <summary>
    /// A write of a cabecera of its own (a rack «Cabecera N» of the list) from the editor of cabeceras of the window (T4 cb, CB-01 A): the
    /// number of the request, the session it was made for, the rack, its name and a COPY of the cabecera. The answer is the
    /// <see cref="RackDesignWritten"/> of the door, as for Dinámico and Selectivo.
    /// <para>T7 cab (I-64, séptima tanda; the Owner on 2026-11-27: «Las dos»): with <paramref name="InsertViews"/> the write is «Insertar
    /// vista…» (RACKCABECERAINSERTAR: the cabecera in the views that exist, then the new ones), with <paramref name="NewRack"/> it is
    /// «Insertar en el dibujo…» of a cabecera of «Nuevo» (RACKCABECERANUEVO), and <paramref name="Properties"/> is the tab «Propiedades»
    /// (VA-07, and VA-S9 for a new one), as in the doors of the other systems.</para>
    /// </summary>
    public sealed record CabeceraDoorWrite(long RequestId, SessionId Session, string RackId, string Name, RackFrameConfiguration Cabecera,
        IReadOnlyList<RackViewAddress> InsertViews = null, bool NewRack = false, RackPropertiesWrite Properties = null) // T7 cab
    {
        /// <summary>The write also inserts views (T7 cab).</summary>
        public bool Inserts => InsertViews != null && InsertViews.Count > 0;

        /// <summary>I-90 (V11): how AutoCAD places the views to insert; <see cref="RackCad.Application.Views.Placement.RackViewPlacementMode.Manual"/> (a point each) by default.</summary>
        public RackCad.Application.Views.Placement.RackViewPlacementMode Placement { get; init; }

        /// <summary>I-95 (T7cab-S9): the design of the library a new cabecera was opened from (<see cref="RackLibrarySourceDesign"/>); null otherwise.</summary>
        public string SourceDesignJson { get; init; }
    }

    /// <summary>
    /// What RACKCABECERAABRIR read for «Editar aquí» of a cabecera: whether it opens here, its kind and name, the cabecera as its project
    /// document (<see cref="RackFrameProjectStore"/>), and, when it does not open, why. T7 cab: and the properties of the rack (VA-07), for
    /// its tab «Propiedades».
    /// </summary>
    public sealed record CabeceraDesignRead(long RequestId, string RackId, bool Opens, string Kind, string Name, string HeaderJson, string Reason,
        RackPropertiesRead Properties = null) // T7 cab
    {
        /// <summary>The variables of the drawing, as they were read with the cabecera (I-74 Lote 20); null when nobody read them.</summary>
        public ProjectVariablesReadResult Variables { get; init; }

        public static CabeceraDesignRead Refused(long requestId, string rackId, string kind, string name, string reason)
            => new CabeceraDesignRead(requestId, rackId, false, kind, name, null, reason);

        /// <summary>The cabecera read, as a new object; null when it does not open or cannot be read.</summary>
        public RackFrameConfiguration Header()
        {
            if (!Opens || string.IsNullOrWhiteSpace(HeaderJson)) return null;
            try
            {
                // I-72 (ADR-0053): the door of a cabecera of its own is an entry of the LOOSE cabecera, the only one that accepts a
                // structural bolted one. A formed cabecera is read exactly as before.
                return new RackFrameProjectStore().DeserializeLoose(HeaderJson);
            }
            catch (InvalidOperationException)
            {
                return null;
            }
        }
    }

    /// <summary>The plan of RACKCABECERAAPLICAR: it writes, with the project of the rack as the drawing has it, or it does not, and why.</summary>
    public sealed record CabeceraApplyPlan(bool CanWrite, RackProject Project, string Reason);

    /// <summary>
    /// The door of the window to a cabecera of its own (T4 cb): the same rules as the doors of Dinámico and Selectivo (numbered requests,
    /// another drawing, «Dejar de esperar», <see cref="IRackCadRackDoorPort.RequestStarted"/>). RACKCABECERAABRIR only reads (no undo marker);
    /// RACKCABECERAAPLICAR redraws the views of the cabecera (lateral and planta) in place, with one «U» to undo it. T7 cab: the same
    /// <see cref="RequestCabeceraUpdate"/> also inserts views (RACKCABECERAINSERTAR) or a new cabecera of «Nuevo» (RACKCABECERANUEVO), as
    /// <see cref="CabeceraDoorWrite"/> says; each one is one «U».
    /// </summary>
    public interface IRackCadCabeceraDoorPort : IRackCadRackDoorPort
    {
        RackCadClassicResult RequestCabeceraDesign(RackDoorRequest request);

        RackCadClassicResult RequestCabeceraUpdate(CabeceraDoorWrite write);

        event Action<CabeceraDesignRead> CabeceraRead;
    }

    /// <summary>The pure rules of the door of the cabecera, with their tests in Core; the commands only call them.</summary>
    public static class CabeceraDoorRules
    {
        /// <summary>The answer of RACKCABECERAABRIR for the envelope of the first view of the rack (T7 cab: with its properties, VA-07).</summary>
        public static CabeceraDesignRead AnswerForOpen(long requestId, string rackId, string kind, string name, string designJson,
            RackPropertiesRead properties = null) // T7 cab
        {
            if (!string.Equals(kind, RackEmbedDocument.KindCabecera, StringComparison.Ordinal))
                return CabeceraDesignRead.Refused(requestId, rackId, kind, name, "El rack no es una cabecera: este editor no lo abre.");

            RackProject project;
            try
            {
                // I-72 (ADR-0053): by the loose-cabecera entry, which keeps the construction of a structural bolted cabecera.
                project = new RackProjectStore().DeserializeLooseCabecera(designJson);
            }
            catch (Exception ex) when (ex is InvalidOperationException || ex is ArgumentException)
            {
                return CabeceraDesignRead.Refused(requestId, rackId, kind, name, "No se pudieron leer los datos de la cabecera. " + ex.Message);
            }

            if (project?.Header == null) return CabeceraDesignRead.Refused(requestId, rackId, kind, name, "Datos de cabecera inválidos.");
            var header = project.Header;
            // Correction 7 of the review, the rule of the classic editor (EditCabecera): the inner name is not touched (AUTH-15 admits it
            // blank); the name shown is the inner one, or the one of the envelope when the inner one is blank.
            return new CabeceraDesignRead(requestId, rackId, true, kind, string.IsNullOrWhiteSpace(header.Name) ? name : header.Name,
                new RackFrameProjectStore().Serialize(header), null, properties);
        }

        /// <summary>
        /// T7 cab: why the door does not take a write (null when it does): no cabecera or no identity, a new cabecera without views, the rule
        /// of the doors of Push Back and Dinámico. A frame with fewer than two horizontals is refused later, by <see cref="PlanApply"/> (an
        /// existing cabecera) or by the dispatch of «Nuevo» (a new one), as the classic configurator does.
        /// </summary>
        public static string RefusalOf(CabeceraDoorWrite write)
        {
            if (write == null || string.IsNullOrWhiteSpace(write.RackId) || write.Cabecera == null) return "No hay una cabecera válida que escribir.";
            if (write.NewRack && !write.Inserts) return "Elige al menos una vista para insertar la cabecera.";
            return null;
        }

        /// <summary>The plan of RACKCABECERAAPLICAR: the rack must still be a readable cabecera, and the window must send one.</summary>
        public static CabeceraApplyPlan PlanApply(string kind, string designJson, CabeceraDoorWrite write)
        {
            const string NotReadable = "El rack del dibujo no es una cabecera legible: no se escribió nada.";
            if (write?.Cabecera == null || write.Cabecera.Horizontals.Count < 2) return new CabeceraApplyPlan(false, null, "No hay una cabecera válida que escribir.");
            if (!string.Equals(kind, RackEmbedDocument.KindCabecera, StringComparison.Ordinal)) return new CabeceraApplyPlan(false, null, NotReadable);
            try
            {
                // I-72 (ADR-0053): the rack of the drawing may be a structural bolted cabecera, or become one with this write.
                var project = new RackProjectStore().DeserializeLooseCabecera(designJson);
                return project?.Header == null ? new CabeceraApplyPlan(false, null, NotReadable) : new CabeceraApplyPlan(true, project, null);
            }
            catch (Exception ex) when (ex is InvalidOperationException || ex is ArgumentException)
            {
                return new CabeceraApplyPlan(false, null, NotReadable);
            }
        }
    }
}
