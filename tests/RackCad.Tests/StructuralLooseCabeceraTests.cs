using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json;
using System.Text.Json.Nodes;
using System.Text.RegularExpressions;
using RackCad.Application.Bom;
using RackCad.Application.Catalogs;
using RackCad.Application.ComputedParameters;
using RackCad.Application.Persistence;
using RackCad.Application.RackFrames;
using RackCad.Domain.RackFrames;
using Xunit;

namespace RackCad.Tests
{
    /// <summary>
    /// I-72 (ADR-0053, decisions 4 and 6) — what the cabecera kind does with a loose cabecera through Application:
    /// its BOM, its re-stamp (INV-14), the equivalence between what the handler accepts and what the project
    /// population counts (INV-25), and the single output gate (INV-27). The link between the Plugin handler and these
    /// functions is watched by source guards, because the tests do not reference the Plugin.
    /// </summary>
    public class StructuralLooseCabeceraTests
    {
        private const string Cabecera = RackEmbedDocument.KindCabecera;

        private static RackCatalog Catalog => StructuralHeaderFixtures.Catalog;

        private static string Json(RackFrameConfiguration configuration)
            => new RackProjectStore().Serialize(RackProject.ForSelective(configuration));

        private static string StructuralJson(Action<RackFrameConfiguration> change = null)
        {
            var configuration = StructuralHeaderFixtures.Reference();
            change?.Invoke(configuration);
            return Json(configuration);
        }

        private static RackFrameConfiguration Formed()
        {
            var configuration = new RackFrameConfigurationFactory(Catalog)
                .Build(RackFrameTemplateCatalog.Default, TestCatalogIds.Profiles.Posts.Standard, 132.0, 42.0);
            configuration.Name = "Cabecera 1";
            return configuration;
        }

        private static string Edit(string json, Action<JsonObject> change)
        {
            var root = JsonNode.Parse(json).AsObject();
            change(root);
            return root.ToJsonString(new JsonSerializerOptions { WriteIndented = true });
        }

        private static string Unresolvable() => StructuralJson(configuration => configuration.Horizontals[0].Quantity = 2);

        // ---- The BOM of a loose cabecera -----------------------------------------------------------------------

        [Fact]
        public void TheBomOfAStructuralLooseCabeceraComesFromItsResolvedModel()
        {
            var header = LooseCabecera.Read(StructuralJson()).Header;

            var bom = LooseCabecera.BuildBom(header, Catalog, out var error);

            Assert.Null(error);
            Assert.Equal(10, bom.Lines.Single(line => line.Category == StructuralCabeceraBom.LatticePlate).Quantity);
            Assert.Equal(34.13, bom.Lines.Single(line => line.Category == BomBuilder.Horizontal).Length);
        }

        [Fact]
        public void TheBomOfAFormedLooseCabeceraIsTheOneOfTheFormedBuilder()
        {
            var json = Json(Formed());
            var header = LooseCabecera.Read(json).Header;

            var bom = LooseCabecera.BuildBom(header, Catalog, out var error);
            var before = BomBuilder.Build(new RackProjectStore().Deserialize(json).Header, Catalog);

            Assert.Null(error);
            Assert.Equal(
                before.Lines.Select(line => line.Category + "|" + line.ProfileId + "|" + line.Length + "|" + line.Quantity + "|" + line.Description),
                bom.Lines.Select(line => line.Category + "|" + line.ProfileId + "|" + line.Length + "|" + line.Quantity + "|" + line.Description));
        }

        [Fact]
        public void AStructuralCabeceraThatDoesNotResolveHasNoBomAndSaysWhy()
        {
            var header = LooseCabecera.Read(Unresolvable()).Header;

            var bom = LooseCabecera.BuildBom(header, Catalog, out var error);

            Assert.Null(bom);
            Assert.Contains("cantidad", error);
        }

        // ---- INV-14: duplicate and re-stamp keep the construction ----------------------------------------------

