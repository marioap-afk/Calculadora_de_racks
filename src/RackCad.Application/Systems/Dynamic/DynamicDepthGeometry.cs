using System;
using System.Collections.Generic;
using System.Linq;
using RackCad.Domain.Systems.Dynamic;

namespace RackCad.Application.Systems.Dynamic
{
    /// <summary>Resolved longitudinal range of one transverse front in the shared structural grid.</summary>
    public readonly struct DynamicDepthRange
    {
        public DynamicDepthRange(int startPosition, int palletsDeep)
        {
            StartPosition = startPosition;
            PalletsDeep = palletsDeep;
        }

        public int StartPosition { get; }
        public int PalletsDeep { get; }
        public int EndPosition => StartPosition + PalletsDeep - 1;

        public bool Contains(int position)
            => position >= StartPosition && position <= EndPosition;

        public bool Contains(DynamicDepthRange other)
            => Contains(other.StartPosition) && Contains(other.EndPosition);
    }

    /// <summary>
    /// I-42 — lo que una linea fisica transversal cubre a lo largo de la profundidad: uno o varios tramos.
    ///
    /// <para>
    /// Un rack de un solo sentido tiene siempre UN tramo y esto se comporta igual que el rango de siempre. Un rack
    /// compuesto puede tener dos —el de cada lado— con profundidad sin usar en medio, y por eso la pregunta que
    /// responden los materializadores no es «entre que dos posiciones» sino «esta ESTA posicion cubierta».
    /// </para>
    /// </summary>
    public sealed class DynamicDepthCoverage
    {
        private readonly IReadOnlyList<DynamicDepthRange> segments;

        public DynamicDepthCoverage(IReadOnlyList<DynamicDepthRange> segments)
        {
            this.segments = Normalize(segments);
        }

        /// <summary>
        /// Los tramos se FUSIONAN cuando se solapan o se tocan, de modo que la cobertura queda en tramos minimos y
        /// disjuntos. Sin esto un poste de frontera se contaria una vez por frente adyacente en vez de una vez por
        /// tramo: dos frentes que comparten la misma profundidad son UNA sola linea continua, no dos.
        /// </summary>
        private static IReadOnlyList<DynamicDepthRange> Normalize(IReadOnlyList<DynamicDepthRange> source)
        {
            var ordered = (source ?? Array.Empty<DynamicDepthRange>())
                .Where(segment => segment.PalletsDeep > 0)
                .OrderBy(segment => segment.StartPosition)
                .ThenBy(segment => segment.EndPosition)
                .ToList();

            var result = new List<DynamicDepthRange>();
            foreach (var segment in ordered)
            {
                if (result.Count == 0)
                {
                    result.Add(segment);
                    continue;
                }

                var last = result[result.Count - 1];
                if (segment.StartPosition > last.EndPosition + 1)
                {
                    result.Add(segment);
                    continue;
                }

                var end = Math.Max(last.EndPosition, segment.EndPosition);
                result[result.Count - 1] = new DynamicDepthRange(
                    last.StartPosition, end - last.StartPosition + 1);
            }

            return result;
        }

        /// <summary>Los tramos cubiertos, tal cual los declararon los frentes.</summary>
        public IReadOnlyList<DynamicDepthRange> Segments => segments;

        /// <summary>True si la cobertura no tiene ningun tramo.</summary>
        public bool IsEmpty => segments.Count == 0;

        /// <summary>La primera posicion cubierta.</summary>
        public int StartPosition => segments.Count == 0 ? 1 : segments.Min(segment => segment.StartPosition);

        /// <summary>La ultima posicion cubierta.</summary>
        public int EndPosition => segments.Count == 0 ? 0 : segments.Max(segment => segment.EndPosition);

        /// <summary>Si una posicion concreta esta cubierta por alguno de los tramos.</summary>
        public bool Contains(int position) => segments.Any(segment => segment.Contains(position));
    }

    /// <summary>
    /// Shared pallet-flow depth contract. The shortest front owns the two +6 in end allowances and the standard
    /// header/separator pattern. Every longer front must contain that base range and only extends the pattern; its
    /// own first/last position therefore may remain a separator.
    /// </summary>
    public sealed class DynamicDepthLayout
    {
        public DynamicDepthLayout(
            DynamicDepthRange baseRange,
            int totalPositions,
            IReadOnlyList<DynamicDepthRange> frontRanges,
            DynamicDepthPattern pattern = DynamicDepthPattern.PalletFlow)
        {
            BaseRange = baseRange;
            TotalPositions = totalPositions;
            FrontRanges = frontRanges ?? Array.Empty<DynamicDepthRange>();
            Pattern = pattern;
        }

