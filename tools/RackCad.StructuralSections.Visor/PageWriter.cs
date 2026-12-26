using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.Json;
using static RackCad.StructuralSections.Visor.VisorNumbers;

namespace RackCad.StructuralSections.Visor
{
    /// <summary>
    /// Writes a report as ONE HTML file that needs nothing else: no connection, no other file and no installation.
    ///
    /// <para>Every drawing, distance and verdict of the page is written here, already worked out. The script of the page only chooses
    /// between them, turns lines on and off and moves the frame (INV-07). The curves keep all their digits, so what the page draws is
    /// what the engine delivered, with the vertical upside down because the vertical of an SVG goes down.</para>
    /// </summary>
    public static class PageWriter
    {
        /// <summary>How far the arcs of the table may be from the pieces that draw them on the page. The design allows 0.00001 in.</summary>
        private const double TableArcError = 5e-6;

        private const string AngleDetail =
            "Esta página usa <code>Simplified</code>, con esquinas vivas. RackCad abre los ángulos en <code>Tabulated</code>, con curvas. " +
            "Sus radios no se prueban aquí.";

        public static byte[] Bytes(VisorReport report) => new UTF8Encoding(false).GetBytes(Html(report));

        /// <summary>The page. Script and style apart, it is also well-formed XML, which is how the tests read it.</summary>
        public static string Html(VisorReport report)
        {
            var page = new StringBuilder();
            var pieces = report.Cases.Append(report.Control).ToArray();

            page.Append("<!DOCTYPE html>\n<html lang=\"es\">\n<head>\n<meta charset=\"utf-8\" />\n");
            page.Append("<meta name=\"viewport\" content=\"width=device-width, initial-scale=1\" />\n");
            // The browser itself refuses to ask anything of anyone.
            page.Append("<meta http-equiv=\"Content-Security-Policy\" content=\"default-src 'none'; style-src 'unsafe-inline'; script-src 'unsafe-inline'\" />\n");
            page.Append("<title>Visor de secciones de prueba</title>\n<style>\n").Append(Resource("visor.css")).Append("</style>\n</head>\n<body>\n");

            Cover(page, report);
            Viewer(page, report, pieces);
            Origin(page, report, pieces);

            page.Append("<script type=\"application/json\" id=\"medidas\">").Append(Measures(pieces)).Append("</script>\n");
            page.Append("<script>\n").Append(Resource("visor.js")).Append("</script>\n</body>\n</html>\n");

            return page.ToString();
        }

        // ================================================================ the cover

        private static void Cover(StringBuilder page, VisorReport report)
        {
            page.Append("<header id=\"portada\">\n<h1>Visor de secciones de prueba</h1>\n");
            page.Append("<p>Seis secciones inventadas, dibujadas por RackCad y comparadas con una tabla de coordenadas escrita aparte. Medidas en pulgadas.</p>\n");

            var failed = report.Compared - report.Matching;
            page.Append(failed == 0
                ? "<p id=\"resultado\" class=\"bien\">Coinciden <b>" + Count(report.Matching) + " de " + Count(report.Compared) + "</b> comparaciones.</p>\n"
                : "<p id=\"resultado\" class=\"mal\">No coincide: fallan <b>" + Count(failed) + " de " + Count(report.Compared) +
                    "</b> comparaciones. Esta página no se puede aprobar.</p>\n");

            page.Append("<p id=\"control\" class=\"").Append(report.ControlProblems.Count == 0 ? "bien" : "mal").Append("\">");
            page.Append("<b>").Append(ControlComparison.Label).Append(".</b> ").Append(report.ControlProblems.Count == 0
                ? "Las da, y son las previstas. No cuenta como comparación aprobada."
                : "No da las previstas, así que no se puede confiar en la comparación. Esta página no se puede aprobar.").Append("</p>\n");
            List(page, report.ControlProblems, "mal");

            if (report.Provenance.State != CodeState.Clean)
            {
                page.Append("<p id=\"codigo\" class=\"mal\">").Append(StateText(report.Provenance)).Append("</p>\n");
            }

            page.Append("<div class=\"desliza\"><table id=\"comparaciones\">\n<caption>Las comparaciones. Pulsa una para verla.</caption>\n<thead><tr><th scope=\"col\">Pieza</th>");

            foreach (var view in VisorNames.AllViews)
            {
                page.Append("<th scope=\"col\">").Append(VisorNames.Of(view)).Append("</th>");
            }

            page.Append("</tr></thead>\n<tbody>\n");

            foreach (var piece in report.Cases)
            {
                page.Append("<tr><th scope=\"row\">").Append(Text(piece.Spec.Title)).Append("</th>");

                foreach (var drawing in piece.Drawings.Where(drawing => drawing.Comparison != null))
                {
                    page.Append("<td><button type=\"button\" data-ir=\"").Append(IdOf(piece, drawing)).Append("\" class=\"")
                        .Append(drawing.Comparison.Matches ? "bien" : "mal").Append("\">").Append(Verdict(drawing.Comparison)).Append("</button></td>");
                }

                page.Append("</tr>\n");
            }

            page.Append("</tbody>\n</table></div>\n");
            page.Append("<p class=\"nota\">«Coincide» quiere decir que RackCad dibuja lo que dice la tabla. No aprueba ninguna pieza: eso lo hace una persona.</p>\n</header>\n");
        }

