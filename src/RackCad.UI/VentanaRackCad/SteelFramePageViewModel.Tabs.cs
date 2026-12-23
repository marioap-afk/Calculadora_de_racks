using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using RackCad.Application.StructuralSections;
using RackCad.Application.Systems.SteelBeams;
using RackCad.Application.Systems.SteelColumns;
using RackCad.Application.Systems.SteelFrames;
using RackCad.Domain.Systems.SteelBeams;
using RackCad.Domain.Systems.SteelColumns;
using RackCad.Domain.Systems.SteelFrames;
using static RackCad.UI.VentanaRackCad.SteelColumnPageViewModel;

namespace RackCad.UI.VentanaRackCad
{
    /// <summary>
    /// What each tab of the page has, but for the joints, which are in their own part. A tab is made whole every time, which is cheap, and put only when its parts are others
    /// (<see cref="SteelColumnPageViewModel.ShapeOf"/>): its cells read the frame of the page, so the ones that were there are right with only reading it again.
    /// </summary>
    public sealed partial class SteelFramePageViewModel
    {
        private const double Half = SteelColumnPageViewModel.Half;
        private const double Whole = SteelColumnPageViewModel.Whole;
        private const double Other = SteelColumnPageViewModel.Other;

        private readonly HashSet<string> _customSizes = new HashSet<string>(StringComparer.Ordinal); // the lists where another size is being written
        private readonly Dictionary<string, object> _remembered = new Dictionary<string, object>(StringComparer.Ordinal); // what the frame had before it was taken away, by its place

        private SteelFrameContent Content => _frame.Content;

        /// <summary>The side the tab shows.</summary>
        private SteelFrameSide Side => Content.SideAt(_isRight);

        private IReadOnlyList<MezzanineBlock> BlocksOf()
        {
            ReadChoices();
            var blocks = (_tab switch
            {
                SteelFramePageTab.Frame => FrameBlocks(),
                SteelFramePageTab.Joints => JointBlocks(),
                SteelFramePageTab.Columns => ColumnBlocks(),
                SteelFramePageTab.Beam => BeamBlocks(),
                SteelFramePageTab.Bases => BaseBlocks(),
                _ => BomBlocks(),
            }).ToList();
            foreach (var box in blocks.SelectMany(block => block.Cells).OfType<SteelBeamMeasure>()) box.WasRead = RaiseDoor;
            return blocks;
        }

        private string ShapeOf(IEnumerable<MezzanineBlock> blocks) => SteelColumnPageViewModel.ShapeOf(blocks, readsAgain: _tab != SteelFramePageTab.Bom);

        // ------------------------------------------------------------------ the pieces the tabs share

        // To a sixteenth: what comes out of a sum of measures is not written to the last decimal.
        private static string Near(double value) => SteelBeamNumbers.Inches(Math.Round(value * 16) / 16);

        // A size of a list, or «Personalizado…», which brings a box for any other.
        private IEnumerable<MezzanineCell> Sizes(string key, string label, string name, IReadOnlyList<SteelBeamSize> sizes, Func<double> get, Action<double> set, double least, double most)
        {
            bool IsOther() => _customSizes.Contains(key) || SteelBeamSizes.Find(sizes, get()) == null;
            yield return MezzanineList.Of(name, sizes.Select(size => (size.Value, size.Label)).Append((Other, "Personalizado…")), () => new[] { IsOther() ? Other : SteelBeamSizes.Find(sizes, get()).Value }, value =>
            {
                if (value == Other) _customSizes.Add(key);
                else
                {
                    _customSizes.Remove(key);
                    set(value);
                }

                Refresh();
            }).With(label, IsOther() ? Half : Whole);
            if (IsOther()) yield return Measure("Medida", name + ", personalizado", get, set, least, most);
        }

        private IEnumerable<MezzanineCell> Thickness(string key, string name, Func<double> get, Action<double> set, string label = "Espesor") =>
            Sizes(key, label, name, SteelBeamSizes.Thicknesses, get, set, 0.01, SteelBeamRules.MostThickness);

        private IEnumerable<MezzanineCell> Diameter(string key, string name, Func<double> get, Action<double> set) => Sizes(key, "Diámetro", name, SteelBeamSizes.HoleDiameters, get, set, 0.0625, 12);

        private static MezzanineCell Check(string name, string text, Func<bool> get, Action<bool> set, double width = Whole) => new MezzanineCheck(name, text, () => new[] { get() }, set).With(string.Empty, width);

        private static MezzanineCell YesOrNo(string label, string name, string yes, string no, Func<bool> get, Action<bool> set, double width = Whole) =>
            MezzanineList.Of(name, new[] { (true, yes), (false, no) }, () => new[] { get() }, set).With(label, width);

        // What was taken away comes back as it was when it is asked for again.
        private T Again<T>(string key, bool has, T now, Func<T> fresh)
        {
            if (now != null) _remembered[key] = now;
            return !has ? default : _remembered.TryGetValue(key, out var before) ? (T)before : fresh();
        }

