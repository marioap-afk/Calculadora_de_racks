#nullable enable
using System;
using System.Collections.Generic;
using System.Linq;
using RackCad.Application.Catalogs;
using RackCad.Application.CustomProperties;
using RackCad.Application.Persistence;
using RackCad.Application.ProjectVariables;
using RackCad.Application.VentanaRackCad;
using RackCad.Application.Workspace;
using RackCad.Domain.Systems.Selective;
using RackCad.Domain.Systems.Shared;
using RackCad.UI.VentanaRackCad;
using RackCad.UI.Workspace;
using Xunit;
using static RackCad.UI.Tests.SelectiveWindowFixtures;

namespace RackCad.UI.Tests
{
    /// <summary>
    /// The window with a door that has Variables, for the drafts of a Selectivo that wait for their read (I-74 Lote 03, Proposal V3 §4.2).
    /// The door hands nothing over by itself: every read waits until the test answers it.
    /// </summary>
    internal sealed class DraftRig
    {
        public static readonly SessionId Session = new(7);

        /// <param name="catalog">The products the window loads; the ones of the tests when none is given.</param>
        /// <param name="library">The folder of the library («Guardar en biblioteca…»); none when it is not given.</param>
        public DraftRig(Func<RackCatalog>? catalog = null, string? library = null)
        {
            Host = new WorkspacePortDouble { Snapshot = WorkspacePanelFixtures.Ready(session: 7) };
            Summary = new WorkspaceBrowserSummaryPortDouble
            {
                ListResponder = (_, _) => BrowserRackList.Ready(new[]
                {
                    new BrowserRackListEntry("SEL-1", "Selectivo A", "selective", new[] { "frontal" }),
                    new BrowserRackListEntry("DIN-1", "DIN 1", "dynamic", new[] { "lateral" }),
                    new BrowserRackListEntry("PB-1", "PB 1", "pushback", new[] { "lateral" }),
                    new BrowserRackListEntry("CAN-1", "CAN 1", RackEmbedDocument.KindCantilever, new[] { "lateral" }),
                    new BrowserRackListEntry("CAMA-1", "CAMA 1", RackEmbedDocument.KindCama, new[] { "lateral" }),
                    new BrowserRackListEntry("CAB-1", "CAB 1", RackEmbedDocument.KindCabecera, new[] { "lateral" }),
                }),
            };
            var panel = new WorkspacePanelViewModel(Host, _ => { }, new WorkspaceNavigationPortDouble(), Summary, Pilot);
            Window = new RackCadWindowViewModel(panel, null, library == null ? null : new LibraryFolder(library), Door, catalog ?? UiSupport.LoadCatalogSafe);
            Window.Refresh();
        }

        public WorkspacePortDouble Host { get; }

        public DraftDoor Door { get; } = new();

        public WorkspaceBrowserSummaryPortDouble Summary { get; }

        public WorkspacePilotEditPortDouble Pilot { get; } = new();

        public RackCadWindowViewModel Window { get; }

        public void Present(long session)
        {
            Host.Snapshot = WorkspacePanelFixtures.Ready(session: session);
            Window.Refresh();
        }

        /// <summary>The Selectivo that «Nuevo» shows.</summary>
        public SelectiveEditorViewModel Active()
        {
            Assert.True(Window.NewSelectiveEditor != null, "«Nuevo» no muestra un Selectivo. " + Window.ActionMessage);
            return Window.NewSelectiveEditor!;
        }

        /// <summary>«Selectivo en esta ventana», with that register («Holgura estándar», A = 3 and B = 4 when none is given).</summary>
        public SelectiveEditorViewModel New(ProjectVariablesReadResult? register = null)
        {
            Window.StartNewSelective();
            Door.AnswerTheRead(register ?? Holguras());
            return Active();
        }

        /// <summary>«Editar aquí» of SEL-1, answered with what RACKSELECTIVOABRIR gives for that document.</summary>
        public SelectiveEditorViewModel Edit(string authoredJson, ProjectVariablesReadResult register, SelectiveLinkedContext context)
        {
            Window.OpenRack(RackId);
            Window.EditSelectiveHere();
            Door.AnswerTheOpening(RackDoorRules.AnswerForSelectiveOpen(Door.Openings.Last().RequestId, RackId, RackEmbedDocument.KindSelective, authoredJson, register, context));
            Assert.True(Window.ActiveSelectiveEditor != null, "La ventana no muestra el rack del dibujo. " + Window.ActionMessage);
            return Window.ActiveSelectiveEditor!;
        }

