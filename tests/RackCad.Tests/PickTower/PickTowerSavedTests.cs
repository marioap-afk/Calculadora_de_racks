using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Text.Json;
using System.Text.Json.Nodes;
using RackCad.Application.Persistence;
using RackCad.Application.Systems.PickTower;
using RackCad.Application.Systems.Shared;
using RackCad.Application.VentanaRackCad;
using RackCad.Domain.Systems.PickTower;
using RackCad.Domain.Systems.Shared;
using Xunit;

namespace RackCad.Tests
{
    /// <summary>
    /// I-79 (Lote 4, ADR-0073, decisions D-24 to D-30): the tower as a saved rack. Its document goes there and back with every field, its names
    /// on disk are frozen, a document it cannot trust is never read, every view carries the same envelope but for its view, an independent copy
    /// renames the section inside, its BOM is the line of headers, and its sheet takes the name of the rack.
    /// </summary>
    public class PickTowerSavedTests
    {
        // Every field away from its default: a front of 40", headers of 48" and 40", the four types of lane.
        private static PickTowerSection Full() =>
            new PickTowerSection("Torre Norte", 12, 58, 196, 292, 87, 14, 147,
                new[]
                {
                    new PickTowerLevel(6, 49, new PickTowerLane(PickTowerLaneType.Dynamic, 4), new PickTowerLane(PickTowerLaneType.PickCell, 3)),
                    new PickTowerLevel(105, 48, new PickTowerLane(PickTowerLaneType.PushBack, 4), PickTowerLane.Empty),
                })
            {
                FrontWidth = 40,
                HeaderDepth = 48,
                BeamHeaderDepth = 40,
            };

        private static void AssertSameSection(PickTowerSection expected, PickTowerSection actual)
        {
            Assert.Equal(expected.Name, actual.Name);
            Assert.Equal(expected.Fronts, actual.Fronts);
            Assert.Equal(expected.FrontWidth, actual.FrontWidth);
            Assert.Equal(expected.LoadHeight, actual.LoadHeight);
            Assert.Equal(expected.LeftBlockDepth, actual.LeftBlockDepth);
            Assert.Equal(expected.TunnelWidth, actual.TunnelWidth);
            Assert.Equal(expected.TunnelClearHeight, actual.TunnelClearHeight);
            Assert.Equal(expected.TunnelBeamDepth, actual.TunnelBeamDepth);
            Assert.Equal(expected.RightBlockDepth, actual.RightBlockDepth);
            Assert.Equal(expected.HeaderDepth, actual.HeaderDepth);
            Assert.Equal(expected.BeamHeaderDepth, actual.BeamHeaderDepth);
            Assert.Equal(expected.LevelsOrEmpty, actual.LevelsOrEmpty); // records of records: compared by value
        }

        private static JsonObject Wrapper(string designJson) => JsonNode.Parse(designJson)!.AsObject();

        // ------------------------------------------------------------------ the document

        [Fact]
        public void TheTowerGoesThereAndBackWithEveryField()
        {
            var section = Full();
            var json = PickTowerDesign.JsonOf(section);
            var project = PickTowerDesign.Read(json);

            Assert.Equal(RackSystemKind.PickTower, project.Kind);
            AssertSameSection(section, project.PickTowerSection);

            // And again, from what was read: the same bytes.
            Assert.Equal(json, PickTowerDesign.JsonOf(project.PickTowerSection, project));
        }

        [Fact]
        public void EveryFieldOfTheSectionHasItsPlaceInTheDocument()
        {
            // A field added to the section and forgotten in the document would be dropped on save: this list is the alarm. When it fails, add
            // the field to PickTowerDocument (with its name on disk FROZEN from then on), to Full() and to AssertSameSection.
            static string[] Settable(Type type) => type.GetProperties(BindingFlags.Public | BindingFlags.Instance)
                .Where(property => property.SetMethod != null).Select(property => property.Name).OrderBy(name => name, StringComparer.Ordinal).ToArray();

            Assert.Equal(new[] { "BeamHeaderDepth", "FrontWidth", "Fronts", "HeaderDepth", "LeftBlockDepth", "Levels", "LoadHeight", "Name",
                "RightBlockDepth", "TunnelBeamDepth", "TunnelClearHeight", "TunnelWidth" }, Settable(typeof(PickTowerSection)));
            Assert.Equal(new[] { "Elevation", "Left", "PositionDepth", "Right" }, Settable(typeof(PickTowerLevel)));
            Assert.Equal(new[] { "Positions", "Type" }, Settable(typeof(PickTowerLane)));

            // The document has one of each, with the same name, plus its version and the fields it does not know.
            Assert.Equal(Settable(typeof(PickTowerSection)).Concat(new[] { "ExtensionData", "SchemaVersion" }).OrderBy(n => n, StringComparer.Ordinal),
                Settable(typeof(PickTowerDocument)));
            Assert.Equal(Settable(typeof(PickTowerLevel)), Settable(typeof(PickTowerLevelDocument)));
            Assert.Equal(Settable(typeof(PickTowerLane)), Settable(typeof(PickTowerLaneDocument)));
        }

