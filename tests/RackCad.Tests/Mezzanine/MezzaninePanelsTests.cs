using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using RackCad.Application.Catalogs;
using RackCad.Application.Drawing;
using RackCad.Application.Systems.Mezzanine;
using RackCad.Domain.Systems.Mezzanine;
using RackCad.Domain.Systems.Selective;
using Xunit;

namespace RackCad.Tests
{
    /// <summary>
    /// I-78 (Lote 5): the entrepaños of the floors of a mezzanine. Each one hangs from the two largueros that look at each other: its origin on the height of the top of
    /// the larguero (INICIO_PERFIL) and on its rest point (APOYO_ESCALON, APOYO_ANGULO), LONGITUD from one rest point to the other. The numbers are the Owner's points of
    /// the largueros (connection-layout.csv): escalón and con ángulo rest at 1.4688 from the face toward their step, the invertido at 0.9688, the angle 0.0313 outside it.
    /// </summary>
    public class MezzaninePanelsTests
    {
        private const MezzanineFace Up = MezzanineFace.Up;
        private const double Width = 3.0;

        private static RackCatalog Catalog => MezzanineTestKit.Catalog;

        private static MezzanineRack Example() => MezzanineTestKit.Example();

        private static MezzaninePanelField Field(MezzanineAssembly assembly, int floor, int cell, bool inAisle, int index) =>
            assembly.Panels.Single(field => field.Floor == floor && field.Cell == cell && field.InAisle == inAisle && field.Index == index);

        [Fact]
        public void TheCatalogKnowsTheEntrepaño()
        {
            Assert.Equal(SeccionRole.FloorPanel, SeccionRoles.Classify("ENTREPANO"));
            Assert.Equal(SeccionRole.FloorPanel, SeccionRoles.Classify(" entrepaño "));
            var piece = MezzaninePanels.PieceOf(Catalog);
            Assert.Equal("Entrepaño de lámina calibre 14", piece.Label);
            Assert.Equal((3.0, 0.0747), (MezzaninePanels.WidthOf(Catalog), MezzaninePanels.ThicknessOf(Catalog)));
            Assert.Equal(piece.Label, Catalog.DescribeId(MezzaninePanels.PanelId));

            // Its blocks stretch from one rest point to the other in the cut and in the plan; seen from the front it is its end.
            Assert.Contains(SelectiveRackDefaults.LengthParam, CatalogBlockParameters.ExpectedParameters(Catalog, MezzaninePanels.PanelId, "LATERAL"));
            Assert.Contains(SelectiveRackDefaults.LengthParam, CatalogBlockParameters.ExpectedParameters(Catalog, MezzaninePanels.PanelId, "PLANTA"));
            Assert.DoesNotContain(SelectiveRackDefaults.LengthParam, CatalogBlockParameters.ExpectedParameters(Catalog, MezzaninePanels.PanelId, "FRONTAL"));

            // Formed, it goes to its own list; there is no structural one, so a row marked so is refused with its reason.
            var row = new SeccionCatalogEntry { Id = MezzaninePanels.PanelId, Rol = "ENTREPANO" };
            Assert.Equal(SeccionDestination.FloorPanels, CatalogConstructions.Route(row, out var none));
            Assert.Null(none);
            row.Construccion = "ESTRUCTURAL";
            Assert.Equal(SeccionDestination.Dropped, CatalogConstructions.Route(row, out var refused));
            Assert.Equal(CatalogConstructions.ConstruccionNotAllowedCode, refused.Code);
        }

