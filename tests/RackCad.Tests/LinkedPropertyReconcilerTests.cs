using System.Collections.Generic;
using RackCad.Application.Expressions;
using RackCad.Application.Persistence;
using RackCad.Application.ProjectVariables;
using RackCad.Application.Systems.Selective;
using RackCad.Domain.RackFrames;
using RackCad.Domain.Systems.Selective;
using Xunit;

namespace RackCad.Tests
{
    /// <summary>
    /// I-48 gate G4C — el RECONCILER: estado final declarado -> authored + effective.
    ///
    /// <para>
    /// El editor no entrega una secuencia. Una sesion donde el usuario vincula, desvincula y vuelve a vincular
    /// persistiria tres documentos intermedios, y el segundo congela un literal que nadie pidio. Lo que el
    /// usuario expreso es DONDE TERMINO, asi que es lo que viaja.
    /// </para>
    /// <para>
    /// Los oraculos se declaran de forma INDEPENDIENTE del editor: se afirma sobre
    /// <c>authored.PropertyValues</c>, sobre <c>authored.VerticalClearance</c> y sobre
    /// <c>effective.VerticalClearance</c> con numeros escritos a mano, no comparando el resultado con el estado
    /// que lo produjo. Comparar el reconciler con el editor probaria que coinciden, no que aciertan.
    /// </para>
    /// </summary>
    public class LinkedPropertyReconcilerTests
    {
        private const string RackId = "3f2b1c9e-6d4a-4f38-9b71-0c2a5e8d1f44";
        private const string IdX = "11111111-1111-1111-1111-111111111111";
        private const string IdY = "22222222-2222-2222-2222-222222222222";
        private const string Token = ProjectPropertyIds.SelectiveVerticalClearanceToken;

        private static VariableId Id(string guid) => VariableId.Parse(guid);

        private static PropertyId Clearance => ProjectPropertyIds.SelectiveVerticalClearance;

        private static SelectivePalletDesign Diseno(double clearance)
        {
            var design = new SelectivePalletDesign { VerticalClearance = clearance, PalletDepth = 48.0 };
            var bay = new SelectiveBayDesign();
            bay.Levels.Add(new SelectiveCell
            {
                Pallet = new Tarima { Frente = 48, Alto = 50 },
                PalletCount = 1,
                BeamId = "BEAM_A",
                BeamPeralte = 4.5,
            });
            design.Bays.Add(bay);
            return design;
        }

        /// <summary>El authored inicial: literal <paramref name="literal"/>, vinculado a <paramref name="boundTo"/> si se da.</summary>
        private static SelectivePalletDesignDocument Authored(double literal, string boundTo = null)
        {
            var doc = SelectivePalletDesignDocument.From(Diseno(literal), RackId, "Rack A");

            if (boundTo != null)
            {
                doc.PropertyValues = new Dictionary<string, SelectivePropertyValueDocument>
                {
                    [Token] = SelectivePropertyValueDocument.ToProjectVariable(boundTo),
                };
                doc.SchemaVersion = SelectivePalletDesignDocument.PromotedSchemaVersion;
            }

            return doc;
        }

        private static ProjectVariablesReadResult Registro()
        {
            var document = ProjectVariablesDocument.CreateNew();
            document.Variables = new List<ProjectVariableDocument>
            {
                Entry(IdX, "Holgura General", 10.0),
                Entry(IdY, "Holgura Estrecha", 12.0),
            };
            return ProjectVariablesReadResult.Readable(document);
        }

        private static ProjectVariableDocument Entry(string guid, string name, double value)
            => new ProjectVariableDocument
            {
                VariableId = guid,
                Name = name,
                Type = VariableType.Length.ToString(),
                Definition = new ProjectVariableDefinitionDocument { Kind = "literal", Value = value },
            };

        private static Dictionary<PropertyId, LinkedPropertyEditState> Final(LinkedPropertyEditState state)
            => new Dictionary<PropertyId, LinkedPropertyEditState> { [Clearance] = state };

