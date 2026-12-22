using System;
using System.Collections.Generic;
using System.Linq;
using RackCad.Application.Systems.SteelColumns;
using RackCad.Application.Systems.SteelFrames;
using RackCad.Application.VentanaRackCad;
using RackCad.Application.Workspace;
using RackCad.Domain.Systems.SteelBeams;
using RackCad.Domain.Systems.SteelColumns;
using RackCad.Domain.Systems.SteelFrames;

namespace RackCad.UI.VentanaRackCad
{
    /// <summary>The questions of the strip of the template; one at a time, inside the page.</summary>
    public enum SteelFrameTemplateQuestion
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
    /// I-88 (D-14 and D-15): the template of the frame of the page. The frame follows one while it is as the template is; changed, the page says it and offers to take the change to the
    /// template, with every frame that follows it, or to go back to it. Its span, its height and its name are always its own.
    /// </summary>
    public sealed partial class SteelFramePageViewModel
    {
        private IReadOnlyList<SteelFrameTemplateEntry> _templates; // null: not read
        private SessionId? _templatesSession;
        private SteelFrameTemplateQuestion _question;
        private string _questionName = string.Empty;
        private SteelFrameTemplate _asked; // the template the question is about; null for a new one

        /// <summary>The templates of the drawing presented, as they were last read; none while they were not.</summary>
        public IReadOnlyList<SteelFrameTemplateEntry> Templates => _templates ?? Array.Empty<SteelFrameTemplateEntry>();

        /// <summary>The template the frame says it follows, as the drawing has it; null when it follows none or the drawing does not have it.</summary>
        internal SteelFrameTemplateEntry FollowedTemplate => Templates.FirstOrDefault(entry => SteelFrameTemplates.SameId(entry.Template.Id, _frame?.TemplateId));

        /// <summary>The frame says a template and is not as the template is.</summary>
        public bool IsOffTemplate => FollowedTemplate is { } entry && !entry.Template.Content.Equals(_frame.Content);

        /// <summary>What there is to say of the template of the frame.</summary>
        public string TemplateStateText => !HasFrame ? string.Empty
            : _templates == null ? (_frame.TemplateId == null ? string.Empty : "Sigue a «" + _frame.TemplateName + "». ") + UnreadText
            : _frame.TemplateId == null ? Templates.Count == 0 ? "Este marco no sigue ninguna plantilla." : "Este marco no sigue ninguna."
            : FollowedTemplate is not { } entry ? "Sigue a «" + _frame.TemplateName + "», que se agrega al dibujo con el marco."
            : IsOffTemplate ? "Cambiaste algo: ya no es igual a «" + entry.Template.Name + "». Si lo escribes así, deja de seguirla."
            : "Igual que «" + entry.Template.Name + "»; " + entry.UsesText + " del dibujo.";

        private const string UnreadText = "Todavía no se leen las plantillas del dibujo.";

        // ------------------------------------------------------------------ choosing one

        // The list of the strip. Its options are the templates of the drawing, and the one the frame brings when the drawing does not have it.
        private MezzanineList TemplateListNow()
        {
            var options = new List<(string Id, string Name)> { (string.Empty, "Ninguna") };
            options.AddRange(Templates.Select(entry => (entry.Template.Id, entry.Template.Name)));
            if (_frame?.TemplateId != null && FollowedTemplate == null) options.Add((_frame.TemplateId, _frame.TemplateName));
            return MezzanineList.Of("Plantilla del marco", options, () => new[] { FollowedTemplate?.Template.Id ?? _frame?.TemplateId ?? string.Empty }, ChooseTemplate);
        }

        /// <summary>The list of templates of the strip; another one when its options are others.</summary>
        public MezzanineList TemplateList { get; private set; }

        private string _templateShape;