        // Cell 5 at Floor 1 is a passage: every rack has floor inside, and every aisle has floor, so the faces of the racks take a larguero with an angle.
        [Fact]
        public void EachOneHangsFromTheTwoLarguerosThatLookAtEachOther()
        {
            var assembly = new MezzanineAssembly(Example(), Catalog);
            var (lineA, top) = (assembly.LineYs[1], assembly.FloorY(0) + 4.9375);

            // Inside the rack A, from the step of its front larguero to the step of its back one.
            var inside = Field(assembly, 0, 4, false, 1);
            Assert.Equal((MezzanineBeam.WithAngle, MezzanineBeam.WithAngle), (MezzanineRules.BeamAt(assembly.Rack, 1, 4, 0, Up), MezzanineRules.BeamAt(assembly.Rack, 1, 4, 0, MezzanineFace.Down)));
            Assert.Equal(lineA + 1.4688, inside.Start, 6);
            Assert.Equal(32.68 - 2 * 1.4688, inside.Length, 6);
            Assert.Equal(top, inside.Top, 6);
            Assert.Equal(lineA + 1.625, inside.PlanStart, 6); // the plan with its own points
            Assert.Equal(32.68 - 2 * 1.625, inside.PlanLength, 6);

            // The plan puts the largueros on the troquel of the post, as the Selectivo does; the one of the back face is its mirror. Today the troquel of the post
            // is on its face, so a copy of the catalog moves it to see that both ends come in.
            var post = MezzanineRules.FrameAt(assembly.Rack, 1, 4).PostId;
            var moved = Field(new MezzanineAssembly(Example(), CatalogWith(post + ",TROQUEL_LARGUERO,PLANTA,0,", post + ",TROQUEL_LARGUERO,PLANTA,0.5,")), 0, 4, false, 1);
            Assert.Equal(lineA + 0.5 + 1.625, moved.PlanStart, 6);
            Assert.Equal(32.68 - 2 * (0.5 + 1.625), moved.PlanLength, 6);
            Assert.Equal((inside.Start, inside.Length), (moved.Start, moved.Length)); // the cut does not use it

            // In the aisle before A: from the step of the larguero of P1 to the angle of the one of A.
            var aisle = Field(assembly, 0, 4, true, 1);
            Assert.Equal(MezzanineBeam.Step, MezzanineRules.BeamAt(assembly.Rack, 0, 4, 0, Up));
            Assert.Equal(1.4688, aisle.Start, 6);
            Assert.Equal(lineA - 0.0313 - 1.4688, aisle.Length, 6);
            Assert.Equal(lineA + 0.125 - 1.625, aisle.PlanLength, 6);

            // Between two racks: from the angle of the back larguero of A to the angle of the front one of B.
            var between = Field(assembly, 0, 4, true, 2);
            Assert.Equal(lineA + 32.68 + 0.0313, between.Start, 6);
            Assert.Equal(38.4 - 2 * 0.0313, between.Length, 6);

            // Where the rack has levels over the floor, its face holds only the aisle: an invertido, whose step looks at the aisle.
            var inverted = Field(assembly, 0, 0, true, 1);
            Assert.Equal(MezzanineBeam.Inverted, MezzanineRules.BeamAt(assembly.Rack, 1, 0, 0, Up));
            Assert.Equal(lineA + 0.9688 - 1.4688, inverted.Length, 6);
            Assert.DoesNotContain(assembly.Panels, field => !field.InAisle && field.Floor == 0 && field.Cell == 0);
        }

