using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using RackCad.Application.Catalogs;
using RackCad.Application.CustomProperties;
using RackCad.Application.Expressions;
using RackCad.Application.Persistence;
using RackCad.Application.ProjectVariables;
using RackCad.Application.RackFrames;
using RackCad.Application.Systems.Selective;
using RackCad.Application.VentanaRackCad;
using RackCad.Application.Workspace;
using RackCad.Domain.RackFrames;
using RackCad.Domain.Systems.Selective;
using Xunit;
using static RackCad.Tests.G8ContractTestSupport;
using Fixture = RackCad.Tests.PostPeralteCommitFixture;

namespace RackCad.Tests
{
    /// <summary>
    /// I-74 Lote 03 (P-L03-17, 19, 20, 22, 43; Proposal V3 §§8.1 to 8.3): what a change of the variables leaves to check in each rack. The
    /// write goes on; the answer says, once per rack and only with what was written, what is new or worse: a custom cabecera that no longer
    /// has its height, less clear between two desviadores than their length, and cells where no parrilla fits.
    ///
    /// <para>
    /// The racks are the new one of the real catalogue (two fronts of three beams, tarimas of 42 x 60). Its post 2 asks for 240 in with a
    /// vertical clearance of 6 to 8, for 252 with 10 or 12, and with 24 the last beam is at 260.61.
    /// </para>
    /// </summary>
    public class VariablesNoticesTests
    {
        private const string RackA = Fixture.RackA;
        private const string RackB = Fixture.RackB;

        /// <summary>The name <see cref="Fixture.Rack"/> gives it.</summary>
        private static readonly string NameA = "Rack " + RackA.Substring(0, 4);

        /// <summary>The variable of the vertical clearance.</summary>
        private const string V = IdA;

        /// <summary>The variable of the horizontal clearance.</summary>
        private const string H = IdB;

        private const string PeralteToken = ProjectPropertyIds.SelectivePostPeralteToken;
        private const string ToleranceToken = ProjectPropertyIds.SelectivePalletToleranceToken;
        private const string ClearanceToken = ProjectPropertyIds.SelectiveVerticalClearanceToken;

        internal const string LowCabecera = "Cabeceras por debajo del nivel de carga superior: F1, Poste 2 (240 in; nivel a 260.61 in).";
        private const string OtherHeight = "Cabeceras que difieren del alto resuelto: F1, Poste 2 (240 in; resuelto 252 in).";

        private static RackCatalog Catalog => LinkedPropertyContractCases.Catalog;

        private static SelectiveLinkedContext Context => SelectiveLinkedContext.Of(Catalog);

        private static ProjectVariablesReadResult Read(ProjectVariablesDocument document) => ProjectVariablesReadResult.Readable(document);

        private static string Text(double value) => value.ToString(CultureInfo.InvariantCulture);

        // ------------------------------------------------------------------ the racks

        internal static SelectivePalletDesign Design(double vertical = 6.0, double horizontal = 4.0)
        {
            var draft = SelectiveDraftEditor.CreateNew(Catalog);
            Assert.True(draft.Design != null, draft.LastError);
            draft.Design.VerticalClearance = vertical;
            draft.Design.PalletTolerance = horizontal;
            return draft.Design;
        }

        /// <summary>A custom cabecera of <paramref name="height"/> in the post (from 0) of the only fondo.</summary>
        internal static SelectivePalletDesign WithCabecera(SelectivePalletDesign design, double height = 240.0, int post = 1)
        {
            while (design.PostCabeceras.Count <= post) design.PostCabeceras.Add(null);
            design.PostCabeceras[post] = new RackFrameConfigurationFactory(Catalog)
                .Build(RackFrameTemplateCatalog.FindStandardOrDefault(), design.PostId, height, 42.0);
            return design;
        }

        /// <summary>
        /// Desviadores of 42 in on the intermediate post of a split F1 only. The two lowest are 42 in apart with a vertical clearance of 6, 40
        /// with 3 or 4 and 38 with 2.
        /// </summary>
        internal static SelectivePalletDesign WithDeflectors(SelectivePalletDesign design)
        {
            design.Bays[0].Segments.Add(new SelectiveSegment { Length = 40.0, Loaded = true });
            design.Bays[0].Segments.Add(new SelectiveSegment { Loaded = true });
            var deflector = RackCadSafetyEdit.Fresh(SelectiveSafetyDefaults.DesviadorType, "DESVIADOR_L_3", RackCadSafetySystem.Selective, design.Bays.Count + 1);
            deflector.DesviadorLongitud = 42.0;
            foreach (var column in new[] { 0, 2, 3 }) RackCadSafetyEdit.SetDesviadorAll(deflector, Enumerable.Range(0, 5).Select(level => (column, level)), false);
            design.SafetySelections.Add(deflector);
            return design;
        }

