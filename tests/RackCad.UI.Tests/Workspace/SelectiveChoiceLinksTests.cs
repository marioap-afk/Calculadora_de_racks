#nullable enable
using System;
using System.Collections.Generic;
using System.Linq;
using RackCad.Application.Catalogs;
using RackCad.Application.Persistence;
using RackCad.Application.ProjectVariables;
using RackCad.Application.Systems.Selective;
using RackCad.Application.VentanaRackCad;
using RackCad.Application.Workspace;
using RackCad.Domain.RackFrames;
using RackCad.Domain.Systems.Selective;
using RackCad.Domain.Systems.Shared;
using RackCad.UI.VentanaRackCad;
using Xunit;
using static RackCad.UI.Tests.LinkedSafetyFixture;
using static RackCad.UI.Tests.SelectiveWindowFixtures;

namespace RackCad.UI.Tests
{
    /// <summary>
    /// I-74 Lote 07 (ADR-0059): the choices of the Selectivo in the window. Each one is still its list; beside it, the field of its variable of
    /// a list («=» and its name); while a variable governs it, the list shows what it says and is not changed by hand. And the page
    /// «Variables» creates a variable of a list and chooses its option. Generic sample racks, no data of a client.
    /// </summary>
    public sealed class SelectiveChoiceLinksTests
    {
        private const string VarDet = "6a1f0c3e-2b4d-4e8a-9c1f-7d3e5b2a0c11";
        private const string VarLar = "6a1f0c3e-2b4d-4e8a-9c1f-7d3e5b2a0c12";
        private const string VarPos = "6a1f0c3e-2b4d-4e8a-9c1f-7d3e5b2a0c13";
        private const string VarVar = "6a1f0c3e-2b4d-4e8a-9c1f-7d3e5b2a0c14";

        private static RackCatalog Catalog => UiSupport.LoadCatalogSafe();

        private static ProjectVariableDocument ListVariable(string id, string name, VariableType type, string text) => new ProjectVariableDocument
        {
            VariableId = id,
            Name = name,
            Type = type.ToString(),
            Definition = new ProjectVariableDefinitionDocument { Kind = "choice", Text = text },
        };

        // An option of the list of «type» that is not «current».
        private static string OtherThan(VariableType type, string? current)
            => SelectiveChoiceOffers.Options(type, Catalog).First(option => !ChoiceCodes.Same(option.Text, current)).Text;

        /// <summary>A (3 in), a length; DET (Detallado), a variable of «Cotas»; LAR, another larguero; POS, another formed post.</summary>
        private static ProjectVariablesReadResult Register(string? post = null) => Variables(
            Length(VarA, "A", 3.0),
            ListVariable(VarDet, "DET", VariableType.ChoiceDimensions, nameof(DimensionDetail.Detailed)),
            ListVariable(VarLar, "LAR", VariableType.ChoiceBeam, OtherThan(VariableType.ChoiceBeam, BeamId)),
            ListVariable(VarPos, "POS", VariableType.ChoicePost, post ?? SelectiveChoiceOffers.Options(VariableType.ChoicePost, Catalog).Last().Text));

        // The field right after the list «listKey».
        private static SelectiveLinkedFieldItem LinkAfter(IReadOnlyList<object> fields, string listKey)
        {
            var list = fields.ToList();
            var at = list.FindIndex(item => item is SelectiveChoiceItem choice && choice.Key == listKey);
            Assert.True(at >= 0, listKey);
            return Assert.IsType<SelectiveLinkedFieldItem>(list[at + 1]);
        }

        // ------------------------------------------------------------------ «Cotas» and «Poste»

        [Fact]
        public void TheListsOfTheRackHaveTheFieldOfTheirVariableBesideThem()
        {
            var editor = Linkable(register: Register());

            var post = LinkAfter(editor.Essentials, "post");
            Assert.Equal(SelectiveEditorViewModel.ChoiceLinkLabel, post.Label);
            Assert.Equal("Poste", post.NamedLabel);
            var dims = LinkAfter(editor.AnnotationFields, "dims");
            Assert.Equal(SelectiveEditorViewModel.ChoiceLinkLabel, dims.Label);
            Assert.Equal("Cotas", dims.NamedLabel);

            // The larguero of the whole rack, in «Lo esencial», right after its list.
            var essentials = editor.Essentials.ToList();
            var beam = essentials.FindIndex(item => item is SelectiveChoiceItem { Key: "rBeam" });
            var field = Assert.IsType<SelectiveElementFieldItem>(essentials[beam + 1]);
            Assert.Equal(SelectiveEditorViewModel.ChoiceLinkLabel, field.Linked.Label);
        }

