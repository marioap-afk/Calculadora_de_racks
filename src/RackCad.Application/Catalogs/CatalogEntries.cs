using System.Collections.Generic;
using System.Text.Json.Serialization;
using RackCad.Application.RackFrames;

namespace RackCad.Application.Catalogs
{
    /// <summary>
    /// Common fields shared by every catalog piece. Beyond the typed fields, the open
    /// <see cref="Properties"/> bag holds any future key/value without changing the model, so the
    /// catalog is extensible: new attributes can be added in JSON and round-trip untouched.
    /// </summary>
    public abstract class CatalogEntryBase
    {
        public string Id { get; set; }

        /// <summary>User-facing name shown in the UI (falls back to description, then id).</summary>
        public string DisplayName { get; set; }

        public string Description { get; set; }

        // ---- Commercial / quoting ----
        public string Material { get; set; }
        public string PartNumber { get; set; }
        public string Manufacturer { get; set; }
        public string Finish { get; set; }
        public double UnitCost { get; set; }
        public string Currency { get; set; }

        /// <summary>Unit the cost/weight refer to, e.g. "m", "ft", "pieza".</summary>
        public string CostUnit { get; set; }

        /// <summary>Open bag for arbitrary future properties (extensibility seam).</summary>
        public Dictionary<string, string> Properties { get; set; } = new Dictionary<string, string>();

        /// <summary>Best human label: display name, else description, else id.</summary>
        [JsonIgnore]
        public string Label =>
            !string.IsNullOrWhiteSpace(DisplayName) ? DisplayName
            : !string.IsNullOrWhiteSpace(Description) ? Description
            : Id;
    }

    /// <summary>
    /// Structural profile used by posts, horizontals and diagonals. Dimensions are in
    /// <see cref="Units"/> (defaults to inches).
    /// </summary>
    public sealed class ProfileCatalogEntry : CatalogEntryBase
    {
        public string Family { get; set; }
        public double Width { get; set; }
        public double Depth { get; set; }
        public double Thickness { get; set; }
        public string Units { get; set; }

        // ---- Engineering ----
        public string Gauge { get; set; }
        public double WeightPerMeter { get; set; }

        /// <summary>
        /// Steel left beyond each end hole of a bolted member (in): cut length = hole-to-hole distance + 2 × this.
        /// NULLABLE on purpose: a member without the datum has no cut length — absent is not zero (ADR-0053, I-72).
        /// </summary>
        public double? SobranteExtremo { get; set; }
    }

    /// <summary>
    /// One row of the UNIFIED structural-profile catalog (<c>secciones.csv</c>): posts, celosía members and
    /// load beams live in ONE Excel sheet distinguished by <see cref="Rol"/> (POSTE / CELOSIA / LARGUERO).
    /// The provider splits rows into the legacy typed lists (<see cref="RackCatalog.PostProfiles"/>,
    /// <see cref="RackCatalog.TrussProfiles"/>, <see cref="RackCatalog.BeamProfiles"/>) at load time, so every
    /// consumer keeps its API. Superset schema: beam-only columns (peraltes/mensula) stay empty on posts, etc.
    /// </summary>
    public sealed class SeccionCatalogEntry : CatalogEntryBase
    {
        /// <summary>POSTE, CELOSIA (accent tolerated), LARGUERO or SEPARADOR.</summary>
        public string Rol { get; set; }

        /// <summary>
        /// Which cabecera construction the piece belongs to: blank or FORMADA (every row before I-72), or ESTRUCTURAL.
        /// It does NOT change the rol; it changes which typed list the row is routed into
        /// (<see cref="CatalogConstructions"/>, ADR-0053).
        /// </summary>
        public string Construccion { get; set; }

        /// <summary>See <see cref="ProfileCatalogEntry.SobranteExtremo"/>. Blank stays null.</summary>
        public double? SobranteExtremo { get; set; }

        public string Family { get; set; }
        public double Width { get; set; }
        public double Depth { get; set; }
        public double Thickness { get; set; }
        public string Units { get; set; }
        public string Gauge { get; set; }
        public double WeightPerMeter { get; set; }

        // ---- Beam-only (empty on posts/celosía) ----
        /// <summary>Allowed values for the beam block's PERALTE parameter, e.g. "3;3.5;4".</summary>
        public string Peraltes { get; set; }

        /// <summary>Fixed end connector for a beam (FK to a ménsula id).</summary>
        public string Mensula { get; set; }
    }

