using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Linq;
using RackCad.Application.VentanaRackCad;
using RackCad.Application.Workspace;

namespace RackCad.UI.VentanaRackCad
{
    /// <summary>
    /// I-95: the custom properties of a rack without its editor, over the page of that rack. Until now only the classic window had them for a
    /// mezzanine, a beam, a column or a frame (their pages have no tab «Propiedades») and for a rack whose design does not open. One panel serves
    /// them all: «Propiedades…» asks AutoCAD to read them, and only «Actualizar propiedades» writes, those alone. Choosing a rack, opening its
    /// page or a presentation of the window reads and writes nothing here; RACKPROPIEDADES is that same button.
    /// </summary>
    public sealed partial class RackCadWindowViewModel
    {
        internal const string PropertiesKeptText = "Hay propiedades con cambios sin escribir: no se reemplazaron con las del dibujo.";

        private readonly Dictionary<(SessionId Session, string RackId), RackPropertiesPanelViewModel> _rackProperties = new(DraftKeyComparer.Instance);
        private IRackCadPropertiesDoorPort _propertiesDoor;
        private (SessionId Session, string RackId, string Name)? _propertiesTarget;
        private RackPropertiesPanelViewModel _propertiesShown;

        // The rack whose properties RACKPROPIEDADES reads inside itself, and why its editor did not open (null when it has none with that tab).
        private (SessionId Session, string RackId, string Why)? _propertiesReadAsked;

        // Called once by the constructor, after the pages it follows.
        private void WireRackProperties()
        {
            _propertiesDoor = _door as IRackCadPropertiesDoorPort;
            if (_propertiesDoor == null) return;
            _propertiesDoor.PropertiesRead += OnRackPropertiesRead;
            _propertiesDoor.PropertiesWritten += OnRackPropertiesWritten;
            foreach (var page in new INotifyPropertyChanged[] { Mezzanine, SteelBeam, SteelColumn, SteelFrame })
                page.PropertyChanged += (_, _) => Contained(RaiseRackProperties);
        }

        /// <summary>The panel of the rack that is shown, once its properties were read; null otherwise.</summary>
        public RackPropertiesPanelViewModel ShownRackProperties =>
            PropertiesTarget() is { } target && _rackProperties.TryGetValue((target.Session, target.RackId), out var panel) ? panel : null;

        public bool HasShownRackProperties => ShownRackProperties != null;

        /// <summary>«Propiedades…»: the rack that is shown has no open editor with the tab, and its properties are not in the window yet.</summary>
        public bool CanAskRackProperties => PropertiesTarget() != null && ShownRackProperties == null;

        public string AskRackPropertiesLabel => PropertiesTarget() is { } target ? "Propiedades de «" + target.Name + "»…" : string.Empty;

        // The rack the window shows: the one opened in its own page, or the active one of the page of the rack. With an open editor that has the
        // tab, the tab is the place, unless there are changes here that are not written.
        private (SessionId Session, string RackId, string Name)? PropertiesTarget()
        {
            if (_propertiesDoor == null || !(Panel.PresentedSession is SessionId session)) return null;
            switch (_page)
            {
                case RackCadWindowPage.Mezzanine: return OfPage(Mezzanine.OpenedSession, Mezzanine.OpenedRackId, Mezzanine.OpenedName);
                case RackCadWindowPage.Viga: return OfPage(SteelBeam.OpenedSession, SteelBeam.OpenedRackId, SteelBeam.OpenedName);
                case RackCadWindowPage.Columna: return OfPage(SteelColumn.OpenedSession, SteelColumn.OpenedRackId, SteelColumn.OpenedName);
                case RackCadWindowPage.Marco: return OfPage(SteelFrame.OpenedSession, SteelFrame.OpenedRackId, SteelFrame.OpenedName);
                case RackCadWindowPage.Rack:
                    var rack = Panel.Browser.ActiveRackId;
                    if (rack == null || RackList.KindOf(rack) == null) return null;
                    if (HasRackEditor && !(_rackProperties.TryGetValue((session, rack), out var panel) && panel.HasWork)) return null;
                    return (session, rack, RackList.NameOf(rack));
                default: return null;
            }

            (SessionId, string, string)? OfPage(SessionId? opened, string rackId, string name) =>
                rackId != null && opened == session ? (session, rackId, string.IsNullOrWhiteSpace(name) ? RackList.NameOf(rackId) : name) : null;
        }

        // ------------------------------------------------------------------ the gestures

        /// <summary>«Propiedades…» of the rack that is shown, and «Volver a leer del dibujo» of its panel.</summary>
        public void ReadRackProperties()
        {
            Contained(() =>
            {
                if (!(PropertiesTarget() is { } target)) return;
                if (RequestRackProperties(target.Session, target.RackId, target.Name) is string refusal) Say(refusal, failed: true);
            });
        }

