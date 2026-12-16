using System;
using System.Collections.Generic;
using System.Linq;
using RackCad.Application.Catalogs;
using RackCad.Application.Persistence;
using RackCad.Application.ProjectVariables;
using RackCad.Application.Systems.Dynamic;
using RackCad.Application.Systems.Selective;
using RackCad.Application.VentanaRackCad;
using RackCad.Domain.Systems.Dynamic;
using RackCad.Domain.Systems.Selective;
using Xunit;

namespace RackCad.Tests
{
    /// <summary>I-74 Lote 16 (ADR-0064, decisiones 5 y 9 del Owner): la seguridad de un Dinámico gobernada por variables.</summary>
    public sealed class DynamicSafetyLinkTests
    {
        private static readonly string X = VariableId.New().Value;

        private static RackCatalog Catalog => DynamicLinkedPropertyTests.WiderCatalog;

        private static ProjectVariablesReadResult Side(string text) => Registry(LinkedChoiceTests.ChoiceJson(X, "LADO", VariableType.ChoiceSide, text));

        private static ProjectVariablesReadResult Length(double value) => Registry(G9ContractTestSupport.Literal(X, "DEF", value));

        private static ProjectVariablesReadResult YesNo(bool value) => Registry(LinkedYesNoTests.YesNoJson(X, "LLEVA", value));

        private static ProjectVariablesReadResult Registry(string json) => ProjectVariablesReadResult.Readable(G9ContractTestSupport.Registry(json));

        private static DynamicRackDesign Linked(string token, double value, Action<DynamicDraftEditor> before = null)
        {
            var draft = DynamicLinkedPropertyTests.Draft(catalog: Catalog);
            before?.Invoke(draft);
            DynamicLinkedPropertyTests.Link(draft, X, value, token);
            return draft.Design;
        }

        private static double Code(string side) => ChoiceCodes.Of(side);

        private static SelectiveSafetySelection Family(DynamicRackDesign design, string type) => RackCadSafetyEdit.Selected(design.SafetySelections, Catalog, type);

        private static IReadOnlyList<DynamicPostSafetyRow> Posts(DynamicRackDesign design)
            => DynamicPostSafetySummary.Build(new DynamicRackSystemResolver(Catalog).Resolve(design).System, Catalog);

        // ------------------------------------------------------------------ los lados

        [Fact]
        public void TheSidesAreOneListWithTheAutomaticOne()
        {
            Assert.Equal(new[] { "Automático", "Ninguno", "Izquierda o salida", "Derecha, entrada o posterior", "Ambos lados" },
                SelectiveChoiceOffers.Options(VariableType.ChoiceSide, null).Select(option => option.Label));
            foreach (var side in new SafetySide?[] { null, SafetySide.None, SafetySide.Left, SafetySide.Right, SafetySide.Both })
                Assert.Equal(side, SafetySides.Of(ChoiceCodes.TextOf(SafetySides.Code(side))));
            Assert.Equal("Ninguno", LinkedPropertyDomains.Text(LinkedPropertyDomain.Choice, Code("SideNone"))); // and not the «Ninguna» of «Cotas»
            Assert.Equal("Ninguna", LinkedPropertyDomains.Text(LinkedPropertyDomain.Choice, Code("None")));
            Assert.Null(SelectiveChoiceOffers.NotAnOption(VariableType.ChoiceSide, null, "SideLeft"));
            Assert.NotNull(SelectiveChoiceOffers.NotAnOption(VariableType.ChoiceSide, null, "SideOther"));
        }

        [Theory]
        [InlineData("dynamic.safety.botaLado", "SideBoth", "SideAuto", "el lado general no puede ser «Automático»")]
        [InlineData("dynamic.safetyPost.lateralLado@1", "SideLeft", "SideAuto", "la regla de los extremos es de todos los postes a la vez")]
        [InlineData("dynamic.safety.desviadorLado", "SideBoth", "SideAuto", "el desviador no tiene lado «Automático»")]
        [InlineData("dynamic.safety.desviadorLado", "SideBoth", "SideNone", "apaga sus niveles")]
        public void ASideItsFieldDoesNotHaveRefusesTheRack(string token, string now, string given, string reason)
        {
            var design = Linked(token, Code(now));
            var resolution = DynamicEffectiveDesign.Resolve(design, Side(given), Catalog);
            Assert.False(resolution.IsSuccess);
            Assert.Contains(reason, resolution.Error);
            Assert.StartsWith(SelectiveLinkedPropertyLabels.Title(PropertyId.Parse(token)), resolution.Error);
        }

