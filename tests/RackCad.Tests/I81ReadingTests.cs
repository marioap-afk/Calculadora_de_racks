using System;
using System.Collections.Generic;
using System.Linq;
using RackCad.Application.Persistence;
using RackCad.Application.Renaming;
using RackCad.Domain.Systems.Shared;
using Xunit;

namespace RackCad.Tests
{
    /// <summary>I-81 N-4, N-7 and N-8: which racks a batch has, how many fondos each one, and what stops it.</summary>
    public class I81ReadingTests
    {
        private static readonly RackNameOptions PerFondo = I81RenameKit.Options("VNA ", perFondo: true);

        private static string Names(RackRenamePlan plan) => string.Join(" | ", plan.Rows.Select(row => row.NewName ?? "—"));

        private static void AddSelectivo(I81Drawing drawing, string id, int fondos, string name = null)
            => drawing.Add(I81RenameKit.Selective, id, name ?? "Viejo " + id, design: I81RenameKit.Design(I81RenameKit.Selective, name ?? "Viejo " + id, fondos));

        // ---- N-4: fondos -------------------------------------------------------------------------------------------

        [Fact]
        public void EachSelectivoTakesAnIdentifierPerFondo()
        {
            var drawing = new I81Drawing();
            foreach (var (id, fondos) in new[] { ("a", 1), ("b", 2), ("c", 2), ("d", 1) }) AddSelectivo(drawing, id, fondos);
            var plan = drawing.Plan(PerFondo, "a", "b", "c", "d");
            Assert.Equal("VNA 1 | VNA 2 - 3 | VNA 4 - 5 | VNA 6", Names(plan));
            Assert.Equal(new[] { "1", "2", "2", "1" }, plan.Rows.Select(row => row.Fondos));
            Assert.Equal(6, plan.IdentifierCount);
            Assert.Equal("VNA 1 | VNA 2 | VNA 3 | VNA 4", Names(drawing.Plan(PerFondo with { PerFondo = false }, "a", "b", "c", "d")));
        }

        [Fact]
        public void TheIncrementIsPerIdentifierAndEveryFondoIsInTheName()
        {
            var drawing = new I81Drawing();
            AddSelectivo(drawing, "a", 2);
            AddSelectivo(drawing, "b", 2);
            AddSelectivo(drawing, "c", 3);
            AddSelectivo(drawing, "d", 4);
            Assert.Equal("VNA 1 - 3 | VNA 5 - 7", Names(drawing.Plan(PerFondo with { Increment = "2" }, "a", "b")));
            Assert.Equal("VNA 1 - 2 - 3 | VNA 4 - 5 - 6 - 7", Names(drawing.Plan(PerFondo, "c", "d")));
            Assert.Equal("VNA 1/2/3", Names(drawing.Plan(PerFondo with { Separator = "/" }, "c")));
        }

        [Theory]
        [InlineData("Z", "SEL Z - AA | SEL AB - AC")]
        [InlineData("AZ", "SEL AZ - BA | SEL BB - BC")]
        [InlineData("BZ", "SEL BZ - CA | SEL CB - CC")]
        [InlineData("ZZ", "SEL ZZ - AAA | SEL AAB - AAC")]
        public void TheLettersPassFromOneFondoToTheNext(string start, string expected)
        {
            var drawing = new I81Drawing();
            AddSelectivo(drawing, "a", 2);
            AddSelectivo(drawing, "b", 2);
            Assert.Equal(expected, Names(drawing.Plan(I81RenameKit.Options("SEL ", start, true, RackNameNumbering.Alphabetic), "a", "b")));
        }

        [Fact]
        public void OnlyASelectivoHasFondosToCount()
        {
            var drawing = new I81Drawing();
            foreach (var kind in I81RenameKit.Kinds) drawing.Add(kind, kind, "Viejo " + kind, view: kind == I81RenameKit.Cama ? null : "planta", design: I81RenameKit.Design(kind, "Viejo " + kind, 2));
            var plan = drawing.Plan(PerFondo, I81RenameKit.Kinds);
            Assert.Equal("VNA 1 - 2 | VNA 3 | VNA 4 | VNA 5 | VNA 6 | VNA 7", Names(plan));
            Assert.Equal(new[] { "2", "—", "—", "—", "—", "—" }, plan.Rows.Select(row => row.Fondos));
            Assert.Equal(new[] { "Selectivo", "Dinámico", "Push Back", "Cabecera", "Cama", "Cantilever" }, plan.Rows.Select(row => row.System));
        }

