# I-74-L03 — Revisión del Coordinador del Discovery delta, ronda 1 (literal)

Transporte: subagente de Claude (`general-purpose`) con contexto propio, lanzado por la sesión del Implementador por orden del Owner
(«Sí, igual», decisiones §5). No escribió el Discovery. Encargo: actuar como Coordinator de Workflow V2 para la revisión de LIFECYCLE §4
(DC-01..09, EXP-01..09 incluidos los negativos, materialidad, arquetipo, D-L03-01..08 y la fidelidad de CD-L03-01..06), en solo lectura sobre
`D:/i74-l03` en `b10e5f34`, con el Lote 02 (`D:/i74-l02`) solo como referencia, verificando contra el código cada afirmación que sostiene algo.
Fin 2026-12-11 (UTC), sin escrituras. Lo que sigue es su respuesta final, sin cambios salvo `&lt;`/`&gt;` del transporte, restituidos como
`<`/`>`.

---

**Veredicto:** `CHANGES REQUIRED`. El Discovery no puede cerrar todavía (LIFECYCLE §4). En EXP-01 quedan abiertas contradicciones clase A que el delta da por cerradas. EXP-09 debió activarse. Faltan autoridades en DC-02 y lectores en DC-05. Y la unidad, tal como está agrupada, no cabe en 1-3 sesiones.

