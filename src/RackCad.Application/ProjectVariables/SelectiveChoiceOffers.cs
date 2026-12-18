using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using RackCad.Application.Catalogs;
using RackCad.Application.RackFrames;
using RackCad.Application.Systems.Dynamic;
using RackCad.Application.Systems.Selective;
using RackCad.Domain.RackFrames;
using RackCad.Domain.Systems.Selective;
using RackCad.Domain.Systems.Shared;

namespace RackCad.Application.ProjectVariables
{
    /// <summary>One option of a list: the text a variable stores and the words the window shows (I-74 Lote 07, ADR-0059).</summary>
    public sealed record ChoiceOption(string Text, string Label);

    /// <summary>
    /// The options of each list of the Selectivo, and whether a rack takes one (I-74 Lote 07, ADR-0059 §5).
    ///
    /// <para>
    /// The descriptors only move a value; what an option MEANS in a rack is said here, in one place, as the domains of the measures are said in
    /// <see cref="LinkedPropertyDomains"/>. A list of the catalog offers its ids; the levels of dimensions are the names of
    /// <see cref="DimensionDetail"/>. A rack takes an option only when the choice offers it there, as by hand: a larguero of the catalog, a
    /// post of a FORMED cabecera (a structural one does not link its post, <see cref="Systems.Selective.SelectiveFormedOnlyBinding"/>), a
    /// variant of that family (and of a tope that goes on its posts). Anything else is not written: a variant of another family would make the
    /// rack lose the one it has.
    /// </para>
    /// </summary>
    public static class SelectiveChoiceOffers
    {
        /// <summary>The levels of dimensions: the name of <see cref="DimensionDetail"/> and the words of the window.</summary>
        public static IReadOnlyList<ChoiceOption> DimensionLevels { get; } = new[]
        {
            new ChoiceOption(nameof(DimensionDetail.None), "Ninguna"),
            new ChoiceOption(nameof(DimensionDetail.Minimal), "Mínimo"),
            new ChoiceOption(nameof(DimensionDetail.Standard), "Estándar"),
            new ChoiceOption(nameof(DimensionDetail.Detailed), "Detallado"),
        };

        /// <summary>The options of the list of <paramref name="type"/>, in the order of its list in the window; empty for a type that is not a list.</summary>
        public static IReadOnlyList<ChoiceOption> Options(VariableType type, RackCatalog catalog)
        {
            switch (type)
            {
                case VariableType.ChoiceDimensions:
                    return DimensionLevels;
                case VariableType.ChoiceBeam:
                    return Ordered(catalog?.BeamProfiles);
                case VariableType.ChoicePost:
                    return Ordered(RackHeaderPosts.For(catalog, FrameConstruction.Formed));
                case VariableType.ChoiceRoller:
                    return Ordered(DynamicBedRules.Rollers(catalog));
                case VariableType.ChoiceSide:
                    return SafetySides.Options;
                case VariableType.ChoiceBeds:
                    return PushBackBeds.Options;
                case VariableType.ChoiceBeamSides:
                    return SelectiveBeamSidesOptions.Options;
                case VariableType.ChoiceTopeWhere:
                    return TopePositions.WhereOptions;
                case VariableType.ChoiceTopeAgainst:
                    return TopePositions.AgainstOptions;
                case VariableType.ChoiceHeaderType:
                    return HeaderTypes.Options;
                case VariableType.ChoiceProfile:
                    return StructuralProfiles.Options;
                case VariableType.ChoiceBedType:
                    return CamaBedTypes.Options;
                case VariableType.ChoiceCabeceraTemplate:
                    return CabeceraTemplateOptions.Options;
                case VariableType.ChoiceBasePlate:
                    return Ordered((catalog?.BasePlates ?? Enumerable.Empty<BasePlateCatalogEntry>()).Concat(catalog?.StructuralBasePlates ?? Enumerable.Empty<BasePlateCatalogEntry>()));
                case var fixedList when CantileverChoices.Of(fixedList) is { } options:
                    return options;
                default:
                    var family = FamilyOf(type);
                    return family == null
                        ? Array.Empty<ChoiceOption>()
                        : SelectiveSafetyFamilies.VariantsOfType(catalog?.SafetyElements, family)
                            .Where(variant => !string.IsNullOrWhiteSpace(variant?.Id))
                            .Select(variant => new ChoiceOption(variant.Id.Trim(), variant.Label))
                            .ToList();
            }
        }

        /// <summary>The same, with the styles of the drawing of <paramref name="context"/> for the list «Estilo de cota» (I-74 Lote 18).</summary>
        public static IReadOnlyList<ChoiceOption> OptionsIn(VariableType type, SelectiveLinkedContext context)
            => type == VariableType.ChoiceDimensionStyle ? DrawingDimensionStyles.Options(context?.DimensionStyles) : Options(type, context?.Products);

