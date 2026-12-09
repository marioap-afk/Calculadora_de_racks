#nullable enable
using System;
using System.Collections.Generic;
using System.Linq;
using RackCad.Application.Expressions;
using RackCad.Application.Persistence;
using RackCad.Application.ProjectVariables;
using RackCad.Application.RackFrames;
using RackCad.Application.Systems.Selective;
using RackCad.Application.VentanaRackCad;
using RackCad.Domain.RackFrames;
using RackCad.Domain.Systems.Selective;
using RackCad.UI.VentanaRackCad;
using Xunit;

namespace RackCad.UI.Tests
{
    /// <summary>
    /// The Selectivo racks of the tests of the editor of the window (Selectivo E1-B): generic sample values of the classic editor, no data
    /// of a client. The racks open as the door reads them (<see cref="RackDoorRules.AnswerForSelectiveOpen"/>), so the editor starts from
    /// exactly what RACKSELECTIVOABRIR would give it.
    /// </summary>
    internal static class SelectiveWindowFixtures
    {
        public const string PostId = "POSTE_OMEGA_ATORNILLABLE_CON_TROQUEL_GOTA_DE_AGUA";
        public const string BeamId = "LARGUERO_ESCALON_CAL14_3_REMACHES";
        public const string RackId = "SEL-1";
        public const string VarId = "8a1d4e77-2c93-4b60-8f15-6e0b93a7c221";

        public static readonly PropertyId Clearance = ProjectPropertyIds.SelectiveVerticalClearance;
        public static readonly PropertyId Tolerance = ProjectPropertyIds.SelectivePalletTolerance;
        public static readonly SelectivePalletDesignStore Store = new SelectivePalletDesignStore();

        public static SelectiveMatrixPosition P(int front, int level) => new SelectiveMatrixPosition(front, level);

        public static SelectiveCell Cell(double frente = 42.0, double alto = 60.0, int count = 2)
            => new SelectiveCell { Pallet = new Tarima { Frente = frente, Alto = alto }, PalletCount = count, BeamId = BeamId, BeamPeralte = 4.0 };

        public static SelectiveBayDesign Bay(int levels, bool floor = false, double frente = 42.0, double alto = 60.0)
        {
            var bay = new SelectiveBayDesign { FloorBeam = floor, FloorBeamRiseOverride = 4.0 };
            for (var level = 0; level < levels; level++) bay.Levels.Add(Cell(frente, alto));
            return bay;
        }

        /// <summary>One fondo: F1 with 3 levels and «Larguero a piso», F2 with 2 levels on the floor; an own peralte on P1.</summary>
        public static SelectivePalletDesign Structure()
        {
            var design = new SelectivePalletDesign
            {
                PostId = PostId, PostPeralte = 3.0, PalletTolerance = 4.0, VerticalClearance = 6.0, FloorBeamRise = 4.0,
                PalletDepth = 48.0, DepthCount = 1, DrawBasePlate = true,
            };
            design.Bays.Add(Bay(3, floor: true, frente: 40.0));
            design.Bays.Add(Bay(2, frente: 44.0, alto: 55.0));
            foreach (var peralte in new[] { 5.0, 0.0, 0.0 }) design.PostPeraltes.Add(peralte);
            design.CabeceraFondoOverrides.Add(0.0);
            return design;
        }

        /// <summary>Two fondos: fondo 1 as <see cref="Structure"/> (48 in deep); fondo 2 has three fronts of 3 levels and is 40 in deep.</summary>
        public static SelectivePalletDesign TwoFondos()
        {
            var design = Structure();
            design.DepthCount = 2;
            design.SeparatorLengths.Add(10.0);
            design.ExtraFondoBays.Add(new List<SelectiveBayDesign> { Bay(3, floor: true, frente: 40.0), Bay(3, frente: 44.0, alto: 55.0), Bay(3) });
            design.ExtraFondoDepths.Add(40.0);
            design.CabeceraFondoOverrides.Add(0.0);
            design.PostPeraltes.Add(0.0);
            return design;
        }

        /// <summary>
        /// <see cref="TwoFondos"/> with a custom cabecera on P1 of fondo 2 that keeps the depth it was made with (42 in), not the rule of its
        /// fondo (40 − 6 = 34 in), as an older document can carry it: the rack of <c>FewerFondosThatDropACustomCabeceraSayItToo</c>. The BOM
        /// imposes the rule on it in place when it reads it (I-01 of the review of the polish of the entrega 1).
        /// </summary>
        public static SelectivePalletDesign TwoFondosWithACustomCabeceraOutOfItsRule()
        {
            var design = TwoFondos();
            design.ExtraFondoPostCabeceras.Add(new List<RackFrameConfiguration> { Custom(96.0) });
            return design;
        }

