using System.Collections.Generic;
using System.Linq;
using RackCad.Application.Persistence;
using RackCad.Application.ProjectVariables;
using Xunit;

namespace RackCad.Tests
{
    /// <summary>
    /// I-48 gate G4C — la SEMANTICA de edicion de una propiedad vinculable, sin WPF.
    ///
    /// <para>
    /// Todo lo que las ocho revisiones discutieron se decide aqui: Enter, Escape, LostFocus, el <c>=</c>
    /// pelado, la negativa a auto-seleccionar un unico candidato y el congelado de 20.13. Si esas reglas
    /// vivieran en el control, harian falta un message pump y una ventana real para ejercitarlas, y una regla
    /// que no se puede ejercitar es una regla que se desvia.
    /// </para>
    /// <para>
    /// Las dos asimetrias que estas pruebas fijan:
    /// </para>
    /// <list type="number">
    /// <item><b><c>LostFocus</c> NUNCA cambia la fuente</b> (V3-R06). Puede comprometer un literal sobre un
    /// literal, porque eso conserva la fuente; no puede crear, sustituir ni retirar una referencia.</item>
    /// <item><b>Una referencia se compromete SOLO por seleccion explicita</b> (V3-R08). El texto filtra. Enter
    /// sin candidato no resuelve: ni por nombre, ni tomando «el unico», ni por mejor coincidencia.</item>
    /// </list>
    /// <para>
    /// Y la regla de 20.13, que es UNA sola: <c>Link</c> congela el ultimo literal COMPROMETIDO, no el ultimo
    /// texto escrito. Los dos casos del contrato se prueban por separado porque difieren solo en si hubo commit
    /// en medio.
    /// </para>
    /// </summary>
    public class LinkedPropertyEditSessionTests
    {
        private const string IdX = "11111111-1111-1111-1111-111111111111";
        private const string IdY = "22222222-2222-2222-2222-222222222222";

        private static VariableId Id(string guid) => VariableId.Parse(guid);

        private static LinkedPropertyOption Option(string guid, string name, double value)
            => new LinkedPropertyOption(Id(guid), name, VariableType.Length, value);

        private static IReadOnlyList<LinkedPropertyOption> DosOpciones()
            => new[] { Option(IdX, "Holgura General", 10.0), Option(IdY, "Holgura Estrecha", 12.0) };

        private static LinkedPropertyEditSession Literal(double value, IReadOnlyList<LinkedPropertyOption> options = null)
            => new LinkedPropertyEditSession(LinkedPropertyEditState.Literal(value), options ?? DosOpciones());

        private static LinkedPropertyEditSession Vinculada(
            double frozen, string guid, IReadOnlyList<LinkedPropertyOption> options = null)
            => new LinkedPropertyEditSession(
                LinkedPropertyEditState.Reference(frozen, Id(guid)), options ?? DosOpciones());

        // ================================================================ 20.13, las dos variantes

        [Fact]
        public void CASO_1_UN_LITERAL_TECLEADO_Y_NO_COMPROMETIDO_NO_ES_EL_QUE_SE_CONGELA()
        {
            // inicial 4 · el usuario escribe 7 · NO lo compromete · selecciona Reference(X) → congela 4.
            var session = Literal(4.0);

            session.Type("7");

            // Mientras no se compromete, el estado comprometido NO se mueve.
            Assert.Equal(4.0, session.Committed.CommittedLiteral);

            Assert.True(session.TrySelect(Id(IdX), out _));

            Assert.True(session.Committed.IsReference);
            Assert.Equal(Id(IdX), session.Committed.Source.VariableId);
            Assert.Equal(4.0, session.Committed.CommittedLiteral);
        }

        [Fact]
        public void CASO_2_UN_LITERAL_COMPROMETIDO_CON_ENTER_SI_ES_EL_QUE_SE_CONGELA()
        {
            // La frontera es COMMIT vs DRAFT, no el orden temporal: una sola regla, sin caso especial.
            var session = Literal(4.0);

            session.Type("7");
            Assert.True(session.TryCommitByEnter(out _));
            Assert.Equal(7.0, session.Committed.CommittedLiteral);

            Assert.True(session.TrySelect(Id(IdX), out _));

            Assert.True(session.Committed.IsReference);
            Assert.Equal(7.0, session.Committed.CommittedLiteral);
        }

        [Fact]
        public void CASO_2_BIS_UN_LITERAL_COMPROMETIDO_POR_LOSTFOCUS_TAMBIEN_SE_CONGELA()
        {
            // LostFocus SI puede comprometer Literal -> Literal, porque no cambia la fuente.
            var session = Literal(4.0);

            session.Type("7");
            Assert.True(session.TryCommitByLostFocus(out _));
            Assert.Equal(7.0, session.Committed.CommittedLiteral);

            Assert.True(session.TrySelect(Id(IdX), out _));
            Assert.Equal(7.0, session.Committed.CommittedLiteral);
        }

        // ================================================================ literal -> literal

        [Fact]
        public void UN_DRAFT_LITERAL_NO_MUEVE_EL_COMPROMETIDO_HASTA_QUE_SE_COMPROMETE()
        {
            var session = Literal(4.0);

            session.Type("7");

            Assert.Equal(LinkedPropertyDraftKind.DraftLiteral, session.Draft);
            Assert.True(session.IsDirty);
            Assert.False(session.DraftChangesSource);
            Assert.Equal(4.0, session.Committed.CommittedLiteral);
        }