        private void Forget(string start)
        {
            _customSizes.RemoveWhere(key => key.StartsWith(start, StringComparison.Ordinal));
            foreach (var key in _remembered.Keys.Where(key => key.StartsWith(start, StringComparison.Ordinal)).ToList()) _remembered.Remove(key);
        }

        private const string OfJoints = "union/", OfBases = "base/";

        // The side the tab shows: column A or column B.
        private MezzanineCell Sides(string label, string what)
        {
            MezzanineButton Of(bool isRight, string text) => new MezzanineButton(what + (isRight ? " B" : " A"), text, () =>
            {
                if (_isRight == isRight) return;
                _isRight = isRight;
                Refresh();
                RaiseDoor(); // a box that could not be read went with its side
            }, isPressed: () => _isRight == isRight) { LeastWidth = 128 };
            return new MezzanineButtons(Of(false, "A, la izquierda"), Of(true, "B, la derecha")).With(label, Whole);
        }

        // One change of the two sides being the same: marked, the other side takes what this one has.
        private void SetSame(SameSides wanted, Func<SteelFrameContent, SteelFrameContent> copy)
        {
            var before = _frame;
            _same = wanted;
            ChangeContent(copy);
            if (Equals(before, _frame)) Refresh();
        }

        private void SetSameColumns(bool isSame) => SetSame(_same with { Columns = isSame, Bases = _same.Bases || (isSame && Content.Left.Base == null && Content.Right.Base == null) }, content => isSame ? content with { Right = WithColumnOf(content.Right, content.Left) } : content);

        private static SteelFrameSide WithColumnOf(SteelFrameSide side, SteelFrameSide other) =>
            side with { Column = other.Column, ColumnTemplateId = other.ColumnTemplateId, ColumnTemplateName = other.ColumnTemplateName, Top = other.Top };

        private void SetSameJoints(bool isSame) => SetSame(_same with { Joints = isSame }, content => isSame ? content with { Left = content.Left with { Joint = Side.Joint }, Right = content.Right with { Joint = Side.Joint } } : content);

        private void SetSameBases(bool isSame)
        {
            // The one of its own column, for the other column too.
            var shown = Side.Base ?? (_same.Columns ? null : BaseOf(Side));
            SetSame(_same with { Bases = isSame }, content => isSame ? content with { Left = content.Left with { Base = shown }, Right = content.Right with { Base = shown } } : content);
        }

        private void SetSameSides(bool isSame) => SetSame(isSame ? SameSides.All : default, content => isSame ? content with { Right = content.Left } : content);

        // ------------------------------------------------------------------ the columns and the beam to choose

        private StructuralSectionCatalog _choicesOf;
        private IReadOnlyList<(string Id, string Name)> _angles = Array.Empty<(string, string)>();
        private IReadOnlyList<(string Id, string Name)> _columnSections = Array.Empty<(string, string)>();
        private IReadOnlyList<(string Id, string Name)> _beamSections = Array.Empty<(string, string)>();
        private IReadOnlyList<SteelColumnTemplate> _columns; // the column templates of the drawing; null while they were not read
        private IReadOnlyList<SteelBeamTemplate> _beams; // and the beam ones

        private void ReadChoices()
        {
            if (ReferenceEquals(_choicesOf, _catalog)) return;
            _choicesOf = _catalog;
            IReadOnlyList<(string, string)> Of(Func<StructuralSectionDefinition, bool> takes, params StructuralSectionFamily[] families) =>
                StructuralSectionSearch.Choices(_catalog, families).Where(choice => _catalog.TryGetById(choice.Id.Value, out var section) && takes(section)).Select(choice => (choice.Id.Value, choice.Designation)).ToArray();
            _angles = Of(_ => true, StructuralSectionFamily.Angle);
            _columnSections = Of(SteelFrameRules.TakesColumn, StructuralSectionFamily.W, StructuralSectionFamily.S, StructuralSectionFamily.HssRectangular);
            _beamSections = Of(SteelFrameRules.TakesBeam, StructuralSectionFamily.W, StructuralSectionFamily.S);
        }

        private void TakePieces(IReadOnlyList<SteelColumnTemplate> columns, IReadOnlyList<SteelBeamTemplate> beams)
        {
            (_columns, _beams) = (columns, beams);
            Refresh();
        }

        private string NameOf(string sectionId) => sectionId != null && _catalog.TryGetById(sectionId, out var section) ? section.DisplayName : sectionId ?? string.Empty;

        private bool Takes(string sectionId, Func<StructuralSectionDefinition, bool> takes) => sectionId != null && _catalog.TryGetById(sectionId, out var section) && takes(section);

        private SteelColumnTemplate TemplateOf(SteelFrameSide side) => side.ColumnTemplateId == null ? null : _columns?.FirstOrDefault(template => SteelColumnTemplates.SameId(template.Id, side.ColumnTemplateId));

