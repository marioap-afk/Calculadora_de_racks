using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using RackCad.Application.Systems.Selective;
using RackCad.Application.VentanaRackCad;
using RackCad.Domain.RackFrames;
using RackCad.Application.RackFrames;

namespace RackCad.UI.VentanaRackCad
{
    /// <summary>
    /// I-76: the cabecera templates of the drawing in the editor of a Selectivo. In «Avanzado» every post says what it uses (the calculated
    /// cabecera, a template, or one of its own), several posts are marked and changed at once, and a cabecera becomes a template. Everything
    /// is the draft of this rack; a template is changed for every rack in the page «Plantillas».
    /// </summary>
    public sealed partial class SelectiveEditorViewModel
    {
        private const string CalculatedKey = "calc";
        private const string OwnKey = "own";
        private const string TemplateKey = "tpl:";

        private static readonly SelectiveChoiceOption CalculatedOption = new SelectiveChoiceOption(CalculatedKey, "Calculada");
        private static readonly SelectiveChoiceOption OwnOption = new SelectiveChoiceOption(OwnKey, "Propia, solo aquí");

        private IReadOnlyList<DrawingCabeceraTemplate> _drawingTemplates = Array.Empty<DrawingCabeceraTemplate>();
        private SelectiveChoiceItem _bulkCabecera;
        private string _bulkKey = CalculatedKey;
        private SelectiveHeaderAddress? _makingTemplate;
        private string _newTemplateName = string.Empty;
        private string _newTemplateError = string.Empty;
        private string _ownNote = string.Empty;

        // The button that writes this rack: a new one is inserted.
        private string WriteWords => _isNewRack ? "con «Insertar en el dibujo…»" : "con «Actualizar»";

        /// <summary>«Ver plantilla»: the window shows that template in its page.</summary>
        public event Action<string> TemplateRequested;

        /// <summary>The templates of the drawing, as the window last read them; the rack keeps its own version of the ones it uses.</summary>
        public void SetDrawingTemplates(IReadOnlyList<DrawingCabeceraTemplate> templates)
        {
            _drawingTemplates = (templates ?? Array.Empty<DrawingCabeceraTemplate>()).Where(DrawingCabeceraTemplates.IsUsable).ToList();
            RefreshCabeceraCells();
            OnPropertyChanged(nameof(PostsSummary));
        }

        /// <summary>The templates the posts of this rack use: after a write of the rack, they are of the drawing.</summary>
        internal IReadOnlyList<DrawingCabeceraTemplate> RackTemplates => _editor.CabeceraTemplates;

        // ------------------------------------------------------------------ what a post uses

        // The ones of the drawing and the ones only this rack has (made here and not written yet), by name. The one of the drawing goes first:
        // renaming a template does not rewrite the racks that use it.
        private IReadOnlyList<DrawingCabeceraTemplate> OfferedTemplates()
            => _drawingTemplates
                .Concat(_editor.CabeceraTemplates.Where(t => DrawingCabeceraTemplates.Find(_drawingTemplates, t.Id) == null))
                .OrderBy(t => t.Name, StringComparer.CurrentCultureIgnoreCase).ThenBy(t => t.Id, StringComparer.OrdinalIgnoreCase).ToList();

        private static string KeyOf(DrawingCabeceraTemplate template) => TemplateKey + template.Id.ToUpperInvariant();

        private string UseKeyOf(int fondo, int post)
            => _editor.HasCustomCabecera(fondo, post) ? OwnKey : _editor.CabeceraTemplateAt(fondo, post) is DrawingCabeceraTemplate template ? KeyOf(template) : CalculatedKey;

        private SelectiveChoiceItem UseItem(int fondo, int post, IReadOnlyList<SelectiveChoiceOption> options)
            => new SelectiveChoiceItem("use" + fondo.ToString(CultureInfo.InvariantCulture) + ":" + post.ToString(CultureInfo.InvariantCulture),
                "Cabecera de " + _editor.CabeceraWhere(fondo, post), options, UseKeyOf(fondo, post), string.Empty,
                key => UseCabecera(new[] { new SelectiveHeaderAddress(fondo, post) }, key), !CanEdit);

