using System;
using System.Collections.Generic;
using System.Linq;
using RackCad.Application.Systems.SteelBeams;
using RackCad.Application.Systems.SteelColumns;
using RackCad.Application.Systems.SteelFrames;
using RackCad.Domain.Systems.SteelFrames;
using static RackCad.UI.VentanaRackCad.SteelColumnPageViewModel;

namespace RackCad.UI.VentanaRackCad
{
    /// <summary>
    /// «Uniones»: how the beam is joined to the column of the side shown, and everything of it. The holes two pieces share are one measure here. A measure RackCad proposes for its beam
    /// and its column is kept only when it is written; emptied, it is proposed again.
    /// </summary>
    public sealed partial class SteelFramePageViewModel
    {
        private const double LeastPart = 0.0625;

        /// <summary>The joint of the side shown, with every measure.</summary>
        private SteelFrameJoint Joint => _parts?.SideAt(_isRight).Joint ?? Side.Joint;

        private void ChangeJoint(Func<SteelFrameJoint, SteelFrameJoint> change) => Change(frame => SteelFrameEditing.With(frame, _isRight, _same.Joints, side => side with { Joint = change(side.Joint) }));

        private void ChangePlate(Func<SteelFrameEndPlate, SteelFrameEndPlate> change) => ChangeJoint(joint => joint.EndPlate == null ? joint : joint with { EndPlate = change(joint.EndPlate) });

        private void ChangeHaunch(Func<SteelFrameHaunch, SteelFrameHaunch> change) => ChangePlate(plate => plate.Haunch == null ? plate : plate with { Haunch = change(plate.Haunch) });

        private void ChangePlates(Func<SteelFrameFlangePlates, SteelFrameFlangePlates> change) => ChangeJoint(joint => joint.FlangePlates == null ? joint : joint with { FlangePlates = change(joint.FlangePlates) });

        private void ChangeTab(Func<SteelFrameTab, SteelFrameTab> change) => ChangeJoint(joint => joint.Tab == null ? joint : joint with { Tab = change(joint.Tab) });

        private void ChangeSeat(Func<SteelFrameSeat, SteelFrameSeat> change) => ChangeJoint(joint => joint.Seat == null ? joint : joint with { Seat = change(joint.Seat) });

        private void ChangeBracket(Func<SteelFrameBracket, SteelFrameBracket> change) => ChangeJoint(joint => joint.Bracket == null ? joint : joint with { Bracket = change(joint.Bracket) });

        private void ChangeAngles(Func<SteelFrameWebAngles, SteelFrameWebAngles> change) => ChangeJoint(joint => joint.Angles == null ? joint : joint with { Angles = change(joint.Angles) });

        private void ChangeOver(Func<SteelFrameOver, SteelFrameOver> change) => ChangeJoint(joint => joint.Over == null ? joint : joint with { Over = change(joint.Over) });

        // ------------------------------------------------------------------ which one it is

        // The joints in their three groups, said in each one.
        private static IEnumerable<(SteelFrameJointKind, string)> JointOptions() => SteelFrameJoints.Groups.SelectMany(group => group.Kinds)
            .Select(kind => (kind, (SteelFrameJoints.IsOver(kind) ? string.Empty : SteelFrameJoints.IsRigid(kind) ? "Rígida · " : "Deja girar · ") + SteelFrameJoints.LabelOf(kind)));

        private MezzanineCell JointList(bool isRight, string label, string name) =>
            MezzanineList.Of(name, JointOptions(), () => new[] { Content.SideAt(isRight).Joint.Kind }, kind => SetKind(isRight, kind)).With(label, Whole);

        // Another joint: the one there was comes back when it is that again; between the two that go over the column, what they share goes on.
        private void SetKind(bool isRight, SteelFrameJointKind kind)
        {
            var had = Content.SideAt(isRight).Joint;
            string Key(SteelFrameJointKind of) => OfJoints + "tipo/" + isRight + "/" + of;
            _customSizes.RemoveWhere(key => key.StartsWith(OfJoints, StringComparison.Ordinal));
            _remembered[Key(had.Kind)] = had;
            var isShared = SteelFrameJoints.IsOver(had.Kind) && SteelFrameJoints.IsOver(kind);
            var joint = !isShared && _remembered.TryGetValue(Key(kind), out var before) ? (SteelFrameJoint)before : SteelFrameJoints.WithKind(had, kind);
            Change(frame => SteelFrameEditing.With(frame, isRight, _same.Joints, side => side with { Joint = joint }));
        }

