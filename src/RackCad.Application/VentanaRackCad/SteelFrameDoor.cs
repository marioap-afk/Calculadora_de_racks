using System;
using System.Collections.Generic;
using System.Linq;
using RackCad.Application.Persistence;
using RackCad.Application.StructuralSections;
using RackCad.Application.Systems.SteelBeams;
using RackCad.Application.Systems.SteelColumns;
using RackCad.Application.Systems.SteelFrames;
using RackCad.Application.Workspace;
using RackCad.Domain.Systems.SteelBeams;
using RackCad.Domain.Systems.SteelColumns;
using RackCad.Domain.Systems.SteelFrames;

namespace RackCad.Application.VentanaRackCad
{
    /// <summary>What a write of the page «Marco rígido» does with a template of the drawing, besides the frame it carries.</summary>
    public enum SteelFrameTemplateAction
    {
        None = 0,

        /// <summary>The template of <see cref="SteelFrameWriteRequest.Template"/> is saved, new or changed, and every frame that follows it is redrawn.</summary>
        Save,

        /// <summary>It only changes of name.</summary>
        Rename,

        /// <summary>It is deleted; the frames that followed it stay as they are, following none.</summary>
        Delete,
    }

    /// <summary>
    /// I-88: the page «Marco rígido» asks AutoCAD to write the frame it shows, which is immutable: nothing the user does afterwards reaches what is written. With no
    /// <see cref="RackId"/> it is a new one, inserted with the views of <see cref="Insert"/>; with it, every view of that frame is redrawn in its place and the ones of
    /// <see cref="Insert"/> are added to it. A write of a template carries no <see cref="Frame"/> when the page has none of the drawing. All of it is one operation.
    /// </summary>
    public sealed record SteelFrameWriteRequest(long RequestId, SessionId Session, SteelFrame Frame, string RackId, IReadOnlyList<SteelColumnViewKind> Insert)
    {
        public bool IsNew => string.IsNullOrWhiteSpace(RackId);

        public bool Inserts => Insert != null && Insert.Count > 0;

        /// <summary>
        /// A new frame goes from a point to another one of the drawing, and its span is what there is between them: the axes of its columns or their inner faces, whichever it is measured
        /// between.
        /// </summary>
        public bool ByTwoPoints { get; init; }

        public SteelFrameTemplateAction TemplateAction { get; init; }

        /// <summary>The template of the action, as it is to be; of a deleted one only its id counts.</summary>
        public SteelFrameTemplate Template { get; init; }

        /// <summary>
        /// The templates of the pieces of the frame of the page that are saved, new or changed (D-84): the loose columns, or beams, that follow them are redrawn, as their own pages do. It is a
        /// write of its own, without the frame, in one operation; <see cref="RackId"/> only says which frame asks for it.
        /// </summary>
        public SteelColumnTemplate ColumnTemplate { get; init; }

        public SteelBeamTemplate BeamTemplate { get; init; }

        public bool SavesPieces => ColumnTemplate != null || BeamTemplate != null;
    }

    /// <summary>
    /// What AutoCAD answered to the write of that number. <see cref="Written"/>: the drawing has what was sent, and <see cref="Frame"/> is the frame of the page as it is there, with
    /// its name; null when the write carried none. <see cref="Templates"/> are the ones of the drawing now; null when they were not read.
    /// </summary>
    public sealed record SteelFrameWritten(long RequestId, bool Written, bool Failed, string Message, string RackId = null, SteelFrame Frame = null, IReadOnlyList<SteelFrameTemplateEntry> Templates = null)
    {
        /// <summary>The templates of columns of the drawing, read with <see cref="Templates"/>, each with the loose columns that follow it.</summary>
        public IReadOnlyList<SteelColumnTemplateEntry> Columns { get; init; }

        /// <summary>And the ones of beams.</summary>
        public IReadOnlyList<SteelBeamTemplateEntry> Beams { get; init; }
    }

    /// <summary>What RACKMARCOABRIR read: the frame of the request, when it names one (whether it opens in the page and, if not, why), and the templates of the drawing.</summary>
    public sealed record SteelFrameRead(long RequestId, string RackId, bool Opens, string Name, SteelFrame Frame, string Reason, IReadOnlyList<SteelFrameTemplateEntry> Templates)
    {
        /// <summary>The templates of columns of the drawing, for the ones of the frame, each with the loose columns that follow it; null when they were not read.</summary>
        public IReadOnlyList<SteelColumnTemplateEntry> Columns { get; init; }

