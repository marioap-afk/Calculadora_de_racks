using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using Xunit;

namespace RackCad.UI.Tests
{
    /// <summary>
    /// I-54 G7 — T-GRD-08 del lado de la ayuda (Proposal V5 D-18.7): la referencia de RACKAYUDA documenta `RACKPROPIEDADES`
    /// con su unico alias `RPR`, y el censo de la ayuda se fija por PARES comando/alias, no por un numero.
    ///
    /// <para>
    /// Hasta G7 la ayuda no tenia censo propio. Se mide al abrir G7 (14 pares en `5c16ae8`) y se fija con el par nuevo. No se
    /// exige documentar los comandos que la ayuda ya no traia al abrir G7 —eso seria alcance ajeno—, pero todo lo que la
    /// ayuda nombra tiene que existir como registro del Plugin.
    /// </para>
    /// </summary>
    public sealed class CustomPropertiesHelpCensusTests
    {
        /// <summary>El censo de APERTURA de la ayuda, medido en `5c16ae8`.</summary>
        private static readonly (string Command, string Alias)[] OpeningHelp =
        {
            ("RACKCAD", "RK"), ("RACKSELECTIVO", "RS"), ("RACKCABECERA", "RCB"), ("QUICKCABECERA", "QCB"),
            ("RACKSISTEMADINAMICO", "RSD"), ("QUICKCAMA", "QCM"), ("RACKCANTILEVER", "RCT"), ("RACKEDITAR", "RED"),
            ("RACKDUPLICAR", "RD"), ("RACKLAYOUT", "RLY"), ("RACKRELLENAR", "RR"), ("RACKLISTA", "RL"),
            ("RACKBOMTOTAL", "RB"), ("RACKAYUDA", "RA"),
        };

        private static readonly (string Command, string Alias) G7Help = ("RACKPROPIEDADES", "RPR");

        /// <summary>I-55 G15 (OD-1 A): el comando de proyeccion y su unico alias.</summary>
        private static readonly (string Command, string Alias) G15Help = ("RACKPROYECTAR", "RPY");

        /// <summary>
        /// I-64 A-14, cuarta tanda, parte «ut» (UT-11, aceptada por el Owner): las cuatro ordenes registradas que la ayuda no traia.
        /// RACKMENU y RACKSECCION no tienen atajo (alias vacio): el censo las fija asi y la barrida del Plugin no busca un alias vacio.
        /// </summary>
        private static readonly (string Command, string Alias)[] T4UtHelp =
        {
            ("RACKMENU", ""), ("RACKPUSHBACK", "RPB"), ("RACKSECCION", ""), ("RACKVARIABLES", "RVA"),
        };

        /// <summary>I-79 (Lote 1): RACKTORRE abre «Nuevo» › «Torre de picking»; sin atajo (alias vacio), como RACKSECCION.</summary>
        private static readonly (string Command, string Alias) I79Help = ("RACKTORRE", "");

        /// <summary>I-81: el renombrado secuencial de racks, sin atajo.</summary>
        private static readonly (string Command, string Alias) I81Help = ("RACKRENOMBRAR", "");

        /// <summary>I-78 (Lote 5): RACKMEZZANINE abre «Nuevo» › «Mezzanine»; sin atajo (alias vacio), como RACKSECCION.</summary>
        private static readonly (string Command, string Alias) I78Help = ("RACKMEZZANINE", "");

        /// <summary>I-88: RACKVIGA abre «Nuevo» › «Viga»; sin atajo, como RACKMEZZANINE.</summary>
        private static readonly (string Command, string Alias) I88Help = ("RACKVIGA", "");

        /// <summary>I-88: y RACKCOLUMNA abre «Nuevo» › «Columna».</summary>
        private static readonly (string Command, string Alias) I88ColumnHelp = ("RACKCOLUMNA", "");

        /// <summary>I-88: y RACKMARCO abre «Nuevo» › «Marco rígido».</summary>
        private static readonly (string Command, string Alias) I88FrameHelp = ("RACKMARCO", "");

