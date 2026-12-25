using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using RackCad.StructuralSections.Visor;
using Xunit;

namespace RackCad.Tests
{
    /// <summary>What the tests of the I-93 visor share. It holds no geometry of the pieces: that is in the table and in the engine.</summary>
    internal static class VisorTestSupport
    {
        public const string ProjectFolder = "tools/RackCad.StructuralSections.Visor";

        public static string RepoRoot { get; } = FindRepoRoot();

        public static string TableFolder => Path.Combine(RepoRoot, "tools", "RackCad.StructuralSections.Visor", "tabla");

        /// <summary>The six cases by the four views: the 24 drawings with a table, and no other.</summary>
        public static TheoryData<int, DrawingView> CasesAndViews
        {
            get
            {
                var data = new TheoryData<int, DrawingView>();

                for (var number = 1; number <= 6; number++)
                {
                    foreach (var view in new[] { DrawingView.Section, DrawingView.LongitudinalX, DrawingView.LongitudinalY, DrawingView.Isometric })
                    {
                        data.Add(number, view);
                    }
                }

                return data;
            }
        }

        public static DrawnPiece Piece(int number) => RackCadAdapter.Draw(Pieces.Cases[number - 1]);

        public static ReferenceTable Table(int number) => ReferenceTableReader.ReadFile(TableFolder, number);

        public static byte[] TableBytes(int number) => File.ReadAllBytes(Path.Combine(TableFolder, ReferenceTableReader.FileName(number)));

        /// <summary>One line per role, with the figures but without any coordinate.</summary>
        public static string Describe(string piece, ViewComparison view) =>
            piece + " · " + VisorNames.Of(view.View) + " · " + (view.Matches ? "Coincide" : "No coincide") + string.Concat(view.Roles.Select(role =>
                Environment.NewLine + "    " + VisorNames.Of(role.Role) +
                ": tabla " + role.TableCount + ", motor " + role.EngineCount +
                ", largo repetido " + Figure(role.RepeatedLength) +
                ", diferencia " + (role.Difference.HasValue ? Figure(role.Difference.Value) : "sin medir, falta el papel") +
                string.Concat(role.Breaches.Select(breach => Environment.NewLine + "        " + breach))));

        public static double Gap(DrawingPoint a, DrawingPoint b) => Math.Sqrt(((a.H - b.H) * (a.H - b.H)) + ((a.V - b.V) * (a.V - b.V)));

        /// <summary>Distance from a point to a stroke. It is written here again so the tests do not lean on the comparer they check.</summary>
        public static double Gap(DrawingPoint point, DrawnStroke stroke) => stroke.Segments().Min(segment =>
        {
            var length = Gap(segment.From, segment.To);

            if (length == 0.0)
            {
                return Gap(point, segment.From);
            }

            var along = (((point.H - segment.From.H) * (segment.To.H - segment.From.H)) +
                ((point.V - segment.From.V) * (segment.To.V - segment.From.V))) / (length * length);
            along = Math.Clamp(along, 0.0, 1.0);

            return Gap(point, new DrawingPoint(
                segment.From.H + (along * (segment.To.H - segment.From.H)), segment.From.V + (along * (segment.To.V - segment.From.V))));
        });

        private static string Figure(double value) => value.ToString("0.0000", System.Globalization.CultureInfo.InvariantCulture);

        private static string FindRepoRoot()
        {
            var folder = new DirectoryInfo(AppContext.BaseDirectory);

            while (folder != null && !File.Exists(Path.Combine(folder.FullName, "RackCad.sln")))
            {
                folder = folder.Parent;
            }

            Assert.NotNull(folder);
            return folder.FullName;
        }
    }
}
