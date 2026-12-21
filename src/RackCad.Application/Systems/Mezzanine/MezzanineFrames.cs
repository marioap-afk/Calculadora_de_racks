using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using RackCad.Application.Catalogs;
using RackCad.Application.Drawing;
using RackCad.Application.RackFrames;
using RackCad.Application.Systems.Shared;
using RackCad.Domain.RackFrames;
using RackCad.Domain.Systems.Mezzanine;

namespace RackCad.Application.Systems.Mezzanine
{
    /// <summary>I-78 (Lote 5): the cabecera a <see cref="MezzanineFrame"/> is, at its height and depth.</summary>
    public static class MezzanineFrames
    {
        /// <summary>
        /// A new cabecera each time: the calculated one (the standard template with the post, the plate, the reinforcement and the clear of the
        /// panel the frame says), or a copy of the one edited in its editor, taken to the height, the depth and the peralte asked.
        /// </summary>
        public static RackFrameConfiguration Build(MezzanineFrame frame, double height, double depth, double peralte, RackCatalog catalog)
        {
            if (frame == null) throw new ArgumentNullException(nameof(frame));
            RackFrameConfiguration cabecera;
            if (frame.Recipe != null)
            {
                var recipe = new DrawingCabeceraTemplate { Id = frame.Id, Name = frame.Name, EachPostHeight = true, Cabecera = frame.Recipe };
                cabecera = DrawingCabeceraTemplates.ForPlace(recipe, depth, peralte, height, null, catalog);
            }
            else
            {
                var standard = RackFrameTemplateCatalog.FindStandardOrDefault();
                var template = new RackFrameTemplate
                {
                    Id = standard.Id,
                    Name = standard.Name,
                    DefaultHeight = standard.DefaultHeight,
                    DefaultDepth = standard.DefaultDepth,
                    Horizontals = standard.Horizontals,
                    DefaultArrangement = standard.DefaultArrangement,
                    DiagonalProfile = standard.DiagonalProfile,
                    BraceStartConnectionPoint = standard.BraceStartConnectionPoint,
                    BraceEndConnectionPoint = standard.BraceEndConnectionPoint,
                    BasePlate = string.IsNullOrWhiteSpace(frame.PlateId) ? standard.BasePlate : frame.PlateId,
                    Post = standard.Post,
                };
                cabecera = new RackFrameConfigurationFactory(catalog).Build(template, frame.PostId, height, depth, frame.PanelClear > 0.0 ? frame.PanelClear : (double?)null);
                cabecera.PostPeralte = peralte;
                var reinforcement = MezzanineRules.ReinforcementOf(frame, height);
                foreach (var post in new[] { cabecera.LeftPost, cabecera.RightPost })
                {
                    post.HasReinforcement = reinforcement > 0.0;
                    post.ReinforcementCatalogId = reinforcement > 0.0 ? post.PostCatalogId : null;
                    post.ReinforcementHeight = reinforcement;
                }
            }

            cabecera.Name = frame.Name;
            new BracingPanelMemberBuilder().RefreshPhysicalModel(cabecera);
            return cabecera;
        }

        // What a diagonal must rise from a post to the other, and what must be between two horizontals, so they are not one over the other (inches).
        private const double LeastRise = 4;

        // What is left over the highest hole that takes the diagonal of a post that does not rise.
        private const double EndOfPost = 1;

        /// <summary>
        /// The same cabecera with what ties its posts over its height, where they rise as railing. Its height and its posts stay as they are: the celosía goes on from its
        /// highest horizontal, with its own clear, up to the end of the two posts, so the drawer and the BOM take it as the rest of it; a diagonal alone has no horizontals,
        /// so it is only counted (<see cref="DiagonalOf"/> draws it).
        /// </summary>
        internal static RackFrameConfiguration Braced(RackFrameConfiguration cabecera, MezzanineBrace brace, double rise)
        {
            if (brace == MezzanineBrace.None || rise <= 0.0 || cabecera.Horizontals.Count == 0) return cabecera;
            if (brace != MezzanineBrace.Celosia)
            {
                var alone = Alone(cabecera, brace, rise);
                foreach (var member in (alone?.Members ?? Enumerable.Empty<FrameMember>()).Where(member => member.MemberType == FrameMemberType.DiagonalBrace)) cabecera.Members.Add(member);
                return cabecera;
            }

            var highest = cabecera.Horizontals.OrderBy(horizontal => horizontal.Elevation).Last();
            var end = cabecera.Height + rise - RackFrameConfigurationFactory.PostTopRemate;
            var pitch = cabecera.PasoTroquel > 0.0 ? cabecera.PasoTroquel : 2.0;
            var least = LeastRise + (cabecera.DiagonalStartOffsetTroqueles + cabecera.DiagonalEndOffsetTroqueles) * pitch; // a panel with its diagonal
            var clear = cabecera.PanelClear > 0.0 ? cabecera.PanelClear : end;
            var like = LikeOf(cabecera);
            var elevations = new List<double> { highest.Elevation };
            var panels = 1; // the ones that carry their diagonal: the whole ones or, where none fits, the only one
            if (end - highest.Elevation < clear) elevations.Add(end);
            else
            {
                elevations = RackFrameConfigurationFactory.ComputeFormedElevations(cabecera.Height + rise, highest.Elevation, cabecera.PasoTroquel, clear, RackFrameConfigurationFactory.PostTopRemate, out var whole).ToList();
                panels = whole - 1;
            }

            for (var at = 1; at < elevations.Count; at++)
            {
                if (elevations[at] - elevations[at - 1] < Math.Max(LeastRise, pitch) - 1e-6) break; // the last one already ends it
                var (below, upper) = (at == 1 ? highest.Id : IdOf(at - 1), AddHorizontal(cabecera, IdOf(at), elevations[at], highest));
                AddPanel(cabecera, below, upper, at <= panels && elevations[at] - elevations[at - 1] >= least - 1e-6, DiagonalDirection.AutoAlternating, like);
            }

            new BracingPanelMemberBuilder().RefreshPhysicalModel(cabecera);
            return cabecera;

            static string IdOf(int at) => "BARANDAL-" + at.ToString(CultureInfo.InvariantCulture);
        }

