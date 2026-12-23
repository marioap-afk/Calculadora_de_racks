using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;
using RackCad.Application.Systems.PickTower;
using RackCad.Application.Systems.SteelBeams;
using RackCad.Application.Systems.SteelFrames;
using RackCad.Domain.Systems.PickTower;
using RackCad.Domain.Systems.SteelBeams;
using RackCad.Domain.Systems.SteelFrames;

namespace RackCad.UI.VentanaRackCad
{
    /// <summary>
    /// I-79 (Lote 16, ADR-0088): «Túneles», the steel of the tunnels with the frames and beams of I-88. Its templates are the ones of the drawing: the page lists them as the
    /// window read them, the tower carries a copy of each one it uses, and «Actualizar» or «Insertar» take the newest. What it computes (the height of the tunnel beams, the
    /// width of the central tunnel measured inside, how much the beams go down at a transfer frame) is shown here and in the boxes of «Rack», which it governs then.
    /// </summary>
    public sealed partial class PickTowerPageViewModel
    {
        public const int TunnelsTabIndex = 4;

        private const string NoTemplateKey = "none";

        internal const string NoSteelTemplatesText = "Todavía no se leen las plantillas de marcos y vigas del dibujo.";

        internal const string SteelReadingText = "Primero se leen las plantillas de marcos y vigas del dibujo, para escribir la torre con ellas: cuando terminen, vuelve a pulsar.";

        internal const string SteelUnreadText = "La torre se escribe con las plantillas de marcos y vigas del dibujo: léelas en «Túneles», con «Leer plantillas del dibujo».";

        private IReadOnlyList<SteelFrameTemplate> _steelFrames = Array.Empty<SteelFrameTemplate>();
        private IReadOnlyList<SteelBeamTemplate> _steelBeams = Array.Empty<SteelBeamTemplate>();
        private bool _steelRead;
        private IReadOnlyList<SelectiveChoiceItem> _steelChoices = Array.Empty<SelectiveChoiceItem>();
        private IReadOnlyList<string> _steelLines = Array.Empty<string>();
        private PickTowerField _steelInsideWidth;
        private PickTowerField _steelTies;

        private PickTowerSteel Steel => Draft.Steel ?? PickTowerSteel.Off;

        /// <summary>«Lleva acero en los túneles».</summary>
        public bool HasSteel
        {
            get => Steel.IsOn;
            set
            {
                if (Steel.IsOn != value) Write(rack => PickTowerEditing.WithSteel(rack, steel => steel with { IsOn = value }));
            }
        }

        /// <summary>The tower has some tunnel: there is something to carry.</summary>
        public bool HasAnyTunnel => Draft.HasTunnel || Draft.CrossTunnels.Count > 0;

        public bool HasNoTunnel => !HasAnyTunnel;

        public bool ShowsSteel => HasSteel && HasAnyTunnel;

        /// <summary>Of the central tunnel: how it is carried, its templates and how its width is measured.</summary>
        public IReadOnlyList<SelectiveChoiceItem> SteelChoices => _steelChoices;

        public PickTowerField SteelInsideWidth => _steelInsideWidth ??= PickTowerField.Length("Ancho libre entre columnas", field => Read(field,
            () => Edit(rack => PickTowerEditing.WithSteel(rack, steel => steel with { InsideWidth = field.Value.Value }))),
            "Lo que queda entre las columnas de los marcos. El ancho del túnel de «Rack» se calcula con él.");

        public PickTowerField SteelTies => _steelTies ??= PickTowerField.Count("Separadores entre marcos (túnel central)", PickTowerRules.MaxTies, field => Read(field,
            () => Edit(rack => PickTowerEditing.WithSteel(rack, steel => steel with { Ties = field.Whole }))),
            "Vigas que unen un marco con el siguiente, a partes iguales en el claro. Normalmente 3; 0: ninguno.", least: 0);

        /// <summary>One row for each tunnel across.</summary>
        public ObservableCollection<PickTowerSteelCrossRow> SteelCross { get; } = new ObservableCollection<PickTowerSteelCrossRow>();

