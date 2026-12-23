using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using RackCad.Application.StructuralSections;
using RackCad.Application.Systems.SteelBeams;
using RackCad.Application.Systems.SteelColumns;
using RackCad.Domain.Systems.SteelBeams;
using RackCad.Domain.Systems.SteelColumns;

namespace RackCad.UI.VentanaRackCad
{
    /// <summary>
    /// What each tab of the page has. A tab is made whole every time, which is cheap, and put only when its parts are others (<see cref="ShapeOf"/>): its cells read the column of the
    /// page, so the ones that were there are right with only reading it again. The beams that arrive are in the other part.
    /// </summary>
    public sealed partial class SteelColumnPageViewModel
    {
        internal const double Half = 160;
        internal const double Whole = 332;
        internal const double Other = -1; // «Personalizado…»: no size is negative

        private readonly HashSet<string> _customSizes = new HashSet<string>(StringComparer.Ordinal); // the lists where another size is being written
        private readonly Dictionary<string, object> _remembered = new Dictionary<string, object>(StringComparer.Ordinal); // what the column had before it was taken away, by its place

        private SteelColumnContent Content => _column.Content;

        private SteelColumnSection SectionNow => _parts?.Section;

        private IReadOnlyList<MezzanineBlock> BlocksOf()
        {
            var blocks = (_tab switch
            {
                SteelColumnPageTab.Column => ColumnBlocks(),
                SteelColumnPageTab.Base => BaseBlocks(),
                SteelColumnPageTab.Gussets => GussetBlocks(),
                SteelColumnPageTab.Top => TopBlocks(),
                SteelColumnPageTab.Arrivals => ArrivalBlocks(),
                SteelColumnPageTab.Stiffeners => StiffenerBlocks(),
                SteelColumnPageTab.Holes => GroupBlocks(),
                _ => BomBlocks(),
            }).ToList();
            foreach (var box in blocks.SelectMany(block => block.Cells).OfType<SteelBeamMeasure>()) box.WasRead = RaiseDoor;
            return blocks;
        }

        /// <summary>
        /// What tells two sets of parts apart: their cells and what their lists offer, not the values in them. A table that is only read, as the BOM, is another one with other words; one
        /// whose cells read the page again is not.
        /// </summary>
        internal static string ShapeOf(IEnumerable<MezzanineBlock> blocks, bool readsAgain = false)
        {
            static string Cell(MezzanineCell cell) => cell.GetType().Name + ":" + cell.Name + ":" + cell.Label + ":" + cell.Width.ToString(CultureInfo.InvariantCulture) + (cell switch
            {
                MezzanineList list => "[" + string.Join(";", list.Options.Select(option => option.Label + "=" + option.Value)) + "]", // two of the same name may be two templates
                MezzanineButtons buttons => "[" + string.Join(";", buttons.Buttons.Select(button => button.Name)) + "]",
                _ => string.Empty,
            });
            return string.Join("|", blocks.Select(block => block switch
            {
                MezzanineTitle title => "#" + title.Text,
                MezzanineTable table when readsAgain => "=" + table.Heads.Count + "×" + table.Rows.Count,
                MezzanineTable table => "=" + string.Join("/", table.Rows.SelectMany(row => row.Cells).Select(cell => cell is MezzanineText text ? text.Text : Cell(cell))),
                _ => block.GetType().Name + string.Join(",", block.Cells.Select(Cell)),
            }));
        }

        // ------------------------------------------------------------------ the pieces the tabs share

        internal static MezzanineBlock Title(string text) => new MezzanineTitle(text, isMain: false);

        internal static MezzanineCell Measure(string label, string name, Func<double> get, Action<double> set, double least = 0, double most = SteelColumnRules.MostMeasure, double width = Half) =>
            new SteelBeamMeasure(name, get, set, least, most).With(label + " (in)", width);

        internal static MezzanineCell Count(string label, string name, Func<int> get, Action<int> set, int most = SteelColumnRules.MostCount, double width = Half) =>
            new SteelBeamMeasure(name, () => get(), value => set((int)value), 1, most, isWhole: true).With(label, width);

        // How many side by side and, with more than one, how far apart.
        internal static IEnumerable<MezzanineCell> Rows(string label, string name, Func<int> get, Action<int> set, Func<double> spacing, Action<double> setSpacing, int most = SteelColumnRules.MostCount)
        {
            yield return Count(label, name, get, set, most, get() > 1 ? Half : Whole);
            if (get() > 1) yield return Measure("Cada", name + ", cada cuánto", spacing, setSpacing, 0.0625);
        }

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
            Sizes(key, "Espesor", name, SteelBeamSizes.Thicknesses, get, set, 0.01, SteelColumnRules.MostThickness);

        private IEnumerable<MezzanineCell> Diameter(string key, string label, string name, Func<double> get, Action<double> set) =>
            Sizes(key, label, name, SteelBeamSizes.HoleDiameters, get, set, 0.0625, 12);

