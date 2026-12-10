# I-74 — Proposal V1 (Lote 01: peralte general de poste formado vinculable en Selectivo)

Estado: **PROPUESTA, no congelada.** Arquetipo **FOUNDATION EVOLUTION** (Coordinador). Base `fb862336`. Fuentes:
- [Discovery](I-74-discovery.md) (`c03c6fc4`) y su [delta](I-74-discovery-delta.md).
- [Decisiones](../automation/decisions/I-74.md) §§3-4: revisión del Coordinador CD-I74-01..09 y autorizaciones del Owner.

Lo que aquí se fija es lo congelable de LIFECYCLE §6. Nombres de helpers y archivos exactos son orientativos.

## 1. Alcance

Una propiedad vinculable nueva, `selective.postPeralte`, para el peralte general de poste de un Selectivo **formado**:
- Authored: `SelectivePalletDesignDocument.PostPeralte`; efectivo: `SelectivePalletDesign.PostPeralte`.
- `VariableType.Length`, pulgadas, ámbito rack.
- En la ventana RackCad se puede editar como literal, referencia `=Variable` o fórmula; se ve la fuente, la expresión y el efectivo; se desvincula.
- Los cambios de variable se propagan por el flujo vigente.

**No-objetivos**, los del mandato ([decisiones](../automation/decisions/I-74.md) §1) y además:
- Funciones nuevas en el clásico y cambios en sus archivos.
- Corregir `PalletTolerance` (EXP-08).
- Refresco automático de borradores.
- Vincular un rack aún no insertado (CD-I74-08).
- Cambiar las holguras en la ventana: siguen de solo lectura cuando están vinculadas.

## 2. Autoridad

| Dato | Autoridad única |
|---|---|
| Identidad de la propiedad | Una entrada del catálogo cerrado `SelectiveLinkedProperties` (descriptor mecánico de I-48, sin cambios de forma) |
| Valor efectivo del general | `SelectiveEffectiveDesignResolver` (I-47/I-49); nadie más evalúa |
| Peralte por poste | Sin cambio: `PostPeraltes[i] > 0` propio, o el general efectivo (`SelectiveGeometryResolver`) |
| Peralte en estructural | El perfil seleccionado (I-72/ADR-0053); el vínculo es incompatible (regla del dominio Selectivo, §5) |
| Medio frente que cabe | `SelectiveSegmentFit`, a través de **una** guarda Application que comparten el borrador y la propagación |
| Estado de un vínculo en la escritura | `PlanSelectiveApply` + `LinkedPropertyReconciler` (los de hoy) |

## 3. Persistencia

- Sin schema ni DTO nuevos. El vínculo es una entrada de `PropertyValues` con el token, y promueve la línea de forma pegajosa como hoy
  (`ResolveWriteVersion(…, true)`), sin bajar la línea estructural 3.0 (ADR-0054).
- `WithDesign` congela el literal de **toda** propiedad del catálogo por presencia del vínculo ([delta](I-74-discovery-delta.md) Δ-2): la
  holgura vertical sigue igual y la horizontal da el mismo documento final.
- Se conservan `ExtensionData`, los desconocidos y el fallback legacy.
- Un build anterior que lea el token falla cerrado (`UnknownPropertyId`), que es el contrato vigente de I-48.

## 4. Comportamiento observable

- **Ventana, rack formado ya insertado.** «Lo esencial» › «Peralte del poste» pasa a ser un editor vinculable que reutiliza
  `LinkedPropertyEditSession` como autoridad de edición, con `LinkedPropertyEditor` o un equivalente fino (CD-I74-02).
  - Enter confirma y Escape cancela; diagnósticos de I-49.
  - Mientras gobierna una fuente, los escritores literales del general («Lo esencial» y «Aplicar a todos») no escriben y dicen por qué.
  - Un efectivo nuevo pasa por la guarda de medios frentes antes de entrar al borrador.
  - Nada escribe el DWG hasta Actualizar o Actualizar todo.
- **Ventana, rack nuevo o «Duplicar» del borrador.** Solo literal, con el texto «Se vincula una vez insertado el rack».
- **Ventana, rack estructural.** Campo de solo lectura «Lo da el poste seleccionado», como hoy.
  - Cambiar a estructural con vínculo se rechaza y pide desvincular primero.
  - El cambio de tipo de cabecera pasa a hacerse por un método de `SelectiveDraftEditor`.
- **Holguras**: sin cambios en la ventana y en el clásico.
- **Clásico** (CD-I74-01, sin tocar sus archivos):
  - Abre un rack con el peralte vinculado mostrando el efectivo.
  - Guardar sin tocar la caja conserva vínculo y literal.
  - Cambiar la caja a un valor incompatible rechaza la escritura entera con un motivo que manda a la ventana.
  - Lo demás se edita igual que hoy.
