using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;
using System.Text.RegularExpressions;
using RackCad.Application.Bom;
using RackCad.Application.Catalogs;
using RackCad.Application.Persistence;
using RackCad.Application.ProjectVariables;
using RackCad.Application.RackFrames;
using RackCad.Application.Systems.PickTower;
using RackCad.Application.Systems.Shared;
using RackCad.Application.VentanaRackCad;
using RackCad.Domain.RackFrames;
using RackCad.Domain.Systems.PickTower;
using RackCad.Domain.Systems.Shared;
using Xunit;

namespace RackCad.Tests
{
    /// <summary>What the tests of a tower share: the catalog of the repository and a tower with every field away from its default.</summary>
    internal static class PickTowerTestKit
    {
        // The pieces of round troquel the Owner adds with docs/guias/piezas-troquel-redondo.md (Lote 11) and that have not come yet: the omega
        // post and the tube. His three largueros came in Lote 13 (D-142), and the tests see them as the catalog has them.
        private static readonly Regex Coming = new Regex(
            "(^|,)(POSTE_OMEGA_ATORNILLABLE_CON_TROQUEL_REDONDO|LARGUERO_TUBO_1_9_TROQUEL_REDONDO),", RegexOptions.Compiled);

        private static readonly Lazy<RackCatalog> Loaded = new Lazy<RackCatalog>(() => Load(_ => { }));

        /// <summary>The catalog of the repository without those pieces, so that adding them changes no test.</summary>
        internal static RackCatalog Catalog => Loaded.Value;

