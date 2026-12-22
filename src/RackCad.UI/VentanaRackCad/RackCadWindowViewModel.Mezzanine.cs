using System;
using System.Collections.Generic;
using System.ComponentModel;
using RackCad.Application.Persistence;
using RackCad.Application.Systems.Mezzanine;
using RackCad.Application.VentanaRackCad;
using RackCad.Application.Workspace;
using RackCad.Domain.Systems.Mezzanine;

namespace RackCad.UI.VentanaRackCad
{
    /// <summary>
    /// I-78 (Lote 5): «Nuevo › Mezzanine», the page of the window with a modular mezzanine (<see cref="MezzaninePageViewModel"/>). The card «Mezzanine» of «Nuevo»,
    /// RACKMEZZANINE and «En la ventana» of the help open it; a mezzanine of the list offers «Editar aquí», and RACKEDITAR opens it there too. Its requests are of the door
    /// of the window, with the rules of the page «Perfil estructural»: ONE in flight for the whole window, numbered, «Dejar de esperar», the answer only for its
    /// request, the answer during the call and the prune of a closed drawing. Without a door that implements <see cref="IRackCadMezzanineDoorPort"/> the page describes and
    /// counts the mezzanine and says it cannot write the drawing.
    /// </summary>
    public sealed partial class RackCadWindowViewModel : IMezzaninePageHost
    {
        private IRackCadMezzanineDoorPort _mezzanineDoor;

        /// <summary>The page «Mezzanine».</summary>
        public MezzaninePageViewModel Mezzanine { get; private set; }

        /// <summary>«Nuevo › Mezzanine» is shown.</summary>
        public bool IsMezzaninePage => _page == RackCadWindowPage.Mezzanine;

        /// <summary>Shows the page «Mezzanine» (the card of «Nuevo», RACKMEZZANINE); what it had stays. Contained, as every action of the window.</summary>
        public void OpenMezzaninePage()
        {
            Contained(() =>
            {
                if (IsMezzaninePage) Mezzanine.Shown();
                else ShowPage(RackCadWindowPage.Mezzanine);
            });
        }

        // Called once by the constructor.
        private void WireMezzanine()
        {
            _mezzanineDoor = _door as IRackCadMezzanineDoorPort;
            Mezzanine = new MezzaninePageViewModel(this, _catalog);
            Mezzanine.PropertyChanged += OnMezzanineChanged;
            if (_mezzanineDoor != null)
            {
                _mezzanineDoor.MezzanineRead += OnMezzanineRead;
                _mezzanineDoor.MezzanineWritten += OnMezzanineWritten;
                _door.RequestStarted += OnMezzanineRequestStarted;
            }

            PropertyChanged += OnWindowChangedForMezzanine;
        }

        // Another request of the window waits, or not; the drawing presented changed: what the page can ask follows.
        private void OnWindowChangedForMezzanine(object sender, PropertyChangedEventArgs e)
        {
            if (e.PropertyName != nameof(IsWaitingForAutoCad) && e.PropertyName != nameof(HeaderText)) return;
            Contained(() => Mezzanine?.HostChanged());
        }

        // From ShowPage: what the center shows follows the page.
        private void MezzaninePageShown(RackCadWindowPage page)
        {
            OnPropertyChanged(nameof(IsMezzaninePage));
            if (page == RackCadWindowPage.Mezzanine) Contained(() => Mezzanine.Shown());
        }

        // RACKMEZZANINE, inside the command: the page, as a click on its card.
        private void ShowMezzanineByShortcut(RackCadShortcutAsk ask) => OpenMezzaninePage();

        // ------------------------------------------------------------------ «Editar aquí» of a mezzanine, and RACKEDITAR on one

        /// <summary>Whether the active rack of the list is a mezzanine.</summary>
        public bool IsMezzanineRack => string.Equals(RackList.KindOf(Panel.Browser.ActiveRackId), RackEmbedDocument.KindMezzanine, StringComparison.OrdinalIgnoreCase);

        /// <summary>«Editar aquí» of a mezzanine: a mezzanine of the list and a door that reads and writes one.</summary>
        public bool ShowMezzanineOffer => IsMezzanineRack && _mezzanineDoor != null;

        private void RaiseMezzanineOffer()
        {
            OnPropertyChanged(nameof(IsMezzanineRack));
            OnPropertyChanged(nameof(ShowMezzanineOffer));
        }

        /// <summary>«Editar aquí» of the active mezzanine: AutoCAD reads it (RACKMEZZANINEABRIR) and it opens in the page.</summary>
        public void EditMezzanineHere()
        {
            Contained(() =>
            {
                var rack = Panel.Browser.ActiveRackId;
                if (ShowsOpenMezzanineWithChanges(rack) is string open) Say(open, failed: false);
                else if (RequestMezzanineRead(rack) is string refusal) Say(refusal, failed: true);
            });
        }

