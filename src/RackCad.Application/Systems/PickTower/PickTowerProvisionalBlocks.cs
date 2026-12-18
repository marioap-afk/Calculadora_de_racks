using System;
using System.Collections.Generic;

namespace RackCad.Application.Systems.PickTower
{
    /// <summary>
    /// I-79 (Lote 3, decision D-18): the blocks of the structure of the tower that nobody has drawn yet. Each one has a name in the style of the
    /// catalog (<c>pieza_VISTA</c>) with its size in it, such as <c>TORRE_CABECERA_PARA_PICKEO_50_X_305_LATERAL</c>, and a provisional geometry
    /// in its own coordinates: the lower left corner of the piece at the origin, X along the depth of the tower, Y up. When the drawing or the
    /// library of blocks has a block of that name, AutoCAD draws that one and this geometry is not used: the Owner replaces a block by drawing it,
    /// without touching the code. The Plugin never redefines a block that exists. The list for the Owner is
    /// <c>docs/automation/evidence/I-79-bloques-provisionales.md</c>.
    /// </summary>
    public static class PickTowerProvisionalBlocks
    {
        /// <summary>What every name starts with.</summary>
        public const string Prefix = "TORRE_";

        /// <summary>The view every block of Lote 3 is drawn in.</summary>
        public const string LateralSuffix = "_LATERAL";

        /// <summary>The name of the block of a piece of that kind and size (inches, up to two decimals).</summary>
        public static string NameOf(PickTowerPieceKind kind, double width, double height) => Prefix + kind switch
        {
            PickTowerPieceKind.PickHeader => "CABECERA_PARA_PICKEO_" + Size(width) + "_X_" + Size(height),
            PickTowerPieceKind.BeamHeader => "CABECERA_SOBRE_VIGA_" + Size(width) + "_X_" + Size(height),
            PickTowerPieceKind.EdgePost => "POSTE_DE_ORILLA_DE_TUNEL_" + Size(width) + "_X_" + Size(height),
            PickTowerPieceKind.TunnelBeam => "VIGA_DE_TUNEL_" + Size(height) + "_X_" + Size(width),
            _ => "SEPARADOR_DE_CABECERA_" + Size(width),
        } + LateralSuffix;

        /// <summary>
        /// The provisional geometry of a piece, in its own coordinates, with the roles of the schematic (structure, on layer 0 «por bloque»):
        /// <list type="bullet">
        /// <item>a header: its two posts, a horizontal 8" above the floor and one 8" under its top, and a diagonal per panel, alternating;</item>
        /// <item>the post at the edge of the tunnel: its outline and its middle line;</item>
        /// <item>the beam: its outline and the inner lines of its two flanges;</item>
        /// <item>a separator: its outline.</item>
        /// </list>
        /// </summary>
        public static IReadOnlyList<PickTowerCurve> CurvesOf(PickTowerPieceKind kind, double width, double height)
        {
            var curves = new List<PickTowerCurve>();
            if (!(width > 0) || !(height > 0) || double.IsInfinity(width) || double.IsInfinity(height)) return curves;
            switch (kind)
            {
                case PickTowerPieceKind.PickHeader:
                case PickTowerPieceKind.BeamHeader:
                    AddFrame(curves, width, height);
                    break;
                case PickTowerPieceKind.EdgePost:
                    curves.Add(PickTowerShapes.Box(PickTowerSchematicRole.Post, 0, 0, width, height));
                    curves.Add(PickTowerShapes.Line(PickTowerSchematicRole.Post, width / 2, 0, width / 2, height));
                    break;
                case PickTowerPieceKind.TunnelBeam:
                    var flange = Math.Min(0.5, height / 10);
                    curves.Add(PickTowerShapes.Box(PickTowerSchematicRole.Beam, 0, 0, width, height));
                    curves.Add(PickTowerShapes.Line(PickTowerSchematicRole.Beam, 0, flange, width, flange));
                    curves.Add(PickTowerShapes.Line(PickTowerSchematicRole.Beam, 0, height - flange, width, height - flange));
                    break;
                default:
                    curves.Add(PickTowerShapes.Box(PickTowerSchematicRole.Beam, 0, 0, width, height));
                    break;
            }

            return curves;
        }

        /// <summary>The most diagonals a provisional header draws.</summary>
        public const int MaxPanels = 100;

        // A header: two posts and the lattice between them, panels about as tall as the header is wide inside.
        private static void AddFrame(List<PickTowerCurve> curves, double width, double height)
        {
            var post = Math.Min(3, width / 4);
            curves.Add(PickTowerShapes.Box(PickTowerSchematicRole.Post, 0, 0, post, height));
            curves.Add(PickTowerShapes.Box(PickTowerSchematicRole.Post, width - post, 0, width, height));
            var bottom = Math.Min(8, height / 4);
            var top = height - bottom;
            if (!(top > bottom)) return;
            curves.Add(PickTowerShapes.Line(PickTowerSchematicRole.Post, post, bottom, width - post, bottom));
            curves.Add(PickTowerShapes.Line(PickTowerSchematicRole.Post, post, top, width - post, top));
            var clear = Math.Max(width - 2 * post, 1);
            var panels = (int)Math.Min(MaxPanels, Math.Max(1, Math.Round((top - bottom) / clear)));
            var panel = (top - bottom) / panels;
            for (var k = 0; k < panels; k++)
            {
                var fromLeft = k % 2 == 0;
                curves.Add(PickTowerShapes.Line(PickTowerSchematicRole.Post, fromLeft ? post : width - post, bottom + k * panel,
                    fromLeft ? width - post : post, bottom + (k + 1) * panel));
            }
        }

        // Inches with up to two decimals and a point, as the catalog writes sizes (POSTE_CPS_3_X_5.21).
        private static string Size(double value) => PickTowerNumbers.Plain(value);
    }
}
