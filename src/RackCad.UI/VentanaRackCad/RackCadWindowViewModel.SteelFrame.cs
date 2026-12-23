using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Linq;
using RackCad.Application.Persistence;
using RackCad.Application.Systems.SteelFrames;
using RackCad.Application.VentanaRackCad;
using RackCad.Application.Workspace;
using RackCad.Domain.Systems.SteelColumns;

namespace RackCad.UI.VentanaRackCad
{
    /// <summary>
    /// I-88 (ADR-0087): «Nuevo › Marco rígido», the page of the window with a rigid frame (<see cref="SteelFramePageViewModel"/>). The card «Marco rígido» of «Nuevo», RACKMARCO and «En la ventana»
    /// of the help open it; a frame of the list offers «Editar aquí», and RACKEDITAR opens it there too. Its requests are of the door of the window, with the rules of the page
    /// «Mezzanine»: ONE in flight for the whole window, numbered, «Dejar de esperar», the answer only for its request, the answer during the call and the prune of a closed drawing.
    /// Without a door that implements <see cref="IRackCadSteelFrameDoorPort"/> the page describes and counts the frame and says it cannot write the drawing.
    /// </summary>
    public sealed partial class RackCadWindowViewModel : ISteelFramePageHost
    {
        private IRackCadSteelFrameDoorPort _steelFrameDoor;
        private SessionId? _steelFrameAsked; // the drawing whose templates were asked for while the page was shown
        private bool _steelFrameReadComes; // the page is shown for a frame that is read next, with the templates
        private bool _steelFrameOpens; // the frame that is read was asked for by the user, who goes to the page with it
        private bool _steelFrameSavesPieces; // the write that waits is of templates of columns and beams

        /// <summary>The page «Marco rígido».</summary>
        public SteelFramePageViewModel SteelFrame { get; private set; }

        /// <summary>«Nuevo › Marco rígido» is shown.</summary>
        public bool IsSteelFramePage => _page == RackCadWindowPage.Marco;

        /// <summary>Shows the page «Marco rígido» (the card of «Nuevo», RACKMARCO); what it had stays. Contained, as every action of the window.</summary>
        public void OpenSteelFramePage()
        {
            Contained(() =>
            {
                if (IsSteelFramePage) SteelFrame.Shown();
                else ShowPage(RackCadWindowPage.Marco);
            });
        }

        // Called once by the constructor.
        private void WireSteelFrame()
        {
            _steelFrameDoor = _door as IRackCadSteelFrameDoorPort;
            SteelFrame = new SteelFramePageViewModel(this, () => StructuralSectionCatalogLoader());
            SteelFrame.PropertyChanged += OnSteelFrameChanged;
            if (_steelFrameDoor != null)
            {
                _steelFrameDoor.SteelFrameRead += OnSteelFrameRead;
                _steelFrameDoor.SteelFrameWritten += OnSteelFrameWritten;
                _door.RequestStarted += OnSteelFrameRequestStarted;
            }

            PropertyChanged += OnWindowChangedForSteelFrame;
        }

        // Another request of the window waits, or not; the drawing presented changed: what the page can ask follows.
        private void OnWindowChangedForSteelFrame(object sender, PropertyChangedEventArgs e)
        {
            if (e.PropertyName != nameof(IsWaitingForAutoCad) && e.PropertyName != nameof(HeaderText)) return;
            Contained(() => SteelFrame?.HostChanged());
        }

        // From Present, once each time the window follows AutoCAD: the page that is shown reads the templates of a drawing it never read, also when AutoCAD was busy before.
        private void PresentSteelFrame()
        {
            if (SteelFrame == null) return;
            SteelFrame.HostChanged();
            if (_steelFrameAsked != Panel.PresentedSession) _steelFrameAsked = null;
            if (IsSteelFramePage && _inFlight == null && !_shortcutAsking && Panel.PresentedSession != null && _steelFrameAsked == null) SteelFrame.ReadTemplates();
        }

        // From ShowPage: what the center shows follows the page.
        private void SteelFramePageShown(RackCadWindowPage page)
        {
            OnPropertyChanged(nameof(IsSteelFramePage));
            if (page == RackCadWindowPage.Marco) Contained(() => SteelFrame.Shown());
        }

        // ------------------------------------------------------------------ «Editar aquí» of a frame, and RACKEDITAR on one

        /// <summary>Whether the active rack of the list is a frame.</summary>
        public bool IsSteelFrameRack => string.Equals(RackList.KindOf(Panel.Browser.ActiveRackId), RackEmbedDocument.KindSteelFrame, StringComparison.OrdinalIgnoreCase);

        /// <summary>«Editar aquí» of a frame: a frame of the list and a door that reads and writes one.</summary>
        public bool ShowSteelFrameOffer => IsSteelFrameRack && _steelFrameDoor != null;

