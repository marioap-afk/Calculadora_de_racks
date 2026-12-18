using System;
using System.Linq;
using RackCad.Application.Systems.Mezzanine;
using RackCad.Application.Systems.Shared.Access;
using RackCad.Application.VentanaRackCad;
using RackCad.Application.Workspace;
using RackCad.Domain.Systems.Mezzanine;
using Xunit;

namespace RackCad.Tests
{
    /// <summary>
    /// I-78 Lote 3 (ADR-0074): the design a mezzanine block keeps (<see cref="MezzanineFloorCodec"/>) and the rules of «Traer del dibujo…» and
    /// «Actualizar en el dibujo» (<see cref="MezzanineDoorRules"/>).
    /// </summary>
    public class MezzanineSavedTests
    {
        private static MezzanineFloor Example() => MezzanineExample.Create();

        private static readonly Guid Design = new Guid("0f8fad5b-d9cb-469f-a165-70867728950e");

        private const string Head = "{\"Schema\":\"rackcad-mezzanine/v1\",\"Id\":\"0f8fad5b-d9cb-469f-a165-70867728950e\",";

        [Fact]
        public void Codec_TheDesignComesBackAsItWent()
        {
            var floor = Example() with
            {
                Name = "Piso «norte» ñ",
                Deck = MezzanineDeckType.Board,
                Support = MezzanineSupport.OnRacks,
                GuardrailLeft = false,
                PostSpacing = 60.5,
                Accesses = new[]
                {
                    new MezzanineAccess(MezzanineAccessType.Ladder, MezzanineSide.Left, 100, 18),
                    new MezzanineAccess(MezzanineAccessType.Opening, MezzanineSide.Back, 12.25, 48),
                },
            };

            var back = MezzanineFloorCodec.Read(MezzanineFloorCodec.Write(floor, Design), out var id, out var problem);

            Assert.Null(problem);
            Assert.NotNull(back);
            Assert.Equal(Design, id);
            Assert.Equal(floor with { Accesses = null }, back with { Accesses = null });
            Assert.Equal(floor.Accesses, back.Accesses);
            Assert.Equal(MezzanineFloorCodec.Write(floor, Design), MezzanineFloorCodec.Write(back, id));
            Assert.Throws<ArgumentException>(() => MezzanineFloorCodec.Write(floor, Guid.Empty));
        }

        [Fact]
        public void Codec_TheTextSaysItsSchemaAndNamesTheChoices_NeverTheirNumbers()
        {
            var text = MezzanineFloorCodec.Write(Example(), Design);

            Assert.StartsWith(Head + "\"Floor\":{\"Name\":\"MEZZANINE 1\",\"Length\":480,", text);
            Assert.Contains("\"Deck\":\"SteelDeckBoard\"", text);
            Assert.Contains("\"Support\":\"Structural\"", text);
            Assert.Contains("{\"Type\":\"Stair\",\"Side\":\"Front\",\"Offset\":24,\"Width\":36}", text);
            Assert.Contains("{\"Type\":\"PalletGate\",\"Side\":\"Right\",\"Offset\":90,\"Width\":60}", text);
        }

