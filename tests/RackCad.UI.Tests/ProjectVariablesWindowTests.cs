using System.Collections.Generic;
using System.Windows.Controls;
using RackCad.Application.Persistence;
using RackCad.Application.ProjectVariables;
using RackCad.Domain.Systems.Selective;
using RackCad.UI;
using Xunit;

namespace RackCad.UI.Tests
{
    /// <summary>
    /// I-47 gate G16 — la ventana central de variables de proyecto, con la ventana REAL.
    ///
    /// <para>
    /// La ventana no decide nada: recibe una proyección pura de lo que hay en el dibujo y devuelve un INTENT
    /// por identidad. Lo que se comprueba aquí es exactamente eso — que presenta lo que recibe, que dirige por
    /// <c>VariableId</c> y no por nombre, que no muta su propio modelo al pedir un cambio, y que las dos
    /// acciones irreversibles no salen sin confirmación explícita.
    /// </para>
    /// <para>
    /// Y el estado bloqueado: sobre un registro que esta versión no puede leer no se ofrece crear nada.
    /// Escribir encima destruiría en silencio todo lo que ese registro tuviera.
    /// </para>
    /// </summary>
    public sealed class ProjectVariablesWindowTests
    {
        private const string RackA = "3f2b1c9e-6d4a-4f38-9b71-0c2a5e8d1f44";
        private const string VarId = "8a1d4e77-2c93-4b60-8f15-6e0b93a7c221";
        private const string Otra = "11111111-2222-3333-4444-555555555555";
        private const string Token = ProjectPropertyIds.SelectiveVerticalClearanceToken;

        private static SelectivePalletDesign Diseno(double clearance)
        {
            var design = new SelectivePalletDesign { VerticalClearance = clearance, PalletDepth = 48.0 };
            var bay = new SelectiveBayDesign();
            bay.Levels.Add(new SelectiveCell
            {
                Pallet = new Tarima { Frente = 48, Alto = 50 },
                PalletCount = 1,
                BeamId = "BEAM_A",
                BeamPeralte = 4.5,
            });
            design.Bays.Add(bay);
            return design;
        }

        private static SelectivePalletDesignDocument Doc(double literal, string variableId)
        {
            var doc = SelectivePalletDesignDocument.From(Diseno(literal), RackA, "Rack A");
            doc.PropertyValues = new Dictionary<string, SelectivePropertyValueDocument>
            {
                [Token] = SelectivePropertyValueDocument.ToProjectVariable(variableId),
            };
            doc.SchemaVersion = SelectivePalletDesignDocument.PromotedSchemaVersion;
            return doc;
        }

        private static ProjectVariablesDocument Registro(double value = 10.0, string id = VarId)
        {
            var document = ProjectVariablesDocument.CreateNew();
            document.Variables = new List<ProjectVariableDocument>
            {
                new ProjectVariableDocument
                {
                    VariableId = id,
                    Name = "Holgura",
                    Type = VariableType.Length.ToString(),
                    Definition = new ProjectVariableDefinitionDocument { Kind = "literal", Value = value },
                },
            };

            return document;
        }

        private static ProjectVariablesWorkspace Workspace(
            ProjectVariablesReadResult registry, params ProjectVariableScanEntry[] entries)
            => ProjectVariablesWorkspace.Build(registry, entries);

        private static ProjectVariablesWorkspace Vacio()
            => Workspace(ProjectVariablesReadResult.Absent());

        private static ProjectVariablesWorkspace ConUnaVariable(params ProjectVariableScanEntry[] entries)
            => Workspace(ProjectVariablesReadResult.Readable(Registro()), entries);

        private static ProjectVariablesWorkspace ConUnaRota()
            => Workspace(
                ProjectVariablesReadResult.Readable(Registro(10.0, id: Otra)),
                ProjectVariableScanEntry.Selective("D1", RackA, Doc(6.0, VarId), 1));

        /// <summary>
        /// Un rack con dos vinculos no resolubles, uno de ellos sobre una propiedad que esta version no conoce.
        /// El rack entero queda BLOQUEADO: ninguna fila es accionable, ni la que por si sola seria reparable.
        /// </summary>
        private static ProjectVariablesWorkspace ConUnRackBloqueado()
        {
            var doc = SelectivePalletDesignDocument.From(Diseno(6.0), RackA, "Rack A");
            doc.PropertyValues = new Dictionary<string, SelectivePropertyValueDocument>
            {
                [Token] = SelectivePropertyValueDocument.ToProjectVariable(VarId),
                ["selective.noExiste"] = SelectivePropertyValueDocument.ToProjectVariable(VarId),
            };
            doc.SchemaVersion = SelectivePalletDesignDocument.PromotedSchemaVersion;

            return Workspace(
                ProjectVariablesReadResult.Readable(Registro(10.0, id: Otra)),
                ProjectVariableScanEntry.Selective("D1", RackA, doc, 1));
        }

