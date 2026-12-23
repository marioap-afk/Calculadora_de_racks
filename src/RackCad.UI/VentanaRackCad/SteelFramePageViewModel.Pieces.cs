using System;
using System.Collections.Generic;
using System.Linq;
using RackCad.Application.Systems.SteelBeams;
using RackCad.Application.Systems.SteelColumns;
using RackCad.Application.Systems.SteelFrames;
using RackCad.Application.VentanaRackCad;
using RackCad.Domain.Systems.SteelBeams;
using RackCad.Domain.Systems.SteelColumns;
using RackCad.Domain.Systems.SteelFrames;
using static RackCad.UI.VentanaRackCad.SteelColumnPageViewModel;

namespace RackCad.UI.VentanaRackCad
{
    /// <summary>A piece of the frame, as its own page shows it.</summary>
    public enum SteelFramePiece
    {
        ColumnA,
        ColumnB,
        Beam,
    }

    /// <summary>
    /// The pieces of the frame (D-80 and D-81): each one comes whole, from a template of the drawing or made here, and its fields are the ones of the page «Columna» or «Viga», which this page
    /// only hosts. One that comes from a template shows what it has and none of its fields: they are opened with a button.
    /// </summary>
    public sealed partial class SteelFramePageViewModel
    {
        private const string MadeHere = "Sin plantilla: hacerla aquí";

        private IReadOnlyList<SteelColumnTemplateEntry> _columns; // the column templates of the drawing; null while they were not read
        private IReadOnlyList<SteelBeamTemplateEntry> _beams; // and the beam ones
        private IReadOnlyList<SteelBeamTemplate> _beamTemplates;
        private SteelFramePiece? _open; // the one opened with its button, over the tabs
        private (SteelFramePiece Piece, int Loaded, bool IsOpen)? _shown; // which one its page has
        private SteelColumnPageViewModel _columnPage;
        private SteelBeamPageViewModel _beamPage;
        private SteelFramePiece? _naming; // the one that is being saved as a template
        private string _pieceName = string.Empty;

        // What was asked of AutoCAD for the templates of the pieces, and what is said when it is done.
        private SteelColumnTemplate _sentColumn;
        private SteelBeamTemplate _sentBeam;
        private string _doneWhenWritten;

        private void TakePieces(IReadOnlyList<SteelColumnTemplateEntry> columns, IReadOnlyList<SteelBeamTemplateEntry> beams)
        {
            (_columns, _beams) = (columns, beams);
            _beamTemplates = beams?.Select(entry => entry.Template).ToArray();
            if (columns == null && beams == null) (_destination, _newColumn, _newBeam) = (Destination.OnlyHere, null, null); // it was of the templates of another drawing
            Refresh();
        }

        private SteelColumnTemplateEntry EntryOf(SteelFrameSide side) => side.ColumnTemplateId == null ? null : _columns?.FirstOrDefault(entry => SteelColumnTemplates.SameId(entry.Template.Id, side.ColumnTemplateId));

        private SteelBeamTemplateEntry EntryOfBeam() => Content.BeamTemplateId == null ? null : _beams?.FirstOrDefault(entry => SteelBeamTemplates.SameId(entry.Template.Id, Content.BeamTemplateId));

        private static bool IsRightOf(SteelFramePiece piece) => piece == SteelFramePiece.ColumnB;

        private static SteelFramePiece ColumnPieceOf(bool isRight) => isRight ? SteelFramePiece.ColumnB : SteelFramePiece.ColumnA;

        // ------------------------------------------------------------------ the page of a piece, inside this one

        /// <summary>The piece whose page is shown: the one opened with its button, or the one of the tab; null in the other tabs.</summary>
        public SteelFramePiece? PieceShown => !HasFrame ? null : _open ?? _tab switch
        {
            SteelFramePageTab.ColumnA => SteelFramePiece.ColumnA,
            SteelFramePageTab.ColumnB => SteelFramePiece.ColumnB,
            SteelFramePageTab.Beam => SteelFramePiece.Beam,
            _ => null,
        };

        /// <summary>The page of the piece shown: a <see cref="SteelColumnPageViewModel"/> or a <see cref="SteelBeamPageViewModel"/>; null when none is.</summary>
        public ObservableObject PiecePage => PieceShown switch { null => null, SteelFramePiece.Beam => _beamPage, _ => _columnPage };