        private void RaiseSteelFrameOffer()
        {
            OnPropertyChanged(nameof(IsSteelFrameRack));
            OnPropertyChanged(nameof(ShowSteelFrameOffer));
        }

        /// <summary>«Editar aquí» of the active frame: AutoCAD reads it (RACKMARCOABRIR) and it opens in the page.</summary>
        public void EditSteelFrameHere()
        {
            Contained(() =>
            {
                var rack = Panel.Browser.ActiveRackId;
                if (ShowsOpenSteelFrameWithChanges(rack) is string open) Say(open, failed: false);
                else if (RequestSteelFrameRead(rack) is string refusal) Say(refusal, failed: true);
            });
        }

        // The very frame opened, with changes not written: the page is shown and nothing is read (a read would refuse).
        private string ShowsOpenSteelFrameWithChanges(string rack)
        {
            if (rack == null || !SteelFrame.IsDirty || SteelFrame.IsWaiting || !(Panel.PresentedSession is SessionId session) || !SteelFrame.IsOpened(session, rack)) return null;
            ShowPage(RackCadWindowPage.Marco);
            return SteelFrameDoorTexts.AlreadyOpen(SteelFrame.OpenedName);
        }

        // RACKEDITAR on a frame, inside the command: the page, and the read, which runs inside the command too and brings the templates.
        private void OpenSteelFrameByShortcut(RackCadShortcutAsk ask)
        {
            if (ask.RackId == null || !Panel.PresentedSession.HasValue)
            {
                ask.Said = "no hay un marco ni un dibujo en la ventana.";
                return;
            }

            _steelFrameReadComes = true;
            try
            {
                ShowPage(RackCadWindowPage.Marco);
            }
            finally
            {
                _steelFrameReadComes = false;
            }

            ask.Said = ShowsOpenSteelFrameWithChanges(ask.RackId) ?? RequestSteelFrameRead(ask.RackId);
        }

        // RACKEDITAR ended: what the read of THIS command did, for the command line.
        private void SaySteelFrameByShortcut(RackCadShortcutAsk ask)
        {
            if (ask.Said != null) return;
            var read = SteelFrame.LastRead;
            if (read == null || !string.Equals(read.RackId, ask.RackId, StringComparison.OrdinalIgnoreCase))
                ask.Said = SteelFrame.IsWaiting ? SteelFrame.WaitingText : RackCadShortcutRules.NotOpenedText;
            else ask.Said = read.Opens ? "se abrió el marco «" + read.Name + "»." : read.Reason;
        }

        // ------------------------------------------------------------------ the library and «Plantillas de dibujo»

        void ISteelFramePageHost.SaveSteelFrameToLibrary()
        {
            // What is saved is what the page shows then, but of this frame: with another one in the page it would go under the name of this one.
            var (loaded, rack, session) = (SteelFrame.Loaded, SteelFrame.OpenedRackId, SteelFrame.OpenedSession);
            bool IsOther() => SteelFrame.Loaded != loaded && !(session is SessionId own && SteelFrame.IsOpened(own, rack)); // read again, it is the same one
            BeginLibrarySave(new RackCadLibrarySaveSource(SteelFrame, SteelFrame.Frame.Name, "Marco rígido", () => ChangesNote(!SteelFrame.IsEditing, SteelFrame.IsDirty),
                name => (RackProject.ForSteelFrame(SteelFrame.Frame with { Name = name }), null),
                () => IsOther() ? "La página «Marco rígido» ya tiene otro marco: vuelve a ella y pulsa «Guardar en biblioteca…» otra vez." : SteelFrame.LibraryRefusal()));
        }

        // A frame of the library, as a new one of the page.
        private void OpenLibrarySteelFrame(RackProject project, string name)
        {
            var refusal = project?.SteelFrame == null ? "el diseño no trae un marco." : SteelFrame.OpenNew(project.SteelFrame with { Name = (name ?? string.Empty).Trim() });
            ShowPage(RackCadWindowPage.Marco); // where the changes are, when it was not opened
            if (refusal != null) Say("No se abrió «" + name + "»: " + refusal, failed: true);
        }

        /// <summary>A frame template of «Plantillas de dibujo»: the page «Marco rígido», with a new frame that follows it, or with the one it has when it already does.</summary>
        private void OpenSteelFrameTemplate(SessionId session, string id, DrawingTemplatesSnapshot snapshot)
        {
            Contained(() =>
            {
                var refusal = SteelFrame.StartFromTemplate(id, snapshot.Frames, session, snapshot.Columns, snapshot.Beams);
                ShowPage(RackCadWindowPage.Marco); // where the changes are, when it was not opened
                if (refusal != null) Say("No se abrió la plantilla. " + refusal, failed: true);
            });
        }

