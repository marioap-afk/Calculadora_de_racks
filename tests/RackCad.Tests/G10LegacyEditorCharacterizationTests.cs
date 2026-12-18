using System;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using RackCad.Application.ProjectVariables;
using Xunit;

namespace RackCad.Tests
{
    /// <summary>The I-48 editor behavior that G10 must preserve while adding expressions.</summary>
    public sealed class G10LegacyEditorCharacterizationTests
    {
        private static readonly VariableId A = VariableId.Parse("3f2b1c9e-6d4a-4f38-9b71-0c2a5e8d1f44");

        [Fact, Trait("Gate", "G10-Legacy")]
        public void LEGACY_LITERAL_TYPING_IS_DRAFT_UNTIL_EXPLICIT_ENTER()
        {
            var session = Session(LinkedPropertyEditState.Literal(6));
            session.Type("8.5");
            Assert.Equal(6, session.Committed.CommittedLiteral);
            Assert.Equal(LinkedPropertyDraftKind.DraftLiteral, session.Draft);
            Assert.True(session.TryCommitByEnter(out _));
            Assert.Equal(8.5, session.Committed.CommittedLiteral);
        }

        [Fact, Trait("Gate", "G10-Legacy")]
        public void LEGACY_DIRECT_REFERENCE_SELECTION_COMMITS_EXACT_IDENTITY()
        {
            var session = Session(LinkedPropertyEditState.Literal(6));
            session.Type("=A");
            Assert.True(session.TrySelect(A, out _));
            Assert.Equal(LinkedPropertySourceKind.ProjectVariableReference, session.Committed.Source.Kind);
            Assert.Equal(A, session.Committed.Source.VariableId);
            Assert.Equal(6, session.Committed.CommittedLiteral);
        }

        [Fact, Trait("Gate", "G10-Legacy")]
        public void LEGACY_AUTOCOMPLETE_FILTERS_WITHOUT_AUTOSELECT_OR_MUTATION()
        {
            var session = Session(LinkedPropertyEditState.Literal(6));
            session.Type("=a");
            Assert.Single(session.Candidates);
            Assert.Equal(LinkedPropertySourceKind.Literal, session.Committed.Source.Kind);
            Assert.True(session.IsDirty);
        }

        [Fact, Trait("Gate", "G10-Legacy")]
        public void LEGACY_ESCAPE_RESTORES_COMMITTED_LITERAL_AND_REFERENCE()
        {
            var literal = Session(LinkedPropertyEditState.Literal(6));
            literal.Type("garbage"); literal.Cancel();
            Assert.Equal("6", literal.Text);

            var reference = Session(LinkedPropertyEditState.Reference(6, A));
            reference.Type("9"); reference.Cancel();
            Assert.Equal("=A", reference.Text);
            Assert.Equal(A, reference.Committed.Source.VariableId);
        }

        [Fact, Trait("Gate", "G10-Legacy")]
        public void LEGACY_INVALID_DIRECT_REFERENCE_STAYS_PENDING_AND_UNCOMMITTED()
        {
            var session = Session(LinkedPropertyEditState.Literal(6));
            session.Type("=Unknown");
            Assert.False(session.TryCommitByEnter(out var error));
            Assert.Contains("lista", error);
            Assert.Equal(LinkedPropertySourceKind.Literal, session.Committed.Source.Kind);
        }

        [Fact, Trait("Gate", "G10-Legacy")]
        public void LEGACY_LOSTFOCUS_NEVER_CHANGES_SOURCE_KIND()
        {
            var literal = Session(LinkedPropertyEditState.Literal(6));
            literal.Type("=A");
            Assert.False(literal.TryCommitByLostFocus(out _));
            Assert.Equal(LinkedPropertySourceKind.Literal, literal.Committed.Source.Kind);

            var reference = Session(LinkedPropertyEditState.Reference(6, A));
            reference.Type("7");
            Assert.False(reference.TryCommitByLostFocus(out _));
            Assert.Equal(LinkedPropertySourceKind.ProjectVariableReference, reference.Committed.Source.Kind);
        }