        private static string Verdict(ViewComparison comparison) => comparison.Matches ? "Coincide" : "No coincide";

        // ================================================================ the viewer

        private static void Viewer(StringBuilder page, VisorReport report, IReadOnlyList<ReportPiece> pieces)
        {
            page.Append("<main id=\"visor\">\n<noscript><p class=\"mal\">Para elegir dibujos hace falta JavaScript, que este navegador tiene apagado.</p></noscript>\n");

            page.Append("<form id=\"elegir\" autocomplete=\"off\">\n<label>Pieza <select id=\"pieza\">");

            foreach (var piece in pieces)
            {
                page.Append("<option value=\"").Append(KeyOf(piece)).Append("\" data-propia=\"").Append(KeyOf(piece.Own)).Append("\">")
                    .Append(Text(piece.Spec.Title)).Append("</option>");
            }

            page.Append("</select></label>\n<label>Giro <select id=\"giro\">");

            foreach (var rotation in Posture.All.Select(posture => posture.Rotation).Distinct())
            {
                page.Append("<option value=\"").Append(Count(rotation)).Append("\">").Append(Count(rotation)).Append("°</option>");
            }

            page.Append("</select></label>\n<label>Espejo <select id=\"espejo\"><option value=\"no\">No</option><option value=\"si\">Sí</option></select></label>\n");
            page.Append("<button type=\"button\" id=\"propia\">Volver a la posición de la pieza</button>\n");
            page.Append("<label>Cámara <select id=\"camara\"><optgroup label=\"Vistas\">");

            foreach (var view in VisorNames.AllViews)
            {
                page.Append("<option value=\"").Append(KeyOf(Camera.Of(view))).Append("\">").Append(VisorNames.Of(view)).Append("</option>");
            }

            page.Append("</optgroup><optgroup label=\"Vuelta de cámara\" id=\"vuelta\">");

            for (var step = 0; step < CameraTurn.Steps; step++)
            {
                page.Append("<option value=\"").Append(KeyOf(Camera.OfTurn(step))).Append("\">").Append(Text(NameOf(Camera.OfTurn(step)))).Append("</option>");
            }

            page.Append("</optgroup></select></label>\n<div class=\"botones\"><button type=\"button\" id=\"anterior\">Paso anterior</button>");
            page.Append("<button type=\"button\" id=\"siguiente\">Paso siguiente</button></div>\n");
            page.Append("<p class=\"nota\">El giro y el espejo mueven la pieza. La cámara no la mueve. La vuelta solo existe en la posición de la pieza.</p>\n</form>\n");

            page.Append("<div id=\"dibujos\">\n<div class=\"botones\"><button type=\"button\" id=\"acercar\">Acercar</button>");
            page.Append("<button type=\"button\" id=\"alejar\">Alejar</button><button type=\"button\" id=\"encuadrar\">Encuadrar</button>");
            page.Append("<span class=\"nota\">También con Ctrl y la rueda. Arrastra para desplazar.</span></div>\n");

            foreach (var piece in pieces)
            {
                foreach (var camera in piece.Drawings.GroupBy(drawing => drawing.Camera.View))
                {
                    var frame = FrameOf(camera.ToArray());

                    foreach (var drawing in camera)
                    {
                        Drawing(page, piece, drawing, frame(drawing));
                    }
                }
            }

            Marks(page);
            page.Append("</div>\n");

            Tools(page);

            page.Append("<div id=\"piezas\">\n");

            foreach (var piece in pieces)
            {
                Piece(page, piece);
            }

            page.Append("</div>\n</main>\n");
        }

