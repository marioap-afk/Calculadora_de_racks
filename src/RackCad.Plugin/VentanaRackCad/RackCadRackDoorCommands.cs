using Autodesk.AutoCAD.Runtime;
using RackCad.Application.Diagnostics;
using RackCad.Application.Persistence;
using RackCad.Application.ProjectVariables;
using RackCad.Application.VentanaRackCad;
using RackCad.Application.Views.Placement; // T6 ui (O-3): RackJigPrompt
using AcApplication = Autodesk.AutoCAD.ApplicationServices.Application;

namespace RackCad.Plugin.VentanaRackCad
{
    /// <summary>
    /// The two commands of the door of the RackCad window (I-64 A-14, line D). The window starts them; each takes the request that waits in
    /// the door (<see cref="RackCadRackDoorPort"/>) and answers with its number. Without a request, or for a request of another drawing,
    /// it writes nothing. RACKDINAMICOABRIR only reads (no undo marker, no history); RACKDINAMICOAPLICAR writes the copies of the draft with
    /// the drawing half of RACKEDITAR, so one «U» undoes the whole update. They run in their own command context, where the read of the
    /// drawing and its transaction belong. The Selectivo has its own pair (Selectivo E1-A), RACKSELECTIVOABRIR and RACKSELECTIVOAPLICAR,
    /// with the same rules; both read the register of project variables, as RACKEDITAR does before its window exists. Its second delivery
    /// adds RACKSELECTIVOINSERTAR («Insertar vista…») and RACKSELECTIVONUEVO (a new Selectivo of the window), as Dinámico has them.
    /// </summary>
    public sealed class RackCadRackDoorCommands
    {
        private const string OtherDrawingText = "La orden corrió en otro dibujo que el del rack: no se hizo nada. Vuelve al dibujo del rack e inténtalo de nuevo.";

        [CommandMethod("RACKDINAMICOABRIR", CommandFlags.NoUndoMarker | CommandFlags.NoHistory)]
        public void ReadDesign()
        {
            var door = RackCadRackDoorPort.Current;
            var document = AcApplication.DocumentManager.MdiActiveDocument;
            if (document == null) return;

            var pending = RackCadRackDoorPort.TakePendingRead();
            if (pending == null)
            {
                document.Editor.WriteMessage("\nRACKDINAMICOABRIR la usa la ventana RackCad: no hay ninguna lectura pendiente.");
                return;
            }

            try
            {
                if (pending.Document != RackCadRackDoorPort.KeyOf(document))
                {
                    door?.AnswerRead(new RackDesignRead(pending.RequestId, pending.RackId, false, null, null, null, OtherDrawingText));
                    return;
                }

                var blocks = RackCommandSupport.FindRackBlocks(document, pending.RackId);
                if (blocks.Count == 0)
                {
                    door?.AnswerRead(new RackDesignRead(pending.RequestId, pending.RackId, false, null, null, null, "El rack no está en el dibujo."));
                    return;
                }

                // M-02 of the review of Selectivo: the window opens the design of one view, so the views must carry the same one.
                var siblings = RackSiblingDesigns.Compare(pending.RackId, Views(blocks));
                if (!siblings.Coincide && !RackCadRackDoorPort.TakesTheChosenView(pending.RequestId, pending.RackId, ref siblings, blocks))
                {
                    door?.AnswerRead(new RackDesignRead(pending.RequestId, pending.RackId, false, null, null, null, siblings.Reason));
                    return;
                }

                var embed = blocks[0].Embed;
                if (embed == null || string.IsNullOrEmpty(embed.Design))
                {
                    door?.AnswerRead(new RackDesignRead(pending.RequestId, pending.RackId, false, embed?.Kind, embed?.Name, null, "El rack no tiene datos editables."));
                    return;
                }

                door?.AnswerRead(new RackDesignRead(pending.RequestId, pending.RackId, true, embed.Kind, embed.Name, embed.Design, null,
                    RackPropertiesDoorData.Read(document, blocks[0].BlockId)) // T4 va: the tab «Propiedades» (VA-07)
                {
                    Templates = DrawingTemplatesData.Offered(document), // I-76
                    Variables = string.Equals(embed.Kind, RackEmbedDocument.KindDynamic, System.StringComparison.OrdinalIgnoreCase)
                        ? RackSelectivoCommands.ReadProjectVariables(document) : null, // I-74 Lote 15
                });
            }
            catch (System.Exception ex)
            {
                RackLog.Exception("RackCadRackDoorCommands.ReadDesign", ex);
                door?.AnswerRead(new RackDesignRead(pending.RequestId, pending.RackId, false, null, null, null, ex.Message));
            }
        }

