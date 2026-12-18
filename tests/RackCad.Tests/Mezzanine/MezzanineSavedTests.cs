using System.Linq;
using RackCad.Application.Systems.Mezzanine;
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

            var back = MezzanineFloorCodec.Read(MezzanineFloorCodec.Write(floor), out var problem);

            Assert.Null(problem);
            Assert.NotNull(back);
            Assert.Equal(floor with { Accesses = null }, back with { Accesses = null });
            Assert.Equal(floor.Accesses, back.Accesses);
            Assert.Equal(MezzanineFloorCodec.Write(floor), MezzanineFloorCodec.Write(back));
        }

        [Fact]
        public void Codec_TheTextSaysItsSchemaAndNamesTheChoices_NeverTheirNumbers()
        {
            var text = MezzanineFloorCodec.Write(Example());

            Assert.StartsWith("{\"Schema\":\"rackcad-mezzanine/v1\",\"Floor\":{\"Name\":\"MEZZANINE 1\",\"Length\":480,", text);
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
        public void Codec_WhatItCannotReadIsSaid_NeverGuessed(string text)
        {
            Assert.Null(MezzanineFloorCodec.Read(text, out var problem));
            Assert.Equal(MezzanineFloorCodec.NotADesignText, problem);
        }

        [Fact]
        public void Codec_AMissingNumberReadsAsZero_AndThePageThenSaysIt()
        {
            var floor = MezzanineFloorCodec.Read("{\"Schema\":\"rackcad-mezzanine/v1\",\"Floor\":{\"Name\":\"X\",\"Length\":480,\"Extra\":1}}", out var problem);

            Assert.Null(problem);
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
            Assert.Equal(MezzanineDoorRules.NoTargetText, MezzanineDoorRules.RefusalOf(new MezzanineInsertRequest(1, session, drawing, MezzanineDoorAction.Update, " ")));
            Assert.Null(MezzanineDoorRules.RefusalOf(new MezzanineInsertRequest(1, session, drawing, MezzanineDoorAction.Update, "RACKCAD_MEZZANINE_X")));
            // A floor with errors has no plan: there is nothing to redraw the block with.
            Assert.Equal(MezzanineDoorRules.NothingToInsertText, MezzanineDoorRules.RefusalOf(new MezzanineInsertRequest(1, session,
                MezzanineDrawing.Of(Example() with { Length = 0 }), MezzanineDoorAction.Update, "RACKCAD_MEZZANINE_X")));
        }

        [Fact]
        public void Door_TheAnswersOfBringingAndUpdating()
        {
            var floor = Example();
            var opened = MezzanineDoorRules.Opened(3, "RACKCAD_MEZZANINE_A", floor);
            Assert.Equal(MezzanineDoorAction.Open, opened.Action);
            Assert.Same(floor, opened.Floor);
            Assert.False(opened.Inserted);
            Assert.False(opened.Failed);
            Assert.Contains("«RACKCAD_MEZZANINE_A»", opened.Message);
            Assert.Contains("el dibujo no cambió", opened.Message);

            var cancelled = MezzanineDoorRules.NotOpened(3, null, failed: false);
            Assert.Equal(MezzanineDoorRules.OpenCancelledText, cancelled.Message);
            Assert.False(cancelled.Failed);
            Assert.Null(cancelled.Floor);
            Assert.True(MezzanineDoorRules.NotOpened(3, MezzanineDoorRules.NotAMezzanineText, failed: true).Failed);

            var updated = MezzanineDoorRules.Updated(4, "RACKCAD_MEZZANINE_A", 2, "r", false, provisionalBlocks: 1);
            Assert.Equal(MezzanineDoorAction.Update, updated.Action);
            Assert.True(updated.Inserted);
            Assert.Contains("(2 inserciones) en su lugar", updated.Message);
            Assert.Contains("1 bloque se dibujó con geometría provisional", updated.Message);
            Assert.Contains("Un «U» lo deshace", updated.Message);
            Assert.Contains("(1 inserción)", MezzanineDoorRules.Updated(4, "A", 1, "r", false).Message);

            var refused = MezzanineDoorRules.NotUpdated(4, MezzanineDoorRules.TargetNotMezzanineText("X"), null, false);
            Assert.True(refused.Failed);
            Assert.False(refused.Inserted);
            Assert.Equal("No se actualizó el mezzanine: el bloque «X» no es un mezzanine de RackCad, así que no se tocó. El dibujo no cambió.", refused.Message);
            var late = MezzanineDoorRules.UpdatedButFailed(4, "X", "regen.", "r", false);
            Assert.True(late.Inserted && late.Failed);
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
    }
}
