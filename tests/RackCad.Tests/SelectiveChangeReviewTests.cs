using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;
using RackCad.Application.Catalogs;
using RackCad.Application.Persistence;
using RackCad.Application.ProjectVariables;
using RackCad.Application.RackFrames;
using RackCad.Application.Systems.Selective;
using RackCad.Application.VentanaRackCad;
using RackCad.Domain.Systems.Selective;
using Xunit;

namespace RackCad.Tests
{
    /// <summary>
    /// I-74 Lote 03 (P-L03-15, 16, 20 y 43; Proposal V3 §§8.1 y 8.3): el validador antes/despues de un cambio de un Selectivo.
    /// <para>
    /// Los dos lados son racks resueltos con el catalogo real, y los valores esperados son literales medidos sobre ellos: la geometria no se
    /// vuelve a calcular aqui. Con 44 in de tarima y tres niveles, la holgura vertical mueve a la vez el nivel superior, el alto resuelto y
    /// el claro entre desviadores; la horizontal mueve el largo del larguero, y con el, los tramos y las parrillas.
    /// </para>
    /// </summary>
    public sealed class SelectiveChangeReviewTests
    {
        private const string Bajas = "Cabeceras por debajo del nivel de carga superior: ";
        private const string Sobresale = ". El larguero o la tarima superiores sobresaldrían por encima del poste.";
        private const string Distintas = "Cabeceras que difieren del alto resuelto: ";
        private const string NoCoinciden = ". El corte lateral y el frontal pueden dejar de coincidir.";

        private static readonly RackCatalog Catalog = JsonRackCatalogProvider.FromBaseDirectory().Load();
        private static readonly SelectiveLinkedContext Context = SelectiveLinkedContext.Of(Catalog);

        // ---- Lo que bloquea ----

        [Fact]
        public void UN_MEDIO_FRENTE_QUE_DEJA_DE_CABER_BLOQUEA_Y_EL_QUE_YA_NO_CABIA_NO()
        {
            var after = WithPeralte(4.0);

            var review = Review(WithPeralte(3.0), after);

            var finding = Assert.Single(review.Findings);
            Assert.Equal(SelectiveChangeRule.SplitFit, finding.Rule);
            Assert.Equal(SelectiveChangeSeverity.Block, finding.Severity);
            Assert.Equal(new SelectiveSplitKey(0, 0), finding.Split);
            Assert.Equal("F1", finding.Place);
            Assert.Equal(SelectiveSegmentFit.RefusalOf(PostPeralteCommitFixture.FitOf(after, Catalog).Entries.Single().Result, severalFondos: false),
                finding.Text);
            Assert.Null(review.NoticeText()); // un bloqueo no es un aviso

            Assert.Empty(Review(WithPeralte(3.0), WithPeralte(3.5)).Findings); // sigue cabiendo
            Assert.Empty(Review(WithPeralte(4.0), WithPeralte(4.5)).Findings); // ya no cabia: es historico
        }

        /// <summary>CD-L03-85: 10.5 in no es un largo de desviador. El dibujo usa el respaldo, pero el valor juzgado es el guardado.</summary>
        [Theory]
        [InlineData(10.5, true, true)]
        [InlineData(18.0, true, false)]
        [InlineData(10.5, false, false)]
        public void UNA_FILA_DE_FAMILIA_SE_JUZGA_POR_SU_VALOR_CRUDO(double guardado, bool judged, bool blocks)
        {
            var fila = SelectiveLinkedFamilyFixture.Longitud;
            var candidate = State(WithDesviador(Rack(), guardado), judged ? new[] { fila.PropertyId } : null);

            var findings = SelectiveChangeReview.Of(null, candidate, SelectiveLinkedFamilyFixture.Context(fila)).Findings
                .Where(finding => finding.Rule == SelectiveChangeRule.Domain).ToList();

            Assert.Equal(blocks ? 1 : 0, findings.Count);
            Assert.All(findings, finding =>
            {
                Assert.Equal(SelectiveChangeSeverity.Block, finding.Severity);
                Assert.EndsWith(LinkedPropertyDomains.Requirement(LinkedPropertyDomain.EvenIntegerAbove8), finding.Text);
            });
        }