        [Fact]
        public void WithoutTheVariablesTheListsAreAsAlways()
        {
            var editor = SelectiveEditor();
            Assert.DoesNotContain(editor.Essentials, item => item is SelectiveLinkedFieldItem link && link.Label == SelectiveEditorViewModel.ChoiceLinkLabel);
            Assert.DoesNotContain(editor.Essentials, item => item is SelectiveElementFieldItem);
            Assert.DoesNotContain(editor.AnnotationFields, item => item is SelectiveLinkedFieldItem);
            Assert.False(Choice(editor.AnnotationFields, "dims").IsReadOnly);
        }

        [Fact]
        public void TheVariableOfTheCotasGovernsTheListUntilItIsUnlinked()
        {
            var editor = Linkable(register: Register());
            Assert.NotEqual(DimensionDetail.Detailed, editor.Draft.Dimensions);

            Enter(LinkAfter(editor.AnnotationFields, "dims"), "=DET");
            Assert.Equal(DimensionDetail.Detailed, editor.Draft.Dimensions);
            Assert.True(editor.Draft.SnapshotForWrite()!.LinkedPropertyFinalStates[SelectiveChoiceProperties.Dimensions].IsReference);
            var list = Choice(editor.AnnotationFields, "dims");
            Assert.True(list.IsReadOnly);
            Assert.Equal(SelectiveEditorViewModel.GovernedListText, list.Hint);
            Assert.Equal(nameof(DimensionDetail.Detailed), list.SelectedValue);
            Assert.Equal("Detallado", LinkAfter(editor.AnnotationFields, "dims").EffectiveText);
            list.SelectedValue = nameof(DimensionDetail.None); // even forced, a governed list changes nothing
            Assert.Equal(DimensionDetail.Detailed, editor.Draft.Dimensions);

            // Unlinked, the list keeps the option it has and is changed by hand again.
            Assert.True(LinkAfter(editor.AnnotationFields, "dims").Unlink());
            Assert.Equal(DimensionDetail.Detailed, editor.Draft.Dimensions);
            Assert.False(editor.Draft.SnapshotForWrite()!.LinkedPropertyFinalStates[SelectiveChoiceProperties.Dimensions].IsReference);
            Assert.False(Choice(editor.AnnotationFields, "dims").IsReadOnly);
        }

        [Fact]
        public void TheFieldOfAListTakesOnlyTheNameOfAVariableOfThatList()
        {
            var editor = Linkable(register: Register());
            var link = LinkAfter(editor.AnnotationFields, "dims");

            link.Type("Detallado");
            Assert.False(link.CommitByEnter());
            Assert.Equal(LinkedPropertyEditSession.ChoiceLiteralMessage, link.Error);

            link.Type("=DET+1");
            Assert.False(link.CommitByEnter());
            Assert.Equal(SelectiveLinkedFieldItem.OnlyAVariableChoiceText, link.Error);

            link.Type("=LAR"); // a variable of another list is not offered
            Assert.False(link.CommitByEnter());
            Assert.Equal("Ese nombre no es de una variable de la lista «Cotas» del dibujo: elige una de la lista.", link.Error);
            link.Cancel();
            Assert.False(editor.Draft.IsLinked(SelectiveChoiceProperties.Dimensions));
        }

        [Fact]
        public void TheGroupsOfTheWindowShowTheFieldOfEachListBesideIt()
        {
            // I-74 Lote 13 (smoke of the Lote 07, OV-05): the groups of «Lo esencial» took the first item of each key, and the field of the
            // post has the key of its list: «Poste» had no field in the window. The fields of the larguero of the whole rack and of its
            // peralte went to «Otras medidas», away from their lists.
            var editor = Linkable(register: Register());
            object[] Group(string title) => editor.EssentialGroups.Single(group => group.Title == title).Fields.ToArray();

            var structure = Group("Estructura");
            var post = System.Array.FindIndex(structure, item => item is SelectiveChoiceItem { Key: "post" });
            Assert.Same(LinkAfter(editor.Essentials, "post"), structure[post + 1]);

            var beams = Group("Larguero y holguras");
            var beam = System.Array.FindIndex(beams, item => item is SelectiveChoiceItem { Key: "rBeam" });
            Assert.Equal("rBeamLink", Assert.IsType<SelectiveElementFieldItem>(beams[beam + 1]).Key);
            var peralte = System.Array.FindIndex(beams, item => item is SelectiveChoiceItem { Key: "rPeralte" });
            Assert.Equal("rPeralteLink", Assert.IsAssignableFrom<DynamicFieldItem>(beams[peralte + 1]).Key);
            Assert.DoesNotContain(editor.EssentialGroups, group => group.Title == "Otras medidas"
                && group.Fields.Any(item => item is DynamicFieldItem { Key: "rBeamLink" or "rPeralteLink" }));
        }