        public bool HasPiecePage => PiecePage != null;

        /// <summary>A piece was opened with its button: the tabs are not there until the page goes back to the frame.</summary>
        public bool IsPieceOpen => _open != null;

        public bool HasTabs => !IsPieceOpen;

        private bool HasUnreadPiece => PieceShown switch { null => false, SteelFramePiece.Beam => _beamPage?.HasUnread == true, _ => _columnPage?.HasUnread == true };

        internal void OpenPiece(SteelFramePiece piece)
        {
            _open = piece == SteelFramePiece.ColumnB && _isSame ? SteelFramePiece.ColumnA : piece;
            _done = null;
            Refresh();
            RaiseDoor();
        }

        /// <summary>«Volver al marco».</summary>
        public void ClosePiece()
        {
            if (_open == null) return;
            _open = null;
            Refresh();
            RaiseDoor();
        }

        // The page of the piece shown has it as the frame has it now.
        private void ShowPiece()
        {
            if (_isSame && _open == SteelFramePiece.ColumnB) _open = SteelFramePiece.ColumnA;
            if (PieceShown is not { } piece) _shown = null;
            else
            {
                var isOther = _shown != (piece, _loaded, IsPieceOpen);
                _shown = (piece, _loaded, IsPieceOpen);
                if (piece == SteelFramePiece.Beam)
                {
                    if (_beamPage == null)
                    {
                        _beamPage = SteelBeamPageViewModel.ForFrame(() => _catalog, _host.ShowError, beam => ChangeContent(content => SteelFrameEditing.WithOwnBeam(content, beam)));
                        _beamPage.PropertyChanged += (_, e) => PieceSaid(e.PropertyName);
                    }

                    _beamPage.ShowPiece(_parts?.Beam.Beam ?? new SteelBeam { Length = _frame.Span, Content = Content.Beam }, isOther);
                }
                else
                {
                    if (_columnPage == null)
                    {
                        _columnPage = SteelColumnPageViewModel.ForFrame(() => _catalog, _host.ShowError, ColumnChanged);
                        _columnPage.PropertyChanged += (_, e) => PieceSaid(e.PropertyName);
                    }

                    var side = _parts?.SideAt(IsRightOf(piece));
                    _columnPage.TakeFrameBeams(_beamTemplates, Content.Beam.SectionId);
                    _columnPage.ShowPiece(side?.Own ?? new SteelColumn { Height = _frame.Height, Content = Content.SideAt(IsRightOf(piece)).Column }, side?.Arrival, isOther);
                }
            }

            foreach (var name in new[] { nameof(PieceShown), nameof(PiecePage), nameof(HasPiecePage), nameof(IsPieceOpen), nameof(HasTabs), nameof(PieceTitle), nameof(PieceText), nameof(IsPieceChanged), nameof(CanBringPieceBack) })
                OnPropertyChanged(name);
        }

        private void ColumnChanged(SteelColumnContent content)
        {
            var isRight = PieceShown == SteelFramePiece.ColumnB;
            var side = _parts?.SideAt(isRight);
            Change(frame => SteelFrameEditing.With(frame, isRight, _isSame, one => SteelFrameEditing.WithOwnColumn(one, side == null ? content : SteelFrameEditing.Returned(side, content))));
        }

        // A box of the piece that could not be read is one of the frame too.
        private void PieceSaid(string property)
        {
            if (property == nameof(SteelColumnPageViewModel.HasUnread)) RaiseDoor();
        }

        // ------------------------------------------------------------------ the strip over a piece that was opened

        private string PieceTemplateName => _open == SteelFramePiece.Beam ? Content.BeamTemplateName : _open is { } piece ? Content.SideAt(IsRightOf(piece)).ColumnTemplateName : null;

        /// <summary>«Columna A › C-2».</summary>
        public string PieceTitle => _open is not { } piece ? string.Empty
            : (piece == SteelFramePiece.Beam ? "Viga" : _isSame ? "Columna" : "Columna " + Letter(IsRightOf(piece))) + " › " + (PieceTemplateName ?? "hecha aquí");