        [Theory]
        [InlineData(null)]
        [InlineData("")]
        [InlineData("no es json")]
        [InlineData("{\"Schema\":\"rackcad-mezzanine/v2\",\"Floor\":{}}")]
        [InlineData("{\"Floor\":{\"Length\":480}}")]
        [InlineData("{\"Schema\":\"rackcad-mezzanine/v1\"}")]
        [InlineData("{\"Schema\":\"rackcad-mezzanine/v1\",\"Floor\":{\"Deck\":\"Vidrio\"}}")]
        [InlineData("{\"Schema\":\"rackcad-mezzanine/v1\",\"Floor\":{\"Deck\":7}}")]
        [InlineData("{\"Schema\":\"rackcad-mezzanine/v1\",\"Floor\":{\"Accesses\":[{\"Type\":\"Elevador\",\"Side\":\"Front\"}]}}")]
        [InlineData("{\"Schema\":\"rackcad-mezzanine/v1\",\"Floor\":{\"Length\":\"480\"}}")]
        // Without its id, with an empty or malformed one: «Actualizar» could not tell it from another floor.
        [InlineData("{\"Schema\":\"rackcad-mezzanine/v1\",\"Floor\":{\"Length\":480}}")]
        [InlineData("{\"Schema\":\"rackcad-mezzanine/v1\",\"Id\":\"00000000-0000-0000-0000-000000000000\",\"Floor\":{}}")]
        [InlineData("{\"Schema\":\"rackcad-mezzanine/v1\",\"Id\":\"piso-1\",\"Floor\":{}}")]
        // A field this version does not know: a new field is a new version, never dropped by an older RackCad that then updates the block.
        [InlineData("{\"Schema\":\"rackcad-mezzanine/v1\",\"Id\":\"0f8fad5b-d9cb-469f-a165-70867728950e\",\"Floor\":{\"Extra\":1}}")]
        [InlineData("{\"Schema\":\"rackcad-mezzanine/v1\",\"Id\":\"0f8fad5b-d9cb-469f-a165-70867728950e\",\"Floor\":{},\"Otro\":true}")]
        [InlineData("{\"Schema\":\"rackcad-mezzanine/v1\",\"Id\":\"0f8fad5b-d9cb-469f-a165-70867728950e\",\"Floor\":{\"Accesses\":[{\"Type\":\"Stair\",\"Alto\":3}]}}")]
        public void Codec_WhatItCannotReadIsSaid_NeverGuessed(string text)
        {
            Assert.Null(MezzanineFloorCodec.Read(text, out var id, out var problem));
            Assert.Equal(Guid.Empty, id);
            Assert.Equal(MezzanineFloorCodec.NotADesignText, problem);
        }

        [Fact]
        public void Codec_AMissingNumberReadsAsZero_AndThePageThenSaysIt()
        {
            var floor = MezzanineFloorCodec.Read(Head + "\"Floor\":{\"Name\":\"X\",\"Length\":480}}", out var id, out var problem);

            Assert.Null(problem);
            Assert.Equal(Design, id);
            Assert.Equal(480, floor.Length);
            Assert.Equal(0, floor.Width);
            Assert.Empty(floor.AccessesOrEmpty);
            Assert.False(MezzanineRules.IsValid(floor));
        }

        [Fact]
        public void Door_EachActionHasItsCommand()
        {
            Assert.Equal("RACKMEZZANINEINSERTAR", MezzanineDoorRules.CommandOf(MezzanineDoorAction.Insert));
            Assert.Equal("RACKMEZZANINEABRIR", MezzanineDoorRules.CommandOf(MezzanineDoorAction.Open));
            Assert.Equal("RACKMEZZANINEACTUALIZAR", MezzanineDoorRules.CommandOf(MezzanineDoorAction.Update));
            Assert.Equal("RACKCAD_MEZZANINE", MezzanineDoorRules.PayloadKey);
        }

