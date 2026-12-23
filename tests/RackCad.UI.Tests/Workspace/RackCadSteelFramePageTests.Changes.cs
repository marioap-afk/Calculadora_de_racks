#nullable enable
using System;
using System.Collections.Generic;
using System.Linq;
using RackCad.Application.Systems.SteelColumns;
using RackCad.Application.Systems.SteelFrames;
using RackCad.Application.VentanaRackCad;
using RackCad.Domain.Systems.SteelColumns;
using RackCad.UI.VentanaRackCad;
using RackCad.UI.Workspace;
using Xunit;

namespace RackCad.UI.Tests
{
    // What the page says and keeps when something changes around a proposal: its template in the drawing, a request of AutoCAD, another drawing, «Deshacer». The review of the lot wrote the first ones.
    public partial class RackCadSteelFramePageTests
    {
        private static MezzanineButton ButtonCell(SteelFramePageViewModel page, string name) => Cells(page).OfType<MezzanineButton>().Single(cell => cell.Name == name);

        /// <summary>Another page of the window gave that column template a base of 25": the frame keeps the one it took.</summary>
        private static void ChangeInTheDrawing(SteelFramePageViewModel page, string name) =>
            page.TemplatesRead(Array.Empty<SteelFrameTemplateEntry>(), Session, SomeColumns.Select(entry => entry.Template.Name == name ? entry with { Template = entry.Template with { Content = Wider(entry.Template.Content) } } : entry).ToArray(), SomeBeams);

        private static SteelColumnContent Wider(SteelColumnContent column) => column with { Base = column.Base with { Width = 25 } };

        private static SteelBeamMeasure DepthOfBase(SteelFramePageViewModel page)
        {
            ((SteelColumnPageViewModel)page.PiecePage).Tab = SteelColumnPageTab.Base;
            return (SteelBeamMeasure)InPiece(page, "Fondo de la placa base");
        }

        // A template that changed after the frame took it is not written over: its newer changes would be lost without a word.
        [Fact]
        public void ATemplateThatChangedIsNotWrittenOver()
        {
            var rig = RigWithPieces();
            var page = Opened(rig, "C-2", "V-1");
            Show(page, "Uniones");
            Way(page, "En la plantilla «C-2»").IsChosen = true;
            Assert.True(ButtonCell(page, "Aplicar la propuesta").IsEnabled);
            ChangeInTheDrawing(page, "C-2");
            var way = Way(page, "En la plantilla «C-2»");
            Assert.Equal((false, true, false), (way.IsEnabled, way.IsChosen, ButtonCell(page, "Aplicar la propuesta").IsEnabled)); // it does not go to another place either
            Assert.Contains("cambió desde que se eligió", way.Text);
            Press(page, "Aplicar la propuesta");
            Assert.Empty(rig.Door.Writes);

            // With the newer one it can be, and it keeps what it was given.
            Show(page, "Marco");
            Press(page, "Columna: traer la plantilla de ahora");
            Show(page, "Uniones");
            Way(page, "En la plantilla «C-2»").IsChosen = true;
            Press(page, "Aplicar la propuesta");
            Assert.Equal(25, rig.Door.Writes.Single().ColumnTemplate.Content.Base.Width);
        }