        [Fact]
        public void UN_TEXTO_INVALIDO_NO_MUTA_NADA_Y_SIGUE_PENDIENTE()
        {
            var session = Literal(4.0);

            session.Type("abc");

            Assert.Equal(LinkedPropertyDraftKind.InvalidDraft, session.Draft);
            Assert.False(session.TryCommitByEnter(out var error));
            Assert.NotNull(error);
            Assert.Equal(4.0, session.Committed.CommittedLiteral);
            Assert.True(session.IsDirty);
        }

        // ================================================================ reference -> literal

        [Fact]
        public void CASO_3_SOBRE_UNA_REFERENCIA_UN_DRAFT_LITERAL_Y_LOSTFOCUS_NO_DESVINCULA()
        {
            // La regla general: LostFocus puede comprometer solo si NO cambia Source.
            var session = Vinculada(4.0, IdX);

            session.Type("7");

            Assert.True(session.DraftChangesSource);
            Assert.False(session.TryCommitByLostFocus(out var error));
            Assert.NotNull(error);

            // Sigue gobernada por X, y el draft sigue pendiente en lugar de perderse en silencio.
            Assert.True(session.Committed.IsReference);
            Assert.Equal(Id(IdX), session.Committed.Source.VariableId);
            Assert.Equal(LinkedPropertyDraftKind.DraftLiteral, session.Draft);
            Assert.True(session.IsDirty);
        }

        [Fact]
        public void CASO_4_SOBRE_UNA_REFERENCIA_UN_DRAFT_LITERAL_CON_ENTER_SI_DESVINCULA()
        {
            // Enter explicito es la unica via, y no hace falta un boton Unlink previo.
            var session = Vinculada(4.0, IdX);

            session.Type("7");
            Assert.True(session.TryCommitByEnter(out _));

            Assert.False(session.Committed.IsReference);
            Assert.Equal(LinkedPropertySourceKind.Literal, session.Committed.Source.Kind);
            Assert.Equal(7.0, session.Committed.CommittedLiteral);
            Assert.False(session.IsDirty);
        }

        // ================================================================ Escape

        [Fact]
        public void CASO_5_ESCAPE_SOBRE_UNA_REFERENCIA_RESTAURA_LA_REFERENCIA_Y_SU_LITERAL_CONGELADO()
        {
            var session = Vinculada(4.0, IdX);

            session.Type("7");
            session.Cancel();

            Assert.True(session.Committed.IsReference);
            Assert.Equal(Id(IdX), session.Committed.Source.VariableId);
            Assert.Equal(4.0, session.Committed.CommittedLiteral);
            Assert.Equal(LinkedPropertyDraftKind.Committed, session.Draft);
            Assert.False(session.IsDirty);
            Assert.Equal("=Holgura General", session.Text);
        }

        [Fact]
        public void ESCAPE_SOBRE_UN_LITERAL_RESTAURA_EL_NUMERO()
        {
            var session = Literal(6.0);

            session.Type("abc");
            session.Cancel();

            Assert.Equal(6.0, session.Committed.CommittedLiteral);
            Assert.Equal("6", session.Text);
            Assert.False(session.IsDirty);
        }

        [Fact]
        public void ESCAPE_DESDE_UNA_CONSULTA_DE_REFERENCIA_RESTAURA_LA_REFERENCIA_ANTERIOR()
        {
            var session = Vinculada(4.0, IdX);

            session.Type("=otr");
            session.Cancel();

            Assert.Equal(Id(IdX), session.Committed.Source.VariableId);
            Assert.Equal(4.0, session.Committed.CommittedLiteral);
        }

        // ================================================================ el "=" pelado y el filtro

        [Theory]
        [InlineData("=")]
        [InlineData("=H")]
        [InlineData("=Holg")]
        [InlineData("=Holgura General")]
        public void CASO_6_UNA_CONSULTA_DE_REFERENCIA_QUEDA_PENDIENTE_Y_NO_COMPROMETE_NINGUNA_REFERENCIA(string texto)
        {
            var session = Literal(4.0);

            session.Type(texto);

            Assert.Equal(LinkedPropertyDraftKind.DraftReferenceQuery, session.Draft);
            Assert.True(session.IsQuerying);
            Assert.True(session.DraftChangesSource);

            // Ni siquiera con el nombre EXACTO: el texto filtra, no resuelve.
            Assert.False(session.Committed.IsReference);
            Assert.Equal(4.0, session.Committed.CommittedLiteral);
        }

        [Fact]
        public void CASO_7_UN_FILTRO_CON_UN_UNICO_CANDIDATO_NO_LO_SELECCIONA()
        {
            var session = Literal(4.0);

            session.Type("=Estrecha");

            // Hay exactamente un candidato...
            Assert.Single(session.Candidates);
            Assert.Equal(Id(IdY), session.Candidates[0].VariableId);

            // ...y aun asi Enter no lo confirma: quedarse solo uno no es una eleccion humana.
            Assert.False(session.TryCommitByEnter(out var error));
            Assert.NotNull(error);
            Assert.False(session.Committed.IsReference);
        }

