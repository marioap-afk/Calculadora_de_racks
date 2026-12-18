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
        /// <summary>La propiedad que se vincula: la de la fila o, si es de un elemento, la de SU elemento (I-74 Lote 04, ADR-0056).</summary>
        internal PropertyId Property => PropertyId.Parse(Token);

        /// <summary>La fila del catálogo: la medida, sin el lugar del elemento.</summary>
        internal PropertyId Row => SelectivePlace.BaseOf(Property);

        /// <summary>Los fondos del rack del caso.</summary>
        internal int Fondos { get; init; } = 1;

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
            if (Fondos > 1) Assert.True(draft.SetFondoCount(Fondos).Error == null && draft.Recompose(), draft.LastError);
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
            "selective.safety.parrillaAncho",
            "selective.safety.topeSaque",
            "selective.verticalClearance",
        };

        /// <summary>
        /// Las medidas de un elemento (I-74 Lote 04, ADR-0056), en orden Ordinal, cada una en el elemento que su caso vincula: nunca el primero,
        /// para que ninguna prueba pase escribiendo en el que no es. Con la anterior, la lista escrita a mano del catálogo entero.
        /// </summary>
        internal static readonly IReadOnlyList<string> ElementTokens = new[]
        {
            "selective.cell.beamLength@1.2.3",
            "selective.cell.clear@1.2.3",
            "selective.cell.palletFront@1.2.3",
            "selective.cell.palletHeight@2.1.2",
            "selective.fondo.cabeceraDepth@2",
            "selective.fondo.palletDepth@2",
            "selective.fondo.separator@2",
            "selective.front.floorBeamRise@2.1",
            "selective.front.headerHeight@1.2",
            "selective.post.peralte@2",
        };

        /// <summary>Las mismas medidas, sin el elemento: las filas del catálogo.</summary>
        internal static IReadOnlyList<string> ElementRows { get; } = ElementTokens.Select(token => token.Substring(0, token.IndexOf('@'))).ToList();

        /// <summary>
        /// Los sí/no del rack y de sus familias (I-74 Lote 06, ADR-0058), en orden Ordinal, escritos a mano como los de arriba. La batería de las
        /// medidas no los recorre: un sí/no solo admite el nombre de una variable Sí/No; los suyos son los de <c>LinkedYesNoTests</c>.
        /// </summary>
        internal static readonly IReadOnlyList<string> YesNoTokens = new[]
        {
            "selective.dimensionsFrontal", // I-74 Lote 09 (ADR-0062 §6)
            "selective.dimensionsLateral",
            "selective.dimensionsPlanta",
            "selective.drawBasePlate",
            "selective.drawPallets",
            "selective.drawRackName",
            "selective.numberFronts",
            "selective.numberLevels",
            "selective.safety.parrillaFrontal",
            "selective.safety.parrillaLateral",
            "selective.safety.topeFrontal",
        };

        /// <summary>
        /// Los sí/no de un elemento: el larguero a piso del frente (I-74 Lote 06), y el tope y la parrilla de una casilla de la rejilla de
        /// seguridad (I-74 Lote 09, ADR-0062).
        /// </summary>
        internal static readonly IReadOnlyList<string> YesNoElementRows = new[]
        {
            "selective.front.floorBeam",
            "selective.safetyCell.parrilla",
            "selective.safetyCell.tope",
            "selective.safetyPostLevel.desviador", // I-74 Lote 18: un nivel del desviador de un poste
            "selective.segment.loaded", // I-74 Lote 10: «Con largueros» de un tramo
        };

        /// <summary>
        /// Las elecciones de una lista del rack y de sus familias (I-74 Lote 07, ADR-0059), en orden Ordinal, escritas a mano. La batería de
        /// las medidas no las recorre: una elección solo admite el nombre de una variable de su lista; las suyas son las de <c>LinkedChoiceTests</c>.
        /// </summary>
        internal static readonly IReadOnlyList<string> ChoiceTokens = new[]
        {
            "selective.dimensionStyle", // I-74 Lote 18: de la lista del dibujo; sus casos, en LinkedDimensionStyleTests
            "selective.dimensions",
            "selective.headerType", // I-74 Lote 18: el tipo de cabecera, que es de la estructura; sus casos, en LinkedHeaderTypeTests
            "selective.postProfile",
            "selective.safety.botaLado", // I-74 Lote 18: los lados y el lugar del tope; sus casos, en LinkedSafetyFieldTests
            "selective.safety.botaVariante",
            "selective.safety.desviadorLado",
            "selective.safety.desviadorVariante",
            "selective.safety.lateralVariante",
            "selective.safety.parrillaVariante",
            "selective.safety.topeContra",
            "selective.safety.topeDonde",
            "selective.safety.topeVariante",
        };

        /// <summary>Las elecciones de la seguridad del Lote 18: el lado de las botas, del protector lateral y del desviador, y el lugar del tope.</summary>
        internal static readonly IReadOnlyList<string> SafetyChoiceRows = new[]
        {
            "selective.safety.botaLado", "selective.safety.desviadorLado", "selective.safety.topeContra", "selective.safety.topeDonde",
            "selective.safetyPost.botaLado", "selective.safetyPost.lateralLado",
        };

        /// <summary>
        /// Las elecciones de un elemento: el larguero de la celda (I-74 Lote 07), su larguero trasero (Lote 12), los lados de su larguero (I-78)
        /// y el lado de las botas y del protector lateral de un poste (Lote 18), en orden Ordinal.
        /// </summary>
        internal static readonly IReadOnlyList<string> ChoiceElementRows = new[]
        {
            "selective.cell.backBeam", "selective.cell.beam", "selective.cell.beamSides", "selective.safetyPost.botaLado", "selective.safetyPost.lateralLado",
        };

        /// <summary>
        /// Los números sin unidad del rack y de sus familias (I-74 Lote 08, ADR-0060), en orden Ordinal, escritos a mano. La batería de las
        /// medidas no los recorre: su variable es de número, y una de longitud no los gobierna por su nombre; los suyos son los de
        /// <c>LinkedNumberTests</c>.
        /// </summary>
        internal static readonly IReadOnlyList<string> NumberTokens = new[]
        {
            "selective.fondos",
            "selective.safety.parrillaCantidad",
            "selective.textScale",
        };

        /// <summary>Los números del rack que todo Selectivo declara al abrirse, como sus sí/no: la escala de texto y los fondos (I-74 Lote 08).</summary>
        internal static readonly IReadOnlyList<string> NumberRackTokens = new[] { "selective.fondos", "selective.textScale" };

        /// <summary>Los números de un elemento: las tarimas por nivel de la celda, los frentes del fondo y los niveles del frente (I-74 Lote 08).</summary>
        internal static readonly IReadOnlyList<string> NumberElementRows = new[] { "selective.cell.palletCount", "selective.fondo.fronts", "selective.front.levels" };

        /// <summary>
        /// La longitud de un tramo del medio frente (I-74 Lote 10). Fuera de <see cref="ElementTokens"/>: el diseño de los casos no tiene un
        /// frente partido; sus casos están en <c>LinkedSegmentTests</c>.
        /// </summary>
        internal static readonly IReadOnlyList<string> SegmentLengthRows = new[] { "selective.segment.length" };

        /// <summary>
        /// El barandal adelante y atrás de cada poste (I-74 Lote 11). Fuera de <see cref="ElementTokens"/>: su lugar depende de la cabecera y
        /// de hasta dónde llega cada fondo; sus casos están en <c>LinkedRailingTests</c>.
        /// </summary>
        internal static readonly IReadOnlyList<string> RailingRows = new[] { "selective.post.railingBack", "selective.post.railingFront" };

        /// <summary>
        /// El peralte del larguero de cada celda (I-74 Lote 13). Fuera de <see cref="ElementTokens"/>: solo admite los peraltes de su larguero en
        /// el catálogo; sus casos están en <c>LinkedBeamPeralteTests</c>.
        /// </summary>
        internal static readonly IReadOnlyList<string> BeamPeralteRows = new[] { "selective.cell.beamPeralte" };

        /// <summary>Las filas del rack y de sus familias, medidas, sí/no, elecciones y números, en orden Ordinal: lo que <c>Ordered()</c> da.</summary>
        internal static IReadOnlyList<string> CatalogTokens { get; } =
            ProductionTokens.Concat(YesNoTokens).Concat(ChoiceTokens).Concat(NumberTokens).OrderBy(token => token, StringComparer.Ordinal).ToList();

        /// <summary>Las filas de un elemento, medidas, sí/no, elecciones y números, en orden Ordinal.</summary>
        internal static IReadOnlyList<string> CatalogElementRows { get; } =
            ElementRows.Concat(YesNoElementRows).Concat(ChoiceElementRows).Concat(NumberElementRows).Concat(SegmentLengthRows).Concat(RailingRows)
                .Concat(BeamPeralteRows).OrderBy(token => token, StringComparer.Ordinal).ToList();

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
                "selective.safety.parrillaAncho", LinkedPropertyDomain.Positive, SelectiveLinkedContext.Of(Catalog),
                Valid: 20.0, OtherValid: 30.0, OutOfDomain: 0.0, Frozen: 45.0,
                design => Pieza(design, ParrillaId).ParrillaFrente, authored => Pieza(authored, ParrillaId).ParrillaFrente,
                (design, value) => Pieza(design, ParrillaId).ParrillaFrente = value)
            {
                Familia = SelectiveSafetyDefaults.ParrillaType, Prepare = ConPieza(SelectiveSafetyDefaults.ParrillaType, ParrillaId),
            },
            // Las de un elemento. El congelado no es nunca lo que el rack nuevo trae, para que ninguna pase leyendo otro elemento en su lugar.
            new LinkedPropertyContractCase(
                "selective.cell.palletFront@1.2.3", LinkedPropertyDomain.Positive, SelectiveLinkedContext.Of(Catalog),
                Valid: 50.0, OtherValid: 60.0, OutOfDomain: 0.0, Frozen: 46.0,
                design => design.Bays[1].Levels[2].Pallet.Frente, authored => authored.Bays[1].Levels[2].Frente,
                (design, value) => design.Bays[1].Levels[2].Pallet.Frente = value),
            new LinkedPropertyContractCase(
                "selective.cell.palletHeight@2.1.2", LinkedPropertyDomain.Positive, SelectiveLinkedContext.Of(Catalog),
                Valid: 70.0, OtherValid: 90.0, OutOfDomain: 0.0, Frozen: 55.0,
                design => design.ExtraFondoBays[0][0].Levels[1].Pallet.Alto, authored => authored.ExtraFondoBays[0][0].Levels[1].Alto,
                (design, value) => design.ExtraFondoBays[0][0].Levels[1].Pallet.Alto = value) { Fondos = 2 },
            new LinkedPropertyContractCase(
                "selective.cell.beamLength@1.2.3", LinkedPropertyDomain.Positive, SelectiveLinkedContext.Of(Catalog),
                Valid: 110.0, OtherValid: 120.0, OutOfDomain: 0.0, Frozen: 130.0,
                design => design.Bays[1].Levels[2].BeamLengthOverride ?? 0.0, authored => authored.Bays[1].Levels[2].BeamLengthOverride,
                (design, value) => design.Bays[1].Levels[2].BeamLengthOverride = value),
            new LinkedPropertyContractCase(
                "selective.cell.clear@1.2.3", LinkedPropertyDomain.Positive, SelectiveLinkedContext.Of(Catalog),
                Valid: 80.0, OtherValid: 100.0, OutOfDomain: 0.0, Frozen: 62.0,
                design => design.Bays[1].Levels[2].ClearOverride ?? 0.0, authored => authored.Bays[1].Levels[2].ClearOverride,
                (design, value) => design.Bays[1].Levels[2].ClearOverride = value),
            new LinkedPropertyContractCase(
                "selective.fondo.palletDepth@2", LinkedPropertyDomain.Positive, SelectiveLinkedContext.Of(Catalog),
                Valid: 42.0, OtherValid: 54.0, OutOfDomain: 0.0, Frozen: 36.0,
                design => design.ExtraFondoDepths[0], authored => authored.ExtraFondoDepths[0],
                (design, value) => design.ExtraFondoDepths[0] = value) { Fondos = 2 },
            new LinkedPropertyContractCase(
                "selective.fondo.cabeceraDepth@2", LinkedPropertyDomain.Positive, SelectiveLinkedContext.Of(Catalog),
                Valid: 38.0, OtherValid: 44.0, OutOfDomain: 0.0, Frozen: 36.0,
                design => design.CabeceraFondoOverrides[1], authored => authored.CabeceraFondoOverrides[1],
                (design, value) => design.CabeceraFondoOverrides[1] = value) { Fondos = 2 },
            new LinkedPropertyContractCase(
                "selective.fondo.separator@2", LinkedPropertyDomain.Positive, SelectiveLinkedContext.Of(Catalog),
                Valid: 12.0, OtherValid: 16.0, OutOfDomain: 0.0, Frozen: 9.0,
                design => design.SeparatorLengths[1], authored => authored.SeparatorLengths[1],
                (design, value) => design.SeparatorLengths[1] = value) { Fondos = 3 },
            new LinkedPropertyContractCase(
                "selective.front.floorBeamRise@2.1", LinkedPropertyDomain.NonNegative, SelectiveLinkedContext.Of(Catalog),
                Valid: 8.0, OtherValid: 10.0, OutOfDomain: -1.0, Frozen: 6.0,
                design => design.ExtraFondoBays[0][0].FloorBeamRiseOverride ?? -1.0, authored => authored.ExtraFondoBays[0][0].FloorBeamRiseOverride,
                (design, value) => design.ExtraFondoBays[0][0].FloorBeamRiseOverride = value)
            {
                Fondos = 2, EntraEnElDespiece = false, Prepare = design => design.ExtraFondoBays[0][0].FloorBeam = true,
            },
            new LinkedPropertyContractCase(
                "selective.front.headerHeight@1.2", LinkedPropertyDomain.Positive, SelectiveLinkedContext.Of(Catalog),
                Valid: 300.0, OtherValid: 336.0, OutOfDomain: 0.0, Frozen: 360.0,
                design => design.Bays[1].HeightOverride ?? 0.0, authored => authored.Bays[1].HeightOverride,
                (design, value) => design.Bays[1].HeightOverride = value),
            new LinkedPropertyContractCase(
                "selective.post.peralte@2", LinkedPropertyDomain.Positive, SelectiveLinkedContext.Of(Catalog),
                Valid: 3.5, OtherValid: 4.0, OutOfDomain: 0.0, Frozen: 5.0,
                design => design.PostPeraltes[1], authored => authored.PostPeraltes[1],
                (design, value) =>
                {
                    while (design.PostPeraltes.Count < 2) design.PostPeraltes.Add(0.0);
                    design.PostPeraltes[1] = value;
                })
            {
                // Como el del rack: solo cuenta en el despiece con un frente partido; este empieza en su poste.
                Prepare = design =>
                {
                    design.Bays[1].Segments.Add(new SelectiveSegment { Length = 40.0, Loaded = true });
                    design.Bays[1].Segments.Add(new SelectiveSegment { Loaded = true });
                },
            },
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

        public static TheoryData<string> Elements => Data(ElementTokens);

        public static TheoryData<string> All => Data(ProductionTokens.Concat(ElementTokens).Concat(SyntheticTokens));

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
