#nullable enable
using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows.Media;
using RackCad.Application.Catalogs;
using RackCad.Application.RackFrames;
using RackCad.Application.Systems.Shared;
using RackCad.Application.VentanaRackCad;
using RackCad.Domain.RackFrames;
using RackCad.UI.VentanaRackCad;
using Xunit;
using static RackCad.UI.Tests.SelectiveWindowFixtures;

namespace RackCad.UI.Tests
{
    /// <summary>
    /// I-72 (Proposal §5 and §5.1) — the header editor of the RackCad window with a STRUCTURAL BOLTED cabecera, on its
    /// view-model: the new fields appear only with the structural type and only in a cabecera of its own (INV-17); the
    /// elevation draws the diagonal with the rule of the structural, the one the resolver draws with (INV-06b); and the
    /// rules of the editor reach the screen — the type asks first, a refused operation says why, and a cabecera that
    /// does not resolve blocks «Actualizar» and «Insertar» with its reason (INV-24).
    /// </summary>
    public class StructuralCabeceraEditorUiTests
    {
        private const string PostChannel = "POSTE_CPS_3_X_5.21_TROQUEL_REDONDO";

        private static readonly string RisesLeft = Geometry.Parse("M100,100 L0,0").ToString();
        private static readonly string RisesRight = Geometry.Parse("M0,100 L100,0").ToString();

        private static RackCatalog Catalog => UiSupport.LoadCatalogSafe();

        private static IReadOnlyList<StructuralHeaderTemplate> Templates => StructuralHeaderTemplateProvider.FromBaseDirectory().Load();

        private static RackFrameConfiguration Structural(double height = 132.0)
        {
            Assert.True(new RackFrameConfigurationFactory(Catalog).TryBuildStructural(Templates[0], height, 42.0, out var built, out var reason), reason);
            built.Name = "Cabecera 1";
            return built;
        }

        private static RackFrameConfiguration Formed()
            => new RackFrameConfigurationFactory(Catalog).Build(RackFrameTemplateCatalog.FindStandardOrDefault(), PostId, 132.0, 42.0);

        private static CabeceraDraftEditor Draft(RackFrameConfiguration opened, CabeceraDraftContext? context = null, RackCatalog? catalog = null)
            => new CabeceraDraftEditor(opened, catalog ?? Catalog, RackFrameTemplateCatalog.All, context ?? CabeceraDraftContext.Standalone, Templates);

        private static CabeceraEditorViewModel Vm(RackFrameConfiguration opened, RackCatalog? catalog = null)
            => CabeceraEditorViewModel.Standalone(Draft(opened, catalog: catalog), "CAB-1", _ => { });

        private static string KeyOf(object item) => item switch
        {
            DynamicFieldItem field => field.Key,
            SelectiveChoiceItem choice => choice.Key,
            CabeceraCheckItem check => check.Key,
            _ => string.Empty,
        };

        private static string[] Keys(IEnumerable<object> items) => items.Select(KeyOf).ToArray();

        private static T Item<T>(IEnumerable<object> items, string key) where T : class
            => Assert.IsType<T>(items.Single(item => KeyOf(item) == key));

        private static IEnumerable<object> EveryField(CabeceraEditorViewModel vm)
            => vm.Essentials.Concat(vm.PanelFields).Concat(vm.ConnectionFields).Concat(vm.HorizontalFields)
                .Concat(vm.SideColumns.SelectMany(column => column.Fields)).Concat(vm.CelosiaFields);

        private static readonly string[] StructuralOnlyKeys = { "pFace", "hFace", "hUpper", "bothLPlate", "leftLPlate", "rightLPlate", "celStartIn" };

        private static RackCatalog WithoutRow(string piece, string point, string view)
        {
            var source = Catalog;
            return new RackCatalog
            {
                PostProfiles = source.PostProfiles,
                TrussProfiles = source.TrussProfiles,
                BasePlates = source.BasePlates,
                StructuralPostProfiles = source.StructuralPostProfiles,
                StructuralTrussProfiles = source.StructuralTrussProfiles,
                StructuralBasePlates = source.StructuralBasePlates,
                LatticePlates = source.LatticePlates,
                ConnectionPoints = source.ConnectionPoints,
                ConnectionLayout = source.ConnectionLayout
                    .Where(row => !(row.PieceId == piece && row.ConnectionPointId == point && row.View == view)).ToList(),
                Views = source.Views,
                Blocks = source.Blocks.ToList(),
                Defaults = source.Defaults
            };
        }

        private sealed class Host : ICabeceraEditorHost
        {
            public string HostName => "Selectivo 1";

            public string Title => "Cabecera del poste 1";

            public string CopyLabel => "Copiar a otros postes…";

            public IReadOnlyList<CabeceraCopyTarget> CopyTargets => Array.Empty<CabeceraCopyTarget>();

            public CabeceraHostAnswer Apply(RackFrameConfiguration cabecera, bool force) => CabeceraHostAnswer.Done("aplicada");

