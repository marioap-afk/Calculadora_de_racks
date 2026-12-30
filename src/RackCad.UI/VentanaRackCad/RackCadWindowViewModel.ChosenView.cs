using System;
using System.Collections.Generic;
using System.Linq;
using RackCad.Application.Systems.Selective;
using RackCad.Application.Systems.Shared;
using RackCad.Application.VentanaRackCad;
using RackCad.Application.Workspace;

namespace RackCad.UI.VentanaRackCad
{
    /// <summary>
    /// I-95 (G7): a rack whose views do not carry the same design. The view the user clicked says which design opens; its editor says that the other
    /// views are different, and they stay as they are until «Actualizar» is confirmed (<see cref="RackEditorDrawingChange.MarkViewsDiffer"/>). Clicking
    /// another view opens the design of that one, unless the editor has changes. And a new Selectivo whose variables changed while it was being placed:
    /// «Volver a leer del dibujo» opens it with the values in force, and «Actualizar» draws them.
    /// </summary>
    public sealed partial class RackCadWindowViewModel
    {
        internal const string OtherViewHeldText =
            "La vista elegida tiene otro diseño y el editor abierto tiene cambios sin escribir: no se reemplazó. «Volver a leer del dibujo» los descarta y abre la vista elegida.";

        internal const string PerhapsOtherViewHeldText =
            "La vista elegida puede tener otro diseño y el editor abierto tiene cambios sin escribir: no se reemplazó. «Volver a leer del dibujo» los descarta y abre la vista elegida.";

        // The view each open editor was read from, only while the views of its rack differ; no view when it is only known that they do or may
        // (a refusal of the door, or a «U» after they were made equal): then a click in any of them reads it.
        private sealed record OpenedView(string View, string Stamp, RackEditorDrawingChange Change, Action EditHere);

        private readonly Dictionary<(SessionId Session, string RackId), OpenedView> _openedViews = new(DraftKeyComparer.Instance);

        // The racks placed with a value that is no longer in force, until they are written again.
        private readonly HashSet<(SessionId Session, string RackId)> _drawnWithOldValues = new(DraftKeyComparer.Instance);

        // The racks whose views the window made equal: a «U» gives each one its own design back.
        private readonly HashSet<(SessionId Session, string RackId)> _madeEqual = new(DraftKeyComparer.Instance);

        private IRackCadChosenViewPort _viewDoor;
        private RackViewsDiffer _viewsDiffer;

        // Called once by the constructor.
        private void WireChosenView()
        {
            _viewDoor = _door as IRackCadChosenViewPort;
            if (_viewDoor != null) _viewDoor.ViewsDiffer += differ => _viewsDiffer = differ;
        }

        // Before the door takes the request: a read is about the view that is selected (a reread with none, about the one that was open); an update,
        // about the one its editor was read from. An insertion of views says none: the door refuses it while they differ.
        private void TellTheChosenView(DoorRequest request, bool inserts = false)
        {
            if (_viewDoor == null || request == null) return;
            if (!request.IsWrite) _viewsDiffer = null;
            _openedViews.TryGetValue((request.Session, request.RackId), out var opened);
            var chosen = request.IsWrite
                ? inserts || opened?.View == null ? null : new RackChosenView(request.Id, opened.View, opened.Stamp)
                : (SelectedViewOf(request.RackId) ?? (request.IsReread ? opened?.View : null)) is string view ? new RackChosenView(request.Id, view) : null;
            _viewDoor.ChooseView(chosen);
        }

        private string SelectedViewOf(string rackId)
            => string.Equals(Panel.Browser.SelectionRackId, rackId, StringComparison.OrdinalIgnoreCase) ? Panel.Browser.SelectionView : null;

        // The editor that a read opened: what the door said of the views of its rack, and what is still drawn with an old value.
        private void OpenedFromAView(DoorRequest request, RackEditorDrawingChange change, Action editHere)
        {
            var key = (request.Session, request.RackId);
            _openedViews.Remove(key);
            if (_viewsDiffer is { } differ && differ.RequestId == request.Id)
            {
                _openedViews[key] = new OpenedView(differ.View, differ.Stamp, change, editHere);
                change.MarkViewsDiffer(() => Reread(key.Session, key.RackId, editHere));
            }

            _viewsDiffer = null;
            if (_drawnWithOldValues.Contains(key)) change.MarkOldValue(() => Reread(key.Session, key.RackId, editHere));
        }

