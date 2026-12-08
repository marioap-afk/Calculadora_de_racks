using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using RackCad.Application.Catalogs;
using RackCad.Application.Drawing;
using RackCad.Application.Geometry;
using RackCad.Domain.RackFrames;
using RackCad.Domain.Systems.Selective;

namespace RackCad.Application.RackFrames
{
    /// <summary>
    /// The ONE resolver of the structural bolted cabecera (ADR-0053; Proposal I-72, A-4). It turns a configuration
    /// and the catalog into the whole cabecera — lattice plates, holes, members and their two lengths, in LATERAL and
    /// in PLANTA — or into the list of reasons why it cannot. The drawing, the BOM and the editor consume its result;
    /// none of them recomputes a number of it.
    ///
    /// Three rules shape everything here:
    /// <list type="bullet">
    ///   <item>the height is the post length as written; a plate's elevation is its lower edge and is never snapped
    ///   to a troquel;</item>
    ///   <item>a MISSING connection row or block is a failure with its reason, never the origin. A row DECLARED at
    ///   (0, 0) is valid data;</item>
    ///   <item>a member is measured from hole to hole: that distance is the block's LONGITUD, and the cut length the
    ///   BOM counts is that distance plus the profile's end allowance at both ends.</item>
    /// </list>
    /// Lateral axes: X = fondo (left post at 0, right post mirrored at the fondo), Y = height. Planta axes: X = fondo,
    /// Y = the face of the post, with the origin on the mid-plane of the lattice plate.
    /// Pure and unit-testable; no AutoCAD.
    /// </summary>
    public sealed class StructuralCabeceraResolver
    {
        public const string LateralView = "LATERAL";
        public const string PlantaView = "PLANTA";

        /// <summary>The Owner's words for a plate that crosses the end of the reinforcement (decisiones I-72 §7).</summary>
        public const string StraddlingPlateAdvice = "modifica la altura del refuerzo o el claro entre placas M";

        private const double Tolerance = 1e-6;
        private const string LengthParameter = SelectiveRackDefaults.LengthParam;

        public StructuralCabeceraResolution Resolve(RackFrameConfiguration configuration, RackCatalog catalog)
        {
            var reasons = new List<string>();

            if (configuration == null)
            {
                reasons.Add("No hay cabecera que resolver.");
                return StructuralCabeceraResolution.Failed(reasons);
            }

            if (configuration.Construction != FrameConstruction.StructuralBolted)
            {
                reasons.Add("La cabecera no es estructural atornillada.");
                return StructuralCabeceraResolution.Failed(reasons);
            }

            if (catalog == null)
            {
                reasons.Add("No hay catálogo para resolver la cabecera estructural.");
                return StructuralCabeceraResolution.Failed(reasons);
            }

            if (configuration.Height <= 0.0 || configuration.Depth <= 0.0)
            {
                reasons.Add("El alto y el fondo de la cabecera deben ser mayores que cero.");
                return StructuralCabeceraResolution.Failed(reasons);
            }

            var left = ReadSide(configuration, catalog, PostSide.Left, reasons);
            var right = ReadSide(configuration, catalog, PostSide.Right, reasons);
            var profiles = ReadProfiles(configuration, catalog, reasons);
            var levels = ReadLevels(configuration, reasons);
            var panels = ReadPanels(configuration, levels, reasons);

            if (reasons.Count > 0)
            {
                return StructuralCabeceraResolution.Failed(Distinct(reasons));
            }

            var plates = new List<StructuralLatticePlate>();
            var platesByLevel = new Dictionary<string, StructuralLatticePlate[]>(StringComparer.OrdinalIgnoreCase);

            foreach (var level in levels)
            {
                var leftPlate = PlaceLatticePlate(left, level, configuration, reasons);
                var rightPlate = PlaceLatticePlate(right, level, configuration, reasons);
                plates.Add(leftPlate);
                plates.Add(rightPlate);
                platesByLevel[level.Id] = new[] { leftPlate, rightPlate };
            }

            CheckPlatesFit(left, plates, configuration.Height, reasons);
            CheckPlatesFit(right, plates, configuration.Height, reasons);

            if (reasons.Count > 0)
            {
                return StructuralCabeceraResolution.Failed(Distinct(reasons));
            }

            var members = new List<StructuralMember>();

            foreach (var level in levels)
            {
                var pair = platesByLevel[level.Id];
                members.Add(MakeMember(
                    StructuralMemberKind.Travesano, profiles[level.ProfileId], level.Id, level.Face,
                    pair[0], pair[0].FirstHole, pair[1], pair[1].FirstHole, left.Plate.Thickness));

                // I-72 A-13: the upper holes of the same two plates take ANOTHER travesaño, with a side of its own.
                // Same profile, same hole-to-hole rule; it may share its side with a diagonal that starts there.
                if (level.UpperFace.HasValue)
                {
                    var upper = MakeMember(
                        StructuralMemberKind.Travesano, profiles[level.ProfileId], level.Id, level.UpperFace.Value,
                        pair[0], pair[0].SecondHole, pair[1], pair[1].SecondHole, left.Plate.Thickness);
                    upper.AtUpperHole = true;
                    members.Add(upper);
                }
            }

            foreach (var panel in panels)
            {
                var start = platesByLevel[panel.Lower.Id][panel.StartPost == PostSide.Left ? 0 : 1];
                var end = platesByLevel[panel.Upper.Id][panel.StartPost == PostSide.Left ? 1 : 0];
                members.Add(MakeMember(
                    StructuralMemberKind.Diagonal, profiles[panel.ProfileId], panel.Id, panel.Face,
                    start, start.SecondHole, end, end.FirstHole,
                    (panel.StartPost == PostSide.Left ? left : right).Plate.Thickness));
            }

            var model = new StructuralCabeceraModel
            {
                Height = configuration.Height,
                Depth = configuration.Depth,
                Posts = new[] { left.ToPostSide(), right.ToPostSide() },
                Plates = plates,
                Members = members,
                Lateral = BuildLateral(configuration, left, right, plates, members, profiles),
                Planta = BuildPlanta(left, right, plates, members, profiles)
            };

            return StructuralCabeceraResolution.Resolved(model);
        }