        private IEnumerable<MezzanineBlock> JointBlocks()
        {
            yield return new MezzanineFields(Sides("Unión con la columna", "Unión con la columna"), Check("Las dos uniones iguales", "Las dos iguales", () => _same.Joints, SetSameJoints), JointList(_isRight, "La unión es", "Tipo de unión"));
            yield return new MezzanineNote(() => SteelFrameJoints.AboutOf(Side.Joint.Kind));
            var key = OfJoints + (_same.Joints || !_isRight ? "A/" : "B/") + Side.Joint.Kind + "/";
            foreach (var block in Side.Joint.Kind switch
            {
                SteelFrameJointKind.HaunchPlate or SteelFrameJointKind.EndPlate => EndPlateBlocks(key),
                SteelFrameJointKind.FlangePlates => FlangePlateBlocks(key),
                SteelFrameJointKind.Seat => SeatBlocks(key),
                SteelFrameJointKind.Bracket => BracketBlocks(key),
                SteelFrameJointKind.ShearTab => TabBlocks(key).Concat(new MezzanineBlock[] { Title("La viga"), new MezzanineFields(Gap()), new MezzanineNote(GapOfBeam) }),
                SteelFrameJointKind.WebAngles => AngleBlocks(key),
                _ => OverBlocks(key),
            }) yield return block;
            if (!SteelFrameJoints.IsEndPlate(Side.Joint.Kind)) yield return new MezzanineNote("Lo que no escribes lo propone RackCad para su viga y su columna. Si borras una medida tuya, vuelve la propuesta.");

            if (_parts == null) yield break;
            yield return Title("Quién lleva qué");
            (IReadOnlyList<string> OfBeam, IReadOnlyList<string> OfColumn) Pieces() => _parts == null ? (Array.Empty<string>(), Array.Empty<string>()) : SteelFrameSums.PiecesOf(_parts, _parts.SideAt(_isRight));
            yield return new MezzanineTable(new[] { ("Lleva la viga", 163.0), ("Lleva la columna", 163) }, new[]
            {
                new MezzanineTableRow(new MezzanineText(() => Listed(Pieces().OfBeam, "Nada: solo se corta.")), new MezzanineText(() => Listed(Pieces().OfColumn, "Nada."))),
            });
            if (!SteelFrameJoints.IsOver(Side.Joint.Kind)) yield break;
            yield return Title("Lo que cambia solo");
            foreach (var block in BeamSum().Concat(ColumnSum(_isRight, _same.AreAll ? "Cada columna" : "La columna " + (_isRight ? "B" : "A")))) yield return block;
        }

        // ------------------------------------------------------------------ what several of them have

        private const string Once = "Son los mismos en las dos piezas: se escriben una sola vez.";

        private const string GapOfBeam = "Entre la punta de la viga y la columna.";

        private MezzanineCell Gap() => Measure("Holgura", "Holgura de la unión", () => Side.Joint.Gap, value => ChangeJoint(joint => joint with { Gap = value }), 0, 12, Whole);

        // A measure RackCad proposes until it is written.
        private static MezzanineCell Proposed(string label, string name, Func<double?> get, Action<double?> set, double width = Half, double least = LeastPart) =>
            new SteelBeamMeasure(name, () => get() ?? 0, value => set(value), least, SteelBeamRules.MostMeasure) { WhenEmptied = () => set(null) }.With(label + " (in)", width);

        // How many rows of holes, proposed, and how far apart.
        private static IEnumerable<MezzanineCell> ProposedRows(string name, Func<int?> get, Action<int?> set, Func<double> pitch, Action<double> setPitch)
        {
            var isMany = get() > 1;
            yield return new SteelBeamMeasure(name, () => get() ?? 0, value => set((int)value), 1, SteelBeamRules.MostCount, isWhole: true) { WhenEmptied = () => set(null) }.With("Filas", isMany ? Half : Whole);
            if (isMany) yield return Measure("Cada", name + ", cada cuánto", pitch, setPitch, LeastPart);
        }