        // One write for one post (its list) and for several (the row above the table). Null when it went to the draft.
        private string UseCabecera(IReadOnlyList<SelectiveHeaderAddress> posts, string key)
        {
            var own = string.Equals(key, OwnKey, StringComparison.Ordinal);
            var template = OfferedTemplates().FirstOrDefault(t => string.Equals(KeyOf(t), key, StringComparison.Ordinal));
            if (!own && template == null && !string.Equals(key, CalculatedKey, StringComparison.Ordinal)) return "Esa plantilla ya no está en la lista.";

            // An own cabecera is not lost by trying another one: it is set aside, and «Propia, solo aquí» gives it back.
            var changes = posts.Where(a => own ? _editor.TakesBackOwnCabecera(a.FondoIndex, a.PostIndex) : _editor.HasCustomCabecera(a.FondoIndex, a.PostIndex)).ToList();
            var error = Apply(() => own ? _editor.MakeOwnCabecera(posts) : _editor.UseTemplate(posts, template));
            if (error != null || changes.Count == 0) return error;
            var where = changes.Count == 1 ? _editor.CabeceraWhere(changes[0].FondoIndex, changes[0].PostIndex) : changes.Count.ToString(CultureInfo.InvariantCulture) + " postes";
            _ownNote = own ? where + (changes.Count == 1 ? " recupera" : " recuperan") + " la cabecera propia que tenía" + (changes.Count == 1 ? "." : "n.")
                : where + " tenía" + (changes.Count == 1 ? string.Empty : "n") + " una cabecera propia. Hasta que cierres este rack, «Propia, solo aquí» la recupera.";
            Say(_ownNote, error: false);
            return null;
        }

        // ------------------------------------------------------------------ several posts at once

        /// <summary>What «Aplicar» puts in the posts that are marked: the calculated cabecera or a template.</summary>
        public SelectiveChoiceItem BulkCabecera => _bulkCabecera;

        public int MarkedPosts => MarkedCells().Count;

        public string ApplyMarkedLabel => "Aplicar a " + MarkedPosts.ToString(CultureInfo.InvariantCulture);

        public bool CanApplyMarked => CanEdit && MarkedPosts > 0;

        private IReadOnlyList<SelectiveCabeceraCell> MarkedCells() => _postRows.SelectMany(r => r.Cabeceras).Where(c => c.IsMarked).ToList();

        /// <summary>«Todos», «Extremos», «Intermedios», «Ninguno»: the ends are the first and the last post of each fondo.</summary>
        public void MarkPosts(SelectivePostMarks marks)
        {
            foreach (var cell in _postRows.SelectMany(r => r.Cabeceras))
            {
                var end = cell.Post == 0 || cell.Post == _editor.FrontCount(cell.Fondo);
                cell.IsMarked = marks == SelectivePostMarks.All || (marks == SelectivePostMarks.Ends && end) || (marks == SelectivePostMarks.Middle && !end);
            }
        }

        /// <summary>«Aplicar a N»: the posts marked use what the list says; the marks stay.</summary>
        public void ApplyToMarked()
        {
            var posts = MarkedCells().Select(c => new SelectiveHeaderAddress(c.Fondo, c.Post)).ToList();
            if (posts.Count == 0)
            {
                Say("Marca primero los postes.", error: true);
                return;
            }

            var label = _bulkCabecera.Options.FirstOrDefault(o => o.Value == _bulkKey)?.Label;
            _ownNote = string.Empty;
            var error = UseCabecera(posts, _bulkKey);
            if (error != null) Say(error, error: true);
            else Say(((posts.Count == 1 ? "1 poste usa" : posts.Count.ToString(CultureInfo.InvariantCulture) + " postes usan") + " ahora: " + label
                     + ". El dibujo cambia " + WriteWords + ". " + _ownNote).Trim(), error: false);
        }

        private void OnMarkedChanged()
        {
            OnPropertyChanged(nameof(MarkedPosts));
            OnPropertyChanged(nameof(ApplyMarkedLabel));
            OnPropertyChanged(nameof(CanApplyMarked));
        }

        // ------------------------------------------------------------------ «Hacer plantilla…»

        public bool IsMakingTemplate => _makingTemplate.HasValue;

        public string MakeTemplateTitle => !_makingTemplate.HasValue ? string.Empty
            : "Nueva plantilla con la cabecera de " + _editor.CabeceraWhere(_makingTemplate.Value.FondoIndex, _makingTemplate.Value.PostIndex);

