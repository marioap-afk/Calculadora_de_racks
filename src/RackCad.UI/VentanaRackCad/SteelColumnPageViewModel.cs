using System;
using System.Collections.Generic;
using System.Linq;
using RackCad.Application.Bom;
using RackCad.Application.StructuralSections;
using RackCad.Application.Systems.SteelColumns;
using RackCad.Application.VentanaRackCad;
using RackCad.Application.Workspace;
using RackCad.Domain.Systems.SteelBeams;
using RackCad.Domain.Systems.SteelColumns;

namespace RackCad.UI.VentanaRackCad
{
    /// <summary>
    /// I-88: what the page «Columna» needs of the window: whether there is a door and a drawing, whether another request waits, its own requests (each answers a refusal, or null when
    /// it waits), the library, going back to «Nuevo» and showing a failure.
    /// </summary>
    internal interface ISteelColumnPageHost
    {
        bool HasSteelColumnDoor { get; }

        bool HasDrawing { get; }

        bool OtherRequestWaiting { get; }

        /// <summary>Whether that drawing is the one the window presents: only there it is written.</summary>
        bool IsPresented(SessionId session);

        /// <summary>A write; the window puts its number and its drawing.</summary>
        string RequestSteelColumnWrite(SteelColumnWriteRequest request, SteelColumnOperation operation);

        /// <summary>The read of the templates of the drawing.</summary>
        string RequestSteelColumnTemplates();

        /// <summary>The read of a column of the drawing, with its templates.</summary>
        string RequestSteelColumn(string rackId);

        /// <summary>«Guardar en biblioteca…»: the page of the library, with this column.</summary>
        void SaveSteelColumnToLibrary();

        void GoHome();

        void ShowError(Exception exception);
    }

    /// <summary>What the one request of the page waits for.</summary>
    internal enum SteelColumnOperation
    {
        /// <summary>The read of a column, with the templates of its drawing.</summary>
        Read,

        /// <summary>The read of the templates alone.</summary>
        Templates,

        Insert,
        Update,

        /// <summary>The write of a template, with the columns that follow it.</summary>
        Template,
    }

    /// <summary>
    /// I-88 (ADR-0086): «Nuevo › Columna», the page of the window that describes a loose steel column. This part is what it asks AutoCAD and what it answers, with the rules of the page
    /// «Mezzanine»: «Insertar vista…» hands the column and its views to RACKCOLUMNAINSERTAR, «Actualizar» and the templates to RACKCOLUMNAAPLICAR, and a column of the drawing opens in the
    /// page through RACKCOLUMNAABRIR. Once inserted, a new one is the one opened. The other parts are the column itself, its tabs and its templates.
    /// </summary>
    public sealed partial class SteelColumnPageViewModel : ObservableObject
    {
        public const string IntroText = "Una columna suelta con un perfil del catálogo AISC: su placa base con sus anclas, cartabones, tapa, lo que recibe a cada viga, atiesadores y troqueles. Las medidas van en pulgadas; se pueden escribir como fracción: «5/32».";

        public const string NoDoorText = "Aquí no se puede escribir el dibujo.";

        public const string NoDrawingText = "Abre o crea un dibujo para insertar la columna.";

        public const string FixFirstText = "Corrige lo marcado en rojo y los errores para poder dibujar la columna.";

        public const string NotInsertedText = "Primero inserta la columna con «Insertar vista…».";

        public const string OtherRequestText = "La ventana espera otra respuesta de AutoCAD: cuando termine, vuelve a intentarlo.";

        private readonly ISteelColumnPageHost _host;

        private long? _request;
        private SteelColumnOperation _operation;
        private bool _taken;
        private SteelColumn _sent;
        private SteelColumnTemplate _sentTemplate;
        private SteelColumnTemplateAction _sentAction;

        private OpenedSteelColumn _opened;
        private SteelColumnRead _lastRead;
        private string _status = string.Empty;
        private bool _statusFailed;
        private bool _areTemplatesStale; // the drawing changed since they were read
        private bool _isColumnStale; // and since the column opened was

        // ------------------------------------------------------------------ the column of the drawing opened in the page

        /// <summary>Which column of which drawing is the one opened.</summary>
        private sealed record OpenedSteelColumn(string RackId, SessionId Session, string Name);

        /// <summary>A column of the drawing is opened in the page.</summary>
        public bool IsEditing => _opened != null;

        public string OpenedRackId => _opened?.RackId;

        public string OpenedName => _opened?.Name;