        /// <summary>What the steel decided, as the page says it.</summary>
        public IReadOnlyList<string> SteelLines => _steelLines;

        public bool HasSteelLines => _steelLines.Count > 0;

        /// <summary>Where the templates come from, or why there are none to choose.</summary>
        public string SteelTemplatesText => !_steelRead ? NoSteelTemplatesText + " Pulsa «Leer plantillas del dibujo»."
            : _steelFrames.Count == 0 && _steelBeams.Count == 0 ? "El dibujo no tiene plantillas de marcos ni de vigas: hazlas en «Marco rígido» y en «Viga» y guárdalas como plantilla."
            : "Plantillas del dibujo: " + Count(_steelFrames.Count, "de marco rígido", "de marcos rígidos") + " y " + Count(_steelBeams.Count, "de viga", "de vigas") + ".";

        /// <summary>The templates the tower carries that the drawing has changed since.</summary>
        public string SteelChangedText => PickTowerSteelTemplates.ChangedText(PickTowerSteelTemplates.Changed(Draft, _steelFrames, _steelBeams)) ?? string.Empty;

        public bool HasSteelChanged => SteelChangedText.Length > 0;

        /// <summary>The window brought the templates of frames and beams of the drawing of the tower.</summary>
        internal void SetSteelTemplates(IReadOnlyList<SteelFrameTemplate> frames, IReadOnlyList<SteelBeamTemplate> beams)
        {
            _steelFrames = (frames ?? Array.Empty<SteelFrameTemplate>()).OrderBy(template => template.Name, StringComparer.CurrentCultureIgnoreCase).ToArray();
            _steelBeams = (beams ?? Array.Empty<SteelBeamTemplate>()).OrderBy(template => template.Name, StringComparer.CurrentCultureIgnoreCase).ToArray();
            _steelRead = true;
            ShowSteel();
            RaiseSteel();
        }

        /// <summary>
        /// The drawing of the tower has no read of its templates (another drawing, or none yet): the ones of another drawing are not offered, and the tab, «Actualizar» and
        /// «Insertar» read them again.
        /// </summary>
        internal void ForgetSteelTemplates()
        {
            if (!_steelRead && _steelFrames.Count == 0 && _steelBeams.Count == 0) return;
            _steelFrames = Array.Empty<SteelFrameTemplate>();
            _steelBeams = Array.Empty<SteelBeamTemplate>();
            _steelRead = false;
            ShowSteel();
            RaiseSteel();
        }

        /// <summary>The tower carries steel and the page has not read the templates of its drawing: the window reads them when it opens it.</summary>
        internal bool WantsSteelTemplates => !_steelRead && Steel.IsOn && HasAnyTunnel;

        /// <summary>«Leer plantillas del dibujo».</summary>
        public void ReadSteelTemplates()
        {
            if (_host.RequestSteelTemplates(quiet: false) is { } refusal) SetStatus(refusal, failed: true);
        }

        // «Actualizar», «Insertar» and «Actualizar todo» write the tower with the templates as the drawing has them now: unread, they are read first (not by «Actualizar
        // todo», which waits for AutoCAD with its own request).
        internal string TakeNewestSteel(bool mayRead = true)
        {
            if (!_steelRead)
            {
                if (!Steel.IsOn || !HasAnyTunnel) return null;
                if (!mayRead) return SteelUnreadText;
                return _host.RequestSteelTemplates(quiet: false) ?? SteelReadingText;
            }

            if (ReferenceEquals(PickTowerSteelTemplates.Refreshed(Draft, _steelFrames, _steelBeams), Draft)) return null;
            if (Edit(rack => PickTowerSteelTemplates.Refreshed(rack, _steelFrames, _steelBeams)) is { } refusal) return refusal;
            Changed();
            return IsValid ? null : "Con las plantillas de ahora la torre tiene errores: corrígelos y vuelve a intentarlo.";
        }

