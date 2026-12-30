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

    // I-95: the write is confirmed and only the read after it failed. It said «No se escribieron», which was false.
    [Fact]
    public void WrittenButNotReadAgainIsNotAWriteThatFailed()
    {
        var redrawn = new RackDesignWritten(3, "R", true, "Escrito.");
        var unread = RackPropertiesRules.AnswerForRackWrite(redrawn, null, null, "eLockViolation");
        Assert.Equal((true, (string?)null, "eLockViolation"), (unread.Written, unread.PropertiesError, unread.PropertiesUnread));
        Assert.Equal("Escrito. También escribió sus propiedades, pero no se pudieron volver a leer: eLockViolation", unread.Message);

        // No base that was not read: nothing can be written over it until it is read again.
        Assert.Equal((false, false, RackPropertiesRules.NotReadAfterWriteText, (string?)null),
            (unread.Properties.Writable, unread.Properties.Divergent, unread.Properties.Reason, unread.Properties.Fingerprint));

        var alone = RackPropertiesDoorRules.AnswerForWrite(3, "R", unread);
        Assert.Equal((true, RackPropertiesDoorRules.WrittenUnreadText + "eLockViolation"), (alone.Written, alone.Message));
        Assert.Same(unread.Properties, alone.Properties);

        // The other two answers are the ones of before.
        var after = Read(true);
        var written = RackPropertiesRules.AnswerForRackWrite(redrawn, null, after, null);
        Assert.Equal(redrawn with { Message = "Escrito. También escribió sus propiedades.", Properties = after }, written);
        Assert.Equal(redrawn with { Message = "Escrito. Pero sus propiedades no se escribieron: x", PropertiesError = "x" },
            RackPropertiesRules.AnswerForRackWrite(redrawn, "x", null, null));
    }

    // The same, where AutoCAD writes: the read is after the write and in its own try, and «Actualizar todo» still confirms nothing it could not check.
    [Fact]
    public void TheReadAfterTheWriteHasItsOwnFailure()
    {
        var body = WorkspaceHostSource.BodyOf(WorkspaceHostSource.Code("src/RackCad.Plugin/RackPropertiesDoorData.cs"), @"internal\s+static\s+RackDesignWritten\s+WithRackProperties\s*\(");
        var last = -1;
        foreach (var step in new[]
                 {
                     "CustomPropertiesExecutor.ExecuteRackDraft(", "else written = blocks[0].BlockId;", "error = ex.Message;", "if (!written.IsNull)",
                     "after = Read(document, written);", "unread = ex.Message;", "RackPropertiesRules.AnswerForRackWrite(answer, error, after, unread)",
                 })
        {
            var at = body.IndexOf(step, StringComparison.Ordinal);
            Assert.True(at > last, step);
            last = at;
        }

        var set = WorkspaceHostSource.BodyOf(WorkspaceHostSource.Code("src/RackCad.Plugin/VentanaRackCad/RackCadUpdateAllCommands.cs"), @"private\s+UpdateAllApplied\s+RackWritten\s*\(");
        Assert.Matches(@"if \(withProperties\.PropertiesUnread != null\)\s+return UpdateAllApplied\.Failed\(", set);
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
