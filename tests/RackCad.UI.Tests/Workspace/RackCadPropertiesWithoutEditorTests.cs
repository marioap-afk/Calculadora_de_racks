#nullable enable
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using RackCad.Application.CustomProperties;
using RackCad.Application.Persistence;
using RackCad.Application.StructuralSections;
using RackCad.Application.Systems.SteelBeams;
using RackCad.Application.VentanaRackCad;
using RackCad.Application.Workspace;
using RackCad.Domain.Systems.SteelBeams;
using RackCad.UI.VentanaRackCad;
using RackCad.UI.Workspace;
using Xunit;

namespace RackCad.UI.Tests
{
    /// <summary>
    /// I-95: the properties of a mezzanine, a beam, a column, a frame and a rack whose editor does not open are read and written in the window.
    /// Choosing the rack asks nothing; «Propiedades…» and RACKPROPIEDADES read; only «Actualizar propiedades» writes, and a refusal keeps the draft.
    /// </summary>
    public class RackCadPropertiesWithoutEditorTests
    {
        private const string P1 = "6f1c2a3b-0000-4000-8000-000000000001";

        private static readonly SessionId Session = new(7);

        private static readonly (string Rack, string Name, string Kind)[] Racks =
        {
            ("DIN-1", "Dinámico sur", RackEmbedDocument.KindDynamic), ("MEZ-1", "Mezzanine 1", RackEmbedDocument.KindMezzanine), ("VIG-1", "V-1", RackEmbedDocument.KindSteelBeam),
            ("COL-1", "C-1", RackEmbedDocument.KindSteelColumn), ("MAR-1", "M-1", RackEmbedDocument.KindSteelFrame), ("RAR-1", "Raro", "de-otra-version"),
        };

        private class PlainDoor : IRackCadShortcutPort
        {
            public List<RackDoorRequest> Designs { get; } = new();

            public List<long> Abandoned { get; } = new();

            public RackCadClassicResult Answer { get; set; } = RackCadClassicResult.Started();

            public event Action<RackDesignRead>? DesignRead;

            public event Action<RackDesignWritten>? DesignWritten { add { } remove { } }

            public event Action<long>? RequestStarted;

            public event Action<RackCadShortcutAsk>? ShortcutAsked;

            public event Action<RackCadShortcutAsk>? ShortcutDone;

            public RackCadClassicResult RequestDesign(RackDoorRequest request)
            {
                Designs.Add(request);
                return Answer;
            }

            public RackCadClassicResult RequestDynamicUpdate(RackDoorWrite write) => throw new InvalidOperationException("the design is never written here");

            public void Abandon(long requestId) => Abandoned.Add(requestId);

            public void Start(long requestId) => RequestStarted?.Invoke(requestId);

            public void RefuseDesign(string reason) => DesignRead?.Invoke(new RackDesignRead(Designs.Last().RequestId, Designs.Last().RackId, false, null!, null!, null!, reason));

            public RackCadShortcutAsk Ask(string rack)
            {
                var ask = new RackCadShortcutAsk(RackCadShortcutTarget.RackProperties, rack, null!);
                ShortcutAsked?.Invoke(ask);
                return ask;
            }

            public void Done(RackCadShortcutAsk ask) => ShortcutDone?.Invoke(ask);
        }

        private sealed class Door : PlainDoor, IRackCadPropertiesDoorPort, IRackCadSteelBeamDoorPort
        {
            public List<RackDoorRequest> Reads { get; } = new();

            public List<RackPropertiesDoorWrite> Writes { get; } = new();

            public List<RackDoorRequest> Beams { get; } = new();

            public event Action<RackPropertiesDoorRead>? PropertiesRead;

            public event Action<RackPropertiesDoorWritten>? PropertiesWritten;

            public event Action<SteelBeamRead>? SteelBeamRead;

            public event Action<SteelBeamWritten>? SteelBeamWritten { add { } remove { } }

            public RackCadClassicResult RequestProperties(RackDoorRequest request)
            {
                Reads.Add(request);
                return Answer;
            }

            public RackCadClassicResult RequestPropertiesUpdate(RackPropertiesDoorWrite write)
            {
                Writes.Add(write);
                return Answer;
            }

