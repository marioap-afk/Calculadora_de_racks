#nullable enable
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Automation.Peers;
using System.Windows.Automation.Provider;
using System.Windows.Controls;
using System.Windows.Media;
using RackCad.Application.Systems.Selective;
using RackCad.Application.VentanaRackCad;
using RackCad.Domain.Systems.Selective;
using RackCad.UI.VentanaRackCad;
using Xunit;
using static RackCad.UI.Tests.SelectiveWindowFixtures;

namespace RackCad.UI.Tests
{
    /// <summary>
    /// I-72 A-12, A12-INV-03 (the Owner: «Elegir el tramo calculado. En cada frente marcas qué tramo se calcula; por defecto, el vacío. Los
    /// racks ya dibujados no cambian de medida.»): in the inspector of the front of the RackCad window every split front marks ONE
    /// calculated tramo; at the split it is the empty one; marking another one keeps the measure of every tramo; and «Aplicar tramos»
    /// refuses a tramo that is not the calculated one with no length, and a split that does not fit.
    /// </summary>
    public class SelectiveCalculatedTramoWindowTests
    {
        // F2 of the rack of the fixtures: 100 in; each intermediate post takes 3.5 in with the catalog of today.
        private static SelectiveEditorViewModel F2(SelectivePalletDesign? design = null)
        {
            var editor = SelectiveEditor(design);
            editor.SelectFront(1);
            Assert.Equal(100.0, editor.Draft.FrontWidth(1));
            Assert.Equal(3.5, SelectiveSegmentFit.PostOverhead(editor.Draft.System!, editor.Draft.Catalog, 0, 1), 6);
            return editor;
        }

        private static double[] Stored(SelectiveEditorViewModel editor) => editor.Draft.Front(0, 1)!.Segments.Select(s => s.Length).ToArray();

        // The tramos of F2 as the frontal, the planta and the BOM read them.
        private static IReadOnlyList<SelectiveMedioFrente.Tramo> Drawn(SelectiveEditorViewModel editor)
        {
            var system = editor.Draft.System!;
            var catalog = editor.Draft.Catalog;
            var bay = SelectiveDepthLayout.BaysOfFondo(system, 0)[1];
            var troquelX = SelectiveDepthLayout.MasterGrid(system, catalog).TroquelXs[1];
            var inicioX = SelectivePostGeometry.BeamProfileStartX(catalog, bay, SelectiveRackDefaults.View);
            return SelectiveMedioFrente.Resolve(bay, troquelX, inicioX)!;
        }

