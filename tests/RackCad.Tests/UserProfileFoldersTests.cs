using System;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using RackCad.Application.Diagnostics;
using RackCad.Application.RackFrames;
using RackCad.Application.Settings;
using Xunit;

namespace RackCad.Tests
{
    /// <summary>The folders of RackCad in the profile of the user: where production has always had them, asked for in a single place.</summary>
    public class UserProfileFoldersTests
    {
        // This suite moves the two folders (IsolatedUserProfile), so production is seen as it is: with no folder of tests. Only the paths are read.
        [Fact]
        public void ProductionKeepsThePathsItHad()
        {
            foreach (var folder in new[] { Environment.SpecialFolder.ApplicationData, Environment.SpecialFolder.LocalApplicationData })
                Assert.Equal(Path.Combine(Environment.GetFolderPath(folder), "RackCad"), UserProfileFolders.Resolve(null, folder, "no se usa"));

            // And under each folder, every file where it was.
            var roaming = UserProfileFolders.Roaming;
            Assert.Equal(Path.Combine(roaming, "settings.json"), UserSettingsStore.SettingsPath);
            Assert.Equal(Path.Combine(roaming, "Designs"), UserSettingsStore.ResolveDesignLibraryPath(new UserSettings()));
            Assert.Equal(Path.Combine(roaming, "user-templates.json"), UserTemplateStore.DefaultPath);
            Assert.Equal(Path.Combine(roaming, "logs"), RackLog.LogDirectory);
        }

        /// <summary>A store that asked Windows by itself would write again in the profile of who runs the tests.</summary>
        [Fact]
        public void OnlyOnePlaceAsksForTheProfileAndOnlyTheTestsMoveIt()
        {
            var root = new DirectoryInfo(AppContext.BaseDirectory);
            while (root != null && !File.Exists(Path.Combine(root.FullName, "RackCad.sln"))) root = root.Parent;
            Assert.NotNull(root);

            string[] Having(string pattern) => new[] { "Domain", "Application", "UI", "Plugin" }
                .SelectMany(project => Directory.EnumerateFiles(Path.Combine(root.FullName, "src", "RackCad." + project), "*.cs", SearchOption.AllDirectories))
                .Where(file => !Regex.IsMatch(file, @"[\\/](bin|obj)[\\/]") && Regex.IsMatch(File.ReadAllText(file), pattern))
                .Select(Path.GetFileName).ToArray();

            Assert.Equal(new[] { "UserProfileFolders.cs" }, Having(@"SpecialFolder\.(Local)?ApplicationData|""(LOCAL)?APPDATA""|%(LOCAL)?APPDATA%\\\\"));
            Assert.Equal(new[] { "UserProfileFolders.cs" }, Having(@"\bUseForTests\b"));
        }
    }
}