        /// <summary>And the ones of beams, for its beam.</summary>
        public IReadOnlyList<SteelBeamTemplateEntry> Beams { get; init; }

        public static SteelFrameRead Refused(long requestId, string rackId, string name, string reason) => new SteelFrameRead(requestId, rackId, false, name, null, reason, null);
    }

    /// <summary>I-88: the door of the page «Marco rígido», with the rules of the other doors of the window (<see cref="IRackCadMezzanineDoorPort"/>).</summary>
    public interface IRackCadSteelFrameDoorPort : IRackCadRackDoorPort
    {
        /// <summary>RACKMARCOABRIR: reads a frame, or only the templates of the drawing when the request names no rack.</summary>
        RackCadClassicResult RequestSteelFrame(RackDoorRequest request);

        /// <summary>RACKMARCOINSERTAR, when it inserts views, or RACKMARCOAPLICAR.</summary>
        RackCadClassicResult RequestSteelFrameWrite(SteelFrameWriteRequest request);

        event Action<SteelFrameRead> SteelFrameRead;

        event Action<SteelFrameWritten> SteelFrameWritten;
    }

    /// <summary>The views of the frames of a drawing, each with its envelope, in the order of its blocks, and the register of its templates.</summary>
    public sealed record SteelFrameDrawing(IReadOnlyList<RackEmbedDocument> Views, DrawingTemplatesRegister Register);

    /// <summary>
    /// A frame of the drawing that is written: its data, and its views by their place in <see cref="SteelFrameDrawing.Views"/>. Its lines are drawn again only when they may be others
    /// (<see cref="Redraws"/>): a template that is renamed or deleted only changes what its frames say, also of one whose section the catalog does not have.
    /// </summary>
    public sealed record SteelFrameRackWrite(string RackId, SteelFrame Frame, string DesignJson, IReadOnlyList<(int Index, SteelColumnViewKind Kind)> Views, bool Redraws = true);

    /// <summary>
    /// What a write does to the drawing: whether it can and, if not, why; the frame of the page with its name and its design, the views that are added, every frame that is redrawn
    /// in its place (the one of the page among them) and the text of the register, or null when it does not change.
    /// </summary>
    public sealed record SteelFrameWritePlan(bool CanWrite, string Reason)
    {
        public static SteelFrameWritePlan Refused(string reason) => new SteelFrameWritePlan(false, reason);

        public SteelFrame Frame { get; init; }

        public string DesignJson { get; init; }

        public IReadOnlyList<SteelColumnViewKind> Insert { get; init; } = Array.Empty<SteelColumnViewKind>();

        public IReadOnlyList<SteelFrameRackWrite> Racks { get; init; } = Array.Empty<SteelFrameRackWrite>();

        public string RegisterJson { get; init; }

        /// <summary>What it does to the template of a column and to the columns that follow it, and the same of a beam; null when it saves none.</summary>
        public SteelColumnWritePlan Columns { get; init; }

        public SteelBeamWritePlan Beams { get; init; }

        /// <summary>What the write has to say besides what it did: a template left behind, frames that could not be read.</summary>
        public IReadOnlyList<string> Notes { get; init; } = Array.Empty<string>();
    }

    /// <summary>I-88: the pure rules of the door of the page «Marco rígido»; the commands and the page only call them. Its words are in <see cref="SteelFrameDoorTexts"/>.</summary>
    public static class SteelFrameDoorRules
    {
        /// <summary>The command that opens the page.</summary>
        public const string OpenCommand = "RACKMARCO";

        /// <summary>The read; it only reads (no undo marker, no history), and RACKMARCO and RACKEDITAR run it inside themselves.</summary>
        public const string ReadCommand = "RACKMARCOABRIR";

        /// <summary>The insertion of views, of a new frame or of the one that is opened; one «U» undoes it.</summary>
        public const string InsertCommand = "RACKMARCOINSERTAR";

        /// <summary>«Actualizar», and the writes of a template: each redraws every frame it changes; one «U» undoes it.</summary>
        public const string UpdateCommand = "RACKMARCOAPLICAR";

