using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using RackCad.Application.Bom;
using RackCad.Application.StructuralSections;
using RackCad.Application.Systems.Dynamic;
using RackCad.Application.Systems.SteelBeams;
using RackCad.Application.Systems.SteelColumns;
using RackCad.Application.Systems.SteelFrames;
using RackCad.Domain.Systems.PickTower;
using RackCad.Domain.Systems.SteelBeams;
using RackCad.Domain.Systems.SteelColumns;
using RackCad.Domain.Systems.SteelFrames;

namespace RackCad.Application.Systems.PickTower
{
    /// <summary>What a piece of the steel of the tunnels is.</summary>
    public enum PickTowerSteelKind
    {
        /// <summary>The rigid frame of a line of posts over the central tunnel.</summary>
        Central = 0,

        /// <summary>The same in a line that stands over a tunnel across: it lost the column of that side, and its beam arrives at the transfer frame.</summary>
        Junction,

        /// <summary>The beam of a line of posts over the central tunnel, between its two edge posts.</summary>
        EdgeBeam,

        /// <summary>The frame at the edge of the central tunnel where a tunnel across arrives: the beams of the central tunnel arrive at it.</summary>
        Transfer,

        /// <summary>The frame of a row of posts over a tunnel across.</summary>
        Cross,

        /// <summary>A separator of frames of the central tunnel, between two lines of posts.</summary>
        CentralTie,

        /// <summary>A separator of frames of a tunnel across, between two of its rows.</summary>
        CrossTie,
    }

    /// <summary>
    /// One frame or beam of the steel where it stands. Its solids are in its own coordinates: X along it from the axis of its column A (a frame) or its left tip (a beam), Y the elevation over
    /// the floor and Z its front; <see cref="Origin"/> is where that zero is in the tower. One that runs across the tower (<see cref="IsAlong"/> false) has its X towards side B and its
    /// front towards line 0; one along it, its X towards the last line and its front towards side B.
    /// </summary>
    internal sealed class PickTowerSteelElement
    {
        public PickTowerSteelKind Kind { get; init; }

        /// <summary>Its line of posts (across), or the front it is in (a separator of the central tunnel).</summary>
        public int Line { get; init; }

        /// <summary>The tunnel across it is of, 0-based; -1 for the central tunnel.</summary>
        public int Cross { get; init; } = -1;

        /// <summary>Its row of posts over that tunnel, from the central tunnel (0 is the transfer frame); the first of the two of a separator.</summary>
        public int Row { get; init; }

        public bool IsAlong { get; init; }

        /// <summary>Where its zero is in the tower: across the tower, along it.</summary>
        public double OriginX { get; init; }

        public double OriginY { get; init; }

        public SteelFrameParts Frame { get; init; }

        /// <summary>Its beam: of the frame, or the one of a piece that has no frame.</summary>
        public SteelBeamParts Beam { get; init; }

        /// <summary>Where the left tip of its beam is, in its own X; its top, the elevation of it.</summary>
        public double BeamStart { get; init; }

        public double BeamTop { get; init; }

        /// <summary>The column a junction kept: false for A, true for B; null when it has its two or none.</summary>
        public bool? Kept { get; init; }

        public IReadOnlyList<SteelColumnPiece> Pieces { get; init; } = Array.Empty<SteelColumnPiece>();

        /// <summary>The name of its template, for its BOM.</summary>
        public string TemplateName { get; init; }

        /// <summary>What decides that two of them are the same piece.</summary>
        public string Key { get; init; }

        /// <summary>The beam of its template, before the tower put on it its stiffeners, its holes and its tips: what its engine says of that one is not said again.</summary>
        public SteelBeamContent Own { get; init; }
    }

    /// <summary>
    /// I-79 (Lote 16, ADR-0088): the steel of the tunnels of a tower, made of the rigid frames and the beams of I-88 (ADR-0085 to 0087). The tower only says which templates go where; this
    /// plan places them in its lines and its rows of posts, makes each frame as long and as high as its place asks, and adds to their beams what the tower puts on them: a stiffener on both
    /// sides of the web under each post that stands on it (on the side of the tunnel across in a transfer frame, where the beams of the central tunnel arrive at the other side), and the holes
    /// of the separators of frames and of those beams. Every measure of a piece comes from its engine: <see cref="SteelFrameParts"/>, <see cref="SteelBeamParts"/>. Its views and its BOM
    /// read these pieces, so they never say another measure.
    /// </summary>
    internal sealed class PickTowerSteelPlan
    {
        /// <summary>What is left between the tip of a separator, or of a beam that arrives at a web, and that web (inches).</summary>
        internal const double TipGap = 0.125;

        /// <summary>The stiffener under a post when the beam template has none to copy: 3/8 in, as wide and as tall as the section allows.</summary>
        internal const double StiffenerThickness = 0.375;

        /// <summary>The categories of its BOM.</summary>
        internal const string FrameCategory = "Marco rígido";

        internal const string TieCategory = "Separador de marco";

        private readonly PickTowerPlans _plans;
        private readonly StructuralSectionCatalog _sections;
        private readonly List<PickTowerIssue> _issues = new List<PickTowerIssue>();
        private readonly List<PickTowerSteelElement> _elements = new List<PickTowerSteelElement>();
        private readonly HashSet<string> _said = new HashSet<string>(StringComparer.Ordinal);
        private readonly Dictionary<SteelFrame, SteelFrameParts> _frames = new Dictionary<SteelFrame, SteelFrameParts>();
        private readonly Dictionary<SteelBeam, SteelBeamParts> _beams = new Dictionary<SteelBeam, SteelBeamParts>();
        private double _postAcross;
        private double _postAlong;

        public PickTowerSteelPlan(PickTowerPlans plans, StructuralSectionCatalog sections, string failure)
        {
            _plans = plans;
            _sections = sections;
            var rack = plans.Rack;
            if (!IsOn(rack)) return;
            if (sections == null)
            {
                Error("Túneles: no se pudo leer el catálogo de perfiles estructurales" + (string.IsNullOrWhiteSpace(failure) ? "." : ": " + failure.Trim()));
                return;
            }

            if (Missing(rack).FirstOrDefault() is { } missing)
            {
                Error(missing);
                return;
            }

            try
            {
                Build();
            }
            catch (InvalidOperationException ex)
            {
                Error("Túneles: " + ex.Message);
            }
            catch (Exception ex) when (ex is ArgumentException or IndexOutOfRangeException or NullReferenceException or KeyNotFoundException)
            {
                // Never a tower that the page shows valid and AutoCAD cannot draw.
                Error("Túneles: no se pudo hacer el acero (" + ex.Message.Trim() + ").");
            }
        }

        /// <summary>Whether the tower has steel to draw: it is on, and there is some tunnel.</summary>
        internal static bool IsOn(PickTowerRack rack) => rack?.Steel is { IsOn: true } && (rack.HasTunnel || (rack.CrossTunnels?.Count ?? 0) > 0);

