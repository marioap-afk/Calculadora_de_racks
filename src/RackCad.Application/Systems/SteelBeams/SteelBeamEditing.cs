using System;
using System.Collections.Generic;
using System.Linq;
using RackCad.Application.StructuralSections;
using RackCad.Domain.Systems.SteelBeams;

namespace RackCad.Application.Systems.SteelBeams
{
    /// <summary>One way of placing a section, with its name.</summary>
    public sealed record SteelBeamPosition(int Rotation, bool Mirrored, string Label);

    /// <summary>
    /// I-88: the changes of a beam that are more than one value: the beam the page starts with, the plate, the stiffener and the gusset it offers for a section, another section,
    /// and the positions of each family. The measures it offers are a start to be changed, not a calculation of the connection.
    /// </summary>
    public static class SteelBeamEditing
    {
        public const string StartSection = "AISC-W-W21X44";

        public const double StartLength = 240;

        private const double Hole = 0.8125; // for a bolt of 3/4"

        /// <summary>The beam the page starts with.</summary>
        public static SteelBeam Start(StructuralSectionCatalog catalog)
        {
            var id = catalog == null || catalog.TryGetById(StartSection, out _) ? StartSection : catalog.Enabled.FirstOrDefault()?.SectionId.Value ?? StartSection;
            var content = new SteelBeamContent { SectionId = id };
            var end = new SteelBeamEnd(SteelBeamEndKind.EndPlate, EndPlateFor(SteelBeamSection.Of(content, catalog)));
            return new SteelBeam { Length = StartLength, Content = content with { Left = end, Right = end, CopeRadius = 0.5 } };
        }

        /// <summary>An end plate that fits that section: between its flanges, with its holes at both sides of the web, or past a tube, an angle or a channel.</summary>
        public static SteelBeamPlate EndPlateFor(SteelBeamSection section)
        {
            var isOpen = section != null && section.TakesStiffeners && section.Definition.Family != StructuralSectionFamily.Channel && section.Height == section.Depth;
            var gage = isOpen || section == null ? 5.5 : Up(section.Width + 2, 0.5);
            var height = Math.Max(4, Math.Floor(((section?.Height ?? 21) - 2) * 2) / 2);
            var rows = Math.Max(1, Math.Min(6, (int)Math.Floor((height - 3) / 3) + 1));
            return new SteelBeamPlate { Width = gage + 2.5, Height = height, Thickness = 0.375, Holes = new SteelBeamHoles(Hole, rows, 2, 3, gage) };
        }

        /// <summary>A bearing plate for that section: past it at both sides, with its bolts out of it.</summary>
        public static SteelBeamPlate BearingPlateFor(SteelBeamSection section)
        {
            var gage = Up((section?.Width ?? 6.5) + 2, 0.5);
            return new SteelBeamPlate { Width = gage + 3, Height = 8, Thickness = 0.5, Holes = new SteelBeamHoles(Hole, 2, 2, 4, gage) };
        }

        public static SteelBeamPlate PlateFor(SteelBeamEndKind kind, SteelBeamSection section) => kind switch
        {
            SteelBeamEndKind.EndPlate => EndPlateFor(section),
            SteelBeamEndKind.BearingPlate => BearingPlateFor(section),
            _ => null,
        };

        /// <summary>The stiffeners the page adds: one at each side of the web, in the middle of the beam, from flange to flange.</summary>
        public static SteelBeamStiffener NewStiffener { get; } = new SteelBeamStiffener { From = SteelBeamFrom.Center, Count = 1, Spacing = 24, Thickness = 0.25, Clip = 0.75 };

        /// <summary>The gussets the page adds: one under the beam at its left end.</summary>
        public static SteelBeamGusset NewGusset { get; } = new SteelBeamGusset { Count = 1, Spacing = 4, Thickness = 0.375, Along = 6, Tall = 6 };

        public const string StartAngle = "AISC-L-L4X4X3_8";