        [Fact, Trait("Gate", "G10-Legacy")]
        public void LEGACY_C4_STAGES_WITHOUT_APPLYING_AND_BLOCKS_SOURCE_CHANGES()
        {
            var literal = Session(LinkedPropertyEditState.Literal(6));
            literal.Type("7");
            Assert.Equal(LinkedPropertyStageOutcome.Ready, literal.TryStage().Outcome);
            Assert.Equal(6, literal.Committed.CommittedLiteral);

            var reference = Session(LinkedPropertyEditState.Reference(6, A));
            reference.Type("7");
            Assert.Equal(LinkedPropertyStageOutcome.Blocked, reference.TryStage().Outcome);
            Assert.Equal(A, reference.Committed.Source.VariableId);
        }

        [Fact, Trait("Gate", "G10-Legacy")]
        public void LEGACY_EDITOR_STILL_SERVES_THE_TWO_PRODUCTIVE_LINKED_PROPERTIES()
        {
            // I-74 (P-02; Lote 03, Proposal V3 §13.2): the catalogue also holds the post peralte and the three measures of the safety; the
            // classic editor still declares only the two holguras. This pin keeps the count: the others compare with the battery.
            // Lote 04: the width of the parrilla and the ten measures of an element; Lote 06 (ADR-0058): the nine yes/no; Lote 07 (ADR-0059):
            // the eight choices; Lote 08 (ADR-0060): the three numbers and the three counts; Lote 09 (ADR-0062): the three views of the
            // dimensions and the tope and the parrilla of a box of the grid; Lote 10: the length and «Con largueros» of a tramo; Lote 11: the
            // railing of the front and of the back post; Lote 12: the back larguero of a cell; Lote 13: the peralte of the larguero of a cell.
            // Lote 18: the sides of the botas, the protector lateral and the desviador, its levels by post, where the tope goes, the type of cabecera and the dimension style.
            // I-78 (ADR-0070): the sides of the larguero of a cell.
            Assert.Equal(61, SelectiveLinkedProperties.All.Count);
            Assert.Equal(new[]
                {
                    "selective.dimensions", "selective.dimensionsFrontal", "selective.dimensionsLateral", "selective.dimensionsPlanta", "selective.dimensionStyle",
                    "selective.drawBasePlate", "selective.drawPallets", "selective.drawRackName", "selective.fondos", "selective.headerType", "selective.numberFronts", "selective.numberLevels",
                    "selective.palletTolerance", "selective.postPeralte", "selective.postProfile", "selective.safety.botaLado", "selective.safety.botaVariante",
                    "selective.safety.desviadorLado", "selective.safety.desviadorLongitud", "selective.safety.desviadorPrimerNivel", "selective.safety.desviadorVariante",
                    "selective.safety.lateralVariante", "selective.safety.parrillaAncho", "selective.safety.parrillaCantidad", "selective.safety.parrillaFrontal",
                    "selective.safety.parrillaLateral", "selective.safety.parrillaVariante", "selective.safety.topeContra", "selective.safety.topeDonde", "selective.safety.topeFrontal",
                    "selective.safety.topeSaque", "selective.safety.topeVariante", "selective.textScale", "selective.verticalClearance",
                },
                SelectiveLinkedProperties.All.Ordered()
                    .Select(item => item.PropertyId.Value).OrderBy(value => value).ToArray());
        }

