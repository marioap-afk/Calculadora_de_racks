using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json;
using System.Text.RegularExpressions;
using RackCad.Application.Bom;
using RackCad.Application.Catalogs;
using RackCad.Application.ComputedParameters;
using RackCad.Application.Persistence;
using RackCad.Application.Systems.Shared;
using Xunit;
using Rack = RackCad.Tests.StructuralSystemSchemaTests.Rack;
using Structural = RackCad.Tests.StructuralSystemSchemaTests.Structural;

namespace RackCad.Tests
{
    /// <summary>
    /// I-72 A-7 / ADR-0054 — las ENTRADAS de un rack guardado que lleva cabeceras estructurales: RACKEDITAR no lo abre
    /// en el editor clasico, la puerta de salida es una sola para los tres sistemas y solo muestra motivos que son
    /// motivos, y el lector AUTH-13 admite esas cabeceras unicamente en la linea estructural.
    /// <para>
    /// I-72 A-8 — un diseno guardado que mezcla los dos tipos de cabecera no se lee: ninguna entrada lo abre como formado.
    /// </para>
    /// </summary>
    public class StructuralRackEntryTests
    {
        private const string RackId = "5f0c1f0e-7a0b-4a57-9c39-1d2f6f0a7b11";

        private static RackCatalog Catalog => JsonRackCatalogProvider.FromBaseDirectory().Load();

        public static IEnumerable<object[]> Racks() => StructuralSystemSchemaTests.Racks();

        // The raw reader of AUTH-13 compares SHAPES: the rule of one cabecera type is of the store read (A-8), not its own.
        public static IEnumerable<object[]> WrapperRacks()
            => new[] { Rack.Dynamic, Rack.PushBack }.SelectMany(rack => new[]
            {
                new object[] { rack, Structural.RackDefault },
                new object[] { rack, Structural.Mixed }
            });

        private static string Kind(Rack rack)
            => rack == Rack.Selective ? RackEmbedDocument.KindSelective
                : rack == Rack.Dynamic ? RackEmbedDocument.KindDynamic
                : RackEmbedDocument.KindPushBack;

        private static string Json(Rack rack, Structural? structural) => StructuralSystemSchemaTests.Json(rack, structural);

        // ---- RACKEDITAR ------------------------------------------------------------------------------------------

        [Theory]
        [MemberData(nameof(Racks))]
        public void RackEditarGetsANoticeForARackWithStructuralCabeceras(Rack rack)
        {
            var notice = StructuralRack.ClassicEditNotice(Kind(rack), Json(rack, Structural.RackDefault));

            Assert.Equal(StructuralRack.ClassicEditNoticeText, notice);
            Assert.Contains("estructurales atornilladas", notice);
            Assert.Contains("ventana RackCad", notice);
        }

        [Theory]
        [MemberData(nameof(Racks))]
        public void AStoredDesignThatMixesTheTwoTypesNeverOpensInTheClassicEditor(Rack rack)
        {
            // I-72 A-8: such a design is not read. The Selectivo is recognized by its document and gets the notice; the
            // wrapper of a Dinámico or a Push Back does not read at all, so the classic path stops at its own «no se
            // pudieron leer los datos» with this reason, as with any design it cannot read.
            var json = Json(rack, Structural.Mixed);
            var notice = StructuralRack.ClassicEditNotice(Kind(rack), json);

            if (rack == Rack.Selective)
            {
                Assert.Equal(StructuralRack.ClassicEditNoticeText, notice);
                return;
            }

            Assert.Null(notice);
            var unreadable = Assert.Throws<InvalidOperationException>(() => new RackProjectStore().Deserialize(json));
            Assert.Equal(StructuralSystemSchema.MixedRejection, unreadable.Message);
        }

        [Theory]
        [MemberData(nameof(Racks))]
        public void RackEditarGetsNoNoticeForAFormedRackSoTheClassicPathGoesOnAsBefore(Rack rack)
        {
            Assert.Null(StructuralRack.ClassicEditNotice(Kind(rack), Json(rack, null)));
            Assert.Null(StructuralRack.ClassicEditNotice(Kind(rack), "{ esto no es JSON"));
            Assert.Null(StructuralRack.ClassicEditNotice(Kind(rack), string.Empty));
            Assert.Null(StructuralRack.ClassicEditNotice(Kind(rack), null));
        }

