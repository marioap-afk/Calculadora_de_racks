using System;
using System.Collections.Generic;
using System.Linq;
using RackCad.Application.Catalogs;
using RackCad.Application.ProjectVariables;
using RackCad.Application.StructuralSections;
using RackCad.Application.Systems.Cantilever;
using RackCad.Domain.Systems.Cantilever;

namespace RackCad.Application.VentanaRackCad
{
    /// <summary>
    /// What the draft of a Cantilever answers about its fields governed by variables (I-74 Lote 20, ADR-0064). A line that does not resolve yet is a
    /// valid draft, so a link does not ask that it resolves: what it lacks is said as always. What a link asks is that its value stays.
    /// </summary>
    public sealed partial class CantileverDraftEditor
    {
        // The line this draft was opened with resolved: a variable does not leave it without resolving.
        private bool _wasResolved;

        // The profiles of a Cantilever are of its own catalogue of sections (Catalogue), and it takes nothing from the one of products.
        private protected override RackCatalog LinkCatalog => null;

        private protected override bool TryGetLinked(PropertyId element, out DraftLinkedProperty row)
        {
            row = CantileverLinkedProperties.TryGet(element, out var found) ? found : null;
            return row != null;
        }

        // While the links of a design are read, the ones it has say it; then, the ones of the draft.
        private protected override bool Has(DraftLinkedProperty row)
            => CantileverLinkedProperties.Exists(_design, (CantileverLinkedProperty)row, _readingLinks ? null : IsLinked);

        private protected override bool Stays(DraftLinkedProperty row, LinkedRackDesign design) => Has(row);

        private bool _readingLinks;

        private void ReadLinks(IReadOnlyDictionary<PropertyId, string> variables)
        {
            _readingLinks = true;
            try
            {
                LoadLinks(_design.ValueLinks, variables);
            }
            finally
            {
                _readingLinks = false;
            }
        }

        /// <summary>True when that arm has a stop, or a variable may give it one: its height can be written.</summary>
        public bool HasStopHeight(IReadOnlyCollection<CantileverLineCell> cells)
            => cells == null ? ValueOf(CantileverLinkedProperties.ArmOf(CantileverArmField.ExtraStopHeight, ofCell: false)).HasValue
                : cells.Count > 0 && cells.All(cell => ValueOf(CantileverLinkedProperties.PlaceOf(cell).Of(CantileverLinkedProperties.ArmOf(CantileverArmField.ExtraStopHeight, ofCell: true))).HasValue);

        /// <summary>True when that arm has an end plate, or a variable may give it one: its thickness can be written.</summary>
        public bool HasEndPlate(IReadOnlyCollection<CantileverLineCell> cells)
        {
            bool Of(CantileverLineCell? cell, CantileverArmTemplateDesign arm)
                => (arm?.EndPlate?.Mode ?? CantileverArmEndPlateMode.None) != CantileverArmEndPlateMode.None || IsLinked(CantileverLinkedProperties.EndPlateOf(cell));

            return cells == null ? Of(null, _design.DefaultArmTemplate) : cells.Count > 0 && cells.All(cell => Of(cell, Matrix.Effective(cell)));
        }

        // The height of a stop the arm does not have is kept only for the variable that may give it: without one, it goes. An arm of a cell that was
        // copied from the default one keeps the height that one keeps, so it is still the same arm.
        private void DropIdleStops()
        {
            static CantileverArmEndPlateMode ModeOf(CantileverArmTemplateDesign arm) => arm?.EndPlate?.Mode ?? CantileverArmEndPlateMode.None;

            bool IsIdle(CantileverArmTemplateDesign arm, CantileverLineCell? cell)
                => arm?.EndPlate != null && ModeOf(arm) != CantileverArmEndPlateMode.Stop && !IsLinked(CantileverLinkedProperties.EndPlateOf(cell));

            var byDefault = _design.DefaultArmTemplate;
            if (IsIdle(byDefault, null)) byDefault.EndPlate.ExtraStopHeight = 0.0;
            var matrix = Matrix;
            foreach (var cell in matrix.Cells.Where(matrix.HasOverride).ToList())
            {
                var arm = matrix.Effective(cell);
                if (!IsIdle(arm, cell)) continue;
                var kept = ModeOf(byDefault) == ModeOf(arm) ? byDefault?.EndPlate?.ExtraStopHeight ?? 0.0 : 0.0;
                if (arm.EndPlate.ExtraStopHeight.Equals(kept)) continue;
                arm = arm.DeepCopy();
                arm.EndPlate.ExtraStopHeight = kept;
                matrix.Apply(CantileverLineApplyScope.Cell, cell, arm);
            }
        }