        /// <summary>
        /// I-74 (P-40, Proposal V5 §7, CD-I74-01): replaces the G10 pin for the classic editor. The catalogue grew to three entries, and
        /// the classic editor gains no function for the third: its map of linkable editors holds exactly the two holguras, its XAML has
        /// exactly their two linked editors, and no file of the window names any surface of the post peralte.
        /// </summary>
        [Fact, Trait("Gate", "G10-Legacy")]
        public void LEGACY_EDITOR_GAINS_NO_FUNCTION_AND_DECLARES_ONLY_THE_TWO_HOLGURAS()
        {
            var folder = Path.Combine(RepoRoot(), "src", "RackCad.UI", "Systems", "Selective");
            var files = Directory.GetFiles(folder, "RackSelectiveWindow*").OrderBy(path => path, StringComparer.Ordinal).ToList();
            Assert.Equal(new[] { "RackSelectiveWindow.xaml", "RackSelectiveWindow.xaml.cs" }, files.Select(Path.GetFileName));

            var code = File.ReadAllText(Path.Combine(folder, "RackSelectiveWindow.xaml.cs"));
            var map = Regex.Match(code, @"linkedEditors = new Dictionary<PropertyId, LinkedPropertyEditor>\s*\{(?<body>[^}]*)\}");
            Assert.True(map.Success, "The map of linkable editors of the classic window was not found.");
            Assert.Equal(
                new[] { "SelectivePalletTolerance", "SelectiveVerticalClearance" },
                Regex.Matches(map.Groups["body"].Value, @"ProjectPropertyIds\.(\w+)").Select(match => match.Groups[1].Value).OrderBy(name => name, StringComparer.Ordinal));
            Assert.Single(Regex.Matches(code, @"linkedEditors = new "));

            var xaml = File.ReadAllText(Path.Combine(folder, "RackSelectiveWindow.xaml"));
            Assert.Equal(
                new[] { "ClearanceEditor", "ToleranceEditor" },
                Regex.Matches(xaml, @"<controls:LinkedPropertyEditor\s+x:Name=""(\w+)""").Select(match => match.Groups[1].Value).OrderBy(name => name, StringComparer.Ordinal));

            foreach (var file in files)
            {
                var text = File.ReadAllText(file);
                foreach (var surface in new[] { "SelectivePostPeralte", "selective.postPeralte", "PostPeralteOptions", "SetPostPeralteSource", "AdmitPostPeralte", "TryUnlink", "Admission" })
                {
                    Assert.DoesNotContain(surface, text);
                }
            }
        }

        /// <summary>
        /// I-74 Lote 02 (Proposal V3 §4.3, P-L02-16 (c)): a session without accreditation (options of the public constructor, no authoring
        /// context), as the classic builds it without a projection of variables, does as today: a literal 0 is admitted by its form, «=0» is
        /// refused by the authoring (<c>Domain</c>), and <c>TryStage</c> gives Ready and <c>ApplyStaged</c> applies, with no admission.
        /// </summary>
        [Fact, Trait("Gate", "G10-Legacy")]
        public void LEGACY_SESSION_WITHOUT_ACCREDITATION_ADMITS_LITERAL_ZERO_REFUSES_EQUALS_ZERO_AND_STAGES_AS_TODAY()
        {
            var session = Session(LinkedPropertyEditState.Literal(6));

            session.Type("=0");
            Assert.False(session.TryCommitByEnter(out var refused));
            Assert.False(string.IsNullOrEmpty(refused));
            Assert.Equal(LinkedPropertyEditDiagnosticCode.Domain, Assert.Single(session.Diagnostics).Code);
            Assert.Equal(LinkedPropertyEditState.Literal(6), session.Committed);

            session.Type("0");
            Assert.True(session.TryCommitByEnter(out var error), error);
            Assert.Equal(LinkedPropertyEditState.Literal(0), session.Committed);

            session.Type("7");
            Assert.Equal(LinkedPropertyStageOutcome.Ready, session.TryStage().Outcome);
            Assert.Equal(LinkedPropertyEditState.Literal(0), session.Committed);
            session.ApplyStaged();
            Assert.Equal(LinkedPropertyEditState.Literal(7), session.Committed);
            Assert.False(session.IsDirty);
        }

