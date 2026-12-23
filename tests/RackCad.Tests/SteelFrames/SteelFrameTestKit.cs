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

        /// <summary>The column «C-2» of the sketch, the one of the Owner's case: a W12X65 on 22 × 22 × 1 1/4 with gussets, and its cap; nothing for a beam.</summary>
        internal static SteelColumnContent ColumnC2 => SteelFrameEditing.ColumnOf(SteelColumnTestKit.W12, Catalog) with
        {
            Gussets = new[] { new SteelColumnGusset { Place = SteelColumnPlace.FirstAndSecond, Count = 1, Spacing = 4, Thickness = 0.5, Along = 4.5, Tall = 9, Clip = 0.75 } },
            Cap = new SteelColumnCap { Width = 14, Depth = 14, Thickness = 0.75 },
        };

        /// <summary>240 between axes and 144 to the top of a W21X44, on two C-2: none of the pieces has anything for the other.</summary>
        internal static SteelFrame Bare => Of(ColumnC2, SteelFrameEditing.BeamOf(SteelBeamTestKit.W21));

        internal static SteelFrame Of(SteelColumnContent column, SteelBeamContent beam)
        {
            var side = new SteelFrameSide { Column = column, Above = SteelFrameEditing.StartAbove };
            return new SteelFrame { Name = "Marco 1", Span = 240, Height = 144, Content = new SteelFrameContent { Left = side, Right = side, Beam = beam } };
        }

        /// <summary>The same with that joint in both pieces, as RackCad puts it.</summary>
        internal static SteelFrame Sketch(SteelFrameJointKind kind = SteelFrameJointKind.HaunchPlate) => Bare.Joined(kind);

        internal static SteelFrame Joined(this SteelFrame frame, SteelFrameJointKind kind, bool isRight = false) =>
            (SteelFrameFixes.With(frame.Check(), isRight, kind, Catalog) ?? throw new InvalidOperationException("No se pudo poner «" + SteelFrameJoints.LabelOf(kind) + "».")).Frame;

        /// <summary>The same with the column of one and the beam of the other, as when they come from two templates.</summary>
        internal static SteelFrame Mixed(SteelFrame ofColumn, SteelFrame ofBeam) => ofColumn with { Content = ofColumn.Content with { Beam = ofBeam.Content.Beam } };

        internal static SteelFrame Both(this SteelFrame frame, Func<SteelFrameSide, SteelFrameSide> change) => SteelFrameEditing.With(frame, false, true, change);

        internal static SteelFrame Side(this SteelFrame frame, bool isRight, Func<SteelFrameSide, SteelFrameSide> change) => SteelFrameEditing.With(frame, isRight, false, change);

        internal static SteelFrame WithBeam(this SteelFrame frame, SteelBeamContent beam) => frame with { Content = frame.Content with { Beam = beam } };

        internal static SteelFrameParts Parts(this SteelFrame frame) => SteelFrameParts.Of(frame, Catalog);

        internal static SteelFrameCheck Check(this SteelFrame frame) => new SteelFrameCheck(frame.Parts());

        internal static IReadOnlyList<string> Errors(this SteelFrame frame) => SteelFrameRules.ErrorsOf(frame, Catalog);

        internal static IReadOnlyList<string> Notices(this SteelFrame frame) => SteelFrameRules.NoticesOf(frame, Catalog);

        internal static IReadOnlyList<SteelFrameFix> Fixes(this SteelFrame frame, bool isRight = false, SteelFrameJointKind? kind = null) => SteelFrameFixes.Of(frame.Check(), isRight, Catalog, kind);
    }
}
