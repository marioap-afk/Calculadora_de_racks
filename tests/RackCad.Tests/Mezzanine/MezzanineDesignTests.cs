using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json;
using System.Text.Json.Nodes;
using RackCad.Application.Persistence;
using RackCad.Application.Systems.Mezzanine;
using RackCad.Application.Systems.Shared;
using RackCad.Domain.Systems.Mezzanine;
using RackCad.Domain.Systems.Shared;
using Xunit;

namespace RackCad.Tests
{
    /// <summary>
    /// I-78 (Lote 5, ADR-0077): a mezzanine saved and read back. Every field travels, a field missing or a later version is never read as something
    /// else, and each view says which one it is with words no other rack uses.
    /// </summary>
    public class MezzanineDesignTests
    {
        private static readonly JsonSerializerOptions Plain = new JsonSerializerOptions { IncludeFields = false };

        /// <summary>A mezzanine with every field away from its default, at least once.</summary>
        private static MezzanineRack Full()
        {
            var rack = MezzanineTestKit.Example();
            rack = MezzanineEditing.WithCellLength(rack, new[] { 3 }, 60);
            rack = MezzanineEditing.WithAisle(rack, 2, aisle => aisle with { Use = MezzanineAisleUse.Separator, Width = 8 });
            rack = MezzanineEditing.WithAisle(rack, 3, aisle => aisle with { Support = MezzanineAisleSupport.Beam, Joists = new MezzanineJoists(true, 5, 20) });
            rack = MezzanineEditing.WithAisleFloor(rack, new[] { (0, 1), (3, 4) }, 1, true);
            rack = MezzanineEditing.WithBeam(rack, new[] { (2, 7) }, 1, MezzanineFace.Down, MezzanineBeam.Tube);
            rack = MezzanineEditing.WithType(rack, "m2", type => type with
            {
                Source = new MezzanineLevelSource(MezzanineSourceKind.Selective, "abc", 2, "Selectivo «Rack 1», frente 2"),
                SourceLevels = new[] { new MezzanineSourceLevel(12.5, MezzanineBeam.Tube, 4, MezzanineSurface.Grating), new MezzanineSourceLevel(60, MezzanineBeam.Step, 5, MezzanineSurface.Mdf) }, Inside = new[] { MezzanineInside.Yes, MezzanineInside.No, MezzanineInside.Automatic },
            });
            rack = MezzanineEditing.WithType(rack, "m1", type => type with { Source = new MezzanineLevelSource(MezzanineSourceKind.Template, "T1", 0, "Plantilla") });
            rack = MezzanineEditing.WithLevel(rack, "m1", 1, 2, _ => new MezzanineLevel(16, MezzanineBeam.WithAngle, 5, MezzanineSurface.Sheet));
            rack = MezzanineEditing.WithFloor(rack, 1, floor => floor with { Deck = MezzanineDeck.Grating, BeamPeralte = 5.5 });
            rack = MezzanineEditing.WithFrame(rack, "c2", frame => frame with { AutoHeight = false, Height = 360 });
            rack = MezzanineTestKit.Line(rack, 3, line => line with { RailLeft = false, OtherPosts = new[] { 1, 13 }, Depth = 42 });
            rack = MezzanineTestKit.Ends(rack, 4, MezzanineEnd.Wall, MezzanineEnd.Railing);
            rack = MezzanineEditing.WithAisleEnds(rack, new[] { 5 }, MezzanineSide.Right, new[] { 1 }, MezzanineEnd.Elevator);
            rack = MezzanineEditing.WithFrontEnd(rack, new[] { (0, 2, MezzanineFace.Up) }, MezzanineRails.Ground, MezzanineEnd.Entrance);
            rack = MezzanineEditing.WithFrontEnd(rack, new[] { (5, 4, MezzanineFace.Down) }, 1, MezzanineEnd.Mezzanine);
            return rack with
            {
                Name = "Mezzanine Norte", Net = true, LastLineId = 9, SeparatorsPerFrame = 4, Grating = new MezzanineGrating(40, 3),
                Dimensions = DimensionDetail.Detailed, DimensionViews = DimensionViewVisibility.Frontal | DimensionViewVisibility.Planta,
                InsideJoists = new MezzanineJoists(true, 6, 16),
                Railing = new MezzanineRailing(72, false, true)
                {
                    Kind = MezzanineRailingKind.Rails,
                    Levels = new[]
                    {
                        new MezzanineRailLevel(0, MezzanineRailBeams.Bracing, 2, 47, 40), new MezzanineRailLevel(4, MezzanineRailBeams.Railing, 5, 60, 41),
                        new MezzanineRailLevel(2, MezzanineRailBeams.None, 3, 44, 42), new MezzanineRailLevel(3, MezzanineRailBeams.Bracing, 4, 52, 43),
                    },
                    Separator = MezzanineSeparator.Structural, Beam = MezzanineBeam.Tube, BeamPeralte = 4,
                },
            };
        }