        [Fact]
        public void APieceThatIsOpenedSaysThatItsTemplateChanged()
        {
            var rig = RigWithPieces();
            var page = Opened(rig, "C-1", "V-1");
            page.OpenPiece(SteelFramePiece.ColumnA);
            Assert.Equal("Es la plantilla; lo que cambies aquí queda solo en este marco.", page.PieceText);
            page.OpenPiece(SteelFramePiece.Beam);
            Assert.Equal("Es la plantilla, que también usa una viga suelta; lo que cambies aquí queda solo en este marco.", page.PieceText);
            ChangeInTheDrawing(page, "C-1");
            page.OpenPiece(SteelFramePiece.ColumnA);
            Assert.StartsWith("La plantilla cambió desde que se eligió", page.PieceText);
            Assert.Equal((true, false), (page.CanBringPieceBack, page.CanUpdatePieceTemplate));

            DepthOfBase(page).Text = "30";
            Assert.Equal("Con cambios solo de este marco. La plantilla también cambió desde que se eligió.", page.PieceText);
            Assert.Equal((true, false), (page.CanBringPieceBack, page.CanUpdatePieceTemplate));
            Assert.Contains("borraría esos cambios", page.PieceTemplateTip);
            page.UpdatePieceTemplate();
            Assert.Empty(rig.Door.Writes);
            page.ClosePiece();
            Assert.Contains("Con cambios solo de este marco. La plantilla «C-1» también cambió desde que se eligió.", Notes(page));

            // The one of now, and what is changed over it can be written.
            page.OpenPiece(SteelFramePiece.ColumnA);
            page.BringPieceBack();
            Assert.Equal((25.0, false), (page.Frame.Content.Left.Column.Base.Width, page.IsPieceChanged));
            DepthOfBase(page).Text = "30";
            page.UpdatePieceTemplate();
            Assert.Equal((25.0, 30.0), (rig.Door.Writes.Single().ColumnTemplate.Content.Base.Width, rig.Door.Writes.Single().ColumnTemplate.Content.Base.Depth));
        }

        [Fact]
        public void AMeasurePutBackIsNotAChangeOfTheTemplate()
        {
            var page = Opened(RigWithPieces(), "C-1", "V-1");
            page.OpenPiece(SteelFramePiece.ColumnA);
            var was = DepthOfBase(page).Text;
            DepthOfBase(page).Text = "24";
            Assert.True(page.IsPieceChanged);
            DepthOfBase(page).Text = "26"; // over a change: the template is still the first one
            Assert.Equal(SomeColumns[0].Template.Content, page.Frame.Content.Left.ColumnAsTaken);
            DepthOfBase(page).Text = was;
            Assert.Equal((SomeColumns[0].Template.Content, false, true), (page.Frame.Content.Left.Column, page.IsPieceChanged, page.Frame.Content.Left.ColumnAsTaken == null));
        }

        // The frame is shown again with the same pieces: its proposals are others, and the way that is on is still the same.
        [Fact]
        public void TheProposalStaysMarked()
        {
            var rig = RigWithPieces();
            var page = Opened(rig, "C-2", "V-1");
            Show(page, "Uniones");
            Ways(page, "Cómo se arregla")[1].IsChosen = true;
            void IsStillOn()
            {
                Assert.True(page.IsProposing);
                Assert.Equal(new[] { false, true }, Ways(page, "Cómo se arregla").Select(way => way.IsChosen));
            }

            IsStillOn();
            page.NameText = "Marco norte";
            IsStillOn();
            page.Insert();
            var request = rig.Door.Writes.Single();
            rig.Door.Written(new SteelFrameWritten(request.RequestId, true, false, "Se insertó.", "MAR-9", request.Frame with { Name = "Marco 3" }));
            IsStillOn();
        }

        // While AutoCAD has a request no template can be written: the one that was chosen stays chosen, and the proposal waits.
        [Fact]
        public void TheTemplateThatWasChosenWaitsForAutoCad()
        {
            var rig = RigWithPieces();
            var page = Opened(rig, "C-2", "V-1");
            Show(page, "Uniones");
            Way(page, "En la plantilla «C-2»").IsChosen = true;
            var way = Way(page, "En la plantilla «C-2»");
            page.Insert();
            Assert.Same(way, Way(page, "En la plantilla «C-2»"));
            Assert.Equal((true, false, false), (way.IsChosen, way.IsEnabled, ButtonCell(page, "Aplicar la propuesta").IsEnabled));
            var before = page.Frame;
            Press(page, "Aplicar la propuesta");
            Assert.Equal(before, page.Frame);
            Ways(page, "Cómo se arregla")[1].IsChosen = true; // the tab is made again meanwhile
            rig.Door.Written(SteelFrameDoorTexts.Cancelled(rig.Door.Writes.Single()));
            Assert.All(Ways(page, "Dónde queda el cambio"), one => Assert.True(one.IsEnabled, one.Header + ": " + one.Text));
            Assert.True(ButtonCell(page, "Aplicar la propuesta").IsEnabled);
        }

