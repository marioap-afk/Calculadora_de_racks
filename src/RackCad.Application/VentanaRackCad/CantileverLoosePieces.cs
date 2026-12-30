using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using RackCad.Application.Systems.Cantilever;
using RackCad.Domain.Systems.Cantilever;

namespace RackCad.Application.VentanaRackCad
{
    /// <summary>The views of ONE component of a Cantilever line drawn alone, with its designation; or why it cannot be drawn.</summary>
    public sealed record CantileverLoosePiece(IReadOnlyList<CantileverViewPlan> Views, string Designation, string Error);

    /// <summary>
    /// I-95 (G4, CT5-08): the loose piece of a component of the draft, with the views the configurators of the classic editor insert: the column
    /// with its base (three views, at the height asked), an arm against that column (the lateral, and the others that say something else), and the
    /// first separator and the first brace of the line, whose cut the line derives. It writes nothing in the draft.
    /// </summary>
    public static class CantileverLoosePieces
    {
        /// <summary>The column an arm is mounted on, and the height of a column when the line gives none: the ones of the classic configurators.</summary>
        public const double DefaultColumnHeight = 96.0;

        /// <param name="component">One of the components of <see cref="CantileverDraftEditor"/>.</param>
        /// <param name="columnHeight">The height of the column to draw.</param>
        /// <param name="cell">The cell whose arm is drawn; null for the default arm.</param>
        public static CantileverLoosePiece Build(CantileverDraftEditor draft, string component, double columnHeight, CantileverLineCell? cell = null)
        {
            if (draft == null) throw new ArgumentNullException(nameof(draft));
            switch (component)
            {
                case CantileverDraftEditor.ComponentColumn: return Column(draft, columnHeight);
                case CantileverDraftEditor.ComponentArm: return Arm(draft, cell);
                case CantileverDraftEditor.ComponentSeparator: return Separator(draft);
                case CantileverDraftEditor.ComponentBrace: return Brace(draft);
                default: throw new ArgumentOutOfRangeException(nameof(component));
            }
        }

        private static CantileverLoosePiece Column(CantileverDraftEditor draft, double height)
        {
            var template = draft.Design.StationTopology?.ColumnBaseTemplate;
            if (template == null || string.IsNullOrWhiteSpace(template.ColumnSectionId)) return Refused("Elige primero la sección de la columna.");
            if (!double.IsFinite(height) || height <= 0.0) return Refused("La altura de la columna debe ser mayor que cero.");
            var assembly = ColumnBase(draft, template, height);
            if (assembly.IsBlocked) return Refused(Reason(assembly.Diagnostics));
            return Piece(new[] { CantileverViewKind.Frontal, CantileverViewKind.Lateral, CantileverViewKind.Planta }
                .Select(view => CantileverViewPlanBuilder.BuildColumnBase(assembly, view, draft.GeometryFactory)), template.ColumnSectionId);
        }

