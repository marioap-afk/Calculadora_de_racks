using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Runtime.CompilerServices;
using System.Text.RegularExpressions;
using System.Xml.Linq;
using RackCad.StructuralSections.Visor;
using Xunit;
using static RackCad.Tests.VisorTestSupport;

namespace RackCad.Tests
{
    /// <summary>
    /// I-93 G2, INV-15 and INV-16 — the visor stays out of the product, and only its adapter knows RackCad. Each guard is a pure function
    /// that is first tried on made-up text, so that it is known to be able to fail, and then sweeps the real tree.
    /// </summary>
    public class VisorSourceGuardTests
    {
        private const string Adapter = "RackCadAdapter.cs";
        private const string ProjectName = "RackCad.StructuralSections.Visor";
        private const string Application = @"..\..\src\RackCad.Application\RackCad.Application.csproj";

        // ================================================================ INV-15

        [Fact]
        public void INV15_EL_PROYECTO_SOLO_DEPENDE_DE_APPLICATION_Y_NO_TIENE_PAQUETES()
        {
            Assert.Empty(ProjectProblems(Read(ProjectFolder + "/" + ProjectName + ".csproj")));

            string Project(string extra, string framework = "net8.0") =>
                "<Project Sdk=\"Microsoft.NET.Sdk\"><PropertyGroup><TargetFramework>" + framework + "</TargetFramework></PropertyGroup><ItemGroup>" +
                "<ProjectReference Include=\"" + Application + "\" />" + extra + "</ItemGroup></Project>";

            Assert.Empty(ProjectProblems(Project(string.Empty)));
            Assert.NotEmpty(ProjectProblems(Project("<PackageReference Include=\"Paquete\" Version=\"1.0.0\" />")));
            Assert.NotEmpty(ProjectProblems(Project("<ProjectReference Include=\"..\\..\\src\\RackCad.UI\\RackCad.UI.csproj\" />")));
            Assert.NotEmpty(ProjectProblems(Project("<FrameworkReference Include=\"Microsoft.WindowsDesktop.App\" />")));
            Assert.NotEmpty(ProjectProblems(Project("<Reference Include=\"acdbmgd\" />")));
            Assert.NotEmpty(ProjectProblems(Project("<Using Include=\"RackCad.Application.Geometry\" />")));
            Assert.NotEmpty(ProjectProblems(Project(string.Empty, "net8.0-windows")));
            Assert.NotEmpty(ProjectProblems("<Project Sdk=\"Microsoft.NET.Sdk\"><PropertyGroup><TargetFramework>net8.0</TargetFramework></PropertyGroup></Project>"));
        }

        [Fact]
        public void INV15_ESTA_EN_LA_SOLUCION_Y_EN_LAS_PRUEBAS()
        {
            Assert.Contains("\"tools\\" + ProjectName + "\\" + ProjectName + ".csproj\"", Read("RackCad.sln"), StringComparison.Ordinal);
            Assert.Contains("\\tools\\" + ProjectName + "\\" + ProjectName + ".csproj\"", Read("tests/RackCad.Tests/RackCad.Tests.csproj"), StringComparison.Ordinal);
        }

        [Fact]
        public void INV15_NI_EL_PRODUCTO_NI_EL_DESPLIEGUE_LO_NOMBRAN_NI_LEEN_LA_TABLA()
        {
            var product = TextFiles("src");
            var deploy = TextFiles("deploy");

            // If the sweep stopped finding files it would approve everything.
            Assert.True(product.Count > 200, "La barrida de src apenas encontró archivos: " + product.Count);
            Assert.Contains(product, file => file.EndsWith("RackCad.Plugin.csproj", StringComparison.Ordinal));
            Assert.NotEmpty(deploy);

            Assert.Empty(product.Concat(deploy).Where(file => NamesTheVisor(File.ReadAllText(file))).Select(file => Path.GetRelativePath(RepoRoot, file)));

            Assert.True(NamesTheVisor("<ProjectReference Include=\"..\\..\\tools\\RackCad.StructuralSections.Visor\\RackCad.StructuralSections.Visor.csproj\" />"));
            Assert.True(NamesTheVisor("File.ReadAllText(\"tabla/caso-1.json\")"));
            Assert.True(NamesTheVisor("\"I-93-G1-tabla/1\""));
            Assert.False(NamesTheVisor("RackCad.StructuralSections.Import; en este caso-limite la tabla no cambia"));
        }

