#nullable enable
using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using RackCad.Application.Persistence;
using RackCad.Application.ProjectVariables;
using RackCad.Application.Systems.Selective;
using RackCad.Application.Systems.Shared;
using RackCad.Application.VentanaRackCad;
using RackCad.Application.Workspace;
using RackCad.Domain.Systems.Selective;
using RackCad.UI.VentanaRackCad;
using RackCad.UI.Workspace;
using Xunit;
using static RackCad.UI.Tests.SelectiveWindowFixtures;

namespace RackCad.UI.Tests
{
    /// <summary>
    /// I-74 Lote 02 (Proposal V3 §§2, 4.1, 4.2, 4.4): «Lo esencial › Holgura horizontal» and «Holgura vertical» of a Selectivo of the drawing
    /// are linkable fields, as «Peralte del poste» is since the Lote 01: the same <see cref="SelectiveLinkedFieldItem"/>, with the domain of
    /// each property (the holguras admit zero, the peralte does not) and the texts of the one table of labels. The literal field of a new
    /// rack keeps reading the number as today. Generic sample racks of <see cref="SelectiveWindowFixtures"/>, no data of a client.
    /// </summary>
    public class SelectiveHolguraLinkTests
    {
        /// <summary>A door that reads and writes a Selectivo; the reads carry the options of the register of the test and the entries of the holguras.</summary>
        private sealed class Door : IRackCadSelectiveDoorPort
        {
            public List<RackDoorRequest> SelectiveReads { get; } = new();

            public List<SelectiveDoorWrite> SelectiveWrites { get; } = new();

            public ProjectVariablesReadResult Register { get; set; } = Holguras();

            public SelectivePropertyValueDocument? Tolerance { get; set; }

            public SelectivePropertyValueDocument? Clearance { get; set; }

            public SelectiveDesignRead? LastRead { get; private set; }

            public SelectiveDesignRead? LastConfirmed { get; private set; }

            public event Action<RackDesignRead>? DesignRead { add { } remove { } }

            public event Action<RackDesignWritten>? DesignWritten;

            public event Action<long>? RequestStarted { add { } remove { } }

            public event Action<SelectiveDesignRead>? SelectiveRead;

            public RackCadClassicResult RequestDesign(RackDoorRequest request) => RackCadClassicResult.Started();

            public RackCadClassicResult RequestDynamicUpdate(RackDoorWrite write) => RackCadClassicResult.Started();

            public RackCadClassicResult RequestSelectiveDesign(RackDoorRequest request)
            {
                SelectiveReads.Add(request);
                return RackCadClassicResult.Started();
            }

            public RackCadClassicResult RequestSelectiveUpdate(SelectiveDoorWrite write)
            {
                SelectiveWrites.Add(write);
                return RackCadClassicResult.Started();
            }

            public void Abandon(long requestId)
            {
            }

            /// <summary>The drawing holds the holgura of that key linked by that entry.</summary>
            public void Link(string key, SelectivePropertyValueDocument entry)
            {
                if (key == ToleranceKey) Tolerance = entry;
                else if (key == ClearanceKey) Clearance = entry;
                else throw new ArgumentOutOfRangeException(nameof(key), key, null);
            }

            public void AnswerLastSelectiveRead(SelectivePalletDesign? design)
            {
                var request = SelectiveReads.Last();
                LastRead = Read(request.RequestId, request.RackId, design, register: Register, linkable: true, tolerance: Tolerance, clearance: Clearance);
                SelectiveRead?.Invoke(LastRead);
            }

            /// <summary>
            /// AutoCAD wrote the last write; it carries the confirmed read of what was sent over <paramref name="confirmedWith"/> (the register of
            /// the drawing then), unless the test says AutoCAD could not confirm it.
            /// </summary>
            public void AnswerLastSelectiveWrite(ProjectVariablesReadResult? confirmedWith = null, bool confirm = true)
            {
                var write = SelectiveWrites.Last();
                LastConfirmed = confirm ? SelectiveWindowFixtures.Confirmed(write, confirmedWith ?? Register, linkable: true) : null;
                DesignWritten?.Invoke(new RackDesignWritten(write.RequestId, write.RackId, true, confirm ? "Escrito." : "AutoCAD redibujó 1 vista del rack con el borrador.",
                    Confirmed: LastConfirmed));
            }
        }

        private sealed class Rig
        {
            public Rig()
            {
                var host = new WorkspacePortDouble { Snapshot = WorkspacePanelFixtures.Ready(session: 7) };
                var summary = new WorkspaceBrowserSummaryPortDouble
                {
                    ListResponder = (_, _) => BrowserRackList.Ready(new[] { new BrowserRackListEntry("SEL-1", "Selectivo A", "selective", new[] { "frontal" }) }),
                };
                var panel = new WorkspacePanelViewModel(host, _ => { }, new WorkspaceNavigationPortDouble(), summary, new WorkspacePilotEditPortDouble());
                Window = new RackCadWindowViewModel(panel, null, null, Door, UiSupport.LoadCatalogSafe);
                Window.Refresh();
            }

            public Door Door { get; } = new();

            public RackCadWindowViewModel Window { get; }

            public SelectiveEditorViewModel OpenEditor(SelectivePalletDesign? design = null)
            {
                Window.OpenRack("SEL-1");
                Window.EditSelectiveHere();
                Door.AnswerLastSelectiveRead(design);
                Assert.True(Window.ActiveSelectiveEditor != null, Window.ActionMessage);
                return Window.ActiveSelectiveEditor!;
            }

            public SelectiveEditorViewModel StartNew()
            {
                Window.StartNewSelective();
                Assert.True(Window.NewSelectiveEditor != null, Window.ActionMessage);
                return Window.NewSelectiveEditor!;
            }
        }