        // A measure that something else gives, or one of its own.
        private static IEnumerable<MezzanineCell> OrOwn(string label, string name, string follows, Func<double?> get, Action<double?> set, Func<double> now, double least = 0.0625, double most = SteelColumnRules.MostMeasure)
        {
            yield return MezzanineList.Of(name, new[] { (true, follows), (false, "Otra medida…") }, () => new[] { get() == null }, isAuto => set(isAuto ? null : now())).With(label, get() == null ? Whole : Half);
            if (get() != null) yield return Measure("Medida", name + ", medida", () => get() ?? now(), value => set(value), least, most);
        }

        // In the middle of the column, or how far to one of two sides.
        private static IEnumerable<MezzanineCell> Moved(string label, string name, string centred, string plus, string minus, Func<double> get, Action<double> set)
        {
            yield return MezzanineList.Of(name, new[] { (0, centred), (1, plus), (-1, minus) }, () => new[] { Math.Sign(get()) }, side => set(side * (get() == 0 ? 1 : Math.Abs(get())))).With(label, get() == 0 ? Whole : Half);
            if (get() != 0) yield return Measure("Cuánto", name + ", cuánto", () => Math.Abs(get()), value => set(Math.Sign(get()) * value), 0.0625);
        }

        // A height of the column, up from its base or down from its top; it stays where it is when it is measured from the other one.
        private IEnumerable<MezzanineCell> HeightAt(string label, string name, Func<(SteelColumnFrom From, double At)> get, Action<SteelColumnFrom, double> set)
        {
            yield return Measure(label, name, () => get().At, value => set(get().From, value), 0, SteelColumnRules.MostHeight);
            yield return MezzanineList.Of(name + ", desde dónde", new[] { (SteelColumnFrom.Bottom, "Desde abajo"), (SteelColumnFrom.Top, "Desde la punta") }, () => new[] { get().From },
                from => set(from, Math.Round(Math.Max(0, _column.Height - get().At), 4))).With("Se mide", Half);
        }

        // Something the column has or not: what it had comes back when it has it again.
        private void Toggle<T>(string key, bool has, Func<T> now, Action<T> set, Func<T> fresh) where T : class
        {
            if (now() is { } had) _remembered[key] = had;
            set(!has ? null : _remembered.TryGetValue(key, out var before) ? (T)before : fresh());
        }

        // The groups of a tab: which one is shown, one more and one less.
        private MezzanineBlock Groups(string what, string add, int count, Func<int> countNow, Func<int, string> text, Func<int> get, Action<int> set, Action addOne, Action<int> remove)
        {
            void Show(int at)
            {
                set(at);
                Refresh();
            }

            var buttons = Enumerable.Range(0, count)
                .Select(at => new MezzanineButton(what + " " + (at + 1), () => at < countNow() ? (at + 1) + ". " + text(at) : string.Empty, () => Show(at), isPressed: () => get() == at) { LeastWidth = Whole - 30 }).ToArray();
            var cells = new List<MezzanineCell>();
            if (count > 0) cells.Add(new MezzanineButtons(buttons) { IsColumn = true }.With(string.Empty, Whole));
            cells.Add(new MezzanineButtons(new[]
            {
                new MezzanineButton("Agregar: " + what.ToLowerInvariant(), add, () =>
                {
                    set(count);
                    addOne();
                }, () => count < SteelColumnRules.MostCount),
                new MezzanineButton("Quitar: " + what.ToLowerInvariant(), "Quitar", () => remove(get())),
            }.Take(count > 0 ? 2 : 1).ToArray()).With(string.Empty, Whole));
            return new MezzanineFields(cells.ToArray());
        }

        private static IReadOnlyList<T> With<T>(IReadOnlyList<T> all, int at, Func<T, T> change) => all.Select((one, index) => index == at ? change(one) : one).ToArray();

        private static IReadOnlyList<T> Without<T>(IReadOnlyList<T> all, int at) => all.Where((_, index) => index != at).ToArray();

        // A group that went leaves nothing: the next one takes its place, with its own sizes.
        private void Forget(string start)
        {
            _customSizes.RemoveWhere(key => key.StartsWith(start, StringComparison.Ordinal));
            foreach (var key in _remembered.Keys.Where(key => key.StartsWith(start, StringComparison.Ordinal)).ToList()) _remembered.Remove(key);
        }

        // The grout is of no section: what it was stays, with its hole where it is offered for the section there is now.
        private void Forget(SteelColumnSection butGroutFor)
        {
            var grout = butGroutFor != null && _remembered.TryGetValue(GroutKey, out var had) ? (Tuple<double, SteelColumnGroutHole>)had : null;
            var isSame = SectionNow is { } now && butGroutFor != null && SteelColumnEditing.GroutHoleFor(now).Equals(SteelColumnEditing.GroutHoleFor(butGroutFor));
            _remembered.Clear();
            if (grout != null) _remembered[GroutKey] = isSame || grout.Item2 == null ? grout : Tuple.Create(grout.Item1, SteelColumnEditing.GroutHoleFor(butGroutFor) with { Diameter = grout.Item2.Diameter });
        }

        private const string GroutKey = "grout";

        private static string Said(int count, string one, string many) => count == 0 ? string.Empty : count.ToString(CultureInfo.InvariantCulture) + " " + (count == 1 ? one : many) + ".";