        [Fact]
        public void AtTheSplitTheCalculatedTramoIsTheEmptyOneAndMarkingAnotherKeepsEveryMeasure()
        {
            var editor = F2();
            editor.StartSegments();
            // The tramo with largueros is the one written; the empty one is calculated.
            Assert.Equal(new[] { true, false }, editor.SegmentRows.Select(r => r.Loaded).ToArray());
            Assert.Equal(new[] { false, true }, editor.SegmentRows.Select(r => r.IsRest).ToArray());
            editor.SegmentRows[0].LengthText = "44";
            Assert.Equal("(resto) ≈ 52.5 in", editor.SegmentRows[1].RestText);
            Assert.Equal("F2 de ≈ 100 in en 2 tramos. Se calcula el tramo 2: lo que sobra del frente. Se escribe con «Aplicar tramos».", editor.SegmentNote);

            editor.SetCalculatedSegment(0);
            Assert.Equal(new[] { true, false }, editor.SegmentRows.Select(r => r.IsRest).ToArray());
            Assert.Equal("(resto) ≈ 44 in", editor.SegmentRows[0].RestText); // the measure it had
            Assert.Equal("52.5", editor.SegmentRows[1].LengthText);           // the one that was calculated, written with the measure it had
            Assert.Equal(new[] { true, false }, editor.SegmentRows.Select(r => r.Loaded).ToArray());
            Assert.Equal("Ahora se calcula el tramo 1. El tramo 2 queda escrito con la medida que tenía: 52.5 in.", editor.SegmentHint);
            Assert.Equal("F2 de ≈ 100 in en 2 tramos. Se calcula el tramo 1: lo que sobra del frente. Se escribe con «Aplicar tramos».", editor.SegmentNote);
            Assert.Equal("F2: tramo 1 (resto) de ≈ 44 in, con largueros; poste intermedio; tramo 2 de 52.5 in, sin largueros.", editor.SegmentStripText);
            Assert.Equal(string.Empty, editor.SegmentFitText);
            Assert.True(editor.HasPendingSegments);
            Assert.True(editor.CanApplySegments);
            Assert.False(editor.Draft.Front(0, 1)!.IsSplit); // nothing is written until «Aplicar tramos»

            editor.ApplySegments();
            Assert.Equal(string.Empty, editor.SegmentError);
            Assert.Equal(new[] { 0.0, 52.5 }, Stored(editor)); // the calculated tramo is the one with no length
            Assert.Equal(new[] { true, false }, editor.SegmentRows.Select(r => r.IsRest).ToArray()); // read again from the draft
            Assert.False(editor.HasPendingSegments);
            Assert.False(editor.CanApplySegments);
            var drawn = Drawn(editor);
            Assert.Equal(new[] { 44.0, 52.5 }, drawn.Select(t => Math.Round(t.Length, 6)).ToArray());
            Assert.Equal(new[] { true, false }, drawn.Select(t => t.Calculated).ToArray());

            // And back: the same measures, the last one calculated again.
            editor.SetCalculatedSegment(1);
            Assert.Equal("44", editor.SegmentRows[0].LengthText);
            Assert.Equal("(resto) ≈ 52.5 in", editor.SegmentRows[1].RestText);
            Assert.Equal("Ahora se calcula el tramo 2. El tramo 1 queda escrito con la medida que tenía: 44 in.", editor.SegmentHint);
            editor.ApplySegments();
            Assert.Equal(string.Empty, editor.SegmentError);
            Assert.Equal(new[] { 44.0, 0.0 }, Stored(editor));
            Assert.Equal(new[] { 44.0, 52.5 }, Drawn(editor).Select(t => Math.Round(t.Length, 6)).ToArray());

            // Marking the one that already is the calculated one does nothing.
            editor.SetCalculatedSegment(1);
            Assert.False(editor.HasPendingSegments);
        }

        [Fact]
        public void MarkingATramoWithNothingToKeepAsksForTheLengthOfTheOtherAndApplyRefusesWithoutIt()
        {
            var editor = F2();
            editor.StartSegments();
            editor.SetCalculatedSegment(0); // the tramo marked had no length: there is no measure to keep
            Assert.Equal(new[] { true, false }, editor.SegmentRows.Select(r => r.IsRest).ToArray());
            Assert.Equal(string.Empty, editor.SegmentRows[1].LengthText);
            Assert.Equal("Ahora se calcula el tramo 1. Escribe la longitud del tramo 2.", editor.SegmentHint);

            editor.ApplySegments();
            Assert.Equal("El tramo 2 necesita una longitud mayor que 0 (solo el tramo calculado va sin longitud).", editor.SegmentError);
            Assert.False(editor.Draft.Front(0, 1)!.IsSplit);

            // A split that does not fit: the line in red names the tramo that is calculated, and «Aplicar tramos» is off.
            editor.SegmentRows[1].LengthText = "98";
            Assert.Equal("No cabe: los tramos suman 98 in y el poste intermedio ocupa ≈ 3.5 in; el frente mide ≈ 100 in y no queda resto para el tramo que se calcula.",
                editor.SegmentFitText);
            Assert.False(editor.CanApplySegments);
            // Marking the other one now keeps nothing either: nothing is left to write in the one that stops being calculated.
            editor.SetCalculatedSegment(1);
            Assert.Equal(string.Empty, editor.SegmentRows[0].LengthText);
            Assert.Equal("Ahora se calcula el tramo 2. Escribe la longitud del tramo 1.", editor.SegmentHint);

            editor.SegmentRows[0].LengthText = "30";
            editor.ApplySegments();
            Assert.Equal(string.Empty, editor.SegmentError);
            Assert.Equal(new[] { 30.0, 0.0 }, Stored(editor));
        }