        [Fact]
        public void RestampingAStructuralCabeceraKeepsItsConstructionAndItsSlot()
        {
            var restamped = LooseCabecera.Restamp(StructuralJson(), "Cabecera 7", out var error);

            Assert.Null(error);
            var root = JsonNode.Parse(restamped).AsObject();
            Assert.False(root.ContainsKey("Header"));
            Assert.Equal("Cabecera 7", (string)root["StructuralHeader"]["Name"]);

            var header = LooseCabecera.Read(restamped).Header;
            Assert.Equal(FrameConstruction.StructuralBolted, header.Construction);
            Assert.Equal("Cabecera 7", header.Name);
            Assert.Equal(8.0, header.CelosiaStartElevation);
            Assert.Equal(StructuralHeaderFixtures.PlateM, header.LeftPost.LatticePlateCatalogId);
            Assert.Equal(StructuralHeaderFixtures.ReferenceElevations, header.Horizontals.Select(h => h.Elevation));
        }

        [Fact]
        public void RestampingAFormedCabeceraWritesExactlyWhatItWroteBefore()
        {
            var json = Json(Formed());
            var store = new RackProjectStore();
            var project = store.Deserialize(json);
            project.Header.Name = "Cabecera 7";
            var before = store.Serialize(project);

            Assert.Equal(before, LooseCabecera.Restamp(json, "Cabecera 7", out var error));
            Assert.Null(error);
        }

        [Fact]
        public void RestampingAnUnreadableDesignFailsWithItsReasonInsteadOfReturningTheOriginal()
        {
            var mismatch = Edit(StructuralJson(), root => root["StructuralHeader"].AsObject().Remove("Construction"));

            Assert.Null(LooseCabecera.Restamp(mismatch, "Cabecera 7", out var error));
            Assert.False(string.IsNullOrWhiteSpace(error));
        }

        // ---- INV-25: the handler's read and the population reader agree ----------------------------------------

        public static IEnumerable<object[]> Designs()
        {
            yield return new object[] { "estructural" };
            yield return new object[] { "formada" };
            yield return new object[] { "estructural que no resuelve" };
            yield return new object[] { "ranura sin construccion" };
            yield return new object[] { "campo en Header" };
            yield return new object[] { "envoltorio sin cabecera" };
            yield return new object[] { "no es JSON" };
            yield return new object[] { "vacio" };
        }

        [Theory]
        [MemberData(nameof(Designs))]
        public void WhatTheHandlerReadsIsExactlyWhatThePopulationCounts(string design)
        {
            string json;
            bool expected;
            switch (design)
            {
                case "estructural": json = StructuralJson(); expected = true; break;
                case "formada": json = Json(Formed()); expected = true; break;
                // Readable is not the same as resolvable: the population counts it and the output gate blocks it.
                case "estructural que no resuelve": json = Unresolvable(); expected = true; break;
                case "ranura sin construccion":
                    json = Edit(StructuralJson(), root => root["StructuralHeader"].AsObject().Remove("Construction")); expected = false; break;
                case "campo en Header":
                    json = Edit(Json(Formed()), root => root["Header"]["Construction"] = "StructuralBolted"); expected = false; break;
                case "envoltorio sin cabecera": json = "{\"SchemaVersion\":\"2.0\",\"Kind\":\"Selective\",\"Header\":null}"; expected = false; break;
                case "no es JSON": json = "{ esto no es JSON"; expected = false; break;
                default: json = string.Empty; expected = false; break;
            }

            var handlerReads = LooseCabecera.TryRead(json, out var header);

            Assert.Equal(expected, handlerReads);
            Assert.Equal(handlerReads, header != null);
            Assert.Equal(handlerReads, new RackMetricDesignReader().IsReadable(Cabecera, json));
        }

        // ---- INV-27: the single output gate --------------------------------------------------------------------

        [Fact]
        public void TheOutputGateAllowsAStructuralCabeceraThatResolves()
        {
            var decision = RackOutputVerdict.Evaluate(Cabecera, StructuralJson(), RackCatalogInput.Loaded(Catalog));

            Assert.Equal(RackOutputVerdictKind.Allow, decision.Kind);
            Assert.Null(RackOutputVerdict.HandlerBlockedReason(Cabecera, StructuralJson(), Catalog));
        }

