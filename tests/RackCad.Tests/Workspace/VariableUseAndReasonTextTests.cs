using System;
using System.Collections.Generic;
using RackCad.Application.Expressions;
using RackCad.Application.Persistence;
using RackCad.Application.ProjectVariables;
using RackCad.Application.VentanaRackCad;
using Xunit;

namespace RackCad.Tests
{
    /// <summary>
    /// I-74 Lote 04, after the smoke of the session in AutoCAD (2026-12-12): the list of the racks that use a variable names the fields that
    /// read it inside a formula (OV-06, OV-10), a reason names the rack by its name and not by its identity (OV-07, OV-08), and a refused
    /// write of «Variables» says «No se escribió nada» once (OV-07).
    /// </summary>
    public class VariableUseAndReasonTextTests
    {
        private const string Cla = "8a1d4e77-2c93-4b60-8f15-6e0b93a7c221";
        private const string Tar = "5c0f2a11-7d3e-4b9a-a1c2-3e4f5a6b7c8d";

        private static BoundExpression Times(string variable, double factor)
            => BoundExpression.Binary(BoundBinaryOperator.Multiply, BoundExpression.Reference(SymbolId.ProjectVariable(variable)), BoundExpression.Number(factor));

        [Fact]
        public void TheSummaryOfAVariableNamesApartTheFieldsThatReadItInsideAFormula()
        {
            var authored = new SelectivePalletDesignDocument
            {
                Name = "A",
                PropertyValues = new Dictionary<string, SelectivePropertyValueDocument>
                {
                    ["claro"] = SelectivePropertyValueDocument.ToProjectVariable(Cla),
                    ["altura"] = SelectivePropertyValueDocument.FromExpression(Times(Cla, 3.5)),
                    ["peralte"] = SelectivePropertyValueDocument.FromExpression(Times(Tar, 0.1)),
                    ["ancho"] = SelectivePropertyValueDocument.ToProjectVariable(Tar),
                },
            };
            var consumers = new[] { new ProjectVariableConsumer("R-1", authored, Array.Empty<ProjectVariableScanEntry>()) };

            var cla = Assert.Single(ProjectVariableMutationPreflight.Summarize(consumers, VariableId.Parse(Cla)));
            Assert.Equal(new[] { "claro" }, cla.PropertyIds);
            Assert.Equal(new[] { "altura" }, cla.FormulaPropertyIds);
            Assert.True(cla.UsesItInAFormula);

            var tar = Assert.Single(ProjectVariableMutationPreflight.Summarize(consumers, VariableId.Parse(Tar)));
            Assert.Equal(new[] { "ancho" }, tar.PropertyIds);
            Assert.Equal(new[] { "peralte" }, tar.FormulaPropertyIds);
        }

        [Fact]
        public void ASummaryWithoutFormulasSaysSo()
        {
            var summary = new VariableConsumerSummary("R-1", "A", new[] { "claro" });
            Assert.Empty(summary.FormulaPropertyIds);
            Assert.False(summary.UsesItInAFormula);
        }

        [Theory]
        [InlineData("C", "El rack «C»")]
        [InlineData("  A - copia ", "El rack «A - copia»")]
        [InlineData(null, "El rack R-1")]
        [InlineData("   ", "El rack R-1")]
        public void AReasonNamesTheRackByItsNameAndByItsIdentityOnlyWhenItHasNone(string name, string expected)
            => Assert.Equal(expected, RackReasonText.Subject("R-1", name));

        [Theory]
        [InlineData("El rack «C» no admite el cambio de variables: no caben. No se escribió nada.",
            "El rack «C» no admite el cambio de variables: no caben. No se escribió nada.")]
        [InlineData("El rack «C» no admite el cambio de variables: … No se escribió nada: ajusta antes sus tramos.",
            "El rack «C» no admite el cambio de variables: … No se escribió nada: ajusta antes sus tramos.")]
        [InlineData("El registro cambió en el dibujo: no se escribió nada.", "El registro cambió en el dibujo: no se escribió nada.")]
        [InlineData("  No se pudo abrir la vista.  ", "No se escribió nada: No se pudo abrir la vista.")]
        [InlineData(null, "No se escribió nada: no había nada que aplicar.")]
        public void ARefusedWriteOfVariablesSaysNothingWasWrittenOnce(string error, string expected)
            => Assert.Equal(expected, VariablesDoorRules.NothingWritten(error));
    }
}
