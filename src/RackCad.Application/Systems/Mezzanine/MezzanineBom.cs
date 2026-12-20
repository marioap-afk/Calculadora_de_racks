using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using RackCad.Application.Bom;
using RackCad.Application.Catalogs;
using RackCad.Application.Systems.Selective;
using RackCad.Domain.RackFrames;
using RackCad.Domain.Systems.Dynamic;
using RackCad.Domain.Systems.Mezzanine;

namespace RackCad.Application.Systems.Mezzanine
{
    /// <summary>The groups the page shows the BOM of a mezzanine in.</summary>
    public enum MezzanineBomGroup
    {
        Frames = 0,
        LoadBeams = 1,
        FloorBeams = 2,
        Floor = 3,
        EndsAndAccesses = 4,
    }

    /// <summary>One component of the BOM of a mezzanine and the group of the page it is in.</summary>
    public sealed record MezzanineBomEntry(MezzanineBomGroup Group, BomComponent Component);

    /// <summary>
    /// I-78 (Lote 5, ADR-0077): the BOM of a mezzanine. What a line is made of (cabeceras, largueros and parrillas) is counted by the BOM of the
    /// Selectivo, run by run; the mezzanine adds what is not of a rack: the single posts, the separators of two racks back to back, what holds the
    /// floors and covers them, and the accesses. The pieces the library has no block for are counted by their name.
    /// </summary>
    public static class MezzanineBom
    {
        public const string SinglePost = "Poste individual";
        public const string Surface = "Superficie";
        public const string Floor = "Piso";
        public const string Access = "Acceso";

        public const string JoistId = "CARGADOR_LAMINA_CAL_14";
        public const string AisleBeamId = "VIGA_IPR_6X4";

        private const double SquareInchInMeters = 0.00064516;

        public static string LabelOf(MezzanineBomGroup group) => group switch
        {
            MezzanineBomGroup.Frames => "Cabeceras y postes",
            MezzanineBomGroup.LoadBeams => "Largueros de carga",
            MezzanineBomGroup.FloorBeams => "Largueros de piso",
            MezzanineBomGroup.Floor => "Piso",
            _ => "Extremos y accesos",
        };

        /// <summary>The BOM of a mezzanine; one with errors throws <see cref="ArgumentException"/>, as it has no views either.</summary>
        public static BillOfMaterials Build(MezzanineRack rack, RackCatalog catalog)
        {
            if (rack == null) throw new ArgumentNullException(nameof(rack));
            if (MezzanineRules.ErrorsOf(rack, catalog).FirstOrDefault() is string error) throw new ArgumentException("El mezzanine tiene errores: no se cuenta. " + error, nameof(rack));
            return Build(new MezzanineAssembly(rack, catalog));
        }

        public static BillOfMaterials Build(MezzanineAssembly assembly) => new BillOfMaterials(Merged(Entries(assembly)
            .Select(entry => entry with { Group = default })).Select(entry => entry.Component).ToList());

        /// <summary>The components by the groups of the page; a larguero that is of load and of floor too is in both.</summary>
        public static IReadOnlyList<MezzanineBomEntry> EntriesOf(MezzanineAssembly assembly) => Merged(Entries(assembly)).OrderBy(entry => entry.Group).ToList();

        /// <summary>How many posts rise as railing.</summary>
        public static int RailingPosts(MezzanineRack rack)
        {
            var count = 0;
            for (var line = 0; line < rack.Lines.Count; line++)
                for (var post = 0; post <= rack.CellCount; post++)
                    foreach (var face in MezzanineRules.FacesOf(rack.Lines[line].Kind))
                        if (MezzanineRules.HasRailing(rack, line, post, face)) count++;
            return count;
        }