        [Fact]
        public void TheOutputGateDeniesAStructuralCabeceraThatDoesNotResolveWithItsReason()
        {
            var decision = RackOutputVerdict.Evaluate(Cabecera, Unresolvable(), RackCatalogInput.Loaded(Catalog));

            Assert.Equal(RackOutputVerdictKind.Deny, decision.Kind);
            Assert.Contains("cantidad", decision.DenyReason);
            Assert.Equal(decision.DenyReason, RackOutputVerdict.HandlerBlockedReason(Cabecera, Unresolvable(), Catalog));
        }

        [Fact]
        public void WithoutACatalogTheGateIsUndeterminedAndTheHandlerDoesNotBlock()
        {
            var decision = RackOutputVerdict.Evaluate(Cabecera, StructuralJson(), RackCatalogInput.LoadFailed());

            Assert.Equal(RackOutputVerdictKind.Undetermined, decision.Kind);
            Assert.Equal(RackOutputUndeterminedReason.CatalogUnavailable, decision.UndeterminedReason);
        }

        [Theory]
        [InlineData("formada")]
        [InlineData("ilegible")]
        [InlineData("vacio")]
        public void AFormedOrUnreadableCabeceraIsAllowedAsBefore(string design)
        {
            var json = design == "formada" ? Json(Formed()) : design == "ilegible" ? "{ esto no es JSON" : string.Empty;

            Assert.Equal(RackOutputVerdictKind.Allow, RackOutputVerdict.Evaluate(Cabecera, json, RackCatalogInput.Loaded(Catalog)).Kind);
            // Not even a failed catalog changes it: nothing of the formed cabecera is read past its construction.
            Assert.Equal(RackOutputVerdictKind.Allow, RackOutputVerdict.Evaluate(Cabecera, json, RackCatalogInput.LoadFailed()).Kind);
            Assert.Null(RackOutputVerdict.HandlerBlockedReason(Cabecera, json, Catalog));
        }

        [Theory]
        [InlineData(RackEmbedDocument.KindSelective)]
        [InlineData(RackEmbedDocument.KindDynamic)]
        [InlineData(RackEmbedDocument.KindCantilever)]
        [InlineData(RackEmbedDocument.KindCama)]
        public void TheKindsThatWereAllowedWithoutReadingStillAre(string kind)
        {
            Assert.Equal(RackOutputVerdictKind.Allow, RackOutputVerdict.Evaluate(kind, Unresolvable(), RackCatalogInput.Loaded(Catalog)).Kind);
        }

        // ---- Source guards: the Plugin handler delegates and composes nothing ----------------------------------

        private static string Handler()
        {
            var directory = new DirectoryInfo(AppContext.BaseDirectory);
            while (directory != null && !File.Exists(Path.Combine(directory.FullName, "RackCad.sln")))
            {
                directory = directory.Parent;
            }

            Assert.NotNull(directory);
            var source = File.ReadAllText(Path.Combine(directory.FullName, "src", "RackCad.Plugin", "KindHandlers", "CabeceraKindHandler.cs"));
            var withoutBlocks = Regex.Replace(source, @"/\*.*?\*/", string.Empty, RegexOptions.Singleline);
            return Regex.Replace(withoutBlocks, @"//[^\r\n]*", string.Empty);
        }

        /// <summary>The text of one member, from its name to the next member of the class.</summary>
        private static string Member(string code, string name)
        {
            var start = code.IndexOf(name + "(", StringComparison.Ordinal);
            Assert.True(start >= 0, "No se encontro " + name);
            var next = Regex.Match(code.Substring(start + name.Length), @"\n\s*(public|private|internal)\s");
            return next.Success ? code.Substring(start, name.Length + next.Index) : code.Substring(start);
        }

        [Fact]
        public void TheCabeceraHandlerDelegatesItsOutputGateAndComposesNothing()
        {
            var gate = Member(Handler(), "OutputBlockedReason");

            Assert.Contains("RackOutputVerdict.HandlerBlockedReason(", gate);
            Assert.DoesNotContain("StructuralCabeceraResolver", gate);
            Assert.DoesNotContain("LooseCabecera.Resolve", gate);
            Assert.DoesNotMatch(@"=>\s*null\s*;", gate);
        }