        // The very mezzanine opened, with changes not written: the page is shown and nothing is read (a read would refuse).
        private string ShowsOpenMezzanineWithChanges(string rack)
        {
            if (rack == null || !Mezzanine.IsEditing || !Mezzanine.IsDirty || Mezzanine.IsWaiting) return null;
            if (!string.Equals(Mezzanine.OpenedRackId, rack, StringComparison.OrdinalIgnoreCase) || Mezzanine.OpenedSession != Panel.PresentedSession) return null;
            ShowPage(RackCadWindowPage.Mezzanine);
            return MezzanineDoorRules.AlreadyOpenText(Mezzanine.OpenedName);
        }

        // RACKEDITAR on a mezzanine, inside the command: the page, and the read, which runs inside the command too.
        private void OpenMezzanineByShortcut(RackCadShortcutAsk ask)
        {
            if (ask.RackId == null || !Panel.PresentedSession.HasValue)
            {
                ask.Said = "no hay un mezzanine ni un dibujo en la ventana.";
                return;
            }

            ShowPage(RackCadWindowPage.Mezzanine);
            ask.Said = ShowsOpenMezzanineWithChanges(ask.RackId) ?? RequestMezzanineRead(ask.RackId);
        }

        // RACKEDITAR ended: what the read of THIS command did, for the command line.
        private void SayMezzanineByShortcut(RackCadShortcutAsk ask)
        {
            if (ask.Said != null) return;
            var read = Mezzanine.LastRead;
            if (read == null || !string.Equals(read.RackId, ask.RackId, StringComparison.OrdinalIgnoreCase))
                ask.Said = Mezzanine.IsWaiting ? Mezzanine.WaitingText : RackCadShortcutRules.NotOpenedText;
            else ask.Said = read.Opens ? "se abrió el mezzanine «" + read.Name + "»." : read.Reason;
        }

        // ------------------------------------------------------------------ the door

        bool IMezzaninePageHost.HasMezzanineDoor => _mezzanineDoor != null;

        bool IMezzaninePageHost.HasDrawing => Panel.PresentedSession.HasValue;

        bool IMezzaninePageHost.OtherRequestWaiting => _inFlight != null && !_inFlight.IsMezzanine;

        bool IMezzaninePageHost.IsPresented(SessionId session) => Panel.PresentedSession == session;

        void IMezzaninePageHost.GoHome() => ShowPage(RackCadWindowPage.Nuevo);

        void IMezzaninePageHost.ShowError(Exception exception) => ShowError(exception);

        private string RequestMezzanineRead(string rack)
        {
            if (rack == null) return MezzaninePageViewModel.NoDrawingText;
            if (_inFlight == null && Mezzanine.OpenRefusal() is string unwritten)
            {
                ShowPage(RackCadWindowPage.Mezzanine); // where the changes are
                return unwritten;
            }

            return AskMezzanine(MezzanineOperation.Read, rack, null, (id, session) => _mezzanineDoor.RequestMezzanineDesign(new RackDoorRequest(id, session, rack)));
        }

        string IMezzaninePageHost.RequestMezzanineLevels() =>
            AskMezzanine(MezzanineOperation.Levels, null, null, (id, session) => _mezzanineDoor.RequestMezzanineDesign(new RackDoorRequest(id, session, null)));

        string IMezzaninePageHost.RequestMezzanineWrite(MezzanineRack rack, string rackId, IReadOnlyList<MezzanineViewKey> insert, bool onlyMissing)
        {
            if (rackId != null && Panel.PresentedSession != Mezzanine.OpenedSession) return MezzanineDoorRules.OtherDrawingOfText(Mezzanine.OpenedName);
            return AskMezzanine(insert.Count > 0 ? MezzanineOperation.Insert : MezzanineOperation.Update, rackId, rack.Name,
                (id, session) => _mezzanineDoor.RequestMezzanineWrite(new MezzanineWriteRequest(id, session, rack, rackId, insert) { OnlyMissing = onlyMissing })); // I-90
        }

        // One request of the page: a refusal, or null when it waits (or already answered, during the call).
        private string AskMezzanine(MezzanineOperation operation, string rackId, string name, Func<long, SessionId, RackCadClassicResult> ask)
        {
            if (_mezzanineDoor == null) return MezzaninePageViewModel.NoDoorText;
            if (!(Panel.PresentedSession is SessionId session)) return MezzaninePageViewModel.NoDrawingText;
            if (_inFlight != null) return DoorBusyText;

            // The request waits BEFORE it is handed over: AutoCAD may run the command, and answer, during the call (M-22).
            var id = ++_lastRequestId;
            _inFlight = new DoorRequest(id, operation == MezzanineOperation.Insert || operation == MezzanineOperation.Update, session, rackId, null, name, IsMezzanine: true);
            Mezzanine.RequestWaiting(id, operation);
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
            Mezzanine.RequestStopped(null);
            RaiseWaiting();
            return RefusalText(result);
        }