        public static ProjectVariablesReadResult Register(double value)
        {
            var document = ProjectVariablesDocument.CreateNew();
            document.Variables = new List<ProjectVariableDocument>
            {
                new ProjectVariableDocument
                {
                    VariableId = VarId,
                    Name = "Holgura estándar",
                    Type = VariableType.Length.ToString(),
                    Definition = new ProjectVariableDefinitionDocument { Kind = "literal", Value = value },
                },
            };
            return ProjectVariablesReadResult.Readable(document);
        }

        // ---- I-74: the post peralte linkable in the window (Proposal V5 §4) -------------------------------------------------------

        public static readonly PropertyId Peralte = ProjectPropertyIds.SelectivePostPeralte;

        /// <summary>Generic project variables of length for the peralte (no data of a client).</summary>
        public const string VarA = "3f6c1a20-5b7e-4c1d-9a2e-0c4b8d7e1f0a";
        public const string VarB = "3f6c1a20-5b7e-4c1d-9a2e-0c4b8d7e1f0b";
        public const string VarMissing = "3f6c1a20-5b7e-4c1d-9a2e-0c4b8d7e1fff";

        /// <summary>A variable of length with a literal value.</summary>
        public static ProjectVariableDocument Length(string id, string name, double value) => new ProjectVariableDocument
        {
            VariableId = id,
            Name = name,
            Type = VariableType.Length.ToString(),
            Definition = new ProjectVariableDefinitionDocument { Kind = "literal", Value = value },
        };

        /// <summary>A variable of length defined by a formula.</summary>
        public static ProjectVariableDocument Length(string id, string name, BoundExpression expression) => new ProjectVariableDocument
        {
            VariableId = id,
            Name = name,
            Type = VariableType.Length.ToString(),
            Definition = new ProjectVariableDefinitionDocument { Kind = "expression", Expression = expression },
        };

        /// <summary>A register with those variables.</summary>
        public static ProjectVariablesReadResult Variables(params ProjectVariableDocument[] variables)
        {
            var document = ProjectVariablesDocument.CreateNew();
            document.Variables = variables.ToList();
            return ProjectVariablesReadResult.Readable(document);
        }

        /// <summary>The register of the tests of the peralte: «Holgura estándar» (10 in), A (3 in) and B (4 in), all lengths.</summary>
        public static ProjectVariablesReadResult Peraltes(double a = 3.0, double b = 4.0, string nameA = "A", string nameB = "B")
            => Variables(Length(VarId, "Holgura estándar", 10.0), Length(VarA, nameA, a), Length(VarB, nameB, b));

        public static BoundExpression Ref(string variableId) => BoundExpression.Reference(SymbolId.ProjectVariable(variableId));

        /// <summary>The formula «=A * 1» over that variable.</summary>
        public static BoundExpression TimesOne(string variableId) => BoundExpression.Binary(BoundBinaryOperator.Multiply, Ref(variableId), BoundExpression.Number(1));

        /// <summary>The entry of the peralte that links it to that variable, as the drawing holds it.</summary>
        public static SelectivePropertyValueDocument LinkedTo(string variableId) => SelectivePropertyValueDocument.ToProjectVariable(variableId);

        /// <summary>The editor of the window over a Selectivo of the drawing whose peralte can be linked (the register of the peralte by default).</summary>
        public static SelectiveEditorViewModel Linkable(SelectivePalletDesign? design = null, ProjectVariablesReadResult? register = null,
            SelectivePropertyValueDocument? peralte = null, Action<SelectiveEditorViewModel>? update = null)
            => SelectiveEditor(design, update, register: register ?? Peraltes(), linkable: true, peralte: peralte);

        /// <summary>«Lo esencial» › «Peralte del poste» of the editor, as the linkable field of the window.</summary>
        public static SelectiveLinkedFieldItem PeralteItem(SelectiveEditorViewModel editor)
            => Assert.IsType<SelectiveLinkedFieldItem>(Assert.Single(editor.Essentials, f => f is SelectiveLinkedFieldItem || f is DynamicFieldItem { Key: "peralte" }));

        /// <summary>«Lo esencial» › «Peralte del poste» of the editor, as a field that only takes a number.</summary>
        public static DynamicFieldItem LiteralPeralte(SelectiveEditorViewModel editor)
        {
            Assert.Empty(editor.Essentials.OfType<SelectiveLinkedFieldItem>());
            return Field(editor.Essentials, "peralte");
        }