        [Fact]
        public void Door_BringingNeedsNoFloor_UpdatingNeedsItsBlockAndAGoodFloor()
        {
            var session = new SessionId(1);
            var drawing = MezzanineDrawing.Of(Example());

            Assert.Null(MezzanineDoorRules.RefusalOf(new MezzanineInsertRequest(1, session, null, MezzanineDoorAction.Open)));
            Assert.Equal(MezzanineDoorRules.NothingToInsertText, MezzanineDoorRules.RefusalOf(new MezzanineInsertRequest(1, session, null)));
            Assert.Equal(MezzanineDoorRules.NoTargetText, MezzanineDoorRules.RefusalOf(new MezzanineInsertRequest(1, session, drawing, MezzanineDoorAction.Update)));
            Assert.Equal(MezzanineDoorRules.NoTargetText, MezzanineDoorRules.RefusalOf(new MezzanineInsertRequest(1, session, drawing, MezzanineDoorAction.Update, " ", Design)));
            // The block without the id of its design: never updated.
            Assert.Equal(MezzanineDoorRules.NoTargetText, MezzanineDoorRules.RefusalOf(new MezzanineInsertRequest(1, session, drawing, MezzanineDoorAction.Update, "RACKCAD_MEZZANINE_X")));
            Assert.Null(MezzanineDoorRules.RefusalOf(new MezzanineInsertRequest(1, session, drawing, MezzanineDoorAction.Update, "RACKCAD_MEZZANINE_X", Design)));
            // A floor with errors has no plan: there is nothing to redraw the block with; the words are those of updating.
            Assert.Equal(MezzanineDoorRules.NothingToUpdateText, MezzanineDoorRules.RefusalOf(new MezzanineInsertRequest(1, session,
                MezzanineDrawing.Of(Example() with { Length = 0 }), MezzanineDoorAction.Update, "RACKCAD_MEZZANINE_X", Design)));
            var mismatch = new MezzanineDrawing(Example() with { Name = "OTRO" }, drawing.Layout, drawing.Takeoff, drawing.Plan);
            Assert.Equal(MezzanineDoorRules.UpdateMismatchText,
                MezzanineDoorRules.RefusalOf(new MezzanineInsertRequest(1, session, mismatch, MezzanineDoorAction.Update, "RACKCAD_MEZZANINE_X", Design)));
        }

        [Fact]
        public void Door_TheAnswersOfBringingAndUpdating()
        {
            var floor = Example();
            var opened = MezzanineDoorRules.Opened(3, "RACKCAD_MEZZANINE_A", floor, Design);
            Assert.Equal(MezzanineDoorAction.Open, opened.Action);
            Assert.Same(floor, opened.Floor);
            Assert.Equal(Design, opened.Design);
            Assert.Equal(Design, MezzanineDoorRules.Inserted(3, "A", "r", false, 0, Design).Design);
            Assert.Equal(Design, MezzanineDoorRules.DrawnButFailed(3, "A", "x", "r", false, Design).Design);
            Assert.Equal(Guid.Empty, MezzanineDoorRules.Inserted(3, "A", "r", false).Design);
            Assert.False(opened.Inserted);
            Assert.False(opened.Failed);
            Assert.Contains("«RACKCAD_MEZZANINE_A»", opened.Message);
            Assert.Contains("el dibujo no cambió", opened.Message);

            var cancelled = MezzanineDoorRules.NotOpened(3, null, failed: false);
            Assert.Equal(MezzanineDoorRules.OpenCancelledText, cancelled.Message);
            Assert.False(cancelled.Failed);
            Assert.Null(cancelled.Floor);
            Assert.True(MezzanineDoorRules.NotOpened(3, MezzanineDoorRules.NotAMezzanineText, failed: true).Failed);

            var updated = MezzanineDoorRules.Updated(4, "RACKCAD_MEZZANINE_A", 2, "r", false, provisionalBlocks: 1, design: Design);
            Assert.Equal(MezzanineDoorAction.Update, updated.Action);
            Assert.Equal(Design, updated.Design);
            Assert.True(updated.Inserted);
            Assert.Contains("(2 inserciones) en su lugar", updated.Message);
            Assert.Contains("1 bloque se dibujó con geometría provisional", updated.Message);
            Assert.Contains("Un «U» lo deshace", updated.Message);
            Assert.Contains("(1 inserción)", MezzanineDoorRules.Updated(4, "A", 1, "r", false).Message);

            var refused = MezzanineDoorRules.NotUpdated(4, MezzanineDoorRules.TargetNotMezzanineText("X"), null, false);
            Assert.True(refused.Failed);
            Assert.False(refused.Inserted);
            Assert.Equal("No se actualizó el mezzanine: el bloque «X» no es un mezzanine de RackCad, así que no se tocó. El dibujo no cambió.", refused.Message);
            var late = MezzanineDoorRules.UpdatedButFailed(4, "X", "regen.", "r", false, Design);
            Assert.True(late.Inserted && late.Failed);
            Assert.Equal(Design, late.Design);
            Assert.Equal("el bloque «X» guarda otro mezzanine, no el de la página, así que no se tocó; usa «Traer del dibujo…» para ligar la página a él.",
                MezzanineDoorRules.TargetIsAnotherText("X"));
            Assert.Contains("no sabe leer, así que no se tocó", MezzanineDoorRules.TargetUnreadableText("X"));
            Assert.Contains("un «U» deshace la actualización", late.Message);

            Assert.Equal("RackCad: mezzanine 'X' actualizado en su lugar (2 insercion(es)). 480\" x 240\" a 120\".",
                MezzanineDoorRules.UpdateReportOf(MezzanineDrawing.Of(floor), "X", 2, null));
            Assert.StartsWith("RackCad: no se pudo actualizar el mezzanine.", MezzanineDoorRules.UpdateReportOf(null, "X", 0, "boom"));
        }

