using System;
using System.Collections.Generic;
using System.IO;
using System.Text.Json;
using RackCad.Application.Persistence;
using RackCad.Application.ProjectVariables;
using RackCad.Domain.Systems.Selective;
using Xunit;

namespace RackCad.Tests
{
    /// <summary>
    /// I-47 gate G10 — el camino REAL de guardado deja de fabricar un documento nuevo.
    ///
    /// <para>
    /// <c>From(design, id, name)</c> construye desde el DOMINIO, y el dominio no tiene version, ni bindings,
    /// ni campos desconocidos. Usarlo para guardar un rack EXISTENTE destruye exactamente el estado que tiene
    /// que sobrevivir: el viaje <c>documento → dominio → documento</c> pierde por el camino todo lo que el
    /// diseño no sabe llevar. Guardar un rack existente ACTUALIZA su documento authored; no fabrica otro.
    /// </para>
    /// <para>
    /// Y hay un detalle que solo aparece en el camino real: el usuario puede RENOMBRAR el rack en el editor.
    /// El portador conserva la identidad, pero el nombre es del editor — asi que actualizar tiene que poder
    /// llevar el nombre nuevo sin tocar nada mas.
    /// </para>
    /// <para>
    /// La adopcion vive en el Plugin, que ninguna suite carga (ADR-0003): la conducta del portador se prueba
    /// aqui y que el camino real lo USE se fija con una guarda de fuente.
    /// </para>
    /// </summary>
    public class SelectiveAuthoredCarrierAdoptionTests
    {
        private const string RackId = "3f2b1c9e-6d4a-4f38-9b71-0c2a5e8d1f44";
        private const string VarId = "8a1d4e77-2c93-4b60-8f15-6e0b93a7c221";
        private const string Token = ProjectPropertyIds.SelectiveVerticalClearanceToken;

