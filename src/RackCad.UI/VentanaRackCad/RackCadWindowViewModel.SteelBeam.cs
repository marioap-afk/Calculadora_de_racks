using System;
using System.Collections.Generic;
using System.ComponentModel;
using RackCad.Application.Persistence;
using RackCad.Application.Systems.SteelBeams;
using RackCad.Application.VentanaRackCad;
using RackCad.Application.Workspace;

namespace RackCad.UI.VentanaRackCad
{
    /// <summary>
    /// I-88 (ADR-0085): «Nuevo › Viga», the page of the window with a loose steel beam (<see cref="SteelBeamPageViewModel"/>). The card «Viga» of «Nuevo», RACKVIGA and «En la ventana»
    /// of the help open it; a beam of the list offers «Editar aquí», and RACKEDITAR opens it there too. Its requests are of the door of the window, with the rules of the page
    /// «Mezzanine»: ONE in flight for the whole window, numbered, «Dejar de esperar», the answer only for its request, the answer during the call and the prune of a closed drawing.
    /// Without a door that implements <see cref="IRackCadSteelBeamDoorPort"/> the page describes and counts the beam and says it cannot write the drawing.
    /// </summary>
    public sealed partial class RackCadWindowViewModel : ISteelBeamPageHost
    {
        private IRackCadSteelBeamDoorPort _steelBeamDoor;
        private SessionId? _steelBeamAsked; // the drawing whose templates were asked for while the page was shown
        private bool _steelBeamReadComes; // the page is shown for a beam that is read next, with the templates
        private bool _steelBeamOpens; // the beam that is read was asked for by the user, who goes to the page with it

        /// <summary>The page «Viga».</summary>
        public SteelBeamPageViewModel SteelBeam { get; private set; }

        /// <summary>«Nuevo › Viga» is shown.</summary>
        public bool IsSteelBeamPage => _page == RackCadWindowPage.Viga;

        /// <summary>Shows the page «Viga» (the card of «Nuevo», RACKVIGA); what it had stays. Contained, as every action of the window.</summary>
        public void OpenSteelBeamPage()
        {
            Contained(() =>
            {
                if (IsSteelBeamPage) SteelBeam.Shown();
                else ShowPage(RackCadWindowPage.Viga);
            });
        }

        // Called once by the constructor.
        private void WireSteelBeam()
        {
            _steelBeamDoor = _door as IRackCadSteelBeamDoorPort;
            SteelBeam = new SteelBeamPageViewModel(this, () => StructuralSectionCatalogLoader());
            SteelBeam.PropertyChanged += OnSteelBeamChanged;
            if (_steelBeamDoor != null)
            {
                _steelBeamDoor.SteelBeamRead += OnSteelBeamRead;
                _steelBeamDoor.SteelBeamWritten += OnSteelBeamWritten;
                _door.RequestStarted += OnSteelBeamRequestStarted;
            }

            PropertyChanged += OnWindowChangedForSteelBeam;
        }

        // Another request of the window waits, or not; the drawing presented changed: what the page can ask follows.
        private void OnWindowChangedForSteelBeam(object sender, PropertyChangedEventArgs e)
        {
            if (e.PropertyName != nameof(IsWaitingForAutoCad) && e.PropertyName != nameof(HeaderText)) return;
            Contained(() => SteelBeam?.HostChanged());
        }

        // From Present, once each time the window follows AutoCAD: the page that is shown reads the templates of a drawing it never read, also when AutoCAD was busy before.
        private void PresentSteelBeam()
        {
            if (SteelBeam == null) return;
            SteelBeam.HostChanged();
            if (_steelBeamAsked != Panel.PresentedSession) _steelBeamAsked = null;
            if (IsSteelBeamPage && _inFlight == null && !_shortcutAsking && Panel.PresentedSession != null && _steelBeamAsked == null) SteelBeam.ReadTemplates();
        }

        // From ShowPage: what the center shows follows the page.
        private void SteelBeamPageShown(RackCadWindowPage page)
        {
            OnPropertyChanged(nameof(IsSteelBeamPage));
            if (page == RackCadWindowPage.Viga) Contained(() => SteelBeam.Shown());
        }

        // ------------------------------------------------------------------ «Editar aquí» of a beam, and RACKEDITAR on one

        /// <summary>Whether the active rack of the list is a beam.</summary>
        public bool IsSteelBeamRack => string.Equals(RackList.KindOf(Panel.Browser.ActiveRackId), RackEmbedDocument.KindSteelBeam, StringComparison.OrdinalIgnoreCase);

