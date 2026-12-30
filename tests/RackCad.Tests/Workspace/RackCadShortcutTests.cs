#nullable enable
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;
using RackCad.Application.VentanaRackCad;
using Xunit;

namespace RackCad.Tests;

/// <summary>
/// T6 rl (I-64; answer of the Owner, 2026-11-27: «La ventana, ya»; VA-S2 completed): RACKVARIABLES and RVA open the page «Variables», and
/// RACKPROPIEDADES and RPR the tab «Propiedades» of the rack (or «Propiedades del proyecto» with «Proyecto») in the RackCad window. The
/// command is the gesture: the reads the window hands to the door while the command asks it run INSIDE the command, never as a second
/// command. The classic windows stay in the classic menu (RACKMENU). The rules are pure; the commands and the door, by their source.
/// </summary>
public class RackCadShortcutTests
{
    // ------------------------------------------------------------------ the rules

    [Fact]
    public void OnlyTheReadsOfTheWindowRunInsideTheCommand()
    {
        // T7 cab: the cabecera of its own has the tab «Propiedades» now, so the read of its «Editar aquí» is one of them (the rule of the list:
        // the reads of «Editar aquí» of the editors with that tab); its writes are not.
        Assert.Equal(new[] { "RACKVARIABLESLEER", "RACKSELECTIVOABRIR", "RACKDINAMICOABRIR", "RACKPUSHBACKABRIR", "RACKCANTILEVERABRIR", "RACKCAMAABRIR",
                "RACKCABECERAABRIR", "RACKMEZZANINEABRIR", "RACKVIGAABRIR", "RACKCOLUMNAABRIR", "RACKMARCOABRIR",
                "RACKPROPIEDADESABRIR" }, // I-95: the properties of a rack without its editor. I-78 Lote 5: RACKEDITAR on a mezzanine opens it in the window, and its read runs inside that command; I-88: and on a beam, a column or a frame
            RackCadShortcutRules.InlineReads);
        Assert.Equal("RACKSELECTIVOABRIR", RackCadShortcutRules.InlineReadOf("RACKSELECTIVOABRIR "));
        Assert.Equal("RACKVARIABLESLEER", RackCadShortcutRules.InlineReadOf(" rackvariablesleer "));
        Assert.Equal("RACKCABECERAABRIR", RackCadShortcutRules.InlineReadOf("RACKCABECERAABRIR "));
        foreach (var write in new[] { "RACKSELECTIVOAPLICAR ", "RACKVARIABLESAPLICAR ", "RACKDINAMICOINSERTAR ", "RACKALMACENCOLOCAR ", "RACKBOMLEER ",
                     "RACKCABECERAAPLICAR ", "RACKCABECERAINSERTAR ", "RACKCABECERANUEVO ", "RACKPROPIEDADESAPLICAR ", "", null })
            Assert.Null(RackCadShortcutRules.InlineReadOf(write));
    }

    [Fact]
    public void TheRackIsTheOneSelectedAndSeveralAskWhich()
    {
        Assert.Equal("SEL-1", RackCadShortcutRules.DesignatedRack(new[] { "SEL-1", " sel-1 ", " " }, out var note));
        Assert.Null(note);
        Assert.Null(RackCadShortcutRules.DesignatedRack(Array.Empty<string>(), out note));
        Assert.Null(note);
        Assert.Null(RackCadShortcutRules.DesignatedRack(new[] { "SEL-1", "PB-1" }, out note));
        Assert.Equal("Hay 2 racks seleccionados en AutoCAD: elige uno.", note);
        Assert.Equal("\nSelecciona un rack o [Proyecto]: ", RackCadShortcutRules.PropertiesPrompt); // the question of the classic window
    }