        /// <summary>
        /// Dos hermanas del mismo rack, ambas legibles, identicas salvo en <c>PropertyValues</c>. El rack no
        /// tiene autoridad authored, asi que no puede producir ninguna reparacion accionable.
        /// </summary>
        private static ProjectVariablesWorkspace ConHermanasDivergentes()
            => Workspace(
                ProjectVariablesReadResult.Readable(Registro(10.0, id: Otra)),
                ProjectVariableScanEntry.Selective("D1", RackA, Doc(6.0, VarId), 1),
                ProjectVariableScanEntry.Selective("D2", RackA, Doc(6.0, "99999999-8888-7777-6666-555555555555"), 1));

        private static T Control<T>(RackProjectVariablesWindow window, string name)
            where T : System.Windows.FrameworkElement
            => EditorWindowTestSupport.Find<T>(window, element => element.Name == name);

        // ================================================================ 1, 2: lo que presenta

        [Fact]
        public void UN_REGISTRO_VACIO_NO_MUESTRA_VARIABLES()
        {
            var count = StaTestRunner.Run(() =>
            {
                var window = new RackProjectVariablesWindow(Vacio());
                return Control<ListBox>(window, "VariablesList").Items.Count;
            });

            Assert.Equal(0, count);
        }

        [Fact]
        public void LAS_VARIABLES_SE_MUESTRAN_CON_NOMBRE_TIPO_Y_VALOR()
        {
            var (count, name, type, value) = StaTestRunner.Run(() =>
            {
                var window = new RackProjectVariablesWindow(ConUnaVariable());
                var list = Control<ListBox>(window, "VariablesList");
                list.SelectedIndex = 0;

                var row = (ProjectVariableRow)list.SelectedItem;
                return (list.Items.Count, row.Name, row.Type, row.LiteralValue);
            });

            Assert.Equal(1, count);
            Assert.Equal("Holgura", name);
            Assert.Equal(VariableType.Length, type);
            Assert.Equal(10.0, value);
        }

        // ================================================================ 3, 4, 5: la identidad manda

        [Fact]
        public void LA_SELECCION_VIAJA_POR_VariableId()
        {
            var intent = StaTestRunner.Run(() =>
            {
                var window = new RackProjectVariablesWindow(ConUnaVariable());
                Control<ListBox>(window, "VariablesList").SelectedIndex = 0;
                EditorWindowTestSupport.ClickNamed(window, "DeleteButton");
                return window.Intent;
            });

            Assert.NotNull(intent);
            Assert.Equal(ProjectVariableIntentKind.Delete, intent.Kind);
            Assert.Equal(VariableId.Parse(VarId), intent.VariableId);
        }

        [Fact]
        public void CREAR_LLEVA_NOMBRE_Y_VALOR_Y_NINGUNA_IDENTIDAD_INVENTADA()
        {
            var intent = StaTestRunner.Run(() =>
            {
                var window = new RackProjectVariablesWindow(Vacio());
                Control<TextBox>(window, "NameBox").Text = "Holgura nueva";
                Control<TextBox>(window, "ValueBox").Text = "14";
                EditorWindowTestSupport.ClickNamed(window, "NewButton");
                return window.Intent;
            });

            Assert.NotNull(intent);
            Assert.Equal(ProjectVariableIntentKind.Create, intent.Kind);
            Assert.Equal("Holgura nueva", intent.Name);
            Assert.Equal(14.0, intent.Value);
            Assert.Equal(default, intent.VariableId);
        }

        /// <summary>Renombrar mantiene el id EXACTO: el nombre nunca es autoridad.</summary>
        [Fact]
        public void RENOMBRAR_CONSERVA_LA_IDENTIDAD()
        {
            var intent = StaTestRunner.Run(() =>
            {
                var window = new RackProjectVariablesWindow(ConUnaVariable());
                Control<ListBox>(window, "VariablesList").SelectedIndex = 0;
                Control<TextBox>(window, "NameBox").Text = "Holgura General";
                EditorWindowTestSupport.ClickNamed(window, "RenameButton");
                return window.Intent;
            });

            Assert.Equal(ProjectVariableIntentKind.Rename, intent.Kind);
            Assert.Equal(VariableId.Parse(VarId), intent.VariableId);
            Assert.Equal("Holgura General", intent.Name);
        }