        private IEnumerable<MezzanineBlock> StiffenerBlocks(string key, string where)
        {
            // A tube has nowhere to put them. The ones the other side has, when the two joints are the same, stay in the frame.
            if (_parts?.SideAt(_isRight).Section.TakesStiffeners == false)
            {
                yield return Title("En la columna");
                yield return new MezzanineNote("Un tubo no lleva atiesadores: su pared recibe la viga, y eso lo revisa quien calcula.");
                yield break;
            }

            var cells = new List<MezzanineCell>
            {
                Check("Atiesadores frente a la viga", "Atiesadores frente a la viga", () => Side.Joint.StiffenerThickness != null,
                    has => SetStiffeners(key, has)),
            };
            if (Side.Joint.StiffenerThickness != null) cells.AddRange(StiffenerThickness(key, "Espesor de los atiesadores de la columna"));
            yield return Title("En la columna");
            yield return new MezzanineFields(cells.ToArray());
            if (Side.Joint.StiffenerThickness != null) yield return new MezzanineNote(where);
        }

        private void SetStiffeners(string key, bool has)
        {
            var thickness = Again(key + "atiesadores", has, Side.Joint.StiffenerThickness, () => SteelFrameJoints.New(Side.Joint.Kind).StiffenerThickness);
            ChangeJoint(joint => joint with { StiffenerThickness = thickness });
        }

        private IEnumerable<MezzanineCell> StiffenerThickness(string key, string name) =>
            Thickness(key + "atiesador", name, () => Side.Joint.StiffenerThickness ?? 0, value => ChangeJoint(joint => joint with { StiffenerThickness = value }));

        private bool GoesOn => Side.Top.GoesOn;

        // ------------------------------------------------------------------ against the flange of the column

        private IEnumerable<MezzanineBlock> EndPlateBlocks(string key)
        {
            SteelFrameEndPlate One() => Side.Joint.EndPlate ?? new SteelFrameEndPlate();
            var hasHaunch = One().Haunch != null;
            var plate = new List<MezzanineCell>();
            if (hasHaunch) plate.Add(Measure("Sube sobre la viga", "Lo que sube la placa de extremo", () => One().Above, value => ChangePlate(one => one with { Above = value }), width: Whole));
            else
            {
                double Again3(string side, bool has, double now) => Again(key + side, has, now > 0 ? now : (double?)null, () => 3) ?? 0;
                plate.Add(MezzanineList.Of("Hasta dónde va la placa de extremo", new[] { ((false, false), "Al ras de la viga"), ((true, false), "Extendida arriba"), ((false, true), "Extendida abajo"), ((true, true), "Extendida arriba y abajo") },
                    () => new[] { (One().Above > 0, One().Below > 0) }, goes =>
                    {
                        var (above, below) = (Again3("sube", goes.Item1, One().Above), Again3("baja", goes.Item2, One().Below));
                        ChangePlate(one => one with { Above = above, Below = below });
                    }).With("Va", Whole));
                var isBoth = One().Above > 0 && One().Below > 0;
                if (One().Above > 0) plate.Add(Measure("Sube", "Lo que sube la placa de extremo", () => One().Above, value => ChangePlate(one => one with { Above = value }), LeastPart, width: isBoth ? Half : Whole));
                if (One().Below > 0) plate.Add(Measure("Baja", "Lo que baja la placa de extremo", () => One().Below, value => ChangePlate(one => one with { Below = value }), LeastPart, width: isBoth ? Half : Whole));
            }

            plate.AddRange(Thickness(key + "placa", "Espesor de la placa de extremo", () => One().Thickness, value => ChangePlate(one => one with { Thickness = value })));
            plate.Add(Gap());
            yield return Title("La placa de extremo");
            yield return new MezzanineFields(plate.ToArray());
            yield return new MezzanineNote(() => (_parts?.SideAt(_isRight).EndPlate is { } shape ? "Mide " + Near(shape.Width) + " × " + Near(shape.Height) + ": sale de la viga" + (hasHaunch ? " y del cartabón. " : ". ") : string.Empty)
                + "La holgura va entre la placa y la columna; en obra se rellena con calzas.");

            var holes = Diameter(key + "barreno", "Diámetro de los barrenos de la unión", () => One().HoleDiameter, value => ChangePlate(one => one with { HoleDiameter = value })).ToList();
            holes.Add(Measure("Paso", "Paso de los barrenos de la unión", () => One().Pitch, value => ChangePlate(one => one with { Pitch = value }), LeastPart));
            holes.Add(Measure("Gramil", "Gramil de los barrenos de la unión", () => One().Gage, value => ChangePlate(one => one with { Gage = value }), LeastPart));
            yield return Title("Los barrenos");
            yield return new MezzanineFields(holes.ToArray());
            yield return new MezzanineNote("Son los mismos en la placa de la viga y en el patín de la columna: se escriben una sola vez.");

            if (hasHaunch)
            {
                SteelFrameHaunch Haunch() => One().Haunch ?? new SteelFrameHaunch(0, 0, 0, 0);
                var haunch = new List<MezzanineCell>
                {
                    Measure("A lo largo", "Cartabón a lo largo de la viga", () => Haunch().Along, value => ChangeHaunch(one => one with { Along = value }), 0.5),
                    Measure("Alto", "Alto del cartabón", () => Haunch().Tall, value => ChangeHaunch(one => one with { Tall = value }), 0.5),
                };
                haunch.AddRange(Thickness(key + "cartabon", "Espesor del cartabón", () => Haunch().Thickness, value => ChangeHaunch(one => one with { Thickness = value })));
                haunch.AddRange(Thickness(key + "cierre", "Espesor de la placa que cierra el cartabón", () => Haunch().PlateThickness, value => ChangeHaunch(one => one with { PlateThickness = value }), "Placa que lo cierra"));
                yield return Title("El cartabón");
                yield return new MezzanineFields(haunch.ToArray());
            }

            foreach (var block in StiffenerBlocks(key, "Arriba, " + (GoesOn ? "frente al patín de la viga" : "la tapa hace ese trabajo") + ". Abajo, frente " + (hasHaunch ? "a la placa del cartabón, que es la que empuja." : "al otro patín."))) yield return block;
        }

