#nullable enable
using System;
using System.Collections.Generic;
using System.Linq;
using RackCad.Application.Catalogs;
using RackCad.Application.Systems.Mezzanine;
using RackCad.Application.VentanaRackCad;
using RackCad.Application.Workspace;
using RackCad.Domain.Systems.Mezzanine;
using RackCad.UI.VentanaRackCad;
using RackCad.UI.Workspace;
using Xunit;

namespace RackCad.UI.Tests
{
    /// <summary>
    /// I-90: «Insertar vista…» of the page «Mezzanine» with the controls of the panel of the other systems, keeping its plan by floor, its cuts and its one
    /// point: «Todas las plantas» (V03, V04), the views the drawing already has and «Solo las que faltan» (V10), and the summary before inserting (V02).
    /// </summary>
    public class I90MezzanineViewsTests
    {
        private sealed class MezzanineDoor : IRackCadMezzanineDoorPort
        {
            public List<RackDoorRequest> Reads { get; } = new();

            public List<MezzanineWriteRequest> Writes { get; } = new();

            public event Action<RackDesignRead>? DesignRead { add { } remove { } }

            public event Action<RackDesignWritten>? DesignWritten { add { } remove { } }

            public event Action<long>? RequestStarted { add { } remove { } }

            public event Action<MezzanineDesignRead>? MezzanineRead;

            public event Action<MezzanineWritten>? MezzanineWritten;

            public RackCadClassicResult RequestDesign(RackDoorRequest request) => RackCadClassicResult.Started();

            public RackCadClassicResult RequestDynamicUpdate(RackDoorWrite write) => RackCadClassicResult.Started();

            public RackCadClassicResult RequestMezzanineDesign(RackDoorRequest request)
            {
                Reads.Add(request);
                return RackCadClassicResult.Started();
            }

            public RackCadClassicResult RequestMezzanineWrite(MezzanineWriteRequest request)
            {
                Writes.Add(request);
                return RackCadClassicResult.Started();
            }

            public void Abandon(long requestId)
            {
            }

            public void Read(MezzanineDesignRead read) => MezzanineRead?.Invoke(read);

            public void Written(MezzanineWritten answer) => MezzanineWritten?.Invoke(answer);
        }

        private static readonly Lazy<RackCatalog> LoadedCatalog = new(UiSupport.LoadCatalogSafe);

        private sealed class Rig
        {
            public Rig()
            {
                Host = new WorkspacePortDouble { Snapshot = WorkspacePanelFixtures.Ready(session: 7) };
                var summary = new WorkspaceBrowserSummaryPortDouble
                {
                    ListResponder = (_, _) => BrowserRackList.Ready(new[] { new BrowserRackListEntry("MEZ-1", "Norte", "mezzanine", new[] { "planta-general" }) }),
                };
                var panel = new WorkspacePanelViewModel(Host, _ => { }, new WorkspaceNavigationPortDouble(), summary, new WorkspacePilotEditPortDouble());
                Window = new RackCadWindowViewModel(panel, null, null, Door, () => LoadedCatalog.Value);
                Window.Refresh();
            }

            public WorkspacePortDouble Host { get; }

            public MezzanineDoor Door { get; } = new();

            public RackCadWindowViewModel Window { get; }

            public MezzaninePageViewModel Page => Window.Mezzanine;

            /// <summary>«Editar aquí» of MEZ-1, answered with the views it has in the drawing.</summary>
            public void OpenNorte(params MezzanineViewKey[] drawn)
            {
                var rack = MezzanineExample.Create(LoadedCatalog.Value) with { Name = "Norte" };
                Window.OpenRack("MEZ-1");
                Window.EditMezzanineHere();
                var request = Door.Reads.Last();
                Door.Read(new MezzanineDesignRead(request.RequestId, request.RackId, true, rack.Name, rack, null, Array.Empty<MezzanineLevelSet>()) { Drawn = drawn });
                Assert.True(Page.IsEditing, Page.StatusText);
            }
        }

        private static MezzanineViewKey Plan(int floor) => new(MezzanineViewKind.Plan, floor);

        private static MezzanineViewChoice Choice(MezzaninePageViewModel page, MezzanineViewKey key) => page.ViewGroups.SelectMany(g => g.Views).Single(v => v.Key == key);

        private static void Mark(MezzaninePageViewModel page, string text) => page.ViewMarks.Buttons.Single(button => button.Text == text).Press();

        [Fact]
        public void ANewMezzanineKnowsNothingOfTheDrawingAndSaysWhatItWillInsert()
        {
            var page = new Rig().Page;
            Assert.False(page.IsEditing);
            Assert.False(page.CanOnlyMissing);
            page.OnlyMissing = true;
            Assert.False(page.OnlyMissing);
            Assert.Equal(string.Empty, page.DrawnText);

            // The views it starts with (MezzanineViews.DefaultKeys): the plans and the first cut, now with their count before inserting.
            var plans = page.ChosenViews.Count(key => key.Kind == MezzanineViewKind.Plan);
            Assert.True(plans > 1);
            Assert.StartsWith("Se insertarán " + page.ChosenViews.Count + " vistas: " + plans + " plantas de piso y 1 corte, con un solo punto",
                page.ViewsSummary, StringComparison.Ordinal);
            Assert.DoesNotContain("se vuelven a dibujar", page.ViewsSummary, StringComparison.Ordinal);

            // «Todas las plantas» and «Ninguna».
            Mark(page, "Ninguna");
            Assert.Empty(page.ChosenViews);
            Assert.False(page.CanInsert); // V08
            Assert.Equal(MezzanineDoorRules.NoViewsText, page.InsertReason);
            Assert.Equal(string.Empty, page.ViewsSummary);
            Mark(page, "Todas las plantas");
            Assert.Equal(plans, page.ChosenViews.Count);
            Assert.All(page.ChosenViews, key => Assert.Equal(MezzanineViewKind.Plan, key.Kind));

            // V04: only the plan of floor 2.
            Mark(page, "Ninguna");
            Choice(page, Plan(2)).IsChecked = true;
            Assert.Equal(new[] { Plan(2) }, page.ChosenViews.ToArray());
            Assert.Equal("Se insertarán 1 vista: 1 planta de piso, con un solo punto y acomodadas por AutoCAD.", page.ViewsSummary);
        }

