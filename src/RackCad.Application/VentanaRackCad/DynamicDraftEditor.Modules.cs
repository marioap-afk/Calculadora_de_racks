using System;
using System.Collections.Generic;
using System.Linq;
using RackCad.Application.Catalogs;
using RackCad.Application.Persistence;
using RackCad.Application.RackFrames;
using RackCad.Application.Systems.Dynamic;
using RackCad.Application.Systems.Shared;
using RackCad.Domain.RackFrames;
using RackCad.Domain.Systems.Dynamic;

namespace RackCad.Application.VentanaRackCad
{
    /// <summary>
    /// I-95: the modules of a Dinámico, one by one, as the classic editor writes them: the cabecera of a module and its copy to others through
    /// the one protocol of both editors (<see cref="DynamicHeaderBatch"/>), back to the calculated one, and the length and the type of a module.
    /// Each write works on the copy <see cref="Recompose(bool)"/> publishes, so one that is refused leaves the draft whole.
    /// </summary>
    public sealed partial class DynamicDraftEditor
    {
        public DynamicRackModule ModuleOf(string moduleId) => Find(System, moduleId);

        /// <summary>«M3», by its place in the sequence, as the table of the modules says it.</summary>
        public string ModuleLabel(string moduleId)
        {
            var module = ModuleOf(moduleId);
            return module == null ? string.Empty : "M" + (System.Modules.IndexOf(module) + 1);
        }

        public bool HasCustomCabecera(string moduleId)
            => ModuleOf(moduleId) is { IsHeader: true, UseCalculatedHeaderConfiguration: false, AssociatedFrameConfiguration: not null };

        /// <summary>A copy of the cabecera of that module, the one the drawing has; null when it is not a cabecera.</summary>
        public RackFrameConfiguration CabeceraSeed(string moduleId)
        {
            var module = ModuleOf(moduleId);
            if (module?.IsHeader != true) return null;
            var seed = module.AssociatedFrameConfiguration == null ? CalculatedCabecera(module) : new RackFrameProjectStore().DeepCopy(module.AssociatedFrameConfiguration);
            if (System.PostPeralte > 0.0) seed.PostPeralte = System.PostPeralte;
            return seed;
        }

        /// <summary>Where the editor of cabeceras works: the depth is the length of the module, and it is written there; the peralte is the one of the rack.</summary>
        public CabeceraDraftContext CabeceraContext(string moduleId) => new CabeceraDraftContext(
            Embedded: true,
            LockedPostPeralte: System?.PostPeralte > 0.0 ? System.PostPeralte : PostPeralte,
            RackPostPeralte: PostPeralte,
            PostPeralteOrigin: "El del rack, para todos los postes. Se cambia en «Rack».",
            Where: ModuleLabel(moduleId),
            RackConstruction: HeaderConstruction);

        /// <summary>
        /// The cabecera of one module, and its copy to <paramref name="copies"/>, each with the length of its module: all or nothing.
        /// <paramref name="notice"/> says the destinations left out. False with <see cref="LastError"/> when nothing was written.
        /// </summary>
        public bool WriteCabecera(string moduleId, RackFrameConfiguration cabecera, IReadOnlyList<string> copies, out string notice)
        {
            string left = null;
            var written = Recompose(false, system =>
            {
                if (cabecera == null) return "No hay cabecera que aplicar.";
                if (cabecera.Construction != HeaderConstruction) return "No se aplicó nada: un rack usa un solo tipo de cabecera, y esta es de otro.";
                var batch = new DynamicHeaderBatchState(); // one gesture: nothing of it is remembered
                var refusal = Run(system, batch, DynamicHeaderBatchRequest.Edit(cabecera, moduleId), out _);
                if (refusal != null || copies == null || copies.Count == 0) return refusal;

                batch.RememberSource(system, moduleId);
                batch.Targets.SetTargetModules(copies, system, batch.Generation);
                return Run(system, batch, DynamicHeaderBatchRequest.Distribute(batch.Source, batch.Targets, moduleId), out left);
            });
            notice = left;
            return written;
        }

