using System;
using System.Collections.Generic;
using System.Linq;
using RackCad.Application.Systems.PickTower;
using RackCad.Domain.Systems.PickTower;
using Xunit;

namespace RackCad.Tests
{
    /// <summary>
    /// I-79 (Lote 7, ADR-0076): the tower front by front, without drawing it. The row of headers and separators and its tunnel, how far a bed
    /// reaches, which posts stand on a tunnel beam, what the rules say, and every change the page makes to a tower, «Avanzado» included.
    /// </summary>
    public class PickTowerRulesTests
    {
        private static PickTowerRack Example() => PickTowerExample.Create();

        private static double[] Depths(PickTowerRack rack) => PickTowerLayout.Of(rack).Modules.Select(module => module.Depth).ToArray();

        private static string[] Errors(PickTowerRack rack) => PickTowerRules.Check(rack).Where(issue => issue.IsError).Select(issue => issue.Text).ToArray();

        private static string[] Warnings(PickTowerRack rack) => PickTowerRules.Check(rack).Where(issue => !issue.IsError).Select(issue => issue.Text).ToArray();

        private static PickTowerCellKey Key(int front, int level, PickTowerSide side = PickTowerSide.A) => new PickTowerCellKey(front, level, side);

        private static PickTowerRack With(PickTowerRack rack, int front, int level, PickTowerCell cell) => rack with
        {
            Fronts = rack.Fronts.Select((one, i) => i + 1 == front ? one with { Cells = one.Cells.Select((old, at) => at == level ? cell : old).ToArray() } : one).ToArray(),
        };

        // ------------------------------------------------------------------ the row of headers and separators

        [Fact]
        public void TheExampleIsARowOfHeadersAndSeparatorsWithTwoHeadersOverTheTunnel()
        {
            var layout = PickTowerLayout.Of(Example());

            Assert.Equal(new double[] { 40, 40, 40, 40, 40, 49, 48, 49, 49, 48, 49, 40, 40, 40, 40, 40 }, Depths(Example()));
            Assert.Equal("CSCSCSCSSCSCSCSC", string.Concat(layout.Modules.Select(module => module.IsHeader ? 'C' : 'S')));
            Assert.Equal((692.0, 292.0), (layout.TotalDepth, layout.TunnelWidth));
            Assert.Equal(Enumerable.Repeat(PickTowerZone.SideA, 5).Concat(Enumerable.Repeat(PickTowerZone.Tunnel, 6)).Concat(Enumerable.Repeat(PickTowerZone.SideB, 5)),
                layout.Modules.Select(module => module.Zone));
            Assert.Equal((200.0, 492.0), (layout.Modules[5].Start, layout.Modules[10].End));
            Assert.Empty(PickTowerRules.Check(Example()));
        }

        [Fact]
        public void ANarrowTunnelIsCrossedByTwoSeparatorsAndATowerWithoutOneJoinsItsSides()
        {
            // 2 × 48 + 60: there is no room for two headers on the beam.
            Assert.Equal(new double[] { 40, 40, 40, 40, 40, 78, 78, 40, 40, 40, 40, 40 }, Depths(Example() with { TunnelWidth = 156 }));
            Assert.Equal(16, Depths(Example() with { TunnelWidth = 156.5 }).Length);

            var joined = PickTowerLayout.Of(Example() with { HasTunnel = false, HeadersA = 2, HeadersB = 1, SeparatorDepth = 12 });
            Assert.Equal(new double[] { 40, 12, 40, 12, 40 }, joined.Modules.Select(module => module.Depth));
            Assert.Equal((PickTowerZone.Middle, 0.0), (joined.Modules[3].Zone, joined.TunnelWidth));
        }

        [Fact]
        public void ABedEndsAtTheFirstPostItsPalletsReachAndStaysOutOfTheTunnelUnderItsHeight()
        {
            var rack = Example();
            var layout = PickTowerLayout.Of(rack);

            // 9 × 38 = 342: the post at 346 is the first one past them.
            var high = layout.ReachOf(1, 1, PickTowerSide.A, PickTowerTestKit.PushBack(9));
            Assert.Equal((8, 346.0, 342.0, true), (high.Modules, high.Length, high.Needed, high.Fits));
            // The post at 297 is 7" short for 8 (304"). A post is short when the pallets pass it by more than 2": five of 40.4" take 202", of 40.5" 202.5".
            Assert.Equal(346, layout.ReachOf(1, 1, PickTowerSide.A, PickTowerTestKit.PushBack(8)).Length);
            Assert.Equal(new[] { 200.0, 249 }, new[] { 40.4, 40.5 }.Select(depth =>
                PickTowerLayout.Of(rack with { PalletDepth = depth }).ReachOf(1, 1, PickTowerSide.A, PickTowerTestKit.PushBack(5)).Length).ToArray());
            // Never less than a header and what follows it, even for one pallet.
            Assert.Equal(2, layout.ReachOf(1, 1, PickTowerSide.A, PickTowerTestKit.PushBack(1)).Modules);

            // On the floor the bed stops at the tunnel: 200" of room. Pallets on the floor need no post.
            Assert.Equal((5, 200.0, true), (layout.ReachOf(1, 0, PickTowerSide.A, PickTowerTestKit.Dynamic(5)).Modules, layout.ReachOf(1, 0, PickTowerSide.A, PickTowerTestKit.Dynamic(5)).Room,
                layout.ReachOf(1, 0, PickTowerSide.A, PickTowerTestKit.Dynamic(5)).Fits));
            Assert.False(layout.ReachOf(1, 0, PickTowerSide.A, PickTowerTestKit.Dynamic(6)).Fits);
            Assert.Equal((0, 190.0, true), (layout.ReachOf(1, 0, PickTowerSide.A, PickTowerTestKit.Floor(5)).Modules, layout.ReachOf(1, 0, PickTowerSide.A, PickTowerTestKit.Floor(5)).Length,
                layout.ReachOf(1, 0, PickTowerSide.A, PickTowerTestKit.Floor(5)).Fits));

            // A level lower than the free height of the tunnel is under it too.
            Assert.True(layout.IsUnderTunnel(0));
            Assert.False(layout.IsUnderTunnel(1));
            Assert.True(PickTowerLayout.Of(rack with { Levels = new[] { 80.0, 180, 260 } }).IsUnderTunnel(1));

            // A bed that crosses the tower takes all of it, or nothing where a tunnel is in its way.
            Assert.Equal((16, 692.0, true), (layout.ReachOf(1, 3, new PickTowerThroughBed(18, false)).Modules, layout.ReachOf(1, 3, new PickTowerThroughBed(18, false)).Room,
                layout.ReachOf(1, 3, new PickTowerThroughBed(18, false)).Fits));
            Assert.False(layout.ReachOf(1, 3, new PickTowerThroughBed(19, false)).Fits);
            Assert.Equal(0, PickTowerLayout.Of(rack with { Levels = new[] { 80.0, 180, 260 } }).ReachOf(1, 1, new PickTowerThroughBed(2, false)).Modules);
        }

