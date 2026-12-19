using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Globalization;
using System.Linq;
using RackCad.Application.BomItems;
using RackCad.Application.Persistence;
using RackCad.Application.ProjectVariables;

namespace RackCad.UI.VentanaRackCad
{
    /// <summary>The items of a draft for a copy of it: each row as it is written, with the item it gives (null when something is wrong), and those it was opened with.</summary>
    internal sealed record BomItemsPhoto(IReadOnlyList<(BomItemDraftRow Row, BomItemDocument Item)> Rows, IReadOnlyList<BomItemDocument> Opened);

    /// <summary>One measure of the rack a formula may use: how it is written, what it counts and what it is worth in the draft.</summary>
    public sealed record BomItemMeasure(string Written, string Meaning, string Value);

    /// <summary>
    /// One calculated item of the BOM in the tab: its piece, or the description of a custom one (ADR-0069), its length, its formula, the quantity
    /// it gives now and what is wrong.
    /// </summary>
    public sealed class BomItemRowItem : ObservableObject
    {
        private string _pieceId;
        private string _description;
        private bool _focusAsked;
        private string _length;
        private string _formula;
        private string _quantity = string.Empty;
        private string _pieceError = string.Empty;
        private string _lengthError = string.Empty;
        private string _formulaError = string.Empty;
        private string _notice = string.Empty;
        private int _position;

        internal BomItemRowItem(BomItemDraftRow row)
        {
            Id = row.Id;
            Kept = row.Kept;
            _pieceId = row.PieceId;
            _description = row.Description ?? string.Empty;
            _length = row.Length;
            _formula = row.Formula;
        }

        internal string Id { get; }

        internal BomItemDocument Kept { get; }

        /// <summary>The piece was chosen in its list: the draft takes it at once.</summary>
        internal Action Chosen { get; init; }

        public string PieceId
        {
            get => _pieceId;
            set
            {
                if (value == null || !SetProperty(ref _pieceId, value)) return; // null: the list lost its option for a moment, nobody chose it
                _focusAsked = IsCustom && string.IsNullOrWhiteSpace(_description); // its description is what it needs now: the box takes the focus
                OnPropertyChanged(nameof(IsCustom));
                Chosen?.Invoke();
            }
        }

        /// <summary>The piece is a custom one (ADR-0069): its description is written under the list.</summary>
        public bool IsCustom => BomPieces.IsCustomId(_pieceId);

        /// <summary>The description of a custom piece; kept while another piece is chosen, so going back to it does not lose it.</summary>
        public string Description { get => _description; set => SetProperty(ref _description, value ?? string.Empty); }

        /// <summary>
        /// Whether the box of the description was asked for, by choosing the custom piece while it had none; it is asked once, and the view gives
        /// the focus only when the choice was made in the open list.
        /// </summary>
        internal bool TakeFocusAsked()
        {
            var asked = _focusAsked;
            _focusAsked = false;
            return asked;
        }

        public string Length { get => _length; set => SetProperty(ref _length, value ?? string.Empty); }

        public string Formula { get => _formula; set => SetProperty(ref _formula, value ?? string.Empty); }

        public string Quantity { get => _quantity; private set => SetProperty(ref _quantity, value); }

        public string PieceError { get => _pieceError; private set => SetProperty(ref _pieceError, value); }

        public string LengthError { get => _lengthError; private set => SetProperty(ref _lengthError, value); }

        public string FormulaError { get => _formulaError; private set => SetProperty(ref _formulaError, value); }

        public string Notice { get => _notice; private set => SetProperty(ref _notice, value); }

        public string PieceAutomationName => "Pieza de la partida " + Number;

        public string DescriptionAutomationName => "Descripción de la partida " + Number;

        public string LengthAutomationName => "Longitud de la partida " + Number;

        public string FormulaAutomationName => "Fórmula de la cantidad de la partida " + Number;

        public string RemoveAutomationName => "Quitar la partida " + Number;

        private string Number => _position.ToString(CultureInfo.InvariantCulture);

        internal BomItemDraftRow ToDraft() => new BomItemDraftRow(Id, _pieceId, _length, _formula, Kept, _description);