        /// <summary>
        /// Parrillas of 95 in, one per level: they fit in F1 with a horizontal clearance of 4 (96 in of beam) and not with 3 (93). In F2, with
        /// tarimas of 40, they never fit.
        /// </summary>
        private static SelectivePalletDesign WithParrillas(SelectivePalletDesign design)
        {
            foreach (var cell in design.Bays[1].Levels) cell.Pallet.Frente = 40.0;
            var parrilla = RackCadSafetyEdit.Fresh(SelectiveSafetyDefaults.ParrillaType, "PARRILLA_GENERICA", RackCadSafetySystem.Selective, design.Bays.Count + 1);
            parrilla.ParrillaFrente = 95.0;
            design.SafetySelections.Add(parrilla);
            return design;
        }

        private static ProjectVariableScanEntry Drawn(SelectivePalletDesign design, string rackId, params (string Token, string Variable)[] links)
            => Fixture.View(Fixture.Rack(design, rackId, links));

        // ------------------------------------------------------------------ the batch

        private static ProjectVariablesDocument Register(double vertical, double horizontal = 4.0)
            => ReadRegistry(RegistryJson(
                VariableJson(V, "Holgura vertical", LiteralDefinition(vertical)),
                VariableJson(H, "Holgura de tarima", LiteralDefinition(horizontal))));

        private static ProjectVariableDraftRow Vertical(double value) => new(V, false, "Holgura vertical", Text(value));

        private static ProjectVariableDraftRow Horizontal(double value) => new(H, false, "Holgura de tarima", Text(value));

        private static VariablesWritePlan Plan(ProjectVariablesDocument register, IReadOnlyList<ProjectVariableScanEntry> drawing,
            SelectiveLinkedContext context, IReadOnlyList<string> repairs, params ProjectVariableDraftRow[] rows)
        {
            var request = new ProjectVariablesBatchRequest(rows, repairs);
            var preview = ProjectVariablesBatch.Plan(Read(register), drawing, request, context);
            return VariablesDoorRules.PlanWrite(Read(register), drawing, null,
                new VariablesDoorWrite(1, new SessionId(7), VariablesDoorRules.RegistryFingerprint(Read(register)), request, null, null,
                    preview.Plan.PlanReadSet.RepairDecisionObservations),
                context);
        }

        private static VariablesWritePlan Plan(ProjectVariablesDocument register, IReadOnlyList<ProjectVariableScanEntry> drawing,
            params ProjectVariableDraftRow[] rows)
            => Plan(register, drawing, Context, Array.Empty<string>(), rows);

        private static RegistryCommitPreparation Commit(VariablesWritePlan plan, ProjectVariablesDocument register,
            IReadOnlyList<ProjectVariableScanEntry> drawing, SelectiveLinkedContext context = null)
            => RegistryCommit.PrepareWith(plan.Variables, Read(register), drawing, context ?? Context);

        private static IReadOnlyList<VariablesRackNotice> NoticesOf(VariablesWritePlan plan)
        {
            Assert.True(plan.CanWrite, plan.Reason);
            return plan.Notices ?? Array.Empty<VariablesRackNotice>();
        }

        // ------------------------------------------------------------------ P-L03-19: it is written and said