        private SteelBeamTemplate TemplateOfBeam() => Content.BeamTemplateId == null ? null : _beams?.FirstOrDefault(template => SteelBeamTemplates.SameId(template.Id, Content.BeamTemplateId));

        // The templates of the drawing, or «Un perfil del catálogo», which brings the list of its sections. The one the frame has and the drawing has not stays, and says it.
        private static List<(string, string)> OptionsOf(IEnumerable<(string Id, string Name)> templates, string ownId, string ownName, bool isRead)
        {
            var options = templates.Prepend((string.Empty, "Un perfil del catálogo")).ToList();
            if (ownId != null) options.Add((ownId, ownName + (isRead ? " (no está en el dibujo)" : string.Empty)));
            return options;
        }

        // Another column in a side, or in both: what was remembered of its joint and of its base was for the one before.
        private void ChangeColumn(bool isRight, SteelColumnContent column, SteelColumnTemplate template)
        {
            Forget(OfJoints);
            Forget(OfBases);
            Change(frame => SteelFrameEditing.With(frame, isRight, _same.Columns, side => SteelFrameEditing.WithColumn(side, column, template, _catalog)));
        }

        private IEnumerable<MezzanineCell> ColumnCells()
        {
            foreach (var isRight in _same.Columns ? new[] { false } : new[] { false, true })
            {
                var (letter, own) = (_same.Columns ? string.Empty : isRight ? " B" : " A", Content.SideAt(isRight));
                SteelFrameSide One() => Content.SideAt(isRight);
                var missing = own.ColumnTemplateId != null && TemplateOf(own) == null;
                yield return MezzanineList.Of("Columna" + letter + " del marco", OptionsOf((_columns ?? Array.Empty<SteelColumnTemplate>()).Where(template => Takes(template.Content.SectionId, SteelFrameRules.TakesColumn) || template == TemplateOf(own))
                        .Select(template => (template.Id, template.Name + " · " + NameOf(template.Content.SectionId))), missing ? own.ColumnTemplateId : null, own.ColumnTemplateName + " · " + NameOf(own.Column.SectionId), _columns != null),
                    () => new[] { TemplateOf(One())?.Id ?? One().ColumnTemplateId ?? string.Empty }, id =>
                    {
                        if (_columns?.FirstOrDefault(template => template.Id == id) is { } template) ChangeColumn(isRight, template.Content, template);
                        else if (id.Length == 0) ChangeColumn(isRight, SteelFrameEditing.ColumnOf(One().Column.SectionId, _catalog), null);
                    }).With("Columna" + letter, own.ColumnTemplateId == null ? Half : Whole);
                if (own.ColumnTemplateId == null)
                    yield return MezzanineList.Of("Perfil de la columna" + letter, Offered(_columnSections, own.Column.SectionId), () => new[] { One().Column.SectionId }, id => ChangeColumn(isRight, SteelFrameEditing.ColumnOf(id, _catalog), null)).With("Perfil", Half);
            }
        }

        // The template a side has changed since it was chosen; and the ones that cannot be the column of a frame.
        private IEnumerable<MezzanineBlock> ColumnNotes()
        {
            foreach (var isRight in _same.Columns ? new[] { false } : new[] { false, true })
                if (TemplateOf(Content.SideAt(isRight)) is { } newest && !newest.Content.Equals(Content.SideAt(isRight).Column))
                {
                    var letter = _same.Columns ? string.Empty : isRight ? " B" : " A";
                    yield return new MezzanineNote("La plantilla «" + newest.Name + "» cambió desde que se eligió: el marco sigue con la de antes.");
                    yield return new MezzanineFields(new MezzanineButtons(new MezzanineButton("Traer la plantilla de la columna" + letter + " como está ahora", "Traer la de ahora", () =>
                    {
                        if (TemplateOf(Content.SideAt(isRight)) is { } template) ChangeColumn(isRight, template.Content, template);
                    })).With(string.Empty, Whole));
                }

            if (_columns == null) yield return new MezzanineNote("Todavía no se leen las plantillas de columna del dibujo.");
            else if (_columns.Any(template => !Takes(template.Content.SectionId, SteelFrameRules.TakesColumn))) yield return new MezzanineNote("Las plantillas de canal o de ángulo no se ofrecen: en un marco va un IPR (W), un S o un HSS.");
        }

        private void ChangeBeam(SteelBeamContent beam, SteelBeamTemplate template)
        {
            Forget(OfJoints);
            ChangeContent(content => SteelFrameEditing.WithBeam(content, beam, template));
        }