    /// <summary>
    /// A fixed component of a roller bed ("cama de rodamiento"): rail, roller, brake or stop. They are
    /// unique pieces that do not vary; <see cref="Role"/> says which one. The assembly rule (how many
    /// rollers, the pitch, brakes every N) lives in code, not here. <see cref="CapacityKg"/> is reserved
    /// for the future capacity-driven roller count.
    /// </summary>
    public sealed class FlowBedComponentCatalogEntry : CatalogEntryBase
    {
        /// <summary>RIEL, RODILLO, FRENO or TOPE.</summary>
        public string Role { get; set; }
        public double Diameter { get; set; }
        public double Width { get; set; }
        public double Height { get; set; }

        /// <summary>Fixed length (in); empty for the rail, whose length is parametric (= lane depth).</summary>
        public double Length { get; set; }
        public string Units { get; set; }
        public string Gauge { get; set; }

        /// <summary>Load capacity (kg) of a roller; reserved for the future capacity-based count.</summary>
        public double CapacityKg { get; set; }
        public double WeightEach { get; set; }
    }

    /// <summary>
    /// A load beam ("larguero"/"viga") type = one dynamic block. Both LENGTH and PERALTE are the block's
    /// parameters (LONGITUD / PERALTE grips), not stored per row; <see cref="Peraltes"/> only DECLARES the
    /// values the PERALTE grip accepts. Carries a fixed end connector (<see cref="Mensula"/>, FK to
    /// <see cref="MensulaCatalogEntry"/>). Per-peralte weight/part will live in a companion table at BOM time.
    /// </summary>
    public sealed class BeamProfileCatalogEntry : CatalogEntryBase
    {
        public string Family { get; set; }

        /// <summary>Allowed values for the block's PERALTE parameter, e.g. "3;3.5;4;4.5;5".</summary>
        public string Peraltes { get; set; }
        public double Width { get; set; }
        public double Thickness { get; set; }
        public string Units { get; set; }
        public string Gauge { get; set; }

        /// <summary>Fixed end connector for this beam (FK to a ménsula id).</summary>
        public string Mensula { get; set; }

        /// <summary>Base weight per unit length (per-peralte weight comes later, at BOM time).</summary>
        public double WeightPerMeter { get; set; }
    }

    /// <summary>End connector ("ménsula") of a beam: a fixed part counted in the BOM (two per beam).</summary>
    public sealed class MensulaCatalogEntry : CatalogEntryBase
    {
        public string Type { get; set; }
        public double Height { get; set; }
        public string Units { get; set; }
        public string Gauge { get; set; }
        public double WeightEach { get; set; }
    }

    /// <summary>
    /// A SAFETY accessory added to a rack (protector de bota, protector lateral, desviador, tope, guarda trasera,
    /// parrilla). Not structural — it carries commercial data (weight/cost) for the BOM. Families with a placement rule
    /// and view block are drawn; unknown/future families remain manual-quantity BOM entries.
    /// </summary>
    public sealed class SafetyElementCatalogEntry : CatalogEntryBase
    {
        /// <summary>Grouping/placement family: BOTA | LATERAL | DESVIADOR | TOPE | TRASERA | PARRILLA (DECK is legacy).</summary>
        public string Type { get; set; }
        public string Units { get; set; }
        public double WeightEach { get; set; }
    }

    /// <summary>Base plate that anchors a post to the floor.</summary>
    public sealed class BasePlateCatalogEntry : CatalogEntryBase
    {
        public double Width { get; set; }
        public double Length { get; set; }
        public double Thickness { get; set; }
        public string Units { get; set; }
        public double WeightEach { get; set; }

        // ---- Standard peralte, derived from the mating post ----
        /// <summary>Base term of the plate PERALTE: <c>peralte = PeralteBase + PeraltePorPeraltePoste * postPeralte</c>.</summary>
        public double PeralteBase { get; set; }

        /// <summary>Slope: plate PERALTE gained per unit of post peralte (1 = "post + base"; 0 = a fixed peralte).</summary>
        public double PeraltePorPeraltePoste { get; set; }

        /// <summary>The standard plate PERALTE for a post of <paramref name="postPeralte"/> (the advanced editor may override this).</summary>
        public double StandardPeralte(double postPeralte) => PeralteBase + PeraltePorPeraltePoste * postPeralte;

        /// <summary>Blank or FORMADA, or ESTRUCTURAL: routes the plate into <see cref="RackCatalog.BasePlates"/> or
        /// <see cref="RackCatalog.StructuralBasePlates"/> (<see cref="CatalogConstructions"/>, ADR-0053).</summary>
        public string Construccion { get; set; }
    }

    /// <summary>
    /// A lattice plate ("placa de celosía", e.g. the «placa M»): a plate WELDED to a structural post that carries the
    /// holes the bolted celosía mates on. A physical piece of its own, counted in the BOM — never a base plate
    /// (<c>base-plates.csv</c> feeds the base-plate selectors). Its holes live in the connection layout.
    /// </summary>
    public sealed class LatticePlateCatalogEntry : CatalogEntryBase
    {
        /// <summary>Extent along the depth direction, away from the post (in).</summary>
        public double Width { get; set; }