- **Propagación** (RACKVARIABLES, página Variables, Actualizar todo): un cambio de variable que mueve el general efectivo de un rack no se
  aplica si un medio frente de ese rack que cabía deja de caber. Se rechaza toda la mutación, con el rack y el frente.
- **Borradores desactualizados**: «cambió… cierra y vuelve a abrir», como hoy (CD-I74-07).

## 5. Semántica de fallo (todas fail-closed y visibles; nada parcial)

| Caso | Dónde | Resultado |
|---|---|---|
| Efectivo `<= 0`, no finito, variable ausente, tipo incompatible, ciclo, dependencia fallida, expresión inválida | Resolvedor/inspección de I-49 | Sin resolución, sin escritura; códigos vigentes |
| Documento estructural con el vínculo | Regla del dominio Selectivo invocada por el resolvedor | Falla cerrado en apertura, reconciliación, preflight y ejecutor; ubicación exacta: Q-A1 |
| Medio frente que cabía y deja de caber | Guarda única (borrador y ejecutor) | Rechazo de toda la operación; defectos previos no cuentan |
| Edición incompatible desde un editor que no declara la propiedad | `LinkedPropertyReconciler` | Rechazo; compatibles solo `e` y `R(e) = parse(format(e,"0.###"))` (Δ-3) |
| Apertura ≠ dibujo actual en una propiedad vinculada | `PlanSelectiveApply` | Rechazo sin escritura |
| Efectivo reconciliado con el registro vigente ≠ el del borrador | `PlanSelectiveApply` | Rechazo sin escritura |
| Fallo de geometría al redibujar | Ejecutor/escritores vigentes | Transacción abortada (sin cambio) |

`Rack.*` sigue sin admitirse en propiedades de diseño (ADR-0049). Ningún caso usa cero, el último valor válido ni el literal congelado como
éxito.

## 6. Contratos que cambian (M-05)

- `SelectiveDraftSnapshot` y `SelectiveDoorWrite` llevan una **observación de apertura** inmutable, distinta de los estados finales.
  - La crea el borrador al cargar y la renueva solo una escritura confirmada, a la forma que `SelectiveEditorOpen` leería del documento escrito.
  - El puerto la conserva con `with`, sin tocarlo.
  - Toda escritura de un rack existente desde la ventana la lleva; un rack nuevo no la tiene y no admite vínculo.
- `SelectiveDesignRead` lleva la proyección de opciones y el contexto de autoría (`LinkedPropertyOptionsResult`) que hoy se calcula y se
  descarta (`RackCadRackDoor.cs:290`).
- `PlanSelectiveApply` compara apertura con dibujo actual y finales con registro vigente (Δ-4).
- `SelectiveEffectiveOutcome` gana un resultado para la incompatibilidad estructural; el nombre lo da Q-A1.

## 7. Consumes / Extends / Introduces

- **Consumes**:
  - I-47/ADR-0034: authored/efectivo, `VariableId`.
  - I-49/ADR-0043: expresiones, inspección, preflight y ejecutor.
  - I-64/ADR-0052: ventana soportada, clásico legacy.
  - I-72/ADR-0053/0054: construcción estructural y línea 3.0.
  - `LinkedPropertyEditSession`/`LinkedPropertyEditor` (I-48/I-49).
- **Extends**:
  - Fundación vinculable de I-48: una entrada de catálogo, `WithDesign` congelando por descriptor y el reconciliador con la regla de propiedad
    no declarada.
  - Frontera de escritura de la ventana (I-64 A-14): observación de apertura.
  - Propagación de I-49: guarda de medios frentes.

  La entrada factual de FOUNDATIONS se redacta antes de READY-04.
- **Introduces**: nada transversal. La guarda de medios frentes se extrae de `KeepingTheSplits` (misma autoridad, ahora compartida) y la regla
  estructural es del dominio Selectivo.

## 8. Materialidad final y EXP

- M-01 sí: fuente nueva que gobierna el general; el perfil sigue mandando en estructural.
- M-02 sí: token nuevo; `WithDesign` congela por descriptor.
- M-03 sí: la ventana edita vínculos; el clásico rechaza la edición incompatible.
- M-04 sí: tres fallos nuevos visibles.
- M-05 sí: §6.
- **M-06 no** (Δ-6): el descriptor no cambia.
- M-07 no.
- M-08 sí: sustituye el pin G10-Legacy de I-49 y supera la decisión 12 de I-64 en un campo, ambos autorizados por el Owner; además EXP-01(a)
  como clase B.

