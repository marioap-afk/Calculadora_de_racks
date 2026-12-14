#nullable enable
using System;
using System.Collections.Generic;
using System.Linq;
using RackCad.Application.Persistence;
using RackCad.Application.ProjectVariables;
using RackCad.Application.Systems.Selective;
using RackCad.Application.VentanaRackCad;
using RackCad.Domain.Systems.Selective;
using Xunit;

namespace RackCad.Tests;

// I-74 (Proposal V5 §6.3, CR-03): the window renews the base of «Modificado», the target of «Descartar» and the observation only with a
// confirmation BOUND to what the request persisted. The two rules are pure: ConfirmSelectiveWrite (a rack that was in the drawing) and
// ConfirmSelectiveInsertion (the first insertion of a new one). That the views of a rack coincide confirms nothing.
public class SelectiveWriteConfirmationTests
{
    private const string RackId = "GUID-SEL-CONFIRMA";
    private const string HolguraId = "8a1d4e77-2c93-4b60-8f15-6e0b93a7c221";
    private const string PeralteId = "5c1e2b9a-7d34-4e6f-9a10-3b8c7d2e4f51";

    private static readonly SelectivePalletDesignStore Store = new();

    private static SelectivePalletDesign Design(double tolerance)
    {
        var design = new SelectivePalletDesign
        {
            PostId = "POSTE",
            PostPeralte = 3.0,
            PalletTolerance = tolerance,
            VerticalClearance = 6.0,
            FloorBeamRise = 4.0,
            PalletDepth = 48.0,
            DepthCount = 1,
            DrawBasePlate = true,
        };
        var bay = new SelectiveBayDesign { FloorBeam = true };
        bay.Levels.Add(new SelectiveCell { Pallet = new Tarima { Frente = 42.0, Alto = 60.0 }, PalletCount = 2, BeamId = "LARGUERO", BeamPeralte = 4.0 });
        design.Bays.Add(bay);
        return design;
    }

    // The document of the drawing BEFORE the write: literal, «Selectivo A».
    private static string Old() => Store.Serialize(SelectivePalletDesignDocument.From(Design(4.0), RackId, "Selectivo A"));

    // What the write persisted: another tolerance, another name, the clearance bound to a variable and the peralte to another one.
    private static string New(bool linked = true)
    {
        var document = SelectivePalletDesignDocument.From(Design(3.0), RackId, "Selectivo B");
        if (linked)
        {
            document.PropertyValues = new Dictionary<string, SelectivePropertyValueDocument>
            {
                [ProjectPropertyIds.SelectiveVerticalClearanceToken] = SelectivePropertyValueDocument.ToProjectVariable(HolguraId),
                [ProjectPropertyIds.SelectivePostPeralteToken] = SelectivePropertyValueDocument.ToProjectVariable(PeralteId),
            };
            document.SchemaVersion = SelectivePalletDesignDocument.PromotedSchemaVersion;
        }

        return Store.Serialize(document);
    }

    private static ProjectVariablesReadResult Register(bool withVariables = true)
    {
        var document = ProjectVariablesDocument.CreateNew();
        if (withVariables)
        {
            document.Variables = new List<ProjectVariableDocument>
            {
                Variable(HolguraId, "Holgura estándar", 10.0),
                Variable(PeralteId, "Peralte", 3.14159),
            };
        }

        return ProjectVariablesReadResult.Readable(document);
    }

    private static ProjectVariableDocument Variable(string id, string name, double value) => new()
    {
        VariableId = id,
        Name = name,
        Type = VariableType.Length.ToString(),
        Definition = new ProjectVariableDefinitionDocument { Kind = "literal", Value = value },
    };

    private static RackSiblingView View(string designJson, int index, string name = "Selectivo B")
        => new("DEF-" + index, new RackEmbedDocument
        {
            Kind = RackEmbedDocument.KindSelective,
            View = index == 0 ? RackEmbedDocument.ViewFrontal : index == 1 ? RackEmbedDocument.ViewLateral : RackEmbedDocument.ViewPlanta,
            Section = index == 1 ? 0 : -1,
            Id = RackId,
            Name = name,
            Design = designJson,
        });

    private static IReadOnlyList<RackSiblingView> Views(string designJson, int count, string name = "Selectivo B")
        => Enumerable.Range(0, count).Select(i => View(designJson, i, name)).ToList();

