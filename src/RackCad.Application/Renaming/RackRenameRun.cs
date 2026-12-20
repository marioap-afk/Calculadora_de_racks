using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using RackCad.Application.Persistence;

namespace RackCad.Application.Renaming
{
    /// <summary>
    /// The drawing while a renaming is applied: inside one lock and one transaction, which whoever implements it confirms only when the run says it
    /// wrote, and abandons otherwise. Nothing here may confirm on its own.
    /// </summary>
    public interface IRackRenameDrawing
    {
        /// <summary>The drawing as it is now: the references and the texts of the views of those racks, and where each reference picked is.</summary>
        RackRenameSnapshot Read(IReadOnlyCollection<string> rackIds);

        /// <summary>One definition as it is now, after writing it; null when it is not there.</summary>
        RackRenameDefinition ReadBack(string definitionKey);

        void WriteEnvelope(string definitionKey, RackEmbedDocument embed);

        void WriteLabel(string textKey, string text);

        void RenameBlock(string definitionKey, string name);

        /// <summary>
        /// Marks the references of that definition as changed, so confirming draws them again, and so does an Undo. False when one of them is inside
        /// another block: only a regeneration shows that one.
        /// </summary>
        bool RefreshReferences(string definitionKey);
    }

    public enum RackRenameOutcomeKind
    {
        /// <summary>Everything was written and read back: the transaction is to be confirmed.</summary>
        Written,

        /// <summary>The drawing is not the one that was approved: nothing was written, and there is another plan to approve.</summary>
        Changed,

        /// <summary>Every rack already had its name: nothing was written.</summary>
        NothingToDo,
    }

    /// <summary>The run stopped, and its message is for the user. What any other exception says is for the log.</summary>
    public sealed class RackRenameException : Exception
    {
        public RackRenameException(string message) : base(message)
        {
        }
    }

    public sealed record RackRenameOutcome(RackRenameOutcomeKind Kind, RackRenamePlan Plan, RackRenameReading Reading, bool NeedsRegen);

    /// <summary>
    /// Applies a plan that was approved (I-81 §2.8): it reads the drawing again, makes the same plan on it, writes only when it is the same one and
    /// reads back what it wrote. What fails throws, and whoever owns the transaction abandons it whole.
    /// </summary>
    public static class RackRenameRun
    {
        /// <param name="drafts">Of those RackIds, the ones with work the RackCad window has not written, each with its reason: asked now and not when the window opened.</param>
        public static RackRenameOutcome Apply(
            IRackRenameDrawing drawing, RackRenamePlan approved, Func<IReadOnlyCollection<string>, IReadOnlyDictionary<string, string>> drafts,
            Func<RackRenameSnapshot, IReadOnlyCollection<string>, RackRenameReading> read)
        {
            if (drawing == null) throw new ArgumentNullException(nameof(drawing));
            if (approved == null) throw new ArgumentNullException(nameof(approved));
            if (drafts == null) throw new ArgumentNullException(nameof(drafts));
            if (read == null) throw new ArgumentNullException(nameof(read));

            var rackIds = approved.Request.Entries.Select(entry => entry.RackId).ToList();
            var snapshot = drawing.Read(rackIds);
            var reading = read(snapshot, rackIds);
            var plan = RackRenamePlan.Of(reading, approved.Request.Now(snapshot.Selected) with { Drafts = drafts(reading.WrittenIds) });
            if (!string.Equals(plan.Signature, approved.Signature, StringComparison.Ordinal)) return new RackRenameOutcome(RackRenameOutcomeKind.Changed, plan, reading, false);
            if (plan.ChangeCount == 0) return new RackRenameOutcome(RackRenameOutcomeKind.NothingToDo, plan, reading, false);

            var writes = plan.Writes(); // all of it composed before the first one is written (ADR-0039 §9)
            foreach (var write in writes)
            {
                drawing.WriteEnvelope(write.DefinitionKey, write.Embed);
                if (write.DrawsLabel) drawing.WriteLabel(write.LabelKey, write.LabelText);
            }

            var current = snapshot.Definitions.ToDictionary(definition => definition.Key, definition => definition.BlockName, StringComparer.Ordinal);
            var renames = writes.Where(write => write.BlockName != null).Select(write => (write.DefinitionKey, current[write.DefinitionKey], write.BlockName)).ToList();
            var mark = Guid.NewGuid().ToString("N");
            foreach (var (key, name) in RackRenameBlockNames.Steps(renames, snapshot.BlockNames, index => "RACKRENOMBRAR-" + mark + "-" + index.ToString(CultureInfo.InvariantCulture)))
                drawing.RenameBlock(key, name);

            var needsRegen = false;
            foreach (var write in writes.Where(write => write.DrawsLabel)) needsRegen |= !drawing.RefreshReferences(write.DefinitionKey);

            foreach (var write in writes) RequireWritten(drawing.ReadBack(write.DefinitionKey), write, write.BlockName ?? current[write.DefinitionKey]);
            return new RackRenameOutcome(RackRenameOutcomeKind.Written, plan, reading, needsRegen);
        }

        private static void RequireWritten(RackRenameDefinition found, RackRenameWrite write, string blockName)
        {
            var label = write.LabelKey == null ? null : found?.Texts.FirstOrDefault(text => string.Equals(text.Key, write.LabelKey, StringComparison.Ordinal));
            if (found != null
                && string.Equals(RackRenameReading.FingerprintOf(found.Embed), RackRenameReading.FingerprintOf(write.Embed), StringComparison.Ordinal)
                && string.Equals(found.BlockName, blockName, StringComparison.Ordinal)
                && (write.LabelKey == null || string.Equals(label?.Text, write.LabelText, StringComparison.Ordinal)))
                return;
            throw new RackRenameException("El bloque «" + blockName + "» no quedó como se pidió al volver a leerlo.");
        }
    }
}