        /// <summary>Types the text in the linkable field and confirms it with Enter.</summary>
        public static void Enter(SelectiveLinkedFieldItem item, string text)
        {
            item.Type(text);
            Assert.True(item.CommitByEnter(), item.Error);
        }

        /// <summary>The final state of the peralte the editor would send now.</summary>
        public static LinkedPropertyEditState PeralteState(SelectiveEditorViewModel editor) => editor.Draft.SnapshotForWrite()!.LinkedPropertyFinalStates[Peralte];

        /// <summary>
        /// <see cref="Structure"/> with F2 split in two loaded tramos, the last one with <paramref name="rest"/> in of room left at 3 in of
        /// peralte; at 4 in the intermediate post takes 1 in more and that «medio frente» no longer fits.
        /// </summary>
        public static SelectivePalletDesign SplitSecondFront(double rest)
        {
            var probe = SelectiveEditor();
            var fit = SelectiveSegmentFit.Of(probe.Draft.System!, probe.Draft.Catalog, new[] { 0 }, 1, new[] { 10.0 }, 2);
            var design = Structure();
            design.Bays[1].Segments.Add(new SelectiveSegment { Length = fit.Width - fit.PostOverhead - rest, Loaded = true });
            design.Bays[1].Segments.Add(new SelectiveSegment { Length = 0.0, Loaded = true });
            return design;
        }

        /// <summary><see cref="Structure"/> as a structural bolted rack, as the editor of the window leaves it when that type is chosen.</summary>
        public static SelectivePalletDesign Structural()
        {
            var vm = SelectiveEditor();
            Choice(vm.Essentials, "headerConstruction").SelectedValue = nameof(FrameConstruction.StructuralBolted);
            Assert.Equal(FrameConstruction.StructuralBolted, vm.Draft.HeaderConstruction);
            return vm.Draft.Design!;
        }

        /// <summary>
        /// The authored document of the rack in the drawing; bound = the vertical clearance governed by the project variable; peralte = the
        /// entry of the post peralte (I-74), as the drawing holds it.
        /// </summary>
        public static string Authored(SelectivePalletDesign design, bool bound = false, SelectivePropertyValueDocument? peralte = null)
        {
            var document = SelectivePalletDesignDocument.From(design, RackId, "Selectivo A");
            if (bound || peralte != null)
            {
                document.PropertyValues = new Dictionary<string, SelectivePropertyValueDocument>();
                if (bound) document.PropertyValues[ProjectPropertyIds.SelectiveVerticalClearanceToken] = SelectivePropertyValueDocument.ToProjectVariable(VarId);
                if (peralte != null) document.PropertyValues[ProjectPropertyIds.SelectivePostPeralteToken] = peralte;
                if (document.SchemaVersion == SelectivePalletDesignDocument.CurrentSchemaVersion)
                    document.SchemaVersion = SelectivePalletDesignDocument.PromotedSchemaVersion;
            }

            return Store.Serialize(document);
        }

        /// <summary>
        /// What RACKSELECTIVOABRIR answers for that rack (the rule of the door, as the command runs it). I-74: linkable keeps the options of
        /// the post peralte the door reads (Proposal V5 §4); without it the read carries none, and the editor offers the field as before.
        /// </summary>
        public static SelectiveDesignRead Read(long requestId, string rackId, SelectivePalletDesign? design = null, bool bound = false, ProjectVariablesReadResult? register = null,
            bool linkable = false, SelectivePropertyValueDocument? peralte = null)
        {
            var read = RackDoorRules.AnswerForSelectiveOpen(requestId, rackId, RackEmbedDocument.KindSelective, Authored(design ?? Structure(), bound, peralte),
                register ?? (bound ? Register(10.0) : ProjectVariablesReadResult.Absent()));
            Assert.True(read.Opens, read.Reason);
            return linkable ? read : read with { PostPeralteOptions = null };
        }

        /// <summary>The editor of the window over that rack, opened as the window opens it.</summary>
        public static SelectiveEditorViewModel SelectiveEditor(SelectivePalletDesign? design = null, Action<SelectiveEditorViewModel>? update = null, bool bound = false,
            IReadOnlyList<string>? dimensionStyles = null, bool linkable = false, ProjectVariablesReadResult? register = null, SelectivePropertyValueDocument? peralte = null)
            => Editor(Read(1, RackId, design, bound, register, linkable, peralte), update, dimensionStyles);