        private static void Drawing(StringBuilder page, ReportPiece piece, ReportDrawing drawing, string frame)
        {
            page.Append("<article class=\"dibujo\" id=\"").Append(IdOf(piece, drawing)).Append("\" hidden=\"hidden\">\n<h2>")
                .Append(Text(piece.Spec.Title)).Append(". ").Append(Text(NameOf(drawing.Camera))).Append("</h2>\n<p class=\"desde\">")
                .Append(SideOf(drawing.Camera)).Append(' ')
                .Append(drawing.Posture == piece.Own ? "Posición de la pieza: " : "Otra posición: ").Append(Text(NameOf(drawing.Posture))).Append(".</p>\n");

            page.Append("<svg viewBox=\"").Append(frame).Append("\" data-marco=\"").Append(frame).Append("\" data-esquinas=\"")
                .Append(string.Join(" ", drawing.Corners.Select(corner => corner.Start).Concat(drawing.Corners.Select(corner => corner.End)).Select(Point)))
                .Append("\" role=\"img\" aria-label=\"").Append(Text(piece.Spec.Title)).Append(". ").Append(Text(NameOf(drawing.Camera))).Append("\">\n");

            if (drawing.Table != null)
            {
                page.Append("<g class=\"tabla\">\n");

                foreach (var stroke in drawing.Table)
                {
                    var points = stroke.Sides.SelectMany(side => side.Trace(TableArcError)).ToArray();
                    // A closed stroke comes back to where it starts, and a polygon already does that by itself.
                    Stroke(page, stroke.Role, stroke.IsClosed, stroke.IsClosed ? points : points.Prepend(stroke.Sides[0].From));
                }

                page.Append("</g>\n");
            }

            page.Append("<g class=\"motor\">\n");

            foreach (var stroke in drawing.Strokes)
            {
                Stroke(page, stroke.Role, stroke.IsClosed, stroke.Points);
            }

            page.Append("</g>\n</svg>\n");

            if (piece.IsControl)
            {
                page.Append("<p class=\"veredicto control\">").Append(ControlComparison.Label).Append("</p>\n");
                Differences(page, drawing.Comparison);
            }
            else if (drawing.Comparison != null)
            {
                page.Append("<p class=\"veredicto ").Append(drawing.Comparison.Matches ? "bien" : "mal").Append("\">").Append(Verdict(drawing.Comparison)).Append("</p>\n");
                List(page, Breaches(drawing.Comparison), "mal");
                Differences(page, drawing.Comparison);
            }
            else
            {
                NoTable(page, drawing.RepeatedLength);
            }

            page.Append("</article>\n");
        }

        private static void Stroke(StringBuilder page, StrokeRole role, bool isClosed, IEnumerable<DrawingPoint> points)
        {
            page.Append(isClosed ? "<polygon" : "<polyline").Append(" class=\"").Append(KeyOf(role)).Append("\" points=\"")
                .Append(string.Join(" ", points.Select(Point))).Append("\" />\n");
        }

