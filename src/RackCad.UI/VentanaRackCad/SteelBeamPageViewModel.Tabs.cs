using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using RackCad.Application.StructuralSections;
using RackCad.Application.Systems.SteelBeams;
using RackCad.Domain.Systems.SteelBeams;

namespace RackCad.UI.VentanaRackCad
{
    /// <summary>
    /// What each tab of the page has. A tab is made whole every time, which is cheap, and put only when its parts are others (<see cref="ShapeOf"/>): its cells read the beam of the page,
    /// so the ones that were there are right with only reading it again.
    /// </summary>
    public sealed partial class SteelBeamPageViewModel
    {
        private const double Half = 160;
        private const double Whole = 332;
        private const double Other = -1; // «Personalizado…»: no size is negative

        private readonly HashSet<string> _customSizes = new HashSet<string>(StringComparer.Ordinal); // the lists where another size is being written
        private readonly Dictionary<(bool IsRight, SteelBeamEndKind Kind), SteelBeamEnd> _rememberedEnds = new Dictionary<(bool, SteelBeamEndKind), SteelBeamEnd>(); // what an end had before it was another kind

        private StructuralSectionCatalog _choicesOf;
        private IReadOnlyList<(string Id, string Name)> _angles = Array.Empty<(string, string)>();
        private IReadOnlyList<(string Id, string Name)> _receivers = Array.Empty<(string, string)>();

        private SteelBeamContent Content => _beam.Content;

        private SteelBeamSection SectionNow => _parts?.Section;

        private IReadOnlyList<MezzanineBlock> BlocksOf()
        {
            var blocks = (_tab switch
            {
                SteelBeamTab.Beam => BeamBlocks(),
                SteelBeamTab.Ends => EndBlocks(),
                SteelBeamTab.Copes => CopeBlocks(),
                SteelBeamTab.Stiffeners => StiffenerBlocks(),
                SteelBeamTab.Gussets => GussetBlocks(),
                SteelBeamTab.Holes => GroupBlocks(),
                _ => BomBlocks(),
            }).ToList();
            foreach (var box in blocks.SelectMany(block => block.Cells).OfType<SteelBeamMeasure>()) box.WasRead = RaiseDoor;
            return blocks;
        }

        // What tells two sets of parts apart: their cells and what their lists offer, not the values in them. The BOM is only read, so its words count too.
        private static string ShapeOf(IEnumerable<MezzanineBlock> blocks)
        {
            static string Cell(MezzanineCell cell) => cell.GetType().Name + ":" + cell.Name + ":" + cell.Label + ":" + cell.Width.ToString(CultureInfo.InvariantCulture) + (cell switch
            {
                MezzanineList list => "[" + string.Join(";", list.Options.Select(option => option.Label)) + "]",
                MezzanineButtons buttons => "[" + string.Join(";", buttons.Buttons.Select(button => button.Name)) + "]",
                _ => string.Empty,
            });
            return string.Join("|", blocks.Select(block => block switch
            {
                MezzanineTitle title => "#" + title.Text,
                MezzanineTable table => "=" + string.Join("/", table.Rows.SelectMany(row => row.Cells).Select(cell => cell is MezzanineText text ? text.Text : Cell(cell))),
                _ => block.GetType().Name + string.Join(",", block.Cells.Select(Cell)),
            }));
        }

        // ------------------------------------------------------------------ the pieces the tabs share

        private static MezzanineCell Measure(string label, string name, Func<double> get, Action<double> set, double least = 0, double most = SteelBeamRules.MostMeasure, double width = Half) =>
            new SteelBeamMeasure(name, get, set, least, most).With(label + " (in)", width);

        private static MezzanineCell Count(string label, string name, Func<int> get, Action<int> set, int least = 1, int most = SteelBeamRules.MostCount, double width = Half) =>
            new SteelBeamMeasure(name, () => get(), value => set((int)value), least, most, isWhole: true).With(label, width);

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

        private IEnumerable<MezzanineCell> Thickness(string key, string name, Func<double> get, Action<double> set) =>
            Sizes(key, "Espesor", name, SteelBeamSizes.Thicknesses, get, set, 0.01, SteelBeamRules.MostThickness);

        private IEnumerable<MezzanineCell> Diameter(string key, string label, string name, Func<double> get, Action<double> set) =>
            Sizes(key, label, name, SteelBeamSizes.HoleDiameters, get, set, 0.0625, 12);

        // A measure that follows the section, or one of its own.
        private static IEnumerable<MezzanineCell> OrOwn(string label, string name, string follows, Func<double?> get, Action<double?> set, Func<double> now, double least = 0.0625, double most = SteelBeamRules.MostMeasure)
        {
            yield return MezzanineList.Of(name, new[] { (true, follows), (false, "Otra medida…") }, () => new[] { get() == null }, isAuto => set(isAuto ? null : now())).With(label, get() == null ? Whole : Half);
            if (get() != null) yield return Measure("Medida", name + ", medida", () => get() ?? now(), value => set(value), least, most);
        }

        private MezzanineButtons SideButtons()
        {
            MezzanineButton Side(bool isRight) => new MezzanineButton(SteelBeamRules.EndName(isRight), isRight ? "Derecho" : "Izquierdo", () =>
            {
                _isRight = isRight;
                Refresh();
            }, isPressed: () => _isRight == isRight);
            return new MezzanineButtons(Side(false), Side(true));
        }

        // Which end the tab shows, and whether both are the same.
        private MezzanineBlock WhichEnd() => new MezzanineFields(SideButtons().With("Extremo", Half),
            new MezzanineCheck("Los dos extremos iguales", "Los dos iguales", () => new[] { _endsTogether }, isSo =>
            {
                _endsTogether = isSo;
                if (isSo) ChangeContent(content => _isRight ? content with { Left = content.Right } : content with { Right = content.Left });
                Refresh();
            }).With(string.Empty, Half));

        private SteelBeamEnd EndNow => _isRight ? Content.Right : Content.Left;

