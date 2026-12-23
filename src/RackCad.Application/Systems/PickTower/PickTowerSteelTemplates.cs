using System;
using System.Collections.Generic;
using System.Linq;
using RackCad.Application.Systems.SteelBeams;
using RackCad.Application.Systems.SteelFrames;
using RackCad.Domain.Systems.PickTower;
using RackCad.Domain.Systems.SteelBeams;
using RackCad.Domain.Systems.SteelFrames;

namespace RackCad.Application.Systems.PickTower
{
    /// <summary>
    /// I-79 (Lote 16, ADR-0088): the templates of frames and beams of the drawing (I-88) the steel of the tunnels takes. The tower carries a copy of each one it uses, so it is
    /// drawn and counted alone; when the template changes in the drawing, the tower takes it with «Actualizar» or «Insertar», as the Owner asked, and meanwhile the page says so.
    /// </summary>
    public static class PickTowerSteelTemplates
    {
        public static PickTowerFrameChoice ChoiceOf(SteelFrameTemplate template) => template == null ? null : new PickTowerFrameChoice(template.Id, template.Name, template.Content);

        public static PickTowerBeamChoice ChoiceOf(SteelBeamTemplate template) => template == null ? null : new PickTowerBeamChoice(template.Id, template.Name, template.Content);

        /// <summary>The tower with each template as the drawing has it now; the same one when none changed or the drawing does not have them.</summary>
        public static PickTowerRack Refreshed(PickTowerRack rack, IReadOnlyList<SteelFrameTemplate> frames, IReadOnlyList<SteelBeamTemplate> beams)
        {
            if (rack?.Steel is not { IsOn: true } steel) return rack; // turned off, it keeps what it had: nothing to write
            var now = steel with
            {
                Frame = Newest(steel.Frame, frames),
                Beam = Newest(steel.Beam, beams),
                Tie = Newest(steel.Tie, beams),
                Cross = (steel.Cross ?? Array.Empty<PickTowerCrossSteel>()).Select(cross => cross == null ? null : cross with
                {
                    Frame = Newest(cross.Frame, frames),
                    Transfer = Newest(cross.Transfer, frames),
                    Tie = Newest(cross.Tie, beams),
                    Tip = Newest(cross.Tip, beams),
                }).ToArray(),
            };
            return now.Equals(steel) ? rack : rack with { Steel = now };
        }

        /// <summary>The names of the templates the tower carries as they were and the drawing has changed: the tower takes them with «Actualizar» or «Insertar».</summary>
        public static IReadOnlyList<string> Changed(PickTowerRack rack, IReadOnlyList<SteelFrameTemplate> frames, IReadOnlyList<SteelBeamTemplate> beams)
        {
            if (rack?.Steel is not { IsOn: true } steel) return Array.Empty<string>();
            var names = new List<string>();
            void See<T>(T choice, T newest) where T : class
            {
                if (choice != null && !Equals(choice, newest) && NameOf(newest) is { } name && !names.Contains(name, StringComparer.CurrentCultureIgnoreCase)) names.Add(name);
            }

            See(steel.Frame, Newest(steel.Frame, frames));
            See(steel.Beam, Newest(steel.Beam, beams));
            See(steel.Tie, Newest(steel.Tie, beams));
            foreach (var cross in (steel.Cross ?? Array.Empty<PickTowerCrossSteel>()).Where(one => one != null))
            {
                See(cross.Frame, Newest(cross.Frame, frames));
                See(cross.Transfer, Newest(cross.Transfer, frames));
                See(cross.Tie, Newest(cross.Tie, beams));
                See(cross.Tip, Newest(cross.Tip, beams));
            }

            return names;
        }

        /// <summary>«La plantilla «MR-21» cambió en el dibujo: la torre la toma al actualizar.»; null when none did.</summary>
        public static string ChangedText(IReadOnlyList<string> names) => names == null || names.Count == 0 ? null
            : (names.Count == 1 ? "La plantilla «" + names[0] + "» cambió" : "Las plantillas «" + string.Join("», «", names) + "» cambiaron")
              + " en el dibujo: la torre " + (names.Count == 1 ? "la toma" : "las toma") + " al actualizar o insertar.";

        private static PickTowerFrameChoice Newest(PickTowerFrameChoice choice, IReadOnlyList<SteelFrameTemplate> templates) =>
            choice == null ? null : templates?.FirstOrDefault(template => SteelFrameTemplates.SameId(template.Id, choice.TemplateId)) is { } now ? ChoiceOf(now) : choice;

        private static PickTowerBeamChoice Newest(PickTowerBeamChoice choice, IReadOnlyList<SteelBeamTemplate> templates) =>
            choice == null ? null : templates?.FirstOrDefault(template => SteelBeamTemplates.SameId(template.Id, choice.TemplateId)) is { } now ? ChoiceOf(now) : choice;

        private static string NameOf(object choice) => choice switch
        {
            PickTowerFrameChoice frame => frame.TemplateName,
            PickTowerBeamChoice beam => beam.TemplateName,
            _ => null,
        };
    }
}
