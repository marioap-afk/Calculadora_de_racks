using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Runtime.InteropServices;
using System.Security.Cryptography;
using System.Text.Json;
using RackCad.Application.Catalogs;
using RackCad.Application.Persistence;
using RackCad.Application.ProjectVariables;
using RackCad.Application.Systems.Dynamic;
using RackCad.Application.Systems.PushBack;
using RackCad.Application.Systems.Selective;
using RackCad.Application.Systems.Shared;
using RackCad.Application.VentanaRackCad;

namespace RackCad.Application.Renaming
{
    /// <summary>
    /// What the design of one view says, with the values its variables give. The posts need the whole system resolved, so they are only worked out
    /// for a rack that has a lateral.
    /// </summary>
    internal sealed record RackRenameFacts(
        int Fondos, bool IsComposite, bool DrawsName, double NameHeight, Func<IEnumerable<int>, RackViewAvailabilityFacts> Availability, Lazy<IReadOnlyList<int>> Posts)
    {
        /// <summary>Whether the design still has what that view draws, by the rule «Actualizar» redraws or removes it.</summary>
        public bool Has(DecodedRackView view)
            => RackViewAvailability.Evaluate(view, Availability(view.Address.Variant.Kind == RackViewVariantKind.Post ? Posts.Value : Array.Empty<int>())).Status
                == RackViewAvailabilityStatus.Available;
    }

    /// <summary>One definition of a rack that can be renamed, with what its new names need.</summary>
    internal sealed record RackRenameView(RackRenameDefinition Definition, DecodedRackView Address, RackRenameFacts Facts, string InnerName, RackRenameText Label, string Fingerprint);

    /// <summary>One rack of the batch: its name, its system, how many fondos it has and, when it cannot be renamed, why.</summary>
    public sealed class RackRenameRack
    {
        internal RackRenameRack(string rackId, string kind, string name, string system, int? fondos, string error, IReadOnlyList<RackRenameView> views)
        {
            RackId = rackId;
            Kind = kind;
            Name = name;
            System = system;
            Fondos = fondos;
            Error = error;
            Views = views;
        }

        public string RackId { get; }

        public string Kind { get; }

        /// <summary>The name it has now, empty when it has none. When its views do not say the same one, the first that says one.</summary>
        public string Name { get; }

        public string System { get; }

        /// <summary>The fondos of a Selectivo; null for any other system and for a rack whose design is not known.</summary>
        public int? Fondos { get; }

        /// <summary>Why it cannot be renamed, or null.</summary>
        public string Error { get; }

        internal IReadOnlyList<RackRenameView> Views { get; }

        /// <summary>Whether its views, or a view and the design inside it, say different names; renaming it leaves them all with the same one.</summary>
        internal bool HasSeveralNames
            => Views.SelectMany(view => new[] { view.Definition.Embed.Name, view.InnerName }).Where(name => !string.IsNullOrWhiteSpace(name)).Distinct(StringComparer.Ordinal).Skip(1).Any()
                || Views.Select(view => string.IsNullOrWhiteSpace(view.Definition.Embed.Name) ? string.Empty : view.Definition.Embed.Name).Distinct(StringComparer.Ordinal).Skip(1).Any(); // one says it and another does not

        internal bool IsNamed(string name)
            => Views.All(view => string.Equals(view.Definition.Embed.Name, name, StringComparison.Ordinal)
                && (string.Equals(view.InnerName, name, StringComparison.Ordinal) || !RackDesignName.KeepsACopy(Kind))); // a copy that is missing is still to be written
    }

    /// <summary>
    /// The racks of a batch as the drawing has them (I-81 §2.3 and §2.4). It is read once and every preview is worked out on it: changing an option
    /// never looks at the drawing, nor at a design, again.
    /// </summary>
    public sealed class RackRenameReading
    {
        private RackRenameReading(
            RackRenameSnapshot snapshot, IReadOnlyDictionary<string, RackRenameRack> racks, IReadOnlyList<string> writtenIds, IReadOnlyList<(string RackId, string Name)> allNames,
            string unreadable)
        {
            Snapshot = snapshot;
            Racks = racks;
            WrittenIds = writtenIds;
            AllNames = allNames;
            Unreadable = unreadable;
        }