        [Fact]
        public void TheNoticeFollowsTheContentAndNotTheLine()
        {
            // A Selectivo that WAS structural stays on its line, but it carries no structural cabecera any more: the
            // classic editor has nothing to lose, so it opens as before and saves back on the same line.
            var store = new SelectivePalletDesignStore();
            var saved = store.Deserialize(Json(Rack.Selective, Structural.RackDefault));
            var formedAgain = store.Serialize(saved.WithDesign(StructuralSystemSchemaTests.Selective(null)));

            Assert.True(StructuralRack.IsOnStructuralLine(formedAgain));
            Assert.Null(StructuralRack.ClassicEditNotice(RackEmbedDocument.KindSelective, formedAgain));
        }

        [Theory]
        [InlineData("SelectiveKindHandler.cs", "RackSelectivoCommands.EditSelective(")]
        [InlineData("DynamicKindHandler.cs", "RackDinamicoCommands.EditDynamic(")]
        [InlineData("PushBackKindHandler.cs", "RackPushBackCommands.EditPushBack(")]
        public void TheHandlerGivesTheNoticeAndReturnsBeforeTheClassicEditor(string file, string classicEditor)
        {
            var edit = Member(Handler(file), "Edit");

            var notice = edit.IndexOf("StructuralRack.ClassicEditNotice(", StringComparison.Ordinal);
            var written = edit.IndexOf(".WriteMessage(", StringComparison.Ordinal);
            var leaves = edit.IndexOf("return;", StringComparison.Ordinal);
            var classic = edit.IndexOf(classicEditor, StringComparison.Ordinal);

            Assert.True(notice >= 0, "El handler no pide el aviso.");
            Assert.True(classic >= 0, "El handler ya no llega al editor clásico con un rack formado.");
            Assert.True(notice < written && written < leaves && leaves < classic,
                "El aviso debe escribirse y el handler debe salir ANTES de llamar al editor clásico.");
        }

        [Fact]
        public void TheGuardOfTheNoticeRecognizesTheHandlerOfA6AsNotGivingIt()
        {
            // The positive control: the Edit the three handlers had in A-6 must NOT pass the guard above.
            const string a6 = "public void Edit(Document document, ObjectId blockId, RackEmbedDocument embed)\n"
                + "            => RackSelectivoCommands.EditSelective(document, blockId, embed);\n\n        public BomBuildResult BuildBom(";

            var edit = Member(a6, "Edit");

            Assert.True(edit.IndexOf("StructuralRack.ClassicEditNotice(", StringComparison.Ordinal) < 0);
            Assert.Contains("RackSelectivoCommands.EditSelective(", edit);
        }

        // ---- la puerta de salida ---------------------------------------------------------------------------------

        [Theory]
        [InlineData("SelectiveKindHandler.cs")]
        [InlineData("DynamicKindHandler.cs")]
        [InlineData("PushBackKindHandler.cs")]
        [InlineData("CabeceraKindHandler.cs")]
        public void TheHandlerDelegatesItsOutputGateAndComposesNothing(string file)
        {
            var gate = Member(Handler(file), "OutputBlockedReason");

            Assert.Contains("RackOutputVerdict.HandlerBlockedReason(", gate);
            Assert.DoesNotContain("=> null", gate);
        }

        [Theory]
        [InlineData(Rack.Selective)]
        [InlineData(Rack.Dynamic)]
        public void BelowTheStructuralLineASelectivoAndADinamicoAreAllowedWithoutBeingRead(Rack rack)
        {
            var catalog = RackCatalogInput.Loaded(Catalog);

            Assert.Equal(RackOutputVerdictKind.Allow, RackOutputVerdict.Evaluate(Kind(rack), Json(rack, null), catalog).Kind);
            Assert.Equal(RackOutputVerdictKind.Allow, RackOutputVerdict.Evaluate(Kind(rack), "{ esto no es JSON", catalog).Kind);
            Assert.Equal(RackOutputVerdictKind.Allow, RackOutputVerdict.Evaluate(Kind(rack), null, catalog).Kind);
        }

        [Theory]
        [MemberData(nameof(Racks))]
        public void AStructuralRackThatCanBeProducedIsAllowed(Rack rack)
        {
            var decision = RackOutputVerdict.Evaluate(
                Kind(rack), Json(rack, Structural.RackDefault), RackCatalogInput.Loaded(Catalog));

            Assert.Equal(RackOutputVerdictKind.Allow, decision.Kind);
        }

