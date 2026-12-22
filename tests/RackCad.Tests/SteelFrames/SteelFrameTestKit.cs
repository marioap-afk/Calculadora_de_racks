using System;
using System.Collections.Generic;
using System.Linq;
using RackCad.Application.StructuralSections;
using RackCad.Application.Systems.SteelFrames;
using RackCad.Domain.Systems.SteelBeams;
using RackCad.Domain.Systems.SteelColumns;
using RackCad.Domain.Systems.SteelFrames;

namespace RackCad.Tests
{
    /// <summary>I-88: the frames of the tests, with the AISC catalog of the repository.</summary>
    internal static class SteelFrameTestKit
    {
        internal static StructuralSectionCatalog Catalog => SteelBeamTestKit.Catalog;

        internal static IReadOnlyList<SteelFrameJointKind> Kinds { get; } = Enum.GetValues<SteelFrameJointKind>();

        /// <summary>The column «C-1» of the sketch: a W12X65 on 22 × 22 × 1 1/4 with gussets, and its cap.</summary>
        internal static SteelColumnContent ColumnC1 => SteelFrameEditing.ColumnOf(SteelColumnTestKit.W12, Catalog) with
        {
            Gussets = new[] { new SteelColumnGusset { Place = SteelColumnPlace.FirstAndSecond, Count = 1, Spacing = 4, Thickness = 0.5, Along = 4.5, Tall = 9, Clip = 0.75 } },
            Cap = new SteelColumnCap { Width = 14, Depth = 14, Thickness = 0.75 },
        };

        /// <summary>The frame of the approved sketch: 240 between axes, 144 to the top of a W21X44, two C-1 that go on 6" and an end plate with its gusset at both sides.</summary>
        internal static SteelFrame Sketch(SteelFrameJointKind kind = SteelFrameJointKind.HaunchPlate) => SteelFrameEditing.Start(Catalog).Both(side => side with { Column = ColumnC1, Joint = SteelFrameJoints.New(kind) }) with { Name = "Marco 1" };

        internal static SteelFrame Both(this SteelFrame frame, Func<SteelFrameSide, SteelFrameSide> change) => SteelFrameEditing.With(frame, false, true, change);

        internal static SteelFrame Side(this SteelFrame frame, bool isRight, Func<SteelFrameSide, SteelFrameSide> change) => SteelFrameEditing.With(frame, isRight, false, change);

        internal static SteelFrame Joint(this SteelFrame frame, Func<SteelFrameJoint, SteelFrameJoint> change) => frame.Both(side => side with { Joint = change(side.Joint) });

        internal static SteelFrame WithBeam(this SteelFrame frame, SteelBeamContent beam) => frame with { Content = frame.Content with { Beam = beam } };

        internal static SteelFrameParts Parts(this SteelFrame frame) => SteelFrameParts.Of(frame, Catalog);

        internal static IReadOnlyList<string> Errors(this SteelFrame frame) => SteelFrameRules.ErrorsOf(frame, Catalog);

        internal static IReadOnlyList<string> Notices(this SteelFrame frame) => SteelFrameRules.NoticesOf(frame, Catalog);
    }
}
