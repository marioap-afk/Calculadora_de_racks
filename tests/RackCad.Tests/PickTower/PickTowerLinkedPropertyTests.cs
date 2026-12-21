using System;
using System.Collections.Generic;
using System.Linq;
using RackCad.Application.Persistence;
using RackCad.Application.ProjectVariables;
using RackCad.Application.Systems.PickTower;
using RackCad.Application.Systems.Selective;
using RackCad.Application.Systems.Shared;
using RackCad.Application.VentanaRackCad;
using RackCad.Application.Workspace;
using RackCad.Domain.RackFrames;
using RackCad.Domain.Systems.PickTower;
using RackCad.Domain.Systems.Shared;
using Xunit;
using static RackCad.Tests.PostPeralteCommitFixture;

namespace RackCad.Tests
{
    /// <summary>
    /// I-79 (Lote 8, ADR-0079): the fields of a picking tower governed by variables, as in the other systems: what each variable gives, what the
    /// tower does not take, where the links go when a level leaves, and the tower inside the drawing.
    /// </summary>
    public class PickTowerLinkedPropertyTests
    {
        private const string N = Y;
        private const string RackA = G9ContractTestSupport.RackA;
        private const string RackB = G9ContractTestSupport.RackB;

        /// <summary>The example, with the second front crossed by one bed and the third with a width of its own.</summary>
        private static PickTowerRack Tower()
        {
            var rack = PickTowerExample.Create();
            rack = PickTowerEditing.WithLoad(rack, new[] { new PickTowerCellKey(1, 3, PickTowerSide.A) }, PickTowerLoad.Through);
            return PickTowerHeights.Settled(rack);
        }

        private static PickTowerDraftEditor Draft(PickTowerRack rack = null) => new PickTowerDraftEditor(rack ?? Tower());

        private static LinkedPropertyEditState To(string variable)
        {
            Assert.True(VariableId.TryParse(variable, out var id));
            return LinkedPropertyEditState.Reference(1.0, id);
        }

        /// <summary>What the window does: it asks whether the field takes the link and, when it does, puts it; null, or why not.</summary>
        private static string TryLink(PickTowerDraftEditor draft, string variable, double value, PropertyId property)
            => draft.RefusalOf(new[] { property }, To(variable), value) ?? draft.Run(() => draft.SetSource(new[] { property }, To(variable), value, "V"));

        private static PickTowerDraftEditor Link(PickTowerDraftEditor draft, string variable, double value, PropertyId property)
        {
            Assert.Null(TryLink(draft, variable, value, property));
            Assert.True(draft.IsLinked(property));
            return draft;
        }

        private static string Write(PickTowerDraftEditor draft, double value, PropertyId property)
            => draft.RefusalOf(new[] { property }, LinkedPropertyEditState.Literal(value), value)
               ?? draft.Run(() => draft.SetSource(new[] { property }, LinkedPropertyEditState.Literal(value), value));

        private static ProjectVariablesDocument Lengths(double x) => G9ContractTestSupport.Registry(G9ContractTestSupport.Literal(X, "V", x));

        private static ProjectVariablesDocument Numbers(double x) => G9ContractTestSupport.Registry(LinkedNumberTests.NumberJson(X, "V", x));

        private static ProjectVariablesDocument YesNo(bool x) => G9ContractTestSupport.Registry(LinkedYesNoTests.YesNoJson(X, "V", x));

        private static ProjectVariablesDocument Choice(VariableType type, string text) => G9ContractTestSupport.Registry(LinkedChoiceTests.ChoiceJson(X, "V", type, text));

        private static EffectiveDesignResult<PickTowerRack> Resolve(PickTowerRack rack, ProjectVariablesDocument register)
            => PickTowerEffectiveDesign.Resolve(rack, ProjectVariablesReadResult.Readable(register), PickTowerTestKit.Catalog);

        private static string Json(PickTowerRack rack) => PickTowerDesign.JsonOf(rack);

        private static PickTowerRack RoundTrip(PickTowerRack rack) => PickTowerDesign.Read(Json(rack)).PickTower;

        private static PropertyId Elevation(int level) => SelectivePlace.TowerLevel(level).Of(PickTowerLinkedProperties.Elevation);

        private static PropertyId Width(int front) => SelectivePlace.DynamicFront(front - 1).Of(PickTowerLinkedProperties.OwnWidth);

        private static PropertyId Pallets(int front, int level, PickTowerSide side = PickTowerSide.A)
            => SelectivePlace.TowerCell(front, level, (int)side).Of(PickTowerLinkedProperties.Pallets);

        private static PropertyId Own(int line, PickTowerHeaderZone zone, int number)
            => PickTowerLinkedProperties.PlaceOf(new PickTowerHeaderKey(line, zone, number)).Of(PickTowerLinkedProperties.OwnHeight);

        private static PropertyId Through(int front, int level) => SelectivePlace.TowerBed(front, level).Of(PickTowerLinkedProperties.ThroughPallets);

        // ------------------------------------------------------------------ the fields