        [Fact]
        public void TheCabeceraHandlerRestampsAndCountsThroughTheLooseCabeceraFunctions()
        {
            var code = Handler();

            Assert.Contains("LooseCabecera.Restamp(", Member(code, "RestampDesign"));
            Assert.Contains("LooseCabecera.BuildBom(", code);
            Assert.Contains("LooseCabecera.Read(", code);
            // The default read refuses a structural cabecera: none of the handler's own reads may go back to it.
            Assert.DoesNotContain("RackProjectStore", code);
            Assert.DoesNotContain("BomBuilder.Build(", code);
        }

        [Fact]
        public void TheGuardRecognizesTheHandlerOfMainAsNotDelegating()
        {
            // The positive control of the two guards above: the text main had must NOT pass them.
            const string main = "public string OutputBlockedReason(RackEmbedDocument embed, RackCatalog catalog) => null;\n\n        public RestampResult RestampDesign(";

            var gate = Member(main, "OutputBlockedReason");

            Assert.DoesNotContain("RackOutputVerdict.HandlerBlockedReason(", gate);
            Assert.Matches(@"=>\s*null\s*;", gate);
        }

        // ---- INV-16b: RACKEDITAR on a structural cabecera gives a notice and never reaches the classic editor ----

        [Theory]
        [InlineData("resuelve")]
        [InlineData("no resuelve")]
        [InlineData("desnuda")]
        public void RackEditarGetsANoticeForAStructuralLooseCabecera(string design)
        {
            var json = design == "resuelve" ? StructuralJson()
                : design == "no resuelve" ? Unresolvable()
                : new RackFrameProjectStore().Serialize(StructuralHeaderFixtures.Reference());

            var notice = LooseCabecera.ClassicEditNotice(json);

            Assert.Equal(LooseCabecera.ClassicEditNoticeText, notice);
            Assert.Contains("estructural atornillada", notice);
            Assert.Contains("ventana RackCad", notice);
        }

        [Theory]
        [InlineData("formada")]
        [InlineData("formada desnuda")]
        [InlineData("ilegible")]
        [InlineData("vacio")]
        [InlineData("nulo")]
        public void RackEditarGetsNoNoticeForAnythingElseSoTheClassicPathGoesOnAsBefore(string design)
        {
            var json = design == "formada" ? Json(Formed())
                : design == "formada desnuda" ? new RackFrameProjectStore().Serialize(Formed())
                : design == "ilegible" ? "{ esto no es JSON"
                : design == "vacio" ? string.Empty
                : null;

            Assert.Null(LooseCabecera.ClassicEditNotice(json));
        }

        [Fact]
        public void TheCabeceraHandlerGivesTheNoticeAndReturnsBeforeTheClassicEditor()
        {
            var edit = Member(Handler(), "Edit");

            var notice = edit.IndexOf("LooseCabecera.ClassicEditNotice(", StringComparison.Ordinal);
            var written = edit.IndexOf(".WriteMessage(", StringComparison.Ordinal);
            var leaves = edit.IndexOf("return;", StringComparison.Ordinal);
            var classic = edit.IndexOf("RackCabeceraCommands.EditCabecera(", StringComparison.Ordinal);

            Assert.True(notice >= 0, "El handler no pide el aviso.");
            Assert.True(classic >= 0, "El handler ya no llega al editor clásico con una formada.");
            Assert.True(notice < written && written < leaves && leaves < classic,
                "El aviso debe escribirse y el handler debe salir ANTES de llamar al editor clásico.");
        }

        [Fact]
        public void TheGuardOfTheNoticeRecognizesTheHandlerOfG1AsNotGivingIt()
        {
            // The positive control: the Edit the handler had before G2 must NOT pass the guard above.
            const string g1 = "public void Edit(Document document, ObjectId blockId, RackEmbedDocument embed)\n"
                + "            => RackCabeceraCommands.EditCabecera(document, blockId, embed);\n\n        public BomBuildResult BuildBom(";

            var edit = Member(g1, "Edit");

            Assert.True(edit.IndexOf("LooseCabecera.ClassicEditNotice(", StringComparison.Ordinal) < 0);
            Assert.Contains("RackCabeceraCommands.EditCabecera(", edit);
        }
    }
}
