using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using Xunit;
using static RackCad.Tests.CustomPropertiesTestKit;

namespace RackCad.Tests
{
    /// <summary>
    /// I-54 G7 — T-GRD-08 del lado Core (Proposal V5 D-18.1, D-18.2, D-18.7 y D-19.3): el censo de comandos, clasificado por
    /// NOMBRE y no por un numero, y la forma del comando `RACKPROPIEDADES`.
    ///
    /// <para>
    /// La decision del Owner (G7A) fija los dos nombres: `RACKPROPIEDADES` con el alias `RPR`, un solo comportamiento para
    /// Rack y Proyecto y ningun otro alias ni comando por alcance. Ninguna suite carga el Plugin (ADR-0003), asi que el
    /// comando se fija por su forma: pide, elige, lee y escribe por el borde de G6, abre la ventana y pasa el intent; no
    /// decide autoridad, kind, unificacion, igualdad canonica ni frescura. La interaccion fisica es de G9.
    /// </para>
    /// <para>
    /// El censo de ventanas y el de la ayuda viven en las pruebas de UI, donde se ven los tipos (WindowCensusGuardTests y
    /// CustomPropertiesHelpCensusTests). Cada guarda se demuestra en rojo aqui mismo contra una variante del archivo real.
    /// </para>
    /// </summary>
    public class CustomPropertiesCommandGuardTests
    {
        internal const string CommandPath = "src/RackCad.Plugin/RackPropiedadesCommands.cs";

        /// <summary>El prompt de D-18.1, con la palabra clave del Proyecto.</summary>
        internal const string Prompt = "Selecciona un rack o [Proyecto]";

        /// <summary>
        /// El censo de APERTURA de G7, medido en `5c16ae8` (G7A rebasado sobre `origin/main` `104ef3a`): 33 registros en 15
        /// archivos, sin `RACKPROPIEDADES` ni `RPR`.
        /// </summary>
        internal static readonly string[] OpeningCommands =
        {
            "QCB", "QCM", "QUICKCABECERA", "QUICKCAMA", "RA", "RACKAYUDA", "RACKBOMTOTAL", "RACKCABECERA", "RACKCAD",
            "RACKCANTILEVER", "RACKDUPLICAR", "RACKEDITAR", "RACKLAYOUT", "RACKLISTA", "RACKPUSHBACK", "RACKRELLENAR",
            "RACKSECCION", "RACKSELECTIVO", "RACKSISTEMADINAMICO", "RACKVARIABLES", "RB", "RCB", "RCT", "RD", "RED", "RK",
            "RL", "RLY", "RPB", "RR", "RS", "RSD", "RVA",
        };

        /// <summary>Lo que G7 anade, EXACTAMENTE: el comando decidido por el Owner y su unico alias.</summary>
        internal static readonly string[] G7Commands = { "RACKPROPIEDADES", "RPR" };

        /// <summary>Lo que I-55 G15 anade, EXACTAMENTE: el comando de OD-1 A y su unico alias.</summary>
        internal static readonly string[] G15Commands = { "RACKPROYECTAR", "RPY" };

        /// <summary>Lo que I-65 F4 anade, EXACTAMENTE: el comando de linea del paquete de construccion (D-13), sin alias.</summary>
        internal static readonly string[] I65Commands = { "RACKRAMPAQUETE" };

        /// <summary>Lo que I-64 F1-T3A anade, EXACTAMENTE: el comando del panel de trabajo, sin alias.</summary>
        internal static readonly string[] F1PanelCommands = { "RACKPANEL" };

        /// <summary>
        /// Lo que I-64 F4-T3C2 anade, EXACTAMENTE: el comando de descarte explicito de los borradores del panel del documento activo
        /// (D-T3C2-09), sin alias, en <c>src/RackCad.Plugin/Workspace/WorkspacePanelCommand.cs</c>.
        /// </summary>
        internal static readonly string[] F4PanelDiscardCommands = { "RACKPANELDESCARTAR" };

        /// <summary>
        /// Lo que I-64 A-14 (fase 1, la ventana RackCad) anade, EXACTAMENTE: el menu clasico, que deja RACKCAD a la ventana, y las dos puertas
        /// de la ventana al editor de un sistema nuevo y a la biblioteca de disenos, sin alias, en <c>src/RackCad.Plugin/RackMenuCommands.cs</c>.
        /// </summary>
        internal static readonly string[] A14WindowCommands = { "RACKBIBLIOTECA", "RACKMENU", "RACKNUEVO" };

        /// <summary>
        /// Lo que I-64 A-14 (linea D, Dinamico) anade, EXACTAMENTE: la puerta de la ventana a un rack, que lee su diseno sin marca de Deshacer
        /// y escribe su borrador, sin alias, en <c>src/RackCad.Plugin/VentanaRackCad/RackCadRackDoorCommands.cs</c>.
        /// </summary>
        /// La segunda entrega de Dinámico (paso 4) añade «Insertar vista…» (RACKDINAMICOINSERTAR, decisión 10 del prototipo) y el Dinámico nuevo de la ventana (RACKDINAMICONUEVO), en el mismo archivo.
        internal static readonly string[] A14DynamicDoorCommands = { "RACKDINAMICOABRIR", "RACKDINAMICOAPLICAR", "RACKDINAMICOINSERTAR", "RACKDINAMICONUEVO" };

