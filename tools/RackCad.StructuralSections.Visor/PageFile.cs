using System;
using System.IO;

namespace RackCad.StructuralSections.Visor
{
    /// <summary>Writes a file whole or not at all: a failure halfway leaves no new file and does not touch the one that was there.</summary>
    public static class PageFile
    {
        public static void Write(string path, Action<Stream> write)
        {
            var folder = Path.GetDirectoryName(Path.GetFullPath(path));
            Directory.CreateDirectory(folder);

            // In the same folder, so that the last step only changes a name.
            var draft = Path.Combine(folder, "." + Path.GetFileName(path) + "." + Path.GetRandomFileName());

            try
            {
                using (var stream = new FileStream(draft, FileMode.CreateNew, FileAccess.Write))
                {
                    write(stream);
                    stream.Flush(true);
                }

                File.Move(draft, path, true);
            }
            finally
            {
                File.Delete(draft);
            }
        }
    }
}
