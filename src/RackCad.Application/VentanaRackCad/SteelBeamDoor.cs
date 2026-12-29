using System;
using System.Collections.Generic;
using System.Linq;
using RackCad.Application.Persistence;
using RackCad.Application.StructuralSections;
using RackCad.Application.Systems.SteelBeams;
using RackCad.Application.Workspace;
using RackCad.Domain.Systems.SteelBeams;

namespace RackCad.Application.VentanaRackCad
{
    /// <summary>What a write of the page «Viga» does with a template of the drawing, besides the beam it carries.</summary>
    public enum SteelBeamTemplateAction
    {
        None = 0,

        /// <summary>The template of <see cref="SteelBeamWriteRequest.Template"/> is saved, new or changed, and every beam that follows it is redrawn.</summary>
        Save,

        /// <summary>It only changes of name.</summary>
        Rename,

        /// <summary>It is deleted; the beams that followed it stay as they are, following none.</summary>
        Delete,
    }

    /// <summary>
    /// I-88: the page «Viga» asks AutoCAD to write the beam it shows, which is immutable: nothing the user does afterwards reaches what is written. With no
    /// <see cref="RackId"/> it is a new one, inserted with the views of <see cref="Insert"/>; with it, every view of that beam is redrawn in its place and the ones of
    /// <see cref="Insert"/> are added to it. A write of a template carries no <see cref="Beam"/> when the page has none of the drawing. All of it is one operation.
    /// </summary>
    public sealed record SteelBeamWriteRequest(long RequestId, SessionId Session, SteelBeam Beam, string RackId, IReadOnlyList<SteelBeamViewKind> Insert)
    {
        public bool IsNew => string.IsNullOrWhiteSpace(RackId);

        public bool Inserts => Insert != null && Insert.Count > 0;

        /// <summary>A new beam goes from a point to another one of the drawing, and its length is what there is between them.</summary>
        public bool ByTwoPoints { get; init; }

        public SteelBeamTemplateAction TemplateAction { get; init; }

        /// <summary>The template of the action, as it is to be; of a deleted one only its id counts.</summary>
        public SteelBeamTemplate Template { get; init; }
    }

    /// <summary>
    /// What AutoCAD answered to the write of that number. <see cref="Written"/>: the drawing has what was sent, and <see cref="Beam"/> is the beam of the page as it is there, with
    /// its name and its length; null when the write carried none. <see cref="Templates"/> are the ones of the drawing now; null when they were not read.
    /// </summary>
    public sealed record SteelBeamWritten(long RequestId, bool Written, bool Failed, string Message, string RackId = null, SteelBeam Beam = null, IReadOnlyList<SteelBeamTemplateEntry> Templates = null);

    /// <summary>What RACKVIGAABRIR read: the beam of the request, when it names one (whether it opens in the page and, if not, why), and the templates of the drawing.</summary>
    public sealed record SteelBeamRead(long RequestId, string RackId, bool Opens, string Name, SteelBeam Beam, string Reason, IReadOnlyList<SteelBeamTemplateEntry> Templates)
    {
        public static SteelBeamRead Refused(long requestId, string rackId, string name, string reason) => new SteelBeamRead(requestId, rackId, false, name, null, reason, null);
    }

    /// <summary>I-88: the door of the page «Viga», with the rules of the other doors of the window (<see cref="IRackCadMezzanineDoorPort"/>).</summary>
    public interface IRackCadSteelBeamDoorPort : IRackCadRackDoorPort
    {
        /// <summary>RACKVIGAABRIR: reads a beam, or only the templates of the drawing when the request names no rack.</summary>
        RackCadClassicResult RequestSteelBeam(RackDoorRequest request);

        /// <summary>RACKVIGAINSERTAR, when it inserts views, or RACKVIGAAPLICAR.</summary>
        RackCadClassicResult RequestSteelBeamWrite(SteelBeamWriteRequest request);

        event Action<SteelBeamRead> SteelBeamRead;

        event Action<SteelBeamWritten> SteelBeamWritten;
    }