        [Fact]
        public void TheFondosAreThoseTheVariableGivesAndNotTheNumberWrittenUnderIt()
        {
            var drawing = new I81Drawing();
            var design = I81RenameKit.Linked(I81RenameKit.Design(I81RenameKit.Selective, "Viejo", 1), "selective.fondos", G9ContractTestSupport.IdA);
            drawing.Add(I81RenameKit.Selective, "a", "Viejo", design: design);
            drawing.Variables = ProjectVariablesReadResult.Readable(G9ContractTestSupport.Registry(LinkedNumberTests.NumberJson(G9ContractTestSupport.IdA, "Fondos", 3)));
            Assert.Equal("VNA 1 - 2 - 3", Names(drawing.Plan(PerFondo, "a")));

            drawing.Variables = ProjectVariablesReadResult.Absent();
            var broken = drawing.Plan(PerFondo, "a");
            Assert.False(broken.CanApply);
            Assert.Equal(RackRenameRowState.Error, broken.Rows[0].State);
            Assert.Contains("no se puede leer", broken.Rows[0].Message);
        }

        [Fact]
        public void ASequenceThatPassesItsLimitStopsTheBatchAndIsSaidOnce()
        {
            var drawing = new I81Drawing();
            AddSelectivo(drawing, "a", 2);
            AddSelectivo(drawing, "b", 2);
            var plan = drawing.Plan(PerFondo with { Start = "9223372036854775806" }, "a", "b");
            Assert.Equal("VNA 9223372036854775806 - 9223372036854775807 | —", Names(plan));
            Assert.Contains("pasa de", Assert.Single(plan.Errors));
        }

        // ---- N-7: one rack, one row --------------------------------------------------------------------------------

        [Fact]
        public void SisterViewsAndLinkedCopiesAreOneRackAndAnIndependentCopyIsAnother()
        {
            var drawing = new I81Drawing();
            var design = I81RenameKit.Design(I81RenameKit.Selective, "R");
            var front = drawing.Add(I81RenameKit.Selective, "ABC", "R", "frontal", 0, design, "R", references: 5); // five linked copies
            var side = drawing.Add(I81RenameKit.Selective, "abc", "R", "lateral", 0, design, "R - lateral 1", picked: false); // the same RackId in other case
            var plan = drawing.Add(I81RenameKit.Selective, "ABC", "R", "planta", -1, design, "R - planta", references: 0, picked: false); // not placed
            var copy = drawing.Add(I81RenameKit.Selective, "XYZ", "R", "frontal", 0, design, "R_2");

            var approved = drawing.Plan(I81RenameKit.Options("N "), "ABC", "XYZ");
            Assert.Equal(2, approved.Rows.Count);
            Assert.Equal(RackRenameOutcomeKind.Written, drawing.Apply(approved).Kind);
            Assert.All(new[] { front, side, plan }, key => Assert.Equal("N 1", drawing.EmbedOf(key).Name));
            Assert.Equal("N 2", drawing.EmbedOf(copy).Name);
            Assert.Equal(new[] { "ABC", "abc", "ABC", "XYZ" }, drawing.Definitions.Select(definition => drawing.EmbedOf(definition.Key).Id)); // no identity is made or changed
            Assert.Equal(new[] { "N 1", "N 1 - lateral 1", "N 1 - planta", "N 2" }, drawing.Definitions.Select(definition => definition.BlockName));
        }

        [Fact]
        public void TwoRacksWithTheSameNameAreStillTwo()
        {
            var drawing = new I81Drawing();
            AddSelectivo(drawing, "a", 1, "R");
            AddSelectivo(drawing, "b", 1, "R");
            drawing.Apply(drawing.Plan(I81RenameKit.Options("N "), "a"));
            Assert.Equal("N 1", drawing.Names()["a"]);
            Assert.Equal("R", drawing.Names()["b"]);
        }

        // ---- N-8: what stops a rack, or the batch ------------------------------------------------------------------

