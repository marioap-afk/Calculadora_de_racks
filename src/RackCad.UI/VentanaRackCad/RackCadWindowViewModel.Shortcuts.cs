using System;
using RackCad.Application.VentanaRackCad;
using RackCad.Application.Workspace;

namespace RackCad.UI.VentanaRackCad
{
    /// <summary>
    /// T6 rl (answer of the Owner, 2026-11-27: «La ventana, ya»; VA-S2 completed): RACKVARIABLES and RVA open the page «Variables»; RACKPROPIEDADES
    /// and RPR open the tab «Propiedades» of the editor of the rack they designate, or «Propiedades del proyecto» with «Proyecto». The command
    /// the user typed is the gesture: it asks the window during the call, and the window shows the page with the gestures it already has
    /// (the first read of «Variables», «Editar aquí» of the rack). The read those gestures hand to the door runs inside the command, so no
    /// second command leaves the window; when it answered, the command says so (<see cref="IRackCadShortcutPort.ShortcutDone"/>) and the
    /// window shows the tab.
    /// </summary>
    public sealed partial class RackCadWindowViewModel
    {
        /// <summary>The tab «Propiedades del proyecto» of the page «Variables».</summary>
        internal const int ProjectPropertiesTabIndex = 1;

        private IRackCadShortcutPort _shortcutDoor;

        // The rack whose tab «Propiedades» is shown when the read of its «Editar aquí», asked by RACKPROPIEDADES, answers.
        private (SessionId Session, string RackId)? _propertiesAsked;

        // The draft RACKCABECERA asked for, while its read of the variables runs inside the command (I-74 Lote 20).
        private DraftWait _cabeceraAsked;

        // A command asks the window (correction 4 of the review): the presentation of the pages reads nothing on its own meanwhile.
        private bool _shortcutAsking;

        // Called once by the constructor.
        private void WireShortcuts()
        {
            _shortcutDoor = _door as IRackCadShortcutPort;
            if (_shortcutDoor == null) return;
            _shortcutDoor.ShortcutAsked += OnShortcutAsked;
            _shortcutDoor.ShortcutDone += OnShortcutDone;
        }

        // The command asks, inside itself: the window pulls the state of the host (the drawing where the command runs) and shows the page.
        private void OnShortcutAsked(RackCadShortcutAsk ask)
        {
            _askedByCommand = true; // I-95: the command asks for its own read
            _editorAsked = null;
            try
            {
                ShowWhatTheCommandAsked(ask);
            }
            finally
            {
                _askedByCommand = false;
            }
        }

        private void ShowWhatTheCommandAsked(RackCadShortcutAsk ask)
        {
            Contained(() =>
            {
                if (ask == null) return;

                // Correction 4 of the review: pulling the state of the host presents the pages, and «Variables» reads on its own when it is
                // shown and not read; while the command asks, it does not, so the one read of the command is the one of what it opens.
                _shortcutAsking = true;
                try
                {
                    Refresh();
                }
                finally
                {
                    _shortcutAsking = false;
                }

                ask.Taken = true;
                _propertiesAsked = null;
                _propertiesReadAsked = null;
                _cabeceraAsked = null;
                if (ask.Target == RackCadShortcutTarget.RackProperties) ShowRackPropertiesByShortcut(ask);
                else if (ask.Target == RackCadShortcutTarget.NewCabecera) StartNewCabeceraByShortcut(ask); // T7 cab: RACKCABECERA and RCB
                else if (ask.Target == RackCadShortcutTarget.StructuralSection) ShowStructuralSectionByShortcut(ask); // T7 per: RACKSECCION
                else if (ask.Target == RackCadShortcutTarget.Mezzanine) ShowMezzanineByShortcut(ask); // I-78 L05: RACKMEZZANINE
                else if (ask.Target == RackCadShortcutTarget.MezzanineRack) OpenMezzanineByShortcut(ask); // I-78 L05: RACKEDITAR on a mezzanine
                else if (ask.Target == RackCadShortcutTarget.SteelBeam) OpenSteelBeamPage(); // I-88: RACKVIGA, as a click on its card
                else if (ask.Target == RackCadShortcutTarget.SteelBeamRack) OpenSteelBeamByShortcut(ask); // I-88: RACKEDITAR on a beam
                else if (ask.Target == RackCadShortcutTarget.SteelColumn) OpenSteelColumnPage(); // I-88: RACKCOLUMNA, as a click on its card
                else if (ask.Target == RackCadShortcutTarget.SteelFrame) OpenSteelFramePage(); // I-88: RACKMARCO, as a click on its card
                else if (ask.Target == RackCadShortcutTarget.SteelColumnRack) OpenSteelColumnByShortcut(ask); // I-88: RACKEDITAR on a column
                else if (ask.Target == RackCadShortcutTarget.SteelFrameRack) OpenSteelFrameByShortcut(ask); // I-88: RACKEDITAR on a frame
                else ShowVariablesByShortcut(ask);
            });
        }