        private static string Number(double value) => value.ToString("0.###", CultureInfo.InvariantCulture);

        // ------------------------------------------------------------------ P-L02-06: the domain of each field

        /// <summary>«0» + Enter: a holgura takes it, to the document; the peralte refuses it with the text of today and the text stays live.</summary>
        [Theory]
        [InlineData(ToleranceKey)]
        [InlineData(ClearanceKey)]
        [InlineData(PeralteKey)]
        public void ZeroIsAdmittedInTheItemOfEachHolguraAndRefusedInThePeralteWithItsTextOfToday(string key)
        {
            var vm = Linkable(register: Holguras());
            var item = LinkableItem(vm, key);
            var committed = ValueOf(vm, key);
            var before = Json(vm.Draft.Design);

            item.Type("0");
            var admitted = item.CommitByEnter();

            if (key == PeralteKey)
            {
                Assert.False(admitted);
                Assert.Equal("El peralte de poste debe ser un número mayor que cero.", item.Error);
                Assert.Equal(SelectiveDraftEditor.InvalidAllPostsPeralteText, item.Error);
                Assert.Equal("0", item.Text);
                Assert.True(item.IsPending);
                Assert.Equal(before, Json(vm.Draft.Design));
                Assert.Equal(LinkedPropertyEditState.Literal(committed), LinkedState(vm, key));
                return;
            }

            Assert.True(admitted, item.Error);
            Assert.Equal(string.Empty, item.Error);
            Assert.False(item.IsPending);
            Assert.Equal(0.0, ValueOf(vm, key));
            Assert.Equal(LinkedPropertyEditState.Literal(0.0), LinkedState(vm, key));
            Assert.Equal(0.0, ValueOf(vm.Draft.SnapshotForWrite()!.Design, key));

            // The document the drawing would hold after the write, read again: 0.
            Assert.Equal(0.0, ValueOf(SelectiveWindowFixtures.Confirmed(vm, Holguras(), linkable: true).EffectiveDesign()!, key));
        }

        [Theory]
        [InlineData(ToleranceKey)]
        [InlineData(ClearanceKey)]
        public void ANegativeValueIsRefusedInTheItemOfEachHolguraWithTheTextOfItsDomain(string key)
        {
            var vm = Linkable(register: Holguras());
            var item = HolguraItem(vm, key);
            var committed = ValueOf(vm, key);
            var before = Json(vm.Draft.Design);

            item.Type("-1");

            Assert.False(item.CommitByEnter());
            Assert.Equal(TitleOf(key) + ": debe ser un número mayor o igual que cero.", item.Error);
            Assert.Equal("-1", item.Text);
            Assert.True(item.IsPending);
            Assert.Equal(before, Json(vm.Draft.Design));
            Assert.Equal(LinkedPropertyEditState.Literal(committed), LinkedState(vm, key));
        }

        /// <summary>A formula that gives a value out of the domain of the field (A = 3 in: «=A - 5» gives −2 in), in the words of its title.</summary>
        [Theory]
        [InlineData(ToleranceKey, "La fórmula no da una holgura horizontal válida: debe ser un número mayor o igual que cero.")]
        [InlineData(ClearanceKey, "La fórmula no da una holgura vertical válida: debe ser un número mayor o igual que cero.")]
        [InlineData(PeralteKey, "La fórmula no da un peralte válido: debe ser un número mayor que cero.")] // (control) the text of today
        public void AFormulaOutOfTheDomainSaysItWithTheTitleOfTheField(string key, string expected)
        {
            var vm = Linkable(register: Holguras());
            var item = LinkableItem(vm, key);
            var before = Json(vm.Draft.Design);

            item.Type("=A - 5");

            Assert.False(item.CommitByEnter());
            Assert.Equal(expected, item.Error);
            Assert.True(item.IsPending);
            Assert.Equal(before, Json(vm.Draft.Design));
            Assert.Equal(LinkedPropertySourceKind.Literal, LinkedState(vm, key).Source.Kind);
        }

        /// <summary>D-14 (decision of the session before the RED): «Rack.…» names the field it was typed in.</summary>
        [Theory]
        [InlineData(ToleranceKey, "la holgura horizontal")]
        [InlineData(ClearanceKey, "la holgura vertical")]
        [InlineData(PeralteKey, "el peralte del poste")] // (control) the text of today
        public void ARackReferenceInTheItemOfAHolguraIsRefusedNamingTheHolgura(string key, string withArticle)
        {
            var vm = Linkable(register: Holguras());
            var item = LinkableItem(vm, key);
            var committed = ValueOf(vm, key);
            var before = Json(vm.Draft.Design);

            item.Type("=Rack.Frentes");

            Assert.False(item.CommitByEnter());
            Assert.Equal("Las referencias «Rack.…» no se admiten: " + withArticle + " solo se vincula a variables de proyecto.", item.Error);
            Assert.True(item.IsPending);
            Assert.Equal(before, Json(vm.Draft.Design));
            Assert.Equal(LinkedPropertyEditState.Literal(committed), LinkedState(vm, key));
        }