        [Fact]
        public void CASO_8_ENTER_SIN_CANDIDATO_SELECCIONADO_NO_RESUELVE_POR_TEXTO()
        {
            var session = Literal(4.0);

            session.Type("=Holgura General");

            Assert.False(session.TryCommitByEnter(out _));
            Assert.False(session.Committed.IsReference);
            Assert.Equal(4.0, session.Committed.CommittedLiteral);
        }

        [Fact]
        public void EL_FILTRO_ES_UN_SUBSTRING_INSENSIBLE_A_CAJA_Y_NO_UNA_RESOLUCION()
        {
            var session = Literal(4.0);

            session.Type("=holgura");
            Assert.Equal(2, session.Candidates.Count);

            session.Type("=");
            Assert.Equal(2, session.Candidates.Count);

            session.Type("=nada de esto existe");
            Assert.Empty(session.Candidates);
        }

        // ================================================================ seleccion explicita

        [Fact]
        public void CASO_9_UNA_SELECCION_EXPLICITA_COMPROMETE_EL_VariableId_EXACTO()
        {
            var session = Literal(4.0);

            session.Type("=holgura");
            Assert.True(session.TrySelect(Id(IdY), out _));

            Assert.Equal(Id(IdY), session.Committed.Source.VariableId);
            Assert.Equal("=Holgura Estrecha", session.Text);
        }

        [Fact]
        public void CASO_10_LA_SELECCION_NO_NECESITA_QUE_EL_FILTRO_LA_CONTENGA_PORQUE_LLEGA_POR_IDENTIDAD()
        {
            // Da igual como llego el usuario al candidato -raton o teclado-: lo que viaja es el id.
            var session = Literal(4.0);

            session.Type("=");
            Assert.True(session.TrySelect(Id(IdX), out _));

            Assert.Equal(Id(IdX), session.Committed.Source.VariableId);
        }

        [Fact]
        public void SELECCIONAR_UNA_VARIABLE_QUE_NO_ESTA_OFRECIDA_FALLA_SIN_MUTAR()
        {
            // La compatibilidad la decidio Application al construir las opciones; el editor no la re-decide,
            // pero tampoco acepta una identidad que nadie le ofrecio.
            var session = Literal(4.0, new[] { Option(IdX, "Holgura General", 10.0) });

            Assert.False(session.TrySelect(Id(IdY), out var error));
            Assert.NotNull(error);
            Assert.False(session.Committed.IsReference);
        }

        // ================================================================ reference -> reference

        [Fact]
        public void DE_UNA_REFERENCIA_A_OTRA_SE_CONSERVA_EL_LITERAL_CONGELADO()
        {
            var session = Vinculada(4.0, IdX);

            Assert.True(session.TrySelect(Id(IdY), out _));

            Assert.Equal(Id(IdY), session.Committed.Source.VariableId);
            Assert.Equal(4.0, session.Committed.CommittedLiteral);
        }

        [Fact]
        public void DE_UNA_REFERENCIA_A_LA_MISMA_ES_IDEMPOTENTE()
        {
            var session = Vinculada(4.0, IdX);
            var antes = session.Committed;

            Assert.True(session.TrySelect(Id(IdX), out _));

            Assert.Equal(antes, session.Committed);
            Assert.Equal(4.0, session.Committed.CommittedLiteral);
            Assert.False(session.IsDirty);
        }

        [Fact]
        public void DE_UNA_REFERENCIA_A_OTRA_CON_UN_LITERAL_COMPROMETIDO_EN_MEDIO_CONGELA_EL_NUEVO()
        {
            // Reference(X) -> Literal(7) con Enter -> Reference(Y): el congelado es 7, no 4.
            var session = Vinculada(4.0, IdX);

            session.Type("7");
            Assert.True(session.TryCommitByEnter(out _));
            Assert.True(session.TrySelect(Id(IdY), out _));

            Assert.Equal(Id(IdY), session.Committed.Source.VariableId);
            Assert.Equal(7.0, session.Committed.CommittedLiteral);
        }

        // ================================================================ nombres duplicados

        [Fact]
        public void CASO_11_DOS_HOMONIMAS_CONSERVAN_IDENTIDADES_DISTINTAS_Y_SE_DISTINGUEN_EN_PANTALLA()
        {
            // Mismo nombre Y mismo valor: ni el nombre ni el nombre-mas-valor bastan para que una persona
            // elija, asi que el fragmento de identidad es OBLIGATORIO (V2 R-06).
            var homonimas = new[] { Option(IdX, "Holgura General", 10.0), Option(IdY, "Holgura General", 10.0) };
            var session = Literal(4.0, homonimas);

            session.Type("=Holgura General");

            Assert.Equal(2, session.Candidates.Count);
            Assert.NotEqual(session.Candidates[0].VariableId, session.Candidates[1].VariableId);
            Assert.NotEqual(session.Candidates[0].DisplayText, session.Candidates[1].DisplayText);
            Assert.Contains(session.Candidates[0].Disambiguator, session.Candidates[0].DisplayText);

            // Y seleccionar la SEGUNDA compromete la segunda identidad, no la primera ni la del nombre.
            Assert.True(session.TrySelect(Id(IdY), out _));
            Assert.Equal(Id(IdY), session.Committed.Source.VariableId);
        }

        // ================================================================ Stage / Apply (C4, puro)

        [Fact]
        public void UN_EDITOR_LIMPIO_NO_APORTA_NI_BLOQUEA()
        {
            Assert.Equal(LinkedPropertyStageOutcome.Clean, Literal(4.0).TryStage().Outcome);
        }