        /// <summary>
        /// Lo que I-64 A-14 (linea D, Selectivo E1-A) anade, EXACTAMENTE: la puerta de la ventana a un Selectivo, que lee su diseno efectivo
        /// sin marca de Deshacer y escribe su borrador con la mitad de dibujo de «Actualizar», sin alias, en
        /// <c>src/RackCad.Plugin/VentanaRackCad/RackCadRackDoorCommands.cs</c>. La base se fija de nuevo con estos dos nombres.
        /// </summary>
        /// La entrega 2 de Selectivo (parte A) anade «Insertar vista…» de un Selectivo (RACKSELECTIVOINSERTAR), en el mismo archivo y sin alias.
        /// La tercera tanda (A2) anade el Selectivo nuevo de la ventana (RACKSELECTIVONUEVO), en el mismo archivo y sin alias.
        internal static readonly string[] A14SelectiveDoorCommands = { "RACKSELECTIVOABRIR", "RACKSELECTIVOAPLICAR", "RACKSELECTIVOINSERTAR", "RACKSELECTIVONUEVO" };

        /// <summary>
        /// Lo que la cuarta tanda de I-64 A-14 (parte «ut», UT-03) anade, EXACTAMENTE: la puerta de la ventana a un diseno de su biblioteca en su
        /// editor clasico (RACKBIBLIOTECAABRIR), que toma la peticion numerada que guardo la ventana, sin alias, en
        /// <c>src/RackCad.Plugin/RackBibliotecaCommands.cs</c>. La base se fija de nuevo con este nombre.
        /// </summary>
        internal static readonly string[] A14UtilityCommands = { "RACKBIBLIOTECAABRIR" };

        /// <summary>
        /// Lo que I-64 (cuarta tanda, parte cb) anade, EXACTAMENTE: la puerta de la ventana a una cabecera suelta, que la lee sin marca de
        /// Deshacer y la escribe con la mitad de dibujo de «Actualizar» de RACKEDITAR, sin alias, en
        /// <c>src/RackCad.Plugin/VentanaRackCad/RackCadCabeceraDoorCommands.cs</c>. La base se fija de nuevo con estos dos nombres.
        /// La septima tanda (T7 cab) anade «Insertar vista…» de una cabecera (RACKCABECERAINSERTAR) y la cabecera nueva de la ventana
        /// (RACKCABECERANUEVO), en el mismo archivo y sin alias. RACKCABECERA y RCB siguen en el censo de apertura: abren la ventana, no cambian de nombre.
        /// </summary>
        internal static readonly string[] A14CabeceraDoorCommands = { "RACKCABECERAABRIR", "RACKCABECERAAPLICAR", "RACKCABECERAINSERTAR", "RACKCABECERANUEVO" };

        /// <summary>
        /// Lo que la cuarta tanda de la ventana RackCad (va) anade, EXACTAMENTE: la puerta de la pagina «Variables», que lee el registro sin
        /// marca de Deshacer y escribe todo su borrador en una orden, sin alias, en <c>src/RackCad.Plugin/VentanaRackCad/RackCadVariablesDoorCommands.cs</c>.
        /// </summary>
        internal static readonly string[] A14VariablesDoorCommands = { "RACKVARIABLESAPLICAR", "RACKVARIABLESLEER" };

        /// <summary>
        /// Lo que I-64 A-14 (linea D, cuarta tanda, parte «bom») anade, EXACTAMENTE: la lectura del BOM del dibujo para la pagina «BOM y lista
        /// de racks», sin marca de Deshacer y sin alias, en <c>src/RackCad.Plugin/RackInventarioCommands.Ventana.cs</c>. RACKLISTA, RL,
        /// RACKBOMTOTAL y RB siguen en el censo de apertura: cambian de archivo (abren la pagina, BM-11), no de nombre.
        /// </summary>
        internal static readonly string[] A14BomCommands = { "RACKBOMLEER" };

        /// <summary>
        /// T5 al (I-64, quinta tanda, «Almacén»): la puerta de la pagina «Almacén» de la ventana, que lee la planta y el sitio sin marca de
        /// Deshacer y coloca la rejilla o el relleno en una orden, sin alias, en <c>src/RackCad.Plugin/RackLayoutCommands.Ventana.cs</c>.
        /// RACKLAYOUT, RLY, RACKRELLENAR y RR siguen con sus ventanas clasicas (pregunta 10 del prototipo).
        /// T6 rl (AL-S14): RLY y RR abren la pagina «Almacén» y se mudan a ese archivo; siguen en el censo de apertura (cambian de archivo,
        /// no de nombre). RACKLAYOUT y RACKRELLENAR siguen con sus ventanas clasicas.
        /// </summary>
        internal static readonly string[] A14WarehouseCommands = { "RACKALMACENCOLOCAR", "RACKALMACENLEER" };

