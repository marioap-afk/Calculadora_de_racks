using System;
using System.Collections.Generic;
using System.Linq;
using RackCad.Application.Bom;
using RackCad.Application.Persistence;
using RackCad.Domain.Systems.PickTower;
using RackCad.Domain.Systems.Shared;

namespace RackCad.Application.Systems.PickTower
{
    /// <summary>
    /// I-79 (Lote 4, ADR-0073, decision D-26): the words that say which view of a tower a block is, in the envelope of each view. They are
    /// the tower's own: no other rack uses them, so the code shared by the racks never takes a view of the tower for one of a rack (the
    /// «planta» of a rack is its footprint, and «Llevar al almacén» looks for it by that word). FROZEN from the first persistence.
    /// </summary>
    public static class PickTowerViewWords
    {
        /// <summary>The lateral: the cross-section of the tower.</summary>
        public const string Section = "corte";

        /// <summary>A face along the tower; its section is 0 for the left one and 1 for the right one.</summary>
        public const string Face = "cara";

        /// <summary>The plan of one level; its section is the number of the level, 1 at the floor.</summary>
        public const string LevelPlan = "planta-nivel";

        /// <summary>The table of positions.</summary>
        public const string Positions = "posiciones";

        /// <summary>The table of the pieces of the structure.</summary>
        public const string Structure = "estructura";

        /// <summary>The view and the section that the envelope of a view of the tower says.</summary>
        public static (string View, int Section) Of(PickTowerSchematic schematic)
        {
            if (schematic == null) throw new ArgumentNullException(nameof(schematic));
            return schematic.View switch
            {
                PickTowerViewKind.LeftFace => (Face, 0),
                PickTowerViewKind.RightFace => (Face, 1),
                PickTowerViewKind.Plan => (LevelPlan, schematic.Level),
                PickTowerViewKind.Table => (Positions, -1),
                PickTowerViewKind.Pieces => (Structure, -1),
                _ => (Section, -1),
            };
        }
    }

    /// <summary>
    /// I-79 (Lote 4, ADR-0073, decision D-25): the design a tower carries in the envelope of each of its views, and how it is read back. As in
    /// Cantilever, the design is the design wrapper (<see cref="RackProjectDocument"/>, <c>Kind = PickTower</c>) with the cross-section in its
    /// slot <c>PickTower</c>, written by <see cref="RackProjectStore"/>. Every view of one insertion carries the SAME envelope but for its view
    /// and section.
    /// </summary>
    public static class PickTowerDesign
    {
        /// <summary>The design wrapper of <paramref name="section"/> as JSON; <paramref name="source"/>, a project read before, keeps its unknown fields.</summary>
        public static string JsonOf(PickTowerSection section, RackProject source = null)
        {
            if (section == null) throw new ArgumentNullException(nameof(section));
            return new RackProjectStore().Serialize(RackProject.ForPickTower(section).WithSourceMetadataFrom(source));
        }

        /// <summary>
        /// The project of a tower read from the design of its envelope. A design that is not a tower, a document of a later major, a field
        /// missing and a section the rules refuse all throw <see cref="InvalidOperationException"/>: a tower is never read as something else.
        /// </summary>
        public static RackProject Read(string designJson)
        {
            RackProject project;
            try
            {
                project = new RackProjectStore().Deserialize(designJson);
            }
            catch (ArgumentException ex)
            {
                throw new InvalidOperationException(ex.Message, ex);
            }

            if (project == null || project.Kind != RackSystemKind.PickTower || project.PickTowerSection == null)
                throw new InvalidOperationException("Los datos del rack no son de una torre de picking.");
            return project;
        }

        /// <summary>
        /// The envelope of one view of a tower, as the JSON written in its block: the kind <c>picktower</c>, the identity and the name of the
        /// rack, the view and its section (<see cref="PickTowerViewWords"/>) and the design of the section.
        /// </summary>
        public static string PayloadOf(string designJson, string rackId, string name, PickTowerSchematic schematic)
        {
            if (string.IsNullOrWhiteSpace(designJson)) throw new ArgumentException("Falta el diseño de la torre.", nameof(designJson));
            if (string.IsNullOrWhiteSpace(rackId)) throw new ArgumentException("Falta la identidad de la torre.", nameof(rackId));
            var (view, section) = PickTowerViewWords.Of(schematic);
            var embed = RackEmbedComposer.Compose(null, RackEmbedDocument.KindPickTower, rackId, name, view, section, designJson);
            return new RackEmbedStore().Serialize(embed);
        }

        /// <summary>
        /// The design of an independent copy (RACKDUPLICAR): the same section with the name of the copy, so the copy never reopens with the
        /// name of its source. The unknown fields of the source survive.
        /// </summary>
        public static string Renamed(string designJson, string name)
        {
            var project = Read(designJson);
            return JsonOf(project.PickTowerSection with { Name = name }, project);
        }
    }

    /// <summary>
    /// I-79 (Lote 4, decision D-28): the BOM of a tower: ONE component, the line of headers, as many times as the tower has lines, with the
    /// pieces of one line, the ones of the list of pieces of Lote 3. The column of the profile carries the block of the piece, which tells
    /// every size apart and is the one the Owner replaces. No weights and no prices (D-21).
    /// </summary>
    public static class PickTowerBom
    {
        /// <summary>The category of the component.</summary>
        public const string LineCategory = "Línea de cabeceras";

        /// <summary>The BOM of a valid section; an invalid one throws <see cref="ArgumentException"/>, as its views do.</summary>
        public static BillOfMaterials Build(PickTowerSection section)
        {
            if (section == null) throw new ArgumentNullException(nameof(section));
            if (!PickTowerRules.IsValid(section)) throw new ArgumentException("El corte tiene errores: no se cuenta.", nameof(section));

            var structure = PickTowerStructure.Of(section);
            var pieces = structure.Pieces
                .GroupBy(piece => piece.BlockName, StringComparer.Ordinal)
                .Select(group => (Piece: group.First(), Count: group.Count()))
                .OrderBy(row => row.Piece.Kind)
                .ThenBy(row => row.Piece.Width)
                .ThenBy(row => row.Piece.Height)
                .Select(row => new BomLine
                {
                    Category = PickTowerStructure.NameOf(row.Piece.Kind),
                    ProfileId = row.Piece.BlockName,
                    Description = PickTowerStructure.NameOf(row.Piece.Kind) + " " + PickTowerStructure.SizeOf(row.Piece),
                    Length = LengthOf(row.Piece),
                    Quantity = row.Count,
                })
                .ToList();

            var line = new BomComponent
            {
                Category = LineCategory,
                ProfileId = null,
                Description = "Línea de cabeceras de la torre (" + PickTowerNumbers.Inches(section.TotalDepth) + " de fondo)",
                Length = section.TotalDepth,
                Quantity = structure.Lines,
                Pieces = pieces,
            };
            return new BillOfMaterials(new List<BomComponent> { line });
        }

        /// <summary>The length a quote counts of a piece: a header or a post is as long as it is tall; the beam and a separator, as long as they run.</summary>
        public static double LengthOf(PickTowerPiece piece) => piece.Kind switch
        {
            PickTowerPieceKind.PickHeader or PickTowerPieceKind.BeamHeader or PickTowerPieceKind.EdgePost => piece.Height,
            _ => piece.Width,
        };
    }
}
