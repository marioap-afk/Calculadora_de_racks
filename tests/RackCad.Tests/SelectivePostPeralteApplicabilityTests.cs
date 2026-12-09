using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using RackCad.Application.Catalogs;
using RackCad.Application.ComputedParameters;
using RackCad.Application.Expressions;
using RackCad.Application.Persistence;
using RackCad.Application.ProjectVariables;
using RackCad.Application.Systems.Selective;
using RackCad.Application.VentanaRackCad;
using RackCad.Domain.RackFrames;
using RackCad.Domain.Systems.Selective;
using Xunit;
using Structural = RackCad.Tests.StructuralSystemSchemaTests.Structural;

namespace RackCad.Tests
{
    /// <summary>
    /// I-74 P-24 (I-06) — la regla «vinculable solo en formado» (Proposal V5 §5.1) decide IGUAL en todos sus sitios.
    ///
    /// <para>
    /// La matriz de nueve casos es la que ratificó la decisión D-06 (decisiones §15): la construcción del rack (ausente, que cuenta
    /// como formado; <c>Formed</c> explícito, que solo cabe en la línea 3.x; <c>StructuralBolted</c>) por la entrada de
    /// <c>selective.postPeralte</c> (sin entrada; vínculo sano; entrada presente que este build no interpreta). Solo M8 y M9 son
    /// incompatibles: la regla decide por la PRESENCIA de la entrada, antes de inspeccionarla.
    /// </para>
    /// <para>
    /// Cada sitio recibe la misma matriz y da, en M8 y M9, su forma del rechazo con el motivo de la regla; en los demás casos, su
    /// resultado vigente. El sitio 7 (<c>CreateSelectiveDraft</c>, UI) no es alcanzable desde Core (D-07): su matriz es de WP-E y aquí
    /// solo se guarda su texto.
    /// </para>
    /// </summary>
    public class SelectivePostPeralteApplicabilityTests
    {
        private const string RackId = "6b1e0d47-3c2a-4f85-9e16-2d7a5c8b0f93";
        private const string NombreRack = "Rack P-24";
        private const string CopyId = "0e9c4b72-8a15-4d63-b2f0-7c1e5a3d9b48";
        private const string VarX = "4d2a7c91-6e03-4b58-a1f7-9c3e0b6d2a15";
        private const string Ausente = "aaaaaaaa-bbbb-cccc-dddd-eeeeeeeeeeee";
        private const string Token = ProjectPropertyIds.SelectivePostPeralteToken;

        /// <summary>El literal congelado del peralte en todos los documentos de la matriz.</summary>
        private const double Literal = 3.0;

        /// <summary>El valor de X: distinto del literal, para que un vínculo que resuelve se vea.</summary>
        private const double ValorDeX = 3.5;

        private static readonly PropertyId Peralte = ProjectPropertyIds.SelectivePostPeralte;
        private static readonly SelectivePalletDesignStore Store = new SelectivePalletDesignStore();

        private static RackCatalog Catalog => JsonRackCatalogProvider.FromBaseDirectory().Load();

        // ================================================================ la matriz (D-06)

        private enum Entrada
        {
            Ninguna,
            VinculoSano,
            NoInterpretable,
        }

        private static readonly IReadOnlyDictionary<string, (FrameConstruction? Construccion, Entrada Entrada)> Casos =
            new Dictionary<string, (FrameConstruction? Construccion, Entrada Entrada)>(StringComparer.Ordinal)
            {
                ["M1"] = (null, Entrada.Ninguna),
                ["M2"] = (null, Entrada.VinculoSano),
                ["M3"] = (null, Entrada.NoInterpretable),
                ["M4"] = (FrameConstruction.Formed, Entrada.Ninguna),
                ["M5"] = (FrameConstruction.Formed, Entrada.VinculoSano),
                ["M6"] = (FrameConstruction.Formed, Entrada.NoInterpretable),
                ["M7"] = (FrameConstruction.StructuralBolted, Entrada.Ninguna),
                ["M8"] = (FrameConstruction.StructuralBolted, Entrada.VinculoSano),
                ["M9"] = (FrameConstruction.StructuralBolted, Entrada.NoInterpretable),
            };

        public static IEnumerable<object[]> Matriz() => Casos.Keys.Select(caso => new object[] { caso });

        /// <summary>Lo que dice la regla de cada caso, escrito a mano: incompatible exactamente en M8 y M9.</summary>
        private static bool Incompatible(string caso) => caso == "M8" || caso == "M9";