        /// <summary>
        /// The frame between two points, with the span they give it: where the axis of its column A goes and how it is turned. Column A is the one at the left, whichever point was picked
        /// first, as the left end of a beam.
        /// </summary>
        public static (double X, double Y, double Angle, SteelFrame Frame) Between(SteelFrame frame, StructuralSectionCatalog catalog, double x1, double y1, double x2, double y2)
        {
            var (x, y, angle, length) = SteelBeamDoorRules.Between(x1, y1, x2, y2);
            var half = frame.SpanMode == SteelFrameSpanMode.Faces ? SteelFrameParts.Of(frame, catalog)?.Left.Half ?? 0 : 0; // from the inner face to the axis
            return (x - half * Math.Cos(angle), y - half * Math.Sin(angle), angle, frame with { Span = length });
        }

        /// <summary>The views of the request, each once, in their order.</summary>
        public static IReadOnlyList<SteelColumnViewKind> ViewsOf(SteelFrameWriteRequest request) => (request.Insert ?? Array.Empty<SteelColumnViewKind>()).Distinct().OrderBy(kind => kind).ToArray();

        /// <summary>Why the request cannot be written, whatever the drawing has; null when it can.</summary>
        public static string RefusalOf(SteelFrameWriteRequest request, StructuralSectionCatalog catalog)
        {
            if (request?.SavesPieces == true) return request.Frame == null && request.TemplateAction == SteelFrameTemplateAction.None ? null : SteelFrameDoorTexts.NothingToWrite;
            if (request == null || (request.Frame == null && request.TemplateAction == SteelFrameTemplateAction.None)) return SteelFrameDoorTexts.NothingToWrite;
            if (request.TemplateAction != SteelFrameTemplateAction.None && string.IsNullOrWhiteSpace(request.Template?.Id)) return SteelFrameDoorTexts.TemplateGone;
            if (request.Frame != null && SteelFrameRules.ErrorsOf(request.Frame, catalog).FirstOrDefault() is string error) return "El marco tiene errores: " + error;
            return request.Frame != null && request.IsNew && ViewsOf(request).Count == 0 ? SteelFrameDoorTexts.NoViews : null;
        }

        // ------------------------------------------------------------------ what the drawing has

        /// <summary>The frames of the drawing, each once, by their first view. One whose data are not read has no <see cref="SteelFrameOfDrawing.Frame"/>.</summary>
        public static IReadOnlyList<SteelFrameOfDrawing> FramesOf(SteelFrameDrawing drawing) => drawing.Views.Where(IsFrame).GroupBy(view => view.Id.Trim(), StringComparer.OrdinalIgnoreCase)
            .Select(views => SteelFrameTemplates.FrameOf(views.Key, views.First().Name, views.First().Design)).ToArray();

        public static bool IsFrame(RackEmbedDocument view) =>
            view != null && !string.IsNullOrWhiteSpace(view.Id) && string.Equals(view.Kind, RackEmbedDocument.KindSteelFrame, StringComparison.OrdinalIgnoreCase);

        /// <summary>The templates of columns of the drawing, by name, also the ones only a column brings.</summary>
        public static IReadOnlyList<SteelColumnTemplateEntry> ColumnsOf(SteelFrameDrawing drawing) => SteelColumnDoorRules.TemplatesOf(new SteelColumnDrawing(drawing.Views, drawing.Register));

        /// <summary>The templates of beams, the same.</summary>
        public static IReadOnlyList<SteelBeamTemplateEntry> BeamsOf(SteelFrameDrawing drawing) => SteelBeamDoorRules.TemplatesOf(new SteelBeamDrawing(drawing.Views, drawing.Register));

        public static IReadOnlyList<SteelFrameTemplateEntry> TemplatesOf(SteelFrameDrawing drawing) => SteelFrameTemplates.Of(drawing.Register, FramesOf(drawing));

        /// <summary>
        /// The answer of the read: every view of one identity, with words this version knows and the same design, one this version reads. It opens with the name of the rack. With
        /// no rack asked, only the templates.
        /// </summary>
        public static SteelFrameRead AnswerForOpen(long requestId, string rackId, SteelFrameDrawing drawing)
        {
            var (templates, columns, beams) = (TemplatesOf(drawing), ColumnsOf(drawing), BeamsOf(drawing));
            if (string.IsNullOrWhiteSpace(rackId)) return new SteelFrameRead(requestId, null, false, null, null, drawing.Register.Error ?? drawing.Register.Notice, templates) { Columns = columns, Beams = beams };
            var reason = Check(rackId, drawing, out var name, out var project);
            return reason != null ? SteelFrameRead.Refused(requestId, rackId, name, reason) with { Templates = templates, Columns = columns, Beams = beams }
                : new SteelFrameRead(requestId, rackId, true, name, project.SteelFrame with { Name = name }, null, templates) { Columns = columns, Beams = beams };
        }

