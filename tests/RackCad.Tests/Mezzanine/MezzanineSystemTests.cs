using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Text.Json;
using System.Text.Json.Nodes;
using RackCad.Application.Bom;
using RackCad.Application.Persistence;
using RackCad.Application.ProjectVariables;
using RackCad.Application.Systems.Mezzanine;
using RackCad.Application.Systems.Shared;
using RackCad.Application.Systems.Shared.Access;
using RackCad.Application.VentanaRackCad;
using RackCad.Domain.Systems.Mezzanine;
using RackCad.Domain.Systems.Shared;
using Xunit;

namespace RackCad.Tests
{
    /// <summary>
    /// I-78 (Lote 4, ADR-0075): the mezzanine as a saved rack, on the pattern of the picking tower (ADR-0073). Its document goes there and back
    /// with every field, its names on disk are frozen, a document it cannot trust is never read, its envelope keeps what the block had, an
    /// independent copy renames the floor inside and nothing else, its BOM is one mezzanine with the pieces of its layout, a block of the Lote 3
    /// is still read, and its name is the one of the page or the automatic «Mezzanine N».
    /// </summary>
    public class MezzanineSystemTests
    {
        private static readonly Guid Design = Guid.Parse("6f9619ff-8b86-4011-b42d-00c04fc964ff");

        // Every field away from the example: another name, deck, panel, spans, sides, steps and the four types of access.
        private static MezzanineFloor Full() => new MezzanineFloor(
            "Mezzanine Norte",
            Length: 600,
            Width: 288,
            Elevation: 132,
            Deck: MezzanineDeckType.Grating,
            PanelLength: 72,
            PanelWidth: 36,
            Support: MezzanineSupport.Structural,
            ColumnSpanX: 200,
            ColumnSpanY: 144,
            JoistSpacing: 40,
            GuardrailFront: true,
            GuardrailRight: false,
            GuardrailBack: true,
            GuardrailLeft: true,
            PostSpacing: 60,
            StairMaxRiser: 6.5,
            StairTread: 11.5,
            Accesses: new[]
            {
                new MezzanineAccess(MezzanineAccessType.Stair, MezzanineSide.Front, 24, 40),
                new MezzanineAccess(MezzanineAccessType.PalletGate, MezzanineSide.Back, 120, AccessStandards.PalletGateWidth),
                new MezzanineAccess(MezzanineAccessType.Ladder, MezzanineSide.Left, 60, AccessStandards.LadderWidth),
                new MezzanineAccess(MezzanineAccessType.Opening, MezzanineSide.Front, 300, 60),
            });

        private static void AssertSameFloor(MezzanineFloor expected, MezzanineFloor actual)
        {
            Assert.Equal(expected with { Accesses = null }, actual with { Accesses = null }); // the record by value, but for its list
            Assert.Equal(expected.AccessesOrEmpty, actual.AccessesOrEmpty);
        }

        private static JsonObject Wrapper(string designJson) => JsonNode.Parse(designJson)!.AsObject();

        private static RackEmbedDocument Envelope(MezzanineFloor floor, string id, string name, RackEmbedDocument source = null) =>
            new RackEmbedStore().Deserialize(MezzanineDesign.PayloadOf(MezzanineDesign.JsonOf(floor), id, name, source));

        // ------------------------------------------------------------------ the document

        [Fact]
        public void TheFloorGoesThereAndBackWithEveryField()
        {
            var floor = Full();
            Assert.True(MezzanineRules.IsValid(floor), string.Join(" | ", MezzanineRules.Check(floor).Select(issue => issue.Text)));
            var json = MezzanineDesign.JsonOf(floor);
            var project = MezzanineDesign.Read(json);

            Assert.Equal(RackSystemKind.Mezzanine, project.Kind);
            AssertSameFloor(floor, project.MezzanineFloor);

            // And again, from what was read: the same bytes.
            Assert.Equal(json, MezzanineDesign.JsonOf(project.MezzanineFloor, project));
        }

        [Fact]
        public void EveryFieldOfTheFloorHasItsPlaceInTheDocument()
        {
            // A field added to the floor and forgotten in the document would be dropped on save: this list is the alarm. When it fails, add
            // the field to MezzanineDocument (with its name on disk FROZEN from then on) and to Full().
            static string[] Settable(Type type) => type.GetProperties(BindingFlags.Public | BindingFlags.Instance)
                .Where(property => property.SetMethod != null).Select(property => property.Name).OrderBy(name => name, StringComparer.Ordinal).ToArray();

            Assert.Equal(new[] { "Accesses", "ColumnSpanX", "ColumnSpanY", "Deck", "Elevation", "GuardrailBack", "GuardrailFront", "GuardrailLeft",
                "GuardrailRight", "JoistSpacing", "Length", "Name", "PanelLength", "PanelWidth", "PostSpacing", "StairMaxRiser", "StairTread", "Support",
                "Width" }, Settable(typeof(MezzanineFloor)));
            Assert.Equal(new[] { "Offset", "Side", "Type", "Width" }, Settable(typeof(MezzanineAccess)));

            // The document has one of each, with the same name, plus its version and the fields it does not know.
            Assert.Equal(Settable(typeof(MezzanineFloor)).Concat(new[] { "ExtensionData", "SchemaVersion" }).OrderBy(n => n, StringComparer.Ordinal),
                Settable(typeof(MezzanineDocument)));
            Assert.Equal(Settable(typeof(MezzanineAccess)).Concat(new[] { "ExtensionData" }).OrderBy(n => n, StringComparer.Ordinal),
                Settable(typeof(MezzanineAccessDocument)));
        }