        /// <summary>
        /// AR-L02-21: a variable of the list out of the domain of a holgura («Histórica», −1 in the register, which admits any finite value) is
        /// offered and refused by the session before the admission; the field says the reason of that choice, with the name and the value of
        /// the variable, also right after an Enter refused for another reason: never what a previous gesture left. Nothing changes.
        /// </summary>
        [Theory]
        [InlineData(ToleranceKey, "")] // (control) nothing typed before: the reason of the session
        [InlineData(ClearanceKey, "")] // (control)
        [InlineData(ToleranceKey, "=Hist")] // an Enter refused: a name that does not exist
        [InlineData(ClearanceKey, "=Hist")]
        [InlineData(ToleranceKey, "=Rack.Frentes")] // an Enter refused: a reference of the rack
        [InlineData(ClearanceKey, "=Rack.Frentes")]
        [InlineData(ToleranceKey, "2,5")] // an Enter refused: a comma
        [InlineData(ClearanceKey, "2,5")]
        public void AVariableOfTheListOutOfTheDomainOfAHolguraIsRefusedWithTheReasonOfThatChoiceEvenAfterARefusedEnter(string key, string before)
        {
            const string reason = "La variable «Histórica» vale -1: el valor de esta propiedad debe ser un número mayor o igual que cero.";
            var vm = Linkable(register: Holguras(historic: -1.0));
            var item = HolguraItem(vm, key);
            var committed = ValueOf(vm, key);
            var design = Json(vm.Draft.Design);
            Assert.Contains(item.Options, option => option.VariableId.Equals(VariableId.Parse(VarHistoric)));
            if (before.Length > 0)
            {
                item.Type(before);
                Assert.False(item.CommitByEnter());
                Assert.NotEqual(reason, item.Error);
            }

            Assert.False(item.Select(VariableId.Parse(VarHistoric)));

            Assert.Equal(reason, item.Error);
            Assert.Equal(LinkedPropertyEditState.Literal(committed), LinkedState(vm, key));
            Assert.Equal(committed, ValueOf(vm, key));
            Assert.Equal(design, Json(vm.Draft.Design));
            Assert.Equal(before.Length > 0 ? before : Number(committed), item.Text);
            Assert.Equal(before.Length > 0, item.IsPending);
        }

        /// <summary>
        /// AR-L02-21: a choice of the list that the admission refuses (A = 3 in leaves the «medio frente» of F2 with no room) says the reason of
        /// the guard, also right after an Enter refused for another reason. Nothing changes.
        /// </summary>
        [Theory]
        [InlineData("")] // (control) nothing typed before
        [InlineData("=A +")] // an Enter refused: a formula that does not parse
        [InlineData("2,5")] // an Enter refused: a comma
        public void AChoiceOfTheToleranceThatTheGuardRefusesSaysTheReasonOfTheGuardEvenAfterARefusedEnter(string before)
        {
            const string refused = "No se aplicó la holgura horizontal de 3 in: el medio frente de F2 dejaría de caber, porque el largo del larguero depende de "
                                   + "la holgura horizontal.";
            var vm = Linkable(SplitSecondFront(rest: 0.6), Holguras());
            var item = HolguraItem(vm, ToleranceKey);
            var design = Json(vm.Draft.Design);
            if (before.Length > 0)
            {
                item.Type(before);
                Assert.False(item.CommitByEnter());
                Assert.DoesNotContain("No se aplicó", item.Error);
            }

            Assert.False(item.Select(VariableId.Parse(VarA)));

            Assert.StartsWith(refused, item.Error);
            Assert.Equal(LinkedPropertyEditState.Literal(4.0), LinkedState(vm, ToleranceKey));
            Assert.Equal(design, Json(vm.Draft.Design));
        }

        // ------------------------------------------------------------------ AR-L02-25: what telling a refusal costs

        /// <summary>
        /// AR-L02-25: telling why the field refused a gesture opens no session and asks nothing of the other variables of the list. With 2000
        /// lengths of the register at -1 in (out of the domain of the holgura, which admits zero), a refused Enter, a refusal of the admission, a
        /// direct choice out of the domain and every refusal by the domain the control forwards (its clicks, the first one of each set of
        /// options included) are told from the gesture itself, by the view model or by the control, and their reasons stay right when the
        /// options change.
        /// <para>
        /// Nothing outside the field counts the sessions it opens, so the bytes each gesture allocates in this thread measure it (exact and
        /// repeatable, unlike the time; the gestures are warmed first on a small field): opening a session over these options allocates
        /// <c>session</c> bytes, and every gesture allocates less than half a session. Asking a session again the reason of each variable out of
        /// the domain (2000 reasons) allocates more than that. The field is the item alone, with an admission that refuses A and a draft that
        /// takes everything: what is measured is the field.
        /// </para>
        /// </summary>
        [Fact]
        public void TellingARefusalOpensNoSessionForEachVariableOutOfTheDomain()
        {
            const int Many = 2000;
            const string Refused = "La fórmula no es válida: revisa lo escrito.";
            Warm();
            var options = AloneOptions(Many, "Histórica ");
            var renamed = AloneOptions(Many, "Antigua ");
            var outOfTheDomain = OutOfTheDomain(options);
            var renamedOutOfTheDomain = OutOfTheDomain(renamed);
            Assert.Equal(Many, outOfTheDomain.Count);
            var session = Allocated(() => _ = new LinkedPropertyEditSession(LinkedPropertyEditState.Literal(4.0), options.Options, options.AuthoringContext));
            var item = AloneItem(options);
            var excess = new List<string>();

            void Costs(string gesture, long budget, Action act)
            {
                var bytes = Allocated(act);
                if (bytes >= budget) excess.Add(gesture + ": " + bytes + " bytes (máximo " + budget + "; una sesión sobre estas opciones asigna " + session + ").");
            }

            void Click(LinkedPropertyOption option, long budget, string gesture)
            {
                string? reason = null;
                Costs(gesture + " («" + option.Name + "»)", budget, () =>
                {
                    Assert.False(item.Session.TrySelect(option.VariableId, out reason));
                    item.RefusedInTheControl(reason);
                });
                Assert.Equal(ReasonOf(option), reason);
                Assert.Equal(reason, item.Error);
            }

            // A refused Enter, by the view model and by the control (which forwards the reason of the session).
            item.Type("=A +");
            Costs("Un Enter rechazado", session / 2, () => Assert.False(item.CommitByEnter()));
            Assert.Equal(Refused, item.Error);
            Costs("Un Enter rechazado en el control", session / 2, () =>
            {
                Assert.False(item.Session.TryCommitByEnter(out var error));
                item.RefusedInTheControl(error);
            });
            Assert.Equal(Refused, item.Error);

            // A choice the admission refuses, by the view model and by the control.
            Costs("Una elección que la admisión rechaza", session / 2, () => Assert.False(item.Select(VariableId.Parse(VarA))));
            Assert.Equal(AloneGuard, item.Error);
            Costs("Una elección que la admisión rechaza, en el control", session / 2, () =>
            {
                Assert.False(item.Session.TrySelect(VariableId.Parse(VarA), out var reason));
                item.RefusedInTheControl(reason);
            });
            Assert.Equal(AloneGuard, item.Error);

            // A direct choice out of the domain.
            Costs("Una elección fuera del dominio", session / 2, () => Assert.False(item.Select(outOfTheDomain[Many / 2].VariableId)));
            Assert.Equal(ReasonOf(outOfTheDomain[Many / 2]), item.Error);

            // The clicks out of the domain the control forwards, right after a refused Enter, the first one included: each one is told from its
            // own reason, with no session and nothing asked of the other variables, and says the reason of its variable, not the words of the Enter.
            item.Type("=A +");
            Assert.False(item.CommitByEnter());
            Click(outOfTheDomain[0], session / 2, "El primer clic fuera del dominio");
            Click(outOfTheDomain[Many / 2], session / 2, "Otro clic fuera del dominio");
            Click(outOfTheDomain[Many - 1], session / 2, "Otro clic fuera del dominio");

            // Other options (a confirmed read: the variables were renamed): the same, and the reasons of the new names.
            item.Reset(LinkedPropertyEditState.Literal(4.0), renamed);
            item.Type("=A +");
            Costs("Un Enter rechazado con otras opciones", session / 2, () => Assert.False(item.CommitByEnter()));
            Click(renamedOutOfTheDomain[Many / 2], session / 2, "El primer clic fuera del dominio con otras opciones");
            Click(renamedOutOfTheDomain[0], session / 2, "Otro clic fuera del dominio con otras opciones");

            Assert.True(excess.Count == 0, "Decir un rechazo abrió sesiones:\n" + string.Join("\n", excess));
        }

