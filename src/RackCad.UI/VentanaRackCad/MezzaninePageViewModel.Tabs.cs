using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using RackCad.Application.Catalogs;
using RackCad.Application.ProjectVariables;
using RackCad.Application.Systems.Mezzanine;
using RackCad.Application.Systems.Shared;
using RackCad.Domain.Systems.Mezzanine;
using RackCad.Domain.Systems.Shared;

namespace RackCad.UI.VentanaRackCad
{
    /// <summary>What each tab of the page has, but for the matrix.</summary>
    public sealed partial class MezzaninePageViewModel
    {
        /// <summary>The shortest larguero the page takes (inches).</summary>
        internal const double LeastBeam = 10;

        private static readonly (MezzanineAisleUse Value, string Label)[] AisleUses =
            { (MezzanineAisleUse.Aisle, "Pasillo"), (MezzanineAisleUse.Separator, "Separador (racks espalda con espalda)") };

        private static readonly (MezzanineAisleSupport Value, string Label)[] AisleSupports =
            { (MezzanineAisleSupport.Joists, "Entrepaños"), (MezzanineAisleSupport.Beam, "Viga IPR en cada poste") };

        private string _typeId;
        private int? _endsFloor; // the floor whose ends of aisles «Extremos y accesos» shows; null for all of them
        private (int Line, MezzanineFace Face) _railedFace; // the face of a line, by its id, whose fronts «Extremos y accesos» shows
        private IReadOnlyList<int> _railedCells; // and which of them; null for all
        private (MezzanineRack Rack, string Type, IReadOnlyList<MezzanineStackRow> Rows) _stack;

        // ------------------------------------------------------------------ when the parts of a tab are others

        private string ShapeOf(MezzanineTab tab) => tab + ":" + tab switch
        {
            MezzanineTab.Mezzanine => LinesShape + FramesShape + "/" + _rack.CellCount + UsesShape,
            MezzanineTab.Fronts => Type.Id + Type.Source + string.Join("|", Type.Sections.Select(section => section.Count)) + string.Concat(_sources.Select(set => "|" + set.Source)) + PeraltesShape,
            MezzanineTab.Floors => LinesShape + UsesShape + _rack.FloorCount + PeraltesShape,
            MezzanineTab.Frames => LinesShape + FramesShape,
            MezzanineTab.Ends => LinesShape + _rack.FloorCount + "," + _rack.CellCount + _rack.Railing.Kind + UsesShape + RailedFacesShape + string.Concat(_rack.Accesses.Select(one => "|" + one.Id + one.Name + MezzanineRules.IsAtSide(one))) + PeraltesShape,
            MezzanineTab.Bom => System.Runtime.CompilerServices.RuntimeHelpers.GetHashCode(_rack).ToString(CultureInfo.InvariantCulture), // a list that is only read
            _ => string.Empty,
        };

        private string SideShapeOf(MezzanineTab tab) => tab switch
        {
            MezzanineTab.Matrix => "M" + SelectionShape,
            MezzanineTab.Fronts => "F" + TypesShape,
            _ => string.Empty,
        };

        private string FramesShape => string.Concat(_rack.Frames.Concat(_rack.Posts).Select(frame => "|" + frame.Id + frame.Name + PostOf(frame) + PlateOf(frame) + (frame.Recipe != null))) + "/" + _rack.Frames.Count;

        // An edited cabecera says its own post and its own plate.
        private static string PostOf(MezzanineFrame frame) => (frame.Recipe?.LeftPost?.PostCatalogId ?? frame.PostId) ?? string.Empty;

        private static string PlateOf(MezzanineFrame frame) => (frame.Recipe?.LeftBasePlate?.PlateCatalogId ?? frame.PlateId) ?? string.Empty;

        private string UsesShape => "/" + string.Concat(_rack.Aisles.Select(aisle => (int)aisle.Use));

        private string TypesShape => string.Concat(_rack.Types.Select(type => "|" + type.Id + type.Name + type.Color));

        private string PeraltesShape => "/" + string.Join("|", Peraltes);

        private IReadOnlyList<MezzanineBlock> BlocksOf(MezzanineTab tab) => Wired(tab switch
        {
            MezzanineTab.Mezzanine => MezzanineBlocks(),
            MezzanineTab.Fronts => LevelBlocks(),
            MezzanineTab.Floors => FloorBlocks(),
            MezzanineTab.Frames => FrameBlocks(),
            MezzanineTab.Ends => EndBlocks(),
            MezzanineTab.Bom => BomBlocks(),
            _ => Array.Empty<MezzanineBlock>(),
        });

        private IReadOnlyList<MezzanineBlock> SideBlocksOf(MezzanineTab tab) => Wired(tab switch
        {
            MezzanineTab.Matrix => _isAisles ? AisleBlocks() : FrontBlocks(),
            MezzanineTab.Fronts => TypeBlocks(),
            _ => Array.Empty<MezzanineBlock>(),
        });

        // Whether the mezzanine can be drawn depends also on what a box could not read.
        private IReadOnlyList<MezzanineBlock> Wired(IReadOnlyList<MezzanineBlock> blocks)
        {
            foreach (var box in blocks.SelectMany(block => block.Cells).OfType<MezzanineBox>()) box.WasRead = RaiseDoor;
            return blocks;
        }

        // ------------------------------------------------------------------ «Mezzanine»