        // ---- Reading: everything the catalog must declare ------------------------------------------------------

        internal static double? BasePlatePeralte(string postId, BasePlateCatalogEntry plate)
            => string.Equals(postId, StructuralCabeceraIds.FourInchPost, StringComparison.OrdinalIgnoreCase)
                && plate != null && plate.PeralteBase > 0.0 ? plate.PeralteBase : null;

        private sealed class Side
        {
            public PostSide PostSide;
            public double Sign;            // +1 left post, -1 right post (mirrored)
            public double OriginX;         // 0 or the fondo
            public bool Mirrored;
            public string PostId;
            public string PostLateralBlock;
            public string PostPlantaBlock;
            public Point2D WebEndLateral;
            public Point2D WebEndPlanta;
            public string BasePlateId;
            public string BasePlateLateralBlock;
            public string BasePlatePlantaBlock;
            public double? BasePlatePeralte;
            public Point2D MountLateral;
            public Point2D MountPlanta;
            public LatticePlateCatalogEntry Plate;
            public string PlateLateralBlock;
            public string PlatePlantaBlock;
            public Point2D FirstHole;
            public Point2D SecondHole;
            public Point2D PlantaHole;
            public bool Reinforced;
            public string ReinforcementId;
            public double ReinforcementHeight;
            public string ReinforcementLateralBlock;
            public string ReinforcementPlantaBlock;
            public double ReinforcementOriginLateralX;
            public double ReinforcementOriginPlantaX;

            public StructuralPostSide ToPostSide() => new StructuralPostSide
            {
                Side = PostSide,
                PostId = PostId,
                BasePlateId = BasePlateId,
                BasePlatePeralte = BasePlatePeralte,
                LatticePlateId = Plate.Id,
                ReinforcementId = Reinforced ? ReinforcementId : null,
                ReinforcementHeight = Reinforced ? ReinforcementHeight : 0.0
            };
        }

        private sealed class Profile
        {
            public string Id;
            public string LateralBlock;
            public string PlantaBlock;
            public Point2D HoleLateral;
            public Point2D HolePlanta;
            public double EndAllowance;
        }

        private sealed class Level
        {
            public string Id;
            public double Elevation;
            public string ProfileId;
            public FrameSide Face;
            public FrameSide? UpperFace;   // I-72 A-13: null = no travesaño on the upper holes
        }

        private sealed class Panel
        {
            public string Id;
            public Level Lower;
            public Level Upper;
            public PostSide StartPost;
            public string ProfileId;
            public FrameSide Face;
        }