        internal SessionId? OpenedSession => _opened?.Session;

        internal bool IsOpened(SessionId session, string rackId) => _opened != null && _opened.Session == session && string.Equals(_opened.RackId, rackId, StringComparison.OrdinalIgnoreCase);

        /// <summary>The page changed since it was loaded or written; going back to what it had is no change.</summary>
        public bool IsDirty => HasColumn && !Equals(_column, _clean);

        /// <summary>What the page has, in a few words.</summary>
        public string StateText => !IsEditing ? "Sin insertar" : IsDirty ? "Del dibujo, con cambios sin escribir" : "Del dibujo";

        /// <summary>Why another column does not open in the page now, or null: a request waits, or the page has changes not written.</summary>
        internal string OpenRefusal() => _request.HasValue ? WaitingText : IsDirty ? SteelColumnDoorTexts.Unwritten(IsEditing ? OpenedName ?? string.Empty : null) : null;

        /// <summary>The BOM of the column as the page has it, or why there is none.</summary>
        internal BomBuildResult DraftBom() => IsValid ? BomBuildResult.Success(SteelColumnBom.Build(_column, _catalog)) : BomBuildResult.UnreadablePayload(OpenedRackId, OpenedName, FixFirstText);

        // ------------------------------------------------------------------ «Actualizar» and «Insertar vista…»

        public bool CanUpdate => UpdateRefusal == null;

        /// <summary>What «Actualizar» does, or why it is off.</summary>
        public string UpdateTip => UpdateRefusal ?? "Vuelve a dibujar en su lugar todas las vistas de esta columna que ya están en el dibujo.";

        private string UpdateRefusal => !IsEditing ? NotInsertedText : WriteRefusal;

        public bool CanInsert => InsertRefusal == null;

        public string InsertReason => InsertRefusal ?? string.Empty;

        private string InsertRefusal => WriteRefusal ?? (ChosenViews.Count == 0 ? SteelColumnDoorTexts.NoViews : null);

        private string WriteRefusal => DoorRefusal ?? (!IsValid ? FixFirstText : IsEditing && !_host.IsPresented(_opened.Session) ? SteelColumnDoorTexts.OtherDrawingOf(OpenedName) : null);

        // Why AutoCAD cannot be asked anything now.
        private string DoorRefusal =>
            !_host.HasSteelColumnDoor ? NoDoorText
            : _request.HasValue ? WaitingText
            : _host.OtherRequestWaiting ? OtherRequestText
            : !_host.HasDrawing ? NoDrawingText
            : null;

        public bool IsWaiting => _request.HasValue;

        /// <summary>AutoCAD is writing the column of the page.</summary>
        internal bool IsWriting => _request.HasValue && IsWrite && IsEditing;

        /// <summary>«Actualizar»: the column of the page in the place of the one opened.</summary>
        public void UpdateDrawing()
        {
            if (CanUpdate) Write(new SteelColumnWriteRequest(0, default, _column, OpenedRackId, Array.Empty<SteelColumnViewKind>()), SteelColumnOperation.Update);
        }

        /// <summary>«Insertar»: the views chosen, of a new column or added to the one opened, whose other views are redrawn with them.</summary>
        public void Insert()
        {
            if (CanInsert) Write(new SteelColumnWriteRequest(0, default, _column, OpenedRackId, ChosenViews), SteelColumnOperation.Insert);
        }

        private void Write(SteelColumnWriteRequest request, SteelColumnOperation operation)
        {
            var refusal = _host.RequestSteelColumnWrite(request, operation);
            if (refusal != null) Say(refusal, failed: true);
        }

        /// <summary>«Copiar como nueva»: the page lets the column go and keeps what it shows as a new one, not written; the drawing does not change.</summary>
        public void StopEditing()
        {
            if (!IsEditing || !CanLetGo) return;
            var name = OpenedName;
            LetGo();

            // It is another column: RackCad gives it the next name of the drawing, unless it is written.
            SteelColumn Unnamed(SteelColumn column) => column.Name == name ? column with { Name = string.Empty } : column;
            SettlePast(Unnamed, onlyTheOneShown: true);
            Show(Unnamed(_column));
            Say(string.Empty, failed: false);
        }

        /// <summary>While a request waits, its answer is about the page as it was sent: the column is not let go nor changed for another one.</summary>
        public bool CanLetGo => !_request.HasValue;

        private void LetGo()
        {
            _opened = null;
            _clean = null;
            _isColumnStale = false;
            ViewsChanged();
            RaiseDoor();
        }