        [Fact]
        public void TheVariableOfThePostGovernsTheListOfAFormedRack()
        {
            // The last formed post of the catalog (the catalog of the tests may have only one: then it is the post the rack has).
            var post = SelectiveChoiceOffers.Options(VariableType.ChoicePost, Catalog).Last().Text;
            var editor = Linkable(register: Register(post: post));

            Enter(LinkAfter(editor.Essentials, "post"), "=POS");
            Assert.Equal(post, editor.Draft.PostId, StringComparer.OrdinalIgnoreCase);
            var list = Choice(editor.Essentials, "post");
            Assert.True(list.IsReadOnly);
            Assert.Equal(SelectiveEditorViewModel.GovernedListText, list.Hint);

            // While the post is linked the rack does not become structural.
            var type = Choice(editor.Essentials, "headerConstruction");
            type.SelectedValue = nameof(FrameConstruction.StructuralBolted);
            Assert.Equal(FrameConstruction.Formed, editor.Draft.HeaderConstruction);
            Assert.Contains(SelectiveDraftEditor.UnlinkPostFirstText, type.Error + Choice(editor.Essentials, "headerConstruction").Error + editor.Message);
        }

        /// <summary>I-74 Lote 18: «Tipo de cabecera» with its variable: the rack takes the type it says, with the post of that type, and its list is governed.</summary>
        [Fact]
        public void TheVariableOfTheTypeOfCabeceraGovernsItsListAndBringsThePostOfThatType()
        {
            var editor = Linkable(register: Variables(Length(VarA, "A", 3.0),
                ListVariable(VarDet, "TIPO", VariableType.ChoiceHeaderType, nameof(FrameConstruction.StructuralBolted))));
            var link = LinkAfter(editor.Essentials, "headerConstruction");
            Assert.Equal("Tipo de cabecera", link.NamedLabel);
            var structure = editor.EssentialGroups.Single(group => group.Title == "Estructura").Fields.ToArray();
            var at = System.Array.FindIndex(structure, item => item is SelectiveChoiceItem { Key: "headerConstruction" });
            Assert.Same(link, structure[at + 1]);

            Enter(link, "=TIPO");
            Assert.Equal(FrameConstruction.StructuralBolted, editor.Draft.HeaderConstruction);
            Assert.Contains(RackHeaderPosts.For(Catalog, FrameConstruction.StructuralBolted), post => ChoiceCodes.Same(post.Id, editor.Draft.PostId));
            var list = Choice(editor.Essentials, "headerConstruction");
            Assert.True(list.IsReadOnly);
            Assert.Equal(SelectiveEditorViewModel.GovernedListText, list.Hint);
            Assert.Equal("Estructural atornillada", LinkAfter(editor.Essentials, "headerConstruction").EffectiveText);
            Assert.True(LinkAfter(editor.Essentials, "post").IsReadOnly); // the post of a structural rack is not linked
            Assert.False(Choice(editor.Essentials, "post").IsReadOnly); // and it is chosen by hand among those of its type

            Assert.True(LinkAfter(editor.Essentials, "headerConstruction").Unlink());
            Assert.Equal(FrameConstruction.StructuralBolted, editor.Draft.HeaderConstruction);
            Assert.False(Choice(editor.Essentials, "headerConstruction").IsReadOnly);
        }