        // ================================================================ INV-16

        [Fact]
        public void INV16_SOLO_EL_ADAPTADOR_NOMBRA_A_RACKCAD()
        {
            var sources = Directory.GetFiles(Path.Combine(RepoRoot, "tools", ProjectName), "*.cs", SearchOption.AllDirectories)
                .Where(IsVersioned)
                .ToArray();

            Assert.True(sources.Length > 5, "La barrida del visor apenas encontró archivos: " + sources.Length);
            Assert.True(NamesRackCad(File.ReadAllText(Assert.Single(sources, file => Path.GetFileName(file) == Adapter))));
            Assert.Empty(sources.Where(file => Path.GetFileName(file) != Adapter && NamesRackCad(File.ReadAllText(file))).Select(Path.GetFileName));

            Assert.True(NamesRackCad("using RackCad.Application.Geometry;"));
            Assert.True(NamesRackCad("using P = global::RackCad . Domain.Algo;"));
            Assert.True(NamesRackCad("using RackCad.Domain;"));
            // Inside a namespace that starts with RackCad the prefix can be left out.
            Assert.True(NamesRackCad("var p = new Application.Geometry.Point2D(0, 0);"));
            Assert.True(NamesRackCad("namespace RackCad.Otro { using Domain; }"));
            Assert.False(NamesRackCad("namespace RackCad.StructuralSections.Visor { class ApplicationForm { } }"));
        }

        /// <summary>The text guard does not see a type that travels inside a <c>var</c>, so the adapter must not hand one over.</summary>
        [Fact]
        public void INV16_NINGUN_TIPO_DE_RACKCAD_SALE_DEL_ADAPTADOR()
        {
            const BindingFlags Declared =
                BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance | BindingFlags.Static | BindingFlags.DeclaredOnly;

            var types = typeof(RackCadAdapter).Assembly.GetTypes()
                .Where(type => !type.IsDefined(typeof(CompilerGeneratedAttribute), false))
                .Where(type => type.DeclaringType != typeof(RackCadAdapter))
                .ToArray();

            Assert.Contains(typeof(RackCadAdapter), types);

            // The adapter may use them inside: only its private members are left out.
            var offenders = types
                .SelectMany(type => type.GetMembers(Declared).Where(member => type != typeof(RackCadAdapter) || !IsPrivate(member)))
                .Where(member => SignatureTypes(member).SelectMany(Unfold).Any(IsOfTheProduct))
                .Select(member => member.DeclaringType.Name + "." + member.Name);

            Assert.Empty(offenders);

            Assert.Contains(typeof(RackCadAdapter).GetMembers(Declared).Where(IsPrivate),
                member => SignatureTypes(member).SelectMany(Unfold).Any(IsOfTheProduct));
        }

        // ================================================================ INV-20

        /// <summary>A page is written whole or not at all because everything that is written goes through <see cref="PageFile"/>.</summary>
        [Fact]
        public void INV20_SOLO_UN_ARCHIVO_DEL_VISOR_SABE_ESCRIBIR()
        {
            var sources = Directory.GetFiles(Path.Combine(RepoRoot, "tools", ProjectName), "*.cs", SearchOption.AllDirectories)
                .Where(IsVersioned)
                .ToArray();

            Assert.Equal("PageFile.cs", Path.GetFileName(Assert.Single(sources, file => WritesFiles(File.ReadAllText(file)))));

            Assert.True(WritesFiles("File.WriteAllBytes(path, page);"));
            Assert.True(WritesFiles("System.IO.File . Create(path)"));
            Assert.True(WritesFiles("using (var s = new StreamWriter(path)) { }"));
            Assert.True(WritesFiles("new FileInfo(path).Open(FileMode.Create)"));
            Assert.False(WritesFiles("PageFile.Write(path, stream => stream.Write(File.ReadAllBytes(table)));"));
        }