        /// <summary>The words of an option («Estándar», the name of a larguero); the text itself when the list does not have it.</summary>
        public static string Label(VariableType type, string text, RackCatalog catalog)
            => Options(type, catalog).FirstOrDefault(option => ChoiceCodes.Same(option.Text, text))?.Label ?? text;

        /// <summary>
        /// Why <paramref name="text"/> is not an option of the list of <paramref name="type"/>: ««FOO» no es una opción de la lista «Cotas».»;
        /// null when it is one, or when the list is not known here (a list of the catalog without the products).
        /// </summary>
        public static string NotAnOption(VariableType type, RackCatalog products, string text)
        {
            var options = Options(type, products);
            if (options.Count == 0 || options.Any(option => ChoiceCodes.Same(option.Text, text))) return null;
            return "«" + (text ?? string.Empty).Trim() + "» no es una opción de la lista «" + VariableTypes.ListName(type) + "».";
        }

        /// <summary>The same, with the styles of the drawing of <paramref name="context"/>: «El dibujo no tiene el estilo de cota «X».».</summary>
        internal static string NotAnOptionIn(VariableType type, SelectiveLinkedContext context, string text)
            => type != VariableType.ChoiceDimensionStyle ? NotAnOption(type, context?.Products, text)
                : DrawingDimensionStyles.Missing(context?.DimensionStyles, text) is { } missing ? char.ToUpperInvariant(missing[0]) + missing.Substring(1) + "." : null;

        /// <summary>The safety family of the list of a variant; null for any other type.</summary>
        public static string FamilyOf(VariableType type)
            => type switch
            {
                VariableType.ChoiceTopeVariant => SelectiveSafetyDefaults.TopeType,
                VariableType.ChoiceParrillaVariant => SelectiveSafetyDefaults.ParrillaType,
                VariableType.ChoiceBotaVariant => SelectiveSafetyDefaults.BotaType,
                VariableType.ChoiceLateralVariant => SelectiveSafetyDefaults.LateralType,
                VariableType.ChoiceDesviadorVariant => SelectiveSafetyDefaults.DesviadorType,
                _ => null,
            };

        /// <summary>
        /// Why a rack of <paramref name="construction"/> does not take <paramref name="value"/> for a choice of <paramref name="type"/>; null
        /// when it does. Without products only the levels of dimensions can be judged: nothing of the catalog is written blind.
        /// </summary>
        internal static string Refusal(VariableType type, RackCatalog products, FrameConstruction construction, double? value)
        {
            if (!value.HasValue || !ChoiceCodes.TryText(value.Value, out var text))
            {
                return "no es una opción de la lista «" + VariableTypes.ListName(type) + "»";
            }

            if (type == VariableType.ChoiceDimensions)
            {
                return DimensionLevels.Any(level => ChoiceCodes.Same(level.Text, text)) ? null : "«" + text + "» no es un nivel de cotas";
            }

            if (type == VariableType.ChoiceSide)
            {
                return SafetySides.Refusal(value.Value)?.TrimEnd('.');
            }

            if (type == VariableType.ChoiceDimensionStyle)
            {
                return null; // it is of the drawing, not of the products: judged where its styles are known (DrawingDimensionStyles)
            }

            if (type == VariableType.ChoiceHeaderType)
            {
                return HeaderTypes.Refusal(value.Value, text, products);
            }

            if (type == VariableType.ChoiceBeds)
            {
                return PushBackBeds.Of(value.Value).HasValue ? null : "«" + text + "» no es una opción de la lista «" + VariableTypes.ListName(type) + "»";
            }

            if (type == VariableType.ChoiceBeamSides)
            {
                return SelectiveBeamSidesOptions.Of(value.Value).HasValue ? null : "«" + text + "» no es una opción de la lista «" + VariableTypes.ListName(type) + "»";
            }

            if (CantileverChoices.Of(type) is { } fixedList)
            {
                return fixedList.Any(option => ChoiceCodes.Same(option.Text, text)) ? null : "«" + text + "» no es una opción de la lista «" + VariableTypes.ListName(type) + "»";
            }

            if (type == VariableType.ChoiceBedType)
            {
                return CamaBedTypes.Of(value.Value).HasValue ? null : "«" + text + "» no es una opción de la lista «" + VariableTypes.ListName(type) + "»";
            }

            if (type == VariableType.ChoiceCabeceraTemplate)
            {
                return CabeceraTemplateOptions.ConstructionOf(text).HasValue ? null : "«" + text + "» no es una opción de la lista «" + VariableTypes.ListName(type) + "»";
            }

            if (type == VariableType.ChoiceProfile)
            {
                return StructuralProfiles.Refusal(text);
            }

            if (products == null)
            {
                return "el catálogo de productos no se pudo leer, y no se puede comprobar «" + text + "»";
            }

            switch (type)
            {
                case VariableType.ChoiceBeam:
                    return (products.BeamProfiles ?? Enumerable.Empty<BeamProfileCatalogEntry>()).Any(beam => ChoiceCodes.Same(beam?.Id, text))
                        ? null
                        : "el larguero «" + text + "» no está en el catálogo";
                case VariableType.ChoicePost:
                    if (HeaderConstructionRules.For(construction).IsStructural)
                    {
                        return "el rack es de cabecera estructural: su poste no se vincula, porque de él sale el peralte";
                    }

                    return RackHeaderPosts.For(products, construction).Any(post => ChoiceCodes.Same(post?.Id, text))
                        ? null
                        : "el poste «" + text + "» no es uno de los postes formados del catálogo";
                case VariableType.ChoiceBasePlate:
                    var structural = HeaderConstructionRules.For(construction).IsStructural;
                    return (structural ? products.StructuralBasePlates : products.BasePlates).FindBasePlate(text) != null
                        ? null
                        : "la placa base «" + text + "» no es de una cabecera " + (structural ? "estructural" : "formada");
                case VariableType.ChoiceRoller:
                    return DynamicBedRules.Rollers(products).Any(roller => ChoiceCodes.Same(roller.Id, text)) ? null : "el rodillo «" + text + "» no está en el catálogo";
                default:
                    var family = FamilyOf(type);
                    if (family == null)
                    {
                        return "no es una elección que esta versión conozca";
                    }

                    if (!SelectiveSafetyFamilies.VariantsOfType(products.SafetyElements, family).Any(variant => ChoiceCodes.Same(variant?.Id, text)))
                    {
                        return "«" + text + "» no es una " + VariableTypes.ListName(type).ToLowerInvariant() + " del catálogo";
                    }

                    return type == VariableType.ChoiceTopeVariant && !HeaderConstructionRules.For(construction).TopeFits(products, text)
                        ? "el tope «" + text + "» no va en los postes de una cabecera estructural"
                        : null;
            }
        }