        [Fact]
        public void TheNamesOnDiskAreFrozen()
        {
            var wrapper = Wrapper(MezzanineDesign.JsonOf(Full()));
            Assert.Equal("Mezzanine", (string)wrapper["Kind"]!);

            var floor = wrapper["Mezzanine"]!.AsObject();
            Assert.Equal(new[] { "SchemaVersion", "Name", "Length", "Width", "Elevation", "Deck", "PanelLength", "PanelWidth", "Support", "ColumnSpanX",
                "ColumnSpanY", "JoistSpacing", "GuardrailFront", "GuardrailRight", "GuardrailBack", "GuardrailLeft", "PostSpacing", "StairMaxRiser",
                "StairTread", "Accesses" }, floor.Select(member => member.Key).ToArray());
            Assert.Equal("1.0", (string)floor["SchemaVersion"]!);
            Assert.Equal("Grating", (string)floor["Deck"]!);
            Assert.Equal("Structural", (string)floor["Support"]!);

            var access = floor["Accesses"]!.AsArray()[2]!.AsObject();
            Assert.Equal(new[] { "Type", "Side", "Offset", "Width" }, access.Select(member => member.Key).ToArray());
            Assert.Equal("Ladder", (string)access["Type"]!);
            Assert.Equal("Left", (string)access["Side"]!);

            // The enums are written by the NAME of their value, so those names are frozen too; and so are the kind, its number and the token.
            Assert.Equal(new[] { "Grating", "SteelDeckBoard", "Board" }, Enum.GetNames(typeof(MezzanineDeckType)));
            Assert.Equal(new[] { "OnRacks", "Structural" }, Enum.GetNames(typeof(MezzanineSupport)));
            Assert.Equal(new[] { "Stair", "PalletGate", "Ladder", "Opening" }, Enum.GetNames(typeof(MezzanineAccessType)));
            Assert.Equal(new[] { "Front", "Right", "Back", "Left" }, Enum.GetNames(typeof(MezzanineSide)));
            Assert.Equal(8, (int)RackSystemKind.Mezzanine);
            Assert.Equal("Mezzanine", RackSystemKind.Mezzanine.ToString());
            Assert.Equal("mezzanine", RackEmbedDocument.KindMezzanine);
            Assert.Equal("mezzanine-planta", MezzanineViewWords.Plan);
        }

        [Fact]
        public void TheSlotOfTheMezzanineIsNeverWrittenForAnotherKind()
        {
            var property = typeof(RackProjectDocument).GetProperty(nameof(RackProjectDocument.Mezzanine))!;
            var ignore = property.GetCustomAttribute<System.Text.Json.Serialization.JsonIgnoreAttribute>();
            Assert.NotNull(ignore);
            Assert.Equal(System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingNull, ignore!.Condition);
            Assert.DoesNotContain("Mezzanine", JsonSerializer.Serialize(new RackProjectDocument()), StringComparison.Ordinal);
        }

        [Fact]
        public void ADocumentItCannotTrustIsNeverRead()
        {
            var json = MezzanineDesign.JsonOf(Full());

            // A later major.
            var later = Wrapper(json);
            later["Mezzanine"]!["SchemaVersion"] = "2.0";
            Assert.Throws<InvalidOperationException>(() => MezzanineDesign.Read(later.ToJsonString()));

            // A required field missing: never a floor of zeros.
            var missing = Wrapper(json);
            missing["Mezzanine"]!.AsObject().Remove("Elevation");
            Assert.Contains("«Elevation»", Assert.Throws<InvalidOperationException>(() => MezzanineDesign.Read(missing.ToJsonString())).Message, StringComparison.Ordinal);
            var access = Wrapper(json);
            access["Mezzanine"]!["Accesses"]![1]!.AsObject().Remove("Offset");
            Assert.Contains("«Accesses[1].Offset»", Assert.Throws<InvalidOperationException>(() => MezzanineDesign.Read(access.ToJsonString())).Message, StringComparison.Ordinal);
            var accesses = Wrapper(json);
            accesses["Mezzanine"]!.AsObject().Remove("Accesses");
            Assert.Throws<InvalidOperationException>(() => MezzanineDesign.Read(accesses.ToJsonString()));

            // A value this version does not name, by number or by name.
            var number = Wrapper(json);
            number["Mezzanine"]!["Deck"] = 9;
            Assert.Throws<InvalidOperationException>(() => MezzanineDesign.Read(number.ToJsonString()));
            var name = Wrapper(json);
            name["Mezzanine"]!["Accesses"]![0]!["Type"] = "Elevator";
            Assert.Throws<InvalidOperationException>(() => MezzanineDesign.Read(name.ToJsonString()));
            var side = Wrapper(json);
            side["Mezzanine"]!["Accesses"]![0]!["Side"] = 7;
            Assert.Throws<InvalidOperationException>(() => MezzanineDesign.Read(side.ToJsonString()));

            // A wrapper of another kind, and the slot missing.
            var other = Wrapper(json);
            other["Kind"] = "Cama";
            Assert.Throws<InvalidOperationException>(() => MezzanineDesign.Read(other.ToJsonString()));
            var empty = Wrapper(json);
            empty.Remove("Mezzanine");
            Assert.Throws<InvalidOperationException>(() => MezzanineDesign.Read(empty.ToJsonString()));
            Assert.Throws<InvalidOperationException>(() => MezzanineDesign.Read("{"));
            Assert.Throws<InvalidOperationException>(() => MezzanineDesign.Read(" "));
        }