        [Theory]
        [InlineData(true, true, true)]    // juzgado, aunque el anterior ya lo tuviera
        [InlineData(true, false, true)]   // juzgado, sin anterior
        [InlineData(false, true, false)]  // un literal heredado que nadie toco
        public void UN_JUZGADO_FUERA_DEL_DOMINIO_BLOQUEA_Y_UN_LITERAL_HEREDADO_NO(bool judged, bool withPrevious, bool blocks)
        {
            var judgedProperties = judged
                ? new[] { ProjectPropertyIds.SelectivePalletTolerance, ProjectPropertyIds.SelectiveVerticalClearance }
                : new[] { ProjectPropertyIds.SelectivePalletTolerance };

            var review = SelectiveChangeReview.Of(withPrevious ? State(Rack(vertical: -1.0)) : null, State(Rack(vertical: -1.0), judgedProperties), Context);

            if (!blocks)
            {
                Assert.Empty(review.Findings);
                return;
            }

            var finding = Assert.Single(review.Findings); // la horizontal, sana, tambien se juzga y no da nada
            Assert.Equal(SelectiveChangeRule.Domain, finding.Rule);
            Assert.Equal(SelectiveChangeSeverity.Block, finding.Severity);
            Assert.Equal("Holgura vertical", finding.Place);
            Assert.Equal("Holgura vertical: " + LinkedPropertyDomains.Requirement(LinkedPropertyDomain.NonNegative), finding.Text);
        }

        // ---- Lo que solo avisa ----

        /// <summary>La cabecera del Poste 2 antes y despues, con la holgura vertical de cada lado.</summary>
        [Theory]
        [InlineData(132.0, 4.0, 132.0, 5.0, false, Distintas + "F1, Poste 2 (132 in; resuelto 144 in)" + NoCoinciden)]    // nueva informativa
        [InlineData(132.0, 4.0, 132.0, 18.0, false, Bajas + "F1, Poste 2 (132 in; nivel a 136.61 in)" + Sobresale)]       // nueva severa
        [InlineData(120.0, 4.0, 120.0, 12.0, true, Bajas + "F1, Poste 2 (120 in; nivel a 124.61 in)" + Sobresale)]        // informativa -> severa
        [InlineData(100.0, 4.0, 100.0, 12.0, true, Bajas + "F1, Poste 2 (100 in; nivel a 124.61 in)" + Sobresale)]        // severa, y falta mas
        [InlineData(100.0, 4.0, 99.7, 3.0, false, null)]    // igual: 0.3 in mas estan dentro de la tolerancia de la revision
        [InlineData(100.0, 12.0, 100.0, 4.0, false, null)]  // mejora
        [InlineData(132.0, 5.0, 132.0, 4.0, false, null)]   // desaparece
        public void LAS_ALTURAS_SOLO_AVISAN_DE_LO_NUEVO_O_PEOR(double height, double vertical, double newHeight, double newVertical,
            bool worse, string notice)
        {
            var review = Review(WithCabecera(Rack(vertical), 1, height), WithCabecera(Rack(newVertical), 1, newHeight));

            AssertNotice(review, SelectiveChangeRule.HeaderHeight, worse, notice, notice == null ? Array.Empty<string>() : new[] { "F1, Poste 2" });
        }