        // The read the window asked answered (or there was none): the tab asked.
        private void OnShortcutDone(RackCadShortcutAsk ask)
        {
            Contained(() =>
            {
                if (ask == null) return;
                if (ask.Target == RackCadShortcutTarget.MezzanineRack)
                {
                    SayMezzanineByShortcut(ask); // I-78 L05
                }
                else if (ask.Target == RackCadShortcutTarget.SteelBeamRack)
                {
                    SaySteelBeamByShortcut(ask); // I-88
                }
                else if (ask.Target == RackCadShortcutTarget.SteelColumnRack)
                {
                    SaySteelColumnByShortcut(ask); // I-88
                }
                else if (ask.Target == RackCadShortcutTarget.SteelFrameRack)
                {
                    SaySteelFrameByShortcut(ask); // I-88
                }
                else if (ask.Target == RackCadShortcutTarget.ProjectProperties)
                {
                    if (VariablesPage is VariablesPageViewModel page) page.SelectedTab = ProjectPropertiesTabIndex;
                }
                else if (ask.Target == RackCadShortcutTarget.NewCabecera && _cabeceraAsked is { } wait)
                {
                    _cabeceraAsked = null;
                    if (wait.Opening != null) SayNewCabecera(ask, wait.Opening);
                }
                else if (ask.Target == RackCadShortcutTarget.RackProperties && _propertiesReadAsked is { } alone)
                {
                    _propertiesReadAsked = null;
                    SayRackPropertiesByShortcut(ask, alone); // I-95
                }
                else if (ask.Target == RackCadShortcutTarget.RackProperties && _propertiesAsked is { } asked)
                {
                    _propertiesAsked = null;
                    var here = Panel.PresentedSession == asked.Session
                               && string.Equals(Panel.Browser.ActiveRackId, asked.RackId, StringComparison.OrdinalIgnoreCase);
                    if (!here || !ShowPropertiesTabOfActiveEditor())
                    {
                        // T6rl-S14 (correction 1 of the review): a rack whose editor does not open (a broken reference to a variable, views
                        // with different designs) is one the classic window still serves: the window says where it is.
                        // I-95: with its door, the window reads the properties alone, inside this same command, and says it when they answered.
                        var why = string.IsNullOrWhiteSpace(ActionMessage) ? string.Empty : ActionMessage.Trim() + " ";
                        if (here && AskRackPropertiesByShortcut(ask, asked.Session, asked.RackId, why)) return;
                        ask.Said = "no se abrió el editor del rack. " + why + RackCadShortcutRules.ClassicPropertiesText;
                        if (here) Say(why + RackCadShortcutRules.ClassicPropertiesText, failed: true);
                    }
                }
            });
        }

        // «Variables» (and its tab «Propiedades del proyecto»): shown as by a click; the first time for the drawing it reads it (inside the
        // command). A page with a draft keeps it, as when it is shown by hand.
        private void ShowVariablesByShortcut(RackCadShortcutAsk ask)
        {
            ShowPage(RackCadWindowPage.Variables);
            VariablesPageShown(); // also when it was already the page shown (the Refresh of the ask read nothing); reads at most once
            if (ask.Target == RackCadShortcutTarget.ProjectProperties && VariablesPage is VariablesPageViewModel shown)
                shown.SelectedTab = ProjectPropertiesTabIndex;

            var page = VariablesPage;
            if (page != null && page.IsNotLoaded && !page.IsReading) ask.Said = RackCadShortcutRules.BusyText;
        }