        /// <summary>
        /// I-74 Lote 08 (ADR-0060, ADR-0052): la ventana clásica enseña una variable de número con su valor, sin «in», y no la cambia: dice
        /// dónde se cambia y no pide nada.
        /// </summary>
        [Fact]
        public void UNA_VARIABLE_DE_NUMERO_SE_VE_SIN_PULGADAS_Y_NO_SE_CAMBIA_AQUI()
        {
            var registro = Registro();
            registro.Variables[0].Type = VariableType.Number.ToString();
            registro.Variables[0].Name = "Frentes";
            registro.Variables[0].Definition = new ProjectVariableDefinitionDocument { Kind = "literal", Value = 4.0 };

            var (seleccion, alCambiar, intent) = StaTestRunner.Run(() =>
            {
                var window = new RackProjectVariablesWindow(Workspace(ProjectVariablesReadResult.Readable(registro)));
                Control<ListBox>(window, "VariablesList").SelectedIndex = 0;
                var seen = Control<TextBlock>(window, "StatusText").Text;
                Control<TextBox>(window, "ValueBox").Text = "5";
                EditorWindowTestSupport.ClickNamed(window, "ChangeValueButton");
                return (seen, Control<TextBlock>(window, "StatusText").Text, window.Intent);
            });

            Assert.Equal("Valor evaluado: 4. " + RackProjectVariablesWindow.NumberElsewhereText, seleccion);
            Assert.Equal("Es una variable de número: se cambia en la ventana RackCad, en «Variables».", alCambiar);
            Assert.Null(intent);
        }

        // ================================================================ 6: pedir no es cambiar

        /// <summary>
        /// La ventana no es la autoridad: pedir un cambio produce un intent, y el modelo que tiene delante
        /// sigue diciendo lo que el dibujo dice. Quien manda es el DWG, y se relee después.
        /// </summary>
        [Fact]
        public void PEDIR_UN_CAMBIO_DE_VALOR_NO_MUTA_EL_MODELO_LOCAL()
        {
            var (intentValue, rowValue) = StaTestRunner.Run(() =>
            {
                var workspace = ConUnaVariable();
                var window = new RackProjectVariablesWindow(workspace);
                Control<ListBox>(window, "VariablesList").SelectedIndex = 0;
                Control<TextBox>(window, "ValueBox").Text = "12";
                EditorWindowTestSupport.ClickNamed(window, "ChangeValueButton");

                return (window.Intent.Value, workspace.Variables[0].LiteralValue);
            });

            Assert.Equal(12.0, intentValue);
            Assert.Equal(10.0, rowValue);
        }

        // ================================================================ 7, 8: borrar y desvincular

        [Fact]
        public void BORRAR_CON_CONSUMIDORES_ENSENA_LAS_DEPENDENCIAS()
        {
            var text = StaTestRunner.Run(() =>
            {
                var workspace = ConUnaVariable(
                    ProjectVariableScanEntry.Selective("D1", RackA, Doc(6.0, VarId), 1));
                var window = new RackProjectVariablesWindow(workspace);
                Control<ListBox>(window, "VariablesList").SelectedIndex = 0;

                return Control<TextBlock>(window, "ConsumersText").Text;
            });

            Assert.Contains("Rack A", text);
            Assert.Contains(Token, text);
        }

        [Fact]
        public void DESVINCULAR_TODOS_Y_ELIMINAR_EXIGE_CONFIRMACION_EXPLICITA()
        {
            var (enabledSin, intentSin, enabledCon, intentCon) = StaTestRunner.Run(() =>
            {
                var workspace = ConUnaVariable(
                    ProjectVariableScanEntry.Selective("D1", RackA, Doc(6.0, VarId), 1));
                var window = new RackProjectVariablesWindow(workspace);
                Control<ListBox>(window, "VariablesList").SelectedIndex = 0;

                var button = Control<Button>(window, "UnlinkAllDeleteButton");
                EditorWindowTestSupport.ClickNamed(window, "UnlinkAllDeleteButton");
                var sin = (button.IsEnabled, window.Intent);

                Control<CheckBox>(window, "UnlinkConfirmCheck").IsChecked = true;
                EditorWindowTestSupport.ClickNamed(window, "UnlinkAllDeleteButton");

                return (sin.IsEnabled, sin.Intent, button.IsEnabled, window.Intent);
            });

            Assert.False(enabledSin);
            Assert.Null(intentSin);
            Assert.True(enabledCon);
            Assert.Equal(ProjectVariableIntentKind.UnlinkAllAndDelete, intentCon.Kind);
            Assert.True(intentCon.Confirmed);
        }