        /// <summary>
        /// El documento ENTRANTE de un caso. El rack es el del esquema estructural (que se puede producir con el catálogo real); un
        /// <c>Formed</c> explícito solo lo admite la línea 3.x, y un formado con la entrada está, al menos, en la promovida. La entrada
        /// no interpretable es una entrada NULA: la lectura del store la admite y el resolvedor la clasifica (una de clase desconocida
        /// no llega a la regla por el JSON: la lectura la rechaza antes).
        /// </summary>
        private static SelectivePalletDesignDocument Documento(string caso)
        {
            var (construccion, entrada) = Casos[caso];
            return Documento(
                construccion,
                entrada != Entrada.Ninguna,
                entrada == Entrada.VinculoSano ? SelectivePropertyValueDocument.ToProjectVariable(VarX) : null);
        }

        private static SelectivePalletDesignDocument Documento(
            FrameConstruction? construccion, bool conEntrada, SelectivePropertyValueDocument entrada)
        {
            var design = StructuralSystemSchemaTests.Selective(
                construccion == FrameConstruction.StructuralBolted ? Structural.RackDefault : (Structural?)null);
            Assert.Equal(Literal, design.PostPeralte);

            var documento = SelectivePalletDesignDocument.From(design, RackId, NombreRack);
            if (construccion == FrameConstruction.Formed)
            {
                documento.HeaderConstruction = FrameConstruction.Formed;
                documento.SchemaVersion = SelectivePalletDesignDocument.StructuralSchemaVersion;
            }

            if (conEntrada)
            {
                documento.PropertyValues = new Dictionary<string, SelectivePropertyValueDocument> { [Token] = entrada };
                if (!StructuralSystemSchema.Admits(documento.SchemaVersion))
                {
                    documento.SchemaVersion = SelectivePalletDesignDocument.PromotedSchemaVersion;
                }
            }

            Assert.Equal(construccion, documento.HeaderConstruction);
            Assert.Equal(conEntrada, documento.HasBindingEntry(Peralte));
            return documento;
        }

        private static ProjectVariablesReadResult Lectura()
        {
            var registro = ProjectVariablesDocument.CreateNew();
            registro.Variables.Add(new ProjectVariableDocument
            {
                VariableId = VarX,
                Name = "Peralte general",
                Type = VariableType.Length.ToString(),
                Definition = new ProjectVariableDefinitionDocument { Kind = "literal", Value = ValorDeX },
            });
            return ProjectVariablesReadResult.Readable(registro);
        }

        private static UsableProjectVariablesRegistry Usable()
        {
            var acreditacion = UsableProjectVariablesRegistry.Accredit(Lectura());
            Assert.True(acreditacion.IsUsable, acreditacion.Error);
            return acreditacion.Registry;
        }

        private static Dictionary<PropertyId, LinkedPropertyEditState> FinalLiteral()
            => new Dictionary<PropertyId, LinkedPropertyEditState> { [Peralte] = LinkedPropertyEditState.Literal(Literal) };

        private static BoundExpression MasMedio(string variable)
            => BoundExpression.Binary(
                BoundBinaryOperator.Add,
                BoundExpression.Reference(SymbolId.ProjectVariable(variable)),
                BoundExpression.Number(0.5));

        /// <summary>
        /// Un borrador FORMADO de la ventana con el peralte en <paramref name="estado"/> (su literal y su efectivo son los 3 in del
        /// diseño), cargado con los estados que le da la puerta.
        /// </summary>
        private static SelectiveDraftEditor Borrador(LinkedPropertyEditState estado)
        {
            var creado = SelectiveDraftEditor.CreateNew(Catalog);
            Assert.True(creado.Design != null, creado.LastError);
            var diseno = Store.Deserialize(Store.Serialize(SelectivePalletDesignDocument.From(creado.Design, null, null))).ToDomain();
            Assert.Equal(Literal, diseno.PostPeralte);

            var borrador = new SelectiveDraftEditor(Catalog);
            var estados = new Dictionary<PropertyId, LinkedPropertyEditState> { [Peralte] = estado };
            Assert.True(borrador.LoadFrom(diseno, estados, NombreRack), borrador.LastError);
            Assert.Equal(FrameConstruction.Formed, borrador.HeaderConstruction);
            Assert.Equal(estado.Source.Kind != LinkedPropertySourceKind.Literal, borrador.IsLinked(Peralte));
            return borrador;
        }

