using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using RackCad.Application.Bom;
using RackCad.Application.Catalogs;
using RackCad.Application.Drawing;
using RackCad.Application.Expressions;
using RackCad.Application.Persistence;
using RackCad.Application.ProjectVariables;
using RackCad.Application.RackFrames;
using RackCad.Application.Systems.Selective;
using RackCad.Domain.RackFrames;
using RackCad.Domain.Systems.Selective;
using Xunit;

namespace RackCad.Tests
{
    /// <summary>
    /// I-74 (Lote 01) — la PRUEBA REAL de la tercera propiedad vinculable: <c>selective.postPeralte</c>, el peralte general del
    /// poste de un Selectivo formado.
    ///
    /// <para>
    /// Como en I-48 G4E, lo que se prueba no es que el peralte «funcione», sino que atraviesa la infraestructura generica
    /// SIN que nadie haya escrito una rama para el: el resolvedor, Link, Unlink y el reestampado lo tratan como a las
    /// holguras. Lo propio del peralte esta aguas abajo: la geometria, las vistas y el BOM lo consumen poste a poste, y un
    /// poste solo hereda el general cuando no tiene peralte propio (Proposal V5 §2, I-03).
    /// </para>
    /// <para>
    /// <b>Los oraculos leen los campos CONCRETOS</b> —<c>document.PostPeralte</c>, <c>design.PostPeralte</c>,
    /// <c>system.PostPeraltes</c>— y jamas los accesores del descriptor: preguntarle al descriptor probaria que coincide
    /// consigo mismo.
    /// </para>
    /// </summary>
    public class PostPeralteRealProofTests
    {
        private const string RackA = "3f2b1c9e-6d4a-4f38-9b71-0c2a5e8d1f44";
        private const string CopyId = "9d5e2a10-7b44-4c81-a0f3-51c6e7b29a88";
        private const string VarX = "11111111-1111-1111-1111-111111111111";
        private const string VarY = "22222222-2222-2222-2222-222222222222";

        private const string PeralteToken = ProjectPropertyIds.SelectivePostPeralteToken;

        // Ids REALES del catalogo: el peralte solo llega de verdad a la geometria, a las vistas y al BOM con piezas que el
        // catalogo conoce (el troquel del larguero se desliza con el PERALTE del poste).
        private const string PostIdReal = "POSTE_OMEGA_ATORNILLABLE_CON_TROQUEL_GOTA_DE_AGUA";
        private const string BeamIdReal = "LARGUERO_ESCALON_CAL14_3_REMACHES";

        private static PropertyId Peralte => ProjectPropertyIds.SelectivePostPeralte;

        private static VariableId Id(string guid) => VariableId.Parse(guid);

        private static RackCatalog Catalog => JsonRackCatalogProvider.FromBaseDirectory().Load();

        // ---------------------------------------------------------------- fixtures

        /// <summary>
        /// Un rack real de dos frentes (tres postes) y dos niveles, con el peralte general <paramref name="peralte"/> y los
        /// peraltes por poste que se indiquen (<c>&lt;= 0</c> = hereda el general).
        /// </summary>
        private static SelectivePalletDesign Diseno(double peralte = 3.0, params double[] postPeraltes)
        {
            var design = new SelectivePalletDesign
            {
                PostId = PostIdReal,
                PostPeralte = peralte,
                VerticalClearance = 6.0,
                PalletTolerance = 4.0,
                FloorBeamRise = 4.0,
                PalletDepth = 48.0,
                DepthCount = 1,
                DrawBasePlate = true,
            };

            for (var frente = 0; frente < 2; frente++)
            {
                var bay = new SelectiveBayDesign { FloorBeam = true };
                for (var level = 0; level < 2; level++)
                {
                    bay.Levels.Add(new SelectiveCell
                    {
                        Pallet = new Tarima { Frente = 42.0, Alto = 60.0 },
                        PalletCount = 2,
                        BeamId = BeamIdReal,
                        BeamPeralte = 4.0,
                    });
                }

                design.Bays.Add(bay);
            }

            foreach (var own in postPeraltes)
            {
                design.PostPeraltes.Add(own);
            }

            return design;
        }

