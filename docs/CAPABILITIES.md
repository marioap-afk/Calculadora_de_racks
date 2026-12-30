# RackCad | Capacidades y arquitectura transversal

Frente D de la auditoría de paridad (arquitectura transversal). Documento **documental y estático**: no se ejecutó ninguna suite, ni
AutoCAD, ni se cambió producto, pruebas o CI. No contiene la matriz sistema × criterio, que pertenece a otro frente; aquí se describe
**dónde vive** cada capacidad, **quién es su autoridad** y **qué rompe la paridad por construcción**.

| Dato | Valor |
|---|---|
| Base de producción | `aa6b06bf0` (main, «Merge I-82 a I-87») |
| Ramas no integradas leídas | I-79 L15 `a3ef02fbe` (torre de picking) · I-88 `da6f3ca6a` (página «Viga»; I-88 entera entra a main el 2026-12-23, ver [matriz](FEATURE-PARITY.md)) |
| Relación con la base | `git merge-base` de las dos ramas con `aa6b06bf0` = `aa6b06bf0`: ambas parten de esta base |
| Método | `git grep`, `git show <sha>:<ruta>`, `git diff --name-status`, lectura de ficheros; sin checkout de las ramas |
| Checklist | [NEW-SYSTEM-CHECKLIST.md](NEW-SYSTEM-CHECKLIST.md) (73 criterios iniciales y 14 controles adicionales de la sección 7) |

**Convención de etiquetas.** **[E]** = evidencia leída en el código o los tests del SHA indicado (sin SHA = `aa6b06bf0`). **[P]** =
propuesta o inferencia de este frente, sin validar. **[R]** = hecho de una rama no integrada: **no** describe main, no se traslada al
tronco y no se asume que esa rama herede funciones posteriores a `aa6b06bf0`.

Rutas abreviadas: `D/` = `src/RackCad.Domain/`, `A/` = `src/RackCad.Application/`, `U/` = `src/RackCad.UI/`,
`P/` = `src/RackCad.Plugin/`, `T/` = `tests/RackCad.Tests/`, `TU/` = `tests/RackCad.UI.Tests/`.

---

## 1. Inventario de familias

### 1.1 Sistemas de racks

Un **sistema** es un rack con identidad propia en el dibujo: GUID, `Kind` en el sobre persistido, vistas ligadas y BOM.

| Sistema | `RackSystemKind` (número) | `Kind` del sobre | Etiqueta del registro | Handler del Plugin | `RACKEDITAR` abre | Estado |
|---|---|---|---|---|---|---|
| Selectivo | `SelectiveRack` (2) | `selective` | «Selectivo» | `SelectiveKindHandler` | editor **clásico** `RackSelectiveWindow` | main |
| Dinámico | `PalletFlow` (1) | `dynamic` | «Sistema dinámico» | `DynamicKindHandler` | editor **clásico** | main |
| Push Back, un sentido y dos | `PushBack` (5) | `pushback` | «Push Back» | `PushBackKindHandler` | editor **clásico** | main |
| Cantilever (línea) | `Cantilever` (6) | `cantilever` | «Cantilever» | `CantileverKindHandler` | editor **clásico** | main |
| Cama de rodamiento | `Cama` (3) | `cama` | «Cama de rodamiento» | `CamaKindHandler` | editor **clásico** | main |
| Cabecera suelta | `Selective` (0, nombre histórico) | `cabecera` | «Cabecera» | `CabeceraKindHandler` | editor **clásico** | main |
| Mezzanine modulado | `Mezzanine` (8, explícito) | `mezzanine` | «Mezzanine» | `MezzanineKindHandler` | **ventana RackCad**, página Mezzanine | main (I-78 L05) |
| Torre de picking | `PickTower` (7, **implícito**) | `picktower` | «Torre de picking» | `PickTowerKindHandler` | ventana RackCad | **[R]** `a3ef02fbe` |
| Viga suelta | `SteelBeam` (9, explícito) | `viga` | «Viga» | `SteelBeamKindHandler` | ventana RackCad | **[R]** `da6f3ca6a` |
| Columna | — | — | — | — | — | **no existe** en ningún SHA leído |

Evidencia **[E]**:

- Enumeración: `D/Systems/Shared/RackSystemKind.cs:4-37`. El comentario de `Mezzanine = 8` reserva el 7 para la torre de picking.
- Constantes `Kind` y lista de los conocidos: `A/Persistence/RackEmbedDocument.cs:17-35` (`IsKnownKind`).
- Registro de Application: `A/Systems/Shared/SystemRegistry.Default.cs:23-41`, con ocho descriptores, Larguero incluido.
- Registro del Plugin: `P/KindHandlers/KindHandlerRegistry.cs:56`, con siete handlers y sin Larguero.
- `RACKEDITAR`: `P/RackMenuCommands.cs:264-297` despacha a `handler.Edit`. Los seis handlers de main llaman a `Rack*Commands.Edit*`.
  Por ejemplo, `P/RackSelectivoCommands.cs:58` abre `RackSelectiveWindow` y escribe `RackLegacyEditorAdvisory.Write()` en
  `P/RackSelectivoCommands.cs:103`, según ADR-0052 sobre el editor clásico. `P/KindHandlers/MezzanineKindHandler.cs` abre
  `RackCadWindowShortcuts.Open(... MezzanineRack ...)`.
- **[R]** Torre de picking: `a3ef02fbe:D/Systems/Shared/RackSystemKind.cs:37` declara `PickTower,` sin número, y
  `a3ef02fbe:T/PickTower/PickTowerDesignTests.cs:337` fija `7`.
- **[R]** Viga: `da6f3ca6a:D/Systems/Shared/RackSystemKind.cs` declara `SteelBeam = 9`, con `KindSteelBeam = "viga"` y ADR-0085
  «la viga suelta es un rack del dibujo».
- **[E]** Columna: no aparece ni en `aa6b06bf0` ni en `da6f3ca6a`. En I-88 «columna» solo figura en comentarios de los
  extremos de la viga (`da6f3ca6a:D/Systems/SteelBeams/SteelBeam.cs`, `SteelBeamEndKind`). **[P]** Hay que tratarla como sistema en
  boceto. Su paridad no se puede auditar. **Actualización del 2026-12-23:** ya no. I-88 agrega `SteelColumn = 10` y
  `SteelFrame = 11` (ADR-0086 y ADR-0087), y las tres piezas tienen su columna en la [matriz](FEATURE-PARITY.md).