        [Fact]
        public void UN_DRAFT_QUE_CONSERVA_LA_FUENTE_SE_PUEDE_ESTACIONAR_Y_APLICAR()
        {
            var session = Literal(4.0);
            session.Type("7");

            var stage = session.TryStage();

            Assert.Equal(LinkedPropertyStageOutcome.Ready, stage.Outcome);

            // Stage NO muta.
            Assert.Equal(4.0, session.Committed.CommittedLiteral);

            session.ApplyStaged();
            Assert.Equal(7.0, session.Committed.CommittedLiteral);
        }

        [Fact]
        public void UN_DRAFT_QUE_CAMBIA_LA_FUENTE_BLOQUEA_LA_FRONTERA_Y_NO_SE_CONVIERTE_SOLO()
        {
            var session = Vinculada(4.0, IdX);
            session.Type("7");

            var stage = session.TryStage();

            Assert.Equal(LinkedPropertyStageOutcome.Blocked, stage.Outcome);
            Assert.False(stage.CanProceed);
            Assert.Contains("Enter", stage.Error);
            Assert.Contains("Escape", stage.Error);

            // Y aplicar despues de un Stage bloqueado no puede convertir la fuente por la puerta de atras.
            session.ApplyStaged();
            Assert.True(session.Committed.IsReference);
            Assert.Equal(Id(IdX), session.Committed.Source.VariableId);
        }

        [Fact]
        public void UNA_CONSULTA_DE_REFERENCIA_PENDIENTE_TAMBIEN_BLOQUEA_LA_FRONTERA()
        {
            var session = Literal(4.0);
            session.Type("=Holg");

            Assert.Equal(LinkedPropertyStageOutcome.Blocked, session.TryStage().Outcome);
            Assert.False(session.Committed.IsReference);
        }

        [Fact]
        public void UN_DRAFT_INVALIDO_BLOQUEA_LA_FRONTERA()
        {
            var session = Literal(4.0);
            session.Type("abc");

            var stage = session.TryStage();

            Assert.Equal(LinkedPropertyStageOutcome.Blocked, stage.Outcome);
            Assert.NotNull(stage.Error);
        }

        // ================================================================ presentacion del comprometido

        [Fact]
        public void UN_LITERAL_SE_MUESTRA_COMO_NUMERO_Y_UNA_REFERENCIA_COMO_IGUAL_MAS_NOMBRE()
        {
            Assert.Equal("6", Literal(6.0).Text);
            Assert.Equal("=Holgura General", Vinculada(4.0, IdX).Text);
        }

        [Fact]
        public void UNA_REFERENCIA_A_UNA_VARIABLE_QUE_NO_ESTA_OFRECIDA_SE_MUESTRA_POR_IDENTIDAD()
        {
            // No puede pasar en produccion -abrir ya exige que resuelva- pero el control no debe inventar un
            // nombre ni ensenar un hueco si pasara.
            var session = new LinkedPropertyEditSession(
                LinkedPropertyEditState.Reference(4.0, Id(IdY)), new[] { Option(IdX, "Holgura General", 10.0) });

            Assert.Contains(IdY, session.Text);
            Assert.StartsWith("=", session.Text);
        }

        // ================================================================ I-74 P-42: la admision de la sesion

        // Opciones de una palabra, para que una formula las nombre sin comillas, y un valor con cinco decimales,
        // para que «el efectivo exacto» no se confunda con lo que se ve (3.142).
        private const double ValorA = 3.14159;
        private const double ValorB = 5.0;
        private const string Motivo = "Motivo de prueba: la admision rechaza este valor.";

        private static IReadOnlyList<LinkedPropertyOption> OpcionesAB()
            => new[] { Option(IdX, "A", ValorA), Option(IdY, "B", ValorB) };

        /// <summary>Una admision que cuenta sus consultas y recuerda la ultima. Rechaza con su motivo si lo tiene.</summary>
        private sealed class Admision
        {
            private readonly string _motivo;

            public Admision(string motivo = null) => _motivo = motivo;

            public int Consultas { get; private set; }

            public LinkedPropertyEditState Candidato { get; private set; }

            public double Efectivo { get; private set; }

            public string Admitir(LinkedPropertyEditState candidate, double effective)
            {
                Consultas++;
                Candidato = candidate;
                Efectivo = effective;
                return _motivo;
            }
        }

        private static LinkedPropertyEditSession ConAdmision(LinkedPropertyEditState committed, Admision admision)
            => new LinkedPropertyEditSession(committed, OpcionesAB()) { Admission = admision.Admitir };

        // Los cinco gestos que confirman (V5 §4): cada uno con su sesion de partida, ya con el borrador tecleado.
        private static LinkedPropertyEditSession Preparar(string gesto, Admision admision)
        {
            switch (gesto)
            {
                case "Enter":
                case "PerdidaDeFoco":
                {
                    var session = ConAdmision(LinkedPropertyEditState.Literal(4.0), admision);
                    session.Type("7");
                    return session;
                }

                case "TrySelect":
                    return ConAdmision(LinkedPropertyEditState.Literal(4.0), admision);

                case "EnterConExpresion":
                {
                    var session = ConAdmision(LinkedPropertyEditState.Literal(4.0), admision);
                    session.Type("=A * 2");
                    return session;
                }

                case "TryUnlink":
                    return ConAdmision(LinkedPropertyEditState.Reference(4.0, Id(IdX)), admision);

                default:
                    throw new System.ArgumentOutOfRangeException(nameof(gesto), gesto, null);
            }
        }