        [Fact]
        public void TheCatalogueHasTheFieldsOfThePage()
        {
            var rows = PickTowerLinkedProperties.Catalogue;
            Assert.Equal(new[]
            {
                "picktower.fronts", "picktower.frontWidth", "picktower.palletFront", "picktower.palletDepth", "picktower.palletHeight", "picktower.drawPallets",
                "picktower.headerType", "picktower.headersA", "picktower.headersB", "picktower.headerDepth", "picktower.separatorDepth", "picktower.height",
                "picktower.hasTunnel", "picktower.tunnelWidth", "picktower.tunnelClear", "picktower.tunnelBeam", "picktower.crossTunnelBeam", "picktower.upperHeaderDepth",
                "picktower.level.elevation", "picktower.front.width", "picktower.cell.pallets", "picktower.through.pallets",
                "picktower.header.height", "picktower.floors.has", "picktower.level.floor", "picktower.floors.peralte", "picktower.floors.joists", "picktower.floors.rails",
                "picktower.floors.railHeight", "picktower.post", "picktower.reinforced", "picktower.dimensions", "picktower.dimensionsFrontal",
                "picktower.dimensionsLateral", "picktower.dimensionsPlanta", "picktower.safety.botaVariante", "picktower.safety.botaLado", "picktower.safetyPost.botaLado", "picktower.safety.lateralVariante",
                "picktower.safetyPost.lateralLado", "picktower.safety.desviadorVariante", "picktower.safety.desviadorLado", "picktower.safety.desviadorLongitud",
                "picktower.safety.desviadorPrimerNivel", "picktower.safetyPostLevel.desviador", "picktower.safetyPost.defensaA", "picktower.safetyPost.defensaB",
                "picktower.cell.guia",
            }, rows.Select(row => row.PropertyId.Value)); // FROZEN: they are the tokens the links are stored under
            Assert.All(rows, row => Assert.Equal(row.Text.Title, SelectiveLinkedPropertyLabels.Title(row.PropertyId)));
            Assert.Equal(rows.Count, rows.Select(row => row.Text.Order).Distinct().Count());
            Assert.True(rows.Min(row => row.Text.Order) > SystemTemplateLinkedProperties.Catalogue.Max(row => row.Text.Order));

            // The tokens of a place, and how the texts name it.
            Assert.Equal(("picktower.level.elevation@2", "Elevación del nivel 2"), Named(Elevation(2)));
            Assert.Equal(("picktower.front.width@3", "Largo de larguero de F3"), Named(Width(3)));
            Assert.Equal(("picktower.cell.pallets@1.1.2", "Tarimas de fondo de F1 · piso del lado B"), Named(Pallets(1, 0, PickTowerSide.B)));
            Assert.Equal(("picktower.through.pallets@1.4", "Tarimas del dinámico de lado a lado de F1 · N3"), Named(Through(1, 3)));
            Assert.Equal(("picktower.header.height@8.2.2", "Altura de la cabecera de P8 · cabecera 2 desde el lado B"), Named(Own(7, PickTowerHeaderZone.B, 2)));
            Assert.Equal(("picktower.level.floor@1", "Elevación del piso del pasillo del nivel 1"), Named(SelectivePlace.TowerLevel(1).Of(PickTowerLinkedProperties.FloorElevation)));
            static (string, string) Named(PropertyId property)
            {
                Assert.True(PickTowerLinkedProperties.TryGet(property, out var row));
                Assert.Equal(property, row.PropertyId);
                return (property.Value, row.Text.Title);
            }

            // Only the canonical form: a tower has two sides, and a field of the tower has no place.
            Assert.False(PickTowerLinkedProperties.TryGet(PropertyId.Parse("picktower.cell.pallets@1.1.3"), out _));
            Assert.False(PickTowerLinkedProperties.TryGet(PropertyId.Parse("picktower.cell.pallets@1.1"), out _));
            Assert.False(PickTowerLinkedProperties.TryGet(PropertyId.Parse("picktower.height@1"), out _));
            Assert.False(PickTowerLinkedProperties.TryGet(PickTowerLinkedProperties.Elevation, out _));
        }

