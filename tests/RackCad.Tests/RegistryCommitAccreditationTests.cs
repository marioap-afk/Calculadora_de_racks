using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using RackCad.Application.Catalogs;
using RackCad.Application.Expressions;
using RackCad.Application.Persistence;
using RackCad.Application.ProjectVariables;
using RackCad.Application.Systems.Selective;
using RackCad.Application.VentanaRackCad;
using RackCad.Domain.Systems.Selective;
using Xunit;
using static RackCad.Tests.PostPeralteCommitFixture;

namespace RackCad.Tests
{
    /// <summary>
    /// I-48 gate G4B — la acreditacion del RE-READ del commit (Proposal V8 R-01).
    ///
    /// <para>
    /// El plan se decide contra el registro que habia cuando se abrio la ventana; el commit escribe contra el
    /// registro que hay AHORA. Son dos documentos distintos, asi que la acreditacion del primero no vale para
    /// el segundo: una acreditacion pertenece a la lectura que se le dio. Antes de este gate el executor
    /// releia y aplicaba el cambio directamente sobre el resultado crudo, de modo que toda la precondicion de
    /// identidad se exigia solo en la via de planificacion.
    /// </para>
    /// <para>
    /// El orden es <b>leer, acreditar esa lectura, aplicar sobre el documento acreditado, escribir</b>. Y lo
    /// que estas pruebas exigen no es que el commit «aborte»: abortar tambien lo produciria un fallo posterior.
    /// Exigen evidencia de que <c>ApplyTo</c> NO se alcanzo. La evidencia es doble:
    /// </para>
    /// <list type="number">
    /// <item>no hay producto: un documento cambiado solo puede salir de <c>ApplyTo</c>, y no hay ninguno;</item>
    /// <item>el producto que <c>ApplyTo</c> HABRIA dado sobre esa misma entrada es destructivo y demostrable,
    /// asi que la assertion anterior no es vacia.</item>
    /// </list>
    /// <para>
    /// Y la garantia estructural no es una costumbre de revision: <c>RegistryMutation.ApplyTo</c> es internal,
    /// asi que el Plugin no puede llamarlo. Que el executor no pase un documento crudo es un error de
    /// compilacion, no un descuido posible.
    /// </para>
    /// </summary>
    public class RegistryCommitAccreditationTests
    {
        private const string GuidA = "11111111-1111-1111-1111-111111111111";
        private const string GuidB = "22222222-2222-2222-2222-222222222222";

        private static VariableId Id(string guid) => VariableId.Parse(guid);

        private static ProjectVariableDocument Entry(string guid, string name, double value)
            => new ProjectVariableDocument
            {
                VariableId = guid,
                Name = name,
                Type = VariableType.Length.ToString(),
                Definition = new ProjectVariableDefinitionDocument { Kind = "literal", Value = value },
            };

        private static ProjectVariablesDocument Document(params ProjectVariableDocument[] entries)
        {
            var document = ProjectVariablesDocument.CreateNew();
            document.Variables = new List<ProjectVariableDocument>(entries);
            return document;
        }

        /// <summary>El registro que el store SI acepta y la identidad NO: un VariableId por duplicado.</summary>
        private static ProjectVariablesDocument Ambiguo()
            => Document(Entry(GuidA, "Primera", 11.0), Entry(GuidA, "Segunda", 22.0));

        // ================================================================ nada que hacer

        [Fact]
        public void UNA_MUTACION_NONE_NO_FUERZA_RELECTURA_NI_PRODUCE_DOCUMENTO()
        {
            // Sin lectura siquiera: una operacion que solo toca racks no puede adquirir un modo de fallo nuevo
            // ni obligar a una relectura que no necesita.
            var preparation = RegistryCommit.Prepare(RegistryMutation.None, null);

            Assert.Equal(RegistryCommitOutcome.Unchanged, preparation.Outcome);
            Assert.Null(preparation.Changed);
            Assert.Null(preparation.Error);
            Assert.False(preparation.IsReady);
            Assert.False(preparation.IsBlocked);
        }

        [Fact]
        public void UNA_MUTACION_NONE_SIGUE_SIENDO_NONE_CON_UN_REGISTRO_AMBIGUO_DELANTE()
        {
            // El registro es inadministrable, pero la operacion no lo toca: no se le inventa un bloqueo.
            var preparation = RegistryCommit.Prepare(
                RegistryMutation.None, ProjectVariablesReadResult.Readable(Ambiguo()));

            Assert.Equal(RegistryCommitOutcome.Unchanged, preparation.Outcome);
            Assert.Null(preparation.Changed);
        }

        // ================================================================ la via feliz

        [Fact]
        public void UN_RE_READ_ACREDITADO_PRODUCE_EL_DOCUMENTO_A_ESCRIBIR()
        {
            var lastRead = ProjectVariablesReadResult.Readable(Document(Entry(GuidA, "Holgura", 11.0)));

            var preparation = RegistryCommit.Prepare(
                RegistryMutation.ChangeValue(Id(GuidA), VariableDefinition.Literal(19.0)), lastRead);

            Assert.True(preparation.IsReady);
            Assert.NotNull(preparation.Changed);
            Assert.Equal(19.0, Assert.Single(preparation.Changed.Variables).Definition.Value);
        }

        [Fact]
        public void EL_DOCUMENTO_RELEIDO_NO_SE_MUTA_AL_PREPARAR_EL_COMMIT()
        {
            var document = Document(Entry(GuidA, "Holgura", 11.0));

            var preparation = RegistryCommit.Prepare(
                RegistryMutation.ChangeValue(Id(GuidA), VariableDefinition.Literal(19.0)),
                ProjectVariablesReadResult.Readable(document));

            Assert.True(preparation.IsReady);
            Assert.NotSame(document, preparation.Changed);

            // El original sigue intacto: si preparar mutara su entrada, media operacion estaria aplicada antes
            // de que nadie decidiera escribirla.
            Assert.Equal(11.0, document.Variables[0].Definition.Value);
        }

        [Fact]
        public void UN_REGISTRO_AUSENTE_SIGUE_ADMITIENDO_LA_PRIMERA_VARIABLE()
        {
            // El caso legacy C-1: dibujo sin registro. Ausente NO es ilegible.
            var variable = ProjectVariable.Create(
                Id(GuidB), "Holgura", VariableType.Length, VariableDefinition.Literal(6.0));

            var preparation = RegistryCommit.Prepare(
                RegistryMutation.Add(variable), ProjectVariablesReadResult.Absent());

            Assert.True(preparation.IsReady);
            Assert.Equal(GuidB, Assert.Single(preparation.Changed.Variables).VariableId);
        }

        // ================================================================ fail-closed ANTES de aplicar

        [Fact]
        public void UN_RE_READ_CON_VARIABLEID_DUPLICADO_BLOQUEA_Y_NO_PRODUCE_NINGUN_DOCUMENTO()
        {
            var preparation = RegistryCommit.Prepare(
                RegistryMutation.Remove(Id(GuidA)), ProjectVariablesReadResult.Readable(Ambiguo()));

            Assert.True(preparation.IsBlocked);
            Assert.Contains(GuidA, preparation.Error);

            // La evidencia de que ApplyTo no se alcanzo: no existe producto. Un documento cambiado solo puede
            // salir de ApplyTo.
            Assert.Null(preparation.Changed);
        }