        [Fact]
        public void AnotherDrawingStartsWithOnlyThisFrame()
        {
            var rig = RigWithPieces();
            var page = Opened(rig, "C-2", "V-1");
            Show(page, "Uniones");
            Way(page, "En la plantilla «C-2»").IsChosen = true;
            rig.Present(8); // a copy of the drawing, with the same templates
            Assert.Equal((true, true), (Way(page, "En la plantilla «C-2»").IsEnabled, Way(page, "Solo en este marco").IsChosen));
        }

        // What was changed or undone while AutoCAD wrote the template: the answer does not say what is not there, and no button undoes another thing.
        [Theory]
        [InlineData("deshecho")]
        [InlineData("nombre")]
        public void TheAnswerOfATemplateIsOfTheFrameAsItIsNow(string meanwhile)
        {
            foreach (var isWritten in new[] { true, false })
            {
                var rig = RigWithPieces();
                var page = Opened(rig, "C-2", "V-1");
                Show(page, "Uniones");
                Way(page, "En la plantilla «C-2»").IsChosen = true;
                Press(page, "Aplicar la propuesta");
                if (meanwhile == "deshecho") page.Undo();
                else page.NameText = "Marco norte";
                if (isWritten) AnswerPieces(rig, SomeColumns, SomeBeams);
                else rig.Door.Written(SteelFrameDoorTexts.Failed(rig.Door.Writes.Single(), "La capa está bloqueada."));
                Assert.DoesNotContain(page.Blocks, block => block is SteelFrameDone);
                Assert.Equal(meanwhile == "deshecho", WithGussets.Equals(page.Frame.Content.Left.Column));
                Assert.Equal(!isWritten && meanwhile == "nombre", page.StatusText.EndsWith("El cambio quedó solo en este marco.", StringComparison.Ordinal));
            }
        }

        [Fact]
        public void TheMarkOfTheOtherJointFollowsUndo()
        {
            var page = Opened(RigWithPieces(), "C-2", "V-1");
            Check(page, "Las dos columnas iguales").IsChecked = false;
            Box(page, "La columna B sigue arriba de la viga").Text = "10";
            Show(page, "Uniones");
            Press(page, "Unión B, por arreglar");
            Press(page, "Aplicar la propuesta");
            Press(page, "Unión A, por arreglar");
            Assert.EndsWith("✓", ButtonCell(page, "Unión B, ya coincide").Text);
            page.Undo();
            Assert.Equal("Uniones (2 por arreglar)", TabTexts(page)[1]);
            Assert.EndsWith("!", ButtonCell(page, "Unión B, por arreglar").Text);
        }

        // Saving a piece as a template is not a change to undo: undoing the one before does not take it away.
        [Fact]
        public void UndoAfterSavingAPieceKeepsItsTemplate()
        {
            var rig = RigWithPieces();
            var page = rig.Open();
            Box(page, "Altura de arriba de la viga").Text = "160";
            Press(page, "Columna: guardar como plantilla");
            Press(page, "Columna: guardar plantilla");
            AnswerPieces(rig, SomeColumns, SomeBeams);
            var id = rig.Door.Writes.Single().ColumnTemplate.Id;
            Assert.Equal(id, page.Frame.Content.Left.ColumnTemplateId);
            page.Undo();
            Assert.Equal((144.0, id), (page.Frame.Height, page.Frame.Content.Left.ColumnTemplateId));
        }

        // A write AutoCAD does not take leaves the page as it was, with what was chosen and written.
        [Fact]
        public void ARefusedWriteKeepsWhatWasChosenAndWritten()
        {
            var rig = RigWithPieces();
            var page = Opened(rig, "C-2", "V-1");
            var before = page.Frame;
            Show(page, "Uniones");
            Way(page, "En una plantilla nueva").IsChosen = true;
            NameBox(page, "Nombre de la plantilla nueva de columna").Text = "Poste con unión";
            rig.Door.Answer = RackCadClassicResult.Without(RackCadClassicStatus.Busy, "AutoCAD está ocupado.");
            Press(page, "Aplicar la propuesta");
            Assert.Equal((true, before, true), (page.StatusFailed, page.Frame, Way(page, "En una plantilla nueva").IsChosen));
            Assert.Equal("Poste con unión", NameBox(page, "Nombre de la plantilla nueva de columna").Text);

            var other = RigWithPieces();
            page = other.Open();
            Press(page, "Columna: guardar como plantilla");
            NameBox(page, "Columna: nombre de la plantilla nueva").Text = "Poste";
            other.Door.Answer = RackCadClassicResult.Without(RackCadClassicStatus.Busy, "AutoCAD está ocupado.");
            Press(page, "Columna: guardar plantilla");
            Assert.True(page.StatusFailed);
            Assert.Equal("Poste", NameBox(page, "Columna: nombre de la plantilla nueva").Text);
        }