        public static IEnumerable<object[]> Fields()
        {
            var cases = new (PropertyId Property, ProjectVariablesDocument Register, Func<PickTowerRack, object> Read, object Given)[]
            {
                (PickTowerLinkedProperties.Fronts, Numbers(40), rack => rack.Fronts.Count, 40),
                (PickTowerLinkedProperties.FrontWidth, Lengths(51.5), rack => (rack.FrontWidth, rack.IsFrontWidthCalculated), (51.5, false)),
                (PickTowerLinkedProperties.PalletFront, Lengths(41), rack => rack.PalletFront, 41.0),
                (PickTowerLinkedProperties.PalletDepth, Lengths(37), rack => rack.PalletDepth, 37.0),
                (PickTowerLinkedProperties.PalletHeight, Lengths(45), rack => rack.PalletHeight, 45.0),
                (PickTowerLinkedProperties.DrawPallets, YesNo(false), rack => rack.DrawPallets, false),
                (PickTowerLinkedProperties.HeaderType, Choice(VariableType.ChoiceHeaderType, "Formed"), rack => rack.Construction, FrameConstruction.Formed),
                (PickTowerLinkedProperties.HeadersA, Numbers(4), rack => rack.HeadersA, 4),
                (PickTowerLinkedProperties.HeadersB, Numbers(5), rack => rack.HeadersB, 5),
                (PickTowerLinkedProperties.HeaderDepth, Lengths(42), rack => rack.HeaderDepth, 42.0),
                (PickTowerLinkedProperties.SeparatorDepth, Lengths(42), rack => rack.SeparatorDepth, 42.0),
                (PickTowerLinkedProperties.Height, Lengths(400), rack => (rack.Height, rack.IsHeightCalculated), (400.0, false)),
                (PickTowerLinkedProperties.HasTunnel, YesNo(false), rack => rack.HasTunnel, false),
                (PickTowerLinkedProperties.TunnelWidth, Lengths(300), rack => (rack.TunnelWidth, Math.Round(PickTowerLayout.Of(rack).TunnelWidth, 6)), (300.0, 300.0)),
                (PickTowerLinkedProperties.TunnelClear, Lengths(85), rack => rack.TunnelClear, 85.0),
                (PickTowerLinkedProperties.TunnelBeam, Lengths(0), rack => rack.TunnelBeam, 0.0),
                (PickTowerLinkedProperties.CrossTunnelBeam, Lengths(16), rack => rack.CrossTunnelBeam, 16.0),
                (PickTowerLinkedProperties.UpperHeaderDepth, Lengths(44), rack => rack.UpperHeaderDepth, 44.0),
                (Elevation(3), Lengths(300), rack => rack.Levels[2], 300.0),
                (Width(2), Lengths(96), rack => rack.Fronts[1].Width, 96.0),
                (Pallets(1, 1), Numbers(4), rack => rack.Fronts[0].At(1).A.Pallets, 4),
                (Through(1, 3), Numbers(7), rack => rack.Fronts[0].At(3).Through.Pallets, 7),
                (Own(7, PickTowerHeaderZone.B, 2), Lengths(372), rack => string.Join(";", rack.HeaderHeights.Select(own => (own.Header.Line, own.Header.Zone, own.Header.Number, own.Height))), "(7, B, 2, 372)"),
                (PickTowerLinkedProperties.HasFloors, YesNo(false), rack => rack.Floors.IsOn, false),
                (SelectivePlace.TowerLevel(2).Of(PickTowerLinkedProperties.FloorElevation), Lengths(195), rack => (rack.Floors.ElevationAt(1), rack.Floors.ElevationAt(2)), ((double?)null, (double?)195)),
                (PickTowerLinkedProperties.FloorPeralte, Lengths(5), rack => rack.Floors.BeamPeralte, 5.0),
                (PickTowerLinkedProperties.FloorJoists, Numbers(0), rack => rack.Floors.Joists, 0),
                (PickTowerLinkedProperties.FloorRails, Numbers(2), rack => rack.Floors.Rails, 2),
                (PickTowerLinkedProperties.FloorRailHeight, Lengths(42), rack => rack.Floors.RailHeight, 42.0),
                (PickTowerLinkedProperties.Reinforced, YesNo(false), rack => rack.DerivedPostReinforced, false), // Lote 15, after the post (in its own test)
                (PickTowerLinkedProperties.Dimensions, Choice(VariableType.ChoiceDimensions, "Detailed"), rack => rack.Dimensions, DimensionDetail.Detailed),
                (PickTowerLinkedProperties.DimensionsFrontal, YesNo(false), rack => DimensionViewPolicy.Shows(rack.DimensionViews, DimensionViewKind.Frontal), false),
                (PickTowerLinkedProperties.DimensionsLateral, YesNo(false), rack => DimensionViewPolicy.Shows(rack.DimensionViews, DimensionViewKind.Lateral), false),
                (PickTowerLinkedProperties.DimensionsPlanta, YesNo(false), rack => DimensionViewPolicy.Shows(rack.DimensionViews, DimensionViewKind.Planta), false),
            };
            Assert.Equal(PickTowerLinkedProperties.All.Where(measure => PickTowerSafetyProperties.FamilyOf(measure) == null && measure != PickTowerLinkedProperties.Post), // those, in PickTowerSafetyLinkTests; the post, in its own
                cases.Select(item => SelectivePlace.BaseOf(item.Property)));
            return cases.Select(item => new object[] { item.Property.Value, item.Register, item.Read, item.Given });
        }

        [Fact]
        public void EveryFieldTakesWhatItsVariableGivesAndKeepsItInTheDrawing()
        {
            foreach (var item in Fields())
            {
                var (property, register, read, given) = (PropertyId.Parse((string)item[0]), (ProjectVariablesDocument)item[1], (Func<PickTowerRack, object>)item[2], item[3]);

                // The link is stored beside the number of before, and on reading the drawing the field takes what the variable gives now. Without the
                // tunnel the tower is less deep, so there its beds carry fewer pallets.
                PickTowerDraftEditor Start()
                {
                    var start = Draft();
                    if (property == PickTowerLinkedProperties.HasTunnel)
                        foreach (var (level, pallets) in new[] { (1, 2), (2, 2), (3, 10) })
                            Assert.Null(start.Change(rack => PickTowerEditing.WithPallets(rack,
                                from front in Enumerable.Range(1, rack.Fronts.Count) from side in new[] { PickTowerSide.A, PickTowerSide.B } select new PickTowerCellKey(front, level, side), pallets)));
                    return start;
                }

                var draft = Start();
                var before = read(draft.Rack);
                var now = draft.ValueOf(property).GetValueOrDefault();
                Link(draft, X, property == PickTowerLinkedProperties.Height ? draft.Rack.Height
                    : SelectivePlace.BaseOf(property) == PickTowerLinkedProperties.OwnHeight ? 348 : SelectivePlace.BaseOf(property) == PickTowerLinkedProperties.FloorElevation ? 185
                    : now == 0.0 && property != PickTowerLinkedProperties.TunnelBeam ? 48.0 : now, property);
                var stored = RoundTrip(draft.Rack);
                Assert.Equal(new[] { property.Value }, stored.ValueLinks.Keys);

                var result = Resolve(stored, register);
                Assert.True(result.IsSuccess, property.Value + ": " + result.Error);
                Assert.Equal(new[] { property }, result.Moved);
                Assert.Equal(given, read(result.Design));
                Assert.Equal(stored.ValueLinks, result.Design.ValueLinks);
                Assert.NotEqual(given, before);
                Assert.NotEqual(given, read(stored)); // what was read is not touched
                Assert.Equal("V", result.Variables[property]);

                // And on the draft, the same.
                var other = Start();
                Link(other, X, result.Design is { } design && PickTowerLinkedProperties.TryGet(property, out var row) ? row.Read(design) : 0.0, property);
                Assert.Equal(given, read(other.Rack));
            }
        }