        /// <summary>The same catalog, from a copy of its files that <paramref name="change"/> may change first.</summary>
        internal static RackCatalog Load(Action<string> change)
        {
            var folder = Path.Combine(Path.GetTempPath(), "rackcad-i79-" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(folder);
            try
            {
                foreach (var file in Directory.EnumerateFiles(CatalogDirectory.Resolve())) File.Copy(file, Path.Combine(folder, Path.GetFileName(file)));
                foreach (var name in new[] { "secciones.csv", "blocks.csv", "connection-layout.csv" })
                {
                    var rows = File.ReadAllLines(Path.Combine(folder, name), Encoding.Latin1);
                    if (rows.Any(Coming.IsMatch)) File.WriteAllLines(Path.Combine(folder, name), rows.Where(row => !Coming.IsMatch(row)), Encoding.Latin1);
                }

                change(folder);
                return new JsonRackCatalogProvider(folder).Load();
            }
            finally
            {
                Directory.Delete(folder, recursive: true);
            }
        }

        internal static PickTowerBed PushBack(int pallets) => new PickTowerBed(PickTowerBedKind.PushBack, pallets);

        internal static PickTowerBed Dynamic(int pallets) => new PickTowerBed(PickTowerBedKind.Dynamic, pallets);

        internal static PickTowerBed Floor(int pallets) => new PickTowerBed(PickTowerBedKind.Floor, pallets);

        /// <summary>
        /// Three fronts (one with its own width, an aisle and a blank one), the four kinds of load, a bed that crosses from B, a tunnel across,
        /// two depths and two heights of «Avanzado» and a floor in its aisle. It has no errors.
        /// </summary>
        internal static PickTowerRack Full() => new PickTowerRack
        {
            Name = "Torre Norte",
            Construction = FrameConstruction.Formed,
            PostId = "POSTE_OMEGA_ATORNILLABLE_CON_TROQUEL_GOTA_DE_AGUA",
            Height = 252,
            IsHeightCalculated = true,
            HeadersA = 2,
            HeadersB = 3,
            HeaderDepth = 42,
            SeparatorDepth = 24,
            HasTunnel = true,
            TunnelWidth = 260,
            TunnelClear = 90,
            TunnelBeam = 12,
            CrossTunnelBeam = 10,
            UpperHeaderDepth = 44,
            ModuleDepths = new[] { new PickTowerModuleDepth(0, 48), new PickTowerModuleDepth(4, 50) },
            HeaderHeights = new[]
            {
                new PickTowerHeaderHeight(new PickTowerHeaderKey(2, PickTowerHeaderZone.A, 1), 300), new PickTowerHeaderHeight(new PickTowerHeaderKey(2, PickTowerHeaderZone.B, 3), 276),
            },
            PalletFront = 41,
            PalletDepth = 36,
            PalletHeight = 58,
            FrontWidth = 50,
            Levels = new[] { 110.0, 200.0 },
            Fronts = new[]
            {
                new PickTowerFront(PickTowerFrontUse.Loaded, 96, new[]
                {
                    new PickTowerCell(Floor(2), Floor(1), null), new PickTowerCell(Dynamic(3), PushBack(4), null), PickTowerCell.Crossing(5, loadedAtB: true),
                }),
                new PickTowerFront(PickTowerFrontUse.Aisle, null, new[] { PickTowerCell.Empty, PickTowerCell.Empty, PickTowerCell.Empty }),
                new PickTowerFront(PickTowerFrontUse.Blank, null, new[] { PickTowerCell.Empty, PickTowerCell.Empty, PickTowerCell.Empty }),
            },
            CrossTunnels = new[] { new PickTowerCrossTunnel(PickTowerSide.B, 1, 2) },
            Floors = new PickTowerFloors
            {
                IsOn = true,
                Elevations = new double?[] { 114 },
                Without = new[] { new PickTowerFloorCell(2, 2) },
                BeamPeralte = 5,
                EdgeBeamId = "LARGUERO_ESCALON_CAL14_3_REMACHES",
                InnerBeamId = "LARGUERO_ESCALON_CON_ANGULO_3_REMACHES",
                Joists = 2,
                Deck = PickTowerDeck.Sheet,
                Rails = 2,
                RailHeight = 42,
            },
            DrawPallets = false,
        };

        /// <summary><see cref="Full"/> with headers of a type, as the page leaves it: with the largueros that go on its post.</summary>
        internal static PickTowerRack FullOf(FrameConstruction construction) =>
            PickTowerPosts.WithBeamsThatGo(PickTowerEditing.WithConstruction(Full(), construction), Catalog);

        /// <summary><see cref="Full"/> with what a tower has only sometimes (Lotes 8 and 9): a cabecera template of the drawing, a field of a variable and safety elements.</summary>
        /// <summary>
        /// Every field away from its default. Lote 16: <paramref name="withSteel"/> false leaves the steel of the tunnels off, for the views whose dimensions were pinned before
        /// there was steel; it has tests of its own.
        /// </summary>
        internal static PickTowerRack Everything(bool withSteel = true)
        {
            // Lote 15: its width follows its pallet, which a variable gives, and its derived posts are alone.
            var rack = Full() with
            {
                CabeceraTemplate = Template(FrameConstruction.Formed, eachPostHeight: true), Safety = PickTowerSafetyRules.Defaults(Catalog), IsFrontWidthCalculated = true,
                DerivedPostReinforced = false, Dimensions = DimensionDetail.Detailed, DimensionViews = DimensionViewVisibility.Frontal | DimensionViewVisibility.Planta,
                Steel = withSteel ? Steel : PickTowerSteel.Off, // Lote 16
            };
            var draft = new PickTowerDraftEditor(rack);
            Assert.True(VariableId.TryParse(G8ContractTestSupport.IdA, out var variable));
            Assert.Null(draft.Run(() => draft.SetSource(new[] { PickTowerLinkedProperties.PalletFront }, LinkedPropertyEditState.Reference(1.0, variable), 41, "V")));
            Assert.Equal(49, draft.Rack.FrontWidth);
            return draft.Rack;
        }

        /// <summary>Lote 16: steel for the tunnels with every field of it away from its default, and of each tunnel across in one of the two.</summary>
        internal static PickTowerSteel Steel => new PickTowerSteel
        {
            IsOn = true,
            Support = PickTowerTunnelSupport.EdgeBeams,
            Frame = PickTowerSteelKit.Central,
            Beam = PickTowerSteelKit.EdgeBeam,
            Measure = PickTowerTunnelMeasure.InsideFrames,
            InsideWidth = 250,
            Ties = 4,
            Tie = PickTowerSteelKit.Tie,
            UnderTransfer = PickTowerTransferClear.Lower,
            Cross = new[]
            {
                new PickTowerCrossSteel { Frame = PickTowerSteelKit.Cross, Transfer = PickTowerSteelKit.Transfer, Ties = 2, Tie = PickTowerSteelKit.Tie, Joint = PickTowerTransferJoint.Coped, Tip = PickTowerSteelKit.Tip },
                new PickTowerCrossSteel { Transfer = PickTowerSteelKit.Transfer, Joint = PickTowerTransferJoint.Web },
            },
        };

        /// <summary>A cabecera template of the drawing, 240" tall.</summary>
        internal static DrawingCabeceraTemplate Template(FrameConstruction construction, bool eachPostHeight, double height = 240, string id = "T-1", string name = "Cabecera A")
            => new DrawingCabeceraTemplate
            {
                Id = id,
                Name = name,
                EachPostHeight = eachPostHeight,
                Cabecera = construction == FrameConstruction.Formed ? SelectiveTemplateFixtures.Recipe(height) : SelectiveTemplateFixtures.Structural(height),
            };

        internal static void AssertSame(PickTowerRack expected, PickTowerRack actual)
        {
            Assert.Equal(expected.ValueLinks, actual.ValueLinks);
            Assert.Equal(expected.CabeceraTemplate == null, actual.CabeceraTemplate == null);
            if (expected.CabeceraTemplate != null)
            {
                Assert.Equal((expected.CabeceraTemplate.Id, expected.CabeceraTemplate.Name), (actual.CabeceraTemplate.Id, actual.CabeceraTemplate.Name));
                Assert.True(DrawingCabeceraTemplates.SameVersion(expected.CabeceraTemplate, actual.CabeceraTemplate));
            }

            Assert.Equal(System.Text.Json.JsonSerializer.Serialize(expected.Safety.Select(SafetySelectionDocument.From)),
                System.Text.Json.JsonSerializer.Serialize(actual.Safety.Select(SafetySelectionDocument.From)));

            // The lists first, by value; then the rest of the record, every property of it.
            Assert.Equal(expected.ModuleDepths, actual.ModuleDepths);
            Assert.Equal(expected.HeaderHeights, actual.HeaderHeights);
            Assert.Equal(expected.Levels, actual.Levels);
            Assert.Equal(expected.Fronts, actual.Fronts);
            Assert.Equal(expected.CrossTunnels, actual.CrossTunnels);
            Assert.Equal(expected, actual with
            {
                ModuleDepths = expected.ModuleDepths, HeaderHeights = expected.HeaderHeights, Levels = expected.Levels, Fronts = expected.Fronts, CrossTunnels = expected.CrossTunnels,
                ValueLinks = expected.ValueLinks, CabeceraTemplate = expected.CabeceraTemplate, Safety = expected.Safety,
            });
        }
    }

    /// <summary>
    /// I-79 (Lotes 4 and 7, ADR-0073 and ADR-0076): the tower as a saved rack. Its document goes there and back with every field, its names on disk
    /// are frozen, a document it cannot trust is never read, every view carries the same envelope but for its view, an independent copy renames the
    /// tower inside, and the window quotes it once.
    /// </summary>
    public class PickTowerDesignTests
    {
        private static PickTowerRack Full() => PickTowerTestKit.Full();

        private static JsonObject Wrapper(string designJson) => JsonNode.Parse(designJson)!.AsObject();

