#nullable enable
using System;
using System.IO;
using System.Linq;
using RackCad.Application.Persistence;
using RackCad.Application.ProjectVariables;
using RackCad.Application.VentanaRackCad;
using RackCad.UI.VentanaRackCad;
using Xunit;
using static RackCad.UI.Tests.DynamicLinkFieldsTests;
using static RackCad.UI.Tests.SelectiveWindowFixtures;

namespace RackCad.UI.Tests
{
    /// <summary>
    /// I-74 Lote 16 (decision 12 of the Owner; ADR-0057): «Guardar en biblioteca…» of a Dinámico keeps its links as their formulas are typed,
    /// and the design opens in the window with the ones whose variables this drawing has, by their name, as a Selectivo does.
    /// </summary>
    public sealed class DynamicLibraryLinksTests : IDisposable
    {
        private readonly string _folder = Path.Combine(Path.GetTempPath(), "RackCadL16_" + Guid.NewGuid().ToString("N"));

        public DynamicLibraryLinksTests() => Directory.CreateDirectory(_folder);

        public void Dispose()
        {
            try { Directory.Delete(_folder, true); }
            catch (IOException) { }
            catch (UnauthorizedAccessException) { }
        }

        private string Saved => Path.Combine(_folder, "Nave L16" + RackProjectStore.FileExtension);

        // «Nave L16»: the depth by X, the levels of its front by a formula of N, its roller by a list and its post in a formula of X.
        private DynamicEditorViewModel Save(DraftRig rig)
        {
            rig.Window.StartNewDynamic();
            if (rig.Window.NewDynamicEditor == null) rig.Door.AnswerTheRead(Register());
            var editor = rig.Window.NewDynamicEditor!;
            editor.Name = "Nave L16";
            Enter(Element(editor, "depth"), "=X");
            Enter(Element(editor, "levels"), "=N - 1");
            Enter(Element(editor, "peralte"), "=X / 10");
            Enter(Element(editor, "bRollerLink"), "=RODILLO");
            editor.SaveToLibrary();
            rig.Window.Library.Save();
            Assert.True(File.Exists(Saved), rig.Window.ActionMessage);
            return editor;
        }

        private static DynamicEditorViewModel Open(DraftRig rig, ProjectVariablesReadResult register)
        {
            rig.Window.Library.OpenSelected();
            rig.Door.AnswerTheRead(register);
            Assert.False(rig.Window.ActionFailed, rig.Window.ActionMessage);
            return rig.Window.NewDynamicEditor!;
        }

        [Fact]
        public void TheFileHasTheNumbersInForceAndTheFormulasOfItsLinks()
        {
            var rig = new DraftRig(library: _folder);
            Save(rig);
            var project = new RackProjectStore().Load(Saved);

            Assert.Equal(new[] { "dynamic.front.levels@1 =N - 1", "dynamic.front.roller@1 =RODILLO", "dynamic.palletDepth =X", "dynamic.postPeralte =X / 10" },
                project.TemplateFormulas!.Select(pair => pair.Key + " " + pair.Value).OrderBy(text => text, StringComparer.Ordinal).ToArray());
            Assert.Equal((50.0, 2, 5.0, BigRoller), (project.DynamicDesign.Pallet.Depth, project.DynamicDesign.Fronts[0].LoadLevels, project.DynamicDesign.PostPeralte,
                project.DynamicDesign.Fronts[0].RollerId));
            Assert.Empty(project.DynamicDesign.ValueLinks);
            var text = File.ReadAllText(Saved);
            Assert.DoesNotContain("PropertyValues", text);
            Assert.Contains("\"SchemaVersion\": \"2.0\"", text); // an earlier version opens its numbers

            // Nothing of it goes to a drawing, neither with the project of the file.
            Assert.DoesNotContain("TemplateFormulas", new RackProjectStore().Serialize(project));
            Assert.DoesNotContain("TemplateFormulas", RackLibrarySourceDesign.Of(project));
        }

