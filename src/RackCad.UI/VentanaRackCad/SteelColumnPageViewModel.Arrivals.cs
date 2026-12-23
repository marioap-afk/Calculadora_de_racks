using System;
using System.Collections.Generic;
using System.Linq;
using RackCad.Application.StructuralSections;
using RackCad.Application.Systems.SteelBeams;
using RackCad.Application.Systems.SteelColumns;
using RackCad.Domain.Systems.SteelBeams;
using RackCad.Domain.Systems.SteelColumns;

namespace RackCad.UI.VentanaRackCad
{
    /// <summary>
    /// «Vigas que recibe»: each beam that arrives, which is a beam template of the drawing or only a section of the catalog, and what the column has for it. The column keeps a copy of
    /// the beam of when it was chosen; the page says when its template is not that any more.
    /// </summary>
    public sealed partial class SteelColumnPageViewModel
    {
        private StructuralSectionCatalog _choicesOf;
        private IReadOnlyList<(string Id, string Name)> _angles = Array.Empty<(string, string)>();
        private IReadOnlyList<(string Id, string Name)> _beamSections = Array.Empty<(string, string)>();
        private IReadOnlyList<SteelBeamTemplate> _beams; // the beam templates of the drawing; null while they were not read

        private void ReadChoices()
        {
            if (ReferenceEquals(_choicesOf, _catalog)) return;
            _choicesOf = _catalog;
            IReadOnlyList<(string, string)> Of(params StructuralSectionFamily[] families) => StructuralSectionSearch.Choices(_catalog, families).Select(choice => (choice.Id.Value, choice.Designation)).ToArray();
            _angles = Of(StructuralSectionFamily.Angle);
            _beamSections = Of(StructuralSectionFamily.W, StructuralSectionFamily.S, StructuralSectionFamily.Channel, StructuralSectionFamily.HssRectangular);
        }

        // The options of the catalog, and the one the column has when it is not among them.
        internal static IEnumerable<(string, string)> Offered(IReadOnlyList<(string Id, string Name)> choices, string id) => id == null || choices.Any(choice => choice.Id == id) ? choices : choices.Append((id, id));

        private void TakeBeams(IReadOnlyList<SteelBeamTemplate> beams)
        {
            _beams = beams;
            Refresh();
        }

        private SteelBeamTemplate TemplateOf(SteelColumnArrival arrival) => arrival.BeamTemplateId == null ? null : _beams?.FirstOrDefault(template => SteelColumnTemplates.SameId(template.Id, arrival.BeamTemplateId));

        private string SectionNameOf(SteelBeamContent beam) => _parts?.NameOf(beam?.SectionId) ?? beam?.SectionId ?? string.Empty;

        private string BeamNameOf(SteelColumnArrival arrival) => arrival.BeamTemplateId != null ? TemplateOf(arrival)?.Name ?? arrival.BeamTemplateName : SectionNameOf(arrival.Beam);

        internal static string NameOf(SteelColumnArrivalKind kind) => kind switch
        {
            SteelColumnArrivalKind.Seat => "Ángulo de asiento",
            SteelColumnArrivalKind.ShearTab => "Placa de cortante",
            SteelColumnArrivalKind.Bracket => "Ménsula",
            SteelColumnArrivalKind.FlangePlates => "Placas en los patines",
            SteelColumnArrivalKind.BeamPlate => "Barrenos para la placa de la viga",
            _ => "Barrenos para los ángulos de la viga",
        };

        // «V-1, patín derecho, a 225": barrenos de su placa».
        private string TextOfArrival(int at)
        {
            var one = Content.Arrivals[at];
            var kind = one.Kind switch { SteelColumnArrivalKind.BeamPlate => "barrenos de su placa", SteelColumnArrivalKind.BeamAngles => "barrenos de sus ángulos", _ => NameOf(one.Kind) };
            return BeamNameOf(one) + (SectionNow == null ? string.Empty : ", " + SectionNow.Room(one.Face).Name) + ", a " + Near(_parts?.HeightOf(one.From, one.At) ?? one.At) + ": " + char.ToLowerInvariant(kind[0]) + kind.Substring(1);
        }