        private static Side ReadSide(RackFrameConfiguration configuration, RackCatalog catalog, PostSide postSide, List<string> reasons)
        {
            var isLeft = postSide == PostSide.Left;
            var name = isLeft ? "izquierdo" : "derecho";
            var post = isLeft ? configuration.LeftPost : configuration.RightPost;
            var basePlate = isLeft ? configuration.LeftBasePlate : configuration.RightBasePlate;
            var side = new Side
            {
                PostSide = postSide,
                Sign = isLeft ? 1.0 : -1.0,
                OriginX = isLeft ? 0.0 : configuration.Depth,
                Mirrored = !isLeft,
                Plate = new LatticePlateCatalogEntry()
            };

            // Post.
            side.PostId = Trim(post?.PostCatalogId);
            if (catalog.StructuralPostProfiles.FindProfile(side.PostId) == null)
            {
                reasons.Add("El poste " + name + " '" + side.PostId + "' no es un poste del catálogo estructural.");
            }
            else
            {
                side.PostLateralBlock = RequireBlock(catalog, side.PostId, LateralView, reasons);
                side.PostPlantaBlock = RequireBlock(catalog, side.PostId, PlantaView, reasons);
                side.WebEndLateral = RequirePoint(catalog, side.PostId, StructuralCabeceraIds.WebEndPoint, LateralView, reasons);
                side.WebEndPlanta = RequirePoint(catalog, side.PostId, StructuralCabeceraIds.WebEndPoint, PlantaView, reasons);
            }

            // Base plate.
            side.BasePlateId = Trim(basePlate?.PlateCatalogId);
            var plateEntry = catalog.StructuralBasePlates.FindBasePlate(side.BasePlateId);
            if (plateEntry == null)
            {
                reasons.Add("La placa base del poste " + name + " '" + side.BasePlateId + "' no es una placa base del catálogo estructural.");
            }
            else
            {
                side.BasePlateLateralBlock = RequireBlock(catalog, side.BasePlateId, LateralView, reasons);
                side.BasePlatePlantaBlock = RequireBlock(catalog, side.BasePlateId, PlantaView, reasons);
                side.BasePlatePeralte = BasePlatePeralte(side.PostId, plateEntry);
                side.MountLateral = RequirePoint(catalog, side.BasePlateId, StructuralCabeceraIds.BasePlateMount, LateralView, reasons);
                side.MountPlanta = RequirePoint(catalog, side.BasePlateId, StructuralCabeceraIds.BasePlateMount, PlantaView, reasons);
            }

            // Lattice plate.
            var plateId = Trim(post?.LatticePlateCatalogId);
            var plate = catalog.LatticePlates.FindLatticePlate(plateId);
            if (plate == null)
            {
                reasons.Add("La placa de celosía del poste " + name + " '" + plateId + "' no está en el catálogo de placas de celosía.");
            }
            else
            {
                side.Plate = plate;
                if (plate.Height <= 0.0 || plate.Thickness <= 0.0)
                {
                    reasons.Add("La placa de celosía '" + plate.Id + "' no declara su alto y su espesor en su fila de catálogo.");
                }

                side.PlateLateralBlock = RequireBlock(catalog, plate.Id, LateralView, reasons);
                side.PlatePlantaBlock = RequireBlock(catalog, plate.Id, PlantaView, reasons);
                var before = reasons.Count;
                side.FirstHole = RequirePoint(catalog, plate.Id, StructuralCabeceraIds.PlateFirstHole, LateralView, reasons);
                side.SecondHole = RequirePoint(catalog, plate.Id, StructuralCabeceraIds.PlateSecondHole, LateralView, reasons);
                side.PlantaHole = RequirePoint(catalog, plate.Id, StructuralCabeceraIds.PlatePlantaHole, PlantaView, reasons);

                // In PLANTA the two holes overlap in ONE point: it only stands for both if all three share their X.
                if (reasons.Count == before
                    && (Math.Abs(side.PlantaHole.X - side.FirstHole.X) > Tolerance || Math.Abs(side.PlantaHole.X - side.SecondHole.X) > Tolerance))
                {
                    reasons.Add("El punto " + StructuralCabeceraIds.PlatePlantaHole + " de la placa '" + plate.Id
                        + "' en PLANTA no coincide en X con sus dos troqueles de LATERAL.");
                }
            }

            // Reinforcement: a second channel, mirrored against its post, with the flanges meeting.
            if (post != null && post.HasReinforcement && post.ReinforcementHeight > 0.0)
            {
                side.Reinforced = true;
                side.ReinforcementHeight = Math.Min(post.ReinforcementHeight, configuration.Height);
                side.ReinforcementId = FirstNonEmpty(post.ReinforcementCatalogId, side.PostId);

                if (catalog.StructuralPostProfiles.FindProfile(side.ReinforcementId) == null)
                {
                    reasons.Add("El refuerzo del poste " + name + " '" + side.ReinforcementId + "' no es un poste del catálogo estructural.");
                }
                else
                {
                    side.ReinforcementLateralBlock = RequireBlock(catalog, side.ReinforcementId, LateralView, reasons);
                    side.ReinforcementPlantaBlock = RequireBlock(catalog, side.ReinforcementId, PlantaView, reasons);
                    var postFlangeLateral = RequirePoint(catalog, side.PostId, StructuralCabeceraIds.FlangeEndPoint, LateralView, reasons);
                    var postFlangePlanta = RequirePoint(catalog, side.PostId, StructuralCabeceraIds.FlangeEndPoint, PlantaView, reasons);
                    var ownFlangeLateral = RequirePoint(catalog, side.ReinforcementId, StructuralCabeceraIds.FlangeEndPoint, LateralView, reasons);
                    var ownFlangePlanta = RequirePoint(catalog, side.ReinforcementId, StructuralCabeceraIds.FlangeEndPoint, PlantaView, reasons);
                    side.ReinforcementOriginLateralX = side.OriginX + side.Sign * (postFlangeLateral.X + ownFlangeLateral.X);
                    side.ReinforcementOriginPlantaX = side.OriginX + side.Sign * (postFlangePlanta.X + ownFlangePlanta.X);
                }
            }

            return side;
        }

