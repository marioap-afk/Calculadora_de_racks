using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json;
using System.Text.Json.Nodes;
using RackCad.Application.Bom;
using RackCad.Application.Persistence;
using RackCad.Application.Systems.Shared.Access;
using RackCad.Domain.Systems.Mezzanine;
using RackCad.Domain.Systems.Shared;

namespace RackCad.Application.Systems.Mezzanine
{
    /// <summary>
    /// I-78 (Lote 4, ADR-0075): the word that says which view of a mezzanine a block is, in its envelope. It is the mezzanine's own: no other
    /// rack uses it, so the code shared by the racks never takes the plan of a mezzanine for the «planta» of a rack (its footprint, which
    /// «Llevar al almacén» looks for by that word). FROZEN from the first persistence.
    /// </summary>
    public static class MezzanineViewWords
    {
        /// <summary>The plan of the floor, the one view a mezzanine draws today.</summary>
        public const string Plan = "mezzanine-planta";

        /// <summary>
        /// How the window names a view of a mezzanine by the word of its envelope (the tab «Propiedades» lists the views of a rack); <c>null</c>
        /// when the word is not of a mezzanine.
        /// </summary>
        public static string LabelOf(string view) =>
            string.Equals(view, Plan, StringComparison.OrdinalIgnoreCase) ? "Planta del mezzanine" : null;
    }

    /// <summary>
    /// I-78 (Lote 4, ADR-0075): the design a mezzanine carries in the envelope of its block, and how it is read back. As in the tower
    /// (ADR-0073), the design is the design wrapper (<see cref="RackProjectDocument"/>, <c>Kind = Mezzanine</c>) with the floor in its slot
    /// <c>Mezzanine</c>, written by <see cref="RackProjectStore"/>. The envelope (<c>Kind = mezzanine</c>) is a rack of the drawing: it has an
    /// identity, a name, it is in the list of the window and in the BOM, and RACKDUPLICAR copies it.
    /// </summary>
    public static class MezzanineDesign
    {
        /// <summary>The design wrapper of <paramref name="floor"/> as JSON; <paramref name="source"/>, a project read before, keeps its unknown fields and its BOM items.</summary>
        public static string JsonOf(MezzanineFloor floor, RackProject source = null)
        {
            if (floor == null) throw new ArgumentNullException(nameof(floor));
            return new RackProjectStore().Serialize(RackProject.ForMezzanine(floor).WithSourceMetadataFrom(source));
        }

        /// <summary>
        /// The project of a mezzanine read from the design of its envelope. A design that is not a mezzanine, a document of a later major and a
        /// field missing all throw <see cref="InvalidOperationException"/>: a mezzanine is never read as something else.
        /// </summary>
        public static RackProject Read(string designJson)
        {
            RackProject project;
            try
            {
                project = new RackProjectStore().Deserialize(designJson);
            }
            catch (ArgumentException ex)
            {
                throw new InvalidOperationException(ex.Message, ex);
            }

            if (project == null || project.Kind != RackSystemKind.Mezzanine || project.MezzanineFloor == null)
                throw new InvalidOperationException("Los datos del rack no son de un mezzanine.");
            return project;
        }

        /// <summary>
        /// The envelope of the plan of a mezzanine, as the JSON written in its block: the kind <c>mezzanine</c>, the identity and the name of
        /// the rack, the view <see cref="MezzanineViewWords.Plan"/> and the design of the floor. <paramref name="source"/>, the envelope the
        /// block had (an update), gives its custom properties and its unknown fields; null for a new mezzanine.
        /// </summary>
        public static string PayloadOf(string designJson, string rackId, string name, RackEmbedDocument source = null)
        {
            if (string.IsNullOrWhiteSpace(designJson)) throw new ArgumentException("Falta el diseño del mezzanine.", nameof(designJson));
            if (string.IsNullOrWhiteSpace(rackId)) throw new ArgumentException("Falta la identidad del mezzanine.", nameof(rackId));
            var embed = RackEmbedComposer.Compose(source, RackEmbedDocument.KindMezzanine, rackId, name, MezzanineViewWords.Plan, -1, designJson);
            return new RackEmbedStore().Serialize(embed);
        }