        [Fact]
        public void AddingATramoKeepsTheCalculatedOneAndRemovingItGivesItsPlaceToTheLastEmptyTramo()
        {
            var editor = F2();
            editor.StartSegments();
            editor.SegmentRows[0].LengthText = "20";

            // «Agregar tramo»: a tramo with largueros and its length to write; the calculated one does not move.
            editor.AddSegment();
            Assert.Equal(new[] { false, true, false }, editor.SegmentRows.Select(r => r.IsRest).ToArray());
            Assert.Equal(new[] { true, false, true }, editor.SegmentRows.Select(r => r.Loaded).ToArray());
            Assert.Equal(new[] { "20", string.Empty, string.Empty }, editor.SegmentRows.Select(r => r.LengthText).ToArray());
            editor.SegmentRows[2].LengthText = "30";
            Assert.Equal("(resto) ≈ 43 in", editor.SegmentRows[1].RestText); // 100 − 20 − 30 − 2 · 3.5

            // A tramo that is not the calculated one is removed: the mark follows its tramo.
            editor.RemoveSegment(0);
            Assert.Equal(new[] { true, false }, editor.SegmentRows.Select(r => r.IsRest).ToArray());
            Assert.Equal("30", editor.SegmentRows[1].LengthText);
            Assert.Equal(string.Empty, editor.SegmentHint);
            Assert.Equal("(resto) ≈ 66.5 in", editor.SegmentRows[0].RestText);

            // The calculated one is removed with an empty tramo left: the last empty one takes its place, and its length stops counting.
            editor.DiscardSegments();
            editor.StartSegments();
            editor.SegmentRows[0].LengthText = "20";
            editor.SegmentRows[0].Loaded = false;
            editor.AddSegment();
            editor.SegmentRows[2].LengthText = "30";
            editor.RemoveSegment(1);
            Assert.Equal(new[] { true, false }, editor.SegmentRows.Select(r => r.IsRest).ToArray());
            Assert.Equal("30", editor.SegmentRows[1].LengthText);
            Assert.Equal("El tramo 1 pasa a ser el resto: su longitud (20 in) ya no cuenta.", editor.SegmentHint);
        }

        // «Los racks ya dibujados no cambian de medida»: a front written before A-12, whose last tramo carries a length that never counted.
        [Fact]
        public void ADrawingOfBeforeOpensWithItsLastTramoCalculatedAndNothingPending()
        {
            var design = Structure();
            design.Bays[1].Segments.Add(new SelectiveSegment { Length = 30.0, Loaded = true });
            design.Bays[1].Segments.Add(new SelectiveSegment { Length = 12.0, Loaded = false });
            var editor = F2(design);
            Assert.Equal(new[] { false, true }, editor.SegmentRows.Select(r => r.IsRest).ToArray());
            Assert.Equal("30", editor.SegmentRows[0].LengthText);
            Assert.Equal("(resto) ≈ 66.5 in", editor.SegmentRows[1].RestText); // 100 − 30 − 3.5: the 12 in stored never counted
            Assert.False(editor.HasPendingSegments);
            Assert.False(editor.IsDirty);
            Assert.Equal(new[] { 30.0, 66.5 }, Drawn(editor).Select(t => Math.Round(t.Length, 6)).ToArray());
        }

        private sealed class BindingErrors : TraceListener
        {
            public List<string> Messages { get; } = new();

            public override void Write(string? message)
            {
            }

            public override void WriteLine(string? message)
            {
                if (message != null) Messages.Add(message);
            }
        }