        // ------------------------------------------------------------------ the plan of a write

        /// <summary>
        /// The plan of a write on the drawing as it is now. <paramref name="newName"/> is the name of a new frame. The frame of the page takes its place with its unknown fields; one that
        /// follows a template keeps following it only while its content is the one of the template (ADR-0061 §4). A template that is saved goes to the register and to every frame that
        /// follows it, or to none: with one that could not take it nothing is written.
        /// </summary>
        public static SteelFrameWritePlan PlanWrite(SteelFrameWriteRequest request, string newName, SteelFrameDrawing drawing, StructuralSectionCatalog catalog)
        {
            if (RefusalOf(request, catalog) is string refusal) return SteelFrameWritePlan.Refused(refusal);
            if (request.SavesPieces) return PlanPieces(request, drawing, catalog);
            var register = drawing.Register;
            var frames = FramesOf(drawing);
            var templates = SteelFrameTemplates.Of(register, frames).Select(entry => entry.Template).ToList();
            var notes = new List<string>();
            var action = request.TemplateAction;

            // What the action does to the templates of the drawing: «before» is the one it changes, «after» the same as it stays.
            SteelFrameTemplate before = null, after = null;
            if (action != SteelFrameTemplateAction.None)
            {
                if (!register.IsReadable) return SteelFrameWritePlan.Refused(register.Error);
                if (register.IsUnreadFrame(request.Template.Id)) return SteelFrameWritePlan.Refused(DrawingTemplatesRegister.UnreadText);
                before = templates.FirstOrDefault(one => SteelFrameTemplates.SameId(one.Id, request.Template.Id));
                if (before == null && action != SteelFrameTemplateAction.Save) return SteelFrameWritePlan.Refused(SteelFrameDoorTexts.TemplateGone);
                if (action != SteelFrameTemplateAction.Delete)
                {
                    if (SteelFrameTemplates.NameRefusal(request.Template.Name, request.Template.Id, templates) is string badName) return SteelFrameWritePlan.Refused(badName);
                    after = new SteelFrameTemplate((before?.Id ?? request.Template.Id).Trim(), request.Template.Name.Trim(), action == SteelFrameTemplateAction.Rename ? before.Content : request.Template.Content);
                    templates.Add(after);
                }

                templates.Remove(before);
            }

            // The frame of the page.
            var isOfDrawing = request.Frame != null && !request.IsNew;
            SteelFrame own = null;
            string ownJson = null;
            string carried = null; // the template it has in the drawing now
            if (request.Frame != null)
            {
                var name = newName;
                RackProject project = null;
                if (isOfDrawing)
                {
                    if (Check(request.RackId, drawing, out var current, out project) is string reason) return SteelFrameWritePlan.Refused(reason);
                    carried = project.SteelFrame.TemplateId;
                    name = string.IsNullOrWhiteSpace(request.Frame.Name) ? current : request.Frame.Name.Trim();
                }

                own = request.Frame with { Name = name };
                if (action == SteelFrameTemplateAction.Save) own = SteelFrameTemplates.Follow(own, after);
                else if (action == SteelFrameTemplateAction.Delete && SteelFrameTemplates.SameId(own.TemplateId, before.Id)) own = SteelFrameTemplates.LetGo(own);
                else own = Linked(own, templates, register.IsReadable && !register.IsUnreadFrame(own.TemplateId), notes);
                ownJson = SteelFrameDesign.JsonOf(own, project);
            }

            // Every frame that is redrawn: the one of the page, and the others that follow the template of the action.
            var racks = new List<SteelFrameRackWrite>();
            var looked = new List<string>(); // the ones whose span or height gives them something to look at that the frame of the page does not have
            var known = action == SteelFrameTemplateAction.Save && own != null ? SteelFrameRules.NoticesOf(own, catalog) : Array.Empty<string>();
            if (isOfDrawing) racks.Add(new SteelFrameRackWrite(request.RackId.Trim(), own, ownJson, ViewsOf(request.RackId, drawing)));
            foreach (var one in frames.Where(one => before != null && SteelFrameTemplates.SameId(one.Frame?.TemplateId, before.Id) && !(isOfDrawing && SteelFrameTemplates.SameId(one.RackId, request.RackId))))
            {
                if (Check(one.RackId, drawing, out var name, out var project) is string reason) return SteelFrameWritePlan.Refused(reason);
                var frame = project.SteelFrame with { Name = name };
                if (action == SteelFrameTemplateAction.Delete) frame = SteelFrameTemplates.LetGo(frame);
                else if (action == SteelFrameTemplateAction.Rename) frame = frame with { TemplateName = after.Name };
                else
                {
                    frame = SteelFrameTemplates.Follow(frame, after);
                    if (SteelFrameRules.ErrorsOf(frame, catalog).FirstOrDefault() is string error) return SteelFrameWritePlan.Refused(SteelFrameDoorTexts.CannotTake(name, frame, error));
                    if (SteelFrameRules.NoticesOf(frame, catalog).Except(known).Any()) looked.Add(name);
                }

                racks.Add(new SteelFrameRackWrite(one.RackId, frame, SteelFrameDesign.JsonOf(frame, project), ViewsOf(one.RackId, drawing), action == SteelFrameTemplateAction.Save));
            }

            if (before != null && frames.Where(one => one.Frame == null).Select(one => one.Name).ToArray() is { Length: > 0 } unread) notes.Add(SteelFrameDoorTexts.Unread(unread));

            if (looked.Count > 0) notes.Add(SteelFrameDoorTexts.LookAt(looked));
            if (own != null && request.IsNew && request.ByTwoPoints && SteelFrameRules.SpanNoticesOf(own, catalog) is { Count: > 0 } notices) notes.Add("Con ese claro hay avisos. " + string.Join(" ", notices));
            // The register gets what changed, and a template the drawing had only in a frame: the one written brings it, or was the last one to carry it.
            bool IsOnlyInFrames(string id) => templates.Any(one => SteelFrameTemplates.SameId(one.Id, id)) && !register.Frames.Any(one => SteelFrameTemplates.SameId(one.Id, id));
            var changes = action != SteelFrameTemplateAction.None || IsOnlyInFrames(own?.TemplateId) || IsOnlyInFrames(request.Frame?.TemplateId) || IsOnlyInFrames(carried);
            return new SteelFrameWritePlan(true, null)
            {
                Frame = own,
                DesignJson = ownJson,
                Insert = own == null ? Array.Empty<SteelColumnViewKind>() : ViewsOf(request),
                Racks = racks,
                RegisterJson = register.IsReadable && changes ? register.WithFrames(templates) : null,
                Notes = notes,
            };
        }