        private static LinkedPropertyReconciliation Reconcile(
            SelectivePalletDesignDocument authored,
            double editedClearance,
            LinkedPropertyEditState finalState,
            ProjectVariablesReadResult read = null)
            => LinkedPropertyReconciler.Reconcile(
                authored, Diseno(editedClearance), Final(finalState), read ?? Registro());

        // ================================================================ 17: Literal -> Literal

        [Fact]
        public void CASO_17_LITERAL_A_LITERAL_DEJA_EL_NUMERO_NUEVO_Y_NINGUN_VINCULO()
        {
            var result = Reconcile(Authored(4.0), editedClearance: 9.0, LinkedPropertyEditState.Literal(9.0));

            Assert.True(result.IsSuccess);
            Assert.Equal(9.0, result.Authored.VerticalClearance);
            Assert.False(result.Authored.TryGetBinding(Clearance, out _));
            Assert.Equal(9.0, result.Effective.VerticalClearance);
        }

        // ================================================================ 18: Literal -> Reference

        [Fact]
        public void CASO_18_LITERAL_A_REFERENCIA_CONGELA_EL_LITERAL_COMPROMETIDO_Y_APLICA_EL_VALOR_DE_LA_VARIABLE()
        {
            // El estado final declara: gobierna X, y detras queda congelado el 4.
            var result = Reconcile(
                Authored(4.0), editedClearance: 4.0, LinkedPropertyEditState.Reference(4.0, Id(IdX)));

            Assert.True(result.IsSuccess);

            // authored: el literal congelado es 4, y el vinculo apunta a X.
            Assert.Equal(4.0, result.Authored.VerticalClearance);
            Assert.True(result.Authored.TryGetBinding(Clearance, out var bound));
            Assert.Equal(Id(IdX), bound);

            // effective: manda la variable, que vale 10.
            Assert.Equal(10.0, result.Effective.VerticalClearance);
        }

        [Fact]
        public void CASO_18_BIS_SI_EL_LITERAL_COMPROMETIDO_ERA_OTRO_SE_CONGELA_ESE_Y_NO_EL_INICIAL()
        {
            // 20.13 caso 2 visto desde el reconciler: el authored empezo en 4, el usuario comprometio 7 y
            // despues vinculo. Lo que se congela es 7.
            var result = Reconcile(
                Authored(4.0), editedClearance: 7.0, LinkedPropertyEditState.Reference(7.0, Id(IdX)));

            Assert.True(result.IsSuccess);
            Assert.Equal(7.0, result.Authored.VerticalClearance);
            Assert.Equal(10.0, result.Effective.VerticalClearance);
        }

        // ================================================================ 19: Reference -> Reference distinta

        [Fact]
        public void CASO_19_DE_UNA_REFERENCIA_A_OTRA_CONSERVA_EL_CONGELADO_Y_CAMBIA_EL_VINCULO()
        {
            var result = Reconcile(
                Authored(4.0, IdX), editedClearance: 10.0, LinkedPropertyEditState.Reference(4.0, Id(IdY)));

            Assert.True(result.IsSuccess);

            // El congelado sigue siendo 4, aunque el control mostrase 10 (el efectivo de X).
            Assert.Equal(4.0, result.Authored.VerticalClearance);
            Assert.True(result.Authored.TryGetBinding(Clearance, out var bound));
            Assert.Equal(Id(IdY), bound);

            // Y ahora gobierna Y, que vale 12.
            Assert.Equal(12.0, result.Effective.VerticalClearance);
        }

        // ================================================================ 20: Reference -> la MISMA

        [Fact]
        public void CASO_20_DE_UNA_REFERENCIA_A_LA_MISMA_ES_IDEMPOTENTE()
        {
            var inicial = Authored(4.0, IdX);

            var result = Reconcile(
                inicial, editedClearance: 10.0, LinkedPropertyEditState.Reference(4.0, Id(IdX)));

            Assert.True(result.IsSuccess);
            Assert.Equal(4.0, result.Authored.VerticalClearance);
            Assert.True(result.Authored.TryGetBinding(Clearance, out var bound));
            Assert.Equal(Id(IdX), bound);
            Assert.Equal(10.0, result.Effective.VerticalClearance);

            // Y el documento de entrada no se mutó: reconciliar es puro.
            Assert.Equal(4.0, inicial.VerticalClearance);
        }

