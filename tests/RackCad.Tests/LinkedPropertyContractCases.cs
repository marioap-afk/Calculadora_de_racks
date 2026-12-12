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
    /// (<see cref="Valid"/>, <see cref="OtherValid"/> y <see cref="Frozen"/>) son distintos entre sí y, si <see cref="EntraEnElDespiece"/>,
    /// dan despieces distintos.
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

        /// <summary>El tipo de la familia de seguridad donde vive; nulo si vive en el rack. La batería lo compara con el destino de la fila.</summary>
        internal string Familia { get; init; }

        /// <summary>Si su valor cambia el despiece. El saque del tope y el primer nivel del desviador solo mueven el dibujo.</summary>
        internal bool EntraEnElDespiece { get; init; } = true;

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
    /// Los datos de la batería por catálogo (I-74-L03 G1, P-01 y P-12): las filas de producción y dos sintéticas, que prueban que una
    /// fila más no pide nada más. Solo construye: ninguna regla ni ninguna prueba vive aquí. El registro que vincula estos racks es el de
    /// <see cref="PostPeralteCommitFixture.Registry"/>, con X = el valor del caso.
    /// </summary>
    internal static class LinkedPropertyContractCases
    {
        /// <summary>Una fila de rack que el catálogo de producción no tiene: la profundidad de la tarima.</summary>
        internal const string PalletDepthToken = "selective.palletDepth";

        /// <summary>Una fila de familia que el catálogo de producción no tiene: el ancho de cada parrilla.</summary>
        internal const string ParrillaFrenteToken = "selective.safety.parrillaFrente";

        /// <summary>
        /// La lista exacta de las filas de producción, en orden Ordinal. Una fila nueva del catálogo se añade aquí, con su caso. Con la del editor
        /// clásico, es la única escrita a mano: los demás pines del catálogo comparan con esta.
        /// </summary>
        internal static readonly IReadOnlyList<string> ProductionTokens = new[]
        {
            "selective.palletTolerance",
            "selective.postPeralte",
            "selective.safety.desviadorLongitud",
            "selective.safety.desviadorPrimerNivel",
            "selective.safety.topeSaque",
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
            // Las de familia. El congelado no es el respaldo, para que ninguna prueba pase leyendo el respaldo en su lugar.
            new LinkedPropertyContractCase(
                "selective.safety.topeSaque", LinkedPropertyDomain.Positive, SelectiveLinkedContext.Of(Catalog),
                Valid: 6.0, OtherValid: 8.0, OutOfDomain: 0.0, Frozen: 5.0,
                design => Pieza(design, TopeId).TopeSaque, authored => Pieza(authored, TopeId).TopeSaque,
                (design, value) => Pieza(design, TopeId).TopeSaque = value)
            {
                Familia = SelectiveSafetyDefaults.TopeType, EntraEnElDespiece = false, Prepare = ConPieza(SelectiveSafetyDefaults.TopeType, TopeId),
            },
            new LinkedPropertyContractCase(
                "selective.safety.desviadorLongitud", LinkedPropertyDomain.EvenIntegerAbove8, SelectiveLinkedContext.Of(Catalog),
                Valid: 20.0, OtherValid: 24.0, OutOfDomain: 10.5, Frozen: 22.0,
                design => Pieza(design, DesviadorId).DesviadorLongitud, authored => Pieza(authored, DesviadorId).DesviadorLongitud,
                (design, value) => Pieza(design, DesviadorId).DesviadorLongitud = value)
            {
                Familia = SelectiveSafetyDefaults.DesviadorType, Prepare = ConPieza(SelectiveSafetyDefaults.DesviadorType, DesviadorId),
            },
            new LinkedPropertyContractCase(
                "selective.safety.desviadorPrimerNivel", LinkedPropertyDomain.EvenIntegerAbove8, SelectiveLinkedContext.Of(Catalog),
                Valid: 20.0, OtherValid: 24.0, OutOfDomain: 19.0, Frozen: 22.0,
                design => Pieza(design, DesviadorId).DesviadorPrimerNivelAltura, authored => Pieza(authored, DesviadorId).DesviadorPrimerNivelAltura,
                (design, value) => Pieza(design, DesviadorId).DesviadorPrimerNivelAltura = value)
            {
                Familia = SelectiveSafetyDefaults.DesviadorType, EntraEnElDespiece = false,
                Prepare = ConPieza(SelectiveSafetyDefaults.DesviadorType, DesviadorId),
            },
            new LinkedPropertyContractCase(
                PalletDepthToken, LinkedPropertyDomain.Positive, PalletDepthContext,
                Valid: 42.0, OtherValid: 54.0, OutOfDomain: 0.0, Frozen: 36.0,
                design => design.PalletDepth, authored => authored.PalletDepth, (design, value) => design.PalletDepth = value),
            new LinkedPropertyContractCase(
                ParrillaFrenteToken, LinkedPropertyDomain.Positive, ParrillaFrenteContext,
                Valid: 20.0, OtherValid: 30.0, OutOfDomain: 0.0, Frozen: 45.0,
                design => Pieza(design, ParrillaId).ParrillaFrente, authored => Pieza(authored, ParrillaId).ParrillaFrente,
                (design, value) => Pieza(design, ParrillaId).ParrillaFrente = value)
            {
                Familia = SelectiveSafetyDefaults.ParrillaType, Prepare = ConPieza(SelectiveSafetyDefaults.ParrillaType, ParrillaId),
            },
        }.ToDictionary(one => one.Token, StringComparer.Ordinal);

        private const string ParrillaId = "PARRILLA_GENERICA";
        private const string TopeId = SelectiveLinkedFamilyFixture.Tope;
        private const string DesviadorId = SelectiveLinkedFamilyFixture.Desviador;

        /// <summary>El caso, con su fila en el contexto: si falta, la prueba cae aquí, por aserción, y no por la excepción que daría después.</summary>
        internal static LinkedPropertyContractCase Of(string token)
        {
            Assert.True(Cases[token].Context.Properties.Contains(PropertyId.Parse(token)), "El catálogo no tiene la fila '" + token + "'.");
            return Cases[token];
        }

        // ------------------------------------------------------------------ los datos de las Theory: el token; el caso, con Of

        public static TheoryData<string> Synthetic => Data(SyntheticTokens);

        public static TheoryData<string> All => Data(ProductionTokens.Concat(SyntheticTokens));

        /// <summary>Las filas con destino de rack, también la sintética: las que el borrador guarda en el rack y la ventana enseña en su pestaña.</summary>
        internal static IReadOnlyList<string> RackTokens => DeRack(ProductionTokens.Concat(SyntheticTokens));

        /// <summary>Las de producción con destino de rack.</summary>
        internal static IReadOnlyList<string> ProductionRackTokens => DeRack(ProductionTokens);

        public static TheoryData<string> RackRows => Data(RackTokens);

        public static TheoryData<string> ProductionRackRows => Data(ProductionRackTokens);

        private static IReadOnlyList<string> DeRack(IEnumerable<string> tokens) => tokens.Where(token => Cases[token].Familia == null).ToList();

        private static TheoryData<string> Data(IEnumerable<string> tokens)
        {
            var data = new TheoryData<string>();
            foreach (var token in tokens) data.Add(token);
            return data;
        }

        private static SelectiveSafetySelection Pieza(SelectivePalletDesign design, string id)
            => design.SafetySelections.Single(selection => selection.ElementId == id);

        private static SafetySelectionDocument Pieza(SelectivePalletDesignDocument authored, string id)
            => authored.SafetySelections.Single(selection => selection.ElementId == id);

        /// <summary>Añade la pieza como la ventana al elegir su variante.</summary>
        private static Action<SelectivePalletDesign> ConPieza(string type, string id)
            => design => design.SafetySelections.Add(RackCadSafetyEdit.Fresh(type, id, RackCadSafetySystem.Selective, design.Bays.Count + 1));

        private static SelectiveLinkedContext WithRow(SelectiveLinkedPropertyDescriptor row)
        {
            Assert.True(LinkedPropertyDescriptorSet.TryCreate(SelectiveLinkedProperties.All.Ordered().Append(row), out var rows, out var error), error);
            return new SelectiveLinkedContext(rows, Catalog);
        }
    }
}
