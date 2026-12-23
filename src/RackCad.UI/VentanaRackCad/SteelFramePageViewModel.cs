using System;
using System.Collections.Generic;
using System.Linq;
using RackCad.Application.Bom;
using RackCad.Application.StructuralSections;
using RackCad.Application.Systems.SteelBeams;
using RackCad.Application.Systems.SteelColumns;
using RackCad.Application.Systems.SteelFrames;
using RackCad.Application.VentanaRackCad;
using RackCad.Application.Workspace;
using RackCad.Domain.Systems.SteelBeams;
using RackCad.Domain.Systems.SteelColumns;
using RackCad.Domain.Systems.SteelFrames;

namespace RackCad.UI.VentanaRackCad
{
    /// <summary>
    /// I-88: what the page «Marco rígido» needs of the window: whether there is a door and a drawing, whether another request waits, its own requests (each answers a refusal, or null when
    /// it waits), the library, going back to «Nuevo» and showing a failure.
    /// </summary>
    internal interface ISteelFramePageHost
    {
        bool HasSteelFrameDoor { get; }

        bool HasDrawing { get; }

        bool OtherRequestWaiting { get; }

        /// <summary>Whether that drawing is the one the window presents: only there it is written.</summary>
        bool IsPresented(SessionId session);

        /// <summary>A write; the window puts its number and its drawing.</summary>
        string RequestSteelFrameWrite(SteelFrameWriteRequest request, SteelFrameOperation operation);

        /// <summary>The read of the templates of the drawing.</summary>
        string RequestSteelFrameTemplates();

        /// <summary>The read of a frame of the drawing, with its templates.</summary>
        string RequestSteelFrame(string rackId);

        /// <summary>«Guardar en biblioteca…»: the page of the library, with this frame.</summary>
        void SaveSteelFrameToLibrary();

        void GoHome();

        void ShowError(Exception exception);
    }

    /// <summary>What the one request of the page waits for.</summary>
    internal enum SteelFrameOperation
    {
        /// <summary>The read of a frame, with the templates of its drawing.</summary>
        Read,

        /// <summary>The read of the templates alone.</summary>
        Templates,

        Insert,
        Update,

        /// <summary>The write of a template, with the frames that follow it.</summary>
        Template,
    }

    /// <summary>
    /// I-88 (ADR-0087): «Nuevo › Marco rígido», the page of the window that describes a rigid frame. This part is what it asks AutoCAD and what it answers, with the rules of the page
    /// «Mezzanine»: «Insertar vista…» hands the frame and its views to RACKMARCOINSERTAR, «Actualizar» and the templates to RACKMARCOAPLICAR, and a frame of the drawing opens in the
    /// page through RACKMARCOABRIR. Once inserted, a new one is the one opened. The other parts are the frame itself, its tabs and its templates.
    /// </summary>
    public sealed partial class SteelFramePageViewModel : ObservableObject
    {
        public const string IntroText = "Dos columnas y una viga, como las hiciste en «Columna» y en «Viga». Aquí das el claro y la altura; RackCad saca el largo de la viga y el alto de las columnas, y revisa que sus uniones coincidan. Las medidas van en pulgadas; se pueden escribir como fracción: «5/32».";

        public const string NoDoorText = "Aquí no se puede escribir el dibujo.";

        public const string NoDrawingText = "Abre o crea un dibujo para insertar el marco.";

        public const string FixFirstText = "Corrige lo marcado en rojo y los errores para poder dibujar el marco.";

        public const string NotInsertedText = "Primero inserta el marco con «Insertar vista…».";

        public const string OtherRequestText = "La ventana espera otra respuesta de AutoCAD: cuando termine, vuelve a intentarlo.";

        private readonly ISteelFramePageHost _host;

        private long? _request;
        private SteelFrameOperation _operation;
        private bool _taken;
        private SteelFrame _sent;
        private SteelFrameTemplate _sentTemplate;
        private SteelFrameTemplateAction _sentAction;

        private OpenedSteelFrame _opened;
        private SteelFrameRead _lastRead;
        private string _status = string.Empty;
        private bool _statusFailed;
        private bool _areTemplatesStale; // the drawing changed since they were read
        private bool _isFrameStale; // and since the frame opened was

