using System;
using System.Collections.Generic;
using System.Linq;
using RackCad.Domain.RackFrames;

namespace RackCad.Application.Persistence
{
    /// <summary>
    /// ADR-0054 — the schema LINE of a rack design (Selectivo, Dinámico, Push Back) that carries structural bolted
    /// cabeceras, and the one rule that reads it.
    /// <para>
    /// The version that moves is the one an earlier build ALREADY validates: the Selectivo's own
    /// (<see cref="SelectivePalletDesignDocument.SchemaVersion"/>) and the wrapper's
    /// (<see cref="RackProjectDocument.SchemaVersion"/>) for a Dinámico and a Push Back. That build therefore refuses
    /// the design with the message <see cref="SchemaGuard"/> already ships, instead of reading it as formed. An
    /// optional marker next to the cabeceras would not do that: a build that does not know it ignores it.
    /// </para>
    /// <para>
    /// The line is entered by content and never left: a rack that stops carrying structural cabeceras keeps it. A
    /// formed rack that was never structural keeps the line it had, byte for byte. The LOOSE structural cabecera is
    /// not on this line: it keeps its own slot (ADR-0053, decision 4).
    /// </para>
    /// </summary>
    public static class StructuralSystemSchema
    {
        public const int Major = 3;

        public const string Version = "3.0";

        /// <summary>Structural content in a document below the line: it is refused, never read as formed.</summary>
        public const string BelowLineRejection =
            "El diseño declara cabeceras estructurales atornilladas, pero su versión de esquema no las admite: no se lee como formado.";

        /// <summary>The design library is read by the classic editors too, and they know no structural cabecera.</summary>
        public const string LibraryRejection =
            "La biblioteca de diseños no admite un rack con cabeceras estructurales atornilladas: ese rack se guarda en el dibujo y se edita en la ventana RackCad.";

        /// <summary>
        /// A rack has ONE cabecera type (I-72 A-8): a stored design whose custom cabeceras are of another type than
        /// its rack is refused. It is never read converting them.
        /// </summary>
        public const string MixedRejection =
            "El diseño mezcla cabeceras formadas y estructurales atornilladas, y un rack usa un solo tipo de cabecera: no se lee.";

        /// <summary>True when a document stored at <paramref name="schemaVersion"/> may carry structural cabeceras.</summary>
        public static bool Admits(string schemaVersion) => SchemaVersionPolicy.MajorOf(schemaVersion) >= Major;

        /// <summary>
        /// The version a WRAPPER is written with. A higher minor of the line it is on is never downgraded (I-11), and a
        /// wrapper that reached the structural line stays on it.
        /// </summary>
        public static string ResolveWrapperWriteVersion(string storedVersion, bool carriesStructuralCabeceras)
            => carriesStructuralCabeceras || SchemaVersionPolicy.MajorOf(storedVersion) == Major
                ? SchemaVersionPolicy.ResolveWriteVersion(storedVersion, Version)
                : SchemaVersionPolicy.ResolveWriteVersion(storedVersion, RackProjectDocument.CurrentSchemaVersion);

        /// <summary>The rack-wide construction of a system document: present only on the structural line.</summary>
        internal static void CheckConstruction(FrameConstruction? construction, bool admitsStructural)
        {
            if (construction == null)
            {
                return;
            }

            if (!admitsStructural || !Enum.IsDefined(typeof(FrameConstruction), construction.Value))
            {
                throw new InvalidOperationException(BelowLineRejection);
            }
        }

        /// <summary>
        /// The CUSTOM cabeceras nested in a system document against the type of its rack. It is asked on the structural
        /// line only: below it a structural cabecera is already refused by its own read, with its own reason.
        /// </summary>
        internal static void CheckOneType(FrameConstruction? construction, bool admitsStructural,
            IEnumerable<RackFrameProjectDocument> customCabeceras)
        {
            if (!admitsStructural || customCabeceras == null)
            {
                return;
            }

            var structural = construction == FrameConstruction.StructuralBolted;
            if (customCabeceras.Any(cabecera => cabecera != null && cabecera.IsStructural() != structural))
            {
                throw new InvalidOperationException(MixedRejection);
            }
        }

        /// <summary>
        /// One cabecera nested in a system document. Below the line a structural one lands in the default read, which
        /// refuses it with its reason (ADR-0053); on the line it is read whole.
        /// </summary>
        internal static RackFrameConfiguration ReadCabecera(RackFrameProjectDocument header, bool admitsStructural)
            => admitsStructural && header?.IsStructural() == true
                ? header.ToLooseCabeceraConfiguration()
                : header?.ToConfiguration();
    }
}
