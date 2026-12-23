#nullable enable
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using RackCad.Application.Catalogs;
using RackCad.Application.Drawing;
using RackCad.Application.Geometry;
using RackCad.Application.Systems.Cantilever;
using RackCad.Application.Systems.Dynamic;
using RackCad.Application.Systems.PushBack;
using RackCad.Application.Systems.Selective;
using RackCad.Application.Systems.Shared;
using RackCad.Application.VentanaRackCad;
using RackCad.Domain.Systems.Cantilever;
using RackCad.Domain.Systems.Dynamic;
using RackCad.Domain.Systems.PushBack;
using RackCad.Domain.Systems.Selective;
using RackCad.Domain.Systems.Shared;
using Xunit;

namespace RackCad.Tests;

// I-92 (V06): the lateral cuts that draw the same, grouped in the panel «Insertar vista…», and «Solo los distintos». Pure: no WPF, no
// AutoCAD. The groups are proved against the plans the Plugin inserts, with an oracle independent of the fingerprint.
public class I92CutEquivalenceTests
{
    private static readonly RackViewAddress Planta = RackViewAddress.Whole(DimensionViewKind.Planta);
    private static readonly RackViewAddress Fondo = RackViewAddress.Fondo(0);
    private static RackViewAddress P(int number) => RackViewAddress.Post(number - 1);
    private static RackViewAddress S(int number) => RackViewAddress.Station(number - 1);

    // Six posts: A = posts 1, 3, 6 (not contiguous), B = posts 2, 5, post 4 alone.
    private static RackViewInsertChoice Choice(params string?[] signatures)
    {
        var options = new List<RackViewInsertOption> { new("Frontal · fondo 1 · lado izquierdo", Fondo) };
        for (var i = 0; i < signatures.Length; i++) options.Add(new RackViewInsertOption("Lateral · poste " + (i + 1), P(i + 1), signatures[i]));
        options.Add(new RackViewInsertOption("Planta", Planta));
        return new RackViewInsertChoice(RackSystemKind.SelectiveRack, options);
    }

    private static RackViewInsertChoice SixPosts() => Choice("a", "b", "a", "c", "b", "a");

    private static IReadOnlyList<int> Numbers(IEnumerable<RackViewAddress> addresses) => addresses.Select(a => a.Variant.Index + 1).ToList();

    // ------------------------------------------------------------------ the choice

    [Fact]
    public void CutsWithTheSameFingerprintFormLetteredGroupsInTheirNaturalOrderAndAUniqueCutIsInNone()
    {
        var choice = SixPosts();
        Assert.Equal(2, choice.CutGroups.Count);
        Assert.Equal("A", choice.CutGroups[0].Letter);
        Assert.Equal(new[] { 1, 3, 6 }, Numbers(choice.CutGroups[0].Members));
        Assert.Equal("B", choice.CutGroups[1].Letter);
        Assert.Equal(new[] { 2, 5 }, Numbers(choice.CutGroups[1].Members));
        Assert.Null(choice.CutGroupOf(P(4)));
        Assert.Null(choice.CutGroupOf(Fondo)); // a frontal is never a cut
        Assert.True(choice.HasEquivalentCuts);
    }

    [Fact]
    public void ACutWithoutFingerprintIsNeverGroupedNotEvenWithAnotherOneWithout()
    {
        var choice = Choice(null, null, "a", "");
        Assert.False(choice.HasEquivalentCuts);
        Assert.Equal(new[] { 1, 2, 4 }, Numbers(choice.UnprovedCuts));
        Assert.True(choice.MarkDistinctCuts()); // without groups it marks every cut, as «Todos los postes»
        Assert.Equal(new[] { P(1), P(2), P(3), P(4) }, choice.ToInsert);
    }

    [Fact]
    public void SoloLosDistintosMarksTheFirstCutOfEachGroupAndEveryUniqueCutInTheirNaturalOrder()
    {
        var choice = SixPosts();
        choice.Mark(Planta);
        Assert.True(choice.CanMarkDistinctCuts);
        Assert.True(choice.MarkDistinctCuts());
        Assert.Equal(new[] { Planta, P(1), P(2), P(4) }, choice.ToInsert);
        Assert.False(choice.CanMarkDistinctCuts);
        Assert.False(choice.MarkDistinctCuts());
    }

    [Fact]
    public void SoloLosDistintosKeepsTheRepresentativeAlreadyChosenAndTheOrderOfTheOtherViews()
    {
        var choice = SixPosts();
        choice.Mark(Fondo);
        choice.Mark(P(6));  // A, chosen by hand
        choice.Mark(P(3));  // A again
        choice.Mark(Planta);
        choice.Mark(P(5));  // B
        Assert.True(choice.MarkDistinctCuts());
        // P(3) leaves (it repeats P(6)); P(5) stays as the cut of B; the unique P(4) is added at the end. Nothing else moves.
        Assert.Equal(new[] { Fondo, P(6), Planta, P(5), P(4) }, choice.ToInsert);
    }