    [Fact]
    public void TheCommandLineSaysWhatOpenedOrWhyNot()
    {
        var ask = new RackCadShortcutAsk(RackCadShortcutTarget.RackProperties, " SEL-1 ", " ");
        Assert.Equal(("SEL-1", (string?)null, false), (ask.RackId, ask.Note, ask.Taken));
        Assert.Equal("RackCad: no se pudo abrir la ventana RackCad.", RackCadShortcutRules.CommandLineText(ask));
        ask.Taken = true;
        Assert.Equal("RackCad: «Propiedades» del rack en la ventana RackCad.", RackCadShortcutRules.CommandLineText(ask));
        ask.Said = RackCadShortcutRules.BusyText;
        Assert.Equal("RackCad: «Propiedades» del rack en la ventana RackCad: " + RackCadShortcutRules.BusyText, RackCadShortcutRules.CommandLineText(ask));
        Assert.Equal("RackCad: «Variables» en la ventana RackCad.",
            RackCadShortcutRules.CommandLineText(new RackCadShortcutAsk(RackCadShortcutTarget.Variables, null!, null!) { Taken = true }));
        Assert.Equal("RackCad: «Variables» › «Propiedades del proyecto» en la ventana RackCad.",
            RackCadShortcutRules.CommandLineText(new RackCadShortcutAsk(RackCadShortcutTarget.ProjectProperties, null!, null!) { Taken = true }));

        // T7 cab: RACKCABECERA and RCB.
        Assert.Equal("RackCad: «Nuevo» › «Cabecera en esta ventana» en la ventana RackCad: Borrador 2, con los valores por defecto del configurador "
                     + "clásico; se coloca con «Insertar en el dibujo…» y, si no le pones nombre, toma el automático.",
            RackCadShortcutRules.CommandLineText(new RackCadShortcutAsk(RackCadShortcutTarget.NewCabecera, null!, null!)
                { Taken = true, Said = RackCadShortcutRules.NewCabeceraText("Borrador 2") }));
        Assert.Equal("RackCad: no se pudo abrir la ventana RackCad.",
            RackCadShortcutRules.CommandLineText(new RackCadShortcutAsk(RackCadShortcutTarget.NewCabecera, null!, null!)));
    }

    // ------------------------------------------------------------------ the commands, by their source

    [Fact]
    public void RackVariablesAndRackPropiedadesOpenTheWindowAndTheirClassicLoopsStayForTheClassicMenu()
    {
        var variables = WorkspaceHostSource.Code("src/RackCad.Plugin/RackVariablesCommands.cs");
        Assert.Contains("[CommandMethod(\"RVA\", RackCadWindowShortcuts.WindowFlags)] public void AliasRackVariables() => RackVariables();", variables);
        var open = WorkspaceHostSource.BodyOf(variables, @"public void RackVariables\(\)");
        Assert.Contains("RackCadWindowShortcuts.Open(document, new RackCadShortcutAsk(RackCadShortcutTarget.Variables, null, null));", open);
        Assert.DoesNotContain("ShowModalWindow", open);
        Assert.Contains("ShowModalWindow(window)", WorkspaceHostSource.BodyOf(variables, @"internal void RackVariablesClassic\(\)"));

        var properties = WorkspaceHostSource.Code("src/RackCad.Plugin/RackPropiedadesCommands.cs");
        var pick = WorkspaceHostSource.BodyOf(properties, @"public void RackPropiedades\(\)");
        InOrder(pick, "RackCadShortcutRules.DesignatedRack(RackCadWindowShortcuts.SelectedRackIds(document), out var note)",
            "if (rackId == null)", "new PromptEntityOptions(RackCadShortcutRules.PropertiesPrompt, ProjectKeyword)", "PromptStatus.Keyword",
            "RackCadShortcutTarget.ProjectProperties", "RackCadWindowShortcuts.RackIdOf(document, pick.ObjectId)",
            "RackCadWindowShortcuts.Open(document, new RackCadShortcutAsk(target, rackId, null));");
        Assert.DoesNotContain("RackCustomPropertiesWindow", pick);
        Assert.Contains("EditRack(document, definitionId);", WorkspaceHostSource.BodyOf(properties, @"internal void RackPropiedadesClassic\(\)"));

        // The classic menu runs the classic loops, after it closed and before the dispatch of a rack.
        var menu = WorkspaceHostSource.Code("src/RackCad.Plugin/RackMenuCommands.cs");
        InOrder(menu, "MainMenuAction.GenerateStructuralSection", "if (menu.RequestedAction == MainMenuAction.ProjectVariablesClassic)",
            "new RackVariablesCommands().RackVariablesClassic();", "if (menu.RequestedAction == MainMenuAction.CustomPropertiesClassic)",
            "new RackPropiedadesCommands().RackPropiedadesClassic();", "DispatchInsertion(document, menu.InsertionRequest);");
    }

