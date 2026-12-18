using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json.Nodes;
using RackCad.Application.Persistence;
using RackCad.Application.Systems.PickTower;
using RackCad.Application.VentanaRackCad;
using RackCad.Application.Workspace;
using RackCad.Domain.Systems.PickTower;
using Xunit;

namespace RackCad.Tests
{
    /// <summary>
    /// I-79 (Lote 5, decisions D-37 to D-43; Lote 7): the doors of a tower. The insertion refuses what cannot be drawn and says what it drew; the
    /// read opens only one tower whose views keep one design this version reads; the update redraws every view the tower has, erases the ones of a
    /// level or a front gone, keeps the name in blank and the custom properties, and refuses what would leave no view.
    /// </summary>
    public class PickTowerEditTests
    {
        private const string Id = "tor-1";

        private static readonly SessionId Session = new(7);

        private static PickTowerRack Example(string name = "Torre 3") => PickTowerExample.Create() with { Name = name };

        // The envelopes of a tower inserted with these views, as RACKTORREINSERTAR writes them.
        private static List<RackEmbedDocument> Inserted(PickTowerRack rack, PickTowerViewSet set = PickTowerViewSet.All, string name = "Torre 3", RackEmbedDocument source = null)
        {
            var design = PickTowerDesign.JsonOf(rack with { Name = name });
            return PickTowerViews.KeysOf(rack, set).Select(key => new RackEmbedStore().Deserialize(PickTowerDesign.PayloadOf(design, Id, name, key, source))).ToList();
        }

        private static PickTowerUpdateRequest Update(PickTowerRack rack) => new PickTowerUpdateRequest(5, Session, Id, rack);

        private static RackEmbedDocument Clone(RackEmbedDocument embed, Action<JsonObject> change)
        {
            var node = JsonNode.Parse(new RackEmbedStore().Serialize(embed))!.AsObject();
            change(node);
            return new RackEmbedStore().Deserialize(node.ToJsonString());
        }

        [Fact]
        public void TheWordsOfAViewGoThereAndBack()
        {
            var keys = PickTowerViews.KeysOf(Example());
            Assert.Equal(13, keys.Count);
            foreach (var key in keys)
            {
                var (view, section) = PickTowerViewWords.Of(key);
                Assert.Equal(key, PickTowerViewWords.KeyOf(view, section));
            }

            Assert.Null(PickTowerViewWords.KeyOf("frontal", 0));
            Assert.Null(PickTowerViewWords.KeyOf(PickTowerViewWords.Face, 2));
            Assert.Null(PickTowerViewWords.KeyOf(PickTowerViewWords.LevelPlan, 0));
            Assert.Null(PickTowerViewWords.KeyOf(PickTowerViewWords.Section, -1)); // the one cut of the first schema
            Assert.Null(PickTowerViewWords.KeyOf(null, 0));
            Assert.Equal(new PickTowerViewKey(PickTowerViewKind.LevelPlan, 3), PickTowerViewWords.KeyOf("PLANTA-NIVEL", 3));
        }

        // ------------------------------------------------------------------ RACKTORREINSERTAR

        [Fact]
        public void AnInsertionIsRefusedBeforeAskingThePointAndItsPromptSaysWhatThePointIs()
        {
            PickTowerInsertRequest Request(PickTowerRack rack, PickTowerViewSet views = PickTowerViewSet.All) => new PickTowerInsertRequest(1, Session, rack, views);

            Assert.Null(PickTowerDoorRules.RefusalOf(Request(Example())));
            Assert.Equal(PickTowerDoorRules.NothingToInsertText, PickTowerDoorRules.RefusalOf(null));
            Assert.Equal(PickTowerDoorRules.NothingToInsertText, PickTowerDoorRules.RefusalOf(Request(null)));
            Assert.Equal(PickTowerDoorRules.ErrorsText, PickTowerDoorRules.RefusalOf(Request(Example() with { Height = 0 })));
            Assert.Equal(PickTowerDoorRules.NoViewsText, PickTowerDoorRules.RefusalOf(Request(Example(), PickTowerViewSet.None)));

            Assert.Equal("\nPunto de insercion de la torre (esquina izquierda, al nivel de piso): ", PickTowerDoorRules.PointPromptOf(Request(Example())));
            Assert.Equal("\nPunto de insercion de la torre (esquina izquierda, al nivel de piso): ", PickTowerDoorRules.PointPromptOf(Request(Example(), PickTowerViewSet.Faces)));
            Assert.Equal("\nPunto de insercion de la torre (esquina inferior izquierda de la planta): ",
                PickTowerDoorRules.PointPromptOf(Request(Example(), PickTowerViewSet.Plans | PickTowerViewSet.Positions)));
            Assert.Equal("\nPunto de insercion de la torre (esquina inferior izquierda de la tabla): ", PickTowerDoorRules.PointPromptOf(Request(Example(), PickTowerViewSet.Structure)));
        }

