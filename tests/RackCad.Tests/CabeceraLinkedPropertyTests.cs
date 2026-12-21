using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Text.Json;
using RackCad.Application.Catalogs;
using RackCad.Application.Persistence;
using RackCad.Application.ProjectVariables;
using RackCad.Application.RackFrames;
using RackCad.Application.Systems.Dynamic;
using RackCad.Application.Systems.Selective;
using RackCad.Application.VentanaRackCad;
using RackCad.Application.Workspace;
using RackCad.Domain.RackFrames;
using Xunit;
using static RackCad.Tests.PostPeralteCommitFixture;

namespace RackCad.Tests
{
    /// <summary>
    /// I-74 Lote 20 (ADR-0064): los campos de una cabecera suelta gobernados por variables. Lo que da cada variable, lo que la cabecera no admite, que
    /// una variable no borra lo hecho a mano, la estructural, el rack dentro del dibujo y la biblioteca.
    /// </summary>
    public class CabeceraLinkedPropertyTests
    {
        private const string N = Y;
        private const string RackA = G9ContractTestSupport.RackA;
        private const string RackB = G9ContractTestSupport.RackB;

        private static readonly RackCatalog Catalog = TwoOfEach();
        private static readonly string OtherPost = Catalog.PostProfiles[1].Id;
        private static readonly string OtherPlate = Catalog.BasePlates[1].Id;

        // Una copia del catalogo con un segundo poste y una segunda placa base: el de los demas no se toca.
        private static RackCatalog TwoOfEach()
        {
            var catalog = (RackCatalog)typeof(object).GetMethod("MemberwiseClone", BindingFlags.Instance | BindingFlags.NonPublic)!
                .Invoke(JsonRackCatalogProvider.FromBaseDirectory().Load(), null)!;
            static List<T> Two<T>(IEnumerable<T> entries)
                where T : CatalogEntryBase
            {
                var list = entries.Take(1).ToList();
                var copy = JsonSerializer.Deserialize<T>(JsonSerializer.Serialize(list[0]))!;
                copy.Id = list[0].Id.Trim() + "_B";
                list.Add(copy);
                return list;
            }

            catalog.PostProfiles = Two(catalog.PostProfiles);
            catalog.BasePlates = Two(catalog.BasePlates);
            return catalog;
        }

        internal static RackFrameConfiguration Formed(double height = 132.0)
        {
            var built = new RackFrameConfigurationFactory(Catalog).Build(RackFrameTemplateCatalog.FindStandardOrDefault(), Catalog.PostProfiles[0].Id, height, 42.0);
            built.Name = "Cabecera A";
            return built;
        }

        private static RackFrameConfiguration Structural()
        {
            var template = StructuralHeaderTemplateProvider.FromBaseDirectory().Load()[0];
            Assert.True(new RackFrameConfigurationFactory(Catalog).TryBuildStructural(template, 132.0, 42.0, out var built, out var reason), reason);
            built.Name = "Cabecera A";
            return built;
        }

        private static CabeceraDraftEditor Draft(RackFrameConfiguration cabecera = null)
            => new CabeceraDraftEditor(cabecera ?? Formed(), Catalog, HeaderTemplateLibrary.Shipped(), null);

        private static LinkedPropertyEditState To(string variable)
        {
            Assert.True(VariableId.TryParse(variable, out var id));
            return LinkedPropertyEditState.Reference(1.0, id);
        }

        /// <summary>Lo que hace la ventana: pregunta si el campo admite el vinculo y, si lo admite, lo pone; null, o por que no.</summary>
        private static string TryLink(CabeceraDraftEditor draft, string variable, double value, PropertyId property)
            => draft.RefusalOf(new[] { property }, To(variable), value) ?? Put(draft, property, To(variable), value);

        private static string Put(CabeceraDraftEditor draft, PropertyId property, LinkedPropertyEditState state, double value)
        {
            var edit = draft.Change(() =>
            {
                draft.SetSource(new[] { property }, state, value, "V");
                return CabeceraEdit.Done();
            });
            return edit.Applied ? null : edit.Error;
        }

        private static CabeceraDraftEditor Link(CabeceraDraftEditor draft, string variable, double value, PropertyId property)
        {
            Assert.Null(TryLink(draft, variable, value, property));
            Assert.True(draft.IsLinked(property));
            return draft;
        }

        private static ProjectVariablesDocument Lengths(double x) => G9ContractTestSupport.Registry(G9ContractTestSupport.Literal(X, "V", x));

        private static ProjectVariablesDocument Choice(VariableType type, string text) => G9ContractTestSupport.Registry(LinkedChoiceTests.ChoiceJson(X, "V", type, text));

        private static ProjectVariablesDocument Numbers(double x) => G9ContractTestSupport.Registry(LinkedNumberTests.NumberJson(X, "V", x));

        private static EffectiveDesignResult<RackFrameConfiguration> Resolve(RackFrameConfiguration cabecera, ProjectVariablesDocument register)
            => CabeceraEffectiveDesign.Resolve(cabecera, ProjectVariablesReadResult.Readable(register), Catalog);

        /// <summary>El diseño como lo escribe el dibujo.</summary>
        private static string Json(RackFrameConfiguration cabecera) => new RackProjectStore().Serialize(RackProject.ForSelective(cabecera));

        private static RackFrameConfiguration RoundTrip(RackFrameConfiguration cabecera) => LooseCabecera.Read(Json(cabecera)).Header;

        // ------------------------------------------------------------------ los campos

        [Fact]
        public void TheCatalogueHasTheFieldsOfTheEditor()
        {
            var rows = CabeceraLinkedProperties.Catalogue;
            Assert.Equal(new[]
            {
                "cabecera.type", "cabecera.template", "cabecera.post", "cabecera.height", "cabecera.depth", "cabecera.postPeralte", "cabecera.reinforced",
                "cabecera.reinforcementPost", "cabecera.reinforcementHeight", "cabecera.plate", "cabecera.platePeralte", "cabecera.celosiaStart",
                "cabecera.diagonalStart", "cabecera.diagonalEnd",
            }, rows.Select(row => row.PropertyId.Value));
            Assert.All(rows, row => Assert.Equal(row.Text.Title, SelectiveLinkedPropertyLabels.Title(row.PropertyId)));
            Assert.Equal(rows.Count, rows.Select(row => row.Text.Order).Distinct().Count());
            Assert.True(rows.Min(row => row.Text.Order) > CamaLinkedProperties.Catalogue.Max(row => row.Text.Order));
            Assert.Equal(new[] { "STD-3P", "COMPACT-2P", "TALL-4P", "EST-CPS3" }, CabeceraTemplateOptions.Options.Select(option => option.Text));
        }