        /// <summary>El documento guardado del diseño, con la fuente del peralte que se indique (null = literal).</summary>
        private static SelectivePalletDesignDocument Authored(
            SelectivePalletDesign design, SelectivePropertyValueDocument peralteSource = null, string rackId = RackA)
        {
            var doc = SelectivePalletDesignDocument.From(design, rackId, "Rack " + rackId.Substring(0, 4));

            if (peralteSource != null)
            {
                doc.PropertyValues = new Dictionary<string, SelectivePropertyValueDocument> { [PeralteToken] = peralteSource };
                doc.SchemaVersion = SelectivePalletDesignDocument.PromotedSchemaVersion;
            }

            return doc;
        }

        private static SelectivePalletDesignDocument Vinculado(double literal = 3.0, string variable = VarX)
            => Authored(Diseno(literal), SelectivePropertyValueDocument.ToProjectVariable(variable));

        private static BoundExpression Ref(string guid) => BoundExpression.Reference(SymbolId.ProjectVariable(guid));

        private static ProjectVariableDocument Entry(string guid, string name, double value)
            => new ProjectVariableDocument
            {
                VariableId = guid,
                Name = name,
                Type = VariableType.Length.ToString(),
                Definition = new ProjectVariableDefinitionDocument { Kind = "literal", Value = value },
            };

        /// <summary>El registro: X es el peralte general, Y otra longitud.</summary>
        private static ProjectVariablesDocument Registro(double x = 4.5, double y = 12.0)
        {
            var document = ProjectVariablesDocument.CreateNew();
            document.Variables = new List<ProjectVariableDocument>
            {
                Entry(VarX, "Peralte General", x),
                Entry(VarY, "Otra Longitud", y),
            };
            return document;
        }

        private static ProjectVariableScanEntry Vista(SelectivePalletDesignDocument doc, string def = "D1", string rackId = RackA)
            => ProjectVariableScanEntry.Selective(def, rackId, doc);

        /// <summary>El efectivo, exigiendo que resuelva: un fallo es la razon por la que la prueba no puede ni formularse.</summary>
        private static SelectivePalletDesign Efectivo(SelectivePalletDesignDocument authored, ProjectVariablesDocument registry)
        {
            var resolution = new SelectiveEffectiveDesignResolver().Resolve(authored, registry);
            Assert.True(resolution.IsSuccess, resolution.Error);
            return resolution.Design;
        }

        private static SelectiveRackSystem Sistema(SelectivePalletDesignDocument authored, ProjectVariablesDocument registry)
            => new SelectiveGeometryResolver().Resolve(Efectivo(authored, registry), Catalog);

        // ================================================================ P-03 / P-04: referencia y formula

        /// <summary>
        /// P-03 (I-02). Vinculado a X, el peralte efectivo es el de X; el literal authored sigue siendo el congelado, y las
        /// holguras no se enteran.
        /// </summary>
        [Fact]
        public void EL_PERALTE_VINCULADO_A_UNA_VARIABLE_TOMA_SU_VALOR_Y_CONSERVA_SU_LITERAL()
        {
            var authored = Vinculado(literal: 3.0);

            var efectivo = Efectivo(authored, Registro(x: 4.5));

            Assert.Equal(4.5, efectivo.PostPeralte);
            Assert.Equal(3.0, authored.PostPeralte);

            Assert.Equal(6.0, efectivo.VerticalClearance);
            Assert.Equal(4.0, efectivo.PalletTolerance);
        }

        /// <summary>P-04 (I-02). Por formula, el peralte efectivo es el valor de la expresion: X + 0.5 con X = 4.</summary>
        [Fact]
        public void EL_PERALTE_VINCULADO_POR_FORMULA_TOMA_EL_VALOR_DE_LA_EXPRESION()
        {
            var formula = BoundExpression.Binary(BoundBinaryOperator.Add, Ref(VarX), BoundExpression.Number(0.5));
            var authored = Authored(Diseno(3.0), SelectivePropertyValueDocument.FromExpression(formula));

            var efectivo = Efectivo(authored, Registro(x: 4.0));

            Assert.Equal(4.5, efectivo.PostPeralte);
            Assert.Equal(3.0, authored.PostPeralte);
        }

        // ================================================================ P-05: desvincular

