using System;
using System.Collections.Generic;
using System.Linq;
using RackCad.Application.Persistence;
using RackCad.Application.VentanaRackCad;
using RackCad.Application.Workspace;
using RackCad.UI.Workspace;

namespace RackCad.UI.VentanaRackCad
{
    /// <summary>
    /// The page «Variables» in the RackCad window (I-64 A-14, cuarta tanda, va). One page per drawing, as the drafts of the racks: it
    /// reads with RACKVARIABLESLEER (no undo marker) when it is first shown, and writes its whole draft with ONE RACKVARIABLESAPLICAR
    /// (VA-02). The one request of the door is shared with the editors (S-16): only one waits at a time, with its number, the drawing it
    /// was made for and «Dejar de esperar». A page with changes is work not written: the drawing does not close (D-08). Without a door
    /// that implements <see cref="IRackCadVariablesDoorPort"/>, the section keeps its intermediate step (RACKVARIABLES).
    /// </summary>
    public sealed partial class RackCadWindowViewModel
    {
        private const string VariablesName = "Variables";

        private const string VariablesWriteTakenText =
            "AutoCAD ya está escribiendo las variables. Termina o cancela la orden en AutoCAD: la ventana recibirá su respuesta.";
        private IRackCadVariablesDoorPort _variablesDoor;
        private readonly Dictionary<SessionId, VariablesPageViewModel> _variablesPages = new();

        private void InitializeVariables()
        {
            _variablesDoor = _door as IRackCadVariablesDoorPort;
            if (_variablesDoor == null) return;
            _variablesDoor.VariablesRead += OnVariablesRead;
            _variablesDoor.VariablesWritten += OnVariablesWritten;
        }

        /// <summary>The page «Variables» is edited here: the window has the door of the page.</summary>
        public bool HasVariablesDoor => _variablesDoor != null;

        /// <summary>Without the door of the page, the section is still the intermediate step that opens RACKVARIABLES.</summary>
        public bool ShowVariablesClassicStep => _variablesDoor == null;

        /// <summary>The page «Variables» of the drawing of the window; null without a drawing or without the door of the page.</summary>
        public VariablesPageViewModel VariablesPage =>
            _variablesDoor != null && Panel.PresentedSession.HasValue ? PageFor(Panel.PresentedSession.Value) : null;

        private VariablesPageViewModel PageFor(SessionId session)
        {
            if (_variablesPages.TryGetValue(session, out var page)) return page;
            page = new VariablesPageViewModel(session, racks => VariablesConflictsOf(session, racks), _catalog);
            page.ReadRequested += ReadVariables;
            page.UpdateRequested += UpdateVariables;
            page.OpenRackRequested += OpenRack;
            page.OpenTemplateRequested += id => Contained(() => ShowTemplate(session, id)); // I-74 Lote 21
            page.ClassicRequested += () => Run(RackCadClassicAction.ClassicMenu); // T6 rl: RACKVARIABLES opens this page; the classic window is in RACKMENU
            page.PropertyChanged += (_, e) =>
            {
                if (e.PropertyName != nameof(VariablesPageViewModel.IsDirty) && e.PropertyName != nameof(VariablesPageViewModel.IsWriting)) return;
                OnPropertyChanged(nameof(HeaderText));
            };
            page.SetOtherRequestWaiting(_inFlight != null);
            _variablesPages[session] = page;
            return page;
        }

        // The page is shown: the first time for its drawing it reads it (a command without an undo mark).
        private void VariablesPageShown()
        {
            var page = VariablesPage;
            if (page != null && page.IsNotLoaded && !page.IsReading && _inFlight == null) ReadVariables(page);
        }

        // The window follows the drawing of AutoCAD: the page shown is the one of that drawing.
        private void PresentVariables()
        {
            if (_variablesDoor == null) return;
            OnPropertyChanged(nameof(VariablesPage));
            if (IsVariablesPage && !_shortcutAsking) VariablesPageShown(); // T6 rl: not while a command asks the window (RackCadWindowViewModel.Shortcuts.cs)
        }

        // afterOwnWrite (smoke T4, F-2): the read that follows «Actualizar» is asked inside the answer of RACKVARIABLESAPLICAR, while that
        // command still runs in AutoCAD, and the door refuses it as Busy. That refusal is not the user's problem: the page keeps the message
        // of the write, stays not loaded, and reads the drawing when the window presents it again once the command ended.
        private void ReadVariables(VariablesPageViewModel page) => ReadVariables(page, afterOwnWrite: false);

