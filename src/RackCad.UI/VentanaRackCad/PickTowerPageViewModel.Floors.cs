using System;
using System.Collections.Generic;
using System.Linq;
using RackCad.Application.Catalogs;
using RackCad.Application.ProjectVariables;
using RackCad.Application.Systems.PickTower;
using RackCad.Domain.Systems.PickTower;

namespace RackCad.UI.VentanaRackCad
{
    /// <summary>
    /// I-79 (Lote 11, ADR-0082): the post of the headers and the floors of the aisles. «Automático» takes the larguero of the catalog that goes on the
    /// troquel of the post, so a post or a larguero added to the catalog is here by itself; a chosen one is never changed for another, but when the post
    /// changes by hand the ones that no longer go on it are taken back to «Automático», and the page says so.
    /// </summary>
    public sealed partial class PickTowerPageViewModel
    {
        private const string FloorLevelKey = LevelKey + "floor:";
        private const string AutomaticKey = "auto";

        internal const string BeamsTakenBackText = "Los largueros elegidos para el piso de los pasillos no van en el troquel del poste de ahora: volvieron a «Automático».";

        private IReadOnlyList<SelectiveChoiceItem> _floorChoices = Array.Empty<SelectiveChoiceItem>();

        // The catalog the lists offer; none when it cannot be read, and then the previews say why.
        private RackCatalog OfferedCatalog
        {
            get
            {
                try
                {
                    return PreviewCatalog;
                }
                catch (Exception)
                {
                    return null;
                }
            }
        }

        // ------------------------------------------------------------------ the post

        private SelectiveChoiceItem PostChoice()
        {
            var template = Draft.CabeceraTemplate;
            var isGiven = PickTowerPosts.IsGiven(Draft);
            var given = isGiven ? "Lo da la plantilla «" + template.Name + "»." : null;
            var posts = PickTowerPosts.For(Draft, OfferedCatalog).Where(post => !string.IsNullOrWhiteSpace(post?.Id)).GroupBy(post => post.Id.Trim(), StringComparer.OrdinalIgnoreCase)
                .Select(group => group.First()).OrderBy(post => post.Label, StringComparer.CurrentCultureIgnoreCase).ToList();
            var now = PickTowerPosts.Of(Draft, OfferedCatalog);
            var list = new SelectiveChoiceItem("post", "Poste", posts.Select(post => new SelectiveChoiceOption(post.Id.Trim(), post.Label)).ToList(), now?.Id.Trim(),
                given ?? (now == null ? string.Empty : "De " + RackTroqueles.NameOf(RackTroqueles.OfPost(OfferedCatalog, now.Id)) + "."),
                id => Choose(() => WithBeamsThatGo(() => Edit(rack => PickTowerEditing.WithPost(rack, id)))), isGiven);
            return _links.WithVariable(list, "kPost", PickTowerLinkedProperties.Post,
                locked: _editor.IsLinked(PickTowerLinkedProperties.Post) ? null
                    : Draft.Construction == Domain.RackFrames.FrameConstruction.StructuralBolted ? SelectiveEditorViewModel.StructuralPostText : given);
        }

        // A change of the post by hand, and after it the largueros of the floors that do not go on it.
        private string WithBeamsThatGo(Func<string> change)
        {
            var refusal = change();
            if (refusal != null) return refusal;
            _tookBeamsBack = !ReferenceEquals(PickTowerPosts.WithBeamsThatGo(Draft, OfferedCatalog), Draft);
            return _tookBeamsBack ? Edit(rack => PickTowerPosts.WithBeamsThatGo(rack, OfferedCatalog)) : null;
        }

        private bool _tookBeamsBack;

        // After the change was shown: what it did beside what was asked.
        private void SayBeamsTakenBack()
        {
            if (!_tookBeamsBack) return;
            _tookBeamsBack = false;
            SetStatus(BeamsTakenBackText, failed: false);
            _statusIsOfAChange = true;
        }

        // ------------------------------------------------------------------ the floors