        // ================================================================ the guards

        private static IReadOnlyList<string> ProjectProblems(string project)
        {
            var root = XDocument.Parse(project).Root;
            var problems = new List<string>();

            if (root.Descendants("TargetFramework").Select(element => element.Value).SingleOrDefault() != "net8.0" || root.Descendants("TargetFrameworks").Any())
            {
                problems.Add("no es net8.0");
            }

            problems.AddRange(new[] { "PackageReference", "FrameworkReference", "Reference", "Using", "Import" }
                .Where(name => root.Descendants(name).Any())
                .Select(name => "tiene " + name));

            var references = root.Descendants("ProjectReference").Select(element => (string)element.Attribute("Include")).ToArray();

            if (references.Length != 1 || references[0] != Application)
            {
                problems.Add("no depende solo de RackCad.Application: " + string.Join(", ", references));
            }

            return problems;
        }

        private static bool NamesTheVisor(string text) =>
            text.Contains("StructuralSections.Visor", StringComparison.OrdinalIgnoreCase) ||
            Regex.IsMatch(text, @"I-93-G1-tabla|\bcaso-[1-6]\.json|[\\/]tabla[\\/]caso-", RegexOptions.IgnoreCase);

        private static bool NamesRackCad(string text) => Regex.IsMatch(text,
            @"RackCad\s*\.\s*(Application|Domain)\b|(?<!\w)(Application|Domain)\s*\.\s*[A-Z]|\busing\s+(Application|Domain)\s*;");

        private static bool WritesFiles(string text) => Regex.IsMatch(text,
            @"\bFile\s*\.\s*(Write|Append|Create|Open|Copy|Move|Replace|Delete)|\b(FileStream|StreamWriter|FileInfo|BinaryWriter)\b");

        private static bool IsPrivate(MemberInfo member) => member switch
        {
            MethodBase method => method.IsPrivate,
            FieldInfo field => field.IsPrivate,
            PropertyInfo property => property.GetAccessors(true).All(accessor => accessor.IsPrivate),
            Type type => type.IsNestedPrivate,
            _ => false
        };

        private static IEnumerable<Type> SignatureTypes(MemberInfo member) => member switch
        {
            MethodInfo method => method.GetParameters().Select(parameter => parameter.ParameterType).Append(method.ReturnType),
            ConstructorInfo constructor => constructor.GetParameters().Select(parameter => parameter.ParameterType),
            FieldInfo field => new[] { field.FieldType },
            PropertyInfo property => new[] { property.PropertyType },
            _ => Array.Empty<Type>()
        };

        private static IEnumerable<Type> Unfold(Type type)
        {
            var inner = type.HasElementType ? new[] { type.GetElementType() } : type.GetGenericArguments();
            return inner.SelectMany(Unfold).Append(type);
        }

        private static bool IsOfTheProduct(Type type)
        {
            var assembly = type.Assembly.GetName().Name;
            return assembly == "RackCad.Application" || assembly == "RackCad.Domain";
        }

        private static string Read(string relative) => File.ReadAllText(Path.Combine(RepoRoot, relative.Replace('/', Path.DirectorySeparatorChar)));

        private static IReadOnlyList<string> TextFiles(string folder)
        {
            var extensions = new[] { ".cs", ".csproj", ".props", ".targets", ".xaml", ".json", ".xml", ".ps1", ".psm1", ".bat", ".cmd", ".md", ".txt" };

            return Directory.GetFiles(Path.Combine(RepoRoot, folder), "*", SearchOption.AllDirectories)
                .Where(IsVersioned)
                .Where(file => extensions.Contains(Path.GetExtension(file), StringComparer.OrdinalIgnoreCase))
                .ToArray();
        }

        /// <summary>Leaves out what a build writes, which on Windows sits next to the sources.</summary>
        private static bool IsVersioned(string file) =>
            !Path.GetRelativePath(RepoRoot, file).Split('/', '\\').Any(part => part == "bin" || part == "obj");
    }
}
