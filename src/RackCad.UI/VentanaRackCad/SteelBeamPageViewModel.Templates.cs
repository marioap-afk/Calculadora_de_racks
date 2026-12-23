using System;
using System.Collections.Generic;
using System.Linq;
using RackCad.Application.Systems.SteelBeams;
using RackCad.Application.VentanaRackCad;
using RackCad.Application.Workspace;
using RackCad.Domain.Systems.SteelBeams;

namespace RackCad.UI.VentanaRackCad
{
    /// <summary>The questions of the strip of the template; one at a time, inside the page.</summary>
    public enum SteelBeamTemplateQuestion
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
    /// I-88 (D-14 and D-15): the template of the beam of the page. The beam follows one while it is as the template is; changed, the page says it and offers to take the change to the
    /// template, with every beam that follows it, or to go back to it. Its length and its name are always its own.
    /// </summary>
    public sealed partial class SteelBeamPageViewModel
    {
        private IReadOnlyList<SteelBeamTemplateEntry> _templates; // null: not read
        private SessionId? _templatesSession;
        private SteelBeamTemplateQuestion _question;
        private string _questionName = string.Empty;
        private SteelBeamTemplate _asked; // the template the question is about; null for a new one

        /// <summary>The templates of the drawing presented, as they were last read; none while they were not.</summary>
        public IReadOnlyList<SteelBeamTemplateEntry> Templates => _templates ?? Array.Empty<SteelBeamTemplateEntry>();

        /// <summary>The template the beam says it follows, as the drawing has it; null when it follows none or the drawing does not have it.</summary>
        internal SteelBeamTemplateEntry FollowedTemplate => Templates.FirstOrDefault(entry => SteelBeamTemplates.SameId(entry.Template.Id, _beam?.TemplateId));

        /// <summary>The beam says a template and is not as the template is.</summary>
        public bool IsOffTemplate => FollowedTemplate is { } entry && !entry.Template.Content.Equals(_beam.Content);

        /// <summary>What there is to say of the template of the beam.</summary>
        public string TemplateStateText => !HasBeam ? string.Empty
            : _templates == null ? (_beam.TemplateId == null ? string.Empty : "Sigue a «" + _beam.TemplateName + "». ") + UnreadText
            : _beam.TemplateId == null ? Templates.Count == 0 ? "Esta viga no sigue ninguna plantilla." : "Esta viga no sigue ninguna."
            : FollowedTemplate is not { } entry ? "Sigue a «" + _beam.TemplateName + "», que se agrega al dibujo con la viga."
            : IsOffTemplate ? "Cambiaste algo: ya no es igual a «" + entry.Template.Name + "». Si la escribes así, deja de seguirla."
            : "Igual que «" + entry.Template.Name + "»; " + entry.UsesText + " del dibujo.";

        private const string UnreadText = "Todavía no se leen las plantillas del dibujo.";

        // ------------------------------------------------------------------ choosing one

        // The list of the strip. Its options are the templates of the drawing, and the one the beam brings when the drawing does not have it.
        private MezzanineList TemplateListNow()
        {
            var options = new List<(string Id, string Name)> { (string.Empty, "Ninguna") };
            options.AddRange(Templates.Select(entry => (entry.Template.Id, entry.Template.Name)));
            if (_beam?.TemplateId != null && FollowedTemplate == null) options.Add((_beam.TemplateId, _beam.TemplateName));
            return MezzanineList.Of("Plantilla de la viga", options, () => new[] { FollowedTemplate?.Template.Id ?? _beam?.TemplateId ?? string.Empty }, ChooseTemplate);
        }

        /// <summary>The list of templates of the strip; another one when its options are others.</summary>
        public MezzanineList TemplateList { get; private set; }

        private string _templateShape;