        private IEnumerable<MezzanineBlock> FlangePlateBlocks(string key)
        {
            SteelFrameFlangePlates One() => Side.Joint.FlangePlates ?? new SteelFrameFlangePlates();
            var plates = Thickness(key + "placa", "Espesor de las placas de los patines", () => One().Thickness, value => ChangePlates(one => one with { Thickness = value })).ToList();
            plates.Add(Proposed("Ancho", "Ancho de las placas de los patines", () => Joint.FlangePlates?.Width, value => ChangePlates(one => one with { Width = value })));
            plates.Add(Measure("Calza arriba", "Calza arriba de la viga", () => One().Shim, value => ChangePlates(one => one with { Shim = value }), 0, 12));
            plates.Add(Gap());
            yield return Title("Las placas de los patines");
            yield return new MezzanineFields(plates.ToArray());
            yield return new MezzanineNote(() => "Miden " + Near(SteelFrameJoints.LengthOf(One())) + " de largo: sale de sus barrenos. Van un poco más separadas que la viga, para que entre; la diferencia se rellena con una calza, que no se cuenta. La holgura va entre la punta de la viga y la columna.");

            var holes = Diameter(key + "barreno", "Diámetro de los barrenos de los patines", () => One().HoleDiameter, value => ChangePlates(one => one with { HoleDiameter = value })).ToList();
            holes.AddRange(Rows("Filas", "Filas de barrenos de los patines", () => One().Rows, value => ChangePlates(one => one with { Rows = value }), () => One().Pitch, value => ChangePlates(one => one with { Pitch = value }), SteelColumnRules.MostRows));
            holes.Add(Measure("De la columna", "De la columna a los barrenos de los patines", () => One().FromColumn, value => ChangePlates(one => one with { FromColumn = value }), LeastPart));
            holes.Add(Proposed("Gramil", "Gramil de los barrenos de los patines", () => Joint.FlangePlates?.Gage, value => ChangePlates(one => one with { Gage = value })));
            yield return Title("Los barrenos de los patines");
            yield return new MezzanineFields(holes.ToArray());
            yield return new MezzanineNote(Once);
            foreach (var block in TabBlocks(key)) yield return block;
            foreach (var block in StiffenerBlocks(key, GoesOn ? "Arriba y abajo, frente a las placas." : "Arriba, la placa se alarga y es también la tapa. Abajo, frente a la otra placa.")) yield return block;
        }

