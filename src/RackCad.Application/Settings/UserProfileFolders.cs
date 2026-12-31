using System;
using System.IO;

namespace RackCad.Application.Settings
{
    /// <summary>
    /// The two folders of RackCad in the profile of the user, and the only place that asks Windows for them. In production they are always
    /// <c>%APPDATA%\RackCad</c> and <c>%LOCALAPPDATA%\RackCad</c>. A test run is of the same user and an isolated desktop does not separate the profile,
    /// so each suite moves both to a temporary folder before its first test: closing a window there must never write over the settings of the user.
    /// </summary>
    public static class UserProfileFolders
    {
        private static volatile string _testRoot;

        /// <summary>Settings, templates, library and logs: <c>%APPDATA%\RackCad</c>.</summary>
        public static string Roaming => Resolve(_testRoot, Environment.SpecialFolder.ApplicationData, "Roaming");

        /// <summary>What is only of this machine, like the layout of a window: <c>%LOCALAPPDATA%\RackCad</c>.</summary>
        public static string Local => Resolve(_testRoot, Environment.SpecialFolder.LocalApplicationData, "Local");

        /// <summary>For the whole process, once and before anything is read: it is not a scope and nothing goes back.</summary>
        internal static void UseForTests(string root)
        {
            if (string.IsNullOrWhiteSpace(root)) throw new ArgumentException("Falta la carpeta de las pruebas.", nameof(root));
            _testRoot = root;
        }

        /// <param name="testRoot">Null in production.</param>
        internal static string Resolve(string testRoot, Environment.SpecialFolder folder, string name) =>
            Path.Combine(testRoot == null ? Environment.GetFolderPath(folder) : Path.Combine(testRoot, name), "RackCad");
    }
}