        [Theory]
        [InlineData("nuevo", false, "Poste A", 32.0)]
        [InlineData("agravado", true, "P1", 32.0)]
        [InlineData("igual", false, null, 0.0)]
        [InlineData("mejor", false, null, 0.0)]
        [InlineData("otro poste con la misma falta", false, null, 0.0)]
        public void EL_CLARO_ES_UNO_POR_RACK_Y_CAMBIAR_DE_POSTE_SIN_FALTAR_MAS_NO_AVISA(string change, bool worse, string post, double clear)
        {
            // El claro mas corto: 46 in con 18 de holgura vertical, 38 con 10, 32 con 4 y tambien con 3. En el ultimo caso, los mismos 74 in
            // en P1 y en P2, entre niveles distintos: su resta en coma flotante no da lo mismo, y eso no es faltar mas.
            var (previous, candidate) = change switch
            {
                "nuevo" => (WithDesviador(Rack(18.0), 40.0), WithDesviador(Rack(4.0), 40.0)),
                "agravado" => (WithDesviador(Rack(10.0), 40.0), WithDesviador(Rack(4.0), 40.0)),
                "igual" => (WithDesviador(Rack(4.0), 40.0), WithDesviador(Rack(3.0), 40.0)),
                "mejor" => (WithDesviador(Rack(4.0), 40.0), WithDesviador(Rack(10.0), 40.0)),
                _ => (WithDesviador(Tall(), 80.0, (0, 6), (0, 7)), WithDesviador(Tall(), 80.0, (1, 5), (1, 6))),
            };

            // Solo el primer caso trae el nombre del poste; sin el, «P» y su numero.
            var names = change == "nuevo" ? new Dictionary<int, string> { [0] = "Poste A" } : null;
            var review = SelectiveChangeReview.Of(State(previous), State(candidate, posts: names), Context);

            var notice = post == null
                ? null
                : $"Nota: el claro mínimo entre niveles con desviador es de {clear} in en {post}, menor que la longitud de 40 in. Prueba {clear} in o menos, o quita ese nivel en la tabla.";
            AssertNotice(review, SelectiveChangeRule.DeflectorClearance, worse, notice, post == null ? Array.Empty<string>() : new[] { post });
        }

        /// <summary>Parrillas de 95 in: con 4 de holgura horizontal no caben en el F1 (92 in) y si en el F2 (100 in); con 2, en ninguno.</summary>
        [Theory]
        [InlineData(4.0, 2.0, "No cabe ninguna parrilla en F2 · larguero 1, F2 · larguero 2: ahí no se dibuja ninguna.")] // solo las nuevas
        [InlineData(4.0, 3.5, null)] // las mismas
        [InlineData(2.0, 4.0, null)] // mejora
        public void LAS_PARRILLAS_AVISAN_DE_LA_CELDA_QUE_NO_ESTABA(double horizontal, double newHorizontal, string notice)
        {
            SelectivePalletDesign Decks(double tolerance)
            {
                var design = Rack(horizontal: tolerance, levels: 2);
                foreach (var cell in design.Bays[1].Levels) cell.Pallet.Frente = 44.0;
                return WithParrilla(design, 95.0);
            }

            var review = Review(Decks(horizontal), Decks(newHorizontal));

            AssertNotice(review, SelectiveChangeRule.EmptyParrilla, worse: false, notice,
                notice == null ? Array.Empty<string>() : new[] { "F2 · larguero 1", "F2 · larguero 2" });
        }

        // ---- El conjunto ----

        [Fact]
        public void SIN_ANTERIOR_SOLO_SE_JUZGA_EL_DOMINIO()
        {
            SelectivePalletDesign Broken(double tolerance, double height, double longitud, double deck)
            {
                var design = WithParrilla(WithDesviador(WithCabecera(Rack(horizontal: tolerance), 1, height), longitud), deck);
                design.Bays[0].Segments.Add(new SelectiveSegment { Length = 80.0, Loaded = true });
                design.Bays[0].Segments.Add(new SelectiveSegment { Loaded = true });
                return design;
            }

            var candidate = State(Broken(-1.0, 100.0, 40.0, 95.0), new[] { ProjectPropertyIds.SelectivePalletTolerance });

            var alone = SelectiveChangeReview.Of(null, candidate, Context);
            Assert.Equal(new[] { SelectiveChangeRule.Domain }, alone.Findings.Select(finding => finding.Rule));
            Assert.Null(alone.NoticeText());

            // Control: con un anterior sano, el mismo candidato da las cinco reglas.
            var compared = SelectiveChangeReview.Of(State(Broken(4.0, 132.0, 18.0, 0.0)), candidate, Context);
            Assert.Equal(Enum.GetValues<SelectiveChangeRule>(), compared.Findings.Select(finding => finding.Rule).Distinct());
        }