        private static IEnumerable<MezzanineBomEntry> Entries(MezzanineAssembly assembly)
        {
            var rack = assembly.Rack;
            for (var line = 0; line < rack.Lines.Count; line++)
            {
                foreach (var (first, last) in MezzanineRules.RunsOf(rack, line))
                {
                    // The load levels with everything else of the rack, and then the floors, of which only the largueros are left to count.
                    if (rack.Lines[line].Kind == MezzanineLineKind.Rack)
                    {
                        var loads = SelectiveBomBuilder.Build(assembly.SystemOf(line, first, last, MezzanineParts.Loads), assembly.Catalog).Components;
                        SayUntied(assembly, line, first, last, loads);
                        foreach (var component in loads)
                            yield return new MezzanineBomEntry(component.Category == BomBuilder.Cabecera ? MezzanineBomGroup.Frames : MezzanineBomGroup.LoadBeams, component);
                        foreach (var surface in Surfaces(assembly, line, first, last)) yield return new MezzanineBomEntry(MezzanineBomGroup.LoadBeams, surface);
                    }
                    else
                        for (var post = first; post <= last + 1; post++)
                            yield return new MezzanineBomEntry(MezzanineBomGroup.Frames, PostOf(assembly, line, post));

                    foreach (var component in SelectiveBomBuilder.Build(assembly.SystemOf(line, first, last, MezzanineParts.Floors), assembly.Catalog).Components)
                        if (component.Category == SelectiveBomBuilder.Beam) yield return new MezzanineBomEntry(MezzanineBomGroup.FloorBeams, component);
                    if (rack.Railing.Kind != MezzanineRailingKind.Rails) continue;
                    foreach (var component in SelectiveBomBuilder.Build(assembly.SystemOf(line, first, last, MezzanineParts.Rails), assembly.Catalog).Components)
                        if (component.Category == SelectiveBomBuilder.Beam) yield return new MezzanineBomEntry(MezzanineBomGroup.EndsAndAccesses, component);
                }
            }

            foreach (var separator in Separators(assembly)) yield return new MezzanineBomEntry(MezzanineBomGroup.Frames, separator);
            foreach (var piece in FloorPieces(assembly)) yield return new MezzanineBomEntry(MezzanineBomGroup.Floor, piece);
            foreach (var separator in RailSeparators(assembly)) yield return new MezzanineBomEntry(MezzanineBomGroup.EndsAndAccesses, separator);
            foreach (var access in Accesses(assembly)) yield return new MezzanineBomEntry(MezzanineBomGroup.EndsAndAccesses, access);
        }

        // A cabecera that rises with nothing between its posts over the last floor, as beside a stair, has other pieces than the ones tied there: it says so, or two rows
        // of the BOM would read the same.
        private static void SayUntied(MezzanineAssembly assembly, int line, int first, int last, IReadOnlyList<BomComponent> components)
        {
            var rack = assembly.Rack;
            for (var post = first; post <= last + 1; post++)
            {
                var (front, back) = (MezzanineRules.HasRailing(rack, line, post, MezzanineFace.Up), MezzanineRules.HasRailing(rack, line, post, MezzanineFace.Down));
                if ((!front && !back) || MezzanineRails.BraceOf(rack, line, post, front, back) != MezzanineBrace.None) continue;
                var pieces = PiecesOf(BomBuilder.Build(assembly.CabeceraAt(line, post), assembly.Catalog, front ? rack.Railing.Rise : 0.0, back ? rack.Railing.Rise : 0.0).Lines);
                var untied = front && back ? ", sin celosía" : ", sin diagonal";
                foreach (var component in components)
                    if (component.Category == BomBuilder.Cabecera && !component.Description.EndsWith(untied, StringComparison.Ordinal) && PiecesOf(component.Pieces) == pieces) component.Description += untied;
            }
        }

        private static string PiecesOf(IEnumerable<BomLine> pieces) => string.Join("|", pieces.Select(piece => piece.Category + "~" + piece.ProfileId + "~" + MezzanineNumbers.Plain(piece.Length) + "~" + piece.Quantity).OrderBy(text => text, StringComparer.Ordinal));

        // The post of a line of posts with its plate and its reinforcement: the front half of its cabecera, with no celosía.
        private static BomComponent PostOf(MezzanineAssembly assembly, int line, int post)
        {
            var cabecera = assembly.CabeceraAt(line, post);
            var rise = MezzanineRules.HasRailing(assembly.Rack, line, post, MezzanineFace.Up) ? assembly.Rack.Railing.Rise : 0.0;
            var reinforcement = MezzanineRules.SingleReinforcementAt(assembly.Rack, line, post, assembly.Height);
            var reinforced = reinforcement <= 0.0 ? string.Empty : reinforcement >= cabecera.Height ? " reforzado" : " reforzado hasta " + MezzanineNumbers.Plain(reinforcement) + "\"";
            var half = new RackFrameConfiguration { Height = cabecera.Height, Depth = cabecera.Depth, LeftPost = cabecera.LeftPost, LeftBasePlate = cabecera.LeftBasePlate, RightPost = null, RightBasePlate = null };
            return new BomComponent
            {
                Category = SinglePost,
                ProfileId = cabecera.LeftPost.PostCatalogId,
                Description = SinglePost + " " + MezzanineNumbers.Plain(cabecera.Height) + "\"" + reinforced + (rise > 0.0 ? " · barandal +" + MezzanineNumbers.Plain(rise) + "\"" : string.Empty),
                Length = Math.Round(cabecera.Height, 2),
                Quantity = 1,
                Pieces = BomBuilder.Build(half, assembly.Catalog, rise, 0.0).Lines,
            };
        }