        [Fact]
        public void EL_BLOQUEO_NO_ES_VACIO_APPLYTO_SOBRE_ESA_MISMA_ENTRADA_SI_DESTRUIRIA_LAS_DOS_ENTRADAS()
        {
            // Sin este oraculo, la prueba anterior no distinguiria «no se aplico» de «se aplico y no hacia
            // nada». Aqui se llama a ApplyTo DIRECTAMENTE, como lo hacia el executor antes de G4B, y se
            // demuestra que el resultado era destructivo: Remove sobre un id duplicado borra AMBAS entradas.
            var ambiguo = Ambiguo();
            var comoAntes = RegistryMutation.Remove(Id(GuidA)).ApplyTo(ambiguo);

            Assert.Equal(2, ambiguo.Variables.Count);
            Assert.Empty(comoAntes.Variables);

            // Y la via del commit no llega ahi.
            var preparation = RegistryCommit.Prepare(
                RegistryMutation.Remove(Id(GuidA)), ProjectVariablesReadResult.Readable(ambiguo));

            Assert.True(preparation.IsBlocked);
            Assert.Null(preparation.Changed);
        }

        [Fact]
        public void UN_RE_READ_PRESENTE_PERO_ILEGIBLE_BLOQUEA_Y_JAMAS_ES_UN_REGISTRO_VACIO()
        {
            // Tratarlo como vacio y escribir encima destruiria en silencio todo lo que ese registro tuviera.
            var preparation = RegistryCommit.Prepare(
                RegistryMutation.Remove(Id(GuidA)),
                ProjectVariablesReadResult.Unreadable("El registro no se puede leer."));

            Assert.True(preparation.IsBlocked);
            Assert.Null(preparation.Changed);
            Assert.Equal("El registro no se puede leer.", preparation.Error);
        }

        [Fact]
        public void UN_RE_READ_DE_MAJOR_INCOMPATIBLE_BLOQUEA()
        {
            var preparation = RegistryCommit.Prepare(
                RegistryMutation.ChangeValue(Id(GuidA), VariableDefinition.Literal(19.0)),
                ProjectVariablesReadResult.IncompatibleMajor("Version mayor no compatible."));

            Assert.True(preparation.IsBlocked);
            Assert.Null(preparation.Changed);
        }

        [Fact]
        public void UN_RE_READ_QUE_NO_SE_CONSULTO_BLOQUEA_EN_LUGAR_DE_ASUMIR_VACIO()
        {
            var preparation = RegistryCommit.Prepare(RegistryMutation.Remove(Id(GuidA)), null);

            Assert.True(preparation.IsBlocked);
            Assert.Null(preparation.Changed);
        }

        // ================================================================ la garantia es estructural

        [Fact]
        public void EL_EXECUTOR_NO_APLICA_LA_MUTACION_SOBRE_EL_DOCUMENTO_CRUDO_DEL_RE_READ()
        {
            // La garantia que hace falta no es de estilo: `lastRead.Document` no puede volver a ser el
            // argumento directo de ApplyTo. Se comprueba en la FUENTE porque el executor necesita AutoCAD y no
            // se puede ejercitar en esta suite.
            var source = File.ReadAllText(SourcePath("src/RackCad.Plugin/ProjectVariableMutationExecutor.cs"));

            Assert.DoesNotContain("ApplyTo(", source);
            Assert.DoesNotContain("lastRead.Document", source);

            // Y lo que si hace: pasa por el seam que acredita primero. I-74 (P-23): con el catalogo de producto que el ejecutor cargo
            // en PREPARE, el mismo con el que la guarda de los medios frentes resuelve los racks en ambito.
            Assert.Contains("RegistryCommit.Prepare(plan, lastRead, currentEntries, catalog)", source);
            Assert.Contains("commit.IsBlocked", source);
        }

        [Fact]
        public void APPLYTO_NO_ES_ALCANZABLE_DESDE_EL_PLUGIN()
        {
            // internal, y Application solo abre sus internals a RackCad.Tests. Que el Plugin no pueda aplicar
            // un cambio sobre un documento sin acreditar es un error de compilacion, no una costumbre.
            var source = File.ReadAllText(SourcePath("src/RackCad.Application/ProjectVariables/MutationPlan.cs"));
            var csproj = File.ReadAllText(SourcePath("src/RackCad.Application/RackCad.Application.csproj"));

            Assert.Contains("internal ProjectVariablesDocument ApplyTo(", source);
            Assert.DoesNotContain("public ProjectVariablesDocument ApplyTo(", source);
            Assert.DoesNotContain("RackCad.Plugin", csproj);
        }

        // ================================================================ I-74 (P-23): la guarda de los medios frentes en el commit
        //
        // Proposal V5 §8. Un rack en ambito (su authored, o el de alguno de sus destinos, tiene la entrada del peralte) se acredita en
        // Prepare antes de cualquier escritura: el releido es el authored base de los destinos, el candidato C resuelve igual que el
        // efectivo E del plan, y si el peralte cambia entre el anterior A (o A0) y C, ningun medio frente que cabia deja de caber.

        private static VariableMutationPreflightResult ChangeX(ProjectVariablesDocument registry, double value,
            IReadOnlyList<ProjectVariableScanEntry> entries)
        {
            var result = ProjectVariableMutationPreflight.ChangeDefinition(registry, VariableId.Parse(X), VariableDefinition.Literal(value), entries);
            Assert.True(result.IsSuccess, result.Error);
            return result;
        }

        /// <summary>Un rack con el peralte vinculado a X (= 3) y un F1 partido al que le quedan 0.6 in con 3: con 3.5 cabe, con 4 no.</summary>
        private static CommitCase ChangingXTo(double value, RackCatalog catalog = null, Action<SelectivePalletDesign> shape = null)
        {
            catalog ??= Catalog();
            var design = SplitDesign(catalog);
            shape?.Invoke(design);
            var entries = new List<ProjectVariableScanEntry> { View(Rack(design, RackA, (PeralteToken, X))) };
            var registry = Registry(Peralte);
            return new CommitCase(ChangeX(registry, value, entries).Plan, Read(Registry(Peralte)), entries, catalog);
        }

        /// <summary>(a) X pasa de 3 a 4: el F1 que cabia con 0.6 in de resto deja de caber.</summary>
        private static CommitCase Breaking() => ChangingXTo(4.0);

        /// <summary>(d) X pasa a 3.5 (cabe), pero el rack cambio en el dibujo despues del plan.</summary>
        private static CommitCase StaleBase()
        {
            var fits = ChangingXTo(3.5);
            var drawn = ProjectVariableCloning.Clone(fits.Racks[0].Authored);
            drawn.VerticalClearance += 1.0;
            return fits with { Racks = new[] { ProjectVariableScanEntry.Selective(fits.Racks[0].DefinitionId, RackA, drawn) } };
        }

        /// <summary>(e) El efectivo del plan no es el que el candidato resuelve: E dice 3.75 y C da 3.5.</summary>
        private static CommitCase StaleEffective()
        {
            var fits = ChangingXTo(3.5);
            var rack = fits.Plan.RackMutations[0];
            var tampered = rack.AuthoredOutput.ToDomain();
            tampered.PostPeralte = 3.75;
            return fits with { Plan = MutationPlan.Of(fits.Plan.RegistryMutation, new[] { new RackMutation(rack.RackId, rack.AuthoredOutput, tampered, rack.Destinations) }, fits.Plan.PlanReadSet) };
        }

        /// <summary>(f) Dos racks que se rompen, barridos en orden inverso al de su RackId.</summary>
        private static CommitCase TwoBreakingInReverseOrder()
        {
            var catalog = Catalog();
            var entries = new List<ProjectVariableScanEntry>
            {
                View(Rack(SplitDesign(catalog), RackB, (PeralteToken, X))),
                View(Rack(SplitDesign(catalog), RackA, (PeralteToken, X))),
            };
            var registry = Registry(Peralte);
            var plan = ChangeX(registry, 4.0, entries).Plan;
            Assert.Equal(new[] { RackB, RackA }, plan.RackMutations.Select(rack => rack.RackId).ToArray());
            return new CommitCase(plan, Read(Registry(Peralte)), entries, catalog);
        }