        private static IReadOnlyList<(PropertyId Property, ProjectVariablesDocument Register, Func<RackFrameConfiguration, object> Read, object Given)> Cases() =>
            new (PropertyId, ProjectVariablesDocument, Func<RackFrameConfiguration, object>, object)[]
            {
                (CabeceraLinkedProperties.Type, Choice(VariableType.ChoiceHeaderType, "StructuralBolted"), c => c.Construction, FrameConstruction.StructuralBolted),
                (CabeceraLinkedProperties.Template, Choice(VariableType.ChoiceCabeceraTemplate, "COMPACT-2P"), c => c.StandardBaselineId, "TEMPLATE-COMPACT-2P"),
                (CabeceraLinkedProperties.Post, Choice(VariableType.ChoicePost, OtherPost), c => (c.LeftPost.PostCatalogId, c.RightPost.PostCatalogId), (OtherPost, OtherPost)),
                (CabeceraLinkedProperties.Height, Lengths(180.0), c => c.Horizontals.Max(h => h.Elevation) + 4.0, 180.0),
                (CabeceraLinkedProperties.Depth, Lengths(48.0), c => c.Depth, 48.0),
                (CabeceraLinkedProperties.PostPeralte, Lengths(3.5), c => c.PostPeralte, 3.5),
                (CabeceraLinkedProperties.Reinforced, G9ContractTestSupport.Registry(LinkedYesNoTests.YesNoJson(X, "V", true)),
                    c => (c.LeftPost.HasReinforcement, c.RightPost.HasReinforcement), (true, true)),
                (CabeceraLinkedProperties.ReinforcementPost, Choice(VariableType.ChoicePost, OtherPost),
                    c => (c.LeftPost.ReinforcementCatalogId, c.RightPost.ReinforcementCatalogId), (OtherPost, OtherPost)),
                (CabeceraLinkedProperties.ReinforcementHeight, Lengths(60.0), c => (c.LeftPost.ReinforcementHeight, c.RightPost.ReinforcementHeight), (60.0, 60.0)),
                (CabeceraLinkedProperties.Plate, Choice(VariableType.ChoiceBasePlate, OtherPlate), c => (c.LeftBasePlate.PlateCatalogId, c.RightBasePlate.PlateCatalogId), (OtherPlate, OtherPlate)),
                (CabeceraLinkedProperties.PlatePeralte, Lengths(5.5), c => (c.LeftBasePlate.PeralteOverride, c.RightBasePlate.PeralteOverride), ((double?)5.5, (double?)5.5)),
                (CabeceraLinkedProperties.CelosiaStart, Numbers(4.0), c => c.CelosiaStartTroquel, 4),
                (CabeceraLinkedProperties.DiagonalStart, Numbers(5.0), c => c.DiagonalStartOffsetTroqueles, 5),
                (CabeceraLinkedProperties.DiagonalEnd, Numbers(6.0), c => c.DiagonalEndOffsetTroqueles, 6),
            };

        [Fact]
        public void EveryFieldTakesWhatItsVariableGivesAndKeepsItInTheDrawing()
        {
            var cases = Cases();
            Assert.Equal(CabeceraLinkedProperties.All, cases.Select(item => item.Property));
            foreach (var (property, register, read, given) in cases)
            {
                // El vinculo se guarda con el numero de antes, y al leer el dibujo el campo toma lo que la variable da ahora.
                var cabecera = Formed();
                var before = read(cabecera);
                Assert.NotEqual(given, before);
                cabecera.ValueLinks[property.Value] = LinkTextOf(property);
                var stored = RoundTrip(cabecera);
                Assert.Equal(before, read(stored));
                Assert.Equal(cabecera.ValueLinks, stored.ValueLinks);

                var result = Resolve(stored, register);
                Assert.True(result.IsSuccess, property.Value + ": " + result.Error);
                Assert.True(result.Changed, property.Value);
                Assert.Equal(given, read(result.Design));
                Assert.Equal(cabecera.ValueLinks, result.Design.ValueLinks);
                Assert.Equal(before, read(stored)); // el leido no se toca
                Assert.Equal("Cabecera A", result.Design.Name);

                // Escrito y leido otra vez, con la misma variable no cambia nada.
                var again = Resolve(RoundTrip(result.Design), register);
                Assert.True(again.IsSuccess, property.Value + ": " + again.Error);
                Assert.False(again.Changed, property.Value);
            }
        }

        // El vinculo de un campo con X, escrito como lo escribe el borrador.
        internal static string LinkTextOf(PropertyId property, RackFrameConfiguration cabecera = null)
        {
            var draft = Draft(cabecera);
            var now = draft.ValueOf(property).GetValueOrDefault();
            if (property == CabeceraLinkedProperties.PostPeralte || property == CabeceraLinkedProperties.PlatePeralte) now = 3.0; // vacios
            if (property == CabeceraLinkedProperties.ReinforcementPost) now = ChoiceCodes.Of(Catalog.PostProfiles[0].Id); // sin refuerzo no tiene
            Assert.Null(Put(draft, property, To(X), now));
            return draft.Snapshot().ValueLinks[property.Value];
        }

        [Fact]
        public void WhatTheCabeceraDoesNotAdmitIsRefusedWithItsReason()
        {
            string Given(PropertyId property, ProjectVariablesDocument register)
            {
                var cabecera = Formed();
                cabecera.ValueLinks[property.Value] = LinkTextOf(property);
                var result = Resolve(cabecera, register);
                Assert.False(result.IsSuccess, property.Value);
                return result.Error;
            }

            Assert.Contains("mayor que cero", Given(CabeceraLinkedProperties.Height, Lengths(0.0)));
            Assert.Contains("mayor que cero", Given(CabeceraLinkedProperties.Depth, Lengths(0.0)));
            Assert.Contains("entero", Given(CabeceraLinkedProperties.CelosiaStart, Numbers(1.5)));
            Assert.Contains("no cabe la celosía", Given(CabeceraLinkedProperties.Height, Lengths(3.0)));
            Assert.Contains("no es uno de los postes formados", Given(CabeceraLinkedProperties.Post, Choice(VariableType.ChoicePost, StructuralHeaderFixtures.Post)));
            Assert.Contains("no es de una cabecera formada", Given(CabeceraLinkedProperties.Plate, Choice(VariableType.ChoiceBasePlate, StructuralHeaderFixtures.WeldedBasePlate)));
            Assert.Contains("es de una cabecera «Estructural atornillada»", Given(CabeceraLinkedProperties.Template, Choice(VariableType.ChoiceCabeceraTemplate, "EST-CPS3")));

            // Y lo que la ventana dice al escribirlo en el campo.
            Assert.Contains("«Plantilla de cabecera suelta»", TryLink(Draft(), X, ChoiceCodes.Of("MIA"), CabeceraLinkedProperties.Template));
            Assert.Contains("«Tipo de cabecera»", TryLink(Draft(), X, ChoiceCodes.Of("OTRO"), CabeceraLinkedProperties.Type));
        }