        /// <summary>The design of a tower as the test versions of Lotes 4 to 6 wrote it: one cross-section, with the fronts as a number.</summary>
        internal const string FirstSchemaJson = """
            {
              "SchemaVersion": "2.0",
              "Kind": "PickTower",
              "PickTower": {
                "SchemaVersion": "1.0", "Name": "Torre 1", "Fronts": 34, "FrontWidth": 48, "LoadHeight": 48, "LeftBlockDepth": 196, "TunnelWidth": 292,
                "TunnelClearHeight": 86.6, "TunnelBeamDepth": 21, "RightBlockDepth": 196, "HeaderDepth": 40, "BeamHeaderDepth": 48,
                "Levels": [
                  { "Elevation": 0, "PositionDepth": 38, "Left": { "Type": "PickCell", "Positions": 5 }, "Right": { "Type": "PickCell", "Positions": 5 } },
                  { "Elevation": 107.6, "PositionDepth": 38, "Left": { "Type": "PushBack", "Positions": 9 }, "Right": { "Type": "PushBack", "Positions": 9 } }
                ]
              }
            }
            """;

        // ------------------------------------------------------------------ the document

        [Fact]
        public void TheTowerGoesThereAndBackWithEveryField()
        {
            foreach (var rack in new[] { Full(), PickTowerExample.Create(), PickTowerTestKit.Everything() })
            {
                Assert.DoesNotContain(PickTowerRules.Check(rack), issue => issue.IsError);
                var json = PickTowerDesign.JsonOf(rack);
                var project = PickTowerDesign.Read(json);

                Assert.Equal(RackSystemKind.PickTower, project.Kind);
                PickTowerTestKit.AssertSame(rack, project.PickTower);

                // And again, from what was read: the same bytes.
                Assert.Equal(json, PickTowerDesign.JsonOf(project.PickTower, project));
            }
        }

        [Fact]
        public void ATowerSavedBeforeItsHeightWasCalculatedOpensAsItWas()
        {
            // Lote 8: what a tower of Lote 7 does not say is what it did: its height by hand, and one beam for every tunnel.
            Assert.Equal(Full().Height, PickTowerHeights.Calculated(Full()));
            var wrapper = Wrapper(PickTowerDesign.JsonOf(Full()));
            var tower = wrapper["PickTower"]!.AsObject();
            tower.Remove("IsHeightCalculated");
            tower.Remove("CrossTunnelBeam");
            var read = PickTowerDesign.Read(wrapper.ToJsonString()).PickTower;
            Assert.Equal((252.0, false, 12.0, 12.0), (read.Height, read.IsHeightCalculated, read.TunnelBeam, read.CrossTunnelBeam));
            Assert.Same(read, PickTowerHeights.Settled(read));
            Assert.DoesNotContain("IsHeightCalculated", PickTowerDesign.JsonOf(read)); // and by hand it is not written
        }

        [Fact]
        public void ATowerSavedBeforeLote15OpensAsItWasDrawnAndANewOneHasTheRule()
        {
            // A tower of Lote 14 says neither: its derived posts stay alone and its width as written, so opening and drawing it again changes nothing.
            var wrapper = Wrapper(PickTowerDesign.JsonOf(Full()));
            var tower = wrapper["PickTower"]!.AsObject();
            Assert.True((bool)tower["DerivedPostReinforced"]!);
            Assert.False(tower.ContainsKey("IsFrontWidthCalculated")); // Full has its width by hand
            tower.Remove("DerivedPostReinforced");
            var read = PickTowerDesign.Read(wrapper.ToJsonString()).PickTower;
            Assert.Equal((false, false, 50.0), (read.DerivedPostReinforced, read.IsFrontWidthCalculated, read.FrontWidth));
            Assert.Same(read, PickTowerWidths.Settled(read));
            var json = PickTowerDesign.JsonOf(read);
            Assert.DoesNotContain("DerivedPostReinforced", json);
            Assert.DoesNotContain("IsFrontWidthCalculated", json);

            // A new tower has the rule of the Owner: reinforced, and the front of its pallet and 8 in.
            var example = PickTowerExample.Create();
            Assert.Equal((true, true, 48.0, 40.0), (example.DerivedPostReinforced, example.IsFrontWidthCalculated, example.FrontWidth, example.PalletFront));
            var saved = Wrapper(PickTowerDesign.JsonOf(example))["PickTower"]!;
            Assert.Equal((true, true), ((bool)saved["DerivedPostReinforced"]!, (bool)saved["IsFrontWidthCalculated"]!));
        }