        /// <summary>The templates the tower still has to choose, as the page says them; nothing when it has them all.</summary>
        internal static IEnumerable<string> Missing(PickTowerRack rack)
        {
            if (!IsOn(rack)) yield break;
            var steel = rack.Steel;
            if (rack.HasTunnel)
            {
                if (steel.Support == PickTowerTunnelSupport.Frames && steel.Frame?.Content == null) yield return "Túneles: elige la plantilla del marco rígido del túnel central.";
                if (steel.Support == PickTowerTunnelSupport.EdgeBeams && steel.Beam?.Content == null) yield return "Túneles: elige la plantilla de la viga del túnel central.";
                if (steel.Ties > 0 && steel.Tie?.Content == null) yield return "Túneles: elige la plantilla de los separadores de marco del túnel central.";
            }

            for (var i = 0; i < (rack.CrossTunnels?.Count ?? 0); i++)
            {
                if (!HasFrames(rack, i)) continue;
                var cross = steel.CrossAt(i);
                var name = "Túneles, " + TunnelText(rack, i) + ": ";
                if (cross.Frame?.Content == null) yield return name + "elige la plantilla de sus marcos rígidos.";
                if (rack.HasTunnel && cross.Transfer?.Content == null) yield return name + "elige la plantilla de su marco de transferencia.";
                if (cross.Ties > 0 && cross.Tie?.Content == null) yield return name + "elige la plantilla de sus separadores de marco.";
            }
        }

        /// <summary>
        /// A tunnel across with some line of posts over it. One of one front has none: the lines at its two ends carry what is over it, so it needs no frame, and its templates are
        /// neither asked nor counted.
        /// </summary>
        internal static bool HasFrames(PickTowerRack rack, int index) => rack?.CrossTunnels?[index] is { } tunnel
            && Enumerable.Range(tunnel.From, Math.Max(0, tunnel.To - tunnel.From)).Any(line => PickTowerLayout.IsLineRaised(rack, line, tunnel.Side));

        // «del túnel transversal…»: «de» and «el» go together.
        private static string Of(string text) => text.StartsWith("el ", StringComparison.Ordinal) ? "del " + text.Substring(3) : "de " + text;

        /// <summary>«el túnel transversal del lado A, frentes 9 a 13».</summary>
        internal static string TunnelText(PickTowerRack rack, int index) => rack.CrossTunnels[index] is { } tunnel
            ? "el túnel transversal del lado " + tunnel.Side + ", " + (tunnel.From == tunnel.To ? "frente " + tunnel.From : "frentes " + tunnel.From + " a " + tunnel.To)
            : "un túnel transversal";

        public IReadOnlyList<PickTowerIssue> Issues => _issues;

        public IReadOnlyList<PickTowerSteelElement> Elements => _elements;

        /// <summary>The height everything over the central tunnel starts at, the top of its beams.</summary>
        public double CentralTop => _plans.Layout.Central.Base;

        /// <summary>The same over the tunnels across.</summary>
        public double AcrossTop => _plans.Layout.Across.Base;

        // ------------------------------------------------------------------ the pieces

        private PickTowerRack Rack => _plans.Rack;

        private PickTowerLayout Layout => _plans.Layout;

        private IReadOnlyList<double> Lines => _plans.Lines;

        private void Build()
        {
            var post = PickTowerPosts.Of(Rack, _plans.Catalog);
            _postAcross = post?.Depth > 0 ? post.Depth : post?.Width > 0 ? post.Width : 3;
            _postAlong = DynamicFrontGeometry.PostPeralte(_plans.Frame(Rack.Height), _plans.Catalog);
            if (!(_postAlong > 0)) _postAlong = post?.Width > 0 ? post.Width : 3;

            var central = Rack.HasTunnel ? new CentralTunnel(this) : null;
            var crosses = Enumerable.Range(0, Rack.CrossTunnels?.Count ?? 0).Where(i => Rack.CrossTunnels[i] != null).Select(i => new CrossTunnel(this, i)).ToList();
            if (_issues.Any(issue => issue.IsError)) return;

            // The beams of the central tunnel first: the transfer frames take the holes for their tips, and both, those of the separators.
            central?.Place(crosses);
            foreach (var cross in crosses) cross.Place(central);
            central?.PlaceTies();
            foreach (var cross in crosses) cross.PlaceTies();
            if (central != null)
                foreach (var cross in crosses) cross.CheckJoints(central);
            CheckHeights(central, crosses);
            CentralFree = central?.IsFrame == true ? central.Free : null;
            foreach (var cross in crosses.Where(one => one.Frames.Count > 0)) _crossFree[cross.Index] = cross.Free;
            SayNotices(crosses);
        }

        /// <summary>The free width between the columns of the frames of the central tunnel; null without them.</summary>
        public double? CentralFree { get; private set; }

        private readonly Dictionary<int, double> _crossFree = new Dictionary<int, double>();

        /// <summary>The same along the tower in each tunnel across that has frames.</summary>
        public IReadOnlyDictionary<int, double> CrossFree => _crossFree;

        /// <summary>Under this much the prototype warns of the free width inside the frames of the central tunnel (inches).</summary>
        internal const double LeastFree = 200;

        // What the engine of the beams says of the work the tower adds to them (its stiffeners, its holes, the tips that arrive at a transfer frame), once for each kind of piece; not
        // what it says of the template itself, which its page says. The receiving flange a beam that goes down to the web does not meet, and a plate the plan already refused, are not said.
        private void SayNotices(IReadOnlyList<CrossTunnel> crosses)
        {
            var seen = new HashSet<SteelBeam>();
            foreach (var element in _elements.Select(Now).Distinct().Where(one => one.Beam != null && one.Own != null))
            {
                if (!seen.Add(element.Beam.Beam)) continue;
                var own = SteelBeamRules.NoticesOf(new SteelBeam { Length = element.Beam.Beam.Length, Content = element.Own }, _sections);
                var web = element.Kind == PickTowerSteelKind.Junction || element.Kind == PickTowerSteelKind.EdgeBeam && element.Cross >= 0
                    ? crosses.FirstOrDefault(cross => cross.Index == element.Cross)?.Steel.Joint == PickTowerTransferJoint.Web : false;
                foreach (var notice in SteelBeamRules.NoticesOf(element.Beam).Except(own))
                {
                    if (notice.Contains("más que el recorte", StringComparison.Ordinal) || (web && notice.Contains("de la viga que la recibe", StringComparison.Ordinal))) continue;
                    // Holes over holes say which groups: the page of the tower has no such numbers.
                    var said = notice.Contains("se enciman", StringComparison.Ordinal)
                        ? "hay barrenos que se enciman: los de los separadores caen sobre otros. Cambia cuántos separadores lleva, o la placa de su plantilla."
                        : Lower(Unnumbered(notice));
                    WarningOnce("Túneles, " + WhatOf(element) + ": " + said);
                }
            }
        }

        // «Atiesadores 4: …» numbers a group the tower added: the page of the tower has no such number.
        private static string Unnumbered(string notice)
        {
            foreach (var (prefix, said) in new[] { ("Atiesadores ", "los atiesadores: "), ("Troqueles ", "los troqueles: "), ("Cartabones ", "los cartabones: ") })
                if (notice.StartsWith(prefix, StringComparison.Ordinal) && notice.IndexOf(": ", StringComparison.Ordinal) is var colon and > 0) return said + notice.Substring(colon + 2);
            return notice;
        }

        private string WhatOf(PickTowerSteelElement element) => element.Kind switch
        {
            PickTowerSteelKind.Central => "los marcos del túnel central",
            PickTowerSteelKind.Junction => "las vigas del túnel central que llegan al marco de transferencia",
            PickTowerSteelKind.EdgeBeam => "las vigas del túnel central",
            PickTowerSteelKind.Transfer => "el marco de transferencia " + Of(TunnelText(Rack, element.Cross)),
            PickTowerSteelKind.Cross => "los marcos rígidos " + Of(TunnelText(Rack, element.Cross)),
            PickTowerSteelKind.CentralTie => "los separadores de marco del túnel central",
            _ => "los separadores de marco " + Of(TunnelText(Rack, element.Cross)),
        };