        /// <summary>Un cambio a mano que dejaria un campo vinculado con otro numero no se hace, y el borrador queda como estaba.</summary>
        [Fact]
        public void AChangeByHandDoesNotMoveALinkedField()
        {
            var draft = Link(Draft(), X, 180.0, CabeceraLinkedProperties.Height);
            var before = Json(draft.Snapshot());
            Assert.False(draft.Change(() => draft.SetHeight(150.0)).Applied);
            Assert.False(draft.Change(() => draft.SetElevation(draft.HorizontalCount - 1, 150.0)).Applied);
            Assert.Equal(before, Json(draft.Snapshot()));
            Assert.Equal(180.0, draft.Height);

            // Los dos postes son de un solo vinculo: uno solo no se cambia a mano.
            var post = Link(Draft(), X, 60.0, CabeceraLinkedProperties.ReinforcementHeight);
            Assert.False(post.Change(() => post.SetSideReinforcementHeight(new[] { PostSide.Left }, 10.0)).Applied);
            Assert.True(post.Change(() => post.SetDepth(50.0)).Applied);
            Assert.Equal((60.0, 50.0), (post.Configuration.LeftPost.ReinforcementHeight, post.Configuration.Depth));
        }

        // ------------------------------------------------------------------ lo hecho a mano

        /// <summary>El alto de una variable es la misma cabecera a ese alto: conserva lo hecho a mano, que regenerar desde la plantilla borraria.</summary>
        [Fact]
        public void AHeightOfAVariableKeepsWhatWasMadeByHand()
        {
            var draft = Draft();
            Assert.True(draft.SetPanelArrangement(new[] { 0 }, BracingPattern.XBracing).Applied);
            Assert.True(draft.SetSideReinforced(new[] { PostSide.Left }, true).Applied);
            var cabecera = draft.Snapshot();
            cabecera.ValueLinks[CabeceraLinkedProperties.Height.Value] = LinkTextOf(CabeceraLinkedProperties.Height);

            var result = Resolve(cabecera, Lengths(180.0));
            Assert.True(result.IsSuccess, result.Error);
            Assert.Equal(BracingPattern.XBracing, result.Design.BracingPanels[0].Arrangement);
            Assert.Equal((true, false), (result.Design.LeftPost.HasReinforcement, result.Design.RightPost.HasReinforcement));
            var after = Draft(result.Design);
            Assert.Equal(180.0, after.Height);
            Assert.Equal(new[] { CabeceraChangeCategory.Panels, CabeceraChangeCategory.Posts }, after.Changes().Select(change => change.Category).Distinct().OrderBy(c => c));
        }

        private static RackFrameConfiguration WithHeightOf(RackFrameConfiguration cabecera)
        {
            cabecera.ValueLinks[CabeceraLinkedProperties.Height.Value] = LinkTextOf(CabeceraLinkedProperties.Height);
            return cabecera;
        }

        /// <summary>La cabecera a ese alto, leida del dibujo cada vez.</summary>
        private static RackFrameConfiguration At(RackFrameConfiguration cabecera, double height)
        {
            var result = Resolve(RoundTrip(cabecera), Lengths(height));
            Assert.True(result.IsSuccess, height + ": " + result.Error);
            return result.Design;
        }

        /// <summary>Un alto que baja y vuelve a subir deja la misma cabecera: con uno tan corto que no queda un panel entero, las diagonales vuelven.</summary>
        [Fact]
        public void AHeightThatGoesDownAndUpAgainLeavesTheSameCabecera()
        {
            foreach (var (start, type) in new[] { (WithHeightOf(Formed()), FrameConstruction.Formed), (WithHeightOf(Structural()), FrameConstruction.StructuralBolted) })
            {
                var tested = 0;
                foreach (var template in type == FrameConstruction.Formed ? new[] { "STD-3P", "COMPACT-2P", "TALL-4P" } : new string[] { null })
                {
                    var draft = Draft(start);
                    if (template != null) Assert.True(draft.Change(() => draft.SetTemplate(template)).Applied);
                    var original = At(draft.Snapshot(), 132.0);
                    foreach (var other in Enumerable.Range(3, 60).Select(step => step * 4.0))
                    {
                        var moved = Resolve(RoundTrip(original), Lengths(other));
                        if (!moved.IsSuccess)
                        {
                            Assert.Contains("no cabe", moved.Error); // solo por el alto, nunca por algo a mano: no hay nada
                            continue;
                        }

                        tested++;
                        Assert.Empty(Draft(moved.Design).Changes());
                        Assert.Equal(Json(original), Json(At(moved.Design, 132.0)));
                        Assert.Equal(Json(At(original, 200.0)), Json(At(moved.Design, 200.0)));
                    }
                }

                Assert.True(tested >= 55, tested.ToString());
            }

            Assert.Contains(At(At(WithHeightOf(Formed()), 48.0), 132.0).BracingPanels, panel => panel.Arrangement != BracingPattern.NoBracing);
        }

