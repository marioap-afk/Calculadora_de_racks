using System;
using System.Collections.Generic;
using System.Linq;
using RackCad.Application.Catalogs;
using RackCad.Application.ProjectVariables;
using RackCad.Application.RackFrames;
using RackCad.Application.Systems.Shared;
using RackCad.Domain.RackFrames;

namespace RackCad.Application.VentanaRackCad
{
    /// <summary>
    /// What the draft of a loose cabecera answers about its fields governed by variables (I-74 Lote 20, ADR-0064).
    /// <para>
    /// A variable never erases what was made by hand. A height of a variable is the SAME cabecera at that height
    /// (<see cref="CabeceraHeightFit"/>, the rule of the drawing templates), and not the template again. Another template or another type do generate
    /// the frame again, so a cabecera with changes by hand refuses them and says so. The height typed by hand keeps its own rule (CB-03).
    /// </para>
    /// <para>What a variable gives is not a change by hand: the standard has it too (<see cref="Standard"/>).</para>
    /// </summary>
    public sealed partial class CabeceraDraftEditor
    {
        // What each field did not take of the value of its variable. A template put before its type may be refused, and taken right after.
        private readonly Dictionary<PropertyId, (double Value, string Reason)> _refusedPuts = new Dictionary<PropertyId, (double, string)>();
        private bool _onStandard;

        /// <summary>What the last change made through a linkable field left to say; null for nothing.</summary>
        public string Notice { get; private set; }

        private protected override RackCatalog LinkCatalog => _catalog;

        private protected override bool TryGetLinked(PropertyId element, out DraftLinkedProperty row)
        {
            row = CabeceraLinkedProperties.TryGet(element, out var found) ? found : null;
            return row != null;
        }

        private protected override bool Has(DraftLinkedProperty row) => true; // what is not of a structural one is refused, never dropped

        private protected override LinkedDraftEditor LinkProbe(IReadOnlyDictionary<PropertyId, string> names)
            => new CabeceraDraftEditor(_config, _catalog, _templates, Context, _structuralTemplates, names) { _templateId = _templateId, _generatedHeight = _generatedHeight };

        private protected override string StructuralLinkRefusal() => CabeceraLinkedProperties.StructuralRefusal(Construction, IsLinked);

        // What a linked post brings with it, and what a frame that was generated again lost: the values of their variables go back.
        private protected override void AfterPut(DraftLinkedProperty row)
        {
            if (row.PutOrder < CabeceraLinkedProperty.Pieces) PutAgain(other => other.PutOrder > row.PutOrder);
            if (!row.PropertyId.Equals(CabeceraLinkedProperties.Height)) return;

            // A type or a template that did not fit in the height of before may fit in this one. A type that is taken puts the template its link had
            // again, so what each one was refused is read before.
            var again = new[] { CabeceraLinkedProperties.Type, CabeceraLinkedProperties.Template }
                .Where(element => IsLinked(element) && _refusedPuts.ContainsKey(element)).Select(element => (Element: element, _refusedPuts[element].Value)).ToList();
            foreach (var (element, value) in again) SetSource(new[] { element }, StateOf(element), value, VariableOf(element));
        }

        internal override bool ComposeLinks(out string error)
        {
            error = StructuralLinkRefusal() ?? _refusedPuts.Values.Select(refused => refused.Reason).FirstOrDefault() ?? LinkRefusal();
            _refusedPuts.Clear();
            if (error != null) return false;
            _config.ValueLinks.Clear();
            WriteLinks(LinkedRackDesign.Of(_config));
            return true;
        }

        internal override LinkedRackDesign ComposedDesign => LinkedRackDesign.Of(Snapshot());

        internal override string ComposedBlock => OutputBlockedReason;