        /// <summary>The frame changed what the template of that piece has.</summary>
        public bool IsPieceChanged => _open is { } piece && IsChanged(piece);

        private bool IsChanged(SteelFramePiece piece) => piece == SteelFramePiece.Beam ? Content.IsBeamChanged : Content.SideAt(IsRightOf(piece)).IsColumnChanged;

        private bool IsInDrawing(SteelFramePiece piece) => piece == SteelFramePiece.Beam ? EntryOfBeam() != null : EntryOf(Content.SideAt(IsRightOf(piece))) != null;

        // Its template was changed in the drawing after the frame took the piece from it.
        private bool IsBehind(SteelFramePiece piece) => piece == SteelFramePiece.Beam ? SteelFrameEditing.IsBehind(Content, EntryOfBeam()?.Template)
            : SteelFrameEditing.IsBehind(Content.SideAt(IsRightOf(piece)), EntryOf(Content.SideAt(IsRightOf(piece)))?.Template);

        private int UsesOf(SteelFramePiece piece) => piece == SteelFramePiece.Beam ? EntryOfBeam()?.Beams.Count ?? 0 : EntryOf(Content.SideAt(IsRightOf(piece)))?.Columns.Count ?? 0;

        /// <summary>What is changed there, of whom it is.</summary>
        public string PieceText
        {
            get
            {
                if (_open is not { } piece) return string.Empty;
                if (PieceTemplateName == null) return "Solo de este marco.";
                if (IsPieceChanged) return IsBehind(piece) ? "Con cambios solo de este marco. La plantilla también cambió desde que se eligió." : "Con cambios solo de este marco: la plantilla no cambió.";
                if (IsBehind(piece)) return "La plantilla cambió desde que se eligió: esta es la de antes, y lo que cambies aquí queda solo en este marco.";
                var (uses, name) = (UsesOf(piece), piece == SteelFramePiece.Beam ? "viga" : "columna");
                return "Es la plantilla" + (uses == 0 ? string.Empty : uses == 1 ? ", que también usa una " + name + " suelta" : ", que también usan " + uses + " " + name + "s sueltas") + "; lo que cambies aquí queda solo en este marco.";
            }
        }

        /// <summary>«Volver a la plantilla» of the piece that is opened: it is not as its template is in the drawing now.</summary>
        public bool CanBringPieceBack => _open is { } piece && IsInDrawing(piece) && (IsChanged(piece) || IsBehind(piece));

        public void BringPieceBack()
        {
            if (CanBringPieceBack) BringBack(_open.Value);
        }

        /// <summary>«Actualizar la plantilla» of the piece that is opened: it takes what this frame has, and the loose ones that follow it are redrawn.</summary>
        public bool CanUpdatePieceTemplate => CanBringPieceBack && IsPieceChanged && !IsBehind(_open.Value) && CanSavePieces;

        // Writing over it what was taken before would take away what it was given since, without a word.
        private static string BehindText(string name) => "«" + name + "» cambió desde que se eligió, y guardar aquí borraría esos cambios: primero trae la de ahora.";

        public string PieceTemplateTip => PiecesRefusal ?? (!IsValid ? FixFirstText : _open is not { } piece ? string.Empty
            : IsBehind(piece) ? BehindText(PieceTemplateName)
            : !IsPieceChanged ? "Aquí no cambiaste nada de la plantilla."
            : "La plantilla «" + PieceTemplateName + "» toma lo que tiene aquí. " + (piece == SteelFramePiece.Beam ? UsesText(EntryOfBeam()) : UsesText(EntryOf(Content.SideAt(IsRightOf(piece))))) + " Los otros marcos se quedan como están.");

        public void UpdatePieceTemplate()
        {
            if (!CanUpdatePieceTemplate) return;
            var piece = _open.Value;
            _doneWhenWritten = null;
            if (piece == SteelFramePiece.Beam) WritePieces(null, EntryOfBeam().Template with { Content = Content.Beam });
            else WritePieces(EntryOf(Content.SideAt(IsRightOf(piece))).Template with { Content = Content.SideAt(IsRightOf(piece)).Column }, null);
        }

        // The loose pieces that follow a template: they are the ones that are redrawn when it changes.
        private static string UsesText(SteelColumnTemplateEntry entry) => UsesText(entry?.Columns.Count ?? 0, "columna suelta", "columnas sueltas");

