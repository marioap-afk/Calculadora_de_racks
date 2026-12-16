#nullable enable
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using RackCad.Application.Persistence;
using RackCad.Application.ProjectVariables;
using RackCad.Application.Systems.Shared;
using RackCad.Application.VentanaRackCad;
using RackCad.Domain.Systems.Shared;

using RackCad.UI.VentanaRackCad;
using Xunit;
using static RackCad.UI.Tests.SelectiveWindowFixtures;

namespace RackCad.UI.Tests
{
    /// <summary>
    /// I-74 Lote 05 (ADR-0057; CD-L03-25): «Guardar en biblioteca…» of a Selectivo keeps its links as their formulas are typed, and the template
    /// opens in the window with the links whose variables this drawing has, by their name; a link whose variable is missing enters with the
    /// number of the template and the window says so. Nothing of the template reaches the drawing.
    /// </summary>
    public sealed class RackCadTemplateLinksTests : IDisposable
    {
        private static readonly RackProjectStore Projects = new();
        private static readonly RackViewAddress[] Chosen = { RackViewAddress.Fondo(0), RackViewAddress.Whole(DimensionViewKind.Planta) };

        private readonly string _folder = Path.Combine(Path.GetTempPath(), "RackCadL05_" + Guid.NewGuid().ToString("N"));

        public RackCadTemplateLinksTests() => Directory.CreateDirectory(_folder);

        public void Dispose()
        {
            try
            {
                Directory.Delete(_folder, true);
            }
            catch (IOException)
            {
            }
            catch (UnauthorizedAccessException)
            {
            }
        }

        private string File(string name) => Path.Combine(_folder, name + RackProjectStore.FileExtension);

        /// <summary>A new Selectivo «Nave L05» with the peralte linked to A and the horizontal clearance to a formula of B, saved in the library.</summary>
        private SelectiveEditorViewModel SaveALinkedTemplate(DraftRig rig)
        {
            var editor = rig.New();
            editor.Name = "Nave L05";
            Enter(LinkableItem(editor, PeralteKey), "=A");
            Enter(LinkableItem(editor, ToleranceKey), "=B / 2");
            Assert.True(editor.Draft.IsLinked(ProjectPropertyIds.SelectivePostPeralte));
            Assert.True(editor.Draft.IsLinked(ProjectPropertyIds.SelectivePalletTolerance));

            editor.SaveToLibrary();
            rig.Window.Library.Save();
            Assert.True(System.IO.File.Exists(File("Nave L05")), rig.Window.ActionMessage);
            return editor;
        }

        /// <summary>«Abrir» of the template in the library, answered with that register.</summary>
        private static SelectiveEditorViewModel OpenTheTemplate(DraftRig rig, ProjectVariablesReadResult register)
        {
            var reads = rig.Door.Reads.Count;
            rig.Window.Library.OpenSelected();
            Assert.True(rig.Door.Reads.Count == reads + 1, "La plantilla no pidió las variables. " + rig.Window.ActionMessage);
            rig.Door.AnswerTheRead(register);
            return rig.Active();
        }

        [Fact]
        public void TheTemplateKeepsTheNumbersInForceAndTheFormulasOfItsLinks()
        {
            var rig = new DraftRig(library: _folder);
            var editor = SaveALinkedTemplate(rig);

            var saved = Projects.Load(File("Nave L05")).SelectiveRack;

            Assert.Equal(new Dictionary<string, string>
            {
                [ProjectPropertyIds.SelectivePalletToleranceToken] = "=B / 2",
                [ProjectPropertyIds.SelectivePostPeralteToken] = "=A",
            }, saved.TemplateFormulas);
            Assert.Null(saved.PropertyValues);
            Assert.Equal(SelectivePalletDesignDocument.CurrentSchemaVersion, saved.SchemaVersion);
            Assert.Equal((3.0, 2.0), (saved.PostPeralte, saved.PalletTolerance)); // what a version that does not know the formulas opens
            Assert.Equal(editor.Draft.PostPeralte, saved.PostPeralte);
        }