        [Fact]
        public void OnlyTheLinesInsideATunnelAcrossStandOnItsBeam()
        {
            var rack = Example(); // side B, fronts 9 to 13 and 23 to 27
            var raised = Enumerable.Range(0, 35).Where(line => PickTowerLayout.IsLineRaised(rack, line, PickTowerSide.B)).ToArray();
            Assert.Equal(new[] { 9, 10, 11, 12, 23, 24, 25, 26 }, raised); // line 9 is between fronts 9 and 10
            Assert.DoesNotContain(Enumerable.Range(0, 35), line => PickTowerLayout.IsLineRaised(rack, line, PickTowerSide.A));

            // The cut of a front of a tunnel shows a line inside it; the one of any other front, the line before it.
            Assert.Equal(new[] { 0, 7, 9, 9, 12, 13 }, new[] { 1, 8, 9, 10, 13, 14 }.Select(front => PickTowerLayout.Of(rack).CutLineOf(front)).ToArray());

            // Its floor is free on that side; what the cell has written stays there, and is not drawn or counted.
            var written = With(rack, 9, 0, new PickTowerCell(PickTowerTestKit.Floor(5), PickTowerTestKit.Floor(5), null));
            Assert.True(PickTowerLayout.IsTunnelCell(written, 9, 0, PickTowerSide.B));
            Assert.True(PickTowerLayout.EffectiveBed(written, 9, 0, PickTowerSide.B).IsEmpty);
            Assert.Equal(5, PickTowerLayout.EffectiveBed(written, 9, 0, PickTowerSide.A).Pallets);
            Assert.False(PickTowerLayout.EffectiveBed(written, 9, 1, PickTowerSide.B).IsEmpty);

            // Beside a blank front the tower ends: that line carries the beam too, so it goes down to the floor.
            var ended = PickTowerEditing.WithUse(PickTowerEditing.WithFrontCount(rack, 13), new[] { 11, 12, 13 }, PickTowerFrontUse.Blank);
            Assert.Equal(new[] { 9 }, Enumerable.Range(0, 14).Where(line => PickTowerLayout.IsLineRaised(ended, line, PickTowerSide.B)).ToArray());

            // A line between two blank fronts, or at the end of one, does not exist.
            var blank = PickTowerEditing.WithUse(rack, new[] { 1, 2, 5 }, PickTowerFrontUse.Blank);
            Assert.Equal(new[] { false, false, true, true, true, true, true }, Enumerable.Range(0, 7).Select(line => PickTowerLayout.LineExists(blank, line)).ToArray());
        }

        // ------------------------------------------------------------------ the rules

        [Fact]
        public void AMeasureOfZeroStopsEverythingAndSaysWhich()
        {
            Assert.Equal(new[] { "Altura: debe ser mayor que 0." }, Errors(Example() with { Height = 0 }));
            Assert.Equal(new[] { "Altura: debe ser mayor que 0." }, Errors(Example() with { Height = double.NaN }));
            Assert.Equal(new[] { "Altura: como mínimo 36\"." }, Errors(Example() with { Height = 35 }));
            Assert.Equal(new[] { "Cabeceras del lado A: pon de 1 a 12." }, Errors(Example() with { HeadersA = 0 }));
            Assert.Equal(new[] { "Cabeceras del lado B: pon de 1 a 12." }, Errors(Example() with { HeadersB = 13 }));
            Assert.Equal(new[] { "Fondo de cabecera: como máximo 20000\"." }, Errors(Example() with { HeaderDepth = 20001 }));
            Assert.Equal(new[] { "Alto de la viga: no puede ser negativo." }, Errors(Example() with { TunnelBeam = -1 }));
            Assert.Equal(new[] { "Avanzado: un fondo debe ser mayor que 0." }, Errors(Example() with { ModuleDepths = new[] { new PickTowerModuleDepth(0, 0) } }));
            Assert.Equal(new[] { "No hay ninguna torre que revisar." }, Errors(null));

            // Without tunnels, their measures are not asked for.
            var three = Enumerable.Range(1, 34).SelectMany(front => Enumerable.Range(0, 4).SelectMany(level => new[] { Key(front, level), Key(front, level, PickTowerSide.B) }));
            Assert.Empty(Errors(PickTowerEditing.WithPallets(Example(), three, 3) with
            {
                HasTunnel = false, CrossTunnels = Array.Empty<PickTowerCrossTunnel>(), TunnelWidth = 0, TunnelClear = 0, UpperHeaderDepth = 0,
            }));
        }