        private static SelectivePalletDesign Diseno(double clearance)
        {
            var design = new SelectivePalletDesign { VerticalClearance = clearance };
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

        private static SelectivePalletDesignDocument Guardado(
            double literal = 6.0,
            SelectivePropertyValueDocument binding = null,
            bool conEntrada = false,
            string extensionKey = null)
        {
            var doc = SelectivePalletDesignDocument.From(Diseno(literal), RackId, "Rack original");

            if (binding != null || conEntrada)
            {
                doc.PropertyValues = new Dictionary<string, SelectivePropertyValueDocument> { [Token] = binding };
                doc.SchemaVersion = SelectivePalletDesignDocument.PromotedSchemaVersion;
            }

            if (extensionKey != null)
            {
                doc.ExtensionData = new Dictionary<string, JsonElement>
                {
                    [extensionKey] = JsonDocument.Parse("7").RootElement,
                };
            }

            return doc;
        }

        private static SelectivePropertyValueDocument Ref(string id = VarId)
            => SelectivePropertyValueDocument.ToProjectVariable(id);

        // ================================================================ 1-3: lo que sobrevive a guardar

        [Fact]
        public void GuardarUnRackVINCULADO_CONSERVA_PropertyValues()
        {
            var guardado = Guardado(binding: Ref()).WithDesign(Diseno(99.0), RackId, "Rack renombrado");

            Assert.True(guardado.TryGetBinding(ProjectPropertyIds.SelectiveVerticalClearance, out var id));
            Assert.Equal(VariableId.Parse(VarId), id);
        }

        [Fact]
        public void GuardarUnRackVINCULADO_CONSERVA_ExtensionData_Y_SchemaVersion()
        {
            var guardado = Guardado(binding: Ref(), extensionKey: "DeUnBuildPosterior")
                .WithDesign(Diseno(99.0), RackId, "Rack renombrado");

            Assert.True(guardado.ExtensionData.ContainsKey("DeUnBuildPosterior"));
            Assert.Equal(SelectivePalletDesignDocument.PromotedSchemaVersion, guardado.SchemaVersion);
        }

        [Fact]
        public void GuardarUnRackVINCULADO_CONSERVA_EL_LITERAL_CONGELADO()
        {
            var guardado = Guardado(literal: 6.0, binding: Ref()).WithDesign(Diseno(99.0), RackId, "Rack renombrado");

            Assert.Equal(6.0, guardado.VerticalClearance);
        }

        // ================================================================ 4: presente pero ininterpretable

        [Fact]
        public void UnaEntradaDeBindingININTERPRETABLE_TAMPOCO_SOBRESCRIBE_EL_LITERAL()
        {
            var kindRaro = Guardado(literal: 6.0, binding: new SelectivePropertyValueDocument { Kind = "futureKind", VariableId = VarId })
                .WithDesign(Diseno(99.0), RackId, "Rack renombrado");

            var idRoto = Guardado(literal: 6.0, binding: Ref("no-es-un-guid"))
                .WithDesign(Diseno(99.0), RackId, "Rack renombrado");

            var entradaNula = Guardado(literal: 6.0, conEntrada: true)
                .WithDesign(Diseno(99.0), RackId, "Rack renombrado");

            Assert.Equal(6.0, kindRaro.VerticalClearance);
            Assert.Equal(6.0, idRoto.VerticalClearance);
            Assert.Equal(6.0, entradaNula.VerticalClearance);
        }

        // ================================================================ 5: sin binding, el literal SI cambia

        [Fact]
        public void GuardarUnRackNO_VINCULADO_ADOPTA_EL_NUEVO_LITERAL()
        {
            var guardado = Guardado(literal: 6.0).WithDesign(Diseno(99.0), RackId, "Rack renombrado");

            Assert.Equal(99.0, guardado.VerticalClearance);
        }

        // ================================================================ el renombrado del editor

        [Fact]
        public void ACTUALIZAR_LLEVA_EL_NOMBRE_NUEVO_Y_CONSERVA_LA_IDENTIDAD()
        {
            var guardado = Guardado(binding: Ref()).WithDesign(Diseno(7.0), RackId, "Rack renombrado");

            Assert.Equal(RackId, guardado.Id);
            Assert.Equal("Rack renombrado", guardado.Name);
        }

        [Fact]
        public void SIN_NOMBRE_NUEVO_SE_CONSERVA_EL_DEL_PORTADOR()
        {
            var guardado = Guardado(binding: Ref()).WithDesign(Diseno(7.0));

            Assert.Equal("Rack original", guardado.Name);
            Assert.Equal(RackId, guardado.Id);
        }

        // ================================================================ 6: un rack NUEVO sigue igual

        [Fact]
        public void UN_RACK_NUEVO_SIGUE_CONSTRUYENDOSE_DESDE_From()
        {
            var nuevo = SelectivePalletDesignDocument.From(Diseno(6.0), RackId, "Rack nuevo");

            Assert.Equal(6.0, nuevo.VerticalClearance);
            Assert.Equal(SelectivePalletDesignDocument.CurrentSchemaVersion, nuevo.SchemaVersion);
            Assert.Null(nuevo.PropertyValues);
        }

        [Fact]
        public void EL_RESTO_DEL_ESTADO_PERSISTIDO_SE_ACTUALIZA_CON_EL_DISENO()
        {
            var editado = Diseno(6.0);
            editado.Bays[0].Levels.Add(new SelectiveCell
            {
                Pallet = new Tarima { Frente = 48, Alto = 40 },
                PalletCount = 1,
                BeamId = "BEAM_A",
                BeamPeralte = 4.5,
            });

            var guardado = Guardado(binding: Ref()).WithDesign(editado, RackId, "Rack renombrado");

            Assert.Equal(2, guardado.Bays[0].Levels.Count);
        }

        // ================================================================ I-74 (P-27): guardar con las holguras y con el peralte

        private const string VarTolerancia = "5d9e2a10-77b4-4c31-8e06-2f9a4b7c1d38";
        private const string VarPeralte = "33333333-3333-3333-3333-333333333333";

        private static ProjectVariablesReadResult Registro()
        {
            var document = ProjectVariablesDocument.CreateNew();
            document.Variables = new List<ProjectVariableDocument>
            {
                Variable(VarId, "Holgura General", 10.0),
                Variable(VarTolerancia, "Tolerancia General", 3.0),
                Variable(VarPeralte, "Peralte General", 3.5),
            };
            return ProjectVariablesReadResult.Readable(document);
        }

        private static ProjectVariableDocument Variable(string guid, string name, double value)
            => new ProjectVariableDocument
            {
                VariableId = guid,
                Name = name,
                Type = VariableType.Length.ToString(),
                Definition = new ProjectVariableDefinitionDocument { Kind = "literal", Value = value },
            };

        /// <summary>
        /// K. Con las dos holguras vinculadas, lo que el clasico guarda es el documento de la base: el que componian, antes de I-74, el
        /// portador (el diseño editado, con la version, el mapa y los campos desconocidos del guardado) y los estados finales de las dos
        /// holguras (sus literales comprometidos). El oraculo se compone a mano con esa receta.
        /// </summary>
        [Fact]
        public void GuardarConLasHOLGURAS_VINCULADAS_DA_EL_MISMO_DOCUMENTO_QUE_EN_LA_BASE()
        {
            var guardado = Guardado(literal: 6.0, binding: Ref(), extensionKey: "DeUnBuildPosterior");
            guardado.PalletTolerance = 2.0;
            guardado.PropertyValues[ProjectPropertyIds.SelectivePalletToleranceToken] = Ref(VarTolerancia);

            // El clasico muestra (y devuelve en su diseño) los efectivos: 10 y 3, y una edicion legitima de otro campo.
            var editado = Diseno(10.0);
            editado.PalletTolerance = 3.0;
            editado.PostPeralte = 3.25;
            var finales = new Dictionary<PropertyId, LinkedPropertyEditState>
            {
                [ProjectPropertyIds.SelectiveVerticalClearance] = LinkedPropertyEditState.Reference(6.0, VariableId.Parse(VarId)),
                [ProjectPropertyIds.SelectivePalletTolerance] = LinkedPropertyEditState.Reference(2.0, VariableId.Parse(VarTolerancia)),
            };

            var result = LinkedPropertyReconciler.Reconcile(guardado, editado, finales, Registro(), RackId, "Rack renombrado");
            Assert.True(result.IsSuccess, result.Error);

            var oraculo = SelectivePalletDesignDocument.From(editado, RackId, "Rack renombrado");
            oraculo.SchemaVersion = SelectivePalletDesignDocument.PromotedSchemaVersion;
            oraculo.VerticalClearance = 6.0;
            oraculo.PalletTolerance = 2.0;
            oraculo.PropertyValues = new Dictionary<string, SelectivePropertyValueDocument>
            {
                [Token] = Ref(),
                [ProjectPropertyIds.SelectivePalletToleranceToken] = Ref(VarTolerancia),
            };
            oraculo.ExtensionData = new Dictionary<string, JsonElement>
            {
                ["DeUnBuildPosterior"] = JsonDocument.Parse("7").RootElement,
            };

            var store = new SelectivePalletDesignStore();
            Assert.Equal(store.Serialize(oraculo), store.Serialize(result.Authored));
        }

        [Fact]
        public void GuardarUnPERALTE_VINCULADO_QUE_EL_EDITOR_NO_DECLARA_CONSERVA_EL_LITERAL_CONGELADO()
        {
            // C*. El peralte esta vinculado con el literal 3 congelado; el clasico no lo declara y devuelve en su diseño el efectivo
            // exacto (3.5). Guardar no reescribe el literal congelado con el efectivo.
            var guardado = Guardado(literal: 6.0);
            guardado.PostPeralte = 3.0;
            guardado.PropertyValues = new Dictionary<string, SelectivePropertyValueDocument>
            {
                [ProjectPropertyIds.SelectivePostPeralteToken] = Ref(VarPeralte),
            };
            guardado.SchemaVersion = SelectivePalletDesignDocument.PromotedSchemaVersion;

            var editado = Diseno(6.0);
            editado.PostPeralte = 3.5;
            var finales = new Dictionary<PropertyId, LinkedPropertyEditState>
            {
                [ProjectPropertyIds.SelectiveVerticalClearance] = LinkedPropertyEditState.Literal(6.0),
                [ProjectPropertyIds.SelectivePalletTolerance] = LinkedPropertyEditState.Literal(editado.PalletTolerance),
            };

            var result = LinkedPropertyReconciler.Reconcile(guardado, editado, finales, Registro(), RackId, "Rack original");

            Assert.True(result.IsSuccess, result.Error);
            Assert.Equal(3.0, result.Authored.PostPeralte);
            Assert.True(result.Authored.TryGetBinding(ProjectPropertyIds.SelectivePostPeralte, out var bound));
            Assert.Equal(VariableId.Parse(VarPeralte), bound);
            Assert.Equal(3.5, result.Effective.PostPeralte);
        }

        // ================================================================ guarda: el camino real lo USA

        private static DirectoryInfo RepoRoot()
        {
            var dir = new DirectoryInfo(AppContext.BaseDirectory);

            while (dir != null && !File.Exists(Path.Combine(dir.FullName, "RackCad.sln")))
            {
                dir = dir.Parent;
            }

            Assert.NotNull(dir);
            return dir;
        }

        private static string Commands()
            => File.ReadAllText(Path.Combine(
                RepoRoot().FullName, "src", "RackCad.Plugin", "RackSelectivoCommands.cs"));

        /// <summary>
        /// La propiedad que ninguna suite puede ejecutar: al editar un rack EXISTENTE, el camino real pasa el
        /// documento authored guardado al portador, en vez de reconstruirlo desde el dominio.
        /// </summary>
        [Fact]
        public void GUARDA_ElCaminoDeEDICION_PASA_EL_AUTHORED_GUARDADO()
        {
            var source = Commands();

            // I-48 G4C: el authored guardado sigue viajando por el camino de edicion, ahora al reconciler.
            Assert.Contains("saved, design, window.LinkedPropertyFinalStates", source);
        }

        [Fact]
        public void GUARDA_ElPortadorSE_USA_CuandoHayAuthoredExistente()
        {
            Assert.Contains("authored.WithDesign(", Commands());
        }

        /// <summary>Un rack NUEVO no tiene portador, asi que ese camino conserva <c>From(...)</c>.</summary>
        [Fact]
        public void GUARDA_LaInsercionNUEVA_CONSERVA_From()
        {
            Assert.Contains("SelectivePalletDesignDocument.From(design, id, name)", Commands());
        }
    }
}