        private static Dictionary<string, Profile> ReadProfiles(RackFrameConfiguration configuration, RackCatalog catalog, List<string> reasons)
        {
            var used = (configuration.Horizontals ?? new List<FrameHorizontal>())
                .Select(horizontal => Trim(horizontal?.ProfileId))
                .Concat((configuration.BracingPanels ?? new List<BracingPanel>())
                    .Where(panel => panel != null && panel.Arrangement == BracingPattern.SingleDiagonal)
                    .Select(panel => Trim(panel.DiagonalProfileId)))
                .Distinct(StringComparer.OrdinalIgnoreCase);

            var profiles = new Dictionary<string, Profile>(StringComparer.OrdinalIgnoreCase);

            foreach (var id in used)
            {
                var entry = catalog.StructuralTrussProfiles.FindProfile(id);
                if (entry == null)
                {
                    reasons.Add("La celosía '" + id + "' no es una celosía del catálogo estructural.");
                    continue;
                }

                var profile = new Profile
                {
                    Id = entry.Id,
                    LateralBlock = RequireBlock(catalog, entry.Id, LateralView, reasons),
                    PlantaBlock = RequireBlock(catalog, entry.Id, PlantaView, reasons),
                    HoleLateral = RequirePoint(catalog, entry.Id, StructuralCabeceraIds.MemberHole, LateralView, reasons),
                    HolePlanta = RequirePoint(catalog, entry.Id, StructuralCabeceraIds.MemberHole, PlantaView, reasons)
                };

                // Absent is NOT zero: without the datum the member has no cut length.
                if (!entry.SobranteExtremo.HasValue || entry.SobranteExtremo.Value < 0.0)
                {
                    reasons.Add("La celosía '" + entry.Id + "' no declara su sobrante de extremo en su fila de catálogo.");
                }
                else
                {
                    profile.EndAllowance = entry.SobranteExtremo.Value;
                }

                profiles[id] = profile;
            }

            return profiles;
        }

        private static List<Level> ReadLevels(RackFrameConfiguration configuration, List<string> reasons)
        {
            var levels = new List<Level>();
            var ids = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

            foreach (var horizontal in (configuration.Horizontals ?? new List<FrameHorizontal>())
                .Where(horizontal => horizontal != null)
                .OrderBy(horizontal => horizontal.Elevation)
                .ThenBy(horizontal => horizontal.Number))
            {
                var id = Trim(horizontal.Id);
                if (id.Length == 0 || !ids.Add(id))
                {
                    reasons.Add("Una horizontal de la cabecera estructural no tiene un identificador propio.");
                    continue;
                }

                if (horizontal.Quantity != 1)
                {
                    reasons.Add("La cabecera estructural no admite una cantidad distinta de 1 en una horizontal.");
                }

                if (horizontal.Elevation < -Tolerance)
                {
                    reasons.Add("Una placa de celosía queda por debajo del pie del poste.");
                }

                levels.Add(new Level
                {
                    Id = id,
                    Elevation = horizontal.Elevation,
                    ProfileId = Trim(horizontal.ProfileId),
                    Face = horizontal.MountingFace,
                    UpperFace = horizontal.UpperMountingFace
                });
            }

            if (levels.Count == 0)
            {
                reasons.Add("La cabecera estructural no tiene horizontales.");
            }

            return levels;
        }