        /// <summary>
        /// (g) Los mismos escalares efectivos y otro ajuste: <paramref name="adjustment"/> cambia en E (el efectivo del plan) o en el
        /// authored de salida (y por tanto en C). X pasa a 3.5, asi que la guarda se dispara y el ajuste de los dos tiene que ser el mismo.
        /// </summary>
        private static CommitCase SameScalarsOtherFit(string adjustment, string side)
        {
            var fits = ChangingXTo(3.5);
            var rack = fits.Plan.RackMutations[0];
            var width = FitOf(rack.EffectiveOutput, fits.Catalog).Entries.Single().Result.Width;

            if (side == "E")
            {
                var effective = new SelectiveEffectiveDesignResolver().Resolve(rack.AuthoredOutput, Registry(3.5)).Design;
                switch (adjustment)
                {
                    case "tramos": effective.Bays[0].Segments[0].Length -= 0.25; break;
                    case "BeamLengthOverride": effective.Bays[0].Levels[0].BeamLengthOverride = width + 2.0; break;
                    default: OwnPeralteOfPost0(effective.PostPeraltes); break;
                }

                return fits with { Plan = MutationPlan.Of(fits.Plan.RegistryMutation, new[] { new RackMutation(rack.RackId, rack.AuthoredOutput, effective, rack.Destinations) }, fits.Plan.PlanReadSet) };
            }

            var authored = ProjectVariableCloning.Clone(rack.AuthoredOutput);
            switch (adjustment)
            {
                case "tramos": authored.Bays[0].Segments[0].Length -= 0.25; break;
                case "BeamLengthOverride": authored.Bays[0].Levels[0].BeamLengthOverride = width + 2.0; break;
                default: OwnPeralteOfPost0(authored.PostPeraltes); break;
            }

            return fits with { Plan = MutationPlan.Of(fits.Plan.RegistryMutation, new[] { new RackMutation(rack.RackId, authored, rack.EffectiveOutput, rack.Destinations) }, fits.Plan.PlanReadSet) };
        }

        private static void OwnPeralteOfPost0(IList<double> peraltes)
        {
            while (peraltes.Count < 1) peraltes.Add(0.0);
            peraltes[0] = 3.25;
        }

        /// <summary>Un rack con la holgura vertical rota (variable ausente) y el peralte vinculado a X.</summary>
        private static List<ProjectVariableScanEntry> BrokenClearanceRack(RackCatalog catalog)
            => new List<ProjectVariableScanEntry> { View(Rack(SplitDesign(catalog), RackA, (ClearanceToken, Missing), (PeralteToken, X))) };

        private static ProjectVariablesBatchResult Batch(ProjectVariablesDocument registry, IReadOnlyList<ProjectVariableScanEntry> entries,
            IReadOnlyList<string> repairs, params ProjectVariableDraftRow[] rows)
        {
            var result = ProjectVariablesBatch.Plan(Read(registry), entries, new ProjectVariablesBatchRequest(rows, repairs));
            Assert.True(result.IsSuccess, string.Join(" | ", result.Errors.Select(error => error.Text)));
            return result;
        }

        /// <summary>(h) Un lote que solo repara el rack; entre el plan y el commit X cambia en el dibujo de 3 a 3.5.</summary>
        private static CommitCase RepairOnlyWithConcurrentX()
        {
            var catalog = Catalog();
            var entries = BrokenClearanceRack(catalog);
            var plan = Batch(Registry(Peralte), entries, new[] { RackA }).Plan;
            return new CommitCase(plan, Read(Registry(3.5)), entries, catalog);
        }

        /// <summary>(i) Un lote que repara el rack y lleva X de 3 a <paramref name="value"/>.</summary>
        private static CommitCase RepairAndChangeX(double? value)
        {
            var catalog = Catalog();
            var entries = BrokenClearanceRack(catalog);
            var rows = value.HasValue
                ? new[] { new ProjectVariableDraftRow(X, false, "Peralte", value.Value.ToString(System.Globalization.CultureInfo.InvariantCulture)) }
                : Array.Empty<ProjectVariableDraftRow>();
            var plan = Batch(Registry(Peralte), entries, new[] { RackA }, rows).Plan;
            return new CommitCase(plan, Read(Registry(Peralte)), entries, catalog);
        }

        /// <summary>(i2) X es una formula que refiere una variable ausente; su ChangeDefinition la recupera con <paramref name="value"/>.</summary>
        private static CommitCase RecoveringX(double value)
        {
            var catalog = Catalog();
            var entries = new List<ProjectVariableScanEntry> { View(Rack(SplitDesign(catalog), RackA, (PeralteToken, X))) };
            return new CommitCase(ChangeX(BrokenX(), value, entries).Plan, Read(BrokenX()), entries, catalog);
        }

        /// <summary>
        /// Un rack bloqueado por un fatal (una propiedad que esta version no conoce) con el peralte en ambito. Ningun planificador lo
        /// produce desde ese estado: el plan se construye a mano, como defensa en profundidad del commit.
        /// </summary>
        private static CommitCase FatalRack()
        {
            var catalog = Catalog();
            var drawn = Rack(SplitDesign(catalog), RackA, (PeralteToken, X), ("selective.noExiste", X));
            var entries = new List<ProjectVariableScanEntry> { View(drawn) };
            var output = ProjectVariableCloning.Clone(drawn);
            output.PropertyValues.Remove("selective.noExiste");
            var effective = new SelectiveEffectiveDesignResolver().Resolve(output, Registry(Peralte));
            Assert.True(effective.IsSuccess, effective.Error);
            var plan = MutationPlan.Of(RegistryMutation.None, new[] { new RackMutation(RackA, output, effective.Design, entries) });
            return new CommitCase(plan, Read(Registry(Peralte)), entries, catalog);
        }

        [Fact]
        public void UN_CAMBIO_QUE_DEJA_SIN_CABER_UN_MEDIO_FRENTE_QUE_CABIA_BLOQUEA_CON_PropagationRefusal()
        {
            var commit = Breaking().Prepare();

            Assert.True(commit.IsBlocked, "Se esperaba un bloqueo y el resultado fue " + commit.Outcome);
            Assert.StartsWith("El rack «Rack " + RackA.Substring(0, 4) + "» no admite el cambio de variables", commit.Error);
            Assert.Contains("el medio frente de F1 dejaría de caber", commit.Error);
            Assert.DoesNotContain("Reparar el rack", commit.Error);
            Assert.Null(commit.Changed);
        }

        [Fact]
        public void UN_MEDIO_FRENTE_QUE_YA_NO_CABIA_NO_BLOQUEA()
        {
            var catalog = Catalog();
            var previous = ChangingXTo(4.0, catalog, design => design.Bays[0].Segments[0].Length += 5.0);

            // El defecto es previo: con el peralte de ahora (3) ya no cabia.
            Assert.Contains(new SelectiveSplitKey(0, 0), SelectiveSplitFitGuard.NotFitting(FitOf(previous.Racks[0].Authored.ToDomain(), catalog)));

            var commit = previous.Prepare();

            Assert.True(commit.IsReady, commit.Error);
            Assert.Equal(4.0, commit.Changed.Variables.Single(v => v.VariableId == X).Definition.Value);
        }

