using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using RackCad.Application.Systems.SteelBeams;
using RackCad.Application.Systems.SteelColumns;
using RackCad.Application.Systems.SteelFrames;
using RackCad.Domain.Systems.SteelFrames;
using static RackCad.UI.VentanaRackCad.SteelColumnPageViewModel;

namespace RackCad.UI.VentanaRackCad
{
    /// <summary>
    /// What the tabs «Marco» and «BOM» have; «Uniones» is in its own part, and the ones of a piece are its own page. A tab is made whole every time, which is cheap, and put only when its
    /// parts, or what they say, are others: its boxes and its lists read the frame of the page, so the ones that were there are right with only reading it again.
    /// </summary>
    public sealed partial class SteelFramePageViewModel
    {
        private const double Half = SteelColumnPageViewModel.Half;
        private const double Whole = SteelColumnPageViewModel.Whole;
        private const double InCard = 308; // a whole line, inside a card

        private bool _showsSums;

        private SteelFrameContent Content => _frame.Content;

        /// <summary>The sides there is something to say of: one, when both columns are the same.</summary>
        private IReadOnlyList<bool> Sides => _isSame ? new[] { false } : new[] { false, true };

        // To a sixteenth: what comes out of a sum of measures is not written to the last decimal.
        private static string Near(double value) => SteelBeamNumbers.Inches(Math.Round(value * 16) / 16);

        private static string Lower(string text) => char.ToLowerInvariant(text[0]) + text.Substring(1);

        private static string Capital(string text) => char.ToUpperInvariant(text[0]) + text.Substring(1);

        private string NameOf(string sectionId) => sectionId != null && _catalog.TryGetById(sectionId, out var section) ? section.DisplayName : sectionId ?? string.Empty;

        // What a tab has, in one line: when it is the same, only its cells are read again. What is only text goes in it whole.
        private static string ShapeOf(IEnumerable<MezzanineBlock> blocks) => string.Join("|", blocks.Select(block => block switch
        {
            SteelFrameCard card => "[" + card.Title + ":" + ShapeOf(card.Blocks) + "]",
            SteelFrameFacts facts => string.Join("/", facts.Facts),
            SteelFrameState state => state.Title + "/" + state.Why + "/" + state.Fits + "/" + state.Button?.Text,
            SteelFrameChoices choices => string.Join("/", choices.Choices.Select(choice => choice.Name + choice.Extra + choice.IsEnabled)),
            SteelFrameLines lines => string.Join("/", lines.Lines),
            SteelFrameDone done => done.Text,
            SteelFrameAction action => action.Button.Name,
            MezzanineNote note => note.Text.Text,
            MezzanineTable table when table.Heads.All(head => head.Text.Length == 0) => "=" + string.Join("/", table.Rows.SelectMany(row => row.Cells).OfType<MezzanineText>().Where(cell => !cell.IsNumber).Select(cell => cell.Text)), // a sum reads its numbers again
            _ => SteelColumnPageViewModel.ShapeOf(new[] { block }),
        }));

        private IReadOnlyList<MezzanineBlock> BlocksOf() => (_tab switch
        {
            SteelFramePageTab.Frame => FrameBlocks(),
            SteelFramePageTab.Joints => JointBlocks(),
            _ => BomBlocks(),
        }).ToList();

        // What goes over the pictures: in «Marco», whether the joints agree.
        private IReadOnlyList<MezzanineBlock> SideBlocksOf() => _tab == SteelFramePageTab.Frame && _check != null ? JointsShown.Select(isRight => StateOf(isRight, hasButton: true)).ToList<MezzanineBlock>() : new List<MezzanineBlock>();

        private static MezzanineCell Check(string name, string text, Func<bool> get, Action<bool> set, double width = Whole) => new MezzanineCheck(name, text, () => new[] { get() }, set).With(string.Empty, width);

        private static MezzanineFields Buttons(params MezzanineButton[] buttons) => new MezzanineFields(new MezzanineButtons(buttons).With(string.Empty, Whole));

        // ------------------------------------------------------------------ «Marco»

        // Marked, the column of the right is the one of the left.
        private void SetSame(bool isSame)
        {
            var before = _frame;
            _isSame = isSame;
            if (isSame) ChangeContent(content => content with { Right = content.Left });
            if (Equals(before, _frame)) Show(_frame);
        }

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
            yield return new MezzanineFields(Check("Las dos columnas iguales", "Las dos columnas iguales", () => _isSame, SetSame));
            foreach (var isRight in Sides) yield return ColumnCard(isRight);
            yield return BeamCard();
            if (_columns == null || _beams == null) yield return new MezzanineNote("Todavía no se leen las plantillas de columna y de viga del dibujo.");

            IEnumerable<MezzanineCell> Span(string label, string name, SteelFrameSpanMode mode) =>
                Pair(label, name, () => SpanOf(mode), span => Change(frame => frame with { SpanMode = mode, Span = span }), () => _frame.SpanMode == mode, SteelBeamRules.MostLength);
            yield return Title("El claro");
            yield return new MezzanineFields(Span("De eje a eje", "Claro de eje a eje", SteelFrameSpanMode.Axes).Concat(Span("Entre caras", "Claro entre caras", SteelFrameSpanMode.Faces)).ToArray());