    // P-34a (I-08): the views agree with each other on the document of BEFORE the write: a coherent re-read, but not of what was persisted.
    [Theory]
    [InlineData(1)]
    [InlineData(3)]
    public void ACoherentReReadOfThePreviousDocumentIsNotConfirmed(int views)
    {
        var persisted = New();
        Assert.NotNull(RackDoorRules.ConfirmSelectiveWrite(8, RackId, persisted, true, Views(persisted, views), Register()));

        Assert.Null(RackDoorRules.ConfirmSelectiveWrite(8, RackId, persisted, true, Views(Old(), views, "Selectivo A"), Register()));
    }

    // P-34b (I-08): without a redraw confirmed by the half, nothing is confirmed, whatever the re-read says.
    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void WithoutAConfirmedRedrawNothingIsConfirmed(bool reReadIsWhatWasPersisted)
    {
        var persisted = New();
        Assert.NotNull(RackDoorRules.ConfirmSelectiveWrite(8, RackId, persisted, true, Views(persisted, 2), Register()));

        var after = reReadIsWhatWasPersisted ? Views(persisted, 2) : Views(Old(), 2, "Selectivo A");
        Assert.Null(RackDoorRules.ConfirmSelectiveWrite(8, RackId, persisted, false, after, Register()));
    }

    // P-34c (I-08): a bound confirmation IS the answer of the opening on what was persisted, member by member, its observation included;
    // the name comes from what was persisted.
    [Fact]
    public void ALinkedConfirmationIsTheAnswerForSelectiveOpenOfWhatWasPersistedMemberByMember()
    {
        var persisted = New();

        var confirmed = RackDoorRules.ConfirmSelectiveWrite(8, RackId, persisted, true, Views(persisted, 3), Register());

        Assert.NotNull(confirmed);
        var expected = RackDoorRules.AnswerForSelectiveOpen(8, RackId, RackEmbedDocument.KindSelective, persisted, Register());
        Assert.True(expected.Opens, expected.Reason);
        Assert.Equal((expected.RequestId, expected.RackId, expected.Opens, expected.Kind, expected.Name, expected.EffectiveDesignJson, expected.Reason),
            (confirmed!.RequestId, confirmed.RackId, confirmed.Opens, confirmed.Kind, confirmed.Name, confirmed.EffectiveDesignJson, confirmed.Reason));
        Assert.Equal("Selectivo B", confirmed.Name);
        Assert.Equal(expected.LinkedPropertyStates!.OrderBy(p => p.Key.Value), confirmed.LinkedPropertyStates!.OrderBy(p => p.Key.Value));
        Assert.Equal(expected.LinkedVariableNames!.OrderBy(p => p.Key.Value), confirmed.LinkedVariableNames!.OrderBy(p => p.Key.Value));
        Assert.Equal(expected.DimensionStyles, confirmed.DimensionStyles);
        Assert.Equal(expected.Properties, confirmed.Properties);
        Assert.NotNull(confirmed.Opening);
        Assert.Equal(expected.Opening, confirmed.Opening);
        Assert.NotNull(confirmed.LinkedOptions);
        Assert.Equal(Catalogue(), expected.LinkedOptions!.Keys.OrderBy(p => p.Value, StringComparer.Ordinal));
        Assert.Equal(Catalogue(), confirmed.LinkedOptions!.Keys.OrderBy(p => p.Value, StringComparer.Ordinal));
        foreach (var property in Catalogue())
        {
            var expectedOptions = expected.LinkedOptions[property];
            var confirmedOptions = confirmed.LinkedOptions[property];
            Assert.Equal(expectedOptions.IsUsable, confirmedOptions.IsUsable);
            Assert.Equal(expectedOptions.Error, confirmedOptions.Error);
            Assert.Equal(expectedOptions.Options.Select(o => (o.VariableId, o.Name, o.LiteralValue)),
                confirmedOptions.Options.Select(o => (o.VariableId, o.Name, o.LiteralValue)));
            Assert.Equal(expectedOptions.Domain, confirmedOptions.Domain);
        }

        Assert.True(confirmed.IsLinked(ProjectPropertyIds.SelectiveVerticalClearance));
        Assert.True(confirmed.IsLinked(ProjectPropertyIds.SelectivePostPeralte));
    }

    // The properties of the catalogue of linked properties, in the order of their identity.
    private static List<PropertyId> Catalogue()
        => SelectiveLinkedProperties.All.Ordered().Concat(SelectiveLinkedProperties.All.OfElements()).Select(descriptor => descriptor.PropertyId).OrderBy(p => p.Value, StringComparer.Ordinal).ToList();