        // The steel keeps the free height, or says what it leaves.
        private void CheckHeights(CentralTunnel central, IReadOnlyList<CrossTunnel> crosses)
        {
            var clear = Rack.TunnelClear;
            if (central != null)
            {
                if (central.IsFrame && central.Free < LeastFree - 1e-6) Warning("Túneles: el paso libre entre las columnas de los marcos del túnel central es de solo " + Inches(central.Free) + ".");
                var under = central.LeastClear;
                if (under < clear - 1e-6) Warning("Túneles: bajo las vigas del túnel central quedan " + Inches(under) + ", " + Inches(clear - under) + " menos que su alto libre.");
            }

            foreach (var cross in crosses)
            {
                var name = "Túneles, " + TunnelText(Rack, cross.Index) + ": ";
                if (cross.FrameClear < clear - 1e-6) Warning(name + "bajo sus marcos quedan " + Inches(cross.FrameClear) + ", " + Inches(clear - cross.FrameClear) + " menos que el alto libre.");
                if (cross.TransferClear is double transfer && transfer < clear - 1e-6)
                    Warning(name + (Rack.Steel.UnderTransfer == PickTowerTransferClear.Lower ? "elegiste que el marco de transferencia quede más bajo: " : "")
                        + "bajo el marco de transferencia quedan " + Inches(transfer) + ", " + Inches(clear - transfer) + " menos que el alto libre del túnel.");
            }
        }

        // ------------------------------------------------------------------ the central tunnel

        private sealed class CentralTunnel
        {
            private readonly PickTowerSteelPlan _plan;
            private readonly Dictionary<int, PickTowerSteelElement> _atLine = new Dictionary<int, PickTowerSteelElement>();

            public CentralTunnel(PickTowerSteelPlan plan)
            {
                _plan = plan;
                var over = plan.Layout.Modules.Where(module => module.Zone == PickTowerZone.Tunnel).ToList();
                (Start, End) = (over[0].Start, over[over.Count - 1].End);
                var steel = plan.Rack.Steel;
                IsFrame = steel.Support == PickTowerTunnelSupport.Frames;
                Template = IsFrame ? steel.Frame.TemplateName : steel.Beam.TemplateName;
                BeamContent = IsFrame ? steel.Frame.Content.Beam : steel.Beam.Content;
                if (IsFrame)
                {
                    var draft = PickTowerSteelSizes.Draft(steel.Frame, plan._sections) ?? throw new InvalidOperationException("un perfil del marco del túnel central no está en el catálogo.");
                    (HalfA, HalfB) = (draft.Left.Half, draft.Right.Half);
                }

                Section = SteelBeamSection.Of(BeamContent, plan._sections) ?? throw new InvalidOperationException("el perfil de la viga del túnel central no está en el catálogo.");
                ExistingLines = Enumerable.Range(0, (plan.Rack.Fronts?.Count ?? 0) + 1).Where(line => PickTowerLayout.LineExists(plan.Rack, line)).ToList();
                var first = ExistingLines.FirstOrDefault();
                Posts = plan.Layout.PostsOf(first).Where(post => post.Module.Zone == PickTowerZone.Tunnel)
                    .Select(post => post.IsLoose ? post.Position : post.IsRight ? post.Position - plan._postAcross / 2 : post.Position + plan._postAcross / 2).ToList();
                (TieStart, Free) = IsFrame ? (Start + 2 * HalfA, End - Start - 2 * HalfA - 2 * HalfB) : (Start, End - Start);
            }

            public bool IsFrame { get; }

            public string Template { get; }

            public SteelBeamContent BeamContent { get; }

            public SteelBeamSection Section { get; }

            /// <summary>The faces of its edge posts that look at the tunnel.</summary>
            public double Start { get; }

            public double End { get; }

            public double HalfA { get; }

            public double HalfB { get; }

            public IReadOnlyList<int> ExistingLines { get; }

            /// <summary>The middle of each post over the tunnel, across the tower.</summary>
            public IReadOnlyList<double> Posts { get; }

            /// <summary>Where the free span between its columns (or its edge posts) starts, and how wide it is: the separators go in it at equal parts.</summary>
            public double TieStart { get; }

            public double Free { get; }

            public IReadOnlyList<double> TiePlaces => PickTowerSteelPlan.Places(_plan.Rack.Steel.Ties, TieStart, Free);

            public double LeastClear { get; private set; } = double.PositiveInfinity;

            /// <summary>Its beam in a line, with what is over it: its elevation, its section, where it starts and ends across the tower.</summary>
            public PickTowerSteelElement At(int line) => _atLine.TryGetValue(line, out var known) ? _plan.Now(known) : null;

            /// <summary>The middle of the edge post of a side, across the tower: where the web of the transfer frame of that side goes.</summary>
            public double EdgePost(PickTowerSide side) => side == PickTowerSide.A ? Start - _plan._postAcross / 2 : End + _plan._postAcross / 2;

            public void Place(IReadOnlyList<CrossTunnel> crosses)
            {
                var top = _plan.CentralTop;
                foreach (var line in ExistingLines)
                {
                    var lostA = crosses.FirstOrDefault(cross => cross.Side == PickTowerSide.A && cross.Raises(line));
                    var lostB = crosses.FirstOrDefault(cross => cross.Side == PickTowerSide.B && cross.Raises(line));
                    if (lostA != null && lostB != null && lostA.Steel.Joint != lostB.Steel.Joint)
                        _plan.ErrorOnce("Túneles: la viga del túnel central de la línea " + line + " llega a dos marcos de transferencia, uno al alma y otro recortada: elige en «Cómo llegan las vigas» la misma forma para "
                            + TunnelText(_plan.Rack, lostA.Index) + " y " + TunnelText(_plan.Rack, lostB.Index) + ".");
                    _atLine[line] = lostA == null && lostB == null ? Whole(line, top) : Junction(line, top - _plan.Layout.DropAt(line), lostA, lostB);
                }
            }

            // A frame with its two columns, or a beam between the two edge posts.
            private PickTowerSteelElement Whole(int line, double top)
            {
                if (!IsFrame)
                {
                    var beam = _plan.BeamOf(Content(line, Start, top, null, null), End - Start, "la viga del túnel central");
                    return _plan.Add(new PickTowerSteelElement
                    {
                        Kind = PickTowerSteelKind.EdgeBeam, Line = line, OriginX = Start, OriginY = _plan.Lines[line], Beam = beam, BeamStart = 0, BeamTop = top,
                        Pieces = BeamPieces(beam, 0, top), TemplateName = Template, Key = "V|" + KeyOf(beam.Beam), Own = BeamContent,
                    });
                }

                var steel = _plan.Rack.Steel.Frame;
                var origin = Start + HalfA;
                var span = End - Start - HalfA - HalfB;
                var bare = _plan.FrameOf(steel, span, top, null, "el marco del túnel central");
                var leftTip = origin + bare.Left.Tip;
                var frame = _plan.FrameOf(steel with { Content = steel.Content with { Beam = Content(line, leftTip, top, null, null) } }, span, top, null, "el marco del túnel central");
                return _plan.Add(new PickTowerSteelElement
                {
                    Kind = PickTowerSteelKind.Central, Line = line, OriginX = origin, OriginY = _plan.Lines[line], Frame = frame, Beam = frame.Beam, BeamStart = frame.Left.Tip, BeamTop = frame.Top,
                    Pieces = frame.Pieces.ToArray(), TemplateName = steel.TemplateName, Key = "M|" + KeyOf(frame.Frame), Own = BeamContent,
                });
            }

