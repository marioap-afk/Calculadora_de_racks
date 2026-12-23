using System;
using System.Collections.Generic;
using System.Linq;
using RackCad.Application.Bom;
using RackCad.Application.StructuralSections;
using RackCad.Application.Systems.SteelBeams;
using RackCad.Application.VentanaRackCad;
using RackCad.Application.Workspace;
using RackCad.Domain.Systems.SteelBeams;

namespace RackCad.UI.VentanaRackCad
{
    /// <summary>
    /// I-88: what the page «Viga» needs of the window: whether there is a door and a drawing, whether another request waits, its own requests (each answers a refusal, or null when
    /// it waits), the library, going back to «Nuevo» and showing a failure.
    /// </summary>
    internal interface ISteelBeamPageHost
    {
        bool HasSteelBeamDoor { get; }

        bool HasDrawing { get; }

        bool OtherRequestWaiting { get; }

        /// <summary>Whether that drawing is the one the window presents: only there it is written.</summary>
        bool IsPresented(SessionId session);

        /// <summary>A write; the window puts its number and its drawing.</summary>
        string RequestSteelBeamWrite(SteelBeamWriteRequest request, SteelBeamOperation operation);

        /// <summary>The read of the templates of the drawing.</summary>
        string RequestSteelBeamTemplates();

        /// <summary>The read of a beam of the drawing, with its templates.</summary>
        string RequestSteelBeam(string rackId);

        /// <summary>«Guardar en biblioteca…»: the page of the library, with this beam.</summary>
        void SaveSteelBeamToLibrary();

        void GoHome();

        void ShowError(Exception exception);
    }

    /// <summary>What the one request of the page waits for.</summary>
    internal enum SteelBeamOperation
    {
        /// <summary>The read of a beam, with the templates of its drawing.</summary>
        Read,

        /// <summary>The read of the templates alone.</summary>
        Templates,

        Insert,
        Update,

        /// <summary>The write of a template, with the beams that follow it.</summary>
        Template,
    }

    /// <summary>
    /// I-88 (ADR-0085): «Nuevo › Viga», the page of the window that describes a loose steel beam. This part is what it asks AutoCAD and what it answers, with the rules of the page
    /// «Mezzanine»: «Insertar vista…» hands the beam and its views to RACKVIGAINSERTAR, «Actualizar» and the templates to RACKVIGAAPLICAR, and a beam of the drawing opens in the
    /// page through RACKVIGAABRIR. Once inserted, a new one is the one opened. The other parts are the beam itself, its tabs and its templates.
    /// </summary>
    public sealed partial class SteelBeamPageViewModel : ObservableObject
    {
        public const string IntroText = "Una viga suelta con un perfil del catálogo AISC: sus extremos, su despatinado, atiesadores, cartabones y troqueles. Las medidas van en pulgadas; se pueden escribir como fracción: «5/32».";

        public const string NoDoorText = "Aquí no se puede escribir el dibujo.";

        public const string NoDrawingText = "Abre o crea un dibujo para insertar la viga.";

        public const string FixFirstText = "Corrige lo marcado en rojo y los errores para poder dibujar la viga.";

        public const string NotInsertedText = "Primero inserta la viga con «Insertar vista…».";

        public const string OtherRequestText = "La ventana espera otra respuesta de AutoCAD: cuando termine, vuelve a intentarlo.";

        private readonly ISteelBeamPageHost _host;

        private long? _request;
        private SteelBeamOperation _operation;
        private bool _taken;
        private SteelBeam _sent;
        private SteelBeamTemplate _sentTemplate;
        private SteelBeamTemplateAction _sentAction;

        private OpenedSteelBeam _opened;
        private SteelBeamRead _lastRead;
        private string _status = string.Empty;
        private bool _statusFailed;
        private bool _areTemplatesStale; // the drawing changed since they were read
        private bool _isBeamStale; // and since the beam opened was

        // ------------------------------------------------------------------ the beam of the drawing opened in the page

        /// <summary>Which beam of which drawing is the one opened.</summary>
        private sealed record OpenedSteelBeam(string RackId, SessionId Session, string Name);