        /// <summary>«Editar aquí» of a beam: a beam of the list and a door that reads and writes one.</summary>
        public bool ShowSteelBeamOffer => IsSteelBeamRack && _steelBeamDoor != null;

        private void RaiseSteelBeamOffer()
        {
            OnPropertyChanged(nameof(IsSteelBeamRack));
            OnPropertyChanged(nameof(ShowSteelBeamOffer));
        }

        /// <summary>«Editar aquí» of the active beam: AutoCAD reads it (RACKVIGAABRIR) and it opens in the page.</summary>
        public void EditSteelBeamHere()
        {
            Contained(() =>
            {
                var rack = Panel.Browser.ActiveRackId;
                if (ShowsOpenSteelBeamWithChanges(rack) is string open) Say(open, failed: false);
                else if (RequestSteelBeamRead(rack) is string refusal) Say(refusal, failed: true);
            });
        }

        // The very beam opened, with changes not written: the page is shown and nothing is read (a read would refuse).
        private string ShowsOpenSteelBeamWithChanges(string rack)
        {
            if (rack == null || !SteelBeam.IsDirty || SteelBeam.IsWaiting || !(Panel.PresentedSession is SessionId session) || !SteelBeam.IsOpened(session, rack)) return null;
            ShowPage(RackCadWindowPage.Viga);
            return SteelBeamDoorTexts.AlreadyOpen(SteelBeam.OpenedName);
        }

        // RACKEDITAR on a beam, inside the command: the page, and the read, which runs inside the command too and brings the templates.
        private void OpenSteelBeamByShortcut(RackCadShortcutAsk ask)
        {
            if (ask.RackId == null || !Panel.PresentedSession.HasValue)
            {
                ask.Said = "no hay una viga ni un dibujo en la ventana.";
                return;
            }

            _steelBeamReadComes = true;
            try
            {
                ShowPage(RackCadWindowPage.Viga);
            }
            finally
            {
                _steelBeamReadComes = false;
            }

            ask.Said = ShowsOpenSteelBeamWithChanges(ask.RackId) ?? RequestSteelBeamRead(ask.RackId);
        }

        // RACKEDITAR ended: what the read of THIS command did, for the command line.
        private void SaySteelBeamByShortcut(RackCadShortcutAsk ask)
        {
            if (ask.Said != null) return;
            var read = SteelBeam.LastRead;
            if (read == null || !string.Equals(read.RackId, ask.RackId, StringComparison.OrdinalIgnoreCase))
                ask.Said = SteelBeam.IsWaiting ? SteelBeam.WaitingText : RackCadShortcutRules.NotOpenedText;
            else ask.Said = read.Opens ? "se abrió la viga «" + read.Name + "»." : read.Reason;
        }

        // ------------------------------------------------------------------ the library and «Plantillas de dibujo»

        void ISteelBeamPageHost.SaveSteelBeamToLibrary()
        {
            // What is saved is what the page shows then, but of this beam: with another one in the page it would go under the name of this one.
            var (loaded, rack, session) = (SteelBeam.Loaded, SteelBeam.OpenedRackId, SteelBeam.OpenedSession);
            bool IsOther() => SteelBeam.Loaded != loaded && !(session is SessionId own && SteelBeam.IsOpened(own, rack)); // read again, it is the same one
            BeginLibrarySave(new RackCadLibrarySaveSource(SteelBeam, SteelBeam.Beam.Name, "Viga", () => ChangesNote(!SteelBeam.IsEditing, SteelBeam.IsDirty),
                name => (RackProject.ForSteelBeam(SteelBeam.Beam with { Name = name }), null),
                () => IsOther() ? "La página «Viga» ya tiene otra viga: vuelve a ella y pulsa «Guardar en biblioteca…» otra vez." : SteelBeam.LibraryRefusal()));
        }

        // A beam of the library, as a new one of the page.
        private void OpenLibrarySteelBeam(RackProject project, string name)
        {
            var refusal = project?.SteelBeam == null ? "el diseño no trae una viga." : SteelBeam.OpenNew(project.SteelBeam with { Name = (name ?? string.Empty).Trim() });
            ShowPage(RackCadWindowPage.Viga); // where the changes are, when it was not opened
            if (refusal != null) Say("No se abrió «" + name + "»: " + refusal, failed: true);
        }