        public DynamicDepthRange BaseRange { get; }
        public int TotalPositions { get; }
        public IReadOnlyList<DynamicDepthRange> FrontRanges { get; }

        /// <summary>The header/separator recipe this layout follows: the pallet-flow one unless the system asks otherwise.</summary>
        public DynamicDepthPattern Pattern { get; }

        /// <summary>The same layout under another recipe. Nothing else changes: the ranges and allowances are the same.</summary>
        public DynamicDepthLayout WithPattern(DynamicDepthPattern pattern)
            => pattern == Pattern ? this : new DynamicDepthLayout(BaseRange, TotalPositions, FrontRanges, pattern);

        public bool IsAllowancePosition(int position)
            => position == BaseRange.StartPosition || position == BaseRange.EndPosition;

        public bool IsHeaderPosition(int position)
        {
            if (position >= BaseRange.StartPosition && position <= BaseRange.EndPosition)
            {
                return IsBaseHeaderPosition(position - BaseRange.StartPosition + 1, BaseRange.PalletsDeep, Pattern);
            }

            var distance = position < BaseRange.StartPosition
                ? BaseRange.StartPosition - position
                : position - BaseRange.EndPosition;
            return distance % 2 == 0;
        }

        public static bool IsBaseHeaderPosition(int position, int palletsDeep)
            => IsBaseHeaderPosition(position, palletsDeep, DynamicDepthPattern.PalletFlow);

        /// <summary>
        /// Whether the module at <paramref name="position"/> (1-indexed) of a base range of <paramref name="palletsDeep"/> is
        /// a cabecera. Two pallets deep is the only depth where the recipes differ: the pallet flow puts two end cabeceras
        /// back to back, and the Push Back puts cabecera-separador, the separator closed at the rear by a post (the boundary
        /// post every view and the BOM already derive at the end of a range that ends in a separator). Owner, 2026-12-09.
        /// </summary>
        public static bool IsBaseHeaderPosition(int position, int palletsDeep, DynamicDepthPattern pattern)
        {
            if (palletsDeep == 2)
            {
                return pattern != DynamicDepthPattern.PushBack || position == 1;
            }

            if (palletsDeep % 2 == 1)
            {
                return position % 2 == 1;
            }

            var doublingStart = 2 * (palletsDeep / 4);
            return position <= doublingStart
                ? position % 2 == 1
                : (position - doublingStart) % 2 == 0;
        }
    }

    /// <summary>
    /// Which side of a boundary post a CLOSING post faces (<see cref="DynamicDepthGeometry.ClosingPostSide"/>).
    /// </summary>
    public enum DynamicClosingPostSide
    {
        /// <summary>Not a closing post: the boundary post keeps its historic placement, on the boundary facing +X.</summary>
        None = 0,

        /// <summary>It closes the START of a separator (its structure lies at +X): it faces +X from the boundary.</summary>
        Start = 1,

        /// <summary>It closes the END of a separator (its structure lies at -X): it is mirrored, facing -X from the boundary.</summary>
        End = 2
    }

    /// <summary>
    /// Si los rangos de profundidad de los frentes deben ANIDAR unos en otros.
    /// </summary>
    public enum DynamicDepthNesting
    {
        /// <summary>
        /// Contrato historico del sistema Dinamico: todo frente contiene el rango del frente con menos fondos. Es lo
        /// que sostiene su patron de cabeceras y separadores, y NO se relaja para el.
        /// </summary>
        Required = 0,

        /// <summary>
        /// I-42 — el Push Back COMPUESTO. Con dos lados enfrentados una ranura puede vivir solo en la mitad de A
        /// (rango pegado al arranque) y otra solo en la mitad de B (rango pegado al final): ninguna contiene a la
        /// otra y las dos son fisicamente reales sobre UNA sola estructura. Solo se relaja el ANIDAMIENTO; el resto
        /// de invariantes —minimo de dos fondos, posicion inicial valida y que alguna ranura arranque en 1— siguen
        /// exigiendose igual.
        /// </summary>
        NotRequired = 1
    }