            // A line over a tunnel across: the column of that side would stand in it; its beam arrives at the web of the transfer frame there.
            private PickTowerSteelElement Junction(int line, double top, CrossTunnel lostA, CrossTunnel lostB)
            {
                double TipAt(CrossTunnel cross) => cross.Side == PickTowerSide.A
                    ? EdgePost(PickTowerSide.A) + cross.TransferSection.WebThickness / 2 + TipGap
                    : EdgePost(PickTowerSide.B) - cross.TransferSection.WebThickness / 2 - TipGap;
                var steel = _plan.Rack.Steel.Frame;
                SteelFrameParts whole = null;
                double origin = 0;
                double left, right;
                if (IsFrame && (lostA == null || lostB == null))
                {
                    origin = Start + HalfA;
                    whole = _plan.FrameOf(steel, End - Start - HalfA - HalfB, top, null, "el marco del túnel central");
                    left = lostA != null ? TipAt(lostA) : origin + whole.Left.Tip;
                    right = lostB != null ? TipAt(lostB) : origin + whole.Right.Tip;
                }
                else
                {
                    left = lostA != null ? TipAt(lostA) : Start;
                    right = lostB != null ? TipAt(lostB) : End;
                    origin = left;
                }

                var content = Content(line, left, top, lostA, lostB);
                var beam = _plan.BeamOf(content, right - left, "la viga del túnel central que llega al marco de transferencia");
                var start = left - origin;
                var pieces = BeamPieces(beam, start, top).ToList();
                bool? kept = null;
                if (whole != null)
                {
                    kept = lostA != null;
                    var side = whole.SideAt(kept.Value);
                    pieces.InsertRange(0, side.Pieces);
                }

                var key = (whole == null ? "V|" : "J|" + kept + "|" + KeyOf(whole.SideAt(kept.Value).Own) + "|") + KeyOf(beam.Beam);
                return _plan.Add(new PickTowerSteelElement
                {
                    Kind = whole != null || IsFrame ? PickTowerSteelKind.Junction : PickTowerSteelKind.EdgeBeam, Line = line, OriginX = origin, OriginY = _plan.Lines[line],
                    Frame = whole, Beam = beam, BeamStart = start, BeamTop = top, Kept = kept, Pieces = pieces, TemplateName = IsFrame ? steel.TemplateName : Template, Key = key,
                    Cross = (lostA ?? lostB).Index, Own = BeamContent,
                });
            }

            // The beam of a line, with a stiffener under each post over it and, at a tip that arrives at a transfer frame, what that joint asks.
            private SteelBeamContent Content(int line, double leftTip, double top, CrossTunnel lostA, CrossTunnel lostB)
            {
                var content = BeamContent;
                foreach (var lost in new[] { lostA, lostB }.Where(cross => cross != null))
                {
                    var isRight = lost.Side == PickTowerSide.B;
                    // The end of the template of the tip, when there is one: the plate of the joint with a column may not fit at the web.
                    var tip = lost.Steel.Tip?.Content;
                    var end = (tip != null ? (isRight ? tip.Right : tip.Left) : isRight ? content.Right : content.Left) with { ReceivingSectionId = lost.Steel.Transfer.Content.Beam.SectionId };
                    if (lost.Steel.Joint == PickTowerTransferJoint.Coped)
                    {
                        var transfer = lost.TransferSection;
                        var length = PickTowerSteelSizes.Quarter((transfer.FlangeWidth - transfer.WebThickness) / 2 + PickTowerSteelSizes.Gap);
                        end = end with { TopCope = new SteelBeamCope(length, PickTowerSteelSizes.Quarter(transfer.FlangeThickness + 0.75)) };
                        var lowest = _plan.AcrossTop - transfer.Height + transfer.FlangeThickness + PickTowerSteelSizes.Gap;
                        if (top - Section.Height < lowest - 1e-6) end = end with { BottomCope = new SteelBeamCope(length, PickTowerSteelSizes.Quarter(lowest + 0.25 - (top - Section.Height))) };
                    }

                    content = isRight ? content with { Right = end } : content with { Left = end };
                    // The gussets of the joint with the column that is not there go with it.
                    var lostEnd = isRight ? SteelBeamGussetEnds.Right : SteelBeamGussetEnds.Left;
                    content = content with
                    {
                        Gussets = content.Gussets.Where(gusset => gusset.Ends != lostEnd)
                            .Select(gusset => gusset.Ends == SteelBeamGussetEnds.Both ? gusset with { Ends = isRight ? SteelBeamGussetEnds.Left : SteelBeamGussetEnds.Right } : gusset).ToArray(),
                    };
                }

                return content with { Stiffeners = content.Stiffeners.Concat(_plan.StiffenersAt(content, Posts.Select(x => x - leftTip), SteelBeamStiffenerSides.Both)).ToArray() };
            }

            /// <summary>The separators of every front between two lines with their beams, and their holes in those beams.</summary>
            public void PlaceTies()
            {
                var steel = _plan.Rack.Steel;
                foreach (var one in ExistingLines.Select(At).Where(one => one != null)) LeastClear = Math.Min(LeastClear, LowestOf(one));
                if (steel.Ties <= 0) return;
                var places = TiePlaces;
                var web = WebOf(ExistingLines.Select(At));
                for (var front = 1; front <= (_plan.Rack.Fronts?.Count ?? 0); front++)
                {
                    if (At(front - 1) is not { } a || At(front) is not { } b) continue;
                    var tie = _plan.TieBetween(steel.Tie, a.Beam.Section, b.Beam.Section, _plan.Lines[front] - _plan.Lines[front - 1], web, "los separadores de marco del túnel central");
                    if (tie == null) continue;
                    foreach (var x in places)
                        _plan._elements.Add(new PickTowerSteelElement
                        {
                            Kind = PickTowerSteelKind.CentralTie, Line = front, IsAlong = true, OriginX = x, OriginY = _plan.Lines[front - 1] + a.Beam.Section.WebThickness / 2 + TipGap,
                            Beam = tie.Parts, BeamStart = 0, BeamTop = tie.Top, Pieces = BeamPieces(tie.Parts, 0, tie.Top), TemplateName = steel.Tie.TemplateName, Key = "S|" + KeyOf(tie.Parts.Beam), Own = steel.Tie.Content,
                        });
                    // The holes go where the plates of the separators are: the same in the beam before and in the one after.
                    _plan.AddHoles(a, tie, places.Select(x => x - a.OriginX - a.BeamStart), 1, isRight: false);
                    _plan.AddHoles(At(front), tie, places.Select(x => x - b.OriginX - b.BeamStart), 1, isRight: true);
                }
            }
        }

        // What is lowest under a piece: its beam, the plates under it and, of a frame (also the one of a junction, at its column), its joints.
        private static double LowestOf(PickTowerSteelElement one)
        {
            var lowest = one.BeamTop + Math.Min(-one.Beam.Section.Height, one.Beam.Plates.Select(plate => plate.Box.MinY).DefaultIfEmpty(0).Min());
            return one.Frame != null ? Math.Min(lowest, one.Frame.Clear) : lowest;
        }

        // ------------------------------------------------------------------ a tunnel across

        private sealed class CrossTunnel
        {
            private readonly PickTowerSteelPlan _plan;
            private readonly List<(double X, PickTowerSteelElement Element)> _rows = new List<(double, PickTowerSteelElement)>();