        [Fact]
        public void TheFieldsItDoesNotKnowSurviveTheUpdate()
        {
            var wrapper = Wrapper(MezzanineDesign.JsonOf(Full()));
            wrapper["Mezzanine"]!["Futuro"] = 7;
            var project = MezzanineDesign.Read(wrapper.ToJsonString());
            Assert.Contains("\"Futuro\": 7", MezzanineDesign.JsonOf(project.MezzanineFloor with { Elevation = 140 }, project), StringComparison.Ordinal);
        }

        [Fact]
        public void TheFieldsALaterVersionKeepsInAnAccessSurviveTheUpdateOrTheUpdateIsRefused()
        {
            // Review of Lote 4: a 1.1 mezzanine with a field inside an access; this version updates its size: the field stays with its access.
            var wrapper = Wrapper(MezzanineDesign.JsonOf(Full()));
            wrapper["Mezzanine"]!["SchemaVersion"] = "1.1";
            wrapper["Mezzanine"]!["Accesses"]![0]!["Handrail"] = "Doble";
            var project = MezzanineDesign.Read(wrapper.ToJsonString());

            var updated = Wrapper(MezzanineDesign.JsonOf(project.MezzanineFloor with { Elevation = 140, Accesses = project.MezzanineFloor.Accesses
                .Select((access, i) => i == 0 ? access with { Offset = 30 } : access).ToArray() }, project));
            Assert.Equal("Doble", (string)updated["Mezzanine"]!["Accesses"]![0]!["Handrail"]!);
            Assert.Null(updated["Mezzanine"]!["Accesses"]![1]!["Handrail"]);
            Assert.Equal("1.1", (string)updated["Mezzanine"]!["SchemaVersion"]!);
            Assert.Equal(30, (double)updated["Mezzanine"]!["Accesses"]![0]!["Offset"]!);

            // Another access added, one taken away, or another type in its place: guessing where the field goes would be wrong, losing it too.
            var floor = project.MezzanineFloor;
            var more = floor with { Accesses = floor.Accesses.Concat(new[] { MezzanineExample.NewAccess(MezzanineAccessType.Opening) }).ToArray() };
            var fewer = floor with { Accesses = floor.Accesses.Skip(1).ToArray() };
            var other = floor with { Accesses = floor.Accesses.Select((access, i) => i == 0 ? access with { Type = MezzanineAccessType.Opening } : access).ToArray() };
            foreach (var changed in new[] { more, fewer, other })
                Assert.Equal(MezzanineDocument.NestedUnknownText, Assert.Throws<InvalidOperationException>(() => MezzanineDesign.JsonOf(changed, project)).Message);

            // Without such fields the accesses change freely.
            var plain = MezzanineDesign.Read(MezzanineDesign.JsonOf(Full()));
            Assert.Equal(3, MezzanineDesign.Read(MezzanineDesign.JsonOf(fewer, plain)).MezzanineFloor.Accesses.Count);
        }

        [Fact]
        public void TheRegistryKnowsTheMezzanineAndAProjectWithoutItsFloorIsNeverSaved()
        {
            Assert.Equal("Mezzanine", SystemRegistry.Default.Get(RackSystemKind.Mezzanine).LibraryLabel);
            Assert.True(RackEmbedDocument.IsKnownKind("MEZZANINE"));
            var error = Assert.Throws<InvalidOperationException>(() => new RackProjectStore().Serialize(RackProject.ForMezzanine(null)));
            Assert.Contains("el mezzanine", error.Message, StringComparison.Ordinal);
            Assert.True(RackDesignValidation.IsUsableMezzanine(Full()));
            Assert.False(RackDesignValidation.IsUsableMezzanine(Full() with { Length = 0 }));
            Assert.False(RackDesignValidation.IsUsableMezzanine(null));
        }

        // ------------------------------------------------------------------ the envelope

