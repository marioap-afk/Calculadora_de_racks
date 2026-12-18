using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using RackCad.Application.ProjectVariables;
using RackCad.Application.Systems.Selective;
using RackCad.Domain.Systems.Selective;

namespace RackCad.Application.VentanaRackCad
{
    /// <summary>
    /// I-76: the frente and level templates of the drawing in the draft of a Selectivo (the Owner, 2026-12-14). A frente uses a frente
    /// template, or a cell uses a level template, or they are their own; a frente template rules all its levels, so a cell of such a frente
    /// takes no level template. What a template gives is written in the frente or the cell, and the cells it gives are not written by the
    /// other edits of the draft (they say so): to change one there, the template is taken away first and the frente or the cell keeps what
    /// it has, as its own. The page «Plantillas» and the editor of the rack write through here. Every method leaves the recomposition to the
    /// caller, like the other edits of the draft, and refuses without writing anything.
    /// </summary>
    public sealed partial class SelectiveDraftEditor
    {
        /// <summary>What a write leaves out because a template gives it (the edits of the cells and the fronts of the draft).</summary>
        public const string TemplatedCellsText = "Lo que da una plantilla de frente o de nivel no se cambia aquí: quita antes la plantilla y el frente o la celda se quedan como propios.";

        // ------------------------------------------------------------------ what the rack uses

        /// <summary>The templates some frente or cell of the rack uses, as the rack has them.</summary>
        public IReadOnlyList<DrawingSystemTemplate> SystemTemplates
        {
            get
            {
                var used = new List<DrawingSystemTemplate>();
                foreach (var place in SystemTemplatePlaces())
                {
                    if (!used.Contains(place.Template)) used.Add(place.Template);
                }

                return used;
            }
        }

        /// <summary>The frente template that frente of that fondo uses; null when it is its own or does not exist.</summary>
        public DrawingSystemTemplate FrenteTemplateAt(int fondo, int front)
            => SelectiveSystemTemplates.FrenteOf(_state.SystemTemplates, _state.DesignBayAt(fondo, front));

        /// <summary>The level template that cell of that fondo uses; null with a frente template, when it is its own, or does not exist.</summary>
        public DrawingSystemTemplate NivelTemplateAt(int fondo, int front, int level)
        {
            var bay = _state.DesignBayAt(fondo, front);
            return bay == null || level < 0 || level >= bay.Levels.Count ? null : SelectiveSystemTemplates.NivelOf(_state.SystemTemplates, bay, bay.Levels[level]);
        }

        /// <summary>The template that gives that cell of that fondo: its frente's, or its own level's; null when none.</summary>
        public DrawingSystemTemplate SystemTemplateGiving(int fondo, int front, int level)
            => FrenteTemplateAt(fondo, front) ?? NivelTemplateAt(fondo, front, level);

        /// <summary>Every frente and cell of the rack that uses a template, fondo by fondo.</summary>
        public IReadOnlyList<SelectiveSystemTemplatePlace> SystemTemplatePlaces()
        {
            var places = new List<SelectiveSystemTemplatePlace>();
            for (var k = 0; k < FondoCount; k++)
            {
                for (var f = 0; f < FrontCount(k); f++)
                {
                    var bay = _state.DesignBayAt(k, f);
                    if (SelectiveSystemTemplates.FrenteOf(_state.SystemTemplates, bay) is DrawingSystemTemplate frente)
                    {
                        places.Add(new SelectiveSystemTemplatePlace(k, f, null, frente));
                        continue;
                    }

                    for (var l = 0; l < bay.Levels.Count; l++)
                    {
                        if (SelectiveSystemTemplates.NivelOf(_state.SystemTemplates, bay, bay.Levels[l]) is DrawingSystemTemplate nivel)
                            places.Add(new SelectiveSystemTemplatePlace(k, f, l, nivel));
                    }
                }
            }

            return places;
        }

        /// <summary>The frentes and cells that use the template.</summary>
        public IReadOnlyList<SelectiveSystemTemplatePlace> PlacesOfSystemTemplate(string id)
            => SystemTemplatePlaces().Where(p => SelectiveSystemTemplates.SameId(p.Template.Id, id)).ToList();

        // ------------------------------------------------------------------ the editor of the rack

