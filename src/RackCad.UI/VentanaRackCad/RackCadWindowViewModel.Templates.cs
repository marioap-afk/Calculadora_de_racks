using System;
using System.Collections.Generic;
using System.Linq;
using RackCad.Application.Persistence;
using RackCad.Application.Systems.Selective;
using RackCad.Application.VentanaRackCad;
using RackCad.Application.Workspace;
using RackCad.Domain.RackFrames;
using RackCad.Domain.Systems.Selective;
using RackCad.Application.RackFrames;

namespace RackCad.UI.VentanaRackCad
{
    /// <summary>
    /// I-76: the page «Plantillas de dibujo» in the RackCad window, with the rules of the page «Variables»: one page per drawing, the one
    /// request of the door shared with everything else of the window (S-16), and a page with changes is work not written of its drawing (D-08).
    /// The page reads the drawing every time it is shown, for its drafts survive a read. The window also keeps the templates of each drawing
    /// as it last knew them and gives them to its Selectivo editors, so a post can choose one without reading again. Without a door that
    /// implements <see cref="IRackCadTemplatesDoorPort"/> there is no section.
    /// </summary>
    public sealed partial class RackCadWindowViewModel
    {
        private const string TemplatesName = "Plantillas de dibujo";

        private const string TemplatesWriteTakenText =
            "AutoCAD ya está escribiendo la plantilla y sus racks. Termina o cancela la orden en AutoCAD: la ventana recibirá su respuesta.";

        private readonly Dictionary<SessionId, TemplatesPageViewModel> _templatesPages = new();
        private readonly Dictionary<SessionId, IReadOnlyList<DrawingCabeceraTemplate>> _templatesOfDrawing = new();
        private readonly Dictionary<SessionId, IReadOnlyList<DrawingSystemTemplate>> _systemsOfDrawing = new(); // I-76: frentes and levels
        private IRackCadTemplatesDoorPort _templatesDoor;

        private void InitializeTemplates()
        {
            _templatesDoor = _door as IRackCadTemplatesDoorPort;
            if (_templatesDoor == null) return;
            _templatesDoor.TemplatesRead += OnTemplatesRead;
            _templatesDoor.TemplatesWritten += OnTemplatesWritten;
        }

        public bool HasTemplatesDoor => _templatesDoor != null;

        public bool IsTemplatesPage => _page == RackCadWindowPage.Plantillas;

        /// <summary>The page «Plantillas de dibujo» of the drawing of the window; null without a drawing or without the door of the page.</summary>
        public TemplatesPageViewModel TemplatesPage =>
            _templatesDoor != null && Panel.PresentedSession.HasValue ? TemplatesPageFor(Panel.PresentedSession.Value) : null;

        private TemplatesPageViewModel TemplatesPageFor(SessionId session)
        {
            if (_templatesPages.TryGetValue(session, out var page)) return page;
            page = new TemplatesPageViewModel(session, _catalog, racks => VariablesConflictsOf(session, racks));
            page.ReadRequested += p => ReadTemplates(p, quiet: false);
            page.WriteRequested += WriteTemplates;
            page.OpenRackRequested += OpenRack;
            page.OpenBeamRequested += (id, templates) => OpenSteelBeamTemplate(session, id, templates); // I-88
            page.BeamText = content => SteelBeam.TextOf(content);
            page.OpenColumnRequested += (id, snapshot) => OpenSteelColumnTemplate(session, id, snapshot); // I-88
            page.ColumnText = content => SteelColumn.TextOf(content);
            page.OpenFrameRequested += (id, snapshot) => OpenSteelFrameTemplate(session, id, snapshot);
            page.FrameText = content => SteelFrame.TextOf(content);
            page.SetOtherRequestWaiting(_inFlight != null);
            _templatesPages[session] = page;
            return page;
        }

        // ------------------------------------------------------------------ when it reads

        private void TemplatesPageShown()
        {
            var page = TemplatesPage;
            if (page != null && page.CanRead && _inFlight == null) ReadTemplates(page, quiet: false);
        }

