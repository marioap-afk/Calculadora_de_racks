#nullable enable
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json;
using RackCad.Application.Catalogs;
using RackCad.Application.CustomProperties;
using RackCad.Application.Persistence;
using RackCad.Application.ProjectVariables;
using RackCad.Application.Systems.Selective;
using RackCad.Application.Systems.Shared;
using RackCad.Application.VentanaRackCad;
using RackCad.Domain.Systems.Selective;
using RackCad.Domain.Systems.Shared;
using RackCad.UI.Editor;
using RackCad.UI.Systems.Selective;
using RackCad.UI.VentanaRackCad;
using Xunit;
using static RackCad.UI.Tests.SelectiveWindowFixtures;

namespace RackCad.UI.Tests
{
    /// <summary>
    /// I-74 Lote 03 (Proposal V3 §§6.3 to 6.5): a new rack with links, from the window to the drawing and back. The window is the real one, and
    /// every answer is the one the rules of the door give, in the order of the commands; only AutoCAD is missing.
    /// </summary>
    public class RackCadLinkedInsertionTests
    {
        private const string GivenName = "Selectivo 1"; // the automatic name of I-60
        private const string Low = "Cabeceras por debajo del nivel de carga superior";

        private static readonly RackViewAddress[] Chosen = { RackViewAddress.Fondo(0), RackViewAddress.Whole(DimensionViewKind.Planta) };
        private static readonly string[] Keys = { ToleranceKey, ClearanceKey, PeralteKey };

        private static RackCatalog Catalog => UiSupport.LoadCatalogSafe();

        private static SelectiveLinkedContext Context => SelectiveLinkedContext.Of(Catalog);

        private static RackCadDraftItem Only(DraftRig rig) => Assert.Single(rig.Window.Drafts);

        // ------------------------------------------------------------------ the commands, without AutoCAD

        private static RackSiblingView[] Drawn(string rackId, string name, string designJson) => new[] { RackEmbedDocument.ViewFrontal, RackEmbedDocument.ViewPlanta }
            .Select((view, i) => new RackSiblingView("DEF-" + i, new RackEmbedDocument
            {
                Kind = RackEmbedDocument.KindSelective, View = view, Section = view == RackEmbedDocument.ViewFrontal ? 0 : -1, Id = rackId, Name = name, Design = designJson,
            })).ToArray();

        // What AutoCAD embeds in every view of a request of a new rack (RackViewBatchProducts.SelectiveNew).
        private static string Embedded(SelectiveInsertionRequest request)
            => request.SealedDesignJson ?? Store.Serialize(SelectivePalletDesignDocument.From(request.Design, request.RackId, request.RackName));

        /// <summary>
        /// RACKSELECTIVONUEVO over the last write of the window: <paramref name="before"/> is the register it reads to decide, <paramref name="after"/>
        /// the one it reads once it placed <paramref name="views"/> of the two views. It returns the document of the drawing; null when it placed nothing.
        /// </summary>
        internal static string? Place(DraftRig rig, ProjectVariablesReadResult? before = null, ProjectVariablesReadResult? after = null, RackCatalog? products = null, int views = 2)
        {
            before ??= Holguras();
            after ??= before;
            products ??= Catalog;
            var write = rig.Door.Writes.Last();
            var context = SelectiveLinkedContext.Of(products);
            var name = string.IsNullOrWhiteSpace(write.Name) ? GivenName : write.Name;
            var plan = SelectiveDoorInsertion.PlanNewRack(write, false, products, before, name);
            if (!plan.CanInsert)
            {
                rig.Door.Respond(new RackDesignWritten(write.RequestId, write.RackId, false, plan.Reason, StaleDraft: plan.StaleDraft));
                return null;
            }

            var request = SelectiveDraftOutcome.NewRackRequest(write.RackId, name, write.Design, write.System, plan.Views, plan.SealedJson, products);
            Assert.Same(products, request.Products);
            var json = Embedded(request);
            var placed = Drawn(write.RackId, name, json).Take(views).ToArray();
            var answer = SelectiveDoorInsertion.AnswerForNewRack(write.RequestId, write.RackId, placed.Length, name);
            if (answer.Written) answer = answer with { Confirmed = RackDoorRules.ConfirmSelectiveInsertion(write.RequestId, write.RackId, placed, after, context, plan) };
            rig.Door.Respond(SelectiveDoorInsertion.WithMovedValue(answer, plan, after, context));
            return placed.Length == 0 ? null : json;
        }