        private static bool Confirmar(string gesto, LinkedPropertyEditSession session, out string error)
        {
            switch (gesto)
            {
                case "Enter":
                case "EnterConExpresion":
                    return session.TryCommitByEnter(out error);
                case "PerdidaDeFoco":
                    return session.TryCommitByLostFocus(out error);
                case "TrySelect":
                    return session.TrySelect(Id(IdX), out error);
                case "TryUnlink":
                    return session.TryUnlink(out error);
                default:
                    throw new System.ArgumentOutOfRangeException(nameof(gesto), gesto, null);
            }
        }

        private static LinkedPropertySourceKind FuenteEsperada(string gesto)
            => gesto == "TrySelect" ? LinkedPropertySourceKind.ProjectVariableReference
                : gesto == "EnterConExpresion" ? LinkedPropertySourceKind.Expression
                : LinkedPropertySourceKind.Literal;

        private static double EfectivoEsperado(string gesto)
            => gesto == "TrySelect" || gesto == "TryUnlink" ? ValorA
                : gesto == "EnterConExpresion" ? ValorA * 2
                : 7.0;

        [Fact]
        public void CON_ADMISION_UN_LITERAL_SOBRE_UN_LITERAL_NO_SE_ESTACIONA_Y_APLICAR_NO_HACE_NADA()
        {
            var admision = new Admision();
            var session = ConAdmision(LinkedPropertyEditState.Literal(4.0), admision);
            session.Type("7");

            var stage = session.TryStage();

            // Con admision todo texto sin confirmar es pendiente: ninguna frontera lo confirma por su cuenta.
            Assert.Equal(LinkedPropertyStageOutcome.Blocked, stage.Outcome);
            Assert.Equal("Confirma el valor con Enter o cancélalo con Escape", stage.Error);

            session.ApplyStaged();

            Assert.Equal(LinkedPropertyEditState.Literal(4.0), session.Committed);
            Assert.Equal("7", session.Text);
            Assert.True(session.IsDirty);
            Assert.Equal(0, admision.Consultas);

            // Un texto que no se puede interpretar sigue dando su motivo vigente.
            session.Type("abc");
            var invalido = session.TryStage();
            Assert.Equal(LinkedPropertyStageOutcome.Blocked, invalido.Outcome);
            Assert.Equal("'abc' no es un numero valido.", invalido.Error);
        }

        [Theory]
        [InlineData("Enter")]
        [InlineData("PerdidaDeFoco")]
        [InlineData("TrySelect")]
        [InlineData("EnterConExpresion")]
        [InlineData("TryUnlink")]
        public void CON_ADMISION_UNA_CONFIRMACION_VALIDA_CONSULTA_UNA_VEZ_Y_COMPROMETE(string gesto)
        {
            var admision = new Admision();
            var session = Preparar(gesto, admision);

            var ok = Confirmar(gesto, session, out var error);

            Assert.True(ok, error);
            Assert.Equal(1, admision.Consultas);

            // Lo admitido es exactamente lo comprometido, con el efectivo que pondra en vigor.
            Assert.Equal(admision.Candidato, session.Committed);
            Assert.Equal(FuenteEsperada(gesto), session.Committed.Source.Kind);
            Assert.Equal(EfectivoEsperado(gesto), admision.Efectivo);
            Assert.True(session.TryGetEffectiveValue(out var efectivo));
            Assert.Equal(admision.Efectivo, efectivo);
            Assert.False(session.IsDirty);
        }

        [Theory]
        [InlineData("Enter")]
        [InlineData("PerdidaDeFoco")]
        [InlineData("TrySelect")]
        [InlineData("EnterConExpresion")]
        [InlineData("TryUnlink")]
        public void CON_ADMISION_UNA_CONFIRMACION_RECHAZADA_DEVUELVE_FALSE_CON_EL_MOTIVO_Y_NO_CAMBIA_NADA(string gesto)
        {
            var admision = new Admision(Motivo);
            var session = Preparar(gesto, admision);
            var antes = session.Committed;
            var texto = session.Text;
            var pendiente = session.IsDirty;

            var ok = Confirmar(gesto, session, out var error);

            Assert.False(ok);
            Assert.Equal(Motivo, error);
            Assert.Equal(1, admision.Consultas);

            // Nada cambia y el texto sigue vivo.
            Assert.Equal(antes, session.Committed);
            Assert.Equal(texto, session.Text);
            Assert.Equal(pendiente, session.IsDirty);
        }

        [Fact]
        public void CON_ADMISION_LOSTFOCUS_SOBRE_UNA_REFERENCIA_Y_TRYSELECT_DE_LA_MISMA_NO_CONSULTAN()
        {
            var admision = new Admision();
            var session = ConAdmision(LinkedPropertyEditState.Reference(4.0, Id(IdX)), admision);
            var antes = session.Committed;

            // Perder el foco sobre una referencia nunca cambia la fuente: ni un literal, ni una formula, ni un texto
            // invalido llegan a la admision, y sin borrador tampoco.
            foreach (var texto in new[] { "7", "=B * 2", "abc" })
            {
                session.Type(texto);
                Assert.False(session.TryCommitByLostFocus(out _));
            }

            session.Cancel();
            Assert.True(session.TryCommitByLostFocus(out _));

            // Elegir la referencia ya comprometida es el no-op vigente.
            Assert.True(session.TrySelect(Id(IdX), out _));

            Assert.Equal(0, admision.Consultas);
            Assert.Equal(antes, session.Committed);

            // Y la admision SI esta conectada: el primer gesto que confirma la consulta. Sin esto, el cero de arriba
            // no distinguiria «no consulta» de «nunca consulta».
            session.Type("7");
            Assert.True(session.TryCommitByEnter(out var error), error);
            Assert.Equal(1, admision.Consultas);
        }