        [Fact]
        public void EL_AVISO_ES_UN_TEXTO_POR_RACK_CON_LAS_SEVERAS_PRIMERO_Y_SEIS_LUGARES()
        {
            var (previous, candidate) = EverythingWorse();

            var review = Review(previous, candidate);

            // Los hallazgos estan todos; el corte a seis lugares es del texto.
            Assert.Equal(new[] { 9, 1, 24 }, review.Findings.GroupBy(finding => finding.Rule).Select(group => group.Count()));
            Assert.Equal(new[] { "F1, Poste 1", "F1, Poste 2", "F1, Poste 3", "F1, Poste 4", "F1, Poste 5", "F1, Poste 8", "F1, Poste 9" },
                review.Findings.Where(finding => finding.Rule == SelectiveChangeRule.HeaderHeight).Select(finding => finding.Place).Take(7));
            Assert.Equal(
                Bajas + string.Join(", ", new[] { 1, 2, 3, 4, 5, 8 }.Select(post => $"F1, Poste {post} (120 in; nivel a 124.61 in)")) + " y 1 más" + Sobresale
                + " " + Distintas + "F1, Poste 6 (132 in; resuelto 156 in), F1, Poste 7 (132 in; resuelto 156 in)" + NoCoinciden
                + " Nota: el claro mínimo entre niveles con desviador es de 40 in en P1, menor que la longitud de 60 in. Prueba 40 in o menos, o quita ese nivel en la tabla."
                + " No cabe ninguna parrilla en F1 · larguero 1, F1 · larguero 2, F1 · larguero 3, F2 · larguero 1, F2 · larguero 2, F2 · larguero 3 y 18 más: ahí no se dibuja ninguna.",
                review.NoticeText());
        }

        [Fact]
        public void LOS_BLOQUEOS_SE_PIDEN_SOLOS()
        {
            var design = WithDesviador(WithPeralte(4.0), 200.0);
            design.VerticalClearance = -1.0;
            var (previous, candidate) = (State(WithPeralte(3.0)), State(design, new[] { ProjectPropertyIds.SelectiveVerticalClearance }));

            var review = SelectiveChangeReview.Of(previous, candidate, Context);
            Assert.Equal(new[] { SelectiveChangeRule.SplitFit, SelectiveChangeRule.Domain, SelectiveChangeRule.DeflectorClearance },
                review.Findings.Select(finding => finding.Rule));

            // El medio frente, como lo da la revision entera; ni el dominio ni el aviso.
            Assert.Equal(review.Findings.Take(1), SelectiveChangeReview.Blocks(previous, candidate, Context));
            Assert.Empty(SelectiveChangeReview.Blocks(null, candidate, Context)); // sin anterior no hay con que comparar
        }

        [Fact]
        public void LAS_ALTURAS_SE_PIDEN_SUELTAS()
        {
            var (before, after) = (Resolve(WithCabecera(Rack(4.0), 1, 132.0)), Resolve(WithCabecera(Rack(5.0), 1, 132.0)));

            Assert.Equal(Distintas + "F1, Poste 2 (132 in; resuelto 144 in)" + NoCoinciden, SelectiveChangeReview.HeightsNotice(before, after));
            Assert.Null(SelectiveChangeReview.HeightsNotice(after, before));
        }

        /// <summary>
        /// AR-L03-25: el mismo rack en los dos lados. Con los productos de antes, sin saliente de mensula ni elementos, no tiene ningun defecto;
        /// con los vigentes tiene tres. Medir los dos lados con unos mismos los daria por viejos.
        /// </summary>
        [Theory]
        [InlineData(true)]  // el anterior trae los suyos
        [InlineData(false)] // los trae el candidato
        public void CADA_LADO_SE_MIDE_CON_SUS_PRODUCTOS(bool ofPrevious)
        {
            var old = new RackCatalog { PostProfiles = Catalog.PostProfiles, BeamProfiles = Catalog.BeamProfiles };
            var side = State(WithParrilla(WithDesviador(WithPeralte(4.0), 200.0), 400.0));
            var (previous, candidate, context) = ofPrevious
                ? (side with { Products = old }, side, Context)
                : (side, side with { Products = Catalog }, SelectiveLinkedContext.Of(old));

            Assert.Equal(new[] { SelectiveChangeRule.SplitFit, SelectiveChangeRule.DeflectorClearance, SelectiveChangeRule.EmptyParrilla },
                SelectiveChangeReview.Of(previous, candidate, context).Findings.Select(finding => finding.Rule).Distinct());
            Assert.Single(SelectiveChangeReview.Blocks(previous, candidate, context));
        }