        // The rack: its page, as a click in the list; its editor open shows the tab now; otherwise «Editar aquí» (its read runs inside the
        // command) and the tab when it answered.
        private void ShowRackPropertiesByShortcut(RackCadShortcutAsk ask)
        {
            var rack = ask.RackId;
            var session = Panel.PresentedSession;
            if (rack == null || !session.HasValue)
            {
                ask.Said = "no hay un rack ni un dibujo en la ventana.";
                return;
            }

            if (RackList.KindOf(rack) == null)
            {
                ask.Said = RackCadShortcutRules.NotInTheListText;
                return;
            }

            OpenRack(rack);
            if (!string.Equals(Panel.Browser.ActiveRackId, rack, StringComparison.OrdinalIgnoreCase))
            {
                ask.Said = "no se pudo ir al rack: el rack abierto tiene texto sin aplicar. Termínalo o descártalo en su página y vuelve a intentarlo.";
                return;
            }

            if (ShowPropertiesTabOfActiveEditor()) return; // T7 cab: a cabecera of its own has the tab now (T6rl-S10 no longer holds)

            if (_inFlight != null)
            {
                ask.Said = RackCadShortcutRules.BusyText;
                return;
            }

            _propertiesAsked = (session.Value, rack);
            if (ShowSelectiveOffer) EditSelectiveHere();
            else if (ShowDynamicOffer) EditDynamicHere();
            else if (ShowPushBackOffer) EditPushBackHere();
            else if (ShowCantileverOffer) EditCantileverHere();
            else if (ShowCamaOffer) EditCamaHere();
            else if (ShowCabeceraOffer) EditCabeceraHere(); // T7 cab: its read runs inside the command too
            else if (AskRackPropertiesByShortcut(ask, session.Value, rack, why: null)) // I-95: no editor with the tab: its properties alone
            {
                _propertiesAsked = null;
            }
            else if (ShowMezzanineOffer) // I-78 L05: a mezzanine has no tab «Propiedades»; it says where it is edited
            {
                _propertiesAsked = null;
                ask.Said = MezzanineDoorRules.NoPropertiesText;
            }
            else if (ShowSteelBeamOffer) // I-88: neither has a beam
            {
                _propertiesAsked = null;
                ask.Said = SteelBeamDoorTexts.NoProperties;
            }
            else if (ShowSteelColumnOffer) // I-88: nor a column
            {
                _propertiesAsked = null;
                ask.Said = SteelColumnDoorTexts.NoProperties;
            }
            else if (ShowSteelFrameOffer) // I-88: nor a frame
            {
                _propertiesAsked = null;
                ask.Said = SteelFrameDoorTexts.NoProperties;
            }
            else
            {
                _propertiesAsked = null;
                ask.Said = RackCadShortcutRules.NoEditorText;
            }
        }

        // T7 cab (the Owner on 2026-11-27: «Abren la ventana»): RACKCABECERA and RCB, «Nuevo» › «Cabecera en esta ventana» as a click on it: a
        // new draft with the defaults of the classic configurator. What the window said goes to the command line; when the draft waits for the
        // variables (I-74 Lote 20), whose read runs inside the command too, it is said when the command ends.
        private void StartNewCabeceraByShortcut(RackCadShortcutAsk ask)
        {
            var opening = StartNewCabecera();
            if (opening.IsWaiting) _cabeceraAsked = _draftWait;
            else SayNewCabecera(ask, opening);
        }

        private static void SayNewCabecera(RackCadShortcutAsk ask, RackCadDraftOpening opening)
        {
            ask.Said = opening.Opened && opening.Draft != null ? RackCadShortcutRules.NewCabeceraText(opening.Draft.Label) : opening.Reason;
        }

        // The tab «Propiedades» of the editor of the active rack, when one is open.
        private bool ShowPropertiesTabOfActiveEditor()
        {
            if (ActiveSelectiveEditor is SelectiveEditorViewModel selective)
                selective.SelectedTab = SelectiveEditorViewModel.PropertiesTabIndex;
            else if (ActiveDynamicEditor is DynamicEditorViewModel dynamic)
                dynamic.SelectedTab = DynamicEditorViewModel.PropertiesTabIndex;
            else if (ActivePushBackEditor is PushBackEditorViewModel pushBack)
                pushBack.SelectedTab = PushBackEditorViewModel.PropertiesTabIndex;
            else if (ActiveCantileverEditor is CantileverEditorViewModel cantilever)
                cantilever.SelectedTab = CantileverEditorViewModel.PropertiesTabIndex;
            else if (ActiveCamaEditor is CamaEditorViewModel cama)
                cama.SelectedTab = CamaEditorViewModel.PropertiesTabIndex;
            else if (ActiveCabeceraEditor is CabeceraEditorViewModel cabecera) // T7 cab
                cabecera.SelectedTab = CabeceraEditorViewModel.PropertiesTabIndex;
            else
                return false;
            return true;
        }
    }
}
