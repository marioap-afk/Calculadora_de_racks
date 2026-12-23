using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using RackCad.Application.Persistence;
using RackCad.Application.ProjectVariables;
using RackCad.Application.Systems.Selective;
using RackCad.Application.Systems.SteelBeams;
using RackCad.Application.Systems.SteelColumns;
using RackCad.Application.Systems.SteelFrames;
using RackCad.Application.Workspace;
using RackCad.Domain.RackFrames;
using RackCad.Domain.Systems.Selective;
using RackCad.Application.RackFrames;

namespace RackCad.Application.VentanaRackCad
{
    // I-76: the page «Plantillas» of the RackCad window and its door, with the rules of the page «Variables»: a read and a write, one request
    // at a time, each with its number and the drawing it was made for.

    /// <summary>
    /// I-76: the system of a rack that can use a cabecera template: a Selectivo chooses one by post; a Dinámico and a Push Back, one for all
    /// their cabeceras (Owner, 2026-12-13), and so does a picking tower (I-79 Lote 8).
    /// </summary>
    public enum TemplateRackKind
    {
        Selective = 0,
        Dynamic,
        PushBack,
        PickTower,
    }

    /// <summary>One post that uses a template, with the top load level it must reach (0 = none).</summary>
    public sealed record TemplatePostUse(int Fondo, int Post, double TopLoadLevel);

    /// <summary>
    /// One rack that uses a template: the version it carries and its posts. One entry per rack and template. A Dinámico or a Push Back
    /// uses it in all its cabeceras: one entry of <paramref name="Posts"/> holds the top load level of the rack.
    /// </summary>
    public sealed record TemplateRackUse(string RackId, string RackName, int FondoCount, DrawingCabeceraTemplate Version, IReadOnlyList<TemplatePostUse> Posts,
        TemplateRackKind Kind = TemplateRackKind.Selective)
    {
        /// <summary>«P1, P3 a P6», or «Fondo 1: P1 · Fondo 2: P1 a P4»; «Todo el rack» in a Dinámico or a Push Back.</summary>
        public string Where => Kind == TemplateRackKind.Selective ? DrawingTemplatesRules.Places(Posts, FondoCount) : "Todo el rack";

        /// <summary>Where some of its <see cref="Posts"/> are, in the words of the page: the posts of a Selectivo, all the cabeceras of the others.</summary>
        public string PlacesOf(IEnumerable<TemplatePostUse> posts)
            => Kind == TemplateRackKind.Selective ? DrawingTemplatesRules.Places(posts, FondoCount) : "todas sus cabeceras";

        /// <summary>The posts where a template would end below their top load level; none with the height of each post, which always reaches.</summary>
        public IReadOnlyList<TemplatePostUse> TooLow(DrawingCabeceraTemplate template)
            => template?.Cabecera == null || template.EachPostHeight
                ? Array.Empty<TemplatePostUse>()
                : Posts.Where(p => SelectiveCabeceraHeightReview.IsBelowTopLoad(template.Cabecera.Height, p.TopLoadLevel)).ToList();
    }

    /// <summary>
    /// I-76: one Selectivo that uses a frente or level template: the version it carries and its frentes or cells. One entry per rack and
    /// template.
    /// </summary>
    public sealed record TemplateSystemUse(string RackId, string RackName, int FondoCount, DrawingSystemTemplate Version, IReadOnlyList<SelectiveSystemTemplatePlace> Places)
    {
        /// <summary>«F1, F3 a F5», «N2 de F1 · N3 de F4», with «Fondo 1: …» when the rack has several.</summary>
        public string Where => DrawingTemplatesRules.SystemPlaces(Places, FondoCount);
    }

    /// <summary>I-76: one frente or level template of the drawing, as it is now, and the racks that use it.</summary>
    public sealed record DrawingSystemTemplateEntry(DrawingSystemTemplate Template, IReadOnlyList<TemplateSystemUse> Uses)
    {
        /// <summary>The rack carries the template as it is now.</summary>
        public bool IsCurrent(TemplateSystemUse use) => SelectiveSystemTemplates.SameVersion(Template, use?.Version);

        /// <summary>The variables and formulas of its fields (I-74 Lote 21), and what is to say of them; null when there is nothing.</summary>
        public TemplateLinks Links { get; init; } = TemplateLinks.None;