            IEnumerable<MezzanineCell> Tall(string label, string name, SteelFrameHeightMode mode) =>
                Pair(label, name, () => HeightOf(mode), height => Change(frame => frame with { HeightMode = mode, Height = height }), () => _frame.HeightMode == mode, SteelColumnRules.MostHeight);
            yield return Title("La altura");
            yield return new MezzanineFields(Tall("Arriba de la viga", "Altura de arriba de la viga", SteelFrameHeightMode.TopOfBeam).Concat(Tall("Libre, abajo", "Altura libre, abajo", SteelFrameHeightMode.Clear)).ToArray());
            foreach (var block in AboveBlocks()) yield return block;

            if (_parts == null || HasErrors) yield break;
            yield return Buttons(new MezzanineButton("Las cuentas de los largos", _showsSums ? "▾ Las cuentas: de dónde sale cada largo" : "▸ Las cuentas: de dónde sale cada largo", () =>
            {
                _showsSums = !_showsSums;
                Refresh();
            }));
            if (!_showsSums) yield break;
            foreach (var block in Sum("La viga", () => SteelFrameSums.BeamOf(_parts), null)) yield return block;
            foreach (var isRight in Sides)
                foreach (var block in Sum(_isSame ? "Cada columna" : "La columna " + Letter(isRight), () => SteelFrameSums.ColumnOf(_parts, _parts.SideAt(isRight)), SteelFrameSums.CutTextOf(_parts.SideAt(isRight)))) yield return block;
        }

        private static string Letter(bool isRight) => isRight ? "B" : "A";

        // How much the columns go on over the beam, for the ones that do not say it.
        private IEnumerable<MezzanineBlock> AboveBlocks()
        {
            var ones = _parts == null ? Array.Empty<bool>() : Sides.Where(isRight => _parts.SideAt(isRight) is { IsOver: false, SaysAbove: false }).ToArray();
            if (ones.Length == 0) yield break;
            string Of(bool isRight) => _isSame ? "La columna" : "La columna " + Letter(isRight);
            yield return new MezzanineFields(ones.Select(isRight => Measure(Of(isRight) + " sigue arriba", Of(isRight) + " sigue arriba de la viga", () => Content.SideAt(isRight).Above,
                value => Change(frame => SteelFrameEditing.With(frame, isRight, _isSame, side => side with { Above = value })))).ToArray());
            yield return new MezzanineNote("Sale aquí porque " + (ones.Length == 2 ? "las columnas no lo dicen" : (_isSame ? "la columna" : Lower(Of(ones[0]))) + " no lo dice") + ". Si en «Columna» mides la viga desde la punta, este campo no aparece.");
        }

        // The lines are the same while the texts are: writing a measure only reads the numbers again. With an error there is no sum, and the tab is another one.
        private IEnumerable<MezzanineBlock> Sum(string title, Func<SteelFrameSum> sumOf, string about)
        {
            var sum = sumOf();
            MezzanineText Number(Func<SteelFrameSum, double> of, bool isStrong = false) => new MezzanineText(() => _parts == null || HasErrors ? string.Empty : Near(of(sumOf())), isStrong: isStrong, isNumber: true);
            yield return Title(title);
            var rows = sum.Lines.Select((line, at) => new MezzanineTableRow(new MezzanineText(line.Text), Number(now => at < now.Lines.Count ? Math.Abs(now.Lines[at].Value) : 0))).ToList();
            rows.Add(new MezzanineTableRow(new MezzanineText(sum.TotalText, isStrong: true), Number(now => now.Total, isStrong: true)) { StandsOut = true });
            if (sum.IsCutShorter) rows.Add(new MezzanineTableRow(new MezzanineText("Su perfil se corta a"), Number(now => now.Cut)));
            yield return new MezzanineTable(new[] { (string.Empty, 232.0), (string.Empty, 88) }, rows);
            if (sum.IsCutShorter && about != null) yield return new MezzanineNote(about);
        }

        // ------------------------------------------------------------------ «BOM»

        private IEnumerable<MezzanineBlock> BomBlocks()
        {
            if (HasErrors || _parts == null)
            {
                yield return new MezzanineNote(FixFirstText);
                yield break;
            }

            if (!_check.Fits) yield return new MezzanineNote("Hay uniones sin arreglar: la lista cuenta solo lo que traen hoy las piezas.");
            var components = SteelFrameBom.Build(_parts, _catalog).Components;
            for (var at = 0; at < components.Count; at++)
            {
                var component = components[at];
                yield return Title((component.Category == SteelBeamBom.Beam ? "La viga" : component.Quantity == 2 ? "Las dos columnas, " + component.Quantity + " iguales" : "La columna " + Letter(at > 0)) + ": " + component.Description);
                yield return new MezzanineTable(new[] { ("Pieza", 620.0), ("Cantidad", 80), ("Largo de corte", 120) }, component.Pieces.Select(piece => new MezzanineTableRow(
                    new MezzanineText(piece.Length > 0 && piece.ProfileId.Length > 0 && (piece.Category == SteelColumnBom.Section || piece.Category == SteelBeamBom.Section) ? "Perfil " + piece.Description : piece.Description),
                    new MezzanineText(() => (piece.Quantity * component.Quantity).ToString(CultureInfo.InvariantCulture), isNumber: true),
                    new MezzanineText(() => piece.Length > 0 ? Near(piece.Length) : "—", isNumber: true))));
            }

            yield return new MezzanineNote("Cada pieza se cuenta como la cuenta su propia página. Sin peso; no se cuentan anclas, tornillos, calzas ni soldadura.");
        }
    }
}