        private IEnumerable<MezzanineBlock> ArrivalBlocks()
        {
            ReadChoices();
            var count = Content.Arrivals.Count;
            var key = "viga" + _arrival + "/";
            SteelColumnArrival One() => _arrival < Content.Arrivals.Count ? Content.Arrivals[_arrival] : SteelColumnEditing.NewArrival(_column.Height, _catalog);
            void ChangeOne(Func<SteelColumnArrival, SteelColumnArrival> change) => ChangeContent(content => content with { Arrivals = With(content.Arrivals, _arrival, change) });
            // Another beam: what was remembered, and the sizes being written, were for the one before.
            void ChangeBeam(Func<SteelColumnArrival, SteelColumnArrival> change)
            {
                Forget(key);
                ChangeOne(change);
            }

            if (count == 0) yield return new MezzanineNote("Esta columna no recibe vigas.");
            yield return Groups("Viga que llega", "Agregar una viga", count, () => Content.Arrivals.Count, TextOfArrival, () => _arrival, at => _arrival = at,
                () => ChangeContent(content => content with { Arrivals = content.Arrivals.Append(SteelColumnEditing.NewArrival(_column.Height, _catalog)).ToArray() }), at =>
                {
                    Forget("viga");
                    var stiffeners = Content.Stiffeners.Count;
                    ChangeContent(content => SteelColumnEditing.WithoutArrival(content, at));
                    if (Content.Stiffeners.Count == stiffeners) return;
                    Forget("atiesador"); // the ones that followed it went with it
                    Refresh();
                });
            if (count == 0) yield break;

            var own = One();
            yield return Title("La viga que llega");
            yield return new MezzanineFields(BeamCells(own, One, ChangeOne, ChangeBeam).ToArray());
            if (_beams == null) yield return new MezzanineNote("Todavía no se leen las plantillas de viga del dibujo.");
            else if (TemplateOf(own) is { } newest && !newest.Content.Equals(own.Beam))
            {
                yield return new MezzanineNote(() => "La plantilla «" + BeamNameOf(One()) + "» cambió desde que se eligió: esta columna sigue con la de antes.");
                yield return new MezzanineFields(new MezzanineButtons(new MezzanineButton("Traer la plantilla de viga como está ahora", "Traer la de ahora",
                    () => ChangeBeam(one => TemplateOf(one) is { } template ? SteelColumnEditing.WithNewest(one, template, _catalog) : one))).With(string.Empty, Whole));
            }

            yield return new MezzanineNote(() => (IsOfFrame ? "Es la viga del marco. " : string.Empty) + "Con la altura de arriba de la viga salen las demás: el asiento, los barrenos y los atiesadores.");
            yield return new MezzanineFields(MezzanineList.Of("Lo que lleva la columna para la viga", SteelColumnEditing.KindsFor(own, _catalog).Select(kind => (kind, NameOf(kind))), () => new[] { One().Kind }, kind =>
            {
                // What it was before comes back when it is that again.
                _remembered[key + One().Kind] = One();
                var had = _remembered.TryGetValue(key + kind, out var before) ? (SteelColumnArrival)before : null;
                ChangeOne(one => had != null ? one with { Kind = kind, Seat = had.Seat, Tab = had.Tab, Bracket = had.Bracket, FlangePlates = had.FlangePlates } : SteelColumnEditing.WithKind(one, kind, _catalog));
            }).With("La columna lleva", Whole));
            var blocks = own.Kind switch
            {
                SteelColumnArrivalKind.Seat => SeatBlocks(key, () => One().Seat ?? new SteelColumnSeat(), change => ChangeOne(one => one.Seat == null ? one : one with { Seat = change(one.Seat) })),
                SteelColumnArrivalKind.ShearTab => TabBlocks(key, () => One().Tab ?? new SteelColumnTab(), change => ChangeOne(one => one.Tab == null ? one : one with { Tab = change(one.Tab) })),
                SteelColumnArrivalKind.FlangePlates => FlangePlatesBlocks(key, () => One().FlangePlates ?? new SteelColumnFlangePlates(), change => ChangeOne(one => one.FlangePlates == null ? one : one with { FlangePlates = change(one.FlangePlates) }))
                    .Concat(TabBlocks(key + "alma/", () => One().Tab ?? new SteelColumnTab(), change => ChangeOne(one => one.Tab == null ? one : one with { Tab = change(one.Tab) }), "La placa del alma", "Los barrenos del alma")),
                SteelColumnArrivalKind.Bracket => BracketBlocks(key, () => One().Bracket ?? new SteelColumnBracket(), change => ChangeOne(one => one.Bracket == null ? one : one with { Bracket = change(one.Bracket) })),
                _ => new MezzanineBlock[] { new MezzanineNote(HolesOfBeamText) },
            };
            foreach (var block in blocks) yield return block;
        }