        private void ReadVariables(VariablesPageViewModel page, bool afterOwnWrite)
        {
            Contained(() =>
            {
                if (_variablesDoor == null || page == null) return;
                if (!Panel.PresentedSession.HasValue || page.Session != Panel.PresentedSession.Value)
                {
                    page.Say("Esta página es de otro dibujo: vuelve a ese dibujo para leerla.", true);
                    return;
                }

                if (_inFlight != null)
                {
                    page.Say(DoorBusyText, true);
                    return;
                }

                // The request waits BEFORE it is handed over: AutoCAD may run the command, and answer, during the call (M-22).
                var id = ++_lastRequestId;
                _inFlight = new DoorRequest(id, false, page.Session, null, null, null, IsVariables: true);
                page.BeginReading();
                RaiseWaiting();

                var result = AskForVariables(id, page.Session);
                if (result.IsStarted) return;
                if (_inFlight != null && _inFlight.Id == id) _inFlight = null;
                RaiseWaiting();
                page.EndReading(afterOwnWrite && result.Status == RackCadClassicStatus.Busy ? null : RefusalText(result));
            });
        }

        // Hands RACKVARIABLESLEER to AutoCAD, for the page or for a draft that waits: a door that throws did not start it.
        private RackCadClassicResult AskForVariables(long id, SessionId session)
        {
            try
            {
                return _variablesDoor.RequestVariables(new VariablesDoorRequest(id, session))
                       ?? RackCadClassicResult.Without(RackCadClassicStatus.Failed, "sin respuesta.");
            }
            catch (Exception ex)
            {
                return RackCadClassicResult.Without(RackCadClassicStatus.Failed, ex.Message);
            }
        }

        private void OnVariablesRead(VariablesDoorRead read)
        {
            Contained(() =>
            {
                var request = _inFlight;
                if (read == null || request == null || request.IsWrite || !request.IsVariables || read.RequestId != request.Id) return;
                _inFlight = null;
                var wait = DraftWaitOf(request);
                RaiseWaiting();
                if (read.Read) TabsTakeTexts(request.Session, read.Registry); // I-74 Lote 19: before the draft that waited for them is born
                if (wait != null) DraftRead(wait, read);
                else if (IsTowerVariablesRequest(request)) TowerVariablesRead(request.Session, read); // I-79 Lote 8
                else if (_variablesPages.TryGetValue(request.Session, out var page)) page.Load(read, RackList.ListedNameOf);
                if (read.Read) EditorsTakeVariables(request.Session, read.Registry);
                if (read.Read) EditorsTakeTemplates(request.Session, read.TemplateRegister);
            });
        }

        // I-74 Lotes 15 and 17: the variables of the drawing were read again, so the Dinámicos and the Push Back open in the window offer the ones of now.
        private void EditorsTakeVariables(SessionId session, ProjectVariablesReadResult registry)
        {
            foreach (var pair in _dynamicDrafts.Where(p => p.Key.Session == session).ToList()) pair.Value.Editor.TakeVariables(registry);
            foreach (var pair in _pushBackDrafts.Where(p => p.Key.Session == session).ToList()) pair.Value.Editor.TakeVariables(registry);
            foreach (var pair in _cantileverDrafts.Where(p => p.Key.Session == session).ToList()) pair.Value.Editor.TakeVariables(registry); // Lote 20
            foreach (var pair in _camaDrafts.Where(p => p.Key.Session == session).ToList()) pair.Value.Editor.TakeVariables(registry);
            foreach (var pair in _cabeceraDrafts.Where(p => p.Key.Session == session).ToList()) pair.Value.Editor.TakeVariables(registry);
            if (TowerIsOf(session)) PickTower.TakeVariables(registry, session); // I-79 Lote 8

            // I-74 Lote 25: and the Selectivos, the ones of the drawing and the new ones, which kept the variables of the moment they opened.
            foreach (var pair in _selectiveDrafts.Where(p => p.Key.Session == session).ToList()) pair.Value.Editor.TakeVariables(registry);
            foreach (var entry in _draftEntries.Where(e => e.Session == session).ToList())
            {
                if (entry.Editor is SelectiveEditorViewModel selective && !_selectiveDrafts.Values.Any(d => ReferenceEquals(d.Editor, selective))) selective.TakeVariables(registry);
            }

            // I-77-L02: and the items of their BOM, after the numbers of each draft, so they are counted with those. Those of a Selectivo go with its tabs.
            foreach (var pair in _dynamicDrafts.Where(p => p.Key.Session == session).ToList()) pair.Value.Editor.ItemsTab.TakeVariables(registry);
            foreach (var pair in _pushBackDrafts.Where(p => p.Key.Session == session).ToList()) pair.Value.Editor.ItemsTab.TakeVariables(registry);
            foreach (var pair in _cantileverDrafts.Where(p => p.Key.Session == session).ToList()) pair.Value.Editor.ItemsTab.TakeVariables(registry);
        }

