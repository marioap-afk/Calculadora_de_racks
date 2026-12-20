using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Text.Json;
using System.Text.Json.Nodes;
using RackCad.Application.Persistence;
using RackCad.Application.Renaming;
using Xunit;
using Xunit.Abstractions;

namespace RackCad.Tests
{
    /// <summary>I-81 N-14 to N-17, N-20, N-21, N-23, N-25 and N-26: what is applied is what was approved, or nothing.</summary>
    public class I81RunTests
    {
        private static readonly RackNameOptions Options = I81RenameKit.Options("N ");
        private readonly ITestOutputHelper _output;

        public I81RunTests(ITestOutputHelper output) => _output = output;

        /// <summary>Two racks of two views each, with their labels, and a third one nobody asks for.</summary>
        private static (I81Drawing Drawing, string[] Keys) Two()
        {
            var drawing = new I81Drawing();
            var keys = new List<string>();
            foreach (var (id, name) in new[] { ("a", "R1"), ("b", "R2") })
            {
                var design = I81RenameKit.Design(I81RenameKit.Selective, name);
                keys.Add(drawing.Add(I81RenameKit.Selective, id, name, "frontal", 0, design, name, texts: new[] { drawing.Label(name, 9.0) }));
                keys.Add(drawing.Add(I81RenameKit.Selective, id, name, "planta", -1, design, name + " - planta", picked: false, texts: new[] { drawing.Label(name, 9.0) }));
            }

            drawing.Add(I81RenameKit.Selective, "c", "R3", "frontal", 0, block: "R3", picked: false);
            return (drawing, keys.ToArray());
        }

        // ---- N-14: the drawing is not the one that was approved ----------------------------------------------------

        public static TheoryData<string> Changes => new TheoryData<string>
        {
            "borrado", "renombrado", "vista nueva", "vista borrada", "diseño", "propiedad", "etiqueta", "etiqueta nueva", "referencia borrada", "otra definición", "copia nueva",
            "bloque renombrado", "bloque ajeno", "nombre repetido", "ilegible", "capa bloqueada", "otro dibujo",
        };

        [Theory]
        [MemberData(nameof(Changes))]
        public void ADrawingThatChangedIsNotWrittenAndTheNewPlanIsGivenBack(string change)
        {
            var (drawing, keys) = Two();
            var approved = drawing.Plan(Options, "a", "b");
            switch (change)
            {
                case "borrado": drawing.Erase(keys[2]); drawing.Erase(keys[3]); break;
                case "renombrado": Envelope(drawing, keys[2], embed => embed["Name"] = "Otro"); break;
                case "vista nueva": drawing.Add(I81RenameKit.Selective, "b", "R2", "lateral", 0, I81RenameKit.Design(I81RenameKit.Selective, "R2"), "R2 - lateral 1", picked: false); break;
                case "vista borrada": drawing.Erase(keys[3]); break;
                case "diseño": foreach (var key in keys.Skip(2)) Envelope(drawing, key, embed => embed["Design"] = ((string)embed["Design"]).Replace("\"PalletDepth\":48", "\"PalletDepth\":50")); break;
                case "propiedad": Envelope(drawing, keys[3], embed => embed["Nuevo"] = 5); break;
                case "etiqueta": drawing.Change(keys[2], view => view with { Texts = view.Texts.Select(text => text with { Value = "R2 (mío)" }).ToList() }); break;
                case "etiqueta nueva": drawing.Change(keys[2], view => view with { Texts = view.Texts.Concat(new[] { drawing.Label("R2", 9.0) }).ToList() }); break;
                case "referencia borrada": drawing.Change(keys[2], view => view with { ReferenceLayers = Array.Empty<string>() }); break;
                case "otra definición": drawing.Repoint(keys[2], keys[3]); break;
                case "copia nueva": drawing.Change(keys[3], view => view with { ReferenceLayers = new[] { "0", "0" } }); break;
                case "bloque renombrado": drawing.RenameBlock(keys[3], "Mío"); break;
                case "bloque ajeno": drawing.AddBlock("N 2"); break;
                case "nombre repetido": drawing.Add(I81RenameKit.Cama, "d", "N 1", block: "cama", picked: false); break;
                case "ilegible": drawing.AddRaw("{", "ROTO"); break;
                case "capa bloqueada": drawing.LockedLayers.Add("0"); break;
                default: drawing.Identity = "dibujo-2"; break;
            }

            var before = drawing.Everything();
            var writes = drawing.Writes;
            var outcome = drawing.Apply(approved);
            Assert.Equal(RackRenameOutcomeKind.Changed, outcome.Kind);
            Assert.NotSame(approved, outcome.Plan);
            Assert.Equal(before, drawing.Everything());
            Assert.Equal((writes, 0), (drawing.Writes, drawing.Commits));

            // What is given back is the plan of the drawing as it is now: approving it applies it, when it can be.
            if (outcome.Plan.CanApply) Assert.Equal(RackRenameOutcomeKind.Written, drawing.Apply(outcome.Plan).Kind);
        }

