using System;
using System.Collections.Generic;
using System.Linq;
using RackCad.Application.Catalogs;
using RackCad.Application.ProjectVariables;
using RackCad.Application.Systems.Selective;
using RackCad.Application.Systems.PushBack;
using RackCad.Domain.RackFrames;
using RackCad.Domain.Systems.PushBack;

namespace RackCad.Application.VentanaRackCad
{
    /// <summary>What the draft of a Push Back answers about its fields governed by variables (I-74 Lote 17, ADR-0064).</summary>
    public sealed partial class PushBackDraftEditor
    {
        private protected override RackCatalog LinkCatalog => Catalog;

        private protected override bool TryGetLinked(PropertyId element, out DraftLinkedProperty row)
        {
            row = PushBackLinkedProperties.TryGet(element, out var found) ? found : null;
            return row != null;
        }

        private protected override bool Has(DraftLinkedProperty row) => PushBackLinkedProperties.Has(this, (PushBackLinkedProperty)row);

        // The design of a rack whose side B holds nothing has no side B, and the links of its fields have nowhere to be.
        private protected override bool Stays(DraftLinkedProperty row, LinkedRackDesign design)
            => Has(row) && (HasSideB || !(((PushBackLinkedProperty)row).Of.TwoWay || row.Place is { A: > 0 } at && SelectivePlace.IsSided(at.Kind)));

        private protected override LinkedDraftEditor LinkProbe(IReadOnlyDictionary<PropertyId, string> names)
        {
            if (Design == null) return null;
            var probe = new PushBackDraftEditor(Catalog) { State = Capture(), Computation = Computation };
            probe.RestoreLinks(SnapshotLinks());
            return probe;
        }

        internal override bool ComposeLinks(out string error)
        {
            var composed = Recompose();
            error = composed ? null : LastError;
            return composed;
        }

        internal override LinkedRackDesign ComposedDesign => LinkedRackDesign.Of(Design);

        internal override string ComposedBlock => IsOutputBlocked ? OutputStatus ?? "El rack tiene un aviso que impide escribirlo." : null;

        /// <summary>The links of the design this draft was loaded with, now with what their variables are called.</summary>
        internal void NameLinks(PushBackDesign design, IReadOnlyDictionary<PropertyId, string> names) => LoadLinks(design.ValueLinks, names);

        private protected override string StructuralLinkRefusal()
            => SelectiveFormedOnlyBinding.Refusal(State.HeaderConstruction, IsLinked(PushBackLinkedProperties.PostPeralte), IsLinked(PushBackLinkedProperties.Post))
               ?? BlankRefusal()
               // A side B marked by hand that holds nothing yet is no side of the design, and the design would go on saying what the variable says:
               // its mark is of the variable too.
               ?? (IsTwoSided && !HasSideB ? LinkReasonOf(PushBackLinkedProperties.TwoWay) : null);

        /// <summary>
        /// «Frente en blanco» governed by a variable keeps the rule of its field by hand: a rack holds load in one front at least. And it never
        /// takes the last front of side B, because that is taking the side out of the rack with everything it has: there is a field for it.
        /// </summary>
        private string BlankRefusal()
        {
            var linked = LinkedElements.Where(element => SelectivePlace.BaseOf(element) == PushBackLinkedProperties.Blank).ToList();
            if (linked.Count == 0) return null;
            if (!Sides().Any(side => Side(side).Structure.Fronts.Any(front => front.IsActive))) return "Al menos un frente del rack debe permanecer activo.";
            return IsTwoSided && !HasSideB && linked.Any(element => PushBackLinkedProperties.TryGet(element, out var row) && row.Place is { A: > 0 })
                ? "El lado B se quedaría sin ningún frente con carga. Para quitarlo, usa «Rack de dos sentidos (lado B)»."
                : null;
        }

        // A derived post with no reinforcement has no height of it in the design. Governed by a variable it is kept, as the Dinámico keeps it: the
        // design has to say the number of its link, and the drawing and the BOM read it only where there is a reinforcement.
        private void KeepLinkedReinforcement()
        {
            if (IsLinked(PushBackLinkedProperties.Reinforcement)) Design.Structure.DerivedPostReinforcementHeight = State.Advanced.DerivedPostReinforcementHeight;
        }

        // ------------------------------------------------------------------ how the structure is put

        /// <summary>
        /// The type of cabecera of a variable (I-74 Lote 18): the rack takes the post a new one of that type has, with its peralte. With the type it
        /// has nothing changes, so a post chosen by hand stays.
        /// </summary>
        internal void PutHeaderType(double value)
        {
            if (HeaderTypes.Of(value) is not { } type || type == State.HeaderConstruction || RackHeaderPosts.Default(Catalog, type) is not { } post) return;
            State.HeaderConstruction = type;
            State.PostCatalogId = post.Id.Trim();
            State.PostPeralte = type == FrameConstruction.StructuralBolted ? post.Width : PushBackEditorInputs.NewDesign().PostPeralte;
        }