        // I-74 Lote 15 (ADR-0064): the draft of a Dinámico is written only with the numbers its variables give now. I-77-L02 (ADR-0063): and with the
        // items of its BOM, which go in the project of the rack (project; null in a new one).
        private static string Refusal(Autodesk.AutoCAD.ApplicationServices.Document document, RackCadRackDoorPort.PendingWrite pending, RackProject project)
        {
            var registry = RackSelectivoCommands.ReadProjectVariables(document);
            var catalog = RackCad.Plugin.Drawing.LateralHeaderDrawService.LoadCatalog();
            return RackDoorRules.DynamicWriteRefusal(pending.Design, registry, catalog, newRack: project == null)
                   ?? (project == null ? RackDoorRules.NewRackItemsRefusal(pending.BomItems, registry, catalog) : RackDoorRules.ItemsRefusal(project, pending.BomItems, registry, catalog));
        }

        [CommandMethod("RACKDINAMICOAPLICAR")]
        public void WriteDesign()
        {
            var door = RackCadRackDoorPort.Current;
            var document = AcApplication.DocumentManager.MdiActiveDocument;
            if (document == null) return;

            var pending = RackCadRackDoorPort.TakePendingWrite();
            if (pending == null)
            {
                document.Editor.WriteMessage("\nRACKDINAMICOAPLICAR la usa la ventana RackCad: no hay ningún borrador pendiente de escribir.");
                return;
            }

            door?.Started(pending.RequestId);

            try
            {
                if (pending.Document != RackCadRackDoorPort.KeyOf(document))
                {
                    door?.AnswerWrite(new RackDesignWritten(pending.RequestId, pending.RackId, false, OtherDrawingText));
                    return;
                }

                var blocks = RackCommandSupport.FindRackBlocks(document, pending.RackId);
                if (blocks.Count == 0)
                {
                    door?.AnswerWrite(new RackDesignWritten(pending.RequestId, pending.RackId, false, "El rack ya no está en el dibujo: no se escribió nada."));
                    return;
                }

                // M-02 of the review of Selectivo: the draft is written in every view, so they must carry the same design.
                var siblings = RackSiblingDesigns.Compare(pending.RackId, Views(blocks));
                if (!siblings.Coincide && !RackCadRackDoorPort.TakesTheChosenView(pending.RequestId, pending.RackId, ref siblings, blocks))
                {
                    door?.AnswerWrite(new RackDesignWritten(pending.RequestId, pending.RackId, false, siblings.Reason));
                    return;
                }

                var (blockId, embed) = blocks[0];
                var project = new RackProjectStore().Deserialize(embed.Design);
                if (project?.DynamicDesign == null)
                {
                    door?.AnswerWrite(new RackDesignWritten(pending.RequestId, pending.RackId, false, "El rack del dibujo no es un Dinámico legible: no se escribió nada."));
                    return;
                }

                if (Refusal(document, pending, project) is { } stale)
                {
                    door?.AnswerWrite(new RackDesignWritten(pending.RequestId, pending.RackId, false, stale));
                    return;
                }

                // «Written» only when a view was redrawn: the drawing half can stop before any geometry, or redraw nothing (I-08).
                var (redrawn, erased) = RackDinamicoCommands.ApplyDynamicEdit(
                    document, blockId, embed, project,
                    new RackCad.UI.Systems.Dynamic.DynamicDraftOutcome(pending.RackId, pending.Name, pending.Design, pending.System));
                door?.AnswerWrite(RackPropertiesDoorData.WithRackProperties(document, pending.RackId, pending.Properties,
                    RackDoorRules.AnswerForApply(pending.RequestId, pending.RackId, redrawn, erased))); // T4 va: and its properties (VA-07)
            }
            catch (System.Exception ex)
            {
                RackCommandSupport.Report(ex);
                door?.AnswerWrite(new RackDesignWritten(pending.RequestId, pending.RackId, false, "No se pudo escribir: " + ex.Message));
            }
        }