        // A record with lists is not equal to another by value: their texts are.
        private static string Text(MezzanineRack rack) => JsonSerializer.Serialize(rack with
        {
            Frames = rack.Frames.Select(frame => frame with { Recipe = null }).ToArray(),
        }, Plain);

        [Fact]
        public void EveryFieldComesBack()
        {
            var rack = Full();
            Assert.Null(MezzanineRules.StructureProblem(rack));
            var read = MezzanineDesign.Read(MezzanineDesign.JsonOf(rack)).Mezzanine;
            Assert.Equal(Text(rack), Text(read));
            Assert.Equal(Text(MezzanineTestKit.Example()), Text(MezzanineDesign.Read(MezzanineDesign.JsonOf(MezzanineTestKit.Example())).Mezzanine));
        }

        [Fact]
        public void EveryNumberOfTheDocumentIsRead()
        {
            // Each number, each text and each yes or no of the document, changed one at a time, changes the mezzanine or makes it unreadable: none is forgotten.
            var json = JsonNode.Parse(MezzanineDesign.JsonOf(Full()))!.AsObject();
            var before = Text(Full());
            var checkedPaths = 0;
            foreach (var path in Leaves(json["Mezzanine"]!, "").Distinct().ToList())
            {
                if (path.EndsWith("SchemaVersion", StringComparison.Ordinal)) continue;
                var copy = JsonNode.Parse(json.ToJsonString())!.AsObject();
                Change(copy["Mezzanine"]!, path);
                string after;
                try
                {
                    after = Text(MezzanineDesign.Read(copy.ToJsonString()).Mezzanine);
                }
                catch (InvalidOperationException)
                {
                    after = null;
                }

                Assert.True(after != before, path);
                checkedPaths++;
            }

            Assert.InRange(checkedPaths, 60, 5000);
        }

        // The first leaf of each kind: «Lines[].Cells[]», with the position of the first one that has it.
        private static IEnumerable<string> Leaves(JsonNode node, string path)
        {
            var seen = new HashSet<string>(StringComparer.Ordinal);
            return Walk(node, path).Where(leaf => seen.Add(System.Text.RegularExpressions.Regex.Replace(leaf, "\\[[0-9]+\\]", "[]"))).ToList();
        }

        private static IEnumerable<string> Walk(JsonNode node, string path)
        {
            if (node is JsonObject members)
            {
                foreach (var member in members)
                    foreach (var leaf in Walk(member.Value, path + "." + member.Key)) yield return leaf;
            }
            else if (node is JsonArray items)
            {
                for (var i = 0; i < items.Count; i++)
                    foreach (var leaf in Walk(items[i], path + "[" + i + "]")) yield return leaf;
            }
            else if (node != null) yield return path;
        }