No se propone ADR nuevo; el Architect puede exigirlo. Disposición EXP: [delta](I-74-discovery-delta.md), sección final; ninguna clase A abierta.

## 9. Invariantes → pruebas (RED esperado: la prueba falla si se retira la corrección)

| Inv. | Enunciado | Pruebas |
|---|---|---|
| I-01 | Una sola entrada nueva en el catálogo cerrado; descriptor mecánico | P-02, P-18 |
| I-02 | El literal authored no se reescribe al evaluar ni en editores que no declaran la propiedad | P-03..P-05, P-20, P-25..P-27 |
| I-03 | Postes heredados siguen al efectivo; propios, placas con peralte propio y cabeceras personalizadas no cambian; una variable nunca ejecuta «Aplicar a todos» | P-07, P-08 |
| I-04 | Efectivo inválido (§5, fila 1) no resuelve ni escribe | P-13 |
| I-05 | Medio frente que cabía y deja de caber ⇒ rechazo total en borrador, propagación, Actualizar y Actualizar todo; defectos previos no cuentan | P-14, P-23, P-31 |
| I-06 | Estructural: perfil manda; sin vínculo; transición con vínculo rechazada; documento con vínculo falla cerrado en todos los caminos | P-15, P-16, P-24 |
| I-07 | Literal, referencia y fórmula distintos; Enter/Escape/cancelar/descartar; nada escribe el DWG antes de Actualizar | P-11 |
| I-08 | Apertura ↔ dibujo y finales ↔ registro; renovación tras escritura confirmada; sin falso conflicto | P-17, P-22, P-28..P-30 |
| I-09 | Geometría, conexiones, vistas y BOM salen del mismo sistema resuelto | P-09 |
| I-10 | Guardar, reabrir, `RACKDUPLICAR` e «Insertar vista» conservan token, fuente y literal; biblioteca exporta efectivo; documentos anteriores sin cambio | P-10, P-18, P-20 |
| I-11 | Clearance y Tolerance: comportamiento idéntico en ventana, clásico y persistencia | P-19, P-27 |
| I-12 | Una edición literal del general en la ventana llega al documento (Δ-4, `FinalStatesFor`) | P-01 |
| I-13 | Un rack aún no insertado no se vincula | P-32 |

P-01..P-20 son las del mandato. Las demás:
- P-21 queda absorbida en P-26/P-27.
- P-22: apertura en `PlanSelectiveApply`.
- P-23: guarda en propagación.
- P-24: estructural con vínculo, en todos los caminos.
- P-25: redondeo del clásico sin edición.
- P-26: edición incompatible de un editor que no declara.
- P-27: authored de propiedades no declaradas, con las dos holguras.
- P-28: dependencia nueva cambiada en concurrencia.
- P-29: desvinculación con conflicto concurrente.
- P-30: Actualizar y segunda edición sin falso conflicto.
- P-31: Actualizar todo con un solo consumidor inválido.
- P-32: rack nuevo.

Sustituyen el pin de I-49: P-19, P-25, P-26, P-27 y una prueba de que el clásico no declara ni ofrece el peralte.
- Core: P-01..P-10 y P-12..P-31.
- UI focales de la ventana, en Habitual: P-01, P-11, P-14, P-15, P-30 y P-32.
- Se reutilizan los oráculos de `MultiPropertyRealProofTests`, `SelectivePeralteForAllPostsTests`, `SelectiveRackDoorTests`,
  `UpdateAllRunTests` y `LinkedPropertyReconcilerTests`.

## 10. Owner Validation (AutoCAD 2025, DLL Debug del worktree, identidad según la guía)

| OV | Escenario | Esperado |
|---|---|---|
| OV-01 | Dos Selectivos formados; variable Length 3 in; vincular ambos generales en la ventana; un poste con 4.5 in propio; variable a 3.5 in | Heredados a 3.5 en ambos; 4.5 intacto; vistas y BOM coherentes |
| OV-02 | Vincular por fórmula, modificarla, renombrar la variable, guardar y reabrir, desvincular | Fuente y expresión sobreviven; desvincular con la semántica vigente |
| OV-03 | Medio frente sensible; llevar la variable a un valor que lo rompe; editar en la ventana a ese valor; cancelar; deshacer | Diagnóstico con rack y frente; nada escrito; undo íntegro |
| OV-04 | Selectivo estructural; intentar pasar a estructural un formado vinculado | Peralte del perfil; transición rechazada hasta desvincular |
| OV-05 | Borradores abiertos; cambiar la variable; Actualizar todo | Rechazo de los desactualizados, todo o nada; reabrir y escribir funciona |
| OV-06 | Abrir un rack con peralte vinculado en `RACKEDITAR`; guardar sin tocar; cambiar el peralte y guardar | Vínculo y literal conservados; cambio rechazado con motivo |

