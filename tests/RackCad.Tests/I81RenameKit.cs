using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Numerics;
using RackCad.Application.Catalogs;
using RackCad.Application.Persistence;
using RackCad.Application.Renaming;
using RackCad.Application.Systems.PickTower;
using RackCad.Domain.Systems.Selective;
using RackCad.Domain.Systems.Shared;

namespace RackCad.Tests
{
    /// <summary>
    /// I-81: the racks of the six systems as their commands write them — their own design, their own store and the envelope composer — and the
    /// options and orders of a renaming. Nothing here builds a JSON by hand: a test that needs a strange one edits the real one.
    /// </summary>
    internal static class I81RenameKit
    {
        /// <summary>That far along an axis of the drawing.</summary>
        public static BigInteger At(double value) => RackRenameOrdering.Along((value, 0, 0), (1, 0, 0));

        public const string Selective = RackEmbedDocument.KindSelective;
        public const string Dynamic = RackEmbedDocument.KindDynamic;
        public const string PushBack = RackEmbedDocument.KindPushBack;
        public const string Cabecera = RackEmbedDocument.KindCabecera;
        public const string Cama = RackEmbedDocument.KindCama;
        public const string Cantilever = RackEmbedDocument.KindCantilever;

        /// <summary>I-78 Lote 5: in the envelope and with its name decided, but the command refuses it (its views are not in RackViewCodec), so it is not in <see cref="Kinds"/>.</summary>
        public const string Mezzanine = RackEmbedDocument.KindMezzanine;

        /// <summary>I-79 Lote 12: the same as the mezzanine, with its name decided and refused by the command: its views are its own words too.</summary>
        public const string PickTower = RackEmbedDocument.KindPickTower;

        /// <summary>I-88: the same.</summary>
        public const string SteelBeam = RackEmbedDocument.KindSteelBeam;

        /// <summary>I-88: and the column.</summary>
        public const string SteelColumn = RackEmbedDocument.KindSteelColumn;

        /// <summary>And the frame.</summary>
        public const string SteelFrame = RackEmbedDocument.KindSteelFrame;

        /// <summary>The systems the command renames.</summary>
        public static readonly string[] Kinds = { Selective, Dynamic, PushBack, Cabecera, Cama, Cantilever };

        public static RackCatalog Catalog => LinkedPropertyContractCases.Catalog;

        /// <summary>The system as the BOM names it; null for a kind this build does not know, as the registry of the Plugin answers.</summary>
        public static string SystemName(string kind)
            => kind?.ToLowerInvariant() switch
            {
                Selective => "Selectivo",
                Dynamic => "Dinámico",
                PushBack => "Push Back",
                Cabecera => "Cabecera",
                Cama => "Cama",
                Cantilever => "Cantilever",
                Mezzanine => "Mezzanine",
                PickTower => "Torre de picking",
                SteelBeam => "Viga",
                SteelColumn => "Columna",
                SteelFrame => "Marco rígido",
                _ => null,
            };

        public static string Design(string kind, string name, int fondos = 1, Action<SelectivePalletDesign> change = null, bool label = true)
        {
            switch (kind)
            {
                case Selective:
                    var selective = DimensionViewScenarios.SelectiveDesign(DimensionDetail.None, fondos > 1);
                    selective.DepthCount = fondos;
                    selective.DrawRackName = label;
                    change?.Invoke(selective);
                    return new SelectivePalletDesignStore().Serialize(SelectivePalletDesignDocument.From(selective, "design", name));
                case Dynamic:
                    var dynamic = DimensionViewScenarios.DynamicPersistedDesign(DimensionDetail.None, Catalog);
                    dynamic.DrawRackName = label;
                    return new RackProjectStore().Serialize(RackProject.ForDynamic(dynamic));
                case PushBack:
                    var pushBack = DimensionViewScenarios.PushBackSingleSidedDesign(DimensionDetail.None);
                    pushBack.Structure.DrawRackName = label;
                    return new RackProjectStore().Serialize(RackProject.ForPushBack(pushBack));
                case Cabecera:
                    var cabecera = CabeceraLinkedPropertyTests.Formed();
                    cabecera.Name = name;
                    return new RackProjectStore().Serialize(RackProject.ForSelective(cabecera));
                case Cama:
                    return new FlowBedConfigurationStore().Serialize(CamaLinkedPropertyTests.Bed());
                case Cantilever:
                    var cantilever = CantileverRoundTwoCharacterizationTests.Reference();
                    cantilever.Name = name;
                    return new RackProjectStore().Serialize(RackProject.ForCantilever(cantilever));
                case Mezzanine:
                    return new RackProjectStore().Serialize(RackProject.ForMezzanine(MezzanineTestKit.Example() with { Name = name }));
                case PickTower:
                    return PickTowerDesign.JsonOf(PickTowerExample.Create() with { Name = name });
                case SteelBeam:
                    return new RackProjectStore().Serialize(RackProject.ForSteelBeam(SteelBeamTestKit.Beam() with { Name = name }));
                case SteelColumn:
                    return new RackProjectStore().Serialize(RackProject.ForSteelColumn(SteelColumnTestKit.Bare() with { Name = name }));
                case SteelFrame:
                    return new RackProjectStore().Serialize(RackProject.ForSteelFrame(SteelFrameTestKit.Sketch() with { Name = name }));
                default:
                    throw new ArgumentOutOfRangeException(nameof(kind), kind, "No hay un diseño de prueba de ese tipo.");
            }
        }