        [Fact]
        public void RaisingTheVerticalClearanceWritesAndNamesTheLowCabecera()
        {
            var register = Register(6.0);
            var drawing = new[] { Drawn(WithCabecera(Design()), RackA, (ClearanceToken, V)), Drawn(Design(), RackB, (ClearanceToken, V)) };

            var plan = Plan(register, drawing, Vertical(24.0));
            Assert.True(plan.CanWrite, plan.Reason);
            var commit = Commit(plan, register, drawing);
            Assert.True(commit.IsReady, commit.Error);
            var answer = VariablesDoorRules.AnswerForWrite(1, true, plan.RedrawnRackIds, 2, false, null, plan.Notices);

            Assert.Equal((1, 2), (commit.RegistryWrites, commit.RackWrites));
            Assert.True(answer.Written);
            Assert.NotNull(answer.Notices);
            var notice = Assert.Single(answer.Notices);
            Assert.Equal(RackA, notice.RackId);
            Assert.StartsWith(LowCabecera, notice.Text);
            Assert.DoesNotContain("Cabeceras", answer.Message);

            // The variables are in the drawing also when the project collection is what failed.
            Assert.Equal(answer.Notices, VariablesDoorRules.AnswerForWrite(1, true, plan.RedrawnRackIds, 2, false, "no se pudieron.", plan.Notices).Notices);
        }

        // ------------------------------------------------------------------ P-L03-20: only what is new or worse

        [Theory]
        [InlineData("the same effective value", 24.0, null, null)]
        [InlineData("the same defect as before", 10.0, 12.0, null)]
        [InlineData("a new informative one", 6.0, 10.0, OtherHeight)]
        [InlineData("from informative to severe", 10.0, 24.0, LowCabecera)]
        public void OnlyWhatIsNewOrWorseIsNoticed(string change, double before, double? after, string expected)
        {
            var drawing = new[] { Drawn(WithCabecera(Design()), RackA, (ClearanceToken, V)) };
            var row = after.HasValue
                ? Vertical(after.Value)
                : new ProjectVariableDraftRow(V, false, "Holgura vertical", null, ProjectVariableDraftRemoval.UnlinkAllAndDelete);

            var plan = Plan(Register(before), drawing, row);
            var notices = NoticesOf(plan);

            Assert.True(plan.RedrawnRackIds.Count == 1, change);
            if (expected == null) Assert.Empty(notices);
            else Assert.StartsWith(expected, Assert.Single(notices).Text);
        }

        [Theory]
        [InlineData("no safety piece")]
        [InlineData("no post profile")]
        public void WithoutProductsItWritesAndSaysOnceThatItCouldNotCheck(string lack)
        {
            var register = Register(6.0);
            var context = SelectiveLinkedContext.Of(lack == "no safety piece" ? new RackCatalog() : new RackCatalog { SafetyElements = Catalog.SafetyElements });
            var drawing = new[] { Drawn(WithCabecera(Design()), RackA, (ClearanceToken, V)), Drawn(WithCabecera(Design()), RackB, (ClearanceToken, V)) };

            var plan = Plan(register, drawing, context, Array.Empty<string>(), Vertical(24.0));
            Assert.True(plan.CanWrite, plan.Reason);
            var commit = Commit(plan, register, drawing, context);
            Assert.True(commit.IsReady, commit.Error);

            Assert.NotNull(plan.Notices);
            Assert.Equal(new VariablesRackNotice(null, SelectiveChangeReview.UnverifiedText), Assert.Single(plan.Notices));
        }

        /// <summary>The real catalogue without the profile of the structural separator. The loaded one is shared, so this is another object.</summary>
        internal static RackCatalog WithoutStructuralSeparator()
        {
            var copy = new RackCatalog();
            foreach (var list in typeof(RackCatalog).GetProperties().Where(property => property.CanRead && property.CanWrite)) list.SetValue(copy, list.GetValue(Catalog));
            copy.StructuralSpacerProfiles = Array.Empty<ProfileCatalogEntry>();
            return copy;
        }

        /// <summary>A structural rack of two fondos with a custom cabecera of 240 in in the post 2 of the first.</summary>
        internal static SelectivePalletDesign Structural()
        {
            var draft = SelectiveDraftEditor.CreateNew(Catalog);
            var post = RackHeaderPosts.Select(Catalog, FrameConstruction.StructuralBolted, null, draft.PostPeralte);
            Assert.False(draft.ChangeHeaderType(FrameConstruction.StructuralBolted, post, null, out _).Refused);
            Assert.False(draft.SetFondoCount(2).Refused);
            Assert.True(draft.Recompose(), draft.LastError);
            var design = draft.Design;
            design.VerticalClearance = 6.0;
            while (design.PostCabeceras.Count < 2) design.PostCabeceras.Add(null);
            design.PostCabeceras[1] = StructuralHeaderFixtures.Build(240.0, 42.0, 3, StructuralHeaderFixtures.ReferenceElevations);
            return design;
        }

