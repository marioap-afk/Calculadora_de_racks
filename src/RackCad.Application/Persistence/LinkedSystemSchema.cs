namespace RackCad.Application.Persistence
{
    /// <summary>
    /// ADR-0064 §3 — the schema LINE of a wrapper whose Dinámico has a field governed by a project variable. A build of before this lot does not
    /// know the links: it would read the rack, keep its numbers and drop the links on the first save. On this line it refuses the design with the
    /// message <see cref="SchemaGuard"/> already has, as it does with the structural cabeceras (ADR-0054).
    /// <para>
    /// The line is entered by the first link and never left. It is above the structural one, and what that one admits it admits too.
    /// </para>
    /// </summary>
    public static class LinkedSystemSchema
    {
        public const int Major = 4;

        public const string Version = "4.0";

        /// <summary>The version a WRAPPER is written with: the line of the links, the structural one or the one it had.</summary>
        public static string ResolveWrapperWriteVersion(string storedVersion, bool carriesStructuralCabeceras, bool carriesLinks)
            => carriesLinks || SchemaVersionPolicy.MajorOf(storedVersion) == Major
                ? SchemaVersionPolicy.ResolveWriteVersion(storedVersion, Version)
                : StructuralSystemSchema.ResolveWrapperWriteVersion(storedVersion, carriesStructuralCabeceras);
    }
}
