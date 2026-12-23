using System;
using System.Linq;
using System.Text.Json.Nodes;
using RackCad.Application.StructuralSections;
using RackCad.Application.Systems.SteelColumns;
using RackCad.Domain.Systems.SteelColumns;
using Xunit;

namespace RackCad.Tests
{
    /// <summary>
    /// I-88 (D-85): what a column learned so any joint of a frame can be in it: plates on the flanges of the beam, the angle over a beam on a bracket, and gussets under the cap.
    /// </summary>
    public class SteelColumnReceiversTests
    {
        private static StructuralSectionCatalog Catalog => SteelColumnTestKit.Catalog;

        private static SteelColumn Bare => SteelColumnTestKit.Bare();

        private static double Round(double value) => Math.Round(value, 4);

        private static SteelColumn With(SteelColumnArrivalKind kind, double at = 200, Func<SteelColumnArrival, SteelColumnArrival> change = null) =>
            Bare.With(content => content with { Arrivals = new[] { SteelColumnTestKit.Arrival(SteelColumnFace.Right, at, SteelColumnEditing.BeamOf("AISC-W-W12X26"), kind) is var one && change != null ? change(one) : one } });

        private static (double, double, double, double, double, double) Box(SteelColumnPiece piece)
        {
            var points = piece.Base.Concat(piece.Base.Select(point => point + piece.Along)).ToArray();
            return (Round(points.Min(point => point.X)), Round(points.Max(point => point.X)), Round(points.Min(point => point.Y)), Round(points.Max(point => point.Y)), Round(points.Min(point => point.Z)), Round(points.Max(point => point.Z)));
        }

        private static string[] Pieces(SteelColumn column) => SteelColumnBom.Build(column, Catalog).Components[0].Pieces.Skip(2).Select(piece => piece.Quantity + " " + piece.Description).ToArray();

        // ------------------------------------------------------------------ the plates of the flanges

        // A W12X26, 12.2 × 6.49, with its top at 200: the lower plate is against it and the upper one leaves 1/4" for it to go in.
        [Fact]
        public void ThePlatesOfTheFlangesHoldTheBeamBetweenThem()
        {
            var column = With(SteelColumnArrivalKind.FlangePlates);
            Assert.Empty(column.Errors());
            Assert.Empty(column.Notices());
            var parts = column.Parts();
            Assert.Equal((187.175, 200.875), (Round(parts.Arrivals[0].From), Round(parts.Arrivals[0].To)));
            var plates = parts.Pieces.Where(piece => piece.Kind == SteelColumnPieceKind.FlangePlate).OrderBy(piece => piece.Base[0].Y).ToArray();
            Assert.Equal(new[] { (6.05, 16.05, 187.175, 187.8, -3.5, 3.5), (6.05, 16.05, 200.25, 200.875, -3.5, 3.5) }, plates.Select(Box));
            // Three rows of two at 2 1/2" and every 3", 3 1/2" apart, through each plate.
            foreach (var plate in plates)
                Assert.Equal(new[] { (8.55, -1.75), (8.55, 1.75), (11.55, -1.75), (11.55, 1.75), (14.55, -1.75), (14.55, 1.75) }, plate.Drills.Select(drill => (Round(drill.Middle.X), Round(drill.Middle.Z))).OrderBy(at => at));
            Assert.Equal((6.55, 16.05, 200.0, 200.25, -3.245, 3.245), Box(parts.Pieces.Single(piece => piece.Kind == SteelColumnPieceKind.Shim))); // on the beam, from where it starts
            var tab = parts.Pieces.Single(piece => piece.Kind == SteelColumnPieceKind.Tab); // and the plate of its web, as if it were alone
            Assert.Equal(Box(With(SteelColumnArrivalKind.ShearTab).Parts().Pieces.Single(piece => piece.Kind == SteelColumnPieceKind.Tab)), Box(tab));

            Assert.DoesNotContain(With(SteelColumnArrivalKind.FlangePlates, change: one => one with { FlangePlates = one.FlangePlates with { Shim = 0 } }).Parts().Pieces, piece => piece.Kind == SteelColumnPieceKind.Shim);
        }

