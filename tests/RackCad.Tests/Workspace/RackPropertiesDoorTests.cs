#nullable enable
using System;
using RackCad.Application.CustomProperties;
using RackCad.Application.VentanaRackCad;
using Xunit;

namespace RackCad.Tests;

/// <summary>I-95: the door to the properties of a rack without its editor. The rules are pure; the commands, by their source.</summary>
public class RackPropertiesDoorTests
{
    private const string Commands = "src/RackCad.Plugin/RackPropiedadesVentanaCommands.cs";

    private static RackPropertiesRead Read(bool writable, string? reason = null) =>
        new(writable, false, reason, Array.Empty<CustomPropertyDraftEntry>(), Array.Empty<RackPropertiesViewSummary>(), 1, "fp");

    [Fact]
    public void ThePropertiesAloneHaveTheirOwnNoteAndWhatIsReadOnlyKeepsItsReason()
    {
        var read = RackPropertiesDoorRules.Alone(Read(true));
        Assert.Equal((RackPropertiesDoorRules.NoteText, "fp"), (read.Reason, read.Fingerprint));
        Assert.Equal("x", RackPropertiesDoorRules.Alone(Read(false, "x")).Reason);
        Assert.Null(RackPropertiesDoorRules.Alone(null));
    }

    [Fact]
    public void TheAnswerSaysWhetherTheyWereWrittenAndWhyNot()
    {
        var done = new RackDesignWritten(3, "R", true, " También escribió sus propiedades.", Properties: Read(true));
        Assert.Equal(new RackPropertiesDoorWritten(3, "R", true, RackPropertiesDoorRules.WrittenText, done.Properties), RackPropertiesDoorRules.AnswerForWrite(3, "R", done));

        var changed = RackPropertiesDoorRules.AnswerForWrite(3, "R", done with { PropertiesError = RackPropertiesRules.ChangedText });
        Assert.Equal((false, RackPropertiesDoorRules.ChangedText), (changed.Written, changed.Message)); // not «Cierra el editor»: there is none
        Assert.Equal("No se escribieron las propiedades: x.", RackPropertiesDoorRules.AnswerForWrite(3, "R", done with { PropertiesError = "x." }).Message);
        Assert.False(RackPropertiesDoorRules.AnswerForWrite(3, "R", null).Written);
    }

    // AutoCAD cannot run here: the read writes nothing and leaves no undo; the write goes through the edge of «Actualizar» and redraws nothing.
    [Fact]
    public void TheReadWritesNothingAndTheWriteTouchesOnlyTheProperties()
    {
        var code = WorkspaceHostSource.Code(Commands);
        Assert.Contains("[CommandMethod(\"" + RackPropertiesDoorRules.ReadCommand + "\", CommandFlags.NoUndoMarker | CommandFlags.NoHistory)]", code, StringComparison.Ordinal);
        Assert.Contains("[CommandMethod(\"" + RackPropertiesDoorRules.WriteCommand + "\")]", code, StringComparison.Ordinal);
        Assert.DoesNotMatch(@"StartTransaction|LockDocument|RackBlockData|Redefine|Regen|ExecuteRack|Apply\w+Edit|\.Design\b", code);

        var read = WorkspaceHostSource.BodyOf(code, @"public void ReadProperties\(\)");
        Assert.DoesNotContain("WithRackProperties", read, StringComparison.Ordinal);
        Assert.Contains("RackPropertiesDoorData.Read(document, blocks[0].BlockId)", read, StringComparison.Ordinal);

        var write = WorkspaceHostSource.BodyOf(code, @"public void WriteProperties\(\)");
        var drawing = write.IndexOf("pending.Document != RackCadRackDoorPort.KeyOf(document)", StringComparison.Ordinal);
        Assert.True(drawing >= 0 && write.IndexOf("RackPropertiesDoorData.WithRackProperties(", StringComparison.Ordinal) > drawing);
        Assert.Equal(1, WorkspaceHostSource.Count(code, @"RackPropertiesDoorData\.WithRackProperties\("));
    }
}
