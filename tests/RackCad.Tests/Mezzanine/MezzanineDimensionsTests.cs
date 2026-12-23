using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Runtime.CompilerServices;
using System.Text.Json;
using System.Text.Json.Nodes;
using RackCad.Application.Drawing;
using RackCad.Application.Systems.Mezzanine;
using RackCad.Application.Systems.Shared;
using RackCad.Domain.Systems.Mezzanine;
using RackCad.Domain.Systems.Shared;
using Xunit;

namespace RackCad.Tests
{
    /// <summary>
    /// I-91: the dimensions of the views of a mezzanine. The reference in <c>Golden/mezzanine-cotas-antes-de-I-91.txt</c> was written by the code of main
    /// 136e9edda, before I-91: every dimension of every view of three mezzanines, with its two points and its offset, and the box of the view. «Estándar»
    /// draws it again, the other levels hold the one below, a family turned off draws none, and nothing but the dimensions changes.
    /// </summary>
    public class MezzanineDimensionsTests
    {
        private const string ReferenceName = "mezzanine-cotas-antes-de-I-91";

        /// <summary>The three mezzanines of the reference: the example of the page, the same with one floor, and one with two fondos, a short cell and a stair.</summary>
        internal static IReadOnlyList<(string Name, MezzanineRack Rack)> ReferenceRacks()
        {
            var example = MezzanineTestKit.Example();
            var oneFloor = MezzanineEditing.RemoveFloor(MezzanineEditing.RemoveFloor(example, 2), 1);
            var mixed = MezzanineEditing.AddAccess(MezzanineEditing.WithCellLength(MezzanineEditing.WithFondos(example, new[] { 1 }, 2), new[] { 2 }, 60), MezzanineAccessKind.Stair);
            return new[] { ("ejemplo", example), ("un-piso", oneFloor), ("fondos-celda-escalera", mixed) };
        }

        /// <summary>Every dimension of every view the mezzanine has, one line each, after a line with the view and its box.</summary>
        internal static IReadOnlyList<string> DimensionsOf(string name, MezzanineRack rack)
        {
            Assert.Empty(MezzanineRules.ErrorsOf(rack, MezzanineTestKit.Catalog));
            var assembly = new MezzanineAssembly(rack, MezzanineTestKit.Catalog);
            var lines = new List<string>();
            foreach (var key in KeysOf(rack))
            {
                var view = MezzanineViews.Build(assembly, key);
                lines.Add(string.Join("|", "VISTA", name, key.Kind, N(key.Number), N(view.MinX), N(view.MinY), N(view.MaxX), N(view.MaxY)));
                foreach (var piece in view.Plan.Flatten().Instances.Where(piece => piece.Role == HeaderBlockRole.Dimension))
                    lines.Add(string.Join("|", "COTA", name, key.Kind, N(key.Number), piece.View, N(piece.Insertion.X), N(piece.Insertion.Y), N(piece.ConnectionAnchor.X), N(piece.ConnectionAnchor.Y),
                        N(piece.DimensionOffset)));
            }

            return lines;
        }

        /// <summary>The views a mezzanine has, in a fixed order: the plans, the cuts, and the views of each line.</summary>
        internal static IEnumerable<MezzanineViewKey> KeysOf(MezzanineRack rack)
        {
            for (var floor = 0; floor <= rack.FloorCount; floor++) yield return new MezzanineViewKey(MezzanineViewKind.Plan, floor);
            for (var cell = 1; cell <= rack.CellCount; cell++)
                if (MezzanineViews.Has(rack, new MezzanineViewKey(MezzanineViewKind.Section, cell))) yield return new MezzanineViewKey(MezzanineViewKind.Section, cell);
            foreach (var line in rack.Lines)
                foreach (var kind in new[] { MezzanineViewKind.FrontUp, MezzanineViewKind.FrontDown, MezzanineViewKind.Lateral, MezzanineViewKind.LinePlan })
                    if (MezzanineViews.Has(rack, new MezzanineViewKey(kind, line.Id))) yield return new MezzanineViewKey(kind, line.Id);
        }

