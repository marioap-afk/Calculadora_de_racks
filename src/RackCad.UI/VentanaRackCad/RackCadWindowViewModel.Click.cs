using System;
using RackCad.Application.VentanaRackCad;
using RackCad.Application.Workspace;

namespace RackCad.UI.VentanaRackCad
{
    /// <summary>
    /// I-95 (G5; the Owner: a click in any editable block of a system selects the design and shows its editor): the rack that becomes active by a
    /// gesture (a selection in the drawing, the list, a tab) opens its editor, with the read of «Editar aquí» run without a command
    /// (<see cref="IRackCadClickPort"/>). It only reads: an editor already open stays as it is, with its changes; one the user closed opens again
    /// with a new gesture, never with a presentation; a change of drawing opens nothing; and without that door the window waits for «Editar aquí».
    /// </summary>
    public sealed partial class RackCadWindowViewModel
    {
        private IRackCadClickPort _clickDoor;

        // The rack whose editor a gesture asked for, until it can be read: the drawing at rest, no other request waiting and the rack in the list.
        private (SessionId Session, string RackId)? _editorAsked;

        // During Refresh the page of the rack is not presented yet: the editor is asked for at the end of it.
        private bool _refreshing;

        // During the call of a command typed by the user, which asks for its own read.
        private bool _askedByCommand;

        private SessionId? _lastPresentedSession;

        // Called once by the constructor.
        private void WireClick()
        {
            _clickDoor = _door as IRackCadClickPort;
            RackList.RackChosen += AskEditorOfTheActiveRack;
        }

        // The active rack changed (OnBrowserChanged): a gesture, unless what changed is the drawing.
        private void AskEditorOfTheNewActiveRack()
        {
            if (_lastPresentedSession == null || _lastPresentedSession == Panel.PresentedSession) AskEditorOfTheActiveRack();
        }

        private void AskEditorOfTheActiveRack()
        {
            if (_clickDoor == null || _askedByCommand || !(Panel.PresentedSession is SessionId session) || !(Panel.Browser.ActiveRackId is string rack)) return;

            // The very read this gesture asked already (the list makes the rack active, and then says it was chosen).
            if (_inFlight is { IsWrite: false, IsRackProperties: false } waiting && waiting.Session == session && string.Equals(waiting.RackId, rack, StringComparison.OrdinalIgnoreCase)) return;
            _editorAsked = (session, rack);
            if (!_refreshing) OpenTheEditorAsked();
        }

        // Another gesture, page or drawing leaves the one that waited without effect.
        private void OpenTheEditorAsked()
        {
            if (!(_editorAsked is { } asked)) return;
            if (!IsRackPage || Panel.PresentedSession != asked.Session || !string.Equals(Panel.Browser.ActiveRackId, asked.RackId, StringComparison.OrdinalIgnoreCase))
            {
                _editorAsked = null;
                return;
            }

            if (_inFlight != null || !Panel.CanReadDrawing || RackList.KindOf(asked.RackId) == null) return;
            _editorAsked = null;
            if ((EditHereOfTheActiveRack() ?? OtherViewOfTheActiveRack(asked)) is Action read) _clickDoor.ReadWithoutCommand(read, () => Contained(OpenTheEditorAsked));
        }

        // «Editar aquí» of the system of the active rack; null when its editor is open or the window has none for it.
        private Action EditHereOfTheActiveRack()
            => ShowSelectiveOffer ? EditSelectiveHere
            : ShowDynamicOffer ? EditDynamicHere
            : ShowPushBackOffer ? EditPushBackHere
            : ShowCantileverOffer ? EditCantileverHere
            : ShowCamaOffer ? EditCamaHere
            : ShowCabeceraOffer ? EditCabeceraHere
            : ShowMezzanineOffer ? EditMezzanineHere
            : ShowSteelBeamOffer ? EditSteelBeamHere
            : ShowSteelColumnOffer ? EditSteelColumnHere
            : ShowSteelFrameOffer ? EditSteelFrameHere
            : (Action)null;
    }
}