            public CrossTunnel(PickTowerSteelPlan plan, int index)
            {
                _plan = plan;
                Index = index;
                Tunnel = plan.Rack.CrossTunnels[index];
                Steel = plan.Rack.Steel.CrossAt(index);
                RaisedLines = Enumerable.Range(Tunnel.From, Math.Max(0, Tunnel.To - Tunnel.From)).Where(one => PickTowerLayout.IsLineRaised(plan.Rack, one, Side)).ToList();
                (Low, High) = (plan.Lines[Tunnel.From - 1] + plan._postAlong / 2, plan.Lines[Tunnel.To] - plan._postAlong / 2);
                if (RaisedLines.Count == 0)
                {
                    Rows = Array.Empty<double>(); // nothing over it: nothing of its steel is made
                    return;
                }

                var name = "el marco rígido " + Of(TunnelText(plan.Rack, index));
                var draft = PickTowerSteelSizes.Draft(Steel.Frame, plan._sections) ?? throw new InvalidOperationException("un perfil de " + name + " no está en el catálogo.");
                (HalfA, HalfB) = (draft.Left.Half, draft.Right.Half);
                FrameSection = draft.Beam.Section;
                if (plan.Rack.HasTunnel)
                {
                    var transfer = PickTowerSteelSizes.Draft(Steel.Transfer, plan._sections) ?? throw new InvalidOperationException("un perfil del marco de transferencia " + Of(TunnelText(plan.Rack, index)) + " no está en el catálogo.");
                    (TransferHalfA, TransferHalfB, TransferSection) = (transfer.Left.Half, transfer.Right.Half, transfer.Beam.Section);
                }

                // The rows of posts of its side, from the central tunnel out: the middle of each, across the tower.
                var line = RaisedLines[0];
                var zone = Side == PickTowerSide.A ? PickTowerZone.SideA : PickTowerZone.SideB;
                Rows = plan.Layout.PostsOf(line).Where(post => post.Module.Zone == zone)
                    .Select(post => post.IsLoose ? post.Position : post.IsRight ? post.Position - plan._postAcross / 2 : post.Position + plan._postAcross / 2)
                    .Distinct().OrderBy(x => Side == PickTowerSide.A ? -x : x).ToList();
            }

            public int Index { get; }

            public PickTowerCrossTunnel Tunnel { get; }

            public PickTowerSide Side => Tunnel.Side;

            public PickTowerCrossSteel Steel { get; }

            public double HalfA { get; }

            public double HalfB { get; }

            public SteelBeamSection FrameSection { get; }

            public double TransferHalfA { get; }

            public double TransferHalfB { get; }

            public SteelBeamSection TransferSection { get; }

            /// <summary>The middle of each row of posts of its side, the one of the edge post first.</summary>
            public IReadOnlyList<double> Rows { get; }

            /// <summary>The lines that stand over it: their posts stand on its frames.</summary>
            public IReadOnlyList<int> RaisedLines { get; }

            /// <summary>The faces of the posts of the lines at its two ends that look at it, along the tower.</summary>
            public double Low { get; }

            public double High { get; }

            public double FrameClear { get; private set; } = double.PositiveInfinity;

            public double? TransferClear { get; private set; }

            /// <summary>What is left along the tower between the columns of its frames.</summary>
            public double Free => High - Low - 2 * HalfA - 2 * HalfB;

            public bool Raises(int line) => RaisedLines.Contains(line);

            /// <summary>Its frames, from the central tunnel out, with where each one is across the tower.</summary>
            public IReadOnlyList<(double X, PickTowerSteelElement Element)> Frames => _rows.Select(row => (row.X, _plan.Now(row.Element))).ToList();

            /// <summary>The frame of the row furthest from the central tunnel: the one its face shows.</summary>
            public PickTowerSteelElement Outer => _rows.Count == 0 ? null : _plan.Now(_rows[_rows.Count - 1].Element);

            public void Place(CentralTunnel central)
            {
                // A tunnel of one front has no line over it: the two at its ends carry what is over it, and it needs no frame.
                if (RaisedLines.Count == 0) return;
                var top = _plan.AcrossTop;
                for (var row = 0; row < Rows.Count; row++)
                {
                    var isTransfer = row == 0 && central != null;
                    var choice = isTransfer ? Steel.Transfer : Steel.Frame;
                    var (halfA, halfB) = isTransfer ? (TransferHalfA, TransferHalfB) : (HalfA, HalfB);
                    var origin = Low + halfA;
                    var span = High - Low - halfA - halfB;
                    var what = isTransfer ? "el marco de transferencia " + Of(TunnelText(_plan.Rack, Index)) : "los marcos rígidos " + Of(TunnelText(_plan.Rack, Index));
                    var bare = _plan.FrameOf(choice, span, top, null, what);
                    var leftTip = origin + bare.Left.Tip;
                    // Under each post of the lines over it; in the transfer frame only on the side of the tunnel across, as the beams of the central tunnel arrive at the other one.
                    var sides = !isTransfer ? SteelBeamStiffenerSides.Both : Side == PickTowerSide.A ? SteelBeamStiffenerSides.Back : SteelBeamStiffenerSides.Front;
                    var content = choice.Content.Beam with
                    {
                        Stiffeners = choice.Content.Beam.Stiffeners.Concat(_plan.StiffenersAt(choice.Content.Beam, RaisedLines.Select(line => _plan.Lines[line] - leftTip), sides)).ToArray(),
                    };
                    var frame = _plan.FrameOf(choice with { Content = choice.Content with { Beam = content } }, span, top, null, what);
                    var element = _plan.Add(new PickTowerSteelElement
                    {
                        Kind = isTransfer ? PickTowerSteelKind.Transfer : PickTowerSteelKind.Cross, Cross = Index, Row = row, IsAlong = true, OriginX = Rows[row], OriginY = origin, Frame = frame,
                        Beam = frame.Beam, BeamStart = frame.Left.Tip, BeamTop = frame.Top, Pieces = frame.Pieces.ToArray(), TemplateName = choice.TemplateName, Key = "M|" + KeyOf(frame.Frame), Own = choice.Content.Beam,
                    });
                    _rows.Add((Rows[row], element));
                    if (isTransfer) TransferClear = frame.Clear;
                    else FrameClear = Math.Min(FrameClear, frame.Clear);
                }
            }

