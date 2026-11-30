using System.Linq;
using System.Text.Json;
using System.Text.Json.Nodes;
using RackCad.Application.Persistence;
using RackCad.Application.RackFrames;
using RackCad.Application.VentanaRackCad;
using RackCad.Application.Workspace;
using RackCad.Domain.RackFrames;
using Xunit;

namespace RackCad.Tests
{
    /// <summary>
    /// I-72 (ADR-0053, decision 4) — the door of the RackCad window to a cabecera of its own is one of the entries of
    /// the LOOSE cabecera: «Editar aquí» opens a structural bolted cabecera with its construction, and «Actualizar»
    /// plans over one. Every other read of stored data keeps refusing it (INV-12, INV-15, INV-16a); the formed
    /// cabecera goes through the door exactly as before (<c>CabeceraDoorTests</c>).
    /// </summary>
    public class StructuralCabeceraDoorTests
    {
        private const string Kind = RackEmbedDocument.KindCabecera;

        private static RackFrameConfiguration Formed()
            => new RackFrameConfigurationFactory(StructuralHeaderFixtures.Catalog)
                .Build(RackFrameTemplateCatalog.FindStandardOrDefault(), TestCatalogIds.Profiles.Posts.Standard, 132.0, 42.0);

        private static string Envelope(RackFrameConfiguration header) => new RackProjectStore().Serialize(RackProject.ForSelective(header));

        private static CabeceraDoorWrite Write(RackFrameConfiguration cabecera) => new CabeceraDoorWrite(2, new SessionId(7), "CAB-1", "Cabecera 1", cabecera);

        [Fact]
        public void EditarAquiOpensAStructuralCabeceraWithItsConstruction()
        {
            var read = CabeceraDoorRules.AnswerForOpen(3, "CAB-1", Kind, "Cabecera 4", Envelope(StructuralHeaderFixtures.Reference()));

            Assert.True(read.Opens, read.Reason);
            Assert.Equal("Cabecera 1", read.Name);
            var header = read.Header();
            Assert.NotNull(header);
            Assert.Equal(FrameConstruction.StructuralBolted, header.Construction);
            Assert.Equal(132.0, header.Height);
            Assert.Equal(8.0, header.CelosiaStartElevation);
            Assert.Equal(StructuralHeaderFixtures.PlateM, header.LeftPost.LatticePlateCatalogId);
            Assert.Equal(StructuralHeaderFixtures.ReferenceElevations, header.Horizontals.Select(h => h.Elevation).ToArray());
            Assert.NotSame(header, read.Header());
        }

        [Fact]
        public void WhatWasReadOpensInTheEditorOfTheWindowAndGoesBackOutTheSame()
        {
            // The whole trip of «Editar aquí» and «Actualizar» without AutoCAD: the door reads, the editor opens it,
            // and what the editor hands over is what the drawing had.
            var catalog = StructuralHeaderFixtures.Catalog;
            Assert.True(new RackFrameConfigurationFactory(catalog).TryBuildStructural(
                StructuralHeaderTemplateProvider.FromBaseDirectory().Load()[0], 132.0, 42.0, out var drawn, out var reason), reason);
            drawn.Name = "Cabecera 1";
            var read = CabeceraDoorRules.AnswerForOpen(3, "CAB-1", Kind, "Cabecera 1", Envelope(drawn));

            var editor = new CabeceraDraftEditor(read.Header(), catalog, RackFrameTemplateCatalog.All, CabeceraDraftContext.Standalone);

            Assert.True(editor.IsStructural);
            Assert.False(editor.IsDirty);
            Assert.Null(editor.OutputBlockedReason);
            Assert.Equal(Envelope(drawn), Envelope(editor.Snapshot()));
        }

        [Fact]
        public void ActualizarPlansOverAStructuralCabeceraOfTheDrawing()
        {
            var plan = CabeceraDoorRules.PlanApply(Kind, Envelope(StructuralHeaderFixtures.Reference()), Write(StructuralHeaderFixtures.Reference()));

            Assert.True(plan.CanWrite, plan.Reason);
            Assert.Equal(FrameConstruction.StructuralBolted, plan.Project.Header.Construction);
        }

        [Fact]
        public void ActualizarPlansAcrossAChangeOfType()
        {
            // «Tipo de cabecera» was changed in the editor: the drawing still has the other construction.
            var toStructural = CabeceraDoorRules.PlanApply(Kind, Envelope(Formed()), Write(StructuralHeaderFixtures.Reference()));
            var toFormed = CabeceraDoorRules.PlanApply(Kind, Envelope(StructuralHeaderFixtures.Reference()), Write(Formed()));

            Assert.True(toStructural.CanWrite, toStructural.Reason);
            Assert.Equal(FrameConstruction.Formed, toStructural.Project.Header.Construction);
            Assert.True(toFormed.CanWrite, toFormed.Reason);
            Assert.Equal(FrameConstruction.StructuralBolted, toFormed.Project.Header.Construction);
        }

        [Fact]
        public void ADesignWhoseSlotAndConstructionDoNotMatchDoesNotOpenAndIsNotPlannedOver()
        {
            // A structural cabecera in the slot of the formed one: the loose entry refuses it too (INV-12 c).
            var root = JsonNode.Parse(Envelope(Formed())).AsObject();
            root["Header"]["Construction"] = "StructuralBolted";
            var mismatched = root.ToJsonString(new JsonSerializerOptions { WriteIndented = true });

            var read = CabeceraDoorRules.AnswerForOpen(1, "CAB-1", Kind, "Cabecera 1", mismatched);
            var plan = CabeceraDoorRules.PlanApply(Kind, mismatched, Write(Formed()));

            Assert.False(read.Opens);
            Assert.StartsWith("No se pudieron leer los datos de la cabecera.", read.Reason);
            Assert.Null(read.Header());
            Assert.False(plan.CanWrite);
            Assert.Equal("El rack del dibujo no es una cabecera legible: no se escribió nada.", plan.Reason);
        }

        [Fact]
        public void AFormedCabeceraGoesThroughTheDoorWithTheSameBytesAsBefore()
        {
            // The header the door hands to the window is the JSON of the cabecera store, with no field of the
            // structural construction in it.
            var read = CabeceraDoorRules.AnswerForOpen(3, "CAB-1", Kind, "Cabecera 4", Envelope(Formed()));

            Assert.True(read.Opens, read.Reason);
            Assert.Equal(new RackFrameProjectStore().Serialize(Formed()), read.HeaderJson);
            Assert.DoesNotContain("Construction", read.HeaderJson);
            Assert.DoesNotContain("LatticePlate", read.HeaderJson);
            Assert.Equal(FrameConstruction.Formed, read.Header().Construction);
        }
    }
}