        private static ProfileCatalogEntry Perfil(SelectiveDraftEditor borrador, FrameConstruction construccion)
        {
            var perfil = RackHeaderPosts.Select(
                borrador.Catalog,
                construccion,
                construccion == FrameConstruction.StructuralBolted ? null : borrador.PostId,
                borrador.PostPeralte);
            Assert.NotNull(perfil);
            return perfil;
        }

        // ================================================================ la regla

        /// <summary>
        /// La regla misma: <c>Refusal(document)</c> es incompatible solo en M8 y M9, con su motivo, y su forma del borrador,
        /// <c>Refusal(FrameConstruction, linked)</c>, coincide caso a caso (la construcción ausente cuenta como formada; la entrada
        /// presente, interpretable o no, cuenta como vínculo).
        /// </summary>
        [Theory]
        [MemberData(nameof(Matriz))]
        public void LA_REGLA_DECIDE_LOS_NUEVE_CASOS_DE_LA_MATRIZ(string caso)
        {
            var (construccion, entrada) = Casos[caso];
            var documento = Documento(caso);

            var motivo = SelectiveFormedOnlyBinding.Refusal(documento);

            Assert.Equal(Incompatible(caso) ? SelectiveFormedOnlyBinding.RefusalText : null, motivo);
            Assert.Equal(
                motivo,
                SelectiveFormedOnlyBinding.Refusal(construccion ?? FrameConstruction.Formed, linked: entrada != Entrada.Ninguna));
        }

        // ================================================================ los seis sitios de Core

        /// <summary>
        /// Sitio 1, <c>ResolveWith</c>: en M8 y M9, <c>IncompatibleHeaderConstruction</c> con la propiedad, el motivo de la regla tras el
        /// rack y la variable tal como se persistió; el resto, su resultado vigente (resuelve, o la entrada nula falla con su código).
        /// </summary>
        [Theory]
        [MemberData(nameof(Matriz))]
        public void SITIO_1_EL_RESOLVEDOR_DECIDE_LOS_NUEVE_CASOS_COMO_LA_REGLA(string caso)
        {
            var (construccion, entrada) = Casos[caso];

            var resultado = new SelectiveEffectiveDesignResolver().ResolveAccredited(Documento(caso), Lectura());

            if (Incompatible(caso))
            {
                Assert.Equal(SelectiveEffectiveOutcome.IncompatibleHeaderConstruction, resultado.Outcome);
                Assert.Equal(Token, resultado.PropertyId.Value);
                Assert.Equal(
                    "El rack " + RackId + " (" + NombreRack + "): " + SelectiveFormedOnlyBinding.RefusalText, resultado.Error);
                Assert.Equal(entrada == Entrada.VinculoSano ? VarX : null, resultado.VariableId);
                Assert.Null(resultado.Design);
                return;
            }

            if (entrada == Entrada.NoInterpretable)
            {
                Assert.Equal(SelectiveEffectiveOutcome.UnknownReferenceKind, resultado.Outcome);
                Assert.Equal(Token, resultado.PropertyId.Value);
                Assert.DoesNotContain(SelectiveFormedOnlyBinding.RefusalText, resultado.Error);
                Assert.Null(resultado.Design);
                return;
            }

            Assert.True(resultado.IsSuccess, resultado.Error);
            Assert.Equal(entrada == Entrada.VinculoSano ? ValorDeX : Literal, resultado.Design.PostPeralte);
            Assert.Equal(construccion ?? FrameConstruction.Formed, resultado.Design.HeaderConstruction);
        }

        /// <summary>
        /// Sitio 2, <c>RackOutputVerdict.EvaluateStructural</c>: en M8 y M9, <c>Deny</c> con el motivo de la regla, y el handler bloquea
        /// con el mismo; el resto se puede producir (<c>Allow</c>), en la línea estructural o por debajo de ella.
        /// </summary>
        [Theory]
        [MemberData(nameof(Matriz))]
        public void SITIO_2_LA_PUERTA_DE_SALIDA_DECIDE_LOS_NUEVE_CASOS_COMO_LA_REGLA(string caso)
        {
            var json = Store.Serialize(Documento(caso));

            var decision = RackOutputVerdict.Evaluate(RackEmbedDocument.KindSelective, json, RackCatalogInput.Loaded(Catalog));
            var bloqueo = RackOutputVerdict.HandlerBlockedReason(RackEmbedDocument.KindSelective, json, Catalog);

            if (Incompatible(caso))
            {
                Assert.Equal(RackOutputVerdictKind.Deny, decision.Kind);
                Assert.Equal(SelectiveFormedOnlyBinding.RefusalText, decision.DenyReason);
                Assert.Equal(SelectiveFormedOnlyBinding.RefusalText, bloqueo);
                return;
            }

            Assert.Equal(RackOutputVerdictKind.Allow, decision.Kind);
            Assert.Null(bloqueo);
        }