        [Fact]
        public void TheNamesOnDiskAreFrozen()
        {
            var wrapper = Wrapper(PickTowerDesign.JsonOf(Full()));
            Assert.Equal("PickTower", (string)wrapper["Kind"]!);

            var tower = wrapper["PickTower"]!.AsObject();
            Assert.Equal(new[] { "SchemaVersion", "Name", "Fronts", "FrontWidth", "LoadHeight", "LeftBlockDepth", "TunnelWidth", "TunnelClearHeight",
                "TunnelBeamDepth", "RightBlockDepth", "HeaderDepth", "BeamHeaderDepth", "Levels" }, tower.Select(member => member.Key).ToArray());
            Assert.Equal("1.0", (string)tower["SchemaVersion"]!);

            var level = tower["Levels"]!.AsArray()[0]!.AsObject();
            Assert.Equal(new[] { "Elevation", "PositionDepth", "Left", "Right" }, level.Select(member => member.Key).ToArray());
            Assert.Equal(new[] { "Type", "Positions" }, level["Left"]!.AsObject().Select(member => member.Key).ToArray());
            Assert.Equal("Dynamic", (string)level["Left"]!["Type"]!);
            Assert.Equal("PickCell", (string)level["Right"]!["Type"]!);

            // The type of a lane is written by the NAME of its value, so those names are frozen too; and so are the kind, its number and the token.
            Assert.Equal(new[] { "None", "Dynamic", "PushBack", "PickCell" }, Enum.GetNames(typeof(PickTowerLaneType)));
            Assert.Equal(7, (int)RackSystemKind.PickTower);
            Assert.Equal("PickTower", RackSystemKind.PickTower.ToString());
            Assert.Equal("picktower", RackEmbedDocument.KindPickTower);
            Assert.Equal(new[] { "corte", "cara", "planta-nivel", "posiciones", "estructura" },
                new[] { PickTowerViewWords.Section, PickTowerViewWords.Face, PickTowerViewWords.LevelPlan, PickTowerViewWords.Positions, PickTowerViewWords.Structure });
        }

        [Fact]
        public void TheSlotOfTheTowerIsNeverWrittenForAnotherKind()
        {
            // WhenWritingNull: the files of every other kind keep their bytes (the slot is absent, not null).
            var property = typeof(RackProjectDocument).GetProperty(nameof(RackProjectDocument.PickTower))!;
            var ignore = property.GetCustomAttribute<System.Text.Json.Serialization.JsonIgnoreAttribute>();
            Assert.NotNull(ignore);
            Assert.Equal(System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingNull, ignore!.Condition);
            Assert.DoesNotContain("PickTower", JsonSerializer.Serialize(new RackProjectDocument()), StringComparison.Ordinal);
        }