**Editor soportado.** La ventana RackCad (`U/VentanaRackCad/*`, puertas `A/VentanaRackCad/*Door.cs`, borradores
`A/VentanaRackCad/*DraftEditor*.cs`) es el editor soportado. El clásico (`U/Systems/*/Rack*Window`, `U/RackFrames/RackFrameConfigurator*`)
es Legacy: ADR-0052 y ADR-0084, sin arreglos y fuera de Full. **No se cuenta como paridad.** **[E]** En main, sin embargo,
**`RACKEDITAR` lleva a seis de los siete sistemas al editor clásico**. El camino soportado para editar un rack existente es
`RACKPROPIEDADES`/«Editar aquí» (`P/RackPropiedadesCommands.cs:44-67`, `RackCadShortcutTarget.RackProperties`). Ver X03.

### 1.2 Push Back: un sentido y dos sentidos

No son dos `Kind`: es **un** diseño con lado B opcional. **[E]**

- `D/Systems/PushBack/PushBackDesign.cs:24`: `Structure` es un `DynamicRackDesign`, porque Push Back compone el Dinámico.
- `D/Systems/PushBack/PushBackDesign.cs:70`: `IsComposite => SideB != null && SideB.IsPresent`.
- La misma noción tiene **cuatro nombres**:
  - `IsComposite` en Domain (`PushBackSystem.cs:47`) y en `A/Systems/PushBack/Pilot/PushBackPilotSystemRebuild.cs:58`;
  - `IsTwoSided` en el borrador (`A/VentanaRackCad/PushBackDraftEditor.cs:111`) y en la UI (`U/VentanaRackCad/PushBackEditorViewModel.cs:380`);
  - `HasSideB`, que además exige un frente activo en B (`A/VentanaRackCad/PushBackDraftEditor.Links.cs:95`);
  - `pushback.twoWay` en variables (`A/ProjectVariables/PushBackLinkedProperties.cs:103`).
- La frontal B de un rack de un sentido es una disposición propia de vista: `FrontalBOfOneWay`
  (`A/Systems/PushBack/Draft/PushBackViewDisposition.cs:13`).

### 1.3 Cabecera: variantes

| Variante | Dónde vive | Autoridad |
|---|---|---|
| **Cabecera suelta** formada, «Cabecera N» | `Kind = cabecera`, `RackSystemKind.Selective` | `A/RackFrames/LooseCabecera.cs:19`, para BOM, re-stamp y población |
| **Cabecera suelta estructural atornillada** | el mismo `Kind`, `FrameConstruction.StructuralBolted` | `D/RackFrames/FrameConstruction.cs` (ADR-0053); `StructuralCabeceraResolver`/`StructuralCabeceraBom` |
| **Cabecera calculada de un sistema** (Selectivo, Dinámico, Push Back) | dentro del diseño del sistema | `A/RackFrames/SystemCabecera.cs` («dispatch for rack systems that support both header constructions») |
| **Cabecera personalizada** por poste, módulo o línea | dentro del diseño | `A/Systems/Shared/RackHeaderType.cs`: un solo tipo por rack (I-72 A-8); la mezcla bloquea dibujo y BOM |
| **Plantilla de cabecera del dibujo** (I-76) | `DrawingCabeceraTemplateDocument` | `A/RackFrames/DrawingCabeceraTemplates.cs`; el peralte en la plantilla viene de ADR-0078 |
| Cabeceras del **Mezzanine** | líneas Selectivo dentro del mezzanine | `A/Systems/Mezzanine/MezzanineFrames.cs`, `MezzanineSources.cs`; sin cabecera estructural (contrato I-78 L05 §2) |
| **[R]** Cabecera de la **torre** | `a3ef02fbe:A/Systems/PickTower/PickTowerCabeceraTemplate.cs` | rama no integrada |

**[E]** El editor clásico no conoce la cabecera estructural. Por eso los handlers cortan con `StructuralRack.ClassicEditNotice` o
`LooseCabecera.ClassicEditNotice` antes de abrir el clásico (`P/KindHandlers/SelectiveKindHandler.cs`, `CabeceraKindHandler.cs`).

### 1.4 Componentes y herramientas auxiliares (no son sistemas)

| Elemento | Naturaleza | Evidencia |
|---|---|---|
| **Larguero** | componente visual + BOM. Tiene `RackSystemKind.Larguero` (4) y descriptor de biblioteca, pero **sin `Kind` embebido ni handler** | `SystemRegistry.Default.cs:33`; ausente en `RackEmbedDocument.IsKnownKind` y `KindHandlerRegistry` |
| **Perfil estructural** (`RACKSECCION`) | geometría insertada **sin** payload, GUID ni round-trip | ARCHITECTURE §4.4.2; `A/StructuralSections/*`; `A/VentanaRackCad/StructuralSectionDoor.cs` |
| Almacén (`RACKLAYOUT`, `RACKRELLENAR`, `RACKALMACEN*`) | herramienta sobre huellas resueltas | `A/Layout/*`, `A/VentanaRackCad/WarehouseLayoutDoor.cs`, `P/RackLayoutCommands*.cs` |
| Variables y fórmulas (`RACKVARIABLES*`) | registro del dibujo | `A/ProjectVariables/*`, `A/Expressions/*`, `A/Persistence/ProjectVariablesStore.cs` |
| Plantillas de dibujo (`RACKPLANTILLAS*`) | plantillas de cabecera y de sistema | `A/VentanaRackCad/DrawingTemplates*.cs`, `A/Persistence/DrawingTemplatesDocument.cs` |
| BOM total y por componentes (`RACKBOMTOTAL`, `RACKBOMLEER`) | agregador | `A/Bom/ConsolidatedBom.cs`, `A/BomItems/*`, `A/VentanaRackCad/RackBomPage.cs` |
| Propiedades personalizadas y parámetros calculados | metadatos del rack y resumen del proyecto | `A/CustomProperties/*`, `A/ComputedParameters/*` |
| Renombrado (`RACKRENOMBRAR`), duplicado (`RACKDUPLICAR`), lista (`RACKLISTA`) | operaciones por identidad | `A/Renaming/*`, `A/Persistence/RackDuplicationPlan.cs`, `A/Persistence/RackListBuilder.cs` |
| Rendimiento y Aligerar (`RACKRENDIMIENTO`, `RACKALIGERAR`) | operación sobre bloques, **sin despacho por `Kind`** | `A/Performance/*`, `P/Performance/*` (no contiene `RackEmbedDocument.Kind*`) |
| Proyección de vistas (`RACKPROYECTAR`) | vistas desde un rack existente | `P/Views/RackProjectionKindSessions.cs` |
| RAM Elements (`RACKRAMPAQUETE`) | exportación de análisis | `P/RackRamElementsCommands.cs`: solo Cantilever |
| Biblioteca de diseños (`RACKBIBLIOTECA*`) | archivos `.rackcad.json` | `A/Persistence/RackDesignLibrary.cs` |

