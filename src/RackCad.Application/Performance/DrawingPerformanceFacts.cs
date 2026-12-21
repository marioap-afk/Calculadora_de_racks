#nullable enable
using System;
using System.Collections.Generic;

namespace RackCad.Application.Performance
{
    /// <summary>
    /// What the plugin read of ONE block definition of the drawing (I-82, «Rendimiento»): plain values, so the rules that decide what may be
    /// erased live here, pure and tested, and the plugin only reads. <see cref="EntityCount"/> is the content of the definition, counted once
    /// however many references it has; <see cref="ReferenceCount"/> is how many references point to it, never added to the content.
    /// </summary>
    public sealed record BlockDefinitionFact(
        string Handle,
        string Name,
        bool IsLayout = false,
        bool IsAnonymous = false,
        bool IsDynamic = false,
        bool IsXref = false,
        bool IsDependent = false,
        bool HasAttributeDefinitions = false,
        bool HasExtensionDictionary = false,
        bool HasXData = false,
        bool IsPurgeable = false,
        int ReferenceCount = 0,
        int EntityCount = 0,
        int NestedReferenceCount = 0,
        int UnknownEntityCount = 0,
        int EntitiesWithData = 0);

    /// <summary>One space of the drawing (model or a layout): its own entities, the block references among them included.</summary>
    public sealed record DrawingSpaceFact(string Name, bool IsModel, int EntityCount, int BlockReferenceCount);

    /// <summary>One table of named resources (layers, line types, styles…): how many there are and how many AutoCAD says nothing uses.</summary>
    public sealed record DrawingTableFact(string Label, int Total, int Unused);

    /// <summary>
    /// How sure the analysis is of which blocks belong to the RackCad library. Without knowing it nothing is offered for erasing: a block of
    /// the library with no references in this drawing is still the one the next rack will use.
    /// </summary>
    public enum LibraryNamesState
    {
        /// <summary>The catalogue loaded, and the block library was read (or none is configured).</summary>
        Known,

        /// <summary>The catalogue of RackCad loaded empty or failed: its block names are not known.</summary>
        CatalogUnknown,

        /// <summary>A block library is configured but could not be read.</summary>
        LibraryUnreadable,
    }

    /// <summary>The state of the file of the drawing, as AutoCAD and the disk say it.</summary>
    public sealed record DrawingFileFact(
        string DrawingName,
        string? SavedPath,
        long? SavedBytes,
        bool HasUnsavedChanges,
        bool IsReadOnly);

    /// <summary>Everything one analysis read of the drawing. Nothing in it was changed to read it.</summary>
    public sealed record DrawingPerformanceFacts(
        DrawingFileFact File,
        IReadOnlyList<DrawingSpaceFact> Spaces,
        IReadOnlyList<BlockDefinitionFact> Blocks,
        IReadOnlyList<DrawingTableFact> Tables,
        IReadOnlyCollection<string> LibraryNames,
        LibraryNamesState LibraryState,
        IReadOnlyCollection<string> NamesInRackCadData,
        DateTime ReadAt);
}
