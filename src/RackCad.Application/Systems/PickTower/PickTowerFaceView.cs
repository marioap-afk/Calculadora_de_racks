using System;
using System.Collections.Generic;
using RackCad.Domain.Systems.PickTower;

namespace RackCad.Application.Systems.PickTower
{
    /// <summary>
    /// I-79 (Lote 2, decision D-14): what a lane does at an outer face of the tower. <see cref="Load"/>: the lane starts at this face and is
    /// loaded there. <see cref="LoadAndUnload"/>: a Push Back, loaded and unloaded by the same face. <see cref="Unload"/>: a Dinámico or a
    /// picking cell that crosses the tower and is unloaded at this face. <see cref="Back"/>: a Push Back that crosses the tower; this face is
    /// its back, it is used by the other one.
    /// </summary>
    public enum PickTowerFaceUse
    {
        None,
        Load,
        LoadAndUnload,
        Unload,
        Back,
    }

    /// <summary>I-79 (Lote 2): the lane of a level that reaches an outer face, and what it does there; <see cref="Lane"/> is null with no lane.</summary>
    public sealed record PickTowerFaceLane(PickTowerLane Lane, PickTowerFaceUse Use)
    {
        public static PickTowerFaceLane Nothing { get; } = new PickTowerFaceLane(null, PickTowerFaceUse.None);

        public bool Reaches => Lane != null && Use != PickTowerFaceUse.None;

        /// <summary>«Dinámico 4 · carga», «Push Back 6 · carga y descarga», «Dinámico 13 · descarga», «sin carril en esta cara».</summary>
        public string Text => !Reaches
            ? "sin carril en esta cara"
            : PickTowerNumbers.LaneTypeText(Lane.Type) + " " + Lane.Positions + " · " + Use switch
            {
                PickTowerFaceUse.Load => "carga",
                PickTowerFaceUse.LoadAndUnload => "carga y descarga",
                PickTowerFaceUse.Unload => "descarga",
                _ => "fondo del carril",
            };
    }

    /// <summary>
    /// I-79 (Lote 2): the face of the left or right block seen from outside, along the tower: the floor, a post at every edge of a front,
    /// and per level whose lane reaches this face (<see cref="LaneAt"/>) its beam and a pallet per front; at the left of each level its
    /// number, at the right what its lane does here; below, the width of a front and the length of the tower; above, the title. Every front
    /// is the same (decision D-04), so the fronts are drawn from left to right in both faces and are not numbered.
    /// </summary>
    public static class PickTowerFaceBuilder
    {
        public const string LeftCaption = "Cara izquierda";

        public const string RightCaption = "Cara derecha";

        private const double Tolerance = 1e-6;

        /// <summary>The lane of <paramref name="level"/> that reaches the left (or right) outer face, and what it does there.</summary>
        public static PickTowerFaceLane LaneAt(PickTowerSection section, PickTowerLevel level, bool leftFace)
        {
            if (section == null || level == null) return PickTowerFaceLane.Nothing;
            var near = leftFace ? level.Left : level.Right;
            var far = leftFace ? level.Right : level.Left;
            if (PickTowerRules.LaneLength(level, near) > 0)
                return new PickTowerFaceLane(near, near.Type == PickTowerLaneType.PushBack ? PickTowerFaceUse.LoadAndUnload : PickTowerFaceUse.Load);
            if (PickTowerRules.LaneLength(level, far) >= section.TotalDepth - Tolerance && section.TotalDepth > 0)
                return new PickTowerFaceLane(far, far.Type == PickTowerLaneType.PushBack ? PickTowerFaceUse.Back : PickTowerFaceUse.Unload);
            return PickTowerFaceLane.Nothing;
        }

