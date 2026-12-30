using System;
using System.Linq;
using RackCad.Application.Catalogs;
using RackCad.Application.Catalogs.Validation;
using RackCad.Domain.Systems.FlowBed;
using Xunit;

namespace RackCad.Tests
{
    /// <summary>
    /// Runs the I-19 validator against the ACTUAL shipped catalog folder and pins its state, so a future edit
    /// that introduces a new duplicate, a dangling FK, a missing view or a silently dropped row fails the
    /// build. It also proves the <see cref="SeccionRoles"/> extraction did not change how secciones.csv splits.
    ///
    /// Known baseline: the distributed catalog has NO error and TWO warnings —
    ///   • UNRESOLVED_BLOCK_PIECE @ TARIMA_GENERICA (FRONTAL + LATERAL): a generic library-only block with no
    ///     commercial catalog row — expected and harmless.
    /// </summary>
    public class ShippedCatalogIntegrityTests
    {
        [Fact]
        public void ShippedCatalog_ValidatorReportsOnlyTheKnownBaseline()
        {
            var report = CatalogValidator.Validate(JsonRackCatalogProvider.FromBaseDirectory());

            // H05: TROQUEL_TOPE was defined twice (Poste and FlowBed) and that was the one accepted error.
            Assert.True(!report.Errors.Any(), report.Format());

            // Exactly two warnings: the generic TARIMA_GENERICA block in its two views.
            Assert.Equal(2, report.WarningCount);
            Assert.All(report.Warnings, warning => Assert.Equal("UNRESOLVED_BLOCK_PIECE", warning.Code));
            Assert.All(report.Warnings, warning => Assert.Contains("TARIMA_GENERICA", warning.Location));

            Assert.Equal(0, report.InfoCount);
            Assert.Equal(2, report.Issues.Count);
            Assert.True(report.IsValid(), report.Format());
        }

        [Fact]
        public void ShippedCatalog_StopPunchHasOneDefinition_ForThePostAndForTheRailOfTheBed()
        {
            // H05: one definition of the point; where it is on each piece is what connection-layout.csv says, and it does not move.
            var catalog = JsonRackCatalogProvider.FromBaseDirectory().Load();
            const string Point = TestCatalogIds.ConnectionPoints.StopPunch;

            var definition = Assert.Single(catalog.ConnectionPoints, p => string.Equals(p.Id, Point, StringComparison.OrdinalIgnoreCase));
            Assert.Equal("Poste", definition.Role); // the role every lookup already read: the list of the post keeps offering it

            var post = catalog.ConnectionLayout.FindConnectionLayout(catalog.Defaults.Post, Point, "LATERAL");
            var rail = catalog.ConnectionLayout.FindConnectionLayout(FlowBedDefaults.RailId, FlowBedDefaults.RailTopePoint, FlowBedDefaults.View);
            Assert.Equal((0.875, 2.1563), (post.LocalX, post.LocalY));
            Assert.Equal((0.5, 2.75), (rail.LocalX, rail.LocalY));
        }

        [Fact]
        public void ShippedCatalog_HasNoDanglingReferencesOrMissingViews()
        {
            var report = CatalogValidator.Validate(JsonRackCatalogProvider.FromBaseDirectory());

            foreach (var code in new[]
            {
                "INVALID_MENSULA_REF",
                "INVALID_CONNECTION_POINT_REF",
                "INVALID_LAYOUT_PIECE_REF",
                "MISSING_BLOCK_NAME",
                "MISSING_BLOCK_VIEW",
                "MISSING_LAYOUT_VIEW",
                "EMPTY_LAYOUT_FIELD",
                "DUPLICATE_BLOCK_KEY",
                "DUPLICATE_LAYOUT_KEY",
                "DUPLICATE_SECCION_ID",
                "DISCARDED_SECCION_ROW"
            })
            {
                Assert.True(!report.WithCode(code).Any(), code + " inesperado:\n" + report.Format());
            }
        }

        [Fact]
        public void ShippedSecciones_SplitByRoleIsUnchanged()
        {
            // Golden: the SeccionRoles extraction must load exactly the same typed lists as before.
            var catalog = JsonRackCatalogProvider.FromBaseDirectory().Load();

            Assert.Single(catalog.PostProfiles);
            Assert.Single(catalog.TrussProfiles);
            // I-18a (PB-0): the Owner appended LARGUERO_ESCALON_TROQUEL_REDONDO (rol LARGUERO) for Push Back,
            // taking the beam profiles from 3 to 4. Append-only; no existing row changed.
            // I-69: the Owner added four largueros (escalón invertido cal 14, escalón con ángulo, escalón invertido
            // con ángulo, tubo 1.9), taking the beam profiles from 4 to 8. Append-only; no existing row changed.
            Assert.Equal(8, catalog.BeamProfiles.Count);
            Assert.Single(catalog.SpacerProfiles);

            // I-78: the entrepaño of the mezzanine floor goes to its own list, and to none of the others.
            Assert.Equal("ENTREPANO_DE_LAMINA_CALIBRE_14", Assert.Single(catalog.FloorPanelProfiles).Id);
        }

        [Fact]
        public void ShippedSecciones_RawRowsAreLoadedAndNoneDiscarded()
        {
            var rows = JsonRackCatalogProvider.FromBaseDirectory().LoadSeccionRows();

            // I-18a (PB-0): +1 row for LARGUERO_ESCALON_TROQUEL_REDONDO (Push Back high-end beam).
            // I-69: +4 larguero rows from the Owner.
            // I-72: +2 rows from the Owner for the structural bolted cabecera (the CPS 3" post and the 1-1/2" angle),
            // both marked ESTRUCTURAL. The typed lists asserted in ShippedSecciones_SplitByRoleIsUnchanged do NOT
            // move: those two rows are routed to the structural lists (StructuralCatalogTests).
            // I-72 A-2: +2 ESTRUCTURAL rows for the CPS 4" post and the 2" angle.
            // I-78: +1 row from the Owner, the entrepaño of the mezzanine floor (rol ENTREPANO), routed to its own list.
            Assert.Equal(17, rows.Count);
            Assert.All(rows, row => Assert.True(SeccionRoles.IsRecognized(row.Rol), "rol no reconocido: " + row.Rol));
        }

        [Fact]
        public void ShippedCatalog_ExpectedManifestIsSelfConsistent()
        {
            var catalog = JsonRackCatalogProvider.FromBaseDirectory().Load();

            var manifest = CatalogBlockManifest.BuildExpected(catalog);

            var distinctBlockNames = catalog.Blocks
                .Select(block => block.BlockName)
                .Where(name => !string.IsNullOrWhiteSpace(name))
                .Distinct(StringComparer.OrdinalIgnoreCase)
                .Count();

            Assert.False(string.IsNullOrWhiteSpace(manifest.Fingerprint));
            Assert.Equal(distinctBlockNames, manifest.Blocks.Count);
            Assert.Empty(manifest.Compare(manifest)); // a library that matches the catalog has no findings.
        }
    }
}
