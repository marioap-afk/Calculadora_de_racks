using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using Autodesk.AutoCAD.ApplicationServices;
using Autodesk.AutoCAD.DatabaseServices;
using Autodesk.AutoCAD.EditorInput;
using Autodesk.AutoCAD.Geometry;
using RackCad.Application.Diagnostics;
using RackCad.Application.Renaming;
using AcApplication = Autodesk.AutoCAD.ApplicationServices.Application;

namespace RackCad.Plugin.Renaming
{
    /// <summary>
    /// «Localizar en el dibujo» of RACKRENOMBRAR (H200): shows one rack of the table where the user picked it, while the window is closed. It writes
    /// nothing in the drawing — no name, no selection, no data — and opens nothing for writing: it reads the picked references again, as they are now,
    /// moves the view of the active viewport and lights the rack up until the user goes back to the table. Nothing of the batch is touched.
    /// </summary>
    internal static class RackRenameLocator
    {
        // The rack and a little around it.
        private const double ViewMargin = 1.25;

        /// <summary>Shows that rack and waits for the user. Null when it was shown; otherwise why not, for the table.</summary>
        /// <param name="ucs">The UCS the racks of the table were picked in: the drawing reads the references as it does for the table.</param>
        internal static string Locate(Document document, RackRenameSelection selection, string rackId, string rackName, Matrix3d ucs)
        {
            if (document == null) throw new ArgumentNullException(nameof(document));
            if (selection == null) throw new ArgumentNullException(nameof(selection));
            if (rackId == null) throw new ArgumentNullException(nameof(rackId));

            var active = AcApplication.DocumentManager.MdiActiveDocument;
            if (active == null || active.UnmanagedObject != document.UnmanagedObject) return "El dibujo de la tabla ya no es el activo: vuelve a él para localizar el rack.";
            var database = document.Database;
            if (!database.TileMode && Convert.ToInt32(AcApplication.GetSystemVariable("CVPORT"), CultureInfo.InvariantCulture) == 1)
                return "Estás en el espacio papel de una presentación y los racks están en el modelo. Entra en una ventana gráfica o cambia a Modelo y vuelve a localizarlo.";

            var editor = document.Editor;
            var (views, shown, extents, locked) = Read(document, editor, selection, rackId, ucs);
            if (locked) return "La ventana gráfica activa tiene la vista bloqueada: entra en otra, o desbloquéala, y vuelve a localizar el rack.";
            if (views == 0) return "Lo que elegiste de este rack ya no lo dibuja: vuelve a seleccionar los racks.";
            if (extents == null) return "Las vistas que elegiste de este rack no tienen una extensión que enseñar en el dibujo.";

            try
            {
                ZoomTo(editor, extents.Value);
            }
            catch (System.Exception ex)
            {
                RackLog.Exception("RACKRENOMBRAR, localizar", ex);
                return "AutoCAD no dejó mover la vista hasta el rack. El detalle está en el registro de RackCad.";
            }

            Light(document, shown, on: true);
            try
            {
                var name = string.IsNullOrWhiteSpace(rackName) ? "El rack" : "«" + rackName + "»";
                var where = shown.Count == 1
                    ? " está en el centro de la vista"
                    : ": la vista se centra en la primera de sus " + shown.Count.ToString(CultureInfo.InvariantCulture) + " vistas elegidas, y todas están resaltadas";
                editor.GetString(new PromptStringOptions("\nRackCad: " + name + where + ". Pulsa Enter para volver a la tabla: ")
                {
                    AllowSpaces = false,
                });
            }
            finally
            {
                Light(document, shown, on: false);
            }

            return null;
        }