        private static List<Panel> ReadPanels(RackFrameConfiguration configuration, List<Level> levels, List<string> reasons)
        {
            var byId = levels.ToDictionary(level => level.Id, level => level, StringComparer.OrdinalIgnoreCase);
            var panels = new List<Panel>();

            foreach (var panel in (configuration.BracingPanels ?? new List<BracingPanel>())
                .Where(panel => panel != null)
                .OrderBy(panel => panel.Number))
            {
                // The two points are constants of the structural rule; a document that names others does not resolve.
                if (!string.Equals(Trim(panel.StartConnectionPointId), StructuralCabeceraIds.DiagonalStartPoint, StringComparison.OrdinalIgnoreCase)
                    || !string.Equals(Trim(panel.EndConnectionPointId), StructuralCabeceraIds.DiagonalEndPoint, StringComparison.OrdinalIgnoreCase))
                {
                    reasons.Add("Un panel de la cabecera estructural nombra puntos de conexión que no son los de la placa de celosía ("
                        + StructuralCabeceraIds.DiagonalStartPoint + " y " + StructuralCabeceraIds.DiagonalEndPoint + ").");
                }

                if (panel.Arrangement == BracingPattern.NoBracing)
                {
                    continue;
                }

                if (panel.Arrangement != BracingPattern.SingleDiagonal)
                {
                    reasons.Add("La cabecera estructural solo admite «Sin celosía» o «Diagonal simple» en un panel.");
                    continue;
                }

                if (!byId.TryGetValue(Trim(panel.LowerHorizontalId), out var first) || !byId.TryGetValue(Trim(panel.UpperHorizontalId), out var second))
                {
                    reasons.Add("Un panel de la cabecera estructural no encuentra sus dos horizontales.");
                    continue;
                }

                var lower = first.Elevation <= second.Elevation ? first : second;
                var upper = first.Elevation <= second.Elevation ? second : first;
                if (upper.Elevation - lower.Elevation <= Tolerance)
                {
                    reasons.Add("Un panel de la cabecera estructural tiene sus dos horizontales a la misma altura.");
                    continue;
                }

                panels.Add(new Panel
                {
                    Id = Trim(panel.PanelId),
                    Lower = lower,
                    Upper = upper,
                    StartPost = StructuralDiagonalRule.StartPost(panel),
                    ProfileId = Trim(panel.DiagonalProfileId),
                    Face = panel.MountingFace
                });
            }

            return panels;
        }

        // ---- Lattice plates ------------------------------------------------------------------------------------

        private static StructuralLatticePlate PlaceLatticePlate(Side side, Level level, RackFrameConfiguration configuration, List<string> reasons)
        {
            var height = side.Plate.Height;
            var onReinforcement = false;

            if (side.Reinforced)
            {
                if (level.Elevation + height <= side.ReinforcementHeight + Tolerance)
                {
                    onReinforcement = true;
                }
                else if (level.Elevation < side.ReinforcementHeight - Tolerance)
                {
                    reasons.Add(string.Format(
                        CultureInfo.InvariantCulture,
                        "Una placa M queda a caballo del final del refuerzo (placa a {0:0.###} in, refuerzo hasta {1:0.###} in): {2}.",
                        level.Elevation, side.ReinforcementHeight, StraddlingPlateAdvice));
                }
            }

            // On a plain post the plate is welded where the web ends; inside the reinforced zone, on the flat face of
            // the reinforcement, which is the reinforcement's own origin.
            var originLateralX = onReinforcement ? side.ReinforcementOriginLateralX : side.OriginX + side.Sign * side.WebEndLateral.X;
            var originPlantaX = onReinforcement ? side.ReinforcementOriginPlantaX : side.OriginX + side.Sign * side.WebEndPlanta.X;

            return new StructuralLatticePlate
            {
                Side = side.PostSide,
                HorizontalId = level.Id,
                PieceId = side.Plate.Id,
                Elevation = level.Elevation,
                Origin = new Point2D(originLateralX, level.Elevation),
                FirstHole = new Point2D(originLateralX + side.Sign * side.FirstHole.X, level.Elevation + side.FirstHole.Y),
                SecondHole = new Point2D(originLateralX + side.Sign * side.SecondHole.X, level.Elevation + side.SecondHole.Y),
                OnReinforcement = onReinforcement,
                PlantaOriginX = originPlantaX,
                PlantaHoleX = originPlantaX + side.Sign * side.PlantaHole.X
            };
        }

