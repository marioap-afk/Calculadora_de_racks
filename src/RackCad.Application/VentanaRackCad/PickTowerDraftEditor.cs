using System;
using System.Collections.Generic;
using System.Linq;
using RackCad.Application.Catalogs;
using RackCad.Application.ProjectVariables;
using RackCad.Application.RackFrames;
using RackCad.Application.Systems.PickTower;
using RackCad.Domain.RackFrames;
using RackCad.Domain.Systems.PickTower;
using RackCad.Domain.Systems.Selective;

namespace RackCad.Application.VentanaRackCad
{
    /// <summary>
    /// I-79 (Lote 8, ADR-0079): the draft of the tower of the page «Torre de picking», with its fields governed by variables
    /// (<see cref="LinkedDraftEditor"/>). A tower is never changed in place: every change gives another one (<see cref="PickTowerEditing"/>), its
    /// height follows its levels (<see cref="PickTowerHeights"/>) and its links go with it. A tower with something wrong is a valid draft, the
    /// page says what (<see cref="PickTowerRules"/>); what is refused is a change that would leave a linked field with another number.
    /// </summary>
    public sealed class PickTowerDraftEditor : LinkedDraftEditor
    {
        private readonly Func<RackCatalog> _catalog;

        /// <param name="rack">The tower as it was read: it is not touched until something changes.</param>
        /// <param name="variables">What the variable of each linked field is called.</param>
        /// <param name="catalog">The catalog that tells which safety element is of which family; it is asked only for a field of the safety (Lote 10).</param>
        public PickTowerDraftEditor(PickTowerRack rack, IReadOnlyDictionary<PropertyId, string> variables = null, Func<RackCatalog> catalog = null)
        {
            Rack = rack ?? throw new ArgumentNullException(nameof(rack));
            _catalog = catalog;
            LoadLinks(rack.ValueLinks, variables);
        }

        // A copy to try a change on.
        private PickTowerDraftEditor(PickTowerDraftEditor other)
        {
            Rack = other.Rack;
            _catalog = other._catalog;
            RestoreLinks(other.SnapshotLinks());
        }

        internal RackCatalog Catalog => _catalog?.Invoke();

        /// <summary>The tower of the draft, with its links.</summary>
        public PickTowerRack Rack { get; private set; }

        /// <summary>Makes a change of the tower; null, or why it was not made and the draft stays as it was.</summary>
        public string Change(Func<PickTowerRack, PickTowerRack> change)
        {
            if (change == null) throw new ArgumentNullException(nameof(change));
            return Run(() => Rack = change(Rack));
        }

        /// <summary>The same for a change made through a linkable field.</summary>
        public string Run(Action change)
        {
            if (change == null) throw new ArgumentNullException(nameof(change));
            var (before, links) = (Rack, SnapshotLinks());
            change();
            if (ComposeLinks(out var error)) return null;
            Rack = before;
            RestoreLinks(links);
            return error;
        }

        /// <summary>
        /// What some cells carry. A bed takes the pallets that fit in it, but one whose pallets a variable gives keeps them: the link is of the
        /// pallets and not of the bed.
        /// </summary>
        public string ChangeLoad(IReadOnlyCollection<PickTowerCellKey> cells, PickTowerLoad load)
            => Run(() =>
            {
                Rack = PickTowerEditing.WithLoad(Rack, cells, load);
                PutAgain(row => row.ElementKind is SelectivePlaceKind.TowerCell or SelectivePlaceKind.TowerBed);
            });

        /// <summary>
        /// The tower without a level (1-based): its links leave with it, and those of the levels over it go down with them. <paramref name="remove"/>
        /// is how it is taken away.
        /// </summary>
        public string RemoveLevel(int level, Func<PickTowerRack, PickTowerRack> remove)
            => Run(() =>
            {
                Rack = remove(Rack);
                MoveLinks(element => Without(level, element));
            });

        // A level counts its place from 0, and a cell from the floor.
        private static PropertyId? Without(int level, PropertyId element)
        {
            if (!PickTowerLinkedProperties.TryGet(element, out var row) || row.Place is not { } at) return element;
            var measure = SelectivePlace.BaseOf(element);
            switch (row.ElementKind)
            {
                case SelectivePlaceKind.TowerLevel:
                    return at.A == level - 1 ? null : at.A < level - 1 ? element : (at with { A = at.A - 1 }).Of(measure);
                case SelectivePlaceKind.TowerCell:
                case SelectivePlaceKind.TowerBed:
                case SelectivePlaceKind.TowerPostLevel:
                    return at.B == level ? null : at.B < level ? element : (at with { B = at.B - 1 }).Of(measure);
                default:
                    return element;
            }
        }

        // ------------------------------------------------------------------ the safety (Lote 10)