        [Fact]
        public void CON_ADMISION_ESCAPE_TRAS_UN_RECHAZO_RESTAURA_SIN_CONSULTAR()
        {
            var admision = new Admision(Motivo);
            var session = ConAdmision(LinkedPropertyEditState.Literal(4.0), admision);
            session.Type("7");
            var rechazada = !session.TryCommitByEnter(out _);

            session.Cancel();

            // Escape devuelve el texto comprometido y retira el pendiente...
            Assert.Equal("4", session.Text);
            Assert.Equal(LinkedPropertyEditState.Literal(4.0), session.Committed);
            Assert.False(session.IsDirty);
            Assert.Equal(LinkedPropertyStageOutcome.Clean, session.TryStage().Outcome);

            // ...sin consultar: la unica consulta es la del Enter rechazado.
            Assert.True(rechazada);
            Assert.Equal(1, admision.Consultas);
        }

        [Fact]
        public void TRYUNLINK_DE_UN_VINCULO_SANO_COMPROMETE_EL_EFECTIVO_EXACTO()
        {
            // Por referencia: el literal es el valor completo de A, no el congelado (4) ni lo que se ve (3.142).
            var referencia = new LinkedPropertyEditSession(
                LinkedPropertyEditState.Reference(4.0, Id(IdX)), OpcionesAB());

            Assert.True(referencia.TryUnlink(out var error), error);
            Assert.Equal(LinkedPropertyEditState.Literal(ValorA), referencia.Committed);
            Assert.Equal(LinkedPropertySourceKind.Literal, referencia.Committed.Source.Kind);
            Assert.False(referencia.IsDirty);

            // Por formula: el literal es el valor completo de la formula.
            var formula = new LinkedPropertyEditSession(LinkedPropertyEditState.Literal(4.0), OpcionesAB());
            formula.Type("=A * 2");
            Assert.True(formula.TryCommitByEnter(out error), error);
            Assert.True(formula.Committed.IsExpression);

            Assert.True(formula.TryUnlink(out error), error);
            Assert.Equal(LinkedPropertyEditState.Literal(ValorA * 2), formula.Committed);
        }

        [Fact]
        public void TRYUNLINK_DE_UN_VINCULO_ROTO_SE_RECHAZA_Y_REMITE_A_LA_REPARACION()
        {
            // B no esta entre las opciones: la referencia no tiene efectivo que materializar.
            var admision = new Admision();
            var session = new LinkedPropertyEditSession(
                LinkedPropertyEditState.Reference(4.0, Id(IdY)), new[] { Option(IdX, "A", ValorA) })
            {
                Admission = admision.Admitir,
            };
            var antes = session.Committed;
            var texto = session.Text;

            Assert.False(session.TryUnlink(out var error));
            Assert.Contains("reparación", error);

            Assert.Equal(antes, session.Committed);
            Assert.Equal(texto, session.Text);
            Assert.Equal(0, admision.Consultas);
        }

        // ================================================================ I-74 Lote 02 (P-L02-04): el dominio en una sesion acreditada
        //
        // Proposal V3 §§2, 4.4. El dominio viaja como dato con la acreditacion de la propiedad (LinkedPropertyOptions.ForProperty: sus
        // opciones y su contexto de autoria). Una sesion acreditada lo aplica al leer el efectivo de una referencia comprometida y al
        // elegir una referencia; la lista de opciones NO se filtra. Una sesion sin acreditacion conserva exactamente la conducta de hoy.

        private const string IdZ = "33333333-3333-3333-3333-333333333333";

        private static ProjectVariablesReadResult RegistroDe(params (string Id, string Nombre, double Valor)[] variables)
            => ProjectVariablesReadResult.Readable(G9ContractTestSupport.Registry(
                variables.Select(variable => G9ContractTestSupport.Literal(variable.Id, variable.Nombre, variable.Valor)).ToArray()));

        private static LinkedPropertyOptionsResult Acreditacion(string token, ProjectVariablesReadResult registro)
        {
            var acreditacion = LinkedPropertyOptions.ForProperty(PropertyId.Parse(token), registro);
            Assert.True(acreditacion.IsUsable, acreditacion.Error);
            return acreditacion;
        }

        /// <summary>Una sesion acreditada, como la abre la ventana: las opciones y el contexto de autoria de la misma acreditacion.</summary>
        private static LinkedPropertyEditSession Acreditada(string token, LinkedPropertyEditState committed, double x)
        {
            var acreditacion = Acreditacion(token, RegistroDe((IdX, "X", x)));
            return new LinkedPropertyEditSession(committed, acreditacion.Options, acreditacion.AuthoringContext);
        }