        private static string N(double value) => Math.Round(value, 4).ToString("0.####", CultureInfo.InvariantCulture);

        private static string N(int value) => value.ToString(CultureInfo.InvariantCulture);

        private static string ReferencePath([CallerFilePath] string thisFile = "") => Path.Combine(Path.GetDirectoryName(thisFile) ?? ".", "Golden", ReferenceName + ".txt");

        private static IReadOnlyList<string> Now() => ReferenceRacks().SelectMany(one => DimensionsOf(one.Name, one.Rack)).ToList();

        // Run once, on the code of before, with RACKCAD_I91_WRITE_REFERENCE=1: it writes the reference and fails; then it compares with it.
        [Fact]
        public void TheDimensionsOfBeforeAreTheReference()
        {
            var now = Now();
            if (Environment.GetEnvironmentVariable("RACKCAD_I91_WRITE_REFERENCE") == "1")
            {
                // Writing it is never a pass: the reference is the code of before, and it is compared in another run.
                Directory.CreateDirectory(Path.GetDirectoryName(ReferencePath()));
                File.WriteAllLines(ReferencePath(), now);
                Assert.Fail("Se escribió la referencia: corre la prueba otra vez sin RACKCAD_I91_WRITE_REFERENCE.");
            }

            var reference = File.ReadAllLines(ReferencePath());
            Assert.Equal(reference.Length, now.Count);
            for (var i = 0; i < reference.Length; i++) Assert.Equal(reference[i], now[i]);
            Assert.True(now.Count(line => line.StartsWith("COTA|", StringComparison.Ordinal)) > 100);
        }

        private static readonly DimensionViewVisibility All = DimensionViewVisibility.Frontal | DimensionViewVisibility.Lateral | DimensionViewVisibility.Planta;

        private static MezzanineRack At(MezzanineRack rack, DimensionDetail detail, DimensionViewVisibility? views = null) => rack with { Dimensions = detail, DimensionViews = views };

        // The dimensions of each view, as a measured segment: its two points, without where the line goes.
        private static Dictionary<MezzanineViewKey, List<string>> Segments(MezzanineRack rack)
        {
            var assembly = new MezzanineAssembly(rack, MezzanineTestKit.Catalog);
            return KeysOf(rack).ToDictionary(key => key, key => MezzanineViews.Build(assembly, key).Plan.Flatten().Instances.Where(piece => piece.Role == HeaderBlockRole.Dimension)
                .Select(piece => string.Join("|", N(piece.Insertion.X), N(piece.Insertion.Y), N(piece.ConnectionAnchor.X), N(piece.ConnectionAnchor.Y))).OrderBy(one => one, StringComparer.Ordinal).ToList());
        }

        // Everything a view draws but its dimensions, and its box.
        private static List<string> NotDimensions(MezzanineRack rack)
        {
            var assembly = new MezzanineAssembly(rack, MezzanineTestKit.Catalog);
            return KeysOf(rack).SelectMany(key =>
            {
                var view = MezzanineViews.Build(assembly, key);
                return view.Plan.Flatten().Instances.Where(piece => piece.Role != HeaderBlockRole.Dimension && !(piece.Role == HeaderBlockRole.Annotation && piece.Text.StartsWith("Piso ", StringComparison.Ordinal)))
                    .Select(piece => string.Join("|", key, piece.Role, piece.BlockName, piece.Text, N(piece.Insertion.X), N(piece.Insertion.Y), N(piece.ConnectionAnchor.X), N(piece.ConnectionAnchor.Y), N(piece.RotationRadians)));
            }).ToList();
        }

