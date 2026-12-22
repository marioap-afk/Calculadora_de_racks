using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Linq;
using RackCad.Application.Persistence;
using RackCad.Application.Systems.SteelBeams;
using RackCad.Application.Systems.SteelColumns;
using RackCad.Application.VentanaRackCad;
using RackCad.Application.Workspace;
using RackCad.Domain.Systems.SteelBeams;

namespace RackCad.UI.VentanaRackCad
{
    /// <summary>
    /// I-88 (ADR-0086): «Nuevo › Columna», the page of the window with a loose steel column (<see cref="SteelColumnPageViewModel"/>). The card «Columna» of «Nuevo», RACKCOLUMNA and «En la ventana»
    /// of the help open it; a column of the list offers «Editar aquí», and RACKEDITAR opens it there too. Its requests are of the door of the window, with the rules of the page
    /// «Mezzanine»: ONE in flight for the whole window, numbered, «Dejar de esperar», the answer only for its request, the answer during the call and the prune of a closed drawing.
    /// Without a door that implements <see cref="IRackCadSteelColumnDoorPort"/> the page describes and counts the column and says it cannot write the drawing.
    /// </summary>
    public sealed partial class RackCadWindowViewModel : ISteelColumnPageHost
    {
        private IRackCadSteelColumnDoorPort _steelColumnDoor;
        private SessionId? _steelColumnAsked; // the drawing whose templates were asked for while the page was shown
        private bool _steelColumnReadComes; // the page is shown for a column that is read next, with the templates
        private bool _steelColumnOpens; // the column that is read was asked for by the user, who goes to the page with it

        /// <summary>The page «Columna».</summary>
        public SteelColumnPageViewModel SteelColumn { get; private set; }

        /// <summary>«Nuevo › Columna» is shown.</summary>
        public bool IsSteelColumnPage => _page == RackCadWindowPage.Columna;

        /// <summary>Shows the page «Columna» (the card of «Nuevo», RACKCOLUMNA); what it had stays. Contained, as every action of the window.</summary>
        public void OpenSteelColumnPage()
        {
            Contained(() =>
            {
                if (IsSteelColumnPage) SteelColumn.Shown();
                else ShowPage(RackCadWindowPage.Columna);
            });
        }

        // Called once by the constructor.
        private void WireSteelColumn()
        {
            _steelColumnDoor = _door as IRackCadSteelColumnDoorPort;
            SteelColumn = new SteelColumnPageViewModel(this, () => StructuralSectionCatalogLoader());
            SteelColumn.PropertyChanged += OnSteelColumnChanged;
            if (_steelColumnDoor != null)
            {
                _steelColumnDoor.SteelColumnRead += OnSteelColumnRead;
                _steelColumnDoor.SteelColumnWritten += OnSteelColumnWritten;
                _door.RequestStarted += OnSteelColumnRequestStarted;
            }

            PropertyChanged += OnWindowChangedForSteelColumn;
        }

        // Another request of the window waits, or not; the drawing presented changed: what the page can ask follows.
        private void OnWindowChangedForSteelColumn(object sender, PropertyChangedEventArgs e)
        {
            if (e.PropertyName != nameof(IsWaitingForAutoCad) && e.PropertyName != nameof(HeaderText)) return;
            Contained(() => SteelColumn?.HostChanged());
        }

        // From Present, once each time the window follows AutoCAD: the page that is shown reads the templates of a drawing it never read, also when AutoCAD was busy before.
        private void PresentSteelColumn()
        {
            if (SteelColumn == null) return;
            SteelColumn.HostChanged();
            if (_steelColumnAsked != Panel.PresentedSession) _steelColumnAsked = null;
            if (IsSteelColumnPage && _inFlight == null && !_shortcutAsking && Panel.PresentedSession != null && _steelColumnAsked == null) SteelColumn.ReadTemplates();
        }

        // From ShowPage: what the center shows follows the page.
        private void SteelColumnPageShown(RackCadWindowPage page)
        {
            OnPropertyChanged(nameof(IsSteelColumnPage));
            if (page == RackCadWindowPage.Columna) Contained(() => SteelColumn.Shown());
        }

        // ------------------------------------------------------------------ «Editar aquí» of a column, and RACKEDITAR on one

        /// <summary>Whether the active rack of the list is a column.</summary>
        public bool IsSteelColumnRack => string.Equals(RackList.KindOf(Panel.Browser.ActiveRackId), RackEmbedDocument.KindSteelColumn, StringComparison.OrdinalIgnoreCase);

        /// <summary>«Editar aquí» of a column: a column of the list and a door that reads and writes one.</summary>
        public bool ShowSteelColumnOffer => IsSteelColumnRack && _steelColumnDoor != null;