        private IEnumerable<MezzanineBlock> TabBlocks(string key)
        {
            SteelFrameTab One() => Side.Joint.Tab ?? new SteelFrameTab();
            // Where it is centred, to an eighth: from there it is moved.
            double Centred() => Math.Max(0, Math.Round(((_parts?.Beam.Section.Height ?? 0) - (Joint.Tab?.Height ?? 0)) / 2 * 8) / 8);
            var plate = new List<MezzanineCell>
            {
                Measure("Ancho", "Ancho de la placa de cortante", () => One().Width, value => ChangeTab(one => one with { Width = value }), 0.5),
                Proposed("Alto", "Alto de la placa de cortante", () => Joint.Tab?.Height, value => ChangeTab(one => one with { Height = value })),
            };
            plate.AddRange(Thickness(key + "cortante", "Espesor de la placa de cortante", () => One().Thickness, value => ChangeTab(one => one with { Thickness = value })));
            plate.Add(YesOrNo("Altura", "Altura de la placa de cortante", "Centrada en la viga", "Desde arriba…", () => One().Top == null, isCentred =>
            {
                var top = isCentred ? (double?)null : Centred();
                ChangeTab(one => one with { Top = top });
            }, One().Top == null ? Whole : Half));
            if (One().Top != null) plate.Add(Measure("Desde arriba de la viga", "Altura de la placa de cortante, desde arriba", () => One().Top ?? 0, value => ChangeTab(one => one with { Top = value })));
            yield return Title("La placa de cortante");
            yield return new MezzanineFields(plate.ToArray());

            var holes = Diameter(key + "cortante-barreno", "Diámetro de los barrenos de la placa de cortante", () => One().HoleDiameter, value => ChangeTab(one => one with { HoleDiameter = value })).ToList();
            holes.AddRange(ProposedRows("Filas de la placa de cortante", () => Joint.Tab?.Rows, value => ChangeTab(one => one with { Rows = value }), () => One().Pitch, value => ChangeTab(one => one with { Pitch = value })));
            holes.Add(Measure("Orilla de arriba", "Orilla de arriba de la placa de cortante", () => One().FirstRow, value => ChangeTab(one => one with { FirstRow = value }), LeastPart));
            holes.Add(Measure("De la columna", "De la columna a los barrenos de la placa de cortante", () => One().FromColumn, value => ChangeTab(one => one with { FromColumn = value }), LeastPart));
            yield return Title("Sus barrenos");
            yield return new MezzanineFields(holes.ToArray());
            yield return new MezzanineNote("Son los mismos en la placa y en el alma de la viga.");
        }

        // ------------------------------------------------------------------ the beam rests on something

        // The two holes of its lower flange, how far it stops from the column, and the angle over it.
        private IEnumerable<MezzanineBlock> RestBlocks(string key, string title, string of, Func<(double Diameter, double? Gage, double From)> get, Action<double> setDiameter, Action<double?> setGage, Action<double> setFrom, Func<bool> hasTop, Action<bool> setTop)
        {
            var cells = Diameter(key + "barreno", "Diámetro de los barrenos " + of, () => get().Diameter, setDiameter).ToList();
            cells.Add(Proposed("Gramil", "Gramil de los barrenos " + of, () => get().Gage, setGage));
            cells.Add(Measure("De la columna", "De la columna a los barrenos " + of, () => get().From, setFrom, LeastPart));
            cells.Add(Gap());
            cells.Add(Check("Ángulo de arriba", "Ángulo de arriba, " + SteelColumnParts.TopAngleName, hasTop, setTop));
            yield return Title(title);
            yield return new MezzanineFields(cells.ToArray());
            yield return new MezzanineNote(Once + " La holgura va entre la punta de la viga y la columna. El ángulo de arriba no carga: evita que la viga se voltee.");
        }

        private IEnumerable<MezzanineBlock> SeatBlocks(string key)
        {
            SteelFrameSeat One() => Side.Joint.Seat ?? new SteelFrameSeat();
            var angle = new List<MezzanineCell>
            {
                MezzanineList.Of("Ángulo de asiento", Offered(_angles, One().SectionId), () => new[] { One().SectionId }, id => ChangeSeat(one => SteelFrameEditing.WithAngle(one, id, one.LongLegUp, _catalog))).With("Ángulo", Half),
                Proposed("Largo", "Largo del asiento", () => Joint.Seat?.Length, value => ChangeSeat(one => one with { Length = value })),
            };
            var hasTwoLegs = SteelFrameEditing.HasTwoLegs(One().SectionId, _catalog);
            if (hasTwoLegs)
                angle.Add(YesOrNo("Contra la columna", "Ala del asiento contra la columna", "El ala larga", "El ala corta", () => One().LongLegUp, isLong => ChangeSeat(one => SteelFrameEditing.WithAngle(one, one.SectionId, isLong, _catalog)), Half));
            angle.Add(YesOrNo("A la columna va", "Cómo va el asiento a la columna", "Atornillado", "Soldado en taller", () => One().IsBolted, isBolted => ChangeSeat(one => one with { IsBolted = isBolted }), hasTwoLegs ? Half : Whole));
            angle.Add(Check("Cartabón debajo del asiento", "Cartabón debajo", () => One().StiffenerThickness != null, has =>
            {
                var thickness = Again(key + "cartabon-asiento", has, One().StiffenerThickness, () => 0.375);
                ChangeSeat(one => one with { StiffenerThickness = thickness });
            }));
            if (One().StiffenerThickness != null) angle.AddRange(Thickness(key + "cartabon", "Espesor del cartabón del asiento", () => One().StiffenerThickness ?? 0, value => ChangeSeat(one => one with { StiffenerThickness = value })));
            yield return Title("El ángulo de asiento");
            yield return new MezzanineFields(angle.ToArray());
            foreach (var block in RestBlocks(key, "La viga en el asiento", "del asiento", () => (One().HoleDiameter, Joint.Seat?.Gage, One().FromColumn), value => ChangeSeat(one => one with { HoleDiameter = value }), value => ChangeSeat(one => one with { Gage = value }),
                value => ChangeSeat(one => one with { FromColumn = value }), () => One().HasTopAngle, has => ChangeSeat(one => one with { HasTopAngle = has }))) yield return block;
        }