        /// <summary>The connection angles the page offers for that section: two, with as many rows as its depth takes.</summary>
        public static SteelBeamWebAngles AnglesFor(SteelBeamSection section)
        {
            var rows = Math.Max(2, Math.Min(7, 1 + (int)Math.Floor((((section?.Clear) ?? 19.8) - 6) / 3)));
            return new SteelBeamWebAngles
            {
                SectionId = StartAngle, LongLegOnWeb = true, AtBothSides = true, Height = 2.5 + 3 * (rows - 1), Setback = 0.5, IsBolted = true, HoleDiameter = Hole, Rows = rows, Pitch = 3, FirstRow = 1.25,
                WebGage = 2.25, OtherGage = 2.25,
            };
        }

        /// <summary>The plate that closes a gusset when it is asked for: as wide as the beam.</summary>
        public static SteelBeamGussetPlate NewGussetPlate { get; } = new SteelBeamGussetPlate(0.5);

        /// <summary>The holes the page adds: two in the web, near the left end.</summary>
        public static SteelBeamHoleGroup NewHoleGroup { get; } = new SteelBeamHoleGroup { Diameter = Hole, Rows = 2, Columns = 1, RowSpacing = 3, ColumnSpacing = 3, At = 24, Every = 24 };

        /// <summary>The room a cope leaves to the flange of the other beam (D-22).</summary>
        public const double CopeRoom = 0.5;

        /// <summary>The cope the page starts with when none is calculated.</summary>
        public static SteelBeamCope NewCope(SteelBeamSection section) => new SteelBeamCope(4, Up((section?.FlangeThickness ?? 0.5) + CopeRoom, 0.125));

        /// <summary>
        /// The end coped for the beam that receives it in its web, both with their tops level: it clears the flanges of that one, and its plate or its angles go in what is left of
        /// the web, shorter if they have to. The same end when either section does not take it.
        /// </summary>
        public static SteelBeamEnd CopedFor(SteelBeamEnd end, SteelBeamSection section, SteelBeamSection receiver)
        {
            if (section?.TakesCopes != true || receiver?.TakesStiffeners != true) return end;
            var length = Up((receiver.FlangeWidth - receiver.WebThickness) / 2 + CopeRoom, 0.125);
            var top = Up(receiver.FlangeThickness + CopeRoom, 0.125);
            var low = section.Height - (receiver.Depth - receiver.FlangeThickness - CopeRoom); // what goes down to the bottom flange of the other one
            var bottom = low > 0 ? Up(low, 0.125) : 0;
            var room = section.Height - top - Math.Max(bottom, section.FlangeThickness + (bottom > 0 ? 0 : SteelBeamRules.FilletRoom));
            if (room < 1) return end; // the other one is too small for this
            var coped = end with { TopCope = new SteelBeamCope(length, top), BottomCope = bottom > 0 ? new SteelBeamCope(length, bottom) : null };
            bool Fits(double from, double height) => from >= top - 1e-9 && from + height <= top + room + 1e-9;

            if (end.Kind == SteelBeamEndKind.EndPlate && end.Plate is { } plate)
            {
                var from = plate.HeightMode == SteelBeamPlateHeight.Centered ? (section.Height - plate.Height) / 2 : plate.HeightMode == SteelBeamPlateHeight.BelowTop ? plate.HeightOffset : -plate.HeightOffset;
                if (Fits(from, plate.Height)) return coped;
                var height = Math.Min(plate.Height, Math.Floor(room * 2) / 2);
                var holes = plate.Holes;
                if (holes != null)
                {
                    var rows = Math.Max(1, Math.Min(holes.Rows, holes.Pitch > 0 ? (int)Math.Floor((height - 3) / holes.Pitch) + 1 : holes.Rows));
                    holes = holes with { Rows = rows, FirstRow = null, LowerRow = null };
                }

                return coped with { Plate = plate with { Height = height, HeightMode = SteelBeamPlateHeight.BelowTop, HeightOffset = Down(top + (room - height) / 2, 0.125, top), Holes = holes } };
            }

            if (end.Kind == SteelBeamEndKind.WebAngles && end.Angles is { } angles)
            {
                if (Fits(angles.Top ?? (section.Height - angles.Height) / 2, angles.Height)) return coped;
                var (rows, height) = (angles.Rows, angles.Height);
                while (height > room && rows > 1) (rows, height) = (rows - 1, height - angles.Pitch);
                if (!(height > 0)) return coped;
                var centred = (section.Height - height) / 2;
                return coped with { Angles = angles with { Rows = rows, Height = height, Top = Fits(centred, height) ? null : Down(top + Math.Max(0, room - height) / 2, 0.125, top) } };
            }

            return coped;
        }