        /// <summary>The racks asked for, by RackId without looking at the case. One that is not in the drawing is not here.</summary>
        public IReadOnlyDictionary<string, RackRenameRack> Racks { get; }

        /// <summary>The RackIds asked for, as every view of them writes it: who looks for a rack without ignoring the case has to look for all of these.</summary>
        public IReadOnlyCollection<string> WrittenIds { get; }

        /// <summary>Why nothing of this drawing can be renamed: it has data of RackCad that cannot be read, and that may be a view of any rack. Null when there is none.</summary>
        public string Unreadable { get; }

        internal RackRenameSnapshot Snapshot { get; }

        /// <summary>The name of every rack of the drawing, asked for or not.</summary>
        internal IReadOnlyList<(string RackId, string Name)> AllNames { get; }

        /// <param name="systemName">The name of a system for its kind, as the BOM shows it; null for a kind the build does not know.</param>
        public static RackRenameReading Of(RackRenameSnapshot snapshot, IEnumerable<string> rackIds, RackCatalog catalog, Func<string, string> systemName)
        {
            if (snapshot == null) throw new ArgumentNullException(nameof(snapshot));
            if (rackIds == null) throw new ArgumentNullException(nameof(rackIds));
            if (systemName == null) throw new ArgumentNullException(nameof(systemName));

            var groups = snapshot.Definitions.Where(definition => !string.IsNullOrWhiteSpace(definition.Embed?.Id))
                .GroupBy(definition => definition.Embed.Id, StringComparer.OrdinalIgnoreCase)
                .ToDictionary(group => group.Key, group => (IReadOnlyList<RackRenameDefinition>)group.ToList(), StringComparer.OrdinalIgnoreCase);

            var designs = new DesignReader(snapshot.Variables, catalog);
            var racks = new Dictionary<string, RackRenameRack>(StringComparer.OrdinalIgnoreCase);
            var written = new List<string>();
            foreach (var rackId in rackIds.Where(id => !string.IsNullOrWhiteSpace(id)).Distinct(StringComparer.OrdinalIgnoreCase))
            {
                if (!groups.TryGetValue(rackId, out var definitions)) continue;
                racks[rackId] = ReadRack(rackId, definitions, designs, systemName);
                written.AddRange(definitions.Select(definition => definition.Embed.Id).Distinct(StringComparer.Ordinal));
            }

            return new RackRenameReading(snapshot, racks, written, groups.Select(group => (group.Key, NameOf(group.Value))).ToList(), UnreadableOf(snapshot.Definitions));
        }

        /// <summary>How high the views of that rack draw its name, or null when they do not draw it or its design cannot be read.</summary>
        internal static double? NameHeightOf(RackEmbedDocument embed, ProjectVariablesReadResult variables, RackCatalog catalog)
            => !string.IsNullOrWhiteSpace(embed?.Kind) && new DesignReader(variables, catalog).FactsOf(embed) is { DrawsName: true } facts ? facts.NameHeight : (double?)null;