        // The window follows the drawing of AutoCAD. The page reads by itself what it never read or what its own write changed; after any other
        // change of the drawing it says so and the user asks for the read (no order leaves the window without a gesture).
        private void PresentTemplates()
        {
            if (_templatesDoor == null) return;
            OnPropertyChanged(nameof(TemplatesPage));
            var page = TemplatesPage;
            if (page == null || _shortcutAsking || !page.NeedsRead || !page.CanRead || _inFlight != null) return;
            if (IsTemplatesPage) ReadTemplates(page, quiet: false);
            else if (HasNewRackWithoutTemplates(page.Session)) ReadTemplates(page, quiet: true);
        }

        // A new Selectivo, Dinámico or Push Back was never read from the drawing, so nothing brought it the templates.
        private bool HasNewRackWithoutTemplates(SessionId session)
            => !_templatesOfDrawing.ContainsKey(session)
               && (_selectiveDrafts.Any(p => p.Key.Session == session && p.Value.Editor.IsNewRack)
                   || _dynamicDrafts.Any(p => p.Key.Session == session && p.Value.Editor.IsNewRack)
                   || _pushBackDrafts.Any(p => p.Key.Session == session && p.Value.Editor.IsNewRack)
                   || (IsPickTowerPage && !PickTower.IsEditingTower)); // I-79 Lote 8

        // quiet: the refusal «Busy» is not the user's problem (the read follows an answer of the door, inside its command, or nobody asked for
        // it): the page keeps what it says and reads when the window presents the drawing again.
        private void ReadTemplates(TemplatesPageViewModel page, bool quiet)
        {
            Contained(() =>
            {
                if (_templatesDoor == null || page == null) return;
                if (!Panel.PresentedSession.HasValue || page.Session != Panel.PresentedSession.Value)
                {
                    if (!quiet) page.Say("Esta página es de otro dibujo: vuelve a ese dibujo para leerla.", true);
                    return;
                }

                if (_inFlight != null)
                {
                    if (!quiet) page.Say(DoorBusyText, true);
                    return;
                }

                // The request waits BEFORE it is handed over: AutoCAD may run the command, and answer, during the call (M-22).
                var id = ++_lastRequestId;
                _inFlight = new DoorRequest(id, false, page.Session, null, null, null, IsTemplates: true);
                page.BeginReading();
                RaiseWaiting();
                var result = AskTemplatesDoor(() => _templatesDoor.RequestTemplates(new TemplatesDoorRequest(id, page.Session)));
                if (result.IsStarted) return;
                if (_inFlight != null && _inFlight.Id == id) _inFlight = null;
                RaiseWaiting();
                page.EndReading(quiet && result.Status == RackCadClassicStatus.Busy ? null : RefusalText(result));
            });
        }

        private static RackCadClassicResult AskTemplatesDoor(Func<RackCadClassicResult> ask)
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

        private void OnTemplatesRead(TemplatesDoorRead read)
        {
            Contained(() =>
            {
                var request = _inFlight;
                if (read == null || request == null || request.IsWrite || !request.IsTemplates || read.RequestId != request.Id) return;
                _inFlight = null;
                RaiseWaiting();
                if (_templatesPages.TryGetValue(request.Session, out var page)) page.Load(read.Snapshot);
                if (read.Snapshot?.IsReadable == true)
                {
                    RememberTemplates(request.Session, read.Snapshot.Templates.Select(t => t.Template).ToList());
                    RememberSystemTemplates(request.Session, read.Snapshot.Systems.Select(t => t.Template).ToList());
                    SteelBeamTemplatesRead(request.Session, read.Snapshot); // I-88
                    SteelColumnTemplatesRead(request.Session, read.Snapshot);
                    SteelFrameTemplatesRead(request.Session, read.Snapshot);
                    RememberSteelTemplates(request.Session, read.Snapshot); // I-79 Lote 16
                }
                OnPropertyChanged(nameof(HeaderText));
            });
        }

        // ------------------------------------------------------------------ the write

