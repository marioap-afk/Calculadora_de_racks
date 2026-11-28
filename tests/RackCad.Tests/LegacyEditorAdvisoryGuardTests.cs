using System;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using Xunit;

namespace RackCad.Tests
{
    /// <summary>
    /// I-70 (H83): source guard of the Legacy advisory of the classic editors (ADR-0052). The Plugin references AutoCAD, so these read its
    /// <c>.cs</c> as TEXT (same pattern as <see cref="PushBackPluginSourceGuardTests"/>). They pin what no pure suite can observe: the
    /// advisory is a non-modal command-line line, and every Plugin site that opens a classic window or door calls it right before the modal
    /// window, once, with no other opener of a classic window left without it.
    /// </summary>
    public class LegacyEditorAdvisoryGuardTests
    {
        private static string Read(string file)
        {
            var dir = new DirectoryInfo(AppContext.BaseDirectory);
            while (dir != null && !File.Exists(Path.Combine(dir.FullName, "RackCad.sln"))) dir = dir.Parent;
            Assert.True(dir != null, "Could not locate the repo root (RackCad.sln).");
            var path = Path.Combine(dir.FullName, "src", "RackCad.Plugin", file);
            Assert.True(File.Exists(path), "Plugin source not found: " + path);
            return File.ReadAllText(path);
        }

        [Fact]
        public void TheAdvisoryIsOneNonModalCommandLineLineThatNamesLegacyAndTheRackCadWindow()
        {
            var source = Read("RackLegacyEditorAdvisory.cs");

            Assert.Contains("Legacy", source);
            Assert.Contains("ventana RACKCAD", source);
            Assert.Contains("WriteMessage", source);
            Assert.DoesNotContain("ShowModalWindow", source);
            Assert.DoesNotContain("MessageBox", source);
            Assert.DoesNotContain("SendStringToExecute", source);
            Assert.DoesNotContain("RackCadWindowShortcuts", source);
        }

        [Theory]
        [InlineData("RackMenuCommands.cs", 3)]       // RACKMENU, RACKNUEVO, RACKBIBLIOTECA
        [InlineData("RackBibliotecaCommands.cs", 1)] // RACKBIBLIOTECAABRIR
        [InlineData("RackSelectivoCommands.cs", 2)]  // RACKSELECTIVO, RACKEDITAR (selectivo)
        [InlineData("RackPushBackCommands.cs", 2)]   // RACKPUSHBACK, RACKEDITAR (push back)
        [InlineData("RackCantileverCommands.cs", 2)] // RACKCANTILEVER, RACKEDITAR (cantilever)
        [InlineData("RackDinamicoCommands.cs", 1)]   // RACKEDITAR (dinamico)
        [InlineData("RackCamaCommands.cs", 1)]       // RACKEDITAR (cama)
        [InlineData("RackCabeceraCommands.cs", 1)]   // RACKEDITAR (cabecera)
        public void EveryClassicOpeningSiteWritesTheAdvisoryOnceRightBeforeTheModalWindow(string file, int expectedSites)
        {
            var lines = Read(file).Replace("\r\n", "\n").Split('\n');
            var calls = Enumerable.Range(0, lines.Length).Where(i => lines[i].Contains("RackLegacyEditorAdvisory.Write()")).ToList();

            Assert.Equal(expectedSites, calls.Count);
            foreach (var i in calls)
            {
                Assert.Contains("AcApplication.ShowModalWindow(", lines[i + 1]);
            }
        }

        [Fact]
        public void NoRegisteredCommandOpensAClassicWindowWithoutTheAdvisory()
        {
            // Every ShowModalWindow of a classic editor, of the classic menu or of a classic door is preceded by the advisory, except the
            // unregistered body RackCabeceraClassic, which nothing calls (T7cab-S8).
            foreach (var file in new[] { "RackMenuCommands.cs", "RackBibliotecaCommands.cs", "RackSelectivoCommands.cs", "RackPushBackCommands.cs",
                                         "RackCantileverCommands.cs", "RackDinamicoCommands.cs", "RackCamaCommands.cs" })
            {
                var lines = Read(file).Replace("\r\n", "\n").Split('\n');
                for (var i = 0; i < lines.Length; i++)
                {
                    if (!Regex.IsMatch(lines[i], @"AcApplication\.ShowModalWindow\((window|menu|host\.Window)\)")) continue;
                    Assert.True(i > 0 && lines[i - 1].Contains("RackLegacyEditorAdvisory.Write()"), file + ":" + (i + 1) + " opens a modal window without the Legacy advisory.");
                }
            }
        }
    }
}