        // The BOM, each component with the pieces of one: the weight of the Excel comes from them.
        private static string BomOf(MezzanineRack rack) =>
            string.Join("\n", MezzanineBom.Build(rack, MezzanineTestKit.Catalog).Components.Select(one => string.Join("|", one.Category, one.ProfileId, one.Description, N(one.Length), one.Quantity, one.Calculated,
                string.Join(";", one.Pieces.Select(piece => string.Join(",", piece.Category, piece.ProfileId, piece.Description, N(piece.Length), piece.Quantity, piece.Calculated))))));

        [Fact]
        public void AMezzanineIsInStandardWithEveryFamilyUntilItIsChanged()
        {
            var rack = MezzanineTestKit.Example();
            Assert.Equal(DimensionDetail.Standard, rack.Dimensions);
            Assert.Null(rack.DimensionViews);
            foreach (var (name, one) in ReferenceRacks())
                Assert.Equal(DimensionsOf(name, one), DimensionsOf(name, At(one, DimensionDetail.Standard, All)));
        }

        [Fact]
        public void NoneDrawsNoDimensionAndTheRestOfTheViewsStays()
        {
            foreach (var (_, rack) in ReferenceRacks())
            {
                var none = At(rack, DimensionDetail.None);
                Assert.All(Segments(none), view => Assert.Empty(view.Value));
                Assert.Equal(NotDimensions(rack), NotDimensions(none));
                Assert.Equal(DimensionsOf("x", rack).Where(line => line.StartsWith("VISTA|", StringComparison.Ordinal)), DimensionsOf("x", none).Where(line => line.StartsWith("VISTA|", StringComparison.Ordinal)));
            }
        }

        [Fact]
        public void EachLevelHoldsTheOneBelow()
        {
            foreach (var (_, rack) in ReferenceRacks())
            {
                var minimal = Segments(At(rack, DimensionDetail.Minimal));
                var standard = Segments(rack);
                var detailed = Segments(At(rack, DimensionDetail.Detailed));
                foreach (var key in standard.Keys)
                {
                    Assert.Empty(minimal[key].Except(standard[key]));
                    Assert.Empty(standard[key].Except(detailed[key]));
                    Assert.True(minimal[key].Count < standard[key].Count, key.ToString());
                    Assert.Equal(minimal[key].Count, minimal[key].Distinct().Count());
                    Assert.Equal(detailed[key].Count, detailed[key].Distinct().Count());
                }
            }
        }

        // A dimension of a view: its two points, how long it is, whether it is upright, and where its line goes.
        private sealed record Measured(string Points, double Length, bool Upright, double Offset);

        private static Dictionary<MezzanineViewKey, List<Measured>> MeasuresOf(MezzanineRack rack)
        {
            var assembly = new MezzanineAssembly(rack, MezzanineTestKit.Catalog);
            return KeysOf(rack).ToDictionary(key => key, key => MezzanineViews.Build(assembly, key).Plan.Flatten().Instances.Where(piece => piece.Role == HeaderBlockRole.Dimension)
                .Select(piece => new Measured(string.Join("|", N(piece.Insertion.X), N(piece.Insertion.Y), N(piece.ConnectionAnchor.X), N(piece.ConnectionAnchor.Y)),
                    Math.Round(Math.Abs(piece.ConnectionAnchor.X - piece.Insertion.X) + Math.Abs(piece.ConnectionAnchor.Y - piece.Insertion.Y), 4),
                    Math.Abs(piece.ConnectionAnchor.X - piece.Insertion.X) < 1e-9, Math.Round(piece.DimensionOffset, 4))).ToList());
        }