        private void WriteTemplates(TemplatesPageViewModel page)
        {
            Contained(() =>
            {
                if (_templatesDoor == null || page == null) return;
                if (!Panel.PresentedSession.HasValue || page.Session != Panel.PresentedSession.Value)
                {
                    page.WriteNotSent("Esta página es de otro dibujo: vuelve a ese dibujo para escribirla.");
                    return;
                }

                if (_inFlight != null)
                {
                    page.WriteNotSent(DoorBusyText);
                    return;
                }

                var id = ++_lastRequestId;
                var write = page.BuildWrite(id);
                if (write == null) return;
                _inFlight = new DoorRequest(id, true, page.Session, null, null, null, IsTemplates: true);
                page.BeginWriting();
                RaiseWaiting();
                var result = AskTemplatesDoor(() => _templatesDoor.RequestTemplatesWrite(write));
                if (result.IsStarted) return;
                if (_inFlight != null && _inFlight.Id == id) _inFlight = null;
                RaiseWaiting();
                page.WriteNotSent(RefusalText(result));
            });
        }

        // The answer: written or not, the page reads the drawing again (a refusal may mean that the drawing is not what it showed). The clean
        // editors of the racks it redrew are marked «El dibujo cambió», as after a write of «Variables».
        private void OnTemplatesWritten(TemplatesDoorWritten written)
        {
            Contained(() =>
            {
                var request = _inFlight;
                if (written == null || request == null || !request.IsWrite || !request.IsTemplates || written.RequestId != request.Id) return;
                _inFlight = null;
                RaiseWaiting();
                if (!_templatesPages.TryGetValue(request.Session, out var page)) return;
                page.EndWriting(written);
                if (written.Written)
                {
                    var marked = (written.RedrawnRackIds ?? Array.Empty<string>())
                        .Select(rack => MarkRedrawn(request.Session, rack)).Where(name => name != null).ToList();
                    if (marked.Count > 0)
                    {
                        page.Say(page.Message + " El editor de " + string.Join(", ", marked)
                                 + " muestra lo que había antes: pulsa en él «Volver a leer del dibujo».", false);
                        RaiseDynamic();
                    }

                    RackList.RefreshStates();
                }

                OnPropertyChanged(nameof(HeaderText));
                ReadTemplates(page, quiet: true);
            });
        }

        // A rack that a write of «Plantillas» or of «Variables» redrew, whose editor, opened and not touched, shows what there was before: it
        // says so and offers to read it again. Its name; null when no editor of the window has it like that.
        private string MarkRedrawn(SessionId session, string rackId)
        {
            var key = (session, rackId);
            if (MarkRedrawnSelective(session, rackId)) return SelectiveNameOf(_selectiveDrafts[key]);
            if (_dynamicDrafts.TryGetValue(key, out var dynamic) && !dynamic.Editor.IsNewRack && !dynamic.Editor.IsDirty && !dynamic.Editor.IsWriting)
            {
                Mark(dynamic.Editor.DrawingChange, key, EditDynamicHere);
                return DynamicNameOf(dynamic.Editor);
            }

            if (_pushBackDrafts.TryGetValue(key, out var pushBack) && !pushBack.Editor.IsNewRack && !pushBack.Editor.IsDirty && !pushBack.Editor.IsWriting)
            {
                Mark(pushBack.Editor.DrawingChange, key, EditPushBackHere);
                return PushBackNameOf(pushBack);
            }

            if (_cantileverDrafts.TryGetValue(key, out var cantilever) && !cantilever.Editor.IsNewRack && !cantilever.Editor.IsDirty && !cantilever.Editor.IsWriting)
            {
                Mark(cantilever.Editor.DrawingChange, key, EditCantileverHere); // I-74 Lote 20: only a write of «Variables» redraws one
                return CantileverNameOf(cantilever);
            }

            if (_camaDrafts.TryGetValue(key, out var cama) && !cama.Editor.IsNewRack && !cama.Editor.IsDirty && !cama.Editor.IsWriting)
            {
                Mark(cama.Editor.DrawingChange, key, EditCamaHere); // Lote 20 too
                return CamaNameOf(cama);
            }

            if (_cabeceraDrafts.TryGetValue(key, out var cabecera) && !cabecera.Editor.IsNewRack && !cabecera.Editor.IsDirty && !cabecera.Editor.IsWriting)
            {
                Mark(cabecera.Editor.DrawingChange, key, EditCabeceraHere);
                return CabeceraNameOf(cabecera);
            }

            if (IsTowerOpened(session, rackId) && !PickTower.IsDirty && !PickTower.IsWaiting)
            {
                MarkTowerChanged(); // I-79 Lote 8
                return TowerName;
            }

            return null;
        }