        /// <summary>RACKSELECTIVOAPLICAR and RACKSELECTIVOINSERTAR over the last write of the window; it returns the document they leave.</summary>
        internal static string Apply(DraftRig rig, string drawn, ProjectVariablesReadResult? register = null, SelectiveLinkedContext? context = null)
        {
            register ??= Holguras();
            context ??= Context;
            var write = rig.Door.Writes.Last();
            var plan = RackDoorRules.PlanSelectiveApply(RackEmbedDocument.KindSelective, drawn, register, write, context);
            Assert.True(plan.CanWrite, plan.Reason);
            var name = string.IsNullOrWhiteSpace(write.Name) ? GivenName : write.Name;
            var done = LinkedPropertyReconciler.Reconcile(plan.Saved, write.Design, write.LinkedPropertyFinalStates, register, write.RackId, name, context);
            Assert.True(done.IsSuccess, done.Error);
            var json = Store.Serialize(done.Authored);
            var answer = write.Inserts
                ? SelectiveDoorInsertion.AnswerForInsert(write.RequestId, write.RackId, 2, 0, write.InsertViews.Count)
                : RackDoorRules.AnswerForApply(write.RequestId, write.RackId, 2, 0);
            rig.Door.Respond(answer with
            {
                Confirmed = RackDoorRules.ConfirmSelectiveWrite(write.RequestId, write.RackId, json, true, Drawn(write.RackId, name, json), register, context),
            });
            return json;
        }

        private static SelectiveEditorViewModel Inserting(DraftRig rig)
        {
            var editor = rig.Active();
            var sent = rig.Door.Writes.Count;
            editor.InsertWith(Chosen);
            Assert.True(rig.Door.Writes.Count == sent + 1, "La ventana no envió la inserción. " + editor.InsertViewBlockedText);
            return editor;
        }

        // ------------------------------------------------------------------ with links

        /// <summary>P-L03-23 and 24: the three fields of a rack made here reach the drawing linked, and the same editor goes on linking.</summary>
        [Fact]
        public void ALinkedRackIsInsertedConfirmedAndStaysLinkable()
        {
            var rig = new DraftRig();
            var editor = rig.New();
            foreach (var key in Keys) Enter(LinkableItem(editor, key), "=A");

            Inserting(rig);
            var drawn = Place(rig);

            Assert.True(drawn != null, editor.Message);
            Assert.StartsWith("AutoCAD insertó el rack nuevo «Selectivo 1» con 2 vistas.", editor.Message);
            Assert.Equal((false, false, "Limpio", GivenName), (editor.IsNewRack, editor.IsDirty, editor.StatusText, editor.Name));
            Assert.Empty(rig.Window.Drafts);
            Assert.Equal(3, Store.Deserialize(drawn!)!.PropertyValues.Count);

            // It is a rack of the drawing as any other: its fields keep the variables, and «Actualizar» writes another link.
            foreach (var key in Keys) Assert.Equal(("=A", true, 3.0), (LinkableItem(editor, key).Text, LinkedState(editor, key).IsReference, ValueOf(editor, key)));
            Enter(LinkableItem(editor, ToleranceKey), "=B");
            editor.RequestWrite();
            Apply(rig, drawn!);
            Assert.Equal((false, 4.0), (editor.IsDirty, ValueOf(editor, ToleranceKey)));
            Assert.Equal(VariableId.Parse(VarB), LinkedState(editor, ToleranceKey).Source.VariableId);
        }

        /// <summary>P-L03-36: drawn with a value that is no longer the one in force, the rack is not clean and the window names it.</summary>
        [Fact]
        public void AValueThatMovedBetweenPlacingAndReadingIsNotClean()
        {
            var rig = new DraftRig();
            var editor = rig.New();
            Enter(LinkableItem(editor, ToleranceKey), "=A");

            Inserting(rig);
            var drawn = Place(rig, Holguras(), after: Holguras(a: 3.5));
            Assert.NotNull(drawn);

            Assert.Contains("El rack está dibujado con el valor anterior de «Holgura horizontal». Pulsa «Volver a leer del dibujo»", editor.Message);
            Assert.True(editor.MessageIsError);
            Assert.Equal((false, true, false), (editor.IsNewRack, editor.IsDirty, editor.OffersReopen));

            // I-95 (G7): the window offers the read; nothing is read or written until it is asked.
            Assert.Equal((true, true, false), (editor.DrawingChange.HasNotice, editor.DrawingChange.CanReread, editor.DrawingChange.IsChanged));
            Assert.Contains("Una variable cambió mientras se colocaba el rack", editor.DrawingChange.Text);
            Assert.Empty(rig.Door.Openings);

            // The read opens it with the value in force, clean, and «Actualizar» draws it without another change.
            editor.DrawingChange.Reread();
            var asked = Assert.Single(rig.Door.Openings);
            Assert.Equal(editor.RackId, asked.RackId);
            rig.Door.AnswerTheOpening(RackDoorRules.AnswerForSelectiveOpen(asked.RequestId, asked.RackId, RackEmbedDocument.KindSelective, drawn!, Holguras(a: 3.5), Context));
            var read = rig.Window.ActiveSelectiveEditor;
            Assert.True(read != null, rig.Window.ActionMessage);
            Assert.NotSame(editor, read);
            Assert.Equal((3.5, false, true), (ValueOf(read!, ToleranceKey), read!.IsDirty, read.CanUpdate));
            Assert.Equal(RackEditorDrawingChange.OldValueText, read.DrawingChange.Text);

            var writes = rig.Door.Writes.Count;
            read.RequestWrite();
            Assert.Equal(writes + 1, rig.Door.Writes.Count);
            Apply(rig, drawn!, Holguras(a: 3.5));
            Assert.Equal((false, false), (read.DrawingChange.HasNotice, read.CanUpdate));
        }