        // ------------------------------------------------------------------ the frame of the drawing opened in the page

        /// <summary>Which frame of which drawing is the one opened.</summary>
        private sealed record OpenedSteelFrame(string RackId, SessionId Session, string Name);

        /// <summary>A frame of the drawing is opened in the page.</summary>
        public bool IsEditing => _opened != null;

        public string OpenedRackId => _opened?.RackId;

        public string OpenedName => _opened?.Name;

        internal SessionId? OpenedSession => _opened?.Session;

        internal bool IsOpened(SessionId session, string rackId) => _opened != null && _opened.Session == session && string.Equals(_opened.RackId, rackId, StringComparison.OrdinalIgnoreCase);

        /// <summary>The page changed since it was loaded or written; going back to what it had is no change.</summary>
        public bool IsDirty => HasFrame && !Equals(_frame, _clean);

        /// <summary>What the page has, in a few words.</summary>
        public string StateText => !IsEditing ? "Sin insertar" : IsDirty ? "Del dibujo, con cambios sin escribir" : "Del dibujo";

        /// <summary>Why another frame does not open in the page now, or null: a request waits, or the page has changes not written.</summary>
        internal string OpenRefusal() => _request.HasValue ? WaitingText : IsDirty ? SteelFrameDoorTexts.Unwritten(IsEditing ? OpenedName ?? string.Empty : null) : null;

        /// <summary>The BOM of the frame as the page has it, or why there is none.</summary>
        internal BomBuildResult DraftBom() => IsValid ? BomBuildResult.Success(SteelFrameBom.Build(_frame, _catalog)) : BomBuildResult.UnreadablePayload(OpenedRackId, OpenedName, FixFirstText);

        // ------------------------------------------------------------------ «Actualizar» and «Insertar vista…»

        public bool CanUpdate => UpdateRefusal == null;

        /// <summary>What «Actualizar» does, or why it is off.</summary>
        public string UpdateTip => UpdateRefusal ?? "Vuelve a dibujar en su lugar todas las vistas de este marco que ya están en el dibujo.";

        private string UpdateRefusal => !IsEditing ? NotInsertedText : WriteRefusal;

        public bool CanInsert => InsertRefusal == null;

        public string InsertReason => InsertRefusal ?? string.Empty;

        private string InsertRefusal => WriteRefusal ?? (ChosenViews.Count == 0 ? SteelFrameDoorTexts.NoViews : null);

        private string WriteRefusal => DoorRefusal ?? (!IsValid ? FixFirstText : IsEditing && !_host.IsPresented(_opened.Session) ? SteelFrameDoorTexts.OtherDrawingOf(OpenedName) : null);

        // Why AutoCAD cannot be asked anything now.
        private string DoorRefusal =>
            !_host.HasSteelFrameDoor ? NoDoorText
            : _request.HasValue ? WaitingText
            : _host.OtherRequestWaiting ? OtherRequestText
            : !_host.HasDrawing ? NoDrawingText
            : null;

        public bool IsWaiting => _request.HasValue;

        /// <summary>AutoCAD is writing the frame of the page.</summary>
        internal bool IsWriting => _request.HasValue && IsWrite && IsEditing;

        /// <summary>«Actualizar»: the frame of the page in the place of the one opened.</summary>
        public void UpdateDrawing()
        {
            if (CanUpdate) Write(new SteelFrameWriteRequest(0, default, _frame, OpenedRackId, Array.Empty<SteelColumnViewKind>()), SteelFrameOperation.Update);
        }

        /// <summary>«Insertar»: the views chosen, of a new frame or added to the one opened, whose other views are redrawn with them.</summary>
        public void Insert()
        {
            if (CanInsert) Write(new SteelFrameWriteRequest(0, default, _frame, OpenedRackId, ChosenViews) { ByTwoPoints = !IsEditing && IsByTwoPoints }, SteelFrameOperation.Insert);
        }