        [Fact]
        public void TheTunnelsTheLevelsAndTheFrontsAreChecked()
        {
            Assert.Equal(new[]
                {
                    "Túnel: lo de arriba empieza a 107.6\" y deben quedar al menos 36\" de cabecera (la altura es 140\").",
                    "Túneles transversales: lo de arriba empieza a 104.6\" y deben quedar al menos 36\" de cabecera (la altura es 140\").",
                },
                Errors(Example() with { Height = 140, Levels = new[] { 109.0, 120, 130 } }));
            Assert.Equal(new[] { "Nivel 2: su elevación (90\") debe ser mayor que la del nivel 1 (109\")." }, Errors(Example() with { Levels = new[] { 109.0, 90, 269 } }));
            Assert.Equal(2, PickTowerRules.Check(Example() with { Levels = new[] { 109.0, 90, 269 } }).Single(issue => issue.IsError).Level);
            Assert.Equal(new[] { "Nivel 3: su elevación (324\") llega arriba de las cabeceras (324\"). Súbelas, o borra su altura para que se calcule." },
                Errors(Example() with { Levels = new[] { 109.0, 189, 324 } }));
            Assert.Equal(new[] { "Frentes 1 a 6, 8 a 20 y 22 a 34, nivel 2, sobre el nivel 1 quedan 45\" en la parte más justa y la tarima mide 48\" de alto." },
                Warnings(Example() with { Levels = new[] { 109.0, 154, 269 } }));

            PickTowerRack Tunnels(params PickTowerCrossTunnel[] tunnels) => Example() with { CrossTunnels = tunnels };
            Assert.Equal(new[] { "Túnel transversal 1: va de un frente a otro, entre 1 y 34." }, Errors(Tunnels(new PickTowerCrossTunnel(PickTowerSide.A, 30, 35))));
            Assert.Equal(new[] { "Túnel transversal 1: va de un frente a otro, entre 1 y 34." }, Errors(Tunnels(new PickTowerCrossTunnel(PickTowerSide.A, 5, 4))));
            Assert.Equal(new[] { "Túnel transversal 2: se encima con el túnel transversal 1, del mismo lado." },
                Errors(Tunnels(new PickTowerCrossTunnel(PickTowerSide.B, 1, 5), new PickTowerCrossTunnel(PickTowerSide.B, 5, 8))));
            Assert.Empty(Errors(Tunnels(new PickTowerCrossTunnel(PickTowerSide.B, 1, 5), new PickTowerCrossTunnel(PickTowerSide.A, 5, 8))));

            Assert.Equal(new[] { "Frentes: pon al menos 1 frente." }, Errors(Example() with { Fronts = Array.Empty<PickTowerFront>(), CrossTunnels = Array.Empty<PickTowerCrossTunnel>() }));
            Assert.Equal(new[] { "Todos los frentes están en blanco: deja al menos uno con tarimas o de pasillo." },
                Errors(PickTowerEditing.WithUse(Example(), Enumerable.Range(1, 34), PickTowerFrontUse.Blank)));
            Assert.Equal(new[] { "Frentes 2 y 3: la tarima (42\" de frente) no cabe en el ancho." },
                Warnings(PickTowerEditing.WithWidth(Example() with { PalletFront = 42 }, new[] { 2, 3 }, 40)));
            Assert.Equal(new[] { "La torre no lleva ninguna tarima: elige celdas de la matriz y di qué llevan." },
                Warnings(PickTowerEditing.WithUse(Example(), Enumerable.Range(1, 34), PickTowerFrontUse.Aisle)));
        }

        // ------------------------------------------------------------------ what stands on a tunnel, and how high the headers are

        [Fact]
        public void WhatIsOverATunnelStandsOnItsBeamAndComesDownToTheBeamsItHolds()
        {
            // Each kind of tunnel has its beam: 86.6" free and 21" or 18" over them.
            var layout = PickTowerLayout.Of(Example());
            Assert.Equal((107.6, 86.6, (int?)null), (Math.Round(layout.Central.Base, 6), Math.Round(layout.Central.Clear, 6), layout.Central.LoweredBy));
            Assert.Equal((104.6, 86.6, (int?)null), (Math.Round(layout.Across.Base, 6), Math.Round(layout.Across.Clear, 6), layout.Across.LoweredBy));

            // With the first level at 100" its beams would be left under those posts: the posts come down to the lowest one, and the beam of the tunnel
            // with them. The central tunnel is crossed higher along the beds, so it keeps its own.
            var low = Example() with { Levels = new[] { 100.0, 180, 260 } };
            var across = PickTowerLayout.Of(low).Across;
            Assert.Equal(1, across.LoweredBy);
            Assert.InRange(across.Base, 94, 99);
            Assert.Equal(across.Base - 18, across.Clear, 9);
            Assert.Equal(104.6 - across.Base, across.Drop, 9);
            var said = Assert.Single(PickTowerRules.Check(low), issue => issue.Text.StartsWith("Túneles transversales", StringComparison.Ordinal));
            Assert.Equal((false, 1), (said.IsError, said.Level));

            // The elevation it asks for is enough.
            var asked = Math.Ceiling(100 + Math.Max(across.Drop, PickTowerLayout.Of(low).Central.Drop));
            var raised = PickTowerLayout.Of(low with { Levels = new[] { asked, 189, 269 } });
            Assert.Equal((null, null), (raised.Across.LoweredBy, raised.Central.LoweredBy));

            // A beam so high that a level would leave nothing free under it is an error.
            Assert.Contains(Errors(Example() with { Levels = new[] { 90.0, 189, 269 }, CrossTunnelBeam = 90 }), text => text.Contains("no queda alto libre", StringComparison.Ordinal));
        }