        [Theory]
        [MemberData(nameof(Racks))]
        public void AStructuralRackWithoutACatalogIsUndetermined(Rack rack)
        {
            var decision = RackOutputVerdict.Evaluate(
                Kind(rack), Json(rack, Structural.RackDefault), RackCatalogInput.LoadFailed());

            Assert.Equal(RackOutputVerdictKind.Undetermined, decision.Kind);
            Assert.Equal(RackOutputUndeterminedReason.CatalogUnavailable, decision.UndeterminedReason);
        }

        [Theory]
        [MemberData(nameof(Racks))]
        public void AStoredDesignThatMixesTheTwoTypesIsUnreadableForTheGate(Rack rack)
        {
            // I-72 A-8: the read is of the store, and what the store refuses is «ilegible» (D-26), never a Deny that
            // shows the text of a read. The handler stays fail-open, as with any design it cannot read.
            var json = Json(rack, Structural.Mixed);

            var decision = RackOutputVerdict.Evaluate(Kind(rack), json, RackCatalogInput.Loaded(Catalog));

            Assert.Equal(RackOutputVerdictKind.Undetermined, decision.Kind);
            Assert.Equal(RackOutputUndeterminedReason.DesignUnreadable, decision.UndeterminedReason);
            Assert.Null(RackOutputVerdict.HandlerBlockedReason(Kind(rack), json, Catalog));
        }

        // ---- I-74: the entry of the post peralte on the structural line (P-41, P-24 site 2) -------------------------

        private const string VariableId = "8a1d4e77-2c93-4b60-8f15-6e0b93a7c221";

        /// <summary>
        /// The stored Selectivo of <paramref name="structural"/> with an entry of <c>selective.postPeralte</c> on it, as
        /// <paramref name="change"/> leaves it. The line is the one the document was born on: a structural rack is on 3.x.
        /// </summary>
        private static string SelectiveWithThePeralteEntry(
            Structural? structural, Action<SelectivePalletDesignDocument> change = null)
        {
            var store = new SelectivePalletDesignStore();
            var document = store.Deserialize(Json(Rack.Selective, structural));
            document.PropertyValues = new Dictionary<string, SelectivePropertyValueDocument>
            {
                [RackCad.Application.ProjectVariables.ProjectPropertyIds.SelectivePostPeralteToken] =
                    SelectivePropertyValueDocument.ToProjectVariable(VariableId),
            };
            change?.Invoke(document);
            return store.Serialize(document);
        }

        [Fact]
        public void AStructuralRackWithTheEntryOfThePeralteIsDeniedAndItsHandlerIsBlockedWithTheSameReason()
        {
            var json = SelectiveWithThePeralteEntry(Structural.RackDefault);

            var decision = RackOutputVerdict.Evaluate(RackEmbedDocument.KindSelective, json, RackCatalogInput.Loaded(Catalog));

            Assert.Equal(RackOutputVerdictKind.Deny, decision.Kind);
            Assert.Equal(RackCad.Application.Systems.Selective.SelectiveFormedOnlyBinding.RefusalText, decision.DenyReason);
            Assert.Equal(decision.DenyReason, RackOutputVerdict.HandlerBlockedReason(RackEmbedDocument.KindSelective, json, Catalog));
        }

        [Theory]
        [InlineData("formed on 3.x, linked")]
        [InlineData("explicit Formed, linked")]
        public void AFormedRackOnTheStructuralLineWithThePeralteLinkedOrFormedExplicitIsAllowed(string variant)
        {
            var json = SelectiveWithThePeralteEntry(null, document =>
            {
                document.SchemaVersion = SelectivePalletDesignDocument.StructuralSchemaVersion;
                if (variant == "explicit Formed, linked")
                {
                    document.HeaderConstruction = RackCad.Domain.RackFrames.FrameConstruction.Formed;
                }
            });
            Assert.True(StructuralRack.IsOnStructuralLine(json));

            var decision = RackOutputVerdict.Evaluate(RackEmbedDocument.KindSelective, json, RackCatalogInput.Loaded(Catalog));

            Assert.Equal(RackOutputVerdictKind.Allow, decision.Kind);
            Assert.Null(RackOutputVerdict.HandlerBlockedReason(RackEmbedDocument.KindSelective, json, Catalog));
        }

