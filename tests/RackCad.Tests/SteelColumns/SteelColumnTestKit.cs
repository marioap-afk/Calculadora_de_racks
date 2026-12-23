using System;
using System.Collections.Generic;
using System.Linq;
using RackCad.Application.StructuralSections;
using RackCad.Application.Systems.SteelColumns;
using RackCad.Domain.Systems.SteelBeams;
using RackCad.Domain.Systems.SteelColumns;

namespace RackCad.Tests
{
    /// <summary>I-88: the columns of the tests, with the AISC catalog of the repository.</summary>
    internal static class SteelColumnTestKit
    {
        internal const string W12 = "AISC-W-W12X65"; // d 12.1, bf 12, tw 0.39, tf 0.605
        internal const string Hss = "AISC-HSS-RECT-HSS8X8X_375";
        internal const string LongHss = "AISC-HSS-RECT-HSS8X4X_250";
        internal const string C10 = "AISC-C-C10X15_3"; // d 10, bf 2.6, tw 0.24, tf 0.436
        internal const string L6 = "AISC-L-L6X4X1_2";

        internal static StructuralSectionCatalog Catalog => SteelBeamTestKit.Catalog;

        /// <summary>The template «V-1» of the sketch: a W21X44 with an end plate of 8 × 31 and a gusset closed with a plate under it.</summary>
        internal static SteelBeamContent Haunched => new SteelBeamContent
        {
            SectionId = SteelBeamTestKit.W21,
            Left = new SteelBeamEnd(SteelBeamEndKind.EndPlate, new SteelBeamPlate
            {
                Width = 8, Height = 31, Thickness = 0.5, HeightMode = SteelBeamPlateHeight.BelowTop, Holes = new SteelBeamHoles(0.8125, 5, 2, 3.5, 5.5, 3, 1.5),
            }),
            Gussets = new[] { new SteelBeamGusset { Count = 1, Spacing = 4, Thickness = 0.375, Along = 12, Tall = 6, Plate = new SteelBeamGussetPlate(0.5) } },
        };

        internal static SteelColumnArrival Arrival(SteelColumnFace face, double at, SteelBeamContent beam, SteelColumnArrivalKind? kind = null)
        {
            var arrival = SteelColumnEditing.WithBeam(new SteelColumnArrival { Face = face, At = at }, beam, null, Catalog);
            return kind is { } asked ? SteelColumnEditing.WithKind(arrival, asked, Catalog) : arrival;
        }

        /// <summary>The bare column of the page: W12X65 of 20 ft on its base plate.</summary>
        internal static SteelColumn Bare(string section = W12)
        {
            var content = new SteelColumnContent { SectionId = section };
            return new SteelColumn { Name = "C-1", Height = 240, Content = content with { Base = SteelColumnEditing.BaseFor(SteelColumnSection.Of(content, Catalog)) } };
        }

        /// <summary>The column of the approved sketch, with its three beams.</summary>
        internal static SteelColumn Sketch() => Bare().With(content => content with
        {
            Gussets = new[] { new SteelColumnGusset { Place = SteelColumnPlace.FirstAndSecond, Count = 1, Spacing = 4, Thickness = 0.5, Along = 4.5, Tall = 9, Clip = 0.75 } },
            Cap = new SteelColumnCap { Width = 14, Depth = 14, Thickness = 0.75, Holes = new SteelColumnCapHoles(0.8125, 2, 2, 4, 3.5), BeamSectionId = "AISC-W-W16X31" },
            Arrivals = new[]
            {
                Arrival(SteelColumnFace.Right, 228, Haunched), Arrival(SteelColumnFace.Left, 120, SteelColumnEditing.BeamOf("AISC-W-W12X26")),
                Arrival(SteelColumnFace.Front, 120, SteelColumnEditing.BeamOf("AISC-W-W16X31"), SteelColumnArrivalKind.ShearTab),
            },
            Stiffeners = new[] { new SteelColumnStiffener { Arrival = 0, At = 200, Thickness = 0.5, Clip = 0.75 } },
            HoleGroups = new[] { new SteelColumnHoleGroup { Place = SteelColumnPlace.Open, Diameter = 0.8125, Across = 2, Rows = 2, Gage = 3.5, Pitch = 3, At = 60, Count = 3, Every = 36 } },
        });

        /// <summary>One with what a joint of a frame may need (D-85): plates on the flanges of a beam, a bracket with the angle over its beam, and gussets under the cap.</summary>
        internal static SteelColumn Receiving() => Bare().With(content =>
        {
            var cap = SteelColumnEditing.CapFor(SteelColumnSection.Of(content, Catalog)) with { Width = 20 };
            return content with
            {
                Cap = cap, Gussets = new[] { SteelColumnEditing.GussetFor(SteelColumnSection.Of(content, Catalog), cap) },
                Arrivals = new[]
                {
                    Arrival(SteelColumnFace.Right, 200, SteelColumnEditing.BeamOf("AISC-W-W12X26"), SteelColumnArrivalKind.FlangePlates),
                    Arrival(SteelColumnFace.Front, 200, SteelColumnEditing.BeamOf("AISC-W-W12X26"), SteelColumnArrivalKind.Bracket) is var bracket ? bracket with { Bracket = bracket.Bracket with { HasTopAngle = true } } : null,
                },
                Stiffeners = new[] { new SteelColumnStiffener { Arrival = 0, Thickness = 0.5, Clip = 0.75 } },
            };
        });

        internal static SteelColumn With(this SteelColumn column, Func<SteelColumnContent, SteelColumnContent> change) => column with { Content = change(column.Content) };

        internal static SteelColumnParts Parts(this SteelColumn column) => SteelColumnParts.Of(column, Catalog);

        internal static IReadOnlyList<string> Errors(this SteelColumn column) => SteelColumnRules.ErrorsOf(column, Catalog);

        internal static IReadOnlyList<string> Notices(this SteelColumn column) => SteelColumnRules.NoticesOf(column, Catalog);

        /// <summary>Every section of every family, and every way of standing it, among a few of each.</summary>
        internal static IEnumerable<SteelColumn> EveryStanding() => new[] { W12, "AISC-W-W6X20", "AISC-S-S10X25_4", Hss, LongHss, C10, L6, "AISC-L-L4X4X3_8" }.SelectMany(id =>
        {
            Catalog.TryGetById(id, out var section);
            return SteelColumnSection.PositionsOf(section, Catalog).Select(position => Bare(id).With(content => SteelColumnEditing.WithPosition(content, position.Rotation, position.Mirrored, Catalog)));
        });
    }
}