        internal void Show(BomItemDraftReading reading, int position)
        {
            Quantity = reading.Quantity is int quantity ? quantity.ToString("N0", CultureInfo.InvariantCulture) : "—";
            PieceError = reading.PieceError ?? string.Empty;
            LengthError = reading.LengthError ?? string.Empty;
            FormulaError = reading.FormulaError ?? string.Empty;
            Notice = reading.Notice ?? string.Empty;
            if (!SetProperty(ref _position, position, nameof(PieceAutomationName))) return;
            OnPropertyChanged(nameof(DescriptionAutomationName));
            OnPropertyChanged(nameof(LengthAutomationName));
            OnPropertyChanged(nameof(FormulaAutomationName));
            OnPropertyChanged(nameof(RemoveAutomationName));
        }
    }

    /// <summary>
    /// The tab «Partidas del BOM» of the Selectivo (I-77, ADR-0063), the Dinámico, the Push Back and the Cantilever (I-77-L02): the pieces of the
    /// catalogue the rack does not draw, each one with the formula of its quantity. Its rows are a draft of the editor, as the properties: they
    /// make it «Modificado», «Descartar» drops them and its «Actualizar», or the insertion, writes them in the document of the rack. The
    /// quantity is the one of the draft now; it is stored nowhere.
    /// </summary>
    public sealed class RackBomItemsTabViewModel : ObservableObject
    {
        internal const string NotReadText = "Las variables del dibujo no se leyeron con el editor: para editar las partidas, vuelve a leer el rack del dibujo.";

        private readonly Func<ProjectVariablesReadResult, (BomItemContext Context, string Error)> _measure;
        private readonly IReadOnlyList<BomPiece> _catalogue;
        private readonly Func<bool> _isNewRack;
        private ProjectVariablesReadResult _variables;
        private BomItemContext _context;
        private string _unread = NotReadText;
        private bool _measured;
        private bool _shown;
        private IReadOnlyList<BomItemDocument> _opened = Array.Empty<BomItemDocument>();
        private IReadOnlyList<BomItemDraftReading> _readings = Array.Empty<BomItemDraftReading>();
        private bool _locked;

        /// <param name="measure">What the formulas read with those variables: the measures of the draft as it is now, or why they cannot be read.</param>
        /// <param name="isNewRack">Whether the rack is not in the drawing yet: then every item is judged whole.</param>
        internal RackBomItemsTabViewModel(Func<ProjectVariablesReadResult, (BomItemContext Context, string Error)> measure, IReadOnlyList<BomPiece> catalogue, Func<bool> isNewRack)
        {
            _isNewRack = isNewRack;
            _measure = measure;
            _catalogue = catalogue ?? Array.Empty<BomPiece>();
            Pieces = Offered(_catalogue);
        }

        /// <summary>What the formulas of the items read now; null when the variables were not read.</summary>
        internal BomItemContext Context
        {
            get
            {
                Measure(true);
                return _context;
            }
        }

        /// <summary>The variables of the drawing the items are counted with, as they were read last.</summary>
        internal ProjectVariablesReadResult Variables => _variables;

        /// <summary>The draft changed: the editor takes its items and measures its state again.</summary>
        public event Action Changed;

        public ObservableCollection<BomItemRowItem> Items { get; } = new();

        /// <summary>
        /// The option of a custom piece (ADR-0069), first, the pieces of the catalogue, and those of the items that it does not have, so no list
        /// goes blank.
        /// </summary>
        public IReadOnlyList<BomPiece> Pieces { get; private set; }

        public IReadOnlyList<BomItemMeasure> Measures { get; private set; } = Array.Empty<BomItemMeasure>();

        public bool CanEditItems => _unread == null && !_locked;

        public bool CanAddItem => CanEditItems && Items.Count < BomItemsDraft.MostItems;

        public bool HasNoItems => Items.Count == 0;

        public string ReadOnlyText => _unread ?? string.Empty;

        public string ItemsCount => Items.Count + " de " + BomItemsDraft.MostItems;

        public string TabHeader => HasProblems ? "Partidas del BOM (con problemas)" : "Partidas del BOM";

        public string ItemsNote =>
            "Piezas que el rack no dibuja y que su BOM cuenta: elige la pieza y escribe cuántas con una fórmula. Una que no está en el catálogo es «Personalizada»: "
            + "escribe su descripción. La cantidad se calcula cada vez que se pide el BOM, siempre hacia arriba. Van al borrador del rack y se escriben con él.";