        /// <summary>A beam of the drawing is opened in the page.</summary>
        public bool IsEditing => _opened != null;

        public string OpenedRackId => _opened?.RackId;

        public string OpenedName => _opened?.Name;

        internal SessionId? OpenedSession => _opened?.Session;

        internal bool IsOpened(SessionId session, string rackId) => _opened != null && _opened.Session == session && string.Equals(_opened.RackId, rackId, StringComparison.OrdinalIgnoreCase);

        /// <summary>The page changed since it was loaded or written; going back to what it had is no change.</summary>
        public bool IsDirty => HasBeam && !Equals(_beam, _clean);

        /// <summary>What the page has, in a few words.</summary>
        public string StateText => !IsEditing ? "Sin insertar" : IsDirty ? "Del dibujo, con cambios sin escribir" : "Del dibujo";

        /// <summary>Why another beam does not open in the page now, or null: a request waits, or the page has changes not written.</summary>
        internal string OpenRefusal() => _request.HasValue ? WaitingText : IsDirty ? SteelBeamDoorTexts.Unwritten(IsEditing ? OpenedName ?? string.Empty : null) : null;

        /// <summary>The BOM of the beam as the page has it, or why there is none.</summary>
        internal BomBuildResult DraftBom() => IsValid ? BomBuildResult.Success(SteelBeamBom.Build(_beam, _catalog)) : BomBuildResult.UnreadablePayload(OpenedRackId, OpenedName, FixFirstText);

        // ------------------------------------------------------------------ «Actualizar» and «Insertar vista…»

        public bool CanUpdate => UpdateRefusal == null;

        /// <summary>What «Actualizar» does, or why it is off.</summary>
        public string UpdateTip => UpdateRefusal ?? "Vuelve a dibujar en su lugar todas las vistas de esta viga que ya están en el dibujo.";

        private string UpdateRefusal => !IsEditing ? NotInsertedText : WriteRefusal;

        public bool CanInsert => InsertRefusal == null;

        public string InsertReason => InsertRefusal ?? string.Empty;

        private string InsertRefusal => WriteRefusal ?? (ChosenViews.Count == 0 ? SteelBeamDoorTexts.NoViews : null);

        private string WriteRefusal => DoorRefusal ?? (!IsValid ? FixFirstText : IsEditing && !_host.IsPresented(_opened.Session) ? SteelBeamDoorTexts.OtherDrawingOf(OpenedName) : null);

        // Why AutoCAD cannot be asked anything now.
        private string DoorRefusal =>
            !_host.HasSteelBeamDoor ? NoDoorText
            : _request.HasValue ? WaitingText
            : _host.OtherRequestWaiting ? OtherRequestText
            : !_host.HasDrawing ? NoDrawingText
            : null;

        public bool IsWaiting => _request.HasValue;

        /// <summary>AutoCAD is writing the beam of the page.</summary>
        internal bool IsWriting => _request.HasValue && IsWrite && IsEditing;

        /// <summary>«Actualizar»: the beam of the page in the place of the one opened.</summary>
        public void UpdateDrawing()
        {
            if (CanUpdate) Write(new SteelBeamWriteRequest(0, default, _beam, OpenedRackId, Array.Empty<SteelBeamViewKind>()), SteelBeamOperation.Update);
        }

        /// <summary>«Insertar»: the views chosen, of a new beam or added to the one opened, whose other views are redrawn with them.</summary>
        public void Insert()
        {
            if (CanInsert) Write(new SteelBeamWriteRequest(0, default, _beam, OpenedRackId, ChosenViews) { ByTwoPoints = !IsEditing && IsByTwoPoints }, SteelBeamOperation.Insert);
        }

        private void Write(SteelBeamWriteRequest request, SteelBeamOperation operation)
        {
            var refusal = _host.RequestSteelBeamWrite(request, operation);
            if (refusal != null) Say(refusal, failed: true);
        }

