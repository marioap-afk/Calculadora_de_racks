using System;
using RackCad.Application.VentanaRackCad;
using RackCad.Application.Workspace;

namespace RackCad.UI.VentanaRackCad
{
    /// <summary>
    /// I-95: a block of an old version, with the design of a rack and no identity, is selected. Selecting it only shows what it is and «Recuperar»;
    /// that button asks AutoCAD for the identity (<see cref="RackIdentityRecovery"/>), asks again when other blocks may be views of the same rack, and
    /// opens the editor of the rack it is then, once the drawing can be read.
    /// </summary>
    public sealed partial class RackCadWindowViewModel
    {
        private IRackCadIdentityDoorPort _identityDoor;

        // The definition the request that waits is about, and the question AutoCAD answered with: it stays when the selection ends with the command.
        private string _identityAsked;
        private (SessionId Session, string View, string Question)? _identityQuestion;

        // The rack that was recovered, until the list can be read with it.
        private (SessionId Session, string RackId)? _identityRecovered;

        /// <summary>The selected block can be recovered, or its question waits for an answer.</summary>
        public bool ShowRecoverIdentity => _identityDoor != null && (_identityQuestion != null || Panel.UnidentifiedView != null);

        public bool IsConfirmingRecoverIdentity => _identityQuestion != null;

        public string RecoverIdentityText => _identityQuestion?.Question ?? RackIdentityRecovery.OfferText;

        public string RecoverIdentityLabel => _identityQuestion != null ? "Recuperar solo este" : "Recuperar";

        public bool CanRecoverIdentity => ShowRecoverIdentity && _inFlight == null && Panel.PresentedSession.HasValue;

        // Called once by the constructor.
        private void WireIdentity()
        {
            _identityDoor = _door as IRackCadIdentityDoorPort;
            if (_identityDoor != null) _identityDoor.IdentityAnswered += OnIdentityAnswered;
        }

        /// <summary>«Recuperar», and «Recuperar solo este» of the question: the only two gestures that write.</summary>
        public void RecoverIdentity()
        {
            Contained(() =>
            {
                if (!ShowRecoverIdentity || !(Panel.PresentedSession is SessionId session)) return;
                if (_inFlight != null)
                {
                    Say(DoorBusyText, failed: true);
                    return;
                }

                var view = _identityQuestion?.View ?? Panel.UnidentifiedView;
                var confirmed = _identityQuestion != null;
                var id = ++_lastRequestId;
                _inFlight = new DoorRequest(id, true, session, null, null, null, IsIdentity: true); // before it is handed over (M-22)
                _identityAsked = view;
                RaiseWaiting();
                RaiseIdentity();

                RackCadClassicResult result;
                try
                {
                    result = _identityDoor.RequestIdentity(new RackIdentityRequest(id, session, view, confirmed))
                             ?? RackCadClassicResult.Without(RackCadClassicStatus.Failed, "sin respuesta.");
                }
                catch (Exception ex)
                {
                    result = RackCadClassicResult.Without(RackCadClassicStatus.Failed, ex.Message);
                }

                if (result.IsStarted) return;
                if (_inFlight != null && _inFlight.Id == id) _inFlight = null;
                RaiseWaiting();
                RaiseIdentity();
                Say(RefusalText(result), failed: true);
            });
        }

        /// <summary>«Cancelar» of the question: nothing is written.</summary>
        public void CancelRecoverIdentity()
        {
            _identityQuestion = null;
            RaiseIdentity();
        }

        private void OnIdentityAnswered(RackIdentityAnswer answer)
        {
            Contained(() =>
            {
                var request = _inFlight;
                if (answer == null || request == null || !request.IsIdentity || answer.RequestId != request.Id) return;
                _inFlight = null;
                RaiseWaiting();
                _identityQuestion = answer.NeedsConfirmation ? (request.Session, _identityAsked, answer.Message) : null;
                if (!answer.NeedsConfirmation) Say(answer.Message, failed: answer.RackId == null);
                if (answer.RackId != null) _identityRecovered = (request.Session, answer.RackId);
                RaiseIdentity();
                if (!_refreshing) OpenTheRackRecovered(); // the command still runs as a rule: then the end of the next presentation does it
            });
        }

        // From Refresh. The list is read again by the gesture of the user («Recuperar»), once, as soon as no command runs.
        private void OpenTheRackRecovered()
        {
            if (!(_identityRecovered is { } recovered)) return;
            if (Panel.PresentedSession != recovered.Session)
            {
                _identityRecovered = null;
                return;
            }

            if (_inFlight != null || !Panel.CanReadDrawing) return;
            RackList.Reload();
            if (RackList.KindOf(recovered.RackId) == null) return; // AutoCAD is still busy: the next presentation tries again
            _identityRecovered = null;
            OpenRack(recovered.RackId);
        }

        // From Present: a question is about the drawing and the block it was asked for; another selection takes it away.
        private void PresentIdentity()
        {
            if (_identityQuestion is { } asked && (Panel.PresentedSession != asked.Session || Panel.Browser.SelectionRackId != null
                || (Panel.UnidentifiedView != null && !string.Equals(Panel.UnidentifiedView, asked.View, StringComparison.OrdinalIgnoreCase))))
                _identityQuestion = null;
            RaiseIdentity();
        }

        private void IdentityStopped(string text)
        {
            Say(text, failed: false);
            RaiseIdentity();
        }

        private void RaiseIdentity()
        {
            OnPropertyChanged(nameof(ShowRecoverIdentity));
            OnPropertyChanged(nameof(IsConfirmingRecoverIdentity));
            OnPropertyChanged(nameof(RecoverIdentityText));
            OnPropertyChanged(nameof(RecoverIdentityLabel));
            OnPropertyChanged(nameof(CanRecoverIdentity));
        }
    }
}