        // A change of the end shown; the other one goes with it while both are the same.
        private void ChangeEnd(Func<SteelBeamEnd, SteelBeamEnd> change) => ChangeContent(content =>
        {
            var end = change(_isRight ? content.Right : content.Left);
            return content with { Left = _isRight && !_endsTogether ? content.Left : end, Right = _isRight || _endsTogether ? end : content.Right };
        });

        private void ChangePlate(Func<SteelBeamPlate, SteelBeamPlate> change) => ChangeEnd(end => end.Plate == null ? end : end with { Plate = change(end.Plate) });

        private void ChangeHoles(Func<SteelBeamHoles, SteelBeamHoles> change) => ChangePlate(plate => plate.Holes == null ? plate : plate with { Holes = change(plate.Holes) });

        private void ChangeAngles(Func<SteelBeamWebAngles, SteelBeamWebAngles> change) => ChangeEnd(end => end.Angles == null ? end : end with { Angles = change(end.Angles) });

        // The groups of a tab: which one is shown, one more and one less.
        private MezzanineBlock Groups(string what, string add, int count, Func<int, string> text, Func<int> get, Action<int> set, Action addOne, Action<int> remove)
        {
            void Show(int at)
            {
                set(at);
                Refresh();
            }

            var buttons = Enumerable.Range(0, count).Select(at => new MezzanineButton(what + " " + (at + 1), () => at < CountNow() ? text(at) : string.Empty, () => Show(at), isPressed: () => get() == at) { LeastWidth = Whole - 30 }).ToArray();
            var cells = new List<MezzanineCell>();
            if (count > 0) cells.Add(new MezzanineButtons(buttons) { IsColumn = true }.With(string.Empty, Whole));
            cells.Add(new MezzanineButtons(new[]
            {
                new MezzanineButton("Agregar: " + what.ToLowerInvariant(), add, () =>
                {
                    set(count);
                    addOne();
                }, () => count < SteelBeamRules.MostCount),
                new MezzanineButton("Quitar: " + what.ToLowerInvariant(), "Quitar", () => remove(get())),
            }.Take(count > 0 ? 2 : 1).ToArray()).With(string.Empty, Whole));
            return new MezzanineFields(cells.ToArray());

            int CountNow() => _tab switch { SteelBeamTab.Stiffeners => Content.Stiffeners.Count, SteelBeamTab.Gussets => Content.Gussets.Count, _ => Content.HoleGroups.Count };
        }

        private static IReadOnlyList<T> With<T>(IReadOnlyList<T> all, int at, Func<T, T> change) => all.Select((one, index) => index == at ? change(one) : one).ToArray();

        private static IReadOnlyList<T> Without<T>(IReadOnlyList<T> all, int at) => all.Where((_, index) => index != at).ToArray();

        // The lists of a group that went have nothing to remember.
        private void ForgetSizes(string start) => _customSizes.RemoveWhere(key => key.StartsWith(start, StringComparison.Ordinal));

        private static readonly (SteelBeamFrom, string)[] Froms = { (SteelBeamFrom.LeftEnd, "El extremo izquierdo"), (SteelBeamFrom.RightEnd, "El extremo derecho"), (SteelBeamFrom.Center, "El centro") };

        // How far from there; from the centre, to the left is less than zero.
        private MezzanineCell Place(string name, SteelBeamFrom from, Func<double> get, Action<double> set) =>
            Measure(from == SteelBeamFrom.Center ? "Corrido a la derecha" : "Distancia", name, get, set, from == SteelBeamFrom.Center ? -SteelBeamRules.MostLength : 0, SteelBeamRules.MostLength);

        private void ReadChoices()
        {
            if (ReferenceEquals(_choicesOf, _catalog)) return;
            _choicesOf = _catalog;
            IReadOnlyList<(string, string)> Of(params StructuralSectionFamily[] families) => StructuralSectionSearch.Choices(_catalog, families).Select(choice => (choice.Id.Value, choice.Designation)).ToArray();
            _angles = Of(StructuralSectionFamily.Angle);
            _receivers = Of(StructuralSectionFamily.W, StructuralSectionFamily.S);
        }

        // The options of the catalog, and the one the beam has when it is not among them.
        private static IEnumerable<(string, string)> Offered(IReadOnlyList<(string Id, string Name)> choices, string id) => id == null || choices.Any(choice => choice.Id == id) ? choices : choices.Append((id, id));

        // ------------------------------------------------------------------ «Viga»

        private IEnumerable<MezzanineBlock> BeamBlocks()
        {
            yield return new MezzanineTitle("Largo y posición", isMain: false);
            var positions = SteelBeamEditing.PositionsOf(SectionNow?.Definition);
            yield return new MezzanineFields(
                IsPiece ? new MezzanineText(() => SteelBeamNumbers.Inches(Math.Round(_beam.Length * 16) / 16) + ", lo da el marco").With("Largo, de punta a punta", Half)
                    : Measure("Largo, de cara a cara", "Largo de la viga", () => _beam.Length, length => Change(beam => beam with { Length = length }), SteelBeamRules.LeastLength, SteelBeamRules.MostLength),
                new MezzanineText(() => "= " + Math.Round(_beam.Length / 12, 2).ToString("0.##", CultureInfo.InvariantCulture) + " ft", isSoft: true).With(string.Empty, Half),
                MezzanineList.Of("Posición del perfil", positions.Select(position => ((position.Rotation, position.Mirrored), position.Label)), () => new[] { (Content.Rotation, Content.Mirrored) },
                    position => ChangeContent(content => content with { Rotation = position.Item1, Mirrored = position.Item2 })).With("Posición del perfil", Whole));
            yield return new MezzanineNote(() => _parts == null ? string.Empty : "El perfil se corta a " + SteelBeamNumbers.Inches(Math.Round(_parts.CutLength, 4)) + ".");
            yield return new MezzanineTitle("Lo que lleva", isMain: false);
            foreach (var isRight in new[] { false, true }) yield return new MezzanineNote(() => SteelBeamRules.EndName(isRight) + ": " + EndText(isRight) + ".");
            yield return new MezzanineNote(() => string.Join(" ", new[]
            {
                Said(_parts?.Stiffeners.Count ?? 0, "atiesador", "atiesadores"), Said(_parts?.Gussets.Count ?? 0, "cartabón", "cartabones"),
                Said(_parts?.GroupHoles.Select(hole => (hole.Group, hole.IsInWeb, hole.IsTop, hole.X, hole.Across)).Distinct().Count() ?? 0, "troquel", "troqueles"),
            }.Where(text => text.Length > 0)) is { Length: > 0 } text ? text : "Sin atiesadores, cartabones ni troqueles.");
        }