        // ------------------------------------------------------------------ the templates of the editors of a rack

        private void RememberTemplates(SessionId session, IReadOnlyList<DrawingCabeceraTemplate> templates)
        {
            if (templates == null) return;
            _templatesOfDrawing[session] = templates;
            foreach (var pair in _selectiveDrafts.Where(p => p.Key.Session == session)) pair.Value.Editor.SetDrawingTemplates(templates);
            foreach (var pair in _dynamicDrafts.Where(p => p.Key.Session == session)) pair.Value.Editor.SetDrawingTemplates(templates);
            foreach (var pair in _pushBackDrafts.Where(p => p.Key.Session == session)) pair.Value.Editor.SetDrawingTemplates(templates);
            if (TowerIsOf(session)) GiveTowerTemplates(); // I-79 Lote 8
        }

        private void RememberSystemTemplates(SessionId session, IReadOnlyList<DrawingSystemTemplate> templates)
        {
            if (templates == null) return;
            _systemsOfDrawing[session] = templates;
            foreach (var pair in _selectiveDrafts.Where(p => p.Key.Session == session)) pair.Value.Editor.SetDrawingSystemTemplates(templates);
        }

        // I-74 Lote 21: a write of «Variables» gives other numbers to the templates that follow them, so the editors take the ones of the read that
        // comes after it. The ones this window knows and the register does not have (a rack brought them) stay.
        private void EditorsTakeTemplates(SessionId session, DrawingTemplatesRegister register)
        {
            if (_templatesDoor == null || register is not { IsReadable: true }) return;
            if (_templatesOfDrawing.TryGetValue(session, out var known) && known.Any(template => DrawingCabeceraTemplates.Find(register.Cabeceras, template.Id) is { } now && !DrawingCabeceraTemplates.SameVersion(template, now)))
                RememberTemplates(session, known.Select(template => DrawingCabeceraTemplates.Find(register.Cabeceras, template.Id) ?? template).ToList());
            if (_systemsOfDrawing.TryGetValue(session, out var systems) && systems.Any(template => SelectiveSystemTemplates.Find(register.Systems, template.Id) is { } now && !SelectiveSystemTemplates.SameVersion(template, now)))
                RememberSystemTemplates(session, systems.Select(template => SelectiveSystemTemplates.Find(register.Systems, template.Id) ?? template).ToList());
        }

        // What every Dinámico editor of the window gets: the templates known of its drawing (one for all its cabeceras).
        private void WireTemplates(SessionId session, DynamicEditorViewModel editor)
        {
            if (_templatesDoor != null && _templatesOfDrawing.TryGetValue(session, out var templates)) editor.SetDrawingTemplates(templates);
        }

        // What every Push Back editor of the window gets: the templates known of its drawing (one for all its cabeceras).
        private void WireTemplates(SessionId session, PushBackEditorViewModel editor)
        {
            if (_templatesDoor != null && _templatesOfDrawing.TryGetValue(session, out var templates)) editor.SetDrawingTemplates(templates);
        }

        // What every Selectivo editor of the window gets: the templates known of its drawing, and «Ver plantilla».
        private void WireTemplates(SessionId session, SelectiveEditorViewModel editor)
        {
            if (_templatesDoor == null) return;
            editor.TemplateRequested += id => Contained(() => ShowTemplate(session, id));
            if (_templatesOfDrawing.TryGetValue(session, out var templates)) editor.SetDrawingTemplates(templates);
            if (_systemsOfDrawing.TryGetValue(session, out var systems)) editor.SetDrawingSystemTemplates(systems);
        }

        // «Nuevo» has a Selectivo, a Dinámico or a Push Back and the window never knew the templates of the drawing: it asks for them without
        // a word.
        private void NeedTemplates(SessionId session)
        {
            if (_templatesDoor != null && !_templatesOfDrawing.ContainsKey(session) && _inFlight == null && !_shortcutAsking)
                ReadTemplates(TemplatesPageFor(session), quiet: true);
        }

        private void ShowTemplate(SessionId session, string id)
        {
            if (Panel.PresentedSession != session) return;
            TemplatesPage?.Show(id);
            ShowPage(RackCadWindowPage.Plantillas);
        }

