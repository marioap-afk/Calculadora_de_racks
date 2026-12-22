# Paridad RackCad · Frente C · Materiales, BOM, comandos y persistencia

Alcance de este frente: claves M01–M10 y T01–T10 de [NEW-SYSTEM-CHECKLIST](../NEW-SYSTEM-CHECKLIST.md). La matriz por sistema está en [C.psv](C.psv).
Es una revisión **estática y documental**: no se ejecutaron suites ni AutoCAD.

| Dato | Valor |
|---|---|
| Base de producción | `aa6b06bf0` (main, I-82 a I-87 integradas) |
| I-79 L15, Torre de picking | `a3ef02fbe`, **sin integrar**. Revisada con `git show` y `git grep` sobre su SHA. Desciende de la base |
| I-88, Viga | `da6f3ca6a`, **sin integrar**. Misma forma de revisión. Desciende de la base |
| Columna | **No existe** en ninguna de las tres SHA (I-88 D-08 y D-10: primero las vigas) |
| Fecha | 2026-12-21 |

Las letras de PIC y VIG describen **solo** el código de su rama. No se trasladan al tronco. Tampoco se supone que esas ramas heredan funciones de
`main` posteriores a `aa6b06bf0`.

**Convención.** «Evidencia» es lo que se leyó en el código, las pruebas o los documentos, citado con su archivo y su símbolo. «Propuesta» es lo que este
frente sugiere y nadie ha decidido. Las dos van separadas en cada apartado.

## 1. Síntesis

1. **Piezas recicladas: no existen.** En ninguna de las tres SHA hay un campo, una regla, un catálogo ni un texto de interfaz para la procedencia
   nueva o reciclada de una pieza. M02 y M03 quedan en **F** para todos los sistemas, y M04 en **P**. No es una brecha de un sistema contra otro: el
   modelo entero carece del concepto. Antes de programar, el Owner tiene que dar la regla de negocio.
2. **El BOM es coherente entre sistemas** porque todo pasa por un único despacho por tipo, `KindHandlerRegistry.Default`, y por
   `ConsolidatedBomBuilder`. Las brechas reales son tres:
   - **Solo el Selectivo comprueba que todas sus vistas coinciden** antes de cotizar (`BomAuthoredAuthority.Resolve`). Los demás tipos cotizan la
     primera vista, salvo cuando tienen vínculos o partidas.
   - **El Push Back no separa camas de distinto BFR**. Es un límite conocido de I-83 que se conservó por decisión.
   - **La suma plana de piezas** de un rack no mira la descripción (`BillOfMaterials.FlattenToPieceTotals`).
3. **Mezzanine es el sistema con más huecos transversales**: no tiene partidas calculadas, RACKRENOMBRAR lo rehúsa, no tiene pestaña Propiedades,
   no aparece en el resumen del proyecto y no tiene fixture de Excel. PIC y VIG repiten el patrón en sus ramas: también se rehúsan en RACKRENOMBRAR
   y también quedan fuera del resumen.
4. **RACKEDITAR sigue abriendo el editor clásico Legacy** en seis tipos. La ruta soportada es RACKPROPIEDADES o RPR, o «Editar aquí» en la ventana.
   Por eso T02 queda en **P** en esos seis.
5. **La ayuda de la ventana** omite tres órdenes de usuario: RACKRENDIMIENTO, RACKALIGERAR y RACKRAMPAQUETE.
6. **El resumen del proyecto (I-63) no tiene interfaz**: `ProjectSummary` vive solo en Application y no lo usa ninguna pantalla ni orden (HANDOFF,
   I-63: «Sin UI, comandos ni cambios de dibujo»). T06 queda en **P** incluso para el Selectivo, y en **F** para MEZ, PIC y VIG, que además quedan
   fuera de la población.

## 2. Inventario de tipos (evidencia)