        private static string Said(int count, string one, string many) => count == 0 ? string.Empty : count.ToString(CultureInfo.InvariantCulture) + " " + (count == 1 ? one : many) + ".";

        /// <summary>What an end has, in one line.</summary>
        internal string EndText(bool isRight)
        {
            var end = isRight ? Content.Right : Content.Left;
            var has = end.Kind switch
            {
                SteelBeamEndKind.EndPlate when end.Plate != null => "placa de extremo de " + SteelBeamBom.TextOf(end.Plate),
                SteelBeamEndKind.BearingPlate when end.Plate != null => "placa de apoyo de " + SteelBeamBom.TextOf(end.Plate),
                SteelBeamEndKind.WebAngles when end.Angles != null => (end.Angles.AtBothSides ? "2 ángulos " : "1 ángulo ") + (_parts?.NameOf(end.Angles.SectionId) ?? end.Angles.SectionId) + " × " + SteelBeamNumbers.Inches(end.Angles.Height),
                _ => "nada, va a un ángulo de asiento",
            };
            var copes = new[] { (end.TopCope, "arriba"), (end.BottomCope, "abajo") }.Where(one => one.Item1 != null).Select(one => one.Item2).ToArray();
            return has + (copes.Length == 0 ? string.Empty : "; despatinado " + string.Join(" y ", copes));
        }

        // ------------------------------------------------------------------ «Extremos»

        private void ChangeKind(SteelBeamEndKind kind)
        {
            var section = SectionNow;
            foreach (var isRight in _endsTogether ? new[] { false, true } : new[] { _isRight }) _rememberedEnds[(isRight, EndNow.Kind)] = EndNow;
            var before = _rememberedEnds.TryGetValue((_isRight, kind), out var had) ? had : null;
            ChangeEnd(end => end with
            {
                Kind = kind,
                Plate = kind is SteelBeamEndKind.EndPlate or SteelBeamEndKind.BearingPlate ? before?.Plate ?? SteelBeamEditing.PlateFor(kind, section) : null,
                Angles = kind == SteelBeamEndKind.WebAngles ? before?.Angles ?? SteelBeamEditing.AnglesFor(section) : null,
            });
        }

        private IEnumerable<MezzanineBlock> EndBlocks()
        {
            var kind = EndNow.Kind;
            var takesAngles = SectionNow?.TakesCopes == true;
            yield return WhichEnd();
            var kinds = new List<(SteelBeamEndKind, string)> { (SteelBeamEndKind.EndPlate, "Placa de extremo"), (SteelBeamEndKind.BearingPlate, "Placa de apoyo") };
            if (takesAngles || kind == SteelBeamEndKind.WebAngles) kinds.Add((SteelBeamEndKind.WebAngles, "Ángulos en el alma"));
            kinds.Add((SteelBeamEndKind.None, "Nada: va a un ángulo de asiento"));
            yield return new MezzanineFields(MezzanineList.Of("Lo que lleva el extremo", kinds, () => new[] { EndNow.Kind }, ChangeKind).With("Lleva", Whole));
            yield return new MezzanineNote(kind switch
            {
                SteelBeamEndKind.EndPlate => "Al alma de otra viga o a una columna por un lado: va soldada a la punta de la viga.",
                SteelBeamEndKind.BearingPlate => "Abajo de la punta, para apoyar la viga sobre una columna.",
                SteelBeamEndKind.WebAngles => "Van en el alma y salen del taller puestos en la viga. En obra se atornillan a la columna o al alma de la otra viga.",
                _ => "Este extremo no lleva nada de la viga. El ángulo de asiento es de la pieza donde se apoya, y no se cuenta aquí.",
            });
            if (!takesAngles && kind != SteelBeamEndKind.WebAngles) yield return new MezzanineNote("Los ángulos en el alma son para un IPR, un S o un canal con el alma vertical.");
            if (EndNow.Plate != null) foreach (var block in PlateBlocks(kind == SteelBeamEndKind.EndPlate)) yield return block;
            if (EndNow.Angles != null) foreach (var block in AngleBlocks()) yield return block;
        }