        [Fact]
        public void ThePostTakesTheOneOfItsVariableOnlyInAFormedCabecera()
        {
            // Lote 11: the catalog has one formed post today, and it is the one a variable can give; a structural cabecera has its own.
            var omega = PickTowerTestKit.Catalog.PostProfiles.Single().Id;
            var formed = new PickTowerDraftEditor(PickTowerEditing.WithConstruction(PickTowerExample.Create(), FrameConstruction.Formed));
            Link(formed, X, ChoiceCodes.Of(omega), PickTowerLinkedProperties.Post);
            Assert.Equal(omega, formed.Rack.PostId);

            var stored = RoundTrip(formed.Rack);
            Assert.Equal(new[] { PickTowerLinkedProperties.Post.Value }, stored.ValueLinks.Keys);
            var result = Resolve(stored, Choice(VariableType.ChoicePost, omega));
            Assert.True(result.IsSuccess, result.Error);
            Assert.Equal(omega, result.Design.PostId);

            // One the catalog does not have, or the one of the other type, is refused by name.
            foreach (var other in new[] { "POSTE_QUE_NO_ESTA", PickTowerTestKit.Catalog.StructuralPostProfiles[0].Id })
            {
                var refused = Resolve(stored, Choice(VariableType.ChoicePost, other));
                Assert.False(refused.IsSuccess);
                Assert.Contains(other, refused.Error, StringComparison.Ordinal);
            }
        }

        [Fact]
        public void TheHeightFollowsWhatAVariableChangesAndOneOfItsOwnIsWritten()
        {
            // A level moved by a variable moves the calculated height.
            var draft = Draft();
            Assert.True(draft.Rack.IsHeightCalculated);
            var before = draft.Rack.Height;
            Link(draft, X, 320, Elevation(3));
            Assert.True(draft.Rack.Height > before);
            Assert.Equal(PickTowerHeights.Calculated(draft.Rack), draft.Rack.Height);

            // A variable in the height is a height by hand; empty again, and the levels give it.
            Link(draft, N, 400, PickTowerLinkedProperties.Height);
            Assert.Equal((400.0, false), (draft.Rack.Height, draft.Rack.IsHeightCalculated));
            Assert.Null(draft.Change(PickTowerEditing.WithLevelAdded));
            Assert.Equal(400.0, draft.Rack.Height);
            Assert.Null(Write(draft, PickTowerLinkedProperties.Empty, PickTowerLinkedProperties.Height));
            Assert.False(draft.IsLinked(PickTowerLinkedProperties.Height));
            Assert.Equal((PickTowerHeights.Calculated(draft.Rack), true), (draft.Rack.Height, draft.Rack.IsHeightCalculated));
        }

        [Fact]
        public void TheWidthFollowsThePalletAVariableGivesAndOneOfItsOwnIsWritten()
        {
            // Lote 15: a pallet that a variable makes wider makes the beams longer: its front and 8 in.
            var draft = Draft();
            Assert.Equal((true, 48.0), (draft.Rack.IsFrontWidthCalculated, draft.Rack.FrontWidth));
            Assert.Equal(PickTowerLinkedProperties.Empty, draft.ValueOf(PickTowerLinkedProperties.FrontWidth));
            Link(draft, X, 42, PickTowerLinkedProperties.PalletFront);
            Assert.Equal((true, 50.0), (draft.Rack.IsFrontWidthCalculated, draft.Rack.FrontWidth));
            Assert.Null(Write(draft, 44, PickTowerLinkedProperties.PalletFront));
            Assert.Equal((true, 52.0), (draft.Rack.IsFrontWidthCalculated, draft.Rack.FrontWidth));

            // A variable in the width is a width by hand, which the pallet does not move; empty again, and the pallet gives it.
            Link(draft, N, 51, PickTowerLinkedProperties.FrontWidth);
            Assert.Equal((51.0, false), (draft.Rack.FrontWidth, draft.Rack.IsFrontWidthCalculated));
            Assert.Null(Write(draft, 45, PickTowerLinkedProperties.PalletFront));
            Assert.Equal(51.0, draft.Rack.FrontWidth);
            Assert.Null(Write(draft, PickTowerLinkedProperties.Empty, PickTowerLinkedProperties.FrontWidth));
            Assert.False(draft.IsLinked(PickTowerLinkedProperties.FrontWidth));
            Assert.Equal((53.0, true), (draft.Rack.FrontWidth, draft.Rack.IsFrontWidthCalculated));
        }

        [Fact]
        public void ATowerSavedBeforeLote15KeepsItsWidthWhenAVariableGivesItsPallet()
        {
            // Its width was written: a pallet that a variable gives does not move it, on reading the drawing either. A new one follows its pallet.
            var old = RoundTrip(Link(Draft(Tower() with { IsFrontWidthCalculated = false }), X, 40, PickTowerLinkedProperties.PalletFront).Rack);
            Assert.Equal((48.0, false), (old.FrontWidth, old.IsFrontWidthCalculated));
            var read = Resolve(old, Lengths(44));
            Assert.True(read.IsSuccess);
            Assert.Equal((44.0, 48.0, false), (read.Design.PalletFront, read.Design.FrontWidth, read.Design.IsFrontWidthCalculated));

            var now = Resolve(RoundTrip(Link(Draft(), X, 40, PickTowerLinkedProperties.PalletFront).Rack), Lengths(44));
            Assert.Equal((44.0, 52.0, true), (now.Design.PalletFront, now.Design.FrontWidth, now.Design.IsFrontWidthCalculated));
        }