    [Fact]
    public void TheCommandRunsInsideItselfTheReadTheWindowHandedToTheDoorAndSendsNoSecondCommand()
    {
        var shortcuts = WorkspaceHostSource.Code("src/RackCad.Plugin/RackCadWindowShortcuts.cs");
        Assert.Contains("internal const CommandFlags WindowFlags = CommandFlags.NoUndoMarker | CommandFlags.UsePickSet | CommandFlags.Redraw;", shortcuts);
        var open = WorkspaceHostSource.BodyOf(shortcuts, @"internal static void Open\(Document document, RackCadShortcutAsk ask\)");
        InOrder(open, "Workspace.WorkspacePanelCommand.ShowRackCadWindow();", "RackCadRackDoorPort.CollectInlineReads(document, () => door.AskShortcut(ask))",
            "foreach (var read in reads) RunRead(read);", "if (ask.Taken)", // I-95: the answer may ask for one more read, and the window is told again
            "RackCadRackDoorPort.CollectInlineReads(document, () => door.SayShortcutDone(ask))", "foreach (var read in more) RunRead(read);",
            "if (more.Count > 0) door.SayShortcutDone(ask);", "RackCadShortcutRules.CommandLineText(ask)");
        Assert.DoesNotContain("SendStringToExecute", shortcuts);

        // Each read of the list is run by the very command method AutoCAD would run, and only those.
        var run = WorkspaceHostSource.BodyOf(shortcuts, @"private static void RunRead\(string command\)");
        var cases = Regex.Matches(run, @"case ""(?<name>[A-Z]+)"":").Select(m => m.Groups["name"].Value).ToArray();
        Assert.Equal(RackCadShortcutRules.InlineReads, cases);
        foreach (var call in new[] { "new RackCadVariablesDoorCommands().ReadVariables()", "new RackCadRackDoorCommands().ReadSelectiveDesign()",
                     "new RackCadRackDoorCommands().ReadDesign()", "new RackCadPushBackDoorCommands().ReadPushBack()",
                     "new RackCadCantileverDoorCommands().ReadCantilever()", "new RackCadCamaDoorCommands().ReadCama()",
                     "new RackCadCabeceraDoorCommands().ReadCabecera()", // T7 cab
                     "new RackPropiedadesVentanaCommands().ReadProperties()" }) // I-95
            Assert.Contains(call, run);

        // The door: while a command asks, a read of the list is kept and noted, any other request refused as during any command; the hand
        // over to AutoCAD is never reached then.
        var port = WorkspaceHostSource.Code("src/RackCad.Plugin/VentanaRackCad/RackCadRackDoorPort.cs");
        var send = WorkspaceHostSource.BodyOf(port, @"private static RackCadClassicResult Send\(string text, Action<AcDocument> keep, Action drop\)");
        InOrder(send, "if (KeptInline(text, document, keep, out var inline)) return inline;", "document.CommandInProgress", "SendStringToExecute(");
        var inlinePort = WorkspaceHostSource.Code("src/RackCad.Plugin/VentanaRackCad/RackCadRackDoorPort.Shortcut.cs");
        var kept = WorkspaceHostSource.BodyOf(inlinePort, @"private static bool KeptInline\(");
        InOrder(kept, "if (inline == null) return false;", "RackCadShortcutRules.InlineReadOf(text)",
            "if (command == null || inline.Document != KeyOf(document) || inline.Commands.Count > 0)", "RackCadClassicStatus.Busy", "keep(document);",
            "inline.Commands.Add(command);", "RackCadClassicResult.Started()");
        Assert.DoesNotMatch(new Regex(@"LockDocument|StartTransaction|SendStringToExecute|\[CommandMethod"), inlinePort);
        var collect = WorkspaceHostSource.BodyOf(inlinePort, @"internal static IReadOnlyList<string> CollectInlineReads\(");
        InOrder(collect, "_inlineReads = collected;", "ask();", "finally", "_inlineReads = null;");
    }

