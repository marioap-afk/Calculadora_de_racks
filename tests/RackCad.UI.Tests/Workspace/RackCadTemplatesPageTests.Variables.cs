#nullable enable
using System;
using System.Collections.Generic;
using System.Linq;
using RackCad.Application.Persistence;
using RackCad.Application.ProjectVariables;
using RackCad.Application.Systems.Selective;
using RackCad.Application.VentanaRackCad;
using RackCad.Domain.Systems.Selective;
using RackCad.UI.VentanaRackCad;
using Xunit;
using static RackCad.UI.Tests.SelectiveTemplatesEditorTests;
using static RackCad.UI.Tests.SelectiveWindowFixtures;

namespace RackCad.UI.Tests
{
    /// <summary>I-74 Lote 21 (ADR-0066): the pages «Variables» and «Plantillas» of one window, over the same drawing in memory.</summary>
    public sealed partial class RackCadTemplatesPageTests
    {
        private sealed class VariablesDrawingDoor : DrawingDoor, IRackCadVariablesDoorPort
        {
            public List<VariablesDoorRequest> VariableReads { get; } = new();

            public List<VariablesDoorWrite> VariableWrites { get; } = new();

            public event Action<VariablesDoorRead>? VariablesRead;

            public event Action<VariablesDoorWritten>? VariablesWritten;

            public RackCadClassicResult RequestVariables(VariablesDoorRequest request)
            {
                VariableReads.Add(request);
                return Answer;
            }

            public RackCadClassicResult RequestVariablesUpdate(VariablesDoorWrite write)
            {
                VariableWrites.Add(write);
                return Answer;
            }

            // RACKVARIABLESLEER
            public void AnswerVariablesRead() => VariablesRead?.Invoke(new VariablesDoorRead(VariableReads.Last().RequestId, true, Variables,
                Array.Empty<ProjectVariableScanEntry>(), CustomPropertiesReadResult.Absent(), null)
            {
                Templates = DrawingTemplatesRules.LinkedTemplates(Register, Racks, Variables, UiSupport.LoadCatalogSafe()), TemplateRegister = Register,
            });

            // RACKVARIABLESAPLICAR, with the templates that follow what it changes.
            public void AnswerVariablesWrite()
            {
                var write = VariableWrites.Last();
                Started(write.RequestId);
                var context = SelectiveLinkedContext.Of(UiSupport.LoadCatalogSafe());
                var plan = VariablesDoorRules.PlanWrite(Variables, Array.Empty<ProjectVariableScanEntry>(), CustomPropertiesReadResult.Absent(), write, Register, Racks, context);
                Assert.True(plan.CanWrite, plan.Reason);
                var after = ProjectVariablesReadResult.Readable(plan.Variables.RegistryMutation.ApplyTo(Variables.Document));
                var follow = DrawingTemplatesRules.PlanFollow(Register, Racks, Variables, after, UiSupport.LoadCatalogSafe(), write.RequestId, write.Session);
                Assert.True(follow.CanWrite, follow.Reason);
                Variables = after;
                if (follow.ChangesTemplates) Register = DrawingTemplatesRegister.Parse(follow.RegisterJson);
                foreach (var item in follow.Racks) Put(item.RackId, item.Name, item.Selective.Design);
                VariablesWritten?.Invoke(VariablesDoorRules.AnswerForWrite(write.RequestId, true, follow.RackIds, follow.Racks.Count, false, null, registryWritten: true, templates: follow));
            }
        }

        [Fact]
        public void Variables_AChangeReachesTheTemplateItsRacksAndTheEditorsOfTheWindow()
        {
            var height = new ProjectVariableDocument
            {
                VariableId = "7f3a4b5c-5d7f-4b8e-8c9a-1f3d5b7ca001", Name = "ALTO", Type = nameof(VariableType.Length),
                Definition = new ProjectVariableDefinitionDocument { Kind = "literal", Value = 60.0 },
            };
            var door = new VariablesDrawingDoor { Variables = Variables(height) };
            var rig = new Rig(door, ("SEL-1", "Selectivo A", WithFrente(Structure(), 0)), ("SEL-3", "Selectivo C", Structure()));

            // The template follows ALTO, from its page.
            var page = rig.Show();
            page.OpenSystem(FrenteId);
            Enter(page.Systems.LevelLinkFields.OfType<SelectiveElementFieldItem>().Single(f => f.Key == "height").Linked, "=ALTO");
            page.Systems.AskUpdate();
            if (page.Systems.IsAsking) page.Systems.Confirm();
            AnswerWriteAndRead(rig);
            Assert.Equal(3, door.Register.LinksOf(FrenteId).Properties.Count);

            // Two editors of the window: one of a rack that uses it, and one that does not.
            var other = rig.EditHere("SEL-3");
            var uses = rig.EditHere("SEL-1");

            rig.Window.ShowPage(RackCadWindowPage.Variables);
            door.AnswerVariablesRead();
            var variables = rig.Window.VariablesPage!;
            variables.Select(Assert.Single(variables.Rows));
            variables.InspectorDefinition = "54";
            variables.CommitInspectorDefinition();
            Assert.Equal(new[] { "SEL-1" }, variables.RedrawnRackIds);
            variables.Check(); // it has not the drawing of the racks of the template in front
            Assert.Equal("Comprobado: sin errores. «Actualizar» escribirá 1 cambio y redibujará 1 rack. Los racks que usan la plantilla «Tres niveles» se miden al escribir: "
                         + "si alguno no admite los valores nuevos, no se escribe nada.", variables.Message);
            variables.RequestWrite();
            door.AnswerVariablesWrite();

            Assert.Equal(54.0, door.Register.Systems.Single().Levels[0].Pallet.Alto);
            Assert.Equal(54.0, door.Design("SEL-1").Bays[0].Levels[0].Pallet.Alto);
            Assert.StartsWith("Variables escritas en el dibujo: 1 cambio; se redibujó Selectivo A; la plantilla «Tres niveles» tiene ya los valores nuevos. Un «U» en AutoCAD lo deshace todo.",
                variables.Message);
            Assert.True(uses.DrawingChange.IsChanged);
            Assert.False(other.DrawingChange.IsChanged);

            // The page reads again, and the other editor takes the template as it is now.
            door.AnswerVariablesRead();
            var choice = other.FrenteTemplateChoice;
            choice.SelectedValue = choice.Options.Single(o => o.Label.Contains("Tres niveles")).Value;
            Assert.Equal(54.0, other.Draft.Design.SystemTemplates.Single(t => t.Id == FrenteId).Levels[0].Pallet.Alto);

            // «Abrir» of the template goes to its page.
            variables = rig.Window.VariablesPage!;
            variables.Select(Assert.Single(variables.Rows));
            variables.OpenConsumer(Assert.Single(variables.Consumers));
            Assert.True(rig.Window.IsTemplatesPage);
        }
    }
}