        // Review of Lote 8: the two lines of a front go down to the floor when the tunnel is only that front, so nothing is over it.
        [Fact]
        public void ATunnelAcrossOfASingleFrontHasNoPostsOverIt()
        {
            static PickTowerRack With(int from, int to, double clear = 86.6) => Example() with
            {
                Levels = new[] { 90.0, 189, 269 }, HasTunnel = false, TunnelClear = clear, CrossTunnels = new[] { new PickTowerCrossTunnel(PickTowerSide.B, from, to) },
            };
            static string[] Said(PickTowerRack rack) =>
                PickTowerRules.Check(rack).Select(issue => issue.Text).Where(text => text.StartsWith("Túneles transversales", StringComparison.Ordinal)).ToArray();

            var one = PickTowerLayout.Of(With(9, 9));
            Assert.Equal((false, (int?)null), (one.HasLinesAcross, one.Across.LoweredBy));
            Assert.Empty(Said(With(9, 9)));
            static double Bare(PickTowerRack rack) => PickTowerHeights.Settled(rack with { Levels = Array.Empty<double>() }).Height;
            Assert.Equal((72.0, 144.0), (Bare(With(9, 9)), Bare(With(9, 10)))); // only what stands over a tunnel needs its header there

            var two = PickTowerLayout.Of(With(9, 10));
            Assert.Equal((true, (int?)1), (two.HasLinesAcross, two.Across.LoweredBy));
            Assert.Single(Said(With(9, 10)));

            // The same beside a front left blank: the line between them carries the end of the tower.
            var blank = Example().Fronts.ToArray();
            blank[9] = blank[9] with { Use = PickTowerFrontUse.Blank };
            Assert.False(PickTowerLayout.Of(With(9, 10) with { Fronts = blank }).HasLinesAcross);
        }

        [Fact]
        public void TheHeightFollowsTheLevelsUntilItIsWrittenByHand()
        {
            var rack = Example();
            Assert.True(rack.IsHeightCalculated);
            Assert.Equal((324.0, true), (rack.Height, ReferenceEquals(rack, PickTowerHeights.Settled(rack)))); // the one of the reference drawing

            // One more level, one fewer, and the top one moved.
            Assert.Equal(new[] { 408.0, 228.0, 348.0 }, new[]
            {
                PickTowerHeights.Settled(PickTowerEditing.WithLevelAdded(rack)).Height, PickTowerHeights.Settled(PickTowerEditing.WithLevelRemoved(rack, 3)).Height,
                PickTowerHeights.Settled(PickTowerEditing.WithLevel(rack, 3, 290)).Height,
            });
            foreach (var tower in new[] { PickTowerEditing.WithLevelAdded(rack), PickTowerEditing.WithLevelRemoved(rack, 3), PickTowerEditing.WithLevel(rack, 3, 290) })
                Assert.Empty(Errors(PickTowerHeights.Settled(tower)));

            // By hand it stays whatever the levels do; emptied, it is calculated again.
            var byHand = PickTowerHeights.With(rack, 400);
            Assert.Equal((400.0, false), (byHand.Height, byHand.IsHeightCalculated));
            Assert.Equal(400, PickTowerHeights.Settled(PickTowerEditing.WithLevelRemoved(byHand, 3)).Height);
            Assert.Equal(228, PickTowerHeights.With(PickTowerEditing.WithLevelRemoved(byHand, 3), null).Height);

            // The bed counts where it ends: a Push Back of nine rises half of what the one that crosses does.
            var crossing = One(rack, new[] { 290.0 }, PickTowerCell.Empty, PickTowerCell.Crossing(18, false));
            var push = One(rack, new[] { 290.0 }, PickTowerCell.Empty, new PickTowerCell(PickTowerTestKit.PushBack(9), PickTowerBed.Empty, null));
            var none = One(rack, new[] { 290.0 }, PickTowerCell.Empty, PickTowerCell.Empty);
            Assert.Equal(new[] { 348.0, 336.0, 324.0 }, new[] { crossing, push, none }.Select(tower => PickTowerHeights.Settled(tower).Height));

            // And a tower of only the floor, or half written, has a height its headers can be made with.
            foreach (var bare in new[] { rack with { Levels = Array.Empty<double>() }, rack with { PalletDepth = 0 }, rack with { PalletHeight = double.NaN }, rack with { Levels = new[] { double.NaN } },
                         rack with { Fronts = Array.Empty<PickTowerFront>() }, rack with { Levels = new[] { 1e12 } } })
                Assert.InRange(PickTowerHeights.Settled(bare).Height, 144, PickTowerRules.MaxLength + 12);
            Assert.Equal(72, PickTowerHeights.Settled(rack with { Levels = Array.Empty<double>(), HasTunnel = false, CrossTunnels = Array.Empty<PickTowerCrossTunnel>() }).Height);
            Assert.Null(PickTowerHeights.Settled(null));
        }

        // One front with these cells, from the floor up, in the example without tunnels across.
        private static PickTowerRack One(PickTowerRack rack, double[] levels, params PickTowerCell[] cells) => rack with
        {
            Levels = levels, CrossTunnels = Array.Empty<PickTowerCrossTunnel>(), Fronts = new[] { new PickTowerFront(PickTowerFrontUse.Loaded, null, cells) },
        };

