using System;
using System.Collections.Generic;
using System.Linq;
using RackCad.Application.Systems.Cantilever;
using RackCad.Application.Systems.Shared;
using RackCad.Domain.Systems.Shared;

namespace RackCad.Application.Renaming
{
    /// <summary>One definition that wants another name.</summary>
    public sealed record RackRenameBlock(string Key, string Current, string Wanted);

    /// <summary>
    /// Which definitions of a batch take the name they want (I-81 §2.7). A name is looked at as it will be at the END of the batch, so two racks can
    /// swap theirs and a chain can advance one place; a name kept by somebody else is not taken from them.
    /// </summary>
    public static class RackRenameBlockNames
    {
        /// <summary>AutoCAD does not take a longer name.</summary>
        public const int MaximumLength = 255;

        /// <summary>The definitions that change of name, by key. One that is not here keeps the one it has.</summary>
        public static IReadOnlyDictionary<string, string> Resolve(IReadOnlyList<RackRenameBlock> blocks, IEnumerable<string> allNames)
        {
            if (blocks == null) throw new ArgumentNullException(nameof(blocks));
            var moving = blocks.Where(WantsAnother).ToList();
            var leaving = new HashSet<string>(moving.Select(block => block.Current), StringComparer.OrdinalIgnoreCase);
            var taken = new HashSet<string>((allNames ?? Enumerable.Empty<string>()).Where(name => name != null && !leaving.Contains(name)), StringComparer.OrdinalIgnoreCase);

            // The first of the batch that wants a name has it; one that cannot have it keeps its own, which then nobody else can take. Each round
            // only takes definitions away, so it ends.
            while (true)
            {
                var given = new HashSet<string>(StringComparer.OrdinalIgnoreCase); // in the order of the table and, in a rack, of its definitions
                var staying = moving.Where(block => taken.Contains(block.Wanted) || !given.Add(block.Wanted)).ToList();
                if (staying.Count == 0) return moving.ToDictionary(block => block.Key, block => block.Wanted, StringComparer.Ordinal);
                foreach (var block in staying) taken.Add(block.Current);
                moving = moving.Except(staying).ToList();
            }
        }

        /// <summary>The rule of «Actualizar»: a name that only changes of case, or that cannot be written, is left as it is.</summary>
        public static bool WantsAnother(RackRenameBlock block)
            => !string.IsNullOrWhiteSpace(block.Wanted) && block.Wanted.Length <= MaximumLength && !string.Equals(block.Current, block.Wanted, StringComparison.OrdinalIgnoreCase);

        /// <summary>The name «Actualizar» gives to the definition of that view when its rack has that name (I-57); null or blank when it gives none.</summary>
        internal static string Of(RackRenameView view, string name)
        {
            var variant = view.Address.Address.Variant;
            var kind = view.Address.Address.Kind;
            switch (view.Address.SystemKind)
            {
                case RackSystemKind.SelectiveRack:
                    return kind == DimensionViewKind.Planta ? RackViewBaseName.LinkedPlanta(name)
                        : kind == DimensionViewKind.Lateral ? RackViewBaseName.LinkedLateral(name, variant.Index)
                        : RackViewBaseName.LinkedSelectiveFrontal(name, variant.Index, view.Facts.Fondos, variant.FondoSide);
                case RackSystemKind.PalletFlow:
                    return kind == DimensionViewKind.Planta ? RackViewBaseName.LinkedPlanta(name)
                        : kind == DimensionViewKind.Lateral ? RackViewBaseName.LinkedLateral(name, variant.Index)
                        : RackViewBaseName.LinkedFlowEnd(name, variant.FlowEnd);
                case RackSystemKind.PushBack:
                    return kind == DimensionViewKind.Planta ? RackViewBaseName.LinkedPlanta(name)
                        : kind == DimensionViewKind.Lateral ? RackViewBaseName.LinkedLateral(name, variant.Index)
                        : RackViewBaseName.LinkedPushBackCut(name, variant.PushBackEnd, variant.PushBackSide, view.Facts.IsComposite);
                case RackSystemKind.Cantilever:
                    return BlockNaming.SanitizeBlockName(RackViewBaseName.CantileverViewLabel(
                        name.Trim(), kind == DimensionViewKind.Planta ? CantileverViewKind.Planta : kind == DimensionViewKind.Lateral ? CantileverViewKind.Lateral : CantileverViewKind.Frontal, variant.Index));
                default:
                    return kind == DimensionViewKind.Planta ? RackViewBaseName.LinkedPlanta(name) : RackViewBaseName.LinkedBase(name);
            }
        }

        /// <summary>
        /// The same changes in an order the table of blocks accepts one by one: first to a temporary name the definitions whose name is still held by
        /// another one that also changes, then each to its own.
        /// </summary>
        public static IReadOnlyList<(string Key, string Name)> Steps(
            IReadOnlyList<(string Key, string Current, string Name)> changes, IEnumerable<string> allNames, Func<int, string> temporaryName)
        {
            if (changes == null) throw new ArgumentNullException(nameof(changes));
            if (temporaryName == null) throw new ArgumentNullException(nameof(temporaryName));
            var held = new HashSet<string>(changes.Select(change => change.Current), StringComparer.OrdinalIgnoreCase);
            var used = new HashSet<string>(allNames ?? Enumerable.Empty<string>(), StringComparer.OrdinalIgnoreCase);
            var wanted = new HashSet<string>(changes.Select(change => change.Name), StringComparer.OrdinalIgnoreCase);

            var steps = new List<(string Key, string Name)>();
            var next = 0;
            foreach (var change in changes.Where(change => wanted.Contains(change.Current)))
            {
                string name;
                do name = temporaryName(next++);
                while (used.Contains(name) || wanted.Contains(name) || held.Contains(name));
                steps.Add((change.Key, name));
            }

            steps.AddRange(changes.Select(change => (change.Key, change.Name)));
            return steps;
        }
    }
}