        [Fact]
        public void TheAnswerOfAnInsertionSaysWhatWasDrawnAndWhatTheLibraryLacks()
        {
            var blocks = new[] { "T_CORTE_F1", "T_CORTE_F2", "T_LADO_A", "T_LADO_B", "T_PLANTA_PISO" };
            var inserted = PickTowerDoorRules.Inserted(4, blocks, "r", true, " Torre 3 ", "Faltan bloques en la biblioteca y sus piezas no se dibujaron: X.");
            Assert.Equal((4L, true, false, "Torre 3", true), (inserted.RequestId, inserted.Inserted, inserted.Failed, inserted.RackName, inserted.UnitsWarned));
            Assert.Equal("AutoCAD insertó la torre «Torre 3» en 5 bloques: «T_CORTE_F1», «T_CORTE_F2», «T_LADO_A» y 2 más. " + PickTowerDoorRules.SavedText
                         + " Un «U» los deshace todos. Faltan bloques en la biblioteca y sus piezas no se dibujaron: X.", inserted.Message);
            Assert.Equal("AutoCAD insertó la torre como el bloque «T». " + PickTowerDoorRules.SavedText + " Un «U» lo deshace.", PickTowerDoorRules.Inserted(4, new[] { "T" }, null, false).Message);

            Assert.Equal("RackCad: torre 'Torre 3' insertada en 5 bloques (T_CORTE_F1', 'T_CORTE_F2', 'T_LADO_A' y 2 mas). 1,918 posiciones.".Replace("(T", "('T"),
                PickTowerDoorRules.ReportOf(Example(), blocks, true, null, "Torre 3"));
            Assert.Equal("RackCad: no se pudo dibujar la torre. x", PickTowerDoorRules.ReportOf(Example(), null, false, "x"));
            Assert.Equal("RackCad: insercion cancelada; no se dejo nada en el dibujo.", PickTowerDoorRules.ReportOf(Example(), null, false, null));
            Assert.Equal("RackCad: torre insertada como bloque 'T', pero despues fallo: regen. Revisa el dibujo: un 'U' deshace la insercion.",
                PickTowerDoorRules.ReportOf(Example(), new[] { "T" }, true, "regen."));

            Assert.Equal((false, false, PickTowerDoorRules.CancelledText), Parts(PickTowerDoorRules.Cancelled(4, null, false)));
            Assert.Equal((false, true, "No se pudo dibujar la torre: x El dibujo no cambió."), Parts(PickTowerDoorRules.Failed(4, " x ", null, false)));
            Assert.Equal((false, true, "No se pudo dibujar la torre: sin detalle. No se insertó ninguna vista; solo quedaron en el dibujo 3 bloques de piezas copiados de la biblioteca, sin usar. Un «U» los quita."),
                Parts(PickTowerDoorRules.Failed(4, null, null, false, 3)));
            Assert.Equal((true, true, "AutoCAD insertó la torre como el bloque «T», pero después falló: regen. Revisa el dibujo: un «U» deshace la inserción."),
                Parts(PickTowerDoorRules.DrawnButFailed(4, new[] { "T" }, "regen.", null, false)));
            Assert.Equal((false, true, "otro"), Parts(PickTowerDoorRules.Refused(4, " otro ")));

            static (bool, bool, string) Parts(PickTowerInserted answer) => (answer.Inserted, answer.Failed, answer.Message);
        }

        // ------------------------------------------------------------------ RACKTORREABRIR

