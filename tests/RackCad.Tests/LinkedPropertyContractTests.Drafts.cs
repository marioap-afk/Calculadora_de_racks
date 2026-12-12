using System.Linq;
using RackCad.Application.Persistence;
using RackCad.Application.ProjectVariables;
using RackCad.Application.Systems.Selective;
using RackCad.Application.Systems.Shared;
using RackCad.Application.VentanaRackCad;
using RackCad.Application.Workspace;
using Xunit;
using static RackCad.Tests.PostPeralteCommitFixture;

namespace RackCad.Tests
{
    /// <summary>
    /// I-74 Lote 03 (P-L03-01): la parte de la batería por catálogo que va por la ventana. Cada fila, de rack o de familia, también las sintéticas,
    /// se abre, se vincula, se escribe, se inserta y se copia con las mismas reglas de la puerta, sin una línea por fila.
    /// </summary>
    public partial class LinkedPropertyContractTests
    {
        [Theory]
        [MemberData(nameof(LinkedPropertyContractCases.All), MemberType = typeof(LinkedPropertyContractCases))]
        public void POR_LA_PUERTA_SE_ABRE_SE_VINCULA_SE_ESCRIBE_Y_SE_DESVINCULA(string token)
        {
            var caso = LinkedPropertyContractCases.Of(token);
            var dibujado = Borrador.Texto(caso.Unlinked(caso.Frozen));

            var borrador = Borrador.Abierto(caso, dibujado, caso.Valid);
            Borrador.Vincular(caso, borrador, dibujado);
            var vinculado = Borrador.Escrito(caso, borrador, dibujado, caso.Valid);

            Assert.Equal(X, Borrador.Documento(vinculado).PropertyValues[token].VariableId);
            Assert.Equal(caso.Frozen, caso.Literal(Borrador.Documento(vinculado)));
            var confirmado = RackDoorRules.ConfirmSelectiveWrite(2, RackA, vinculado, true, Borrador.Vistas(vinculado), Read(Registry(caso.Valid)), caso.Context);
            Assert.NotNull(confirmado);
            Assert.True(confirmado.IsLinked(caso.Property));

            // Abierto otra vez, manda la variable; desvincular deja su valor como literal del rack.
            var otra = Borrador.Abierto(caso, vinculado, caso.OtherValid);
            Assert.Equal(caso.OtherValid, caso.Effective(otra.Design));
            Assert.Null(otra.SetLinkedSource(caso.Property, LinkedPropertyEditState.Literal(caso.OtherValid), caso.OtherValid).Error);
            var suelto = Borrador.Documento(Borrador.Escrito(caso, otra, vinculado, caso.OtherValid));
            Assert.False(suelto.HasBindingEntry(caso.Property));
            Assert.Equal(caso.OtherValid, caso.Literal(suelto));
        }

        [Theory]
        [MemberData(nameof(LinkedPropertyContractCases.All), MemberType = typeof(LinkedPropertyContractCases))]
        public void SE_INSERTA_CON_SU_VINCULO(string token)
        {
            var caso = LinkedPropertyContractCases.Of(token);
            var nuevo = Borrador.NuevoVinculado(caso);
            var registro = Read(Registry(caso.Valid));

            var plan = SelectiveDoorInsertion.PlanNewRack(
                new SelectiveDoorWrite(3, new SessionId(1), RackA, string.Empty, nuevo.Design, nuevo.System, nuevo.LinkedPropertyFinalStates,
                    new[] { RackViewAddress.Fondo(0) }, NewRack: true, Carrier: nuevo.Carrier, Products: nuevo.Products),
                false, caso.Context, registro, "Selectivo 1");

            Assert.True(plan.CanInsert, plan.Reason);
            Assert.Equal(caso.Frozen, caso.Literal(Borrador.Documento(plan.SealedJson)));
            var colocado = RackDoorRules.ConfirmSelectiveInsertion(3, RackA, Borrador.Vistas(plan.SealedJson), registro, caso.Context, plan);
            Assert.NotNull(colocado);
            Assert.True(colocado.IsLinked(caso.Property));
            Assert.Equal(caso.Valid, caso.Effective(colocado.EffectiveDesign()));
        }

        [Theory]
        [MemberData(nameof(LinkedPropertyContractCases.All), MemberType = typeof(LinkedPropertyContractCases))]
        public void SE_DUPLICA_Y_SE_VUELVE_A_ABRIR_CON_SU_VINCULO(string token)
        {
            var caso = LinkedPropertyContractCases.Of(token);
            var nuevo = Borrador.NuevoVinculado(caso);

            var copia = SelectiveDoorInsertion.PlanCopy(nuevo, RackB, null, Read(Registry(caso.Valid)), caso.Context);
            Assert.True(copia.CanCopy, copia.Reason);
            Assert.Equal(RackB, copia.Document.Id);
            Assert.True(copia.Read.IsLinked(caso.Property));

            // «Volver a abrir»: el mismo rack, con el valor de ahora.
            var reabierto = SelectiveDoorInsertion.PlanCopy(nuevo, RackA, nuevo.Name, Read(Registry(caso.OtherValid)), caso.Context);
            Assert.True(reabierto.CanCopy, reabierto.Reason);
            Assert.Equal((RackA, X), (reabierto.Document.Id, reabierto.Document.PropertyValues[token].VariableId));
            Assert.Equal(caso.OtherValid, caso.Effective(reabierto.Read.EffectiveDesign()));
            Assert.Equal(caso.Frozen, caso.Literal(reabierto.Document));
        }