        private IReadOnlyList<MezzanineBlock> MezzanineBlocks()
        {
            var frames = _rack.Frames.Select(frame => (frame.Id, frame.Name)).ToList();
            var posts = _rack.Posts.Select(frame => (frame.Id, frame.Name)).ToList();
            var racks = Enumerable.Range(0, _rack.Lines.Count).Count(line => _rack.Lines[line].Kind == MezzanineLineKind.Rack && MezzanineRules.RackOf(_rack, line).First == line);
            MezzanineTableRow Row(MezzanineLine line)
            {
                var (id, of) = (line.Id, " de la línea " + line.Name);
                var (first, last) = MezzanineRules.RackOf(_rack, LineAt(id)); // its fondos: only the first one has what is of the whole rack
                var isFirst = LineAt(id) == first;
                (int First, int Span, int Count) Run()
                {
                    var cells = Enumerable.Range(0, _rack.CellCount).Where(cell => Line(id).Cells[cell] != null).ToList();
                    return cells.Count == 0 ? (0, 0, 0) : (cells[0], cells[cells.Count - 1] - cells[0] + 1, cells.Count);
                }

                return new MezzanineTableRow(
                    MezzanineBox.Words("Nombre" + of, () => Line(id).Name, name => ChangeLine(id, one => one with { Name = name }), most: MezzanineEditing.MaxLineName),
                    MezzanineList.Of("Qué es la línea " + line.Name, new[] { (MezzanineLineKind.Rack, "Rack"), (MezzanineLineKind.Posts, "Línea de postes") }, () => new[] { Line(id).Kind },
                        kind => Change(rack => MezzanineEditing.WithKind(rack, LineAt(id), kind)), () => first == last),
                    line.Kind == MezzanineLineKind.Posts ? new MezzanineText("no lleva", isSoft: true)
                        : !isFirst ? new MezzanineText("fondo " + (LineAt(id) - first + 1).ToString(CultureInfo.InvariantCulture) + " de " + _rack.Lines[first].Name, isSoft: true)
                        : MezzanineBox.Number("Cuántos fondos" + of, () => Fondos(id), count => Change(rack => MezzanineEditing.WithFondos(rack, new[] { LineAt(id) }, (int)count)), 1, Math.Min(MezzanineRules.MaxFondos, MezzanineRules.MaxLines - _rack.Lines.Count + last - first + 1), isWhole: true),
                    MezzanineBox.Number("Primera celda" + of, () => Run().First + 1, first => Change(rack => MezzanineEditing.WithSpan(rack, LineAt(id), (int)first - 1, Math.Max(1, Run().Span))),
                        least: 1, most: _rack.CellCount, isWhole: true),
                    MezzanineBox.Number("Frentes" + of, () => Run().Count, count => Change(rack => MezzanineEditing.WithSpan(rack, LineAt(id), Run().First, (int)count)), least: 0, most: MezzanineRules.MaxCells, isWhole: true),
                    line.Kind == MezzanineLineKind.Posts ? new MezzanineText(() => "un poste, " + MezzanineNumbers.Plain(MezzanineRules.DepthOf(_rack, LineAt(id))), isSoft: true)
                        : MezzanineBox.Number("Fondo" + of, () => Line(id).Depth, depth => ChangeLine(id, one => one with { Depth = depth }), least: LeastBeam),
                    MezzanineList.Of("Cabecera" + of, line.Kind == MezzanineLineKind.Posts ? posts : frames, () => new[] { Line(id).FrameId }, frame => ChangeLine(id, one => one with { FrameId = frame })),
                    LineAt(id) == _rack.Lines.Count - 1 ? new MezzanineText("Última", isSoft: true)
                        : MezzanineBox.Number((LineAt(id) < last ? "Separador después" : "Pasillo después") + of, () => _rack.Aisles[LineAt(id) + 1].Width, width => Change(rack => MezzanineEditing.WithAisle(rack, LineAt(id) + 1, one => one with { Width = width }))),
                    new MezzanineButtons(new[]
                    {
                        new MezzanineButton("Subir la línea " + line.Name, "Subir", () => Change(rack => MezzanineEditing.MoveLineUp(rack, LineAt(id))), () => LineAt(id) > 0),
                        new MezzanineButton("Repetir la línea " + line.Name, "Repetir", () => Change(rack => MezzanineEditing.RepeatLine(rack, LineAt(id))), () => _rack.Lines.Count + last - first < MezzanineRules.MaxLines),
                        new MezzanineButton("Quitar la línea " + line.Name, "Quitar", () => Change(rack => MezzanineEditing.RemoveLine(rack, LineAt(id))), () => _rack.Lines.Count > 1),
                    }.Skip(isFirst ? 0 : 2).ToArray()));
            }

            return new MezzanineBlock[]
            {
                new MezzanineTitle("Lo esencial"),
                new MezzanineFields(
                    MezzanineBox.Number("Celdas a lo largo", () => _rack.CellCount, cells => Change(rack => MezzanineEditing.WithCells(rack, (int)cells)), 1, MezzanineRules.MaxCells, isWhole: true).With("Celdas a lo largo"),
                    MezzanineBox.Number("Largo del larguero", () => _rack.BeamLength, length => Change(rack => rack with { BeamLength = length }), least: LeastBeam).With("Largo del larguero (in)", 135),
                    MezzanineBox.Number("Fondos de cada rack", () => Same(Racks.Select(line => (double?)Fondos(line.Id))), count => Change(rack => MezzanineEditing.WithFondos(rack,
                        Enumerable.Range(0, rack.Lines.Count).Where(line => MezzanineRules.RackOf(rack, line).First == line).ToList(), (int)count)), 1, racks == 0 ? MezzanineRules.MaxFondos : Math.Min(MezzanineRules.MaxFondos, (MezzanineRules.MaxLines - _rack.Lines.Count + Racks.Count()) / racks), isWhole: true, enabled: () => Racks.Any()).With("Fondos de cada rack"),
                    MezzanineBox.Number("Fondo de cabecera", () => _rack.Depth, depth => Change(rack => MezzanineEditing.WithDepth(rack, depth)), least: LeastBeam).With("Fondo de cabecera (in)", 135),
                    MezzanineList.Of("Cabecera de todos los racks", frames, () => Racks.Select(line => line.FrameId), frame => Change(rack => rack with
                    {
                        Lines = rack.Lines.Select(line => line.Kind == MezzanineLineKind.Rack ? line with { FrameId = frame } : line).ToArray(),
                    }), () => Racks.Any()).With("Cabecera de los racks", 200)),
                new MezzanineTitle("Líneas"),
                new MezzanineNote("Cada renglón es una línea de la planta, de arriba hacia abajo. Un rack lleva cabeceras, con los niveles de sus frentes. Una línea de postes lleva postes sueltos, con un larguero por piso y, en la planta baja, los que la arriostran."),
                new MezzanineNote("Un rack puede llevar varios fondos, como en el Selectivo: cada uno tiene su renglón, sus niveles y su cabecera, y entre uno y otro va un separador, que se mide en la columna del pasillo."),
                new MezzanineTable(new[] { ("Línea", 64.0), ("Qué es", 126), ("Cuántos fondos", 84), ("Empieza en la celda", 80), ("Frentes", 66), ("Fondo (in)", 76), ("Cabecera o poste", 176), ("Pasillo o separador al siguiente (in)", 120), ("", 190) },
                    _rack.Lines.Select(Row)),
                new MezzanineFields(new MezzanineButtons(
                    new MezzanineButton("Agregar rack", "Agregar rack", () => Change(rack => MezzanineEditing.AddLine(rack, MezzanineLineKind.Rack)), () => _rack.Lines.Count < MezzanineRules.MaxLines),
                    new MezzanineButton("Agregar línea de postes", "Agregar línea de postes", () => Change(rack => MezzanineEditing.AddLine(rack, MezzanineLineKind.Posts)), () => _rack.Lines.Count < MezzanineRules.MaxLines))),
                new MezzanineTitle("Cotas"),
                new MezzanineNote(DimensionsHint),
                new MezzanineFields(
                    MezzanineList.Of("Cotas", DimensionLevels, () => new[] { _rack.Dimensions }, detail => Change(rack => rack with { Dimensions = detail })).With("Cotas", 135),
                    DimensionsIn(DimensionViewKind.Frontal, "las frontales", "Frontales").With("Mostrar cotas en", 110),
                    DimensionsIn(DimensionViewKind.Lateral, "los cortes y laterales", "Cortes y laterales").With(string.Empty, 150),
                    DimensionsIn(DimensionViewKind.Planta, "las plantas", "Plantas").With(string.Empty, 100)),
                new MezzanineTitle("Calculado"),
                new MezzanineTable(new[] { ("", 250.0), ("", 130) }, new (string Name, Func<string> Text)[]
                {
                    ("Paso de cada celda", () => _rack.CellLengths.All(length => length == null) ? Inches(_rack.BeamLength + Grid.PostGap) : "varía"),
                    ("Largo total", () => Inches(Assembly.Length)),
                    ("Ancho total", () => Inches(Assembly.Width)),
                    ("Altura automática de las cabeceras", () => Inches(Assembly.Height)),
                    ("Piso, entre todos los pisos", () => MezzanineAreas.Text(MezzanineAreas.Total(Assembly))),
                }.Select(one => new MezzanineTableRow(new MezzanineText(one.Name), new MezzanineText(one.Text, isStrong: true, isNumber: true)))),
            };
        }

        private IEnumerable<MezzanineLine> Racks => _rack.Lines.Where(line => line.Kind == MezzanineLineKind.Rack);

        /// <summary>I-91: what each level of «Cotas» draws, under the title of the block.</summary>
        internal const string DimensionsHint =
            "Estándar: las de siempre. Mínimo: solo el largo, el ancho y la altura totales. Detallado: además, la altura de cada piso desde el suelo, a partir del Piso 2. "
            + "«Actualizar» las cambia en las vistas que ya están en el dibujo, y las que insertes salen igual.";

        // The levels of «Cotas», with the words of the other systems.
        private static readonly (DimensionDetail Value, string Label)[] DimensionLevels =
            SelectiveChoiceOffers.DimensionLevels.Select(level => (Enum.Parse<DimensionDetail>(level.Text), level.Label)).ToArray();

        // «Mostrar cotas en»: one box for each family of view (ADR-0035). With the three on again it is every family, as a mezzanine that never changed them,
        // and it is saved as one of before (I-91 §4.2).
        private MezzanineCheck DimensionsIn(DimensionViewKind kind, string where, string text) => new MezzanineCheck("Mostrar cotas en " + where, text,
            () => new[] { DimensionViewPolicy.Shows(_rack.DimensionViews, kind) },
            shows => Change(rack => rack with { DimensionViews = AsSavedBefore(DimensionViewPolicy.With(rack.DimensionViews, kind, shows)) }));

        private const DimensionViewVisibility EveryFamily = DimensionViewVisibility.Frontal | DimensionViewVisibility.Lateral | DimensionViewVisibility.Planta;

        private static DimensionViewVisibility? AsSavedBefore(DimensionViewVisibility? views) => views == EveryFamily ? null : views;

        // How many fondos the rack of a line has.
        private int Fondos(int id) => MezzanineRules.RackOf(_rack, LineAt(id)) is var (first, last) ? last - first + 1 : 1;

        private int LineAt(int id) => MezzanineViews.LineOf(_rack, id);

        private MezzanineLine Line(int id) => _rack.Lines[LineAt(id)];

        private void ChangeLine(int id, Func<MezzanineLine, MezzanineLine> change) => Change(rack => MezzanineEditing.WithLine(rack, LineAt(id), change));

        private static string Inches(double value) => MezzanineNumbers.Grouped(value) + " in";

        // ------------------------------------------------------------------ «Frentes y niveles»

        private MezzanineFrontType Type => MezzanineRules.TypeOf(_rack, _typeId);

        /// <summary>The type of front the tab shows.</summary>
        internal MezzanineFrontType ShownType => Type;

        /// <summary>Its levels and floors, from the ground up.</summary>
        internal IReadOnlyList<MezzanineStackRow> Stack
        {
            get
            {
                if (!ReferenceEquals(_stack.Rack, _rack) || _stack.Type != _typeId) _stack = (_rack, _typeId, MezzanineRules.StackOf(_rack, Grid, Type));
                return _stack.Rows;
            }
        }