    public static class DynamicDepthGeometry
    {
        public static DynamicDepthLayout Resolve(
            IEnumerable<DynamicRackFrontDesign> fronts,
            int legacyPalletsDeep)
            => Resolve(fronts, legacyPalletsDeep, DynamicDepthNesting.Required);

        public static DynamicDepthLayout Resolve(
            IEnumerable<DynamicRackFrontDesign> fronts,
            int legacyPalletsDeep,
            DynamicDepthNesting nesting)
        {
            var source = fronts?.Where(front => front != null).ToList()
                         ?? new List<DynamicRackFrontDesign>();
            if (source.Count == 0)
            {
                source.Add(new DynamicRackFrontDesign
                {
                    PalletsDeep = Math.Max(2, legacyPalletsDeep),
                    DepthStartPosition = 1
                });
            }

            var fallback = Math.Max(2, legacyPalletsDeep);
            var ranges = source.Select(front => new DynamicDepthRange(
                    front.DepthStartPosition.GetValueOrDefault(1),
                    front.PalletsDeep.GetValueOrDefault(fallback)))
                .ToList();
            if (ranges.Any(range => range.StartPosition < 1 || range.PalletsDeep < 2))
            {
                throw new ArgumentException("Cada frente requiere al menos 2 fondos y una posición inicial >= 1.");
            }

            if (ranges.Min(range => range.StartPosition) != 1)
            {
                throw new ArgumentException("Al menos un frente debe comenzar en la posición de fondo 1.");
            }

            var minimum = ranges.Min(range => range.PalletsDeep);
            var baseRanges = ranges.Where(range => range.PalletsDeep == minimum).ToList();
            var baseRange = baseRanges[0];
            if (nesting == DynamicDepthNesting.Required)
            {
                if (baseRanges.Any(range => range.StartPosition != baseRange.StartPosition))
                {
                    throw new ArgumentException("Los frentes con el menor número de fondos deben compartir la misma posición inicial.");
                }

                if (ranges.Any(range => !range.Contains(baseRange)))
                {
                    throw new ArgumentException("Cada frente debe contener la estructura completa del frente con menos fondos.");
                }
            }
            else
            {
                // I-42: sin anidamiento el rango BASE deja de poder describir un patron comun, asi que se toma el
                // rango que arranca en la posicion 1 y llega mas lejos — el que gobierna el patron de cabeceras del
                // arranque. Es metadato (BaseDepthStartPosition/BasePalletsDeep): ninguna geometria lo consume.
                baseRange = ranges
                    .Where(range => range.StartPosition == 1)
                    .OrderByDescending(range => range.PalletsDeep)
                    .DefaultIfEmpty(baseRange)
                    .First();
            }

            return new DynamicDepthLayout(
                baseRange,
                ranges.Max(range => range.EndPosition),
                ranges);
        }

        public static DynamicDepthLayout Resolve(DynamicRackSystem system)
            => Resolve(system, DynamicDepthNesting.Required);

        public static DynamicDepthLayout Resolve(DynamicRackSystem system, DynamicDepthNesting nesting)
        {
            if (system == null)
            {
                return new DynamicDepthLayout(new DynamicDepthRange(1, 2), 0, Array.Empty<DynamicDepthRange>());
            }

            var designs = system.Fronts.Select(front => new DynamicRackFrontDesign
            {
                PalletsDeep = front?.PalletsDeep > 0 ? front.PalletsDeep : system.PalletsDeep,
                DepthStartPosition = front?.DepthStartPosition > 0 ? front.DepthStartPosition : 1
            });
            return Resolve(designs, system.PalletsDeep, nesting);
        }

        public static DynamicDepthRange AtPost(DynamicRackSystem system, int postIndex)
        {
            var coverage = CoverageAtPost(system, postIndex);
            return new DynamicDepthRange(
                coverage.StartPosition, coverage.EndPosition - coverage.StartPosition + 1);
        }

        /// <summary>
        /// Los TRAMOS de profundidad que un frente ocupa realmente. Sin tramos declarados es su rango continuo de
        /// siempre, que es el caso de todo rack de un solo sentido.
        /// </summary>
        public static IReadOnlyList<DynamicDepthRange> SegmentsOf(DynamicRackFront front)
        {
            if (front == null)
            {
                return Array.Empty<DynamicDepthRange>();
            }

            if (front.DepthSegments.Count == 0)
            {
                return new[] { new DynamicDepthRange(front.DepthStartPosition, front.PalletsDeep) };
            }

            return front.DepthSegments
                .Where(segment => segment.Positions > 0)
                .Select(segment => new DynamicDepthRange(segment.StartPosition, segment.Positions))
                .ToList();
        }

