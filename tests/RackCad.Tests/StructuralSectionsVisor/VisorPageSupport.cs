using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text.Json;
using System.Text.RegularExpressions;
using System.Xml.Linq;
using RackCad.StructuralSections.Visor;
using Xunit;
using static RackCad.Tests.VisorTestSupport;

namespace RackCad.Tests
{
    /// <summary>
    /// A page read back from its HTML and from nothing else: what a browser would find in it. The names it looks for are written here
    /// again, so that changing them in the page is noticed.
    /// </summary>
    internal sealed class PageOnTest
    {
        private static readonly (StrokeRole Role, string Class)[] Classes =
        {
            (StrokeRole.Contour, "contorno"), (StrokeRole.Hole, "hueco"), (StrokeRole.EndProfile, "perfil"),
            (StrokeRole.EndProfileHole, "perfil-hueco"), (StrokeRole.LongLine, "larga"), (StrokeRole.LongLineHole, "larga-hueco")
        };

        private static readonly Lazy<VisorReport> SharedReport = new Lazy<VisorReport>(NewReport);
        private static readonly Lazy<PageOnTest> Shared = new Lazy<PageOnTest>(() => new PageOnTest(PageWriter.Html(SharedReport.Value)));

        public PageOnTest(string html)
        {
            Html = html;

            var body = Regex.Replace(html, @"<!DOCTYPE[^>]*>|<style>.*?</style>|<script[^>]*>.*?</script>", string.Empty, RegexOptions.Singleline);
            Root = XDocument.Parse(body, LoadOptions.PreserveWhitespace).Root;
            Drawings = Root.Descendants("article").Select(article => new DrawingOnPage(article)).ToArray();
            Measures = JsonDocument.Parse(Regex.Match(html, "<script type=\"application/json\" id=\"medidas\">(.*?)</script>", RegexOptions.Singleline).Groups[1].Value).RootElement;
        }

        /// <summary>The page of the six cases, made only once: nobody changes it.</summary>
        public static PageOnTest Real => Shared.Value;

        /// <summary>What that page is written from. A test that needs something else takes a copy with it changed.</summary>
        public static VisorReport Report => SharedReport.Value;

        public static VisorReport NewReport() =>
            VisorReport.Build(ReferenceComparison.Run(TableFolder), Pieces.Cases, Pieces.Control, CleanCode);

        public string Html { get; }

        public XElement Root { get; }

        public IReadOnlyList<DrawingOnPage> Drawings { get; }

        public JsonElement Measures { get; }

        public string Text => TextOf(Root);

        public XElement Element(string id) => Root.Descendants().Single(element => (string)element.Attribute("id") == id);

        public string TextOf(string id) => TextOf(Element(id));

        public DrawingOnPage Drawing(string id) => Drawings.Single(drawing => drawing.Id == id);

        public static string TextOf(XElement element) => Regex.Replace(string.Join(" ", element.DescendantNodes().OfType<XText>().Select(text => text.Value)), @"\s+", " ").Trim();

        /// <summary>A provenance that does not depend on the state of the repository the tests run in.</summary>
        public static Provenance CleanCode { get; } = new Provenance
        {
            Commit = "0123456789abcdef0123456789abcdef01234567", State = CodeState.Clean, OperatingSystem = "Sistema de prueba 1.0", Runtime = ".NET de prueba 8.0"
        };

        public static StrokeRole RoleOf(string name) => Classes.Single(one => one.Class == name).Role;

        public static double Number(string text) => double.Parse(text, NumberStyles.Float, CultureInfo.InvariantCulture);
    }

    internal sealed class DrawingOnPage
    {
        private readonly XElement _article;