        /// <summary>Lo hecho a mano que no cabe en otro alto no volveria con el alto: se rechaza, se dice que es, y la cabecera se queda como esta.</summary>
        [Fact]
        public void AHeightOfAVariableDoesNotEraseWhatWasMadeByHand()
        {
            (string Lost, double Start, double Other, Func<CabeceraDraftEditor, CabeceraEdit> Edit)[] cases =
            {
                ("P2", 132.0, 60.0, draft => draft.SetPanelArrangement(new[] { 1 }, BracingPattern.XBracing)),
                ("P1", 132.0, 48.0, draft => draft.SetPanelArrangement(new[] { 0 }, BracingPattern.XBracing)),
                ("altura del refuerzo", 200.0, 90.0, draft => draft.SetSideReinforced(new[] { PostSide.Left }, true) is { Applied: true }
                    ? draft.SetSideReinforcementHeight(new[] { PostSide.Left }, 100.0) : CabeceraEdit.Refuse("sin refuerzo")),
            };
            foreach (var (lost, start, other, edit) in cases)
            {
                var draft = Draft(WithHeightOf(Formed(start)));
                Assert.True(draft.Change(() => edit(draft)).Applied);
                var cabecera = draft.Snapshot();
                var before = Json(cabecera);
                var result = Resolve(cabecera, Lengths(other));
                Assert.False(result.IsSuccess, lost);
                Assert.Contains("Alto: en " + CabeceraDraftEditor.Inches(other) + " se perdería lo que esta cabecera tiene hecho a mano", result.Error);
                Assert.Contains(lost, result.Error);
                Assert.Equal(before, Json(cabecera));

                // En el campo de su editor, lo mismo.
                Assert.Contains("hecho a mano", TryLink(draft, X, other, CabeceraLinkedProperties.Height));
                Assert.Equal((start, before), (draft.Height, Json(draft.Snapshot())));

                // Mas alta cabe todo, y al volver es la de antes.
                Assert.Equal(before, Json(At(At(cabecera, start + 72.0), start)));
            }

            // Los paneles iguales no son algo que se pierda: la regla los vuelve a dar.
            var every = Draft(WithHeightOf(Formed()));
            Assert.True(every.Change(() => every.SetPanelArrangement(new[] { 0, 1 }, BracingPattern.XBracing)).Applied);
            Assert.Equal(Json(every.Snapshot()), Json(At(At(every.Snapshot(), 60.0), 132.0)));

            // Lo que da otra variable tampoco: vuelve con ella.
            var both = Draft(WithHeightOf(Formed(200.0)));
            Assert.True(both.Change(() => both.SetSideReinforced(new[] { PostSide.Left, PostSide.Right }, true)).Applied);
            Link(both, N, 80.0, CabeceraLinkedProperties.ReinforcementHeight);
            var shorter = Resolve(both.Snapshot(), G9ContractTestSupport.Registry(G9ContractTestSupport.Literal(X, "V", 90.0), G9ContractTestSupport.Literal(N, "W", 80.0)));
            Assert.True(shorter.IsSuccess, shorter.Error);
            Assert.Equal((90.0, 80.0), (shorter.Design.Height, shorter.Design.LeftPost.ReinforcementHeight));
        }

        /// <summary>
        /// Los cierres se calculan en cada alto, asi que no son algo hecho a mano: un claro o un travesaño de abajo cambiado a mano no detiene el
        /// alto, y al volver es la misma cabecera, con los cierres donde la regla los pone (en una estructural, un claro de abajo se los lleva).
        /// </summary>
        [Fact]
        public void WhatIsByHandUnderTheClosingsDoesNotStopTheHeight()
        {
            (string Name, Func<CabeceraDraftEditor, CabeceraEdit> Edit)[] edits =
            {
                ("claro de P1", draft => draft.SetPanelClear(new[] { 0 }, 40.0)),
                ("claro de P2", draft => draft.SetPanelClear(new[] { 1 }, 40.0)),
                ("H2 dos pulgadas mas alto", draft => draft.SetElevation(1, draft.Configuration.Horizontals[1].Elevation + 2.0)),
            };
            foreach (var structural in new[] { false, true })
            {
                foreach (var (name, edit) in edits)
                {
                    var draft = Draft(structural ? Structural() : Formed());
                    Assert.True(draft.Change(() => edit(draft)).Applied, name);
                    if (draft.Height != 132.0) Assert.True(draft.Change(() => draft.SetHeight(132.0)).Applied, name); // en una formada, el claro sube el poste
                    var original = WithHeightOf(draft.Snapshot());
                    var below = original.Horizontals.Take(3).Select(h => h.Elevation).ToList();
                    var back = Json(At(At(original, 200.0), 132.0));
                    foreach (var other in new[] { 138.0, 144.0, 156.0, 180.0, 200.0, 244.0 })
                    {
                        var moved = At(original, other);
                        Assert.Equal(below, moved.Horizontals.Take(3).Select(h => h.Elevation));
                        Assert.Equal(back, Json(At(moved, 132.0)));
                        Assert.Equal(Json(At(original, 168.0)), Json(At(moved, 168.0)));
                    }

                    if (!structural) Assert.Equal(back, Json(original));
                }
            }
        }

        /// <summary>
        /// Todos los paneles enteros a otro claro: los cierres siguen siendo los del claro general, el alto se toma, los paneles que se añaden llevan
        /// ese claro y su celosia, y al volver queda la misma cabecera.
        /// </summary>
        [Theory]
        [InlineData(true, 144.0, 40.0)]
        [InlineData(true, 144.0, 36.0)]
        [InlineData(true, 144.0, 28.0)]
        [InlineData(true, 144.0, 24.0)]
        [InlineData(false, 136.0, 40.0)]
        [InlineData(false, 136.0, 30.0)]
        public void AnotherClearInEveryPanelDoesNotStopTheHeightNorItsCelosia(bool structural, double start, double clear)
        {
            var draft = Draft(structural ? Structural() : Formed(start));
            if (structural) Assert.True(draft.Change(() => draft.SetHeight(start)).Applied);
            var panels = draft.Configuration.BracingPanels.Select((panel, i) => (panel, i)).Where(p => p.panel.Arrangement != BracingPattern.NoBracing).Select(p => p.i).ToArray();
            Assert.True(panels.Length >= 2);
            Assert.True(draft.Change(() => draft.SetPanelClear(panels, clear)).Applied);
            var original = WithHeightOf(draft.Snapshot());
            var (own, taken) = (original.Height, 0);
            foreach (var other in Enumerable.Range(0, 17).Select(step => 192.0 + step * 6.0))
            {
                var moved = Resolve(RoundTrip(original), Lengths(other));
                Assert.True(moved.IsSuccess, other + ": " + moved.Error);
                taken++;
                Assert.Equal(original.Horizontals.Take(panels.Length + 1).Select(h => h.Elevation), moved.Design.Horizontals.Take(panels.Length + 1).Select(h => h.Elevation));
                var bare = moved.Design.BracingPanels.Where(panel => panel.Arrangement == BracingPattern.NoBracing).ToList();
                Assert.True(bare.Count <= 2 && bare.Sum(panel => panel.EndElevation - panel.StartElevation) < 44.0, other + ": " + bare.Count + " paneles sin celosia");
                var back = At(moved.Design, own);
                Assert.Equal(original.Horizontals.Take(panels.Length + 1).Select(h => h.Elevation), back.Horizontals.Take(panels.Length + 1).Select(h => h.Elevation));
                Assert.Equal(Json(back), Json(At(At(back, 240.0), own)));
            }

            Assert.Equal(17, taken);
        }