        // «Actualizar» of the page: the whole draft, with what the page read, in ONE request of the door (VA-02).
        private void UpdateVariables(VariablesPageViewModel page)
        {
            Contained(() =>
            {
                if (_variablesDoor == null || page == null) return;
                if (!Panel.PresentedSession.HasValue || page.Session != Panel.PresentedSession.Value)
                {
                    page.Say("Este borrador es de otro dibujo: vuelve a ese dibujo para escribirlo.", true);
                    return;
                }

                if (_inFlight != null)
                {
                    page.Say(DoorBusyText, true);
                    return;
                }

                var id = ++_lastRequestId;
                var write = page.BuildWrite(id);
                if (write == null)
                {
                    page.Say("No hay un borrador que escribir.", true);
                    return;
                }

                _inFlight = new DoorRequest(id, true, page.Session, null, null, null, IsVariables: true);
                page.BeginWriting();
                RaiseWaiting();

                RackCadClassicResult result;
                try
                {
                    result = _variablesDoor.RequestVariablesUpdate(write) ?? RackCadClassicResult.Without(RackCadClassicStatus.Failed, "sin respuesta.");
                }
                catch (Exception ex)
                {
                    result = RackCadClassicResult.Without(RackCadClassicStatus.Failed, ex.Message);
                }

                if (result.IsStarted) return;
                if (_inFlight != null && _inFlight.Id == id) _inFlight = null;
                RaiseWaiting();
                page.EndWriting(new VariablesDoorWritten(id, false, RefusalText(result)));
            });
        }

        // The answer to «Actualizar»: written, the clean editors of the racks it redrew are marked «El dibujo cambió» (they hold what was read
        // before; T6 st, they were closed) and the page reads the drawing again; not written, the draft stays with the reason.
        private void OnVariablesWritten(VariablesDoorWritten written)
        {
            Contained(() =>
            {
                var request = _inFlight;
                if (written == null || request == null || !request.IsWrite || !request.IsVariables || written.RequestId != request.Id) return;
                _inFlight = null;
                RaiseWaiting();
                if (!_variablesPages.TryGetValue(request.Session, out var page)) return;
                page.EndWriting(written);
                if (!written.Written) return;
                VariablesWrittenFor(request.Session, written); // T6 at: shared with «Actualizar todo»
            });
        }

        // What follows a write of the page (its own «Actualizar», or «Actualizar todo», T6 at): the clean editors of the racks it redrew are
        // marked «El dibujo cambió», with «Volver a leer del dibujo» (T6 st, review of 5114345e, A1; the Owner: «Sí, marcarlo»; they were
        // closed), and the page reads the drawing again (a read asked inside the answer of the write: the door may say Busy, smoke T4 F-2).
        private void VariablesWrittenFor(SessionId session, VariablesDoorWritten written)
        {
            Contained(() =>
            {
                if (written == null || !written.Written) return;
                if (written.RegistryWritten) // AR-L03-26: a new Selectivo holds the variables it was born with, whatever the page or the racks redrawn
                    foreach (var entry in _draftEntries.Where(e => e.Session == session))
                    {
                        (entry.Editor as SelectiveEditorViewModel)?.OfferReopen();
                        (entry.Editor as IDraftLinkHost)?.OfferReopen(); // I-74 Lotes 15 and 17: until the page reads the variables again, below
                    }

                if (written.RegistryWritten && TowerIsOf(session)) PickTower.OfferReopen(); // I-79 Lote 8

                if (!_variablesPages.TryGetValue(session, out var page)) return;
                TemplatesDrawingChanged(session); // I-76: a rack may have another name or other levels now
                var marked = (written.RedrawnRackIds ?? Array.Empty<string>()).Select(rack => MarkRedrawn(session, rack)).Where(name => name != null).ToList();
                if (marked.Count > 0)
                {
                    page.Say(page.Message + " El editor de " + string.Join(", ", marked)
                             + " muestra lo que había antes: pulsa en él «Volver a leer del dibujo».", false);
                    RaiseDynamic();
                }

                RackList.RefreshStates();
                OnPropertyChanged(nameof(HeaderText));
                ReadVariables(page, afterOwnWrite: true);
            });
        }