        /// <summary>
        /// Sitio 3, <c>SelectiveLinkedPropertyKernel.Assess</c>: en M8 y M9, <c>Blocked</c> con el motivo de la regla (también con el
        /// vínculo sano, H-1), sin reparación; el resto, su veredicto vigente (sano, o la entrada nula bloqueada por su fatal).
        /// </summary>
        [Theory]
        [MemberData(nameof(Matriz))]
        public void SITIO_3_EL_NUCLEO_DE_REPARACION_DECIDE_LOS_NUEVE_CASOS_COMO_LA_REGLA(string caso)
        {
            var entrada = Casos[caso].Entrada;

            var evaluacion = SelectiveLinkedPropertyKernel.Assess(Documento(caso), SelectiveLinkedProperties.All, Usable());

            if (Incompatible(caso))
            {
                Assert.Equal(RackRepairability.Blocked, evaluacion.Outcome);
                Assert.False(evaluacion.CanRepair);
                Assert.Equal(SelectiveFormedOnlyBinding.RefusalText, evaluacion.Refusal);
                Assert.Equal(SelectiveFormedOnlyBinding.RefusalText, evaluacion.BlockingReason);
                Assert.Single(evaluacion.Inspections); // el escaneo se conserva, como diagnóstico
                return;
            }

            Assert.Null(evaluacion.Refusal);
            if (entrada == Entrada.NoInterpretable)
            {
                Assert.Equal(RackRepairability.Blocked, evaluacion.Outcome);
                Assert.NotNull(evaluacion.BlockingReason);
                Assert.NotEqual(SelectiveFormedOnlyBinding.RefusalText, evaluacion.BlockingReason);
                return;
            }

            Assert.Equal(RackRepairability.Healthy, evaluacion.Outcome);
            Assert.Null(evaluacion.BlockingReason);
        }

        /// <summary>
        /// Sitio 4, <c>SelectiveAuthoredRestamp</c>: en M8 y M9 no hay copia, y dice por qué («No se crea la copia: » y el motivo de la
        /// regla); el resto se copia con la identidad nueva y la entrada como estaba.
        /// </summary>
        [Theory]
        [MemberData(nameof(Matriz))]
        public void SITIO_4_EL_REESTAMPADO_DECIDE_LOS_NUEVE_CASOS_COMO_LA_REGLA(string caso)
        {
            var entrada = Casos[caso].Entrada;
            var json = Store.Serialize(Documento(caso));

            var copia = SelectiveAuthoredRestamp.Restamp(json, CopyId, "Rack copia");

            if (Incompatible(caso))
            {
                Assert.False(copia.IsSuccess);
                Assert.Null(copia.DesignJson);
                Assert.Equal("No se crea la copia: " + SelectiveFormedOnlyBinding.RefusalText, copia.Error);
                return;
            }

            Assert.True(copia.IsSuccess, copia.Error);
            var copiado = Store.Deserialize(copia.DesignJson);
            Assert.Equal(CopyId, copiado.Id);
            Assert.Equal("Rack copia", copiado.Name);
            Assert.Equal(entrada != Entrada.Ninguna, copiado.HasBindingEntry(Peralte));
            Assert.Equal(entrada == Entrada.VinculoSano, copiado.IsBound(Peralte));
        }