        [Fact]
        public void EveryFieldOfTheTowerHasItsPlaceInTheDocument()
        {
            // A field added to the tower and forgotten in the document would be dropped on save: this is the alarm. When it fails, add the field to
            // PickTowerDocument (its name on disk is FROZEN from then on) and to PickTowerTestKit.Full, away from its default.
            static string[] Settable(Type type) => type.GetProperties(BindingFlags.Public | BindingFlags.Instance)
                .Where(property => property.SetMethod != null).Select(property => property.Name).OrderBy(name => name, StringComparer.Ordinal).ToArray();

            // The links and the safety have on disk the name they have in every system.
            Assert.Equal(Settable(typeof(PickTowerRack)).Select(name => name == "ValueLinks" ? "PropertyValues" : name == "Safety" ? "SafetySelections" : name).Concat(new[] { "ExtensionData", "SchemaVersion" }).OrderBy(n => n, StringComparer.Ordinal),
                Settable(typeof(PickTowerDocument)));
            Assert.Equal(Settable(typeof(PickTowerModuleDepth)), Settable(typeof(PickTowerModuleDepthDocument)));
            Assert.Equal(Settable(typeof(PickTowerHeaderHeight)).Where(name => name != "Header").Concat(Settable(typeof(PickTowerHeaderKey))).OrderBy(name => name, StringComparer.Ordinal),
                Settable(typeof(PickTowerHeaderHeightDocument)));
            Assert.Equal(Settable(typeof(PickTowerCrossTunnel)), Settable(typeof(PickTowerCrossTunnelDocument)));
            Assert.Equal(Settable(typeof(PickTowerFloors)), Settable(typeof(PickTowerFloorsDocument)));
            Assert.Equal(Settable(typeof(PickTowerFloorCell)), Settable(typeof(PickTowerFloorCellDocument)));
            Assert.Equal(Settable(typeof(PickTowerFront)), Settable(typeof(PickTowerFrontDocument)));
            Assert.Equal(Settable(typeof(PickTowerCell)), Settable(typeof(PickTowerCellDocument)));
            Assert.Equal(Settable(typeof(PickTowerBed)), Settable(typeof(PickTowerBedDocument)));
            Assert.Equal(Settable(typeof(PickTowerThroughBed)), Settable(typeof(PickTowerThroughDocument)));
            Assert.Equal(Settable(typeof(PickTowerSteel)), Settable(typeof(PickTowerSteelDocument)));
            Assert.Equal(Settable(typeof(PickTowerCrossSteel)), Settable(typeof(PickTowerCrossSteelDocument)));
            Assert.Equal(Settable(typeof(PickTowerFrameChoice)), Settable(typeof(PickTowerFrameChoiceDocument)));
            Assert.Equal(Settable(typeof(PickTowerBeamChoice)), Settable(typeof(PickTowerBeamChoiceDocument)));

            // It has every field of its own: none is the default, so the round trip above proves each one.
            var blank = new PickTowerRack();
            foreach (var property in typeof(PickTowerRack).GetProperties().Where(property => property.SetMethod != null))
                Assert.NotEqual(property.GetValue(blank), property.GetValue(PickTowerTestKit.Everything()));
            foreach (var property in typeof(PickTowerFloors).GetProperties().Where(property => property.SetMethod != null))
                Assert.NotEqual(property.GetValue(PickTowerFloors.Off), property.GetValue(Full().Floors));
            var steel = PickTowerTestKit.Everything().Steel;
            foreach (var property in typeof(PickTowerSteel).GetProperties().Where(property => property.SetMethod != null))
                Assert.NotEqual(property.GetValue(PickTowerSteel.Off), property.GetValue(steel));
            foreach (var property in typeof(PickTowerCrossSteel).GetProperties().Where(property => property.SetMethod != null))
                Assert.Contains(steel.Cross, cross => !Equals(property.GetValue(new PickTowerCrossSteel()), property.GetValue(cross)));
        }

        [Fact]
        public void TheNamesOnDiskAreFrozen()
        {
            var wrapper = Wrapper(PickTowerDesign.JsonOf(Full()));
            Assert.Equal("PickTower", (string)wrapper["Kind"]!);

            static string[] Keys(JsonNode node) => node.AsObject().Select(member => member.Key).ToArray();
            var tower = wrapper["PickTower"]!;
            Assert.Equal(new[] { "SchemaVersion", "Name", "Construction", "PostId", "Height", "IsHeightCalculated", "HeadersA", "HeadersB", "HeaderDepth", "SeparatorDepth", "HasTunnel",
                "TunnelWidth", "TunnelClear", "TunnelBeam", "CrossTunnelBeam", "UpperHeaderDepth", "ModuleDepths", "HeaderHeights", "PalletFront", "PalletDepth", "PalletHeight", "FrontWidth",
                "DerivedPostReinforced", "Levels", "Fronts", "CrossTunnels", "Floors", "DrawPallets" }, Keys(tower));
            Assert.Equal(new[] { "IsFrontWidthCalculated", "Dimensions", "DimensionViews", "Steel", "CabeceraTemplate", "PropertyValues", "SafetySelections" },
                Keys(Wrapper(PickTowerDesign.JsonOf(PickTowerTestKit.Everything()))["PickTower"]!).Except(Keys(tower)));
            // Lote 16: the steel of the tunnels, and each tunnel across.
            var steel = Wrapper(PickTowerDesign.JsonOf(PickTowerTestKit.Everything()))["PickTower"]!["Steel"]!;
            Assert.Equal(new[] { "IsOn", "Support", "Frame", "Beam", "Measure", "InsideWidth", "Ties", "Tie", "UnderTransfer", "Cross" }, Keys(steel));
            Assert.Equal(new[] { "Frame", "Transfer", "Ties", "Tie", "Joint", "Drop", "Tip" }, Keys(steel["Cross"]![0]!));
            Assert.Equal(new[] { "TemplateId", "TemplateName", "Content" }, Keys(steel["Frame"]!));
            Assert.Equal(new[] { "TemplateId", "TemplateName", "Content" }, Keys(steel["Tie"]!));
            Assert.Equal(("EdgeBeams", "InsideFrames", "Lower", "Coped"), ((string)steel["Support"]!, (string)steel["Measure"]!, (string)steel["UnderTransfer"]!, (string)steel["Cross"]![0]!["Joint"]!));

            Assert.Equal("2.0", (string)tower["SchemaVersion"]!);
            Assert.Equal("Formed", (string)tower["Construction"]!);
            Assert.Equal(new[] { "Index", "Depth" }, Keys(tower["ModuleDepths"]![0]!));
            Assert.Equal(new[] { "Line", "Zone", "Number", "Height" }, Keys(tower["HeaderHeights"]![0]!));
            Assert.Equal("A", (string)tower["HeaderHeights"]![0]!["Zone"]!);
            Assert.Equal(new[] { "IsOn", "Elevations", "Without", "BeamPeralte", "EdgeBeamId", "InnerBeamId", "Joists", "Deck", "Rails", "RailHeight" }, Keys(tower["Floors"]!));
            Assert.Equal(new[] { "Front", "Level" }, Keys(tower["Floors"]!["Without"]![0]!));
            Assert.Equal("Sheet", (string)tower["Floors"]!["Deck"]!);
            Assert.Equal(new[] { "Side", "From", "To" }, Keys(tower["CrossTunnels"]![0]!));
            Assert.Equal("B", (string)tower["CrossTunnels"]![0]!["Side"]!);

            var front = tower["Fronts"]![0]!;
            Assert.Equal(new[] { "Use", "Width", "Cells" }, Keys(front));
            Assert.Equal(new[] { "Use", "Cells" }, Keys(tower["Fronts"]![1]!)); // a width of its own only when it has one
            Assert.Equal(new[] { "Loaded", "Aisle", "Blank" }, tower["Fronts"]!.AsArray().Select(one => (string)one!["Use"]!).ToArray());
            Assert.Equal(new[] { "A", "B" }, Keys(front["Cells"]![1]!));
            Assert.Equal(new[] { "Kind", "Pallets" }, Keys(front["Cells"]![1]!["A"]!));
            Assert.Equal(("Floor", "Dynamic", "PushBack"),
                ((string)front["Cells"]![0]!["A"]!["Kind"]!, (string)front["Cells"]![1]!["A"]!["Kind"]!, (string)front["Cells"]![1]!["B"]!["Kind"]!));
            Assert.Equal(new[] { "Through" }, Keys(front["Cells"]![2]!));
            Assert.Equal(new[] { "Pallets", "LoadedAtB" }, Keys(front["Cells"]![2]!["Through"]!));
            Assert.Empty(Keys(tower["Fronts"]![1]!["Cells"]![0]!)); // an empty cell writes nothing

            // Those values are written by the NAME, so the names are frozen too; and so are the kind, its number, the token and the words of the views.
            Assert.Equal(new[] { "Loaded", "Aisle", "Blank" }, Enum.GetNames(typeof(PickTowerFrontUse)));
            Assert.Equal(new[] { "None", "PushBack", "Dynamic", "Floor" }, Enum.GetNames(typeof(PickTowerBedKind)));
            Assert.Equal(new[] { "A", "B" }, Enum.GetNames(typeof(PickTowerSide)));
            Assert.Equal(new[] { "A", "B", "Tunnel" }, Enum.GetNames(typeof(PickTowerHeaderZone)));
            Assert.Equal(new[] { "None", "Chipboard", "Sheet", "Grating", "Mdf", "Resindek", "SteelDeck" }, Enum.GetNames(typeof(PickTowerDeck)));
            Assert.Equal(7, (int)RackSystemKind.PickTower);
            Assert.Equal("PickTower", RackSystemKind.PickTower.ToString());
            Assert.Equal("picktower", RackEmbedDocument.KindPickTower);
            Assert.Equal(new[] { "corte", "cara", "planta-nivel", "posiciones", "estructura" },
                new[] { PickTowerViewWords.Section, PickTowerViewWords.Face, PickTowerViewWords.LevelPlan, PickTowerViewWords.Positions, PickTowerViewWords.Structure });
        }

