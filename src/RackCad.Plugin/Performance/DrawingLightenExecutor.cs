using System;
using System.Collections.Generic;
using System.Globalization;
using Autodesk.AutoCAD.ApplicationServices;
using Autodesk.AutoCAD.DatabaseServices;
using RackCad.Application.Diagnostics;
using RackCad.Application.Performance;

namespace RackCad.Plugin.Performance
{
    /// <summary>
    /// «Aligerar» writes (I-82): ONE transaction inside the command, so one «U» undoes it. Before erasing anything the drawing is analysed again
    /// inside that transaction and the choice is checked against it (<see cref="DrawingLightenRules.RefusalOf"/>): all or nothing. Only block
    /// definitions are erased — never an entity of a space, a layer, a style, a RegApp or a dictionary — and the drawing is not saved.
    /// </summary>
    internal static class DrawingLightenExecutor
    {
        internal static DrawingLightenOutcome Apply(Document document, IReadOnlyList<DrawingLightenChoice> choices)
        {
            if (document == null) throw new ArgumentNullException(nameof(document));
            if (choices == null || choices.Count == 0)
                return new DrawingLightenOutcome(DrawingLightenOutcomeKind.Cancelled, DrawingLightenRules.NothingChosenText, Array.Empty<string>(), null, null);

            var database = document.Database;
            var erased = new List<string>();
            DrawingPerformanceReport before = null;
            try
            {
                using (var transaction = database.TransactionManager.StartTransaction())
                {
                    var fresh = DrawingPerformanceReader.Analyze(document); // the drawing as it is now, inside this transaction
                    before = fresh;
                    var refusal = DrawingLightenRules.RefusalOf(choices, fresh);
                    if (refusal != null)
                    {
                        transaction.Abort();
                        return new DrawingLightenOutcome(DrawingLightenOutcomeKind.Refused, refusal, Array.Empty<string>(), fresh, null);
                    }

                    foreach (var choice in choices)
                    {
                        var handle = new Handle(long.Parse(choice.Handle, NumberStyles.HexNumber, CultureInfo.InvariantCulture));
                        if (!database.TryGetObjectId(handle, out var id) || id.IsNull || id.IsErased)
                        {
                            transaction.Abort();
                            return new DrawingLightenOutcome(DrawingLightenOutcomeKind.Refused,
                                "«" + choice.Name + "» ya no está en el dibujo: no se borró nada. Vuelve a analizar.", Array.Empty<string>(), fresh, null);
                        }

                        var record = transaction.GetObject(id, OpenMode.ForWrite) as BlockTableRecord;
                        if (record == null || record.IsLayout || !string.Equals(record.Name, choice.Name, StringComparison.Ordinal))
                        {
                            transaction.Abort();
                            return new DrawingLightenOutcome(DrawingLightenOutcomeKind.Refused,
                                "«" + choice.Name + "» ya no es la misma definición: no se borró nada. Vuelve a analizar.", Array.Empty<string>(), fresh, null);
                        }

                        record.Erase();
                        erased.Add(choice.Name);
                    }

                    transaction.Commit();
                }
            }
            catch (System.Exception ex)
            {
                // The transaction was disposed without Commit: AutoCAD discards every erase of it.
                RackLog.Exception("RACKALIGERAR, al borrar", ex);
                return new DrawingLightenOutcome(DrawingLightenOutcomeKind.Failed,
                    "AutoCAD no pudo borrar las definiciones (" + ex.Message + "): no se borró nada.", Array.Empty<string>(), before, null);
            }

            // The definitions are already erased (one «U» undoes it): a failure reading the drawing again is said, not thrown.
            DrawingPerformanceReport after;
            try
            {
                after = DrawingPerformanceReader.Analyze(document);
            }
            catch (System.Exception ex)
            {
                RackLog.Exception("RACKALIGERAR, al analizar después de borrar", ex);
                return new DrawingLightenOutcome(DrawingLightenOutcomeKind.Written,
                    DrawingLightenRules.WrittenWithoutAfterText(erased.Count), erased, before, null);
            }

            return new DrawingLightenOutcome(DrawingLightenOutcomeKind.Written,
                DrawingLightenRules.WrittenText(before, after, erased.Count), erased, before, after);
        }
    }
}