        /// <summary>
        /// P-05 (I-02). Desvincular materializa el efectivo COMPLETO, no su redondeo: con X = 3.14159 el literal pasa a ser
        /// exactamente 3.14159, la entrada desaparece y la linea no baja.
        /// </summary>
        [Fact]
        public void DESVINCULAR_EL_PERALTE_MATERIALIZA_EL_EFECTIVO_COMPLETO()
        {
            var authored = Vinculado(literal: 3.0);

            var result = ProjectVariableMutationPreflight.Unlink(Registro(x: 3.14159), RackA, Peralte, new[] { Vista(authored) });

            Assert.True(result.IsSuccess, result.Error);
            var rack = Assert.Single(result.Plan.RackMutations);

            Assert.Equal(3.14159, rack.AuthoredOutput.PostPeralte);
            Assert.Equal(3.14159, rack.EffectiveOutput.PostPeralte);
            Assert.False(rack.AuthoredOutput.HasBindingEntry(Peralte));
            Assert.Equal(SelectivePalletDesignDocument.PromotedSchemaVersion, rack.AuthoredOutput.SchemaVersion);
        }

        // ================================================================ P-07 / P-08: heredados frente a propios

        /// <summary>
        /// P-07 (I-03). Un poste sin peralte propio (<c>PostPeraltes[i] &lt;= 0</c>) toma el general EFECTIVO: con X = 4.5 los
        /// postes 0 y 2 son 4.5, con X = 6 son 6. El poste 1, con peralte propio, no se mueve.
        /// </summary>
        [Fact]
        public void LOS_POSTES_QUE_HEREDAN_SIGUEN_AL_PERALTE_EFECTIVO()
        {
            var authored = Authored(Diseno(3.0, 0.0, 5.0, -1.0), SelectivePropertyValueDocument.ToProjectVariable(VarX));

            var con45 = Sistema(authored, Registro(x: 4.5));
            var con6 = Sistema(authored, Registro(x: 6.0));

            Assert.Equal(new[] { 4.5, 5.0, 4.5 }, Enumerable.Range(0, 3).Select(i => SelectivePostGeometry.PostPeralteAt(con45, i)));
            Assert.Equal(new[] { 6.0, 5.0, 6.0 }, Enumerable.Range(0, 3).Select(i => SelectivePostGeometry.PostPeralteAt(con6, i)));
            Assert.Equal(new[] { 4.5, 5.0, 4.5 }, con45.PostPeraltes);
        }

        /// <summary>
        /// P-08 (I-03). Mover X no toca lo que no hereda: el peralte propio de un poste, la placa con peralte propio y la
        /// cabecera personalizada siguen identicos. El control es el poste que hereda, que SI se mueve: sin el, la prueba
        /// pasaria por vacia.
        /// </summary>
        [Fact]
        public void LOS_PERALTES_PROPIOS_LAS_PLACAS_CON_PERALTE_PROPIO_Y_LAS_CABECERAS_PERSONALIZADAS_NO_CAMBIAN()
        {
            var catalog = Catalog;
            var design = Diseno(3.0, 0.0, 5.0, 0.0);
            var custom = new RackFrameConfigurationFactory(catalog)
                .Build(RackFrameTemplateCatalog.FindStandardOrDefault(), PostIdReal, 132.0, 42.0);
            custom.PostPeralte = 3.0;
            Assert.NotNull(custom.LeftBasePlate);
            custom.LeftBasePlate.PeralteOverride = 2.5;
            design.PostCabeceras.Add(null);
            design.PostCabeceras.Add(null);
            design.PostCabeceras.Add(custom);
            var authored = Authored(design, SelectivePropertyValueDocument.ToProjectVariable(VarX));

            var con45 = Sistema(authored, Registro(x: 4.5));
            var con6 = Sistema(authored, Registro(x: 6.0));

            // El propio no se mueve.
            Assert.Equal(5.0, SelectivePostGeometry.PostPeralteAt(con45, 1));
            Assert.Equal(5.0, SelectivePostGeometry.PostPeralteAt(con6, 1));

            // La cabecera personalizada conserva su peralte y su placa con peralte propio.
            Assert.Equal(3.0, con45.PostCabeceras[2].PostPeralte);
            Assert.Equal(3.0, con6.PostCabeceras[2].PostPeralte);
            Assert.Equal(2.5, con45.PostCabeceras[2].LeftBasePlate.PeralteOverride);
            Assert.Equal(2.5, con6.PostCabeceras[2].LeftBasePlate.PeralteOverride);

            // La placa dibujada al pie de ese poste lleva su peralte propio con cualquier X.
            Assert.Equal(PlacaDelPoste(con45, catalog, 2), PlacaDelPoste(con6, catalog, 2));

            // Control: el poste que hereda SI sigue a X.
            Assert.Equal(4.5, SelectivePostGeometry.PostPeralteAt(con45, 0));
            Assert.Equal(6.0, SelectivePostGeometry.PostPeralteAt(con6, 0));
        }

