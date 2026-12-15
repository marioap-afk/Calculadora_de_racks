#nullable enable
using System.Linq;
using RackCad.Application.Persistence;
using RackCad.Application.ProjectVariables;
using RackCad.Application.VentanaRackCad;
using RackCad.UI.VentanaRackCad;
using Xunit;
using static RackCad.UI.Tests.SelectiveWindowFixtures;

namespace RackCad.UI.Tests
{
    /// <summary>
    /// I-74 Lote 10: under the tramos of a split front, «Variables de los tramos» has the variable of the length of each tramo (but the
    /// calculated one) and of its «Con largueros». Generic sample racks, no data of a client.
    /// </summary>
    public sealed class SelectiveSegmentLinksTests
    {
        /// <summary>«CARGA», a variable Sí/No.</summary>
        private const string VarCarga = "3f6c1a20-5b7e-4c1d-9a2e-0c4b8d7e1f1c";

        private static ProjectVariablesReadResult With(double tramo, bool carga)
            => Variables(Length(VarA, "TRAMO", tramo), new ProjectVariableDocument
            {
                VariableId = VarCarga,
                Name = "CARGA",
                Type = VariableType.Boolean.ToString(),
                Definition = new ProjectVariableDefinitionDocument { Kind = "literal", Value = carga ? 1.0 : 0.0 },
            });

        private static PropertyId TramoLength(int tramo) => SelectivePlace.Segment(0, 1, tramo).Of(SelectiveElementMeasures.SegmentLength);

        private static PropertyId Loaded(int tramo) => SelectivePlace.Segment(0, 1, tramo).Of(SelectiveElementMeasures.SegmentLoaded);

        private static SelectiveLinkedFieldItem Field(SelectiveEditorViewModel editor, string key)
            => Assert.IsType<SelectiveElementFieldItem>(editor.SegmentLinkFields.Single(field => field.Key == key)).Linked;

        [Fact]
        public void EachTramoHasTheVariablesOfItsLengthAndOfItsCargaButTheCalculatedOneHasNoLength()
        {
            var design = SplitSecondFront(20.0);
            var length = design.Bays[1].Segments[0].Length - 5.0;
            var editor = Linkable(design, With(length, carga: false));

            editor.ClickCell(0, 0, control: false, shift: false); // F1 is whole: nothing to link
            Assert.Empty(editor.SegmentLinkFields);
            Assert.False(editor.HasSegmentLinkFields);

            editor.ClickCell(1, 0, control: false, shift: false); // F2, split in two: the second is the calculated one
            Assert.True(editor.HasSegmentLinkFields);
            Assert.Equal(new[] { "sLength0", "sLoaded0", "sLoaded1" }, editor.SegmentLinkFields.Select(field => field.Key));
            Assert.Equal("Tramo 1 · longitud", Field(editor, "sLength0").Label);

            Enter(Field(editor, "sLength0"), "=TRAMO");
            Assert.Equal(length, editor.Draft.Front(0, 1)!.Segments[0].Length, 6);
            Assert.True(editor.Draft.SnapshotForWrite()!.LinkedPropertyFinalStates[TramoLength(0)].IsReference);
            Assert.Equal(length.ToString("0.###", System.Globalization.CultureInfo.InvariantCulture), editor.SegmentRows[0].LengthText); // the table says it

            Enter(Field(editor, "sLoaded1"), "=CARGA");
            Assert.False(editor.Draft.Front(0, 1)!.Segments[1].Loaded);
            Assert.False(editor.SegmentRows[1].Loaded);
            Assert.True(editor.Draft.SnapshotForWrite()!.LinkedPropertyFinalStates[Loaded(1)].IsReference);
        }

        [Fact]
        public void ApplyingTramosThatChangeALinkedOneSaysHowToGetOut()
        {
            var design = SplitSecondFront(20.0);
            var editor = Linkable(design, With(design.Bays[1].Segments[0].Length, carga: true));
            editor.ClickCell(1, 0, control: false, shift: false);
            Enter(Field(editor, "sLength0"), "=TRAMO");

            var refusal = editor.Draft.SetSegments(1, new[]
            {
                new RackCad.Domain.Systems.Selective.SelectiveSegment { Length = design.Bays[1].Segments[0].Length - 4.0, Loaded = true },
                new RackCad.Domain.Systems.Selective.SelectiveSegment { Length = 0.0, Loaded = true },
            }).Error;
            Assert.StartsWith("No se aplicaron los tramos: Longitud de F2 · tramo 1 del fondo 1: la gobierna ", refusal);
        }
    }
}
