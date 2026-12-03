using System;
using RackCad.Domain.RackFrames;

namespace RackCad.Application.Persistence
{
    /// <summary>Version of the opt-in for structural cabeceras nested in a supported rack design.</summary>
    internal static class SystemCabeceraDocument
    {
        public const int Version = 1;

        public static bool AllowsStructural(int? version, FrameConstruction? construction)
        {
            if (version != null && version != Version)
            {
                throw new InvalidOperationException("La versión de cabeceras del sistema no es compatible.");
            }
            if (construction != null && (version != Version || !Enum.IsDefined(typeof(FrameConstruction), construction.Value)))
            {
                throw new InvalidOperationException("El tipo de cabecera del rack requiere una versión de sistema válida.");
            }
            return version == Version;
        }

        public static RackFrameConfiguration Read(RackFrameProjectDocument header, bool allowStructural)
            => allowStructural && header?.IsStructural() == true
                ? header.ToLooseCabeceraConfiguration()
                : header?.ToConfiguration();
    }
}
