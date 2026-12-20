#nullable enable
using System;
using System.Linq;
using RackCad.Application.Renaming;
using RackCad.UI.Shell;
using Xunit;

namespace RackCad.UI.Tests
{
    /// <summary>I-81: the table of RACKRENOMBRAR and its gestures, without the window (N-9, N-13, N-15 and N-25 of the Freeze).</summary>
    public sealed class I81BatchTests
    {
        [Fact]
        public void TheOptionsChangeTheNamesAndNeverReadTheDrawingAgain()
        {
            var rig = I81BatchRig.Of(1, 2, 2, 1);
            Assert.Equal(new[] { "1", "2", "3", "4" }, rig.NewNames);
            rig.Batch.Prefix = "VNA ";
            rig.Batch.PerFondo = true;
            Assert.Equal(new[] { "VNA 1", "VNA 2 - 3", "VNA 4 - 5", "VNA 6" }, rig.NewNames);
            Assert.Contains("6 identificadores usados", rig.Batch.SummaryText);
            rig.Batch.Separator = "/";
            rig.Batch.Suffix = "*";
            rig.Batch.Increment = "2";
            rig.Batch.MinimumDigits = "2";
            Assert.Equal(new[] { "VNA 01*", "VNA 03/05*", "VNA 07/09*", "VNA 11*" }, rig.NewNames);
            rig.Batch.Order = RackRenameOrder.RightToLeft;
            Assert.Equal(new[] { "D", "C", "B", "A" }, rig.RackIds);
            Assert.Equal(1, rig.Reads);
        }

        [Fact]
        public void ARackTakenOutStaysInTheTableWithoutANameAndWithoutSpendingOne()
        {
            var rig = I81BatchRig.Of(1, 1, 1);
            var items = rig.Batch.Items.ToList();
            items[1].IsIncluded = false;
            Assert.Equal(new[] { "1", "—", "2" }, rig.NewNames);
            Assert.Equal("Quitado", items[1].StateText);
            Assert.Contains("2 racks incluidos · 2 identificadores usados", rig.Batch.SummaryText);
            Assert.Equal(items, rig.Batch.Items); // the same lines: what the table has selected in them stays

            rig.Batch.Order = RackRenameOrder.RightToLeft;
            Assert.Equal(new[] { "1", "—", "2" }, rig.NewNames);
            rig.Batch.Include(new[] { "B" }, isIncluded: true);
            Assert.Equal(new[] { "1", "2", "3" }, rig.NewNames);
        }

        [Fact]
        public void MovingARackMakesTheOrderTheOneOfTheTable()
        {
            var rig = I81BatchRig.Of(1, 1, 1, 1);
            var item = rig.Batch.Items[2];
            rig.Batch.Move(new[] { "C" }, -1);
            Assert.Equal(new[] { "A", "C", "B", "D" }, rig.RackIds);
            Assert.Equal(RackRenameOrder.Manual, rig.Batch.Order);
            Assert.Same(item, rig.Batch.Items[1]);
            Assert.Equal(new[] { "1", "2", "3", "4" }, rig.NewNames);

            rig.Batch.Move(new[] { "A", "C" }, -1); // at the edge, the block stays as it is
            Assert.Equal(new[] { "A", "C", "B", "D" }, rig.RackIds);
            rig.Batch.Move(new[] { "A", "C" }, 1);
            Assert.Equal(new[] { "B", "A", "C", "D" }, rig.RackIds);
            rig.Batch.Order = RackRenameOrder.LeftToRight;
            Assert.Equal(new[] { "A", "B", "C", "D" }, rig.RackIds);
        }

        [Fact]
        public void MovingNothingLeavesTheOrderAsItWas()
        {
            var rig = I81BatchRig.Of(1, 1);
            rig.Batch.Move(new[] { "A" }, -1);
            rig.Batch.Move(Array.Empty<string>(), 1);
            Assert.Equal(RackRenameOrder.Clicks, rig.Batch.Order);
        }

