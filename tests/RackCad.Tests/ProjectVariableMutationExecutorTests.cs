using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using RackCad.Application.Persistence;
using RackCad.Application.ProjectVariables;
using RackCad.Application.Systems.Shared;
using RackCad.Domain.Systems.Selective;
using Xunit;

namespace RackCad.Tests
{
    /// <summary>
    /// I-47 gate G11 — EJECUTAR un <see cref="MutationPlan"/> sobre el dibujo.
    ///
    /// <para>
    /// El ejecutor no decide nada: el plan ya dijo QUÉ tiene que cambiar y contra qué vistas. Su trabajo es
    /// escribirlo entero o no escribir nada. De ahí las dos mitades que se prueban aquí.
    /// </para>
    /// <para>
    /// La mitad PURA es el enlace destino↔dibujo. Un plan se construye contra una foto del dibujo, y entre
    /// esa foto y la escritura el dibujo pudo cambiar. Si una vista nombrada por el plan ya no está, la
    /// propagación sería parcial; si apareció una vista que el plan no nombra, esa vista se quedaría con el
    /// valor viejo y el rack quedaría divergente — que es exactamente el defecto que ID22A existe para
    /// impedir. Las dos cosas son motivo de cancelar, no de continuar con lo que sí se pueda.
    /// </para>
    /// <para>
    /// La mitad FÍSICA vive en el Plugin, que ninguna suite carga (ADR-0003) y que el CI no puede ejecutar sin
    /// AutoCAD, así que se fija con guardas de FUENTE. Fijan propiedad y orden — un solo Commit, un solo
    /// Regen, importar antes de la transacción, envolvente por hermano, cero replanificación. <b>No afirman
    /// que el dibujo quede bien</b>: eso es validación física y se cobra en G16.
    /// </para>
    /// </summary>
    public class ProjectVariableMutationExecutorTests
    {
        private const string RackA = "3f2b1c9e-6d4a-4f38-9b71-0c2a5e8d1f44";

        private static SelectivePalletDesignDocument Doc()
        {
            var design = new SelectivePalletDesign { VerticalClearance = 6.0 };
            var bay = new SelectiveBayDesign();
            bay.Levels.Add(new SelectiveCell
            {
                Pallet = new Tarima { Frente = 48, Alto = 50 },
                PalletCount = 1,
                BeamId = "BEAM_A",
                BeamPeralte = 4.5,
            });
            design.Bays.Add(bay);
            return SelectivePalletDesignDocument.From(design, RackA, "Rack A");
        }

        private static ProjectVariableScanEntry Vista(string definitionId)
            => ProjectVariableScanEntry.Selective(definitionId, RackA, Doc());

        private static DestinationBindingResult Bind(IReadOnlyList<ProjectVariableScanEntry> destinos, params string[] presentes)
            => MutationDestinationBinding.Bind(RackA, destinos, presentes);

        // ================================================================ el caso que sí enlaza

        [Fact]
        public void ENLAZA_CuandoElDibujoTieneEXACTAMENTE_LasVistasDelPlan()
        {
            var resultado = Bind(new[] { Vista("A1"), Vista("B2"), Vista("C3") }, "A1", "B2", "C3");

            Assert.True(resultado.IsBound);
            Assert.Null(resultado.Error);
        }

        [Fact]
        public void EL_ORDEN_NO_IMPORTA()
        {
            Assert.True(Bind(new[] { Vista("A1"), Vista("B2") }, "B2", "A1").IsBound);
        }

        /// <summary>Los handles de AutoCAD son hexadecimal: comparar por mayúsculas sería una diferencia inventada.</summary>
        [Fact]
        public void LA_CAJA_DEL_IDENTIFICADOR_NO_IMPORTA()
        {
            Assert.True(Bind(new[] { Vista("2ab") }, "2AB").IsBound);
        }

        // ================================================================ una vista del plan que ya no está

        [Fact]
        public void UNA_VISTA_DEL_PLAN_QUE_DESAPARECIO_CANCELA()
        {
            var resultado = Bind(new[] { Vista("A1"), Vista("B2") }, "A1");

            Assert.False(resultado.IsBound);
            Assert.Contains("B2", resultado.Error);
        }

        [Fact]
        public void EL_DIAGNOSTICO_NOMBRA_EL_RACK()
        {
            Assert.Contains(RackA, Bind(new[] { Vista("A1") }, "Z9").Error);
        }

        // ================================================================ una vista que el plan NO nombra