---

## 2. Mapa de componentes

La tubería que declara ARCHITECTURE §2 se cumple por sistema con estas piezas. **[E]** Es el inventario de carpetas y ficheros de
`aa6b06bf0`.

```text
Domain (diseño)  ->  Application (resolver -> sistema -> builders de vista/BOM -> documento)  ->  UI (borrador + página)  ->  Plugin (handler + escritor + comando)
```

| Sistema | Diseño (D/) | Resolver y builders (A/) | BOM (A/) | Documento (A/Persistence) | Borrador y página | Escritura (P/) |
|---|---|---|---|---|---|---|
| Selectivo | `Systems/Selective/SelectivePalletDesign.cs` | `SelectiveGeometryResolver`, `Selective{Frontal,Lateral,Planta}Builder` | `SelectiveBomBuilder` | `SelectivePalletDesignDocument` + `SelectivePalletDesignStore` | `SelectiveDraftEditor*.cs` · `RackCadWindowViewModel.Selective.cs` | `Systems/Selective/*`, `RackSelectivo*` |
| Dinámico | `Systems/Dynamic/DynamicRackDesign.cs` | `DynamicRackSystemResolver`, `DynamicSystem*Builder` | `Systems/Dynamic/SystemBomBuilder` | `DynamicRackSystemDocument` | `DynamicDraftEditor*.cs` · `DynamicEditorViewModel*.cs` | `Systems/Dynamic/*` |
| Push Back | `Systems/PushBack/PushBackDesign.cs` (compone Dinámico) | `PushBackResolver`, `PushBackComposite*`, `PushBackSystem*Builder` | `PushBackBomBuilder` | `PushBackDesignDocument` | `PushBackDraftEditor*.cs` · `PushBackEditorViewModel*.cs` | `Systems/PushBack/*`, `RackPushBackWindowDrawing.cs` |
| Cantilever | `Systems/Cantilever/CantileverLineDesign.cs` | `Systems/Cantilever/*` (sección neutral, `PrismaticSectionInstance`) | `CantileverLineBomBuilder`, `CantileverStationBomBuilder` | `CantileverLineDocument` | `CantileverDraftEditor*.cs` · `CantileverEditorViewModel*.cs` | `Drawing/Cantilever/*` |
| Cama | `Systems/FlowBed/*` | `FlowBedLateralBuilder` (el Dinámico lo reutiliza) | `FlowBedBomBuilder` | `FlowBedDocument` | `CamaDraftEditor*.cs` · `CamaEditorViewModel*.cs` | `Systems/FlowBed/*` |
| Cabecera | `RackFrames/*` | `A/RackFrames/*` (`BracingPanelMemberBuilder`, `LateralHeaderLayoutBuilder`) | `LooseCabecera.BuildBom`, `StructuralCabeceraBom` | `RackFrameProjectDocument` | `CabeceraDraftEditor*.cs` · `CabeceraEditorViewModel*.cs` | `Drawing/LateralHeaderDrawer.cs` |
| Mezzanine | `Systems/Mezzanine/MezzanineRack.cs` | `Systems/Mezzanine/*` (14 ficheros; `MezzanineViews`, `MezzanineAssembly`) | `MezzanineBom` | `MezzanineDocument` + `MezzanineDesign.Read` | `MezzaninePage*.cs` (sin `*DraftEditor`) | `Drawing/Mezzanine/MezzanineWriter.cs` |
| **[R]** Torre | `a3ef02fbe:D/Systems/PickTower/PickTowerRack.cs` | `a3ef02fbe:A/Systems/PickTower/*` (17) | `PickTowerBom` | `PickTowerDocument` | `PickTowerDraftEditor`, `PickTowerPage*.cs` | `Drawing/PickTower/*` |
| **[R]** Viga | `da6f3ca6a:D/Systems/SteelBeams/SteelBeam.cs` | `da6f3ca6a:A/Systems/SteelBeams/*` (10) | `SteelBeamBom` (catálogo neutral) | `SteelBeamDocument` | `SteelBeamPage*.cs` | `Drawing/SteelBeams/SteelBeamWriter.cs` |