        public string ItemsHelp
        {
            get
            {
                var names = _context?.VariableNames ?? Array.Empty<string>();
                return "Una fórmula usa números, + − * /, paréntesis, " + ProjectVariableDiagnosticText.FunctionNames + ", comparaciones, las medidas del rack y las variables del dibujo: "
                       + "«=Rack.Frentes * 2», «=SI(Rack.Frentes > 5, 2, 1)». "
                       + (names.Count == 0 ? "El dibujo no tiene variables de número ni Sí/No."
                           : "Variables: " + string.Join(", ", names.Take(30)) + (names.Count > 30 ? "…" : ".")
                             + " Un número con su unidad, 2[m], entra en pulgadas.");
            }
        }

        public bool IsDirty => !BomItemDocument.Same(_opened, Draft());

        public bool HasProblems => _readings.Any(reading => reading.IsWrong);

        /// <summary>Why «Actualizar» cannot write the items; empty when it can.</summary>
        public string BlockedText => !HasProblems ? string.Empty
            : _readings.Count(reading => reading.IsWrong) is var wrong && wrong == 1 ? "Partidas del BOM: hay 1 partida que corregir." : "Partidas del BOM: hay " + wrong + " partidas que corregir.";

        /// <summary>The items of the draft; one with something wrong goes with its text, so a copy of the draft shows it as it was.</summary>
        internal IReadOnlyList<BomItemDocument> Draft()
            => Items.Select((row, at) => at < _readings.Count && _readings[at].Item is { } item ? item : BomItemsDraft.Unfinished(row.ToDraft())).ToList();

        /// <summary>The items read with the rack, or those a new one is born with, and the variables of the drawing.</summary>
        internal void Load(IReadOnlyList<BomItemDocument> items, ProjectVariablesReadResult variables)
        {
            _variables = variables;
            _opened = BomItemDocument.CopyOf(items);
            Fill(_opened);
        }

        /// <summary>
        /// The items of a design of the library, each formula typed with the variables of this drawing (ADR-0057). What it returns is said when the
        /// draft opens: the ones to correct before the insertion; null when there are none.
        /// </summary>
        internal string LoadFromLibrary(IReadOnlyList<BomItemDocument> items, ProjectVariablesReadResult variables)
        {
            _variables = variables;
            _measured = false;
            var typed = BomItemsDraft.FromLibrary(items, items is { Count: > 0 } ? Context : null, out var notice, _catalogue);
            Load(typed, variables);
            return notice;
        }

        /// <summary>What was sent is the drawing now (the systems whose answer brings no read of the rack): it is what «Descartar» goes back to.</summary>
        internal void Written() => Load(Draft(), _variables);

        /// <summary>The items as they are now and as they were opened, for a copy of the draft or for «Volver a abrir».</summary>
        internal BomItemsPhoto Photo()
        {
            Reread();
            return new BomItemsPhoto(Items.Select((row, at) => (row.ToDraft(), _readings[at].Item)).ToList(), BomItemDocument.CopyOf(_opened));
        }

        /// <summary>
        /// A copy of a draft, or the one that is opened again, takes the items as its original has them, also what is wrong as it is written, over
        /// those its original was opened with: «Descartar» goes back to them, as it does with the design.
        /// </summary>
        internal void Take(BomItemsPhoto photo, ProjectVariablesReadResult variables)
        {
            _variables = variables;
            _opened = BomItemDocument.CopyOf(photo?.Opened);
            var rows = photo?.Rows ?? Array.Empty<(BomItemDraftRow Row, BomItemDocument Item)>();
            _measured = false;
            Measure(rows.Count > 0);
            OfferPieces(rows.Select(row => row.Row.PieceId));
            Show(rows.Select(row => BomItemsDraft.Renewed(row.Row, row.Item, _context, _isNewRack())).ToList());
        }

        /// <summary>«Descartar» of the editor: back to the items read with the rack, or written last.</summary>
        internal void Reset() => Fill(_opened);

        /// <summary>The variables were read again: the formulas are shown with their names of now and counted with their values.</summary>
        internal void TakeVariables(ProjectVariablesReadResult variables)
        {
            Reread(); // what is being written in a box counts too, with the variables it was written with
            var items = _readings.Select(reading => reading.Item).ToList();
            _variables = variables;
            _measured = false;
            Measure(Items.Count > 0);
            Show(Items.Select((row, at) => BomItemsDraft.Renewed(row.ToDraft(), items[at], _context, _isNewRack())).ToList());
        }

        /// <summary>The answer of a write: confirmed, the base is what the drawing holds now. Without a confirmation the draft stays as it was.</summary>
        internal void Answered(RackCad.Application.VentanaRackCad.RackDesignWritten written)
        {
            if (written?.Written == true && written.Confirmed is { Opens: true } confirmed) Load(confirmed.BomItems, confirmed.Variables ?? _variables);
        }