        private IEnumerable<MezzanineBlock> BeamChoice()
        {
            var missing = Content.BeamTemplateId != null && TemplateOfBeam() == null;
            var cells = new List<MezzanineCell>
            {
                MezzanineList.Of("Viga del marco", OptionsOf((_beams ?? Array.Empty<SteelBeamTemplate>()).Where(template => Takes(template.Content.SectionId, SteelFrameRules.TakesBeam) || template == TemplateOfBeam())
                        .Select(template => (template.Id, template.Name + " · " + NameOf(template.Content.SectionId))), missing ? Content.BeamTemplateId : null, Content.BeamTemplateName + " · " + NameOf(Content.Beam.SectionId), _beams != null),
                    () => new[] { TemplateOfBeam()?.Id ?? Content.BeamTemplateId ?? string.Empty }, id =>
                    {
                        if (_beams?.FirstOrDefault(template => template.Id == id) is { } template) ChangeBeam(template.Content, template);
                        else if (id.Length == 0) ChangeBeam(SteelFrameEditing.BeamOf(Content.Beam.SectionId), null);
                    }).With("Viga", Content.BeamTemplateId == null ? Half : Whole),
            };
            if (Content.BeamTemplateId == null)
                cells.Add(MezzanineList.Of("Perfil de la viga", Offered(_beamSections, Content.Beam.SectionId), () => new[] { Content.Beam.SectionId }, id => ChangeBeam(SteelFrameEditing.BeamOf(id), null)).With("Perfil", Half));
            yield return new MezzanineFields(cells.ToArray());
            if (TemplateOfBeam() is { } newest && !newest.Content.Equals(Content.Beam))
            {
                yield return new MezzanineNote("La plantilla «" + newest.Name + "» cambió desde que se eligió: el marco sigue con la de antes.");
                yield return new MezzanineFields(new MezzanineButtons(new MezzanineButton("Traer la plantilla de la viga como está ahora", "Traer la de ahora", () =>
                {
                    if (TemplateOfBeam() is { } template) ChangeBeam(template.Content, template);
                })).With(string.Empty, Whole));
            }

            if (_beams == null) yield return new MezzanineNote("Todavía no se leen las plantillas de viga del dibujo.");
            else if (_beams.Any(template => !Takes(template.Content.SectionId, SteelFrameRules.TakesBeam))) yield return new MezzanineNote("Las plantillas de canal, de ángulo o de tubo no se ofrecen: la viga de un marco es un IPR (W) o un S.");
        }

        // ------------------------------------------------------------------ «Marco»

        private double SpanOf(SteelFrameSpanMode mode) => _parts == null ? _frame.Span : mode == SteelFrameSpanMode.Axes ? _parts.SpanOfAxes : _parts.SpanOfFaces;

        private double HeightOf(SteelFrameHeightMode mode) => _parts == null ? _frame.Height : mode == SteelFrameHeightMode.TopOfBeam ? _parts.Top : _parts.Clear;

        // Two measures of the same thing: the one that was given stays, and the other one comes out of it.
        private static IEnumerable<MezzanineCell> Pair(string label, string name, Func<double> get, Action<double> set, Func<bool> isGiven, double most)
        {
            yield return Measure(label, name, get, set, 1, most);
            yield return new MezzanineText(() => "= " + Math.Round(get() / 12, 2).ToString("0.##", CultureInfo.InvariantCulture) + " ft · " + (isGiven() ? "la que das" : "sale sola"), isSoft: true).With(string.Empty, Half);
        }

        private IEnumerable<MezzanineBlock> FrameBlocks()
        {
            var sides = new List<MezzanineCell> { Check("Los dos lados iguales", "Iguales: la misma columna, unión y base", () => _same.AreAll, SetSameSides) };
            sides.AddRange(ColumnCells());
            sides.AddRange(_same.Joints ? new[] { JointList(false, "Unión", "Unión de los dos lados") } : new[] { JointList(false, "Unión A", "Unión de la columna A"), JointList(true, "Unión B", "Unión de la columna B") });
            yield return Title("Los dos lados");
            yield return new MezzanineFields(sides.ToArray());
            foreach (var note in ColumnNotes()) yield return note;
            yield return new MezzanineNote(() => _same.AreAll ? "Quita la marca si una columna es distinta." : "A es la izquierda y B la derecha. Las bases están en su pestaña.");

            IEnumerable<MezzanineCell> Span(string label, string name, SteelFrameSpanMode mode) =>
                Pair(label, name, () => SpanOf(mode), span => Change(frame => frame with { SpanMode = mode, Span = span }), () => _frame.SpanMode == mode, SteelBeamRules.MostLength);
            yield return Title("El claro");
            yield return new MezzanineFields(Span("De eje a eje", "Claro de eje a eje", SteelFrameSpanMode.Axes).Concat(Span("Entre caras", "Claro entre caras", SteelFrameSpanMode.Faces)).ToArray());
            yield return new MezzanineNote("Escribe la que tengas. Es la que se respeta si cambias de columna.");

            IEnumerable<MezzanineCell> Tall(string label, string name, SteelFrameHeightMode mode) =>
                Pair(label, name, () => HeightOf(mode), height => Change(frame => frame with { HeightMode = mode, Height = height }), () => _frame.HeightMode == mode, SteelColumnRules.MostHeight);
            yield return Title("La altura");
            yield return new MezzanineFields(Tall("Arriba de la viga", "Altura de arriba de la viga", SteelFrameHeightMode.TopOfBeam).Concat(Tall("Libre, abajo", "Altura libre abajo", SteelFrameHeightMode.Clear)).ToArray());
            yield return new MezzanineNote(() => "Desde abajo de las placas base, como en «Columna»." + (_parts?.Under > 1e-6 ? " La libre ya cuenta lo que baja de la viga en la unión." : string.Empty)
                + (_parts?.CapsUnder > 1e-6 ? " Junto a la columna, la tapa baja " + Near(_parts.CapsUnder) + " más que la libre." : string.Empty));
            foreach (var block in TopBlocks()) yield return block;

            yield return Title("Las dos cuentas");
            foreach (var block in BeamSum()) yield return block;
            if (_parts != null && _same.AreAll)
                foreach (var block in ColumnSum(false, "Cada columna")) yield return block;
            else
                foreach (var block in ColumnSum(false, "La columna A").Concat(ColumnSum(true, "La columna B"))) yield return block;
        }