        private IEnumerable<MezzanineBlock> PlateBlocks(bool isEnd)
        {
            var key = "placa" + (_isRight ? "D" : "I");
            SteelBeamPlate Plate() => EndNow.Plate ?? new SteelBeamPlate();
            SteelBeamHoles Holes() => Plate().Holes ?? new SteelBeamHoles(0, 0, 0, 0, 0);
            var fields = new List<MezzanineCell>
            {
                Measure("Ancho", "Ancho de la placa", () => Plate().Width, value => ChangePlate(plate => plate with { Width = value }), 0.5),
                Measure(isEnd ? "Alto" : "Largo, a lo largo", isEnd ? "Alto de la placa" : "Largo de la placa", () => Plate().Height, value => ChangePlate(plate => plate with { Height = value }), 0.5),
            };
            fields.AddRange(Thickness(key, "Espesor de la placa", () => Plate().Thickness, value => ChangePlate(plate => plate with { Thickness = value })));
            if (isEnd)
            {
                fields.Add(MezzanineList.Of("Altura de la placa", new[] { (SteelBeamPlateHeight.Centered, "Centrada en el peralte"), (SteelBeamPlateHeight.BelowTop, "Baja desde arriba de la viga"), (SteelBeamPlateHeight.AboveTop, "Sube sobre la viga") },
                    () => new[] { Plate().HeightMode }, mode => ChangePlate(plate =>
                    {
                        // It stays where it is, as far as the other way of measuring it can say.
                        var down = plate.HeightMode == SteelBeamPlateHeight.Centered ? ((SectionNow?.Height ?? plate.Height) - plate.Height) / 2 : plate.HeightMode == SteelBeamPlateHeight.BelowTop ? plate.HeightOffset : -plate.HeightOffset;
                        return plate with { HeightMode = mode, HeightOffset = mode == SteelBeamPlateHeight.Centered ? 0 : Math.Round(Math.Max(0, mode == SteelBeamPlateHeight.BelowTop ? down : -down), 4) };
                    })).With("Altura", Plate().HeightMode == SteelBeamPlateHeight.Centered ? Whole : Half));
                if (Plate().HeightMode != SteelBeamPlateHeight.Centered)
                    fields.Add(Measure(Plate().HeightMode == SteelBeamPlateHeight.BelowTop ? "Baja" : "Sube", "Cuánto " + (Plate().HeightMode == SteelBeamPlateHeight.BelowTop ? "baja" : "sube") + " la placa", () => Plate().HeightOffset,
                        value => ChangePlate(plate => plate with { HeightOffset = value })));
            }
            else fields.Add(Measure("Desde el extremo", "Placa desde el extremo", () => Plate().FromEnd, value => ChangePlate(plate => plate with { FromEnd = value }), width: Whole));

            fields.Add(MezzanineList.Of("Corrida de la placa", new[] { (SteelBeamShift.Centered, "Centrada en la viga"), (SteelBeamShift.Front, "Corrida al frente"), (SteelBeamShift.Back, "Corrida atrás") }, () => new[] { Plate().Shift },
                shift => ChangePlate(plate => plate with { Shift = shift, ShiftOffset = shift == SteelBeamShift.Centered ? 0 : plate.ShiftOffset })).With("A lo ancho", Plate().Shift == SteelBeamShift.Centered ? Whole : Half));
            if (Plate().Shift != SteelBeamShift.Centered) fields.Add(Measure("Corrida", "Cuánto se corre la placa", () => Plate().ShiftOffset, value => ChangePlate(plate => plate with { ShiftOffset = value })));
            yield return new MezzanineTitle("La placa", isMain: false);
            yield return new MezzanineFields(fields.ToArray());

            yield return new MezzanineTitle("Los barrenos", isMain: false);
            var holes = new List<MezzanineCell>
            {
                new MezzanineCheck("La placa lleva barrenos", "Lleva barrenos", () => new[] { Plate().Holes != null }, has => ChangePlate(plate => plate with
                {
                    Holes = !has ? null : SteelBeamEditing.PlateFor(EndNow.Kind, SectionNow)?.Holes,
                })).With(string.Empty, Whole),
            };
            if (Plate().Holes != null)
            {
                holes.AddRange(Diameter(key + "-barreno", "Diámetro", "Diámetro de los barrenos", () => Holes().Diameter, value => ChangeHoles(one => one with { Diameter = value })));
                holes.Add(Count(isEnd ? "Filas" : "Filas, a lo largo", "Filas de barrenos", () => Holes().Rows, value => ChangeHoles(one => one with { Rows = value })));
                holes.Add(Count(isEnd ? "Columnas" : "Columnas, a lo ancho", "Columnas de barrenos", () => Holes().Columns, value => ChangeHoles(one => one with { Columns = value })));
                holes.Add(Measure("Paso entre filas", "Paso entre filas", () => Holes().Pitch, value => ChangeHoles(one => one with { Pitch = value }), Holes().Rows > 1 ? 0.0625 : 0));
                holes.Add(Measure("Gramil entre columnas", "Gramil entre columnas", () => Holes().Gage, value => ChangeHoles(one => one with { Gage = value }), Holes().Columns > 1 ? 0.0625 : 0));
                holes.Add(MezzanineList.Of("Dónde van las filas", new[] { (true, "Centradas en la placa"), (false, isEnd ? "Desde la orilla de arriba" : "Desde la orilla del extremo") }, () => new[] { Holes().FirstRow == null },
                    isCentered => ChangeHoles(one => one with { FirstRow = isCentered ? null : Math.Max(0, Math.Round(Plate().Height / 2 - (one.Rows - 1) / 2.0 * one.Pitch, 4)) })).With("Las filas van", Holes().FirstRow == null ? Whole : Half));
                if (Holes().FirstRow != null) holes.Add(Measure("La primera a", "La primera fila a", () => Holes().FirstRow ?? 0, value => ChangeHoles(one => one with { FirstRow = value })));
                if (isEnd)
                {
                    holes.Add(new MezzanineCheck("Una fila más abajo", "Una fila más, abajo", () => new[] { Holes().LowerRow != null }, has => ChangeHoles(one => one with { LowerRow = has ? 1.5 : null })).With(string.Empty, Holes().LowerRow == null ? Whole : Half));
                    if (Holes().LowerRow != null) holes.Add(Measure("De la orilla de abajo", "La fila de abajo a", () => Holes().LowerRow ?? 0, value => ChangeHoles(one => one with { LowerRow = value })));
                }
            }

            yield return new MezzanineFields(holes.ToArray());
            yield return new MezzanineNote(() => EndNow.Plate?.Holes is not { } now ? string.Empty : now.Count + (now.Count == 1 ? " barreno en la placa." : " barrenos en la placa."));
        }