        /// <summary>The same design with one of its fields taken from a variable, as «Propiedades» links it.</summary>
        public static string Linked(string selectiveDesign, string token, string variable)
        {
            var store = new SelectivePalletDesignStore();
            var document = store.Deserialize(selectiveDesign);
            document.PropertyValues = new Dictionary<string, SelectivePropertyValueDocument> { [token] = SelectivePropertyValueDocument.ToProjectVariable(variable) };
            document.SchemaVersion = SelectivePalletDesignDocument.PromotedSchemaVersion;
            return store.Serialize(document);
        }

        public static RackEmbedDocument Embed(string kind, string id, string name, string view, int section, string design)
            => RackEmbedComposer.Compose(null, kind, id, name, view, section, design);

        /// <summary>Everything by its default, with the changes a test needs.</summary>
        public static RackNameOptions Options(string prefix = "", string start = "1", bool perFondo = false, RackNameNumbering numbering = RackNameNumbering.Numeric)
            => new RackNameOptions { Prefix = prefix, Start = start, PerFondo = perFondo, Numbering = numbering };

        /// <summary>Those racks in that order, put by hand. Nothing picked is behind them: <see cref="I81Drawing.Request"/> has it.</summary>
        public static RackRenameRequest Request(RackNameOptions options, params string[] rackIds)
            => new RackRenameRequest(
                RackRenameSelection.Empty, RackRenameOrder.Manual, rackIds.Select(id => new RackRenameEntry(id, true)).ToList(), options, new Dictionary<string, string>());

        public static RackRenameReading Read(RackRenameSnapshot snapshot, IReadOnlyCollection<string> rackIds) => RackRenameReading.Of(snapshot, rackIds, Catalog, SystemName);
    }

    /// <summary>The class data of the six systems.</summary>
    public sealed class I81Kinds : Xunit.TheoryData<string>
    {
        public I81Kinds()
        {
            foreach (var kind in I81RenameKit.Kinds) Add(kind);
        }
    }

    /// <summary>
    /// I-81: a drawing in memory, with what the renaming depends on in AutoCAD: a table of blocks that refuses a repeated name, the data of each
    /// definition as text, the texts drawn in it, its references, and a transaction that leaves everything or nothing. It counts what is read and
    /// written, can fail at any write, and can keep something else than what it was asked to. What only AutoCAD does — the clicks, the screen, the
    /// Undo — is not here: that is for the technical smoke.
    /// </summary>
    internal sealed class I81Drawing : IRackRenameDrawing
    {
        internal sealed record Text(string Key, string Value, double Height, string Layer);

        internal sealed record Definition(
            string Key, string BlockName, string Payload, bool IsExternal, IReadOnlyList<string> ReferenceLayers, IReadOnlyList<Text> Texts, bool HoldsOtherData = false);

        private readonly List<(string Reference, string Definition)> _selected = new();
        private readonly HashSet<string> _erased = new(StringComparer.Ordinal);
        private List<Definition> _definitions = new();
        private List<string> _blocks = new() { "*Model_Space", "*Paper_Space" };
        private int _next = 0x2A0;

        public string Identity { get; set; } = "dibujo-1";

        /// <summary>Where the reference picked of each definition is; the others are one after another, to the right.</summary>
        public Dictionary<string, (double X, double Y)> Places { get; } = new(StringComparer.Ordinal);

        public ProjectVariablesReadResult Variables { get; set; } = ProjectVariablesReadResult.Absent();

        public HashSet<string> LockedLayers { get; } = new(StringComparer.OrdinalIgnoreCase);

        public int Reads { get; private set; }

        public int Writes { get; private set; }

        public int Commits { get; private set; }

        public int Refreshed { get; private set; }

        /// <summary>The definition that has a reference inside another block, which confirming does not draw again.</summary>
        public string InsideAnotherBlock { get; set; }