    [Fact]
    public void TheSecondEquivalentCanStillBeMarkedByHandAndTodosLosPostesStillMarksEveryCut()
    {
        var choice = SixPosts();
        choice.MarkDistinctCuts();
        Assert.True(choice.Toggle(P(3))); // the individual choice is kept
        Assert.Equal(new[] { P(1), P(2), P(4), P(3) }, choice.ToInsert);
        Assert.True(choice.MarkAllCuts());
        Assert.Equal(6, choice.ToInsert.Count(RackViewInsertChoice.IsIndexedCut));
        Assert.True(choice.UnmarkAllCuts());
        Assert.Empty(choice.ToInsert);
    }

    [Fact]
    public void WithOnlyMissingAGroupWithACutInTheDrawingAddsNoneAndAUniqueCutInTheDrawingIsHeldBack()
    {
        var choice = SixPosts();
        choice.Know(new[] { P(3), P(4) });
        Assert.True(choice.SetOnlyMissing(true));
        Assert.True(choice.MarkDistinctCuts());
        Assert.Equal(new[] { P(2) }, choice.ToInsert); // A has P(3) drawn, P(4) is drawn, only B is missing

        // Off, the drawing no longer holds anything back: A gets its first cut and P(4) is placed again.
        Assert.True(choice.SetOnlyMissing(false));
        Assert.True(choice.MarkDistinctCuts());
        Assert.Equal(new[] { P(2), P(1), P(4) }, choice.ToInsert);
    }

    [Fact]
    public void WithOnlyMissingACutMarkedByHandInAGroupAlreadyDrawnStaysAsTheChoiceOfTheUser()
    {
        // S-2: the group adds none, but a cut the user marked is an individual choice and stays (its repeats still leave).
        var choice = SixPosts();
        choice.Know(new[] { P(3) });
        Assert.True(choice.SetOnlyMissing(true));
        choice.Mark(P(1));
        choice.Mark(P(6));
        Assert.True(choice.MarkDistinctCuts());
        Assert.Equal(new[] { P(1), P(2), P(4) }, choice.ToInsert);
    }

    [Fact]
    public void FreeTextCannotMakeTwoDifferentPiecesReadTheSame()
    {
        Assert.NotEqual(Sig(Piece(p => { p.Text = "a|b"; p.DimensionStyleName = "c"; })), Sig(Piece(p => { p.Text = "a"; p.DimensionStyleName = "b|c"; })));
        Assert.NotEqual(Sig(Piece(p => p.Text = null)), Sig(Piece(p => p.Text = "")));
    }

    [Fact]
    public void TheGroupsAreWorkedOutAgainWhenTheDraftChangesAndTheMarksStay()
    {
        var choice = SixPosts();
        choice.MarkDistinctCuts();
        choice.Follow(new[]
        {
            new RackViewInsertOption("Lateral · poste 1", P(1), "a"),
            new RackViewInsertOption("Lateral · poste 2", P(2), "a"),
            new RackViewInsertOption("Lateral · poste 3", P(3), "a"),
            new RackViewInsertOption("Lateral · poste 4", P(4), "d"),
        });
        Assert.Single(choice.CutGroups);
        Assert.Equal(new[] { 1, 2, 3 }, Numbers(choice.CutGroups[0].Members));
        Assert.Equal(new[] { P(1), P(2), P(4) }, choice.ToInsert); // nothing moved by itself
        Assert.True(choice.MarkDistinctCuts());
        Assert.Equal(new[] { P(1), P(4) }, choice.ToInsert); // P(2) now repeats P(1)
    }

    [Fact]
    public void AGoneCutIsLeftAloneBySoloLosDistintos()
    {
        var choice = SixPosts();
        choice.Mark(P(4));
        choice.Follow(new[] { new RackViewInsertOption("Lateral · poste 1", P(1), "a"), new RackViewInsertOption("Lateral · poste 2", P(2), "a") });
        Assert.True(choice.HasGone);
        Assert.True(choice.MarkDistinctCuts());
        Assert.Equal(new[] { P(4), P(1) }, choice.Order.Select(e => e.Address));
    }

    // ------------------------------------------------------------------ the texts