        /// <summary>
        /// «Insertar vista…» of the window (step 4 of Dinámico; decision 10 of the prototype: the draft is first written in the views that
        /// exist): the drawing half of RACKEDITAR with an insertion, as «Insertar» of the classic editor does on a rack of the drawing. It
        /// redraws every view of the rack with the draft, then places the new views as linked copies (the same identity) with the jig. The
        /// answer counts the views of the rack before and after, so «inserted» means placed.
        /// </summary>
        [CommandMethod("RACKDINAMICOINSERTAR")]
        public void InsertViews()
        {
            using var jigPrompt = RackJigPrompt.Scope(RackJigPrompt.DynamicView); // T6 ui (O-3): the jig names the view of the Dinámico
            var door = RackCadRackDoorPort.Current;
            var document = AcApplication.DocumentManager.MdiActiveDocument;
            if (document == null) return;

            var pending = RackCadRackDoorPort.TakePendingInsert();
            if (pending == null)
            {
                document.Editor.WriteMessage("\nRACKDINAMICOINSERTAR la usa la ventana RackCad: no hay ninguna vista pendiente de insertar.");
                return;
            }

            door?.Started(pending.RequestId);

            try
            {
                if (pending.Document != RackCadRackDoorPort.KeyOf(document))
                {
                    door?.AnswerWrite(new RackDesignWritten(pending.RequestId, pending.RackId, false, OtherDrawingText));
                    return;
                }

                var blocks = RackCommandSupport.FindRackBlocks(document, pending.RackId);
                if (blocks.Count == 0)
                {
                    door?.AnswerWrite(new RackDesignWritten(pending.RequestId, pending.RackId, false, "El rack ya no está en el dibujo: no se escribió nada."));
                    return;
                }

                // M-02 of the review of Selectivo: the draft is first written in every view, so they must carry the same design.
                var siblings = RackSiblingDesigns.Compare(pending.RackId, Views(blocks));
                if (!siblings.Coincide)
                {
                    door?.AnswerWrite(new RackDesignWritten(pending.RequestId, pending.RackId, false, siblings.Reason));
                    return;
                }

                var (blockId, embed) = blocks[0];
                var project = new RackProjectStore().Deserialize(embed.Design);
                if (project?.DynamicDesign == null)
                {
                    door?.AnswerWrite(new RackDesignWritten(pending.RequestId, pending.RackId, false, "El rack del dibujo no es un Dinámico legible: no se escribió nada."));
                    return;
                }

                if (Refusal(document, pending, project) is { } stale)
                {
                    door?.AnswerWrite(new RackDesignWritten(pending.RequestId, pending.RackId, false, stale));
                    return;
                }

                var (redrawn, erased) = RackDinamicoCommands.ApplyDynamicEdit(
                    document, blockId, embed, project,
                    RackCad.UI.Systems.Dynamic.DynamicDraftOutcome.Inserting(pending.RackId, pending.Name, pending.Design, pending.System, pending.Views),
                    RackCad.Plugin.Views.RackViewRowPlacer.For(pending.Placement)); // I-90 (V11): the placement the panel chose
                var inserted = System.Math.Max(0, RackCommandSupport.FindRackBlocks(document, pending.RackId).Count - (blocks.Count - erased));
                door?.AnswerWrite(RackCad.Application.VentanaRackCad.RackViewInsertPartial.Tell(RackDoorRules.AnswerForInsert(pending.RequestId, pending.RackId, redrawn, erased, inserted), pending.Views?.Count ?? 0, inserted)); // I-90 (A-1)
            }
            catch (System.Exception ex)
            {
                RackCommandSupport.Report(ex);
                door?.AnswerWrite(new RackDesignWritten(pending.RequestId, pending.RackId, false, "No se pudo insertar: " + ex.Message));
            }
        }