        // I-72, decisions §35: a document can bring a split with more than one tramo with no length (the window never writes one). The
        // resolver draws the whole front; the window says it when the rack opens and in the inspector of that front, where it is mended.
        [Fact]
        public void ARackWithMoreThanOneTramoWithNoLengthSaysItWhenItOpensAndInTheInspectorOfItsFront()
        {
            var design = Structure();
            design.Bays[1].Segments.Add(new SelectiveSegment { Length = 0.0, Loaded = true });
            design.Bays[1].Segments.Add(new SelectiveSegment { Length = 0.0, Loaded = false });
            design.Bays[1].Segments.Add(new SelectiveSegment { Length = 30.0, Loaded = true });

            var editor = SelectiveEditor(design);
            Assert.Equal("El medio frente de F2 tiene más de un tramo sin longitud: se dibuja como frente entero.", editor.Message);
            Assert.False(editor.IsDirty);
            Assert.Equal(new[] { 0.0, 0.0, 30.0 }, Stored(editor)); // the tramos stay as they came

            editor.SelectFront(1);
            Assert.Equal("F2 tiene más de un tramo sin longitud: hoy se dibuja como frente entero. Escribe la longitud de todos menos la del que se "
                         + "calcula y pulsa «Aplicar tramos».", editor.SegmentNote);
            Assert.Equal(new[] { false, false, true }, editor.SegmentRows.Select(r => r.IsRest).ToArray());

            // The lengths that were missing, written and applied: the split is drawn, with its one calculated tramo.
            editor.SegmentRows[0].LengthText = "20";
            editor.SegmentRows[1].LengthText = "25";
            Assert.StartsWith("F2 de ≈ 100 in en 3 tramos. Se calcula el tramo 3", editor.SegmentNote); // the note of the rows, once one is touched
            editor.ApplySegments();
            Assert.Equal(string.Empty, editor.SegmentError);
            Assert.Equal(3, Drawn(editor).Count);
            Assert.StartsWith("F2 de ≈ 100 in en 3 tramos. Se calcula el tramo 3", editor.SegmentNote);
        }

        private static IEnumerable<T> Descendants<T>(DependencyObject root) where T : DependencyObject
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
        public void TheTableMarksTheCalculatedTramoAndUiAutomationMarksAnother()
        {
            StaTestRunner.Run(() =>
            {
                var errors = new BindingErrors();
                PresentationTraceSources.Refresh();
                var source = PresentationTraceSources.DataBindingSource;
                var level = source.Switch.Level;
                source.Listeners.Add(errors);
                source.Switch.Level = SourceLevels.Error;
                try
                {
                    var editor = F2();
                    var view = new SelectiveEditorView(editor);
                    editor.SelectedTab = 1;
                    void Lay()
                    {
                        view.Measure(new Size(1200, 900));
                        view.Arrange(new Rect(0, 0, 1200, 900));
                        view.UpdateLayout();
                    }

                    editor.StartSegments();
                    editor.SegmentRows[0].LengthText = "44";
                    Lay();
                    var marks = Descendants<RadioButton>(view.SegmentList).ToList();
                    Assert.Equal(new[] { "Tramo 1 se calcula", "Tramo 2 se calcula" }, marks.Select(AutomationProperties.GetName).ToArray());
                    Assert.Equal(new bool?[] { false, true }, marks.Select(m => m.IsChecked).ToArray());
                    Assert.Equal("44", editor.SegmentRows[0].LengthText); // drawing the mark of the calculated tramo changed nothing
                    Assert.Equal(string.Empty, editor.SegmentHint);

                    // UI Automation selects a radio button with no click: the mark is written the same.
                    var peer = UIElementAutomationPeer.CreatePeerForElement(marks[0]);
                    ((ISelectionItemProvider)peer.GetPattern(PatternInterface.SelectionItem)).Select();
                    Lay();
                    Assert.Equal(new[] { true, false }, editor.SegmentRows.Select(r => r.IsRest).ToArray());
                    Assert.Equal("52.5", editor.SegmentRows[1].LengthText);
                    marks = Descendants<RadioButton>(view.SegmentList).ToList();
                    Assert.Equal(new bool?[] { true, false }, marks.Select(m => m.IsChecked).ToArray());

                    // The box of the length is the one of the tramo that is not calculated, and the «(resto)» the one of the tramo that is.
                    var boxes = Descendants<TextBox>(view.SegmentList).Where(b => b.Visibility == Visibility.Visible).ToList();
                    Assert.Equal(new[] { "Tramo 2: longitud" }, boxes.Select(AutomationProperties.GetName).ToArray());
                    Assert.Equal("52.5", boxes[0].Text);
                    Assert.Contains(Descendants<TextBlock>(view.SegmentList), t => t.Visibility == Visibility.Visible && t.Text == "(resto) ≈ 44 in");
                    Assert.True(view.ApplySegmentsButton.IsEnabled);
                }
                finally
                {
                    source.Listeners.Remove(errors);
                    source.Switch.Level = level;
                }

                Assert.Empty(errors.Messages);
            });
        }
    }
}