        private void Write(SteelFrameWriteRequest request, SteelFrameOperation operation)
        {
            var refusal = _host.RequestSteelFrameWrite(request, operation);
            if (refusal != null) Say(refusal, failed: true);
        }

        /// <summary>«Copiar como nuevo»: the page lets the frame go and keeps what it shows as a new one, not written; the drawing does not change.</summary>
        public void StopEditing()
        {
            if (!IsEditing || !CanLetGo) return;
            var name = OpenedName;
            LetGo();

            // It is another frame: RackCad gives it the next name of the drawing, unless it is written.
            SteelFrame Unnamed(SteelFrame frame) => frame.Name == name ? frame with { Name = string.Empty } : frame;
            SettlePast(Unnamed, onlyTheOneShown: true);
            Show(Unnamed(_frame));
            Say(string.Empty, failed: false);
        }

        /// <summary>While a request waits, its answer is about the page as it was sent: the frame is not let go nor changed for another one.</summary>
        public bool CanLetGo => !_request.HasValue;

        private void LetGo()
        {
            _opened = null;
            _clean = null;
            _isFrameStale = false;
            ViewsChanged();
            RaiseDoor();
        }

        /// <summary>Some drawing was closed. If it was the one of the frame opened, the page keeps what it shows, as a new one; «Deshacer» does not go back to it either.</summary>
        internal void DrawingsClosed(Func<SessionId, bool> isAlive)
        {
            for (var at = 0; at < _past.Count; at++)
                if (_past[at].Opened is OpenedSteelFrame before && !isAlive(before.Session)) _past[at] = _past[at] with { Opened = null, Clean = null };
            if (_templatesSession is SessionId read && !isAlive(read)) TakeTemplates(null, null);
            if (!IsEditing || isAlive(_opened.Session)) return;
            LetGo();
            Say("Se cerró el dibujo del marco que estaba abierto: la página sigue con él, como uno nuevo.", failed: false);
        }

        // ------------------------------------------------------------------ what the window tells the page

        /// <summary>The answer of the last read of a frame, for RACKEDITAR; null while it waits.</summary>
        internal SteelFrameRead LastRead => _lastRead;

        internal string WaitingText => _operation switch
        {
            SteelFrameOperation.Insert => _taken ? SteelFrameDoorTexts.InsertTaken : SteelFrameDoorTexts.InsertWaiting,
            SteelFrameOperation.Update or SteelFrameOperation.Template => _taken ? SteelFrameDoorTexts.UpdateTaken : SteelFrameDoorTexts.UpdateWaiting,
            _ => SteelFrameDoorTexts.Reading,
        };

        private bool IsWrite => _operation is SteelFrameOperation.Insert or SteelFrameOperation.Update or SteelFrameOperation.Template;

        /// <summary>What is said when the request stops waiting («Dejar de esperar») or its drawing is closed.</summary>
        internal string StoppedText(bool drawingClosed) => drawingClosed ? SteelFrameDoorTexts.DrawingClosed : IsWrite ? SteelFrameDoorTexts.WriteStopped : SteelFrameDoorTexts.ReadStopped;

        internal void RequestWaiting(long requestId, SteelFrameOperation operation, SteelFrameWriteRequest write = null)
        {
            if (_catalog == null) ReadCatalog(); // «Editar aquí» of the list, before the page was ever shown
            _request = requestId;
            _operation = operation;
            _taken = false;
            _sent = _frame;
            (_sentAction, _sentTemplate, _sentColumn, _sentBeam) = (write?.TemplateAction ?? SteelFrameTemplateAction.None, write?.Template, write?.ColumnTemplate, write?.BeamTemplate);
            if (operation == SteelFrameOperation.Read) _lastRead = null;
            if (operation != SteelFrameOperation.Templates) Say(string.Empty, failed: false); // the templates are read without a word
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
            if (text != null) (_doneWhenWritten, _applied) = (null, null); // a write that was not started says why itself
            if (text == null && _operation == SteelFrameOperation.Templates) RaiseDoor(); // what the page had to say stays
            else Say(text, failed: false);
        }

