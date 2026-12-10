# I-74 — Discovery delta (Lote 01)

Completa el [Discovery](I-74-discovery.md) revisado (`c03c6fc4`) con lo que pidió la [revisión del Coordinador](../automation/decisions/I-74.md)
§3, y nada más. Base del código: `fb862336`, sin cambios en `origin/main` desde el reclamo. Etiquetas de LIFECYCLE §4.

## Δ-1 — DC-05: `RackSelectivoCommands` (hueco cerrado)

MEASURED (`Plugin/RackSelectivoCommands.cs`):
- `RACKSELECTIVO`/`RS` abre el clásico con `SelectiveEditorOpen.Resolve` (:77) y le pasa todos los estados del catálogo (:100); el clásico solo
  adjunta sus dos editores (`RackSelectiveWindow.xaml.cs:464-487, 3054-3072`).
- Crear o cambiar un vínculo solo se hace por `BindingIntent` → `ApplyBinding` → `SelectiveBindingIntentPreflight` (:104-108, :481-485), y el
  intento sale de esos dos editores. El clásico no puede vincular el peralte: no gana función.
- Insertar (:167) y actualizar (:290) reconcilian con los estados finales del clásico.
- `SerializeSelectiveDesign` con carrier (:548) solo es alcanzable sin carrier: su único llamador (:588) es una inserción nueva y usa `From`.

## Δ-2 — `WithDesign`: consumidores y consecuencias

- MEASURED: el único consumidor productivo con carrier es `LinkedPropertyReconciler.Reconcile` (:146). El del Plugin queda en Δ-1.
- Propuesta: `WithDesign` congela por presencia del vínculo todas las propiedades del catálogo, no solo `VerticalClearance`. Es lo que dice ya su
  propio comentario (`SelectivePalletDesignDocument.cs:336-349`): «Freezing is decided by PRESENCE of the binding entry».
- Consecuencias, MEASURED sobre el código y a demostrar con prueba:
  - `selective.verticalClearance`: idéntico; ya se congelaba.
  - `selective.palletTolerance`: hoy `WithDesign` escribe el valor editado y después `Apply` lo sustituye por `CommittedLiteral`, porque los dos
    editores la declaran. Con la regla nueva, `WithDesign` conserva el literal y `Apply` escribe el mismo `CommittedLiteral`. El documento final
    es idéntico en todos los caminos actuales.
  - `selective.postPeralte`: el literal congelado se conserva aunque el editor no lo declare.
- Las propiedades no vinculadas no cambian: sin vínculo no se congela nada.

## Δ-3 — Redondeo del clásico (I-64 S-02)

MEASURED:
- El clásico pinta el peralte general con `ToString("0.###", CultureInfo.InvariantCulture)` (`RackSelectiveWindow.xaml.cs:3192`) y lo relee al
  guardar con `UiSupport.TryNum` (:2854). La diferencia está declarada en `SelectiveDraftEditor.cs:133-136` (S-02): la ventana conserva la
  precisión completa y el clásico redondea a tres decimales en sus cajas.
- Así, un clásico que no tocó la caja devuelve exactamente `R(e) = parse(format(e, "0.###"))`, donde `e` es el efectivo de apertura.

Regla propuesta para un editor que no declara una propiedad vinculada: el valor editado `v` es compatible si `v == e` o `v == R(e)`; cualquier otro
valor es una modificación incompatible y la escritura se rechaza entera. No es una tolerancia: son los dos valores exactos que un editor sin
gesto puede devolver, el completo y el que el clásico muestra. Una edición real que dé exactamente `R(e)` no se distingue de no haber tocado la
caja. Su efecto es nulo: el efectivo sigue siendo el de la variable y el literal congelado no cambia, así que nada se pierde.

## Δ-4 — Concurrencia: apertura, final y registro vigente

MEASURED:
- `PlanSelectiveApply` (`RackCadRackDoor.cs:313-368`) relee el dibujo y el registro y compara `now` (dibujo actual) con `final`. También comprueba
  que el efectivo reconciliado con el registro vigente coincide con el del borrador («revalued»).
- `SelectiveEditorViewModel` guarda los estados de apertura (`_openedStates`, :665, :750) solo para recargar la base, y son `readonly`.
- `MarkWritten` (:1705-1719) renueva la base del diseño, pero no esos estados.
- `SelectiveDoorWrite` no transporta la apertura (:86-96). El puerto copia la petición con `with` (`RackCadRackDoorPort.cs:109-117`;
  `.UpdateAll.cs:44-58`), así que un miembro nuevo sobrevive sin tocar el puerto.

Diseño propuesto (CD-I74-03):
- **Observación de apertura**: copia inmutable que hace `SelectiveDraftEditor` al cargar, que la ventana no puede modificar, y que viaja en
  `SelectiveDraftSnapshot` → `SelectiveDoorWrite`. Es una sola por borrador y se renueva solo con una escritura confirmada.
- **Concurrencia en el dibujo**: para cada propiedad vinculada en la apertura o en el dibujo, apertura ≠ dibujo actual ⇒ rechazo sin escritura.
  Cubre la desvinculación con un conflicto concurrente.