        // What the read of «Plantillas de dibujo» found is what the page «Marco rígido» offers too.
        private void SteelFrameTemplatesRead(SessionId session, DrawingTemplatesSnapshot snapshot)
        {
            if (Panel.PresentedSession == session) SteelFrame?.TemplatesRead(snapshot.Frames, session, snapshot.Columns, snapshot.Beams);
        }

        // ------------------------------------------------------------------ the door

        bool ISteelFramePageHost.HasSteelFrameDoor => _steelFrameDoor != null;

        bool ISteelFramePageHost.HasDrawing => Panel.PresentedSession.HasValue;

        bool ISteelFramePageHost.OtherRequestWaiting => _inFlight != null && !_inFlight.IsSteelFrame;

        bool ISteelFramePageHost.IsPresented(SessionId session) => Panel.PresentedSession == session;

        void ISteelFramePageHost.GoHome() => ShowPage(RackCadWindowPage.Nuevo);

        void ISteelFramePageHost.ShowError(Exception exception) => ShowError(exception);

        private string RequestSteelFrameRead(string rack, bool opens = true)
        {
            if (rack == null) return SteelFramePageViewModel.NoDrawingText;
            if (_inFlight == null && SteelFrame.OpenRefusal() is string unwritten)
            {
                ShowPage(RackCadWindowPage.Marco); // where the changes are
                return unwritten;
            }

            _steelFrameOpens = opens; // before the call: the answer may come during it
            return AskSteelFrame(SteelFrameOperation.Read, rack, null, null, (id, session) => _steelFrameDoor.RequestSteelFrame(new RackDoorRequest(id, session, rack)));
        }

        string ISteelFramePageHost.RequestSteelFrameTemplates()
        {
            if (_steelFrameReadComes) return null;
            _steelFrameAsked = Panel.PresentedSession;
            var refusal = AskSteelFrame(SteelFrameOperation.Templates, null, null, null, (id, session) => _steelFrameDoor.RequestSteelFrame(new RackDoorRequest(id, session, null)));
            if (refusal != null) _steelFrameAsked = null; // AutoCAD was busy: it is asked again the next time the window follows it
            return refusal;
        }

        string ISteelFramePageHost.RequestSteelFrame(string rackId) => _steelFrameReadComes ? null : RequestSteelFrameRead(rackId, opens: false);

        string ISteelFramePageHost.RequestSteelFrameWrite(SteelFrameWriteRequest request, SteelFrameOperation operation)
        {
            if (request.RackId != null && Panel.PresentedSession != SteelFrame.OpenedSession) return SteelFrameDoorTexts.OtherDrawingOf(SteelFrame.OpenedName);
            if (_inFlight == null) _steelFrameSavesPieces = request.SavesPieces;
            return AskSteelFrame(operation, request.RackId, request.Frame?.Name, request, (id, session) => _steelFrameDoor.RequestSteelFrameWrite(request with { RequestId = id, Session = session }));
        }

        // One request of the page: a refusal, or null when it waits (or already answered, during the call).
        private string AskSteelFrame(SteelFrameOperation operation, string rackId, string name, SteelFrameWriteRequest write, Func<long, SessionId, RackCadClassicResult> ask)
        {
            if (_steelFrameDoor == null) return SteelFramePageViewModel.NoDoorText;
            if (!(Panel.PresentedSession is SessionId session)) return SteelFramePageViewModel.NoDrawingText;
            if (_inFlight != null) return DoorBusyText;

            // The request waits BEFORE it is handed over: AutoCAD may run the command, and answer, during the call (M-22).
            var id = ++_lastRequestId;
            _inFlight = new DoorRequest(id, write != null, session, rackId, null, name, IsSteelFrame: true);
            SteelFrame.RequestWaiting(id, operation, write);
            RaiseWaiting();

            RackCadClassicResult result;
            try
            {
                result = ask(id, session) ?? RackCadClassicResult.Without(RackCadClassicStatus.Failed, "sin respuesta.");
            }
            catch (Exception ex)
            {
                result = RackCadClassicResult.Without(RackCadClassicStatus.Failed, ex.Message);
            }

            if (result.IsStarted) return null;
            if (_inFlight != null && _inFlight.Id == id) _inFlight = null;
            SteelFrame.RequestStopped(null);
            RaiseWaiting();
            return RefusalText(result);
        }

        // The request of the page that has that number; null when none waits with it.
        private DoorRequest TakeSteelFrameRequest(long requestId, bool isWrite)
        {
            var request = _inFlight;
            if (request == null || !request.IsSteelFrame || request.IsWrite != isWrite || request.Id != requestId) return null;
            _inFlight = null;
            return request;
        }