        /// <summary>Dos claros cambiados en sentidos opuestos: una de las cuentas se sale del poste, y no es el motivo de nada.</summary>
        [Fact]
        public void TwoClearsThatCancelOutDoNotStopTheHeight()
        {
            var draft = Draft(Structural());
            Assert.True(draft.Change(() => draft.SetHeight(152.0)).Applied);
            Assert.True(draft.Change(() => draft.SetPanelClear(new[] { 0 }, 24.0)).Applied);
            Assert.True(draft.Change(() => draft.SetPanelClear(new[] { 1 }, 60.0)).Applied);
            var moved = At(WithHeightOf(draft.Snapshot()), 156.0);
            Assert.Equal(new[] { 8.0, 32.0, 92.0 }, moved.Horizontals.Take(3).Select(h => h.Elevation));
        }

        /// <summary>La nota de un cierre que la regla ya no pone se iria con el: o se rehusa, o sigue en la cabecera y vuelve con su alto.</summary>
        [Fact]
        public void TheNoteOfAClosingIsNotLostWithoutSayingIt()
        {
            var (kept, refused) = (0, 0);
            foreach (var clear in Enumerable.Range(4, 13).Select(step => step * 4.0))
            {
                var draft = Draft(Structural());
                if (!draft.Change(() => draft.SetPanelClear(new[] { 0 }, clear)).Applied) continue;
                for (var i = 2; i < draft.HorizontalCount; i++)
                {
                    var noted = Draft(draft.Snapshot());
                    Assert.True(noted.Change(() => noted.SetHorizontalNotes(new[] { i }, "SOLDAR")).Applied);
                    var original = WithHeightOf(noted.Snapshot());
                    foreach (var other in new[] { 120.0, 134.0, 144.0, 200.0 })
                    {
                        var moved = Resolve(RoundTrip(original), Lengths(other));
                        if (!moved.IsSuccess)
                        {
                            refused++;
                            Assert.Contains("hecho a mano", moved.Error);
                            continue;
                        }

                        kept++;
                        Assert.Contains(moved.Design.Horizontals, h => h.Notes == "SOLDAR");
                        Assert.Contains(At(moved.Design, 132.0).Horizontals, h => h.Notes == "SOLDAR");
                    }
                }
            }

            Assert.True(kept > 50 && refused > 0, kept + " / " + refused);
        }

        /// <summary>Un cierre movido a mano si lo es: en otro alto la regla lo pondria donde ella dice, y se dice cual es.</summary>
        [Fact]
        public void AClosingMovedByHandStopsTheHeight()
        {
            foreach (var cabecera in new[] { Formed(), Structural() })
            {
                var draft = Draft(cabecera);
                var closing = draft.HorizontalCount - 2;
                Assert.True(draft.Change(() => draft.SetElevation(closing, draft.Configuration.Horizontals[closing].Elevation - 4.0)).Applied);
                var own = WithHeightOf(draft.Snapshot());
                foreach (var other in new[] { 60.0, 144.0, 200.0 })
                {
                    var result = Resolve(RoundTrip(own), Lengths(other));
                    Assert.False(result.IsSuccess, other.ToString());
                    Assert.Contains("hecho a mano («H" + (closing + 1) + ": ", result.Error);
                }
            }
        }

        /// <summary>El tipo, la plantilla y el alto cambian a la vez: cada uno espera al que le falta, y se toman los tres.</summary>
        [Fact]
        public void TheTypeTheTemplateAndTheHeightAreTakenTogether()
        {
            const string Third = G9ContractTestSupport.IdC;
            var cabecera = At(WithHeightOf(Formed()), 12.0);
            cabecera.ValueLinks[CabeceraLinkedProperties.Type.Value] = LinkTextOf(CabeceraLinkedProperties.Type).Replace(X, N, StringComparison.OrdinalIgnoreCase);
            cabecera.ValueLinks[CabeceraLinkedProperties.Template.Value] = LinkTextOf(CabeceraLinkedProperties.Template).Replace(X, Third, StringComparison.OrdinalIgnoreCase);
            EffectiveDesignResult<RackFrameConfiguration> Of(RackFrameConfiguration own, string type, string template, double height) => Resolve(RoundTrip(own), G9ContractTestSupport.Registry(
                G9ContractTestSupport.Literal(X, "V", height), LinkedChoiceTests.ChoiceJson(N, "T", VariableType.ChoiceHeaderType, type),
                LinkedChoiceTests.ChoiceJson(Third, "P", VariableType.ChoiceCabeceraTemplate, template)));

            var structural = Of(cabecera, "StructuralBolted", "EST-CPS3", 60.0);
            Assert.True(structural.IsSuccess, structural.Error);
            Assert.Equal((FrameConstruction.StructuralBolted, 60.0, 3), (structural.Design.Construction, structural.Design.Height, structural.Design.ValueLinks.Count));
            Assert.False(Of(structural.Design, "StructuralBolted", "EST-CPS3", 60.0).Changed);

            var formed = Of(structural.Design, "Formed", "COMPACT-2P", 96.0);
            Assert.True(formed.IsSuccess, formed.Error);
            Assert.Equal((FrameConstruction.Formed, 96.0, "COMPACT-2P"), (formed.Design.Construction, formed.Design.Height, Draft(formed.Design).TemplateId));
            Assert.Empty(Draft(formed.Design).Changes());
        }

        /// <summary>El tipo y el alto cambian a la vez: el tipo que no cabia en el alto de antes cabe en el de ahora.</summary>
        [Fact]
        public void ATypeThatDoesNotFitInTheHeightOfBeforeIsTakenInTheNewOne()
        {
            var cabecera = At(WithHeightOf(Formed()), 12.0);
            cabecera.ValueLinks[CabeceraLinkedProperties.Type.Value] = LinkTextOf(CabeceraLinkedProperties.Type).Replace(X, N, StringComparison.OrdinalIgnoreCase);
            ProjectVariablesDocument Both(double height) => G9ContractTestSupport.Registry(
                G9ContractTestSupport.Literal(X, "V", height), LinkedChoiceTests.ChoiceJson(N, "T", VariableType.ChoiceHeaderType, "StructuralBolted"));

            var taken = Resolve(RoundTrip(cabecera), Both(60.0));
            Assert.True(taken.IsSuccess, taken.Error);
            Assert.Equal((FrameConstruction.StructuralBolted, 60.0, 2), (taken.Design.Construction, taken.Design.Height, taken.Design.ValueLinks.Count));
            Assert.Empty(Draft(taken.Design).Changes());
            Assert.False(Resolve(RoundTrip(taken.Design), Both(60.0)).Changed);

            var refused = Resolve(RoundTrip(cabecera), Both(12.0));
            Assert.False(refused.IsSuccess);
            Assert.Contains("no cabe", refused.Error);
        }