        [Fact]
        public void ThePlatesOfTheFlangesAreCountedAndTheFillerIsNot()
        {
            var column = With(SteelColumnArrivalKind.FlangePlates);
            Assert.Equal(new[]
            {
                "2 Placa de patín 5/8\" × 7\" × 10\", 6 barrenos Ø 13/16\" cada 3\", gramil 3 1/2\", a 2 1/2\"",
                "1 Placa de cortante 3/8\" × 4 1/2\" × 9\", 3 barrenos Ø 13/16\" cada 3\", orilla 1 1/2\", a 3\"",
            }, Pieces(column));
            Assert.Equal("W12X65, con placa base y 1 juego de placas de patín", SteelColumnBom.Build(column, Catalog).Components[0].Description);
            // The filler is not made with the column: with or without it, it is the same piece only if its plates are at the same place.
            Assert.NotEqual(SteelColumnBom.Build(column, Catalog).Components[0].ProfileId,
                SteelColumnBom.Build(With(SteelColumnArrivalKind.FlangePlates, change: one => one with { FlangePlates = one.FlangePlates with { Shim = 0.5 } }), Catalog).Components[0].ProfileId);
        }

        // They pull and push at the height of the plates, not of the flanges of the beam.
        [Fact]
        public void TheStiffenersAreInFrontOfThePlatesOfTheFlanges()
        {
            var column = With(SteelColumnArrivalKind.FlangePlates).With(content => content with { Stiffeners = new[] { new SteelColumnStiffener { Arrival = 0, Thickness = 0.5, Clip = 0.75 } } });
            Assert.Equal(new[] { 200.5625, 187.4875 }, column.Parts().HeightsOf(column.Content.Stiffeners[0]).Select(Round));
            Assert.Empty(column.Notices());
        }

        [Fact]
        public void WhatThePlatesOfTheFlangesCannotBeIsSaid()
        {
            void Error(string said, Func<SteelColumnFlangePlates, SteelColumnFlangePlates> change) =>
                Assert.Contains(With(SteelColumnArrivalKind.FlangePlates, change: one => one with { FlangePlates = change(one.FlangePlates) }).Errors(), error => error.StartsWith("Viga 1: " + said, StringComparison.Ordinal));
            Error("las placas de los patines necesitan sus dos medidas", plates => plates with { Width = 0 });
            Error("las placas de los patines necesitan sus dos medidas", plates => plates with { Reach = -1 });
            Error("el espesor", plates => plates with { Thickness = 0 });
            Error("la holgura sobre la viga va de 0 a 2 in.", plates => plates with { Shim = -0.25 });
            Error("la holgura sobre la viga va de 0 a 2 in.", plates => plates with { Shim = 2.25 });
            Error("el diámetro", plates => plates with { HoleDiameter = 0 });
            Error("los barrenos van de 1 a", plates => plates with { Rows = 0 });
            Error("el lugar de los barrenos de la viga", plates => plates with { Gage = 0 });
            Assert.NotEmpty(With(SteelColumnArrivalKind.FlangePlates, change: one => one with { FlangePlates = one.FlangePlates with { Pitch = 0 } }).Errors());
            Assert.NotEmpty(With(SteelColumnArrivalKind.FlangePlates, change: one => one with { Tab = null }).Errors()); // the plate of the web is a part of it
            Assert.NotEmpty(With(SteelColumnArrivalKind.FlangePlates, change: one => one with { Tab = one.Tab with { Thickness = 0 } }).Errors());

            void Notice(string said, Func<SteelColumnFlangePlates, SteelColumnFlangePlates> change)
            {
                var column = With(SteelColumnArrivalKind.FlangePlates, change: one => one with { FlangePlates = change(one.FlangePlates) });
                Assert.Empty(column.Errors());
                Assert.True(column.Notices().Any(notice => notice.StartsWith("Viga 1: " + said, StringComparison.Ordinal)), said + " → " + string.Join(" | ", column.Notices()));
            }

            Notice("los barrenos quedan a menos de 1 1/2 diámetros de la punta de las placas.", plates => plates with { Reach = 9 });
            Notice("el gramil es muy ancho para las placas de los patines.", plates => plates with { Width = 5 });
            Notice("los barrenos de los patines se enciman", plates => plates with { Pitch = 0.5 });
            Notice("la primera fila queda a menos de 1 1/2 diámetros de la punta de la viga.", plates => plates with { FromColumn = 1.5 });

            // The upper plate needs the column to be there.
            Assert.Empty(With(SteelColumnArrivalKind.FlangePlates, 239).Errors());
            Assert.NotEmpty(With(SteelColumnArrivalKind.FlangePlates, 239.5).Errors().Concat(With(SteelColumnArrivalKind.FlangePlates, 239.5).Notices()));
        }