        /// <summary>
        /// Those frentes, in every fondo of the scope, use <paramref name="template"/>: its levels, its «larguero a piso» and its elevation.
        /// Null takes the template away: the frente keeps what it has, as its own. A rack has ONE version of a template: if it already used it
        /// as another version, every frente that uses it takes this one.
        /// </summary>
        public SelectiveDraftEdit UseFrenteTemplate(IEnumerable<int> fronts, DrawingSystemTemplate template)
        {
            var chosen = (fronts ?? Enumerable.Empty<int>()).Distinct().OrderBy(f => f).ToList();
            if (chosen.Count == 0) return SelectiveDraftEdit.Refuse("Elige al menos un frente.");
            if (template != null && (!SelectiveSystemTemplates.IsUsable(template) || template.Kind != DrawingSystemTemplateKind.Frente))
                return SelectiveDraftEdit.Refuse("Esa no es una plantilla de frente que se pueda usar.");
            var places = ScopeFronts(chosen, out var missing);
            if (places.Count == 0) return SelectiveDraftEdit.Refuse("Ese frente no existe en los fondos de la vista.");
            Commit();
            if (template == null)
            {
                foreach (var (fondo, front) in places) _state.LeaveFrente(fondo, front);
            }
            else
            {
                PutFrente(places.Concat(FrentesOf(template.Id)).Distinct().ToList(), template);
            }

            Commit();
            return new SelectiveDraftEdit(places.Count, missing, null);
        }

        /// <summary>
        /// Those cells, in every fondo of the scope, use <paramref name="template"/>; null takes it away and the cell keeps what it has. A
        /// cell of a frente that has a frente template is left out, and said: its frente gives it.
        /// </summary>
        public SelectiveDraftEdit UseNivelTemplate(IEnumerable<SelectiveMatrixPosition> cells, DrawingSystemTemplate template)
        {
            if (template != null && (!SelectiveSystemTemplates.IsUsable(template) || template.Kind != DrawingSystemTemplateKind.Nivel))
                return SelectiveDraftEdit.Refuse("Esa no es una plantilla de nivel que se pueda usar.");
            var places = ScopeCells(cells, out var missing);
            if (places.Count == 0) return SelectiveDraftEdit.Refuse("Elige al menos una celda que exista en los fondos de la vista.");
            var free = places.Where(p => FrenteTemplateAt(p.Fondo, p.Front) == null).ToList();
            if (free.Count == 0)
            {
                var frente = FrenteTemplateAt(places[0].Fondo, places[0].Front);
                return SelectiveDraftEdit.Refuse("Ese nivel lo da la plantilla de frente «" + frente.Name + "». Para usar una plantilla de nivel, quita antes la del frente.");
            }

            Commit();
            if (template == null)
            {
                foreach (var (fondo, front, level) in free) _state.LeaveNivel(fondo, front, level);
            }
            else
            {
                // The cells that used the template are read BEFORE the rack takes this version (PutNivel): after it, a cell with the copy the
                // rack had would no longer hold, and would lose its link.
                PutNivel(free.Concat(NivelesOf(template.Id)).Distinct().ToList(), template);
            }

            Commit();
            return new SelectiveDraftEdit(free.Count, missing, null) { Templated = places.Count - free.Count };
        }

        /// <summary>
        /// «Hacer plantilla con este frente…»: a new frente template with what those frentes have (they must be the same in every fondo of the
        /// scope), and they use it.
        /// </summary>
        public SelectiveDraftEdit MakeFrenteTemplate(IEnumerable<int> fronts, string id, string name, out DrawingSystemTemplate template)
        {
            template = null;
            if (string.IsNullOrWhiteSpace(name)) return SelectiveDraftEdit.Refuse("Escribe un nombre para la plantilla.");
            if (string.IsNullOrWhiteSpace(id)) return SelectiveDraftEdit.Refuse("La plantilla necesita un identificador.");
            var places = ScopeFronts((fronts ?? Enumerable.Empty<int>()).Distinct().ToList(), out _);
            if (places.Count == 0) return SelectiveDraftEdit.Refuse("Elige un frente que exista en los fondos de la vista.");
            if (places.Select(p => FrenteTemplateAt(p.Fondo, p.Front)).FirstOrDefault(t => t != null) is DrawingSystemTemplate used)
                return SelectiveDraftEdit.Refuse("Ese frente ya usa la plantilla «" + used.Name + "».");

            // I-78: a template does not keep the sides of the larguero yet; made with a level of one side, using it would put both back.
            if (places.Any(p => SelectiveSystemTemplates.HasOneSide(_state.DesignBayAt(p.Fondo, p.Front)?.Levels))) return SelectiveDraftEdit.Refuse(OneSideTemplateText);

            var made = FrenteFrom(places[0].Fondo, places[0].Front, id, name);
            var others = places.Skip(1).Select(p => FrenteFrom(p.Fondo, p.Front, id, name)).ToList();
            if (others.Any(o => !SelectiveSystemTemplates.SameVersion(made, o)))
                return SelectiveDraftEdit.Refuse(places.Select(p => p.Front).Distinct().Count() > 1
                    ? "Los frentes elegidos no son iguales" + SafetyDiffers(made, others) + ": una plantilla se hace con un frente, o con varios que tengan lo mismo."
                    : "Ese frente no es igual en todos los fondos de la vista: elige un fondo.");
            if (!SelectiveSystemTemplates.IsUsable(made)) return SelectiveDraftEdit.Refuse("Ese frente no tiene todo lo que lleva una plantilla (tarima, tarimas y larguero en cada nivel).");

            var edit = UseFrenteTemplate(places.Select(p => p.Front), made);
            if (!edit.Refused) template = SelectiveSystemTemplates.CopyOf(made);
            return edit;
        }