        // «Mínimo» is, in each direction of a view, the longest measure of «Estándar» (its whole length, width, depth or height), on the line of «Estándar»
        // nearest to the drawing on that side: where its chain went, or where it was when it had none.
        [Fact]
        public void MinimalDrawsOnlyTheWholeMeasuresNextToTheDrawing()
        {
            foreach (var (_, rack) in ReferenceRacks())
            {
                var assembly = new MezzanineAssembly(rack, MezzanineTestKit.Catalog);
                var standard = MeasuresOf(rack);
                var minimal = MeasuresOf(At(rack, DimensionDetail.Minimal));
                foreach (var key in standard.Keys)
                {
                    var expected = standard[key].GroupBy(one => one.Upright).Select(direction =>
                    {
                        var whole = direction.OrderByDescending(one => one.Length).First();
                        var near = direction.Where(one => Math.Sign(one.Offset) == Math.Sign(whole.Offset)).OrderBy(one => Math.Abs(one.Offset)).First().Offset;
                        return whole with { Offset = near };
                    }).OrderBy(one => one.Upright).ToList();
                    Assert.Equal(expected, minimal[key].OrderBy(one => one.Upright).ToList());
                    if (key.Kind is MezzanineViewKind.Section or MezzanineViewKind.Lateral or MezzanineViewKind.FrontUp or MezzanineViewKind.FrontDown)
                        Assert.Equal(Math.Round(assembly.Height, 4), minimal[key].Single(one => one.Upright).Length);
                    if (key.Kind is MezzanineViewKind.Plan or MezzanineViewKind.Section) Assert.Contains(Math.Round(assembly.Width, 4), minimal[key].Select(one => one.Length));
                }
            }
        }

        [Fact]
        public void DetailedAddsTheElevationOfEachFloorFromTheSecondInTheElevations()
        {
            foreach (var (_, rack) in ReferenceRacks())
            {
                var assembly = new MezzanineAssembly(rack, MezzanineTestKit.Catalog);
                var standard = Segments(rack);
                var detailed = Segments(At(rack, DimensionDetail.Detailed));
                foreach (var key in standard.Keys)
                {
                    var added = detailed[key].Except(standard[key]).ToList();
                    if (key.Kind == MezzanineViewKind.Plan || key.Kind == MezzanineViewKind.LinePlan)
                    {
                        Assert.Empty(added);
                        continue;
                    }

                    Assert.Equal(rack.FloorCount - 1, added.Count);
                    var tops = added.Select(one => double.Parse(one.Split('|')[3], CultureInfo.InvariantCulture)).OrderBy(one => one).ToList();
                    Assert.Equal(Enumerable.Range(1, rack.FloorCount - 1).Select(floor => Math.Round(assembly.FloorY(floor), 4)), tops);
                    Assert.All(added, one => Assert.Equal("0", one.Split('|')[1]));
                }
            }
        }

        // Each elevation of «Detallado» has its own column, further out than the whole height: none is drawn over another.
        [Fact]
        public void InDetailedEachElevationHasItsOwnColumn()
        {
            foreach (var (_, rack) in ReferenceRacks())
            {
                var standard = MeasuresOf(rack);
                var detailed = MeasuresOf(At(rack, DimensionDetail.Detailed));
                foreach (var key in standard.Keys.Where(key => MezzanineViews.FamilyOf(key.Kind) != DimensionViewKind.Planta))
                {
                    var added = detailed[key].Where(one => !standard[key].Contains(one)).ToList();
                    Assert.Equal(Enumerable.Range(1, rack.FloorCount - 1).Select(floor => -(54.0 + 24 * floor)), added.OrderBy(one => one.Length).Select(one => one.Offset));
                    Assert.All(added, one => Assert.True(one.Upright));
                    var whole = standard[key].Where(one => one.Upright).Min(one => one.Offset);
                    Assert.All(added, one => Assert.True(one.Offset < whole, key + " " + one));
                    Assert.Equal(detailed[key].Count, detailed[key].Select(one => (one.Points, one.Offset)).Distinct().Count());
                }
            }
        }