        private IEnumerable<MezzanineBlock> AngleBlocks()
        {
            ReadChoices();
            var key = "angulo" + (_isRight ? "D" : "I");
            SteelBeamWebAngles Angles() => EndNow.Angles ?? new SteelBeamWebAngles();
            var fields = new List<MezzanineCell>
            {
                MezzanineList.Of("Cuántos ángulos", new[] { (true, "Dos, uno de cada lado"), (false, "Uno, al frente") }, () => new[] { Angles().AtBothSides }, both => ChangeAngles(one => one with { AtBothSides = both })).With("Cuántos", Half),
                MezzanineList.Of("Ángulo de conexión", Offered(_angles, Angles().SectionId), () => new[] { Angles().SectionId }, id => ChangeAngles(one => one with { SectionId = id })).With("Ángulo", Half),
            };
            if (_parts?.LegsOf(Angles().SectionId) is { } legs && legs.Long > legs.Short + 1e-6)
                fields.Add(MezzanineList.Of("Ala que va en el alma", new[] { (true, "El ala larga"), (false, "El ala corta") }, () => new[] { Angles().LongLegOnWeb }, isLong => ChangeAngles(one => one with { LongLegOnWeb = isLong })).With("En el alma va", Whole));
            fields.Add(Measure("Alto", "Alto del ángulo", () => Angles().Height, value => ChangeAngles(one => one with { Height = value }), 0.5));
            fields.Add(Measure("Holgura", "Holgura de la viga", () => Angles().Setback, value => ChangeAngles(one => one with { Setback = value }), 0, 6));
            fields.AddRange(OrOwn("Altura", "Altura de los ángulos", "Centrados en el peralte", () => Angles().Top, value => ChangeAngles(one => one with { Top = value }),
                () => Math.Max(0, Math.Round(((SectionNow?.Height ?? Angles().Height) - Angles().Height) / 2, 4)), 0).Select((cell, at) => at == 0 ? cell : cell.With("Desde arriba (in)")));
            yield return new MezzanineTitle("Los ángulos", isMain: false);
            yield return new MezzanineFields(fields.ToArray());
            yield return new MezzanineNote("La holgura es lo que la viga se queda corta de la cara de la otra pieza.");

            yield return new MezzanineTitle("Los barrenos", isMain: false);
            var holes = new List<MezzanineCell>
            {
                MezzanineList.Of("Cómo van al alma", new[] { (true, "Atornillados"), (false, "Soldados en taller") }, () => new[] { Angles().IsBolted }, isBolted => ChangeAngles(one => one with { IsBolted = isBolted })).With("Al alma van", Whole),
            };
            holes.AddRange(Diameter(key, "Diámetro", "Diámetro de los barrenos del ángulo", () => Angles().HoleDiameter, value => ChangeAngles(one => one with { HoleDiameter = value })));
            holes.Add(Count("Filas", "Filas de barrenos del ángulo", () => Angles().Rows, value => ChangeAngles(one => one with { Rows = value })));
            holes.Add(Measure("Paso entre filas", "Paso entre filas del ángulo", () => Angles().Pitch, value => ChangeAngles(one => one with { Pitch = value }), Angles().Rows > 1 ? 0.0625 : 0));
            holes.Add(Measure("Orilla de arriba", "Orilla de arriba del ángulo", () => Angles().FirstRow, value => ChangeAngles(one => one with { FirstRow = value }), 0.0625));
            holes.Add(Measure("Gramil, otra pieza", "Gramil en la otra pieza", () => Angles().OtherGage, value => ChangeAngles(one => one with { OtherGage = value }), 0.0625, 24));
            if (Angles().IsBolted) holes.Add(Measure("Gramil, en el alma", "Gramil en el alma", () => Angles().WebGage, value => ChangeAngles(one => one with { WebGage = value }), 0.0625, 24));
            yield return new MezzanineFields(holes.ToArray());
            yield return new MezzanineNote("El gramil se mide desde el lomo del ángulo.");
        }

        // ------------------------------------------------------------------ «Despatinado»

        private IEnumerable<MezzanineBlock> CopeBlocks()
        {
            ReadChoices();
            var hasCopes = (EndNow.TopCope ?? EndNow.BottomCope) != null;
            yield return WhichEnd();
            if (SectionNow?.TakesCopes != true && !hasCopes)
            {
                yield return new MezzanineNote(() => SectionNow?.TakesStiffeners == true ? "El despatinado es para una viga con el alma vertical."
                    : "Un " + (SectionNow == null ? "perfil así" : SteelBeamRules.FamilyName(SectionNow.Definition.Family)) + " no se despatina: no tiene patines que recortar. Elige un IPR (W), un S o un canal.");
                yield break;
            }

            foreach (var isTop in new[] { true, false })
            {
                var where = isTop ? "arriba" : "abajo";
                SteelBeamCope Cope() => isTop ? EndNow.TopCope : EndNow.BottomCope;
                void ChangeCope(SteelBeamCope cope) => ChangeEnd(end => isTop ? end with { TopCope = cope } : end with { BottomCope = cope });
                var fields = new List<MezzanineCell>
                {
                    new MezzanineCheck("Quitar el patín de " + where, "Quitar el patín de " + where, () => new[] { Cope() != null }, has => ChangeCope(has ? SteelBeamEditing.NewCope(SectionNow) : null)).With(string.Empty, Whole),
                };
                if (Cope() != null)
                {
                    fields.Add(Measure("Largo, desde la punta", "Largo del recorte de " + where, () => Cope()?.Length ?? 0, value => ChangeCope(Cope() with { Length = value }), 0.0625));
                    fields.Add(Measure("Alto, desde la orilla", "Alto del recorte de " + where, () => Cope()?.Depth ?? 0, value => ChangeCope(Cope() with { Depth = value }), 0.0625));
                }

                yield return new MezzanineFields(fields.ToArray());
            }

            yield return new MezzanineFields(Measure("Radio de la esquina, en toda la viga", "Radio de la esquina", () => Content.CopeRadius, value => ChangeContent(content => content with { CopeRadius = value }), 0, 12, Whole));
            yield return new MezzanineTitle("Sacarlo de la otra viga", isMain: false);
            yield return new MezzanineFields(
                MezzanineList.Of("Viga que la recibe", Offered(_receivers, EndNow.ReceivingSectionId).Prepend((string.Empty, "Ninguna")), () => new[] { EndNow.ReceivingSectionId ?? string.Empty },
                    id => ChangeEnd(end => end with { ReceivingSectionId = id.Length == 0 ? null : id })).With("Viga que la recibe", Half),
                new MezzanineButtons(new MezzanineButton("Calcular el recorte", "Calcular el recorte", () => ChangeEnd(end => SteelBeamEditing.CopedFor(end, SectionNow, _parts?.ReceiverAt(_isRight))),
                    () => _parts?.ReceiverAt(_isRight) != null)).With(string.Empty, Half));
            yield return new MezzanineNote("Con las dos vigas al mismo nivel arriba: libra el patín de la otra con 1/2\" de holgura y acomoda la placa de extremo o los ángulos si hace falta.");
        }