        private protected override LinkedDraftEditor LinkProbe(IReadOnlyDictionary<PropertyId, string> names) => new CantileverDraftEditor(this);

        private protected override string StructuralLinkRefusal() => null;

        internal override bool ComposeLinks(out string error)
        {
            error = null;
            DropIdleStops();
            var computation = Build(_design);
            if (computation == null) error = "No se pudo recalcular la línea con ese valor: no se aplicó.";
            else error = LinkRefusal();
            if (error != null) return false;
            _computation = computation;
            var composed = ComposedDesign;
            composed.Links.Clear();
            WriteLinks(composed);
            KeepLinksOf(composed);
            return true;
        }

        internal override LinkedRackDesign ComposedDesign => LinkedRackDesign.Of(_design);

        internal override string ComposedReport => Notice;

        // The resolver says first which station is not resolved, and last why: the last one is the one that says what to change.
        internal override string ComposedBlock => IsResolved || !_wasResolved ? null : Missing.LastOrDefault()?.Message ?? "La línea no se resuelve.";

        /// <summary>Runs a change made through a linkable field, on a copy of the line; null, or why it was not done and the draft stays as it was.</summary>
        public string Change(Action change)
        {
            if (change == null) throw new ArgumentNullException(nameof(change));
            var (before, links) = (_design, SnapshotLinks());
            Notice = null;
            _design = _design.DeepCopy();
            change();
            if (ComposeLinks(out var error)) return null;
            _design = before;
            RestoreLinks(links);
            return error;
        }

        // ------------------------------------------------------------------ what follows a change

        private protected override void AfterPut(DraftLinkedProperty row)
        {
            if (((CantileverLinkedProperty)row).Of.Arm is not { } field) return;
            KeepFollowing(row.Place is { } at ? new[] { CantileverLinkedProperties.CellOf(at) } : null, field);
        }

        /// <summary>
        /// The arms of the cells follow the default one, and the punches follow the profile of their arm. The linked ones keep the value of their
        /// variable: a change of what they follow does not undo it, and it is not refused because of them.
        /// </summary>
        private void KeepFollowing(IReadOnlyCollection<CantileverLineCell> cells, CantileverArmField changed)
            => PutAgain(row =>
            {
                if (((CantileverLinkedProperty)row).Of.Arm is not { } field) return false;
                var punches = changed == CantileverArmField.Section && field == CantileverArmField.VerticalPunches;
                return cells == null ? row.Place != null || punches : punches && row.Place is { } at && cells.Contains(CantileverLinkedProperties.CellOf(at));
            });

        // ------------------------------------------------------------------ how a value is put

        /// <summary>The id of the profile of a list, as the catalogue writes it; the text of the option when the catalogue does not have it.</summary>
        internal string SectionOf(double value)
        {
            var text = ChoiceCodes.TextOf(value);
            return text != null && Catalogue.TryGetById(text, out var section) ? section.SectionId.Value : text;
        }

        internal void PutColumnSection(string section)
        {
            if (ChoiceCodes.Same(section, CantileverLinkedProperties.ColumnBase(_design).ColumnSectionId)) return;
            var state = new CantileverColumnBaseEditorState(CantileverLinkedProperties.ColumnBase(_design), _columnBasePolicy);
            state.SelectColumn(section);
            CantileverLinkedProperties.Topology(_design).ColumnBaseTemplate = state.Accept();
            Notice = state.Diagnostics.FirstOrDefault()?.Message;
        }

        internal void PutBaseSection(string section)
        {
            var state = new CantileverColumnBaseEditorState(CantileverLinkedProperties.ColumnBase(_design), _columnBasePolicy);
            state.SelectBase(section);
            CantileverLinkedProperties.Topology(_design).ColumnBaseTemplate = state.Accept();
        }