        // ------------------------------------------------------------------ the angle over the beam of a bracket

        [Fact]
        public void ABracketCanHaveTheAngleOfASeat()
        {
            var plain = With(SteelColumnArrivalKind.Bracket);
            var column = With(SteelColumnArrivalKind.Bracket, change: one => one with { Bracket = one.Bracket with { HasTopAngle = true } });
            Assert.Empty(plain.Parts().Pieces.Where(piece => piece.Kind == SteelColumnPieceKind.TopAngle));
            static SteelColumnPiece[] Angles(SteelColumn of) => of.Parts().Pieces.Where(piece => piece.Kind == SteelColumnPieceKind.TopAngle).ToArray();
            Assert.Equal(Angles(With(SteelColumnArrivalKind.Seat)).Select(Box), Angles(column).Select(Box)); // the same one, at the same place
            Assert.Equal((200.0, 204.0), (Round(plain.Parts().Arrivals[0].Bottom + 12.2), Round(column.Parts().Arrivals[0].To)));
            Assert.Equal(new[] { "1 Ángulo de arriba L4X4X1/4" }, Pieces(column).Except(Pieces(plain)));
            Assert.Empty(column.Notices());
            Assert.Contains("Viga 1: el ángulo de arriba no cabe: ahí termina el perfil. Quítalo o baja la viga.", (column with { Height = 202 }).Notices());
            Assert.DoesNotContain((plain with { Height = 202 }).Notices(), notice => notice.Contains("ángulo de arriba"));
        }

        // ------------------------------------------------------------------ the gussets under the cap

        private static SteelColumn Capped(Func<SteelColumnGusset, SteelColumnGusset> change = null) => Bare.With(content =>
        {
            var section = SteelColumnSection.Of(content, Catalog);
            var cap = SteelColumnEditing.CapFor(section) with { Width = 20 };
            var gusset = SteelColumnEditing.GussetFor(section, cap);
            return content with { Cap = cap, Gussets = new[] { change == null ? gusset : change(gusset) } };
        });

        [Fact]
        public void TheGussetsOfTheCapHangFromIt()
        {
            var column = Capped();
            Assert.Equal(new SteelColumnGusset { IsAtTop = true, Place = SteelColumnPlace.FirstAndSecond, Count = 1, Spacing = 4, Thickness = 0.5, Along = 3.5, Tall = 6, Clip = 0.75 }, column.Content.Gussets[0]);
            Assert.Empty(column.Errors());
            Assert.Empty(column.Notices());
            var gussets = column.Parts().Pieces.Where(piece => piece.Kind == SteelColumnPieceKind.CapGusset).Select(Box).OrderBy(box => box).ToArray();
            Assert.Equal(new[] { (-9.55, -6.05, 233.25, 239.25, -0.25, 0.25), (6.05, 9.55, 233.25, 239.25, -0.25, 0.25) }, gussets); // under a cap of 3/4" at 240
            Assert.DoesNotContain(column.Parts().Pieces, piece => piece.Kind == SteelColumnPieceKind.Gusset);
            Assert.Equal("2 Cartabón de la tapa 1/2\" × 3 1/2\" × 6\", chaflán 3/4\"", Pieces(column)[0]);
            Assert.Contains("2 cartabones", SteelColumnBom.Build(column, Catalog).Components[0].Description);
        }