        /// <summary>P-L03-23, 46 and 47: nothing is placed with another value or other products; opened again, the same draft goes in.</summary>
        [Theory]
        [InlineData("value")]
        [InlineData("products")]
        public void ARefusedInsertionKeepsTheDraftAndReopeningLetsItIn(string changed)
        {
            var products = Catalog;
            var rig = new DraftRig(() => products);
            var editor = rig.New();
            Enter(LinkableItem(editor, ToleranceKey), "=A");
            var now = changed == "value" ? Holguras(a: 3.5) : Holguras();
            if (changed == "products") products = new JsonRackCatalogProvider(CatalogDirectory.Resolve() + Path.DirectorySeparatorChar).Load(); // the same files, read again
            Assert.Equal(changed == "products", !ReferenceEquals(products, Catalog));

            Inserting(rig);
            Assert.Null(Place(rig, now, products: products));

            Assert.Contains(changed == "value" ? "«Holgura horizontal» cambió desde que se abrió el borrador." : "Los productos cambiaron desde que se abrió el borrador.", editor.Message);
            Assert.EndsWith("No se insertó nada.", editor.Message);
            Assert.Equal((true, true), (editor.IsNewRack, LinkableItem(editor, ToleranceKey).IsLinked));
            Assert.True(Only(rig).CanReopen);

            rig.Reopen(Only(rig), now);
            var again = Inserting(rig);
            Assert.NotSame(editor, again);
            Assert.True(Place(rig, now, products: products) != null, again.Message);
            Assert.Equal((false, "Limpio", changed == "value" ? 3.5 : 3.0), (again.IsNewRack, again.StatusText, again.Draft.PalletTolerance));
        }

        /// <summary>P-L03-41: what this version does not know, and the literal under the link, go from the draft to its copy and to the drawing.</summary>
        [Fact]
        public void UnknownDataSurvivesDuplicatingInsertingAndReopening()
        {
            static Dictionary<string, JsonElement> Unknown(string value) => new() { ["deOtraVersion"] = JsonSerializer.SerializeToElement(value) };
            static string? Kept(IDictionary<string, JsonElement>? data) => data != null && data.TryGetValue("deOtraVersion", out var value) ? value.GetString() : null;

            var rig = new DraftRig();
            var original = rig.New();
            var literal = original.Draft.PalletTolerance;
            var carrier = SelectivePalletDesignDocument.From(original.Draft.Design!, original.RackId, null);
            carrier.ExtensionData = Unknown("raíz");
            original.Draft.SetCarrier(carrier);
            Enter(LinkableItem(original, ToleranceKey), "=A");

            rig.Duplicate(Only(rig));
            rig.Reopen(rig.Window.ActiveDraft);
            var copy = Inserting(rig);
            var drawn = Place(rig);
            Assert.True(drawn != null, copy.Message);

            var document = Store.Deserialize(drawn!)!;
            Assert.Equal((copy.RackId, "raíz", literal), (document.Id, Kept(document.ExtensionData), document.PalletTolerance));
            Assert.NotEqual(original.RackId, document.Id);

            // And «Actualizar» of the rack of the drawing keeps it too.
            Enter(LinkableItem(copy, ToleranceKey), "=B");
            copy.RequestWrite();
            Assert.Equal("raíz", Kept(Store.Deserialize(Apply(rig, drawn!))!.ExtensionData));
        }