        /// <summary>Extent along the post (in). The plate's elevation is its LOWER edge, so this is what must fit under the post top.</summary>
        public double Height { get; set; }

        public double Thickness { get; set; }
        public string Units { get; set; }
        public double WeightEach { get; set; }
    }

    /// <summary>
    /// Definition of a named connection point (punch/troquel/anchor): just what it IS (<c>Id</c>,
    /// <c>Role</c>). WHERE it sits on a piece is not here — a piece may carry several and the 2D
    /// position depends on the view, so positions live in <see cref="ConnectionLayoutEntry"/>.
    /// </summary>
    public sealed class ConnectionPointCatalogEntry : CatalogEntryBase
    {
        public string Role { get; set; }
    }

    /// <summary>
    /// Placement of a connection point ON a piece, IN a view (a row of the normalized layout table).
    /// Key = <see cref="PieceId"/> + <see cref="ConnectionPointId"/> + <see cref="View"/>; a piece can
    /// have many. The mate solver reads <see cref="LocalX"/>/<see cref="LocalY"/> from here.
    /// </summary>
    public sealed class ConnectionLayoutEntry : CatalogEntryBase
    {
        /// <summary>Piece that owns this connection point (FK to a plate/profile/etc.).</summary>
        public string PieceId { get; set; }

        /// <summary>Which connection point (FK to <see cref="ConnectionPointCatalogEntry.Id"/>).</summary>
        public string ConnectionPointId { get; set; }

        /// <summary>View this 2D position applies to (FK to <see cref="ViewCatalogEntry.Id"/>).</summary>
        public string View { get; set; }

        public double LocalX { get; set; }
        public double LocalY { get; set; }

        /// <summary>
        /// Slope: X moves this much per unit of the parameter named in <see cref="ParamX"/>.
        /// So <c>X = LocalX + LocalXPorParam * value(ParamX)</c>. 0 = a fixed point (the default for every
        /// existing/centered mate). Lets a point that slides when a block parameter changes (e.g. the post's
        /// larguero troquel moving with PERALTE) be captured as data instead of a per-value row.
        /// </summary>
        public double LocalXPorParam { get; set; }

        /// <summary>Name of the block parameter that drives the X slope (e.g. "PERALTE"); empty when fixed.</summary>
        public string ParamX { get; set; }

        /// <summary>
        /// Slope: Y moves this much per unit of the parameter named in <see cref="ParamY"/>.
        /// So <c>Y = LocalY + LocalYPorParam * value(ParamY)</c>. Needed in views where a mate slides vertically
        /// with a parameter (e.g. the post's larguero troquel in PLANTA, whose depth position grows with PERALTE).
        /// </summary>
        public double LocalYPorParam { get; set; }

        /// <summary>Name of the block parameter that drives the Y slope (e.g. "PERALTE"); empty when fixed.</summary>
        public string ParamY { get; set; }
    }

    /// <summary>
    /// A drawing view a piece can be represented in (frontal, lateral, planta, ...). Just a lookup:
    /// <c>Id</c> is the code referenced by <see cref="BlockCatalogEntry.View"/>, <c>DisplayName</c> the
    /// label.
    /// </summary>
    public sealed class ViewCatalogEntry : CatalogEntryBase
    {
    }

    /// <summary>
    /// One AutoCAD block for a piece in a specific view (a row of the normalized blocks table, so a
    /// piece can have many: <see cref="PieceId"/> + <see cref="View"/> are the key). This is the ONLY
    /// place a block name lives — the piece catalogs describe what a part IS; this table describes how
    /// to draw it per view (block, layer, color, scale, rotation).
    /// </summary>
    public sealed class BlockCatalogEntry : CatalogEntryBase
    {
        /// <summary>Id of the piece this block represents (FK to a profile/plate/connection point).</summary>
        public string PieceId { get; set; }

        /// <summary>View code this block draws (FK to <see cref="ViewCatalogEntry.Id"/>).</summary>
        public string View { get; set; }

        /// <summary>AutoCAD block name to insert.</summary>
        public string BlockName { get; set; }

        public string Layer { get; set; }
        public int Color { get; set; }
        public double Scale { get; set; } = 1.0;
        public double Rotation { get; set; }
    }

    /// <summary>
    /// Aggregate of every catalog the configurator consumes. Lists are never
    /// null so callers can enumerate without guarding.
    /// </summary>
    public sealed class RackCatalog
    {
        /// <summary>Post profiles. Reinforcements are not a separate part — they are posts, drawn from here too.</summary>
        public IReadOnlyList<ProfileCatalogEntry> PostProfiles { get; set; } = new List<ProfileCatalogEntry>();