        private static string Near(double value) => SteelBeamNumbers.Inches(Math.Round(value, 3));

        // ------------------------------------------------------------------ «Columna»

        private IEnumerable<MezzanineBlock> ColumnBlocks()
        {
            yield return Title("Alto y posición");
            var positions = SteelColumnSection.PositionsOf(SectionNow?.Definition, _catalog);
            yield return new MezzanineFields(
                IsPiece ? new MezzanineText(() => Near(_column.Height) + ", lo da el marco").With("Alto, con sus placas", Half)
                    : Measure("Alto, con sus placas", "Alto de la columna", () => _column.Height, height => Change(column => column with { Height = height }), SteelColumnRules.LeastHeight, SteelColumnRules.MostHeight),
                new MezzanineText(() => "= " + Math.Round(_column.Height / 12, 2).ToString("0.##", CultureInfo.InvariantCulture) + " ft", isSoft: true).With(string.Empty, Half),
                MezzanineList.Of("Posición del perfil de la columna", positions.Select(position => ((position.Rotation, position.Mirrored), position.Label)), () => new[] { (Content.Rotation, Content.Mirrored) },
                    position => ChangeContent(content => SteelColumnEditing.WithPosition(content, position.Item1, position.Item2, _catalog))).With("Posición del perfil, visto desde arriba", Whole));
            yield return new MezzanineNote(() => "El alto va de abajo de la placa base a la punta" + (Content.Base is { Grout: > 0 } ? "; el grout va aparte." : ".") + (_parts == null ? string.Empty : " El perfil se corta a " + Near(_parts.CutLength) + "."));
            yield return Title("Lo que lleva");
            yield return new MezzanineNote(() => "Abajo: " + (Content.Base is not { } plate ? "nada, va soldada a otra pieza" : "placa base de " + SteelColumnBom.TextOf(plate.Thickness, plate.Width, plate.Depth) + ", para "
                + (_parts?.Anchors.Count ?? 0) + ((_parts?.Anchors.Count ?? 0) == 1 ? " ancla de " : " anclas de ") + SteelBeamNumbers.Inches(plate.AnchorDiameter)) + ".");
            yield return new MezzanineNote(() => "Punta: " + (Content.Cap is not { } cap ? "nada, el perfil termina así" : "tapa de " + SteelColumnBom.TextOf(cap.Thickness, cap.Width, cap.Depth)) + ".");
            yield return new MezzanineNote(() => Content.Arrivals.Count == 0 ? "No recibe vigas." : string.Join("\n", Content.Arrivals.Select((_, at) => "Viga " + (at + 1) + ": " + TextOfArrival(at) + ".")));
            yield return new MezzanineNote(() => string.Join(" ", new[]
            {
                Said(_parts?.Gussets.Count ?? 0, "cartabón", "cartabones"), Said(_parts?.Stiffeners.Count ?? 0, "atiesador", "atiesadores"), Said(_parts?.GroupHoles.Count ?? 0, "troquel", "troqueles"),
            }.Where(text => text.Length > 0)) is { Length: > 0 } text ? text : "Sin cartabones, atiesadores ni troqueles.");
        }

        // ------------------------------------------------------------------ «Placa base»

        private void ChangeBase(Func<SteelColumnBasePlate, SteelColumnBasePlate> change) => ChangeContent(content => content.Base == null ? content : content with { Base = change(content.Base) });