        [Fact]
        public void Door_TheWaitingTextFollowsTheAction()
        {
            Assert.Equal(MezzanineDoorRules.WaitingText, MezzanineDoorRules.WaitingTextOf(MezzanineDoorAction.Insert, false));
            Assert.Equal(MezzanineDoorRules.TakenText, MezzanineDoorRules.WaitingTextOf(MezzanineDoorAction.Insert, true));
            Assert.Equal(MezzanineDoorRules.OpenTakenText, MezzanineDoorRules.WaitingTextOf(MezzanineDoorAction.Open, true));
            Assert.Equal(MezzanineDoorRules.UpdateWaitingText, MezzanineDoorRules.WaitingTextOf(MezzanineDoorAction.Update, false));
            Assert.All(new[] { MezzanineDoorAction.Insert, MezzanineDoorAction.Open, MezzanineDoorAction.Update }.SelectMany(a => new[]
            {
                MezzanineDoorRules.WaitingTextOf(a, false), MezzanineDoorRules.WaitingTextOf(a, true),
            }), t => Assert.False(string.IsNullOrWhiteSpace(t)));
        }

        [Fact]
        public void Door_StoppingAClosedDrawingAndAnotherDrawingSpeakOfTheAction()
        {
            Assert.Equal(MezzanineDoorRules.StoppedText, MezzanineDoorRules.StoppedTextOf(MezzanineDoorAction.Insert));
            Assert.Equal(MezzanineDoorRules.DrawingClosedText, MezzanineDoorRules.DrawingClosedTextOf(MezzanineDoorAction.Insert));
            Assert.Equal(MezzanineDoorRules.OtherDrawingText, MezzanineDoorRules.OtherDrawingTextOf(MezzanineDoorAction.Insert));
            foreach (var action in new[] { MezzanineDoorAction.Open, MezzanineDoorAction.Update })
            {
                foreach (var text in new[]
                         {
                             MezzanineDoorRules.StoppedTextOf(action), MezzanineDoorRules.DrawingClosedTextOf(action), MezzanineDoorRules.OtherDrawingTextOf(action),
                         })
                {
                    Assert.DoesNotContain("insert", text, StringComparison.OrdinalIgnoreCase);
                }
            }

            Assert.Contains("no traerá nada", MezzanineDoorRules.StoppedTextOf(MezzanineDoorAction.Open));
            Assert.Contains("no actualizará nada", MezzanineDoorRules.StoppedTextOf(MezzanineDoorAction.Update));
            Assert.Contains("«Actualizar en el dibujo» otra vez", MezzanineDoorRules.OtherDrawingTextOf(MezzanineDoorAction.Update));
        }

        [Theory]
        [InlineData(240, "240")]
        [InlineData(196.5, "196.5")]
        [InlineData(240.0625, "240 1/16")]
        [InlineData(0.125, "1/8")]
        [InlineData(36.015625, "36 1/64")]
        [InlineData(-12.0625, "-12 1/16")]
        [InlineData(10.0 / 3.0, "3.3333333333333335")]
        public void Numbers_AFieldWritesALengthSoItReadsBackExactly(double value, string expected)
        {
            var text = AccessNumbers.Field(value);

            Assert.Equal(expected, text);
            Assert.True(AccessNumbers.TryParseLength(text, out var back));
            Assert.Equal(value, back);
        }
    }
}