        /// <summary>
        /// The drawing of <paramref name="drawing"/>'s floor with the name of the rack: the same object when the floor already says it, or the
        /// floor laid out again with it (only its title changes), so the plan and its block say the name the rack is saved with. A floor that
        /// cannot be laid out throws <see cref="InvalidOperationException"/>, before anything reaches the drawing.
        /// </summary>
        public static MezzanineDrawing DrawingNamed(MezzanineDrawing drawing, string name)
        {
            if (drawing == null) throw new ArgumentNullException(nameof(drawing));
            if (string.Equals(drawing.Floor.Name, name, StringComparison.Ordinal)) return drawing;
            return MezzanineDrawing.Of(drawing.Floor with { Name = name })
                   ?? throw new InvalidOperationException("El piso tiene errores: no se dibuja.");
        }

        /// <summary>
        /// The design of an independent copy (RACKDUPLICAR): the same floor with the name of the copy, so the copy never reopens with the name
        /// of its source. The name and nothing else, on the JSON as it is (the rule of the tower, review of I-79 Lote 4): the fields a later
        /// version added, at any depth, and the BOM items survive.
        /// </summary>
        public static string Renamed(string designJson, string name)
        {
            Read(designJson); // never a copy of what is not a mezzanine this version reads

            // The names are matched as the store reads them, ignoring case.
            var wrapper = JsonNode.Parse(designJson, documentOptions: new JsonDocumentOptions { CommentHandling = JsonCommentHandling.Skip, AllowTrailingCommas = true })!.AsObject();
            var floor = wrapper[KeyOf(wrapper, nameof(RackProjectDocument.Mezzanine))]!.AsObject();
            floor[KeyOf(floor, nameof(MezzanineDocument.Name))] = name;
            return wrapper.ToJsonString(new JsonSerializerOptions { WriteIndented = true });
        }

        private static string KeyOf(JsonObject node, string name) =>
            node.Select(member => member.Key).FirstOrDefault(key => string.Equals(key, name, StringComparison.OrdinalIgnoreCase)) ?? name;
    }

    /// <summary>I-78 (Lote 4): why a block does not give a mezzanine to the page.</summary>
    public enum MezzanineKeptProblem
    {
        /// <summary>It gave one.</summary>
        None = 0,

        /// <summary>It keeps no mezzanine: a block of the user, or a rack of another kind. Never touched.</summary>
        NotAMezzanine = 1,

        /// <summary>It keeps a mezzanine this version cannot read (a later version of RackCad, a damaged text). Never touched.</summary>
        Unreadable = 2,
    }

    /// <summary>
    /// I-78 (Lote 4): the mezzanine a block keeps: its floor (with the name of the rack), the identity of its design, the name of the rack
    /// and, when it is a rack (ADR-0075), the envelope and the project read, so an update keeps what they carry. <see cref="IsRack"/> is
    /// false for a block drawn by the Lote 3 (ADR-0074), which kept the design under its own key and is not a rack yet.
    /// </summary>
    public sealed record MezzanineKept(MezzanineFloor Floor, Guid Design, string Name, RackEmbedDocument Envelope, RackProject Project)
    {
        public bool IsRack => Envelope != null;
    }

    /// <summary>
    /// I-78 (Lote 4, ADR-0075): reads the mezzanine of a block from the two texts it may keep: the envelope of a rack (the one this version
    /// writes) and, only when it has no envelope, the design of the Lote 3 (<see cref="MezzanineFloorCodec"/>, under its own key). The
    /// envelope always wins. Pure.
    /// </summary>
    public static class MezzanineKeptReader
    {
        public const string UnreadableText = "El bloque guarda un mezzanine que esta versión de RackCad no sabe leer.";