        private static void Change(JsonNode root, string path)
        {
            var steps = System.Text.RegularExpressions.Regex.Matches(path, "\\.([A-Za-z]+)|\\[([0-9]+)\\]").ToList();
            var node = root;
            JsonNode Next(JsonNode from, System.Text.RegularExpressions.Match step) => step.Groups[1].Success ? from[step.Groups[1].Value] : from[int.Parse(step.Groups[2].Value)];
            foreach (var step in steps.Take(steps.Count - 1)) node = Next(node, step);
            var last = steps[steps.Count - 1];
            var value = Next(node, last)!.AsValue();
            JsonNode changed = value.GetValueKind() switch
            {
                JsonValueKind.True => JsonValue.Create(false),
                JsonValueKind.False => JsonValue.Create(true),
                JsonValueKind.Number => JsonValue.Create(value.GetValue<double>() + 1),
                _ => JsonValue.Create(value.GetValue<string>() is { Length: > 0 } text && text.All(one => one == '0' || one == '1') ? (text[0] == '1' ? "0" : "1") + text.Substring(1) : value.GetValue<string>() + "x"),
            };
            if (last.Groups[1].Success) node[last.Groups[1].Value] = changed;
            else node[int.Parse(last.Groups[2].Value)] = changed;
        }

        [Fact]
        public void ARequiredFieldMissingIsNeverAMezzanineOfZeros()
        {
            // RailingRails and RailingTop, only of one before 4.0; the dimensions (I-91), absent in every mezzanine saved before them
            var optional = new[] { "Name", "SchemaVersion", "ExtensionData", "RailingRails", "RailingTop", "Dimensions", "DimensionViews" };
            foreach (var property in typeof(MezzanineDocument).GetProperties().Where(property => !optional.Contains(property.Name)))
            {
                var json = JsonNode.Parse(MezzanineDesign.JsonOf(Full()))!.AsObject();
                Assert.True(json["Mezzanine"]!.AsObject().Remove(property.Name), property.Name);
                Assert.Throws<InvalidOperationException>(() => MezzanineDesign.Read(json.ToJsonString()));
            }
        }

        // One saved before the railing had rails goes on as it was: posts, the marks of every end, and its stairs beside a line.
        [Fact]
        public void AMezzanineSavedBeforeTheRailsIsTheSame()
        {
            var json = JsonNode.Parse(MezzanineDesign.JsonOf(Full()))!.AsObject();
            var mezzanine = json["Mezzanine"]!.AsObject();
            mezzanine["SchemaVersion"] = "1.0";
            foreach (var field in new[] { "RailingKind", "RailingLevels", "RailingSeparator", "RailingBeam", "RailingBeamPeralte" }) Assert.True(mezzanine.Remove(field), field);
            WithoutDistances(mezzanine);
            foreach (var aisle in mezzanine["Aisles"]!.AsArray()) Assert.True(aisle!.AsObject().Remove("Left") && aisle.AsObject().Remove("Right"));
            Assert.Equal(1, mezzanine["Accesses"]!.AsArray().Count(access => access!.AsObject().Remove("InAisle"))); // only who is in an aisle says it

            var (full, read) = (Full() with { Openings = Array.Empty<MezzanineOpening>() }, MezzanineDesign.Read(json.ToJsonString()).Mezzanine);
            Assert.Equal(MezzanineRailingKind.Posts, read.Railing.Kind);
            Assert.Equal(Text(full with
            {
                Railing = new MezzanineRailing(full.Railing.Rise, full.Railing.LongFaces, full.Railing.Ends) { Levels = MezzanineRails.LevelsFor(3) },
                InsideJoists = MezzanineEditing.DefaultJoists,
                Aisles = full.Aisles.Select(aisle => aisle with { Joists = new MezzanineJoists(false, aisle.Joists.PerCell, 18), Left = Enumerable.Repeat(MezzanineEnd.Railing, 3).ToArray(), Right = Enumerable.Repeat(MezzanineEnd.Railing, 3).ToArray() }).ToArray(),
                Accesses = full.Accesses.Select(access => access with { InAisle = false }).ToArray(),
            }), Text(read));
        }