        [Fact]
        public void UN_CAMBIO_QUE_SOLO_MUEVE_LA_TOLERANCIA_DISPARA_LA_GUARDA()
        {
            var catalog = Catalog();
            var design = SplitDesign(catalog);
            var tolerance = design.PalletTolerance;
            var entries = new List<ProjectVariableScanEntry> { View(Rack(design, RackA, (PeralteToken, X), (ToleranceToken, Y))) };
            var registry = Registry(Peralte, y: tolerance);
            var plan = ProjectVariableMutationPreflight.ChangeDefinition(registry, VariableId.Parse(Y), VariableDefinition.Literal(tolerance - 0.5), entries);
            Assert.True(plan.IsSuccess, plan.Error);

            // I-74 Lote 02 (V3 §8, corrige EXP-08): la tolerancia acorta el larguero y el F1 deja de caber. El peralte no cambia, pero la
            // tolerancia es una de las Inputs de la guarda, asi que la guarda se dispara y el cambio entero se rechaza.
            Assert.Contains(new SelectiveSplitKey(0, 0), SelectiveSplitFitGuard.NotFitting(FitOf(plan.Plan.RackMutations[0].EffectiveOutput, catalog)));

            var commit = new CommitCase(plan.Plan, Read(Registry(Peralte, y: tolerance)), entries, catalog).Prepare();

            Assert.True(commit.IsBlocked, "Se esperaba un bloqueo y el resultado fue " + commit.Outcome);
            Assert.StartsWith("El rack ", commit.Error);
            Assert.Contains("con la holgura horizontal que le daría", commit.Error);
            Assert.Contains("porque el largo del larguero depende de la holgura horizontal", commit.Error);
            Assert.Null(commit.Changed);
            Assert.Equal(0, commit.RegistryWrites);
        }

        // ================================================================ I-74 Lote 02 (P-L02-14): el ambito y el disparo por Inputs
        //
        // V3 §8. Un rack esta en ambito si su authored de salida, o el de alguno de sus destinos, tiene la entrada de ALGUNA propiedad de
        // SelectiveSplitFitGuard.Inputs (el peralte y la tolerancia), en todo plan, incluido el de solo rack (RegistryMutation.None). El
        // disparo compara, en el orden de Inputs, el efectivo exacto del anterior (A o A0) con el de C. La holgura vertical no entra.

        /// <summary>Un rack partido con la tolerancia vinculada a Y (= su literal) y sin el peralte vinculado; Y baja 0.5 y el F1 deja de caber.</summary>
        private static CommitCase ToleranceOnlyLowered(out double tolerance)
        {
            var catalog = Catalog();
            var design = SplitDesign(catalog);
            tolerance = design.PalletTolerance;
            var entries = new List<ProjectVariableScanEntry> { View(Rack(design, RackA, (ToleranceToken, Y))) };
            var plan = ProjectVariableMutationPreflight.ChangeDefinition(
                Registry(Peralte, y: tolerance), VariableId.Parse(Y), VariableDefinition.Literal(tolerance - 0.5), entries);
            Assert.True(plan.IsSuccess, plan.Error);
            return new CommitCase(plan.Plan, Read(Registry(Peralte, y: tolerance)), entries, catalog);
        }

        /// <summary>Un plan de vinculo de solo rack (RegistryMutation.None) de la tolerancia literal de un rack partido a Y.</summary>
        private static CommitCase LinkingToleranceTo(double delta)
        {
            var catalog = Catalog();
            var design = SplitDesign(catalog);
            var tolerance = design.PalletTolerance;
            var entries = new List<ProjectVariableScanEntry> { View(Rack(design, RackA)) };
            var registry = Registry(Peralte, y: tolerance + delta);
            var link = ProjectVariableMutationPreflight.Link(registry, RackA, ProjectPropertyIds.SelectivePalletTolerance, VariableId.Parse(Y), entries);
            Assert.True(link.IsSuccess, link.Error);
            Assert.Equal(RegistryMutationKind.None, link.Plan.RegistryMutation.Kind);
            return new CommitCase(link.Plan, Read(Registry(Peralte, y: tolerance + delta)), entries, catalog);
        }

        [Fact]
        public void UN_RACK_SOLO_CON_LA_ENTRADA_DE_LA_TOLERANCIA_ESTA_EN_AMBITO_Y_SE_BLOQUEA()
        {
            var lowered = ToleranceOnlyLowered(out _);
            Assert.False(lowered.Racks[0].Authored.HasBindingEntry(ProjectPropertyIds.SelectivePostPeralte));
            Assert.True(RegistryCommit.RequiresReread(lowered.Plan));
            var before = Snapshot(lowered);

            var commit = lowered.Prepare();

            Assert.True(commit.IsBlocked, "Se esperaba un bloqueo y el resultado fue " + commit.Outcome);
            Assert.StartsWith("El rack «Rack " + RackA.Substring(0, 4) + "» no admite el cambio de variables: con la holgura horizontal que le daría, ", commit.Error);
            Assert.Contains("el medio frente de F1 dejaría de caber", commit.Error);
            Assert.Null(commit.Changed);
            Assert.Equal(0, commit.RegistryWrites);
            Assert.Equal(before, Snapshot(lowered));
        }

        /// <summary>CD-L03-83: lo que solo se avisa no se mide en el commit. La causa del medio frente la fija el metodo de arriba.</summary>
        [Fact]
        public void EL_COMMIT_SOLO_PIDE_LOS_BLOQUEOS()
        {
            var code = WorkspaceHostSource.Code("src/RackCad.Application/ProjectVariables/RegistryCommit.cs");

            Assert.Single(System.Text.RegularExpressions.Regex.Matches(code, @"\bSelectiveChangeReview\.Blocks\("));
            Assert.DoesNotMatch(@"\bSelectiveChangeReview\.Of\(", code);
        }

        [Fact]
        public void UN_RACK_SOLO_CON_LA_HOLGURA_VERTICAL_QUEDA_FUERA_DE_AMBITO()
        {
            var catalog = Catalog();
            var entries = new List<ProjectVariableScanEntry> { View(Rack(SplitDesign(catalog), RackA, (ClearanceToken, H))) };
            var plan = ProjectVariableMutationPreflight.ChangeDefinition(
                Registry(Peralte, h: 6.0), VariableId.Parse(H), VariableDefinition.Literal(7.0), entries);
            Assert.True(plan.IsSuccess, plan.Error);

            // Sin catalogo: un rack en ambito se rechazaria con MissingCatalogText. Este no esta en ambito.
            var commit = new CommitCase(plan.Plan, Read(Registry(Peralte, h: 6.0)), entries, null).Prepare();

            Assert.NotEqual(SelectiveSplitFitGuard.MissingCatalogText, commit.Error);
            Assert.True(commit.IsReady, commit.Error);
            Assert.Equal(7.0, commit.Changed.Variables.Single(v => v.VariableId == H).Definition.Value);
        }

        [Fact]
        public void REPARAR_LA_TOLERANCIA_ROTA_Y_CAMBIAR_X_SE_MIDE_CONTRA_A0_Y_EL_RECORDATORIO_NOMBRA_SU_HOLGURA_HORIZONTAL()
        {
            var catalog = Catalog();
            var entries = new List<ProjectVariableScanEntry> { View(Rack(SplitDesign(catalog), RackA, (ToleranceToken, Missing), (PeralteToken, X))) };
            var rows = new[] { new ProjectVariableDraftRow(X, false, "Peralte", "4") };
            var plan = Batch(Registry(Peralte), entries, new[] { RackA }, rows).Plan;

            var commit = new CommitCase(plan, Read(Registry(Peralte)), entries, catalog).Prepare();

            Assert.True(commit.IsBlocked, "Se esperaba un bloqueo y el resultado fue " + commit.Outcome);
            Assert.StartsWith("El rack «Rack " + RackA.Substring(0, 4) + "» ", commit.Error);
            Assert.Contains("el medio frente de F1 dejaría de caber", commit.Error);
            Assert.EndsWith(" Reparar el rack deja gobernar el valor congelado de su holgura horizontal.", commit.Error);
        }