        /// <summary>The face of a valid section; <paramref name="face"/> is <see cref="PickTowerViewKind.LeftFace"/> or <see cref="PickTowerViewKind.RightFace"/>.</summary>
        public static PickTowerSchematic Build(PickTowerSection section, PickTowerViewKind face)
        {
            if (section == null) throw new ArgumentNullException(nameof(section));
            if (face != PickTowerViewKind.LeftFace && face != PickTowerViewKind.RightFace) throw new ArgumentOutOfRangeException(nameof(face));
            if (!PickTowerRules.IsValid(section)) throw new ArgumentException("El corte tiene errores: no se dibuja.", nameof(section));

            var leftFace = face == PickTowerViewKind.LeftFace;
            var count = PickTowerCount.Of(section);
            var curves = new List<PickTowerCurve>();
            var texts = new List<PickTowerText>();
            var fronts = section.Fronts;
            var width = section.FrontWidth;
            var length = section.Length;
            var postHeight = PickTowerSchematicBuilder.PostHeight(section);
            var textHeight = PickTowerSchematicBuilder.TextHeight;

            curves.Add(PickTowerShapes.Line(PickTowerSchematicRole.Floor, -24, 0, length + 24, 0));

            // A post at every edge of a front: the two ends inside the tower, the others centered on the edge.
            var post = Math.Min(PickTowerSchematicBuilder.PostWidth, width / 3);
            for (var k = 0; k <= fronts; k++)
            {
                var x = k == 0 ? 0 : k == fronts ? length - post : k * width - post / 2;
                curves.Add(PickTowerShapes.Box(PickTowerSchematicRole.Post, x, 0, x + post, postHeight));
            }

            // The levels: the beam and a pallet per front where a lane reaches this face, clear of the posts.
            var margin = post + Math.Min(2, width * 0.05);
            var levels = section.LevelsOrEmpty;
            for (var i = 0; i < levels.Count; i++)
            {
                var level = levels[i];
                var lane = LaneAt(section, level, leftFace);
                var y = level.Elevation;
                var middle = y + section.LoadHeight / 2;
                if (lane.Reaches)
                {
                    curves.Add(PickTowerShapes.Line(PickTowerSchematicRole.Bed, 0, y, length, y));
                    for (var k = 0; k < fronts; k++)
                        curves.Add(PickTowerShapes.Box(PickTowerSchematicRole.Pallet, k * width + margin, y, (k + 1) * width - margin, y + section.LoadHeight));
                }

                texts.Add(new PickTowerText(new PickTowerPoint(-12, middle), textHeight, "N" + (i + 1), PickTowerTextAlign.Right));
                texts.Add(new PickTowerText(new PickTowerPoint(length + 24, middle), textHeight, lane.Text, PickTowerTextAlign.Left));
            }

            // Below the floor: the width of the first front, then the length of the tower.
            curves.Add(PickTowerShapes.Line(PickTowerSchematicRole.Dimension, 0, -12, Math.Min(width, length), -12));
            foreach (var x in PickTowerShapes.Distinct(new[] { 0, Math.Min(width, length) }))
                curves.Add(PickTowerShapes.Line(PickTowerSchematicRole.Dimension, x, -16, x, -8));
            texts.Add(new PickTowerText(new PickTowerPoint(width / 2, -20), textHeight, PickTowerNumbers.Inches(width), PickTowerTextAlign.Center));
            curves.Add(PickTowerShapes.Line(PickTowerSchematicRole.Dimension, 0, -36, length, -36));
            curves.Add(PickTowerShapes.Line(PickTowerSchematicRole.Dimension, 0, -40, 0, -32));
            curves.Add(PickTowerShapes.Line(PickTowerSchematicRole.Dimension, length, -40, length, -32));
            texts.Add(new PickTowerText(new PickTowerPoint(length / 2, -44), textHeight, "Largo " + PickTowerNumbers.Inches(length) + " (" + FrontsText(section) + ")",
                PickTowerTextAlign.Center));

            var caption = leftFace ? LeftCaption : RightCaption;
            var title = PickTowerSchematicBuilder.NameOf(section) + ": " + caption.ToLowerInvariant() + " · " + FrontsText(section);
            texts.Add(new PickTowerText(new PickTowerPoint(length / 2, postHeight + 18), PickTowerSchematicBuilder.TitleHeight, title, PickTowerTextAlign.Center));

            return new PickTowerSchematic(section, count, title, curves, texts) { View = face, Caption = caption };
        }

        /// <summary>«20 frentes de 45"» (or «1 frente de 45"»).</summary>
        internal static string FrontsText(PickTowerSection section) =>
            PickTowerNumbers.Count(section.Fronts) + " " + (section.Fronts == 1 ? "frente" : "frentes") + " de " + PickTowerNumbers.Inches(section.FrontWidth);
    }
}