        [Fact]
        public void TheTemplateOpensLinkedWithTheValuesOfTheDrawingAndSaysWhatChanged()
        {
            var rig = new DraftRig(library: _folder);
            SaveALinkedTemplate(rig);

            var opened = OpenTheTemplate(rig, Holguras(a: 3.5, b: 5.0));

            Assert.True(opened.Draft.IsLinked(ProjectPropertyIds.SelectivePostPeralte));
            Assert.True(opened.Draft.IsLinked(ProjectPropertyIds.SelectivePalletTolerance));
            Assert.Equal((3.5, 2.5), (opened.Draft.PostPeralte, opened.Draft.PalletTolerance));
            Assert.Equal("=A", LinkableItem(opened, PeralteKey).Text);
            Assert.Contains("«Peralte del poste» pasó de 3 a 3.5 in.", opened.Message);
            Assert.Contains("«Holgura horizontal» pasó de 2 a 2.5 in.", opened.Message);
            Assert.False(rig.Window.ActionFailed);
        }

        [Fact]
        public void AVariableThatThisDrawingDoesNotHaveLeavesTheNumberOfTheTemplateAndSaysSo()
        {
            var rig = new DraftRig(library: _folder);
            SaveALinkedTemplate(rig);

            var opened = OpenTheTemplate(rig, Holguras(nameA: "Otra"));

            Assert.False(opened.Draft.IsLinked(ProjectPropertyIds.SelectivePostPeralte));
            Assert.True(opened.Draft.IsLinked(ProjectPropertyIds.SelectivePalletTolerance));
            Assert.Equal(3.0, opened.Draft.PostPeralte);
            Assert.Contains("«Peralte del poste» queda con 3 in: su fórmula «=A» nombra una variable que no existe en este dibujo.", opened.Message);

            // The field stays linkable: it is linked by hand as in any new rack.
            Enter(LinkableItem(opened, PeralteKey), "=Otra");
            Assert.True(opened.Draft.IsLinked(ProjectPropertyIds.SelectivePostPeralte));
        }

        /// <summary>
        /// The review of the lote: the links of a template come as an edit over its numbers, as those of a copy, so «Duplicar» keeps them and
        /// the copy is «Modificado» exactly when the template is; «Descartar» goes back to the numbers of the template.
        /// </summary>
        [Fact]
        public void TheLinksOfATemplateAreAnEditOverItsNumbersAsThoseOfACopy()
        {
            var rig = new DraftRig(library: _folder);
            SaveALinkedTemplate(rig);
            var opened = OpenTheTemplate(rig, Holguras(a: 3.5));
            Assert.True(opened.IsDirty);

            var copy = rig.Duplicate(rig.Window.Drafts.Last(), Holguras(a: 3.5));
            Assert.True(copy.IsDirty);
            Assert.True(copy.Draft.IsLinked(ProjectPropertyIds.SelectivePostPeralte));
            Assert.Equal(3.5, copy.Draft.PostPeralte);

            opened.Discard();
            Assert.False(opened.IsDirty);
            Assert.False(opened.Draft.IsLinked(ProjectPropertyIds.SelectivePostPeralte));
            Assert.Equal(3.0, opened.Draft.PostPeralte); // the number of the template
        }

        /// <summary>
        /// The review of the lote: a template that waited for the variables keeps the file it came from, so «Reemplazar» keeps what a later
        /// version wrote in it (UT-S10).
        /// </summary>
        [Fact]
        public void ATemplateThatWaitedForTheVariablesKeepsWhatItsFileHasThatThisVersionDoesNotKnow()
        {
            var rig = new DraftRig(library: _folder);
            SaveALinkedTemplate(rig);
            var path = File("Nave L05");
            var file = System.Text.Json.Nodes.JsonNode.Parse(System.IO.File.ReadAllText(path))!.AsObject();
            file["Futuro"] = "conservado";
            System.IO.File.WriteAllText(path, file.ToJsonString());

            var opened = OpenTheTemplate(rig, Holguras());
            opened.SaveToLibrary();
            rig.Window.Library.Save();
            rig.Window.Library.Replace();

            Assert.Contains("\"Futuro\"", System.IO.File.ReadAllText(path));
            Assert.Contains("conservado", System.IO.File.ReadAllText(path));
            Assert.Equal("=A", Projects.Load(path).SelectiveRack.TemplateFormulas![ProjectPropertyIds.SelectivePostPeralteToken]);
        }