        // The references picked of that rack that still draw it, read again now; the view goes to the first one that has extents. Locked: the
        // floating viewport the view would move has its view locked.
        private static (int Views, IReadOnlyList<ObjectId> Shown, Extents3d? Extents, bool Locked) Read(
            Document document, Editor editor, RackRenameSelection selection, string rackId, Matrix3d ucs)
            => InDocumentTransaction.Run(document, transaction =>
            {
                var database = document.Database;
                if (!database.TileMode && !editor.CurrentViewportObjectId.IsNull
                    && transaction.GetObject(editor.CurrentViewportObjectId, OpenMode.ForRead) is Viewport { Locked: true })
                    return (0, (IReadOnlyList<ObjectId>)Array.Empty<ObjectId>(), (Extents3d?)null, true);
                var drawing = new RackRenameDrawing(document, transaction, selection.ReferenceKeys, ucs);
                var views = drawing.Picked
                    .Where(picked => picked.Kind == RackRenamePickedKind.Rack && string.Equals(picked.RackId, rackId, StringComparison.OrdinalIgnoreCase))
                    .ToList();
                var shown = new List<ObjectId>();
                Extents3d? extents = null;
                foreach (var view in views)
                {
                    if (!database.TryGetObjectId(new Handle(long.Parse(view.ReferenceKey, NumberStyles.HexNumber, CultureInfo.InvariantCulture)), out var id) || id.IsErased) continue;
                    if (!(transaction.GetObject(id, OpenMode.ForRead) is BlockReference reference)) continue;
                    var bounds = reference.Bounds;
                    if (!bounds.HasValue) continue;
                    shown.Add(id);
                    extents ??= bounds.Value;
                }

                return (views.Count, (IReadOnlyList<ObjectId>)shown, extents, false);
            });

        // No transaction is open here: a view written inside one that ends without Commit goes back (I-64, D-08).
        private static void ZoomTo(Editor editor, Extents3d extents)
        {
            using (var view = editor.GetCurrentView())
            {
                var toView = ToViewPlane(view);
                var low = new Point2d(double.MaxValue, double.MaxValue);
                var high = new Point2d(double.MinValue, double.MinValue);
                foreach (var corner in CornersOf(extents))
                {
                    var local = corner.TransformBy(toView);
                    low = new Point2d(Math.Min(low.X, local.X), Math.Min(low.Y, local.Y));
                    high = new Point2d(Math.Max(high.X, local.X), Math.Max(high.Y, local.Y));
                }

                var width = Math.Max((high.X - low.X) * ViewMargin, 1.0);
                var height = Math.Max((high.Y - low.Y) * ViewMargin, 1.0);
                var aspect = view.Height > 0.0 ? view.Width / view.Height : 1.0; // the whole rack inside the view as it is shaped
                if (width / height > aspect) height = width / aspect;
                else width = height * aspect;

                view.CenterPoint = new Point2d((low.X + high.X) / 2.0, (low.Y + high.Y) / 2.0);
                view.Width = width;
                view.Height = height;
                editor.SetCurrentView(view);
            }
        }

        // Only the screen: a highlight is not in the drawing nor in its Undo. If it fails, the view already says where the rack is.
        private static void Light(Document document, IReadOnlyList<ObjectId> ids, bool on)
        {
            try
            {
                InDocumentTransaction.Run(document, transaction =>
                {
                    foreach (var id in ids.Where(id => !id.IsErased))
                    {
                        var entity = (Entity)transaction.GetObject(id, OpenMode.ForRead);
                        if (on) entity.Highlight();
                        else entity.Unhighlight();
                    }
                });
            }
            catch (System.Exception ex)
            {
                RackLog.Exception("RACKRENOMBRAR, resaltar", ex);
            }
        }

        private static Matrix3d ToViewPlane(ViewTableRecord view)
        {
            var world = Matrix3d.PlaneToWorld(view.ViewDirection);
            world = Matrix3d.Displacement(view.Target - Point3d.Origin) * world;
            world = Matrix3d.Rotation(-view.ViewTwist, view.ViewDirection, view.Target) * world;
            return world.Inverse();
        }

        private static IEnumerable<Point3d> CornersOf(Extents3d extents)
        {
            var a = extents.MinPoint;
            var b = extents.MaxPoint;
            foreach (var z in new[] { a.Z, b.Z })
            {
                yield return new Point3d(a.X, a.Y, z);
                yield return new Point3d(b.X, a.Y, z);
                yield return new Point3d(a.X, b.Y, z);
                yield return new Point3d(b.X, b.Y, z);
            }
        }
    }
}