| Sistema | Tipo del sobre | Handler | Etiqueta en RACKLISTA | Etiqueta en ventana y BOM |
|---|---|---|---|---|
| Selectivo | `selective` | `SelectiveKindHandler` | Selectivo | Selectivo |
| Dinámico | `dynamic` | `DynamicKindHandler` | Sistema dinámico | Dinámico |
| Push Back, uno y dos sentidos | `pushback` (`PushBackSystem.IsComposite` distingue el compuesto) | `PushBackKindHandler` | Push Back | Push Back |
| Cantilever | `cantilever` | `CantileverKindHandler` | Cantilever | Cantilever |
| Cama de rodamiento suelta | `cama` | `CamaKindHandler` | Cama de rodamiento | Cama |
| Cabecera suelta, formada o estructural atornillada | `cabecera` | `CabeceraKindHandler` (`LooseCabecera`) | Cabecera | Cabecera |
| Mezzanine modulado | `mezzanine` | `MezzanineKindHandler` | Mezzanine | Mezzanine |
| Torre de picking | `picktower`, solo en a3ef02fbe | `PickTowerKindHandler` | Torre de picking | «Torre» en `BomLabel`; «Torre de picking» en la lista |
| Viga | `viga`, solo en da6f3ca6a | `SteelBeamKindHandler` | Viga | Viga |
| Columna | — | — | — | — |

Fuentes: `src/RackCad.Application/Persistence/RackEmbedDocument.cs` (`IsKnownKind`), `src/RackCad.Plugin/KindHandlers/KindHandlerRegistry.cs`
(`Default`), `src/RackCad.Application/Persistence/RackListBuilder.cs` (`KindLabel`) y `src/RackCad.UI/VentanaRackCad/RackListViewModel.cs`
(`KindOrder`).

**Herramientas y objetos auxiliares, que no son sistemas de racks.** El Larguero no tiene tipo de sobre ni handler: el registro lo excluye a
propósito. «Perfil estructural» (`RACKSECCION`) inserta secciones sin sobre de rack. RACKLAYOUT y RACKRELLENAR, RACKRENDIMIENTO y RACKALIGERAR,
RACKRAMPAQUETE, RACKPROYECTAR, RACKVARIABLES y la biblioteca de diseños son herramientas transversales. La cabecera y la cama sueltas sí son tipos
del dibujo, pero I-77-L02 §2 no las trata como «rack» para las partidas.

**Variantes de la Cabecera.** Hay que distinguirlas:
- la **formada** se cuenta con `BomBuilder.Build`, y RACKEDITAR abre el configurador clásico;
- la **estructural atornillada** (I-72, ADR-0053) se cuenta desde su modelo resuelto (`StructuralCabeceraBom`). RACKEDITAR la rehúsa y remite a la
  ventana (`LooseCabecera.ClassicEditNotice`);
- la **cabecera dentro de un sistema** no es tipo propio: cuenta en el BOM del sistema (`BomBuilder.SystemComponents`). La del mezzanine añade la
  subida del barandal (`MezzanineBom`, línea 120).

**Push Back de uno y dos sentidos.** Comparten tipo, handler, etiqueta y exportador. El compuesto se resuelve en `PushBackBomBuilder.Build`
(`system.IsComposite`). La invariancia del BOM con las cotas cubre los dos. Las pruebas de Excel con sistemas reales y las de partidas solo
construyen el de un sentido.

## 3. Brechas priorizadas por sistema

Prioridad: **A** puede dar un BOM o una cotización equivocados sin aviso. **B** es una función que falta o se rehúsa con su motivo. **C** es de
texto o de ayuda.

### Transversal, todos los sistemas

| Prio | ID | Brecha (evidencia) | Propuesta |
|---|---|---|---|
| A | M02, M03, M04 | Sin procedencia nueva o reciclada. `BomLine` y `BomComponent` solo tienen categoría, perfil, descripción, longitud, cantidad y calculadas | Que el Owner defina la regla. Después, un campo de procedencia por pieza o componente que entre en las dos claves de unión (`FlattenToPieceTotals` y `TotalKeyOf`), en la persistencia con fallback «nueva» y en las columnas del Excel |
| A | M06, M10 | `BomAuthoredAuthority.Resolve` aprueba la primera vista sin comparar el resto en todos los tipos menos el Selectivo, salvo cuando hay vínculos o partidas. I-47 G13 describía ese riesgo: el precio depende del orden de la tabla de bloques | Extender la comparación estructural de `SelectiveAuthoredAuthority` a los demás DTO. Su contrato ya es «incluir por defecto» |
| B | M08 | `FlattenToPieceTotals` agrupa por categoría, perfil y longitud, sin la descripción. `TotalKeyOf` sí la usa | Unificar la clave de la vista plana con la del total, o justificar la diferencia en un ADR |
| B | M07 | Copias = máximo de `DirectReferenceCount` entre las vistas. Una copia enlazada extra de una sola vista suma como copia física. Las referencias anidadas no cuentan | Decidir y documentar esa semántica en la guía del BOM. Hoy solo la explican comentarios del código |
| C | T10 | `RackCommandReference` no lista RACKRENDIMIENTO, RACKALIGERAR ni RACKRAMPAQUETE, y la nota de puertas de `RackCadHelpPage.xaml` tampoco las excluye | Añadirlas, o declararlas puertas |
| C | T01 | Hay tres tablas de etiquetas: «Sistema dinámico» contra «Dinámico» y «Cama de rodamiento» contra «Cama». `docs/ideas-futuras.md:2651` dice que RACKLISTA no traduce Push Back, y el código ya lo traduce | Una sola tabla de etiquetas. Retirar la entrada caduca de ideas-futuras |