        [Fact]
        public void UN_PLAN_DE_SOLO_RACK_QUE_VINCULA_LA_TOLERANCIA_A_UNA_VARIABLE_QUE_ROMPE_EL_ENCAJE_SE_BLOQUEA()
        {
            var linking = LinkingToleranceTo(-0.5);
            Assert.True(RegistryCommit.RequiresReread(linking.Plan));
            Assert.Contains(new SelectiveSplitKey(0, 0), SelectiveSplitFitGuard.NotFitting(FitOf(linking.Plan.RackMutations[0].EffectiveOutput, linking.Catalog)));

            var commit = linking.Prepare();

            Assert.True(commit.IsBlocked, "Se esperaba un bloqueo y el resultado fue " + commit.Outcome);
            Assert.StartsWith("El rack «Rack " + RackA.Substring(0, 4) + "» no admite el cambio de variables: con la holgura horizontal que le daría, ", commit.Error);
            Assert.Contains("el medio frente de F1 dejaría de caber", commit.Error);
            Assert.Null(commit.Changed);
            Assert.Equal(0, commit.RegistryWrites);
        }

        [Fact]
        public void EL_MISMO_PLAN_DE_SOLO_RACK_CON_UNA_VARIABLE_QUE_CABE_PASA()
        {
            var linking = LinkingToleranceTo(0.5);

            var commit = linking.Prepare();

            Assert.False(commit.IsBlocked, commit.Error);
            Assert.Null(commit.Changed);
        }

        [Fact]
        public void UN_CAMBIO_QUE_MUEVE_EL_PERALTE_Y_LA_TOLERANCIA_A_LA_VEZ_NOMBRA_LOS_DOS()
        {
            // X gobierna el peralte y la tolerancia. Bajarla de 4 a 3.5 libera 0.5 in en el poste intermedio, pero acorta el larguero mas
            // de lo que libera, y el F1 (0.3 in de resto) deja de caber.
            var catalog = Catalog();
            var design = SplitDesign(catalog, peralte: 4.0, rest: 0.3, tolerance: 4.0);
            var entries = new List<ProjectVariableScanEntry> { View(Rack(design, RackA, (PeralteToken, X), (ToleranceToken, X))) };
            var commit = new CommitCase(ChangeX(Registry(4.0), 3.5, entries).Plan, Read(Registry(4.0)), entries, catalog).Prepare();

            Assert.True(commit.IsBlocked, "Se esperaba un bloqueo y el resultado fue " + commit.Outcome);
            Assert.Contains("con el peralte del poste y la holgura horizontal que le daría", commit.Error);
            Assert.Contains("porque cada poste intermedio ocupa más con más peralte", commit.Error);
            Assert.Contains("porque el largo del larguero depende de la holgura horizontal", commit.Error);
            Assert.Null(commit.Changed);
            Assert.Equal(0, commit.RegistryWrites);
        }

        [Theory]
        [InlineData(false)]
        [InlineData(true)]
        public void UN_CATALOGO_NULO_O_VACIO_CON_UN_RACK_SOLO_DE_TOLERANCIA_SIN_CAMBIO_EFECTIVO_BLOQUEA_SIN_ESCRITURAS(bool empty)
        {
            // El rack lleva la entrada de la tolerancia (y la de la holgura vertical, que es la que cambia): su tolerancia efectiva no se
            // mueve, pero esta en ambito, y sin catalogo la guarda no puede medir: falla cerrada antes de medir ningun disparo.
            var catalog = Catalog();
            var design = SplitDesign(catalog);
            var tolerance = design.PalletTolerance;
            var entries = new List<ProjectVariableScanEntry> { View(Rack(design, RackA, (ToleranceToken, Y), (ClearanceToken, H))) };
            var plan = ProjectVariableMutationPreflight.ChangeDefinition(
                Registry(Peralte, y: tolerance, h: 6.0), VariableId.Parse(H), VariableDefinition.Literal(7.0), entries);
            Assert.True(plan.IsSuccess, plan.Error);
            var rack = Assert.Single(plan.Plan.RackMutations);
            Assert.True(rack.AuthoredOutput.HasBindingEntry(ProjectPropertyIds.SelectivePalletTolerance));
            Assert.Equal(tolerance, rack.EffectiveOutput.PalletTolerance);

            var commit = new CommitCase(plan.Plan, Read(Registry(Peralte, y: tolerance, h: 6.0)), entries, empty ? new RackCatalog() : null).Prepare();

            Assert.True(commit.IsBlocked, "Se esperaba un bloqueo y el resultado fue " + commit.Outcome);
            Assert.Equal(SelectiveSplitFitGuard.MissingCatalogText, commit.Error);
            Assert.Null(commit.Changed);
            Assert.Equal(0, commit.RegistryWrites);
        }

        [Fact]
        public void UN_AUTHORED_BASE_DESACTUALIZADO_ES_PLAN_DESACTUALIZADO()
        {
            var commit = StaleBase().Prepare();

            Assert.True(commit.IsBlocked, "Se esperaba un bloqueo y el resultado fue " + commit.Outcome);
            Assert.Equal(SelectiveSplitFitGuard.StalePlanText, commit.Error);
        }

        [Fact]
        public void UN_CANDIDATO_DISTINTO_DEL_EFECTIVO_DEL_PLAN_ES_PLAN_DESACTUALIZADO()
        {
            var commit = StaleEffective().Prepare();

            Assert.True(commit.IsBlocked, "Se esperaba un bloqueo y el resultado fue " + commit.Outcome);
            Assert.Equal(SelectiveSplitFitGuard.StalePlanText, commit.Error);
        }

        [Fact]
        public void LOS_RACKS_EN_AMBITO_SE_ACREDITAN_EN_ORDEN_DE_RackId_Y_EL_PRIMER_FALLO_BLOQUEA()
        {
            var commit = TwoBreakingInReverseOrder().Prepare();

            Assert.True(commit.IsBlocked, "Se esperaba un bloqueo y el resultado fue " + commit.Outcome);
            Assert.StartsWith("El rack «Rack " + RackA.Substring(0, 4) + "» ", commit.Error);
            Assert.DoesNotContain(RackB, commit.Error);
        }

        [Theory]
        [InlineData("tramos", "E")]
        [InlineData("tramos", "C")]
        [InlineData("BeamLengthOverride", "E")]
        [InlineData("BeamLengthOverride", "C")]
        [InlineData("PostPeraltes", "E")]
        [InlineData("PostPeraltes", "C")]
        public void UN_EFECTIVO_CON_LOS_MISMOS_ESCALARES_Y_OTRO_AJUSTE_ES_PLAN_DESACTUALIZADO_EN_LOS_DOS_SENTIDOS(string adjustment, string side)
        {
            var commit = SameScalarsOtherFit(adjustment, side).Prepare();

            Assert.True(commit.IsBlocked, "Se esperaba un bloqueo y el resultado fue " + commit.Outcome);
            Assert.Equal(SelectiveSplitFitGuard.StalePlanText, commit.Error);
        }

        [Fact]
        public void UN_EFECTIVO_IGUAL_AL_CANDIDATO_ESTA_LISTO()
        {
            // El mismo plan con E reconstruido aparte: igual a C en valor, no por referencia.
            var fits = ChangingXTo(3.5);
            var rack = fits.Plan.RackMutations[0];
            var copy = new SelectiveEffectiveDesignResolver().Resolve(rack.AuthoredOutput, Registry(3.5)).Design;
            var commit = (fits with { Plan = MutationPlan.Of(fits.Plan.RegistryMutation, new[] { new RackMutation(rack.RackId, rack.AuthoredOutput, copy, rack.Destinations) }, fits.Plan.PlanReadSet) }).Prepare();

            Assert.True(commit.IsReady, commit.Error);
            Assert.Equal(3.5, commit.Changed.Variables.Single(v => v.VariableId == X).Definition.Value);
        }