        /// <summary>What is said of a drawing that nobody worked out by hand. It never gets a verdict.</summary>
        private static void NoTable(StringBuilder page, double repeated)
        {
            page.Append("<p class=\"veredicto sin-tabla\">Sin tabla, solo inspección</p>\n<p class=\"repetido\">Largo repetido: <b>")
                .Append(RepeatedInches(repeated)).Append("</b> in.</p>\n");

            if (repeated > ComparisonRule.RepeatedLengthTolerance)
            {
                page.Append("<p class=\"defecto\">Defecto conocido del motor de RackCad: en este dibujo entrega dos veces una misma línea, o parte de ella. ")
                    .Append("El dibujo se ve igual, porque la línea cae encima de sí misma.</p>\n");
            }
        }

        private static void Differences(StringBuilder page, ViewComparison comparison)
        {
            page.Append("<div class=\"diferencias\">\n<div class=\"desliza\"><table>\n<caption>Diferencias con la tabla</caption>\n<thead><tr><th scope=\"col\">Líneas</th>")
                .Append("<th scope=\"col\">En la tabla</th><th scope=\"col\">De RackCad</th><th scope=\"col\">Largo repetido, in</th>")
                .Append("<th scope=\"col\">Diferencia, in</th><th scope=\"col\">Regla</th></tr></thead>\n<tbody>\n");

            foreach (var role in comparison.Roles)
            {
                page.Append("<tr class=\"").Append(role.Matches ? "cumple" : "incumple").Append("\"><th scope=\"row\">").Append(Label(role.Role)).Append("</th><td>")
                    .Append(Count(role.TableCount)).Append("</td><td>").Append(Count(role.EngineCount)).Append("</td><td>").Append(RepeatedInches(role.RepeatedLength)).Append("</td><td>")
                    .Append(role.Difference.HasValue ? Inches(role.Difference.Value) : role.TableCount == 0 ? "No está en la tabla" : "RackCad no lo dibuja")
                    .Append("</td><td>").Append(role.Matches ? "Cumple" : "No cumple").Append("</td></tr>\n");
            }

            page.Append("</tbody>\n</table></div>\n<p class=\"nota\">La diferencia es lo más que se separan los dos dibujos. Un contorno con redondeos da hasta 0.0010 sin que haya error, ")
                .Append("porque RackCad dibuja cada arco con tramos rectos. El resultado sale de la regla, no de esta cifra.</p>\n</div>\n");
        }

        private static IReadOnlyList<string> Breaches(ViewComparison comparison) =>
            comparison.Roles.SelectMany(role => role.Breaches.Select(breach => Label(role.Role) + ": " + breach.Message + ".")).ToArray();

        /// <summary>What marks the two chosen corners. The script moves it to the drawing on show and fills it in from what is written there.</summary>
        private static void Marks(StringBuilder page) =>
            page.Append("<svg id=\"almacen\" aria-hidden=\"true\"><g id=\"marcas\" hidden=\"hidden\"><line id=\"tramo\" /><line id=\"punto-a\" class=\"punto\" />")
                .Append("<line id=\"punto-b\" class=\"punto\" /><text id=\"rotulo-a\" dx=\"0.7em\" dy=\"-0.5em\"></text><text id=\"rotulo-b\" dx=\"0.7em\" dy=\"1.2em\"></text></g></svg>\n");