        private const string AloneGuard = "No se aplicó la holgura horizontal de 3 in: la prueba la rechaza.";

        // The register of the holguras (Holgura estándar, A and B) and <many> lengths named <name>0, <name>1, … at -1 in, out of the domain of
        // the holgura and offered in the list all the same; the options of the holgura horizontal over it.
        private static LinkedPropertyOptionsResult AloneOptions(int many, string name)
        {
            var register = Variables(new[] { Length(VarId, "Holgura estándar", 10.0), Length(VarA, "A", 3.0), Length(VarB, "B", 4.0) }
                .Concat(Enumerable.Range(0, many).Select(i => Length(new Guid(0x5d0c0000 + i, 0x5b7e, 0x4c1d, 0x9a, 0x2e, 0x0c, 0x4b, 0x8d, 0x7e, 0x1f, 0x0c).ToString(),
                    name + i.ToString(CultureInfo.InvariantCulture), -1.0)))
                .ToArray());
            var options = LinkedPropertyOptions.ForProperty(Tolerance, register);
            Assert.True(options.IsUsable, options.Error);
            return options;
        }

        // The holgura horizontal alone, at 4 in, over those options: an admission that refuses the choice of A, a draft that takes everything.
        private static SelectiveLinkedFieldItem AloneItem(LinkedPropertyOptionsResult options)
            => new SelectiveLinkedFieldItem(Tolerance, ToleranceKey, "in", LinkedPropertyEditState.Literal(4.0), options,
                (candidate, effective) => candidate.IsReference && candidate.Source.VariableId.Equals(VariableId.Parse(VarA)) ? AloneGuard : null,
                (state, effective) => null, () => { });

        private static List<LinkedPropertyOption> OutOfTheDomain(LinkedPropertyOptionsResult options)
            => options.Options.Where(option => !LinkedPropertyDomains.Accepts(options.Domain, option.LiteralValue)).ToList();

        private static string ReasonOf(LinkedPropertyOption option)
            => "La variable «" + option.Name + "» vale -1: el valor de esta propiedad debe ser un número mayor o igual que cero.";

        // The gestures of the test, once, on a small field: what is measured is not the first time of the code.
        private static void Warm()
        {
            var options = AloneOptions(2, "Histórica ");
            var outOfTheDomain = OutOfTheDomain(options);
            var item = AloneItem(options);
            item.Type("=A +");
            item.CommitByEnter();
            item.Session.TryCommitByEnter(out var error);
            item.RefusedInTheControl(error);
            item.Select(VariableId.Parse(VarA));
            item.Session.TrySelect(VariableId.Parse(VarA), out var guard);
            item.RefusedInTheControl(guard);
            item.Select(outOfTheDomain[0].VariableId);
            item.Session.TrySelect(outOfTheDomain[1].VariableId, out var reason);
            item.RefusedInTheControl(reason);
            item.Reset(LinkedPropertyEditState.Literal(4.0), options);
            item.Session.TrySelect(outOfTheDomain[0].VariableId, out reason);
            item.RefusedInTheControl(reason);
            _ = Allocated(() => _ = new LinkedPropertyEditSession(LinkedPropertyEditState.Literal(4.0), options.Options, options.AuthoringContext));
        }