        private static RackRenameRack ReadRack(string rackId, IReadOnlyList<RackRenameDefinition> definitions, DesignReader designs, Func<string, string> systemName)
        {
            var name = NameOf(definitions);
            var kinds = definitions.Select(definition => definition.Embed.Kind?.Trim() ?? string.Empty).Distinct(StringComparer.OrdinalIgnoreCase).ToList();
            var system = kinds.Count == 1 && kinds[0].Length > 0 ? systemName(kinds[0]) : null;
            RackRenameRack Refused(string error) => new RackRenameRack(rackId, kinds[0], name, system ?? string.Join(", ", kinds), null, error, Array.Empty<RackRenameView>());

            if (kinds.Count > 1) return Refused("Sus vistas declaran tipos de rack distintos (" + string.Join(", ", kinds) + ").");
            if (kinds[0].Length == 0) return Refused("Sus datos no dicen de qué tipo de rack es.");
            if (system == null || !RackDesignName.Knows(kinds[0])) return Refused("Esta versión no sabe renombrar un rack de tipo «" + kinds[0] + "».");

            // I-78 Lote 5: the mezzanine says where its name is, so nothing renames it outside and not inside; but its views are its own words, which
            // RackViewCodec does not decode, and its blocks are named by MezzanineBlockNames. Until this command reads them it is refused, with the way.
            if (string.Equals(kinds[0], RackEmbedDocument.KindMezzanine, StringComparison.OrdinalIgnoreCase))
                return Refused("Esta orden todavía no renombra un mezzanine: cámbiale el nombre en su página «Mezzanine» y pulsa «Actualizar».");
            if (string.Equals(kinds[0], RackEmbedDocument.KindSteelBeam, StringComparison.OrdinalIgnoreCase)) // I-88: the same
                return Refused("Esta orden todavía no renombra una viga: cámbiale el nombre en su página «Viga» y pulsa «Actualizar».");
            if (string.Equals(kinds[0], RackEmbedDocument.KindSteelColumn, StringComparison.OrdinalIgnoreCase))
                return Refused("Esta orden todavía no renombra una columna: cámbiale el nombre en su página «Columna» y pulsa «Actualizar».");
            if (string.Equals(kinds[0], RackEmbedDocument.KindSteelFrame, StringComparison.OrdinalIgnoreCase))
                return Refused("Esta orden todavía no renombra un marco rígido: cámbiale el nombre en su página «Marco rígido» y pulsa «Actualizar».");

            var views = new List<RackRenameView>();
            foreach (var definition in definitions)
            {
                var address = RackViewCodec.Decode(definition.Embed.Kind, definition.Embed.View, definition.Embed.Section);
                if (!address.HasAddress) return Refused("No se reconoce qué vista dibuja el bloque «" + definition.BlockName + "».");
                if (!designs.TryRead(definition.Embed, address, out var facts, out var inner, out var drawn, out var error))
                    return Refused("El diseño del bloque «" + definition.BlockName + "» no se puede leer: " + error);
                if (!drawn) return Refused("El bloque «" + definition.BlockName + "» dibuja una parte que el rack ya no tiene: pulsa «Actualizar» en su editor.");
                views.Add(new RackRenameView(definition, address, facts, inner, RackRenameLabels.Of(definition, address, facts, inner), FingerprintOf(definition.Embed)));
            }

            var unwritable = UnwritableName(definitions);
            if (unwritable != null) return Refused(unwritable);
            var siblings = RackSiblingDesigns.Compare(rackId, definitions.Select(definition => new RackSiblingView(definition.Key, definition.Embed)).ToList());
            if (!siblings.Coincide) return Refused(siblings.Reason); // also when only their names differ, if that authority takes it as another design

            var fondos = string.Equals(kinds[0], RackEmbedDocument.KindSelective, StringComparison.OrdinalIgnoreCase) ? views[0].Facts.Fondos : (int?)null;
            return new RackRenameRack(rackId, kinds[0], name, system, fondos, LockedOf(views), views);
        }

        /// <summary>Why the name of one of those views cannot be written without losing something else, or null: it is tried here, so the plan never finds it out.</summary>
        private static string UnwritableName(IReadOnlyList<RackRenameDefinition> definitions)
        {
            foreach (var definition in definitions)
            {
                if (definition.HoldsOtherData) return "El bloque «" + definition.BlockName + "» guarda otros valores junto a los datos del rack, y se perderían al escribirlos.";
                try
                {
                    RackRenameEnvelope.Renamed(definition.Embed, "RACK");
                }
                catch (Exception ex)
                {
                    return "El nombre guardado en el bloque «" + definition.BlockName + "» no se puede cambiar: " + ReasonOf(ex);
                }
            }

            return null;
        }

        /// <summary>What a store says when it cannot read, without the text of the JSON reader, which is for a log and not for the user.</summary>
        private static string ReasonOf(Exception ex)
            => ex is InvalidOperationException && !(ex.InnerException is JsonException) ? ex.Message : "sus datos no tienen el formato esperado.";