        /// <summary>«Volver a la calculada» of one module, as «Calculada» of the classic editor: its length stays, without the mark of manual.</summary>
        public bool ResetCabecera(string moduleId) => Recompose(false, system =>
        {
            var module = Find(system, moduleId);
            if (module?.IsHeader != true) return NotACabecera;
            module.IsManualOverride = false;
            MakeCalculated(module);
            _builder.Refresh(system);
            return null;
        });

        /// <summary>The length and the type (cabecera or separador) of one module, as «Aplicar» of the classic editor.</summary>
        public bool WriteModule(string moduleId, double length, bool header) => Recompose(false, system =>
        {
            var module = Find(system, moduleId);
            if (module == null) return "Ese módulo ya no existe en el rack.";
            if (!double.IsFinite(length) || length <= 0.0) return "La longitud debe ser mayor que cero.";
            module.Length = length;
            module.IsManualOverride = true;
            module.IsCalculated = false;
            if (!header)
            {
                module.Kind = DynamicRackModuleKind.Separator;
                module.AssociatedFrameConfiguration = null;
                module.UseCalculatedHeaderConfiguration = true;
            }
            else
            {
                var index = system.Modules.IndexOf(module);
                module.Kind = index == 0 ? DynamicRackModuleKind.HeaderStart
                    : index == system.Modules.Count - 1 ? DynamicRackModuleKind.HeaderEnd
                    : DynamicRackModuleKind.HeaderIntermediate;
                if (module.AssociatedFrameConfiguration == null) MakeCalculated(module);
            }

            _builder.Refresh(system);
            return null;
        });

        private const string NotACabecera = "Ese módulo no es una cabecera del rack.";

        private void MakeCalculated(DynamicRackModule module)
        {
            module.UseCalculatedHeaderConfiguration = true;
            module.AssociatedFrameConfiguration = CalculatedCabecera(module);
        }

        private RackFrameConfiguration CalculatedCabecera(DynamicRackModule module) => _builder.BuildHeaderConfiguration(
            RackFrameTemplateCatalog.Default, RackHeaderPosts.FormedId(Catalog, PostCatalogId), HeaderHeight, Math.Max(module.Length, 1.0), PostPeralte);

        private static DynamicRackModule Find(DynamicRackSystem system, string moduleId)
            => string.IsNullOrWhiteSpace(moduleId) ? null : system?.Modules.FirstOrDefault(m => string.Equals(m?.ModuleId, moduleId, StringComparison.Ordinal));

        // PREPARE and MUTATE of the shared protocol: why nothing was applied, or null and the destinations it left out.
        private string Run(DynamicRackSystem system, DynamicHeaderBatchState batch, DynamicHeaderBatchRequest request, out string left)
        {
            left = null;
            var preparation = DynamicHeaderBatch.Prepare(system, batch, request);
            if (preparation.PreconditionFailure.HasValue) return "No se aplicó nada: el rack todavía no tiene geometría resuelta. Corrige primero los datos del rack.";
            var outcome = DynamicHeaderBatch.Apply(preparation, system, batch, _builder);
            if (outcome is HeaderBatchOutcome<DynamicHeaderAddress>.Rejected rejected) return "No se aplicó nada: " + Reason(rejected.Code);
            if (outcome is HeaderBatchOutcome<DynamicHeaderAddress>.Committed { Omitted.Count: > 0 } committed)
                left = "No la recibieron, porque no se dibujan: " + string.Join(", ", committed.Omitted.Select(o => ModuleLabel(o.Address.ModuleId))) + ".";
            return null;
        }

        private static string Reason(HeaderRejectionCode code)
        {
            switch (code)
            {
                case HeaderRejectionCode.NoApplicableTargets: return "ese módulo no se dibuja en ningún poste del rack.";
                case HeaderRejectionCode.DestinationInvalid: return "un destino tiene una longitud inválida.";
                case HeaderRejectionCode.SourceUnusable: return "la cabecera no es utilizable.";
                default: return "un destino ya no es una cabecera del rack.";
            }
        }
    }
}