        private void RefreshTemplates()
        {
            var shape = string.Join("|", Templates.Select(entry => entry.Template.Id + "=" + entry.Template.Name)) + "#" + (FollowedTemplate == null ? _frame?.TemplateId + "=" + _frame?.TemplateName : string.Empty);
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

        // A template chosen gives the frame its content; none lets it go as it is.
        private void ChooseTemplate(string id)
        {
            CloseQuestion();
            if (id.Length > 0) StartAgain();

            Change(frame => Templates.FirstOrDefault(entry => SteelFrameTemplates.SameId(entry.Template.Id, id)) is { } entry ? SteelFrameTemplates.Follow(frame, entry.Template)
                : id.Length == 0 ? SteelFrameTemplates.LetGo(frame) : frame);
        }

        /// <summary>«Volver a la plantilla»: the frame as its template is.</summary>
        public void BackToTemplate()
        {
            if (FollowedTemplate is not { } entry) return;
            StartAgain();
            Change(frame => SteelFrameTemplates.Follow(frame, entry.Template));
        }

        /// <summary>
        /// From «Plantillas de dibujo», which has just read them: a new frame with that template, or the one of the page when it already follows it. The reason when the page has
        /// something else to write, or null.
        /// </summary>
        internal string StartFromTemplate(string id, IReadOnlyList<SteelFrameTemplateEntry> templates, SessionId session, IReadOnlyList<SteelColumnTemplate> columns, IReadOnlyList<SteelBeamTemplate> beams)
        {
            if (_catalog == null) ReadCatalog();
            if (!HasFrame) return CatalogNotice;
            if (!_request.HasValue) TakeTemplates(templates, session, columns, beams);
            if (SteelFrameTemplates.SameId(_frame.TemplateId, id) && FollowedTemplate != null) return null;
            if (OpenRefusal() is string refusal) return refusal;
            if (Templates.FirstOrDefault(entry => SteelFrameTemplates.SameId(entry.Template.Id, id)) is not { } entry) return SteelFrameDoorTexts.TemplateGone;
            Replace(SteelFrameTemplates.Follow(_frame with { Name = string.Empty }, entry.Template));
            return null;
        }

        // ------------------------------------------------------------------ writing one

        /// <summary>Why a template cannot be written now; null when it can. The frame opened goes with it, so it has to be of the drawing presented.</summary>
        private string TemplateRefusal => DoorRefusal ?? (_templates == null ? UnreadText : IsEditing && !_host.IsPresented(_opened.Session) ? SteelFrameDoorTexts.OtherDrawingOf(OpenedName) : null);

        /// <summary>A template of the drawing can be renamed or deleted: the one the frame follows.</summary>
        public bool CanChangeTemplate => TemplateRefusal == null && FollowedTemplate != null;

        /// <summary>The frame of the page can be saved as a template.</summary>
        public bool CanSaveTemplate => TemplateRefusal == null && IsValid;

        /// <summary>«Actualizar plantilla»: the frame is not as its template, and can be it.</summary>
        public bool CanWriteTemplate => CanSaveTemplate && IsOffTemplate;

        public string TemplateTip => TemplateRefusal ?? (IsValid ? "Guarda las columnas, la viga, las uniones y las bases de este marco con un nombre. El claro y la altura no: cada marco tiene los suyos." : FixFirstText);

        /// <summary>«Actualizar plantilla y sus 6 marcos».</summary>
        public string UpdateTemplateText
        {
            get
            {
                bool IsOwn(SteelFrameOfDrawing one) => IsEditing && string.Equals(one.RackId, OpenedRackId, StringComparison.OrdinalIgnoreCase);
                var count = FollowedTemplate?.Frames.Count(one => !IsOwn(one)) ?? 0;
                var others = FollowedTemplate?.Frames.Any(IsOwn) == true;
                return "Actualizar plantilla" + (count == 0 ? string.Empty : count == 1 ? others ? " y su otro marco" : " y su marco" : (others ? " y sus otros " : " y sus ") + count + " marcos");
            }
        }

        /// <summary>«Actualizar plantilla»: it takes what the frame of the page has, and every frame that follows it is redrawn.</summary>
        public void UpdateTemplate()
        {
            if (CanWriteTemplate) WriteTemplate(SteelFrameTemplateAction.Save, FollowedTemplate.Template with { Content = _frame.Content });
        }

        private void WriteTemplate(SteelFrameTemplateAction action, SteelFrameTemplate template)
        {
            // The frame opened is written with it when it can be drawn; a new one is not in the drawing yet.
            var own = IsEditing && IsValid && action == SteelFrameTemplateAction.Save ? _frame : null;
            Write(new SteelFrameWriteRequest(0, default, own, own == null ? null : OpenedRackId, Array.Empty<SteelColumnViewKind>()) { TemplateAction = action, Template = template }, SteelFrameOperation.Template);
        }

        // The template was written with no frame of the page: what the page says of it follows, and it is not a change to undo.
        private void TemplateWritten()
        {
            SteelFrame Now(SteelFrame frame) => frame == null ? null : _sentAction switch
            {
                SteelFrameTemplateAction.Save => frame.Content.Equals(_sentTemplate.Content) ? SteelFrameTemplates.Follow(frame, _sentTemplate) : frame,
                SteelFrameTemplateAction.Rename when SteelFrameTemplates.SameId(frame.TemplateId, _sentTemplate.Id) => frame with { TemplateName = _sentTemplate.Name },
                SteelFrameTemplateAction.Delete when SteelFrameTemplates.SameId(frame.TemplateId, _sentTemplate.Id) => SteelFrameTemplates.LetGo(frame),
                _ => frame,
            };
            // The drawing has the frame opened renamed or let go too; and a new one that was not changed is still not, with the template that was made of it.
            if (_sentAction != SteelFrameTemplateAction.Save || Equals(_frame, _clean)) _clean = Now(_clean);
            Show(Now(_frame));
        }

        // The frames of the drawing that follow the template were written with it, whichever the page has now; the ones «Deshacer» would bring back are as they are there.
        private void TemplateReachedPast(SessionId session)
        {
            if (_sentTemplate == null) return;
            bool Follows(SteelFrame frame) => SteelFrameTemplates.SameId(frame.TemplateId, _sentTemplate.Id);
            if (_sentAction == SteelFrameTemplateAction.Rename) SettlePast(frame => Follows(frame) ? frame with { TemplateName = _sentTemplate.Name } : frame, session: session);
            else if (_sentAction == SteelFrameTemplateAction.Delete) SettlePast(frame => Follows(frame) ? SteelFrameTemplates.LetGo(frame) : frame, session: session);
            else if (_sentAction == SteelFrameTemplateAction.Save)
                for (var at = 0; at < _past.Count; at++)
                    if (_past[at] is { Opened: { } opened, Clean: { } clean } past && opened.Session == session && Follows(clean))
                    {
                        var now = SteelFrameTemplates.Follow(clean, _sentTemplate);
                        _past[at] = past with { Frame = Equals(past.Frame, clean) ? now : past.Frame, Clean = now };
                    }
        }

        // ------------------------------------------------------------------ the questions

        public SteelFrameTemplateQuestion Question => _question;

        public bool IsAsking => _question != SteelFrameTemplateQuestion.None;

        public bool IsAskingName => _question is SteelFrameTemplateQuestion.Save or SteelFrameTemplateQuestion.Rename;

        public string QuestionText => _question switch
        {
            SteelFrameTemplateQuestion.Save => "Nombre de la plantilla nueva",
            SteelFrameTemplateQuestion.Rename => "Nombre nuevo de «" + _asked?.Name + "». Sus marcos la siguen igual.",
            SteelFrameTemplateQuestion.Delete => "¿Eliminar la plantilla «" + _asked?.Name + "»? " + (FollowedTemplate?.Frames.Count > 0 ? "Los marcos que la siguen quedan como están, con lo suyo." : "No la usa ningún marco."),
            _ => string.Empty,
        };

        public string ConfirmText => _question == SteelFrameTemplateQuestion.Delete ? "Eliminar" : _question == SteelFrameTemplateQuestion.Rename ? "Renombrar" : "Guardar plantilla";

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

        private string NameRefusal => SteelFrameTemplates.NameRefusal(_questionName, _asked?.Id, Templates.Select(entry => entry.Template));

        public bool CanConfirmTemplate => _question switch
        {
            SteelFrameTemplateQuestion.Save => CanSaveTemplate && NameRefusal == null,
            SteelFrameTemplateQuestion.Rename => CanChangeTemplate && NameRefusal == null,
            SteelFrameTemplateQuestion.Delete => CanChangeTemplate,
            _ => false,
        };

        public void Ask(SteelFrameTemplateQuestion question)
        {
            if (question == SteelFrameTemplateQuestion.Save ? !CanSaveTemplate : !CanChangeTemplate) return;
            _question = question;
            _asked = question == SteelFrameTemplateQuestion.Save ? null : FollowedTemplate.Template;
            _questionName = question == SteelFrameTemplateQuestion.Rename ? FollowedTemplate.Template.Name : question == SteelFrameTemplateQuestion.Save ? NextName() : string.Empty;
            RaiseQuestion();
        }

        // «M-1», or the next one free.
        private string NextName()
        {
            for (var number = 1; ; number++)
                if (SteelFrameTemplates.NameRefusal("M-" + number, null, Templates.Select(entry => entry.Template)) == null) return "M-" + number;
        }

        public void CloseQuestion()
        {
            if (!IsAsking) return;
            (_question, _asked) = (SteelFrameTemplateQuestion.None, null);
            RaiseQuestion();
        }

        public void ConfirmTemplate()
        {
            if (!CanConfirmTemplate) return;
            var (question, name) = (_question, _questionName.Trim());
            var asked = _asked;
            CloseQuestion();
            if (question == SteelFrameTemplateQuestion.Save) WriteTemplate(SteelFrameTemplateAction.Save, new SteelFrameTemplate(Guid.NewGuid().ToString(), name, _frame.Content));
            else if (question == SteelFrameTemplateQuestion.Rename) WriteTemplate(SteelFrameTemplateAction.Rename, asked with { Name = name });
            else WriteTemplate(SteelFrameTemplateAction.Delete, asked);
        }

        private void RaiseQuestion()
        {
            foreach (var name in new[] { nameof(Question), nameof(IsAsking), nameof(IsAskingName), nameof(QuestionText), nameof(ConfirmText), nameof(QuestionName), nameof(QuestionProblem) }) OnPropertyChanged(name);
            RaiseDoor();
        }

        // ------------------------------------------------------------------ the read

        private void TakeTemplates(IReadOnlyList<SteelFrameTemplateEntry> templates, SessionId? session, IReadOnlyList<SteelColumnTemplate> columns = null, IReadOnlyList<SteelBeamTemplate> beams = null)
        {
            (_templates, _templatesSession) = (templates, session);
            TakePieces(columns ?? (templates == null ? null : _columns), beams ?? (templates == null ? null : _beams));
            _areTemplatesStale = templates != null && (columns == null || beams == null); // without the ones of its pieces the read is not whole: the page offers it again
            if (_templates == null || (_asked != null && !_templates.Any(entry => SteelFrameTemplates.SameId(entry.Template.Id, _asked.Id)))) CloseQuestion();
            RefreshTemplates();
        }
    }
}