        private IReadOnlyList<MezzanineBlock> TypeBlocks()
        {
            void Show(string id)
            {
                _typeId = id;
                Refresh();
            }

            void Add(MezzanineFrontType source)
            {
                var (rack, id) = MezzanineEditing.AddType(_rack, source);
                _typeId = id;
                Change(_ => rack);
            }

            return new MezzanineBlock[]
            {
                new MezzanineTitle("Tipos de frente"),
                new MezzanineFields(new MezzanineButtons(_rack.Types.Select(type => new MezzanineButton("Tipo de frente " + type.Name, type.Name, () => Show(type.Id), isPressed: () => _typeId == type.Id)
                {
                    Color = type.Color,
                    LeastWidth = 165,
                    SideText = () => MezzanineRules.TypeOf(_rack, type.Id) is MezzanineFrontType one ? MezzanineRules.UsesOf(_rack, one).ToString(CultureInfo.InvariantCulture) : string.Empty,
                }).ToArray()) { IsColumn = true }),
                new MezzanineFields(new MezzanineButtons(
                    new MezzanineButton("Nuevo tipo de frente", "Nuevo", () => Add(null)),
                    new MezzanineButton("Duplicar el tipo de frente", "Duplicar", () => Add(Type)),
                    new MezzanineButton("Quitar el tipo de frente", "Quitar", () => Change(rack => MezzanineEditing.RemoveType(rack, _typeId)), () => _rack.Types.Count > 1 && MezzanineRules.UsesOf(_rack, Type) == 0))),
                new MezzanineNote("El número dice cuántos frentes lo usan. Al cambiar un tipo, cambian todos."),
            };
        }

        private IReadOnlyList<MezzanineBlock> LevelBlocks()
        {
            var id = _typeId;
            bool IsFree() => Type.Source == null;
            MezzanineStackRow RowOf(bool isFloor, int section, int index) => Stack.First(row => row.IsFloor == isFloor && row.Section == section && row.Index == index);

            var sources = _sources.Select(set => set.Source).ToList();
            if (Type.Source != null && MezzanineSources.Find(_sources, Type.Source) == null) sources.Add(Type.Source);
            static string KeyOf(MezzanineLevelSource source) => source == null ? string.Empty : (int)source.Kind + "/" + source.Front.ToString(CultureInfo.InvariantCulture) + "/" + source.Id.ToUpperInvariant();

            var blocks = new List<MezzanineBlock>
            {
                new MezzanineFields(
                    MezzanineBox.Words("Nombre del tipo de frente", () => Type.Name, name => ChangeType(one => one with { Name = name })).With("Nombre", 170),
                    MezzanineBox.Words("Letra en la matriz", () => Type.Code, code => ChangeType(one => one with { Code = code }), most: 3).With("Letra en la matriz", 110),
                    MezzanineList.Of("Niveles tomados de", sources.Select(source => (KeyOf(source), source.Name)).Prepend((string.Empty, "Definidos aquí")),
                        () => new[] { KeyOf(MezzanineSources.Offered(_sources, Type.Source)?.Source ?? Type.Source) }, key =>
                    {
                        var set = _sources.FirstOrDefault(one => KeyOf(one.Source) == key);
                        if (set != null || key.Length == 0) Change(rack => MezzanineEditing.WithSource(rack, Grid, id, set));
                    }).With("Niveles tomados de", 300),
                    new MezzanineButtons(new MezzanineButton("Leer los niveles del dibujo", "Leer el dibujo", ReadLevels))),
                new MezzanineNote(() => Type.Source == null
                    ? _sourcesSession == null ? "Para tomar los niveles de un Selectivo o de una plantilla de frente del dibujo, pulsa «Leer el dibujo» y elígelos en la lista." : string.Empty
                    : "Vinculado a " + Type.Source.Name + ". Si allá cambian los niveles, cambian aquí al abrir el mezzanine o con «Leer el dibujo». Para editarlos en esta página elige «Definidos aquí»."
                        + (_sourcesSession != null && MezzanineSources.Find(_sources, Type.Source) == null ? " Ese origen ya no está en el dibujo: quedan los niveles que tenía." : string.Empty)),
                new MezzanineTitle("Niveles por tramo", isMain: false),
                new MezzanineTable(new[] { ("", 190.0), ("", 360) }, Enumerable.Range(0, _rack.FloorCount + 1).Select(section =>
                {
                    var name = section == 0 ? "Del suelo al Piso 1" : section == _rack.FloorCount ? "Arriba del Piso " + section : "Entre el Piso " + section + " y el Piso " + (section + 1);
                    var isLast = section == _rack.FloorCount;
                    var buttons = new List<MezzanineButton> { new MezzanineButton("Agregar nivel, " + name, "Agregar nivel", () => Change(rack => MezzanineEditing.AddLevel(rack, id, section)), IsFree) };
                    if (!isLast)
                    {
                        buttons.Add(new MezzanineButton("Repartir parejo, " + name, "Repartir parejo", () => Change(rack => MezzanineEditing.SpreadLevels(rack, Grid, id, section)), () => IsFree() && Type.Sections[section].Count > 1));
                        buttons.Add(new MezzanineButton("Copiar a los demás pisos, " + name, "Copiar a los demás pisos", () => Change(rack => MezzanineEditing.CopySection(rack, id, section)), () => IsFree() && _rack.FloorCount > 1));
                    }

                    return new MezzanineTableRow(new MezzanineText(name), new MezzanineButtons(buttons.ToArray()));
                })),
            };

            var rows = new List<MezzanineTableRow>();
            var number = 0;
            foreach (var row in Stack)
            {
                var (section, index) = (row.Section, row.Index);
                if (row.IsFloor)
                {
                    var floor = "Piso " + (section + 1);
                    rows.Add(new MezzanineTableRow(new MezzanineText(string.Empty), new MezzanineText(() =>
                    {
                        var now = RowOf(true, section, index);
                        return (now.Fits ? "Hueco hasta el " + floor + ": " : "No cabe. Quedan debajo del " + floor + ": ") + MezzanineNumbers.Plain(now.Clear) + " in";
                    }, isSoft: true, isError: () => !RowOf(true, section, index).Fits)));
                    rows.Add(new MezzanineTableRow(
                        new MezzanineText(floor, isStrong: true),
                        new MezzanineText(string.Empty),
                        FloorHeight(section),
                        new MezzanineText("Según la cara", isSoft: true),
                        FloorPeralte(section),
                        MezzanineList.OfLabels("Piso dentro del rack, " + floor, new (MezzanineInside, Func<string>)[]
                        {
                            (MezzanineInside.Automatic, () => "Piso dentro: " + (MezzanineRules.AutomaticInside(Type, section) ? "sí" : "no") + " (auto)"),
                            (MezzanineInside.Yes, () => "Piso dentro: sí"),
                            (MezzanineInside.No, () => "Piso dentro: no"),
                        }, () => new[] { Type.Inside[section] }, inside => ChangeType(one => one with { Inside = one.Inside.Select((old, at) => at == section ? inside : old).ToArray() })))
                    { StandsOut = true });
                    continue;
                }

                var level = "nivel " + (++number).ToString(CultureInfo.InvariantCulture);
                MezzanineLevel Level() => Type.Sections[section][index];
                void ChangeLevel(Func<MezzanineLevel, MezzanineLevel> change) => Change(rack => MezzanineEditing.WithLevel(rack, id, section, index, change));
                rows.Add(new MezzanineTableRow(
                    new MezzanineText("Nivel " + number),
                    MezzanineBox.Number("Separación del " + level, () => Level().Separation, separation => ChangeLevel(one => one with { Separation = separation }), least: 1, enabled: IsFree),
                    new MezzanineText(() => MezzanineNumbers.Plain(RowOf(false, section, index).Y), isNumber: true),
                    MezzanineList.Of("Larguero del " + level, MezzanineCatalog.Beams.Select(beam => (beam, MezzanineCatalog.LabelOf(beam))), () => new[] { Level().Beam }, beam => ChangeLevel(one => one with { Beam = beam }), IsFree),
                    MezzanineList.Of("Peralte del " + level, PeralteOptions, () => new[] { Level().BeamPeralte }, peralte => ChangeLevel(one => one with { BeamPeralte = peralte }),
                        () => IsFree() && Level().Beam != MezzanineBeam.Tube && Level().Beam != MezzanineBeam.None),
                    MezzanineList.Of("Superficie del " + level, MezzanineCatalog.Surfaces.Select(surface => (surface, MezzanineCatalog.LabelOf(surface))), () => new[] { Level().Surface }, surface => ChangeLevel(one => one with { Surface = surface }), IsFree),
                    new MezzanineButtons(new MezzanineButton("Quitar el " + level, "Quitar", () => Change(rack => MezzanineEditing.RemoveLevel(rack, id, section, index)), IsFree))));
            }

            rows.Reverse();
            blocks.Add(new MezzanineTable(new[] { ("Nivel", 64.0), ("Separación (in)", 92), ("Altura desde el suelo (in)", 100), ("Larguero", 150), ("Peralte (in)", 78), ("Superficie", 170), ("", 70) }, rows));
            blocks.Add(new MezzanineNote("Se lee de arriba hacia abajo. La separación va de larguero a larguero. La altura del piso es la misma en todo el mezzanine: si la cambias aquí, cambia en todos los frentes."));
            blocks.Add(new MezzanineTitle("Parrilla", isMain: false));
            blocks.Add(new MezzanineFields(
                MezzanineBox.Number("Frente de la parrilla", () => _rack.Grating.Front, front => Change(rack => rack with { Grating = rack.Grating with { Front = front } }), least: 1).With("Frente de cada parrilla (in)", 160),
                MezzanineBox.Number("Parrillas por nivel", () => _rack.Grating.PerLevel, count => Change(rack => rack with { Grating = rack.Grating with { PerLevel = (int)count } }), 1, 12, isWhole: true).With("Parrillas por nivel")));
            return blocks;
        }