        /// <summary>«Lleva piso en los pasillos».</summary>
        public bool HasFloors
        {
            get => Draft.Floors.IsOn;
            set
            {
                if (Draft.Floors.IsOn != value) Write(rack => PickTowerEditing.WithFloors(rack, floors => floors with { IsOn = value }));
            }
        }

        public SelectiveLinkedFieldItem HasFloorsLink => (_links.Beside(PickTowerLinkedProperties.HasFloors) as SelectiveElementFieldItem)?.Linked;

        public bool CanWriteHasFloors => _links.ByHand(PickTowerLinkedProperties.HasFloors);

        public PickTowerField FloorPeralte { get; }

        public PickTowerField FloorJoists { get; }

        public PickTowerField FloorRails { get; }

        public PickTowerField FloorRailHeight { get; }

        /// <summary>The cover and the two largueros.</summary>
        public IReadOnlyList<SelectiveChoiceItem> FloorChoices => _floorChoices;

        private PickTowerField FloorCount(string name, PropertyId property, Func<PickTowerFloors, int, PickTowerFloors> change, string tip) =>
            Linkable(PickTowerField.Count(name, PickTowerRules.MaxFloorPieces,
                field => Read(field, () => Edit(rack => PickTowerEditing.WithFloors(rack, floors => change(floors, field.Whole)))), tip, least: 0), property);

        private PickTowerField FloorLength(string name, PropertyId property, Func<PickTowerFloors, double, PickTowerFloors> change, string tip) =>
            Length(name, property, (rack, value) => PickTowerEditing.WithFloors(rack, floors => change(floors, value)), tip);

        // What is enabled, before the boxes take their variables.
        private void EnableFloors()
        {
            var floors = Draft.Floors;
            FloorPeralte.IsEnabled = FloorJoists.IsEnabled = FloorRails.IsEnabled = floors.IsOn;
            FloorRailHeight.IsEnabled = floors.IsOn && floors.Rails > 0;
            foreach (var row in Levels) row.Floor.IsEnabled = floors.IsOn;
        }

        private void ShowFloors()
        {
            foreach (var row in Levels)
            {
                Link(row.Floor, FloorLevelKey + row.Name, PickTowerLinkedProperties.FloorElevation, new[] { SelectivePlace.TowerLevel(row.Level) });
                row.Floor.ShowEmptyAs(Draft.Levels[row.Level - 1]);
                row.Floor.Show(Draft.Floors.ElevationAt(row.Level));
            }

            var troquel = RackTroqueles.OfPost(OfferedCatalog, PickTowerPosts.Of(Draft, OfferedCatalog)?.Id);
            var decks = new[] { PickTowerDeck.Grating, PickTowerDeck.Chipboard, PickTowerDeck.Mdf, PickTowerDeck.Resindek, PickTowerDeck.Sheet, PickTowerDeck.SteelDeck, PickTowerDeck.None };
            var next = new[]
            {
                new SelectiveChoiceItem("floorDeck", "Cubierta", decks.Select(deck => new SelectiveChoiceOption(deck.ToString(), PickTowerFloorText.NameOf(deck))).ToList(),
                    Draft.Floors.Deck.ToString(), "Va sobre los cargadores. En el dibujo es una línea, y en el BOM sus m² por nivel.",
                    deck => Choose(() => Edit(rack => PickTowerEditing.WithFloors(rack, floors => floors with { Deck = Enum.Parse<PickTowerDeck>(deck) }))), !HasFloors),
                Beam("floorEdge", "Larguero de las orillas", Draft.Floors.EdgeBeamId, (floors, id) => floors with { EdgeBeamId = id },
                    RackLargueroShape.Escalon, "El de los extremos del piso, y el de los travesaños del barandal."),
                Beam("floorInner", "Larguero de en medio", Draft.Floors.InnerBeamId, (floors, id) => floors with { InnerBeamId = id },
                    RackLargueroShape.EscalonConAngulo, "El de los postes con piso a los dos lados."),
            };
            if (SelectiveChoiceItem.RefreshList(ref _floorChoices, next)) OnPropertyChanged(nameof(FloorChoices));

            SelectiveChoiceItem Beam(string key, string label, string chosen, Func<PickTowerFloors, string, PickTowerFloors> put, RackLargueroShape shape, string what)
            {
                var offered = RackTroqueles.BeamsFor(OfferedCatalog, troquel).ToList();
                var options = new[] { new SelectiveChoiceOption(AutomaticKey, "Automático") }.Concat(offered.Select(beam => new SelectiveChoiceOption(beam.Id.Trim(), beam.Label))).ToList();
                var selected = string.IsNullOrWhiteSpace(chosen) ? AutomaticKey : offered.Find(beam => string.Equals(beam.Id.Trim(), chosen.Trim(), StringComparison.OrdinalIgnoreCase))?.Id.Trim();
                if (selected == null) options.Add(new SelectiveChoiceOption(selected = chosen, chosen)); // one that does not go: it is shown, and the page says why
                var automatic = RackTroqueles.Automatic(OfferedCatalog, troquel, shape);
                var hint = selected != AutomaticKey || automatic == null ? what
                    : what + " Ahora: «" + automatic.Label + "»" + (RackTroqueles.ShapeOf(automatic.Id) == shape ? "."
                        : ", porque el catálogo todavía no tiene el " + RackTroqueles.NameOf(shape) + " de " + RackTroqueles.NameOf(troquel) + ".");
                return new SelectiveChoiceItem(key, label, options, selected, hint,
                    id => Choose(() => Edit(rack => PickTowerEditing.WithFloors(rack, floors => put(floors, id == AutomaticKey ? null : id)))), !HasFloors);
            }
        }