        private void RaiseSteelColumnOffer()
        {
            OnPropertyChanged(nameof(IsSteelColumnRack));
            OnPropertyChanged(nameof(ShowSteelColumnOffer));
        }

        /// <summary>«Editar aquí» of the active column: AutoCAD reads it (RACKCOLUMNAABRIR) and it opens in the page.</summary>
        public void EditSteelColumnHere()
        {
            Contained(() =>
            {
                var rack = Panel.Browser.ActiveRackId;
                if (ShowsOpenSteelColumnWithChanges(rack) is string open) Say(open, failed: false);
                else if (RequestSteelColumnRead(rack) is string refusal) Say(refusal, failed: true);
            });
        }

        // The very column opened, with changes not written: the page is shown and nothing is read (a read would refuse).
        private string ShowsOpenSteelColumnWithChanges(string rack)
        {
            if (rack == null || !SteelColumn.IsDirty || SteelColumn.IsWaiting || !(Panel.PresentedSession is SessionId session) || !SteelColumn.IsOpened(session, rack)) return null;
            ShowPage(RackCadWindowPage.Columna);
            return SteelColumnDoorTexts.AlreadyOpen(SteelColumn.OpenedName);
        }

        // RACKEDITAR on a column, inside the command: the page, and the read, which runs inside the command too and brings the templates.
        private void OpenSteelColumnByShortcut(RackCadShortcutAsk ask)
        {
            if (ask.RackId == null || !Panel.PresentedSession.HasValue)
            {
                ask.Said = "no hay una columna ni un dibujo en la ventana.";
                return;
            }

            _steelColumnReadComes = true;
            try
            {
                ShowPage(RackCadWindowPage.Columna);
            }
            finally
            {
                _steelColumnReadComes = false;
            }

            ask.Said = ShowsOpenSteelColumnWithChanges(ask.RackId) ?? RequestSteelColumnRead(ask.RackId);
        }

        // RACKEDITAR ended: what the read of THIS command did, for the command line.
        private void SaySteelColumnByShortcut(RackCadShortcutAsk ask)
        {
            if (ask.Said != null) return;
            var read = SteelColumn.LastRead;
            if (read == null || !string.Equals(read.RackId, ask.RackId, StringComparison.OrdinalIgnoreCase))
                ask.Said = SteelColumn.IsWaiting ? SteelColumn.WaitingText : RackCadShortcutRules.NotOpenedText;
            else ask.Said = read.Opens ? "se abrió la columna «" + read.Name + "»." : read.Reason;
        }

        // ------------------------------------------------------------------ the library and «Plantillas de dibujo»

        void ISteelColumnPageHost.SaveSteelColumnToLibrary()
        {
            // What is saved is what the page shows then, but of this column: with another one in the page it would go under the name of this one.
            var (loaded, rack, session) = (SteelColumn.Loaded, SteelColumn.OpenedRackId, SteelColumn.OpenedSession);
            bool IsOther() => SteelColumn.Loaded != loaded && !(session is SessionId own && SteelColumn.IsOpened(own, rack)); // read again, it is the same one
            BeginLibrarySave(new RackCadLibrarySaveSource(SteelColumn, SteelColumn.Column.Name, "Columna", () => ChangesNote(!SteelColumn.IsEditing, SteelColumn.IsDirty),
                name => (RackProject.ForSteelColumn(SteelColumn.Column with { Name = name }), null),
                () => IsOther() ? "La página «Columna» ya tiene otra columna: vuelve a ella y pulsa «Guardar en biblioteca…» otra vez." : SteelColumn.LibraryRefusal()));
        }

        // A column of the library, as a new one of the page.
        private void OpenLibrarySteelColumn(RackProject project, string name)
        {
            var refusal = project?.SteelColumn == null ? "el diseño no trae una columna." : SteelColumn.OpenNew(project.SteelColumn with { Name = (name ?? string.Empty).Trim() });
            ShowPage(RackCadWindowPage.Columna); // where the changes are, when it was not opened
            if (refusal != null) Say("No se abrió «" + name + "»: " + refusal, failed: true);
        }

        /// <summary>A column template of «Plantillas de dibujo»: the page «Columna», with a new column that follows it, or with the one it has when it already does.</summary>
        private void OpenSteelColumnTemplate(SessionId session, string id, DrawingTemplatesSnapshot snapshot)
        {
            Contained(() =>
            {
                var refusal = SteelColumn.StartFromTemplate(id, snapshot.Columns, session, BeamsOf(snapshot));
                ShowPage(RackCadWindowPage.Columna); // where the changes are, when it was not opened
                if (refusal != null) Say("No se abrió la plantilla. " + refusal, failed: true);
            });
        }