        private void ChangeType(Func<MezzanineFrontType, MezzanineFrontType> change)
        {
            var id = _typeId;
            Change(rack => MezzanineEditing.WithType(rack, id, change));
        }

        // The ones of the catalog and the ones the mezzanine already has (the levels of a Selectivo may bring another).
        private IEnumerable<double> Peraltes => MezzanineCatalog.Peraltes.Concat(_rack.Floors.Select(floor => floor.BeamPeralte)).Append(_rack.Railing.BeamPeralte)
            .Concat(_rack.Types.SelectMany(type => type.Sections).SelectMany(section => section).Select(level => level.BeamPeralte)).Distinct().OrderBy(peralte => peralte);

        private IEnumerable<(double, string)> PeralteOptions => Peraltes.Select(peralte => (peralte, MezzanineNumbers.Plain(peralte)));

        private MezzanineCell FloorHeight(int floor) => MezzanineBox.Number("Altura del Piso " + (floor + 1), () => _rack.Floors[floor].Height,
            height => Change(rack => MezzanineEditing.WithFloor(rack, floor, one => one with { Height = height })), least: LeastBeam);

        private MezzanineCell FloorPeralte(int floor) => MezzanineList.Of("Peralte del larguero del Piso " + (floor + 1), PeralteOptions, () => new[] { _rack.Floors[floor].BeamPeralte },
            peralte => Change(rack => MezzanineEditing.WithFloor(rack, floor, one => one with { BeamPeralte = peralte })));

        // ------------------------------------------------------------------ «Pisos y pasillos»

        private IReadOnlyList<MezzanineBlock> FloorBlocks()
        {
            MezzanineTableRow Aisle(int at)
            {
                var (name, isEdge) = (AisleName(at), MezzanineRules.IsEdge(_rack, at));
                bool IsAisle() => _rack.Aisles[at].Use == MezzanineAisleUse.Aisle;
                void ChangeAisle(Func<MezzanineAisle, MezzanineAisle> change) => Change(rack => MezzanineEditing.WithAisle(rack, at, change));
                var cells = new List<MezzanineCell>
                {
                    new MezzanineText(name),
                    isEdge ? new MezzanineText(string.Empty) : MezzanineBox.Number("Ancho, " + name, () => _rack.Aisles[at].Width, width => ChangeAisle(one => one with { Width = width })),
                    isEdge ? new MezzanineText("Da a otra estructura:", isSoft: true) : MezzanineList.Of("Uso, " + name, AisleUses, () => new[] { _rack.Aisles[at].Use }, use => ChangeAisle(one => one with { Use = use })),
                };
                cells.AddRange(Enumerable.Range(0, _rack.FloorCount).Select(floor => new MezzanineCheck("Piso " + (floor + 1) + ", " + name, string.Empty, () => Enumerable.Range(0, _rack.CellCount).Select(cell => IsFloorShown(at, cell, floor)),
                    isOn => Change(rack => MezzanineEditing.WithAisleFloor(rack, Enumerable.Range(0, rack.CellCount).Select(cell => (at, cell)).ToList(), floor, isOn)), () => isEdge || IsAisle())));
                if (!isEdge)
                {
                    cells.Add(MezzanineList.Of("Apoyo del piso, " + name, AisleSupports, () => new[] { _rack.Aisles[at].Support }, support => ChangeAisle(one => one with { Support = support }), IsAisle));
                    cells.AddRange(Joists(name, () => new[] { _rack.Aisles[at].Joists }, change => ChangeAisle(one => one with { Joists = change(one.Joists) }), () => IsOnJoists(_rack.Aisles[at])));
                }

                return new MezzanineTableRow(cells.ToArray());
            }

            // How the entrepaños of some places go and how many that is: so many per front, or as many as a distance asks for.
            IEnumerable<MezzanineCell> Joists(string name, Func<IReadOnlyList<MezzanineJoists>> get, Action<Func<MezzanineJoists, MezzanineJoists>> change, Func<bool> enabled)
            {
                double? Same(Func<MezzanineJoists, double> of) => get().Select(of).Distinct().Take(2).ToList() is { Count: 1 } one ? one[0] : null;
                bool Goes(bool byDistance) => enabled() && get().Any(one => one.ByDistance == byDistance);
                return new MezzanineCell[]
                {
                    MezzanineList.Of("Entrepaños, " + name, new[] { (false, "Por frente"), (true, "Por distancia") }, () => get().Select(one => one.ByDistance), byDistance => change(one => one with { ByDistance = byDistance }), enabled),
                    MezzanineBox.Number("Entrepaños por frente, " + name, () => Same(one => one.PerCell), count => change(one => one with { PerCell = (int)count }), 1, 20, isWhole: true, enabled: () => Goes(false)),
                    MezzanineBox.Number("Distancia entre entrepaños, " + name, () => Same(one => one.Distance), distance => change(one => one with { Distance = distance }), least: MezzanineRules.MinJoistDistance, enabled: () => Goes(true)),
                    new MezzanineText(() => enabled() ? JoistsText(get()) : string.Empty, isSoft: true),
                };
            }

            // «6 por frente, a 15.9 in», in every cell of the mezzanine.
            string JoistsText(IReadOnlyList<MezzanineJoists> joists)
            {
                var all = joists.Distinct().SelectMany(one => Enumerable.Range(0, _rack.CellCount).Select(cell => Assembly.PostXs[cell + 1] - Assembly.PostXs[cell]).Distinct()
                    .Select(pitch => (Count: MezzanineRules.JoistsIn(one, pitch), Pitch: pitch))).Where(one => one.Count > 0).ToList();
                if (all.Count == 0) return "ninguno";
                static string Range(double least, double most) => least == most ? MezzanineNumbers.Plain(least) : MezzanineNumbers.Plain(least) + " a " + MezzanineNumbers.Plain(most);
                double Apart((int Count, double Pitch) one) => Math.Round(one.Pitch / one.Count, 1);
                return Range(all.Min(one => one.Count), all.Max(one => one.Count)) + " por frente, a " + Range(all.Min(Apart), all.Max(Apart)) + " in";
            }

            static MezzanineText Meters(Func<double> get, bool isStrong = false) => new MezzanineText(() => MezzanineAreas.Number(get()), isStrong: isStrong, isNumber: true);
            IEnumerable<(double Racks, double Aisles)> AllFloors() => Enumerable.Range(0, _rack.FloorCount).Select(floor => MezzanineAreas.Of(Assembly, floor));

            IReadOnlyList<int> Between() => Enumerable.Range(1, _rack.Lines.Count - 1).ToList();
            IReadOnlyList<int> OnJoists() => Between().Where(at => IsOnJoists(_rack.Aisles[at])).ToList();
            static bool IsOnJoists(MezzanineAisle aisle) => aisle.Use == MezzanineAisleUse.Aisle && aisle.Support == MezzanineAisleSupport.Joists;
            var joistRows = new List<MezzanineTableRow>
            {
                new MezzanineTableRow(Joists("dentro de los racks", () => new[] { _rack.InsideJoists }, change => Change(rack => rack with { InsideJoists = change(rack.InsideJoists) }), () => true).Prepend(new MezzanineText("Dentro de los racks")).ToArray()),
            };
            if (_rack.Lines.Count > 1)
                joistRows.Insert(0, new MezzanineTableRow(Joists("todos los pasillos", () => (OnJoists().Count > 0 ? OnJoists() : Between()).Select(at => _rack.Aisles[at].Joists).ToList(), change => Change(rack => MezzanineEditing.WithJoists(rack, change)), () => OnJoists().Count > 0)
                    .Prepend(new MezzanineText("Todos los pasillos", isStrong: true)).ToArray()) { StandsOut = true });
            var joistColumns = new[] { ("Entrepaños", 108.0), ("Cuántos por frente", 78), ("A no más de (in)", 78), ("Quedan", 168) };

            return new MezzanineBlock[]
            {
                new MezzanineTitle("Pisos"),
                new MezzanineNote("Un piso va a la misma altura en todas las líneas, para que se camine parejo. Los niveles de carga de cada frente se acomodan debajo."),
                new MezzanineTable(new[] { ("Piso", 64.0), ("Altura (in)", 90), ("Desde el anterior (in)", 90), ("Cubierta", 180), ("Peralte del larguero (in)", 100), ("En los racks (m²)", 78), ("En los pasillos (m²)", 78), ("Total (m²)", 78), ("", 80) },
                    Enumerable.Range(0, _rack.FloorCount).Select(floor => new MezzanineTableRow(
                        new MezzanineText("Piso " + (floor + 1), isStrong: true),
                        FloorHeight(floor),
                        new MezzanineText(() => MezzanineNumbers.Plain(_rack.Floors[floor].Height - (floor == 0 ? 0 : _rack.Floors[floor - 1].Height)), isNumber: true),
                        MezzanineList.Of("Cubierta del Piso " + (floor + 1), MezzanineCatalog.Decks.Select(deck => (deck, MezzanineCatalog.LabelOf(deck))), () => new[] { _rack.Floors[floor].Deck },
                            deck => Change(rack => MezzanineEditing.WithFloor(rack, floor, one => one with { Deck = deck }))),
                        FloorPeralte(floor),
                        Meters(() => MezzanineAreas.Of(Assembly, floor).Racks),
                        Meters(() => MezzanineAreas.Of(Assembly, floor).Aisles),
                        Meters(() => MezzanineAreas.Of(Assembly, floor) is var (racks, aisles) ? racks + aisles : 0.0, isStrong: true),
                        new MezzanineButtons(new MezzanineButton("Quitar el Piso " + (floor + 1), "Quitar", () => Change(rack => MezzanineEditing.RemoveFloor(rack, floor)), () => _rack.FloorCount > 1))))
                        .Append(new MezzanineTableRow(new MezzanineText("Todos", isStrong: true), new MezzanineText(string.Empty), new MezzanineText(string.Empty), new MezzanineText(string.Empty), new MezzanineText(string.Empty),
                            Meters(() => AllFloors().Sum(area => area.Racks)), Meters(() => AllFloors().Sum(area => area.Aisles)), Meters(() => MezzanineAreas.Total(Assembly), isStrong: true), new MezzanineText(string.Empty)) { StandsOut = true })),
                new MezzanineFields(new MezzanineButtons(new MezzanineButton("Agregar piso", "Agregar piso", () => Change(MezzanineEditing.AddFloor), () => _rack.FloorCount < MezzanineRules.MaxFloors))),
                new MezzanineTitle("Pasillos"),
                new MezzanineNote("La marca pone o quita el piso en todo el pasillo. Para quitarlo solo en unas celdas, usa la pestaña «Matriz»."),
                new MezzanineTable(new[] { ("Pasillo", 134.0), ("Ancho (in)", 76), ("Uso", 150) }.Concat(Enumerable.Range(1, _rack.FloorCount).Select(floor => ("Piso " + floor, 50.0)))
                    .Concat(new[] { ("Apoyo del piso", 156.0) }).Concat(joistColumns).ToList(), Enumerable.Range(0, _rack.Aisles.Count).Select(Aisle)),
                new MezzanineFields(MezzanineBox.Number("Separadores por cabecera", () => _rack.SeparatorsPerFrame, count => Change(rack => rack with { SeparatorsPerFrame = (int)count }), 0, 20, isWhole: true,
                    enabled: () => Enumerable.Range(0, _rack.Aisles.Count).Any(at => !MezzanineRules.IsEdge(_rack, at) && _rack.Aisles[at].Use == MezzanineAisleUse.Separator)).With("Separadores por cabecera", 150)),
                new MezzanineTitle("Entrepaños del piso"),
                new MezzanineNote("Por frente: los que escribas en cada uno. Por distancia: los que hagan falta para que de uno al siguiente no haya más de esa medida, repartidos parejos. Cada pasillo puede llevar los suyos en la tabla de arriba."),
                new MezzanineNote("Cada entrepaño cuelga de los dos largueros que se miran: su gancho va arriba del larguero y su largo va de un apoyo al otro. Donde un larguero lleva entrepaños de los dos lados, los de un lado se recorren a la izquierda y los del otro a la derecha, para que sus ganchos no se encimen. La cubierta va sobre los entrepaños."),
                new MezzanineTable(new[] { ("", 160.0) }.Concat(joistColumns).ToList(), joistRows),
                new MezzanineTitle("Cómo se elige el larguero de cada cara"),
                new MezzanineTable(new[] { ("Piso en el pasillo", 130.0), ("Piso dentro del rack", 140), ("Larguero", 180) }, new[]
                {
                    (true, true, MezzanineBeam.WithAngle), (true, false, MezzanineBeam.Inverted), (false, true, MezzanineBeam.Step), (false, false, MezzanineBeam.None),
                }.Select(rule => new MezzanineTableRow(new MezzanineText(rule.Item1 ? "Sí" : "No"), new MezzanineText(rule.Item2 ? "Sí" : "No"), new MezzanineText(MezzanineCatalog.LabelOf(rule.Item3), isStrong: true)))),
                new MezzanineNote("El rack lleva piso dentro cuando arriba de ese piso no tiene niveles de carga. En una línea de postes: piso en los dos lados, con ángulo; en un solo lado, escalón hacia ese piso (invertido si queda arriba de la línea en la planta); en ninguno, sin larguero."),
            };
        }

