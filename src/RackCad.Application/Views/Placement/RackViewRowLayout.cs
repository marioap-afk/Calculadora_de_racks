using System;
using System.Collections.Generic;
using System.Linq;

namespace RackCad.Application.Views.Placement
{
    /// <summary>
    /// How the views of one insertion of the RackCad window are placed (I-90, V11 of the audit of parity A). <see cref="Manual"/> is the
    /// behaviour of before and the default: AutoCAD asks the point of every view with the jig. <see cref="Automatic"/> asks only the point of
    /// the first view and puts the others in a row to its right (<see cref="RackViewRowLayout"/>), as the mezzanine places its views.
    /// </summary>
    public enum RackViewPlacementMode
    {
        Manual = 0,
        Automatic = 1,
    }

    /// <summary>
    /// A box of the plane (drawing units), from its lower left corner to its upper right one. A view measured in its block is a box relative
    /// to the insertion point of its reference; a view in the drawing is a box in the world.
    /// </summary>
    public readonly record struct RackViewBox(double MinX, double MinY, double MaxX, double MaxY)
    {
        /// <summary>Every bound is a finite number and the box is not inverted: only such a box can be used to place a view.</summary>
        public bool IsValid => IsFinite(MinX) && IsFinite(MinY) && IsFinite(MaxX) && IsFinite(MaxY) && MinX <= MaxX && MinY <= MaxY;

        public double Width => MaxX - MinX;

        /// <summary>The box moved by (dx, dy): a box of a block taken to the insertion point of its reference.</summary>
        public RackViewBox Offset(double dx, double dy) => new RackViewBox(MinX + dx, MinY + dy, MaxX + dx, MaxY + dy);

        /// <summary>
        /// The two boxes are nearer than <paramref name="gap"/> (they touch or cross when the gap is zero). Two boxes exactly
        /// <paramref name="gap"/> apart do not overlap.
        /// </summary>
        public bool Overlaps(RackViewBox other, double gap)
            => MinX < other.MaxX + gap && other.MinX < MaxX + gap && MinY < other.MaxY + gap && other.MinY < MaxY + gap;

        /// <summary>The smallest box that holds both.</summary>
        public RackViewBox Union(RackViewBox other)
            => new RackViewBox(Math.Min(MinX, other.MinX), Math.Min(MinY, other.MinY), Math.Max(MaxX, other.MaxX), Math.Max(MaxY, other.MaxY));

        private static bool IsFinite(double value) => !double.IsNaN(value) && !double.IsInfinity(value);
    }

    /// <summary>Where the next view of the row goes (its insertion point), or why the row cannot place it.</summary>
    public readonly record struct RackViewRowStep(bool CanPlace, double X, double Y, double Z, string Reason)
    {
        public static RackViewRowStep At(double x, double y, double z) => new RackViewRowStep(true, x, y, z, null);

        public static RackViewRowStep Refused(string reason) => new RackViewRowStep(false, 0.0, 0.0, 0.0, reason);
    }

    /// <summary>
    /// The automatic placement of the views of one insertion (I-90, V11), with no AutoCAD: the rule the Plugin follows and the tests prove.
    /// <list type="bullet">
    /// <item>The first view is placed by the user with the jig (<see cref="Start"/>): its insertion point is the ground of the row, so the
    /// frontals and laterals of a row stand on one floor line, as the mezzanine does (<c>MezzanineViews</c>: «the ones of a row have one
    /// ground»).</item>
    /// <item>Every next view goes to the right of the last one placed: its left edge, as its block really measures, is <see cref="Gap"/>
    /// beyond the right edge of the last one. No width is assumed: every box is the measure of the block in the drawing.</item>
    /// <item>A view never comes nearer than <see cref="Gap"/> to a view of the drawing (the obstacles given at the start) nor to a view of
    /// this row: when its place would, it moves right past that view, and again until it is clear. It only moves right, so it ends.</item>
    /// <item>The references keep the orientation and the scale of the jig (no rotation, scale 1): the row runs along the X of the world, the
    /// axis the views are drawn along, with the Z of the first point.</item>
    /// <item>A box that cannot be measured with certainty (not finite, inverted, or a view with geometry AutoCAD could not bound) is never
    /// guessed: the step is refused with its reason and the caller asks that point with the jig. After a view the row cannot measure the
    /// row cannot go on (it does not know where that view ends), so the rest is asked with the jig too.</item>
    /// </list>
    /// </summary>
    public sealed class RackViewRowLayout
    {
        /// <summary>
        /// The room between two views of the row, in drawing units (inches, the unit RackCad draws in; I-05 warns when the drawing is not in
        /// inches): the same ten feet as between the views of a mezzanine (<c>MezzanineViews.Gap</c>), so the two read the same.
        /// </summary>
        public const double Gap = 120.0;