        [Fact]
        public void ADocumentItCannotTrustIsNeverRead()
        {
            var json = PickTowerDesign.JsonOf(Full());

            // A later major.
            var later = Wrapper(json);
            later["PickTower"]!["SchemaVersion"] = "2.0";
            Assert.Throws<InvalidOperationException>(() => PickTowerDesign.Read(later.ToJsonString()));

            // A required field missing: never a tower of zeros.
            var missing = Wrapper(json);
            missing["PickTower"]!.AsObject().Remove("Fronts");
            var error = Assert.Throws<InvalidOperationException>(() => PickTowerDesign.Read(missing.ToJsonString()));
            Assert.Contains("«Fronts»", error.Message, StringComparison.Ordinal);

            var lane = Wrapper(json);
            lane["PickTower"]!["Levels"]![1]!["Right"]!.AsObject().Remove("Positions");
            Assert.Contains("«Levels[1].Right.Positions»", Assert.Throws<InvalidOperationException>(() => PickTowerDesign.Read(lane.ToJsonString())).Message, StringComparison.Ordinal);

            // A type of lane this version does not know, by number or by name.
            var number = Wrapper(json);
            number["PickTower"]!["Levels"]![0]!["Left"]!["Type"] = 9;
            Assert.Throws<InvalidOperationException>(() => PickTowerDesign.Read(number.ToJsonString()));
            var name = Wrapper(json);
            name["PickTower"]!["Levels"]![0]!["Left"]!["Type"] = "CartonFlow";
            Assert.Throws<InvalidOperationException>(() => PickTowerDesign.Read(name.ToJsonString()));

            // A section the rules of the page refuse (no fronts).
            var invalid = Wrapper(json);
            invalid["PickTower"]!["Fronts"] = 0;
            Assert.Throws<InvalidOperationException>(() => PickTowerDesign.Read(invalid.ToJsonString()));

            // A wrapper of another kind, and the slot missing.
            var other = Wrapper(json);
            other["Kind"] = "Cama";
            Assert.Throws<InvalidOperationException>(() => PickTowerDesign.Read(other.ToJsonString()));
            var empty = Wrapper(json);
            empty.Remove("PickTower");
            Assert.Throws<InvalidOperationException>(() => PickTowerDesign.Read(empty.ToJsonString()));
            Assert.Throws<InvalidOperationException>(() => PickTowerDesign.Read("{"));
            Assert.Throws<InvalidOperationException>(() => PickTowerDesign.Read(" "));
        }

        [Fact]
        public void TheFieldsItDoesNotKnowSurviveAndTheLaterFieldsHaveTheirDefaults()
        {
            var wrapper = Wrapper(PickTowerDesign.JsonOf(Full()));
            wrapper["PickTower"]!["Futuro"] = 7;
            var project = PickTowerDesign.Read(wrapper.ToJsonString());
            Assert.Contains("\"Futuro\": 7", PickTowerDesign.JsonOf(project.PickTowerSection, project), StringComparison.Ordinal);

            // The three fields of Lotes 2 and 3 missing: the defaults of the section, the ones every tower had before them.
            var older = Wrapper(PickTowerDesign.JsonOf(Full()));
            foreach (var field in new[] { "FrontWidth", "HeaderDepth", "BeamHeaderDepth" }) older["PickTower"]!.AsObject().Remove(field);
            var read = PickTowerDesign.Read(older.ToJsonString()).PickTowerSection;
            Assert.Equal(PickTowerSection.DefaultFrontWidth, read.FrontWidth);
            Assert.Equal(PickTowerSection.DefaultHeaderDepth, read.HeaderDepth);
            Assert.Equal(PickTowerSection.DefaultBeamHeaderDepth, read.BeamHeaderDepth);
        }

        [Fact]
        public void TheRegistryKnowsTheTowerAndAProjectWithoutItsSectionIsNeverSaved()
        {
            Assert.Equal("Torre de picking", SystemRegistry.Default.Get(RackSystemKind.PickTower).LibraryLabel);
            Assert.True(RackEmbedDocument.IsKnownKind("PICKTOWER"));
            var error = Assert.Throws<InvalidOperationException>(() => new RackProjectStore().Serialize(RackProject.ForPickTower(null)));
            Assert.Contains("la torre de picking", error.Message, StringComparison.Ordinal);
            Assert.True(RackDesignValidation.IsUsablePickTower(Full()));
            Assert.False(RackDesignValidation.IsUsablePickTower(Full() with { Fronts = 0 }));
            Assert.False(RackDesignValidation.IsUsablePickTower(null));
        }

        // ------------------------------------------------------------------ the envelope of each view

        [Fact]
        public void EveryViewCarriesTheSameEnvelopeButForItsViewAndSection()
        {
            var section = PickTowerExample.Create();
            var sheet = PickTowerSheetBuilder.Build(section, PickTowerViewSet.All);
            var design = PickTowerDesign.JsonOf(section);
            var embeds = sheet.Views.Select(view => new RackEmbedStore().Deserialize(PickTowerDesign.PayloadOf(design, "id-1", "Torre 1", view.Schematic))).ToList();

            Assert.All(embeds, embed =>
            {
                Assert.Equal(RackEmbedDocument.KindPickTower, embed.Kind);
                Assert.Equal("id-1", embed.Id);
                Assert.Equal("Torre 1", embed.Name);
                Assert.Equal(design, embed.Design);
            });
            Assert.Equal(new[] { ("corte", -1), ("cara", 0), ("cara", 1), ("planta-nivel", 1), ("planta-nivel", 2), ("planta-nivel", 3),
                ("planta-nivel", 4), ("posiciones", -1), ("estructura", -1) }, embeds.Select(embed => (embed.View, embed.Section)).ToArray());

            // None of the words a rack uses: the code shared by the racks never takes a view of the tower for one of a rack.
            Assert.DoesNotContain(embeds, embed => embed.View is RackEmbedDocument.ViewFrontal or RackEmbedDocument.ViewLateral or RackEmbedDocument.ViewPlanta);
            Assert.False(RackViewCodec.Decode(embeds[0].Kind, embeds[0].View, embeds[0].Section).HasAddress);

            Assert.Throws<ArgumentException>(() => PickTowerDesign.PayloadOf(" ", "id", "n", sheet.Views[0].Schematic));
            Assert.Throws<ArgumentException>(() => PickTowerDesign.PayloadOf(design, " ", "n", sheet.Views[0].Schematic));
        }