        /// <summary>
        /// ERROR 4 (I-42) — la ENVOLVENTE LONGITUDINAL que una LINEA FISICA TRANSVERSAL tiene que sostener: la union
        /// de lo que demandan los frentes FISICAMENTE ADYACENTES a esa linea, y nada mas.
        ///
        /// <para>
        /// La linea exterior de un frente corto termina donde termina ESE frente; una linea intermedia se extiende
        /// hasta donde llegue el mas profundo de los dos frentes que separa. Un frente remoto no la alarga: la
        /// envolvente no es el maximo del rack.
        /// </para>
        /// <para>
        /// Devuelve una COBERTURA y no un rango porque en un rack compuesto no tiene por que ser continua: un frente
        /// presente en los dos lados demanda profundidad pegada al arranque y pegada al final, y entre las dos puede
        /// quedar estructura que ese frente no usa. Con un solo tramo —todo rack de un sentido— la cobertura es
        /// exactamente el rango de siempre.
        /// </para>
        /// </summary>
        public static DynamicDepthCoverage CoverageAtPost(DynamicRackSystem system, int postIndex)
        {
            var adjacent = DynamicFrontGeometry.AdjacentFronts(system, postIndex);
            if (adjacent.Count == 0)
            {
                return new DynamicDepthCoverage(
                    new[] { new DynamicDepthRange(1, Math.Max(0, system?.PalletsDeep ?? 0)) });
            }

            return new DynamicDepthCoverage(adjacent.SelectMany(SegmentsOf).ToList());
        }

        /// <summary>
        /// I-42 (A1B-D5, contrato del dueño) — LA COBERTURA DE ALMACENAMIENTO de una linea: lo que declaran los
        /// frentes adyacentes que DE VERDAD ALMACENAN, y nada mas.
        ///
        /// <para>
        /// No sustituye a <see cref="CoverageAtPost"/>, que responde otra pregunta: que tiene que SOSTENER esa linea.
        /// Las dos son ciertas a la vez y son distintas — una ranura en blanco en los dos lados conserva su claro y
        /// su columna, asi que la linea sigue teniendo continuidad ESTRUCTURAL, pero no hay ahi ninguna posicion de
        /// almacenamiento que proteger.
        /// </para>
        /// <para>
        /// <b>Lo que corrige.</b> La applicabilidad automatica de la seguridad preguntaba por la cobertura
        /// estructural, que incluye a los frentes en blanco. Medido en un rack de 4 ranuras con la 1 en blanco en los
        /// DOS lados: en sus dos fronteras la cobertura estructural era 1-4 + 8-9 —el tramo 8-9 lo aportaba el frente
        /// en blanco— y de ahi salia una cara del lado que no almacena ahi, con su bota automatica y, en el caso
        /// simetrico, su defensa automatica. La cobertura de almacenamiento de esas mismas lineas es solo 1-4.
        /// </para>
        /// </summary>
        public static DynamicDepthCoverage StorageCoverageAtPost(DynamicRackSystem system, int postIndex)
        {
            var adjacent = DynamicFrontGeometry.AdjacentFronts(system, postIndex);
            if (adjacent.Count == 0)
            {
                // Sin frentes declarados no hay nada que decidir: se conserva el rango historico del rack, que es lo
                // que responde <see cref="CoverageAtPost"/> en ese mismo caso.
                return new DynamicDepthCoverage(
                    new[] { new DynamicDepthRange(1, Math.Max(0, system?.PalletsDeep ?? 0)) });
            }

            // Un frente EN BLANCO conserva su estructura pero no almacena: su tramo no es cobertura de almacenamiento.
            var storing = adjacent
                .Where(front => DynamicFrontActivation.EffectiveLoadLevels(front) > 0)
                .ToList();
            return new DynamicDepthCoverage(storing.SelectMany(SegmentsOf).ToList());
        }