**Dos arquetipos de integración.** **[E]**/**[P]**

- **A, sistema «vinculado».** Selectivo, Dinámico, Push Back, Cantilever, Cama, Cabecera y **[R]** Torre. El handler resuelve el
  **diseño efectivo** con las variables (`*EffectiveDesign.ResolveDocument(..., projectVariables, ...)`) antes del BOM. Selectivo,
  Dinámico, Push Back y Cantilever añaden partidas personalizadas o calculadas (`RackBomItems.Build`, I-77 L02):
  `SelectiveKindHandler.cs:84`, `DynamicKindHandler.cs:59`, `PushBackKindHandler.cs:55`, `CantileverKindHandler.cs:68`, y
  **[R]** `a3ef02fbe:P/KindHandlers/PickTowerKindHandler.cs:44`.
- **B, sistema «autocontenido».** Mezzanine y **[R]** Viga. El handler lee con `XDesign.Read`, **ignora `projectVariables`**,
  no tiene partidas personalizadas y edita con `RackCadWindowShortcuts`. Evidencia: `P/KindHandlers/MezzanineKindHandler.cs:32-42` y
  `da6f3ca6a:P/KindHandlers/SteelBeamKindHandler.cs`. En el Mezzanine es una exclusión **declarada**: contrato I-78 L05 §2,
  «Variables en los campos del mezzanine… van en un lote siguiente».

**[P]** La diferencia entre A y B no está escrita en ningún descriptor. Hoy solo se deduce leyendo los handlers.

---

## 3. Fuentes de verdad

| Tema | Autoridad única | Consumidores que deben coincidir | Evidencia |
|---|---|---|---|
| Identidad del tipo | `RackSystemKind` (Domain) + `RackEmbedDocument.Kind*` (texto congelado) | registros, stores, handlers, UI | §1.1 |
| Persistencia del proyecto | `SystemRegistry.Default` (escribir, construir, ¿usable?) | `RackProjectStore`, biblioteca, validación | `SystemRegistry.Default.cs:23-41`; `T/SystemRegistryTests.cs:37,47` |
| Operaciones del Plugin por `Kind` | `KindHandlerRegistry` sobre `KindDispatch<T>` | `RACKEDITAR`, `RACKBOMTOTAL`, `RACKDUPLICAR`, `RACKLAYOUT` | `A/Persistence/KindDispatch.cs`; `T/KindDispatchTests.cs`; `T/KindHandlerGuardSourceTests.cs:32,44` |
| Sobre embebido | `RackEmbedDocument` + `RackEmbedComposer` + `RackEmbedStore` | todas las vistas de un GUID | ARCHITECTURE §4.1 |
| Nombre visible del sistema | **no hay una sola**, ver X05 | lista, BOM, biblioteca, variables, nombre lógico | `RackListBuilder.cs:86-95`, `IRackKindHandler.BomLabel`, `SystemRegistry` `LibraryLabel`, `RackLogicalNameAllocator.cs:23-29`, `LinkedRackDesign.cs:65-69` |
| Diseño efectivo (variables → valores) | `*EffectiveDesign` por sistema | dibujo, BOM, vista previa | `SelectiveKindHandler.cs` (comentario I-47 G13: «dos números para una misma propiedad») |
| Tipo de cabecera | `FrameConstruction` + `RackHeaderType.Require` | resolvers de Selectivo, Dinámico y Push Back; lectura (`StructuralSystemSchema.MixedRejection`) | §1.3 |
| Seguridad del Selectivo | `SelectiveSafetySelection.DeepCopy` + `SelectivePalletDesignDocument` From/ToDomain | resolver, vista por fondo, UI | AGENTS conv. 3; `T/AuthoredRawReaderSafetyCensusTests.cs` |
| Detalle de cotas | `DimensionDetail` / `DimensionViewVisibility` (`D/Systems/Shared/`) | builders de vista | persistido en Selectivo y Dinámico; Push Back por `Structure`; **[R]** Torre (`a3ef02fbe:.../PickTowerRack.cs:277-286`) |
| Catálogo de rack | `assets/catalogs/*.csv` vía `JsonRackCatalogProvider` | todos los sistemas formados | ARCHITECTURE §4.4 |
| Catálogo neutral de secciones | `structural-sections-*.csv` con lector estricto | Cantilever, `RACKSECCION`, RAM Elements, **[R]** Viga | ARCHITECTURE §4.4.1; `git grep StructuralSectionCatalog` |
| Población del proyecto | `ProjectPopulation.SystemOrder` | resumen, parámetros calculados | `A/ComputedParameters/ProjectPopulation.cs:175-183`; `T/ComputedParameters/ComputedParametersSummaryTests.cs:113` |

---

## 4. Sitios de extensión: lo que cuesta un sistema N+1

ARCHITECTURE §7.1 fija la prueba de fuego: «si obliga a editar stores o switches de otros sistemas, los contratos compartidos están
incompletos». `guias/agregar-un-sistema.md:128` afirma que con el handler «`RACKEDITAR`, `RACKBOMTOTAL`, `RACKDUPLICAR` y `RACKLAYOUT`
adoptan el sistema **sin una sola rama nueva**». Eso es cierto **para esas cuatro órdenes**. No vale para el resto. **[E]**

**Medición sobre las dos ramas no integradas** (`git diff --name-status aa6b06bf0 <sha> -- src assets`):

| Rama | Ficheros nuevos en `src/` | Ficheros existentes modificados (`src/` + `assets/`) |
|---|---|---|
| **[R]** I-79 L15 `a3ef02fbe` | 51 | 78 |
| **[R]** I-88 `da6f3ca6a` | 30 | 48 |
| **Modificados por las dos** | — | **38** |

Las dos ramas modifican estos 38 ficheros. Son el **contrato implícito de «agregar un sistema»** que hoy no está escrito en un solo
sitio:

- **Identidad y registros**: `D/Systems/Shared/RackSystemKind.cs`, `A/Persistence/RackEmbedDocument.cs`,
  `A/Systems/Shared/SystemRegistry.Default.cs`, `P/KindHandlers/KindHandlerRegistry.cs`.
- **Persistencia**: `A/Persistence/{RackProject,RackProjectDocument,RackDesignValidation,RackListBuilder,RackLogicalNameAllocator}.cs`,
  `A/Systems/Shared/AuthoredRawReader.cs` y **`A/Systems/PushBack/PushBackEditableStateOwnership.cs`**, un fichero de Push Back que
  lista los nombres de los huecos JSON de todos los sistemas (ver X02).
- **Renombrado**: `A/Renaming/{RackDesignName,RackRenameReading}.cs`.
- **Ventana RackCad**:
  - Application: `A/VentanaRackCad/{RackBomPage,RackCadClassicCommands,RackCadRackProperties,RackCadShortcuts,RackCadUtilities,DrawingTemplatesDoor,DrawingTemplatesRules}.cs`;
  - Plugin: `P/VentanaRackCad/RackCadRackDoorPort.cs`, `P/RackCadWindowShortcuts.cs`, `P/DrawingTemplatesData.cs`,
    `P/RackLayoutCommands.cs`;
  - UI: `U/VentanaRackCad/RackCadWindowView.xaml(.cs)`, `RackCadWindowViewModel{,.Bom,.Larguero,.Shortcuts,.StructuralSection,.Templates,.Warehouse}.cs`,
    `RackListViewModel.cs`, `TemplatesPageView.xaml`, `TemplatesPageViewModel.cs`.
- **Ayuda**: `U/RackCommandReference.cs`, `U/VentanaRackCad/RackCadHelpViewModel.cs`.

**Censo de sitios de despacho por `Kind` en main.** No es una matriz de paridad: cuenta los ficheros que nombran cada constante
`RackEmbedDocument.Kind*` (`git grep -l`). Hay **unos 70 ficheros** con al menos una constante. Los que cubren varios sistemas y
**omiten el Mezzanine**, el sistema más reciente de main, son estos:

| Cubre 6 de 7, sin Mezzanine | Efecto observable |
|---|---|
| `A/ComputedParameters/{ProjectPopulation,RackMetricProviders,RackMetricDesignReader,RackMetricDefinitionProjection}.cs` | el resumen del proyecto lo excluye como `KindUnknown` (X01) |
| `A/ProjectVariables/ProjectVariableScanEntry.cs` | sin propiedades vinculables; es una exclusión declarada |
| `A/Systems/Shared/{RackResolveContract,RackViewPreparation,RackAuthoredComparator}.cs` | sin contrato compartido de resolución, preparación ni comparación |
| `A/VentanaRackCad/RackSiblingDesigns.cs:91-104` | vistas hermanas = «Unverifiable» |
| `P/Views/{RackProjectionKindSessions,RackViewPlacement}.cs` | `RACKPROYECTAR` lo trata como `UnexposedKindSession` (`RackProjectionKindSessions.cs:250-263`) |

Cubren los siete: `RackListBuilder`, `RackDesignName`, `RackRenameReading` y `RackBomPage`.

---

## 5. Divergencias y oportunidades de reutilización

### 5.1 Divergencias

Cada una tiene su control en §7 cuando corresponde.

| ID | Divergencia | Evidencia | Sistemas |
|---|---|---|---|
| D01 | `RACKEDITAR` abre el editor clásico, que es Legacy, en seis sistemas; el Mezzanine abre la ventana RackCad | §1.1 | Selectivo, Dinámico, Push Back, Cantilever, Cama, Cabecera |
| D02 | El resumen del proyecto y los parámetros calculados **excluyen** el Mezzanine como `KindUnknown`. El contrato I-78 L05 §2 no lo declara fuera | `ProjectPopulation.cs:175-183, 360-361`; no hay prueba con Mezzanine en `T/ComputedParameters/` | Mezzanine; **[R]** Torre y Viga si no lo amplían |
| D03 | «Actualizar todo» no incluye el Mezzanine | `A/VentanaRackCad/RackCadUpdateAll.cs:16-24, 48`. **[R]** `a3ef02fbe` añade `PickTower`; `da6f3ca6a` no toca el fichero | Mezzanine, **[R]** Viga |
| D04 | Las plantillas de sistema cubren Selectivo, Dinámico y Push Back; el Mezzanine solo **consume** plantillas | `DrawingTemplatesRules.cs:25-32, 71` | Cantilever, Cama, Mezzanine |
| D05 | Partidas personalizadas del BOM (M05): cuatro sistemas y la torre sí; Cabecera, Cama y Mezzanine no | handlers, §2 | Cabecera, Cama, Mezzanine, **[R]** Viga |
| D06 | Detalle de cotas persistido (C01–C12) solo en Selectivo, Dinámico, Push Back y **[R]** Torre. No aparece `DimensionDetail` en Cantilever, Cama, Mezzanine, Cabecera ni **[R]** Viga | `git grep DimensionDetail`; §3 | Cantilever, Cama, Mezzanine, Cabecera, Viga |
| D07 | Cinco tablas de nombres visibles que no coinciden. Dinámico es «Sistema dinámico» en la lista y el registro, «Dinámico» en el BOM, el nombre lógico y las variables. Cama es «Cama de rodamiento» o «Cama» | §3 | Dinámico, Cama |
| D08 | `OutputBlockedReason` devuelve `null` sin consultar las variables en Cama, Cantilever y Mezzanine; Selectivo, Dinámico, Push Back y Cabecera usan `RackOutputVerdict.HandlerBlockedReason` | `CamaKindHandler.cs:61`, `CantileverKindHandler.cs:96`, `MezzanineKindHandler.cs:45` | Cama, Cantilever, Mezzanine |
| D09 | `RestampDesign` de Cama devuelve el JSON intacto: la copia no lleva el nombre nuevo **dentro del diseño**. **[P]** Puede ser correcto si la cama no guarda nombre; está **sin verificar** | `CamaKindHandler.cs:63` | Cama |
| D10 | La biblioteca toma el nombre del diseño de una cadena `?? project.X?.Name` que omite a propósito Cama y Dinámico | `RackDesignLibrary.cs:123-127`; **[R]** `da6f3ca6a` añade `?? project.SteelBeam?.Name` | todos |
| D11 | Push Back de dos sentidos con cuatro nombres, y `HasSideB` ≠ `IsTwoSided` | §1.2 | Push Back |
| D12 | Las pruebas y comentarios fijan «los seis sistemas» como literal | `TU/Workspace/RackCadDrawingChangeTests.cs:33-35`; `T/I81RenameKit.cs:15,112`; `ProjectPopulation.cs:174` | todos los nuevos |

### 5.2 Oportunidades de reutilización

Todas son propuestas **[P]**.

| ID | Oportunidad | Base existente que se reutiliza | Qué elimina |
|---|---|---|---|
| R01 | **Capacidades declaradas en `SystemDescriptor`**: un conjunto de banderas (`Variables`, `BomItems`, `UpdateAll`, `Projection`, `ComputedSummary`, `SystemTemplates`, `DimensionDetail`, `ClassicEditor`) | `SystemDescriptor` ya es el punto de Application consultado por store y biblioteca | D02–D06 dejan de ser omisiones silenciosas y quedan declaradas |
| R02 | **Una sola tabla de etiquetas visibles** por `Kind` (lista, BOM, nombre lógico, variables) dentro del descriptor | `LibraryLabel` existe | D07 y cuatro `switch` |
| R03 | **`KindHandlerBase` para el arquetipo B** (Read/Renamed/BOM sin variables/abrir página) | Mezzanine y **[R]** Viga son casi idénticos | Código repetido en cada handler nuevo |
| R04 | **Puerta común del arquetipo A** para resolver el efectivo, el BOM y las partidas | `RackBomItems.Build` + `*EffectiveDesign.ResolveDocument` repetidos en cinco handlers | Diferencias D05 y D08 |
| R05 | **Enumeración de huecos JSON derivada del registro**, en vez de literales en `AuthoredRawReader.cs:119` y `PushBackEditableStateOwnership.cs:150-157` | `RackProjectDocument` es la fuente | X02 |
| R06 | **Panel de cotas compartido** (`DimensionDetail` + `DimensionViewVisibility`) en el borrador de cada página | tipos de `D/Systems/Shared/` y la página de la torre **[R]** | D06 |
| R07 | **Selección de vistas única** (grupos, vista individual, «solo las que faltan») | `RackViewAddress`, `RackViewAvailability`, `RackViewInsertChoice` | criterios V02–V10 por sistema |
| R08 | **Un solo predicado «dos sentidos»** en Push Back | `PushBackDesign.IsComposite` | D11 |

---

## 6. Los 73 criterios del checklist como grupos arquitectónicos

Claves iniciales de [NEW-SYSTEM-CHECKLIST.md](NEW-SYSTEM-CHECKLIST.md): 12 C + 16 V + 10 U + 10 P + 10 M + 10 T + 5 Q = **73**. Cada fila dice
**dónde se resuelve** el criterio en el código. **No** dice si un sistema lo cumple: eso es de la matriz.

### C — Cotas y anotaciones (C01–C12)

| Claves | Sitio de código y autoridad |
|---|---|
| C01, C02, C03, C04 | `DimensionDetail` (`D/Systems/Shared/DimensionDetail.cs`: None, Minimal, Standard, Detailed); builders de cotas por sistema (`SelectiveDimensions`, `DynamicViewDecorations`) |
| C05, C06, C07, C08 | `DimensionViewVisibility` (flags Frontal, Lateral, Planta); `A/Systems/Shared/DimensionViewPolicy.cs` |
| C09 | `A/Formatting/*`, `A/Units/*`; `T/LengthUnitsAuthorityGuardTests.cs` |
| C10 | redibujo en sitio (`A/Views/Redraw/*`) |
| C11, C12 | DTO nullable con fallback (AGENTS conv. 4); **[R]** `PickTowerRack.cs:277-286` documenta el fallback «Standard» |

### V — Selección e inserción de vistas (V01–V16)

| Claves | Sitio |
|---|---|
| V01, V09, V10 | `A/Views/Insertion/*`, `A/VentanaRackCad/RackViewInsertChoice.cs`, `P/Views/RackProjectionKindSessions.cs` (`RACKPROYECTAR`) |
| V02, V03, V04, V05, V06, V07, V08 | `A/Systems/Shared/{RackViewAddress,RackViewAvailability,RackViewCodec}.cs`; selección de grupos por página |
| V11 | `A/Views/Placement/*`, `A/Views/Batch/*` |
| V12, V13 | transacción y Undo del Plugin; preflight antes de escribir (agregar-un-sistema §4) |
| V14, V15 | `RackEmbedDocument` (`View`, `Section`, `Id`); `P/Views/RackUnsupportedSiblingInsert.cs` (AUTH-13) |
| V16 | puertas `A/VentanaRackCad/*Door.cs` (escribir el borrador frente a insertar) |

### U — Ventana y edición (U01–U10)

| Claves | Sitio |
|---|---|
| U01 | ventana RackCad (`U/VentanaRackCad/RackCadWindowView.xaml`); PaletteSet (`P/VentanaRackCad/RackCadStartup.cs`) |
| U02 | `RackListViewModel`, `RackCadShortcuts`, `RACKPROPIEDADES` |
| U03, U04 | página de cada sistema; motivos de bloqueo (`RackOutputBlockedException`, `A/Bom/RackBomOutputGate.cs`, `PushBackEditorOutputGate`) |
| U05, U06 | `*DraftEditor` y alcances (frente, nivel, fondo, lado); `A/Systems/Shared/RackModuleEditSession.cs` |
| U07, U08 | `A/VentanaRackCad/RackCadUpdateAll.cs` (ver D03), `RackCadWindowCloseAdvisor.cs` |
| U09 | `A/Workspace/Drafts/*`, `RackCadWindowViewModel.DrawingChange.cs` |
| U10 | `U/Themes/*`, `U/Controls/*`; `TU/` |

### P — Variables, plantillas y biblioteca (P01–P10)

| Claves | Sitio |
|---|---|
| P01, P02, P03 | `A/ProjectVariables/*LinkedProperties.cs`: Selectivo, Dinámico, Push Back, Cantilever, Cama, Cabecera y plantilla de sistema; no hay del Mezzanine; `T/LinkedPropertyTablesCensusTests.cs` |
| P04 | `*EffectiveDesign` (§3) |
| P05 | `A/Persistence/ProjectVariablesStore.cs`, `ProjectVariablesWriteGuard.cs` |
| P06, P07 | `A/VentanaRackCad/DrawingTemplates*.cs`, `SystemTemplateDraftEditor.cs` (ver D04) |
| P08 | `A/Persistence/RackDesignLibrary.cs` (ver D10) |
| P09 | `IRackKindHandler.RestampDesign`, `RackDuplicationPlan.cs` (ver D09) |
| P10 | `PersistedBoundExpressionJson.cs`, `ValueLinksJson.cs` |

### M — Materiales y BOM (M01–M10)

| Claves | Sitio |
|---|---|
| M01 | `assets/catalogs/*` y catálogo neutral (§3) |
| M02, M03 | **[P]** no se localizó una autoridad común de «nuevo/reciclado» en esta inspección; la matriz debe registrarla por sistema |
| M04, M08 | `*BomBuilder` por sistema; `BomComponent` |
| M05 | `A/BomItems/*` (ver D05) |
| M06, M07 | `A/Bom/ConsolidatedBom.cs` (copias por GUID, vistas no multiplican). **[R]** `a3ef02fbe` añade `Parts`/`OfPart` a este fichero compartido |
| M09 | `BomCsvExporter`, `BomXlsxExporter`, `XlsxPivot*` |
| M10 | regla ARCHITECTURE §3.2: el BOM físico no depende de la vista |

### T — Comandos, persistencia y herramientas (T01–T10)

| Claves | Sitio |
|---|---|
| T01 | `RackListBuilder.cs:86-95` (ver D07) |
| T02 | `RACKEDITAR` (`RackMenuCommands.cs:264`), `RACKPROPIEDADES` (ver D01) |
| T03, T04 | `RACKDUPLICAR` (`RestampDesign`), `RACKRENOMBRAR` (`A/Renaming/*`, siete sistemas) |
| T05 | `P/RackLayoutCommands*.cs`; el Mezzanine queda fuera por contrato |
| T06 | `A/ComputedParameters/*` (ver D02) |
| T07 | `A/Performance/*`: genérico, sin despacho por `Kind` |
| T08 | `SchemaGuard`, `IsKnownKind`, datos desconocidos en el sobre (I-11) |
| T09 | `P/RackRamElementsCommands.cs`: solo Cantilever |
| T10 | `U/RackCommandReference.cs`, `RackCadHelpViewModel.cs`; las dos ramas **[R]** los tocan |

### Q — Cierre (Q01–Q05)

| Claves | Sitio |
|---|---|
| Q01 | sistema de referencia por capacidad: Selectivo para cotas y variables, Push Back para composición |
| Q02 | AGENTS «Pruebas, definición de terminado», punto 2 |
| Q03 | `docs/guias/validacion-manual-autocad.md` |
| Q04 | `docs/ideas-futuras.md`, contrato de la iniciativa §2 «Fuera» |
| Q05 | **[P]** §8 de este documento |

---

## 7. Controles adicionales (X01–X14)

Son controles concretos encontrados al inspeccionar el código y no figuran en los 73 criterios. Cada uno es una **condición que se puede
comprobar**. **[E]** = el defecto o riesgo se observa en el SHA citado. **[P]** = el control propuesto.

| ID | Condición o criterio | Referencia | Afecta a |
|---|---|---|---|
| **X01** | Todo `Kind` conocido aparece en `ProjectPopulation.SystemOrder`, o el descriptor declara que el resumen no lo cubre. Un rack de un sistema vigente nunca se clasifica `KindUnknown` | **[E]** `A/ComputedParameters/ProjectPopulation.cs:174-183` («Los seis sistemas»), `:360-361`; `T/ComputedParameters/ComputedParametersSummaryTests.cs:113` fija el orden de seis | Mezzanine; **[R]** Torre y Viga |
| **X02** | Un hueco nuevo de `RackProjectDocument` actualiza **todas** las listas literales de huecos JSON, incluida la de un fichero de Push Back | **[E]** `A/Systems/Shared/AuthoredRawReader.cs:119`; `A/Systems/PushBack/PushBackEditableStateOwnership.cs:150-157`; **[R]** las dos ramas editan ambos (`da6f3ca6a` añade `"$.SteelBeam"`, `"STEELBEAM"`) | todos los nuevos; Push Back como víctima |
| **X03** | `RACKEDITAR` sobre un sistema con página en la ventana RackCad abre la ventana, o el mensaje dirige a `RACKPROPIEDADES`. No abre Legacy sin avisarlo | **[E]** `P/RackMenuCommands.cs:264-297`; `P/RackSelectivoCommands.cs:58,103` (`RackLegacyEditorAdvisory`) | Selectivo, Dinámico, Push Back, Cantilever, Cama, Cabecera |
| **X04** | Toda enumeración `RackSystemKind` lleva **número explícito**. Dos ramas en paralelo no pueden fijar la misma cuenta | **[E]**/**[R]** `a3ef02fbe` declara `PickTower,` sin número (`RackSystemKind.cs:37`); las dos ramas cambian `T/CantileverPersistenceAndViewTests.cs:91` a `Assert.Equal(9, ...Length)`, y juntas serían 10. Hay conflicto seguro en esa línea y en `PushBackRegistrationTests.cs:44` | Torre, Viga y el siguiente |
| **X05** | Una sola fuente de nombre visible por `Kind`; lista, BOM, biblioteca, nombre lógico y variables coinciden o difieren por decisión escrita | **[E]** `RackListBuilder.cs:89,92` vs `DynamicKindHandler.cs:20`, `CamaKindHandler.cs:20`, `RackLogicalNameAllocator.cs:24,28`, `LinkedRackDesign.cs:65,68` | Dinámico, Cama; todos los nuevos |
| **X06** | Prueba de paridad de registros: todo sistema con sobre está en las constantes `Kind*`, en la lista de `KindHandlerRegistry.Default` y en los descriptores de `SystemRegistry.Default`, e `IsKnownKind` lo acepta. Larguero es la única excepción declarada. **Límites:** L-1. La prueba demuestra que `IsKnownKind` acepta todos los tipos registrados, no que rechace los demás. L-2. Los controladores se leen como texto. No se ve un filtro dentro del constructor de `KindHandlerRegistry` ni un archivo excluido en el `.csproj`. L-3. Las directivas `#` solo se rechazan en el archivo del registro, no en el de cada controlador. | Prueba escrita en I-96: `T/RackKindRegistryParityTests.cs` ([Freeze](initiatives/I-96-freeze.md)). Un sistema nuevo añade su línea en ella | todos |
| **X07** | «Actualizar todo» incluye todo sistema con página editable, o la página lo dice | **[E]** `RackCadUpdateAll.cs:16-24,48` sin Mezzanine; **[R]** `a3ef02fbe` añade Torre; `da6f3ca6a` no añade Viga | Mezzanine, **[R]** Viga |
| **X08** | `RACKPROYECTAR` y las vistas hermanas dan un motivo propio para un sistema sin sesión de proyección, no el genérico `UnexposedKindSession` | **[E]** `P/Views/RackProjectionKindSessions.cs:250-263`; `RackSiblingDesigns.cs:104` («No authored comparator…») | Cama, Mezzanine; **[R]** Torre y Viga (no tocan `P/Views` salvo `RackProjectionSnapshotReader`) |
| **X09** | `OutputBlockedReason(embed, catalog, projectVariables)` evalúa el diseño efectivo en todo sistema con variables | **[E]** `IRackKindHandler.cs:68-69` (por defecto ignora las variables); `CamaKindHandler.cs:61`, `CantileverKindHandler.cs:96` devuelven `null` | Cama, Cantilever |
| **X10** | Al copiar (`RACKDUPLICAR`), el nombre nuevo queda en sobre **y** diseño, o se documenta que el diseño no guarda nombre | **[E]** `CamaKindHandler.cs:63` (`Success(designJson)`); Mezzanine y **[R]** Viga usan `*.Renamed` | Cama |
| **X11** | Push Back de dos sentidos: un solo predicado de dominio. `HasSideB` (frente activo en B) se usa solo donde esa diferencia importa | **[E]** §1.2 | Push Back |
| **X12** | Los literales de cardinalidad («seis sistemas», `Length == 8`) en pruebas y comentarios se derivan del registro o se listan en la guía de sistema nuevo | **[E]** `TU/Workspace/RackCadDrawingChangeTests.cs:33-35`, `T/I81RenameKit.cs:15,112`, `T/PushBackRegistrationTests.cs:44` | todos los nuevos |
| **X13** | La tabla de archivos calientes de WORKFLOW §7 incluye los ficheros que toca **todo** sistema nuevo (§4: 38 ficheros comunes) | **[E]** `docs/WORKFLOW.md:332-345` nombra editores clásicos y catálogos, pero no `RackSystemKind`, `RackEmbedDocument`, `SystemRegistry.Default`, `KindHandlerRegistry`, `RackCadWindowViewModel.cs` ni `RackCadRackDoorPort.cs` | proceso |
| **X14** | Un sistema del arquetipo B declara qué no soporta (variables, partidas, cotas, plantillas, proyección) en su contrato §2 «Fuera» **y** en el descriptor | **[E]** el Mezzanine declara variables, `RACKLAYOUT` y editor clásico (I-78 L05 §2), pero **no** resumen, `RACKPROYECTAR`, «Actualizar todo» ni partidas | Mezzanine, **[R]** Viga |