        private static string UsesText(SteelBeamTemplateEntry entry) => UsesText(entry?.Beams.Count ?? 0, "viga suelta", "vigas sueltas");

        private static string UsesText(int count, string one, string many) => count == 0 ? "No la usa ninguna " + one + " del dibujo." : count == 1 ? "Cambia también la " + one + " del dibujo que la usa." : "Cambian también las " + count + " " + many + " del dibujo que la usan.";

        // ------------------------------------------------------------------ the cards of «Marco»

        private MezzanineBlock ColumnCard(bool isRight)
        {
            var piece = ColumnPieceOf(isRight);
            var side = Content.SideAt(isRight);
            var name = _isSame ? "Columna" : "Columna " + Letter(isRight);
            var entry = EntryOf(side);
            SteelFrameSide Now() => Content.SideAt(isRight);
            var list = MezzanineList.Of(name + " del marco", Options(_columns?.Select(one => (one.Template.Id, one.Template.Name + " · " + NameOf(one.Template.Content.SectionId))),
                    side.ColumnTemplateId != null && entry == null ? (side.ColumnTemplateId, side.ColumnTemplateName + " · " + NameOf(side.Column.SectionId)) : null, _columns != null),
                () => new[] { EntryOf(Now())?.Template.Id ?? Now().ColumnTemplateId ?? string.Empty }, id =>
                {
                    if (_columns?.FirstOrDefault(one => one.Template.Id == id) is { } chosen) Change(frame => SteelFrameEditing.With(frame, isRight, _isSame, one => SteelFrameEditing.WithColumn(one, chosen.Template.Content, chosen.Template)));
                    else if (id.Length == 0) Change(frame => SteelFrameEditing.With(frame, isRight, _isSame, one => SteelFrameEditing.WithColumn(one, one.Column, null)));
                });
            var placed = _parts?.SideAt(isRight);
            var facts = new List<(string, string, bool)> { ("Perfil", NameOf(side.Column.SectionId), false) };
            if (placed != null)
            {
                facts.Add(("Abajo", SteelFramePieces.BottomOf(placed), false));
                facts.Add(("Arriba", SteelFramePieces.TopOf(placed), false));
            }

            if (_check != null) facts.Add(("Para la viga", _check.At(isRight).Column == SteelFrameUnion.None ? "No trae nada" : Capital(_check.At(isRight).OfColumnText), _check.At(isRight).Column == SteelFrameUnion.None));
            return new SteelFrameCard(_isSame ? "Las columnas" : name, CardBlocks(piece, name, "Columna", list, side.ColumnTemplateId == null ? null : side.ColumnTemplateName, facts));
        }

        private MezzanineBlock BeamCard()
        {
            var entry = EntryOfBeam();
            var list = MezzanineList.Of("Viga del marco", Options(_beams?.Select(one => (one.Template.Id, one.Template.Name + " · " + NameOf(one.Template.Content.SectionId))),
                    Content.BeamTemplateId != null && entry == null ? (Content.BeamTemplateId, Content.BeamTemplateName + " · " + NameOf(Content.Beam.SectionId)) : null, _beams != null),
                () => new[] { EntryOfBeam()?.Template.Id ?? Content.BeamTemplateId ?? string.Empty }, id =>
                {
                    if (_beams?.FirstOrDefault(one => one.Template.Id == id) is { } chosen) ChangeContent(content => SteelFrameEditing.WithBeam(content, chosen.Template.Content, chosen.Template));
                    else if (id.Length == 0) ChangeContent(content => SteelFrameEditing.WithBeam(content, content.Beam, null));
                });
            var facts = new List<(string, string, bool)> { ("Perfil", NameOf(Content.Beam.SectionId), false) };
            if (_check != null)
            {
                (string, string, bool) Tip(string label, SteelFrameJoint joint) => (label, joint.Beam == SteelFrameUnion.None ? "No trae nada" : Capital(joint.OfBeamText), joint.Beam == SteelFrameUnion.None);
                if (_check.Left.Beam == _check.Right.Beam && _check.Left.OfBeamText == _check.Right.OfBeamText) facts.Add(Tip("En sus puntas", _check.Left));
                else facts.AddRange(new[] { Tip("En la punta A", _check.Left), Tip("En la punta B", _check.Right) });
            }

            return new SteelFrameCard("La viga", CardBlocks(SteelFramePiece.Beam, "Viga", "Viga", list, Content.BeamTemplateId == null ? null : Content.BeamTemplateName, facts));
        }