        // How the columns the beam comes to the side of end: one over which it goes ends under it.
        private IEnumerable<MezzanineBlock> TopBlocks()
        {
            var beside = new[] { false, true }.Where(isRight => !SteelFrameJoints.IsOver(Content.SideAt(isRight).Joint.Kind)).ToArray();
            if (beside.Length == 0) yield break;
            var cells = new List<MezzanineCell>();
            var notes = new List<string>();
            foreach (var isRight in _same.Columns ? beside.Take(1) : beside)
            {
                var of = _same.Columns && beside.Length == 2 ? "La columna" : "La columna " + (isRight ? "B" : "A");
                SteelFrameTop Top() => Content.SideAt(isRight).Top;
                void ChangeTop(Func<SteelFrameTop, SteelFrameTop> change) => Change(frame => SteelFrameEditing.With(frame, isRight, _same.Columns, side => side with { Top = change(side.Top) }));
                var name = char.ToLowerInvariant(of[0]) + of.Substring(1);
                cells.Add(YesOrNo(of, "Cómo termina " + name, "Sigue arriba de la viga", "Termina ahí, con una tapa", () => Top().GoesOn, goesOn =>
                {
                    var key = OfBases + "arriba" + isRight;
                    if (Top().Above is double had) _remembered[key] = had;
                    ChangeTop(top => goesOn ? top with { Above = _remembered.TryGetValue(key, out var before) ? (double)before : SteelFrameEditing.StartAbove } : new SteelFrameTop(null, top.CapThickness > 0 ? top.CapThickness : SteelFrameEditing.StartCap));
                }));
                var isExtended = (_same.Columns ? beside : new[] { isRight }).All(one => Content.SideAt(one).Joint.Kind == SteelFrameJointKind.FlangePlates);
                if (Top().GoesOn) cells.Add(Measure("Sigue", "Lo que sigue arriba " + name, () => Top().Above ?? 0, value => ChangeTop(top => top with { Above = value }), width: Whole));
                else if (!isExtended) cells.AddRange(Thickness("tapa" + isRight, "Espesor de la tapa de " + name, () => Top().CapThickness, value => ChangeTop(top => top with { CapThickness = value }), "Tapa"));
                else notes.Add("La placa de arriba de la unión se alarga y es también la tapa.");
                if (Top().GoesOn) notes.Add("La que sigue arriba lleva la tapa de su plantilla, si tiene.");
                else if (SteelFrameJoints.IsRigid(Content.SideAt(isRight).Joint.Kind) && _parts?.SideAt(isRight).Section.TakesStiffeners == true) notes.Add("La tapa trabaja también como el atiesador de arriba.");
            }

            yield return Title("Arriba de la viga");
            yield return new MezzanineFields(cells.ToArray());
            foreach (var note in notes.Distinct()) yield return new MezzanineNote(note);
        }

        // ------------------------------------------------------------------ the two sums

        // It reads the page again as any other cell, so a box beside it keeps the focus: only another number of lines makes another table.
        private MezzanineBlock Sum(string title, Func<SteelFrameSum> sum)
        {
            string Line(int at, Func<(string Text, double Value), string> of) => sum() is { } now && at < now.Lines.Count ? of(now.Lines[at]) : string.Empty;
            var rows = Enumerable.Range(0, sum()?.Lines.Count ?? 0).Select(at => new MezzanineTableRow(new MezzanineText(() => Line(at, line => line.Text)),
                new MezzanineText(() => Line(at, line => (line.Value < 0 ? "−" : string.Empty) + Near(Math.Abs(line.Value))), isNumber: true))).ToList();
            MezzanineTableRow Total(Func<SteelFrameSum, string> text, Func<SteelFrameSum, double> value) => new MezzanineTableRow(new MezzanineText(() => sum() is { } now ? text(now) : string.Empty, isStrong: true),
                new MezzanineText(() => sum() is { } now ? Near(value(now)) : string.Empty, isStrong: true, isNumber: true));
            rows.Add(Total(now => now.TotalText, now => now.Total));
            if (sum()?.IsCutShorter == true) rows.Add(Total(_ => "Su perfil se corta a", now => now.Cut));
            return new MezzanineTable(new[] { (title, 222.0), (string.Empty, 104) }, rows);
        }