        [Fact]
        public void AVariableThatChangesTheFondosIsAnotherPlan()
        {
            ProjectVariablesReadResult Fondos(int count)
                => ProjectVariablesReadResult.Readable(G9ContractTestSupport.Registry(LinkedNumberTests.NumberJson(G9ContractTestSupport.IdA, "FONDOS", count)));
            var drawing = new I81Drawing { Variables = Fondos(2) };
            drawing.Add(I81RenameKit.Selective, "a", "R", design: I81RenameKit.Linked(I81RenameKit.Design(I81RenameKit.Selective, "R"), "selective.fondos", G9ContractTestSupport.IdA));
            var approved = drawing.Plan(Options with { PerFondo = true }, "a");
            Assert.Equal("N 1 - 2", approved.Rows[0].NewName);
            drawing.Variables = Fondos(3);
            var outcome = drawing.Apply(approved);
            Assert.Equal((RackRenameOutcomeKind.Changed, "N 1 - 2 - 3"), (outcome.Kind, outcome.Plan.Rows[0].NewName));
            Assert.Equal(0, drawing.Writes);
        }

        [Fact]
        public void WhatChangesInARackOutsideTheBatchAndDoesNotTouchItIsTheSamePlan()
        {
            var (drawing, _) = Two();
            var approved = drawing.Plan(Options, "a", "b");
            drawing.Add(I81RenameKit.Cama, "d", "Sin relación", block: "cama", picked: false);
            Assert.Equal(RackRenameOutcomeKind.Written, drawing.Apply(approved).Kind);
        }

        // ---- N-15: work the window has not written, asked again ----------------------------------------------------

        [Fact]
        public void WorkThatAppearsAfterApprovingStopsIt()
        {
            var (drawing, _) = Two();
            var approved = drawing.Plan(Options, "a", "b");
            var asked = new List<string>();
            var outcome = drawing.Apply(approved, rackIds =>
            {
                asked.AddRange(rackIds);
                return new Dictionary<string, string> { ["b"] = "Tiene cambios sin escribir." };
            });
            Assert.Equal(new[] { "a", "b" }, asked);
            Assert.Equal(RackRenameOutcomeKind.Changed, outcome.Kind);
            Assert.Equal((RackRenameRowState.Error, "Tiene cambios sin escribir."), (outcome.Plan.Rows[1].State, outcome.Plan.Rows[1].Message));
            Assert.Equal(0, drawing.Writes);
        }

        [Fact]
        public void AConsultationThatFailsWritesNothing()
        {
            var (drawing, _) = Two();
            var approved = drawing.Plan(Options, "a", "b");
            Assert.Throws<InvalidOperationException>(() => drawing.Apply(approved, _ => throw new InvalidOperationException("sin respuesta")));
            Assert.Equal((0, 0), (drawing.Writes, drawing.Commits));
        }

        // ---- N-16, N-17 and N-26: all, nothing, or a failure -------------------------------------------------------