        [Fact]
        public void TheEnvelopeIsARackOfItsOwnWordAndKeepsWhatTheBlockHad()
        {
            var design = MezzanineDesign.JsonOf(Full());
            var embed = new RackEmbedStore().Deserialize(MezzanineDesign.PayloadOf(design, Design.ToString(), "Mezzanine 1"));

            Assert.Equal(RackEmbedDocument.KindMezzanine, embed.Kind);
            Assert.Equal(Design.ToString(), embed.Id);
            Assert.Equal("Mezzanine 1", embed.Name);
            Assert.Equal(MezzanineViewWords.Plan, embed.View);
            Assert.Equal(-1, embed.Section);
            Assert.Equal(design, embed.Design);
            Assert.Null(embed.CustomProperties);

            // None of the words a rack uses: the code shared by the racks never takes the plan of a mezzanine for the planta of a rack.
            Assert.False(embed.View is RackEmbedDocument.ViewFrontal or RackEmbedDocument.ViewLateral or RackEmbedDocument.ViewPlanta);
            Assert.False(RackViewCodec.Decode(embed.Kind, embed.View, embed.Section).HasAddress);

            // An update passes the envelope the block had: its custom properties and its unknown fields survive.
            var source = new RackEmbedStore().Deserialize(
                "{\"SchemaVersion\": \"1.0\", \"Kind\": \"mezzanine\", \"Id\": \"" + Design + "\", \"CustomProperties\": {\"Cliente\": \"A\"}, \"Futuro\": 1}");
            var kept = Envelope(Full(), Design.ToString(), "Mezzanine 1", source);
            Assert.Contains("Cliente", kept.CustomProperties!.Value.GetRawText(), StringComparison.Ordinal);
            Assert.True(kept.ExtensionData!.ContainsKey("Futuro"));

            Assert.Throws<ArgumentException>(() => MezzanineDesign.PayloadOf(" ", "id", "n"));
            Assert.Throws<ArgumentException>(() => MezzanineDesign.PayloadOf(design, " ", "n"));
        }

        [Fact]
        public void TheListOfTheWindowAndThePropertiesNameTheMezzanine()
        {
            var entry = Assert.Single(RackListBuilder.Build(new[] { Envelope(Full(), Design.ToString(), "Mezzanine 1") }));
            Assert.Equal("Mezzanine 1", entry.Name);
            Assert.Equal("Mezzanine", entry.KindLabel);
            Assert.Equal("mezzanine-planta", entry.ViewsLabel);
            Assert.Equal("Mezzanine", RackBomReadingRules.KindLabelOf(RackEmbedDocument.KindMezzanine));

            Assert.Equal("Planta del mezzanine", MezzanineViewWords.LabelOf("MEZZANINE-PLANTA"));
            Assert.Null(MezzanineViewWords.LabelOf(RackEmbedDocument.ViewPlanta));
            var labelOf = typeof(RackPropertiesRules).GetMethod("LabelOf", BindingFlags.NonPublic | BindingFlags.Static)!;
            Assert.Equal("Planta del mezzanine", labelOf.Invoke(null, new object[] { MezzanineViewWords.Plan, -1 }));
            Assert.Equal("Vista en planta", labelOf.Invoke(null, new object[] { RackEmbedDocument.ViewPlanta, -1 }));
        }

        // ------------------------------------------------------------------ the name

        [Fact]
        public void TheNameThePageStartsWithStandsForTheAutomaticOne()
        {
            Assert.Equal(MezzanineExample.Name, MezzanineExample.Create().Name);
            Assert.Equal("Mezzanine", RackLogicalNameAllocator.PrefixOf(RackSystemKind.Mezzanine));
            Assert.True(RackLogicalNameAllocator.IsUnassigned(RackSystemKind.Mezzanine, " MEZZANINE 1 "));
            Assert.True(RackLogicalNameAllocator.IsUnassigned(RackSystemKind.Mezzanine, "  "));
            // Review of Lote 4: «Mezzanine 1», the first automatic name, is a name the user can type.
            Assert.False(RackLogicalNameAllocator.IsUnassigned(RackSystemKind.Mezzanine, " Mezzanine 1 "));
            Assert.Equal("Mezzanine 1", RackLogicalNameAllocator.ForNewRack(RackSystemKind.Mezzanine, MezzanineExample.Name, Array.Empty<string>()));
            Assert.Equal("Mezzanine 2", RackLogicalNameAllocator.ForNewRack(RackSystemKind.Mezzanine, MezzanineExample.Name, new[] { "Mezzanine 1" }));
            Assert.Equal("Mezzanine Norte", RackLogicalNameAllocator.ForNewRack(RackSystemKind.Mezzanine, "Mezzanine Norte", new[] { "Mezzanine 1" }));
            // Only for a mezzanine: «MEZZANINE 1» typed for another kind is a name.
            Assert.False(RackLogicalNameAllocator.IsUnassigned(RackSystemKind.Cama, "MEZZANINE 1"));
        }

