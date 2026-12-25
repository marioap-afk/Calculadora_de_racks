using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using System.Text.Json;

namespace RackCad.StructuralSections.Visor
{
    /// <summary>
    /// Reads the table files. It is strict on purpose: a missing file, a missing view, a wrong count or a role that does not exist is an
    /// error and never "nothing to compare", because an incomplete table would otherwise approve whatever it no longer says (INV-09).
    /// </summary>
    public static class ReferenceTableReader
    {
        public const int CaseCount = 6;

        private const string Shape = "I-93-G1-tabla/1";

        public static string FileName(int caseNumber) =>
            "caso-" + caseNumber.ToString(CultureInfo.InvariantCulture) + ".json";

        /// <summary>The six tables, in order. All of them or none.</summary>
        public static IReadOnlyList<ReferenceTable> ReadAll(string directory) =>
            Enumerable.Range(1, CaseCount).Select(number => ReadFile(directory, number)).ToArray();

        public static ReferenceTable ReadFile(string directory, int caseNumber)
        {
            var path = Path.Combine(directory ?? throw new ArgumentNullException(nameof(directory)), FileName(caseNumber));

            // Only the name of the file goes in the message: a full path would carry the user's folders.
            if (!File.Exists(path))
            {
                throw new VisorException("Falta el archivo de la tabla " + FileName(caseNumber) + ".");
            }

            return Parse(File.ReadAllBytes(path), caseNumber);
        }

        public static ReferenceTable Parse(byte[] content, int caseNumber)
        {
            try
            {
                using (var document = JsonDocument.Parse(content))
                {
                    return new Parser(caseNumber).Table(document.RootElement, Fingerprint(content));
                }
            }
            catch (JsonException error)
            {
                throw new VisorException("La tabla " + FileName(caseNumber) + " no es un JSON válido.", error);
            }
        }

        /// <summary>SHA-256 of the content with CRLF turned into LF.</summary>
        public static string Fingerprint(byte[] content)
        {
            var normalized = new List<byte>(content.Length);

            for (var i = 0; i < content.Length; i++)
            {
                if (content[i] != '\r' || i + 1 >= content.Length || content[i + 1] != '\n')
                {
                    normalized.Add(content[i]);
                }
            }

            return Convert.ToHexString(SHA256.HashData(normalized.ToArray())).ToLowerInvariant();
        }

        private sealed class Parser
        {
            private readonly int _case;
            private readonly Dictionary<string, ReferenceCorner> _corners = new Dictionary<string, ReferenceCorner>(StringComparer.Ordinal);
            private bool _isInItsOwnPosture;

            public Parser(int caseNumber)
            {
                _case = caseNumber;
            }

            public ReferenceTable Table(JsonElement root, string fileFingerprint)
            {
                Require(Text(root, "forma") == Shape, "su forma no es " + Shape);
                Require(Integer(Field(root, "caso"), "caso") == _case, "no es la del caso " + _case);

                var piece = Field(root, "pieza", JsonValueKind.Object);
                var key = Text(piece, "clave_huella");
                Require(key == "CASO-" + _case.ToString(CultureInfo.InvariantCulture), "es de la pieza " + key);
                var fingerprint = Text(piece, "huella");
                Require(fingerprint.Length == 64 && fingerprint.All(Uri.IsHexDigit), "la huella de la pieza no es un SHA-256");

                var posture = Field(piece, "posicion", JsonValueKind.Object);
                _isInItsOwnPosture = !Flag(posture, "espejo") &&
                    Integer(Field(posture, "giro_grados"), "giro_grados") == 0 &&
                    Field(posture, "colocacion").ValueKind == JsonValueKind.Null;

                ReadCorners(root);

                var views = new Dictionary<DrawingView, IReadOnlyList<ReferenceStroke>>();

                foreach (var element in Items(root, "vistas"))
                {
                    var name = Text(element, "vista");
                    Require(VisorNames.TryParseView(name, out var view), "tiene una vista desconocida: «" + name + "»");
                    Require(views.TryAdd(view, Strokes(element, view)), "repite la vista «" + name + "»");
                }

                foreach (var view in VisorNames.AllViews)
                {
                    Require(views.ContainsKey(view), "le falta la vista «" + VisorNames.Of(view) + "»");
                }

                return new ReferenceTable(_case, key, fingerprint, fileFingerprint, _corners.Values.ToArray(), views);
            }