        [Fact]
        public void WhatTheTowerDoesNotTakeIsRefusedWithItsReasonAndTheDraftStays()
        {
            // What the window says when it is written in the field.
            Assert.Contains("como máximo 200", TryLink(Draft(), X, 201, PickTowerLinkedProperties.Fronts));
            Assert.Contains("como máximo 12", TryLink(Draft(), X, 13, PickTowerLinkedProperties.HeadersA));
            Assert.Contains("como máximo 60", TryLink(Draft(), X, 61, Pallets(1, 1)));
            Assert.Contains("entero", Write(Draft(), 1.5, PickTowerLinkedProperties.HeadersB));
            Assert.Contains("mayor que cero", Write(Draft(), 0, PickTowerLinkedProperties.HeaderDepth));
            Assert.Contains("«Tipo de cabecera»", TryLink(Draft(), X, ChoiceCodes.Of("OTRO"), PickTowerLinkedProperties.HeaderType));

            // And on reading the drawing: nothing is opened or written.
            string Given(PropertyId property, double now, ProjectVariablesDocument register)
            {
                var result = Resolve(Link(Draft(), X, now, property).Rack, register);
                Assert.False(result.IsSuccess);
                return result.Error;
            }

            Assert.Contains("mayor que cero", Given(PickTowerLinkedProperties.HeaderDepth, 40, Lengths(0)));
            Assert.Contains("como máximo 200", Given(PickTowerLinkedProperties.Fronts, 40, Numbers(500)));
            // What the page marks in red is not written by a variable either: here, a level below the one under it.
            Assert.Contains("nivel", Given(Elevation(2), 190, Lengths(20)), StringComparison.OrdinalIgnoreCase);

            // A field of a variable is not changed round it: the width of the tunnel, with a depth of «Avanzado» over it.
            var draft = Link(Draft(), X, 300, PickTowerLinkedProperties.TunnelWidth);
            var rack = draft.Rack;
            var over = PickTowerLayout.Of(rack).Modules.First(module => module.Zone == PickTowerZone.Tunnel).Index;
            var refused = draft.Change(old => PickTowerEditing.WithModuleDepth(old, over, 60, both: false));
            Assert.Contains("Ancho del túnel: lo gobierna la variable de proyecto «V»", refused);
            Assert.Same(rack, draft.Rack);
            Assert.True(draft.IsLinked(PickTowerLinkedProperties.TunnelWidth));
            Assert.Null(draft.Change(old => PickTowerEditing.WithUpperHeaderDepth(old, 50))); // its headers change inside the same width
        }

        // Review of Lote 8: ALTO moves level 2 and every linked value is put again; what «Avanzado» changed by hand stayed only in the page before.
        [Fact]
        public void AVariableNeverTakesAwayADepthOfAvanzado()
        {
            static double? Own(PickTowerRack rack, int index) => rack.ModuleDepths.SingleOrDefault(depth => depth.Index == index)?.Depth;
            var layout = PickTowerLayout.Of(Tower());
            var over = layout.Modules.First(module => module.Zone == PickTowerZone.Tunnel).Index;
            var draft = Draft();
            Assert.Null(draft.Change(rack => PickTowerEditing.WithModuleDepth(rack, 0, 50, both: false)));
            Assert.Null(draft.Change(rack => PickTowerEditing.WithModuleDepth(rack, 1, 44, both: false)));
            Assert.Null(draft.Change(rack => PickTowerEditing.WithModuleDepth(rack, over, 52, both: false)));
            var width = PickTowerEditing.TunnelWidthOf(draft.Rack);

            // Taking the variable leaves them, and so does the variable when it moves: the headers with no depth of their own follow it.
            foreach (var (property, value) in new[]
                     {
                         (PickTowerLinkedProperties.HeaderDepth, 44.0), (PickTowerLinkedProperties.SeparatorDepth, 42.0), (PickTowerLinkedProperties.UpperHeaderDepth, 50.0),
                     })
            {
                var linked = Link(Draft(draft.Rack), X, value, property);
                foreach (var at in new[] { value, value + 1 })
                {
                    var rack = Resolve(linked.Rack, Lengths(at)).Design;
                    Assert.Equal((50.0, 44.0, 52.0), (Own(rack, 0), Own(rack, 1), Own(rack, over)));
                    Assert.Equal(at, Draft(rack).ValueOf(property));
                }
            }

            Assert.Equal(44, PickTowerLayout.Of(Link(Draft(draft.Rack), X, 44, PickTowerLinkedProperties.HeaderDepth).Rack).Modules[2].Depth);

            // Another variable: a level that moves does not touch them either.
            var two = Link(Link(Draft(draft.Rack), X, 189, Elevation(2)), N, 44, PickTowerLinkedProperties.HeaderDepth).Rack;
            var moved = Resolve(two, G9ContractTestSupport.Registry(G9ContractTestSupport.Literal(X, "V", 195), G9ContractTestSupport.Literal(N, "W", 44)));
            Assert.True(moved.IsSuccess, moved.Error);
            Assert.Equal((195.0, 50.0, 44.0, 52.0), (moved.Design.Levels[1], Own(moved.Design, 0), Own(moved.Design, 1), Own(moved.Design, over)));

            // The width of the tunnel is the sum of what stands over it: the same width leaves them, another one takes them away, and only them.
            var same = Link(Draft(draft.Rack), X, width, PickTowerLinkedProperties.TunnelWidth).Rack;
            Assert.Equal(52, Own(same, over));
            var wider = Resolve(same, Lengths(width + 10)).Design;
            Assert.Equal((50.0, null, width + 10), (Own(wider, 0), Own(wider, over), PickTowerEditing.TunnelWidthOf(wider)));

            // The number typed in the page is of all of them, as always.
            Assert.Equal((null, 44.0), (Own(PickTowerEditing.WithHeaderDepth(draft.Rack, 44), 0), Own(PickTowerEditing.WithHeaderDepth(draft.Rack, 44), 1)));
        }