        /// <summary>«Actualizar todo» over this tower: what stops it, said in the page too.</summary>
        internal string TakeNewestSteelForUpdateAll()
        {
            var refusal = TakeNewestSteel(mayRead: false);
            if (refusal != null) SetStatus(refusal, failed: true);
            return refusal;
        }

        // ------------------------------------------------------------------ what is shown

        private void ShowSteel()
        {
            var steel = Steel;
            var isOff = !steel.IsOn;
            var central = new List<SelectiveChoiceItem>();
            if (Draft.HasTunnel)
            {
                central.Add(new SelectiveChoiceItem("steelSupport", "Cómo se carga (túnel central)",
                    new[]
                    {
                        new SelectiveChoiceOption(nameof(PickTowerTunnelSupport.Frames), "Marcos rígidos dentro del túnel"),
                        new SelectiveChoiceOption(nameof(PickTowerTunnelSupport.EdgeBeams), "Una viga sobre los postes de orilla"),
                    }, steel.Support.ToString(),
                    steel.Support == PickTowerTunnelSupport.Frames ? "Un marco en cada línea de postes, con sus columnas junto a los postes de orilla." : "Una viga en cada línea, apoyada en los dos postes de orilla.",
                    value => Choose(() => Edit(rack => PickTowerEditing.WithSteel(rack, s => s with { Support = Enum.Parse<PickTowerTunnelSupport>(value) }))), isOff));
                if (steel.Support == PickTowerTunnelSupport.Frames)
                {
                    central.Add(FrameList("steelFrame", "Marco rígido (túnel central)", steel.Frame, "El de cada línea de postes del túnel central.",
                        choice => rack => PickTowerEditing.WithSteel(rack, s => s with { Frame = choice }), isOff));
                    central.Add(new SelectiveChoiceItem("steelMeasure", "Ancho (túnel central)",
                        new[]
                        {
                            new SelectiveChoiceOption(nameof(PickTowerTunnelMeasure.Posts), "El de «Rack», entre postes"),
                            new SelectiveChoiceOption(nameof(PickTowerTunnelMeasure.InsideFrames), "Libre entre las columnas"),
                        }, steel.Measure.ToString(), "Los marcos van dentro del túnel: su claro sale del ancho.",
                        value => Choose(() => Edit(rack => PickTowerEditing.WithSteel(rack, s => Enum.Parse<PickTowerTunnelMeasure>(value) is var measure && measure == s.Measure ? s
                            : s with { Measure = measure, InsideWidth = measure == PickTowerTunnelMeasure.InsideFrames ? PickTowerSteelSizes.InsideWidthOf(rack) : s.InsideWidth }))), isOff));
                }
                else
                {
                    central.Add(BeamList("steelBeam", "Viga (túnel central)", steel.Beam, "La de cada línea, de un poste de orilla al otro.",
                        choice => rack => PickTowerEditing.WithSteel(rack, s => s with { Beam = choice }), isOff));
                }

                central.Add(BeamList("steelTie", "Separador de marco (túnel central)", steel.Tie, "Con placa soldada en cada punta; se atornilla al alma de los marcos.",
                    choice => rack => PickTowerEditing.WithSteel(rack, s => s with { Tie = choice }), isOff || steel.Ties == 0));
                if (Draft.CrossTunnels.Count > 0)
                    central.Add(new SelectiveChoiceItem("steelUnder", "Bajo los marcos de transferencia",
                        new[]
                        {
                            new SelectiveChoiceOption(nameof(PickTowerTransferClear.Keep), "Respeta el alto libre"),
                            new SelectiveChoiceOption(nameof(PickTowerTransferClear.Lower), "Más bajo, con aviso"),
                        }, steel.UnderTransfer.ToString(),
                        steel.UnderTransfer == PickTowerTransferClear.Keep ? "Su viga, la más honda, marca dónde empiezan las cabeceras." : "Puede quedar más bajo que el alto libre: la torre lo avisa.",
                        value => Choose(() => Edit(rack => PickTowerEditing.WithSteel(rack, s => s with { UnderTransfer = Enum.Parse<PickTowerTransferClear>(value) }))), isOff));
            }

            if (SelectiveChoiceItem.RefreshList(ref _steelChoices, central)) OnPropertyChanged(nameof(SteelChoices));
            SteelInsideWidth.IsEnabled = steel.IsOn && Draft.HasTunnel && steel.Support == PickTowerTunnelSupport.Frames && steel.Measure == PickTowerTunnelMeasure.InsideFrames;
            SteelTies.IsEnabled = steel.IsOn && Draft.HasTunnel;

            while (SteelCross.Count > Draft.CrossTunnels.Count) SteelCross.RemoveAt(SteelCross.Count - 1);
            while (SteelCross.Count < Draft.CrossTunnels.Count) SteelCross.Add(new PickTowerSteelCrossRow(SteelCross.Count, WriteCrossTies));
            foreach (var row in SteelCross) ShowCross(row, isOff);

            // The boxes of «Rack» it governs.
            const string GivenBySteel = "La da el acero de los túneles, en «Túneles».";
            TunnelBeam.Note = steel.IsOn && Draft.HasTunnel ? GivenBySteel : string.Empty;
            CrossTunnelBeam.Note = steel.IsOn && Draft.CrossTunnels.Count > 0 ? GivenBySteel : string.Empty;
            var insideWidth = steel.IsOn && Draft.HasTunnel && steel.Support == PickTowerTunnelSupport.Frames && steel.Measure == PickTowerTunnelMeasure.InsideFrames;
            TunnelWidth.Note = insideWidth ? "Lo da el ancho libre entre columnas, en «Túneles»." : string.Empty;
            if (steel.IsOn) TunnelBeam.IsEnabled = CrossTunnelBeam.IsEnabled = false;
            if (insideWidth) TunnelWidth.IsEnabled = false;
        }

