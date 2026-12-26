using System;
using System.Diagnostics;
using System.IO;
using RackCad.StructuralSections.Visor;
using Xunit;

namespace RackCad.Tests
{
    /// <summary>
    /// I-93 G3, INV-10 and INV-20 — a page only says that its code is the one of a commit after having looked. Tried on a repository made for
    /// the occasion.
    /// </summary>
    public class VisorProvenanceTests
    {
        [Fact]
        public void SOLO_DICE_QUE_EL_CODIGO_ES_EL_DEL_COMMIT_CUANDO_LO_HA_COMPROBADO()
        {
            using (var folder = new TemporaryFolder())
            {
                Git(folder.Path, "init", "--quiet");
                File.WriteAllText(folder.File("codigo.cs"), "uno");
                File.WriteAllText(folder.File(".gitignore"), "artifacts/\n");
                Git(folder.Path, "add", ".");
                Git(folder.Path, "-c", "user.name=Prueba", "-c", "user.email=prueba@invalid", "-c", "commit.gpgsign=false", "commit", "--quiet", "-m", "uno");
                var head = Git(folder.Path, "rev-parse", "HEAD").Trim();

                var page = folder.File("visor.html");
                var clean = Provenance.Read(folder.Path, page, head, "git");
                Assert.Equal(CodeState.Clean, clean.State);
                Assert.Equal(head, clean.Commit);
                Assert.False(string.IsNullOrWhiteSpace(clean.OperatingSystem));
                Assert.StartsWith(".NET ", clean.Runtime, StringComparison.Ordinal);

                // The page itself, where it is written by default, is not a change of the code.
                Directory.CreateDirectory(folder.File("artifacts"));
                File.WriteAllText(folder.File("artifacts/visor-secciones.html"), "página");
                Assert.Equal(CodeState.Clean, Provenance.Read(folder.Path, page, head, "git").State);

                // Nor is the one of another run, wherever it is; any other page is.
                File.WriteAllText(page, "página");
                Assert.Equal(CodeState.Clean, Provenance.Read(folder.Path, page, head, "git").State);
                Assert.Equal(CodeState.Changed, Provenance.Read(folder.Path, folder.File("otra.html"), head, "git").State);
                File.Delete(page);

                // Built from another commit, or from nobody knows which.
                var other = Provenance.Read(folder.Path, page, new string('a', 40), "git");
                Assert.Equal(CodeState.Unknown, other.State);
                Assert.Equal(new string('a', 40), other.Commit);
                Assert.Contains("ahora en otro", other.Reason, StringComparison.Ordinal);
                Assert.Equal(CodeState.Unknown, Provenance.Read(folder.Path, page, null, "git").State);

                // A new file that nobody committed is compiled all the same.
                File.WriteAllText(folder.File("nuevo.cs"), "dos");
                Assert.Equal(CodeState.Changed, Provenance.Read(folder.Path, page, head, "git").State);
                Assert.Equal(CodeState.Changed, Provenance.Read(folder.Path, folder.File("nuevo.cs"), head, "git").State);
                File.Delete(folder.File("nuevo.cs"));

                File.WriteAllText(folder.File("codigo.cs"), "otro");
                Assert.Equal(CodeState.Changed, Provenance.Read(folder.Path, page, head, "git").State);
            }
        }

        [Fact]
        public void SIN_GIT_O_SIN_REPOSITORIO_NO_SE_DA_POR_COMPROBADO()
        {
            using (var folder = new TemporaryFolder())
            {
                var page = folder.File("visor.html");

                foreach (var command in new[] { "git", "git-que-no-existe" })
                {
                    var unknown = Provenance.Read(folder.Path, page, new string('a', 40), command);
                    Assert.Equal(CodeState.Unknown, unknown.State);
                    Assert.Equal("Git no está disponible", unknown.Reason);
                }
            }

            Assert.Equal(CodeState.Unknown, new Provenance().State);
        }

        [Fact]
        public void EL_PROGRAMA_LLEVA_EL_COMMIT_DEL_QUE_SE_COMPILO()
        {
            Assert.Matches("^[0-9a-f]{40}$", Provenance.Read(VisorTestSupport.RepoRoot, "visor.html", "git").Commit);
        }

        private static string Git(string folder, params string[] arguments)
        {
            var start = new ProcessStartInfo("git") { WorkingDirectory = folder, RedirectStandardOutput = true, UseShellExecute = false };
            Array.ForEach(arguments, start.ArgumentList.Add);

            using (var git = Process.Start(start))
            {
                var output = git.StandardOutput.ReadToEnd();
                git.WaitForExit();
                Assert.Equal(0, git.ExitCode);
                return output;
            }
        }
    }
}