        /// <summary>P-L03-24: with no view the draft is still new, with its links; with some, the rack of those views is confirmed.</summary>
        [Theory]
        [InlineData(0)]
        [InlineData(1)]
        public void AnInterruptedPlacementIsReadBack(int placed)
        {
            var rig = new DraftRig();
            var editor = rig.New();
            Enter(LinkableItem(editor, ToleranceKey), "=A");

            Inserting(rig);
            var drawn = Place(rig, views: placed);

            Assert.StartsWith(placed == 0 ? "AutoCAD no insertó el rack nuevo" : "AutoCAD insertó el rack nuevo «Selectivo 1» con 1 vista.", editor.Message);
            Assert.Equal((placed == 0, placed == 0 ? "Modificado" : "Limpio"), (editor.IsNewRack, editor.IsDirty ? "Modificado" : editor.StatusText));
            Assert.Equal(("=A", 3.0), (LinkableItem(editor, ToleranceKey).Text, editor.Draft.PalletTolerance));
            Assert.Equal(placed == 0, drawn == null);
            if (placed == 0) Assert.False(Only(rig).CanReopen);
        }

        // ------------------------------------------------------------------ without links

        /// <summary>P-L03-26: without links the request of both windows is the one of before: no document of its own, and the drawing gets the same one.</summary>
        [Theory]
        [InlineData("window")]
        [InlineData("classic")]
        public void WithoutLinksTheRequestIsTheSameFromTheWindowAndTheClassic(string from)
        {
            SelectiveInsertionRequest request;
            if (from == "window")
            {
                var rig = new DraftRig();
                rig.New();
                Inserting(rig);
                var write = Assert.Single(rig.Door.Writes);
                var plan = SelectiveDoorInsertion.PlanNewRack(write, false, Catalog, null, GivenName); // the register is not even read
                Assert.True(plan.CanInsert, plan.Reason);
                Assert.Null(plan.SealedJson);
                request = SelectiveDraftOutcome.NewRackRequest(write.RackId, write.Name, write.Design, write.System, plan.Views, plan.SealedJson, Catalog);
            }
            else
            {
                request = (SelectiveInsertionRequest)StaTestRunner.Run(() =>
                {
                    var window = SelectiveWindowTestSupport.Open(canInsertInAutoCad: true);
                    EditorWindowTestSupport.ClickByContent(window, "Insertar frontal");
                    return window.InsertionRequest;
                });
                Assert.Null(request.Products);
            }

            Assert.Null(request.SealedDesignJson);
            var defaults = SelectivePalletDesignDocument.From(SelectiveDraftEditor.CreateNew(Catalog).Design, request.RackId, request.RackName);
            Assert.Equal(Store.Serialize(defaults), Embedded(request));
            Assert.Null(Store.Deserialize(Embedded(request))!.PropertyValues);
            Assert.Equal(SelectivePalletDesignDocument.CurrentSchemaVersion, defaults.SchemaVersion);
        }

        // ------------------------------------------------------------------ the notices

        // SEL-1 linked to «Holgura estándar» (10 in) with a custom cabecera of 180 in on that post of F1: at 24 in its last level is higher.
        internal static VariablesDoorRead WithCabeceraOn(int post, long requestId, double standard = 10.0)
        {
            var design = Structure();
            while (design.PostCabeceras.Count < post) design.PostCabeceras.Add(null);
            design.PostCabeceras.Add(Custom(180.0));
            return new VariablesDoorRead(requestId, true, Variables(Length(VarId, "Holgura estándar", standard)),
                new[] { ProjectVariableScanEntry.Selective("D1", RackId, Store.Deserialize(Authored(design, bound: true)), 1) },
                new CustomPropertiesStore().Read(CustomPropertiesPayload.Absent()), null);
        }

        // RACKVARIABLESAPLICAR over the last write of the page: it plans with one read, and writes only when the read of the transaction is the same.
        private static void WriteVariables(DraftRig rig, VariablesDoorRead planned, VariablesDoorRead? reRead = null)
        {
            var write = rig.Door.VariablesWrites.Last();
            var plan = VariablesDoorRules.PlanWrite(planned.Registry, planned.Entries, planned.ProjectProperties, write, Context);
            Assert.True(plan.CanWrite, plan.Reason);
            Assert.NotEmpty(plan.Notices);
            var last = reRead ?? planned;
            var commit = RegistryCommit.Prepare(plan.Variables, last.Registry, last.Entries, Catalog);
            Assert.Equal(reRead != null, commit.IsBlocked);
            rig.Door.Respond(commit.IsBlocked
                ? new VariablesDoorWritten(write.RequestId, false, "No se escribió nada: " + commit.Error)
                : VariablesDoorRules.AnswerForWrite(write.RequestId, true, plan.RedrawnRackIds, 2, false, null, plan.Notices, plan.ChangesRegistry));
        }

