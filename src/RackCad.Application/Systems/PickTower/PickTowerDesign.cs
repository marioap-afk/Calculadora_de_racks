using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json;
using System.Text.Json.Nodes;
using RackCad.Application.BomItems;
using RackCad.Application.Persistence;
using RackCad.Domain.Systems.PickTower;
using RackCad.Domain.Systems.Shared;

namespace RackCad.Application.Systems.PickTower
{
    /// <summary>
    /// I-79 (Lote 4, ADR-0073, decision D-26): the words that say which view of a tower a block is, in the envelope of each view. They are
    /// the tower's own: no other rack uses them, so the code shared by the racks never takes a view of the tower for one of a rack (the
    /// «planta» of a rack is its footprint, and «Llevar al almacén» looks for it by that word). FROZEN from the first persistence; since Lote 7
    /// (ADR-0076) the section of a cut is the number of its front.
    /// </summary>
    public static class PickTowerViewWords
    {
        public const string Section = "corte";

        public const string Face = "cara";

        public const string LevelPlan = "planta-nivel";

        public const string Positions = "posiciones";

        public const string Structure = "estructura";

        /// <summary>The view and the section that the envelope of a view of the tower says.</summary>
        public static (string View, int Section) Of(PickTowerViewKey key) => key.Kind switch
        {
            PickTowerViewKind.Section => (Section, key.Number),
            PickTowerViewKind.Face => (Face, key.Number),
            PickTowerViewKind.LevelPlan => (LevelPlan, key.Number),
            PickTowerViewKind.Positions => (Positions, -1),
            PickTowerViewKind.Structure => (Structure, -1),
            _ => throw new ArgumentOutOfRangeException(nameof(key), key, "Una vista de la torre sin palabra para su envoltura."),
        };

        /// <summary>The inverse of <see cref="Of"/>; null when the words are not of a tower or say a section this version does not know.</summary>
        public static PickTowerViewKey? KeyOf(string view, int section)
        {
            bool Is(string word) => string.Equals(view, word, StringComparison.OrdinalIgnoreCase);
            if (Is(Section)) return section >= 1 ? new PickTowerViewKey(PickTowerViewKind.Section, section) : null;
            if (Is(Face)) return section == 0 || section == 1 ? new PickTowerViewKey(PickTowerViewKind.Face, section) : null;
            if (Is(LevelPlan)) return section >= 1 ? new PickTowerViewKey(PickTowerViewKind.LevelPlan, section) : null;
            if (Is(Positions)) return new PickTowerViewKey(PickTowerViewKind.Positions, -1);
            if (Is(Structure)) return new PickTowerViewKey(PickTowerViewKind.Structure, -1);
            return null;
        }

        /// <summary>How the window names a view of a tower by the words of its envelope; null when the words are not of a tower.</summary>
        public static string LabelOf(string view, int section) => KeyOf(view, section) is PickTowerViewKey key ? PickTowerViews.CaptionOf(key) : null;
    }

    /// <summary>
    /// I-79 (Lote 4, ADR-0073; Lote 7, ADR-0076): the design a tower carries in the envelope of each of its views, and how it is read back. It
    /// is the design wrapper (<see cref="RackProjectDocument"/>, <c>Kind = PickTower</c>) with the tower in its slot <c>PickTower</c>, written by
    /// <see cref="RackProjectStore"/>. Every view of one insertion carries the SAME envelope but for its view and section.
    /// </summary>
    public static class PickTowerDesign
    {
        /// <summary>
        /// The design wrapper of <paramref name="rack"/> as JSON; <paramref name="source"/>, a project read before, keeps its unknown fields and the
        /// calculated items of its BOM (Lote 9); <paramref name="items"/> are the ones of a new tower.
        /// </summary>
        public static string JsonOf(PickTowerRack rack, RackProject source = null, IReadOnlyList<BomItemDocument> items = null)
        {
            if (rack == null) throw new ArgumentNullException(nameof(rack));
            var project = RackProject.ForPickTower(rack);
            if (items != null) project.WithBomItems(items);
            return new RackProjectStore().Serialize(project.WithSourceMetadataFrom(source));
        }

        /// <summary>
        /// The project of a tower read from the design of its envelope. A design that is not a tower, a document of another major, a field
        /// missing and a tower the rules refuse all throw <see cref="InvalidOperationException"/>: a tower is never read as something else. One of
        /// the first test versions says what to do with it.
        /// </summary>
        public static RackProject Read(string designJson)
        {
            RackProject project;
            try
            {
                project = new RackProjectStore().Deserialize(designJson);
            }
            catch (Exception ex) when (ex is ArgumentException or InvalidOperationException)
            {
                if (PickTowerDocument.IsFirstSchema(designJson)) throw new InvalidOperationException(PickTowerDocument.FirstSchemaText, ex);
                if (ex is ArgumentException) throw new InvalidOperationException(ex.Message, ex);
                throw;
            }

            if (project == null || project.Kind != RackSystemKind.PickTower || project.PickTower == null)
                throw new InvalidOperationException("Los datos del rack no son de una torre de picking.");
            return project;
        }

        /// <summary>
        /// The envelope of one view of a tower, as the JSON written in its block: the kind <c>picktower</c>, the identity and the name of the
        /// rack, the view and its section (<see cref="PickTowerViewWords"/>) and the design of the tower. Like the payload builders of the
        /// other kinds (D-21, T-GRD-02), it takes the envelope the view had as a PARAMETER and passes it as it is to the composer: a new tower
        /// gives none (<c>null</c>), and the update gives the real one, so the custom properties of the rack survive.
        /// </summary>
        public static string PayloadOf(string designJson, string rackId, string name, PickTowerViewKey key, RackEmbedDocument source = null)
        {
            if (string.IsNullOrWhiteSpace(designJson)) throw new ArgumentException("Falta el diseño de la torre.", nameof(designJson));
            if (string.IsNullOrWhiteSpace(rackId)) throw new ArgumentException("Falta la identidad de la torre.", nameof(rackId));
            var (view, section) = PickTowerViewWords.Of(key);
            var embed = RackEmbedComposer.Compose(source, RackEmbedDocument.KindPickTower, rackId, name, view, section, designJson);
            return new RackEmbedStore().Serialize(embed);
        }

        /// <summary>
        /// The design of an independent copy (RACKDUPLICAR): the same tower with the name of the copy, so the copy never reopens with the
        /// name of its source. The unknown fields of the source survive.
        /// </summary>
        public static string Renamed(string designJson, string name)
        {
            Read(designJson); // never a copy of what is not a tower this version reads

            // The name and nothing else (review of Lote 4): the fields a later version added deeper inside survive too, under the version that
            // wrote them. The names are matched as the store reads them, ignoring case.
            var wrapper = JsonNode.Parse(designJson, documentOptions: new JsonDocumentOptions { CommentHandling = JsonCommentHandling.Skip, AllowTrailingCommas = true })!.AsObject();
            var tower = wrapper[KeyOf(wrapper, nameof(RackProjectDocument.PickTower))]!.AsObject();
            tower[KeyOf(tower, nameof(PickTowerDocument.Name))] = name;
            return wrapper.ToJsonString(new JsonSerializerOptions { WriteIndented = true });
        }

        private static string KeyOf(JsonObject node, string name) =>
            node.Select(member => member.Key).FirstOrDefault(key => string.Equals(key, name, StringComparison.OrdinalIgnoreCase)) ?? name;
    }
}