        /// <summary>I-78: why no template is made with a level whose larguero goes on one side only.</summary>
        public const string OneSideTemplateText = "Las plantillas todavía no guardan los lados del larguero, y ahí hay un nivel con larguero de un solo lado. "
            + "Ponlo en «Los dos lados» antes de hacer la plantilla. No se aplicó nada.";

        /// <summary>«Hacer plantilla con este nivel…»: as <see cref="MakeFrenteTemplate"/>, with what those cells have.</summary>
        public SelectiveDraftEdit MakeNivelTemplate(IEnumerable<SelectiveMatrixPosition> cells, string id, string name, out DrawingSystemTemplate template)
        {
            template = null;
            if (string.IsNullOrWhiteSpace(name)) return SelectiveDraftEdit.Refuse("Escribe un nombre para la plantilla.");
            if (string.IsNullOrWhiteSpace(id)) return SelectiveDraftEdit.Refuse("La plantilla necesita un identificador.");
            var asked = (cells ?? Enumerable.Empty<SelectiveMatrixPosition>()).Distinct().ToList();
            var places = ScopeCells(asked, out _);
            if (places.Count == 0) return SelectiveDraftEdit.Refuse("Elige una celda que exista en los fondos de la vista.");
            if (places.Select(p => SystemTemplateGiving(p.Fondo, p.Front, p.Level)).FirstOrDefault(t => t != null) is DrawingSystemTemplate used)
                return SelectiveDraftEdit.Refuse("Esa celda ya la da la plantilla «" + used.Name + "».");

            if (places.Any(p => SelectiveSystemTemplates.HasOneSide(new[] { _state.DesignBayAt(p.Fondo, p.Front)?.Levels[p.Level] }))) // I-78, as the frente
                return SelectiveDraftEdit.Refuse(OneSideTemplateText);

            var made = NivelFrom(places[0].Fondo, places[0].Front, places[0].Level, id, name);
            var others = places.Skip(1).Select(p => NivelFrom(p.Fondo, p.Front, p.Level, id, name)).ToList();
            if (others.Any(o => !SelectiveSystemTemplates.SameVersion(made, o)))
                return SelectiveDraftEdit.Refuse(asked.Count > 1
                    ? "Las celdas elegidas no son iguales" + SafetyDiffers(made, others) + ": una plantilla se hace con una celda, o con varias que tengan lo mismo."
                    : "Esa celda no es igual en todos los fondos de la vista: elige un fondo.");
            if (!SelectiveSystemTemplates.IsUsable(made)) return SelectiveDraftEdit.Refuse("Esa celda no tiene todo lo que lleva una plantilla (tarima, tarimas y larguero).");

            var edit = UseNivelTemplate(asked, made);
            if (!edit.Refused) template = SelectiveSystemTemplates.CopyOf(made);
            return edit;
        }

        // ------------------------------------------------------------------ the page «Plantillas»

        /// <summary>The template changed in the drawing: every frente or cell of the rack that uses it takes it as it is now.</summary>
        public SelectiveDraftEdit UpdateSystemTemplate(DrawingSystemTemplate template)
            => ReplaceSystemTemplate(template?.Id, template);

