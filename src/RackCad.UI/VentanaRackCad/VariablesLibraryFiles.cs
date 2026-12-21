using System;
using System.IO;
using System.Text;

namespace RackCad.UI.VentanaRackCad
{
    /// <summary>
    /// The files of the library of variables (I-84, ID26): the dialogs «Guardar como» and «Abrir» of the system and the text of the file. An
    /// interface so the page is tested without dialogs and without the disk.
    /// </summary>
    public interface IVariablesLibraryFiles
    {
        /// <summary>«Guardar como…»: the chosen path, or null when the user cancelled.</summary>
        string AskSavePath(string suggestedName);

        /// <summary>«Abrir…»: the chosen path, or null when the user cancelled.</summary>
        string AskOpenPath();

        /// <summary>Writes the text, replacing a file with that path only once it is complete. A failure throws (the page says it).</summary>
        void WriteText(string path, string text);

        /// <summary>The text of the file. A failure, or a file too large to be a library, throws (the page says it).</summary>
        string ReadText(string path);
    }

    /// <summary>The files of the machine.</summary>
    public sealed class VariablesLibraryFileShell : IVariablesLibraryFiles
    {
        /// <summary>A library of thousands of variables is far below this; a larger file is not one, and is not read into memory.</summary>
        internal const long MaxBytes = 8L * 1024 * 1024;

        private const string Filter = "Biblioteca de variables de RackCad (*.json)|*.json|Todos los archivos (*.*)|*.*";

        public string AskSavePath(string suggestedName)
        {
            var dialog = new Microsoft.Win32.SaveFileDialog
            {
                Title = "Exportar variables",
                Filter = Filter,
                DefaultExt = ".json",
                AddExtension = true,
                OverwritePrompt = true,
                FileName = suggestedName ?? "Variables.json",
            };
            return dialog.ShowDialog() == true ? dialog.FileName : null;
        }

        public string AskOpenPath()
        {
            var dialog = new Microsoft.Win32.OpenFileDialog
            {
                Title = "Importar variables",
                Filter = Filter,
                CheckFileExists = true,
                Multiselect = false,
            };
            return dialog.ShowDialog() == true ? dialog.FileName : null;
        }

        // The text goes to a temporary file in the same folder, then replaces the chosen one: an interrupted write never leaves half a library.
        public void WriteText(string path, string text)
        {
            var folder = Path.GetDirectoryName(path);
            var temp = Path.Combine(string.IsNullOrEmpty(folder) ? "." : folder, Path.GetFileName(path) + ".tmp-" + Guid.NewGuid().ToString("N"));
            try
            {
                File.WriteAllText(temp, text ?? string.Empty, new UTF8Encoding(false));
                File.Move(temp, path, true);
            }
            catch
            {
                try
                {
                    if (File.Exists(temp)) File.Delete(temp);
                }
                catch (Exception)
                {
                    // The temporary file could not be removed: the original error is the one that matters.
                }

                throw;
            }
        }

        public string ReadText(string path)
        {
            if (new FileInfo(path).Length > MaxBytes) throw new IOException("El archivo es demasiado grande para ser una biblioteca de variables.");
            return File.ReadAllText(path, Encoding.UTF8);
        }
    }
}