        [Fact]
        public void TheLinksGoWithTheirElement()
        {
            var draft = Draft();
            Link(draft, X, 115, Elevation(1));
            Link(draft, X, 195, Elevation(2));
            Link(draft, X, 290, Elevation(3));
            Link(draft, N, 5, Pallets(1, 2, PickTowerSide.B));
            Link(draft, N, 8, Through(1, 3));
            Link(draft, N, 2, Pallets(1, 0));
            Link(draft, X, 96, Width(2));
            var last = draft.Rack.Fronts.Count;
            Link(draft, X, 97, Width(last));

            // The level of the middle leaves: its links with it, and those over it go down one.
            Assert.Null(draft.RemoveLevel(2, rack => PickTowerEditing.WithLevelRemoved(rack, 2)));
            Assert.Equal(new[] { 115.0, 290.0 }, draft.Rack.Levels);
            Assert.Equal(
                new[] { Elevation(1), Elevation(2), Through(1, 2), Pallets(1, 0), Width(2), Width(last) }.Select(id => id.Value).OrderBy(id => id, StringComparer.Ordinal),
                draft.Rack.ValueLinks.Keys.OrderBy(id => id, StringComparer.Ordinal));
            Assert.Equal((290.0, 8.0), (draft.ValueOf(Elevation(2)), draft.ValueOf(Through(1, 2))));
            Assert.Equal(draft.LinkedElements.Count, draft.Rack.ValueLinks.Count);

            // Above all the links of the level that leaves: its own variable does not stay on the one that takes its place.
            var register = G9ContractTestSupport.Registry(G9ContractTestSupport.Literal(X, "V", 115), G9ContractTestSupport.Literal(N, "W", 290));
            var names = Link(Link(Draft(), X, 115, Elevation(1)), N, 290, Elevation(3));
            Assert.Null(names.RemoveLevel(1, rack => PickTowerEditing.WithLevelRemoved(rack, 1)));
            Assert.Equal(new[] { Elevation(2).Value }, names.Rack.ValueLinks.Keys);
            Assert.Equal((false, true), (Resolve(names.Rack, register).Changed, Resolve(names.Rack, register).IsSuccess));
            var top = Link(Draft(), X, 290, Elevation(3));
            Assert.Null(top.RemoveLevel(3, rack => PickTowerEditing.WithLevelRemoved(rack, 3)));
            Assert.Empty(top.Rack.ValueLinks);

            // The last front leaves with its own; a cell that no longer carries a bed, too.
            Assert.Null(draft.Change(rack => PickTowerEditing.WithFrontCount(rack, last - 1)));
            Assert.Null(draft.ValueOf(Width(last)));
            Assert.DoesNotContain(Width(last).Value, draft.Rack.ValueLinks.Keys);
            Assert.Null(draft.ChangeLoad(new[] { new PickTowerCellKey(1, 0, PickTowerSide.A) }, PickTowerLoad.Nothing));
            Assert.DoesNotContain(Pallets(1, 0).Value, draft.Rack.ValueLinks.Keys);
            Assert.Equal(draft.Rack.ValueLinks, RoundTrip(draft.Rack).ValueLinks);
        }

        [Fact]
        public void AHeightAndItsVariableGoTogether()
        {
            var line = Tower().Fronts.Count; // the last one
            var (a, b) = (Own(line, PickTowerHeaderZone.A, Tower().HeadersA), Own(line, PickTowerHeaderZone.B, 1));
            var draft = Link(Link(Draft(), X, 372, a), X, 372, b);

            // The front beside it goes blank and comes back: the number and the variable are still there.
            Assert.Null(draft.Change(rack => PickTowerEditing.WithUse(rack, new[] { line }, PickTowerFrontUse.Blank)));
            Assert.Equal(new[] { a.Value, b.Value }, draft.Rack.ValueLinks.Keys.OrderBy(id => id, StringComparer.Ordinal));
            Assert.Null(draft.Change(rack => PickTowerEditing.WithUse(rack, new[] { line }, PickTowerFrontUse.Loaded)));
            Assert.Equal((2, 2), (draft.Rack.ValueLinks.Count, draft.Rack.HeaderHeights.Count));
            Assert.Equal(400, Resolve(draft.Rack, Lengths(400)).Design.HeaderHeights[0].Height);

            // One header less, and the last front away: neither leaves a number behind.
            Assert.Null(draft.Change(rack => PickTowerEditing.WithStructure(rack, old => old with { HeadersA = old.HeadersA - 1 })));
            Assert.Equal((1, b.Value), (draft.Rack.HeaderHeights.Count, Assert.Single(draft.Rack.ValueLinks).Key));
            Assert.Null(draft.Change(rack => PickTowerEditing.WithFrontCount(rack, line - 1)));
            Assert.Equal((0, 0), (draft.Rack.HeaderHeights.Count, draft.Rack.ValueLinks.Count));
        }

        [Fact]
        public void AnotherPostOrAFloorThatComesIsSaidToo()
        {
            var rack = Tower();
            var off = PickTowerEditing.WithFloors(rack, floors => floors with { IsOn = false });
            Assert.Null(PickTowerStructureCounts.Notice(rack, rack with { Name = "Otra" }));
            Assert.Equal("Cambia su estructura: pierde el piso de los pasillos.", PickTowerStructureCounts.Notice(rack, off));
            Assert.Equal("Cambia su estructura: lleva piso en los pasillos.", PickTowerStructureCounts.Notice(off, rack));
            Assert.Equal("Cambia su estructura: el poste pasa a «OTRO».", PickTowerStructureCounts.Notice(rack, PickTowerEditing.WithPost(rack, "OTRO")));
            Assert.Equal("Cambia su estructura: el poste pasa a ser el de siempre.", PickTowerStructureCounts.Notice(PickTowerEditing.WithPost(rack, "OTRO"), rack));

            // Lote 15: a variable that takes the reinforcement away, or gives it, changes the posts and the plates; with no tunnel there is no derived post.
            var alone = rack with { DerivedPostReinforced = false };
            Assert.Equal("Cambia su estructura: sus postes derivados van sin reforzar.", PickTowerStructureCounts.Notice(rack, alone));
            Assert.Equal("Cambia su estructura: sus postes derivados van reforzados.", PickTowerStructureCounts.Notice(alone, rack));
            var plain = PickTowerEditing.WithTunnel(rack, false);
            Assert.Null(PickTowerStructureCounts.Notice(plain, plain with { DerivedPostReinforced = false }));

            // With no aisle there is no floor to come or go.
            static PickTowerRack Loaded(PickTowerRack of) => PickTowerEditing.WithUse(of, Enumerable.Range(1, of.Fronts.Count), PickTowerFrontUse.Loaded);
            Assert.Null(PickTowerStructureCounts.Notice(Loaded(rack), Loaded(off)));
        }