### Selectivo

Es la referencia.
- **B** en T02: RACKEDITAR abre el editor Legacy (`SelectiveKindHandler.Edit` → `RackSelectivoCommands.EditSelective`).
- **B** en T06: es el único con métricas Supported, pero el resumen no se ve en ninguna parte del producto.

### Dinámico

- **B** en T06: métricas NotSupported en el resumen del proyecto.
- **B** en T02: RACKEDITAR abre el editor Legacy, o lo rehúsa si hay campos con variables (`DynamicEffectiveDesign.ClassicEditNotice`).
- **C** en T01: la etiqueta difiere entre RACKLISTA y la ventana.

### Push Back, uno y dos sentidos

- **A** en M08: dos Push Back de distinto BFR y el mismo largo de cama salen como una partida. `PushBackBomBuilder` da a la cama la descripción
  «Cama». Límite conocido de I-83 §4.
- **B** en PB2, M05 y M09: el mismo código que PB1, pero sin prueba de partidas ni de Excel con un compuesto.
- **B** en T02 y T06, como el Dinámico.

### Cantilever

- **B** en M06: no compara sus vistas.
- **B** en M07 y M10: sin prueba propia de lectura del BOM ni de invariancia con las cotas.
- **B** en T05: tiene planta (`CantileverViewPlanBuilder`, `Planta`), pero falta probar el layout.
- **B** en T06: NotSupported.
- **P** en T09: RAM Elements es el único sistema exportable, una estación cada vez y con dos secciones verificadas.

### Cama de rodamiento

M05 es **N** por decisión: «no son un rack» (I-77-L02 §2). T05 es **N**: no tiene vista en planta. T09 es **N**. **C** en T01 por la etiqueta.

### Cabecera

- **A** en M08: la partida toma el perfil del poste izquierdo. Una cabecera con postes distintos, girada en un rack y sin girar en otro, da dos
  partidas (I-83 §4).
- M05 es **N** por decisión.
- **B** en T02: la formada abre el clásico y la estructural se rehúsa.
- **B** en T05: no se verificó el layout de una cabecera suelta.

### Mezzanine modulado

| Prio | ID | Evidencia |
|---|---|---|
| B | M05 | `MezzanineKindHandler.BuildBom` no llama a `RackBomItems`, al contrario que el Selectivo, del que se arma |
| B | T04 | `RackRenameReading.cs:144` lo rehúsa: «cámbiale el nombre en su página». Está registrado en `docs/ideas-futuras.md` como pendiente |
| B | T06 | No está en `RackMetricDefinitionProjection.KnownKinds` ni en `ProjectPopulation.SystemOrder`: sale excluido como tipo desconocido y no cuenta en el total de racks del resumen |
| B | T02 | Sin pestaña Propiedades (`MezzanineDoorRules.NoPropertiesText`) |
| B | M09, M07, M10 | Sin fixture de Excel, sin prueba de lectura del BOM y sin prueba de invariancia con las cotas |
| — | T05 | **N**, diferencia legítima: «ya es el acomodo de sus racks» (`MezzanineDoorRules.NoWarehouseText`) |

### Torre de picking, solo en a3ef02fbe

- **B** en T04 y T06: igual que el Mezzanine (`RackRenameReading.cs:148` en su SHA). No cambia `ComputedParameters`.
- **C** en T01: `BomLabel` es «Torre» y la lista dice «Torre de picking».
- **V** en T05: RACKLAYOUT y la ventana rehúsan la torre con `PickTowerDoorRules.NoWarehouseText`. RACKRELLENAR y RACKALMACENLEER no tienen ese
  rehúse en esa SHA. Las plantas de nivel se marcan `planta-nivel` (`PickTowerDesign.LevelPlan`). Falta verificar si `RackCommandSupport.IsPlantaView`
  las toma como planta o si la orden responde «no tiene vista en planta», que sería un mensaje engañoso.