        [Fact]
        public void AnUpdateKeepsTheNameTheRackHadUnlessThePageSaysAnother()
        {
            var rack = MezzanineKeptReader.Read(new RackEmbedStore().Serialize(Envelope(Full(), Design.ToString(), "Mezzanine 3")), null, out _, out _);
            var never = new Func<string>(() => throw new InvalidOperationException("an update of a rack never gives a new automatic name"));

            Assert.Equal("Mezzanine Sur", MezzanineKeptReader.NameOnUpdate(" Mezzanine Sur ", rack, never));
            Assert.Equal("Mezzanine 3", MezzanineKeptReader.NameOnUpdate(" ", rack, never));
            Assert.Equal("Mezzanine 3", MezzanineKeptReader.NameOnUpdate(MezzanineExample.Name, rack, never));

            // A rack the list renamed «MEZZANINE 1», the name the page starts with, keeps it: an update never renumbers a rack.
            var first = MezzanineKeptReader.Read(new RackEmbedStore().Serialize(Envelope(Full(), Design.ToString(), "MEZZANINE 1")), null, out _, out _);
            Assert.True(RackLogicalNameAllocator.IsUnassigned(RackSystemKind.Mezzanine, first.Name));
            Assert.Equal("MEZZANINE 1", MezzanineKeptReader.NameOnUpdate(MezzanineExample.Name, first, never));

            // Review of Lote 4: the page that says «Mezzanine 1» renames the rack «Bodega».
            var bodega = MezzanineKeptReader.Read(new RackEmbedStore().Serialize(Envelope(Full(), Design.ToString(), "Bodega")), null, out _, out _);
            Assert.Equal("Mezzanine 1", MezzanineKeptReader.NameOnUpdate("Mezzanine 1", bodega, never));

            // A block of the Lote 3: its own name, or the automatic one when it had the one of the page.
            var lot3 = MezzanineKeptReader.Read(null, MezzanineFloorCodec.Write(Full(), Design), out _, out _);
            Assert.Equal("Mezzanine Norte", MezzanineKeptReader.NameOnUpdate(null, lot3, () => "Mezzanine 4"));
            var lot3Example = MezzanineKeptReader.Read(null, MezzanineFloorCodec.Write(MezzanineExample.Create(), Design), out _, out _);
            Assert.Equal("Mezzanine 4", MezzanineKeptReader.NameOnUpdate(null, lot3Example, () => "Mezzanine 4"));
        }

        [Fact]
        public void ANewMezzanineNeverTakesTheNameOfARackOfTheDrawing()
        {
            var names = new[] { "Mezzanine 1", "Mezzanine 2", "Selectivo 4" };
            Assert.Equal("Mezzanine 3", MezzanineKeptReader.NameForInsert(MezzanineExample.Name, names));
            Assert.Equal("Mezzanine 3", MezzanineKeptReader.NameForInsert(" ", names));
            Assert.Equal("Mezzanine Norte", MezzanineKeptReader.NameForInsert(" Mezzanine Norte ", names));
            Assert.Equal("Mezzanine 7", MezzanineKeptReader.NameForInsert("Mezzanine 7", names));

            // Review of Lote 4: the page brought «Mezzanine 2» and inserts another: a new rack, a new name; any kind, any capitals.
            Assert.Equal("Mezzanine 3", MezzanineKeptReader.NameForInsert("Mezzanine 2", names));
            Assert.Equal("Mezzanine 3", MezzanineKeptReader.NameForInsert(" selectivo 4 ", names));
            Assert.Equal("Mezzanine 1", MezzanineKeptReader.NameForInsert(MezzanineExample.Name, null));
        }

        [Fact]
        public void ThePlanTakesTheNameOfTheRackAndKeepsItsGeometry()
        {
            var drawing = MezzanineDrawing.Of(MezzanineExample.Create());
            Assert.Same(drawing, MezzanineDesign.DrawingNamed(drawing, MezzanineExample.Name));

            var named = MezzanineDesign.DrawingNamed(drawing, "Mezzanine 2");
            Assert.Equal("Mezzanine 2", named.Floor.Name);
            Assert.Equal("Mezzanine 2", named.Plan.Title);
            Assert.Same(named.Floor, named.Layout.Floor);
            Assert.Null(MezzanineDoorRules.RefusalOf(new MezzanineInsertRequest(1, default, named)));

            // Only the title changes: the same curves and the same blocks.
            Assert.Equal(drawing.Plan.Curves.Select(curve => (curve.Role, string.Join(";", curve.Points))),
                named.Plan.Curves.Select(curve => (curve.Role, string.Join(";", curve.Points))));
            Assert.Equal(drawing.Plan.Blocks, named.Plan.Blocks);
            Assert.Equal(drawing.Plan.Texts.Count, named.Plan.Texts.Count);
            Assert.Throws<ArgumentNullException>(() => MezzanineDesign.DrawingNamed(null, "x"));
        }

        // ------------------------------------------------------------------ what a block keeps

        [Fact]
        public void TheEnvelopeOfTheRackWinsAndABlockOfTheLot3IsStillRead()
        {
            var store = new RackEmbedStore();
            var envelope = store.Serialize(Envelope(Full(), Design.ToString(), "Mezzanine 7"));

            var rack = MezzanineKeptReader.Read(envelope, MezzanineFloorCodec.Write(MezzanineExample.Create(), Guid.NewGuid()), out var problem, out _);
            Assert.Equal(MezzanineKeptProblem.None, problem);
            Assert.True(rack.IsRack);
            Assert.Equal(Design, rack.Design);
            Assert.Equal("Mezzanine 7", rack.Name);
            Assert.Equal("Mezzanine 7", rack.Floor.Name); // the name of the envelope, the one the list renames
            AssertSameFloor(Full() with { Name = "Mezzanine 7" }, rack.Floor);
            Assert.NotNull(rack.Project);

            var lot3 = MezzanineKeptReader.Read(null, MezzanineFloorCodec.Write(Full(), Design), out problem, out _);
            Assert.Equal(MezzanineKeptProblem.None, problem);
            Assert.False(lot3.IsRack);
            Assert.Equal(Design, lot3.Design);
            AssertSameFloor(Full(), lot3.Floor);
        }

