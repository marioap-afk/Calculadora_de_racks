using System;
using System.Collections.Generic;
using System.Linq;
using RackCad.Application.Systems.SteelColumns;
using RackCad.Application.VentanaRackCad;
using RackCad.Application.Workspace;
using RackCad.Domain.Systems.SteelBeams;
using RackCad.Domain.Systems.SteelColumns;

namespace RackCad.UI.VentanaRackCad
{
    /// <summary>The questions of the strip of the template; one at a time, inside the page.</summary>
    public enum SteelColumnTemplateQuestion
    {
        None,

        /// <summary>«Guardar como plantilla…»: its name.</summary>
        Save,

        /// <summary>«Renombrar…»: its new name.</summary>
        Rename,

        /// <summary>«Eliminar…»: whether to do it.</summary>
        Delete,
    }

    /// <summary>
    /// I-88 (D-14 and D-15): the template of the column of the page. The column follows one while it is as the template is; changed, the page says it and offers to take the change to the
    /// template, with every column that follows it, or to go back to it. Its height and its name are always its own.
    /// </summary>
    public sealed partial class SteelColumnPageViewModel
    {
        private IReadOnlyList<SteelColumnTemplateEntry> _templates; // null: not read
        private SessionId? _templatesSession;
        private SteelColumnTemplateQuestion _question;
        private string _questionName = string.Empty;
        private SteelColumnTemplate _asked; // the template the question is about; null for a new one

        /// <summary>The templates of the drawing presented, as they were last read; none while they were not.</summary>
        public IReadOnlyList<SteelColumnTemplateEntry> Templates => _templates ?? Array.Empty<SteelColumnTemplateEntry>();

        /// <summary>The template the column says it follows, as the drawing has it; null when it follows none or the drawing does not have it.</summary>
        internal SteelColumnTemplateEntry FollowedTemplate => Templates.FirstOrDefault(entry => SteelColumnTemplates.SameId(entry.Template.Id, _column?.TemplateId));

        /// <summary>The column says a template and is not as the template is.</summary>
        public bool IsOffTemplate => FollowedTemplate is { } entry && !entry.Template.Content.Equals(_column.Content);

        /// <summary>What there is to say of the template of the column.</summary>
        public string TemplateStateText => !HasColumn ? string.Empty
            : _templates == null ? (_column.TemplateId == null ? string.Empty : "Sigue a «" + _column.TemplateName + "». ") + UnreadText
            : _column.TemplateId == null ? Templates.Count == 0 ? "Esta columna no sigue ninguna plantilla." : "Esta columna no sigue ninguna."
            : FollowedTemplate is not { } entry ? "Sigue a «" + _column.TemplateName + "», que se agrega al dibujo con la columna."
            : IsOffTemplate ? "Cambiaste algo: ya no es igual a «" + entry.Template.Name + "». Si la escribes así, deja de seguirla."
            : "Igual que «" + entry.Template.Name + "»; " + entry.UsesText + " del dibujo.";

        private const string UnreadText = "Todavía no se leen las plantillas del dibujo.";

        // ------------------------------------------------------------------ choosing one

        // The list of the strip. Its options are the templates of the drawing, and the one the column brings when the drawing does not have it.
        private MezzanineList TemplateListNow()
        {
            var options = new List<(string Id, string Name)> { (string.Empty, "Ninguna") };
            options.AddRange(Templates.Select(entry => (entry.Template.Id, entry.Template.Name)));
            if (_column?.TemplateId != null && FollowedTemplate == null) options.Add((_column.TemplateId, _column.TemplateName));
            return MezzanineList.Of("Plantilla de la columna", options, () => new[] { FollowedTemplate?.Template.Id ?? _column?.TemplateId ?? string.Empty }, ChooseTemplate);
        }

        /// <summary>The list of templates of the strip; another one when its options are others.</summary>
        public MezzanineList TemplateList { get; private set; }

        private string _templateShape;