        // ================================================================ 21: Reference -> Literal

        [Fact]
        public void CASO_21_DE_REFERENCIA_A_LITERAL_QUITA_EL_VINCULO_Y_EL_NUMERO_GOBIERNA()
        {
            var result = Reconcile(
                Authored(4.0, IdX), editedClearance: 7.0, LinkedPropertyEditState.Literal(7.0));

            Assert.True(result.IsSuccess);
            Assert.Equal(7.0, result.Authored.VerticalClearance);
            Assert.False(result.Authored.TryGetBinding(Clearance, out _));
            Assert.Equal(7.0, result.Effective.VerticalClearance);
        }

        // ================================================================ 22: fail-closed

        [Fact]
        public void CASO_22_UNA_PROPIEDAD_AJENA_IRRESOLUBLE_DEJA_CERO_RESULTADO()
        {
            // Otra propiedad del rack lleva un token que esta version no conoce. El rack no puede producir un
            // efectivo COMPLETO, asi que no se devuelve nada: ni authored a medias, ni fallback al literal.
            var authored = Authored(4.0);
            authored.PropertyValues = new Dictionary<string, SelectivePropertyValueDocument>
            {
                ["selective.noExiste"] = SelectivePropertyValueDocument.ToProjectVariable(IdX),
            };
            authored.SchemaVersion = SelectivePalletDesignDocument.PromotedSchemaVersion;

            var result = Reconcile(authored, editedClearance: 9.0, LinkedPropertyEditState.Literal(9.0));

            Assert.False(result.IsSuccess);
            Assert.Null(result.Authored);
            Assert.Null(result.Effective);
            Assert.Equal(LinkedPropertyReconcileOutcome.NotResolvable, result.Outcome);
        }

        [Fact]
        public void UN_REGISTRO_ILEGIBLE_DEJA_CERO_RESULTADO()
        {
            var result = Reconcile(
                Authored(4.0),
                editedClearance: 9.0,
                LinkedPropertyEditState.Literal(9.0),
                ProjectVariablesReadResult.Unreadable("registro corrupto"));

            Assert.False(result.IsSuccess);
            Assert.Null(result.Authored);
            Assert.Equal(LinkedPropertyReconcileOutcome.RegistryNotUsable, result.Outcome);
        }

        [Fact]
        public void UN_REGISTRO_CON_VariableId_DUPLICADO_DEJA_CERO_RESULTADO()
        {
            var document = ProjectVariablesDocument.CreateNew();
            document.Variables = new List<ProjectVariableDocument>
            {
                Entry(IdX, "Primera", 10.0),
                Entry(IdX, "Segunda", 20.0),
            };

            var result = Reconcile(
                Authored(4.0),
                editedClearance: 4.0,
                LinkedPropertyEditState.Reference(4.0, Id(IdX)),
                ProjectVariablesReadResult.Readable(document));

            Assert.False(result.IsSuccess);
            Assert.Equal(LinkedPropertyReconcileOutcome.RegistryNotUsable, result.Outcome);
        }

        [Fact]
        public void VINCULAR_A_UNA_VARIABLE_INEXISTENTE_DEJA_CERO_RESULTADO_Y_NO_CREA_UN_VINCULO_ROTO()
        {
            var ausente = "99999999-8888-7777-6666-555555555555";

            var result = Reconcile(
                Authored(4.0), editedClearance: 4.0, LinkedPropertyEditState.Reference(4.0, Id(ausente)));

            Assert.False(result.IsSuccess);
            Assert.Null(result.Authored);
        }

        [Fact]
        public void UNA_PROPIEDAD_DESCONOCIDA_EN_EL_ESTADO_FINAL_SE_RECHAZA()
        {
            var final = new Dictionary<PropertyId, LinkedPropertyEditState>
            {
                [PropertyId.Parse("selective.noExiste")] = LinkedPropertyEditState.Literal(9.0),
            };

            var result = LinkedPropertyReconciler.Reconcile(
                Authored(4.0), Diseno(9.0), final, Registro());

            Assert.False(result.IsSuccess);
            Assert.Equal(LinkedPropertyReconcileOutcome.InvalidFinalState, result.Outcome);
        }

