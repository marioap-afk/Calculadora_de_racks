using System;
using System.IO;
using System.Linq;
using RackCad.Application.Diagnostics;
using RackCad.Application.RackFrames;
using RackCad.Application.Settings;
using Xunit;

namespace RackCad.Tests
{
    /// <summary>The suite of Core never reads nor writes the RackCad folders of the user that runs it. In the collection of the log, which is one for the process.</summary>
    [Collection("RackLog")]
    public class IsolatedUserProfileTests
    {
        [Fact]
        public void EveryFileOfTheUserIsInTheFolderOfTheRun()
        {
            var paths = new[]
            {
                UserProfileFolders.Roaming, UserProfileFolders.Local, UserSettingsStore.SettingsPath, UserSettingsStore.ResolveDesignLibraryPath(new UserSettings()),
                UserTemplateStore.DefaultPath, RackLog.LogDirectory,
            };
            Assert.StartsWith(Path.GetTempPath(), IsolatedUserProfile.Root, StringComparison.OrdinalIgnoreCase);
            Assert.All(paths, path => Assert.StartsWith(IsolatedUserProfile.Root + Path.DirectorySeparatorChar, path, StringComparison.OrdinalIgnoreCase));
        }

        /// <summary>The library of the cabecera adds the own templates of the user: here there are none, whoever runs it.</summary>
        [Fact]
        public void TheTemplatesAreOnlyTheOnesThatShip()
        {
            Assert.False(File.Exists(UserTemplateStore.DefaultPath));
            Assert.Equal(HeaderTemplateLibrary.Shipped().Select(t => t.Id), HeaderTemplateLibrary.Load().Select(t => t.Id));
        }

        /// <summary>The two writes that a failure makes: the file moved aside and its line in the log.</summary>
        [Fact]
        public void AFileThatCannotBeReadIsMovedAsideAndLoggedInTheFolderOfTheRun()
        {
            // Beside the one of the user, not in it: other tests read that one at the same time.
            var path = Path.Combine(UserProfileFolders.Roaming, "danado-" + Guid.NewGuid().ToString("N") + ".json");
            Directory.CreateDirectory(UserProfileFolders.Roaming);
            File.WriteAllText(path, "{ esto no es JSON");

            Assert.Empty(new UserTemplateStore(path).Load());
            Assert.False(File.Exists(path));
            Assert.True(File.Exists(path + ".bad"));
            Assert.StartsWith(IsolatedUserProfile.Root, path, StringComparison.OrdinalIgnoreCase);
            Assert.Contains(Directory.EnumerateFiles(Path.Combine(IsolatedUserProfile.Root, "Roaming", "RackCad", "logs"), "*.log"),
                file => File.ReadAllText(file).Contains(Path.GetFileName(path), StringComparison.Ordinal));
        }
    }
}