            public CabeceraHostAnswer Copy(RackFrameConfiguration cabecera, IReadOnlyList<CabeceraCopyTarget> targets, bool force) => CabeceraHostAnswer.Done("copiada");

            public void Back()
            {
            }
        }

        // ---- INV-17: where the new fields appear ----------------------------------------------------------------

        [Fact]
        public void AFormedCabeceraOfItsOwnOffersTheTypeAndNoneOfTheStructuralFields()
        {
            var vm = Vm(Formed());
            vm.SelectKind(panels: true, horizontals: true);

            Assert.Equal(new[] { "tipo", "tpl", "post", "alto", "depth", "peralte" }, Keys(vm.Essentials));
            Assert.Equal(nameof(FrameConstruction.Formed), Item<SelectiveChoiceItem>(vm.Essentials, "tipo").SelectedValue);
            Assert.Empty(Keys(EveryField(vm)).Intersect(StructuralOnlyKeys));
            Assert.Equal(new[] { "celStart", "celLow", "celHigh" }, Keys(vm.CelosiaFields));
            Assert.DoesNotContain(vm.Calculated, row => row.Label == "Placas M");
            Assert.All(vm.Rows, row => Assert.False(row.HasPlates));
            // Its lists are the ones of the formed catalog, as before.
            var catalog = Catalog;
            Assert.Equal(catalog.PostProfiles.Select(p => p.Id), Item<SelectiveChoiceItem>(vm.Essentials, "post").Options.Select(o => o.Value));
            Assert.Equal(RackFrameTemplateCatalog.All.Select(t => t.Id), Item<SelectiveChoiceItem>(vm.Essentials, "tpl").Options.Select(o => o.Value));
        }

        [Fact]
        public void InsideARackThereIsNoTypeAndNoStructuralField()
        {
            var inside = new CabeceraDraftContext(true, LockedDepth: 42.0, DepthOrigin: "El fondo del rack.");
            var vm = CabeceraEditorViewModel.Embedded(Draft(Formed(), inside), new Host(), wasCustom: false);
            vm.SelectKind(panels: true, horizontals: true);

            Assert.Equal(new[] { "tpl", "post", "alto", "depth", "peralte" }, Keys(vm.Essentials));
            Assert.Empty(Keys(EveryField(vm)).Intersect(StructuralOnlyKeys.Append("tipo")));
            Assert.DoesNotContain(vm.Calculated, row => row.Label == "Placas M");
            Assert.Equal(RackFrameTemplateCatalog.All.Select(t => t.Id), Item<SelectiveChoiceItem>(vm.Essentials, "tpl").Options.Select(o => o.Value));
        }

        [Fact]
        public void InsideAStructuralRackTheCabeceraIsStructuralAndTheTypeIsNotAField()
        {
            // I-72 A-8: a rack has ONE cabecera type, so the cabecera of a post is of the type of its rack.
            var inside = new CabeceraDraftContext(true, LockedDepth: 42.0, DepthOrigin: "El fondo del rack.",
                RackConstruction: FrameConstruction.StructuralBolted);
            var vm = CabeceraEditorViewModel.Embedded(Draft(Structural(), inside), new Host(), wasCustom: false);
            vm.SelectKind(panels: true, horizontals: true);

            Assert.Equal(new[] { "tpl", "post", "alto", "depth", "peralte" }, Keys(vm.Essentials));
            Assert.DoesNotContain("tipo", Keys(EveryField(vm)));
            Assert.Equal(Templates[0].Id, Item<SelectiveChoiceItem>(vm.Essentials, "tpl").SelectedValue);
        }