        /// <summary>
        /// Celosía/truss profiles. Horizontals and diagonals are not different parts — both are truss
        /// members drawn from this single catalog (a profile can be used either way).
        /// </summary>
        public IReadOnlyList<ProfileCatalogEntry> TrussProfiles { get; set; } = new List<ProfileCatalogEntry>();
        public IReadOnlyList<BasePlateCatalogEntry> BasePlates { get; set; } = new List<BasePlateCatalogEntry>();

        /// <summary>Roller-bed components (rail, roller, brake, stop) for flow / pushback beds.</summary>
        public IReadOnlyList<FlowBedComponentCatalogEntry> FlowBedProfiles { get; set; } = new List<FlowBedComponentCatalogEntry>();

        /// <summary>Load-beam ("larguero") SKUs and their end connectors ("ménsulas").</summary>
        public IReadOnlyList<BeamProfileCatalogEntry> BeamProfiles { get; set; } = new List<BeamProfileCatalogEntry>();
        public IReadOnlyList<MensulaCatalogEntry> Mensulas { get; set; } = new List<MensulaCatalogEntry>();

        /// <summary>Spacer ("separador de cabecera") profiles that tie adjacent frames (dynamic) or fondos (selectivo doble profundidad).</summary>
        public IReadOnlyList<ProfileCatalogEntry> SpacerProfiles { get; set; } = new List<ProfileCatalogEntry>();
        public IReadOnlyList<ProfileCatalogEntry> StructuralSpacerProfiles { get; set; } = new List<ProfileCatalogEntry>();

        /// <summary>I-78: the entrepaños of a mezzanine floor (rol ENTREPANO): they rest on the step of two largueros that face each other.</summary>
        public IReadOnlyList<ProfileCatalogEntry> FloorPanelProfiles { get; set; } = new List<ProfileCatalogEntry>();

        /// <summary>Safety accessories (protectores, desviadores, topes, guardas, parrillas) — for selection + BOM.</summary>
        public IReadOnlyList<SafetyElementCatalogEntry> SafetyElements { get; set; } = new List<SafetyElementCatalogEntry>();
        public IReadOnlyList<ConnectionPointCatalogEntry> ConnectionPoints { get; set; } = new List<ConnectionPointCatalogEntry>();
        public IReadOnlyList<ConnectionLayoutEntry> ConnectionLayout { get; set; } = new List<ConnectionLayoutEntry>();
        public IReadOnlyList<ViewCatalogEntry> Views { get; set; } = new List<ViewCatalogEntry>();
        public IReadOnlyList<BlockCatalogEntry> Blocks { get; set; } = new List<BlockCatalogEntry>();
        public RackDefaults Defaults { get; set; } = new RackDefaults();

        // ---- Structural bolted cabecera (ADR-0053) ----
        // Rows marked ESTRUCTURAL never enter PostProfiles / TrussProfiles / BasePlates: every existing selector
        // reads those three lists unfiltered, so keeping them apart is what keeps the selectors unchanged.

        /// <summary>Posts of the structural bolted cabecera (<c>secciones.csv</c>, rol POSTE, construccion ESTRUCTURAL).</summary>
        public IReadOnlyList<ProfileCatalogEntry> StructuralPostProfiles { get; set; } = new List<ProfileCatalogEntry>();

        /// <summary>Bolted celosía members (<c>secciones.csv</c>, rol CELOSIA, construccion ESTRUCTURAL).</summary>
        public IReadOnlyList<ProfileCatalogEntry> StructuralTrussProfiles { get; set; } = new List<ProfileCatalogEntry>();

        /// <summary>Base plates of the structural bolted cabecera (<c>base-plates.csv</c>, construccion ESTRUCTURAL).</summary>
        public IReadOnlyList<BasePlateCatalogEntry> StructuralBasePlates { get; set; } = new List<BasePlateCatalogEntry>();

        /// <summary>Lattice plates welded to a structural post (<c>lattice-plates.csv</c>).</summary>
        public IReadOnlyList<LatticePlateCatalogEntry> LatticePlates { get; set; } = new List<LatticePlateCatalogEntry>();

        /// <summary>
        /// Templates of the structural bolted cabecera (<c>structural-header-templates.json</c>), in the order of the
        /// file. They travel WITH the catalog so that a system resolves a structural cabecera from the same snapshot it
        /// was given, instead of reading the folder again on every calculation (I-72 A-7). Empty when the file is
        /// missing or is not valid JSON; the catalog validator reports the latter.
        /// </summary>
        public IReadOnlyList<RackFrames.StructuralHeaderTemplate> StructuralHeaderTemplates { get; set; }
            = new List<RackFrames.StructuralHeaderTemplate>();
    }
}