            /// <summary>The separators between every two rows, and their holes in the beams of the two.</summary>
            public void PlaceTies()
            {
                if (Steel.Ties <= 0 || _rows.Count < 2) return;
                // The same places between every two rows, so the separators at both sides of a frame share its holes; clear of the columns of its frames and of its transfer
                // frame, whose columns may be wider (with no central tunnel it has none: 0).
                var (halfA, halfB) = (Math.Max(HalfA, TransferHalfA), Math.Max(HalfB, TransferHalfB));
                var start = Low + 2 * halfA;
                var places = Places(Steel.Ties, start, High - 2 * halfB - start);
                var web = WebOf(Frames.Select(frame => frame.Element));
                for (var row = 0; row + 1 < _rows.Count; row++)
                {
                    var rows = Frames;
                    var (near, far) = (rows[row], rows[row + 1]);
                    var (a, b) = Side == PickTowerSide.A ? (far, near) : (near, far); // a is the one towards side A
                    var tie = _plan.TieBetween(Steel.Tie, a.Element.Beam.Section, b.Element.Beam.Section, b.X - a.X, web, "los separadores de marco " + Of(TunnelText(_plan.Rack, Index)));
                    if (tie == null) continue;
                    foreach (var y in places)
                        _plan._elements.Add(new PickTowerSteelElement
                        {
                            Kind = PickTowerSteelKind.CrossTie, Cross = Index, Row = row, IsAlong = false, OriginX = a.X + a.Element.Beam.Section.WebThickness / 2 + TipGap, OriginY = y,
                            Beam = tie.Parts, BeamStart = 0, BeamTop = tie.Top, Pieces = BeamPieces(tie.Parts, 0, tie.Top), TemplateName = Steel.Tie.TemplateName, Key = "S|" + KeyOf(tie.Parts.Beam), Own = Steel.Tie.Content,
                        });
                    // A frame along the tower has its front towards side B: the separator towards side A arrives at its back.
                    _plan.AddHoles(a.Element, tie, places.Select(y => y - a.Element.OriginY - a.Element.BeamStart), -1, isRight: false);
                    _plan.AddHoles(_plan.Now(b.Element), tie, places.Select(y => y - b.Element.OriginY - b.Element.BeamStart), -1, isRight: true);
                }
            }

            /// <summary>What the beams of the central tunnel ask of the transfer frame: holes for their plates, and that they fit at its web.</summary>
            public void CheckJoints(CentralTunnel central)
            {
                if (_rows.Count == 0 || _plan.Now(_rows[0].Element).Kind != PickTowerSteelKind.Transfer) return;
                var name = "Túneles, " + TunnelText(_plan.Rack, Index) + ": ";
                var top = _plan.Now(_rows[0].Element).BeamTop;
                // The beams of the central tunnel arrive at its web: both are on the same height, but a level that brings down one of the tunnels moves it alone.
                if (RaisedLines.Count > 0 && Math.Abs(_plan.CentralTop - _plan.AcrossTop) > 1e-6)
                {
                    var layout = _plan._plans.Layout;
                    var why = layout.Across.LoweredBy is int across && _plan.AcrossTop < _plan.CentralTop - 1e-6 ? " El " + PickTowerRules.LevelName(across).ToLowerInvariant() + " baja los túneles transversales."
                        : layout.Central.LoweredBy is int middle ? " El " + PickTowerRules.LevelName(middle).ToLowerInvariant() + " baja el túnel central." : string.Empty;
                    _plan.ErrorOnce(name + "el marco de transferencia queda a " + Inches(_plan.AcrossTop) + " y los marcos del túnel central a " + Inches(_plan.CentralTop)
                        + ": sus vigas no llegan a su alma." + why + " Sube ese nivel o elige marcos de menos peralte.");
                    return;
                }

                if (TransferSection.Height <= central.Section.Height + 1e-6)
                    _plan.WarningOnce(name + "el marco de transferencia (" + TransferSection.Designation + ") debería tener más peralte que las vigas del túnel central (" + central.Section.Designation + ").");
                var bottomFlange = top - TransferSection.Height + TransferSection.FlangeThickness;
                var topFlange = top - TransferSection.FlangeThickness;
                foreach (var line in RaisedLines)
                {
                    var transfer = _plan.Now(_rows[0].Element);
                    if (central.At(line) is not { } beam) continue;
                    var tipIsRight = Side == PickTowerSide.B;
                    var bottom = beam.BeamTop - beam.Beam.Section.Height;
                    if (Steel.Joint == PickTowerTransferJoint.Web && bottom < bottomFlange + PickTowerSteelSizes.Gap - 1e-6)
                        _plan.ErrorOnce(name + "con la viga al alma, la " + beam.Beam.Section.Designation + " del túnel central no cabe entre los patines de la " + TransferSection.Designation
                            + " del marco de transferencia: choca con el de abajo. Elige «Recortada, al ras» o un marco de transferencia de más peralte.");
                    var plate = beam.Beam.PlateAt(tipIsRight);
                    if (plate == null || plate.Kind != SteelBeamEndKind.EndPlate)
                    {
                        _plan.WarningOnce(name + "la punta de la viga del túnel central que llega al marco de transferencia no tiene placa de extremo: el alma de la transferencia no lleva sus barrenos."
                            + " Elige en «Punta que llega» una plantilla de viga con placa de extremo.");
                        continue;
                    }

                    if (beam.BeamTop + plate.Box.MaxY > topFlange + 1e-6 || beam.BeamTop + plate.Box.MinY < bottomFlange - 1e-6)
                    {
                        // Its holes would fall out of the web, and say it again in words of the engine: the reason is this one.
                        _plan.ErrorOnce(name + "la placa de la punta de la viga del túnel central (" + Inches(plate.Box.MaxY - plate.Box.MinY) + " de alto) no cabe entre los patines del marco de transferencia ("
                            + Inches(topFlange - bottomFlange) + ")." + (Steel.Tip == null ? " Elige en «Punta que llega» una plantilla de viga con una placa que sí quepa." : " Usa en su plantilla una placa más chica."));
                        continue;
                    }

                    // Nor out of what its patines and its copes leave of its own web, 1/8" from each.
                    var own = beam.Beam.Section;
                    var (copeTop, copeBottom) = (beam.Beam.CopeAt(tipIsRight, true), beam.Beam.CopeAt(tipIsRight, false));
                    var (webTop, webBottom) = (-(copeTop?.Depth ?? own.FlangeThickness), -own.Height + (copeBottom?.Depth ?? own.FlangeThickness));
                    if (plate.Box.MaxY > webTop - TipGap + 1e-6 || plate.Box.MinY < webBottom + TipGap - 1e-6)
                    {
                        _plan.ErrorOnce(name + "la placa de la punta de la viga del túnel central (" + Inches(plate.Box.MaxY - plate.Box.MinY) + " de alto) no cabe en lo que queda de su alma ("
                            + Inches(webTop - webBottom) + ")." + (Steel.Tip == null ? " Elige en «Punta que llega» una plantilla de viga con una placa más chica." : " Usa en su plantilla una placa más chica."));
                        continue;
                    }

                    // Its holes, where the plate is: along the transfer frame, the middle of the line.
                    var at = _plan.Lines[line] - transfer.OriginY - transfer.BeamStart;
                    _plan.AddHoleGroups(transfer, plate.Holes.Select(hole => (Along: at - hole.Z, Down: transfer.BeamTop - (beam.BeamTop + hole.Y))), plate.Plate.Holes?.Diameter ?? 0, 1, 0);
                }
            }
        }

        // ------------------------------------------------------------------ the engine

        private PickTowerSteelElement Add(PickTowerSteelElement element)
        {
            _elements.Add(element);
            return element;
        }

        /// <summary>A frame of that choice in its place, as its engine makes it, with what is wrong in it said once.</summary>
        private SteelFrameParts FrameOf(PickTowerFrameChoice choice, double span, double top, string name, string what)
        {
            var frame = new SteelFrame
            {
                Name = name ?? choice.TemplateName ?? string.Empty, Span = Math.Round(span, 4), SpanMode = SteelFrameSpanMode.Axes, Height = Math.Round(top, 4), HeightMode = SteelFrameHeightMode.TopOfBeam,
                Content = choice.Content, TemplateId = choice.TemplateId, TemplateName = choice.TemplateName,
            };
            if (_frames.TryGetValue(frame, out var known)) return known;
            foreach (var error in SteelFrameRules.ErrorsOf(frame, _sections)) ErrorOnce("Túneles, " + what + ": " + Lower(error));
            var parts = SteelFrameParts.Of(frame, _sections) ?? throw new InvalidOperationException("un perfil de " + what + " no está en el catálogo.");
            return _frames[frame] = parts;
        }

