using System.Linq;
using RackCad.Application.Systems.PickTower;
using RackCad.Application.VentanaRackCad;
using RackCad.Domain.Systems.PickTower;
using RackCad.Domain.Systems.Selective;

namespace RackCad.UI.VentanaRackCad
{
    /// <summary>What the editable safety needs of the page «Torre de picking» on top of <see cref="IRackCadSafetyPanelHost"/> (I-79, Lote 9).</summary>
    internal interface IPickTowerSafetyPanelHost : IRackCadSafetyPanelHost
    {
        /// <summary>The tower the safety is of.</summary>
        PickTowerRack SafetyTower { get; }
    }

    /// <summary>
    /// I-79 (Lote 9, ADR-0081): the table «Seguridad por poste» and the inspector of a picking tower are the ones of a Dinámico, whose exit is side
    /// A and whose entrance is side B; this part has what differs: the words, and the rules of <see cref="PickTowerSafetyRules"/> (its ends are
    /// also beside a blank front, each face has its own lateral guard, and nothing stands on the floor over a tunnel across).
    /// </summary>
    public sealed partial class RackCadSafetyPanelViewModel
    {
        internal const string TowerGuardByPostText =
            "El protector lateral va ahora por poste: ya no se recalcula al cambiar los frentes. «Volver a la regla de los extremos» lo deshace.";

        private const string TowerGuardRuleText =
            "Regla de los extremos: en los dos lados del primer poste, del último y de los que quedan junto a un frente en blanco. Se recalcula al cambiar los frentes.";

        private const string TowerGuardNote = "Reemplaza la bota de su poste en ese lado, y mide lo que las cabeceras de ese lado, hasta el túnel.";

        private const string TowerFloorNote = "Donde pasa un túnel transversal, el poste no baja al piso: ahí no lleva bota, protector lateral ni defensa.";

        private const string TowerPostFoot =
            "Contado como el BOM: un protector lateral reemplaza la bota de su lado; con «Ambos lados», un desviador cuenta dos piezas; cada cama con guía, una pareja.";

        /// <summary>The safety is the one of a picking tower.</summary>
        public bool IsTower => _host.SafetySystem == RackCadSafetySystem.PickTower;

        private PickTowerRack Tower => (_host as IPickTowerSafetyPanelHost)?.SafetyTower;

        private static PickTowerSide FaceOf(RackCadDefenseEnd end) => end == RackCadDefenseEnd.Exit ? PickTowerSide.A : PickTowerSide.B;

        private bool LateralRule(SelectiveSafetySelection lateral) =>
            IsTower ? PickTowerSafetyRules.GuardFollowsRule(lateral) : RackCadSafetyEdit.LateralFollowsRule(lateral, _host.SafetySystem);

        // Every face of the post that stands on the floor has a guard: there is no bota to choose.
        private bool TowerGuardsEveryFace(RackCadSafetyRow row) =>
            row.SideGuards > 0 && row.SideGuards >= new[] { PickTowerSide.A, PickTowerSide.B }.Count(side => PickTowerSafetyRules.StandsOnFloor(Tower, row.FramePost.Value, side));

        // The floor of a tower is not a numbered level.
        private string LevelText(int level) => IsTower ? PickTowerSafetyRules.LevelText(level) : "N" + N(level + 1);

        private bool TakesDeflector(int line, int level) => PickTowerSafetyRules.TakesDeflector(Tower, line, level);

        private RackCadDefenseEndState TowerDefenseAt(SelectiveSafetySelection defense, int line, RackCadDefenseEnd end)
        {
            // The length written is the one of the shared rule; whether there is one, and the automatic one, are of the tower, as it is drawn.
            var resolved = PickTowerSafetyRules.DefenseAt(defense, Tower, line, FaceOf(end));
            return RackCadSafetyEdit.DefenseAt(defense, line, end, Tower.Fronts.Count + 1) with
            {
                On = resolved > 0,
                Automatic = PickTowerSafetyRules.AutomaticDefense(Tower, line),
                Resolved = resolved,
            };
        }
    }
}