        /// <summary>The batch of «bad» and a healthy one: with the bad one in, nothing is written; without it, the healthy one is renamed and the bad one is as it was.</summary>
        private static void Refuses(I81Drawing drawing, string reason)
        {
            AddSelectivo(drawing, "sano", 1);
            var before = drawing.Everything();
            var plan = drawing.Plan(I81RenameKit.Options("N "), "bad", "sano");
            Assert.False(plan.CanApply);
            Assert.Equal(RackRenameRowState.Error, plan.Rows[0].State);
            Assert.Contains(reason, plan.Rows[0].Message);
            Assert.Null(plan.Rows[0].NewName);
            Assert.Throws<InvalidOperationException>(() => drawing.Apply(plan));
            Assert.Equal(before, drawing.Everything());
            Assert.Equal(0, drawing.Writes);

            var bad = drawing.Names()["bad"];
            var rest = drawing.Plan(new RackRenameRequest(
                RackRenameSelection.Empty, RackRenameOrder.Manual,
                new[] { new RackRenameEntry("bad", false), new RackRenameEntry("sano", true) }, I81RenameKit.Options("N "), new Dictionary<string, string>()));
            Assert.True(rest.CanApply, string.Join(" ", rest.Errors));
            Assert.Equal(RackRenameOutcomeKind.Written, drawing.Apply(rest).Kind);
            Assert.Equal("N 1", drawing.Names()["sano"]);
            Assert.Equal(bad, drawing.Names()["bad"]);
        }

        [Fact]
        public void ViewsOfTwoKindsStopTheRack()
        {
            var drawing = new I81Drawing();
            drawing.Add(I81RenameKit.Selective, "bad", "R");
            drawing.Add(I81RenameKit.Cama, "bad", "R", block: "otro");
            Refuses(drawing, "tipos de rack distintos");
        }

        [Theory]
        [InlineData(null, "no dicen de qué tipo")]
        [InlineData("  ", "no dicen de qué tipo")]
        [InlineData("torre", "no sabe renombrar")]
        public void AKindThatIsMissingOrNotKnownStopsTheRack(string kind, string reason)
        {
            var drawing = new I81Drawing();
            drawing.AddRaw(new RackEmbedStore().Serialize(new RackEmbedDocument { Kind = kind, Id = "bad", Name = "R", Design = "{}" }), "R");
            Refuses(drawing, reason);
        }

        [Fact]
        public void AMezzanineIsRefusedWithTheWayToRenameIt()
        {
            // I-78 Lote 5: its name is decided, but its views are its own words; the reason says where to change it and nothing is written.
            var drawing = new I81Drawing();
            drawing.Add(I81RenameKit.Mezzanine, "bad", "M", "planta-mezzanine", 0);
            drawing.Add(I81RenameKit.Mezzanine, "bad", "M", "corte-mezzanine", 1);
            Refuses(drawing, "todavía no renombra un mezzanine: cámbiale el nombre en su página «Mezzanine»");
        }

        [Fact]
        public void APickTowerIsRefusedWithTheWayToRenameIt()
        {
            // I-79 Lote 12: the same as the mezzanine.
            var drawing = new I81Drawing();
            drawing.Add(I81RenameKit.PickTower, "bad", "T", "corte", 1);
            drawing.Add(I81RenameKit.PickTower, "bad", "T", "cara", 0);
            Refuses(drawing, "todavía no renombra una torre de picking: cámbiale el nombre en su página «Torre de picking»");
        }

        [Fact]
        public void ABeamIsRefusedWithTheWayToRenameIt()
        {
            // I-88: as the mezzanine, its views are its own words.
            var drawing = new I81Drawing();
            drawing.Add(I81RenameKit.SteelBeam, "bad", "V", "viga-frontal", 0);
            drawing.Add(I81RenameKit.SteelBeam, "bad", "V", "viga-planta", 0);
            Refuses(drawing, "todavía no renombra una viga: cámbiale el nombre en su página «Viga»");
        }

        [Fact]
        public void AColumnIsRefusedWithTheWayToRenameIt()
        {
            var drawing = new I81Drawing();
            drawing.Add(I81RenameKit.SteelColumn, "bad", "C", "columna-frontal", 0);
            drawing.Add(I81RenameKit.SteelColumn, "bad", "C", "columna-planta", 0);
            Refuses(drawing, "todavía no renombra una columna: cámbiale el nombre en su página «Columna»");
        }

        [Fact]
        public void AFrameIsRefusedWithTheWayToRenameIt()
        {
            var drawing = new I81Drawing();
            drawing.Add(I81RenameKit.SteelFrame, "bad", "M", "marco-frontal", 0);
            drawing.Add(I81RenameKit.SteelFrame, "bad", "M", "marco-planta", 0);
            Refuses(drawing, "todavía no renombra un marco rígido: cámbiale el nombre en su página «Marco rígido»");
        }