        [Fact]
        public void ARackWithAnErrorStopsTheBatchUntilTheUserTakesItOut()
        {
            var rig = I81BatchRig.Of(1, 1, 1);
            rig.Lock("B");
            rig.Select("A", "B", "C");
            Assert.Equal(new[] { "1", "—", "2" }, rig.NewNames);
            Assert.Equal("Error", rig.Batch.Items[1].StateKind);
            Assert.Contains("COTAS", rig.Batch.Items[1].StateText);
            Assert.True(rig.Batch.HasErrorRows);
            Assert.StartsWith("Un rack incluido no se puede renombrar", rig.Batch.ApplyBlockedReason);
            var applied = 0;
            Assert.False(rig.Batch.Apply(plan => { applied++; return rig.Apply(plan); }));
            Assert.Equal(0, applied);

            rig.Batch.RemoveWithErrors();
            Assert.Null(rig.Batch.ApplyBlockedReason);
            Assert.False(rig.Batch.HasErrorRows);
            Assert.Equal("Excluded", rig.Batch.Items[1].StateKind);
            Assert.StartsWith("Quitado. ", rig.Batch.Items[1].StateText); // and it still says why it could not
        }

        /// <summary>A wrong start is not an error of the racks: taking them out would empty the batch and mend nothing.</summary>
        [Fact]
        public void AnOptionThatIsWrongDoesNotTakeTheRacksOut()
        {
            var rig = I81BatchRig.Of(1, 1, 1);
            rig.Batch.Start = string.Empty;
            Assert.False(rig.Batch.HasErrorRows);
            rig.Batch.RemoveWithErrors();
            rig.Batch.Start = "1";
            Assert.Equal(new[] { "1", "2", "3" }, rig.NewNames);

            rig.Lock("B");
            rig.Select("A", "B", "C");
            rig.Batch.Start = string.Empty;
            Assert.True(rig.Batch.HasErrorRows);
            rig.Batch.RemoveWithErrors();
            rig.Batch.Start = "1";
            Assert.Equal(new[] { "1", "—", "2" }, rig.NewNames);
        }

        [Fact]
        public void ARackWithWorkTheWindowHasNotWrittenIsNotRenamed()
        {
            var rig = I81BatchRig.Of(1, 1);
            rig.Drafts["a"] = "La ventana RackCad tiene trabajo sin escribir en este rack.";
            rig.Select("A", "B");
            Assert.Equal("Error", rig.Batch.Items[0].StateKind);
            Assert.Equal(rig.Drafts["A"], rig.Batch.Items[0].StateText);
            Assert.NotNull(rig.Batch.ApplyBlockedReason);
        }

        [Fact]
        public void ARepeatedNameIsSaidAndCanBeApplied()
        {
            var rig = I81BatchRig.Of(1, 1);
            rig.Add("Z", "1"); // another rack of the drawing, not picked
            rig.Select("A", "B");
            Assert.Equal("Warning", rig.Batch.Items[0].StateKind);
            Assert.Contains("ya lo tiene otro rack", rig.Batch.NoticesText);
            Assert.Null(rig.Batch.ApplyBlockedReason);

            rig.Batch.Prefix = "VNA ";
            Assert.Equal(string.Empty, rig.Batch.Items[0].StateKind);
            rig.Select("A", "B", "Z");
            rig.Batch.Include(new[] { "Z" }, isIncluded: false);
            rig.Batch.Prefix = string.Empty;
            Assert.Equal("Warning", rig.Batch.Items[0].StateKind); // one taken out keeps its name, and it counts as well
        }