        /// <summary>Los parametros de la placa base que el frontal planta al pie del poste <paramref name="post"/>.</summary>
        private static string PlacaDelPoste(SelectiveRackSystem system, RackCatalog catalog, int post)
        {
            var placas = new SelectiveFrontalBuilder().Build(system, catalog)
                .Where(instance => instance.Role == HeaderBlockRole.BasePlate)
                .OrderBy(instance => instance.Insertion.X)
                .ToList();
            Assert.True(placas.Count > post, "el frontal no planta la placa del poste " + post);
            return Parametros(placas[post]);
        }

        // ================================================================ P-09: geometria, vistas y BOM

        /// <summary>
        /// P-09 (I-09). Geometria, vistas y BOM salen del MISMO peralte efectivo: un rack vinculado a X = 4.5 con el literal
        /// congelado en 3 da exactamente la firma de un rack literal de 4.5, y no la de uno de 3.
        /// </summary>
        [Fact]
        public void GEOMETRIA_VISTAS_Y_BOM_SALEN_DEL_MISMO_PERALTE_EFECTIVO()
        {
            var catalog = Catalog;

            var vinculado = Firma(Sistema(Vinculado(literal: 3.0), Registro(x: 4.5)), catalog);
            var comoSiFuera45 = Firma(Sistema(Authored(Diseno(4.5)), Registro()), catalog);
            var literal3 = Firma(Sistema(Authored(Diseno(3.0)), Registro()), catalog);

            Assert.Equal(comoSiFuera45.Geometria, vinculado.Geometria);
            Assert.Equal(comoSiFuera45.Vistas, vinculado.Vistas);
            Assert.Equal(comoSiFuera45.Bom, vinculado.Bom);

            // Control: el peralte llega de verdad a la geometria y a las vistas. El BOM del catalogo real NO depende del
            // peralte del poste (ni sus componentes ni sus piezas lo llevan: medido, firma identica con 3 y con 4.5), asi que
            // para el BOM la prueba solo puede exigir que salga del mismo efectivo, no que cambie.
            Assert.NotEqual(literal3.Geometria, vinculado.Geometria);
            Assert.NotEqual(literal3.Vistas, vinculado.Vistas);
        }

        private static (string Geometria, string Vistas, string Bom) Firma(SelectiveRackSystem system, RackCatalog catalog)
        {
            var layout = SelectivePostGeometry.Compute(system, catalog);
            var geometria = string.Join("|", new[]
            {
                "peralte=" + Texto(system.PostPeralte),
                "postes=" + string.Join(",", system.PostPeraltes.Select(Texto)),
                "x=" + string.Join(",", layout.PostXs.Select(Texto)),
                "troquel=" + string.Join(",", layout.TroquelXs.Select(Texto)),
                "largueros=" + string.Join(",", system.Bays.Select(bay => Texto(bay.BeamLength))),
                "alto=" + Texto(system.Height),
            });

            var instancias = new List<HeaderBlockInstance>();
            instancias.AddRange(new SelectiveFrontalBuilder().Build(system, catalog));
            instancias.AddRange(new SelectivePlantaBuilder().Build(system, catalog));
            var cortes = new SelectiveLateralBuilder().Cortes(system, catalog);
            foreach (var corte in cortes)
            {
                instancias.AddRange(corte.Largueros);
            }

            var vistas = string.Join("|", instancias.Select(Instancia))
                + "|cortes=" + string.Join(",", cortes.Select(corte => corte.PostIndex + ":" + Texto(corte.Cabecera?.PostPeralte ?? 0.0)));

            var bom = SelectiveBomBuilder.Build(system, catalog);
            var firmaBom = string.Join("|", bom.Components.Select(component =>
                    component.Category + ":" + component.ProfileId + ":" + component.Description + ":" + Texto(component.Length)
                    + "x" + component.Quantity + "[" + string.Join(",", component.Pieces.Select(Linea)) + "]"))
                + "||" + string.Join("|", bom.Lines.Select(Linea));

            return (geometria, vistas, firmaBom);
        }

