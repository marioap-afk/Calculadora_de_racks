#nullable enable
using System;
using System.Collections.Generic;
using System.Linq;
using RackCad.Application.Persistence;
using RackCad.Application.Renaming;
using RackCad.Application.Systems.Shared;
using static RackCad.UI.Tests.SelectiveWindowFixtures;

namespace RackCad.UI.Tests
{
    /// <summary>
    /// I-81: Selectivo racks of a drawing in memory, read as the command reads them, and the batch of the window over them. Nothing here writes; what
    /// an «Aplicar» is given is what the test says.
    /// </summary>
    internal sealed class I81BatchRig
    {
        private readonly List<(string Id, string Name, int Fondos, string? LockedLayer)> _racks = new();

        public RackRenameBatch Batch { get; } = new();

        /// <summary>How many times the drawing was read: only a selection may do it.</summary>
        public int Reads { get; private set; }

        /// <summary>The work without writing the window says it has.</summary>
        public Dictionary<string, string> Drafts { get; } = new(StringComparer.OrdinalIgnoreCase);

        public IReadOnlyList<string> NewNames => Batch.Items.Select(item => item.Row.NewName ?? "—").ToList();

        public IReadOnlyList<string> RackIds => Batch.Items.Select(item => item.Row.RackId).ToList();

        /// <summary>Racks «A», «B»… of the drawing, from left to right, with that many fondos.</summary>
        public static I81BatchRig Of(params int[] fondos)
        {
            var rig = new I81BatchRig();
            for (var i = 0; i < fondos.Length; i++) rig.Add(((char)('A' + i)).ToString(), "Viejo " + (char)('A' + i), fondos[i]);
            rig.Select(rig._racks.Select(rack => rack.Id).ToArray());
            return rig;
        }

        public void Add(string id, string name, int fondos = 1, string? lockedLayer = null) => _racks.Add((id, name, fondos, lockedLayer));

        /// <summary>The drawing changes behind the window.</summary>
        public void Rename(string id, string name) => Change(id, rack => rack with { Name = name });

        public void Lock(string id) => Change(id, rack => rack with { LockedLayer = "COTAS" });

        private void Change(string id, Func<(string Id, string Name, int Fondos, string? LockedLayer), (string Id, string Name, int Fondos, string? LockedLayer)> change)
        {
            var place = _racks.FindIndex(rack => rack.Id == id);
            _racks[place] = change(_racks[place]);
        }

        /// <summary>«Seleccionar racks…», one by one and in that order.</summary>
        public void Select(params string[] ids) => Pick(ids, asClicks: true, isAddition: false);

        /// <summary>«Agregar…», one by one and in that order.</summary>
        public void AddPicked(params string[] ids) => Pick(ids, asClicks: true, isAddition: true);

        public void SelectWithAWindow(params string[] ids) => Pick(ids, asClicks: false, isAddition: false);

        private void Pick(IReadOnlyList<string> ids, bool asClicks, bool isAddition)
        {
            var before = isAddition ? Batch.Selection : RackRenameSelection.Empty;
            var turns = new RackRenameTurns(before.NextTurn);
            if (asClicks) foreach (var id in ids) turns.Added(new[] { "ref-" + id }, isClick: true);
            else turns.Added(ids.Select(id => "ref-" + id).ToList(), isClick: false);
            var selection = before.With(RackRenameSelection.Of(ids.Select(Picked).ToList(), turns));
            Batch.Show(selection, Read(selection), Drafts, isAddition);
        }

        private int PlaceOf(string id) => _racks.FindIndex(rack => rack.Id == id);

        /// <summary>Where that rack is now, from left to right; the place it has in the drawing when nobody moved it.</summary>
        public Dictionary<string, double> Moved { get; } = new();

        /// <summary>The reference picked of that rack is erased; the rack stays, with other views.</summary>
        public HashSet<string> WithoutReference { get; } = new();

        private RackRenamePicked Picked(string id)
            => new("ref-" + id, RackRenamePickedKind.Rack, id, DimensionViewKind.Frontal, RackRenameOrdering.Along((Moved.TryGetValue(id, out var x) ? x : PlaceOf(id) * 100.0, 0, 0), (1, 0, 0)), 0, PlaceOf(id), "def-" + PlaceOf(id));

        private List<RackRenamePicked> Found(RackRenameSelection selection)
            => selection.ReferenceKeys.Select(key => key.Substring("ref-".Length)).Where(id => !WithoutReference.Contains(id)).Select(Picked).ToList();

        /// <summary>A block of the drawing with data of RackCad nobody can read.</summary>
        public string? Unreadable { get; set; }

        public RackRenameReading Read(RackRenameSelection selection)
        {
            Reads++;
            var definitions = _racks.Select((rack, place) => new RackRenameDefinition("def-" + place, rack.Name, EnvelopeOf(rack.Id, rack.Name, rack.Fondos), 1, rack.LockedLayer, Array.Empty<RackRenameText>())).ToList();
            if (Unreadable != null) definitions.Add(new RackRenameDefinition("roto", Unreadable, null, 0, null, Array.Empty<RackRenameText>()));
            var snapshot = new RackRenameSnapshot(
                "dibujo", definitions, definitions.Select(definition => definition.BlockName).ToList(), ProjectVariablesReadResult.Absent(),
                Found(selection));
            return RackRenameReading.Of(snapshot, selection.RackIds, UiSupport.LoadCatalogSafe(), kind => kind == RackEmbedDocument.KindSelective ? "Selectivo" : null);
        }

        /// <summary>«Aplicar» on that drawing as it is now, with the rule of the product: the same plan or none.</summary>
        public RackRenameOutcome Apply(RackRenamePlan approved)
        {
            var reading = Read(approved.Request.Selection);
            var plan = RackRenamePlan.Of(reading, approved.Request.Now(Found(approved.Request.Selection)) with { Drafts = new Dictionary<string, string>(Drafts, StringComparer.OrdinalIgnoreCase) });
            return new RackRenameOutcome(plan.Signature == approved.Signature ? RackRenameOutcomeKind.Written : RackRenameOutcomeKind.Changed, plan, reading, false);
        }

        private static RackEmbedDocument EnvelopeOf(string id, string name, int fondos)
        {
            var design = fondos > 1 ? TwoFondos() : Structure();
            design.DepthCount = fondos;
            return RackEmbedComposer.Compose(
                null, RackEmbedDocument.KindSelective, id, name, RackEmbedDocument.ViewFrontal, -1, Store.Serialize(SelectivePalletDesignDocument.From(design, id, name)));
        }
    }
}
