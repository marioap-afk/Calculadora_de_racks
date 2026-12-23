using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using RackCad.Application.Persistence;
using RackCad.Application.Systems.PushBack;
using RackCad.Application.Systems.Shared;
using RackCad.Domain.Systems.Dynamic;
using RackCad.Domain.Systems.PushBack;
using Xunit;

namespace RackCad.Tests
{
    /// <summary>
    /// Lote D (H181) — the two cost shortcuts of <see cref="PushBackEditableStateComparer"/> keep its answer: a baseline
    /// shared by reference is not re-opened and re-committed twice, and the same staged edit is tested before proving both
    /// sessions unchanged. Each case compares the comparer with an ORACLE that is the module-authority comparison as it was
    /// before the shortcuts, written here over the public API, on pairs whose only difference is that authority.
    /// </summary>
    public sealed class PushBackEditableStateComparerCostTests
    {
        private static readonly PushBackEditorDesignAssembler Assembler = new PushBackEditorDesignAssembler(PilotKit.Catalog);
        private static readonly PushBackCompositeEditorAssembler CompositeAssembler = new PushBackCompositeEditorAssembler(PilotKit.Catalog);

        private static PushBackEditableState Load(string fixture)
        {
            var text = PilotKit.Text(fixture);
            var envelope = new RackEmbedStore().Deserialize(text);
            var design = new RackProjectStore().Deserialize(envelope.Design).PushBackDesign;
            var state = new PushBackEditableState();
            state.LoadDesign(design, envelope.Name, Assembler.Resolver);
            var computation = Assembler.BuildFrom(CompositeAssembler.BuildDesign(state.Editor, state.BuildInputs(Assembler)), PushBackSide.A);
            Assert.True(computation.IsValid, "the fixture " + fixture + " must recompute");
            Assembler.AcceptComputation(state.Editor.SideA, computation);
            state.Editor.CommitDormantTailConsumption();
            state.Editor.SideA.ClearModuleCommit();
            _ = state.Editor.SideA.ModuleSession;
            return state;
        }

        /// <summary>A loaded state with an accepted module edit and another one staged on top: session with changes and commit.</summary>
        private static PushBackEditableState Edited(string fixture)
        {
            var state = Load(fixture);
            var separator = FirstSeparator(state.Editor.SideA, fixture);
            Assert.True(state.Editor.SideA.ModuleSession.SetLength(separator.ModuleId, separator.Length + 1.0));
            state.Editor.SideA.CommitModuleEdits();
            Assert.True(state.Editor.SideA.ModuleSession.SetLength(separator.ModuleId, separator.Length + 3.0));
            return state;
        }

        private static RackModuleDescriptor FirstSeparator(PushBackEditorState side, string fixture)
        {
            var separator = side.ModuleSession.Modules.FirstOrDefault(module => module.Kind == DynamicRackModuleKind.Separator);
            Assert.True(separator != null, "the fixture " + fixture + " must have a separator module on side A");
            return separator;
        }

        // ------------------------------------------------------------------------------------------------- the oracle

        private static RackModuleEditSession OpenOver(PushBackSystem baseline)
            => baseline?.Structure == null
                ? RackModuleEditSession.Begin(Array.Empty<DynamicRackModuleDesign>())
                : RackModuleEditSession.Begin(baseline.Structure);

        private static string Persisted(RackFrameProjectStore store, RackCad.Domain.RackFrames.RackFrameConfiguration configuration)
            => configuration == null ? string.Empty : store.Serialize(configuration);