        [Fact]
        public void UN_LOTE_QUE_SOLO_REPARA_UN_RACK_EN_AMBITO_EXIGE_RELECTURA_Y_UN_CAMBIO_CONCURRENTE_DE_X_BLOQUEA()
        {
            var repair = RepairOnlyWithConcurrentX();

            Assert.Equal(RegistryMutationKind.None, repair.Plan.RegistryMutation.Kind);
            // I-74 Lote 03 (CD-L03-75): el lote conserva lo que acredito la reparacion, su decision y la variable que el rack sigue usando.
            Assert.Equal(ProjectPropertyIds.SelectiveVerticalClearance, Assert.Single(repair.Plan.PlanReadSet.RepairDecisionObservations).PropertyId);
            var retained = Assert.Single(repair.Plan.PlanReadSet.SymbolResultObservations);
            Assert.Equal((X, SymbolObservationPhase.After), (retained.SymbolId, retained.Phase));
            Assert.True(RegistryCommit.RequiresReread(repair.Plan));

            var commit = repair.Prepare();

            Assert.True(commit.IsBlocked, "Se esperaba un bloqueo y el resultado fue " + commit.Outcome);
            Assert.Equal(SelectiveSplitFitGuard.StalePlanText, commit.Error);
        }

        [Fact]
        public void REPARAR_Y_CAMBIAR_X_EN_EL_MISMO_LOTE_SE_MIDE_CONTRA_A0_Y_ROMPER_ES_PropagationRefusal()
        {
            var commit = RepairAndChangeX(4.0).Prepare();

            Assert.True(commit.IsBlocked, "Se esperaba un bloqueo y el resultado fue " + commit.Outcome);
            Assert.StartsWith("El rack «Rack " + RackA.Substring(0, 4) + "» ", commit.Error);
            Assert.Contains("el medio frente de F1 dejaría de caber", commit.Error);
            Assert.EndsWith(" Reparar el rack deja gobernar el valor congelado de su holgura vertical.", commit.Error);
        }

        [Fact]
        public void REPARAR_LAS_DOS_HOLGURAS_ROTAS_Y_CAMBIAR_X_NOMBRA_LAS_DOS_FUENTES_RETIRADAS()
        {
            // I-74 Lote 02 (V3 §8, P-L02-15b): el recordatorio nombra las fuentes que la reparacion retiraria, en el orden de la tabla de
            // etiquetas, y no lo que cambio (el peralte).
            var catalog = Catalog();
            var entries = new List<ProjectVariableScanEntry>
            {
                View(Rack(SplitDesign(catalog), RackA, (ClearanceToken, Missing), (ToleranceToken, Missing), (PeralteToken, X))),
            };
            var rows = new[] { new ProjectVariableDraftRow(X, false, "Peralte", "4") };
            var plan = Batch(Registry(Peralte), entries, new[] { RackA }, rows).Plan;

            var commit = new CommitCase(plan, Read(Registry(Peralte)), entries, catalog).Prepare();

            Assert.True(commit.IsBlocked, "Se esperaba un bloqueo y el resultado fue " + commit.Outcome);
            Assert.Contains("con el peralte del poste que le daría", commit.Error);
            Assert.EndsWith(" Reparar el rack deja gobernar el valor congelado de su holgura vertical y su holgura horizontal.", commit.Error);
        }

        [Fact]
        public void LA_MISMA_REPARACION_SIN_CAMBIAR_X_PASA()
        {
            var repair = RepairAndChangeX(null);
            Assert.Equal(RegistryMutationKind.None, repair.Plan.RegistryMutation.Kind);

            var commit = repair.Prepare();

            Assert.False(commit.IsBlocked, commit.Error);
            Assert.Null(commit.Changed);
        }

        [Fact]
        public void RECUPERAR_X_SIN_RETIRAR_EL_VINCULO_ESTA_LISTO_CON_FUENTE_Y_LITERAL_CONSERVADOS_Y_EL_EFECTIVO_RECUPERADO()
        {
            var recovery = RecoveringX(3.5);

            // El diagnostico de I-49 sigue ofreciendo la recuperacion: I-74 no la retira.
            Assert.True(RecoveryAssessment.Assess(BrokenX(), recovery.Racks, RackA, PeralteToken).IsCandidate);

            var rack = recovery.Plan.RackMutations.Single();
            Assert.True(rack.AuthoredOutput.TryGetBinding(ProjectPropertyIds.SelectivePostPeralte, out var source));
            Assert.Equal(VariableId.Parse(X), source);
            Assert.Equal(Peralte, rack.AuthoredOutput.PostPeralte);
            Assert.Equal(3.5, rack.EffectiveOutput.PostPeralte);

            var commit = recovery.Prepare();

            Assert.True(commit.IsReady, commit.Error);
            Assert.Equal(3.5, commit.Changed.Variables.Single(v => v.VariableId == X).Definition.Value);
        }

        [Fact]
        public void UNA_RECUPERACION_QUE_DEJA_SIN_CABER_UN_MEDIO_FRENTE_QUE_CABIA_CON_A0_ES_PropagationRefusal()
        {
            var commit = RecoveringX(4.0).Prepare();

            Assert.True(commit.IsBlocked, "Se esperaba un bloqueo y el resultado fue " + commit.Outcome);
            Assert.StartsWith("El rack «Rack " + RackA.Substring(0, 4) + "» ", commit.Error);
            Assert.Contains("el medio frente de F1 dejaría de caber", commit.Error);
            Assert.EndsWith(" Reparar el rack deja gobernar el valor congelado de su peralte.", commit.Error);
        }

        [Fact]
        public void VINCULAR_DESDE_EL_CLASICO_SOBRE_UNA_HOLGURA_ROTA_CON_EL_PERALTE_EN_AMBITO_PASA()
        {
            var catalog = Catalog();
            var entries = BrokenClearanceRack(catalog);
            var registry = Registry(Peralte, h: 6.0);
            var link = ProjectVariableMutationPreflight.Link(registry, RackA, ProjectPropertyIds.SelectiveVerticalClearance, VariableId.Parse(H), entries);
            Assert.True(link.IsSuccess, link.Error);
            Assert.Equal(RegistryMutationKind.None, link.Plan.RegistryMutation.Kind);
            Assert.True(RegistryCommit.RequiresReread(link.Plan));

            var commit = new CommitCase(link.Plan, Read(Registry(Peralte, h: 6.0)), entries, catalog).Prepare();

            Assert.False(commit.IsBlocked, commit.Error);
            Assert.Null(commit.Changed);
        }

        // ---------------------------------------------------------------- CG1-01: A0 con la holgura horizontal como disparo
        //
        // V3 §11 (fila de V5 §8 «Vincular desde el clasico sobre una entrada rota…»): para la holgura horizontal, que ahora es un Input,
        // si su efectivo nuevo difiere del literal congelado de A0 la guarda mide Broken(Fit(A0), Fit(E)); si no difiere, pasa.

        /// <summary>
        /// Un rack partido con la tolerancia rota (variable ausente) y el peralte vinculado a X, y el plan de vinculo de solo rack
        /// (RegistryMutation.None) que la vincula a Y = su literal congelado + <paramref name="delta"/>.
        /// </summary>
        private static CommitCase LinkingBrokenToleranceTo(double delta)
        {
            var catalog = Catalog();
            var design = SplitDesign(catalog);
            var tolerance = design.PalletTolerance;
            var entries = new List<ProjectVariableScanEntry> { View(Rack(design, RackA, (ToleranceToken, Missing), (PeralteToken, X))) };
            var link = ProjectVariableMutationPreflight.Link(
                Registry(Peralte, y: tolerance + delta), RackA, ProjectPropertyIds.SelectivePalletTolerance, VariableId.Parse(Y), entries);
            Assert.True(link.IsSuccess, link.Error);
            Assert.Equal(RegistryMutationKind.None, link.Plan.RegistryMutation.Kind);
            return new CommitCase(link.Plan, Read(Registry(Peralte, y: tolerance + delta)), entries, catalog);
        }