        public static MezzanineKept Read(string envelopeText, string lot3Text, out MezzanineKeptProblem problem, out string detail)
        {
            problem = MezzanineKeptProblem.None;
            detail = null;
            if (!string.IsNullOrWhiteSpace(envelopeText))
            {
                RackEmbedDocument embed;
                try
                {
                    embed = new RackEmbedStore().Deserialize(envelopeText);
                }
                catch (Exception ex) when (ex is ArgumentException || ex is InvalidOperationException || ex is System.Text.Json.JsonException)
                {
                    // An envelope this version cannot read is a rack of another version: never taken for a mezzanine, never touched.
                    problem = MezzanineKeptProblem.Unreadable;
                    detail = UnreadableText;
                    return null;
                }

                if (embed == null)
                {
                    // The store gives nothing for a text that is not an envelope and for one of a later major: the second, when it says it
                    // is a mezzanine, is one this version cannot read. Either way it is never touched.
                    problem = SaysMezzanine(envelopeText) ? MezzanineKeptProblem.Unreadable : MezzanineKeptProblem.NotAMezzanine;
                    detail = problem == MezzanineKeptProblem.Unreadable ? UnreadableText : null;
                    return null;
                }

                if (!string.Equals(embed.Kind, RackEmbedDocument.KindMezzanine, StringComparison.OrdinalIgnoreCase))
                {
                    problem = MezzanineKeptProblem.NotAMezzanine;
                    return null;
                }

                if (!Guid.TryParse(embed.Id, out var design) || design == Guid.Empty)
                {
                    problem = MezzanineKeptProblem.Unreadable;
                    detail = UnreadableText + " Su identidad no es válida.";
                    return null;
                }

                RackProject project;
                try
                {
                    project = MezzanineDesign.Read(embed.Design);
                }
                catch (InvalidOperationException ex)
                {
                    problem = MezzanineKeptProblem.Unreadable;
                    detail = UnreadableText + " " + ex.Message;
                    return null;
                }

                // The name of the rack is the one of its envelope (I-60): the list renames it there.
                var name = string.IsNullOrWhiteSpace(embed.Name) ? project.MezzanineFloor.Name : embed.Name.Trim();
                return new MezzanineKept(project.MezzanineFloor with { Name = name }, design, name, embed, project);
            }

            if (lot3Text == null)
            {
                problem = MezzanineKeptProblem.NotAMezzanine;
                return null;
            }

            var floor = MezzanineFloorCodec.Read(lot3Text, out var lot3Design, out var reason);
            if (floor == null)
            {
                problem = MezzanineKeptProblem.Unreadable;
                detail = reason;
                return null;
            }

            return new MezzanineKept(floor, lot3Design, floor.Name, null, null);
        }

        // Whether a text the store did not read is a JSON object whose «Kind» says mezzanine (the names compared as the store does, ignoring case).
        private static bool SaysMezzanine(string text)
        {
            try
            {
                using var document = JsonDocument.Parse(text);
                if (document.RootElement.ValueKind != JsonValueKind.Object) return false;
                foreach (var member in document.RootElement.EnumerateObject())
                {
                    if (string.Equals(member.Name, nameof(RackEmbedDocument.Kind), StringComparison.OrdinalIgnoreCase)
                        && member.Value.ValueKind == JsonValueKind.String
                        && string.Equals(member.Value.GetString(), RackEmbedDocument.KindMezzanine, StringComparison.OrdinalIgnoreCase))
                        return true;
                }

                return false;
            }
            catch (JsonException)
            {
                return false;
            }
        }

        /// <summary>
        /// The name of a NEW mezzanine: the one of the page, unless it stands for the automatic one (blank, or the name the page starts with)
        /// or a rack of the drawing already has it, as when the page brought a mezzanine and inserts another (review of Lote 4: two racks
        /// with one name the user never typed). Then the next automatic «Mezzanine N».
        /// </summary>
        public static string NameForInsert(string pageName, IEnumerable<string> namesInDrawing)
        {
            var names = (namesInDrawing ?? Enumerable.Empty<string>()).Where(name => !string.IsNullOrWhiteSpace(name)).ToList();
            var requested = pageName?.Trim();
            var taken = names.Any(name => string.Equals(name.Trim(), requested, StringComparison.OrdinalIgnoreCase));
            return RackLogicalNameAllocator.IsUnassigned(RackSystemKind.Mezzanine, requested) || taken
                ? RackLogicalNameAllocator.Next(RackSystemKind.Mezzanine, names)
                : requested;
        }