        private static bool OracleBaseline(PushBackSystem x, PushBackSystem y)
        {
            var store = new RackFrameProjectStore();
            if (!OpenOver(x).Commit().SameAs(OpenOver(y).Commit())) return false;
            var linesX = x?.Structure?.HeaderLineOverrides;
            var linesY = y?.Structure?.HeaderLineOverrides;
            if ((linesX?.Count ?? 0) != (linesY?.Count ?? 0)) return false;
            for (var index = 0; index < (linesX?.Count ?? 0); index++)
            {
                var a = linesX[index];
                var b = linesY[index];
                if (ReferenceEquals(a, b)) continue;
                if (a == null || b == null) return false;
                if (a.PostIndex != b.PostIndex || !string.Equals(a.ModuleId, b.ModuleId, StringComparison.Ordinal)
                    || !string.Equals(Persisted(store, a.Header), Persisted(store, b.Header), StringComparison.Ordinal)) return false;
            }

            var derivedX = x?.Structure?.DerivedPostLineOverrides;
            var derivedY = y?.Structure?.DerivedPostLineOverrides;
            if ((derivedX?.Count ?? 0) != (derivedY?.Count ?? 0)) return false;
            for (var index = 0; index < (derivedX?.Count ?? 0); index++)
            {
                if (derivedX[index]?.PostIndex != derivedY[index]?.PostIndex
                    || !(derivedX[index]?.Height).Equals(derivedY[index]?.Height)) return false;
            }

            return true;
        }

        /// <summary>The module authority of one side exactly as the comparer read it before lote D.</summary>
        private static bool OracleAuthority(PushBackEditorState x, PushBackEditorState y)
        {
            var a = new PushBackEditorState();
            a.CopyAuthorityFrom(x);
            var b = new PushBackEditorState();
            b.CopyAuthorityFrom(y);
            if (!OracleBaseline(a.WorkingBaseline, b.WorkingBaseline)) return false;
            if (a.ModuleCommit == null || b.ModuleCommit == null)
            {
                if (a.ModuleCommit != null || b.ModuleCommit != null) return false;
            }
            else if (!a.ModuleCommit.SameAs(b.ModuleCommit))
            {
                return false;
            }

            bool Unchanged(RackModuleEditSession session, PushBackSystem baseline)
                => !session.HasPendingChanges && session.SameEditAs(OpenOver(baseline));

            var sessionA = a.ModuleSession;
            var sessionB = b.ModuleSession;
            return (Unchanged(sessionA, a.WorkingBaseline) && Unchanged(sessionB, b.WorkingBaseline))
                   || sessionA.SameEditAs(sessionB);
        }

        private static bool Oracle(PushBackEditableState x, PushBackEditableState y)
            => OracleAuthority(x.Editor.SideA, y.Editor.SideA) && OracleAuthority(x.Editor.SideB, y.Editor.SideB);

        /// <summary>The comparer agrees with the oracle in both directions, and gives the expected answer.</summary>
        private static void Agrees(string scenario, PushBackEditableState x, PushBackEditableState y, bool expected, List<string> failures)
        {
            var comparer = PushBackEditableStateComparer.Instance;
            var forward = comparer.Equals(x, y);
            var backward = comparer.Equals(y, x);
            var oracle = Oracle(x, y);
            var oracleBack = Oracle(y, x);
            if (forward != expected || backward != expected || oracle != expected || oracleBack != expected)
            {
                failures.Add(scenario + ": comparador=" + forward + "/" + backward + " oraculo=" + oracle + "/" + oracleBack + " esperado=" + expected);
            }
        }

        private static DynamicRackModule FirstModule(PushBackEditorState side)
            => side.WorkingBaseline.Structure.Modules.First(module => module != null);

        // ---------------------------------------------------------------------------------------------------- the cases