        [Fact]
        public void AFailureInAnyWriteLeavesTheDrawingAsItWas()
        {
            var (whole, _) = Two();
            whole.Apply(Swap(whole));
            Assert.True(whole.Writes >= 10, "Escrituras: " + whole.Writes); // four envelopes, four labels and the names, with temporary ones

            for (var failAt = 1; failAt <= whole.Writes; failAt++)
            {
                var (drawing, _) = Two();
                var before = drawing.Everything();
                var plan = Swap(drawing);
                drawing.FailAt = failAt;
                Assert.Contains("fallo inducido", Assert.Throws<InvalidOperationException>(() => drawing.Apply(plan)).Message);
                Assert.Equal(before, drawing.Everything());
                Assert.Equal((failAt, 0), (drawing.Writes, drawing.Commits));
            }
        }

        private static RackRenamePlan Swap(I81Drawing drawing) => drawing.Plan(I81RenameKit.Options("R"), "b", "a");

        [Fact]
        public void ADrawingThatKeepsSomethingElseIsUndone()
        {
            foreach (var distort in new Func<string, string>[]
            {
                payload => payload.Replace("N 2", "N 2 "),
                payload => payload.Contains("planta") ? payload.Replace("\"Section\":-1", "\"Section\":0") : payload,
                payload => string.Empty,
            })
            {
                var (drawing, _) = Two();
                var before = drawing.Everything();
                drawing.Distort = distort;
                var plan = drawing.Plan(Options, "a", "b");
                Assert.Contains("no quedó como se pidió", Assert.Throws<InvalidOperationException>(() => drawing.Apply(plan)).Message);
                Assert.Equal((before, 0), (drawing.Everything(), drawing.Commits));
            }
        }

        [Fact]
        public void RacksThatAlreadyHaveTheirNameAreNotWritten()
        {
            var (drawing, _) = Two();
            var before = drawing.Everything();
            var plan = drawing.Plan(I81RenameKit.Options("R"), "a", "b");
            Assert.Equal((2, 0, false), (plan.UnchangedCount, plan.ChangeCount, plan.CanApply));
            Assert.Contains("ya tienen ese nombre", Assert.Single(plan.Errors));
            Assert.Equal(RackRenameOutcomeKind.NothingToDo, drawing.Apply(plan).Kind);
            Assert.Equal((before, 0, 0), (drawing.Everything(), drawing.Writes, drawing.Commits));
        }

        [Fact]
        public void OnlyTheRackThatChangesIsWritten()
        {
            var (drawing, keys) = Two();
            string Untouched() => string.Join("\n", keys.Take(2).Select(drawing.Of).Select(view => view.BlockName + view.Payload + view.Texts[0]));
            var untouched = Untouched();
            var plan = drawing.Plan(I81RenameKit.Options("R") with { Increment = "4" }, "a", "b");
            Assert.Equal((1, 1), (plan.UnchangedCount, plan.ChangeCount));
            Assert.Equal(new Dictionary<string, string> { ["b"] = "R5" }, plan.NewNames);
            drawing.Apply(plan);
            Assert.Equal(untouched, Untouched());
            Assert.Equal("R5", drawing.Names()["b"]);
            Assert.Equal(1, drawing.Commits);
        }

        [Fact]
        public void APreviewWritesNothingHoweverMuchItChanges()
        {
            var (drawing, _) = Two();
            var before = drawing.Everything();
            var reading = I81RenameKit.Read(drawing.Read(new[] { "a", "b" }), new[] { "a", "b" });
            foreach (var options in new[] { Options, Options with { PerFondo = true }, I81RenameKit.Options(start: "Z", numbering: RackNameNumbering.Alphabetic), Options with { Increment = "x" } })
            {
                RackRenamePlan.Of(reading, I81RenameKit.Request(options, "a", "b"));
                RackRenamePlan.Of(reading, I81RenameKit.Request(options, "b", "a"));
            }

            Assert.Equal((before, 1, 0), (drawing.Everything(), drawing.Reads, drawing.Writes));
        }

        // ---- N-21: everything else stays ---------------------------------------------------------------------------

        private static void Envelope(I81Drawing drawing, string key, Action<JsonObject> change)
            => drawing.Change(key, view =>
            {
                var embed = JsonNode.Parse(view.Payload).AsObject();
                change(embed);
                return view with { Payload = embed.ToJsonString() };
            });