        [Fact]
        public void TheSlotOfTheTowerIsNeverWrittenForAnotherKind()
        {
            // WhenWritingNull: the files of every other kind keep their bytes (the slot is absent, not null).
            var property = typeof(RackProjectDocument).GetProperty(nameof(RackProjectDocument.PickTower))!;
            var ignore = property.GetCustomAttribute<System.Text.Json.Serialization.JsonIgnoreAttribute>();
            Assert.NotNull(ignore);
            Assert.Equal(System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingNull, ignore!.Condition);
            Assert.DoesNotContain("PickTower", JsonSerializer.Serialize(new RackProjectDocument()), StringComparison.Ordinal);
        }

        [Fact]
        public void ADocumentItCannotTrustIsNeverRead()
        {
            var json = PickTowerDesign.JsonOf(Full());
            string Refused(Action<JsonObject> change)
            {
                var wrapper = Wrapper(json);
                change(wrapper);
                return Assert.Throws<InvalidOperationException>(() => PickTowerDesign.Read(wrapper.ToJsonString())).Message;
            }

            // A later major, and the first schema, which described one cut for every front: it says what to do, it never guesses a tower.
            Refused(wrapper => wrapper["PickTower"]!["SchemaVersion"] = "3.0");
            Assert.Equal(PickTowerDocument.FirstSchemaText, Refused(wrapper => wrapper["PickTower"]!["SchemaVersion"] = "1.0"));
            Assert.Equal(PickTowerDocument.FirstSchemaText, Assert.Throws<InvalidOperationException>(() => PickTowerDesign.Read(FirstSchemaJson)).Message);
            Assert.DoesNotContain(PickTowerDocument.FirstSchemaText, Refused(wrapper => wrapper["PickTower"]!["Fronts"] = 34), StringComparison.Ordinal); // a 2.0 that is broken

            // Every required field missing, one by one: never a tower of zeros.
            foreach (var field in new[] { "Construction", "Height", "HeadersA", "HeadersB", "HeaderDepth", "SeparatorDepth", "HasTunnel", "TunnelWidth", "TunnelClear",
                         "TunnelBeam", "UpperHeaderDepth", "ModuleDepths", "PalletFront", "PalletDepth", "PalletHeight", "FrontWidth", "Levels", "Fronts", "CrossTunnels" })
                Assert.Contains("«" + field + "»", Refused(wrapper => wrapper["PickTower"]!.AsObject().Remove(field)), StringComparison.Ordinal);
            Assert.Contains("«Fronts[0].Cells[1].A.Pallets»",
                Refused(wrapper => wrapper["PickTower"]!["Fronts"]![0]!["Cells"]![1]!["A"]!.AsObject().Remove("Pallets")), StringComparison.Ordinal);
            Assert.Contains("«Fronts[0].Cells[2].Through.LoadedAtB»",
                Refused(wrapper => wrapper["PickTower"]!["Fronts"]![0]!["Cells"]![2]!["Through"]!.AsObject().Remove("LoadedAtB")), StringComparison.Ordinal);
            Assert.Contains("«Fronts[1]»", Refused(wrapper => wrapper["PickTower"]!["Fronts"]![1] = null), StringComparison.Ordinal);
            Assert.Contains("«ModuleDepths[0].Index»", Refused(wrapper => wrapper["PickTower"]!["ModuleDepths"]![0]!.AsObject().Remove("Index")), StringComparison.Ordinal);

            // A front with a level less or more than the tower: it would open as another tower.
            Assert.Contains("2 celdas en «Fronts[0].Cells» y la torre lleva 3 por frente", Refused(wrapper => wrapper["PickTower"]!["Fronts"]![0]!["Cells"]!.AsArray().RemoveAt(2)),
                StringComparison.Ordinal);
            Refused(wrapper => wrapper["PickTower"]!["Levels"]!.AsArray().RemoveAt(1));

            // A value this version does not know, by number or by name.
            Assert.Contains("un valor que esta versión no conoce", Refused(wrapper => wrapper["PickTower"]!["Fronts"]![0]!["Cells"]![0]!["A"]!["Kind"] = 9), StringComparison.Ordinal);
            Refused(wrapper => wrapper["PickTower"]!["Fronts"]![0]!["Use"] = "Escalera");

            // The header of a height of its own, and the cover of the floors (Lote 11).
            Assert.Contains("«HeaderHeights[0].Zone»", Refused(wrapper => wrapper["PickTower"]!["HeaderHeights"]![0]!["Zone"] = 9), StringComparison.Ordinal);
            Assert.Contains("«HeaderHeights[1].Zone»", Refused(wrapper => wrapper["PickTower"]!["HeaderHeights"]![1]!.AsObject().Remove("Zone")), StringComparison.Ordinal);
            Assert.Contains("«HeaderHeights[0].Line»", Refused(wrapper => wrapper["PickTower"]!["HeaderHeights"]![0]!.AsObject().Remove("Line")), StringComparison.Ordinal);
            Assert.Contains("«Floors.Deck»", Refused(wrapper => wrapper["PickTower"]!["Floors"]!["Deck"] = 99), StringComparison.Ordinal);

            // A tower the rules of the page refuse, a wrapper of another kind, the slot missing, and what is no document.
            Refused(wrapper => wrapper["PickTower"]!["HeadersA"] = 0);
            Refused(wrapper => wrapper["Kind"] = "Cama");
            Refused(wrapper => wrapper.Remove("PickTower"));
            Assert.Throws<InvalidOperationException>(() => PickTowerDesign.Read("{"));
            Assert.Throws<InvalidOperationException>(() => PickTowerDesign.Read(" "));
        }

