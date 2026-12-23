using RackCad.Application.StructuralSections;
using RackCad.Application.Systems.SteelBeams;
using RackCad.Domain.Systems.SteelBeams;

namespace RackCad.Tests
{
    /// <summary>I-88: the beams of the tests, with the AISC catalog of the repository.</summary>
    internal static class SteelBeamTestKit
    {
        internal const string W21 = "AISC-W-W21X44"; // d 20.7, bf 6.5, tw 0.35, tf 0.45

        internal static StructuralSectionCatalog Catalog { get; } = StructuralSectionCatalogSource.Load();

        internal static SteelBeamHoles Grid(int rows = 3, double gage = 5.5) => new SteelBeamHoles(0.8125, rows, 2, 3, gage);

        internal static SteelBeamPlate EndPlate(double height = 18) => new SteelBeamPlate { Width = 8, Height = height, Thickness = 0.375, Holes = Grid() };

        internal static SteelBeamPlate BearingPlate() => new SteelBeamPlate { Width = 11.5, Height = 8, Thickness = 0.5, Holes = new SteelBeamHoles(0.8125, 2, 2, 4, 8.5) };

        /// <summary>The beam of the sketch: 292 in, an end plate at the left and a bearing plate at the right.</summary>
        internal static SteelBeam Beam(string section = W21) => new SteelBeam
        {
            Name = "V-1",
            Length = 292,
            Content = new SteelBeamContent
            {
                SectionId = section,
                Left = new SteelBeamEnd(SteelBeamEndKind.EndPlate, EndPlate()),
                Right = new SteelBeamEnd(SteelBeamEndKind.BearingPlate, BearingPlate()),
            },
        };

        internal static SteelBeam With(this SteelBeam beam, System.Func<SteelBeamContent, SteelBeamContent> change) => beam with { Content = change(beam.Content) };

        internal static SteelBeamParts Parts(this SteelBeam beam) => SteelBeamParts.Of(beam, Catalog);
    }
}