            public RackCadClassicResult RequestSteelBeam(RackDoorRequest request)
            {
                if (request.RackId != null) Beams.Add(request);
                else SteelBeamRead?.Invoke(new SteelBeamRead(request.RequestId, null!, false, null!, null!, null!, Array.Empty<SteelBeamTemplateEntry>()));
                return RackCadClassicResult.Started();
            }

            public RackCadClassicResult RequestSteelBeamWrite(SteelBeamWriteRequest request) => throw new InvalidOperationException("the beam is never written here");

            public void AnswerBeam(SteelBeam beam) =>
                SteelBeamRead?.Invoke(new SteelBeamRead(Beams.Last().RequestId, Beams.Last().RackId, true, beam.Name, beam, null!, Array.Empty<SteelBeamTemplateEntry>()));

            public void AnswerRead(RackPropertiesRead? read, string? reason = null) =>
                PropertiesRead?.Invoke(new RackPropertiesDoorRead(Reads.Last().RequestId, Reads.Last().RackId, read!, reason!));

            public void AnswerWrite(bool written, string message, RackPropertiesRead? after = null) =>
                PropertiesWritten?.Invoke(new RackPropertiesDoorWritten(Writes.Last().RequestId, Writes.Last().RackId, written, message, after!));
        }

        private sealed class Rig
        {
            public Rig(PlainDoor? door = null)
            {
                Door = door as Door ?? new Door();
                Host = new WorkspacePortDouble { Snapshot = WorkspacePanelFixtures.Ready(session: 7) };
                Summary = new WorkspaceBrowserSummaryPortDouble
                {
                    ListResponder = (_, _) => BrowserRackList.Ready(Racks.Select(rack => new BrowserRackListEntry(rack.Rack, rack.Name, rack.Kind, new[] { "frontal" })).ToArray()),
                };
                Panel = new WorkspacePanelViewModel(Host, _ => { }, new WorkspaceNavigationPortDouble(), Summary, new WorkspacePilotEditPortDouble());
                Window = new RackCadWindowViewModel(Panel, null, null, door ?? Door, UiSupport.LoadCatalogSafe) { StructuralSectionCatalogLoader = () => Sections };
                Window.Refresh();
            }

            public Door Door { get; }

            public WorkspacePortDouble Host { get; }

            public WorkspaceBrowserSummaryPortDouble Summary { get; }

            public WorkspacePanelViewModel Panel { get; }

            public RackCadWindowViewModel Window { get; }

            /// <summary>The rack, with its properties read by «Propiedades…».</summary>
            public RackPropertiesPanelViewModel Open(string rack, RackPropertiesRead? read = null)
            {
                Window.OpenRack(rack);
                Window.ReadRackProperties();
                Door.AnswerRead(read ?? Writable("A"));
                return Window.ShownRackProperties!;
            }
        }

        private static readonly StructuralSectionCatalog Sections = StructuralSectionCatalogSource.Load();

        private static RackPropertiesRead Writable(string value, string fingerprint = "fp-1") =>
            new(true, false, null, new[] { new CustomPropertyDraftEntry(P1, "Zona", value) }, Array.Empty<RackPropertiesViewSummary>(), 2, fingerprint);

        private static void Change(RackPropertiesPanelViewModel panel, string value)
        {
            panel.Tab.Properties[0].Value = value;
            panel.Tab.CommitProperties();
        }

        public static TheoryData<string> WithoutTab => new() { "MEZ-1", "VIG-1", "COL-1", "MAR-1", "RAR-1" };

        [Theory]
        [MemberData(nameof(WithoutTab))]
        public void ChoosingTheRackAsksNothingAndOnlyActualizarPropiedadesWrites(string rack)
        {
            var rig = new Rig();
            rig.Window.OpenRack(rack);
            Assert.True(rig.Window.CanAskRackProperties);
            Assert.Empty(rig.Door.Reads);

            var panel = rig.Open(rack);
            Assert.Equal((rack, Session), (rig.Door.Reads.Single().RackId, rig.Door.Reads.Single().Session));
            Assert.Equal((false, false, false, true), (rig.Window.CanAskRackProperties, panel.IsDirty, panel.CanUpdate, panel.CanReread));
            Assert.Equal(RackPropertiesDoorRules.NoteText, panel.Tab.PropertiesNote);
            Assert.Null(rig.Window.UnwrittenWorkOf(Session));

            Change(panel, "B");
            Assert.Equal((true, true, false), (panel.CanUpdate, panel.CanDiscard, panel.CanReread));
            Assert.Contains(panel.Name, rig.Window.UnwrittenWorkOf(Session)); // the drawing does not close (D-08)
            Assert.Empty(rig.Door.Writes);

            rig.Window.WriteRackProperties();
            var write = Assert.Single(rig.Door.Writes);
            Assert.Equal((rack, Session, "fp-1", "B"), (write.RackId, write.Session, write.Properties.Fingerprint, write.Properties.Entries.Single().Value));
            Assert.Equal((false, false), (panel.CanUpdate, panel.Tab.CanEditProperties));
            rig.Door.AnswerWrite(true, RackPropertiesDoorRules.WrittenText, Writable("B", "fp-2"));
            Assert.Equal((false, RackPropertiesDoorRules.WrittenText, false), (panel.IsDirty, panel.StatusText, panel.StatusFailed));
            Assert.Equal("B", panel.Tab.Properties.Single().Value);
            Assert.Null(rig.Window.UnwrittenWorkOf(Session));
            Assert.Empty(rig.Door.Designs);
        }

