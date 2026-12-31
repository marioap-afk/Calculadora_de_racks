using System;
using System.IO;
using System.Runtime.CompilerServices;
using RackCad.Application.Settings;

namespace RackCad.Tests
{
    /// <summary>
    /// The suite of Core works on a profile of its own too. Its tests do not write in the one of the user on purpose, but the editors of the cabecera read the own
    /// templates of <c>%APPDATA%\RackCad</c>, so a result could depend on who runs it, and a file that cannot be read is moved aside and written in the log.
    /// </summary>
    internal static class IsolatedUserProfile
    {
        public static string Root { get; private set; }

        // Before any code of this assembly, so before any store or the log can read where they write.
#pragma warning disable CA2255 // it is a test assembly: nobody else loads it
        [ModuleInitializer]
#pragma warning restore CA2255
        internal static void Begin()
        {
            Root = Path.Combine(Path.GetTempPath(), "rackcad-core-perfil-" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(Root);
            UserProfileFolders.UseForTests(Root);
            AppDomain.CurrentDomain.ProcessExit += (_, _) =>
            {
                try
                {
                    Directory.Delete(Root, recursive: true);
                }
                catch (Exception ex) when (ex is IOException || ex is UnauthorizedAccessException)
                {
                    // What is left is in the temporary folder.
                }
            };
        }
    }
}