        // Which beam it is, with which end it arrives, and where.
        private IEnumerable<MezzanineCell> BeamCells(SteelColumnArrival own, Func<SteelColumnArrival> get, Action<Func<SteelColumnArrival, SteelColumnArrival>> change, Action<Func<SteelColumnArrival, SteelColumnArrival>> changeBeam)
        {
            var beams = (_beams ?? Array.Empty<SteelBeamTemplate>()).Select(template => (template.Id, template.Name + " · " + SectionNameOf(template.Content))).Prepend((string.Empty, "Un perfil del catálogo")).ToList();
            if (own.BeamTemplateId != null && TemplateOf(own) == null) beams.Add((own.BeamTemplateId, own.BeamTemplateName + " · " + SectionNameOf(own.Beam) + (_beams == null ? string.Empty : " (no está en el dibujo)")));
            yield return MezzanineList.Of("Viga o plantilla que llega", beams, () => new[] { TemplateOf(get())?.Id ?? get().BeamTemplateId ?? string.Empty }, id => changeBeam(one =>
                _beams?.FirstOrDefault(template => template.Id == id) is { } template ? SteelColumnEditing.WithBeam(one, template.Content, template, _catalog)
                    : id.Length == 0 ? SteelColumnEditing.WithBeam(one, SteelColumnEditing.BeamOf(one.Beam.SectionId), null, _catalog) : one)).With("Viga", own.BeamTemplateId == null ? Half : Whole);
            if (own.BeamTemplateId == null)
                yield return MezzanineList.Of("Perfil de la viga que llega", Offered(_beamSections, own.Beam.SectionId), () => new[] { get().Beam.SectionId },
                    id => changeBeam(one => SteelColumnEditing.WithBeam(one, SteelColumnEditing.BeamOf(id), null, _catalog))).With("Perfil", Half);
            if (!Equals(own.Beam.Left, own.Beam.Right))
                yield return MezzanineList.Of("Extremo con el que llega la viga", new[] { (false, "Su extremo izquierdo"), (true, "Su extremo derecho") }, () => new[] { get().AtRightEnd },
                    isRight => changeBeam(one => SteelColumnEditing.WithEnd(one, isRight, _catalog))).With("Llega con", Whole);
            yield return MezzanineList.Of("A dónde llega la viga", (SectionNow?.Rooms ?? Array.Empty<SteelColumnRoom>()).Select(room => (room.Face, char.ToUpperInvariant(room.Name[0]) + room.Name.Substring(1))), () => new[] { get().Face },
                face => change(one => one with { Face = face })).With("Llega a", Whole);
            var height = HeightAt("Arriba de la viga, a", "Altura de la viga que llega", () => (get().From, get().At), (from, at) => change(one => one with { From = from, At = at })).ToArray();
            // From the top, it says how much the column goes on over the beam; from the bottom, it is where the frame has it.
            if (IsOfFrame && own.From == SteelColumnFrom.Bottom) height[0] = new MezzanineText(() => Near(get().At) + ", la da el marco").With("Arriba de la viga, a", Half);
            foreach (var cell in height) yield return cell;
        }