---

## 8. Cambios de proceso ligeros

Todo es propuesta **[P]**. No se implementó ninguna automatización.

> **Adoptado después de la auditoría (I-89).** Los puntos 8.1.5 y 8.2.1 se adoptan en parte, como regla de proceso en
> [WORKFLOW §4, «Paridad de capacidades»](WORKFLOW.md#paridad-de-capacidades-sistema-nuevo-o-función-transversal). La matriz
> de [FEATURE-PARITY.md](FEATURE-PARITY.md) se verifica y regenera desde `paridad/*.psv` con `paridad/verificar-paridad.ps1`, que
> solo comprueba documentación. No se exige copiar el checklist en la evidencia ni declarar la cobertura por `Kind`: basta recorrer la columna o la fila y dejar el resultado en la matriz. X06 tiene su prueba (I-96). El resto de esta sección, incluido X12, sigue siendo propuesta sin implementar.

### 8.1 Para un sistema nuevo

1. **Censo previo de despacho.** Antes del primer commit, el contrato de la iniciativa adjunta la salida de
   `git grep -lE "RackEmbedDocument\.Kind<Último>\b" -- src`. «Último» es el sistema más reciente. Cada fichero se marca **adoptar**
   o **fuera, con motivo**. Cuesta un comando y cubre X01, X07, X08 y X14.
2. **Reservar el número** del enum en el ROADMAP al planificar, no al implementar, y escribirlo explícito (X04). Si dos ramas están
   abiertas, la segunda en integrar ajusta las aserciones de cuenta.
3. **Declarar el arquetipo** (A vinculado o B autocontenido) en el contrato y heredar su lista de capacidades «fuera» (§2, X14).
4. **Checklist de 38 ficheros** (§4) como anexo de `guias/agregar-un-sistema.md`. Hay que corregir allí el alcance de la frase de
   la línea 128: vale para cuatro órdenes, no para el sistema completo.
5. **Copia del NEW-SYSTEM-CHECKLIST por sistema** en la evidencia de la iniciativa, con los 73 criterios y X01–X14. La Owner
   Validation recorre solo los marcados como gráficos (Q03).

### 8.2 Para una función transversal nueva

1. **Declarar cobertura por `Kind`** en el contrato: qué sistemas adopta y cuáles quedan fuera con motivo. Es lo que el checklist
   pide en Q05 y lo que faltó en D02, D03 y D05.
2. **Una prueba que recorra el registro**, no una lista literal: `foreach` sobre `SystemRegistry.Default` o `KindHandlerRegistry`
   que exija adopción o exclusión declarada (X06, X12).
3. **Nombre visible** desde la fuente única (X05) cuando la función muestre el tipo.
4. **Archivos calientes**: añadir a WORKFLOW §7 los ficheros de registro y de ventana de §4 (X13), para que el ROADMAP declare «se
   estorba con» entre sistemas paralelos, como I-79 e I-88 hoy.

### 8.3 Lo que no se propone

- No se propone migrar el editor clásico ni darle paridad (ADR-0052 y ADR-0084).
- No se propone integrar ni modificar `a3ef02fbe` ni `da6f3ca6a`. Sus hallazgos **[R]** son insumo para quien las integre.
- No se proponen guardias automáticas nuevas en esta entrega. X06 se atendió después, en I-96. X12 describe la prueba que
  haría falta; implementarla es una iniciativa aparte.

---

## 9. Límites de este análisis

- Es estático. Ninguna afirmación sobre el dibujo está validada en AutoCAD, y ninguna prueba se ejecutó.
- El censo de §4 busca constantes `RackEmbedDocument.Kind*`. No detecta despachos por `RackSystemKind`, por cadenas literales
  (`"mezzanine"`) ni por tipo de diseño. Es una **cota inferior**.
- D09, la fila M02–M03 y la naturaleza intencional de D02 y D03 quedan **sin verificar**. Hay que confirmarlas con el autor del
  sistema o con el Owner antes de abrir un hallazgo.
- Las ramas **[R]** se leyeron en su SHA exacto. Cualquier commit posterior en ellas invalida esta lectura.