        [Fact]
        public void TheOnesOfTheTwoSidesOfALargueroWithAnAngleTakeTurns()
        {
            var assembly = new MezzanineAssembly(Example(), Catalog);
            var (middle, room) = ((assembly.PostXs[4] + assembly.PostXs[5]) / 2, 92.5 - Width);
            IEnumerable<double> Spread(double place) => Enumerable.Range(0, 4).Select(one => Math.Round(middle - room / 2 + room * (one + place) / 4, 6));
            IEnumerable<double> Along(MezzaninePanelField field) => field.Along.Select(x => Math.Round(x, 6));

            // Four in each front; at each side of the larguero with an angle of A, a quarter of their spacing to one side and to the other.
            var (aisle, inside, next) = (Field(assembly, 0, 4, true, 1), Field(assembly, 0, 4, false, 1), Field(assembly, 0, 4, true, 2));
            Assert.Equal(Spread(0.75), Along(aisle));
            Assert.Equal(Spread(0.25), Along(inside));
            Assert.Equal(Spread(0.75), Along(next));
            foreach (var (one, other) in new[] { (aisle, inside), (inside, next) })
                Assert.All(one.Along, a => Assert.All(other.Along, b => Assert.True(Math.Abs(a - b) >= Width)));

            // Where no larguero holds the two sides, they go evenly spread, with half a spacing at the ends.
            var alone = Field(assembly, 0, 0, true, 1);
            var (first, length) = ((assembly.PostXs[0] + assembly.PostXs[1]) / 2, 92.5 - Width);
            Assert.Equal(Enumerable.Range(0, 4).Select(one => Math.Round(first - length / 2 + length * (one + 0.5) / 4, 6)), Along(alone));
            Assert.Empty(MezzaninePanels.NoticesOf(assembly));

            // Not as many at one side as at the other: by distance in the aisles (six) and four inside, the second side moves to where none meets.
            var mixed = new MezzanineAssembly(MezzanineEditing.WithJoists(Example(), one => one with { ByDistance = true, Distance = 18 }), Catalog);
            Assert.Equal((6, 4), (Field(mixed, 0, 4, true, 1).Along.Count, Field(mixed, 0, 4, false, 1).Along.Count));
            foreach (var cell in mixed.Panels.GroupBy(field => (field.Floor, field.Cell)))
                foreach (var one in cell)
                    foreach (var other in cell.Where(other => other.Left == one.Right))
                        Assert.All(one.Along, a => Assert.All(other.Along, b => Assert.True(Math.Abs(a - b) >= Width - 1e-6, (one.Index, other.Index, a, b).ToString())));
            Assert.Empty(MezzaninePanels.NoticesOf(mixed));
            Assert.Equal(Enumerable.Range(0, 6).Select(one => Math.Round(middle - room / 2 + room * (one + 0.75) / 6, 6)), Along(Field(mixed, 0, 4, true, 1))); // the first keeps its turn

            // ...and the second goes to the place nearest to its turn (a quarter) where none meets the first: no nearer one would do.
            var (six, four) = (Field(mixed, 0, 4, true, 1).Along, Field(mixed, 0, 4, false, 1).Along);
            var at = (four[0] - (middle - room / 2)) * 4 / room;
            bool Clears(double place) => Enumerable.Range(0, 4).All(one => six.All(b => Math.Abs(middle - room / 2 + room * (one + place) / 4 - b) >= Width - 1e-6));
            Assert.True(Clears(at));
            Assert.NotEqual(0.25, at, 6);
            Assert.DoesNotContain(Enumerable.Range(20, 61).Select(step => step / 100.0), place => Math.Abs(place - 0.25) < Math.Abs(at - 0.25) - 1e-9 && Clears(place));

            // Many more at one side than at the other meet over the larguero wherever they go: the page says it.
            var crowded = MezzanineEditing.WithAisle(Example(), 1, one => one with { Joists = new MezzanineJoists(false, 7, 18) });
            Assert.Contains(MezzanineRules.NoticesOf(crowded, Catalog), notice => notice.StartsWith("Piso 1, línea A, cara de arriba, celda", StringComparison.Ordinal)
                && notice.EndsWith("se enciman. Pon el mismo número de los dos lados, o menos.", StringComparison.Ordinal));
            var between = MezzanineRules.NoticesOf(MezzanineEditing.WithAisle(Example(), 2, one => one with { Joists = new MezzanineJoists(false, 7, 18) }), Catalog);
            Assert.Contains(between, notice => notice.StartsWith("Piso 1, línea A, cara de abajo, celda", StringComparison.Ordinal) && notice.Contains("se enciman"));
            Assert.Contains(between, notice => notice.StartsWith("Piso 1, línea B, cara de arriba, celda", StringComparison.Ordinal) && notice.Contains("se enciman"));

            // As many at each side, but so many that half their spacing is less than their width: only fewer clear each other.
            var many = MezzanineEditing.WithJoists(Example(), one => one with { ByDistance = false, PerCell = 16 }) with { InsideJoists = new MezzanineJoists(false, 16, 18) };
            Assert.Contains(MezzanineRules.NoticesOf(many, Catalog), notice => notice.StartsWith("Piso 1, línea A, cara de arriba, celda", StringComparison.Ordinal)
                && notice.EndsWith("se enciman. Pon menos de los dos lados.", StringComparison.Ordinal));
            Assert.DoesNotContain(MezzanineRules.NoticesOf(many, Catalog), notice => notice.Contains("no caben"));

            // More than fit side by side in the cell: they meet each other at the same side, and the page says it.
            var packed = Example() with { InsideJoists = new MezzanineJoists(false, 40, 18) };
            Assert.True(MezzanineRules.JoistsIn(packed.InsideJoists, 92.5) * Width > 92.5 - Width);
            Assert.Contains(MezzanineRules.NoticesOf(packed, Catalog), notice => notice.StartsWith("Piso 1, dentro de la línea A, celda", StringComparison.Ordinal)
                && notice.EndsWith(": no caben tantos entrepaños, y se enciman unos con otros. Pon menos.", StringComparison.Ordinal));
            Assert.DoesNotContain(MezzaninePanels.NoticesOf(new MezzanineAssembly(Example(), Catalog)), notice => notice.Contains("no caben"));
        }