        [Fact]
        public void TheReadOpensTheTowerWithTheNameOfTheRack()
        {
            var read = PickTowerEditRules.AnswerForOpen(9, Id, Inserted(Example("la de antes")));

            Assert.True(read.Opens);
            Assert.Equal((9L, Id, "Torre 3", (string)null), (read.RequestId, read.RackId, read.Name, read.Reason));
            PickTowerTestKit.AssertSame(Example(), read.Rack);

            // An envelope without its name: the one the tower has inside.
            var nameless = Inserted(Example(), PickTowerViewSet.Faces).Select(view => Clone(view, node => node.Remove("Name"))).ToList();
            Assert.Equal(("Torre 3", "Torre 3"), (PickTowerEditRules.AnswerForOpen(1, Id, nameless).Name, PickTowerEditRules.AnswerForOpen(1, Id, nameless).Rack.Name));
        }

        [Fact]
        public void TheReadRefusesWhatIsNotOneTowerThisVersionOpens()
        {
            var views = Inserted(Example());

            Assert.Equal(PickTowerEditRules.GoneText, PickTowerEditRules.AnswerForOpen(1, Id, new List<RackEmbedDocument>()).Reason);
            Assert.Equal(PickTowerEditRules.GoneText, PickTowerEditRules.AnswerForOpen(1, Id, null).Reason);

            var notATower = views.ToList();
            notATower[1] = new RackEmbedStore().Deserialize("{\"SchemaVersion\": \"1.0\", \"Kind\": \"cama\", \"Id\": \"tor-1\", \"Name\": \"Torre 3\"}");
            Assert.Equal(PickTowerEditRules.NotATowerText, PickTowerEditRules.AnswerForOpen(1, Id, notATower).Reason);
            Assert.Equal(PickTowerEditRules.NotATowerText, PickTowerEditRules.AnswerForOpen(1, "otro", views).Reason);

            var unknownWord = views.ToList();
            unknownWord[0] = Clone(views[0], node => node["View"] = "alzado");
            Assert.Equal("Una vista de la torre «Torre 3» tiene un nombre de vista que esta versión no conoce: no se abre ni se escribe.",
                PickTowerEditRules.AnswerForOpen(1, Id, unknownWord).Reason);

            // M-02: the views keep different towers (a view of a copy pasted by hand): closed when in doubt.
            var divergent = views.ToList();
            divergent[2] = Inserted(Example() with { Height = 330 })[2];
            var refused = PickTowerEditRules.AnswerForOpen(1, Id, divergent);
            Assert.False(refused.Opens);
            Assert.Null(refused.Rack);
            Assert.Equal("Las vistas de la torre «Torre 3» no guardan los mismos datos: no se abre ni se escribe. Borra las vistas que sobren.", refused.Reason);

            // A later major, and a tower of the first test version: it says what to do.
            PickTowerDesignRead Of(string version) => PickTowerEditRules.AnswerForOpen(1, Id, views.Select(view => Clone(view, node =>
                node["Design"] = ((string)node["Design"]!).Replace("\"SchemaVersion\": \"2.0\"", "\"SchemaVersion\": \"" + version + "\"", StringComparison.Ordinal))).ToList());
            Assert.StartsWith("Los datos de la torre «Torre 3» no se leen: ", Of("9.0").Reason, StringComparison.Ordinal);
            Assert.Equal("Los datos de la torre «Torre 3» no se leen: " + PickTowerDocument.FirstSchemaText, Of("1.0").Reason);

            // As those versions really wrote it, with the words of their one cut, which this one does not know: what it says is still what to do.
            var first = new[] { ("corte", -1), ("cara", 0), ("posiciones", -1) }.Select(view => Clone(views[0], node =>
            {
                node["View"] = view.Item1;
                node["Section"] = view.Item2;
                node["Design"] = PickTowerDesignTests.FirstSchemaJson;
            })).ToList();
            Assert.Equal("Los datos de la torre «Torre 3» no se leen: " + PickTowerDocument.FirstSchemaText, PickTowerEditRules.AnswerForOpen(1, Id, first).Reason);
            Assert.Equal("Los datos de la torre «Torre 3» no se leen: " + PickTowerDocument.FirstSchemaText, PickTowerEditRules.PlanUpdate(Update(Example()), first).Reason);
        }

        // ------------------------------------------------------------------ RACKTORREAPLICAR