        // Create, rename and delete, as in the classic window.
        [Fact]
        public void ItCreatesRenamesAndDeletesAndAWrongNameWritesNothing()
        {
            var rig = new Rig();
            var panel = rig.Open("COL-1");
            panel.Tab.AddProperty();
            Assert.False(panel.CanUpdate); // a new one with no name
            Assert.True(panel.StatusFailed);
            rig.Window.WriteRackProperties();
            Assert.Empty(rig.Door.Writes);

            panel.Tab.Properties[1].Name = "Cliente";
            panel.Tab.Properties[0].Name = "Área";
            panel.Tab.CommitProperties();
            rig.Window.WriteRackProperties();
            Assert.Equal(new (string?, string)[] { (P1, "Área"), (null, "Cliente") }, rig.Door.Writes.Single().Properties.Entries.Select(e => ((string?)e.Id, e.Name)).ToArray());
            rig.Door.AnswerWrite(true, "x", Writable("A", "fp-2"));

            panel.Tab.RemoveProperty(panel.Tab.Properties[0]);
            rig.Window.WriteRackProperties();
            Assert.Empty(rig.Door.Writes.Last().Properties.Entries);
        }

        [Fact]
        public void ARefusalKeepsTheDraftAndDescartarBringsTheReadBack()
        {
            var rig = new Rig();
            var panel = rig.Open("VIG-1");
            Change(panel, "B");
            rig.Window.WriteRackProperties();
            rig.Door.AnswerWrite(false, RackPropertiesDoorRules.ChangedText);
            Assert.Equal((true, true, RackPropertiesDoorRules.ChangedText, "B"), (panel.IsDirty, panel.StatusFailed, panel.StatusText, panel.Tab.Properties.Single().Value));

            // AutoCAD was busy: nothing was handed over, and the draft stays too.
            rig.Door.Answer = RackCadClassicResult.Without(RackCadClassicStatus.Busy, "x");
            rig.Window.WriteRackProperties();
            Assert.Equal((true, true, false), (panel.IsDirty, panel.StatusFailed, rig.Window.IsWaitingForAutoCad));

            // «Volver a leer» never replaces changes.
            rig.Door.Answer = RackCadClassicResult.Started();
            rig.Window.ReadRackProperties();
            Assert.Single(rig.Door.Reads);
            Assert.Equal(RackCadWindowViewModel.PropertiesKeptText, rig.Window.ActionMessage);

            rig.Window.DiscardRackProperties();
            Assert.Equal((false, "A"), (panel.IsDirty, panel.Tab.Properties.Single().Value));
            rig.Window.ReadRackProperties();
            rig.Door.AnswerRead(Writable("C", "fp-3"));
            Assert.Equal("C", rig.Window.ShownRackProperties!.Tab.Properties.Single().Value);
        }