        /// <summary>The write that fails, counted from 1; 0 for none.</summary>
        public int FailAt { get; set; }

        /// <summary>What the drawing keeps instead of the envelope it is given.</summary>
        public Func<string, string> Distort { get; set; }

        /// <summary>What else happens to the drawing with each envelope that is written.</summary>
        public Action<string> WithEachEnvelope { get; set; }

        public IReadOnlyList<Definition> Definitions => _definitions;

        public IReadOnlyList<string> Blocks => _blocks;

        /// <summary>One view of a rack, placed once and picked unless it is said otherwise. Returns its key.</summary>
        public string Add(
            string kind, string id, string name, string view = null, int section = -1, string design = null, string block = null, int references = 1, bool picked = true,
            string layer = "0", params Text[] texts)
        {
            var embed = I81RenameKit.Embed(kind, id, name, view, section, design ?? I81RenameKit.Design(kind, name));
            return AddRaw(new RackEmbedStore().Serialize(embed), block ?? name + (view == null ? string.Empty : " " + view + section.ToString(CultureInfo.InvariantCulture)), references, picked, layer, false, texts);
        }

        public string AddRaw(string payload, string block, int references = 1, bool picked = false, string layer = "0", bool isExternal = false, params Text[] texts)
        {
            var key = NewKey();
            _blocks.Add(block);
            _definitions.Add(new Definition(key, block, payload, isExternal, Enumerable.Repeat(layer, references).ToList(), texts));
            if (picked) _selected.Add(("R" + key, key));
            return key;
        }

        /// <summary>A text for <see cref="Add"/>; its key is its own.</summary>
        public Text Label(string value, double height, string layer = "ANOTACIONES") => new Text(NewKey(), value, height, layer);

        public void AddBlock(string name) => _blocks.Add(name);

        public void Change(string key, Func<Definition, Definition> change) => _definitions = _definitions.Select(definition => definition.Key == key ? change(definition) : definition).ToList();

        public void Erase(string key)
        {
            _blocks.Remove(Of(key).BlockName);
            _definitions = _definitions.Where(definition => definition.Key != key).ToList();
        }

        /// <summary>The reference picked of that definition is not in the drawing any more; the definition stays.</summary>
        public void EraseReference(string key) => _erased.Add(_selected.Single(picked => picked.Definition == key).Reference);

        /// <summary>The reference picked of that definition draws another one now.</summary>
        public void Repoint(string from, string to)
        {
            var at = _selected.FindIndex(picked => picked.Definition == from);
            _selected[at] = (_selected[at].Reference, to);
        }

        public Definition Of(string key) => _definitions.Single(definition => definition.Key == key);

        public RackEmbedDocument EmbedOf(string key) => new RackEmbedStore().Deserialize(Of(key).Payload);

        /// <summary>The names the racks have now, by RackId, every one that any of their views says.</summary>
        public IReadOnlyDictionary<string, string> Names()
            => _definitions.Select(definition => RackRenameEnvelope.Read(definition.Payload)).Where(embed => embed != null)
                .GroupBy(embed => embed.Id, StringComparer.OrdinalIgnoreCase).ToDictionary(group => group.Key, group => string.Join("|", group.Select(embed => embed.Name).Distinct()), StringComparer.OrdinalIgnoreCase);

        /// <summary>Everything the drawing holds, to compare it whole before and after.</summary>
        public string Everything()
            => string.Join("\n", _blocks.OrderBy(name => name, StringComparer.Ordinal)) + "\n" + string.Join("\n", _definitions.Select(definition =>
                definition.Key + "|" + definition.BlockName + "|" + definition.Payload + "|" + string.Join(",", definition.ReferenceLayers) + "|"
                + string.Join(",", definition.Texts.Select(text => text.ToString()))));

        public RackRenameSnapshot Read(IReadOnlyCollection<string> rackIds)
        {
            Reads++;
            return new RackRenameSnapshot(
                Identity, _definitions.Where(definition => !definition.IsExternal).Select(Snapshot).ToList(), _blocks.ToList(), Variables, Picked());
        }

        /// <summary>The references that were picked and are in the drawing, as the adapter says them.</summary>
        private List<RackRenamePicked> Picked()
        {
            var found = new List<RackRenamePicked>();
            for (var i = 0; i < _selected.Count; i++)
            {
                var (reference, key) = _selected[i];
                var definition = _definitions.FirstOrDefault(candidate => candidate.Key == key);
                if (definition == null || _erased.Contains(reference)) continue;
                var embed = RackRenameEnvelope.Read(definition.Payload);
                var place = Places.TryGetValue(key, out var given) ? given : (X: i * 100.0, Y: 0.0);
                found.Add(string.IsNullOrWhiteSpace(embed?.Id)
                    ? new RackRenamePicked(reference, RackRenamePickedKind.WithoutIdentity)
                    : new RackRenamePicked(reference, RackRenamePickedKind.Rack, embed.Id, RackRenameEnvelope.ViewOf(embed), I81RenameKit.At(place.X), I81RenameKit.At(place.Y), i, key));
            }

            return found;
        }