        [Fact]
        public void TheFieldsItDoesNotKnowSurviveAndTheOnesThatMayBeMissingHaveTheirDefaults()
        {
            var wrapper = Wrapper(PickTowerDesign.JsonOf(Full()));
            wrapper["PickTower"]!["Futuro"] = 7;
            var project = PickTowerDesign.Read(wrapper.ToJsonString());
            Assert.Contains("\"Futuro\": 7", PickTowerDesign.JsonOf(project.PickTower, project), StringComparison.Ordinal);

            // Only the ones of the tower itself: one inside a front does not survive, as in the other racks (it needs another major).
            wrapper["PickTower"]!["Fronts"]![0]!["Puerta"] = true;
            project = PickTowerDesign.Read(wrapper.ToJsonString());
            Assert.DoesNotContain("Puerta", PickTowerDesign.JsonOf(project.PickTower, project), StringComparison.Ordinal);

            // A front the tower has with fewer cells is written with all of them, so it is read back.
            var less = Full() with { Fronts = Full().Fronts.Select(front => front with { Cells = front.Cells.Take(1).ToArray() }).ToArray() };
            Assert.All(PickTowerDesign.Read(PickTowerDesign.JsonOf(less)).PickTower.Fronts, front => Assert.Equal((3, true), (front.Cells.Count, front.Cells[2].IsEmpty)));

            var bare = Wrapper(PickTowerDesign.JsonOf(Full()));
            foreach (var field in new[] { "Name", "DrawPallets" }) bare["PickTower"]!.AsObject().Remove(field);
            var read = PickTowerDesign.Read(bare.ToJsonString()).PickTower;
            Assert.Equal((string.Empty, true), (read.Name, read.DrawPallets));
        }

        [Fact]
        public void TheRegistryKnowsTheTowerAndAProjectWithoutItIsNeverSaved()
        {
            Assert.Equal("Torre de picking", SystemRegistry.Default.Get(RackSystemKind.PickTower).LibraryLabel);
            Assert.True(RackEmbedDocument.IsKnownKind("PICKTOWER"));
            var error = Assert.Throws<InvalidOperationException>(() => new RackProjectStore().Serialize(RackProject.ForPickTower(null)));
            Assert.Contains("la torre de picking", error.Message, StringComparison.Ordinal);
            Assert.True(RackDesignValidation.IsUsablePickTower(Full()));
            Assert.False(RackDesignValidation.IsUsablePickTower(Full() with { HeadersB = 0 }));
            Assert.False(RackDesignValidation.IsUsablePickTower(null));
        }

        // ------------------------------------------------------------------ the envelope of each view

        private static List<RackEmbedDocument> EnvelopesOf(PickTowerRack rack, string id, string name)
        {
            var design = PickTowerDesign.JsonOf(rack);
            return PickTowerViews.KeysOf(rack).Select(key => new RackEmbedStore().Deserialize(PickTowerDesign.PayloadOf(design, id, name, key))).ToList();
        }