        /// <summary>I-74 Lote 18: «Estilo de cota» with its variable, beside its list, which has the styles of the drawing.</summary>
        [Fact]
        public void TheVariableOfTheDimensionStyleGovernsItsList()
        {
            var editor = SelectiveEditor(linkable: true, dimensionStyles: new[] { "Standard", "ISO-25" },
                register: Variables(Length(VarA, "A", 3.0), ListVariable(VarDet, "ESTILO", VariableType.ChoiceDimensionStyle, "ISO-25")));
            var link = LinkAfter(editor.AnnotationFields, "dimStyle");
            Assert.Equal((SelectiveEditorViewModel.ChoiceLinkLabel, "Estilo de cota"), (link.Label, link.NamedLabel));

            Enter(link, "=ESTILO");
            Assert.Equal("ISO-25", editor.Draft.Design!.DimensionStyle);
            var list = Choice(editor.AnnotationFields, "dimStyle");
            Assert.True(list.IsReadOnly);
            Assert.Equal((SelectiveEditorViewModel.GovernedListText, "ISO-25"), (list.Hint, list.SelectedValue));
            Assert.Equal("ISO-25", LinkAfter(editor.AnnotationFields, "dimStyle").EffectiveText);
            list.SelectedValue = "Standard"; // even forced, a governed list changes nothing
            Assert.Equal("ISO-25", editor.Draft.Design!.DimensionStyle);

            Assert.True(LinkAfter(editor.AnnotationFields, "dimStyle").Unlink());
            Assert.Equal("ISO-25", editor.Draft.Design!.DimensionStyle);
            Choice(editor.AnnotationFields, "dimStyle").SelectedValue = "(Automático)";
            Assert.Null(editor.Draft.Design!.DimensionStyle);
        }

        [Fact]
        public void TheFieldOfThePostOfAStructuralRackIsReadOnly()
        {
            var editor = Linkable(Structural(), Register());
            var link = LinkAfter(editor.Essentials, "post");
            Assert.True(link.IsReadOnly);
            Assert.False(link.IsLinked);
        }

        // ------------------------------------------------------------------ the larguero of the cells

        [Fact]
        public void TheVariableOfTheLargueroOfACellGovernsItAndLocksItsList()
        {
            var editor = Linkable(Structure(), Register());
            editor.ClickCell(0, 0, control: false, shift: false); // F1 · N1
            var cells = editor.CellFields.ToList();
            var at = cells.FindIndex(item => item is SelectiveChoiceItem { Key: "cBeam" });
            var field = Assert.IsType<SelectiveElementFieldItem>(cells[at + 1]);
            Assert.Equal(SelectiveEditorViewModel.ChoiceLinkLabel, field.Linked.Label);

            Enter(field.Linked, "=LAR");
            var lar = OtherThan(VariableType.ChoiceBeam, BeamId);
            Assert.Equal(lar, editor.Draft.Design!.Bays[0].Levels[0].BeamId, StringComparer.OrdinalIgnoreCase);
            Assert.Equal(BeamId, editor.Draft.Design!.Bays[0].Levels[1].BeamId); // the other cells keep theirs
            var list = Choice(editor.CellFields, "cBeam");
            Assert.True(list.IsReadOnly);
            Assert.Equal(SelectiveEditorViewModel.GovernedListText, list.Hint);

            // The larguero of the whole rack does not write over the cell its variable governs.
            var whole = Choice(editor.Essentials, "rBeam");
            Assert.True(whole.IsReadOnly || whole.SelectedValue == null);
        }

        [Fact]
        public void ACellWhoseN1IsOnTheFloorHasNoFieldForTheLarguero()
        {
            // Revisión única, hallazgo 7: there the larguero is neither offered nor drawn (S-23), so neither is its variable.
            var editor = Linkable(Structure(), Register());
            editor.ClickCell(1, 0, control: false, shift: false); // F2 · N1, on the floor
            Assert.Contains(editor.CellFields, item => item is SelectiveChoiceItem { Key: "cBeam" });
            Assert.DoesNotContain(editor.CellFields, item => item is DynamicFieldItem { Key: "cBeamLink" });
            editor.ClickCell(1, 1, control: false, shift: false); // F2 · N2
            Assert.Contains(editor.CellFields, item => item is DynamicFieldItem { Key: "cBeamLink" });
        }

        [Fact]
        public void TheVariableOfTheLargueroOfACellIsShownBesideItsLarguero()
        {
            // I-74 Lote 10: the field was built and never shown; the group of the larguero the inspector shows (I-75) left it out.
            var editor = Linkable(Structure(), Register());
            editor.ClickCell(1, 1, control: false, shift: false); // F2 · N2
            var keys = editor.BeamFields.Select(field => field switch { DynamicFieldItem item => item.Key, SelectiveChoiceItem choice => choice.Key, _ => null }).ToList();
            Assert.Equal(keys.IndexOf("cBeam") + 1, keys.IndexOf("cBeamLink"));
        }