        private static void CheckPlatesFit(Side side, IEnumerable<StructuralLatticePlate> plates, double postHeight, List<string> reasons)
        {
            var height = side.Plate.Height;
            var own = plates.Where(plate => plate.Side == side.PostSide).OrderBy(plate => plate.Elevation).ToList();

            for (var index = 0; index < own.Count; index++)
            {
                if (own[index].Elevation + height > postHeight + Tolerance)
                {
                    reasons.Add(string.Format(
                        CultureInfo.InvariantCulture,
                        "Una placa de celosía queda por encima del tope del poste (placa a {0:0.###} in, alto {1:0.###} in, poste de {2:0.###} in).",
                        own[index].Elevation, height, postHeight));
                }

                if (index > 0 && own[index].Elevation - own[index - 1].Elevation < height - Tolerance)
                {
                    reasons.Add(string.Format(
                        CultureInfo.InvariantCulture,
                        "Dos placas de celosía quedan encimadas (a {0:0.###} y {1:0.###} in; la placa mide {2:0.###} in).",
                        own[index - 1].Elevation, own[index].Elevation, height));
                }
            }
        }

        // ---- Members -------------------------------------------------------------------------------------------

        private static StructuralMember MakeMember(
            StructuralMemberKind kind, Profile profile, string sourceId, FrameSide face,
            StructuralLatticePlate startPlate, Point2D start, StructuralLatticePlate endPlate, Point2D end, double plateThickness)
        {
            var dx = end.X - start.X;
            var dy = end.Y - start.Y;
            var distance = Math.Sqrt(dx * dx + dy * dy);

            return new StructuralMember
            {
                Kind = kind,
                PieceId = profile.Id,
                SourceId = sourceId,
                Face = face,
                Start = start,
                End = end,
                HoleDistance = distance,
                CutLength = distance + 2.0 * profile.EndAllowance,
                PlantaStartX = startPlate.PlantaHoleX,
                PlantaEndX = endPlate.PlantaHoleX,
                PlateThickness = plateThickness
            };
        }

        // ---- LATERAL -------------------------------------------------------------------------------------------

        private static IReadOnlyList<HeaderBlockInstance> BuildLateral(
            RackFrameConfiguration configuration, Side left, Side right,
            IReadOnlyList<StructuralLatticePlate> plates, IReadOnlyList<StructuralMember> members,
            IReadOnlyDictionary<string, Profile> profiles)
        {
            var instances = new List<HeaderBlockInstance>();

            foreach (var side in new[] { left, right })
            {
                var origin = new Point2D(side.OriginX, 0.0);

                // The base plate mates its MONTAJE_POSTE onto the post origin. The lateral view keeps the block length.
                instances.Add(new HeaderBlockInstance
                {
                    Role = HeaderBlockRole.BasePlate,
                    PieceId = side.BasePlateId,
                    BlockName = side.BasePlateLateralBlock,
                    View = LateralView,
                    MirroredX = side.Mirrored,
                    ConnectionAnchor = origin,
                    Insertion = new Point2D(origin.X - side.Sign * side.MountLateral.X, origin.Y - side.MountLateral.Y)
                });

                var post = new HeaderBlockInstance
                {
                    Role = HeaderBlockRole.Post,
                    PieceId = side.PostId,
                    BlockName = side.PostLateralBlock,
                    View = LateralView,
                    MirroredX = side.Mirrored,
                    ConnectionAnchor = origin,
                    Insertion = origin
                };
                post.DynamicParameters[LengthParameter] = configuration.Height;
                instances.Add(post);
            }

            foreach (var side in new[] { left, right }.Where(side => side.Reinforced))
            {
                var origin = new Point2D(side.ReinforcementOriginLateralX, 0.0);
                var reinforcement = new HeaderBlockInstance
                {
                    Role = HeaderBlockRole.Post,
                    PieceId = side.ReinforcementId,
                    BlockName = side.ReinforcementLateralBlock,
                    View = LateralView,
                    // Mirrored AGAINST its post, so the two channels close a box.
                    MirroredX = !side.Mirrored,
                    ConnectionAnchor = origin,
                    Insertion = origin
                };
                reinforcement.DynamicParameters[LengthParameter] = side.ReinforcementHeight;
                instances.Add(reinforcement);
            }

            foreach (var plate in plates)
            {
                var side = plate.Side == PostSide.Left ? left : right;
                instances.Add(new HeaderBlockInstance
                {
                    Role = HeaderBlockRole.LatticePlate,
                    PieceId = plate.PieceId,
                    BlockName = side.PlateLateralBlock,
                    View = LateralView,
                    MirroredX = side.Mirrored,
                    ConnectionAnchor = plate.Origin,
                    Insertion = plate.Origin
                });
            }

            // One instance per member whatever its side: sides A and B overlap in this view.
            foreach (var member in members)
            {
                var profile = profiles[member.PieceId];
                var rotation = Math.Atan2(member.End.Y - member.Start.Y, member.End.X - member.Start.X);
                var hole = Rotate(profile.HoleLateral, rotation);
                var instance = new HeaderBlockInstance
                {
                    Role = member.Kind == StructuralMemberKind.Travesano ? HeaderBlockRole.Horizontal : HeaderBlockRole.Diagonal,
                    PieceId = member.PieceId,
                    BlockName = profile.LateralBlock,
                    View = LateralView,
                    RotationRadians = rotation,
                    ConnectionAnchor = member.Start,
                    Insertion = new Point2D(member.Start.X - hole.X, member.Start.Y - hole.Y)
                };
                instance.DynamicParameters[LengthParameter] = member.HoleDistance;
                instances.Add(instance);
            }

            return instances;
        }

