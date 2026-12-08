using System;
using System.Linq;
using System.Collections.Generic;
using RackCad.Application.Catalogs;
using RackCad.Application.Drawing;
using RackCad.Application.Geometry;
using RackCad.Application.Systems.Shared;
using RackCad.Domain.Systems.Selective;
using RackCad.Domain.RackFrames;

namespace RackCad.Application.RackFrames
{
    /// <summary>Explicit dispatch for rack systems that support both header constructions.</summary>
    internal static class SystemCabecera
    {
        public static StructuralCabeceraModel ResolveStructural(RackFrameConfiguration header, RackCatalog catalog)
        {
            var resolved = LooseCabecera.Resolve(header, catalog);
            if (!resolved.IsResolved)
            {
                throw new RackOutputBlockedException(LooseCabecera.Reason(resolved.Reasons));
            }
            return resolved.Model;
        }

        public static string AppendFrontal(ICollection<HeaderBlockInstance> result, RackFrameConfiguration header,
            RackCatalog catalog, Point2D origin, PostSide side, bool drawPlate)
        {
            const string view = "FRONTAL";
            var model = ResolveStructural(header, catalog);
            var definition = model.Posts.Single(post => post.Side == side);
            Add(HeaderBlockRole.Post, definition.PostId, header.Height, origin);
            if (!string.IsNullOrWhiteSpace(definition.ReinforcementId))
            {
                Add(HeaderBlockRole.Post, definition.ReinforcementId, definition.ReinforcementHeight, origin);
            }
            if (drawPlate)
            {
                var mate = catalog.ConnectionLayout.FindConnectionLayout(definition.BasePlateId, StructuralCabeceraIds.BasePlateMount, view);
                if (mate == null)
                {
                    throw new RackOutputBlockedException("Falta el montaje frontal de la placa base " + definition.BasePlateId + ".");
                }
                Add(HeaderBlockRole.BasePlate, definition.BasePlateId, 0.0,
                    new Point2D(origin.X - mate.LocalX, origin.Y - mate.LocalY), definition.BasePlatePeralte);
            }
            return definition.BasePlateId;

            void Add(HeaderBlockRole role, string id, double length, Point2D insertion, double? peralte = null)
            {
                var block = catalog.Blocks.FindBlock(id, view)?.BlockName;
                if (string.IsNullOrWhiteSpace(block))
                {
                    throw new RackOutputBlockedException("Falta el bloque frontal de " + id + ".");
                }
                var instance = new HeaderBlockInstance
                {
                    Role = role,
                    PieceId = id,
                    BlockName = block,
                    View = view,
                    Insertion = insertion,
                    ConnectionAnchor = origin
                };
                if (length > 0.0)
                {
                    instance.DynamicParameters[SelectiveRackDefaults.LengthParam] = length;
                }
                if (peralte.HasValue)
                {
                    instance.DynamicParameters[SelectiveRackDefaults.PeralteParam] = peralte.Value;
                }
                result.Add(instance);
            }
        }

        public static double BasePlatePeralte(RackCatalog catalog, string postId, string plateId)
            => StructuralCabeceraResolver.BasePlatePeralte(postId, catalog.StructuralBasePlates.FindBasePlate(plateId)) ?? 0.0;

        public static string StructuralPost(RackCatalog catalog, double peralte, string preferred = null)
            => RackHeaderPosts.Select(catalog, FrameConstruction.StructuralBolted, preferred, peralte)?.Id;

        /// <summary>
        /// The template a SYSTEM builds its standard structural cabecera from: the first one of the catalog it was
        /// given, which is also the one the cabecera editor proposes. Null when the catalog has none.
        /// </summary>
        public static StructuralHeaderTemplate DefaultTemplate(RackCatalog catalog)
            => catalog?.StructuralHeaderTemplates?.FirstOrDefault(template => template != null);

        public static RackFrameConfiguration BuildStructural(RackCatalog catalog, string postId, double height, double depth)
        {
            var template = DefaultTemplate(catalog);
            if (template == null)
            {
                throw new RackOutputBlockedException("Falta la plantilla de configuración de la cabecera estructural.");
            }

            var factory = new RackFrameConfigurationFactory(catalog);
            if (!factory.TryBuildStructural(template, height, depth, out var header, out var reason, leftPostId: postId))
            {
                throw new RackOutputBlockedException(reason);
            }
            return header;
        }
    }
}