        // ------------------------------------------------------------------ «Extremos y seguridad»

        private static readonly IReadOnlyDictionary<string, string> VariantKeys = new Dictionary<string, string>
        {
            [SelectiveSafetyDefaults.TopeType] = "topeVariante",
            [SelectiveSafetyDefaults.ParrillaType] = "parrillaVariante",
            [SelectiveSafetyDefaults.BotaType] = "botaVariante",
            [SelectiveSafetyDefaults.LateralType] = "lateralVariante",
            [SelectiveSafetyDefaults.DesviadorType] = "desviadorVariante",
        };

        private static readonly IReadOnlyDictionary<string, VariableType> VariantTypes = new Dictionary<string, VariableType>
        {
            [SelectiveSafetyDefaults.TopeType] = VariableType.ChoiceTopeVariant,
            [SelectiveSafetyDefaults.ParrillaType] = VariableType.ChoiceParrillaVariant,
            [SelectiveSafetyDefaults.BotaType] = VariableType.ChoiceBotaVariant,
            [SelectiveSafetyDefaults.LateralType] = VariableType.ChoiceLateralVariant,
            [SelectiveSafetyDefaults.DesviadorType] = VariableType.ChoiceDesviadorVariant,
        };

        [Fact]
        public void TheVariantOfAFamilyHasItsFieldAndItsVariableLocksTheList()
        {
            // A family whose catalog has two variants that go on a formed rack.
            var family = VariantKeys.Keys.First(type => SelectiveSafetyFamilies.VariantsOfType(Catalog.SafetyElements, type).Count > 1);
            var variants = SelectiveSafetyFamilies.VariantsOfType(Catalog.SafetyElements, family);
            var register = Variables(Length(VarA, "A", 3.0), ListVariable(VarVar, "VAR", VariantTypes[family], variants[1].Id.Trim()));
            var editor = Linkable(Carrying(family), register);
            Assert.Equal(variants[0].Id.Trim(), Selected(editor, family)!.ElementId.Trim());

            var link = Item(editor, family, VariantKeys[family]);
            Assert.Equal(SelectiveEditorViewModel.ChoiceLinkLabel, link.Label);
            Enter(link, "=VAR");
            Assert.Equal(variants[1].Id.Trim(), Selected(editor, family)!.ElementId.Trim(), StringComparer.OrdinalIgnoreCase);

            var inspector = Inspect(editor, family);
            Assert.True(inspector.Variant.IsReadOnly);
            Assert.Equal(RackCadSafetyPanelViewModel.GovernedVariantText, inspector.Variant.Hint);

            // Even forced, a governed variant is neither changed nor removed: first it is unlinked (supuesto 11).
            inspector.Variant.SelectedValue = RackCadSafetyPanelViewModel.NoVariant;
            Assert.False(Inspect(editor, family).IsAsking);
            Assert.Equal(variants[1].Id.Trim(), Selected(editor, family)!.ElementId.Trim(), StringComparer.OrdinalIgnoreCase);
        }

        [Fact]
        public void AVariantLinkedWhileItsRemovalIsAskedIsNotRemoved()
        {
            // Revisión única, hallazgo 4: «Sin variante», then the link, then «Quitar».
            var family = VariantKeys.Keys.First(type => SelectiveSafetyFamilies.VariantsOfType(Catalog.SafetyElements, type).Count > 1);
            var variants = SelectiveSafetyFamilies.VariantsOfType(Catalog.SafetyElements, family);
            var editor = Linkable(Carrying(family), Variables(Length(VarA, "A", 3.0), ListVariable(VarVar, "VAR", VariantTypes[family], variants[1].Id.Trim())));

            var link = Item(editor, family, VariantKeys[family]);
            var inspector = Inspect(editor, family); // picked once: picking again closes the question
            inspector.Variant.SelectedValue = RackCadSafetyPanelViewModel.NoVariant;
            Assert.True(inspector.IsAsking);
            Enter(link, "=VAR");
            inspector.ConfirmRemove();

            Assert.NotNull(Selected(editor, family));
            Assert.Equal(variants[1].Id.Trim(), Selected(editor, family)!.ElementId.Trim(), StringComparer.OrdinalIgnoreCase);
        }

        // ------------------------------------------------------------------ the page «Variables»

