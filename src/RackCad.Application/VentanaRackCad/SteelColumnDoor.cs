using System;
using System.Collections.Generic;
using System.Linq;
using RackCad.Application.Persistence;
using RackCad.Application.StructuralSections;
using RackCad.Application.Systems.SteelBeams;
using RackCad.Application.Systems.SteelColumns;
using RackCad.Application.Workspace;
using RackCad.Domain.Systems.SteelBeams;
using RackCad.Domain.Systems.SteelColumns;

namespace RackCad.Application.VentanaRackCad
{
    /// <summary>What a write of the page «Columna» does with a template of the drawing, besides the column it carries.</summary>
    public enum SteelColumnTemplateAction
    {
        None = 0,

        /// <summary>The template of <see cref="SteelColumnWriteRequest.Template"/> is saved, new or changed, and every column that follows it is redrawn.</summary>
        Save,

        /// <summary>It only changes of name.</summary>
        Rename,

        /// <summary>It is deleted; the columns that followed it stay as they are, following none.</summary>
        Delete,
    }

    /// <summary>
    /// I-88: the page «Columna» asks AutoCAD to write the column it shows, which is immutable: nothing the user does afterwards reaches what is written. With no
    /// <see cref="RackId"/> it is a new one, inserted with the views of <see cref="Insert"/>; with it, every view of that column is redrawn in its place and the ones of
    /// <see cref="Insert"/> are added to it. A write of a template carries no <see cref="Column"/> when the page has none of the drawing. All of it is one operation.
    /// </summary>
    public sealed record SteelColumnWriteRequest(long RequestId, SessionId Session, SteelColumn Column, string RackId, IReadOnlyList<SteelColumnViewKind> Insert)
    {
        public bool IsNew => string.IsNullOrWhiteSpace(RackId);

        public bool Inserts => Insert != null && Insert.Count > 0;

        public SteelColumnTemplateAction TemplateAction { get; init; }

        /// <summary>The template of the action, as it is to be; of a deleted one only its id counts.</summary>
        public SteelColumnTemplate Template { get; init; }
    }

    /// <summary>
    /// What AutoCAD answered to the write of that number. <see cref="Written"/>: the drawing has what was sent, and <see cref="Column"/> is the column of the page as it is there, with
    /// its name; null when the write carried none. <see cref="Templates"/> are the ones of the drawing now; null when they were not read.
    /// </summary>
    public sealed record SteelColumnWritten(long RequestId, bool Written, bool Failed, string Message, string RackId = null, SteelColumn Column = null, IReadOnlyList<SteelColumnTemplateEntry> Templates = null)
    {
        /// <summary>The templates of beams of the drawing, read with <see cref="Templates"/>.</summary>
        public IReadOnlyList<SteelBeamTemplate> Beams { get; init; }
    }

    /// <summary>What RACKCOLUMNAABRIR read: the column of the request, when it names one (whether it opens in the page and, if not, why), and the templates of the drawing.</summary>
    public sealed record SteelColumnRead(long RequestId, string RackId, bool Opens, string Name, SteelColumn Column, string Reason, IReadOnlyList<SteelColumnTemplateEntry> Templates)
    {
        /// <summary>The templates of beams of the drawing, for the beams that arrive; null when they were not read.</summary>
        public IReadOnlyList<SteelBeamTemplate> Beams { get; init; }

        public static SteelColumnRead Refused(long requestId, string rackId, string name, string reason) => new SteelColumnRead(requestId, rackId, false, name, null, reason, null);
    }

    /// <summary>I-88: the door of the page «Columna», with the rules of the other doors of the window (<see cref="IRackCadMezzanineDoorPort"/>).</summary>
    public interface IRackCadSteelColumnDoorPort : IRackCadRackDoorPort
    {
        /// <summary>RACKCOLUMNAABRIR: reads a column, or only the templates of the drawing when the request names no rack.</summary>
        RackCadClassicResult RequestSteelColumn(RackDoorRequest request);