        [Fact]
        public void MEDIR_QUE_LANZA_DA_LA_FRASE_SIN_COMPROBAR()
        {
            string text = null;
            Assert.Null(Record.Exception(() => text = SelectiveChangeReview.Contained(() => throw new KeyNotFoundException("Al catalogo le falta una pieza."))));
            Assert.Equal(SelectiveChangeReview.UnverifiedText, text);

            Assert.Null(SelectiveChangeReview.Contained(() => null));
            Assert.Equal("Aviso", SelectiveChangeReview.Contained(() => "Aviso"));

            // Un bloqueo que no se puede medir no se calla: quien lo pide rechaza.
            var state = State(WithPeralte(3.0));
            Assert.Throws<ArgumentNullException>(() => SelectiveChangeReview.Blocks(state, state, SelectiveLinkedContext.WithoutProducts));
        }

        [Fact]
        public void REVISAR_NO_CAMBIA_NINGUNO_DE_LOS_DOS_LADOS()
        {
            var (previousDesign, candidateDesign) = EverythingWorse();
            var (previous, candidate) = (State(previousDesign), State(candidateDesign, new[] { ProjectPropertyIds.SelectiveVerticalClearance }));
            var before = (Json(previousDesign), Json(candidateDesign));

            SelectiveChangeReview.Of(previous, candidate, Context).NoticeText();

            Assert.Equal(before, (Json(previousDesign), Json(candidateDesign)));
        }

        [Fact]
        public void EL_VALIDADOR_NO_NOMBRA_EL_VEREDICTO_NI_TIENE_CONSTANTES_NUMERICAS()
        {
            var code = WorkspaceHostSource.Code("src/RackCad.Application/Systems/Selective/SelectiveChangeReview.cs");
            Assert.DoesNotContain("RackOutputDecision", code, StringComparison.Ordinal);
            Assert.DoesNotContain("RackOutputVerdict", code, StringComparison.Ordinal);

            // Los unicos numeros que puede tener son los de nombrar un frente: se numera desde 1, y el fondo se dice si hay mas de uno.
            var body = WorkspaceHostSource.BodyOf(code, @"internal sealed class SelectiveChangeReview\b");
            var criteria = Regex.Replace(Regex.Replace(body, "\"[^\"]*\"", string.Empty), @"\bkey\.(Front|Fondo) \+ 1\b|\bfondos > 1\b", string.Empty);
            Assert.DoesNotMatch(@"(?<!\w)\d", criteria);
        }

        // ---- Ayudas ----

        private static SelectiveRackSystem Resolve(SelectivePalletDesign design) => new SelectiveGeometryResolver().Resolve(design, Catalog);

        private static SelectiveChangeState State(SelectivePalletDesign design, PropertyId[] judged = null, IReadOnlyDictionary<int, string> posts = null)
            => new SelectiveChangeState(design, Resolve(design), judged, key => posts?.GetValueOrDefault(key));

        private static SelectiveChangeReview Review(SelectivePalletDesign previous, SelectivePalletDesign candidate)
            => SelectiveChangeReview.Of(State(previous), State(candidate), Context);

        private static string Json(SelectivePalletDesign design)
            => new SelectivePalletDesignStore().Serialize(SelectivePalletDesignDocument.From(design, "id", "Rack"));

        /// <summary>Un aviso por lugar, todos de <paramref name="rule"/>, y el texto del rack entero; sin <paramref name="notice"/>, nada.</summary>
        private static void AssertNotice(SelectiveChangeReview review, SelectiveChangeRule rule, bool worse, string notice, string[] places)
        {
            Assert.Equal(places, review.Findings.Select(finding => finding.Place));
            Assert.All(review.Findings, finding =>
            {
                Assert.Equal((rule, SelectiveChangeSeverity.Notice, worse), (finding.Rule, finding.Severity, finding.IsWorse));
                Assert.Null(finding.Split);
                Assert.False(string.IsNullOrWhiteSpace(finding.Text));
            });
            Assert.Equal(notice, review.NoticeText());
        }