        // ------------------------------------------------------------------ «Postes y cabeceras»

        private IReadOnlyList<MezzanineBlock> FrameBlocks()
        {
            var posts = MezzanineCatalog.PostsOf(Catalog).Select(post => (post.Id, Name: OneLine(post.Label))).ToList();
            var plates = MezzanineCatalog.PlatesOf(Catalog).Select(plate => (plate.Id, Name: OneLine(plate.Label))).ToList();
            static string OneLine(string label) => string.Join(" ", (label ?? string.Empty).Split((char[])null, StringSplitOptions.RemoveEmptyEntries)); // the catalog breaks some in two
            static IEnumerable<(string, string)> With(List<(string Id, string Name)> options, string id) => options.Any(option => option.Id == id) ? options : options.Append((id, id));

            MezzanineTableRow Row(MezzanineFrame frame, bool isPost)
            {
                var (id, of) = (frame.Id, " de " + frame.Name);
                MezzanineFrame Frame() => MezzanineRules.FramesFor(_rack, isPost ? MezzanineLineKind.Posts : MezzanineLineKind.Rack).First(one => one.Id == id);
                void ChangeFrame(Func<MezzanineFrame, MezzanineFrame> change) => Change(rack => MezzanineEditing.WithFrame(rack, id, change));
                bool IsCalculated() => Frame().Recipe == null; // an edited cabecera says its own posts, panels and plates
                var cells = new List<MezzanineCell>
                {
                    MezzanineBox.Words("Nombre" + of, () => Frame().Name, name => ChangeFrame(one => one with { Name = name })),
                    MezzanineList.Of("Poste" + of, With(posts, PostOf(frame)), () => new[] { PostOf(Frame()) }, post => ChangeFrame(one => one with { PostId = post }), IsCalculated),
                    new MezzanineCheck("Altura automática" + of, "Automática", () => new[] { Frame().AutoHeight }, isOn => ChangeFrame(one => one with { AutoHeight = isOn, Height = isOn ? one.Height : Assembly.Height })),
                    MezzanineBox.Number("Altura" + of, () => MezzanineRules.HeightOf(Frame(), Assembly.Height), height => ChangeFrame(one => one with { Height = height }), least: LeastBeam, enabled: () => !Frame().AutoHeight),
                    isPost ? new MezzanineCheck("Refuerzo" + of, "Todo el alto", () => new[] { Frame().WholeReinforcement }, isOn => ChangeFrame(one => one with { WholeReinforcement = isOn, Reinforcement = 0 }))
                        : MezzanineBox.Number("Refuerzo" + of, () => Frame().Recipe?.LeftPost?.ReinforcementHeight ?? MezzanineRules.ReinforcementOf(Frame(), MezzanineRules.HeightOf(Frame(), Assembly.Height)), height => ChangeFrame(one => one with { Reinforcement = height, WholeReinforcement = false }), enabled: IsCalculated),
                };
                if (!isPost) cells.Add(MezzanineBox.Number("Claro de panel" + of, () => IsCalculated() ? Frame().PanelClear : (double?)null, clear => ChangeFrame(one => one with { PanelClear = clear }), least: 12, enabled: IsCalculated));
                cells.Add(MezzanineList.Of("Placa base" + of, With(plates, PlateOf(frame)), () => new[] { PlateOf(Frame()) }, plate => ChangeFrame(one => one with { PlateId = plate }), IsCalculated));
                cells.Add(new MezzanineText(() => MezzanineRules.UsesOf(_rack, Frame()).ToString(CultureInfo.InvariantCulture), isNumber: true));
                var buttons = new List<MezzanineButton>();
                if (!isPost)
                {
                    buttons.Add(new MezzanineButton("Editar la cabecera " + frame.Name, "Editar cabecera…", () => EditCabecera(id)));
                    if (frame.Recipe != null) buttons.Add(new MezzanineButton("Volver a la cabecera calculada, " + frame.Name, "Volver a la calculada", () => ChangeFrame(one => one with { Recipe = null })));
                }

                buttons.Add(new MezzanineButton("Duplicar " + frame.Name, "Duplicar", () => Change(rack => MezzanineEditing.DuplicateFrame(rack, id))));
                buttons.Add(new MezzanineButton("Quitar " + frame.Name, "Quitar", () => Change(rack => MezzanineEditing.RemoveFrame(rack, id)), () => MezzanineEditing.CanRemoveFrame(_rack, id)));
                cells.Add(new MezzanineButtons(buttons.ToArray()));
                return new MezzanineTableRow(cells.ToArray());
            }

            MezzanineTableRow Line(MezzanineLine line)
            {
                var (id, of) = (line.Id, " de la línea " + line.Name);
                var options = MezzanineRules.FramesFor(_rack, line.Kind).Select(frame => (frame.Id, frame.Name)).ToList();
                return new MezzanineTableRow(
                    new MezzanineText(line.Name),
                    MezzanineList.Of("Cabecera" + of, options, () => new[] { this.Line(id).FrameId }, frame => ChangeLine(id, one => one with { FrameId = frame })),
                    MezzanineBox.Words("Postes distintos" + of, () => string.Join(", ", this.Line(id).OtherPosts), text => ChangeLine(id, one => one with { OtherPosts = MezzanineEditing.PostsOf(text, _rack.CellCount + 1) }), isOptional: true),
                    MezzanineList.Of("Otra cabecera" + of, options, () => new[] { this.Line(id).OtherFrameId }, frame => ChangeLine(id, one => one with { OtherFrameId = frame }), () => this.Line(id).OtherPosts.Count > 0));
            }

            return new MezzanineBlock[]
            {
                new MezzanineTitle("Cabeceras"),
                new MezzanineNote("Al cambiar una, cambian todos los postes que la usan. Con «Automática», la altura es la que pide el último piso."),
                new MezzanineTable(new[] { ("Nombre", 140.0), ("Poste", 180), ("Altura", 96), ("Altura (in)", 70), ("Refuerzo hasta (in)", 80), ("Claro de panel (in)", 80), ("Placa base", 170), ("En uso", 50), ("", _rack.Frames.Any(frame => frame.Recipe != null) ? 400 : 250) },
                    _rack.Frames.Select(frame => Row(frame, false))),
                new MezzanineTitle("Postes sueltos"),
                new MezzanineNote("Para las líneas de postes. El estándar es que vayan reforzados en todo su alto; lo que suben de barandal, arriba del último piso, va sin refuerzo."),
                new MezzanineTable(new[] { ("Nombre", 140.0), ("Poste", 180), ("Altura", 96), ("Altura (in)", 70), ("Refuerzo", 160), ("Placa base", 170), ("En uso", 50), ("", 150) }, _rack.Posts.Select(frame => Row(frame, true))),
                new MezzanineFields(MezzanineBox.Number("Peralte del poste", () => _rack.PostPeralte, peralte => Change(rack => rack with { PostPeralte = peralte }), least: 1, most: 12).With("Peralte de todos los postes (in)", 190)),
                new MezzanineTitle("Qué cabecera lleva cada línea"),
                new MezzanineNote("En «Postes distintos» escribe los números de los postes que llevan otra cabecera, por ejemplo 1, 13."),
                new MezzanineTable(new[] { ("Línea", 64.0), ("Todos los postes", 190), ("Postes distintos", 130), ("Llevan", 190) }, _rack.Lines.Select(Line)),
            };
        }