        // After the plans of the tower: what its steel decided, and the boxes of the tab.
        private void SteelComputed()
        {
            _steelLines = SteelLinesOf();
            RaiseSteel();
        }

        private void ShowCross(PickTowerSteelCrossRow row, bool isOff)
        {
            var index = row.Index;
            var tunnel = Draft.CrossTunnels[index];
            var cross = Steel.CrossAt(index);
            row.Name = "Túnel transversal " + (index + 1) + (tunnel == null ? string.Empty : ", lado " + tunnel.Side + ", frentes " + tunnel.From + " a " + tunnel.To);
            var of = " (túnel " + (index + 1) + ")";
            var choices = new List<SelectiveChoiceItem>
            {
                FrameList("crossFrame" + index, "Marco rígido" + of, cross.Frame, "En cada fila de postes del lado del túnel.",
                    choice => rack => PickTowerEditing.WithCrossSteel(rack, index, c => c with { Frame = choice }), isOff),
            };
            if (Draft.HasTunnel)
            {
                choices.Add(FrameList("crossTransfer" + index, "Marco de transferencia" + of, cross.Transfer, "En los postes de orilla del túnel central: le llegan sus vigas.",
                    choice => rack => PickTowerEditing.WithCrossSteel(rack, index, c => c with { Transfer = choice }), isOff));
                choices.Add(new SelectiveChoiceItem("crossJoint" + index, "Cómo llegan las vigas" + of,
                    new[]
                    {
                        new SelectiveChoiceOption(nameof(PickTowerTransferJoint.Web), "Al alma, bajan los postes"),
                        new SelectiveChoiceOption(nameof(PickTowerTransferJoint.Coped), "Recortada, al ras"),
                    }, cross.Joint.ToString(),
                    cross.Joint == PickTowerTransferJoint.Web ? "Bajo el patín de arriba: los postes de encima bajan " + PickTowerNumbers.Inches(cross.Drop) + "."
                        : "Con el patín recortado, al ras del marco de transferencia.",
                    value => Choose(() => Edit(rack => PickTowerEditing.WithCrossSteel(rack, index, c => c with { Joint = Enum.Parse<PickTowerTransferJoint>(value) }))), isOff));
                choices.Add(BeamList("crossTip" + index, "Punta que llega" + of, cross.Tip, "La placa de la punta que llega al alma; sin plantilla, la de su marco.",
                    choice => rack => PickTowerEditing.WithCrossSteel(rack, index, c => c with { Tip = choice }), isOff, noneLabel: "La de su marco"));
            }

            choices.Add(BeamList("crossTie" + index, "Separador de marco" + of, cross.Tie, "Entre un marco y el siguiente.",
                choice => rack => PickTowerEditing.WithCrossSteel(rack, index, c => c with { Tie = choice }), isOff || cross.Ties == 0));
            row.Show(choices, cross.Ties, enabled: !isOff);
        }