        private IEnumerable<MezzanineBlock> BaseBlocks()
        {
            yield return new MezzanineFields(MezzanineList.Of("Lo que lleva abajo la columna", new[] { (true, "Placa base"), (false, "Nada: va soldada a otra pieza") }, () => new[] { Content.Base != null },
                has => Toggle("base", has, () => Content.Base, plate => ChangeContent(content => content with { Base = plate }), () => SteelColumnEditing.BaseFor(SectionNow))).With("Abajo lleva", Whole));
            if (Content.Base == null) yield break;

            SteelColumnBasePlate Plate() => Content.Base ?? new SteelColumnBasePlate();
            var plate = new List<MezzanineCell>
            {
                Measure("Ancho, de lado a lado", "Ancho de la placa base", () => Plate().Width, value => ChangeBase(one => one with { Width = value }), 0.5),
                Measure("Fondo, de atrás al frente", "Fondo de la placa base", () => Plate().Depth, value => ChangeBase(one => one with { Depth = value }), 0.5),
            };
            plate.AddRange(Thickness("base", "Espesor de la placa base", () => Plate().Thickness, value => ChangeBase(one => one with { Thickness = value })));
            plate.AddRange(Moved("De lado a lado", "Corrida de la placa base a un lado", "Centrada en la columna", "Corrida a la derecha", "Corrida a la izquierda", () => Plate().MoveX, value => ChangeBase(one => one with { MoveX = value })));
            plate.AddRange(Moved("De atrás al frente", "Corrida de la placa base al frente", "Centrada en la columna", "Corrida al frente", "Corrida atrás", () => Plate().MoveZ, value => ChangeBase(one => one with { MoveZ = value })));
            yield return Title("La placa");
            yield return new MezzanineFields(plate.ToArray());

            var anchors = new List<MezzanineCell>
            {
                MezzanineList.Of("Diámetro del ancla", SteelColumnAnchorSize.All.Select(size => (size.Diameter, SteelBeamNumbers.Inches(size.Diameter))), () => new[] { Plate().AnchorDiameter }, value => ChangeBase(one => one with { AnchorDiameter = value })).With("Ancla de", Whole),
            };
            anchors.AddRange(OrOwn("Barreno en la placa", "Barreno para el ancla", "Recomendado: " + SteelBeamNumbers.Inches(SteelColumnAnchorSize.Of(Plate().AnchorDiameter)?.Hole ?? 0), () => Plate().HoleDiameter, value => ChangeBase(one => one with { HoleDiameter = value }),
                () => _parts?.AnchorHole ?? Plate().AnchorDiameter, 0.0625, 12));
            anchors.Add(Count("Filas a lo ancho", "Anclas a lo ancho", () => Plate().AnchorsAcross, value => ChangeBase(one => one with { AnchorsAcross = value }), SteelColumnRules.MostRows));
            anchors.Add(Count("Filas a lo fondo", "Anclas a lo fondo", () => Plate().AnchorsDeep, value => ChangeBase(one => one with { AnchorsDeep = value }), SteelColumnRules.MostRows));
            if (Plate().AnchorsAcross > 2 && Plate().AnchorsDeep > 2) anchors.Add(new MezzanineCheck("Anclas solo en la orilla", "Solo en la orilla, ninguna adentro", () => new[] { Plate().OnlyAround }, only => ChangeBase(one => one with { OnlyAround = only })).With(string.Empty, Whole));
            if (Plate().AnchorsAcross > 1) anchors.Add(Measure("Orilla a los lados", "Orilla de las anclas a los lados", () => Plate().EdgeX, value => ChangeBase(one => one with { EdgeX = value })));
            if (Plate().AnchorsDeep > 1) anchors.Add(Measure("Orilla al frente y atrás", "Orilla de las anclas al frente y atrás", () => Plate().EdgeZ, value => ChangeBase(one => one with { EdgeZ = value })));
            anchors.Add(new MezzanineCheck("Dibujar las anclas", "Dibujar las anclas", () => new[] { Plate().AnchorsDrawn }, drawn => ChangeBase(one => one with { AnchorsDrawn = drawn })).With(string.Empty, Whole));
            yield return Title("Las anclas");
            yield return new MezzanineFields(anchors.ToArray());
            yield return new MezzanineNote(() => _parts?.AnchorSize is not { } size ? string.Empty : "Rondana de " + SteelBeamNumbers.Inches(size.Washer) + " × " + SteelBeamNumbers.Inches(size.WasherThickness)
                + ". Son las medidas de la tabla 14-2 de AISC: el barreno va grande porque el ancla nunca queda exacta en el concreto. " + (Plate().AnchorsDrawn ? "Las anclas se dibujan y no se cuentan en el BOM." : "Se dibujan solo sus barrenos; las anclas no se cuentan en el BOM."));

            void ChangeGrout(Func<SteelColumnGroutHole, SteelColumnGroutHole> change) => ChangeBase(one => one.GroutHole == null ? one : one with { GroutHole = change(one.GroutHole) });
            SteelColumnGroutHole Hole() => Plate().GroutHole ?? new SteelColumnGroutHole(2, 0, 0);
            // Without grout there is no hole for it: the two go, and come back, together.
            var under = new List<MezzanineCell>
            {
                new MezzanineCheck("Grout debajo de la placa", "Grout debajo de la placa", () => new[] { Plate().Grout > 0 },
                    has => Toggle(GroutKey, has, () => Plate().Grout > 0 ? Tuple.Create(Plate().Grout, Plate().GroutHole) : null,
                        grout => ChangeBase(one => one with { Grout = grout?.Item1 ?? 0, GroutHole = grout == null ? null : grout.Item2 ?? one.GroutHole }),
                        () => Tuple.Create(SteelColumnEditing.StartGrout, (SteelColumnGroutHole)null))).With(string.Empty, Whole),
            };
            if (Plate().Grout > 0) under.Add(Measure("Grueso del grout", "Grueso del grout", () => Plate().Grout, value => ChangeBase(one => one with { Grout = value }), SteelColumnRules.LeastGrout, 12));
            if (Plate().Grout > 0 || Plate().GroutHole != null)
                under.Add(new MezzanineCheck("Barreno para el grout", "Barreno para el grout", () => new[] { Plate().GroutHole != null },
                    has => Toggle("barreno del grout", has, () => Content.Base?.GroutHole, hole => ChangeBase(one => one with { GroutHole = hole }), () => SteelColumnEditing.GroutHoleFor(SectionNow))).With(string.Empty, Half));
            if (Plate().GroutHole != null)
            {
                under.Add(Measure("Diámetro", "Diámetro del barreno para el grout", () => Hole().Diameter, value => ChangeGrout(one => one with { Diameter = value }), 0.0625, 12, Whole));
                under.AddRange(Moved("De lado a lado", "Lugar del barreno para el grout a un lado", "En el centro de la columna", "A la derecha", "A la izquierda", () => Hole().X, value => ChangeGrout(one => one with { X = value })));
                under.AddRange(Moved("De atrás al frente", "Lugar del barreno para el grout al frente", "En el centro de la columna", "Al frente", "Atrás", () => Hole().Z, value => ChangeGrout(one => one with { Z = value })));
            }

            yield return Title("Abajo de la placa");
            yield return new MezzanineFields(under.ToArray());
            yield return new MezzanineNote(() => Plate().Grout > 0 ? "El grout se dibuja; no se cuenta. El barreno conviene cuando la placa pasa de 24\"." : "Sin grout, la placa va directo sobre el concreto.");
        }

