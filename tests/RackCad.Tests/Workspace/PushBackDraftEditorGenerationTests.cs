using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Text.Json;
using System.Text.Json.Serialization;
using RackCad.Application.Catalogs;
using RackCad.Application.Persistence;
using RackCad.Application.Systems.PushBack;
using RackCad.Application.Systems.PushBack.Draft;
using RackCad.Application.VentanaRackCad;
using RackCad.Domain.Systems.PushBack;
using Xunit;

namespace RackCad.Tests
{
    /// <summary>
    /// H179 y H182: cuántas veces genera el BOM y los dibujos el borrador de un Push Back al abrirse, contadas en el ensamblador de ESE
    /// borrador (<see cref="PushBackEditorDesignAssembler.Generating"/>), sin contador compartido. El rack nuevo se compara con la secuencia
    /// clásica de dos pases completos, la de antes, que la prueba reproduce tal cual: estado, diseño, BOM, vistas, error y lo que pasa
    /// después con uno y con dos lados, y también cuando el segundo pase falla.
    /// </summary>
    public sealed class PushBackDraftEditorGenerationTests
    {
        private static readonly JsonSerializerOptions PlanJson = new()
        {
            ReferenceHandler = ReferenceHandler.IgnoreCycles,
            NumberHandling = JsonNumberHandling.AllowNamedFloatingPointLiterals,
        };

        public static TheoryData<string> Corpus()
        {
            var data = new TheoryData<string>();
            foreach (var name in PilotKit.Canonical.Concat(PilotKit.Legacy).Concat(new[] { "pb-20-ab" })) data.Add(name);
            return data;
        }

        private static PushBackDesign DesignOf(string fixture)
            => new RackProjectStore().Deserialize(new RackEmbedStore().Deserialize(PilotKit.Text(fixture)).Design).PushBackDesign;

        private static string Json(PushBackDesign design) => new RackProjectStore().Serialize(RackProject.ForPushBack(design));

        // ------------------------------------------------------------------ H179: abrir un diseño guardado

        /// <summary>Abrir un diseño guardado genera el BOM y los dibujos una sola vez, y del diseño que se queda el borrador.</summary>
        [Theory]
        [MemberData(nameof(Corpus))]
        public void OpeningASavedDesignGeneratesItsDrawingsOnce(string fixture)
        {
            var drawn = new List<string>();
            var draft = new PushBackDraftEditor(PilotKit.Catalog, design => drawn.Add(Json(design)));

            Assert.True(draft.LoadFrom(DesignOf(fixture), null), draft.LastError);

            Assert.Equal(draft.DesignJson(), Assert.Single(drawn));
            Assert.NotNull(draft.Computation.LateralPlan);
            Assert.NotNull(draft.Computation.Bom);
        }

        /// <summary>Cargado solo para leer sus números, no genera nada; cada recomposición genera una vez.</summary>
        [Theory]
        [MemberData(nameof(Corpus))]
        public void LoadingToReadGeneratesNothingAndEachRecompositionOnce(string fixture)
        {
            var drawn = 0;
            var draft = new PushBackDraftEditor(PilotKit.Catalog, _ => drawn++);

            Assert.True(draft.LoadToRead(DesignOf(fixture)), draft.LastError);
            Assert.Equal(0, drawn);
            Assert.True(draft.Recompose(), draft.LastError);
            Assert.Equal(1, drawn);
            Assert.True(draft.Recompose(), draft.LastError);
            Assert.Equal(2, drawn);
        }

        // ------------------------------------------------------------------ H182: el rack nuevo

        /// <summary>
        /// El rack nuevo genera una vez, la clásica dos, y los dos borradores son el mismo: estado, diseño, BOM, vistas, error y salida.
        /// </summary>
        [Fact]
        public void ANewRackGeneratesOnceAndIsTheNewRackOfTheTwoWholePasses()
        {
            var drawn = new List<string>();
            var classicDrawn = new List<string>();
            var draft = PushBackDraftEditor.CreateNew(PilotKit.Catalog, design => drawn.Add(Json(design)));
            var classic = Classic(PilotKit.Catalog, design => classicDrawn.Add(Json(design)));

            Assert.Equal(2, classicDrawn.Count); // the measure sees the redundant generation of the classic sequence
            Assert.Equal(draft.DesignJson(), Assert.Single(drawn));
            Assert.Equal(classicDrawn[1], drawn[0]);
            Assert.True(draft.State.SafetySelections.Count > 0);
            AssertSame(classic, draft, "rack nuevo");
        }

        /// <summary>Lo que sigue al rack nuevo es lo mismo con uno y con dos lados, y cada recomposición genera una vez en los dos.</summary>
        [Fact]
        public void WhatFollowsTheNewRackIsTheSameWithOneAndTwoSides()
        {
            var drawn = 0;
            var classicDrawn = 0;
            var draft = PushBackDraftEditor.CreateNew(PilotKit.Catalog, _ => drawn++);
            var classic = Classic(PilotKit.Catalog, _ => classicDrawn++);

            void Both(string step, Action<PushBackDraftEditor> gesture)
            {
                var (before, classicBefore) = (drawn, classicDrawn);
                gesture(draft);
                gesture(classic);
                var recomposed = draft.Recompose();
                Assert.Equal(classic.Recompose(), recomposed);
                Assert.True(recomposed, step + ": " + draft.LastError);
                Assert.Equal(1, drawn - before);
                Assert.Equal(1, classicDrawn - classicBefore);
                AssertSame(classic, draft, step);
            }

            Both("sin cambios", _ => { });
            Both("dos lados", editor => editor.SetSideBPresent(true));
            Assert.True(draft.IsTwoSided);
            Both("celda en ambos lados", editor =>
            {
                editor.SetSelection(PushBackSideSelection.Both);
                editor.WriteCells(new[] { (0, 0) }, (_, cell, __) => cell.PalletFront = 44.0, allSides: true);
            });
            Both("un lado otra vez", editor => editor.SetSideBPresent(false));
            Assert.False(draft.IsTwoSided);
            Both("dos lados otra vez", editor => editor.SetSideBPresent(true));
        }