        // The bytes the gesture allocates in this thread.
        private static long Allocated(Action gesture)
        {
            var before = GC.GetAllocatedBytesForCurrentThread();
            gesture();
            return GC.GetAllocatedBytesForCurrentThread() - before;
        }

        /// <summary>
        /// AR-L02-25 (guard of the sources, as the guards of G10 read them): the field tells a refusal of the control by the domain by the start
        /// of its reason, «La variable «», and no other gesture gives a reason with that start. That holds while, in src/RackCad.Application, the
        /// start is written only in LinkedPropertyEditSession.cs, inside OutOfDomainMessage, and OutOfDomainMessage is called only from
        /// TrySelect: no reason of an Enter, of a lost focus, of «Desvincular» or of the admission starts so. The start is counted and located
        /// by one rule however it is written: with the character «, or with an escape of it (AR-L02-26, <see cref="StartWritten"/>).
        /// </summary>
        [Fact]
        public void OnlyTheChoiceOutOfTheDomainOfTheSessionGivesAReasonThatStartsWithLaVariable()
        {
            const string SessionFile = "ProjectVariables/LinkedPropertyEditSession.cs";
            var application = Path.Combine(RepoRoot(), "src", "RackCad.Application");
            var sources = Directory.EnumerateFiles(application, "*.cs", SearchOption.AllDirectories)
                .Select(path => (Name: Path.GetRelativePath(application, path).Replace('\\', '/'), Path: path))
                .Where(file => !file.Name.StartsWith("bin/", StringComparison.Ordinal) && !file.Name.StartsWith("obj/", StringComparison.Ordinal))
                .ToDictionary(file => file.Name, file => File.ReadAllText(file.Path).Replace("\r\n", "\n"), StringComparer.Ordinal);
            Assert.Contains(SessionFile, sources.Keys);

            // The start, however it is written, once in all the sources: in LinkedPropertyEditSession.cs, inside OutOfDomainMessage.
            var written = sources.SelectMany(source => StartWritten.Matches(source.Value).Select(match => (File: source.Key, At: match.Index, Text: match.Value)))
                .OrderBy(found => found.File, StringComparer.Ordinal).ThenBy(found => found.At).ToList();
            Assert.True(written.Count == 1, "«La variable «» se escribe " + written.Count + " veces en src/RackCad.Application: "
                                            + string.Join("; ", written.Select(found => found.File + " @" + found.At + " «" + found.Text + "»")) + ".");
            Assert.Equal(SessionFile, written[0].File);
            var session = sources[SessionFile];
            var message = Extent(session, "private string OutOfDomainMessage(");
            Assert.True(message.Start <= written[0].At && written[0].At < message.End, "«" + written[0].Text + "» se escribe fuera de OutOfDomainMessage.");

            // OutOfDomainMessage, called only from TrySelect.
            Assert.Equal(new[] { SessionFile }, sources.Where(source => source.Value.Contains("OutOfDomainMessage", StringComparison.Ordinal))
                                                        .Select(source => source.Key).ToArray());
            var declaration = message.Start + "private string ".Length;
            var calls = Occurrences(session, "OutOfDomainMessage").Where(at => at != declaration).ToList();
            Assert.NotEmpty(calls);
            var select = Extent(session, "public bool TrySelect(");
            Assert.All(calls, at => Assert.True(select.Start <= at && at < select.End,
                "OutOfDomainMessage se nombra fuera de TrySelect: «" + session.Substring(at, Math.Min(80, session.Length - at)) + "»."));
        }

        // «La variable «» as a source of C# can write it (AR-L02-26): with the character, or with one of its escapes, a backslash and
        // then u00AB, U000000AB or xAB (x with up to two zeros before AB), the hex digits in any case. One rule, to choose the files and to count
        // and locate inside them.
        private static readonly Regex StartWritten = new Regex(@"La variable (?:«|\\u00[aA][bB]|\\U000000[aA][bB]|\\x0{0,2}[aA][bB])", RegexOptions.CultureInvariant);

        // The root of the repository (the folder of RackCad.sln), found from the folder of the tests as the guards of G10 find it.
        private static string RepoRoot()
        {
            var dir = new DirectoryInfo(AppContext.BaseDirectory);
            while (dir != null && !File.Exists(Path.Combine(dir.FullName, "RackCad.sln"))) dir = dir.Parent;
            Assert.True(dir != null, "No se localizó la raíz del repositorio (RackCad.sln).");
            return dir!.FullName;
        }

        private static List<int> Occurrences(string source, string text)
        {
            var found = new List<int>();
            for (var at = source.IndexOf(text, StringComparison.Ordinal); at >= 0; at = source.IndexOf(text, at + text.Length, StringComparison.Ordinal)) found.Add(at);
            return found;
        }

        // Where the only member whose declaration starts with <signature> (which ends with its «(») begins and ends: a block, up to its closing
        // brace, or an expression body, up to its «;». The literals and the comments of the code do not count.
        private static (int Start, int End) Extent(string source, string signature)
        {
            var start = source.IndexOf(signature, StringComparison.Ordinal);
            Assert.True(start >= 0, "No se encontró «" + signature + "».");
            Assert.True(start == source.LastIndexOf(signature, StringComparison.Ordinal), "Hay más de un «" + signature + "».");
            var depth = 0;
            var expression = false;
            for (var i = start + signature.Length - 1; i < source.Length; i++)
            {
                var c = source[i];
                var next = i + 1 < source.Length ? source[i + 1] : '\0';
                if (c == '"' || c == '\'')
                {
                    for (i++; i < source.Length && source[i] != c; i++)
                    {
                        if (source[i] == '\\') i++;
                    }
                }
                else if (c == '/' && next == '/')
                {
                    i = source.IndexOf('\n', i);
                    if (i < 0) break;
                }
                else if (c == '/' && next == '*')
                {
                    i = source.IndexOf("*/", i + 2, StringComparison.Ordinal) + 1;
                    if (i <= 0) break;
                }
                else if (c == '(' || c == '[' || c == '{')
                {
                    depth++;
                }
                else if (c == ')' || c == ']' || c == '}')
                {
                    depth--;
                    if (c == '}' && depth == 0 && !expression) return (start, i + 1);
                }
                else if (depth == 0 && c == '=' && next == '>')
                {
                    expression = true;
                }
                else if (depth == 0 && c == ';' && expression)
                {
                    return (start, i + 1);
                }
            }

            Assert.Fail("No se encontró el final de «" + signature + "».");
            return (start, source.Length);
        }

