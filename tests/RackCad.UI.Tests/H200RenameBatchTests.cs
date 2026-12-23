#nullable enable
using System.Linq;
using RackCad.UI.Shell;
using Xunit;

namespace RackCad.UI.Tests
{
    /// <summary>
    /// H200: what the table of RACKRENOMBRAR lets be seen — «Buscar», «Solo con errores», the counters and «Siguiente error» — and what «Localizar en
    /// el dibujo» asks of the batch. They only change the eye: the plan, its order and what is applied stay as they are.
    /// </summary>
    public sealed class H200RenameBatchTests
    {
        private static I81BatchRig Blocked(int racks, params string[] locked)
        {
            var rig = I81BatchRig.Of(Enumerable.Repeat(1, racks).ToArray());
            foreach (var id in locked) rig.Lock(id);
            rig.Select(rig.RackIds.ToArray());
            return rig;
        }

        private static string[] Seen(I81BatchRig rig) => rig.Batch.Items.Where(rig.Batch.Shows).Select(item => item.Row.RackId).ToArray();

        [Fact]
        public void TheFiltersOnlyHideAndNeverChangeThePlanNorItsOrder()
        {
            var rig = Blocked(3, "B");
            var plan = rig.Batch.Plan;
            var signature = plan.Signature;
            var reads = rig.Reads;
            Assert.Equal("Incluidos: 3 · Excluidos: 0 · Bloqueados: 1", rig.Batch.CountersText);

            rig.Batch.ShowOnlyBlocked = true;
            Assert.Equal(new[] { "B" }, Seen(rig));
            Assert.True(rig.Batch.IsFiltered);
            Assert.Equal("Incluidos: 3 · Excluidos: 0 · Bloqueados: 1 · Se ven 1 de 3", rig.Batch.CountersText);
            rig.Batch.SearchText = "viejo a";
            Assert.Empty(Seen(rig));

            Assert.Same(plan, rig.Batch.Plan);
            Assert.Equal(new[] { "A", "B", "C" }, rig.RackIds);
            Assert.Equal(3, rig.Batch.Items.Count);
            Assert.Equal(reads, rig.Reads);

            // With everything hidden, what is taken out and applied is the whole batch, in its order.
            rig.Batch.RemoveWithErrors();
            Assert.Equal(new[] { "1", "—", "2" }, rig.NewNames);
            RackCad.Application.Renaming.RackRenamePlan? applied = null;
            Assert.True(rig.Batch.Apply(approved => { applied = approved; return rig.Apply(approved); }));
            Assert.Equal(new[] { "A", "C" }, applied!.NewNames.Keys.OrderBy(id => id).ToArray());
            Assert.Equal(new[] { "A", "B", "C" }, applied.Rows.Select(row => row.RackId).ToArray());

            rig.Batch.ShowOnlyBlocked = false;
            rig.Batch.SearchText = "  ";
            Assert.False(rig.Batch.IsFiltered);
            Assert.Equal(new[] { "A", "B", "C" }, Seen(rig));
            Assert.NotEqual(signature, rig.Batch.Plan.Signature); // B taken out is the only change, and it was the user's
        }

        [Fact]
        public void TheSearchLooksAtBothNamesWithoutCaseNorAccents()
        {
            var rig = Blocked(3);
            rig.Batch.Prefix = "Pasillo ";
            rig.Batch.SearchText = "PASILLO 2";
            Assert.Equal(new[] { "B" }, Seen(rig));
            rig.Batch.SearchText = "viéjo c";
            Assert.Equal(new[] { "C" }, Seen(rig));
            rig.Batch.SearchText = "o";
            Assert.Equal(new[] { "A", "B", "C" }, Seen(rig));
            rig.Batch.SearchText = "zzz";
            Assert.Empty(Seen(rig));
            Assert.EndsWith("Se ven 0 de 3", rig.Batch.CountersText);
        }