        [Fact]
        public void ABedWhosePalletsAVariableGivesKeepsThemWhenItsTypeChanges()
        {
            var key = new PickTowerCellKey(1, 1, PickTowerSide.A);
            var draft = Link(Draft(), X, 2, Pallets(1, 1));
            var load = PickTowerEditing.LoadOf(draft.Rack, key) == PickTowerLoad.PushBack ? PickTowerLoad.Dynamic : PickTowerLoad.PushBack;
            Assert.Null(draft.ChangeLoad(new[] { key }, load));
            Assert.Equal((load, 2, true), (PickTowerEditing.LoadOf(draft.Rack, key), PickTowerEditing.PalletsOf(draft.Rack, key), draft.IsLinked(Pallets(1, 1))));

            // Without a variable it takes the ones that fit.
            var free = Draft(Draft().Rack with { });
            Assert.Null(Write(free, 2, Pallets(1, 1)));
            Assert.Null(free.ChangeLoad(new[] { key }, load));
            Assert.Equal(PickTowerEditing.Fitting(free.Rack, PickTowerLayout.Of(free.Rack), key, load), PickTowerEditing.PalletsOf(free.Rack, key));
        }

        [Fact]
        public void ATowerWithNoLinksIsWrittenAsBeforeAndOneWithThemIsForTheVersionsThatKnowThem()
        {
            var plain = Json(Tower());
            Assert.DoesNotContain("PropertyValues", plain);
            Assert.DoesNotContain("CabeceraTemplate", plain);
            Assert.Same(PickTowerRack.NoLinks, RoundTrip(Tower()).ValueLinks);
            Assert.Throws<NotSupportedException>(() => PickTowerRack.NoLinks.Add("picktower.height", "{}"));

            var linked = Link(Draft(), X, 50, PickTowerLinkedProperties.FrontWidth).Rack;
            Assert.Contains("PropertyValues", Json(linked));
            Assert.Equal(LinkedSystemSchema.Major, SchemaVersionPolicy.MajorOf(PickTowerDesign.Read(Json(linked)).SourceDocument.SchemaVersion));
            Assert.NotEqual(LinkedSystemSchema.Major, SchemaVersionPolicy.MajorOf(PickTowerDesign.Read(plain).SourceDocument.SchemaVersion));

            // A link this version cannot read is never dropped.
            var strange = linked with { ValueLinks = new Dictionary<string, string>(linked.ValueLinks) { ["picktower.otraCosa"] = linked.ValueLinks["picktower.frontWidth"] } };
            var draft = Draft(strange);
            Assert.Null(draft.Change(rack => rack with { PalletFront = 41 }));
            Assert.Contains("picktower.otraCosa", draft.Rack.ValueLinks.Keys);
            Assert.False(Resolve(strange, Lengths(50)).IsSuccess);
        }

        // ------------------------------------------------------------------ inside the drawing

        private static ProjectVariableScanEntry View(string json, string rack = RackA, string name = "Torre A", string view = "cara", int section = 0)
            => ProjectVariableScanProjection.Project(rack.Substring(0, 4) + "-" + view + section,
                new RackEmbedDocument { Kind = RackEmbedDocument.KindPickTower, Id = rack, Name = name, View = view, Section = section, Design = json }, 1);

        private static ProjectVariablesBatchResult Plan(ProjectVariablesDocument register, IReadOnlyList<ProjectVariableScanEntry> entries, IReadOnlyList<string> repairs,
            params ProjectVariableDraftRow[] rows)
            => ProjectVariablesBatch.Plan(ProjectVariablesReadResult.Readable(register), entries,
                new ProjectVariablesBatchRequest(rows, repairs ?? Array.Empty<string>()), SelectiveLinkedContext.Of(PickTowerTestKit.Catalog));

        private static string Errors(ProjectVariablesBatchResult result) => string.Join(" | ", result.Errors.Select(error => error.Text));

        private static PickTowerRack Linked(double value = 50) => Link(Draft(), X, value, PickTowerLinkedProperties.FrontWidth).Rack;

        [Fact]
        public void ChangingAValueRedrawsOnlyTheTowersThatReadIt()
        {
            var plain = View(Json(Tower()), RackB, "Torre B");
            Assert.True(plain.HoldsItsLinks);
            Assert.Null(plain.LinkedDesign);

            // Two views of the tower are one rack.
            var entries = new List<ProjectVariableScanEntry> { View(Json(Linked())), View(Json(Linked()), section: 1), plain };
            var result = Plan(Lengths(50), entries, null, new ProjectVariableDraftRow(X, false, "V", "60"));
            Assert.True(result.IsSuccess, Errors(result));
            Assert.Equal(new[] { RackA }, result.RedrawnRackIds);
            var rack = Assert.Single(result.Plan.LinkedMutations);
            Assert.Equal(("Torre A", 2), (rack.Name, rack.Destinations.Count));
            Assert.Equal((50.0, 60.0), (rack.Before.PickTower.FrontWidth, rack.Output.PickTower.FrontWidth));
            Assert.Equal(rack.Before.PickTower.ValueLinks, rack.Output.PickTower.ValueLinks);

            RegistryCommitPreparation Commit(PickTowerRack now, double value = 50)
                => RegistryCommit.Prepare(result.Plan, ProjectVariablesReadResult.Readable(Lengths(value)), new[] { View(Json(now)), View(Json(now), section: 1), plain }, PickTowerTestKit.Catalog);
            Assert.True(Commit(Linked()).IsReady, Commit(Linked()).Error);
            Assert.True(Commit(Linked() with { PalletFront = 41 }).IsBlocked);
            Assert.True(Commit(Linked(), 51).IsBlocked);

            // A value the tower does not take is not written, and it says which tower.
            Assert.Contains("Torre A", Errors(Plan(Lengths(50), entries, null, new ProjectVariableDraftRow(X, false, "V", "0"))));
        }