        /// <summary>The read answered: the frame opens in the page, or the page says why not; the templates of the drawing stay for its list.</summary>
        internal void ReadAnswered(SteelFrameRead read, SessionId session)
        {
            if (read == null || _request != read.RequestId || IsWrite) return;
            var isTemplates = _operation == SteelFrameOperation.Templates;
            _request = null;
            if (read.Templates != null) TakeTemplates(read.Templates, session, read.Columns, read.Beams);
            if (isTemplates)
            {
                if (read.Reason != null) Say(read.Reason, failed: true);
                else RaiseDoor();
                return;
            }

            _lastRead = read;
            if (read.Opens && HasFrame && !Equals(_frame, _sent))
            {
                _lastRead = SteelFrameRead.Refused(read.RequestId, read.RackId, read.Name, SteelFrameDoorTexts.ChangedWhileReading);
                Say(SteelFrameDoorTexts.ChangedWhileReading, failed: true);
                return;
            }

            if (read.Opens && _catalog != null)
            {
                // Read again: when it is the same one there is nothing to change, and what «Deshacer» has of other frames stays in any case.
                var isAgain = IsOpened(session, read.RackId);
                _opened = new OpenedSteelFrame(read.RackId, session, read.Name);
                _isFrameStale = false;
                if (!isAgain) Load(read.Frame);
                else if (!Equals(read.Frame, _clean)) LoadAgain(read.Frame);
                Say(string.Empty, failed: false);
                return;
            }

            if (IsOpened(session, read.RackId)) LetGoIfGone(read.Reason);
            Say(read.Reason ?? CatalogNotice, failed: true);
        }

        // The one opened is no longer a frame of the drawing: what the page shows stays, as a new one.
        private void LetGoIfGone(string reason)
        {
            if (reason == SteelFrameDoorTexts.Gone || reason == SteelFrameDoorTexts.NotAFrame) LetGo();
        }