        [Fact]
        public void TheGussetsOfTheCapAreOfTheTopAndNotOfTheBase()
        {
            var column = Capped();
            var plain = column.With(content => content with { Gussets = Array.Empty<SteelColumnGusset>() });
            Assert.Equal(SteelColumnIsometric.Base(plain.Parts()).Count, SteelColumnIsometric.Base(column.Parts()).Count);
            Assert.Equal(SteelColumnDetails.Base(plain.Parts(), true).To, SteelColumnDetails.Base(Capped(one => one with { Tall = 30 }).Parts(), true).To);
            Assert.Contains(SteelColumnIsometric.Top(column.Parts()), face => face.Kind == SteelColumnPieceKind.CapGusset);
            Assert.Equal(2, SteelColumnDetails.Cap(column.Parts()).Shapes.Count(shape => shape.Kind == SteelColumnShapeKind.Gusset && shape.IsHidden));
            Assert.Equal(2, SteelColumnDetails.Top(column.Parts(), true).Shapes.Count(shape => shape.Kind == SteelColumnShapeKind.Gusset && shape.IsClosed));
            Assert.Equal(239.25 - 35, SteelColumnDetails.Top(Capped(one => one with { Tall = 30 }).Parts(), true).From); // 5" under the tallest one
            // The base has all its places free for its own, and the ones of the cap are over nothing.
            Assert.Equal(SteelColumnPlace.FirstAndSecond, SteelColumnEditing.NewGusset(column.Content, column.Parts().Section).Place);
            Assert.Empty(column.With(content => content with { Gussets = content.Gussets.Append(SteelColumnEditing.NewGusset(content, column.Parts().Section)).ToArray() }).Notices());
        }

        [Fact]
        public void WhatIsWrongWithTheGussetsOfTheCapIsSaidOfTheCap()
        {
            void Notice(string said, SteelColumn column)
            {
                Assert.Empty(column.Errors());
                Assert.True(column.Notices().Any(notice => notice.StartsWith(said, StringComparison.Ordinal)), said + " → " + string.Join(" | ", column.Notices()));
                Assert.DoesNotContain(column.Notices(), notice => notice.Contains("placa base"));
            }

            Notice("Cartabones 1: se salen 1\" de la tapa.", Capped(one => one with { Along = 4.95 }));
            Notice("Cartabones 1: van bajo la tapa y la columna no la lleva", Capped().With(content => content with { Cap = null }));
            var near = Capped().With(content => content with { Cap = content.Cap with { Holes = new SteelColumnCapHoles(0.8125, 2, 2, 15, 1.5) } });
            Notice("Cartabones 1: quedan junto a un barreno de la tapa: no entra la tuerca.", near);
            Notice("Tapa: ", near);
            Notice("Cartabones 1: se enciman con los del grupo 2.", Capped().With(content => content with { Gussets = new[] { content.Gussets[0], content.Gussets[0] with { Tall = 7 } } }));
            Notice("Cartabones 1: ", Capped().With(content => content with { Arrivals = new[] { SteelColumnTestKit.Arrival(SteelColumnFace.Right, 236, SteelColumnEditing.BeamOf("AISC-W-W12X26")) } }));
            Notice("Troqueles 1: ", Capped().With(content => content with { HoleGroups = new[] { new SteelColumnHoleGroup { Place = SteelColumnPlace.First, From = SteelColumnFrom.Top, At = 3, Diameter = 0.8125, Across = 2, Gage = 1, Rows = 1, Pitch = 3, Every = 3 } } }));
            Assert.Contains(Capped().With(content => content with { HoleGroups = new[] { new SteelColumnHoleGroup { Place = SteelColumnPlace.First, From = SteelColumnFrom.Top, At = 3, Diameter = 0.8125, Across = 2, Gage = 1, Rows = 1, Pitch = 3, Every = 3 } } }).Notices(),
                notice => notice.EndsWith("quedan junto a un cartabón de la tapa.", StringComparison.Ordinal));
            // One of the base with the same place is at the other end.
            Assert.DoesNotContain(Capped().With(content => content with { Gussets = new[] { content.Gussets[0], content.Gussets[0] with { IsAtTop = false } } }).Notices(), notice => notice.Contains("se enciman"));
        }