        /// <summary>El peralte escrito a mano se iria con el poste del otro tipo: una variable no lo borra.</summary>
        [Fact]
        public void ATypeOfAVariableDoesNotEraseThePeralteOfThePost()
        {
            var cabecera = Formed();
            cabecera.PostPeralte = 4.0;
            cabecera.ValueLinks[CabeceraLinkedProperties.Type.Value] = LinkTextOf(CabeceraLinkedProperties.Type);
            var result = Resolve(cabecera, Choice(VariableType.ChoiceHeaderType, "StructuralBolted"));
            Assert.False(result.IsSuccess);
            Assert.Contains("«Peralte del poste: 4 in»", result.Error);

            cabecera.PostPeralte = 0.0;
            var structural = Resolve(cabecera, Choice(VariableType.ChoiceHeaderType, "StructuralBolted"));
            Assert.True(structural.IsSuccess, structural.Error);
            Assert.True(Resolve(structural.Design, Choice(VariableType.ChoiceHeaderType, "Formed")).IsSuccess);
        }

        /// <summary>Otra plantilla u otro tipo si vuelven a generar la cabecera: con cambios a mano se rechazan y se dice, y no se borra nada.</summary>
        [Fact]
        public void ATemplateOrATypeOfAVariableDoesNotEraseWhatWasMadeByHand()
        {
            foreach (var (property, register) in new[]
            {
                (CabeceraLinkedProperties.Template, Choice(VariableType.ChoiceCabeceraTemplate, "COMPACT-2P")),
                (CabeceraLinkedProperties.Type, Choice(VariableType.ChoiceHeaderType, "StructuralBolted")),
            })
            {
                var draft = Draft();
                Assert.True(draft.SetPanelArrangement(new[] { 0 }, BracingPattern.XBracing).Applied);
                var cabecera = draft.Snapshot();
                cabecera.ValueLinks[property.Value] = LinkTextOf(property);
                var result = Resolve(cabecera, register);
                Assert.False(result.IsSuccess);
                Assert.Contains("cambios hechos a mano", result.Error);
            }
        }

        /// <summary>Lo que da una variable no es un cambio a mano: no se anuncia como perdido, y otra plantilla lo vuelve a tomar.</summary>
        [Fact]
        public void WhatAVariableGivesIsNotAChangeByHand()
        {
            var draft = Link(Draft(), X, 60.0, CabeceraLinkedProperties.ReinforcementHeight);
            Assert.Empty(draft.Changes());
            Assert.True(draft.Change(() => draft.SetTemplate("COMPACT-2P")).Applied);
            Assert.Equal(("COMPACT-2P", 60.0, 60.0), (draft.TemplateId, draft.Configuration.LeftPost.ReinforcementHeight, draft.Configuration.RightPost.ReinforcementHeight));
            Assert.True(draft.IsLinked(CabeceraLinkedProperties.ReinforcementHeight));
            Assert.Single(draft.Snapshot().ValueLinks);

            Link(draft, N, ChoiceCodes.Of("TALL-4P"), CabeceraLinkedProperties.Template);
            Assert.Equal(("TALL-4P", 60.0), (draft.TemplateId, draft.Configuration.LeftPost.ReinforcementHeight));
            Assert.Empty(draft.Changes());
            Assert.True(draft.Change(() => draft.Restore(Enum.GetValues<CabeceraChangeCategory>())).Applied);
            Assert.Equal(60.0, draft.Configuration.LeftPost.ReinforcementHeight);
        }

        [Fact]
        public void ANumberWrittenByHandTakesTheVariableAwayAndDiscardGivesItBack()
        {
            var opened = Link(Draft(), X, 48.0, CabeceraLinkedProperties.Depth).Snapshot();
            var draft = Draft(opened);
            Assert.False(draft.IsDirty);
            Assert.True(draft.IsLinked(CabeceraLinkedProperties.Depth));
            Assert.Null(Put(draft, CabeceraLinkedProperties.Depth, LinkedPropertyEditState.Literal(40.0), 40.0));
            Assert.Empty(draft.Snapshot().ValueLinks);
            Assert.True(draft.IsDirty);
            draft.Discard();
            Assert.Equal((true, 48.0, false), (draft.IsLinked(CabeceraLinkedProperties.Depth), draft.Configuration.Depth, draft.IsDirty));
        }

        // ------------------------------------------------------------------ la estructural

        [Fact]
        public void AStructuralCabeceraTakesTheFieldsItHas()
        {
            foreach (var property in CabeceraLinkedProperties.All)
            {
                var only = new[]
                {
                    CabeceraLinkedProperties.Post, CabeceraLinkedProperties.PostPeralte, CabeceraLinkedProperties.ReinforcementPost, CabeceraLinkedProperties.PlatePeralte,
                    CabeceraLinkedProperties.CelosiaStart, CabeceraLinkedProperties.DiagonalStart, CabeceraLinkedProperties.DiagonalEnd,
                }.Contains(property);
                Assert.Equal(!only, CabeceraLinkedProperties.IsOf(FrameConstruction.StructuralBolted, property));
                Assert.True(CabeceraLinkedProperties.IsOf(FrameConstruction.Formed, property));
                if (only) Assert.Contains("la cabecera es estructural", TryLink(Draft(Structural()), X, 3.0, property));
            }

            var cabecera = Structural();
            cabecera.ValueLinks[CabeceraLinkedProperties.Height.Value] = LinkTextOf(CabeceraLinkedProperties.Height, cabecera);
            var stored = RoundTrip(cabecera);
            Assert.Equal(cabecera.ValueLinks, stored.ValueLinks);
            var result = Resolve(stored, Lengths(180.0));
            Assert.True(result.IsSuccess, result.Error);
            Assert.Equal(180.0, Draft(result.Design).Height);
            Assert.True(LooseCabecera.Resolve(result.Design, Catalog).IsResolved);
        }