        [Fact]
        public void AStructuralCabeceraShowsItsFieldsInEveryTab()
        {
            var catalog = Catalog;
            var vm = Vm(Structural());
            vm.SelectKind(panels: true, horizontals: true);

            // «Cabecera»
            Assert.Equal(new[] { "tipo", "tpl", "post", "alto", "depth", "peralte" }, Keys(vm.Essentials));
            var template = Item<SelectiveChoiceItem>(vm.Essentials, "tpl");
            Assert.Equal(Templates[0].Id, template.SelectedValue);
            Assert.Equal("Estructural estándar", Assert.Single(template.Options).Label);
            Assert.Equal(nameof(FrameConstruction.StructuralBolted), Item<SelectiveChoiceItem>(vm.Essentials, "tipo").SelectedValue);
            Assert.DoesNotContain("CPS 3", vm.SubLine);
            Assert.DoesNotContain("CPS 3", vm.RestoreIntro);
            Assert.Contains("plantilla", vm.EssentialsNote);
            // The loose cabecera has the field of type, and its note names it (the cabecera of a rack: RackHeaderTypeSelectorUiTests).
            Assert.StartsWith("Cambiar el tipo, la plantilla o el alto regenera la cabecera.", vm.EssentialsNote);
            Assert.Contains(vm.Calculated, row => row.Label == "Lo que da la plantilla");
            Assert.Equal(catalog.StructuralPostProfiles.Select(p => p.Id), Item<SelectiveChoiceItem>(vm.Essentials, "post").Options.Select(o => o.Value));
            var peralte = Item<DynamicFieldItem>(vm.Essentials, "peralte");
            Assert.True(peralte.IsReadOnly);
            Assert.Equal("3", peralte.Text);
            Assert.Equal("10", vm.Calculated.Single(row => row.Label == "Placas M").Value);

            // «Alzado»
            Assert.Equal(new[] { "pArr", "pDir", "pProf", "pFace", "pClear" }, Keys(vm.PanelFields));
            Assert.Equal(new[] { nameof(BracingPattern.NoBracing), nameof(BracingPattern.SingleDiagonal) },
                Item<SelectiveChoiceItem>(vm.PanelFields, "pArr").Options.Select(o => o.Value));
            Assert.Equal(catalog.StructuralTrussProfiles.Select(p => p.Id), Item<SelectiveChoiceItem>(vm.PanelFields, "pProf").Options.Select(o => o.Value));
            Assert.Equal(new[] { "Lado A", "Lado B", "Ambos lados" }, Item<SelectiveChoiceItem>(vm.PanelFields, "pFace").Options.Select(o => o.Label));
            Assert.All(vm.ConnectionFields, field => Assert.True(Assert.IsType<SelectiveChoiceItem>(field).IsReadOnly));
            Assert.Equal(new[] { "hShift", "hProf", "hFace", "hUpper", "hQty", "hNotes" }, Keys(vm.HorizontalFields));
            Assert.Equal(new[] { "Ninguno", "Lado A", "Lado B", "Ambos lados" },
                Item<SelectiveChoiceItem>(vm.HorizontalFields, "hUpper").Options.Select(o => o.Label));
            var quantity = Item<DynamicFieldItem>(vm.HorizontalFields, "hQty");
            Assert.True(quantity.IsReadOnly);
            Assert.Equal("1", quantity.Text);

            // «Postes y placas»
            var side = vm.SideColumns.Single().Fields;
            Assert.Equal(new[] { "bothPost", "bothDesc", "bothRef", "bothRefT", "bothRefH", "bothPlate", "bothLPlate", "bothPlPer", "bothPlPt" }, Keys(side));
            Assert.Equal(catalog.StructuralPostProfiles.Select(p => p.Id), Item<SelectiveChoiceItem>(side, "bothPost").Options.Select(o => o.Value));
            Assert.Equal(catalog.StructuralPostProfiles.Select(p => p.Id), Item<SelectiveChoiceItem>(side, "bothRefT").Options.Select(o => o.Value));
            Assert.Equal(catalog.StructuralBasePlates.Select(p => p.Id), Item<SelectiveChoiceItem>(side, "bothPlate").Options.Select(o => o.Value));
            Assert.Equal(catalog.LatticePlates.Select(p => p.Id), Item<SelectiveChoiceItem>(side, "bothLPlate").Options.Select(o => o.Value));
            Assert.True(Item<DynamicFieldItem>(side, "bothPlPer").IsReadOnly);
            Assert.True(Item<SelectiveChoiceItem>(side, "bothPlPt").IsReadOnly);

            // «Avanzado»
            Assert.Equal(new[] { "celStartIn" }, Keys(vm.CelosiaFields));
            var start = Item<DynamicFieldItem>(vm.CelosiaFields, "celStartIn");
            Assert.Equal("8", start.Text);
            Assert.Equal("in", start.Unit);
            Assert.DoesNotContain(vm.FixedValues, row => row.Label.Contains("troquel", StringComparison.OrdinalIgnoreCase));
        }

        // ---- INV-06b: the elevation draws the diagonal with the rule of the structural ---------------------------

        [Fact]
        public void TheAlzadoDrawsTheDiagonalFromTheRightPostAndAlternatesAsTheResolverDoes()
        {
            var structural = Vm(Structural());
            var formed = Vm(Formed());

            string Drawn(CabeceraEditorViewModel vm, int panel) => vm.Rows.Single(row => row.IsPanel && row.Index == panel).Bracing.ToString();

            // «Auto»: the first panel of a structural starts at the RIGHT post (it rises to the left); a formed one rises to the right.
            Assert.Equal(RisesLeft, Drawn(structural, 0));
            Assert.Equal(RisesRight, Drawn(structural, 1));
            Assert.Equal(RisesRight, Drawn(formed, 0));
            Assert.Equal(RisesLeft, Drawn(formed, 1));

            // What the elevation draws is what the resolver draws: each diagonal leaves from the post the model says.
            var model = structural.Editor.Resolution().Model;
            Assert.NotNull(model);
            foreach (var panel in structural.Editor.Panels.Where(p => p.Arrangement == BracingPattern.SingleDiagonal))
            {
                var member = model.Members.Single(m => m.Kind == StructuralMemberKind.Diagonal && m.SourceId == panel.PanelId);
                var startsAtRight = member.Start.X > member.End.X;
                Assert.Equal(startsAtRight ? RisesLeft : RisesRight, Drawn(structural, panel.Number - 1));
            }

            // An explicit direction is respected.
            structural.ClickRow(isPanel: true, index: 0, ctrl: false, shift: false);
            Item<SelectiveChoiceItem>(structural.PanelFields, "pDir").SelectedValue = nameof(DiagonalDirection.UpRight);
            Assert.Equal(RisesRight, Drawn(structural, 0));
        }