        [Fact]
        public void ALargueroWithNoRestPointTowardAFloorHoldsNone()
        {
            // The tube has no step: the aisle before A has no entrepaños in that front, and the page says why.
            var rack = MezzanineEditing.WithBeam(Example(), new[] { (1, 0) }, 0, Up, MezzanineBeam.Tube);
            var assembly = new MezzanineAssembly(rack, Catalog);
            Assert.DoesNotContain(assembly.Panels, field => field.Floor == 0 && field.Cell == 0 && field.InAisle && field.Index == 1);
            Assert.Contains(assembly.Panels, field => field.Floor == 0 && field.Cell == 1 && field.InAisle && field.Index == 1);
            Assert.Contains("Piso 1, línea A, cara de arriba, celda 1: su larguero «" + MezzanineCatalog.LabelOf(MezzanineBeam.Tube) + "» no tiene dónde apoyar los entrepaños de ese lado, y ahí no se ponen.",
                MezzanineRules.NoticesOf(rack, Catalog));
            Assert.Contains("Piso 1, línea A, cara de arriba, celda 1: no lleva larguero, y ahí no se ponen entrepaños.",
                MezzanineRules.NoticesOf(MezzanineEditing.WithBeam(Example(), new[] { (1, 0) }, 0, Up, MezzanineBeam.None), Catalog));

            // An escalón on the back face looks at the inside only: the inside keeps its entrepaños, the aisle after it has none, and the page says which face.
            var back = MezzanineEditing.WithBeam(Example(), new[] { (1, 4) }, 0, MezzanineFace.Down, MezzanineBeam.Step);
            var backPanels = new MezzanineAssembly(back, Catalog).Panels;
            Assert.Contains(backPanels, field => field.Floor == 0 && field.Cell == 4 && !field.InAisle && field.Index == 1);
            Assert.DoesNotContain(backPanels, field => field.Floor == 0 && field.Cell == 4 && field.InAisle && field.Index == 2);
            Assert.Contains("Piso 1, línea A, cara de abajo, celda 5: su larguero «" + MezzanineCatalog.LabelOf(MezzanineBeam.Step) + "» no tiene dónde apoyar los entrepaños de ese lado, y ahí no se ponen.",
                MezzanineRules.NoticesOf(back, Catalog));

            // An aisle held by IPR beams has none, at any floor and cell, and nothing to say about them.
            var ipr = MezzanineEditing.WithAisle(Example(), 1, one => one with { Support = MezzanineAisleSupport.Beam });
            Assert.DoesNotContain(new MezzanineAssembly(ipr, Catalog).Panels, field => field.InAisle && field.Index == 1);
            Assert.Contains(new MezzanineAssembly(ipr, Catalog).Panels, field => field.InAisle && field.Index == 2);
            Assert.DoesNotContain(MezzaninePanels.NoticesOf(new MezzanineAssembly(ipr, Catalog)), notice => notice.Contains("entrepaños"));

            // A line of posts with floor only before it takes the invertido, whose step looks at that floor.
            var before = MezzanineEditing.WithAisleFloor(MezzanineEditing.WithAisleFloor(Example(), new[] { (3, 0) }, 0, false), new[] { (2, 0) }, 0, true);
            var posts = MezzanineTestKit.Line(before, 2, line => line with { Kind = MezzanineLineKind.Posts, Cells = line.Cells.Select(cell => cell == null ? null : MezzanineRack.PostCell).ToArray(), FrameId = "p1", OtherFrameId = "p1" });
            Assert.Null(MezzanineRules.StructureProblem(posts));
            Assert.Equal(MezzanineBeam.Inverted, MezzanineRules.BeamAt(posts, 2, 0, 0, Up));
            Assert.Contains(new MezzanineAssembly(posts, Catalog).Panels, field => field.Floor == 0 && field.Cell == 0 && field.InAisle && field.Index == 2);
        }