        [Fact]
        public void ABlockThatKeepsNoMezzanineOrOneItCannotReadIsNeverTaken()
        {
            var store = new RackEmbedStore();
            Assert.Null(MezzanineKeptReader.Read(null, null, out var problem, out _));
            Assert.Equal(MezzanineKeptProblem.NotAMezzanine, problem);

            // A rack of another kind: not a mezzanine, even with a design of the Lote 3 under it.
            var cama = store.Serialize(new RackEmbedDocument { Kind = RackEmbedDocument.KindCama, Id = Design.ToString(), Design = "{}" });
            Assert.Null(MezzanineKeptReader.Read(cama, MezzanineFloorCodec.Write(Full(), Design), out problem, out _));
            Assert.Equal(MezzanineKeptProblem.NotAMezzanine, problem);

            // A mezzanine of a later version, an identity that is not one, an envelope that does not parse, a damaged design of the Lote 3.
            var later = Wrapper(MezzanineDesign.JsonOf(Full()));
            later["Mezzanine"]!["SchemaVersion"] = "2.0";
            var laterEnvelope = store.Serialize(new RackEmbedDocument { Kind = "MEZZANINE", Id = Design.ToString(), Design = later.ToJsonString() });
            Assert.Null(MezzanineKeptReader.Read(laterEnvelope, null, out problem, out var detail));
            Assert.Equal(MezzanineKeptProblem.Unreadable, problem);
            Assert.StartsWith(MezzanineKeptReader.UnreadableText, detail, StringComparison.Ordinal);

            var badId = store.Serialize(Envelope(Full(), "no-es-guid", "Mezzanine 1"));
            Assert.Null(MezzanineKeptReader.Read(badId, null, out problem, out _));
            Assert.Equal(MezzanineKeptProblem.Unreadable, problem);

            // An envelope of a later major says it is a mezzanine: one this version cannot read. A text that is no envelope is no mezzanine;
            // neither falls back to the design of the Lote 3 under it.
            var laterMajor = store.Serialize(Envelope(Full(), Design.ToString(), "Mezzanine 1")).Replace("\"SchemaVersion\":\"1.0\"", "\"SchemaVersion\":\"9.0\"");
            Assert.Contains("9.0", laterMajor, StringComparison.Ordinal);
            Assert.Null(MezzanineKeptReader.Read(laterMajor, MezzanineFloorCodec.Write(Full(), Design), out problem, out detail));
            Assert.Equal(MezzanineKeptProblem.Unreadable, problem);
            Assert.Equal(MezzanineKeptReader.UnreadableText, detail);
            Assert.Null(MezzanineKeptReader.Read("{ no", MezzanineFloorCodec.Write(Full(), Design), out problem, out _));
            Assert.Equal(MezzanineKeptProblem.NotAMezzanine, problem);

            Assert.Null(MezzanineKeptReader.Read(null, "{\"Schema\":\"rackcad-mezzanine/v9\"}", out problem, out detail));
            Assert.Equal(MezzanineKeptProblem.Unreadable, problem);
            Assert.False(string.IsNullOrWhiteSpace(detail));
        }

        // ------------------------------------------------------------------ the copy

        [Fact]
        public void ACopyKeepsEveryFieldOfALaterVersionAtEveryDepth()
        {
            // The rule of the tower (review of I-79 Lote 4): a 1.1 mezzanine with a field in an access, copied by this version: the name
            // changes, nothing else.
            var wrapper = Wrapper(MezzanineDesign.JsonOf(Full()));
            wrapper["Mezzanine"]!["SchemaVersion"] = "1.1";
            wrapper["Mezzanine"]!["Accesses"]![0]!["Handrail"] = "Doble";
            wrapper["Mezzanine"]!["Futuro"] = 3;
            wrapper["Futuro"] = true;

            var copy = Wrapper(MezzanineDesign.Renamed(wrapper.ToJsonString(), "Mezzanine Norte - copia"));
            Assert.Equal("Mezzanine Norte - copia", (string)copy["Mezzanine"]!["Name"]!);
            Assert.Equal("Mezzanine Norte - copia", MezzanineDesign.Read(copy.ToJsonString()).MezzanineFloor.Name);
            copy["Mezzanine"]!["Name"] = "Mezzanine Norte";
            Assert.True(JsonNode.DeepEquals(wrapper, copy));

            // The names as the store reads them, ignoring case.
            var lower = Wrapper(MezzanineDesign.JsonOf(Full()));
            var floor = lower["Mezzanine"]!.AsObject();
            lower.Remove("Mezzanine");
            floor.Remove("Name");
            floor["name"] = "Mezzanine Norte";
            lower["mezzanine"] = floor;
            var renamed = Wrapper(MezzanineDesign.Renamed(lower.ToJsonString(), "Mezzanine 9"));
            Assert.Equal("Mezzanine 9", (string)renamed["mezzanine"]!["name"]!);

            // A design that is not a mezzanine is never copied as one.
            Assert.Throws<InvalidOperationException>(() => MezzanineDesign.Renamed("{\"Kind\": \"Cama\"}", "Mezzanine 2"));
        }