        /// <summary>
        /// T5 cm (I-64, quinta tanda): la puerta de la ventana a una cama de rodamiento, que la lee sin marca de Deshacer, la escribe con la
        /// mitad de dibujo de «Actualizar» de RACKEDITAR e inserta una cama nueva de «Nuevo», sin alias, en
        /// <c>src/RackCad.Plugin/VentanaRackCad/RackCadCamaDoorCommands.cs</c>. La base se fija de nuevo con estos tres nombres.
        /// </summary>
        internal static readonly string[] A14CamaDoorCommands = { "RACKCAMAABRIR", "RACKCAMAAPLICAR", "RACKCAMANUEVO" };

        /// <summary>
        /// Lo que la quinta tanda de I-64 (parte ct) anade, EXACTAMENTE: la puerta de la ventana a una linea Cantilever, que la lee sin marca de
        /// Deshacer (RACKCANTILEVERABRIR), la redibuja con la mitad de dibujo de RACKEDITAR (RACKCANTILEVERAPLICAR), le inserta vistas
        /// (RACKCANTILEVERINSERTAR) e inserta una linea nueva de la ventana (RACKCANTILEVERNUEVO), sin alias, en
        /// <c>src/RackCad.Plugin/VentanaRackCad/RackCadCantileverDoorCommands.cs</c>. La base se fija de nuevo con estos cuatro nombres.
        /// </summary>
        internal static readonly string[] A14CantileverDoorCommands = { "RACKCANTILEVERABRIR", "RACKCANTILEVERAPLICAR", "RACKCANTILEVERINSERTAR", "RACKCANTILEVERNUEVO" };

        /// <summary>
        /// Lo que la quinta tanda de la ventana RackCad (parte «pb», T5 pb) anade, EXACTAMENTE: la puerta de un Push Back, que lee sin marca de
        /// Deshacer y escribe, inserta vistas o inserta un rack nuevo en una orden cada una, sin alias, en
        /// <c>src/RackCad.Plugin/VentanaRackCad/RackCadPushBackDoorCommands.cs</c>. La base se fija de nuevo con estos cuatro nombres.
        /// </summary>
        internal static readonly string[] A14PushBackDoorCommands = { "RACKPUSHBACKABRIR", "RACKPUSHBACKAPLICAR", "RACKPUSHBACKINSERTAR", "RACKPUSHBACKNUEVO" };

        /// <summary>
        /// Lo que la sexta tanda de la ventana RackCad (parte «at», T6 at) anade, EXACTAMENTE: «Actualizar todo», que escribe todos los borradores
        /// con cambios del dibujo en una orden y una transaccion (un «U»), sin alias, en
        /// <c>src/RackCad.Plugin/VentanaRackCad/RackCadUpdateAllCommands.cs</c>. La base se fija de nuevo con este nombre.
        /// </summary>
        internal static readonly string[] A14UpdateAllCommands = { "RACKACTUALIZARTODO" };

        /// <summary>
        /// Lo que la septima tanda de la ventana RackCad (parte «per», T7 per) anade, EXACTAMENTE: la puerta de la pagina «Perfil estructural», que
        /// dibuja la seccion aprobada con la materializacion de RACKSECCION en una orden (un solo «U»), sin alias, en
        /// <c>src/RackCad.Plugin/RackSeccionCommands.Ventana.cs</c>. RACKSECCION sigue en el censo de apertura: abre la pagina, no cambia de nombre.
        /// </summary>
        internal static readonly string[] A14StructuralSectionDoorCommands = { "RACKSECCIONINSERTAR" };

        /// <summary>
        /// Lo que I-76 (plantillas de dibujo) anade, EXACTAMENTE: la puerta de la pagina «Plantillas», que lee el registro sin marca de Deshacer
        /// y escribe una plantilla con todos los racks que la usan en una orden (un solo «U»), sin alias, en
        /// <c>src/RackCad.Plugin/VentanaRackCad/RackCadTemplatesDoorCommands.cs</c>. Reemplaza a RACKCABECERATIPO (I-75), que no llego a main.
        /// </summary>
        internal static readonly string[] I76TemplatesDoorCommands = { "RACKPLANTILLASAPLICAR", "RACKPLANTILLASLEER" };

        /// <summary>
        /// I-78 Lote 5 (ADR-0077): RACKMEZZANINE abre la página «Mezzanine» de la ventana; RACKMEZZANINEABRIR lee un mezzanine del dibujo para ella (y
        /// corre dentro de RACKEDITAR), RACKMEZZANINEINSERTAR coloca las vistas marcadas y RACKMEZZANINEAPLICAR vuelve a dibujar las que tiene.
        /// </summary>
        internal static readonly string[] I78MezzanineCommands = { "RACKMEZZANINE", "RACKMEZZANINEABRIR", "RACKMEZZANINEINSERTAR", "RACKMEZZANINEAPLICAR" };