        [Fact]
        public void TheListOfTheWindowShowsTheTowerWithItsViews()
        {
            var section = PickTowerExample.Create();
            var design = PickTowerDesign.JsonOf(section);
            var embeds = PickTowerSheetBuilder.Build(section, PickTowerViewSet.All).Views
                .Select(view => new RackEmbedStore().Deserialize(PickTowerDesign.PayloadOf(design, "id-1", "Torre 1", view.Schematic)));

            var entry = Assert.Single(RackListBuilder.Build(embeds));
            Assert.Equal("Torre 1", entry.Name);
            Assert.Equal("Torre de picking", entry.KindLabel);
            Assert.Equal("cara ×2, corte, estructura, planta-nivel ×4, posiciones", entry.ViewsLabel);
            Assert.Equal(9, entry.ViewCount);
            Assert.Equal("Torre de picking", RackBomReadingRules.KindLabelOf(RackEmbedDocument.KindPickTower));
        }

        [Fact]
        public void TheAutomaticNameIsTorreN()
        {
            Assert.Equal("Torre", RackLogicalNameAllocator.PrefixOf(RackSystemKind.PickTower));
            Assert.Equal("Torre 1", RackLogicalNameAllocator.Next(RackSystemKind.PickTower, new[] { "Selectivo 4", "Torre de picking 9" }));
            Assert.Equal("Torre 4", RackLogicalNameAllocator.Next(RackSystemKind.PickTower, new[] { "Torre 1", "Torre 3" }));
            Assert.True(RackLogicalNameAllocator.IsUnassigned(RackSystemKind.PickTower, "  "));
            Assert.False(RackLogicalNameAllocator.IsUnassigned(RackSystemKind.PickTower, "Torre Norte"));
        }

        // ------------------------------------------------------------------ the copy

        [Fact]
        public void AnIndependentCopyCarriesItsNameInsideToo()
        {
            var wrapper = Wrapper(PickTowerDesign.JsonOf(Full()));
            wrapper["PickTower"]!["Futuro"] = "x";

            var copy = PickTowerDesign.Read(PickTowerDesign.Renamed(wrapper.ToJsonString(), "Torre 2"));
            Assert.Equal("Torre 2", copy.PickTowerSection.Name);
            AssertSameSection(Full() with { Name = "Torre 2" }, copy.PickTowerSection);
            Assert.Contains("\"Futuro\": \"x\"", PickTowerDesign.JsonOf(copy.PickTowerSection, copy), StringComparison.Ordinal);

            // A design that is not a tower is never copied as one.
            Assert.Throws<InvalidOperationException>(() => PickTowerDesign.Renamed("{\"Kind\": \"Cama\"}", "Torre 2"));
        }

        // ------------------------------------------------------------------ the BOM