        /// <summary>(control) The literal field of a new rack admits 0, as today (<c>&gt;= 0</c>).</summary>
        [Theory]
        [InlineData(ToleranceKey)]
        [InlineData(ClearanceKey)]
        public void ZeroInTheLiteralFieldOfANewRackIsAdmittedForEachHolgura(string key)
        {
            var rig = new Rig();
            var vm = rig.StartNew();

            Write(LiteralHolgura(vm, key), "0");

            var field = LiteralHolgura(vm, key);
            Assert.True(string.IsNullOrEmpty(field.Error), field.Error);
            Assert.Equal(0.0, ValueOf(vm, key));
            Assert.False(vm.Draft.IsLinked(PropertyOf(key)));
        }

        // ------------------------------------------------------------------ P-L02-07: the syntax of the literal

        [Theory]
        [InlineData(ToleranceKey)]
        [InlineData(ClearanceKey)]
        public void TheItemOfAHolguraTakesAPointAndSaysToUseTheDecimalPointBeforeAComma(string key)
        {
            var vm = Linkable(register: Holguras());
            var item = HolguraItem(vm, key);
            var committed = ValueOf(vm, key);

            item.Type("2,5");
            Assert.False(item.CommitByEnter());
            Assert.Equal("«2,5» no es un número válido: usa punto decimal.", item.Error);
            Assert.Equal("2,5", item.Text);
            Assert.True(item.IsPending);
            Assert.Equal(committed, ValueOf(vm, key));

            item.Type("2.5");
            Assert.True(item.CommitByEnter(), item.Error);
            Assert.Equal(string.Empty, item.Error);
            Assert.False(item.IsPending);
            Assert.Equal(2.5, ValueOf(vm, key));
            Assert.Equal(LinkedPropertyEditState.Literal(2.5), LinkedState(vm, key));
        }

        /// <summary>The literal field of a new rack gives what <see cref="UiSupport.TryNum"/> gives, the comma included (Proposal V3 §4.1, M-03).</summary>
        [Theory]
        [InlineData(ToleranceKey)]
        [InlineData(ClearanceKey)]
        public void TheLiteralFieldOfANewRackKeepsReadingTheNumberAsToday(string key)
        {
            var rig = new Rig();
            var vm = rig.StartNew();

            foreach (var text in new[] { "2.5", "2,5", " 3 ", "abc", "-1" })
            {
                var before = ValueOf(vm, key);
                var parsed = UiSupport.TryNum(text, out var number);

                Write(LiteralHolgura(vm, key), text);

                var field = LiteralHolgura(vm, key);
                if (parsed && number >= 0.0)
                {
                    Assert.True(string.IsNullOrEmpty(field.Error), "«" + text + "»: " + field.Error);
                    Assert.Equal(number, ValueOf(vm, key));
                }
                else
                {
                    Assert.Equal(TitleOf(key) + ": debe ser un número mayor o igual que cero.", field.Error);
                    Assert.Equal(before, ValueOf(vm, key));
                }
            }
        }

        // ------------------------------------------------------------------ P-L02-08: the confirmations and what the field shows

        [Theory]
        [InlineData(ToleranceKey, "2.5", "Literal", "", "2.5 in", 2.5)]
        [InlineData(ToleranceKey, "=A", "Variable de proyecto «A»", "=A", "3 in", 3.0)]
        [InlineData(ToleranceKey, "=A * 1", "Fórmula", "=A * 1", "3 in", 3.0)]
        [InlineData(ClearanceKey, "2.5", "Literal", "", "2.5 in", 2.5)]
        [InlineData(ClearanceKey, "=A", "Variable de proyecto «A»", "=A", "3 in", 3.0)]
        [InlineData(ClearanceKey, "=A * 1", "Fórmula", "=A * 1", "3 in", 3.0)]
        public void EnterCommitsALiteralAReferenceOrAFormulaInAHolguraAndTheFieldShowsSourceExpressionAndEffective(string key, string text, string source,
            string expression, string effectiveText, double effective)
        {
            var vm = Linkable(register: Holguras());
            var item = HolguraItem(vm, key);
            var committed = Number(ValueOf(vm, key));
            Assert.Equal(("Literal", string.Empty, committed + " in", committed), (item.SourceText, item.ExpressionText, item.EffectiveText, item.Text));
            Assert.False(item.IsReadOnly);
            Assert.Equal(TitleOf(key), item.Label);

            Enter(item, text);

            Assert.Same(item, HolguraItem(vm, key));
            Assert.Equal((source, expression, effectiveText), (item.SourceText, item.ExpressionText, item.EffectiveText));
            Assert.False(item.IsPending);
            Assert.Equal(string.Empty, item.Error);
            Assert.Equal(effective, ValueOf(vm, key), 9);
            Assert.Equal(text != "2.5", item.IsLinked);
            var state = LinkedState(vm, key);
            Assert.Equal(text == "=A", state.IsReference);
            Assert.Equal(text.Contains('*'), state.IsExpression);
            if (state.IsReference) Assert.Equal(VariableId.Parse(VarA), state.Source.VariableId);
            Assert.True(vm.IsDirty);
            Assert.Equal("Modificado", vm.StatusText);
            Assert.True(vm.CanUpdate, vm.UpdateBlockedText);

            // The document the drawing would hold after the write, read again: the same effective.
            Assert.Equal(effective, ValueOf(SelectiveWindowFixtures.Confirmed(vm, Holguras(), linkable: true).EffectiveDesign()!, key), 9);
        }