        private static string LockedOf(IReadOnlyList<RackRenameView> views)
        {
            var view = views.FirstOrDefault(candidate => candidate.Definition.LockedLayer != null);
            if (view != null) return "Una de sus vistas está en la capa bloqueada «" + view.Definition.LockedLayer + "». Desbloquéala para renombrarlo.";
            var label = views.Select(candidate => candidate.Label?.LockedLayer).FirstOrDefault(layer => layer != null);
            return label == null ? null : "Su nombre está dibujado en la capa bloqueada «" + label + "». Desbloquéala para renombrarlo.";
        }

        private static string NameOf(IEnumerable<RackRenameDefinition> definitions)
            => definitions.Select(definition => definition.Embed.Name).FirstOrDefault(name => !string.IsNullOrWhiteSpace(name)) ?? string.Empty;

        private static string UnreadableOf(IEnumerable<RackRenameDefinition> definitions)
        {
            var blocks = definitions.Where(definition => definition.Embed == null).Select(definition => "«" + definition.BlockName + "»").ToList();
            if (blocks.Count == 0) return null;
            const int Shown = 3;
            return "El dibujo tiene bloques con datos de RackCad que esta versión no puede leer (" + string.Join(", ", blocks.Take(Shown)) + (blocks.Count > Shown ? " y otros " + (blocks.Count - Shown).ToString(CultureInfo.InvariantCulture) : string.Empty)
                + "). Pueden ser vistas de cualquiera de los racks, así que no se renombra ninguno.";
        }

        /// <summary>What an envelope holds, whole, so a plan made on it can tell that it is another one now and a write can be checked.</summary>
        internal static string FingerprintOf(RackEmbedDocument embed)
            => embed == null ? null : Convert.ToHexString(SHA256.HashData(MemoryMarshal.AsBytes(new RackEmbedStore().Serialize(embed).AsSpan())));

        /// <summary>The designs of a batch; views of one rack usually carry the same text, which is read once.</summary>
        private sealed class DesignReader
        {
            private readonly ProjectVariablesReadResult _variables;
            private readonly RackCatalog _catalog;
            private readonly SelectiveLinkedContext _selective;
            private readonly Dictionary<(string Kind, string Design), (RackRenameFacts Facts, string Inner, string Error)> _read = new();

            public DesignReader(ProjectVariablesReadResult variables, RackCatalog catalog)
            {
                _variables = variables;
                _catalog = catalog;
                _selective = SelectiveLinkedContext.Of(catalog);
            }

            /// <param name="drawn">Whether the design still has what that view draws.</param>
            public bool TryRead(RackEmbedDocument embed, DecodedRackView address, out RackRenameFacts facts, out string inner, out bool drawn, out string error)
            {
                (facts, inner, error) = ReadOnce(embed);
                drawn = false;
                if (error != null) return false;
                try
                {
                    drawn = facts.Has(address);
                }
                catch (Exception ex)
                {
                    error = ReasonOf(ex); // the same: a design whose structure cannot be worked out is one that cannot be read
                }

                return error == null;
            }

            /// <summary>What the design of that envelope says, or null when it cannot be read.</summary>
            public RackRenameFacts FactsOf(RackEmbedDocument embed) => ReadOnce(embed).Facts;

            private (RackRenameFacts Facts, string Inner, string Error) ReadOnce(RackEmbedDocument embed)
            {
                var key = (embed.Kind.Trim().ToLowerInvariant(), embed.Design ?? string.Empty);
                if (!_read.TryGetValue(key, out var read))
                {
                    try
                    {
                        read = Read(key.Item1, key.Item2);
                    }
                    catch (Exception ex)
                    {
                        read = (null, null, ReasonOf(ex)); // a store says why it cannot read by throwing; a rack that cannot be read is only refused
                    }

                    _read[key] = read;
                }

                return read;
            }

