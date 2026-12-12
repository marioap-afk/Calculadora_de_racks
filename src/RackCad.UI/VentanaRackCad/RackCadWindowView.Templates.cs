using System.Collections.Generic;
using System.Linq;

namespace RackCad.UI.VentanaRackCad
{
    /// <summary>I-76: the page «Plantillas de dibujo» in the view of the RackCad window: one view per page, as the page «Variables».</summary>
    public partial class RackCadWindowView
    {
        private readonly Dictionary<TemplatesPageViewModel, TemplatesPageView> _templatesViews = new();

        /// <summary>The view of the page of the drawing of the window, or null.</summary>
        internal TemplatesPageView TemplatesView => TemplatesPageHost.Content as TemplatesPageView;

        private void ShowTemplatesPage()
        {
            var page = _viewModel.TemplatesPage;
            foreach (var gone in _templatesViews.Keys.Where(k => !ReferenceEquals(k, page) && !k.IsDirty && !k.IsWriting).ToList()) _templatesViews.Remove(gone);
            if (page == null)
            {
                TemplatesPageHost.Content = null;
                return;
            }

            if (!_templatesViews.TryGetValue(page, out var view)) _templatesViews[page] = view = new TemplatesPageView(page);
            if (!ReferenceEquals(TemplatesPageHost.Content, view)) TemplatesPageHost.Content = view;
        }
    }
}