        [Fact]
        public void TheUpdateRedrawsEveryViewTheTowerHasWithTheNewTowerAndName()
        {
            var views = Inserted(Example(), PickTowerViewSet.Sections | PickTowerViewSet.Plans | PickTowerViewSet.Positions);
            var changed = PickTowerEditing.WithModuleDepth(Example("Torre norte"), 0, 48, both: true);

            var plan = PickTowerEditRules.PlanUpdate(Update(changed), views);

            Assert.Equal((true, (string)null, "Torre norte", views.Count, 0), (plan.CanWrite, plan.Reason, plan.Name, plan.Redrawn, plan.Erased));
            Assert.Equal(Enumerable.Range(0, views.Count), plan.Views.Select(view => view.Index));
            Assert.Equal(views.Select(view => PickTowerViewWords.KeyOf(view.View, view.Section)), plan.Views.Select(view => view.Key));
            Assert.DoesNotContain(plan.Views, view => view.Key!.Value.Kind == PickTowerViewKind.Face); // the update adds no view

            // The design every view gets: the tower of the page with the name written, read back as it is.
            PickTowerTestKit.AssertSame(changed, PickTowerDesign.Read(plan.DesignJson).PickTower);
        }

        [Fact]
        public void TheNameInBlankKeepsTheOneTheTowerHas()
        {
            var plan = PickTowerEditRules.PlanUpdate(Update(Example("  ")), Inserted(Example(), PickTowerViewSet.Faces));

            Assert.Equal(("Torre 3", "Torre 3"), (plan.Name, plan.Rack.Name));
            Assert.Equal("Torre 3", PickTowerEditRules.NameForUpdate(null, " Torre 3 "));
            Assert.Equal("Torre 5", PickTowerEditRules.NameForUpdate(" Torre 5 ", "Torre 3"));
            Assert.Equal(string.Empty, PickTowerEditRules.NameForUpdate("", null));
        }

        [Fact]
        public void TheViewOfALevelOrAFrontGoneIsErasedAsLongAsAnotherViewStays()
        {
            var views = Inserted(Example(), PickTowerViewSet.Sections | PickTowerViewSet.Plans);
            Assert.Equal(9, views.Count); // five cuts and the plan of the floor and of three levels

            var fewer = PickTowerEditRules.PlanUpdate(Update(PickTowerEditing.WithLevelRemoved(Example(), 3)), views);
            Assert.Equal((true, 8, 1), (fewer.CanWrite, fewer.Redrawn, fewer.Erased));
            Assert.Equal((PickTowerViewWords.LevelPlan, 4), (views[fewer.Views.Single(view => view.Erases).Index].View, views[fewer.Views.Single(view => view.Erases).Index].Section));

            // Eight fronts: the cuts of fronts 9 and 10 have no front; a blank one has no cut either.
            var short8 = PickTowerEditing.WithUse(PickTowerEditing.WithFrontCount(Example(), 8), new[] { 7 }, PickTowerFrontUse.Blank) with { CrossTunnels = Array.Empty<PickTowerCrossTunnel>() };
            var cut = PickTowerEditRules.PlanUpdate(Update(short8), views);
            Assert.Equal(new[] { 7, 9, 10 }, cut.Views.Where(view => view.Erases).Select(view => views[view.Index].Section));

            // Only the plan of that level in the drawing: the update would leave nothing.
            var only = views.Where(view => view.View == PickTowerViewWords.LevelPlan && view.Section == 4).ToList();
            var refused = PickTowerEditRules.PlanUpdate(Update(PickTowerEditing.WithLevelRemoved(Example(), 3)), only);
            Assert.Equal((false, PickTowerEditRules.NoSurvivorText, 0), (refused.CanWrite, refused.Reason, refused.Views.Count));
        }