        // What a mezzanine before 4.0 did not say: how many cargadores there are inside its racks, and that any of them could go by distance.
        private static void WithoutDistances(JsonObject mezzanine)
        {
            Assert.True(mezzanine.Remove("Openings")); // nor, before 5.0, what there is at its fronts
            foreach (var field in new[] { "InsideJoistsPerCell", "InsideJoistsByDistance", "InsideJoistDistance" }) Assert.True(mezzanine.Remove(field), field);
            foreach (var aisle in mezzanine["Aisles"]!.AsArray()) Assert.True(aisle!.AsObject().Remove("JoistsByDistance") && aisle.AsObject().Remove("JoistDistance"));
        }

        // A 3.0 had the same rails over every floor and nothing over the ground, and so many cargadores per front: it is drawn as it was.
        [Fact]
        public void TheRailsOfA30AreTheSameOnEveryFloorAndNoneOnTheGround()
        {
            var json = JsonNode.Parse(MezzanineDesign.JsonOf(Full()))!.AsObject();
            var mezzanine = json["Mezzanine"]!.AsObject();
            Assert.False(mezzanine.ContainsKey("RailingRails") || mezzanine.ContainsKey("RailingTop")); // no longer written
            mezzanine["SchemaVersion"] = "3.0";
            Assert.True(mezzanine.Remove("RailingLevels"));
            WithoutDistances(mezzanine);
            (mezzanine["RailingRails"], mezzanine["RailingTop"]) = (4, 60);

            var (full, read) = (Full() with { Openings = Array.Empty<MezzanineOpening>() }, MezzanineDesign.Read(json.ToJsonString()).Mezzanine);
            var floor = new MezzanineRailLevel(4, MezzanineRailBeams.Railing, 4, 60, 48);
            Assert.Equal(Text(full with
            {
                Railing = full.Railing with { Levels = new[] { new MezzanineRailLevel(0, MezzanineRailBeams.None, 3, 48, 48), floor, floor, floor } },
                InsideJoists = new MezzanineJoists(false, 4, 18),
                Aisles = full.Aisles.Select(aisle => aisle with { Joists = new MezzanineJoists(false, aisle.Joists.PerCell, 18) }).ToArray(),
            }), Text(read));
            Assert.Null(MezzanineRules.StructureProblem(read));

            foreach (var field in new[] { "RailingRails", "RailingTop" })
            {
                var without = JsonNode.Parse(json.ToJsonString())!.AsObject();
                Assert.True(without["Mezzanine"]!.AsObject().Remove(field));
                Assert.Throws<InvalidOperationException>(() => MezzanineDesign.Read(without.ToJsonString()));
            }
        }

        // From 4.0 on, what each level and each aisle says is never made up.
        [Fact]
        public void ALevelOfTheRailingOrTheCargadoresOfAnAisleMissingAreRefused()
        {
            foreach (var (change, isRead) in new (Action<JsonObject> Change, bool IsRead)[]
                     {
                         (_ => { }, true), (one => one["RailingLevels"]!.AsArray().RemoveAt(0), false), (one => one["RailingLevels"]![1]!.AsObject().Remove("Separators"), false),
                         (one => one["RailingLevels"]![1]!.AsObject().Remove("BeamsBy"), false), (one => one["RailingLevels"]![1]!["BeamsBy"] = 3, false), (one => one["RailingLevels"]![2]!.AsObject().Remove("Beams"), false),
                         (one => one["RailingLevels"]![3]!.AsObject().Remove("Top"), false), (one => one["RailingLevels"]![0]!.AsObject().Remove("Clear"), false), (one => one["RailingLevels"]![0]!["Separators"] = 1, false),
                         (one => one["Aisles"]![1]!.AsObject().Remove("JoistsByDistance"), false), (one => one["Aisles"]![1]!.AsObject().Remove("JoistDistance"), false), (one => one["Aisles"]![1]!["JoistDistance"] = 3, false),
                     })
            {
                var json = JsonNode.Parse(MezzanineDesign.JsonOf(Full()))!.AsObject();
                change(json["Mezzanine"]!.AsObject());
                if (isRead) Assert.NotNull(MezzanineDesign.Read(json.ToJsonString()).Mezzanine);
                else Assert.Throws<InvalidOperationException>(() => MezzanineDesign.Read(json.ToJsonString()));
            }
        }