        /// <summary>
        /// I-88 (ADR-0085): RACKVIGA abre la página «Viga» de la ventana; RACKVIGAABRIR lee una viga del dibujo, o sus plantillas, para ella (y corre dentro de RACKEDITAR),
        /// RACKVIGAINSERTAR coloca las vistas marcadas y RACKVIGAAPLICAR vuelve a dibujar una viga, o una plantilla con todas las suyas.
        /// </summary>
        internal static readonly string[] I88SteelBeamCommands = { "RACKVIGA", "RACKVIGAABRIR", "RACKVIGAINSERTAR", "RACKVIGAAPLICAR" };

        /// <summary>I-88 (ADR-0086): las mismas cuatro para la página «Columna».</summary>
        internal static readonly string[] I88SteelColumnCommands = { "RACKCOLUMNA", "RACKCOLUMNAABRIR", "RACKCOLUMNAINSERTAR", "RACKCOLUMNAAPLICAR" };

        /// <summary>I-88 (ADR-0087): y para la página «Marco rígido».</summary>
        internal static readonly string[] I88SteelFrameCommands = { "RACKMARCO", "RACKMARCOABRIR", "RACKMARCOINSERTAR", "RACKMARCOAPLICAR" };

        /// <summary>Lo que I-82 anade, EXACTAMENTE: analizar y aligerar el dibujo, sin alias, en <c>src/RackCad.Plugin/RackAligerarCommands.cs</c>.</summary>
        internal static readonly string[] I82PerformanceCommands = { "RACKRENDIMIENTO", "RACKALIGERAR" };

        /// <summary>Lo que I-81 anade, EXACTAMENTE: el renombrado secuencial de racks, sin alias, en <c>src/RackCad.Plugin/RackRenombrarCommands.cs</c>.</summary>
        internal static readonly string[] I81Commands = { "RACKRENOMBRAR" };

        /// <summary>
        /// Lo que la sexta tanda de la ventana RackCad (parte «lg», T6 lg) anade, EXACTAMENTE: la puerta de la pagina «Larguero», que inserta un
        /// larguero o un perfil AISC como pieza suelta en una orden (un solo «U»), sin alias, en <c>src/RackCad.Plugin/RackLargueroCommands.Ventana.cs</c>.
        /// RACKSECCION conserva su pagina «Perfil estructural». La base se fija de nuevo con este nombre.
        /// </summary>
        internal static readonly string[] A14LargueroDoorCommands = { "RACKLARGUEROINSERTAR" };

        /// <summary>I-95 (G4): la pieza suelta de Cantilever de la ventana, sin alias, en <c>src/RackCad.Plugin/RackCantileverPieceCommands.cs</c>.</summary>
        internal static readonly string[] I95CantileverPieceCommands = { "RACKCANTILEVERPIEZA" };

        /// <summary>I-95: «Recuperar» de un bloque sin identidad, desde la ventana, sin alias, en <c>src/RackCad.Plugin/RackIdentidadCommands.cs</c>.</summary>
        internal static readonly string[] I95IdentityCommands = { "RACKIDENTIDADRECUPERAR" };

        /// <summary>I-95: las propiedades de un rack sin abrir su editor, desde la ventana, sin alias, en <c>src/RackCad.Plugin/RackPropiedadesVentanaCommands.cs</c>.</summary>
        internal static readonly string[] I95PropertiesDoorCommands = { "RACKPROPIEDADESABRIR", "RACKPROPIEDADESAPLICAR" };

        /// <summary>El censo vigente: apertura, G7, G15, I-65, el panel de F1 y el descarte de F4-T3C2, cada nombre una vez.</summary>
        internal static readonly string[] Baseline = OpeningCommands.Concat(G7Commands).Concat(G15Commands).Concat(I65Commands).Concat(F1PanelCommands).Concat(F4PanelDiscardCommands).Concat(A14WindowCommands).Concat(A14DynamicDoorCommands).Concat(A14SelectiveDoorCommands).Concat(A14UtilityCommands).Concat(A14CabeceraDoorCommands).Concat(A14VariablesDoorCommands).Concat(A14BomCommands).Concat(A14WarehouseCommands).Concat(A14CamaDoorCommands).Concat(A14CantileverDoorCommands).Concat(A14PushBackDoorCommands).Concat(A14UpdateAllCommands).Concat(A14StructuralSectionDoorCommands).Concat(I76TemplatesDoorCommands).Concat(I81Commands).Concat(I78MezzanineCommands).Concat(I82PerformanceCommands).Concat(I88SteelBeamCommands).Concat(I88SteelColumnCommands).Concat(I88SteelFrameCommands).Concat(A14LargueroDoorCommands).Concat(I95CantileverPieceCommands).Concat(I95IdentityCommands).Concat(I95PropertiesDoorCommands).ToArray(); // I-95: A14LargueroDoorCommands; T5 al: A14WarehouseCommands; T5 cm: A14CamaDoorCommands; T5 ct: A14CantileverDoorCommands; T5 pb: A14PushBackDoorCommands; T6 at: A14UpdateAllCommands; T7 per: A14StructuralSectionDoorCommands