        [Fact]
        public void TheUpdateRefusesWhatTheReadRefusesAndATowerWithErrors()
        {
            var views = Inserted(Example());

            Assert.Equal(PickTowerEditRules.NothingToWriteText, PickTowerEditRules.PlanUpdate(null, views).Reason);
            Assert.Equal(PickTowerEditRules.NothingToWriteText, PickTowerEditRules.PlanUpdate(Update(null), views).Reason);
            Assert.Equal(PickTowerEditRules.NothingToWriteText, PickTowerEditRules.PlanUpdate(Update(Example() with { Height = 0 }), views).Reason);
            Assert.Equal(PickTowerEditRules.GoneText, PickTowerEditRules.PlanUpdate(Update(Example()), new List<RackEmbedDocument>()).Reason);

            var divergent = views.ToList();
            divergent[0] = Inserted(Example() with { Height = 330 })[0];
            var refused = PickTowerEditRules.PlanUpdate(Update(Example()), divergent);
            Assert.Equal((false, PickTowerEditRules.DivergentText("Torre 3"), 0), (refused.CanWrite, refused.Reason, refused.Views.Count));
        }

        [Fact]
        public void TheUpdateKeepsTheUnknownFieldsOfTheDesignAndTheEnvelopeOfEachView()
        {
            // A 2.1 tower with a field this version does not know, whose views carry custom properties.
            var source = new RackEmbedStore().Deserialize(
                "{\"SchemaVersion\": \"1.0\", \"Kind\": \"picktower\", \"Id\": \"tor-1\", \"CustomProperties\": {\"Cliente\": \"A\"}, \"Futuro\": 1}");
            var views = Inserted(Example(), PickTowerViewSet.Sections, source: source).Select(view => Clone(view, node =>
            {
                var design = JsonNode.Parse((string)node["Design"]!)!.AsObject();
                design["PickTower"]!["SchemaVersion"] = "2.1";
                design["PickTower"]!["Futuro"] = 7;
                node["Design"] = design.ToJsonString();
            })).ToList();

            var plan = PickTowerEditRules.PlanUpdate(Update(Example("Torre 9")), views);

            var written = JsonNode.Parse(plan.DesignJson)!["PickTower"]!;
            Assert.Equal(("2.1", 7, "Torre 9"), ((string)written["SchemaVersion"]!, (int)written["Futuro"]!, (string)written["Name"]!));
            var envelope = new RackEmbedStore().Deserialize(PickTowerDesign.PayloadOf(plan.DesignJson, Id, plan.Name, plan.Views[0].Key!.Value, views[0]));
            Assert.Equal(("Torre 9", Id, RackEmbedDocument.KindPickTower, views[0].View, views[0].Section), (envelope.Name, envelope.Id, envelope.Kind, envelope.View, envelope.Section));
            Assert.Contains("Cliente", envelope.CustomProperties!.Value.GetRawText(), StringComparison.Ordinal);
            Assert.True(envelope.ExtensionData!.ContainsKey("Futuro"));
        }

        [Fact]
        public void TheAnswerOfTheUpdateSaysWhatWasRedrawnErasedAndWhatTheDrawingLacks()
        {
            var views = Inserted(Example(), PickTowerViewSet.Sections | PickTowerViewSet.Plans);
            string Message(PickTowerRack rack, List<RackEmbedDocument> shown, string error = null) =>
                PickTowerEditRules.AnswerForUpdate(5, Id, PickTowerEditRules.PlanUpdate(Update(rack), shown), true, error).Message;

            const string Start = "AutoCAD volvió a dibujar la torre «Torre 3» en su lugar: ";
            Assert.Equal(Start + "sus 9 vistas. Un «U» lo deshace.", Message(Example(), views));
            Assert.Equal(Start + "sus 8 vistas, y borró una vista de un nivel o un frente que ya no tiene. Un «U» lo deshace.", Message(PickTowerEditing.WithLevelRemoved(Example(), 3), views));
            Assert.Equal(Start + "su vista. Un «U» lo deshace. AutoCAD no regeneró el dibujo (x): usa REGEN para verla.",
                Message(Example(), Inserted(Example(), PickTowerViewSet.Structure), "AutoCAD no regeneró el dibujo (x): usa REGEN para verla."));

            // A level more and a front unlike the others, with the plans and the cuts in the drawing: the update adds no view, and says so.
            var more = PickTowerEditing.WithPallets(PickTowerEditing.WithLevelAdded(Example() with { Height = 400 }), new[] { new PickTowerCellKey(5, 1, PickTowerSide.A) }, 4);
            Assert.Equal(Start + "sus 9 vistas. El dibujo no tiene la planta de 1 nivel ni 1 corte distinto de la torre como quedó: agrégalos con «Insertar vista…». Un «U» lo deshace.",
                Message(more, views));
            Assert.Equal(Start + "sus 2 vistas. Un «U» lo deshace.", Message(more, Inserted(Example(), PickTowerViewSet.Faces))); // no plan nor cut shown: nothing to say

            // Without its tunnels across, the cuts of fronts 9 and 10 are the ones of 1 and 2: they stay, and the answer says so.
            var open = Example() with { CrossTunnels = Array.Empty<PickTowerCrossTunnel>() };
            Assert.Equal(Start + "sus 9 vistas. 2 cortes quedaron iguales a otro: si sobran, bórralos. Un «U» lo deshace.", Message(open, views));
            Assert.Equal(Start + "sus 8 vistas. Un corte quedó igual a otro: si sobra, bórralo. Un «U» lo deshace.",
                Message(open, views.Where(view => view.View != PickTowerViewWords.Section || view.Section != 10).ToList()));

            var written = PickTowerEditRules.AnswerForUpdate(5, Id, PickTowerEditRules.PlanUpdate(Update(Example()), views), true, null);
            Assert.Equal((true, "Torre 3", 9, 0), (written.Written, written.RackName, written.Redrawn, written.Erased));
            var failed = PickTowerEditRules.AnswerForUpdate(5, Id, null, false, "sin bloque.");
            Assert.Equal((false, "AutoCAD no volvió a dibujar la torre: el dibujo no cambió. sin bloque."), (failed.Written, failed.Message));
            Assert.Equal("AutoCAD no volvió a dibujar la torre: el dibujo no cambió. Revisa la línea de órdenes de AutoCAD.",
                PickTowerEditRules.AnswerForUpdate(5, Id, null, false, " ").Message);
        }