        private static VariablesPageViewModel Page(ProjectVariablesReadResult register, params string[] styles)
        {
            var page = new VariablesPageViewModel(new SessionId(7), products: () => Catalog);
            Assert.True(page.Load(Read(register, styles)));
            return page;
        }

        private static VariablesDoorRead Read(ProjectVariablesReadResult register, params string[] styles)
            => new VariablesDoorRead(1, true, register, new List<ProjectVariableScanEntry>(), new CustomPropertiesStore().Read(CustomPropertiesPayload.Absent()), null)
            {
                DimensionStyles = styles,
            };

        /// <summary>I-74 Lote 18: the list «Estilo de cota» is the one of the drawing, read with the variables each time.</summary>
        [Fact]
        public void ThePageOffersTheDimensionStylesOfTheDrawing()
        {
            var page = Page(Variables(ListVariable(VarDet, "ESTILO", VariableType.ChoiceDimensionStyle, "ISO-25")), "Standard", "ISO-25");
            page.Select(page.Rows.Single());
            Assert.Equal("Lista: Estilo de cota", page.InspectorTypeText);
            Assert.Equal(new[] { "(Automático)", "Standard", "ISO-25" }, page.InspectorChoiceOptions.Select(option => option.Label));
            Assert.Equal("ISO-25", page.InspectorChoice);

            // The drawing read again: the style of the variable is gone, and another one is there.
            Assert.True(page.Load(Read(Variables(ListVariable(VarDet, "ESTILO", VariableType.ChoiceDimensionStyle, "ISO-25")), "Standard", "Planos")));
            page.Select(page.Rows.Single());
            Assert.Equal(new[] { "(Automático)", "Standard", "Planos", "ISO-25 (no está en el dibujo)" }, page.InspectorChoiceOptions.Select(option => option.Label));
            Assert.Equal("ISO-25", page.InspectorChoice);
            page.InspectorChoice = "Planos";
            Assert.False(page.Rows.Single().HasProblem);
            Assert.Equal("Planos (antes ISO-25 (no está en el dibujo))", page.Rows.Single().ValueText);

            page.NewChoiceVariable(VariableType.ChoiceDimensionStyle);
            Assert.Equal("(Automático)", page.InspectorChoice);
        }

        [Fact]
        public void ThePageOffersTheEightListsAndSaysAnOptionInWords()
        {
            var page = Page(Register());
            Assert.Equal(VariableTypes.Choices, page.ChoiceKinds.Select(kind => kind.Type));
            Assert.All(page.ChoiceKinds, kind => Assert.False(string.IsNullOrWhiteSpace(kind.Name)));

            var det = page.Rows.Single(row => row.Name == "DET");
            Assert.True(det.IsChoice);
            Assert.Equal("Detallado", det.ValueText);
            Assert.Equal("3 in", page.Rows.Single(row => row.Name == "A").ValueText);

            page.Select(det);
            Assert.Equal("Lista: Cotas", page.InspectorTypeText); // ADR-0059 §1; I-74 Lote 13 (smoke of the Lote 07, OV-01): it was never shown
            Assert.True(page.InspectorIsChoice);
            Assert.False(page.InspectorIsWritten);
            Assert.False(page.InspectorIsYesNo);
            Assert.Equal(string.Empty, page.InspectorUnit);
            Assert.Equal(new[] { "Ninguna", "Mínimo", "Estándar", "Detallado" }, page.InspectorChoiceOptions.Select(option => option.Label));
            Assert.Equal(nameof(DimensionDetail.Detailed), page.InspectorChoice);

            page.InspectorChoice = nameof(DimensionDetail.Minimal);
            Assert.Equal("Mínimo (antes Detallado)", det.ValueText);
            Assert.Equal("Modificada", det.Tag);

            page.Select(page.Rows.Single(row => row.Name == "A"));
            Assert.Equal("Longitud", page.InspectorTypeText);
        }

        [Fact]
        public void ANewVariableOfAListStartsWithItsFirstOption()
        {
            var page = Page(Register());
            page.NewChoiceVariable(VariableType.ChoiceDimensions);
            var row = page.Rows.Last();

            Assert.True(row.IsNew);
            Assert.Equal(VariableType.ChoiceDimensions, row.Type);
            Assert.True(page.InspectorIsChoice);
            Assert.Equal(nameof(DimensionDetail.None), page.InspectorChoice);
            page.InspectorName = "COT";
            page.CommitInspectorName();
            Assert.Equal("Ninguna", row.ValueText);
            Assert.False(row.HasProblem);
        }
    }
}