        // ================================================================ censo

        [Fact]
        public void TGrd08_ElCensoDeApertura_SonTreintaYTresNombresDistintos()
        {
            Assert.Equal(33, OpeningCommands.Length);
            Assert.Equal(OpeningCommands.Length, OpeningCommands.Distinct(StringComparer.Ordinal).Count());
            Assert.Empty(OpeningCommands.Intersect(G7Commands, StringComparer.Ordinal));
            Assert.Empty(OpeningCommands.Concat(G7Commands).Intersect(G15Commands, StringComparer.Ordinal));
        }

        [Fact]
        public void TGrd08_ElCensoDeComandosEsElDeAperturaMasRackPropiedadesRprRackProyectarYRpy()
        {
            Assert.Empty(CensusViolations(PluginCommandNames()));
        }

        [Fact]
        public void TGrd08_LosDosNombresNuevosSeRegistranSoloEnElArchivoDelComando()
        {
            var owners = PluginCommandRegistrations()
                .Where(registration => G7Commands.Contains(registration.Name, StringComparer.Ordinal))
                .Select(registration => registration.Path + ":" + registration.Name)
                .OrderBy(entry => entry, StringComparer.Ordinal)
                .ToList();

            Assert.Equal(new[] { CommandPath + ":RACKPROPIEDADES", CommandPath + ":RPR" }, owners);
        }

        public static TheoryData<string, string[]> CensusMutations() => new TheoryData<string, string[]>
        {
            { "falta el alias RPR", Baseline.Where(name => name != "RPR").ToArray() },
            { "falta el comando RACKPROPIEDADES", Baseline.Where(name => name != "RACKPROPIEDADES").ToArray() },
            { "un alias de mas", Baseline.Append("RPRO").ToArray() },
            { "un comando por alcance", Baseline.Append("RACKPROPIEDADESPROYECTO").ToArray() },
            { "el alias con otra grafia", Baseline.Where(name => name != "RPR").Append("rpr").ToArray() },
            { "el comando traducido", Baseline.Where(name => name != "RACKPROPIEDADES").Append("RACKPROPERTIES").ToArray() },
            { "el alias registrado dos veces", Baseline.Append("RPR").ToArray() },
            { "un comando de apertura desaparecido", Baseline.Where(name => name != "RVA").ToArray() },
            { "solo el numero cuadra", Baseline.Where(name => name != "RVA").Append("RPRO").ToArray() },
            { "falta RACKPROYECTAR", Baseline.Where(name => name != "RACKPROYECTAR").ToArray() },
            { "falta RPY", Baseline.Where(name => name != "RPY").ToArray() },
            { "un alias de mas de G15", Baseline.Append("RPYX").ToArray() },
            { "una segunda familia de proyeccion", Baseline.Append("RACKPROYECTARVISTAS").ToArray() },
            { "el alias de G15 con otra grafia", Baseline.Where(name => name != "RPY").Append("rpy").ToArray() },
            { "RACKPROYECTAR registrado dos veces", Baseline.Append("RACKPROYECTAR").ToArray() },
        };

        [Theory]
        [MemberData(nameof(CensusMutations))]
        public void TGrd08_ElCensoDetectaCualquierDesviacionDeNombre(string caso, string[] names)
        {
            Assert.True(CensusViolations(names).Count > 0, "el censo no detecta: " + caso);
        }

        // ================================================================ forma del comando

        [Fact]
        public void TGrd08_ElComandoPideEligeYDelegaEnElBorde_SinDecidir()
        {
            Assert.Empty(CommandViolations(CommandText()));
        }