        /// <summary>Literal 3 → «=A» (A = 3 in): the same geometry, and the editor is «Modificado» (the source is what changed).</summary>
        [Theory]
        [InlineData(ToleranceKey)]
        [InlineData(ClearanceKey)]
        public void AChangeOfSourceOfAHolguraWithTheSameEffectiveIsModified(string key)
        {
            var design = Structure();
            if (key == ToleranceKey) design.PalletTolerance = 3.0;
            else design.VerticalClearance = 3.0;
            var vm = Linkable(design, Holguras());
            var item = HolguraItem(vm, key);
            var before = Json(vm.Draft.Design);
            Assert.False(vm.IsDirty);

            Enter(item, "=A");

            Assert.Equal(before, Json(vm.Draft.Design));
            Assert.Equal(VariableId.Parse(VarA), LinkedState(vm, key).Source.VariableId);
            Assert.True(vm.IsDirty);
            Assert.Equal("Modificado", vm.StatusText);
            Assert.True(vm.CanUpdate, vm.UpdateBlockedText);
        }

        [Theory]
        [InlineData(ToleranceKey)]
        [InlineData(ClearanceKey)]
        public void UnlinkingAHolguraMaterializesItsFullEffective(string key)
        {
            var vm = LinkableWith(key, LinkedTo(VarA), register: Holguras(a: 3.14159));
            var item = HolguraItem(vm, key);
            Assert.True(item.IsLinked);
            Assert.True(item.CanUnlink);
            Assert.Equal(3.14159, ValueOf(vm, key));

            Assert.True(item.Unlink(), item.Error);

            Assert.Equal(LinkedPropertyEditState.Literal(3.14159), LinkedState(vm, key)); // the full effective, not what the box shows
            Assert.Equal(3.14159, ValueOf(vm, key));
            Assert.False(item.IsLinked);
            Assert.False(item.CanUnlink);
            Assert.Equal(("Literal", "3.142"), (item.SourceText, item.Text));
            Assert.True(vm.IsDirty);
        }

        /// <summary>
        /// A confirmed «Actualizar» resets the field with the options of the confirmation (A renamed «Alto» in the drawing shows its new name),
        /// and a second edit is written with the observation of that confirmation: no false conflict. Without a confirmation, the field keeps
        /// its options.
        /// </summary>
        [Theory]
        [InlineData(ToleranceKey)]
        [InlineData(ClearanceKey)]
        public void AfterAConfirmedUpdateEachHolguraTakesTheOptionsOfTheConfirmationAndASecondEditHasNoFalseConflict(string key)
        {
            var renamed = Holguras(nameA: "Alto");
            var rig = new Rig();
            rig.Door.Link(key, LinkedTo(VarA));
            var vm = rig.OpenEditor();
            var item = HolguraItem(vm, key);
            Assert.Equal(("Variable de proyecto «A»", "=A"), (item.SourceText, item.ExpressionText));

            Enter(item, "=A * 1");
            vm.RequestWrite();
            var first = Assert.Single(rig.Door.SelectiveWrites);
            Assert.Same(rig.Door.LastRead!.Opening, first.Opening);
            rig.Door.AnswerLastSelectiveWrite(renamed);

            Assert.Equal("Limpio", vm.StatusText);
            Assert.Same(item, HolguraItem(vm, key));
            Assert.Equal(("Fórmula", "=Alto * 1"), (item.SourceText, item.ExpressionText));
            Assert.Contains(item.Options, option => option.Name == "Alto");
            Assert.DoesNotContain(item.Options, option => option.Name == "A");

            Enter(item, "=Alto");
            vm.RequestWrite();

            var second = rig.Door.SelectiveWrites.Last();
            Assert.NotSame(first, second);
            Assert.Equal(VariableId.Parse(VarA), second.LinkedPropertyFinalStates[PropertyOf(key)].Source.VariableId);
            Assert.Same(rig.Door.LastConfirmed!.Opening, second.Opening); // the observation of the confirmation, not of the opening
            var drawing = Persisted(first, renamed);
            var plan = RackDoorRules.PlanSelectiveApply(RackEmbedDocument.KindSelective, drawing, renamed, second, UiSupport.LoadCatalogSafe());
            Assert.True(plan.CanWrite, plan.Reason);
            var stale = RackDoorRules.PlanSelectiveApply(RackEmbedDocument.KindSelective, drawing, renamed,
                second with { Opening = rig.Door.LastRead!.Opening }, UiSupport.LoadCatalogSafe());
            Assert.False(stale.CanWrite);

            // Written without a confirmation: the field keeps the options it had.
            var other = new Rig();
            other.Door.Link(key, LinkedTo(VarA));
            var editor = other.OpenEditor();
            var field = HolguraItem(editor, key);
            Enter(field, "=A * 1");
            editor.RequestWrite();
            other.Door.AnswerLastSelectiveWrite(renamed, confirm: false);
            Assert.Equal("Modificado", editor.StatusText);
            Assert.Equal(("Fórmula", "=A * 1"), (field.SourceText, field.ExpressionText));
            Assert.Contains(field.Options, option => option.Name == "A");
        }