        /// <summary>
        /// A design of the library as a draft, answered with that register («Holgura estándar», A = 3 and B = 4 when none is given): it waits for
        /// the variables as a new rack does (I-74 Lote 05, ADR-0057 §5).
        /// </summary>
        public SelectiveEditorViewModel Template(SelectivePalletDesign? design = null, string? name = null, ProjectVariablesReadResult? register = null)
            => Template(SelectivePalletDesignDocument.From(design ?? Structure(), null, name), register);

        /// <summary>That document of the library as a draft, answered with that register.</summary>
        public SelectiveEditorViewModel Template(SelectivePalletDesignDocument document, ProjectVariablesReadResult? register = null)
        {
            var reads = Door.Reads.Count;
            var opening = Window.OpenAsNewDraft(RackCadDraftSeed.FromProject(RackProject.ForSelectiveRack(document), "de la biblioteca"));
            Assert.True(opening.IsWaiting, "La plantilla no esperó las variables. " + opening.Reason);
            Assert.Equal(reads + 1, Door.Reads.Count);
            Door.AnswerTheRead(register ?? Holguras());
            return Active();
        }

        /// <summary>«Duplicar» of that draft, answered with that register.</summary>
        public SelectiveEditorViewModel Duplicate(RackCadDraftItem item, ProjectVariablesReadResult? register = null)
        {
            var before = Window.Drafts.Count;
            Window.DuplicateDraft(item);
            Door.AnswerTheRead(register ?? Holguras());
            Assert.True(Window.Drafts.Count == before + 1, "No nació la copia. " + Window.ActionMessage);
            return Active();
        }

        /// <summary>«Volver a abrir» of that draft, answered with that register.</summary>
        public void Reopen(RackCadDraftItem item, ProjectVariablesReadResult? register = null)
        {
            var reads = Door.Reads.Count;
            Window.ReopenDraft(item);
            Assert.True(Door.Reads.Count == reads + 1, "«Volver a abrir» no pidió las variables. " + Window.ActionMessage);
            Door.AnswerTheRead(register ?? Holguras());
        }

        /// <summary>The page «Variables» of the drawing, read, with its first variable changed to <paramref name="value"/>.</summary>
        public VariablesPageViewModel ChangeAVariable(string value)
        {
            Window.ShowPage(RackCadWindowPage.Variables);
            Door.AnswerTheRead(Holguras());
            var page = Window.VariablesPage!;
            Assert.True(page.IsLoaded, page.Message);
            page.InspectorDefinition = value;
            page.CommitInspectorDefinition();
            Assert.True(page.IsDirty);
            return page;
        }

        /// <summary>Writes a row in the tab «Propiedades» of the draft.</summary>
        public static void AddProperty(SelectiveEditorViewModel editor, string name, string value)
        {
            editor.PropertiesTab.AddProperty();
            var row = editor.PropertiesTab.Properties.Last();
            row.Name = name;
            row.Value = value;
            editor.PropertiesTab.CommitProperties();
        }

        public static (string Name, string Value)[] Rows(SelectiveEditorViewModel editor)
            => editor.PropertiesTab.Properties.Select(row => (row.Name, row.Value)).ToArray();
    }

    /// <summary>The settings of a window whose library is that folder (I-74 Lote 05: the templates are saved and opened again).</summary>
    internal sealed class LibraryFolder : IRackCadSettingsAccess
    {
        public LibraryFolder(string folder) => DesignLibraryPath = folder;

        public string BlockLibraryPath => string.Empty;

        public bool BlockLibraryOverridden => false;

        public bool BlockLibraryExists => false;

        public string DesignLibraryPath { get; }

        public void SetBlockLibraryPath(string? path)
        {
        }
    }