        private SteelBeamParts BeamOf(SteelBeamContent content, double length, string what)
        {
            var beam = new SteelBeam { Length = Math.Round(length, 4), Content = content };
            if (_beams.TryGetValue(beam, out var known)) return known;
            foreach (var error in SteelBeamRules.ErrorsOf(beam, _sections)) ErrorOnce("Túneles, " + what + ": " + Lower(error));
            var parts = SteelBeamParts.Of(beam, _sections) ?? throw new InvalidOperationException("el perfil de " + what + " no está en el catálogo.");
            return _beams[beam] = parts;
        }

        /// <summary>A separator and the elevation of its top.</summary>
        private sealed record Tie(SteelBeamParts Parts, double Top);

        // A separator between two webs that far apart: as long as what is left between them, and at the middle of the web every beam its tunnel joins has.
        private Tie TieBetween(PickTowerBeamChoice choice, SteelBeamSection a, SteelBeamSection b, double apart, (double High, double Low) web, string what)
        {
            var clear = apart - (a.WebThickness + b.WebThickness) / 2;
            var tie = BeamOf(choice.Content, clear - 2 * TipGap, what);
            var (high, low) = web;
            var tall = Math.Max(tie.Section.Height, tie.Plates.Select(plate => plate.Box.MaxY - plate.Box.MinY).DefaultIfEmpty(0).Max());
            if (tall > high - low - 2 * PickTowerSteelSizes.Gap + 1e-6)
                ErrorOnce("Túneles, " + what + ": la " + tie.Section.Designation + " no cabe entre los patines de las vigas que une (" + Inches(Math.Max(0, high - low)) + " de alma): usa una de menos peralte.");
            if (tie.Plates.Count(plate => plate.Kind == SteelBeamEndKind.EndPlate) < 2)
                WarningOnce("Túneles, " + what + ": su plantilla no tiene placa de extremo en las dos puntas, y se atornillan al alma con ella: revisa la plantilla.");
            var top = Math.Round((high + low) / 2 + tie.Section.Height / 2, 4);
            return new Tie(tie, top);
        }

        // What the webs of some beams have in common: under the lowest of their top flanges, over the highest of their bottom ones. Every separator of a tunnel goes at the middle of
        // it: at one height, the separators at both sides of a beam bolt through the same holes, as two at other heights would put holes over holes (a beam that goes down at a
        // transfer frame, or one of another section, would move theirs).
        private static (double High, double Low) WebOf(IEnumerable<PickTowerSteelElement> beams)
        {
            var all = beams.Where(one => one?.Beam != null).ToList();
            return all.Count == 0 ? (0, 0)
                : (all.Min(one => one.BeamTop - one.Beam.Section.FlangeThickness), all.Max(one => one.BeamTop - one.Beam.Section.Height + one.Beam.Section.FlangeThickness));
        }

        /// <summary>The separators of a span, at equal parts of it: the middle of each, from its start.</summary>
        internal static IReadOnlyList<double> Places(int count, double start, double span) =>
            Enumerable.Range(1, Math.Max(0, count)).Select(k => Math.Round(start + k * span / (count + 1), 4)).ToArray();

        // A stiffener under each post: as the first one of the template, or 3/8 in as wide and tall as the section.
        private IEnumerable<SteelBeamStiffener> StiffenersAt(SteelBeamContent content, IEnumerable<double> places, SteelBeamStiffenerSides sides)
        {
            var like = content.Stiffeners.FirstOrDefault();
            return places.Select(at => new SteelBeamStiffener
            {
                From = SteelBeamFrom.LeftEnd, At = Math.Round(at, 4), Count = 1, Sides = sides, Thickness = like?.Thickness ?? StiffenerThickness, Width = like?.Width, Height = like?.Height,
                Against = like?.Against ?? SteelBeamFlange.Top, Clip = like?.Clip ?? 0,
            });
        }

        // The holes of the plates of a row of separators in the web of a beam: one group for each hole of a plate, as many times as separators, and the beam made again with them.
        // A separator along the tower has its front towards side B, which is the way the beam it arrives at goes (toward +1); one across has its front towards line 0 (-1).
        private void AddHoles(PickTowerSteelElement element, Tie tie, IEnumerable<double> places, int toward, bool isRight)
        {
            var at = places.ToList();
            var plate = tie.Parts.PlateAt(isRight);
            if (plate == null || at.Count == 0) return;
            var every = at.Count > 1 ? at[1] - at[0] : 0;
            AddHoleGroups(element, plate.Holes.Select(hole => (Along: at[0] + toward * hole.Z, Down: element.BeamTop - (tie.Top + hole.Y))), plate.Plate.Holes?.Diameter ?? 0, at.Count, every);
        }

        private void AddHoleGroups(PickTowerSteelElement element, IEnumerable<(double Along, double Down)> holes, double diameter, int count, double every)
        {
            if (diameter <= 0) return;
            var groups = holes.Select(hole => new SteelBeamHoleGroup
            {
                Place = SteelBeamHolePlace.Web, Diameter = diameter, Rows = 1, Columns = 1, From = SteelBeamFrom.LeftEnd, At = Math.Round(hole.Along, 4), Top = Math.Round(hole.Down, 4),
                Count = count, Every = Math.Round(every, 4),
            }).ToList();
            element = Now(element);
            var index = _elements.IndexOf(element);
            if (index < 0 || groups.Count == 0) return;
            var beam = element.Beam.Beam;
            var content = beam.Content with { HoleGroups = beam.Content.HoleGroups.Concat(groups.Where(group => !beam.Content.HoleGroups.Contains(group))).Distinct().ToArray() };
            if (content.Equals(beam.Content)) return;
            _elements[index] = Rebuilt(element, content);
            Retarget(element, _elements[index]);
        }

        // The same piece with other holes in its beam.
        private PickTowerSteelElement Rebuilt(PickTowerSteelElement element, SteelBeamContent content)
        {
            if (element.Frame == null || element.Kind == PickTowerSteelKind.Junction)
            {
                var beam = BeamOf(content, element.Beam.Beam.Length, "una viga de los túneles");
                var pieces = BeamPieces(beam, element.BeamStart, element.BeamTop);
                var kept = element.Frame != null && element.Kept is bool isRight ? element.Frame.SideAt(isRight).Pieces : Array.Empty<SteelColumnPiece>();
                return new PickTowerSteelElement
                {
                    Kind = element.Kind, Line = element.Line, Cross = element.Cross, Row = element.Row, IsAlong = element.IsAlong, OriginX = element.OriginX, OriginY = element.OriginY,
                    Frame = element.Frame, Beam = beam, BeamStart = element.BeamStart, BeamTop = element.BeamTop, Kept = element.Kept, Pieces = kept.Concat(pieces).ToArray(),
                    TemplateName = element.TemplateName, Own = element.Own,
                    Key = (element.Frame == null ? "V|" : "J|" + element.Kept + "|" + KeyOf(element.Frame.SideAt(element.Kept.Value).Own) + "|") + KeyOf(beam.Beam),
                };
            }

            var frame = element.Frame.Frame;
            var parts = FrameOf(new PickTowerFrameChoice(frame.TemplateId, frame.TemplateName, frame.Content with { Beam = content }), frame.Span, frame.Height, frame.Name, "un marco de los túneles");
            return new PickTowerSteelElement
            {
                Kind = element.Kind, Line = element.Line, Cross = element.Cross, Row = element.Row, IsAlong = element.IsAlong, OriginX = element.OriginX, OriginY = element.OriginY,
                Frame = parts, Beam = parts.Beam, BeamStart = parts.Left.Tip, BeamTop = parts.Top, Pieces = parts.Pieces.ToArray(), TemplateName = element.TemplateName, Key = "M|" + KeyOf(parts.Frame), Own = element.Own,
            };
        }