        public RackRenameDefinition ReadBack(string definitionKey) => Snapshot(Of(definitionKey));

        public void WriteEnvelope(string definitionKey, RackEmbedDocument embed)
        {
            Written();
            var payload = new RackEmbedStore().Serialize(embed);
            Change(definitionKey, definition => definition with { Payload = Distort == null ? payload : Distort(payload) });
            WithEachEnvelope?.Invoke(definitionKey);
        }

        public void WriteLabel(string textKey, string text)
        {
            Written();
            _definitions = _definitions
                .Select(definition => definition with { Texts = definition.Texts.Select(found => found.Key == textKey ? found with { Value = text } : found).ToList() })
                .ToList();
        }

        public void RenameBlock(string definitionKey, string name)
        {
            Written();
            var current = Of(definitionKey).BlockName;
            if (_blocks.Any(block => !string.Equals(block, current, StringComparison.OrdinalIgnoreCase) && string.Equals(block, name, StringComparison.OrdinalIgnoreCase)))
                throw new InvalidOperationException("eDuplicateRecordName: " + name);
            _blocks[_blocks.IndexOf(current)] = name;
            Change(definitionKey, definition => definition with { BlockName = name });
        }

        public bool RefreshReferences(string definitionKey)
        {
            Refreshed++;
            return definitionKey != InsideAnotherBlock;
        }

        /// <summary>One operation of the command: it is confirmed only when the run says it wrote, and a failure leaves the drawing as it was.</summary>
        public RackRenameOutcome Apply(RackRenamePlan approved, Func<IReadOnlyCollection<string>, IReadOnlyDictionary<string, string>> drafts = null)
        {
            var (definitions, blocks) = (_definitions, _blocks.ToList());
            try
            {
                var outcome = RackRenameRun.Apply(this, approved, drafts ?? (_ => approved.Request.Drafts), I81RenameKit.Read);
                if (outcome.Kind == RackRenameOutcomeKind.Written) Commits++;
                else (_definitions, _blocks) = (definitions, blocks);
                return outcome;
            }
            catch
            {
                (_definitions, _blocks) = (definitions, blocks);
                throw;
            }
        }

        /// <summary>The plan of those racks on the drawing as it is.</summary>
        public RackRenamePlan Plan(RackNameOptions options, params string[] rackIds) => Plan(Request(options, RackRenameOrder.Manual, rackIds));

        /// <summary>
        /// What the window asks for when the references picked of those racks are clicked one by one; with «manual», in the order given, and otherwise in
        /// the one of the criterion.
        /// </summary>
        public RackRenameRequest Request(RackNameOptions options, RackRenameOrder order, params string[] rackIds)
        {
            var picked = Picked().Where(one => rackIds.Contains(one.RackId, StringComparer.OrdinalIgnoreCase)).ToList();
            var turns = new RackRenameTurns(1);
            foreach (var one in picked) turns.Added(new[] { one.ReferenceKey }, isClick: true);
            var selection = RackRenameSelection.Of(picked, turns);
            var ordered = order == RackRenameOrder.Manual ? rackIds : RackRenameOrdering.Order(selection.Picks, order).RackIds.ToArray();
            return I81RenameKit.Request(options, ordered) with { Selection = selection, Order = order };
        }

        public RackRenamePlan Plan(RackRenameRequest request)
        {
            var rackIds = request.Entries.Select(entry => entry.RackId).ToList();
            return RackRenamePlan.Of(I81RenameKit.Read(Read(rackIds), rackIds), request);
        }

        private RackRenameDefinition Snapshot(Definition definition)
            => new RackRenameDefinition(
                definition.Key, definition.BlockName, RackRenameEnvelope.Read(definition.Payload), definition.ReferenceLayers.Count, definition.ReferenceLayers.FirstOrDefault(LockedLayers.Contains),
                definition.Texts.Select(text => new RackRenameText(text.Key, text.Value, text.Height, LockedLayers.Contains(text.Layer) ? text.Layer : null)).ToList(),
                definition.HoldsOtherData);

        private void Written()
        {
            Writes++;
            if (Writes == FailAt) throw new InvalidOperationException("fallo inducido en la escritura " + FailAt.ToString(CultureInfo.InvariantCulture));
        }

        private string NewKey() => (_next++).ToString("X", CultureInfo.InvariantCulture);
    }
}