    /// <summary>The views of the beams of a drawing, each with its envelope, in the order of its blocks, and the register of its templates.</summary>
    public sealed record SteelBeamDrawing(IReadOnlyList<RackEmbedDocument> Views, DrawingTemplatesRegister Register);

    /// <summary>
    /// A beam of the drawing that is written: its data, and its views by their place in <see cref="SteelBeamDrawing.Views"/>. Its lines are drawn again only when they may be others
    /// (<see cref="Redraws"/>): a template that is renamed or deleted only changes what its beams say, also of one whose section the catalog does not have.
    /// </summary>
    public sealed record SteelBeamRackWrite(string RackId, SteelBeam Beam, string DesignJson, IReadOnlyList<(int Index, SteelBeamViewKind Kind)> Views, bool Redraws = true);

    /// <summary>
    /// What a write does to the drawing: whether it can and, if not, why; the beam of the page with its name and its design, the views that are added, every beam that is redrawn
    /// in its place (the one of the page among them) and the text of the register, or null when it does not change.
    /// </summary>
    public sealed record SteelBeamWritePlan(bool CanWrite, string Reason)
    {
        public static SteelBeamWritePlan Refused(string reason) => new SteelBeamWritePlan(false, reason);

        public SteelBeam Beam { get; init; }

        public string DesignJson { get; init; }

        public IReadOnlyList<SteelBeamViewKind> Insert { get; init; } = Array.Empty<SteelBeamViewKind>();

        public IReadOnlyList<SteelBeamRackWrite> Racks { get; init; } = Array.Empty<SteelBeamRackWrite>();

        public string RegisterJson { get; init; }

        /// <summary>What the write has to say besides what it did: a template left behind, beams that could not be read.</summary>
        public IReadOnlyList<string> Notes { get; init; } = Array.Empty<string>();
    }

    /// <summary>I-88: the pure rules of the door of the page «Viga»; the commands and the page only call them. Its words are in <see cref="SteelBeamDoorTexts"/>.</summary>
    public static class SteelBeamDoorRules
    {
        /// <summary>The command that opens the page.</summary>
        public const string OpenCommand = "RACKVIGA";

        /// <summary>The read; it only reads (no undo marker, no history), and RACKVIGA and RACKEDITAR run it inside themselves.</summary>
        public const string ReadCommand = "RACKVIGAABRIR";

        /// <summary>The insertion of views, of a new beam or of the one that is opened; one «U» undoes it.</summary>
        public const string InsertCommand = "RACKVIGAINSERTAR";

        /// <summary>«Actualizar», and the writes of a template: each redraws every beam it changes; one «U» undoes it.</summary>
        public const string UpdateCommand = "RACKVIGAAPLICAR";

        /// <summary>
        /// A beam between two points: where its left end goes, how it is turned and its length. The left end is the one at the left, whichever was picked first, so a frontal is
        /// never upside down; in a vertical one it is the lower.
        /// </summary>
        public static (double X, double Y, double Angle, double Length) Between(double x1, double y1, double x2, double y2)
        {
            var (dx, dy) = (x2 - x1, y2 - y1);
            var length = Math.Round(Math.Sqrt(dx * dx + dy * dy), 4);
            var isBackwards = dx < -1e-6 * length || (Math.Abs(dx) <= 1e-6 * length && dy < 0);
            return isBackwards ? (x2, y2, Math.Atan2(-dy, -dx), length) : (x1, y1, Math.Atan2(dy, dx), length);
        }

        /// <summary>The views of the request, each once, in their order.</summary>
        public static IReadOnlyList<SteelBeamViewKind> ViewsOf(SteelBeamWriteRequest request) => (request.Insert ?? Array.Empty<SteelBeamViewKind>()).Distinct().OrderBy(kind => kind).ToArray();