        [Fact]
        public void AnotherStructureIsSaidBeforeItIsWritten()
        {
            var rack = Link(Draft(), X, Tower().Fronts.Count, PickTowerLinkedProperties.Fronts).Rack;
            var read = ProjectVariablesReadResult.Readable(Numbers(rack.Fronts.Count));
            var plan = VariablesDoorRules.PlanWrite(read, new[] { View(Json(rack)) }, null,
                new VariablesDoorWrite(1, new SessionId(7), VariablesDoorRules.RegistryFingerprint(read),
                    new ProjectVariablesBatchRequest(new[] { new ProjectVariableDraftRow(X, false, "V", (rack.Fronts.Count + 2).ToString(), Type: VariableType.Number) }, Array.Empty<string>()),
                    null, null),
                SelectiveLinkedContext.Of(PickTowerTestKit.Catalog));
            Assert.True(plan.CanWrite, plan.Reason);
            Assert.Contains("pasa de " + rack.Fronts.Count + " frentes a " + (rack.Fronts.Count + 2), Assert.Single(plan.Notices).Text);
        }

        [Fact]
        public void UnlinkingAllAndRepairingKeepTheNumberOfTheTower()
        {
            var entries = new[] { View(Json(Linked())) };
            Assert.Contains("Torre A", Errors(Plan(Lengths(50), entries, null, new ProjectVariableDraftRow(X, false, "V", null, ProjectVariableDraftRemoval.Delete))));
            var result = Plan(Lengths(50), entries, null, new ProjectVariableDraftRow(X, false, "V", null, ProjectVariableDraftRemoval.UnlinkAllAndDelete));
            Assert.True(result.IsSuccess, Errors(result));
            var rack = Assert.Single(result.Plan.LinkedMutations).Output.PickTower;
            Assert.Equal((50.0, 0), (rack.FrontWidth, rack.ValueLinks.Count));

            var register = G9ContractTestSupport.Registry(G9ContractTestSupport.Literal(N, "W", 3.0)); // «V» is not in the drawing
            var broken = Assert.Single(ProjectVariablesWorkspace.Build(ProjectVariablesReadResult.Readable(register), entries, SelectiveLinkedContext.Of(PickTowerTestKit.Catalog)).BrokenBindings);
            Assert.Equal(("Torre A", "picktower.frontWidth", 50.0), (broken.RackName, broken.PropertyId, broken.StoredLiteral));
            var repaired = Plan(register, entries, new[] { RackA });
            Assert.True(repaired.IsSuccess, Errors(repaired));
            Assert.Empty(Assert.Single(repaired.Plan.LinkedMutations).Output.PickTower.ValueLinks);
        }

        [Fact]
        public void TheDoorKnowsTheLinksAndTheViewsThatDiffer()
        {
            var rack = Linked();
            Assert.Null(RackDoorRules.PickTowerWriteRefusal(rack, ProjectVariablesReadResult.Readable(Lengths(50)), PickTowerTestKit.Catalog));
            Assert.Null(RackDoorRules.PickTowerWriteRefusal(Tower(), null, PickTowerTestKit.Catalog));
            Assert.Contains("largo de larguero", RackDoorRules.PickTowerWriteRefusal(rack, ProjectVariablesReadResult.Readable(Lengths(51)), PickTowerTestKit.Catalog), StringComparison.OrdinalIgnoreCase);
            Assert.Contains("no existe en este dibujo", RackDoorRules.PickTowerWriteRefusal(rack, ProjectVariablesReadResult.Absent(), PickTowerTestKit.Catalog));

            var missing = PickTowerEffectiveDesign.ResolveDocument(rack, null, PickTowerTestKit.Catalog);
            Assert.Equal((false, "picktower.frontWidth", X), (missing.IsSuccess, missing.FailedProperty, missing.FailedVariable));
            Assert.Equal(51.0, PickTowerEffectiveDesign.ResolveDocument(rack, Lengths(51), PickTowerTestKit.Catalog).Design.FrontWidth);

            static RackSiblingView Sibling(string id, string design, string rackId = RackA, string kind = RackEmbedDocument.KindPickTower) =>
                new RackSiblingView(id, new RackEmbedDocument { Kind = kind, Id = rackId, Name = "Torre A", View = "cara", Section = 0, Design = design });
            RackSiblingDesignsOutcome Compare(params RackSiblingView[] views) => RackSiblingDesigns.Compare(RackA, views).Outcome;
            Assert.Equal(RackSiblingDesignsOutcome.Same, Compare(Sibling("1", Json(rack)), Sibling("2", Json(rack), RackA.ToUpperInvariant())));
            Assert.Equal(RackSiblingDesignsOutcome.Divergent, Compare(Sibling("1", Json(rack)), Sibling("2", Json(Linked(51)))));
            Assert.Equal(RackSiblingDesignsOutcome.Unverifiable, Compare(Sibling("1", Json(rack)), Sibling("2", "{}")));
            Assert.Equal(RackSiblingDesignsOutcome.Unverifiable, Compare(Sibling("1", Json(rack)), Sibling("2", Json(rack), RackB)));
            Assert.Equal(RackSiblingDesignsOutcome.Unverifiable, Compare(Sibling("1", Json(rack)), Sibling("2", Json(rack), kind: RackEmbedDocument.KindCama)));

            // RACKEDITAR does not open a tower whose views differ: what is said is what works (review of Lote 8).
            Assert.Equal("Las vistas de esta torre no guardan los mismos datos: borra las que sobren.",
                RackSiblingDesigns.Compare(RackA, new[] { Sibling("1", Json(rack)), Sibling("2", Json(Linked(51))) }).Reason);
            Assert.Equal("No se pudo comprobar que las vistas de esta torre guarden los mismos datos: borra la que no se pueda leer.",
                RackSiblingDesigns.Compare(RackA, new[] { Sibling("1", Json(rack)), Sibling("2", "{}") }).Reason);
        }
    }
}