            private (RackRenameFacts Facts, string Inner, string Error) Read(string kind, string design)
            {
                var inner = RackDesignName.Read(kind, design);
                switch (kind)
                {
                    case RackEmbedDocument.KindSelective:
                        var selective = new SelectiveEffectiveDesignResolver().ResolveAccredited(new SelectivePalletDesignStore().Deserialize(design), _variables, _selective);
                        return selective.IsSuccess
                            ? (new RackRenameFacts(
                                selective.Design.DepthCount, false, selective.Design.DrawRackName, NameHeight(selective.Design.AnnotationScale),
                                posts => new SelectiveViewAvailabilityFacts(selective.Design.DepthCount, posts),
                                Posts(() => new SelectiveLateralBuilder().Cortes(new SelectiveGeometryResolver().Resolve(selective.Design, _catalog), _catalog).Select(cut => cut.PostIndex))), inner, null)
                            : (null, null, selective.Error);
                    case RackEmbedDocument.KindDynamic:
                        var dynamic = DynamicEffectiveDesign.Resolve(Required(LinkedRackDesign.Read(kind, design)?.Dynamic), _variables, _catalog);
                        return dynamic.IsSuccess
                            ? (new RackRenameFacts(
                                1, false, dynamic.Design.DrawRackName, NameHeight(dynamic.Design.AnnotationScale), posts => new DynamicViewAvailabilityFacts(posts),
                                Posts(() => new DynamicSystemLateralBuilder().Cortes(new DynamicRackSystemResolver(_catalog).Resolve(dynamic.Design).System, _catalog).Select(cut => cut.PostIndex))), null, null)
                            : (null, null, dynamic.Error);
                    case RackEmbedDocument.KindPushBack:
                        var pushBack = PushBackEffectiveDesign.Resolve(Required(LinkedRackDesign.Read(kind, design)?.PushBack), _variables, _catalog);
                        return pushBack.IsSuccess
                            ? (new RackRenameFacts(
                                1, pushBack.Design.IsComposite, pushBack.Design.Structure.DrawRackName, NameHeight(pushBack.Design.Structure.AnnotationScale),
                                posts => new PushBackViewAvailabilityFacts(posts, pushBack.Design.IsComposite),
                                Posts(() => new PushBackSystemLateralBuilder().Cortes(new PushBackResolver(_catalog).Resolve(pushBack.Design), _catalog).Select(cut => cut.PostIndex))), null, null)
                            : (null, null, pushBack.Error);
                    case RackEmbedDocument.KindCantilever:
                        var cantilever = CantileverEffectiveDesign.Resolve(Required(LinkedRackDesign.Read(kind, design)?.Cantilever), _variables);
                        return cantilever.IsSuccess ? (WithoutLabel(new CantileverViewAvailabilityFacts(cantilever.Design.StationCount)), inner, null) : (null, null, cantilever.Error);
                    case RackEmbedDocument.KindCabecera:
                        var cabecera = CabeceraEffectiveDesign.Resolve(Required(LinkedRackDesign.Read(kind, design)?.Cabecera), _variables, _catalog);
                        return cabecera.IsSuccess ? (WithoutLabel(new CabeceraViewAvailabilityFacts()), inner, null) : (null, null, cabecera.Error);
                    case RackEmbedDocument.KindCama:
                        var cama = CamaEffectiveDesign.Resolve(Required(LinkedRackDesign.Read(kind, design)?.Cama), _variables, _catalog);
                        return cama.IsSuccess ? (WithoutLabel(new CamaViewAvailabilityFacts()), inner, null) : (null, null, cama.Error);
                    default:
                        throw new InvalidOperationException("no es de un tipo de rack que esta versión sepa leer."); // «Knows» has already refused it
                }
            }

            /// <summary>The three systems that never draw their name.</summary>
            private static RackRenameFacts WithoutLabel(RackViewAvailabilityFacts availability) => new RackRenameFacts(1, false, false, 0.0, _ => availability, Posts(Array.Empty<int>));

            private static Lazy<IReadOnlyList<int>> Posts(Func<IEnumerable<int>> read) => new Lazy<IReadOnlyList<int>>(() => read().ToList());

            private static T Required<T>(T design)
                where T : class => design ?? throw new InvalidOperationException("no es de su tipo de rack.");

            private static double NameHeight(double scale) => SelectiveAnnotations.TextHeightFor(scale) * RackRenameLabels.NameFactor;
        }
    }
}