        /// <summary>«Copiar como nueva»: the page lets the beam go and keeps what it shows as a new one, not written; the drawing does not change.</summary>
        public void StopEditing()
        {
            if (!IsEditing || !CanLetGo) return;
            var name = OpenedName;
            LetGo();

            // It is another beam: RackCad gives it the next name of the drawing, unless it is written.
            SteelBeam Unnamed(SteelBeam beam) => beam.Name == name ? beam with { Name = string.Empty } : beam;
            SettlePast(Unnamed, onlyTheOneShown: true);
            Show(Unnamed(_beam));
            Say(string.Empty, failed: false);
        }

        /// <summary>While a request waits, its answer is about the page as it was sent: the beam is not let go nor changed for another one.</summary>
        public bool CanLetGo => !_request.HasValue;

        private void LetGo()
        {
            _opened = null;
            _clean = null;
            _isBeamStale = false;
            ViewsChanged();
            RaiseDoor();
        }

        /// <summary>Some drawing was closed. If it was the one of the beam opened, the page keeps what it shows, as a new one; «Deshacer» does not go back to it either.</summary>
        internal void DrawingsClosed(Func<SessionId, bool> isAlive)
        {
            for (var at = 0; at < _past.Count; at++)
                if (_past[at].Opened is OpenedSteelBeam before && !isAlive(before.Session)) _past[at] = _past[at] with { Opened = null, Clean = null };
            if (_templatesSession is SessionId read && !isAlive(read)) TakeTemplates(null, null);
            if (!IsEditing || isAlive(_opened.Session)) return;
            LetGo();
            Say("Se cerró el dibujo de la viga que estaba abierta: la página sigue con ella, como una nueva.", failed: false);
        }

        // ------------------------------------------------------------------ what the window tells the page

        /// <summary>The answer of the last read of a beam, for RACKEDITAR; null while it waits.</summary>
        internal SteelBeamRead LastRead => _lastRead;

        internal string WaitingText => _operation switch
        {
            SteelBeamOperation.Insert => _taken ? SteelBeamDoorTexts.InsertTaken : SteelBeamDoorTexts.InsertWaiting,
            SteelBeamOperation.Update or SteelBeamOperation.Template => _taken ? SteelBeamDoorTexts.UpdateTaken : SteelBeamDoorTexts.UpdateWaiting,
            _ => SteelBeamDoorTexts.Reading,
        };

        private bool IsWrite => _operation is SteelBeamOperation.Insert or SteelBeamOperation.Update or SteelBeamOperation.Template;

        /// <summary>What is said when the request stops waiting («Dejar de esperar») or its drawing is closed.</summary>
        internal string StoppedText(bool drawingClosed) => drawingClosed ? SteelBeamDoorTexts.DrawingClosed : IsWrite ? SteelBeamDoorTexts.WriteStopped : SteelBeamDoorTexts.ReadStopped;

        internal void RequestWaiting(long requestId, SteelBeamOperation operation, SteelBeamWriteRequest write = null)
        {
            if (_catalog == null) ReadCatalog(); // «Editar aquí» of the list, before the page was ever shown
            _request = requestId;
            _operation = operation;
            _taken = false;
            _sent = _beam;
            (_sentAction, _sentTemplate) = (write?.TemplateAction ?? SteelBeamTemplateAction.None, write?.Template);
            if (operation == SteelBeamOperation.Read) _lastRead = null;
            if (operation != SteelBeamOperation.Templates) Say(string.Empty, failed: false); // the templates are read without a word
            else RaiseDoor();
        }

        internal void RequestTaken(long requestId)
        {
            if (_request != requestId) return;
            _taken = true;
            RaiseDoor();
        }

        internal void RequestStopped(string text)
        {
            _request = null;
            if (text == null && _operation == SteelBeamOperation.Templates) RaiseDoor(); // what the page had to say stays
            else Say(text, failed: false);
        }