        // ------------------------------------------------------------------ «Atiesadores»

        private IEnumerable<MezzanineBlock> StiffenerBlocks()
        {
            var count = Content.Stiffeners.Count;
            if (SectionNow?.TakesStiffeners != true && count == 0)
            {
                yield return new MezzanineNote(() => "Un " + (SectionNow == null ? "perfil así" : SteelBeamRules.FamilyName(SectionNow.Definition.Family)) + " no lleva atiesadores: no tiene alma y patines donde ponerlos. Elige un IPR (W), un S o un canal.");
                yield break;
            }

            SteelBeamStiffener One() => _stiffener < Content.Stiffeners.Count ? Content.Stiffeners[_stiffener] : SteelBeamEditing.NewStiffener;
            void ChangeOne(Func<SteelBeamStiffener, SteelBeamStiffener> change) => ChangeContent(content => content with { Stiffeners = With(content.Stiffeners, _stiffener, change) });
            if (count == 0) yield return new MezzanineNote("Esta viga no lleva atiesadores.");
            yield return Groups("Atiesadores", "Agregar atiesadores", count, TextOfStiffeners, () => _stiffener, at => _stiffener = at,
                () => ChangeContent(content => content with { Stiffeners = content.Stiffeners.Append(SteelBeamEditing.NewStiffener).ToArray() }), at =>
                {
                    ForgetSizes("atiesador");
                    ChangeContent(content => content with { Stiffeners = Without(content.Stiffeners, at) });
                });
            if (count == 0) yield break;

            var isLying = SectionNow?.IsUpright == false;
            var where = new List<MezzanineCell>
            {
                MezzanineList.Of("Desde dónde se miden los atiesadores", Froms, () => new[] { One().From }, from => ChangeOne(one => one with { From = from, At = from == SteelBeamFrom.Center ? 0 : one.From == SteelBeamFrom.Center ? 12 : one.At })).With("Se miden desde", Half), // at zero they would be out of the beam
                Place("Distancia de los atiesadores", One().From, () => One().At, value => ChangeOne(one => one with { At = value })),
                Count("Cuántos lugares", "Lugares de los atiesadores", () => One().Count, value => ChangeOne(one => one with { Count = value })),
            };
            if (One().Count > 1) where.Add(Measure("Cada", "Separación de los atiesadores", () => One().Spacing, value => ChangeOne(one => one with { Spacing = value }), 0.0625, SteelBeamRules.MostLength));
            if (SectionNow?.Definition.Family != StructuralSectionFamily.Channel)
                where.Add(MezzanineList.Of("Lados del alma", new[] { (SteelBeamStiffenerSides.Both, "Los dos"), (SteelBeamStiffenerSides.Front, isLying ? "Uno, arriba" : "Uno, al frente"), (SteelBeamStiffenerSides.Back, isLying ? "Uno, abajo" : "Uno, atrás") }, () => new[] { One().Sides },
                    sides => ChangeOne(one => one with { Sides = sides })).With("Lados del alma", Whole));
            yield return new MezzanineTitle("Dónde", isMain: false);
            yield return new MezzanineFields(where.ToArray());

            var plate = Thickness("atiesador" + _stiffener, "Espesor del atiesador", () => One().Thickness, value => ChangeOne(one => one with { Thickness = value })).ToList();
            plate.AddRange(OrOwn("Ancho", "Ancho del atiesador", "Hasta la orilla del patín", () => One().Width, value => ChangeOne(one => one with { Width = value }), () => _parts?.WidthOf(One()) ?? 3));
            plate.AddRange(OrOwn("Alto", "Alto del atiesador", "De patín a patín", () => One().Height, value => ChangeOne(one => one with { Height = value }), () => _parts?.HeightOf(One()) ?? 6));
            if (One().Height != null)
                plate.Add(MezzanineList.Of("Patín del atiesador", new[] { (SteelBeamFlange.Top, Flange(true)), (SteelBeamFlange.Bottom, Flange(false)) }, () => new[] { One().Against }, against => ChangeOne(one => one with { Against = against })).With("Pegado a", Half));
            plate.Add(Measure("Chaflán, junto al alma", "Chaflán del atiesador", () => One().Clip, value => ChangeOne(one => one with { Clip = value }), 0, 12, One().Height == null ? Whole : Half));
            yield return new MezzanineTitle("La placa", isMain: false);
            yield return new MezzanineFields(plate.ToArray());
        }

        private string TextOfStiffeners(int at)
        {
            var one = Content.Stiffeners[at];
            return (_parts?.Stiffeners.Count(placed => placed.Group == at) ?? 0) + " de " + (_parts == null ? SteelBeamSizes.ThicknessText(one.Thickness) : SteelBeamBom.TextOf(one.Thickness, _parts.WidthOf(one), _parts.HeightOf(one)));
        }

        // ------------------------------------------------------------------ «Cartabones»