        private IEnumerable<MezzanineBlock> BracketBlocks(string key)
        {
            SteelFrameBracket One() => Side.Joint.Bracket ?? new SteelFrameBracket();
            var plate = new List<MezzanineCell>
            {
                Proposed("Ancho", "Ancho de la ménsula", () => Joint.Bracket?.Width, value => ChangeBracket(one => one with { Width = value })),
                Measure("Sale de la columna", "Lo que sale la ménsula", () => One().Reach, value => ChangeBracket(one => one with { Reach = value }), 0.5),
            };
            plate.AddRange(Thickness(key + "placa", "Espesor de la ménsula", () => One().Thickness, value => ChangeBracket(one => one with { Thickness = value })));
            yield return Title("La repisa");
            yield return new MezzanineFields(plate.ToArray());

            var ribs = new List<MezzanineCell> { Count("Cuántos", "Cartabones de la ménsula", () => One().Ribs, value => ChangeBracket(one => one with { Ribs = value }), 4, One().Ribs > 1 ? Half : Whole) };
            if (One().Ribs > 1) ribs.Add(Proposed("Cada", "Cartabones de la ménsula, cada cuánto", () => Joint.Bracket?.RibSpacing, value => ChangeBracket(one => one with { RibSpacing = value })));
            ribs.Add(Measure("Alto", "Alto de los cartabones de la ménsula", () => One().RibHeight, value => ChangeBracket(one => one with { RibHeight = value }), 0.25, width: Whole));
            ribs.AddRange(Thickness(key + "cartabon", "Espesor de los cartabones de la ménsula", () => One().RibThickness, value => ChangeBracket(one => one with { RibThickness = value })));
            yield return Title("Sus cartabones");
            yield return new MezzanineFields(ribs.ToArray());
            foreach (var block in RestBlocks(key, "La viga en la ménsula", "de la ménsula", () => (One().HoleDiameter, Joint.Bracket?.Gage, One().FromColumn), value => ChangeBracket(one => one with { HoleDiameter = value }), value => ChangeBracket(one => one with { Gage = value }),
                value => ChangeBracket(one => one with { FromColumn = value }), () => One().HasTopAngle, has => ChangeBracket(one => one with { HasTopAngle = has }))) yield return block;
        }