        [Fact]
        public void EveryViewCarriesTheSameEnvelopeButForItsViewAndSection()
        {
            var rack = PickTowerExample.Create();
            var design = PickTowerDesign.JsonOf(rack);
            var embeds = EnvelopesOf(rack, "id-1", "Torre 1");

            Assert.All(embeds, embed => Assert.Equal((RackEmbedDocument.KindPickTower, "id-1", "Torre 1", design), (embed.Kind, embed.Id, embed.Name, embed.Design)));
            // The section of a cut is its front; of a plan, its level with the floor as 1; a table has none.
            Assert.Equal(new[] { ("corte", 1), ("corte", 2), ("corte", 7), ("corte", 9), ("corte", 10), ("cara", 0), ("cara", 1), ("planta-nivel", 1),
                ("planta-nivel", 2), ("planta-nivel", 3), ("planta-nivel", 4), ("posiciones", -1), ("estructura", -1) },
                embeds.Select(embed => (embed.View, embed.Section)).ToArray());

            // None of the words a rack uses: the code shared by the racks never takes a view of the tower for one of a rack.
            Assert.DoesNotContain(embeds, embed => embed.View is RackEmbedDocument.ViewFrontal or RackEmbedDocument.ViewLateral or RackEmbedDocument.ViewPlanta);
            Assert.All(embeds, embed => Assert.False(RackViewCodec.Decode(embed.Kind, embed.View, embed.Section).HasAddress));

            // The envelope the view had passes as it is (the update): its custom properties survive; a new tower has none.
            var source = new RackEmbedStore().Deserialize(
                "{\"SchemaVersion\": \"1.0\", \"Kind\": \"picktower\", \"Id\": \"id-1\", \"CustomProperties\": {\"Cliente\": \"A\"}, \"Futuro\": 1}");
            var key = new PickTowerViewKey(PickTowerViewKind.Section, 1);
            var kept = new RackEmbedStore().Deserialize(PickTowerDesign.PayloadOf(design, "id-1", "Torre 1", key, source));
            Assert.Contains("Cliente", kept.CustomProperties!.Value.GetRawText(), StringComparison.Ordinal);
            Assert.True(kept.ExtensionData!.ContainsKey("Futuro"));
            Assert.Null(embeds[0].CustomProperties);

            Assert.Throws<ArgumentException>(() => PickTowerDesign.PayloadOf(" ", "id", "n", key));
            Assert.Throws<ArgumentException>(() => PickTowerDesign.PayloadOf(design, " ", "n", key));
            Assert.Throws<ArgumentOutOfRangeException>(() => PickTowerViewWords.Of(new PickTowerViewKey((PickTowerViewKind)99, 0)));
        }

        [Fact]
        public void TheListOfTheWindowShowsTheTowerWithItsViews()
        {
            var entry = Assert.Single(RackListBuilder.Build(EnvelopesOf(PickTowerExample.Create(), "id-1", "Torre 1")));
            Assert.Equal(("Torre 1", "Torre de picking", 13), (entry.Name, entry.KindLabel, entry.ViewCount));
            Assert.Equal("cara ×2, corte ×5, estructura, planta-nivel ×4, posiciones", entry.ViewsLabel);
            Assert.Equal("Torre de picking", RackBomReadingRules.KindLabelOf(RackEmbedDocument.KindPickTower));
        }

        [Fact]
        public void TheWindowNamesTheViewsOfATowerAsThePageDoes()
        {
            Assert.Equal(new[] { "Corte del frente 7", "Vista frontal del lado A", "Vista frontal del lado B", "Planta del piso", "Planta del nivel 3", "Tabla de posiciones", "Piezas de la estructura" },
                new[] { ("corte", 7), ("cara", 0), ("cara", 1), ("planta-nivel", 1), ("planta-nivel", 4), ("posiciones", -1), ("estructura", -1) }
                    .Select(view => PickTowerViewWords.LabelOf(view.Item1, view.Item2)).ToArray());
            Assert.Null(PickTowerViewWords.LabelOf(RackEmbedDocument.ViewFrontal, 0));
            Assert.Null(PickTowerViewWords.LabelOf(RackEmbedDocument.ViewPlanta, -1));

            var labelOf = typeof(RackPropertiesRules).GetMethod("LabelOf", BindingFlags.NonPublic | BindingFlags.Static)!;
            Assert.Equal("Planta del nivel 3", labelOf.Invoke(null, new object[] { "planta-nivel", 4 }));
            Assert.Equal("Vista en planta", labelOf.Invoke(null, new object[] { RackEmbedDocument.ViewPlanta, -1 }));
            Assert.Equal("la torre de picking todavía no se acomoda en el almacén (RACKLAYOUT): no tiene una planta de rack, solo la de cada nivel.",
                PickTowerDoorRules.NoWarehouseText);
        }

        [Fact]
        public void TheNameThePageStartsWithStandsForTheAutomaticOne()
        {
            // Review of Lote 4: a page left as it opens inserts «Torre 1», then «Torre 2», never two racks named «Torre 1».
            Assert.Equal(PickTowerExample.Name, PickTowerExample.Create().Name);
            Assert.True(RackLogicalNameAllocator.IsUnassigned(RackSystemKind.PickTower, " torre 1 "));
            Assert.Equal("Torre 1", RackLogicalNameAllocator.ForNewRack(RackSystemKind.PickTower, PickTowerExample.Name, Array.Empty<string>()));
            Assert.Equal("Torre 2", RackLogicalNameAllocator.ForNewRack(RackSystemKind.PickTower, PickTowerExample.Name, new[] { "Torre 1" }));
            Assert.Equal("Torre Norte", RackLogicalNameAllocator.ForNewRack(RackSystemKind.PickTower, "Torre Norte", new[] { "Torre 1" }));
            Assert.Equal("Torre 5", RackLogicalNameAllocator.ForNewRack(RackSystemKind.PickTower, "Torre 5", new[] { "Torre 1" }));
            // Only for a tower: «Torre 1» typed for another kind is a name.
            Assert.False(RackLogicalNameAllocator.IsUnassigned(RackSystemKind.Cama, "Torre 1"));
        }