        /// <summary>
        /// The name an update saves: the one of the page when it says one (blank and the name the page starts with say none, as on an
        /// insertion); otherwise the one the block had. An update never gives a new automatic name to a rack; a block of the Lote 3 with no
        /// name gets one from the caller (<paramref name="automatic"/>).
        /// </summary>
        public static string NameOnUpdate(string pageName, MezzanineKept kept, Func<string> automatic)
        {
            if (!RackLogicalNameAllocator.IsUnassigned(RackSystemKind.Mezzanine, pageName)) return pageName.Trim();
            // A rack keeps its name; a block of the Lote 3 keeps the one its floor said, unless it was the one the page starts with.
            if (!string.IsNullOrWhiteSpace(kept?.Name) && (kept.IsRack || !RackLogicalNameAllocator.IsUnassigned(RackSystemKind.Mezzanine, kept.Name)))
                return kept.Name.Trim();
            return automatic?.Invoke();
        }
    }

    /// <summary>
    /// I-78 (Lote 4, ADR-0075): the BOM of a mezzanine: ONE component, the mezzanine, with the pieces of its layout, the same numbers the page
    /// lists (<see cref="MezzanineTakeoff"/>). The column of the profile carries the block of the piece where the plan draws one (column,
    /// post, gate, ladder), which the Owner replaces. A floor on racks counts no structure: its largueros are the ones of the racks below.
    /// No weights and no prices; the profiles of the structure are not sized yet (decision of Lote 2).
    /// </summary>
    public static class MezzanineBom
    {
        public const string ComponentCategory = "Mezzanine";