        /// <summary>
        /// Whether a field of the safety by post has something to give there: nothing stands on the floor over a tunnel across, and no deflector goes
        /// where nothing is loaded. One with a link has, so that it can be unlinked; and so has every other field.
        /// </summary>
        public bool OffersSafetyAt(PropertyId element)
        {
            if (IsLinked(element) || !PickTowerLinkedProperties.TryGet(element, out var row) || row.Safety == null || row.Place is not { } at) return true;
            bool Stands(PickTowerSide side) => PickTowerSafetyRules.StandsOnFloor(Rack, at.A, side);
            var measure = SelectivePlace.BaseOf(element);
            return row.ElementKind == SelectivePlaceKind.TowerPostLevel ? PickTowerSafetyRules.TakesDeflector(Rack, at.A, at.B)
                : row.ElementKind != SelectivePlaceKind.Post
                || (!measure.Equals(PickTowerSafetyProperties.DefenseB) && Stands(PickTowerSide.A))
                || (!measure.Equals(PickTowerSafetyProperties.DefenseA) && Stands(PickTowerSide.B));
        }

        // ------------------------------------------------------------------ the cabecera template (I-76)

        /// <summary>Every header of the tower takes that template, or the calculated ones again with null; why not, and nothing changes.</summary>
        public string ChooseTemplate(DrawingCabeceraTemplate template, RackCatalog catalog)
            => PickTowerCabeceraTemplate.Refusal(template, Rack, catalog) ?? Change(rack => PickTowerCabeceraTemplate.With(rack, template));

        /// <summary>The tower stops using the template <paramref name="id"/> and takes <paramref name="other"/>, or its new version; nothing when it does not use it.</summary>
        public string ReplaceTemplate(string id, DrawingCabeceraTemplate other, RackCatalog catalog)
            => DrawingCabeceraTemplates.SameId(Rack.CabeceraTemplate?.Id, id) ? ChooseTemplate(other, catalog) : null;

        /// <summary>«Dejar como está» of the page «Plantillas»: a tower has no headers of its own to keep them in, so it is refused with what to do.</summary>
        public const string NoOwnHeadersText =
            "una torre de picking no guarda cabeceras propias: actualízala, elige otra plantilla o, en su página, «Calculadas» en «Plantilla de cabecera».";

        /// <summary>The name the drawing gave the tower: no field is governed by it.</summary>
        public void Rename(string name) => Rack = Rack with { Name = name ?? string.Empty };

        /// <summary>One step of a change that is being made (<see cref="Run"/>).</summary>
        public void Put(Func<PickTowerRack, PickTowerRack> change) => Rack = change(Rack);

        // ------------------------------------------------------------------ what the links ask

        private protected override RackCatalog LinkCatalog => Catalog;

        private protected override bool TryGetLinked(PropertyId element, out DraftLinkedProperty row)
        {
            row = PickTowerLinkedProperties.TryGet(element, out var found) ? found : null;
            return row != null;
        }

        // A field of the safety with no catalog to tell its family is not read: its link stays as it is in the drawing.
        private protected override bool Has(DraftLinkedProperty row)
            => row is PickTowerLinkedProperty { Safety: not null } safety ? Rack.Safety.Count > 0 && Catalog is { } catalog && safety.IsIn(Rack, catalog)
                : ((PickTowerLinkedProperty)row).IsIn(Rack);

        private protected override LinkedDraftEditor LinkProbe(IReadOnlyDictionary<PropertyId, string> names) => new PickTowerDraftEditor(this);

        // A tower whose guards a variable gives does not go back to the rule of the ends: its next change of fronts would be a change of that guard
        // (review of Lote 10).
        private protected override string StructuralLinkRefusal()
            => LinkedElements.FirstOrDefault(element => SelectivePlace.BaseOf(element).Equals(PickTowerSafetyProperties.LateralPost)) is { Value: not null } guard
               && TryGetLinked(guard, out var row) && Has(row)
               && PickTowerSafetyRules.GuardFollowsRule(RackCadSafetyEdit.Selected(Rack.Safety, Catalog, SelectiveSafetyDefaults.LateralType))
                ? LinkReasonOf(guard) : null;

        internal override bool ComposeLinks(out string error)
        {
            // Lote 15: the width first, so the height is the one of the tower that is kept. Lote 16: then what the steel of the tunnels decides, the height of their beams
            // among it, which the height of the headers counts.
            Rack = PickTowerHeights.Settled(PickTowerSteelSizes.Settled(PickTowerWidths.Settled(Rack)));
            error = LinkRefusal();
            if (error != null) return false;

            // Another set of links and never this one: the towers of before share it.
            var composed = LinkedRackDesign.Of(Rack with { ValueLinks = new Dictionary<string, string>(StringComparer.Ordinal) });
            WriteLinks(composed);
            KeepLinksOf(composed);
            Rack = composed.HasLinks ? composed.PickTower : Rack with { ValueLinks = PickTowerRack.NoLinks };
            return true;
        }

        internal override LinkedRackDesign ComposedDesign => LinkedRackDesign.Of(Rack);

        internal override string ComposedBlock => PickTowerRules.Check(Rack).FirstOrDefault(issue => issue.IsError)?.Text;
    }
}