        private static SelectivePalletDesign Rack(double vertical = 4.0, double horizontal = 4.0, int fronts = 2, int levels = 3, double alto = 44.0)
        {
            var design = new SelectivePalletDesign
            {
                PostId = TestCatalogIds.Profiles.Posts.Standard,
                PostPeralte = 3.0,
                PalletTolerance = horizontal,
                VerticalClearance = vertical,
                FloorBeamRise = 4.0,
                PalletDepth = 48.0,
            };
            for (var front = 0; front < fronts; front++)
            {
                var bay = new SelectiveBayDesign { FloorBeam = true };
                for (var level = 0; level < levels; level++)
                {
                    bay.Levels.Add(new SelectiveCell
                    {
                        Pallet = new Tarima { Frente = 40.0, Alto = alto },
                        PalletCount = 2,
                        BeamId = TestCatalogIds.Profiles.Beams.SelectiveThreeRivet,
                        BeamPeralte = 4.0,
                    });
                }

                design.Bays.Add(bay);
            }

            return design;
        }

        /// <summary>Un frente de ocho niveles iguales: sus desviadores, desde el segundo, quedan a 74 in uno de otro.</summary>
        private static SelectivePalletDesign Tall() => Rack(vertical: 10.0, fronts: 1, levels: 8, alto: 60.0);

        private static SelectivePalletDesign WithPeralte(double peralte)
        {
            var design = PostPeralteCommitFixture.SplitDesign(Catalog);
            design.PostPeralte = peralte;
            return design;
        }

        /// <summary>Una personalizada en ese poste del fondo 1. Su profundidad no es la del fondo, para ver si alguien se la impone.</summary>
        private static SelectivePalletDesign WithCabecera(SelectivePalletDesign design, int post, double height)
        {
            while (design.PostCabeceras.Count <= post) design.PostCabeceras.Add(null);
            design.PostCabeceras[post] = new RackFrameConfigurationFactory(Catalog).Build(
                RackFrameTemplateCatalog.FindStandardOrDefault(), design.PostId, height, 36.0);
            return design;
        }

        /// <summary>Desviadores de esa longitud en todas las celdas (poste, nivel), o solo en las de <paramref name="only"/>.</summary>
        private static SelectivePalletDesign WithDesviador(SelectivePalletDesign design, double longitud, params (int Post, int Level)[] only)
        {
            var selection = new SelectiveSafetySelection
            {
                ElementId = TestCatalogIds.Safety.Deviators.A3,
                Quantity = 1,
                Side = SafetySide.Both,
                DesviadorLongitud = longitud,
                DesviadorPrimerNivelAltura = 18.0,
            };
            for (var post = 0; only.Length > 0 && post <= design.Bays.Count; post++)
            {
                for (var level = 0; level < design.Bays[0].Levels.Count; level++)
                {
                    if (!only.Contains((post, level))) selection.DesviadorOffCells.Add(new SelectiveGridCell { Frente = post, Level = level });
                }
            }

            design.SafetySelections.Add(selection);
            return design;
        }

        private static SelectivePalletDesign WithParrilla(SelectivePalletDesign design, double frente)
        {
            design.SafetySelections.Add(new SelectiveSafetySelection { ElementId = TestCatalogIds.Safety.Decks.Generic, Quantity = 1, ParrillaFrente = frente });
            return design;
        }

        /// <summary>
        /// Ocho frentes que de un lado estan bien o casi y del otro empeoran en todo: siete cabeceras bajas, dos distintas, el claro y las
        /// veinticuatro celdas de parrilla.
        /// </summary>
        private static (SelectivePalletDesign Previous, SelectivePalletDesign Candidate) EverythingWorse()
        {
            SelectivePalletDesign Side(double vertical, double longitud, double deck)
            {
                var design = Rack(vertical, fronts: 8);
                for (var post = 0; post <= 8; post++) WithCabecera(design, post, post == 5 || post == 6 ? 132.0 : 120.0);
                return WithParrilla(WithDesviador(design, longitud), deck);
            }

            return (Side(4.0, 18.0, 0.0), Side(12.0, 60.0, 95.0));
        }
    }
}