        [Theory]
        [InlineData(ProjectPropertyIds.SelectivePalletToleranceToken, -1.0)]
        [InlineData(ProjectPropertyIds.SelectiveVerticalClearanceToken, -1.0)]
        [InlineData(ProjectPropertyIds.SelectivePostPeralteToken, 0.0)]
        [InlineData(ProjectPropertyIds.SelectivePostPeralteToken, -1.0)]
        public void TRYSELECT_DE_UNA_REFERENCIA_FUERA_DEL_DOMINIO_SE_RECHAZA_CON_MOTIVO_Y_NO_CAMBIA_NADA(string token, double x)
        {
            var session = Acreditada(token, LinkedPropertyEditState.Literal(4.0), x);
            session.Type("=X");
            var comprometido = session.Committed;
            var texto = session.Text;

            var elegida = session.TrySelect(Id(IdX), out var error);

            Assert.False(elegida, "Se esperaba el rechazo de una referencia que vale " + x);
            Assert.False(string.IsNullOrWhiteSpace(error));
            Assert.Equal(comprometido, session.Committed);
            Assert.Equal(4.0, session.Committed.CommittedLiteral);
            Assert.Equal(texto, session.Text);
            Assert.True(session.IsDirty);
        }

        [Theory]
        [InlineData(ProjectPropertyIds.SelectivePalletToleranceToken)]
        [InlineData(ProjectPropertyIds.SelectiveVerticalClearanceToken)]
        public void TRYSELECT_DE_UNA_VARIABLE_QUE_VALE_CERO_SE_ADMITE_EN_UNA_HOLGURA(string token)
        {
            var session = Acreditada(token, LinkedPropertyEditState.Literal(4.0), 0.0);

            Assert.True(session.TrySelect(Id(IdX), out var error), error);

            Assert.True(session.Committed.IsReference);
            Assert.Equal(Id(IdX), session.Committed.Source.VariableId);
            Assert.True(session.TryGetEffectiveValue(out var efectivo));
            Assert.Equal(0.0, efectivo);
        }

        [Theory]
        [InlineData(ProjectPropertyIds.SelectivePalletToleranceToken, -1.0)]
        [InlineData(ProjectPropertyIds.SelectiveVerticalClearanceToken, -1.0)]
        [InlineData(ProjectPropertyIds.SelectivePostPeralteToken, 0.0)]
        public void TRYGETEFFECTIVEVALUE_DE_UNA_REFERENCIA_COMPROMETIDA_FUERA_DEL_DOMINIO_ES_FALSE(string token, double x)
        {
            var session = Acreditada(token, LinkedPropertyEditState.Reference(4.0, Id(IdX)), x);

            Assert.False(session.TryGetEffectiveValue(out _), "Una referencia que vale " + x + " no tiene efectivo en este dominio.");
        }

        [Theory]
        [InlineData(ProjectPropertyIds.SelectivePalletToleranceToken, 0.0)]
        [InlineData(ProjectPropertyIds.SelectiveVerticalClearanceToken, 0.0)]
        [InlineData(ProjectPropertyIds.SelectivePostPeralteToken, 3.0)]
        public void TRYGETEFFECTIVEVALUE_DENTRO_DEL_DOMINIO_DA_EL_VALOR(string token, double x)
        {
            var session = Acreditada(token, LinkedPropertyEditState.Reference(4.0, Id(IdX)), x);

            Assert.True(session.TryGetEffectiveValue(out var efectivo));
            Assert.Equal(x, efectivo);
        }

        [Theory]
        [InlineData(ProjectPropertyIds.SelectivePalletToleranceToken)]
        [InlineData(ProjectPropertyIds.SelectiveVerticalClearanceToken)]
        [InlineData(ProjectPropertyIds.SelectivePostPeralteToken)]
        public void LA_LISTA_DE_OPCIONES_NO_SE_FILTRA_POR_EL_DOMINIO(string token)
        {
            // Una variable es un operando valido aunque su valor aislado no sea admisible para la propiedad (=X+3 con X = 0).
            var acreditacion = Acreditacion(token, RegistroDe((IdX, "X", 0.0), (IdY, "Y", -1.0), (IdZ, "Z", 4.0)));
            var ofrecidas = new[] { Id(IdX), Id(IdY), Id(IdZ) };

            Assert.Equal(ofrecidas, acreditacion.Options.Select(option => option.VariableId).ToArray());

            var session = new LinkedPropertyEditSession(LinkedPropertyEditState.Literal(4.0), acreditacion.Options, acreditacion.AuthoringContext);
            Assert.Equal(ofrecidas, session.Candidates.Select(option => option.VariableId).ToArray());
        }