        private IEnumerable<MezzanineBlock> AngleBlocks(string key)
        {
            SteelFrameWebAngles One() => Side.Joint.Angles ?? new SteelFrameWebAngles();
            var hasTwoLegs = SteelFrameEditing.HasTwoLegs(One().SectionId, _catalog);
            var angles = new List<MezzanineCell>
            {
                YesOrNo("Cuántos", "Cuántos ángulos en el alma", "Dos, uno de cada lado", "Uno, al frente", () => One().AtBothSides, isBoth => ChangeAngles(one => one with { AtBothSides = isBoth }), Half),
                MezzanineList.Of("Ángulo en el alma", Offered(_angles, One().SectionId), () => new[] { One().SectionId }, id => ChangeAngles(one => one with { SectionId = id })).With("Ángulo", Half),
            };
            if (hasTwoLegs) angles.Add(YesOrNo("En el alma va", "Ala del ángulo en el alma", "El ala larga", "El ala corta", () => One().LongLegOnWeb, isLong => ChangeAngles(one => one with { LongLegOnWeb = isLong }), Half));
            angles.Add(Proposed("Alto", "Alto de los ángulos en el alma", () => Joint.Angles?.Height, value => ChangeAngles(one => one with { Height = value }), hasTwoLegs ? Half : Whole));
            angles.Add(YesOrNo("Al alma van", "Cómo van los ángulos al alma", "Atornillados", "Soldados en taller", () => One().IsBolted, isBolted => ChangeAngles(one => one with { IsBolted = isBolted }), Half));
            angles.Add(Measure("Holgura", "Holgura de la unión", () => Side.Joint.Gap, value => ChangeJoint(joint => joint with { Gap = value }), 0, 12));
            yield return Title("Los ángulos");
            yield return new MezzanineFields(angles.ToArray());
            yield return new MezzanineNote("Son piezas de la viga y se cuentan en ella, como en la página «Viga». La holgura es lo que la viga se queda corta de la cara de la columna; los ángulos sí la tocan.");

            var holes = Diameter(key + "barreno", "Diámetro de los barrenos de los ángulos", () => One().HoleDiameter, value => ChangeAngles(one => one with { HoleDiameter = value })).ToList();
            holes.AddRange(ProposedRows("Filas de los ángulos", () => Joint.Angles?.Rows, value => ChangeAngles(one => one with { Rows = value }), () => One().Pitch, value => ChangeAngles(one => one with { Pitch = value })));
            holes.Add(Measure("Orilla de arriba", "Orilla de arriba de los ángulos", () => One().FirstRow, value => ChangeAngles(one => one with { FirstRow = value }), LeastPart, width: One().IsBolted ? Whole : Half));
            holes.Add(Measure("Gramil, columna", "Gramil de los ángulos en la columna", () => One().OtherGage, value => ChangeAngles(one => one with { OtherGage = value }), LeastPart));
            if (One().IsBolted) holes.Add(Measure("Gramil, alma", "Gramil de los ángulos en el alma", () => One().WebGage, value => ChangeAngles(one => one with { WebGage = value }), LeastPart));
            yield return Title("Los barrenos");
            yield return new MezzanineFields(holes.ToArray());
            yield return new MezzanineNote("El gramil se mide desde el lomo del ángulo. " + Once);
        }

        // ------------------------------------------------------------------ the beam goes over the column

