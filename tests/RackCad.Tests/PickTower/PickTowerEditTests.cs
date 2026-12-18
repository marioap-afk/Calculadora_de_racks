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
    /// I-79 (Lote 5, decisions D-37 to D-43): a tower of the drawing reopened in the page and written in place. The read opens only one tower
    /// whose views keep one section this version reads; the update redraws every view the tower has, by its kind and level, erases the plan of a
    /// level gone, keeps the name in blank and the custom properties, and refuses what would leave no view.
    /// </summary>
    public class PickTowerEditTests
    {
        private const string Id = "tor-1";

        private static readonly SessionId Session = new(7);

        private static PickTowerSection Example(string name = "Torre 3") => PickTowerExample.Create() with { Name = name };

        // The envelopes of a tower inserted with these views, as RACKTORREINSERTAR writes them.
        private static List<RackEmbedDocument> Inserted(PickTowerSection section, PickTowerViewSet set = PickTowerViewSet.All, string name = "Torre 3",
            RackEmbedDocument source = null)
        {
            var sheet = PickTowerSheetBuilder.Build(section with { Name = name }, set);
            var design = PickTowerDesign.JsonOf(sheet.Section);
            return sheet.ViewsOrEmpty
                .Select(view => new RackEmbedStore().Deserialize(PickTowerDesign.PayloadOf(design, Id, name, view.Schematic, source)))
                .ToList();
        }

        private static PickTowerUpdateRequest Update(PickTowerSection section) => new PickTowerUpdateRequest(5, Session, Id, section);

        // ------------------------------------------------------------------ the view words, both ways

        [Fact]
        public void EveryViewOfATowerReadsBackItsKindAndLevelFromItsWords()
        {
            var sheet = PickTowerSheetBuilder.Build(Example(), PickTowerViewSet.All);
            Assert.True(sheet.ViewsOrEmpty.Count >= 9);
            foreach (var placed in sheet.ViewsOrEmpty)
            {
                var (view, section) = PickTowerViewWords.Of(placed.Schematic);
                var kind = PickTowerViewWords.KindOf(view, section);
                Assert.Equal((placed.Schematic.View, placed.Schematic.View == PickTowerViewKind.Plan ? placed.Schematic.Level : 0), kind!.Value);
            }

            Assert.Null(PickTowerViewWords.KindOf("frontal", 0));
            Assert.Null(PickTowerViewWords.KindOf(PickTowerViewWords.Face, 2));
            Assert.Null(PickTowerViewWords.KindOf(PickTowerViewWords.LevelPlan, 0));
            Assert.Null(PickTowerViewWords.KindOf(null, 0));
            Assert.Equal((PickTowerViewKind.Plan, 3), PickTowerViewWords.KindOf("PLANTA-NIVEL", 3)!.Value);
        }

        // ------------------------------------------------------------------ RACKTORREABRIR

        [Fact]
        public void TheReadOpensTheSectionOfTheTowerWithTheNameOfTheRack()
        {
            var views = Inserted(Example());

            var read = PickTowerEditRules.AnswerForOpen(9, Id, views);

            Assert.True(read.Opens);
            Assert.Equal((9L, Id, "Torre 3", (string)null), (read.RequestId, read.RackId, read.Name, read.Reason));
            Assert.Equal("Torre 3", read.Section.Name);
            Assert.Equal(Example().LevelsOrEmpty, read.Section.LevelsOrEmpty);
            Assert.Equal(Example().Fronts, read.Section.Fronts);
        }

        [Fact]
        public void TheReadRefusesWhatIsNotOneTowerThisVersionOpens()
        {
            var views = Inserted(Example());

            Assert.Equal(PickTowerEditRules.GoneText, PickTowerEditRules.AnswerForOpen(1, Id, new List<RackEmbedDocument>()).Reason);
            Assert.Equal(PickTowerEditRules.GoneText, PickTowerEditRules.AnswerForOpen(1, Id, null).Reason);

            var notATower = views.Select(v => v).ToList();
            notATower[1] = new RackEmbedStore().Deserialize("{\"SchemaVersion\": \"1.0\", \"Kind\": \"cama\", \"Id\": \"tor-1\", \"Name\": \"Torre 3\"}");
            Assert.Equal(PickTowerEditRules.NotATowerText, PickTowerEditRules.AnswerForOpen(1, Id, notATower).Reason);

            Assert.Equal(PickTowerEditRules.NotATowerText, PickTowerEditRules.AnswerForOpen(1, "otro", views).Reason);

            var unknownWord = views.ToList();
            unknownWord[0] = Clone(views[0], node => node["View"] = "alzado");
            Assert.Equal("Una vista de la torre «Torre 3» tiene un nombre de vista que esta versión no conoce: no se abre ni se escribe.",
                PickTowerEditRules.AnswerForOpen(1, Id, unknownWord).Reason);

            // M-02: the views keep different sections (a view of a copy pasted by hand): closed when in doubt.
            var divergent = views.ToList();
            divergent[2] = Inserted(Example() with { Fronts = 7 })[2];
            var refused = PickTowerEditRules.AnswerForOpen(1, Id, divergent);
            Assert.False(refused.Opens);
            Assert.Null(refused.Section);
            Assert.Equal(PickTowerEditRules.DivergentText("Torre 3"), refused.Reason);
            Assert.Equal("Las vistas de la torre «Torre 3» no guardan el mismo corte: no se abre ni se escribe. Borra las vistas que sobren o inserta la torre otra vez.",
                refused.Reason);

            var unreadable = views.Select(v => Clone(v, node => node["Design"] = "{\"SchemaVersion\": \"9.0\", \"PickTower\": {}}")).ToList();
            Assert.StartsWith("Los datos de la torre «Torre 3» no se leen: ", PickTowerEditRules.AnswerForOpen(1, Id, unreadable).Reason, StringComparison.Ordinal);
        }

        [Fact]
        public void AnEnvelopeWithoutNameOpensWithTheNameOfTheSection()
        {
            var views = Inserted(Example(), PickTowerViewSet.Lateral).Select(v => Clone(v, node => node.Remove("Name"))).ToList();

            var read = PickTowerEditRules.AnswerForOpen(1, Id, views);

            Assert.True(read.Opens);
            Assert.Equal(("Torre 3", "Torre 3"), (read.Name, read.Section.Name));
        }

        // ------------------------------------------------------------------ RACKTORREAPLICAR

        [Fact]
        public void TheUpdateRedrawsEveryViewTheTowerHasWithTheNewSectionAndName()
        {
            var views = Inserted(Example(), PickTowerViewSet.Lateral | PickTowerViewSet.Plans | PickTowerViewSet.Table);
            var changed = Example("Torre norte") with { Fronts = 12 };

            var plan = PickTowerEditRules.PlanUpdate(Update(changed), views);

            Assert.True(plan.CanWrite);
            Assert.Null(plan.Reason);
            Assert.Equal("Torre norte", plan.Name);
            Assert.Equal(views.Count, plan.Views.Count);
            Assert.Equal(Enumerable.Range(0, views.Count), plan.Views.Select(v => v.Index));
            Assert.Equal((views.Count, 0), (plan.Redrawn, plan.Erased));
            for (var i = 0; i < views.Count; i++)
            {
                var schematic = plan.Views[i].Schematic;
                Assert.Equal(PickTowerViewWords.KindOf(views[i].View, views[i].Section)!.Value,
                    (schematic.View, schematic.View == PickTowerViewKind.Plan ? schematic.Level : 0));
                Assert.Equal(12, schematic.Section.Fronts);
                Assert.Equal("Torre norte", schematic.Section.Name);
            }

            // The design every view gets: the section of the page with the name written, read back as it is.
            var written = PickTowerDesign.Read(plan.DesignJson).PickTowerSection;
            Assert.Equal(("Torre norte", 12), (written.Name, written.Fronts));
            // No face: the update adds no view.
            Assert.DoesNotContain(plan.Views, v => v.Schematic.View is PickTowerViewKind.LeftFace or PickTowerViewKind.RightFace);
        }

        [Fact]
        public void TheNameInBlankKeepsTheOneTheTowerHas()
        {
            var views = Inserted(Example(), PickTowerViewSet.Lateral);

            var plan = PickTowerEditRules.PlanUpdate(Update(Example("  ")), views);

            Assert.Equal("Torre 3", plan.Name);
            Assert.Equal("Torre 3", plan.Views.Single().Schematic.Section.Name);
            Assert.Equal("Torre 3", PickTowerEditRules.NameForUpdate(null, " Torre 3 "));
            Assert.Equal("Torre 5", PickTowerEditRules.NameForUpdate(" Torre 5 ", "Torre 3"));
            Assert.Equal(string.Empty, PickTowerEditRules.NameForUpdate("", null));
        }

        [Fact]
        public void ThePlanOfALevelGoneIsErasedAsLongAsAnotherViewStays()
        {
            var views = Inserted(Example(), PickTowerViewSet.Lateral | PickTowerViewSet.Plans);
            var levels = Example().LevelsOrEmpty.Count;
            Assert.Equal(1 + levels, views.Count);
            var fewer = Example() with { Levels = Example().LevelsOrEmpty.Take(levels - 1).ToArray() };

            var plan = PickTowerEditRules.PlanUpdate(Update(fewer), views);

            Assert.True(plan.CanWrite);
            Assert.Equal((levels, 1), (plan.Redrawn, plan.Erased));
            var erased = Assert.Single(plan.Views, v => v.Erases);
            Assert.Equal((PickTowerViewWords.LevelPlan, levels), (views[erased.Index].View, views[erased.Index].Section));

            // Only the plan of that level: the update would leave nothing.
            var only = views.Where(v => v.Section == levels && v.View == PickTowerViewWords.LevelPlan).ToList();
            var refused = PickTowerEditRules.PlanUpdate(Update(fewer), only);
            Assert.False(refused.CanWrite);
            Assert.Equal(PickTowerEditRules.NoSurvivorText, refused.Reason);
            Assert.Empty(refused.Views);
        }

        [Fact]
        public void TheUpdateRefusesWhatTheReadRefusesAndASectionWithErrors()
        {
            var views = Inserted(Example());

            Assert.Equal(PickTowerEditRules.NothingToWriteText, PickTowerEditRules.PlanUpdate(null, views).Reason);
            Assert.Equal(PickTowerEditRules.NothingToWriteText, PickTowerEditRules.PlanUpdate(Update(null), views).Reason);
            Assert.Equal(PickTowerEditRules.NothingToWriteText, PickTowerEditRules.PlanUpdate(Update(Example() with { Fronts = 0 }), views).Reason);
            Assert.Equal(PickTowerEditRules.GoneText, PickTowerEditRules.PlanUpdate(Update(Example()), new List<RackEmbedDocument>()).Reason);

            var divergent = views.ToList();
            divergent[0] = Inserted(Example() with { Fronts = 7 })[0];
            var refused = PickTowerEditRules.PlanUpdate(Update(Example()), divergent);
            Assert.False(refused.CanWrite);
            Assert.Equal(PickTowerEditRules.DivergentText("Torre 3"), refused.Reason);
            Assert.Null(refused.DesignJson);
        }

        [Fact]
        public void TheUpdateKeepsTheUnknownFieldsOfTheSectionItReplaces()
        {
            var design = PickTowerDesign.JsonOf(Example());
            var wrapper = JsonNode.Parse(design)!.AsObject();
            wrapper["PickTower"]!["Futuro"] = 7;
            wrapper["PickTower"]!["Levels"]![0]!["Anidado"] = 1;
            var views = Inserted(Example(), PickTowerViewSet.Lateral).Select(v => Clone(v, node => node["Design"] = wrapper.ToJsonString())).ToList();

            var plan = PickTowerEditRules.PlanUpdate(Update(Example() with { Fronts = 12 }), views);

            Assert.Contains("\"Futuro\": 7", plan.DesignJson, StringComparison.Ordinal);
            // D-42: a field of a later version inside a level is lost, as in the other kinds (I-11).
            Assert.DoesNotContain("Anidado", plan.DesignJson, StringComparison.Ordinal);
        }

        [Fact]
        public void TheEnvelopeOfEachViewIsComposedOverTheOneItHad()
        {
            var source = new RackEmbedStore().Deserialize(
                "{\"SchemaVersion\": \"1.0\", \"Kind\": \"picktower\", \"Id\": \"tor-1\", \"CustomProperties\": {\"Cliente\": \"A\"}, \"Futuro\": 1}");
            var views = Inserted(Example(), PickTowerViewSet.Lateral, source: source);
            var plan = PickTowerEditRules.PlanUpdate(Update(Example("Torre 9")), views);

            var written = new RackEmbedStore().Deserialize(PickTowerDesign.PayloadOf(plan.DesignJson, Id, plan.Name, plan.Views[0].Schematic, views[0]));

            Assert.Equal(("Torre 9", Id, RackEmbedDocument.KindPickTower), (written.Name, written.Id, written.Kind));
            Assert.Contains("Cliente", written.CustomProperties!.Value.GetRawText(), StringComparison.Ordinal);
            Assert.True(written.ExtensionData!.ContainsKey("Futuro"));
            Assert.Equal((views[0].View, views[0].Section), (written.View, written.Section));
        }

        [Fact]
        public void TheAnswerOfTheUpdateSaysWhatWasRedrawnAndErased()
        {
            var views = Inserted(Example(), PickTowerViewSet.Lateral | PickTowerViewSet.Plans);
            var levels = Example().LevelsOrEmpty.Count;
            var fewer = Example() with { Levels = Example().LevelsOrEmpty.Take(levels - 1).ToArray() };
            var plan = PickTowerEditRules.PlanUpdate(Update(fewer), views);

            var written = PickTowerEditRules.AnswerForUpdate(5, Id, plan, true, null);
            Assert.True(written.Written);
            Assert.Equal(("Torre 3", levels, 1), (written.RackName, written.Redrawn, written.Erased));
            Assert.Equal("AutoCAD volvió a dibujar la torre «Torre 3» en su lugar: sus " + levels
                         + " vistas, y borró la planta de un nivel que ya no tiene. Un «U» lo deshace.", written.Message);

            var single = PickTowerEditRules.PlanUpdate(Update(Example()), Inserted(Example(), PickTowerViewSet.Lateral));
            Assert.Equal("AutoCAD volvió a dibujar la torre «Torre 3» en su lugar: su vista. Un «U» lo deshace. AutoCAD no regeneró el dibujo (x): usa REGEN para verla.",
                PickTowerEditRules.AnswerForUpdate(5, Id, single, true, "AutoCAD no regeneró el dibujo (x): usa REGEN para verla.").Message);

            // A level more, with the plans in the drawing: its plan is not added, and the answer says so.
            var more = Example() with { Levels = Example().LevelsOrEmpty.Concat(new[] { new PickTowerLevel(400, 49, PickTowerLane.Empty, PickTowerLane.Empty) }).ToArray() };
            var grown = PickTowerEditRules.PlanUpdate(Update(more), views);
            Assert.Equal((1, levels + 1, 0), (grown.MissingPlans, grown.Redrawn, grown.Erased));
            Assert.Equal("AutoCAD volvió a dibujar la torre «Torre 3» en su lugar: sus " + (levels + 1) + " vistas. Un nivel nuevo no tiene planta en el dibujo: "
                         + "para verla, inserta la torre otra vez. Un «U» lo deshace.", PickTowerEditRules.AnswerForUpdate(5, Id, grown, true, null).Message);
            Assert.Equal(0, PickTowerEditRules.PlanUpdate(Update(more), Inserted(Example(), PickTowerViewSet.Lateral)).MissingPlans); // no plan shown: nothing to say

            var failed = PickTowerEditRules.AnswerForUpdate(5, Id, null, false, "sin bloque.");
            Assert.False(failed.Written);
            Assert.Equal("AutoCAD no volvió a dibujar la torre: el dibujo no cambió. sin bloque.", failed.Message);
            Assert.Equal("AutoCAD no volvió a dibujar la torre: el dibujo no cambió. Revisa la línea de órdenes de AutoCAD.",
                PickTowerEditRules.AnswerForUpdate(5, Id, null, false, " ").Message);
        }

        [Fact]
        public void TheTextsOfThePageSayWhichTower()
        {
            Assert.Equal("Editando la torre «Torre 3» del dibujo. «Actualizar en el dibujo» la vuelve a dibujar en su lugar; «Insertar en el dibujo…» inserta otra torre.",
                PickTowerEditRules.EditingText(" Torre 3 "));
            Assert.Equal("La página tiene cambios sin escribir de la torre «Torre 3»: escríbelos con «Actualizar en el dibujo» o descártalos con «Volver al ejemplo» antes de abrir otra.",
                PickTowerEditRules.UnwrittenText("Torre 3"));
            Assert.Equal("La torre «Torre 3» ya está abierta en la página, con cambios sin escribir.", PickTowerEditRules.AlreadyOpenText("Torre 3"));
            Assert.Equal("La torre es de otro dibujo: vuelve a ese dibujo para actualizarla.", PickTowerEditRules.OtherDrawingOfText(null));
            Assert.Equal(("RACKTORREABRIR", "RACKTORREAPLICAR"), (PickTowerEditRules.ReadCommand, PickTowerEditRules.UpdateCommand));
        }

        private static RackEmbedDocument Clone(RackEmbedDocument embed, Action<JsonObject> change)
        {
            var node = JsonNode.Parse(new RackEmbedStore().Serialize(embed))!.AsObject();
            change(node);
            return new RackEmbedStore().Deserialize(node.ToJsonString());
        }
    }
}