        // ------------------------------------------------------------------ «Extremos y accesos»

        private IReadOnlyList<MezzanineBlock> EndBlocks()
        {
            var aisles = Enumerable.Range(1, _rack.Lines.Count - 1).ToList();
            MezzanineTableRow Access(MezzanineAccess access)
            {
                var (id, of) = (access.Id, " de " + access.Name);
                MezzanineAccess One() => _rack.Accesses.First(one => one.Id == id);
                void ChangeAccess(Func<MezzanineAccess, MezzanineAccess> change) => Change(rack => MezzanineEditing.WithAccess(rack, id, change));
                var floors = Enumerable.Range(0, _rack.FloorCount + 1).Select(floor => (floor, floor == 0 ? "Suelo" : "Piso " + floor)).ToList();
                return new MezzanineTableRow(
                    MezzanineBox.Words("Nombre" + of, () => One().Name, name => ChangeAccess(one => one with { Name = name })),
                    MezzanineList.Of("Qué es " + access.Name, new[] { (MezzanineAccessKind.Stair, "Escalera"), (MezzanineAccessKind.PalletGate, "Puerta de tarima") }, () => new[] { One().Kind }, kind => ChangeAccess(one => one with { Kind = kind })),
                    MezzanineList.Of("Lado" + of, new[] { (MezzanineSide.Left, "Izquierda"), (MezzanineSide.Right, "Derecha"), (MezzanineSide.Top, "Arriba"), (MezzanineSide.Bottom, "Abajo") }, () => new[] { One().Side },
                        side => ChangeAccess(one => one with { Side = side })),
                    MezzanineList.Of("Junto a" + of, MezzanineRules.IsAtSide(access)
                            ? aisles.Select(at => ((InAisle: true, At: at), AisleName(at))).Concat(_rack.Lines.Select((line, at) => ((InAisle: false, At: at), "Línea " + line.Name)))
                            : Enumerable.Range(0, _rack.CellCount).Select(cell => ((InAisle: false, At: cell), "Celda " + (cell + 1))),
                        () => new[] { (One().InAisle, One().At) }, place => ChangeAccess(one => one with { InAisle = place.InAisle, At = place.At })),
                    MezzanineList.Of("Desde" + of, floors.Take(_rack.FloorCount), () => new[] { One().From }, from => ChangeAccess(one => one with { From = from }), () => One().Kind == MezzanineAccessKind.Stair),
                    MezzanineList.Of("Hasta" + of, floors.Skip(1), () => new[] { One().To }, to => ChangeAccess(one => one with { To = to })),
                    MezzanineBox.Number("Ancho" + of, () => One().Width, width => ChangeAccess(one => one with { Width = width }), least: 12),
                    new MezzanineButtons(new MezzanineButton("Quitar " + access.Name, "Quitar", () => Change(rack => MezzanineEditing.RemoveAccess(rack, id)))));
            }

            void ChangeRailing(Func<MezzanineRailing, MezzanineRailing> change) => Change(rack => rack with { Railing = change(rack.Railing) });
            bool HasEnds() => _rack.Railing.Ends;
            var hasRails = _rack.Railing.Kind == MezzanineRailingKind.Rails;

            // What there is at the ends of the aisles, at the floor chosen or at all of them.
            IReadOnlyList<int> EndFloors() => Enumerable.Range(0, _rack.FloorCount).Where(floor => _endsFloor == null || _endsFloor >= _rack.FloorCount || floor == _endsFloor).ToList();
            MezzanineTableRow AisleEnds(string text, string name, IReadOnlyList<int> at, bool isAll = false)
            {
                var ends = MezzanineCatalog.Ends.Select(end => (end, MezzanineCatalog.LabelOf(end))).ToList();
                MezzanineList End(string title, MezzanineSide side) => MezzanineList.Of(title + name, ends,
                    () => at.SelectMany(aisle => EndFloors().Select(floor => (side == MezzanineSide.Left ? _rack.Aisles[aisle].Left : _rack.Aisles[aisle].Right)[floor])),
                    end => Change(rack => MezzanineEditing.WithAisleEnds(rack, at, side, EndFloors(), end)));
                return new MezzanineTableRow(new MezzanineText(text, isStrong: isAll), End("Extremo izquierdo ", MezzanineSide.Left), End("Extremo derecho ", MezzanineSide.Right)) { StandsOut = isAll };
            }

            // Whether the posts rise at the ends of the lines; with a wall or another mezzanine behind they do not, whatever the mark says.
            bool CanRise(int id, MezzanineSide side) => HasEnds() && MezzanineRails.CanRise(_rack, LineAt(id), side);

            MezzanineTableRow LineEnds(string text, string name, IReadOnlyList<int> ids, bool isAll = false)
            {
                MezzanineCheck End(string title, MezzanineSide side) => new MezzanineCheck(title + name, string.Empty,
                    () => ids.Where(id => CanRise(id, side)).Select(id => side == MezzanineSide.Left ? Line(id).RailLeft : Line(id).RailRight).DefaultIfEmpty(false),
                    isOn => Change(rack => rack with
                    {
                        Lines = rack.Lines.Select(line => !ids.Contains(line.Id) || !CanRise(line.Id, side) ? line : side == MezzanineSide.Left ? line with { RailLeft = isOn } : line with { RailRight = isOn }).ToArray(),
                    }), () => ids.Any(id => CanRise(id, side)));
                return new MezzanineTableRow(new MezzanineText(text, isStrong: isAll), End("Extremo izquierdo ", MezzanineSide.Left), End("Extremo derecho ", MezzanineSide.Right)) { StandsOut = isAll };
            }

            var fields = new List<MezzanineCell>
            {
                MezzanineList.Of("Tipo de barandal", new[] { MezzanineRailingKind.Rails, MezzanineRailingKind.Posts }.Select(kind => (kind, MezzanineCatalog.LabelOf(kind))), () => new[] { _rack.Railing.Kind },
                    kind => ChangeRailing(one => one with { Kind = kind })).With("Tipo de barandal", 210),
            };
            if (hasRails)
                fields.AddRange(new[]
                {
                    MezzanineList.Of("Separador del barandal", MezzanineCatalog.Separators.Select(one => (one, MezzanineCatalog.LabelOf(one))), () => new[] { _rack.Railing.Separator }, separator => ChangeRailing(one => one with { Separator = separator }))
                        .With("Separador", 130),
                    MezzanineList.Of("Larguero del barandal", MezzanineCatalog.Beams.Where(beam => beam != MezzanineBeam.None).Select(beam => (beam, MezzanineCatalog.LabelOf(beam))), () => new[] { _rack.Railing.Beam },
                        beam => ChangeRailing(one => one with { Beam = beam })).With("Larguero", 170),
                    MezzanineList.Of("Peralte del larguero del barandal", PeralteOptions, () => new[] { _rack.Railing.BeamPeralte }, peralte => ChangeRailing(one => one with { BeamPeralte = peralte }),
                        () => _rack.Railing.Beam != MezzanineBeam.Tube).With("Peralte (in)", 90),
                });
            fields.Add(MezzanineBox.Number("Cuánto suben los postes", () => _rack.Railing.Rise, rise => ChangeRailing(one => one with { Rise = rise })).With("En el último piso, los postes suben (in)", 230));

            var blocks = new List<MezzanineBlock>
            {
                new MezzanineTitle("Barandal"),
                new MezzanineNote(hasRails
                    ? "Separadores de poste a poste en los extremos de los pasillos, y largueros a lo largo de las líneas donde de un lado se camina y del otro no hay nada. Arriba del último piso, entre los dos postes de una cabecera sigue su celosía; si solo sube uno, lo sostiene una diagonal. Con muy poca subida no caben."
                    : "Solo suben los postes del último piso. Entre los dos de una cabecera sigue su celosía; si solo sube uno, lo sostiene una diagonal. Con muy poca subida no caben."),
                new MezzanineFields(fields.ToArray()),
                new MezzanineFields(
                    new MezzanineCheck("Barandal en los extremos", "En los finales de pasillo y los extremos de las líneas", () => new[] { _rack.Railing.Ends }, isOn => ChangeRailing(one => one with { Ends = isOn })) { Width = 320 },
                    new MezzanineCheck("Barandal en las caras largas", "A lo largo, en las caras sin piso al otro lado", () => new[] { _rack.Railing.LongFaces }, isOn => ChangeRailing(one => one with { LongFaces = isOn })) { Width = 320 }),
            };
            if (hasRails)
            {
                // Each is in the hole of the post closest to its place: what the page says is where it ends up.
                string EdgesText(int floor)
                {
                    if (floor == MezzanineRails.Ground && !Along(floor)) return "no hay líneas de postes";
                    var (separators, beams) = MezzanineRails.EdgesOf(_rack, Grid, floor);
                    if (!Across(floor)) separators = Array.Empty<double>();
                    if (!Along(floor)) beams = Array.Empty<double>();
                    string Of(string name, IReadOnlyList<double> edges) => edges.Count == 0 ? null : name + " a " + string.Join(", ", edges.Select(edge => MezzanineNumbers.Plain(Math.Round(edge, 1))));
                    return string.Join("; ", new[] { Of("separadores", separators), Of("largueros", beams) }.Where(text => text != null)) is { Length: > 0 } all ? all : "nada";
                }

                // Where a level has them: the marks of over the table say it for the floors, and the lines of posts for the ground.
                bool Across(int floor) => floor != MezzanineRails.Ground && _rack.Railing.Ends;
                bool Along(int floor) => floor == MezzanineRails.Ground ? _rack.Lines.Any(line => line.Kind == MezzanineLineKind.Posts) : _rack.Railing.LongFaces;

                MezzanineTableRow Level(int floor)
                {
                    var isGround = floor == MezzanineRails.Ground;
                    var (name, of) = isGround ? ("Planta baja", ", planta baja") : ("Piso " + (floor + 1), ", Piso " + (floor + 1));
                    MezzanineRailLevel One() => MezzanineRails.LevelAt(_rack, floor);
                    void ChangeLevel(Func<MezzanineRailLevel, MezzanineRailLevel> change) => Change(rack => MezzanineEditing.WithRailLevel(rack, floor, change));
                    return new MezzanineTableRow(
                        new MezzanineText(name, isStrong: true),
                        isGround ? new MezzanineText("no lleva", isSoft: true)
                            : MezzanineBox.Number("Separadores del barandal" + of, () => One().Separators, count => ChangeLevel(one => one with { Separators = (int)count }), 0, MezzanineRails.MaxRails, isWhole: true, enabled: () => Across(floor)),
                        MezzanineList.Of("Largueros del barandal" + of, MezzanineCatalog.RailBeams.Select(one => (one, MezzanineCatalog.LabelOf(one))), () => new[] { One().BeamsBy }, by => ChangeLevel(one => one with { BeamsBy = by }), () => Along(floor)),
                        MezzanineBox.Number("Cuántos largueros de barandal" + of, () => One().Beams, count => ChangeLevel(one => one with { Beams = (int)count }), 1, MezzanineRails.MaxRails, isWhole: true, enabled: () => Along(floor) && One().BeamsBy == MezzanineRailBeams.Railing),
                        MezzanineBox.Number("Altura del barandal" + of, () => One().Top, height => ChangeLevel(one => one with { Top = height }), least: LeastBeam, enabled: () => (Across(floor) && One().Separators > 0) || (Along(floor) && One().BeamsBy == MezzanineRailBeams.Railing)),
                        MezzanineBox.Number("Claro entre largueros" + of, () => One().Clear, clear => ChangeLevel(one => one with { Clear = clear }), least: LeastBeam, enabled: () => Along(floor) && One().BeamsBy == MezzanineRailBeams.Bracing),
                        new MezzanineText(() => EdgesText(floor), isSoft: true));
                }

                blocks.Add(new MezzanineTitle("Por nivel", isMain: false));
                blocks.Add(new MezzanineNote("«Como barandal»: tantos, desde lo más cerca del piso que dejan la cubierta y los troqueles hasta la altura que digas. «Para dar estabilidad»: repartidos hasta el piso de arriba, con un claro no mayor que el que digas. En la planta baja solo van en las líneas de postes, que sin ellos no tienen nada que las arriostre."));
                blocks.Add(new MezzanineTable(new[] { ("", 96.0), ("Separadores", 90), ("Largueros", 170), ("Cuántos largueros", 84), ("El más alto, a (in) del piso", 100), ("Claro máximo (in)", 84), ("Su orilla de arriba queda (in)", 330) },
                    Enumerable.Range(MezzanineRails.Ground, _rack.FloorCount + 1).Reverse().Select(Level)));
            }

            var ended = aisles.Where(at => _rack.Aisles[at].Use == MezzanineAisleUse.Aisle).ToList();
            if (ended.Count > 0)
            {
                blocks.Add(new MezzanineTitle("Qué hay al final de cada pasillo"));
                blocks.Add(new MezzanineNote((hasRails ? "El barandal solo va donde dice «Barandal». " : "Con «Solo los postes», ningún final de pasillo se cierra. ")
                    + "Lo demás, menos «Otro», se dibuja en la planta con su nombre, y no se cuenta en el BOM." + (hasRails ? " La orilla de un hueco siempre lleva barandal." : string.Empty)));
                if (_rack.FloorCount > 1)
                    blocks.Add(new MezzanineFields(MezzanineList.Of("Pisos de los finales de pasillo", Enumerable.Range(0, _rack.FloorCount).Select(floor => (floor, "Solo el Piso " + (floor + 1))).Prepend((-1, "Todos los pisos")),
                        () => new[] { _endsFloor is int one && one < _rack.FloorCount ? one : -1 }, floor =>
                        {
                            _endsFloor = floor < 0 ? null : floor;
                            Refresh();
                        }).With("Cambiar en", 170)));
                blocks.Add(new MezzanineTable(new[] { ("", 190.0), ("Extremo izquierdo", 170), ("Extremo derecho", 170) }, ended.Select(at => AisleEnds(AisleName(at), "del pasillo entre " + _rack.Lines[at - 1].Name + " y " + _rack.Lines[at].Name, new[] { at }))
                    .Prepend(AisleEnds("Todos los pasillos", "de todos los pasillos", ended, isAll: true))));
            }

            blocks.AddRange(RailedFaceBlocks(hasRails));
            blocks.AddRange(new MezzanineBlock[]
            {
                new MezzanineTitle("Extremos de las líneas"),
                new MezzanineNote("Con la marca, en el último piso " + (hasRails ? "se cierra ese extremo: suben sus postes y, en un rack, la celosía entre los dos." : "suben los postes de ese extremo.")
                    + " Donde sus pasillos terminan en pared o en otro mezzanine no hace falta: solo sube el poste que lleva el barandal de una cara larga."),
                new MezzanineTable(new[] { ("", 190.0), ("Extremo izquierdo", 130), ("Extremo derecho", 130) }, _rack.Lines.Select(line => LineEnds("Línea " + line.Name, "de la línea " + line.Name, new[] { line.Id }))
                    .Prepend(LineEnds("Todas las líneas", "de todas las líneas", _rack.Lines.Select(line => line.Id).ToList(), isAll: true))),
                new MezzanineTitle("Escaleras y puertas de tarima"),
                new MezzanineNote((hasRails ? "Donde una llega a un pasillo, el barandal se abre solo en ese piso. Junto a un rack, solo se abre si llega al último piso: en los demás está su celosía. " : string.Empty) + "Estas sí se cuentan en el BOM."),
            });
            if (_rack.Accesses.Count > 0)
                blocks.Add(new MezzanineTable(new[] { ("Nombre", 160.0), ("Qué es", 130), ("Lado", 100), ("Junto a", 150), ("Desde", 84), ("Hasta", 84), ("Ancho (in)", 76), ("", 80) }, _rack.Accesses.Select(Access)));
            blocks.Add(new MezzanineFields(new MezzanineButtons(
                new MezzanineButton("Agregar escalera", "Agregar escalera", () => Change(rack => MezzanineEditing.AddAccess(rack, MezzanineAccessKind.Stair))),
                new MezzanineButton("Agregar puerta de tarima", "Agregar puerta de tarima", () => Change(rack => MezzanineEditing.AddAccess(rack, MezzanineAccessKind.PalletGate))))));
            blocks.Add(new MezzanineTitle("Otros"));
            blocks.Add(new MezzanineFields(new MezzanineCheck("Red de nylon", "Red de nylon en todo el perímetro", () => new[] { _rack.Net }, isOn => Change(rack => rack with { Net = isOn })) { Width = 300 }));
            return blocks;
        }