        [Fact]
        public void EveryHorizontalOfTheAlzadoShowsItsLatticePlatesAndItsSide()
        {
            var vm = Vm(Structural());

            var horizontals = vm.Rows.Where(row => row.IsHorizontal).ToList();
            Assert.Equal(5, horizontals.Count);
            Assert.All(horizontals, row =>
            {
                Assert.True(row.HasPlates);
                Assert.Contains("placas M", row.Text);
                Assert.Contains("lado A", row.Text);
                Assert.Contains("placa M", row.AccessibleText);
            });
            Assert.All(vm.Rows.Where(row => row.IsPanel), row => Assert.False(row.HasPlates));
            Assert.Contains("lado B", vm.Rows.Single(row => row.IsPanel && row.Index == 0).Text);
        }

        // ---- INV-24: the rules of the editor reach the screen ----------------------------------------------------

        [Fact]
        public void ChangingTheTypeAsksFirstWhatIsLostAndThenRegeneratesWithThePiecesOfTheTemplate()
        {
            var vm = Vm(Formed());
            var type = Item<SelectiveChoiceItem>(vm.Essentials, "tipo");

            type.SelectedValue = nameof(FrameConstruction.StructuralBolted);

            // Nothing changed yet: the editor asks inline and lists what is lost.
            Assert.True(vm.IsRegenOpen, vm.Message);
            Assert.Contains("Estructural atornillada", vm.RegenText);
            Assert.NotEmpty(vm.RegenLosses);
            Assert.False(vm.Editor.IsStructural);

            vm.ConfirmRegen(regenerate: true);

            Assert.False(vm.IsRegenOpen);
            Assert.True(vm.Editor.IsStructural);
            Assert.Equal(132.0, vm.Editor.Height);
            Assert.Equal(42.0, vm.Editor.Configuration.Depth);
            Assert.Equal(PostChannel, vm.Editor.Side(PostSide.Left).PostCatalogId);
            Assert.Equal(nameof(FrameConstruction.StructuralBolted), Item<SelectiveChoiceItem>(vm.Essentials, "tipo").SelectedValue);
            Assert.Equal("10", vm.Calculated.Single(row => row.Label == "Placas M").Value);
            Assert.True(vm.IsDirty);
            Assert.False(vm.MessageIsError);
            Assert.Contains(Templates[0].Name, vm.SubLine);
            Assert.Contains(Templates[0].Name, vm.Message);

            const string fourInchPost = "POSTE_CPS_4_X_6.7_TROQUEL_REDONDO";
            Item<SelectiveChoiceItem>(vm.Essentials, "post").SelectedValue = fourInchPost;
            Assert.Equal(fourInchPost, vm.Editor.Side(PostSide.Left).PostCatalogId);
            Assert.Equal("4", Item<DynamicFieldItem>(vm.Essentials, "peralte").Text);
            Assert.Contains(Templates[0].Name, vm.SubLine);

            vm.SelectKind(panels: true, horizontals: true);
            Assert.Equal("CELOSIA_ANGULO_2_X_2_1_8", Item<SelectiveChoiceItem>(vm.HorizontalFields, "hProf").SelectedValue);
            Assert.Equal("CELOSIA_ANGULO_2_X_2_1_8", Item<SelectiveChoiceItem>(vm.PanelFields, "pProf").SelectedValue);
            Item<SelectiveChoiceItem>(vm.Essentials, "post").SelectedValue = PostChannel;
            Assert.Equal(Templates[0].HorizontalProfile, Item<SelectiveChoiceItem>(vm.HorizontalFields, "hProf").SelectedValue);
            Assert.Equal(Templates[0].DiagonalProfile, Item<SelectiveChoiceItem>(vm.PanelFields, "pProf").SelectedValue);
        }

        [Fact]
        public void CancellingTheChangeOfTypeLeavesTheCabeceraAsItWas()
        {
            var vm = Vm(Formed());
            var before = vm.Editor.Json;

            Item<SelectiveChoiceItem>(vm.Essentials, "tipo").SelectedValue = nameof(FrameConstruction.StructuralBolted);
            vm.ConfirmRegen(regenerate: false);

            Assert.Equal(before, vm.Editor.Json);
            Assert.False(vm.IsDirty);
            Assert.Equal(nameof(FrameConstruction.Formed), Item<SelectiveChoiceItem>(vm.Essentials, "tipo").SelectedValue);
        }

