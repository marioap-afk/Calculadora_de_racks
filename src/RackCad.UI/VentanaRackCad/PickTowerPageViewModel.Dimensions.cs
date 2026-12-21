using System;
using System.Collections.Generic;
using System.Linq;
using RackCad.Application.ProjectVariables;
using RackCad.Application.Systems.Shared;
using RackCad.Domain.Systems.Shared;

namespace RackCad.UI.VentanaRackCad
{
    /// <summary>
    /// I-79 Lote 15: the dimensions of the views, as the other systems have them: «Cotas» says how many and «Mostrar cotas en» in which kinds of
    /// view, the front views of the sides, the cuts and the plans of the levels. Each one takes a variable, as in the Dinámico.
    /// </summary>
    public sealed partial class PickTowerPageViewModel
    {
        internal const string DimensionsHint =
            "Estándar: las de siempre. Mínimo: las medidas totales y la altura mayor. Detallado: además, cada frente, cada módulo en la planta y la elevación de cada nivel.";

        private IReadOnlyList<SelectiveChoiceItem> _dimensionChoices = Array.Empty<SelectiveChoiceItem>();

        /// <summary>«Cotas»: Ninguna, Mínimo, Estándar or Detallado, the words of the other systems.</summary>
        public IReadOnlyList<SelectiveChoiceItem> DimensionChoices => _dimensionChoices;

        /// <summary>«Cotas en la frontal»: the front views of the sides A and B.</summary>
        public bool DimensionsFrontal
        {
            get => Shows(DimensionViewKind.Frontal);
            set => ShowDimensionsIn(DimensionViewKind.Frontal, value);
        }

        /// <summary>«Cotas en los cortes».</summary>
        public bool DimensionsLateral
        {
            get => Shows(DimensionViewKind.Lateral);
            set => ShowDimensionsIn(DimensionViewKind.Lateral, value);
        }

        /// <summary>«Cotas en las plantas»: the plans of the levels.</summary>
        public bool DimensionsPlanta
        {
            get => Shows(DimensionViewKind.Planta);
            set => ShowDimensionsIn(DimensionViewKind.Planta, value);
        }

        public SelectiveLinkedFieldItem DimensionsFrontalLink => (_links.Beside(PickTowerLinkedProperties.DimensionsFrontal) as SelectiveElementFieldItem)?.Linked;

        public SelectiveLinkedFieldItem DimensionsLateralLink => (_links.Beside(PickTowerLinkedProperties.DimensionsLateral) as SelectiveElementFieldItem)?.Linked;

        public SelectiveLinkedFieldItem DimensionsPlantaLink => (_links.Beside(PickTowerLinkedProperties.DimensionsPlanta) as SelectiveElementFieldItem)?.Linked;

        public bool CanWriteDimensionsFrontal => _links.ByHand(PickTowerLinkedProperties.DimensionsFrontal);

        public bool CanWriteDimensionsLateral => _links.ByHand(PickTowerLinkedProperties.DimensionsLateral);

        public bool CanWriteDimensionsPlanta => _links.ByHand(PickTowerLinkedProperties.DimensionsPlanta);

        private static readonly string[] DimensionBoxes = { nameof(DimensionsFrontal), nameof(DimensionsLateral), nameof(DimensionsPlanta) };

        private static readonly string[] DimensionLinks =
        {
            nameof(DimensionsFrontalLink), nameof(DimensionsLateralLink), nameof(DimensionsPlantaLink),
        };

        private bool Shows(DimensionViewKind kind) => Draft != null && DimensionViewPolicy.Shows(Draft.DimensionViews, kind);

        private void ShowDimensionsIn(DimensionViewKind kind, bool value)
        {
            if (Shows(kind) != value) Write(rack => rack with { DimensionViews = DimensionViewPolicy.With(rack.DimensionViews, kind, value) });
        }

        // The list and the fields of the variables beside the boxes; from LinkFields.
        private void LinkDimensions()
        {
            _links.PlaceBeside(PickTowerLinkedProperties.DimensionsFrontal,
                _links.LinkBeside("kDimensionsFrontal", SelectiveEditorViewModel.YesNoLinkLabel, PickTowerLinkedProperties.DimensionsFrontal), nameof(DimensionsFrontalLink));
            _links.PlaceBeside(PickTowerLinkedProperties.DimensionsLateral,
                _links.LinkBeside("kDimensionsLateral", SelectiveEditorViewModel.YesNoLinkLabel, PickTowerLinkedProperties.DimensionsLateral), nameof(DimensionsLateralLink));
            _links.PlaceBeside(PickTowerLinkedProperties.DimensionsPlanta,
                _links.LinkBeside("kDimensionsPlanta", SelectiveEditorViewModel.YesNoLinkLabel, PickTowerLinkedProperties.DimensionsPlanta), nameof(DimensionsPlantaLink));
            OnPropertyChanged(nameof(CanWriteDimensionsFrontal));
            OnPropertyChanged(nameof(CanWriteDimensionsLateral));
            OnPropertyChanged(nameof(CanWriteDimensionsPlanta));

            var next = new[]
            {
                _links.WithVariable(new SelectiveChoiceItem("dims", "Cotas",
                        SelectiveChoiceOffers.DimensionLevels.Select(level => new SelectiveChoiceOption(level.Text, level.Label)).ToList(), Draft.Dimensions.ToString(), DimensionsHint,
                        value => Choose(() => Enum.TryParse<DimensionDetail>(value, out var detail) && Enum.IsDefined(detail)
                            ? Edit(rack => rack with { Dimensions = detail })
                            : "Elige el detalle de las cotas."), false),
                    "kDimensions", PickTowerLinkedProperties.Dimensions),
            };
            if (SelectiveChoiceItem.RefreshList(ref _dimensionChoices, next)) OnPropertyChanged(nameof(DimensionChoices));
        }

        // Another tower: none of the fields of the one before.
        private void ForgetDimensionLinks()
        {
            foreach (var name in DimensionLinks) OnPropertyChanged(name);
        }

        // After a change of the draft: the boxes show what it has.
        private void RaiseDimensionBoxes()
        {
            foreach (var name in DimensionBoxes) OnPropertyChanged(name);
        }
    }
}