        /// <summary>The diagonal that holds the only post of a cabecera that rises, as its side is drawn; null for another brace or where it does not fit.</summary>
        internal static HeaderBlockInstance DiagonalOf(RackFrameConfiguration cabecera, MezzanineBrace brace, double rise, RackCatalog catalog) =>
            Alone(cabecera, brace, rise) is RackFrameConfiguration alone
                ? new LateralHeaderLayoutBuilder().BuildForSystem(alone, LateralHeaderParametersFactory.FromConfiguration(alone), catalog).Instances.FirstOrDefault(piece => piece.Role == HeaderBlockRole.Diagonal) : null;

        // The posts of a cabecera with one panel between two heights, of which only its diagonal counts: from the end of the post that does not rise up to where the celosía
        // of one whose two posts rise would leave it. The cabecera lends its posts; nothing of them changes.
        private static RackFrameConfiguration Alone(RackFrameConfiguration cabecera, MezzanineBrace brace, double rise)
        {
            if ((brace != MezzanineBrace.Front && brace != MezzanineBrace.Back) || cabecera.Horizontals.Count == 0) return null;
            var pitch = cabecera.PasoTroquel > 0.0 ? cabecera.PasoTroquel : 2.0;
            var highest = cabecera.Horizontals.OrderBy(horizontal => horizontal.Elevation).Last();
            var (first, last) = (cabecera.DiagonalStartOffsetTroqueles * pitch, cabecera.DiagonalEndOffsetTroqueles * pitch);
            var start = highest.Elevation + Math.Max(0.0, Math.Floor((cabecera.Height - EndOfPost - highest.Elevation) / pitch)) * pitch;
            var end = cabecera.Height + rise - RackFrameConfigurationFactory.PostTopRemate - last;
            if (end - start < LeastRise - 1e-6) return null;
            var alone = new RackFrameConfiguration
            {
                Name = cabecera.Name, Units = cabecera.Units, Height = cabecera.Height, Depth = cabecera.Depth, PostPeralte = cabecera.PostPeralte, PanelClear = cabecera.PanelClear, PasoTroquel = cabecera.PasoTroquel,
                DiagonalStartOffsetTroqueles = cabecera.DiagonalStartOffsetTroqueles, DiagonalEndOffsetTroqueles = cabecera.DiagonalEndOffsetTroqueles,
                LeftPost = cabecera.LeftPost, RightPost = cabecera.RightPost, LeftBasePlate = cabecera.LeftBasePlate, RightBasePlate = cabecera.RightBasePlate,
            };
            AddPanel(alone, AddHorizontal(alone, "ABAJO", start - first, highest), AddHorizontal(alone, "ARRIBA", end + last, highest), true, brace == MezzanineBrace.Front ? DiagonalDirection.UpLeft : DiagonalDirection.UpRight, LikeOf(cabecera));
            new BracingPanelMemberBuilder().RefreshPhysicalModel(alone);
            return alone;
        }

        // One more horizontal, as another of the same cabecera; its id.
        private static string AddHorizontal(RackFrameConfiguration cabecera, string id, double elevation, FrameHorizontal like)
        {
            cabecera.Horizontals.Add(new FrameHorizontal
            {
                Id = id, Number = cabecera.Horizontals.Select(horizontal => horizontal.Number).DefaultIfEmpty(0).Max() + 1, Elevation = elevation, ProfileId = like.ProfileId, Quantity = 1,
                MountingFace = like.MountingFace, State = FrameComponentState.Standard, IsStandard = true,
            });
            return id;
        }

        // The panel whose profile another one takes: the last one with a diagonal.
        private static BracingPanel LikeOf(RackFrameConfiguration cabecera) =>
            cabecera.BracingPanels.LastOrDefault(panel => panel.Arrangement != BracingPattern.NoBracing) ?? cabecera.BracingPanels.LastOrDefault();

        private static void AddPanel(RackFrameConfiguration cabecera, string lower, string upper, bool hasDiagonal, DiagonalDirection direction, BracingPanel like)
        {
            var number = cabecera.BracingPanels.Select(panel => panel.Number).DefaultIfEmpty(0).Max() + 1;
            cabecera.BracingPanels.Add(new BracingPanel
            {
                PanelId = "BARANDAL-" + number.ToString(CultureInfo.InvariantCulture), Number = number, LowerHorizontalId = lower, UpperHorizontalId = upper,
                Arrangement = hasDiagonal ? BracingPattern.SingleDiagonal : BracingPattern.NoBracing, MountingFace = like?.MountingFace ?? FrameSide.Front, DiagonalProfileId = like?.DiagonalProfileId,
                DiagonalDirection = direction, StartConnectionPointId = like?.StartConnectionPointId, EndConnectionPointId = like?.EndConnectionPointId, IsStandard = true,
            });
        }
    }
}