        [Theory]
        [InlineData(null, "1.0")] // a missing version, and one nobody understands, end as any other write of today leaves them
        [InlineData("tal vez", "1.0")]
        [InlineData("1.0", "1.0")]
        [InlineData("1.7", "1.7")] // a newer one is not lowered
        public void OfTheEnvelopeOnlyItsNameAndItsCopyInsideChange(string version, string expected)
        {
            foreach (var kind in I81RenameKit.Kinds)
            {
                var (drawing, keys) = Sisters(kind);
                foreach (var key in keys)
                {
                    Envelope(drawing, key, embed =>
                    {
                        if (version == null) embed.Remove("SchemaVersion");
                        else embed["SchemaVersion"] = version;
                        embed["CustomProperties"] = JsonNode.Parse("{\"SchemaVersion\":\"1.0\",\"Values\":[{\"Id\":\"x\",\"Name\":\"Zona\",\"Value\":\"A-3\"}],\"Futuro\":[1,{\"z\":null}]}");
                        embed["DeOtraVersion"] = JsonNode.Parse("{\"a\":[1,2.5,\"tres\"],\"b\":null}");
                        embed["Nulo"] = null;
                    });
                }

                // AUTH-13 does not take as one design two views with data it does not know, in the systems whose design it compares typed: that rack
                // is refused with its data as they were (A-04), and the first view alone is renamed.
                if (RefusesUnknownData.Contains(kind))
                {
                    var untouched = drawing.Everything();
                    Assert.Contains("No se pudo comprobar", drawing.Plan(Options, "a-id").Rows[0].Message);
                    Assert.Equal(untouched, drawing.Everything());
                    foreach (var key in keys.Skip(1)) drawing.Erase(key);
                    keys = keys.Take(1).ToArray();
                }

                OnlyTheNameChanges(drawing, kind, keys, expected);
            }
        }

        /// <summary>The same with data every system can compare: no sister keeps the former name, and each one keeps its own view and section.</summary>
        [Fact]
        public void EverySisterIsWrittenWithItsOwnViewAndSection()
        {
            foreach (var kind in I81RenameKit.Kinds)
            {
                var (drawing, keys) = Sisters(kind);
                foreach (var key in keys) Envelope(drawing, key, embed => embed["CustomProperties"] = JsonNode.Parse("{\"SchemaVersion\":\"1.0\",\"Values\":[{\"Id\":\"x\",\"Name\":\"Zona\",\"Value\":\"A-3\"}]}"));
                OnlyTheNameChanges(drawing, kind, keys, "1.0");
            }
        }

        private static readonly string[] RefusesUnknownData = { I81RenameKit.Dynamic, I81RenameKit.PushBack, I81RenameKit.Cabecera, I81RenameKit.Cantilever };

        /// <summary>A rack with a view that has a section, and the others it can have; a cama has only one.</summary>
        private static (I81Drawing Drawing, string[] Keys) Sisters(string kind)
        {
            var drawing = new I81Drawing();
            var design = I81RenameKit.Design(kind, "R");
            var views = kind switch
            {
                I81RenameKit.Cama => new[] { ((string)null, -1) },
                I81RenameKit.Cabecera => new[] { ("lateral", -1), ("planta", -1) },
                I81RenameKit.Dynamic => new[] { ("lateral", 1), ("frontal", 1), ("planta", -1) },
                I81RenameKit.PushBack => new[] { ("lateral", 1), ("frontal", 1), ("planta", -1) },
                I81RenameKit.Cantilever => new[] { ("lateral", 1), ("frontal", -1), ("planta", -1) },
                _ => new[] { ("lateral", 2), ("frontal", 0), ("planta", -1) },
            };
            return (drawing, views.Select((view, i) => drawing.Add(kind, i % 2 == 0 ? "A-Id" : "a-ID", "R", view.Item1, view.Item2, design, "vista " + i, picked: i == 0)).ToArray());
        }