        /// <summary>«Actualizar propiedades»: the only gesture that writes them.</summary>
        public void WriteRackProperties()
        {
            Contained(() =>
            {
                if (!(ShownRackProperties is { } panel)) return;
                panel.Tab.CommitProperties();
                if (!panel.CanUpdate || !(panel.Tab.BuildWrite() is { } properties)) return;
                if (_inFlight != null)
                {
                    panel.Say(DoorBusyText, failed: true);
                    return;
                }

                // The request waits BEFORE it is handed over: AutoCAD may run the command, and answer, during the call (M-22).
                var id = ++_lastRequestId;
                _inFlight = new DoorRequest(id, true, panel.Session, panel.RackId, null, panel.Name, IsRackProperties: true);
                panel.Say(string.Empty, failed: false);
                panel.SetWriting(true);
                RaiseWaiting();
                RackList.RefreshStates();
                var result = Hand(() => _propertiesDoor.RequestPropertiesUpdate(new RackPropertiesDoorWrite(id, panel.Session, panel.RackId, properties)));
                if (result.IsStarted) return;
                if (_inFlight != null && _inFlight.Id == id) _inFlight = null;
                RaiseWaiting();
                panel.SetWriting(false);
                panel.Say(RefusalText(result), failed: true);
                RackList.RefreshStates();
            });
        }

        public void DiscardRackProperties() => Contained(() => ShownRackProperties?.Discard());

        /// <summary>«Cerrar»: with changes it asks first.</summary>
        public void CloseRackProperties()
        {
            Contained(() =>
            {
                if (!(ShownRackProperties is { } panel) || !panel.AskClose()) return;
                ForgetRackProperties(panel);
                RaiseRackProperties();
            });
        }

        public void CancelCloseRackProperties() => Contained(() => ShownRackProperties?.CancelClose());

        // ------------------------------------------------------------------ the door

        // One read: why it was not asked, or null when it waits (or already answered, during the call).
        private string RequestRackProperties(SessionId session, string rackId, string name)
        {
            if (_rackProperties.TryGetValue((session, rackId), out var held) && held.HasWork) return PropertiesKeptText;
            if (_inFlight != null) return DoorBusyText;
            var id = ++_lastRequestId;
            _inFlight = new DoorRequest(id, false, session, rackId, null, name, IsRackProperties: true);
            RaiseWaiting();
            var result = Hand(() => _propertiesDoor.RequestProperties(new RackDoorRequest(id, session, rackId)));
            if (result.IsStarted) return null;
            if (_inFlight != null && _inFlight.Id == id) _inFlight = null;
            RaiseWaiting();
            return RefusalText(result);
        }

        private static RackCadClassicResult Hand(Func<RackCadClassicResult> ask)
        {
            try
            {
                return ask() ?? RackCadClassicResult.Without(RackCadClassicStatus.Failed, "sin respuesta.");
            }
            catch (Exception ex)
            {
                return RackCadClassicResult.Without(RackCadClassicStatus.Failed, ex.Message);
            }
        }

        private void OnRackPropertiesRead(RackPropertiesDoorRead read)
        {
            Contained(() =>
            {
                var request = _inFlight;
                if (read == null || request == null || !request.IsRackProperties || request.IsWrite || read.RequestId != request.Id) return;
                _inFlight = null;
                RaiseWaiting();
                if (read.Properties == null)
                {
                    Say("No se pudieron leer las propiedades del rack: " + (string.IsNullOrWhiteSpace(read.Reason) ? "sin detalle." : read.Reason), failed: true);
                    return;
                }

                var key = (request.Session, request.RackId);
                if (!_rackProperties.TryGetValue(key, out var panel))
                {
                    panel = new RackPropertiesPanelViewModel(request.Session, request.RackId, request.SentName);
                    panel.PropertyChanged += OnRackPropertiesPanelChanged;
                    _rackProperties[key] = panel;
                }
                else if (panel.HasWork) // written while the read waited
                {
                    panel.Say(PropertiesKeptText, failed: true);
                    return;
                }

                panel.Load(read.Properties);
                RaiseRackProperties();
            });
        }

        private void OnRackPropertiesWritten(RackPropertiesDoorWritten answer)
        {
            Contained(() =>
            {
                var request = _inFlight;
                if (answer == null || request == null || !request.IsRackProperties || !request.IsWrite || answer.RequestId != request.Id) return;
                _inFlight = null;
                RaiseWaiting();
                if (_rackProperties.TryGetValue((request.Session, request.RackId), out var panel)) panel.Answered(answer);
                if (panel == null || ShownRackProperties != panel) Say(request.SentName + ": " + answer.Message, failed: !answer.Written); // another rack is shown
                RackList.RefreshStates();
                RaiseRackProperties();
            });
        }