        /// <summary>El rango envolvente de la cobertura de ALMACENAMIENTO de una linea (vacio si no almacena nada).</summary>
        public static DynamicDepthRange StorageAtPost(DynamicRackSystem system, int postIndex)
        {
            var coverage = StorageCoverageAtPost(system, postIndex);
            return coverage.IsEmpty
                ? new DynamicDepthRange(1, 0)
                : new DynamicDepthRange(
                    coverage.StartPosition, coverage.EndPosition - coverage.StartPosition + 1);
        }

        public static IReadOnlyList<DynamicRackModule> ModulesInRange(
            DynamicRackSystem system,
            DynamicDepthRange range)
            => system?.Modules.Where(module => range.Contains(module.Index + 1)).ToList()
               ?? (IReadOnlyList<DynamicRackModule>)Array.Empty<DynamicRackModule>();

        /// <summary>Los modulos que una COBERTURA alcanza, en orden. Un tramo sin usar no aporta ninguno.</summary>
        public static IReadOnlyList<DynamicRackModule> ModulesInCoverage(
            DynamicRackSystem system,
            DynamicDepthCoverage coverage)
            => system != null && coverage != null
                ? system.Modules.Where(module => coverage.Contains(module.Index + 1)).ToList()
                : (IReadOnlyList<DynamicRackModule>)Array.Empty<DynamicRackModule>();

        /// <summary>
        /// A front range may begin or end in a separator. That does not turn the module into a header, but the
        /// separator still needs a physical endpoint post on that transverse line.
        /// </summary>
        /// <summary>
        /// Los postes de frontera de una COBERTURA: los de cada uno de sus tramos. Un rack compuesto tiene dos
        /// tramos por linea y por tanto puede necesitar cuatro fronteras, no dos.
        /// </summary>
        public static IReadOnlyList<double> BoundaryPostOffsets(
            DynamicRackSystem system,
            DynamicDepthCoverage coverage)
        {
            var result = new List<double>();
            if (system == null || coverage == null)
            {
                return result;
            }

            foreach (var segment in coverage.Segments)
            {
                foreach (var offset in BoundaryPostOffsets(system, segment))
                {
                    if (!result.Any(existing => Math.Abs(existing - offset) <= 1e-6))
                    {
                        result.Add(offset);
                    }
                }
            }

            return result;
        }

        public static IReadOnlyList<double> BoundaryPostOffsets(
            DynamicRackSystem system,
            DynamicDepthRange range)
        {
            var result = new List<double>();
            if (system == null)
            {
                return result;
            }

            var first = system.Modules.FirstOrDefault(module => module.Index + 1 == range.StartPosition);
            var last = system.Modules.FirstOrDefault(module => module.Index + 1 == range.EndPosition);
            if (first != null && !first.IsHeader)
            {
                result.Add(first.StartX);
            }

            if (last != null && !last.IsHeader && (result.Count == 0 || Math.Abs(last.EndX - result[0]) > 1e-6))
            {
                result.Add(last.EndX);
            }

            // A separator that ends (or starts) at the gap of a Push Back composite is closed there by a post too: the gap is
            // no structure, so that edge is the end of its side exactly like the end of a range. Without it, a side two deep
            // (cabecera-separador-poste, Owner 2026-12-09) left its separator hanging at the gap. A separator next to a
            // central separator is not asked here: two separators already derive their shared post.
            foreach (var module in system.Modules.Where(module => module != null
                                                                  && module.Kind == DynamicRackModuleKind.Separator
                                                                  && module.Index + 1 >= range.StartPosition
                                                                  && module.Index + 1 <= range.EndPosition))
            {
                var previous = module.Index > 0 && module.Index - 1 < system.Modules.Count ? system.Modules[module.Index - 1] : null;
                var next = module.Index + 1 < system.Modules.Count ? system.Modules[module.Index + 1] : null;
                if (previous?.Kind == DynamicRackModuleKind.Gap && !result.Any(existing => Math.Abs(existing - module.StartX) <= 1e-6))
                {
                    result.Add(module.StartX);
                }

                if (next?.Kind == DynamicRackModuleKind.Gap && !result.Any(existing => Math.Abs(existing - module.EndX) <= 1e-6))
                {
                    result.Add(module.EndX);
                }
            }

            return result;
        }