        private static void Tools(StringBuilder page)
        {
            page.Append("<form id=\"herramientas\" autocomplete=\"off\">\n<fieldset id=\"lineas\"><legend>Líneas</legend>\n");

            foreach (var role in VisorNames.AllRoles)
            {
                page.Append("<label><input type=\"checkbox\" value=\"").Append(KeyOf(role)).Append("\" checked=\"checked\" /> <i class=\"").Append(KeyOf(role))
                    .Append("\"></i>").Append(Label(role)).Append("</label>\n");
            }

            page.Append("</fieldset>\n<fieldset><legend>Tabla</legend>\n<label><input type=\"checkbox\" id=\"tabla\" /> <i class=\"tabla\"></i>Superponer la tabla y ver las diferencias</label>\n");
            page.Append("<p class=\"nota\" id=\"sin-tabla\" hidden=\"hidden\">Este dibujo no tiene tabla.</p>\n</fieldset>\n");
            page.Append("<fieldset id=\"medir\"><legend>Medir</legend>\n<label>De <select id=\"de\"></select></label>\n<label>A <select id=\"a\"></select></label>\n");
            page.Append("<dl aria-live=\"polite\"><dt>Distancia real, en 3D</dt><dd id=\"real\"></dd><dt>Distancia en el dibujo</dt><dd id=\"en-dibujo\"></dd>");
            page.Append("<dt>Coordenadas de la primera</dt><dd id=\"coordenadas-a\"></dd><dt>Coordenadas de la segunda</dt><dd id=\"coordenadas-b\"></dd></dl>\n");
            page.Append("<p class=\"nota\">E es el contorno exterior y H, el hueco. z es la altura a lo largo de la pieza, no la Z del mundo. ");
            page.Append("Donde pone «redondeo» no hay esquina: se mide el arranque del arco.</p>\n</fieldset>\n</form>\n");
        }

        private static void Piece(StringBuilder page, ReportPiece piece)
        {
            page.Append("<section class=\"pieza\" data-pieza=\"").Append(KeyOf(piece)).Append("\" hidden=\"hidden\">\n<h2>").Append(Text(piece.Spec.Title)).Append("</h2>\n<dl>");
            page.Append("<dt>Identificador</dt><dd><code>").Append(Text(piece.Piece.SectionId)).Append("</code></dd>");
            page.Append("<dt>Largo geométrico</dt><dd>").Append(Short(piece.Piece.Length)).Append(" in</dd>");
            page.Append("<dt>Posición de la pieza</dt><dd>").Append(Text(NameOf(piece.Own))).Append("</dd>");
            page.Append("<dt>Colocación</dt><dd>").Append(NameOf(piece.Spec.Placement)).Append("</dd>");
            page.Append("<dt>Nivel de detalle</dt><dd class=\"detalle\">").Append(piece.Spec.Family == PieceFamily.Angle
                ? AngleDetail
                : "Esta página usa <code>" + Text(piece.Piece.Detail) + "</code>, con los redondeos de la pieza.").Append("</dd></dl>\n");

            page.Append("<h3>Avisos del motor</h3>\n");

            if (piece.Piece.Notices.Count == 0)
            {
                page.Append("<p>El motor no da ningún aviso sobre esta pieza.</p>\n");
            }
            else
            {
                List(page, piece.Piece.Notices.Select(notice => notice.Message).ToArray(), "avisos");
                page.Append("<p class=\"nota\">Estos avisos están escritos para secciones de AISC, y estas son inventadas.")
                    .Append(piece.Spec.Family == PieceFamily.Channel
                        ? " En este canal, la punta dibujada del patín es viva, aunque el aviso hable de una redondeada."
                        : string.Empty).Append("</p>\n");
            }

            page.Append("<details><summary>Datos que recibe el motor en la posición de la pieza</summary>\n<pre>").Append(Text(piece.Piece.FingerprintText)).Append("</pre>\n</details>\n</section>\n");
        }

        // ================================================================ where it comes from