        [Fact]
        public void AnOperationTheRuleRefusesSaysWhyInItsFieldAndChangesNothing()
        {
            var vm = Vm(Structural());
            var before = vm.Editor.Json;

            // «Elevación» of the top horizontal: 128 + 5 in is over the 132 in of the post.
            vm.ClickRow(isPanel: false, index: 4, ctrl: false, shift: false);
            var elevation = Item<DynamicFieldItem>(vm.HorizontalFields, "hElev");
            elevation.Text = "128";
            elevation.Commit();
            Assert.Contains("tope", elevation.Error);

            // «Claro» under the height of the plate.
            vm.ClickRow(isPanel: true, index: 3, ctrl: false, shift: false);
            var clear = Item<DynamicFieldItem>(vm.PanelFields, "pClear");
            clear.Text = "4";
            clear.Commit();
            Assert.Contains("5 in", clear.Error);

            // «Agregar panel arriba»: 4 in is under the minimum (the plate), and 5 in would leave its plate over the top.
            vm.AddClear = "4";
            Assert.False(vm.CanAddPanel);
            Assert.Contains("5 in", vm.AddPanelNote);
            vm.AddClear = "5";
            Assert.True(vm.CanAddPanel);
            vm.AddPanel();
            Assert.True(vm.MessageIsError);
            Assert.Contains("tope", vm.Message);

            // «Duplicar arriba» of H4: 110 + 44 in.
            vm.ClickRow(isPanel: false, index: 3, ctrl: false, shift: false);
            vm.DuplicateHorizontal();
            Assert.True(vm.MessageIsError);
            Assert.Contains("tope", vm.Message);

            Assert.Equal(before, vm.Editor.Json);
            Assert.False(vm.IsDirty);
            Assert.Equal(132.0, vm.Editor.Height);
        }

        [Fact]
        public void TheHeightIsShownAsADatumAndNotAsTheTopHorizontalPlusTheRemate()
        {
            var vm = Vm(Structural());

            var height = Item<DynamicFieldItem>(vm.Essentials, "alto");
            Assert.Equal("132", height.Text);
            Assert.DoesNotContain("+ 4 in", height.Hint);
            Assert.DoesNotContain("remate", vm.Calculated.Single(row => row.Label == "Altura del poste").Hint);
            Assert.Contains("132 in de alto", vm.ElevationSummary);

            // Moving the top horizontal down leaves the height where it was.
            vm.ClickRow(isPanel: false, index: 4, ctrl: false, shift: false);
            Assert.DoesNotContain("+ 4 in", vm.TopNote);
            var elevation = Item<DynamicFieldItem>(vm.HorizontalFields, "hElev");
            elevation.Text = "120";
            elevation.Commit();
            Assert.Equal(string.Empty, elevation.Error);
            Assert.Equal("132", Item<DynamicFieldItem>(vm.Essentials, "alto").Text);
            Assert.Equal(132.0, vm.Editor.Height);
        }

        [Fact]
        public void LadoAndTheStartOfTheCelosiaAreWrittenFromTheirFields()
        {
            var vm = Vm(Structural());

            vm.ClickRow(isPanel: true, index: 0, ctrl: false, shift: false);
            Item<SelectiveChoiceItem>(vm.PanelFields, "pFace").SelectedValue = nameof(FrameSide.Both);
            Assert.Equal(FrameSide.Both, vm.Editor.Panels[0].MountingFace);
            Assert.Contains("ambos lados", vm.Rows.Single(row => row.IsPanel && row.Index == 0).Text);

            vm.ClickRow(isPanel: false, index: 1, ctrl: false, shift: false);
            Item<SelectiveChoiceItem>(vm.HorizontalFields, "hFace").SelectedValue = nameof(FrameSide.Back);
            Assert.Equal(FrameSide.Back, vm.Editor.Horizontals[1].MountingFace);
            Assert.Contains("H2: lado A → lado B", vm.Changes);

            var start = Item<DynamicFieldItem>(vm.CelosiaFields, "celStartIn");
            start.Text = "10";
            start.Commit();
            // It regenerates the elevations, so it asks first: the two sides just written would be lost.
            Assert.True(vm.IsRegenOpen, vm.Message);
            vm.ConfirmRegen(regenerate: true);
            Assert.Equal(new[] { 10.0, 54.0, 98.0, 112.0, 126.0 }, vm.Editor.Horizontals.Select(h => h.Elevation).ToArray());
            Assert.Equal("10", Item<DynamicFieldItem>(vm.CelosiaFields, "celStartIn").Text);
        }

        // ---- A-13: «Troquel de arriba» --------------------------------------------------------------------------