        [Fact]
        public void TheBedsRiseSoWhatIsFreeOverAndUnderThemIsMeasuredAlongThem()
        {
            // 692" of bed rise 25.23": from 310 its high end is over the posts. At 298 it still is under them.
            Assert.Equal(new[] { "Frentes 1 a 6, 8 a 20 y 22 a 34, nivel 3, su cama sube hasta 335.23\" en la parte alta y las cabeceras llegan a 324\": baja el nivel o sube la altura." },
                Errors(Example() with { Levels = new[] { 109.0, 189, 310 } }));
            Assert.Empty(PickTowerRules.Check(Example() with { Levels = new[] { 109.0, 189, 298 } }));
            // A Push Back of nine rises half of that.
            Assert.Empty(Errors(One(Example(), new[] { 310.0 }, PickTowerCell.Empty, new PickTowerCell(PickTowerTestKit.PushBack(9), PickTowerBed.Empty, null))));

            // A bed that crosses from A is highest at A, where a Push Back is lowest: of 50" between the levels, 24.77" are left. From B it is lowest there.
            PickTowerRack Over(bool loadedAtB) => One(Example() with { Height = 420 }, new[] { 110.0, 160 }, PickTowerCell.Empty, PickTowerCell.Crossing(18, loadedAtB),
                new PickTowerCell(PickTowerTestKit.PushBack(5), PickTowerBed.Empty, null));
            var tight = Assert.Single(PickTowerRules.Check(Over(loadedAtB: false)));
            Assert.Equal((false, 2, "Frente 1, nivel 2, sobre el nivel 1 quedan 24.77\" en la parte más justa y la tarima mide 48\" de alto."), (tight.IsError, tight.Level, tight.Text));
            Assert.Empty(PickTowerRules.Check(Over(loadedAtB: true)));

            // The floor counts too: what its pallets leave free, and a bed on it that the one above would cross.
            var flat = Example() with { HasTunnel = false };
            var floor = new PickTowerCell(PickTowerTestKit.Floor(3), PickTowerBed.Empty, null);
            var push = new PickTowerCell(PickTowerTestKit.PushBack(3), PickTowerBed.Empty, null);
            Assert.Equal(new[] { "Frente 1, nivel 1, sobre el piso quedan 40\" en la parte más justa y la tarima mide 48\" de alto." }, Warnings(One(flat, new[] { 40.0 }, floor, push)));
            Assert.Empty(PickTowerRules.Check(One(flat, new[] { 48.0 }, floor, push)));
            Assert.Equal(new[] { "Frente 1, nivel 1, se encima con lo que lleva el piso." }, Errors(One(flat, new[] { 2.0 }, push, push)));
            // Two levels up with an empty one between them, and the two sides, which are never one over the other.
            Assert.Equal(new[] { "Frente 1, nivel 2, sobre el piso quedan 40\" en la parte más justa y la tarima mide 48\" de alto." }, Warnings(One(flat, new[] { 20.0, 40 }, floor, PickTowerCell.Empty, push)));
            Assert.Empty(PickTowerRules.Check(One(flat, new[] { 20.0 }, floor, new PickTowerCell(PickTowerBed.Empty, PickTowerTestKit.PushBack(3), null))));
        }

        // While a load is corrected the page shows the rest of the tower: only what the rules refuse is left out, and what is left passes them.
        [Fact]
        public void WhatDoesNotFitIsLeftOutOfWhatIsShown()
        {
            PickTowerRack Shown(PickTowerRack rack)
            {
                Assert.NotEmpty(Errors(rack));
                var shown = PickTowerRules.WithoutWhatDoesNotFit(rack);
                Assert.Empty(Errors(shown));
                Assert.Equal(rack with { Fronts = shown.Fronts }, shown);
                return shown;
            }

            var example = Example();
            Assert.Same(example, PickTowerRules.WithoutWhatDoesNotFit(example));

            // One side of a cell: the other one and the rest of the levels stay.
            var one = Shown(PickTowerEditing.WithPallets(Example(), new[] { Key(4, 1) }, 40));
            Assert.Equal(new PickTowerCell(PickTowerBed.Empty, PickTowerTestKit.PushBack(9), null), one.FrontAt(4).At(1));
            Assert.Equal(Example().Fronts.Where((_, i) => i != 3), one.Fronts.Where((_, i) => i != 3));

            // The two sides that meet, and a level over the headers: the whole cell. An aisle carries nothing, so what it has written stays.
            Assert.Equal(PickTowerCell.Empty, Shown(PickTowerEditing.WithPallets(Example(), new[] { Key(4, 1) }, 10)).FrontAt(4).At(1));
            Assert.All(Shown(Example() with { Levels = new[] { 100.0, 180, 310 } }).Fronts, front => Assert.Equal((front.Use == PickTowerFrontUse.Loaded, false), (front.At(3).IsEmpty, front.At(2).IsEmpty)));

            // A narrower tunnel, or none: the beds of nine and of eighteen do not fit any more, the pallets of the floor do.
            foreach (var rack in new[] { Example() with { TunnelWidth = 140 }, Example() with { HasTunnel = false } })
                Assert.Equal((true, true, true, false), (Shown(rack).FrontAt(1).At(1).IsEmpty, Shown(rack).FrontAt(1).At(2).IsEmpty, Shown(rack).FrontAt(1).At(3).IsEmpty, Shown(rack).FrontAt(1).At(0).IsEmpty));

            // Nothing to show when it is the tower itself that is wrong.
            foreach (var rack in new[] { Example() with { Height = 0 }, Example() with { Levels = new[] { 100.0, 90, 260 } }, Example() with { Fronts = Array.Empty<PickTowerFront>() }, null })
                Assert.Null(PickTowerRules.WithoutWhatDoesNotFit(rack));
        }

        [Fact]
        public void ABedThatDoesNotFitIsSaidOnceWithItsFronts()
        {
            var cells = new[] { Key(1, 0), Key(2, 0), Key(3, 0), Key(5, 0) };
            var rack = PickTowerEditing.WithPallets(PickTowerEditing.WithLoad(Example(), cells, PickTowerLoad.Dynamic), cells, 6);
            var issue = Assert.Single(PickTowerRules.Check(rack));
            Assert.Equal((true, 0, "Frentes 1 a 3 y 5, piso, lado A: 6 tarimas de 38\" miden 228\" y hay 200\" antes del túnel."), (issue.IsError, issue.Level, issue.Text));

            // The beds of the two sides meet in the middle: 10 pallets deep from A and 9 from B do not fit in 692".
            var met = PickTowerEditing.WithPallets(Example(), new[] { Key(4, 1) }, 10);
            Assert.Equal(new[] { "Frente 4, nivel 1, las camas de los dos lados se enciman: la de A mide 395\", la de B 346\" y la torre 692\"." }, Errors(met));

            // One header before the tunnel: the pallet would fit, what is missing is the second post of the bed.
            Assert.Equal(new[] { "Frente 1, piso, lado A: antes del túnel solo hay una cabecera, y una cama ocupa al menos una cabecera y un separador." },
                Errors(One(Example() with { HeadersA = 1 }, Array.Empty<double>(), new PickTowerCell(PickTowerTestKit.Dynamic(1), PickTowerBed.Empty, null))));

            Assert.Equal(new[] { "Frente 1, nivel 3, 19 tarimas de 38\" miden 722\" y la torre tiene 692\" de fondo." }, Errors(With(Example(), 1, 3, PickTowerCell.Crossing(19, false))));
            Assert.Equal(new[] { "Frente 1, piso, el dinámico de lado a lado va en los niveles de arriba, no en el piso." }, Errors(With(Example(), 1, 0, PickTowerCell.Crossing(5, false))));
            Assert.Equal(new[] { "Frente 1, nivel 1, lado A: «Picking a piso» solo va en el piso." },
                Errors(With(Example(), 1, 1, new PickTowerCell(PickTowerTestKit.Floor(2), PickTowerBed.Empty, null))));
            Assert.Equal(new[] { "Frente 1, nivel 1, lado A: pon de 1 a 60 tarimas de fondo." },
                Errors(With(Example(), 1, 1, new PickTowerCell(PickTowerTestKit.PushBack(0), PickTowerBed.Empty, null))));
            Assert.Equal(new[] { "Frente 1, nivel 1, el dinámico de lado a lado pasaría por el túnel: sube el nivel a 86.6\" o más." },
                Errors(With(PickTowerEditing.WithLoad(Example() with { Levels = new[] { 80.0, 180, 260 } }, Enumerable.Range(1, 34).SelectMany(f => new[] { Key(f, 1), Key(f, 1, PickTowerSide.B) }),
                    PickTowerLoad.Nothing), 1, 1, PickTowerCell.Crossing(5, false))));
        }