        private static void Origin(StringBuilder page, VisorReport report, IReadOnlyList<ReportPiece> pieces)
        {
            page.Append("<section id=\"procedencia\">\n<h2>Procedencia</h2>\n<dl><dt>Código</dt><dd><code id=\"commit\">")
                .Append(Text(report.Provenance.Commit ?? "desconocido")).Append("</code></dd><dt>Cambios sin confirmar</dt><dd id=\"cambios\">")
                .Append(StateText(report.Provenance)).Append("</dd><dt>Sistema</dt><dd>").Append(Text(report.Provenance.OperatingSystem)).Append("</dd><dt>.NET</dt><dd>")
                .Append(Text(report.Provenance.Runtime)).Append("</dd><dt>Tolerancias</dt><dd>De un punto a su línea, ").Append(Short(ComparisonRule.PointTolerance))
                .Append(" in. De un tramo recto a su arco, ").Append(Short(ComparisonRule.ChordTolerance)).Append(" in. Largo repetido, ")
                .Append(Short(ComparisonRule.RepeatedLengthTolerance)).Append(" in.</dd></dl>\n");

            page.Append("<div class=\"desliza\"><table id=\"huellas\">\n<caption>Huellas SHA-256</caption>\n<thead><tr><th scope=\"col\">Pieza</th><th scope=\"col\">Huella de la pieza</th>")
                .Append("<th scope=\"col\">Tabla</th><th scope=\"col\">Huella de la tabla</th></tr></thead>\n<tbody>\n");

            foreach (var piece in pieces)
            {
                page.Append("<tr><th scope=\"row\">").Append(Text(piece.Spec.Title)).Append("</th><td><code>").Append(piece.Piece.Fingerprint).Append("</code></td><td>")
                    .Append(ReferenceTableReader.FileName(piece.Table.CaseNumber)).Append("</td><td><code>").Append(piece.Table.FileFingerprint).Append("</code></td></tr>\n");
            }

            page.Append("</tbody>\n</table></div>\n<p class=\"nota\">La página no lleva fecha ni hora: generada otra vez en el mismo equipo, sale el mismo archivo.</p>\n</section>\n");
        }

        private static string StateText(Provenance provenance)
        {
            switch (provenance.State)
            {
                case CodeState.Clean: return "Ninguno: el código es el de ese commit.";
                case CodeState.Changed: return "Había cambios sin confirmar en el código. Esta página no se puede aprobar.";
                default: return "No se pudo comprobar si había cambios sin confirmar: " + Text(provenance.Reason) + ". Esta página no se puede aprobar.";
            }
        }

        // ================================================================ the distances

        /// <summary>
        /// Every distance between two corners, in every posture. The real one is always the one in 3D. The one on the drawing only exists in
        /// the four views of the own posture.
        /// </summary>
        private static string Measures(IReadOnlyList<ReportPiece> pieces)
        {
            using (var memory = new MemoryStream())
            {
                using (var json = new Utf8JsonWriter(memory))
                {
                    json.WriteStartObject();

                    foreach (var piece in pieces)
                    {
                        json.WriteStartObject(KeyOf(piece));
                        Array(json, "nombres", Ends(piece.Piece.Corners, corner => NameOf(corner, 0.0), corner => NameOf(corner, piece.Piece.Length)));
                        json.WriteStartObject("posiciones");

                        foreach (var one in piece.Postures)
                        {
                            var world = Ends(one.Piece.Corners, corner => corner.Start, corner => corner.End);

                            json.WriteStartObject(KeyOf(one.Posture));
                            Array(json, "coordenadas", world.Select(point => "X " + Inches(point.X) + ", Y " + Inches(point.Y) + ", Z " + Inches(point.Z)));
                            Pairs(json, "real", world, RackCadAdapter.RealDistance);

                            if (one.Posture == piece.Own)
                            {
                                json.WriteStartObject("dibujo");

                                foreach (var view in VisorNames.AllViews)
                                {
                                    Pairs(json, KeyOf(Camera.Of(view)), Ends(one.Piece.Corners, corner => corner.In(view).Start, corner => corner.In(view).End), RackCadAdapter.DrawingDistance);
                                }

                                json.WriteEndObject();
                            }

                            json.WriteEndObject();
                        }

                        json.WriteEndObject();
                        json.WriteEndObject();
                    }

                    json.WriteEndObject();
                }

                return Encoding.UTF8.GetString(memory.ToArray());
            }
        }