        /// <summary>RACKCOLUMNAINSERTAR, when it inserts views, or RACKCOLUMNAAPLICAR.</summary>
        RackCadClassicResult RequestSteelColumnWrite(SteelColumnWriteRequest request);

        event Action<SteelColumnRead> SteelColumnRead;

        event Action<SteelColumnWritten> SteelColumnWritten;
    }

    /// <summary>The views of the columns of a drawing, each with its envelope, in the order of its blocks, and the register of its templates.</summary>
    public sealed record SteelColumnDrawing(IReadOnlyList<RackEmbedDocument> Views, DrawingTemplatesRegister Register);

    /// <summary>
    /// A column of the drawing that is written: its data, and its views by their place in <see cref="SteelColumnDrawing.Views"/>. Its lines are drawn again only when they may be others
    /// (<see cref="Redraws"/>): a template that is renamed or deleted only changes what its columns say, also of one whose section the catalog does not have.
    /// </summary>
    public sealed record SteelColumnRackWrite(string RackId, SteelColumn Column, string DesignJson, IReadOnlyList<(int Index, SteelColumnViewKind Kind)> Views, bool Redraws = true);

    /// <summary>
    /// What a write does to the drawing: whether it can and, if not, why; the column of the page with its name and its design, the views that are added, every column that is redrawn
    /// in its place (the one of the page among them) and the text of the register, or null when it does not change.
    /// </summary>
    public sealed record SteelColumnWritePlan(bool CanWrite, string Reason)
    {
        public static SteelColumnWritePlan Refused(string reason) => new SteelColumnWritePlan(false, reason);

        public SteelColumn Column { get; init; }

        public string DesignJson { get; init; }

        public IReadOnlyList<SteelColumnViewKind> Insert { get; init; } = Array.Empty<SteelColumnViewKind>();

        public IReadOnlyList<SteelColumnRackWrite> Racks { get; init; } = Array.Empty<SteelColumnRackWrite>();

        public string RegisterJson { get; init; }

        /// <summary>What the write has to say besides what it did: a template left behind, columns that could not be read.</summary>
        public IReadOnlyList<string> Notes { get; init; } = Array.Empty<string>();
    }

    /// <summary>I-88: the pure rules of the door of the page «Columna»; the commands and the page only call them. Its words are in <see cref="SteelColumnDoorTexts"/>.</summary>
    public static class SteelColumnDoorRules
    {
        /// <summary>The command that opens the page.</summary>
        public const string OpenCommand = "RACKCOLUMNA";

        /// <summary>The read; it only reads (no undo marker, no history), and RACKCOLUMNA and RACKEDITAR run it inside themselves.</summary>
        public const string ReadCommand = "RACKCOLUMNAABRIR";

        /// <summary>The insertion of views, of a new column or of the one that is opened; one «U» undoes it.</summary>
        public const string InsertCommand = "RACKCOLUMNAINSERTAR";

        /// <summary>«Actualizar», and the writes of a template: each redraws every column it changes; one «U» undoes it.</summary>
        public const string UpdateCommand = "RACKCOLUMNAAPLICAR";

        /// <summary>The views of the request, each once, in their order.</summary>
        public static IReadOnlyList<SteelColumnViewKind> ViewsOf(SteelColumnWriteRequest request) => (request.Insert ?? Array.Empty<SteelColumnViewKind>()).Distinct().OrderBy(kind => kind).ToArray();

        /// <summary>Why the request cannot be written, whatever the drawing has; null when it can.</summary>
        public static string RefusalOf(SteelColumnWriteRequest request, StructuralSectionCatalog catalog)
        {
            if (request == null || (request.Column == null && request.TemplateAction == SteelColumnTemplateAction.None)) return SteelColumnDoorTexts.NothingToWrite;
            if (request.TemplateAction != SteelColumnTemplateAction.None && string.IsNullOrWhiteSpace(request.Template?.Id)) return SteelColumnDoorTexts.TemplateGone;
            if (request.Column != null && SteelColumnRules.ErrorsOf(request.Column, catalog).FirstOrDefault() is string error) return "La columna tiene errores: " + error;
            return request.Column != null && request.IsNew && ViewsOf(request).Count == 0 ? SteelColumnDoorTexts.NoViews : null;
        }