        // «Dejar de esperar» of a write: the draft stays, not written.
        private void RackPropertiesStopped(DoorRequest request, string text)
        {
            if (!_rackProperties.TryGetValue((request.Session, request.RackId), out var panel)) return;
            panel.SetWriting(false);
            panel.Say(text, failed: false);
            RackList.RefreshStates();
        }

        // ------------------------------------------------------------------ RACKPROPIEDADES

        // The rack has no editor with the tab, or its editor did not open (<paramref name="why"/>): its properties alone, whose read runs inside the
        // command. False when the window has no door for them: then the classic window is the one that serves the rack.
        private bool AskRackPropertiesByShortcut(RackCadShortcutAsk ask, SessionId session, string rackId, string why)
        {
            if (_propertiesDoor == null) return false;
            _propertiesReadAsked = (session, rackId, why);
            var refusal = RequestRackProperties(session, rackId, RackList.NameOf(rackId));
            if (refusal == null) return true;
            _propertiesReadAsked = null;
            ask.Said = NotOpenedPrefix(why) + refusal + (refusal == PropertiesKeptText ? string.Empty : " " + RackCadShortcutRules.ClassicPropertiesText);
            return true;
        }

        // That read answered: what the command line and the window say.
        private void SayRackPropertiesByShortcut(RackCadShortcutAsk ask, (SessionId Session, string RackId, string Why) asked)
        {
            if (_rackProperties.ContainsKey((asked.Session, asked.RackId)))
            {
                if (asked.Why == null) return;
                ask.Said = NotOpenedPrefix(asked.Why) + RackCadShortcutRules.PropertiesWithoutEditorText;
                Say(asked.Why + RackCadShortcutRules.PropertiesWithoutEditorText, failed: true);
                return;
            }

            var problem = string.IsNullOrWhiteSpace(ActionMessage) ? string.Empty : ActionMessage.Trim() + " ";
            ask.Said = NotOpenedPrefix(asked.Why) + problem + RackCadShortcutRules.ClassicPropertiesText;
        }

        private static string NotOpenedPrefix(string why) => why == null ? string.Empty : "no se abrió el editor del rack. " + why;

        // ------------------------------------------------------------------ what the rest of the window sees of a draft not written

        private bool HasUnwrittenRackProperties(SessionId session, string rackId, out bool writing)
        {
            var has = rackId != null && _rackProperties.TryGetValue((session, rackId), out var panel) && panel.HasWork;
            writing = has && _rackProperties[(session, rackId)].IsWriting;
            return has;
        }

        private IEnumerable<string> UnwrittenRackPropertiesNames(SessionId session) =>
            _rackProperties.Values.Where(panel => panel.Session == session && panel.HasWork).Select(NoticeNameOf);

        private static string NoticeNameOf(RackPropertiesPanelViewModel panel) => "propiedades de «" + panel.Name + "»";

        private void PruneRackProperties(Func<SessionId, bool> alive)
        {
            foreach (var panel in _rackProperties.Values.Where(panel => !alive(panel.Session)).ToList())
            {
                if (panel.HasWork) LostOnPrune(NoticeNameOf(panel));
                ForgetRackProperties(panel);
            }
        }

        private void RackPropertiesDrawingChanged(SessionId session)
        {
            foreach (var panel in _rackProperties.Values.Where(panel => panel.Session == session).ToList()) panel.MarkDrawingChanged();
        }

        private void ForgetRackProperties(RackPropertiesPanelViewModel panel)
        {
            panel.PropertyChanged -= OnRackPropertiesPanelChanged;
            _rackProperties.Remove((panel.Session, panel.RackId));
        }

        private void OnRackPropertiesPanelChanged(object sender, PropertyChangedEventArgs e)
        {
            if (e.PropertyName != nameof(RackPropertiesPanelViewModel.IsDirty)) return;
            Contained(() =>
            {
                RackList.RefreshStates();
                RaiseRackProperties();
            });
        }

        // The rack shown, its page or its panel changed. What the tab of an open editor can write now is not kept here without changes.
        private void RaiseRackProperties()
        {
            if (_propertiesDoor == null) return;
            if (HasRackEditor && Panel.PresentedSession is SessionId session && _rackProperties.TryGetValue((session, Panel.Browser.ActiveRackId), out var held) && !held.HasWork)
                ForgetRackProperties(held);
            var target = PropertiesTarget();
            var shown = ShownRackProperties;
            if (target == _propertiesTarget && ReferenceEquals(shown, _propertiesShown)) return;
            _propertiesTarget = target;
            _propertiesShown = shown;
            OnPropertyChanged(nameof(ShownRackProperties));
            OnPropertyChanged(nameof(HasShownRackProperties));
            OnPropertyChanged(nameof(CanAskRackProperties));
            OnPropertyChanged(nameof(AskRackPropertiesLabel));
        }
    }
}