        private IEnumerable<MezzanineBlock> OverBlocks(string key)
        {
            SteelFrameOver One() => Side.Joint.Over ?? new SteelFrameOver();
            var column = _parts?.SideAt(_isRight).Section;
            yield return Title("La viga");
            yield return new MezzanineFields(Measure("Vuelo", "Vuelo de la viga", () => One().Overhang, value => ChangeOver(one => one with { Overhang = value }), width: Whole));
            yield return new MezzanineNote("Lo que sigue más allá de la columna, desde su cara de afuera. En 0 termina a su ras.");

            if (One().Bearing != null)
            {
                void ChangeBearing(Func<SteelFrameBearingPlate, SteelFrameBearingPlate> change) => ChangeOver(one => one.Bearing == null ? one : one with { Bearing = change(one.Bearing) });
                var bearing = new List<MezzanineCell>
                {
                    Proposed("A lo largo", "Placa de apoyo a lo largo", () => Joint.Over?.Bearing?.Along, value => ChangeBearing(one => one with { Along = value })),
                    Proposed("Al ancho", "Placa de apoyo al ancho", () => Joint.Over?.Bearing?.Across, value => ChangeBearing(one => one with { Across = value })),
                };
                bearing.AddRange(Thickness(key + "apoyo", "Espesor de la placa de apoyo", () => One().Bearing?.Thickness ?? 0, value => ChangeBearing(one => one with { Thickness = value })));
                yield return Title("La placa de apoyo, en la viga");
                yield return new MezzanineFields(bearing.ToArray());
                yield return new MezzanineNote("Va soldada en taller abajo de la viga. Mientras no escribas otra cosa, mide lo mismo que la de la columna.");
            }

            var cap = new List<MezzanineCell>
            {
                Proposed("A lo largo", "Tapa de la columna a lo largo", () => Joint.Over?.CapAlong, value => ChangeOver(one => one with { CapAlong = value })),
                Proposed("Al ancho", "Tapa de la columna al ancho", () => Joint.Over?.CapAcross, value => ChangeOver(one => one with { CapAcross = value })),
            };
            cap.AddRange(Thickness(key + "tapa", "Espesor de la tapa de la columna", () => One().CapThickness, value => ChangeOver(one => one with { CapThickness = value })));
            cap.Add(Check("Cartabones debajo de la tapa", "Cartabones debajo de la tapa", () => One().CapGusset != null, has =>
            {
                var gusset = Again(key + "cartabones", has, One().CapGusset, () => null);
                ChangeOver(one => !has ? one with { CapGusset = null } : gusset != null ? one with { CapGusset = gusset } : SteelFrameEditing.WithCapGusset(one, Joint, column));
            }));
            if (One().CapGusset != null)
            {
                void ChangeGusset(Func<SteelFrameCapGusset, SteelFrameCapGusset> change) => ChangeOver(one => one.CapGusset == null ? one : one with { CapGusset = change(one.CapGusset) });
                cap.Add(Measure("Alto", "Alto de los cartabones de la tapa", () => One().CapGusset?.Tall ?? 0, value => ChangeGusset(one => one with { Tall = value }), 0.5, width: Whole));
                cap.AddRange(Thickness(key + "cartabon", "Espesor de los cartabones de la tapa", () => One().CapGusset?.Thickness ?? 0, value => ChangeGusset(one => one with { Thickness = value })));
            }

            yield return Title("La tapa, o placa de asiento, en la columna");
            yield return new MezzanineFields(cap.ToArray());

            var bolts = Joint.Over?.Bolts ?? SteelFrameBolts.Inside;
            var holes = new List<MezzanineCell>
            {
                MezzanineList.Of("Dónde van los barrenos de la tapa", column?.IsTube == true
                        ? new[] { (SteelFrameBolts.Inside, "A los lados del tubo"), (SteelFrameBolts.Outside, "Adelante y atrás del tubo"), (SteelFrameBolts.Both, "En las dos partes") }
                        : new[] { (SteelFrameBolts.Inside, "Entre los patines"), (SteelFrameBolts.Outside, "Afuera de los patines"), (SteelFrameBolts.Both, "Adentro y afuera") }, () => new[] { Joint.Over?.Bolts ?? SteelFrameBolts.Inside },
                    // Without bolts out of the column, its cap does not have to go out for them.
                    place => ChangeOver(one => one with { Bolts = place, CapAlong = place == SteelFrameBolts.Inside && one.CapGusset == null ? null : one.CapAlong })).With("Van", Whole),
            };
            holes.AddRange(Diameter(key + "barreno", "Diámetro de los barrenos de la tapa", () => One().HoleDiameter, value => ChangeOver(one => one with { HoleDiameter = value })));
            if (bolts != SteelFrameBolts.Outside) holes.Add(Proposed(column?.IsTube == true ? "A los lados, cada" : "Adentro, cada", "Barrenos de la tapa adentro, cada cuánto", () => Joint.Over?.InnerSpacing, value => ChangeOver(one => one with { InnerSpacing = value })));
            if (bolts != SteelFrameBolts.Inside) holes.Add(Proposed("Afuera, cada", "Barrenos de la tapa afuera, cada cuánto", () => Joint.Over?.OuterSpacing, value => ChangeOver(one => one with { OuterSpacing = value })));
            holes.Add(Proposed("Gramil", "Gramil de los barrenos de la tapa", () => Joint.Over?.Gage, value => ChangeOver(one => one with { Gage = value }), bolts == SteelFrameBolts.Both ? Whole : Half));
            yield return Title("Los barrenos");
            yield return new MezzanineFields(holes.ToArray());
            yield return new MezzanineNote(() => One().Bearing == null ? "Son los mismos en la tapa y en el patín de abajo de la viga: se escriben una sola vez."
                : Joint.Over?.Gage / 2 >= _parts?.Beam.Section.Width / 2 ? "Son los mismos en las dos placas. Pasan a los lados del patín de la viga."
                : "Son los mismos en las dos placas y en el patín de la viga, que también se barrena.");

            var stiffeners = new List<MezzanineCell> { Check("Atiesadores sobre la columna", "Atiesadores sobre la columna", () => Side.Joint.StiffenerThickness != null, has => SetStiffeners(key, has)) };
            if (Side.Joint.StiffenerThickness != null) stiffeners.AddRange(StiffenerThickness(key, "Espesor de los atiesadores de la viga"));
            yield return Title("En la viga");
            yield return new MezzanineFields(stiffeners.ToArray());
            if (Side.Joint.StiffenerThickness != null) yield return new MezzanineNote("En su alma, de los dos lados, en línea con " + (column?.IsTube == true ? "las paredes del tubo." : "los patines de la columna."));
        }
    }
}