        private IEnumerable<MezzanineBlock> BeamSum()
        {
            if (_parts != null) yield return Sum("La viga", () => _parts == null ? null : SteelFrameSums.BeamOf(_parts));
        }

        private IEnumerable<MezzanineBlock> ColumnSum(bool isRight, string title)
        {
            if (_parts == null) yield break;
            yield return Sum(title, () => _parts == null ? null : SteelFrameSums.ColumnOf(_parts, _parts.SideAt(isRight)));
            yield return new MezzanineNote(() => _parts == null ? string.Empty : SteelFrameSums.CutTextOf(_parts.SideAt(isRight)));
        }

        // ------------------------------------------------------------------ «Columnas»

        private IEnumerable<MezzanineBlock> ColumnBlocks()
        {
            yield return Title("Las dos columnas");
            yield return new MezzanineFields(ColumnCells().Prepend(Check("Las dos columnas iguales", "Iguales", () => _same.Columns, SetSameColumns)).ToArray());
            foreach (var note in ColumnNotes()) yield return note;
            yield return new MezzanineNote((_parts?.Sides.All(side => side.Section.IsTube) == true ? string.Empty : "Van con los patines hacia la viga. ") + "El alto sale de la pestaña «Marco».");
            yield return new MezzanineFields(Sides("Ver la columna", "Ver la columna"));
            yield return new MezzanineNote("El marco le pone a cada columna lo que pide su unión. La plantilla no cambia.");
            if (_parts == null) yield break;

            SteelFramePlacedSide Placed() => _parts?.SideAt(_isRight);
            yield return Title("La columna " + (_isRight ? "B" : "A"));
            yield return new MezzanineNote(() => Placed() is not { } side ? string.Empty : side.Section.Designation + ": peralte " + SteelBeamNumbers.Inches(side.Section.Depth) + ", ancho " + SteelBeamNumbers.Inches(side.Section.FlangeWidth)
                + ". Mide " + Near(side.Height) + " y el perfil se corta a " + Near(side.Parts.CutLength) + ".");
            yield return new MezzanineNote(() => Placed() is not { } side ? string.Empty : "Abajo: " + TextOfBase(side.Parts.Column.Content.Base, side.Parts.Column.Content.Gussets.Count > 0) + ".");
            yield return new MezzanineNote(() => Placed() is not { } side ? string.Empty : "Arriba: " + (side.IsCapExtended ? "su tapa es la misma placa de arriba de la unión"
                : side.Cap is not { } cap ? "el perfil termina así, sin tapa" : "tapa de " + SteelBeamBom.TextOf(cap.Thickness, cap.Width, cap.Depth) + (side.Joint.Over != null ? ", con los barrenos de la viga" : string.Empty)) + ".");
            yield return new MezzanineNote(() => Placed() is not { } side ? string.Empty : "Para la viga:\n" + Listed(SteelFrameSums.PiecesOf(_parts, side).OfColumn, "Nada."));
            yield return new MezzanineNote(() => HasErrors || _parts == null ? string.Empty : SteelFrameBom.Build(_parts).Components.Count == 2 ? "Las dos columnas son la misma pieza: la B es la A girada." : TwoColumnsText);
        }

        // Of two sides that say the same, one column is the mirror of the other: what is only in front of the beam is at the right of one and at the left of the other.
        private string TwoColumnsText => _frame.Content is { } content && Equals(content.Left with { ColumnTemplateId = null, ColumnTemplateName = null }, content.Right with { ColumnTemplateId = null, ColumnTemplateName = null })
            ? "Las dos columnas son piezas distintas: una es el espejo de la otra, porque lo que recibe a la viga va de un solo lado." : "Las dos columnas son piezas distintas.";

        private static string Listed(IReadOnlyList<string> pieces, string none) => pieces.Count == 0 ? none : string.Join("\n", pieces.Select(piece => "• " + char.ToUpperInvariant(piece[0]) + piece.Substring(1)));

        private static string TextOfBase(SteelColumnBasePlate plate, bool hasGussets)
        {
            if (plate == null) return "nada, la plantilla no lleva placa base";
            var anchors = plate.AnchorsAcross > 2 && plate.AnchorsDeep > 2 && plate.OnlyAround ? 2 * (plate.AnchorsAcross + plate.AnchorsDeep) - 4 : plate.AnchorsAcross * plate.AnchorsDeep;
            return "placa base de " + SteelBeamBom.TextOf(plate.Thickness, plate.Width, plate.Depth) + ", para " + anchors + (anchors == 1 ? " ancla de " : " anclas de ") + SteelBeamNumbers.Inches(plate.AnchorDiameter) + (hasGussets ? ", y cartabones" : string.Empty);
        }

        // ------------------------------------------------------------------ «Viga»