        // The templates of the pieces go through the plans of their own pages, one after the other on the same register. The other frames that use them keep their copy (D-73), and it is said.
        private static SteelFrameWritePlan PlanPieces(SteelFrameWriteRequest request, SteelFrameDrawing drawing, StructuralSectionCatalog catalog)
        {
            var register = drawing.Register;
            SteelColumnWritePlan columns = null;
            SteelBeamWritePlan beams = null;
            if (request.ColumnTemplate is { } made && SteelFrameRules.ErrorOf(made.Content, catalog) is string ofColumn) return SteelFrameWritePlan.Refused("La plantilla de columna «" + made.Name + "» tiene errores: " + ofColumn);
            if (request.BeamTemplate is { } other && SteelFrameRules.ErrorOf(other.Content, catalog) is string ofBeam) return SteelFrameWritePlan.Refused("La plantilla de viga «" + other.Name + "» tiene errores: " + ofBeam);
            if (request.ColumnTemplate is { } column)
            {
                columns = SteelColumnDoorRules.PlanWrite(new SteelColumnWriteRequest(request.RequestId, request.Session, null, null, Array.Empty<SteelColumnViewKind>()) { TemplateAction = SteelColumnTemplateAction.Save, Template = column },
                    null, new SteelColumnDrawing(drawing.Views, register), catalog);
                if (!columns.CanWrite) return SteelFrameWritePlan.Refused(columns.Reason);
                if (columns.RegisterJson != null) register = DrawingTemplatesRegister.Parse(columns.RegisterJson);
            }

            if (request.BeamTemplate is { } beam)
            {
                beams = SteelBeamDoorRules.PlanWrite(new SteelBeamWriteRequest(request.RequestId, request.Session, null, null, Array.Empty<SteelBeamViewKind>()) { TemplateAction = SteelBeamTemplateAction.Save, Template = beam },
                    null, new SteelBeamDrawing(drawing.Views, register), catalog);
                if (!beams.CanWrite) return SteelFrameWritePlan.Refused(beams.Reason);
            }

            var notes = (columns?.Notes ?? Array.Empty<string>()).Concat(beams?.Notes ?? Array.Empty<string>()).ToList();
            var others = FramesOf(drawing).Where(one => one.Frame != null && !SteelFrameTemplates.SameId(one.RackId, request.RackId) && UsesOf(one.Frame, request.ColumnTemplate?.Id, request.BeamTemplate?.Id)).Select(one => one.Name).ToArray();
            if (others.Length > 0) notes.Add(SteelFrameDoorTexts.UsedBy(others));
            return new SteelFrameWritePlan(true, null) { Columns = columns, Beams = beams, Notes = notes };
        }