        [Fact]
        public void TGrd08_ElCensoDeLaAyudaEsElDeAperturaMasRackPropiedadesYRackProyectar()
        {
            Assert.Equal(14, OpeningHelp.Length);
            Assert.Empty(HelpViolations(RackCommandReference.Commands.Select(info => (info.Command, info.Alias))));
        }

        [Fact]
        public void TGrd08_LaAyudaDocumentaRackPropiedadesConSuUnicoAlias()
        {
            var entry = Assert.Single(RackCommandReference.Commands, info => info.Command == "RACKPROPIEDADES");

            Assert.Equal("RPR", entry.Alias);
            Assert.Equal("Editar y copiar", entry.Group);
            Assert.Single(RackCommandReference.Commands, info => info.Alias == "RPR");
            Assert.Single(RackCommandReference.Commands, info => info.Command.Contains("PROPIEDADES", StringComparison.Ordinal));
        }

        [Fact]
        public void G15_LaAyudaDocumentaRackProyectarConSuUnicoAlias()
        {
            var entry = Assert.Single(RackCommandReference.Commands, info => info.Command == "RACKPROYECTAR");

            Assert.Equal("RPY", entry.Alias);
            Assert.Equal("Editar y copiar", entry.Group);
            Assert.Single(RackCommandReference.Commands, info => info.Alias == "RPY");
            Assert.Single(RackCommandReference.Commands, info => info.Command.Contains("PROYECTAR", StringComparison.Ordinal));

            // Lo que el resumen tiene que dejar claro: vistas enlazadas del mismo rack, no copias, y que RACKDUPLICAR es el que copia.
            foreach (var required in new[] { "vistas", "enlazadas", "no copias", "RACKDUPLICAR" })
            {
                Assert.Contains(required, entry.Summary, StringComparison.OrdinalIgnoreCase);
            }
        }

        [Fact]
        public void TGrd08_ElResumenCuentaLoQueHace_SinFormulasNiPlantillas()
        {
            var summary = RackCommandReference.Commands.Single(info => info.Command == "RACKPROPIEDADES").Summary;

            // Lo que la orden de G7 pide contar: propiedades estables, los dos alcances, los diagnosticos de solo lectura y la
            // unificacion cuando las vistas de un rack difieren.
            foreach (var required in new[] { "propiedades", "estables", "rack", "proyecto", "solo lectura", "unific", "vistas" })
            {
                Assert.Contains(required, summary, StringComparison.OrdinalIgnoreCase);
            }

            // Y lo que no se documenta: las propiedades no son formulas, expresiones, plantillas ni variables de proyecto.
            foreach (var forbidden in new[] { "fórmula", "formula", "expresi", "plantilla", "variable" })
            {
                Assert.DoesNotContain(forbidden, summary, StringComparison.OrdinalIgnoreCase);
            }
        }

        [Fact]
        public void TGrd08_CadaComandoYAliasDeLaAyudaEstaRegistradoEnElPlugin()
        {
            var registered = PluginCommandNames();

            // La barrida mira de verdad: el censo del Plugin abre con 33 nombres, G7 anade dos y G15 otros dos.
            Assert.Contains("RACKAYUDA", registered);
            Assert.True(registered.Count >= 37, "la barrida apenas ve registros del Plugin.");

            // Parte «ut»: un alias vacio es una orden sin atajo, no un registro que buscar.
            var unregistered = RackCommandReference.Commands
                .SelectMany(info => new[] { info.Command, info.Alias })
                .Where(name => !string.IsNullOrEmpty(name))
                .Where(name => !registered.Contains(name, StringComparer.Ordinal))
                .ToList();

            Assert.True(unregistered.Count == 0, "la ayuda nombra registros que el Plugin no tiene: " + string.Join(", ", unregistered));
        }