        private IEnumerable<MezzanineBlock> BeamBlocks()
        {
            yield return Title("La viga");
            foreach (var block in BeamChoice()) yield return block;
            yield return new MezzanineNote("De la plantilla toma su perfil, sus atiesadores y sus troqueles. El largo sale del claro, y lo de las puntas, de la pestaña «Uniones».");
            yield return Title("Medidas");
            yield return new MezzanineNote(() => _parts?.Beam.Section is not { } section ? string.Empty : section.Designation + ": peralte " + SteelBeamNumbers.Inches(section.Depth) + ", ancho " + SteelBeamNumbers.Inches(section.FlangeWidth)
                + ", alma " + SteelBeamNumbers.Inches(section.WebThickness) + ", patín " + SteelBeamNumbers.Inches(section.FlangeThickness) + ".");
            foreach (var block in BeamSum()) yield return block;
            yield return new MezzanineNote("Si cambias de viga, las medidas de la unión que no hayas escrito a mano se vuelven a proponer.");
        }

        // ------------------------------------------------------------------ «Bases»

        // The base its column has, or the one offered for its section; null when the catalog does not have it.
        private SteelFrameBase BaseOf(SteelFrameSide side) => SteelColumnSection.Of(side.Column, _catalog) == null ? null : SteelFrameEditing.BaseFor(side, _catalog);

        private IEnumerable<MezzanineBlock> BaseBlocks()
        {
            var hasTemplate = Side.ColumnTemplateId != null;
            var top = new List<MezzanineCell> { Sides("Base de la columna", "Base de la columna"), Check("Las dos bases iguales", "Las dos iguales", () => _same.Bases, SetSameBases) };
            if (hasTemplate)
                top.Add(YesOrNo("La base es", "De dónde sale la base", "Otra, solo para este marco", "La de la plantilla «" + (TemplateOf(Side)?.Name ?? Side.ColumnTemplateName) + "»", () => Side.Base != null, isOwn =>
                {
                    var own = Again(OfBases + "propia", isOwn, Side.Base, () => BaseOf(Side));
                    SetBase(own);
                }));
            yield return new MezzanineFields(top.ToArray());
            if (hasTemplate && Side.Base == null)
            {
                yield return Title("La de la plantilla");
                yield return new MezzanineNote(() => _parts?.SideAt(_isRight).Parts.Column.Content is not { } content ? string.Empty
                    : char.ToUpperInvariant(TextOfBase(content.Base, content.Gussets.Count > 0)[0]) + TextOfBase(content.Base, content.Gussets.Count > 0).Substring(1) + ". Se cambia en la plantilla, o aquí con «Otra», solo para este marco.");
                yield return new MezzanineNote(AboutBases);
                yield break;
            }

            var section = _parts?.SideAt(_isRight).Section;
            SteelFrameBase Now() => Side.Base ?? BaseOf(Side) ?? new SteelFrameBase(new SteelColumnBasePlate());
            SteelColumnBasePlate Plate() => Now().Plate;
            void ChangePlate(Func<SteelColumnBasePlate, SteelColumnBasePlate> change) => SetBase(Now() with { Plate = change(Plate()) });
            var plate = new List<MezzanineCell>
            {
                Measure("Ancho, hacia la viga", "Ancho de la placa base", () => Plate().Width, value => ChangePlate(one => one with { Width = value }), 0.5),
                Measure("Fondo", "Fondo de la placa base", () => Plate().Depth, value => ChangePlate(one => one with { Depth = value }), 0.5),
            };
            plate.AddRange(Thickness(OfBases + "placa", "Espesor de la placa base", () => Plate().Thickness, value => ChangePlate(one => one with { Thickness = value })));
            yield return Title("La placa");
            yield return new MezzanineFields(plate.ToArray());

            var anchors = new List<MezzanineCell>
            {
                MezzanineList.Of("Diámetro del ancla", SteelColumnAnchorSize.All.Select(size => (size.Diameter, SteelBeamNumbers.Inches(size.Diameter))), () => new[] { Plate().AnchorDiameter }, value => ChangePlate(one => one with { AnchorDiameter = value })).With("Ancla de", Whole),
            };
            if (section?.TakesStiffeners == true)
                anchors.Add(YesOrNo("Van", "Dónde van las anclas", "Entre los patines, junto al alma", "Afuera de los patines", () => SteelFrameEditing.AreAnchorsInside(Plate(), section), isInside => SetBase(SteelFrameEditing.WithAnchors(Now(), section, isInside))));
            anchors.Add(Measure("Orilla a los lados", "Orilla de las anclas a los lados", () => Plate().EdgeX, value => ChangePlate(one => one with { EdgeX = value })));
            anchors.Add(Measure("Orilla al frente y atrás", "Orilla de las anclas al frente y atrás", () => Plate().EdgeZ, value => ChangePlate(one => one with { EdgeZ = value })));
            anchors.Add(Check("Dibujar las anclas", "Dibujar las anclas", () => Plate().AnchorsDrawn, drawn => ChangePlate(one => one with { AnchorsDrawn = drawn })));
            yield return Title("Las anclas");
            yield return new MezzanineFields(anchors.ToArray());
            yield return new MezzanineNote(() => SteelColumnAnchorSize.Of(Plate().AnchorDiameter) is not { } size ? string.Empty
                : "Barreno de " + SteelBeamNumbers.Inches(Plate().HoleDiameter ?? size.Hole) + " y rondana de " + SteelBeamNumbers.Inches(size.Washer) + ", los de la tabla de AISC. Las anclas no se cuentan en el BOM.");

            void ChangeGusset(Func<SteelColumnGusset, SteelColumnGusset> change) => SetBase(Now() with { Gusset = Now().Gusset == null ? null : change(Now().Gusset) });
            var gussets = new List<MezzanineCell>
            {
                Check("Cartabones de la base", section?.IsTube == true ? "Cartabones hacia la viga y atrás" : "Cartabones en los patines", () => Now().Gusset != null,
                    has => SetBase(Now() with { Gusset = Again(OfBases + "cartabon", has, Now().Gusset, () => SteelFrameEditing.GussetFor(Side with { Base = Now() }, _catalog)) })),
            };
            if (Now().Gusset != null)
            {
                gussets.Add(Measure("A lo largo", "Cartabón de la base a lo largo", () => Now().Gusset?.Along ?? 0, value => ChangeGusset(one => one with { Along = value }), 0.25));
                gussets.Add(Measure("Alto", "Alto del cartabón de la base", () => Now().Gusset?.Tall ?? 0, value => ChangeGusset(one => one with { Tall = value }), 0.25));
                gussets.AddRange(Thickness(OfBases + "espesor", "Espesor del cartabón de la base", () => Now().Gusset?.Thickness ?? 0, value => ChangeGusset(one => one with { Thickness = value })));
            }

            yield return Title("Cartabones");
            yield return new MezzanineFields(gussets.ToArray());

            var under = new List<MezzanineCell>
            {
                Check("Grout debajo de la placa", "Grout debajo de la placa", () => Plate().Grout > 0, has =>
                {
                    // Without grout there is no hole for it: the two go, and come back, together.
                    var grout = Again(OfBases + "grout", has, Plate().Grout > 0 ? Tuple.Create(Plate().Grout, Plate().GroutHole) : null, () => Tuple.Create(SteelColumnEditing.StartGrout, (SteelColumnGroutHole)null));
                    ChangePlate(one => one with { Grout = grout?.Item1 ?? 0, GroutHole = grout?.Item2 });
                }),
            };
            if (Plate().Grout > 0) under.Add(Measure("Grueso del grout", "Grueso del grout", () => Plate().Grout, value => ChangePlate(one => one with { Grout = value }), SteelColumnRules.LeastGrout, 12, Whole));
            yield return Title("Abajo de la placa");
            yield return new MezzanineFields(under.ToArray());
            yield return new MezzanineNote(AboutBases);
        }

