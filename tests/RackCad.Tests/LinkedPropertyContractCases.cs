using System;
using System.Collections.Generic;
using System.Linq;
using RackCad.Application.Catalogs;
using RackCad.Application.Persistence;
using RackCad.Application.ProjectVariables;
using RackCad.Application.Systems.Selective;
using RackCad.Application.VentanaRackCad;
using RackCad.Domain.Systems.Selective;
using Xunit;

namespace RackCad.Tests
{
    /// <summary>
    /// Una fila de la batería por catálogo (I-74-L03 G1): su contexto, sus valores y cómo se prepara su rack. Los tres válidos
    /// (<see cref="Valid"/>, <see cref="OtherValid"/> y <see cref="Frozen"/>) son distintos entre sí y dan despieces distintos.
    /// <para>
    /// <see cref="Effective"/>, <see cref="Literal"/> y <see cref="Put"/> tocan el campo directamente, sin pasar por el descriptor ni por
    /// <see cref="SelectiveLinkedValues"/>: la batería mide esos dos, así que no puede leer con ellos lo que espera.
    /// </para>
    /// </summary>
    internal sealed record LinkedPropertyContractCase(
        string Token,
        LinkedPropertyDomain Domain,
        SelectiveLinkedContext Context,
        double Valid,
        double OtherValid,
        double OutOfDomain,
        double Frozen,
        Func<SelectivePalletDesign, double> Effective,
        Func<SelectivePalletDesignDocument, double?> Literal,
        Action<SelectivePalletDesign, double> Put)
    {
        internal PropertyId Property => PropertyId.Parse(Token);

        /// <summary>Lo que el rack nuevo necesita para que la propiedad tenga dónde vivir. Una fila de rack no necesita nada.</summary>
        internal Action<SelectivePalletDesign> Prepare { get; init; } = _ => { };

        /// <summary>Un rack nuevo del catálogo real, de un fondo, preparado y con <paramref name="value"/> en la propiedad.</summary>
        internal SelectivePalletDesign Design(double value)
        {
            var draft = SelectiveDraftEditor.CreateNew(LinkedPropertyContractCases.Catalog);
            Assert.True(draft.Design != null, draft.LastError);
            Prepare(draft.Design);
            Put(draft.Design, value);
            return draft.Design;
        }

        /// <summary>El rack sin vínculos, con <paramref name="value"/> como literal.</summary>
        internal SelectivePalletDesignDocument Unlinked(double value, string rackId = PostPeralteCommitFixture.RackA)
            => PostPeralteCommitFixture.Rack(Design(value), rackId);

        /// <summary>
        /// El rack con la propiedad vinculada a <paramref name="source"/> (sin ella, a la variable <see cref="PostPeralteCommitFixture.X"/>) y
        /// <see cref="Frozen"/> detrás del vínculo.
        /// </summary>
        internal SelectivePalletDesignDocument Linked(SelectivePropertyValueDocument source = null, string rackId = PostPeralteCommitFixture.RackA)
        {
            var document = PostPeralteCommitFixture.Rack(Design(Frozen), rackId, (Token, PostPeralteCommitFixture.X));
            if (source != null) document.PropertyValues[Token] = source;
            return document;
        }
    }

    /// <summary>
    /// Los datos de la batería por catálogo (I-74-L03 G1, P-01 y P-12): las tres filas de producción y dos sintéticas, que prueban que una
    /// fila más no pide nada más. Solo construye: ninguna regla ni ninguna prueba vive aquí. El registro que vincula estos racks es el de
    /// <see cref="PostPeralteCommitFixture.Registry"/>, con X = el valor del caso.
    /// </summary>
    internal static class LinkedPropertyContractCases
    {
        /// <summary>Una fila de rack que el catálogo de producción no tiene: la profundidad de la tarima.</summary>
        internal const string PalletDepthToken = "selective.palletDepth";

        /// <summary>Una fila de familia que el catálogo de producción no tiene: el ancho de cada parrilla.</summary>
        internal const string ParrillaFrenteToken = "selective.safety.parrillaFrente";

        /// <summary>La lista exacta de las filas de producción. Una fila nueva del catálogo se añade aquí, con su caso.</summary>
        internal static readonly IReadOnlyList<string> ProductionTokens = new[]
        {
            "selective.palletTolerance",
            "selective.postPeralte",
            "selective.verticalClearance",
        };

        internal static readonly IReadOnlyList<string> SyntheticTokens = new[] { PalletDepthToken, ParrillaFrenteToken };

        internal static RackCatalog Catalog { get; } = PostPeralteCommitFixture.Catalog();

        /// <summary>Las filas de producción y la de la profundidad de la tarima.</summary>
        internal static SelectiveLinkedContext PalletDepthContext { get; } = WithRow(new SelectiveLinkedPropertyDescriptor(
            PropertyId.Parse(PalletDepthToken), VariableType.Length, LinkedPropertyDomain.Positive,
            new SelectiveLinkedTarget.Rack(
                authored => authored.PalletDepth, (authored, value) => authored.PalletDepth = value,
                design => design.PalletDepth, (design, value) => design.PalletDepth = value)));