        /// <summary>Some drawing was closed. If it was the one of the column opened, the page keeps what it shows, as a new one; «Deshacer» does not go back to it either.</summary>
        internal void DrawingsClosed(Func<SessionId, bool> isAlive)
        {
            for (var at = 0; at < _past.Count; at++)
                if (_past[at].Opened is OpenedSteelColumn before && !isAlive(before.Session)) _past[at] = _past[at] with { Opened = null, Clean = null };
            if (_templatesSession is SessionId read && !isAlive(read)) TakeTemplates(null, null);
            if (!IsEditing || isAlive(_opened.Session)) return;
            LetGo();
            Say("Se cerró el dibujo de la columna que estaba abierta: la página sigue con ella, como una nueva.", failed: false);
        }

        // ------------------------------------------------------------------ what the window tells the page

        /// <summary>The answer of the last read of a column, for RACKEDITAR; null while it waits.</summary>
        internal SteelColumnRead LastRead => _lastRead;

        internal string WaitingText => _operation switch
        {
            SteelColumnOperation.Insert => _taken ? SteelColumnDoorTexts.InsertTaken : SteelColumnDoorTexts.InsertWaiting,
            SteelColumnOperation.Update or SteelColumnOperation.Template => _taken ? SteelColumnDoorTexts.UpdateTaken : SteelColumnDoorTexts.UpdateWaiting,
            _ => SteelColumnDoorTexts.Reading,
        };

        private bool IsWrite => _operation is SteelColumnOperation.Insert or SteelColumnOperation.Update or SteelColumnOperation.Template;

        /// <summary>What is said when the request stops waiting («Dejar de esperar») or its drawing is closed.</summary>
        internal string StoppedText(bool drawingClosed) => drawingClosed ? SteelColumnDoorTexts.DrawingClosed : IsWrite ? SteelColumnDoorTexts.WriteStopped : SteelColumnDoorTexts.ReadStopped;

        internal void RequestWaiting(long requestId, SteelColumnOperation operation, SteelColumnWriteRequest write = null)
        {
            if (_catalog == null) ReadCatalog(); // «Editar aquí» of the list, before the page was ever shown
            _request = requestId;
            _operation = operation;
            _taken = false;
            _sent = _column;
            (_sentAction, _sentTemplate) = (write?.TemplateAction ?? SteelColumnTemplateAction.None, write?.Template);
            if (operation == SteelColumnOperation.Read) _lastRead = null;
            if (operation != SteelColumnOperation.Templates) Say(string.Empty, failed: false); // the templates are read without a word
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
            if (text == null && _operation == SteelColumnOperation.Templates) RaiseDoor(); // what the page had to say stays
            else Say(text, failed: false);
        }

        /// <summary>The read answered: the column opens in the page, or the page says why not; the templates of the drawing stay for its list.</summary>
        internal void ReadAnswered(SteelColumnRead read, SessionId session)
        {
            if (read == null || _request != read.RequestId || IsWrite) return;
            var isTemplates = _operation == SteelColumnOperation.Templates;
            _request = null;
            if (read.Templates != null) TakeTemplates(read.Templates, session, read.Beams);
            if (isTemplates)
            {
                if (read.Reason != null) Say(read.Reason, failed: true);
                else RaiseDoor();
                return;
            }

            _lastRead = read;
            if (read.Opens && HasColumn && !Equals(_column, _sent))
            {
                _lastRead = SteelColumnRead.Refused(read.RequestId, read.RackId, read.Name, SteelColumnDoorTexts.ChangedWhileReading);
                Say(SteelColumnDoorTexts.ChangedWhileReading, failed: true);
                return;
            }

            if (read.Opens && _catalog != null)
            {
                // Read again: when it is the same one there is nothing to change, and what «Deshacer» has of other columns stays in any case.
                var isAgain = IsOpened(session, read.RackId);
                _opened = new OpenedSteelColumn(read.RackId, session, read.Name);
                _isColumnStale = false;
                if (!isAgain) Load(read.Column);
                else if (!Equals(read.Column, _clean)) LoadAgain(read.Column);
                Say(string.Empty, failed: false);
                return;
            }

            if (IsOpened(session, read.RackId)) LetGoIfGone(read.Reason);
            Say(read.Reason ?? CatalogNotice, failed: true);
        }