        private static CantileverLoosePiece Arm(CantileverDraftEditor draft, CantileverLineCell? cell)
        {
            var template = draft.Design.StationTopology?.ColumnBaseTemplate;
            if (template == null || string.IsNullOrWhiteSpace(template.ColumnSectionId)) return Refused("El brazo se monta en la columna: elige primero la sección de la columna.");
            var column = ColumnBase(draft, template, DefaultColumnHeight);
            if (column.IsBlocked) return Refused("La columna del brazo no se resuelve: " + Reason(column.Diagnostics));

            var arm = (cell.HasValue ? draft.Matrix.Effective(cell.Value) : null) ?? draft.Design.DefaultArmTemplate ?? new CantileverArmTemplateDesign();
            var plate = arm.MountingPlate ?? new CantileverArmMountingPlateTemplateDesign();
            var assembly = new CantileverArmResolver(draft.Catalogue, draft.GeometryFactory, CantileverCataloguePolicies.Arm(draft.Catalogue)).Resolve(new CantileverArmDesign
            {
                Side = CantileverArmSide.PositiveY,
                Body = arm.Body?.DeepCopy() ?? new CantileverArmBodyDesign(),
                MountingPlate = new CantileverArmMountingPlateDesign
                {
                    Thickness = plate.Thickness,
                    VerticalPunchCount = plate.VerticalPunchCount,
                    VerticalEndOffset = plate.VerticalEndOffset,
                    LowerColumnPunchIndex = 0,
                },
                EndPlate = arm.EndPlate?.DeepCopy() ?? new CantileverArmEndPlateDesign(),
            }, column, "PIEZA");
            if (assembly.IsBlocked) return Refused(Reason(assembly.Diagnostics));

            // The lateral is where an arm reads; another view only when it is not the same drawing.
            var views = new List<CantileverViewPlan>();
            foreach (var view in new[] { CantileverViewKind.Lateral, CantileverViewKind.Frontal, CantileverViewKind.Planta })
            {
                var plan = CantileverViewPlanBuilder.BuildArm(assembly, view, draft.GeometryFactory);
                if (!plan.IsEmpty && views.All(v => v.Signature() != plan.Signature())) views.Add(plan);
            }

            return Piece(views, arm.Body?.SectionId);
        }

        private static CantileverLoosePiece Separator(CantileverDraftEditor draft)
        {
            var separator = draft.IsResolved ? draft.Computation.Line.Separators.FirstOrDefault() : null;
            if (separator == null) return Refused("El corte del separador sale de los agujeros de dos columnas: la línea tiene que resolverse, con dos estaciones o más.");
            return Piece(new[] { CantileverViewKind.Frontal, CantileverViewKind.Planta }
                .Select(view => CantileverViewPlanBuilder.BuildSeparator(separator, view, draft.GeometryFactory)), draft.Design.Bracing?.SeparatorSectionId);
        }

        // One view, the plane of the brace: the two diagonals of a panel share it (ADR-0027, D6).
        private static CantileverLoosePiece Brace(CantileverDraftEditor draft)
        {
            var brace = draft.IsResolved ? draft.Computation.Line.Braces.FirstOrDefault() : null;
            if (brace == null) return Refused("El corte del tensor sale de los agujeros de sus separadores: la línea tiene que resolverse, con un panel arriostrado.");
            var bracing = draft.Design.Bracing;
            var piece = Piece(new[] { CantileverViewPlanBuilder.BuildBrace(brace, CantileverViewKind.Frontal, draft.GeometryFactory) }, bracing?.BraceSectionId);
            return (bracing?.BraceKind ?? CantileverBraceBodyKind.ColdRolledRound) == CantileverBraceBodyKind.ColdRolledRound
                ? piece with { Designation = "CR_" + (bracing?.ColdRolled?.Diameter ?? 0.0).ToString("0.###", CultureInfo.InvariantCulture) }
                : piece;
        }

        private static CantileverColumnBaseAssembly ColumnBase(CantileverDraftEditor draft, CantileverStationColumnBaseTemplateDesign template, double height)
            => new CantileverColumnBaseResolver(draft.Catalogue, draft.GeometryFactory, CantileverCataloguePolicies.ColumnBase(draft.Catalogue))
                .Resolve(template.ToColumnBaseDesign(height));

        private static CantileverLoosePiece Piece(IEnumerable<CantileverViewPlan> plans, string sectionId)
        {
            var views = plans.Where(plan => !plan.IsEmpty).ToList();
            return views.Count == 0 ? Refused("La pieza no dibuja nada en ninguna vista.")
                : new CantileverLoosePiece(views, CantileverColumnBaseEditorState.Designation(sectionId), null);
        }

        private static string Reason(IEnumerable<CantileverDiagnostic> diagnostics)
            => diagnostics.FirstOrDefault(d => d.IsBlocking)?.Message ?? "la pieza no se resuelve.";

        private static CantileverLoosePiece Refused(string error) => new CantileverLoosePiece(Array.Empty<CantileverViewPlan>(), null, error);
    }
}