- **Diferencias propias en el BOM**: columna «Parte» (`BomParts`). Dos piezas iguales de partes distintas van en dos líneas del rack. El total del
  dibujo las une, porque `TotalKeyOf` no incluye la parte. No trasladar este cambio de `BillOfMaterials` al tronco sin revisión.
- M05 es **S** en su rama: el handler pasa por `RackBomItems`.

### Viga, solo en da6f3ca6a

- **B** en T04 y T06: se rehúsa y queda excluida del resumen.
- **B** en M05: el handler no pasa por `RackBomItems`, y el primer lote no lo pide.
- **B** en T02: sin pestaña Propiedades (`SteelBeamDoorTexts.NoProperties`).
- T05 es **N** por decisión: la viga «se copia, no se acomoda».
- M04 es **P**: BOM sin peso, por el alcance del lote.

### Columna

**N** en todas las claves, con la misma razón para todas: no hay tipo, documento, handler ni página en ninguna SHA revisada. Se comprobó contra
`RackSystemKind` en da6f3ca6a, que termina en `Mezzanine = 8` y `SteelBeam = 9`. Es una iniciativa en diseño, no un sistema con brechas sueltas.

## 4. N agrupadas, F y diferencias de diseño legítimas

**N agrupadas.**
- **COL** se evalúa cuando exista el módulo.
- **CAB y CAM en M05**: I-77-L02 §2 dice: «La cama, la cabecera y el larguero sueltos: no son un rack y no tienen frentes ni niveles que medir».
- **CAM en T05 y T09**: la cama no tiene planta propia ni es estructura principal.
- **MEZ, PIC y VIG en T05**: cada uno se rehúsa con un mensaje propio porque no es un rack de rejilla.

**F.**
- **M02 y M03 en todo**: el concepto no existe.
- **PB1 y PB2 en M08**: el BFR no aparece en la partida.
- **MEZ en M05, T04 y T06**.
- **PIC y VIG en T04 y T06**.
- **VIG en M05**.
- **T09 en todo menos CAN y CAM**: RACKRAMPAQUETE rehúsa cualquier tipo que no sea Cantilever. Esa F registra que no hay soporte. No dice que sea
  obligatorio: las cargas siguen diferidas (ADR-0017).

**Diferencias legítimas, que no son brechas.**
- El Mezzanine y la Viga abren la ventana con RACKEDITAR. Los seis tipos anteriores abren el editor Legacy, que no recibe arreglos (ADR-0052). La
  paridad se mide en la ventana.
- La torre rehúsa su esquema 1 de prueba con un mensaje (`PickTowerDocument.FirstSchemaText`). Ese esquema no lo escribió ninguna versión publicada.
- DIN, PB y CAM no guardan el nombre dentro del diseño. Duplicarlos y renombrarlos solo cambia el sobre y el rótulo (`RackDesignName`).
- Los mensajes de la línea de órdenes del Plugin van sin acentos por convención (`RackLegacyEditorAdvisory`).

## 5. Pasos de reproducción

Hacerlo en AutoCAD 2025 sobre una **copia** del dibujo, con el DLL Debug de la SHA indicada. Seguir
[validacion-manual-autocad](../guias/validacion-manual-autocad.md).

1. **M06, vistas que no coinciden en un tipo que no es Selectivo** (base). En un dibujo de prueba, dar a dos vistas de un mismo Cantilever o de una
   misma Cabecera diseños distintos. Una forma es pegar en el dibujo una definición de otra versión con el mismo GUID. Abrir RACKBOMTOTAL o la página
   BOM. **Esperado hoy**: cotiza sin aviso la primera vista de la tabla de bloques. En un Selectivo, el mismo caso queda fuera con su motivo.
2. **M08, Push Back de distinto BFR** (base). Dibujar dos Push Back con el mismo largo de cama y distinto BFR. En «Total del dibujo» salen como una
   partida. Con dos Dinámicos salen como dos.