        [Fact]
        public void TheyAreDrawnInEachViewAndTheCoverRestsOnThem()
        {
            var assembly = new MezzanineAssembly(Example(), Catalog);
            List<HeaderBlockInstance> Panels(MezzanineViewKind kind, int number) => MezzanineViews.Build(assembly, new MezzanineViewKey(kind, number)).Plan.Flatten().Instances
                .Where(piece => piece.Role == HeaderBlockRole.FloorPanel).ToList();
            static double Length(HeaderBlockInstance piece) => piece.DynamicParameters[SelectiveRackDefaults.LengthParam];

            // The cut: one of each field, seen from its side, with its LONGITUD.
            var fields = assembly.Panels.Where(field => field.Cell == 4).ToList();
            var cut = Panels(MezzanineViewKind.Section, 5);
            Assert.Equal(fields.Count, cut.Count);
            Assert.All(fields, field => Assert.Contains(cut, piece => Math.Abs(piece.Insertion.X - field.Start) < 1e-6 && Math.Abs(piece.Insertion.Y - field.Top) < 1e-6
                && Math.Abs(Length(piece) - field.Length) < 1e-4 && piece.BlockName == "ENTREPANO_DE_LAMINA_CALIBRE_14_LATERAL"));

            // The plan of each floor: every one, across, from its rest point in the plan.
            for (var floor = 0; floor < 3; floor++)
            {
                var plan = Panels(MezzanineViewKind.Plan, floor + 1);
                Assert.Equal(assembly.Panels.Where(field => field.Floor == floor).Sum(field => field.Along.Count), plan.Count);
                Assert.All(plan, piece => Assert.Equal(-Math.PI / 2, piece.RotationRadians, 9));
            }

            var aisle = Field(assembly, 0, 4, true, 1);
            Assert.Contains(Panels(MezzanineViewKind.Plan, 1), piece => Math.Abs(piece.Insertion.X - aisle.Along[0]) < 1e-6 && Math.Abs(piece.Insertion.Y + aisle.PlanStart) < 1e-6
                && Math.Abs(Length(piece) - aisle.PlanLength) < 1e-4);

            // The front of A: those that rest on its upper larguero, from either side, on its top.
            var front = Panels(MezzanineViewKind.FrontUp, assembly.Rack.Lines[1].Id);
            var support = new MezzaninePanelSupport(1, Up);
            Assert.Equal(assembly.Panels.Where(field => field.RestsOn(support)).Sum(field => field.Along.Count), front.Count);
            Assert.All(front, piece => Assert.DoesNotContain(SelectiveRackDefaults.LengthParam, piece.DynamicParameters.Keys));
            Assert.Contains(front, piece => Math.Abs(piece.Insertion.X - aisle.Along[0]) < 1e-6 && Math.Abs(piece.Insertion.Y - (assembly.FloorY(0) + 4.9375)) < 1e-6);

            // No cargador is drawn any more, and the cover goes over the sheet of the entrepaños.
            Assert.DoesNotContain(MezzanineViews.Build(assembly, new MezzanineViewKey(MezzanineViewKind.Section, 5)).Shapes, shape => shape.Kind == MezzanineShapeKind.Joist);
            Assert.Contains(MezzanineViews.Build(assembly, new MezzanineViewKey(MezzanineViewKind.Section, 5)).Shapes,
                shape => shape.Kind == MezzanineShapeKind.Floor && Math.Abs(shape.Y1 - (assembly.FloorY(0) + 4.9375 + 0.0747)) < 1e-6);
            Assert.Equal(assembly.FloorY(0) + 4.9375 + 0.0747 + MezzanineRules.DeckThickness, MezzanineRules.WalkedY(assembly.Rack, assembly.Grid, 0), 6);
        }

        [Fact]
        public void TheBomCountsThemByTheirLength()
        {
            var rack = Example();
            var assembly = new MezzanineAssembly(rack, Catalog);
            var counted = MezzanineBom.Build(rack, Catalog).Components.Where(one => one.ProfileId == MezzaninePanels.PanelId).ToList();
            Assert.All(counted, one => Assert.Equal("Entrepaño de lámina calibre 14", one.Description));
            Assert.Equal(assembly.Panels.Sum(field => field.Along.Count), counted.Sum(one => one.Quantity));
            Assert.Equal(assembly.Panels.Select(field => Math.Round(field.Length, 2)).Distinct().OrderBy(length => length), counted.Select(one => one.Length).Distinct().OrderBy(length => length));
            Assert.Equal(counted.Where(one => Math.Abs(one.Length - Math.Round(32.68 - 2 * 1.4688, 2)) < 1e-9).Sum(one => one.Quantity),
                assembly.Panels.Where(field => !field.InAisle).Sum(field => field.Along.Count));
        }

        // A copy of the shipped catalog with one text of connection-layout.csv changed; the loaded catalogs are shared, so they are never changed in place.
        private static RackCatalog CatalogWith(string text, string instead)
        {
            var folder = Path.Combine(Path.GetTempPath(), "rackcad-entrepano-" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(folder);
            try
            {
                foreach (var file in Directory.EnumerateFiles(CatalogDirectory.Resolve())) File.Copy(file, Path.Combine(folder, Path.GetFileName(file)));
                var layout = Path.Combine(folder, "connection-layout.csv");
                var csv = File.ReadAllText(layout, Encoding.Latin1);
                Assert.Equal(1, csv.Split(text).Length - 1);
                File.WriteAllText(layout, csv.Replace(text, instead), Encoding.Latin1);
                return new JsonRackCatalogProvider(folder).Load();
            }
            finally
            {
                Directory.Delete(folder, recursive: true);
            }
        }
    }
}