        /// <summary>
        /// La asimetría importa: una vista de más no es "una vista de menos al revés". Es un hermano que el
        /// plan no va a reescribir y que, por tanto, se quedaría mostrando el valor anterior.
        /// </summary>
        [Fact]
        public void UNA_VISTA_QUE_EL_PLAN_NO_NOMBRA_CANCELA()
        {
            var resultado = Bind(new[] { Vista("A1") }, "A1", "SORPRESA");

            Assert.False(resultado.IsBound);
            Assert.Contains("SORPRESA", resultado.Error);
        }

        [Fact]
        public void UNA_VISTA_DE_MAS_CANCELA_AUNQUE_TODAS_LAS_DEL_PLAN_ESTEN()
        {
            Assert.False(Bind(new[] { Vista("A1"), Vista("B2") }, "A1", "B2", "C3").IsBound);
        }

        // ================================================================ un plan que no puede ejecutarse

        [Fact]
        public void UN_RACK_SIN_NINGUNA_VISTA_DESTINO_CANCELA()
        {
            Assert.False(Bind(new ProjectVariableScanEntry[0], "A1").IsBound);
            Assert.False(Bind(null, "A1").IsBound);
        }

        [Fact]
        public void UN_DESTINO_SIN_IDENTIFICADOR_CANCELA()
        {
            Assert.False(Bind(new[] { ProjectVariableScanEntry.Selective(null, RackA, Doc()) }, "A1").IsBound);
            Assert.False(Bind(new[] { ProjectVariableScanEntry.Selective("   ", RackA, Doc()) }, "A1").IsBound);
        }

        [Fact]
        public void UN_DESTINO_NULO_CANCELA()
        {
            Assert.False(Bind(new ProjectVariableScanEntry[] { null }, "A1").IsBound);
        }

        /// <summary>Escribir dos veces la misma definición no es redundante: es escribirla una vez de más.</summary>
        [Fact]
        public void UN_DESTINO_REPETIDO_CANCELA()
        {
            Assert.False(Bind(new[] { Vista("A1"), Vista("A1") }, "A1").IsBound);
        }

        [Fact]
        public void SIN_NINGUNA_VISTA_EN_EL_DIBUJO_CANCELA()
        {
            Assert.False(Bind(new[] { Vista("A1") }).IsBound);
            Assert.False(MutationDestinationBinding.Bind(RackA, new[] { Vista("A1") }, null).IsBound);
        }

        /// <summary>
        /// Una definición que el dibujo no sabe nombrar no se puede demostrar ajena: cancelar es lo único
        /// honesto, igual que en el barrido (C4.7-1).
        /// </summary>
        [Fact]
        public void UNA_DEFINICION_PRESENTE_SIN_NOMBRE_CANCELA()
        {
            Assert.False(Bind(new[] { Vista("A1") }, "A1", null).IsBound);
            Assert.False(Bind(new[] { Vista("A1") }, "A1", "  ").IsBound);
        }

        // ================================================================ guardas de fuente del ejecutor

        private static DirectoryInfo RepoRoot()
        {
            var dir = new DirectoryInfo(AppContext.BaseDirectory);

            while (dir != null && !File.Exists(Path.Combine(dir.FullName, "RackCad.sln")))
            {
                dir = dir.Parent;
            }

            Assert.NotNull(dir);
            return dir;
        }

        private static string Executor()
            => File.ReadAllText(Path.Combine(
                RepoRoot().FullName, "src", "RackCad.Plugin", "ProjectVariableMutationExecutor.cs"));

        private static int Count(string source, string token)
        {
            var total = 0;
            var at = source.IndexOf(token, StringComparison.Ordinal);

            while (at >= 0)
            {
                total++;
                at = source.IndexOf(token, at + token.Length, StringComparison.Ordinal);
            }

            return total;
        }

        private static int At(string source, string token)
        {
            var at = source.IndexOf(token, StringComparison.Ordinal);
            Assert.True(at >= 0, "no se encontró: " + token);
            return at;
        }

        /// <summary>
        /// G11 es un SERVICIO permanente, no una superficie de usuario. Un comando aquí sería o bien producto
        /// —y eso es G16— o bien infraestructura descartable.
        /// </summary>
        [Fact]
        public void EL_EJECUTOR_NO_ES_UN_COMANDO()
        {
            Assert.DoesNotContain("CommandMethod", Executor());
        }

        [Fact]
        public void EL_EJECUTOR_CONSUME_UN_MutationPlan()
        {
            Assert.Contains("MutationPlan plan", Executor());
        }