        // A 2.0 had one mark for each end of an aisle: without it, there was something that is not the railing on every floor.
        [Fact]
        public void TheMarksOfTheEndsOfA20AreRead()
        {
            var json = JsonNode.Parse(MezzanineDesign.JsonOf(Full()))!.AsObject();
            json["Mezzanine"]!["SchemaVersion"] = "2.0";
            (json["Mezzanine"]!["RailingRails"], json["Mezzanine"]!["RailingTop"]) = (3, 48);
            foreach (var (aisle, at) in json["Mezzanine"]!["Aisles"]!.AsArray().Select((aisle, at) => (aisle!.AsObject(), at)))
            {
                Assert.False(aisle.ContainsKey("RailLeft") || aisle.ContainsKey("RailRight")); // no longer written
                Assert.True(aisle.Remove("Left") && aisle.Remove("Right"));
                (aisle["RailLeft"], aisle["RailRight"]) = (at != 2, at != 3);
            }

            var read = MezzanineDesign.Read(json.ToJsonString()).Mezzanine;
            Assert.Null(MezzanineRules.StructureProblem(read));
            for (var at = 0; at < read.Aisles.Count; at++)
                Assert.Equal((at, at == 2 ? "Other,Other,Other" : "Railing,Railing,Railing", at == 3 ? "Other,Other,Other" : "Railing,Railing,Railing"), (at, string.Join(",", read.Aisles[at].Left), string.Join(",", read.Aisles[at].Right)));
        }

        [Fact]
        public void EndsThatAreNotOfItsFloorsOrNotKnownOrMissingAreRefused()
        {
            foreach (var change in new Action<JsonObject>[]
                     {
                         aisle => aisle["Left"]!.AsArray().RemoveAt(0), aisle => aisle["Left"]!.AsArray().Add(0), aisle => aisle["Left"]![0] = 7, aisle => aisle.Remove("Left"), aisle => aisle.Remove("Right"),
                         aisle => aisle["Right"] = null, aisle => (aisle["Left"], aisle["RailLeft"]) = (null, true),
                     })
            {
                var json = JsonNode.Parse(MezzanineDesign.JsonOf(Full()))!.AsObject();
                Assert.Equal("5.0", (string)json["Mezzanine"]!["SchemaVersion"]);
                change(json["Mezzanine"]!["Aisles"]![4]!.AsObject());
                Assert.Throws<InvalidOperationException>(() => MezzanineDesign.Read(json.ToJsonString()));
            }
        }

        // Before 5.0 the railing went on every front; from it on, what there is at each one is there, and whole.
        [Fact]
        public void WhatThereIsAtTheFrontsIsReadFromItsVersionOn()
        {
            JsonObject Saved() => JsonNode.Parse(MezzanineDesign.JsonOf(Full()))!.AsObject();
            var before = Saved();
            before["Mezzanine"]!["SchemaVersion"] = "4.0";
            before["Mezzanine"]!.AsObject().Remove("Openings");
            var read = MezzanineDesign.Read(before.ToJsonString()).Mezzanine;
            Assert.Equal(Text(Full() with { Openings = Array.Empty<MezzanineOpening>() }), Text(read));

            foreach (var change in new Action<JsonObject>[]
                     {
                         one => one.Remove("Openings"), one => one["Openings"]![0] = null, one => one["Openings"]![0]!.AsObject().Remove("Line"), one => one["Openings"]![0]!.AsObject().Remove("Cell"),
                         one => one["Openings"]![0]!.AsObject().Remove("Floor"), one => one["Openings"]![0]!.AsObject().Remove("Face"), one => one["Openings"]![0]!.AsObject().Remove("End"),
                         one => one["Openings"]![0]!["End"] = 7, one => one["Openings"]![0]!["Face"] = 2, one => one["Openings"]![0]!["Line"] = 99, one => one["Openings"]![0]!["Floor"] = 3,
                     })
            {
                var json = Saved();
                change(json["Mezzanine"]!.AsObject());
                Assert.Throws<InvalidOperationException>(() => MezzanineDesign.Read(json.ToJsonString()));
            }
        }