    [Fact]
    public void TheTextsCallPostsAndStationsByTheirNumbersAndJoinRuns()
    {
        Assert.Equal("postes 1, 4 a 7 y 9", RackCutEquivalenceText.Numbers(new[] { P(9), P(1), P(5), P(4), P(6), P(7) }));
        Assert.Equal("postes 2 y 3", RackCutEquivalenceText.Numbers(new[] { P(2), P(3) }));
        Assert.Equal("poste 3", RackCutEquivalenceText.Numbers(new[] { P(3) }));
        Assert.Equal("estaciones 2 a 4", RackCutEquivalenceText.Numbers(new[] { S(2), S(3), S(4) }));

        var choice = SixPosts();
        Assert.Equal("igual que los postes 3 y 6", RackCutEquivalenceText.SameAs(choice, P(1)));
        Assert.Equal("igual que el poste 2", RackCutEquivalenceText.SameAs(choice, P(5)));
        Assert.Equal(string.Empty, RackCutEquivalenceText.SameAs(choice, P(4)));
        Assert.Equal("Se dibujan iguales: A, postes 1, 3 y 6; B, postes 2 y 5. El otro corte es distinto.", RackCutEquivalenceText.Describe(choice));

        Assert.Equal("Cada corte se dibuja distinto.", RackCutEquivalenceText.Describe(Choice("a", "b")));
        Assert.Equal("No se pudo comprobar si los cortes se dibujan iguales: elígelos uno a uno.", RackCutEquivalenceText.Describe(Choice(null, null)));
        Assert.Equal("Se dibujan iguales: A, postes 1 y 2. No se pudo comprobar el dibujo del poste 3: queda aparte.",
            RackCutEquivalenceText.Describe(Choice("a", "a", null)));
        Assert.Equal("Se dibujan iguales: A, postes 1 y 2. No se pudo comprobar el dibujo de los postes 3 y 4: quedan aparte.",
            RackCutEquivalenceText.Describe(Choice("a", "a", null, null)));
        Assert.Equal(string.Empty, RackCutEquivalenceText.Describe(Choice("a")));

        var stations = new RackViewInsertChoice(RackSystemKind.Cantilever, new[]
        {
            new RackViewInsertOption("Lateral · estación 1", S(1), "x"), new RackViewInsertOption("Lateral · estación 2", S(2), "x"),
        });
        Assert.Equal("igual que la estación 2", RackCutEquivalenceText.SameAs(stations, S(1)));
        var unprovedStations = new RackViewInsertChoice(RackSystemKind.Cantilever, new[]
        {
            new RackViewInsertOption("Lateral · estación 1", S(1), "x"), new RackViewInsertOption("Lateral · estación 2", S(2)),
            new RackViewInsertOption("Lateral · estación 3", S(3)),
        });
        Assert.Equal("Cada corte se dibuja distinto. No se pudo comprobar el dibujo de las estaciones 2 y 3: quedan aparte.",
            RackCutEquivalenceText.Describe(unprovedStations));
    }

    // ------------------------------------------------------------------ the fingerprint: any drawn field makes another cut

    private static HeaderBlockInstance Piece(Action<HeaderBlockInstance>? change = null)
    {
        var piece = new HeaderBlockInstance
        {
            Role = HeaderBlockRole.Beam, PieceId = "LARG", BlockName = "LARG_L", View = "LATERAL",
            Insertion = new Point2D(1.0, 2.0), ConnectionAnchor = new Point2D(1.0, 2.0),
        };
        piece.DynamicParameters["PERALTE"] = 4.0;
        change?.Invoke(piece);
        return piece;
    }

    private static string? Sig(HeaderBlockInstance loose, IReadOnlyList<HeaderGroup>? headers = null)
        => RackCutSignature.Of(new HeaderRunPlan(headers ?? Array.Empty<HeaderGroup>(), new[] { loose }));

    [Fact]
    public void EveryFieldTheDrawerReadsChangesTheFingerprint()
    {
        var reference = Sig(Piece());
        Assert.Equal(reference, Sig(Piece()));
        Assert.Equal(reference, Sig(Piece(p => { p.DynamicParameters.Remove("PERALTE"); p.DynamicParameters["peralte"] = 4.0; }))); // case-insensitive names

        var changes = new (string Field, Action<HeaderBlockInstance> Change)[]
        {
            ("Role", p => p.Role = HeaderBlockRole.Tope), ("PieceId", p => p.PieceId = "OTRO"), ("BlockName", p => p.BlockName = "OTRO"),
            ("View", p => p.View = "PLANTA"), ("Insertion", p => p.Insertion = new Point2D(1.0, 2.0000001)),
            ("Anchor", p => p.ConnectionAnchor = new Point2D(1.5, 2.0)), ("Rotation", p => p.RotationRadians = 0.1),
            ("MirroredX", p => p.MirroredX = true), ("MirroredY", p => p.MirroredY = true), ("Parameter", p => p.DynamicParameters["PERALTE"] = 5.0),
            ("NewParameter", p => p.DynamicParameters["LONGITUD"] = 1.0), ("Text", p => p.Text = "2"), ("TextHeight", p => p.TextHeight = 3.0),
            ("DimensionOffset", p => p.DimensionOffset = -6.0), ("DimensionStyle", p => p.DimensionStyleName = "ESTILO"),
        };
        foreach (var (field, change) in changes) Assert.True(reference != Sig(Piece(change)), field);

        // A nested header: its pieces and its placements count; its NAME (the name of the nested block) does not.
        HeaderGroup Header(string name, double x, bool mirrored) => new(name, new[] { Piece() }, new[] { new HeaderPlacement(x, mirrored) });
        var nested = Sig(Piece(), new[] { Header("CORTE_2_H1", 0.0, false) });
        Assert.Equal(nested, Sig(Piece(), new[] { Header("CORTE_7_H1", 0.0, false) }));
        Assert.NotEqual(nested, Sig(Piece(), new[] { Header("CORTE_2_H1", 1.0, false) }));
        Assert.NotEqual(nested, Sig(Piece(), new[] { Header("CORTE_2_H1", 0.0, true) }));
        Assert.NotEqual(nested, reference);
    }