        public string LinksNotice { get; init; }

        /// <summary>Its variables give now other values than the ones it has: a save puts them.</summary>
        public bool GivesOthers { get; init; }

        /// <summary>The names of the mezzanines with a type of front that takes its levels from it (I-78 L05): they follow it when they are opened, and no write of the page redraws them.</summary>
        public IReadOnlyList<string> Mezzanines { get; init; } = Array.Empty<string>();
    }

    /// <summary>I-76: why one rack could not take a write of the page (the page offers to leave it as it is).</summary>
    public sealed record TemplateRackProblem(string RackId, string RackName, string Reason);

    /// <summary>One template of the drawing, as it is now, and the racks that use it.</summary>
    public sealed record DrawingTemplateEntry(DrawingCabeceraTemplate Template, IReadOnlyList<TemplateRackUse> Uses)
    {
        /// <summary>The rack carries the template as it is now (a rack copied from another time carries an older version).</summary>
        public bool IsCurrent(TemplateRackUse use) => DrawingCabeceraTemplates.SameVersion(Template, use?.Version);

        /// <summary>The variables and formulas of its fields (I-74 Lote 21), and what is to say of them; null when there is nothing.</summary>
        public TemplateLinks Links { get; init; } = TemplateLinks.None;

        public string LinksNotice { get; init; }

        /// <summary>Its variables give now other values than the ones it has: a save puts them.</summary>
        public bool GivesOthers { get; init; }
    }

    /// <summary>
    /// The templates of the drawing: those of its register and those its racks carry. <paramref name="Notice"/> names the racks that could not
    /// be read; <paramref name="Fingerprint"/> is what a write compares with the drawing of its moment.
    /// </summary>
    public sealed record DrawingTemplatesSnapshot(string Error, IReadOnlyList<DrawingTemplateEntry> Templates, string Notice, string Fingerprint)
    {
        public bool IsReadable => Error == null;

        public DrawingTemplateEntry Find(string id) => Templates.FirstOrDefault(t => DrawingCabeceraTemplates.SameId(t.Template.Id, id));

        /// <summary>I-76: the frente and level templates of the drawing with the racks that use them.</summary>
        public IReadOnlyList<DrawingSystemTemplateEntry> Systems { get; init; } = Array.Empty<DrawingSystemTemplateEntry>();

        /// <summary>I-88: the templates of beams with the beams that follow them. The page only lists them: the page «Viga» is the one that changes them.</summary>
        public IReadOnlyList<SteelBeamTemplateEntry> Beams { get; init; } = Array.Empty<SteelBeamTemplateEntry>();

        /// <summary>I-88: the same of the columns, which are changed in the page «Columna».</summary>
        public IReadOnlyList<SteelColumnTemplateEntry> Columns { get; init; } = Array.Empty<SteelColumnTemplateEntry>();

        /// <summary>I-88: and of the rigid frames, which are changed in the page «Marco rígido».</summary>
        public IReadOnlyList<SteelFrameTemplateEntry> Frames { get; init; } = Array.Empty<SteelFrameTemplateEntry>();

        /// <summary>The variables of the drawing as they were read with the templates (I-74 Lote 21): what their fields can be linked to.</summary>
        public ProjectVariablesReadResult Variables { get; init; }

        public DrawingSystemTemplateEntry FindSystem(string id) => Systems.FirstOrDefault(t => SelectiveSystemTemplates.SameId(t.Template.Id, id));

        public static DrawingTemplatesSnapshot Unreadable(string error)
            => new DrawingTemplatesSnapshot(string.IsNullOrWhiteSpace(error) ? "No se pudieron leer las plantillas." : error.Trim(), Array.Empty<DrawingTemplateEntry>(), null, null);
    }

    /// <summary>The page asks AutoCAD to read the templates of the drawing of the session.</summary>
    public sealed record TemplatesDoorRequest(long RequestId, SessionId Session);

    public sealed record TemplatesDoorRead(long RequestId, DrawingTemplatesSnapshot Snapshot);