        // ================================================================ 9, 10: reparar

        [Fact]
        public void UNA_REPARACION_AVISA_DE_QUE_SE_USARA_EL_LITERAL_ALMACENADO()
        {
            var (count, warning, literal) = StaTestRunner.Run(() =>
            {
                var workspace = ConUnaRota();
                var window = new RackProjectVariablesWindow(workspace);
                var list = Control<ListBox>(window, "BrokenList");
                list.SelectedIndex = 0;

                return (list.Items.Count,
                    Control<TextBlock>(window, "RepairWarningText").Text,
                    ((BrokenBindingRow)list.SelectedItem).StoredLiteral);
            });

            Assert.Equal(1, count);
            Assert.Equal(6.0, literal);
            Assert.Contains("valor tras reparar", warning);
            Assert.Contains("geometría puede cambiar", warning);
        }

        [Fact]
        public void REPARAR_NO_SE_EJECUTA_SIN_CONFIRMAR()
        {
            var (enabledSin, intentSin, intentCon) = StaTestRunner.Run(() =>
            {
                var window = new RackProjectVariablesWindow(ConUnaRota());
                Control<ListBox>(window, "BrokenList").SelectedIndex = 0;

                var button = Control<Button>(window, "RepairButton");
                EditorWindowTestSupport.ClickNamed(window, "RepairButton");
                var sin = (button.IsEnabled, window.Intent);

                Control<CheckBox>(window, "RepairConfirmCheck").IsChecked = true;
                EditorWindowTestSupport.ClickNamed(window, "RepairButton");

                return (sin.IsEnabled, sin.Intent, window.Intent);
            });

            Assert.False(enabledSin);
            Assert.Null(intentSin);
            Assert.Equal(ProjectVariableIntentKind.RepairBroken, intentCon.Kind);
            Assert.Equal(RackA, intentCon.RackId);
            Assert.True(intentCon.Confirmed);

            // I-48 G4B: reparar es del RACK. El intent ya no lleva alcance de propiedad, porque una reparacion
            // parcial no se puede aplicar: el ejecutor necesita un diseno efectivo COMPLETO.
            Assert.Null(intentCon.PropertyId);
        }

        // ---------------------------------------------------------------- I-48 G4B.1: la unidad es el RACK

        [Fact]
        public void EL_AVISO_DE_REPARACION_DICE_QUE_LA_UNIDAD_ES_EL_RACK_COMPLETO()
        {
            // La operacion es RepairBroken(rackId) y retira TODOS los vinculos rotos reparables del rack. Un
            // aviso que hable de "esta propiedad" hace creer al usuario que confirmo solo la fila seleccionada.
            var warning = StaTestRunner.Run(() =>
            {
                var window = new RackProjectVariablesWindow(ConUnaRota());
                Control<ListBox>(window, "BrokenList").SelectedIndex = 0;
                return Control<TextBlock>(window, "RepairWarningText").Text;
            });

            Assert.Contains(RackA, warning);
            Assert.Contains("todos los vínculos rotos", warning.ToLowerInvariant());
            Assert.DoesNotContain("esta propiedad", warning);
        }

        /// <summary>
        /// Un batch SINTETICO de dos bindings. El catalogo productivo declara una sola propiedad vinculable, asi
        /// que <c>Workspace.Build</c> no puede construir |B| &gt; 1 todavia: la presentacion se prueba sobre la
        /// costura pura. Registrar una segunda propiedad real sigue siendo G4E.
        /// </summary>
        private static BrokenBindingRow FilaConBatchDeDos()
        {
            var batch = new RackRepairBatch(
                RackA,
                "Rack A",
                new[]
                {
                    new RepairBinding(Token, VarId, 6.0),
                    new RepairBinding("test.betaDepth", Otra, 48.5),
                });

            return new BrokenBindingRow(
                RackA, "Rack A", Token, VarId, 6.0, "detalle", batch, null);
        }

