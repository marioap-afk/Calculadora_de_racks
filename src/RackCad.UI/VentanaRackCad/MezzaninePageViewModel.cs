using System;
using System.Collections.Generic;
using RackCad.Application.Bom;
using RackCad.Application.Systems.Mezzanine;
using RackCad.Application.VentanaRackCad;
using RackCad.Application.Workspace;
using RackCad.Domain.Systems.Mezzanine;

namespace RackCad.UI.VentanaRackCad
{
    /// <summary>
    /// I-78 (Lote 5): what the page «Mezzanine» needs of the window: whether there is a door and a drawing, whether another request waits, its own
    /// requests (each answers a refusal, or null when it waits), going back to «Nuevo» and showing a failure.
    /// </summary>
    internal interface IMezzaninePageHost
    {
        bool HasMezzanineDoor { get; }

        bool HasDrawing { get; }

        bool OtherRequestWaiting { get; }

        /// <summary>Whether that drawing is the one the window presents: only there it is written.</summary>
        bool IsPresented(SessionId session);

        /// <summary>The write of a mezzanine: a new one with no <paramref name="rackId"/>.</summary>
        string RequestMezzanineWrite(MezzanineRack rack, string rackId, IReadOnlyList<MezzanineViewKey> insert, bool onlyMissing = false); // I-90: «Solo las que faltan»

        /// <summary>The read of the levels of the drawing.</summary>
        string RequestMezzanineLevels();

        void GoHome();

        void ShowError(Exception exception);
    }

    /// <summary>What the one request of the page waits for.</summary>
    internal enum MezzanineOperation
    {
        /// <summary>The read of a mezzanine, with the levels of its drawing.</summary>
        Read,

        /// <summary>The read of the levels alone.</summary>
        Levels,

        Insert,
        Update,
    }

    /// <summary>
    /// I-78 (Lote 5, ADR-0077): «Nuevo › Mezzanine», the page of the window that describes a modular mezzanine. This part is what it asks AutoCAD and what it
    /// answers: «Insertar vista…» hands the mezzanine and the views chosen to RACKMEZZANINEINSERTAR, «Actualizar» to RACKMEZZANINEAPLICAR, and a mezzanine
    /// of the drawing opens in the page through RACKMEZZANINEABRIR. Once inserted, a new one is the one opened. The other parts are the mezzanine itself.
    /// </summary>
    public sealed partial class MezzaninePageViewModel : ObservableObject
    {
        public const string IntroText =
            "Un mezzanine de racks: líneas de cabeceras con largueros, y líneas de postes, con sus pasillos y sus pisos. Las medidas van en pulgadas.";

        public const string NoDoorText = "Aquí no se puede escribir el dibujo.";

        public const string NoDrawingText = "Abre o crea un dibujo para insertar el mezzanine.";

        public const string FixFirstText = "Corrige lo marcado en rojo y los errores para poder dibujar el mezzanine.";

        public const string NotInsertedText = "Primero inserta el mezzanine con «Insertar vista…».";

        public const string OtherRequestText = "La ventana espera otra respuesta de AutoCAD: cuando termine, vuelve a intentarlo.";

        private readonly IMezzaninePageHost _host;

        private long? _request;
        private MezzanineOperation _operation;
        private bool _taken;
        private MezzanineRack _sent;

        private OpenedMezzanine _opened;
        private MezzanineDesignRead _lastRead;
        private string _status = string.Empty;
        private bool _statusFailed;

        // ------------------------------------------------------------------ the mezzanine of the drawing opened in the page

        /// <summary>Which mezzanine of which drawing is the one opened.</summary>
        private sealed record OpenedMezzanine(string RackId, SessionId Session, string Name);

        /// <summary>A mezzanine of the drawing is opened in the page.</summary>
        public bool IsEditing => _opened != null;

        public string OpenedRackId => _opened?.RackId;

        public string OpenedName => _opened?.Name;

        internal SessionId? OpenedSession => _opened?.Session;

        /// <summary>Whether that rack of that drawing is the one opened.</summary>
        internal bool IsOpened(SessionId session, string rackId) => _opened != null && _opened.Session == session && string.Equals(_opened.RackId, rackId, StringComparison.OrdinalIgnoreCase);

        /// <summary>The page, or the cabecera open in it, changed since it was loaded or written; going back with «Deshacer» to what it had is no change.</summary>
        public bool IsDirty => !ReferenceEquals(_rack, _clean) || _cabecera?.IsDirty == true;

        /// <summary>What the page has, in a few words.</summary>
        public string StateText => !IsEditing ? "Sin insertar" : IsDirty ? "Del dibujo, con cambios sin escribir" : "Del dibujo";

        /// <summary>
        /// Why a mezzanine of the drawing does not open in the page now, or null: a request waits, or the page has changes not written. Opening the same
        /// one again with no change only reads it again.
        /// </summary>
        internal string OpenRefusal() => _request.HasValue ? WaitingText : IsDirty ? MezzanineDoorRules.UnwrittenText(IsEditing ? OpenedName ?? string.Empty : null) : null;

