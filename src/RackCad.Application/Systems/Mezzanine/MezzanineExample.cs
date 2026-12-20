using System;
using System.Collections.Generic;
using System.Linq;
using RackCad.Application.Catalogs;
using RackCad.Domain.Systems.Mezzanine;

namespace RackCad.Application.Systems.Mezzanine
{
    /// <summary>
    /// I-78 (Lote 5): the generic mezzanine the page starts with: three floors, a line of posts and five racks, with passages and a column, so every part
    /// of the page has something to show. It is an example: nothing of a real project.
    /// </summary>
    public static class MezzanineExample
    {
        private const int Cells = 12;

        public static MezzanineRack Create(RackCatalog catalog)
        {
            var post = catalog?.Defaults?.Post;
            var plate = catalog?.Defaults?.BasePlate;
            var first = new[] { "m1", "m1", "m1", "m1", "pa", "m1", "m1", "m1", "m1", "pa", "m1", "m1" };
            var second = first.Select(type => type == "m1" ? "m2" : type).ToArray();
            string[] With(string[] cells, params (int Cell, string Type)[] changes)
            {
                var copy = cells.ToArray();
                foreach (var (cell, type) in changes) copy[cell] = type;
                return copy;
            }

            MezzanineLine Line(int id, string name, MezzanineLineKind kind, IReadOnlyList<string> cells) =>
                new MezzanineLine(id, name, kind, cells, kind == MezzanineLineKind.Posts ? "p1" : "c1", 32.68, true, true, Array.Empty<int>(), kind == MezzanineLineKind.Posts ? "p1" : "c2");

            MezzanineAisle Aisle(bool edge, params int[] without) => new MezzanineAisle(edge ? 0 : 38.4, MezzanineAisleUse.Aisle, MezzanineAisleSupport.Joists, MezzanineEditing.DefaultJoists,
                Enumerable.Range(0, Cells).Select(cell => (IReadOnlyList<bool>)Enumerable.Repeat(!edge && !without.Contains(cell), 3).ToArray()).ToArray())
            {
                Left = Enumerable.Repeat(MezzanineEnd.Railing, 3).ToArray(), Right = Enumerable.Repeat(MezzanineEnd.Railing, 3).ToArray(),
            };

            return new MezzanineRack
            {
                BeamLength = 92.5,
                CellLengths = new double?[Cells],
                Depth = 32.68,
                PostPeralte = 3,
                Floors = new[]
                {
                    new MezzanineFloor(110.61, 4.5, MezzanineDeck.Chipboard),
                    new MezzanineFloor(222.61, 4.5, MezzanineDeck.Chipboard),
                    new MezzanineFloor(334.61, 4.5, MezzanineDeck.Chipboard),
                },
                Types = new[]
                {
                    new MezzanineFrontType("m1", "Módulo 1", "1", 0, null, Sections(7, 12), Inside()),
                    new MezzanineFrontType("m2", "Módulo 2", "2", 1, null, Sections(4, 24), Inside()),
                    new MezzanineFrontType("pa", "Paso", "P", 2, null, Sections(0, 0), Inside()),
                    new MezzanineFrontType("co", "Columna", "C", 3, null, Sections(0, 0), Inside()),
                },
                Frames = new[]
                {
                    new MezzanineFrame("c1", "Cabecera 340", post, true, 340, 0, false, 44, plate),
                    new MezzanineFrame("c2", "Cabecera reforzada", post, true, 340, 216, false, 44, plate),
                },
                Posts = new[] { new MezzanineFrame("p1", "Poste 340 reforzado", post, true, 340, 0, true, 0, plate) },
                Lines = new[]
                {
                    Line(1, "P1", MezzanineLineKind.Posts, Enumerable.Repeat(MezzanineRack.PostCell, Cells).ToArray()),
                    Line(2, "A", MezzanineLineKind.Rack, first),
                    Line(3, "B", MezzanineLineKind.Rack, first),
                    Line(4, "C", MezzanineLineKind.Rack, second),
                    Line(5, "D", MezzanineLineKind.Rack, With(second, (0, null))),
                    Line(6, "E", MezzanineLineKind.Rack, With(second, (0, null), (1, null), (5, "co"))),
                },
                Aisles = new[] { Aisle(true), Aisle(false), Aisle(false), Aisle(false), Aisle(false, 0), Aisle(false, 0, 1), Aisle(true) },
                Railing = new MezzanineRailing(60, true, true) { Kind = MezzanineRailingKind.Rails, Levels = MezzanineRails.LevelsFor(3) },
                Accesses = new[]
                {
                    new MezzanineAccess("e1", MezzanineAccessKind.Stair, "Escalera 1", MezzanineSide.Left, 2, 0, 1, 40) { InAisle = true },
                    new MezzanineAccess("e2", MezzanineAccessKind.PalletGate, "Puerta de tarima 1", MezzanineSide.Top, 5, 0, 2, 60),
                },
                Grating = new MezzanineGrating(42, 2),
                InsideJoists = MezzanineEditing.DefaultJoists,
                SeparatorsPerFrame = 3,
            };
        }

        private static IReadOnlyList<IReadOnlyList<MezzanineLevel>> Sections(int levels, double step)
        {
            IReadOnlyList<MezzanineLevel> Section(double start) =>
                Enumerable.Range(0, levels).Select(i => new MezzanineLevel(i == 0 ? start : step, MezzanineBeam.Step, 3, MezzanineSurface.Grating)).ToArray();
            return new[] { Section(MezzanineRules.FirstSeparation), Section(MezzanineRules.SeparationOverFloor), Section(MezzanineRules.SeparationOverFloor), Array.Empty<MezzanineLevel>() };
        }

        private static IReadOnlyList<MezzanineInside> Inside() => new[] { MezzanineInside.Automatic, MezzanineInside.Automatic, MezzanineInside.Automatic };
    }
}