        // ================================================================ la autoridad del campo vinculado

        [Fact]
        public void EL_DISENO_EDITADO_NO_PUEDE_PISAR_EL_LITERAL_CONGELADO_DE_UNA_PROPIEDAD_VINCULADA()
        {
            // Este es el riesgo de BuildDesign: el control muestra el EFECTIVO (10), asi que el diseno que la
            // ventana construye trae 10 en ese campo. Si ese 10 llegara al documento, guardar un rack vinculado
            // y no tocado reescribiria su literal congelado con el valor de la variable -y el dia que se
            // desvincule gobernaria 10 en lugar del 4 que el usuario congelo.
            var result = Reconcile(
                Authored(4.0, IdX), editedClearance: 10.0, LinkedPropertyEditState.Reference(4.0, Id(IdX)));

            Assert.True(result.IsSuccess);
            Assert.Equal(4.0, result.Authored.VerticalClearance);
        }

        [Fact]
        public void EL_ESTADO_FINAL_Y_NO_EL_CARRIER_DECIDE_EL_LITERAL_CONGELADO()
        {
            // DISCRIMINADOR. El carrier heredado (WithDesign) ya conserva el literal congelado de la holgura
            // cuando hay vinculo, asi que casi cualquier escenario pasaria por dos razones distintas y no se
            // sabria cual. Este no: el usuario estaba vinculado a X con 4 congelado, comprometio 7 con Enter y
            // volvio a seleccionar X, asi que el estado final es Reference(7, X).
            //
            // Si el authored lo decidiera el carrier, quedaria 4. Solo queda 7 si la autoridad de ESA propiedad
            // es el estado final declarado.
            var result = Reconcile(
                Authored(4.0, IdX), editedClearance: 10.0, LinkedPropertyEditState.Reference(7.0, Id(IdX)));

            Assert.True(result.IsSuccess);
            Assert.Equal(7.0, result.Authored.VerticalClearance);
            Assert.True(result.Authored.TryGetBinding(Clearance, out var bound));
            Assert.Equal(Id(IdX), bound);

            // Y el efectivo lo sigue dando la variable, no el congelado.
            Assert.Equal(10.0, result.Effective.VerticalClearance);
        }

        [Fact]
        public void EL_DISENO_EDITADO_SI_GOBIERNA_LAS_PROPIEDADES_NO_VINCULABLES()
        {
            // La autoridad del estado final es SOLO para su propiedad. El resto del diseno sigue siendo del
            // editor normal.
            var editado = Diseno(9.0);
            editado.PalletTolerance = 5.5;
            editado.PostPeralte = 3.25;

            var result = LinkedPropertyReconciler.Reconcile(
                Authored(4.0), editado, Final(LinkedPropertyEditState.Literal(9.0)), Registro());

            Assert.True(result.IsSuccess);
            Assert.Equal(5.5, result.Authored.PalletTolerance);
            Assert.Equal(3.25, result.Authored.PostPeralte);
            Assert.Equal(5.5, result.Effective.PalletTolerance);
        }

        [Fact]
        public void RECONCILIAR_CONSERVA_EL_SCHEMA_PROMOVIDO_Y_LA_IDENTIDAD()
        {
            var inicial = Authored(4.0, IdX);

            var result = Reconcile(inicial, 10.0, LinkedPropertyEditState.Reference(4.0, Id(IdY)));

            Assert.True(result.IsSuccess);
            Assert.Equal(SelectivePalletDesignDocument.PromotedSchemaVersion, result.Authored.SchemaVersion);
            Assert.Equal(RackId, result.Authored.Id);
        }