        // What the read of «Plantillas de dibujo» found is what the page «Columna» offers too.
        private void SteelColumnTemplatesRead(SessionId session, DrawingTemplatesSnapshot snapshot)
        {
            if (Panel.PresentedSession == session) SteelColumn?.TemplatesRead(snapshot.Columns, session, BeamsOf(snapshot));
        }

        private static IReadOnlyList<SteelBeamTemplate> BeamsOf(DrawingTemplatesSnapshot snapshot) => snapshot.Beams.Select(entry => entry.Template).ToArray();

        // The page «Viga» wrote a template: the page «Columna» offers it, and says which of its beams are not as it any more; and the page «Marco rígido», for its beam.
        private void BeamTemplatesWritten(SessionId session, IReadOnlyList<SteelBeamTemplateEntry> templates)
        {
            if (templates == null) return;
            var beams = templates.Select(entry => entry.Template).ToArray();
            SteelColumn?.BeamsRead(beams, session);
            SteelFrame?.PiecesRead(null, beams, session);
        }

        // ------------------------------------------------------------------ the door

        bool ISteelColumnPageHost.HasSteelColumnDoor => _steelColumnDoor != null;

        bool ISteelColumnPageHost.HasDrawing => Panel.PresentedSession.HasValue;

        bool ISteelColumnPageHost.OtherRequestWaiting => _inFlight != null && !_inFlight.IsSteelColumn;

        bool ISteelColumnPageHost.IsPresented(SessionId session) => Panel.PresentedSession == session;

        void ISteelColumnPageHost.GoHome() => ShowPage(RackCadWindowPage.Nuevo);

        void ISteelColumnPageHost.ShowError(Exception exception) => ShowError(exception);

        private string RequestSteelColumnRead(string rack, bool opens = true)
        {
            if (rack == null) return SteelColumnPageViewModel.NoDrawingText;
            if (_inFlight == null && SteelColumn.OpenRefusal() is string unwritten)
            {
                ShowPage(RackCadWindowPage.Columna); // where the changes are
                return unwritten;
            }

            _steelColumnOpens = opens; // before the call: the answer may come during it
            return AskSteelColumn(SteelColumnOperation.Read, rack, null, null, (id, session) => _steelColumnDoor.RequestSteelColumn(new RackDoorRequest(id, session, rack)));
        }

        string ISteelColumnPageHost.RequestSteelColumnTemplates()
        {
            if (_steelColumnReadComes) return null;
            _steelColumnAsked = Panel.PresentedSession;
            var refusal = AskSteelColumn(SteelColumnOperation.Templates, null, null, null, (id, session) => _steelColumnDoor.RequestSteelColumn(new RackDoorRequest(id, session, null)));
            if (refusal != null) _steelColumnAsked = null; // AutoCAD was busy: it is asked again the next time the window follows it
            return refusal;
        }

        string ISteelColumnPageHost.RequestSteelColumn(string rackId) => _steelColumnReadComes ? null : RequestSteelColumnRead(rackId, opens: false);

        string ISteelColumnPageHost.RequestSteelColumnWrite(SteelColumnWriteRequest request, SteelColumnOperation operation)
        {
            if (request.RackId != null && Panel.PresentedSession != SteelColumn.OpenedSession) return SteelColumnDoorTexts.OtherDrawingOf(SteelColumn.OpenedName);
            return AskSteelColumn(operation, request.RackId, request.Column?.Name, request, (id, session) => _steelColumnDoor.RequestSteelColumnWrite(request with { RequestId = id, Session = session }));
        }

        // One request of the page: a refusal, or null when it waits (or already answered, during the call).
        private string AskSteelColumn(SteelColumnOperation operation, string rackId, string name, SteelColumnWriteRequest write, Func<long, SessionId, RackCadClassicResult> ask)
        {
            if (_steelColumnDoor == null) return SteelColumnPageViewModel.NoDoorText;
            if (!(Panel.PresentedSession is SessionId session)) return SteelColumnPageViewModel.NoDrawingText;
            if (_inFlight != null) return DoorBusyText;

            // The request waits BEFORE it is handed over: AutoCAD may run the command, and answer, during the call (M-22).
            var id = ++_lastRequestId;
            _inFlight = new DoorRequest(id, write != null, session, rackId, null, name, IsSteelColumn: true);
            SteelColumn.RequestWaiting(id, operation, write);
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
            SteelColumn.RequestStopped(null);
            RaiseWaiting();
            return RefusalText(result);
        }

        // The request of the page that has that number; null when none waits with it.
        private DoorRequest TakeSteelColumnRequest(long requestId, bool isWrite)
        {
            var request = _inFlight;
            if (request == null || !request.IsSteelColumn || request.IsWrite != isWrite || request.Id != requestId) return null;
            _inFlight = null;
            return request;
        }

