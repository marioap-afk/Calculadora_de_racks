using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json;
using System.Text.Json.Nodes;
using RackCad.Application.Bom;
using RackCad.Application.Catalogs;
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
                PickTowerViewKind.Lateral => (Section, -1),
                _ => throw new ArgumentOutOfRangeException(nameof(schematic), schematic.View, "Una vista de la torre sin palabra para su envoltura."),
            };
        }

        /// <summary>
        /// Lote 5: the view of a tower that the words of an envelope say, the inverse of <see cref="Of"/>: its kind and its level (the level
        /// only for a plan; 0 otherwise); <c>null</c> when the words are not of a tower or say a section this version does not know.
        /// </summary>
        public static (PickTowerViewKind View, int Level)? KindOf(string view, int section)
        {
            if (string.Equals(view, Section, StringComparison.OrdinalIgnoreCase)) return (PickTowerViewKind.Lateral, 0);
            if (string.Equals(view, Face, StringComparison.OrdinalIgnoreCase))
                return section == 0 ? (PickTowerViewKind.LeftFace, 0) : section == 1 ? (PickTowerViewKind.RightFace, 0) : null;
            if (string.Equals(view, LevelPlan, StringComparison.OrdinalIgnoreCase)) return section >= 1 ? (PickTowerViewKind.Plan, section) : null;
            if (string.Equals(view, Positions, StringComparison.OrdinalIgnoreCase)) return (PickTowerViewKind.Table, 0);
            if (string.Equals(view, Structure, StringComparison.OrdinalIgnoreCase)) return (PickTowerViewKind.Pieces, 0);
            return null;
        }

        /// <summary>
        /// How the window names a view of a tower by the words of its envelope (the tab «Propiedades» lists the views of a rack), with the
        /// captions of the page; <c>null</c> when the words are not of a tower.
        /// </summary>
        public static string LabelOf(string view, int section)
        {
            if (string.Equals(view, Section, StringComparison.OrdinalIgnoreCase)) return PickTowerSchematicBuilder.LateralCaption;
            if (string.Equals(view, Face, StringComparison.OrdinalIgnoreCase)) return section == 1 ? PickTowerFaceBuilder.RightCaption : PickTowerFaceBuilder.LeftCaption;
            if (string.Equals(view, LevelPlan, StringComparison.OrdinalIgnoreCase)) return PickTowerPlanBuilder.CaptionOf(section);
            if (string.Equals(view, Positions, StringComparison.OrdinalIgnoreCase)) return PickTowerTableBuilder.Caption;
            if (string.Equals(view, Structure, StringComparison.OrdinalIgnoreCase)) return PickTowerPiecesTableBuilder.Caption;
            return null;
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
        /// rack, the view and its section (<see cref="PickTowerViewWords"/>) and the design of the section. Like the payload builders of the
        /// other kinds (D-21, T-GRD-02), it takes the envelope the view had as a PARAMETER and passes it as it is to the composer: a new tower
        /// gives none (<c>null</c>), and the update of Lote 5 will give the real one, so the custom properties of the rack survive.
        /// </summary>
        public static string PayloadOf(string designJson, string rackId, string name, PickTowerSchematic schematic, RackEmbedDocument source = null)
        {
            if (string.IsNullOrWhiteSpace(designJson)) throw new ArgumentException("Falta el diseño de la torre.", nameof(designJson));
            if (string.IsNullOrWhiteSpace(rackId)) throw new ArgumentException("Falta la identidad de la torre.", nameof(rackId));
            var (view, section) = PickTowerViewWords.Of(schematic);
            var embed = RackEmbedComposer.Compose(source, RackEmbedDocument.KindPickTower, rackId, name, view, section, designJson);
            return new RackEmbedStore().Serialize(embed);
        }

        /// <summary>
        /// The design of an independent copy (RACKDUPLICAR): the same section with the name of the copy, so the copy never reopens with the
        /// name of its source. The unknown fields of the source survive.
        /// </summary>
        public static string Renamed(string designJson, string name)
        {
            Read(designJson); // never a copy of what is not a tower this version reads

            // The name and nothing else (review of Lote 4): the fields a later version added to a level or a lane survive too, under the version
            // that wrote them. The names are matched as the store reads them, ignoring case.
            var wrapper = JsonNode.Parse(designJson, documentOptions: new JsonDocumentOptions { CommentHandling = JsonCommentHandling.Skip, AllowTrailingCommas = true })!.AsObject();
            var tower = wrapper[KeyOf(wrapper, nameof(RackProjectDocument.PickTower))]!.AsObject();
            tower[KeyOf(tower, nameof(PickTowerDocument.Name))] = name;
            return wrapper.ToJsonString(new JsonSerializerOptions { WriteIndented = true });
        }

        private static string KeyOf(JsonObject node, string name) =>
            node.Select(member => member.Key).FirstOrDefault(key => string.Equals(key, name, StringComparison.OrdinalIgnoreCase)) ?? name;
    }

    /// <summary>
    /// I-79 (Lote 4, decision D-28): the BOM of a tower: the line of headers, as many times as the tower has lines, with the pieces of one line,
    /// the ones of the list of pieces of Lote 3. The column of the profile carries the block of the piece, which tells every size apart and is
    /// the one the Owner replaces. No weights and no prices (D-21). Lote 6 (decision D-50): after it, the beds of the lanes
    /// (<see cref="PickTowerBeds.Components"/>), each with its pieces when there is a catalog.
    /// </summary>
    public static class PickTowerBom
    {
        /// <summary>The category of the component.</summary>
        public const string LineCategory = "Línea de cabeceras";

        /// <summary>
        /// The BOM of a valid section; an invalid one throws <see cref="ArgumentException"/>, as its views do. Without a catalog the beds are
        /// counted without their pieces.
        /// </summary>
        public static BillOfMaterials Build(PickTowerSection section, RackCatalog catalog = null)
        {
            if (section == null) throw new ArgumentNullException(nameof(section));
            if (!PickTowerRules.IsValid(section)) throw new ArgumentException("El corte tiene errores: no se cuenta.", nameof(section));

            var structure = PickTowerStructure.Of(section);
            var pieces = PickTowerStructure.RowsOf(structure.Pieces)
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
            var components = new List<BomComponent> { line };
            components.AddRange(PickTowerBeds.Components(section, catalog));
            return new BillOfMaterials(components);
        }

        /// <summary>The length a quote counts of a piece: a header or a post is as long as it is tall; the beam and a separator, as long as they run.</summary>
        public static double LengthOf(PickTowerPiece piece) => piece.Kind switch
        {
            PickTowerPieceKind.PickHeader or PickTowerPieceKind.BeamHeader or PickTowerPieceKind.EdgePost => piece.Height,
            _ => piece.Width,
        };
    }
}
