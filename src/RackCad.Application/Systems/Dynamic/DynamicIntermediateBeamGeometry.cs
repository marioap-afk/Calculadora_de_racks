using System;
using System.Collections.Generic;
using System.Linq;
using RackCad.Application.Catalogs;
using RackCad.Application.Geometry;
using RackCad.Domain.Systems.Dynamic;

namespace RackCad.Application.Systems.Dynamic
{
    /// <summary>One logical internal post that receives exactly one intermediate support beam.</summary>
    public readonly struct DynamicIntermediateBeamSupport
    {
        public DynamicIntermediateBeamSupport(double postAxisX, bool mirrored, double boundaryX)
        {
            PostAxisX = postAxisX;
            Mirrored = mirrored;
            BoundaryX = boundaryX;
        }

        /// <summary>Donde se DIBUJA el apoyo: el eje del poste, que en uno derivado y reforzado no es su frontera.</summary>
        public double PostAxisX { get; }

        public bool Mirrored { get; }

        /// <summary>
        /// La FRONTERA DE MODULOS a la que pertenece este apoyo — su identidad fisica.
        ///
        /// <para>
        /// En un poste derivado y REFORZADO el eje dibujado no cae en la frontera: el perfil primario arranca antes,
        /// a la distancia que da el punto del poste de su tipo de cabecera (FIN_POSTE en un poste formado, FIN_PATIN
        /// en un canal; I-72, decisiones §38). Es el <c>primaryMate.X</c> que recibe <c>Supports</c>.
        /// Preguntar «¿este apoyo esta dentro de la cama?» por el eje dibujado da la respuesta equivocada justo ahi.
        /// </para>
        /// </summary>
        public double BoundaryX { get; }
    }

    /// <summary>
    /// Resolves one support at every internal module boundary. The two system ends are excluded because IN/OUT
    /// beams occupy them. A boundary at a header's end is its mirrored second post; a boundary at a header's start
    /// is its normal first post. The separator-separator boundary is one reinforced logical post, so it keeps only
    /// the normal beam on the primary profile; the reinforcement must not reverse the bracket toward the other side.
    /// </summary>
    public static class DynamicIntermediateBeamGeometry
    {
        public static IReadOnlyList<double> AllowedPeraltes(RackCatalog catalog)
        {
            var profile = catalog?.BeamProfiles?.FirstOrDefault(entry => string.Equals(
                entry?.Id,
                DynamicRackDefaults.IntermediateBeamCatalogId,
                StringComparison.OrdinalIgnoreCase));
            return PeralteList.Parse(profile?.Peraltes);
        }

        /// <summary>
        /// Normalizes one editable PERALTE per load level against the section catalog. Missing or invalid values use
        /// 6 in when allowed, otherwise the first catalog value. This keeps legacy documents explicit and deterministic.
        /// </summary>
        public static IReadOnlyList<double> ResolvePeraltes(
            RackCatalog catalog,
            IEnumerable<double> requested,
            int levelCount)
        {
            var result = new List<double>();
            if (levelCount < 1)
            {
                return result;
            }

            var allowed = AllowedPeraltes(catalog);
            var values = requested?.ToList() ?? new List<double>();
            var fallback = allowed.FirstOrDefault(value => Math.Abs(value - DynamicRackDefaults.DefaultIntermediateBeamDepth) < 1e-6);
            if (fallback <= 0.0)
            {
                fallback = allowed.Count > 0 ? allowed[0] : DynamicRackDefaults.DefaultIntermediateBeamDepth;
            }

            for (var index = 0; index < levelCount; index++)
            {
                var candidate = index < values.Count ? values[index] : 0.0;
                if (allowed.Count > 0 && !allowed.Any(value => Math.Abs(value - candidate) < 1e-6))
                {
                    candidate = fallback;
                }
                else if (candidate <= 0.0)
                {
                    candidate = fallback;
                }

                result.Add(candidate);
            }

            return result;
        }