        // ---- PLANTA --------------------------------------------------------------------------------------------

        private static IReadOnlyList<HeaderBlockInstance> BuildPlanta(
            Side left, Side right, IReadOnlyList<StructuralLatticePlate> plates,
            IReadOnlyList<StructuralMember> members, IReadOnlyDictionary<string, Profile> profiles)
        {
            var instances = new List<HeaderBlockInstance>();

            foreach (var side in new[] { left, right })
            {
                var origin = new Point2D(side.OriginX, 0.0);

                // The planta post block receives no parameter (it has no PERALTE); nor does the base plate.
                instances.Add(new HeaderBlockInstance
                {
                    Role = HeaderBlockRole.Post,
                    PieceId = side.PostId,
                    BlockName = side.PostPlantaBlock,
                    View = PlantaView,
                    MirroredX = side.Mirrored,
                    ConnectionAnchor = origin,
                    Insertion = origin
                });

                var basePlate = new HeaderBlockInstance
                {
                    Role = HeaderBlockRole.BasePlate,
                    PieceId = side.BasePlateId,
                    BlockName = side.BasePlatePlantaBlock,
                    View = PlantaView,
                    MirroredX = side.Mirrored,
                    ConnectionAnchor = origin,
                    Insertion = new Point2D(origin.X - side.Sign * side.MountPlanta.X, origin.Y - side.MountPlanta.Y)
                };
                if (side.BasePlatePeralte.HasValue)
                    basePlate.DynamicParameters[SelectiveRackDefaults.PeralteParam] = side.BasePlatePeralte.Value;
                instances.Add(basePlate);

                if (side.Reinforced)
                {
                    var reinforcementOrigin = new Point2D(side.ReinforcementOriginPlantaX, 0.0);
                    instances.Add(new HeaderBlockInstance
                    {
                        Role = HeaderBlockRole.Post,
                        PieceId = side.ReinforcementId,
                        BlockName = side.ReinforcementPlantaBlock,
                        View = PlantaView,
                        MirroredX = !side.Mirrored,
                        ConnectionAnchor = reinforcementOrigin,
                        Insertion = reinforcementOrigin
                    });
                }

                // One lattice plate per post and per distinct X: on the web, and on the flat face of the reinforcement.
                foreach (var x in plates.Where(plate => plate.Side == side.PostSide)
                    .Select(plate => Math.Round(plate.PlantaOriginX, 6))
                    .Distinct()
                    .OrderBy(value => value))
                {
                    var plateOrigin = new Point2D(x, 0.0);
                    instances.Add(new HeaderBlockInstance
                    {
                        Role = HeaderBlockRole.LatticePlate,
                        PieceId = side.Plate.Id,
                        BlockName = side.PlatePlantaBlock,
                        View = PlantaView,
                        MirroredX = side.Mirrored,
                        ConnectionAnchor = plateOrigin,
                        Insertion = plateOrigin
                    });
                }
            }

            // Members: per side of the plate, ONE instance per distinct span. A span is the pair of X of its two holes,
            // so the levels that share it collapse, and a diagonal is drawn by its projection.
            var spans = new List<PlantaSpan>();

            foreach (var member in members)
            {
                foreach (var face in member.Face == FrameSide.Both
                    ? new[] { FrameSide.Front, FrameSide.Back }
                    : new[] { member.Face })
                {
                    var from = Math.Min(member.PlantaStartX, member.PlantaEndX);
                    var to = Math.Max(member.PlantaStartX, member.PlantaEndX);
                    var existing = spans.FirstOrDefault(span =>
                        span.Face == face
                        && string.Equals(span.PieceId, member.PieceId, StringComparison.OrdinalIgnoreCase)
                        && Math.Abs(span.From - from) <= Tolerance
                        && Math.Abs(span.To - to) <= Tolerance);

                    if (existing == null)
                    {
                        spans.Add(new PlantaSpan
                        {
                            Face = face,
                            PieceId = member.PieceId,
                            From = from,
                            To = to,
                            Thickness = member.PlateThickness,
                            HasTravesano = member.Kind == StructuralMemberKind.Travesano
                        });
                    }
                    else if (member.Kind == StructuralMemberKind.Travesano)
                    {
                        existing.HasTravesano = true;
                    }
                }
            }

            foreach (var span in spans
                .OrderBy(span => span.Face == FrameSide.Front ? 0 : 1)
                .ThenBy(span => span.From)
                .ThenBy(span => span.To)
                .ThenBy(span => span.PieceId, StringComparer.OrdinalIgnoreCase))
            {
                var profile = profiles[span.PieceId];
                var sideA = span.Face == FrameSide.Front;

                // Side A is the +Y face of the plate: the angle is not mirrored and sits half a thickness above the
                // plate's mid-plane. Side B is the -Y face: mirrored in Y, half a thickness below.
                var faceSign = sideA ? 1.0 : -1.0;
                var hole = new Point2D(span.From, faceSign * span.Thickness / 2.0);
                var instance = new HeaderBlockInstance
                {
                    Role = span.HasTravesano ? HeaderBlockRole.Horizontal : HeaderBlockRole.Diagonal,
                    PieceId = span.PieceId,
                    BlockName = profile.PlantaBlock,
                    View = PlantaView,
                    MirroredY = !sideA,
                    ConnectionAnchor = hole,
                    Insertion = new Point2D(hole.X - profile.HolePlanta.X, hole.Y - faceSign * profile.HolePlanta.Y)
                };
                instance.DynamicParameters[LengthParameter] = span.To - span.From;
                instances.Add(instance);
            }

            return instances;
        }