        [Fact]
        public void TroquelDeArribaIsOfferedUnderLadoAndWritesTheUpperTravesano()
        {
            var vm = Vm(Structural());
            vm.ClickRow(isPanel: false, index: 1, ctrl: false, shift: false);

            Assert.Equal(new[] { "hElev", "hProf", "hFace", "hUpper", "hQty", "hNotes" }, Keys(vm.HorizontalFields));
            var upper = Item<SelectiveChoiceItem>(vm.HorizontalFields, "hUpper");
            Assert.Equal("Troquel de arriba", upper.Label);
            Assert.False(upper.IsReadOnly);
            Assert.Equal(new[] { "Ninguno", "Lado A", "Lado B", "Ambos lados" }, upper.Options.Select(o => o.Label));
            Assert.Equal("Ninguno", upper.Options.Single(o => o.Value == upper.SelectedValue).Label);
            Assert.Contains("troqueles de arriba", upper.Hint);
            Assert.DoesNotContain("arriba", vm.Rows.Single(r => r.IsHorizontal && r.Index == 1).Text);

            upper.SelectedValue = nameof(FrameSide.Both);

            Assert.Equal(FrameSide.Both, vm.Editor.Horizontals[1].UpperMountingFace);
            // It is free of «Lado»: the travesaño of the lower holes stays on its side.
            Assert.Equal(FrameSide.Front, vm.Editor.Horizontals[1].MountingFace);
            Assert.Contains("H2: troquel de arriba ninguno → ambos lados", vm.Changes);
            var row = vm.Rows.Single(r => r.IsHorizontal && r.Index == 1);
            Assert.Contains("2 placas M · lado A · arriba ambos lados", row.Text);
            Assert.Contains("otro travesaño en el troquel de arriba, ambos lados", row.AccessibleText);
            Assert.All(vm.Rows.Where(r => r.IsHorizontal && r.Index != 1), r => Assert.DoesNotContain("arriba", r.Text));
            Assert.Equal(nameof(FrameSide.Both), Item<SelectiveChoiceItem>(vm.HorizontalFields, "hUpper").SelectedValue);
            // «Cantidad» stays fixed at 1 and says where the other travesaños are written.
            var quantity = Item<DynamicFieldItem>(vm.HorizontalFields, "hQty");
            Assert.True(quantity.IsReadOnly);
            Assert.Equal("1", quantity.Text);
            Assert.Contains("«Troquel de arriba»", quantity.Hint);

            // «Ninguno» takes it away.
            var again = Item<SelectiveChoiceItem>(vm.HorizontalFields, "hUpper");
            again.SelectedValue = again.Options[0].Value;
            Assert.Null(vm.Editor.Horizontals[1].UpperMountingFace);
            Assert.DoesNotContain(vm.Changes, line => line.Contains("troquel de arriba"));
            Assert.DoesNotContain("arriba", vm.Rows.Single(r => r.IsHorizontal && r.Index == 1).Text);
        }

        [Fact]
        public void WhileTheDrawingIsBeingWrittenTroquelDeArribaIsReadOnlyLikeLado()
        {
            var vm = Vm(Structural());
            vm.ClickRow(isPanel: false, index: 1, ctrl: false, shift: false);
            Assert.False(Item<SelectiveChoiceItem>(vm.HorizontalFields, "hUpper").IsReadOnly);
            Assert.Equal("Un travesaño por lado y por troquel usado de la placa M.", vm.Calculated.Single(row => row.Label == "Horizontales").Hint);

            vm.SetWriting(true);

            Assert.False(vm.CanEdit);
            Assert.True(Item<SelectiveChoiceItem>(vm.HorizontalFields, "hUpper").IsReadOnly);
            Assert.True(Item<SelectiveChoiceItem>(vm.HorizontalFields, "hFace").IsReadOnly);

            vm.SetWriting(false);

            Assert.False(Item<SelectiveChoiceItem>(vm.HorizontalFields, "hUpper").IsReadOnly);
        }

        [Fact]
        public void TroquelDeArribaOfSeveralHorizontalsVariesUntilOneIsChosenForAll()
        {
            var opened = Structural();
            opened.Horizontals[1].UpperMountingFace = FrameSide.Back;
            var vm = Vm(opened);
            // As it was opened: its row says it and it is a change against the standard.
            Assert.Contains("arriba lado B", vm.Rows.Single(r => r.IsHorizontal && r.Index == 1).Text);
            Assert.Contains("H2: troquel de arriba ninguno → lado B", vm.Changes);

            vm.ClickRow(isPanel: false, index: 1, ctrl: false, shift: false);
            vm.ClickRow(isPanel: false, index: 2, ctrl: true, shift: false);
            var upper = Item<SelectiveChoiceItem>(vm.HorizontalFields, "hUpper");
            Assert.Null(upper.SelectedValue);
            Assert.StartsWith("Varía", upper.Hint);

            upper.SelectedValue = nameof(FrameSide.Front);

            Assert.Equal(FrameSide.Front, vm.Editor.Horizontals[1].UpperMountingFace);
            Assert.Equal(FrameSide.Front, vm.Editor.Horizontals[2].UpperMountingFace);
            Assert.Null(vm.Editor.Horizontals[0].UpperMountingFace);
            Assert.Equal(nameof(FrameSide.Front), Item<SelectiveChoiceItem>(vm.HorizontalFields, "hUpper").SelectedValue);
        }

        [Fact]
        public void InsideAStructuralRackTheCabeceraOfAPostOffersTroquelDeArribaToo()
        {
            var inside = new CabeceraDraftContext(true, LockedDepth: 42.0, DepthOrigin: "El fondo del rack.",
                RackConstruction: FrameConstruction.StructuralBolted);
            var vm = CabeceraEditorViewModel.Embedded(Draft(Structural(), inside), new Host(), wasCustom: false);
            vm.ClickRow(isPanel: false, index: 0, ctrl: false, shift: false);

            Item<SelectiveChoiceItem>(vm.HorizontalFields, "hUpper").SelectedValue = nameof(FrameSide.Front);

            Assert.Equal(FrameSide.Front, vm.Editor.Horizontals[0].UpperMountingFace);
            Assert.Contains("arriba lado A", vm.Rows.Single(r => r.IsHorizontal && r.Index == 0).Text);
        }