        /// <summary>
        /// A notice never refuses the write (CD-L03-82). With no profile for its separator, neither the planta nor the cuts of a structural
        /// rack of two fondos can be built, and only the name of the post of a short clear needs them.
        /// </summary>
        [Theory]
        [InlineData("no desviador", 24.0)]
        [InlineData("a short clear", 4.0)]
        public void ARackThatCannotBeMeasuredIsWrittenAndTheOthersKeepTheirNotice(string rack, double after)
        {
            var register = Register(6.0);
            var context = SelectiveLinkedContext.Of(WithoutStructuralSeparator());
            var low = rack == "no desviador";
            var structural = Fixture.Rack(low ? Structural() : WithDeflectors(Structural()), RackA, (ClearanceToken, V));
            structural.SchemaVersion = SelectivePalletDesignDocument.StructuralSchemaVersion;
            var drawing = new[]
            {
                Fixture.View(structural),
                Drawn(low ? WithCabecera(Design()) : WithDeflectors(Design()), RackB, (ClearanceToken, V)),
            };

            var plan = Plan(register, drawing, context, Array.Empty<string>(), Vertical(after));
            Assert.True(plan.CanWrite, plan.Reason);
            var commit = Commit(plan, register, drawing, context);
            Assert.True(commit.IsReady, commit.Error);

            Assert.Equal(new[] { RackA, RackB }, plan.Notices.Select(notice => notice.RackId));
            if (low) Assert.StartsWith("Cabeceras por debajo del nivel de carga superior: F1, Poste 2 (240 in; nivel a ", plan.Notices[0].Text);
            else Assert.Equal(SelectiveChangeReview.UnverifiedText, plan.Notices[0].Text);
            Assert.StartsWith(low ? LowCabecera : ClearText(40), plan.Notices[1].Text);
        }

        [Fact]
        public void ARepairIsMeasuredAgainstTheFrozenLiterals()
        {
            // Both racks lost the variable of their vertical clearance, so what governed them is the frozen literal (A0).
            var register = ReadRegistry(RegistryJson(
                VariableJson(V, "Holgura vertical", ExpressionDefinition(Reference(Fixture.Missing))),
                VariableJson(H, "Holgura de tarima", LiteralDefinition(4.0))));
            var drawing = new[]
            {
                // A recovers its variable, which leaves the cabecera low: with 6 it was not.
                Drawn(WithCabecera(Design(vertical: 6.0)), RackA, (ClearanceToken, V)),
                // B is repaired and its beams change; its cabecera was already as low as it stays.
                Drawn(WithCabecera(Design(vertical: 24.0)), RackB, (ClearanceToken, Fixture.Missing), (ToleranceToken, H)),
            };

            var plan = Plan(register, drawing, Context, new[] { RackB }, Vertical(24.0), Horizontal(3.5));
            Assert.True(plan.CanWrite, plan.Reason);

            Assert.Equal(new[] { RackA, RackB }, plan.RedrawnRackIds);
            Assert.NotNull(plan.Notices);
            var notice = Assert.Single(plan.Notices);
            Assert.Equal(RackA, notice.RackId);
            Assert.StartsWith(LowCabecera, notice.Text);
        }

        [Fact]
        public void ThePreviousStateIsTheOneTheRepairLeavesAndARackThatCannotBeRepairedHasNone()
        {
            SelectivePalletDesign PreviousOf(ProjectVariableScanEntry drawn, out IReadOnlyList<PropertyId> retired, out string reason)
                => RegistryCommit.PreviousOf(drawn.Authored, UsableProjectVariablesRegistry.Accredit(Read(Register(8.0))).Registry, Context, out retired, out reason);

            var healthy = PreviousOf(Drawn(Design(), RackA, (ClearanceToken, V)), out var none, out _);
            Assert.NotNull(healthy);
            Assert.Equal(8.0, healthy.VerticalClearance);
            Assert.Empty(none);

            var frozen = PreviousOf(Drawn(Design(), RackA, (ClearanceToken, Fixture.Missing), (ToleranceToken, H)), out var retired, out _);
            Assert.NotNull(frozen);
            Assert.Equal((6.0, 4.0), (frozen.VerticalClearance, frozen.PalletTolerance));
            Assert.Equal(new[] { ProjectPropertyIds.SelectiveVerticalClearance }, retired);

            Assert.Null(PreviousOf(Drawn(Design(), RackA, (ClearanceToken, Fixture.Missing), ("selective.noExiste", H)), out _, out var reason));
            Assert.Contains("no conoce", reason);
        }

