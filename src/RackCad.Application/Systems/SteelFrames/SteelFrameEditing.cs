using System;
using System.Linq;
using RackCad.Application.StructuralSections;
using RackCad.Application.Systems.SteelBeams;
using RackCad.Application.Systems.SteelColumns;
using RackCad.Domain.Systems.SteelBeams;
using RackCad.Domain.Systems.SteelColumns;
using RackCad.Domain.Systems.SteelFrames;

namespace RackCad.Application.Systems.SteelFrames
{
    /// <summary>I-88: the changes of a frame that are more than one value: the frame the page starts with, and another column or another beam.</summary>
    public static class SteelFrameEditing
    {
        public const double StartSpan = 240, StartHeight = 144;

        /// <summary>A column that does not say it goes on 6" over the beam.</summary>
        public const double StartAbove = 6;

        /// <summary>What a beam with an end plate leaves to the column, so it goes in; and what one that goes over it goes past it.</summary>
        internal const double StartGap = 0.125, StartOverhang = 6;

        /// <summary>The frame the page starts with: two equal columns on their base plates and a beam, made here, with the first joint of the list in both.</summary>
        public static SteelFrame Start(StructuralSectionCatalog catalog)
        {
            var side = new SteelFrameSide { Column = ColumnOf(SteelColumnEditing.StartSection, catalog), Above = StartAbove };
            var frame = new SteelFrame { Span = StartSpan, Height = StartHeight, Content = new SteelFrameContent { Left = side, Right = side, Beam = BeamOf(SteelBeamEditing.StartSection) } };
            return SteelFrameRules.ErrorsOf(frame, catalog).Count == 0 && SteelFrameParts.Of(frame, catalog) is { } parts && SteelFrameFixes.With(new SteelFrameCheck(parts), false, SteelFrameJointKind.HaunchPlate, catalog) is { } joined ? joined.Frame : frame;
        }

        /// <summary>A column that is only a section of the catalog, on the base plate its page offers for it.</summary>
        public static SteelColumnContent ColumnOf(string sectionId, StructuralSectionCatalog catalog)
        {
            var content = new SteelColumnContent { SectionId = sectionId };
            return content with { Base = SteelColumnEditing.BaseFor(SteelColumnSection.Of(content, catalog)) };
        }

        /// <summary>A beam that is only a section of the catalog.</summary>
        public static SteelBeamContent BeamOf(string sectionId) => new SteelBeamContent { SectionId = sectionId };

        /// <summary>The frame with one of its sides changed.</summary>
        public static SteelFrame With(SteelFrame frame, bool isRight, Func<SteelFrameSide, SteelFrameSide> change) => frame with
        {
            Content = isRight ? frame.Content with { Right = change(frame.Content.Right) } : frame.Content with { Left = change(frame.Content.Left) },
        };

        /// <summary>The frame with one of its sides changed, or both.</summary>
        public static SteelFrame With(SteelFrame frame, bool isRight, bool isBoth, Func<SteelFrameSide, SteelFrameSide> change) =>
            isBoth ? With(With(frame, false, change), true, change) : With(frame, isRight, change);

        /// <summary>Another column in a side: a template of the drawing, as it is now, or one that is only of this frame.</summary>
        public static SteelFrameSide WithColumn(SteelFrameSide side, SteelColumnContent column, SteelColumnTemplate template) =>
            side with { Column = column, ColumnTemplateId = template?.Id, ColumnTemplateName = template?.Name, ColumnAsTaken = null };

        /// <summary>Another beam: a template of the drawing, as it is now, or one that is only of this frame.</summary>
        public static SteelFrameContent WithBeam(SteelFrameContent content, SteelBeamContent beam, SteelBeamTemplate template) =>
            content with { Beam = beam, BeamTemplateId = template?.Id, BeamTemplateName = template?.Name, BeamAsTaken = null };

        /// <summary>The column of a side changed only for this frame. As its template had it when it was taken, it is not changed.</summary>
        public static SteelFrameSide WithOwnColumn(SteelFrameSide side, SteelColumnContent column)
        {
            if (side.Column == column) return side;
            var taken = side.ColumnTemplateId == null ? null : side.ColumnAsTaken ?? side.Column;
            return side with { Column = column, ColumnAsTaken = column.Equals(taken) ? null : taken };
        }

        /// <summary>That template is not what it was when the column of that side was taken from it.</summary>
        public static bool IsBehind(SteelFrameSide side, SteelColumnTemplate template) => template != null && !template.Content.Equals(side.ColumnAsTaken ?? side.Column);

        /// <summary>The same of the beam.</summary>
        public static bool IsBehind(SteelFrameContent content, SteelBeamTemplate template) => template != null && !template.Content.Equals(content.BeamAsTaken ?? content.Beam);

        /// <summary>
        /// What the page of the column gives back of the one it was shown: what that column has for the beam of the frame goes where the frame puts it, and keeps the height it was made with,
        /// which the loose columns of its template have.
        /// </summary>
        public static SteelColumnContent Returned(SteelFramePlacedSide side, SteelColumnContent changed)
        {
            if (side?.Arrival is not int at || side.Side.Column.Arrivals[at] is not { From: SteelColumnFrom.Bottom } own || side.Own.Content.Arrivals[at] is not { } shown || shown.At == own.At) return changed;
            var ones = changed.Arrivals.ToArray();
            var place = Array.IndexOf(ones, shown);
            if (place < 0) place = ones.Length == side.Side.Column.Arrivals.Count ? at : -1;
            if (place < 0 || ones[place].From != SteelColumnFrom.Bottom || ones[place].At != shown.At) return changed;
            ones[place] = ones[place] with { At = own.At };
            return changed with { Arrivals = ones };
        }

        /// <summary>The beam changed only for this frame.</summary>
        public static SteelFrameContent WithOwnBeam(SteelFrameContent content, SteelBeamContent beam)
        {
            if (content.Beam == beam) return content;
            var taken = content.BeamTemplateId == null ? null : content.BeamAsTaken ?? content.Beam;
            return content with { Beam = beam, BeamAsTaken = beam.Equals(taken) ? null : taken };
        }
    }
}