    // ------------------------------------------------------------------ the systems, against the plans the Plugin inserts

    private static readonly RackCatalog Catalog = DimensionViewScenarios.Catalog;

    // The independent oracle: two plans draw the same when their flattened instances, every field written out, are the same multiset.
    private static IReadOnlyList<string> Drawn(HeaderRunPlan plan)
        => plan.Flatten().Instances
            .Concat(plan.Headers.SelectMany(h => h.Instances.Where(i => !string.IsNullOrEmpty(i.Text))))
            .Select(i => string.Join(";", i.Role, i.PieceId, i.BlockName, i.View, Fmt(i.Insertion.X), Fmt(i.Insertion.Y), Fmt(i.ConnectionAnchor.X),
                Fmt(i.ConnectionAnchor.Y), Fmt(i.RotationRadians), i.MirroredX, i.MirroredY, i.Text, Fmt(i.TextHeight), Fmt(i.DimensionOffset),
                i.DimensionStyleName, string.Join(",", i.DynamicParameters.OrderBy(p => p.Key, StringComparer.OrdinalIgnoreCase).Select(p => p.Key.ToUpperInvariant() + "=" + Fmt(p.Value)))))
            .OrderBy(s => s, StringComparer.Ordinal).ToList();

    private static string Fmt(double v) => v.ToString("R", CultureInfo.InvariantCulture);

    private static void AssertGroupsAreTheDrawnEquality<T>(IReadOnlyDictionary<RackViewAddress, string> signatures, IReadOnlyDictionary<RackViewAddress, T> plans,
        Func<T, IReadOnlyList<string>> drawn)
    {
        Assert.Equal(plans.Keys.OrderBy(a => a.Variant.Index), signatures.Keys.OrderBy(a => a.Variant.Index));
        foreach (var a in plans.Keys)
        foreach (var b in plans.Keys)
            Assert.True(drawn(plans[a]).SequenceEqual(drawn(plans[b])) == (signatures[a] == signatures[b]), a + " / " + b);
    }

    private static IReadOnlyList<IReadOnlyList<int>> GroupsOf(IReadOnlyDictionary<RackViewAddress, string> signatures)
    {
        var kind = signatures.Keys.Any(a => a.Variant.Kind == RackViewVariantKind.Station) ? RackSystemKind.Cantilever : RackSystemKind.SelectiveRack;
        var choice = new RackViewInsertChoice(kind,
            signatures.Select(p => new RackViewInsertOption("Lateral · " + p.Key.Variant.Kind + " " + (p.Key.Variant.Index + 1), p.Key, p.Value)));
        return choice.CutGroups.Select(g => Numbers(g.Members)).ToList();
    }

    private static SelectiveRackSystem SelectiveOf(bool numberFronts, params int[] levelsPerBay)
    {
        var design = DimensionViewScenarios.SelectiveDesign(DimensionDetail.Detailed, false);
        design.NumberFronts = numberFronts;
        design.Bays.Clear();
        foreach (var levels in levelsPerBay)
        {
            var bay = new SelectiveBayDesign();
            for (var l = 0; l < levels; l++)
                bay.Levels.Add(new SelectiveCell
                {
                    Pallet = new Tarima { Frente = 42.0, Alto = 60.0 }, PalletCount = 2,
                    BeamId = TestCatalogIds.Profiles.Beams.SelectiveThreeRivet, BeamPeralte = 4.0
                });
            design.Bays.Add(bay);
        }

        var system = new SelectiveGeometryResolver().Resolve(design, Catalog);
        system.Name = DimensionViewScenarios.RackName;
        return system;
    }

    // Twenty-nine frentes, thirty posts: each post carries the levels of its frentes, so it draws as the taller of its two neighbours.
    private static readonly int[] ThreeKinds = { 2, 2, 2, 2, 2, 4, 4, 4, 2, 2, 2, 3, 3, 3, 3, 2, 2, 4, 4, 3, 3, 3, 2, 2, 2, 2, 2, 2, 2 };

    [Fact]
    public void SelectivoThirtyCutsInThreeNonContiguousGroupsAndTheirThreeRepresentatives()
    {
        var system = SelectiveOf(false, ThreeKinds);
        var cuts = new SelectiveLateralBuilder().Cortes(system, Catalog);
        Assert.Equal(30, cuts.Count);
        var signatures = RackCutSignatures.Selective(system, Catalog);
        var plans = cuts.ToDictionary(c => RackViewAddress.Post(c.PostIndex), c => SelectiveLateralBuilder.CortePlan(c, Catalog, "x"));
        AssertGroupsAreTheDrawnEquality(signatures, plans, Drawn);

        var groups = GroupsOf(signatures);
        Assert.Equal(3, groups.Count);
        Assert.Equal(new[] { 1, 2, 3, 4, 5, 10, 11, 17, 24, 25, 26, 27, 28, 29, 30 }, groups[0]);
        Assert.Equal(new[] { 6, 7, 8, 9, 18, 19, 20 }, groups[1]);
        Assert.Equal(new[] { 12, 13, 14, 15, 16, 21, 22, 23 }, groups[2]);

        var choice = new RackViewInsertChoice(RackSystemKind.SelectiveRack, RackCutSignatures.Attach(SelectiveDoorInsertion.ViewOptions(system, Catalog)
            .Select(o => new RackViewInsertOption(o.Label, o.Address)), signatures));
        Assert.True(choice.MarkDistinctCuts());
        Assert.Equal(new[] { P(1), P(6), P(12) }, choice.ToInsert);
    }