        // ------------------------------------------------------------------ the changes of the page: fronts and levels

        [Fact]
        public void TheFrontsTakenAwayComeBackAndTheNewOnesAreLikeTheLastLoadedOne()
        {
            var rack = PickTowerEditing.WithUse(Example(), new[] { 34 }, PickTowerFrontUse.Aisle);
            var three = PickTowerEditing.WithFrontCount(rack, 3);
            Assert.Equal(rack.Fronts.Take(3), three.Fronts);

            var back = PickTowerEditing.WithFrontCount(three, 34, rack.Fronts.Skip(3).ToArray());
            Assert.Equal(rack.Fronts, back.Fronts);

            var more = PickTowerEditing.WithFrontCount(rack, 36);
            Assert.Equal(rack.Fronts[32], more.Fronts[35]); // 33, the last one with pallets; 34 is an aisle

            // A front kept from a tower with fewer levels gets its cells, empty.
            var lower = PickTowerEditing.WithLevelRemoved(rack, 3);
            var cells = PickTowerEditing.WithFrontCount(three, 4, lower.Fronts.Skip(3).ToArray()).Fronts[3].Cells;
            Assert.Equal((4, true), (cells.Count, cells[3].IsEmpty));
        }

        [Fact]
        public void ALevelAddedIsLikeTheTopOneAndALevelTakenAwayTakesItsCells()
        {
            var more = PickTowerEditing.WithLevelAdded(Example());
            Assert.Equal(new[] { 109.0, 189, 269, 349 }, more.Levels); // as far from the last one as that one from the one below
            Assert.All(more.Fronts, front => Assert.Equal((5, front.At(3)), (front.Cells.Count, front.At(4))));

            var less = PickTowerEditing.WithLevelRemoved(Example(), 2);
            Assert.Equal(new[] { 109.0, 269 }, less.Levels);
            Assert.All(less.Fronts.Zip(Example().Fronts), pair => Assert.Equal(new[] { pair.Second.At(0), pair.Second.At(1), pair.Second.At(3) }, pair.First.Cells));
            Assert.Same(less, PickTowerEditing.WithLevelRemoved(less, 0)); // the floor stays
            Assert.Equal(new[] { 109.0, 175, 269 }, PickTowerEditing.WithLevel(Example(), 2, 175).Levels);

            // The first level of a tower that only has the floor goes over the tunnel, and is empty: the pallets of the floor do not go up.
            var floor = Example() with { Levels = Array.Empty<double>(), Fronts = Example().Fronts.Select(front => front with { Cells = front.Cells.Take(1).ToArray() }).ToArray() };
            var first = PickTowerEditing.WithLevelAdded(floor);
            Assert.Equal(new[] { 107.6 }, first.Levels);
            Assert.All(first.Fronts, front => Assert.True(front.At(1).IsEmpty));
        }

        // ------------------------------------------------------------------ the cells

        [Fact]
        public void ALoadGoesWithThePalletsThatFitAndOnlyWhereItCan()
        {
            var cells = Enumerable.Range(0, 4).Select(level => Key(3, level)).ToArray();

            // Over the tunnel, up to the middle of the tower; on the floor, up to the tunnel. A cell that crossed the tower changes on its two sides.
            var dynamic = PickTowerEditing.WithLoad(Example(), cells, PickTowerLoad.Dynamic).FrontAt(3);
            Assert.Equal(new[] { 5, 9, 9, 9 }, Enumerable.Range(0, 4).Select(level => dynamic.At(level).A.Pallets).ToArray());
            Assert.Equal((PickTowerTestKit.Floor(5), PickTowerTestKit.PushBack(9), PickTowerTestKit.Dynamic(9)), (dynamic.At(0).B, dynamic.At(1).B, dynamic.At(3).B));
            Assert.Null(dynamic.At(3).Through);

            // «Dinámico de lado a lado» takes the two sides of the levels over the floor; the floor stays as it was.
            var through = PickTowerEditing.WithLoad(Example(), cells, PickTowerLoad.Through);
            Assert.Equal(new[] { Example().FrontAt(3).At(0) }.Concat(Enumerable.Repeat(PickTowerCell.Crossing(18, false), 3)), through.FrontAt(3).Cells);
            Assert.Equal(Example().FrontAt(4), through.FrontAt(4));

            var floor = PickTowerEditing.WithLoad(Example(), cells.Append(Key(2, 0)), PickTowerLoad.Floor);
            Assert.Equal((PickTowerTestKit.Floor(5), PickTowerTestKit.PushBack(9)), (floor.FrontAt(2).At(0).A, floor.FrontAt(3).At(1).A));

            var nothing = PickTowerEditing.WithLoad(Example(), new[] { Key(3, 1), Key(3, 3) }, PickTowerLoad.Nothing).FrontAt(3);
            Assert.Equal((PickTowerBed.Empty, PickTowerTestKit.PushBack(9), true), (nothing.At(1).A, nothing.At(1).B, nothing.At(3).IsEmpty));

            // The load a cell already has keeps its pallets; both sides at once give the same on both.
            var three = PickTowerEditing.WithPallets(Example(), new[] { Key(3, 1) }, 3);
            Assert.Equal(3, PickTowerEditing.WithLoad(three, new[] { Key(3, 1) }, PickTowerLoad.PushBack).FrontAt(3).At(1).A.Pallets);
            var both = PickTowerEditing.WithLoad(Example(), new[] { Key(3, 3), Key(3, 3, PickTowerSide.B) }, PickTowerLoad.PushBack).FrontAt(3).At(3);
            Assert.Equal(new PickTowerCell(PickTowerTestKit.PushBack(9), PickTowerTestKit.PushBack(9), null), both);

            // Whatever the page gives fits: no change of load leaves the tower with an error.
            foreach (var load in Enum.GetValues<PickTowerLoad>())
            {
                var all = Enumerable.Range(1, 34).SelectMany(front => Enumerable.Range(0, 4).SelectMany(level => new[] { Key(front, level), Key(front, level, PickTowerSide.B) }));
                Assert.Empty(Errors(PickTowerEditing.WithLoad(Example(), all, load)));
            }
        }