        // ------------------------------------------------------------------ the texts of the guide of the Owner Validation

        private static ProjectVariablesReadResult Guide(double? tar, double hol = 8.0)
            => tar.HasValue ? Variables(Length(VarA, "TAR", tar.Value), Length(VarB, "HOL", hol)) : Variables(Length(VarB, "HOL", hol));

        private static SelectiveElementFieldItem RackWidth(SelectiveEditorViewModel vm)
            => Assert.IsType<SelectiveElementFieldItem>(Assert.Single(vm.Essentials.OfType<DynamicFieldItem>(), field => field.Key == "rWidth"));

        /// <summary>OV-01, OV-02, OV-04 and OV-05 of the guide, with its variables and the catalog of the window.</summary>
        [Fact]
        public void TheCasesOfTheGuideSayWhatTheGuideSays()
        {
            var rig = new DraftRig(library: _folder);
            var p = rig.New(Guide(42.0));
            p.Name = "P";
            Enter(RackWidth(p).Linked, "=TAR");
            Enter(LinkableItem(p, ToleranceKey), "=HOL / 2");
            p.SaveToLibrary();
            rig.Window.Library.SaveName = "Plantilla L05";
            rig.Window.Library.Save();
            Assert.Equal("Guardado en la biblioteca: «Plantilla L05.rackcad.json», con lo que ves en el editor (borrador incluido). No toca el dibujo.",
                rig.Window.ActionMessage);

            var opened = OpenTheTemplate(rig, Guide(44.0));
            Assert.Contains("Todavía no está en el dibujo.", opened.Message);
            Assert.Contains("«Ancho de tarima (8 celdas)» pasó de 42 a 44 in.", opened.Message);
            Assert.Equal(("=TAR", "44 in"), (RackWidth(opened).Linked.Text, RackWidth(opened).Linked.EffectiveText));
            Assert.Equal(("=HOL / 2", "4 in"), (LinkableItem(opened, ToleranceKey).Text, LinkableItem(opened, ToleranceKey).EffectiveText));

            Assert.Contains("«Ancho de tarima (8 celdas)» pasó de 42 a 40 in.", OpenTheTemplate(rig, Guide(40.0)).Message);

            var missing = OpenTheTemplate(rig, Guide(null));
            Assert.Contains("«Ancho de tarima (8 celdas)» queda con 42 in: su fórmula «=TAR» nombra una variable que no existe en este dibujo.", missing.Message);
            Assert.Equal("42", RackWidth(missing).Linked.Text);
            Assert.Equal("=HOL / 2", LinkableItem(missing, ToleranceKey).Text);
            Enter(RackWidth(missing).Linked, "=HOL");
            Assert.Equal("=HOL", RackWidth(missing).Linked.Text);
        }

        [Fact]
        public void NothingOfTheTemplateReachesTheDrawing()
        {
            var rig = new DraftRig(library: _folder);
            SaveALinkedTemplate(rig);
            var opened = OpenTheTemplate(rig, Holguras());

            Assert.Null(opened.Draft.SnapshotForWrite()!.Carrier?.TemplateFormulas);
            var sent = rig.Door.Writes.Count;
            opened.InsertWith(Chosen);
            Assert.True(rig.Door.Writes.Count == sent + 1, "La ventana no envió la inserción. " + opened.InsertViewBlockedText);

            var write = rig.Door.Writes.Last();
            Assert.Null(write.Carrier?.TemplateFormulas);
            Assert.DoesNotContain("TemplateFormulas", new SelectivePalletDesignStore().Serialize(write.Carrier!));
            Assert.True(SelectiveDoorInsertion.IsLinked(write));
        }
    }
}