        /// <summary>The read answered: the beam opens in the page, or the page says why not; the templates of the drawing stay for its list.</summary>
        internal void ReadAnswered(SteelBeamRead read, SessionId session)
        {
            if (read == null || _request != read.RequestId || IsWrite) return;
            var isTemplates = _operation == SteelBeamOperation.Templates;
            _request = null;
            if (read.Templates != null) TakeTemplates(read.Templates, session);
            if (isTemplates)
            {
                if (read.Reason != null) Say(read.Reason, failed: true);
                else RaiseDoor();
                return;
            }

            _lastRead = read;
            if (read.Opens && HasBeam && !Equals(_beam, _sent))
            {
                _lastRead = SteelBeamRead.Refused(read.RequestId, read.RackId, read.Name, SteelBeamDoorTexts.ChangedWhileReading);
                Say(SteelBeamDoorTexts.ChangedWhileReading, failed: true);
                return;
            }

            if (read.Opens && _catalog != null)
            {
                // Read again: when it is the same one there is nothing to change, and what «Deshacer» has of other beams stays in any case.
                var isAgain = IsOpened(session, read.RackId);
                _opened = new OpenedSteelBeam(read.RackId, session, read.Name);
                _isBeamStale = false;
                if (!isAgain) Load(read.Beam);
                else if (!Equals(read.Beam, _clean)) LoadAgain(read.Beam);
                Say(string.Empty, failed: false);
                return;
            }

            if (IsOpened(session, read.RackId)) LetGoIfGone(read.Reason);
            Say(read.Reason ?? CatalogNotice, failed: true);
        }

        // The one opened is no longer a beam of the drawing: what the page shows stays, as a new one.
        private void LetGoIfGone(string reason)
        {
            if (reason == SteelBeamDoorTexts.Gone || reason == SteelBeamDoorTexts.NotABeam) LetGo();
        }

        /// <summary>
        /// The write answered. Written: the beam of the drawing is the one that was sent, with what it has there (its name, its length between two points, the template it follows),
        /// and it is the one opened; what was changed meanwhile is still to write. Not written: the page keeps its changes and says why.
        /// </summary>
        internal void WriteAnswered(SteelBeamWritten answer, SessionId session)
        {
            if (answer == null || _request != answer.RequestId || !IsWrite) return;
            _request = null;
            if (answer.Written)
            {
                if (answer.Templates != null) TakeTemplates(answer.Templates, session);
                if (answer.Beam != null)
                {
                    _opened = new OpenedSteelBeam(answer.RackId, session, answer.Beam.Name);
                    _isBeamStale = false;
                    var changed = !Equals(_beam, _sent);
                    _clean = answer.Beam;
                    // What the drawing gave it is not a change to undo.
                    SettlePast(beam => beam with { Name = beam.Name == _sent.Name ? answer.Beam.Name : beam.Name, Length = beam.Length == _sent.Length ? answer.Beam.Length : beam.Length }, onlyTheOneShown: true);
                    // What was changed while it was written stays, over what the drawing has.
                    Show(changed ? _beam with { Name = _beam.Name == _sent.Name ? answer.Beam.Name : _beam.Name, Length = _beam.Length == _sent.Length ? answer.Beam.Length : _beam.Length } : answer.Beam);
                }
                else TemplateWritten();

                TemplateReachedPast(session);
                if (_operation == SteelBeamOperation.Insert) CloseViews();
            }
            else
            {
                if (IsEditing) LetGoIfGone(answer.Message);
                _areTemplatesStale |= answer.Message == SteelBeamDoorTexts.TemplateGone;
            }

            Say(answer.Message, answer.Failed);
        }

        internal void HostChanged()
        {
            if (!_request.HasValue && _templatesSession is SessionId session && !_host.IsPresented(session)) TakeTemplates(null, null); // those of another drawing
            RaiseDoor();
        }

        /// <summary>
        /// Shown: the catalog is read again, failing closed as «Perfil estructural» does; the page keeps what it had. Without the templates of the drawing presented, it asks for them.
        /// </summary>
        public void Shown()
        {
            ReadCatalog();
            RaiseDoor();
            if (CanReread) Reread(quiet: true);
            else ReadTemplates();
        }

        /// <summary>Something that is not the page changed the drawing since the beam opened, or the templates, were read: a «U», another command.</summary>
        public bool IsStale => _areTemplatesStale || _isBeamStale;

