using System;
using System.Collections.Generic;
using System.Linq;
using RackCad.Application.Catalogs;
using RackCad.Application.Drawing;
using RackCad.Application.Geometry;
using RackCad.Application.RackFrames;
using RackCad.Domain.RackFrames;
using RackCad.Domain.Systems.Dynamic;
using RackCad.Domain.Systems.Selective;

namespace RackCad.Application.Systems.Shared
{
    internal sealed class StructuralSeparatorException : RackOutputBlockedException
    {
        public StructuralSeparatorException(string message) : base(message) { }
    }

    /// <summary>Resolves the physical join before either view or the BOM consumes it.</summary>
    internal sealed class StructuralSeparator
    {
        private const string Planta = "PLANTA";
        private const string Lateral = "LATERAL";
        private readonly double platePeralte;
        private readonly Point2D troquel;
        private readonly string plantaBlock;
        private readonly string lateralBlock;

        private StructuralSeparator(double platePeralte, Point2D troquel, string plantaBlock, string lateralBlock)
        {
            this.platePeralte = platePeralte;
            this.troquel = troquel;
            this.plantaBlock = plantaBlock;
            this.lateralBlock = lateralBlock;
        }

        public static StructuralSeparator Resolve(RackCatalog catalog, FrameConstruction first, string firstPost,
            FrameConstruction second, string secondPost)
        {
            if (first == FrameConstruction.Formed && second == FrameConstruction.Formed)
            {
                return null;
            }
            if (first != second)
            {
                throw new StructuralSeparatorException("La unión entre una cabecera formada y una estructural requiere definir el montaje del separador.");
            }

            var firstProfile = catalog.StructuralPostProfiles.FindProfile(firstPost);
            var secondProfile = catalog.StructuralPostProfiles.FindProfile(secondPost);
            var firstPoint = catalog.ConnectionLayout.FindConnectionLayout(firstPost, StructuralCabeceraIds.PostTroquel, Lateral);
            var secondPoint = catalog.ConnectionLayout.FindConnectionLayout(secondPost, StructuralCabeceraIds.PostTroquel, Lateral);
            if (firstProfile?.Width is not > 0.0 || secondProfile?.Width is not > 0.0
                || firstPoint == null || secondPoint == null
                || Math.Abs(firstPoint.LocalY - secondPoint.LocalY) > 1e-6
                || Math.Abs(firstPoint.LocalX) > 1e-6 || Math.Abs(secondPoint.LocalX) > 1e-6)
            {
                throw new StructuralSeparatorException("Los postes del separador estructural requieren peraltes y troqueles laterales compatibles.");
            }

            var planta = SeparatorBlock(catalog, Planta);
            var lateral = SeparatorBlock(catalog, DynamicRackDefaults.SeparatorView);
            return new StructuralSeparator(Math.Min(firstProfile.Width, secondProfile.Width),
                new Point2D(firstPoint.LocalX, firstPoint.LocalY), planta, lateral);
        }

        public IReadOnlyList<double> Levels(double height, int? count = null, double? spacing = null,
            double maxSpacing = SeparatorLevelCalculator.MaxSpacing)
            => SeparatorLevelCalculator.Levels(height, troquel.Y, StructuralCabeceraIds.PostPitch, count, spacing, maxSpacing)
                .Where(level => level <= height).ToList();

        public HeaderBlockInstance InPlanta(Point2D postOrigin, double length)
        {
            var instance = Instance(Planta, plantaBlock, postOrigin, length);
            instance.DynamicParameters[StructuralCabeceraIds.SeparatorPlatePeralte] = platePeralte;
            return instance;
        }

        public HeaderBlockInstance InLateral(double postOriginX, double level, double length)
            => Instance(DynamicRackDefaults.SeparatorView, lateralBlock, new Point2D(postOriginX + troquel.X, level), length);

        private static HeaderBlockInstance Instance(string view, string block, Point2D anchor, double length)
        {
            var instance = new HeaderBlockInstance
            {
                Role = HeaderBlockRole.Separator,
                PieceId = StructuralCabeceraIds.Separator,
                BlockName = block,
                View = view,
                ConnectionAnchor = anchor,
                Insertion = anchor
            };
            instance.DynamicParameters[SelectiveRackDefaults.LengthParam] = length;
            return instance;
        }

        private static string SeparatorBlock(RackCatalog catalog, string view)
        {
            var id = StructuralCabeceraIds.Separator;
            var block = catalog.Blocks.FindBlock(id, view)?.BlockName;
            var point = catalog.ConnectionLayout.FindConnectionLayout(id, DynamicRackDefaults.SeparatorMatePoint, view);
            if (catalog.StructuralSpacerProfiles.FindProfile(id) == null || string.IsNullOrWhiteSpace(block)
                || point == null || Math.Abs(point.LocalX) > 1e-6 || Math.Abs(point.LocalY) > 1e-6)
            {
                throw new StructuralSeparatorException("Faltan el bloque o el origen de montaje del separador estructural en " + view + ".");
            }
            return block;
        }
    }
}