        /// <summary>
        /// A new Dinámico made in the window (step 4 of Dinámico): the insertion of a new rack, by the same dispatch as the classic editor
        /// opened from «Nuevo» (RACKNUEVO), with the identity the window gave it and the automatic name of I-60 when it has none. The answer
        /// counts the views of that identity that were placed, and gives the name the drawing holds.
        /// </summary>
        [CommandMethod("RACKDINAMICONUEVO")]
        public void InsertNewRack()
        {
            var door = RackCadRackDoorPort.Current;
            var document = AcApplication.DocumentManager.MdiActiveDocument;
            if (document == null) return;

            var pending = RackCadRackDoorPort.TakePendingNew();
            if (pending == null)
            {
                document.Editor.WriteMessage("\nRACKDINAMICONUEVO la usa la ventana RackCad: no hay ningún rack nuevo pendiente de insertar.");
                return;
            }

            door?.Started(pending.RequestId);

            try
            {
                if (pending.Document != RackCadRackDoorPort.KeyOf(document))
                {
                    door?.AnswerWrite(new RackDesignWritten(pending.RequestId, pending.RackId, false, OtherDrawingText));
                    return;
                }

                if (RackCommandSupport.FindRackBlocks(document, pending.RackId).Count > 0)
                {
                    door?.AnswerWrite(new RackDesignWritten(pending.RequestId, pending.RackId, false, "Ya hay un rack con esa identidad en el dibujo: no se insertó nada."));
                    return;
                }

                if (Refusal(document, pending, null) is { } stale)
                {
                    door?.AnswerWrite(new RackDesignWritten(pending.RequestId, pending.RackId, false, stale, StaleDraft: true)); // with «Volver a abrir»
                    return;
                }

                RackMenuCommands.DispatchInsertion(document,
                    RackCad.UI.Systems.Dynamic.DynamicDraftOutcome.NewRackRequest(pending.RackId, pending.Name, pending.Design, pending.System, pending.Views,
                        pending.SourceDesignJson, pending.BomItems?.Items), // T6 lib (UT-S10): a design of the library carries its project, as the classic editor
                    RackCad.Plugin.Views.RackViewRowPlacer.For(pending.Placement)); // I-90 (V11): the placement the panel chose
                var placed = RackCommandSupport.FindRackBlocks(document, pending.RackId);
                door?.AnswerWrite(RackPropertiesDoorData.WithNewRackProperties(document, pending.RackId, pending.Properties,
                    RackCad.Application.VentanaRackCad.RackViewInsertPartial.Tell(RackDoorRules.AnswerForNewRack(pending.RequestId, pending.RackId, placed.Count, placed.Count > 0 ? placed[0].Embed?.Name : null),
                        pending.Views?.Count ?? 0, placed.Count))); // T6 pr: and its properties (VA-S9); I-90 (A-1)
            }
            catch (System.Exception ex)
            {
                RackCommandSupport.Report(ex);
                door?.AnswerWrite(new RackDesignWritten(pending.RequestId, pending.RackId, false, "No se pudo insertar el rack nuevo: " + ex.Message));
            }
        }

        /// <summary>
        /// The read of a Selectivo for the window (Selectivo E1-A): what RACKEDITAR reads and decides before its window exists — the inner
        /// design of the rack, the register of project variables and <c>SelectiveEditorOpen.Resolve</c> — with no undo marker and no
        /// history. A broken variable reference blocks the opening exactly as it blocks RACKEDITAR. A rack that opens carries the dimension
        /// styles of the drawing, which RACKEDITAR also reads before it opens (S-27).
        /// </summary>
        [CommandMethod("RACKSELECTIVOABRIR", CommandFlags.NoUndoMarker | CommandFlags.NoHistory)]
        public void ReadSelectiveDesign()
        {
            var door = RackCadRackDoorPort.Current;
            var document = AcApplication.DocumentManager.MdiActiveDocument;
            if (document == null) return;

            var pending = RackCadRackDoorPort.TakePendingSelectiveRead();
            if (pending == null)
            {
                document.Editor.WriteMessage("\nRACKSELECTIVOABRIR la usa la ventana RackCad: no hay ninguna lectura pendiente.");
                return;
            }

            try
            {
                if (pending.Document != RackCadRackDoorPort.KeyOf(document))
                {
                    door?.AnswerSelectiveRead(SelectiveDesignRead.Refused(pending.RequestId, pending.RackId, null, null, OtherDrawingText));
                    return;
                }

                var blocks = RackCommandSupport.FindRackBlocks(document, pending.RackId);
                if (blocks.Count == 0)
                {
                    door?.AnswerSelectiveRead(SelectiveDesignRead.Refused(pending.RequestId, pending.RackId, null, null, "El rack no está en el dibujo."));
                    return;
                }

                // M-02 of the review of Selectivo: the window opens the design of one view, so the views must carry the same one.
                var siblings = RackSiblingDesigns.Compare(pending.RackId, Views(blocks));
                if (!siblings.Coincide && !RackCadRackDoorPort.TakesTheChosenView(pending.RequestId, pending.RackId, ref siblings, blocks))
                {
                    door?.AnswerSelectiveRead(SelectiveDesignRead.Refused(pending.RequestId, pending.RackId, null, null, siblings.Reason));
                    return;
                }

                var embed = blocks[0].Embed;
                if (embed == null || string.IsNullOrEmpty(embed.Design))
                {
                    door?.AnswerSelectiveRead(SelectiveDesignRead.Refused(pending.RequestId, pending.RackId, embed?.Kind, embed?.Name, "El rack no tiene datos editables."));
                    return;
                }

                var registry = RackSelectivoCommands.ReadProjectVariables(document, out _);
                var answer = RackDoorRules.AnswerForSelectiveOpen(pending.RequestId, pending.RackId, embed.Kind, embed.Design, registry,
                    SelectiveLinkedContext.Of(RackCad.Plugin.Drawing.LateralHeaderDrawService.LoadCatalog()));

                // The dimension styles of the drawing, as RACKEDITAR gives them to its list (S-27): only for a rack that opens.
                if (answer.Opens) answer = answer with { DimensionStyles = RackCommandSupport.ReadDimensionStyleNames(document) };
                if (answer.Opens) answer = answer with { Properties = RackPropertiesDoorData.Read(document, blocks[0].BlockId) }; // T4 va (VA-07)
                if (answer.Opens) answer = answer with { Templates = DrawingTemplatesData.Offered(document), SystemTemplates = DrawingTemplatesData.OfferedSystems(document) }; // I-76
                door?.AnswerSelectiveRead(answer);
            }
            catch (System.Exception ex)
            {
                RackLog.Exception("RackCadRackDoorCommands.ReadSelectiveDesign", ex);
                door?.AnswerSelectiveRead(SelectiveDesignRead.Refused(pending.RequestId, pending.RackId, null, null, ex.Message));
            }
        }

