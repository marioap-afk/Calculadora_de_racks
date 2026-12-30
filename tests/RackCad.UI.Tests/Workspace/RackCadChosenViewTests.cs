#nullable enable
using System;
using System.Collections.Generic;
using System.Linq;
using RackCad.Application.VentanaRackCad;
using RackCad.Application.Workspace;
using RackCad.UI.VentanaRackCad;
using Xunit;

namespace RackCad.UI.Tests
{
    /// <summary>
    /// I-95 (G7): the views of the rack differ. A click in one opens the design of that one and the editor says so; the others stay until «Actualizar» is
    /// confirmed; and the write says which view its editor was read from.
    /// </summary>
    public partial class RackCadDrawingChangeTests
    {
        /// <summary>The door of a rack whose views differ: it opens the one the window chose, or refuses.</summary>
        private sealed class DifferingDoor : ClickDoor, IRackCadChosenViewPort
        {
            public List<RackChosenView?> Chosen { get; } = new();

            public bool Differ { get; set; } = true;

            public event Action<RackViewsDiffer>? ViewsDiffer;

            public void ChooseView(RackChosenView view) => Chosen.Add(view);

            protected override string? Answering(RackDoorRequest request)
            {
                if (!Differ) return null;
                if (Chosen.LastOrDefault() is not { } view || view.RequestId != request.RequestId) return RackSiblingDesigns.DivergentText;
                ViewsDiffer?.Invoke(new RackViewsDiffer(request.RequestId, request.RackId, view.View, "sello de " + view.View));
                return null;
            }
        }

        private static (Rig Rig, DifferingDoor Door) Differing()
        {
            var door = new DifferingDoor();
            return (new Rig(door), door);
        }

        private static void SelectView(Rig rig, string rack, string? view) => rig.Present(selection: SelectionContext.One(rack, view));

        [Theory]
        [MemberData(nameof(Kinds))]
        public void TheClickedViewOpensItsDesignAndTheOthersStayUntilActualizarIsConfirmed(string kind)
        {
            var (rig, door) = Differing();
            SelectView(rig, RackOf[kind], "2A2");
            Assert.Equal(new RackChosenView(door.Reads.Single().Request.RequestId, "2A2"), door.Chosen.Last());
            door.Rest();

            var editor = rig.Active(kind);
            Assert.True(editor != null, rig.Window.ActionMessage);
            var notice = ChangeOf(editor!);
            Assert.Equal((true, true, false), (notice.HasNotice, notice.ViewsDiffer, notice.IsChanged));
            Assert.Contains("El editor muestra el de la vista que elegiste; las otras siguen como están.", notice.Text);
            Assert.False((bool)((dynamic)editor!).IsDirty);
            Assert.Empty(door.Writes);

            // «Actualizar» is on without a change, asks first, and «Cancelar» writes nothing.
            Assert.True((bool)((dynamic)editor!).CanUpdate);
            RequestWrite(editor!);
            Assert.Empty(door.Writes);
            Assert.True(notice.IsConfirmingUpdate);
            Assert.StartsWith("¿Escribir este diseño en todas las vistas del rack?", notice.ConfirmText);
            notice.CancelUpdate();
            Assert.Empty(door.Writes);

            RequestWrite(editor!);
            notice.ConfirmUpdate();
            var write = Assert.Single(door.Writes);
            Assert.Equal(new RackChosenView(write.RequestId, "2A2", "sello de 2A2"), door.Chosen.Last());
            door.AnswerLastWrite(true);
            Assert.Equal((false, false), (notice.HasNotice, notice.ViewsDiffer));
            Assert.False((bool)((dynamic)editor!).CanUpdate);

            // Every view is the same now: the next write is about no view in particular.
            Change(editor!);
            RequestWrite(editor!);
            Assert.Equal(2, door.Writes.Count);
            Assert.Null(door.Chosen.Last());
        }

        [Fact]
        public void AnotherViewOpensItsOwnDesignAndAnEditorWithChangesIsNotReplaced()
        {
            var (rig, door) = Differing();
            SelectView(rig, "DIN-1", "2A1");
            door.Rest();
            var first = rig.Window.ActiveDynamicEditor;

            SelectView(rig, "DIN-1", "2A2");
            Assert.Equal("2A2", door.Chosen.Last()!.View);
            door.Rest();
            var second = rig.Window.ActiveDynamicEditor;
            Assert.NotSame(first, second);
            Assert.True(second.DrawingChange.ViewsDiffer);

            // The same view again, or several at once: nothing to read.
            SelectView(rig, "DIN-1", null);
            SelectView(rig, "DIN-1", "2A2");
            Assert.Equal(2, door.Reads.Count);

            Change(second);
            SelectView(rig, "DIN-1", "2A1");
            Assert.Same(second, rig.Window.ActiveDynamicEditor);
            Assert.Equal(2, door.Reads.Count);
            Assert.Equal(RackCadWindowViewModel.OtherViewHeldText, rig.Window.ActionMessage);
            Assert.Equal("Cambiado en la ventana", second.Name);

            // «Volver a leer del dibujo» discards the changes and opens the view that is selected.
            second.DrawingChange.Reread();
            Assert.Equal("2A1", door.Chosen.Last()!.View);
            door.AnswerLastRead();
            Assert.NotSame(second, rig.Window.ActiveDynamicEditor);
            Assert.Empty(door.Writes);
        }

        [Fact]
        public void FromTheListTheWindowAsksForTheViewAndAClickThenOpensIt()
        {
            var (rig, door) = Differing();
            rig.Window.OpenRack("DIN-1");
            Assert.Null(door.Chosen.Last());
            door.Rest();
            Assert.Null(rig.Window.ActiveDynamicEditor);
            Assert.Contains("haz clic en el dibujo en la vista que quieras conservar", rig.Window.ActionMessage);

            SelectView(rig, "DIN-1", "2A1");
            door.Rest();
            Assert.NotNull(rig.Window.ActiveDynamicEditor);
        }

        [Fact]
        public void ViewsThatDifferTakeNoOtherViewAndOnesThatDoNotSayNothing()
        {
            var (rig, door) = Differing();
            SelectView(rig, "DIN-1", "2A1");
            door.Rest();
            Assert.Equal(RackEditorDrawingChange.InsertViewsDifferText, rig.Window.ActiveDynamicEditor.InsertViewBlockedText);

            (rig, door) = Differing();
            door.Differ = false;
            SelectView(rig, "DIN-1", "2A1");
            door.Rest();
            var editor = rig.Window.ActiveDynamicEditor;
            Assert.False(editor.DrawingChange.HasNotice);
            SelectView(rig, "DIN-1", "2A2");
            Assert.Same(editor, rig.Window.ActiveDynamicEditor);
            Assert.Single(door.Reads);
        }
    }
}