    // P-L02-18 (I-74 Lote 02, Proposal V3 §4.1): the read of a Selectivo of the drawing — the opening and the confirmed one — carries the
    // options of the properties of the catalogue, those of the battery, each the one ForProperty gives from the same register.
    [Fact]
    public void TheReadOfASelectivoOfTheDrawingCarriesLinkedOptionsWithTheThreePropertiesOfTheCatalog()
    {
        var persisted = New();
        var opened = RackDoorRules.AnswerForSelectiveOpen(8, RackId, RackEmbedDocument.KindSelective, persisted, Register());
        var confirmed = RackDoorRules.ConfirmSelectiveWrite(8, RackId, persisted, true, Views(persisted, 2), Register());
        Assert.True(opened.Opens, opened.Reason);
        Assert.NotNull(confirmed);
        Assert.Equal(LinkedPropertyContractCases.CatalogTokens.Concat(LinkedPropertyContractCases.CatalogElementRows).OrderBy(token => token, StringComparer.Ordinal),
            Catalogue().Select(property => property.Value));

        foreach (var read in new[] { opened, confirmed! })
        {
            Assert.NotNull(read.LinkedOptions);
            Assert.Equal(Catalogue(), read.LinkedOptions!.Keys.OrderBy(p => p.Value, StringComparer.Ordinal));
            foreach (var property in Catalogue())
            {
                var expected = LinkedPropertyOptions.ForProperty(property, Register());
                var options = read.LinkedOptions[property];
                Assert.True(options.IsUsable, options.Error);
                Assert.Equal(expected.IsUsable, options.IsUsable);
                Assert.Equal(expected.Error, options.Error);
                Assert.Equal(expected.Options.Select(o => (o.VariableId, o.Name, o.LiteralValue)), options.Options.Select(o => (o.VariableId, o.Name, o.LiteralValue)));
                Assert.Equal(expected.Domain, options.Domain);
            }
        }
    }

    // P-34d (I-08, K): views that disagree, a view that cannot be read, or a re-read that does not open confirm nothing.
    [Theory]
    [InlineData("divergentes")]
    [InlineData("ilegible")]
    [InlineData("no abre")]
    public void DivergentViewsAnUnreadableViewOrAReReadThatDoesNotOpenAreNotConfirmed(string reRead)
    {
        var persisted = New();
        var (after, register) = reRead switch
        {
            "divergentes" => ((IReadOnlyList<RackSiblingView>)new[] { View(persisted, 0), View(Old(), 1, "Selectivo A") }, Register()),
            "ilegible" => (new[] { View(persisted, 0), View("{ no es json", 1) }, Register()),
            _ => (Views(persisted, 2), Register(withVariables: false)), // the variables of the bindings are not in the register
        };

        Assert.Null(RackDoorRules.ConfirmSelectiveWrite(8, RackId, persisted, true, after, register));
    }

    // P-34e (I-08): the first insertion is bound by its fresh identity: one view or more, one authority, it opens and every state is literal.
    // The read carries the automatic name the drawing gave the rack.
    [Fact]
    public void AFirstInsertionOfLiteralsWithTheAutomaticNameIsConfirmed()
    {
        var inserted = Store.Serialize(SelectivePalletDesignDocument.From(Design(4.0), RackId, "Selectivo 1"));
        var expected = RackDoorRules.AnswerForSelectiveOpen(9, RackId, RackEmbedDocument.KindSelective, inserted, Register());

        var confirmed = RackDoorRules.ConfirmSelectiveInsertion(9, RackId, Views(inserted, 2, "Selectivo 1"), Register());

        Assert.NotNull(confirmed);
        Assert.True(confirmed!.Opens);
        Assert.Equal("Selectivo 1", confirmed.Name);
        Assert.Equal(expected.EffectiveDesignJson, confirmed.EffectiveDesignJson);
        Assert.All(confirmed.LinkedPropertyStates!.Values, state => Assert.Equal(LinkedPropertySourceKind.Literal, state.Source.Kind));
        Assert.NotNull(confirmed.Opening);
        Assert.Equal(expected.Opening, confirmed.Opening);
    }

    [Theory]
    [InlineData("no literal")]
    [InlineData("sin vistas")]
    public void AFirstInsertionWithANonLiteralStateOrWithNoViewIsNotConfirmed(string inserted)
    {
        var literal = Store.Serialize(SelectivePalletDesignDocument.From(Design(4.0), RackId, "Selectivo 1"));
        Assert.NotNull(RackDoorRules.ConfirmSelectiveInsertion(9, RackId, Views(literal, 1, "Selectivo 1"), Register()));

        var after = inserted == "no literal" ? Views(New(), 2) : new List<RackSiblingView>();
        Assert.Null(RackDoorRules.ConfirmSelectiveInsertion(9, RackId, after, Register()));
    }
}