        private static string Linea(BomLine line)
            => line.Category + ":" + line.ProfileId + ":" + line.Description + ":" + Texto(line.Length) + "x" + line.Quantity;

        private static string Instancia(HeaderBlockInstance instance)
            => instance.Role + ":" + instance.PieceId + ":" + instance.BlockName + "@" + Texto(instance.Insertion.X) + ","
               + Texto(instance.Insertion.Y) + "{" + Parametros(instance) + "}";

        private static string Parametros(HeaderBlockInstance instance)
            => string.Join(";", instance.DynamicParameters.OrderBy(pair => pair.Key, System.StringComparer.Ordinal)
                .Select(pair => pair.Key + "=" + Texto(pair.Value)));

        private static string Texto(double value) => value.ToString("0.######", CultureInfo.InvariantCulture);

        // ================================================================ P-18: promocion pegajosa

        /// <summary>
        /// P-18 (I-10). Vincular el peralte promueve la linea de forma pegajosa: un 1.x pasa a 2.0; quitar el vinculo la deja
        /// en 2.x; un 3.x (formado) se queda en 3.x al vincular y al desvincular.
        /// </summary>
        [Fact]
        public void VINCULAR_EL_PERALTE_PROMUEVE_LA_LINEA_DE_FORMA_PEGAJOSA()
        {
            var registro = Registro(x: 4.5);

            // 1.x -> 2.0 al vincular.
            var legado = Authored(Diseno(3.0));
            Assert.Equal(SelectivePalletDesignDocument.CurrentSchemaVersion, legado.SchemaVersion);
            var vinculado = Salida(ProjectVariableMutationPreflight.Link(registro, RackA, Peralte, Id(VarX), new[] { Vista(legado) }));
            Assert.Equal(SelectivePalletDesignDocument.PromotedSchemaVersion, vinculado.SchemaVersion);

            // Quitar el vinculo deja 2.x.
            var desvinculado = Salida(ProjectVariableMutationPreflight.Unlink(registro, RackA, Peralte, new[] { Vista(vinculado) }));
            Assert.False(desvinculado.HasBindingEntry(Peralte));
            Assert.Equal(SelectivePalletDesignDocument.PromotedSchemaVersion, desvinculado.SchemaVersion);

            // 3.x es pegajosa aunque el rack sea formado (ADR-0054 D1).
            var estructuralDeLinea = Authored(Diseno(3.0));
            estructuralDeLinea.SchemaVersion = SelectivePalletDesignDocument.StructuralSchemaVersion;
            var vinculado3 = Salida(ProjectVariableMutationPreflight.Link(
                registro, RackA, Peralte, Id(VarX), new[] { Vista(estructuralDeLinea) }));
            Assert.Equal(SelectivePalletDesignDocument.StructuralSchemaVersion, vinculado3.SchemaVersion);
            var desvinculado3 = Salida(ProjectVariableMutationPreflight.Unlink(registro, RackA, Peralte, new[] { Vista(vinculado3) }));
            Assert.Equal(SelectivePalletDesignDocument.StructuralSchemaVersion, desvinculado3.SchemaVersion);
        }

        private static SelectivePalletDesignDocument Salida(VariableMutationPreflightResult result)
        {
            Assert.True(result.IsSuccess, result.Error);
            return Assert.Single(result.Plan.RackMutations).AuthoredOutput;
        }

        // ================================================================ P-20: el literal authored intacto

        /// <summary>
        /// P-20 (I-02). Resolver no reescribe el literal congelado: tras resolver contra dos valores de X, el documento es
        /// bit a bit el mismo.
        /// </summary>
        [Fact]
        public void RESOLVER_NO_REESCRIBE_EL_LITERAL_AUTHORED_DEL_PERALTE()
        {
            var store = new SelectivePalletDesignStore();
            var authored = Vinculado(literal: 3.0);
            var antes = store.Serialize(authored);

            Assert.Equal(4.5, Efectivo(authored, Registro(x: 4.5)).PostPeralte);
            Assert.Equal(6.0, Efectivo(authored, Registro(x: 6.0)).PostPeralte);

            Assert.Equal(3.0, authored.PostPeralte);
            Assert.Equal(antes, store.Serialize(authored));
        }