        /// <summary>The corners at z = 0 and then the same ones at the other end. The page counts on this order.</summary>
        private static IReadOnlyList<T> Ends<T>(IReadOnlyList<DrawnCorner> corners, Func<DrawnCorner, T> atStart, Func<DrawnCorner, T> atEnd) =>
            corners.Select(atStart).Concat(corners.Select(atEnd)).ToArray();

        /// <summary>Row i holds the distances from point i to the ones before it.</summary>
        private static void Pairs<T>(Utf8JsonWriter json, string name, IReadOnlyList<T> points, Func<T, T, double> distance)
        {
            json.WriteStartArray(name);

            for (var i = 0; i < points.Count; i++)
            {
                json.WriteStartArray();

                for (var j = 0; j < i; j++)
                {
                    json.WriteStringValue(Inches(distance(points[i], points[j])));
                }

                json.WriteEndArray();
            }

            json.WriteEndArray();
        }

        private static void Array(Utf8JsonWriter json, string name, IEnumerable<string> values)
        {
            json.WriteStartArray(name);

            foreach (var value in values)
            {
                json.WriteStringValue(value);
            }

            json.WriteEndArray();
        }

        // ================================================================ the frame

        /// <summary>
        /// The frame of each drawing of a view, or of the turn. A view keeps it still while the piece turns. The turn keeps its size and
        /// follows the piece, because one that is away from the origin crosses the picture as the camera goes round.
        /// </summary>
        private static Func<ReportDrawing, string> FrameOf(IReadOnlyList<ReportDrawing> drawings)
        {
            var isTurn = !drawings[0].Camera.View.HasValue;
            var boxes = drawings.ToDictionary(drawing => drawing, drawing => Box(drawing.Strokes), ReferenceEqualityComparer.Instance);
            var all = Box(drawings.SelectMany(drawing => drawing.Strokes));
            var width = isTurn ? boxes.Values.Max(box => box.Right - box.Left) : all.Right - all.Left;
            var height = isTurn ? boxes.Values.Max(box => box.Bottom - box.Top) : all.Bottom - all.Top;
            var margin = 0.08 * Math.Max(width, height);

            return drawing =>
            {
                var around = isTurn ? boxes[drawing] : all;

                return string.Join(" ", new[]
                {
                    ((around.Left + around.Right - width) / 2.0) - margin, ((around.Top + around.Bottom - height) / 2.0) - margin,
                    width + (2.0 * margin), height + (2.0 * margin)
                }.Select(Short));
            };
        }

        private static (double Left, double Right, double Top, double Bottom) Box(IEnumerable<DrawnStroke> strokes)
        {
            var points = strokes.SelectMany(stroke => stroke.Points).ToArray();

            return (points.Min(point => point.H), points.Max(point => point.H), -points.Max(point => point.V), -points.Min(point => point.V));
        }

        // ================================================================ names

        private static string KeyOf(ReportPiece piece) => piece.Spec.Key.ToLowerInvariant();

        private static string KeyOf(Posture posture) => Count(posture.Rotation) + "_" + (posture.Mirrored ? "si" : "no");

        private static string KeyOf(Camera camera)
        {
            switch (camera.View)
            {
                case DrawingView.Section: return "seccion";
                case DrawingView.LongitudinalX: return "longitudinal-x";
                case DrawingView.LongitudinalY: return "longitudinal-y";
                case DrawingView.Isometric: return "isometrica";
                default: return "vuelta-" + Count(camera.Step);
            }
        }

        private static string KeyOf(StrokeRole role)
        {
            switch (role)
            {
                case StrokeRole.Contour: return "contorno";
                case StrokeRole.Hole: return "hueco";
                case StrokeRole.EndProfile: return "perfil";
                case StrokeRole.EndProfileHole: return "perfil-hueco";
                case StrokeRole.LongLine: return "larga";
                case StrokeRole.LongLineHole: return "larga-hueco";
                default: throw new ArgumentOutOfRangeException(nameof(role), role, "Papel desconocido.");
            }
        }