        [Fact]
        public void UNA_FILA_DE_RACK_NO_PUEDE_QUEDAR_AUSENTE()
        {
            // «Ausente» es de un elemento que se quitó (I-74 Lote 03 G3): una medida del rack siempre está.
            var authored = Authored(4.0, boundTo: IdX);

            var result = Reconcile(authored, editedClearance: 10.0, LinkedPropertyEditState.Absent);

            Assert.Equal(LinkedPropertyReconcileOutcome.InvalidFinalState, result.Outcome);
            Assert.Null(result.Authored);
            Assert.Equal((4.0, IdX), (authored.VerticalClearance, authored.PropertyValues[Token].VariableId));
        }

        [Fact]
        public void SIN_ESTADOS_FINALES_RECONCILIAR_ES_EL_CAMINO_NORMAL_DEL_EDITOR()
        {
            // Un rack sin ninguna propiedad vinculable editada: el reconciler no puede ser un camino aparte que
            // haya que recordar activar.
            var result = LinkedPropertyReconciler.Reconcile(
                Authored(4.0),
                Diseno(9.0),
                new Dictionary<PropertyId, LinkedPropertyEditState>(),
                Registro());

            Assert.True(result.IsSuccess);
            Assert.Equal(9.0, result.Authored.VerticalClearance);
            Assert.Equal(9.0, result.Effective.VerticalClearance);
        }

        // ================================================================ I-74: el peralte general del poste (P-03/04/05, P-24, P-28)

        // La variable que gobierna el peralte en estas pruebas, y la segunda de un ciclo.
        private const string IdP = "33333333-3333-3333-3333-333333333333";
        private const string IdQ = "44444444-4444-4444-4444-444444444444";
        private const string PeralteToken = ProjectPropertyIds.SelectivePostPeralteToken;

        private static PropertyId Peralte => ProjectPropertyIds.SelectivePostPeralte;

        private static SelectivePalletDesign DisenoPeralte(double peralte, FrameConstruction construction = FrameConstruction.Formed)
        {
            var design = Diseno(4.0);
            design.PostPeralte = peralte;
            design.HeaderConstruction = construction;
            return design;
        }

        /// <summary>El authored del peralte: literal <paramref name="literal"/>, con la entrada <paramref name="entry"/> si se da.</summary>
        private static SelectivePalletDesignDocument AuthoredPeralte(
            double literal,
            SelectivePropertyValueDocument entry = null,
            FrameConstruction construction = FrameConstruction.Formed)
        {
            var doc = SelectivePalletDesignDocument.From(DisenoPeralte(literal, construction), RackId, "Rack A");

            if (entry != null)
            {
                doc.PropertyValues = new Dictionary<string, SelectivePropertyValueDocument> { [PeralteToken] = entry };
                doc.SchemaVersion = SelectiveDesignSchema.ResolveWriteVersion(doc.SchemaVersion, true, doc.CarriesStructuralCabeceras());
            }

            return doc;
        }

        private static ProjectVariablesReadResult RegistroPeralte(double peralte)
        {
            var document = ProjectVariablesDocument.CreateNew();
            document.Variables = new List<ProjectVariableDocument>
            {
                Entry(IdX, "Holgura General", 10.0),
                Entry(IdP, "Peralte General", peralte),
            };
            return ProjectVariablesReadResult.Readable(document);
        }

        private static Dictionary<PropertyId, LinkedPropertyEditState> FinalPeralte(LinkedPropertyEditState state)
            => new Dictionary<PropertyId, LinkedPropertyEditState> { [Peralte] = state };

        [Fact]
        public void EL_PERALTE_DE_LITERAL_A_REFERENCIA_CONGELA_SU_LITERAL_Y_APLICA_EL_VALOR_DE_LA_VARIABLE()
        {
            // P-03. El peralte era el literal 3 del rack; el estado final dice: gobierna P, y detras queda congelado el 3.
            var result = LinkedPropertyReconciler.Reconcile(
                AuthoredPeralte(3.0), DisenoPeralte(3.0), FinalPeralte(LinkedPropertyEditState.Reference(3.0, Id(IdP))), RegistroPeralte(3.5));

            Assert.True(result.IsSuccess, result.Error);
            Assert.Equal(3.0, result.Authored.PostPeralte);
            Assert.True(result.Authored.TryGetBinding(Peralte, out var bound));
            Assert.Equal(Id(IdP), bound);
            Assert.Equal(3.5, result.Effective.PostPeralte);
            Assert.Equal(SelectivePalletDesignDocument.PromotedSchemaVersion, result.Authored.SchemaVersion);
        }