        // Who held the piece before it got its holes holds the new one.
        private readonly Dictionary<PickTowerSteelElement, PickTowerSteelElement> _moved = new Dictionary<PickTowerSteelElement, PickTowerSteelElement>();

        private void Retarget(PickTowerSteelElement before, PickTowerSteelElement after) => _moved[before] = after;

        /// <summary>The piece as it is now, with every hole it got.</summary>
        internal PickTowerSteelElement Now(PickTowerSteelElement element)
        {
            while (element != null && _moved.TryGetValue(element, out var next)) element = next;
            return element;
        }

        /// <summary>The solids of a beam in the coordinates of its piece: its left tip there, its top at that elevation.</summary>
        private static IReadOnlyList<SteelColumnPiece> BeamPieces(SteelBeamParts beam, double start, double top)
        {
            var body = 1000;
            return SteelFrameBeam.PiecesOf(beam, () => ++body).Select(piece => SteelFrameParts.Moved(piece, new SteelPoint(start, top, 0))).ToArray();
        }

        private static string KeyOf(SteelFrame frame) => SteelFrameDocumentText(frame);

        private static string KeyOf(SteelBeam beam) => Math.Round(beam.Length, 4).ToString(CultureInfo.InvariantCulture) + "|" + RackCad.Application.Persistence.SteelBeamDocument.TextOf(beam.Content);

        private static string KeyOf(SteelColumn column) => Math.Round(column.Height, 4).ToString(CultureInfo.InvariantCulture) + "|"
            + System.Text.Json.JsonSerializer.Serialize(RackCad.Application.Persistence.SteelColumnContentDocument.FromDomain(column.Content));

        private static string SteelFrameDocumentText(SteelFrame frame) => Math.Round(frame.Span, 4).ToString(CultureInfo.InvariantCulture) + "|" + Math.Round(frame.Height, 4).ToString(CultureInfo.InvariantCulture)
            + "|" + RackCad.Application.Persistence.SteelFrameDocument.TextOf(frame.Content);

        // ------------------------------------------------------------------ what is said

        private void Error(string text) => _issues.Add(new PickTowerIssue(PickTowerIssueSeverity.Error, null, text));

        private void Warning(string text) => _issues.Add(new PickTowerIssue(PickTowerIssueSeverity.Warning, null, text));

        private void ErrorOnce(string text)
        {
            if (_said.Add(text)) Error(text);
        }

        private void WarningOnce(string text)
        {
            if (_said.Add(text)) Warning(text);
        }

        private static string Lower(string text) => string.IsNullOrEmpty(text) ? text : char.ToLowerInvariant(text[0]) + text.Substring(1);

        internal static string Inches(double value) => PickTowerNumbers.Inches(Math.Round(value, 2));

        // ------------------------------------------------------------------ the BOM

        /// <summary>
        /// The components of the steel, in the part «Estructura»: each frame a «Marco rígido» with the pieces of its columns and its beam, as their pages count them; a beam with no frame,
        /// a «Viga»; the separators, «Separador de marco». Equal ones are one line.
        /// </summary>
        internal IEnumerable<BomComponent> Components()
        {
            foreach (var element in _elements)
            {
                switch (element.Kind)
                {
                    case PickTowerSteelKind.CentralTie:
                    case PickTowerSteelKind.CrossTie:
                        var tie = SteelBeamBom.Build(element.Beam.Beam, _sections).Components.Single();
                        tie.Category = TieCategory;
                        tie.ProfileId = (element.TemplateName ?? element.Beam.Section.Designation) + "-" + tie.ProfileId;
                        tie.Description = Named(element.TemplateName, tie.Description);
                        yield return tie;
                        break;
                    case PickTowerSteelKind.EdgeBeam:
                        var beam = SteelBeamBom.Build(element.Beam.Beam, _sections).Components.Single();
                        beam.Description = Named(element.TemplateName, beam.Description) + (element.Cross >= 0 ? "; llega al marco de transferencia" : "; entre los postes de orilla");
                        yield return beam;
                        break;
                    case PickTowerSteelKind.Junction when element.Kept == null:
                        var alone = SteelBeamBom.Build(element.Beam.Beam, _sections).Components.Single();
                        alone.Description = Named(element.TemplateName, alone.Description) + "; llega a los dos marcos de transferencia";
                        yield return alone;
                        break;
                    default:
                        yield return FrameComponent(element);
                        break;
                }
            }
        }

        private BomComponent FrameComponent(PickTowerSteelElement element)
        {
            var parts = element.Frame;
            var sides = element.Kind == PickTowerSteelKind.Junction ? new[] { parts.SideAt(element.Kept.Value) } : parts.Sides.ToArray();
            var columns = sides.Select(side => SteelColumnBom.Build(side.Own, _sections).Components.Single()).ToList();
            var beam = SteelBeamBom.Build(element.Beam.Beam, _sections).Components.Single();
            var pieces = columns.Concat(new[] { beam }).SelectMany(component => component.Pieces.Select(piece => (piece, count: component.Quantity)))
                .GroupBy(one => (one.piece.Category, one.piece.ProfileId, one.piece.Description, Length: Math.Round(one.piece.Length, 4)))
                .Select(same => new BomLine
                {
                    Category = same.Key.Category, ProfileId = same.Key.ProfileId, Description = same.Key.Description, Length = same.Key.Length, Quantity = same.Sum(one => one.piece.Quantity * one.count),
                }).ToList();
            var what = element.Kind switch
            {
                PickTowerSteelKind.Transfer => ", de transferencia",
                PickTowerSteelKind.Junction => ", sin la columna del lado " + (element.Kept.Value ? "A" : "B") + ": su viga llega al marco de transferencia",
                _ => string.Empty,
            };
            var description = (element.Kind == PickTowerSteelKind.Junction
                    ? "Columna " + sides[0].Section.Designation + ", viga " + element.Beam.Section.Designation
                    : SteelFrameBom.DescriptionOf(parts))
                + SteelBeamBom.WorkOf(element.Beam) // its holes and its copes, as the page of the beam says them
                + "; claro " + Inches(element.Kind == PickTowerSteelKind.Junction ? element.Beam.Beam.Length : parts.SpanOfFaces) + ", alto " + Inches(element.BeamTop) + what;
            // The marks of its columns and its beam as their pages give them: two frames whose beams have their holes or their copes elsewhere are two pieces.
            var mark = Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(string.Join("|", columns.Append(beam)
                .Select(component => component.ProfileId + "/" + Math.Round(component.Length, 4).ToString(CultureInfo.InvariantCulture) + "x" + component.Quantity))))).Substring(0, 6);
            return new BomComponent
            {
                Category = FrameCategory,
                ProfileId = (element.TemplateName ?? parts.Beam.Section.Designation) + "-" + mark,
                Description = Named(element.TemplateName, description),
                Length = 0,
                Quantity = 1,
                Pieces = pieces,
            };
        }

        private static string Named(string template, string description) => string.IsNullOrWhiteSpace(template) ? description : "«" + template.Trim() + "» " + description;
    }
}