        // ------------------------------------------------------------------ «Cartabones»

        private IEnumerable<MezzanineBlock> GussetBlocks()
        {
            var count = Content.Gussets.Count;
            SteelColumnGusset New() => SteelColumnEditing.NewGusset(Content, SectionNow);
            SteelColumnGusset One() => _gusset < Content.Gussets.Count ? Content.Gussets[_gusset] : New();
            void ChangeOne(Func<SteelColumnGusset, SteelColumnGusset> change) => ChangeContent(content => content with { Gussets = With(content.Gussets, _gusset, change) });
            if (count == 0) yield return new MezzanineNote("Esta columna no lleva cartabones.");
            yield return Groups("Cartabones de la columna", "Agregar cartabones", count, () => Content.Gussets.Count, TextOfGussets, () => _gusset, at => _gusset = at,
                () => ChangeContent(content => content with { Gussets = content.Gussets.Append(New()).ToArray() }), at =>
                {
                    Forget("cartabon");
                    ChangeContent(content => content with { Gussets = Without(content.Gussets, at) });
                });
            if (count == 0) yield break;

            // The ones offered for a place are not for another; the ones that were changed stay.
            void Move(SteelColumnPlace place, bool isAtTop) => ChangeOne(one => one.Equals(SteelColumnEditing.GussetFor(Content, SectionNow, one.Place, one.IsAtTop))
                ? SteelColumnEditing.GussetFor(Content, SectionNow, place, isAtTop) : one with { Place = place, IsAtTop = isAtTop });
            var where = new List<MezzanineCell>
            {
                MezzanineList.Of("En qué placa van los cartabones", new[] { (false, "Abajo, en la placa base"), (true, "Arriba, bajo la tapa") }, () => new[] { One().IsAtTop }, isAtTop => Move(One().Place, isAtTop)).With("Están", Whole),
                MezzanineList.Of("Dónde van los cartabones de la columna", SectionNow?.GussetPlaces() ?? Array.Empty<(SteelColumnPlace, string)>(), () => new[] { One().Place }, place => Move(place, One().IsAtTop)).With("Van en", Whole),
            };
            if (One().Place != SteelColumnPlace.FlangeTips)
                where.AddRange(Rows("En cada cara", "Cartabones en cada cara", () => One().Count, value => ChangeOne(one => one with { Count = value }), () => One().Spacing, value => ChangeOne(one => one with { Spacing = value })));
            yield return Title("Dónde");
            yield return new MezzanineFields(where.ToArray());
            if (One().Place == SteelColumnPlace.FlangeTips) yield return new MezzanineNote("Uno en cada punta, en línea con el patín.");

            var body = Thickness("cartabon" + _gusset, "Espesor del cartabón de la columna", () => One().Thickness, value => ChangeOne(one => one with { Thickness = value })).ToList();
            body.Add(Measure("A lo largo, en la placa", "Cartabón de la columna a lo largo", () => One().Along, value => ChangeOne(one => one with { Along = value }), 0.25));
            body.Add(Measure("Alto, en la columna", "Alto del cartabón de la columna", () => One().Tall, value => ChangeOne(one => one with { Tall = value }), 0.25));
            body.Add(Measure("Chaflán", "Chaflán del cartabón de la columna", () => One().Clip, value => ChangeOne(one => one with { Clip = value }), 0, 12, Whole));
            yield return Title("El cartabón");
            yield return new MezzanineFields(body.ToArray());
            yield return new MezzanineNote("El chaflán quita la esquina de adentro, para librar la soldadura de la columna.");
        }

        private string TextOfGussets(int at)
        {
            var one = Content.Gussets[at];
            var place = SectionNow?.GussetPlaces().FirstOrDefault(each => each.Place == one.Place).Name ?? string.Empty;
            if (place.StartsWith("Solo ", StringComparison.Ordinal)) place = place.Substring(5);
            return (_parts?.Gussets.Count(placed => placed.Group == at) ?? 0) + " de " + SteelColumnBom.TextOf(one.Thickness, one.Along, one.Tall) + (one.IsAtTop ? ", bajo la tapa" : string.Empty) + (place.Length == 0 ? string.Empty : ", " + char.ToLowerInvariant(place[0]) + place.Substring(1));
        }

        // ------------------------------------------------------------------ «Punta»

        private void ChangeCap(Func<SteelColumnCap, SteelColumnCap> change) => ChangeContent(content => content.Cap == null ? content : content with { Cap = change(content.Cap) });