        /// <summary>The BOM of a valid floor; an invalid one throws <see cref="ArgumentException"/>, as its plan does.</summary>
        public static BillOfMaterials Build(MezzanineFloor floor)
        {
            if (floor == null) throw new ArgumentNullException(nameof(floor));
            var layout = MezzanineRules.IsValid(floor) ? MezzanineLayoutBuilder.Build(floor) : null;
            if (layout == null) throw new ArgumentException("El piso tiene errores: no se cuenta.", nameof(floor));

            var pieces = new List<BomLine>();
            var deck = layout.Deck;
            Add(pieces, "Piso", PanelIdOf(floor), "Panel de " + MezzanineText.Deck(floor.Deck).ToLowerInvariant() + " de " + AccessNumbers.Inches(floor.PanelLength)
                                      + " x " + AccessNumbers.Inches(floor.PanelWidth), floor.PanelLength, deck.Panels);

            var structure = layout.Structure;
            if (structure != null)
            {
                Add(pieces, "Estructura", MezzaninePlan.ColumnBlock, "Columna de " + AccessNumbers.Inches(floor.Elevation), floor.Elevation, structure.Columns);
                Add(pieces, "Estructura", null, "Placa base", 0, structure.Columns);
                Add(pieces, "Estructura", null, "Ancla (provisional)", 0, 4 * structure.Columns);
                Add(pieces, "Estructura", null, "Viga principal de " + AccessNumbers.Inches(structure.MainBeamLength), structure.MainBeamLength, structure.MainBeams);
                Add(pieces, "Estructura", null, "Viga secundaria de " + AccessNumbers.Inches(structure.JoistLength), structure.JoistLength, structure.Joists);
            }

            if (layout.Guardrails.Count > 0)
            {
                var length = layout.GuardrailLength;
                Add(pieces, "Barandal", AccessBlocks.GuardrailPost, "Poste de barandal de " + AccessNumbers.Inches(AccessStandards.GuardrailHeight),
                    AccessStandards.GuardrailHeight, layout.Posts.Count);
                Add(pieces, "Barandal", null, "Pasamanos (largo total)", length, 1);
                Add(pieces, "Barandal", null, "Intermedio (largo total)", length, 1);
                Add(pieces, "Barandal", null, "Rodapié (largo total)", length, 1);
            }

            foreach (var placed in layout.Of(MezzanineAccessType.Stair).Where(p => p.Stair != null))
            {
                var stair = placed.Stair;
                var width = placed.Access.Width;
                foreach (var flight in stair.Flights.GroupBy(f => Math.Round(f.StringerLength, 4)))
                    Add(pieces, "Escalera", null, "Zanca de " + AccessNumbers.Inches(flight.Key), flight.Key, 2 * flight.Count());
                Add(pieces, "Escalera", null, "Huella de " + AccessNumbers.Inches(width), width, stair.Treads);
                Add(pieces, "Escalera", null, "Pasamanos de escalera (largo total)", stair.HandrailLength, 1);
                Add(pieces, "Escalera", null, "Descanso de " + AccessNumbers.Inches(stair.LandingDepth) + " x " + AccessNumbers.Inches(width),
                    stair.LandingDepth, stair.Landings);
            }

            foreach (var gate in layout.Of(MezzanineAccessType.PalletGate).GroupBy(g => Math.Round(g.Access.Width, 4)))
                Add(pieces, "Puerta de tarima", AccessBlocks.PalletGate, "Puerta de doble barrera de " + AccessNumbers.Inches(gate.Key), gate.Key, gate.Count());

            foreach (var placed in layout.Of(MezzanineAccessType.Ladder).Where(p => p.Ladder != null))
            {
                var ladder = placed.Ladder;
                Add(pieces, "Escala marina", AccessBlocks.Ladder, "Larguero de escala de " + AccessNumbers.Inches(ladder.RailLength), ladder.RailLength, ladder.SideRails);
                Add(pieces, "Escala marina", null, "Peldaño de " + AccessNumbers.Inches(ladder.Width), ladder.Width, ladder.Rungs);
                if (ladder.HasCage) Add(pieces, "Escala marina", null, "Aro de jaula", 0, ladder.Hoops);
            }

            // The same piece from two stairs or two ladders is one line.
            var merged = pieces
                .GroupBy(p => (p.Category, Id: p.ProfileId ?? string.Empty, p.Description, Length: Math.Round(p.Length, 4)))
                .Select(g => new BomLine
                {
                    Category = g.Key.Category,
                    ProfileId = g.First().ProfileId,
                    Description = g.Key.Description,
                    Length = g.First().Length,
                    Quantity = g.Sum(p => p.Quantity),
                })
                .ToList();

            var component = new BomComponent
            {
                Category = ComponentCategory,
                ProfileId = null,
                Description = "Mezzanine de " + AccessNumbers.Inches(floor.Length) + " x " + AccessNumbers.Inches(floor.Width) + " a "
                              + AccessNumbers.Inches(floor.Elevation) + ", " + MezzanineText.Deck(floor.Deck).ToLowerInvariant() + ", "
                              + MezzanineText.Support(floor.Support).ToLowerInvariant(),
                Length = floor.Length,
                Quantity = 1,
                Pieces = merged,
            };
            return new BillOfMaterials(new List<BomComponent> { component });
        }

        /// <summary>
        /// The part of a panel of the floor: its deck and its size. The grand total of the drawing merges two components with the same parts
        /// (it does not read descriptions), so two mezzanines of the same size with another deck must differ here (review of I-78 Lote 4).
        /// </summary>
        public static string PanelIdOf(MezzanineFloor floor)
        {
            if (floor == null) throw new ArgumentNullException(nameof(floor));
            var deck = floor.Deck switch
            {
                MezzanineDeckType.Grating => "REJILLA",
                MezzanineDeckType.SteelDeckBoard => "LAMINA_TABLERO",
                MezzanineDeckType.Board => "TABLERO",
                _ => throw new ArgumentOutOfRangeException(nameof(floor), floor.Deck, "Tipo de piso desconocido."),
            };
            return "MEZZANINE_PANEL_" + deck + "_" + Number(floor.PanelLength) + "X" + Number(floor.PanelWidth);
        }

        private static string Number(double value) => Math.Round(value, 4).ToString("0.####", System.Globalization.CultureInfo.InvariantCulture);

        private static void Add(List<BomLine> lines, string category, string profileId, string description, double length, int quantity)
        {
            if (quantity <= 0) return;
            lines.Add(new BomLine { Category = category, ProfileId = profileId, Description = description, Length = length, Quantity = quantity });
        }
    }
}