        private void WriteFloorElevation(PickTowerLevelRow row)
        {
            if (row.Floor.HasProblem) Changed();
            else Write(rack => PickTowerEditing.WithFloorElevation(rack, row.Level, row.Floor.Value));
        }

        // ------------------------------------------------------------------ the cells chosen in «Matriz»

        private IReadOnlyList<PickTowerFloorCell> ChosenFloorCells => _chosen.Where(key => key.Level > 0 && Draft.FrontAt(key.Front).Use == PickTowerFrontUse.Aisle)
            .Select(key => new PickTowerFloorCell(key.Front, key.Level)).Distinct().ToList();

        /// <summary>Some front chosen is an aisle: «Piso en el pasillo» is there.</summary>
        public bool OffersChosenFloor => _chosen.Any(key => Draft.FrontAt(key.Front).Use == PickTowerFrontUse.Aisle);

        public bool CanEditChosenFloor => HasFloors && ChosenFloorCells.Count > 0;

        /// <summary>Whether the levels chosen of the aisles have a floor; null when some have and some do not.</summary>
        public bool? ChosenFloor
        {
            get
            {
                var has = ChosenFloorCells.Select(cell => Draft.HasFloorAt(cell.Front, cell.Level)).Distinct().ToList();
                return has.Count == 2 ? null : has.Count == 1 && has[0];
            }
            set
            {
                var shown = ChosenFloor;
                var put = !shown.HasValue || value == true; // with a mixed choice, a click puts it in all of them
                var cells = ChosenFloorCells;
                if (put == shown || !CanEditChosenFloor) OnPropertyChanged();
                else Write(rack => PickTowerEditing.WithFloorAt(rack, cells, put));
            }
        }

        public string ChosenFloorNote => !OffersChosenFloor ? string.Empty
            : !HasFloors ? "Los pasillos de esta torre no llevan piso: actívalo en «Rack», en «Pisos en los pasillos»."
            : ChosenFloorCells.Count == 0 ? "Aquí es el piso del edificio: elige un nivel de arriba."
            : ChosenFloor == null ? "Unos lo llevan y otros no: márcalo para ponerlo en todos." : string.Empty;

        private void RaiseChosenFloor()
        {
            foreach (var name in new[] { nameof(OffersChosenFloor), nameof(CanEditChosenFloor), nameof(ChosenFloor), nameof(ChosenFloorNote) }) OnPropertyChanged(name);
        }
    }
}
