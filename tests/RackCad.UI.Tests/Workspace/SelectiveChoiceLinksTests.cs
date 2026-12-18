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
    /// I-74 Lote 07 (ADR-0059): the choices of the Selectivo in the window. Each one is still its list; under it, the field of its variable of
    /// a list («=» and its name), which its last option «Variable…» shows (I-74 Lote 23, ADR-0068); while a variable governs it, the list says
    /// «Variable…», and another option chosen in it takes the variable away. And the page «Variables» creates a variable of a list and chooses
    /// its option. Generic sample racks, no data of a client.
    /// </summary>
    public sealed class SelectiveChoiceLinksTests
    {
        private const string VarDet = "6a1f0c3e-2b4d-4e8a-9c1f-7d3e5b2a0c11";
        private const string VarLar = "6a1f0c3e-2b4d-4e8a-9c1f-7d3e5b2a0c12";
        private const string VarPos = "6a1f0c3e-2b4d-4e8a-9c1f-7d3e5b2a0c13";
        private const string VarVar = "6a1f0c3e-2b4d-4e8a-9c1f-7d3e5b2a0c14";

        private static RackCatalog Catalog => UiSupport.LoadCatalogSafe();

        private static ProjectVariableDocument ChoiceVariable(string id, string name, VariableType type, string text) => new ProjectVariableDocument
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
            ChoiceVariable(VarDet, "DET", VariableType.ChoiceDimensions, nameof(DimensionDetail.Detailed)),
            ChoiceVariable(VarLar, "LAR", VariableType.ChoiceBeam, OtherThan(VariableType.ChoiceBeam, BeamId)),
            ChoiceVariable(VarPos, "POS", VariableType.ChoicePost, post ?? SelectiveChoiceOffers.Options(VariableType.ChoicePost, Catalog).Last().Text));

        // The field of the variable of the list «listKey», under it (I-74 Lote 23).
        private static SelectiveLinkedFieldItem VariableOf(IReadOnlyList<object> fields, string listKey)
            => Assert.IsType<SelectiveLinkedFieldItem>(Choice(fields, listKey).Variable);

        // ------------------------------------------------------------------ «Cotas» and «Poste»

        [Fact]
        public void TheListsOfTheRackHaveTheFieldOfTheirVariableUnderThem()
        {
            var editor = Linkable(register: Register());

            var post = VariableOf(editor.Essentials, "post");
            Assert.Equal(SelectiveEditorViewModel.ChoiceLinkLabel, post.Label);
            Assert.Equal("Poste", post.NamedLabel);
            var dims = VariableOf(editor.AnnotationFields, "dims");
            Assert.Equal(SelectiveEditorViewModel.ChoiceLinkLabel, dims.Label);
            Assert.Equal("Cotas", dims.NamedLabel);

            // The larguero of the whole rack, in «Lo esencial», under its list; no field of a variable is one more field beside a list.
            Assert.Equal(SelectiveEditorViewModel.ChoiceLinkLabel, VariableOf(editor.Essentials, "rBeam").Label);
            Assert.DoesNotContain(editor.Essentials, item => item is SelectiveLinkedFieldItem link && link.Label == SelectiveEditorViewModel.ChoiceLinkLabel);
            Assert.DoesNotContain(editor.Essentials, item => item is DynamicFieldItem { Key: "rBeamLink" or "rPeralteLink" });

            // Folded: the last option of the list is «Variable…», and the list shows the value of the rack.
            var list = Choice(editor.AnnotationFields, "dims");
            Assert.Equal((ListVariable.Value, SelectiveLinkedFieldItem.OpenText), (list.Options[^1].Value, list.Options[^1].Label));
            Assert.Single(list.Options, option => option.Value == ListVariable.Value);
            Assert.Equal(list.ValueInForce, list.SelectedValue);
            Assert.False(dims.IsOpen);
            Assert.False(dims.OffersOpen); // a list opens it with its option, not with a button
        }

        /// <summary>«Variable…» shows the field and does not change the rack; «Cancelar», or another option, takes it away.</summary>
        [Fact]
        public void TheOptionVariableShowsTheFieldAndChangesNothing()
        {
            var editor = Linkable(register: Register());
            var before = editor.Draft.Dimensions;
            var list = Choice(editor.AnnotationFields, "dims");
            var field = VariableOf(editor.AnnotationFields, "dims");

            list.SelectedValue = ListVariable.Value;
            Assert.True(field.IsOpen);
            Assert.Equal((ListVariable.Value, before), (list.SelectedValue, editor.Draft.Dimensions));
            Assert.Contains("hasta que confirmes una variable", field.WaitingText);
            Assert.False(field.ShowsCancel); // the list takes it away
            Assert.False(editor.Draft.IsLinked(SelectiveChoiceProperties.Dimensions));

            // The option the rack has: the field goes away, and nothing is written.
            list.SelectedValue = list.ValueInForce;
            Assert.False(field.IsOpen);
            Assert.Equal(before, editor.Draft.Dimensions);

            // Another option: the field goes away, and the option is written as always.
            list.SelectedValue = ListVariable.Value;
            var other = list.Options.First(option => option.Value != ListVariable.Value && option.Value != list.ValueInForce).Value;
            list.SelectedValue = other;
            Assert.False(field.IsOpen);
            Assert.Equal(other, list.SelectedValue);
            Assert.Equal(other, editor.Draft.Dimensions.ToString());

            // «=» alone, and the focus leaves: nothing is left pending.
            list.SelectedValue = ListVariable.Value;
            field.Type("=");
            field.DropBareEquals();
            Assert.False(field.IsPending);
            field.Close();
            Assert.False(field.IsOpen);
        }

        [Fact]
        public void WithoutTheVariablesTheListsAreAsAlways()
        {
            var editor = SelectiveEditor();
            Assert.DoesNotContain(editor.Essentials, item => item is SelectiveLinkedFieldItem link && link.Label == SelectiveEditorViewModel.ChoiceLinkLabel);
            Assert.DoesNotContain(editor.Essentials, item => item is SelectiveElementFieldItem);
            Assert.DoesNotContain(editor.AnnotationFields, item => item is SelectiveLinkedFieldItem);
            Assert.False(Choice(editor.AnnotationFields, "dims").IsReadOnly);
            Assert.Null(Choice(editor.AnnotationFields, "dims").Variable);
            Assert.DoesNotContain(Choice(editor.AnnotationFields, "dims").Options, option => option.Value == ListVariable.Value);
        }

        [Fact]
        public void TheVariableOfTheCotasGovernsTheListUntilItIsUnlinked()
        {
            var editor = Linkable(register: Register());
            Assert.NotEqual(DimensionDetail.Detailed, editor.Draft.Dimensions);

            Choice(editor.AnnotationFields, "dims").SelectedValue = ListVariable.Value;
            Enter(VariableOf(editor.AnnotationFields, "dims"), "=DET");
            Assert.Equal(DimensionDetail.Detailed, editor.Draft.Dimensions);
            Assert.True(editor.Draft.SnapshotForWrite()!.LinkedPropertyFinalStates[SelectiveChoiceProperties.Dimensions].IsReference);
            var list = Choice(editor.AnnotationFields, "dims");
            Assert.False(list.IsReadOnly); // ADR-0068: the list says «Variable…», and another option takes the variable away
            Assert.Equal((ListVariable.Value, nameof(DimensionDetail.Detailed)), (list.SelectedValue, list.ValueInForce));
            Assert.Equal("Detallado", VariableOf(editor.AnnotationFields, "dims").EffectiveText);
            Assert.True(VariableOf(editor.AnnotationFields, "dims").IsOpen);

            // Unlinked, the list keeps the option it has and shows it again.
            Assert.True(VariableOf(editor.AnnotationFields, "dims").Unlink());
            Assert.Equal(DimensionDetail.Detailed, editor.Draft.Dimensions);
            Assert.False(editor.Draft.SnapshotForWrite()!.LinkedPropertyFinalStates[SelectiveChoiceProperties.Dimensions].IsReference);
            Assert.Equal(nameof(DimensionDetail.Detailed), Choice(editor.AnnotationFields, "dims").SelectedValue);
            Assert.False(VariableOf(editor.AnnotationFields, "dims").IsOpen);
        }

        /// <summary>ADR-0068: another option of a list that a variable governs takes the variable away and is written; nothing to unlink first.</summary>
        [Fact]
        public void AnotherOptionOfAGovernedListTakesTheVariableAway()
        {
            var editor = Linkable(register: Register());
            Enter(VariableOf(editor.AnnotationFields, "dims"), "=DET");
            Assert.True(editor.Draft.IsLinked(SelectiveChoiceProperties.Dimensions));

            Choice(editor.AnnotationFields, "dims").SelectedValue = nameof(DimensionDetail.None);
            Assert.Equal(DimensionDetail.None, editor.Draft.Dimensions);
            Assert.False(editor.Draft.IsLinked(SelectiveChoiceProperties.Dimensions));
            Assert.Equal(nameof(DimensionDetail.None), Choice(editor.AnnotationFields, "dims").SelectedValue);
            Assert.False(VariableOf(editor.AnnotationFields, "dims").IsOpen);
            Assert.Equal(string.Empty, Choice(editor.AnnotationFields, "dims").Error);

            // «Variable…» again, on a list that a variable governs: it is still the variable, nothing changes.
            Enter(VariableOf(editor.AnnotationFields, "dims"), "=DET");
            Choice(editor.AnnotationFields, "dims").SelectedValue = ListVariable.Value;
            Assert.True(editor.Draft.IsLinked(SelectiveChoiceProperties.Dimensions));
        }

        [Fact]
        public void TheFieldOfAListTakesOnlyTheNameOfAVariableOfThatList()
        {
            var editor = Linkable(register: Register());
            var link = VariableOf(editor.AnnotationFields, "dims");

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
        public void TheGroupsOfTheWindowShowTheFieldOfEachListUnderIt()
        {
            // I-74 Lote 13 (smoke of the Lote 07, OV-05): the groups of «Lo esencial» took the first item of each key, and the field of the
            // post has the key of its list: «Poste» had no field in the window. The fields of the larguero of the whole rack and of its
            // peralte went to «Otras medidas», away from their lists.
            var editor = Linkable(register: Register());
            object[] Group(string title) => editor.EssentialGroups.Single(group => group.Title == title).Fields.ToArray();

            // I-74 Lote 23: the field is under its list, in the list itself.
            var structure = Group("Estructura");
            Assert.Same(VariableOf(editor.Essentials, "post"), Choice(structure, "post").Variable);

            var beams = Group("Larguero y holguras");
            Assert.Equal("rBeamLink", VariableOf(beams, "rBeam").Key);
            Assert.Equal("rPeralteLink", VariableOf(beams, "rPeralte").Key);
            Assert.DoesNotContain(editor.EssentialGroups, group => group.Title == "Otras medidas"
                && group.Fields.Any(item => item is DynamicFieldItem { Key: "rBeamLink" or "rPeralteLink" }));
        }

        [Fact]
        public void TheVariableOfThePostGovernsTheListOfAFormedRack()
        {
            // The last formed post of the catalog (the catalog of the tests may have only one: then it is the post the rack has).
            var post = SelectiveChoiceOffers.Options(VariableType.ChoicePost, Catalog).Last().Text;
            var editor = Linkable(register: Register(post: post));

            Enter(VariableOf(editor.Essentials, "post"), "=POS");
            Assert.Equal(post, editor.Draft.PostId, StringComparer.OrdinalIgnoreCase);
            var list = Choice(editor.Essentials, "post");
            Assert.Equal(ListVariable.Value, list.SelectedValue);
            Assert.True(VariableOf(editor.Essentials, "post").IsLinked);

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
                ChoiceVariable(VarDet, "TIPO", VariableType.ChoiceHeaderType, nameof(FrameConstruction.StructuralBolted))));
            var link = VariableOf(editor.Essentials, "headerConstruction");
            Assert.Equal("Tipo de cabecera", link.NamedLabel);
            var structure = editor.EssentialGroups.Single(group => group.Title == "Estructura").Fields.ToArray();
            Assert.Same(link, Choice(structure, "headerConstruction").Variable);

            Enter(link, "=TIPO");
            Assert.Equal(FrameConstruction.StructuralBolted, editor.Draft.HeaderConstruction);
            Assert.Contains(RackHeaderPosts.For(Catalog, FrameConstruction.StructuralBolted), post => ChoiceCodes.Same(post.Id, editor.Draft.PostId));
            var list = Choice(editor.Essentials, "headerConstruction");
            Assert.Equal((ListVariable.Value, nameof(FrameConstruction.StructuralBolted)), (list.SelectedValue, list.ValueInForce));
            Assert.Equal("Estructural atornillada", VariableOf(editor.Essentials, "headerConstruction").EffectiveText);
            Assert.True(VariableOf(editor.Essentials, "post").IsReadOnly); // the post of a structural rack is not linked
            Assert.False(Choice(editor.Essentials, "post").IsReadOnly); // and it is chosen by hand among those of its type

            Assert.True(VariableOf(editor.Essentials, "headerConstruction").Unlink());
            Assert.Equal(FrameConstruction.StructuralBolted, editor.Draft.HeaderConstruction);
            Assert.Equal(nameof(FrameConstruction.StructuralBolted), Choice(editor.Essentials, "headerConstruction").SelectedValue);
        }

        /// <summary>I-74 Lote 18: «Estilo de cota» with its variable, under its list, which has the styles of the drawing.</summary>
        [Fact]
        public void TheVariableOfTheDimensionStyleGovernsItsList()
        {
            var editor = SelectiveEditor(linkable: true, dimensionStyles: new[] { "Standard", "ISO-25" },
                register: Variables(Length(VarA, "A", 3.0), ChoiceVariable(VarDet, "ESTILO", VariableType.ChoiceDimensionStyle, "ISO-25")));
            var link = VariableOf(editor.AnnotationFields, "dimStyle");
            Assert.Equal((SelectiveEditorViewModel.ChoiceLinkLabel, "Estilo de cota"), (link.Label, link.NamedLabel));

            Enter(link, "=ESTILO");
            Assert.Equal("ISO-25", editor.Draft.Design!.DimensionStyle);
            var list = Choice(editor.AnnotationFields, "dimStyle");
            Assert.Equal((ListVariable.Value, "ISO-25"), (list.SelectedValue, list.ValueInForce));
            Assert.Equal("ISO-25", VariableOf(editor.AnnotationFields, "dimStyle").EffectiveText);

            Assert.True(VariableOf(editor.AnnotationFields, "dimStyle").Unlink());
            Assert.Equal("ISO-25", editor.Draft.Design!.DimensionStyle);
            Choice(editor.AnnotationFields, "dimStyle").SelectedValue = "(Automático)";
            Assert.Null(editor.Draft.Design!.DimensionStyle);

            // Linked again, «Standard» chosen in the list: the variable goes and the style is the one chosen.
            Enter(VariableOf(editor.AnnotationFields, "dimStyle"), "=ESTILO");
            Choice(editor.AnnotationFields, "dimStyle").SelectedValue = "Standard";
            Assert.Equal("Standard", editor.Draft.Design!.DimensionStyle);
            Assert.False(editor.Draft.IsLinked(SelectiveChoiceProperties.DimensionStyle));
        }

        [Fact]
        public void TheFieldOfThePostOfAStructuralRackIsReadOnly()
        {
            var editor = Linkable(Structural(), Register());
            var link = VariableOf(editor.Essentials, "post");
            Assert.True(link.IsReadOnly);
            Assert.False(link.IsLinked);
            Assert.False(link.IsOpen); // «Variable…» of the list says why, and the field is not shown
            Assert.False(link.OffersOpen);
            Choice(editor.Essentials, "post").SelectedValue = ListVariable.Value;
            Assert.False(link.IsOpen);
            Assert.Equal(SelectiveEditorViewModel.StructuralPostText, Choice(editor.Essentials, "post").Error);
        }

        // ------------------------------------------------------------------ the larguero of the cells

        [Fact]
        public void TheVariableOfTheLargueroOfACellGovernsItAndItsListSaysSo()
        {
            var editor = Linkable(Structure(), Register());
            editor.ClickCell(0, 0, control: false, shift: false); // F1 · N1
            var field = VariableOf(editor.CellFields, "cBeam");
            Assert.Equal(SelectiveEditorViewModel.ChoiceLinkLabel, field.Label);

            Enter(field, "=LAR");
            var lar = OtherThan(VariableType.ChoiceBeam, BeamId);
            Assert.Equal(lar, editor.Draft.Design!.Bays[0].Levels[0].BeamId, StringComparer.OrdinalIgnoreCase);
            Assert.Equal(BeamId, editor.Draft.Design!.Bays[0].Levels[1].BeamId); // the other cells keep theirs
            var list = Choice(editor.CellFields, "cBeam");
            Assert.Equal((false, ListVariable.Value), (list.IsReadOnly, list.SelectedValue));

            // The larguero of the whole rack does not write over the cell its variable governs: some follow a variable, and it says so.
            var whole = Choice(editor.Essentials, "rBeam");
            Assert.True(whole.IsReadOnly);
            Assert.Equal(ListVariable.VariesText, whole.Hint);
            Assert.True(VariableOf(editor.Essentials, "rBeam").ShowsUnlink);
        }

        [Fact]
        public void ACellWhoseN1IsOnTheFloorHasNoFieldForTheLarguero()
        {
            // Revisión única, hallazgo 7: there the larguero is neither offered nor drawn (S-23), so neither is its variable.
            var editor = Linkable(Structure(), Register());
            editor.ClickCell(1, 0, control: false, shift: false); // F2 · N1, on the floor
            Assert.Null(Choice(editor.CellFields, "cBeam").Variable);
            editor.ClickCell(1, 1, control: false, shift: false); // F2 · N2
            Assert.Equal("cBeamLink", VariableOf(editor.CellFields, "cBeam").Key);
        }

        [Fact]
        public void TheVariableOfTheLargueroOfACellIsShownUnderItsLarguero()
        {
            // I-74 Lote 10: the field was built and never shown; the group of the larguero the inspector shows (I-75) left it out.
            var editor = Linkable(Structure(), Register());
            editor.ClickCell(1, 1, control: false, shift: false); // F2 · N2
            Assert.Equal("cBeamLink", VariableOf(editor.BeamFields, "cBeam").Key);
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
        public void TheVariantOfAFamilyHasItsFieldUnderItsList()
        {
            // A family whose catalog has two variants that go on a formed rack.
            var family = VariantKeys.Keys.First(type => SelectiveSafetyFamilies.VariantsOfType(Catalog.SafetyElements, type).Count > 1);
            var variants = SelectiveSafetyFamilies.VariantsOfType(Catalog.SafetyElements, family);
            var register = Variables(Length(VarA, "A", 3.0), ChoiceVariable(VarVar, "VAR", VariantTypes[family], variants[1].Id.Trim()));
            var editor = Linkable(Carrying(family), register);
            Assert.Equal(variants[0].Id.Trim(), Selected(editor, family)!.ElementId.Trim());

            var link = Item(editor, family, VariantKeys[family]);
            Assert.Equal(SelectiveEditorViewModel.ChoiceLinkLabel, link.Label);
            Enter(link, "=VAR");
            Assert.Equal(variants[1].Id.Trim(), Selected(editor, family)!.ElementId.Trim(), StringComparer.OrdinalIgnoreCase);

            var inspector = Inspect(editor, family);
            Assert.Equal((false, ListVariable.Value), (inspector.Variant.IsReadOnly, inspector.Variant.SelectedValue));

            // «Sin variante» while a variable gives it is not written, nor asked: first «Desvincular» (supuesto 11, ADR-0068).
            inspector.Variant.SelectedValue = RackCadSafetyPanelViewModel.NoVariant;
            Assert.Equal(RackCadSafetyPanelViewModel.NoVariantWhileLinkedText, editor.SafetyPanel.Inspector.Variant.Error);
            Assert.False(editor.SafetyPanel.Inspector.IsAsking);
            Assert.True(link.ShowsUnlink);
            Assert.Equal(variants[1].Id.Trim(), Selected(editor, family)!.ElementId.Trim(), StringComparer.OrdinalIgnoreCase);

            // Another variant by hand: the variable goes, and the variant is the one chosen.
            var first = Inspect(editor, family).Variant.Options.First(option => string.Equals(option.Value.Trim(), variants[0].Id.Trim(), StringComparison.OrdinalIgnoreCase)).Value;
            Inspect(editor, family).Variant.SelectedValue = first;
            Assert.Equal(variants[0].Id.Trim(), Selected(editor, family)!.ElementId.Trim(), StringComparer.OrdinalIgnoreCase);
            Assert.False(link.IsLinked);
        }

        [Fact]
        public void AVariantLinkedWhileItsRemovalIsAskedIsNotRemoved()
        {
            // Revisión única, hallazgo 4: «Sin variante», then the link, then «Quitar».
            var family = VariantKeys.Keys.First(type => SelectiveSafetyFamilies.VariantsOfType(Catalog.SafetyElements, type).Count > 1);
            var variants = SelectiveSafetyFamilies.VariantsOfType(Catalog.SafetyElements, family);
            var editor = Linkable(Carrying(family), Variables(Length(VarA, "A", 3.0), ChoiceVariable(VarVar, "VAR", VariantTypes[family], variants[1].Id.Trim())));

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
            var page = Page(Variables(ChoiceVariable(VarDet, "ESTILO", VariableType.ChoiceDimensionStyle, "ISO-25")), "Standard", "ISO-25");
            page.Select(page.Rows.Single());
            Assert.Equal("Lista: Estilo de cota", page.InspectorTypeText);
            Assert.Equal(new[] { "(Automático)", "Standard", "ISO-25" }, page.InspectorChoiceOptions.Select(option => option.Label));
            Assert.Equal("ISO-25", page.InspectorChoice);

            // The drawing read again: the style of the variable is gone, and another one is there.
            Assert.True(page.Load(Read(Variables(ChoiceVariable(VarDet, "ESTILO", VariableType.ChoiceDimensionStyle, "ISO-25")), "Standard", "Planos")));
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