        public static TheoryData<string, string[]> HelpMutations() => new TheoryData<string, string[]>
        {
            { "falta la entrada de G7", OpeningHelp.Select(Pair).Append(Pair(G15Help)).ToArray() },
            { "falta la entrada de G15", OpeningHelp.Select(Pair).Append(Pair(G7Help)).ToArray() },
            { "otro alias", Baseline().Append("RACKPROPIEDADES/RPRO").ToArray() },
            { "otro nombre", Baseline().Append("RACKPROPERTIES/RPR").ToArray() },
            { "entrada duplicada", Baseline().Append(Pair(G7Help)).ToArray() },
            { "una entrada de apertura desaparecida", Baseline().Skip(1).ToArray() },
            { "una entrada de mas", Baseline().Append("RACKPROPIEDADESPROYECTO/RPP").ToArray() },
            { "otro alias de G15", Baseline().Where(pair => pair != Pair(G15Help)).Append("RACKPROYECTAR/RPYX").ToArray() },
            { "una segunda familia de proyeccion", Baseline().Append("RACKPROYECTARVISTAS/RPV").ToArray() },
            { "entrada de G15 duplicada", Baseline().Append(Pair(G15Help)).ToArray() },
            { "falta una entrada de la parte ut", Baseline().Where(pair => pair != Pair(T4UtHelp[0])).ToArray() },
            { "un atajo inventado para RACKMENU", Baseline().Where(pair => pair != Pair(T4UtHelp[0])).Append("RACKMENU/RM").ToArray() },
        };

        [Theory]
        [MemberData(nameof(HelpMutations))]
        public void TGrd08_ElCensoDeLaAyudaDetectaCualquierDesviacion(string caso, string[] pairs)
        {
            var entries = pairs.Select(pair => pair.Split('/')).Select(parts => (parts[0], parts[1]));

            Assert.True(HelpViolations(entries).Count > 0, "el censo de la ayuda no detecta: " + caso);
        }

        private static string Pair((string Command, string Alias) entry) => entry.Command + "/" + entry.Alias;

        // Cuarta tanda: RACKVARIABLES/RVA lo añadieron ut (T4UtHelp) y va (VA-10); al integrar queda una sola vez, en T4UtHelp.
        private static IEnumerable<string> Baseline() => OpeningHelp.Append(G7Help).Append(G15Help).Concat(T4UtHelp).Append(I79Help).Append(I81Help).Append(I78Help).Append(I88Help).Append(I88ColumnHelp).Append(I88FrameHelp).Select(Pair);

        /// <summary>Vacia si la ayuda tiene exactamente los pares de apertura mas `RACKPROPIEDADES/RPR`, cada uno una vez.</summary>
        private static IReadOnlyList<string> HelpViolations(IEnumerable<(string Command, string Alias)> entries)
        {
            var violations = new List<string>();
            var expected = Baseline().ToList();
            var found = entries.Select(Pair).ToList();

            foreach (var group in found.GroupBy(pair => pair, StringComparer.Ordinal).Where(group => group.Count() > 1))
            {
                violations.Add("documentado " + group.Count() + " veces: " + group.Key);
            }

            violations.AddRange(expected.Except(found, StringComparer.Ordinal).Select(pair => "falta en la ayuda: " + pair));
            violations.AddRange(found.Except(expected, StringComparer.Ordinal).Select(pair => "sin clasificar en el censo de la ayuda: " + pair));
            return violations;
        }

        private static IReadOnlyList<string> PluginCommandNames()
        {
            var root = CustomPropertiesWindowTestKit.RepoRoot().FullName;

            return Directory.GetFiles(Path.Combine(root, "src", "RackCad.Plugin"), "*.cs", SearchOption.AllDirectories)
                .Where(path => !path.Split(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar)
                    .Any(segment => segment == "bin" || segment == "obj"))
                .SelectMany(path => Regex.Matches(File.ReadAllText(path), @"\[CommandMethod\(""(?<name>[^""]*)""")
                    .Select(match => match.Groups["name"].Value))
                .ToList();
        }
    }
}
