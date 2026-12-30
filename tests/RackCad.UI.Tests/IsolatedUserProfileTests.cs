using System;
using System.IO;
using System.Linq;
using RackCad.Application.Diagnostics;
using RackCad.Application.RackFrames;
using RackCad.Application.Settings;
using RackCad.UI.RackFrames;
using Xunit;

namespace RackCad.UI.Tests
{
    /// <summary>The suite of windows never reads nor writes the RackCad folders of the user that runs it.</summary>
    public sealed class IsolatedUserProfileTests
    {
        [Fact]
        public void EveryFileOfTheUserIsInTheFolderOfTheRun()
        {
            var paths = new[]
            {
                UserProfileFolders.Roaming, UserProfileFolders.Local, UserSettingsStore.SettingsPath, UserSettingsStore.ResolveDesignLibraryPath(new UserSettings()),
                UserTemplateStore.DefaultPath, RackLog.LogDirectory, RackFrameConfiguratorLayoutStore.LayoutPath,
            };
            Assert.StartsWith(Path.GetTempPath(), IsolatedUserProfile.Root, StringComparison.OrdinalIgnoreCase);
            Assert.All(paths, path => Assert.StartsWith(IsolatedUserProfile.Root + Path.DirectorySeparatorChar, path, StringComparison.OrdinalIgnoreCase));
        }

        /// <summary>The case that was seen: the cabecera saves its layout on closing, even when it was never shown.</summary>
        [Fact]
        public void ClosingTheCabeceraWritesItsLayoutInTheFolderOfTheRun() => StaTestRunner.Run(() =>
        {
            RackFrameConfiguratorLayoutStore.Delete();
            var path = Path.Combine(IsolatedUserProfile.Root, "Local", "RackCad", "RackFrameConfigurator.layout");
            Assert.False(File.Exists(path));
            new RackFrameConfiguratorWindow(new HardcodedStandardRackFrameService().CreateDefault(), canInsertInAutoCad: false).Close();
            Assert.Contains("LeftWidth=0", File.ReadAllLines(path));
        });

        [Fact]
        public void TheDailyLogIsWrittenInTheFolderOfTheRun()
        {
            var mark = "IsolatedUserProfileTests " + Guid.NewGuid().ToString("N");
            RackLog.Warning(mark, "prueba");
            var files = Directory.EnumerateFiles(Path.Combine(IsolatedUserProfile.Root, "Roaming", "RackCad", "logs"), "*.log");
            Assert.Contains(files, file => ReadShared(file).Contains(mark, StringComparison.Ordinal));
        }

        // Another test may be writing its line at the same time.
        private static string ReadShared(string file)
        {
            using var stream = new FileStream(file, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete);
            using var reader = new StreamReader(stream);
            return reader.ReadToEnd();
        }
    }
}
