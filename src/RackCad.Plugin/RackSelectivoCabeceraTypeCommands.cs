using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using Autodesk.AutoCAD.ApplicationServices;
using Autodesk.AutoCAD.DatabaseServices;
using Autodesk.AutoCAD.Runtime;
using RackCad.Application.Persistence;
using RackCad.Application.Systems.Selective;
using RackCad.Application.VentanaRackCad;
using RackCad.Plugin.Drawing;
using AcApplication = Autodesk.AutoCAD.ApplicationServices.Application;

namespace RackCad.Plugin
{
    /// <summary>
    /// I-75: RACKCABECERATIPO takes the «cabecera tipo» of one Selectivo to every other Selectivo of the drawing whose cabecera tipo has the
    /// same name (compared without case). Each rack it reaches is opened as the RackCad window opens it (its effective design, its linked
    /// properties), takes the recipe with <see cref="SelectiveDraftEditor.SetCabeceraType"/>, and is written by the same drawing half as its
    /// «Actualizar» (<see cref="RackSelectivoCommands.ApplySelectiveEdit"/>): every view of the rack is redrawn in place. A rack that already
    /// has that recipe is not touched; one that cannot be opened or recomposed is said and left as it is. It is ONE command, so one «U»
    /// undoes it. The rack picked is the source and is not rewritten: write it first with «Actualizar».
    /// </summary>
    public sealed class RackSelectivoCabeceraTypeCommands
    {
        [CommandMethod("RACKCABECERATIPO")]
        public void PropagateCabeceraType()
        {
            var document = AcApplication.DocumentManager.MdiActiveDocument;
            if (document == null) return;
            var editor = document.Editor;

            try
            {
                if (!RackCommandSupport.PickRackBlock(document, "\nSelecciona el Selectivo cuya cabecera tipo se lleva a los demás: ", out var embed, out _))
                {
                    return;
                }

                if (embed == null || !string.Equals(embed.Kind, RackEmbedDocument.KindSelective, StringComparison.Ordinal))
                {
                    editor.WriteMessage("\nRackCad: RACKCABECERATIPO trabaja con un Selectivo; ese objeto no lo es.");
                    return;
                }

                var registry = RackSelectivoCommands.ReadProjectVariables(document, out _);
                var source = SelectiveEditorOpen.Resolve(new SelectivePalletDesignStore().Deserialize(embed.Design), registry);
                if (!source.IsOpen)
                {
                    editor.WriteMessage("\nRackCad: " + source.Error);
                    return;
                }

                var type = source.Design.CabeceraType;
                if (type?.Cabecera == null || string.IsNullOrWhiteSpace(type.Name))
                {
                    editor.WriteMessage("\nRackCad: ese rack no tiene cabecera tipo. Hazla en la ventana RackCad («Avanzado» › «Hacer tipo»), «Actualizar», y vuelve a correr la orden.");
                    return;
                }

                var targets = OtherSelectives(document, embed.Id);
                var catalog = LateralHeaderDrawService.LoadCatalog();
                var recipe = Recipe(type.Cabecera);
                var updated = new List<string>();
                var unchanged = 0;
                var failed = new List<string>();

                foreach (var (blockId, target) in targets)
                {
                    var label = string.IsNullOrWhiteSpace(target.Name) ? target.Id : target.Name.Trim();
                    SelectivePalletDesignDocument saved;
                    try
                    {
                        saved = new SelectivePalletDesignStore().Deserialize(target.Design);
                    }
                    catch (System.Exception ex)
                    {
                        failed.Add(label + " (no se pudieron leer sus datos: " + ex.Message + ")");
                        continue;
                    }

                    var open = SelectiveEditorOpen.Resolve(saved, registry);
                    if (!open.IsOpen)
                    {
                        // Only a rack of the same type matters; one that cannot be opened is said, because it might be one.
                        failed.Add(label + " (" + open.Error + ")");
                        continue;
                    }

                    var current = open.Design.CabeceraType;
                    if (current?.Cabecera == null || !string.Equals(current.Name?.Trim(), type.Name.Trim(), StringComparison.OrdinalIgnoreCase))
                    {
                        continue; // another type, or none: not this command's
                    }

                    if (string.Equals(Recipe(current.Cabecera), recipe, StringComparison.Ordinal))
                    {
                        unchanged++;
                        continue;
                    }

                    var draft = new SelectiveDraftEditor(catalog);
                    draft.LoadFrom(open.Design, open.LinkedPropertyStates, target.Name);
                    var edit = draft.SetCabeceraType(current.Name, type.Cabecera); // the rack keeps how it spells the name
                    if (edit.Refused || !draft.Recompose())
                    {
                        failed.Add(label + " (" + (edit.Refused ? edit.Error : draft.LastError) + ")");
                        continue;
                    }

                    var outcome = new RackCad.UI.Systems.Selective.SelectiveDraftOutcome(
                        target.Id, target.Name, draft.Design, draft.System, draft.LinkedPropertyFinalStates);
                    var (redrawn, _) = RackSelectivoCommands.ApplySelectiveEdit(document, blockId, target, saved, registry, outcome);
                    if (redrawn > 0) updated.Add(label);
                    else failed.Add(label + " (no se redibujó; conserva su dibujo anterior)");
                }

                var text = "\nRackCad: cabecera tipo «" + type.Name.Trim() + "»: "
                    + updated.Count.ToString(CultureInfo.InvariantCulture) + " rack(s) actualizado(s)"
                    + (updated.Count > 0 ? " (" + string.Join(", ", updated) + ")" : string.Empty)
                    + (unchanged > 0 ? "; " + unchanged.ToString(CultureInfo.InvariantCulture) + " ya la tenía(n)" : string.Empty) + ".";
                if (failed.Count > 0) text += "\nRackCad: no se actualizaron: " + string.Join("; ", failed) + ".";
                editor.WriteMessage(text);
            }
            catch (System.Exception ex)
            {
                RackCommandSupport.Report(ex);
            }
        }

        // The Selectivos of the drawing but the source, each once (by its GUID), with the first view-block found of it.
        private static List<(ObjectId BlockId, RackEmbedDocument Embed)> OtherSelectives(Document document, string sourceId)
        {
            var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            var racks = new List<(ObjectId, RackEmbedDocument)>();
            using (document.LockDocument())
            using (var transaction = document.Database.TransactionManager.StartTransaction())
            {
                foreach (var envelope in RackBlockFinder.ScanEnvelopes(transaction, document.Database, includeReferenceCount: false))
                {
                    var embed = envelope.Embed;
                    if (embed == null || string.IsNullOrEmpty(embed.Id) || !string.Equals(embed.Kind, RackEmbedDocument.KindSelective, StringComparison.Ordinal)) continue;
                    if (string.Equals(embed.Id, sourceId, StringComparison.OrdinalIgnoreCase) || !seen.Add(embed.Id)) continue;
                    racks.Add((envelope.DefinitionId, embed));
                }

                transaction.Commit();
            }

            return racks.OrderBy(rack => rack.Item2.Name ?? string.Empty, StringComparer.OrdinalIgnoreCase).ToList();
        }

        // The persisted recipe of a type, without its name (the name is compared on its own).
        private static string Recipe(Domain.RackFrames.RackFrameConfiguration cabecera)
        {
            var document = RackFrameProjectDocument.FromConfiguration(cabecera);
            document.Name = null;
            return System.Text.Json.JsonSerializer.Serialize(document);
        }
    }
}