        private void ChangeCapHoles(Func<SteelColumnCapHoles, SteelColumnCapHoles> change) => ChangeCap(cap => cap.Holes == null ? cap : cap with { Holes = change(cap.Holes) });

        private IEnumerable<MezzanineBlock> TopBlocks()
        {
            ReadChoices();
            yield return new MezzanineFields(MezzanineList.Of("Lo que lleva arriba la columna", new[] { (true, "Tapa"), (false, "Nada: el perfil termina así") }, () => new[] { Content.Cap != null },
                has => Toggle("tapa", has, () => Content.Cap, cap => ChangeContent(content => content with { Cap = cap }), () => SteelColumnEditing.CapFor(SectionNow))).With("Arriba lleva", Whole));
            yield return new MezzanineNote("La tapa es para apoyar una viga encima, empalmar otro tramo o cerrar un tubo.");
            if (Content.Cap == null) yield break;
            yield return new MezzanineNote("Los cartabones de la tapa se ponen en «Cartabones».");

            SteelColumnCap Cap() => Content.Cap ?? new SteelColumnCap();
            SteelColumnCapHoles Holes() => Cap().Holes ?? new SteelColumnCapHoles(0, 0, 0, 0, 0);
            var plate = new List<MezzanineCell>
            {
                Measure("Ancho, de lado a lado", "Ancho de la tapa", () => Cap().Width, value => ChangeCap(one => one with { Width = value }), 0.5),
                Measure("Fondo, de atrás al frente", "Fondo de la tapa", () => Cap().Depth, value => ChangeCap(one => one with { Depth = value }), 0.5),
            };
            plate.AddRange(Thickness("tapa", "Espesor de la tapa", () => Cap().Thickness, value => ChangeCap(one => one with { Thickness = value })));
            plate.AddRange(Moved("De lado a lado", "Corrida de la tapa a un lado", "Centrada en la columna", "Corrida a la derecha", "Corrida a la izquierda", () => Cap().MoveX, value => ChangeCap(one => one with { MoveX = value })));
            plate.AddRange(Moved("De atrás al frente", "Corrida de la tapa al frente", "Centrada en la columna", "Corrida al frente", "Corrida atrás", () => Cap().MoveZ, value => ChangeCap(one => one with { MoveZ = value })));
            yield return Title("La placa");
            yield return new MezzanineFields(plate.ToArray());

            var holes = new List<MezzanineCell>
            {
                new MezzanineCheck("La tapa lleva barrenos", "Lleva barrenos", () => new[] { Cap().Holes != null },
                    has => Toggle("tapa-barrenos", has, () => Content.Cap?.Holes, all => ChangeCap(one => one with { Holes = all }), () => SteelColumnEditing.CapFor(SectionNow).Holes)).With(string.Empty, Whole),
            };
            if (Cap().Holes != null)
            {
                holes.AddRange(Diameter("tapa-barreno", "Diámetro", "Diámetro de los barrenos de la tapa", () => Holes().Diameter, value => ChangeCapHoles(one => one with { Diameter = value })));
                holes.AddRange(Rows("A lo ancho", "Barrenos de la tapa a lo ancho", () => Holes().Across, value => ChangeCapHoles(one => one with { Across = value }), () => Holes().SpacingX, value => ChangeCapHoles(one => one with { SpacingX = value }), SteelColumnRules.MostRows));
                holes.AddRange(Rows("A lo fondo", "Barrenos de la tapa a lo fondo", () => Holes().Deep, value => ChangeCapHoles(one => one with { Deep = value }), () => Holes().SpacingZ, value => ChangeCapHoles(one => one with { SpacingZ = value }), SteelColumnRules.MostRows));
            }

            yield return Title("Los barrenos");
            yield return new MezzanineFields(holes.ToArray());

            var over = new List<MezzanineCell>
            {
                MezzanineList.Of("Viga que va sobre la tapa", Offered(_beamSections, Cap().BeamSectionId).Prepend((string.Empty, "Ninguna")), () => new[] { Cap().BeamSectionId ?? string.Empty },
                    id => ChangeCap(one => one with { BeamSectionId = id.Length == 0 ? null : id })).With("Viga", Cap().BeamSectionId == null ? Whole : Half),
            };
            if (Cap().BeamSectionId != null)
                over.Add(MezzanineList.Of("Hacia dónde corre la viga de encima", new[] { (false, "De lado a lado"), (true, "De atrás al frente") }, () => new[] { Cap().BeamRunsDeep }, isDeep => ChangeCap(one => one with { BeamRunsDeep = isDeep })).With("Corre", Half));
            yield return Title("Lo que va encima");
            yield return new MezzanineFields(over.ToArray());
            yield return new MezzanineNote("Solo para revisar que los barrenos le queden. No se dibuja con la columna ni se cuenta.");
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

            SteelColumnStiffener One() => _stiffener < Content.Stiffeners.Count ? Content.Stiffeners[_stiffener] : SteelColumnEditing.NewStiffener(_column);
            void ChangeOne(Func<SteelColumnStiffener, SteelColumnStiffener> change) => ChangeContent(content => content with { Stiffeners = With(content.Stiffeners, _stiffener, change) });
            if (count == 0) yield return new MezzanineNote("Esta columna no lleva atiesadores.");
            yield return Groups("Atiesadores de la columna", "Agregar atiesadores", count, () => Content.Stiffeners.Count, TextOfStiffeners, () => _stiffener, at => _stiffener = at,
                () => ChangeContent(content => content with { Stiffeners = content.Stiffeners.Append(SteelColumnEditing.NewStiffener(_column)).ToArray() }), at =>
                {
                    Forget("atiesador");
                    ChangeContent(content => content with { Stiffeners = Without(content.Stiffeners, at) });
                });
            if (count == 0) yield break;

            const int AtHeight = -1;
            var where = new List<MezzanineCell>
            {
                MezzanineList.Of("Dónde van los atiesadores de la columna", Enumerable.Range(0, Content.Arrivals.Count).Select(at => (at, "Frente a la viga " + (at + 1) + " (" + BeamNameOf(Content.Arrivals[at]) + ")")).Prepend((AtHeight, "A una altura")),
                    () => new[] { One().Arrival ?? AtHeight },
                    // Left where the first of the two was, from there it goes wherever it is said.
                    at => ChangeOne(one => at != AtHeight ? one with { Arrival = at } : one with { Arrival = null, From = SteelColumnFrom.Bottom, At = Math.Round(_parts?.HeightsOf(one).DefaultIfEmpty(one.At).First() ?? one.At, 3) })).With("Van", Whole),
            };
            if (One().Arrival == null) where.AddRange(HeightAt("Altura", "Altura de los atiesadores de la columna", () => (One().From, One().At), (from, at) => ChangeOne(one => one with { From = from, At = at })));
            if (SectionNow is { IsChannel: false, TakesStiffeners: true })
                where.Add(MezzanineList.Of("Lados del alma de los atiesadores de la columna", new[]
                {
                    (SteelColumnStiffenerSides.Both, "Los dos"), (SteelColumnStiffenerSides.Open, "Uno, " + SideOf(SteelColumnPlace.Open)), (SteelColumnStiffenerSides.Behind, "Uno, " + SideOf(SteelColumnPlace.Behind)),
                }, () => new[] { One().Sides }, sides => ChangeOne(one => one with { Sides = sides })).With("Lados del alma", Whole));
            yield return Title("Dónde");
            yield return new MezzanineFields(where.ToArray());
            if (One().Arrival != null)
                yield return new MezzanineNote(() => _parts?.HeightsOf(One()) is not { Count: > 0 } heights ? string.Empty
                    : heights.Count > 1 ? "Dos alturas, donde la viga jala y donde empuja: " + string.Join(" y ", heights.Select(Near)) + ". Siguen a la viga si cambia."
                    : "Una altura, " + Near(heights[0]) + ": arriba la columna termina con la viga y la tapa hace ese trabajo. Sigue a la viga si cambia.");

            var plate = Thickness("atiesador" + _stiffener, "Espesor del atiesador de la columna", () => One().Thickness, value => ChangeOne(one => one with { Thickness = value })).ToList();
            plate.Add(Measure("Chaflán, junto al alma", "Chaflán del atiesador de la columna", () => One().Clip, value => ChangeOne(one => one with { Clip = value }), 0, 12, Whole));
            yield return Title("La placa");
            yield return new MezzanineFields(plate.ToArray());
            yield return new MezzanineNote(() => SectionNow?.TakesStiffeners != true ? string.Empty : "Mide " + SteelBeamNumbers.Inches(_parts.StiffenerWidth) + ", hasta la orilla del patín, por " + Near(_parts.StiffenerLength) + ", de patín a patín.");
        }