        // The templates of the drawing, and to make it here. The one the frame has and the drawing has not stays, and says it.
        private static List<(string, string)> Options(IEnumerable<(string Id, string Name)> templates, (string Id, string Name)? missing, bool isRead)
        {
            var options = (templates ?? Array.Empty<(string, string)>()).ToList();
            if (missing is { } own) options.Add((own.Id, own.Name + (isRead ? " (no está en el dibujo)" : string.Empty)));
            options.Add((string.Empty, MadeHere));
            return options;
        }

        // The list of a piece and, when it follows a template, what it has; without one, where its fields are.
        private IEnumerable<MezzanineBlock> CardBlocks(SteelFramePiece piece, string name, string page, MezzanineList list, string template, IReadOnlyList<(string, string, bool)> facts)
        {
            yield return new MezzanineFields(list.With(string.Empty, InCard));
            if (template != null)
            {
                yield return new SteelFrameFacts(facts);
                if (IsChanged(piece))
                {
                    yield return new MezzanineNote(IsBehind(piece) ? "Con cambios solo de este marco. La plantilla «" + template + "» también cambió desde que se eligió." : "Con cambios solo de este marco: la plantilla «" + template + "» no cambió.");
                    if (IsInDrawing(piece)) yield return Buttons(new MezzanineButton(name + ": volver a la plantilla", "Volver a la plantilla", () => BringBack(piece)));
                }
                else if (IsBehind(piece))
                {
                    yield return new MezzanineNote("La plantilla «" + template + "» cambió desde que se eligió: el marco sigue con la de antes.");
                    yield return Buttons(new MezzanineButton(name + ": traer la plantilla de ahora", "Traer la de ahora", () => BringBack(piece)));
                }

                yield return new MezzanineFields(new MezzanineButtons(new MezzanineButton(name + ": abrir en su página", "Abrir en «" + page + "»", () => OpenPiece(piece))).With(string.Empty, 126),
                    new MezzanineText("Sus medidas se cambian ahí.", isSoft: true).With(string.Empty, InCard - 126 - 12));
                yield break;
            }

            var tab = piece == SteelFramePiece.Beam ? SteelFramePageTab.Beam : piece == SteelFramePiece.ColumnA ? SteelFramePageTab.ColumnA : SteelFramePageTab.ColumnB;
            yield return new MezzanineNote("Sin plantilla, sus campos salen en la pestaña «" + name + "», que son los mismos de la página «" + page + "».");
            yield return Buttons(new MezzanineButton(name + ": ver sus campos", "Ver sus campos", () => Tab = tab),
                new MezzanineButton(name + ": guardar como plantilla", "Guardar como plantilla…", () => AskPieceName(piece), () => CanSavePieces, () => _naming == piece));
            if (_naming != piece) yield break;
            var isBeam = piece == SteelFramePiece.Beam;
            string Problem() => _pieceName.Trim().Length == 0 ? null : NameProblem(isBeam, _pieceName);
            yield return new MezzanineFields(new SteelFrameNameBox(name + ": nombre de la plantilla nueva", () => _pieceName, value => _pieceName = value, Problem).With("Nombre de la plantilla nueva", Half),
                new MezzanineButtons(new MezzanineButton(name + ": guardar plantilla", "Guardar", () => SavePiece(piece), () => CanSavePieces && NameProblem(isBeam, _pieceName) == null),
                    new MezzanineButton(name + ": no guardar plantilla", "Cancelar", () => AskPieceName(null))).With(string.Empty, InCard - Half - 12));
        }

        // The piece as its template is in the drawing now.
        private void BringBack(SteelFramePiece piece)
        {
            if (piece == SteelFramePiece.Beam)
            {
                if (EntryOfBeam() is { } beam) ChangeContent(content => SteelFrameEditing.WithBeam(content, beam.Template.Content, beam.Template));
            }
            else if (EntryOf(Content.SideAt(IsRightOf(piece))) is { } column)
                Change(frame => SteelFrameEditing.With(frame, IsRightOf(piece), _isSame, side => SteelFrameEditing.WithColumn(side, column.Template.Content, column.Template)));
        }