        public static TheoryData<string, string, string> CommandMutations() => new TheoryData<string, string, string>
        {
            { "un alias de mas", "[CommandMethod(\"RPR\", RackCadWindowShortcuts.WindowFlags)]", "[CommandMethod(\"RPR\", RackCadWindowShortcuts.WindowFlags)] [CommandMethod(\"RPRO\")]" },
            { "el alias con otra grafia", "[CommandMethod(\"RPR\", RackCadWindowShortcuts.WindowFlags)]", "[CommandMethod(\"rpr\", RackCadWindowShortcuts.WindowFlags)]" },
            { "el alias con su propio comportamiento", "=> RackPropiedades();", "=> RackPropiedadesProyecto();" },
            { "un comando por alcance", "[CommandMethod(\"RACKPROPIEDADES\", RackCadWindowShortcuts.WindowFlags)]", "[CommandMethod(\"RACKPROPIEDADESPROYECTO\", RackCadWindowShortcuts.WindowFlags)]" },
            { "decide con la autoridad", "var read = CustomPropertiesExecutor.ReadRack(document, definitionId);", "var read = CustomPropertiesExecutor.ReadRack(document, definitionId); RackCustomPropertiesAuthority.Evaluate(null, null, null);" },
            { "confirma en Application sin el borde", "var preflight = CustomPropertiesPreflight.ForRack(read.Authority, intent);", "var preflight = CustomPropertiesPreflight.ForRack(read.Authority, intent); CustomPropertiesCommit.ForRack(null, null, null, null, null);" },
            { "escribe el bloque", "var result = CustomPropertiesExecutor.ExecuteRack(document, read.Selection, displayed, intent);", "var result = CustomPropertiesExecutor.ExecuteRack(document, read.Selection, displayed, intent); RackBlockData.Write(null, ObjectId.Null, null);" },
            { "lee el NOD con el store", "var execution = CustomPropertiesExecutor.ExecuteProject(document, window.Intent);", "new CustomPropertiesStore().Read(CustomPropertiesData.Read(null, null)); var execution = CustomPropertiesExecutor.ExecuteProject(document, window.Intent);" },
            { "aplica la mutacion", "var execution = CustomPropertiesExecutor.ExecuteProject(document, window.Intent);", "CustomPropertiesMutations.Apply(read.Collection, window.Intent); var execution = CustomPropertiesExecutor.ExecuteProject(document, window.Intent);" },
            { "abre la referencia para escribir", "OpenMode.ForRead", "OpenMode.ForWrite" },
            { "abre otra transaccion", "EditRack(document, definitionId);", "document.Database.TransactionManager.StartTransaction(); EditRack(document, definitionId);" },
            { "lee el payload al elegir", "EditRack(document, definitionId);", "RackCommandSupport.PickRackBlock(document, null, out _, out _); EditRack(document, definitionId);" },
            { "escanea el dibujo", "EditRack(document, definitionId);", "RackBlockFinder.ScanEnvelopes(null, null, true); EditRack(document, definitionId);" },
            { "mira la autoridad", ": RackCustomPropertiesDisplayedState.Capture(read.Authority);", ": read.Authority.Outcome == 0 ? null : RackCustomPropertiesDisplayedState.Capture(read.Authority);" },
            { "compara formas canonicas", "var preflight = CustomPropertiesPreflight.ForRackUnify(read.Authority, intent);", "var preflight = CustomPropertiesPreflight.ForRackUnify(read.Authority, intent); CustomPropertiesCanonicalForm.Of(null);" },
            { "decide la unificacion", "var preflight = CustomPropertiesPreflight.ForRackUnify(read.Authority, intent);", "var preflight = CustomPropertiesPreflight.ForRackUnify(read.Authority, intent); var ok = read.Workspace.ViewSummaries[0].IsUnifySourceAvailable;" },
            { "decide el kind", "EditRack(document, definitionId);", "KindHandlerRegistry.Default.TryGetIgnoreCase(null, out _); EditRack(document, definitionId);" },
            { "compone el sobre en el comando", "var result = CustomPropertiesExecutor.ExecuteRack(document, read.Selection, displayed, intent);", "var result = CustomPropertiesExecutor.ExecuteRack(document, read.Selection, displayed, intent); RackEmbedComposer.WithCustomProperties(null, null);" },
            { "salta el preflight de la edicion", "var preflight = CustomPropertiesPreflight.ForRack(read.Authority, intent);", "var preflight = CustomPropertiesPreflight.ForRackUnify(read.Authority, null);" },
            { "salta el preflight de la unificacion", "var preflight = CustomPropertiesPreflight.ForRackUnify(read.Authority, intent);", "var preflight = CustomPropertiesPreflight.ForRack(read.Authority, null);" },
            { "escribe sin el borde", "CustomPropertiesExecutor.ExecuteRackUnify(", "CustomPropertiesExecutorBis.ExecuteRackUnify(" },
            { "otra interaccion", Prompt, "Selecciona un rack" },
            { "otra palabra clave", "ProjectKeyword = \"Proyecto\"", "ProjectKeyword = \"Project\"" },
            { "usa MessageBox", "EditProject(document);", "System.Windows.MessageBox.Show(null); EditProject(document);" },
            { "regenera", "EditRack(document, definitionId);", "document.Editor.Regen(); EditRack(document, definitionId);" },
            { "captura otra familia", "catch (System.Exception ex)", "catch (Autodesk.AutoCAD.Runtime.Exception ex)" },
            { "calla el error", "RackCommandSupport.Report(ex);", "ex.ToString();" },
            { "no usa la ventana", "new RackCustomPropertiesWindow(read.Workspace, displayed, status)", "new RackProjectVariablesWindow(null)" },
            { "conoce Project Variables", "EditProject(document);", "ProjectVariablesRegistry.Read(null, null); EditProject(document);" },
        };