        // «al frente», «a la derecha»: to where that side of the web looks.
        private string SideOf(SteelColumnPlace place)
        {
            var name = SectionNow.RoomsOf(place)[0].Name;
            var at = name.IndexOf(", ", StringComparison.Ordinal);
            return at < 0 ? name : name.Substring(at + 2);
        }

        private string TextOfStiffeners(int at)
        {
            var one = Content.Stiffeners[at];
            return (_parts?.Stiffeners.Count(placed => placed.Group == at) ?? 0) + " de " + SteelBeamSizes.ThicknessText(one.Thickness) + (one.Arrival is int arrival ? ", frente a la viga " + (arrival + 1) : ", a " + Near(_parts?.HeightOf(one.From, one.At) ?? one.At));
        }

        // ------------------------------------------------------------------ «Troqueles»

        private IEnumerable<MezzanineBlock> GroupBlocks()
        {
            var count = Content.HoleGroups.Count;
            SteelColumnHoleGroup One() => _group < Content.HoleGroups.Count ? Content.HoleGroups[_group] : SteelColumnEditing.NewHoleGroup(SectionNow);
            void ChangeOne(Func<SteelColumnHoleGroup, SteelColumnHoleGroup> change) => ChangeContent(content => content with { HoleGroups = With(content.HoleGroups, _group, change) });
            if (count == 0) yield return new MezzanineNote("Esta columna no lleva troqueles aparte de los de sus vigas.");
            yield return Groups("Troqueles de la columna", "Agregar un grupo", count, () => Content.HoleGroups.Count, TextOfGroup, () => _group, at => _group = at,
                () => ChangeContent(content => content with { HoleGroups = content.HoleGroups.Append(SteelColumnEditing.NewHoleGroup(SectionNow)).ToArray() }), at =>
                {
                    Forget("troquel");
                    ChangeContent(content => content with { HoleGroups = Without(content.HoleGroups, at) });
                });
            if (count == 0) yield break;

            var isSlot = One().SlotLength != null;
            var holes = new List<MezzanineCell>
            {
                MezzanineList.Of("Dónde van los troqueles de la columna", SectionNow?.HolePlaces() ?? Array.Empty<(SteelColumnPlace, string)>(), () => new[] { One().Place },
                    place => ChangeOne(one => one with { Place = place, Gage = one.Gage == SteelColumnEditing.GageFor(SectionNow, one.Place) ? SteelColumnEditing.GageFor(SectionNow, place) : one.Gage })).With("Van en", Whole),
                MezzanineList.Of("Forma de los troqueles de la columna", new[] { (false, "Redondo"), (true, "Ovalado, a lo alto") }, () => new[] { One().SlotLength != null }, slotted => ChangeOne(one => one with { SlotLength = slotted ? Math.Max(2, one.Diameter * 2) : null })).With("Forma", isSlot ? Half : Whole),
            };
            if (isSlot) holes.Add(Measure("Largo del óvalo", "Largo de los troqueles de la columna", () => One().SlotLength ?? 0, value => ChangeOne(one => one with { SlotLength = value }), 0.0625, 24));
            holes.AddRange(Diameter("troquel" + _group, isSlot ? "Ancho" : "Diámetro", "Diámetro de los troqueles de la columna", () => One().Diameter, value => ChangeOne(one => one with { Diameter = value })));
            holes.AddRange(Rows("A lo ancho", "Troqueles de la columna a lo ancho", () => One().Across, value => ChangeOne(one => one with { Across = value }), () => One().Gage, value => ChangeOne(one => one with { Gage = value })));
            holes.AddRange(Rows("A lo alto", "Troqueles de la columna a lo alto", () => One().Rows, value => ChangeOne(one => one with { Rows = value }), () => One().Pitch, value => ChangeOne(one => one with { Pitch = value })));
            yield return Title("Los troqueles");
            yield return new MezzanineFields(holes.ToArray());

            var where = HeightAt("El primero a", "Altura de los troqueles de la columna", () => (One().From, One().At), (from, at) => ChangeOne(one => one with { From = from, At = at })).ToList();
            where.Add(Count("Repetir el grupo", "Veces que se repite el grupo de la columna", () => One().Count, value => ChangeOne(one => one with { Count = value }), width: One().Count > 1 ? Half : Whole));
            if (One().Count > 1) where.Add(Measure("Cada", "Separación entre grupos de la columna", () => One().Every, value => ChangeOne(one => one with { Every = value }), 0.0625, SteelColumnRules.MostHeight));
            yield return Title("Dónde va el grupo");
            yield return new MezzanineFields(where.ToArray());
            yield return new MezzanineNote("A lo ancho van centrados. Los barrenos de las vigas y de la base no se ponen aquí: salen solos.");
        }