        // ------------------------------------------------------------------ what the drawing has

        /// <summary>The columns of the drawing, each once, by their first view. One whose data are not read has no <see cref="SteelColumnOfDrawing.Column"/>.</summary>
        public static IReadOnlyList<SteelColumnOfDrawing> ColumnsOf(SteelColumnDrawing drawing) => drawing.Views.Where(IsColumn).GroupBy(view => view.Id.Trim(), StringComparer.OrdinalIgnoreCase)
            .Select(views => SteelColumnTemplates.ColumnOf(views.Key, views.First().Name, views.First().Design)).ToArray();

        public static bool IsColumn(RackEmbedDocument view) =>
            view != null && !string.IsNullOrWhiteSpace(view.Id) && string.Equals(view.Kind, RackEmbedDocument.KindSteelColumn, StringComparison.OrdinalIgnoreCase);

        /// <summary>The templates of beams of the drawing, by name, also the ones only a beam brings.</summary>
        public static IReadOnlyList<SteelBeamTemplate> BeamsOf(SteelColumnDrawing drawing) => SteelBeamDoorRules.TemplatesOf(new SteelBeamDrawing(drawing.Views, drawing.Register)).Select(entry => entry.Template).ToArray();

        public static IReadOnlyList<SteelColumnTemplateEntry> TemplatesOf(SteelColumnDrawing drawing) => SteelColumnTemplates.Of(drawing.Register, ColumnsOf(drawing));

        /// <summary>
        /// The answer of the read: every view of one identity, with words this version knows and the same design, one this version reads. It opens with the name of the rack. With
        /// no rack asked, only the templates.
        /// </summary>
        public static SteelColumnRead AnswerForOpen(long requestId, string rackId, SteelColumnDrawing drawing)
        {
            var (templates, beams) = (TemplatesOf(drawing), BeamsOf(drawing));
            if (string.IsNullOrWhiteSpace(rackId)) return new SteelColumnRead(requestId, null, false, null, null, drawing.Register.Error ?? drawing.Register.Notice, templates) { Beams = beams };
            var reason = Check(rackId, drawing, out var name, out var project);
            return reason != null ? SteelColumnRead.Refused(requestId, rackId, name, reason) with { Templates = templates, Beams = beams }
                : new SteelColumnRead(requestId, rackId, true, name, project.SteelColumn with { Name = name }, null, templates) { Beams = beams };
        }

        // ------------------------------------------------------------------ the plan of a write