        /// <summary>The template goes from the rack, and its frentes or cells use <paramref name="other"/>, of the same kind.</summary>
        public SelectiveDraftEdit ReplaceSystemTemplate(string id, DrawingSystemTemplate other)
        {
            var frentes = FrentesOf(id);
            var niveles = NivelesOf(id);
            if (frentes.Count + niveles.Count == 0) return SelectiveDraftEdit.Refuse("Ningún frente ni celda del rack usa esa plantilla.");
            if (!SelectiveSystemTemplates.IsUsable(other)) return SelectiveDraftEdit.Refuse("Esa plantilla no se puede usar: le falta algún nivel completo.");
            if ((frentes.Count > 0 && other.Kind != DrawingSystemTemplateKind.Frente) || (niveles.Count > 0 && other.Kind != DrawingSystemTemplateKind.Nivel))
                return SelectiveDraftEdit.Refuse("Una plantilla de frente solo se cambia por otra de frente, y una de nivel por otra de nivel.");
            Commit();
            if (other.Kind == DrawingSystemTemplateKind.Frente) PutFrente(frentes.Concat(FrentesOf(other.Id)).Distinct().ToList(), other);
            else PutNivel(niveles.Concat(NivelesOf(other.Id)).Distinct().ToList(), other);
            Commit();
            return new SelectiveDraftEdit(frentes.Count + niveles.Count, 0, null);
        }

        /// <summary>The rack leaves the template and every frente or cell that used it keeps what it has, as its own: the drawing does not change.</summary>
        public SelectiveDraftEdit ReleaseSystemTemplate(string id)
        {
            var frentes = FrentesOf(id);
            var niveles = NivelesOf(id);
            if (frentes.Count + niveles.Count == 0) return SelectiveDraftEdit.Refuse("Ningún frente ni celda del rack usa esa plantilla.");
            Commit();
            foreach (var (fondo, front) in frentes) _state.LeaveFrente(fondo, front);
            foreach (var (fondo, front, level) in niveles) _state.LeaveNivel(fondo, front, level);
            Commit();
            return new SelectiveDraftEdit(frentes.Count + niveles.Count, 0, null);
        }

        // ------------------------------------------------------------------ the cabeceras that stop reaching

        /// <summary>
        /// The posts whose cabecera has a height of its own (a template of fixed height, or one of the post) and ends below the top load level
        /// of that post, on the last valid recomposition: what a change of the levels can leave behind (empty before one).
        /// </summary>
        public IReadOnlyList<SelectiveCabeceraBelowTop> CabecerasBelowTop()
        {
            var found = new List<SelectiveCabeceraBelowTop>();
            if (System == null) return found;
            foreach (var address in AllPosts())
            {
                var own = _state.CabeceraAt(address.FondoIndex, address.PostIndex);
                var template = own == null ? CabeceraTemplateAt(address.FondoIndex, address.PostIndex) : null;
                var height = own?.Height ?? (template != null && !template.EachPostHeight ? template.Cabecera.Height : 0.0);
                if (!(height > 0.0)) continue;
                var bays = SelectiveDepthLayout.BaysOfFondo(System, address.FondoIndex);
                if (bays == null || address.PostIndex > bays.Count) continue;
                var top = SelectivePostGeometry.TopLevelYAtPost(bays, address.PostIndex);
                if (SelectiveCabeceraHeightReview.IsBelowTopLoad(height, top)) found.Add(new SelectiveCabeceraBelowTop(address, height, top, template?.Name));
            }

            return found;
        }

        /// <summary>The words for the cabeceras of <paramref name="now"/> that did not appear in <paramref name="before"/>; null when there are none.</summary>
        public string CabecerasNoLongerReaching(IReadOnlyList<SelectiveCabeceraBelowTop> before, IReadOnlyList<SelectiveCabeceraBelowTop> now)
        {
            var fresh = (now ?? Array.Empty<SelectiveCabeceraBelowTop>()).Where(n => !(before ?? Array.Empty<SelectiveCabeceraBelowTop>()).Any(b => b.Address.Equals(n.Address))).ToList();
            if (fresh.Count == 0) return null;
            var places = fresh.Take(4).Select(f => CabeceraWhere(f.Address.FondoIndex, f.Address.PostIndex) + " (" + Num(f.Height) + " in, el último nivel queda a " + Num(f.TopLoadLevel) + " in)").ToList();
            var more = fresh.Count > places.Count ? " y " + (fresh.Count - places.Count).ToString(CultureInfo.InvariantCulture) + " más" : string.Empty;
            return "La cabecera de " + string.Join(", ", places) + more + " ya no llegaría al último nivel de carga: tiene su propia altura. Cámbiala antes, o deja este rack como está.";
        }