        /// <summary>
        /// Whether the boundary post at <paramref name="boundaryX"/> CLOSES its structure, and from which side. Owner,
        /// 2026-12-09, testing the Push Back two deep: «el poste está apuntando hacia afuera, cuando debería de apuntar hacia
        /// adentro, el extremo del poste debe de cumplir con la longitud del sistema, además de ir reforzado». A closing post is
        /// built like the rear post of a reinforced cabecera: its outer face on the boundary, turned toward the separator it
        /// closes, the reinforcement one profile further in (<see cref="DynamicDerivedPostGeometry.ResolveClosing"/>).
        ///
        /// <para>
        /// It is asked only in a Push Back structure (<see cref="DynamicRackSystem.DepthPattern"/>), and only at the REAR of a
        /// side, where nothing continues past the separator: the end of a one-sided structure, or either edge of the gap of a
        /// composite (a gap of no length is no edge). The entrance is not a rear: the start of the structure, and in a
        /// composite (the one that declares its interior span, <see cref="DynamicRackSystem.InteriorFaceStartX"/>) its end
        /// too, which is the entrance of side B. Every other boundary post — the entrance, the end of a shorter front where a
        /// cabecera or a separator goes on, and every boundary post of a Dinamico — keeps its historic placement
        /// (<see cref="DynamicClosingPostSide.None"/>).
        /// </para>
        /// </summary>
        public static DynamicClosingPostSide ClosingPostSide(DynamicRackSystem system, double boundaryX)
        {
            if (system?.Modules == null || system.DepthPattern != DynamicDepthPattern.PushBack)
            {
                return DynamicClosingPostSide.None;
            }

            var composite = system.InteriorFaceStartX.HasValue && system.InteriorFaceEndX.HasValue;
            var modules = system.Modules;
            for (var index = 0; index < modules.Count; index++)
            {
                var module = modules[index];
                if (module == null || module.Kind != DynamicRackModuleKind.Separator || module.Length <= 0.0)
                {
                    continue;
                }

                var previous = index > 0 ? modules[index - 1] : null;
                var next = index + 1 < modules.Count ? modules[index + 1] : null;
                if (Math.Abs(module.EndX - boundaryX) <= 1e-6 && (IsGap(next) || (next == null && !composite)))
                {
                    return DynamicClosingPostSide.End;
                }

                if (Math.Abs(module.StartX - boundaryX) <= 1e-6 && IsGap(previous))
                {
                    return DynamicClosingPostSide.Start;
                }
            }

            return DynamicClosingPostSide.None;

            static bool IsGap(DynamicRackModule neighbour)
                => neighbour?.Kind == DynamicRackModuleKind.Gap && neighbour.Length > 1e-6;
        }

        public static void ResolveCoordinates(DynamicRackSystem system)
        {
            if (system == null)
            {
                return;
            }

            foreach (var front in system.Fronts.Where(front => front != null))
            {
                var first = system.Modules.FirstOrDefault(module => module.Index + 1 == front.DepthStartPosition);
                var lastPosition = front.DepthStartPosition + front.PalletsDeep - 1;
                var last = system.Modules.FirstOrDefault(module => module.Index + 1 == lastPosition);
                front.StartX = first?.StartX ?? 0.0;
                front.EndX = last?.EndX ?? front.StartX;
            }
        }

        public static bool Matches(DynamicRackSystem system, DynamicDepthLayout layout)
        {
            if (system == null || layout == null || system.Modules.Count != layout.TotalPositions)
            {
                return false;
            }

            if (system.BaseDepthStartPosition != layout.BaseRange.StartPosition
                || system.BasePalletsDeep != layout.BaseRange.PalletsDeep)
            {
                return false;
            }

            // A Push Back two deep saved with the pallet-flow recipe (two cabeceras back to back) has the same count and
            // base as the Push Back recipe, so only its kinds tell it apart. The user never chooses a module's kind, so a
            // kind that disagrees with the recipe is that old rule, and the editor rebuilds it. Only that case is asked:
            // every other depth has the same recipe in both systems.
            if (layout.Pattern == DynamicDepthPattern.PushBack && layout.BaseRange.PalletsDeep == 2)
            {
                for (var position = layout.BaseRange.StartPosition; position <= layout.BaseRange.EndPosition; position++)
                {
                    var module = system.Modules[position - 1];
                    if (module == null || module.IsHeader != layout.IsHeaderPosition(position))
                    {
                        return false;
                    }
                }
            }

            return true;
        }
    }
}