    // I-95 (G5): a click in the drawing opens the editor of ANY system the window offers to edit, and its read is no command.
    [Fact]
    public void AClickReadsEverySystemOfTheWindowWithNoCommand()
    {
        var folder = System.IO.Path.Combine(WorkspaceHostSource.RepoRoot(), "src", "RackCad.UI", "VentanaRackCad");
        var offers = System.IO.Directory.GetFiles(folder, "RackCadWindowViewModel*.cs")
            .SelectMany(path => Regex.Matches(WorkspaceHostSource.CodeOnly(System.IO.File.ReadAllText(path)), @"public bool Show(\w+)Offer\b").Select(m => m.Groups[1].Value))
            .Distinct().OrderBy(name => name, StringComparer.Ordinal).ToList();
        Assert.Equal(new[] { "Cabecera", "Cama", "Cantilever", "Dynamic", "Mezzanine", "PushBack", "Selective", "SteelBeam", "SteelColumn", "SteelFrame" }, offers);
        var click = WorkspaceHostSource.Code("src/RackCad.UI/VentanaRackCad/RackCadWindowViewModel.Click.cs");
        foreach (var name in offers) Assert.Contains("Show" + name + "Offer ? Edit" + name + "Here", click);

        var port = WorkspaceHostSource.Code("src/RackCad.Plugin/VentanaRackCad/RackCadRackDoorPort.Click.cs");
        InOrder(port, "!IsAtRest(document)", "CollectInlineReads(document, ask)", "if (active == null || !IsAtRest(active)) return;", "timer.Stop();",
            "RackCadWindowShortcuts.RunReadWithoutCommand(read)", "answered?.Invoke()", "timer.Start();");
        Assert.DoesNotMatch(new Regex(@"SendStringToExecute|LockDocument|StartTransaction|SetImpliedSelection|\[CommandMethod"), port);
    }

    // Correction 3 of the review: the guard of I-54 G7 reads the classic loop now; the path of the registered command (the rack of the
    // selection and the rack of the prompt) only reads: ForRead, nothing that writes, and one read of the reference.
    [Fact]
    public void TheRackOfTheCommandIsReadOnlyFromTheDataOfItsDefinition()
    {
        var shortcuts = WorkspaceHostSource.Code("src/RackCad.Plugin/RackCadWindowShortcuts.cs");
        var rackIdOf = WorkspaceHostSource.BodyOf(shortcuts, @"internal static string RackIdOf\(Document document, ObjectId referenceId\)");
        Assert.Equal(1, WorkspaceHostSource.Count(rackIdOf, @"\bInDocumentTransaction\s*\.\s*Run\s*\("));
        InOrder(rackIdOf, "InDocumentTransaction.Run(document,", "OpenMode.ForRead", "RackBlockData.Read(transaction, reference.BlockTableRecord)",
            "new RackEmbedStore().Deserialize(json)", "catch (System.Exception ex)");

        var window = WorkspaceHostSource.Code("src/RackCad.Plugin/RackLayoutCommands.Ventana.cs");
        var selected = WorkspaceHostSource.BodyOf(window, @"internal static List<WarehouseSelectedRack> SelectedRacks\(Document document\)");
        Assert.Equal(1, WorkspaceHostSource.Count(selected, @"\bStartTransaction\s*\("));
        Assert.Equal(1, WorkspaceHostSource.Count(selected, @"\bOpenMode\.ForRead\b"));

        foreach (var body in new[] { rackIdOf, selected, shortcuts })
        {
            Assert.DoesNotMatch(new Regex(@"OpenMode\.ForWrite|OpenMode\.ForNotify|\bUpgradeOpen\b|\bWrite\s*\(|\bAppendEntity\b|\bErase\s*\(|SetImpliedSelection"), body);
        }

        Assert.Equal(2, WorkspaceHostSource.Count(shortcuts, @"\bOpenMode\.ForRead\b|\bInDocumentTransaction\s*\.\s*Run\s*\(") ); // the one read of RackIdOf
    }

    // ------------------------------------------------------------------ B of the part: the palette stays on a screen (A-14 §3)

    private static readonly ScreenRect Primary = new(0, 0, 1920, 1040); // 1920 × 1080 with the taskbar
    private static readonly ScreenRect Second = new(1920, 0, 2560, 1400); // a second monitor to the right, of another scaling (in pixels)

