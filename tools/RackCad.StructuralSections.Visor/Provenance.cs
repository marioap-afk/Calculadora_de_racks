using System;
using System.ComponentModel;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Text;

namespace RackCad.StructuralSections.Visor
{
    /// <summary>Whether the code that made a page is exactly the one of its commit.</summary>
    public enum CodeState
    {
        /// <summary>It could not be checked. It is the default on purpose: nobody gets to «clean» by forgetting to look.</summary>
        Unknown = 0,

        Clean = 1,

        /// <summary>There were changes without committing.</summary>
        Changed = 2
    }

    /// <summary>Where a page comes from. It carries no date, no path and no name of a user or of a computer.</summary>
    public sealed record Provenance
    {
        /// <summary>The full SHA of the commit the program was built from. Null when the build could not find it out.</summary>
        public string Commit { get; init; }

        public CodeState State { get; init; }

        /// <summary>Why the state is unknown, in Spanish. Null when it is known.</summary>
        public string Reason { get; init; }

        public string OperatingSystem { get; init; }

        public string Runtime { get; init; }

        /// <summary>
        /// Looks at the repository the program was built in. The commit is the one stamped into the program when it was built, and not the
        /// one the repository is at: only the first one is the code that draws.
        /// </summary>
        /// <param name="page">Where the page goes. The one of another run may still be there, and it is not a change of the code.</param>
        public static Provenance Read(string repository, string page, string gitCommand) =>
            Read(repository, page, BuiltFrom(typeof(Provenance).Assembly), gitCommand);

        internal static Provenance Read(string repository, string page, string builtFrom, string gitCommand)
        {
            var (state, reason) = StateOf(repository, page, builtFrom, gitCommand);

            return new Provenance
            {
                Commit = builtFrom,
                State = state,
                Reason = reason,
                OperatingSystem = RuntimeInformation.OSDescription.Trim(),
                Runtime = RuntimeInformation.FrameworkDescription.Trim()
            };
        }

        private static (CodeState State, string Reason) StateOf(string repository, string page, string builtFrom, string gitCommand)
        {
            if (!TryGit(gitCommand, repository, out var head, "rev-parse", "HEAD") ||
                !TryGit(gitCommand, repository, out var changes, "status", "--porcelain", "-z", "--untracked-files=all"))
            {
                return (CodeState.Unknown, "Git no está disponible");
            }

            if (changes.Split('\0', StringSplitOptions.RemoveEmptyEntries).Any(change => !IsThePage(change, repository, page)))
            {
                return (CodeState.Changed, null);
            }

            if (builtFrom == null)
            {
                return (CodeState.Unknown, "el programa no sabe de qué commit se compiló");
            }

            return string.Equals(head, builtFrom, StringComparison.OrdinalIgnoreCase)
                ? (CodeState.Clean, null)
                : (CodeState.Unknown, "el programa se compiló desde un commit y el repositorio está ahora en otro");
        }

        /// <summary>Only a page that Git does not know, and only that very file.</summary>
        private static bool IsThePage(string change, string repository, string page) =>
            change.StartsWith("?? ", StringComparison.Ordinal) && change.EndsWith(".html", StringComparison.OrdinalIgnoreCase) &&
            string.Equals(Path.GetFullPath(Path.Combine(repository, change.Substring(3))), Path.GetFullPath(page), StringComparison.Ordinal);

        /// <summary>What <c>Directory.Build.targets</c> leaves after the version: <c>1.0.0+sha</c>.</summary>
        private static string BuiltFrom(Assembly assembly)
        {
            var version = assembly.GetCustomAttribute<AssemblyInformationalVersionAttribute>()?.InformationalVersion ?? string.Empty;
            var sha = version.Substring(version.IndexOf('+') + 1);

            return sha.Length == 40 && sha.All(Uri.IsHexDigit) ? sha.ToLowerInvariant() : null;
        }

        private static bool TryGit(string command, string folder, out string output, params string[] arguments)
        {
            output = null;

            var start = new ProcessStartInfo(command)
            {
                WorkingDirectory = folder,
                RedirectStandardOutput = true,
                RedirectStandardError = true,
                StandardOutputEncoding = Encoding.UTF8,
                UseShellExecute = false,
                CreateNoWindow = true
            };

            foreach (var argument in arguments)
            {
                start.ArgumentList.Add(argument);
            }

            // Looking must not write anything in the repository.
            start.Environment["GIT_OPTIONAL_LOCKS"] = "0";

            try
            {
                using (var git = Process.Start(start))
                {
                    git.ErrorDataReceived += (sender, line) => { };
                    git.BeginErrorReadLine();
                    output = git.StandardOutput.ReadToEnd().Trim();
                    git.WaitForExit();
                    return git.ExitCode == 0;
                }
            }
            catch (Exception error) when (error is Win32Exception || error is IOException || error is InvalidOperationException)
            {
                return false;
            }
        }
    }
}