| ID | Disposición |
|---|---|
| CD-L03-07 | **DC-01..09.** DC-01, DC-03 y DC-04 se confirman en el código. El último salto de DC-04(c) pasa a MEASURED. **DC-02** omite cinco autoridades: ADR-0032 D9-D10 (autoridad por fondo y por (fondo, frente); herencia `<= 0`; `Height` se avisa y no se corrige), que es la misma omisión que CD-L02-01; ADR-0043 D11 (P24.9); ADR-0054 D4 (`RackOutputVerdict` es la única composición); `RackDesignValidation`; y la decisión 12 de I-64. La regla del descriptor es I-48 R-02, no G4B. **DC-03** omite el artefacto de biblioteca (línea 1.0, sin mapa), el cable de inserción (`NewRackRequest` lleva solo el diseño) y los respaldos legacy por fondo. **DC-04** omite exportar, abrir una plantilla y «Duplicar». **DC-05** no es un inventario: 16 archivos de Application leen `PropertyValues`. Entre ellos, `BomAuthoredAuthority` compara el mapa entre vistas, así que «el BOM usa solo el resuelto» es falso. El hueco `AuthoredCanonical` se cierra: la comparación es estructural e incluye el mapa por defecto. **DC-06** omite dos pines que deben quedar intactos: G10-Legacy («el clásico no gana función») y `NADIE_FUERA_DE_APPLICATION_TOCA_EL_MAPA_DE_VINCULOS`. **DC-08**: la UNKNOWN de I-48 se cierra. V8 no cambió desde `32e3750`, y el contrato registra el consenso y la aprobación del Owner sobre ese SHA |
| CD-L03-08 | **EXP-01: clase A, abierta.** Una contradicción querida que afecta algo consumido es A (precedente CD-L02-02); nombrar quién decide no la cierra. El Owner ya cerró con CD-L03-01: CD-I74-08, el no-objetivo «vincular un rack no insertado» (V5 §1), R0 de V5 §6.1 y la decisión 12 de I-64 para la ventana. **Siguen abiertas:** (1) ADR-0043 D11/P24.9, I-47 G15 y V5 §3 (la cita «V5 §71» es la línea 71 de §3): un ADR aceptado solo lo reemplaza otro ADR que acepte el Owner. (2) I-48 R-02 (catálogo cerrado, enumerable, del Selectivo, un campo por accesor) y CD-I74-04 (sin «framework de aplicabilidad»): decide Coordinator + Architect; el Owner, si el descriptor cruza sistemas. (3) CD-I74-05: Coordinator + Architect. (4) ADR-0032 D9-D10 y la preferencia CD-L02-19: Owner. (5) ADR-0034 §4 («`PropertyId` estable») frente a claves por posición que se reubican: la duda cuenta como A. **Clase B, confirmada por el Coordinator; falta el Architect:** FOUNDATIONS (I-74 «pendiente», I-49 sin entrada, `FOUNDATIONS.md:152`) y el estado del contrato de I-49 |
| CD-L03-09 | **EXP-02**: se mantiene, reformulada. Hoy cada regla tiene dueño; la ambigüedad la crea D-L03-02 al poner un «dueño de defectos» junto a `RackOutputVerdict` y `RackDesignValidation`. Salida: una tabla regla → dueño → llamadores → modo de fallo |
| CD-L03-10 | **EXP-03**: la negativa vale solo si DC-03 se completa. **EXP-04**: confirmada; se añaden los lectores de CD-L03-07 y `DispatchInsertion`, que comparten RACKNUEVO y RACKBIBLIOTECA. **EXP-05**: confirmada; se añaden «un vínculo nunca pasa a otro elemento» y la equivalencia legacy (K). **EXP-06**: confirmada. Pero los `<= 0` que significan automático o heredado son semántica decidida, no ajustes silenciosos. Además falta un caso: un vínculo que da 0 donde 0 es centinela pasa a «automático» sin aviso. **EXP-07**: confirmada; rige CD-I74-10. **EXP-08**: confirmada; se añade «Duplicar», que pierde los vínculos sin avisar |
| CD-L03-11 | **EXP-09 debió activarse.** M-05 «por duda» cuenta como UNKNOWN (precedente CD-L02-10). La cierro aquí: M-05 queda activado por evidencia (`RestampResult.cs:76`, `RackOutputVerdict.cs:170`, `BomAuthoredAuthority`) |
| CD-L03-12 | **Agrupación**: dentro de I-74, confirmada. **Unidad: corregida.** Cinco objetivos más un consumidor, con límites de rollback distintos (persistencia con lugar, inserción vinculada, cambio de ADR), no caben en 1-3 sesiones (WORKFLOW §2). Como referencia, el Lote 02 llevó dos propiedades y 21 archivos de `src`, y ocupó una noche. Hay que partirlo en unidades, cada una con su primer consumidor; la de lugar, después de la decisión del Owner |
| CD-L03-13 | **NEW ARCHITECTURE confirmado** (M-07, M-01 creador), con M-01..M-08 activados. M-02 añade el cable de inserción y la línea de las plantillas. M-03 añade «Duplicar» y los racks nuevos con vínculos. M-04 añade «número y aviso» y la severidad. M-08 añade ADR-0043 D11, ADR-0032 D9-D10, ADR-0034 §4, I-48 R-02, CD-I74-04 y V5 §§1, 3 y 6.1 |
| CD-L03-14 | **D-L03-01: ARCHITECT, con una parte OWNER-RESERVED.** La forma de la clave es técnica. Qué gobierna un vínculo por fondo («todos», cada fondo o solo los que heredan) y qué pasa al quitar o reordenar elementos es alcance (CD-L02-19) |
| CD-L03-15 | **D-L03-02: aceptada con condiciones (ARCHITECT).** El validador compone las reglas sin quitarles el dueño. Un centinela no es defecto. Corre también en la inserción vinculada. Ningún aviso pasa a bloqueo cuando un ADR dice avisar (ADR-0032 D9). Los bloqueos nuevos van al Owner |
| CD-L03-16 | **D-L03-03: OWNER-RESERVED**, mediante un ADR que reemplace en parte ADR-0043 D11. Debe decir qué literal viaja y qué hace un build anterior |
| CD-L03-17 | **D-L03-04: aceptada con condiciones (Architect + Coordinator).** Metadatos solo como datos; catálogo cerrado, fijado al compilar y del Selectivo; sin tipos de UI (precedente CD-L02-12). Un descriptor entre sistemas es OWNER-RESERVED |
| CD-L03-18 | **D-L03-05: OWNER-RESERVED.** Además contradice el contrato §1 y las decisiones §3, que mandan el fondo de tarima a la tanda 2. Recomiendo como primer consumidor propiedades por rack de la tanda 1 |
| CD-L03-19 | **D-L03-06: rechazada** tal como está (una unidad, una sola OV); ver CD-L03-12 |
| CD-L03-20 | **D-L03-07: aceptada con condiciones.** La prueba de contrato fija la lista exacta de tokens y muestra su RED. Los pines G10-Legacy y de conformidad no cambian. Los de plantillas cambian solo con el ADR de CD-L03-16 |
| CD-L03-21 | **D-L03-08: aceptada como regla** (LIFECYCLE §2), no como decisión del Owner. Tras integrar el Lote 02 se hace rebase y se repite DC-01..06. Consumir antes el Lote 02 sería un cambio de política: OWNER-RESERVED |
| CD-L03-22 | **CD-L03-01..06.** 01: fiel. 02: sostenida; acota el alcance y su consecuencia se mostró. 03: no cerrada, porque la pregunta no dijo que cambia un ADR aceptado; queda como preferencia. 04: preferencia; solo cubre altas, depende de CD-L03-14 y choca con «todos» (CD-L02-19). 05 y 06: bien dejadas abiertas; 05 es política de WORKFLOW, fuera de I-74. El supuesto de §3 cambia una preferencia del Owner: se le confirma |