        [Fact]
        public void TheGussetsOfferedForTheCapFollowTheSection()
        {
            var column = Bare.With(content => content with { Cap = SteelColumnEditing.CapFor(SteelColumnSection.Of(content, Catalog)) });
            column = column.With(content => content with { Gussets = new[] { SteelColumnEditing.GussetFor(content, SteelColumnSection.Of(content, Catalog), SteelColumnPlace.FirstAndSecond, true) } });
            var other = column.With(content => SteelColumnEditing.WithSection(content, SteelColumnTestKit.Hss, Catalog));
            var section = other.Parts().Section;
            Assert.Equal(SteelColumnEditing.CapFor(section), other.Content.Cap);
            Assert.Equal(SteelColumnEditing.GussetFor(section, other.Content.Cap), other.Content.Gussets[0]);
            var own = column.With(content => content with { Gussets = new[] { content.Gussets[0] with { Tall = 7 } } });
            Assert.Equal(own.Content.Gussets[0], own.With(content => SteelColumnEditing.WithSection(content, SteelColumnTestKit.Hss, Catalog)).Content.Gussets[0]);
        }

        // A column that ends with its beam has its cap where the upper stiffeners would be.
        [Fact]
        public void UnderItsCapTheColumnHasOnlyTheLowerStiffeners()
        {
            SteelColumn Ending(double at, bool hasCap) => Bare.With(content => content with
            {
                Cap = hasCap ? new SteelColumnCap { Width = 14, Depth = 14, Thickness = 0.5 } : null,
                Arrivals = new[] { SteelColumnTestKit.Arrival(SteelColumnFace.Right, at, SteelColumnTestKit.Haunched) }, Stiffeners = new[] { new SteelColumnStiffener { Arrival = 0, Thickness = 0.5, Clip = 0.75 } },
            });
            double[] Heights(SteelColumn column) => column.Parts().HeightsOf(column.Content.Stiffeners[0]).Select(Round).ToArray();
            Assert.Single(Heights(Ending(240, true)));
            Assert.Empty(Ending(240, true).Errors());
            Assert.Equal(2, Ending(240, true).Parts().Stiffeners.Count); // one at each side of the web
            Assert.Equal(2, Heights(Ending(234, true)).Length);
            Assert.Equal(2, Heights(Ending(240, false)).Length); // nothing does their work: they are out of the section, and it is said
            Assert.Contains(Ending(240, false).Errors(), error => error.StartsWith("Atiesadores 1: ", StringComparison.Ordinal));
        }

        // ------------------------------------------------------------------ how it is stored

        // A column stored before has nothing about them, and one without them is stored as it was.
        [Fact]
        public void WithoutTheNewPiecesAColumnIsStoredAsItWas()
        {
            var plain = Bare.With(content => content with { Gussets = new[] { new SteelColumnGusset { Thickness = 0.5, Along = 4, Tall = 8 } }, Arrivals = With(SteelColumnArrivalKind.Bracket).Content.Arrivals });
            var json = SteelColumnDesign.JsonOf(plain);
            foreach (var word in new[] { "atTop", "hasTopAngle", "flangePlates" }) Assert.DoesNotContain(word, json, StringComparison.OrdinalIgnoreCase);
            Assert.Equal(plain, SteelColumnDesign.Read(json).SteelColumn);

            foreach (var column in new[] { Capped(), With(SteelColumnArrivalKind.FlangePlates), With(SteelColumnArrivalKind.Bracket, change: one => one with { Bracket = one.Bracket with { HasTopAngle = true } }) })
                Assert.Equal(column, SteelColumnDesign.Read(SteelColumnDesign.JsonOf(column)).SteelColumn);
            // One of plates of flanges without them, or without the one of the web, is not read as another.
            foreach (var part in new[] { "FlangePlates", "Tab" })
            {
                var root = JsonNode.Parse(SteelColumnDesign.JsonOf(With(SteelColumnArrivalKind.FlangePlates)));
                root["SteelColumn"]["Content"]["Arrivals"][0].AsObject().Remove(part);
                Assert.Contains(part, Assert.Throws<InvalidOperationException>(() => SteelColumnDesign.Read(root.ToJsonString())).Message);
            }
        }
    }
}