        private const string AboutBases = "Con las anclas afuera de los patines, y más si lleva cartabones, la base resiste volteo. Con las anclas junto al alma se comporta casi como una articulación. Cuál va, lo dice quien calcula.";

        private void SetBase(SteelFrameBase now) => Change(frame => SteelFrameEditing.With(frame, _isRight, _same.Bases, side => side with { Base = now }));

        // ------------------------------------------------------------------ «BOM»

        private IEnumerable<MezzanineBlock> BomBlocks()
        {
            if (HasErrors || _parts == null)
            {
                yield return new MezzanineNote(FixFirstText);
                yield break;
            }

            var components = SteelFrameBom.Build(_parts).Components;
            for (var at = 0; at < components.Count; at++)
            {
                var component = components[at];
                yield return Title((component.Category == SteelBeamBom.Beam ? "La viga" : component.Quantity == 2 ? "Las dos columnas, " + component.Quantity + " iguales" : "La columna " + (at == 0 ? "A" : "B")) + ": " + component.Description);
                yield return new MezzanineTable(new[] { ("Pieza", 620.0), ("Cantidad", 80), ("Largo de corte", 120) }, component.Pieces.Select(piece => new MezzanineTableRow(
                    new MezzanineText(piece.Length > 0 && piece.ProfileId.Length > 0 && (piece.Category == SteelColumnBom.Section || piece.Category == SteelBeamBom.Section) ? "Perfil " + piece.Description : piece.Description),
                    new MezzanineText(() => (piece.Quantity * component.Quantity).ToString(CultureInfo.InvariantCulture), isNumber: true),
                    new MezzanineText(() => piece.Length > 0 ? Near(piece.Length) : "—", isNumber: true))));
            }

            if (components.Count > 2) yield return new MezzanineNote(TwoColumnsText);
            yield return new MezzanineNote("Sin peso. No se cuentan las anclas, los tornillos, las calzas, la soldadura ni el grout. Lo que va soldado o atornillado a la columna para recibir a la viga se cuenta en la columna; los ángulos en el alma y la placa de apoyo, en la viga.");
        }
    }
}