        /// <summary>Las filas de producción y la del ancho de la parrilla. Su respaldo es 0: una por tarima, con el ancho de la tarima.</summary>
        internal static SelectiveLinkedContext ParrillaFrenteContext { get; } = WithRow(new SelectiveLinkedPropertyDescriptor(
            PropertyId.Parse(ParrillaFrenteToken), VariableType.Length, LinkedPropertyDomain.Positive,
            new SelectiveLinkedTarget.Family(
                SelectiveSafetyDefaults.ParrillaType, "parrilla", "parrillas", true, 0.0,
                selection => selection.ParrillaFrente, (selection, value) => selection.ParrillaFrente = value,
                selection => selection.ParrillaFrente, (selection, value) => selection.ParrillaFrente = value)));

        private static readonly IReadOnlyDictionary<string, LinkedPropertyContractCase> Cases = new[]
        {
            new LinkedPropertyContractCase(
                ProjectPropertyIds.SelectivePalletToleranceToken, LinkedPropertyDomain.NonNegative, SelectiveLinkedContext.Of(Catalog),
                Valid: 6.0, OtherValid: 8.0, OutOfDomain: -1.0, Frozen: 3.0,
                design => design.PalletTolerance, authored => authored.PalletTolerance, (design, value) => design.PalletTolerance = value),
            new LinkedPropertyContractCase(
                ProjectPropertyIds.SelectivePostPeralteToken, LinkedPropertyDomain.Positive, SelectiveLinkedContext.Of(Catalog),
                Valid: 3.5, OtherValid: 4.0, OutOfDomain: 0.0, Frozen: 3.0,
                design => design.PostPeralte, authored => authored.PostPeralte, (design, value) => design.PostPeralte = value)
            {
                // El despiece del catalogo real solo depende del peralte en un frente partido: el tramo que se calcula pierde lo que gana el
                // poste intermedio. Con 40 in en el primero, cabe con los cuatro valores.
                Prepare = design =>
                {
                    design.Bays[0].Segments.Add(new SelectiveSegment { Length = 40.0, Loaded = true });
                    design.Bays[0].Segments.Add(new SelectiveSegment { Loaded = true });
                },
            },
            new LinkedPropertyContractCase(
                ProjectPropertyIds.SelectiveVerticalClearanceToken, LinkedPropertyDomain.NonNegative, SelectiveLinkedContext.Of(Catalog),
                Valid: 10.0, OtherValid: 14.0, OutOfDomain: -1.0, Frozen: 5.0,
                design => design.VerticalClearance, authored => authored.VerticalClearance, (design, value) => design.VerticalClearance = value),
            new LinkedPropertyContractCase(
                PalletDepthToken, LinkedPropertyDomain.Positive, PalletDepthContext,
                Valid: 42.0, OtherValid: 54.0, OutOfDomain: 0.0, Frozen: 36.0,
                design => design.PalletDepth, authored => authored.PalletDepth, (design, value) => design.PalletDepth = value),
            new LinkedPropertyContractCase(
                ParrillaFrenteToken, LinkedPropertyDomain.Positive, ParrillaFrenteContext,
                Valid: 20.0, OtherValid: 30.0, OutOfDomain: 0.0, Frozen: 45.0,
                design => Parrilla(design).ParrillaFrente,
                authored => authored.SafetySelections.Single(selection => selection.ElementId == ParrillaId).ParrillaFrente,
                (design, value) => Parrilla(design).ParrillaFrente = value)
            {
                Prepare = design => design.SafetySelections.Add(RackCadSafetyEdit.Fresh(
                    SelectiveSafetyDefaults.ParrillaType, ParrillaId, RackCadSafetySystem.Selective, design.Bays.Count + 1)),
            },
        }.ToDictionary(one => one.Token, StringComparer.Ordinal);

        private const string ParrillaId = "PARRILLA_GENERICA";

        internal static LinkedPropertyContractCase Of(string token) => Cases[token];

        // ------------------------------------------------------------------ los datos de las Theory: el token; el caso, con Of

        public static TheoryData<string> Production => Data(ProductionTokens);

        public static TheoryData<string> Synthetic => Data(SyntheticTokens);

        public static TheoryData<string> All => Data(ProductionTokens.Concat(SyntheticTokens));

        /// <summary>Las que la ventana vincula: las de rack. Las de familia llegan con sus campos.</summary>
        public static TheoryData<string> RackRows => Data(ProductionTokens.Append(PalletDepthToken));

        private static TheoryData<string> Data(IEnumerable<string> tokens)
        {
            var data = new TheoryData<string>();
            foreach (var token in tokens) data.Add(token);
            return data;
        }

        private static SelectiveSafetySelection Parrilla(SelectivePalletDesign design)
            => design.SafetySelections.Single(selection => selection.ElementId == ParrillaId);

        private static SelectiveLinkedContext WithRow(SelectiveLinkedPropertyDescriptor row)
        {
            Assert.True(LinkedPropertyDescriptorSet.TryCreate(SelectiveLinkedProperties.All.Ordered().Append(row), out var rows, out var error), error);
            return new SelectiveLinkedContext(rows, Catalog);
        }
    }
}