        [Fact]
        public void TheViewShowsTroquelDeArribaAsAListOnlyInAStructuralCabecera() => StaTestRunner.Run(() =>
        {
            static System.Windows.Controls.ComboBox? UpperList(CabeceraEditorViewModel vm)
            {
                vm.ClickRow(isPanel: false, index: 1, ctrl: false, shift: false);
                var view = new CabeceraEditorView(vm);
                Lay(view);
                System.Windows.Controls.ComboBox? found = null;
                foreach (System.Windows.Controls.TabItem tab in view.Tabs.Items)
                {
                    view.Tabs.SelectedItem = tab;
                    Lay(view);
                    found ??= Descendants<System.Windows.Controls.ComboBox>(view)
                        .FirstOrDefault(combo => System.Windows.Automation.AutomationProperties.GetName(combo) == "Troquel de arriba");
                }

                return found;
            }

            var list = UpperList(Vm(Structural()));

            Assert.NotNull(list);
            Assert.True(list!.IsEnabled);
            Assert.Equal(new[] { "Ninguno", "Lado A", "Lado B", "Ambos lados" }, list.Items.Cast<SelectiveChoiceOption>().Select(option => option.Label));
            Assert.Null(UpperList(Vm(Formed())));
        });

        [Fact]
        public void ACabeceraThatDoesNotResolveBlocksActualizarAndInsertarWithItsReason()
        {
            var broken = WithoutRow(PostChannel, StructuralCabeceraIds.WebEndPoint, StructuralCabeceraResolver.LateralView);
            var written = 0;
            var vm = CabeceraEditorViewModel.Standalone(Draft(Structural(), catalog: broken), "CAB-1", _ => written++);
            vm.InsertViewsAction = (_, _) => written++;
            Item<DynamicFieldItem>(vm.Essentials, "depth").Text = "48";
            Item<DynamicFieldItem>(vm.Essentials, "depth").Commit();
            Assert.True(vm.IsDirty);

            Assert.NotEmpty(vm.Notices);
            Assert.Contains(vm.Notices, notice => notice.Contains("FIN_ALMA"));
            Assert.False(vm.CanUpdate);
            Assert.Contains("FIN_ALMA", vm.UpdateBlockedText);
            Assert.False(vm.CanInsertView);
            Assert.Contains("FIN_ALMA", vm.InsertViewBlockedText);
            vm.RequestWrite();
            Assert.Equal(0, written);
        }

        [Fact]
        public void ACabeceraThatResolvesIsWrittenAsAlways()
        {
            var written = 0;
            var vm = CabeceraEditorViewModel.Standalone(Draft(Structural()), "CAB-1", _ => written++);
            vm.InsertViewsAction = (_, _) => { };
            Item<DynamicFieldItem>(vm.Essentials, "depth").Text = "48";
            Item<DynamicFieldItem>(vm.Essentials, "depth").Commit();

            Assert.Empty(vm.Notices);
            Assert.True(vm.CanUpdate);
            Assert.Equal(string.Empty, vm.UpdateBlockedText);
            Assert.True(vm.CanInsertView);
            vm.RequestWrite();
            Assert.Equal(1, written);
            Assert.Equal(FrameConstruction.StructuralBolted, vm.Editor.Snapshot().Construction);
        }

        // ---- The view, with real WPF ------------------------------------------------------------------------------

        private static void Lay(System.Windows.FrameworkElement view, double width = 1300, double height = 900)
        {
            view.Measure(new System.Windows.Size(width, height));
            view.Arrange(new System.Windows.Rect(0, 0, width, height));
            view.UpdateLayout();
        }

        private static IEnumerable<T> Descendants<T>(System.Windows.DependencyObject root) where T : System.Windows.DependencyObject
        {
            var count = VisualTreeHelper.GetChildrenCount(root);
            for (var i = 0; i < count; i++)
            {
                var child = VisualTreeHelper.GetChild(root, i);
                if (child is T match) yield return match;
                foreach (var nested in Descendants<T>(child)) yield return nested;
            }
        }