        [Fact]
        public void AddingKeepsTheOrderWhatWasTakenOutAndThePlaceOfEachRack()
        {
            var rig = I81BatchRig.Of(1, 1, 1, 1);
            rig.Select("C", "A");
            rig.Batch.Prefix = "VNA ";
            rig.Batch.Include(new[] { "A" }, isIncluded: false);
            rig.AddPicked("D", "B", "A");
            Assert.Equal(new[] { "C", "A", "D", "B" }, rig.RackIds);
            Assert.Equal(new[] { "VNA 1", "—", "VNA 2", "VNA 3" }, rig.NewNames);

            rig.Select("B", "A"); // again from nothing: nobody is out, and the options stay
            Assert.Equal(new[] { "VNA 1", "VNA 2" }, rig.NewNames);
            Assert.Equal(new[] { "B", "A" }, rig.RackIds);
            rig.Batch.Move(new[] { "A" }, -1);
            rig.AddPicked("D", "C");
            Assert.Equal(new[] { "A", "B", "D", "C" }, rig.RackIds);
            Assert.Equal(RackRenameOrder.Manual, rig.Batch.Order);
        }

        [Fact]
        public void ASelectionMadeWithAWindowOpensFromLeftToRight()
        {
            var rig = I81BatchRig.Of(1, 1, 1);
            Assert.Equal(RackRenameOrder.Clicks, rig.Batch.Order);
            rig.SelectWithAWindow("C", "A");
            Assert.Equal(RackRenameOrder.LeftToRight, rig.Batch.Order);
            Assert.Equal(new[] { "A", "C" }, rig.RackIds);
            rig.Batch.Order = RackRenameOrder.Clicks;
            Assert.Contains("no tiene orden de clic", rig.Batch.NoticesText);
        }

        [Fact]
        public void GoingFromNumbersToLettersOnlyChangesTheStartTheWindowOpenedWith()
        {
            var rig = I81BatchRig.Of(1, 1);
            rig.Batch.Numbering = RackNameNumbering.Alphabetic;
            Assert.Equal(new[] { "A", "B" }, rig.NewNames);
            Assert.False(rig.Batch.UsesDigits);
            rig.Batch.Start = "Z";
            Assert.Equal(new[] { "Z", "AA" }, rig.NewNames);
            rig.Batch.Numbering = RackNameNumbering.Numeric;
            Assert.Equal("Z", rig.Batch.Start); // what the user wrote is not replaced: it is said that it is not a number
            Assert.NotNull(rig.Batch.ApplyBlockedReason);
            Assert.Equal(new[] { "—", "—" }, rig.NewNames);
        }

        [Fact]
        public void WithTheNamesItAlreadyHasThereIsNothingToApply()
        {
            var rig = I81BatchRig.Of(1, 1);
            rig.Rename("A", "1");
            rig.Rename("B", "2");
            rig.Select("A", "B");
            Assert.Equal("Sin cambios", rig.Batch.Items[0].StateText);
            Assert.Contains("2 sin cambios", rig.Batch.SummaryText);
            Assert.StartsWith("Todos los racks incluidos ya tienen ese nombre", rig.Batch.ApplyBlockedReason);
        }

        [Fact]
        public void ADrawingThatChangedIsShownAsItIsNowAndAskedAgain()
        {
            var rig = I81BatchRig.Of(1, 1);
            rig.Rename("B", "Otro");
            Assert.False(rig.Batch.Apply(rig.Apply));
            Assert.Equal("Otro", rig.Batch.Items[1].Row.CurrentName);
            Assert.Equal(EditorStatusSeverity.Warning, rig.Batch.Status.Severity);
            Assert.Contains("no se escribió nada", rig.Batch.Status.Text);

            rig.Drafts["A"] = "sin escribir"; // asked again when applying, and not only when the window opened
            Assert.False(rig.Batch.Apply(rig.Apply));
            Assert.Equal("Error", rig.Batch.Items[0].StateKind);
            rig.Drafts.Clear();
            rig.Batch.Include(new[] { "A" }, isIncluded: false);
            Assert.True(rig.Batch.Status.IsEmpty); // what was said was of the table before
            Assert.False(rig.Batch.Apply(rig.Apply)); // the draft is gone: another table again
            Assert.True(rig.Batch.Apply(rig.Apply));
        }