        [Fact]
        public void TheTextsOfThePageSayWhichTower()
        {
            Assert.Equal("Editando la torre «Torre 3» del dibujo. «Actualizar» la vuelve a dibujar en su lugar; «Insertar vista…» le agrega vistas.",
                PickTowerEditRules.EditingText(" Torre 3 "));
            Assert.Equal("La página tiene cambios sin escribir de la torre «Torre 3»: escríbelos con «Actualizar» o quítalos con «Descartar» antes de abrir otra.",
                PickTowerEditRules.UnwrittenText("Torre 3"));
            Assert.Equal("La torre «Torre 3» ya está abierta en la página, con cambios sin escribir.", PickTowerEditRules.AlreadyOpenText("Torre 3"));
            Assert.Equal("La torre es de otro dibujo: vuelve a ese dibujo para actualizarla.", PickTowerEditRules.OtherDrawingOfText(null));
            Assert.Equal(("RACKTORREABRIR", "RACKTORREAPLICAR"), (PickTowerEditRules.ReadCommand, PickTowerEditRules.UpdateCommand));
        }

        // ------------------------------------------------------------------ the names of the blocks

        [Fact]
        public void TheBlocksOfAnInsertionShareTheNameOfTheTowerAndOneNumber()
        {
            var plans = new PickTowerPlans(Example("Área 1/2"), PickTowerTestKit.Catalog);
            var names = PickTowerViews.KeysOf(plans.Rack, PickTowerViewSet.Faces | PickTowerViewSet.Plans)
                .Select(key => PickTowerBlockNames.Suggest(plans.Rack.Name, PickTowerViews.Build(plans, key))).ToArray();
            Assert.Equal(new[] { "RACKCAD_TORRE_Area_1_2_LADO_A", "RACKCAD_TORRE_Area_1_2_LADO_B", "RACKCAD_TORRE_Area_1_2_PLANTA_PISO", "RACKCAD_TORRE_Area_1_2_PLANTA_N1",
                "RACKCAD_TORRE_Area_1_2_PLANTA_N2", "RACKCAD_TORRE_Area_1_2_PLANTA_N3" }, names);

            Assert.Equal(names, PickTowerBlockNames.Reserve(names, _ => false));
            var taken = new HashSet<string> { names[3], names[0] + "_2" };
            Assert.Equal(names.Select(name => name + "_3"), PickTowerBlockNames.Reserve(names, taken.Contains));
            Assert.Throws<ArgumentException>(() => PickTowerBlockNames.Reserve(new[] { "a", "A" }, _ => false));

            var table = PickTowerViews.Build(plans, new PickTowerViewKey(PickTowerViewKind.Positions, -1));
            Assert.Equal("RACKCAD_TORRE_TORRE_POSICIONES", PickTowerBlockNames.Suggest(" ", table));
            Assert.EndsWith("_POSICIONES", PickTowerBlockNames.Suggest(new string('x', 400), table), StringComparison.Ordinal);
        }