        /// <summary>Why the first view could not be measured.</summary>
        public const string FirstUnmeasuredReason = "no se pudo medir la primera vista";

        /// <summary>Why a view could not be measured.</summary>
        public const string UnmeasuredReason = "no se pudo medir la vista";

        /// <summary>Why the row stopped after a view it could not measure.</summary>
        public const string AfterUnmeasuredReason = "no se pudo medir una vista anterior de la fila";

        /// <summary>Why the row stopped when the views of the drawing could not be read (null obstacles).</summary>
        public const string DrawingUnreadReason = "no se pudieron leer las vistas del dibujo";

        private readonly List<RackViewBox> _obstacles = new List<RackViewBox>();
        private RackViewBox _last;
        private string _stopped;

        /// <summary>The first view was placed: the row knows its ground.</summary>
        public bool HasStart { get; private set; }

        /// <summary>The Y of the insertion point of every view of the row (that of the first one).</summary>
        public double GroundY { get; private set; }

        /// <summary>The Z of the insertion point of every view of the row (that of the first one).</summary>
        public double Z { get; private set; }

        /// <summary>Why the row cannot place more views; null while it can.</summary>
        public string StoppedReason => _stopped;

        /// <summary>The boxes the row keeps away from: the views of the drawing at the start and every view of the row.</summary>
        public IReadOnlyList<RackViewBox> Obstacles => _obstacles;

        /// <summary>
        /// The first view was placed at (x, y, z) by the user. <paramref name="local"/> is its box measured in its block (relative to the
        /// insertion point), null when it could not be measured; <paramref name="obstacles"/> are the boxes of the views of the drawing, in
        /// the world (an invalid one is left out: it bounds nothing); null when they could not be read, and then the row stops.
        /// </summary>
        public void Start(double x, double y, double z, RackViewBox? local, IEnumerable<RackViewBox> obstacles)
        {
            if (HasStart) throw new InvalidOperationException("ROW_ALREADY_STARTED");
            HasStart = true;
            GroundY = y;
            Z = z;
            if (obstacles == null)
            {
                _stopped = DrawingUnreadReason; // without the views of the drawing the row could cover one: it is never guessed
                return;
            }

            _obstacles.AddRange(obstacles.Where(o => o.IsValid));
            if (local is RackViewBox box && box.IsValid)
            {
                _last = box.Offset(x, y);
                _obstacles.Add(_last);
            }
            else
            {
                _stopped = FirstUnmeasuredReason;
            }
        }

        /// <summary>
        /// Where the next view goes, given its box measured in its block (null when it could not be measured). It does not record it: the
        /// caller places the view there and then calls <see cref="Placed"/>.
        /// </summary>
        public RackViewRowStep Next(RackViewBox? local)
        {
            if (!HasStart) throw new InvalidOperationException("ROW_NOT_STARTED");
            if (_stopped != null) return RackViewRowStep.Refused(_stopped);
            if (!(local is RackViewBox box) || !box.IsValid) return RackViewRowStep.Refused(UnmeasuredReason);

            var x = _last.MaxX + Gap - box.MinX;
            var y = GroundY;
            // Each pass moves the view right past one box it came near; once past a box it never comes back to it, so at most one pass per box.
            for (var pass = 0; pass <= _obstacles.Count; pass++)
            {
                var placed = box.Offset(x, y);
                var near = _obstacles.Where(o => placed.Overlaps(o, Gap)).ToList();
                if (near.Count == 0) return RackViewRowStep.At(x, y, Z);
                x = near.Max(o => o.MaxX) + Gap - box.MinX;
            }

            return RackViewRowStep.Refused(NoRoomReason);
        }

        /// <summary>Why the row found no place (it cannot happen with finite boxes; it is said, never guessed).</summary>
        public const string NoRoomReason = "no se encontró un sitio libre en la fila";

        /// <summary>
        /// A view of the row was placed at (x, y): with its box (relative to the insertion point) the row goes on from it; with null (the
        /// view could not be measured and the user placed it) the row stops, because it no longer knows where its last view ends.
        /// </summary>
        public void Placed(double x, double y, RackViewBox? local)
        {
            if (!HasStart) throw new InvalidOperationException("ROW_NOT_STARTED");
            if (local is RackViewBox box && box.IsValid && _stopped == null)
            {
                _last = box.Offset(x, y);
                _obstacles.Add(_last);
                return;
            }

            _stopped ??= AfterUnmeasuredReason;
        }
    }
}