        /// <summary>The BOM of the mezzanine as the page has it, or why there is none.</summary>
        internal BomBuildResult DraftBom() => IsValid ? BomBuildResult.Success(MezzanineBom.Build(Assembly)) : BomBuildResult.UnreadablePayload(OpenedRackId, OpenedName, FixFirstText);

        // ------------------------------------------------------------------ «Actualizar» and «Insertar vista…»

        public bool CanUpdate => UpdateRefusal == null;

        /// <summary>What «Actualizar» does, or why it is off.</summary>
        public string UpdateTip => UpdateRefusal ?? "Vuelve a dibujar en su lugar todas las vistas de este mezzanine que ya están en el dibujo.";

        private string UpdateRefusal => !IsEditing ? NotInsertedText : WriteRefusal;

        public bool CanInsert => InsertRefusal == null;

        public string InsertReason => InsertRefusal ?? string.Empty;

        private string InsertRefusal => WriteRefusal ?? (ChosenViews.Count == 0 ? MezzanineDoorRules.NoViewsText : null);

        private string WriteRefusal =>
            !_host.HasMezzanineDoor ? NoDoorText
            : _request.HasValue ? WaitingText
            : !IsValid ? FixFirstText
            : _host.OtherRequestWaiting ? OtherRequestText
            : !_host.HasDrawing ? NoDrawingText
            : IsEditing && !_host.IsPresented(_opened.Session) ? MezzanineDoorRules.OtherDrawingOfText(OpenedName)
            : null;

        public bool IsWaiting => _request.HasValue;

        /// <summary>AutoCAD is writing the mezzanine of the page.</summary>
        internal bool IsWriting => _request.HasValue && IsWrite;

        /// <summary>«Actualizar»: the mezzanine of the page in the place of the one opened.</summary>
        public void UpdateDrawing()
        {
            if (CanUpdate) Write(Array.Empty<MezzanineViewKey>());
        }

        /// <summary>«Insertar»: the views chosen, of a new mezzanine or added to the one opened, whose other views are redrawn with them.</summary>
        public void Insert()
        {
            if (CanInsert) Write(ChosenViews);
        }

        private void Write(IReadOnlyList<MezzanineViewKey> insert)
        {
            var refusal = _host.RequestMezzanineWrite(_rack, OpenedRackId, insert, insert.Count > 0 && OnlyMissing);
            if (refusal != null) Say(refusal, failed: true);
        }

        /// <summary>«Dejar de editarlo»: the page lets the mezzanine go and keeps what it shows as a new one, not written; the drawing does not change.</summary>
        public void StopEditing()
        {
            if (!IsEditing || !CanLetGo) return;
            LetGo();
            Say(string.Empty, failed: false);
        }

        /// <summary>While a request waits, its answer is about the page as it was sent: the mezzanine is not let go nor taken back to the example.</summary>
        public bool CanLetGo => !_request.HasValue;

        private void LetGo()
        {
            _opened = null;
            _clean = null;
            TakeDrawn(null); // I-90: a new one has nothing in the drawing
            RaiseDoor();
        }

        /// <summary>Some drawing was closed. If it was the one of the mezzanine opened, the page keeps what it shows, as a new one; «Deshacer» does not go back to it either.</summary>
        internal void DrawingsClosed(Func<SessionId, bool> isAlive)
        {
            for (var at = 0; at < _past.Count; at++)
                if (_past[at].Opened is OpenedMezzanine before && !isAlive(before.Session)) _past[at] = _past[at] with { Opened = null, Clean = null };
            if (!IsEditing || isAlive(_opened.Session)) return;
            LetGo();
            Say("Se cerró el dibujo del mezzanine que estaba abierto: la página sigue con él, como uno nuevo.", failed: false);
        }

        /// <summary>«Leer el dibujo»: the levels a type of front can take from the drawing presented.</summary>
        internal void ReadLevels()
        {
            var refusal = !_host.HasMezzanineDoor ? NoDoorText : _request.HasValue ? WaitingText : _host.OtherRequestWaiting ? OtherRequestText
                : !_host.HasDrawing ? NoDrawingText : _host.RequestMezzanineLevels();
            if (refusal != null) Say(refusal, failed: true);
        }

        // ------------------------------------------------------------------ what the window tells the page

        /// <summary>The answer of the last read of a mezzanine, for RACKEDITAR; null while it waits.</summary>
        internal MezzanineDesignRead LastRead => _lastRead;

        internal string WaitingText => _operation switch
        {
            MezzanineOperation.Insert => _taken ? MezzanineDoorRules.InsertTakenText : MezzanineDoorRules.InsertWaitingText,
            MezzanineOperation.Update => _taken ? MezzanineDoorRules.UpdateTakenText : MezzanineDoorRules.UpdateWaitingText,
            _ => MezzanineDoorRules.ReadingText,
        };