        private void WriteCrossTies(PickTowerSteelCrossRow row)
        {
            if (row.Ties.Value.HasValue) Write(rack => PickTowerEditing.WithCrossSteel(rack, row.Index, cross => cross with { Ties = row.Ties.Whole }));
            else Changed();
        }

        private SelectiveChoiceItem FrameList(string key, string label, PickTowerFrameChoice chosen, string hint, Func<PickTowerFrameChoice, Func<PickTowerRack, PickTowerRack>> put, bool isOff)
        {
            var options = new List<SelectiveChoiceOption> { new SelectiveChoiceOption(NoTemplateKey, "Elige una plantilla") };
            options.AddRange(_steelFrames.Select(template => new SelectiveChoiceOption(template.Id, template.Name)));
            var selected = chosen?.TemplateId is { } id && !string.IsNullOrWhiteSpace(id) ? id : NoTemplateKey;
            if (selected != NoTemplateKey && !_steelFrames.Any(template => SteelFrameTemplates.SameId(template.Id, selected)))
                options.Add(new SelectiveChoiceOption(selected, (chosen.TemplateName ?? "Plantilla") + " (la que lleva la torre)"));
            return new SelectiveChoiceItem(key, label, options, selected, hint, value => Choose(() => Edit(put(value == NoTemplateKey ? null
                : PickTowerSteelTemplates.ChoiceOf(_steelFrames.FirstOrDefault(template => SteelFrameTemplates.SameId(template.Id, value))) ?? chosen))), isOff);
        }

        private SelectiveChoiceItem BeamList(string key, string label, PickTowerBeamChoice chosen, string hint, Func<PickTowerBeamChoice, Func<PickTowerRack, PickTowerRack>> put, bool isOff,
            string noneLabel = "Elige una plantilla")
        {
            var options = new List<SelectiveChoiceOption> { new SelectiveChoiceOption(NoTemplateKey, noneLabel) };
            options.AddRange(_steelBeams.Select(template => new SelectiveChoiceOption(template.Id, template.Name)));
            var selected = chosen?.TemplateId is { } id && !string.IsNullOrWhiteSpace(id) ? id : NoTemplateKey;
            if (selected != NoTemplateKey && !_steelBeams.Any(template => SteelBeamTemplates.SameId(template.Id, selected)))
                options.Add(new SelectiveChoiceOption(selected, (chosen.TemplateName ?? "Plantilla") + " (la que lleva la torre)"));
            return new SelectiveChoiceItem(key, label, options, selected, hint, value => Choose(() => Edit(put(value == NoTemplateKey ? null
                : PickTowerSteelTemplates.ChoiceOf(_steelBeams.FirstOrDefault(template => SteelBeamTemplates.SameId(template.Id, value))) ?? chosen))), isOff);
        }