        /// <summary>
        /// Sitio 5, <c>SelectiveDraftEditor.ChangeHeaderType</c>. En el borrador el caso es el estado que dejaría la transición: un borrador
        /// formado, con el peralte literal (sin entrada) o vinculado a X (vínculo sano), pasa al tipo del caso (el ausente cuenta como
        /// formado). En M8 se rechaza con el motivo de <c>Refusal(FrameConstruction, linked)</c> y pide desvincular, sin tocar nada; el
        /// resto se admite. Con la entrada no interpretable (M3, M6, M9) no se construye borrador (D-06): la apertura no abre, y no hay
        /// transición que decidir.
        /// </summary>
        [Theory]
        [MemberData(nameof(Matriz))]
        public void SITIO_5_EL_CAMBIO_DE_TIPO_DEL_BORRADOR_DECIDE_LOS_NUEVE_CASOS_COMO_LA_REGLA(string caso)
        {
            var (construccion, entrada) = Casos[caso];

            if (entrada == Entrada.NoInterpretable)
            {
                var apertura = SelectiveEditorOpen.Resolve(Documento(caso), Lectura());

                Assert.False(apertura.IsOpen);
                Assert.Equal(Incompatible(caso), apertura.Error.Contains(SelectiveFormedOnlyBinding.RefusalText, StringComparison.Ordinal));
                return;
            }

            var vinculado = entrada == Entrada.VinculoSano;
            var borrador = Borrador(vinculado
                ? LinkedPropertyEditState.Reference(Literal, VariableId.Parse(VarX))
                : LinkedPropertyEditState.Literal(Literal));
            var destino = construccion ?? FrameConstruction.Formed;
            var perfil = Perfil(borrador, destino);
            var postId = borrador.PostId;

            var edicion = borrador.ChangeHeaderType(destino, perfil, new RackHeaderTypeMemory(), out var cambio);

            if (Incompatible(caso))
            {
                Assert.True(edicion.Refused);
                Assert.Equal(
                    SelectiveFormedOnlyBinding.RefusalText + " " + SelectiveDraftEditor.UnlinkPeralteFirstText, edicion.Error);
                Assert.Equal(
                    SelectiveFormedOnlyBinding.Refusal(destino, vinculado) + " " + SelectiveDraftEditor.UnlinkPeralteFirstText, edicion.Error);
                Assert.Null(cambio);
                Assert.Equal(FrameConstruction.Formed, borrador.HeaderConstruction);
                Assert.Equal(postId, borrador.PostId);
                Assert.Equal(Literal, borrador.PostPeralte);
                Assert.True(borrador.IsLinked(Peralte));
                return;
            }

            Assert.False(edicion.Refused, edicion.Error);
            Assert.NotNull(cambio);
            Assert.Equal(perfil.Id, cambio.PostId);
            Assert.Equal(destino, borrador.HeaderConstruction);
            Assert.Equal(vinculado, borrador.IsLinked(Peralte));
        }

        /// <summary>
        /// Sitio 6, <c>LinkedPropertyReconciler.Reconcile</c>, sobre el ENTRANTE y con un final LITERAL del peralte (el que retiraría la
        /// entrada antes de resolver, y por el que el sitio 1 ya no la vería): en M8 y M9, <c>IncompatibleHeaderConstruction</c> sin
        /// documento y con la entrada del entrante intacta; el resto se reconcilia, sin la entrada y con el literal.
        /// </summary>
        [Theory]
        [MemberData(nameof(Matriz))]
        public void SITIO_6_EL_RECONCILIADOR_DECIDE_LOS_NUEVE_CASOS_COMO_LA_REGLA(string caso)
        {
            var construccion = Casos[caso].Construccion;
            var entrante = Documento(caso);
            var entradaAntes = entrante.PropertyValues?.ToList();

            var resultado = LinkedPropertyReconciler.Reconcile(
                entrante, entrante.ToDomain(), FinalLiteral(), Lectura(), RackId, NombreRack);

            if (Incompatible(caso))
            {
                Assert.Equal(LinkedPropertyReconcileOutcome.IncompatibleHeaderConstruction, resultado.Outcome);
                Assert.Null(resultado.Authored);
                Assert.Null(resultado.Effective);
                Assert.Equal(SelectiveFormedOnlyBinding.RefusalText, resultado.Error);
                var antes = Assert.Single(entradaAntes);
                var ahora = Assert.Single(entrante.PropertyValues);
                Assert.Equal(antes.Key, ahora.Key);
                Assert.Same(antes.Value, ahora.Value);
                return;
            }

            Assert.True(resultado.IsSuccess, resultado.Error);
            Assert.False(resultado.Authored.HasBindingEntry(Peralte));
            Assert.Equal(Literal, resultado.Authored.PostPeralte);
            Assert.Equal(Literal, resultado.Effective.PostPeralte);
            Assert.Equal(construccion ?? FrameConstruction.Formed, resultado.Effective.HeaderConstruction);
        }