        public static double PeralteAt(DynamicRackFront front, int levelNumber)
            => front != null && levelNumber > 0 && levelNumber <= front.Levels.Count
                ? front.Levels[levelNumber - 1].IntermediateBeamDepth
                : front != null && levelNumber > 0 && levelNumber <= front.IntermediateBeamDepths.Count
                ? front.IntermediateBeamDepths[levelNumber - 1]
                : DynamicRackDefaults.DefaultIntermediateBeamDepth;

        public static string BeamIdAt(DynamicRackFront front, int levelNumber)
            => front != null && levelNumber > 0 && levelNumber <= front.Levels.Count
               && !string.IsNullOrWhiteSpace(front.Levels[levelNumber - 1].IntermediateBeamCatalogId)
                ? front.Levels[levelNumber - 1].IntermediateBeamCatalogId
                : DynamicRackDefaults.IntermediateBeamCatalogId;

        /// <summary>The lateral projection overlaps all transverse fronts, so its visible support is the largest
        /// configured PERALTE among fronts that actually reach this level.</summary>
        public static double PeralteAt(DynamicRackSystem system, int levelNumber)
        {
            if (system == null || levelNumber < 1)
            {
                return DynamicRackDefaults.DefaultIntermediateBeamDepth;
            }

            var projected = system.Fronts
                .Where(front => DynamicFrontActivation.EffectiveLoadLevels(front) >= levelNumber)
                .Select(front => PeralteAt(front, levelNumber))
                .DefaultIfEmpty(0.0)
                .Max();
            if (projected > 0.0)
            {
                return projected;
            }

            return levelNumber <= system.IntermediateBeamDepths.Count
                ? system.IntermediateBeamDepths[levelNumber - 1]
                : DynamicRackDefaults.DefaultIntermediateBeamDepth;
        }

        /// <summary>Peralte visible in one lateral post section: only fronts adjacent to that post participate.</summary>
        public static double PeralteAtPost(DynamicRackSystem system, int postIndex, int levelNumber)
        {
            if (system == null || levelNumber < 1)
            {
                return DynamicRackDefaults.DefaultIntermediateBeamDepth;
            }

            var projected = DynamicFrontGeometry.AdjacentFronts(system, postIndex)
                .Where(front => DynamicFrontActivation.EffectiveLoadLevels(front) >= levelNumber)
                .Select(front => PeralteAt(front, levelNumber))
                .DefaultIfEmpty(0.0)
                .Max();
            return projected > 0.0 ? projected : PeralteAt(system, levelNumber);
        }

        /// <summary>At a shared post the visible support follows the adjacent cell with the largest PERALTE.</summary>
        public static string BeamIdAtPost(DynamicRackSystem system, int postIndex, int levelNumber)
        {
            var selected = DynamicFrontGeometry.AdjacentFronts(system, postIndex)
                .Where(front => DynamicFrontActivation.EffectiveLoadLevels(front) >= levelNumber)
                .OrderByDescending(front => PeralteAt(front, levelNumber))
                .FirstOrDefault();
            return BeamIdAt(selected, levelNumber);
        }

        public static double PlantaPeralte(DynamicRackFront front)
            => front?.Levels?.Take(Math.Max(1, front.LoadLevels))
                   .Select(level => level.IntermediateBeamDepth)
                   .Where(value => value > 0.0)
                   .DefaultIfEmpty(DynamicRackDefaults.DefaultIntermediateBeamDepth)
                   .Max()
               ?? front?.IntermediateBeamDepths?.Take(Math.Max(1, front.LoadLevels))
                   .Where(value => value > 0.0)
                   .DefaultIfEmpty(DynamicRackDefaults.DefaultIntermediateBeamDepth)
                   .Max()
               ?? DynamicRackDefaults.DefaultIntermediateBeamDepth;

        /// <summary>Cuanto puede separarse la insercion de una pieza del final de su modulo (in).</summary>
        private const double BoundaryTolerance = 1.0;