        [Fact]
        public void ARackTakenOutWithItsReasonIsStillBlocked()
        {
            var rig = Blocked(2, "A");
            rig.Batch.RemoveWithErrors();
            Assert.True(rig.Batch.Items[0].IsBlocked);
            Assert.False(rig.Batch.Items[1].IsBlocked);
            Assert.Equal("Incluidos: 1 · Excluidos: 1 · Bloqueados: 1", rig.Batch.CountersText);
            rig.Batch.ShowOnlyBlocked = true;
            Assert.Equal(new[] { "A" }, Seen(rig));
        }

        [Fact]
        public void TheNextErrorGoesRoundAndKeepsToWhatIsSeen()
        {
            var rig = Blocked(4, "A", "C");
            var items = rig.Batch.Items;
            Assert.Same(items[0], rig.Batch.NextBlocked(null));
            Assert.Same(items[2], rig.Batch.NextBlocked(items[0]));
            Assert.Same(items[2], rig.Batch.NextBlocked(items[1]));
            Assert.Same(items[0], rig.Batch.NextBlocked(items[2]));
            Assert.Null(rig.Batch.NextBlockedReason);

            rig.Batch.SearchText = "Viejo C";
            Assert.Same(items[2], rig.Batch.NextBlocked(null));
            Assert.Same(items[2], rig.Batch.NextBlocked(items[2]));
            rig.Batch.SearchText = "Viejo B";
            Assert.Null(rig.Batch.NextBlocked(null));
            Assert.Equal("Los racks bloqueados no se ven con la búsqueda de ahora.", rig.Batch.NextBlockedReason);

            Assert.Equal("Ningún rack de la tabla está bloqueado.", Blocked(2).Batch.NextBlockedReason);
            Assert.Null(new RackRenameBatch().NextBlocked(null));
        }

        [Fact]
        public void OnlyOneBlockedLineThatStillHasItsViewCanBeLocated()
        {
            var rig = Blocked(3, "A");
            var items = rig.Batch.Items;
            Assert.Equal("Elige en la tabla la fila bloqueada que quieres ver en el dibujo.", rig.Batch.LocateBlockedReason(new RackRenameItem[0]));
            Assert.Equal("Elige una sola fila para verla en el dibujo.", rig.Batch.LocateBlockedReason(new[] { items[0], items[1] }));
            Assert.Contains("Solo se localizan las filas bloqueadas", rig.Batch.LocateBlockedReason(new[] { items[1] }));
            Assert.Null(rig.Batch.LocateBlockedReason(new[] { items[0] }));

            // A rack whose picked view is gone has nothing to show; one taken out with its reason can still be located.
            rig.Batch.RemoveWithErrors();
            Assert.Null(rig.Batch.LocateBlockedReason(new[] { items[0] }));
            rig.WithoutReference.Add("C");
            Assert.False(rig.Batch.Apply(rig.Apply));
            Assert.True(items[2].IsBlocked);
            Assert.Contains("Ninguna de las vistas que elegiste", rig.Batch.LocateBlockedReason(new[] { items[2] }));
        }

        [Fact]
        public void LocatingWritesNothingAndTheBatchSaysWhatHappenedOnce()
        {
            var rig = Blocked(2, "A");
            var reads = rig.Reads;
            rig.Batch.Prefix = "P";
            var plan = rig.Batch.Plan;
            rig.Batch.ShowOnlyBlocked = true;

            rig.Batch.Located("A", "El dibujo de la tabla ya no es el activo.");
            Assert.Equal(EditorStatusSeverity.Warning, rig.Batch.Status.Severity);
            Assert.Equal("El dibujo de la tabla ya no es el activo.", rig.Batch.Status.Text);
            Assert.Equal("A", rig.Batch.TakeLocated());
            Assert.Null(rig.Batch.TakeLocated());

            rig.Batch.Located("A", null);
            Assert.True(rig.Batch.Status.IsEmpty);
            Assert.Same(plan, rig.Batch.Plan);
            Assert.Equal("P", rig.Batch.Prefix);
            Assert.True(rig.Batch.ShowOnlyBlocked);
            Assert.Equal(reads, rig.Reads);
        }
    }
}