    internal sealed class DraftDoor : IRackCadSelectiveDoorPort, IRackCadVariablesDoorPort, IRackCadUpdateAllDoorPort, IRackCadPushBackDoorPort,
        IRackCadCamaDoorPort, IRackCadCantileverDoorPort, IRackCadCabeceraDoorPort, IRackCadShortcutPort, IRackCadRenamePort
    {
        public event Action<RackCadRenameAsk>? UnwrittenAsked;

        public event Action<RackCadRenamed>? RacksRenamed;

        /// <summary>RACKRENOMBRAR asks which racks have work without writing (I-81).</summary>
        public void AskUnwritten(RackCadRenameAsk ask) => UnwrittenAsked?.Invoke(ask);

        /// <summary>RACKRENOMBRAR wrote those names.</summary>
        public void SayRenamed(RackCadRenamed renamed) => RacksRenamed?.Invoke(renamed);

        public event Action<RackCadShortcutAsk>? ShortcutAsked;

        public event Action<RackCadShortcutAsk>? ShortcutDone;

        /// <summary>An order typed in AutoCAD: it asks the window, its reads are answered by the test, and it says it ended.</summary>
        public void Ask(RackCadShortcutAsk ask) => ShortcutAsked?.Invoke(ask);

        public void Done(RackCadShortcutAsk ask) => ShortcutDone?.Invoke(ask);

        private int _answered;

        public List<VariablesDoorRequest> Reads { get; } = new();

        public List<RackDoorRequest> Openings { get; } = new();

        public List<SelectiveDoorWrite> Writes { get; } = new();

        public List<VariablesDoorWrite> VariablesWrites { get; } = new();

        public List<UpdateAllWrite> UpdateAlls { get; } = new();

        public List<long> Abandoned { get; } = new();

        /// <summary>What the door says when the window asks for the variables.</summary>
        public RackCadClassicResult ReadResult { get; set; } = RackCadClassicResult.Started();

        /// <summary>AutoCAD runs the command, and answers with this register, before the call returns.</summary>
        public ProjectVariablesReadResult? DuringTheCall { get; set; }

        public event Action<RackDesignRead>? DesignRead;

        /// <summary>What the window asked of a Dinámico: its reads and its writes (I-74 Lote 15).</summary>
        public List<RackDoorRequest> DynamicOpenings { get; } = new();

        public List<RackDoorWrite> DynamicWrites { get; } = new();

        /// <summary>What the window asked of a Push Back: its reads and its writes (I-74 Lote 17).</summary>
        public List<RackDoorRequest> PushBackOpenings { get; } = new();

        public List<PushBackDoorWrite> PushBackWrites { get; } = new();

        public event Action<RackDesignRead>? PushBackRead;

        public RackCadClassicResult RequestPushBackDesign(RackDoorRequest request)
        {
            PushBackOpenings.Add(request);
            return RackCadClassicResult.Started();
        }

        public RackCadClassicResult RequestPushBackUpdate(PushBackDoorWrite write)
        {
            PushBackWrites.Add(write);
            return RackCadClassicResult.Started();
        }

        /// <summary>RACKPUSHBACKABRIR: the design of the drawing, and its variables.</summary>
        public void AnswerThePushBackOpening(string json, ProjectVariablesReadResult register, string name = "PB 1")
        {
            var request = PushBackOpenings.Last();
            PushBackRead?.Invoke(new RackDesignRead(request.RequestId, request.RackId, true, RackEmbedDocument.KindPushBack, name, json, null) { Variables = register });
        }

        public void AnswerThePushBackWrite(bool written, string message, bool stale = false)
            => DesignWritten?.Invoke(new RackDesignWritten(PushBackWrites.Last().RequestId, PushBackWrites.Last().RackId, written, message, StaleDraft: stale));

        /// <summary>What the window asked of a Cantilever: its reads and its writes (I-74 Lote 20).</summary>
        public List<RackDoorRequest> CantileverOpenings { get; } = new();

        public List<CantileverDoorWrite> CantileverWrites { get; } = new();

        public event Action<CantileverDesignRead>? CantileverRead;

        public RackCadClassicResult RequestCantileverDesign(RackDoorRequest request)
        {
            CantileverOpenings.Add(request);
            return RackCadClassicResult.Started();
        }

        public RackCadClassicResult RequestCantileverUpdate(CantileverDoorWrite write)
        {
            CantileverWrites.Add(write);
            return RackCadClassicResult.Started();
        }

        /// <summary>RACKCANTILEVERABRIR: the design of the drawing, and its variables.</summary>
        public void AnswerTheCantileverOpening(string json, ProjectVariablesReadResult register, string name = "CAN 1")
        {
            var request = CantileverOpenings.Last();
            CantileverRead?.Invoke(CantileverDoorRules.AnswerForOpen(request.RequestId, request.RackId, RackEmbedDocument.KindCantilever, name, json) with { Variables = register });
        }

        public void AnswerTheCantileverWrite(bool written, string message, bool stale = false)
            => DesignWritten?.Invoke(new RackDesignWritten(CantileverWrites.Last().RequestId, CantileverWrites.Last().RackId, written, message, StaleDraft: stale));

        /// <summary>What the window asked of a loose cama: its reads and its writes (I-74 Lote 20).</summary>
        public List<RackDoorRequest> CamaOpenings { get; } = new();

        public List<CamaDoorWrite> CamaWrites { get; } = new();

        public event Action<CamaDesignRead>? CamaRead;

        public RackCadClassicResult RequestCamaDesign(RackDoorRequest request)
        {
            CamaOpenings.Add(request);
            return RackCadClassicResult.Started();
        }

        public RackCadClassicResult RequestCamaWrite(CamaDoorWrite write)
        {
            CamaWrites.Add(write);
            return RackCadClassicResult.Started();
        }

        /// <summary>RACKCAMAABRIR: the design of the drawing, and its variables.</summary>
        public void AnswerTheCamaOpening(string json, ProjectVariablesReadResult register, string name = "CAMA 1")
        {
            var request = CamaOpenings.Last();
            CamaRead?.Invoke(CamaDoorRules.AnswerForOpen(request.RequestId, request.RackId, RackEmbedDocument.KindCama, name, null, -1, json) with { Variables = register });
        }

        public void AnswerTheCamaWrite(bool written, string message, bool stale = false)
            => DesignWritten?.Invoke(new RackDesignWritten(CamaWrites.Last().RequestId, CamaWrites.Last().RackId, written, message, StaleDraft: stale));

        /// <summary>What the window asked of a loose cabecera: its reads and its writes (I-74 Lote 20).</summary>
        public List<RackDoorRequest> CabeceraOpenings { get; } = new();

        public List<CabeceraDoorWrite> CabeceraWrites { get; } = new();

        public event Action<CabeceraDesignRead>? CabeceraRead;

        public RackCadClassicResult RequestCabeceraDesign(RackDoorRequest request)
        {
            CabeceraOpenings.Add(request);
            return RackCadClassicResult.Started();
        }

        public RackCadClassicResult RequestCabeceraUpdate(CabeceraDoorWrite write)
        {
            CabeceraWrites.Add(write);
            return RackCadClassicResult.Started();
        }

        /// <summary>RACKCABECERAABRIR: the design of the drawing, and its variables.</summary>
        public void AnswerTheCabeceraOpening(string json, ProjectVariablesReadResult register, string name = "CAB 1")
        {
            var request = CabeceraOpenings.Last();
            CabeceraRead?.Invoke(CabeceraDoorRules.AnswerForOpen(request.RequestId, request.RackId, RackEmbedDocument.KindCabecera, name, json) with { Variables = register });
        }

        public void AnswerTheCabeceraWrite(bool written, string message, bool stale = false)
            => DesignWritten?.Invoke(new RackDesignWritten(CabeceraWrites.Last().RequestId, CabeceraWrites.Last().RackId, written, message, StaleDraft: stale));

        /// <summary>RACKDINAMICOABRIR: the design of the drawing, and its variables.</summary>
        public void AnswerTheDynamicOpening(string json, ProjectVariablesReadResult register, string name = "DIN 1")
        {
            var request = DynamicOpenings.Last();
            DesignRead?.Invoke(new RackDesignRead(request.RequestId, request.RackId, true, "dynamic", name, json, null) { Variables = register });
        }

        public void AnswerTheDynamicWrite(bool written, string message, bool stale = false)
            => DesignWritten?.Invoke(new RackDesignWritten(DynamicWrites.Last().RequestId, DynamicWrites.Last().RackId, written, message, StaleDraft: stale));

        public event Action<RackDesignWritten>? DesignWritten;

        public event Action<long>? RequestStarted { add { } remove { } }

        public event Action<SelectiveDesignRead>? SelectiveRead;

        public event Action<VariablesDoorRead>? VariablesRead;

        public event Action<VariablesDoorWritten>? VariablesWritten;

        public event Action<UpdateAllWritten>? UpdateAllWritten;

        public RackCadClassicResult RequestDesign(RackDoorRequest request)
        {
            DynamicOpenings.Add(request);
            return RackCadClassicResult.Started();
        }

        public RackCadClassicResult RequestDynamicUpdate(RackDoorWrite write)
        {
            DynamicWrites.Add(write);
            return RackCadClassicResult.Started();
        }

        public RackCadClassicResult RequestSelectiveDesign(RackDoorRequest request)
        {
            Openings.Add(request);
            return RackCadClassicResult.Started();
        }

        public RackCadClassicResult RequestSelectiveUpdate(SelectiveDoorWrite write)
        {
            Writes.Add(write);
            return RackCadClassicResult.Started();
        }

        public RackCadClassicResult RequestVariables(VariablesDoorRequest request)
        {
            Reads.Add(request);
            if (DuringTheCall != null) AnswerTheRead(DuringTheCall);
            return ReadResult;
        }

        public RackCadClassicResult RequestVariablesUpdate(VariablesDoorWrite write)
        {
            VariablesWrites.Add(write);
            return RackCadClassicResult.Started();
        }

        public RackCadClassicResult RequestUpdateAll(UpdateAllWrite write)
        {
            UpdateAlls.Add(write);
            return RackCadClassicResult.Started();
        }

        public void Abandon(long requestId) => Abandoned.Add(requestId);

        /// <summary>Answers the last read of the variables with that register; nothing when it was answered already, or none was asked.</summary>
        public void AnswerTheRead(ProjectVariablesReadResult register)
            => Answer(id => new VariablesDoorRead(id, true, register, Array.Empty<ProjectVariableScanEntry>(),
                new CustomPropertiesStore().Read(CustomPropertiesPayload.Absent()), null));

        /// <summary>The command of the read could not read the drawing.</summary>
        public void FailTheRead(string reason) => Answer(id => VariablesDoorRead.Refused(id, reason));

        private void Answer(Func<long, VariablesDoorRead> read)
        {
            if (_answered == Reads.Count) return;
            _answered = Reads.Count;
            VariablesRead?.Invoke(read(Reads.Last().RequestId));
        }

        public void AnswerWith(VariablesDoorRead read) => VariablesRead?.Invoke(read);

        public void AnswerTheOpening(SelectiveDesignRead read) => SelectiveRead?.Invoke(read);

        /// <summary>What a command answers to a write of a Selectivo, or to a write of «Variables».</summary>
        public void Respond(RackDesignWritten written) => DesignWritten?.Invoke(written);

        public void Respond(VariablesDoorWritten written) => VariablesWritten?.Invoke(written);

        /// <summary>AutoCAD did not insert the last new rack.</summary>
        public void RefuseTheInsertion(string reason, bool stale)
            => DesignWritten?.Invoke(new RackDesignWritten(Writes.Last().RequestId, Writes.Last().RackId, false, reason, StaleDraft: stale));

        /// <summary>The last new rack was placed, and a variable changed meanwhile: there is no confirmed read.</summary>
        public void PlaceWithAnOlderValue(string text)
            => DesignWritten?.Invoke(new RackDesignWritten(Writes.Last().RequestId, Writes.Last().RackId, true, text, "Selectivo 1", StaleDraft: true));

        /// <summary>The answer to a write of «Variables»: whether it changed the register, and the racks it redrew.</summary>
        public static VariablesDoorWritten WrittenOf(long requestId, bool register, params string[] racks)
            => VariablesDoorRules.AnswerForWrite(requestId, register, racks, racks.Length, !register, null) with { RegistryWritten = register };

        public void AnswerTheVariablesWrite(bool register, params string[] racks)
            => VariablesWritten?.Invoke(WrittenOf(VariablesWrites.Last().RequestId, register, racks));

        public void AnswerUpdateAll(bool register)
        {
            var sent = UpdateAlls.Last();
            var items = sent.Items.Select(item => new UpdateAllItemResult(item.System, item.RackId, item.Name, UpdateAllOutcome.Applied, null,
                VariablesWritten: WrittenOf(sent.RequestId, register))).ToList();
            UpdateAllWritten?.Invoke(new UpdateAllWritten(sent.RequestId, true, "Escrito.", items));
        }
    }
}
