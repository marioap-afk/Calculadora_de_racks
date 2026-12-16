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
    /// I-76 (Owner, 2026-12-13: «Todo el rack»): the cabecera template of a Push Back, chosen in the tab «Rack» with its type of cabecera
    /// and its post, the same choice as in the Dinámico (<see cref="RackCabeceraTemplateChoice"/>): «Calculadas» or a template of the drawing
    /// that every calculated cabecera of the rack, of both sides, takes. A cabecera of its own of a line keeps it.
    /// </summary>
    public sealed partial class PushBackEditorViewModel
    {
        private IReadOnlyList<DrawingCabeceraTemplate> _drawingTemplates = Array.Empty<DrawingCabeceraTemplate>();

        /// <summary>The templates of the drawing, as the window last read them; the rack keeps its own version of the one it uses.</summary>
        public void SetDrawingTemplates(IReadOnlyList<DrawingCabeceraTemplate> templates)
        {
            _drawingTemplates = (templates ?? Array.Empty<DrawingCabeceraTemplate>()).Where(DrawingCabeceraTemplates.IsUsable).ToList();
            MergeChoices(ref _headerChoices, BuildHeaderChoices(), nameof(HeaderChoices));
        }

        /// <summary>The template the rack uses (null for the calculated cabeceras): after a write of the rack, it is of the drawing.</summary>
        internal DrawingCabeceraTemplate RackTemplate => _draft.State.CabeceraTemplate;

        private SelectiveChoiceItem TemplateChoice()
            => SystemCabeceraChoices.Template(_drawingTemplates, _draft.State.CabeceraTemplate, ChooseTemplate, !CanEdit);

        // The rack takes the template, or the calculated cabeceras (null); a formed template brings its post. Refused without changing anything.
        private string ChooseTemplate(DrawingCabeceraTemplate template)
        {
            var refusal = RackCabeceraTemplateChoice.Refusal(template, _draft.State.HeaderConstruction, _draft.System?.Structure);
            if (refusal != null) return refusal;
            return Apply(() =>
            {
                _draft.State.CabeceraTemplate = DrawingCabeceraTemplates.CopyOf(template);
                _draft.State.PostCatalogId = RackCabeceraTemplateChoice.PostOf(template, _draft.State.PostCatalogId);
            }, null);
        }

        // «Altura de cabecera»: a template of fixed height gives it, and it is not written apart. A variable of before stays, without effect while
        // the template gives the height, and its field says so (I-74 Lote 17, as the Dinámico).
        private DynamicFieldItem ManualHeightField()
        {
            var template = _draft.State.CabeceraTemplate;
            var given = DrawingCabeceraTemplates.IsUsable(template) && !template.EachPostHeight;
            var a = _draft.State.Advanced;
            var field = given
                ? new DynamicFieldItem("manual", "Altura de cabecera (vacío = calculada)", "in", Num(template.Cabecera.Height),
                    "La da la plantilla «" + template.Name + "».", null, isReadOnly: true)
                : OptionalNumber("manual", "Altura de cabecera (vacío = calculada)", "in", a.ManualHeaderHeightOverride,
                    "Altura manual inválida (debe ser mayor que cero).", v => a.ManualHeaderHeightOverride = v);
            return Linkable(field, PushBackLinkedProperties.ManualHeight, offered: !given || _draft.IsLinked(PushBackLinkedProperties.ManualHeight));
        }

        // How «Calculado» names the height of the cabeceras.
        private string HeaderHeightSource()
            => DrawingCabeceraTemplates.IsUsable(_draft.State.CabeceraTemplate) && !_draft.State.CabeceraTemplate.EachPostHeight ? " (plantilla)"
                : _draft.State.Advanced.ManualHeaderHeightOverride.HasValue ? " (manual)" : " (la más alta)";
    }
}