        // The surfaces that are not a parrilla, one per level.
        private static IEnumerable<BomComponent> Surfaces(MezzanineAssembly assembly, int line, int first, int last)
        {
            for (var cell = first; cell <= last; cell++)
                foreach (var level in MezzanineRules.TypeAt(assembly.Rack, line, cell).Sections.SelectMany(section => section))
                    if (MezzanineRules.HasShelf(level))
                        yield return Piece(Surface, level.Surface == MezzanineSurface.Sheet ? "ENTREPANO_LAMINA" : "MDF_15_MM", MezzanineCatalog.LabelOf(level.Surface), assembly.LengthOf(cell), 1);
        }

        private static IEnumerable<BomComponent> Separators(MezzanineAssembly assembly)
        {
            var rack = assembly.Rack;
            for (var aisle = 1; aisle < rack.Lines.Count; aisle++)
            {
                var at = aisle;
                foreach (var separator in Across(assembly, MezzanineSeparator.Formed, aisle, MezzanineRules.SeparatedPosts(rack, aisle).SelectMany(post => assembly.SeparatorLevels(at, post).Select(y => (post, y))))) yield return separator;
            }
        }

        // The railing across the ends of the aisles.
        private static IEnumerable<BomComponent> RailSeparators(MezzanineAssembly assembly)
        {
            var rack = assembly.Rack;
            for (var aisle = 1; aisle < rack.Lines.Count; aisle++)
            {
                var at = aisle;
                foreach (var separator in Across(assembly, rack.Railing.Separator, aisle, Enumerable.Range(0, rack.FloorCount)
                             .SelectMany(floor => MezzanineRails.AislePosts(rack, at, floor).SelectMany(post => assembly.RailSeparatorYs(floor).Select(y => (post, y)))))) yield return separator;
            }
        }

        // The separators at some posts and heights of an aisle, by their length: what is between two faces changes where the reinforcement of a single post ends.
        private static IEnumerable<BomComponent> Across(MezzanineAssembly assembly, MezzanineSeparator separator, int aisle, IEnumerable<(int Post, double Y)> places)
        {
            var id = MezzanineCatalog.IdOf(separator);
            return places.GroupBy(place => Math.Round(assembly.SeparatorAcross(separator, aisle, place.Post, place.Y).Length, 2))
                .Select(same => Piece(SelectiveBomBuilder.Separador, id, assembly.Catalog.DescribeId(id) ?? SelectiveBomBuilder.Separador, same.Key, same.Count()));
        }

        private static IEnumerable<BomComponent> FloorPieces(MezzanineAssembly assembly)
        {
            var rack = assembly.Rack;
            for (var floor = 0; floor < rack.FloorCount; floor++)
            {
                var area = 0.0;
                for (var line = 0; line < rack.Lines.Count; line++)
                    for (var cell = 0; cell < rack.CellCount; cell++)
                    {
                        if (!MezzanineRules.HasInside(MezzanineRules.TypeAt(rack, line, cell), floor)) continue;
                        area += PitchOf(assembly, cell) * rack.Lines[line].Depth;
                        if (MezzanineRules.JoistsIn(rack.InsideJoists, PitchOf(assembly, cell)) is > 0 and var inside) yield return Joist(rack.Lines[line].Depth, inside);
                    }

                for (var aisle = 1; aisle < rack.Lines.Count; aisle++)
                {
                    var one = rack.Aisles[aisle];
                    for (var cell = 0; cell < rack.CellCount; cell++)
                    {
                        if (!MezzanineRules.HasFloor(rack, aisle, cell, floor) && !MezzanineRules.HasFloorOver(rack, aisle, cell, floor)) continue;
                        area += PitchOf(assembly, cell) * one.Width;
                        if (one.Use == MezzanineAisleUse.Separator) continue; // it rests on the racks at its sides
                        if (one.Support == MezzanineAisleSupport.Joists && MezzanineRules.JoistsIn(one.Joists, PitchOf(assembly, cell)) is > 0 and var joists) yield return Joist(one.Width, joists);
                    }

                    var (at, y) = (aisle, assembly.FloorY(floor));
                    foreach (var beams in MezzanineRules.AisleBeamPosts(rack, aisle, floor).GroupBy(post => Math.Round(assembly.LineYs[at] - assembly.FaceAt(at, post, y), 2)))
                        yield return Piece(Floor, AisleBeamId, "Viga IPR 6×4 de poste a poste", beams.Key, beams.Count());
                }

                var meters = (int)Math.Round(area * SquareInchInMeters, MidpointRounding.AwayFromZero);
                if (meters > 0)
                    yield return Piece(Floor, "CUBIERTA_PISO_" + (floor + 1), "Cubierta del Piso " + (floor + 1) + ", " + MezzanineCatalog.LabelOf(rack.Floors[floor].Deck) + " (m²)", 0.0, meters);
            }
        }