        // ------------------------------------------------------------------ helpers

        private List<(int Fondo, int Front)> FrentesOf(string id)
            => PlacesOfSystemTemplate(id).Where(p => p.Level == null).Select(p => (p.Fondo, p.Front)).ToList();

        private List<(int Fondo, int Front, int Level)> NivelesOf(string id)
            => PlacesOfSystemTemplate(id).Where(p => p.Level != null).Select(p => (p.Fondo, p.Front, p.Level.Value)).ToList();

        // The fronts asked, in every fondo of the scope that has them; how many asked places a fondo lacks.
        private List<(int Fondo, int Front)> ScopeFronts(IReadOnlyCollection<int> fronts, out int missing)
        {
            var places = new List<(int, int)>();
            missing = 0;
            foreach (var fondo in ScopeFondos)
            {
                foreach (var front in fronts)
                {
                    if (front >= 0 && front < FrontCount(fondo)) places.Add((fondo, front));
                    else missing++;
                }
            }

            return places;
        }

        private List<(int Fondo, int Front, int Level)> ScopeCells(IEnumerable<SelectiveMatrixPosition> cells, out int missing)
        {
            var places = new List<(int, int, int)>();
            missing = 0;
            var asked = (cells ?? Enumerable.Empty<SelectiveMatrixPosition>()).Distinct().ToList();
            foreach (var fondo in ScopeFondos)
            {
                foreach (var cell in asked)
                {
                    if (cell.FrontIndex >= 0 && cell.FrontIndex < FrontCount(fondo) && cell.LevelIndex >= 0 && cell.LevelIndex < LevelCount(fondo, cell.FrontIndex))
                        places.Add((fondo, cell.FrontIndex, cell.LevelIndex));
                    else missing++;
                }
            }

            return places;
        }

        private void PutFrente(IReadOnlyList<(int Fondo, int Front)> places, DrawingSystemTemplate template)
        {
            if (places.Count == 0) return;
            _state.TakeSystemTemplate(template);
            foreach (var (fondo, front) in places) _state.GiveFrente(fondo, front, template);
        }

        private void PutNivel(IReadOnlyList<(int Fondo, int Front, int Level)> places, DrawingSystemTemplate template)
        {
            if (places.Count == 0) return;
            _state.TakeSystemTemplate(template);
            foreach (var (fondo, front, level) in places) _state.GiveNivel(fondo, front, level, template);
        }

        private DrawingSystemTemplate FrenteFrom(int fondo, int front, string id, string name)
        {
            var bay = _state.DesignBayAt(fondo, front);
            var made = new DrawingSystemTemplate
            {
                Id = id.Trim(),
                Name = name.Trim(),
                Kind = DrawingSystemTemplateKind.Frente,
                FloorBeam = bay.FloorBeam,
                FloorBeamRise = bay.FloorBeamRiseOverride ?? _legacyFloorBeamRise,
            };
            foreach (var level in bay.Levels) made.Levels.Add(SelectiveSystemTemplates.CopyLevel(level));
            for (var l = 0; l < bay.Levels.Count; l++) TakeSafety(made, l, bay, front, l);
            return made;
        }

        private DrawingSystemTemplate NivelFrom(int fondo, int front, int level, string id, string name)
        {
            var bay = _state.DesignBayAt(fondo, front);
            var made = new DrawingSystemTemplate { Id = id.Trim(), Name = name.Trim(), Kind = DrawingSystemTemplateKind.Nivel };
            made.Levels.Add(SelectiveSystemTemplates.CopyLevel(bay.Levels[level]));
            TakeSafety(made, 0, bay, front, level);
            return made;
        }

        // A template made with a frente or a cell says of each level what its larguero carries now: «con» or «sin» parrilla and tope, in
        // what the rack chose; nothing for a family the rack did not choose, or a level with no larguero (each rack decides there).
        private void TakeSafety(DrawingSystemTemplate made, int index, SelectiveBayDesign bay, int front, int level)
        {
            var parrilla = SelectiveSafetyFamilies.SelectedOfType(_safety, Catalog?.SafetyElements, SelectiveSafetyDefaults.ParrillaType);
            var tope = SelectiveSafetyFamilies.SelectedOfType(_safety, Catalog?.SafetyElements, SelectiveSafetyDefaults.TopeType);
            SelectiveSystemTemplates.SetSafety(made, index,
                SelectiveSystemTemplateSafety.Current(parrilla, SelectiveSafetyDefaults.ParrillaType, bay, front, level),
                SelectiveSystemTemplateSafety.Current(tope, SelectiveSafetyDefaults.TopeType, bay, front, level));
        }