        // ------------------------------------------------------------------ P-L03-43: the clear and the parrillas

        private static string ClearText(int clear, int length = 42)
            => "Nota: el claro mínimo entre niveles con desviador es de " + clear + " in en F1 · intermedio 1, menor que la longitud de " + length + " in. "
               + "Prueba " + clear + " in o menos, o quita ese nivel en la tabla.";

        [Theory]
        [InlineData("a new short clear")]
        [InlineData("a shorter clear")]
        [InlineData("the clear as it was")]
        [InlineData("a new cell with no parrilla")]
        public void TheClearanceOfTheDeflectorsAndTheEmptyParrillasAreNoticedToo(string change)
        {
            var (before, after, expected) = change switch
            {
                "a new short clear" => (6.0, 4.0, ClearText(40)),
                "a shorter clear" => (4.0, 2.0, ClearText(38)),
                "the clear as it was" => (4.0, 3.0, null),
                // The three beams of F1; the ones of F2 were empty already.
                _ => (4.0, 3.0, "No cabe ninguna parrilla en F1 · larguero 1, F1 · larguero 2, F1 · larguero 3: ahí no se dibuja ninguna."),
            };
            var plan = change == "a new cell with no parrilla"
                ? Plan(Register(6.0, before), new[] { Drawn(WithParrillas(Design()), RackA, (ToleranceToken, H)) }, Horizontal(after))
                : Plan(Register(before), new[] { Drawn(WithDeflectors(Design()), RackA, (ClearanceToken, V)) }, Vertical(after));

            var notices = NoticesOf(plan);

            if (expected == null) Assert.Empty(notices);
            else Assert.Equal(new VariablesRackNotice(RackA, expected, NameA), Assert.Single(notices));
        }

        private const string LengthToken = "selective.safety.desviadorLongitud";
        private const string FirstToken = "selective.safety.desviadorPrimerNivel";

        /// <summary>
        /// The two measures of the desviador by variable (V holds the one of the case). With 42 in of length and a first level of 18 in, the
        /// two lowest of <see cref="WithDeflectors"/> are 42 in apart; each inch of the first level takes one away.
        /// </summary>
        [Theory]
        [InlineData("a new short clear", LengthToken, 42.0, 44.0)]
        [InlineData("a shorter clear", FirstToken, 20.0, 22.0)]
        [InlineData("what there was before", LengthToken, 46.0, 44.0)]
        [InlineData("no products to check it with", LengthToken, 42.0, 44.0)]
        [InlineData("the shortest clear in another post, lacking less", FirstToken, 62.0, 58.0)]
        public void TheMeasuresOfTheDeflectorByVariableAreNoticedWhenTheyLeaveSomethingNewOrWorse(string change, string token, double before, double after)
        {
            LinkedPropertyContractCases.Of(token);
            var design = WithDeflectors(Design());
            var context = Context;
            VariablesRackNotice expected = null;
            switch (change)
            {
                case "a new short clear":
                    expected = new VariablesRackNotice(RackA, ClearText(42, length: 44), NameA);
                    break;
                case "a shorter clear":
                    expected = new VariablesRackNotice(RackA, ClearText(38), NameA);
                    break;
                case "what there was before":
                    WithParrillas(design); // the cells of F2 had none either
                    break;
                case "no products to check it with":
                    context = SelectiveLinkedContext.Of(new RackCatalog { SafetyElements = Catalog.SafetyElements });
                    expected = new VariablesRackNotice(null, SelectiveChangeReview.UnverifiedText);
                    break;
                default:
                    // N1 and N3 in the intermediate post, 68 in apart before and 72 after; N2 and N3 in the last one, always 70.
                    var deflector = Assert.Single(design.SafetySelections);
                    deflector.DesviadorLongitud = 74.0;
                    RackCadSafetyEdit.SetDesviadorAll(deflector, new[] { (1, 1), (1, 3) }, false);
                    RackCadSafetyEdit.SetDesviadorAll(deflector, new[] { (3, 1), (3, 2) }, true);
                    Assert.Equal((1, 3), (ShortestIn(design, before), ShortestIn(design, after)));
                    break;
            }

            var plan = Plan(Register(before), new[] { Drawn(design, RackA, (token, V)) }, context, Array.Empty<string>(), Vertical(after));

            Assert.Equal(expected == null ? Array.Empty<VariablesRackNotice>() : new[] { expected }, NoticesOf(plan));
        }