    [Fact]
    public void SelectivoASingleDifferentCutStaysAlone()
    {
        var system = SelectiveOf(false, 4, 4, 3, 3, 4, 4);
        var signatures = RackCutSignatures.Selective(system, Catalog);
        Assert.Equal(new[] { new[] { 1, 2, 3, 5, 6, 7 } }, GroupsOf(signatures).Select(g => g.ToArray()));
        var cuts = new SelectiveLateralBuilder().Cortes(system, Catalog);
        AssertGroupsAreTheDrawnEquality(signatures, cuts.ToDictionary(c => RackViewAddress.Post(c.PostIndex), c => SelectiveLateralBuilder.CortePlan(c, Catalog, "x")), Drawn);
    }

    // ------------------------------------------------------------------ I-92 D-1 (Owner, 2026-12-22): «Numerar frentes»
    // The post number each corte draws with «Numerar frentes» does not tell two cortes apart. It is still drawn, each corte with its
    // own; every other text (level numbers, the rack name), every cota and every piece still counts.

    private static IReadOnlyDictionary<RackViewAddress, HeaderRunPlan> Plans(SelectiveRackSystem system)
        => new SelectiveLateralBuilder().Cortes(system, Catalog).ToDictionary(c => RackViewAddress.Post(c.PostIndex), c => SelectiveLateralBuilder.CortePlan(c, Catalog, "x"));

    // Independent oracle (it does not use SelectiveCorte.FrontNumber): what a numbered corte draws is what the same corte draws
    // unnumbered plus ONE line, which this returns.
    private static string OnlyOneLineMore(HeaderRunPlan numbered, HeaderRunPlan plain)
    {
        var extra = Drawn(numbered).ToList();
        foreach (var line in Drawn(plain)) Assert.True(extra.Remove(line), "the numbered corte lost: " + line);
        return Assert.Single(extra);
    }

    private static RackViewInsertChoice SelectiveChoice(SelectiveRackSystem system)
        => new(RackSystemKind.SelectiveRack, RackCutSignatures.Attach(SelectiveDoorInsertion.ViewOptions(system, Catalog)
            .Select(o => new RackViewInsertOption(o.Label, o.Address)), RackCutSignatures.Selective(system, Catalog)));

    [Fact]
    public void D1WithNumberedFrentesTheCutsGroupExactlyAsWithoutAndEachOneStillDrawsItsOwnNumber()
    {
        var numbered = SelectiveOf(true, ThreeKinds);
        var plain = SelectiveOf(false, ThreeKinds);
        Assert.True(numbered.NumberLevels && numbered.DrawRackName); // the other texts are on, and keep counting
        var numberedPlans = Plans(numbered);
        var plainPlans = Plans(plain);
        Assert.Equal(30, numberedPlans.Count);
        foreach (var (address, plan) in numberedPlans)
        {
            var own = OnlyOneLineMore(plan, plainPlans[address]);
            Assert.StartsWith(HeaderBlockRole.Annotation + ";", own);
            Assert.Contains(";False;" + (address.Variant.Index + 1).ToString(CultureInfo.InvariantCulture) + ";", own); // its own post number
        }

        var signatures = RackCutSignatures.Selective(numbered, Catalog);
        Assert.Equal(30, signatures.Count);
        Assert.All(signatures.Values, Assert.NotNull);
        // The groups are the drawn equality of the cortes once their own numbers are set aside: the same three groups as without.
        AssertGroupsAreTheDrawnEquality(signatures, plainPlans, Drawn);
        var groups = GroupsOf(signatures);
        Assert.Equal(GroupsOf(RackCutSignatures.Selective(plain, Catalog)), groups);
        Assert.Equal(new[] { 1, 2, 3, 4, 5, 10, 11, 17, 24, 25, 26, 27, 28, 29, 30 }, groups[0]);
        Assert.Equal(new[] { 6, 7, 8, 9, 18, 19, 20 }, groups[1]);
        Assert.Equal(new[] { 12, 13, 14, 15, 16, 21, 22, 23 }, groups[2]);
        // The label still counts by its place: a numbered corte never reads as the same corte unnumbered.
        Assert.NotEqual(RackCutSignatures.Selective(plain, Catalog)[P(1)], signatures[P(1)]);

        var choice = SelectiveChoice(numbered);
        Assert.True(choice.MarkDistinctCuts());
        Assert.Equal(new[] { P(1), P(6), P(12) }, choice.ToInsert);
    }