        /// <summary>
        /// The plan of a write on the drawing as it is now. <paramref name="newName"/> is the name of a new column. The column of the page takes its place with its unknown fields; one that
        /// follows a template keeps following it only while its content is the one of the template (ADR-0061 §4). A template that is saved goes to the register and to every column that
        /// follows it, or to none: with one that could not take it nothing is written.
        /// </summary>
        public static SteelColumnWritePlan PlanWrite(SteelColumnWriteRequest request, string newName, SteelColumnDrawing drawing, StructuralSectionCatalog catalog)
        {
            if (RefusalOf(request, catalog) is string refusal) return SteelColumnWritePlan.Refused(refusal);
            var register = drawing.Register;
            var columns = ColumnsOf(drawing);
            var templates = SteelColumnTemplates.Of(register, columns).Select(entry => entry.Template).ToList();
            var notes = new List<string>();
            var action = request.TemplateAction;

            // What the action does to the templates of the drawing: «before» is the one it changes, «after» the same as it stays.
            SteelColumnTemplate before = null, after = null;
            if (action != SteelColumnTemplateAction.None)
            {
                if (!register.IsReadable) return SteelColumnWritePlan.Refused(register.Error);
                if (register.IsUnreadColumn(request.Template.Id)) return SteelColumnWritePlan.Refused(DrawingTemplatesRegister.UnreadText);
                before = templates.FirstOrDefault(one => SteelColumnTemplates.SameId(one.Id, request.Template.Id));
                if (before == null && action != SteelColumnTemplateAction.Save) return SteelColumnWritePlan.Refused(SteelColumnDoorTexts.TemplateGone);
                if (action != SteelColumnTemplateAction.Delete)
                {
                    if (SteelColumnTemplates.NameRefusal(request.Template.Name, request.Template.Id, templates) is string badName) return SteelColumnWritePlan.Refused(badName);
                    after = new SteelColumnTemplate((before?.Id ?? request.Template.Id).Trim(), request.Template.Name.Trim(), action == SteelColumnTemplateAction.Rename ? before.Content : request.Template.Content);
                    templates.Add(after);
                }

                templates.Remove(before);
            }

            // The column of the page.
            var isOfDrawing = request.Column != null && !request.IsNew;
            SteelColumn own = null;
            string ownJson = null;
            string carried = null; // the template it has in the drawing now
            if (request.Column != null)
            {
                var name = newName;
                RackProject project = null;
                if (isOfDrawing)
                {
                    if (Check(request.RackId, drawing, out var current, out project) is string reason) return SteelColumnWritePlan.Refused(reason);
                    carried = project.SteelColumn.TemplateId;
                    name = string.IsNullOrWhiteSpace(request.Column.Name) ? current : request.Column.Name.Trim();
                }

                own = request.Column with { Name = name };
                if (action == SteelColumnTemplateAction.Save) own = SteelColumnTemplates.Follow(own, after);
                else if (action == SteelColumnTemplateAction.Delete && SteelColumnTemplates.SameId(own.TemplateId, before.Id)) own = SteelColumnTemplates.LetGo(own);
                else own = Linked(own, templates, register.IsReadable && !register.IsUnreadColumn(own.TemplateId), notes);
                ownJson = SteelColumnDesign.JsonOf(own, project);
            }

            // Every column that is redrawn: the one of the page, and the others that follow the template of the action.
            var racks = new List<SteelColumnRackWrite>();
            var looked = new List<string>(); // the ones whose height gives them something to look at
            if (isOfDrawing) racks.Add(new SteelColumnRackWrite(request.RackId.Trim(), own, ownJson, ViewsOf(request.RackId, drawing)));
            foreach (var one in columns.Where(one => before != null && SteelColumnTemplates.SameId(one.Column?.TemplateId, before.Id) && !(isOfDrawing && SteelColumnTemplates.SameId(one.RackId, request.RackId))))
            {
                if (Check(one.RackId, drawing, out var name, out var project) is string reason) return SteelColumnWritePlan.Refused(reason);
                var column = project.SteelColumn with { Name = name };
                if (action == SteelColumnTemplateAction.Delete) column = SteelColumnTemplates.LetGo(column);
                else if (action == SteelColumnTemplateAction.Rename) column = column with { TemplateName = after.Name };
                else
                {
                    column = SteelColumnTemplates.Follow(column, after);
                    if (SteelColumnRules.ErrorsOf(column, catalog).FirstOrDefault() is string error) return SteelColumnWritePlan.Refused(SteelColumnDoorTexts.CannotTake(name, column.Height, error));
                    if (SteelColumnRules.HeightNoticesOf(column, catalog).Count > 0) looked.Add(name);
                }

                racks.Add(new SteelColumnRackWrite(one.RackId, column, SteelColumnDesign.JsonOf(column, project), ViewsOf(one.RackId, drawing), action == SteelColumnTemplateAction.Save));
            }

            if (before != null && columns.Where(one => one.Column == null).Select(one => one.Name).ToArray() is { Length: > 0 } unread) notes.Add(SteelColumnDoorTexts.Unread(unread));

            if (looked.Count > 0) notes.Add(SteelColumnDoorTexts.LookAt(looked));
            // The register gets what changed, and a template the drawing had only in a column: the one written brings it, or was the last one to carry it.
            bool IsOnlyInColumns(string id) => templates.Any(one => SteelColumnTemplates.SameId(one.Id, id)) && !register.Columns.Any(one => SteelColumnTemplates.SameId(one.Id, id));
            var changes = action != SteelColumnTemplateAction.None || IsOnlyInColumns(own?.TemplateId) || IsOnlyInColumns(request.Column?.TemplateId) || IsOnlyInColumns(carried);
            return new SteelColumnWritePlan(true, null)
            {
                Column = own,
                DesignJson = ownJson,
                Insert = own == null ? Array.Empty<SteelColumnViewKind>() : ViewsOf(request),
                Racks = racks,
                RegisterJson = register.IsReadable && changes ? register.WithColumns(templates) : null,
                Notes = notes,
            };
        }

