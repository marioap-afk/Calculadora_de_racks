using System;
using System.Collections.Generic;
using Autodesk.AutoCAD.ApplicationServices;
using Autodesk.AutoCAD.DatabaseServices;
using RackCad.Application.Drawing;
using RackCad.Application.RackFrames;
using RackCad.Application.Systems.Shared;
using RackCad.Domain.RackFrames;
using RackCad.Plugin.Systems.Selective;
using RackCad.Plugin.Systems.Shared;

namespace RackCad.Plugin.Drawing
{
    /// <summary>
    /// Draws the PLANTA (top-down) view of a cabecera — the post footprints, plates and the collapsed celosía — as a
    /// single block, jig-placed, with the rack payload embedded on the block DEFINITION so every copy shares it and
    /// RACKEDITAR can reopen it. Mirrors <c>SelectiveFrontalDrawService</c> (loose instances → plan → block).
    /// </summary>
    public sealed class PlantaHeaderDrawService
    {
        private readonly PlantaHeaderLayoutBuilder builder = new PlantaHeaderLayoutBuilder();
        private readonly LateralHeaderDrawer drawer = new LateralHeaderDrawer();

        public HeaderPlacementResult DrawAndPlace(Document document, RackFrameConfiguration config, string payloadJson = null, string rackName = null)
            => ViewBlockDraw.DrawAndPlace(
                document,
                config != null,
                "No hay configuracion para dibujar.",
                drawer,
                catalog => new HeaderRunPlan(new List<HeaderGroup>(), builder.Build(config, catalog)),
                () => BlockName(rackName),
                payloadJson);

        /// <summary>Redraw an existing planta block DEFINITION in place (all copies update on regen).</summary>
        public HeaderPlacementResult RedrawInPlace(Document document, ObjectId blockId, RackFrameConfiguration config, string payloadJson, bool regen = true)
            => ViewBlockDraw.RedrawInPlace(
                document,
                blockId,
                config != null && !blockId.IsNull,
                "No hay cabecera para actualizar.",
                drawer,
                catalog => new HeaderRunPlan(new List<HeaderGroup>(), builder.Build(config, catalog)),
                payloadJson,
                regen);

        /// <summary>
        /// I-72 (ADR-0053) — redraws the PLANTA view of a STRUCTURAL BOLTED cabecera in place, from a model that is
        /// ALREADY resolved (<see cref="StructuralCabeceraDraw"/>): the same resolution the lateral is drawn from.
        /// The methods above keep building the formed cabecera and do not dispatch by construction.
        /// </summary>
        public HeaderPlacementResult RedrawStructuralInPlace(Document document, ObjectId blockId, StructuralCabeceraModel model, string payloadJson, bool regen = true)
            => ViewBlockDraw.RedrawInPlace(
                document,
                blockId,
                model != null && !blockId.IsNull,
                "No hay cabecera para actualizar.",
                drawer,
                catalog => new HeaderRunPlan(new List<HeaderGroup>(), model.Planta),
                payloadJson,
                regen);

        /// <summary>PREPARE of the same redraw by a change of variables (I-74 Lote 20).</summary>
        internal PreparedViewRedraw PrepareStructuralRedraw(Database database, ObjectId blockId, StructuralCabeceraModel model, string payloadJson)
            => ViewBlockDraw.PrepareRedraw(database, blockId, model != null && !blockId.IsNull,
                "No hay cabecera para actualizar.", drawer,
                catalog => new HeaderRunPlan(new List<HeaderGroup>(), model.Planta), payloadJson);

        internal PreparedViewRedraw PrepareRedraw(Database database, ObjectId blockId, RackFrameConfiguration config, string payloadJson)
            => ViewBlockDraw.PrepareRedraw(database, blockId, config != null && !blockId.IsNull,
                "No hay cabecera para actualizar.", drawer,
                catalog => new HeaderRunPlan(new List<HeaderGroup>(), builder.Build(config, catalog)), payloadJson);

        internal LateralHeaderDrawOutcome RedrawInTransaction(Database database, Transaction transaction,
            PreparedViewRedraw prepared, out IReadOnlyCollection<ObjectId> staleDefinitions)
            => ViewBlockDraw.RedrawInTransaction(database, transaction, prepared, out staleDefinitions);

        private static string BlockName(string rackName)
            => RackViewBaseName.CabeceraPlanta(rackName);
    }
}