        // The faces of the lines with a place for rails at some front and level, and the one that is shown: the first one when the one chosen has none.
        private IReadOnlyList<(int Line, MezzanineFace Face)> RailedFaces() => Enumerable.Range(0, _rack.Lines.Count)
            .SelectMany(line => MezzanineRules.FacesOf(_rack.Lines[line].Kind).Select(face => (Line: _rack.Lines[line].Id, Face: face))).Where(one => Levels.Any(floor => RailedCells(one, floor).Any())).ToList();

        private (int Line, MezzanineFace Face) ShownFace(IReadOnlyList<(int Line, MezzanineFace Face)> faces) => faces.Contains(_railedFace) ? _railedFace : faces[0];

        private IReadOnlyList<int> ShownCells => _railedCells?.Where(cell => cell < _rack.CellCount).ToList() is { Count: > 0 } cells ? cells : null;

        private IEnumerable<int> Levels => Enumerable.Range(MezzanineRails.Ground, _rack.FloorCount + 1);

        private IEnumerable<int> RailedCells((int Line, MezzanineFace Face) at, int floor) => Enumerable.Range(0, _rack.CellCount).Where(cell => MezzanineRails.TakesRails(_rack, LineAt(at.Line), cell, floor, at.Face));

        private string RailedFacesShape => RailedFaces() is { Count: > 0 } faces
            ? "/" + string.Join("|", faces) + "/" + string.Join(",", Levels.Where(floor => RailedCells(ShownFace(faces), floor).Any())) + ShownFace(faces) : "/";