    [Fact]
    public void D1ANumberedCutThatDrawsAnythingElseDifferentStaysAlone()
    {
        var system = SelectiveOf(true, 4, 4, 3, 3, 4, 4);
        var signatures = RackCutSignatures.Selective(system, Catalog);
        Assert.Equal(new[] { new[] { 1, 2, 3, 5, 6, 7 } }, GroupsOf(signatures).Select(g => g.ToArray()));
        AssertGroupsAreTheDrawnEquality(signatures, Plans(SelectiveOf(false, 4, 4, 3, 3, 4, 4)), Drawn);
        // Posts 2 and 3 carry the four levels of the taller frente, post 1 only two: numbered, exactly the drawn equality of the cortes.
        var short2 = RackCutSignatures.Selective(SelectiveOf(true, 2, 4), Catalog);
        AssertGroupsAreTheDrawnEquality(short2, Plans(SelectiveOf(false, 2, 4)), Drawn);
        Assert.Equal(new[] { new[] { 2, 3 } }, GroupsOf(short2).Select(g => g.ToArray()));
    }

    [Fact]
    public void D1TheRepresentativeTheUserChoseStaysAndIsDrawnWithItsOwnNumberUnderItsOwnAddress()
    {
        var system = SelectiveOf(true, ThreeKinds);
        var choice = SelectiveChoice(system);
        choice.Mark(P(26));
        choice.Mark(P(20));
        choice.Mark(P(7));
        Assert.True(choice.MarkDistinctCuts());
        // A keeps 26, B keeps 20 (the first of its marks in the order) and lets 7 go, C gets its first cut.
        Assert.Equal(new[] { P(26), P(20), P(12) }, choice.ToInsert);

        // The representative is drawn as itself: its own number, not the number of the first cut of its group.
        var texts = Plans(system)[P(26)].Flatten().Instances.Where(i => i.Role == HeaderBlockRole.Annotation).Select(i => i.Text).ToList();
        Assert.Contains("26", texts);
        Assert.DoesNotContain("26", Plans(system)[P(1)].Flatten().Instances.Select(i => i.Text)); // the first of A draws its own, not this one
        var own = new SelectiveLateralBuilder().Cortes(system, Catalog).Single(c => c.PostIndex == 25).FrontNumber;
        Assert.NotNull(own);
        Assert.Equal("26", own!.Text);
        // Every cut keeps its own individual option.
        choice.Mark(P(1));
        Assert.Contains(P(1), choice.ToInsert);
    }

    [Fact]
    public void D1WithOnlyMissingANumberedGroupWithACutInTheDrawingAddsNone()
    {
        var choice = SelectiveChoice(SelectiveOf(true, ThreeKinds));
        choice.Know(new[] { P(3), P(19) }); // A and B already have a cut in the drawing
        Assert.True(choice.SetOnlyMissing(true));
        Assert.True(choice.MarkDistinctCuts());
        Assert.Equal(new[] { P(12) }, choice.ToInsert);

        Assert.True(choice.SetOnlyMissing(false));
        Assert.True(choice.MarkDistinctCuts());
        Assert.Equal(new[] { P(12), P(1), P(6) }, choice.ToInsert);
    }

    [Fact]
    public void D1TwoFondosNumberedCompareEveryFondoAndLeaveOutOnlyTheOneNumberOfTheCut()
    {
        var numbered = DimensionViewScenarios.Selective(DimensionDetail.Detailed, true, Catalog);
        var plain = DimensionViewScenarios.Selective(DimensionDetail.Detailed, true, Catalog);
        numbered.NumberFronts = true;
        plain.NumberFronts = false;
        var numberedPlans = Plans(numbered);
        var plainPlans = Plans(plain);
        Assert.True(numberedPlans.Count >= 2);
        foreach (var (address, plan) in numberedPlans) OnlyOneLineMore(plan, plainPlans[address]); // one number per cut, not one per fondo

        var signatures = RackCutSignatures.Selective(numbered, Catalog);
        Assert.All(signatures.Values, Assert.NotNull);
        AssertGroupsAreTheDrawnEquality(signatures, plainPlans, Drawn);
        Assert.Equal(GroupsOf(RackCutSignatures.Selective(plain, Catalog)), GroupsOf(signatures));
    }

    [Fact]
    public void D1NumberedWithoutRackNameNorLevelNumbersTheHeightOfTheCutStillSeparatesIt()
    {
        // Without the other texts, the number is the only label; its place (over the post) still tells a lower post apart.
        SelectiveRackSystem Bare(bool numberFronts)
        {
            var system = SelectiveOf(numberFronts, 4, 4, 3, 3, 4, 4);
            system.DrawRackName = false;
            system.NumberLevels = false;
            return system;
        }

        var numbered = Bare(true);
        var plainPlans = Plans(Bare(false));
        foreach (var (address, plan) in Plans(numbered)) OnlyOneLineMore(plan, plainPlans[address]);
        var signatures = RackCutSignatures.Selective(numbered, Catalog);
        AssertGroupsAreTheDrawnEquality(signatures, plainPlans, Drawn);
        Assert.Equal(new[] { new[] { 1, 2, 3, 5, 6, 7 } }, GroupsOf(signatures).Select(g => g.ToArray()));
    }

