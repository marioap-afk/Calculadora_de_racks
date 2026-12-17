using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using RackCad.Application.Catalogs;
using RackCad.Application.ProjectVariables;
using RackCad.Application.Systems.Selective;
using RackCad.Domain.Systems.Selective;

namespace RackCad.Application.VentanaRackCad
{
    /// <summary>
    /// The draft of a frente or level template of the drawing, with the variables that govern its fields (I-74 Lote 21, ADR-0066). The template is
    /// plain numbers and its links go beside it (<see cref="Links"/>): the drawing keeps them together and the racks only take the numbers.
    /// </summary>
    public sealed class SystemTemplateDraftEditor : LinkedDraftEditor
    {
        private readonly RackCatalog _catalog;
        private TemplateLinks _composed = TemplateLinks.None;

        public SystemTemplateDraftEditor(DrawingSystemTemplate template, TemplateLinks links, RackCatalog catalog, IReadOnlyDictionary<PropertyId, string> names = null)
        {
            Template = SelectiveSystemTemplates.CopyOf(template ?? throw new ArgumentNullException(nameof(template)));
            foreach (var level in Template.Levels) level.Pallet ??= new Tarima();
            _catalog = catalog;
            _composed = links ?? TemplateLinks.None;
            LoadLinks(_composed.ToDictionary(), names);
        }

        /// <summary>The template as the draft has it: the rows of its catalogue write in it.</summary>
        public DrawingSystemTemplate Template { get; private set; }

        /// <summary>The links of the last change that was kept.</summary>
        public TemplateLinks Links => _composed;

        /// <summary>Runs a change of the template, by hand or through a linkable field; null, or why it was not done and the draft stays as it was.</summary>
        public string Change(Action<DrawingSystemTemplate> change)
        {
            if (change == null) throw new ArgumentNullException(nameof(change));
            var (before, links, composed) = (Template, SnapshotLinks(), _composed);
            Template = SelectiveSystemTemplates.CopyOf(before);
            change(Template);
            if (ComposeLinks(out var error)) return null;
            Template = before;
            RestoreLinks(links);
            _composed = composed;
            return error;
        }

        /// <summary>A level on top, like the one there was, its parrilla and its tope too. It is born with numbers, not with the links of the other.</summary>
        public void AddLevel()
        {
            var top = Template.Levels.Count - 1;
            var safety = SelectiveSystemTemplates.SafetyAt(Template, top);
            Template.Levels.Add(SelectiveSystemTemplates.CopyLevel(Template.Levels[top]));
            SelectiveSystemTemplates.SetSafety(Template, top + 1, safety.Parrilla, safety.Tope);
        }

        /// <summary>Takes a level away, any of them: its links leave with it, and the ones of the levels above go down with their level.</summary>
        public void RemoveLevel(int index)
        {
            if (index < 0 || index >= Template.Levels.Count || Template.Levels.Count == 1) return;
            var above = LinkedElements.Where(element => LevelOf(element) >= index)
                .Select(element => (Element: element, Level: LevelOf(element).Value, State: StateOf(element), Value: ValueOf(element), Name: VariableOf(element))).ToList();
            Unlink(above.Select(link => link.Element));
            if (index < Template.Safety.Count) Template.Safety.RemoveAt(index);
            Template.Levels.RemoveAt(index);
            foreach (var link in above.Where(link => link.Level > index))
            {
                SetSource(new[] { SystemTemplateLinkedProperties.At(SelectivePlace.BaseOf(link.Element), link.Level - 1) }, link.State, link.Value ?? 0.0, link.Name);
            }
        }

        internal void PutLevelCount(int count)
        {
            while (Template.Levels.Count < count) AddLevel();
            while (Template.Levels.Count > Math.Max(1, count)) RemoveLevel(Template.Levels.Count - 1);
        }

        private static int? LevelOf(PropertyId element) => SystemTemplateLinkedProperties.TryGet(element, out var row) ? row.Place?.A : null;

        // ------------------------------------------------------------------ the largueros of a level

        /// <summary>
        /// The front larguero, as the cell of a rack takes it (<c>SelectiveDraftEditor.SetBeam</c>): a peralte the new one does not admit becomes its
        /// first one, and a back larguero equal to it is «igual que el delantero». What is linked takes the value of its variable again.
        /// </summary>
        public void PutBeam(int level, string beamId)
        {
            var cell = Template.Levels[level];
            cell.BeamId = beamId?.Trim();
            cell.BeamPeralte = SelectiveChoiceOffers.PeralteFor(_catalog, beamId, cell.BeamPeralte) ?? cell.BeamPeralte;
            cell.BackBeamId = SelectiveBackBeam.Own(cell.BackBeamId, cell.BeamId);
            var own = new[] { SystemTemplateLinkedProperties.BackBeam, SystemTemplateLinkedProperties.BeamPeralte }
                .Select(measure => SystemTemplateLinkedProperties.At(measure, level)).ToList();
            PutAgain(row => own.Contains(row.PropertyId));
        }

        /// <summary>The back larguero; none of its own when it is the front one.</summary>
        public void PutBackBeam(int level, string beamId)
        {
            var cell = Template.Levels[level];
            cell.BackBeamId = SelectiveBackBeam.Own(beamId, cell.BeamId);
        }

        /// <summary>Why the two largueros of a level do not go together, as the cell of a rack says it; null when they do.</summary>
        internal string BackBeamRefusal(int level)
        {
            var cell = Template.Levels[level];
            return SelectiveBackBeam.Refusal(_catalog, cell.BackBeamId, cell.BeamId, cell.BeamPeralte);
        }

        internal string PeralteRefusal(int level)
        {
            var cell = Template.Levels[level];
            return SelectiveChoiceOffers.PeralteFor(_catalog, cell.BeamId, cell.BeamPeralte) == null ? null
                : "el larguero «" + cell.BeamId + "» no admite un peralte de " + cell.BeamPeralte.ToString("0.###", CultureInfo.InvariantCulture) + " in en el catálogo.";
        }

        // ------------------------------------------------------------------ the links

        private protected override RackCatalog LinkCatalog => _catalog;

        private protected override bool TryGetLinked(PropertyId element, out DraftLinkedProperty row)
        {
            row = SystemTemplateLinkedProperties.TryGet(element, out var found) ? found : null;
            return row != null;
        }

        private protected override bool Has(DraftLinkedProperty row) => SystemTemplateLinkedProperties.Has(Template, (SystemTemplateLinkedProperty)row);

        private protected override LinkedDraftEditor LinkProbe(IReadOnlyDictionary<PropertyId, string> names)
            => new SystemTemplateDraftEditor(Template, _composed, _catalog, names);

        private protected override string StructuralLinkRefusal() => null;

        internal override bool ComposeLinks(out string error)
        {
            error = LinkRefusal();
            if (error != null) return false;
            var design = LinkedRackDesign.Of(Template, TemplateLinks.None);
            WriteLinks(design);
            KeepLinksOf(design);
            _composed = TemplateLinks.Of(design.Links);
            return true;
        }

        internal override LinkedRackDesign ComposedDesign => LinkedRackDesign.Of(SelectiveSystemTemplates.CopyOf(Template), _composed);

        internal override string ComposedBlock
            => SelectiveSystemTemplates.IsUsable(Template) ? null : "A la plantilla le falta algún nivel completo (tarima, tarimas por nivel y larguero).";
    }
}