        [Fact]
        public void TheAutomaticNameIsTorreN()
        {
            Assert.Equal("Torre", RackLogicalNameAllocator.PrefixOf(RackSystemKind.PickTower));
            Assert.Equal("Torre 1", RackLogicalNameAllocator.Next(RackSystemKind.PickTower, new[] { "Selectivo 4", "Torre de picking 9" }));
            Assert.Equal("Torre 4", RackLogicalNameAllocator.Next(RackSystemKind.PickTower, new[] { "Torre 1", "Torre 3" }));
            Assert.True(RackLogicalNameAllocator.IsUnassigned(RackSystemKind.PickTower, "  "));
            Assert.False(RackLogicalNameAllocator.IsUnassigned(RackSystemKind.PickTower, "Torre Norte"));
        }

        // ------------------------------------------------------------------ the copy

        [Fact]
        public void AnIndependentCopyCarriesItsNameInsideAndNothingElseChanges()
        {
            // A 2.1 tower with fields this version does not know at three depths: the name changes, nothing else.
            var wrapper = Wrapper(PickTowerDesign.JsonOf(Full()));
            wrapper["PickTower"]!["SchemaVersion"] = "2.1";
            wrapper["PickTower"]!["Futuro"] = "x";
            wrapper["PickTower"]!["Fronts"]![0]!["Puerta"] = true;
            wrapper["PickTower"]!["Fronts"]![0]!["Cells"]![1]!["A"]!["Frenos"] = 3;
            wrapper["Futuro"] = true;

            var copy = Wrapper(PickTowerDesign.Renamed(wrapper.ToJsonString(), "Torre 2"));
            Assert.Equal("Torre 2", (string)copy["PickTower"]!["Name"]!);
            PickTowerTestKit.AssertSame(Full() with { Name = "Torre 2" }, PickTowerDesign.Read(copy.ToJsonString()).PickTower);
            copy["PickTower"]!["Name"] = "Torre Norte";
            Assert.True(JsonNode.DeepEquals(wrapper, copy));

            // The names as the store reads them, ignoring case.
            var lower = Wrapper(PickTowerDesign.JsonOf(Full()));
            var tower = lower["PickTower"]!.AsObject();
            lower.Remove("PickTower");
            tower.Remove("Name");
            tower["name"] = "Torre 1";
            lower["pickTower"] = tower;
            var renamed = Wrapper(PickTowerDesign.Renamed(lower.ToJsonString(), "Torre 9"));
            Assert.Equal("Torre 9", (string)renamed["pickTower"]!["name"]!);
            Assert.Equal("Torre 9", PickTowerDesign.Read(renamed.ToJsonString()).PickTower.Name);

            // A design that is not a tower is never copied as one.
            Assert.Throws<InvalidOperationException>(() => PickTowerDesign.Renamed("{\"Kind\": \"Cama\"}", "Torre 2"));
        }

        [Fact]
        public void RackduplicarTakesTheViewsOfATowerAsOneRack()
        {
            var embeds = EnvelopesOf(PickTowerExample.Create(), "3f2b1c9e-6d4a-4f38-9b71-0c2a5e8d1f44", "Torre 1");
            var definitions = embeds.Select((embed, i) => new RackPhysicalDefinitionSnapshot("D" + i, new RackEmbedStore().Serialize(embed), "RACKCAD_TORRE_Torre_1_" + i)).ToList();
            var selection = definitions.Select((definition, i) => new RackPhysicalReferenceSnapshot("R" + i, isBlockReference: true, isInModelSpace: true, definition.DefinitionKey)).ToList();

            var plan = RackDuplicationPlan.Build(selection, definitions, kind => string.Equals(kind, RackEmbedDocument.KindPickTower, StringComparison.OrdinalIgnoreCase));

            Assert.True(plan.IsSuccess, string.Join(" | ", plan.Errors));
            var group = Assert.Single(plan.Groups);
            Assert.Equal(("Torre 1", embeds.Count, embeds.Count), (group.BaseName, group.Definitions.Count, group.References.Count));
        }

        // ------------------------------------------------------------------ the BOM of the window

        // The kind of the BOM of a tower as the window reads it (the handler of the Plugin does the same through PickTowerKindHandler).
        private sealed class TowerBomKind : IRackBomKind
        {
            public string Label => "Torre";
            public string BlockedReason(RackEmbedDocument embed, ProjectVariablesDocument variables) => null;
            public BomBuildResult Build(RackEmbedDocument embed, ProjectVariablesDocument variables)
                => BomBuildResult.Success(PickTowerBom.Build(PickTowerDesign.Read(embed.Design).PickTower, PickTowerTestKit.Catalog));
        }

        [Fact]
        public void TheBomOfTheWindowQuotesATowerOnceForAllItsViews()
        {
            var facts = EnvelopesOf(PickTowerExample.Create(), "id-1", "Torre 1")
                .Concat(EnvelopesOf(Full(), "id-2", "Torre 2"))
                .Select((embed, i) => new RackBomViewFact("H" + i, "B" + i, embed, 1))
                .ToList();

            var reading = RackBomReadingRules.Compose(1, null, "d", facts, ProjectVariablesReadResult.Absent(), _ => new TowerBomKind());

            Assert.Equal(new[] { "Torre 1", "Torre 2" }, reading.Racks.Select(rack => rack.Name).OrderBy(name => name, StringComparer.Ordinal).ToArray());
            Assert.All(reading.Racks, rack => Assert.Equal(RackBomRackState.Quoted, rack.State));
            var first = reading.Racks.Single(rack => rack.Name == "Torre 1");
            Assert.Equal(PickTowerBom.Build(PickTowerExample.Create(), PickTowerTestKit.Catalog).TotalPieces, first.Bom.TotalPieces);
            Assert.Empty(reading.Refusals);
        }
    }
}