        // What is expected is written here from what there was, and never with the writer of the product.
        private static void OnlyTheNameChanges(I81Drawing drawing, string kind, string[] keys, string version)
        {
            const string Former = "\"Name\":\"R\"";
            var keepsIt = kind == I81RenameKit.Selective || kind == I81RenameKit.Cabecera || kind == I81RenameKit.Cantilever;
            var expected = keys.Select(key =>
            {
                var embed = JsonNode.Parse(drawing.Of(key).Payload).AsObject();
                var design = (string)embed["Design"];
                var spaced = design.Replace("\"Name\": \"R\"", Former);
                Assert.Equal((kind, keepsIt ? 1 : 0), (kind, spaced.Split(Former).Length - 1));
                embed["SchemaVersion"] = version;
                embed["Name"] = "N 1";
                embed["Design"] = design.Replace(Former, "\"Name\":\"N 1\"").Replace("\"Name\": \"R\"", "\"Name\": \"N 1\"");
                return embed;
            }).ToList();

            var plan = drawing.Plan(Options, "a-id");
            Assert.True(plan.CanApply, kind + ": " + plan.Rows[0].Message);
            Assert.Equal(RackRenameOutcomeKind.Written, drawing.Apply(plan).Kind);
            for (var i = 0; i < keys.Length; i++)
                Assert.True(JsonNode.DeepEquals(expected[i], JsonNode.Parse(drawing.Of(keys[i]).Payload)), kind + "\n" + expected[i].ToJsonString() + "\n" + drawing.Of(keys[i]).Payload);
        }

        [Fact]
        public void NullPropertiesAreNotMadeUp()
        {
            var drawing = new I81Drawing();
            var key = drawing.Add(I81RenameKit.Selective, "a", "R");
            Envelope(drawing, key, embed => embed["CustomProperties"] = null);
            drawing.Apply(drawing.Plan(Options, "a"));
            Assert.Null(drawing.EmbedOf(key).CustomProperties);
            Assert.Equal("N 1", drawing.EmbedOf(key).Name);
        }

        [Fact]
        public void AFieldOfAnotherVersionInsideTheDesignStays()
        {
            // The typed stores lose what they do not know below the first level: the design is never written through them.
            var design = I81RenameKit.Design(I81RenameKit.Selective, "R").Replace("\"PostPeralte\":3", "\"PostPeralte\":3,\"Futuro\":{\"Name\":\"R\",\"v\":[1,{\"w\":2}]}");
            design = design.Replace("\"PalletCount\":2", "\"PalletCount\":2,\"DeLaCelda\":7");
            var drawing = new I81Drawing();
            var key = drawing.Add(I81RenameKit.Selective, "a", "R", design: design);
            drawing.Apply(drawing.Plan(Options, "a"));
            Assert.Equal(design.Replace("\"Id\":\"design\",\"Name\":\"R\"", "\"Id\":\"design\",\"Name\":\"N 1\""), drawing.EmbedOf(key).Design);
            Assert.Contains("\"DeLaCelda\":7", drawing.EmbedOf(key).Design);
        }

        // ---- N-20: the BOM, and opening it again -------------------------------------------------------------------

        [Fact]
        public void TheBomHasTheSamePartsWithTheNewNames()
        {
            var drawing = new I81Drawing();
            foreach (var kind in I81RenameKit.Kinds)
                drawing.Add(kind, kind, "R " + kind, kind == I81RenameKit.Cama ? null : "planta", -1, I81RenameKit.Design(kind, "R " + kind, 2), references: 3);
            var ids = I81RenameKit.Kinds;
            var before = drawing.Definitions.ToDictionary(definition => definition.Key, definition => I81Bom.Text(I81Bom.Of(drawing.EmbedOf(definition.Key))));
            var total = I81Bom.Total(drawing);
            Assert.All(before.Values, text => Assert.True(text.Length > 40, text));


            drawing.Apply(drawing.Plan(Options, ids));

            Assert.All(drawing.Definitions, definition => Assert.Equal(before[definition.Key], I81Bom.Text(I81Bom.Of(drawing.EmbedOf(definition.Key)))));
            var after = I81Bom.Total(drawing);
            // In the total a loose cabecera and a cama are each one part described by its name: those are the only texts that change.
            var expected = I81Bom.Text(total.GrandTotal).Replace("Cabecera||R cabecera|", "Cabecera||N 4|").Replace("Cama||R cama|", "Cama||N 5|");
            Assert.NotEqual(expected, I81Bom.Text(total.GrandTotal));
            Assert.Equal(expected, I81Bom.Text(after.GrandTotal));
            Assert.Equal(Enumerable.Range(1, ids.Length).Select(i => "N " + i), after.Racks.Select(rack => rack.Name));
            Assert.Equal(total.Racks.Select(rack => (rack.Kind, rack.Copies, rack.Piezas)), after.Racks.Select(rack => (rack.Kind, rack.Copies, rack.Piezas)));
            Assert.All(ids, id => Assert.True(I81Bom.Authority(drawing, id).IsSuccess, id));
        }