        [Fact]
        public void TheViewDrawsTheLatticePlatesAndSaysTheRulesOfTheStructuralAndAFormedOneLooksAsBefore() => StaTestRunner.Run(() =>
        {
            var structural = new CabeceraEditorView(Vm(Structural()));
            var formed = new CabeceraEditorView(Vm(Formed()));
            Lay(structural);
            Lay(formed);

            static int Plates(CabeceraEditorView view) => Descendants<System.Windows.Controls.Border>(view.ElevationRows)
                .Count(border => (border.Name == "LeftPlate" || border.Name == "RightPlate") && border.Visibility == System.Windows.Visibility.Visible);

            // The alzado: a plate on each post of each of the five horizontals; none in a formed cabecera.
            Assert.Equal(10, Plates(structural));
            Assert.Equal(0, Plates(formed));
            Assert.Equal(System.Windows.Visibility.Visible, structural.PlateLegend.Visibility);
            Assert.Equal(System.Windows.Visibility.Collapsed, formed.PlateLegend.Visibility);

            // Every tab lays out with its fields, and the notes say the rule of each construction.
            foreach (var view in new[] { structural, formed })
            {
                foreach (System.Windows.Controls.TabItem tab in view.Tabs.Items)
                {
                    view.Tabs.SelectedItem = tab;
                    Lay(view);
                }
            }

            Assert.Contains("En pulgadas", structural.CelosiaNoteText.Text);
            Assert.Contains("bloqueados", structural.NoticesNoteText.Text);
            Assert.Equal("En troqueles, no en pulgadas. Cambiar el inicio no mueve las horizontales: si no coinciden, «Comprobación» lo dice.", formed.CelosiaNoteText.Text);
            Assert.Equal("Cambiar la plantilla o el alto regenera la cabecera; el poste, la profundidad y el peralte se escriben sin regenerar.", formed.EssentialsNoteText.Text);
            Assert.Equal("Todos los avisos a la vez. Un aviso no impide escribir; un valor no válido no llega al borrador y se queda en su campo con el motivo.", formed.NoticesNoteText.Text);
            Assert.Contains("se cambia en «Alzado»", formed.FixedNoteText.Text);
        });

        [Theory]
        [InlineData(false)]
        [InlineData(true)]
        public void TheViewPreviewsCancelsAndAppliesBothClearActions(bool structural) => StaTestRunner.Run(() =>
        {
            var vm = Vm(structural ? Structural() : Formed());
            var view = new CabeceraEditorView(vm);
            view.Tabs.SelectedItem = view.AlzadoTab;
            Lay(view);
            var before = vm.Editor.Json;
            vm.ClickRow(true, 0, false, false);

            view.GeneralClearBox.SetCurrentValue(System.Windows.Controls.TextBox.TextProperty, "50");
            view.GeneralClearBox.GetBindingExpression(System.Windows.Controls.TextBox.TextProperty)?.UpdateSource();
            view.GeneralClearButton.RaiseEvent(new System.Windows.RoutedEventArgs(System.Windows.Controls.Button.ClickEvent));
            Assert.True(vm.IsRegenOpen, vm.Message);
            Assert.Equal("Vista previa del recálculo", vm.RegenTitle);
            Assert.NotEmpty(vm.RegenLosses);
            Assert.Equal(before, vm.Editor.Json);
            view.RegenNoButton.RaiseEvent(new System.Windows.RoutedEventArgs(System.Windows.Controls.Button.ClickEvent));
            Assert.False(vm.IsRegenOpen);
            Assert.Equal(before, vm.Editor.Json);

            view.GeneralClearButton.RaiseEvent(new System.Windows.RoutedEventArgs(System.Windows.Controls.Button.ClickEvent));
            view.RegenYesButton.RaiseEvent(new System.Windows.RoutedEventArgs(System.Windows.Controls.Button.ClickEvent));
            Assert.Equal(50, vm.Editor.Configuration.PanelClear);
            Assert.Equal(132, vm.Editor.Height);

            view.PanelClearBox.SetCurrentValue(System.Windows.Controls.TextBox.TextProperty, "70");
            view.PanelClearBox.GetBindingExpression(System.Windows.Controls.TextBox.TextProperty)?.UpdateSource();
            view.PanelClearReflowButton.RaiseEvent(new System.Windows.RoutedEventArgs(System.Windows.Controls.Button.ClickEvent));
            Assert.True(vm.IsRegenOpen, vm.Message);
            Assert.Contains("P1 y los paneles superiores", vm.RegenText);
            Assert.Equal(50, vm.Editor.Panels[0].ClearHeight);
            view.RegenYesButton.RaiseEvent(new System.Windows.RoutedEventArgs(System.Windows.Controls.Button.ClickEvent));
            Assert.Equal(70, vm.Editor.Panels[0].ClearHeight);
            Assert.Equal(50, vm.Editor.Configuration.PanelClear);
            Assert.Equal(132, vm.Editor.Height);
        });


        [Fact]
        public void ANewStructuralCabeceraKeepsNoNameSoItTakesTheAutomaticOne()
        {
            // «Nuevo» › «Cabecera en esta ventana» opens the formed default with no name; the type is chosen in the editor.
            var opened = Formed();
            opened.Name = string.Empty;
            var vm = CabeceraEditorViewModel.ForNewRack(Draft(opened), "BORRADOR-1", _ => { });

            Item<SelectiveChoiceItem>(vm.Essentials, "tipo").SelectedValue = nameof(FrameConstruction.StructuralBolted);
            vm.ConfirmRegen(regenerate: true);

            Assert.True(vm.Editor.IsStructural);
            Assert.Equal(string.Empty, vm.Name);
            Assert.Equal(string.Empty, vm.Editor.Snapshot().Name);
            Assert.True(vm.IsNewRack);
        }
    }
}