        [Theory]
        [InlineData(I81RenameKit.PushBack, "de lado", 0, "qué vista dibuja")]
        [InlineData(I81RenameKit.Selective, "lateral", -1, "qué vista dibuja")]
        [InlineData(I81RenameKit.Selective, "frontal", 1, "«Actualizar»")] // a fondo it has not
        [InlineData(I81RenameKit.Selective, "lateral", 9, "«Actualizar»")] // a post it has not
        [InlineData(I81RenameKit.Dynamic, "lateral", 9, "«Actualizar»")]
        [InlineData(I81RenameKit.PushBack, "lateral", 9, "«Actualizar»")]
        [InlineData(I81RenameKit.PushBack, "frontal", 7, "qué vista dibuja")]
        [InlineData(I81RenameKit.Cantilever, "lateral", 3, "«Actualizar»")] // a station it has not
        public void AViewThatIsNotKnownOrWhosePartIsGoneStopsTheRack(string kind, string view, int section, string reason)
        {
            var drawing = new I81Drawing();
            drawing.Add(kind, "bad", "R", view, section);
            Refuses(drawing, reason);
        }

        [Fact]
        public void TheFrontOfASideThePushBackHasNotStopsTheRack()
        {
            var drawing = new I81Drawing();
            foreach (var section in new[] { 2, 3 })
            {
                drawing = new I81Drawing();
                drawing.Add(I81RenameKit.PushBack, "bad", "R", "frontal", section); // side B of a one-way rack
                Refuses(drawing, "«Actualizar»");
            }
        }

        [Theory]
        [ClassData(typeof(I81Kinds))]
        public void ADesignThatCannotBeReadStopsTheRack(string kind)
        {
            foreach (var design in new[] { "no es un diseño", "{}", string.Empty })
            {
                var drawing = new I81Drawing();
                drawing.AddRaw(
                    new RackEmbedStore().Serialize(new RackEmbedDocument { Kind = kind, Id = "bad", Name = "R", View = "planta", Design = design }), "R");
                if (kind == I81RenameKit.Cama && design == "{}") continue; // an empty bed is a bed with everything by default
                if (kind == I81RenameKit.Selective && design == "{}") continue; // the same
                Refuses(drawing, "no se puede");
            }
        }

        [Fact]
        public void ViewsWithDifferentDesignsStopTheRack()
        {
            foreach (var kind in I81RenameKit.Kinds.Where(kind => kind != I81RenameKit.Cama))
            {
                var drawing = new I81Drawing();
                var design = I81RenameKit.Design(kind, "R");
                drawing.Add(kind, "bad", "R", "planta", -1, design, "R - planta");
                drawing.Add(kind, "bad", "R", "lateral", 0, Other(kind, design), "R - lateral 1");
                Refuses(drawing, "mismo diseño");
            }
        }

        /// <summary>AUTH-13 has nothing to compare two camas with, not even equal ones, and RackCad never makes a second one: it is not decided here.</summary>
        [Fact]
        public void ASecondBlockOfACamaStopsTheRack()
        {
            var drawing = new I81Drawing();
            var design = I81RenameKit.Design(I81RenameKit.Cama, "R");
            drawing.Add(I81RenameKit.Cama, "bad", "R", design: design, block: "R");
            drawing.Add(I81RenameKit.Cama, "bad", "R", design: design, block: "R copia");
            Refuses(drawing, "No se pudo comprobar");
        }

        private static string Other(string kind, string design)
        {
            var (from, to) = kind switch
            {
                I81RenameKit.Selective => ("\"PalletDepth\":48", "\"PalletDepth\":50"),
                I81RenameKit.Cantilever => ("\"ColumnCentreSpacing\": 96", "\"ColumnCentreSpacing\": 98"),
                I81RenameKit.Cabecera => ("\"Height\": 132", "\"Height\": 133"),
                _ => ("\"PalletWeight\": 1000", "\"PalletWeight\": 1001"),
            };
            Assert.Contains(from, design);
            var at = design.IndexOf(from, StringComparison.Ordinal);
            return design.Substring(0, at) + to + design.Substring(at + from.Length);
        }