        [Fact]
        public void VINCULAR_LA_TOLERANCIA_ROTA_A_UNA_VARIABLE_DISTINTA_DE_SU_LITERAL_CONGELADO_SE_MIDE_CONTRA_A0_Y_SE_BLOQUEA()
        {
            var linking = LinkingBrokenToleranceTo(-0.5);
            Assert.True(RegistryCommit.RequiresReread(linking.Plan));
            // A0 lleva el literal congelado de la tolerancia y en el F1 cabia; con Y, el efectivo E deja de caber. El peralte no cambia.
            Assert.Empty(SelectiveSplitFitGuard.NotFitting(FitOf(linking.Racks[0].Authored.ToDomain(), linking.Catalog)));
            Assert.Contains(new SelectiveSplitKey(0, 0), SelectiveSplitFitGuard.NotFitting(FitOf(linking.Plan.RackMutations[0].EffectiveOutput, linking.Catalog)));
            var before = Snapshot(linking);

            var commit = linking.Prepare();

            Assert.True(commit.IsBlocked, "Se esperaba un bloqueo y el resultado fue " + commit.Outcome);
            Assert.Contains("con la holgura horizontal que le daría", commit.Error);
            Assert.Contains("el medio frente de F1 dejaría de caber", commit.Error);
            Assert.EndsWith(" Reparar el rack deja gobernar el valor congelado de su holgura horizontal.", commit.Error);
            Assert.Null(commit.Changed);
            Assert.Equal(0, commit.RegistryWrites);
            Assert.Equal(before, Snapshot(linking));
        }

        [Fact]
        public void EL_MISMO_VINCULO_CON_UNA_VARIABLE_IGUAL_AL_LITERAL_CONGELADO_PASA()
        {
            var linking = LinkingBrokenToleranceTo(0.0);
            Assert.True(RegistryCommit.RequiresReread(linking.Plan));

            var commit = linking.Prepare();

            Assert.False(commit.IsBlocked, commit.Error);
            Assert.Null(commit.Changed);
            Assert.Equal(0, commit.RegistryWrites);
        }

        [Fact]
        public void UN_RACK_EN_AMBITO_BLOQUEADO_POR_UN_FATAL_BLOQUEA_EL_COMMIT()
        {
            var commit = FatalRack().Prepare();

            Assert.True(commit.IsBlocked, "Se esperaba un bloqueo y el resultado fue " + commit.Outcome);
            Assert.StartsWith("El rack «Rack " + RackA.Substring(0, 4) + "» ", commit.Error);
            Assert.Contains("reparación", commit.Error);
        }

        [Theory]
        [InlineData(false)]
        [InlineData(true)]
        public void UN_CATALOGO_NULO_O_VACIO_CON_RACKS_EN_AMBITO_BLOQUEA(bool empty)
        {
            var commit = (ChangingXTo(3.5) with { Catalog = empty ? new RackCatalog() : null }).Prepare();

            Assert.True(commit.IsBlocked, "Se esperaba un bloqueo y el resultado fue " + commit.Outcome);
            Assert.Equal(SelectiveSplitFitGuard.MissingCatalogText, commit.Error);
        }

        [Theory]
        [InlineData("a")]
        [InlineData("d")]
        [InlineData("e")]
        [InlineData("f")]
        [InlineData("g")]
        [InlineData("h")]
        [InlineData("i")]
        [InlineData("i2")]
        [InlineData("fatal")]
        [InlineData("catalogo")]
        public void TODO_BLOQUEO_DE_LA_ACREDITACION_DEJA_CERO_ESCRITURAS_Y_EL_RELEIDO_Y_EL_PLAN_INTACTOS(string block)
        {
            var blocked = block switch
            {
                "a" => Breaking(),
                "d" => StaleBase(),
                "e" => StaleEffective(),
                "f" => TwoBreakingInReverseOrder(),
                "g" => SameScalarsOtherFit("tramos", "E"),
                "h" => RepairOnlyWithConcurrentX(),
                "i" => RepairAndChangeX(4.0),
                "i2" => RecoveringX(4.0),
                "fatal" => FatalRack(),
                _ => ChangingXTo(3.5) with { Catalog = null },
            };
            var before = Snapshot(blocked);

            var commit = blocked.Prepare();

            Assert.True(commit.IsBlocked, "Se esperaba un bloqueo y el resultado fue " + commit.Outcome);
            Assert.Null(commit.Changed);
            Assert.Equal(0, commit.RegistryWrites);
            Assert.Equal(before, Snapshot(blocked));
        }

        // ================================================================ I-74 Lote 03 (P-L03-17): a mano y por variable, lo mismo

        /// <summary>
        /// Los valores de cada medida de seguridad que el borrador admite escritos a mano son los que el commit deja escribir por variable.
        /// Una variable siempre es mayor que cero: el rack lee «=X-100» para llegar también a los que no lo son.
        /// </summary>
        [Theory]
        [InlineData("selective.safety.topeSaque")]
        [InlineData("selective.safety.desviadorLongitud")]
        [InlineData("selective.safety.desviadorPrimerNivel")]
        public void LO_QUE_SE_ADMITE_A_MANO_ES_LO_QUE_SE_ADMITE_POR_VARIABLE(string token)
        {
            var caso = LinkedPropertyContractCases.Of(token);
            var (admitidos, rechazados) = caso.Domain == LinkedPropertyDomain.EvenIntegerAbove8
                ? (new[] { 10.0, 18.0, 18.0000005, 24.0 }, new[] { -1.0, 0.0, 8.0, 9.0, 10.5, 11.0 })
                : (new[] { 0.5, 3.14159, 10.5 }, new[] { -1.0, 0.0 });

            bool AMano(double value)
            {
                var draft = new SelectiveDraftEditor(caso.Context);
                var states = new Dictionary<PropertyId, LinkedPropertyEditState> { [caso.Property] = LinkedPropertyEditState.Literal(caso.Valid) };
                Assert.True(draft.LoadFrom(caso.Design(caso.Valid), states, "Rack"), draft.LastError);
                return draft.AdmitLinked(caso.Property, LinkedPropertyEditState.Literal(value), value) == null;
            }

            bool PorVariable(double value)
            {
                var source = BoundExpression.Binary(BoundBinaryOperator.Subtract,
                    BoundExpression.Reference(SymbolId.ProjectVariable(X)), BoundExpression.Number(100.0));
                var entries = new List<ProjectVariableScanEntry> { View(caso.Linked(SelectivePropertyValueDocument.FromExpression(source))) };
                var registry = Registry(100.0 + caso.Valid);
                var plan = ProjectVariableMutationPreflight.ChangeDefinition(registry, VariableId.Parse(X), VariableDefinition.Literal(100.0 + value), entries, caso.Context);
                return plan.IsSuccess && new CommitCase(plan.Plan, Read(registry), entries, LinkedPropertyContractCases.Catalog).Prepare().IsReady;
            }

            var valores = admitidos.Concat(rechazados).ToArray();
            Assert.Equal(admitidos, valores.Where(AMano));
            Assert.Equal(admitidos, valores.Where(PorVariable));
        }

        /// <summary>La raiz del repo desde el directorio de ejecucion de la suite.</summary>
        private static string SourcePath(string relative)
        {
            var directory = new DirectoryInfo(Directory.GetCurrentDirectory());

            while (directory != null && !Directory.Exists(Path.Combine(directory.FullName, "src")))
            {
                directory = directory.Parent;
            }

            Assert.NotNull(directory);
            var path = Path.Combine(directory.FullName, relative.Replace('/', Path.DirectorySeparatorChar));
            Assert.True(File.Exists(path), "No se encontro la fuente: " + path);
            return path;
        }
    }