        // Two different columns of the same template: the fix of one of them is not of the other, and it is said.
        [Fact]
        public void TheOtherColumnOfTheSameTemplateIsSaidToStay()
        {
            var page = Opened(RigWithPieces(), "C-2", "V-1");
            Show(page, "Uniones");
            Assert.DoesNotContain("que también la sigue", Way(page, "En la plantilla «C-2»").Text);
            Show(page, "Marco");
            Check(page, "Las dos columnas iguales").IsChecked = false;
            Box(page, "La columna B sigue arriba de la viga").Text = "10";
            Show(page, "Uniones");
            Assert.Contains("La columna B, que también la sigue, se queda como está.", Way(page, "En la plantilla «C-2»").Text);
            Press(page, "Unión B, por arreglar");
            Assert.Contains("La columna A, que también la sigue, se queda como está.", Way(page, "En la plantilla «C-2»").Text);
        }

        [Fact]
        public void AColumnMadeForAnotherBeamSaysWhichOneTheFrameHas()
        {
            var page = RigWithPieces().Open();
            Choose(List(page, "Columna del marco"), "C-3 · W12X65"); // made for a W21X44
            string Said()
            {
                page.OpenPiece(SteelFramePiece.ColumnA);
                var column = (SteelColumnPageViewModel)page.PiecePage;
                column.Tab = SteelColumnPageTab.Arrivals;
                return string.Join(" ", column.Blocks.OfType<MezzanineNote>().Select(note => note.Text.Text));
            }

            Assert.Contains("Es la viga del marco. ", Said());
            page.ChangeContent(content => SteelFrameEditing.WithBeam(content, OtherBeam, null));
            Assert.DoesNotContain("Es la viga del marco. ", Said());
            Assert.Contains("la viga del marco, que es W18X50; la columna se hizo para una W21X44", Said());
        }

        // The lists offer any template of the drawing, also of a channel, an angle or a tube (D-96): no tab, piece or picture breaks with one, and what is proposed agrees.
        [Fact]
        public void AnyProfileOfThePiecesIsShown()
        {
            StaTestRunner.Run(() =>
            {
                foreach (var column in new[] { "AISC-W-W12X65", "AISC-C-C15X50", "AISC-L-L10X10X1", "AISC-HSS-RECT-HSS8X8X_375" })
                    foreach (var beam in new[] { "AISC-W-W21X44", "AISC-C-C15X50", "AISC-L-L10X10X1", "AISC-HSS-RECT-HSS8X8X_375" })
                    {
                        var page = new Rig(columns: new[] { C("C-9", SteelFrameEditing.ColumnOf(column, Sections)) }, beams: new[] { V("V-9", SteelFrameEditing.BeamOf(beam)) }).Open();
                        foreach (var name in new[] { "Columna del marco", "Viga del marco" })
                        {
                            var list = List(page, name);
                            list.Selected = list.Options[0];
                        }

                        Assert.False(page.HasErrors, column + " y " + beam + ": " + string.Join(" ", page.Errors));
                        foreach (var tab in new[] { "Marco", "Uniones", "BOM" })
                        {
                            Show(page, tab);
                            Assert.NotEmpty(page.Blocks);
                            foreach (var picture in page.BuildPictures())
                            {
                                picture.Sheet.Done();
                                Assert.DoesNotContain(picture.Sheet.Texts, text => text.Contains("NaN") || text.Contains("∞"));
                            }
                        }

                        Show(page, "Uniones");
                        if (!page.IsProposing) continue;
                        Press(page, "Aplicar la propuesta");
                        Assert.EndsWith("coinciden", State(page));
                    }
            });
        }
    }
}