        [Fact]
        public void ViewsThatOnlyDifferInTheNameInsideStopTheRackAndTheBomLeavesItOutAsBefore()
        {
            var drawing = new I81Drawing();
            drawing.Add(I81RenameKit.Selective, "bad", "R", "frontal", 0, I81RenameKit.Design(I81RenameKit.Selective, "R"), "R");
            drawing.Add(I81RenameKit.Selective, "bad", "R", "planta", -1, I81RenameKit.Design(I81RenameKit.Selective, "Otro"), "R - planta");
            Assert.False(I81Bom.Authority(drawing, "bad").IsSuccess);
            Refuses(drawing, "mismo diseño");
            Assert.False(I81Bom.Authority(drawing, "bad").IsSuccess);
        }

        [Fact]
        public void EnvelopesWithOtherNamesAndOneDesignAreRenamedAndItIsSaid()
        {
            var drawing = new I81Drawing();
            var design = I81RenameKit.Design(I81RenameKit.Selective, "R");
            drawing.Add(I81RenameKit.Selective, "a", " ", "frontal", 0, design, "Uno");
            drawing.Add(I81RenameKit.Selective, "a", "Segundo", "lateral", 0, design, "Dos");
            drawing.Add(I81RenameKit.Selective, "a", "Tercero", "planta", -1, design, "Tres");
            var plan = drawing.Plan(I81RenameKit.Options("N "), "a");
            Assert.Equal("Segundo", plan.Rows[0].CurrentName); // the first one that says something, in the order they were made
            Assert.Contains(plan.Notices, notice => notice.Contains("nombres distintos"));
            Assert.Equal(RackRenameOutcomeKind.Written, drawing.Apply(plan).Kind);
            Assert.Equal("N 1", drawing.Names()["a"]);
        }

        [Fact]
        public void ANameThatCannotBeChangedAloneStopsTheRack()
        {
            var drawing = new I81Drawing();
            var design = I81RenameKit.Design(I81RenameKit.Selective, "R");
            drawing.Add(I81RenameKit.Selective, "bad", "R", design: design.Replace("\"Name\":\"R\"", "\"Name\":\"R\",\"name\":\"R\""));
            Refuses(drawing, "más de una vez");
        }

        [Fact]
        public void ALockedLayerStopsTheRackAndIsNamed()
        {
            var placed = new I81Drawing();
            placed.LockedLayers.Add("RACKS");
            placed.Add(I81RenameKit.Selective, "bad", "R", layer: "racks");
            Refuses(placed, "capa bloqueada «racks»");

            var label = new I81Drawing();
            label.LockedLayers.Add("ROTULOS");
            label.Add(I81RenameKit.Selective, "bad", "R", texts: label.Label("R", 9.0, "ROTULOS"));
            Refuses(label, "dibujado en la capa bloqueada «ROTULOS»");

            // Another text in a locked layer is nobody's business.
            var other = new I81Drawing();
            other.LockedLayers.Add("ROTULOS");
            other.Add(I81RenameKit.Selective, "a", "R", texts: new[] { other.Label("R", 9.0), other.Label("F1", 6.0, "ROTULOS") });
            Assert.True(other.Plan(I81RenameKit.Options("N "), "a").CanApply);
        }

        [Fact]
        public void WorkTheWindowHasNotWrittenStopsTheRack()
        {
            var drawing = new I81Drawing();
            AddSelectivo(drawing, "a", 1);
            AddSelectivo(drawing, "b", 1);
            var request = I81RenameKit.Request(I81RenameKit.Options("N "), "a", "b") with { Drafts = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase) { ["A"] = "Tiene cambios sin escribir." } };
            var plan = drawing.Plan(request);
            Assert.Equal("Tiene cambios sin escribir.", plan.Rows[0].Message);
            Assert.Equal((RackRenameRowState.Error, RackRenameRowState.Renamed), (plan.Rows[0].State, plan.Rows[1].State));
            Assert.False(plan.CanApply);
        }

        // ---- N-13: names that end repeated ------------------------------------------------------------------------