        /// <summary>
        /// LA MANO de un larguero apoyado en una frontera de modulos: la decide el modulo que TERMINA ahi. Si es una
        /// CABECERA el larguero va espejado; si es un vano, en su orientacion normal.
        ///
        /// <para>
        /// Es la regla que este builder ya aplicaba a los largueros INTERMEDIOS, extraida para que pueda
        /// CONSUMIRSE. I-42 (correccion aislada 5B): el larguero de salida de una cama Push Back debe tener
        /// exactamente la orientacion que tendria un intermedio en esa misma posicion fisica, asi que consume ESTA
        /// funcion en vez de tener una regla propia. Una sola decision, dos consumidores.
        /// </para>
        /// </summary>
        public static bool HandAtBoundary(DynamicRackModule moduleEndingThere)
            => moduleEndingThere != null && moduleEndingThere.IsHeader;

        /// <summary>
        /// La mano de un larguero apoyado EN LA POSICION FISICA <paramref name="x"/>: la del modulo que termina ahi.
        /// Null cuando ningun modulo acaba en esa X, y entonces quien pregunta conserva lo que traia — nunca se
        /// inventa una orientacion.
        ///
        /// <para>
        /// La tolerancia es de una pulgada porque se compara la INSERCION de una pieza contra el final de un modulo:
        /// el bloque se apoya en esa frontera pero su punto de insercion lleva el pequeño desplazamiento del mate.
        /// Con modulos de decenas de pulgadas no hay ambiguedad.
        /// </para>
        /// </summary>
        public static bool? HandAtDepthX(DynamicRackSystem system, double x)
        {
            var modules = system?.Modules;
            if (modules == null)
            {
                return null;
            }

            foreach (var module in modules)
            {
                if (Math.Abs(module.EndX - x) <= BoundaryTolerance)
                {
                    // The post that closes the end of a Push Back structure is turned inward like the rear post of a
                    // cabecera (DynamicDepthGeometry.ClosingPostSide), so the larguero there takes the hand of a cabecera.
                    return HandAtBoundary(module)
                           || DynamicDepthGeometry.ClosingPostSide(system, module.EndX) == DynamicClosingPostSide.End;
                }
            }

            return null;
        }

        public static IReadOnlyList<DynamicIntermediateBeamSupport> Supports(DynamicRackSystem system, Point2D primaryMate)
            => Supports(system, primaryMate, null);

        /// <param name="system">El rack.</param>
        /// <param name="primaryMate">
        /// Lo que el perfil primario de un poste derivado y reforzado arranca antes de su frontera. Lo da
        /// <see cref="DynamicDerivedPostGeometry.PrimaryMate"/> para el tipo de cabecera del rack: nadie lo nombra aqui.
        /// </param>
        /// <param name="front">El frente cuyas posiciones de fondo se apoyan; <c>null</c> para todo el fondo.</param>
        public static IReadOnlyList<DynamicIntermediateBeamSupport> Supports(
            DynamicRackSystem system,
            Point2D primaryMate,
            DynamicRackFront front)
        {
            var result = new List<DynamicIntermediateBeamSupport>();
            if (system == null)
            {
                return result;
            }

            var modules = system.Modules.Where(module => module.Length > 0.0
                && (front == null
                    || (module.Index + 1 >= front.DepthStartPosition
                        && module.Index + 1 < front.DepthStartPosition + front.PalletsDeep))).ToList();
            for (var index = 1; index < modules.Count; index++)
            {
                var previous = modules[index - 1];
                var current = modules[index];
                var mirrored = HandAtBoundary(previous);
                var postAxisX = !previous.IsHeader && !current.IsHeader
                    ? DynamicDerivedPostGeometry.Resolve(
                        current.StartX,
                        system.DerivedPostReinforced,
                        primaryMate).PrimaryOrigin.X
                    : current.StartX;
                result.Add(new DynamicIntermediateBeamSupport(postAxisX, mirrored, current.StartX));
            }

            return result;
        }
    }
}