        /// <summary>Why the request cannot be written, whatever the drawing has; null when it can.</summary>
        public static string RefusalOf(SteelBeamWriteRequest request, StructuralSectionCatalog catalog)
        {
            if (request == null || (request.Beam == null && request.TemplateAction == SteelBeamTemplateAction.None)) return SteelBeamDoorTexts.NothingToWrite;
            if (request.TemplateAction != SteelBeamTemplateAction.None && string.IsNullOrWhiteSpace(request.Template?.Id)) return SteelBeamDoorTexts.TemplateGone;
            if (request.Beam != null && SteelBeamRules.ErrorsOf(request.Beam, catalog).FirstOrDefault() is string error) return "La viga tiene errores: " + error;
            return request.Beam != null && request.IsNew && ViewsOf(request).Count == 0 ? SteelBeamDoorTexts.NoViews : null;
        }

        // ------------------------------------------------------------------ what the drawing has

        /// <summary>The beams of the drawing, each once, by their first view. One whose data are not read has no <see cref="SteelBeamOfDrawing.Beam"/>.</summary>
        public static IReadOnlyList<SteelBeamOfDrawing> BeamsOf(SteelBeamDrawing drawing) => drawing.Views.Where(IsBeam).GroupBy(view => view.Id.Trim(), StringComparer.OrdinalIgnoreCase)
            .Select(views => SteelBeamTemplates.BeamOf(views.Key, views.First().Name, views.First().Design)).ToArray();

        public static bool IsBeam(RackEmbedDocument view) =>
            view != null && !string.IsNullOrWhiteSpace(view.Id) && string.Equals(view.Kind, RackEmbedDocument.KindSteelBeam, StringComparison.OrdinalIgnoreCase);

        public static IReadOnlyList<SteelBeamTemplateEntry> TemplatesOf(SteelBeamDrawing drawing) => SteelBeamTemplates.Of(drawing.Register, BeamsOf(drawing));

        /// <summary>
        /// The answer of the read: every view of one identity, with words this version knows and the same design, one this version reads. It opens with the name of the rack. With
        /// no rack asked, only the templates.
        /// </summary>
        public static SteelBeamRead AnswerForOpen(long requestId, string rackId, SteelBeamDrawing drawing)
        {
            var templates = TemplatesOf(drawing);
            if (string.IsNullOrWhiteSpace(rackId)) return new SteelBeamRead(requestId, null, false, null, null, drawing.Register.Error ?? drawing.Register.Notice, templates);
            var reason = Check(rackId, drawing, out var name, out var project);
            return reason != null ? SteelBeamRead.Refused(requestId, rackId, name, reason) with { Templates = templates }
                : new SteelBeamRead(requestId, rackId, true, name, project.SteelBeam with { Name = name }, null, templates);
        }

        // ------------------------------------------------------------------ the plan of a write