        // ---------------------------------------------------------------- un solo Commit, un solo Regen

        [Fact]
        public void HAY_EXACTAMENTE_UN_COMMIT()
        {
            Assert.Equal(1, Count(Executor(), "Commit()"));
        }

        [Fact]
        public void HAY_EXACTAMENTE_UNA_TRANSACCION()
        {
            Assert.Equal(1, Count(Executor(), "StartTransaction()"));
        }

        [Fact]
        public void HAY_EXACTAMENTE_UN_REGEN()
        {
            var source = Executor();

            Assert.Equal(1, Count(source, "ApplyRegen"));
            Assert.DoesNotContain("Editor.Regen()", source);
        }

        /// <summary>
        /// Una operación que solo toca el registro no redibuja nada, así que tampoco regenera. I-74 Lote 08: borrar una vista también cambia
        /// el dibujo, y regenera.
        /// </summary>
        [Fact]
        public void EL_REGEN_ESTA_CONDICIONADO_A_QUE_HAYA_VISTAS()
        {
            Assert.Contains("ApplyRegen(document, prepared.Count > 0 || erasing.Count > 0)", Executor());
        }

        // ---------------------------------------------------------------- PREPARE fuera, MUTATE dentro

        [Fact]
        public void PREPARAR_OCURRE_ANTES_DE_ABRIR_LA_TRANSACCION()
        {
            var source = Executor();

            Assert.True(At(source, "PrepareRedraw(") < At(source, "StartTransaction()"));
        }

        [Fact]
        public void EL_EJECUTOR_NO_IMPORTA_BLOQUES_POR_SU_CUENTA()
        {
            var source = Executor();

            Assert.DoesNotContain("EnsureForPlan", source);
            Assert.DoesNotContain("BlockLibraryImporter", source);
        }

        [Fact]
        public void EL_PURGE_OCURRE_DESPUES_DEL_COMMIT()
        {
            var source = Executor();

            Assert.True(At(source, "Commit()") < At(source, "PurgeAfterCommit"));
        }

        /// <summary>
        /// I-74 Lote 08 (ADR-0060 §4), revisión única: un conteo que quita un fondo o un poste deja vistas sin su elemento. Como «Actualizar»,
        /// se borran; pero DENTRO de la misma transacción, después de escribir las demás y antes del único Commit, para que un fallo no deje
        /// medio dibujo. Si el rack se quedaría sin vistas, se cancela antes de abrirla. Ya no se cancela por una vista huérfana.
        /// </summary>
        [Fact]
        public void LAS_VISTAS_DE_LO_QUE_SE_QUITA_SE_BORRAN_EN_LA_MISMA_TRANSACCION()
        {
            var source = Executor();

            Assert.DoesNotContain("Aborted(Orphan(", source);
            Assert.True(At(source, "orphans.Count == views.Count") < At(source, "StartTransaction()"));
            Assert.True(At(source, "destination.Write(") < At(source, "EraseView(transaction, orphan, stale)"));
            Assert.True(At(source, "EraseView(transaction, orphan, stale)") < At(source, "transaction.Commit()"));
            Assert.Contains("ApplyRegen(document, prepared.Count > 0 || erasing.Count > 0)", source);
        }

        /// <summary>
        /// I-74 Lote 08, smoke de 19cba596: con «FON» de 2 a 1 por «Variables», la frontal seguía llamándose «S - frente F1», y de 1 a
        /// 2 seguía «S»; el «Actualizar» del editor sí la renombraba. Ahora cada frontal redibujada toma el nombre de la misma regla, con
        /// el número de fondos NUEVO, y se renombra DESPUÉS del único Commit, con el renombrador que nunca hace fallar la operación.
        /// </summary>
        [Fact]
        public void LAS_FRONTALES_TOMAN_EL_NOMBRE_QUE_LES_DA_ACTUALIZAR()
        {
            var source = Executor();
            var editor = File.ReadAllText(Path.Combine(RepoRoot().FullName, "src", "RackCad.Plugin", "RackSelectivoCommands.cs"));

            Assert.Contains("RackViewBaseName.LinkedSelectiveFrontal(baseName, fondo, fondoCount, shown.Variant.FondoSide)", editor); // I-78: with its side
            Assert.Equal(1, Count(source, "RackViewBaseName.LinkedSelectiveFrontal(name, fondo, fondoCount, shown.Variant.FondoSide)"));
            Assert.True(At(source, "frontal.PrepareRedraw(") < At(source, "RackViewBaseName.LinkedSelectiveFrontal(name, fondo, fondoCount, shown.Variant.FondoSide)"));
            Assert.True(At(source, "transaction.Commit()") < At(source, "PurgeAfterCommit(database, stale)"));
            Assert.True(At(source, "PurgeAfterCommit(database, stale)") < At(source, "in renaming)"));
            Assert.True(At(source, "in renaming)") < At(source, "RackBlockRenamer.SyncName(document, blockId, desired)"));
            Assert.True(At(source, "RackBlockRenamer.SyncName(document, blockId, desired)") < At(source, "ApplyRegen("));

            Assert.Equal("S", RackViewBaseName.LinkedSelectiveFrontal("S", fondo: 0, fondoCount: 1));
            Assert.Equal("S - frente F1", RackViewBaseName.LinkedSelectiveFrontal("S", fondo: 0, fondoCount: 2));
        }