        // ================================================================ la precedencia

        /// <summary>
        /// La aplicabilidad se evalúa sobre el ENTRANTE antes que cualquier otro fallo: con la entrada ROTA en un estructural (variable
        /// ausente, fórmula con una variable ausente, nula), los seis sitios dan el motivo de §5.1, no el fallo del vínculo; los que toman
        /// el documento (1, 3 y 6) también con una fuente de clase desconocida, que por el JSON (2 y 4) la lectura rechaza antes, como
        /// cualquier diseño ilegible. El borrador (5) decide igual con su vínculo roto. Donde hay registro, su acreditación va primero:
        /// con un registro ilegible, los sitios 1 y 6 dan el fallo del registro, no el de la regla.
        /// </summary>
        [Fact]
        public void LA_APLICABILIDAD_SE_EVALUA_SOBRE_EL_ENTRANTE_ANTES_QUE_CUALQUIER_OTRO_FALLO()
        {
            var lectura = Lectura();
            var usable = Usable();
            var rotas = new[]
            {
                SelectivePropertyValueDocument.ToProjectVariable(Ausente),
                SelectivePropertyValueDocument.FromExpression(MasMedio(Ausente)),
                null,
            };
            var desconocida = new SelectivePropertyValueDocument { Kind = "rackProperty", VariableId = VarX };

            foreach (var entrada in rotas.Append(desconocida))
            {
                SelectivePalletDesignDocument Entrante() => Documento(FrameConstruction.StructuralBolted, true, entrada);
                var deClaseDesconocida = ReferenceEquals(entrada, desconocida);

                var sitio1 = new SelectiveEffectiveDesignResolver().ResolveAccredited(Entrante(), lectura);
                Assert.Equal(SelectiveEffectiveOutcome.IncompatibleHeaderConstruction, sitio1.Outcome);
                Assert.EndsWith(": " + SelectiveFormedOnlyBinding.RefusalText, sitio1.Error, StringComparison.Ordinal);

                var sitio3 = SelectiveLinkedPropertyKernel.Assess(Entrante(), SelectiveLinkedProperties.All, usable);
                Assert.Equal(RackRepairability.Blocked, sitio3.Outcome);
                Assert.Equal(SelectiveFormedOnlyBinding.RefusalText, sitio3.BlockingReason);

                var entrante = Entrante();
                var sitio6 = LinkedPropertyReconciler.Reconcile(entrante, entrante.ToDomain(), FinalLiteral(), lectura, RackId, NombreRack);
                Assert.Equal(LinkedPropertyReconcileOutcome.IncompatibleHeaderConstruction, sitio6.Outcome);
                Assert.Equal(SelectiveFormedOnlyBinding.RefusalText, sitio6.Error);

                if (deClaseDesconocida)
                {
                    Assert.Throws<InvalidOperationException>(() => Store.Deserialize(Store.Serialize(Entrante())));
                    continue;
                }

                var json = Store.Serialize(Entrante());

                var sitio2 = RackOutputVerdict.Evaluate(RackEmbedDocument.KindSelective, json, RackCatalogInput.Loaded(Catalog));
                Assert.Equal(RackOutputVerdictKind.Deny, sitio2.Kind);
                Assert.Equal(SelectiveFormedOnlyBinding.RefusalText, sitio2.DenyReason);

                var sitio4 = SelectiveAuthoredRestamp.Restamp(json, CopyId, "Rack copia");
                Assert.False(sitio4.IsSuccess);
                Assert.Equal("No se crea la copia: " + SelectiveFormedOnlyBinding.RefusalText, sitio4.Error);
            }

            // Sitio 5: un borrador vinculado a una variable que ya no existe (o a una fórmula sobre ella) decide igual.
            foreach (var roto in new[]
            {
                LinkedPropertyEditState.Reference(Literal, VariableId.Parse(Ausente)),
                LinkedPropertyEditState.Expression(Literal, MasMedio(Ausente)),
            })
            {
                var borrador = Borrador(roto);
                var edicion = borrador.ChangeHeaderType(
                    FrameConstruction.StructuralBolted, Perfil(borrador, FrameConstruction.StructuralBolted), new RackHeaderTypeMemory(), out var cambio);

                Assert.True(edicion.Refused);
                Assert.Equal(SelectiveFormedOnlyBinding.RefusalText + " " + SelectiveDraftEditor.UnlinkPeralteFirstText, edicion.Error);
                Assert.Null(cambio);
                Assert.Equal(FrameConstruction.Formed, borrador.HeaderConstruction);
            }

            // La acreditación del registro va primero.
            var ilegible = ProjectVariablesReadResult.Unreadable("registro ilegible");
            var vinculado = Documento(FrameConstruction.StructuralBolted, true, SelectivePropertyValueDocument.ToProjectVariable(VarX));

            var primero1 = new SelectiveEffectiveDesignResolver().ResolveAccredited(vinculado, ilegible);
            Assert.Equal(SelectiveEffectiveOutcome.BrokenProjectVariableReference, primero1.Outcome);
            Assert.DoesNotContain(SelectiveFormedOnlyBinding.RefusalText, primero1.Error);

            var primero6 = LinkedPropertyReconciler.Reconcile(vinculado, vinculado.ToDomain(), FinalLiteral(), ilegible, RackId, NombreRack);
            Assert.Equal(LinkedPropertyReconcileOutcome.RegistryNotUsable, primero6.Outcome);
            Assert.DoesNotContain(SelectiveFormedOnlyBinding.RefusalText, primero6.Error);
        }

