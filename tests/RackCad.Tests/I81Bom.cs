using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using RackCad.Application.Bom;
using RackCad.Application.Persistence;
using RackCad.Application.ProjectVariables;
using RackCad.Application.RackFrames;
using RackCad.Application.StructuralSections;
using RackCad.Application.Systems.Cantilever;
using RackCad.Application.Systems.Dynamic;
using RackCad.Application.Systems.FlowBed;
using RackCad.Application.Systems.PushBack;
using RackCad.Application.Systems.Selective;

namespace RackCad.Tests
{
    /// <summary>I-81 N-20: the BOM of the racks of a drawing in memory, from the design of their views and with the same steps as each kind in production.</summary>
    internal static class I81Bom
    {
        private static readonly StructuralSectionCatalog Sections = new CsvStructuralSectionCatalogProvider(Application.Catalogs.CatalogDirectory.Resolve()).Load();

        public static BomAuthorityResult Authority(I81Drawing drawing, string rackId)
            => BomAuthoredAuthority.Resolve(rackId, drawing.Definitions
                .Select(definition => (definition, embed: RackRenameEnvelopeOf(definition)))
                .Where(view => string.Equals(view.embed?.Id, rackId, StringComparison.OrdinalIgnoreCase))
                .Select(view => ProjectVariableScanProjection.Project(view.definition.Key, view.embed, view.definition.ReferenceLayers.Count)).ToList());

        public static BillOfMaterials Of(RackEmbedDocument embed)
        {
            var catalog = I81RenameKit.Catalog;
            switch (embed.Kind)
            {
                case I81RenameKit.Selective:
                    return SelectiveBomBuilder.Build(new SelectiveGeometryResolver().Resolve(new SelectivePalletDesignStore().Deserialize(embed.Design).ToDomain(), catalog), catalog);
                case I81RenameKit.Dynamic:
                    return SystemBomBuilder.Build(new DynamicRackSystemResolver(catalog).Resolve(new RackProjectStore().Deserialize(embed.Design).DynamicDesign).System, catalog);
                case I81RenameKit.PushBack:
                    return PushBackBomBuilder.Build(new PushBackResolver(catalog).Resolve(new RackProjectStore().Deserialize(embed.Design).PushBackDesign), catalog);
                case I81RenameKit.Cabecera:
                    return LooseCabecera.BuildBom(LooseCabecera.Read(embed.Design).Header, catalog, out _);
                case I81RenameKit.Cama:
                    return FlowBedBomBuilder.Build(new FlowBedLateralBuilder().Build(new FlowBedConfigurationStore().Deserialize(embed.Design), catalog), catalog);
                default:
                    return CantileverLineBomBuilder.Build(new CantileverLineEditorAssembler(Sections).Build(new RackProjectStore().Deserialize(embed.Design).CantileverLineDesign).Line);
            }
        }

        /// <summary>The total of the drawing: each rack once, with its copies and its name.</summary>
        public static ConsolidatedBom Total(I81Drawing drawing)
            => ConsolidatedBomBuilder.Build(drawing.Definitions.GroupBy(definition => RackRenameEnvelopeOf(definition).Id, StringComparer.OrdinalIgnoreCase).Select(rack =>
            {
                var embed = RackRenameEnvelopeOf(rack.First());
                return new ConsolidatedRackBom { Name = embed.Name, Kind = I81RenameKit.SystemName(embed.Kind), Copies = rack.Max(definition => definition.ReferenceLayers.Count), Bom = Of(embed) };
            }));

        /// <summary>Every component and piece with its numbers, to compare two bills whole.</summary>
        public static string Text(BillOfMaterials bom)
            => string.Join("\n", bom.Components.Select(component => string.Join("|", component.Category, component.ProfileId, component.Description, Number(component.Length), component.Quantity) + " : "
                + string.Join("; ", component.Pieces.Select(Line)))) + "\n" + string.Join("\n", bom.Lines.Select(Line));

        private static string Line(BomLine line) => string.Join("|", line.Category, line.ProfileId, line.Description, Number(line.Length), line.Quantity);

        private static string Number(double value) => value.ToString("R", CultureInfo.InvariantCulture);

        private static RackEmbedDocument RackRenameEnvelopeOf(I81Drawing.Definition definition) => Application.Renaming.RackRenameEnvelope.Read(definition.Payload);
    }
}