        // What the holes of the column come from.
        private string HolesOfBeamText()
        {
            if (_parts?.ArrivalAt(_arrival) is not { } placed) return string.Empty;
            var holes = placed.Holes.Count + (placed.Holes.Count == 1 ? " barreno" : " barrenos") + (placed.Holes.Count == 0 ? string.Empty : " Ø " + SteelBeamNumbers.Inches(placed.Holes[0].Width));
            if (placed.Arrival.Kind == SteelColumnArrivalKind.BeamPlate) return "Salen de la placa de la viga: " + holes + ". Se cambian en la viga, no aquí.";
            var angles = placed.Beam.EndAt(placed.Arrival.AtRightEnd).Angles;
            return "Salen de los ángulos de la viga: " + holes + (angles?.Rows > 1 ? " cada " + SteelBeamNumbers.Inches(angles.Pitch) : string.Empty) + ". Los ángulos son de la viga y se cuentan en ella.";
        }

        // ------------------------------------------------------------------ what the column has for it

        private IEnumerable<MezzanineBlock> SeatBlocks(string key, Func<SteelColumnSeat> get, Action<Func<SteelColumnSeat, SteelColumnSeat>> change)
        {
            // Another leg out: the holes stay on it.
            SteelColumnSeat Within(SteelColumnSeat seat) => _parts?.LegsOf(seat.SectionId) is not { } legs ? seat : seat with { FromColumn = Math.Max(0.0625, Math.Min(seat.FromColumn, (seat.LongLegUp ? legs.Short : legs.Long) - 1.5)) };
            var angle = new List<MezzanineCell>
            {
                MezzanineList.Of("Ángulo de asiento", Offered(_angles, get().SectionId), () => new[] { get().SectionId }, id => change(one => Within(one with { SectionId = id }))).With("Ángulo", Half),
                Measure("Largo", "Largo del asiento", () => get().Length, value => change(one => one with { Length = value }), 0.5),
            };
            var hasLong = _parts?.LegsOf(get().SectionId) is { } both && both.Long > both.Short + 1e-6;
            if (hasLong)
                angle.Add(MezzanineList.Of("Ala del asiento contra la columna", new[] { (true, "El ala larga"), (false, "El ala corta") }, () => new[] { get().LongLegUp }, isLong => change(one => Within(one with { LongLegUp = isLong }))).With("Contra la columna", Half));
            angle.Add(MezzanineList.Of("Cómo va el asiento a la columna", new[] { (false, "Soldado en taller"), (true, "Atornillado") }, () => new[] { get().IsBolted }, isBolted => change(one => one with { IsBolted = isBolted })).With("A la columna va", hasLong ? Half : Whole));
            angle.Add(new MezzanineCheck("Cartabón debajo del asiento", "Cartabón debajo", () => new[] { get().StiffenerThickness != null }, has => change(one => one with { StiffenerThickness = has ? 0.375 : null })).With(string.Empty, Whole));
            if (get().StiffenerThickness != null) angle.AddRange(Thickness(key + "cartabon", "Espesor del cartabón del asiento", () => get().StiffenerThickness ?? 0.375, value => change(one => one with { StiffenerThickness = value })));
            yield return Title("El ángulo de asiento");
            yield return new MezzanineFields(angle.ToArray());
            foreach (var block in RestBlocks(key, "del asiento", () => (get().HoleDiameter, get().Gage, get().FromColumn), (diameter, gage, from) => change(one => one with { HoleDiameter = diameter, Gage = gage, FromColumn = from }))) yield return block;
            yield return new MezzanineFields(new MezzanineCheck("Ángulo arriba de la viga", "Ángulo de arriba, " + SteelColumnParts.TopAngleName, () => new[] { get().HasTopAngle }, has => change(one => one with { HasTopAngle = has })).With(string.Empty, Whole));
            yield return new MezzanineNote("El de arriba no carga: evita que la viga se voltee. También puede ir a un lado.");
        }