        public DrawingOnPage(XElement article)
        {
            _article = article;
            Id = (string)article.Attribute("id");
            Strokes = StrokesIn("motor");
            Table = StrokesIn("tabla");
            Corners = ((string)article.Element("svg").Attribute("data-esquinas")).Split(' ').Select(Point).ToArray();
            Frame = ((string)article.Element("svg").Attribute("viewBox")).Split(' ').Select(PageOnTest.Number).ToArray();
            Assert.Equal((string)article.Element("svg").Attribute("viewBox"), (string)article.Element("svg").Attribute("data-marco"));
        }

        public string Id { get; }

        public IReadOnlyList<StrokeOnPage> Strokes { get; }

        /// <summary>The strokes of the table. Null when the drawing has none.</summary>
        public IReadOnlyList<StrokeOnPage> Table { get; }

        public IReadOnlyList<DrawingPoint> Corners { get; }

        /// <summary>Left, top, width and height of what is seen at first.</summary>
        public IReadOnlyList<double> Frame { get; }

        public string Text => PageOnTest.TextOf(_article);

        public string Verdict => PageOnTest.TextOf(WithClass("veredicto").Single());

        /// <summary>The repeated length it shows as a drawing without a table. Null when it does not.</summary>
        public string Repeated => WithClass("repetido").Select(element => PageOnTest.TextOf(element.Element("b"))).SingleOrDefault();

        public bool WarnsOfTheKnownDefect => WithClass("defecto").Any();

        /// <summary>The rows of differences, as they are read.</summary>
        public IReadOnlyList<IReadOnlyList<string>> Differences =>
            WithClass("diferencias").SelectMany(element => element.Descendants("tbody").Single().Elements("tr"))
                .Select(row => (IReadOnlyList<string>)row.Elements().Select(PageOnTest.TextOf).ToArray()).ToArray();

        private IReadOnlyList<StrokeOnPage> StrokesIn(string group) => _article.Element("svg").Elements("g")
            .Where(element => (string)element.Attribute("class") == group)
            .Select(element => element.Elements().Select(curve => new StrokeOnPage(
                PageOnTest.RoleOf((string)curve.Attribute("class")),
                curve.Name.LocalName == "polygon" || (curve.Name.LocalName == "polyline" ? false : throw new InvalidOperationException(curve.Name.LocalName)),
                ((string)curve.Attribute("points")).Split(' ').Select(Point).ToArray())).ToArray())
            .SingleOrDefault();

        private IEnumerable<XElement> WithClass(string name) =>
            _article.Descendants().Where(element => ((string)element.Attribute("class") ?? string.Empty).Split(' ').Contains(name));

        private static DrawingPoint Point(string pair)
        {
            var parts = pair.Split(',');
            Assert.Equal(2, parts.Length);
            return new DrawingPoint(PageOnTest.Number(parts[0]), PageOnTest.Number(parts[1]));
        }
    }

    internal sealed record StrokeOnPage(StrokeRole Role, bool IsClosed, IReadOnlyList<DrawingPoint> Points);

    /// <summary>A folder of its own for a test, which goes away with it.</summary>
    internal sealed class TemporaryFolder : IDisposable
    {
        public string Path { get; } = Directory.CreateTempSubdirectory("visor-").FullName;

        public string File(string name) => System.IO.Path.Combine(Path, name);

        public string[] Files => Directory.GetFiles(Path, "*", SearchOption.AllDirectories);

        /// <summary>A copy of the six tables that a test may spoil.</summary>
        public string CopyOfTheTables()
        {
            var folder = Directory.CreateDirectory(File("tabla")).FullName;

            for (var number = 1; number <= 6; number++)
            {
                System.IO.File.WriteAllBytes(System.IO.Path.Combine(folder, "caso-" + number + ".json"), TableBytes(number));
            }

            return folder;
        }

        public void Dispose()
        {
            // Git leaves its objects read-only, and Windows does not delete a read-only file.
            foreach (var file in new DirectoryInfo(Path).GetFiles("*", SearchOption.AllDirectories))
            {
                file.Attributes = FileAttributes.Normal;
            }

            Directory.Delete(Path, true);
        }
    }
}