        // I-95: AutoCAD wrote them and could not read them again: it is said, there is no draft to write twice, and they can be read.
        [Fact]
        public void WrittenButNotReadAgainLeavesNoDraftAndOffersToRead()
        {
            var rig = new Rig();
            var panel = rig.Open("VIG-1");
            Change(panel, "B");
            rig.Window.WriteRackProperties();
            var answer = RackPropertiesDoorRules.AnswerForWrite(1, "VIG-1",
                RackPropertiesRules.AnswerForRackWrite(new RackDesignWritten(1, "VIG-1", true, string.Empty), null, null, "x"));
            rig.Door.AnswerWrite(answer.Written, answer.Message, answer.Properties);
            Assert.Equal((false, false, false, true), (panel.IsDirty, panel.CanUpdate, panel.StatusFailed, panel.CanReread));
            Assert.Equal(RackPropertiesDoorRules.WrittenUnreadText + "x", panel.StatusText);
            Assert.Equal((false, RackPropertiesRules.NotReadAfterWriteText), (panel.Tab.CanEditProperties, panel.Tab.ReadOnlyText));

            rig.Window.WriteRackProperties();
            Assert.Single(rig.Door.Writes);

            rig.Window.ReadRackProperties();
            rig.Door.AnswerRead(Writable("B", "fp-2"));
            Assert.Equal((true, "B", string.Empty), (panel.Tab.CanEditProperties, panel.Tab.Properties.Single().Value, panel.StatusText));
        }

        [Fact]
        public void ViewsWithDifferentPropertiesAreUnifiedFromTheChosenOneAndWrittenAtTheEnd()
        {
            var divergent = new RackPropertiesRead(false, true, null, Array.Empty<CustomPropertyDraftEntry>(), new[]
            {
                new RackPropertiesViewSummary("H1", "Vista frontal", "Zona — B", true, new[] { new CustomPropertyDraftEntry(P1, "Zona", "B") }),
                new RackPropertiesViewSummary("H2", "Vista en planta", "vacío / sin propiedades", false, Array.Empty<CustomPropertyDraftEntry>()),
            }, 2, "fp-2");
            var rig = new Rig();
            var panel = rig.Open("MAR-1", divergent);
            Assert.Equal((true, false), (panel.Tab.IsDivergent, panel.CanUpdate));
            panel.Tab.ChooseSource(panel.Tab.Views[0]);
            panel.Tab.Confirmed = true;
            panel.Tab.Unify();
            Assert.Empty(rig.Door.Writes);
            rig.Window.WriteRackProperties();
            Assert.Equal(("H1", "fp-2"), (rig.Door.Writes.Single().Properties.UnifiedFrom, rig.Door.Writes.Single().Properties.Fingerprint));
        }

        [Fact]
        public void WhatCannotBeWrittenIsShownWithItsReason()
        {
            var rig = new Rig();
            var panel = rig.Open("RAR-1", new RackPropertiesRead(false, false, "solo lectura: x", Array.Empty<CustomPropertyDraftEntry>(), Array.Empty<RackPropertiesViewSummary>(), 1, null));
            Assert.Equal((false, "solo lectura: x"), (panel.Tab.IsEditable, panel.Tab.ReadOnlyText));
            panel.Tab.AddProperty();
            rig.Window.WriteRackProperties();
            Assert.Empty(rig.Door.Writes);

            rig.Window.OpenRack("COL-1");
            rig.Window.ReadRackProperties();
            rig.Door.AnswerRead(null, RackPropertiesDoorRules.NotInDrawingText);
            Assert.Null(rig.Window.ShownRackProperties);
            Assert.Contains(RackPropertiesDoorRules.NotInDrawingText, rig.Window.ActionMessage);
            Assert.True(rig.Window.ActionFailed);
        }

        [Fact]
        public void ClosingAsksWithChangesAndAnotherRackKeepsThem()
        {
            var rig = new Rig();
            var panel = rig.Open("MEZ-1");
            Change(panel, "B");
            rig.Window.OpenRack("COL-1");
            Assert.Null(rig.Window.ShownRackProperties);
            rig.Window.OpenRack("MEZ-1");
            Assert.Same(panel, rig.Window.ShownRackProperties);

            rig.Window.CloseRackProperties();
            Assert.True(panel.IsConfirmingClose);
            rig.Window.CancelCloseRackProperties();
            Assert.Same(panel, rig.Window.ShownRackProperties);
            rig.Window.CloseRackProperties();
            rig.Window.CloseRackProperties();
            Assert.Null(rig.Window.ShownRackProperties);
            Assert.True(rig.Window.CanAskRackProperties);
            Assert.Null(rig.Window.UnwrittenWorkOf(Session));
        }

