using System.Linq;
using RackCad.Application.Catalogs;
using RackCad.Application.RackFrames;
using RackCad.UI.RackFrames;
using Xunit;

namespace RackCad.UI.Tests
{
    /// <summary>
    /// I-72 INV-03 — the classic configurator of the cabecera, which Selectivo, Dinámico and Push Back open through
    /// «Personalizar» and which edits a formed loose cabecera, offers exactly the pieces of main: the shipped catalog
    /// now carries the structural pieces, and none of them may show up in its five selectors. The lists it reads and
    /// the selectors of the other editors are covered in the Core suite (FormedSelectorIdentityTests).
    /// </summary>
    public sealed class FormedSelectorIdentityUiTests
    {
        private const string OmegaPost = "POSTE_OMEGA_ATORNILLABLE_CON_TROQUEL_GOTA_DE_AGUA";
        private const string Travesano = "TRAVESANO_PARA_POSTE_OMEGA_DE_CINTA_CALIBRE_14";
        private const string BoltedBasePlate = "PLACA_BASE_DE_CABECERA_ATORNILLABLE_DE_PLACA_CALIBRE_3_16";

        [Fact]
        public void TheClassicConfiguratorOffersExactlyThePiecesOfMain()
        {
            var catalog = JsonRackCatalogProvider.FromBaseDirectory().Load();

            // The catalog under test does carry the structural pieces: the selectors are what keeps them out.
            Assert.NotEmpty(catalog.StructuralPostProfiles);
            Assert.NotEmpty(catalog.StructuralTrussProfiles);
            Assert.NotEmpty(catalog.StructuralBasePlates);

            var viewModel = new RackFrameConfiguratorViewModel(new HardcodedStandardRackFrameService().CreateDefault(), catalog);

            Assert.Equal(new[] { OmegaPost }, viewModel.PostProfileOptions.Select(option => option.Id));
            Assert.Equal(new[] { OmegaPost }, viewModel.ReinforcementProfileOptions.Select(option => option.Id));
            Assert.Equal(new[] { Travesano }, viewModel.HorizontalProfileOptions.Select(option => option.Id));
            Assert.Equal(new[] { Travesano }, viewModel.DiagonalProfileOptions.Select(option => option.Id));
            Assert.Equal(new[] { BoltedBasePlate }, viewModel.BasePlateOptions.Select(option => option.Id));
        }
    }
}