        [Theory]
        [MemberData(nameof(CommandMutations))]
        public void TGrd08_LaGuardaDetectaUnComandoQueSeSaleDelContrato(string caso, string original, string replacement)
        {
            var text = CommandText();

            Assert.Contains(original, text);
            Assert.True(CommandViolations(text.Replace(original, replacement)).Count > 0, "la guarda no detecta: " + caso);
        }

        // ================================================================ utilidades

        internal static string CommandText()
            => File.ReadAllText(Path.Combine(RepoRoot().FullName, CommandPath.Replace('/', Path.DirectorySeparatorChar))).Replace("\r\n", "\n");

        /// <summary>Cada registro <c>[CommandMethod("NOMBRE")]</c> del Plugin, con su archivo, fuera de lo generado.</summary>
        internal static IReadOnlyList<(string Path, string Name)> PluginCommandRegistrations()
        {
            var root = RepoRoot().FullName;

            return Directory.GetFiles(Path.Combine(root, "src", "RackCad.Plugin"), "*.cs", SearchOption.AllDirectories)
                .Where(path => !path.Split(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar)
                    .Any(segment => segment == "bin" || segment == "obj"))
                .SelectMany(path => Regex.Matches(File.ReadAllText(path), @"\[CommandMethod\(""(?<name>[^""]*)""")
                    .Select(match => (Path.GetRelativePath(root, path).Replace('\\', '/'), match.Groups["name"].Value)))
                .OrderBy(registration => registration.Item1, StringComparer.Ordinal)
                .ThenBy(registration => registration.Item2, StringComparer.Ordinal)
                .ToList();
        }

        internal static IReadOnlyList<string> PluginCommandNames()
            => PluginCommandRegistrations().Select(registration => registration.Name).ToList();

        /// <summary>
        /// Lo que separa un censo de la apertura mas los dos nombres de G7, comparando NOMBRES con mayusculas exactas. Vacia si
        /// cada nombre esperado aparece exactamente una vez y no aparece ningun otro: un numero que cuadra con un nombre de mas
        /// y otro de menos no pasa.
        /// </summary>
        internal static IReadOnlyList<string> CensusViolations(IEnumerable<string> names)
        {
            var violations = new List<string>();
            var expected = Baseline.ToList();
            var found = names.ToList();

            foreach (var group in found.GroupBy(name => name, StringComparer.Ordinal).Where(group => group.Count() > 1))
            {
                violations.Add("registrado " + group.Count() + " veces: " + group.Key);
            }

            foreach (var missing in expected.Except(found, StringComparer.Ordinal))
            {
                violations.Add("falta: " + missing);
            }

            foreach (var extra in found.Except(expected, StringComparer.Ordinal))
            {
                violations.Add("sin clasificar en el censo de G7 y G15: " + extra);
            }

            return violations;
        }