        // ---------------------------------------------------------------- la envolvente es POR HERMANO

        /// <summary>
        /// El diseño se serializa UNA vez por rack —las vistas llevan el mismo JSON—, pero la envolvente NO:
        /// cada hermano conserva la suya, con sus campos desconocidos y su versión (I-11). Copiar una sola
        /// envolvente a todas las vistas destruiría exactamente eso.
        /// </summary>
        [Fact]
        public void LA_ENVOLVENTE_SE_COMPONE_CON_LA_DEL_PROPIO_HERMANO()
        {
            var source = Executor();

            Assert.Equal(1, Count(source, "RackEmbedComposer.Compose("));

            var at = At(source, "RackEmbedComposer.Compose(");
            var call = source.Substring(at, Math.Min(200, source.Length - at));

            Assert.Contains("view.Embed", call);
        }

        [Fact]
        public void EL_DISENO_SE_SERIALIZA_UNA_VEZ_POR_RACK()
        {
            Assert.Equal(1, Count(Executor(), "Serialize(rack.AuthoredOutput)"));
        }

        // ---------------------------------------------------------------- cero replanificación

        /// <summary>
        /// El ejecutor no vuelve a decidir. Si recalculara el efectivo, el alcance o el preflight, el plan
        /// dejaría de ser lo que se aprobó y "cero mutación en fallo" dejaría de ser demostrable.
        /// </summary>
        [Fact]
        public void EL_EJECUTOR_NO_REPLANIFICA()
        {
            var source = Executor();

            Assert.DoesNotContain("ProjectVariableMutationPreflight", source);
            Assert.DoesNotContain("ProjectVariableConsumerDiscovery", source);
            Assert.DoesNotContain("SelectiveEffectiveDesignResolver", source);
            Assert.DoesNotContain("SelectiveAuthoredAuthority", source);
        }

        [Fact]
        public void EL_ENLACE_DESTINO_LO_DECIDE_LA_CAPA_PURA()
        {
            Assert.Contains("MutationDestinationBinding.Bind(", Executor());
        }

        // ---------------------------------------------------------------- el registro pasa por su guarda

        [Fact]
        public void EL_REGISTRO_SE_ESCRIBE_POR_SU_GUARDA_Y_ANTES_DEL_COMMIT()
        {
            var source = Executor();

            Assert.Contains("ProjectVariablesRegistry.TryWrite", source);
            Assert.True(At(source, "ProjectVariablesRegistry.TryWrite") < At(source, "Commit()"));
        }

        // ---------------------------------------------------------------- I-74 (P-23j): relectura, catálogo y aborto

        private static int After(string source, string token, int from)
        {
            var at = source.IndexOf(token, from, StringComparison.Ordinal);
            Assert.True(at > from, "no se encontró «" + token + "» después de la posición " + from);
            return at;
        }

        /// <summary>
        /// Un plan que solo toca racks también exige relectura cuando un rack lleva el peralte vinculado (V5 §8). Quién la exige lo decide
        /// Application; el ejecutor consulta el predicado y no decide nada más.
        /// </summary>
        [Fact]
        public void LA_RELECTURA_LA_DECIDE_RequiresReread()
        {
            var source = Executor();

            Assert.Contains("if (RegistryCommit.RequiresReread(plan))", source);
            Assert.Equal(1, Count(source, "RequiresReread("));
            Assert.DoesNotContain("PlanReadSet.IsEmpty", source);
            Assert.True(At(source, "RegistryCommit.RequiresReread(plan)") < At(source, "ProjectVariablesRegistry.Read(transaction, database)"));
        }