        /// <summary>
        /// The write answered. Written: the frame of the drawing is the one that was sent, with what it has there (its name, its span between two points, the template it follows),
        /// and it is the one opened; what was changed meanwhile is still to write. Not written: the page keeps its changes and says why.
        /// </summary>
        internal void WriteAnswered(SteelFrameWritten answer, SessionId session)
        {
            if (answer == null || _request != answer.RequestId || !IsWrite) return;
            _request = null;
            if (answer.Written)
            {
                if (answer.Templates != null) TakeTemplates(answer.Templates, session, answer.Columns, answer.Beams);
                if (answer.Frame != null)
                {
                    _opened = new OpenedSteelFrame(answer.RackId, session, answer.Frame.Name);
                    _isFrameStale = false;
                    var changed = !Equals(_frame, _sent);
                    _clean = answer.Frame;
                    // What the drawing gave it is not a change to undo.
                    SteelFrame Settled(SteelFrame frame) => frame with { Name = frame.Name == _sent.Name ? answer.Frame.Name : frame.Name, Span = frame.Span == _sent.Span && frame.SpanMode == _sent.SpanMode ? answer.Frame.Span : frame.Span };
                    SettlePast(Settled, onlyTheOneShown: true);
                    // What was changed while it was written stays, over what the drawing has.
                    Show(changed ? Settled(_frame) : answer.Frame);
                }
                else if (_sentColumn != null || _sentBeam != null) PiecesWritten();
                else TemplateWritten();

                TemplateReachedPast(session);
                if (_operation == SteelFrameOperation.Insert) CloseViews();
            }
            else
            {
                if (IsEditing) LetGoIfGone(answer.Message);
                _areTemplatesStale |= answer.Message == SteelFrameDoorTexts.TemplateGone;
                if (_doneWhenWritten != null)
                {
                    // The proposal was applied to the page before AutoCAD was asked for its templates; what was undone meanwhile is not in it.
                    var stays = _frame.Content.Equals(_applied?.Content);
                    (_doneWhenWritten, _applied) = (null, null);
                    Say((answer.Message + (stays ? " El cambio quedó solo en este marco." : string.Empty)).Trim(), answer.Failed);
                    return;
                }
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

        /// <summary>Something that is not the page changed the drawing since the frame opened, or the templates, were read: a «U», another command.</summary>
        public bool IsStale => _areTemplatesStale || _isFrameStale;

        /// <summary>There is something to read again: a frame with changes to write is not, or they would be lost.</summary>
        public bool CanReread => _areTemplatesStale || (_isFrameStale && !IsDirty);

        public string StaleText => _isFrameStale && IsDirty ? "El dibujo cambió desde que se leyó este marco, que tiene cambios sin escribir: «Actualizar» lo escribe como se ve aquí." : "El dibujo cambió desde que se leyó esta página.";

        internal void DrawingChanged(SessionId session)
        {
            _areTemplatesStale |= _templatesSession == session;
            _isFrameStale |= _opened?.Session == session;
            for (var at = 0; at < _past.Count; at++)
                if (_past[at].Opened?.Session == session) _past[at] = _past[at] with { IsStale = true };
            RaiseDoor();
        }

        /// <summary>«Volver a leer del dibujo»: the frame opened, when the page has nothing to write of it, with the templates; or only these.</summary>
        public void Reread() => Reread(quiet: false);

        private void Reread(bool quiet)
        {
            var refusal = DoorRefusal ?? (IsEditing && !IsDirty && _host.IsPresented(_opened.Session) ? _host.RequestSteelFrame(OpenedRackId) : _host.RequestSteelFrameTemplates());
            if (refusal != null && !quiet) Say(refusal, failed: true);
        }

        /// <summary>Asks for the templates of the drawing presented, unless they are there.</summary>
        internal void ReadTemplates()
        {
            if (HasFrame && _templatesSession == null && DoorRefusal == null) _host.RequestSteelFrameTemplates();
        }

        /// <summary>The page «Plantillas de dibujo» read them.</summary>
        internal void TemplatesRead(IReadOnlyList<SteelFrameTemplateEntry> templates, SessionId session, IReadOnlyList<SteelColumnTemplateEntry> columns, IReadOnlyList<SteelBeamTemplateEntry> beams) => TakeTemplates(templates, session, columns, beams);

        /// <summary>The page «Viga», or «Columna», wrote one of its templates in the drawing this page read; null for the ones that are the same.</summary>
        internal void PiecesRead(IReadOnlyList<SteelColumnTemplateEntry> columns, IReadOnlyList<SteelBeamTemplateEntry> beams, SessionId session)
        {
            if (_templatesSession == session) TakePieces(columns ?? _columns, beams ?? _beams);
        }

        public void GoHome() => _host.GoHome();

        /// <summary>«Guardar en biblioteca…».</summary>
        public void SaveToLibrary()
        {
            if (CanSaveToLibrary) _host.SaveSteelFrameToLibrary();
        }

        public bool CanSaveToLibrary => LibraryRefusal() == null;

        /// <summary>Why the frame cannot be saved in the library now; null when it can.</summary>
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

        public string StatusText => _request.HasValue && _operation != SteelFrameOperation.Templates ? WaitingText : _status;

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
            nameof(IsEditing), nameof(OpenedRackId), nameof(OpenedName), nameof(IsDirty), nameof(StateText), nameof(CanUpdate), nameof(UpdateTip), nameof(CanInsert), nameof(InsertReason), nameof(IsWaiting),
            nameof(CanLetGo), nameof(CanUndo), nameof(CanSaveToLibrary), nameof(StatusText), nameof(HasStatus), nameof(StatusFailed), nameof(TemplateStateText), nameof(IsOffTemplate), nameof(CanWriteTemplate),
            nameof(CanSaveTemplate), nameof(CanChangeTemplate), nameof(IsStale), nameof(CanReread), nameof(StaleText), nameof(UpdateTemplateText), nameof(TemplateTip), nameof(CanConfirmTemplate),
            nameof(CanUpdatePieceTemplate), nameof(PieceTemplateTip),
        };

        private void RaiseDoor()
        {
            foreach (var name in DoorProperties) OnPropertyChanged(name);
            foreach (var cell in AllCells.Where(cell => cell is MezzanineButtons or MezzanineButton or SteelFrameChoice)) cell.Refresh(); // the ones that ask AutoCAD something are on, or not, with it
        }
    }
}