        [Fact]
        public void ALaterVersionAndAnotherRackAreRefused()
        {
            var json = JsonNode.Parse(MezzanineDesign.JsonOf(Full()))!.AsObject();
            json["Mezzanine"]!["SchemaVersion"] = "6.0";
            Assert.Throws<InvalidOperationException>(() => MezzanineDesign.Read(json.ToJsonString()));
            Assert.Throws<InvalidOperationException>(() => MezzanineDesign.Read("{}"));
            Assert.ThrowsAny<Exception>(() => MezzanineDesign.Read("no es json"));
            json["Mezzanine"]!["SchemaVersion"] = "1.0";
            json["Mezzanine"]!["Aisles"]!.AsArray().RemoveAt(0);
            Assert.Throws<InvalidOperationException>(() => MezzanineDesign.Read(json.ToJsonString())); // its parts do not match
        }

        [Fact]
        public void ALinkedTypeWithoutTheLevelsOfItsSourceIsRefused()
        {
            var json = JsonNode.Parse(MezzanineDesign.JsonOf(Full()))!.AsObject();
            var types = json["Mezzanine"]!["Types"]!.AsArray();
            Assert.Null(types[2]!["SourceLevels"]); // a type with no link says nothing of it
            Assert.Equal(2, types[1]!["SourceLevels"]!.AsArray().Count);
            types[1]!.AsObject().Remove("SourceLevels");
            Assert.Throws<InvalidOperationException>(() => MezzanineDesign.Read(json.ToJsonString()));
        }

        [Fact]
        public void WhatThisVersionDoesNotKnowSurvives()
        {
            var json = JsonNode.Parse(MezzanineDesign.JsonOf(Full()))!.AsObject();
            json["Mezzanine"]!["Futuro"] = 7;
            var project = MezzanineDesign.Read(json.ToJsonString());
            var saved = JsonNode.Parse(MezzanineDesign.JsonOf(project.Mezzanine with { Net = false }, project))!;
            Assert.Equal(7, saved["Mezzanine"]!["Futuro"]!.GetValue<int>());

            var copy = JsonNode.Parse(MezzanineDesign.Renamed(json.ToJsonString(), "Mezzanine Sur"))!;
            Assert.Equal(("Mezzanine Sur", 7), (copy["Mezzanine"]!["Name"]!.GetValue<string>(), copy["Mezzanine"]!["Futuro"]!.GetValue<int>()));
            Assert.Throws<InvalidOperationException>(() => MezzanineDesign.Renamed("{}", "Otro"));
        }

        [Fact]
        public void AnEditedCabeceraTravelsWithItsMezzanine()
        {
            var recipe = MezzanineFrames.Build(Full().Frames[1], 300, 40, 3, MezzanineTestKit.Catalog);
            recipe.LeftPost.ReinforcementHeight = 123;
            var rack = MezzanineEditing.WithFrame(Full(), "c1", frame => frame with { Recipe = recipe });
            var read = MezzanineDesign.Read(MezzanineDesign.JsonOf(rack)).Mezzanine;
            Assert.Equal((300.0, 123.0), (read.Frames[0].Recipe.Height, read.Frames[0].Recipe.LeftPost.ReinforcementHeight));
            Assert.Null(read.Frames[1].Recipe);

            // An edited cabecera with a hole in its pieces, or with no post, is a design that cannot be read, not a page that breaks later.
            foreach (var spoil in new Action<JsonObject>[] { one => one["Horizontals"]!.AsArray().Insert(0, null), one => one["Panels"]!.AsArray().Add(null), one => one["LeftPost"] = null, one => one["Height"] = 0 })
            {
                var json = JsonNode.Parse(MezzanineDesign.JsonOf(rack))!.AsObject();
                spoil(json["Mezzanine"]!["Frames"]![0]!["Recipe"]!.AsObject());
                Assert.Throws<InvalidOperationException>(() => MezzanineDesign.Read(json.ToJsonString()));
            }
        }