        /// <summary>
        /// El catálogo que recibe <c>Prepare</c> es el de producto que PREPARE cargó para dibujar, y un bloqueo aborta antes de escribir el
        /// registro y antes de la primera vista.
        /// </summary>
        [Fact]
        public void EL_ORDEN_ES_PREPARE_CON_CATALOGO_BLOQUEO_ABORTO_REGISTRO_VISTAS_Y_COMMIT()
        {
            var source = Executor();

            Assert.Equal(1, Count(source, "RackCatalogLoader.Load()"));
            Assert.True(At(source, "var catalog = RackCatalogLoader.Load();") < At(source, "StartTransaction()"));

            var prepare = At(source, "RegistryCommit.Prepare(plan, lastRead, currentEntries, catalog)");
            var blocked = After(source, "commit.IsBlocked", prepare);
            var aborted = After(source, "MutationExecutionResult.Aborted(commit.Error)", blocked);
            var registry = After(source, "ProjectVariablesRegistry.TryWrite(", aborted);
            var views = After(source, "destination.Write(", registry);
            After(source, "transaction.Commit()", views);
        }

        /// <summary>
        /// La guarda vive en Application: el ejecutor solo pasa el catálogo, consulta <c>RequiresReread</c> y aborta. Sigue sin replanificar,
        /// sin resolver y sin acreditar autoridades (ADR-0003).
        /// </summary>
        [Fact]
        public void EL_EJECUTOR_SIGUE_SIN_REPLANIFICAR_NI_RESOLVER_NI_ACREDITAR_AUTORIDADES()
        {
            var source = Executor();

            Assert.DoesNotContain("ProjectVariablesBatch", source);
            Assert.DoesNotContain("Batch.Plan", source);
            Assert.DoesNotContain("ProjectVariableMutationPreflight", source);
            Assert.DoesNotContain("SelectiveEffectiveDesignResolver", source);
            Assert.DoesNotContain("SelectiveAuthoredAuthority", source);
            Assert.DoesNotContain("SelectiveSplitFitGuard", source);
        }

        // ---------------------------------------------------------------- el plan sigue sin ser físico

        /// <summary>
        /// La promesa que hace demostrable "cero mutación en fallo": el plan describe, no toca. Si un
        /// <c>ObjectId</c> entrara en la capa pura, la mitad del contrato dejaría de poder probarse aquí.
        ///
        /// <para>
        /// I-49 G5 (V6 P28.4, guarda G5) la extiende al núcleo de expresiones, <c>RackCad.Application.Expressions</c>,
        /// entero y con sus subcarpetas: parsear, enlazar y evaluar también son capa pura. I-49 G6 la extiende a la
        /// autoridad neutral de unidades, <c>RackCad.Application.Units</c>, que el núcleo consume.
        /// </para>
        /// </summary>
        [Fact]
        public void LA_CAPA_PURA_SIGUE_SIN_CONOCER_EL_DIBUJO()
        {
            var application = Path.Combine(RepoRoot().FullName, "src", "RackCad.Application");
            var nucleo = Path.Combine(application, "Expressions");
            var unidades = Path.Combine(application, "Units");

            Assert.True(Directory.Exists(nucleo), "No existe el núcleo de expresiones: " + nucleo);
            Assert.True(Directory.Exists(unidades), "No existe la autoridad de unidades: " + unidades);

            var archivosDelNucleo = Directory.GetFiles(nucleo, "*.cs", SearchOption.AllDirectories);
            Assert.NotEmpty(archivosDelNucleo);

            var archivosDeUnidades = Directory.GetFiles(unidades, "*.cs", SearchOption.AllDirectories);
            Assert.NotEmpty(archivosDeUnidades);

            var archivos = Directory.GetFiles(Path.Combine(application, "ProjectVariables"), "*.cs")
                .Concat(archivosDelNucleo)
                .Concat(archivosDeUnidades);

            foreach (var file in archivos)
            {
                // Sin los comentarios: la prohibición es sobre el CÓDIGO. Nombrar lo que no se usa —«no lleva
                // ObjectId»— es justamente la documentación de esta regla.
                var code = string.Join(
                    "\n",
                    File.ReadAllLines(file).Where(line => !line.TrimStart().StartsWith("//", StringComparison.Ordinal)));

                Assert.DoesNotContain("ObjectId", code);
                Assert.DoesNotContain("Autodesk.AutoCAD", code);
            }
        }
    }
}
