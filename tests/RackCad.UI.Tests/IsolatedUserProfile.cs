using System;
using System.IO;
using System.Runtime.CompilerServices;
using RackCad.Application.Settings;

namespace RackCad.UI.Tests
{
    /// <summary>
    /// The whole suite works on a profile of its own. The windows it opens and closes are the real ones: they save their layout, their settings and their
    /// log. An isolated desktop separates the windows, not the profile, and on 2026-12-30 a run left at zero the layout of the cabecera of the user.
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
            Root = Path.Combine(Path.GetTempPath(), "rackcad-ui-perfil-" + Guid.NewGuid().ToString("N"));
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