        // ------------------------------------------------------------------ the templates of the pieces

        /// <summary>Why no template of a piece can be written now; null when one can.</summary>
        private string PiecesRefusal => TemplateRefusal ?? (_columns == null || _beams == null ? UnreadText : null);

        private bool CanSavePieces => PiecesRefusal == null && IsValid;

        private string NameProblem(bool isBeam, string name) => isBeam ? SteelBeamTemplates.NameRefusal(name, null, _beamTemplates ?? Array.Empty<SteelBeamTemplate>())
            : SteelColumnTemplates.NameRefusal(name, null, (_columns ?? Array.Empty<SteelColumnTemplateEntry>()).Select(entry => entry.Template));

        // «C-3» or «V-3», the next one free, as the page of the piece proposes it.
        private string NextPieceName(bool isBeam)
        {
            for (var number = 1; ; number++)
                if (NameProblem(isBeam, (isBeam ? "V-" : "C-") + number) == null) return (isBeam ? "V-" : "C-") + number;
        }

        private void AskPieceName(SteelFramePiece? piece)
        {
            _naming = piece;
            _pieceName = piece is { } one ? NextPieceName(one == SteelFramePiece.Beam) : string.Empty;
            Refresh();
        }

        private void SavePiece(SteelFramePiece piece)
        {
            // Its box stays until the template is written: a name that was not used is not typed again.
            var name = _pieceName.Trim();
            _doneWhenWritten = null;
            if (piece == SteelFramePiece.Beam) WritePieces(null, new SteelBeamTemplate(Guid.NewGuid().ToString(), name, Content.Beam));
            else WritePieces(new SteelColumnTemplate(Guid.NewGuid().ToString(), name, Content.SideAt(IsRightOf(piece)).Column), null);
            Refresh();
        }

        // Asks AutoCAD for the templates; the refusal, or null when it waits or already did it.
        private string WritePieces(SteelColumnTemplate column, SteelBeamTemplate beam)
        {
            var refusal = _host.RequestSteelFrameWrite(new SteelFrameWriteRequest(0, default, null, OpenedRackId, Array.Empty<SteelColumnViewKind>()) { ColumnTemplate = column, BeamTemplate = beam }, SteelFrameOperation.Template);
            if (refusal != null) Say(refusal, failed: true);
            return refusal;
        }

        // They were written: the pieces that are as they are now follow them, which is not a change to undo.
        private void PiecesWritten()
        {
            SteelFrameSide Side(SteelFrameSide side) => _sentColumn != null && side.Column.Equals(_sentColumn.Content) && (side.ColumnTemplateId == null || side.IsColumnChanged || SteelColumnTemplates.SameId(side.ColumnTemplateId, _sentColumn.Id))
                ? SteelFrameEditing.WithColumn(side, side.Column, _sentColumn) : side;
            SteelFrame Now(SteelFrame frame)
            {
                var content = frame.Content with { Left = Side(frame.Content.Left), Right = Side(frame.Content.Right) };
                if (_sentBeam != null && content.Beam.Equals(_sentBeam.Content) && (content.BeamTemplateId == null || content.IsBeamChanged || SteelBeamTemplates.SameId(content.BeamTemplateId, _sentBeam.Id)))
                    content = SteelFrameEditing.WithBeam(content, content.Beam, _sentBeam);
                return frame with { Content = content };
            }

            // What the last proposal did is said while nothing else was done after it: the button beside it undoes the last thing.
            var done = Equals(_frame, _applied) ? _doneWhenWritten : null;
            (_doneWhenWritten, _applied, _naming) = (null, null, null);

            // A new frame that was not changed is still not. One of the drawing says another template there: it is to be written.
            if (!IsEditing && Equals(_frame, _clean)) _clean = Now(_clean);
            SettlePast(Now, session: _templatesSession, isOnlyOfPage: true);
            Show(Now(_frame));
            _done = done;
            if (_done != null) Refresh();
        }
    }
}