        [Theory]
        [InlineData(ProjectPropertyIds.SelectivePalletToleranceToken, -1.0, 0.0)]
        [InlineData(ProjectPropertyIds.SelectiveVerticalClearanceToken, -1.0, 0.0)]
        [InlineData(ProjectPropertyIds.SelectivePostPeralteToken, 0.0, 3.0)]
        public void UNA_SESION_SOLO_CON_LAS_OPCIONES_ACREDITADAS_APLICA_SU_DOMINIO(string token, double fuera, double dentro)
        {
            // Las opciones que salen de una acreditacion (ForProperty) llevan el dominio de su propiedad aunque la sesion se abra sin
            // el contexto de autoria (V3 §§4.4, 9): lo aplican la eleccion, la lectura del efectivo y la autoria por opciones.
            var acreditacion = Acreditacion(token, RegistroDe((IdX, "X", fuera), (IdY, "Y", dentro)));

            var eleccion = new LinkedPropertyEditSession(LinkedPropertyEditState.Literal(4.0), acreditacion.Options);
            Assert.False(eleccion.TrySelect(Id(IdX), out var motivo), "Se esperaba el rechazo de una referencia que vale " + fuera);
            Assert.False(string.IsNullOrWhiteSpace(motivo));
            Assert.False(eleccion.Committed.IsReference);
            Assert.True(eleccion.TrySelect(Id(IdY), out var error), error);

            var lectura = new LinkedPropertyEditSession(LinkedPropertyEditState.Reference(4.0, Id(IdX)), acreditacion.Options);
            Assert.False(lectura.TryGetEffectiveValue(out _), "Una referencia que vale " + fuera + " no tiene efectivo en este dominio.");

            var autoria = new LinkedPropertyEditSession(LinkedPropertyEditState.Literal(4.0), acreditacion.Options);
            autoria.Type("=Y*1");
            Assert.True(autoria.TryCommitByEnter(out var rechazo), rechazo);
            Assert.True(autoria.Committed.IsExpression);
            Assert.True(autoria.TryGetEffectiveValue(out var efectivo), "=Y*1 vale " + dentro + " y es admisible en este dominio.");
            Assert.Equal(dentro, efectivo);
        }

        [Fact]
        public void UNA_SESION_SIN_ACREDITACION_NO_APLICA_NINGUN_DOMINIO()
        {
            // Las opciones del constructor publico de cuatro argumentos no traen acreditacion: como hoy, ni la eleccion ni la lectura
            // juzgan el valor.
            var session = new LinkedPropertyEditSession(LinkedPropertyEditState.Literal(4.0), new[] { Option(IdX, "X", -1.0) });

            Assert.True(session.TrySelect(Id(IdX), out var error), error);
            Assert.True(session.TryGetEffectiveValue(out var efectivo));
            Assert.Equal(-1.0, efectivo);
        }

        // ---------------------------------------------------------------- AR-L02-22: una acreditacion sin opciones
        //
        // Con el registro vacio la acreditacion es utilizable y no ofrece ninguna opcion. La sesion abierta solo con esas opciones
        // sigue siendo una sesion acreditada: su autoria juzga =0 con el dominio de la propiedad, igual que la abierta con el contexto.

        [Theory]
        [InlineData(ProjectPropertyIds.SelectivePalletToleranceToken, "contexto", true)]
        [InlineData(ProjectPropertyIds.SelectivePalletToleranceToken, "opciones", true)]
        [InlineData(ProjectPropertyIds.SelectiveVerticalClearanceToken, "contexto", true)]
        [InlineData(ProjectPropertyIds.SelectiveVerticalClearanceToken, "opciones", true)]
        [InlineData(ProjectPropertyIds.SelectivePostPeralteToken, "contexto", false)]
        [InlineData(ProjectPropertyIds.SelectivePostPeralteToken, "opciones", false)]
        public void CON_EL_REGISTRO_VACIO_UNA_SESION_ACREDITADA_JUZGA_IGUAL_CERO_CON_EL_DOMINIO_DE_SU_PROPIEDAD(
            string token, string apertura, bool admitido)
        {
            var acreditacion = Acreditacion(token, RegistroDe());
            Assert.Empty(acreditacion.Options);
            var session = apertura == "contexto"
                ? new LinkedPropertyEditSession(LinkedPropertyEditState.Literal(4.0), acreditacion.Options, acreditacion.AuthoringContext)
                : new LinkedPropertyEditSession(LinkedPropertyEditState.Literal(4.0), acreditacion.Options);
            session.Type("=0");

            var comprometida = session.TryCommitByEnter(out var error);

            if (admitido)
            {
                Assert.True(comprometida, error);
                Assert.Equal(LinkedPropertyEditState.Literal(0.0), session.Committed);
                Assert.False(session.IsDirty);
                Assert.True(session.TryGetEffectiveValue(out var efectivo));
                Assert.Equal(0.0, efectivo);
            }
            else
            {
                Assert.False(comprometida, "Se esperaba el rechazo de =0 por el dominio del peralte.");
                Assert.Equal(LinkedPropertyEditDiagnosticCode.Domain, Assert.Single(session.Diagnostics).Code);
                Assert.Equal(LinkedPropertyEditState.Literal(4.0), session.Committed);
                Assert.True(session.IsDirty);
            }
        }

        [Fact]
        public void UNA_SESION_SIN_ACREDITACION_Y_SIN_OPCIONES_SIGUE_RECHAZANDO_IGUAL_CERO()
        {
            // Una lista vacia que no sale de una acreditacion no trae dominio: la autoria sigue exigiendo mayor que cero, como hoy.
            var session = new LinkedPropertyEditSession(LinkedPropertyEditState.Literal(4.0), new LinkedPropertyOption[0]);
            session.Type("=0");

            Assert.False(session.TryCommitByEnter(out _), "Una sesion sin acreditacion no admite =0.");
            Assert.Equal(LinkedPropertyEditDiagnosticCode.Domain, Assert.Single(session.Diagnostics).Code);
            Assert.Equal(LinkedPropertyEditState.Literal(4.0), session.Committed);
        }
    }
}