        /// <summary>
        /// «Actualizar» of a Selectivo of the window (Selectivo E1-A): the rack and the register are read AGAIN, the write is planned with
        /// the opened linked states (<see cref="RackDoorRules.PlanSelectiveApply"/>), and the «Actualizar» drawing half of RACKEDITAR
        /// (<see cref="RackSelectivoCommands.ApplySelectiveEdit"/>) reconciles and redraws every view of the rack. One «U» undoes it.
        /// </summary>
        [CommandMethod("RACKSELECTIVOAPLICAR")]
        public void WriteSelectiveDesign()
        {
            var door = RackCadRackDoorPort.Current;
            var document = AcApplication.DocumentManager.MdiActiveDocument;
            if (document == null) return;

            var pending = RackCadRackDoorPort.TakePendingSelectiveWrite();
            if (pending == null)
            {
                document.Editor.WriteMessage("\nRACKSELECTIVOAPLICAR la usa la ventana RackCad: no hay ningún borrador pendiente de escribir.");
                return;
            }

            door?.Started(pending.RequestId);

            try
            {
                if (pending.Document != RackCadRackDoorPort.KeyOf(document))
                {
                    door?.AnswerWrite(new RackDesignWritten(pending.RequestId, pending.RackId, false, OtherDrawingText));
                    return;
                }

                var blocks = RackCommandSupport.FindRackBlocks(document, pending.RackId);
                if (blocks.Count == 0)
                {
                    door?.AnswerWrite(new RackDesignWritten(pending.RequestId, pending.RackId, false, "El rack ya no está en el dibujo: no se escribió nada."));
                    return;
                }

                // M-02: «Actualizar» writes the draft in every view, so the views must carry the same design as the one that was opened.
                var siblings = RackSiblingDesigns.Compare(pending.RackId, Views(blocks));
                if (!siblings.Coincide && !RackCadRackDoorPort.TakesTheChosenView(pending.RequestId, pending.RackId, ref siblings, blocks))
                {
                    door?.AnswerWrite(new RackDesignWritten(pending.RequestId, pending.RackId, false, siblings.Reason));
                    return;
                }

                var (blockId, embed) = blocks[0];
                var write = pending.Write;
                var registry = RackSelectivoCommands.ReadProjectVariables(document, out _);
                var catalog = RackCad.Plugin.Drawing.LateralHeaderDrawService.LoadCatalog(); // I-74 (Proposal V5 §6.1): R3, with what the Plugin draws with
                var plan = RackDoorRules.PlanSelectiveApply(embed?.Kind, embed?.Design, registry, write, RackCommandSupport.LinkedContext(document, catalog));
                if (!plan.CanWrite)
                {
                    door?.AnswerWrite(new RackDesignWritten(pending.RequestId, pending.RackId, false, plan.Reason));
                    return;
                }

                // «Written» only when a view was redrawn: the reconciliation can refuse before any geometry, or nothing be redrawn (I-08).
                // I-74 (Proposal V5 §6.3): the half reports what it persisted and whether its redraw was confirmed; after the tab
                // «Propiedades», the last write, every view of the identity is read again and the rule binds it to that report.
                var report = new SelectiveWriteReport();
                var (redrawn, erased) = RackSelectivoCommands.ApplySelectiveEdit(
                    document, blockId, embed, plan.Saved, registry,
                    new RackCad.UI.Systems.Selective.SelectiveDraftOutcome(write.RackId, write.Name, write.Design, write.System,
                        write.LinkedPropertyFinalStates),
                    report, catalog);
                var answer = RackPropertiesDoorData.WithRackProperties(document, pending.RackId, write.Properties,
                    RackDoorRules.AnswerForApply(pending.RequestId, pending.RackId, redrawn, erased)); // T4 va: and its properties (VA-07)
                if (answer.Written)
                {
                    var after = RackCommandSupport.FindRackBlocks(document, pending.RackId);
                    answer = answer with
                    {
                        Confirmed = RackDoorRules.ConfirmSelectiveWrite(pending.RequestId, pending.RackId, report.PersistedJson, report.RedrawConfirmed, Views(after), registry,
                            SelectiveLinkedContext.Of(catalog)),
                    };
                }

                door?.AnswerWrite(answer);
            }
            catch (System.Exception ex)
            {
                RackCommandSupport.Report(ex);
                door?.AnswerWrite(new RackDesignWritten(pending.RequestId, pending.RackId, false, "No se pudo escribir: " + ex.Message));
            }
        }