        [Fact]
        public void ThePalletsAndTheWayChangeOnlyWhatCarriesThem()
        {
            var cells = new[] { Key(2, 0), Key(2, 1), Key(2, 3) };
            var pallets = PickTowerEditing.WithPallets(Example(), cells, 4).FrontAt(2);
            Assert.Equal((true, 4, 9, 4), (pallets.At(0).IsEmpty, pallets.At(1).A.Pallets, pallets.At(1).B.Pallets, pallets.At(3).Through.Pallets));

            var way = PickTowerEditing.WithDirection(Example(), cells, true).FrontAt(2);
            Assert.Equal((true, Example().FrontAt(2).At(1)), (way.At(3).Through.LoadedAtB, way.At(1)));

            Assert.Equal((PickTowerLoad.Nothing, PickTowerLoad.PushBack, PickTowerLoad.Through, 18),
                (PickTowerEditing.LoadOf(Example(), cells[0]), PickTowerEditing.LoadOf(Example(), cells[1]), PickTowerEditing.LoadOf(Example(), cells[2]), PickTowerEditing.PalletsOf(Example(), cells[2])));
            var one = Example();
            Assert.Same(one, PickTowerEditing.WithPallets(one, new[] { Key(99, 0), Key(1, 9) }, 4)); // a cell the tower does not have
        }

        // ------------------------------------------------------------------ «Avanzado»

        [Fact]
        public void TheDepthOfOnePieceChangesAloneOrOnBothSides()
        {
            var one = PickTowerEditing.WithModuleDepth(Example(), 0, 48, both: false);
            Assert.Equal(new double[] { 48, 40, 40, 40, 40, 49, 48, 49, 49, 48, 49, 40, 40, 40, 40, 40 }, Depths(one));
            Assert.Equal(700, PickTowerLayout.Of(one).TotalDepth);
            Assert.True(PickTowerLayout.Of(one).Modules[0].IsOwn);
            Assert.Equal(40, PickTowerLayout.Of(one).Modules[0].Calculated);

            var both = PickTowerEditing.WithModuleDepth(Example(), 1, 24, both: true);
            Assert.Equal(new double[] { 40, 24, 40, 40, 40, 49, 48, 49, 49, 48, 49, 40, 40, 40, 24, 40 }, Depths(both));

            // Over the tunnel it changes its real width; the field the calculated ones come from stays.
            var over = PickTowerEditing.WithModuleDepth(Example(), 5, 60, both: true);
            Assert.Equal((314.0, 292.0), (PickTowerLayout.Of(over).TunnelWidth, over.TunnelWidth));
            Assert.Equal(60, PickTowerLayout.Of(over).Modules[10].Depth);

            // Emptied, or written as the calculated one, it is the calculated one again.
            Assert.Empty(PickTowerEditing.WithModuleDepth(both, 1, null, both: true).ModuleDepths);
            Assert.Equal(new[] { new PickTowerModuleDepth(14, 24) }, PickTowerEditing.WithModuleDepth(both, 1, 40, both: false).ModuleDepths);
            Assert.Same(both, PickTowerEditing.WithModuleDepth(both, 16, 24, both: true));

            // The beds follow: with 60" separators beside the tunnel, 9 pallets still end at the same post, further away.
            Assert.Equal(357, PickTowerLayout.Of(over).ReachOf(1, 1, PickTowerSide.A, PickTowerTestKit.PushBack(9)).Length);
            Assert.Empty(Errors(over));
            Assert.Equal(new[] { "Separador 1: mide 4\"; el mínimo es 5\"." }, Errors(PickTowerEditing.WithModuleDepth(Example(), 1, 4, both: false)));
            Assert.Equal(new[] { "Avanzado: hay un fondo de una pieza que la torre ya no tiene." }, Errors(Example() with { ModuleDepths = new[] { new PickTowerModuleDepth(16, 48) } }));
        }

        [Fact]
        public void TheTwoSidesPairPieceByPieceAlsoWithAnotherNumberOfHeaders()
        {
            var even = PickTowerLayout.Of(Example()).Modules;
            Assert.Equal(Enumerable.Range(0, 16).Select(index => (int?)(15 - index)), even.Select(module => PickTowerEditing.MirrorOf(even, module.Index)));

            // Two headers on A (0 to 2) and three on B (9 to 13): the pieces pair from each face, the tunnel inside itself, and the extra ones alone.
            var odd = PickTowerLayout.Of(Example() with { HeadersA = 2 }).Modules;
            Assert.Equal(new int?[] { 13, 12, 11, 8, 7, 6, 5, 4, 3, null, null, 2, 1, 0 }, odd.Select(module => PickTowerEditing.MirrorOf(odd, module.Index)));

            var joined = PickTowerLayout.Of(Example() with { HasTunnel = false }).Modules;
            Assert.Null(PickTowerEditing.MirrorOf(joined, 5)); // the middle separator is its own pair
        }