        [Fact]
        public void ItOpensLinkedWithTheValuesOfTheDrawingAsAnEditOverItsNumbers()
        {
            var rig = new DraftRig(library: _folder);
            Save(rig);
            var opened = Open(rig, Register(x: 60.0, n: 5.0));

            Assert.Equal(new[] { "dynamic.front.levels@1", "dynamic.front.roller@1", "dynamic.palletDepth", "dynamic.postPeralte" }, Linked(opened));
            Assert.Equal((60.0, 4, 6.0), (opened.Draft.PalletDepth, opened.Draft.Matrix.Fronts[0].LoadLevels, opened.Draft.PostPeralte));
            Assert.Contains("la profundidad de tarima", opened.Message);
            Assert.Contains("cambiaron: el borrador ya los tiene.", opened.Message);
            Assert.Contains("Todavía no está en el dibujo.", opened.Message);
            Assert.Equal("=X", Element(opened, "depth").Text);
            Assert.True(opened.IsDirty);

            opened.Discard(); // back to the numbers of the file
            if (opened.IsDirty) opened.Discard();
            Assert.Empty(Linked(opened));
            Assert.Equal((50.0, 2), (opened.Draft.PalletDepth, opened.Draft.Matrix.Fronts[0].LoadLevels));
        }

        [Fact]
        public void AVariableThatTheDrawingDoesNotHaveLeavesTheNumberOfTheFileAndSaysSo()
        {
            var rig = new DraftRig(library: _folder);
            Save(rig);
            var opened = Open(rig, Variables(Length(VarX, "OTRA", 60.0), Length(VarW, "X", 46.0)));

            Assert.Equal(new[] { "dynamic.palletDepth", "dynamic.postPeralte" }, Linked(opened)); // by the name, not by the identity
            Assert.Equal((46.0, 2, BigRoller), (opened.Draft.PalletDepth, opened.Draft.Matrix.Fronts[0].LoadLevels, opened.Draft.Matrix.Fronts[0].RollerId));
            Assert.Contains("«Niveles de F1» queda con 2: su fórmula «=N - 1» nombra una variable que no existe en este dibujo.", opened.Message);
            Assert.Contains("«Rodillo de F1» queda con " + BigRoller, opened.Message);
        }

        [Fact]
        public void APostThatIsNotInTheCatalogIsSaidToo()
        {
            var rig = new DraftRig(library: _folder);
            var post = Save(rig).Draft.PostCatalogId;
            File.WriteAllText(Saved, File.ReadAllText(Saved).Replace("\"" + post + "\"", "\"POSTE_DE_OTRA_OFICINA\"", StringComparison.Ordinal));
            var opened = Open(rig, Register());

            Assert.Contains("El poste «POSTE_DE_OTRA_OFICINA» no está en el catálogo", opened.Message);
            Assert.Contains("dynamic.palletDepth", Linked(opened));
        }

        [Fact]
        public void ValuesTheRackCannotTakeOpenItWithItsNumbers()
        {
            var rig = new DraftRig(library: _folder);
            Save(rig);
            var opened = Open(rig, Register(x: -50.0));
            Assert.Empty(Linked(opened).Where(token => token is "dynamic.palletDepth" or "dynamic.postPeralte"));
            Assert.Equal((50.0, 5.0), (opened.Draft.PalletDepth, opened.Draft.PostPeralte));
            Assert.Contains("no da un valor válido con las variables de este dibujo", opened.Message);

            var unread = new DraftRig(library: _folder);
            unread.Window.Library.Read();
            unread.Window.Library.SelectPath(Saved);
            var numbers = Open(unread, ProjectVariablesReadResult.Unreadable("no se pudo leer."));
            Assert.Empty(Linked(numbers));
            Assert.Contains(SelectiveTemplateFormulas.AgainText, numbers.Message);
        }
    }
}