    /// <summary>
    /// I-74 (P-23). Lo que comparten las pruebas de la guarda del commit: un rack Selectivo del catalogo real cuyo F1 esta partido en dos
    /// tramos con un resto conocido para el que se calcula, vinculado a variables de proyecto, y el caso de commit que lo junta todo.
    /// Solo construye: ninguna regla de la guarda vive aqui.
    /// </summary>
    internal static class PostPeralteCommitFixture
    {
        internal const string RackA = G9ContractTestSupport.RackA;
        internal const string RackB = G9ContractTestSupport.RackB;

        /// <summary>La variable del peralte.</summary>
        internal const string X = G8ContractTestSupport.IdA;

        /// <summary>La variable de la holgura de tarima.</summary>
        internal const string Y = G8ContractTestSupport.IdB;

        /// <summary>Una variable sana para la holgura vertical.</summary>
        internal const string H = G8ContractTestSupport.IdC;

        /// <summary>Una variable que el registro no tiene.</summary>
        internal const string Missing = G9ContractTestSupport.MissingId;

        internal const string PeralteToken = ProjectPropertyIds.SelectivePostPeralteToken;
        internal const string ToleranceToken = ProjectPropertyIds.SelectivePalletToleranceToken;
        internal const string ClearanceToken = ProjectPropertyIds.SelectiveVerticalClearanceToken;

        /// <summary>El peralte con que se parte el F1 (y el valor de X al planear).</summary>
        internal const double Peralte = 3.0;

        /// <summary>Lo que le queda al tramo que se calcula con <see cref="Peralte"/>: con 3.5 quedan 0.1 (cabe), con 4 no cabe.</summary>
        internal const double Rest = 0.6;

        /// <summary>Un caso de commit: el plan, el registro y los racks releidos, y el catalogo de producto del ejecutor.</summary>
        internal sealed record CommitCase(
            MutationPlan Plan, ProjectVariablesReadResult LastRead, IReadOnlyList<ProjectVariableScanEntry> Racks, RackCatalog Catalog)
        {
            internal RegistryCommitPreparation Prepare() => RegistryCommit.Prepare(Plan, LastRead, Racks, Catalog);
        }

        internal static RackCatalog Catalog() => JsonRackCatalogProvider.FromBaseDirectory().Load();

        /// <summary>
        /// Un rack nuevo del catalogo real con su F1 partido en dos tramos cargados, de modo que con <paramref name="peralte"/> al tramo que
        /// se calcula le quedan <paramref name="rest"/> in. <paramref name="tolerance"/> y <paramref name="clearance"/>, si se dan, se fijan
        /// antes de medir.
        /// </summary>
        internal static SelectivePalletDesign SplitDesign(RackCatalog catalog, double peralte = Peralte, double rest = Rest,
            double? tolerance = null, double? clearance = null)
        {
            var draft = SelectiveDraftEditor.CreateNew(catalog);
            if (draft.Design == null) Assert.True(draft.Recompose(), draft.LastError);
            var design = draft.Design;
            design.PostPeralte = peralte;
            if (tolerance.HasValue) design.PalletTolerance = tolerance.Value;
            if (clearance.HasValue) design.VerticalClearance = clearance.Value;

            var system = new SelectiveGeometryResolver().Resolve(design, catalog);
            var probe = SelectiveSegmentFit.Of(system, catalog, new[] { 0 }, 0, new[] { 10.0 }, 2);
            design.Bays[0].Segments.Clear();
            design.Bays[0].Segments.Add(new SelectiveSegment { Length = probe.Width - probe.PostOverhead - rest, Loaded = true });
            design.Bays[0].Segments.Add(new SelectiveSegment { Loaded = true });

            var fit = FitOf(design, catalog).Entries.Single();
            Assert.Equal(new SelectiveSplitKey(0, 0), fit.Key);
            Assert.Equal(rest, fit.Result.Remainder, 6);
            return design;
        }

        /// <summary>El authored del rack <paramref name="rackId"/> con cada propiedad de <paramref name="links"/> vinculada a su variable.</summary>
        internal static SelectivePalletDesignDocument Rack(SelectivePalletDesign design, string rackId,
            params (string Token, string VariableId)[] links)
        {
            var document = SelectivePalletDesignDocument.From(design, rackId, "Rack " + rackId.Substring(0, 4));
            if (links.Length > 0)
            {
                document.PropertyValues = new Dictionary<string, SelectivePropertyValueDocument>();
                foreach (var link in links)
                {
                    document.PropertyValues[link.Token] = SelectivePropertyValueDocument.ToProjectVariable(link.VariableId);
                }

                document.SchemaVersion = SelectivePalletDesignDocument.PromotedSchemaVersion;
            }

            return document;
        }

        internal static ProjectVariableScanEntry View(SelectivePalletDesignDocument document)
            => ProjectVariableScanEntry.Selective("D-" + document.Id.Substring(0, 4), document.Id, document);

        /// <summary>X = <paramref name="x"/>, y, si se dan, Y (holgura de tarima) y H (holgura vertical).</summary>
        internal static ProjectVariablesDocument Registry(double x, double? y = null, double? h = null)
        {
            var variables = new List<string> { G9ContractTestSupport.Literal(X, "Peralte", x) };
            if (y.HasValue) variables.Add(G9ContractTestSupport.Literal(Y, "Holgura de tarima", y.Value));
            if (h.HasValue) variables.Add(G9ContractTestSupport.Literal(H, "Holgura vertical", h.Value));
            return G9ContractTestSupport.Registry(variables.ToArray());
        }

        /// <summary>X es una formula que refiere una variable ausente: no tiene valor, y corregirla la recupera (ADR-0043 D18).</summary>
        internal static ProjectVariablesDocument BrokenX()
            => G9ContractTestSupport.Registry(G9ContractTestSupport.Expression(X, "Peralte", G8ContractTestSupport.Reference(Missing)));

        internal static ProjectVariablesReadResult Read(ProjectVariablesDocument document) => ProjectVariablesReadResult.Readable(document);

        internal static SelectiveSplitFitMap FitOf(SelectivePalletDesign design, RackCatalog catalog)
            => SelectiveSplitFitGuard.Fit(new SelectiveGeometryResolver().Resolve(design, catalog), catalog);

        /// <summary>Todo lo que un commit lee del caso, serializado: el registro releido, los racks releidos y el plan entero.</summary>
        internal static string Snapshot(CommitCase commit)
        {
            var text = new StringBuilder();
            text.Append(commit.LastRead?.Document == null ? "-" : ProjectVariableCloning.Canonical(commit.LastRead.Document));
            foreach (var entry in commit.Racks ?? Array.Empty<ProjectVariableScanEntry>())
            {
                text.Append("|R ").Append(entry?.DefinitionId).Append(' ').Append(Json(entry?.Authored));
            }

            var mutation = commit.Plan.RegistryMutation;
            text.Append("|M ").Append(mutation.Kind).Append(' ').Append(mutation.VariableId).Append(' ')
                .Append(mutation.Replacement == null ? "-" : ProjectVariableCloning.Canonical(mutation.Replacement)).Append(' ')
                .Append(mutation.ExpectedBase == null ? "-" : ProjectVariableCloning.Canonical(mutation.ExpectedBase));
            foreach (var rack in commit.Plan.RackMutations)
            {
                text.Append("|P ").Append(rack.RackId).Append(' ').Append(Json(rack.AuthoredOutput)).Append(' ').Append(Json(rack.EffectiveOutput));
                foreach (var destination in rack.Destinations ?? Array.Empty<ProjectVariableScanEntry>())
                {
                    text.Append("|D ").Append(destination?.DefinitionId).Append(' ').Append(Json(destination?.Authored));
                }
            }

            return text.ToString();
        }

        private static string Json(object value) => value == null ? "-" : System.Text.Json.JsonSerializer.Serialize(value, value.GetType());
    }
}