        /// <summary>«Automático» en un poste es el lado general: el poste lo sigue aunque después cambie.</summary>
        [Fact]
        public void AutomaticInAPostIsTheGeneralSide()
        {
            var design = Linked("dynamic.safetyPost.botaLado@2", Code("SideLeft"));
            Assert.Equal(1, Posts(design)[1].Boots);
            var resolution = DynamicEffectiveDesign.Resolve(design, Side("SideAuto"), Catalog);
            Assert.True(resolution.IsSuccess, resolution.Error);
            Assert.Null(RackCadSafetyEdit.BootOwn(Family(resolution.Design, SelectiveSafetyDefaults.BotaType), 1));
            Assert.Equal(2, Posts(resolution.Design)[1].Boots);
            Assert.Equal(0, Posts(DynamicEffectiveDesign.Resolve(design, Side("SideNone"), Catalog).Design)[1].Boots);
        }

        /// <summary>Vincular un poste del lateral escribe antes la regla de los extremos, como a mano: los demás postes no cambian.</summary>
        [Fact]
        public void AVariableInOnePostOfTheLateralKeepsTheOthers()
        {
            var plain = DynamicLinkedPropertyTests.Draft(catalog: Catalog).Design;
            var design = Linked("dynamic.safetyPost.lateralLado@2", Code("SideBoth"));
            Assert.Equal(new[] { Posts(plain)[0].SideGuards, Posts(plain)[2].SideGuards }, new[] { Posts(design)[0].SideGuards, Posts(design)[2].SideGuards });
            Assert.True(Posts(design)[1].SideGuards > 0);
            Assert.Equal(0, Posts(plain)[1].SideGuards);
        }

        // ------------------------------------------------------------------ las familias

        /// <summary>Una variante de otra familia quitaría la pieza del rack: se rechaza antes de ponerla, y la pieza sigue.</summary>
        [Fact]
        public void AVariantOfAnotherFamilyIsRefused()
        {
            var botas = SelectiveChoiceOffers.Options(VariableType.ChoiceBotaVariant, Catalog);
            var design = Linked("dynamic.safety.botaVariante", ChoiceCodes.Of(botas[0].Text));
            ProjectVariablesReadResult Variant(string text) => Registry(LinkedChoiceTests.ChoiceJson(X, "BOTA", VariableType.ChoiceBotaVariant, text));

            var other = DynamicEffectiveDesign.Resolve(design, Variant("GUIA_ENTRADA"), Catalog);
            Assert.False(other.IsSuccess);
            Assert.Contains("no es una variante de bota del catálogo", other.Error);
            var next = DynamicEffectiveDesign.Resolve(design, Variant(botas[1].Text), Catalog);
            Assert.True(next.IsSuccess, next.Error);
            Assert.Equal(botas[1].Text, Family(next.Design, SelectiveSafetyDefaults.BotaType).ElementId);
            Assert.Equal(Posts(design).Select(post => post.Boots), Posts(next.Design).Select(post => post.Boots));
        }

        [Fact]
        public void APieceThatLeavesTakesItsLinks()
        {
            var draft = DynamicLinkedPropertyTests.Draft(catalog: Catalog);
            DynamicLinkedPropertyTests.Link(draft, X, 24.0, "dynamic.safety.desviadorLongitud");
            DynamicLinkedPropertyTests.Link(draft, X, 1.0, "dynamic.safetyPostLevel.desviador@1.1", "dynamic.cell.guia@1.1");
            var safety = draft.CopySafety().ToList();
            RackCadSafetyEdit.Remove(safety, Catalog, SelectiveSafetyDefaults.DesviadorType);
            draft.ReplaceSafety(safety);
            Assert.True(draft.Recompose(), draft.LastError);
            Assert.Equal(new[] { "dynamic.cell.guia@1.1" }, draft.Design.ValueLinks.Keys);
            Assert.Null(draft.ValueOf(DynamicSafetyProperties.DesviadorLength));
        }

        [Fact]
        public void ALinkOfAPieceTheRackDoesNotHaveIsSaid()
        {
            var design = Linked("dynamic.safety.desviadorLongitud", 24.0);
            design.SafetySelections.Remove(Family(design, SelectiveSafetyDefaults.DesviadorType));
            var resolution = DynamicEffectiveDesign.Resolve(design, Length(24.0), Catalog);
            Assert.False(resolution.IsSuccess);
            Assert.Contains("el rack no tiene desviadores", resolution.Error);
        }

        [Fact]
        public void ByHandALinkedSideIsNotChanged()
        {
            var draft = DynamicLinkedPropertyTests.Draft(catalog: Catalog);
            DynamicLinkedPropertyTests.Link(draft, X, Code("SideLeft"), "dynamic.safety.botaLado");
            var safety = draft.CopySafety().ToList();
            RackCadSafetyEdit.SetBootGeneral(RackCadSafetyEdit.Selected(safety, Catalog, SelectiveSafetyDefaults.BotaType), SafetySide.Both);
            draft.ReplaceSafety(safety);
            Assert.False(draft.Recompose());
            Assert.Equal("Lado general de las botas: lo gobierna la variable de proyecto «V». Para cambiarlo, cambia la variable o desvincúlalo.", draft.LastError);
        }