        [Fact]
        public void EL_PERALTE_POR_FORMULA_GUARDA_LA_EXPRESION_Y_APLICA_SU_VALOR()
        {
            // P-04. «=P + 0.5» con P = 3.5: se persiste el arbol, el literal congelado es el 3 y el efectivo es 4.
            var expression = BoundExpression.Binary(
                BoundBinaryOperator.Add,
                BoundExpression.Reference(SymbolId.ProjectVariable(IdP)),
                BoundExpression.Number(0.5));

            var result = LinkedPropertyReconciler.Reconcile(
                AuthoredPeralte(3.0), DisenoPeralte(3.0), FinalPeralte(LinkedPropertyEditState.Expression(3.0, expression)), RegistroPeralte(3.5));

            Assert.True(result.IsSuccess, result.Error);
            var entry = result.Authored.PropertyValues[PeralteToken];
            Assert.Equal(SelectivePropertyValueDocument.ExpressionKind, entry.Kind);
            Assert.Equal(expression, entry.Expression);
            Assert.Equal(3.0, result.Authored.PostPeralte);
            Assert.Equal(4.0, result.Effective.PostPeralte);
        }

        [Fact]
        public void DE_REFERENCIA_A_LITERAL_CON_EL_EFECTIVO_COMPLETO_QUITA_EL_VINCULO_Y_DEJA_EL_PERALTE_EXACTO()
        {
            // P-05. Desvincular materializa el efectivo COMPLETO (3.14159), no el congelado (3) ni el de la casilla (3.142).
            var result = LinkedPropertyReconciler.Reconcile(
                AuthoredPeralte(3.0, SelectivePropertyValueDocument.ToProjectVariable(IdP)),
                DisenoPeralte(3.14159),
                FinalPeralte(LinkedPropertyEditState.Literal(3.14159)),
                RegistroPeralte(3.14159));

            Assert.True(result.IsSuccess, result.Error);
            Assert.False(result.Authored.HasBindingEntry(Peralte));
            Assert.Equal(3.14159, result.Authored.PostPeralte);
            Assert.Equal(3.14159, result.Effective.PostPeralte);
        }

        // ---------------------------------------------------------------- P-24, sitio 6: la regla sobre el ENTRANTE

        [Theory]
        [InlineData("literal")]
        [InlineData("mismoVinculo")]
        [InlineData("sinFinal")]
        [InlineData("propiedadDesconocida")]
        public void UN_ENTRANTE_ESTRUCTURAL_CON_LA_ENTRADA_DEL_PERALTE_SE_RECHAZA_SEA_CUAL_SEA_EL_FINAL(string final)
        {
            // Un final literal retiraria la entrada antes de resolver, y el sitio 1 ya no la veria: por eso se decide sobre el entrante,
            // antes de WithDesign y de aplicar ningun final.
            var entry = SelectivePropertyValueDocument.ToProjectVariable(IdP);
            var incoming = AuthoredPeralte(3.0, entry, FrameConstruction.StructuralBolted);
            var finals = final switch
            {
                "literal" => FinalPeralte(LinkedPropertyEditState.Literal(3.0)),
                "mismoVinculo" => FinalPeralte(LinkedPropertyEditState.Reference(3.0, Id(IdP))),
                "sinFinal" => new Dictionary<PropertyId, LinkedPropertyEditState>(),
                _ => new Dictionary<PropertyId, LinkedPropertyEditState>
                {
                    [PropertyId.Parse("selective.noExiste")] = LinkedPropertyEditState.Literal(9.0),
                },
            };

            var result = LinkedPropertyReconciler.Reconcile(
                incoming, DisenoPeralte(3.0, FrameConstruction.StructuralBolted), finals, RegistroPeralte(3.5));

            Assert.Equal(LinkedPropertyReconcileOutcome.IncompatibleHeaderConstruction, result.Outcome);
            Assert.Null(result.Authored);
            Assert.Null(result.Effective);
            Assert.Equal(SelectiveFormedOnlyBinding.RefusalText, result.Error);

            // Y la entrada del entrante sigue ahi, la misma.
            Assert.Same(entry, Assert.Single(incoming.PropertyValues).Value);
            Assert.Equal(IdP, entry.VariableId);
        }