        /// <summary>The rack has a side B that holds something: what its design calls a rack of two ways. «Dos sentidos» with every front in blank is not one yet.</summary>
        public bool HasSideB => IsTwoSided && Side(PushBackSide.B).Structure.Fronts.Any(front => front.IsActive);

        /// <summary>
        /// «Rack de dos sentidos». A side B that had a configuration comes back with it; one that holds nothing yet is born as side A, with its same
        /// fronts and cells: by hand it is born in blank, and a variable would leave a rack of one way that says it is of two.
        /// </summary>
        internal void PutTwoWay(bool twoWay)
        {
            SetSideBPresent(twoWay);
            if (!twoWay || HasSideB) return;
            Side(PushBackSide.B).Restore(Side(PushBackSide.A).Snapshot());
        }

        /// <summary>
        /// The fronts of the rack become <paramref name="count"/>: the new ones copy the last one in each side, in blank where it is, and with its
        /// beds; the rest leave from the end. By hand the new ones copy the front that is chosen, and a variable has none.
        /// </summary>
        internal void PutFrontCount(int count)
        {
            var last = SlotCount - 1;
            foreach (var side in Sides())
            {
                var state = Side(side);
                var active = last < state.Structure.Count && state.Structure.Fronts[last].IsActive;
                state.PutFrontCount(count, last);
                for (var front = last + 1; front < count; front++)
                {
                    // A new front is rack in one side at least.
                    state.Structure.Fronts[front].IsActive = active || (side == PushBackSide.A && !Sides().Any(other => IsPresent(other, last)));
                }
            }

            if (!IsTwoSided) return;
            for (var front = last + 1; front < count; front++)
                for (var level = 0; level < MaxLevels(); level++) CopyBeds(last, level, front, level);
        }

        /// <summary>The levels of a front of a side become <paramref name="count"/>: the new ones copy the last one the front has, with its beds.</summary>
        internal void PutLevels(PushBackSide side, int front, int count)
        {
            var before = LevelsAt(side, front);
            Side(side).PutLevels(front, count);
            if (!IsTwoSided) return;
            var other = LevelsAt(side == PushBackSide.A ? PushBackSide.B : PushBackSide.A, front);
            for (var level = before; level < count; level++) if (level >= other) CopyBeds(front, before - 1, front, level); // a level the rack did not have
        }

        private void CopyBeds(int front, int level, int toFront, int toLevel)
        {
            Composite.SetCell(toFront, toLevel, Composite.StoredTopologyAt(front, level), Composite.DirectionAt(front, level));
            Composite.SetCorridaDepth(toFront, toLevel, Composite.CorridaDepthAt(front, level));
        }

        /// <summary>
        /// The beds a cell of the rack asks for, also where one of its sides has no front there and gives only the other
        /// (<see cref="BedsAt"/>): what its list wrote.
        /// </summary>
        internal PushBackCellBeds StoredBedsAt(int front, int level)
            => Composite.StoredTopologyAt(front, level) switch
            {
                PushBackCellTopology.SoloA => PushBackCellBeds.SoloA,
                PushBackCellTopology.SoloB => PushBackCellBeds.SoloB,
                PushBackCellTopology.Corrida => Composite.DirectionAt(front, level) == PushBackRunDirection.BToA ? PushBackCellBeds.CorridaBToA : PushBackCellBeds.CorridaAToB,
                _ => PushBackCellBeds.Encontradas,
            };

        // ------------------------------------------------------------------ the safety, as the links read it

        /// <summary>
        /// A copy of the safety as the draft has it NOW, without what the last recomposition resolved: a variable changes several fields before the
        /// rack is recomposed. Every post has its two faces here: where a front is in blank its length waits, as by hand.
        /// </summary>
        internal PushBackSafetyCopy LinkedSafety()
            => new PushBackSafetyCopy(State.SafetySelections, Composite.Of(PushBackSide.A).DefensePieceId, Composite.Of(PushBackSide.B).DefensePieceId, IsTwoSided, SafetyPostCount, null);

        /// <summary>The levels of the desviador at each post, the ones of a front in blank too: they wait for it.</summary>
        internal IReadOnlyList<int> LinkedDesviadorLevels()
            => Enumerable.Range(0, SafetyPostCount)
                .Select(post => Sides().Max(side => Math.Max(LevelsAt(side, post - 1), LevelsAt(side, post)))).ToList();
    }
}