        private string TextOfGroup(int at)
        {
            var one = Content.HoleGroups[at];
            var place = SectionNow?.HolePlaces().FirstOrDefault(each => each.Place == one.Place).Name ?? "Troqueles";
            return place + ": " + (one.Count > 1 ? one.Count + " grupos de " : string.Empty) + one.Across + " × " + one.Rows + (one.SlotLength is double length ? ", óvalo " + SteelBeamNumbers.Inches(one.Diameter) + " × " + SteelBeamNumbers.Inches(length) : ", Ø " + SteelBeamNumbers.Inches(one.Diameter));
        }

        // ------------------------------------------------------------------ «BOM»

        private IEnumerable<MezzanineBlock> BomBlocks()
        {
            if (!IsValidColumn)
            {
                yield return new MezzanineNote(FixFirstText);
                yield break;
            }

            var component = SteelColumnBom.Build(_column, _catalog).Components[0];
            yield return Title((_column.Name.Length == 0 ? "La columna" : _column.Name) + ": " + component.Description);
            yield return new MezzanineTable(new[] { ("Pieza", 620.0), ("Cantidad", 80), ("Largo de corte", 120) }, component.Pieces.Select(piece => new MezzanineTableRow(
                new MezzanineText(piece.Category == SteelColumnBom.Section ? "Perfil " + piece.Description : piece.Description),
                new MezzanineText(() => piece.Quantity.ToString(CultureInfo.InvariantCulture), isNumber: true),
                new MezzanineText(() => piece.Length > 0 ? SteelBeamNumbers.Inches(piece.Length) : "—", isNumber: true))));
            yield return new MezzanineNote("Sin peso. No se cuentan las anclas, los tornillos, las rondanas ni el grout. Las vigas y sus ángulos de conexión se cuentan en cada viga. Dos columnas iguales en el dibujo dan una partida de 2 en el total.");
        }

        // The column alone, without what is being written in a box of the tab.
        private bool IsValidColumn => HasColumn && _errors.Count == 0;
    }
}