        public string NewTemplateName
        {
            get => _newTemplateName;
            set
            {
                if (SetProperty(ref _newTemplateName, value ?? string.Empty)) NewTemplateError = string.Empty;
            }
        }

        public string NewTemplateError
        {
            get => _newTemplateError;
            private set => SetProperty(ref _newTemplateError, value ?? string.Empty);
        }

        /// <summary>«Hacer plantilla…» of a post: the question with the name, over the table.</summary>
        public void AskMakeTemplate(int fondo, int post)
        {
            if (!CanEdit)
            {
                Say(BlockedEditText, error: true);
                return;
            }

            SetMakingTemplate(new SelectiveHeaderAddress(fondo, post));
        }

        public void CancelMakeTemplate() => SetMakingTemplate(null);

        public void ConfirmMakeTemplate()
        {
            if (!_makingTemplate.HasValue) return;
            var at = _makingTemplate.Value;
            var name = NewTemplateName.Trim();
            var id = Guid.NewGuid().ToString("N");
            var problem = DrawingTemplatesRules.NameProblem(name, id, OfferedTemplates());
            if (problem == null)
                problem = Apply(() => _editor.MakeTemplate(at.FondoIndex, at.PostIndex, id, name, out _));
            if (problem != null)
            {
                NewTemplateError = problem;
                return;
            }

            SetMakingTemplate(null);
            Say("La cabecera de " + _editor.CabeceraWhere(at.FondoIndex, at.PostIndex) + " es ahora la plantilla «" + name
                + "». Al escribir este rack " + WriteWords + " queda en «Plantillas de dibujo», para usarla en los demás.", error: false);
        }

        private void SetMakingTemplate(SelectiveHeaderAddress? at)
        {
            _makingTemplate = at;
            NewTemplateName = string.Empty;
            NewTemplateError = string.Empty;
            OnPropertyChanged(nameof(IsMakingTemplate));
            OnPropertyChanged(nameof(MakeTemplateTitle));
        }

        /// <summary>«Ver plantilla» of a post that uses one.</summary>
        public void SeeTemplate(int fondo, int post)
        {
            var template = _editor.CabeceraTemplateAt(fondo, post);
            if (template == null) return;
            if (DrawingCabeceraTemplates.Find(_drawingTemplates, template.Id) == null)
                Say("Esa plantilla todavía no está en el dibujo: aparece en «Plantillas de dibujo» cuando escribas este rack " + WriteWords + ".", error: false);
            else
                TemplateRequested?.Invoke(template.Id);
        }

        // ------------------------------------------------------------------ the refresh (RefreshCabeceraCells)

        private void RefreshTemplates()
        {
            var templates = OfferedTemplates().Select(t => new SelectiveChoiceOption(KeyOf(t), t.Name)).ToList();
            var options = new[] { CalculatedOption }.Concat(templates).Append(OwnOption).ToList();
            foreach (var cell in _postRows.SelectMany(r => r.Cabeceras))
                cell.Set(UseItem(cell.Fondo, cell.Post, options), _editor.HasCustomCabecera(cell.Fondo, cell.Post), _editor.CabeceraTemplateAt(cell.Fondo, cell.Post) != null, CanEdit);

            var bulk = new[] { CalculatedOption }.Concat(templates).ToList();
            if (bulk.All(o => o.Value != _bulkKey)) _bulkKey = CalculatedKey;
            var next = new SelectiveChoiceItem("bulk", "Qué poner en los postes marcados", bulk, _bulkKey, string.Empty, key =>
            {
                _bulkKey = key;
                return null;
            }, !CanEdit);
            if (_bulkCabecera == null) _bulkCabecera = next;
            else _bulkCabecera.Refresh(next);

            // A post that is no longer there cannot become a template.
            if (_makingTemplate is SelectiveHeaderAddress at && (at.FondoIndex >= _editor.FondoCount || at.PostIndex > _editor.FrontCount(at.FondoIndex))) SetMakingTemplate(null);
            OnPropertyChanged(nameof(MakeTemplateTitle));
            OnMarkedChanged();
        }
    }

    /// <summary>The quick marks of the posts of a rack (I-76).</summary>
    public enum SelectivePostMarks
    {
        None,
        All,
        Ends,
        Middle,
    }
}