        // A Selectivo was written: the templates made in it are of the drawing now, and the other racks can choose them.
        private void SelectiveTemplatesWritten(SessionId session, SelectiveEditorViewModel editor)
        {
            if (_templatesDoor == null) return;
            var known = _templatesOfDrawing.TryGetValue(session, out var templates) ? templates : Array.Empty<DrawingCabeceraTemplate>();
            var added = editor.RackTemplates.Where(t => DrawingCabeceraTemplates.Find(known, t.Id) == null).ToList();
            if (added.Count > 0) RememberTemplates(session, known.Concat(added).ToList());
            var knownSystems = _systemsOfDrawing.TryGetValue(session, out var systems) ? systems : Array.Empty<DrawingSystemTemplate>();
            var addedSystems = editor.RackSystemTemplates.Where(t => SelectiveSystemTemplates.Find(knownSystems, t.Id) == null).Select(SelectiveSystemTemplates.CopyOf).ToList();
            if (addedSystems.Count > 0) RememberSystemTemplates(session, knownSystems.Concat(addedSystems).ToList());
        }

        // A Dinámico or a Push Back was written: the template it uses is of the drawing now (the plugin adopted it), and the other racks can
        // choose it.
        private void RackTemplateWritten(SessionId session, DrawingCabeceraTemplate template)
        {
            if (_templatesDoor == null || !DrawingCabeceraTemplates.IsUsable(template)) return;
            var known = _templatesOfDrawing.TryGetValue(session, out var templates) ? templates : Array.Empty<DrawingCabeceraTemplate>();
            if (DrawingCabeceraTemplates.Find(known, template.Id) == null) RememberTemplates(session, known.Append(DrawingCabeceraTemplates.CopyOf(template)).ToList());
        }

        // ------------------------------------------------------------------ the hooks of the window

        private void TemplatesDrawingChanged(SessionId session)
        {
            if (_templatesPages.TryGetValue(session, out var page)) page.DrawingChanged();
        }

        private void RefreshTemplatesConflicts()
        {
            foreach (var page in _templatesPages.Values) page.RefreshConflicts();
        }

        private void RaiseTemplatesWaiting()
        {
            foreach (var page in _templatesPages.Values)
                page.SetOtherRequestWaiting(_inFlight != null && !(_inFlight.IsTemplates && _inFlight.Session == page.Session));
        }

        private IEnumerable<string> UnwrittenTemplatesNames(SessionId session)
            => _templatesPages.TryGetValue(session, out var page) && (page.IsDirty || page.IsWriting) ? new[] { TemplatesName } : Array.Empty<string>();

        private void PruneTemplates(IWorkspaceBrowserSummaryPort port)
        {
            foreach (var session in _templatesOfDrawing.Keys.Where(s => !IsAlive(port, s)).ToList()) _templatesOfDrawing.Remove(session);
            foreach (var session in _systemsOfDrawing.Keys.Where(s => !IsAlive(port, s)).ToList()) _systemsOfDrawing.Remove(session);
            foreach (var session in _steelOfDrawing.Keys.Where(s => !IsAlive(port, s)).ToList()) _steelOfDrawing.Remove(session); // I-79 Lote 16
            var dead = _templatesPages.Where(p => !IsAlive(port, p.Key)).ToList();
            if (dead.Count == 0) return;
            if (dead.Any(p => p.Value.IsDirty || p.Value.IsWriting)) LostOnPrune("«" + TemplatesName + "»");
            foreach (var pair in dead) _templatesPages.Remove(pair.Key);
            OnPropertyChanged(nameof(TemplatesPage));
        }

        private void StopWaitingTemplates(DoorRequest request)
        {
            if (!_templatesPages.TryGetValue(request.Session, out var page)) return;
            if (request.IsWrite) page.WriteNotSent("Se dejó de esperar a AutoCAD: si la orden llega a correr, no escribirá nada. Los cambios siguen en la página.");
            else page.EndReading("Se dejó de esperar la lectura: si la orden llega a correr, no mostrará nada.");
        }

        private void TemplatesWriteTaken(DoorRequest request)
        {
            if (_templatesPages.TryGetValue(request.Session, out var page)) page.WriteTaken();
        }
    }
}