        /// <summary>
        /// Runs a change of a loose cabecera, by hand or through a linkable field: one that would leave a linked field with another value is refused,
        /// and the draft stays as it was. Inside a rack there are no links, and the change just runs; a template of the drawing has its own.
        /// </summary>
        public CabeceraEdit Change(Func<CabeceraEdit> change)
        {
            if (change == null) throw new ArgumentNullException(nameof(change));
            if (!Context.TakesLinks) return change();
            var (before, templateId, generatedHeight, links) = (_config, _templateId, _generatedHeight, SnapshotLinks());
            _config = Store.DeepCopy(before);
            if (IsStructural) Normalize(_config, null); // its panels get their elevations here
            Notice = null;
            var kept = false;
            try
            {
                var edit = change();
                if (!edit.Applied) return edit;
                if (!ComposeLinks(out var error)) return CabeceraEdit.Refuse(error);
                kept = true;
                return edit;
            }
            finally
            {
                if (!kept)
                {
                    (_config, _templateId, _generatedHeight) = (before, templateId, generatedHeight);
                    RestoreLinks(links);
                    _refusedPuts.Clear();
                    Notice = null;
                }
            }
        }

        // ------------------------------------------------------------------ how a value is put

        internal void TakePut(CabeceraLinkedProperty row, double value, CabeceraEdit edit)
        {
            if (_onStandard) return;
            if (edit.Applied) _refusedPuts.Remove(row.PropertyId);
            else _refusedPuts[row.PropertyId] = (value, row.Text.Title + ": " + edit.Error);
            Notice = edit.Notice ?? Notice;
        }

        internal static bool SameHeight(double a, double b) => Math.Abs(a - b) < Tolerance;

        /// <summary>The id of the template the frame says it was made from, with no prefix; null when it says none.</summary>
        internal static string BaselineTemplateOf(RackFrameConfiguration config)
        {
            var baseline = config?.StandardBaselineId ?? string.Empty;
            var id = baseline.StartsWith(TemplatePrefix, StringComparison.OrdinalIgnoreCase) ? baseline.Substring(TemplatePrefix.Length) : baseline;
            return string.IsNullOrWhiteSpace(id) ? null : id.Trim();
        }

        /// <summary>
        /// «Alto» of a variable: the same cabecera at that height. What was made by hand and does not fit in it would go, and it would not come back
        /// with the height: that is refused, as a template or a type of a variable is.
        /// </summary>
        internal CabeceraEdit TakeHeight(double height)
        {
            if (SameHeight(height, Height)) return CabeceraEdit.Done();
            var fitted = FittedTo(_config, height, out var reason);
            if (fitted == null) return CabeceraEdit.Refuse(reason);
            if (LostIn(fitted) is { } lost)
            {
                return CabeceraEdit.Refuse("en " + Inches(height) + " se perdería lo que esta cabecera tiene hecho a mano («" + lost
                    + "»), y una variable no lo borra. Quita antes ese cambio en su editor, o usa «Restaurar estándar…».");
            }

            _config = fitted;
            _generatedHeight = Height;
            return CabeceraEdit.Done();
        }

        private RackFrameConfiguration FittedTo(RackFrameConfiguration frame, double height, out string reason)
        {
            reason = null;
            RackFrameConfiguration fitted;
            try
            {
                fitted = CabeceraHeightFit.OfVariable(frame, height, _catalog, Build(_templateId, height));
            }
            catch (RackOutputBlockedException ex)
            {
                reason = ex.Message;
                return null;
            }

            Normalize(fitted, null);
            if (fitted.Horizontals.Count >= 2 && SameHeight(HeightOf(fitted), height)) return fitted;
            reason = "en " + Inches(height) + " no cabe la celosía de esta cabecera.";
            return null;
        }