        /// <summary>P-L03-22: a plan that was not written leaves no notice, and the next one measures the drawing of its moment.</summary>
        [Fact]
        public void ADiscardedPlanLeavesNoNoticeAndPlanningAgainMeasuresAgain()
        {
            var rig = new DraftRig();
            rig.Window.ShowPage(RackCadWindowPage.Variables);
            rig.Door.AnswerWith(WithCabeceraOn(1, rig.Door.Reads.Last().RequestId));
            var page = rig.Window.VariablesPage!;
            Assert.True(page.IsLoaded, page.Message);
            page.InspectorDefinition = "24";
            page.CommitInspectorDefinition();

            page.RequestWrite();
            WriteVariables(rig, WithCabeceraOn(1, 0), reRead: WithCabeceraOn(1, 0, standard: 11.0)); // the register changed while it wrote
            Assert.StartsWith("No se escribió nada: ", page.Message);
            Assert.DoesNotContain("abecera", page.Message);
            Assert.Equal("Modificado", page.StatusText);

            page.RequestWrite();
            WriteVariables(rig, WithCabeceraOn(0, 0)); // now the cabecera is on another post
            Assert.Contains(Low + ": F1, Poste 1 (180 in;", page.Message);
            Assert.DoesNotContain("Poste 2", page.Message);
            Assert.Equal(page.Message!.IndexOf(Low, StringComparison.Ordinal), page.Message.LastIndexOf(Low, StringComparison.Ordinal));
        }

        /// <summary>P-L03-21: the change said the notice in the bar; inserting the rack, updating it and inserting another view do not say it again.</summary>
        [Fact]
        public void UpdateInsertViewAndNewDoNotRepeatTheNotice()
        {
            var design = Structure();
            design.PostCabeceras.Add(null);
            design.PostCabeceras.Add(Custom(144.0));
            var rig = new DraftRig();
            var editor = rig.Template(design);

            void Raise(string levels)
            {
                Write(Field(editor.Essentials, "rLevels"), levels);
                Assert.Contains(Low, editor.Message);
            }

            void Quiet(string start)
            {
                Assert.StartsWith(start, editor.Message);
                Assert.DoesNotContain("Cabeceras ", editor.Message);
                Assert.DoesNotContain(SelectiveChangeReview.UnverifiedText, editor.Message);
                Assert.DoesNotContain("Cabeceras ", rig.Window.ActionMessage ?? string.Empty);
                Assert.Equal("Limpio", editor.StatusText);
            }

            Raise("5");
            Inserting(rig);
            var drawn = Place(rig);
            Quiet("AutoCAD insertó el rack nuevo");

            Raise("6");
            editor.RequestWrite();
            drawn = Apply(rig, drawn!);
            Quiet("AutoCAD redibujó 2 vistas del rack con el borrador");

            Raise("7");
            editor.InsertWith(RackViewAddress.Post(0));
            Assert.True(rig.Door.Writes.Last().Inserts, editor.InsertViewBlockedText);
            Apply(rig, drawn);
            Quiet("AutoCAD redibujó 2 vistas del rack con el borrador e insertó");
        }

        /// <summary>AR-L03-24: a rack that «Variables» redrew is not written over by what the window kept of it without asking first.</summary>
        [Fact]
        public void TheDraftAsksBeforeWritingOverWhatVariablesRedrew()
        {
            var rig = new DraftRig();
            var editor = rig.Edit(Authored(Structure(), tolerance: LinkedTo(VarA)), Holguras(), Context);
            rig.ChangeAVariable("5").RequestWrite();
            rig.Door.AnswerTheVariablesWrite(register: true, RackId);
            rig.Door.AnswerTheRead(Holguras(a: 5.0)); // the page reads again what it wrote
            Assert.True(editor.DrawingChange.IsChanged);

            Write(Field(editor.CellFields, "cHeight"), "72");
            editor.RequestWrite();
            Assert.Empty(rig.Door.Writes);
            Assert.True(editor.DrawingChange.IsConfirmingUpdate);
            Assert.StartsWith("¿Escribir el borrador encima de lo que hay ahora en el dibujo?", editor.DrawingChange.ConfirmText);

            editor.DrawingChange.CancelUpdate();
            Assert.Empty(rig.Door.Writes);
            editor.RequestWrite();
            editor.DrawingChange.ConfirmUpdate();
            Assert.Equal(RackId, Assert.Single(rig.Door.Writes).RackId);
        }
    }
}
