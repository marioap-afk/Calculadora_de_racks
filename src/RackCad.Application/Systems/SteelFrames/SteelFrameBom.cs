using System;
using System.Collections.Generic;
using System.Linq;
using RackCad.Application.Bom;
using RackCad.Application.StructuralSections;
using RackCad.Application.Systems.SteelBeams;
using RackCad.Application.Systems.SteelColumns;
using RackCad.Domain.Systems.SteelFrames;

namespace RackCad.Application.Systems.SteelFrames
{
    /// <summary>
    /// I-88 (ADR-0087): the BOM of a frame: its two columns and its beam, each one as its own page counts it (<see cref="SteelColumnBom"/>, <see cref="SteelBeamBom"/>), so a column of a
    /// frame and a loose one that are the same piece have the same mark. Two equal columns are one item of two. The frame counts nothing of its own.
    /// </summary>
    public static class SteelFrameBom
    {
        public static BillOfMaterials Build(SteelFrame frame, StructuralSectionCatalog catalog)
        {
            if (SteelFrameRules.ErrorsOf(frame, catalog).FirstOrDefault() is string error) throw new InvalidOperationException(error);
            return Build(SteelFrameParts.Of(frame, catalog), catalog);
        }

        /// <summary>The same of the pieces of a frame that can be drawn.</summary>
        public static BillOfMaterials Build(SteelFrameParts parts, StructuralSectionCatalog catalog)
        {
            BomComponent ColumnOf(SteelFramePlacedSide side) => SteelColumnBom.Build(side.Own, catalog).Components.Single();
            var (left, right) = (ColumnOf(parts.Left), ColumnOf(parts.Right));
            // The anchors are not of the piece, but its base plate says which ones it is for.
            var areSame = left.ProfileId == right.ProfileId && Math.Abs(left.Length - right.Length) < 1e-6 && parts.Left.Side.Column.Base?.AnchorDiameter == parts.Right.Side.Column.Base?.AnchorDiameter;
            if (areSame) left.Quantity = 2;
            return new BillOfMaterials((areSame ? new[] { left } : new[] { left, right }).Append(SteelBeamBom.Build(parts.Beam.Beam, catalog).Components.Single()).ToArray());
        }

        /// <summary>«Columnas W12X65, viga W18X35, placa de extremo con cartabón»: a frame in one line, without its measures.</summary>
        public static string DescriptionOf(SteelFrameParts parts)
        {
            var check = new SteelFrameCheck(parts);
            static string Lower(string text) => char.ToLowerInvariant(text[0]) + text.Substring(1);
            string Two(Func<bool, string> of) => of(false) == of(true) ? of(false) : of(false) + " y " + of(true);
            return "Columnas " + Two(isRight => parts.SideAt(isRight).Section.Designation) + ", viga " + parts.Beam.Section.Designation + ", "
                + Two(isRight => check.At(isRight).Fits && SteelFrameJoints.KindOf(check.At(isRight)) is { } kind ? Lower(SteelFrameJoints.LabelOf(kind)) : "unión sin arreglar");
        }
    }
}