        /// <summary>A beam template of «Plantillas de dibujo»: the page «Viga», with a new beam that follows it, or with the one it has when it already does.</summary>
        private void OpenSteelBeamTemplate(SessionId session, string id, IReadOnlyList<SteelBeamTemplateEntry> templates)
        {
            Contained(() =>
            {
                var refusal = SteelBeam.StartFromTemplate(id, templates, session);
                ShowPage(RackCadWindowPage.Viga); // where the changes are, when it was not opened
                if (refusal != null) Say("No se abrió la plantilla. " + refusal, failed: true);
            });
        }

        // What the read of «Plantillas de dibujo» found is what the page «Viga» offers too.
        private void SteelBeamTemplatesRead(SessionId session, DrawingTemplatesSnapshot snapshot)
        {
            if (Panel.PresentedSession == session) SteelBeam?.TemplatesRead(snapshot.Beams, session);
        }

        // ------------------------------------------------------------------ the door

        bool ISteelBeamPageHost.HasSteelBeamDoor => _steelBeamDoor != null;

        bool ISteelBeamPageHost.HasDrawing => Panel.PresentedSession.HasValue;

        bool ISteelBeamPageHost.OtherRequestWaiting => _inFlight != null && !_inFlight.IsSteelBeam;

        bool ISteelBeamPageHost.IsPresented(SessionId session) => Panel.PresentedSession == session;

        void ISteelBeamPageHost.GoHome() => ShowPage(RackCadWindowPage.Nuevo);

        void ISteelBeamPageHost.ShowError(Exception exception) => ShowError(exception);

        private string RequestSteelBeamRead(string rack, bool opens = true)
        {
            if (rack == null) return SteelBeamPageViewModel.NoDrawingText;
            if (_inFlight == null && SteelBeam.OpenRefusal() is string unwritten)
            {
                ShowPage(RackCadWindowPage.Viga); // where the changes are
                return unwritten;
            }

            _steelBeamOpens = opens; // before the call: the answer may come during it
            return AskSteelBeam(SteelBeamOperation.Read, rack, null, null, (id, session) => _steelBeamDoor.RequestSteelBeam(new RackDoorRequest(id, session, rack)));
        }

        string ISteelBeamPageHost.RequestSteelBeamTemplates()
        {
            if (_steelBeamReadComes) return null;
            _steelBeamAsked = Panel.PresentedSession;
            var refusal = AskSteelBeam(SteelBeamOperation.Templates, null, null, null, (id, session) => _steelBeamDoor.RequestSteelBeam(new RackDoorRequest(id, session, null)));
            if (refusal != null) _steelBeamAsked = null; // AutoCAD was busy: it is asked again the next time the window follows it
            return refusal;
        }

        string ISteelBeamPageHost.RequestSteelBeam(string rackId) => _steelBeamReadComes ? null : RequestSteelBeamRead(rackId, opens: false);

        string ISteelBeamPageHost.RequestSteelBeamWrite(SteelBeamWriteRequest request, SteelBeamOperation operation)
        {
            if (request.RackId != null && Panel.PresentedSession != SteelBeam.OpenedSession) return SteelBeamDoorTexts.OtherDrawingOf(SteelBeam.OpenedName);
            return AskSteelBeam(operation, request.RackId, request.Beam?.Name, request, (id, session) => _steelBeamDoor.RequestSteelBeamWrite(request with { RequestId = id, Session = session }));
        }

        // One request of the page: a refusal, or null when it waits (or already answered, during the call).
        private string AskSteelBeam(SteelBeamOperation operation, string rackId, string name, SteelBeamWriteRequest write, Func<long, SessionId, RackCadClassicResult> ask)
        {
            if (_steelBeamDoor == null) return SteelBeamPageViewModel.NoDoorText;
            if (!(Panel.PresentedSession is SessionId session)) return SteelBeamPageViewModel.NoDrawingText;
            if (_inFlight != null) return DoorBusyText;

            // The request waits BEFORE it is handed over: AutoCAD may run the command, and answer, during the call (M-22).
            var id = ++_lastRequestId;
            _inFlight = new DoorRequest(id, write != null, session, rackId, null, name, IsSteelBeam: true);
            SteelBeam.RequestWaiting(id, operation, write);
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
            SteelBeam.RequestStopped(null);
            RaiseWaiting();
            return RefusalText(result);
        }

        // The request of the page that has that number; null when none waits with it.
        private DoorRequest TakeSteelBeamRequest(long requestId, bool isWrite)
        {
            var request = _inFlight;
            if (request == null || !request.IsSteelBeam || request.IsWrite != isWrite || request.Id != requestId) return null;
            _inFlight = null;
            return request;
        }