        // What there is at some fronts of a face, level by level: where the railing goes, and where there is another thing.
        private IReadOnlyList<MezzanineBlock> RailedFaceBlocks(bool hasRails)
        {
            var faces = RailedFaces();
            if (faces.Count == 0) return Array.Empty<MezzanineBlock>();
            var shown = ShownFace(faces);
            var levels = Levels.Where(floor => RailedCells(shown, floor).Any()).Reverse().ToList();
            string NameOf((int Line, MezzanineFace Face) one) => "Línea " + Line(one.Line).Name + (Line(one.Line).Kind == MezzanineLineKind.Posts ? ", de postes" : one.Face == MezzanineFace.Up ? ", cara de arriba" : ", cara de abajo");
            static string LevelName(int floor) => floor == MezzanineRails.Ground ? "Planta baja" : "Piso " + (floor + 1);
            string LabelOf(int floor, MezzanineEnd end) => end != MezzanineEnd.Railing ? MezzanineCatalog.LabelOf(end)
                : !MezzanineRails.LinesHaveRailing(_rack, floor) ? "Nada" : floor == MezzanineRails.Ground ? "Largueros" : MezzanineCatalog.LabelOf(end);
            MezzanineEnd EndAt(int cell, int floor) => MezzanineRails.FrontAt(_rack, LineAt(shown.Line), cell, floor, shown.Face);
            IReadOnlyList<int> Chosen(int floor) => RailedCells(shown, floor).Where(cell => ShownCells == null || ShownCells.Contains(cell)).ToList();

            // «1 a 2: barandal; 3: entrada»
            string All(int floor)
            {
                var runs = new List<(List<int> Cells, MezzanineEnd End)>();
                foreach (var cell in RailedCells(shown, floor))
                    if (runs.Count > 0 && runs[runs.Count - 1].End == EndAt(cell, floor)) runs[runs.Count - 1].Cells.Add(cell);
                    else runs.Add((new List<int> { cell }, EndAt(cell, floor)));
                return string.Join("; ", runs.Select(run => MezzanineRules.CellsText(run.Cells) + ": " + LabelOf(floor, run.End).ToLowerInvariant()));
            }

            return new MezzanineBlock[]
            {
                new MezzanineTitle("Qué hay en cada frente"),
                new MezzanineNote("Es para las caras largas donde puede ir barandal." + (hasRails ? " Solo va en los frentes que dicen «Barandal»; en la planta baja de una línea de postes, los largueros que la arriostran solo van en los que dicen «Largueros»." : string.Empty)
                    + " Si por un frente se entra, o ahí hay una puerta, un elevador, una pared u otro mezzanine, elígelo. Se dibuja en la planta con su nombre, menos «Otro», y no se cuenta en el BOM."),
                new MezzanineFields(
                    MezzanineList.Of("Cara de los frentes", faces.Select(one => (one, NameOf(one))), () => new[] { shown }, one =>
                    {
                        _railedFace = one;
                        Refresh();
                    }).With("Cara", 230),
                    MezzanineBox.Cells("Frentes de la cara", () => ShownCells, cells =>
                    {
                        _railedCells = cells;
                        Refresh();
                    }, () => _rack.CellCount).With("Frentes (por ejemplo 3, 7 a 9)", 220)),
                new MezzanineTable(new[] { ("", 96.0), ("En esos frentes hay", 170), ("Toda la cara, por frente", 620) }, levels.Select(floor => new MezzanineTableRow(
                    new MezzanineText(LevelName(floor), isStrong: true),
                    MezzanineList.OfLabels("Qué hay en esos frentes, " + (floor == MezzanineRails.Ground ? "planta baja" : LevelName(floor)), MezzanineCatalog.Ends.Select(end => (end, (Func<string>)(() => LabelOf(floor, end)))),
                        () => Chosen(floor).Select(cell => EndAt(cell, floor)),
                        end => Change(rack => MezzanineEditing.WithFrontEnd(rack, Chosen(floor).Select(cell => (LineAt(shown.Line), cell, shown.Face)).ToList(), floor, end)), () => Chosen(floor).Count > 0),
                    new MezzanineText(() => All(floor), isSoft: true)))),
            };
        }

        // ------------------------------------------------------------------ «BOM»

        private IReadOnlyList<MezzanineBlock> BomBlocks()
        {
            if (_errors.Count > 0) return new MezzanineBlock[] { new MezzanineTitle("BOM"), new MezzanineNote("Se cuenta cuando corrijas los errores.") };
            var rows = new List<MezzanineTableRow>();
            foreach (var group in MezzanineBom.EntriesOf(Assembly).GroupBy(entry => entry.Group))
            {
                rows.Add(new MezzanineTableRow(new MezzanineText(MezzanineBom.LabelOf(group.Key), isStrong: true)) { StandsOut = true });
                foreach (var component in group.Select(entry => entry.Component))
                    rows.Add(new MezzanineTableRow(new MezzanineText(component.Description), new MezzanineText(component.Length > 0 ? Inches(component.Length) : string.Empty, isSoft: true),
                        new MezzanineText(() => MezzanineNumbers.Grouped(component.Quantity), isStrong: true, isNumber: true)));
            }

            return new MezzanineBlock[]
            {
                new MezzanineTitle("BOM"),
                new MezzanineNote("Cuenta lo que está en la página y cambia con cada ajuste. Con el mezzanine en el dibujo, la página «BOM» de la ventana lo suma con los demás racks y lo lleva a Excel."),
                new MezzanineTable(new[] { ("Partida", 470.0), ("Medida", 100), ("Cantidad", 90) }, rows),
            };
        }
    }

    internal static class MezzanineCellExtensions
    {
        /// <summary>The cell as a field: with its label over it.</summary>
        internal static MezzanineCell With(this MezzanineCell cell, string label, double width = 0)
        {
            cell.Label = label;
            if (width > 0) cell.Width = width;
            return cell;
        }
    }
}