        /// <summary>El tipo lo da una variable: la cabecera pasa a las piezas y al poste de ese tipo, y un vinculo que ese tipo no tiene lo impide.</summary>
        [Fact]
        public void ATypeOfAVariableBringsThePostOfThatType()
        {
            var cabecera = Formed();
            cabecera.ValueLinks[CabeceraLinkedProperties.Type.Value] = LinkTextOf(CabeceraLinkedProperties.Type);
            var register = Choice(VariableType.ChoiceHeaderType, "StructuralBolted");
            var result = Resolve(cabecera, register);
            Assert.True(result.IsSuccess, result.Error);
            Assert.Contains(result.Design.LeftPost.PostCatalogId, Catalog.StructuralPostProfiles.Select(post => post.Id));
            Assert.Equal((132.0, 42.0), (Draft(result.Design).Height, result.Design.Depth));

            cabecera.ValueLinks[CabeceraLinkedProperties.PostPeralte.Value] = LinkTextOf(CabeceraLinkedProperties.PostPeralte).Replace(X, N, StringComparison.OrdinalIgnoreCase);
            cabecera.PostPeralte = 3.0;
            var both = Resolve(cabecera, G9ContractTestSupport.Registry(LinkedChoiceTests.ChoiceJson(X, "V", VariableType.ChoiceHeaderType, "StructuralBolted"), G9ContractTestSupport.Literal(N, "W", 3.0)));
            Assert.False(both.IsSuccess);
            Assert.Contains("la cabecera es estructural", both.Error);
        }

        // ------------------------------------------------------------------ dentro del dibujo

        private static ProjectVariableScanEntry View(string json, string rack = RackA, string name = "Cabecera A")
            => ProjectVariableScanProjection.Project(rack.Substring(0, 4) + "-cab",
                new RackEmbedDocument { Kind = RackEmbedDocument.KindCabecera, Id = rack, Name = name, View = "LATERAL", Section = -1, Design = json }, 1);

        private static ProjectVariablesBatchResult Plan(ProjectVariablesDocument register, IReadOnlyList<ProjectVariableScanEntry> entries, IReadOnlyList<string> repairs,
            params ProjectVariableDraftRow[] rows)
            => ProjectVariablesBatch.Plan(ProjectVariablesReadResult.Readable(register), entries,
                new ProjectVariablesBatchRequest(rows, repairs ?? Array.Empty<string>()), SelectiveLinkedContext.Of(Catalog));

        private static string Errors(ProjectVariablesBatchResult result) => string.Join(" | ", result.Errors.Select(error => error.Text));

        private static RackFrameConfiguration Linked(double value = 42.0) => Link(Draft(), X, value, CabeceraLinkedProperties.Depth).Snapshot();

        [Fact]
        public void ChangingAValueRedrawsOnlyTheCabecerasThatReadIt()
        {
            var plain = View(Json(Formed()), RackB, "Cabecera B");
            Assert.True(plain.HoldsItsLinks);
            Assert.Null(plain.LinkedDesign);

            var entries = new List<ProjectVariableScanEntry> { View(Json(Linked())), plain };
            var result = Plan(Lengths(42.0), entries, null, new ProjectVariableDraftRow(X, false, "V", "50"));
            Assert.True(result.IsSuccess, Errors(result));
            Assert.Equal(new[] { RackA }, result.RedrawnRackIds);
            var rack = Assert.Single(result.Plan.LinkedMutations);
            Assert.Equal(("Cabecera A", 1), (rack.Name, rack.Destinations.Count));
            Assert.Equal((42.0, 50.0), (rack.Before.Cabecera.Depth, rack.Output.Cabecera.Depth));
            Assert.Equal(rack.Before.Cabecera.ValueLinks, rack.Output.Cabecera.ValueLinks);

            RegistryCommitPreparation Commit(RackFrameConfiguration now, double value = 42.0)
                => RegistryCommit.Prepare(result.Plan, ProjectVariablesReadResult.Readable(Lengths(value)), new[] { View(Json(now)), plain }, Catalog);
            Assert.True(Commit(Linked()).IsReady, Commit(Linked()).Error);
            var touched = Linked();
            touched.CelosiaStartTroquel = 7;
            Assert.True(Commit(touched).IsBlocked);
            Assert.True(Commit(Linked(), 97.0).IsBlocked);

            // Un valor que la cabecera no admite no se escribe, y se dice de cual es.
            Assert.Contains("Cabecera A", Errors(Plan(Lengths(42.0), entries, null, new ProjectVariableDraftRow(X, false, "V", "0"))));
        }

        [Theory]
        [InlineData("Formed", "StructuralBolted", VariableType.ChoiceHeaderType, "la cabecera pasa de «Formada» a «Estructural atornillada»")]
        [InlineData("STD-3P", "COMPACT-2P", VariableType.ChoiceCabeceraTemplate, "su plantilla pasa de «Estandar (3 paneles)» a «Compacta (2 paneles)»")]
        public void ANewTypeOrTemplateIsSaidBeforeItIsWritten(string before, string after, VariableType type, string notice)
        {
            var property = type == VariableType.ChoiceHeaderType ? CabeceraLinkedProperties.Type : CabeceraLinkedProperties.Template;
            var cabecera = Link(Draft(), X, ChoiceCodes.Of(before), property).Snapshot();
            var read = ProjectVariablesReadResult.Readable(Choice(type, before));
            var plan = VariablesDoorRules.PlanWrite(read, new[] { View(Json(cabecera)) }, null,
                new VariablesDoorWrite(1, new SessionId(7), VariablesDoorRules.RegistryFingerprint(read),
                    new ProjectVariablesBatchRequest(new[] { new ProjectVariableDraftRow(X, false, "V", after, Type: type) }, Array.Empty<string>()), null, null),
                SelectiveLinkedContext.Of(Catalog));
            Assert.True(plan.CanWrite, plan.Reason);
            Assert.Contains(notice, Assert.Single(plan.Notices).Text);
        }

        [Fact]
        public void UnlinkingAllAndRepairingKeepTheNumberOfTheCabecera()
        {
            var entries = new[] { View(Json(Linked())) };
            Assert.Contains("Cabecera A", Errors(Plan(Lengths(42.0), entries, null, new ProjectVariableDraftRow(X, false, "V", null, ProjectVariableDraftRemoval.Delete))));
            var result = Plan(Lengths(42.0), entries, null, new ProjectVariableDraftRow(X, false, "V", null, ProjectVariableDraftRemoval.UnlinkAllAndDelete));
            Assert.True(result.IsSuccess, Errors(result));
            var rack = Assert.Single(result.Plan.LinkedMutations);
            Assert.Equal((42.0, 0), (rack.Output.Cabecera.Depth, rack.Output.Cabecera.ValueLinks.Count));

            var register = G9ContractTestSupport.Registry(G9ContractTestSupport.Literal(N, "W", 3.0)); // «V» no esta en el dibujo
            var broken = Assert.Single(ProjectVariablesWorkspace.Build(ProjectVariablesReadResult.Readable(register), entries, SelectiveLinkedContext.Of(Catalog)).BrokenBindings);
            Assert.Equal(("Cabecera A", "cabecera.depth", 42.0), (broken.RackName, broken.PropertyId, broken.StoredLiteral));
            var repaired = Plan(register, entries, new[] { RackA });
            Assert.True(repaired.IsSuccess, Errors(repaired));
            Assert.Empty(Assert.Single(repaired.Plan.LinkedMutations).Output.Cabecera.ValueLinks);
        }