        // The answer of the read: the page opens the column and is shown, or takes the templates.
        private void OnSteelColumnRead(SteelColumnRead read)
        {
            Contained(() =>
            {
                if (read == null || !(TakeSteelColumnRequest(read.RequestId, isWrite: false) is DoorRequest request)) return;
                SteelColumn.ReadAnswered(read, request.Session);
                RaiseWaiting();
                if (read.Opens && _steelColumnOpens) ShowPage(RackCadWindowPage.Columna);
                else if (!IsSteelColumnPage && request.RackId != null && !read.Opens) Say(SteelColumn.StatusText, failed: SteelColumn.StatusFailed);
            });
        }

        private void OnSteelColumnWritten(SteelColumnWritten answer)
        {
            Contained(() =>
            {
                if (answer == null || !(TakeSteelColumnRequest(answer.RequestId, isWrite: true) is DoorRequest request)) return;
                SteelColumn.WriteAnswered(answer, request.Session);
                RaiseWaiting();
                if (answer.Written && answer.Templates != null) SteelFrame?.PiecesRead(answer.Templates.Select(entry => entry.Template).ToArray(), null, request.Session); // the page «Marco rígido» offers them too
                // The page says it; from another page the message of the window says it too.
                if (!IsSteelColumnPage) Say(answer.Message ?? string.Empty, failed: answer.Failed);
                // What «Plantillas de dibujo» shows is not that now: it is read again when it is shown.
                if (answer.Written && _templatesPages.TryGetValue(request.Session, out var templates)) templates.DrawingChanged();
                RackList.RefreshStates();
            });
        }

        // The command of a write took the request: the page says what AutoCAD asks.
        private void OnSteelColumnRequestStarted(long requestId)
        {
            Contained(() =>
            {
                if (_inFlight == null || !_inFlight.IsSteelColumn || !_inFlight.IsWrite || _inFlight.Id != requestId) return;
                if (!_inFlight.Started) _inFlight = _inFlight with { Started = true };
                SteelColumn.RequestTaken(requestId);
                RaiseWaiting();
            });
        }

        // «Dejar de esperar» of the request of the page (from StopWaiting), or its drawing was closed (from PruneDeadSessions).
        private void SteelColumnStopped(bool drawingClosed)
        {
            var text = SteelColumn.StoppedText(drawingClosed);
            SteelColumn.RequestStopped(text);
            if (!IsSteelColumnPage) Say(text, failed: false);
        }

        // A drawing was closed: the page lets go of the column and of the templates it had of it.
        private void PruneSteelColumnOpened(Func<SessionId, bool> alive) => SteelColumn?.DrawingsClosed(alive);

        // ------------------------------------------------------------------ the column opened, with changes to write: what the window says of any other rack

        private (string Rack, SessionId? Session, bool Dirty, bool Writing) _steelColumnState;

        // The list, the BOM and the warning before closing the drawing follow it.
        private void OnSteelColumnChanged(object sender, PropertyChangedEventArgs e)
        {
            if (e.PropertyName != nameof(SteelColumnPageViewModel.IsDirty)) return;
            var state = (SteelColumn.OpenedRackId, SteelColumn.OpenedSession, SteelColumn.IsDirty, SteelColumn.IsWriting);
            if (state == _steelColumnState) return;
            _steelColumnState = state;
            Contained(() => RackList.RefreshStates());
        }

        private bool SteelColumnDraftState(SessionId session, string rackId, out bool writing, out bool dirty)
        {
            var isOpened = SteelColumn.IsOpened(session, rackId);
            writing = isOpened && SteelColumn.IsWriting;
            dirty = isOpened && SteelColumn.IsDirty;
            return isOpened;
        }

        private bool HasUnwrittenSteelColumn(SessionId session, string rackId) => SteelColumnDraftState(session, rackId, out _, out var dirty) && dirty;

        private IEnumerable<(string RackId, string Name)> UnwrittenSteelColumns(SessionId session) =>
            HasUnwrittenSteelColumn(session, SteelColumn.OpenedRackId) ? new[] { (SteelColumn.OpenedRackId, SteelColumnName) } : Array.Empty<(string, string)>();

        private IEnumerable<string> UnwrittenSteelColumnNames(SessionId session) =>
            SteelColumnDraftState(session, SteelColumn.OpenedRackId, out var writing, out var dirty) && (writing || dirty) ? new[] { SteelColumnName } : Array.Empty<string>();

        private string SteelColumnName => string.IsNullOrWhiteSpace(SteelColumn.OpenedName) ? "una columna sin nombre" : SteelColumn.OpenedName.Trim();
    }
}
