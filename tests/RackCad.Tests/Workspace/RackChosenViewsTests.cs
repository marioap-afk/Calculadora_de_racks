#nullable enable
using System;
using System.Linq;
using RackCad.Application.Persistence;
using RackCad.Application.VentanaRackCad;
using RackCad.Application.Workspace;
using Xunit;

namespace RackCad.Tests;

// I-95 (G7): a rack whose views do not carry the same design opens from the view the user clicked, and only that view is the base of its write.
public class RackChosenViewsTests
{
    private static readonly RackSiblingDesignsVerdict Differ = new(RackSiblingDesignsOutcome.Divergent, RackSiblingDesigns.DivergentText, null);

    private static RackSiblingView View(string handle, string design, string kind = RackEmbedDocument.KindDynamic, string name = "DIN 1")
        => new(handle, new RackEmbedDocument { Kind = kind, Id = "R1", Name = name, Design = design });

    private static readonly RackSiblingView[] Views = { View("2A1", "{1}"), View("2A2", "{2}"), View("2A3", "{1}") };

    [Fact]
    public void TheChosenViewOpensAndWithoutOneTheReasonStays()
    {
        Assert.Equal((1, null), RackChosenViews.Decide(Differ, Views, new RackChosenView(4, "2A2")));
        Assert.Equal((-1, RackSiblingDesigns.DivergentText), RackChosenViews.Decide(Differ, Views, null));
        Assert.Equal((-1, RackSiblingDesigns.DivergentText), RackChosenViews.Decide(Differ, Views, new RackChosenView(4, " ")));
        Assert.Equal((-1, RackChosenViews.GoneText), RackChosenViews.Decide(Differ, Views, new RackChosenView(4, "FF")));

        // Views that coincide need no choice; when it is not known whether they do, the chosen one opens too, as RACKEDITAR does.
        Assert.Equal((0, null), RackChosenViews.Decide(new RackSiblingDesignsVerdict(RackSiblingDesignsOutcome.Same, null, null), Views, null));
        Assert.Equal((2, null), RackChosenViews.Decide(new RackSiblingDesignsVerdict(RackSiblingDesignsOutcome.Unverifiable, "?", null), Views, new RackChosenView(4, "2A3")));
    }

    [Fact]
    public void AWriteNeedsTheViewAsItWasWhenItsEditorOpened()
    {
        var stamp = RackChosenViews.StampOf(Views[1].Envelope);
        Assert.Equal((1, null), RackChosenViews.Decide(Differ, Views, new RackChosenView(4, "2A2", stamp)));

        foreach (var changed in new[] { View("2A2", "{3}"), View("2A2", "{2}", name: "Otro") })
            Assert.Equal((-1, RackChosenViews.ChangedText), RackChosenViews.Decide(Differ, new[] { Views[0], changed }, new RackChosenView(4, "2A2", stamp)));
    }

    [Fact]
    public void ViewsOfTwoSystemsAreNeverWrittenOver()
        => Assert.Equal((-1, RackChosenViews.KindsText),
            RackChosenViews.Decide(Differ, new[] { Views[0], View("2A9", "{1}", RackEmbedDocument.KindSelective) }, new RackChosenView(4, "2A1")));

    [Fact]
    public void TheSelectionSaysTheViewOnlyWhenItIsOne()
    {
        DefinitionFact Fact(string? view) => new(true, "R1", View: view);
        Assert.Equal(SelectionContext.One("R1", "2A1"), SelectionContext.Classify(new[] { Fact("2A1"), Fact("2A1") }, 0));
        Assert.Equal(SelectionContext.One("R1"), SelectionContext.Classify(new[] { Fact("2A1"), Fact("2A2") }, 0));
        Assert.Equal(SelectionContext.One("R1"), SelectionContext.Classify(new[] { Fact("2A1"), Fact(null) }, 0));
        Assert.NotEqual(SelectionContext.One("R1", "2A1"), SelectionContext.One("R1", "2A2"));
        Assert.Null(SelectionContext.Classify(new[] { Fact("2A1"), new DefinitionFact(true, "R2", View: "2A2") }, 0).View);
    }

    // AutoCAD cannot run here: the reader gives the handle of the definition, and each door takes the chosen view in its read and its update.
    [Fact]
    public void TheReaderAndTheDoorsAreWired()
    {
        Assert.Contains("new DefinitionFact(true, envelope.Id, View: definitionId.Handle.ToString())",
            WorkspaceHostSource.Code("src/RackCad.Plugin/Workspace/WorkspaceSelectionReader.cs"), StringComparison.Ordinal);

        const string Folder = "src/RackCad.Plugin/VentanaRackCad/";
        foreach (var (file, takes) in new[] { ("RackCadRackDoorCommands.cs", 4), ("RackCadCabeceraDoorCommands.cs", 2), ("RackCadCamaDoorCommands.cs", 2),
                     ("RackCadCantileverDoorCommands.cs", 2), ("RackCadPushBackDoorCommands.cs", 2) })
            Assert.Equal(takes, WorkspaceHostSource.Count(WorkspaceHostSource.Code(Folder + file), @"TakesTheChosenView\(pending\.RequestId, pending\.RackId, ref siblings, blocks\)"));

        var port = WorkspaceHostSource.Code(Folder + "RackCadRackDoorPort.ChosenView.cs");
        Assert.Contains("_chosenView?.RequestId == requestId", port, StringComparison.Ordinal);
        Assert.Contains("blocks.Insert(0, first);", port, StringComparison.Ordinal);
    }
}