        // The two holes of the flange of the beam that rests on a seat or on a bracket.
        private IEnumerable<MezzanineBlock> RestBlocks(string key, string of, Func<(double Diameter, double Gage, double From)> get, Action<double, double, double> set)
        {
            var holes = Diameter(key + "barreno", "Diámetro", "Diámetro de los barrenos " + of, () => get().Diameter, value => set(value, get().Gage, get().From)).ToList();
            holes.Add(Measure("Gramil", "Gramil de los barrenos " + of, () => get().Gage, value => set(get().Diameter, value, get().From), 0.0625));
            holes.Add(Measure("De la columna", "De la columna a los barrenos " + of, () => get().From, value => set(get().Diameter, get().Gage, value), 0.0625));
            yield return Title("Los barrenos de la viga");
            yield return new MezzanineFields(holes.ToArray());
        }

        private IEnumerable<MezzanineBlock> FlangePlatesBlocks(string key, Func<SteelColumnFlangePlates> get, Action<Func<SteelColumnFlangePlates, SteelColumnFlangePlates>> change)
        {
            const double Edge = 1.5; // past the last row
            static SteelColumnFlangePlates Long(SteelColumnFlangePlates one) => one with { Reach = one.FromColumn + (one.Rows - 1) * one.Pitch + Edge };
            // A plate as long as its rows need goes on being so.
            SteelColumnFlangePlates Again(SteelColumnFlangePlates was, SteelColumnFlangePlates now) => Math.Abs(Long(was).Reach - was.Reach) < 1e-6 ? Long(now) : now;
            var plate = new List<MezzanineCell>
            {
                Measure("Ancho", "Ancho de las placas de los patines", () => get().Width, value => change(one => one with { Width = value }), 0.5),
                Measure("Salen de la columna", "Lo que salen las placas de los patines", () => get().Reach, value => change(one => one with { Reach = value }), 0.5),
            };
            plate.AddRange(Thickness(key + "patin", "Espesor de las placas de los patines", () => get().Thickness, value => change(one => one with { Thickness = value })));
            plate.Add(Measure("Holgura sobre la viga", "Holgura sobre la viga", () => get().Shim, value => change(one => one with { Shim = value }), 0, SteelColumnRules.MostShim, Whole));
            yield return Title("Las placas de los patines");
            yield return new MezzanineFields(plate.ToArray());
            yield return new MezzanineNote("Son dos, iguales. La de abajo va pegada a la viga; la holgura queda arriba para que la viga entre, y se llena con una lámina que no se cuenta.");

            var holes = Diameter(key + "patin-barreno", "Diámetro", "Diámetro de los barrenos de los patines", () => get().HoleDiameter, value => change(one => one with { HoleDiameter = value })).ToList();
            holes.AddRange(Rows("Filas", "Filas de las placas de los patines", () => get().Rows, value => change(one => Again(one, one with { Rows = value })), () => get().Pitch, value => change(one => Again(one, one with { Pitch = value }))));
            holes.Add(Measure("Gramil", "Gramil de los barrenos de los patines", () => get().Gage, value => change(one => one with { Gage = value }), 0.0625));
            holes.Add(Measure("La primera, de la columna", "De la columna a la primera fila de los patines", () => get().FromColumn, value => change(one => Again(one, one with { FromColumn = value })), 0.0625));
            yield return Title("Los barrenos de los patines");
            yield return new MezzanineFields(holes.ToArray());
        }