        // What the steel decided of the tower, and what is drawn of it.
        private IReadOnlyList<string> SteelLinesOf()
        {
            if (!ShowsSteel) return Array.Empty<string>();
            var lines = new List<string>();
            if (Draft.HasTunnel) lines.Add("Las cabeceras de arriba del túnel central empiezan a " + PickTowerNumbers.Inches(Draft.TunnelTop) + ": alto libre y " + PickTowerNumbers.Inches(Draft.TunnelBeam) + " de acero.");
            if (Draft.CrossTunnels.Count > 0) lines.Add("Los postes de arriba de los túneles transversales, a " + PickTowerNumbers.Inches(Draft.CrossTunnelTop) + ".");
            if (Draft.HasTunnel && Steel.Support == PickTowerTunnelSupport.Frames && Steel.Measure == PickTowerTunnelMeasure.InsideFrames)
                lines.Add("Ancho del túnel entre postes: " + PickTowerNumbers.Inches(Draft.TunnelWidth) + ".");
            if (_plans?.SteelCentralFree is double free) lines.Add("Paso libre entre las columnas de los marcos del túnel central: " + PickTowerNumbers.Inches(free) + ".");
            for (var i = 0; i < Draft.CrossTunnels.Count; i++)
                if (_plans?.SteelCrossFree is { } across && across.TryGetValue(i, out var along))
                    lines.Add("Túnel transversal " + (i + 1) + ": paso libre entre las columnas de sus marcos, " + PickTowerNumbers.Inches(along) + ".");
            for (var i = 0; i < Draft.CrossTunnels.Count && Draft.HasTunnel; i++)
                if (Steel.CrossAt(i) is { Joint: PickTowerTransferJoint.Web, Drop: > 0 } cross && PickTowerSteelSizes.HasFrames(Draft, i))
                    lines.Add("Túnel transversal " + (i + 1) + ": las vigas del túnel central y sus postes bajan " + PickTowerNumbers.Inches(cross.Drop) + " en su marco de transferencia.");
            if (_plans?.SteelCounts is { } counts && counts.Frames + counts.Beams + counts.Ties > 0)
                lines.Add("Se dibujan y se cuentan " + Count(counts.Frames, "marco rígido", "marcos rígidos") + ", " + Count(counts.Beams, "viga", "vigas") + " y " + Count(counts.Ties, "separador", "separadores") + ".");

            return lines;
        }

        private static string Count(int count, string one, string many) => count + " " + (count == 1 ? one : many);

        private void RaiseSteel()
        {
            foreach (var name in new[] { nameof(HasSteel), nameof(HasAnyTunnel), nameof(HasNoTunnel), nameof(ShowsSteel), nameof(SteelLines), nameof(HasSteelLines), nameof(SteelTemplatesText), nameof(SteelChangedText), nameof(HasSteelChanged),
                         nameof(CanUpdate), nameof(UpdateReason), nameof(UpdateToolTip), nameof(HeadReason) })
                OnPropertyChanged(name);
        }
    }

    /// <summary>I-79 (Lote 16): the steel of one tunnel across: its templates and how many separators go between two of its frames.</summary>
    public sealed class PickTowerSteelCrossRow : ObservableObject
    {
        private string _name = string.Empty;
        private IReadOnlyList<SelectiveChoiceItem> _choices = Array.Empty<SelectiveChoiceItem>();

        internal PickTowerSteelCrossRow(int index, Action<PickTowerSteelCrossRow> write)
        {
            Index = index;
            Ties = PickTowerField.Count("Separadores entre marcos (túnel " + (index + 1) + ")", PickTowerRules.MaxTies, _ => write(this), "A partes iguales entre dos marcos; 0: ninguno.", least: 0);
        }

        public int Index { get; }

        public string Name
        {
            get => _name;
            internal set => SetProperty(ref _name, value ?? string.Empty);
        }

        public IReadOnlyList<SelectiveChoiceItem> Choices => _choices;

        public PickTowerField Ties { get; }

        internal void Show(IReadOnlyList<SelectiveChoiceItem> choices, int ties, bool enabled)
        {
            if (SelectiveChoiceItem.RefreshList(ref _choices, choices)) OnPropertyChanged(nameof(Choices));
            Ties.IsEnabled = enabled;
            Ties.Show(ties);
        }
    }
}