    // I-80 (H175) corrects the rule: the title bar of a palette is vertical, so a strip of 32 at its top is not what the user drags, and 120 of
    // width is not a window the user can use. The cases of the rule are in RackCadPlacementTests; these are the ones T6 fixed.
    private static ScreenRect? Kept(ScreenRect palette, IReadOnlyList<ScreenRect> areas, ScreenRect primary)
    {
        var all = areas.Contains(primary) ? areas : areas.Append(primary);
        var monitors = all.Select((a, i) => new RackCadMonitor("M" + i, a, a, a == primary)).ToList();
        var left = RackCadPalettePlacement.KeepOnScreen(palette, true, 1, monitors);
        Assert.Equal(left, RackCadPalettePlacement.KeepOnScreen(palette, false, 1, monitors)); // the same on either side in all of these
        return left;
    }

    [Fact]
    public void APaletteWhoseTitleIsOnAScreenAndThatFitsStaysWhereItIs()
    {
        var areas = new[] { Primary, Second };
        Assert.Null(Kept(new ScreenRect(100, 100, 600, 600), areas, Primary));
        Assert.Null(Kept(new ScreenRect(2200, 50, 900, 1200), areas, Primary)); // on the second monitor
        Assert.Null(Kept(new ScreenRect(1700, 10, 600, 600), areas, Primary)); // across both
        Assert.Null(Kept(new ScreenRect(100, 600, 600, 600), areas, Primary)); // its bottom below the screen: still reachable
        Assert.Null(Kept(new ScreenRect(100, -20, 600, 600), new[] { Primary }, Primary)); // I-80: 20 above the screen, with its title bar at hand
    }

    [Fact]
    public void APaletteOffTheScreensGoesBackToThePrimaryOneCutToIt()
    {
        // SM-03: the second monitor is gone; the palette was on it.
        Assert.Equal(new ScreenRect(80, 80, 600, 600), Kept(new ScreenRect(2200, 50, 600, 600), new[] { Primary }, Primary));
        // Too little of it at the left edge.
        Assert.Equal(new ScreenRect(80, 80, 600, 600), Kept(new ScreenRect(-500, 10, 600, 600), new[] { Primary }, Primary));
        Assert.Equal(new ScreenRect(80, 80, 600, 600), Kept(new ScreenRect(-450, 10, 600, 600), new[] { Primary, Second }, Primary)); // I-80: 150 of 600
        // Saved larger than the primary work area (it was on the big second monitor): cut to the area, and as near the corner as fits.
        Assert.Equal(new ScreenRect(0, 0, 1920, 1040), Kept(new ScreenRect(2000, 0, 2400, 1300), new[] { Primary }, Primary));
        Assert.Equal(new ScreenRect(80, 0, 1800, 1040), Kept(new ScreenRect(2000, 0, 1800, 1300), new[] { Primary }, Primary));
    }

    [Fact]
    public void APaletteLargerThanTheScreenThatHoldsItsTitleIsCutToItThere()
    {
        var areas = new[] { Primary, Second };
        // On the primary, taller than its work area: cut and moved inside it, left where it was.
        Assert.Equal(new ScreenRect(300, 0, 600, 1040), Kept(new ScreenRect(300, 200, 600, 1300), areas, Primary));
        // On the second, wider than it: cut to it.
        Assert.Equal(new ScreenRect(1920, 100, 2560, 800), Kept(new ScreenRect(2000, 100, 3000, 800), areas, Primary));
        // A primary area that is not first in the list, and empty areas, count as they are.
        Assert.Null(Kept(new ScreenRect(100, 100, 600, 600), new[] { new ScreenRect(0, 0, 0, 0), Second }, Primary));
        Assert.Null(Kept(new ScreenRect(100, 100, 600, 600), Array.Empty<ScreenRect>(), default));
    }

    private static void InOrder(string body, params string[] steps)
    {
        var at = -1;
        foreach (var step in steps)
        {
            var next = body.IndexOf(step, at + 1, StringComparison.Ordinal);
            Assert.True(next > at, "out of order or missing: " + step);
            at = next;
        }
    }
}