    private static HeaderBlockInstance Text(string text, double y = 100.0, double height = 4.0)
        => new() { Role = HeaderBlockRole.Annotation, View = "LATERAL", Text = text, TextHeight = height, Insertion = new Point2D(0.0, y), ConnectionAnchor = new Point2D(0.0, y) };

    private static string? WithOwn(HeaderBlockInstance own, params HeaderBlockInstance[] others)
        => RackCutSignature.Of(new HeaderRunPlan(new List<HeaderGroup>(), others.Prepend(own).ToList()), own);

    [Fact]
    public void D1OnlyTheTextOfThatVeryLabelIsLeftOutAndNoTextIsDroppedForLookingLikeANumber()
    {
        var reference = WithOwn(Text("7"), Text("3", 50.0));
        Assert.NotNull(reference);
        Assert.Equal(reference, WithOwn(Text("8"), Text("3", 50.0)));        // the own number: its text does not count
        Assert.Equal(reference, WithOwn(Text("Rack A"), Text("3", 50.0)));   // whatever it reads
        Assert.NotEqual(reference, WithOwn(Text("7", y: 101.0), Text("3", 50.0)));     // its place counts
        Assert.NotEqual(reference, WithOwn(Text("7", height: 5.0), Text("3", 50.0)));  // its height counts
        Assert.NotEqual(reference, WithOwn(Text("7"), Text("4", 50.0)));     // a level number is a text like any other
        Assert.NotEqual(reference, WithOwn(Text("7"), Text("3", 50.0), Text("9", 60.0))); // one text more
        // A text that reads like the own number, in the same place, is not it: it counts whole.
        Assert.NotEqual(WithOwn(Text("7"), Text("7", 120.0)), WithOwn(Text("8"), Text("8", 120.0)));
        Assert.Equal(WithOwn(Text("7"), Text("5", 120.0)), WithOwn(Text("8"), Text("5", 120.0)));
        // The mark that stands for the own number is no text: a real «#» reads differently.
        Assert.NotEqual(WithOwn(Text("7")), RackCutSignature.Of(new HeaderRunPlan(new List<HeaderGroup>(), new List<HeaderBlockInstance> { Text("#") })));
    }

    [Fact]
    public void D1ALabelThatIsNotInThePlanExactlyOnceProvesNothingAndNoLabelIsTheOldFingerprint()
    {
        var own = Text("7");
        var other = Text("7");
        Assert.Null(RackCutSignature.Of(new HeaderRunPlan(new List<HeaderGroup>(), new List<HeaderBlockInstance> { other }), own)); // found by reference only
        Assert.Null(RackCutSignature.Of(new HeaderRunPlan(new List<HeaderGroup>(), new List<HeaderBlockInstance> { own, own }), own));
        var plan = new HeaderRunPlan(new List<HeaderGroup>(), new List<HeaderBlockInstance> { own, Text("3", 50.0) });
        Assert.Equal(RackCutSignature.Of(plan), RackCutSignature.Of(plan, null));

        // Unnumbered, the Selectivo has no label to leave out and its fingerprints are those of the whole plan.
        var system = SelectiveOf(false, 4, 4, 3);
        var cuts = new SelectiveLateralBuilder().Cortes(system, Catalog);
        Assert.All(cuts, c => Assert.Null(c.FrontNumber));
        var signatures = RackCutSignatures.Selective(system, Catalog);
        Assert.All(cuts, c => Assert.Equal(RackCutSignature.Of(SelectiveLateralBuilder.CortePlan(c, Catalog, null)), signatures[RackViewAddress.Post(c.PostIndex)]));
    }

    [Fact]
    public void SelectivoTwoFondosCompareEveryFondoOfTheCut()
    {
        var system = DimensionViewScenarios.Selective(DimensionDetail.Detailed, true, Catalog);
        system.NumberFronts = false;
        var cuts = new SelectiveLateralBuilder().Cortes(system, Catalog);
        var signatures = RackCutSignatures.Selective(system, Catalog);
        AssertGroupsAreTheDrawnEquality(signatures, cuts.ToDictionary(c => RackViewAddress.Post(c.PostIndex), c => SelectiveLateralBuilder.CortePlan(c, Catalog, "x")), Drawn);
    }

    private static DynamicRackSystem DynamicOf(params (int Levels, int Deep)[] fronts)
    {
        var design = DimensionViewScenarios.DynamicDesign(DimensionDetail.Detailed, Catalog);
        design.Fronts.Clear();
        foreach (var (levels, deep) in fronts)
            design.Fronts.Add(new DynamicRackFrontDesign { PalletCount = 1, LoadLevels = levels, PalletsDeep = deep, DepthStartPosition = 1, FirstLevelHeight = 6.0 });
        var system = new DynamicRackSystemResolver(Catalog).Resolve(design).System;
        system.Name = DimensionViewScenarios.RackName;
        return system;
    }