        // The answer of the read: the page opens the frame and is shown, or takes the templates.
        private void OnSteelFrameRead(SteelFrameRead read)
        {
            Contained(() =>
            {
                if (read == null || !(TakeSteelFrameRequest(read.RequestId, isWrite: false) is DoorRequest request)) return;
                SteelFrame.ReadAnswered(read, request.Session);
                RaiseWaiting();
                if (read.Opens && _steelFrameOpens) ShowPage(RackCadWindowPage.Marco);
                else if (!IsSteelFramePage && request.RackId != null && !read.Opens) Say(SteelFrame.StatusText, failed: SteelFrame.StatusFailed);
            });
        }

        private void OnSteelFrameWritten(SteelFrameWritten answer)
        {
            Contained(() =>
            {
                if (answer == null || !(TakeSteelFrameRequest(answer.RequestId, isWrite: true) is DoorRequest request)) return;
                SteelFrame.WriteAnswered(answer, request.Session);
                RaiseWaiting();
                if (answer.Written && _steelFrameSavesPieces)
                {
                    // The loose columns and beams that follow those templates were redrawn: their pages read again what they have of the drawing.
                    SteelColumn?.DrawingChanged(request.Session);
                    SteelBeam?.DrawingChanged(request.Session);
                }

                // The page says it; from another page the message of the window says it too.
                if (!IsSteelFramePage) Say(answer.Message ?? string.Empty, failed: answer.Failed);
                // What «Plantillas de dibujo» shows is not that now: it is read again when it is shown.
                if (answer.Written && _templatesPages.TryGetValue(request.Session, out var templates)) templates.DrawingChanged();
                RackList.RefreshStates();
            });
        }

        // The command of a write took the request: the page says what AutoCAD asks.
        private void OnSteelFrameRequestStarted(long requestId)
        {
            Contained(() =>
            {
                if (_inFlight == null || !_inFlight.IsSteelFrame || !_inFlight.IsWrite || _inFlight.Id != requestId) return;
                if (!_inFlight.Started) _inFlight = _inFlight with { Started = true };
                SteelFrame.RequestTaken(requestId);
                RaiseWaiting();
            });
        }

        // «Dejar de esperar» of the request of the page (from StopWaiting), or its drawing was closed (from PruneDeadSessions).
        private void SteelFrameStopped(bool drawingClosed)
        {
            var text = SteelFrame.StoppedText(drawingClosed);
            SteelFrame.RequestStopped(text);
            if (!IsSteelFramePage) Say(text, failed: false);
        }

        // A drawing was closed: the page lets go of the frame and of the templates it had of it.
        private void PruneSteelFrameOpened(Func<SessionId, bool> alive) => SteelFrame?.DrawingsClosed(alive);

        // ------------------------------------------------------------------ the frame opened, with changes to write: what the window says of any other rack

        private (string Rack, SessionId? Session, bool Dirty, bool Writing) _steelFrameState;

        // The list, the BOM and the warning before closing the drawing follow it.
        private void OnSteelFrameChanged(object sender, PropertyChangedEventArgs e)
        {
            if (e.PropertyName != nameof(SteelFramePageViewModel.IsDirty)) return;
            var state = (SteelFrame.OpenedRackId, SteelFrame.OpenedSession, SteelFrame.IsDirty, SteelFrame.IsWriting);
            if (state == _steelFrameState) return;
            _steelFrameState = state;
            Contained(() => RackList.RefreshStates());
        }

        private bool SteelFrameDraftState(SessionId session, string rackId, out bool writing, out bool dirty)
        {
            var isOpened = SteelFrame.IsOpened(session, rackId);
            writing = isOpened && SteelFrame.IsWriting;
            dirty = isOpened && SteelFrame.IsDirty;
            return isOpened;
        }

        private bool HasUnwrittenSteelFrame(SessionId session, string rackId) => SteelFrameDraftState(session, rackId, out _, out var dirty) && dirty;

        private IEnumerable<(string RackId, string Name)> UnwrittenSteelFrames(SessionId session) =>
            HasUnwrittenSteelFrame(session, SteelFrame.OpenedRackId) ? new[] { (SteelFrame.OpenedRackId, SteelFrameName) } : Array.Empty<(string, string)>();

        private IEnumerable<string> UnwrittenSteelFrameNames(SessionId session) =>
            SteelFrameDraftState(session, SteelFrame.OpenedRackId, out var writing, out var dirty) && (writing || dirty) ? new[] { SteelFrameName } : Array.Empty<string>();

        private string SteelFrameName => string.IsNullOrWhiteSpace(SteelFrame.OpenedName) ? "un marco sin nombre" : SteelFrame.OpenedName.Trim();
    }
}