        private static double Down(double value, double step, double least) => Math.Max(least, Math.Floor(value / step + 1e-9) * step);

        /// <summary>
        /// The same with another section. A plate that was the one offered for the section before is the one offered for this one; any other stays as it is. An angle keeps its
        /// mirror, which means nothing in the others.
        /// </summary>
        public static SteelBeamContent WithSection(SteelBeamContent content, string sectionId, StructuralSectionCatalog catalog)
        {
            var before = SteelBeamSection.Of(content, catalog);
            var changed = content with { SectionId = sectionId };
            var after = SteelBeamSection.Of(changed, catalog);
            if (after == null) return changed;
            if (!PositionsOf(after.Definition).Any(one => one.Rotation == changed.Rotation && one.Mirrored == changed.Mirrored))
            {
                changed = changed with { Rotation = 0, Mirrored = false };
                after = SteelBeamSection.Of(changed, catalog);
            }

            SteelBeamEnd Fitted(SteelBeamEnd end) => before != null && end.Plate != null && end.Plate.Equals(PlateFor(end.Kind, before)) ? end with { Plate = PlateFor(end.Kind, after) }
                : before != null && end.Angles != null && end.Angles.Equals(AnglesFor(before)) ? end with { Angles = AnglesFor(after) } : end;
            return changed with { Left = Fitted(content.Left), Right = Fitted(content.Right) };
        }

        /// <summary>The ways of placing that section that are different, as they are named in its family.</summary>
        public static IReadOnlyList<SteelBeamPosition> PositionsOf(StructuralSectionDefinition section)
        {
            switch (section?.Family)
            {
                case StructuralSectionFamily.Channel:
                    return new[]
                    {
                        new SteelBeamPosition(0, false, "Alma vertical, abierto al frente"), new SteelBeamPosition(180, false, "Alma vertical, abierto atrás"),
                        new SteelBeamPosition(90, false, "Acostado, abierto hacia arriba"), new SteelBeamPosition(270, false, "Acostado, abierto hacia abajo"),
                    };
                case StructuralSectionFamily.Angle:
                    var isEqual = section.Dimensions is AngleSectionDimensions { IsEqualLeg: true };
                    SteelBeamPosition Corner(int rotation, bool mirrored, string corner, string leg) => new SteelBeamPosition(rotation, mirrored, "Esquina " + corner + (isEqual ? string.Empty : ", ala larga " + leg));
                    var upright = new[] { Corner(0, false, "abajo y atrás", "vertical"), Corner(0, true, "abajo y al frente", "vertical"), Corner(180, true, "arriba y atrás", "vertical"), Corner(180, false, "arriba y al frente", "vertical") };
                    return isEqual ? upright : upright.Concat(new[]
                    {
                        Corner(270, true, "abajo y atrás", "acostada"), Corner(90, false, "abajo y al frente", "acostada"), Corner(270, false, "arriba y atrás", "acostada"), Corner(90, true, "arriba y al frente", "acostada"),
                    }).ToArray();
                default:
                    var isTube = section?.Family == StructuralSectionFamily.HssRectangular;
                    if (section?.Dimensions is HssRectangularSectionDimensions { IsSquare: true }) return new[] { new SteelBeamPosition(0, false, "Una sola: es cuadrado") };
                    return new[] { new SteelBeamPosition(0, false, isTube ? "Lado largo vertical" : "Alma vertical"), new SteelBeamPosition(90, false, isTube ? "Lado largo acostado" : "Alma acostada") };
            }
        }

        private static double Up(double value, double step) => Math.Ceiling(value / step - 1e-9) * step;
    }
}