        [Fact]
        public void CT_D_01_TheShortcutsGiveTheAnswerOfTheFullComparisonOverTheModuleAuthority()
        {
            var failures = new List<string>();

            foreach (var fixture in new[] { "pb-20-ab", "pb-01-base" })
            {
                // A copy shares the baseline by reference: identity shortcut, same edit.
                var x = Edited(fixture);
                var copy = PushBackEditableStateComparer.Copy(x);
                Assert.Same(x.Editor.SideA.WorkingBaseline, copy.Editor.SideA.WorkingBaseline);
                Agrees(fixture + " copia", x, copy, true, failures);

                // A staged change in the copy: the same baseline, a different edit.
                var staged = PushBackEditableStateComparer.Copy(x);
                var separator = FirstSeparator(staged.Editor.SideA, fixture);
                Assert.True(staged.Editor.SideA.ModuleSession.SetLength(separator.ModuleId, separator.Length + 7.0));
                Agrees(fixture + " edicion preparada", x, staged, false, failures);

                // An accepted edit only in the copy: the same baseline, a different commit.
                var committed = PushBackEditableStateComparer.Copy(x);
                committed.Editor.SideA.CommitModuleEdits();
                Agrees(fixture + " edicion aceptada", x, committed, false, failures);

                // The same change on both sides: still equal.
                var left = PushBackEditableStateComparer.Copy(x);
                var right = PushBackEditableStateComparer.Copy(x);
                var id = FirstSeparator(left.Editor.SideA, fixture).ModuleId;
                Assert.True(left.Editor.SideA.ModuleSession.SetLength(id, 33.0));
                Assert.True(right.Editor.SideA.ModuleSession.SetLength(id, 33.0));
                Agrees(fixture + " mismo cambio", left, right, true, failures);

                // Two loads of the same drawing: equal baselines that are NOT the same object take the full comparison.
                var first = Load(fixture);
                var second = Load(fixture);
                Assert.NotSame(first.Editor.SideA.WorkingBaseline, second.Editor.SideA.WorkingBaseline);
                // Precondition: two fresh loads are equal as whole states, so the pair differs in nothing but its objects.
                Assert.True(PushBackEditableStateComparer.Instance.Equals(first, second), fixture + ": two loads must be equal");
                Agrees(fixture + " dos cargas", first, second, true, failures);

                // One of those two baselines changed in place: different intents.
                var changed = Load(fixture);
                FirstModule(changed.Editor.SideA).Length += 5.0;
                Agrees(fixture + " linea base distinta", first, changed, false, failures);
            }

            Assert.True(failures.Count == 0, string.Join(Environment.NewLine, failures));
        }

        [Fact]
        public void CT_D_02_AnInPlaceChangeOfTheSharedBaselineIsReadNowAndANaNLengthKeepsTheFullComparison()
        {
            var failures = new List<string>();

            // The shared baseline changed in place after the copy: both sides read the same changed object, so the
            // answer is the one of the full comparison — no result of an earlier call is remembered.
            var x = Edited("pb-20-ab");
            var copy = PushBackEditableStateComparer.Copy(x);
            Assert.True(PushBackEditableStateComparer.Instance.Equals(x, copy));
            FirstModule(x.Editor.SideA).Length += 11.0;
            Agrees("cambio en sitio de la linea base compartida", x, copy, true, failures);

            // A NaN length is not equal to itself in the module commit: the full comparison says different, and the
            // identity shortcut must not hide it.
            var nan = Edited("pb-20-ab");
            var nanCopy = PushBackEditableStateComparer.Copy(nan);
            FirstModule(nan.Editor.SideA).Length = double.NaN;
            Agrees("longitud NaN en la linea base compartida", nan, nanCopy, false, failures);

            Assert.True(failures.Count == 0, string.Join(Environment.NewLine, failures));
        }

        [Fact]
        public void CT_D_03_ComparingNeverOpensTheModuleSessionOfTheComparedStates()
        {
            var field = typeof(PushBackEditorState).GetField("moduleSession", BindingFlags.Instance | BindingFlags.NonPublic);
            Assert.NotNull(field);

            var x = Edited("pb-20-ab");
            var copy = PushBackEditableStateComparer.Copy(x);
            Assert.Null(field.GetValue(x.Editor.SideB));
            Assert.Null(field.GetValue(copy.Editor.SideB));
            var sessionA = field.GetValue(x.Editor.SideA);

            Assert.True(PushBackEditableStateComparer.Instance.Equals(x, copy));
            Assert.True(PushBackEditableStateComparer.Instance.Equals(copy, x));

            Assert.Null(field.GetValue(x.Editor.SideB));
            Assert.Null(field.GetValue(copy.Editor.SideB));
            Assert.Same(sessionA, field.GetValue(x.Editor.SideA));
        }
    }
}
