using System.Collections.Generic;
using RackCad.Application.Catalogs;
using RackCad.Application.Systems.Dynamic;
using RackCad.Domain.Systems.Dynamic;
using RackCad.Domain.Systems.PushBack;

namespace RackCad.Application.Systems.PushBack
{
    /// <summary>
    /// I-41 (PB-015) — LAS colocaciones de largueros de extremo de Push Back. Compone
    /// <see cref="DynamicLoadBeamGeometry.Placements(DynamicRackSystem, DynamicRackFront)"/> como CAJA NEGRA y le
    /// cambia una sola cosa: la X del larguero de ENTRADA (el posterior), que deja de ser el <c>EndX</c> del frente y
    /// pasa a ser la de la celda, resuelta por <see cref="PushBackCellDepth.RearX"/>.
    ///
    /// <para>
    /// Existe para que ese cambio ocurra en UN sitio. Antes de I-41 los tres consumidores de Push Back —las
    /// elevaciones, los dos largueros de extremo y el tope posterior— llamaban cada uno a la geometria dinamica; si
    /// cada uno aplicara el fondo por celda por su cuenta, bastaria con que uno se olvidara para que el tope quedase
    /// colgado de un larguero que ya no esta ahi.
    /// </para>
    /// <para>
    /// El extremo BAJO no se toca: los dos extremos de una calle Push Back comparten el pasillo, asi que el larguero
    /// de entrada/salida sigue en el arranque del frente independientemente de lo profundo que sea el nivel.
    /// </para>
    /// <para>
    /// I-72 A-14 — la X de ese larguero es donde se DIBUJA, y en un rack estructural no siempre es la frontera donde
    /// acaba la cama: sobre un poste derivado y reforzado va en el origen del poste
    /// (<see cref="PushBackHighEndBeamGeometry.OriginX"/>). Por eso se pide el catalogo: sin el no se sabe cuanto mide
    /// el patin. Quien necesite la FRONTERA —la mano, los apoyos— la pide con <see cref="RearBoundaryX"/>.
    /// </para>
    /// El Dinamico no pasa por aqui y su geometria no se modifica.
    /// </summary>
    public static class PushBackPlacements
    {
        /// <summary>
        /// Las colocaciones del frente con la X del posterior ya resuelta por celda. Sin frente (lateral no
        /// seccionado) devuelve las dinamicas tal cual: no hay celda a la que preguntar, y la referencia es el rack
        /// entero, exactamente como antes de I-41.
        /// </summary>
        public static IReadOnlyList<DynamicLoadBeamPlacement> Resolve(
            PushBackSystem system, DynamicRackFront front, RackCatalog catalog)
        {
            var structure = system?.Structure;
            var placements = DynamicLoadBeamGeometry.Placements(structure, front);
            if (structure == null || front == null)
            {
                return placements;
            }

            var result = new List<DynamicLoadBeamPlacement>(placements.Count);
            foreach (var placement in placements)
            {
                if (!placement.IsEntrance)
                {
                    result.Add(placement);
                    continue;
                }

                var rearX = PushBackCellDepth.RearX(system, front, placement.LevelNumber);
                result.Add(new DynamicLoadBeamPlacement(
                    placement.LevelNumber,
                    true,
                    PushBackHighEndBeamGeometry.OriginX(structure, catalog, rearX),
                    placement.Y,
                    placement.MirroredX,
                    placement.BeamCatalogId,
                    placement.BeamDepth,
                    placement.BeamLength));
            }

            return result;
        }

        /// <summary>
        /// La FRONTERA de modulos donde acaba la cama de una colocacion alta: la identidad de ese extremo, que decide
        /// la mano de su larguero. No es donde el larguero se dibuja (I-72 A-14): sobre un poste derivado y reforzado
        /// de un rack estructural se dibuja un patin antes. Sin frente no hay celda y la colocacion ya es la frontera.
        /// </summary>
        public static double RearBoundaryX(PushBackSystem system, DynamicRackFront front, DynamicLoadBeamPlacement placement)
            => front == null || system?.Structure == null
                ? placement.X
                : PushBackCellDepth.RearX(system, front, placement.LevelNumber);
    }
}
