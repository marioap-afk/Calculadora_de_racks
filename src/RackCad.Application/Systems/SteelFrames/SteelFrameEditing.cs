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
    /// <summary>
    /// I-88: the changes of a frame that are more than one value: the frame the page starts with, another column or another beam, and a base only for it. The measures it offers are the
    /// ones of the approved sketch (D-55 to D-65).
    /// </summary>
    public static class SteelFrameEditing
    {
        public const double StartSpan = 240, StartHeight = 144, StartClear = 108;

        /// <summary>A column goes on 6" over the beam; one that ends there has a cap of 1/2".</summary>
        public const double StartAbove = 6, StartCap = 0.5;

        /// <summary>The frame the page starts with: two equal columns on their base plates, a beam and the first joint of the list at both sides.</summary>
        public static SteelFrame Start(StructuralSectionCatalog catalog)
        {
            var side = new SteelFrameSide { Column = ColumnOf(SteelColumnEditing.StartSection, catalog), Top = new SteelFrameTop(StartAbove), Joint = SteelFrameJoints.New(SteelFrameJointKind.HaunchPlate) };
            return new SteelFrame { Span = StartSpan, Height = StartHeight, Content = new SteelFrameContent { Left = side, Right = side, Beam = BeamOf(SteelBeamEditing.StartSection) } };
        }

        /// <summary>A column that is only a section of the catalog, on the base plate its page offers for it.</summary>
        public static SteelColumnContent ColumnOf(string sectionId, StructuralSectionCatalog catalog)
        {
            var content = new SteelColumnContent { SectionId = sectionId };
            return content with { Base = SteelColumnEditing.BaseFor(SteelColumnSection.Of(content, catalog)) };
        }

        /// <summary>A beam that is only a section of the catalog.</summary>
        public static SteelBeamContent BeamOf(string sectionId) => new SteelBeamContent { SectionId = sectionId };

        /// <summary>The frame with one of its sides changed, or both.</summary>
        public static SteelFrame With(SteelFrame frame, bool isRight, bool isBoth, Func<SteelFrameSide, SteelFrameSide> change) => frame with
        {
            Content = frame.Content with { Left = isBoth || !isRight ? change(frame.Content.Left) : frame.Content.Left, Right = isBoth || isRight ? change(frame.Content.Right) : frame.Content.Right },
        };

        /// <summary>The base only for this frame starts as the one its column has, or as the one offered for its section; of its gussets, with the ones of the flanges.</summary>
        public static SteelFrameBase BaseFor(SteelFrameSide side, StructuralSectionCatalog catalog)
        {
            var column = SteelFrameParts.ColumnOf(side with { Base = null }, false, catalog);
            return new SteelFrameBase(column?.Base ?? SteelColumnEditing.BaseFor(SteelColumnSection.Of(column, catalog)), column?.Base == null ? null : column.Gussets.FirstOrDefault(gusset => gusset.Place == SteelColumnPlace.FirstAndSecond));
        }

        /// <summary>The gussets offered for the base of a side, at its flanges.</summary>
        public static SteelColumnGusset GussetFor(SteelFrameSide side, StructuralSectionCatalog catalog)
        {
            var column = SteelFrameParts.ColumnOf(side, false, catalog);
            return SteelColumnEditing.GussetFor(SteelColumnSection.Of(column, catalog), column?.Base) with { Count = 1 };
        }

        /// <summary>The same with gussets under its cap, which goes past the column at least 4" at each side for them.</summary>
        public static SteelFrameOver WithCapGusset(SteelFrameOver over, SteelFrameJoint resolved, SteelColumnSection column) => over with
        {
            CapGusset = new SteelFrameCapGusset(6, 0.5),
            CapAlong = column != null && (resolved.Over.CapAlong - column.Width) / 2 < 2.5 ? Math.Ceiling(column.Width + 8 - 1e-9) : over.CapAlong,
        };
    }
}