        [Fact]
        public void EL_AVISO_COMUNICA_LOS_DOS_BINDINGS_COMPLETOS_DEL_BATCH()
        {
            var warning = ProjectVariableRepairText.Describe(FilaConBatchDeDos());

            // El tamano del conjunto, y que son TODOS.
            Assert.Contains("2", warning);
            Assert.Contains("TODOS", warning);
            Assert.Contains(RackA, warning);
            Assert.Contains("no solo la fila seleccionada", warning);

            // Los tres datos de CADA binding, incluido el que no esta seleccionado.
            Assert.Contains(Token, warning);
            Assert.Contains(VarId, warning);
            Assert.Contains("6", warning);

            Assert.Contains("test.betaDepth", warning);
            Assert.Contains(Otra, warning);
            Assert.Contains("48.5", warning);

        }

        [Fact]
        public void CON_UNA_SOLA_ROTA_EL_AVISO_SIGUE_SIENDO_CORRECTO_Y_NO_MIENTE_SOBRE_EL_TAMANO()
        {
            var batch = new RackRepairBatch(RackA, "Rack A", new[] { new RepairBinding(Token, VarId, 6.0) });
            var row = new BrokenBindingRow(RackA, "Rack A", Token, VarId, 6.0, "detalle", batch, null);

            var warning = ProjectVariableRepairText.Describe(row);

            Assert.Contains("(1)", warning);
            Assert.Contains(Token, warning);
            Assert.Contains(VarId, warning);
            Assert.Contains("valor tras reparar 6", warning);
            Assert.DoesNotContain("test.betaDepth", warning);
        }

        [Fact]
        public void EL_AVISO_DE_REPARAR_DICE_LA_OPCION_DE_UNA_LISTA_Y_NO_SU_NUMERO()
        {
            // I-74 Lote 07, re-revisión, C: the number of an option lives only in the session; the warning says the option.
            var code = RackCad.Application.ProjectVariables.ChoiceCodes.Of("Minimal");
            var batch = new RackRepairBatch(RackA, "Rack A", new[] { new RepairBinding("selective.dimensions", VarId, code) });
            var row = new BrokenBindingRow(RackA, "Rack A", "selective.dimensions", VarId, code, "detalle", batch, null);

            var warning = ProjectVariableRepairText.Describe(row);

            Assert.Contains("(valor tras reparar Mínimo)", warning);
            Assert.DoesNotContain("Minimal", warning);
        }

        [Fact]
        public void UNA_FILA_SIN_BATCH_NO_OFRECE_NINGUN_ALCANCE()
        {
            // Rack bloqueado: no hay batch, asi que no hay nada que prometer.
            var row = new BrokenBindingRow(
                RackA, "Rack A", Token, VarId, 6.0, "detalle", null, "motivo del bloqueo");

            var warning = ProjectVariableRepairText.Describe(row);

            Assert.Contains("no se puede reparar", warning);
            Assert.Contains("motivo del bloqueo", warning);
            Assert.DoesNotContain("valor tras reparar", warning);
        }

        [Fact]
        public void LOS_RACKS_SIN_AUTORIDAD_AUTHORED_SE_MUESTRAN_COMO_DIAGNOSTICO()
        {
            // Dos hermanas divergentes: el rack no aporta ninguna fila reparable, pero su razon queda visible.
            var texto = StaTestRunner.Run(() =>
            {
                var window = new RackProjectVariablesWindow(ConHermanasDivergentes());

                // Y aun forzando la confirmacion y el clic: no hay fila que reparar, asi que no nace intent.
                Control<CheckBox>(window, "RepairConfirmCheck").IsChecked = true;
                EditorWindowTestSupport.ClickNamed(window, "RepairButton");

                return (
                    Control<TextBlock>(window, "RepairAuthorityText").Text,
                    Control<ListBox>(window, "BrokenList").Items.Count,
                    Control<Button>(window, "RepairButton").IsEnabled,
                    window.Intent);
            });

            Assert.Contains("no coinciden", texto.Item1);
            Assert.Contains("divergentes", texto.Item1);
            Assert.Equal(0, texto.Item2);
            Assert.False(texto.Item3);
            Assert.Null(texto.Item4);
        }