        [Fact]
        public void RackduplicarTakesAMezzanineAsOneRack()
        {
            var embed = Envelope(Full(), Design.ToString(), "Mezzanine 1");
            var definitions = new[] { new RackPhysicalDefinitionSnapshot("D0", new RackEmbedStore().Serialize(embed), "RACKCAD_MEZZANINE_Mezzanine_1") };
            var selection = new[] { new RackPhysicalReferenceSnapshot("R0", isBlockReference: true, isInModelSpace: true, "D0") };

            var plan = RackDuplicationPlan.Build(selection, definitions, kind => string.Equals(kind, RackEmbedDocument.KindMezzanine, StringComparison.OrdinalIgnoreCase));

            Assert.True(plan.IsSuccess, string.Join(" | ", plan.Errors));
            var group = Assert.Single(plan.Groups);
            Assert.Equal("Mezzanine 1", group.BaseName);
            Assert.Single(group.Definitions);
        }

        // ------------------------------------------------------------------ the BOM

        [Fact]
        public void TheBomIsOneMezzanineWithThePiecesOfItsLayout()
        {
            var floor = MezzanineExample.Create();
            var layout = MezzanineLayoutBuilder.Build(floor);
            var bom = MezzanineBom.Build(floor);

            var mezzanine = Assert.Single(bom.Components);
            Assert.Equal(MezzanineBom.ComponentCategory, mezzanine.Category);
            Assert.Equal(1, mezzanine.Quantity);
            Assert.Null(mezzanine.ProfileId);
            Assert.Equal("Mezzanine de 480\" x 240\" a 120\", lámina con tablero, estructura propia", mezzanine.Description);

            BomLine Piece(string description) => Assert.Single(mezzanine.Pieces, piece => piece.Description == description);

            // The same numbers the page lists.
            var panel = Piece("Panel de lámina con tablero de 96\" x 48\"");
            Assert.Equal(layout.Deck.Panels, panel.Quantity);
            Assert.Equal("MEZZANINE_PANEL_LAMINA_TABLERO_96X48", panel.ProfileId);
            var column = Piece("Columna de 120\"");
            Assert.Equal(layout.Structure.Columns, column.Quantity);
            Assert.Equal(MezzaninePlan.ColumnBlock, column.ProfileId);
            Assert.Equal(120, column.Length);
            Assert.Equal(layout.Structure.Columns, Piece("Placa base").Quantity);
            Assert.Equal(4 * layout.Structure.Columns, Piece("Ancla (provisional)").Quantity);
            Assert.Equal(layout.Structure.MainBeams, Assert.Single(mezzanine.Pieces, piece => piece.Description.StartsWith("Viga principal", StringComparison.Ordinal)).Quantity);
            Assert.Equal(layout.Structure.Joists, Assert.Single(mezzanine.Pieces, piece => piece.Description.StartsWith("Viga secundaria", StringComparison.Ordinal)).Quantity);
            var post = Piece("Poste de barandal de 42\"");
            Assert.Equal(layout.Posts.Count, post.Quantity);
            Assert.Equal(AccessBlocks.GuardrailPost, post.ProfileId);
            Assert.Equal(layout.GuardrailLength, Piece("Pasamanos (largo total)").Length);
            Assert.Equal(1, Piece("Rodapié (largo total)").Quantity);

            var stair = layout.Of(MezzanineAccessType.Stair).Single().Stair;
            Assert.Equal(stair.Stringers, mezzanine.Pieces.Where(piece => piece.Category == "Escalera" && piece.Description.StartsWith("Zanca", StringComparison.Ordinal)).Sum(piece => piece.Quantity));
            Assert.Equal(stair.Treads, Piece("Huella de 36\"").Quantity);
            var gate = Assert.Single(mezzanine.Pieces, piece => piece.Category == "Puerta de tarima");
            Assert.Equal(1, gate.Quantity);
            Assert.Equal(AccessBlocks.PalletGate, gate.ProfileId);

            // The flat total is the pieces of the one mezzanine.
            Assert.Equal(mezzanine.Pieces.Sum(piece => piece.Quantity), bom.TotalPieces);

            Assert.Throws<ArgumentException>(() => MezzanineBom.Build(floor with { Length = 0 }));
            Assert.Throws<ArgumentNullException>(() => MezzanineBom.Build(null));
        }

        [Fact]
        public void AFloorOnRacksCountsNoStructureAndTwoEqualAccessesAreOneLine()
        {
            var floor = MezzanineExample.Create() with
            {
                Support = MezzanineSupport.OnRacks,
                Accesses = new[]
                {
                    new MezzanineAccess(MezzanineAccessType.Ladder, MezzanineSide.Front, 40, AccessStandards.LadderWidth),
                    new MezzanineAccess(MezzanineAccessType.Ladder, MezzanineSide.Back, 40, AccessStandards.LadderWidth),
                },
            };
            Assert.True(MezzanineRules.IsValid(floor), string.Join(" | ", MezzanineRules.Check(floor).Select(issue => issue.Text)));
            var layout = MezzanineLayoutBuilder.Build(floor);
            var mezzanine = Assert.Single(MezzanineBom.Build(floor).Components);

            Assert.DoesNotContain(mezzanine.Pieces, piece => piece.Category == "Estructura");
            var ladder = layout.Of(MezzanineAccessType.Ladder).First().Ladder;
            var rails = Assert.Single(mezzanine.Pieces, piece => piece.Description.StartsWith("Larguero de escala", StringComparison.Ordinal));
            Assert.Equal(2 * ladder.SideRails, rails.Quantity);
            Assert.Equal(AccessBlocks.Ladder, rails.ProfileId);
            Assert.Equal(2 * ladder.Rungs, Assert.Single(mezzanine.Pieces, piece => piece.Description.StartsWith("Peldaño", StringComparison.Ordinal)).Quantity);
        }