3. **M07, copia enlazada de una sola vista** (base). Insertar un Selectivo con frontal y planta. Hacer COPY solo de la planta, dos veces. El BOM
   cuenta tres copias del rack.
4. **T04 en el Mezzanine** (base). Ejecutar RACKRENOMBRAR sobre un mezzanine: se rehúsa con su texto. Repetirlo con la torre (a3ef02fbe) y con la
   viga (da6f3ca6a). **T06** no se puede reproducir en AutoCAD porque no hay superficie. Se comprueba en la lógica: una población con un sobre
   `mezzanine` pasada por `ProjectPopulation` sale `Excluded(KindUnknown)`. Es una propuesta de prueba, no se ejecutó.
5. **T05 en la torre** (a3ef02fbe). Ejecutar RACKRELLENAR y elegir una torre. Anotar el mensaje y compararlo con el de RACKLAYOUT, que nombra la
   torre.
6. **T10** (base). Abrir la página «Ayuda» de la ventana y buscar «ALIGERAR». Resultado: «Ninguna orden coincide».
7. **M02 a M04** (todas las SHA). Buscar en la ventana del editor y en el Excel del BOM cualquier columna o campo de procedencia. No existe.

## 6. Fuentes de pruebas consultadas

Solo se leyeron, no se ejecutaron:

- `tests/RackCad.Tests/Workspace/RackBomReadingTests.cs`: lectura del BOM de SEL, DIN, PB y CAM.
- `tests/RackCad.Tests/ConsolidatedBomBuilderTests.cs`.
- `tests/RackCad.Tests/BomExcel/BomExcelRealSystems.cs` e `I83BomTotalAndRackTableTests.cs`: Excel de seis tipos, con el Push Back de un sentido.
- `tests/RackCad.Tests/DimensionViewsPhysicalAndBomInvarianceTests.cs`: SEL de dos fondos, DIN, PB de uno y de dos sentidos.
- `tests/RackCad.Tests/BomItemsTests.cs` y `CustomBomItemTests.cs`.
- `tests/RackCad.Tests/RackDuplicationPlanTests.cs` y `DimensionViewsRestampTests.cs`.
- `tests/RackCad.Tests/I81RunTests.cs`, `I81DesignNameTests.cs` y `tests/RackCad.UI.Tests/I81BatchRig.cs`.
- `tests/RackCad.Tests/Performance/I82AnalyzerTests.cs` e `I82LightenRulesTests.cs`.
- `tests/RackCad.Tests/WarehouseGridPlannerTests.cs`, `WarehouseAutoFillTests.cs` y `tests/RackCad.UI.Tests/Workspace/RackCadWarehousePageTests.cs`.
- `tests/RackCad.UI.Tests/Workspace/RackCadUtilitiesTests.cs`: censo de la ayuda, 22 órdenes.
- `tests/RackCad.Tests/Mezzanine/*`: hay pruebas de BOM por área, frentes y paneles, pero ninguna de exportación ni de lectura consolidada.
- En a3ef02fbe: `tests/RackCad.Tests/PickTower/PickTowerDesignTests.cs`, que incluye el BOM de la ventana.
- En da6f3ca6a: `tests/RackCad.Tests/SteelBeams/*`.

Documentos de apoyo: [I-77-L02](../initiatives/I-77-L02-bom-otros-sistemas.md), [I-83](../initiatives/I-83-bom-total-y-excel-individual.md),
[I-81, evidencia](../automation/evidence/I-81-evidence.md), [I-82 a I-87, validación conjunta](../automation/evidence/I-82-I-87-conjunta.md),
[I-78 L05](../initiatives/I-78-L05-mezzanine-modulado.md), [ideas-futuras](../ideas-futuras.md) §I-78 Lote 5 y [ARCHITECTURE](../ARCHITECTURE.md)
§4.1 a §4.5.

## 7. Límites de esta auditoría

- Las letras **S** acreditan la lógica en el código y en las pruebas leídas. Lo que pasa en el dibujo (U, REDO, rótulos, lectura de la planta) solo
  se confirma en AutoCAD. Donde no hay prueba ni validación del Owner, queda **P** o **V**.
- No se recorrieron todos los constructores de BOM línea por línea. Cada afirmación de agrupación cita el símbolo leído.
- La ausencia de piezas recicladas se constató en las tres SHA, en el modelo (`BomLine`, `BomItemDocument`) y en los documentos de plan, no solo por
  una búsqueda literal.