        // What was made by hand and would not come back if the height did, as the list of changes says it. Null when nothing goes. A panel like the one
        // under it is not lost: the rule gives it again. And the closings only fill the top: every height makes them again, so the ones the rule
        // gives are not something by hand, even when a clear that was changed below moved them.
        private string LostIn(RackFrameConfiguration fitted)
        {
            var byHand = Changes();
            if (byHand.Count == 0 && !ReplacementLosses(null, horizontals: true, panels: true).Any()) return null;
            int moved;
            try
            {
                moved = CabeceraHeightFit.ClosingByHand(_config, _catalog);
            }
            catch (RackOutputBlockedException ex)
            {
                return ex.Message;
            }

            if (moved >= 0)
            {
                var piece = "H" + (moved + 1);
                return (byHand.FirstOrDefault(hand => hand.Piece == piece) ?? byHand.FirstOrDefault())?.Line ?? piece + ": a " + Inches(Ordered(_config)[moved].Elevation);
            }

            var (own, back) = (FittedTo(_config, Height, out _), WithLinkedValues(FittedTo(fitted, Height, out _)));
            if (own == null || back == null) return "lo que tiene a mano";
            if (_config.BracingPanels.Any(panel => panel.Arrangement != BracingPattern.NoBracing && StandardPanelAt(own, panel.StartElevation, panel.EndElevation) == null))
                return byHand.FirstOrDefault()?.Line ?? "lo que tiene a mano"; // a panel with celosía that the rule would take for a closing

            if (ClosingValueOtherIn(own) is { } value) return value;
            for (var i = 0; i < Math.Min(own.BracingPanels.Count, back.BracingPanels.Count); i++)
            {
                // Of a panel with no celosía, what its diagonals would be like is nothing.
                if (own.BracingPanels[i].Arrangement == BracingPattern.NoBracing && back.BracingPanels[i].Arrangement == BracingPattern.NoBracing)
                    CopyPanelValues(own.BracingPanels[i], back.BracingPanels[i]);
            }

            // What the user did is what is said: it may be the cause of what goes in another piece, as the panels that would come back like it.
            var lost = Compare(own, back);
            return lost.Count > 0 ? (lost.FirstOrDefault(change => byHand.Any(hand => hand.Piece == change.Piece)) ?? byHand.FirstOrDefault() ?? lost[0]).Line
                : NoteOrFaceOtherIn(own, back);
        }

        // What a travesaño has of its own when the closings that are made again are other ones, and none of them (from the floor or from the top) has it.
        private string ClosingValueOtherIn(RackFrameConfiguration own)
        {
            var (before, now) = (_config.Horizontals.Count, own.Horizontals.Count);
            for (var i = 0; i < before; i++)
            {
                var piece = _config.Horizontals[i];
                bool IsAt(int at) => at >= 0 && at < now && own.Horizontals[at] is var other && Same(piece.ProfileId, other.ProfileId) && piece.Quantity == other.Quantity
                    && piece.MountingFace == other.MountingFace && piece.UpperMountingFace == other.UpperMountingFace && Same(piece.Notes, other.Notes);
                if (IsAt(i) || IsAt(now - before + i)) continue;
                return string.IsNullOrWhiteSpace(piece.Notes) ? "H" + (i + 1) + ": sus valores" : "H" + (i + 1) + ": nota «" + piece.Notes.Trim() + "»";
            }

            return null;
        }

        // The notes and, in a formed cabecera, the faces of its pieces: the list of changes does not say them.
        private string NoteOrFaceOtherIn(RackFrameConfiguration own, RackFrameConfiguration back)
        {
            for (var i = 0; i < Math.Min(own.Horizontals.Count, back.Horizontals.Count); i++)
            {
                var (piece, other) = (own.Horizontals[i], back.Horizontals[i]);
                if (!string.IsNullOrWhiteSpace(piece.Notes) && !string.Equals(piece.Notes.Trim(), (other.Notes ?? string.Empty).Trim(), StringComparison.Ordinal))
                    return "H" + (i + 1) + ": nota «" + piece.Notes.Trim() + "»";
                if (!IsStructural && piece.MountingFace != other.MountingFace) return "H" + (i + 1) + ": " + FaceLabel(piece.MountingFace);
            }

            for (var i = 0; !IsStructural && i < Math.Min(own.BracingPanels.Count, back.BracingPanels.Count); i++)
            {
                if (own.BracingPanels[i].MountingFace != back.BracingPanels[i].MountingFace) return "P" + (i + 1) + ": " + FaceLabel(own.BracingPanels[i].MountingFace);
            }

            return null;
        }