        // A click in another view of the rack whose editor is open, when they differ: its design, or why not. Null when there is nothing to read.
        private Action OtherViewOfTheActiveRack((SessionId Session, string RackId) rack)
        {
            if (!_openedViews.TryGetValue(rack, out var opened) || !(SelectedViewOf(rack.RackId) is string view) || view == opened.View) return null;
            if (opened.Change.IsWriting) return null;
            if (!opened.Change.IsDirty) return () => Reread(rack.Session, rack.RackId, opened.EditHere);
            Say(opened.View == null ? PerhapsOtherViewHeldText : OtherViewHeldText, failed: true);
            return null;
        }

        // AutoCAD wrote the design in every view of the rack.
        private void ForgetTheOpenedView(DoorRequest request)
        {
            if (request.RackId == null) return;
            if (_openedViews.Remove((request.Session, request.RackId))) _madeEqual.Add((request.Session, request.RackId));
            _drawnWithOldValues.Remove((request.Session, request.RackId));
        }

        // A command that is not of the window changed the drawing: whether the views of a rack the window made equal may be different again.
        private bool TheViewsMayDifferAgain((SessionId Session, string RackId) rack, RackEditorDrawingChange change, Action editHere)
        {
            if (!_madeEqual.Contains(rack)) return false;
            _openedViews.TryAdd(rack, new OpenedView(null, null, change, editHere));
            return true;
        }

        // The door did not read or write the rack because its views differ (after a «U», for instance): its editor says that the drawing changed, and
        // a click in a view reads that one. Before this the refusal asked for that click and the click did nothing.
        private void NoteThatTheViewsDiffer(DoorRequest request, string reason)
        {
            if (request.RackId == null || (reason != RackSiblingDesigns.DivergentText && reason != RackSiblingDesigns.UnverifiableText)) return;
            var key = (request.Session, request.RackId);
            var editHere = _dynamicDrafts.ContainsKey(key) ? EditDynamicHere
                : _selectiveDrafts.ContainsKey(key) ? EditSelectiveHere
                : _pushBackDrafts.ContainsKey(key) ? EditPushBackHere
                : _cantileverDrafts.ContainsKey(key) ? EditCantileverHere
                : _camaDrafts.ContainsKey(key) ? EditCamaHere
                : _cabeceraDrafts.ContainsKey(key) ? EditCabeceraHere
                : (Action)null;
            if (editHere == null || !(ChangeOf(request.Session, request.RackId) is { } change)) return;
            _openedViews.TryAdd(key, new OpenedView(null, null, change, editHere));
            Mark(change, key, editHere);
            RackList.RefreshStates();
        }

        /// <summary>
        /// A view of the drawing that the design no longer has: RACKPROYECTAR does not take the rack while it is there and sends to «Actualizar»,
        /// which takes it out. The editor offers that write without a change of its own, and asks first. With no other view left «Actualizar» is
        /// not the remedy (it is to insert one), so nothing is offered; and nothing is said when the views of the drawing are not known.
        /// </summary>
        private void OfferToTakeOutTheOrphans(DoorRequest request, RackEditorDrawingChange change, Action editHere, Func<RackViewAvailabilityFacts> facts)
        {
            var drawn = RackList.ViewAddressesOf(request.Session, request.RackId);
            if (drawn == null || drawn.Count < 2 || !(facts() is { } available)) return;
            var orphans = RackOrphanViews.Of(drawn, available);
            if (orphans.Count == 0 || orphans.Count == drawn.Count) return;
            change.MarkOwesRewrite(OrphansText, ConfirmOrphansText, () => Reread(request.Session, request.RackId, editHere));
        }

        internal const string OrphansText = "El dibujo tiene una vista de este rack que su diseño ya no tiene, y RACKPROYECTAR no lo toma mientras esté. "
                                            + "«Actualizar» redibuja las demás y la quita, y antes pregunta.";

        internal const string ConfirmOrphansText = "¿Quitar del dibujo la vista que el diseño ya no tiene? Un «U» en AutoCAD la devuelve.";

        // The answer of a new Selectivo said that it was placed with a value that changed meanwhile. Its rack is not the active one of the list yet.
        private void OfferToReadTheOldValue(SelectiveEditorViewModel editor)
        {
            if (!(Panel.PresentedSession is SessionId session)) return;
            foreach (var pair in _selectiveDrafts)
            {
                if (ReferenceEquals(pair.Value.Editor, editor)) session = pair.Key.Session;
            }

            _drawnWithOldValues.Add((session, editor.RackId));
            editor.DrawingChange.OfferTheValueInForce(() =>
            {
                OpenRack(editor.RackId);
                Reread(session, editor.RackId, EditSelectiveHere);
            });
        }
    }
}
