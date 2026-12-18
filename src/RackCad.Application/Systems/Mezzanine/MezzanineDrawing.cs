using System.Collections.Generic;
using RackCad.Application.Systems.Shared.Access;
using RackCad.Domain.Systems.Mezzanine;

namespace RackCad.Application.Systems.Mezzanine
{
    /// <summary>
    /// I-78 Lote 2: everything the page shows of a floor with no error, built once from it: its layout, its list of pieces and its plan. The
    /// page previews this very plan and «Insertar en el dibujo…» hands this very object to AutoCAD; all of it is immutable.
    /// </summary>
    public sealed record MezzanineDrawing(MezzanineFloor Floor, MezzanineLayout Layout, IReadOnlyList<MezzanineTakeoffLine> Takeoff, AccessSketch Plan)
    {
        /// <summary>The drawing of <paramref name="floor"/>; null when it has an error.</summary>
        public static MezzanineDrawing Of(MezzanineFloor floor)
        {
            var layout = MezzanineLayoutBuilder.Build(floor);
            return layout == null ? null : new MezzanineDrawing(floor, layout, MezzanineTakeoff.Of(layout), MezzaninePlan.Build(layout));
        }
    }

    /// <summary>I-78 Lote 2: the floor the page opens with: a generic one, with its own structure, a stair and a pallet gate.</summary>
    public static class MezzanineExample
    {
        /// <summary>
        /// The name the page starts with. I-78 Lote 4: it stands for the automatic one («Mezzanine N»), like the name of a template, so two
        /// mezzanines inserted without touching the name never share it.
        /// </summary>
        public const string Name = "MEZZANINE 1";

        public static MezzanineFloor Create() => new MezzanineFloor(
            Name,
            Length: 480,
            Width: 240,
            Elevation: 120,
            Deck: MezzanineDeckType.SteelDeckBoard,
            PanelLength: AccessStandards.DeckPanelLength,
            PanelWidth: AccessStandards.DeckPanelWidth,
            Support: MezzanineSupport.Structural,
            ColumnSpanX: 240,
            ColumnSpanY: 240,
            JoistSpacing: 48,
            GuardrailFront: true,
            GuardrailRight: true,
            GuardrailBack: true,
            GuardrailLeft: true,
            PostSpacing: AccessStandards.GuardrailPostSpacing,
            StairMaxRiser: AccessStandards.StairMaxRiser,
            StairTread: AccessStandards.StairTread,
            Accesses: new[]
            {
                new MezzanineAccess(MezzanineAccessType.Stair, MezzanineSide.Front, 24, AccessStandards.StairWidth),
                new MezzanineAccess(MezzanineAccessType.PalletGate, MezzanineSide.Right, 90, AccessStandards.PalletGateWidth),
            });

        /// <summary>A new access of that type with its default width, at the start of the front.</summary>
        public static MezzanineAccess NewAccess(MezzanineAccessType type) => new MezzanineAccess(type, MezzanineSide.Front, 0, type switch
        {
            MezzanineAccessType.Stair => AccessStandards.StairWidth,
            MezzanineAccessType.PalletGate => AccessStandards.PalletGateWidth,
            MezzanineAccessType.Ladder => AccessStandards.LadderWidth,
            _ => 48.0,
        });
    }
}