        [Fact]
        public void TheDepthsWrittenStayWithTheirPieceWhenHeadersAreAddedOrTakenAway()
        {
            var rack = PickTowerEditing.WithModuleDepth(PickTowerEditing.WithModuleDepth(Example(), 0, 48, both: true), 6, 52, both: true);

            var more = PickTowerEditing.WithStructure(rack, old => old with { HeadersA = 4 });
            Assert.Equal(new double[] { 48, 40, 40, 40, 40, 40, 40, 49, 52, 49, 49, 52, 49, 40, 40, 40, 40, 48 }, Depths(more));
            var fewer = PickTowerEditing.WithStructure(rack, old => old with { HeadersB = 1 });
            Assert.Equal(new double[] { 48, 40, 40, 40, 40, 49, 52, 49, 49, 52, 49, 48 }, Depths(fewer));

            // The third separator is gone with the third header; the first one stays.
            var separators = PickTowerEditing.WithModuleDepth(PickTowerEditing.WithModuleDepth(Example(), 1, 24, both: false), 3, 30, both: false);
            Assert.Equal(new[] { new PickTowerModuleDepth(1, 24) }, PickTowerEditing.WithStructure(separators, old => old with { HeadersA = 2 }).ModuleDepths);

            // Without the tunnel, what was written over it goes; the rest stays.
            Assert.Equal(new[] { 0, 10 }, PickTowerEditing.WithTunnel(rack, false).ModuleDepths.Select(depth => depth.Index));
        }

        [Fact]
        public void AFieldOfTheHeadersOrOfTheTunnelTakesAwayTheDepthsItCalculates()
        {
            var rack = PickTowerEditing.WithModuleDepth(Example(), 0, 48, both: true);   // a header
            rack = PickTowerEditing.WithModuleDepth(rack, 1, 24, both: true);            // a separator
            rack = PickTowerEditing.WithModuleDepth(rack, 5, 60, both: true);            // over the tunnel

            var headers = PickTowerEditing.WithHeaderDepth(rack, 44);
            Assert.Equal(new double[] { 44, 24, 44, 40, 44, 60, 48, 49, 49, 48, 60, 44, 40, 44, 24, 44 }, Depths(headers));
            var separators = PickTowerEditing.WithSeparatorDepth(rack, 30);
            Assert.Equal(new double[] { 48, 30, 40, 30, 40, 60, 48, 49, 49, 48, 60, 40, 30, 40, 30, 48 }, Depths(separators));

            // The width of the tunnel written is the real one; the depth of its headers keeps it as it is now (314).
            var width = PickTowerEditing.WithTunnelWidth(rack, 300);
            Assert.Equal((300.0, 48.0, 24.0), (PickTowerLayout.Of(width).TunnelWidth, Depths(width)[0], Depths(width)[1]));
            var upper = PickTowerEditing.WithUpperHeaderDepth(rack, 50);
            Assert.Equal((314.0, 50.0, 53.5), (PickTowerLayout.Of(upper).TunnelWidth, Depths(upper)[6], Depths(upper)[5]));
        }

        // ------------------------------------------------------------------ the tunnels

        [Fact]
        public void ATunnelTheTowerNeverHadTakesTheMeasuresOfTheExample()
        {
            var bare = Example() with { HasTunnel = false, TunnelWidth = 0, TunnelClear = 0, UpperHeaderDepth = 0, CrossTunnels = Array.Empty<PickTowerCrossTunnel>() };
            var tunnel = PickTowerEditing.WithTunnel(bare, true);
            Assert.Equal((true, 292.0, 86.6, 48.0), (tunnel.HasTunnel, tunnel.TunnelWidth, tunnel.TunnelClear, tunnel.UpperHeaderDepth));
            Assert.Equal(200, PickTowerEditing.WithTunnel(bare with { TunnelWidth = 200 }, true).TunnelWidth);
            Assert.Equal(86.6, PickTowerEditing.WithTunnelAcrossAdded(bare).TunnelClear);
        }

        [Fact]
        public void ATunnelAcrossIsAddedInTheFirstRoomOfSideB()
        {
            var added = PickTowerEditing.WithTunnelAcrossAdded(Example());
            Assert.Equal(new PickTowerCrossTunnel(PickTowerSide.B, 1, 5), added.CrossTunnels[2]);
            Assert.Equal(new PickTowerCrossTunnel(PickTowerSide.B, 14, 18), PickTowerEditing.WithTunnelAcrossAdded(added).CrossTunnels[3]);

            var changed = PickTowerEditing.WithTunnelAcross(added, 2, new PickTowerCrossTunnel(PickTowerSide.A, 2, 3));
            Assert.Equal(new PickTowerCrossTunnel(PickTowerSide.A, 2, 3), changed.CrossTunnels[2]);
            Assert.Equal(Example().CrossTunnels, PickTowerEditing.WithTunnelAcrossRemoved(changed, 2).CrossTunnels);
        }

        [Fact]
        public void TheFrontsAreSaidInRuns()
        {
            Assert.Equal(new[] { "Ningún frente", "Frente 3", "Frentes 1 y 2", "Frentes 1 a 3", "Frentes 1, 3 y 8 a 12" },
                new IReadOnlyList<int>[] { Array.Empty<int>(), new[] { 3 }, new[] { 2, 1 }, new[] { 1, 2, 3 }, new[] { 12, 11, 10, 9, 8, 3, 1 } }
                    .Select(PickTowerRules.FrontsText).ToArray());
        }
    }
}