        private IEnumerable<MezzanineBlock> GussetBlocks()
        {
            var count = Content.Gussets.Count;
            SteelBeamGusset One() => _gusset < Content.Gussets.Count ? Content.Gussets[_gusset] : SteelBeamEditing.NewGusset;
            void ChangeOne(Func<SteelBeamGusset, SteelBeamGusset> change) => ChangeContent(content => content with { Gussets = With(content.Gussets, _gusset, change) });
            if (count == 0) yield return new MezzanineNote("Esta viga no lleva cartabones.");
            yield return Groups("Cartabones", "Agregar cartabones", count, at => (_parts?.Gussets.Count(placed => placed.Group == at) ?? 0) + " de " + SteelBeamBom.TextOf(Content.Gussets[at].Thickness, Content.Gussets[at].Along, Content.Gussets[at].Tall)
                    + (Content.Gussets[at].Plate == null ? string.Empty : ", con placa"), () => _gusset, at => _gusset = at,
                () => ChangeContent(content => content with { Gussets = content.Gussets.Append(SteelBeamEditing.NewGusset with { Ends = _isRight ? SteelBeamGussetEnds.Right : SteelBeamGussetEnds.Left }).ToArray() }), at =>
                {
                    ForgetSizes("cartabon");
                    ChangeContent(content => content with { Gussets = Without(content.Gussets, at) });
                });
            if (count == 0) yield break;

            var where = new List<MezzanineCell>
            {
                MezzanineList.Of("Extremo de los cartabones", new[] { (SteelBeamGussetEnds.Left, "Izquierdo"), (SteelBeamGussetEnds.Right, "Derecho"), (SteelBeamGussetEnds.Both, "Los dos") }, () => new[] { One().Ends }, ends => ChangeOne(one => one with { Ends = ends })).With("Extremo", Half),
                MezzanineList.Of("Lugar de los cartabones", new[] { (SteelBeamGussetPlace.Below, "Abajo de la viga"), (SteelBeamGussetPlace.Above, "Arriba de la viga"), (SteelBeamGussetPlace.Both, "Arriba y abajo") }, () => new[] { One().Place },
                    place => ChangeOne(one => one with { Place = place })).With("Lugar", Half),
                Count("Cuántos a lo ancho", "Cartabones a lo ancho", () => One().Count, value => ChangeOne(one => one with { Count = value })),
            };
            if (One().Count > 1) where.Add(Measure("Separados", "Separación de los cartabones", () => One().Spacing, value => ChangeOne(one => one with { Spacing = value }), 0.0625));
            yield return new MezzanineTitle("Dónde", isMain: false);
            yield return new MezzanineFields(where.ToArray());

            var body = Thickness("cartabon" + _gusset, "Espesor del cartabón", () => One().Thickness, value => ChangeOne(one => one with { Thickness = value })).ToList();
            body.Add(Measure("A lo largo", "Cartabón a lo largo", () => One().Along, value => ChangeOne(one => one with { Along = value }), 0.25));
            body.Add(Measure("Alto", "Alto del cartabón", () => One().Tall, value => ChangeOne(one => one with { Tall = value }), 0.25));
            yield return new MezzanineTitle("El cartabón", isMain: false);
            yield return new MezzanineFields(body.ToArray());

            yield return new MezzanineTitle("La placa del cartabón", isMain: false);
            var plate = new List<MezzanineCell>
            {
                new MezzanineCheck("Cerrar el cartabón con una placa", "Cerrarlo con una placa por el lado inclinado", () => new[] { One().Plate != null }, has => ChangeOne(one => one with { Plate = has ? SteelBeamEditing.NewGussetPlate : null })).With(string.Empty, Whole),
            };
            if (One().Plate != null)
            {
                void ChangePlateOf(Func<SteelBeamGussetPlate, SteelBeamGussetPlate> change) => ChangeOne(one => one.Plate == null ? one : one with { Plate = change(one.Plate) });
                plate.AddRange(Thickness("cartabon" + _gusset + "-placa", "Espesor de la placa del cartabón", () => One().Plate?.Thickness ?? 0.5, value => ChangePlateOf(one => one with { Thickness = value })));
                plate.AddRange(OrOwn("Ancho", "Ancho de la placa del cartabón", "Igual que el patín", () => One().Plate?.Width, value => ChangePlateOf(one => one with { Width = value }), () => Math.Round(SectionNow?.Width ?? 6, 4)));
            }

            yield return new MezzanineFields(plate.ToArray());
            if (One().Plate != null)
                yield return new MezzanineNote(() => _parts?.GussetPlates.FirstOrDefault(placed => placed.Group == _gusset) is { } placed ? "Largo: " + SteelBeamNumbers.Inches(Math.Round(placed.Length * 16) / 16) + ", sale del cartabón." : string.Empty);
        }

        // ------------------------------------------------------------------ «Troqueles»