        // «: no tienen la misma parrilla o el mismo tope» when only those differ.
        private static string SafetyDiffers(DrawingSystemTemplate made, IEnumerable<DrawingSystemTemplate> others)
        {
            var bare = SelectiveSystemTemplates.CopyOf(made);
            bare.Safety.Clear();
            return others.All(o =>
            {
                var other = SelectiveSystemTemplates.CopyOf(o);
                other.Safety.Clear();
                return SelectiveSystemTemplates.SameVersion(bare, other);
            })
                ? " (no tienen la misma parrilla o el mismo tope)"
                : string.Empty;
        }

        // The parrilla and the tope the templates give, in what the rack chose (on every recomposition, so choosing a piece afterwards
        // gives them too); false, with the reason, when two templates disagree on one larguero.
        private bool ImposeTemplateSafety(SelectivePalletDesign built)
        {
            // I-74 Lote 09 (ADR-0062): a box of the grid a variable governs is not also given by a template, unless both say the same.
            if (TemplateGovernedBox(built) is { } clash)
            {
                LastError = clash;
                return false;
            }

            if (SelectiveSystemTemplateSafety.Impose(built, built.SafetySelections, Catalog?.SafetyElements, out var conflict)) ReplaceSafety(built.SafetySelections);
            if (conflict == null) return true;
            LastError = conflict;
            return false;
        }

        // Why a template and a variable disagree on the tope or the parrilla of one box; null when they do not.
        private string TemplateGovernedBox(SelectivePalletDesign built)
        {
            foreach (var demand in SelectiveSystemTemplateSafety.Demands(built))
            {
                var measure = SelectiveSafetyDefaults.IsType(demand.Type, SelectiveSafetyDefaults.TopeType)
                    ? SelectiveElementMeasures.TopeCell : SelectiveElementMeasures.ParrillaCell;
                var box = SelectivePlace.SafetyCell(demand.Front, demand.Grid).Of(measure);
                if (!IsLinked(box) || EffectiveOf(box) is not double value || SelectiveYesNoProperties.Is(value) == demand.On) continue;
                return SelectiveTemplateLinkGuard.BoxText(DescriptorOf(box), demand);
            }

            return null;
        }

        /// <summary>
        /// The families a template of the rack asks for that the rack did not choose («El rack no tiene parrilla elegida: …»); null when
        /// there is none (on the last valid recomposition).
        /// </summary>
        public string TemplateSafetyNotice
        {
            get
            {
                var missing = SelectiveSystemTemplateSafety.Unchosen(Design, _safety, Catalog?.SafetyElements);
                if (missing.Count == 0) return null;
                var it = missing.Count > 1 ? "los tiene elegidos" : missing[0] == "tope" ? "lo tiene elegido" : "la tiene elegida";
                return "Una plantilla de este rack pide " + string.Join(" y ", missing) + ", pero el rack no " + it
                       + " en «Seguridad»: con la pieza elegida, la plantilla los pone donde van.";
            }
        }

        // The cells of the scope a template gives (WriteCells leaves them out), by their address in each fondo.
        private HashSet<SelectiveCellAddress> TemplatedCells()
        {
            var cells = new HashSet<SelectiveCellAddress>();
            foreach (var place in SystemTemplatePlaces())
            {
                if (place.Level is int level) cells.Add(new SelectiveCellAddress(place.Fondo, place.Front, level));
                else
                {
                    for (var l = 0; l < LevelCount(place.Fondo, place.Front); l++) cells.Add(new SelectiveCellAddress(place.Fondo, place.Front, l));
                }
            }

            return cells;
        }

        // The fronts of the fondos of the scope a frente template gives (their «larguero a piso», elevation and level count are its own).
        private bool IsTemplatedFront(int front) => ScopeFondos.Any(fondo => FrenteTemplateAt(fondo, front) != null);
    }

    /// <summary>A post whose cabecera has a height of its own and ends below its top load level (I-76).</summary>
    public sealed record SelectiveCabeceraBelowTop(SelectiveHeaderAddress Address, double Height, double TopLoadLevel, string TemplateName);
}