        // ------------------------------------------------------------------ Lote 8 (D-72): «Insertar vista…» of a tower of the drawing

        [Fact]
        public void InsertarVistaDrawsOnlyTheViewsTheTowerLacksUnlessAllAreAsked()
        {
            PickTowerInsertRequest Request(PickTowerViewSet views, bool onlyMissing = true) =>
                new PickTowerInsertRequest(5, Session, Example(), views) { RackId = Id, OnlyMissing = onlyMissing };
            var shown = PickTowerEditRules.PlanUpdate(Id, Example(), Inserted(Example(), PickTowerViewSet.Sections | PickTowerViewSet.Faces)).Shown;
            Assert.Equal(PickTowerViews.KeysOf(Example(), PickTowerViewSet.Sections | PickTowerViewSet.Faces), shown);

            Assert.Equal(PickTowerViews.KeysOf(Example(), PickTowerViewSet.Plans), PickTowerDoorRules.KeysOf(Request(PickTowerViewSet.Plans | PickTowerViewSet.Faces), shown));
            Assert.Empty(PickTowerDoorRules.KeysOf(Request(PickTowerViewSet.Sections), shown));
            Assert.Equal(5, PickTowerDoorRules.KeysOf(Request(PickTowerViewSet.Sections, onlyMissing: false), shown).Count);
            Assert.Equal(5, PickTowerDoorRules.KeysOf(Request(PickTowerViewSet.Sections)).Count); // a tower with no views seen

            // The cut of a group is there when the one of any of its fronts is: the groups change with the tower.
            var ofTwentyOne = new[] { new PickTowerViewKey(PickTowerViewKind.Section, 21) };
            Assert.Equal(new[] { 1, 2, 9, 10 }, PickTowerDoorRules.KeysOf(Request(PickTowerViewSet.Sections), ofTwentyOne).Select(key => key.Number).ToArray());

            // A new tower has none.
            Assert.False((Request(PickTowerViewSet.All) with { RackId = " " }).IsOfATowerOfTheDrawing);
            Assert.True(Request(PickTowerViewSet.All).IsOfATowerOfTheDrawing);
        }

        [Fact]
        public void TheAnswerOfInsertarVistaSaysWhatItAddedAndThatTheRestWasWritten()
        {
            var one = PickTowerDoorRules.Added(7, new[] { "A" }, "r", true, "Torre 3", "Faltan bloques.");
            Assert.Equal("AutoCAD agregó una vista a la torre «Torre 3»: «A». Las que ya tenía quedaron como esta página. Un «U» lo deshace. Faltan bloques.", one.Message);
            Assert.Equal((7L, true, false, true, "Torre 3"), (one.RequestId, one.Inserted, one.Failed, one.UnitsWarned, one.RackName));
            Assert.StartsWith("AutoCAD agregó 2 vistas a la torre: «A», «B».", PickTowerDoorRules.Added(7, new[] { "A", "B" }, null, false, null).Message, StringComparison.Ordinal);
            // A tower with a level less: the plan of that level leaves, and it is said (review of Lote 8).
            Assert.Equal("AutoCAD agregó una vista a la torre «Torre 3»: «A». Las que ya tenía quedaron como esta página, y se borró una vista de un nivel o un frente que ya no tiene."
                + " Un «U» lo deshace.", PickTowerDoorRules.Added(7, new[] { "A" }, null, false, "Torre 3", erased: 1).Message);
            Assert.Contains(", y se borraron 2 vistas de niveles o frentes que ya no tiene. Un", PickTowerDoorRules.Added(7, new[] { "A" }, null, false, "Torre 3", erased: 2).Message);
            Assert.Equal("La torre ya tiene en el dibujo las vistas que elegiste. Para repetir una, quita «Solo las que faltan en el dibujo».", PickTowerDoorRules.NothingMissingText);
        }
    }
}