        /// <summary>
        /// I-74 Lote 02 (Proposal V3 §§2, 4.3, P-L02-16 (c); map D-18): the three classic entries without a projection of variables build the
        /// same editor without options — RACKSELECTIVO (<c>RackSelectivoCommands.RackSelectivo</c>), the new design of the classic menu and
        /// the classic opening of the library (<c>SelectiveEditorModule.OpenForNew</c> and <c>OpenFromLibrary</c>) — and only RACKEDITAR
        /// projects them, with the options of <c>ForProperty(SelectiveVerticalClearance, …)</c> shared by the two holguras. A guard of the source.
        /// </summary>
        [Fact, Trait("Gate", "G10-Legacy")]
        public void THE_THREE_CLASSIC_ENTRIES_WITHOUT_PROJECTION_BUILD_THE_SAME_EDITOR_WITHOUT_OPTIONS()
        {
            var root = RepoRoot();
            var separator = Path.DirectorySeparatorChar.ToString();
            var sources = Directory.GetFiles(Path.Combine(root, "src"), "*.cs", SearchOption.AllDirectories)
                .Where(path => !path.Contains(separator + "obj" + separator, StringComparison.OrdinalIgnoreCase)
                               && !path.Contains(separator + "bin" + separator, StringComparison.OrdinalIgnoreCase))
                .Select(path => (Name: Path.GetFileName(path), Text: File.ReadAllText(path)))
                .ToList();

            Assert.Equal(
                new[] { "EditorModules.cs", "EditorModules.cs", "RackSelectivoCommands.cs", "RackSelectivoCommands.cs" },
                sources.SelectMany(source => Regex.Matches(source.Text, @"new RackSelectiveWindow\(").Select(_ => source.Name)).OrderBy(name => name, StringComparer.Ordinal));
            Assert.Equal(
                new[] { "RackSelectivoCommands.cs" },
                sources.SelectMany(source => Regex.Matches(source.Text, @"\.SetProjectVariables\(").Select(_ => source.Name)));

            var commands = File.ReadAllText(Path.Combine(root, "src", "RackCad.Plugin", "RackSelectivoCommands.cs"));
            var rackSelectivo = BodyOf(commands, "public void RackSelectivo()");
            Assert.Contains("new RackSelectiveWindow(", rackSelectivo);
            Assert.DoesNotContain("SetProjectVariables", rackSelectivo);
            var edit = BodyOf(commands, "internal static void EditSelective(");
            Assert.Matches(@"LinkedPropertyOptions\.ForProperty\(\s*ProjectPropertyIds\.SelectiveVerticalClearance,\s*registry\)", edit);
            Assert.Contains("window.SetProjectVariables(options);", edit);

            var modules = File.ReadAllText(Path.Combine(root, "src", "RackCad.UI", "Editor", "EditorModules.cs"));
            foreach (var entry in new[] { "public RackInsertionRequest OpenForNew(", "public RackInsertionRequest OpenFromLibrary(" })
            {
                var body = BodyOf(modules, entry);
                Assert.Contains("new RackSelectiveWindow(", body);
                Assert.DoesNotContain("SetProjectVariables", body);
            }
        }

        /// <summary>
        /// I-74 Lote 02 (Proposal V3 §4.3, L-05): the files of the classic window name no surface of the linkable holguras of the RackCad
        /// window: they do not change in this lote.
        /// </summary>
        [Fact, Trait("Gate", "G10-Legacy")]
        public void LEGACY_EDITOR_NAMES_NO_SURFACE_OF_THE_LINKABLE_HOLGURAS()
        {
            var folder = Path.Combine(RepoRoot(), "src", "RackCad.UI", "Systems", "Selective");
            var files = Directory.GetFiles(folder, "RackSelectiveWindow*");
            Assert.NotEmpty(files);

            foreach (var file in files)
            {
                var text = File.ReadAllText(file);
                foreach (var surface in new[] { "AdmitLinked", "SetLinkedSource", "LinkableFields", "SelectiveLinkedPropertyLabels", "LinkedPropertyDomains" })
                {
                    Assert.DoesNotContain(surface, text);
                }
            }
        }

        /// <summary>The body of the member whose declaration starts with <paramref name="signature"/>, by brace matching.</summary>
        private static string BodyOf(string source, string signature)
        {
            var start = source.IndexOf(signature, StringComparison.Ordinal);
            Assert.True(start >= 0, "No se encontro '" + signature + "'.");
            var open = source.IndexOf('{', start);
            var depth = 0;
            for (var i = open; i < source.Length; i++)
            {
                if (source[i] == '{') depth++;
                else if (source[i] == '}' && --depth == 0) return source.Substring(start, i - start + 1);
            }

            return source.Substring(start);
        }

        private static string RepoRoot()
        {
            var dir = new DirectoryInfo(AppContext.BaseDirectory);
            while (dir != null && !File.Exists(Path.Combine(dir.FullName, "RackCad.sln")))
            {
                dir = dir.Parent;
            }

            Assert.NotNull(dir);
            return dir.FullName;
        }

        private static LinkedPropertyEditSession Session(LinkedPropertyEditState state)
            => new LinkedPropertyEditSession(state, new[]
            {
                new LinkedPropertyOption(A, "A", VariableType.Length, 10),
            });
    }
}