        // ================================================================ la guarda de fuente

        /// <summary>El archivo de la regla, el único que tiene el predicado.</summary>
        private const string ArchivoDeLaRegla = "RackCad.Application/Systems/Selective/SelectiveFormedOnlyBinding.cs";

        /// <summary>Los siete sitios de V5 §5.1, por archivo (relativo a <c>src</c>).</summary>
        private static readonly (int Sitio, string Archivo)[] Sitios =
        {
            (1, "RackCad.Application/Systems/Selective/SelectiveEffectiveDesignResolver.cs"),
            (2, "RackCad.Application/ComputedParameters/RackOutputVerdict.cs"),
            (3, "RackCad.Application/ProjectVariables/SelectiveLinkedPropertyKernel.cs"),
            (4, "RackCad.Application/Persistence/RestampResult.cs"),
            (5, "RackCad.Application/VentanaRackCad/SelectiveDraftEditor.cs"),
            (6, "RackCad.Application/ProjectVariables/LinkedPropertyReconciler.cs"),
            (7, "RackCad.UI/VentanaRackCad/RackCadWindowViewModel.Drafts.cs"),
        };

        private static readonly Regex Invocacion = new Regex(@"\bSelectiveFormedOnlyBinding\s*\.\s*Refusal\s*\(", RegexOptions.Compiled);

        // El predicado es «estructural Y la entrada (o el vínculo) del peralte»: una sentencia que pregunta las dos cosas lo repite.
        private static readonly Regex Estructural = new Regex(
            @"\b(StructuralBolted|IsStructural|CarriesStructuralCabeceras)\b", RegexOptions.Compiled);

        private static readonly Regex VinculoDelPeralte = new Regex(
            @"\b(HasBindingEntry|IsBound|TryGetBinding|IsLinked)\s*\([^)]*Peralte", RegexOptions.Compiled);

        /// <summary>Un fragmento del motivo de la regla: repetirlo en otro archivo sería repetir la regla.</summary>
        private const string FragmentoDelMotivo = "solo un rack de poste formado";