        /// <summary>The post (from 0, the intermediate one counts) with the shortest clear when the first level is at <paramref name="first"/>.</summary>
        private static int ShortestIn(SelectivePalletDesign design, double first)
        {
            var deflector = Assert.Single(design.SafetySelections).DeepCopy();
            deflector.DesviadorPrimerNivelAltura = first;
            return SelectiveDesviadorPlan.Build(new SelectiveGeometryResolver().Resolve(design, Catalog), Catalog, deflector).NarrowestClearance.PostIndex;
        }

        // ------------------------------------------------------------------ P-L03-22: what was not written says nothing

        [Theory]
        [InlineData("the register changed")]
        [InlineData("a split of another rack stops fitting")]
        [InlineData("only the project properties were written")]
        public void ARefusedWriteCarriesNoNotice(string refusal)
        {
            var register = Register(6.0);
            var low = Drawn(WithCabecera(Design()), RackA, (ClearanceToken, V));

            if (refusal == "the register changed")
            {
                var request = new ProjectVariablesBatchRequest(new[] { Vertical(24.0) }, Array.Empty<string>());
                var plan = VariablesDoorRules.PlanWrite(Read(Register(7.0)), new[] { low }, null,
                    new VariablesDoorWrite(1, new SessionId(7), VariablesDoorRules.RegistryFingerprint(Read(register)), request, null, null), Context);
                Assert.False(plan.CanWrite);
                Assert.True(plan.Variables.IsEmpty);
                Assert.Empty(plan.Notices ?? Array.Empty<VariablesRackNotice>());
                return;
            }

            var split = Drawn(Fixture.SplitDesign(Catalog, tolerance: 4.0), RackB, (ToleranceToken, H));
            var drawing = refusal == "a split of another rack stops fitting" ? new[] { low, split } : new[] { low };
            var changes = refusal == "a split of another rack stops fitting" ? new[] { Vertical(24.0), Horizontal(3.5) } : new[] { Vertical(24.0) };
            var planned = Plan(register, drawing, changes);
            Assert.True(planned.CanWrite, planned.Reason);
            if (drawing.Length == 2)
            {
                var commit = Commit(planned, register, drawing);
                Assert.True(commit.IsBlocked, "A refusal was expected and the outcome was " + commit.Outcome);
                Assert.Equal((0, 0), (commit.RegistryWrites, commit.RackWrites));
                Assert.Null(commit.Changed);
            }

            var answer = VariablesDoorRules.AnswerForWrite(1, false, Array.Empty<string>(), 0, drawing.Length == 1, null,
                new[] { new VariablesRackNotice(RackA, LowCabecera) });

            Assert.Empty(answer.Notices ?? Array.Empty<VariablesRackNotice>());
            Assert.DoesNotContain("Cabeceras", answer.Message);
        }

        [Fact]
        public void PlanningAgainMeasuresAgain()
        {
            var register = Register(6.0);
            var request = new ProjectVariablesBatchRequest(new[] { Vertical(24.0) }, Array.Empty<string>());
            var write = new VariablesDoorWrite(1, new SessionId(7), VariablesDoorRules.RegistryFingerprint(Read(register)), request, null, null);

            VariablesRackNotice Noticed(SelectivePalletDesign design)
            {
                var plan = VariablesDoorRules.PlanWrite(Read(register), new[] { Drawn(design, RackA, (ClearanceToken, V)) }, null, write, Context);
                Assert.True(plan.CanWrite, plan.Reason);
                Assert.NotNull(plan.Notices);
                return Assert.Single(plan.Notices);
            }

            Assert.StartsWith(LowCabecera, Noticed(WithCabecera(Design())).Text);

            // The same request over the drawing of now, where the cabecera is another one.
            var now = Noticed(WithCabecera(Design(), height: 250.0, post: 2));
            Assert.Contains("F1, Poste 3 (250 in", now.Text);
            Assert.DoesNotContain("Poste 2", now.Text);
        }