        [Fact]
        public void UN_REGISTRO_INUTILIZABLE_SE_RECHAZA_CON_RegistryNotUsable_ANTES_QUE_LA_APLICABILIDAD()
        {
            // Donde hay registro, su acreditacion va primero (§5.1, «Precedencia»).
            var result = LinkedPropertyReconciler.Reconcile(
                AuthoredPeralte(3.0, SelectivePropertyValueDocument.ToProjectVariable(IdP), FrameConstruction.StructuralBolted),
                DisenoPeralte(3.0, FrameConstruction.StructuralBolted),
                FinalPeralte(LinkedPropertyEditState.Literal(3.0)),
                ProjectVariablesReadResult.Unreadable("registro corrupto"));

            Assert.Equal(LinkedPropertyReconcileOutcome.RegistryNotUsable, result.Outcome);
            Assert.Null(result.Authored);
        }

        [Fact]
        public void UN_FORMADO_VINCULADO_QUE_SE_DESVINCULA_Y_PASA_A_ESTRUCTURAL_EN_LA_MISMA_ESCRITURA_SE_RECONCILIA()
        {
            // Control: el entrante es formado, asi que es compatible; la salida ya no tiene la entrada.
            var result = LinkedPropertyReconciler.Reconcile(
                AuthoredPeralte(3.0, SelectivePropertyValueDocument.ToProjectVariable(IdP)),
                DisenoPeralte(3.5, FrameConstruction.StructuralBolted),
                FinalPeralte(LinkedPropertyEditState.Literal(3.5)),
                RegistroPeralte(3.5));

            Assert.True(result.IsSuccess, result.Error);
            Assert.False(result.Authored.HasBindingEntry(Peralte));
            Assert.Equal(FrameConstruction.StructuralBolted, result.Authored.HeaderConstruction);
            Assert.Equal(FrameConstruction.StructuralBolted, result.Effective.HeaderConstruction);
        }

        [Fact]
        public void UN_ESTRUCTURAL_SIN_ENTRADA_QUE_PASA_A_FORMADO_Y_SE_VINCULA_SE_RECONCILIA()
        {
            // Control: el entrante es estructural pero no tiene la entrada, asi que es compatible; la salida es formada y vinculada.
            var result = LinkedPropertyReconciler.Reconcile(
                AuthoredPeralte(3.0, construction: FrameConstruction.StructuralBolted),
                DisenoPeralte(3.0),
                FinalPeralte(LinkedPropertyEditState.Reference(3.0, Id(IdP))),
                RegistroPeralte(3.5));

            Assert.True(result.IsSuccess, result.Error);
            Assert.True(result.Authored.TryGetBinding(Peralte, out var bound));
            Assert.Equal(Id(IdP), bound);
            Assert.Null(result.Authored.HeaderConstruction);
            Assert.Equal(FrameConstruction.Formed, result.Effective.HeaderConstruction);
            Assert.Equal(3.5, result.Effective.PostPeralte);
        }

        // ---------------------------------------------------------------- P-28: la dependencia nueva, contra el registro vigente