        private bool IsWrite => _operation == MezzanineOperation.Insert || _operation == MezzanineOperation.Update;

        /// <summary>What is said when the request stops waiting («Dejar de esperar») or its drawing is closed.</summary>
        internal string StoppedText(bool drawingClosed) =>
            drawingClosed ? MezzanineDoorRules.DrawingClosedText : IsWrite ? MezzanineDoorRules.WriteStoppedText : MezzanineDoorRules.ReadStoppedText;

        internal void RequestWaiting(long requestId, MezzanineOperation operation)
        {
            _request = requestId;
            _operation = operation;
            _taken = false;
            _sent = _rack;
            if (operation == MezzanineOperation.Read) _lastRead = null;
            Say(string.Empty, failed: false);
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
            Say(text, failed: false);
        }

        /// <summary>The read answered: the mezzanine opens in the page, or the page says why not; the levels of the drawing stay for its types of front.</summary>
        internal void ReadAnswered(MezzanineDesignRead read, SessionId session)
        {
            if (read == null || _request != read.RequestId || IsWrite) return;
            var isLevels = _operation == MezzanineOperation.Levels;
            _request = null;
            if (!isLevels) _lastRead = read;
            if (read.Opens && !ReferenceEquals(_rack, _sent))
            {
                _lastRead = MezzanineDesignRead.Refused(read.RequestId, read.RackId, read.Name, MezzanineDoorRules.ChangedWhileReadingText);
                Say(MezzanineDoorRules.ChangedWhileReadingText, failed: true);
                return;
            }

            if (read.Opens)
            {
                _opened = new OpenedMezzanine(read.RackId, session, read.Name);
                Load(read.Rack);
                TakeDrawn(read.Drawn); // I-90 (V10)
            }
            else if (read.Reason != null)
            {
                if (IsOpened(session, read.RackId)) LetGoIfGone(read.Reason);
                Say(read.Reason, failed: true);
                return;
            }

            TakeSources(read.Sources, session);
            var followed = Follow();
            Say(followed.Length > 0 ? followed : !isLevels ? string.Empty
                : _sources.Count == 0 ? "El dibujo no tiene Selectivos ni plantillas de frente con niveles."
                : "Ya puedes elegir en «Niveles tomados de» " + (_sources.Count == 1 ? "lo que tiene el dibujo." : "entre " + _sources.Count + " frentes y plantillas del dibujo."), failed: false);
        }

        // The one opened is no longer a mezzanine of the drawing: what the page shows stays, as a new one.
        private void LetGoIfGone(string reason)
        {
            if (reason == MezzanineDoorRules.GoneText || reason == MezzanineDoorRules.NotAMezzanineText) LetGo();
        }

        /// <summary>
        /// The write answered. Written: the mezzanine of the drawing is the one that was sent, with its name there, and it is the one opened; what was changed
        /// meanwhile is still to write. Not written: the page keeps its changes and says why.
        /// </summary>
        internal void WriteAnswered(MezzanineWritten answer, SessionId session)
        {
            if (answer == null || _request != answer.RequestId || !IsWrite) return;
            _request = null;
            if (answer.Written)
            {
                _opened = new OpenedMezzanine(answer.RackId, session, answer.RackName);
                Written(_sent, answer.RackName);
                TakeDrawn(answer.Drawn); // I-90 (V10)
                if (_operation == MezzanineOperation.Insert) CloseViews();
            }
            else if (IsEditing) LetGoIfGone(answer.Message);

            Say(answer.Message, answer.Failed);
        }

        internal void HostChanged()
        {
            if (!_request.HasValue && _sourcesSession is SessionId session && !_host.IsPresented(session)) TakeSources(Array.Empty<MezzanineLevelSet>(), null);
            RaiseDoor();
        }

        /// <summary>Shown: the page keeps what it had, read with the catalog as it is now, and says again what can be asked.</summary>
        public void Shown()
        {
            if (ReadCatalog())
            {
                _shape = _sideShape = null;
                Show(_rack);
            }
            else RaiseDoor();
        }

        public void GoHome() => _host.GoHome();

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

        public string StatusText => _request.HasValue ? WaitingText : _status;

        public bool HasStatus => StatusText.Length > 0;

        public bool StatusFailed => !_request.HasValue && _statusFailed;

        private void Say(string text, bool failed)
        {
            _status = (text ?? string.Empty).Trim();
            _statusFailed = failed && _status.Length > 0;
            RaiseDoor();
        }

        private static readonly string[] DoorProperties =
        {
            nameof(IsEditing), nameof(OpenedRackId), nameof(OpenedName), nameof(IsDirty), nameof(StateText), nameof(CanUpdate), nameof(UpdateTip), nameof(CanInsert),
            nameof(InsertReason), nameof(IsWaiting), nameof(CanLetGo), nameof(CanUndo), nameof(StatusText), nameof(HasStatus), nameof(StatusFailed),
        };

        private void RaiseDoor()
        {
            foreach (var name in DoorProperties) OnPropertyChanged(name);
        }
    }
}