        [Theory]
        [InlineData("no catalog")]
        [InlineData("mixed")]
        public void WithoutACatalogOrWithAMixedDesignAStructuralRackWithTheEntryKeepsItsTreatmentOfBefore(string variant)
        {
            if (variant == "no catalog")
            {
                var json = SelectiveWithThePeralteEntry(Structural.RackDefault);

                var decision = RackOutputVerdict.Evaluate(RackEmbedDocument.KindSelective, json, RackCatalogInput.LoadFailed());

                Assert.Equal(RackOutputVerdictKind.Undetermined, decision.Kind);
                Assert.Equal(RackOutputUndeterminedReason.CatalogUnavailable, decision.UndeterminedReason);
                return;
            }

            // A structural rack that also carries a formed custom cabecera mixes the two types: the read refuses it before
            // the rule is asked, and «ilegible» stays «ilegible» (I-72 A-8).
            var mixed = SelectiveWithThePeralteEntry(Structural.RackDefault, document =>
                document.PostCabeceras.Add(new RackFrameProjectDocument()));

            var unreadable = RackOutputVerdict.Evaluate(RackEmbedDocument.KindSelective, mixed, RackCatalogInput.Loaded(Catalog));

            Assert.Equal(RackOutputVerdictKind.Undetermined, unreadable.Kind);
            Assert.Equal(RackOutputUndeterminedReason.DesignUnreadable, unreadable.UndeterminedReason);
            Assert.Null(RackOutputVerdict.HandlerBlockedReason(RackEmbedDocument.KindSelective, mixed, Catalog));
        }

        [Fact]
        public void OnlyABlockedOutputReasonIsADeny()
        {
            BillOfMaterials Blocked() => throw new RackOutputBlockedException(RackHeaderType.MixedReason);
            BillOfMaterials Linq() => new List<BillOfMaterials>().Single();
            BillOfMaterials Other() => throw new InvalidOperationException("Sequence contains no elements");

            var deny = RackOutputVerdict.Produce(Blocked);
            Assert.Equal(RackOutputVerdictKind.Deny, deny.Kind);
            Assert.Equal(RackHeaderType.MixedReason, deny.DenyReason);

            foreach (var failure in new Func<BillOfMaterials>[] { Linq, Other })
            {
                var decision = RackOutputVerdict.Produce(failure);
                Assert.Equal(RackOutputVerdictKind.Undetermined, decision.Kind);
                Assert.Equal(RackOutputUndeterminedReason.ResolveFailed, decision.UndeterminedReason);
            }
        }

        // ---- AUTH-13 ---------------------------------------------------------------------------------------------

        private static RackAuthoredSibling Sibling(Rack rack, string design)
        {
            var store = new RackEmbedStore();
            var embed = store.Deserialize(store.Serialize(
                RackEmbedComposer.Compose(null, Kind(rack), RackId, "Rack", "FRONTAL", 0, design)));
            return new RackAuthoredSibling("A1", embed.Kind, store.Serialize(embed), embed.Design);
        }

        [Theory]
        [MemberData(nameof(WrapperRacks))]
        public void TheRawReaderTakesStructuralCabecerasOnlyOnTheStructuralLine(Rack rack, Structural structural)
        {
            var onItsLine = Json(rack, structural);
            var below = StructuralSystemSchemaTests.AtVersion(onItsLine, "2.0");

            AuthoredRawReader.Read(Sibling(rack, onItsLine), RackId, Kind(rack));

            var refused = Assert.ThrowsAny<JsonException>(() => AuthoredRawReader.Read(Sibling(rack, below), RackId, Kind(rack)));
            Assert.Contains("AUTH-13", refused.Message);
        }

        [Theory]
        [InlineData(Rack.Dynamic)]
        [InlineData(Rack.PushBack)]
        public void TheRawReaderStillTakesAFormedRackOnItsOldLine(Rack rack)
        {
            AuthoredRawReader.Read(Sibling(rack, Json(rack, null)), RackId, Kind(rack));
        }

        // ---- el codigo de los handlers ---------------------------------------------------------------------------

        private static string Handler(string file)
        {
            var directory = new DirectoryInfo(AppContext.BaseDirectory);
            while (directory != null && !File.Exists(Path.Combine(directory.FullName, "RackCad.sln")))
            {
                directory = directory.Parent;
            }

            Assert.NotNull(directory);
            var source = File.ReadAllText(Path.Combine(directory.FullName, "src", "RackCad.Plugin", "KindHandlers", file));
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
    }
}