        /// <summary>
        /// La guarda de fuente de P-24. El predicado solo vive en <c>SelectiveFormedOnlyBinding.cs</c> (ninguna sentencia de otro archivo
        /// de <c>src</c> pregunta a la vez por lo estructural y por la entrada o el vínculo del peralte, y nadie más redacta su motivo);
        /// los siete sitios lo invocan, incluido <c>RackCadWindowViewModel.Drafts.cs</c>; y la UI no nombra el mapa de vínculos
        /// (<c>ProjectVariablesConformanceTests</c>).
        /// <para>
        /// GREEN pendiente de WP-E: en la punta de la ola 1 el sitio 7 todavía no invoca la regla, y esta prueba lo dice.
        /// </para>
        /// </summary>
        [Fact]
        public void GUARDA_UN_SOLO_ARCHIVO_TIENE_EL_PREDICADO_Y_LOS_SIETE_SITIOS_LO_INVOCAN()
        {
            // La barrida mira de verdad: el detector ve el predicado en una sentencia y lo ignora en un comentario.
            Assert.Single(Predicados(
                "// FrameConstruction.StructuralBolted && d.HasBindingEntry(ProjectPropertyIds.SelectivePostPeralte)\n"
                + "if (d.HeaderConstruction == FrameConstruction.StructuralBolted && d.HasBindingEntry(ProjectPropertyIds.SelectivePostPeralte)) return x;\n"
                + "if (IsLinked(Peralte)) return y;\nif (HeaderConstruction == FrameConstruction.StructuralBolted) return z;"));

            var src = Path.Combine(RepoRoot(), "src");
            var fuentes = Directory.EnumerateFiles(src, "*.cs", SearchOption.AllDirectories)
                .Where(file => !file.Contains(Path.DirectorySeparatorChar + "obj" + Path.DirectorySeparatorChar, StringComparison.Ordinal)
                               && !file.Contains(Path.DirectorySeparatorChar + "bin" + Path.DirectorySeparatorChar, StringComparison.Ordinal))
                .ToDictionary(file => Path.GetRelativePath(src, file).Replace('\\', '/'), file => file, StringComparer.Ordinal);
            Assert.Contains(ArchivoDeLaRegla, fuentes.Keys);

            var problemas = new List<string>();

            // El predicado vive en el archivo de la regla...
            var regla = Code(fuentes[ArchivoDeLaRegla]);
            if (!regla.Contains("HasBindingEntry(ProjectPropertyIds.SelectivePostPeralte)", StringComparison.Ordinal)
                || !regla.Contains(".IsStructural", StringComparison.Ordinal))
            {
                problemas.Add(ArchivoDeLaRegla + ": ya no pregunta por la construcción y por la presencia de la entrada.");
            }

            // ... y en ningún otro.
            foreach (var fuente in fuentes.Where(pair => pair.Key != ArchivoDeLaRegla).OrderBy(pair => pair.Key, StringComparer.Ordinal))
            {
                var code = Code(fuente.Value);
                problemas.AddRange(Predicados(code).Select(sentencia => fuente.Key + ": repite el predicado: " + sentencia));
                if (code.Contains(FragmentoDelMotivo, StringComparison.Ordinal))
                {
                    problemas.Add(fuente.Key + ": redacta el motivo de la regla.");
                }
            }

            // Los siete sitios la invocan.
            foreach (var (sitio, archivo) in Sitios)
            {
                if (!fuentes.TryGetValue(archivo, out var ruta))
                {
                    problemas.Add("sitio " + sitio + ": no existe " + archivo + ".");
                }
                else if (!Invocacion.IsMatch(Code(ruta)))
                {
                    problemas.Add("sitio " + sitio + ": " + archivo + " no invoca SelectiveFormedOnlyBinding.Refusal.");
                }
            }

            // La UI pasa el documento a la regla y no nombra el mapa de vínculos.
            foreach (var fuente in fuentes.Where(pair => pair.Key.StartsWith("RackCad.UI/", StringComparison.Ordinal)))
            {
                var code = Code(fuente.Value);
                foreach (var mapa in new[] { "PropertyValues", "SelectivePropertyValueDocument" })
                {
                    if (code.Contains(mapa, StringComparison.Ordinal))
                    {
                        problemas.Add(fuente.Key + ": la UI nombra el mapa de vínculos (" + mapa + ").");
                    }
                }
            }

            Assert.True(problemas.Count == 0, "La regla «vinculable solo en formado» no está en un solo archivo o algún sitio no la invoca:\n"
                + string.Join("\n", problemas));
        }

        /// <summary>Las sentencias del código que preguntan a la vez por lo estructural y por la entrada o el vínculo del peralte.</summary>
        private static IReadOnlyList<string> Predicados(string code)
            => Regex.Split(Strip(code), @"[;{}]")
                .Where(sentencia => Estructural.IsMatch(sentencia) && VinculoDelPeralte.IsMatch(sentencia))
                .Select(sentencia => Regex.Replace(sentencia.Trim(), @"\s+", " "))
                .ToList();

        private static string RepoRoot()
        {
            var directory = new DirectoryInfo(AppContext.BaseDirectory);
            while (directory != null && !File.Exists(Path.Combine(directory.FullName, "RackCad.sln")))
            {
                directory = directory.Parent;
            }

            Assert.NotNull(directory);
            return directory.FullName;
        }

        private static string Code(string file) => Strip(File.ReadAllText(file));

        private static string Strip(string source)
            => Regex.Replace(Regex.Replace(source, @"/\*.*?\*/", string.Empty, RegexOptions.Singleline), @"//[^\r\n]*", string.Empty);
    }
}