        [Fact]
        public void AMezzanineOfTheDrawingTagsTheViewsItHasAndOnlyTheMissingOnesSendsTheRestWithTheFlag()
        {
            var rig = new Rig();
            rig.OpenNorte(Plan(0), Plan(1));
            var page = rig.Page;
            Assert.True(page.KnowsDrawn);
            Assert.True(page.CanOnlyMissing);
            Assert.False(page.OnlyMissing); // off by default: the behaviour of before
            Assert.Empty(page.ChosenViews); // a mezzanine of the drawing opens with none marked, as before
            Assert.True(Choice(page, Plan(0)).IsDrawn);
            Assert.Equal("ya en el dibujo", Choice(page, Plan(0)).Status);
            Assert.False(Choice(page, Plan(2)).IsDrawn);
            Assert.Equal("Según la última lectura del dibujo hay 2 vistas de este mezzanine; aquí llevan «ya en el dibujo». Si marcas una, se coloca otra vez, salvo con «Solo las que faltan».",
                page.DrawnText);

            // Marked anyway: the summary says it is placed again.
            Mark(page, "Todas las plantas");
            Assert.Contains(" ya están en el dibujo y se colocarán otra vez. Las vistas que ya hay se vuelven a dibujar en su lugar.", page.ViewsSummary, StringComparison.Ordinal);

            // «Solo las que faltan»: the two plans leave the marks and their boxes are off; the request carries the flag for the command.
            page.OnlyMissing = true;
            Assert.True(page.OnlyMissing);
            Assert.DoesNotContain(Plan(0), page.ChosenViews);
            Assert.DoesNotContain(Plan(1), page.ChosenViews);
            Assert.False(Choice(page, Plan(0)).CanMark);
            Choice(page, Plan(0)).IsChecked = true; // off: it goes back
            Assert.False(Choice(page, Plan(0)).IsChecked);
            Mark(page, "Todas las plantas");
            Assert.DoesNotContain(Plan(1), page.ChosenViews);
            var asked = page.ChosenViews.ToList();
            page.Insert();
            var write = Assert.Single(rig.Door.Writes);
            Assert.True(write.OnlyMissing);
            Assert.Equal(asked, write.Insert.ToList());

            // The write answered: the page now knows the views the drawing has after it, and the panel starts again with none.
            rig.Door.Written(new MezzanineWritten(write.RequestId, true, false, "Hecho.", "MEZ-1", "Norte") { Drawn = new[] { Plan(0), Plan(1) }.Concat(asked).ToList() });
            Assert.True(Choice(page, Plan(2)).IsDrawn);
            Assert.Empty(page.ChosenViews);
            Mark(page, "Todas las plantas");
            Assert.Empty(page.ChosenViews);
            Assert.True(page.OnlyMissing); // it stays on while the drawing is known
            Assert.Equal(string.Empty, page.ViewsSummary); // the cuts and the lines are still missing: nothing to say yet

            // «Dejar de editarlo»: a new one knows nothing of the drawing; «Solo las que faltan» turns off.
            page.StopEditing();
            Assert.False(page.KnowsDrawn);
            Assert.False(page.OnlyMissing);
        }

        // Review: the list shows only the cut of the cell seen; «no falta ninguna» is said only when the cut of every cell is drawn too.
        [Fact]
        public void NothingIsMissingOnlyWhenTheCutOfEveryCellIsDrawn()
        {
            var catalog = LoadedCatalog.Value;
            var rack = MezzanineExample.Create(catalog) with { Name = "Norte" };
            var cuts = Enumerable.Range(1, rack.CellCount).Select(cell => new MezzanineViewKey(MezzanineViewKind.Section, cell)).Where(key => MezzanineViews.Has(rack, key)).ToList();
            Assert.True(cuts.Count > 1, "the example needs two cuts");

            var listed = new Rig();
            listed.OpenNorte();
            var shown = listed.Page.ViewGroups.SelectMany(group => group.Views).Select(view => view.Key).ToList();
            Assert.Contains(cuts[0], shown);
            Assert.DoesNotContain(cuts[^1], shown);

            // Every view of the list is drawn, but not the cut of the last cell.
            var rig = new Rig();
            rig.OpenNorte(shown.ToArray());
            rig.Page.OnlyMissing = true;
            Assert.Empty(rig.Page.ChosenViews);
            Assert.Equal(string.Empty, rig.Page.ViewsSummary);

            var all = new Rig();
            all.OpenNorte(shown.Concat(cuts).Distinct().ToArray());
            all.Page.OnlyMissing = true;
            Assert.Equal("Todas las vistas del mezzanine ya están en el dibujo: no falta ninguna.", all.Page.ViewsSummary);
        }
    }
}