        /// <summary>There is something to read again: a beam with changes to write is not, or they would be lost.</summary>
        public bool CanReread => _areTemplatesStale || (_isBeamStale && !IsDirty);

        public string StaleText => _isBeamStale && IsDirty ? "El dibujo cambió desde que se leyó esta viga, que tiene cambios sin escribir: «Actualizar» la escribe como se ve aquí." : "El dibujo cambió desde que se leyó esta página.";

        internal void DrawingChanged(SessionId session)
        {
            _areTemplatesStale |= _templatesSession == session;
            _isBeamStale |= _opened?.Session == session;
            for (var at = 0; at < _past.Count; at++)
                if (_past[at].Opened?.Session == session) _past[at] = _past[at] with { IsStale = true };
            RaiseDoor();
        }

        /// <summary>«Volver a leer del dibujo»: the beam opened, when the page has nothing to write of it, with the templates; or only these.</summary>
        public void Reread() => Reread(quiet: false);

        private void Reread(bool quiet)
        {
            var refusal = DoorRefusal ?? (IsEditing && !IsDirty && _host.IsPresented(_opened.Session) ? _host.RequestSteelBeam(OpenedRackId) : _host.RequestSteelBeamTemplates());
            if (refusal != null && !quiet) Say(refusal, failed: true);
        }

        /// <summary>Asks for the templates of the drawing presented, unless they are there.</summary>
        internal void ReadTemplates()
        {
            if (HasBeam && _templatesSession == null && DoorRefusal == null) _host.RequestSteelBeamTemplates();
        }

        /// <summary>The page «Plantillas de dibujo» read them.</summary>
        internal void TemplatesRead(IReadOnlyList<SteelBeamTemplateEntry> templates, SessionId session) => TakeTemplates(templates, session);

        public void GoHome() => _host.GoHome();

        /// <summary>«Guardar en biblioteca…».</summary>
        public void SaveToLibrary()
        {
            if (CanSaveToLibrary) _host.SaveSteelBeamToLibrary();
        }

        public bool CanSaveToLibrary => LibraryRefusal() == null;

        /// <summary>Why the beam cannot be saved in the library now; null when it can.</summary>
        internal string LibraryRefusal() => IsValid ? null : FixFirstText;

        /// <summary>Runs a gesture of the view; a failure is said by the window and the page keeps working.</summary>
        public void Contained(Action interaction)
        {
            try
            {
                interaction?.Invoke();
            }
            catch (Exception ex)
            {
                _host.ShowError(ex);
            }
        }

        // ------------------------------------------------------------------ what the page says

        public string StatusText => _request.HasValue && _operation != SteelBeamOperation.Templates ? WaitingText : _status;

        public bool HasStatus => StatusText.Length > 0;

        public bool StatusFailed => _statusFailed && StatusText == _status;

        private void Say(string text, bool failed)
        {
            _status = (text ?? string.Empty).Trim();
            _statusFailed = failed && _status.Length > 0;
            RaiseDoor();
        }

        private static readonly string[] DoorProperties =
        {
            nameof(HasUnread), nameof(IsEditing), nameof(OpenedRackId), nameof(OpenedName), nameof(IsDirty), nameof(StateText), nameof(CanUpdate), nameof(UpdateTip), nameof(CanInsert), nameof(InsertReason), nameof(IsWaiting),
            nameof(CanLetGo), nameof(CanUndo), nameof(CanSaveToLibrary), nameof(StatusText), nameof(HasStatus), nameof(StatusFailed), nameof(TemplateStateText), nameof(IsOffTemplate), nameof(CanWriteTemplate),
            nameof(CanSaveTemplate), nameof(CanChangeTemplate), nameof(IsStale), nameof(CanReread), nameof(StaleText), nameof(UpdateTemplateText), nameof(TemplateTip), nameof(CanConfirmTemplate),
        };

        private void RaiseDoor()
        {
            foreach (var name in DoorProperties) OnPropertyChanged(name);
        }
    }
}