        [Fact]
        public void StopWaitingLeavesTheDraftAndALateAnswerDoesNothing()
        {
            var rig = new Rig();
            var panel = rig.Open("VIG-1");
            Change(panel, "B");
            rig.Window.WriteRackProperties();
            rig.Window.StopWaiting();
            Assert.Equal(rig.Door.Writes.Single().RequestId, rig.Door.Abandoned.Single());
            Assert.Equal((false, true, true), (panel.IsWriting, panel.IsDirty, panel.CanUpdate));
            rig.Door.AnswerWrite(true, "tarde", Writable("Z"));
            Assert.Equal("B", panel.Tab.Properties.Single().Value);

            // Once the command took the request its answer will come.
            rig.Window.WriteRackProperties();
            rig.Door.Start(rig.Door.Writes.Last().RequestId);
            rig.Window.StopWaiting();
            Assert.True(rig.Window.IsWaitingForAutoCad);
        }

        [Fact]
        public void TheDraftOfADrawingThatWasClosedIsForgottenAndSaid()
        {
            var rig = new Rig();
            Change(rig.Open("COL-1"), "B");
            rig.Summary.Dead.Add(Session);
            rig.Host.Snapshot = WorkspacePanelFixtures.Ready(session: 8);
            rig.Window.Refresh();
            Assert.Null(rig.Window.UnwrittenWorkOf(Session));
            Assert.Contains("propiedades de «C-1»", rig.Window.ActionMessage);
        }

        // The page of the beam has them too, of the beam it has open; its own draft is not touched.
        [Fact]
        public void ThePageOfTheRackOpenedShowsThemToo()
        {
            var rig = new Rig();
            rig.Window.OpenSteelBeamPage();
            Assert.False(rig.Window.CanAskRackProperties); // a new beam is not in the drawing
            rig.Window.OpenRack("VIG-1");
            rig.Window.EditSteelBeamHere();
            rig.Door.AnswerBeam(SteelBeamEditing.Start(Sections) with { Name = "V-1" });
            Assert.True(rig.Window.IsSteelBeamPage);
            Assert.True(rig.Window.CanAskRackProperties);
            Assert.Empty(rig.Door.Reads);

            rig.Window.ReadRackProperties();
            rig.Door.AnswerRead(Writable("A"));
            var panel = rig.Window.ShownRackProperties!;
            Assert.Equal("VIG-1", panel.RackId);
            Change(panel, "B");
            Assert.False(rig.Window.SteelBeam.IsDirty);
        }

        // The real view: its buttons call those gestures, it writes no binding error, and a narrow window keeps them whole.
        [Theory]
        [InlineData(700)]
        [InlineData(320)]
        public void TheButtonsOfTheWindowReadWriteDiscardAndClose(double width)
        {
            StaTestRunner.Run(() =>
            {
                var errors = new Listener();
                var source = PresentationTraceSources.DataBindingSource;
                PresentationTraceSources.Refresh();
                var level = source.Switch.Level;
                source.Listeners.Add(errors);
                source.Switch.Level = SourceLevels.Error;
                try
                {
                    var rig = new Rig();
                    var view = new RackCadWindowView(rig.Window);
                    rig.Window.SideCollapsed = true;
                    rig.Window.OpenRack("MEZ-1");
                    Lay();
                    Assert.Equal((Visibility.Visible, Visibility.Collapsed), (view.AskRackPropertiesButton.Visibility, view.RackPropertiesPanel.Visibility));
                    Click(view.AskRackPropertiesButton);
                    rig.Door.AnswerRead(Writable("A"));
                    Lay();
                    Assert.Equal((Visibility.Collapsed, Visibility.Visible), (view.AskRackPropertiesButton.Visibility, view.RackPropertiesPanel.Visibility));
                    Assert.False(view.WriteRackPropertiesButton.IsEnabled);

                    Change(rig.Window.ShownRackProperties!, "B");
                    Lay();
                    foreach (var button in new[] { view.WriteRackPropertiesButton, view.DiscardRackPropertiesButton, view.RereadRackPropertiesButton, view.CloseRackPropertiesButton })
                        Assert.True(button.ActualWidth > 0 && button.ActualWidth + button.Margin.Left + button.Margin.Right >= button.DesiredSize.Width - 0.5, button.Name);
                    Click(view.WriteRackPropertiesButton);
                    Assert.Single(rig.Door.Writes);
                    rig.Door.AnswerWrite(false, "no");
                    Lay();
                    Assert.Equal("no", view.RackPropertiesStatus.Text);

                    Click(view.CloseRackPropertiesButton);
                    Lay();
                    Assert.Equal(Visibility.Visible, view.CancelCloseRackPropertiesButton.Visibility);
                    Click(view.CancelCloseRackPropertiesButton);
                    Click(view.DiscardRackPropertiesButton);
                    Lay();
                    Assert.True(view.RereadRackPropertiesButton.IsEnabled);
                    Click(view.CloseRackPropertiesButton);
                    Lay();
                    Assert.Equal(Visibility.Collapsed, view.RackPropertiesPanel.Visibility);

                    void Lay()
                    {
                        view.Measure(new Size(width, 900));
                        view.Arrange(new Rect(0, 0, width, 900));
                        view.UpdateLayout();
                    }
                }
                finally
                {
                    source.Listeners.Remove(errors);
                    source.Switch.Level = level;
                }

                Assert.Empty(errors.Messages);
            });
        }