        [Fact]
        public void TheMezzanineIsAKindOfRackLikeTheOthers()
        {
            Assert.Equal(8, (int)RackSystemKind.Mezzanine); // frozen: 7 is kept for the picking tower
            Assert.True(RackEmbedDocument.IsKnownKind(RackEmbedDocument.KindMezzanine));
            Assert.Equal("Mezzanine 2", RackLogicalNameAllocator.Next(RackSystemKind.Mezzanine, new[] { "Mezzanine 1", "Selectivo 4" }));
            Assert.True(SystemRegistry.Default.TryGet(RackSystemKind.Mezzanine, out _));
        }

        // ------------------------------------------------------------------ the envelope of each view

        [Fact]
        public void EveryViewIsFoundByTheWordsOfItsEnvelope()
        {
            foreach (var kind in Enum.GetValues<MezzanineViewKind>())
            {
                var key = new MezzanineViewKey(kind, 3);
                var (word, section) = MezzanineViewWords.Of(key);
                Assert.Equal(key, MezzanineViewWords.KeyOf(word, section));
                Assert.Equal(key, MezzanineViewWords.KeyOf(word.ToUpperInvariant(), section));
                Assert.False(string.IsNullOrWhiteSpace(MezzanineViewWords.LabelOf(word, section)));
                Assert.DoesNotContain(word, new[] { "frontal", "lateral", "planta", "posterior" }); // the words of the other racks
            }

            Assert.Equal(new MezzanineViewKey(MezzanineViewKind.Plan, 0), MezzanineViewWords.KeyOf("planta-mezzanine", 0));
            Assert.Null(MezzanineViewWords.KeyOf("corte-mezzanine", 0));
            Assert.Null(MezzanineViewWords.KeyOf("planta", 1));
            Assert.Null(MezzanineViewWords.LabelOf("planta", 1));
        }

        [Fact]
        public void EachViewCarriesTheSameDesignWithItsOwnView()
        {
            var design = MezzanineDesign.JsonOf(Full());
            var embed = new RackEmbedStore().Deserialize(MezzanineDesign.PayloadOf(design, "R1", "Mezzanine 1", new MezzanineViewKey(MezzanineViewKind.Section, 4)));
            Assert.Equal((RackEmbedDocument.KindMezzanine, "R1", "Mezzanine 1", "corte-mezzanine", 4), (embed.Kind, embed.Id, embed.Name, embed.View, embed.Section));
            Assert.Equal(design, embed.Design);
            Assert.Throws<ArgumentException>(() => MezzanineDesign.PayloadOf(design, " ", "x", default));
            Assert.Throws<ArgumentException>(() => MezzanineDesign.PayloadOf(null, "R1", "x", default));
        }

        [Fact]
        public void TheBlocksOfOneInsertionShareTheirNumber()
        {
            var assembly = new MezzanineAssembly(Full(), MezzanineTestKit.Catalog);
            var names = new[] { new MezzanineViewKey(MezzanineViewKind.Plan, 0), new MezzanineViewKey(MezzanineViewKind.Plan, 1) }
                .Select(key => MezzanineBlockNames.Suggest("Mezzanine Ñandú 1", MezzanineViews.Build(assembly, key))).ToArray();
            Assert.Equal(new[] { "RACKCAD_MEZZANINE_Mezzanine_Nandu_1_PLANTA", "RACKCAD_MEZZANINE_Mezzanine_Nandu_1_PLANTA_PISO_1" }, names);
            Assert.Same(names, MezzanineBlockNames.Reserve(names, _ => false));
            Assert.Equal(names.Select(name => name + "_3").ToArray(), MezzanineBlockNames.Reserve(names, name => name == names[1] || name == names[0] + "_2"));
            Assert.True(MezzanineBlockNames.Suggest(new string('x', 400), MezzanineViews.Build(assembly, new MezzanineViewKey(MezzanineViewKind.Plan, 1))).Length < 220);
        }
    }
}