        // ------------------------------------------------------------------ I-74 Lote 03 G2: what the answer says of the register

        /// <summary>AR-L03-26. The order passes «variables written, and the plan changes the register», also when the properties fail.</summary>
        [Theory]
        [InlineData("a variable changed", true)]
        [InlineData("a variable nobody uses changed", true)]
        [InlineData("only the project properties", false)]
        [InlineData("only a repair", false)]
        public void TheAnswerSaysIfTheRegisterWasWritten(string written, bool expected)
        {
            var register = Register(6.0);
            var drawing = written switch
            {
                "a variable changed" => new[] { Drawn(Design(), RackA, (ClearanceToken, V)) },
                "only a repair" => new[] { Drawn(Design(), RackA, (ClearanceToken, Fixture.Missing)) },
                _ => new[] { Drawn(Design(), RackA) },
            };
            var repairs = written == "only a repair" ? new[] { RackA } : Array.Empty<string>();
            var rows = expected ? new[] { Vertical(7.0) } : Array.Empty<ProjectVariableDraftRow>();
            var plan = Plan(register, drawing, Context, repairs, rows);
            if (written == "only the project properties")
            {
                var none = CustomPropertiesReadResult.Readable(CustomPropertiesDocument.CreateNew(), Array.Empty<CustomPropertyId>());
                plan = VariablesDoorRules.PlanWrite(Read(register), drawing, none,
                    new VariablesDoorWrite(1, new SessionId(7), VariablesDoorRules.RegistryFingerprint(Read(register)), new ProjectVariablesBatchRequest(rows, repairs),
                        VariablesDoorRules.PropertiesFingerprint(none), new[] { new CustomPropertyDraftEntry(null, "Zona", "A") }),
                    Context);
            }

            Assert.True(plan.CanWrite, plan.Reason);
            Assert.Equal(expected, plan.ChangesRegistry);
            foreach (var propertiesError in new[] { null, "No caben." })
            {
                var variables = !plan.Variables.IsEmpty;
                var answer = VariablesDoorRules.AnswerForWrite(1, variables, plan.RedrawnRackIds, 1, propertiesError == null && plan.ProjectProperties != null,
                    propertiesError, plan.Notices, variables && plan.ChangesRegistry);
                Assert.Equal(expected, answer.RegistryWritten);
            }
        }

        /// <summary>D-18: what «Actualizar todo» says of the variables, as the page says it: the name of the rack and its notice.</summary>
        [Fact]
        public void TheNoticesBecomeTheWarningOfUpdateAll()
        {
            var design = WithCabecera(Design());
            var unnamed = Fixture.Rack(design, RackB, (ClearanceToken, V));
            unnamed.Name = " ";
            var one = new[] { Drawn(design, RackA, (ClearanceToken, V)) };
            var two = one.Append(Fixture.View(unnamed)).ToArray();

            var low = Assert.Single(NoticesOf(Plan(Register(6.0), one, Vertical(24.0)))).Text;
            Assert.StartsWith(LowCabecera, low);
            Assert.Equal(NameA + ": " + low, VariablesDoorRules.WarningOf(NoticesOf(Plan(Register(6.0), one, Vertical(24.0)))));
            Assert.Equal(NameA + ": " + low + " un rack sin nombre: " + low,
                VariablesDoorRules.WarningOf(NoticesOf(Plan(Register(6.0), two, Vertical(24.0)))));

            // Nothing could be checked: it is of no rack.
            Assert.Equal(SelectiveChangeReview.UnverifiedText, VariablesDoorRules.WarningOf(
                NoticesOf(Plan(Register(6.0), one, SelectiveLinkedContext.WithoutProducts, Array.Empty<string>(), Vertical(24.0)))));

            Assert.Null(VariablesDoorRules.WarningOf(NoticesOf(Plan(Register(6.0), one, Vertical(6.5)))));
            Assert.Null(VariablesDoorRules.WarningOf(null));
        }

        // ------------------------------------------------------------------ P-L03-17: by hand and by variable, the same