        private void RefreshTemplates()
        {
            var shape = string.Join("|", Templates.Select(entry => entry.Template.Id + "=" + entry.Template.Name)) + "#" + (FollowedTemplate == null ? _column?.TemplateId + "=" + _column?.TemplateName : string.Empty);
            if (shape != _templateShape)
            {
                _templateShape = shape;
                TemplateList = TemplateListNow();
                OnPropertyChanged(nameof(TemplateList));
            }
            else TemplateList?.Refresh();
            OnPropertyChanged(nameof(Templates));
            RaiseDoor();
        }

        // A template chosen gives the column its content; none lets it go as it is.
        private void ChooseTemplate(string id)
        {
            CloseQuestion();
            if (id.Length > 0)
            {
                _remembered.Clear(); // it was of the column as it was
                _customSizes.Clear();
            }

            Change(column => Templates.FirstOrDefault(entry => SteelColumnTemplates.SameId(entry.Template.Id, id)) is { } entry ? SteelColumnTemplates.Follow(column, entry.Template)
                : id.Length == 0 ? SteelColumnTemplates.LetGo(column) : column);
        }

        /// <summary>«Volver a la plantilla»: the column as its template is.</summary>
        public void BackToTemplate()
        {
            if (FollowedTemplate is not { } entry) return;
            _remembered.Clear();
            _customSizes.Clear();
            Change(column => SteelColumnTemplates.Follow(column, entry.Template));
        }

        /// <summary>
        /// From «Plantillas de dibujo», which has just read them: a new column with that template, or the one of the page when it already follows it. The reason when the page has
        /// something else to write, or null.
        /// </summary>
        internal string StartFromTemplate(string id, IReadOnlyList<SteelColumnTemplateEntry> templates, SessionId session, IReadOnlyList<SteelBeamTemplate> beams)
        {
            if (_catalog == null) ReadCatalog();
            if (!HasColumn) return CatalogNotice;
            if (!_request.HasValue) TakeTemplates(templates, session, beams);
            if (SteelColumnTemplates.SameId(_column.TemplateId, id) && FollowedTemplate != null) return null;
            if (OpenRefusal() is string refusal) return refusal;
            if (Templates.FirstOrDefault(entry => SteelColumnTemplates.SameId(entry.Template.Id, id)) is not { } entry) return SteelColumnDoorTexts.TemplateGone;
            Replace(SteelColumnTemplates.Follow(new SteelColumn { Height = _column.Height }, entry.Template));
            return null;
        }

        // ------------------------------------------------------------------ writing one

        /// <summary>Why a template cannot be written now; null when it can. The column opened goes with it, so it has to be of the drawing presented.</summary>
        private string TemplateRefusal => DoorRefusal ?? (_templates == null ? UnreadText : IsEditing && !_host.IsPresented(_opened.Session) ? SteelColumnDoorTexts.OtherDrawingOf(OpenedName) : null);

        /// <summary>A template of the drawing can be renamed or deleted: the one the column follows.</summary>
        public bool CanChangeTemplate => TemplateRefusal == null && FollowedTemplate != null;

        /// <summary>The column of the page can be saved as a template.</summary>
        public bool CanSaveTemplate => TemplateRefusal == null && IsValid;

        /// <summary>«Actualizar plantilla»: the column is not as its template, and can be it.</summary>
        public bool CanWriteTemplate => CanSaveTemplate && IsOffTemplate;

        public string TemplateTip => TemplateRefusal ?? (IsValid ? "Guarda el perfil, la base, la punta y lo demás de esta columna con un nombre. El alto no: cada columna tiene el suyo." : FixFirstText);

        /// <summary>«Actualizar plantilla y sus 6 columnas».</summary>
        public string UpdateTemplateText
        {
            get
            {
                bool IsOwn(SteelColumnOfDrawing one) => IsEditing && string.Equals(one.RackId, OpenedRackId, StringComparison.OrdinalIgnoreCase);
                var count = FollowedTemplate?.Columns.Count(one => !IsOwn(one)) ?? 0;
                var others = FollowedTemplate?.Columns.Any(IsOwn) == true;
                return "Actualizar plantilla" + (count == 0 ? string.Empty : count == 1 ? others ? " y su otra columna" : " y su columna" : (others ? " y sus otras " : " y sus ") + count + " columnas");
            }
        }