        [Fact]
        public void TheBomIsTheLineOfHeadersTimesTheLinesWithThePiecesOfTheTableOfPieces()
        {
            var section = PickTowerExample.Create();
            var structure = PickTowerStructure.Of(section);
            var bom = PickTowerBom.Build(section);

            var line = Assert.Single(bom.Components);
            Assert.Equal(PickTowerBom.LineCategory, line.Category);
            Assert.Equal(section.Fronts + 1, line.Quantity);
            Assert.Equal(section.TotalDepth, line.Length);
            Assert.Null(line.ProfileId);
            Assert.Equal("Línea de cabeceras de la torre (684\" de fondo)", line.Description);

            // One piece per row of the table of pieces, in its order, with how many go in a line.
            Assert.Equal(structure.Counts.Select(count => (count.Name, count.PerLine)), line.Pieces.Select(piece => (piece.Category, piece.Quantity)));
            Assert.Equal(structure.Counts.Select(count => count.Name + " " + count.Size), line.Pieces.Select(piece => piece.Description));
            Assert.Equal(structure.Pieces.Select(piece => piece.BlockName).Distinct().OrderBy(n => n, StringComparer.Ordinal),
                line.Pieces.Select(piece => piece.ProfileId).OrderBy(n => n, StringComparer.Ordinal));

            // The flat total is every row of the table: per line × lines.
            Assert.Equal(structure.Counts.Select(count => count.Total), bom.Lines.Select(piece => (long)piece.Quantity));
            Assert.Equal(structure.Counts.Sum(count => count.Total), bom.TotalPieces);

            // The length of a piece: a header or a post, its height; the beam and a separator, how long they run.
            var beam = structure.Pieces.Single(piece => piece.Kind == PickTowerPieceKind.TunnelBeam);
            Assert.Equal(beam.Width, line.Pieces.Single(piece => piece.ProfileId == beam.BlockName).Length);
            var header = structure.Pieces.First(piece => piece.Kind == PickTowerPieceKind.PickHeader);
            Assert.Equal(header.Height, line.Pieces.Single(piece => piece.ProfileId == header.BlockName).Length);
            var post = structure.Pieces.First(piece => piece.Kind == PickTowerPieceKind.EdgePost);
            Assert.Equal(post.Height, PickTowerBom.LengthOf(post));
            var separator = structure.Pieces.First(piece => piece.Kind == PickTowerPieceKind.Separator);
            Assert.Equal(separator.Width, PickTowerBom.LengthOf(separator));

            Assert.Throws<ArgumentException>(() => PickTowerBom.Build(section with { Fronts = 0 }));
            Assert.Throws<ArgumentNullException>(() => PickTowerBom.Build(null));
        }

        // ------------------------------------------------------------------ the sheet with the name of the rack

        [Fact]
        public void TheSheetTakesTheNameOfTheRackAndKeepsItsGeometry()
        {
            var blank = PickTowerExample.Create() with { Name = " " };
            var sheet = PickTowerSheetBuilder.Build(blank, PickTowerViewSet.Lateral | PickTowerViewSet.Plans | PickTowerViewSet.Pieces);
            var named = PickTowerSheetBuilder.Named(sheet, "Torre 3");

            Assert.Equal("Torre 3", named.Section.Name);
            Assert.Equal(sheet.Views.Select(view => (view.Schematic.View, view.Schematic.Level)), named.Views.Select(view => (view.Schematic.View, view.Schematic.Level)));
            Assert.All(named.Views, view => Assert.Same(named.Section, view.Schematic.Section));
            Assert.Contains("Torre 3", named.Views[0].Schematic.Title, StringComparison.Ordinal);
            Assert.StartsWith(PickTowerBlockNames.Prefix + "Torre_3", PickTowerBlockNames.Suggest(named.Views[0].Schematic), StringComparison.Ordinal);
            Assert.Null(PickTowerDoorRules.RefusalOf(new PickTowerInsertRequest(1, default, named.Section, named)));

            // Only the texts change: the same curves and the same pieces, view by view.
            for (var i = 0; i < sheet.Views.Count; i++)
            {
                var before = sheet.Views[i].Schematic;
                var after = named.Views[i].Schematic;
                Assert.Equal(before.Curves.Select(curve => (curve.Role, string.Join(";", curve.Points))), after.Curves.Select(curve => (curve.Role, string.Join(";", curve.Points))));
                Assert.Equal(before.PiecesOrEmpty, after.PiecesOrEmpty);
            }

            // A sheet already of that name is the same sheet.
            Assert.Same(named, PickTowerSheetBuilder.Named(named, "Torre 3"));
            Assert.Throws<ArgumentNullException>(() => PickTowerSheetBuilder.Named(null, "x"));
        }

        [Fact]
        public void RackeditarSaysTheTowerDoesNotReopenYetAndHowToChangeIt()
        {
            Assert.Equal("la torre de picking 'Torre 1' todavia no se reabre para editarla en esta version. Para cambiarla, describe el corte en la "
                         + "pagina 'Torre de picking' (RACKTORRE), inserta la nueva y borra la anterior.", PickTowerDoorRules.NoEditText(" Torre 1 "));
            Assert.StartsWith("la torre de picking todavia no", PickTowerDoorRules.NoEditText(null), StringComparison.Ordinal);
        }
    }
}