        private sealed class PlantaSpan
        {
            public FrameSide Face;
            public string PieceId;
            public double From;
            public double To;
            public double Thickness;
            public bool HasTravesano;
        }

        // ---- Catalog lookups: missing is a failure, a declared (0, 0) is valid ---------------------------------

        private static Point2D RequirePoint(RackCatalog catalog, string pieceId, string pointId, string view, List<string> reasons)
        {
            var row = (catalog.ConnectionLayout ?? new List<ConnectionLayoutEntry>()).FirstOrDefault(entry =>
                entry != null
                && string.Equals(Trim(entry.PieceId), pieceId, StringComparison.OrdinalIgnoreCase)
                && string.Equals(Trim(entry.ConnectionPointId), pointId, StringComparison.OrdinalIgnoreCase)
                && string.Equals(Trim(entry.View), view, StringComparison.OrdinalIgnoreCase));

            if (row == null)
            {
                reasons.Add("Falta la conexión " + pointId + " de '" + pieceId + "' en la vista " + view + ".");
                return new Point2D(0.0, 0.0);
            }

            return new Point2D(row.LocalX, row.LocalY);
        }

        private static string RequireBlock(RackCatalog catalog, string pieceId, string view, List<string> reasons)
        {
            var block = catalog.Blocks.FindBlock(pieceId, view)?.BlockName;

            if (string.IsNullOrWhiteSpace(block))
            {
                reasons.Add("Falta el bloque de '" + pieceId + "' en la vista " + view + ".");
                return null;
            }

            return block.Trim();
        }

        private static Point2D Rotate(Point2D point, double radians)
        {
            var cos = Math.Cos(radians);
            var sin = Math.Sin(radians);
            return new Point2D(point.X * cos - point.Y * sin, point.X * sin + point.Y * cos);
        }

        private static IReadOnlyList<string> Distinct(IEnumerable<string> reasons)
            => reasons.Distinct(StringComparer.Ordinal).ToList();

        private static string Trim(string value) => (value ?? string.Empty).Trim();

        private static string FirstNonEmpty(params string[] candidates)
            => candidates.FirstOrDefault(candidate => !string.IsNullOrWhiteSpace(candidate))?.Trim() ?? string.Empty;
    }
}