        [Theory]
        [InlineData("otro de fuera")]
        [InlineData("otro que se quita")]
        [InlineData("entre dos nuevos")]
        public void ARepeatedNameIsAllowedAndSaidWhoeverHasIt(string holder)
        {
            var drawing = new I81Drawing();
            AddSelectivo(drawing, "a", 2);
            var request = I81RenameKit.Request(I81RenameKit.Options(perFondo: true) with { Separator = string.Empty }, "a");
            if (holder == "entre dos nuevos")
            {
                // «1» and «2» together are «12», which is also the twelfth identifier.
                var others = Enumerable.Range(3, 10).Select(place => "r" + place).ToArray();
                foreach (var id in others) AddSelectivo(drawing, id, 1);
                request = I81RenameKit.Request(request.Options, others.Prepend("a").ToArray());
            }
            else
            {
                AddSelectivo(drawing, "z", 1, "12");
                if (holder == "otro que se quita") request = request with { Entries = request.Entries.Append(new RackRenameEntry("z", false)).ToList() };
            }

            var plan = drawing.Plan(request);
            Assert.Equal(("12", RackRenameRowState.Renamed, "Otro rack del dibujo se llama igual."), (plan.Rows[0].NewName, plan.Rows[0].State, plan.Rows[0].Message));
            Assert.Equal(holder == "entre dos nuevos" ? 2 : 1, plan.Rows.Count(row => row.Message != null));
            Assert.Contains(plan.Notices, notice => notice.Contains("otro rack del dibujo") && notice.Contains("Se puede aplicar"));
            Assert.Empty(plan.Errors);
            Assert.Equal(RackRenameOutcomeKind.Written, drawing.Apply(plan).Kind);
            Assert.Equal(2, drawing.Names().Values.Count(name => name == "12"));
        }

        [Fact]
        public void ANameThatItsHolderLeavesIsNotRepeated()
        {
            var drawing = new I81Drawing();
            AddSelectivo(drawing, "a", 1, "1");
            AddSelectivo(drawing, "b", 1, "2");
            var plan = drawing.Plan(I81RenameKit.Options(), "b", "a"); // each one takes the name of the other
            Assert.All(plan.Rows, row => Assert.Null(row.Message));
            Assert.DoesNotContain(plan.Notices, notice => notice.Contains("otro rack del dibujo"));
        }

        // Data that is there and cannot be read may be a view of any rack.
        public static TheoryData<string> Unreadable => new TheoryData<string>
        {
            string.Empty, "   ", "no es un sobre", "[]", "null", "{\"Id\":",
            "{\"SchemaVersion\":\"9.0\",\"Kind\":\"selective\",\"Id\":\"x\",\"Design\":\"{}\"}",
            "{\"Kind\":\"selective\",\"Id\":\"x\",\"id\":\"y\",\"Name\":\"R\",\"Design\":\"{}\"}",
            "{\"Kind\":\"selective\",\"Id\":\"x\",\"Name\":\"R\",\"Name\":\"S\",\"Design\":\"{}\"}",
        };

        [Theory]
        [MemberData(nameof(Unreadable))]
        public void DataThatIsThereAndCannotBeReadStopsEverything(string payload)
        {
            var drawing = new I81Drawing();
            AddSelectivo(drawing, "a", 1);
            drawing.AddRaw(payload, "ROTO");
            var before = drawing.Everything();
            var plan = drawing.Plan(I81RenameKit.Options("N "), "a");
            Assert.False(plan.CanApply);
            Assert.Contains("«ROTO»", plan.Errors[0]);
            Assert.Throws<InvalidOperationException>(() => drawing.Apply(plan));
            Assert.Equal(before, drawing.Everything());
            Assert.Equal(0, drawing.Writes);
        }

        [Fact]
        public void WhatBelongsToAnExternalReferenceOrHasNoIdentityStopsNothing()
        {
            var drawing = new I81Drawing();
            AddSelectivo(drawing, "a", 1);
            drawing.AddRaw("ilegible", "PLANO|ROTO", isExternal: true);
            drawing.AddRaw(new RackEmbedStore().Serialize(new RackEmbedDocument { Kind = "selective", Name = "Suelto", Design = "{}" }), "SUELTO");
            drawing.AddBlock("PUERTA");
            Assert.Equal(RackRenameOutcomeKind.Written, drawing.Apply(drawing.Plan(I81RenameKit.Options("N "), "a")).Kind);
            Assert.Equal("Suelto", drawing.Definitions.Select(definition => RackRenameEnvelope.Read(definition.Payload)).Single(embed => embed != null && embed.Id == null).Name);
        }

        [Fact]
        public void ARackThatIsNotInTheDrawingIsSaid()
        {
            var plan = new I81Drawing().Plan(I81RenameKit.Options("N "), "a");
            Assert.Equal("Ya no está en el dibujo.", plan.Rows[0].Message);
            Assert.False(plan.CanApply);
        }
    }
}