        [Fact]
        public void InDetailedTheNamesOfTheFloorsAndTheBoxGoAsFarOutAsTheElevations()
        {
            var rack = MezzanineTestKit.Example();
            Assert.Equal(3, rack.FloorCount);
            var detailed = At(rack, DimensionDetail.Detailed);
            var assembly = new MezzanineAssembly(detailed, MezzanineTestKit.Catalog);
            foreach (var key in KeysOf(rack).Where(key => MezzanineViews.FamilyOf(key.Kind) != DimensionViewKind.Planta))
            {
                var before = MezzanineViews.Build(new MezzanineAssembly(rack, MezzanineTestKit.Catalog), key);
                var view = MezzanineViews.Build(assembly, key);
                var pieces = view.Plan.Flatten().Instances;
                var farthest = pieces.Where(piece => piece.Role == HeaderBlockRole.Dimension && piece.Insertion.X == piece.ConnectionAnchor.X).Min(piece => piece.Insertion.X + piece.DimensionOffset);
                var names = pieces.Where(piece => piece.Role == HeaderBlockRole.Annotation && piece.Text.StartsWith("Piso ", StringComparison.Ordinal)).Select(piece => piece.Insertion.X).Distinct().ToList();
                var name = Assert.Single(names);
                Assert.Equal(farthest - 24, name, 6);
                Assert.True(view.MinX <= name - 40, key.ToString());
                Assert.Equal(before.MaxX, view.MaxX);
                Assert.Equal(before.MinY, view.MinY);
                Assert.Equal(before.MaxY, view.MaxY);
            }
        }

        [Fact]
        public void AFamilyTurnedOffDrawsNoneAndTheOthersStay()
        {
            foreach (var (_, rack) in ReferenceRacks())
                foreach (var detail in new[] { DimensionDetail.Minimal, DimensionDetail.Standard, DimensionDetail.Detailed })
                {
                    var on = Segments(At(rack, detail));
                    foreach (var family in new[] { DimensionViewKind.Frontal, DimensionViewKind.Lateral, DimensionViewKind.Planta })
                    {
                        var off = Segments(At(rack, detail, DimensionViewPolicy.With(null, family, false)));
                        foreach (var key in on.Keys)
                            if (MezzanineViews.FamilyOf(key.Kind) == family) Assert.Empty(off[key]);
                            else Assert.Equal(on[key], off[key]);
                    }

                    Assert.All(Segments(At(rack, detail, (DimensionViewVisibility)0)), view => Assert.Empty(view.Value));
                }
        }

        [Fact]
        public void TheFamiliesAreTheRealViewsOfTheMezzanine()
        {
            Assert.Equal(DimensionViewKind.Planta, MezzanineViews.FamilyOf(MezzanineViewKind.Plan));
            Assert.Equal(DimensionViewKind.Planta, MezzanineViews.FamilyOf(MezzanineViewKind.LinePlan));
            Assert.Equal(DimensionViewKind.Lateral, MezzanineViews.FamilyOf(MezzanineViewKind.Section));
            Assert.Equal(DimensionViewKind.Lateral, MezzanineViews.FamilyOf(MezzanineViewKind.Lateral));
            Assert.Equal(DimensionViewKind.Frontal, MezzanineViews.FamilyOf(MezzanineViewKind.FrontUp));
            Assert.Equal(DimensionViewKind.Frontal, MezzanineViews.FamilyOf(MezzanineViewKind.FrontDown));
            Assert.Equal(6, Enum.GetValues<MezzanineViewKind>().Length); // a new kind of view says its family here
        }

        [Fact]
        public void FromDetailedToNoneAndBackToStandardIsTheReferenceAgain()
        {
            // As the page does it: each change saved and read back, as «Actualizar» writes it in the views.
            foreach (var (name, rack) in ReferenceRacks())
            {
                var now = rack;
                foreach (var detail in new[] { DimensionDetail.Detailed, DimensionDetail.None, DimensionDetail.Standard })
                    now = MezzanineDesign.Read(MezzanineDesign.JsonOf(now with { Dimensions = detail })).Mezzanine;
                Assert.Equal(DimensionsOf(name, rack), DimensionsOf(name, now));
            }
        }