        private IEnumerable<MezzanineBlock> GroupBlocks()
        {
            var count = Content.HoleGroups.Count;
            SteelBeamHoleGroup One() => _group < Content.HoleGroups.Count ? Content.HoleGroups[_group] : SteelBeamEditing.NewHoleGroup;
            void ChangeOne(Func<SteelBeamHoleGroup, SteelBeamHoleGroup> change) => ChangeContent(content => content with { HoleGroups = With(content.HoleGroups, _group, change) });
            if (count == 0) yield return new MezzanineNote("Esta viga no lleva troqueles.");
            yield return Groups("Troqueles", "Agregar un grupo", count, TextOfGroup, () => _group, at => _group = at,
                () => ChangeContent(content => content with { HoleGroups = content.HoleGroups.Append(SteelBeamEditing.NewHoleGroup).ToArray() }), at =>
                {
                    ForgetSizes("troquel");
                    ChangeContent(content => content with { HoleGroups = Without(content.HoleGroups, at) });
                });
            if (count == 0) yield break;

            var isInWeb = One().Place == SteelBeamHolePlace.Web;
            var isSlot = One().SlotLength != null;
            var places = SectionNow?.Definition.Family == StructuralSectionFamily.Angle && isInWeb ? new[] { (SteelBeamHolePlace.Web, "El ala vertical del ángulo") }
                : new[] { (SteelBeamHolePlace.Web, "El alma"), (SteelBeamHolePlace.TopFlange, Flange(true)), (SteelBeamHolePlace.BottomFlange, Flange(false)), (SteelBeamHolePlace.BothFlanges, "Los dos patines") };
            var holes = new List<MezzanineCell>
            {
                MezzanineList.Of("Dónde van los troqueles", places, () => new[] { One().Place }, place => ChangeOne(one =>
                {
                    if (one.Place != SteelBeamHolePlace.Web || place == SteelBeamHolePlace.Web) return one with { Place = place, Top = null };
                    // From the web to a flange: two rows, one at each side of it.
                    var width = SectionNow?.FlangeWidth ?? 6;
                    return one with { Place = place, Top = null, Rows = 2, RowSpacing = width >= 5 ? 3.5 : Math.Max(1, Math.Round(width / 2 * 4) / 4) };
                })).With("Van en", Half),
                MezzanineList.Of("Forma de los troqueles", new[] { (false, "Redondo"), (true, "Ovalado, a lo largo") }, () => new[] { One().SlotLength != null }, slotted => ChangeOne(one => one with { SlotLength = slotted ? Math.Max(2, one.Diameter * 2) : null })).With("Forma", Half),
            };
            holes.AddRange(Diameter("troquel" + _group, isSlot ? "Alto" : "Diámetro", "Diámetro de los troqueles", () => One().Diameter, value => ChangeOne(one => one with { Diameter = value })));
            if (isSlot) holes.Add(Measure("Largo del óvalo", "Largo de los troqueles", () => One().SlotLength ?? 0, value => ChangeOne(one => one with { SlotLength = value }), 0.0625, 24, Whole));
            holes.Add(Count(isInWeb ? "Filas" : "A lo ancho", "Filas de troqueles", () => One().Rows, value => ChangeOne(one => one with { Rows = value })));
            holes.Add(Measure("Cada", "Separación de las filas de troqueles", () => One().RowSpacing, value => ChangeOne(one => one with { RowSpacing = value }), One().Rows > 1 ? 0.0625 : 0));
            holes.Add(Count(isInWeb ? "Columnas" : "A lo largo", "Columnas de troqueles", () => One().Columns, value => ChangeOne(one => one with { Columns = value })));
            holes.Add(Measure("Cada", "Separación de las columnas de troqueles", () => One().ColumnSpacing, value => ChangeOne(one => one with { ColumnSpacing = value }), One().Columns > 1 ? 0.0625 : 0));
            yield return new MezzanineTitle("Los troqueles", isMain: false);
            yield return new MezzanineFields(holes.ToArray());

            var where = new List<MezzanineCell>
            {
                MezzanineList.Of("Desde dónde se mide el grupo", Froms, () => new[] { One().From }, from => ChangeOne(one => one with { From = from, At = from == SteelBeamFrom.Center ? 0 : one.From == SteelBeamFrom.Center ? 24 : one.At })).With("Se mide desde", Half),
                Place("Distancia del grupo", One().From, () => One().At, value => ChangeOne(one => one with { At = value })),
            };
            if (isInWeb)
                where.AddRange(OrOwn("Altura", "Altura del grupo", "Centrado en el alma", () => One().Top, value => ChangeOne(one => one with { Top = value }), () => Math.Max(0, Math.Round((SectionNow?.Depth ?? 12) / 2 - (One().Rows - 1) / 2.0 * One().RowSpacing, 4)), 0)
                    .Select((cell, at) => at == 0 ? cell : cell.With(SectionNow?.IsUpright == false ? "La primera fila, desde el frente (in)" : "La primera fila, desde arriba (in)")));
            where.Add(Count("Repetir el grupo", "Veces que se repite el grupo", () => One().Count, value => ChangeOne(one => one with { Count = value })));
            if (One().Count > 1) where.Add(Measure("Cada", "Separación entre grupos", () => One().Every, value => ChangeOne(one => one with { Every = value }), 0.0625, SteelBeamRules.MostLength));
            yield return new MezzanineTitle("Dónde va el grupo", isMain: false);
            yield return new MezzanineFields(where.ToArray());
            yield return new MezzanineNote(isInWeb ? "La distancia es a la primera columna; desde el centro, a la mitad del grupo." : "A lo ancho siempre van centrados en el patín. La distancia es al primero; desde el centro, a la mitad del grupo.");
        }

        // «El patín de arriba», as the section is placed.
        private string Flange(bool isFirst) => "El " + (SectionNow?.FlangeName(isFirst) ?? (isFirst ? "patín de arriba" : "patín de abajo"));

        private string TextOfGroup(int at)
        {
            var one = Content.HoleGroups[at];
            var place = one.Place switch { SteelBeamHolePlace.Web => "Alma", SteelBeamHolePlace.TopFlange => Flange(true).Substring(3), SteelBeamHolePlace.BottomFlange => Flange(false).Substring(3), _ => "Los dos patines" };
            return char.ToUpperInvariant(place[0]) + place.Substring(1) + ": " + (one.Count > 1 ? one.Count + " grupos de " : string.Empty) + one.Rows + " × " + one.Columns + (one.SlotLength is double length ? ", óvalo " + SteelBeamNumbers.Inches(one.Diameter) + " × " + SteelBeamNumbers.Inches(length) : ", Ø " + SteelBeamNumbers.Inches(one.Diameter));
        }

        // ------------------------------------------------------------------ «BOM»

        private IEnumerable<MezzanineBlock> BomBlocks()
        {
            if (!IsValidBeam)
            {
                yield return new MezzanineNote(FixFirstText);
                yield break;
            }

            var component = SteelBeamBom.Build(_beam, _catalog).Components[0];
            yield return new MezzanineTitle((_beam.Name.Length == 0 ? "La viga" : _beam.Name) + ": " + component.Description, isMain: false);
            yield return new MezzanineTable(new[] { ("Pieza", 520.0), ("Cantidad", 80), ("Largo de corte", 120) }, component.Pieces.Select(piece => new MezzanineTableRow(
                new MezzanineText(piece.Category == SteelBeamBom.Section ? "Perfil " + piece.Description : piece.Description),
                new MezzanineText(() => piece.Quantity.ToString(CultureInfo.InvariantCulture), isNumber: true),
                new MezzanineText(() => piece.Length > 0 ? SteelBeamNumbers.Inches(piece.Length) : "—", isNumber: true))));
            yield return new MezzanineNote("Sin peso y sin tornillos. El largo de corte descuenta las placas de extremo y la holgura de los ángulos. Dos vigas iguales en el dibujo dan una partida de 2 en el total.");
        }

        // The beam alone, without what is being written in a box of the tab.
        private bool IsValidBeam => HasBeam && _errors.Count == 0;
    }
}
