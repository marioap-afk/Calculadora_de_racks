using System;
using System.Collections.Generic;
using System.Linq;

namespace RackCad.Application.RackFrames
{
    /// <summary>
    /// The templates of a FORMED cabecera this computer has (I-74 Lote 20): the ones of the catalog, or the built-in ones, merged with the own ones
    /// of the user. The window offers them, and a change of variables regenerates a cabecera from the same ones.
    /// </summary>
    public static class HeaderTemplateLibrary
    {
        /// <summary>The templates RackCad ships, the same on every computer.</summary>
        public static IReadOnlyList<RackFrameTemplate> Shipped()
        {
            try
            {
                return (RackFrameTemplateProvider.FromBaseDirectory().Load() ?? RackFrameTemplateCatalog.All).Where(t => t != null).ToList();
            }
            catch (Exception)
            {
                return RackFrameTemplateCatalog.All;
            }
        }

        /// <summary>Those and the own ones of %APPDATA%\RackCad\user-templates.json; the user wins, as in the classic configurator.</summary>
        public static IReadOnlyList<RackFrameTemplate> Load()
        {
            var merged = Shipped().ToList();
            try
            {
                foreach (var own in new UserTemplateStore(UserTemplateStore.DefaultPath).Load())
                {
                    if (own == null) continue;
                    var at = merged.FindIndex(t => string.Equals(t.Id, own.Id, StringComparison.OrdinalIgnoreCase));
                    if (at >= 0) merged[at] = own;
                    else merged.Add(own);
                }
            }
            catch (Exception)
            {
                // The own templates are best effort, as in the classic configurator.
            }

            return merged.Count > 0 ? merged : RackFrameTemplateCatalog.All;
        }
    }
}