        /// <summary>«La base sigue a la columna»: with a column that can be its base, the base takes it now, as by hand; without one, when there is.</summary>
        internal void PutBaseFollows(bool follows)
        {
            var template = CantileverLinkedProperties.ColumnBase(_design);
            if (follows && !template.BaseFollowsColumn)
            {
                var state = new CantileverColumnBaseEditorState(template, _columnBasePolicy);
                state.UseSameSectionAsColumn();
                CantileverLinkedProperties.Topology(_design).ColumnBaseTemplate = template = state.Accept();
            }

            template.BaseFollowsColumn = follows;
        }

        /// <summary>A field of the default arm (no cell) or of the arm of a cell, which becomes its exception; one equal to the default arm is not stored.</summary>
        internal void PutArm(CantileverLineCell? cell, CantileverArmField field, double value)
        {
            if (cell is not { } at)
            {
                PutArm(_design.DefaultArmTemplate ??= new CantileverArmTemplateDesign(), field, value);
                return;
            }

            var matrix = Matrix;
            if (!matrix.IsActive(at)) return;
            var arm = (matrix.Effective(at) ?? new CantileverArmTemplateDesign()).DeepCopy();
            PutArm(arm, field, value);
            matrix.Apply(CantileverLineApplyScope.Cell, at, arm);
        }

        private void PutArm(CantileverArmTemplateDesign arm, CantileverArmField field, double value)
        {
            var body = arm.Body ??= new CantileverArmBodyDesign();
            var plate = arm.MountingPlate ??= new CantileverArmMountingPlateTemplateDesign();
            var end = arm.EndPlate ??= new CantileverArmEndPlateDesign();
            switch (field)
            {
                case CantileverArmField.Section:
                    if (SectionOf(value) is { } section && !ChoiceCodes.Same(section, body.SectionId)) TakeArmSection(arm, section);
                    break;
                case CantileverArmField.Arrangement: body.Arrangement = CantileverChoices.ValueOf<CantileverArmBodyArrangement>(value) ?? body.Arrangement; break;
                case CantileverArmField.CutLength: body.CutLength = value; break;
                case CantileverArmField.Slope: body.SlopeRisePer12 = value; break;
                case CantileverArmField.PlateThickness: plate.Thickness = value; break;
                case CantileverArmField.VerticalPunches: plate.VerticalPunchCount = CantileverLinkedProperties.Count(value); break;
                case CantileverArmField.VerticalMargin: plate.VerticalEndOffset = value; break;
                case CantileverArmField.EndPlate:
                    end.Mode = CantileverChoices.ValueOf<CantileverArmEndPlateMode>(value) ?? end.Mode; // the height of its stop: DropIdleStops
                    break;
                case CantileverArmField.EndPlateThickness: end.Thickness = value; break;
                case CantileverArmField.ExtraStopHeight: end.ExtraStopHeight = value; break;
                default: throw new ArgumentOutOfRangeException(nameof(field), field, "El campo no tiene regla.");
            }
        }

        // ------------------------------------------------------------------ what the rest of the line asks of a value

        /// <summary>Why that profile does not go in that piece, as its list by hand says it; null when it does, or when there is none yet.</summary>
        internal string SectionMisfit(string section, IReadOnlyList<StructuralSectionFamily> families, string piece)
            => string.IsNullOrWhiteSpace(section) ? null : SectionOf(section, families, piece, out _);

        internal string ArmSectionMisfit(CantileverArmTemplateDesign arm) => SectionMisfit(arm.Body?.SectionId, ArmFamilies, "El brazo") ?? ChannelMisfit(arm);

        internal string ArmBodyMisfit(CantileverArmTemplateDesign arm) => ChannelMisfit(arm);

        private string ChannelMisfit(CantileverArmTemplateDesign arm)
            => arm.Body is { } body && body.Arrangement != CantileverArmBodyArrangement.Single && !string.IsNullOrWhiteSpace(body.SectionId) && !IsChannel(body.SectionId)
                ? "un canal doble exige una sección de canal (C), y la del brazo es «" + (Designation(body.SectionId) ?? body.SectionId) + "»."
                : null;
    }
}