    /// <summary>
    /// One write of the page, with the fingerprint of what it showed. Either <paramref name="Template"/> (a cabecera) or
    /// <paramref name="SystemTemplate"/> (a frente or a level, I-76) is saved (new or changed) and the racks that use it take it, but those of
    /// <paramref name="KeepOwnRackIds"/>, which keep what they have as their own; or the template <paramref name="DeleteId"/> is deleted, and
    /// the racks that used it take <paramref name="ReplacementId"/>, or keep theirs as their own.
    /// </summary>
    public sealed record TemplatesDoorWrite(
        long RequestId,
        SessionId Session,
        string Fingerprint,
        DrawingCabeceraTemplate Template,
        IReadOnlyList<string> KeepOwnRackIds = null,
        string DeleteId = null,
        string ReplacementId = null,
        DrawingSystemTemplate SystemTemplate = null)
    {
        /// <summary>
        /// The variables and formulas of the template that is saved (I-74 Lote 21): its numbers are the ones they give. Null keeps the ones the
        /// drawing has for it.
        /// </summary>
        public TemplateLinks Links { get; init; }

        /// <summary>Exactly one of the three things a write does.</summary>
        public bool IsWellFormed => (Template != null ? 1 : 0) + (SystemTemplate != null ? 1 : 0) + (DeleteId != null ? 1 : 0) == 1;
    }

    /// <summary>
    /// The answer of a write: whether it was written, what to tell, and the racks it redrew. <see cref="Problems"/> (I-76): the racks that
    /// could not take it, when that is why nothing was written.
    /// </summary>
    public sealed record TemplatesDoorWritten(long RequestId, bool Written, string Message, IReadOnlyList<string> RedrawnRackIds = null)
    {
        public IReadOnlyList<TemplateRackProblem> Problems { get; init; } = Array.Empty<TemplateRackProblem>();
    }

    /// <summary>The door of the page «Plantillas»; a window has the page only when its door to the racks also implements it.</summary>
    public interface IRackCadTemplatesDoorPort : IRackCadRackDoorPort
    {
        /// <summary>Asks AutoCAD to read the templates (RACKPLANTILLASLEER); the answer arrives with <see cref="TemplatesRead"/>.</summary>
        RackCadClassicResult RequestTemplates(TemplatesDoorRequest request);

        /// <summary>Asks AutoCAD to write (RACKPLANTILLASAPLICAR): the template and every rack that changes, all or none; the answer arrives with <see cref="TemplatesWritten"/>.</summary>
        RackCadClassicResult RequestTemplatesWrite(TemplatesDoorWrite write);

        event Action<TemplatesDoorRead> TemplatesRead;

        event Action<TemplatesDoorWritten> TemplatesWritten;
    }

    /// <summary>The words of the templates the window and the command share.</summary>
    public static class DrawingTemplatesText
    {
        public static string Height(DrawingCabeceraTemplate template)
            => template?.Cabecera == null ? string.Empty
                : template.EachPostHeight ? "Alto de cada poste"
                : template.Cabecera.Height.ToString("0.###", CultureInfo.InvariantCulture) + " in";

        /// <summary>I-74 Lote 25 (ADR-0078): the peralte of the posts that use a formed template: the one of each rack, or its own.</summary>
        public static string Peralte(DrawingCabeceraTemplate template)
            => template?.Cabecera == null ? string.Empty
                : DrawingCabeceraTemplates.GivenPostPeralte(template) is double own ? own.ToString("0.###", CultureInfo.InvariantCulture) + " in"
                : "El de cada rack";

        public static string Posts(IEnumerable<TemplatePostUse> posts, int fondoCount) => DrawingTemplatesRules.Places(posts, fondoCount);

        public static string Racks(int count) => count.ToString(CultureInfo.InvariantCulture) + (count == 1 ? " rack" : " racks");

        /// <summary>Why a template without recipe or height cannot be used, in every system.</summary>
        public const string NotUsable = "Esa plantilla no se puede usar: le falta la cabecera o su altura.";

        /// <summary>Why a rack of one type of cabecera cannot take a template of the other, in every system.</summary>
        public static string WrongType(DrawingCabeceraTemplate template, FrameConstruction rack)
            => "La plantilla «" + template.Name + "» es «" + CabeceraDraftEditor.ConstructionLabel(template.Cabecera.Construction) + "» y el rack usa «"
               + CabeceraDraftEditor.ConstructionLabel(rack) + "». Un rack usa un solo tipo de cabecera.";
    }
}