        [Fact]
        public void EveryViewKeepsOneDesignSoTheRackStaysInTheBom()
        {
            var (drawing, keys) = Two();
            Assert.True(I81Bom.Authority(drawing, "a").IsSuccess);
            drawing.Apply(drawing.Plan(Options, "a", "b"));
            Assert.True(I81Bom.Authority(drawing, "a").IsSuccess);
            Assert.All(keys, key => Assert.Equal(drawing.EmbedOf(key).Name, RackDesignName.Read(I81RenameKit.Selective, drawing.EmbedOf(key).Design)));
        }

        [Fact]
        public void TheNameIsReadBackLetterByLetter()
        {
            const string Prefix = " Ñandú «3/4\"» \\ \u00A0";
            var drawing = new I81Drawing();
            var key = drawing.Add(I81RenameKit.Selective, "a", "R");
            drawing.Apply(drawing.Plan(I81RenameKit.Options(Prefix), "a"));
            var reopened = new RackEmbedStore().Deserialize(drawing.Of(key).Payload);
            Assert.Equal(Prefix + "1", reopened.Name);
            Assert.Equal(Prefix + "1", new SelectivePalletDesignStore().Deserialize(reopened.Design).Name);
        }

        // ---- N-23: hundreds of racks -------------------------------------------------------------------------------

        [Fact]
        public void HundredsOfRacksAreReadOnceToShowAndOnceToApply()
        {
            const int Count = 300;
            var drawing = new I81Drawing();
            var ids = new List<string>();
            for (var i = 0; i < Count; i++)
            {
                var kind = I81RenameKit.Kinds[i % I81RenameKit.Kinds.Length];
                var id = "rack-" + i;
                var name = "Viejo " + i;
                var design = I81RenameKit.Design(kind, name, 1 + i % 3);
                ids.Add(id);
                if (kind == I81RenameKit.Cama)
                {
                    drawing.Add(kind, id, name, design: design, block: name);
                    continue;
                }

                drawing.Add(kind, id, name, "planta", -1, design, name + " - planta", texts: new[] { drawing.Label(name, 9.0) });
                drawing.Add(kind, id, name, "lateral", 0, design, name + " - lateral 1", picked: false);
            }

            var clock = Stopwatch.StartNew();
            var reading = I81RenameKit.Read(drawing.Read(ids), ids);
            var read = clock.Elapsed;

            clock.Restart();
            const int Keys = 20;
            RackRenamePlan plan = null;
            for (var i = 0; i < Keys; i++) plan = RackRenamePlan.Of(reading, I81RenameKit.Request(I81RenameKit.Options("N" + i + " ", perFondo: i % 2 == 0), ids.ToArray()));
            var preview = clock.Elapsed / Keys;
            Assert.Equal(1, drawing.Reads);

            clock.Restart();
            Assert.Equal(RackRenameOutcomeKind.Written, drawing.Apply(plan).Kind);
            _output.WriteLine("300 racks, " + drawing.Definitions.Count + " definiciones: leer " + read.TotalMilliseconds.ToString("F0") + " ms, cada cambio de opcion "
                + preview.TotalMilliseconds.ToString("F1") + " ms, aplicar " + clock.Elapsed.TotalMilliseconds.ToString("F0") + " ms, escrituras " + drawing.Writes);
            Assert.Equal(2, drawing.Reads);
            Assert.Equal(Count, drawing.Names().Values.Distinct().Count());
        }
    }
}