        /// <summary>«Actualizar plantilla»: it takes what the column of the page has, and every column that follows it is redrawn.</summary>
        public void UpdateTemplate()
        {
            if (CanWriteTemplate) WriteTemplate(SteelColumnTemplateAction.Save, FollowedTemplate.Template with { Content = _column.Content });
        }

        private void WriteTemplate(SteelColumnTemplateAction action, SteelColumnTemplate template)
        {
            // The column opened is written with it when it can be drawn; a new one is not in the drawing yet.
            var own = IsEditing && IsValid && action == SteelColumnTemplateAction.Save ? _column : null;
            Write(new SteelColumnWriteRequest(0, default, own, own == null ? null : OpenedRackId, Array.Empty<SteelColumnViewKind>()) { TemplateAction = action, Template = template }, SteelColumnOperation.Template);
        }

        // The template was written with no column of the page: what the page says of it follows, and it is not a change to undo.
        private void TemplateWritten()
        {
            SteelColumn Now(SteelColumn column) => column == null ? null : _sentAction switch
            {
                SteelColumnTemplateAction.Save => column.Content.Equals(_sentTemplate.Content) ? SteelColumnTemplates.Follow(column, _sentTemplate) : column,
                SteelColumnTemplateAction.Rename when SteelColumnTemplates.SameId(column.TemplateId, _sentTemplate.Id) => column with { TemplateName = _sentTemplate.Name },
                SteelColumnTemplateAction.Delete when SteelColumnTemplates.SameId(column.TemplateId, _sentTemplate.Id) => SteelColumnTemplates.LetGo(column),
                _ => column,
            };
            // The drawing has the column opened renamed or let go too; and a new one that was not changed is still not, with the template that was made of it.
            if (_sentAction != SteelColumnTemplateAction.Save || Equals(_column, _clean)) _clean = Now(_clean);
            Show(Now(_column));
        }

        // The columns of the drawing that follow the template were written with it, whichever the page has now; the ones «Deshacer» would bring back are as they are there.
        private void TemplateReachedPast(SessionId session)
        {
            if (_sentTemplate == null) return;
            bool Follows(SteelColumn column) => SteelColumnTemplates.SameId(column.TemplateId, _sentTemplate.Id);
            if (_sentAction == SteelColumnTemplateAction.Rename) SettlePast(column => Follows(column) ? column with { TemplateName = _sentTemplate.Name } : column, session: session);
            else if (_sentAction == SteelColumnTemplateAction.Delete) SettlePast(column => Follows(column) ? SteelColumnTemplates.LetGo(column) : column, session: session);
            else if (_sentAction == SteelColumnTemplateAction.Save)
                for (var at = 0; at < _past.Count; at++)
                    if (_past[at] is { Opened: { } opened, Clean: { } clean } past && opened.Session == session && Follows(clean))
                    {
                        var now = SteelColumnTemplates.Follow(clean, _sentTemplate);
                        _past[at] = past with { Column = Equals(past.Column, clean) ? now : past.Column, Clean = now };
                    }
        }

        // ------------------------------------------------------------------ the questions

        public SteelColumnTemplateQuestion Question => _question;

        public bool IsAsking => _question != SteelColumnTemplateQuestion.None;

        public bool IsAskingName => _question is SteelColumnTemplateQuestion.Save or SteelColumnTemplateQuestion.Rename;

        public string QuestionText => _question switch
        {
            SteelColumnTemplateQuestion.Save => "Nombre de la plantilla nueva",
            SteelColumnTemplateQuestion.Rename => "Nombre nuevo de «" + _asked?.Name + "». Sus columnas la siguen igual.",
            SteelColumnTemplateQuestion.Delete => "¿Eliminar la plantilla «" + _asked?.Name + "»? " + (FollowedTemplate?.Columns.Count > 0 ? "Las columnas que la siguen quedan como están, con lo suyo." : "No la usa ninguna columna."),
            _ => string.Empty,
        };

