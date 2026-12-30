using System;
using System.Collections.Generic;
using System.Linq;
using RackCad.Application.Persistence;
using RackCad.Application.Systems.Dynamic;
using RackCad.Domain.RackFrames;

namespace RackCad.Application.VentanaRackCad
{
    /// <summary>One physical cabecera of a Push Back: a module of the sequence in one line of cabeceras.</summary>
    public readonly record struct PushBackCabeceraAt(string ModuleId, int Line);

    /// <summary>
    /// I-95: the cabeceras of a Push Back, one by one (module × line), and the height of the derived post of a line, through the module session of
    /// the rack as the classic editor writes them. The caller recomposes, and takes the state back when it cannot.
    /// </summary>
    public sealed partial class PushBackDraftEditor
    {
        /// <summary>The cabeceras of the sequence that can be written, in their order.</summary>
        public IReadOnlyList<PushBackModuleRow> CabeceraRows() => ModuleRows().Where(row => row.IsHeader && row.CanEditLength).ToList();

        /// <summary>The lines of cabeceras the rack draws, from 0.</summary>
        public IReadOnlyList<int> CabeceraLines()
            => System?.Structure == null ? Array.Empty<int>() : DynamicFrontActivation.PresentBoundaries(System.Structure).ToList();

        public bool HasCustomCabecera(PushBackCabeceraAt at)
            => Composite.SideA.ModuleSession.HasLineOverride(at.ModuleId, at.Line) || Composite.SideA.ModuleSession.CustomHeaderModuleIds.Contains(at.ModuleId);

        /// <summary>A copy of the cabecera that line draws in that module; null when there is none.</summary>
        public RackFrameConfiguration CabeceraSeed(PushBackCabeceraAt at)
        {
            var module = System?.Structure?.Modules.FirstOrDefault(m => m != null && m.IsHeader && string.Equals(m.ModuleId, at.ModuleId, StringComparison.Ordinal));
            if (module == null) return null;
            var session = Composite.SideA.ModuleSession;

            // One of its own is only its own: the calculated one is never handed out in its place (I-40).
            var drawn = HasCustomCabecera(at) ? session.HeaderConfigurationCopy(at.ModuleId, at.Line)
                : module.AssociatedFrameConfiguration == null ? null : new RackFrameProjectStore().DeepCopy(module.AssociatedFrameConfiguration);
            return drawn == null ? null : Fitted(drawn, module.Length);
        }

        /// <summary>Where the editor of cabeceras works: the depth is the length of the module and the peralte the one of the rack; both are changed elsewhere.</summary>
        public CabeceraDraftContext CabeceraContext(PushBackCabeceraAt at)
        {
            var row = ModuleRows().First(r => string.Equals(r.ModuleId, at.ModuleId, StringComparison.Ordinal));
            return new CabeceraDraftContext(
                Embedded: true,
                LockedDepth: row.Length,
                DepthOrigin: "La longitud de su módulo. Se cambia en «Módulos».",
                LockedPostPeralte: State.PostPeralte,
                RackPostPeralte: State.PostPeralte,
                PostPeralteOrigin: "El del rack, para todos los postes. Se cambia en «Rack».",
                Where: CabeceraLabel(at),
                RackConstruction: State.HeaderConstruction);
        }

        /// <summary>«Cabecera 2 · Línea 3».</summary>
        public string CabeceraLabel(PushBackCabeceraAt at)
            => (ModuleRows().FirstOrDefault(r => string.Equals(r.ModuleId, at.ModuleId, StringComparison.Ordinal))?.Label ?? at.ModuleId) + " · Línea " + (at.Line + 1);

        /// <summary>That cabecera in each of the places, each with a copy of its own and the length of its module. Null when it was taken; otherwise why not.</summary>
        public string WriteCabecera(RackFrameConfiguration cabecera, IReadOnlyList<PushBackCabeceraAt> places)
        {
            if (cabecera == null || places == null || places.Count == 0) return "No hay cabecera que aplicar.";
            if (cabecera.Construction != State.HeaderConstruction) return "No se aplicó nada: un rack usa un solo tipo de cabecera, y esta es de otro.";
            var lengths = CabeceraRows().ToDictionary(row => row.ModuleId, row => row.Length, StringComparer.Ordinal);
            var lines = CabeceraLines();
            if (places.Any(at => !lengths.ContainsKey(at.ModuleId) || !lines.Contains(at.Line))) return "No se aplicó nada: una de esas cabeceras ya no está en el rack.";

            var session = Composite.SideA.ModuleSession;
            var store = new RackFrameProjectStore();
            foreach (var at in places.Distinct())
            {
                var result = session.ApplyHeaderConfigurationToLine(Fitted(store.DeepCopy(cabecera), lengths[at.ModuleId]), at.Line, new[] { at.ModuleId });
                if (!result.Applied) return result.RejectionReason;
            }

            Composite.SideA.CommitModuleEdits();
            return null;
        }

        /// <summary>«Volver a la calculada»: the module, in all its lines.</summary>
        public string ResetCabecera(string moduleId)
        {
            var session = Composite.SideA.ModuleSession;
            if (!session.ResetHeaderToCalculated(moduleId)) return "Esa cabecera ya no está en el rack.";
            session.ClearLineOverrides(new[] { moduleId });
            Composite.SideA.CommitModuleEdits();
            return null;
        }

        /// <summary>The height of the derived post of that line; null when it is the one of the rack.</summary>
        public double? DerivedPostHeightAt(int line) => Composite.SideA.ModuleSession.DerivedPostHeightAt(line);

        /// <summary>The height of the derived post of those lines; null gives back the one of the rack.</summary>
        public string SetDerivedPostHeight(IReadOnlyList<int> lines, double? height)
        {
            var result = Composite.SideA.ModuleSession.ApplyDerivedPostHeightToLines(height, lines);
            if (!result.Applied) return result.RejectionReason;
            Composite.SideA.CommitModuleEdits();
            return null;
        }

        private RackFrameConfiguration Fitted(RackFrameConfiguration cabecera, double depth)
        {
            cabecera.Depth = depth;
            if (State.PostPeralte > 0.0) cabecera.PostPeralte = State.PostPeralte;
            return cabecera;
        }
    }
}