        private void RefreshTemplates()
        {
            var shape = string.Join("|", Templates.Select(entry => entry.Template.Id + "=" + entry.Template.Name)) + "#" + (FollowedTemplate == null ? _beam?.TemplateId + "=" + _beam?.TemplateName : string.Empty);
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

        // A template chosen gives the beam its content; none lets it go as it is.
        private void ChooseTemplate(string id)
        {
            CloseQuestion();
            Change(beam => Templates.FirstOrDefault(entry => SteelBeamTemplates.SameId(entry.Template.Id, id)) is { } entry ? SteelBeamTemplates.Follow(beam, entry.Template)
                : id.Length == 0 ? SteelBeamTemplates.LetGo(beam) : beam);
        }

        /// <summary>«Volver a la plantilla»: the beam as its template is.</summary>
        public void BackToTemplate()
        {
            if (FollowedTemplate is { } entry) Change(beam => SteelBeamTemplates.Follow(beam, entry.Template));
        }

        /// <summary>
        /// From «Plantillas de dibujo», which has just read them: a new beam with that template, or the one of the page when it already follows it. The reason when the page has
        /// something else to write, or null.
        /// </summary>
        internal string StartFromTemplate(string id, IReadOnlyList<SteelBeamTemplateEntry> templates, SessionId session)
        {
            if (_catalog == null) ReadCatalog();
            if (!HasBeam) return CatalogNotice;
            if (!_request.HasValue) TakeTemplates(templates, session);
            if (SteelBeamTemplates.SameId(_beam.TemplateId, id) && FollowedTemplate != null) return null;
            if (OpenRefusal() is string refusal) return refusal;
            if (Templates.FirstOrDefault(entry => SteelBeamTemplates.SameId(entry.Template.Id, id)) is not { } entry) return SteelBeamDoorTexts.TemplateGone;
            Replace(SteelBeamTemplates.Follow(new SteelBeam { Length = _beam.Length }, entry.Template));
            return null;
        }

        // ------------------------------------------------------------------ writing one

        /// <summary>Why a template cannot be written now; null when it can. The beam opened goes with it, so it has to be of the drawing presented.</summary>
        private string TemplateRefusal => DoorRefusal ?? (_templates == null ? UnreadText : IsEditing && !_host.IsPresented(_opened.Session) ? SteelBeamDoorTexts.OtherDrawingOf(OpenedName) : null);

        /// <summary>A template of the drawing can be renamed or deleted: the one the beam follows.</summary>
        public bool CanChangeTemplate => TemplateRefusal == null && FollowedTemplate != null;

        /// <summary>The beam of the page can be saved as a template.</summary>
        public bool CanSaveTemplate => TemplateRefusal == null && IsValid;

        /// <summary>«Actualizar plantilla»: the beam is not as its template, and can be it.</summary>
        public bool CanWriteTemplate => CanSaveTemplate && IsOffTemplate;

        public string TemplateTip => TemplateRefusal ?? (IsValid ? "Guarda el perfil, los extremos y lo demás de esta viga con un nombre. El largo no: cada viga tiene el suyo." : FixFirstText);

        /// <summary>«Actualizar plantilla y sus 6 vigas».</summary>
        public string UpdateTemplateText
        {
            get
            {
                bool IsOwn(SteelBeamOfDrawing one) => IsEditing && string.Equals(one.RackId, OpenedRackId, StringComparison.OrdinalIgnoreCase);
                var count = FollowedTemplate?.Beams.Count(one => !IsOwn(one)) ?? 0;
                var others = FollowedTemplate?.Beams.Any(IsOwn) == true;
                return "Actualizar plantilla" + (count == 0 ? string.Empty : count == 1 ? others ? " y su otra viga" : " y su viga" : (others ? " y sus otras " : " y sus ") + count + " vigas");
            }
        }

        /// <summary>«Actualizar plantilla»: it takes what the beam of the page has, and every beam that follows it is redrawn.</summary>
        public void UpdateTemplate()
        {
            if (CanWriteTemplate) WriteTemplate(SteelBeamTemplateAction.Save, FollowedTemplate.Template with { Content = _beam.Content });
        }

        private void WriteTemplate(SteelBeamTemplateAction action, SteelBeamTemplate template)
        {
            // The beam opened is written with it when it can be drawn; a new one is not in the drawing yet.
            var own = IsEditing && IsValid && action == SteelBeamTemplateAction.Save ? _beam : null;
            Write(new SteelBeamWriteRequest(0, default, own, own == null ? null : OpenedRackId, Array.Empty<SteelBeamViewKind>()) { TemplateAction = action, Template = template }, SteelBeamOperation.Template);
        }

        // The template was written with no beam of the page: what the page says of it follows, and it is not a change to undo.
        private void TemplateWritten()
        {
            SteelBeam Now(SteelBeam beam) => beam == null ? null : _sentAction switch
            {
                SteelBeamTemplateAction.Save => beam.Content.Equals(_sentTemplate.Content) ? SteelBeamTemplates.Follow(beam, _sentTemplate) : beam,
                SteelBeamTemplateAction.Rename when SteelBeamTemplates.SameId(beam.TemplateId, _sentTemplate.Id) => beam with { TemplateName = _sentTemplate.Name },
                SteelBeamTemplateAction.Delete when SteelBeamTemplates.SameId(beam.TemplateId, _sentTemplate.Id) => SteelBeamTemplates.LetGo(beam),
                _ => beam,
            };
            // The drawing has the beam opened renamed or let go too; and a new one that was not changed is still not, with the template that was made of it.
            if (_sentAction != SteelBeamTemplateAction.Save || Equals(_beam, _clean)) _clean = Now(_clean);
            Show(Now(_beam));
        }

        // The beams of the drawing that follow the template were written with it, whichever the page has now; the ones «Deshacer» would bring back are as they are there.
        private void TemplateReachedPast(SessionId session)
        {
            if (_sentTemplate == null) return;
            bool Follows(SteelBeam beam) => SteelBeamTemplates.SameId(beam.TemplateId, _sentTemplate.Id);
            if (_sentAction == SteelBeamTemplateAction.Rename) SettlePast(beam => Follows(beam) ? beam with { TemplateName = _sentTemplate.Name } : beam, session: session);
            else if (_sentAction == SteelBeamTemplateAction.Delete) SettlePast(beam => Follows(beam) ? SteelBeamTemplates.LetGo(beam) : beam, session: session);
            else if (_sentAction == SteelBeamTemplateAction.Save)
                for (var at = 0; at < _past.Count; at++)
                    if (_past[at] is { Opened: { } opened, Clean: { } clean } past && opened.Session == session && Follows(clean))
                    {
                        var now = SteelBeamTemplates.Follow(clean, _sentTemplate);
                        _past[at] = past with { Beam = Equals(past.Beam, clean) ? now : past.Beam, Clean = now };
                    }
        }

        // ------------------------------------------------------------------ the questions

        public SteelBeamTemplateQuestion Question => _question;

        public bool IsAsking => _question != SteelBeamTemplateQuestion.None;

        public bool IsAskingName => _question is SteelBeamTemplateQuestion.Save or SteelBeamTemplateQuestion.Rename;

        public string QuestionText => _question switch
        {
            SteelBeamTemplateQuestion.Save => "Nombre de la plantilla nueva",
            SteelBeamTemplateQuestion.Rename => "Nombre nuevo de «" + _asked?.Name + "». Sus vigas la siguen igual.",
            SteelBeamTemplateQuestion.Delete => "¿Eliminar la plantilla «" + _asked?.Name + "»? " + (FollowedTemplate?.Beams.Count > 0 ? "Las vigas que la siguen quedan como están, con lo suyo." : "No la usa ninguna viga."),
            _ => string.Empty,
        };

        public string ConfirmText => _question == SteelBeamTemplateQuestion.Delete ? "Eliminar" : _question == SteelBeamTemplateQuestion.Rename ? "Renombrar" : "Guardar plantilla";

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

        private string NameRefusal => SteelBeamTemplates.NameRefusal(_questionName, _asked?.Id, Templates.Select(entry => entry.Template));

        public bool CanConfirmTemplate => _question switch
        {
            SteelBeamTemplateQuestion.Save => CanSaveTemplate && NameRefusal == null,
            SteelBeamTemplateQuestion.Rename => CanChangeTemplate && NameRefusal == null,
            SteelBeamTemplateQuestion.Delete => CanChangeTemplate,
            _ => false,
        };

        public void Ask(SteelBeamTemplateQuestion question)
        {
            if (question == SteelBeamTemplateQuestion.Save ? !CanSaveTemplate : !CanChangeTemplate) return;
            _question = question;
            _asked = question == SteelBeamTemplateQuestion.Save ? null : FollowedTemplate.Template;
            _questionName = question == SteelBeamTemplateQuestion.Rename ? FollowedTemplate.Template.Name : question == SteelBeamTemplateQuestion.Save ? NextName() : string.Empty;
            RaiseQuestion();
        }

        // «V-1», or the next one free.
        private string NextName()
        {
            for (var number = 1; ; number++)
                if (SteelBeamTemplates.NameRefusal("V-" + number, null, Templates.Select(entry => entry.Template)) == null) return "V-" + number;
        }

        public void CloseQuestion()
        {
            if (!IsAsking) return;
            (_question, _asked) = (SteelBeamTemplateQuestion.None, null);
            RaiseQuestion();
        }

        public void ConfirmTemplate()
        {
            if (!CanConfirmTemplate) return;
            var (question, name) = (_question, _questionName.Trim());
            var asked = _asked;
            CloseQuestion();
            if (question == SteelBeamTemplateQuestion.Save) WriteTemplate(SteelBeamTemplateAction.Save, new SteelBeamTemplate(Guid.NewGuid().ToString(), name, _beam.Content));
            else if (question == SteelBeamTemplateQuestion.Rename) WriteTemplate(SteelBeamTemplateAction.Rename, asked with { Name = name });
            else WriteTemplate(SteelBeamTemplateAction.Delete, asked);
        }

        private void RaiseQuestion()
        {
            foreach (var name in new[] { nameof(Question), nameof(IsAsking), nameof(IsAskingName), nameof(QuestionText), nameof(ConfirmText), nameof(QuestionName), nameof(QuestionProblem) }) OnPropertyChanged(name);
            RaiseDoor();
        }

        // ------------------------------------------------------------------ the read

        private void TakeTemplates(IReadOnlyList<SteelBeamTemplateEntry> templates, SessionId? session)
        {
            (_templates, _templatesSession) = (templates, session);
            _areTemplatesStale = false;
            if (_templates == null || (_asked != null && !_templates.Any(entry => SteelBeamTemplates.SameId(entry.Template.Id, _asked.Id)))) CloseQuestion();
            RefreshTemplates();
        }
    }
}
