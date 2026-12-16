using System;
using System.Collections.Generic;
using System.Linq;
using RackCad.Application.ProjectVariables;
using RackCad.Application.RackFrames;
using RackCad.Application.VentanaRackCad;
using RackCad.Domain.RackFrames;

namespace RackCad.UI.VentanaRackCad
{
    /// <summary>
    /// I-76 (Owner, 2026-12-13: «Todo el rack»): the cabecera template of a Dinámico, chosen in the tab «Rack» with its type of cabecera and
    /// its post: «Calculadas» or a template of the drawing that every calculated cabecera of the rack takes
    /// (<see cref="RackCabeceraTemplateChoice"/>). A template is changed for every rack in the page «Plantillas».
    /// </summary>
    public sealed partial class DynamicEditorViewModel
    {
        private IReadOnlyList<DrawingCabeceraTemplate> _drawingTemplates = Array.Empty<DrawingCabeceraTemplate>();

        /// <summary>The templates of the drawing, as the window last read them; the rack keeps its own version of the one it uses.</summary>
        public void SetDrawingTemplates(IReadOnlyList<DrawingCabeceraTemplate> templates)
        {
            _drawingTemplates = (templates ?? Array.Empty<DrawingCabeceraTemplate>()).Where(DrawingCabeceraTemplates.IsUsable).ToList();
            if (SelectiveChoiceItem.RefreshList(ref _headerChoices, BuildHeaderChoices())) OnPropertyChanged(nameof(HeaderChoices));
        }

        /// <summary>The template the rack uses (null for the calculated cabeceras): after a write of the rack, it is of the drawing.</summary>
        internal DrawingCabeceraTemplate RackTemplate => _editor.CabeceraTemplate;

        private SelectiveChoiceItem TemplateChoice()
            => SystemCabeceraChoices.Template(_drawingTemplates, _editor.CabeceraTemplate, ChooseTemplate, !CanEdit);

        // The rack takes the template, or the calculated cabeceras (null); a formed template brings its post. Refused without changing anything.
        private string ChooseTemplate(DrawingCabeceraTemplate template)
        {
            var refusal = RackCabeceraTemplateChoice.Refusal(template, _editor.HeaderConstruction, _editor.System);
            if (refusal != null) return refusal;
            return Apply(() =>
            {
                _editor.CabeceraTemplate = DrawingCabeceraTemplates.CopyOf(template);
                _editor.PostCatalogId = RackCabeceraTemplateChoice.PostOf(template, _editor.PostCatalogId);
            }, null);
        }

        // «Altura manual de cabecera»: a template of fixed height gives it, and it is not written apart. A variable of before stays, without
        // effect while the template gives the height, as the number by hand does; its field says so and can be unlinked (I-74 Lote 16).
        private DynamicFieldItem ManualHeightField()
        {
            var template = _editor.CabeceraTemplate;
            var given = DrawingCabeceraTemplates.IsUsable(template) && !template.EachPostHeight;
            var field = given
                ? new DynamicFieldItem("manual", "Altura manual de cabecera (vacío = calculada)", "in", Num(template.Cabecera.Height),
                    "La da la plantilla «" + template.Name + "».", null, isReadOnly: true)
                : OptionalNumber("manual", "Altura manual de cabecera (vacío = calculada)", "in", _editor.ManualHeaderHeight,
                    "Altura manual inválida (debe ser mayor que cero).", v => _editor.ManualHeaderHeight = v);
            return Linkable(field, DynamicLinkedProperties.ManualHeight, offered: !given || _editor.IsLinked(DynamicLinkedProperties.ManualHeight));
        }

        // How «Calculado» names the height of the cabeceras.
        private string HeaderHeightSource()
            => DrawingCabeceraTemplates.IsUsable(_editor.CabeceraTemplate) && !_editor.CabeceraTemplate.EachPostHeight ? " (plantilla)"
                : _editor.ManualHeaderHeight.HasValue ? " (manual)" : " (la más alta)";
    }
}