## 11. Plan de gates

Una única corrida funcional autorizada:
1. RED de P-01..P-32 sobre la base.
2. Implementación.
3. Focales Core y UI.
4. Builds Debug de UI y Plugin.
5. Core Full y UI Full.
6. Push y CI exacto.

Después siguen READY-01..09, Candidato, conformidad de Architect y Coordinador, y OV-01..06 (LIFECYCLE §§7-9, AGENTS, WORKFLOW §11.5). Sin
gates por archivo ni por capa.

## 12. Allowlist definitiva propuesta

- Application:
  - `ProjectVariables/ProjectPropertyIds.cs`, `SelectiveLinkedProperties.cs` y `LinkedPropertyReconciler.cs`.
  - `Persistence/SelectivePalletDesignDocument.cs` (solo `WithDesign`).
  - `Systems/Selective/SelectiveEffectiveDesignResolver.cs`, más un archivo nuevo para la guarda de medios frentes y, según Q-A1, uno para la
    regla estructural.
  - `VentanaRackCad/SelectiveDraftEditor.cs`, `SelectiveDraftEditor.AllPosts.cs` y `RackCadRackDoor.cs`.
- UI:
  - `VentanaRackCad/SelectiveEditorViewModel.cs`, `SelectiveEditorViewModel.AllPosts.cs`, `SelectiveEditorView.xaml` (y su `.xaml.cs` si el
    control lo exige).
  - `VariablesPageViewModel.cs` (etiqueta) y `RackCadWindowViewModel.UpdateAll.cs` (:524).
  - **`RackCadWindowViewModel.cs` (:509-510, :577), compartido con Largueros**: pendiente de que el Coordinador acredite ownership y secuencia
    (Δ-5).
- Plugin: `ProjectVariableMutationExecutor.cs` (solo la llamada a la guarda).
- Pruebas: archivos focales nuevos; `LinkedPropertyFoundationTests.cs:150` y `G10LegacyEditorCharacterizationTests.cs:96-102`, sustituidos según
  CD-I74-01.
- Documentación:
  - Docs de I-74.
  - `docs/guias/variables-y-formulas.md` y la guía de la ventana, en el último gate de implementación.
  - Entrada de FOUNDATIONS antes de READY-04.
- Fuera: `RackSelectiveWindow*`, `RackCadRackDoorPort*`, catálogos, CSV, comandos y builders.

## 13. Riesgos

- R-1: `LinkedPropertyEditor` nació para code-behind (`Attach`, eventos). En la ventana MVVM puede necesitar un adaptador fino; nunca otra
  autoridad de edición.
- R-2: la forma persistida de una expresión puede diferir de su texto en el borrador; la renovación usa la forma leída (P-30).
- R-3: el cableado del ejecutor (Plugin) solo se verifica en AutoCAD (OV-03). La decisión vive en la guarda Application, probada en Core.
- R-4: `RackOutputVerdict.EvaluateStructural` lee el authored en la línea estructural (DC-05). Con I-06 no ve el vínculo; un documento editado
  por fuera seguiría su comportamiento actual. Se registra en `ideas-futuras.md`.
- R-5: intermitencia conocida de pruebas UI de binding; regla de `DataContext` en elemento propio.

## 14. Preguntas al Architect

- **Q-A1**: ubicación de la regla estructural: dentro de `ResolveWith` o en un validador del Selectivo que el resolvedor llama. Nombre del
  resultado.
- **Q-A2**: guarda de propagación: llamada desde el ejecutor (recomendado, no cambia la firma del preflight de I-49), o dentro del preflight
  añadiendo el catálogo como entrada.
- **Q-A3**: EXP-01(a) como clase B (Δ-7).
- **Q-A4**: la regla `e`/`R(e)` en el reconciliador genérico, con el formato `"0.###"` declarado como el de la UI de RackCad (S-02).
- **Q-A5**: `WithDesign` por descriptor más la comprobación en el reconciliador, frente a solo el reconciliador.

## 15. Paquete para la revisión adversarial (LIFECYCLE §5)

Va al Architect:
- Esta Proposal completa.
- El Discovery (`c03c6fc4`) y su delta, con EXP positivas y negativas.
- La revisión del Coordinador y las autorizaciones del Owner ([decisiones](../automation/decisions/I-74.md) §§3-4).
- Las fuentes consumidas: ADR-0034, 0043, 0049, 0052, 0053 y 0054.
- El código de la base `fb862336`.

La revisión declara `SAME-SESSION ROLE`, `SEPARATE SESSION` o `EXTERNAL HUMAN`. El veredicto `AGREED` exige cero REQUIRED abiertos sobre esta
versión exacta.