        private static IEnumerable<BomComponent> Accesses(MezzanineAssembly assembly)
        {
            var rack = assembly.Rack;
            foreach (var access in rack.Accesses)
                yield return access.Kind == MezzanineAccessKind.Stair
                    ? Piece(Access, "ESCALERA", "Escalera de " + MezzanineNumbers.Plain(access.Width) + "\" de ancho, sube " + MezzanineNumbers.Plain(assembly.RiseOf(access)) + "\"", 0.0, 1)
                    : Piece(Access, "PUERTA_TARIMA", "Puerta de tarima de " + MezzanineNumbers.Plain(access.Width) + "\" de ancho, Piso " + access.To, 0.0, 1);
            if (!rack.Net) yield break;
            var net = (int)Math.Round(2.0 * (assembly.Length + assembly.Width) * assembly.Height * SquareInchInMeters, MidpointRounding.AwayFromZero);
            if (net > 0) yield return Piece(Access, "RED_NYLON", "Red de nylon en el perímetro (m²)", 0.0, net);
        }

        private static double PitchOf(MezzanineAssembly assembly, int cell) => assembly.PostXs[cell + 1] - assembly.PostXs[cell];

        private static BomComponent Joist(double length, int quantity) => Piece(Floor, JoistId, "Cargador de lámina cal. 14", length, quantity);

        private static BomComponent Piece(string category, string id, string description, double length, int quantity)
        {
            length = Math.Round(length, 2);
            return new BomComponent
            {
                Category = category,
                ProfileId = id,
                Description = description,
                Length = length,
                Quantity = quantity,
                Pieces = new[] { new BomLine { Category = category, ProfileId = id, Description = description, Length = length, Quantity = 1 } },
            };
        }

        // Equal components of different lines are one line of the BOM; the order is the one they came in, by category.
        private static IReadOnlyList<MezzanineBomEntry> Merged(IEnumerable<MezzanineBomEntry> entries)
        {
            var merged = new List<MezzanineBomEntry>();
            var known = new Dictionary<string, BomComponent>(StringComparer.Ordinal);
            foreach (var entry in entries)
            {
                var signature = Signature(entry);
                if (known.TryGetValue(signature, out var same)) same.Quantity += entry.Component.Quantity;
                else
                {
                    var source = entry.Component;
                    var copy = new BomComponent
                    {
                        Category = source.Category, ProfileId = source.ProfileId, Description = source.Description, Length = source.Length, Quantity = source.Quantity, Pieces = source.Pieces,
                    };
                    known[signature] = copy;
                    merged.Add(new MezzanineBomEntry(entry.Group, copy));
                }
            }

            var order = merged.Select(entry => entry.Component.Category).Distinct().ToList();
            return merged.OrderBy(entry => order.IndexOf(entry.Component.Category)).ToList();
        }

        private static string Signature(MezzanineBomEntry entry) => string.Join("|",
            new[] { ((int)entry.Group).ToString(CultureInfo.InvariantCulture), entry.Component.Category, entry.Component.ProfileId, entry.Component.Description, Text(entry.Component.Length) }
                .Concat(entry.Component.Pieces.Select(piece => piece.Category + "/" + piece.ProfileId + "/" + Text(piece.Length) + "x" + piece.Quantity.ToString(CultureInfo.InvariantCulture))));

        private static string Text(double value) => Math.Round(value, 4).ToString(CultureInfo.InvariantCulture);
    }
}