        // VA-04: the racks, among the ones the page would redraw, that have an unwritten draft in the window: a Selectivo, a Dinámico (I-74
        // Lote 15), a Push Back (Lote 17), a Cantilever, a loose cama or a loose cabecera (Lote 20). The page «Plantillas» asks it too.
        private IReadOnlyList<(string RackId, string Name)> VariablesConflictsOf(SessionId session, IReadOnlyList<string> racks)
        {
            var conflicts = new List<(string RackId, string Name)>();
            foreach (var rack in racks ?? Array.Empty<string>())
            {
                if (_selectiveDrafts.TryGetValue((session, rack), out var entry) && (entry.Editor.IsDirty || entry.Editor.IsWriting))
                    conflicts.Add((rack, SelectiveNameOf(entry)));
                else if (_dynamicDrafts.TryGetValue((session, rack), out var dynamic) && (dynamic.Editor.IsDirty || dynamic.Editor.IsWriting))
                    conflicts.Add((rack, DynamicNameOf(dynamic.Editor)));
                else if (_pushBackDrafts.TryGetValue((session, rack), out var pushBack) && (pushBack.Editor.IsDirty || pushBack.Editor.IsWriting))
                    conflicts.Add((rack, PushBackNameOf(pushBack)));
                else if (_cantileverDrafts.TryGetValue((session, rack), out var cantilever) && (cantilever.Editor.IsDirty || cantilever.Editor.IsWriting))
                    conflicts.Add((rack, CantileverNameOf(cantilever)));
                else if (_camaDrafts.TryGetValue((session, rack), out var cama) && (cama.Editor.IsDirty || cama.Editor.IsWriting))
                    conflicts.Add((rack, CamaNameOf(cama)));
                else if (_cabeceraDrafts.TryGetValue((session, rack), out var cabecera) && (cabecera.Editor.IsDirty || cabecera.Editor.IsWriting))
                    conflicts.Add((rack, CabeceraNameOf(cabecera)));
                else if (PickTowerDraftState(session, rack, out var writing, out var changed) && (writing || changed)) conflicts.Add((rack, TowerName)); // I-79 Lote 8
            }

            return conflicts;
        }

        private void RefreshVariablesConflicts()
        {
            foreach (var page in _variablesPages.Values) page.RefreshConflicts();
        }

        // D-08: the page with changes (or writing) is work not written of its drawing, named «Variables».
        private IEnumerable<string> UnwrittenVariablesNames(SessionId session)
            => _variablesPages.TryGetValue(session, out var page) && (page.HasDraft || page.IsWriting) ? new[] { VariablesName } : Array.Empty<string>();

        // The page of a drawing that was closed has nowhere to be written: it is forgotten, and a lost draft is said.
        private void PruneVariables(IWorkspaceBrowserSummaryPort port)
        {
            foreach (var session in _propertyTexts.Keys.Where(session => !IsAlive(port, session)).ToList()) _propertyTexts.Remove(session); // I-74 Lote 19
            var dead = _variablesPages.Where(p => !IsAlive(port, p.Key)).ToList();
            if (dead.Count == 0) return;
            var lost = dead.Any(p => p.Value.HasDraft || p.Value.IsWriting);
            foreach (var pair in dead) _variablesPages.Remove(pair.Key);
            if (lost) LostOnPrune("«" + VariablesName + "»"); // T5 cm: said once, with what the other prunes lost (RackCadWindowViewModel.Prune.cs)
            OnPropertyChanged(nameof(VariablesPage));
        }

        // «Dejar de esperar» of a request of the page, or of a draft that waits for the variables.
        private void StopWaitingVariables(DoorRequest request)
        {
            if (IsTowerVariablesRequest(request))
            {
                TowerVariablesStopped(request.Session); // I-79 Lote 8
                return;
            }

            if (DraftWaitOf(request) is DraftWait wait)
            {
                _draftWait = null;
                Say(RackCadDraftNaming.NothingDoneText("Se dejó de esperar a AutoCAD", wait.Reopened?.Item.Label), failed: false);
                return;
            }

            if (!_variablesPages.TryGetValue(request.Session, out var page)) return;
            if (request.IsWrite) page.StoppedWaiting();
            else page.EndReading("Se dejó de esperar la lectura: si la orden llega a correr, no mostrará nada. Vuelve a leer la página.");
        }

        private void VariablesWriteTaken(DoorRequest request)
        {
            if (_variablesPages.TryGetValue(request.Session, out var page)) page.WriteTaken();
        }

        // One request at a time: every page knows whether another request of the window waits (its «Actualizar» says why it cannot). The
        // read of a draft is not of the page, though the door is the same (CD-L03-93).
        private void RaiseVariablesWaiting()
        {
            foreach (var page in _variablesPages.Values)
                page.SetOtherRequestWaiting(_inFlight != null && !(_inFlight.IsVariables && DraftWaitOf(_inFlight) == null && !IsTowerVariablesRequest(_inFlight) && _inFlight.Session == page.Session));
        }
    }
}