        [Theory]
        [MemberData(nameof(LinkedPropertyContractCases.Synthetic), MemberType = typeof(LinkedPropertyContractCases))]
        public void SIN_LA_FILA_LA_PUERTA_RECHAZA_SU_TOKEN(string token)
        {
            var caso = LinkedPropertyContractCases.Of(token);

            var leido = Borrador.Leido(caso, Borrador.Texto(caso.Linked()), caso.Valid, SelectiveLinkedContext.Of(LinkedPropertyContractCases.Catalog));

            Assert.False(leido.Opens);
            Assert.Null(leido.EffectiveDesignJson);
            Assert.Contains(token, leido.Reason);
        }

        /// <summary>Las ayudas de esta mitad: el borrador, como la ventana lo abre, y lo que hace la orden con él.</summary>
        private static class Borrador
        {
            private static readonly SelectivePalletDesignStore Store = new SelectivePalletDesignStore();

            internal static string Texto(SelectivePalletDesignDocument documento) => Store.Serialize(documento);

            internal static SelectivePalletDesignDocument Documento(string texto) => Store.Deserialize(texto);

            internal static SelectiveDesignRead Leido(LinkedPropertyContractCase caso, string texto, double x, SelectiveLinkedContext contexto = null)
                => RackDoorRules.AnswerForSelectiveOpen(1, RackA, RackEmbedDocument.KindSelective, texto, Read(Registry(x)), contexto ?? caso.Context);

            internal static SelectiveDraftEditor Abierto(LinkedPropertyContractCase caso, string texto, double x, SelectivePalletDesignDocument portador = null)
            {
                var leido = Leido(caso, texto, x);
                Assert.True(leido.Opens, leido.Reason);
                var borrador = new SelectiveDraftEditor(caso.Context);
                if (portador == null) borrador.SetOpening(leido.Opening);
                else borrador.SetCarrier(portador);
                Assert.True(borrador.LoadFrom(leido.EffectiveDesign(), leido.LinkedPropertyStates, leido.Name, leido.LinkedVariableNames), borrador.LastError);
                return borrador;
            }

            /// <summary>Vincula la propiedad a la única variable que la puerta ofrece para ella.</summary>
            internal static void Vincular(LinkedPropertyContractCase caso, SelectiveDraftEditor borrador, string texto)
            {
                Assert.True(Leido(caso, texto, caso.Valid).LinkedOptions.TryGetValue(caso.Property, out var opciones), "La puerta no ofrece " + caso.Token);
                var estado = LinkedPropertyEditState.Reference(caso.Frozen, Assert.Single(opciones.Options).VariableId);
                string motivo = null;
                var fallo = Record.Exception(() => motivo = borrador.SetLinkedSource(caso.Property, estado, caso.Valid).Error);
                Assert.True(fallo == null && motivo == null, "El borrador no vincula " + caso.Token + ": " + (fallo?.Message ?? motivo));
                Assert.Equal(caso.Valid, caso.Effective(borrador.Design));
            }

            internal static SelectiveDraftSnapshot NuevoVinculado(LinkedPropertyContractCase caso)
            {
                var portador = caso.Unlinked(caso.Frozen);
                var borrador = Abierto(caso, Texto(portador), caso.Valid, portador);
                Vincular(caso, borrador, Texto(portador));
                return borrador.SnapshotForWrite();
            }

            /// <summary>Lo que «Actualizar» deja en el dibujo: el plan de la puerta y la reconciliación de la orden.</summary>
            internal static string Escrito(LinkedPropertyContractCase caso, SelectiveDraftEditor borrador, string dibujado, double x)
            {
                var foto = borrador.SnapshotForWrite();
                var escritura = new SelectiveDoorWrite(2, new SessionId(1), RackA, foto.Name, foto.Design, foto.System, foto.LinkedPropertyFinalStates,
                    Opening: foto.Opening);
                var plan = RackDoorRules.PlanSelectiveApply(RackEmbedDocument.KindSelective, dibujado, Read(Registry(x)), escritura, caso.Context);
                Assert.True(plan.CanWrite, plan.Reason);
                var hecho = LinkedPropertyReconciler.Reconcile(plan.Saved, foto.Design, foto.LinkedPropertyFinalStates, Read(Registry(x)), RackA, foto.Name, caso.Context);
                Assert.True(hecho.IsSuccess, hecho.Error);
                return Texto(hecho.Authored);
            }

            internal static RackSiblingView[] Vistas(string texto) => new[] { RackEmbedDocument.ViewFrontal, RackEmbedDocument.ViewPlanta }
                .Select((vista, i) => new RackSiblingView("DEF-" + i, new RackEmbedDocument
                {
                    Kind = RackEmbedDocument.KindSelective, View = vista, Section = -1, Id = RackA, Design = texto,
                })).ToArray();
        }
    }
}