        private IEnumerable<MezzanineBlock> TabBlocks(string key, Func<SteelColumnTab> get, Action<Func<SteelColumnTab, SteelColumnTab>> change, string title = "La placa", string holesTitle = "Los barrenos")
        {
            var plate = new List<MezzanineCell>
            {
                Measure("Ancho", "Ancho de la placa de cortante", () => get().Width, value => change(one => one with { Width = value }), 0.5),
                Measure("Alto", "Alto de la placa de cortante", () => get().Height, value => change(one => one with { Height = value }), 0.5),
            };
            plate.AddRange(Thickness(key + "placa", "Espesor de la placa de cortante", () => get().Thickness, value => change(one => one with { Thickness = value })));
            plate.AddRange(OrOwn("Altura", "Altura de la placa de cortante", "Centrada en la viga", () => get().Top, value => change(one => one with { Top = value }),
                () => Math.Max(0, Math.Round(((_parts?.ArrivalAt(_arrival)?.Beam.Section.Height ?? get().Height) - get().Height) / 2 * 8) / 8), 0).Select((cell, at) => at == 0 ? cell : cell.With("Desde arriba (in)")));
            yield return Title(title);
            yield return new MezzanineFields(plate.ToArray());

            var holes = Diameter(key + "barreno", "Diámetro", "Diámetro de los barrenos de la placa de cortante", () => get().HoleDiameter, value => change(one => one with { HoleDiameter = value })).ToList();
            // With more rows, or less, the plate is as tall as they need.
            holes.AddRange(Rows("Filas", "Filas de la placa de cortante", () => get().Rows, value => change(one => one with { Rows = value, Height = 2 * one.FirstRow + (value - 1) * one.Pitch }), () => get().Pitch, value => change(one => one with { Pitch = value })));
            holes.Add(Measure("Orilla de arriba", "Orilla de arriba de la placa de cortante", () => get().FirstRow, value => change(one => one with { FirstRow = value }), 0.0625));
            holes.Add(Measure("De la columna", "De la columna a los barrenos de la placa de cortante", () => get().FromColumn, value => change(one => one with { FromColumn = value }), 0.0625));
            yield return Title(holesTitle);
            yield return new MezzanineFields(holes.ToArray());
        }

        private IEnumerable<MezzanineBlock> BracketBlocks(string key, Func<SteelColumnBracket> get, Action<Func<SteelColumnBracket, SteelColumnBracket>> change)
        {
            var plate = new List<MezzanineCell>
            {
                Measure("Ancho", "Ancho de la ménsula", () => get().Width, value => change(one => one with { Width = value }), 0.5),
                Measure("Sale de la columna", "Lo que sale la ménsula", () => get().Reach, value => change(one => one with { Reach = value }), 0.5),
            };
            plate.AddRange(Thickness(key + "placa", "Espesor de la ménsula", () => get().Thickness, value => change(one => one with { Thickness = value })));
            yield return Title("La placa");
            yield return new MezzanineFields(plate.ToArray());

            var ribs = Rows("Cuántos", "Cartabones de la ménsula", () => get().Ribs, value => change(one => one with { Ribs = value }), () => get().RibSpacing, value => change(one => one with { RibSpacing = value }), 4).ToList();
            ribs.Add(Measure("Alto", "Alto de los cartabones de la ménsula", () => get().RibHeight, value => change(one => one with { RibHeight = value }), 0.25, width: Whole));
            ribs.AddRange(Thickness(key + "cartabon", "Espesor de los cartabones de la ménsula", () => get().RibThickness, value => change(one => one with { RibThickness = value })));
            yield return Title("Sus cartabones");
            yield return new MezzanineFields(ribs.ToArray());
            foreach (var block in RestBlocks(key, "de la ménsula", () => (get().HoleDiameter, get().Gage, get().FromColumn), (diameter, gage, from) => change(one => one with { HoleDiameter = diameter, Gage = gage, FromColumn = from }))) yield return block;
            yield return new MezzanineFields(new MezzanineCheck("Ángulo arriba de la viga", "Ángulo de arriba, " + SteelColumnParts.TopAngleName, () => new[] { get().HasTopAngle }, has => change(one => one with { HasTopAngle = has })).With(string.Empty, Whole));
        }
    }
}