        /// <summary>
        /// The peralte a larguero of <paramref name="beamId"/> takes over <paramref name="peralte"/>: the same one when the catalog admits it
        /// (or declares none), else the first one it admits, as the list of the cell does by hand. Null when it keeps it.
        /// </summary>
        internal static double? PeralteFor(RackCatalog products, string beamId, double peralte)
        {
            var beam = products?.BeamProfiles?.FirstOrDefault(entry => ChoiceCodes.Same(entry?.Id, beamId));
            var allowed = PeralteList.Parse(beam?.Peraltes);
            return allowed.Count == 0 || allowed.Any(p => Shown(p) == Shown(peralte)) ? (double?)null : allowed[0];
        }

        /// <summary>
        /// The words of an option that is not of the catalog of products: a level of dimensions, a side, the beds of a cell, a structural profile.
        /// Null for any other text: the ones of that catalog need it.
        /// </summary>
        internal static string FixedLabel(string text)
            => DimensionLevels.Concat(SafetySides.Options).Concat(PushBackBeds.Options).Concat(TopePositions.WhereOptions).Concat(TopePositions.AgainstOptions).Concat(HeaderTypes.Options)
                .Concat(CantileverChoices.All).Concat(CamaBedTypes.Options).Concat(CabeceraTemplateOptions.Options).Concat(SelectiveBeamSidesOptions.Options)
                .FirstOrDefault(option => ChoiceCodes.Same(option.Text, text))?.Label ?? StructuralProfiles.LabelOf(text);

        /// <summary>The text of the level of dimensions stored as <paramref name="stored"/> (the clamp of the document: anything else is «None»).</summary>
        internal static string DimensionsText(int? stored)
            => (stored is int value && value >= (int)DimensionDetail.None && value <= (int)DimensionDetail.Detailed ? (DimensionDetail)value : DimensionDetail.None)
                .ToString();

        /// <summary>The level of dimensions of an option; null for a text that is not one.</summary>
        internal static DimensionDetail? DimensionsOf(string text)
            => DimensionLevels.Any(level => ChoiceCodes.Same(level.Text, text)) && Enum.TryParse<DimensionDetail>(text.Trim(), true, out var detail)
                ? detail
                : (DimensionDetail?)null;

        // One per id, ordered by its label: the classic list (UiSupport.ToOptions), as the editor offers it.
        private static IReadOnlyList<ChoiceOption> Ordered<T>(IEnumerable<T> entries) where T : CatalogEntryBase
            => (entries ?? Enumerable.Empty<T>())
                .Where(entry => entry != null && !string.IsNullOrWhiteSpace(entry.Id))
                .GroupBy(entry => entry.Id.Trim(), StringComparer.OrdinalIgnoreCase)
                .Select(group => group.First())
                .OrderBy(entry => entry.Label, StringComparer.CurrentCultureIgnoreCase)
                .Select(entry => new ChoiceOption(entry.Id.Trim(), entry.Label))
                .ToList();

        private static string Shown(double value) => value.ToString("0.###", CultureInfo.InvariantCulture);
    }
}
