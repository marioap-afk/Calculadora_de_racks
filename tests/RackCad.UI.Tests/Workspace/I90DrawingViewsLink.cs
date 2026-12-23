#nullable enable
using System;
using System.Collections.Generic;
using System.Linq;
using RackCad.Application.Systems.Shared;
using RackCad.Application.Workspace;
using RackCad.Domain.Systems.Shared;
using RackCad.UI.VentanaRackCad;
using Xunit;

namespace RackCad.UI.Tests
{
    /// <summary>
    /// I-90 (V10): «Solo las que faltan» of the common panel «Insertar vista…», end to end, the same for every system of the panel: the
    /// envelopes of the drawing as the plugin persists them (each address through <see cref="RackViewCodec.Encode"/>), projected by the real
    /// <see cref="BrowserRackSummaries.ProjectAll"/>, answered by the summary port, read by the list of the window, given to the editor and
    /// shown by its panel, whose «Insertar» reaches the door with the missing views only. Then what makes the window stop knowing: a change of
    /// the drawing since the list was read, another drawing, an envelope of the rack that cannot be interpreted.
    /// </summary>
    internal static class I90DrawingViewsLink
    {
        /// <summary>The facts of the views of a rack as the plugin writes them: View, Section and Kind from the codec of the system.</summary>
        public static BrowserRackFact[] Facts(RackSystemKind system, string rackId, string name, IEnumerable<RackViewAddress> views)
            => views.Select(a =>
            {
                var syntax = RackViewCodec.Encode(system, a);
                return new BrowserRackFact(true, rackId, syntax.Kind, syntax.View, name, syntax.Section);
            }).ToArray();