        // The views of the rack for RackSiblingDesigns: each block definition by its handle, with its envelope.
        private static System.Collections.Generic.List<RackSiblingView> Views(
            System.Collections.Generic.List<(Autodesk.AutoCAD.DatabaseServices.ObjectId BlockId, RackEmbedDocument Embed)> blocks)
        {
            var views = new System.Collections.Generic.List<RackSiblingView>(blocks.Count);
            foreach (var (blockId, embed) in blocks) views.Add(new RackSiblingView(blockId.Handle.ToString(), embed));
            return views;
        }

        /// <summary>
        /// «Insertar vista…» of a Selectivo of the window (Selectivo E2, part A): the rack and the register are read AGAIN and the write is
        /// planned as for RACKSELECTIVOAPLICAR (<see cref="RackDoorRules.PlanSelectiveApply"/>); then the «Insertar» drawing half of
        /// RACKEDITAR (<see cref="RackSelectivoCommands.InsertSelectiveViews"/>, the branch <c>!UpdateOnly</c> of EditSelective) writes the
        /// draft in the views that exist and places the chosen ones the rack can draw (<see cref="SelectiveDoorInsertion.DrawableViews"/>).
        /// Declared: the counts come from the views of the identity before and after (inserted = placed; erased = what is missing after).
        /// </summary>
        [CommandMethod("RACKSELECTIVOINSERTAR")]
        public void InsertSelectiveViews()
        {
            using var jigPrompt = RackJigPrompt.Scope(RackJigPrompt.SelectiveView); // T6 ui (O-3): the jig names the view of the Selectivo
            var door = RackCadRackDoorPort.Current;
            var document = AcApplication.DocumentManager.MdiActiveDocument;
            if (document == null) return;

            var pending = RackCadRackDoorPort.TakePendingSelectiveInsert();
            if (pending == null)
            {
                document.Editor.WriteMessage("\nRACKSELECTIVOINSERTAR la usa la ventana RackCad: no hay ninguna vista pendiente de insertar.");
                return;
            }

            door?.Started(pending.RequestId);

            try
            {
                if (pending.Document != RackCadRackDoorPort.KeyOf(document))
                {
                    door?.AnswerWrite(new RackDesignWritten(pending.RequestId, pending.RackId, false, OtherDrawingText));
                    return;
                }

                var blocks = RackCommandSupport.FindRackBlocks(document, pending.RackId);
                if (blocks.Count == 0)
                {
                    door?.AnswerWrite(new RackDesignWritten(pending.RequestId, pending.RackId, false, "El rack ya no está en el dibujo: no se escribió nada."));
                    return;
                }

                // M-02 (integration of E2 with the rule of the views): the draft is first written in every view, so they must carry the same design.
                var siblings = RackSiblingDesigns.Compare(pending.RackId, Views(blocks));
                if (!siblings.Coincide)
                {
                    door?.AnswerWrite(new RackDesignWritten(pending.RequestId, pending.RackId, false, siblings.Reason));
                    return;
                }

                var (blockId, embed) = blocks[0];
                var write = pending.Write;
                var refusal = SelectiveDoorInsertion.RefusalOf(write);
                if (refusal != null)
                {
                    door?.AnswerWrite(new RackDesignWritten(pending.RequestId, pending.RackId, false, refusal));
                    return;
                }

                var registry = RackSelectivoCommands.ReadProjectVariables(document, out _);
                var catalog = RackCad.Plugin.Drawing.LateralHeaderDrawService.LoadCatalog(); // I-74 (Proposal V5 §6.1): R3, with what the Plugin draws with
                var plan = RackDoorRules.PlanSelectiveApply(embed?.Kind, embed?.Design, registry, write, RackCommandSupport.LinkedContext(document, catalog));
                if (!plan.CanWrite)
                {
                    door?.AnswerWrite(new RackDesignWritten(pending.RequestId, pending.RackId, false, plan.Reason));
                    return;
                }

                var views = SelectiveDoorInsertion.DrawableViews(write.InsertViews, write.System, catalog);
                if (views.Count == 0)
                {
                    door?.AnswerWrite(new RackDesignWritten(pending.RequestId, pending.RackId, false,
                        "Ninguna de las vistas elegidas se puede dibujar con el borrador: no se escribió nada."));
                    return;
                }

                RackUnitsGuard.WarnIfNotInches(document);
                var report = new SelectiveWriteReport();
                var placed = RackSelectivoCommands.InsertSelectiveViews(
                    document, blockId, embed, plan.Saved, registry,
                    new RackCad.UI.Systems.Selective.SelectiveDraftOutcome(write.RackId, write.Name, write.Design, write.System,
                        write.LinkedPropertyFinalStates),
                    views, report, catalog, RackCad.Plugin.Views.RackViewRowPlacer.For(write.Placement)); // I-90 (V11): the placement the panel chose

                // I-74 (Proposal V5 §6.3): «written» follows the redraw of the views that existed as the half measured it (committed in its
                // one transaction before placing, or the mutation deferred to the first placement applied), not the views counted after.
                // Without it the draft is not written, with the text of AnswerForInsert; the placement itself is partial (M-28).
                if (placed < 0 || !report.RedrawConfirmed)
                {
                    door?.AnswerWrite(RackCad.Application.VentanaRackCad.RackViewInsertPartial.Tell(SelectiveDoorInsertion.AnswerForInsert(pending.RequestId, pending.RackId, 0, 0, System.Math.Max(0, placed)), views.Count, placed)); // I-90 (A-1)
                    return;
                }

                // Read again after the last write: the views that existed and remain were all redrawn (the redraw is atomic), the ones
                // missing were erased, and the placed ones are new. The confirmed read is bound to what the half persisted.
                var after = RackCommandSupport.FindRackBlocks(document, pending.RackId);
                var kept = System.Math.Max(0, after.Count - placed);
                var answer = RackCad.Application.VentanaRackCad.RackViewInsertPartial.Tell(SelectiveDoorInsertion.AnswerForInsert(pending.RequestId, pending.RackId, kept, System.Math.Max(0, blocks.Count - kept), placed),
                    views.Count, placed); // I-90 (A-1)
                if (answer.Written)
                {
                    answer = answer with
                    {
                        Confirmed = RackDoorRules.ConfirmSelectiveWrite(pending.RequestId, pending.RackId, report.PersistedJson, report.RedrawConfirmed, Views(after), registry,
                            SelectiveLinkedContext.Of(catalog)),
                    };
                }

                door?.AnswerWrite(answer);
            }
            catch (System.Exception ex)
            {
                RackCommandSupport.Report(ex);
                door?.AnswerWrite(new RackDesignWritten(pending.RequestId, pending.RackId, false, "No se pudo insertar: " + ex.Message));
            }
        }