        [Fact]
        public void APiecesBomOrWeightNeverChangesWithTheDimensions()
        {
            foreach (var (_, rack) in ReferenceRacks())
            {
                var bom = BomOf(rack);
                var pieces = NotDimensions(rack);
                foreach (var detail in new[] { DimensionDetail.None, DimensionDetail.Minimal, DimensionDetail.Detailed })
                    foreach (var views in new DimensionViewVisibility?[] { null, (DimensionViewVisibility)0, DimensionViewVisibility.Lateral, DimensionViewVisibility.Frontal | DimensionViewVisibility.Planta })
                    {
                        var changed = At(rack, detail, views);
                        Assert.Equal(bom, BomOf(changed));
                        Assert.Equal(pieces, NotDimensions(changed));
                        Assert.Equal(MezzanineRules.ErrorsOf(rack, MezzanineTestKit.Catalog), MezzanineRules.ErrorsOf(changed, MezzanineTestKit.Catalog));
                    }
            }
        }

        [Fact]
        public void AMezzanineInStandardIsSavedAsBefore()
        {
            var json = JsonNode.Parse(MezzanineDesign.JsonOf(MezzanineTestKit.Example()))!["Mezzanine"]!.AsObject();
            Assert.False(json.ContainsKey("Dimensions"));
            Assert.False(json.ContainsKey("DimensionViews"));
            Assert.Equal("5.0", (string)json["SchemaVersion"]);
        }

        [Fact]
        public void TheDimensionsAreSavedAndReadBack()
        {
            foreach (var detail in Enum.GetValues<DimensionDetail>())
                foreach (var views in new DimensionViewVisibility?[] { null, (DimensionViewVisibility)0, DimensionViewVisibility.Lateral, All })
                {
                    var read = MezzanineDesign.Read(MezzanineDesign.JsonOf(At(MezzanineTestKit.Example(), detail, views))).Mezzanine;
                    Assert.Equal((detail, views), (read.Dimensions, read.DimensionViews));
                }
        }

        [Fact]
        public void OneSavedBeforeTheDimensionsIsInStandardWithEveryFamily()
        {
            var json = JsonNode.Parse(MezzanineDesign.JsonOf(At(MezzanineTestKit.Example(), DimensionDetail.Detailed, DimensionViewVisibility.Planta)))!.AsObject();
            var mezzanine = json["Mezzanine"]!.AsObject();
            Assert.True(mezzanine.Remove("Dimensions"));
            Assert.True(mezzanine.Remove("DimensionViews"));
            var read = MezzanineDesign.Read(json.ToJsonString()).Mezzanine;
            Assert.Equal(DimensionDetail.Standard, read.Dimensions);
            Assert.Null(read.DimensionViews);
            Assert.Equal(DimensionsOf("ejemplo", MezzanineTestKit.Example()), DimensionsOf("ejemplo", read));
        }

        [Fact]
        public void ALevelThisVersionDoesNotKnowIsNotRead()
        {
            foreach (var unknown in new[] { -1, 4, 99 })
            {
                var json = JsonNode.Parse(MezzanineDesign.JsonOf(MezzanineTestKit.Example()))!.AsObject();
                json["Mezzanine"]!["Dimensions"] = unknown;
                Assert.Throws<InvalidOperationException>(() => MezzanineDesign.Read(json.ToJsonString()));
            }
        }

        [Fact]
        public void AnIndependentCopyKeepsTheDimensions()
        {
            var rack = At(MezzanineTestKit.Example(), DimensionDetail.Minimal, DimensionViewVisibility.Frontal);
            var copy = MezzanineDesign.Read(MezzanineDesign.Renamed(MezzanineDesign.JsonOf(rack), "Copia")).Mezzanine;
            Assert.Equal("Copia", copy.Name);
            Assert.Equal((DimensionDetail.Minimal, (DimensionViewVisibility?)DimensionViewVisibility.Frontal), (copy.Dimensions, copy.DimensionViews));
        }
    }
}