        // The column of the page keeps the template it says while it is as the template is, with the name the template has now. One the drawing does not have (of a design of the
        // library) joins the drawing with the column, unless another one has its name.
        private static SteelColumn Linked(SteelColumn column, List<SteelColumnTemplate> templates, bool canJoin, List<string> notes)
        {
            if (column.TemplateId == null) return column;
            var template = templates.FirstOrDefault(one => SteelColumnTemplates.SameId(one.Id, column.TemplateId));
            if (template == null)
            {
                if (!canJoin) return column;
                var carried = SteelColumnTemplates.CarriedBy(column);
                if (SteelColumnTemplates.NameRefusal(carried.Name, carried.Id, templates) != null)
                {
                    notes.Add("El dibujo ya tiene otra plantilla «" + carried.Name + "»: la columna no sigue ninguna.");
                    return SteelColumnTemplates.LetGo(column);
                }

                templates.Add(carried);
                return column;
            }

            if (column.Content.Equals(template.Content)) return SteelColumnTemplates.Follow(column, template);
            notes.Add("Ya no sigue a la plantilla «" + template.Name + "»: es distinta.");
            return SteelColumnTemplates.LetGo(column);
        }

        // ------------------------------------------------------------------ the checks

        private static bool IsOf(RackEmbedDocument view, string rackId) => view != null && SteelColumnTemplates.SameId(view.Id, rackId);

        private static IReadOnlyList<(int Index, SteelColumnViewKind Kind)> ViewsOf(string rackId, SteelColumnDrawing drawing) =>
            drawing.Views.Select((view, index) => (view, index)).Where(one => IsOf(one.view, rackId)).Select(one => (one.index, SteelColumnViewWords.KindOf(one.view.View).Value)).ToArray();

        // Null when the views of that rack are a column this version opens.
        private static string Check(string rackId, SteelColumnDrawing drawing, out string name, out RackProject project)
        {
            project = null;
            var views = drawing.Views.Where(view => IsOf(view, rackId)).ToList();
            name = (views.FirstOrDefault()?.Name ?? string.Empty).Trim();
            if (views.Count == 0) return SteelColumnDoorTexts.Gone;
            if (!views.All(IsColumn)) return SteelColumnDoorTexts.NotAColumn;
            if (views.Any(view => !string.Equals(view.Design, views[0].Design, StringComparison.Ordinal))) return SteelColumnDoorTexts.Divergent(name);
            if (views.Any(view => SteelColumnViewWords.KindOf(view.View) == null)) return SteelColumnDoorTexts.UnknownView(name);
            try
            {
                project = SteelColumnDesign.Read(views[0].Design);
            }
            catch (InvalidOperationException ex)
            {
                return SteelColumnDoorTexts.NotRead(name, ex.Message);
            }

            if (name.Length == 0) name = (project.SteelColumn.Name ?? string.Empty).Trim();
            return null;
        }
    }
}