        private static string IdOf(ReportPiece piece, ReportDrawing drawing) => KeyOf(piece) + "_" + KeyOf(drawing.Posture) + "_" + KeyOf(drawing.Camera);

        private static string NameOf(Camera camera) => camera.View.HasValue
            ? VisorNames.Of(camera.View.Value)
            : "Vuelta, paso " + Count(camera.Step) + ": " + Count(CameraTurn.Degrees(camera.Step)) + "°";

        private static string NameOf(Posture posture) => "giro " + Count(posture.Rotation) + "°, " + (posture.Mirrored ? "con espejo" : "sin espejo");

        private static string NameOf(PiecePlacement placement) => ReferenceEquals(placement, PiecePlacement.World)
            ? "Sin mover: su sección está en el plano XY y su largo va hacia +Z"
            : "Origen en (" + Short(placement.Origin.X) + ", " + Short(placement.Origin.Y) + ", " + Short(placement.Origin.Z) + "). Su X va hacia " +
                AxisOf(placement.AxisX) + ", su Y hacia " + AxisOf(placement.AxisY) + " y su largo hacia " + AxisOf(placement.AxisZ);

        private static string AxisOf(WorldPoint axis) =>
            (axis.X + axis.Y + axis.Z > 0.0 ? "+" : "−") + (axis.X != 0.0 ? "X" : axis.Y != 0.0 ? "Y" : "Z");

        private static string NameOf(DrawnCorner corner, double height) =>
            corner.Name + " en z = " + Short(height) + (corner.IsArcEnd ? " (redondeo)" : string.Empty);

        /// <summary>From which side a drawing is looked at, in the axes of the world (§3 of the design).</summary>
        private static string SideOf(Camera camera)
        {
            switch (camera.View)
            {
                case DrawingView.Section: return "Se mira desde +Z: X hacia la derecha, Y hacia arriba.";
                case DrawingView.LongitudinalX: return "Se mira desde −X: Z hacia la derecha, Y hacia arriba.";
                case DrawingView.LongitudinalY: return "Se mira desde +Y: Z hacia la derecha, X hacia arriba.";
                case DrawingView.Isometric: return "Se mira desde (1, 1, 1): Z hacia arriba.";
                default:
                    return "Se mira desde " + Count(CameraTurn.Degrees(camera.Step)) +
                        "°, contados desde +X hacia +Y, con la inclinación de la isométrica: Z hacia arriba.";
            }
        }

        private static string Label(StrokeRole role)
        {
            var name = VisorNames.Of(role);
            return char.ToUpperInvariant(name[0]) + name.Substring(1);
        }

        // ================================================================ numbers and text

        private static string Point(DrawingPoint point) => Exact(point.H) + "," + Exact(-point.V);

        /// <summary>All the digits, so that it reads back as the same number. Zero has no sign.</summary>
        private static string Exact(double value) => value == 0.0 ? "0" : value.ToString("R", CultureInfo.InvariantCulture);

        private static string Count(int value) => value.ToString(CultureInfo.InvariantCulture);

        private static string Text(string value) =>
            (value ?? string.Empty).Replace("&", "&amp;").Replace("<", "&lt;").Replace(">", "&gt;").Replace("\"", "&quot;");

        private static void List(StringBuilder page, IReadOnlyList<string> items, string style)
        {
            if (items.Count == 0)
            {
                return;
            }

            page.Append("<ul class=\"").Append(style).Append("\">");

            foreach (var item in items)
            {
                page.Append("<li>").Append(Text(item)).Append("</li>");
            }

            page.Append("</ul>\n");
        }

        /// <summary>Git may have changed the line ends of these files on Windows, and the page must not depend on that.</summary>
        private static string Resource(string name)
        {
            using (var stream = typeof(PageWriter).Assembly.GetManifestResourceStream(name))
            using (var reader = new StreamReader(stream ?? throw new InvalidOperationException("Falta el recurso " + name + "."), Encoding.UTF8))
            {
                return reader.ReadToEnd().Replace("\r\n", "\n");
            }
        }
    }
}