        /// <summary>The editor of the window over a read, opened as the window opens it (I-74: with the observation of the opening).</summary>
        public static SelectiveEditorViewModel Editor(SelectiveDesignRead read, Action<SelectiveEditorViewModel>? update = null, IReadOnlyList<string>? dimensionStyles = null)
        {
            var draft = new SelectiveDraftEditor(UiSupport.LoadCatalogSafe());
            Assert.True(draft.LoadFrom(read.EffectiveDesign()!, read.LinkedPropertyStates, read.Name, read.LinkedVariableNames), draft.LastError);
            draft.SetOpening(read.Opening);
            return new SelectiveEditorViewModel(draft, RackId, update ?? (_ => { }), read, dimensionStyles);
        }

        /// <summary>
        /// I-74 (Proposal V5 §6.3): the confirmed read of a write, as <see cref="RackDoorRules.ConfirmSelectiveWrite"/> gives it when the
        /// views re-read hold what was persisted: what RACKSELECTIVOABRIR answers over the reconciliation of what was sent. With
        /// <paramref name="name"/>, the drawing holds another name; register = the one the half reconciled with («Holgura estándar» by default).
        /// </summary>
        public static SelectiveDesignRead Confirmed(SelectiveDoorWrite write, ProjectVariablesReadResult? register = null, bool linkable = false, string? name = null)
            => Confirmed(write.RequestId, write.RackId, write.Name, write.Design, write.LinkedPropertyFinalStates, register, linkable, name);

        /// <summary>The confirmed read of what the editor would send now (for the tests that answer the editor without a door).</summary>
        public static SelectiveDesignRead Confirmed(SelectiveEditorViewModel editor, ProjectVariablesReadResult? register = null, bool linkable = false, string? name = null)
        {
            var snapshot = editor.Draft.SnapshotForWrite();
            Assert.NotNull(snapshot);
            return Confirmed(1, editor.RackId, snapshot!.Name, snapshot.Design, snapshot.LinkedPropertyFinalStates, register, linkable, name);
        }

        private static SelectiveDesignRead Confirmed(long requestId, string rackId, string? sentName, SelectivePalletDesign design,
            IReadOnlyDictionary<PropertyId, LinkedPropertyEditState>? finals, ProjectVariablesReadResult? register, bool linkable, string? name)
        {
            var registry = register ?? Register(10.0);
            var read = RackDoorRules.AnswerForSelectiveOpen(requestId, rackId, RackEmbedDocument.KindSelective,
                Persisted(rackId, sentName, design, finals, registry, name), registry);
            Assert.True(read.Opens, read.Reason);
            return linkable ? read : read with { PostPeralteOptions = null };
        }

        /// <summary>The authored JSON the drawing holds after that write: the reconciliation of what was sent (I-74).</summary>
        public static string Persisted(SelectiveDoorWrite write, ProjectVariablesReadResult? register = null)
            => Persisted(write.RackId, write.Name, write.Design, write.LinkedPropertyFinalStates, register ?? Register(10.0), null);

        private static string Persisted(string rackId, string? sentName, SelectivePalletDesign design,
            IReadOnlyDictionary<PropertyId, LinkedPropertyEditState>? finals, ProjectVariablesReadResult registry, string? name)
        {
            var reconciled = LinkedPropertyReconciler.Reconcile(SelectivePalletDesignDocument.From(design, rackId, sentName), design,
                finals ?? new Dictionary<PropertyId, LinkedPropertyEditState>(), registry, rackId, name ?? sentName);
            Assert.True(reconciled.IsSuccess, reconciled.Error);
            return Store.Serialize(reconciled.Authored);
        }

        /// <summary>A custom cabecera of the post of the rack, as the configurator gives it.</summary>
        public static RackFrameConfiguration Custom(double height)
            => new RackFrameConfigurationFactory(UiSupport.LoadCatalogSafe()).Build(RackFrameTemplateCatalog.FindStandardOrDefault(), PostId, height, 42.0);

        public static DynamicFieldItem Field(IEnumerable<object> fields, string key) => fields.OfType<DynamicFieldItem>().Single(f => f.Key == key);

        public static SelectiveChoiceItem Choice(IEnumerable<object> fields, string key) => fields.OfType<SelectiveChoiceItem>().Single(f => f.Key == key);

        public static void Write(DynamicFieldItem field, string text)
        {
            field.Text = text;
            field.Commit();
        }

        public static string Json(SelectivePalletDesign? design) => Store.Serialize(SelectivePalletDesignDocument.From(design!, null, null));
    }
}