        /// <summary>«Plantilla» of a variable: the frame is generated again, so there must be nothing by hand in it.</summary>
        internal CabeceraEdit TakeTemplate(string id)
        {
            if (Same(id, BaselineTemplateOf(_config))) return CabeceraEdit.Done();
            var name = "«" + CabeceraTemplateOptions.Label(id) + "»";
            var known = IsStructural ? FindStructuralTemplate(id)?.Id : FindTemplate(id)?.Id;
            if (known == null)
            {
                return CabeceraEdit.Refuse(CabeceraTemplateOptions.ConstructionOf(id) is { } other && other != Construction
                    ? name + " es de una cabecera «" + ConstructionLabel(other) + "», y esta es «" + ConstructionLabel(Construction) + "»."
                    : "la plantilla " + name + " no está en el catálogo.");
            }

            return ByHandLoss() is { } lost ? CabeceraEdit.Refuse(lost) : Regenerate(known, Height, "Cabecera regenerada desde " + name + " a " + Inches(Height) + ".");
        }

        /// <summary>«Tipo de cabecera» of a variable: the pieces and the post a new cabecera of that type has (decision 7 of the Owner).</summary>
        internal CabeceraEdit TakeConstruction(FrameConstruction construction)
            => construction == Construction ? CabeceraEdit.Done()
                : ByHandLoss(!IsStructural && OwnPostPeralte() is { } peralte && !IsLinked(CabeceraLinkedProperties.PostPeralte) ? "Peralte del poste: " + Inches(peralte) : null) is { } lost
                    ? CabeceraEdit.Refuse(lost) : SetConstruction(construction);

        // Why a variable does not generate this frame again: what was made by hand would go. Null when there is nothing by hand. «also» is what goes
        // with the change besides the frame: another type brings its own post, and the peralte that was written goes with the one there was.
        private string ByHandLoss(string also = null)
        {
            var standard = Standard();
            if (standard == null) return "no se pudo calcular el estándar de esta cabecera.";
            var lost = Compare(_config, standard).Concat(ReplacementLosses(null, horizontals: true, panels: true)).Select(change => change.Line).ToList();
            if (IsStructural && !Near(CelosiaStart(), StructuralTemplate?.CelosiaStartElevation ?? CelosiaStart())) lost.Add("Celosía: empieza en " + Inches(CelosiaStart()));
            if (also != null) lost.Add(also);
            return lost.Count == 0 ? null
                : "la cabecera tiene cambios hechos a mano, y una variable no los borra («" + lost[0] + "»" + (lost.Count == 1 ? string.Empty : " y " + (lost.Count - 1) + " más")
                  + "). Haz el cambio a mano en su editor, o usa antes «Restaurar estándar…».";
        }

        // The frame the template gives, with the values the variables give to the pieces: they are not changes by hand, and generating the frame
        // again does not lose them.
        private RackFrameConfiguration WithLinkedValues(RackFrameConfiguration frame)
        {
            if (frame == null || LinkedElements.Count == 0) return frame;
            var own = _config;
            (_config, _onStandard) = (frame, true);
            try
            {
                PutAgain(row => row.PutOrder >= CabeceraLinkedProperty.Post);
                return _config;
            }
            finally
            {
                (_config, _onStandard) = (own, false);
            }
        }

        // The frame that takes the place of the working one keeps its links, and its pieces take again what their variables give.
        private void KeepLinkedValues(RackFrameConfiguration before)
        {
            foreach (var link in before.ValueLinks) _config.ValueLinks[link.Key] = link.Value;
            PutAgain(row => row.PutOrder >= CabeceraLinkedProperty.Post);
        }
    }
}
