using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Security.Cryptography;

namespace RackCad.StructuralSections.Visor
{
    /// <summary>What a run ends with. Each number means one thing.</summary>
    public static class VisorExitCode
    {
        /// <summary>There is a page and there is nothing to object to.</summary>
        public const int Clean = 0;

        /// <summary>There is a page, and it says that something does not match or that the control does not do its job.</summary>
        public const int DoesNotMatch = 1;

        /// <summary>There is no page.</summary>
        public const int NoPage = 2;

        /// <summary>The arguments were wrong. Nothing was done.</summary>
        public const int WrongUsage = 3;
    }

    /// <summary>What a run works with. The tests change one thing at a time.</summary>
    public sealed record VisorSetup
    {
        public IReadOnlyList<PieceSpec> Cases { get; init; } = Pieces.Cases;

        public PieceSpec Control { get; init; } = Pieces.Control;

        /// <summary>The root of the repository the program was built in.</summary>
        public string Repository { get; init; }

        public string TableDirectory { get; init; }

        public string GitCommand { get; init; } = "git";

        public static VisorSetup Default()
        {
            var folder = new DirectoryInfo(AppContext.BaseDirectory);

            while (folder != null && !File.Exists(Path.Combine(folder.FullName, "RackCad.sln")))
            {
                folder = folder.Parent;
            }

            if (folder == null)
            {
                throw new VisorException("El programa tiene que ejecutarse dentro del repositorio: ahí están la tabla y su versión.");
            }

            return new VisorSetup
            {
                Repository = folder.FullName,
                TableDirectory = Path.Combine(folder.FullName, "tools", "RackCad.StructuralSections.Visor", "tabla")
            };
        }
    }

    /// <summary>Compares, writes the page and says how it went.</summary>
    public static class VisorCommand
    {
        public const string Usage =
            "Visor de secciones de prueba. Escribe una página HTML que se abre sin conexión.\n\n" +
            "Uso: dotnet run --project tools/RackCad.StructuralSections.Visor [-- <archivo.html>]\n" +
            "Sin archivo, escribe artifacts/visor-secciones.html dentro del repositorio.\n\n" +
            "Termina con 0 si todo coincide; con 1 si la página dice que algo no coincide; con 2 si no hay página; con 3 si el uso es incorrecto.\n";

        public static int Run(string[] arguments, TextWriter output, TextWriter error, Func<VisorSetup> setup = null)
        {
            if (arguments.Length > 1 || arguments.Any(argument => argument.StartsWith("-", StringComparison.Ordinal) || string.IsNullOrWhiteSpace(argument)))
            {
                error.Write(Usage);
                return VisorExitCode.WrongUsage;
            }

            string path;
            VisorReport report;
            byte[] page;

            try
            {
                var with = (setup ?? VisorSetup.Default)();
                path = arguments.Length == 1 ? arguments[0] : Path.Combine(with.Repository, "artifacts", "visor-secciones.html");

                var comparison = ReferenceComparison.Run(with.TableDirectory, with.Cases, with.Control);
                report = VisorReport.Build(comparison, with.Cases, with.Control, Provenance.Read(with.Repository, path, with.GitCommand));
                page = PageWriter.Bytes(report);

                PageFile.Write(path, stream => stream.Write(page));
            }
            catch (Exception failure) when (failure is VisorException || failure is IOException || failure is UnauthorizedAccessException)
            {
                error.WriteLine("No hay página. " + failure.Message);
                return VisorExitCode.NoPage;
            }

            return Say(report, path, page, output, error);
        }

        private static int Say(VisorReport report, string path, byte[] page, TextWriter output, TextWriter error)
        {
            output.WriteLine("Página: " + path);
            output.WriteLine("SHA-256: " + Convert.ToHexString(SHA256.HashData(page)).ToLowerInvariant());
            output.WriteLine("Código: " + (report.Provenance.Commit ?? "desconocido") + (report.Provenance.State == CodeState.Clean
                ? string.Empty
                : report.Provenance.State == CodeState.Changed ? ", con cambios sin confirmar" : ", sin comprobar: " + report.Provenance.Reason));
            output.WriteLine("Coinciden " + report.Matching + " de " + report.Compared + " comparaciones.");

            foreach (var piece in report.Cases)
            {
                foreach (var one in piece.Drawings.Where(drawing => drawing.Comparison != null && !drawing.Comparison.Matches))
                {
                    error.WriteLine("No coincide: " + piece.Spec.Title + ", " + VisorNames.Of(one.Comparison.View) + ".");
                }
            }

            foreach (var problem in report.ControlProblems)
            {
                error.WriteLine("El control no da lo previsto. " + problem + ".");
            }

            return report.IsClean ? VisorExitCode.Clean : VisorExitCode.DoesNotMatch;
        }
    }
}