        /// <summary>That frame has a column of that template, or its beam is of that one.</summary>
        public static bool UsesOf(SteelFrame frame, string columnId, string beamId) =>
            SteelFrameTemplates.SameId(frame.Content.Left.ColumnTemplateId, columnId) || SteelFrameTemplates.SameId(frame.Content.Right.ColumnTemplateId, columnId) || SteelFrameTemplates.SameId(frame.Content.BeamTemplateId, beamId);

        // The frame of the page keeps the template it says while it is as the template is, with the name the template has now. One the drawing does not have (of a design of the
        // library) joins the drawing with the frame, unless another one has its name.
        private static SteelFrame Linked(SteelFrame frame, List<SteelFrameTemplate> templates, bool canJoin, List<string> notes)
        {
            if (frame.TemplateId == null) return frame;
            var template = templates.FirstOrDefault(one => SteelFrameTemplates.SameId(one.Id, frame.TemplateId));
            if (template == null)
            {
                if (!canJoin) return frame;
                var carried = SteelFrameTemplates.CarriedBy(frame);
                if (SteelFrameTemplates.NameRefusal(carried.Name, carried.Id, templates) != null)
                {
                    notes.Add("El dibujo ya tiene otra plantilla «" + carried.Name + "»: el marco no sigue ninguna.");
                    return SteelFrameTemplates.LetGo(frame);
                }

                templates.Add(carried);
                return frame;
            }

            if (frame.Content.Equals(template.Content)) return SteelFrameTemplates.Follow(frame, template);
            notes.Add("Ya no sigue a la plantilla «" + template.Name + "»: es distinta.");
            return SteelFrameTemplates.LetGo(frame);
        }

        // ------------------------------------------------------------------ the checks

        private static bool IsOf(RackEmbedDocument view, string rackId) => view != null && SteelFrameTemplates.SameId(view.Id, rackId);

        private static IReadOnlyList<(int Index, SteelColumnViewKind Kind)> ViewsOf(string rackId, SteelFrameDrawing drawing) =>
            drawing.Views.Select((view, index) => (view, index)).Where(one => IsOf(one.view, rackId)).Select(one => (one.index, SteelFrameViewWords.KindOf(one.view.View).Value)).ToArray();

        // Null when the views of that rack are a frame this version opens.
        private static string Check(string rackId, SteelFrameDrawing drawing, out string name, out RackProject project)
        {
            project = null;
            var views = drawing.Views.Where(view => IsOf(view, rackId)).ToList();
            name = (views.FirstOrDefault()?.Name ?? string.Empty).Trim();
            if (views.Count == 0) return SteelFrameDoorTexts.Gone;
            if (!views.All(IsFrame)) return SteelFrameDoorTexts.NotAFrame;
            if (views.Any(view => !string.Equals(view.Design, views[0].Design, StringComparison.Ordinal))) return SteelFrameDoorTexts.Divergent(name);
            if (views.Any(view => SteelFrameViewWords.KindOf(view.View) == null)) return SteelFrameDoorTexts.UnknownView(name);
            try
            {
                project = SteelFrameDesign.Read(views[0].Design);
            }
            catch (InvalidOperationException ex)
            {
                return SteelFrameDoorTexts.NotRead(name, ex.Message);
            }

            if (name.Length == 0) name = (project.SteelFrame.Name ?? string.Empty).Trim();
            return null;
        }
    }
}