    [Fact]
    public void DinamicoGroupsOnlyThePostsWhosePlanIsTheSame()
    {
        foreach (var system in new[] { DynamicOf((3, 6), (3, 6), (3, 6), (3, 6)), DynamicOf((3, 6), (2, 6), (3, 6), (3, 4)), DimensionViewScenarios.Dynamic(DimensionDetail.Detailed, Catalog) })
        {
            var cuts = new DynamicSystemLateralBuilder().Cortes(system, Catalog);
            var signatures = RackCutSignatures.Dynamic(system, Catalog);
            // The Plugin draws Cortes(...).Plan (RackViewBatchProducts.DynamicPlan).
            AssertGroupsAreTheDrawnEquality(signatures, cuts.ToDictionary(c => RackViewAddress.Post(c.PostIndex), c => c.Plan), Drawn);
        }

        Assert.NotEmpty(GroupsOf(RackCutSignatures.Dynamic(DynamicOf((3, 6), (3, 6), (3, 6), (3, 6)), Catalog)));
        Assert.Empty(GroupsOf(RackCutSignatures.Dynamic(DimensionViewScenarios.Dynamic(DimensionDetail.Detailed, Catalog), Catalog))); // the jagged one
    }

    [Fact]
    public void PushBackOfOneAndTwoWaysCompareThePlanThePluginBuildsForEachPost()
    {
        var single = DimensionViewScenarios.PushBackSingleSided(DimensionDetail.Detailed, Catalog);
        var composite = DimensionViewScenarios.PushBack(DimensionViewScenarios.PushBackCompositeDesign(DimensionDetail.Detailed), Catalog);
        foreach (var system in new[] { single, composite })
        {
            var builder = new PushBackSystemLateralBuilder();
            var cuts = builder.Cortes(system, Catalog);
            var signatures = RackCutSignatures.OfCortes(cuts);
            // The Plugin draws Build(system, catalog, post) (RackViewBatchProducts.PushBackPlan): the same plan as the one of the corte.
            var drawnPlans = cuts.ToDictionary(c => RackViewAddress.Post(c.PostIndex), c => builder.Build(system, Catalog, c.PostIndex));
            foreach (var cut in cuts) Assert.Equal(RackCutSignature.Of(drawnPlans[RackViewAddress.Post(cut.PostIndex)]), signatures[RackViewAddress.Post(cut.PostIndex)]);
            AssertGroupsAreTheDrawnEquality(signatures, drawnPlans, Drawn);
        }

        Assert.Empty(GroupsOf(RackCutSignatures.OfCortes(new PushBackSystemLateralBuilder().Cortes(single, Catalog)))); // fondos 6 and 3
        Assert.Equal(new[] { new[] { 1, 2, 3 } }, GroupsOf(RackCutSignatures.OfCortes(new PushBackSystemLateralBuilder().Cortes(composite, Catalog))).Select(g => g.ToArray()));
    }

    private static IReadOnlyList<string> Curves(CantileverViewPlan plan)
        => plan.Curves.Select(c => string.Join(";", c.Role, c.Kind, c.IsClosed, c.CircleDiameter?.ToString("R", CultureInfo.InvariantCulture),
                string.Join(" ", c.Points.Select(p => Fmt(p.X) + "," + Fmt(p.Y)))))
            .OrderBy(s => s, StringComparer.Ordinal).ToList();

    [Fact]
    public void CantileverGroupsTheStationsThatDrawTheSameAndAStationWithAnotherArmStaysAlone()
    {
        var draft = CantileverLinkedPropertyTests.Draft(stations: 4);
        Assert.Null(draft.WriteArm(new[] { new CantileverLineCell(2, 1, CantileverArmSide.PositiveY) }, CantileverArmField.CutLength, "48"));
        Assert.True(draft.IsResolved);
        var line = draft.Computation.Line;
        var signatures = RackCutSignatures.Cantilever(line, draft.GeometryFactory);
        // The Plugin draws CantileverViewPlanBuilder.Build(line, Lateral, geometry, station, PlantaVisibility) (RackViewBatchProducts.CantileverPlan).
        var plans = Enumerable.Range(0, line.Stations.Count).ToDictionary(RackViewAddress.Station,
            i => CantileverViewPlanBuilder.Build(line, CantileverViewKind.Lateral, draft.GeometryFactory, i, draft.Design.PlantaVisibility));
        foreach (var pair in plans) Assert.Equal(RackCutSignature.Of(pair.Value), signatures[pair.Key]);
        AssertGroupsAreTheDrawnEquality(signatures, plans, Curves);

        var groups = GroupsOf(signatures);
        Assert.Single(groups);
        Assert.DoesNotContain(3, groups[0]); // the station with the longer arm
        Assert.Equal(3, groups[0].Count);
    }

    [Fact]
    public void ASystemThatCannotBuildItsCutsGivesNoFingerprints()
    {
        Assert.Empty(RackCutSignatures.Selective(null!, Catalog));
        Assert.Empty(RackCutSignatures.Dynamic(null!, Catalog));
        Assert.Empty(RackCutSignatures.OfCortes(null));
        Assert.Empty(RackCutSignatures.Cantilever(null, null));
    }
}