        /// <summary>
        /// A new Selectivo made in the window (Selectivo E2, as RACKDINAMICONUEVO for Dinámico): the insertion of a new rack, by the same
        /// dispatch as the classic editor opened from «Nuevo» (RACKNUEVO, <see cref="RackMenuCommands.DispatchInsertion"/>), with the
        /// identity the window gave it and the automatic name of I-60 when it has none. What it inserts is decided first by the pure rule
        /// (<see cref="SelectiveDoorInsertion.PlanNewRack"/>): the views the draft can draw, never over a rack of the drawing with the same
        /// identity. The answer counts the views of that identity that were placed, and gives the name the drawing holds.
        /// </summary>
        [CommandMethod("RACKSELECTIVONUEVO")]
        public void InsertNewSelective()
        {
            var door = RackCadRackDoorPort.Current;
            var document = AcApplication.DocumentManager.MdiActiveDocument;
            if (document == null) return;

            var pending = RackCadRackDoorPort.TakePendingSelectiveNew();
            if (pending == null)
            {
                document.Editor.WriteMessage("\nRACKSELECTIVONUEVO la usa la ventana RackCad: no hay ningún rack nuevo pendiente de insertar.");
                return;
            }

            door?.Started(pending.RequestId);

            try
            {
                if (pending.Document != RackCadRackDoorPort.KeyOf(document))
                {
                    door?.AnswerWrite(new RackDesignWritten(pending.RequestId, pending.RackId, false, OtherDrawingText));
                    return;
                }

                var write = pending.Write;
                // I-74 Lote 03 (Proposal V3 §6.3): one load of the products decides, draws and confirms. With links, the register is read before
                // too and the document is sealed with the name it will have; the seal never leaves this command.
                var products = RackCad.Plugin.Drawing.LateralHeaderDrawService.LoadCatalog();
                var context = RackCommandSupport.LinkedContext(document, products); // with the styles of the drawing (Lote 18)
                var linked = SelectiveDoorInsertion.NeedsVariables(write); // I-77: or with calculated items of the BOM
                var name = !linked ? write.Name : Systems.Shared.RackNewRackName.Resolve(
                    document, RackCad.Domain.Systems.Shared.RackSystemKind.SelectiveRack, write.Name);
                var plan = SelectiveDoorInsertion.PlanNewRack(
                    write,
                    RackCommandSupport.FindRackBlocks(document, pending.RackId).Count > 0,
                    context,
                    linked ? RackSelectivoCommands.ReadProjectVariables(document, out _) : null, name);
                if (!plan.CanInsert)
                {
                    door?.AnswerWrite(new RackDesignWritten(pending.RequestId, pending.RackId, false, plan.Reason, StaleDraft: plan.StaleDraft));
                    return;
                }

                RackMenuCommands.DispatchInsertion(document,
                    RackCad.UI.Systems.Selective.SelectiveDraftOutcome.NewRackRequest(write.RackId, name, write.Design, write.System, plan.Views, plan.SealedJson, products),
                    RackCad.Plugin.Views.RackViewRowPlacer.For(write.Placement)); // I-90 (V11): the placement the panel chose
                var placed = RackCommandSupport.FindRackBlocks(document, pending.RackId);

                // I-74 (Proposal V5 §6.3): the register is read after the dispatch. Once the answer (with its tab «Propiedades», the last
                // write) says the rack was placed, the first insertion is confirmed on the views of the fresh identity read again then.
                var registry = RackSelectivoCommands.ReadProjectVariables(document, out _);
                door?.AnswerWrite(RackPropertiesDoorData.WithNewRackProperties(document, pending.RackId, write.Properties,
                    RackCad.Application.VentanaRackCad.RackViewInsertPartial.Tell(SelectiveDoorInsertion.AnswerForNewRack(pending.RequestId, pending.RackId, placed.Count, placed.Count > 0 ? placed[0].Embed?.Name : null),
                        plan.Views?.Count ?? 0, placed.Count)) switch // T6 pr: and its properties (VA-S9); I-90 (A-1)
                {
                    { Written: true } inserted => inserted with
                    {
                        Confirmed = RackDoorRules.ConfirmSelectiveInsertion(pending.RequestId, pending.RackId,
                            Views(RackCommandSupport.FindRackBlocks(document, pending.RackId)), registry, context, plan),
                    },
                    var answer => answer,
                } switch { var answer => SelectiveDoorInsertion.WithMovedValue(answer, plan, registry, context) });
            }
            catch (System.Exception ex)
            {
                RackCommandSupport.Report(ex);
                door?.AnswerWrite(new RackDesignWritten(pending.RequestId, pending.RackId, false, "No se pudo insertar el rack nuevo: " + ex.Message));
            }
        }
    }
}