        /// <summary>The tab is shown, or another one is: when it is, the measures are those of the draft as it is now.</summary>
        internal void Show(bool shown)
        {
            _shown = shown;
            if (!shown) return;
            _measured = false;
            Recompute();
        }

        internal void Lock(bool locked)
        {
            if (_locked == locked) return;
            _locked = locked;
            RaiseAll();
        }

        /// <summary>
        /// What a write puts in the rack; null when it changes nothing of it. A new rack has nothing of before to compare with. Over a drawing that
        /// changed (<paramref name="over"/>, «Escribir encima») they always go: the ones that were opened, or none, may not be there any more.
        /// </summary>
        internal RackBomItemsWrite BuildWrite(bool isNewRack, bool over = false)
            => isNewRack ? (Items.Count == 0 ? null : new RackBomItemsWrite(null, Draft())) : over || IsDirty ? new RackBomItemsWrite(_opened, Draft(), over) : null;

        public void AddItem()
        {
            Measure(true);
            if (!CanAddItem) return;
            Items.Add(RowOf(new BomItemDraftRow(Guid.NewGuid().ToString("D"), string.Empty, string.Empty, string.Empty)));
            Recompute();
        }

        public void RemoveItem(BomItemRowItem row)
        {
            if (!CanEditItems || row == null || !Items.Remove(row)) return;
            Recompute();
        }

        /// <summary>What was typed goes to the draft (a box was left, or Enter).</summary>
        public void CommitItems() => Recompute();

        private void Fill(IReadOnlyList<BomItemDocument> items)
        {
            _measured = false;
            Measure(items.Count > 0);
            OfferPieces(items.Select(item => item.PieceId));
            Show(BomItemsDraft.RowsOf(items, _context));
        }

        private void OfferPieces(IEnumerable<string> ids)
        {
            var unknown = ids.Select(id => id?.Trim()).Where(id => !string.IsNullOrEmpty(id) && !BomPieces.IsCustomId(id) && BomPieces.Find(_catalogue, id) == null)
                .Distinct(StringComparer.OrdinalIgnoreCase).Select(id => new BomPiece(id, "no está en el catálogo", id)).ToList();
            Pieces = Offered(unknown.Count == 0 ? _catalogue : _catalogue.Concat(unknown).ToList());
            OnPropertyChanged(nameof(Pieces));
        }

        private static IReadOnlyList<BomPiece> Offered(IReadOnlyList<BomPiece> pieces) => new[] { BomPieces.CustomOption }.Concat(pieces).ToList();

        private void Show(IReadOnlyList<BomItemDraftRow> rows)
        {
            Items.Clear();
            foreach (var row in rows) Items.Add(RowOf(row));
            Recompute();
        }

        private BomItemRowItem RowOf(BomItemDraftRow row) => new BomItemRowItem(row) { Chosen = Recompute };

        // The measures of the rack are those of its BOM, so they are read only when there is something to count or the tab is looked at.
        private void Measure(bool needed)
        {
            if (_measured || !needed && !_shown) return;
            (_context, _unread) = _variables == null ? (null, NotReadText) : _measure(_variables);
            _measured = true;
            Measures = _context == null ? Array.Empty<BomItemMeasure>()
                : _context.Measures.Select(measure => new BomItemMeasure(measure.Written, measure.Meaning,
                    measure.Value is double value ? value.ToString("0.###", CultureInfo.InvariantCulture) : "—")).ToList();
            OnPropertyChanged(nameof(Measures));
        }

        private void Recompute()
        {
            Measure(Items.Count > 0);
            Reread();
            for (var i = 0; i < Items.Count; i++) Items[i].Show(_readings[i], i + 1);
            RaiseAll();
            Changed?.Invoke();
        }

        private void Reread() => _readings = BomItemsDraft.Read(Items.Select(row => row.ToDraft()).ToList(), _context, _catalogue, _isNewRack());

        private void RaiseAll()
        {
            foreach (var name in new[]
                     {
                         nameof(CanEditItems), nameof(CanAddItem), nameof(HasNoItems), nameof(ReadOnlyText), nameof(ItemsCount), nameof(TabHeader), nameof(ItemsHelp),
                         nameof(IsDirty), nameof(HasProblems), nameof(BlockedText),
                     })
                OnPropertyChanged(name);
        }
    }
}