        // The one opened is no longer a column of the drawing: what the page shows stays, as a new one.
        private void LetGoIfGone(string reason)
        {
            if (reason == SteelColumnDoorTexts.Gone || reason == SteelColumnDoorTexts.NotAColumn) LetGo();
        }

        /// <summary>
        /// The write answered. Written: the column of the drawing is the one that was sent, with what it has there (its name, the template it follows),
        /// and it is the one opened; what was changed meanwhile is still to write. Not written: the page keeps its changes and says why.
        /// </summary>
        internal void WriteAnswered(SteelColumnWritten answer, SessionId session)
        {
            if (answer == null || _request != answer.RequestId || !IsWrite) return;
            _request = null;
            if (answer.Written)
            {
                if (answer.Templates != null) TakeTemplates(answer.Templates, session, answer.Beams);
                if (answer.Column != null)
                {
                    _opened = new OpenedSteelColumn(answer.RackId, session, answer.Column.Name);
                    _isColumnStale = false;
                    var changed = !Equals(_column, _sent);
                    _clean = answer.Column;
                    // What the drawing gave it is not a change to undo.
                    SettlePast(column => column.Name == _sent.Name ? column with { Name = answer.Column.Name } : column, onlyTheOneShown: true);
                    // What was changed while it was written stays, over what the drawing has.
                    Show(!changed ? answer.Column : _column.Name == _sent.Name ? _column with { Name = answer.Column.Name } : _column);
                }
                else TemplateWritten();

                TemplateReachedPast(session);
                if (_operation == SteelColumnOperation.Insert) CloseViews();
            }
            else
            {
                if (IsEditing) LetGoIfGone(answer.Message);
                _areTemplatesStale |= answer.Message == SteelColumnDoorTexts.TemplateGone;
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

        /// <summary>Something that is not the page changed the drawing since the column opened, or the templates, were read: a «U», another command.</summary>
        public bool IsStale => _areTemplatesStale || _isColumnStale;

        /// <summary>There is something to read again: a column with changes to write is not, or they would be lost.</summary>
        public bool CanReread => _areTemplatesStale || (_isColumnStale && !IsDirty);

        public string StaleText => _isColumnStale && IsDirty ? "El dibujo cambió desde que se leyó esta columna, que tiene cambios sin escribir: «Actualizar» la escribe como se ve aquí." : "El dibujo cambió desde que se leyó esta página.";

        internal void DrawingChanged(SessionId session)
        {
            _areTemplatesStale |= _templatesSession == session;
            _isColumnStale |= _opened?.Session == session;
            for (var at = 0; at < _past.Count; at++)
                if (_past[at].Opened?.Session == session) _past[at] = _past[at] with { IsStale = true };
            RaiseDoor();
        }

        /// <summary>«Volver a leer del dibujo»: the column opened, when the page has nothing to write of it, with the templates; or only these.</summary>
        public void Reread() => Reread(quiet: false);

        private void Reread(bool quiet)
        {
            var refusal = DoorRefusal ?? (IsEditing && !IsDirty && _host.IsPresented(_opened.Session) ? _host.RequestSteelColumn(OpenedRackId) : _host.RequestSteelColumnTemplates());
            if (refusal != null && !quiet) Say(refusal, failed: true);
        }

        /// <summary>Asks for the templates of the drawing presented, unless they are there.</summary>
        internal void ReadTemplates()
        {
            if (HasColumn && _templatesSession == null && DoorRefusal == null) _host.RequestSteelColumnTemplates();
        }

        /// <summary>The page «Plantillas de dibujo» read them.</summary>
        internal void TemplatesRead(IReadOnlyList<SteelColumnTemplateEntry> templates, SessionId session, IReadOnlyList<SteelBeamTemplate> beams) => TakeTemplates(templates, session, beams);

        /// <summary>The page «Viga» wrote one of its templates in the drawing this page read.</summary>
        internal void BeamsRead(IReadOnlyList<SteelBeamTemplate> beams, SessionId session)
        {
            if (_templatesSession == session) TakeBeams(beams);
        }

        public void GoHome() => _host.GoHome();

        /// <summary>«Guardar en biblioteca…».</summary>
        public void SaveToLibrary()
        {
            if (CanSaveToLibrary) _host.SaveSteelColumnToLibrary();
        }

        public bool CanSaveToLibrary => LibraryRefusal() == null;

        /// <summary>Why the column cannot be saved in the library now; null when it can.</summary>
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

        public string StatusText => _request.HasValue && _operation != SteelColumnOperation.Templates ? WaitingText : _status;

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