        /// <summary>
        /// The plan of a write on the drawing as it is now. <paramref name="newName"/> is the name of a new beam. The beam of the page takes its place with its unknown fields; one that
        /// follows a template keeps following it only while its content is the one of the template (ADR-0061 §4). A template that is saved goes to the register and to every beam that
        /// follows it, or to none: with one that could not take it nothing is written.
        /// </summary>
        public static SteelBeamWritePlan PlanWrite(SteelBeamWriteRequest request, string newName, SteelBeamDrawing drawing, StructuralSectionCatalog catalog)
        {
            if (RefusalOf(request, catalog) is string refusal) return SteelBeamWritePlan.Refused(refusal);
            var register = drawing.Register;
            var beams = BeamsOf(drawing);
            var templates = SteelBeamTemplates.Of(register, beams).Select(entry => entry.Template).ToList();
            var notes = new List<string>();
            var action = request.TemplateAction;

            // What the action does to the templates of the drawing: «before» is the one it changes, «after» the same as it stays.
            SteelBeamTemplate before = null, after = null;
            if (action != SteelBeamTemplateAction.None)
            {
                if (!register.IsReadable) return SteelBeamWritePlan.Refused(register.Error);
                if (register.IsUnreadBeam(request.Template.Id)) return SteelBeamWritePlan.Refused(DrawingTemplatesRegister.UnreadText);
                before = templates.FirstOrDefault(one => SteelBeamTemplates.SameId(one.Id, request.Template.Id));
                if (before == null && action != SteelBeamTemplateAction.Save) return SteelBeamWritePlan.Refused(SteelBeamDoorTexts.TemplateGone);
                if (action != SteelBeamTemplateAction.Delete)
                {
                    if (SteelBeamTemplates.NameRefusal(request.Template.Name, request.Template.Id, templates) is string badName) return SteelBeamWritePlan.Refused(badName);
                    after = new SteelBeamTemplate((before?.Id ?? request.Template.Id).Trim(), request.Template.Name.Trim(), action == SteelBeamTemplateAction.Rename ? before.Content : request.Template.Content);
                    templates.Add(after);
                }

                templates.Remove(before);
            }

            // The beam of the page.
            var isOfDrawing = request.Beam != null && !request.IsNew;
            SteelBeam own = null;
            string ownJson = null;
            string carried = null; // the template it has in the drawing now
            if (request.Beam != null)
            {
                var name = newName;
                RackProject project = null;
                if (isOfDrawing)
                {
                    if (Check(request.RackId, drawing, out var current, out project) is string reason) return SteelBeamWritePlan.Refused(reason);
                    carried = project.SteelBeam.TemplateId;
                    name = string.IsNullOrWhiteSpace(request.Beam.Name) ? current : request.Beam.Name.Trim();
                }

                own = request.Beam with { Name = name };
                if (action == SteelBeamTemplateAction.Save) own = SteelBeamTemplates.Follow(own, after);
                else if (action == SteelBeamTemplateAction.Delete && SteelBeamTemplates.SameId(own.TemplateId, before.Id)) own = SteelBeamTemplates.LetGo(own);
                else own = Linked(own, templates, register.IsReadable && !register.IsUnreadBeam(own.TemplateId), notes);
                ownJson = SteelBeamDesign.JsonOf(own, project);
            }

            // Every beam that is redrawn: the one of the page, and the others that follow the template of the action.
            var racks = new List<SteelBeamRackWrite>();
            var looked = new List<string>(); // the ones whose length gives them something to look at
            if (isOfDrawing) racks.Add(new SteelBeamRackWrite(request.RackId.Trim(), own, ownJson, ViewsOf(request.RackId, drawing)));
            foreach (var one in beams.Where(one => before != null && SteelBeamTemplates.SameId(one.Beam?.TemplateId, before.Id) && !(isOfDrawing && SteelBeamTemplates.SameId(one.RackId, request.RackId))))
            {
                if (Check(one.RackId, drawing, out var name, out var project) is string reason) return SteelBeamWritePlan.Refused(reason);
                var beam = project.SteelBeam with { Name = name };
                if (action == SteelBeamTemplateAction.Delete) beam = SteelBeamTemplates.LetGo(beam);
                else if (action == SteelBeamTemplateAction.Rename) beam = beam with { TemplateName = after.Name };
                else
                {
                    beam = SteelBeamTemplates.Follow(beam, after);
                    if (SteelBeamRules.ErrorsOf(beam, catalog).FirstOrDefault() is string error) return SteelBeamWritePlan.Refused(SteelBeamDoorTexts.CannotTake(name, beam.Length, error));
                    if (SteelBeamRules.LengthNoticesOf(beam, catalog).Count > 0) looked.Add(name);
                }

                racks.Add(new SteelBeamRackWrite(one.RackId, beam, SteelBeamDesign.JsonOf(beam, project), ViewsOf(one.RackId, drawing), action == SteelBeamTemplateAction.Save));
            }

            if (before != null && beams.Where(one => one.Beam == null).Select(one => one.Name).ToArray() is { Length: > 0 } unread) notes.Add(SteelBeamDoorTexts.Unread(unread));

            if (looked.Count > 0) notes.Add(SteelBeamDoorTexts.LookAt(looked));
            if (own != null && request.IsNew && request.ByTwoPoints && SteelBeamRules.LengthNoticesOf(own, catalog) is { Count: > 0 } notices) notes.Add("Con ese largo hay avisos. " + string.Join(" ", notices));

            // The register gets what changed, and a template the drawing had only in a beam: the one written brings it, or was the last one to carry it.
            bool IsOnlyInBeams(string id) => templates.Any(one => SteelBeamTemplates.SameId(one.Id, id)) && !register.Beams.Any(one => SteelBeamTemplates.SameId(one.Id, id));
            var changes = action != SteelBeamTemplateAction.None || IsOnlyInBeams(own?.TemplateId) || IsOnlyInBeams(request.Beam?.TemplateId) || IsOnlyInBeams(carried);
            return new SteelBeamWritePlan(true, null)
            {
                Beam = own,
                DesignJson = ownJson,
                Insert = own == null ? Array.Empty<SteelBeamViewKind>() : ViewsOf(request),
                Racks = racks,
                RegisterJson = register.IsReadable && changes ? register.WithBeams(templates) : null,
                Notes = notes,
            };
        }