        // The request of the page that has that number; null when none waits with it.
        private DoorRequest TakeMezzanineRequest(long requestId, bool isWrite)
        {
            var request = _inFlight;
            if (request == null || !request.IsMezzanine || request.IsWrite != isWrite || request.Id != requestId) return null;
            _inFlight = null;
            return request;
        }

        // The answer of the read: the page opens the mezzanine and is shown, or takes the levels.
        private void OnMezzanineRead(MezzanineDesignRead read)
        {
            Contained(() =>
            {
                if (read == null || !(TakeMezzanineRequest(read.RequestId, isWrite: false) is DoorRequest request)) return;
                Mezzanine.ReadAnswered(read, request.Session);
                RaiseWaiting();
                if (read.Opens) ShowPage(RackCadWindowPage.Mezzanine);
                else if (!IsMezzaninePage) Say(Mezzanine.StatusText, failed: Mezzanine.StatusFailed);
            });
        }

        private void OnMezzanineWritten(MezzanineWritten answer)
        {
            Contained(() =>
            {
                if (answer == null || !(TakeMezzanineRequest(answer.RequestId, isWrite: true) is DoorRequest request)) return;
                Mezzanine.WriteAnswered(answer, request.Session);
                RaiseWaiting();
                // The page says it; from another page the message of the window says it too.
                if (!IsMezzaninePage) Say(answer.Message ?? string.Empty, failed: answer.Failed);
                RackList.RefreshStates();
            });
        }

        // The command of a write took the request: the page says what AutoCAD asks.
        private void OnMezzanineRequestStarted(long requestId)
        {
            Contained(() =>
            {
                if (_inFlight == null || !_inFlight.IsMezzanine || !_inFlight.IsWrite || _inFlight.Id != requestId) return;
                if (!_inFlight.Started) _inFlight = _inFlight with { Started = true };
                Mezzanine.RequestTaken(requestId);
                RaiseWaiting();
            });
        }

        private string MezzanineWaitingText => Mezzanine.WaitingText;

        // «Dejar de esperar» of the request of the page (from StopWaiting), or its drawing was closed (from PruneDeadSessions).
        private void MezzanineStopped(bool drawingClosed)
        {
            var text = Mezzanine.StoppedText(drawingClosed);
            Mezzanine.RequestStopped(text);
            if (!IsMezzaninePage) Say(text, failed: false);
        }

        // A drawing was closed: the page lets go of the mezzanine it had of it.
        private void PruneMezzanineOpened(Func<SessionId, bool> alive) => Mezzanine?.DrawingsClosed(alive);

        // ------------------------------------------------------------------ the mezzanine opened, with changes to write: what the window says of any other rack

        private (string Rack, SessionId? Session, bool Dirty, bool Writing) _mezzanineState;

        // The list, the BOM and the warning before closing the drawing follow it.
        private void OnMezzanineChanged(object sender, PropertyChangedEventArgs e)
        {
            if (e.PropertyName != nameof(MezzaninePageViewModel.IsDirty)) return;
            var state = (Mezzanine.OpenedRackId, Mezzanine.OpenedSession, Mezzanine.IsDirty, Mezzanine.IsWriting);
            if (state == _mezzanineState) return;
            _mezzanineState = state;
            Contained(() => RackList.RefreshStates());
        }

        private bool MezzanineDraftState(SessionId session, string rackId, out bool writing, out bool dirty)
        {
            var isOpened = Mezzanine.IsOpened(session, rackId);
            writing = isOpened && Mezzanine.IsWriting;
            dirty = isOpened && Mezzanine.IsDirty;
            return isOpened;
        }

        private bool HasUnwrittenMezzanine(SessionId session, string rackId) => MezzanineDraftState(session, rackId, out _, out var dirty) && dirty;

        private IEnumerable<(string RackId, string Name)> UnwrittenMezzanines(SessionId session) =>
            HasUnwrittenMezzanine(session, Mezzanine.OpenedRackId) ? new[] { (Mezzanine.OpenedRackId, MezzanineName) } : Array.Empty<(string, string)>();

        private IEnumerable<string> UnwrittenMezzanineNames(SessionId session) =>
            MezzanineDraftState(session, Mezzanine.OpenedRackId, out var writing, out var dirty) && (writing || dirty) ? new[] { MezzanineName } : Array.Empty<string>();

        private string MezzanineName => string.IsNullOrWhiteSpace(Mezzanine.OpenedName) ? "un mezzanine sin nombre" : Mezzanine.OpenedName.Trim();
    }
}