- **Registro vigente**: los estados finales se reconcilian con el registro releído, y un efectivo distinto del que vio el borrador ⇒ rechazo.
  Cubre el vínculo creado en el borrador, la sustitución de expresión y el cambio concurrente de una dependencia nueva.
- **Renovación**: tras una escritura confirmada, la apertura pasa a ser el estado tal como `SelectiveEditorOpen` lo leería del documento
  escrito, para que una segunda edición no dé un falso conflicto. Riesgo: la forma persistida de una expresión puede no ser su texto en el
  borrador; se cubre con prueba (P-30).
- **Descartar y cancelar**: recargan con la apertura vigente.
- **Actualizar todo**: cada borrador lleva su apertura; la transacción sigue siendo todo o nada (`RackCadUpdateAllCommands`, cabecera).
- **Riesgo nuevo, MEASURED**: `SelectiveDraftEditor.FinalStatesFor` (:1168-1185) devuelve, para un literal que no es holgura, el
  `CommittedLiteral` de apertura. Con el peralte en el catálogo, una edición literal del peralte en la ventana se perdería al escribir. Se
  corrige leyendo el valor por descriptor (P-01 lo protege).

## Δ-5 — EXP-07 reevaluada

Sigue positiva, acotada a un archivo. MEASURED (`git diff $(merge-base) origin/architecture/workspace-persistente-rackcad-t6-lg`):
- Largueros toca `RackCadWindowViewModel.cs` en el registro de la petición (:115), los textos de espera (:369-374), el texto de ocupado (:673) y
  los caminos de parada (:710, :988) de su base.
- I-74 necesita dos llamadas del Selectivo: la apertura (`:509-510` en `fb862336`, para pasar opciones y contexto de autoría) y la escritura
  (`:577`, para pasar la apertura).
- No se solapan ni en texto ni en semántica.
- `RackCadRackDoorPort.cs` no hace falta tocarlo (Δ-4).
- Largueros parte de una base 250 commits detrás de `main` y tiene que rebasar de todos modos: quien integre segundo resuelve el texto.

Necesita que el Coordinador acredite el ownership y la secuencia antes de modificar el archivo (revisión §4).

## Δ-6 — EXP-09 / M-06 resuelta

- La regla «vinculable solo en formado» va en Application, en el dominio del Selectivo, y se invoca desde el resolvedor único
  `SelectiveEffectiveDesignResolver`, que es lo que comparten apertura, reconciliación, preflight, ejecutor, métricas, biblioteca y handler.
- El descriptor no cambia: sigue con cuatro accesores mecánicos y sin aplicabilidad. **M-06 = no activado**: el punto de extensión de I-48 se
  consume con una entrada y no se modifica.
- La ubicación exacta (dentro de `ResolveWith` tras mapear, o en un validador del Selectivo que el resolvedor llama) la decide el Architect
  (CD-I74-04).
- El gesto de la ventana se rechaza antes, en `SelectiveDraftEditor`: el cambio de tipo de cabecera deja de escribirse directamente desde el
  ViewModel (`SelectiveEditorViewModel.cs:2412-2424`).

## Δ-7 — EXP-01

- **Clase A cerrada por autoridad**: el Owner autorizó CD-I74-01 y CD-I74-02 ([decisiones](../automation/decisions/I-74.md) §4). El pin
  G10-Legacy se sustituye por las pruebas que fija CD-I74-01, y la decisión 12 se supera solo para el campo del lote. Ambas se registran como
  M-08 en el Freeze.
- **(a), clase B preliminar**, pendiente del Architect: el contrato raíz Length (`> 0`, ADR-0043 D2), el dominio global del consumidor
  (`BindingInspection.cs:493`, `> 0`) y la regla literal del peralte (`SelectiveDraftEditor.AllPosts.cs:147`, `!(v > 0) || IsInfinity`, que
  también excluye NaN) admiten exactamente el mismo conjunto: reales finitos `> 0`. Declarar el dominio como dato del descriptor no cambiaría
  ningún resultado para este consumidor. La discrepancia es de forma en la fuente histórica, no de comportamiento consumido.

## Δ-8 — Duplicar, insertar y biblioteca

- MEASURED: `RACKDUPLICAR` clona la definición y su carga útil con GUID nuevo (`RackDuplicarCommands.cs:91-101, 303`), así que el mapa de
  vínculos viaja tal cual (P-10).
- «Insertar vista» de un rack existente reconcilia con los estados finales: misma identidad, mismo vínculo.
- Un rack nuevo de la ventana, incluido su «Duplicar», que siembra un rack nuevo, nace con literales: A2-01, CD-I74-08.
- La biblioteca exporta el efectivo sin vínculos (`SelectiveLibraryExport.cs:36-91`).

## Disposición EXP tras el delta

- EXP-01: A cerrada por autoridad; (a) B pendiente del Architect.
- EXP-02: resuelta por CD-I74-04.
- EXP-04: positiva, contratos en la Proposal.
- EXP-05: obligaciones de prueba en la Proposal.
- EXP-06: resuelta por CD-I74-01 y CD-I74-05.
- EXP-07: positiva, acotada (Δ-5).
- EXP-08: seguimiento de `PalletTolerance`, sin medir y fuera del lote.
- EXP-09: cerrada, M-06 no (Δ-6).
- EXP-03: negativa.

No queda ninguna clase A abierta.