        [Fact]
        public void TheDoorTheBomAndTheClassicEditorKnowTheLinks()
        {
            var cabecera = Linked();
            Assert.Null(RackDoorRules.CabeceraWriteRefusal(cabecera, ProjectVariablesReadResult.Readable(Lengths(42.0)), Catalog));
            Assert.Null(RackDoorRules.CabeceraWriteRefusal(Formed(), null, Catalog));
            Assert.Contains("la profundidad de la cabecera cambió", RackDoorRules.CabeceraWriteRefusal(cabecera, ProjectVariablesReadResult.Readable(Lengths(43.0)), Catalog));
            Assert.Contains("no existe en este dibujo", RackDoorRules.CabeceraWriteRefusal(cabecera, ProjectVariablesReadResult.Absent(), Catalog));

            var missing = CabeceraEffectiveDesign.ResolveDocument(cabecera, null, Catalog);
            Assert.Equal((false, "cabecera.depth", X), (missing.IsSuccess, missing.FailedProperty, missing.FailedVariable));
            Assert.Equal(43.0, CabeceraEffectiveDesign.ResolveDocument(cabecera, Lengths(43.0), Catalog).Design.Depth);

            Assert.Contains("ventana RackCad", DynamicEffectiveDesign.ClassicEditNotice(Json(cabecera), RackEmbedDocument.KindCabecera));
            Assert.Null(DynamicEffectiveDesign.ClassicEditNotice(Json(Formed()), RackEmbedDocument.KindCabecera));

            var open = CabeceraDoorRules.AnswerForOpen(1, RackA, RackEmbedDocument.KindCabecera, "Cabecera A", Json(cabecera));
            Assert.True(open.Opens, open.Reason);
            Assert.Equal(cabecera.ValueLinks, open.Header().ValueLinks);
        }

        [Fact]
        public void AVersionThatDoesNotKnowTheLinksDoesNotReadTheCabeceraAndOneWithoutThemIsTheSameAsBefore()
        {
            foreach (var cabecera in new[] { Formed(), Structural() })
            {
                var plain = Json(cabecera);
                foreach (var word in new[] { "PropertyValues", "ValueLinks", "TemplateFormulas", "\"SchemaVersion\": \"4.0\"" }) Assert.DoesNotContain(word, plain);
                cabecera.ValueLinks[CabeceraLinkedProperties.Depth.Value] = LinkTextOf(CabeceraLinkedProperties.Depth, cabecera);
                var linked = Json(cabecera);
                Assert.Contains("\"PropertyValues\"", linked);
                Assert.Contains("\"SchemaVersion\": \"4.0\"", linked);
                Assert.True(View(linked.Replace("\"SchemaVersion\": \"4.0\"", "\"SchemaVersion\": \"5.0\"")).UnreadableLinks);
            }
        }

        /// <summary>La copia de los editores conserva los vinculos y no comparte su lista. Dentro de un rack, o en el archivo del configurador, no se escriben.</summary>
        [Fact]
        public void TheCloneOfTheEditorsKeepsTheLinks()
        {
            var cabecera = Linked();
            var copy = new RackFrameProjectStore().DeepCopy(cabecera);
            Assert.Equal(cabecera.ValueLinks, copy.ValueLinks);
            copy.ValueLinks.Clear();
            Assert.Single(cabecera.ValueLinks);

            Assert.Null(RackFrameProjectDocument.FromConfiguration(cabecera).PropertyValues);
            Assert.Single(RackFrameProjectDocument.FromLooseConfiguration(cabecera).PropertyValues);
        }

        // ------------------------------------------------------------------ la biblioteca

        /// <summary>Una estructural no se guarda en la biblioteca (ADR-0053): solo la formada.</summary>
        [Fact]
        public void AModelOfTheLibraryTakesTheVariablesOfTheDrawingWhereItOpens()
        {
            var draft = Link(Draft(), X, 180.0, CabeceraLinkedProperties.Height);
            Link(draft, N, 48.0, CabeceraLinkedProperties.Depth);
            ProjectVariablesReadResult Register(double x, double n) => ProjectVariablesReadResult.Readable(
                G9ContractTestSupport.Registry(G9ContractTestSupport.Literal(X, "V", x), G9ContractTestSupport.Literal(N, "N", n)));
            var options = LinkedPropertyOptions.ForCabecera(Register(180.0, 48.0), out var unreadable);
            Assert.Null(unreadable);
            Assert.Equal(CabeceraLinkedProperties.All.Count, options.Count);
            var capture = LinkedTemplateFormulas.Capture(draft, element => options[element]);
            Assert.Equal(new[] { "cabecera.depth", "cabecera.height" }, capture.Formulas.Keys.OrderBy(token => token, StringComparer.Ordinal));

            var path = Path.Combine(Path.GetTempPath(), "rackcad-l20c-" + Guid.NewGuid().ToString("N") + ".rackcad.json");
            try
            {
                // El archivo lleva los numeros y las formulas por nombre, no los vinculos: una version anterior lo abre con sus numeros.
                var store = new RackProjectStore();
                store.Save(RackProject.ForSelective(draft.Snapshot()).WithTemplateFormulas(capture.Formulas), path);
                var text = File.ReadAllText(path);
                Assert.DoesNotContain("PropertyValues", text);
                Assert.DoesNotContain("\"4.0\"", text);
                var project = store.Load(path);
                Assert.Empty(project.Header.ValueLinks);
                Assert.Equal(capture.Formulas, project.TemplateFormulas);
                Assert.Equal((180.0, 48.0), (Draft(project.Header).Height, project.Header.Depth));

                var plan = CabeceraTemplateFormulas.Plan(project.Header, project.TemplateFormulas, Register(156.0, 40.0), Catalog);
                Assert.Null(plan.Notice);
                Assert.Equal((156.0, 40.0, 2), (Draft(plan.Read.Design).Height, plan.Read.Design.Depth, plan.Read.Design.ValueLinks.Count));
                Assert.Equal(48.0, project.Header.Depth);

                var none = CabeceraTemplateFormulas.Plan(project.Header, project.TemplateFormulas, ProjectVariablesReadResult.Absent(), Catalog);
                Assert.Null(none.Read);
                Assert.NotNull(none.Notice);
                Assert.Null(CabeceraTemplateFormulas.Plan(project.Header, null, Register(156.0, 40.0), Catalog));
            }
            finally
            {
                File.Delete(path);
            }
        }
    }
}