        [Theory]
        [InlineData("resultadoDistinto")]
        [InlineData("borrada")]
        [InlineData("ciclo")]
        [InlineData("menorOIgualACero")]
        public void UNA_DEPENDENCIA_NUEVA_SE_ACREDITA_CONTRA_EL_REGISTRO_VIGENTE(string cambio)
        {
            // El borrador vinculo el peralte a P cuando P valia 3.5 (su diseño lleva 3.5). Lo que se reconcilia es contra el registro
            // de AHORA: la dependencia nueva se vuelve a acreditar con todo su cierre.
            var vigente = ProjectVariablesDocument.CreateNew();
            vigente.Variables = new List<ProjectVariableDocument> { Entry(IdX, "Holgura General", 10.0) };
            switch (cambio)
            {
                case "resultadoDistinto":
                    vigente.Variables.Add(Entry(IdP, "Peralte General", 4.25));
                    break;
                case "ciclo":
                    vigente.Variables.Add(ExpressionEntry(IdP, "Peralte General", IdQ));
                    vigente.Variables.Add(ExpressionEntry(IdQ, "Otra", IdP));
                    break;
                case "menorOIgualACero":
                    vigente.Variables.Add(Entry(IdP, "Peralte General", 0.0));
                    break;
            }

            var result = LinkedPropertyReconciler.Reconcile(
                AuthoredPeralte(3.0),
                DisenoPeralte(3.5),
                FinalPeralte(LinkedPropertyEditState.Reference(3.0, Id(IdP))),
                ProjectVariablesReadResult.Readable(vigente));

            if (cambio == "resultadoDistinto")
            {
                Assert.True(result.IsSuccess, result.Error);
                Assert.Equal(4.25, result.Effective.PostPeralte);
                Assert.Equal(3.0, result.Authored.PostPeralte);
                return;
            }

            Assert.Equal(LinkedPropertyReconcileOutcome.NotResolvable, result.Outcome);
            Assert.Null(result.Authored);
            Assert.Null(result.Effective);
        }

        private static ProjectVariableDocument ExpressionEntry(string guid, string name, string referenced)
            => new ProjectVariableDocument
            {
                VariableId = guid,
                Name = name,
                Type = VariableType.Length.ToString(),
                Definition = new ProjectVariableDefinitionDocument
                {
                    Kind = "expression",
                    Expression = BoundExpression.Reference(SymbolId.ProjectVariable(referenced)),
                },
            };

        // ================================================================ I-74 Lote 02 (P-L02-19): la tabla unica de etiquetas

        [Theory]
        [InlineData(ProjectPropertyIds.SelectivePalletToleranceToken, "La holgura horizontal")]
        [InlineData(ProjectPropertyIds.SelectiveVerticalClearanceToken, "La holgura vertical")]
        [InlineData(ProjectPropertyIds.SelectivePostPeralteToken, "El peralte del poste")]
        public void UNA_PROPIEDAD_NO_DECLARADA_SE_NOMBRA_CON_LA_TABLA_UNICA(string token, string nombre)
        {
            // V3 §4.5: el rechazo de una propiedad vinculada que el editor no declaro la nombra con la tabla unica
            // (SelectiveLinkedPropertyLabels), no con una etiqueta propia del reconciliador.
            var propiedad = PropertyId.Parse(token);
            var descriptorFound = false;
            foreach (var descriptor in SelectiveLinkedProperties.All.Ordered())
            {
                if (descriptor.PropertyId != propiedad) continue;
                descriptorFound = true;

                var dibujado = DisenoPeralte(3.0);
                descriptor.WriteEffective(dibujado, 3.0);
                var authored = SelectivePalletDesignDocument.From(dibujado, RackId, "Rack A");
                authored.PropertyValues = new Dictionary<string, SelectivePropertyValueDocument>
                {
                    [token] = SelectivePropertyValueDocument.ToProjectVariable(IdX),
                };
                authored.SchemaVersion = SelectiveDesignSchema.ResolveWriteVersion(
                    authored.SchemaVersion, true, authored.CarriesStructuralCabeceras());

                // El diseno editado trae 7 y el valor vigente (X) es 10: ni igual ni el de la caja del clasico.
                var editado = DisenoPeralte(3.0);
                descriptor.WriteEffective(editado, 7.0);

                var result = LinkedPropertyReconciler.Reconcile(
                    authored, editado, new Dictionary<PropertyId, LinkedPropertyEditState>(), Registro());

                Assert.Equal(LinkedPropertyReconcileOutcome.IncompatibleUndeclaredEdit, result.Outcome);
                Assert.StartsWith(nombre + " tiene en el dibujo un vínculo que este editor no gestiona, ", result.Error);
                Assert.Null(result.Authored);
            }

            Assert.True(descriptorFound);
        }
    }
}