        /// <summary>
        /// Lo que el comando hace mal. Vacia si cumple D-18.1 y D-18.2 con la decision del Owner:
        /// <list type="bullet">
        /// <item>exactamente dos registros, `RACKPROPIEDADES` y `RPR`, y el alias es una llamada al MISMO metodo;</item>
        /// <item>el prompt «Selecciona un rack o [Proyecto]» con la palabra clave Proyecto;</item>
        /// <item>la eleccion resuelve la referencia a su definicion en una lectura, sin tocar el payload;</item>
        /// <item>la lectura y la escritura de las dos ramas pasan por <c>CustomPropertiesExecutor</c>, y el Rack por el preflight
        /// de Application antes de escribir;</item>
        /// <item>la ventana es <c>RackCustomPropertiesWindow</c> y el error sale por <c>RackCommandSupport.Report</c>;</item>
        /// <item>nada de autoridad, commit, store, NOD, bloques, barrido, kind, formas canonicas, opciones de unificacion,
        /// Project Variables, transacciones propias de escritura, regeneracion ni MessageBox.</item>
        /// </list>
        /// </summary>
        internal static IReadOnlyList<string> CommandViolations(string text)
        {
            var violations = new List<string>();
            var code = PluginSourceCode.Mask(text);
            var literals = PluginSourceCode.StringLiterals(text);

            var registrations = Regex.Matches(text, @"\[CommandMethod\(""(?<name>[^""]*)""").Select(match => match.Groups["name"].Value).ToList();

            if (!registrations.OrderBy(name => name, StringComparer.Ordinal).SequenceEqual(new[] { "RACKPROPIEDADES", "RPR" }, StringComparer.Ordinal))
            {
                violations.Add("los registros no son exactamente RACKPROPIEDADES y RPR: " + string.Join(", ", registrations));
            }

            // T6 rl (Owner, 2026-11-27, «La ventana, ya»): the two registrations carry the flags of the commands that open the window (no undo
            // marker, the selection kept: it designates the rack); the loop of the classic window stays in this file, RackPropiedadesClassic.
            // Correction 3 of the review: what this guard reads now is that classic loop (the one the classic menu runs) and the registration;
            // the registered command opens the window, and its path (RackIdOf, SelectedRacks, the inline read of the door) is guarded by
            // RackCadShortcutTests, which fixes that it only reads.
            if (!Regex.IsMatch(text, @"\[CommandMethod\(""RACKPROPIEDADES"", RackCadWindowShortcuts\.WindowFlags\)\]\s*public\s+void\s+RackPropiedades\s*\(\s*\)\s*\{"))
            {
                violations.Add("RACKPROPIEDADES no es el metodo publico RackPropiedades()");
            }

            if (!Regex.IsMatch(text, @"\[CommandMethod\(""RPR"", RackCadWindowShortcuts\.WindowFlags\)\]\s*public\s+void\s+\w+\s*\(\s*\)\s*=>\s*RackPropiedades\s*\(\s*\)\s*;"))
            {
                violations.Add("RPR no es una llamada al mismo RackPropiedades()");
            }

            if (!literals.Any(literal => literal.Contains(Prompt, StringComparison.Ordinal)))
            {
                violations.Add("falta la interaccion «" + Prompt + "»");
            }

            if (!Regex.IsMatch(text, @"\bProjectKeyword\s*=\s*""Proyecto""\s*;") || !Regex.IsMatch(code, @"\bGetEntity\s*\("))
            {
                violations.Add("la palabra clave del Proyecto no es Proyecto sobre la eleccion de entidad");
            }

            foreach (var required in new[]
                     {
                         @"\bCustomPropertiesExecutor\s*\.\s*ReadProject\s*\(",
                         @"\bCustomPropertiesExecutor\s*\.\s*ExecuteProject\s*\(",
                         @"\bCustomPropertiesExecutor\s*\.\s*ReadRack\s*\(",
                         @"\bCustomPropertiesExecutor\s*\.\s*ExecuteRack\s*\(",
                         @"\bCustomPropertiesExecutor\s*\.\s*ExecuteRackUnify\s*\(",
                         @"\bCustomPropertiesPreflight\s*\.\s*ForRack\s*\(",
                         @"\bCustomPropertiesPreflight\s*\.\s*ForRackUnify\s*\(",
                         @"\bRackCustomPropertiesDisplayedState\s*\.\s*Capture\s*\(",
                         @"\bnew\s+RackCustomPropertiesWindow\s*\(",
                         @"\bShowModalWindow\s*\(",
                         @"\bRackCommandSupport\s*\.\s*Report\s*\(\s*ex\s*\)",
                         @"\.\s*BlockTableRecord\b",
                     })
            {
                if (!Regex.IsMatch(code, required))
                {
                    violations.Add("no hace lo que el contrato pide: " + required);
                }
            }

            foreach (var forbidden in new[]
                     {
                         "RackCustomPropertiesAuthority", "CustomPropertiesCommit", "CustomPropertiesStore", "CustomPropertiesData",
                         "CustomPropertiesMutations", "CustomPropertiesWriteGuard", "CustomPropertiesCanonicalForm", "RackEmbedStore",
                         "RackEmbedDocument", "RackEmbedComposer", "RackBlockData", "RackBlockFinder", "ScanEnvelopes", "FindRackBlocks",
                         "PickRackBlock", "StartTransaction", "LockDocument", "Commit", "UpgradeOpen", "ForWrite", "KindHandlerRegistry",
                         "TryGetIgnoreCase", "CanonicalForm", "UnifyOptions", "IsUnifySourceAvailable", "Regen", "ApplyRegen",
                         "RedefineSystemBlock", "EnsureForPlan", "PurgeUnreferenced", "PurgeAfterCommit", "MessageBox",
                         "EditorDiscardPrompt",
                     })
            {
                if (Regex.IsMatch(code, @"\b" + forbidden + @"\b"))
                {
                    violations.Add("el comando nombra " + forbidden);
                }
            }

            if (Regex.IsMatch(code, @"ProjectVariable"))
            {
                violations.Add("el comando conoce Project Variables");
            }

            if (Regex.IsMatch(code, @"\bAuthority\s*\.\s*\w+"))
            {
                violations.Add("el comando mira dentro de la autoridad en lugar de pasarla");
            }

            if (Regex.Matches(code, @"\bInDocumentTransaction\s*\.\s*Run\s*\(").Count != 1)
            {
                violations.Add("la eleccion no es UNA lectura de la referencia");
            }

            if (Regex.Matches(code, @"\bnew\s+RackCustomPropertiesWindow\s*\(").Count != 2)
            {
                violations.Add("Rack y Proyecto no abren la misma ventana, una vez por rama");
            }

            foreach (Match match in Regex.Matches(code, @"\bcatch\b\s*(?<clause>\([^)]*\))?"))
            {
                if (!Regex.IsMatch(match.Groups["clause"].Value, @"^\(\s*System\s*\.\s*Exception\s+ex\s*\)$"))
                {
                    violations.Add("captura distinta de System.Exception: catch " + match.Groups["clause"].Value);
                }
            }

            return violations;
        }
    }
}