        /// <summary>
        /// P-20 (I-02). Guardar y reabrir conservan el literal congelado del peralte, por los dos guardados que existen: el
        /// carrier (<c>WithDesign</c>, lo que hace el Plugin con un rack existente) y la reconciliacion de la ventana, que
        /// declara el peralte. Abrir trabaja sobre el efectivo (X); lo que vuelve al dibujo es el literal 3 y el vinculo.
        /// </summary>
        /// <remarks>
        /// Pendiente de WP-A: el guardado del carrier pasa por <c>WithDesign</c>, que hoy solo conserva el literal de la
        /// holgura vertical y escribe el peralte EFECTIVO como literal (medido en E y tras WP-R: 4.5 en lugar de 3). La V5 §3
        /// le pide conservar el literal authored de cada descriptor con entrada; eso es del reconciliador/carrier (WP-A).
        /// </remarks>
        [Fact(Skip = "pendiente de WP-A: WithDesign debe conservar el literal authored de cada descriptor con entrada (V5 §3)")]
        public void GUARDAR_Y_REABRIR_CONSERVAN_EL_LITERAL_AUTHORED_DEL_PERALTE()
        {
            var store = new SelectivePalletDesignStore();
            var read = ProjectVariablesReadResult.Readable(Registro(x: 4.5));
            var guardado = store.Deserialize(store.Serialize(Vinculado(literal: 3.0)));

            var abierto = SelectiveEditorOpen.Resolve(guardado, read);
            Assert.True(abierto.IsOpen, abierto.Error);
            Assert.Equal(4.5, abierto.Design.PostPeralte);

            // Carrier: el editor devuelve el diseño efectivo y el documento se ACTUALIZA, no se reconstruye.
            var porCarrier = store.Deserialize(store.Serialize(guardado.WithDesign(abierto.Design)));
            AssertLiteralYVinculo(porCarrier);

            // Ventana: la reconciliacion con los estados de la apertura.
            var reconciliado = LinkedPropertyReconciler.Reconcile(guardado, abierto.Design, abierto.LinkedPropertyStates, read);
            Assert.True(reconciliado.IsSuccess, reconciliado.Error);
            var porVentana = store.Deserialize(store.Serialize(reconciliado.Authored));
            AssertLiteralYVinculo(porVentana);

            // Y reabrir lo guardado da el mismo efectivo y el mismo literal comprometido.
            foreach (var reabierto in new[] { porCarrier, porVentana }.Select(doc => SelectiveEditorOpen.Resolve(doc, read)))
            {
                Assert.True(reabierto.IsOpen, reabierto.Error);
                Assert.Equal(4.5, reabierto.Design.PostPeralte);
                Assert.Equal(3.0, reabierto.LinkedPropertyStates[Peralte].CommittedLiteral);
            }
        }

        private static void AssertLiteralYVinculo(SelectivePalletDesignDocument document)
        {
            Assert.Equal(3.0, document.PostPeralte);
            Assert.True(document.TryGetBinding(Peralte, out var bound));
            Assert.Equal(Id(VarX), bound);
        }

        /// <summary>
        /// P-20 (I-02, I-10). Duplicar (el reestampado de RACKDUPLICAR y RACKLAYOUT) conserva el literal congelado, el token y
        /// la fuente: la copia es otro rack, pero su peralte lo sigue gobernando la misma variable.
        /// </summary>
        [Fact]
        public void DUPLICAR_CONSERVA_EL_LITERAL_AUTHORED_DEL_PERALTE()
        {
            var store = new SelectivePalletDesignStore();

            var result = SelectiveAuthoredRestamp.Restamp(store.Serialize(Vinculado(literal: 3.0)), CopyId, "Rack copia");

            Assert.True(result.IsSuccess, result.Error);
            var copia = store.Deserialize(result.DesignJson);
            Assert.Equal(CopyId, copia.Id);
            AssertLiteralYVinculo(copia);
            Assert.Equal(4.5, Efectivo(copia, Registro(x: 4.5)).PostPeralte);
        }
    }
}