        // The answer of the read: the page opens the beam and is shown, or takes the templates.
        private void OnSteelBeamRead(SteelBeamRead read)
        {
            Contained(() =>
            {
                if (read == null || !(TakeSteelBeamRequest(read.RequestId, isWrite: false) is DoorRequest request)) return;
                SteelBeam.ReadAnswered(read, request.Session);
                RaiseWaiting();
                if (read.Opens && _steelBeamOpens) ShowPage(RackCadWindowPage.Viga);
                else if (!IsSteelBeamPage && request.RackId != null && !read.Opens) Say(SteelBeam.StatusText, failed: SteelBeam.StatusFailed);
            });
        }

        private void OnSteelBeamWritten(SteelBeamWritten answer)
        {
            Contained(() =>
            {
                if (answer == null || !(TakeSteelBeamRequest(answer.RequestId, isWrite: true) is DoorRequest request)) return;
                SteelBeam.WriteAnswered(answer, request.Session);
                RaiseWaiting();
                // The page says it; from another page the message of the window says it too.
                if (!IsSteelBeamPage) Say(answer.Message ?? string.Empty, failed: answer.Failed);
                // What «Plantillas de dibujo» shows is not that now: it is read again when it is shown.
                if (answer.Written && _templatesPages.TryGetValue(request.Session, out var templates)) templates.DrawingChanged();
                if (answer.Written) BeamTemplatesWritten(request.Session, answer.Templates); // the page «Columna» offers them too
                RackList.RefreshStates();
            });
        }

        // The command of a write took the request: the page says what AutoCAD asks.
        private void OnSteelBeamRequestStarted(long requestId)
        {
            Contained(() =>
            {
                if (_inFlight == null || !_inFlight.IsSteelBeam || !_inFlight.IsWrite || _inFlight.Id != requestId) return;
                if (!_inFlight.Started) _inFlight = _inFlight with { Started = true };
                SteelBeam.RequestTaken(requestId);
                RaiseWaiting();
            });
        }

        // «Dejar de esperar» of the request of the page (from StopWaiting), or its drawing was closed (from PruneDeadSessions).
        private void SteelBeamStopped(bool drawingClosed)
        {
            var text = SteelBeam.StoppedText(drawingClosed);
            SteelBeam.RequestStopped(text);
            if (!IsSteelBeamPage) Say(text, failed: false);
        }

        // A drawing was closed: the page lets go of the beam and of the templates it had of it.
        private void PruneSteelBeamOpened(Func<SessionId, bool> alive) => SteelBeam?.DrawingsClosed(alive);

        // ------------------------------------------------------------------ the beam opened, with changes to write: what the window says of any other rack

        private (string Rack, SessionId? Session, bool Dirty, bool Writing) _steelBeamState;

        // The list, the BOM and the warning before closing the drawing follow it.
        private void OnSteelBeamChanged(object sender, PropertyChangedEventArgs e)
        {
            if (e.PropertyName != nameof(SteelBeamPageViewModel.IsDirty)) return;
            var state = (SteelBeam.OpenedRackId, SteelBeam.OpenedSession, SteelBeam.IsDirty, SteelBeam.IsWriting);
            if (state == _steelBeamState) return;
            _steelBeamState = state;
            Contained(() => RackList.RefreshStates());
        }

        private bool SteelBeamDraftState(SessionId session, string rackId, out bool writing, out bool dirty)
        {
            var isOpened = SteelBeam.IsOpened(session, rackId);
            writing = isOpened && SteelBeam.IsWriting;
            dirty = isOpened && SteelBeam.IsDirty;
            return isOpened;
        }

        private bool HasUnwrittenSteelBeam(SessionId session, string rackId) => SteelBeamDraftState(session, rackId, out _, out var dirty) && dirty;

        private IEnumerable<(string RackId, string Name)> UnwrittenSteelBeams(SessionId session) =>
            HasUnwrittenSteelBeam(session, SteelBeam.OpenedRackId) ? new[] { (SteelBeam.OpenedRackId, SteelBeamName) } : Array.Empty<(string, string)>();

        private IEnumerable<string> UnwrittenSteelBeamNames(SessionId session) =>
            SteelBeamDraftState(session, SteelBeam.OpenedRackId, out var writing, out var dirty) && (writing || dirty) ? new[] { SteelBeamName } : Array.Empty<string>();

        private string SteelBeamName => string.IsNullOrWhiteSpace(SteelBeam.OpenedName) ? "una viga sin nombre" : SteelBeam.OpenedName.Trim();
    }
}