        // ------------------------------------------------------------------ el desviador y la defensa

        /// <summary>Un desviador de antes (su último poste leía la columna del anterior) pasa a leerse por poste conservando lo que dibuja.</summary>
        [Fact]
        public void AnOlderDesviadorKeepsWhatItDrawsWhenItIsLinked()
        {
            void Older(DynamicDraftEditor draft)
            {
                var desviador = RackCadSafetyEdit.Selected(draft.SafetySelections, Catalog, SelectiveSafetyDefaults.DesviadorType);
                desviador.Desviador.CellsByPost = false;
                desviador.DesviadorOffCells.Add(new SelectiveGridCell { Frente = 1, Level = 0 }); // the second post, and the last one that read it
                Assert.True(draft.Recompose(), draft.LastError);
            }

            int[] Drawn(DynamicRackDesign design) => Posts(design).Select(post => post.DeflectorsAtExit + post.DeflectorsAtEntrance).ToArray();
            var older = DynamicLinkedPropertyTests.Draft(catalog: Catalog);
            Older(older);
            Assert.True(DynamicLinkedProperties.TryGet(PropertyId.Parse("dynamic.safetyPostLevel.desviador@3.1"), out var last));
            Assert.Equal(VariableTypes.No, last.ReadDraft(older));

            var design = Linked("dynamic.safety.desviadorLongitud", 18.0, Older);
            Assert.Equal(Drawn(older.Design), Drawn(design));
            var on = DynamicEffectiveDesign.Resolve(Linked("dynamic.safetyPostLevel.desviador@3.1", 0.0, Older), YesNo(true), Catalog);
            Assert.True(on.IsSuccess, on.Error);
            Assert.Equal(new[] { Drawn(design)[0], Drawn(design)[1] }, Drawn(on.Design).Take(2)); // only the last one changes
            Assert.True(Drawn(on.Design)[2] > Drawn(design)[2]);
        }

        [Theory]
        [InlineData(0.0, false, 0.0)] // 0 = no defense at that end
        [InlineData(30.0, true, 30.0)]
        public void ADefenseTakesItsLengthAndZeroTakesItAway(double given, bool on, double length)
        {
            var design = Linked("dynamic.safetyPost.defensaSalida@2", 24.0);
            var resolution = DynamicEffectiveDesign.Resolve(design, Length(given), Catalog);
            Assert.True(resolution.IsSuccess, resolution.Error);
            var state = RackCadSafetyEdit.DefenseAt(Family(resolution.Design, SelectiveSafetyDefaults.DefensaType), 1, RackCadDefenseEnd.Exit, 3);
            Assert.Equal((on, length), (state.On, state.Resolved));
            Assert.True(RackCadSafetyEdit.DefenseAt(Family(resolution.Design, SelectiveSafetyDefaults.DefensaType), 1, RackCadDefenseEnd.Entrance, 3).IsAutomatic);
        }

        [Fact]
        public void UnlinkedTheDefenseIsAutomaticAgain()
        {
            var draft = DynamicLinkedPropertyTests.Draft(catalog: Catalog);
            DynamicLinkedPropertyTests.Link(draft, X, 30.0, "dynamic.safetyPost.defensaSalida@2");
            draft.Unlink(new[] { PropertyId.Parse("dynamic.safetyPost.defensaSalida@2") });
            Assert.True(draft.Recompose(), draft.LastError);
            Assert.True(RackCadSafetyEdit.DefenseAt(Family(draft.Design, SelectiveSafetyDefaults.DefensaType), 1, RackCadDefenseEnd.Exit, 3).IsAutomatic);
        }

        // ------------------------------------------------------------------ con los frentes

        /// <summary>Los postes salen con sus frentes, y los niveles de un poste duermen con su frente en blanco sin perder su vínculo.</summary>
        [Fact]
        public void ThePostsFollowTheFronts()
        {
            var draft = DynamicLinkedPropertyTests.Draft(catalog: Catalog);
            DynamicLinkedPropertyTests.Link(draft, X, 1.0, "dynamic.safetyPostLevel.desviador@3.3", "dynamic.safetyPostLevel.desviador@1.1");
            draft.Matrix.Fronts[1].IsActive = false;
            Assert.True(draft.Recompose(), draft.LastError);
            Assert.Equal(2, draft.Design.ValueLinks.Count);
            draft.Matrix.Fronts[1].IsActive = true;
            draft.PutFrontCount(1);
            Assert.True(draft.Recompose(), draft.LastError);
            Assert.Equal(new[] { "dynamic.safetyPostLevel.desviador@1.1" }, draft.Design.ValueLinks.Keys);
            Assert.Equal("Desviador de P1 · N1", SelectiveLinkedPropertyLabels.Title(PropertyId.Parse("dynamic.safetyPostLevel.desviador@1.1")));
        }
    }
}