        // The beam of the page keeps the template it says while it is as the template is, with the name the template has now. One the drawing does not have (of a design of the
        // library) joins the drawing with the beam, unless another one has its name.
        private static SteelBeam Linked(SteelBeam beam, List<SteelBeamTemplate> templates, bool canJoin, List<string> notes)
        {
            if (beam.TemplateId == null) return beam;
            var template = templates.FirstOrDefault(one => SteelBeamTemplates.SameId(one.Id, beam.TemplateId));
            if (template == null)
            {
                if (!canJoin) return beam;
                var carried = SteelBeamTemplates.CarriedBy(beam);
                if (SteelBeamTemplates.NameRefusal(carried.Name, carried.Id, templates) != null)
                {
                    notes.Add("El dibujo ya tiene otra plantilla «" + carried.Name + "»: la viga no sigue ninguna.");
                    return SteelBeamTemplates.LetGo(beam);
                }

                templates.Add(carried);
                return beam;
            }

            if (beam.Content.Equals(template.Content)) return SteelBeamTemplates.Follow(beam, template);
            notes.Add("Ya no sigue a la plantilla «" + template.Name + "»: es distinta.");
            return SteelBeamTemplates.LetGo(beam);
        }

        // ------------------------------------------------------------------ the checks

        private static bool IsOf(RackEmbedDocument view, string rackId) => view != null && SteelBeamTemplates.SameId(view.Id, rackId);

        private static IReadOnlyList<(int Index, SteelBeamViewKind Kind)> ViewsOf(string rackId, SteelBeamDrawing drawing) =>
            drawing.Views.Select((view, index) => (view, index)).Where(one => IsOf(one.view, rackId)).Select(one => (one.index, SteelBeamViewWords.KindOf(one.view.View).Value)).ToArray();

        // Null when the views of that rack are a beam this version opens.
        private static string Check(string rackId, SteelBeamDrawing drawing, out string name, out RackProject project)
        {
            project = null;
            var views = drawing.Views.Where(view => IsOf(view, rackId)).ToList();
            name = (views.FirstOrDefault()?.Name ?? string.Empty).Trim();
            if (views.Count == 0) return SteelBeamDoorTexts.Gone;
            if (!views.All(IsBeam)) return SteelBeamDoorTexts.NotABeam;
            if (views.Any(view => !string.Equals(view.Design, views[0].Design, StringComparison.Ordinal))) return SteelBeamDoorTexts.Divergent(name);
            if (views.Any(view => SteelBeamViewWords.KindOf(view.View) == null)) return SteelBeamDoorTexts.UnknownView(name);
            try
            {
                project = SteelBeamDesign.Read(views[0].Design);
            }
            catch (InvalidOperationException ex)
            {
                return SteelBeamDoorTexts.NotRead(name, ex.Message);
            }

            if (name.Length == 0) name = (project.SteelBeam.Name ?? string.Empty).Trim();
            return null;
        }
    }
}