            private void ReadCorners(JsonElement root)
            {
                foreach (var element in Items(root, "esquinas"))
                {
                    var name = Text(element, "nombre");
                    var world = Field(element, "mundo", JsonValueKind.Object);
                    var section = Field(element, "seccion", JsonValueKind.Object);
                    var corner = new ReferenceCorner(
                        name,
                        name.StartsWith("H", StringComparison.Ordinal),
                        new DrawingPoint(Value(section, "x"), Value(section, "y")),
                        World(world, "extremo_z_0"),
                        World(world, "extremo_z_largo"));

                    Require(_corners.TryAdd(name, corner), "repite la esquina " + name);
                }

                // The corners listed one by one and the ones that form each contour must be the same, or one of the lists is short.
                var ordered = Items(root, "contornos_seccion").SelectMany(contour => Items(contour, "orden"))
                    .Select(name => name.ValueKind == JsonValueKind.String ? name.GetString() : null).ToArray();
                Require(ordered.Length > 0 && ordered.Length == _corners.Count && ordered.All(name => name != null && _corners.ContainsKey(name)),
                    "sus esquinas no son las de sus contornos");
            }

            private IReadOnlyList<ReferenceStroke> Strokes(JsonElement element, DrawingView view)
            {
                var where = "en la vista «" + VisorNames.Of(view) + "» ";
                var strokes = Items(element, "trazos").Select(stroke => Stroke(stroke, view)).ToArray();

                Require(strokes.Length > 0, where + "no tiene trazos");
                Require(Integer(Field(element, "total_trazos"), "total_trazos") == strokes.Length, where + "no están todos los trazos que declara");

                var counts = Field(element, "conteo_por_papel", JsonValueKind.Object).EnumerateObject().ToArray();

                foreach (var count in counts)
                {
                    Require(VisorNames.TryParseRole(count.Name, out _), "usa un papel que no existe: «" + count.Name + "»");
                }

                foreach (var role in VisorNames.AllRoles)
                {
                    var ofRole = strokes.Where(stroke => stroke.Role == role).ToArray();
                    var declared = counts.Where(count => count.Name == VisorNames.Of(role)).Select(count => Integer(count.Value, "conteo_por_papel")).ToArray();

                    Require(declared.Length == 1 && declared[0] == ofRole.Length, where + "no cuadra el número de trazos con papel «" + VisorNames.Of(role) + "»");
                }

                return strokes;
            }

            private ReferenceStroke Stroke(JsonElement element, DrawingView view)
            {
                var id = Text(element, "id");
                var name = Text(element, "papel");
                Require(VisorNames.TryParseRole(name, out var role), "usa un papel que no existe: «" + name + "»");

                // The design sets it (§3, rule 4). Without this mark the rule would not ask the engine to close its contours either.
                var isClosed = Flag(element, "cerrado");
                var isAnOutline = role == StrokeRole.Contour || role == StrokeRole.Hole ||
                    (view == DrawingView.Isometric && (role == StrokeRole.EndProfile || role == StrokeRole.EndProfileHole));
                Require(isClosed == isAnOutline, "el trazo " + id + " con papel «" + name + "» tiene que ser " + (isAnOutline ? "cerrado" : "abierto"));

                var points = Items(element, "puntos").Select(Point).ToArray();
                var sides = Items(element, "lados").ToArray();

                Require(points.Length >= (isClosed ? 3 : 2), "el trazo " + id + " no tiene puntos suficientes");
                Require(sides.Length == (isClosed ? points.Length : points.Length - 1), "al trazo " + id + " le faltan o le sobran lados");

                return new ReferenceStroke(id, role, isClosed, sides.Select((side, index) =>
                {
                    var next = (index + 1) % points.Length;
                    Require(
                        Integer(Field(side, "desde_punto"), "desde_punto") == index &&
                        Integer(Field(side, "hasta_punto"), "hasta_punto") == next,
                        "los lados del trazo " + id + " no van en orden");
                    return Side(side, id, view, points[index], points[next]);
                }).ToArray());
            }