        [Fact]
        public void TheTotalOfTheDrawingNeverMergesTwoMezzaninesWithAnotherFloor()
        {
            // Review of Lote 4: the grand total merges components with the same parts and does not read descriptions; another deck or another
            // panel is another part.
            var steel = MezzanineExample.Create();
            var floors = new[] { steel, steel with { Deck = MezzanineDeckType.Grating }, steel with { PanelLength = 96, PanelWidth = 48.5 }, steel };
            var total = ConsolidatedBomBuilder.Build(floors.Select((floor, i) => new ConsolidatedRackBom
                { Name = "Mezzanine " + (i + 1), Kind = RackEmbedDocument.KindMezzanine, Copies = 1, Bom = MezzanineBom.Build(floor) })).GrandTotal;

            Assert.Equal(new[] { 2, 1, 1 }, total.Components.Select(component => component.Quantity).OrderByDescending(q => q).ToArray());
            Assert.Contains(total.Components, component => component.Description.Contains("rejilla", StringComparison.Ordinal));
            Assert.Equal(new[] { "MEZZANINE_PANEL_LAMINA_TABLERO_96X48", "MEZZANINE_PANEL_TABLERO_72X36", "MEZZANINE_PANEL_REJILLA_96X48.5" },
                new[] { steel, steel with { Deck = MezzanineDeckType.Board, PanelLength = 72, PanelWidth = 36 }, steel with { Deck = MezzanineDeckType.Grating, PanelWidth = 48.5 } }
                    .Select(MezzanineBom.PanelIdOf).ToArray());
        }

        [Fact]
        public void TheBomOfTheWindowQuotesTwoMezzaninesAsTwoRacks()
        {
            var facts = new[]
                {
                    Envelope(MezzanineExample.Create(), Design.ToString(), "Mezzanine 1"),
                    Envelope(MezzanineExample.Create() with { Elevation = 144 }, Guid.NewGuid().ToString(), "Mezzanine 2"),
                }
                .Select((embed, i) => new RackBomViewFact("H" + i, "B" + i, embed, 1))
                .ToList();

            var reading = RackBomReadingRules.Compose(1, null, "d", facts, ProjectVariablesReadResult.Absent(), _ => new MezzanineBomKind());

            Assert.Equal(new[] { "Mezzanine 1", "Mezzanine 2" }, reading.Racks.Select(rack => rack.Name).OrderBy(name => name, StringComparer.Ordinal));
            Assert.All(reading.Racks, rack => Assert.Equal(RackBomRackState.Quoted, rack.State));
            Assert.Empty(reading.Refusals);
        }

        // The kind of the BOM of a mezzanine as the window reads it (the handler of the Plugin does the same through MezzanineKindHandler).
        private sealed class MezzanineBomKind : IRackBomKind
        {
            public string Label => "Mezzanine";
            public string BlockedReason(RackEmbedDocument embed, ProjectVariablesDocument variables) => null;
            public BomBuildResult Build(RackEmbedDocument embed, ProjectVariablesDocument variables)
                => BomBuildResult.Success(MezzanineBom.Build(MezzanineDesign.Read(embed.Design).MezzanineFloor));
        }

        // ------------------------------------------------------------------ what the page and the command line say

        [Fact]
        public void TheAnswersSayItIsARackOfTheDrawing()
        {
            var inserted = MezzanineDoorRules.Inserted(5, "RACKCAD_MEZZANINE_Mezzanine_2", "r", false, 0, Design, " Mezzanine 2 ");
            Assert.Equal("AutoCAD insertó el mezzanine «Mezzanine 2» como el bloque «RACKCAD_MEZZANINE_Mezzanine_2». " + MezzanineDoorRules.SavedText
                         + " La página queda ligada a él: «Actualizar en el dibujo» lo redibuja en su lugar. Un «U» lo deshace.", inserted.Message);
            Assert.Equal(Design, inserted.Design);

            Assert.Contains("Desde ahora es un rack del dibujo", MezzanineDoorRules.Updated(6, "B", 1, "r", false, 0, Design, becameRack: true).Message);
            Assert.DoesNotContain("Desde ahora", MezzanineDoorRules.Updated(6, "B", 1, "r", false, 0, Design).Message);

            Assert.Equal("el mezzanine 'Mezzanine 1' se cambia en la pagina 'Mezzanine' (RACKMEZZANINE): pulsa 'Traer del dibujo...', eligelo, "
                         + "cambialo y pulsa 'Actualizar en el dibujo'.", MezzanineDoorRules.NoEditText(" Mezzanine 1 "));
            Assert.StartsWith("el mezzanine se cambia", MezzanineDoorRules.NoEditText(null), StringComparison.Ordinal);
            Assert.Equal("el mezzanine no se acomoda en el almacén (RACKLAYOUT): es un piso sobre los racks, no un rack con su planta.",
                MezzanineDoorRules.NoWarehouseText);
        }
    }
}
