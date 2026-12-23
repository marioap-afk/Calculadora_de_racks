using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Runtime.CompilerServices;
using RackCad.Application.Drawing;
using RackCad.Application.Systems.Mezzanine;
using RackCad.Domain.Systems.Mezzanine;
using Xunit;

namespace RackCad.Tests
{
    /// <summary>
    /// I-91: the dimensions of the views of a mezzanine. The reference in <c>Golden/mezzanine-cotas-antes-de-I-91.txt</c> was written by the code of main
    /// 136e9edda, before I-91: every dimension of every view of three mezzanines, with its two points and its offset, and the box of the view.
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

        // Run once, on the code of before, with RACKCAD_I91_WRITE_REFERENCE=1: it writes the reference instead of comparing with it.
        [Fact]
        public void TheDimensionsOfBeforeAreTheReference()
        {
            var now = Now();
            if (Environment.GetEnvironmentVariable("RACKCAD_I91_WRITE_REFERENCE") == "1")
            {
                Directory.CreateDirectory(Path.GetDirectoryName(ReferencePath()));
                File.WriteAllLines(ReferencePath(), now);
            }

            var reference = File.ReadAllLines(ReferencePath());
            Assert.Equal(reference.Length, now.Count);
            for (var i = 0; i < reference.Length; i++) Assert.Equal(reference[i], now[i]);
            Assert.True(now.Count(line => line.StartsWith("COTA|", StringComparison.Ordinal)) > 100);
        }
    }
}