            private ReferenceSide Side(JsonElement element, string id, DrawingView view, TablePoint from, TablePoint to)
            {
                var kind = Text(element, "tipo");
                var arc = Field(element, "arco");
                Require(kind == "recta" || kind == "arco", "el trazo " + id + " tiene un lado de tipo desconocido: «" + kind + "»");
                Require((kind == "arco") == (arc.ValueKind == JsonValueKind.Object), "el trazo " + id + " tiene un arco sin sus datos");

                if (kind == "recta")
                {
                    var dx = to.Corner.Section.H - from.Corner.Section.H;
                    var dy = to.Corner.Section.V - from.Corner.Section.V;
                    return new ReferenceSide(from.Place, to.Place, Math.Sqrt((dx * dx) + (dy * dy)));
                }

                // The design fixes the way back from a drawing to the circle only for these two views and for a piece that is not moved.
                Require(_isInItsOwnPosture && (view == DrawingView.Section || view == DrawingView.Isometric) && from.Z == to.Z,
                    "el trazo " + id + " tiene un arco donde no se puede comparar");

                var center = Field(arc, "centro_seccion", JsonValueKind.Object);
                var turn = Text(arc, "sentido_en_seccion");
                Require(turn == "antihorario" || turn == "horario", "el trazo " + id + " tiene un arco con un sentido desconocido: «" + turn + "»");
                var degrees = Number(Text(arc, "barrido_grados"));
                Require(degrees > 0.0 && degrees < 180.0, "el trazo " + id + " tiene un arco con un barrido imposible");

                var plane = view == DrawingView.Section ? ArcPlane.Section : ArcPlane.Isometric(from.Z);
                return new ReferenceSide(from.Place, to.Place, 0.0, new ReferenceArc(
                    new DrawingPoint(Value(center, "x"), Value(center, "y")),
                    Value(arc, "radio"),
                    from.Corner.Section,
                    (turn == "antihorario" ? 1.0 : -1.0) * degrees * Math.PI / 180.0,
                    plane));
            }

            private TablePoint Point(JsonElement element)
            {
                var name = Text(element, "esquina");
                Require(_corners.TryGetValue(name, out var corner), "nombra una esquina que no existe: «" + name + "»");
                return new TablePoint(corner, Number(Text(element, "z")), new DrawingPoint(Coordinate(element, "h"), Coordinate(element, "v")));
            }

            /// <summary>An exact numerator over 1, √2 or √6, so writing the table loses no precision.</summary>
            private double Coordinate(JsonElement element, string name)
            {
                var coordinate = Field(element, name, JsonValueKind.Object);
                var divisor = Text(coordinate, "div");

                switch (divisor)
                {
                    case "1": return Number(Text(coordinate, "num"));
                    case "√2": return Number(Text(coordinate, "num")) / Math.Sqrt(2.0);
                    case "√6": return Number(Text(coordinate, "num")) / Math.Sqrt(6.0);
                    default: throw Error("usa un divisor desconocido: «" + divisor + "»");
                }
            }

            private WorldPoint World(JsonElement element, string end)
            {
                var point = Field(element, end, JsonValueKind.Object);
                return new WorldPoint(Value(point, "X"), Value(point, "Y"), Value(point, "Z"));
            }

            private double Value(JsonElement element, string name) => Number(Text(Field(element, name, JsonValueKind.Object), "valor"));

            private double Number(string text)
            {
                Require(double.TryParse(text, NumberStyles.AllowLeadingSign | NumberStyles.AllowDecimalPoint, CultureInfo.InvariantCulture, out var value) &&
                    double.IsFinite(value),
                    "tiene una cifra que no se puede leer: «" + text + "»");
                return value;
            }

            private int Integer(JsonElement value, string name)
            {
                var number = 0;
                Require(value.ValueKind == JsonValueKind.Number && value.TryGetInt32(out number), "el campo «" + name + "» no es un número entero");
                return number;
            }

            private bool Flag(JsonElement element, string name)
            {
                var value = Field(element, name);
                Require(value.ValueKind == JsonValueKind.True || value.ValueKind == JsonValueKind.False, "el campo «" + name + "» no es sí o no");
                return value.GetBoolean();
            }

            private string Text(JsonElement element, string name) => Field(element, name, JsonValueKind.String).GetString();

            private IEnumerable<JsonElement> Items(JsonElement element, string name) => Field(element, name, JsonValueKind.Array).EnumerateArray();

            private JsonElement Field(JsonElement element, string name, JsonValueKind kind)
            {
                var value = Field(element, name);
                Require(value.ValueKind == kind, "el campo «" + name + "» no es del tipo esperado");
                return value;
            }

            private JsonElement Field(JsonElement element, string name)
            {
                if (element.ValueKind != JsonValueKind.Object || !element.TryGetProperty(name, out var value))
                {
                    throw Error("le falta el campo «" + name + "»");
                }

                return value;
            }

            private void Require(bool condition, string problem)
            {
                if (!condition)
                {
                    throw Error(problem);
                }
            }

            private VisorException Error(string problem) => new VisorException("La tabla " + FileName(_case) + " no sirve: " + problem + ".");

            private readonly struct TablePoint
            {
                public TablePoint(ReferenceCorner corner, double z, DrawingPoint place)
                {
                    Corner = corner;
                    Z = z;
                    Place = place;
                }

                public ReferenceCorner Corner { get; }

                public double Z { get; }

                public DrawingPoint Place { get; }
            }
        }
    }
}