        [Fact]
        public void RacksThatChangedOfPlaceAreShownInTheirNewOrderAndAskedAgain()
        {
            var rig = I81BatchRig.Of(1, 1, 1);
            rig.SelectWithAWindow("A", "B", "C");
            Assert.Equal(RackRenameOrder.LeftToRight, rig.Batch.Order);
            rig.Moved["A"] = 5000;
            Assert.False(rig.Batch.Apply(rig.Apply));
            Assert.Equal(new[] { "B", "C", "A" }, rig.RackIds);
            Assert.Equal(new[] { "1", "2", "3" }, rig.NewNames);
            rig.Batch.Prefix = "VNA "; // and it stays like that for what comes next
            Assert.Equal(new[] { "B", "C", "A" }, rig.RackIds);
            Assert.Null(rig.Batch.ApplyBlockedReason);
            Assert.True(rig.Batch.Apply(rig.Apply));
        }

        [Fact]
        public void ARackWhoseReferenceWasErasedIsSaidUntilItIsPickedAgain()
        {
            var rig = I81BatchRig.Of(1, 1);
            rig.WithoutReference.Add("B");
            Assert.False(rig.Batch.Apply(rig.Apply));
            Assert.Equal("Error", rig.Batch.Items[1].StateKind);
            Assert.Contains("Lo que elegiste ya no dibuja este rack", rig.Batch.Items[1].StateText);
            rig.Batch.Order = RackRenameOrder.RightToLeft; // the same selection again: it is still the one of now
            Assert.NotNull(rig.Batch.ApplyBlockedReason);
            rig.Batch.RemoveWithErrors();
            Assert.True(rig.Batch.Apply(rig.Apply));

            rig.WithoutReference.Clear();
            rig.Select("A", "B");
            Assert.Null(rig.Batch.ApplyBlockedReason);
        }

        /// <summary>Only things without identity were picked, and a block of the drawing cannot be read: no other selection would help.</summary>
        [Fact]
        public void ABlockNobodyCanReadIsSaidAlsoWithoutRacks()
        {
            var rig = new I81BatchRig { Unreadable = "ROTO" };
            rig.Select();
            Assert.Empty(rig.Batch.Items);
            Assert.Contains("«ROTO»", rig.Batch.ErrorsText);
            Assert.Contains("«ROTO»", rig.Batch.ApplyBlockedReason);
            rig.Unreadable = null;
            rig.Select();
            Assert.Equal(string.Empty, rig.Batch.ErrorsText);
        }

        [Fact]
        public void WhatAutoCadSaysIsNotTheWholeMessage()
        {
            var rig = I81BatchRig.Of(1, 1);
            foreach (var technical in new Exception[] { new ArgumentException("eLockViolation"), new InvalidOperationException("eLockViolation") })
            {
                Assert.False(rig.Batch.Apply(_ => throw technical));
                Assert.Equal("No se cambió nada en el dibujo: AutoCAD no dejó escribir los nombres. El detalle está en el registro de RackCad.", rig.Batch.Status.Text);
            }
        }

        [Fact]
        public void AWriteThatFailsIsSaidAndTheWindowStays()
        {
            var rig = I81BatchRig.Of(1, 1);
            Assert.False(rig.Batch.Apply(_ => throw new RackRenameException("El bloque «A» no quedó como se pidió.")));
            Assert.Equal(EditorStatusSeverity.Error, rig.Batch.Status.Severity);
            Assert.Equal("No se cambió nada en el dibujo: El bloque «A» no quedó como se pidió.", rig.Batch.Status.Text);
            Assert.True(rig.Batch.Apply(rig.Apply));
        }

        [Fact]
        public void WithNothingPickedItSaysWhatToDo()
        {
            var batch = new RackRenameBatch();
            Assert.StartsWith("Elige en el dibujo", batch.ApplyBlockedReason);
            Assert.Equal(string.Empty, batch.ErrorsText);
            batch.Prefix = "VNA ";
            batch.RemoveWithErrors();
            Assert.Empty(batch.Items);

            var rig = new I81BatchRig();
            rig.Select();
            Assert.StartsWith("Elige en el dibujo", rig.Batch.ApplyBlockedReason);
            Assert.Equal("Ningún rack elegido.", rig.Batch.SummaryText);
        }
    }
}