        /// <summary>
        /// Si el segundo pase no da cálculo, el rack nuevo se queda, como el clásico, con el del primero: el diseño sin la seguridad de
        /// fábrica, con sus dibujos, y el estado con la seguridad puesta.
        /// </summary>
        [Fact]
        public void WhenTheSecondPassFailsTheNewRackKeepsTheFirstComputationAsTheClassicOne()
        {
            static void FailWithSafety(PushBackDesign design)
            {
                if (design.Structure.SafetySelections.Count > 0) throw new InvalidOperationException("falla con la seguridad");
            }

            var drawn = 0;
            var draft = PushBackDraftEditor.CreateNew(PilotKit.Catalog, design => { drawn++; FailWithSafety(design); });
            var classic = Classic(PilotKit.Catalog, FailWithSafety);

            Assert.Null(draft.LastError);
            Assert.Empty(draft.Design.Structure.SafetySelections);
            Assert.True(draft.State.SafetySelections.Count > 0);
            Assert.Equal(3, drawn); // the one that fails, then the classic two: only when it fails
            AssertSame(classic, draft, "segundo pase fallido");
        }

        /// <summary>Si nada se puede generar, el rack nuevo no tiene cálculo y dice por qué, como el clásico.</summary>
        [Fact]
        public void WhenNothingCanBeGeneratedTheNewRackSaysWhyAsTheClassicOne()
        {
            static void Fail(PushBackDesign _) => throw new InvalidOperationException("no se genera");

            var draft = PushBackDraftEditor.CreateNew(PilotKit.Catalog, Fail);
            var classic = Classic(PilotKit.Catalog, Fail);

            Assert.Null(draft.Computation);
            Assert.NotNull(draft.LastError);
            Assert.Equal(classic.LastError, draft.LastError);
            Assert.True(PushBackEditableStateComparer.Instance.Equals(classic.State, draft.State));
        }

        // ------------------------------------------------------------------ the classic opening and the comparison

        // The opening of a new rack before H182, as it was written: two whole passes, the second computation else the first one.
        private static PushBackDraftEditor Classic(RackCatalog catalog, Action<PushBackDesign> generating)
        {
            var editor = new PushBackDraftEditor(catalog, generating);
            var assembler = (PushBackEditorDesignAssembler)Field(editor, "_assembler");
            var composite = (PushBackCompositeEditorAssembler)Field(editor, "_composite");
            var state = new PushBackEditableState();
            state.LoadNew(catalog);
            var first = PushBackEditableStateSeat.Pass(state, assembler, composite, PushBackSide.A);
            state.SeedDefaultSafety(catalog);
            var second = PushBackEditableStateSeat.Pass(state, assembler, composite, PushBackSide.A);
            editor.Restore(state);
            typeof(PushBackDraftEditor).GetMethod("Adopt", BindingFlags.Instance | BindingFlags.NonPublic)!.Invoke(editor, new object[] { second ?? first });
            return editor;
        }

        private static object Field(PushBackDraftEditor editor, string name)
            => typeof(PushBackDraftEditor).GetField(name, BindingFlags.Instance | BindingFlags.NonPublic)!.GetValue(editor);

        private static void AssertSame(PushBackDraftEditor expected, PushBackDraftEditor actual, string step)
        {
            Assert.True(PushBackEditableStateComparer.Instance.Equals(expected.State, actual.State), step);
            Assert.Equal(expected.LastError, actual.LastError);
            Assert.Equal(expected.DesignJson(), actual.DesignJson());
            Assert.Equal(expected.IsTwoSided, actual.IsTwoSided);
            Assert.Equal(expected.IsOutputBlocked, actual.IsOutputBlocked);
            Assert.Equal(expected.OutputStatus, actual.OutputStatus);
            if (expected.Computation == null)
            {
                Assert.Null(actual.Computation);
                return;
            }

            Assert.Equal(expected.Computation.OutputBlockReason, actual.Computation.OutputBlockReason);
            Assert.Equal(Signature(expected.Computation.Bom), Signature(actual.Computation.Bom));
            Assert.NotNull(actual.Computation.Bom);
            Assert.NotEmpty(actual.Computation.Bom.Lines);
            foreach (var (name, of) in Views())
            {
                var view = of(actual.Computation);
                Assert.True(view != null, step + ": " + name);
                Assert.Equal(JsonSerializer.Serialize(of(expected.Computation), PlanJson), JsonSerializer.Serialize(view, PlanJson));
            }

            Assert.Equal(JsonSerializer.Serialize(expected.Computation.LateralCortes, PlanJson), JsonSerializer.Serialize(actual.Computation.LateralCortes, PlanJson));
            Assert.Equal(expected.Computation.LateralCortes.Count, actual.Computation.LateralCortes.Count);
        }

        private static IEnumerable<(string Name, Func<PushBackEditorComputation, object> Of)> Views()
        {
            yield return ("lateral", c => c.LateralPlan);
            yield return ("entrada y salida", c => c.FrontalEntradaSalida);
            yield return ("posterior", c => c.FrontalPosterior);
            yield return ("planta", c => c.PlantaPlan);
        }

        private static string Signature(RackCad.Application.Bom.BillOfMaterials bom)
            => bom == null ? null : JsonSerializer.Serialize(bom, PlanJson);
    }
}