        /// <summary>What is persisted, read again as the door reads it, opens with the same source and the same effective.</summary>
        [Theory]
        [InlineData(ToleranceKey)]
        [InlineData(ClearanceKey)]
        public void SavingAndReopeningKeepTheSourceOfEachHolgura(string key)
        {
            var vm = Linkable(register: Holguras());
            Enter(HolguraItem(vm, key), "=A * 1.5"); // 4.5 in

            var reopened = SelectiveWindowFixtures.Editor(SelectiveWindowFixtures.Confirmed(vm, Holguras(), linkable: true));
            var item = HolguraItem(reopened, key);
            Assert.Equal(("Fórmula", "=A * 1.5", "4.5 in"), (item.SourceText, item.ExpressionText, item.EffectiveText));
            Assert.True(LinkedState(reopened, key).IsExpression);
            Assert.Equal(4.5, ValueOf(reopened, key), 9);
            Assert.False(reopened.IsDirty);

            Enter(item, "=B"); // 4 in
            var again = SelectiveWindowFixtures.Editor(SelectiveWindowFixtures.Confirmed(reopened, Holguras(), linkable: true));
            var field = HolguraItem(again, key);
            Assert.Equal(("Variable de proyecto «B»", "=B", "4 in"), (field.SourceText, field.ExpressionText, field.EffectiveText));
            Assert.Equal(VariableId.Parse(VarB), LinkedState(again, key).Source.VariableId);
            Assert.Equal(4.0, ValueOf(again, key));
        }

        // ------------------------------------------------------------------ P-L02-18: the linkable fields are the catalogue

        /// <summary>
        /// <see cref="SelectiveEditorViewModel.LinkableFields"/> covers the catalogue of linkable properties, one per descriptor, each title is the
        /// one of <see cref="SelectiveLinkedPropertyLabels"/>, and a rack of the drawing has the three linkable fields of «Rack» (map, D-11).
        /// The opening reads one state per row of the rack: this one has no safety (I-74 Lote 03, Proposal V3 §13.2).
        /// </summary>
        [Fact]
        public void LinkableFieldsCoverTheCatalogWithTheTitleOfTheTableOfLabels()
        {
            var open = SelectiveEditorOpen.Resolve(Store.Deserialize(Authored(Structure()))!, Holguras());
            Assert.True(open.IsOpen, open.Error);
            var rows = SelectiveLinkedProperties.All.Ordered();
            Assert.Equal(rows.Where(row => row.Target is SelectiveLinkedTarget.Rack).Select(row => row.PropertyId.Value),
                open.LinkedPropertyStates.Keys.Select(property => property.Value).OrderBy(value => value, StringComparer.Ordinal));

            var fields = SelectiveEditorViewModel.LinkableFields;
            Assert.Equal(rows.Select(row => row.PropertyId.Value), fields.Select(field => field.Property.Value).OrderBy(value => value, StringComparer.Ordinal));
            Assert.Equal(fields.Count, fields.Select(field => field.Key).Distinct(StringComparer.Ordinal).Count());
            Assert.All(fields, field => Assert.Equal(SelectiveLinkedPropertyLabels.Title(field.Property), field.Title));
            Assert.Equal(new[]
                {
                    "basePlate|Dibujar placa base", "clearance|Holgura vertical", "dimStyle|Estilo de cota", "dimensionsFrontal|Cotas en la frontal",
                    "dimensionsLateral|Cotas en la lateral", "dimensionsPlanta|Cotas en la planta", "dimensions|Cotas", "fondos|Fondos", "headerConstruction|Tipo de cabecera",
                    "numberFronts|Numerar frentes", "numberLevels|Numerar niveles", "pallets|Mostrar tarimas", "peralte|Peralte del poste", "post|Poste",
                    "rackName|Colocar nombre de rack", "scale|Escala de texto", "tolerance|Holgura horizontal",
                }, // and the five yes/no of the rack (I-74 Lote 06), its two choices (Lote 07), its two numbers (Lote 08) and the three views of
                   // its dimensions (Lote 09), and the type of its cabeceras and its dimension style (Lote 18)
                fields.Where(field => open.LinkedPropertyStates.ContainsKey(field.Property))
                    .Select(field => field.Key + "|" + field.Title).OrderBy(text => text, StringComparer.Ordinal).ToArray());
            Assert.Equal(rows.Select(row => row.Field.Key + "|" + row.Text.Title).OrderBy(text => text, StringComparer.Ordinal),
                fields.Select(field => field.Key + "|" + field.Title).OrderBy(text => text, StringComparer.Ordinal));

            var vm = Linkable(register: Holguras());
            // I-74 Lote 23: the post and the type have theirs under their list (the larguero of the rack and its peralte are of the elements).
            var items = vm.Essentials.OfType<SelectiveLinkedFieldItem>()
                .Concat(ListVariables.Under(vm.Essentials).Where(item => item.Key is not ("rBeamLink" or "rPeralteLink"))).ToList();
            Assert.Equal(new[] { ClearanceKey, FondosKey, "headerConstruction", PeralteKey, "post", ToleranceKey }, items.Select(item => item.Key).OrderBy(key => key, StringComparer.Ordinal).ToArray());
            // The three measures are called by their title; the post (I-74 Lote 07) and the type (Lote 18) are the field of their variable, under
            // their list.
            Assert.All(items.Where(item => item.Key is not ("post" or "headerConstruction")), item => Assert.Equal(TitleOf(item.Key), item.Label));
            Assert.All(items.Where(item => item.Key is "post" or "headerConstruction"), item => Assert.Equal(SelectiveEditorViewModel.ChoiceLinkLabel, item.Label));
        }
    }
}