        private static void Click(Button button) => button.RaiseEvent(new RoutedEventArgs(ButtonBase.ClickEvent));

        private sealed class Listener : TraceListener
        {
            public List<string> Messages { get; } = new();

            public override void Write(string? message)
            {
            }

            public override void WriteLine(string? message) => Messages.Add(message ?? string.Empty);
        }

        // ------------------------------------------------------------------ RACKPROPIEDADES

        [Theory]
        [MemberData(nameof(WithoutTab))]
        public void RackPropiedadesReadsThemInsideTheCommand(string rack)
        {
            var rig = new Rig();
            var ask = rig.Door.Ask(rack);
            Assert.Equal(rack, rig.Door.Reads.Single().RackId);
            rig.Door.AnswerRead(Writable("A"));
            rig.Door.Done(ask);
            Assert.Null(ask.Said);
            Assert.NotNull(rig.Window.ShownRackProperties);
            Assert.True(rig.Window.IsRackPage);
            Assert.Empty(rig.Door.Writes);
        }

        // The design does not open (a variable that is missing, for instance): its properties do.
        [Fact]
        public void ARackWhoseEditorDoesNotOpenShowsItsPropertiesAndWhy()
        {
            var rig = new Rig();
            var ask = rig.Door.Ask("DIN-1");
            Assert.Empty(rig.Door.Reads);
            rig.Door.RefuseDesign("Falta una variable.");
            rig.Door.Done(ask); // the window asks for the second read, which the command runs, and is told again
            Assert.Equal("DIN-1", rig.Door.Reads.Single().RackId);
            rig.Door.AnswerRead(Writable("A"));
            rig.Door.Done(ask);
            Assert.Equal("no se abrió el editor del rack. No se pudo abrir el rack: Falta una variable. " + RackCadShortcutRules.PropertiesWithoutEditorText, ask.Said);
            Assert.Equal("No se pudo abrir el rack: Falta una variable. " + RackCadShortcutRules.PropertiesWithoutEditorText, rig.Window.ActionMessage);
            Assert.NotNull(rig.Window.ShownRackProperties);
        }

        // By a click there is no read of the properties: the button is there.
        [Fact]
        public void ARackWhoseEditorDoesNotOpenByAClickOffersThem()
        {
            var rig = new Rig();
            rig.Window.OpenRack("DIN-1");
            rig.Window.EditDynamicHere();
            rig.Door.RefuseDesign("Falta una variable.");
            Assert.Null(rig.Window.ActiveDynamicEditor);
            Assert.True(rig.Window.CanAskRackProperties);
            Assert.Empty(rig.Door.Reads);
        }

        [Fact]
        public void WhenTheyCannotBeReadEitherTheClassicWindowIsSaid()
        {
            var rig = new Rig();
            var ask = rig.Door.Ask("MAR-1");
            rig.Door.AnswerRead(null, "x.");
            rig.Door.Done(ask);
            Assert.Equal("No se pudieron leer las propiedades del rack: x. " + RackCadShortcutRules.ClassicPropertiesText, ask.Said);
        }

        // A door without this part: the texts of before.
        [Fact]
        public void WithoutItsDoorNothingIsOffered()
        {
            var door = new PlainDoor();
            var rig = new Rig(door);
            rig.Window.OpenRack("MEZ-1");
            Assert.False(rig.Window.CanAskRackProperties);
            var ask = door.Ask("MEZ-1");
            Assert.Equal(RackCadShortcutRules.NoEditorText, ask.Said);
        }
    }
}