        [Fact]
        public void LA_CASILLA_DE_CONFIRMACION_TAMBIEN_HABLA_DEL_RACK_COMPLETO()
        {
            // La confirmacion es el consentimiento; si dice menos que la accion, el consentimiento no cubre lo
            // que se va a aplicar.
            var content = StaTestRunner.Run(() =>
            {
                var window = new RackProjectVariablesWindow(ConUnaRota());
                Control<ListBox>(window, "BrokenList").SelectedIndex = 0;
                return Control<CheckBox>(window, "RepairConfirmCheck").Content as string;
            });

            Assert.Contains("rack", content.ToLowerInvariant());
            Assert.Contains("todos", content.ToLowerInvariant());
        }

        // ---------------------------------------------------------------- I-48 G4B: el rack bloqueado

        [Fact]
        public void UN_RACK_BLOQUEADO_MUESTRA_SUS_FILAS_PERO_NO_DEJA_REPARAR()
        {
            var (count, enabled, warning, intent) = StaTestRunner.Run(() =>
            {
                var window = new RackProjectVariablesWindow(ConUnRackBloqueado());
                var list = Control<ListBox>(window, "BrokenList");
                list.SelectedIndex = 0;

                // Incluso confirmando: el boton sigue apagado y el clic no produce intent.
                Control<CheckBox>(window, "RepairConfirmCheck").IsChecked = true;
                EditorWindowTestSupport.ClickNamed(window, "RepairButton");

                return (list.Items.Count,
                    Control<Button>(window, "RepairButton").IsEnabled,
                    Control<TextBlock>(window, "RepairWarningText").Text,
                    window.Intent);
            });

            // Diagnostico SI: las dos filas se ven.
            Assert.Equal(2, count);

            // Accionable NO.
            Assert.False(enabled);
            Assert.Null(intent);
        }

        [Fact]
        public void UN_RACK_BLOQUEADO_NO_PROMETE_EL_LITERAL_ALMACENADO()
        {
            // Prometerlo seria prometer un cambio que no se puede aplicar en absoluto mientras el rack lleve un
            // estado fatal. La ventana no deduce eso: lo lee del veredicto que trae la fila.
            var warning = StaTestRunner.Run(() =>
            {
                var window = new RackProjectVariablesWindow(ConUnRackBloqueado());
                Control<ListBox>(window, "BrokenList").SelectedIndex = 0;
                return Control<TextBlock>(window, "RepairWarningText").Text;
            });

            Assert.Contains("no se puede reparar", warning);
            Assert.Contains("diagnóstico", warning);
            Assert.DoesNotContain("valor tras reparar", warning);
        }

        // ================================================================ 11, 12: el registro que no se lee

        [Fact]
        public void UN_REGISTRO_ILEGIBLE_DEJA_LA_VENTANA_BLOQUEADA()
        {
            var (editable, banner, newEnabled) = StaTestRunner.Run(() =>
            {
                var window = new RackProjectVariablesWindow(
                    Workspace(ProjectVariablesReadResult.Unreadable("registro corrupto")));

                return (Control<System.Windows.Controls.Panel>(window, "EditorPanel").IsEnabled,
                    Control<TextBlock>(window, "BlockedText").Text,
                    Control<Button>(window, "NewButton").IsEnabled);
            });

            Assert.False(editable);
            Assert.Contains("registro corrupto", banner);
            Assert.False(newEnabled);
        }

        [Fact]
        public void UN_MAJOR_INCOMPATIBLE_DEJA_LA_VENTANA_BLOQUEADA()
        {
            var editable = StaTestRunner.Run(() =>
            {
                var window = new RackProjectVariablesWindow(
                    Workspace(ProjectVariablesReadResult.IncompatibleMajor("major 9")));

                return Control<System.Windows.Controls.Panel>(window, "EditorPanel").IsEnabled;
            });

            Assert.False(editable);
        }

        /// <summary>Sobre un registro corrupto tampoco se ofrece «crea tu primera variable».</summary>
        [Fact]
        public void UN_REGISTRO_ILEGIBLE_NO_PRODUCE_NINGUN_INTENT()
        {
            var intent = StaTestRunner.Run(() =>
            {
                var window = new RackProjectVariablesWindow(
                    Workspace(ProjectVariablesReadResult.Unreadable("registro corrupto")));

                Control<TextBox>(window, "NameBox").Text = "Holgura";
                Control<TextBox>(window, "ValueBox").Text = "10";
                EditorWindowTestSupport.ClickNamed(window, "NewButton");
                return window.Intent;
            });

            Assert.Null(intent);
        }
    }
}