**Condiciones para la Proposal V1:**
1. Revisar el Discovery delta según CD-L03-07..13, con EXP-01 reclasificada.
2. Hacer una sola ronda al Owner, con las consecuencias de cada opción: CD-L03-14, 15 (bloqueos), 16 y 18, el supuesto de §3 y la partición de CD-L03-12. Registrar las respuestas literales.
3. Redactar la V1 sobre una base con el Lote 02 integrado y con DC-01..06 repetidos. Hasta entonces, solo el Discovery y la ronda al Owner.
4. Preparar un ADR propuesto: autoridad del validador, vínculos con lugar y, si el Owner lo quiere, biblioteca con vínculos. El Owner lo acepta antes del Freeze.
5. La inserción vinculada es una escritura acreditada: preflight, re-acreditación en el commit (I-48 V8-R01) y una sola transacción (ADR-0034 §7). El documento se genera en Application y el clásico no gana funciones.
6. En el contrato: `consumes` con el Lote 02, y `extends` e `introduces` declarados (LIFECYCLE §4.1).
7. Medir el inventario de parámetros, con lugar, dominio y centinela de cada uno.
8. Ninguna contradicción A abierta; cada M-08 registrado en el Freeze.

**Verificado contra el código:**
- `SelectiveLinkedProperties.cs:23-56, 190, 218`: tres descriptores con accesores `double` por rack.
- `SelectiveEffectiveDesignResolver.cs:156-165`: un token desconocido da `UnknownPropertyId`.
- `SelectiveDoorInsertion.cs:117-129`, `RackCadRackDoorCommands.cs:556-567`, `RackViewBatchProducts.cs:35`: la petición lleva solo el diseño y el Plugin construye el documento con `From(design, rackId, rackName)`.
- `RackCadWindowViewModel.Drafts.cs:237-240, 471`: la copia se construye sin mapa, así que el aviso nunca se dispara.
- `SelectiveLibraryExport.cs:91`, `SelectiveLibraryExportTests.cs:110-112`: confirmado.
- `SelectiveSplitFitGuard.cs:142-153`: confirmado; el delta citaba 138-148.
- `LinkedPropertyReconciler.cs:120-121, 255`, `RegistryCommit.cs:333-339`: confirmado; `CheckUndeclared` compara un escalar.
- `SelectiveEditorViewModel.cs:606-610, 651-653, 779-783`, `RackSelectiveWindow.xaml.cs:464-468`, `VariablesPageViewModel.cs:1157-1160`, `RackCadRackDoor.cs:562-575`: confirmados.
- Pines `LinkedPropertyFoundationTests.cs:151`, `LinkedPropertyKernelTests.cs:631`, `G10LegacyEditorCharacterizationTests.cs:102-105`, `ProjectVariablesConformanceTests.cs:223-228`: confirmados.
- `SelectiveGeometryResolver.cs:75, 79, 115, 376`, `SelectivePalletDesignDocument.cs:75-76, 459`: los respaldos `<= 0`.
- `BomAuthoredAuthority.cs:72-75`; `RackDesignValidation.cs`.
- ADR-0043:826, ADR-0034:83, ADR-0032:144, ADR-0054:76; `I-48-proposal-v1.md:126-135`, `I-48-proposal-v2.md:122`.
- `git diff 32e3750 HEAD -- docs/initiatives/I-48-proposal-v8.md`: vacío.