        [Theory]
        [InlineData(PeralteToken, 0.0, false)]
        [InlineData(PeralteToken, -1.0, false)]
        [InlineData(PeralteToken, 0.5, true)]
        [InlineData(PeralteToken, 3.5, true)]
        [InlineData(PeralteToken, 4.0, false)]
        [InlineData(ToleranceToken, 0.0, false)]
        [InlineData(ToleranceToken, -1.0, false)]
        [InlineData(ToleranceToken, 0.5, false)]
        [InlineData(ToleranceToken, 3.5, false)]
        [InlineData(ToleranceToken, 4.0, true)]
        [InlineData(ClearanceToken, 0.0, true)]
        [InlineData(ClearanceToken, -1.0, false)]
        [InlineData(ClearanceToken, 0.5, true)]
        [InlineData(ClearanceToken, 3.5, true)]
        [InlineData(ClearanceToken, 4.0, true)]
        public void WhatBlocksByHandBlocksByVariable(string token, double value, bool written)
        {
            // A split front that keeps fitting with a peralte of 3.5 and a horizontal clearance of 4, and no further. A variable is always
            // greater than zero, so the rack reads «=V-100».
            var design = token == ToleranceToken
                ? Fixture.SplitDesign(Catalog, rest: 1.0, tolerance: 4.25)
                : Fixture.SplitDesign(Catalog);
            var property = PropertyId.Parse(token);
            var current = token == PeralteToken ? design.PostPeralte : token == ToleranceToken ? design.PalletTolerance : design.VerticalClearance;
            var source = BoundExpression.Binary(BoundBinaryOperator.Subtract,
                BoundExpression.Reference(SymbolId.ProjectVariable(V)), BoundExpression.Number(100.0));
            var linked = LinkedPropertyEditState.Expression(current, source);

            var draft = new SelectiveDraftEditor(Catalog);
            Assert.True(draft.LoadFrom(design, new Dictionary<PropertyId, LinkedPropertyEditState> { [property] = linked }, "Rack"), draft.LastError);
            var refusal = draft.AdmitLinked(property, linked, value);

            var document = Fixture.Rack(design, RackA, (token, V));
            document.PropertyValues[token] = SelectivePropertyValueDocument.FromExpression(source);
            var drawing = new[] { Fixture.View(document) };
            var register = Register(100.0 + current);
            var plan = Plan(register, drawing, Vertical(100.0 + value));
            var commit = plan.CanWrite ? Commit(plan, register, drawing) : null;

            Assert.True(written == (refusal == null), "By hand: " + (refusal ?? "admitted"));
            Assert.True(written == (commit != null && commit.IsReady), "By variable: " + (plan.Reason ?? commit?.Error ?? "written"));
        }

        [Theory]
        [InlineData("a cabecera")]
        [InlineData("the clear")]
        [InlineData("the parrillas")]
        public void WhatIsNoticedByVariableIsWhatTheReviewSaysOfTheSameValue(string rule)
        {
            var (token, variable, before, after) = rule switch
            {
                "a cabecera" => (ClearanceToken, V, 6.0, 24.0),
                "the clear" => (ClearanceToken, V, 6.0, 4.0),
                _ => (ToleranceToken, H, 4.0, 3.0),
            };
            SelectivePalletDesign With(double value) => rule switch
            {
                "a cabecera" => WithCabecera(Design(vertical: value)),
                "the clear" => WithDeflectors(Design(vertical: value)),
                _ => WithParrillas(Design(horizontal: value)),
            };
            SelectiveChangeState State(double value)
            {
                // The rows of the panel impose the depth of the fondo on the custom cabeceras of the system they get: they have their own.
                SelectiveRackSystem Resolved() => new SelectiveGeometryResolver().Resolve(With(value), Catalog);
                return new SelectiveChangeState(With(value), Resolved(), new[] { PropertyId.Parse(token) },
                    key => SelectiveSafetyRows.Build(Resolved(), Catalog).FirstOrDefault(row => row.DeflectorKey == key)?.Post);
            }

            var byHand = SelectiveChangeReview.Of(State(before), State(after), Context).NoticeText();
            Assert.NotNull(byHand);

            var plan = token == ClearanceToken
                ? Plan(Register(before), new[] { Drawn(With(before), RackA, (token, variable)) }, Vertical(after))
                : Plan(Register(6.0, before), new[] { Drawn(With(before), RackA, (token, variable)) }, Horizontal(after));

            Assert.Equal(new[] { new VariablesRackNotice(RackA, byHand, NameA) }, NoticesOf(plan));
        }
    }
}