        public string ConfirmText => _question == SteelColumnTemplateQuestion.Delete ? "Eliminar" : _question == SteelColumnTemplateQuestion.Rename ? "Renombrar" : "Guardar plantilla";

        public string QuestionName
        {
            get => _questionName;
            set
            {
                if (!SetProperty(ref _questionName, value ?? string.Empty)) return;
                OnPropertyChanged(nameof(QuestionProblem));
                RaiseDoor();
            }
        }

        /// <summary>Why the name written cannot be used; empty when it can, or while nothing is written.</summary>
        public string QuestionProblem => IsAskingName && _questionName.Trim().Length > 0 ? NameRefusal ?? string.Empty : string.Empty;

        private string NameRefusal => SteelColumnTemplates.NameRefusal(_questionName, _asked?.Id, Templates.Select(entry => entry.Template));

        public bool CanConfirmTemplate => _question switch
        {
            SteelColumnTemplateQuestion.Save => CanSaveTemplate && NameRefusal == null,
            SteelColumnTemplateQuestion.Rename => CanChangeTemplate && NameRefusal == null,
            SteelColumnTemplateQuestion.Delete => CanChangeTemplate,
            _ => false,
        };

        public void Ask(SteelColumnTemplateQuestion question)
        {
            if (question == SteelColumnTemplateQuestion.Save ? !CanSaveTemplate : !CanChangeTemplate) return;
            _question = question;
            _asked = question == SteelColumnTemplateQuestion.Save ? null : FollowedTemplate.Template;
            _questionName = question == SteelColumnTemplateQuestion.Rename ? FollowedTemplate.Template.Name : question == SteelColumnTemplateQuestion.Save ? NextName() : string.Empty;
            RaiseQuestion();
        }

        // «C-1», or the next one free.
        private string NextName()
        {
            for (var number = 1; ; number++)
                if (SteelColumnTemplates.NameRefusal("C-" + number, null, Templates.Select(entry => entry.Template)) == null) return "C-" + number;
        }

        public void CloseQuestion()
        {
            if (!IsAsking) return;
            (_question, _asked) = (SteelColumnTemplateQuestion.None, null);
            RaiseQuestion();
        }

        public void ConfirmTemplate()
        {
            if (!CanConfirmTemplate) return;
            var (question, name) = (_question, _questionName.Trim());
            var asked = _asked;
            CloseQuestion();
            if (question == SteelColumnTemplateQuestion.Save) WriteTemplate(SteelColumnTemplateAction.Save, new SteelColumnTemplate(Guid.NewGuid().ToString(), name, _column.Content));
            else if (question == SteelColumnTemplateQuestion.Rename) WriteTemplate(SteelColumnTemplateAction.Rename, asked with { Name = name });
            else WriteTemplate(SteelColumnTemplateAction.Delete, asked);
        }

        private void RaiseQuestion()
        {
            foreach (var name in new[] { nameof(Question), nameof(IsAsking), nameof(IsAskingName), nameof(QuestionText), nameof(ConfirmText), nameof(QuestionName), nameof(QuestionProblem) }) OnPropertyChanged(name);
            RaiseDoor();
        }

        // ------------------------------------------------------------------ the read

        private void TakeTemplates(IReadOnlyList<SteelColumnTemplateEntry> templates, SessionId? session, IReadOnlyList<SteelBeamTemplate> beams = null)
        {
            (_templates, _templatesSession) = (templates, session);
            if (beams != null || templates == null) TakeBeams(beams);
            _areTemplatesStale = templates != null && beams == null; // without the ones of beams the read is not whole: the page offers it again
            if (_templates == null || (_asked != null && !_templates.Any(entry => SteelColumnTemplates.SameId(entry.Template.Id, _asked.Id)))) CloseQuestion();
            RefreshTemplates();
        }
    }
}