        /// <summary>
        /// The scenario. <paramref name="openPanel"/> opens «Insertar vista…» of the editor of the rack (already open) and gives its panel.
        /// Returns what the panel sent to «Insertar» (the missing views, in their order), for the caller to compare with the write of its door.
        /// </summary>
        public static IReadOnlyList<RackViewAddress> Run(
            WorkspaceBrowserSummaryPortDouble summary,
            WorkspacePortDouble host,
            RackCadWindowViewModel window,
            RackSystemKind system,
            string rackId,
            string expectedKind,
            Func<RackViewInsertPanelViewModel> openPanel)
        {
            var original = summary.ListResponder!;
            var listed = original(new WorkspaceRequest(new SessionId(7)), false).Racks;
            var entry = Assert.Single(listed, r => r.RackId == rackId);

            var panel = openPanel();

            // Before: the list gives kinds of view only (no address), as the list of an older reading would: «Solo las que faltan» is off.
            Assert.Null(entry.ViewAddresses);
            Assert.False(panel.CanOnlyMissing);
            Assert.False(panel.Choice.KnowsDrawing);

            // The drawing has the first and the last view the draft offers (the first one only, with two), written by the codec of the system.
            var offered = panel.Choice.Options.Select(o => o.Address).ToList();
            Assert.True(offered.Count >= 2, "the scenario needs two views or more");
            var inDrawing = offered.Count >= 3 ? new[] { offered[0], offered[offered.Count - 1] } : new[] { offered[0] };
            var facts = Facts(system, rackId, entry.Name ?? rackId, inDrawing);
            Assert.All(facts, f => Assert.Equal(expectedKind, f.Kind)); // the Kind of the codec is the one of the envelope of the system
            var projected = Assert.Single(BrowserRackSummaries.ProjectAll(facts));
            Assert.Equal(inDrawing, projected.ViewAddresses!.ToArray());

            var current = Replace(listed, projected);
            summary.ListResponder = (_, _) => BrowserRackList.Ready(current);
            window.RackList.Reload();

            // The open panel follows the reading (correction 6): it knows the drawing by address and says which view is which.
            Assert.True(panel.Choice.KnowsDrawing);
            Assert.True(panel.CanOnlyMissing);
            Assert.False(panel.OnlyMissing); // off by default: the behaviour of before
            var items = panel.Groups.SelectMany(g => g.Options).ToList();
            Assert.Equal(inDrawing.OrderBy(a => offered.IndexOf(a)), items.Where(i => i.IsInDrawing).Select(i => i.Address).OrderBy(a => offered.IndexOf(a)));
            Assert.StartsWith("En el dibujo ya hay " + inDrawing.Length + (inDrawing.Length == 1 ? " vista" : " vistas") + " de este rack: ",
                panel.ExistingText, StringComparison.Ordinal);

            // «Solo las que faltan» and «Todas»: the views of the drawing cannot be marked; the order is the missing ones, in their order.
            panel.OnlyMissing = true;
            Assert.True(panel.OnlyMissing);
            Assert.All(items.Where(i => i.IsInDrawing), i => Assert.False(i.CanMark));
            Assert.True(panel.MarkAllViews());
            var missing = offered.Where(a => !inDrawing.Contains(a)).ToList();
            Assert.Equal(missing, panel.Choice.ToInsert.ToArray());
            Assert.Empty(panel.Choice.MarkedInDrawing);
            Assert.False(panel.Toggle(offered[0])); // a view of the drawing cannot be marked

            // The drawing changes after the reading (a view erased or placed since; the host forgets the list and does not read it on its
            // own): the window no longer knows, «Solo las que faltan» turns off and nothing that was marked is lost.
            summary.ListResponder = (_, _) => BrowserRackList.Outdated();
            host.Snapshot = WorkspacePanelFixtures.Ready(session: 7) with { DrawingChangeCount = 1 };
            window.Refresh();
            Assert.False(panel.Choice.KnowsDrawing);
            Assert.False(panel.CanOnlyMissing);
            Assert.False(panel.OnlyMissing);
            Assert.DoesNotContain(items, i => i.IsInDrawing);
            Assert.Equal(missing, panel.Choice.ToInsert.ToArray());
            Assert.StartsWith("No disponible", panel.OnlyMissingHelp, StringComparison.Ordinal);

            // Read again: known again, and «Solo las que faltan» must be asked for again.
            summary.ListResponder = (_, _) => BrowserRackList.Ready(current);
            window.RackList.Reload();
            Assert.True(panel.CanOnlyMissing);
            Assert.False(panel.OnlyMissing);

            // An envelope of the rack that cannot be interpreted: the rack is unknown (never a guess of which view it is).
            var doubtful = facts.Concat(new[] { new BrowserRackFact(false, rackId, null, null, null) }).ToArray();
            var unknown = Assert.Single(BrowserRackSummaries.ProjectAll(doubtful));
            Assert.Null(unknown.ViewAddresses);
            summary.ListResponder = (_, _) => BrowserRackList.Ready(Replace(listed, unknown));
            window.RackList.Reload();
            Assert.False(panel.CanOnlyMissing);

            summary.ListResponder = (_, _) => BrowserRackList.Ready(current);
            window.RackList.Reload();
            Assert.True(panel.CanOnlyMissing);

            // Another drawing presented: the list is not of the drawing of the draft.
            host.Snapshot = WorkspacePanelFixtures.Ready(session: 8) with { DrawingChangeCount = 1 };
            window.Refresh();
            Assert.False(panel.CanOnlyMissing);
            host.Snapshot = WorkspacePanelFixtures.Ready(session: 7) with { DrawingChangeCount = 1 };
            window.Refresh();
            window.RackList.Reload();
            Assert.True(panel.CanOnlyMissing);

            // «Insertar»: only the missing views go to the door.
            panel.OnlyMissing = true;
            Assert.Equal(missing, panel.Choice.ToInsert.ToArray());
            Assert.True(panel.Insert(), panel.Reason);
            return missing;
        }

        private static IReadOnlyList<BrowserRackListEntry> Replace(IReadOnlyList<BrowserRackListEntry> listed, BrowserRackListEntry entry)
            => listed.Select(r => r.RackId == entry.RackId ? entry : r).ToList();
    }
}
